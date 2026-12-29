using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Browser;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     The project and scene management window.
    /// </summary>
    public class ProjectWindow : IWindow
    {
        /// <summary>
        ///     The window name.
        /// </summary>
        public static string NameWindow => $"{FontAwesome5.Stream} {Loc.T("Project")}###ProjectWindow";

        /// <summary>
        /// The empty
        /// </summary>
        private string _selectedSceneName = string.Empty;
        /// <summary>Cached project root for the saved-scene and script lists.</summary>
        private string _cacheRoot = "\0";
        /// <summary>Frames elapsed since the last filesystem list scan.</summary>
        private int _cacheAge;
        /// <summary>Cached saved scene names for the current project root.</summary>
        private List<string> _savedScenes = new List<string>();
        /// <summary>Cached script paths for the current project root.</summary>
        private List<string> _scripts = new List<string>();

        /// <summary>
        ///     Initializes a new instance of the <see cref="ProjectWindow" /> class.
        /// </summary>
        public ProjectWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>
        ///     Gets the space work.
        /// </summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>
        ///     Initializes this instance.
        /// </summary>
        public void Initialize()
        {
        }

        /// <summary>
        ///     Starts this instance.
        /// </summary>
        public void Start()
        {
        }

        /// <summary>
        ///     Renders the project window.
        /// </summary>
        public void Render()
        {
            ImGui.Begin(NameWindow, ImGuiWindowFlags.MenuBar | ImGuiWindowFlags.NoCollapse);
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.Project);
            EditorState editor = SpaceWork?.Editor;
            if (editor == null)
            {
                ImGui.End();
                return;
            }

            Project project = SpaceWork.Project;
            ImGui.TextDisabled(Loc.T("Project"));
            ImGui.Text(Loc.F("Name: {0}", project.Name));
            ImGui.Text(Loc.F("Path: {0}", project.Path));
            ImGui.Text(Loc.F("Version: {0}", project.EditorVersion));
            ImGui.Text(Loc.F("Cloud: {0}", project.CloudStatus));

            EditorUi.Section(Loc.T("Scene"));
            ImGui.Text(Loc.F("Current: {0}", editor.Scene.Name));
            ImGui.Text(Loc.F("Objects: {0}", editor.Scene.Objects.Count));
            ImGui.Text(Loc.F("Joints: {0}", editor.Scene.Joints.Count));
            ImGui.Text(Loc.F("Animation Clips: {0}", editor.Scene.AnimationClips.Count));
            ImGui.Text(Loc.F("Audio Clips: {0}", editor.Scene.AudioClips.Count));
            ImGui.Text(Loc.F("World: {0:0} x {1:0}", editor.Scene.WorldSize.X, editor.Scene.WorldSize.Y));
            if (OperatingSystem.IsBrowser())
            {
                BrowserLocalFileSystemStatus localStatus = BrowserLocalFileSystem.RefreshStatus();
                if (localStatus.HasProject)
                {
                    ImGui.TextDisabled(localStatus.CanUseFiles
                        ? "Storage: local folder '" + localStatus.Name + "' (read/write)"
                        : "Storage: local folder '" + localStatus.Name + "' (permission: " + localStatus.Permission + ")");
                }
                else
                {
                    ImGui.TextDisabled(Loc.T("Storage: browser localStorage"));
                }
            }
            else
            {
                string directory = string.IsNullOrWhiteSpace(project.Path)
                    ? Path.Combine(Path.GetTempPath(), "AlisEngine", "Scenes")
                    : Path.Combine(project.Path, "Assets", "Scenes");
                ImGui.TextDisabled(Loc.F("Folder: {0}", directory));
            }

            EditorUi.Section(Loc.T("Saved scenes"));
            RefreshCachedLists(project.Path);
            List<string> savedScenes = _savedScenes;
            if (string.IsNullOrEmpty(_selectedSceneName) || !savedScenes.Contains(_selectedSceneName))
            {
                _selectedSceneName = savedScenes.Count > 0 ? savedScenes[0] : string.Empty;
            }

            ImGui.SetNextItemWidth(-1f);
            string preview = string.IsNullOrEmpty(_selectedSceneName) ? Loc.T("No saved scenes") : _selectedSceneName;
            if (ImGui.BeginCombo("##SavedScenes", preview))
            {
                for (int i = 0; i < savedScenes.Count; i++)
                {
                    string sceneName = savedScenes[i];
                    if (ImGui.Selectable(sceneName, string.Equals(sceneName, _selectedSceneName, StringComparison.Ordinal)))
                    {
                        _selectedSceneName = sceneName;
                    }
                }

                ImGui.EndCombo();
            }

            ImGui.BeginDisabled(editor.IsPlaying);
            if (ImGui.Button(Loc.T("New Scene")))
            {
                editor.NewScene();
            }

            if (EngineBuildInfo.IsDebugBuild)
            {
                ImGui.SameLine();
                if (ImGui.Button(Loc.T("Sample Scene")))
                {
                    editor.LoadSampleScene();
                }
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Save")))
            {
                if (editor.SaveScene(project.Path))
                {
                    _selectedSceneName = editor.Scene.Name;
                    InvalidateProjectLists();
                }
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Load")))
            {
                string targetName = string.IsNullOrEmpty(_selectedSceneName) ? editor.Scene.Name : _selectedSceneName;
                editor.LoadScene(project.Path, targetName);
            }

            ImGui.SameLine();
            ImGui.BeginDisabled(string.IsNullOrEmpty(_selectedSceneName));
            if (ImGui.Button(Loc.T("Delete Saved")))
            {
                if (SceneStorage.Delete(project.Path, _selectedSceneName))
                {
                    editor.SetStatus(Loc.F("Deleted saved scene: {0}", _selectedSceneName));
                    _selectedSceneName = string.Empty;
                    InvalidateProjectLists();
                }
                else
                {
                    editor.SetStatus(Loc.F("Delete failed: {0}", _selectedSceneName));
                }
            }

            ImGui.EndDisabled();

            ImGui.EndDisabled();

            EditorUi.Section("Scripts");
            List<string> scripts = _scripts;
            if (scripts.Count == 0)
            {
                ImGui.TextDisabled("No C# scripts found in this project.");
            }
            else
            {
                for (int i = 0; i < scripts.Count; i++)
                {
                    if (ImGui.Selectable(scripts[i]))
                    {
                        SpaceWork.ScriptEditorWindow?.OpenScript(scripts[i]);
                    }
                }
            }

            if (ImGui.Button("New Script"))
            {
                SpaceWork.ScriptEditorWindow?.RequestNewScript();
                InvalidateProjectLists();
            }

            EditorUi.Section(Loc.T("Status"));
            ImGui.TextWrapped(editor.StatusMessage ?? string.Empty);
            ImGui.End();
        }

        /// <summary>Refreshes cached scene/script lists when the root changes or every 120 frames.</summary>
        private void RefreshCachedLists(string projectRoot)
        {
            string root = projectRoot ?? string.Empty;
            if (!string.Equals(_cacheRoot, root, StringComparison.Ordinal) || _cacheAge >= 120)
            {
                _cacheRoot = root;
                _cacheAge = 0;
                _savedScenes = SceneStorage.ListScenes(root);
                _scripts = ScriptStorage.ListScripts(root);
                return;
            }

            _cacheAge++;
        }

        /// <summary>Clears the cached scene/script lists so the next render rescans the filesystem.</summary>
        internal void InvalidateProjectLists()
        {
            _cacheRoot = "\0";
            _cacheAge = 0;
        }
    }
}
