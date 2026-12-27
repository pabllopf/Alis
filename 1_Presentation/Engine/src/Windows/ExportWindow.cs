using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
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

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Engine export/build window: lists desktop and web targets, starts asynchronous
    ///     <c>dotnet publish</c> jobs, packages archives and streams the build log.
    /// </summary>
    public class ExportWindow : IWindow
    {
        /// <summary>Window title.</summary>
        public static string WindowName => $"{FontAwesome5.FileExport} {Loc.T("Export")}###ExportWindow";

        private readonly ConcurrentQueue<string> _pendingLogs = new ConcurrentQueue<string>();
        private readonly List<string> _logs = new List<string>(256);
        private readonly List<string> _queue = new List<string>();
        private Task<EngineExportResult> _activeTask;
        private CancellationTokenSource _activeCts;
        private string _activeTargetId = string.Empty;
        private EngineExportResult _lastResult;
        private string _message = string.Empty;
        private bool _messageIsError;
        private bool _createArchive = true;
        private bool _scrollToBottom;
        private string _projectFile = string.Empty;
        private string _projectError = string.Empty;
        private string _outputRoot = string.Empty;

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
            if (!ImGui.Begin(WindowName, ImGuiWindowFlags.NoCollapse))
            {
                ImGui.End();
                return;
            }

            PollExport();
            EnsureProject();
            RenderHeader();
            RenderTargets();
            RenderFooter();
            ImGui.End();
        }

        private void EnsureProject()
        {
            if (!string.IsNullOrEmpty(_projectFile) || !string.IsNullOrEmpty(_projectError))
            {
                return;
            }

            if (EngineExportService.ResolveEngineProject(string.Empty, out string project, out string error))
            {
                _projectFile = project;
                string projectDirectory = Path.GetDirectoryName(project) ?? Environment.CurrentDirectory;
                string workspacePath = SpaceWork?.Project.Path ?? string.Empty;
                _outputRoot = !string.IsNullOrWhiteSpace(workspacePath) && Directory.Exists(workspacePath)
                    ? Path.Combine(workspacePath, "Builds")
                    : Path.Combine(projectDirectory, "Builds");
            }
            else
            {
                _projectError = error;
            }
        }

        private void RenderHeader()
        {
            ImGui.TextUnformatted(Loc.T("Export / Build"));
            if (!string.IsNullOrEmpty(_projectError))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                ImGui.TextWrapped(_projectError);
                ImGui.PopStyleColor();
            }
            else
            {
                ImGui.TextDisabled(_projectFile);
                ImGui.TextDisabled(Loc.F("Output: {0}", _outputRoot));
            }

            string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
            if (!string.IsNullOrEmpty(projectRoot))
            {
                ProjectExtensionSettings extensionSettings = ProjectExtensionStore.Load(projectRoot);
                ImGui.TextDisabled(Loc.F("Enabled {0} of {1} extensions for this project.",
                    extensionSettings.EnabledIds.Count, EngineExtensionCatalog.All.Count));
            }

            bool archive = _createArchive;
            if (ImGui.Checkbox(Loc.T("Archive output (.zip)") + "##exportArchive", ref archive))
            {
                _createArchive = archive;
            }

            ImGui.SameLine();
            ImGui.TextDisabled(Loc.T("NativeAOT is enabled automatically for native host targets."));
            if (_activeTask != null)
            {
                ImGui.SameLine();
                if (ImGui.Button(Loc.T("Cancel") + "##exportCancel"))
                {
                    CancelExport();
                }
            }

            ImGui.Separator();
        }

        private void RenderTargets()
        {
            IReadOnlyList<EngineExportTarget> targets = EngineExportService.GetTargets();
            float height = MathF.Min(290f, MathF.Max(150f, targets.Count * 27f + 42f));
            ImGui.BeginChild("##ExportTargets", new Vector2F(0f, height), true, ImGuiWindowFlags.HorizontalScrollbar);
            ImGui.TextDisabled(Loc.F("{0} export targets available", targets.Count));
            ImGui.BeginDisabled(string.IsNullOrEmpty(_projectFile));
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
                ImGui.BeginDisabled(string.IsNullOrEmpty(_projectFile));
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
            ImGui.BeginChild("##ExportLog", new Vector2F(0f, 150f), true, ImGuiWindowFlags.HorizontalScrollbar);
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

        private void QueueExport(string targetId)
        {
            if (string.IsNullOrWhiteSpace(targetId))
            {
                return;
            }

            _queue.Add(targetId);
            PumpQueue();
        }

        private void PumpQueue()
        {
            if (_activeTask != null || _queue.Count == 0 || string.IsNullOrEmpty(_projectFile))
            {
                return;
            }

            string targetId = _queue[0];
            _queue.RemoveAt(0);
            _activeTargetId = targetId;
            _lastResult = null;
            _activeCts = new CancellationTokenSource();
            EngineExportRequest request = new EngineExportRequest
            {
                TargetId = targetId,
                ProjectFile = _projectFile,
                ProjectRoot = SpaceWork?.Project.Path ?? string.Empty,
                OutputRoot = _outputRoot,
                CreateArchive = _createArchive,
                CancellationToken = _activeCts.Token,
                OnLog = line => _pendingLogs.Enqueue(line)
            };
            _activeTask = EngineExportService.ExportAsync(request);
        }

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

            _activeTask = null;
            _activeTargetId = string.Empty;
            _activeCts?.Dispose();
            _activeCts = null;
            DrainPendingLogs();
            PumpQueue();
        }

        private void CancelExport()
        {
            _queue.Clear();
            try
            {
                _activeCts?.Cancel();
            }
            catch
            {
                // Cancellation is best-effort.
            }
        }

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
    }
}
