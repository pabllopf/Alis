using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;

namespace Alis.Core.Graphic
{
    /// <summary>
    ///     Loads, caches and uploads scene textures for the editor and game renderers.
    /// </summary>
    public static class TextureLibrary
    {
        /// <summary>
        /// The texture entry class
        /// </summary>
        private sealed class TextureEntry
        {
            /// <summary>
            /// The texture
            /// </summary>
            public IntPtr Texture;
            /// <summary>
            /// The width
            /// </summary>
            public int Width;
            /// <summary>
            /// The height
            /// </summary>
            public int Height;
            /// <summary>
            /// The has image
            /// </summary>
            public bool HasImage;
        }

        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly Dictionary<string, TextureEntry> Entries = new Dictionary<string, TextureEntry>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The gate
        /// </summary>
        private static readonly object Gate = new object();
        /// <summary>
        /// The linear
        /// </summary>
        private static GraphicsTextureFilter _filter = GraphicsTextureFilter.Linear;

        /// <summary>
        ///     Optional host callback that resolves a texture path to file bytes before the
        ///     embedded asset pack fallback. Browser hosts use this for opened local folders.
        /// </summary>
        public static Func<string, string, byte[]> BrowserFileReader { get; set; }

        /// <summary>Gets the texture filter applied to newly uploaded cached textures.</summary>
        public static GraphicsTextureFilter FilterMode
        {
            get
            {
                lock (Gate)
                {
                    return _filter;
                }
            }
        }

        /// <summary>
        ///     Changes the sampling filter used for textures uploaded from now on. Existing cached
        ///     textures are released so the next use uploads them with the new filter.
        /// </summary>
        public static void SetFilter(GraphicsTextureFilter filter)
        {
            lock (Gate)
            {
                if (_filter == filter)
                {
                    return;
                }

                _filter = filter;
                foreach (TextureEntry entry in Entries.Values)
                {
                    if (entry.Texture != IntPtr.Zero && GraphicsRuntime.Device != null)
                    {
                        try
                        {
                            GraphicsRuntime.Device.DeleteTexture((uint) entry.Texture.ToInt64());
                        }
                        catch
                        {
                            // No active graphics context.
                        }
                    }
                }

                Entries.Clear();
            }
        }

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
                        entry.Width = image.Width;
                        entry.Height = image.Height;
                        entry.HasImage = true;
                    }
                }
                catch
                {
                    entry.Texture = IntPtr.Zero;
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
            IGraphicsDevice device = GraphicsRuntime.Device;
            if (texture == IntPtr.Zero || device == null)
            {
                return;
            }

            try
            {
                device.DeleteTexture((uint) texture.ToInt64());
            }
            catch
            {
                // No active graphics context.
            }
        }

        /// <summary>
        ///     Drops cached texture handles after a browser context loss without issuing GL deletes;
        ///     the next render reloads and re-uploads each texture into the restored context.
        /// </summary>
        public static void ResetForContextRestore()
        {
            lock (Gate)
            {
                Entries.Clear();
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
                    if (entry.Texture != IntPtr.Zero && GraphicsRuntime.Device != null)
                    {
                        try
                        {
                            GraphicsRuntime.Device.DeleteTexture((uint) entry.Texture.ToInt64());
                        }
                        catch
                        {
                            // No active graphics context.
                        }
                    }
                }

                Entries.Clear();
            }
        }

        /// <summary>
        /// Ises the browser
        /// </summary>
        /// <returns>The bool</returns>
        private static bool IsBrowser()
        {
#if NET5_0_OR_GREATER
            return OperatingSystem.IsBrowser();
#else
            return false;
#endif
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

            Image browserImage = TryLoadFromBrowser(safePath, projectRoot);
            if (browserImage != null)
            {
                return browserImage;
            }

            Image projectImage = TryLoadFromProject(safePath, projectRoot);
            if (projectImage != null)
            {
                return projectImage;
            }

            return TryLoadEmbedded(safePath);
        }

        /// <summary>Attempts to load image bytes through the optional browser file callback.</summary>
        private static Image TryLoadFromBrowser(string safePath, string projectRoot)
        {
            if (BrowserFileReader == null)
            {
                return null;
            }

            try
            {
                byte[] bytes = BrowserFileReader(safePath, projectRoot);
                return bytes != null && bytes.Length > 0 ? TextureImageLoader.LoadBytes(bytes) : null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Attempts to resolve and load a project-relative texture file.</summary>
        private static Image TryLoadFromProject(string safePath, string projectRoot)
        {
            if (IsBrowser() || string.IsNullOrWhiteSpace(projectRoot) ||
                projectRoot.StartsWith("/alis/", StringComparison.Ordinal))
            {
                return null;
            }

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
                    // Try the next candidate or the embedded copy.
                }
            }

            return null;
        }

        /// <summary>Attempts to load a texture from the embedded pack, then its bare file name fallback.</summary>
        private static Image TryLoadEmbedded(string safePath)
        {
            try
            {
                return TextureImageLoader.LoadEmbedded(safePath);
            }
            catch
            {
                try
                {
                    string fileName = Path.GetFileName(safePath);
                    if (!string.Equals(fileName, safePath, StringComparison.Ordinal))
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

        /// <summary>
        /// Uploads the image using the specified image
        /// </summary>
        /// <param name="image">The image</param>
        /// <returns>The int ptr</returns>
        private static IntPtr UploadImage(Image image)
        {
            IGraphicsDevice device = GraphicsRuntime.Device;
            if (device == null)
            {
                return IntPtr.Zero;
            }

            uint texture = 0;
            GCHandle handle = default;
            try
            {
                handle = GCHandle.Alloc(image.Data, GCHandleType.Pinned);
                texture = device.GenTexture();
                device.ActiveTexture(0);
                device.BindTexture(texture);
                device.UploadTexture2D(image.Width, image.Height, handle.AddrOfPinnedObject(),
                    FilterMode, GraphicsTextureWrap.ClampToEdge);
                device.BindTexture(0);
                return (IntPtr) texture;
            }
            catch
            {
                if (texture != 0)
                {
                    try
                    {
                        device.DeleteTexture(texture);
                    }
                    catch
                    {
                        // Ignore cleanup failures when no graphics context exists.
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
