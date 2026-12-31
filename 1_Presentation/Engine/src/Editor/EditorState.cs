using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Aspect.Memory;
using Alis.Core.Audio;
using Alis.Core.Graphic;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Mutable editing state for the 2D editor.
    /// </summary>
    public sealed class EditorState
    {
        /// <summary>
        /// The max history
        /// </summary>
        private const int MaxHistory = 64;
        /// <summary>
        /// The max placed text length
        /// </summary>
        private const int MaxPlacedTextLength = 2048;
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _undoStack = new List<string>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _redoStack = new List<string>();
        /// <summary>
        /// The hash set
        /// </summary>
        private readonly HashSet<int> _selectedObjectIds = new HashSet<int>();
        /// <summary>
        /// The scene object
        /// </summary>
        private readonly List<SceneObject> _clipboardBatch = new List<SceneObject>();
        /// <summary>
        /// The clipboard
        /// </summary>
        private SceneObject _clipboard;
        /// <summary>
        /// The runtime
        /// </summary>
        private SceneRuntime _runtime;
        /// <summary>
        /// The gameplay input
        /// </summary>
        private SceneInputState _gameplayInput;

        /// <summary>Gets the runtime metrics recorded while Play mode is active.</summary>
        public RuntimeMetricsTracker Metrics { get; } = new RuntimeMetricsTracker();

        /// <summary>
        ///     Initializes a new instance of the <see cref="EditorState" /> class.
        /// </summary>
        public EditorState()
        {
            Scene = CreateInitialScene(EngineBuildInfo.IsDebugBuild);
            ResetView();
            FrameSceneRequested = true;
        }

        /// <summary>
        ///     Creates the first scene used when the editor starts. The bundled sample scene is a
        ///     Debug-only showcase; Release builds start with an empty project scene.
        /// </summary>
        internal static SceneDocument CreateInitialScene(bool includeSample)
        {
            return includeSample
                ? SceneDocument.CreateSampleScene()
                : new SceneDocument { Name = "New Scene" };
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
        ///     Gets the active runtime while playing.
        /// </summary>
        public SceneRuntime Runtime => IsPlaying ? _runtime : null;

        /// <summary>
        ///     Gets the active runtime physics world while playing.
        /// </summary>
        public ScenePhysicsWorld RuntimePhysics => IsPlaying ? _runtime?.Physics : null;

        /// <summary>
        ///     Gets the active runtime animation player while playing.
        /// </summary>
        public SceneAnimationPlayer RuntimeAnimation => IsPlaying ? _runtime?.Animation : null;

        /// <summary>
        ///     Gets the active runtime audio system while playing.
        /// </summary>
        public SceneAudioSystem RuntimeAudio => IsPlaying ? _runtime?.Audio : null;

        /// <summary>
        ///     Gets a snapshot of the live Alis physics, graphics, ECS and audio modules used while playing.
        /// </summary>
        public EngineModuleSnapshot RuntimeModules => IsPlaying && _runtime != null
            ? _runtime.ModuleStatus()
            : EngineModuleSnapshot.Empty;

        /// <summary>Gets a single-line diagnostic summary of the active runtime modules.</summary>
        public string RuntimeModuleSummary => RuntimeModules.Describe();

        /// <summary>
        ///     Gets the selected object identifier.
        /// </summary>
        public int SelectedObjectId { get; private set; }

        /// <summary>Gets the number of selected scene objects.</summary>
        public int SelectedCount => _selectedObjectIds.Count;

        /// <summary>Gets the number of available undo snapshots.</summary>
        public int UndoCount => _undoStack.Count;

        /// <summary>Gets the number of available redo snapshots.</summary>
        public int RedoCount => _redoStack.Count;

        /// <summary>Gets whether the clipboard holds an object ready to paste.</summary>
        public bool HasClipboard => _clipboard != null || _clipboardBatch.Count > 0;

        /// <summary>Gets or sets whether the scene view keeps the selected object centered.</summary>
        public bool ViewLockedToSelected { get; set; }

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

        /// <summary>Gets or sets whether selection outlines and transform handles are drawn.</summary>
        public bool ShowSelectionGizmos { get; set; } = true;

        /// <summary>Gets or sets whether the mouse wheel zooms the scene view.</summary>
        public bool MouseWheelZoom { get; set; } = true;

        /// <summary>Gets or sets whether the mouse wheel zoom direction is inverted.</summary>
        public bool InvertZoomDirection { get; set; }

        /// <summary>Gets or sets the multiplicative scene zoom step.</summary>
        public float ZoomStep { get; set; } = 1.12f;

        /// <summary>Gets or sets the scene pan speed multiplier.</summary>
        public float PanSpeed { get; set; } = 1f;

        /// <summary>Applies persisted editor-view preferences to this editor state.</summary>
        public void ApplyPreferences(ScenePreferences preferences)
        {
            if (preferences == null)
            {
                return;
            }

            preferences.Normalize();
            ShowGrid = preferences.ShowGrid;
            SnapEnabled = preferences.SnapToGrid;
            GridSize = preferences.GridSize;
            SnapSize = preferences.SnapStep;
            ShowSelectionGizmos = preferences.ShowSelectionGizmos;
            MouseWheelZoom = preferences.MouseWheelZoom;
            InvertZoomDirection = preferences.InvertZoomDirection;
            ZoomStep = preferences.ZoomStep;
            PanSpeed = preferences.PanSpeed;
        }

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
        public string StatusMessage { get; private set; } = Loc.T("Ready");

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
        ///     Queues gameplay input for the next runtime simulation step.
        /// </summary>
        public void SetGameplayInput(SceneInputState input)
        {
            _gameplayInput = input;
            _runtime?.Input.Set(input);
        }

        /// <summary>
        ///     Tries to get the primary selected object, or null.
        /// </summary>
        public SceneObject GetSelectedObject() => SelectedObjectId == 0 ? null : Scene.FindObject(SelectedObjectId);

        /// <summary>Returns whether an object identifier belongs to the current selection.</summary>
        public bool IsSelected(int id) => id != 0 && _selectedObjectIds.Contains(id);

        /// <summary>
        ///     Selects a single object by identifier. Use zero to clear the selection.
        /// </summary>
        public void SelectObject(int id)
        {
            _selectedObjectIds.Clear();
            if (id != 0 && Scene.FindObject(id) != null)
            {
                _selectedObjectIds.Add(id);
                SelectedObjectId = id;
            }
            else
            {
                SelectedObjectId = 0;
            }
        }

        /// <summary>Clears the current selection.</summary>
        public void DeselectAll()
        {
            _selectedObjectIds.Clear();
            SelectedObjectId = 0;
        }

        /// <summary>Adds or removes an object from the selection without clearing other selected objects.</summary>
        public void ToggleSelection(int id)
        {
            if (id == 0 || Scene.FindObject(id) == null)
            {
                return;
            }

            if (_selectedObjectIds.Contains(id))
            {
                _selectedObjectIds.Remove(id);
                if (SelectedObjectId == id)
                {
                    SelectedObjectId = FirstSelectedId();
                }
            }
            else
            {
                _selectedObjectIds.Add(id);
                SelectedObjectId = id;
            }
        }

        /// <summary>Selects every object in the scene and returns the selected count.</summary>
        public int SelectAllObjects()
        {
            _selectedObjectIds.Clear();
            for (int i = 0; i < Scene.Objects.Count; i++)
            {
                SceneObject candidate = Scene.Objects[i];
                if (candidate != null)
                {
                    _selectedObjectIds.Add(candidate.Id);
                }
            }

            SelectedObjectId = FirstSelectedId();
            return _selectedObjectIds.Count;
        }

        /// <summary>Inverts the selection against all objects in the scene and returns the selected count.</summary>
        public int InvertSelection()
        {
            HashSet<int> next = new HashSet<int>();
            for (int i = 0; i < Scene.Objects.Count; i++)
            {
                SceneObject candidate = Scene.Objects[i];
                if (candidate != null && !_selectedObjectIds.Contains(candidate.Id))
                {
                    next.Add(candidate.Id);
                }
            }

            _selectedObjectIds.Clear();
            foreach (int id in next)
            {
                _selectedObjectIds.Add(id);
            }

            SelectedObjectId = FirstSelectedId();
            return _selectedObjectIds.Count;
        }

        /// <summary>Selects all objects sharing the primary selection's layer.</summary>
        public int SelectSameLayer()
        {
            SceneObject primary = GetSelectedObject();
            if (primary == null)
            {
                return 0;
            }

            _selectedObjectIds.Clear();
            for (int i = 0; i < Scene.Objects.Count; i++)
            {
                SceneObject candidate = Scene.Objects[i];
                if (candidate != null && candidate.Layer == primary.Layer)
                {
                    _selectedObjectIds.Add(candidate.Id);
                }
            }

            SelectedObjectId = primary.Id;
            return _selectedObjectIds.Count;
        }

        /// <summary>Selects all objects sharing the primary selection's tag.</summary>
        public int SelectSameTag()
        {
            SceneObject primary = GetSelectedObject();
            if (primary == null)
            {
                return 0;
            }

            _selectedObjectIds.Clear();
            for (int i = 0; i < Scene.Objects.Count; i++)
            {
                SceneObject candidate = Scene.Objects[i];
                if (candidate != null &&
                    string.Equals(candidate.Tag ?? string.Empty, primary.Tag ?? string.Empty,
                        StringComparison.OrdinalIgnoreCase))
                {
                    _selectedObjectIds.Add(candidate.Id);
                }
            }

            SelectedObjectId = primary.Id;
            return _selectedObjectIds.Count;
        }

        /// <summary>Selects the next or previous object in deterministic render order.</summary>
        public SceneObject SelectAdjacent(int direction)
        {
            if (Scene.Objects.Count == 0)
            {
                DeselectAll();
                return null;
            }

            List<SceneObject> ordered = new List<SceneObject>(Scene.Objects);
            ordered.Sort((a, b) =>
            {
                int order = a.Order.CompareTo(b.Order);
                return order != 0 ? order : a.Id.CompareTo(b.Id);
            });
            int current = -1;
            for (int i = 0; i < ordered.Count; i++)
            {
                if (ordered[i].Id == SelectedObjectId)
                {
                    current = i;
                    break;
                }
            }

            int step = direction >= 0 ? 1 : -1;
            int nextIndex;
            if (current < 0)
            {
                nextIndex = step > 0 ? 0 : ordered.Count - 1;
            }
            else
            {
                nextIndex = (current + step + ordered.Count) % ordered.Count;
            }

            SceneObject next = ordered[nextIndex];
            SelectObject(next.Id);
            return next;
        }

        /// <summary>Copies every selected object into a caller-owned list in scene order.</summary>
        public void GetSelectedObjects(List<SceneObject> destination)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            destination.Clear();
            for (int i = 0; i < Scene.Objects.Count; i++)
            {
                SceneObject candidate = Scene.Objects[i];
                if (candidate != null && _selectedObjectIds.Contains(candidate.Id))
                {
                    destination.Add(candidate);
                }
            }
        }

        /// <summary>Computes the world-space bounds enclosing every selected object.</summary>
        public Bounds2D GetSelectionBounds()
        {
            bool any = false;
            Bounds2D result = new Bounds2D(Vector2F.Zero, Vector2F.Zero);
            for (int i = 0; i < Scene.Objects.Count; i++)
            {
                SceneObject candidate = Scene.Objects[i];
                if (candidate == null || !_selectedObjectIds.Contains(candidate.Id))
                {
                    continue;
                }

                Bounds2D bounds = SceneGeometry.GetBounds(candidate, Scene);
                result = any ? result.Merge(bounds) : bounds;
                any = true;
            }

            return any ? result : SceneGeometry.GetSceneBounds(Scene);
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
            SetStatus(Loc.T("Undo"));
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
            SetStatus(Loc.T("Redo"));
            return true;
        }

        /// <summary>
        ///     Places an asset dragged from the Assets window into the scene at a world position.
        ///     Images become textured sprite objects, audio files become audio sources, text files
        ///     become text objects and other files become named markers with an Asset Source component.
        /// </summary>
        public SceneObject PlaceAsset(string assetPath, Vector2F position, string projectRoot = null)
        {
            if (IsPlaying)
            {
                SetStatus(Loc.T("Stop play mode to place assets"));
                return null;
            }

            string relative = AssetDragDrop.NormalizePath(assetPath);
            if (relative.Length == 0)
            {
                return null;
            }

            string fileName = Path.GetFileName(relative);
            string baseName = Path.GetFileNameWithoutExtension(fileName);
            if (string.IsNullOrWhiteSpace(baseName))
            {
                baseName = "Asset";
            }

            Vector2F spawnPosition = SnapEnabled ? SnapPoint(position) : position;
            if (EditorIcons.IsAudioPath(relative))
            {
                return PlaceAudioAsset(relative, baseName, spawnPosition);
            }

            if (EditorIcons.IsImagePath(relative))
            {
                return PlaceSpriteAsset(relative, baseName, spawnPosition, projectRoot);
            }

            if (EditorIcons.ForPath(relative) == EditorIconKind.Text)
            {
                return PlaceTextAsset(relative, baseName, spawnPosition, projectRoot);
            }

            return PlaceGenericAsset(relative, baseName, spawnPosition);
        }

        /// <summary>
        /// Resolves the sprite metrics using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <param name="projectRoot">The project root</param>
        /// <param name="columns">The columns</param>
        /// <param name="rows">The rows</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        internal static void ResolveSpriteMetrics(string relativePath, string projectRoot, out int columns,
            out int rows, out float width, out float height)
        {
            columns = 1;
            rows = 1;
            width = 128f;
            height = 128f;
            if (!TryReadImageDimensions(relativePath, projectRoot, out int pixelWidth, out int pixelHeight))
            {
                return;
            }

            EditorIcons.DetectSpriteSheetGrid(relativePath, pixelWidth, pixelHeight, out columns, out rows);
            width = MathF.Max(1f, pixelWidth / (float) columns);
            height = MathF.Max(1f, pixelHeight / (float) rows);
            float maxSide = MathF.Max(width, height);
            if (maxSide > 512f)
            {
                float scale = 512f / maxSide;
                width *= scale;
                height *= scale;
            }
        }

        /// <summary>
        /// Places the sprite asset using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <param name="baseName">The base name</param>
        /// <param name="position">The position</param>
        /// <param name="projectRoot">The project root</param>
        /// <returns>The sprite</returns>
        private SceneObject PlaceSpriteAsset(string relativePath, string baseName, Vector2F position, string projectRoot)
        {
            ResolveSpriteMetrics(relativePath, projectRoot, out int columns, out int rows, out float width,
                out float height);
            BeforeChange();
            SceneObject sprite = new SceneObject
            {
                Id = Scene.NextId++,
                Name = MakeUniqueName(baseName),
                Shape = SceneShapeKind.Rectangle,
                Position = position,
                Size = new Vector2F(width, height),
                Color = new Vector4F(1f, 1f, 1f, 1f),
                Rotation = 0f,
                TexturePath = relativePath,
                SpriteColumns = columns,
                SpriteRows = rows,
                SpriteFrame = 0,
                Order = Scene.GetNextOrder()
            };
            sprite.AddComponent(SceneComponentKind.Renderer);
            Scene.Objects.Add(sprite);
            SelectObject(sprite.Id);
            SetStatus(Loc.F("Placed sprite: {0}", relativePath));
            return sprite;
        }

        /// <summary>
        /// Places the audio asset using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <param name="baseName">The base name</param>
        /// <param name="position">The position</param>
        /// <returns>The audio object</returns>
        private SceneObject PlaceAudioAsset(string relativePath, string baseName, Vector2F position)
        {
            BeforeChange();
            SceneAudioClip clip = new SceneAudioClip
            {
                Id = Scene.NextAudioClipId++,
                Name = MakeUniqueAudioClipName(baseName),
                Resource = relativePath,
                Bus = AudioBus.Effects,
                Loop = false,
                BaseVolume = 0.8f,
                CooldownSeconds = 0.05f,
                MaxInstances = 2,
                Priority = 1
            };
            Scene.AudioClips.Add(clip);
            SceneObject audioObject = new SceneObject
            {
                Id = Scene.NextId++,
                Name = MakeUniqueName(baseName),
                Shape = SceneShapeKind.Empty,
                Position = position,
                Size = new Vector2F(48f, 48f),
                Color = new Vector4F(0.98f, 0.72f, 0.25f, 1f),
                Rotation = 0f,
                Order = Scene.GetNextOrder(),
                AudioClipId = clip.Id,
                AudioEnabled = true,
                AudioSpatial = true,
                AudioPlayOnStart = true,
                AudioVolume = 1f,
                AudioMaxDistance = 600f
            };
            audioObject.AddComponent(SceneComponentKind.AudioSource);
            Scene.Objects.Add(audioObject);
            SelectObject(audioObject.Id);
            SetStatus(Loc.F("Placed audio: {0}", relativePath));
            return audioObject;
        }

        /// <summary>
        /// Places the text asset using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <param name="baseName">The base name</param>
        /// <param name="position">The position</param>
        /// <param name="projectRoot">The project root</param>
        /// <returns>The text object</returns>
        private SceneObject PlaceTextAsset(string relativePath, string baseName, Vector2F position, string projectRoot)
        {
            string content = ReadTextAssetPreview(relativePath, projectRoot, baseName);
            BeforeChange();
            SceneObject textObject = new SceneObject
            {
                Id = Scene.NextId++,
                Name = MakeUniqueName(baseName),
                Shape = SceneShapeKind.Text,
                Position = position,
                Size = new Vector2F(220f, 44f),
                Color = new Vector4F(0.93f, 0.85f, 0.65f, 1f),
                Rotation = 0f,
                Text = content,
                FontSize = 24f,
                Order = Scene.GetNextOrder()
            };
            textObject.AddComponent(SceneComponentKind.Renderer);
            AttachAssetSource(textObject, relativePath);
            Scene.Objects.Add(textObject);
            SelectObject(textObject.Id);
            SetStatus(Loc.F("Placed text: {0}", relativePath));
            return textObject;
        }

        /// <summary>
        /// Places the generic asset using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <param name="baseName">The base name</param>
        /// <param name="position">The position</param>
        /// <returns>The marker</returns>
        private SceneObject PlaceGenericAsset(string relativePath, string baseName, Vector2F position)
        {
            BeforeChange();
            SceneObject marker = new SceneObject
            {
                Id = Scene.NextId++,
                Name = MakeUniqueName(baseName),
                Shape = SceneShapeKind.Empty,
                Position = position,
                Size = new Vector2F(48f, 48f),
                Color = new Vector4F(0.85f, 0.85f, 0.9f, 1f),
                Rotation = 0f,
                Order = Scene.GetNextOrder()
            };
            AttachAssetSource(marker, relativePath);
            Scene.Objects.Add(marker);
            SelectObject(marker.Id);
            SetStatus(Loc.F("Placed asset: {0}", relativePath));
            return marker;
        }

        /// <summary>
        /// Attaches the asset source using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="relativePath">The relative path</param>
        private static void AttachAssetSource(SceneObject target, string relativePath)
        {
            SceneCustomComponent source = target.AddCustomComponent("Asset Source");
            if (source == null)
            {
                return;
            }

            source.SetProperty("Path", relativePath);
            source.SetProperty("Type", EditorIcons.ForPath(relativePath).ToString());
        }

        /// <summary>
        /// Reads the text asset preview using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <param name="projectRoot">The project root</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The string</returns>
        private static string ReadTextAssetPreview(string relativePath, string projectRoot, string fallback)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(projectRoot) && !projectRoot.StartsWith("/alis/", StringComparison.Ordinal))
                {
                    string normalized = AssetDragDrop.NormalizePath(relativePath);
                    if (normalized.Length == 0)
                    {
                        return fallback;
                    }

                    string[] relativeCandidates = {"Assets/" + normalized, normalized};
                    for (int i = 0; i < relativeCandidates.Length; i++)
                    {
                        if (!AssetPathSafety.TryResolveUnderRoot(projectRoot, relativeCandidates[i],
                                out string candidate) || !File.Exists(candidate))
                        {
                            continue;
                        }

                        using StreamReader reader = File.OpenText(candidate);
                        return ReadTextPreview(reader) ?? fallback;
                    }
                }

                using MemoryStream stream = AssetRegistry.GetResourceMemoryStreamByName(relativePath);
                using StreamReader embeddedReader = new StreamReader(stream);
                return ReadTextPreview(embeddedReader) ?? fallback;
            }
            catch
            {
                return fallback;
            }
        }

        /// <summary>
        /// Reads the text preview using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <returns>The string</returns>
        private static string ReadTextPreview(StreamReader reader)
        {
            char[] buffer = new char[MaxPlacedTextLength];
            int read = reader.Read(buffer, 0, buffer.Length);
            if (read <= 0)
            {
                return null;
            }

            string text = new string(buffer, 0, read).Trim();
            if (text.Length == 0)
            {
                return null;
            }

            return read >= MaxPlacedTextLength ? text + "…" : text;
        }

        /// <summary>
        /// Tries the read image dimensions using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <param name="projectRoot">The project root</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The bool</returns>
        private static bool TryReadImageDimensions(string relativePath, string projectRoot, out int width, out int height)
        {
            width = 0;
            height = 0;
            try
            {
                if (!string.IsNullOrWhiteSpace(projectRoot) && !projectRoot.StartsWith("/alis/", StringComparison.Ordinal))
                {
                    string normalized = AssetDragDrop.NormalizePath(relativePath);
                    if (normalized.Length == 0)
                    {
                        return false;
                    }

                    string[] relativeCandidates = {"Assets/" + normalized, normalized};
                    for (int i = 0; i < relativeCandidates.Length; i++)
                    {
                        if (!AssetPathSafety.TryResolveUnderRoot(projectRoot, relativeCandidates[i],
                                out string candidate) || !File.Exists(candidate))
                        {
                            continue;
                        }

                        Image image = TextureImageLoader.LoadFile(candidate);
                        if (image != null && image.Width > 0 && image.Height > 0)
                        {
                            width = image.Width;
                            height = image.Height;
                            return true;
                        }
                    }
                }
            }
            catch
            {
                // Fall back to the embedded asset archive.
            }

            try
            {
                Image embedded = TextureImageLoader.LoadEmbedded(relativePath);
                if (embedded != null && embedded.Width > 0 && embedded.Height > 0)
                {
                    width = embedded.Width;
                    height = embedded.Height;
                    return true;
                }
            }
            catch
            {
                try
                {
                    string fileName = Path.GetFileName(relativePath);
                    if (!string.Equals(fileName, relativePath, StringComparison.Ordinal))
                    {
                        Image embedded = TextureImageLoader.LoadEmbedded(fileName);
                        if (embedded != null && embedded.Width > 0 && embedded.Height > 0)
                        {
                            width = embedded.Width;
                            height = embedded.Height;
                            return true;
                        }
                    }
                }
                catch
                {
                    // Missing or undecodable image: caller uses the default sprite size.
                }
            }

            return false;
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
            float rotation = 0f;
            float lineThickness = 4f;
            float fontSize = 24f;
            int polygonSides = 6;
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
                case SceneShapeKind.Line:
                    baseName = "Line";
                    size = new Vector2F(160f, 4f);
                    color = new Vector4F(0.25f, 0.90f, 0.95f, 0.95f);
                    break;
                case SceneShapeKind.Polygon:
                    baseName = "Polygon";
                    size = new Vector2F(84f, 84f);
                    color = new Vector4F(0.62f, 0.35f, 0.95f, 1f);
                    break;
                case SceneShapeKind.Text:
                    baseName = "Text";
                    size = new Vector2F(220f, 44f);
                    color = new Vector4F(0.93f, 0.85f, 0.65f, 1f);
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
                Rotation = rotation,
                LineThickness = lineThickness,
                PolygonSides = polygonSides,
                FontSize = fontSize,
                Order = Scene.GetNextOrder()
            };
            if (shape != SceneShapeKind.Empty)
            {
                sceneObject.AddComponent(SceneComponentKind.Renderer);
            }

            Scene.Objects.Add(sceneObject);
            SelectObject(sceneObject.Id);
            SetStatus(Loc.F("Created {0}", sceneObject.Name));
            return sceneObject;
        }

        /// <summary>Creates an object using a custom base name for the unique display name.</summary>
        public SceneObject CreateObjectNamed(SceneShapeKind shape, string baseName, Vector2F? position = null)
        {
            SceneObject created = CreateObject(shape, position);
            if (created != null && !string.IsNullOrWhiteSpace(baseName))
            {
                created.Name = MakeUniqueName(baseName);
                SetStatus(Loc.F("Created {0}", created.Name));
            }

            return created;
        }

        /// <summary>
        ///     Creates a new object parented under the supplied scene object. When no world position
        ///     is specified the child is placed at the parent's world position (local zero).
        /// </summary>
        public SceneObject CreateChildObject(SceneObject parent, SceneShapeKind shape, string baseName = "Child",
            Vector2F? worldPosition = null)
        {
            if (IsPlaying || parent == null || Scene.FindObject(parent.Id) == null)
            {
                return null;
            }

            Vector2F parentWorldPosition = SceneHierarchy.GetWorldPosition(Scene, parent);
            Vector2F spawnPosition = worldPosition ?? parentWorldPosition;
            SceneObject created = CreateObject(shape, spawnPosition);
            if (created == null)
            {
                return null;
            }

            Vector2F actualSpawn = SceneHierarchy.GetWorldPosition(Scene, created);
            SceneWorldTransform parentTransform = SceneHierarchy.Resolve(Scene, parent);
            created.ParentId = parent.Id;
            created.Position = parentTransform.InverseTransformPoint(actualSpawn);
            created.Rotation = 0f;
            created.Scale = new Vector2F(1f, 1f);
            if (!string.IsNullOrWhiteSpace(baseName))
            {
                created.Name = MakeUniqueName(baseName);
                SetStatus(Loc.F("Created {0}", created.Name));
            }

            return created;
        }

        /// <summary>
        ///     Parents or unparents an object while preserving its world transform by default.
        ///     Invalid parents (missing, self or descendants) are rejected.
        /// </summary>
        public bool SetParent(SceneObject child, SceneObject parent, bool keepWorldTransform = true)
        {
            if (IsPlaying || child == null)
            {
                return false;
            }

            if (!SceneHierarchy.CanSetParent(Scene, child, parent))
            {
                SetStatus(Loc.T("Cannot parent an object to itself or one of its children."));
                return false;
            }

            int parentId = parent != null ? parent.Id : 0;
            if (child.ParentId == parentId)
            {
                return false;
            }

            BeforeChange();
            bool changed = SceneHierarchy.SetParent(Scene, child, parent, keepWorldTransform);
            if (changed)
            {
                SetStatus(parent != null
                    ? Loc.F("Parented {0} to {1}.", child.Name, parent.Name)
                    : Loc.F("Unparented {0}.", child.Name));
            }

            return changed;
        }

        /// <summary>
        ///     Duplicates the selected object.
        /// </summary>
        public SceneObject DuplicateSelected()
        {
            if (IsPlaying || _selectedObjectIds.Count == 0)
            {
                return null;
            }

            List<SceneObject> targets = new List<SceneObject>();
            GetSelectedObjects(targets);
            if (targets.Count == 0)
            {
                return null;
            }

            HashSet<int> copyIds = new HashSet<int>();
            for (int i = 0; i < targets.Count; i++)
            {
                List<SceneObject> subtree = SceneHierarchy.CollectSubtree(Scene, targets[i], true);
                for (int s = 0; s < subtree.Count; s++)
                {
                    copyIds.Add(subtree[s].Id);
                }
            }

            List<SceneObject> sources = new List<SceneObject>();
            for (int i = 0; i < Scene.Objects.Count; i++)
            {
                SceneObject candidate = Scene.Objects[i];
                if (candidate != null && copyIds.Contains(candidate.Id))
                {
                    sources.Add(candidate);
                }
            }

            BeforeChange();
            _selectedObjectIds.Clear();
            Dictionary<int, int> idMap = new Dictionary<int, int>();
            List<SceneObject> copies = new List<SceneObject>(sources.Count);
            int order = Scene.GetNextOrder();
            for (int i = 0; i < sources.Count; i++)
            {
                SceneObject source = sources[i];
                SceneObject copy = source.Clone();
                copy.Id = Scene.NextId++;
                idMap[source.Id] = copy.Id;
                copy.Name = MakeUniqueName(CopyBaseName(source.Name));
                copy.Order = order++;
                Scene.Objects.Add(copy);
                copies.Add(copy);
            }

            for (int i = 0; i < copies.Count; i++)
            {
                SceneObject source = sources[i];
                SceneObject copy = copies[i];
                if (source.ParentId > 0 && idMap.TryGetValue(source.ParentId, out int mappedParent))
                {
                    copy.ParentId = mappedParent;
                }
                else if (source.ParentId > 0 && Scene.FindObject(source.ParentId) != null)
                {
                    copy.ParentId = source.ParentId;
                }
                else
                {
                    copy.ParentId = 0;
                }

                bool topLevelCopy = copy.ParentId == 0 || !copyIds.Contains(source.ParentId);
                if (topLevelCopy)
                {
                    SceneWorldTransform world = SceneHierarchy.Resolve(Scene, copy);
                    SceneHierarchy.SetWorldTransform(Scene, copy,
                        new Vector2F(world.Position.X + 16f, world.Position.Y + 16f),
                        world.Rotation, world.Scale);
                }

                _selectedObjectIds.Add(copy.Id);
            }

            SceneObject firstCopy = copies.Count > 0 ? copies[0] : null;
            if (firstCopy == null)
            {
                return null;
            }

            SelectedObjectId = firstCopy.Id;
            SetStatus(targets.Count == 1
                ? Loc.F("Duplicated {0}", targets[0].Name)
                : Loc.F("Duplicated {0} objects", targets.Count));
            return firstCopy;
        }

        /// <summary>
        ///     Copies the selected object to the internal clipboard.
        /// </summary>
        public bool CopySelected()
        {
            if (IsPlaying || _selectedObjectIds.Count == 0)
            {
                return false;
            }

            List<SceneObject> targets = new List<SceneObject>();
            GetSelectedObjects(targets);
            if (targets.Count == 0)
            {
                return false;
            }

            HashSet<int> copyIds = new HashSet<int>();
            for (int i = 0; i < targets.Count; i++)
            {
                List<SceneObject> subtree = SceneHierarchy.CollectSubtree(Scene, targets[i], true);
                for (int s = 0; s < subtree.Count; s++)
                {
                    copyIds.Add(subtree[s].Id);
                }
            }

            List<SceneObject> sources = new List<SceneObject>();
            for (int i = 0; i < Scene.Objects.Count; i++)
            {
                SceneObject candidate = Scene.Objects[i];
                if (candidate != null && copyIds.Contains(candidate.Id))
                {
                    sources.Add(candidate);
                }
            }

            _clipboard = sources[0].Clone();
            _clipboardBatch.Clear();
            for (int i = 0; i < sources.Count; i++)
            {
                _clipboardBatch.Add(sources[i].Clone());
            }

            SetStatus(targets.Count == 1
                ? Loc.F("Copied {0}", targets[0].Name)
                : Loc.F("Copied {0} objects", targets.Count));
            return true;
        }

        /// <summary>
        ///     Pastes the clipboard object into the scene.
        /// </summary>
        public SceneObject Paste() => PasteFromClipboard(null);

        /// <summary>Pastes the clipboard object at the current view center.</summary>
        public SceneObject PasteAtViewCenter() => PasteFromClipboard(ViewCenter);

        /// <summary>Pastes the clipboard object centered at the supplied world position.</summary>
        public SceneObject PasteAt(Vector2F position) => PasteFromClipboard(position);

        /// <summary>
        /// Pastes the from clipboard using the specified target center
        /// </summary>
        /// <param name="targetCenter">The target center</param>
        /// <returns>The scene object</returns>
        private SceneObject PasteFromClipboard(Vector2F? targetCenter)
        {
            if (IsPlaying || _clipboardBatch.Count == 0)
            {
                return null;
            }

            BeforeChange();
            List<SceneObject> copies = new List<SceneObject>(_clipboardBatch.Count);
            Dictionary<int, int> idMap = new Dictionary<int, int>();
            int order = Scene.GetNextOrder();
            for (int i = 0; i < _clipboardBatch.Count; i++)
            {
                SceneObject source = _clipboardBatch[i];
                SceneObject copy = source.Clone();
                copy.Id = Scene.NextId++;
                idMap[source.Id] = copy.Id;
                copy.Name = MakeUniqueName(CopyBaseName(source.Name));
                copy.Order = order++;
                Scene.Objects.Add(copy);
                copies.Add(copy);
            }

            Vector2F? firstRootWorld = null;
            for (int i = 0; i < copies.Count; i++)
            {
                SceneObject source = _clipboardBatch[i];
                SceneObject copy = copies[i];
                if (source.ParentId > 0 && idMap.TryGetValue(source.ParentId, out int mappedParent))
                {
                    copy.ParentId = mappedParent;
                }
                else if (source.ParentId > 0 && Scene.FindObject(source.ParentId) != null)
                {
                    copy.ParentId = source.ParentId;
                }
                else
                {
                    copy.ParentId = 0;
                }

                bool topLevel = copy.ParentId == 0 || !idMap.ContainsValue(copy.ParentId);
                if (topLevel)
                {
                    SceneWorldTransform world = SceneHierarchy.Resolve(Scene, copy);
                    if (!firstRootWorld.HasValue)
                    {
                        firstRootWorld = world.Position;
                    }

                    Vector2F position = targetCenter.HasValue
                        ? new Vector2F(
                            targetCenter.Value.X + (world.Position.X - firstRootWorld.Value.X),
                            targetCenter.Value.Y + (world.Position.Y - firstRootWorld.Value.Y))
                        : new Vector2F(world.Position.X + 16f, world.Position.Y + 16f);
                    if (SnapEnabled)
                    {
                        position = SnapPoint(position);
                    }

                    SceneHierarchy.SetWorldTransform(Scene, copy, position, world.Rotation, world.Scale);
                }
            }

            _clipboardBatch.Clear();
            for (int i = 0; i < copies.Count; i++)
            {
                _clipboardBatch.Add(copies[i].Clone());
            }

            _clipboard = copies[0].Clone();
            DeselectAll();
            for (int i = 0; i < copies.Count; i++)
            {
                _selectedObjectIds.Add(copies[i].Id);
            }

            SelectedObjectId = copies[0].Id;
            SetStatus(copies.Count == 1
                ? Loc.F("Pasted {0}", copies[0].Name)
                : Loc.F("Pasted {0} objects", copies.Count));
            return copies[0];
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
            if (IsPlaying || _selectedObjectIds.Count == 0)
            {
                return false;
            }

            List<SceneObject> targets = new List<SceneObject>();
            GetSelectedObjects(targets);
            targets.RemoveAll(target => IsLockedOrHasLockedAncestor(target));
            if (targets.Count == 0)
            {
                return false;
            }

            BeforeChange();
            HashSet<int> removeIds = new HashSet<int>();
            List<SceneObject> removalOrder = new List<SceneObject>();
            for (int t = 0; t < targets.Count; t++)
            {
                List<SceneObject> subtree = SceneHierarchy.CollectSubtree(Scene, targets[t], true);
                for (int s = 0; s < subtree.Count; s++)
                {
                    if (IsLockedOrHasLockedAncestor(subtree[s]))
                    {
                        continue;
                    }

                    if (removeIds.Add(subtree[s].Id))
                    {
                        removalOrder.Add(subtree[s]);
                    }
                }
            }

            if (removalOrder.Count == 0)
            {
                return false;
            }

            for (int r = 0; r < removalOrder.Count; r++)
            {
                SceneObject target = removalOrder[r];
                Scene.Objects.Remove(target);
                for (int i = Scene.Joints.Count - 1; i >= 0; i--)
                {
                    SceneJoint joint = Scene.Joints[i];
                    if (removeIds.Contains(joint.BodyAId) || removeIds.Contains(joint.BodyBId))
                    {
                        Scene.Joints.RemoveAt(i);
                    }
                }
            }

            DeselectAll();
            SetStatus(targets.Count == 1
                ? Loc.F("Deleted {0}", targets[0].Name)
                : Loc.F("Deleted {0} objects", targets.Count));
            return true;
        }

        /// <summary>
        ///     Adds a physics joint between two physics-enabled objects.
        /// </summary>
        public SceneJoint AddJoint(SceneJointKind kind, int bodyAId, int bodyBId)
        {
            if (IsPlaying || bodyAId == bodyBId)
            {
                return null;
            }

            SceneObject bodyA = Scene.FindObject(bodyAId);
            SceneObject bodyB = Scene.FindObject(bodyBId);
            if (bodyA == null || bodyB == null || !bodyA.PhysicsEnabled || !bodyB.PhysicsEnabled)
            {
                SetStatus(Loc.T("Joint requires two physics-enabled objects"));
                return null;
            }

            BeforeChange();
            string baseName = kind switch
            {
                SceneJointKind.Revolute => "Revolute Joint",
                SceneJointKind.Weld => "Weld Joint",
                _ => "Distance Joint"
            };
            SceneJoint joint = new SceneJoint
            {
                Id = Scene.NextJointId++,
                Name = MakeUniqueJointName(baseName),
                Kind = kind,
                BodyAId = bodyAId,
                BodyBId = bodyBId,
                Enabled = true,
                CollideConnected = false,
                AnchorA = new Vector2F(0f, 0f),
                AnchorB = new Vector2F(0f, 0f),
                Frequency = 0f,
                DampingRatio = 0.2f,
                MotorEnabled = false,
                MotorSpeed = 90f,
                MaxMotorTorque = 50f
            };
            Scene.Joints.Add(joint);
            SetStatus(Loc.F("Created {0}", joint.Name));
            return joint;
        }

        /// <summary>
        ///     Deletes a physics joint by identifier.
        /// </summary>
        public bool DeleteJoint(int jointId)
        {
            if (IsPlaying)
            {
                return false;
            }

            SceneJoint joint = Scene.FindJoint(jointId);
            if (joint == null)
            {
                return false;
            }

            BeforeChange();
            Scene.Joints.Remove(joint);
            SetStatus(Loc.F("Deleted {0}", joint.Name));
            return true;
        }

        /// <summary>
        ///     Creates a new animation clip, optionally assigning it to an object.
        /// </summary>
        public SceneAnimationClip AddAnimationClip(SceneObject owner)
        {
            if (IsPlaying)
            {
                return null;
            }

            BeforeChange();
            string baseName = owner != null ? $"{owner.Name} Clip" : "Animation Clip";
            SceneAnimationClip clip = new SceneAnimationClip
            {
                Id = Scene.NextAnimationClipId++,
                Name = MakeUniqueClipName(Scene.AnimationClips, baseName),
                Frames = new List<int> {0, 1},
                FramesPerSecond = 8f,
                Loop = true,
                Events = new List<SceneAnimationEvent>()
            };
            Scene.AnimationClips.Add(clip);
            if (owner != null)
            {
                owner.AddComponent(SceneComponentKind.Animator);
                owner.AnimationClipId = clip.Id;
                owner.AnimationAutoPlay = true;
            }

            SetStatus(Loc.F("Created {0}", clip.Name));
            return clip;
        }

        /// <summary>
        ///     Deletes an animation clip and clears references to it.
        /// </summary>
        public bool DeleteAnimationClip(int clipId)
        {
            if (IsPlaying)
            {
                return false;
            }

            SceneAnimationClip clip = Scene.FindAnimationClip(clipId);
            if (clip == null)
            {
                return false;
            }

            BeforeChange();
            Scene.AnimationClips.Remove(clip);
            for (int i = 0; i < Scene.Objects.Count; i++)
            {
                if (Scene.Objects[i].AnimationClipId == clipId)
                {
                    Scene.Objects[i].AnimationClipId = 0;
                }
            }

            SetStatus(Loc.F("Deleted {0}", clip.Name));
            return true;
        }

        /// <summary>
        ///     Attaches an optional component to an object, initializing its default state.
        /// </summary>
        public bool AddComponent(SceneObject owner, SceneComponentKind kind)
        {
            if (IsPlaying || owner == null || owner.HasComponent(kind))
            {
                return false;
            }

            BeforeChange();
            AttachComponentState(owner, kind);
            owner.AddComponent(kind);
            SetStatus(Loc.F("Added {0}", ComponentDisplayName(kind)));
            return true;
        }

        /// <summary>
        ///     Removes an optional component from an object and clears its active configuration.
        /// </summary>
        public bool RemoveComponent(SceneObject owner, SceneComponentKind kind)
        {
            if (IsPlaying || owner == null || !owner.HasComponent(kind))
            {
                return false;
            }

            BeforeChange();
            DetachComponentState(owner, kind);
            owner.RemoveComponent(kind);
            SetStatus(Loc.F("Removed {0}", ComponentDisplayName(kind)));
            return true;
        }

        /// <summary>
        ///     Attaches a user-defined custom component with any name to the selected object.
        ///     Returns null while playing, when the name is empty or when it duplicates an attached component.
        /// </summary>
        public SceneCustomComponent AddCustomComponent(SceneObject owner, string name)
        {
            if (IsPlaying || owner == null)
            {
                return null;
            }

            string normalized = SceneCustomComponent.NormalizeName(name);
            if (normalized.Length == 0)
            {
                SetStatus(Loc.T("Component name is required."));
                return null;
            }

            if (owner.HasCustomComponent(normalized))
            {
                SetStatus(Loc.F("A custom component named '{0}' already exists on this object.", normalized));
                return null;
            }

            BeforeChange();
            SceneCustomComponent component = owner.AddCustomComponent(normalized);
            if (component == null)
            {
                return null;
            }

            SetStatus(Loc.F("Added custom component {0}", component.Name));
            return component;
        }

        /// <summary>
        ///     Removes a user-defined custom component from an object, preserving undo history.
        /// </summary>
        public bool RemoveCustomComponent(SceneObject owner, SceneCustomComponent component)
        {
            if (IsPlaying || owner == null || component == null || !owner.HasCustomComponent(component))
            {
                return false;
            }

            string name = component.Name;
            BeforeChange();
            owner.RemoveCustomComponent(component);
            SetStatus(Loc.F("Removed custom component {0}", name));
            return true;
        }

        /// <summary>
        ///     Renames a user-defined custom component while keeping names unique per object.
        /// </summary>
        public bool RenameCustomComponent(SceneObject owner, SceneCustomComponent component, string name)
        {
            if (IsPlaying || owner == null || component == null || !owner.HasCustomComponent(component))
            {
                return false;
            }

            string normalized = SceneCustomComponent.NormalizeName(name);
            if (normalized.Length == 0 || string.Equals(component.Name, normalized, StringComparison.Ordinal))
            {
                return false;
            }

            SceneCustomComponent existing = owner.FindCustomComponent(normalized);
            if (existing != null && !ReferenceEquals(existing, component))
            {
                SetStatus(Loc.F("A custom component named '{0}' already exists on this object.", normalized));
                return false;
            }

            BeforeChange();
            component.Name = normalized;
            SetStatus(Loc.F("Renamed custom component to {0}", normalized));
            return true;
        }

        /// <summary>
        ///     Adds a named string property to an attached custom component.
        /// </summary>
        public bool AddCustomComponentProperty(SceneObject owner, SceneCustomComponent component, string propertyName,
            string value = "")
        {
            if (IsPlaying || owner == null || component == null || !owner.HasCustomComponent(component))
            {
                return false;
            }

            string normalized = SceneCustomComponent.NormalizePropertyName(propertyName);
            if (normalized.Length == 0 || component.HasProperty(normalized))
            {
                return false;
            }

            BeforeChange();
            component.SetProperty(normalized, value ?? string.Empty);
            SetStatus(Loc.F("Added property {0}", normalized));
            return true;
        }

        /// <summary>
        ///     Updates the value of an existing custom component property.
        /// </summary>
        public bool SetCustomComponentProperty(SceneObject owner, SceneCustomComponent component, string propertyName,
            string value)
        {
            if (IsPlaying || owner == null || component == null || !owner.HasCustomComponent(component) ||
                !component.HasProperty(propertyName))
            {
                return false;
            }

            SceneCustomComponentProperty property = component.FindProperty(propertyName);
            string updated = value ?? string.Empty;
            if (property == null || string.Equals(property.Value ?? string.Empty, updated, StringComparison.Ordinal))
            {
                return false;
            }

            BeforeChange();
            component.SetProperty(property.Name, updated);
            return true;
        }

        /// <summary>
        ///     Removes a property from an attached custom component.
        /// </summary>
        public bool RemoveCustomComponentProperty(SceneObject owner, SceneCustomComponent component, string propertyName)
        {
            if (IsPlaying || owner == null || component == null || !owner.HasCustomComponent(component))
            {
                return false;
            }

            SceneCustomComponentProperty property = component.FindProperty(propertyName);
            if (property == null)
            {
                return false;
            }

            string name = property.Name;
            BeforeChange();
            component.RemoveProperty(name);
            SetStatus(Loc.F("Removed property {0}", name));
            return true;
        }

        /// <summary>
        /// Components the display name using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The string</returns>
        private static string ComponentDisplayName(SceneComponentKind kind)
        {
            switch (kind)
            {
                case SceneComponentKind.Renderer:
                    return Loc.T("Renderer");
                case SceneComponentKind.Physics2D:
                    return Loc.T("Physics 2D");
                case SceneComponentKind.Animator:
                    return Loc.T("Animator");
                case SceneComponentKind.AudioSource:
                    return Loc.T("Audio Source");
                case SceneComponentKind.GameplayBehavior:
                    return Loc.T("Gameplay Behaviors");
                case SceneComponentKind.NodeScript:
                    return Loc.T("Node Script");
                default:
                    return kind.ToString();
            }
        }

        /// <summary>
        /// Attaches the component state using the specified owner
        /// </summary>
        /// <param name="owner">The owner</param>
        /// <param name="kind">The kind</param>
        private static void AttachComponentState(SceneObject owner, SceneComponentKind kind)
        {
            switch (kind)
            {
                case SceneComponentKind.Renderer:
                    if (owner.Shape == SceneShapeKind.Empty)
                    {
                        owner.Shape = SceneShapeKind.Rectangle;
                    }

                    owner.Visible = true;
                    break;
                case SceneComponentKind.Physics2D:
                    owner.PhysicsEnabled = true;
                    break;
                case SceneComponentKind.Animator:
                    owner.AnimationAutoPlay = true;
                    break;
                case SceneComponentKind.AudioSource:
                    owner.AudioEnabled = true;
                    break;
                case SceneComponentKind.GameplayBehavior:
                    if (owner.Behaviors == null)
                    {
                        owner.Behaviors = new List<SceneBehavior>();
                    }

                    break;
                case SceneComponentKind.NodeScript:
                    if (owner.NodeGraph == null)
                    {
                        SceneNodeGraph graph = SceneNodeGraph.CreateStarterGraph();
                        graph.Name = owner.Name + " Nodes";
                        owner.NodeGraph = graph;
                    }

                    break;
            }
        }

        /// <summary>
        /// Detaches the component state using the specified owner
        /// </summary>
        /// <param name="owner">The owner</param>
        /// <param name="kind">The kind</param>
        private static void DetachComponentState(SceneObject owner, SceneComponentKind kind)
        {
            switch (kind)
            {
                case SceneComponentKind.Renderer:
                    owner.Shape = SceneShapeKind.Empty;
                    owner.TexturePath = string.Empty;
                    owner.SpriteColumns = 1;
                    owner.SpriteRows = 1;
                    owner.SpriteFrame = 0;
                    owner.FlipX = false;
                    owner.FlipY = false;
                    break;
                case SceneComponentKind.Physics2D:
                    owner.PhysicsEnabled = false;
                    break;
                case SceneComponentKind.Animator:
                    owner.AnimationClipId = 0;
                    owner.AnimationAutoPlay = false;
                    break;
                case SceneComponentKind.AudioSource:
                    owner.AudioClipId = 0;
                    owner.AudioEnabled = false;
                    owner.AudioPlayOnStart = false;
                    break;
                case SceneComponentKind.GameplayBehavior:
                    if (owner.Behaviors != null)
                    {
                        owner.Behaviors.Clear();
                    }

                    break;
                case SceneComponentKind.NodeScript:
                    owner.NodeGraph = null;
                    break;
            }
        }

        /// <summary>
        ///     Adds a built-in gameplay behavior component to an object.
        /// </summary>
        public SceneBehavior AddBehavior(SceneObject owner, SceneBehaviorKind kind)
        {
            if (IsPlaying || owner == null)
            {
                return null;
            }

            BeforeChange();
            if (owner.Behaviors == null)
            {
                owner.Behaviors = new List<SceneBehavior>();
            }

            owner.AddComponent(SceneComponentKind.GameplayBehavior);
            SceneBehavior behavior = new SceneBehavior
            {
                Name = MakeUniqueBehaviorName(owner, kind.ToString()),
                Kind = kind,
                Enabled = true,
                Speed = kind == SceneBehaviorKind.PlayerController || kind == SceneBehaviorKind.Patrol
                    ? 150f
                    : kind == SceneBehaviorKind.FollowTarget
                        ? 120f
                        : 90f,
                JumpSpeed = 420f,
                Range = kind == SceneBehaviorKind.Patrol ? 120f : 80f,
                Frequency = 1f
            };
            owner.Behaviors.Add(behavior);
            SetStatus(Loc.F("Added {0}", behavior.Name));
            return behavior;
        }

        /// <summary>
        ///     Deletes a gameplay behavior component from an object by index.
        /// </summary>
        public bool DeleteBehavior(SceneObject owner, int index)
        {
            if (IsPlaying || owner == null || owner.Behaviors == null || index < 0 || index >= owner.Behaviors.Count)
            {
                return false;
            }

            BeforeChange();
            SceneBehavior removed = owner.Behaviors[index];
            owner.Behaviors.RemoveAt(index);
            SetStatus(Loc.F("Removed {0}", removed.Name));
            return true;
        }

        /// <summary>
        /// Makes the unique behavior name using the specified owner
        /// </summary>
        /// <param name="owner">The owner</param>
        /// <param name="baseName">The base name</param>
        /// <returns>The string</returns>
        private static string MakeUniqueBehaviorName(SceneObject owner, string baseName)
        {
            if (owner.Behaviors == null || owner.Behaviors.Count == 0)
            {
                return baseName;
            }

            string candidate = baseName;
            int suffix = 1;
            while (true)
            {
                bool exists = false;
                for (int i = 0; i < owner.Behaviors.Count; i++)
                {
                    if (string.Equals(owner.Behaviors[i].Name, candidate, StringComparison.Ordinal))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    return candidate;
                }

                candidate = $"{baseName} ({suffix++})";
            }
        }

        /// <summary>
        ///     Creates a new audio clip definition, optionally assigning it to an object.
        /// </summary>
        public SceneAudioClip AddAudioClip(SceneObject owner)
        {
            if (IsPlaying)
            {
                return null;
            }

            BeforeChange();
            string baseName = owner != null ? $"{owner.Name} Sound" : "Audio Clip";
            SceneAudioClip clip = new SceneAudioClip
            {
                Id = Scene.NextAudioClipId++,
                Name = MakeUniqueAudioClipName(baseName),
                Resource = "Audio/Engine_jump.wav",
                Bus = AudioBus.Effects,
                Loop = false,
                BaseVolume = 0.8f,
                CooldownSeconds = 0.05f,
                MaxInstances = 2,
                Priority = 1
            };
            Scene.AudioClips.Add(clip);
            if (owner != null)
            {
                owner.AddComponent(SceneComponentKind.AudioSource);
                owner.AudioClipId = clip.Id;
                owner.AudioEnabled = true;
            }

            SetStatus(Loc.F("Created {0}", clip.Name));
            return clip;
        }

        /// <summary>
        ///     Deletes an audio clip definition and clears references to it.
        /// </summary>
        public bool DeleteAudioClip(int clipId)
        {
            if (IsPlaying)
            {
                return false;
            }

            SceneAudioClip clip = Scene.FindAudioClip(clipId);
            if (clip == null)
            {
                return false;
            }

            BeforeChange();
            Scene.AudioClips.Remove(clip);
            for (int i = 0; i < Scene.Objects.Count; i++)
            {
                if (Scene.Objects[i].AudioClipId == clipId)
                {
                    Scene.Objects[i].AudioClipId = 0;
                }
            }

            for (int i = 0; i < Scene.AnimationClips.Count; i++)
            {
                SceneAnimationClip animationClip = Scene.AnimationClips[i];
                for (int j = 0; j < animationClip.Events.Count; j++)
                {
                    if (animationClip.Events[j].AudioClipId == clipId)
                    {
                        animationClip.Events[j].AudioClipId = 0;
                    }
                }
            }

            SetStatus(Loc.F("Deleted {0}", clip.Name));
            return true;
        }

        /// <summary>
        ///     Creates the node-script graph for an object when absent and returns it.
        /// </summary>
        public SceneNodeGraph EnsureNodeGraph(SceneObject owner)
        {
            if (owner == null)
            {
                return null;
            }

            if (owner.NodeGraph != null)
            {
                if (!owner.HasComponent(SceneComponentKind.NodeScript))
                {
                    BeforeChange();
                    owner.AddComponent(SceneComponentKind.NodeScript);
                }

                return owner.NodeGraph;
            }

            if (IsPlaying)
            {
                return null;
            }

            BeforeChange();
            SceneNodeGraph graph = SceneNodeGraph.CreateStarterGraph();
            graph.Name = owner.Name + " Nodes";
            owner.NodeGraph = graph;
            owner.AddComponent(SceneComponentKind.NodeScript);
            SetStatus(Loc.F("Created node script for {0}", owner.Name));
            return owner.NodeGraph;
        }

        /// <summary>
        ///     Adds a node to the object's existing graph and returns it, or null when absent or playing.
        /// </summary>
        public SceneGraphNode AddGraphNode(SceneObject owner, SceneNodeKind kind)
        {
            if (owner == null || owner.NodeGraph == null || IsPlaying)
            {
                return null;
            }

            BeforeChange();
            SceneGraphNode node = owner.NodeGraph.AddNode(kind, owner.NodeGraph.FindFreeNodePosition());
            SetStatus(Loc.F("Added {0} node #{1} to {2}", node.Kind, node.Id, owner.Name));
            return node;
        }

        /// <summary>
        ///     Removes a node and its wires from the object's graph.
        /// </summary>
        public bool RemoveGraphNode(SceneObject owner, int nodeId)
        {
            if (owner == null || owner.NodeGraph == null || IsPlaying)
            {
                return false;
            }

            if (owner.NodeGraph.FindNode(nodeId) == null)
            {
                return false;
            }

            BeforeChange();
            bool removed = owner.NodeGraph.RemoveNode(nodeId);
            if (removed)
            {
                SetStatus(Loc.F("Removed node #{0} from {1}", nodeId, owner.Name));
            }

            return removed;
        }

        /// <summary>
        ///     Connects an output pin to an input pin in the object's graph after validation.
        /// </summary>
        public SceneGraphLink ConnectGraphNodes(SceneObject owner, int fromNodeId, int fromPin, int toNodeId, int toPin,
            out string error)
        {
            error = string.Empty;
            if (owner == null || owner.NodeGraph == null)
            {
                error = "No node graph on the selected object.";
                return null;
            }

            if (IsPlaying)
            {
                error = "Stop play mode to edit node graphs.";
                return null;
            }

            if (!owner.NodeGraph.CanConnect(fromNodeId, fromPin, toNodeId, toPin, out error))
            {
                return null;
            }

            BeforeChange();
            SceneGraphLink link = owner.NodeGraph.Connect(fromNodeId, fromPin, toNodeId, toPin);
            if (link == null)
            {
                error = "Could not connect the nodes.";
                return null;
            }

            SetStatus(Loc.F("Connected node #{0}:{1} -> #{2}:{3}", fromNodeId, fromPin, toNodeId, toPin));
            return link;
        }

        /// <summary>
        ///     Removes a wire from the object's graph.
        /// </summary>
        public bool RemoveGraphLink(SceneObject owner, int linkId)
        {
            if (owner == null || owner.NodeGraph == null || IsPlaying)
            {
                return false;
            }

            if (owner.NodeGraph.FindLink(linkId) == null)
            {
                return false;
            }

            BeforeChange();
            bool removed = owner.NodeGraph.RemoveLink(linkId);
            if (removed)
            {
                SetStatus(Loc.F("Removed link #{0}", linkId));
            }

            return removed;
        }

        /// <summary>
        ///     Removes the node-script graph from an object.
        /// </summary>
        public bool DeleteNodeGraph(SceneObject owner)
        {
            if (owner == null || IsPlaying || (owner.NodeGraph == null && !owner.HasComponent(SceneComponentKind.NodeScript)))
            {
                return false;
            }

            BeforeChange();
            bool hadGraph = owner.NodeGraph != null;
            owner.NodeGraph = null;
            owner.RemoveComponent(SceneComponentKind.NodeScript);
            SetStatus(Loc.F("Removed node script from {0}", owner.Name));
            return hadGraph;
        }

        /// <summary>
        ///     Moves the selected object by a delta.
        /// </summary>
        public bool NudgeSelected(Vector2F delta)
        {
            if (IsPlaying || _selectedObjectIds.Count == 0)
            {
                return false;
            }

            List<SceneObject> targets = new List<SceneObject>();
            GetSelectedObjects(targets);
            bool anyMovable = false;
            for (int i = 0; i < targets.Count; i++)
            {
                if (!targets[i].Locked)
                {
                    anyMovable = true;
                    break;
                }
            }

            if (!anyMovable)
            {
                return false;
            }

            BeforeChange();
            for (int i = 0; i < targets.Count; i++)
            {
                SceneObject target = targets[i];
                if (target.Locked || HasSelectedAncestor(target))
                {
                    continue;
                }

                Vector2F localDelta = SceneHierarchy.WorldDeltaToLocalDelta(Scene, target, delta);
                target.Position = new Vector2F(target.Position.X + localDelta.X, target.Position.Y + localDelta.Y);
            }

            return true;
        }

        /// <summary>
        ///     Changes the render order of every selected object.
        /// </summary>
        public void MoveSelectedOrder(int delta)
        {
            if (IsPlaying || _selectedObjectIds.Count == 0)
            {
                return;
            }

            List<SceneObject> targets = new List<SceneObject>();
            GetSelectedObjects(targets);
            targets.RemoveAll(target => IsLockedOrHasLockedAncestor(target));
            if (targets.Count == 0)
            {
                return;
            }

            BeforeChange();
            for (int i = 0; i < targets.Count; i++)
            {
                targets[i].Order += delta;
            }

            SetStatus(Loc.F("Order {0}", targets[0].Order));
        }

        /// <summary>
        ///     Advances the play preview and keeps the view locked to the selection when enabled.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (ViewLockedToSelected)
            {
                SceneObject selected = GetSelectedObject();
                if (selected != null)
                {
                    ViewCenter = SceneHierarchy.GetWorldPosition(Scene, selected);
                }
            }

            if (!IsPlaying || IsPaused || RuntimeScene == null)
            {
                return;
            }

            float step = Math.Clamp(deltaTime, 0f, 0.05f);
            if (step <= 0f)
            {
                return;
            }

            EnsureRuntime();
            long startTimestamp = Stopwatch.GetTimestamp();
            _runtime.Step(step);
            double simulationMs = (Stopwatch.GetTimestamp() - startTimestamp) * 1000.0 / Stopwatch.Frequency;
            Metrics.Capture(_runtime, deltaTime, simulationMs);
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
                SetStatus(Loc.T("Playing"));
                return;
            }

            RuntimeScene = Scene.Clone();
            _runtime = new SceneRuntime(RuntimeScene);
            _runtime.Input.Set(_gameplayInput);
            Metrics.BeginSession();
            LogRuntimeModules(_runtime);
            RuntimeTime = 0f;
            IsPlaying = true;
            IsPaused = false;
            SetStatus(Loc.T("Playing"));
        }

        /// <summary>
        /// Logs the runtime modules using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        private static void LogRuntimeModules(SceneRuntime runtime)
        {
            string missing = string.Empty;
            if (EngineModuleStatus.VerifyModulesPresent(runtime, out missing))
            {
                EngineDiagnostics.Info("Runtime", "MODULE_RUNTIME_READY", runtime.ModuleStatus().Describe(),
                    "scene=" + runtime.Scene.Name);
            }
            else
            {
                EngineDiagnostics.Warning("Runtime", "MODULE_RUNTIME_INCOMPLETE",
                    "Missing runtime modules: " + missing + ".", "scene=" + runtime.Scene.Name);
            }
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
                SetStatus(Loc.T("Paused"));
                return;
            }

            IsPaused = !IsPaused;
            SetStatus(IsPaused ? Loc.T("Paused") : Loc.T("Playing"));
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

            EnsureRuntime();
            const float step = 1f / 60f;
            long startTimestamp = Stopwatch.GetTimestamp();
            _runtime.Step(step);
            double simulationMs = (Stopwatch.GetTimestamp() - startTimestamp) * 1000.0 / Stopwatch.Frequency;
            Metrics.Capture(_runtime, step, simulationMs);
            RuntimeTime += step;
            IsPaused = true;
            SetStatus(Loc.T("Stepped"));
        }

        /// <summary>
        ///     Freezes the running scene at its current frame while keeping the runtime snapshot
        ///     and rendered state visible. Pressing Play resumes from the frozen frame; use
        ///     <see cref="ResetPlay" /> or <see cref="Stop" /> to leave play mode entirely.
        /// </summary>
        public void StopAtCurrentFrame()
        {
            if (!IsPlaying)
            {
                SetStatus(Loc.T("Stopped"));
                return;
            }

            IsPaused = true;
            SetStatus(Loc.T("Stopped"));
        }

        /// <summary>
        ///     Stops play mode and discards the runtime snapshot.
        /// </summary>
        public void Stop()
        {
            Metrics.EndSession();
            if (RuntimeScene != null)
            {
                SceneSimulation.Reset(RuntimeScene);
            }

            _runtime?.Dispose();
            _runtime = null;
            IsPlaying = false;
            IsPaused = false;
            RuntimeScene = null;
            RuntimeTime = 0f;
            SetStatus(Loc.T("Stopped"));
        }

        /// <summary>
        ///     Stops play mode, resets the scene to its editor snapshot and leaves the editor ready
        ///     for the next Play without starting it automatically.
        /// </summary>
        public void ResetPlay()
        {
            Stop();
            SceneSimulation.Reset(Scene);
            RuntimeTime = 0f;
            SetStatus(Loc.T("Play mode reset."));
        }

        /// <summary>
        ///     Replaces the scene with a new empty scene.
        /// </summary>
        public void NewScene()
        {
            ReplaceScene(new SceneDocument { Name = "New Scene" });
            SetStatus(Loc.T("New scene"));
        }

        /// <summary>
        ///     Replaces the scene with the supplied document and resets transient editor state.
        /// </summary>
        internal void ReplaceScene(SceneDocument scene)
        {
            Stop();
            Scene = scene ?? new SceneDocument { Name = "New Scene" };
            LastSavedSceneName = string.Empty;
            DeselectAll();
            _undoStack.Clear();
            _redoStack.Clear();
            ResetView();
            FrameSceneRequested = true;
        }

        /// <summary>
        ///     Replaces the scene with a new sample scene.
        /// </summary>
        public void LoadSampleScene()
        {
            if (!EngineBuildInfo.IsDebugBuild)
            {
                SetStatus(Loc.T("Sample scenes are only available in Debug builds."));
                return;
            }

            Stop();
            Scene = CreateInitialScene(true);
            LastSavedSceneName = string.Empty;
            DeselectAll();
            _undoStack.Clear();
            _redoStack.Clear();
            ResetView();
            FrameSceneRequested = true;
            SetStatus(Loc.T("Sample scene loaded"));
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

            SetStatus(saved ? Loc.F("Saved {0}", location) : Loc.F("Save failed: {0}", location));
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
                SetStatus(Loc.F("Load failed: {0}", location));
                return false;
            }

            if (!SceneDocumentCodec.TryDeserialize(json, out SceneDocument loaded))
            {
                SetStatus(Loc.T("Load failed: invalid scene JSON"));
                return false;
            }

            Stop();
            Scene = loaded;
            LastSavedSceneName = Scene.Name;
            DeselectAll();
            _undoStack.Clear();
            _redoStack.Clear();
            ResetView();
            FrameSceneRequested = true;
            SetStatus(Loc.F("Loaded {0}", location));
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

        /// <summary>Renames an object by identifier, recording an undo snapshot.</summary>
        public bool RenameObject(int id, string newName)
        {
            if (IsPlaying)
            {
                return false;
            }

            SceneObject target = Scene.FindObject(id);
            string trimmed = (newName ?? string.Empty).Trim();
            if (target == null || trimmed.Length == 0 || IsLockedOrHasLockedAncestor(target))
            {
                return false;
            }

            if (string.Equals(target.Name, trimmed, StringComparison.Ordinal))
            {
                return true;
            }

            BeforeChange();
            string previous = target.Name;
            target.Name = trimmed;
            SetStatus(Loc.F("Renamed {0} to {1}", previous, trimmed));
            return true;
        }

        /// <summary>Renames the primary selected object.</summary>
        public bool RenameSelected(string newName) => SelectedObjectId != 0 && RenameObject(SelectedObjectId, newName);

        /// <summary>Aligns every selected object to the view center and clears its rotation.</summary>
        public bool AlignSelectedToView()
        {
            if (IsPlaying || _selectedObjectIds.Count == 0)
            {
                return false;
            }

            List<SceneObject> targets = new List<SceneObject>();
            GetSelectedObjects(targets);
            targets.RemoveAll(target => HasSelectedAncestor(target) || IsLockedOrHasLockedAncestor(target));
            if (targets.Count == 0)
            {
                return false;
            }

            BeforeChange();
            for (int i = 0; i < targets.Count; i++)
            {
                SceneWorldTransform world = SceneHierarchy.Resolve(Scene, targets[i]);
                SceneHierarchy.SetWorldTransform(Scene, targets[i], ViewCenter, 0f, world.Scale);
            }

            SetStatus(Loc.T("Aligned selection to view."));
            return true;
        }

        /// <summary>Moves every selected object to the view center without changing rotation.</summary>
        public bool MoveSelectedToView()
        {
            if (IsPlaying || _selectedObjectIds.Count == 0)
            {
                return false;
            }

            List<SceneObject> targets = new List<SceneObject>();
            GetSelectedObjects(targets);
            targets.RemoveAll(target => HasSelectedAncestor(target) || IsLockedOrHasLockedAncestor(target));
            if (targets.Count == 0)
            {
                return false;
            }

            BeforeChange();
            for (int i = 0; i < targets.Count; i++)
            {
                SceneWorldTransform world = SceneHierarchy.Resolve(Scene, targets[i]);
                SceneHierarchy.SetWorldTransform(Scene, targets[i], ViewCenter, world.Rotation, world.Scale);
            }

            SetStatus(Loc.T("Moved selection to view."));
            return true;
        }

        /// <summary>Clears the undo and redo snapshot stacks.</summary>
        public void ClearHistory()
        {
            _undoStack.Clear();
            _redoStack.Clear();
            SetStatus(Loc.T("History cleared."));
        }

        /// <summary>
        ///     Snaps a point to the current snap step.
        /// </summary>
        public Vector2F SnapPoint(Vector2F point)
        {
            float step = SnapSize <= 0.001f ? 1f : SnapSize;
            return new Vector2F(MathF.Round(point.X / step) * step, MathF.Round(point.Y / step) * step);
        }

        /// <summary>
        /// Validates the selection
        /// </summary>
        private void ValidateSelection()
        {
            List<int> stale = null;
            foreach (int id in _selectedObjectIds)
            {
                if (Scene.FindObject(id) == null)
                {
                    if (stale == null)
                    {
                        stale = new List<int>();
                    }

                    stale.Add(id);
                }
            }

            if (stale != null)
            {
                for (int i = 0; i < stale.Count; i++)
                {
                    _selectedObjectIds.Remove(stale[i]);
                }
            }

            if (SelectedObjectId != 0 && !_selectedObjectIds.Contains(SelectedObjectId))
            {
                SelectedObjectId = FirstSelectedId();
            }
            else if (SelectedObjectId == 0 && _selectedObjectIds.Count > 0)
            {
                SelectedObjectId = FirstSelectedId();
            }
        }

        /// <summary>
        /// Firsts the selected id
        /// </summary>
        /// <returns>The first</returns>
        private int FirstSelectedId()
        {
            int first = 0;
            foreach (int id in _selectedObjectIds)
            {
                if (first == 0 || id < first)
                {
                    first = id;
                }
            }

            return first;
        }

        /// <summary>
        /// Ensures the runtime
        /// </summary>
        private void EnsureRuntime()
        {
            if (RuntimeScene == null)
            {
                RuntimeScene = Scene.Clone();
            }

            if (_runtime == null)
            {
                _runtime = new SceneRuntime(RuntimeScene);
                _runtime.Input.Set(_gameplayInput);
                LogRuntimeModules(_runtime);
            }
        }

        /// <summary>
        /// Makes the unique joint name using the specified base name
        /// </summary>
        /// <param name="baseName">The base name</param>
        /// <returns>The string</returns>
        private string MakeUniqueJointName(string baseName)
        {
            if (!JointNameExists(baseName))
            {
                return baseName;
            }

            int suffix = 1;
            while (true)
            {
                string candidate = $"{baseName} ({suffix})";
                if (!JointNameExists(candidate))
                {
                    return candidate;
                }

                suffix++;
            }
        }

        /// <summary>
        /// Joints the name exists using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The bool</returns>
        private bool JointNameExists(string name)
        {
            for (int i = 0; i < Scene.Joints.Count; i++)
            {
                if (string.Equals(Scene.Joints[i].Name, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Makes the unique clip name using the specified clips
        /// </summary>
        /// <param name="clips">The clips</param>
        /// <param name="baseName">The base name</param>
        /// <returns>The string</returns>
        private static string MakeUniqueClipName(List<SceneAnimationClip> clips, string baseName)
        {
            string candidate = baseName;
            int suffix = 1;
            while (true)
            {
                bool exists = false;
                for (int i = 0; i < clips.Count; i++)
                {
                    if (string.Equals(clips[i].Name, candidate, StringComparison.Ordinal))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    return candidate;
                }

                candidate = $"{baseName} ({suffix++})";
            }
        }

        /// <summary>
        /// Makes the unique audio clip name using the specified base name
        /// </summary>
        /// <param name="baseName">The base name</param>
        /// <returns>The string</returns>
        private string MakeUniqueAudioClipName(string baseName)
        {
            string candidate = baseName;
            int suffix = 1;
            while (true)
            {
                bool exists = false;
                for (int i = 0; i < Scene.AudioClips.Count; i++)
                {
                    if (string.Equals(Scene.AudioClips[i].Name, candidate, StringComparison.Ordinal))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    return candidate;
                }

                candidate = $"{baseName} ({suffix++})";
            }
        }

        /// <summary>
        /// Makes the unique name using the specified base name
        /// </summary>
        /// <param name="baseName">The base name</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Names the exists using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The bool</returns>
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

        /// <summary>Returns whether any ancestor of the supplied object is currently selected.</summary>
        /// <summary>Returns whether the object or any ancestor is locked against editing.</summary>
        private bool IsLockedOrHasLockedAncestor(SceneObject sceneObject)
        {
            SceneObject current = sceneObject;
            int depth = 0;
            while (current != null && depth++ < 128)
            {
                if (current.Locked)
                {
                    return true;
                }

                current = SceneHierarchy.GetParent(Scene, current);
            }

            return false;
        }


        /// <summary>
        /// Hases the selected ancestor using the specified scene object
        /// </summary>
        /// <param name="sceneObject">The scene object</param>
        /// <returns>The bool</returns>
        private bool HasSelectedAncestor(SceneObject sceneObject)
        {
            if (sceneObject == null || sceneObject.ParentId <= 0)
            {
                return false;
            }

            HashSet<int> visited = new HashSet<int>();
            int currentId = sceneObject.ParentId;
            while (currentId > 0 && visited.Add(currentId))
            {
                if (_selectedObjectIds.Contains(currentId))
                {
                    return true;
                }

                SceneObject parent = Scene.FindObject(currentId);
                if (parent == null)
                {
                    return false;
                }

                currentId = parent.ParentId;
            }

            return false;
        }

        /// <summary>
        /// Copies the base name using the specified original
        /// </summary>
        /// <param name="original">The original</param>
        /// <returns>The string</returns>
        private static string CopyBaseName(string original)
        {
            int marker = original.IndexOf(" (", StringComparison.Ordinal);
            return marker > 0 ? original.Substring(0, marker) : original;
        }
    }
}
