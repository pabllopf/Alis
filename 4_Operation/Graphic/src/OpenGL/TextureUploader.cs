// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:TextureUploader.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Math;
using Alis.Core.Graphic.OpenGL.Enums;

namespace Alis.Core.Graphic.OpenGL
{
    /// <summary>
    ///     Uploads images as OpenGL textures and supports optional runtime texture-quality
    ///     downscaling for sprites whose resources come from the game asset pack.
    /// </summary>
    public static class TextureUploader
    {
        /// <summary>
        ///     Optional resolver returning a texture scale in (0, 1] for a resource name. The sample
        ///     sets this to apply the terrain/object/actor texture quality options without replacing
        ///     the original image data. Null or invalid results upload the texture at full size.
        /// </summary>
        public static Func<string, float> ResourceScaleProvider { get; set; }

        /// <summary>Cached sprite texture and the source image dimensions used for frame sizing.</summary>
        private readonly struct CachedSpriteTexture
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="CachedSpriteTexture"/> class
            /// </summary>
            /// <param name="texture">The texture</param>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            public CachedSpriteTexture(uint texture, int width, int height)
            {
                Texture = texture;
                Width = width;
                Height = height;
            }

            /// <summary>
            /// Gets the value of the texture
            /// </summary>
            public uint Texture { get; }

            /// <summary>
            /// Gets the value of the width
            /// </summary>
            public int Width { get; }

            /// <summary>
            /// Gets the value of the height
            /// </summary>
            public int Height { get; }
        }

        /// <summary>Shared GPU textures for sprite resources, avoiding duplicate uploads per view.</summary>
        private static readonly Dictionary<string, CachedSpriteTexture> SpriteTextures =
            new Dictionary<string, CachedSpriteTexture>(StringComparer.Ordinal);

        /// <summary>Resolver generation for which <see cref="SpriteTextures" /> was populated.</summary>
        private static int _spriteCacheGeneration = -1;

        /// <summary>
        ///     Creates an OpenGL texture from the given image at full resolution.
        /// </summary>
        /// <param name="image">Image to upload.</param>
        /// <returns>The OpenGL texture handle.</returns>
        public static uint CreateTexture(Image image)
        {
            return CreateTexture(image, null);
        }

        /// <summary>
        ///     Returns a shared GPU texture for a sprite resource, loading and uploading the image only
        ///     on the first request. Many units can share the same animation sheet without uploading
        ///     (and storing in VRAM) one copy per view instance.
        /// </summary>
        /// <param name="resourceName">Stable resource name or file path used as the cache key.</param>
        /// <param name="imageLoader">Delegate that decodes the image on a cache miss.</param>
        /// <param name="width">Receives the source image width in pixels.</param>
        /// <param name="height">Receives the source image height in pixels.</param>
        /// <returns>The shared OpenGL texture handle.</returns>
        public static uint GetOrCreateSpriteTexture(string resourceName, Func<Image> imageLoader, out int width, out int height)
        {
            if (imageLoader == null)
            {
                width = 0;
                height = 0;
                return 0;
            }

            int generation = Gl.ResolverGeneration;
            if (_spriteCacheGeneration != generation)
            {
                SpriteTextures.Clear();
                _spriteCacheGeneration = generation;
            }

            if (!string.IsNullOrEmpty(resourceName) &&
                SpriteTextures.TryGetValue(resourceName, out CachedSpriteTexture cached) && cached.Texture != 0)
            {
                width = cached.Width;
                height = cached.Height;
                return cached.Texture;
            }

            Image image = imageLoader();
            if (image == null)
            {
                width = 0;
                height = 0;
                return 0;
            }

            width = image.Width;
            height = image.Height;
            uint texture = CreateTexture(image, resourceName);
            if (!string.IsNullOrEmpty(resourceName))
            {
                SpriteTextures[resourceName] = new CachedSpriteTexture(texture, width, height);
            }

            return texture;
        }

        /// <summary>
        ///     Releases every shared sprite texture so they are re-uploaded with the current
        ///     texture-quality scale on their next render. Safe to call without an active GL context.
        /// </summary>
        public static void ClearSpriteTextureCache()
        {
            int generation = Gl.ResolverGeneration;
            if (_spriteCacheGeneration != generation)
            {
                SpriteTextures.Clear();
                _spriteCacheGeneration = generation;
                return;
            }

            foreach (CachedSpriteTexture cached in SpriteTextures.Values)
            {
                if (cached.Texture == 0)
                {
                    continue;
                }

                try
                {
                    Gl.DeleteTexture(cached.Texture);
                }
                catch (Exception)
                {
                    // Ignore when no GL context is active (headless tests).
                }
            }

            SpriteTextures.Clear();
            _spriteCacheGeneration = Gl.ResolverGeneration;
        }

        /// <summary>Number of shared sprite textures currently cached for rendering diagnostics.</summary>
        public static int CachedSpriteTextureCount => SpriteTextures.Count;

        /// <summary>
        ///     Releases one shared sprite texture from the cache and GPU memory. Used by large-map
        ///     streaming when an off-screen terrain chunk leaves its bounded texture budget. Safe
        ///     to call without an active GL context.
        /// </summary>
        /// <param name="resourceName">Resource name used as the cache key.</param>
        /// <returns>True when a cached entry was found and removed.</returns>
        public static bool ReleaseSpriteTexture(string resourceName)
        {
            if (string.IsNullOrEmpty(resourceName))
            {
                return false;
            }

            int generation = Gl.ResolverGeneration;
            if (_spriteCacheGeneration != generation)
            {
                SpriteTextures.Clear();
                _spriteCacheGeneration = generation;
                return false;
            }

            if (!SpriteTextures.TryGetValue(resourceName, out CachedSpriteTexture cached))
            {
                return false;
            }

            SpriteTextures.Remove(resourceName);
            if (cached.Texture == 0)
            {
                return true;
            }

            try
            {
                Gl.DeleteTexture(cached.Texture);
            }
            catch (Exception)
            {
                // Ignore when no GL context is active (headless tests).
            }

            return true;
        }

        /// <summary>
        ///     Creates an OpenGL texture from the given image, optionally downscaling it according
        ///     to <see cref="ResourceScaleProvider"/> and the resource name.
        /// </summary>
        /// <param name="image">Image to upload.</param>
        /// <param name="resourceName">Resource name used to resolve a quality scale, or null.</param>
        /// <returns>The OpenGL texture handle.</returns>
        public static uint CreateTexture(Image image, string resourceName)
        {
            if (image == null)
            {
                return 0;
            }

            float scale = 1f;
            if (!string.IsNullOrEmpty(resourceName) && ResourceScaleProvider != null)
            {
                try
                {
                    scale = ResourceScaleProvider(resourceName);
                }
                catch (Exception)
                {
                    scale = 1f;
                }
            }

            if (float.IsNaN(scale) || scale <= 0f || scale > 1f)
            {
                scale = 1f;
            }

            Image upload = scale < 0.999f ? Downscale(image, scale) : image;
            uint texture = Gl.GenTexture();
            Gl.GlBindTexture(TextureTarget.Texture2D, texture);

            Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, TextureParameter.ClampToEdge);
            Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, TextureParameter.ClampToEdge);
            Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, TextureParameter.Nearest);
            Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, TextureParameter.Nearest);

            GCHandle imageHandle = GCHandle.Alloc(upload.Data, GCHandleType.Pinned);
            try
            {
                Gl.GlTexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, upload.Width, upload.Height, 0,
                    PixelFormat.Rgba, PixelType.UnsignedByte, imageHandle.AddrOfPinnedObject());
            }
            finally
            {
                imageHandle.Free();
            }

            return texture;
        }

        /// <summary>
        ///     Downsamples an RGBA image using alpha-weighted box filtering. Pure CPU code so it can
        ///     be tested without an OpenGL context.
        /// </summary>
        /// <param name="source">Source image.</param>
        /// <param name="scale">Target scale in (0, 1]; values >= 1 return the source image.</param>
        /// <returns>A new downscaled image, or the source when no downscale is needed.</returns>
        public static Image Downscale(Image source, float scale)
        {
            if (source == null || float.IsNaN(scale) || scale >= 0.999f || scale <= 0f)
            {
                return source;
            }

            int sw = source.Width;
            int sh = source.Height;
            int dw = Math.Max(1, (int) Math.Round(sw * scale, MidpointRounding.AwayFromZero));
            int dh = Math.Max(1, (int) Math.Round(sh * scale, MidpointRounding.AwayFromZero));
            if (dw >= sw && dh >= sh)
            {
                return source;
            }

            byte[] src = source.Data;
            byte[] dst = new byte[dw * dh * 4];
            for (int dy = 0; dy < dh; dy++)
            {
                int y0 = dy * sh / dh;
                int y1 = Math.Max(y0 + 1, (dy + 1) * sh / dh);
                for (int dx = 0; dx < dw; dx++)
                {
                    int x0 = dx * sw / dw;
                    int x1 = Math.Max(x0 + 1, (dx + 1) * sw / dw);
                    SampleRegion(src, sw, sh, x0, x1, y0, y1, out float sumR, out float sumG, out float sumB,
                        out float sumA, out int samples);
                    WriteDownscaledPixel(dst, (dy * dw + dx) * 4, sumR, sumG, sumB, sumA, samples);
                }
            }

            return Image.FromRgba(dw, dh, dst);
        }

        /// <summary>
        /// Samples the region using the specified src
        /// </summary>
        /// <param name="src">The src</param>
        /// <param name="sw">The sw</param>
        /// <param name="sh">The sh</param>
        /// <param name="x0">The </param>
        /// <param name="x1">The </param>
        /// <param name="y0">The </param>
        /// <param name="y1">The </param>
        /// <param name="sumR">The sum</param>
        /// <param name="sumG">The sum</param>
        /// <param name="sumB">The sum</param>
        /// <param name="sumA">The sum</param>
        /// <param name="samples">The samples</param>
        private static void SampleRegion(byte[] src, int sw, int sh, int x0, int x1, int y0, int y1,
            out float sumR, out float sumG, out float sumB, out float sumA, out int samples)
        {
            sumR = 0f;
            sumG = 0f;
            sumB = 0f;
            sumA = 0f;
            samples = 0;
            for (int sy = y0; sy < y1 && sy < sh; sy++)
            {
                int row = sy * sw * 4;
                for (int sx = x0; sx < x1 && sx < sw; sx++)
                {
                    int p = row + sx * 4;
                    int alpha = src[p + 3];
                    float weight = alpha;
                    sumR += src[p] * weight;
                    sumG += src[p + 1] * weight;
                    sumB += src[p + 2] * weight;
                    sumA += alpha;
                    samples++;
                }
            }
        }

        /// <summary>
        /// Writes the downscaled pixel using the specified dst
        /// </summary>
        /// <param name="dst">The dst</param>
        /// <param name="outIndex">The out index</param>
        /// <param name="sumR">The sum</param>
        /// <param name="sumG">The sum</param>
        /// <param name="sumB">The sum</param>
        /// <param name="sumA">The sum</param>
        /// <param name="samples">The samples</param>
        private static void WriteDownscaledPixel(byte[] dst, int outIndex, float sumR, float sumG, float sumB,
            float sumA, int samples)
        {
            if (sumA > 0.0001f)
            {
                dst[outIndex] = (byte) CustomMathF.Clamp((int) Math.Round(sumR / sumA), 0, 255);
                dst[outIndex + 1] = (byte) CustomMathF.Clamp((int) Math.Round(sumG / sumA), 0, 255);
                dst[outIndex + 2] = (byte) CustomMathF.Clamp((int) Math.Round(sumB / sumA), 0, 255);
            }

            dst[outIndex + 3] = (byte) CustomMathF.Clamp((int) Math.Round(samples > 0 ? sumA / samples : 0f), 0, 255);
        }
    }
}
