using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Alis.Core.Graphic;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Enums;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Loads, caches and uploads scene textures for the editor and game renderers.
    /// </summary>
    public static class TextureLibrary
    {
        private sealed class TextureEntry
        {
            public IntPtr Texture;
            public bool Failed;
            public int Width;
            public int Height;
            public bool HasImage;
        }

        private static readonly Dictionary<string, TextureEntry> Entries = new Dictionary<string, TextureEntry>(StringComparer.OrdinalIgnoreCase);
        private static readonly object Gate = new object();

        /// <summary>
        ///     Gets a cached texture handle, loading it from the project or embedded assets on first use.
        /// </summary>
        public static IntPtr GetOrLoad(string texturePath, string projectRoot)
        {
            if (string.IsNullOrWhiteSpace(texturePath))
            {
                return IntPtr.Zero;
            }

            string normalized = texturePath.Replace('\\', '/').Trim();
            string key = (projectRoot ?? string.Empty) + "|" + normalized;
            lock (Gate)
            {
                if (Entries.TryGetValue(key, out TextureEntry existing))
                {
                    return existing.Texture;
                }

                TextureEntry entry = new TextureEntry();
                try
                {
                    Image image = LoadImage(normalized, projectRoot);
                    if (image != null)
                    {
                        entry.Texture = UploadImage(image);
                        entry.Failed = entry.Texture == IntPtr.Zero;
                        entry.Width = image.Width;
                        entry.Height = image.Height;
                        entry.HasImage = true;
                    }
                    else
                    {
                        entry.Failed = true;
                    }
                }
                catch
                {
                    entry.Texture = IntPtr.Zero;
                    entry.Failed = true;
                }

                Entries[key] = entry;
                return entry.Texture;
            }
        }

        /// <summary>
        ///     Resolves a texture and returns its cached pixel dimensions when it decoded successfully.
        /// </summary>
        public static bool TryGetImageSize(string texturePath, string projectRoot, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (string.IsNullOrWhiteSpace(texturePath))
            {
                return false;
            }

            string normalized = texturePath.Replace('\\', '/').Trim();
            string key = (projectRoot ?? string.Empty) + "|" + normalized;
            IntPtr texture = GetOrLoad(texturePath, projectRoot);
            if (texture == IntPtr.Zero)
            {
                return false;
            }

            lock (Gate)
            {
                if (Entries.TryGetValue(key, out TextureEntry entry) && entry.HasImage)
                {
                    width = entry.Width;
                    height = entry.Height;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     Uploads a freshly decoded image to a new OpenGL texture. The caller owns the texture.
        /// </summary>
        public static IntPtr Upload(Image image)
        {
            return image == null ? IntPtr.Zero : UploadImage(image);
        }

        /// <summary>
        ///     Deletes a texture previously returned by <see cref="Upload" />.
        /// </summary>
        public static void DeleteTexture(IntPtr texture)
        {
            if (texture == IntPtr.Zero)
            {
                return;
            }

            try
            {
                Gl.DeleteTexture((uint) texture.ToInt64());
            }
            catch
            {
                // No active GL context.
            }
        }

        /// <summary>
        ///     Deletes every cached texture that is currently owned by the GL context.
        /// </summary>
        public static void Clear()
        {
            lock (Gate)
            {
                foreach (TextureEntry entry in Entries.Values)
                {
                    if (entry.Texture != IntPtr.Zero)
                    {
                        try
                        {
                            Gl.DeleteTexture((uint) entry.Texture.ToInt64());
                        }
                        catch
                        {
                            // No active GL context.
                        }
                    }
                }

                Entries.Clear();
            }
        }

        private static Image LoadImage(string texturePath, string projectRoot)
        {
            if (!OperatingSystem.IsBrowser() && !string.IsNullOrWhiteSpace(projectRoot) &&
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
                        // Try the next candidate or the embedded copy.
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
                    if (!string.Equals(fileName, texturePath, StringComparison.Ordinal))
                    {
                        return TextureImageLoader.LoadEmbedded(fileName);
                    }
                }
                catch
                {
                    // Missing texture: callers fall back to a flat shape.
                }
            }

            return null;
        }

        private static IntPtr UploadImage(Image image)
        {
            uint texture = 0;
            GCHandle handle = default;
            try
            {
                handle = GCHandle.Alloc(image.Data, GCHandleType.Pinned);
                texture = Gl.GenTexture();
                Gl.GlActiveTexture(TextureUnit.Texture0);
                Gl.GlBindTexture(TextureTarget.Texture2D, texture);
                Gl.GlPixelStorei(StoreParameter.UnpackAlignment, 1);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, TextureParameter.ClampToEdge);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, TextureParameter.ClampToEdge);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, TextureParameter.Linear);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, TextureParameter.Linear);
                Gl.GlTexImage2D(
                    TextureTarget.Texture2D,
                    0,
                    PixelInternalFormat.Rgba,
                    image.Width,
                    image.Height,
                    0,
                    PixelFormat.Rgba,
                    PixelType.UnsignedByte,
                    handle.AddrOfPinnedObject());
                Gl.GlBindTexture(TextureTarget.Texture2D, 0);
                return (IntPtr) texture;
            }
            catch
            {
                if (texture != 0)
                {
                    try
                    {
                        Gl.DeleteTexture(texture);
                    }
                    catch
                    {
                        // Ignore cleanup failures when no GL context exists.
                    }
                }

                return IntPtr.Zero;
            }
            finally
            {
                if (handle.IsAllocated)
                {
                    handle.Free();
                }
            }
        }
    }
}
