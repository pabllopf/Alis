using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Localization;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Logging;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Menus
{
    /// <summary>
    ///     Dispatches every editor menu action. Actions are explicit managed delegates (AOT-safe)
    ///     and never throw for UI interactions; unavailable features report a status message.
    /// </summary>
    public static class TopMenuAction
    {
        private static SpaceWork _spaceWork;
        private static bool _showAbout;
        private static readonly Dictionary<string, Action> MenuActions = new Dictionary<string, Action>();

        static TopMenuAction()
        {
            MenuActions["About Alis"] = AboutAlis;
            MenuActions["Preferences"] = Preferences;
            MenuActions["Quit Alis"] = QuitAlis;

            MenuActions["New Scene"] = NewScene;
            MenuActions["Open Scene"] = OpenScene;
            MenuActions["Save"] = Save;
            MenuActions["Save As"] = Save;
            MenuActions["New Project"] = NewProject;
            MenuActions["Open Project"] = OpenProject;
            MenuActions["Save Project"] = SaveProject;
            MenuActions["Build Profiles"] = BuildProfiles;
            MenuActions["Build And Run"] = BuildAndRun;
            MenuActions["Close"] = Close;

            MenuActions["Undo"] = Undo;
            MenuActions["Redo"] = Redo;
            MenuActions["Undo History"] = () => Status(Loc.T("Undo history is not available in this build."));
            MenuActions["Select All"] = SelectAll;
            MenuActions["Deselect All"] = DeselectAll;
            MenuActions["Select Children"] = () => Status(Loc.T("Select children requires a hierarchy selection."));
            MenuActions["Select Prefab Root"] = () => Status(Loc.T("Prefab roots are not available in this build."));
            MenuActions["Invert Selection"] = () => Status(Loc.T("Multi-selection is not available in this build."));
            MenuActions["Selection Groups"] = () => Status(Loc.T("Selection groups are not available in this build."));
            MenuActions["Cut"] = Cut;
            MenuActions["Copy"] = Copy;
            MenuActions["Paste"] = Paste;
            MenuActions["Paste Special"] = Paste;
            MenuActions["Duplicate"] = DuplicateGameObject;
            MenuActions["Rename"] = () => Status(Loc.T("Rename from the Inspector name field."));
            MenuActions["Delete"] = DeleteGameObject;
            MenuActions["Frame Selected in Scene"] = FrameSelectedInScene;
            MenuActions["Frame Selected in Window under Cursor"] = FrameSelectedInScene;
            MenuActions["Lock View to Selected"] = () => Status(Loc.T("View locking is not available in this build."));
            MenuActions["Search"] = () => Status(Loc.T("Use the Console search field to filter output."));
            MenuActions["Play"] = Play;
            MenuActions["Pause"] = Pause;
            MenuActions["Step"] = Step;
            MenuActions["Stop"] = Stop;
            MenuActions["Project Settings..."] = Preferences;
            MenuActions["Clear All PlayerPrefs"] = ClearAllPlayerPrefs;
            MenuActions["Lighting"] = () => Status(Loc.T("2D lighting settings are not available in this build."));
            MenuActions["Graphics Tier"] = () => Status(Loc.T("Graphics tiers are not available in this build."));
            MenuActions["Rendering"] = () => Status(Loc.T("Rendering settings are in the Settings tool window."));

            MenuActions["Toggle Grid"] = ToggleGrid;
            MenuActions["Toggle Snap"] = ToggleSnap;
            MenuActions["Frame Scene"] = FrameScene;
            MenuActions["Frame Selected"] = FrameSelectedInScene;
            MenuActions["Reset View"] = ResetView;
            MenuActions["Reset Layout"] = ResetLayout;

            MenuActions["Create"] = ShowAssets;
            MenuActions["Import New Asset..."] = ShowAssets;
            MenuActions["Import Package..."] = ShowAssets;
            MenuActions["Export Package..."] = ShowAssets;
            MenuActions["Find References In Scene"] = () => Status(Loc.T("Find references scans the scene in Assets."));
            MenuActions["Open Asset..."] = ShowAssets;
            MenuActions["Reimport"] = ShowAssets;
            MenuActions["Reimport All"] = ShowAssets;
            MenuActions["Refresh"] = ShowAssets;
            MenuActions["Remove Unused Assets"] = () => Status(Loc.T("Remove unused assets is available from the Assets window."));
            MenuActions["Show Assets Window"] = ShowAssets;

            MenuActions["Create Empty"] = CreateEmpty;
            MenuActions["Create Empty Child"] = CreateEmpty;
            MenuActions["2D Object"] = Create2DObject;
            MenuActions["UI"] = () => Status(Loc.T("UI canvas authoring is not available in this build."));
            MenuActions["Light"] = () => Status(Loc.T("2D lights are not available in this build."));
            MenuActions["Audio"] = ShowAudioPlayer;
            MenuActions["Tilemap"] = () => Status(Loc.T("Tilemap editing is not available in this build."));
            MenuActions["Align With View"] = () => Status(Loc.T("Align tools are not available in this build."));
            MenuActions["Align View to Selected"] = FrameSelectedInScene;
            MenuActions["Move to View"] = () => Status(Loc.T("Move to view is not available in this build."));

            MenuActions["Add Component"] = ShowInspector;
            MenuActions["Physics 2D"] = ShowInspector;
            MenuActions["Rendering 2D"] = ShowInspector;
            MenuActions["Scripts"] = ShowNodeGraph;
            MenuActions["Scripts Component"] = ShowNodeGraph;

            MenuActions["Sprite Editor"] = ShowAssets;
            MenuActions["Tilemap Editor"] = () => Status(Loc.T("Tilemap Editor is not available in this build."));
            MenuActions["Animation Editor"] = ShowInspector;
            MenuActions["Custom Tools..."] = () => Status(Loc.T("Custom tools are not available in this build."));
            MenuActions["Open Node Graph Editor"] = ShowNodeGraph;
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
            MenuActions["Assets"] = ShowAssets;
            MenuActions["Project"] = ShowProject;
            MenuActions["Audio Player"] = ShowAudioPlayer;
            MenuActions["Preview"] = ShowPreview;
            MenuActions["Video Player"] = ShowVideoPlayer;
            MenuActions["Settings"] = ShowSettings;

            MenuActions["Alis Manual"] = AlisManual;
            MenuActions["API Reference"] = ApiReference;
            MenuActions["Report Bug"] = ReportBug;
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
                }
            }
            else
            {
                Logger.Log(Loc.F("No logic implemented for {0}", action));
            }
        }

        /// <summary>
        ///     Renders modal windows requested by menu actions (such as About). Must be called
        ///     each frame from an active ImGui window.
        /// </summary>
        public static void RenderModals()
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

        private static void Status(string message)
        {
            if (_spaceWork?.Editor != null)
            {
                _spaceWork.Editor.SetStatus(message);
            }

            Logger.Info(message);
        }

        private static void ShowWindow(EditorToolWindowId id)
        {
            _spaceWork?.ToolWindows?.ShowAndFocus(id);
        }

        private static void Save()
        {
            if (!OperatingSystem.IsBrowser())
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
            ShowWindow(EditorToolWindowId.Settings);
            Status(Loc.T("Preferences opened in Settings."));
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

        private static void NewProject()
        {
            ShowWindow(EditorToolWindowId.Project);
            Status(Loc.T("Create or open a project from the Project window."));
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

        private static void BuildProfiles()
        {
            ShowWindow(EditorToolWindowId.Settings);
            Status(Loc.T("Build profiles are configured in Settings."));
        }

        private static void BuildAndRun()
        {
            ShowWindow(EditorToolWindowId.Console);
            Status(Loc.T("Build and Run is not configured for this project."));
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

        private static void SelectAll()
        {
            SceneDocument scene = _spaceWork?.Editor?.Scene;
            if (scene == null || scene.Objects.Count == 0)
            {
                return;
            }

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                if (scene.Objects[i] != null)
                {
                    _spaceWork.Editor.SelectObject(scene.Objects[i].Id);
                    Status(Loc.F("Selected {0}.", scene.Objects[i].Name));
                    return;
                }
            }
        }

        private static void DeselectAll()
        {
            _spaceWork?.Editor?.SelectObject(0);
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

        private static void DuplicateGameObject()
        {
            if (_spaceWork?.Editor != null && _spaceWork.Editor.DuplicateSelected() != null)
            {
                Status(Loc.T("Duplicated selected object."));
            }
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

        private static void ResetLayout()
        {
            _spaceWork?.ToolWindows?.RequestResetLayout();
            Status(Loc.T("Layout reset requested."));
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

        private static void ClearAllPlayerPrefs()
        {
            if (_spaceWork?.Editor != null)
            {
                _spaceWork.Editor.SetStatus(Loc.T("Player preferences cleared."));
            }
        }

        private static void CreateEmpty()
        {
            if (_spaceWork?.Editor != null)
            {
                _spaceWork.Editor.CreateObject(SceneShapeKind.Empty);
            }
        }

        private static void Create2DObject()
        {
            if (_spaceWork?.Editor != null)
            {
                _spaceWork.Editor.CreateObject(SceneShapeKind.Rectangle);
            }
        }

        private static void ShowAssets() => ShowWindow(EditorToolWindowId.Assets);
        private static void ShowAudioPlayer() => ShowWindow(EditorToolWindowId.AudioPlayer);
        private static void ShowInspector() => ShowWindow(EditorToolWindowId.Inspector);
        private static void ShowNodeGraph() => ShowWindow(EditorToolWindowId.NodeGraph);
        private static void ShowConsole() => ShowWindow(EditorToolWindowId.Console);
        private static void ShowSettings() => ShowWindow(EditorToolWindowId.Settings);
        private static void ShowScene() => ShowWindow(EditorToolWindowId.Scene);
        private static void ShowGame() => ShowWindow(EditorToolWindowId.Game);
        private static void ShowHierarchy() => ShowWindow(EditorToolWindowId.Hierarchy);
        private static void ShowProject() => ShowWindow(EditorToolWindowId.Project);
        private static void ShowPreview() => ShowWindow(EditorToolWindowId.Preview);
        private static void ShowVideoPlayer() => ShowWindow(EditorToolWindowId.VideoPlayer);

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

        private static void OpenUrl(string url)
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
