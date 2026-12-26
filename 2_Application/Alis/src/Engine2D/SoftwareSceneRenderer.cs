using System;
using System.Collections.Generic;
using System.IO;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;

namespace Alis.Core.Engine2D
{
    /// <summary>
    ///     CPU reference renderer for scenes and editor views backed by the managed
    ///     <see cref="SoftwareFramebuffer" />; it requires no GPU, native context or UI draw list.
    /// </summary>
    public static class SoftwareSceneRenderer
    {
        private static readonly Vector4F CanvasColor = new Vector4F(0.055f, 0.06f, 0.07f, 1f);

        /// <summary>Gets the number of scene objects drawn during the last software render.</summary>
        public static int LastObjectsDrawn { get; private set; }

        /// <summary>Gets the number of scene objects culled during the last software render.</summary>
        public static int LastCulledObjects { get; private set; }

        /// <summary>Gets the number of textured sprites drawn during the last software render.</summary>
        public static int LastSpritesDrawn { get; private set; }

        /// <summary>Renders a scene into a newly allocated software framebuffer.</summary>
        public static SoftwareFramebuffer Render(SceneDocument scene, SceneView view, int width, int height,
            string projectRoot = null)
        {
            SoftwareFramebuffer framebuffer = new SoftwareFramebuffer(width, height);
            return RenderInto(framebuffer, scene, view, projectRoot);
        }

        /// <summary>Renders a scene into an existing software framebuffer, allowing surface reuse and resize.</summary>
        public static SoftwareFramebuffer RenderInto(SoftwareFramebuffer framebuffer, SceneDocument scene,
            SceneView view, string projectRoot = null)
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

            Bounds2D cullBounds = view.VisibleWorldBounds.Expand(64f / EngineMathF.Max(0.0001f, view.Zoom));
            List<SceneObject> ordered = SceneRenderUtility.SortForRendering(scene);
            Dictionary<string, SoftwareTexture> textures =
                new Dictionary<string, SoftwareTexture>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < ordered.Count; i++)
            {
                SceneObject sceneObject = ordered[i];
                if (!sceneObject.Visible || sceneObject.Shape == SceneShapeKind.Empty)
                {
                    LastCulledObjects++;
                    continue;
                }

                Bounds2D bounds = SceneGeometry.GetBounds(sceneObject);
                if (!bounds.Intersects(cullBounds))
                {
                    LastCulledObjects++;
                    continue;
                }

                Vector2F screenCenter = view.WorldToScreen(sceneObject.Position);
                Vector2F screenSize = new Vector2F(
                    EngineMathF.Abs(sceneObject.Size.X * sceneObject.Scale.X) * EngineMathF.Max(0.0001f, EngineMathF.Abs(view.Zoom)),
                    EngineMathF.Abs(sceneObject.Size.Y * sceneObject.Scale.Y) * EngineMathF.Max(0.0001f, EngineMathF.Abs(view.Zoom)));
                Vector4F color = sceneObject.Color;
                if (!sceneObject.Active)
                {
                    color.W *= 0.35f;
                }

                if (sceneObject.Shape == SceneShapeKind.Text)
                {
                    LastCulledObjects++;
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(sceneObject.TexturePath) && sceneObject.Shape != SceneShapeKind.Line)
                {
                    SoftwareTexture texture = GetTexture(sceneObject.TexturePath, projectRoot, textures);
                    if (texture != null)
                    {
                        framebuffer.DrawSprite(texture, screenCenter, screenSize, sceneObject.Rotation, color,
                            sceneObject.FlipX, sceneObject.FlipY);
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
                        Vector2F localA = SceneGeometry.LocalToWorld(sceneObject,
                            new Vector2F(-sceneObject.Size.X * 0.5f, 0f));
                        Vector2F localB = SceneGeometry.LocalToWorld(sceneObject,
                            new Vector2F(sceneObject.Size.X * 0.5f, 0f));
                        framebuffer.DrawLine(view.WorldToScreen(localA), view.WorldToScreen(localB),
                            EngineMathF.Max(1f, sceneObject.LineThickness * EngineMathF.Abs(view.Zoom)), color);
                        break;
                    }
                    default:
                        framebuffer.FillRotatedRect(screenCenter, screenSize, sceneObject.Rotation, color);
                        break;
                }

                LastObjectsDrawn++;
            }

            return framebuffer;
        }

        private static SoftwareTexture GetTexture(string texturePath, string projectRoot,
            Dictionary<string, SoftwareTexture> cache)
        {
            string normalized = texturePath.Replace('\\', '/').Trim();
            string key = (projectRoot ?? string.Empty) + "|" + normalized;
            if (cache.TryGetValue(key, out SoftwareTexture cached))
            {
                return cached;
            }

            Image image = LoadImage(normalized, projectRoot);
            SoftwareTexture texture = image != null ? SoftwareTexture.FromImage(image) : null;
            cache[key] = texture;
            return texture;
        }

        private static Image LoadImage(string texturePath, string projectRoot)
        {
            if (!Engine2DPlatform.IsBrowser() && !string.IsNullOrWhiteSpace(projectRoot) &&
                !projectRoot.StartsWith("/alis/", StringComparison.Ordinal))
            {
                string relative = texturePath.Replace('/', Path.DirectorySeparatorChar);
                string[] candidates =
                {
                    Path.Combine(projectRoot, "Assets", relative),
                    Path.Combine(projectRoot, relative),
                    Path.Combine(projectRoot, texturePath)
                };
                for (int i = 0; i < candidates.Length; i++)
                {
                    try
                    {
                        if (File.Exists(candidates[i]))
                        {
                            return TextureImageLoader.LoadFile(candidates[i]);
                        }
                    }
                    catch
                    {
                        // Continue with embedded fallback.
                    }
                }
            }

            try
            {
                return TextureImageLoader.LoadEmbedded(texturePath);
            }
            catch
            {
                try
                {
                    string fileName = Path.GetFileName(texturePath);
                    return !string.Equals(fileName, texturePath, StringComparison.Ordinal)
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
