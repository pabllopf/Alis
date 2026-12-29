using System;
using System.Collections.Generic;
using System.IO;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     CPU reference renderer for scenes and editor views backed by the managed
    ///     <see cref="SoftwareFramebuffer" />; it requires no GPU, native context or UI draw list.
    ///     It supports quality options (culling, scaling, supersampling, pixel snapping, texture
    ///     filtering and color grading) and reuses sorting buffers, textures and AA targets.
    /// </summary>
    public static class SoftwareSceneRenderer
    {
        /// <summary>
        /// The vector
        /// </summary>
        private static readonly Vector4F CanvasColor = new Vector4F(0.055f, 0.06f, 0.07f, 1f);
        /// <summary>
        /// The texture gate
        /// </summary>
        private static readonly object TextureGate = new object();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly Dictionary<string, SoftwareTexture> TextureCache =
            new Dictionary<string, SoftwareTexture>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// The sorted scratch
        /// </summary>
        [ThreadStatic]
        private static List<SceneObject> _sortedScratch;

        /// <summary>
        /// The supersample buffer
        /// </summary>
        [ThreadStatic]
        private static SoftwareFramebuffer _supersampleBuffer;

        /// <summary>
        /// The options scratch
        /// </summary>
        [ThreadStatic]
        private static GraphicsRenderOptions _optionsScratch;

        /// <summary>
        /// The render graph scratch
        /// </summary>
        [ThreadStatic]
        private static SceneRenderGraph2D _renderGraphScratch;

        /// <summary>
        /// The execution plan scratch
        /// </summary>
        [ThreadStatic]
        private static SceneRenderExecutionPlan2D _executionPlanScratch;

        /// <summary>Gets the number of scene objects drawn during the last software render.</summary>
        public static int LastObjectsDrawn { get; private set; }

        /// <summary>Gets the number of scene objects culled during the last software render.</summary>
        public static int LastCulledObjects { get; private set; }

        /// <summary>Gets the number of textured sprites drawn during the last software render.</summary>
        public static int LastSpritesDrawn { get; private set; }

        /// <summary>Gets the supersampling factor actually used by the last software render.</summary>
        public static int LastAntiAliasingFactor { get; private set; } = 1;

        /// <summary>Gets the 2D render graph describing the last software render frame.</summary>
        public static SceneRenderGraph2D LastRenderGraph => _renderGraphScratch;

        /// <summary>Gets the validated execution plan used by the last software render frame.</summary>
        public static SceneRenderExecutionPlan2D LastExecutionPlan => _executionPlanScratch;

        /// <summary>
        ///     Renders a scene into a newly allocated software framebuffer using the active
        ///     graphics configuration unless explicit options are supplied.
        /// </summary>
        public static SoftwareFramebuffer Render(SceneDocument scene, SceneView view, int width, int height,
            string projectRoot = null, GraphicsRenderOptions options = null)
        {
            SoftwareFramebuffer framebuffer = new SoftwareFramebuffer(width, height);
            return RenderInto(framebuffer, scene, view, projectRoot, options);
        }

        /// <summary>
        ///     Renders a scene into an existing software framebuffer, allowing surface reuse and resize.
        /// </summary>
        public static SoftwareFramebuffer RenderInto(SoftwareFramebuffer framebuffer, SceneDocument scene,
            SceneView view, string projectRoot = null, GraphicsRenderOptions options = null)
        {
            if (framebuffer == null)
            {
                throw new ArgumentNullException(nameof(framebuffer));
            }

            if (scene == null)
            {
                throw new ArgumentNullException(nameof(scene));
            }

            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            GraphicsRenderOptions effective = _optionsScratch ?? (_optionsScratch = new GraphicsRenderOptions());
            if (options != null)
            {
                effective.CopyFrom(options);
            }
            else
            {
                GraphicsRenderConfiguration.CopyCurrentTo(effective);
            }

            effective.Normalize();
            EnsureRenderPlan(framebuffer.Width, framebuffer.Height, effective.HasPostProcessing);

            int factor = effective.AntiAliasingFactor;
            while (factor > 1 &&
                   (framebuffer.Width > SoftwareFramebuffer.MaxDimension / factor ||
                    framebuffer.Height > SoftwareFramebuffer.MaxDimension / factor))
            {
                factor = factor == 4 ? 2 : 1;
            }

            LastAntiAliasingFactor = factor;
            if (factor > 1)
            {
                int targetWidth = framebuffer.Width * factor;
                int targetHeight = framebuffer.Height * factor;
                if (_supersampleBuffer == null)
                {
                    _supersampleBuffer = new SoftwareFramebuffer(targetWidth, targetHeight);
                }
                else if (_supersampleBuffer.Width != targetWidth || _supersampleBuffer.Height != targetHeight)
                {
                    _supersampleBuffer.Resize(targetWidth, targetHeight);
                }

                SceneView scaledView = new SceneView
                {
                    Origin = new Vector2F(view.Origin.X * factor, view.Origin.Y * factor),
                    Size = new Vector2F(view.Size.X * factor, view.Size.Y * factor),
                    Center = view.Center,
                    Zoom = view.Zoom * factor
                };
                RenderInternal(_supersampleBuffer, scene, scaledView, projectRoot, effective);
                Downsample(_supersampleBuffer, framebuffer, factor);
                return framebuffer;
            }

            RenderInternal(framebuffer, scene, view, projectRoot, effective);
            return framebuffer;
        }

        /// <summary>Clears the cached software textures (tests, memory pressure or asset reloads).</summary>
        public static void ClearTextureCache()
        {
            lock (TextureGate)
            {
                TextureCache.Clear();
            }
        }

        /// <summary>
        /// Renders the internal using the specified framebuffer
        /// </summary>
        /// <param name="framebuffer">The framebuffer</param>
        /// <param name="scene">The scene</param>
        /// <param name="view">The view</param>
        /// <param name="projectRoot">The project root</param>
        /// <param name="options">The options</param>
        private static void RenderInternal(SoftwareFramebuffer framebuffer, SceneDocument scene, SceneView view,
            string projectRoot, GraphicsRenderOptions options)
        {
            LastObjectsDrawn = 0;
            LastCulledObjects = 0;
            LastSpritesDrawn = 0;
            framebuffer.Clear(CanvasColor);

            Vector2F worldMin = view.WorldToScreen(new Vector2F(0f, 0f));
            Vector2F worldMax = view.WorldToScreen(scene.WorldSize);
            float bgX = EngineMathF.Min(worldMin.X, worldMax.X);
            float bgY = EngineMathF.Min(worldMin.Y, worldMax.Y);
            float bgW = EngineMathF.Abs(worldMax.X - worldMin.X);
            float bgH = EngineMathF.Abs(worldMax.Y - worldMin.Y);
            framebuffer.FillRect(bgX, bgY, bgW, bgH, scene.BackgroundColor);

            float zoom = EngineMathF.Max(0.0001f, EngineMathF.Abs(view.Zoom));
            Bounds2D cullBounds = view.VisibleWorldBounds.Expand(options.CullMarginPixels / zoom);
            List<SceneObject> ordered = _sortedScratch ?? (_sortedScratch = new List<SceneObject>());
            SceneRenderUtility.FillSortedForRendering(scene, ordered);

            for (int i = 0; i < ordered.Count; i++)
            {
                SceneObject sceneObject = ordered[i];
                if (!SceneHierarchy.IsVisibleInHierarchy(scene, sceneObject) || sceneObject.Shape == SceneShapeKind.Empty)
                {
                    LastCulledObjects++;
                    continue;
                }

                SceneWorldTransform transform = SceneHierarchy.Resolve(scene, sceneObject);
                if (options.FrustumCulling)
                {
                    Bounds2D bounds = SceneGeometry.GetBounds(sceneObject, scene);
                    if (!bounds.Intersects(cullBounds))
                    {
                        LastCulledObjects++;
                        continue;
                    }
                }

                Vector2F screenCenter = view.WorldToScreen(transform.Position);
                if (options.PixelPerfect)
                {
                    screenCenter = new Vector2F(EngineMathF.Round(screenCenter.X), EngineMathF.Round(screenCenter.Y));
                }

                Vector2F screenSize = new Vector2F(
                    EngineMathF.Abs(sceneObject.Size.X * transform.Scale.X) * zoom,
                    EngineMathF.Abs(sceneObject.Size.Y * transform.Scale.Y) * zoom);
                Vector4F color = sceneObject.Color;
                if (!transform.Active)
                {
                    color.W *= 0.35f;
                }

                SceneMaterial2D material = scene.FindMaterial(sceneObject.MaterialId);
                string texturePath = sceneObject.TexturePath;
                if (material != null)
                {
                    color = material.ApplyToColor(color);
                    if (material.AlphaCutoff > 0f && color.W <= material.AlphaCutoff)
                    {
                        LastCulledObjects++;
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(material.TexturePath))
                    {
                        texturePath = material.TexturePath;
                    }
                }

                if (sceneObject.Shape == SceneShapeKind.Text)
                {
                    LastCulledObjects++;
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(texturePath) && sceneObject.Shape != SceneShapeKind.Line)
                {
                    SoftwareTexture texture = GetTexture(texturePath, projectRoot);
                    if (texture != null)
                    {
                        framebuffer.DrawSprite(texture, screenCenter, screenSize, transform.Rotation, color,
                            sceneObject.FlipX, sceneObject.FlipY, options.TextureFilter);
                        LastSpritesDrawn++;
                        LastObjectsDrawn++;
                        continue;
                    }
                }

                switch (sceneObject.Shape)
                {
                    case SceneShapeKind.Circle:
                        framebuffer.FillCircle(screenCenter.X, screenCenter.Y,
                            EngineMathF.Min(screenSize.X, screenSize.Y) * 0.5f, color);
                        break;
                    case SceneShapeKind.Line:
                    {
                        Vector2F localA = transform.TransformPoint(
                            new Vector2F(-sceneObject.Size.X * 0.5f, 0f));
                        Vector2F localB = transform.TransformPoint(
                            new Vector2F(sceneObject.Size.X * 0.5f, 0f));
                        Vector2F start = view.WorldToScreen(localA);
                        Vector2F end = view.WorldToScreen(localB);
                        if (options.PixelPerfect)
                        {
                            start = new Vector2F(EngineMathF.Round(start.X), EngineMathF.Round(start.Y));
                            end = new Vector2F(EngineMathF.Round(end.X), EngineMathF.Round(end.Y));
                        }

                        framebuffer.DrawLine(start, end,
                            EngineMathF.Max(1f, sceneObject.LineThickness * EngineMathF.Abs(view.Zoom)), color);
                        break;
                    }
                    default:
                        framebuffer.FillRotatedRect(screenCenter, screenSize, transform.Rotation, color);
                        break;
                }

                LastObjectsDrawn++;
            }

            if (options.HasPostProcessing)
            {
                framebuffer.ApplyColorGrading(options.Brightness, options.Contrast, options.Saturation,
                    options.Gamma, options.Vignette);
            }
        }

        /// <summary>
        /// Ensures the render plan using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="postProcessing">The post processing</param>
        private static void EnsureRenderPlan(int width, int height, bool postProcessing)
        {
            SceneRenderGraph2D graph = _renderGraphScratch;
            SceneRenderPass2D postPass = graph != null ? graph.FindPass("PostProcess") : null;
            bool hasPostPass = postPass != null && postPass.Enabled;
            if (graph == null || graph.Width != width || graph.Height != height ||
                hasPostPass != postProcessing)
            {
                graph = SceneRenderGraph2D.CreateDefaultPipeline(width, height, postProcessing);
                _renderGraphScratch = graph;
                _executionPlanScratch = graph.BuildExecutionPlan();
                return;
            }

            if (_executionPlanScratch == null || !_executionPlanScratch.IsValid)
            {
                _executionPlanScratch = graph.BuildExecutionPlan();
            }
        }

        /// <summary>
        /// Downsamples the source
        /// </summary>
        /// <param name="source">The source</param>
        /// <param name="destination">The destination</param>
        /// <param name="factor">The factor</param>
        private static void Downsample(SoftwareFramebuffer source, SoftwareFramebuffer destination, int factor)
        {
            int targetWidth = destination.Width;
            int targetHeight = destination.Height;
            byte[] src = source.Pixels;
            byte[] dst = destination.Pixels;
            int samples = factor * factor;
            int sourceStride = source.Width * 4;
            for (int y = 0; y < targetHeight; y++)
            {
                int dstRow = y * targetWidth * 4;
                for (int x = 0; x < targetWidth; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0;
                    for (int sy = 0; sy < factor; sy++)
                    {
                        int srcRow = (y * factor + sy) * sourceStride;
                        for (int sx = 0; sx < factor; sx++)
                        {
                            int index = srcRow + (x * factor + sx) * 4;
                            r += src[index];
                            g += src[index + 1];
                            b += src[index + 2];
                            a += src[index + 3];
                        }
                    }

                    int dstIndex = dstRow + x * 4;
                    dst[dstIndex] = (byte) ((r + samples / 2) / samples);
                    dst[dstIndex + 1] = (byte) ((g + samples / 2) / samples);
                    dst[dstIndex + 2] = (byte) ((b + samples / 2) / samples);
                    dst[dstIndex + 3] = (byte) ((a + samples / 2) / samples);
                }
            }
        }

        /// <summary>
        /// Gets the texture using the specified texture path
        /// </summary>
        /// <param name="texturePath">The texture path</param>
        /// <param name="projectRoot">The project root</param>
        /// <returns>The texture</returns>
        private static SoftwareTexture GetTexture(string texturePath, string projectRoot)
        {
            string normalized = texturePath.Replace('\\', '/').Trim();
            string key = (projectRoot ?? string.Empty) + "|" + normalized;
            lock (TextureGate)
            {
                if (TextureCache.TryGetValue(key, out SoftwareTexture cached))
                {
                    return cached;
                }

                if (TextureCache.Count >= 256)
                {
                    TextureCache.Clear();
                }
            }

            Image image = LoadImage(normalized, projectRoot);
            SoftwareTexture texture = image != null ? SoftwareTexture.FromImage(image) : null;
            lock (TextureGate)
            {
                TextureCache[key] = texture;
            }

            return texture;
        }

        /// <summary>
        /// Loads the image using the specified texture path
        /// </summary>
        /// <param name="texturePath">The texture path</param>
        /// <param name="projectRoot">The project root</param>
        /// <returns>The image</returns>
        private static Image LoadImage(string texturePath, string projectRoot)
        {
            string safePath = (texturePath ?? string.Empty).Trim().Replace('\\', '/');
            if (!AssetPathSafety.IsSafeRelativePath(safePath))
            {
                return null;
            }

            if (!Engine2DPlatform.IsBrowser() && !string.IsNullOrWhiteSpace(projectRoot) &&
                !projectRoot.StartsWith("/alis/", StringComparison.Ordinal))
            {
                string[] relativeCandidates = {"Assets/" + safePath, safePath};
                for (int i = 0; i < relativeCandidates.Length; i++)
                {
                    try
                    {
                        if (AssetPathSafety.TryResolveUnderRoot(projectRoot, relativeCandidates[i],
                                out string fullPath) && File.Exists(fullPath))
                        {
                            return TextureImageLoader.LoadFile(fullPath);
                        }
                    }
                    catch
                    {
                        // Continue with peer candidates or the embedded fallback.
                    }
                }
            }

            try
            {
                return TextureImageLoader.LoadEmbedded(safePath);
            }
            catch
            {
                try
                {
                    string fileName = Path.GetFileName(safePath);
                    return !string.Equals(fileName, safePath, StringComparison.Ordinal)
                        ? TextureImageLoader.LoadEmbedded(fileName)
                        : null;
                }
                catch
                {
                    return null;
                }
            }
        }
    }
}
