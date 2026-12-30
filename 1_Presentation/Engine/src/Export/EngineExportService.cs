using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Extensions;

namespace Alis.App.Engine.Export
{
    /// <summary>High-level platform family for an engine export target.</summary>
    public enum EngineExportPlatform
    {
        /// <summary>
        /// The windows engine export platform
        /// </summary>
        Windows,
        /// <summary>
        /// The mac os engine export platform
        /// </summary>
        MacOS,
        /// <summary>
        /// The linux engine export platform
        /// </summary>
        Linux,
        /// <summary>
        /// The web engine export platform
        /// </summary>
        Web,
        /// <summary>
        /// The Android engine export platform
        /// </summary>
        Android,
        /// <summary>
        /// The iOS engine export platform
        /// </summary>
        Ios
    }

    /// <summary>Describes one publishable platform/architecture profile.</summary>
    public sealed class EngineExportTarget
    {
        /// <summary>Gets the stable target id used by CLI, settings and file names.</summary>
        public string Id { get; internal set; } = string.Empty;

        /// <summary>Gets the user-facing target name.</summary>
        public string DisplayName { get; internal set; } = string.Empty;

        /// <summary>Gets the target platform family.</summary>
        public EngineExportPlatform Platform { get; internal set; }

        /// <summary>Gets the target CPU architecture label.</summary>
        public string Architecture { get; internal set; } = string.Empty;

        /// <summary>Gets the .NET runtime identifier passed to dotnet publish.</summary>
        public string Rid { get; internal set; } = string.Empty;

        /// <summary>Gets whether this target is the current host and can use NativeAOT by default.</summary>
        public bool DefaultNativeAot { get; internal set; }

        /// <summary>Gets a short technical description.</summary>
        public string Description { get; internal set; } = string.Empty;
    }

    /// <summary>Parameters for exporting the engine (or any supplied executable project).</summary>
    public sealed class EngineExportRequest
    {
        /// <summary>Gets or sets the target id or RID to export.</summary>
        public string TargetId { get; set; } = string.Empty;

        /// <summary>Gets or sets an optional project file; when empty the Engine project is resolved.</summary>
        public string ProjectFile { get; set; } = string.Empty;

        /// <summary>Gets or sets the workspace project folder whose extension settings are applied.</summary>
        public string ProjectRoot { get; set; } = string.Empty;

        /// <summary>Gets or sets an explicit extension selection overriding the project settings file.</summary>
        public List<string> EnabledExtensions { get; set; }

        /// <summary>Gets or sets the output root directory; each target writes into a subfolder.</summary>
        public string OutputRoot { get; set; } = string.Empty;

        /// <summary>Gets or sets the build configuration (Release or Debug).</summary>
        public string Configuration { get; set; } = "Release";

        /// <summary>Gets or sets whether the published app carries its own .NET runtime.</summary>
        public bool SelfContained { get; set; } = true;

        /// <summary>Gets or sets whether the publish output uses a single-file executable.</summary>
        public bool SingleFile { get; set; }

        /// <summary>Gets or sets whether publish trimming is requested.</summary>
        public bool PublishTrimmed { get; set; }

        /// <summary>Gets or sets the MSBuild verbosity level passed to dotnet publish.</summary>
        public string Verbosity { get; set; } = "quiet";

        /// <summary>Gets or sets whether to package the publish folder into a zip archive.</summary>
        public bool CreateArchive { get; set; } = true;

        /// <summary>Gets or sets an optional NativeAOT override.</summary>
        public bool? NativeAotOverride { get; set; }

        /// <summary>Gets or sets an optional callback receiving dotnet output lines.</summary>
        public Action<string> OnLog { get; set; }

        /// <summary>Gets or sets an optional callback receiving the started dotnet publish process.</summary>
        public Action<Process> OnProcessStarted { get; set; }

        /// <summary>Gets or sets a cancellation token that aborts the publish process.</summary>
        public CancellationToken CancellationToken { get; set; }
    }

    /// <summary>Result of one engine export job.</summary>
    public sealed class EngineExportResult
    {
        /// <summary>Gets whether the export completed successfully.</summary>
        public bool Success { get; internal set; }

        /// <summary>Gets whether the export was cancelled by the user.</summary>
        public bool Cancelled { get; internal set; }

        /// <summary>Gets the exported target id.</summary>
        public string TargetId { get; internal set; } = string.Empty;

        /// <summary>Gets the exported runtime identifier.</summary>
        public string Rid { get; internal set; } = string.Empty;

        /// <summary>Gets a concise result message.</summary>
        public string Message { get; internal set; } = string.Empty;

        /// <summary>Gets the publish directory containing the exported files.</summary>
        public string PublishDirectory { get; internal set; } = string.Empty;

        /// <summary>Gets the generated archive path, when archiving was requested.</summary>
        public string ArchivePath { get; internal set; } = string.Empty;

        /// <summary>Gets the log file path.</summary>
        public string LogFilePath { get; internal set; } = string.Empty;

        /// <summary>Gets the full dotnet command line used for the export.</summary>
        public string CommandLine { get; internal set; } = string.Empty;

        /// <summary>Gets elapsed export time in seconds.</summary>
        public double DurationSeconds { get; internal set; }

        /// <summary>Gets the generated output files (publish directory or archive).</summary>
        public List<string> Artifacts { get; } = new List<string>();
    }

    /// <summary>
    ///     Exports the Alis engine (or a custom game project) to Windows, macOS, Linux, Web,
    ///     Android and iOS targets by invoking the installed .NET SDK. Commands use argument lists, write logs,
    ///     can be cancelled and return structured results without throwing.
    /// </summary>
    public static class EngineExportService
    {
        /// <summary>
        /// The engine project relative path
        /// </summary>
        private const string EngineProjectRelativePath = "1_Presentation/Engine/src/Alis.App.Engine.csproj";
        /// <summary>
        /// The description
        /// </summary>
        private static readonly List<EngineExportTarget> TargetDefinitions = new List<EngineExportTarget>
        {
            new EngineExportTarget
            {
                Id = "windows-x64", DisplayName = "Windows x64", Platform = EngineExportPlatform.Windows,
                Architecture = "x64", Rid = "win-x64",
                Description = "Self-contained Windows x64 build."
            },
            new EngineExportTarget
            {
                Id = "windows-x86", DisplayName = "Windows x86", Platform = EngineExportPlatform.Windows,
                Architecture = "x86", Rid = "win-x86",
                Description = "Self-contained Windows x86 build."
            },
            new EngineExportTarget
            {
                Id = "windows-arm64", DisplayName = "Windows ARM64", Platform = EngineExportPlatform.Windows,
                Architecture = "ARM64", Rid = "win-arm64",
                Description = "Self-contained Windows on ARM build."
            },
            new EngineExportTarget
            {
                Id = "macos-arm64", DisplayName = "macOS Apple Silicon", Platform = EngineExportPlatform.MacOS,
                Architecture = "ARM64", Rid = "osx-arm64",
                Description = "Self-contained macOS Apple Silicon build (NativeAOT on host)."
            },
            new EngineExportTarget
            {
                Id = "macos-x64", DisplayName = "macOS Intel", Platform = EngineExportPlatform.MacOS,
                Architecture = "x64", Rid = "osx-x64",
                Description = "Self-contained macOS Intel build."
            },
            new EngineExportTarget
            {
                Id = "linux-x64", DisplayName = "Linux x64", Platform = EngineExportPlatform.Linux,
                Architecture = "x64", Rid = "linux-x64",
                Description = "Self-contained Linux x64 build."
            },
            new EngineExportTarget
            {
                Id = "linux-arm64", DisplayName = "Linux ARM64", Platform = EngineExportPlatform.Linux,
                Architecture = "ARM64", Rid = "linux-arm64",
                Description = "Self-contained Linux ARM64 build."
            },
            new EngineExportTarget
            {
                Id = "linux-arm", DisplayName = "Linux ARM32", Platform = EngineExportPlatform.Linux,
                Architecture = "ARM32", Rid = "linux-arm",
                Description = "Self-contained Linux ARM32 build."
            },
            new EngineExportTarget
            {
                Id = "web", DisplayName = "Web (WebAssembly)", Platform = EngineExportPlatform.Web,
                Architecture = "WebAssembly", Rid = "browser-wasm",
                Description = "Browser/WebGL2 bundle ready to serve over HTTP."
            },
            new EngineExportTarget
            {
                Id = "android-arm64", DisplayName = "Android ARM64", Platform = EngineExportPlatform.Android,
                Architecture = "ARM64", Rid = "android-arm64",
                Description = "Android OpenGL ES 3 APK for ARM64 devices."
            },
            new EngineExportTarget
            {
                Id = "android-x64", DisplayName = "Android x64", Platform = EngineExportPlatform.Android,
                Architecture = "x64", Rid = "android-x64",
                Description = "Android OpenGL ES 3 APK for x64 emulators."
            },
            new EngineExportTarget
            {
                Id = "ios-arm64", DisplayName = "iOS ARM64", Platform = EngineExportPlatform.Ios,
                Architecture = "ARM64", Rid = "ios-arm64",
                Description = "iOS device app bundle (requires an Apple code-signing identity)."
            },
            new EngineExportTarget
            {
                Id = "ios-simulator-arm64", DisplayName = "iOS Simulator ARM64", Platform = EngineExportPlatform.Ios,
                Architecture = "ARM64", Rid = "iossimulator-arm64",
                Description = "iOS Simulator app bundle for Apple Silicon Macs."
            },
            new EngineExportTarget
            {
                Id = "ios-simulator-x64", DisplayName = "iOS Simulator x64", Platform = EngineExportPlatform.Ios,
                Architecture = "x64", Rid = "iossimulator-x64",
                Description = "iOS Simulator app bundle for Intel Macs."
            }
        };

        /// <summary>
        /// Pauses or resumes a running exported process using the host OS signal APIs.
        /// Returns false when the process is unavailable or the platform cannot be controlled.
        /// </summary>
        public static bool TrySetProcessPaused(Process process, bool paused)
        {
            if (process == null || OperatingSystem.IsBrowser())
            {
                return false;
            }

            try
            {
                if (process.HasExited)
                {
                    return false;
                }

                if (OperatingSystem.IsWindows())
                {
                    IntPtr handle = process.Handle;
                    return (paused ? NtSuspendProcess(handle) : NtResumeProcess(handle)) == 0;
                }

                if (OperatingSystem.IsLinux())
                {
                    return Kill(process.Id, paused ? 19 : 18) == 0;
                }

                if (OperatingSystem.IsMacOS())
                {
                    return Kill(process.Id, paused ? 17 : 19) == 0;
                }
            }
            catch
            {
                // Process control is best-effort.
            }

            return false;
        }

        /// <summary>
        /// Kills the pid
        /// </summary>
        /// <param name="pid">The pid</param>
        /// <param name="signal">The signal</param>
        /// <returns>The int</returns>
        [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "kill", SetLastError = true)]
        private static extern int Kill(int pid, int signal);

        /// <summary>
        /// Nts the suspend process using the specified process handle
        /// </summary>
        /// <param name="processHandle">The process handle</param>
        /// <returns>The int</returns>
        [System.Runtime.InteropServices.DllImport("ntdll.dll")]
        private static extern int NtSuspendProcess(IntPtr processHandle);

        /// <summary>
        /// Nts the resume process using the specified process handle
        /// </summary>
        /// <param name="processHandle">The process handle</param>
        /// <returns>The int</returns>
        [System.Runtime.InteropServices.DllImport("ntdll.dll")]
        private static extern int NtResumeProcess(IntPtr processHandle);

        /// <summary>Gets available export targets with host-specific NativeAOT preferences resolved.</summary>
        public static IReadOnlyList<EngineExportTarget> GetTargets()
        {
            string hostRid = GetHostRid();
            List<EngineExportTarget> result = new List<EngineExportTarget>(TargetDefinitions.Count);
            for (int i = 0; i < TargetDefinitions.Count; i++)
            {
                EngineExportTarget definition = TargetDefinitions[i];
                result.Add(new EngineExportTarget
                {
                    Id = definition.Id,
                    DisplayName = definition.DisplayName,
                    Platform = definition.Platform,
                    Architecture = definition.Architecture,
                    Rid = definition.Rid,
                    Description = definition.Description,
                    DefaultNativeAot = !string.Equals(definition.Rid, "browser-wasm", StringComparison.OrdinalIgnoreCase) &&
                                       string.Equals(definition.Rid, hostRid, StringComparison.OrdinalIgnoreCase)
                });
            }

            return result;
        }

        /// <summary>Finds a target by id or RID (case-insensitive).</summary>
        public static EngineExportTarget FindTarget(string idOrRid)
        {
            if (string.IsNullOrWhiteSpace(idOrRid))
            {
                return null;
            }

            string value = idOrRid.Trim();
            IReadOnlyList<EngineExportTarget> targets = GetTargets();
            for (int i = 0; i < targets.Count; i++)
            {
                EngineExportTarget target = targets[i];
                if (string.Equals(target.Id, value, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(target.Rid, value, StringComparison.OrdinalIgnoreCase))
                {
                    return target;
                }
            }

            return null;
        }

        /// <summary>Gets the current host RID in the same format used by the target catalog.</summary>
        public static string GetHostRid()
        {
            if (OperatingSystem.IsBrowser())
            {
                return "browser-wasm";
            }

            string prefix = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";
            Architecture architecture = RuntimeInformation.ProcessArchitecture;
            string suffix;
            switch (architecture)
            {
                case Architecture.X64:
                    suffix = "x64";
                    break;
                case Architecture.X86:
                    suffix = "x86";
                    break;
                case Architecture.Arm64:
                    suffix = "arm64";
                    break;
                case Architecture.Arm:
                    suffix = "arm";
                    break;
                default:
                    suffix = architecture.ToString().ToLowerInvariant();
                    break;
            }

            return prefix + "-" + suffix;
        }

        /// <summary>
        ///     Resolves the executable project to publish. Explicit paths win, followed by
        ///     ALIS_EXPORT_PROJECT and the nearest repository checkout containing the Engine project.
        /// </summary>
        public static bool ResolveEngineProject(string requestedProject, out string projectFile, out string error)
        {
            projectFile = string.Empty;
            error = string.Empty;
            if (!string.IsNullOrWhiteSpace(requestedProject))
            {
                string requested = (requestedProject ?? string.Empty).Trim();
                try
                {
                    string full = Path.GetFullPath(requested);
                    if (File.Exists(full))
                    {
                        projectFile = full;
                        return true;
                    }
                }
                catch
                {
                    // Fall through to the error below.
                }

                error = "Project file not found: " + requested;
                return false;
            }

            string environmentProject = Environment.GetEnvironmentVariable("ALIS_EXPORT_PROJECT");
            if (!string.IsNullOrWhiteSpace(environmentProject) && File.Exists(environmentProject))
            {
                projectFile = Path.GetFullPath(environmentProject);
                return true;
            }

            string[] roots =
            {
                Environment.GetEnvironmentVariable("ALIS_REPO_ROOT"),
                AppContext.BaseDirectory,
                Environment.CurrentDirectory
            };
            for (int r = 0; r < roots.Length; r++)
            {
                string root = roots[r];
                if (string.IsNullOrWhiteSpace(root))
                {
                    continue;
                }

                string directory;
                try
                {
                    directory = Directory.Exists(root) ? Path.GetFullPath(root) : Path.GetFullPath(root);
                    if (!Directory.Exists(directory))
                    {
                        directory = Path.GetDirectoryName(directory) ?? string.Empty;
                    }
                }
                catch
                {
                    continue;
                }

                for (int depth = 0; depth < 12 && !string.IsNullOrEmpty(directory); depth++)
                {
                    string candidate = Path.Combine(directory, EngineProjectRelativePath.Replace('/', Path.DirectorySeparatorChar));
                    if (File.Exists(candidate))
                    {
                        projectFile = Path.GetFullPath(candidate);
                        return true;
                    }

                    DirectoryInfo parent = Directory.GetParent(directory);
                    directory = parent != null ? parent.FullName : null;
                }
            }

            error = "Engine project not found. Set ALIS_EXPORT_PROJECT to Alis.App.Engine.csproj.";
            return false;
        }

        /// <summary>Builds the exact argument list passed to dotnet for a target export.</summary>
        public static List<string> BuildPublishArguments(string projectFile, EngineExportTarget target, string publishDirectory,
            bool useNativeAot, string configuration = "Release")
        {
            return BuildPublishArguments(projectFile, target, publishDirectory, useNativeAot, configuration, null);
        }

        /// <summary>
        ///     Builds publish arguments with explicit extension switches so disabled optional
        ///     extension projects are excluded from the compiled output.
        /// </summary>
        public static List<string> BuildPublishArguments(string projectFile, EngineExportTarget target, string publishDirectory,
            bool useNativeAot, string configuration, IEnumerable<string> enabledExtensions,
            bool selfContained = true, bool singleFile = false, bool publishTrimmed = false, string verbosity = "quiet")
        {
            string effectiveConfiguration = NormalizeConfiguration(configuration);
            bool isMobile = target.Platform == EngineExportPlatform.Android || target.Platform == EngineExportPlatform.Ios;
            bool isIosSimulator = target.Platform == EngineExportPlatform.Ios &&
                                  target.Rid != null &&
                                  target.Rid.StartsWith("iossimulator", StringComparison.OrdinalIgnoreCase);
            string framework = "net8.0";
            if (target.Platform == EngineExportPlatform.Android)
            {
                framework = "net10.0-android";
            }
            else if (target.Platform == EngineExportPlatform.Ios)
            {
                framework = "net10.0-ios";
            }

            List<string> args = new List<string>
            {
                isIosSimulator ? "build" : "publish",
                projectFile,
                "-c",
                effectiveConfiguration,
                "-f",
                framework,
                "-r",
                target.Rid,
                "--self-contained",
                selfContained ? "true" : "false"
            };
            // The iOS SDK combines an absolute -o path with its own publish folder on Unix,
            // producing nested output directories. Let iOS build in its project bin folder
            // and copy the resulting .app bundle into the export directory afterwards.
            if (target.Platform != EngineExportPlatform.Ios)
            {
                args.Add("-o");
                args.Add(publishDirectory);
            }

            args.Add("--nologo");
            args.Add("-v:" + NormalizeVerbosity(verbosity));
            if (enabledExtensions != null)
            {
                args.InsertRange(args.Count - 2, EngineExtensionCatalog.BuildMsBuildArguments(enabledExtensions));
            }

            // Passing PublishAot=true on the command line propagates it to every referenced
            // multi-target project and breaks legacy TFMs. The Engine project enables AOT for
            // the executable itself in csproj; only an explicit disable is passed globally.
            if (!useNativeAot || !selfContained)
            {
                args.Insert(args.Count - 2, "-p:PublishAot=false");
            }

            if (singleFile && !isMobile)
            {
                args.Insert(args.Count - 2, "-p:PublishSingleFile=true");
            }

            if (publishTrimmed)
            {
                args.Insert(args.Count - 2, "-p:PublishTrimmed=true");
            }

            if (string.Equals(effectiveConfiguration, "Debug", StringComparison.OrdinalIgnoreCase) && !isIosSimulator)
            {
                args.Insert(args.Count - 2, "-p:AllowDebugPublish=true");
            }

            if (isMobile)
            {
                string targetOs = target.Platform == EngineExportPlatform.Android ? "Android" : "Ios";
                args.Insert(args.Count - 2, "-p:AlisTargetOs=" + targetOs);
            }

            return args;
        }

        /// <summary>Normalizes the supported build configurations to Release or Debug.</summary>
        public static string NormalizeConfiguration(string configuration)
        {
            return string.Equals((configuration ?? string.Empty).Trim(), "Debug", StringComparison.OrdinalIgnoreCase)
                ? "Debug"
                : "Release";
        }

        /// <summary>Normalizes the dotnet publish verbosity argument.</summary>
        public static string NormalizeVerbosity(string verbosity)
        {
            string value = (verbosity ?? string.Empty).Trim().ToLowerInvariant();
            switch (value)
            {
                case "minimal":
                case "normal":
                case "detailed":
                case "diagnostic":
                    return value;
                default:
                    return "quiet";
            }
        }

        /// <summary>Returns a shell-like display string for logging/tooltips (arguments are not executed through a shell).</summary>
        public static string FormatCommand(string executable, IReadOnlyList<string> arguments)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append(executable);
            for (int i = 0; i < arguments.Count; i++)
            {
                builder.Append(' ');
                string value = arguments[i] ?? string.Empty;
                if (value.Length == 0 || value.IndexOf(' ') >= 0 || value.IndexOf('"') >= 0)
                {
                    builder.Append('"').Append(value.Replace("\"", "\\\"")).Append('"');
                }
                else
                {
                    builder.Append(value);
                }
            }

            return builder.ToString();
        }

        /// <summary>Runs an export job asynchronously, capturing output, writing a log and packaging artifacts.</summary>
        public static async Task<EngineExportResult> ExportAsync(EngineExportRequest request)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            EngineExportResult result = new EngineExportResult();
            if (request == null)
            {
                result.Message = "Export request is null.";
                return result;
            }

            EngineExportTarget target = FindTarget(request.TargetId);
            if (target == null)
            {
                result.TargetId = request.TargetId ?? string.Empty;
                result.Message = "Unknown export target: " + (request.TargetId ?? string.Empty);
                return result;
            }

            result.TargetId = target.Id;
            result.Rid = target.Rid;
            if (!ResolveEngineProject(request.ProjectFile, out string projectFile, out string projectError))
            {
                result.Message = projectError;
                return result;
            }

            if (OperatingSystem.IsBrowser())
            {
                result.Message = "Export requires the desktop dotnet SDK and cannot run inside the browser.";
                return result;
            }

            string outputRoot = ResolveOutputRoot(request.OutputRoot, projectFile);
            string targetRoot = Path.Combine(outputRoot, target.Id);
            string publishDirectory = Path.Combine(targetRoot, "publish");
            bool isWeb = string.Equals(target.Rid, "browser-wasm", StringComparison.OrdinalIgnoreCase);
            bool isIosSimulator = target.Platform == EngineExportPlatform.Ios &&
                                  target.Rid.StartsWith("iossimulator", StringComparison.OrdinalIgnoreCase);
            bool isIos = target.Platform == EngineExportPlatform.Ios;
            string dotnetOutputDirectory = isWeb ? Path.Combine(targetRoot, "dotnet-output") : publishDirectory;
            string logPath = Path.Combine(targetRoot, "export.log");
            string archivePath = Path.Combine(outputRoot, "Alis-" + target.Id + "-" + EngineCli.Version + ".zip");
            result.PublishDirectory = publishDirectory;
            result.LogFilePath = logPath;
            string configuration = NormalizeConfiguration(request.Configuration);
            string verbosity = NormalizeVerbosity(request.Verbosity);
            bool useNativeAot = request.NativeAotOverride ?? target.DefaultNativeAot;
            if (isWeb || string.Equals(configuration, "Debug", StringComparison.OrdinalIgnoreCase) ||
                !request.SelfContained)
            {
                useNativeAot = false;
            }

            List<string> enabledExtensions = ResolveEnabledExtensions(request);
            List<string> arguments = BuildPublishArguments(projectFile, target, dotnetOutputDirectory, useNativeAot,
                configuration, enabledExtensions, request.SelfContained, request.SingleFile, request.PublishTrimmed,
                verbosity);
            if (target.Platform == EngineExportPlatform.Android)
            {
                AppendAndroidToolchainArguments(arguments);
            }

            string executable = ResolveDotnetExecutable();
            string commandLine = FormatCommand(executable, arguments);
            result.CommandLine = commandLine;

            StringBuilder logBuilder = new StringBuilder();
            object logGate = new object();
            try
            {
                if (Directory.Exists(targetRoot))
                {
                    Directory.Delete(targetRoot, true);
                }

                Directory.CreateDirectory(targetRoot);
                File.WriteAllText(logPath, "$ " + commandLine + Environment.NewLine, new UTF8Encoding(false));
            }
            catch (Exception exception)
            {
                result.Message = "Could not prepare output directory: " + exception.Message;
                result.DurationSeconds = stopwatch.Elapsed.TotalSeconds;
                return result;
            }

            void AppendLine(string line)
            {
                string safe = line ?? string.Empty;
                lock (logGate)
                {
                    logBuilder.AppendLine(safe);
                    try
                    {
                        File.AppendAllText(logPath, safe + Environment.NewLine, new UTF8Encoding(false));
                    }
                    catch
                    {
                        // Logging failures must not hide the export result.
                    }
                }

                try
                {
                    request.OnLog?.Invoke(safe);
                }
                catch
                {
                    // Consumer callbacks must not crash the export process.
                }
            }

            AppendLine("[export] extensions: " + EngineExtensionCatalog.DescribeSelection(enabledExtensions));
            AppendLine("[export] options: configuration=" + configuration + " selfContained=" +
                       (request.SelfContained ? "true" : "false") + " nativeAot=" + (useNativeAot ? "true" : "false") +
                       " singleFile=" + (request.SingleFile ? "true" : "false") + " trimmed=" +
                       (request.PublishTrimmed ? "true" : "false") + " verbosity=" + verbosity);
            Process process = null;
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = executable,
                    WorkingDirectory = Path.GetDirectoryName(projectFile) ?? Environment.CurrentDirectory,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                for (int i = 0; i < arguments.Count; i++)
                {
                    startInfo.ArgumentList.Add(arguments[i]);
                }

                startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
                startInfo.Environment["DOTNET_NOLOGO"] = "1";

                process = new Process {StartInfo = startInfo};
                process.OutputDataReceived += (_, e) =>
                {
                    if (e.Data != null)
                    {
                        AppendLine(e.Data);
                    }
                };
                process.ErrorDataReceived += (_, e) =>
                {
                    if (e.Data != null)
                    {
                        AppendLine(e.Data);
                    }
                };

                if (!process.Start())
                {
                    result.Message = "Could not start dotnet.";
                    result.DurationSeconds = stopwatch.Elapsed.TotalSeconds;
                    return result;
                }

                try
                {
                    request.OnProcessStarted?.Invoke(process);
                }
                catch
                {
                    // Consumer callbacks must not crash the export process.
                }

                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(request.CancellationToken);
                timeout.CancelAfter(TimeSpan.FromMinutes(30));
                try
                {
                    await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    TryKill(process);
                    result.Cancelled = request.CancellationToken.IsCancellationRequested;
                    result.Message = result.Cancelled
                        ? "Export cancelled."
                        : "Export timed out after 30 minutes.";
                    result.DurationSeconds = stopwatch.Elapsed.TotalSeconds;
                    return result;
                }

                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    result.Message = "dotnet publish failed with exit code " + process.ExitCode +
                                     ". See " + logPath + " for details.";
                    result.DurationSeconds = stopwatch.Elapsed.TotalSeconds;
                    return result;
                }

                if (isWeb)
                {
                    string appBundle = FindWebAppBundle(projectFile, configuration);
                    if (string.IsNullOrEmpty(appBundle) || !File.Exists(Path.Combine(appBundle, "index.html")))
                    {
                        result.Message = "dotnet publish succeeded but the WebAssembly AppBundle was not found.";
                        result.DurationSeconds = stopwatch.Elapsed.TotalSeconds;
                        return result;
                    }

                    if (Directory.Exists(publishDirectory))
                    {
                        Directory.Delete(publishDirectory, true);
                    }

                    CopyDirectory(appBundle, publishDirectory);
                    try
                    {
                        if (Directory.Exists(dotnetOutputDirectory))
                        {
                            Directory.Delete(dotnetOutputDirectory, true);
                        }
                    }
                    catch
                    {
                        // The raw publish directory can remain if a file is still locked.
                    }

                    AppendLine("[export] Web AppBundle ready at " + publishDirectory);
                }
                else if (isIos)
                {
                    string projectDirectory = Path.GetDirectoryName(projectFile) ?? string.Empty;
                    string appBundle = FindNewestAppBundle(Path.Combine(projectDirectory, "bin"), target.Rid);
                    if (string.IsNullOrEmpty(appBundle))
                    {
                        result.Message = (isIosSimulator ? "dotnet build" : "dotnet publish") +
                                         " succeeded but the iOS .app bundle was not found.";
                        result.DurationSeconds = stopwatch.Elapsed.TotalSeconds;
                        return result;
                    }

                    if (Directory.Exists(publishDirectory))
                    {
                        Directory.Delete(publishDirectory, true);
                    }

                    Directory.CreateDirectory(publishDirectory);
                    string appTarget = Path.Combine(publishDirectory, Path.GetFileName(appBundle));
                    CopyDirectory(appBundle, appTarget);
                    result.Artifacts.Add(appTarget);
                    AppendLine("[export] iOS app bundle ready at " + appTarget);
                }

                if (!Directory.Exists(publishDirectory))
                {
                    result.Message = "dotnet publish succeeded but no output directory was produced.";
                    result.DurationSeconds = stopwatch.Elapsed.TotalSeconds;
                    return result;
                }

                result.Artifacts.Add(publishDirectory);
                if (target.Platform == EngineExportPlatform.Android)
                {
                    AddMobilePackageArtifacts(result, publishDirectory, "*.apk");
                }
                if (request.CreateArchive)
                {
                    try
                    {
                        if (File.Exists(archivePath))
                        {
                            File.Delete(archivePath);
                        }

                        ZipFile.CreateFromDirectory(publishDirectory, archivePath, CompressionLevel.Optimal, false);
                        result.ArchivePath = archivePath;
                        result.Artifacts.Add(archivePath);
                    }
                    catch (Exception exception)
                    {
                        result.Message = "Publish succeeded but packaging failed: " + exception.Message;
                        result.DurationSeconds = stopwatch.Elapsed.TotalSeconds;
                        return result;
                    }
                }

                result.Success = true;
                result.Message = "Exported " + target.DisplayName + " (" + target.Rid + ")" +
                                 (useNativeAot ? " with NativeAOT" : " as self-contained");
                result.DurationSeconds = stopwatch.Elapsed.TotalSeconds;
                AppendLine("[export] " + result.Message + " in " +
                           result.DurationSeconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s");
                return result;
            }
            catch (Exception exception)
            {
                result.Message = "Export failed: " + exception.Message;
                try
                {
                    AppendLine("[export] " + result.Message);
                }
                catch
                {
                    // Ignore logging errors while reporting failures.
                }

                result.DurationSeconds = stopwatch.Elapsed.TotalSeconds;
                return result;
            }
            finally
            {
                process?.Dispose();
            }
        }

        /// <summary>Runs a named export synchronously (convenience for CLI/tests).</summary>
        public static EngineExportResult Export(EngineExportRequest request)
        {
            return ExportAsync(request).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Resolves the enabled extensions using the specified request
        /// </summary>
        /// <param name="request">The request</param>
        /// <returns>A list of string</returns>
        private static List<string> ResolveEnabledExtensions(EngineExportRequest request)
        {
            if (request.EnabledExtensions != null)
            {
                return EngineExtensionCatalog.GetEnabledIdList(request.EnabledExtensions);
            }

            if (!string.IsNullOrWhiteSpace(request.ProjectRoot))
            {
                return ProjectExtensionStore.Load(request.ProjectRoot).EnabledIds;
            }

            return EngineExtensionCatalog.GetEnabledIdList(null);
        }

        /// <summary>Adds SDK/Java directories discovered from the environment or standard host locations.</summary>
        private static void AppendAndroidToolchainArguments(List<string> arguments)
        {
            string androidSdk = ResolveFirstDirectory(
                Environment.GetEnvironmentVariable("ANDROID_HOME"),
                Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Android", "sdk"));
            if (!string.IsNullOrEmpty(androidSdk))
            {
                arguments.Insert(arguments.Count - 2, "-p:AndroidSdkDirectory=" + androidSdk);
            }

            string javaSdk = ResolveFirstDirectory(
                Environment.GetEnvironmentVariable("JAVA_HOME"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Android", "jdk"));
            if (!string.IsNullOrEmpty(javaSdk))
            {
                arguments.Insert(arguments.Count - 2, "-p:JavaSdkDirectory=" + javaSdk);
            }
        }

        /// <summary>Returns the first existing directory from the supplied candidates.</summary>
        private static string ResolveFirstDirectory(params string[] candidates)
        {
            for (int i = 0; i < candidates.Length; i++)
            {
                string candidate = candidates[i];
                if (!string.IsNullOrWhiteSpace(candidate) && Directory.Exists(candidate))
                {
                    return Path.GetFullPath(candidate);
                }
            }

            return string.Empty;
        }

        /// <summary>Finds the newest .app bundle below a directory, optionally matching a RID segment.</summary>
        private static string FindNewestAppBundle(string directory, string runtimeIdentifier = null)
        {
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            {
                return string.Empty;
            }

            try
            {
                string[] candidates = Directory.GetDirectories(directory, "*.app", SearchOption.AllDirectories);
                string best = string.Empty;
                DateTime bestTime = DateTime.MinValue;
                for (int i = 0; i < candidates.Length; i++)
                {
                    if (!string.IsNullOrEmpty(runtimeIdentifier) &&
                        candidates[i].IndexOf(runtimeIdentifier, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    DateTime timestamp = Directory.GetLastWriteTimeUtc(candidates[i]);
                    if (timestamp > bestTime)
                    {
                        bestTime = timestamp;
                        best = candidates[i];
                    }
                }

                return best;
            }
            catch
            {
                return string.Empty;
            }
        }

        /// <summary>Records generated mobile packages or app bundles in the result artifacts.</summary>
        private static void AddMobilePackageArtifacts(EngineExportResult result, string directory, string pattern)
        {
            try
            {
                string[] entries = Directory.GetFileSystemEntries(directory, pattern, SearchOption.AllDirectories);
                Array.Sort(entries, StringComparer.Ordinal);
                for (int i = 0; i < entries.Length; i++)
                {
                    if (!result.Artifacts.Contains(entries[i]))
                    {
                        result.Artifacts.Add(entries[i]);
                    }
                }
            }
            catch
            {
                // Artifact discovery is best-effort.
            }
        }

        /// <summary>
        /// Finds the web app bundle using the specified project file
        /// </summary>
        /// <param name="projectFile">The project file</param>
        /// <param name="configuration">The configuration</param>
        /// <returns>The string</returns>
        private static string FindWebAppBundle(string projectFile, string configuration)
        {
            string projectDirectory = Path.GetDirectoryName(projectFile) ?? string.Empty;
            string configurationBin = Path.Combine(projectDirectory, "bin", configuration ?? "Release");
            if (configurationBin.Length == 0 || !Directory.Exists(configurationBin))
            {
                return string.Empty;
            }

            try
            {
                string[] candidates = Directory.GetDirectories(configurationBin, "AppBundle", SearchOption.AllDirectories);
                string best = string.Empty;
                DateTime bestTime = DateTime.MinValue;
                for (int i = 0; i < candidates.Length; i++)
                {
                    string candidate = candidates[i];
                    if (!File.Exists(Path.Combine(candidate, "index.html")))
                    {
                        continue;
                    }

                    DateTime timestamp = Directory.GetLastWriteTimeUtc(candidate);
                    if (timestamp > bestTime)
                    {
                        bestTime = timestamp;
                        best = candidate;
                    }
                }

                return best;
            }
            catch
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Copies the directory using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <param name="destination">The destination</param>
        private static void CopyDirectory(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            string[] directories = Directory.GetDirectories(source, "*", SearchOption.AllDirectories);
            for (int i = 0; i < directories.Length; i++)
            {
                string relative = directories[i].Substring(source.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                Directory.CreateDirectory(Path.Combine(destination, relative));
            }

            string[] files = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++)
            {
                string relative = files[i].Substring(source.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string target = Path.Combine(destination, relative);
                string targetDirectory = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(targetDirectory))
                {
                    Directory.CreateDirectory(targetDirectory);
                }

                File.Copy(files[i], target, true);
            }
        }

        /// <summary>
        /// Resolves the output root using the specified requested
        /// </summary>
        /// <param name="requested">The requested</param>
        /// <param name="projectFile">The project file</param>
        /// <returns>The string</returns>
        private static string ResolveOutputRoot(string requested, string projectFile)
        {
            if (!string.IsNullOrWhiteSpace(requested))
            {
                return Path.GetFullPath(requested.Trim());
            }

            string projectDirectory = Path.GetDirectoryName(projectFile) ?? Environment.CurrentDirectory;
            return Path.Combine(projectDirectory, "Builds");
        }

        /// <summary>
        /// Resolves the dotnet executable
        /// </summary>
        /// <returns>The string</returns>
        private static string ResolveDotnetExecutable()
        {
            string hostPath = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH");
            if (!string.IsNullOrWhiteSpace(hostPath) && File.Exists(hostPath))
            {
                return hostPath;
            }

            return "dotnet";
        }

        /// <summary>
        /// Tries the kill using the specified process
        /// </summary>
        /// <param name="process">The process</param>
        private static void TryKill(Process process)
        {
            try
            {
                if (process != null && !process.HasExited)
                {
                    process.Kill(true);
                    process.WaitForExit(5000);
                }
            }
            catch
            {
                // Process already exited.
            }
        }
    }
}
