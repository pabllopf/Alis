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
