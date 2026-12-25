using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;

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
        private SceneRuntime _runtime;
        private SceneInputState _gameplayInput;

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
        ///     Tries to get the currently selected object, or null.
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
            Scene.Objects.Add(sceneObject);
            SelectedObjectId = sceneObject.Id;
            SetStatus(Loc.F("Created {0}", sceneObject.Name));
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
            SetStatus(Loc.F("Duplicated {0}", selected.Name));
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
            SetStatus(Loc.F("Copied {0}", selected.Name));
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
            SetStatus(Loc.F("Pasted {0}", copy.Name));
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
            for (int i = Scene.Joints.Count - 1; i >= 0; i--)
            {
                SceneJoint joint = Scene.Joints[i];
                if (joint.BodyAId == selected.Id || joint.BodyBId == selected.Id)
                {
                    Scene.Joints.RemoveAt(i);
                }
            }

            SelectedObjectId = 0;
            SetStatus(Loc.F("Deleted {0}", selected.Name));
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
            if (owner == null || owner.NodeGraph == null || IsPlaying)
            {
                return false;
            }

            BeforeChange();
            owner.NodeGraph = null;
            SetStatus(Loc.F("Removed node script from {0}", owner.Name));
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
            SetStatus(Loc.F("Order {0}", selected.Order));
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

            EnsureRuntime();
            _runtime.Step(step);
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
            RuntimeTime = 0f;
            IsPlaying = true;
            IsPaused = false;
            SetStatus(Loc.T("Playing"));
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
            _runtime.Step(step);
            RuntimeTime += step;
            IsPaused = true;
            SetStatus(Loc.T("Stepped"));
        }

        /// <summary>
        ///     Stops play mode and discards the runtime snapshot.
        /// </summary>
        public void Stop()
        {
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
            SetStatus(Loc.T("New scene"));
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
                if (!string.IsNullOrWhiteSpace(LastSavedSceneName) &&
                    !string.Equals(LastSavedSceneName, requested, StringComparison.Ordinal))
                {
                    requested = LastSavedSceneName;
                    if (!SceneStorage.TryLoad(projectRoot, requested, out json, out location))
                    {
                        SetStatus(Loc.F("Load failed: {0}", location));
                        return false;
                    }
                }
                else
                {
                    SetStatus(Loc.F("Load failed: {0}", location));
                    return false;
                }
            }

            if (!SceneDocumentCodec.TryDeserialize(json, out SceneDocument loaded))
            {
                SetStatus(Loc.T("Load failed: invalid scene JSON"));
                return false;
            }

            Stop();
            Scene = loaded;
            SelectedObjectId = 0;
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
            }
        }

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
