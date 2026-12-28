using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Extensions;
using Alis.App.Engine.Localization;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Menus
{
    /// <summary>
    ///     Dispatches every editor menu action. Actions are explicit managed delegates (AOT-safe)
    ///     and never throw for UI interactions; modals cover rename, undo history, scene search
    ///     and unused-asset cleanup while every other command performs a real editor operation.
    /// </summary>
    public static class TopMenuAction
    {
        private static SpaceWork _spaceWork;
        private static bool _showAbout;
        private static bool _showUndoHistory;
        private static bool _showRename;
        private static bool _showSearch;
        private static bool _showRemoveUnused;
        private static int _renameTargetId;
        private static UiTextBuffer _renameBuffer;
        private static UiTextBuffer _searchBuffer;
        private static readonly List<SceneObject> SelectionScratch = new List<SceneObject>();
        private static readonly List<SceneObject> SearchScratch = new List<SceneObject>();
        private static readonly List<string> UnusedAssets = new List<string>();
        private static readonly Dictionary<string, Action> MenuActions = new Dictionary<string, Action>();

        private static UiTextBuffer RenameBuffer => _renameBuffer ?? (_renameBuffer = new UiTextBuffer(128));
        private static UiTextBuffer SearchQueryBuffer => _searchBuffer ?? (_searchBuffer = new UiTextBuffer(128));

        static TopMenuAction()
        {
            MenuActions["About Alis"] = AboutAlis;
            MenuActions["Preferences"] = Preferences;
            MenuActions["Quit Alis"] = QuitAlis;
            MenuActions["Open Hub"] = OpenHub;
            MenuActions["Open Editor"] = OpenEditor;
            MenuActions["Hub Projects"] = () => OpenHubSection(0);
            MenuActions["Hub Installs"] = () => OpenHubSection(1);
            MenuActions["Hub Learn"] = () => OpenHubSection(2);
            MenuActions["Hub Community"] = () => OpenHubSection(3);
            MenuActions["Hub Refresh"] = RefreshHub;
            MenuActions["Install Editor"] = () => OpenHubSection(1);

            MenuActions["New Scene"] = NewScene;
            MenuActions["Open Scene"] = OpenScene;
            if (EngineBuildInfo.IsDebugBuild)
            {
                MenuActions["Load Sample Scene"] = LoadSampleScene;
            }

            MenuActions["Revert Scene"] = RevertScene;
            MenuActions["Save"] = Save;
            MenuActions["Save As"] = Save;
            MenuActions["New Project"] = NewProject;
            MenuActions["Open Project"] = OpenProject;
            MenuActions["Save Project"] = SaveProject;
            MenuActions["New Script"] = NewScript;
            MenuActions["Save Script"] = SaveScript;
            MenuActions["Save All Scripts"] = SaveAllScripts;
            MenuActions["Export..."] = ShowExport;
            MenuActions["Build Profiles"] = BuildProfiles;
            MenuActions["Build And Run"] = BuildAndRun;
            MenuActions["Close"] = Close;

            MenuActions["Undo"] = Undo;
            MenuActions["Redo"] = Redo;
            MenuActions["Undo History"] = OpenUndoHistory;
            MenuActions["Select All"] = SelectAll;
            MenuActions["Deselect All"] = DeselectAll;
            MenuActions["Invert Selection"] = InvertSelection;
            MenuActions["Select Same Layer"] = SelectSameLayer;
            MenuActions["Select Same Tag"] = SelectSameTag;
            MenuActions["Select Next Object"] = () => SelectAdjacent(1);
            MenuActions["Select Previous Object"] = () => SelectAdjacent(-1);
            MenuActions["Cut"] = Cut;
            MenuActions["Copy"] = Copy;
            MenuActions["Paste"] = Paste;
            MenuActions["Paste at View Center"] = PasteAtViewCenter;
            MenuActions["Paste Special"] = PasteAtViewCenter;
            MenuActions["Duplicate"] = DuplicateGameObject;
            MenuActions["Rename"] = OpenRenameModal;
            MenuActions["Delete"] = DeleteGameObject;
            MenuActions["Frame Selected in Scene"] = FrameSelectedInScene;
            MenuActions["Frame Selected in Window under Cursor"] = FrameSelectedInScene;
            MenuActions["Lock View to Selected"] = ToggleViewLock;
            MenuActions["Search"] = OpenSearchModal;
            MenuActions["Play"] = Play;
            MenuActions["Pause"] = Pause;
            MenuActions["Step"] = Step;
            MenuActions["Stop"] = Stop;
            MenuActions["Reset Play"] = ResetPlay;
            MenuActions["Project Settings..."] = Preferences;
            MenuActions["Clear All PlayerPrefs"] = ClearAllPlayerPrefs;
            MenuActions["Graphics Settings..."] = OpenGraphicsSettings;
            MenuActions["Graphics Tier"] = CycleGraphicsTier;
            MenuActions["Rendering"] = ToggleColorGrading;

            MenuActions["Toggle Grid"] = ToggleGrid;
            MenuActions["Toggle Snap"] = ToggleSnap;
            MenuActions["Zoom In"] = ZoomIn;
            MenuActions["Zoom Out"] = ZoomOut;
            MenuActions["Reset Zoom"] = ResetZoom;
            MenuActions["Frame Scene"] = FrameScene;
            MenuActions["Frame Selected"] = FrameSelectedInScene;
            MenuActions["Reset View"] = ResetView;
            MenuActions["Toggle Fullscreen"] = ToggleFullscreen;
            MenuActions["Toggle VSync"] = ToggleVSync;
            MenuActions["Show All Tool Windows"] = ShowAllToolWindows;
            MenuActions["Reset Layout"] = ResetLayout;

            MenuActions["Create"] = ShowAssets;
            MenuActions["Import New Asset..."] = ShowAssets;
            MenuActions["Import Package..."] = ShowAssets;
            MenuActions["Export Package..."] = ShowAssets;
            MenuActions["Find References In Scene"] = FindReferencesInScene;
            MenuActions["Open Asset..."] = ShowAssets;
            MenuActions["Reimport"] = ReimportAssets;
            MenuActions["Reimport All"] = ReimportAssets;
            MenuActions["Refresh"] = RefreshAssets;
            MenuActions["Remove Unused Assets"] = OpenRemoveUnusedModal;
            MenuActions["Show Assets Window"] = ShowAssets;

            MenuActions["Create Empty"] = CreateEmpty;
            MenuActions["Create Empty Child"] = CreateEmptyChild;
            MenuActions["Create Empty at View"] = CreateEmpty;
            MenuActions["2D Object"] = Create2DObject;
            MenuActions["Rectangle"] = () => CreateShape(SceneShapeKind.Rectangle);
            MenuActions["Circle"] = () => CreateShape(SceneShapeKind.Circle);
            MenuActions["Triangle"] = () => CreateShape(SceneShapeKind.Triangle);
            MenuActions["Capsule"] = () => CreateShape(SceneShapeKind.Capsule);
            MenuActions["Line"] = () => CreateShape(SceneShapeKind.Line);
            MenuActions["Polygon"] = () => CreateShape(SceneShapeKind.Polygon);
            MenuActions["Text"] = () => CreateShape(SceneShapeKind.Text);
            MenuActions["UI Text"] = CreateUiText;
            MenuActions["UI"] = CreateUiText;
            MenuActions["Audio Source"] = CreateAudioSource;
            MenuActions["Audio"] = ShowAudioPlayer;
            MenuActions["Bring Forward"] = () => MoveOrder(1);
            MenuActions["Send Backward"] = () => MoveOrder(-1);
            MenuActions["Align With View"] = AlignWithView;
            MenuActions["Align View to Selected"] = FrameSelectedInScene;
            MenuActions["Move to View"] = MoveToView;

            MenuActions["Add Component"] = ShowInspector;
            MenuActions["Physics 2D"] = TogglePhysicsOnSelection;
            MenuActions["Rendering 2D"] = AddAnimationClipToSelection;
            MenuActions["Add Audio Clip"] = AddAudioClipToSelection;
            MenuActions["Scripts"] = EnsureNodeGraphOnSelection;
            MenuActions["Scripts Component"] = EnsureNodeGraphOnSelection;
            MenuActions["Player Controller"] = () => AddBehaviorToSelection(SceneBehaviorKind.PlayerController);
            MenuActions["Patrol"] = () => AddBehaviorToSelection(SceneBehaviorKind.Patrol);
            MenuActions["Rotator"] = () => AddBehaviorToSelection(SceneBehaviorKind.Rotator);
            MenuActions["Follow Target"] = () => AddBehaviorToSelection(SceneBehaviorKind.FollowTarget);
            MenuActions["Oscillator"] = () => AddBehaviorToSelection(SceneBehaviorKind.Oscillator);
            MenuActions["Trigger Actions"] = () => AddBehaviorToSelection(SceneBehaviorKind.TriggerActions);

            MenuActions["Sprite Editor"] = ShowAssets;
            MenuActions["Animation Editor"] = ShowInspector;
            MenuActions["Scene Summary"] = ShowSceneSummary;
            MenuActions["Console Command Help"] = ConsoleCommandHelp;
            MenuActions["Open Node Graph Editor"] = ShowNodeGraph;
            MenuActions["Open Script Editor"] = ShowScriptEditor;
            MenuActions["Extensions..."] = ShowExtensions;
            MenuActions["Plugins..."] = ShowExtensions;
            MenuActions["Agents..."] = ShowAgents;
            MenuActions["Open Agents"] = ShowAgents;
            MenuActions["AI Assistant..."] = ShowAgents;
            MenuActions["Open AI Assistant"] = ShowAgents;
            MenuActions["AI Assistant"] = ShowAgents;
            MenuActions["Open Console"] = ShowConsole;
            MenuActions["Open Asset Browser"] = ShowAssets;
            MenuActions["Open Settings"] = ShowSettings;

            MenuActions["General"] = ShowSettings;
            MenuActions["Scene View"] = ShowScene;
            MenuActions["Game View"] = ShowGame;
            MenuActions["Inspector"] = ShowInspector;
            MenuActions["Hierarchy"] = ShowHierarchy;
            MenuActions["Console"] = ShowConsole;
            MenuActions["Node Graph"] = ShowNodeGraph;
            MenuActions["Script Editor"] = ShowScriptEditor;
            MenuActions["Extensions"] = ShowExtensions;
            MenuActions["Plugins"] = ShowExtensions;
            MenuActions["Agents"] = ShowAgents;
            MenuActions["Assets"] = ShowAssets;
            MenuActions["Project"] = ShowProject;
            MenuActions["Audio Player"] = ShowAudioPlayer;
            MenuActions["Preview"] = ShowPreview;
            MenuActions["Video Player"] = ShowVideoPlayer;
            MenuActions["Runtime Metrics"] = ShowMetrics;
            MenuActions["Settings"] = ShowSettings;

            MenuActions["Show Changes"] = ShowChanges;
            MenuActions["Show History"] = ShowHistory;
            MenuActions["Git Init"] = GitInit;
            MenuActions["Git Refresh"] = GitRefresh;
            MenuActions["Git Stage All"] = GitStageAll;
            MenuActions["Git Unstage All"] = GitUnstageAll;
            MenuActions["Git Fetch"] = GitFetch;
            MenuActions["Git Pull"] = GitPull;
            MenuActions["Git Push"] = GitPush;
            MenuActions["Git Sync"] = GitSync;
            MenuActions["Open on GitHub"] = OpenOnGitHub;
            MenuActions["Create Pull Request"] = CreatePullRequest;

            MenuActions["Alis Manual"] = AlisManual;
            MenuActions["API Reference"] = ApiReference;
            MenuActions["Report Bug"] = ReportBug;
            MenuActions["Report a Bug"] = ReportBug;
            MenuActions["Alis Website"] = AlisWebsite;
            MenuActions["Documentation"] = ApiReference;

            // Legacy aliases keep old identifiers functional for automation and shortcuts.
            MenuActions["Select Children"] = SelectSameTag;
            MenuActions["Select Prefab Root"] = SelectSameLayer;
            MenuActions["Selection Groups"] = SelectSameLayer;
        }

        /// <summary>Sets the active space work used by menu commands.</summary>
        public static void SetSpaceWork(SpaceWork space)
        {
            _spaceWork = space;
        }

        /// <summary>Returns a snapshot of every registered menu action identifier.</summary>
        public static IReadOnlyList<string> GetRegisteredActions()
        {
            return new List<string>(MenuActions.Keys);
        }

        /// <summary>Executes the named menu action, logging unknown identifiers without throwing.</summary>
        public static void ExecuteMenuAction(string action)
        {
            if (string.IsNullOrEmpty(action))
            {
                return;
            }

            if (action.StartsWith("language:", StringComparison.OrdinalIgnoreCase))
            {
                EngineLocalization.SetLanguage(action.Substring("language:".Length));
                return;
            }

            if (MenuActions.TryGetValue(action, out Action menuAction))
            {
                try
                {
                    menuAction.Invoke();
                }
                catch (Exception exception)
                {
                    Logger.Error(Loc.F("Menu action '{0}' failed: {1}", action, exception.Message));
                    Status(Loc.F("Menu action '{0}' failed.", action));
                    EngineDiagnostics.Error("Menus", "MENU_ACTION_FAILED",
                        "Menu action failed: " + action, exception, "action=" + action);
                }
            }
            else
            {
                Logger.Log(Loc.F("No logic implemented for {0}", action));
            }
        }

        /// <summary>
        ///     Renders modal windows requested by menu actions (About, Undo History, Rename,
        ///     Search Scene and Remove Unused Assets). Must be called each frame from an
        ///     active ImGui window.
        /// </summary>
        public static void RenderModals()
        {
            RenderAboutModal();
            RenderUndoHistoryModal();
            RenderRenameModal();
            RenderSearchModal();
            RenderRemoveUnusedModal();
        }

        private static void RenderAboutModal()
        {
            if (_showAbout)
            {
                _showAbout = false;
                ImGui.OpenPopup(Loc.T("About Alis"));
            }

            if (ImGui.BeginPopupModal(Loc.T("About Alis")))
            {
                ImGui.TextUnformatted(Loc.T("Alis Engine"));
                ImGui.TextUnformatted(Loc.T("Version latest"));
                ImGui.TextUnformatted(Loc.T("by Pablo Perdomo Falcón"));
                ImGui.Separator();
                ImGui.TextUnformatted(Loc.T("2D engine, editor, visual scripting and modular graphics backends."));
                ImGui.Spacing();
                if (ImGui.Button(Loc.T("Close")))
                {
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
            }
        }

        private static void RenderUndoHistoryModal()
        {
            if (_showUndoHistory)
            {
                _showUndoHistory = false;
                ImGui.OpenPopup(Loc.T("Undo History"));
            }

            if (!ImGui.BeginPopupModal(Loc.T("Undo History")))
            {
                return;
            }

            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                ImGui.TextDisabled(Loc.T("No editor is available."));
            }
            else
            {
                ImGui.TextUnformatted(Loc.F("Undo steps: {0}", editor.UndoCount));
                ImGui.TextUnformatted(Loc.F("Redo steps: {0}", editor.RedoCount));
                ImGui.TextDisabled(editor.CanUndo ? Loc.T("Last undo is on top.") : Loc.T("No undo history."));
            }

            ImGui.Separator();
            ImGui.BeginDisabled(editor == null || (!editor.CanUndo && !editor.CanRedo));
            if (ImGui.Button(Loc.T("Clear History")) && editor != null)
            {
                editor.ClearHistory();
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Close")))
            {
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }

        private static void RenderRenameModal()
        {
            if (_showRename)
            {
                _showRename = false;
                ImGui.OpenPopup(Loc.T("Rename Object"));
            }

            if (!ImGui.BeginPopupModal(Loc.T("Rename Object")))
            {
                return;
            }

            EditorState editor = _spaceWork?.Editor;
            SceneObject target = editor?.Scene.FindObject(_renameTargetId);
            if (target == null)
            {
                ImGui.TextDisabled(Loc.T("Select an object to rename."));
                if (ImGui.Button(Loc.T("Close")))
                {
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
                return;
            }

            ImGui.SetNextItemWidth(280f);
            bool entered = RenameBuffer.InputText("##RenameObjectInput", 128, ImGuiInputTextFlags.EnterReturnsTrue);
            if (ImGui.Button(Loc.T("Rename")) || entered)
            {
                if (editor.RenameObject(target.Id, RenameBuffer.Text))
                {
                    ImGui.CloseCurrentPopup();
                }
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Cancel")))
            {
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }

        private static void RenderSearchModal()
        {
            if (_showSearch)
            {
                _showSearch = false;
                ImGui.OpenPopup(Loc.T("Search Scene"));
            }

            if (!ImGui.BeginPopupModal(Loc.T("Search Scene")))
            {
                return;
            }

            ImGui.SetNextItemWidth(320f);
            SearchQueryBuffer.InputText("##SceneSearchInput", 128);
            ImGui.TextDisabled(Loc.T("Search objects by name."));
            EditorState editor = _spaceWork?.Editor;
            bool picked = false;
            if (editor != null)
            {
                string query = SearchQueryBuffer.Text.Trim();
                int shown = 0;
                int matches = 0;
                for (int i = 0; i < editor.Scene.Objects.Count; i++)
                {
                    SceneObject candidate = editor.Scene.Objects[i];
                    if (candidate == null ||
                        (query.Length > 0 &&
                         candidate.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0))
                    {
                        continue;
                    }

                    matches++;
                    if (shown >= 16)
                    {
                        continue;
                    }

                    if (ImGui.Selectable($"{candidate.Name} (#{candidate.Id})##sceneSearch{shown}", false))
                    {
                        editor.SelectObject(candidate.Id);
                        ShowWindow(EditorToolWindowId.Scene);
                        Status(Loc.F("Selected {0}.", candidate.Name));
                        picked = true;
                        break;
                    }

                    shown++;
                }

                if (picked)
                {
                    SearchQueryBuffer.Write(string.Empty);
                    ImGui.CloseCurrentPopup();
                }
                else if (matches == 0)
                {
                    ImGui.TextDisabled(query.Length == 0
                        ? Loc.T("The scene is empty.")
                        : Loc.T("No matching objects."));
                }
                else if (matches > shown)
                {
                    ImGui.TextDisabled(Loc.F("...and {0} more matches", matches - shown));
                }
            }
            else
            {
                ImGui.TextDisabled(Loc.T("No editor is available."));
            }

            ImGui.Separator();
            if (ImGui.Button(Loc.T("Close")))
            {
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }

        private static void RenderRemoveUnusedModal()
        {
            if (_showRemoveUnused)
            {
                _showRemoveUnused = false;
                ImGui.OpenPopup(Loc.T("Remove Unused Assets"));
            }

            if (!ImGui.BeginPopupModal(Loc.T("Remove Unused Assets")))
            {
                return;
            }

            if (UnusedAssets.Count == 0)
            {
                ImGui.TextDisabled(Loc.T("No unused assets were found."));
                if (ImGui.Button(Loc.T("Close")))
                {
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
                return;
            }

            ImGui.TextUnformatted(Loc.F("{0} unused assets found.", UnusedAssets.Count));
            int shown = Math.Min(8, UnusedAssets.Count);
            for (int i = 0; i < shown; i++)
            {
                ImGui.TextDisabled(Path.GetFileName(UnusedAssets[i]));
            }

            if (UnusedAssets.Count > shown)
            {
                ImGui.TextDisabled(Loc.F("...and {0} more matches", UnusedAssets.Count - shown));
            }

            ImGui.Separator();
            if (ImGui.Button(Loc.T("Remove") + "##removeUnusedConfirm"))
            {
                int removed = SceneAssetReferences.DeleteAssetFiles(UnusedAssets);
                UnusedAssets.Clear();
                TextureLibrary.Clear();
                SoftwareSceneRenderer.ClearTextureCache();
                _spaceWork?.AssetsWindow?.RefreshAssets();
                Status(Loc.F("Removed {0} unused assets.", removed));
                ImGui.CloseCurrentPopup();
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Cancel")))
            {
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }

        private static void Status(string message)
        {
            if (_spaceWork?.Editor != null)
            {
                _spaceWork.Editor.SetStatus(message);
            }

            Logger.Info(message);
        }

        private static void RequireSelection()
        {
            Status(Loc.T("Select an object first."));
        }

        private static void ShowWindow(EditorToolWindowId id)
        {
            _spaceWork?.ToolWindows?.ShowAndFocus(id);
        }

        private static void Save()
        {
            if (!OperatingSystem.IsBrowser() && ImGui.GetCurrentContext() != IntPtr.Zero)
            {
                string file = AppDomain.CurrentDomain.BaseDirectory + "settings.ini";
                if (File.Exists(file))
                {
                    File.Delete(file);
                }

                ImGui.SaveIniSettingsToDisk(file);
            }

            if (_spaceWork?.Editor != null)
            {
                _spaceWork.Editor.SaveScene(_spaceWork.Project.Path);
            }
            else
            {
                Status(Loc.T("Settings saved."));
            }
        }

        private static void AboutAlis()
        {
            _showAbout = true;
        }

        private static void Preferences()
        {
            if (_spaceWork != null && _spaceWork.IsHubMode)
            {
                _spaceWork.HubWindow.RequestPreferences();
                return;
            }

            ShowWindow(EditorToolWindowId.Settings);
            Status(Loc.T("Preferences opened in Settings."));
        }

        private static void OpenHub()
        {
            _spaceWork?.OpenHub();
        }

        private static void OpenEditor()
        {
            _spaceWork?.OpenEditor();
        }

        private static void OpenHubSection(int section)
        {
            if (_spaceWork == null)
            {
                return;
            }

            _spaceWork.OpenHub();
            _spaceWork.HubWindow.SelectSection(section);
        }

        private static void RefreshHub()
        {
            if (_spaceWork == null || !_spaceWork.IsHubMode)
            {
                return;
            }

            _spaceWork.HubWindow.RefreshActiveSection();
        }

        private static void QuitAlis()
        {
            if (_spaceWork != null)
            {
                _spaceWork.QuitRequested = true;
                _spaceWork.IsRunning = false;
            }
        }

        private static void NewScene()
        {
            if (_spaceWork?.Editor == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            _spaceWork.Editor.NewScene();
        }

        private static void LoadSampleScene()
        {
            if (!EngineBuildInfo.IsDebugBuild)
            {
                Status(Loc.T("Sample scenes are only available in Debug builds."));
                return;
            }

            if (_spaceWork?.Editor == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            _spaceWork.Editor.LoadSampleScene();
        }

        private static void OpenScene()
        {
            if (_spaceWork?.Editor == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            if (_spaceWork.Editor.LoadScene(_spaceWork.Project.Path))
            {
                Status(Loc.T("Scene loaded from the project."));
            }
            else
            {
                Status(Loc.T("No saved scene was found in the project."));
            }
        }

        private static void RevertScene()
        {
            if (_spaceWork?.Editor == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            if (_spaceWork.Editor.LoadScene(_spaceWork.Project.Path, _spaceWork.Editor.LastSavedSceneName))
            {
                Status(Loc.T("Scene reverted to the last saved version."));
            }
            else
            {
                Status(Loc.T("No saved scene was found in the project."));
            }
        }

        private static void NewProject()
        {
            if (_spaceWork == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            _spaceWork.Editor?.NewScene();
            string projectName = "New Project";
            string projectPath = OperatingSystem.IsBrowser()
                ? "/alis/Projects/NewProject"
                : Path.Combine(Path.GetTempPath(), "AlisProjects",
                    "Project-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            if (!OperatingSystem.IsBrowser())
            {
                try
                {
                    Directory.CreateDirectory(Path.Combine(projectPath, "Assets", "Scenes"));
                    ProjectExtensionStore.Save(projectPath, ProjectExtensionSettings.CreateDefault(), out _);
#if ALIS_EXTENSION_AI_AGENT
                    Alis.App.Engine.Agent.AgentProjectSettingsStore.Save(projectPath,
                        new Alis.Extension.Ai.Agent.AgentSettings(), out _);
#endif
                }
                catch
                {
                    // Project folder creation is best-effort; the project path still opens.
                }
            }

            _spaceWork.Project = new Alis.App.Engine.Entity.Project(projectName, projectPath, "Local",
                DateTime.Now.ToString("yyyy-MM-dd"), "0.8.6");
            _spaceWork.RefreshExtensionStates(true);
            ShowWindow(EditorToolWindowId.Project);
            Status(Loc.T("New project created."));
        }

        private static void OpenProject()
        {
            ShowWindow(EditorToolWindowId.Project);
            Status(Loc.T("Select a project scene in the Project window."));
        }

        private static void SaveProject()
        {
            Save();
        }

        private static void ShowExport()
        {
            ShowWindow(EditorToolWindowId.Export);
            Status(Loc.T("Export window opened."));
        }

        private static void BuildProfiles()
        {
            ShowExport();
        }

        private static void BuildAndRun()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            Save();
            editor.Play();
            ShowWindow(EditorToolWindowId.Game);
            Status(Loc.T("Saved and playing."));
        }

        private static void Close()
        {
            if (_spaceWork != null)
            {
                _spaceWork.IsRunning = true;
            }
        }

        private static void Undo()
        {
            _spaceWork?.Editor?.Undo();
        }

        private static void Redo()
        {
            _spaceWork?.Editor?.Redo();
        }

        private static void OpenUndoHistory()
        {
            _showUndoHistory = true;
        }

        private static void SelectAll()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                return;
            }

            int count = editor.SelectAllObjects();
            Status(Loc.F("Selected {0} objects.", count));
        }

        private static void DeselectAll()
        {
            _spaceWork?.Editor?.DeselectAll();
            if (_spaceWork?.Editor != null)
            {
                Status(Loc.T("Selection cleared."));
            }
        }

        private static void InvertSelection()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                return;
            }

            int count = editor.InvertSelection();
            Status(Loc.F("Selected {0} objects.", count));
        }

        private static void SelectSameLayer()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                return;
            }

            if (editor.GetSelectedObject() == null)
            {
                RequireSelection();
                return;
            }

            int count = editor.SelectSameLayer();
            Status(Loc.F("Selected {0} objects.", count));
        }

        private static void SelectSameTag()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                return;
            }

            if (editor.GetSelectedObject() == null)
            {
                RequireSelection();
                return;
            }

            int count = editor.SelectSameTag();
            Status(Loc.F("Selected {0} objects.", count));
        }

        private static void SelectAdjacent(int direction)
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                return;
            }

            SceneObject selected = editor.SelectAdjacent(direction);
            if (selected != null)
            {
                Status(Loc.F("Selected {0}.", selected.Name));
            }
        }

        private static void Cut()
        {
            if (_spaceWork?.Editor != null && _spaceWork.Editor.CutSelected())
            {
                Status(Loc.T("Cut selected object."));
            }
        }

        private static void Copy()
        {
            if (_spaceWork?.Editor != null && _spaceWork.Editor.CopySelected())
            {
                Status(Loc.T("Copied selected object."));
            }
        }

        private static void Paste()
        {
            if (_spaceWork?.Editor != null && _spaceWork.Editor.Paste() != null)
            {
                Status(Loc.T("Pasted object."));
            }
        }

        private static void PasteAtViewCenter()
        {
            if (_spaceWork?.Editor != null && _spaceWork.Editor.PasteAtViewCenter() != null)
            {
                Status(Loc.T("Pasted object at view center."));
            }
        }

        private static void DuplicateGameObject()
        {
            if (_spaceWork?.Editor != null && _spaceWork.Editor.DuplicateSelected() != null)
            {
                Status(Loc.T("Duplicated selected object."));
            }
        }

        private static void OpenRenameModal()
        {
            EditorState editor = _spaceWork?.Editor;
            SceneObject selected = editor?.GetSelectedObject();
            if (selected == null)
            {
                RequireSelection();
                return;
            }

            _renameTargetId = selected.Id;
            RenameBuffer.Write(selected.Name);
            _showRename = true;
        }

        private static void DeleteGameObject()
        {
            if (_spaceWork?.Editor != null && _spaceWork.Editor.DeleteSelected())
            {
                Status(Loc.T("Deleted selected object."));
            }
        }

        private static void FrameSelectedInScene()
        {
            if (_spaceWork?.Editor == null)
            {
                return;
            }

            _spaceWork.Editor.FrameSelectedRequested = _spaceWork.Editor.GetSelectedObject() != null;
            _spaceWork.Editor.FrameSceneRequested = _spaceWork.Editor.GetSelectedObject() == null;
            ShowWindow(EditorToolWindowId.Scene);
        }

        private static void FrameScene()
        {
            if (_spaceWork?.Editor == null)
            {
                return;
            }

            _spaceWork.Editor.FrameSceneRequested = true;
            ShowWindow(EditorToolWindowId.Scene);
        }

        private static void ResetView()
        {
            _spaceWork?.Editor?.ResetView();
        }

        private static void ToggleViewLock()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                return;
            }

            editor.ViewLockedToSelected = !editor.ViewLockedToSelected;
            if (editor.ViewLockedToSelected && editor.GetSelectedObject() == null)
            {
                editor.ViewLockedToSelected = false;
                RequireSelection();
                return;
            }

            Status(Loc.T(editor.ViewLockedToSelected ? "View lock enabled." : "View lock disabled."));
        }

        private static void OpenSearchModal()
        {
            SearchQueryBuffer.Write(string.Empty);
            _showSearch = true;
        }

        private static void ToggleGrid()
        {
            if (_spaceWork?.Editor != null)
            {
                _spaceWork.Editor.ShowGrid = !_spaceWork.Editor.ShowGrid;
                Status(Loc.T(_spaceWork.Editor.ShowGrid ? "Grid shown." : "Grid hidden."));
            }
        }

        private static void ToggleSnap()
        {
            if (_spaceWork?.Editor != null)
            {
                _spaceWork.Editor.SnapEnabled = !_spaceWork.Editor.SnapEnabled;
                Status(Loc.T(_spaceWork.Editor.SnapEnabled ? "Snap enabled." : "Snap disabled."));
            }
        }

        private static void ZoomIn()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor != null)
            {
                editor.ViewZoom = Math.Min(8f, editor.ViewZoom * 1.2f);
                Status(Loc.F("Zoom {0}%", (int) Math.Round(editor.ViewZoom * 100f)));
            }
        }

        private static void ZoomOut()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor != null)
            {
                editor.ViewZoom = Math.Max(0.1f, editor.ViewZoom / 1.2f);
                Status(Loc.F("Zoom {0}%", (int) Math.Round(editor.ViewZoom * 100f)));
            }
        }

        private static void ResetZoom()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor != null)
            {
                editor.ViewZoom = 1f;
                Status(Loc.F("Zoom {0}%", 100));
            }
        }

        private static void ToggleFullscreen()
        {
            GraphicsRenderOptions options = EngineRuntimeSettings.Graphics;
            bool enable = !options.Fullscreen;
            options.WindowMode = enable ? GraphicsWindowMode.BorderlessFullscreen : GraphicsWindowMode.Windowed;
            ApplyAndPersistGraphics(options, true);
        }

        private static void ToggleVSync()
        {
            GraphicsRenderOptions options = EngineRuntimeSettings.Graphics;
            options.VSync = !options.VSync;
            ApplyAndPersistGraphics(options, true);
        }

        private static void CycleGraphicsTier()
        {
            GraphicsRenderOptions options = EngineRuntimeSettings.Graphics;
            GraphicsQualityPreset next;
            switch (options.Quality)
            {
                case GraphicsQualityPreset.Low:
                    next = GraphicsQualityPreset.Medium;
                    break;
                case GraphicsQualityPreset.Medium:
                    next = GraphicsQualityPreset.High;
                    break;
                case GraphicsQualityPreset.High:
                    next = GraphicsQualityPreset.Ultra;
                    break;
                default:
                    next = GraphicsQualityPreset.Low;
                    break;
            }

            options.ApplyPreset(next);
            ApplyAndPersistGraphics(options, false);
        }

        private static void ToggleColorGrading()
        {
            GraphicsRenderOptions options = EngineRuntimeSettings.Graphics;
            if (options.HasPostProcessing)
            {
                options.ResetColorGrading();
            }
            else
            {
                options.Contrast = 1.08f;
                options.Saturation = 1.1f;
                options.Vignette = 0.15f;
            }

            if (options.Quality != GraphicsQualityPreset.Custom)
            {
                options.Quality = GraphicsQualityPreset.Custom;
            }

            ApplyAndPersistGraphics(options, false);
        }

        private static void ApplyAndPersistGraphics(GraphicsRenderOptions options, bool applyDisplay)
        {
            if (_spaceWork == null)
            {
                return;
            }

            options.Normalize();
            GraphicsRenderConfiguration.Apply(options);
            if (applyDisplay && GraphicsRuntime.Platform != null &&
                !EngineRuntimeSettings.ApplyDisplay(out string displayMessage))
            {
                Logger.Warning(displayMessage);
            }

            try
            {
                ScenePreferencesStore store = new ScenePreferencesStore();
                ScenePreferences preferences = store.LoadOrDefault(out _);
                EngineRuntimeSettings.CopyGraphicsOptions(options, preferences);
                if (!store.Save(preferences, out string error))
                {
                    Logger.Warning(error);
                }
            }
            catch (Exception exception)
            {
                Logger.Warning(exception.Message);
            }

            Status(Loc.F("Graphics: {0}", options.Describe()));
        }

        private static void ClearAllPlayerPrefs()
        {
            if (_spaceWork == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            try
            {
                ScenePreferencesStore store = new ScenePreferencesStore();
                if (store.Reset(out string error))
                {
                    EngineRuntimeSettings.Apply(new ScenePreferences());
                    Status(Loc.T("Player preferences cleared."));
                }
                else
                {
                    Status(Loc.F("Preferences reset failed: {0}", error));
                }
            }
            catch (Exception exception)
            {
                Status(Loc.F("Preferences reset failed: {0}", exception.Message));
            }
        }

        private static void OpenGraphicsSettings()
        {
            ShowWindow(EditorToolWindowId.Settings);
            Status(Loc.T("Graphics settings opened in Settings."));
        }

        private static void ShowAllToolWindows()
        {
            _spaceWork?.ToolWindows?.ShowAll();
            Status(Loc.T("All tool windows shown."));
        }

        private static void ResetLayout()
        {
            _spaceWork?.ToolWindows?.RequestResetLayout();
            Status(Loc.T("Layout reset requested."));
        }

        private static void ShowAssets()
        {
            ShowWindow(EditorToolWindowId.Assets);
            Status(Loc.T("Assets window opened."));
        }

        private static void RefreshAssets()
        {
            _spaceWork?.AssetsWindow?.RefreshAssets(false);
            TextureLibrary.Clear();
            SoftwareSceneRenderer.ClearTextureCache();
            Status(Loc.T("Assets refreshed"));
        }

        private static void ReimportAssets()
        {
            TextureLibrary.Clear();
            SoftwareSceneRenderer.ClearTextureCache();
            _spaceWork?.AssetsWindow?.RefreshAssets();
            Status(Loc.T("Reimported assets."));
        }

        private static void FindReferencesInScene()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            string asset = _spaceWork.AssetsWindow?.SelectedAssetRelativePath;
            if (string.IsNullOrWhiteSpace(asset))
            {
                ShowWindow(EditorToolWindowId.Assets);
                Status(Loc.T("Select an asset in the Assets window first."));
                return;
            }

            int count = SceneAssetReferences.FindObjectsUsingAsset(editor.Scene, asset, SearchScratch);
            if (count == 0)
            {
                Status(Loc.T("No references found in the scene."));
                return;
            }

            editor.SelectObject(SearchScratch[0].Id);
            ShowWindow(EditorToolWindowId.Hierarchy);
            Status(Loc.F("Found {0} references in the scene.", count));
        }

        private static void OpenRemoveUnusedModal()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            if (string.IsNullOrWhiteSpace(_spaceWork.Project.Path) || OperatingSystem.IsBrowser())
            {
                Status(Loc.T("No project assets folder was found."));
                return;
            }

            UnusedAssets.Clear();
            int count = SceneAssetReferences.FindUnusedAssets(editor.Scene, _spaceWork.Project.Path, UnusedAssets);
            if (count == 0)
            {
                Status(Loc.T("No unused assets were found."));
                return;
            }

            _showRemoveUnused = true;
        }

        private static void Play()
        {
            _spaceWork?.Editor?.Play();
        }

        private static void Pause()
        {
            _spaceWork?.Editor?.TogglePause();
        }

        private static void Step()
        {
            _spaceWork?.Editor?.Step();
        }

        private static void Stop()
        {
            _spaceWork?.Editor?.Stop();
        }

        private static void ResetPlay()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            editor.Stop();
            editor.Play();
            Status(Loc.T("Play mode reset."));
        }

        private static void CreateShape(SceneShapeKind shape)
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            editor.CreateObject(shape);
        }

        private static void CreateEmpty()
        {
            CreateShape(SceneShapeKind.Empty);
        }

        private static void CreateEmptyChild()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            SceneObject parent = editor.GetSelectedObject();
            Vector2F spawn = parent != null
                ? new Vector2F(parent.Position.X + 32f, parent.Position.Y + 32f)
                : new Vector2F(editor.ViewCenter.X, editor.ViewCenter.Y);
            editor.CreateObjectNamed(SceneShapeKind.Empty, "Child", spawn);
        }

        private static void Create2DObject()
        {
            CreateShape(SceneShapeKind.Rectangle);
        }

        private static void CreateUiText()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            editor.CreateObjectNamed(SceneShapeKind.Text, "UI Text");
        }

        private static void CreateAudioSource()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            SceneObject source = editor.CreateObjectNamed(SceneShapeKind.Empty, "Audio Source");
            if (source != null)
            {
                source.AudioPlayOnStart = false;
                editor.AddAudioClip(source);
            }
        }

        private static void MoveOrder(int delta)
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                return;
            }

            if (editor.SelectedCount == 0)
            {
                RequireSelection();
                return;
            }

            editor.MoveSelectedOrder(delta);
        }

        private static void AlignWithView()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                return;
            }

            if (!editor.AlignSelectedToView())
            {
                RequireSelection();
            }
        }

        private static void MoveToView()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                return;
            }

            if (!editor.MoveSelectedToView())
            {
                RequireSelection();
            }
        }

        private static void TogglePhysicsOnSelection()
        {
            EditorState editor = _spaceWork?.Editor;
            SceneObject selected = editor?.GetSelectedObject();
            if (editor == null || selected == null)
            {
                RequireSelection();
                return;
            }

            editor.BeforeChange();
            selected.PhysicsEnabled = !selected.PhysicsEnabled;
            Status(Loc.T(selected.PhysicsEnabled ? "Physics 2D enabled." : "Physics 2D disabled."));
        }

        private static void AddAudioClipToSelection()
        {
            EditorState editor = _spaceWork?.Editor;
            SceneObject selected = editor?.GetSelectedObject();
            if (editor == null || selected == null)
            {
                RequireSelection();
                return;
            }

            editor.AddAudioClip(selected);
            ShowWindow(EditorToolWindowId.Inspector);
        }

        private static void AddAnimationClipToSelection()
        {
            EditorState editor = _spaceWork?.Editor;
            SceneObject selected = editor?.GetSelectedObject();
            if (editor == null || selected == null)
            {
                RequireSelection();
                return;
            }

            editor.AddAnimationClip(selected);
            ShowWindow(EditorToolWindowId.Inspector);
        }

        private static void EnsureNodeGraphOnSelection()
        {
            EditorState editor = _spaceWork?.Editor;
            SceneObject selected = editor?.GetSelectedObject();
            if (editor == null || selected == null)
            {
                RequireSelection();
                return;
            }

            editor.EnsureNodeGraph(selected);
            ShowWindow(EditorToolWindowId.NodeGraph);
        }

        private static void AddBehaviorToSelection(SceneBehaviorKind kind)
        {
            EditorState editor = _spaceWork?.Editor;
            SceneObject selected = editor?.GetSelectedObject();
            if (editor == null || selected == null)
            {
                RequireSelection();
                return;
            }

            editor.AddBehavior(selected, kind);
            ShowWindow(EditorToolWindowId.Inspector);
        }

        private static void ShowSceneSummary()
        {
            EditorState editor = _spaceWork?.Editor;
            if (editor == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            string summary = Loc.F("Scene '{0}': {1} objects, {2} joints, {3} animation clips, {4} audio clips, {5} selected.",
                editor.Scene.Name, editor.Scene.Objects.Count, editor.Scene.Joints.Count,
                editor.Scene.AnimationClips.Count, editor.Scene.AudioClips.Count, editor.SelectedCount);
            _spaceWork.ConsoleWindow?.WriteLine(summary);
            Status(summary);
            ShowWindow(EditorToolWindowId.Console);
        }

        private static void ConsoleCommandHelp()
        {
            _spaceWork?.ConsoleWindow?.ExecuteCommand("help");
            ShowWindow(EditorToolWindowId.Console);
        }

        private static void ShowInspector() => ShowWindow(EditorToolWindowId.Inspector);
        private static void ShowNodeGraph() => ShowWindow(EditorToolWindowId.NodeGraph);

        private static void ShowScriptEditor()
        {
            ShowWindow(EditorToolWindowId.ScriptEditor);
            Status("Script editor opened.");
        }

        private static void ShowExtensions()
        {
            ShowWindow(EditorToolWindowId.Extensions);
            Status(Loc.T("Extensions opened."));
        }

        private static void ShowAgents()
        {
            if (_spaceWork == null)
            {
                return;
            }

            if (!AiAgentExtension.IsCompiled)
            {
                Status(Loc.T("AI Agents & MCP extension is not compiled into this engine build."));
                return;
            }

            if (!_spaceWork.IsAiAgentExtensionEnabled)
            {
                ShowWindow(EditorToolWindowId.Extensions);
                Status(Loc.T("AI Agents & MCP extension is disabled for this project. Enable it in Extensions."));
                return;
            }

            ShowWindow(EditorToolWindowId.Agents);
            Status(Loc.T("Agents opened."));
        }

        private static void NewScript()
        {
            ShowWindow(EditorToolWindowId.ScriptEditor);
            _spaceWork?.ScriptEditorWindow?.RequestNewScript();
        }

        private static void SaveScript()
        {
            if (_spaceWork?.ScriptEditorWindow?.SaveCurrent() == true)
            {
                Status("Script saved.");
            }
        }

        private static void SaveAllScripts()
        {
            int saved = _spaceWork?.ScriptEditorWindow?.SaveAll() ?? 0;
            Status("Saved " + saved + " script(s).");
        }

        private static void ShowConsole() => ShowWindow(EditorToolWindowId.Console);
        private static void ShowSettings() => ShowWindow(EditorToolWindowId.Settings);
        private static void ShowScene() => ShowWindow(EditorToolWindowId.Scene);
        private static void ShowGame() => ShowWindow(EditorToolWindowId.Game);
        private static void ShowHierarchy() => ShowWindow(EditorToolWindowId.Hierarchy);
        private static void ShowProject() => ShowWindow(EditorToolWindowId.Project);
        private static void ShowAudioPlayer() => ShowWindow(EditorToolWindowId.AudioPlayer);
        private static void ShowPreview() => ShowWindow(EditorToolWindowId.Preview);
        private static void ShowVideoPlayer() => ShowWindow(EditorToolWindowId.VideoPlayer);
        private static void ShowMetrics() => ShowWindow(EditorToolWindowId.Metrics);

        private static void ShowChanges()
        {
            ShowWindow(EditorToolWindowId.Changes);
        }

        private static void ShowHistory()
        {
            ShowWindow(EditorToolWindowId.History);
        }

        private static bool TryGetGitRoot(out string root)
        {
            root = string.Empty;
            if (_spaceWork == null)
            {
                Status(Loc.T("No editor is available."));
                return false;
            }

            GitStatusResult status = GitService.GetStatus(_spaceWork.Project.Path);
            if (!status.IsRepository)
            {
                string message = GitUi.DescribeUnavailable(status);
                Status(message);
                _spaceWork.ConsoleWindow?.WriteLine(message, true);
                return false;
            }

            root = status.RepositoryRoot;
            return true;
        }

        private static void ReportGitResult(string label, GitCommandResult result)
        {
            string message = GitUi.DescribeResult(result);
            string text = result.Success ? label + ": " + message : label + " failed: " + message;
            Status(text);
            _spaceWork?.ConsoleWindow?.WriteLine(text, !result.Success);
        }

        private static void RunGitRootAction(string label, Func<string, GitCommandResult> action)
        {
            if (!TryGetGitRoot(out string root))
            {
                return;
            }

            GitCommandResult result;
            try
            {
                result = action(root);
            }
            catch (Exception exception)
            {
                result = GitCommandResult.Fail(exception.Message);
            }

            ReportGitResult(label, result);
        }

        private static void GitInit()
        {
            if (_spaceWork == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            GitCommandResult result = GitService.Init(_spaceWork.Project.Path);
            ReportGitResult(Loc.T("Initialize Repository"), result);
        }

        private static void GitRefresh()
        {
            if (_spaceWork == null)
            {
                Status(Loc.T("No editor is available."));
                return;
            }

            GitStatusResult status = GitService.GetStatus(_spaceWork.Project.Path);
            if (!status.IsRepository)
            {
                string message = GitUi.DescribeUnavailable(status);
                Status(message);
                _spaceWork.ConsoleWindow?.WriteLine(message, true);
                return;
            }

            string branch = status.IsDetached
                ? Loc.T("Detached HEAD")
                : string.IsNullOrEmpty(status.Branch) ? Loc.T("No branch") : status.Branch;
            string summary = branch + " · " + Loc.F("{0} staged, {1} unstaged", status.StagedCount, status.UnstagedCount);
            Status(summary);
            _spaceWork.ConsoleWindow?.WriteLine(summary);
        }

        private static void GitStageAll() =>
            RunGitRootAction(Loc.T("Stage All Changes"), root => GitService.StageAll(root));

        private static void GitUnstageAll() =>
            RunGitRootAction(Loc.T("Unstage All Changes"), root => GitService.UnstageAll(root));

        private static void GitFetch() => RunGitRootAction(Loc.T("Fetch"), root => GitService.Fetch(root));
        private static void GitPull() => RunGitRootAction(Loc.T("Pull"), root => GitService.Pull(root));
        private static void GitPush() => RunGitRootAction(Loc.T("Push"), root => GitService.Push(root));
        private static void GitSync() => RunGitRootAction(Loc.T("Sync"), root => GitService.Sync(root));

        private static void OpenOnGitHub()
        {
            if (!TryGetGitRoot(out string root))
            {
                return;
            }

            if (!GitService.TryGetGitHubWebUrl(root, out string url, out string error))
            {
                string message = Loc.F("GitHub URL unavailable: {0}", error);
                Status(message);
                _spaceWork?.ConsoleWindow?.WriteLine(message, true);
                return;
            }

            OpenUrl(url);
            Status(Loc.F("Opened {0}", url));
        }

        private static void CreatePullRequest()
        {
            if (!TryGetGitRoot(out string root))
            {
                return;
            }

            GitStatusResult status = GitService.GetStatus(root);
            if (!status.IsRepository)
            {
                string message = GitUi.DescribeUnavailable(status);
                Status(message);
                _spaceWork?.ConsoleWindow?.WriteLine(message, true);
                return;
            }

            if (!GitService.TryGetGitHubWebUrl(root, out string url, out string error))
            {
                string message = Loc.F("GitHub URL unavailable: {0}", error);
                Status(message);
                _spaceWork?.ConsoleWindow?.WriteLine(message, true);
                return;
            }

            if (status.IsDetached || string.IsNullOrEmpty(status.Branch))
            {
                Status(Loc.T("Detached HEAD cannot create a pull request."));
                return;
            }

            string baseBranch = GitService.ResolveDefaultBaseBranch(root);
            if (string.Equals(baseBranch, status.Branch, StringComparison.OrdinalIgnoreCase))
            {
                Status(Loc.T("Current branch is already the base branch."));
                return;
            }

            string pullUrl = GitService.BuildPullRequestUrl(url, status.Branch, baseBranch);
            OpenUrl(pullUrl);
            Status(Loc.F("Opened pull request page for {0}.", status.Branch));
        }

        private static void AlisManual()
        {
            OpenUrl(Urls.AlisEngine);
        }

        private static void ApiReference()
        {
            OpenUrl(Urls.AlisApiReference);
        }

        private static void ReportBug()
        {
            OpenUrl(Urls.AlisBugReport);
        }

        private static void AlisWebsite()
        {
            OpenUrl(Urls.AlisEngine);
        }

        internal static void OpenUrl(string url)
        {
            if (OperatingSystem.IsBrowser())
            {
                Alis.Core.Graphic.Platforms.Web.EmscriptenWeb.OpenUrl(url);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(url) {UseShellExecute = true});
            }
            catch
            {
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    url = url.Replace("&", "^&");
                    Process.Start(new ProcessStartInfo(url) {UseShellExecute = true});
                }
                else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                {
                    ValidateUrlScheme(url);
                    Process.Start("/usr/bin/xdg-open", url);
                }
                else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                {
                    ValidateUrlScheme(url);
                    Process.Start("/usr/bin/open", url);
                }
                else
                {
                    throw;
                }
            }
        }

        private static void ValidateUrlScheme(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("URL cannot be null or empty.", nameof(url));
            }

            if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                throw new SecurityException($"Only http and https schemes are allowed. Got: {url}");
            }
        }
    }
}
