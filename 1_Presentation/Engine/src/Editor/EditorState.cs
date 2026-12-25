using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Mutable editing state for the 2D editor.
    /// </summary>
    public sealed class EditorState
    {
        private const int MaxHistory = 64;
        private readonly List<string> _undoStack = new List<string>();
        private readonly List<string> _redoStack = new List<string>();
        private SceneObject _clipboard;

        /// <summary>
        ///     Initializes a new instance of the <see cref="EditorState" /> class.
        /// </summary>
        public EditorState()
        {
            Scene = SceneDocument.CreateSampleScene();
            ResetView();
            FrameSceneRequested = true;
        }

        /// <summary>
        ///     Gets the edited scene.
        /// </summary>
        public SceneDocument Scene { get; private set; }

        /// <summary>
        ///     Gets the scene used while playing.
        /// </summary>
        public SceneDocument RuntimeScene { get; private set; }

        /// <summary>
        ///     Gets the selected object identifier.
        /// </summary>
        public int SelectedObjectId { get; private set; }

        /// <summary>
        ///     Gets or sets the active tool.
        /// </summary>
        public EditorTool Tool { get; set; } = EditorTool.Move;

        /// <summary>
        ///     Gets whether the editor is playing.
        /// </summary>
        public bool IsPlaying { get; private set; }

        /// <summary>
        ///     Gets whether the preview is paused.
        /// </summary>
        public bool IsPaused { get; private set; }

        /// <summary>
        ///     Gets the elapsed play time.
        /// </summary>
        public float RuntimeTime { get; private set; }

        /// <summary>
        ///     Gets or sets whether the grid is visible.
        /// </summary>
        public bool ShowGrid { get; set; } = true;

        /// <summary>
        ///     Gets or sets whether snapping is enabled.
        /// </summary>
        public bool SnapEnabled { get; set; } = true;

        /// <summary>
        ///     Gets or sets the grid line spacing.
        /// </summary>
        public float GridSize { get; set; } = 32f;

        /// <summary>
        ///     Gets or sets the snap step.
        /// </summary>
        public float SnapSize { get; set; } = 16f;

        /// <summary>
        ///     Gets or sets the editor view center in world space.
        /// </summary>
        public Vector2F ViewCenter { get; set; }

        /// <summary>
        ///     Gets or sets the editor view zoom in pixels per world unit.
        /// </summary>
        public float ViewZoom { get; set; } = 1f;

        /// <summary>
        ///     Gets the last status message.
        /// </summary>
        public string StatusMessage { get; private set; } = "Ready";

        /// <summary>
        ///     Gets the name of the last successfully saved scene.
        /// </summary>
        public string LastSavedSceneName { get; private set; }

        /// <summary>
        ///     Gets or sets whether the scene view should fit the whole scene.
        /// </summary>
        public bool FrameSceneRequested { get; set; }

        /// <summary>
        ///     Gets or sets whether the scene view should frame the selected object.
        /// </summary>
        public bool FrameSelectedRequested { get; set; }

        /// <summary>
        ///     Gets whether an undo operation is available.
        /// </summary>
        public bool CanUndo => _undoStack.Count > 0;

        /// <summary>
        ///     Gets whether a redo operation is available.
        /// </summary>
        public bool CanRedo => _redoStack.Count > 0;

        /// <summary>
        ///     Gets the scene rendered by the Game View.
        /// </summary>
        public SceneDocument ActiveScene => IsPlaying && RuntimeScene != null ? RuntimeScene : Scene;

        /// <summary>
        ///     Sets the status message.
        /// </summary>
        public void SetStatus(string message)
        {
            StatusMessage = string.IsNullOrEmpty(message) ? string.Empty : message;
        }

        /// <summary>
        ///     Resets the editor view to the center of the scene.
        /// </summary>
        public void ResetView()
        {
            ViewCenter = new Vector2F(Scene.WorldSize.X * 0.5f, Scene.WorldSize.Y * 0.5f);
            ViewZoom = 1f;
        }

        /// <summary>
        ///     Gets the selected object, or null.
        /// </summary>
        public SceneObject GetSelectedObject() => SelectedObjectId == 0 ? null : Scene.FindObject(SelectedObjectId);

        /// <summary>
        ///     Selects an object by identifier. Use zero to clear selection.
        /// </summary>
        public void SelectObject(int id)
        {
            SelectedObjectId = id != 0 && Scene.FindObject(id) != null ? id : 0;
        }

        /// <summary>
        ///     Records an undo snapshot before mutating the scene.
        /// </summary>
        public void BeforeChange()
        {
            if (IsPlaying)
            {
                return;
            }

            if (_undoStack.Count >= MaxHistory)
            {
                _undoStack.RemoveAt(0);
            }

            _undoStack.Add(SceneDocumentCodec.Serialize(Scene));
            _redoStack.Clear();
        }

        /// <summary>
        ///     Reverts the last change.
        /// </summary>
        public bool Undo()
        {
            if (IsPlaying || _undoStack.Count == 0)
            {
                return false;
            }

            string current = SceneDocumentCodec.Serialize(Scene);
            string previous = _undoStack[_undoStack.Count - 1];
            _undoStack.RemoveAt(_undoStack.Count - 1);
            if (!SceneDocumentCodec.TryDeserialize(previous, out SceneDocument restored))
            {
                _undoStack.Add(previous);
                return false;
            }

            _redoStack.Add(current);
            Scene = restored;
            ValidateSelection();
            SetStatus("Undo");
            return true;
        }

        /// <summary>
        ///     Reapplies the last undone change.
        /// </summary>
        public bool Redo()
        {
            if (IsPlaying || _redoStack.Count == 0)
            {
                return false;
            }

            string current = SceneDocumentCodec.Serialize(Scene);
            string next = _redoStack[_redoStack.Count - 1];
            _redoStack.RemoveAt(_redoStack.Count - 1);
            if (!SceneDocumentCodec.TryDeserialize(next, out SceneDocument restored))
            {
                _redoStack.Add(next);
                return false;
            }

            _undoStack.Add(current);
            Scene = restored;
            ValidateSelection();
            SetStatus("Redo");
            return true;
        }

        /// <summary>
        ///     Creates an object in the scene.
        /// </summary>
        public SceneObject CreateObject(SceneShapeKind shape, Vector2F? position = null)
        {
            if (IsPlaying)
            {
                return null;
            }

            BeforeChange();
            Vector2F size;
            Vector4F color;
            string baseName;
            switch (shape)
            {
                case SceneShapeKind.Circle:
                    baseName = "Circle";
                    size = new Vector2F(70f, 70f);
                    color = new Vector4F(0.94f, 0.70f, 0.25f, 1f);
                    break;
                case SceneShapeKind.Triangle:
                    baseName = "Triangle";
                    size = new Vector2F(84f, 84f);
                    color = new Vector4F(0.88f, 0.36f, 0.40f, 1f);
                    break;
                case SceneShapeKind.Capsule:
                    baseName = "Capsule";
                    size = new Vector2F(120f, 56f);
                    color = new Vector4F(0.36f, 0.78f, 0.58f, 1f);
                    break;
                case SceneShapeKind.Empty:
                    baseName = "Empty";
                    size = new Vector2F(48f, 48f);
                    color = new Vector4F(0.85f, 0.85f, 0.85f, 0f);
                    break;
                default:
                    baseName = "Rectangle";
                    size = new Vector2F(100f, 60f);
                    color = new Vector4F(0.30f, 0.62f, 0.92f, 1f);
                    break;
            }

            Vector2F spawnPosition = position ?? new Vector2F(ViewCenter.X, ViewCenter.Y);
            if (SnapEnabled)
            {
                spawnPosition = SnapPoint(spawnPosition);
            }

            SceneObject sceneObject = new SceneObject
            {
                Id = Scene.NextId++,
                Name = MakeUniqueName(baseName),
                Shape = shape,
                Position = spawnPosition,
                Size = size,
                Color = color,
                Order = Scene.GetNextOrder()
            };
            Scene.Objects.Add(sceneObject);
            SelectedObjectId = sceneObject.Id;
            SetStatus($"Created {sceneObject.Name}");
            return sceneObject;
        }

        /// <summary>
        ///     Duplicates the selected object.
        /// </summary>
        public SceneObject DuplicateSelected()
        {
            SceneObject selected = GetSelectedObject();
            if (selected == null || IsPlaying)
            {
                return null;
            }

            BeforeChange();
            SceneObject copy = selected.Clone();
            copy.Id = Scene.NextId++;
            copy.Name = MakeUniqueName(CopyBaseName(selected.Name));
            copy.Position = new Vector2F(selected.Position.X + 16f, selected.Position.Y + 16f);
            copy.Order = Scene.GetNextOrder();
            Scene.Objects.Add(copy);
            SelectedObjectId = copy.Id;
            SetStatus($"Duplicated {selected.Name}");
            return copy;
        }

        /// <summary>
        ///     Copies the selected object to the internal clipboard.
        /// </summary>
        public bool CopySelected()
        {
            SceneObject selected = GetSelectedObject();
            if (selected == null || IsPlaying)
            {
                return false;
            }

            _clipboard = selected.Clone();
            SetStatus($"Copied {selected.Name}");
            return true;
        }

        /// <summary>
        ///     Pastes the clipboard object into the scene.
        /// </summary>
        public SceneObject Paste()
        {
            if (_clipboard == null || IsPlaying)
            {
                return null;
            }

            BeforeChange();
            SceneObject copy = _clipboard.Clone();
            copy.Id = Scene.NextId++;
            copy.Name = MakeUniqueName(CopyBaseName(_clipboard.Name));
            copy.Position = new Vector2F(_clipboard.Position.X + 16f, _clipboard.Position.Y + 16f);
            copy.Order = Scene.GetNextOrder();
            Scene.Objects.Add(copy);
            SelectedObjectId = copy.Id;
            _clipboard = copy.Clone();
            SetStatus($"Pasted {copy.Name}");
            return copy;
        }

        /// <summary>
        ///     Cuts the selected object.
        /// </summary>
        public bool CutSelected()
        {
            if (!CopySelected())
            {
                return false;
            }

            DeleteSelected();
            return true;
        }

        /// <summary>
        ///     Deletes the selected object.
        /// </summary>
        public bool DeleteSelected()
        {
            SceneObject selected = GetSelectedObject();
            if (selected == null || IsPlaying)
            {
                return false;
            }

            BeforeChange();
            Scene.Objects.Remove(selected);
            SelectedObjectId = 0;
            SetStatus($"Deleted {selected.Name}");
            return true;
        }

        /// <summary>
        ///     Moves the selected object by a delta.
        /// </summary>
        public bool NudgeSelected(Vector2F delta)
        {
            SceneObject selected = GetSelectedObject();
            if (selected == null || selected.Locked || IsPlaying)
            {
                return false;
            }

            BeforeChange();
            selected.Position = new Vector2F(selected.Position.X + delta.X, selected.Position.Y + delta.Y);
            return true;
        }

        /// <summary>
        ///     Changes the render order of the selected object.
        /// </summary>
        public void MoveSelectedOrder(int delta)
        {
            SceneObject selected = GetSelectedObject();
            if (selected == null || IsPlaying)
            {
                return;
            }

            BeforeChange();
            selected.Order += delta;
            SetStatus($"Order {selected.Order}");
        }

        /// <summary>
        ///     Advances the play preview.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (!IsPlaying || IsPaused || RuntimeScene == null)
            {
                return;
            }

            float step = Math.Clamp(deltaTime, 0f, 0.05f);
            if (step <= 0f)
            {
                return;
            }

            SceneSimulation.Step(RuntimeScene, step);
            RuntimeTime += step;
        }

        /// <summary>
        ///     Starts play mode from a snapshot of the editor scene.
        /// </summary>
        public void Play()
        {
            if (IsPlaying)
            {
                IsPaused = false;
                SetStatus("Playing");
                return;
            }

            RuntimeScene = Scene.Clone();
            RuntimeTime = 0f;
            IsPlaying = true;
            IsPaused = false;
            SetStatus("Playing");
        }

        /// <summary>
        ///     Pauses or resumes play mode.
        /// </summary>
        public void TogglePause()
        {
            if (!IsPlaying)
            {
                Play();
                IsPaused = true;
                SetStatus("Paused");
                return;
            }

            IsPaused = !IsPaused;
            SetStatus(IsPaused ? "Paused" : "Playing");
        }

        /// <summary>
        ///     Advances one fixed simulation step while paused.
        /// </summary>
        public void Step()
        {
            if (!IsPlaying)
            {
                Play();
                IsPaused = true;
            }

            if (RuntimeScene == null)
            {
                RuntimeScene = Scene.Clone();
            }

            const float step = 1f / 60f;
            SceneSimulation.Step(RuntimeScene, step);
            RuntimeTime += step;
            IsPaused = true;
            SetStatus("Stepped");
        }

        /// <summary>
        ///     Stops play mode and discards the runtime snapshot.
        /// </summary>
        public void Stop()
        {
            IsPlaying = false;
            IsPaused = false;
            RuntimeScene = null;
            RuntimeTime = 0f;
            SetStatus("Stopped");
        }

        /// <summary>
        ///     Replaces the scene with a new empty scene.
        /// </summary>
        public void NewScene()
        {
            Stop();
            Scene = new SceneDocument { Name = "New Scene" };
            SelectedObjectId = 0;
            _undoStack.Clear();
            _redoStack.Clear();
            ResetView();
            FrameSceneRequested = true;
            SetStatus("New scene");
        }

        /// <summary>
        ///     Replaces the scene with a new sample scene.
        /// </summary>
        public void LoadSampleScene()
        {
            Stop();
            Scene = SceneDocument.CreateSampleScene();
            SelectedObjectId = 0;
            _undoStack.Clear();
            _redoStack.Clear();
            ResetView();
            FrameSceneRequested = true;
            SetStatus("Sample scene loaded");
        }

        /// <summary>
        ///     Saves the current scene.
        /// </summary>
        public bool SaveScene(string projectRoot)
        {
            string json = SceneDocumentCodec.Serialize(Scene);
            bool saved = SceneStorage.Save(projectRoot, Scene.Name, json, out string location);
            if (saved)
            {
                LastSavedSceneName = Scene.Name;
            }

            SetStatus(saved ? $"Saved {location}" : $"Save failed: {location}");
            return saved;
        }

        /// <summary>
        ///     Loads the current scene from storage.
        /// </summary>
        public bool LoadScene(string projectRoot) => LoadScene(projectRoot, null);

        /// <summary>
        ///     Loads a scene by name from storage.
        /// </summary>
        public bool LoadScene(string projectRoot, string sceneName)
        {
            string requested = string.IsNullOrWhiteSpace(sceneName) ? Scene.Name : sceneName;
            if (!SceneStorage.TryLoad(projectRoot, requested, out string json, out string location))
            {
                if (!string.IsNullOrWhiteSpace(LastSavedSceneName) &&
                    !string.Equals(LastSavedSceneName, requested, StringComparison.Ordinal))
                {
                    requested = LastSavedSceneName;
                    if (!SceneStorage.TryLoad(projectRoot, requested, out json, out location))
                    {
                        SetStatus($"Load failed: {location}");
                        return false;
                    }
                }
                else
                {
                    SetStatus($"Load failed: {location}");
                    return false;
                }
            }

            if (!SceneDocumentCodec.TryDeserialize(json, out SceneDocument loaded))
            {
                SetStatus("Load failed: invalid scene JSON");
                return false;
            }

            Stop();
            Scene = loaded;
            SelectedObjectId = 0;
            _undoStack.Clear();
            _redoStack.Clear();
            ResetView();
            FrameSceneRequested = true;
            SetStatus($"Loaded {location}");
            return true;
        }

        /// <summary>
        ///     Requests framing the selected object in the scene view.
        /// </summary>
        public void FrameSelected()
        {
            FrameSelectedRequested = true;
        }

        /// <summary>
        ///     Requests framing the whole scene in the scene view.
        /// </summary>
        public void FrameScene()
        {
            FrameSceneRequested = true;
        }

        /// <summary>
        ///     Snaps a point to the current snap step.
        /// </summary>
        public Vector2F SnapPoint(Vector2F point)
        {
            float step = SnapSize <= 0.001f ? 1f : SnapSize;
            return new Vector2F(MathF.Round(point.X / step) * step, MathF.Round(point.Y / step) * step);
        }

        private void ValidateSelection()
        {
            if (SelectedObjectId != 0 && Scene.FindObject(SelectedObjectId) == null)
            {
                SelectedObjectId = 0;
            }
        }

        private string MakeUniqueName(string baseName)
        {
            if (!NameExists(baseName))
            {
                return baseName;
            }

            int suffix = 1;
            while (true)
            {
                string candidate = $"{baseName} ({suffix})";
                if (!NameExists(candidate))
                {
                    return candidate;
                }

                suffix++;
            }
        }

        private bool NameExists(string name)
        {
            for (int i = 0; i < Scene.Objects.Count; i++)
            {
                if (string.Equals(Scene.Objects[i].Name, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static string CopyBaseName(string original)
        {
            int marker = original.IndexOf(" (", StringComparison.Ordinal);
            return marker > 0 ? original.Substring(0, marker) : original;
        }
    }
}
