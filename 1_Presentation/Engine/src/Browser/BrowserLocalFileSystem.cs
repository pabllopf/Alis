using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Alis.App.Engine.Browser
{
    /// <summary>Describes one local project folder remembered by a browser host.</summary>
    public sealed class BrowserLocalProjectEntry
    {
        /// <summary>Gets or sets the stable project identifier (the folder name).</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the folder display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the browser permission state: granted, prompt, denied or none.</summary>
        public string Permission { get; set; } = "none";

        /// <summary>Gets or sets whether this is the active project handle.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>Describes one cached project file exposed by the browser local filesystem.</summary>
    public sealed class BrowserLocalFileInfo
    {
        /// <summary>Gets or sets the project-relative path using forward slashes.</summary>
        public string RelativePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the file size in bytes.</summary>
        public long Size { get; set; }
    }

    /// <summary>Snapshot of the browser local project filesystem bridge state.</summary>
    public sealed class BrowserLocalFileSystemStatus
    {
        /// <summary>Gets or sets whether the browser supports the File System Access API.</summary>
        public bool Supported { get; set; }

        /// <summary>Gets or sets whether a local project handle is active.</summary>
        public bool HasProject { get; set; }

        /// <summary>Gets or sets whether the active folder files are loaded and writable.</summary>
        public bool Ready { get; set; }

        /// <summary>Gets or sets whether an asynchronous browser operation is running.</summary>
        public bool Busy { get; set; }

        /// <summary>Gets or sets the active project id.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the active project folder name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the permission state of the active handle.</summary>
        public string Permission { get; set; } = "none";

        /// <summary>Gets or sets the last browser error message.</summary>
        public string Error { get; set; } = string.Empty;

        /// <summary>Gets or sets a non-fatal browser status notice (for example a cancelled picker).</summary>
        public string Notice { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the last folder picker was cancelled by the user.</summary>
        public bool PickCancelled { get; set; }

        /// <summary>Gets or sets the monotonic cached file revision.</summary>
        public int Revision { get; set; }

        /// <summary>Gets the projects remembered in browser IndexedDB.</summary>
        public List<BrowserLocalProjectEntry> Projects { get; } = new List<BrowserLocalProjectEntry>();

        /// <summary>Gets whether the active folder can be read and written synchronously.</summary>
        public bool CanUseFiles => HasProject && Ready &&
                                   string.Equals(Permission, "granted", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Bridge contract implemented by the browser JavaScript/File System Access layer and
    ///     replaceable in desktop unit tests.
    /// </summary>
    public interface IBrowserLocalFileSystemBridge
    {
        /// <summary>Gets the encoded status payload.</summary>
        string GetStatusText();

        /// <summary>Starts a directory picker for an existing or new local project folder.</summary>
        bool PickProject();

        /// <summary>Requests read/write permission for the active folder handle.</summary>
        bool RequestPermission();

        /// <summary>Activates a remembered project folder by id.</summary>
        bool OpenProject(string id);

        /// <summary>Removes a remembered project folder.</summary>
        bool ForgetProject(string id);

        /// <summary>Reads a project-relative text file from the cache, or null when missing.</summary>
        string ReadTextFile(string relativePath);

        /// <summary>Reads a project-relative binary file as base64, or null when missing.</summary>
        string ReadFileBase64(string relativePath);

        /// <summary>Writes a project-relative text file.</summary>
        bool WriteTextFile(string relativePath, string content);

        /// <summary>Deletes a project-relative file.</summary>
        bool DeleteFile(string relativePath);

        /// <summary>Creates a project-relative directory.</summary>
        bool CreateDirectory(string relativePath);

        /// <summary>Gets all cached project files as newline-separated path<TAB>size lines.</summary>
        string GetFileListText();
    }

    /// <summary>
    ///     C# facade over the browser File System Access bridge. Existing engine storage uses
    ///     the same project files through the JavaScript localStorage-compatible bridge, while
    ///     this facade manages folder permissions and asset/file listing.
    /// </summary>
    public static class BrowserLocalFileSystem
    {
        /// <summary>
        /// The create default bridge
        /// </summary>
        private static IBrowserLocalFileSystemBridge _bridge = CreateDefaultBridge();
        /// <summary>
        /// The cached file revision
        /// </summary>
        private static int _cachedFileRevision = -1;
        /// <summary>
        /// The browser local file info
        /// </summary>
        private static readonly List<BrowserLocalFileInfo> CachedFiles = new List<BrowserLocalFileInfo>();

        /// <summary>Gets the latest parsed browser filesystem status.</summary>
        public static BrowserLocalFileSystemStatus Current { get; private set; } = new BrowserLocalFileSystemStatus();

        /// <summary>Gets whether the underlying browser bridge is available.</summary>
        public static bool IsSupported
        {
            get
            {
                RefreshStatus();
                return Current.Supported;
            }
        }

        /// <summary>Gets whether a local project folder is open and can be read/written.</summary>
        public static bool IsReady
        {
            get
            {
                RefreshStatus();
                return Current.CanUseFiles;
            }
        }

        /// <summary>Builds the display path used in Project.Path for a local folder.</summary>
        public static string GetProjectPath(string projectId)
        {
            return "/alis-local/" + (projectId ?? string.Empty).Trim();
        }

        /// <summary>Extracts the local project id from a Project.Path marker.</summary>
        public static bool TryGetProjectId(string projectPath, out string projectId)
        {
            projectId = string.Empty;
            const string prefix = "/alis-local/";
            if (string.IsNullOrWhiteSpace(projectPath) ||
                !projectPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            projectId = projectPath.Substring(prefix.Length).Trim('/');
            return projectId.Length > 0;
        }

        /// <summary>Replaces the native bridge; intended for desktop unit tests.</summary>
        public static void SetBridgeForTests(IBrowserLocalFileSystemBridge bridge)
        {
            _bridge = bridge ?? CreateDefaultBridge();
            _cachedFileRevision = -1;
            CachedFiles.Clear();
            Current = new BrowserLocalFileSystemStatus();
            RefreshStatus();
        }

        /// <summary>Restores the native/unsupported bridge and clears cached state.</summary>
        public static void ResetForTests()
        {
            _bridge = CreateDefaultBridge();
            _cachedFileRevision = -1;
            CachedFiles.Clear();
            Current = new BrowserLocalFileSystemStatus();
        }

        /// <summary>Polls the browser bridge status once.</summary>
        public static BrowserLocalFileSystemStatus RefreshStatus()
        {
            string payload;
            try
            {
                payload = _bridge?.GetStatusText() ?? string.Empty;
            }
            catch (Exception exception)
            {
                payload = "supported=0\nerror=" + Sanitize(exception.Message);
            }

            Current = ParseStatus(payload);
            if (_cachedFileRevision != Current.Revision)
            {
                _cachedFileRevision = Current.Revision;
                CachedFiles.Clear();
            }

            return Current;
        }

        /// <summary>Opens the browser directory picker and requests read/write access.</summary>
        public static bool PickProject()
        {
            bool accepted;
            try
            {
                accepted = _bridge != null && _bridge.PickProject();
            }
            catch
            {
                accepted = false;
            }

            RefreshStatus();
            return accepted;
        }

        /// <summary>Requests read/write permission for the active folder handle.</summary>
        public static bool RequestPermission()
        {
            bool requested;
            try
            {
                requested = _bridge != null && _bridge.RequestPermission();
            }
            catch
            {
                requested = false;
            }

            RefreshStatus();
            return requested;
        }

        /// <summary>Activates a remembered local project folder.</summary>
        public static bool OpenProject(string projectId)
        {
            bool opened;
            try
            {
                opened = _bridge != null && _bridge.OpenProject(projectId ?? string.Empty);
            }
            catch
            {
                opened = false;
            }

            RefreshStatus();
            return opened;
        }

        /// <summary>Forgets a remembered local project folder.</summary>
        public static bool ForgetProject(string projectId)
        {
            bool removed;
            try
            {
                removed = _bridge != null && _bridge.ForgetProject(projectId ?? string.Empty);
            }
            catch
            {
                removed = false;
            }

            RefreshStatus();
            return removed;
        }

        /// <summary>Reads a project-relative text file from the active local folder.</summary>
        public static string ReadText(string relativePath)
        {
            RefreshStatus();
            if (!Current.CanUseFiles || _bridge == null || string.IsNullOrWhiteSpace(relativePath))
            {
                return null;
            }

            try
            {
                return _bridge.ReadTextFile(NormalizeRelativePath(relativePath));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Reads a project-relative binary file.</summary>
        public static bool TryReadBytes(string relativePath, out byte[] bytes)
        {
            bytes = null;
            RefreshStatus();
            if (!Current.CanUseFiles || _bridge == null || string.IsNullOrWhiteSpace(relativePath))
            {
                return false;
            }

            try
            {
                string base64 = _bridge.ReadFileBase64(NormalizeRelativePath(relativePath));
                if (string.IsNullOrEmpty(base64))
                {
                    return false;
                }

                bytes = Convert.FromBase64String(base64);
                return true;
            }
            catch
            {
                bytes = null;
                return false;
            }
        }

        /// <summary>Writes a project-relative text file.</summary>
        public static bool WriteText(string relativePath, string content)
        {
            RefreshStatus();
            if (!Current.CanUseFiles || _bridge == null || string.IsNullOrWhiteSpace(relativePath))
            {
                return false;
            }

            try
            {
                return _bridge.WriteTextFile(NormalizeRelativePath(relativePath), content ?? string.Empty);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Deletes a project-relative file.</summary>
        public static bool DeleteFile(string relativePath)
        {
            RefreshStatus();
            if (!Current.CanUseFiles || _bridge == null || string.IsNullOrWhiteSpace(relativePath))
            {
                return false;
            }

            try
            {
                return _bridge.DeleteFile(NormalizeRelativePath(relativePath));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Creates a project-relative directory.</summary>
        public static bool CreateDirectory(string relativePath)
        {
            RefreshStatus();
            if (!Current.CanUseFiles || _bridge == null || string.IsNullOrWhiteSpace(relativePath))
            {
                return false;
            }

            try
            {
                return _bridge.CreateDirectory(NormalizeRelativePath(relativePath));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Lists all cached files from the active local project folder.</summary>
        public static IReadOnlyList<BrowserLocalFileInfo> ListFiles()
        {
            RefreshStatus();
            if (!Current.CanUseFiles || _bridge == null)
            {
                return Array.Empty<BrowserLocalFileInfo>();
            }

            if (_cachedFileRevision == Current.Revision && CachedFiles.Count > 0)
            {
                return CachedFiles;
            }

            _cachedFileRevision = Current.Revision;
            CachedFiles.Clear();
            string payload;
            try
            {
                payload = _bridge.GetFileListText() ?? string.Empty;
            }
            catch
            {
                payload = string.Empty;
            }

            string[] lines = payload.Split(new[] {'\n'}, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                int tab = line.IndexOf('\t');
                string path = tab > 0 ? line.Substring(0, tab) : line;
                if (string.IsNullOrWhiteSpace(path))
                {
                    continue;
                }

                long size = 0;
                if (tab > 0)
                {
                    long.TryParse(line.Substring(tab + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out size);
                }

                CachedFiles.Add(new BrowserLocalFileInfo {RelativePath = path, Size = size});
            }

            CachedFiles.Sort((left, right) => string.Compare(left.RelativePath, right.RelativePath, StringComparison.OrdinalIgnoreCase));
            return CachedFiles;
        }

        /// <summary>Gets the byte size of a cached local project file.</summary>
        public static long GetFileSize(string relativePath)
        {
            string normalized = NormalizeRelativePath(relativePath);
            IReadOnlyList<BrowserLocalFileInfo> files = ListFiles();
            for (int i = 0; i < files.Count; i++)
            {
                if (string.Equals(files[i].RelativePath, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return files[i].Size;
                }
            }

            return 0;
        }

        /// <summary>
        ///     Texture loader hook used by <c>TextureLibrary</c> to read images from an open browser
        ///     local project folder before falling back to the embedded asset pack.
        /// </summary>
        public static byte[] ReadTextureBytes(string texturePath, string projectRoot)
        {
            if (!IsReady)
            {
                return null;
            }

            string normalized = NormalizeRelativePath(texturePath);
            if (normalized.Length == 0)
            {
                return null;
            }

            if (TryReadBytes(normalized, out byte[] bytes))
            {
                return bytes;
            }

            if (!normalized.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) &&
                TryReadBytes("Assets/" + normalized, out bytes))
            {
                return bytes;
            }

            return null;
        }

        /// <summary>
        /// Parses the status using the specified payload
        /// </summary>
        /// <param name="payload">The payload</param>
        /// <returns>The status</returns>
        private static BrowserLocalFileSystemStatus ParseStatus(string payload)
        {
            BrowserLocalFileSystemStatus status = new BrowserLocalFileSystemStatus();
            if (string.IsNullOrEmpty(payload))
            {
                return status;
            }

            string[] lines = payload.Split(new[] {'\n'}, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');
                if (line.Length == 0)
                {
                    continue;
                }

                if (line.StartsWith("project=", StringComparison.Ordinal))
                {
                    string[] parts = line.Substring(8).Split('\t');
                    if (parts.Length >= 4)
                    {
                        status.Projects.Add(new BrowserLocalProjectEntry
                        {
                            Id = parts[0],
                            Name = parts[1],
                            Permission = parts[2],
                            IsActive = parts[3] == "1"
                        });
                    }

                    continue;
                }

                int separator = line.IndexOf('=');
                if (separator <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, separator);
                string value = line.Substring(separator + 1);
                switch (key)
                {
                    case "supported":
                        status.Supported = value == "1";
                        break;
                    case "hasProject":
                        status.HasProject = value == "1";
                        break;
                    case "ready":
                        status.Ready = value == "1";
                        break;
                    case "busy":
                        status.Busy = value == "1";
                        break;
                    case "id":
                        status.Id = value;
                        break;
                    case "name":
                        status.Name = value;
                        break;
                    case "permission":
                        status.Permission = string.IsNullOrEmpty(value) ? "none" : value;
                        break;
                    case "error":
                        status.Error = value;
                        break;
                    case "notice":
                        status.Notice = value;
                        break;
                    case "pickCancelled":
                        status.PickCancelled = value == "1";
                        break;
                    case "revision":
                        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int revision);
                        status.Revision = revision;
                        break;
                }
            }

            return status;
        }

        /// <summary>
        /// Normalizes the relative path using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <returns>The string</returns>
        private static string NormalizeRelativePath(string path)
        {
            return (path ?? string.Empty).Replace('\\', '/').TrimStart('/');
        }

        /// <summary>
        /// Sanitizes the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string Sanitize(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');
        }

        /// <summary>
        /// Creates the default bridge
        /// </summary>
        /// <returns>The browser local file system bridge</returns>
        private static IBrowserLocalFileSystemBridge CreateDefaultBridge()
        {
#if browserwasm
            if (OperatingSystem.IsBrowser())
            {
                return new NativeBrowserLocalFileSystemBridge();
            }
#endif
            return new UnsupportedBrowserLocalFileSystemBridge();
        }

        /// <summary>
        /// The unsupported browser local file system bridge class
        /// </summary>
        /// <seealso cref="IBrowserLocalFileSystemBridge"/>
        private sealed class UnsupportedBrowserLocalFileSystemBridge : IBrowserLocalFileSystemBridge
        {
            /// <summary>
            /// Gets the status text
            /// </summary>
            /// <returns>The string</returns>
            public string GetStatusText() => "supported=0";

            /// <summary>
            /// Picks the project
            /// </summary>
            /// <returns>The bool</returns>
            public bool PickProject() => false;

            /// <summary>
            /// Requests the permission
            /// </summary>
            /// <returns>The bool</returns>
            public bool RequestPermission() => false;

            /// <summary>
            /// Opens the project using the specified id
            /// </summary>
            /// <param name="id">The id</param>
            /// <returns>The bool</returns>
            public bool OpenProject(string id) => false;

            /// <summary>
            /// Forgets the project using the specified id
            /// </summary>
            /// <param name="id">The id</param>
            /// <returns>The bool</returns>
            public bool ForgetProject(string id) => false;

            /// <summary>
            /// Reads the text file using the specified relative path
            /// </summary>
            /// <param name="relativePath">The relative path</param>
            /// <returns>The string</returns>
            public string ReadTextFile(string relativePath) => null;

            /// <summary>
            /// Reads the file base 64 using the specified relative path
            /// </summary>
            /// <param name="relativePath">The relative path</param>
            /// <returns>The string</returns>
            public string ReadFileBase64(string relativePath) => null;

            /// <summary>
            /// Writes the text file using the specified relative path
            /// </summary>
            /// <param name="relativePath">The relative path</param>
            /// <param name="content">The content</param>
            /// <returns>The bool</returns>
            public bool WriteTextFile(string relativePath, string content) => false;

            /// <summary>
            /// Deletes the file using the specified relative path
            /// </summary>
            /// <param name="relativePath">The relative path</param>
            /// <returns>The bool</returns>
            public bool DeleteFile(string relativePath) => false;

            /// <summary>
            /// Creates the directory using the specified relative path
            /// </summary>
            /// <param name="relativePath">The relative path</param>
            /// <returns>The bool</returns>
            public bool CreateDirectory(string relativePath) => false;

            /// <summary>
            /// Gets the file list text
            /// </summary>
            /// <returns>The string</returns>
            public string GetFileListText() => string.Empty;
        }

#if browserwasm
        private sealed class NativeBrowserLocalFileSystemBridge : IBrowserLocalFileSystemBridge
        {
            private const string NativeLibrary = "emscripten";

            [System.Runtime.InteropServices.DllImport(NativeLibrary, EntryPoint = "alisFsSupported",
                CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
            private static extern int SupportedNative();

            [System.Runtime.InteropServices.DllImport(NativeLibrary, EntryPoint = "alisFsStatusText",
                CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
            private static extern IntPtr StatusTextNative();

            [System.Runtime.InteropServices.DllImport(NativeLibrary, EntryPoint = "alisFsPickProject",
                CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
            private static extern int PickProjectNative();

            [System.Runtime.InteropServices.DllImport(NativeLibrary, EntryPoint = "alisFsRequestPermission",
                CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
            private static extern int RequestPermissionNative();

            [System.Runtime.InteropServices.DllImport(NativeLibrary, EntryPoint = "alisFsOpenProject", CharSet = System.Runtime.InteropServices.CharSet.Ansi,
                CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
            private static extern int OpenProjectNative(string id);

            [System.Runtime.InteropServices.DllImport(NativeLibrary, EntryPoint = "alisFsForgetProject", CharSet = System.Runtime.InteropServices.CharSet.Ansi,
                CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
            private static extern int ForgetProjectNative(string id);

            [System.Runtime.InteropServices.DllImport(NativeLibrary, EntryPoint = "alisFsReadText", CharSet = System.Runtime.InteropServices.CharSet.Ansi,
                CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
            private static extern IntPtr ReadTextNative(string relativePath);

            [System.Runtime.InteropServices.DllImport(NativeLibrary, EntryPoint = "alisFsReadBase64", CharSet = System.Runtime.InteropServices.CharSet.Ansi,
                CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
            private static extern IntPtr ReadBase64Native(string relativePath);

            [System.Runtime.InteropServices.DllImport(NativeLibrary, EntryPoint = "alisFsWriteText", CharSet = System.Runtime.InteropServices.CharSet.Ansi,
                CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
            private static extern int WriteTextNative(string relativePath, string content);

            [System.Runtime.InteropServices.DllImport(NativeLibrary, EntryPoint = "alisFsDelete", CharSet = System.Runtime.InteropServices.CharSet.Ansi,
                CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
            private static extern int DeleteNative(string relativePath);

            [System.Runtime.InteropServices.DllImport(NativeLibrary, EntryPoint = "alisFsCreateDirectory", CharSet = System.Runtime.InteropServices.CharSet.Ansi,
                CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
            private static extern int CreateDirectoryNative(string relativePath);

            [System.Runtime.InteropServices.DllImport(NativeLibrary, EntryPoint = "alisFsFileList", CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
            private static extern IntPtr FileListNative();

            [System.Runtime.InteropServices.DllImport(NativeLibrary, EntryPoint = "alisFsFree", CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
            private static extern void FreeNative(IntPtr pointer);

            public string GetStatusText()
            {
                return ReadAndFree(StatusTextNative());
            }

            public bool PickProject()
            {
                return SupportedNative() != 0 && PickProjectNative() != 0;
            }

            public bool RequestPermission()
            {
                return RequestPermissionNative() != 0;
            }

            public bool OpenProject(string id)
            {
                return OpenProjectNative(id ?? string.Empty) != 0;
            }

            public bool ForgetProject(string id)
            {
                return ForgetProjectNative(id ?? string.Empty) != 0;
            }

            public string ReadTextFile(string relativePath)
            {
                return ReadAndFree(ReadTextNative(relativePath ?? string.Empty));
            }

            public string ReadFileBase64(string relativePath)
            {
                return ReadAndFree(ReadBase64Native(relativePath ?? string.Empty));
            }

            public bool WriteTextFile(string relativePath, string content)
            {
                return WriteTextNative(relativePath ?? string.Empty, content ?? string.Empty) != 0;
            }

            public bool DeleteFile(string relativePath)
            {
                return DeleteNative(relativePath ?? string.Empty) != 0;
            }

            public bool CreateDirectory(string relativePath)
            {
                return CreateDirectoryNative(relativePath ?? string.Empty) != 0;
            }

            public string GetFileListText()
            {
                return ReadAndFree(FileListNative());
            }

            private static string ReadAndFree(IntPtr pointer)
            {
                if (pointer == IntPtr.Zero)
                {
                    return null;
                }

                try
                {
                    return System.Runtime.InteropServices.Marshal.PtrToStringUTF8(pointer);
                }
                finally
                {
                    FreeNative(pointer);
                }
            }
        }
#endif
    }
}
