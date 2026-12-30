// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EditorInstallationSection.cs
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
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Hub.Entities;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Hub.Sections
{
    /// <summary>
    ///     The editor installation section: asynchronous release discovery, installed editor scanning,
    ///     safe installation launching, cross-platform folder/terminal actions and confirmed deletion.
    /// </summary>
    /// <seealso cref="ASection" />
    public class EditorInstallationSection : ASection
    {
        /// <summary>
        /// The manager
        /// </summary>
        private readonly HubEditorInstallationManager _manager;
        /// <summary>
        /// The release service
        /// </summary>
        private readonly HubReleaseService _releaseService;
        /// <summary>
        /// The owns release service
        /// </summary>
        private readonly bool _ownsReleaseService;
        /// <summary>
        /// The hub release info
        /// </summary>
        private readonly List<HubReleaseInfo> _releases = new List<HubReleaseInfo>();
        /// <summary>
        /// The last scale
        /// </summary>
        private float _lastScale = 1f;

        /// <summary>
        /// The installed versions discovered under the editor installation root.
        /// </summary>
        private List<InstalledVersion> installedVersions = new List<InstalledVersion>();

        /// <summary>
        ///     The is visible
        /// </summary>
        public bool IsVisible;

        /// <summary>
        ///     The selected version index
        /// </summary>
        internal int selectedVersionIndex;

        /// <summary>
        ///     The available release tags in descending order.
        /// </summary>
        internal string[] versions = Array.Empty<string>();

        /// <summary>
        /// The versions loaded
        /// </summary>
        private bool versionsLoaded;
        /// <summary>
        /// The release loading
        /// </summary>
        private bool _releaseLoading;
        /// <summary>
        /// The release error
        /// </summary>
        private bool _releaseError;
        /// <summary>
        /// The empty
        /// </summary>
        private string _releaseStatus = string.Empty;
        /// <summary>
        /// The release task
        /// </summary>
        private Task<HubReleaseFetchResult> _releaseTask;
        /// <summary>
        /// The release cancellation
        /// </summary>
        private CancellationTokenSource _releaseCancellation;
        /// <summary>
        /// The install popup requested
        /// </summary>
        private bool _installPopupRequested;
        /// <summary>
        /// The empty
        /// </summary>
        private string _feedback = string.Empty;
        /// <summary>
        /// The feedback is error
        /// </summary>
        private bool _feedbackIsError;
        /// <summary>
        /// The pending delete
        /// </summary>
        private InstalledVersion _pendingDelete;
        /// <summary>
        /// The delete popup requested
        /// </summary>
        private bool _deletePopupRequested;
        /// <summary>
        /// The delete modal open
        /// </summary>
        private bool _deleteModalOpen;

        /// <summary>
        ///     Initializes a new instance of the <see cref="EditorInstallationSection" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public EditorInstallationSection(SpaceWork spaceWork) : this(spaceWork, new HubEditorInstallationManager(),
            new HubReleaseService(), true)
        {
        }

        /// <summary>Initializes the section with explicit services for tests and shared Hub wiring.</summary>
        internal EditorInstallationSection(SpaceWork spaceWork, HubEditorInstallationManager manager,
            HubReleaseService releaseService, bool ownsReleaseService = false) : base(spaceWork)
        {
            _manager = manager ?? new HubEditorInstallationManager();
            if (releaseService == null)
            {
                _releaseService = new HubReleaseService();
                _ownsReleaseService = true;
            }
            else
            {
                _releaseService = releaseService;
                _ownsReleaseService = ownsReleaseService;
            }
        }

        /// <summary>Gets the installation manager used by this section.</summary>
        internal HubEditorInstallationManager Manager => _manager;

        /// <summary>Gets the currently installed editor builds.</summary>
        internal IReadOnlyList<InstalledVersion> InstalledVersions => installedVersions;

        /// <summary>Gets the downloaded release metadata.</summary>
        internal IReadOnlyList<HubReleaseInfo> AvailableReleases => _releases;

        /// <summary>Gets whether a release request is currently running.</summary>
        internal bool IsLoadingReleases => _releaseLoading;

        /// <summary>Gets the last release request status message.</summary>
        internal string ReleaseStatus => _releaseStatus;

        /// <summary>Gets whether the last release request failed.</summary>
        internal bool ReleaseError => _releaseError;

        /// <summary>Gets the last operation feedback message.</summary>
        internal string Feedback => _feedback;

        /// <summary>Gets whether the last feedback message is an error.</summary>
        internal bool FeedbackIsError => _feedbackIsError;

        /// <summary>Gets the pending installation awaiting deletion confirmation.</summary>
        internal InstalledVersion PendingDelete => _pendingDelete;

        /// <summary>
        ///     Installs the new version
        /// </summary>
        private void InstallNewVersion()
        {
            RequestInstallPopup();
        }

        /// <summary>Opens the install modal on the next render and starts a non-blocking release fetch.</summary>
        internal void RequestInstallPopup()
        {
            _installPopupRequested = true;
            IsVisible = true;
            EnsureVersionsLoaded();
        }

        /// <summary>
        /// Ensures the versions loaded
        /// </summary>
        private void EnsureVersionsLoaded()
        {
            if (OperatingSystem.IsBrowser())
            {
                versions = Array.Empty<string>();
                versionsLoaded = false;
                _releaseStatus = Loc.T("Installing editors is unavailable in the browser host.");
                _releaseError = true;
                return;
            }

            if (_releaseTask != null || _releaseLoading)
            {
                return;
            }

            if (versionsLoaded && versions.Length > 0)
            {
                return;
            }

            BeginReleaseFetch();
        }

        /// <summary>Starts an asynchronous release fetch without blocking the UI thread.</summary>
        internal void BeginReleaseFetch()
        {
            if (OperatingSystem.IsBrowser())
            {
                _releaseStatus = Loc.T("Installing editors is unavailable in the browser host.");
                _releaseError = true;
                return;
            }

            if (_releaseTask != null)
            {
                return;
            }

            _releaseCancellation?.Dispose();
            _releaseCancellation = new CancellationTokenSource();
            _releaseLoading = true;
            _releaseError = false;
            _releaseStatus = Loc.T("Loading available versions...");
            _releaseTask = _releaseService.FetchReleasesAsync(_releaseCancellation.Token);
        }

        /// <summary>Cancels any in-flight release request.</summary>
        internal void CancelReleaseFetch()
        {
            try
            {
                _releaseCancellation?.Cancel();
            }
            catch
            {
                // Cancellation is best-effort.
            }
        }

        /// <summary>Clears cached releases and starts a fresh non-blocking request (retry path).</summary>
        internal void RefreshAvailableVersions()
        {
            CancelReleaseFetch();
            _releaseTask = null;
            _releaseCancellation?.Dispose();
            _releaseCancellation = null;
            _releaseLoading = false;
            versionsLoaded = false;
            versions = Array.Empty<string>();
            _releases.Clear();
            selectedVersionIndex = 0;
            BeginReleaseFetch();
        }

        /// <summary>Waits for the current release request, if any, and applies its result.</summary>
        internal async Task WaitForReleaseFetchAsync()
        {
            Task<HubReleaseFetchResult> task = _releaseTask;
            if (task != null)
            {
                await task.ConfigureAwait(false);
            }

            PollReleaseFetch();
        }

        /// <summary>
        /// Polls the release fetch
        /// </summary>
        private void PollReleaseFetch()
        {
            if (_releaseTask == null || !_releaseTask.IsCompleted)
            {
                return;
            }

            Task<HubReleaseFetchResult> task = _releaseTask;
            _releaseTask = null;
            HubReleaseFetchResult result;
            try
            {
                result = task.GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                result = new HubReleaseFetchResult {Error = Loc.T("Release request failed: ") + exception.Message};
            }

            _releaseLoading = false;
            if (!result.Success)
            {
                _releaseError = true;
                _releaseStatus = string.IsNullOrWhiteSpace(result.Error)
                    ? Loc.T("Could not load available versions.")
                    : result.Error;
                versions = Array.Empty<string>();
                versionsLoaded = false;
                return;
            }

            _releases.Clear();
            List<string> tags = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < result.Releases.Count; i++)
            {
                HubReleaseInfo release = result.Releases[i];
                if (release == null || release.Draft || string.IsNullOrWhiteSpace(release.Tag))
                {
                    continue;
                }

                _releases.Add(release);
                if (seen.Add(release.Tag.Trim()))
                {
                    tags.Add(release.Tag.Trim());
                }
            }

            versions = tags.ToArray();
            versionsLoaded = true;
            _releaseError = false;
            if (versions.Length == 0)
            {
                _releaseStatus = Loc.T("No published versions were found.");
            }
            else
            {
                selectedVersionIndex = Math.Clamp(selectedVersionIndex, 0, versions.Length - 1);
                _releaseStatus = Loc.F("Loaded {0} available version(s).", versions.Length);
            }
        }

        /// <summary>Poll for fetch completion before rendering, if a fetch is pending.</summary>
        internal void Update()
        {
            PollReleaseFetch();
        }

        /// <summary>
        ///     Renders the install new version popup
        /// </summary>
        internal void RenderInstallNewVersionPopup()
        {
            PollReleaseFetch();
            if (_installPopupRequested)
            {
                _installPopupRequested = false;
                IsVisible = true;
                ImGui.OpenPopup(Loc.T("Install New Version"));
            }

            if (!IsVisible && !_releaseLoading && !ImGui.IsPopupOpen(Loc.T("Install New Version")))
            {
                return;
            }

            float scale = _lastScale <= 0f ? 1f : _lastScale;
            ImGui.SetNextWindowSize(new Vector2F(600f, 400f));
            ImGui.SetNextWindowPos(new Vector2F(ImGui.GetIo().DisplaySize.X / 2 - 300f,
                ImGui.GetIo().DisplaySize.Y / 2 - 200f));
            if (!ImGui.BeginPopupModal(Loc.T("Install New Version"), ref IsVisible,
                    ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove))
            {
                return;
            }

            if (OperatingSystem.IsBrowser())
            {
                ImGui.TextWrapped(Loc.T("Installing editors is unavailable in the browser host."));
                ImGui.Separator();
                if (HubUi.SecondaryButton(Loc.T("Close"), "installCloseBrowser", 100f * scale, 30f * scale))
                {
                    IsVisible = false;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
                return;
            }

            if (_releaseLoading)
            {
                ImGui.TextWrapped(Loc.T("Loading available versions..."));
                ImGui.Spacing();
                if (HubUi.SecondaryButton(Loc.T("Cancel"), "cancelReleaseFetch", 100f * scale, 30f * scale))
                {
                    CancelReleaseFetch();
                    IsVisible = false;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
                return;
            }

            if (!string.IsNullOrEmpty(_releaseStatus))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, _releaseError ? EditorTheme.Error : EditorTheme.TextSecondary);
                ImGui.TextWrapped(_releaseStatus);
                ImGui.PopStyleColor();
            }

            if (versions.Length == 0)
            {
                ImGui.Separator();
                if (HubUi.SecondaryButton(Loc.T("Retry"), "retryReleases", 100f * scale, 30f * scale))
                {
                    RefreshAvailableVersions();
                }

                ImGui.SameLine();
                if (HubUi.SecondaryButton(Loc.T("Close"), "installCloseEmpty", 100f * scale, 30f * scale))
                {
                    IsVisible = false;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
                return;
            }

            selectedVersionIndex = Math.Clamp(selectedVersionIndex, 0, versions.Length - 1);
            float listHeight = MathF.Min(190f * scale, MathF.Max(56f * scale, versions.Length * 34f * scale));
            ImGui.BeginChild("##InstallVersionsList", new Vector2F(0f, listHeight), true, ImGuiWindowFlags.None);
            for (int i = 0; i < versions.Length; i++)
            {
                HubReleaseInfo item = FindRelease(versions[i]);
                bool selected = i == selectedVersionIndex;
                string label = FontAwesome5.Tag + "  " + versions[i] +
                               (item != null && !string.IsNullOrEmpty(item.Name) && !string.Equals(item.Name, versions[i],
                                   StringComparison.OrdinalIgnoreCase)
                                   ? "  ·  " + item.Name
                                   : string.Empty);
                if (ImGui.Selectable(label + "##installVersion" + i, selected,
                        ImGuiSelectableFlags.None, new Vector2F(0f, 28f * scale)))
                {
                    selectedVersionIndex = i;
                }
            }

            ImGui.EndChild();

            HubReleaseInfo selectedRelease = FindRelease(versions[selectedVersionIndex]);
            if (selectedRelease != null)
            {
                ImGui.Spacing();
                ImGui.TextDisabled(EditorUi.Ellipsize(
                    string.IsNullOrEmpty(selectedRelease.Name) ? selectedRelease.Tag : selectedRelease.Name,
                    MathF.Max(100f, ImGui.GetContentRegionAvail().X)));
                if (!string.IsNullOrEmpty(selectedRelease.Summary))
                {
                    ImGui.TextDisabled(EditorUi.Ellipsize(selectedRelease.Summary,
                        MathF.Max(100f, ImGui.GetContentRegionAvail().X)));
                }
            }

            ImGui.Separator();
            if (HubUi.PrimaryButton(FontAwesome5.Download + " " + Loc.T("Install"), "confirmInstallVersion", 130f * scale,
                    30f * scale))
            {
                string selectedVersion = versions[selectedVersionIndex];
                if (TryStartInstallation(selectedVersion))
                {
                    IsVisible = false;
                    ImGui.CloseCurrentPopup();
                }
            }

            ImGui.SameLine();
            if (HubUi.SecondaryButton(FontAwesome5.Sync + " " + Loc.T("Refresh"), "refreshInstallVersions", 130f * scale,
                    30f * scale))
            {
                RefreshAvailableVersions();
            }

            ImGui.SameLine();
            if (HubUi.SecondaryButton(Loc.T("Cancel"), "cancelInstallVersion", 100f * scale, 30f * scale))
            {
                IsVisible = false;
                ImGui.CloseCurrentPopup();
            }

            if (_feedbackIsError && !string.IsNullOrEmpty(_feedback))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                ImGui.TextWrapped(_feedback);
                ImGui.PopStyleColor();
            }

            ImGui.EndPopup();
        }

        /// <summary>
        /// Finds the release using the specified tag
        /// </summary>
        /// <param name="tag">The tag</param>
        /// <returns>The hub release info</returns>
        private HubReleaseInfo FindRelease(string tag)
        {
            for (int i = 0; i < _releases.Count; i++)
            {
                if (string.Equals(_releases[i].Tag, tag, StringComparison.OrdinalIgnoreCase))
                {
                    return _releases[i];
                }
            }

            return null;
        }

        /// <summary>
        ///     Starts the installation using the specified version
        /// </summary>
        /// <param name="version">The version</param>
        internal void StartInstallation(string version)
        {
            _ = TryStartInstallation(version);
        }

        /// <summary>Starts the bundled installer for a version and reports structured feedback.</summary>
        internal bool TryStartInstallation(string version)
        {
            if (string.IsNullOrWhiteSpace(version))
            {
                SetFeedback(Loc.T("Select a version to install."), true);
                return false;
            }

            if (OperatingSystem.IsBrowser())
            {
                SetFeedback(Loc.T("Installing editors is unavailable in the browser host."), true);
                return false;
            }

            if (!_manager.TryStartInstallation(version.Trim(), out string error))
            {
                SetFeedback(string.IsNullOrWhiteSpace(error)
                    ? string.IsNullOrWhiteSpace(_manager.LastError)
                        ? Loc.T("Could not start the installer.")
                        : _manager.LastError
                    : error, true);
                return false;
            }

            SetFeedback(Loc.F("Installing version {0} in the background.", version.Trim()), false);
            return true;
        }

        /// <summary>Scans installed editor folders once and returns the updated list.</summary>
        internal IReadOnlyList<InstalledVersion> RefreshInstalledVersions()
        {
            DetectInstalledVersions();
            if (!string.IsNullOrEmpty(_manager.LastError))
            {
                SetFeedback(_manager.LastError, true);
            }

            return installedVersions;
        }

        /// <summary>
        ///     Reveals the in finder using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        internal void RevealInFinder(string path)
        {
            if (OperatingSystem.IsBrowser())
            {
                SetFeedback(Loc.T("Opening folders is unavailable in the browser host."), true);
                return;
            }

            if (!HubShellLauncher.TryOpenFolder(path, out string error))
            {
                SetFeedback(error, true);
                return;
            }

            SetFeedback(Loc.T("Opened installation folder."), false);
        }

        /// <summary>
        ///     Opens the in terminal using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        internal void OpenInTerminal(string path)
        {
            if (OperatingSystem.IsBrowser())
            {
                SetFeedback(Loc.T("Opening a terminal is unavailable in the browser host."), true);
                return;
            }

            if (!HubShellLauncher.TryOpenTerminal(path, out string error))
            {
                SetFeedback(error, true);
                return;
            }

            SetFeedback(Loc.T("Opened terminal."), false);
        }

        /// <summary>Requests deletion confirmation for an installed editor.</summary>
        internal void RequestDeleteInstallation(InstalledVersion version)
        {
            if (version == null)
            {
                return;
            }

            _pendingDelete = version;
            _deleteModalOpen = true;
            _deletePopupRequested = true;
        }

        /// <summary>Deletes an installation through the guarded manager.</summary>
        internal bool ConfirmDeleteInstallation(InstalledVersion version, out string error)
        {
            error = string.Empty;
            if (version == null)
            {
                error = Loc.T("No installation selected.");
                return false;
            }

            if (!_manager.TryDelete(version.InstallPath, out error))
            {
                if (string.IsNullOrWhiteSpace(error))
                {
                    error = _manager.LastError;
                }

                SetFeedback(string.IsNullOrWhiteSpace(error) ? Loc.T("Could not delete installation.") : error,
                    true);
                return false;
            }

            if (string.Equals(_pendingDelete?.InstallPath, version.InstallPath, StringComparison.OrdinalIgnoreCase))
            {
                _pendingDelete = null;
            }

            DetectInstalledVersions();
            SetFeedback(Loc.F("Deleted editor version {0}.", version.Version ?? string.Empty), false);
            return true;
        }

        /// <summary>
        /// Renders the delete confirmation popup
        /// </summary>
        private void RenderDeleteConfirmationPopup()
        {
            if (_deletePopupRequested)
            {
                _deletePopupRequested = false;
                if (_pendingDelete != null)
                {
                    _deleteModalOpen = true;
                    ImGui.OpenPopup(Loc.T("Delete Installation"));
                }
            }

            if (_pendingDelete == null || !_deleteModalOpen)
            {
                return;
            }

            ImGui.SetNextWindowSize(new Vector2F(520, 200));
            ImGui.SetNextWindowPos(new Vector2F(ImGui.GetIo().DisplaySize.X / 2 - 260,
                ImGui.GetIo().DisplaySize.Y / 2 - 100));
            if (!ImGui.BeginPopupModal(Loc.T("Delete Installation"), ref _deleteModalOpen,
                    ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove))
            {
                return;
            }

            ImGui.TextWrapped(Loc.F("Delete installed editor {0}?", _pendingDelete.Version ?? string.Empty));
            ImGui.TextDisabled(_pendingDelete.InstallPath ?? string.Empty);
            ImGui.Separator();
            if (ImGui.Button(Loc.T("Delete") + "##confirmDeleteInstallation"))
            {
                InstalledVersion target = _pendingDelete;
                if (ConfirmDeleteInstallation(target, out _))
                {
                    _deleteModalOpen = false;
                    ImGui.CloseCurrentPopup();
                }
                else if (_pendingDelete == target)
                {
                    _pendingDelete = null;
                    _deleteModalOpen = false;
                    ImGui.CloseCurrentPopup();
                }
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Cancel") + "##cancelDeleteInstallation"))
            {
                _pendingDelete = null;
                _deleteModalOpen = false;
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }

        /// <summary>
        /// Sets the feedback using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        /// <param name="isError">The is error</param>
        private void SetFeedback(string message, bool isError)
        {
            _feedback = message ?? string.Empty;
            _feedbackIsError = isError;
        }

        /// <summary>
        ///     Ons the init
        /// </summary>
        public override void OnInit()
        {
            DetectInstalledVersions();
        }

        /// <summary>
        ///     Detects the installed versions
        /// </summary>
        internal void DetectInstalledVersions()
        {
            installedVersions = _manager.ScanInstalled();
        }

        /// <summary>
        ///     Ons the start
        /// </summary>
        public override void OnStart()
        {
            DetectInstalledVersions();
        }

        /// <summary>
        ///     Ons the update
        /// </summary>
        public override void OnUpdate()
        {
            PollReleaseFetch();
        }

        /// <summary>
        ///     Ons the render
        /// </summary>
        public override void OnRender(float scale)
        {
            _lastScale = MathF.Max(0.5f, scale);
            PollReleaseFetch();
            float height = 30f * scale;
            if (HubUi.PrimaryButton(FontAwesome5.Download + " " + Loc.T("Install New Version"), "installNewVersion",
                    190f * scale, height))
            {
                InstallNewVersion();
            }

            ImGui.SameLine();
            if (HubUi.SecondaryButton(FontAwesome5.Sync + " " + Loc.T("Refresh"), "refreshInstalled", 110f * scale,
                    height))
            {
                RefreshInstalledVersions();
                SetFeedback(Loc.T("Installed editor list refreshed."), false);
            }

            ImGui.SameLine();
            if (HubUi.SecondaryButton(FontAwesome5.CloudDownloadAlt + " " + Loc.T("Check for Updates"), "checkReleases",
                    180f * scale, height))
            {
                RefreshAvailableVersions();
                RequestInstallPopup();
            }

            if (_releaseLoading)
            {
                ImGui.SameLine();
                ImGui.AlignTextToFramePadding();
                ImGui.TextDisabled(Loc.T("Loading available versions..."));
            }
            else if (!string.IsNullOrEmpty(_releaseStatus) && _releaseError)
            {
                ImGui.SameLine();
                ImGui.AlignTextToFramePadding();
                ImGui.TextColored(EditorTheme.Error, EditorUi.Ellipsize(_releaseStatus,
                    MathF.Max(80f, ImGui.GetContentRegionAvail().X)));
            }

            ImGui.Spacing();
            RenderSummaryCards(scale);
            ImGui.Spacing();

            if (!string.IsNullOrEmpty(_feedback))
            {
                ImGui.TextColored(_feedbackIsError ? EditorTheme.Error : EditorTheme.Success,
                    (_feedbackIsError ? FontAwesome5.TimesCircle : FontAwesome5.CheckCircle) + "  " + _feedback);
                ImGui.Spacing();
            }

            RenderInstallationsTable(scale);
            RenderInstallNewVersionPopup();
            RenderDeleteConfirmationPopup();
        }

        /// <summary>
        /// Renders the summary cards using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        private void RenderSummaryCards(float scale)
        {
            float spacing = 10f * scale;
            float width = MathF.Max(120f, (ImGui.GetContentRegionAvail().X - spacing * 2f) / 3f);
            float height = 64f * scale;
            string latestInstalled = installedVersions.Count > 0 ? installedVersions[0].Version ?? "—" : "—";
            string latestAvailable = _releases.Count > 0 ? _releases[0].Tag : "—";
            HubUi.StatCard(FontAwesome5.Download, installedVersions.Count.ToString(), Loc.T("Installed"),
                EditorTheme.Accent, new Vector2F(width, height), scale);
            ImGui.SameLine();
            HubUi.StatCard(FontAwesome5.Star, latestInstalled, Loc.T("Latest"), EditorTheme.Success,
                new Vector2F(width, height), scale);
            ImGui.SameLine();
            HubUi.StatCard(FontAwesome5.CloudDownloadAlt, latestAvailable, Loc.T("Version"), EditorTheme.Cyan,
                new Vector2F(width, height), scale);
        }

        /// <summary>
        ///     Renders the installations list
        /// </summary>
        internal void RenderInstallationsTable()
        {
            RenderInstallationsTable(_lastScale <= 0f ? 1f : _lastScale);
        }

        /// <summary>
        /// Renders the installations table using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        private void RenderInstallationsTable(float scale)
        {
            if (installedVersions.Count == 0)
            {
                string message = OperatingSystem.IsBrowser()
                    ? Loc.T("Installed editors are unavailable in the browser host.")
                    : Loc.T("No installed editor versions were found.");
                HubUi.EmptyState("##InstallsEmptyState", FontAwesome5.Download, message, null,
                    new Vector2F(ImGui.GetContentRegionAvail().X, 168f * scale),
                    OperatingSystem.IsBrowser() ? null : Loc.T("Install New Version"), InstallNewVersion, scale);
                return;
            }

            for (int i = 0; i < installedVersions.Count; i++)
            {
                RenderInstallationRow(installedVersions[i]);
                if (i < installedVersions.Count - 1)
                {
                    ImGui.Spacing();
                }
            }
        }

        /// <summary>
        ///     Renders a single installation card
        /// </summary>
        internal void RenderInstallationRow(InstalledVersion version)
        {
            if (version == null)
            {
                return;
            }

            float scale = _lastScale <= 0f ? 1f : _lastScale;
            string versionLabel = version.Version ?? string.Empty;
            float cardHeight = 66f * scale;
            HubUi.BeginCard("##InstallCard_" + versionLabel + "_" + version.InstallPath, new Vector2F(0f, cardHeight));
            Vector2F origin = ImGui.GetWindowPos();
            Vector2F size = ImGui.GetWindowSize();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            bool latest = _manager.IsLatestInstalled(versionLabel, installedVersions);
            float tile = 36f * scale;
            Vector2F tilePos = new Vector2F(origin.X + 14f * scale, origin.Y + (size.Y - tile) * 0.5f);
            HubUi.DrawIconTile(drawList, FontAwesome5.Cube, tilePos, tile, latest ? EditorTheme.Success : EditorTheme.Accent, scale);

            float textX = tilePos.X + tile + 12f * scale;
            drawList.AddText(new Vector2F(textX, origin.Y + 12f * scale),
                ImGui.GetColorU32(EditorTheme.TextPrimary), versionLabel);
            string meta = (version.ReleaseDate ?? string.Empty) + "  ·  " + (version.InstallPath ?? string.Empty);
            EditorUi.DrawTextEllipsized(drawList, meta, new Vector2F(textX, origin.Y + 34f * scale),
                MathF.Max(80f, size.X - (textX - origin.X) - 130f * scale),
                ImGui.GetColorU32(EditorTheme.TextMuted));

            string statusLabel = latest ? Loc.T("Latest") : Loc.T("Installed");
            Vector4F statusColor = latest ? EditorTheme.Success : EditorTheme.TextSecondary;
            float badgeWidth = EditorUi.MeasureText(statusLabel).X + 18f * scale;
            Vector2F badgePos = new Vector2F(origin.X + size.X - 118f * scale - badgeWidth,
                origin.Y + (size.Y - 20f * scale) * 0.5f);
            HubUi.DrawBadge(drawList, statusLabel, badgePos, statusColor, scale);

            string popupId = $"ActionsPopup##{versionLabel}##{version.InstallPath}";
            float buttonWidth = 88f * scale;
            ImGui.SetCursorPos(new Vector2F(MathF.Max(0f, size.X - buttonWidth - 8f * scale),
                MathF.Max(0f, (size.Y - 28f * scale) * 0.5f - 8f * scale)));
            if (HubUi.SecondaryButton(Loc.T("Actions"), "installActions_" + versionLabel + "_" + version.InstallPath,
                    buttonWidth, 28f * scale))
            {
                ImGui.OpenPopup(popupId);
            }

            if (ImGui.BeginPopup(popupId))
            {
                if (ImGui.MenuItem(Loc.T("Reveal in Finder")))
                {
                    RevealInFinder(version.InstallPath);
                }

                if (ImGui.MenuItem(Loc.T("Open in Terminal")))
                {
                    OpenInTerminal(version.InstallPath);
                }

                ImGui.Separator();
                if (ImGui.MenuItem(Loc.T("Delete")))
                {
                    RequestDeleteInstallation(version);
                }

                ImGui.EndPopup();
            }

            HubUi.EndCard();
        }

        /// <summary>
        ///     Ons the destroy
        /// </summary>
        public override void OnDestroy()
        {
            CancelReleaseFetch();
            _releaseCancellation?.Dispose();
            _releaseCancellation = null;
            if (_ownsReleaseService)
            {
                _releaseService.Dispose();
            }
        }
    }
}
