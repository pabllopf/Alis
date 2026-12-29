// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SpaceWork.cs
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

using Alis.Core.Graphic.Backends;
using System;
using System.IO;
using System.Runtime.InteropServices;
using Alis.App.Engine.Browser;
using Alis.App.Engine.Demos;
#if ALIS_EXTENSION_AI_AGENT
using Alis.App.Engine.Agent;
#endif
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Export;
using Alis.App.Engine.Extensions;
using Alis.App.Engine.Hub;
using Alis.App.Engine.Hub.Entities;
using Alis.App.Engine.Hub.Sections;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Windows;
using Alis.App.Engine.Windows.Settings;
using Alis.Core.Aspect.Data.Json;
using Alis.Core.Aspect.Data.Localization;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Core
{
    /// <summary>
    ///     The space work class
    /// </summary>
    public class SpaceWork
    {
        /// <summary>
        ///     Serialized project configuration used by browser builds (browser hosts have no persistent temp folder).
        /// </summary>
        private static string browserProjectConfig = string.Empty;
        /// <summary>
        /// The was editor playing
        /// </summary>
        private bool _wasEditorPlaying;
        /// <summary>
        /// The project
        /// </summary>
        private Project _project;
        /// <summary>
        /// The cached project tag/layer settings
        /// </summary>
        private ProjectTagLayerSettings _tagLayerSettings;
        /// <summary>
        /// The project root used to load the cached tag/layer settings
        /// </summary>
        private string _tagLayerSettingsRoot = "\0";
        /// <summary>
        /// The extension state initialized
        /// </summary>
        private bool _extensionStateInitialized;
        /// <summary>
        /// The extension state root
        /// </summary>
        private string _extensionStateRoot = "\0";
        /// <summary>
        /// The ai agent extension enabled
        /// </summary>
        private bool _aiAgentExtensionEnabled;

        /// <summary>
        ///     The icon demo
        /// </summary>
        public readonly IconDemo IconDemo = new IconDemo();

        /// <summary>
        ///     The im gui demo
        /// </summary>
        public readonly ImGuiDemo ImGuiDemo = new ImGuiDemo();

        /// <summary>
        ///     The im guizmo demo
        /// </summary>
        public readonly ImGuizmoDemo ImGuizmoDemo = new ImGuizmoDemo();

        /// <summary>
        ///     The im node demo
        /// </summary>
        public readonly ImNodeDemo ImNodeDemo = new ImNodeDemo();

        /// <summary>
        ///     The im plot demo
        /// </summary>
        public readonly ImPlotDemo ImPlotDemo = new ImPlotDemo();

        /// <summary>Gets the optional demo window manager shared by the Window → Demos menu.</summary>
        public DemoWindowManager Demos { get; }

        /// <summary>
        ///     The settings window
        /// </summary>
        public readonly SettingsWindow SettingsWindow;

        /// <summary>
        ///     The context
        /// </summary>
        public IntPtr ContextGui;

        /// <summary>
        ///     The font loaded 10 solid
        /// </summary>
        public ImFontPtr FontLoaded10Solid;

        /// <summary>
        ///     The font loaded 16 light
        /// </summary>
        public ImFontPtr FontLoaded16Light;

        /// <summary>
        ///     The font loaded 16 solid
        /// </summary>
        public ImFontPtr FontLoaded16Solid;

        /// <summary>
        ///     The font loaded 30 bold
        /// </summary>
        public ImFontPtr FontLoaded30Bold;

        /// <summary>
        ///     The font loaded 30 bold
        /// </summary>
        public ImFontPtr FontLoaded45Bold;

        /// <summary>
        ///     The io
        /// </summary>
        public ImGuiIoPtr io;

        /// <summary>
        ///     The quit
        /// </summary>
        public bool IsRunning = true;

        /// <summary>
        ///     The renderer game
        /// </summary>
        public IntPtr RendererGame;

        /// <summary>
        ///     The style
        /// </summary>
        public ImGuiStyle Style;

        /// <summary>
        ///     Gets or sets the value of the viewport
        /// </summary>
        public ImGuiViewportPtr Viewport;

        /// <summary>
        ///     The window
        /// </summary>
        public IntPtr Window;

        /// <summary>
        ///     Initializes a new instance of the <see cref="SpaceWork" /> class
        /// </summary>
        public SpaceWork()
        {
            Aspect = new EngineAspectRuntime();
            Alis.Core.Graphic.TextureLibrary.BrowserFileReader = BrowserLocalFileSystem.ReadTextureBytes;
            GraphicsBackendSettings.RegisterBackends();
            ToolWindows = new EditorToolWindowManager();
            Editor = new EditorState();
            AssetPreview = new AssetPreviewController();
            Demos = new DemoWindowManager(IconDemo, ImGuiDemo, ImPlotDemo, ImNodeDemo, ImGuizmoDemo);
            TopMenuAction.SetSpaceWork(this);
            TopMenu = new TopMenu(this);
            TopMenuMac = new TopMenuMac(this);
            DockSpaceMenu = new DockSpaceMenu(this);
            BuildAndRun = new EngineBuildAndRunRunner(this);
            ConsoleWindow = new ConsoleWindow(this);
            GameWindow = new GameWindow(this);
            SettingsWindow = new SettingsWindow(this);
            ShortcutsWindow = new ShortcutsWindow(this);
            InspectorWindow = new InspectorWindow(this);
            NodeGraphWindow = new NodeGraphWindow(this);
            ScriptEditorWindow = new ScriptEditorWindow(this);
            ExtensionsWindow = new ExtensionsWindow(this);
            AgentsWindow = new AgentsWindow(this);
#if ALIS_EXTENSION_AI_AGENT
            AgentRuntime = new AgentRuntime(this);
#endif
            SolutionWindow = new SolutionWindow(this);
            SceneWindow = new SceneWindow(this);
            ProjectWindow = new ProjectWindow(this);
            AudioPlayerWindow = new AudioPlayerWindow(this);
            PreviewWindow = new PreviewWindow(this);
            VideoPlayerWindow = new VideoPlayerWindow(this);
            MetricsWindow = new MetricsWindow(this);
            AssetsWindow = new AssetsWindow(this);
            ChangesWindow = new ChangesWindow(this);
            HistoryWindow = new HistoryWindow(this);
            ExportWindow = new ExportWindow(this);
            NotificationsWindow = new NotificationsWindow(this);

            ToolWindows.RegisterWindow(EditorToolWindowId.Hierarchy, SolutionWindow.NameWindow);
            ToolWindows.RegisterWindow(EditorToolWindowId.Project, ProjectWindow.NameWindow);
            ToolWindows.RegisterWindow(EditorToolWindowId.Inspector, InspectorWindow.NameWindow);
            ToolWindows.RegisterWindow(EditorToolWindowId.NodeGraph, NodeGraphWindow.WindowName);
            ToolWindows.RegisterWindow(EditorToolWindowId.ScriptEditor, ScriptEditorWindow.WindowName);
            ToolWindows.RegisterWindow(EditorToolWindowId.Assets, AssetsWindow.WindowName);
            ToolWindows.RegisterWindow(EditorToolWindowId.Console, ConsoleWindow.NameWindow);
            ToolWindows.RegisterWindow(EditorToolWindowId.Preview, PreviewWindow.WindowName);
            ToolWindows.RegisterWindow(EditorToolWindowId.AudioPlayer, AudioPlayerWindow.WindowName);
            ToolWindows.RegisterWindow(EditorToolWindowId.VideoPlayer, VideoPlayerWindow.WindowName);
            ToolWindows.RegisterWindow(EditorToolWindowId.Settings, SettingsWindow.WindowName);
            ToolWindows.RegisterWindow(EditorToolWindowId.Scene, SceneWindow.NameWindow);
            ToolWindows.RegisterWindow(EditorToolWindowId.Game, GameWindow.NameWindow);
            ToolWindows.RegisterWindow(EditorToolWindowId.Metrics, MetricsWindow.NameWindow);
            ToolWindows.RegisterWindow(EditorToolWindowId.Changes, ChangesWindow.WindowName);
            ToolWindows.RegisterWindow(EditorToolWindowId.History, HistoryWindow.WindowName);
            ToolWindows.RegisterWindow(EditorToolWindowId.Export, ExportWindow.WindowName);
            ToolWindows.RegisterWindow(EditorToolWindowId.Notifications, NotificationsWindow.WindowName);
            ToolWindows.ResetToStartupDefaults();

            BottomMenu = new BottomMenu(this);
            HubWindow = new HubWindow(this);

            if (OperatingSystem.IsBrowser())
            {
                BrowserLocalFileSystemStatus localStatus = BrowserLocalFileSystem.RefreshStatus();
                if (localStatus.HasProject && localStatus.Ready)
                {
                    Project = new Project(localStatus.Name, BrowserLocalFileSystem.GetProjectPath(localStatus.Id),
                        "Local folder", "now", "0.8.6");
                    browserProjectConfig = JsonNativeAot.Serialize(Project);
                }
                else if (string.IsNullOrEmpty(browserProjectConfig))
                {
                    Project = CreateDefaultProject(true);
                    browserProjectConfig = JsonNativeAot.Serialize(Project);
                }
                else
                {
                    Project = NormalizeProjectForBuild(JsonNativeAot.Deserialize<Project>(browserProjectConfig), true);
                    browserProjectConfig = JsonNativeAot.Serialize(Project);
                }

                return;
            }

            string configPath = Path.Combine(Path.GetTempPath(), "projectConfig.json");
            Project loadedProject = default;
            bool hasLoadedProject = false;
            try
            {
                if (File.Exists(configPath))
                {
                    string projectPath = File.ReadAllText(configPath);
                    if (!string.IsNullOrWhiteSpace(projectPath))
                    {
                        loadedProject = JsonNativeAot.Deserialize<Project>(projectPath);
                        hasLoadedProject = true;
                    }
                }
            }
            catch (Exception exception)
            {
                EngineDiagnostics.Warning("SpaceWork", "PROJECT_CONFIG_LOAD_FAILED",
                    "Could not load startup project configuration; falling back to defaults: " + exception.Message);
                hasLoadedProject = false;
            }

            if (!hasLoadedProject || string.IsNullOrWhiteSpace(loadedProject.Name))
            {
                loadedProject = CreateDefaultProject(false);
                TrySaveStartupProject(configPath, loadedProject);
            }
            else if (!EngineBuildInfo.IsDebugBuild && ProjectsSection.IsEmbeddedSamplePath(loadedProject.Path))
            {
                loadedProject = CreateDefaultProject(false);
                TrySaveStartupProject(configPath, loadedProject);
            }

            Project = loadedProject;
        }

        /// <summary>
        /// Creates the default project using the specified browser
        /// </summary>
        /// <param name="browser">The browser</param>
        /// <returns>The project</returns>
        private static Project CreateDefaultProject(bool browser)
        {
            if (EngineBuildInfo.IsDebugBuild)
            {
                return new Project(browser ? "Browser Project (latest)" : "MacOS Project (latest)",
                    ProjectsSection.GetSamplePath(), "NOT CONNECTED", browser ? "now" : "3 days ago", "v0.8.6");
            }

            return new Project(browser ? "Browser Project" : "Alis Project", string.Empty, "NOT CONNECTED",
                browser ? "now" : "Never", "v0.8.6");
        }

        /// <summary>Writes the startup project configuration atomically and logs failures.</summary>
        private static void TrySaveStartupProject(string configPath, Project project)
        {
            try
            {
                AtomicFile.WriteAllText(configPath, JsonNativeAot.Serialize(project));
            }
            catch (Exception exception)
            {
                EngineDiagnostics.Warning("SpaceWork", "PROJECT_CONFIG_SAVE_FAILED",
                    "Could not save startup project configuration: " + exception.Message);
            }
        }

        /// <summary>
        /// Normalizes the project for build using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="browser">The browser</param>
        /// <returns>The project</returns>
        private static Project NormalizeProjectForBuild(Project project, bool browser)
        {
            return !EngineBuildInfo.IsDebugBuild && ProjectsSection.IsEmbeddedSamplePath(project.Path)
                ? CreateDefaultProject(browser)
                : project;
        }

        /// <summary>
        ///     Gets the value of the is mac os
        /// </summary>
        public static bool IsMacOs => RuntimeInformation.IsOSPlatform(OSPlatform.OSX);


        /// <summary>
        ///     Gets the 2D editor state shared by the editor windows.
        /// </summary>
        public EditorState Editor { get; }

        /// <summary>
        ///     Gets the Alis.Core.Aspect runtime services (time, logging, memory, data, math, fluent and core marker).
        /// </summary>
        public EngineAspectRuntime Aspect { get; }

        /// <summary>
        ///     Gets the shared editor top menu definition renderer.
        /// </summary>
        public TopMenu TopMenu { get; }

        /// <summary>
        ///     Gets the native macOS application menu installer.
        /// </summary>
        public TopMenuMac TopMenuMac { get; }

        /// <summary>
        ///     Gets or sets the active workspace presented by the host window.
        /// </summary>
        public HostMode Mode { get; private set; } = HostMode.Editor;

        /// <summary>
        ///     Gets whether the unified host is currently presenting the Hub workspace.
        /// </summary>
        public bool IsHubMode => Mode == HostMode.Hub;

        /// <summary>
        ///     Gets the integrated Hub workspace rendered in Hub mode.
        /// </summary>
        public HubWindow HubWindow { get; }

        /// <summary>
        ///     Gets or sets whether the host loop should exit after the current frame.
        /// </summary>
        public bool QuitRequested { get; set; }

        /// <summary>
        ///     Switches the host to the requested workspace.
        /// </summary>
        /// <param name="mode">The workspace to present.</param>
        public void SetMode(HostMode mode)
        {
            Mode = mode;
        }

        /// <summary>
        ///     Switches the host to the Hub workspace.
        /// </summary>
        public void OpenHub()
        {
            SetMode(HostMode.Hub);
        }

        /// <summary>
        ///     Switches the host to the 2D editor workspace.
        /// </summary>
        public void OpenEditor()
        {
            SetMode(HostMode.Editor);
        }

        /// <summary>
        ///     Activates the supplied Hub project in the shared editor workspace.
        /// </summary>
        /// <param name="project">The selected project.</param>
        public void OpenProjectInEditor(Project project)
        {
            if (!EngineBuildInfo.IsDebugBuild && ProjectsSection.IsEmbeddedSamplePath(project.Path))
            {
                return;
            }

            Project = project;
            ReloadTagLayerSettings();
            if (OperatingSystem.IsBrowser() && BrowserLocalFileSystem.TryGetProjectId(project.Path, out string localId) &&
                BrowserLocalFileSystem.Current.CanUseFiles &&
                !string.Equals(BrowserLocalFileSystem.Current.Id, localId, StringComparison.OrdinalIgnoreCase))
            {
                BrowserLocalFileSystem.OpenProject(localId);
            }

            RefreshExtensionStates(true);
            OpenEditor();
        }

        /// <summary>
        ///     Gets the project-wide tags and logical layers loaded from <c>project.tags-layers.json</c>.
        /// </summary>
        public ProjectTagLayerSettings TagLayerSettings
        {
            get
            {
                string root = Project.Path ?? string.Empty;
                if (_tagLayerSettings == null ||
                    !string.Equals(_tagLayerSettingsRoot, root, StringComparison.Ordinal))
                {
                    _tagLayerSettings = ProjectTagLayerStore.Load(root);
                    _tagLayerSettingsRoot = root;
                }

                return _tagLayerSettings;
            }
        }

        /// <summary>Reloads project tag/layer settings from the active project root.</summary>
        public void ReloadTagLayerSettings()
        {
            _tagLayerSettings = null;
            _tagLayerSettingsRoot = "\0";
        }

        /// <summary>Adds or selects a tag in the active project and persists the settings.</summary>
        public bool TryAddTag(string name, out string tag, out string error)
        {
            tag = string.Empty;
            ProjectTagLayerSettings settings = TagLayerSettings.Clone();
            if (!settings.TryAddTag(name, out tag, out error))
            {
                return false;
            }

            if (!ProjectTagLayerStore.Save(Project.Path ?? string.Empty, settings, out error))
            {
                return false;
            }

            _tagLayerSettings = settings;
            _tagLayerSettingsRoot = Project.Path ?? string.Empty;
            return true;
        }

        /// <summary>Adds or selects a layer in the active project and persists the settings.</summary>
        public bool TryAddLayer(string name, out int layer, out string error)
        {
            layer = 0;
            ProjectTagLayerSettings settings = TagLayerSettings.Clone();
            if (!settings.TryAddLayer(name, out layer, out error))
            {
                return false;
            }

            if (!ProjectTagLayerStore.Save(Project.Path ?? string.Empty, settings, out error))
            {
                return false;
            }

            _tagLayerSettings = settings;
            _tagLayerSettingsRoot = Project.Path ?? string.Empty;
            return true;
        }

        /// <summary>Gets whether the optional ai.agent extension is compiled and enabled for the active project.</summary>
        public bool IsAiAgentExtensionEnabled
        {
            get
            {
                RefreshExtensionStates();
                return _aiAgentExtensionEnabled;
            }
        }

        /// <summary>Returns whether a tool window can be presented for the active project.</summary>
        public bool IsToolWindowAvailable(EditorToolWindowId id)
        {
            return id != EditorToolWindowId.Agents || IsAiAgentExtensionEnabled;
        }

        /// <summary>
        ///     Refreshes cached extension availability for the active project and reacts to changes by
        ///     stopping or synchronizing the optional agent runtime and rebuilding native menus.
        /// </summary>
        public void RefreshExtensionStates(bool force = false)
        {
            string root = _project.Path ?? string.Empty;
            if (!force && _extensionStateInitialized &&
                string.Equals(_extensionStateRoot, root, StringComparison.Ordinal))
            {
                return;
            }

            bool rootChanged = _extensionStateInitialized &&
                               !string.Equals(_extensionStateRoot, root, StringComparison.Ordinal);
            _extensionStateRoot = root;
            _extensionStateInitialized = true;
            bool enabled = AiAgentExtension.IsEnabled(root);
            bool changed = enabled != _aiAgentExtensionEnabled;
            _aiAgentExtensionEnabled = enabled;
            if (!changed && !force && !rootChanged)
            {
                return;
            }

#if ALIS_EXTENSION_AI_AGENT
            if (changed || force || rootChanged)
            {
                if (enabled)
                {
                    AgentRuntime?.SyncWithProject();
                }
                else
                {
                    AgentRuntime?.StopServer();
                }
            }
#endif
            TopMenuMac?.RefreshMenus();
        }

        /// <summary>
        ///     Gets the tool window visibility, focus and dock management state.
        /// </summary>
        public EditorToolWindowManager ToolWindows { get; }

        /// <summary>
        ///     Gets the shared asset preview controller rendered by the preview/player windows.
        /// </summary>
        public AssetPreviewController AssetPreview { get; }

        /// <summary>
        ///     Gets the value of the console window
        /// </summary>
        internal ConsoleWindow ConsoleWindow { get; }

        /// <summary>
        ///     Gets the value of the game window
        /// </summary>
        internal GameWindow GameWindow { get; }

        /// <summary>Gets the standalone Shortcuts configuration window.</summary>
        public ShortcutsWindow ShortcutsWindow { get; }

        /// <summary>
        ///     Gets the value of the inspector window
        /// </summary>
        internal InspectorWindow InspectorWindow { get; }

        /// <summary>
        ///     Gets the visual node-script graph editor window.
        /// </summary>
        internal NodeGraphWindow NodeGraphWindow { get; }

        /// <summary>Gets the in-engine C# script editor window.</summary>
        internal ScriptEditorWindow ScriptEditorWindow { get; }

        /// <summary>Gets the plugin and extension manager window.</summary>
        internal ExtensionsWindow ExtensionsWindow { get; }

        /// <summary>Gets the agent and MCP configuration window.</summary>
        internal AgentsWindow AgentsWindow { get; }
#if ALIS_EXTENSION_AI_AGENT
        /// <summary>Gets the embedded agent/MCP runtime.</summary>
        internal AgentRuntime AgentRuntime { get; }
#endif

        /// <summary>
        ///     Gets the value of the solution window
        /// </summary>
        internal SolutionWindow SolutionWindow { get; }

        /// <summary>
        ///     Gets the value of the scene window
        /// </summary>
        internal SceneWindow SceneWindow { get; }

        /// <summary>
        ///     Gets the value of the project window
        /// </summary>
        internal ProjectWindow ProjectWindow { get; }


        /// <summary>
        ///     Gets the value of the dock space menu
        /// </summary>
        internal DockSpaceMenu DockSpaceMenu { get; }

        /// <summary>Gets the toolbar build-and-run coordinator.</summary>
        internal EngineBuildAndRunRunner BuildAndRun { get; }

        /// <summary>
        ///     Gets the value of the bottom menu
        /// </summary>
        internal BottomMenu BottomMenu { get; }

        /// <summary>
        ///     Gets the value of the audio player window
        /// </summary>
        internal AudioPlayerWindow AudioPlayerWindow { get; }

        /// <summary>
        ///     Gets the dedicated image and sprite-sheet preview window.
        /// </summary>
        internal PreviewWindow PreviewWindow { get; }

        /// <summary>
        ///     Gets the dedicated video player window.
        /// </summary>
        internal VideoPlayerWindow VideoPlayerWindow { get; }

        /// <summary>
        ///     Gets the live runtime metrics dashboard window.
        /// </summary>
        internal MetricsWindow MetricsWindow { get; }

        /// <summary>Gets the editor notification timeline center.</summary>
        public NotificationCenter Notifications { get; } = new NotificationCenter();

        /// <summary>Gets the active background process tracker shown in the status bar.</summary>
        public BackgroundProcessCenter BackgroundProcesses { get; } = new BackgroundProcessCenter();

        /// <summary>Gets the Rider-style Notifications tool window.</summary>
        internal NotificationsWindow NotificationsWindow { get; }

        /// <summary>Gets the source-control working tree changes window.</summary>
        internal ChangesWindow ChangesWindow { get; }

        /// <summary>Gets the Git history and branches window.</summary>
        internal HistoryWindow HistoryWindow { get; }

        /// <summary>Gets the platform export/build window.</summary>
        internal ExportWindow ExportWindow { get; }

        /// <summary>
        ///     Gets the value of the assets window
        /// </summary>
        internal AssetsWindow AssetsWindow { get; }

        /// <summary>
        ///     Gets or sets the value of the fps
        /// </summary>
        public int Fps { get; set; } = 60;

        /// <summary>
        ///     Gets or sets the value of the project
        /// </summary>
        public Project Project
        {
            get => _project;
            set
            {
                _project = value;
                _extensionStateInitialized = false;
            }
        }

        /// <summary>
        ///     Gets or sets the value of the font texture id
        /// </summary>
        public uint FontTextureId { get; set; }

        /// <summary>
        /// Gets or sets the value of the width main window
        /// </summary>
        public int WidthMainWindow { get; set; } = 1920; 
        /// <summary>
        /// Gets or sets the value of the height main window
        /// </summary>
        public int HeightMainWindow { get; set; } = 1080;
        
        /// <summary>
        ///     Initializes this instance
        /// </summary>
        public void OnInit()
        {
            ImGuiDemo.Initialize();
            ImPlotDemo.Initialize();
            ImGuizmoDemo.Initialize();
            ImNodeDemo.Initialize();
            IconDemo.Initialize();


            TopMenu.Initialize();
            TopMenuMac.Initialize();
            BottomMenu.Initialize();
            ConsoleWindow.Initialize();
            GameWindow.Initialize();
            InspectorWindow.Initialize();
            NodeGraphWindow.Initialize();
            ScriptEditorWindow.Initialize();
            ExtensionsWindow.Initialize();
            AgentsWindow.Initialize();
            SolutionWindow.Initialize();
            SceneWindow.Initialize();
            ProjectWindow.Initialize();
            AudioPlayerWindow.Initialize();
            PreviewWindow.Initialize();
            VideoPlayerWindow.Initialize();
            MetricsWindow.Initialize();
            AssetsWindow.Initialize();
            ChangesWindow.Initialize();
            HistoryWindow.Initialize();
            ExportWindow.Initialize();
            NotificationsWindow.Initialize();
            SettingsWindow.Initialize();
            ShortcutsWindow.Initialize();
            HubWindow.OnInit();
        }
        

        /// <summary>
        ///     Starts this instance
        /// </summary>
        public void OnStart()
        {
            ImGuiDemo.Start();
            ImPlotDemo.Start();
            ImGuizmoDemo.Start();
            ImNodeDemo.Start();
            IconDemo.Start();

            
            TopMenu.Start();
            TopMenuMac.Start();
            BottomMenu.Start();
            ConsoleWindow.Start();
            GameWindow.Start();
            InspectorWindow.Start();
            NodeGraphWindow.Start();
            ScriptEditorWindow.Start();
            ExtensionsWindow.Start();
            AgentsWindow.Start();
#if ALIS_EXTENSION_AI_AGENT
            AgentRuntime.SyncWithProject();
#endif
            RefreshExtensionStates(true);
            SolutionWindow.Start();
            SceneWindow.Start();
            ProjectWindow.Start();
            AudioPlayerWindow.Start();
            PreviewWindow.Start();
            VideoPlayerWindow.Start();
            MetricsWindow.Start();
            AssetsWindow.Start();
            ChangesWindow.Start();
            HistoryWindow.Start();
            ExportWindow.Start();
            NotificationsWindow.Start();
            SettingsWindow.Start();
            ShortcutsWindow.Start();
            HubWindow.OnStart();
        }

        /// <summary>
        ///     Reads gameplay input from the ImGui keyboard state.
        /// </summary>
        private static SceneInputState ReadGameplayInput()
        {
            return new SceneInputState
            {
                MoveLeft = ImGui.IsKeyDown(ImGuiKey.A) || ImGui.IsKeyDown(ImGuiKey.LeftArrow),
                MoveRight = ImGui.IsKeyDown(ImGuiKey.D) || ImGui.IsKeyDown(ImGuiKey.RightArrow),
                MoveUp = ImGui.IsKeyDown(ImGuiKey.W) || ImGui.IsKeyDown(ImGuiKey.UpArrow),
                MoveDown = ImGui.IsKeyDown(ImGuiKey.S) || ImGui.IsKeyDown(ImGuiKey.DownArrow),
                Jump = ImGui.IsKeyDown(ImGuiKey.Space),
                Action = ImGui.IsKeyDown(ImGuiKey.E),
                Fire = ImGui.IsKeyDown(ImGuiKey.F)
            };
        }

        /// <summary>
        ///     Starts play mode and focuses the Game window so the running game is visible immediately.
        /// </summary>
        public void PlayAndFocusGame()
        {
            Editor?.Play();
            ToolWindows?.ShowAndFocus(EditorToolWindowId.Game);
        }

        /// <summary>
        ///     Stops play mode, resets the scene to its editor snapshot and focuses the Game
        ///     window ready for the next Play.
        /// </summary>
        public void ResetPlayAndFocusGame()
        {
            Editor?.ResetPlay();
            ToolWindows?.ShowAndFocus(EditorToolWindowId.Game);
        }

        /// <summary>
        ///     Builds and launches the target selected in the toolbar target selector.
        /// </summary>
        public bool BuildAndRunSelectedTarget()
        {
            EngineExportTarget target = DockSpaceMenu?.SelectedTarget;
            if (target == null)
            {
                string message = Loc.T("No build target is selected.");
                Editor?.SetStatus(message);
                ConsoleWindow?.WriteLine(message, true);
                return false;
            }

            return BuildAndRun.BuildAndRun(target.Id);
        }

        /// <summary>
        ///     Updates this instance
        /// </summary>
        /// <param name="scaleFactor"></param>
        public void OnRender(float scaleFactor)
        {
            BuildAndRun?.Poll();
            if (Mode == HostMode.Hub)
            {
                HubWindow.OnRender(scaleFactor);
                return;
            }

            RefreshExtensionStates();
#if ALIS_EXTENSION_AI_AGENT
            AgentRuntime?.ProcessEditorCommands();
#endif
            Editor?.SetGameplayInput(ReadGameplayInput());
            Editor?.Tick((float) ImGui.GetIo().DeltaTime);
            if (Editor != null)
            {
                bool playing = Editor.IsPlaying;
                if (playing && !_wasEditorPlaying)
                {
                    ToolWindows?.ShowAndFocus(EditorToolWindowId.Game);
                }

                _wasEditorPlaying = playing;
            }
            try
            {
                AssetPreview?.Update((float) ImGui.GetIo().DeltaTime);
            }
            catch
            {
                // Keep the editor rendering if a platform media backend fails.
            }

            ImGuiDemo.Run();
            ImPlotDemo.Run();
            ImGuizmoDemo.Run();
            ImNodeDemo.Run();
            IconDemo.Run();

            EditorToolWindowManager toolWindows = ToolWindows;
            toolWindows?.BeginFocusFrame();
            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Settings))
            {
                SettingsWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Console))
            {
                ConsoleWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Game))
            {
                GameWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Inspector))
            {
                InspectorWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.NodeGraph))
            {
                NodeGraphWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.ScriptEditor))
            {
                ScriptEditorWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Extensions))
            {
                ExtensionsWindow.Render();
            }

            if (IsToolWindowAvailable(EditorToolWindowId.Agents) &&
                (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Agents)))
            {
                AgentsWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Hierarchy))
            {
                SolutionWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Scene))
            {
                SceneWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Project))
            {
                ProjectWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.AudioPlayer))
            {
                AudioPlayerWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Preview))
            {
                PreviewWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.VideoPlayer))
            {
                VideoPlayerWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Assets))
            {
                AssetsWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Changes))
            {
                ChangesWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.History))
            {
                HistoryWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Export))
            {
                ExportWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Notifications))
            {
                NotificationsWindow.Render();
            }

            if (toolWindows == null || toolWindows.PrepareRender(EditorToolWindowId.Metrics))
            {
                MetricsWindow.Render();
            }

            ShortcutsWindow.Render();
            BottomMenu.RenderInline();
        }
    }
}