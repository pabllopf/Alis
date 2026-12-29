using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Export;
using Alis.App.Engine.Extensions;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;
#if ALIS_EXTENSION_IO_FILEDIALOG
using Alis.Extension.Io.FileDialog;
#endif

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Engine export/build window: chooses the output directory and compilation options,
    ///     lists desktop, web and mobile targets, runs asynchronous <c>dotnet publish</c> jobs,
    ///     packages archives and streams the build log.
    /// </summary>
    public class ExportWindow : IWindow, IDisposable
    {
        /// <summary>Window title.</summary>
        public static string WindowName => $"{FontAwesome5.FileExport} {Loc.T("Export")}###ExportWindow";

        /// <summary>
        /// The configuration values
        /// </summary>
        private static readonly string[] ConfigurationValues = {"Release", "Debug"};
        /// <summary>
        /// The aot modes
        /// </summary>
        private static readonly string[] AotModes = {"Auto", "On", "Off"};
        /// <summary>
        /// The verbosity values
        /// </summary>
        private static readonly string[] VerbosityValues = {"quiet", "minimal", "normal", "detailed", "diagnostic"};

        /// <summary>
        /// The concurrent queue
        /// </summary>
        private readonly ConcurrentQueue<string> _pendingLogs = new ConcurrentQueue<string>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _logs = new List<string>(256);
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _queue = new List<string>();
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _outputBuffer = new UiTextBuffer(512);
        /// <summary>The gate guarding active export process state.</summary>
        private readonly object _exportProcessGate = new object();
        /// <summary>The active background process identifier.</summary>
        private int _activeProcessId;
        /// <summary>The active dotnet publish process.</summary>
        private Process _activeExportProcess;
        /// <summary>Whether the active export process is paused.</summary>
        private bool _activeExportPaused;
        /// <summary>Number of log lines received for the active export.</summary>
        private int _activeExportLogCount;
        /// <summary>
        /// The active task
        /// </summary>
        private Task<EngineExportResult> _activeTask;
        /// <summary>
        /// The active cts
        /// </summary>
        private CancellationTokenSource _activeCts;
        /// <summary>
        /// The empty
        /// </summary>
        private string _activeTargetId = string.Empty;
        /// <summary>
        /// The last result
        /// </summary>
        private EngineExportResult _lastResult;
        /// <summary>
        /// The empty
        /// </summary>
        private string _message = string.Empty;
        /// <summary>
        /// The message is error
        /// </summary>
        private bool _messageIsError;
        /// <summary>
        /// The create archive
        /// </summary>
        private bool _createArchive = true;
        /// <summary>
        /// The self contained
        /// </summary>
        private bool _selfContained = true;
        /// <summary>
        /// The single file
        /// </summary>
        private bool _singleFile;
        /// <summary>
        /// The publish trimmed
        /// </summary>
        private bool _publishTrimmed;
        /// <summary>
        /// The configuration
        /// </summary>
        private string _configuration = "Release";
        /// <summary>
        /// The native aot mode
        /// </summary>
        private int _nativeAotMode;
        /// <summary>
        /// The verbosity
        /// </summary>
        private string _verbosity = "quiet";
        /// <summary>
        /// The scroll to bottom
        /// </summary>
        private bool _scrollToBottom;
        /// <summary>
        /// The empty
        /// </summary>
        private string _projectFile = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _projectError = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _outputRoot = string.Empty;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>Initializes the export window for a space work.</summary>
        public ExportWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Gets whether an export job is currently running.</summary>
        public bool IsExporting => _activeTask != null;

        /// <summary>Gets the result of the last completed export.</summary>
        public EngineExportResult LastResult => _lastResult;

        /// <summary>Gets the last status/error message.</summary>
        public string Feedback => _message;

        /// <summary>Gets or sets the export output root directory.</summary>
        public string OutputRoot
        {
            get => _outputRoot;
            set
            {
                _outputRoot = value ?? string.Empty;
                _outputBuffer.Write(_outputRoot);
            }
        }

        /// <summary>Gets or sets the build configuration (Release or Debug).</summary>
        public string Configuration
        {
            get => _configuration;
            set => _configuration = EngineExportService.NormalizeConfiguration(value);
        }

        /// <summary>Gets or sets the NativeAOT mode: 0 auto, 1 enabled, 2 disabled.</summary>
        public int NativeAotMode
        {
            get => _nativeAotMode;
            set => _nativeAotMode = Math.Clamp(value, 0, 2);
        }

        /// <summary>Gets or sets whether the exported app is self-contained.</summary>
        public bool SelfContained
        {
            get => _selfContained;
            set => _selfContained = value;
        }

        /// <summary>Gets or sets whether the publish output uses a single-file executable.</summary>
        public bool SingleFile
        {
            get => _singleFile;
            set => _singleFile = value;
        }

        /// <summary>Gets or sets whether publish trimming is requested.</summary>
        public bool PublishTrimmed
        {
            get => _publishTrimmed;
            set => _publishTrimmed = value;
        }

        /// <summary>Gets or sets the dotnet publish verbosity.</summary>
        public string Verbosity
        {
            get => _verbosity;
            set => _verbosity = EngineExportService.NormalizeVerbosity(value);
        }

        /// <summary>Gets or sets whether to create a zip archive of the publish output.</summary>
        public bool CreateArchive
        {
            get => _createArchive;
            set => _createArchive = value;
        }

        /// <inheritdoc />
        public void Initialize()
        {
        }

        /// <inheritdoc />
        public void Start()
        {
        }

        /// <inheritdoc />
        public void Render()
        {
            bool open = ImGui.Begin(WindowName, ImGuiWindowFlags.NoCollapse);
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.Export);
            if (!open)
            {
                ImGui.End();
                return;
            }

            PollExport();
            EnsureProject();
            RenderHeader();
            RenderOutputOptions();
            RenderBuildOptions();
            RenderTargets();
            RenderFooter();
            ImGui.End();
        }

        /// <summary>Creates an export request using the current window options.</summary>
        public EngineExportRequest CreateExportRequest(string targetId, CancellationToken cancellationToken = default)
        {
            bool? aotOverride = _nativeAotMode == 0 ? (bool?) null : _nativeAotMode == 1;
            return new EngineExportRequest
            {
                TargetId = targetId ?? string.Empty,
                ProjectFile = _projectFile,
                ProjectRoot = SpaceWork?.Project.Path ?? string.Empty,
                OutputRoot = _outputRoot,
                Configuration = _configuration,
                SelfContained = _selfContained,
                SingleFile = _singleFile,
                PublishTrimmed = _publishTrimmed,
                Verbosity = _verbosity,
                CreateArchive = _createArchive,
                NativeAotOverride = aotOverride,
                CancellationToken = cancellationToken,
                OnLog = line => _pendingLogs.Enqueue(line)
            };
        }

        /// <summary>Opens a native folder picker to choose the export output directory.</summary>
        public bool BrowseOutputDirectory()
        {
            if (OperatingSystem.IsBrowser())
            {
                SetMessage(Loc.T("Export requires the desktop dotnet SDK and cannot run inside the browser."), false);
                return false;
            }

#if ALIS_EXTENSION_IO_FILEDIALOG
            try
            {
                IFilePicker picker = FilePickerFactory.CreateFilePicker();
                string defaultPath = Directory.Exists(_outputRoot)
                    ? _outputRoot
                    : Directory.Exists(SpaceWork?.Project.Path)
                        ? SpaceWork.Project.Path
                        : null;
                FilePickerOptions options = new FilePickerOptions(Loc.T("Select Export Folder"), FileDialogType.SelectFolder)
                {
                    AllowDirectories = true,
                    DefaultPath = defaultPath
                };
                FilePickerResult result = picker.PickFolder(options);
                if (result.IsSuccess && !string.IsNullOrEmpty(result.SelectedPath))
                {
                    OutputRoot = result.SelectedPath;
                    SetMessage("Export directory selected.", false);
                    return true;
                }
            }
            catch (Exception exception)
            {
                SetMessage("Could not open the folder picker: " + exception.Message, true);
            }
#else
            SetMessage("The optional file dialog extension is not included in this build.", true);
#endif
            return false;
        }

        /// <summary>Resets the output directory to the default workspace Builds folder.</summary>
        public void ResetOutputRootToDefault()
        {
            string workspacePath = SpaceWork?.Project.Path ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(workspacePath) && Directory.Exists(workspacePath))
            {
                OutputRoot = Path.Combine(workspacePath, "Builds");
                return;
            }

            if (!string.IsNullOrEmpty(_projectFile))
            {
                string projectDirectory = Path.GetDirectoryName(_projectFile) ?? Environment.CurrentDirectory;
                OutputRoot = Path.Combine(projectDirectory, "Builds");
            }
        }

        /// <summary>Resets build configuration, AOT, packaging and verbosity options to defaults.</summary>
        public void ResetBuildOptions()
        {
            _configuration = "Release";
            _nativeAotMode = 0;
            _selfContained = true;
            _singleFile = false;
            _publishTrimmed = false;
            _verbosity = "quiet";
            _createArchive = true;
        }

        /// <summary>Opens the output folder in the host file manager when available.</summary>
        public bool OpenOutputFolder()
        {
            if (OperatingSystem.IsBrowser() || string.IsNullOrWhiteSpace(_outputRoot))
            {
                return false;
            }

            try
            {
                Directory.CreateDirectory(_outputRoot);
                Process.Start(new ProcessStartInfo
                {
                    FileName = _outputRoot,
                    UseShellExecute = true
                });
                return true;
            }
            catch (Exception exception)
            {
                SetMessage("Could not open output folder: " + exception.Message, true);
                return false;
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _outputBuffer.Dispose();
        }

        /// <summary>
        /// Ensures the project
        /// </summary>
        private void EnsureProject()
        {
            if (OperatingSystem.IsBrowser() || !string.IsNullOrEmpty(_projectFile) || !string.IsNullOrEmpty(_projectError))
            {
                return;
            }

            if (EngineExportService.ResolveEngineProject(string.Empty, out string project, out string error))
            {
                _projectFile = project;
                if (string.IsNullOrWhiteSpace(_outputRoot))
                {
                    ResetOutputRootToDefault();
                }
            }
            else
            {
                _projectError = error;
            }
        }

        /// <summary>
        /// Renders the header
        /// </summary>
        private void RenderHeader()
        {
            ImGui.TextUnformatted(Loc.T("Export / Build"));
            if (OperatingSystem.IsBrowser())
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Warning);
                ImGui.TextWrapped(Loc.T("Export requires the desktop dotnet SDK and cannot run inside the browser."));
                ImGui.PopStyleColor();
            }
            else if (!string.IsNullOrEmpty(_projectError))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                ImGui.TextWrapped(_projectError);
                ImGui.PopStyleColor();
            }
            else
            {
                ImGui.TextDisabled(_projectFile);
            }

            string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
            if (!string.IsNullOrEmpty(projectRoot))
            {
                ProjectExtensionSettings extensionSettings = ProjectExtensionStore.Load(projectRoot);
                ImGui.TextDisabled(Loc.F("Enabled {0} of {1} extensions for this project.",
                    extensionSettings.EnabledIds.Count, EngineExtensionCatalog.All.Count));
            }

            if (_activeTask != null)
            {
                if (ImGui.Button(Loc.T("Cancel") + "##exportCancel"))
                {
                    CancelExport();
                }
            }

            ImGui.Separator();
        }

        /// <summary>
        /// Renders the output options
        /// </summary>
        private void RenderOutputOptions()
        {
            EditorUi.Section(Loc.T("Output directory"));
            float reserved = 280f;
            float inputWidth = MathF.Max(180f, ImGui.GetContentRegionAvail().X - reserved);
            ImGui.SetNextItemWidth(inputWidth);
            if (_outputBuffer.InputText("##exportOutputRoot", 512))
            {
                _outputRoot = _outputBuffer.Text.Trim();
            }

            ImGui.SameLine();
            if (OperatingSystem.IsBrowser())
            {
                ImGui.BeginDisabled();
                ImGui.Button(FontAwesome5.Folder + " " + Loc.T("Browse...") + "##exportBrowseOutput");
                ImGui.EndDisabled();
            }
            else
            {
#if ALIS_EXTENSION_IO_FILEDIALOG
                if (ImGui.Button(FontAwesome5.Folder + " " + Loc.T("Browse...") + "##exportBrowseOutput"))
                {
                    BrowseOutputDirectory();
                }
#else
                ImGui.BeginDisabled();
                ImGui.Button(FontAwesome5.Folder + " " + Loc.T("Browse...") + "##exportBrowseOutput");
                ImGui.EndDisabled();
#endif
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(Loc.T("Reset default") + "##exportResetOutput"))
            {
                ResetOutputRootToDefault();
            }

            ImGui.SameLine();
            ImGui.BeginDisabled(OperatingSystem.IsBrowser() || string.IsNullOrWhiteSpace(_outputRoot));
            if (ImGui.SmallButton(FontAwesome5.FolderOpen + " " + Loc.T("Open folder") + "##exportOpenOutput"))
            {
                OpenOutputFolder();
            }

            ImGui.EndDisabled();
            ImGui.TextDisabled(Loc.F("Output: {0}", _outputRoot));
            if (!string.IsNullOrWhiteSpace(_outputRoot) && !Directory.Exists(_outputRoot) && !OperatingSystem.IsBrowser())
            {
                ImGui.TextDisabled(Loc.T("The output folder will be created when the export starts."));
            }
        }

        /// <summary>
        /// Renders the build options
        /// </summary>
        private void RenderBuildOptions()
        {
            EditorUi.Section(Loc.T("Build options"));
            ImGui.SetNextItemWidth(150f);
            if (ImGui.BeginCombo(Loc.T("Configuration") + "##exportConfiguration", _configuration))
            {
                for (int i = 0; i < ConfigurationValues.Length; i++)
                {
                    string value = ConfigurationValues[i];
                    if (ImGui.Selectable(value + "##exportConfiguration" + value,
                            string.Equals(value, _configuration, StringComparison.OrdinalIgnoreCase)))
                    {
                        _configuration = value;
                    }
                }

                ImGui.EndCombo();
            }

            if (string.Equals(_configuration, "Debug", StringComparison.Ordinal))
            {
                ImGui.SameLine();
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Warning);
                ImGui.TextWrapped(Loc.T("Debug builds are for diagnostics only and cannot be distributed."));
                ImGui.PopStyleColor();
            }

            ImGui.SetNextItemWidth(190f);
            if (ImGui.BeginCombo(Loc.T("NativeAOT") + "##exportAotMode", AotModeLabel(_nativeAotMode)))
            {
                for (int i = 0; i < AotModes.Length; i++)
                {
                    if (ImGui.Selectable(AotModeLabel(i) + "##exportAotMode" + i, i == _nativeAotMode))
                    {
                        _nativeAotMode = i;
                    }
                }

                ImGui.EndCombo();
            }

            ImGui.SameLine();
            ImGui.TextDisabled(Loc.T("Auto uses the target default."));
            ImGui.TextDisabled(Loc.T("WebAssembly targets always use NativeAOT disabled."));

            bool selfContained = _selfContained;
            if (ImGui.Checkbox(Loc.T("Self-contained") + "##exportSelfContained", ref selfContained))
            {
                _selfContained = selfContained;
            }

            ImGui.SameLine();
            bool singleFile = _singleFile;
            if (ImGui.Checkbox(Loc.T("Single-file executable") + "##exportSingleFile", ref singleFile))
            {
                _singleFile = singleFile;
            }

            ImGui.SameLine();
            bool trimmed = _publishTrimmed;
            if (ImGui.Checkbox(Loc.T("Trim unused assemblies") + "##exportTrimmed", ref trimmed))
            {
                _publishTrimmed = trimmed;
            }

            ImGui.SetNextItemWidth(150f);
            if (ImGui.BeginCombo(Loc.T("Verbosity") + "##exportVerbosity", _verbosity))
            {
                for (int i = 0; i < VerbosityValues.Length; i++)
                {
                    string value = VerbosityValues[i];
                    if (ImGui.Selectable(value + "##exportVerbosity" + i,
                            string.Equals(value, _verbosity, StringComparison.OrdinalIgnoreCase)))
                    {
                        _verbosity = value;
                    }
                }

                ImGui.EndCombo();
            }

            ImGui.SameLine();
            bool archive = _createArchive;
            if (ImGui.Checkbox(Loc.T("Archive output (.zip)") + "##exportArchive", ref archive))
            {
                _createArchive = archive;
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(Loc.T("Reset build options") + "##exportResetOptions"))
            {
                ResetBuildOptions();
            }

            if (_nativeAotMode == 1 && !_selfContained)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Warning);
                ImGui.TextWrapped("NativeAOT requires a self-contained build; AOT will be disabled for this export.");
                ImGui.PopStyleColor();
            }
        }

        /// <summary>
        /// Aots the mode label using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        private static string AotModeLabel(int mode)
        {
            switch (mode)
            {
                case 1:
                    return Loc.T("Enabled");
                case 2:
                    return Loc.T("Disabled");
                default:
                    return Loc.T("Auto (target default)");
            }
        }

        /// <summary>
        /// Renders the targets
        /// </summary>
        private void RenderTargets()
        {
            IReadOnlyList<EngineExportTarget> targets = EngineExportService.GetTargets();
            ImGui.Separator();
            float height = MathF.Min(230f, MathF.Max(120f, targets.Count * 25f + 38f));
            ImGui.BeginChild("##ExportTargets", new Vector2F(0f, height), true, ImGuiWindowFlags.HorizontalScrollbar);
            ImGui.TextDisabled(Loc.F("{0} export targets available", targets.Count));
            bool exportDisabled = OperatingSystem.IsBrowser() || string.IsNullOrEmpty(_projectFile);
            ImGui.BeginDisabled(exportDisabled);
            if (ImGui.SmallButton(FontAwesome5.Rocket + Loc.T("Export All") + "##exportAllTargets"))
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    _queue.Add(targets[i].Id);
                }

                PumpQueue();
            }

            ImGui.EndDisabled();

            ImGui.Separator();
            for (int i = 0; i < targets.Count; i++)
            {
                EngineExportTarget target = targets[i];
                ImGui.BeginDisabled(exportDisabled);
                bool clicked = ImGui.Button(FontAwesome5.FileExport + Loc.T("Export") + "##exportTarget" + target.Id);
                ImGui.EndDisabled();
                if (clicked)
                {
                    QueueExport(target.Id);
                }

                ImGui.SameLine();
                ImGui.TextUnformatted(target.DisplayName);
                ImGui.SameLine();
                ImGui.TextDisabled(target.Rid);
                ImGui.SameLine();
                ImGui.TextDisabled(target.DefaultNativeAot
                    ? Loc.T("NativeAOT")
                    : string.Equals(target.Rid, "browser-wasm", StringComparison.OrdinalIgnoreCase)
                        ? Loc.T("WebAssembly")
                        : Loc.T("Self-contained"));
                if (ImGui.IsItemHovered())
                {
                    ImGui.BeginTooltip();
                    ImGui.TextUnformatted(target.Description);
                    ImGui.EndTooltip();
                }
            }

            ImGui.EndChild();
        }

        /// <summary>
        /// Renders the footer
        /// </summary>
        private void RenderFooter()
        {
            if (!string.IsNullOrEmpty(_activeTargetId))
            {
                ImGui.TextColored(EditorTheme.Warning,
                    Loc.F("Exporting {0}...", _activeTargetId));
                ImGui.SameLine();
                ImGui.TextDisabled(_queue.Count > 0 ? Loc.F("{0} queued", _queue.Count) : string.Empty);
                ImGui.SameLine();
                if (ImGui.SmallButton(FontAwesome5.Times + Loc.T("Cancel") + "##exportCancel2"))
                {
                    CancelExport();
                }
            }
            else if (_queue.Count > 0)
            {
                PumpQueue();
            }

            if (!string.IsNullOrEmpty(_message))
            {
                if (_messageIsError)
                {
                    ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                    ImGui.TextWrapped(_message);
                    ImGui.PopStyleColor();
                }
                else
                {
                    ImGui.TextWrapped(_message);
                }
            }

            if (_lastResult != null)
            {
                if (!string.IsNullOrEmpty(_lastResult.PublishDirectory))
                {
                    ImGui.TextDisabled(Loc.F("Published: {0}", _lastResult.PublishDirectory));
                }

                if (!string.IsNullOrEmpty(_lastResult.ArchivePath))
                {
                    ImGui.TextDisabled(Loc.F("Archive: {0}", _lastResult.ArchivePath));
                }

                if (!string.IsNullOrEmpty(_lastResult.LogFilePath))
                {
                    ImGui.TextDisabled(Loc.F("Log: {0}", _lastResult.LogFilePath));
                }

                ImGui.TextDisabled(Loc.F("Duration: {0:0.0}s", _lastResult.DurationSeconds));
            }

            ImGui.Separator();
            if (ImGui.SmallButton(FontAwesome5.Trash + Loc.T("Clear Log") + "##exportClearLog"))
            {
                _logs.Clear();
                while (_pendingLogs.TryDequeue(out _))
                {
                }
            }

            ImGui.SameLine();
            ImGui.TextDisabled(Loc.F("{0} log lines", _logs.Count));
            ImGui.BeginChild("##ExportLog", new Vector2F(0f, 140f), true, ImGuiWindowFlags.HorizontalScrollbar);
            if (_logs.Count == 0)
            {
                ImGui.TextDisabled(Loc.T("Export log is empty."));
            }
            else
            {
                for (int i = 0; i < _logs.Count; i++)
                {
                    string line = _logs[i];
                    if (line.StartsWith("error", StringComparison.OrdinalIgnoreCase) ||
                        line.IndexOf(": error ", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        ImGui.TextColored(EditorTheme.Error, line);
                    }
                    else if (line.StartsWith("[export]", StringComparison.OrdinalIgnoreCase))
                    {
                        ImGui.TextColored(EditorTheme.Info, line);
                    }
                    else
                    {
                        ImGui.TextUnformatted(line);
                    }
                }
            }

            if (_scrollToBottom)
            {
                _scrollToBottom = false;
                ImGui.SetScrollHereY(1f);
            }

            ImGui.EndChild();
        }

        /// <summary>
        /// Queues the export using the specified target id
        /// </summary>
        /// <param name="targetId">The target id</param>
        private void QueueExport(string targetId)
        {
            if (OperatingSystem.IsBrowser() || string.IsNullOrWhiteSpace(targetId))
            {
                return;
            }

            _queue.Add(targetId);
            PumpQueue();
        }

        /// <summary>
        /// Pumps the queue
        /// </summary>
        private void PumpQueue()
        {
            if (OperatingSystem.IsBrowser() || _activeTask != null || _queue.Count == 0 || string.IsNullOrEmpty(_projectFile))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_outputRoot))
            {
                ResetOutputRootToDefault();
            }

            string targetId = _queue[0];
            _queue.RemoveAt(0);
            _activeTargetId = targetId;
            _lastResult = null;
            _activeCts = new CancellationTokenSource();
            EngineExportTarget target = EngineExportService.FindTarget(targetId);
            string title = target != null
                ? Loc.F("Building {0}", target.DisplayName)
                : Loc.F("Building {0}", targetId);
            string detail = string.IsNullOrEmpty(_projectFile)
                ? targetId
                : _projectFile + "  ·  " + targetId;
            _activeExportLogCount = 0;
            lock (_exportProcessGate)
            {
                _activeExportProcess = null;
                _activeExportPaused = false;
            }

            BackgroundProcess process = SpaceWork?.BackgroundProcesses?.Begin(title,
                Loc.T("Preparing build..."), detail, true, true, OnActiveExportPauseChanged);
            _activeProcessId = process != null ? process.Id : 0;
            EngineExportRequest request = CreateExportRequest(targetId, _activeCts.Token);
            request.OnProcessStarted = HandleExportProcessStarted;
            Action<string> baseLog = request.OnLog;
            request.OnLog = line =>
            {
                baseLog?.Invoke(line);
                UpdateActiveExportProcessFromLog(line);
            };
            _activeTask = EngineExportService.ExportAsync(request);
        }

        /// <summary>Stores the started dotnet process and applies a pending pause request.</summary>
        private void HandleExportProcessStarted(Process process)
        {
            bool paused;
            lock (_exportProcessGate)
            {
                _activeExportProcess = process;
                paused = _activeExportPaused;
            }

            if (paused && process != null)
            {
                EngineExportService.TrySetProcessPaused(process, true);
            }
        }

        /// <summary>Updates the background process entry from dotnet publish output lines.</summary>
        private void UpdateActiveExportProcessFromLog(string line)
        {
            int processId = _activeProcessId;
            if (processId == 0 || string.IsNullOrWhiteSpace(line))
            {
                return;
            }

            string detail = line.Trim();
            if (detail.Length > 190)
            {
                detail = detail.Substring(0, 187) + "...";
            }

            int count = Interlocked.Increment(ref _activeExportLogCount);
            float progress = Math.Clamp(0.10f + (count * 0.015f), 0.10f, 0.88f);
            SpaceWork?.BackgroundProcesses?.Update(processId, progress, Loc.T("Building project..."), detail, false);
        }

        /// <summary>Pauses or resumes the active dotnet publish process.</summary>
        private void OnActiveExportPauseChanged(bool paused)
        {
            Process process;
            int processId = _activeProcessId;
            lock (_exportProcessGate)
            {
                _activeExportPaused = paused;
                process = _activeExportProcess;
            }

            if (processId != 0)
            {
                SpaceWork?.BackgroundProcesses?.Update(processId,
                    status: paused ? Loc.T("Build paused.") : Loc.T("Building project..."));
            }

            if (process != null)
            {
                EngineExportService.TrySetProcessPaused(process, paused);
            }
        }

        /// <summary>Marks the active background process finished with the export result.</summary>
        private void FinishActiveExportProcess(EngineExportResult result)
        {
            int processId = _activeProcessId;
            _activeProcessId = 0;
            lock (_exportProcessGate)
            {
                _activeExportProcess = null;
                _activeExportPaused = false;
            }

            if (processId == 0)
            {
                return;
            }

            BackgroundProcessCenter processes = SpaceWork?.BackgroundProcesses;
            if (processes == null)
            {
                return;
            }

            if (result == null)
            {
                processes.Fail(processId, Loc.T("Build failed."));
            }
            else if (result.Success)
            {
                processes.Complete(processId, result.Message);
            }
            else if (result.Cancelled)
            {
                processes.Cancel(processId, result.Message);
            }
            else
            {
                processes.Fail(processId, result.Message);
            }
        }

        /// <summary>
        /// Polls the export
        /// </summary>
        private void PollExport()
        {
            DrainPendingLogs();
            if (_activeTask == null || !_activeTask.IsCompleted)
            {
                return;
            }

            EngineExportResult result;
            try
            {
                result = _activeTask.GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                result = new EngineExportResult {Success = false, Message = exception.Message};
            }

            _lastResult = result;
            _message = result.Message;
            _messageIsError = !result.Success;
            string status = result.Success
                ? Loc.F("Exported {0}.", result.TargetId)
                : Loc.F("Export failed: {0}", result.Message);
            SpaceWork?.Editor?.SetStatus(status);
            SpaceWork?.ConsoleWindow?.WriteLine(status, !result.Success);
            FinishActiveExportProcess(result);
            NotifyBuildResult(result.Success);

            _activeTask = null;
            _activeTargetId = string.Empty;
            _activeCts?.Dispose();
            _activeCts = null;
            DrainPendingLogs();
            PumpQueue();
        }

        /// <summary>Publishes the build completion/failure notification shown in the timeline.</summary>
        internal void NotifyBuildResult(bool success)
        {
            DateTimeOffset completedAt = DateTimeOffset.Now;
            string completedTime = completedAt.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            SpaceWork?.Notifications?.Add(
                success ? NotificationSeverity.Success : NotificationSeverity.Error,
                success
                    ? Loc.F("Build completed at {0}", completedTime)
                    : Loc.F("Build failed at {0}", completedTime),
                "Build", NotificationTarget.Export, completedAt);
        }

        /// <summary>
        /// Cancels the export
        /// </summary>
        private void CancelExport()
        {
            _queue.Clear();
            if (_activeProcessId != 0)
            {
                SpaceWork?.BackgroundProcesses?.Update(_activeProcessId,
                    status: Loc.T("Cancelling build..."));
            }

            try
            {
                _activeCts?.Cancel();
            }
            catch
            {
                // Cancellation is best-effort.
            }
        }

        /// <summary>
        /// Drains the pending logs
        /// </summary>
        private void DrainPendingLogs()
        {
            bool added = false;
            while (_pendingLogs.TryDequeue(out string line))
            {
                _logs.Add(line);
                added = true;
                if (_logs.Count > 600)
                {
                    _logs.RemoveAt(0);
                }
            }

            if (added)
            {
                _scrollToBottom = true;
            }
        }

        /// <summary>
        /// Sets the message using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        /// <param name="isError">The is error</param>
        private void SetMessage(string message, bool isError)
        {
            _message = message ?? string.Empty;
            _messageIsError = isError;
        }
    }
}
