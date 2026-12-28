// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ProjectsSection.cs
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
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Alis.App.Engine.Browser;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Extensions;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;
#if ALIS_EXTENSION_IO_FILEDIALOG
using Alis.Extension.Io.FileDialog;
#endif

namespace Alis.App.Engine.Hub.Sections
{
    /// <summary>
    ///     The projects section: real recent-project persistence, project creation, import,
    ///     repository cloning, validation, filtering, sorting, pinning and browser local folders.
    /// </summary>
    /// <seealso cref="ASection" />
    public class ProjectsSection : ASection
    {
        /// <summary>
        /// The not connected status
        /// </summary>
        private const string NotConnectedStatus = "NOT CONNECTED";
        /// <summary>
        /// The embedded sample name
        /// </summary>
        private const string EmbeddedSampleName = "Embedded sample project";

        /// <summary>
        ///     Gets whether the embedded sample project is available in this build. Samples are a
        ///     Debug-only authoring aid and must not be exposed by Release builds.
        /// </summary>
        internal static bool IsEmbeddedSampleAvailable => EngineBuildInfo.IsDebugBuild;

        /// <summary>
        /// Gets the sample path
        /// </summary>
        /// <returns>The string</returns>
        internal static string GetSamplePath()
        {
            if (OperatingSystem.IsBrowser())
            {
                return "/alis/Engine/sample/alis.app.engine.sample";
            }

            DirectoryInfo directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null)
            {
                string[] candidates =
                {
                    Path.Combine(directory.FullName, "Engine", "sample", "alis.app.engine.sample"),
                    Path.Combine(directory.FullName, "1_Presentation", "Engine", "sample", "alis.app.engine.sample")
                };
                for (int i = 0; i < candidates.Length; i++)
                {
                    if (Directory.Exists(candidates[i]))
                    {
                        return candidates[i];
                    }
                }

                directory = directory.Parent;
            }

            return "/alis/Engine/sample/alis.app.engine.sample";
        }

        /// <summary>Returns whether a project path points at the embedded sample project.</summary>
        internal static bool IsEmbeddedSamplePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            string normalized = path.TrimEnd('/', '\\').Replace('\\', '/');
            return normalized.EndsWith("/Engine/sample/alis.app.engine.sample", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The catalog
        /// </summary>
        private readonly HubProjectCatalog _catalog;
        /// <summary>
        /// The project service
        /// </summary>
        private readonly HubProjectService _projectService;
        /// <summary>
        /// The project
        /// </summary>
        private readonly List<Project> _allProjects = new List<Project>();
        /// <summary>
        /// The project
        /// </summary>
        private readonly List<Project> _visibleProjects = new List<Project>();
        /// <summary>
        /// The catalog loaded
        /// </summary>
        private bool _catalogLoaded;

        /// <summary>
        /// The project
        /// </summary>
        private List<Project> projects = new List<Project>();
        /// <summary>
        /// The selected project index
        /// </summary>
        internal int selectedProjectIndex = -1;
        /// <summary>
        /// The empty
        /// </summary>
        private string _selectedProjectPath = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        internal string searchQuery = string.Empty;
        /// <summary>
        /// The recent
        /// </summary>
        private HubProjectSortMode _sortMode = HubProjectSortMode.Recent;
        /// <summary>
        /// The show create popup
        /// </summary>
        private bool _showCreatePopup;
        /// <summary>
        /// The create popup requested
        /// </summary>
        private bool _createPopupRequested;
        /// <summary>
        /// The show import popup
        /// </summary>
        private bool _showImportPopup;
        /// <summary>
        /// The import popup requested
        /// </summary>
        private bool _importPopupRequested;
        /// <summary>
        /// The show clone popup
        /// </summary>
        private bool _showClonePopup;
        /// <summary>
        /// The clone popup requested
        /// </summary>
        private bool _clonePopupRequested;
        /// <summary>
        /// The empty
        /// </summary>
        private string _feedback = string.Empty;
        /// <summary>
        /// The feedback is error
        /// </summary>
        private bool _feedbackIsError;
        /// <summary>
        /// The open after create
        /// </summary>
        private bool _openAfterCreate = true;
        /// <summary>
        /// The open after import
        /// </summary>
        private bool _openAfterImport = true;
        /// <summary>
        /// The open after clone
        /// </summary>
        private bool _openAfterClone = true;
        /// <summary>
        /// The clone task
        /// </summary>
        private Task<HubCloneResult> _cloneTask;
        /// <summary>
        /// The empty
        /// </summary>
        private string _cloneStatus = string.Empty;
        /// <summary>
        /// The clone status is error
        /// </summary>
        private bool _cloneStatusIsError;
        /// <summary>
        /// The selected inspection
        /// </summary>
        private HubProjectInspection _selectedInspection;

        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _searchBuffer = new UiTextBuffer(256);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _projectNameBuffer = new UiTextBuffer(100);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _projectPathBuffer = new UiTextBuffer(256);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _editorVersionBuffer = new UiTextBuffer(50);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _promptBuffer = new UiTextBuffer(2048);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _importPathBuffer = new UiTextBuffer(512);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _cloneUrlBuffer = new UiTextBuffer(512);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _cloneParentBuffer = new UiTextBuffer(512);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _cloneNameBuffer = new UiTextBuffer(128);

        /// <summary>
        /// The empty
        /// </summary>
        private string _pendingLocalOpenId = string.Empty;
        /// <summary>
        /// The auto open local after pick
        /// </summary>
        private bool _autoOpenLocalAfterPick;
        /// <summary>
        /// The last local signature
        /// </summary>
        private string _lastLocalSignature = "\0";
        /// <summary>
        /// The empty
        /// </summary>
        private string _browserMessage = string.Empty;
        /// <summary>
        /// The browser message is error
        /// </summary>
        private bool _browserMessageIsError;

        /// <summary>
        /// The empty
        /// </summary>
        internal string projectName = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        internal string projectPath = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        internal string editorVersion = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _projectPrompt = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _importPath = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _cloneUrl = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _cloneParent = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _cloneName = string.Empty;

        /// <summary>Gets the shared recent-project catalog.</summary>
        internal HubProjectCatalog Catalog => _catalog;

        /// <summary>Gets the project lifecycle service.</summary>
        internal HubProjectService ProjectService => _projectService;

        /// <summary>Initializes a projects section with the default catalog.</summary>
        public ProjectsSection(SpaceWork spaceWork) : this(spaceWork, new HubProjectCatalog(), new HubProjectService())
        {
        }

        /// <summary>Initializes a projects section with an explicit catalog and service for tests or shared Hub state.</summary>
        internal ProjectsSection(SpaceWork spaceWork, HubProjectCatalog catalog, HubProjectService projectService) : base(spaceWork)
        {
            _catalog = catalog ?? new HubProjectCatalog();
            _projectService = projectService ?? new HubProjectService();
            projectPath = GetDefaultProjectsDirectory();
            editorVersion = EngineCli.Version;
        }

        /// <summary>Requests opening the New Project modal on the next frame.</summary>
        internal void RequestCreateProject()
        {
            _showCreatePopup = true;
            _createPopupRequested = true;
        }

        /// <summary>Requests opening the Import Project modal on the next frame.</summary>
        internal void RequestImportProject()
        {
            _showImportPopup = true;
            _importPopupRequested = true;
        }

        /// <summary>Requests opening the Clone Repository modal on the next frame.</summary>
        internal void RequestCloneProject()
        {
            _showClonePopup = true;
            _clonePopupRequested = true;
        }

        /// <summary>Opens the embedded sample project in the editor.</summary>
        internal void OpenEmbeddedSample()
        {
            if (!IsEmbeddedSampleAvailable)
            {
                SetFeedback("The embedded sample project is only available in Debug builds.", true);
                return;
            }

            string samplePath = GetSamplePath();
            Project sample = new Project(EmbeddedSampleName, samplePath, "Embedded", "now", EngineCli.Version);
            OpenProject(sample);
        }

        /// <summary>Opens the project using the specified project.</summary>
        internal void OpenProject(Project project)
        {
            if (!IsEmbeddedSampleAvailable && IsEmbeddedSamplePath(project.Path))
            {
                SetFeedback("The embedded sample project is only available in Debug builds.", true);
                return;
            }

            if (BrowserLocalFileSystem.TryGetProjectId(project.Path, out string localId))
            {
                BrowserLocalFileSystemStatus status = BrowserLocalFileSystem.RefreshStatus();
                if (status.HasProject && string.Equals(status.Id, localId, StringComparison.OrdinalIgnoreCase) &&
                    status.Ready && !status.Busy)
                {
                    SpaceWork?.OpenProjectInEditor(project);
                    return;
                }

                _pendingLocalOpenId = localId;
                _browserMessage = "Waiting for read/write permission for local folder '" + project.Name + "'...";
                _browserMessageIsError = false;
                BrowserLocalFileSystem.OpenProject(localId);
                return;
            }

            if (_projectService.Inspect(project.Path, out HubProjectInspection inspection))
            {
                RememberOpened(project, inspection, "local");
                SetFeedback("Opened " + inspection.Name + ".", false);
                SpaceWork?.OpenProjectInEditor(new Project(inspection.Name, inspection.Path,
                    project.CloudStatus, "now", inspection.EditorVersion));
                return;
            }

            SetFeedback(string.IsNullOrWhiteSpace(inspection.Error)
                ? "Project folder is unavailable: " + project.Path
                : inspection.Error, true);
        }

        /// <summary>
        /// Remembers the opened using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="inspection">The inspection</param>
        /// <param name="source">The source</param>
        private void RememberOpened(Project project, HubProjectInspection inspection, string source)
        {
            string name = inspection != null && !string.IsNullOrWhiteSpace(inspection.Name) ? inspection.Name : project.Name;
            string version = inspection != null ? inspection.EditorVersion : project.EditorVersion;
            _catalog.AddOrUpdate(name, project.Path, version, source);
            if (!_catalog.Save(out string saveError))
            {
                _feedback = "Project opened, but recent projects could not be saved: " + saveError;
                _feedbackIsError = true;
            }
        }

        /// <summary>Reveals a path in the platform file manager or reports a safe failure.</summary>
        internal void RevealInFinder(string path)
        {
            if (OperatingSystem.IsBrowser())
            {
                SetFeedback("Opening folders is unavailable in the browser host.", true);
                return;
            }

            if (!HubShellLauncher.TryOpenFolder(path, out string error))
            {
                SetFeedback(error, true);
                return;
            }

            SetFeedback("Opened folder in file manager.", false);
        }

        /// <summary>Opens a terminal in the supplied path or reports a safe failure.</summary>
        internal void OpenInTerminal(string path)
        {
            if (OperatingSystem.IsBrowser())
            {
                SetFeedback("Opening a terminal is unavailable in the browser host.", true);
                return;
            }

            if (!HubShellLauncher.TryOpenTerminal(path, out string error))
            {
                SetFeedback(error, true);
                return;
            }

            SetFeedback("Opened terminal.", false);
        }

        /// <summary>
        /// Gets the default projects directory
        /// </summary>
        /// <returns>The string</returns>
        private static string GetDefaultProjectsDirectory()
        {
            try
            {
                string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (!string.IsNullOrWhiteSpace(documents) && Directory.Exists(documents))
                {
                    return Path.Combine(documents, "Alis Projects");
                }

                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (!string.IsNullOrWhiteSpace(home) && Directory.Exists(home))
                {
                    return Path.Combine(home, "Alis Projects");
                }
            }
            catch
            {
                // Fall through to the current directory.
            }

            return Path.Combine(Environment.CurrentDirectory, "Alis Projects");
        }

        /// <inheritdoc />
        public override void OnInit()
        {
            EnsureCatalogLoaded();
        }

        /// <inheritdoc />
        public override void OnStart()
        {
            EnsureCatalogLoaded();
            RefreshBrowserLocalProjects();
        }

        /// <inheritdoc />
        public override void OnUpdate()
        {
            PollCloneTask();
        }

        /// <inheritdoc />
        public override void OnRender(float scale)
        {
            float buttonWidth = 75 * scale;
            float elementHeight = 30 * scale;
            float spaceBetween = 10 * scale;

            EnsureCatalogLoaded();
            PollCloneTask();
            ImGui.Separator();
            ImGui.Spacing();

            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2F(spaceBetween, 20 * scale));

            RenderSearchBar(buttonWidth, elementHeight, spaceBetween);

            ImGui.PopStyleVar(1);
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() - (elementHeight - ImGui.GetTextLineHeight()) / 2);
            ImGui.Separator();
            RefreshBrowserLocalProjects();
            RenderBrowserLocalControls();

            RenderFeedback();
            ImGui.PushStyleVar(ImGuiStyleVar.CellPadding, new Vector2F(10, 15));
            RenderProjectTable(elementHeight);
            ImGui.PopStyleVar(1);
            RenderSelectedProjectPanel();
            RenderCreateProjectPopup();
            RenderImportProjectPopup();
            RenderCloneProjectPopup();
        }

        /// <summary>
        /// Renders the feedback
        /// </summary>
        private void RenderFeedback()
        {
            if (string.IsNullOrEmpty(_feedback))
            {
                return;
            }

            ImGui.PushStyleColor(ImGuiCol.Text, _feedbackIsError ? EditorTheme.Error : EditorTheme.Success);
            ImGui.TextWrapped(_feedback);
            ImGui.PopStyleColor();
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
        /// Ensures the catalog loaded
        /// </summary>
        private void EnsureCatalogLoaded()
        {
            if (_catalogLoaded)
            {
                return;
            }

            _catalogLoaded = true;
            if (!_catalog.Load() && !string.IsNullOrEmpty(_catalog.LastError))
            {
                SetFeedback(_catalog.LastError, true);
            }
        }

        /// <summary>
        /// Ises the browser project host using the specified status
        /// </summary>
        /// <param name="status">The status</param>
        /// <returns>The bool</returns>
        private static bool IsBrowserProjectHost(BrowserLocalFileSystemStatus status)
        {
            return OperatingSystem.IsBrowser() || status.Supported || status.HasProject || status.Projects.Count > 0;
        }

        /// <summary>Renders the search bar, sort selector and primary project actions.</summary>
        internal void RenderSearchBar(float buttonWidth, float elementHeight, float spaceBetween)
        {
            float searchBarWidth = Math.Max(120f, ImGui.GetContentRegionAvail().X - (buttonWidth * 5 + spaceBetween * 5 + 130f));
            float iconHeight = ImGui.GetTextLineHeight();
            float verticalOffset = (elementHeight - iconHeight) / 2;

            ImGui.SetCursorPosY(ImGui.GetCursorPosY() + verticalOffset + 10);
            ImGui.Text($"{FontAwesome5.Search}");

            ImGui.SameLine();
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() - verticalOffset);
            ImGui.SetNextItemWidth(searchBarWidth);

            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(5, (elementHeight - iconHeight) / 2));
            if (!string.Equals(_searchBuffer.Text, searchQuery, StringComparison.Ordinal))
            {
                _searchBuffer.Write(searchQuery);
            }

            ImGui.InputTextWithHint("##Search", Loc.T("Search projects"), ref searchQuery, 256);
            if (!string.Equals(_searchBuffer.Text, searchQuery, StringComparison.Ordinal))
            {
                _searchBuffer.Write(searchQuery);
            }

            ImGui.PopStyleVar(1);
            if (ImGui.IsItemActive())
            {
                // Keep both buffers synchronized when the hint overload updates the string.
                _searchBuffer.Write(searchQuery);
            }

            ImGui.SameLine();
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 5.0f);
            RenderButtons(buttonWidth, elementHeight, verticalOffset);
            ImGui.PopStyleVar(1);
        }

        /// <summary>
        /// Renders the buttons using the specified button width
        /// </summary>
        /// <param name="buttonWidth">The button width</param>
        /// <param name="elementHeight">The element height</param>
        /// <param name="verticalOffset">The vertical offset</param>
        private void RenderButtons(float buttonWidth, float elementHeight, float verticalOffset)
        {
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() - verticalOffset);
            if (ImGui.Button(Loc.T("Create"), new Vector2F(buttonWidth, elementHeight)))
            {
                RequestCreateProject();
            }

            ImGui.SameLine();
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() - verticalOffset);
            if (ImGui.Button(Loc.T("Import"), new Vector2F(buttonWidth, elementHeight)))
            {
                RequestImportProject();
            }

            ImGui.SameLine();
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() - verticalOffset);
            if (ImGui.Button(Loc.T("Clone"), new Vector2F(buttonWidth, elementHeight)))
            {
                RequestCloneProject();
            }

            ImGui.SameLine();
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() - verticalOffset);
            string[] sortLabels = {Loc.T("Recent"), Loc.T("Name"), Loc.T("Version"), Loc.T("Path")};
            int sortIndex = (int) _sortMode;
            ImGui.SetNextItemWidth(120f);
            if (ImGui.BeginCombo("##HubProjectSort", sortLabels[sortIndex]))
            {
                for (int i = 0; i < sortLabels.Length; i++)
                {
                    if (ImGui.Selectable(sortLabels[i] + "##HubSort" + i, i == sortIndex))
                    {
                        _sortMode = (HubProjectSortMode) i;
                        RefreshCurrentList();
                    }
                }

                ImGui.EndCombo();
            }

            ImGui.SameLine();
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() - verticalOffset);
            if (ImGui.Button(Loc.T("Refresh"), new Vector2F(buttonWidth, elementHeight)))
            {
                RefreshCurrentList();
                SetFeedback("Project list refreshed.", false);
            }
        }

        /// <summary>Renders the New Project modal with real validation, creation and optional prompt scaffold.</summary>
        internal void RenderCreateProjectPopup()
        {
            if (_createPopupRequested)
            {
                _createPopupRequested = false;
                _showCreatePopup = true;
                ImGui.OpenPopup(Loc.T("New Project"));
            }

            if (!_showCreatePopup)
            {
                return;
            }

            ImGui.SetNextWindowSize(new Vector2F(620, 430));
            ImGui.SetNextWindowPos(new Vector2F(ImGui.GetIo().DisplaySize.X / 2 - 310, ImGui.GetIo().DisplaySize.Y / 2 - 215));
            if (!ImGui.BeginPopupModal(Loc.T("New Project"), ref _showCreatePopup,
                    ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove))
            {
                return;
            }

            if (OperatingSystem.IsBrowser())
            {
                ImGui.TextWrapped("Creating new projects is available in the desktop editor. Use Open local folder to edit an existing browser project.");
                if (ImGui.Button(Loc.T("Close") + "##createCloseBrowser"))
                {
                    _showCreatePopup = false;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
                return;
            }

            if (!string.Equals(_projectNameBuffer.Text, projectName, StringComparison.Ordinal))
            {
                _projectNameBuffer.Write(projectName);
            }

            ImGui.Text(Loc.T("Project Name:"));
            if (_projectNameBuffer.InputText("##ProjectName", 100))
            {
                projectName = _projectNameBuffer.Text.Trim();
            }

            if (!string.Equals(_projectPathBuffer.Text, projectPath, StringComparison.Ordinal))
            {
                _projectPathBuffer.Write(projectPath);
            }

            ImGui.Text(Loc.T("Parent Folder:"));
            ImGui.SetNextItemWidth(450f);
            if (_projectPathBuffer.InputText("##ProjectPath", 256))
            {
                projectPath = _projectPathBuffer.Text.Trim();
            }

            ImGui.SameLine();
#if ALIS_EXTENSION_IO_FILEDIALOG
            if (ImGui.Button($"{FontAwesome5.Folder}##BrowseParent"))
            {
                IFilePicker picker = FilePickerFactory.CreateFilePicker();
                FilePickerResult selected = picker.PickFile(new FilePickerOptions
                {
                    Title = Loc.T("Select Parent Folder"),
                    DefaultPath = string.IsNullOrWhiteSpace(projectPath) ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) : projectPath,
                    AllowMultiple = false
                });
                if (selected.IsSuccess && !string.IsNullOrWhiteSpace(selected.SelectedPath))
                {
                    projectPath = selected.SelectedPath;
                    _projectPathBuffer.Write(projectPath);
                }
            }
#else
            ImGui.BeginDisabled();
            ImGui.Button($"{FontAwesome5.Folder}##BrowseParent");
            ImGui.EndDisabled();
#endif

            if (!string.Equals(_editorVersionBuffer.Text, editorVersion, StringComparison.Ordinal))
            {
                _editorVersionBuffer.Write(editorVersion);
            }

            ImGui.Text(Loc.T("Editor Version:"));
            ImGui.SetNextItemWidth(160f);
            if (_editorVersionBuffer.InputText("##EditorVersion", 50))
            {
                editorVersion = _editorVersionBuffer.Text.Trim();
            }

            if (!string.Equals(_promptBuffer.Text, _projectPrompt, StringComparison.Ordinal))
            {
                _promptBuffer.Write(_projectPrompt);
            }

            ImGui.Text(Loc.T("Optional game prompt:") + " (enables AI Agents & MCP extension; e.g. Create a complete platformer with coins)");
            if (ImGui.InputTextMultiline("##NewProjectPrompt", ref _projectPrompt, 1024, new Vector2F(0f, 70f)))
            {
                _promptBuffer.Write(_projectPrompt);
            }

            ImGui.Checkbox(Loc.T("Open project after creation"), ref _openAfterCreate);
            if (!string.IsNullOrEmpty(_feedback) && _feedbackIsError)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                ImGui.TextWrapped(_feedback);
                ImGui.PopStyleColor();
            }

            ImGui.Separator();
            if (ImGui.Button(Loc.T("Create") + "##ConfirmCreateProject"))
            {
                CreateProjectFromFields();
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Cancel") + "##CancelCreateProject"))
            {
                _showCreatePopup = false;
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }

        /// <summary>
        /// Creates the project from fields
        /// </summary>
        private void CreateProjectFromFields()
        {
            HubProjectCreateResult result = _projectService.Create(projectPath, projectName, editorVersion, _projectPrompt);
            if (!result.Success)
            {
                SetFeedback(result.Error, true);
                return;
            }

            _catalog.AddOrUpdate(result.Project.Name, result.ProjectPath, result.Inspection.EditorVersion, "created");
            if (!_catalog.Save(out string saveError))
            {
                SetFeedback("Project created, but recent projects could not be saved: " + saveError, true);
            }
            else
            {
                SetFeedback("Created project " + result.Project.Name + " at " + result.ProjectPath + ".", false);
            }

            _showCreatePopup = false;
            ImGui.CloseCurrentPopup();
            _selectedProjectPath = result.ProjectPath;
            RefreshCurrentList();
            if (_openAfterCreate)
            {
                OpenProject(result.Project);
            }
        }

        /// <summary>
        /// Renders the import project popup
        /// </summary>
        private void RenderImportProjectPopup()
        {
            if (_importPopupRequested)
            {
                _importPopupRequested = false;
                _showImportPopup = true;
                ImGui.OpenPopup(Loc.T("Import Project"));
            }

            if (!_showImportPopup)
            {
                return;
            }

            ImGui.SetNextWindowSize(new Vector2F(640, 250));
            ImGui.SetNextWindowPos(new Vector2F(ImGui.GetIo().DisplaySize.X / 2 - 320, ImGui.GetIo().DisplaySize.Y / 2 - 125));
            if (!ImGui.BeginPopupModal(Loc.T("Import Project"), ref _showImportPopup,
                    ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove))
            {
                return;
            }

            if (OperatingSystem.IsBrowser())
            {
                ImGui.TextWrapped("Use Open local folder in the browser controls to import a local folder.");
                if (ImGui.Button(Loc.T("Close") + "##importCloseBrowser"))
                {
                    _showImportPopup = false;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
                return;
            }

            if (!string.Equals(_importPathBuffer.Text, _importPath, StringComparison.Ordinal))
            {
                _importPathBuffer.Write(_importPath);
            }

            ImGui.Text(Loc.T("Existing project folder:"));
            ImGui.SetNextItemWidth(520f);
            if (_importPathBuffer.InputText("##ImportPath", 512))
            {
                _importPath = _importPathBuffer.Text.Trim();
            }

            ImGui.SameLine();
#if ALIS_EXTENSION_IO_FILEDIALOG
            if (ImGui.Button($"{FontAwesome5.Folder}##BrowseImport"))
            {
                IFilePicker picker = FilePickerFactory.CreateFilePicker();
                FilePickerResult selected = picker.PickFile(new FilePickerOptions
                {
                    Title = Loc.T("Select Project Folder"),
                    DefaultPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    AllowMultiple = false
                });
                if (selected.IsSuccess && !string.IsNullOrWhiteSpace(selected.SelectedPath))
                {
                    _importPath = selected.SelectedPath;
                    _importPathBuffer.Write(_importPath);
                }
            }
#else
            ImGui.BeginDisabled();
            ImGui.Button($"{FontAwesome5.Folder}##BrowseImport");
            ImGui.EndDisabled();
#endif
            ImGui.Checkbox(Loc.T("Open project after import"), ref _openAfterImport);
            if (_feedbackIsError && !string.IsNullOrEmpty(_feedback))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                ImGui.TextWrapped(_feedback);
                ImGui.PopStyleColor();
            }

            ImGui.Separator();
            if (ImGui.Button(Loc.T("Import") + "##ConfirmImportProject"))
            {
                if (!_projectService.Import(_importPath, out HubProjectInspection inspection))
                {
                    SetFeedback(string.IsNullOrWhiteSpace(inspection.Error) ? "Invalid project folder." : inspection.Error, true);
                }
                else
                {
                    Project imported = new Project(inspection.Name, inspection.Path, "Imported", "now", inspection.EditorVersion);
                    _catalog.AddOrUpdate(imported.Name, imported.Path, imported.EditorVersion, "imported");
                    _catalog.Save(out _);
                    _selectedProjectPath = imported.Path;
                    _showImportPopup = false;
                    ImGui.CloseCurrentPopup();
                    RefreshCurrentList();
                    SetFeedback("Imported project " + imported.Name + ".", false);
                    if (_openAfterImport)
                    {
                        OpenProject(imported);
                    }
                }
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Cancel") + "##CancelImportProject"))
            {
                _showImportPopup = false;
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }

        /// <summary>
        /// Renders the clone project popup
        /// </summary>
        private void RenderCloneProjectPopup()
        {
            if (_clonePopupRequested)
            {
                _clonePopupRequested = false;
                _showClonePopup = true;
                ImGui.OpenPopup(Loc.T("Clone Repository"));
            }

            if (!_showClonePopup)
            {
                return;
            }

            ImGui.SetNextWindowSize(new Vector2F(640, 310));
            ImGui.SetNextWindowPos(new Vector2F(ImGui.GetIo().DisplaySize.X / 2 - 320, ImGui.GetIo().DisplaySize.Y / 2 - 155));
            if (!ImGui.BeginPopupModal(Loc.T("Clone Repository"), ref _showClonePopup,
                    ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove))
            {
                return;
            }

            if (OperatingSystem.IsBrowser())
            {
                ImGui.TextWrapped("Cloning repositories is available in the desktop editor.");
                if (ImGui.Button(Loc.T("Close") + "##cloneCloseBrowser"))
                {
                    _showClonePopup = false;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
                return;
            }

            if (string.IsNullOrEmpty(_cloneParent))
            {
                _cloneParent = projectPath;
            }

            if (!string.Equals(_cloneUrlBuffer.Text, _cloneUrl, StringComparison.Ordinal))
            {
                _cloneUrlBuffer.Write(_cloneUrl);
            }

            if (!string.Equals(_cloneParentBuffer.Text, _cloneParent, StringComparison.Ordinal))
            {
                _cloneParentBuffer.Write(_cloneParent);
            }

            if (!string.Equals(_cloneNameBuffer.Text, _cloneName, StringComparison.Ordinal))
            {
                _cloneNameBuffer.Write(_cloneName);
            }

            ImGui.Text(Loc.T("Repository URL:"));
            ImGui.SetNextItemWidth(560f);
            if (_cloneUrlBuffer.InputText("##CloneUrl", 512))
            {
                _cloneUrl = _cloneUrlBuffer.Text.Trim();
            }

            ImGui.Text(Loc.T("Destination parent folder:"));
            ImGui.SetNextItemWidth(560f);
            if (_cloneParentBuffer.InputText("##CloneParent", 512))
            {
                _cloneParent = _cloneParentBuffer.Text.Trim();
            }

            ImGui.Text(Loc.T("Folder name (optional):"));
            ImGui.SetNextItemWidth(260f);
            if (_cloneNameBuffer.InputText("##CloneName", 128))
            {
                _cloneName = _cloneNameBuffer.Text.Trim();
            }

            ImGui.Checkbox(Loc.T("Open project after cloning"), ref _openAfterClone);
            if (!string.IsNullOrEmpty(_cloneStatus))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, _cloneStatusIsError ? EditorTheme.Error : EditorTheme.Warning);
                ImGui.TextWrapped(_cloneStatus);
                ImGui.PopStyleColor();
            }

            ImGui.Separator();
            ImGui.BeginDisabled(_cloneTask != null);
            if (ImGui.Button(Loc.T("Clone") + "##ConfirmClone"))
            {
                StartCloneFromFields();
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Cancel") + "##CancelClone"))
            {
                if (_cloneTask == null)
                {
                    _showClonePopup = false;
                    ImGui.CloseCurrentPopup();
                }
            }

            ImGui.EndPopup();
        }

        /// <summary>
        /// Starts the clone from fields
        /// </summary>
        private void StartCloneFromFields()
        {
            if (!HubProjectService.IsSupportedCloneSource(_cloneUrl, out string sourceError))
            {
                _cloneStatus = sourceError;
                _cloneStatusIsError = true;
                return;
            }

            string name = string.IsNullOrWhiteSpace(_cloneName) ? DeriveCloneProjectName(_cloneUrl) : _cloneName.Trim();
            string parent = string.IsNullOrWhiteSpace(_cloneParent) ? projectPath : _cloneParent.Trim();
            string url = _cloneUrl.Trim();
            _cloneName = name;
            _cloneParent = parent;
            _cloneStatus = "Cloning repository...";
            _cloneStatusIsError = false;
            _cloneTask = Task.Run(() => _projectService.CloneRepository(url, parent, name));
        }

        /// <summary>
        /// Derives the clone project name using the specified url
        /// </summary>
        /// <param name="url">The url</param>
        /// <returns>The string</returns>
        private static string DeriveCloneProjectName(string url)
        {
            string value = (url ?? string.Empty).Trim().TrimEnd('/');
            int slash = value.LastIndexOfAny(new[] {'/', ':'});
            string name = slash >= 0 ? value.Substring(slash + 1) : value;
            if (name.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(0, name.Length - 4);
            }

            return string.IsNullOrWhiteSpace(name) ? "ClonedProject" : name;
        }

        /// <summary>
        /// Polls the clone task
        /// </summary>
        private void PollCloneTask()
        {
            if (_cloneTask == null || !_cloneTask.IsCompleted)
            {
                return;
            }

            Task<HubCloneResult> task = _cloneTask;
            _cloneTask = null;
            HubCloneResult result;
            try
            {
                result = task.GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                result = new HubCloneResult {Error = "Clone failed: " + exception.Message};
            }

            if (!result.Success)
            {
                _cloneStatus = result.Error;
                _cloneStatusIsError = true;
                SetFeedback(result.Error, true);
                return;
            }

            HubProjectInspection inspection = result.Inspection;
            string name = inspection != null && !string.IsNullOrWhiteSpace(inspection.Name)
                ? inspection.Name
                : Path.GetFileName(result.ProjectPath);
            string version = inspection != null ? inspection.EditorVersion : EngineCli.Version;
            _catalog.AddOrUpdate(name, result.ProjectPath, version, "cloned");
            _catalog.Save(out _);
            _selectedProjectPath = result.ProjectPath;
            _cloneStatus = "Cloned " + result.ProjectPath + ".";
            _cloneStatusIsError = false;
            _showClonePopup = false;
            ImGui.CloseCurrentPopup();
            RefreshCurrentList();
            SetFeedback(_cloneStatus, false);
            if (_openAfterClone)
            {
                OpenProject(new Project(name, result.ProjectPath, "Cloned", "now", version));
            }
        }

        /// <summary>Renders the project table using the current filtered and sorted list.</summary>
        internal void RenderProjectTable(float elementHeight)
        {
            if (projects.Count == 0)
            {
                ImGui.TextDisabled(string.IsNullOrWhiteSpace(searchQuery)
                    ? Loc.T("No projects yet. Create, import or clone a project to get started.")
                    : Loc.T("No projects match the current search."));
                return;
            }

            if (ImGui.BeginTable("ProjectTable", 5,
                    ImGuiTableFlags.Borders | ImGuiTableFlags.Resizable | ImGuiTableFlags.RowBg))
            {
                ImGui.TableSetupColumn(Loc.T("NAME") + "##colName", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn(Loc.T("PATH") + "##colPath", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn(Loc.T("STATUS") + "##colStatus", ImGuiTableColumnFlags.WidthFixed, 90);
                ImGui.TableSetupColumn(Loc.T("MODIFIED") + "##colModified", ImGuiTableColumnFlags.WidthFixed, 130);
                ImGui.TableSetupColumn(Loc.T("EDITOR VERSION") + "##colEditorVersion", ImGuiTableColumnFlags.WidthFixed, 130);
                ImGui.TableHeadersRow();

                for (int i = 0; i < projects.Count; i++)
                {
                    RenderProjectRow(i, elementHeight);
                }

                ImGui.EndTable();
            }
        }

        /// <summary>Renders a single project row.</summary>
        internal void RenderProjectRow(int index, float elementHeight)
        {
            if (index < 0 || index >= projects.Count)
            {
                return;
            }

            Project project = projects[index];
            bool selected = string.Equals(project.Path, _selectedProjectPath, StringComparison.OrdinalIgnoreCase);
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            float rowHeight = 42;
            if (selected)
            {
                ImGui.PushStyleColor(ImGuiCol.Header, EditorTheme.Selection);
                ImGui.PushStyleColor(ImGuiCol.HeaderHovered, EditorTheme.Selection);
            }

            if (ImGui.Selectable($"##Row{index}", selected,
                    ImGuiSelectableFlags.SpanAllColumns | ImGuiSelectableFlags.AllowDoubleClick,
                    new Vector2F(0, rowHeight)))
            {
                selectedProjectIndex = index;
                _selectedProjectPath = project.Path;
                _selectedInspection = null;
                if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                {
                    OpenProject(project);
                }
            }

            if (selected)
            {
                ImGui.PopStyleColor(2);
            }

            bool hovered = ImGui.IsItemHovered();
            ImGui.SameLine();
            HubProjectRecord record = _catalog.Find(project.Path);
            string pin = record != null && record.Pinned ? FontAwesome5.Thumbtack + " " : string.Empty;
            ImGui.TextUnformatted(pin + project.Name);

            if (hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Right))
            {
                ImGui.OpenPopup($"ContextMenu##{index}");
            }

            ImGui.TableNextColumn();
            ImGui.TextColored(EditorTheme.TextSecondary, project.Path);

            ImGui.TableNextColumn();
            bool exists = Directory.Exists(project.Path) || BrowserLocalFileSystem.TryGetProjectId(project.Path, out _);
            if (project.CloudStatus == "Missing" || !exists)
            {
                ImGui.TextColored(EditorTheme.Error, Loc.T("Missing"));
            }
            else if (project.CloudStatus == "Embedded")
            {
                ImGui.TextColored(EditorTheme.Info, Loc.T("Embedded"));
            }
            else
            {
                ImGui.TextColored(EditorTheme.Success, record != null && record.Pinned ? Loc.T("Pinned") : Loc.T("Local"));
            }

            ImGui.TableNextColumn();
            ImGui.TextColored(EditorTheme.TextSecondary, project.ModifiedDate);

            ImGui.TableNextColumn();
            ImGui.TextColored(EditorTheme.TextSecondary, project.EditorVersion);

            if (ImGui.BeginPopup($"ContextMenu##{index}"))
            {
                RenderContextMenu(project, index);
            }
        }

        /// <summary>
        /// Renders the selected project panel
        /// </summary>
        private void RenderSelectedProjectPanel()
        {
            if (string.IsNullOrEmpty(_selectedProjectPath))
            {
                return;
            }

            Project selected = projects.Find(item => string.Equals(item.Path, _selectedProjectPath, StringComparison.OrdinalIgnoreCase));
            if (selected.Path == null)
            {
                return;
            }

            ImGui.Separator();
            EditorUi.Section(Loc.T("Selected project"));
            ImGui.TextUnformatted(selected.Name);
            ImGui.TextDisabled(selected.Path);
            if (BrowserLocalFileSystem.TryGetProjectId(selected.Path, out string localProjectId))
            {
                ImGui.TextDisabled("Browser local folder: " + localProjectId);
                BrowserLocalFileSystemStatus browserStatus = BrowserLocalFileSystem.Current;
                if (browserStatus.HasProject && string.Equals(browserStatus.Id, localProjectId, StringComparison.OrdinalIgnoreCase))
                {
                    ImGui.TextDisabled("Permission: " + browserStatus.Permission +
                                       (browserStatus.Ready ? "  |  Read/write ready" : string.Empty));
                }
            }
            else
            {
                if (_selectedInspection == null || !string.Equals(_selectedInspection.Path, selected.Path, StringComparison.OrdinalIgnoreCase))
                {
                    if (!_projectService.Inspect(selected.Path, out _selectedInspection))
                    {
                        ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                        ImGui.TextWrapped(_selectedInspection.Error);
                        ImGui.PopStyleColor();
                    }
                }

                if (_selectedInspection != null && _selectedInspection.Valid)
                {
                    ImGui.TextDisabled(Loc.F("Scenes: {0}  Scripts: {1}  Asset files: {2}  Git: {3}  Version: {4}",
                        _selectedInspection.SceneCount, _selectedInspection.ScriptCount, _selectedInspection.AssetCount,
                        _selectedInspection.HasGit ? "yes" : "no", _selectedInspection.EditorVersion));
                    for (int i = 0; i < _selectedInspection.Warnings.Count; i++)
                    {
                        ImGui.TextColored(EditorTheme.Warning, _selectedInspection.Warnings[i]);
                    }
                }
            }

            if (ImGui.Button(Loc.T("Open") + "##selectedOpen"))
            {
                OpenProject(selected);
            }

            if (ImGui.Button(Loc.T("Open Folder") + "##selectedOpenFolder"))
            {
                RevealInFinder(selected.Path);
            }

            if (ImGui.Button(Loc.T("Open in Terminal") + "##selectedTerminal"))
            {
                OpenInTerminal(selected.Path);
            }

            HubProjectRecord record = _catalog.Find(selected.Path);
            string pinLabel = record != null && record.Pinned ? Loc.T("Unpin") : Loc.T("Pin");
            if (ImGui.Button(pinLabel + "##selectedPin"))
            {
                bool next = record == null || !record.Pinned;
                if (_catalog.SetPinned(selected.Path, next))
                {
                    _catalog.Save(out _);
                    RefreshCurrentList();
                }
            }

            if (ImGui.Button(Loc.T("Remove from List") + "##selectedRemove"))
            {
                _catalog.Remove(selected.Path);
                _catalog.Save(out _);
                _selectedProjectPath = string.Empty;
                _selectedInspection = null;
                RefreshCurrentList();
            }
        }

        /// <summary>Synchronizes the Hub project list with browser local folders and desktop recents.</summary>
        internal void RefreshBrowserLocalProjects()
        {
            BrowserLocalFileSystemStatus status = BrowserLocalFileSystem.RefreshStatus();
            if (!IsBrowserProjectHost(status))
            {
                EnsureCatalogLoaded();
                RefreshDesktopProjects();
                return;
            }

            string signature = status.Revision.ToString() + "|" + status.HasProject + "|" + status.Id + "|" +
                               status.Name + "|" + status.Permission + "|" + status.Busy + "|" + status.Error + "|" +
                               status.Notice + "|" + status.PickCancelled + "|" + status.Projects.Count;
            for (int i = 0; i < status.Projects.Count; i++)
            {
                BrowserLocalProjectEntry entry = status.Projects[i];
                signature += "|" + entry.Id + ":" + entry.Permission + ":" + entry.IsActive;
            }

            if (!string.Equals(signature, _lastLocalSignature, StringComparison.Ordinal))
            {
                _lastLocalSignature = signature;
                _allProjects.Clear();
                for (int i = 0; i < status.Projects.Count; i++)
                {
                    BrowserLocalProjectEntry entry = status.Projects[i];
                    if (entry.IsActive && IsProjectInList(entry.Id))
                    {
                        continue;
                    }

                    AddUnique(_allProjects, new Project(entry.Name, BrowserLocalFileSystem.GetProjectPath(entry.Id),
                        entry.IsActive ? "Local folder (active)" : "Local folder", "now", EngineCli.Version));
                }

                if (status.HasProject && !string.IsNullOrEmpty(status.Id) && !IsProjectInList(status.Id))
                {
                    AddUnique(_allProjects, new Project(status.Name, BrowserLocalFileSystem.GetProjectPath(status.Id),
                        "Local folder (active)", "now", EngineCli.Version));
                }

                if (IsEmbeddedSampleAvailable)
                {
                    AddUnique(_allProjects, new Project(EmbeddedSampleName, GetSamplePath(), "Embedded", "now", EngineCli.Version));
                }

                ApplyBrowserFilterAndSort();
                selectedProjectIndex = -1;
            }

            if (_autoOpenLocalAfterPick)
            {
                if (status.HasProject && status.Ready && !status.Busy && !string.IsNullOrEmpty(status.Id) &&
                    !status.PickCancelled)
                {
                    _autoOpenLocalAfterPick = false;
                    _pendingLocalOpenId = status.Id;
                }
                else if (!status.Busy && (status.PickCancelled || !string.IsNullOrEmpty(status.Error) ||
                                          !status.HasProject))
                {
                    _autoOpenLocalAfterPick = false;
                    _browserMessage = string.Empty;
                    _browserMessageIsError = false;
                }
            }

            if (!string.IsNullOrEmpty(_pendingLocalOpenId) && status.HasProject &&
                string.Equals(status.Id, _pendingLocalOpenId, StringComparison.OrdinalIgnoreCase))
            {
                if (status.Ready && !status.Busy)
                {
                    string id = _pendingLocalOpenId;
                    _pendingLocalOpenId = string.Empty;
                    _browserMessage = string.Empty;
                    _browserMessageIsError = false;
                    bool found = false;
                    Project target = default;
                    for (int i = 0; i < _allProjects.Count; i++)
                    {
                        if (BrowserLocalFileSystem.TryGetProjectId(_allProjects[i].Path, out string projectId) &&
                            string.Equals(projectId, id, StringComparison.OrdinalIgnoreCase))
                        {
                            target = _allProjects[i];
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                    {
                        target = new Project(status.Name, BrowserLocalFileSystem.GetProjectPath(id),
                            "Local folder", "now", EngineCli.Version);
                    }

                    SpaceWork?.OpenProjectInEditor(target);
                }
                else if (!status.Busy && !string.IsNullOrEmpty(status.Error))
                {
                    _browserMessage = status.Error;
                    _browserMessageIsError = true;
                    _pendingLocalOpenId = string.Empty;
                }
            }
        }

        /// <summary>
        /// Refreshes the desktop projects
        /// </summary>
        private void RefreshDesktopProjects()
        {
            projects = new List<Project>();
            List<HubProjectRecord> records = _catalog.Search(searchQuery, _sortMode);
            for (int i = 0; i < records.Count; i++)
            {
                Project project = records[i].ToProject();
                if (!IsEmbeddedSampleAvailable && IsEmbeddedSamplePath(project.Path))
                {
                    continue;
                }

                AddUnique(projects, project);
            }

            if (IsEmbeddedSampleAvailable)
            {
                string samplePath = GetSamplePath();
                if (SampleMatchesSearch(samplePath))
                {
                    AddUnique(projects, new Project(EmbeddedSampleName, samplePath, "Embedded", "now", EngineCli.Version));
                }
            }

            UpdateSelectedIndex();
        }

        /// <summary>
        /// Samples the matches search using the specified sample path
        /// </summary>
        /// <param name="samplePath">The sample path</param>
        /// <returns>The bool</returns>
        private bool SampleMatchesSearch(string samplePath)
        {
            if (!IsEmbeddedSampleAvailable)
            {
                return false;
            }

            string needle = (searchQuery ?? string.Empty).Trim();
            if (needle.Length == 0)
            {
                return true;
            }

            return EmbeddedSampleName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   (samplePath ?? string.Empty).IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Applies the browser filter and sort
        /// </summary>
        private void ApplyBrowserFilterAndSort()
        {
            projects = new List<Project>();
            List<Project> filtered = new List<Project>();
            for (int i = 0; i < _allProjects.Count; i++)
            {
                Project project = _allProjects[i];
                string needle = (searchQuery ?? string.Empty).Trim();
                if (needle.Length == 0 ||
                    (project.Name ?? string.Empty).IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (project.Path ?? string.Empty).IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (project.EditorVersion ?? string.Empty).IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    filtered.Add(project);
                }
            }

            switch (_sortMode)
            {
                case HubProjectSortMode.Name:
                    filtered.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
                    break;
                case HubProjectSortMode.Version:
                    filtered.Sort((a, b) => string.Compare(b.EditorVersion, a.EditorVersion, StringComparison.OrdinalIgnoreCase));
                    break;
                case HubProjectSortMode.Path:
                    filtered.Sort((a, b) => string.Compare(a.Path, b.Path, StringComparison.OrdinalIgnoreCase));
                    break;
                default:
                    filtered.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
                    break;
            }

            projects.AddRange(filtered);
            UpdateSelectedIndex();
        }

        /// <summary>
        /// Refreshes the current list
        /// </summary>
        private void RefreshCurrentList()
        {
            RefreshBrowserLocalProjects();
            if (!IsBrowserProjectHost(BrowserLocalFileSystem.RefreshStatus()))
            {
                RefreshDesktopProjects();
            }
        }

        /// <summary>
        /// Updates the selected index
        /// </summary>
        private void UpdateSelectedIndex()
        {
            selectedProjectIndex = -1;
            if (string.IsNullOrEmpty(_selectedProjectPath))
            {
                return;
            }

            for (int i = 0; i < projects.Count; i++)
            {
                if (string.Equals(projects[i].Path, _selectedProjectPath, StringComparison.OrdinalIgnoreCase))
                {
                    selectedProjectIndex = i;
                    return;
                }
            }
        }

        /// <summary>
        /// Adds the unique using the specified list
        /// </summary>
        /// <param name="list">The list</param>
        /// <param name="project">The project</param>
        private static void AddUnique(List<Project> list, Project project)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Path, project.Path, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            list.Add(project);
        }

        /// <summary>
        /// Ises the project in list using the specified local id
        /// </summary>
        /// <param name="localId">The local id</param>
        /// <returns>The bool</returns>
        private bool IsProjectInList(string localId)
        {
            for (int i = 0; i < _allProjects.Count; i++)
            {
                if (BrowserLocalFileSystem.TryGetProjectId(_allProjects[i].Path, out string id) &&
                    string.Equals(id, localId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Renders local folder permission and project management controls in the Hub.</summary>
        internal void RenderBrowserLocalControls()
        {
            BrowserLocalFileSystemStatus status = BrowserLocalFileSystem.Current;
            if (!IsBrowserProjectHost(status))
            {
                return;
            }

            ImGui.Spacing();
            ImGui.TextDisabled("LOCAL COMPUTER PROJECTS");
            ImGui.TextWrapped("Open a folder from your computer, grant read/write permission and edit its scripts, scenes, assets and project settings directly from the browser engine.");
            if (ImGui.Button("Open local folder...##hubOpenLocalFolder"))
            {
                _browserMessage = "Choose a project folder in the browser dialog and grant read/write permission.";
                _browserMessageIsError = false;
                _autoOpenLocalAfterPick = true;
                BrowserLocalFileSystem.PickProject();
                _lastLocalSignature = "\0";
            }

            if (status.HasProject)
            {
                ImGui.SameLine();
                if (ImGui.Button("Grant folder access##hubGrantFolderAccess"))
                {
                    _browserMessage = "Requesting read/write permission for '" + status.Name + "'...";
                    _browserMessageIsError = false;
                    BrowserLocalFileSystem.RequestPermission();
                    _lastLocalSignature = "\0";
                }

                ImGui.SameLine();
                if (status.Ready && ImGui.Button("Open '" + status.Name + "'##hubOpenActiveLocal"))
                {
                    _pendingLocalOpenId = status.Id;
                    BrowserLocalFileSystem.OpenProject(status.Id);
                }
            }

            if (!status.Supported)
            {
                ImGui.TextDisabled("File System Access API is unavailable in this browser. Use a Chromium-based browser over HTTPS or localhost.");
            }
            else if (!status.HasProject)
            {
                ImGui.TextDisabled(IsEmbeddedSampleAvailable
                    ? "No local project folder is active. The embedded sample remains available."
                    : "No local project folder is active. Choose a folder to open a project.");
            }
            else
            {
                ImGui.TextDisabled("Active folder: " + status.Name + "  |  Permission: " + status.Permission +
                                   (status.Ready ? "  |  Read/write ready" : string.Empty));
            }

            if (status.Busy)
            {
                ImGui.TextDisabled("Waiting for browser folder selection or file permission...");
            }

            if (!string.IsNullOrEmpty(status.Notice) && string.IsNullOrEmpty(status.Error))
            {
                ImGui.TextDisabled(status.Notice);
            }

            string error = !string.IsNullOrEmpty(status.Error) ? status.Error : (_browserMessageIsError ? _browserMessage : string.Empty);
            if (!string.IsNullOrEmpty(error))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                ImGui.TextWrapped(error);
                ImGui.PopStyleColor();
            }
            else if (!string.IsNullOrEmpty(_browserMessage))
            {
                ImGui.TextDisabled(_browserMessage);
            }

            ImGui.Separator();
        }

        /// <summary>Renders the context menu for a project row.</summary>
        internal void RenderContextMenu(Project project, int index)
        {
            if (BrowserLocalFileSystem.TryGetProjectId(project.Path, out string localId))
            {
                if (ImGui.MenuItem(Loc.T("Open")))
                {
                    OpenProject(project);
                }

                if (ImGui.MenuItem("Forget local folder"))
                {
                    BrowserLocalFileSystem.ForgetProject(localId);
                    _lastLocalSignature = "\0";
                    RefreshBrowserLocalProjects();
                }
            }
            else
            {
                if (ImGui.MenuItem(Loc.T("Open")))
                {
                    OpenProject(project);
                }

                if (ImGui.MenuItem(Loc.T("Open Folder")))
                {
                    RevealInFinder(project.Path);
                }

                if (ImGui.MenuItem(Loc.T("Open in Terminal")))
                {
                    OpenInTerminal(project.Path);
                }

                HubProjectRecord record = _catalog.Find(project.Path);
                string pinLabel = record != null && record.Pinned ? Loc.T("Unpin") : Loc.T("Pin");
                if (ImGui.MenuItem(pinLabel))
                {
                    _catalog.SetPinned(project.Path, record == null || !record.Pinned);
                    _catalog.Save(out _);
                    RefreshCurrentList();
                }

                if (ImGui.MenuItem(Loc.T("Copy Path")))
                {
                    ImGui.SetClipboardText(project.Path ?? string.Empty);
                    SetFeedback("Copied project path.", false);
                }

                if (ImGui.MenuItem(Loc.T("Remove from List")))
                {
                    _catalog.Remove(project.Path);
                    _catalog.Save(out _);
                    if (string.Equals(_selectedProjectPath, project.Path, StringComparison.OrdinalIgnoreCase))
                    {
                        _selectedProjectPath = string.Empty;
                        _selectedInspection = null;
                    }

                    RefreshCurrentList();
                }
            }

            ImGui.EndPopup();
        }

        /// <inheritdoc />
        public override void OnDestroy()
        {
            _searchBuffer.Dispose();
            _projectNameBuffer.Dispose();
            _projectPathBuffer.Dispose();
            _editorVersionBuffer.Dispose();
            _promptBuffer.Dispose();
            _importPathBuffer.Dispose();
            _cloneUrlBuffer.Dispose();
            _cloneParentBuffer.Dispose();
            _cloneNameBuffer.Dispose();
        }
    }
}
