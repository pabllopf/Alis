using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Entity;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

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
        public static readonly string NameWindow = $"{FontAwesome5.Stream} Project";

        private string _selectedSceneName = string.Empty;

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
            EditorState editor = SpaceWork?.Editor;
            if (editor == null)
            {
                ImGui.End();
                return;
            }

            Project project = SpaceWork.Project;
            ImGui.TextDisabled("Project");
            ImGui.Text($"Name: {project.Name}");
            ImGui.Text($"Path: {project.Path}");
            ImGui.Text($"Version: {project.EditorVersion}");
            ImGui.Text($"Cloud: {project.CloudStatus}");

            EditorUi.Section("Scene");
            ImGui.Text($"Current: {editor.Scene.Name}");
            ImGui.Text($"Objects: {editor.Scene.Objects.Count}");
            ImGui.Text($"Joints: {editor.Scene.Joints.Count}");
            ImGui.Text($"Animation Clips: {editor.Scene.AnimationClips.Count}");
            ImGui.Text($"Audio Clips: {editor.Scene.AudioClips.Count}");
            ImGui.Text($"World: {editor.Scene.WorldSize.X:0} x {editor.Scene.WorldSize.Y:0}");
            if (OperatingSystem.IsBrowser())
            {
                ImGui.TextDisabled("Storage: browser localStorage");
            }
            else
            {
                string directory = string.IsNullOrWhiteSpace(project.Path)
                    ? Path.Combine(Path.GetTempPath(), "AlisEngine", "Scenes")
                    : Path.Combine(project.Path, "Assets", "Scenes");
                ImGui.TextDisabled($"Folder: {directory}");
            }

            EditorUi.Section("Saved scenes");
            List<string> savedScenes = SceneStorage.ListScenes(project.Path);
            if (string.IsNullOrEmpty(_selectedSceneName) || !savedScenes.Contains(_selectedSceneName))
            {
                _selectedSceneName = savedScenes.Count > 0 ? savedScenes[0] : string.Empty;
            }

            ImGui.SetNextItemWidth(-1f);
            string preview = string.IsNullOrEmpty(_selectedSceneName) ? "No saved scenes" : _selectedSceneName;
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
            if (ImGui.Button("New Scene"))
            {
                editor.NewScene();
            }

            ImGui.SameLine();
            if (ImGui.Button("Sample Scene"))
            {
                editor.LoadSampleScene();
            }

            ImGui.SameLine();
            if (ImGui.Button("Save"))
            {
                if (editor.SaveScene(project.Path))
                {
                    _selectedSceneName = editor.Scene.Name;
                }
            }

            ImGui.SameLine();
            if (ImGui.Button("Load"))
            {
                string targetName = string.IsNullOrEmpty(_selectedSceneName) ? editor.Scene.Name : _selectedSceneName;
                editor.LoadScene(project.Path, targetName);
            }

            ImGui.SameLine();
            ImGui.BeginDisabled(string.IsNullOrEmpty(_selectedSceneName));
            if (ImGui.Button("Delete Saved"))
            {
                if (SceneStorage.Delete(project.Path, _selectedSceneName))
                {
                    editor.SetStatus("Deleted saved scene: " + _selectedSceneName);
                    _selectedSceneName = string.Empty;
                }
                else
                {
                    editor.SetStatus("Delete failed: " + _selectedSceneName);
                }
            }

            ImGui.EndDisabled();

            ImGui.EndDisabled();

            EditorUi.Section("Status");
            ImGui.TextWrapped(editor.StatusMessage ?? string.Empty);
            ImGui.End();
        }
    }
}
