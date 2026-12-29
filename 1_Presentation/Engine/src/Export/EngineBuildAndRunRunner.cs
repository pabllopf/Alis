// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EngineBuildAndRunRunner.cs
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
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Export
{
    /// <summary>
    ///     Builds the selected export target for the toolbar run button, tracks it as a background
    ///     process and launches the published desktop executable when the target matches the host.
    /// </summary>
    internal sealed class EngineBuildAndRunRunner
    {
        /// <summary>The owning space work.</summary>
        private readonly SpaceWork _spaceWork;

        /// <summary>Guards the active build process state.</summary>
        private readonly object _processGate = new object();

        /// <summary>The active build task.</summary>
        private Task<EngineExportResult> _activeTask;

        /// <summary>The active cancellation source.</summary>
        private CancellationTokenSource _activeCts;

        /// <summary>The active target.</summary>
        private EngineExportTarget _activeTarget;

        /// <summary>The active publish process.</summary>
        private Process _activeProcess;

        /// <summary>The background process identifier.</summary>
        private int _processId;

        /// <summary>Whether the active publish process is paused.</summary>
        private bool _paused;

        /// <summary>Number of build log lines received for the active build.</summary>
        private int _logCount;

        /// <summary>
        ///     Initializes a new runner for the supplied workspace.
        /// </summary>
        public EngineBuildAndRunRunner(SpaceWork spaceWork)
        {
            _spaceWork = spaceWork;
        }

        /// <summary>Gets or sets the export delegate used to run the build (overridable in tests).</summary>
        internal Func<EngineExportRequest, Task<EngineExportResult>> ExportHandler { get; set; } = DefaultExport;

        /// <summary>Gets whether a build task is active.</summary>
        public bool IsRunning => _activeTask != null;

        /// <summary>Gets the target identifier of the active or most recent build.</summary>
        public string ActiveTargetId { get; private set; } = string.Empty;

        /// <summary>Gets the most recently completed build result.</summary>
        public EngineExportResult LastResult { get; private set; }

        /// <summary>Gets the executable path launched after the most recent successful build.</summary>
        public string LastLaunchedExecutable { get; private set; } = string.Empty;

        /// <summary>Gets whether the most recent successful build launched its executable.</summary>
        public bool LastLaunchSucceeded { get; private set; }

        /// <summary>Gets the most recent launch or build error.</summary>
        public string LastError { get; private set; } = string.Empty;

        /// <summary>
        ///     Starts building and launching the selected target in the background.
        /// </summary>
        public bool BuildAndRun(string targetId)
        {
            if (IsRunning)
            {
                ReportError(Loc.T("A build is already running."));
                return false;
            }

            if (OperatingSystem.IsBrowser())
            {
                ReportError(Loc.T("Export requires the desktop dotnet SDK and cannot run inside the browser."));
                return false;
            }

            EngineExportTarget target = EngineExportService.FindTarget(targetId);
            if (target == null)
            {
                ReportError(Loc.F("Unknown export target: {0}", targetId ?? string.Empty));
                return false;
            }

            if (!EngineExportService.ResolveEngineProject(string.Empty, out string projectFile, out string error))
            {
                ReportError(error);
                return false;
            }

            string outputRoot = ResolveOutputRoot(projectFile);
            CancellationTokenSource cts = new CancellationTokenSource();
            EngineExportRequest request = new EngineExportRequest
            {
                TargetId = target.Id,
                ProjectFile = projectFile,
                ProjectRoot = _spaceWork != null ? _spaceWork.Project.Path ?? string.Empty : string.Empty,
                OutputRoot = outputRoot,
                Configuration = "Release",
                SelfContained = true,
                SingleFile = false,
                PublishTrimmed = false,
                Verbosity = "minimal",
                CreateArchive = false,
                CancellationToken = cts.Token
            };

            ActiveTargetId = target.Id;
            LastResult = null;
            LastLaunchedExecutable = string.Empty;
            LastLaunchSucceeded = false;
            LastError = string.Empty;
            _activeTarget = target;
            _activeCts = cts;
            _logCount = 0;
            lock (_processGate)
            {
                _activeProcess = null;
                _paused = false;
            }

            string detail = projectFile + "  ·  " + target.Rid;
            BackgroundProcess process = _spaceWork?.BackgroundProcesses?.Begin(
                Loc.F("Building {0}", target.DisplayName),
                Loc.T("Building project..."),
                detail,
                true,
                true,
                OnPauseChanged);
            _processId = process != null ? process.Id : 0;
            request.OnProcessStarted = OnProcessStarted;
            request.OnLog = OnBuildLog;

            string message = Loc.F("Building {0} ({1})...", target.DisplayName, target.Rid);
            _spaceWork?.Editor?.SetStatus(message);
            _spaceWork?.ConsoleWindow?.WriteLine(message, false);
            try
            {
                _activeTask = ExportHandler(request);
            }
            catch (Exception exception)
            {
                _activeTask = Task.FromResult(new EngineExportResult
                {
                    TargetId = target.Id,
                    Rid = target.Rid,
                    Success = false,
                    Message = exception.Message
                });
            }

            return true;
        }

        /// <summary>
        ///     Polls the active build and launches the published executable when it completes.
        ///     Call once per editor frame on the UI thread.
        /// </summary>
        public void Poll()
        {
            Task<EngineExportResult> task = _activeTask;
            if (task == null || !task.IsCompleted)
            {
                return;
            }

            EngineExportResult result;
            try
            {
                result = task.GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                result = new EngineExportResult
                {
                    Success = false,
                    Message = exception.Message,
                    TargetId = _activeTarget?.Id ?? string.Empty,
                    Rid = _activeTarget?.Rid ?? string.Empty
                };
            }

            EngineExportTarget target = _activeTarget;
            _activeTask = null;
            _activeTarget = null;
            _activeCts?.Dispose();
            _activeCts = null;
            int processId = _processId;
            _processId = 0;
            lock (_processGate)
            {
                _activeProcess = null;
                _paused = false;
            }

            FinishBackgroundProcess(processId, result);
            LastResult = result;
            string status;
            bool isError;
            if (result == null || !result.Success)
            {
                LastLaunchSucceeded = false;
                LastError = result?.Message ?? Loc.T("Build failed.");
                status = Loc.F("Build failed: {0}", LastError);
                isError = true;
            }
            else if (target == null)
            {
                LastLaunchSucceeded = false;
                LastError = Loc.T("No build target is selected.");
                status = Loc.F("Build failed: {0}", LastError);
                isError = true;
            }
            else if (TryLaunchPublished(target, result, out string executablePath, out string launchError))
            {
                LastLaunchedExecutable = executablePath;
                LastLaunchSucceeded = true;
                LastError = string.Empty;
                status = Loc.F("Built and launched {0}.", target.DisplayName);
                isError = false;
            }
            else
            {
                LastLaunchSucceeded = false;
                LastError = launchError;
                status = Loc.F("Built {0}, but could not launch it: {1}", target.DisplayName, launchError);
                isError = true;
            }

            _spaceWork?.Editor?.SetStatus(status);
            _spaceWork?.ConsoleWindow?.WriteLine(status, isError);
            _spaceWork?.Notifications?.Add(
                isError ? NotificationSeverity.Error : NotificationSeverity.Success,
                status,
                "Build",
                NotificationTarget.Export);
        }

        /// <summary>
        ///     Resolves the published executable for a successful host desktop build.
        /// </summary>
        internal static bool TryFindPublishedExecutable(EngineExportTarget target, EngineExportResult result,
            out string executablePath, out string error)
        {
            executablePath = string.Empty;
            error = string.Empty;
            if (target == null || result == null || !result.Success || string.IsNullOrWhiteSpace(result.PublishDirectory))
            {
                error = Loc.T("The build did not produce a publish directory.");
                return false;
            }

            if (target.Platform != EngineExportPlatform.Windows &&
                target.Platform != EngineExportPlatform.MacOS &&
                target.Platform != EngineExportPlatform.Linux)
            {
                error = Loc.F("{0} builds cannot be launched from the desktop toolbar.", target.DisplayName);
                return false;
            }

            string hostRid = EngineExportService.GetHostRid();
            if (!string.Equals(target.Rid, hostRid, StringComparison.OrdinalIgnoreCase))
            {
                error = Loc.F("Target {0} cannot run on this host ({1}).", target.Rid, hostRid);
                return false;
            }

            string executableName = "Alis.App.Engine" + (OperatingSystem.IsWindows() ? ".exe" : string.Empty);
            string candidate = Path.Combine(result.PublishDirectory, executableName);
            if (!File.Exists(candidate))
            {
                error = Loc.F("Published executable was not found: {0}", candidate);
                return false;
            }

            executablePath = candidate;
            return true;
        }

        /// <summary>
        ///     Launches the published executable for a successful host desktop build.
        /// </summary>
        internal static bool TryLaunchPublished(EngineExportTarget target, EngineExportResult result,
            out string executablePath, out string error)
        {
            if (!TryFindPublishedExecutable(target, result, out executablePath, out error))
            {
                return false;
            }

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = executablePath,
                    WorkingDirectory = Path.GetDirectoryName(executablePath) ?? string.Empty,
                    UseShellExecute = false
                };
                Process started = Process.Start(startInfo);
                started?.Dispose();
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                executablePath = string.Empty;
                return false;
            }
        }

        /// <summary>Runs the default asynchronous export.</summary>
        private static Task<EngineExportResult> DefaultExport(EngineExportRequest request)
        {
            return Task.Run(() => EngineExportService.ExportAsync(request));
        }

        /// <summary>Resolves the output root for toolbar builds.</summary>
        private string ResolveOutputRoot(string projectFile)
        {
            string configured = _spaceWork?.ExportWindow?.OutputRoot;
            if (!string.IsNullOrWhiteSpace(configured))
            {
                return configured;
            }

            string workspacePath = _spaceWork != null ? _spaceWork.Project.Path : null;
            if (!string.IsNullOrWhiteSpace(workspacePath) && Directory.Exists(workspacePath))
            {
                return Path.Combine(workspacePath, "Builds");
            }

            string projectDirectory = Path.GetDirectoryName(projectFile) ?? Environment.CurrentDirectory;
            return Path.Combine(projectDirectory, "Builds");
        }

        /// <summary>Stores the started publish process and applies any pending pause state.</summary>
        private void OnProcessStarted(Process process)
        {
            bool paused;
            lock (_processGate)
            {
                _activeProcess = process;
                paused = _paused;
            }

            if (paused && process != null)
            {
                EngineExportService.TrySetProcessPaused(process, true);
            }
        }

        /// <summary>Updates the background process from publish log lines.</summary>
        private void OnBuildLog(string line)
        {
            int processId = _processId;
            if (processId == 0 || string.IsNullOrWhiteSpace(line))
            {
                return;
            }

            string detail = line.Trim();
            if (detail.Length > 190)
            {
                detail = detail.Substring(0, 187) + "...";
            }

            int count = Interlocked.Increment(ref _logCount);
            float progress = Math.Clamp(0.10f + (count * 0.015f), 0.10f, 0.88f);
            _spaceWork?.BackgroundProcesses?.Update(processId, progress, Loc.T("Building project..."), detail, false);
        }

        /// <summary>Pauses or resumes the active publish process.</summary>
        private void OnPauseChanged(bool paused)
        {
            Process process;
            int processId = _processId;
            lock (_processGate)
            {
                _paused = paused;
                process = _activeProcess;
            }

            if (processId != 0)
            {
                _spaceWork?.BackgroundProcesses?.Update(processId,
                    status: paused ? Loc.T("Build paused.") : Loc.T("Building project..."));
            }

            if (process != null)
            {
                EngineExportService.TrySetProcessPaused(process, paused);
            }
        }

        /// <summary>Marks the tracked background process complete, cancelled or failed.</summary>
        private void FinishBackgroundProcess(int processId, EngineExportResult result)
        {
            if (processId == 0)
            {
                return;
            }

            BackgroundProcessCenter processes = _spaceWork?.BackgroundProcesses;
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

        /// <summary>Reports a synchronous build/run error through the editor status and console.</summary>
        private void ReportError(string message)
        {
            LastError = message ?? string.Empty;
            _spaceWork?.Editor?.SetStatus(LastError);
            _spaceWork?.ConsoleWindow?.WriteLine(LastError, true);
        }
    }
}
