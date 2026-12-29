using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     The 2D scene document used by the editor and the preview runtime.
    /// </summary>
    public sealed class SceneDocument
    {
        /// <summary>
        ///     Gets or sets the scene name.
        /// </summary>
        public string Name { get; set; } = "Untitled Scene";

        /// <summary>
        ///     Gets or sets the world size in world units.
        /// </summary>
        public Vector2F WorldSize { get; set; } = new Vector2F(1280f, 720f);

        /// <summary>
        ///     Gets or sets the background color.
        /// </summary>
        public Vector4F BackgroundColor { get; set; } = new Vector4F(0.08f, 0.09f, 0.11f, 1f);

        /// <summary>
        ///     Gets or sets the gravity used by the simple 2D simulation.
        /// </summary>
        public float Gravity { get; set; } = 980f;

        /// <summary>
        ///     Gets or sets the next object identifier.
        /// </summary>
        public int NextId { get; set; } = 1;

        /// <summary>
        ///     Gets or sets the next joint identifier.
        /// </summary>
        public int NextJointId { get; set; } = 1;

        /// <summary>
        ///     Gets or sets the next animation clip identifier.
        /// </summary>
        public int NextAnimationClipId { get; set; } = 1;

        /// <summary>
        ///     Gets or sets the next audio clip identifier.
        /// </summary>
        public int NextAudioClipId { get; set; } = 1;

        /// <summary>
        ///     Gets or sets the audio listener position used for spatial audio.
        /// </summary>
        public Vector2F AudioListenerPosition { get; set; } = new Vector2F(640f, 360f);

        /// <summary>
        ///     Gets or sets the gameplay camera settings.
        /// </summary>
        public SceneCamera2D Camera { get; set; } = new SceneCamera2D();

        /// <summary>
        ///     Gets or sets the named render sorting layers.
        /// </summary>
        public List<SceneSortingLayer> SortingLayers { get; set; } = SceneSortingLayer.CreateDefaultList();

        /// <summary>
        ///     Gets or sets the scene material library.
        /// </summary>
        public SceneMaterialLibrary MaterialLibrary { get; set; } = SceneMaterialLibrary.CreateDefault();

        /// <summary>Finds a sorting layer by identifier, or null when absent.</summary>
        public SceneSortingLayer FindSortingLayer(int id)
        {
            if (SortingLayers == null)
            {
                return null;
            }

            for (int i = 0; i < SortingLayers.Count; i++)
            {
                if (SortingLayers[i] != null && SortingLayers[i].Id == id)
                {
                    return SortingLayers[i];
                }
            }

            return null;
        }

        /// <summary>Gets the sorting order for a layer id, falling back to the default layer order.</summary>
        public int GetSortingLayerOrder(int id)
        {
            SceneSortingLayer layer = FindSortingLayer(id);
            if (layer != null)
            {
                return layer.Order;
            }

            SceneSortingLayer fallback = FindSortingLayer(SceneSortingLayer.DefaultId);
            return fallback != null ? fallback.Order : 0;
        }

        /// <summary>Adds a named sorting layer and returns its generated identifier.</summary>
        public int AddSortingLayer(string name, int order)
        {
            if (SortingLayers == null)
            {
                SortingLayers = SceneSortingLayer.CreateDefaultList();
            }

            SceneSortingLayer layer = new SceneSortingLayer
            {
                Id = SceneSortingLayerUtility.NextId(SortingLayers),
                Name = string.IsNullOrWhiteSpace(name) ? "Layer" + (SortingLayers.Count + 1) : name.Trim(),
                Order = order
            };
            SortingLayers.Add(layer);
            SceneSortingLayerUtility.Normalize(SortingLayers);
            return layer.Id;
        }

        /// <summary>Removes a non-default sorting layer and moves its objects back to Default.</summary>
        public bool RemoveSortingLayer(int id)
        {
            if (id == SceneSortingLayer.DefaultId || SortingLayers == null)
            {
                return false;
            }

            for (int i = 0; i < SortingLayers.Count; i++)
            {
                if (SortingLayers[i] != null && SortingLayers[i].Id == id)
                {
                    SortingLayers.RemoveAt(i);
                    for (int o = 0; o < Objects.Count; o++)
                    {
                        if (Objects[o] != null && Objects[o].SortingLayerId == id)
                        {
                            Objects[o].SortingLayerId = SceneSortingLayer.DefaultId;
                        }
                    }

                    SceneSortingLayerUtility.Normalize(SortingLayers);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Finds a scene material by identifier, or null when absent.</summary>
        public SceneMaterial2D FindMaterial(int id)
        {
            return MaterialLibrary != null ? MaterialLibrary.Find(id) : null;
        }

        /// <summary>Cached identifier-to-object entry validated against the live object list.</summary>
        private struct ObjectIndexEntry
        {
            /// <summary>Index of the object in <see cref="Objects" />.</summary>
            public int Index;
            /// <summary>Object reference at the cached index.</summary>
            public SceneObject Object;
        }

        /// <summary>Lazy identifier index over <see cref="Objects" /> for O(1) lookups.</summary>
        private Dictionary<int, ObjectIndexEntry> _objectIndex;
        /// <summary>List reference the index was built for.</summary>
        private List<SceneObject> _objectIndexSource;
        /// <summary>Object count observed when the index was built.</summary>
        private int _objectIndexCount = -1;

        /// <summary>
        ///     Gets or sets the scene objects.
        /// </summary>
        public List<SceneObject> Objects { get; set; } = new List<SceneObject>();

        /// <summary>
        ///     Gets or sets the scene joints.
        /// </summary>
        public List<SceneJoint> Joints { get; set; } = new List<SceneJoint>();

        /// <summary>
        ///     Gets or sets the sprite animation clips available to scene objects.
        /// </summary>
        public List<SceneAnimationClip> AnimationClips { get; set; } = new List<SceneAnimationClip>();

        /// <summary>
        ///     Gets or sets the audio clip definitions available to scene objects.
        /// </summary>
        public List<SceneAudioClip> AudioClips { get; set; } = new List<SceneAudioClip>();

        /// <summary>Rebuilds the lazy object identifier index from the current list.</summary>
        private void RebuildObjectIndex()
        {
            if (_objectIndex == null)
            {
                _objectIndex = new Dictionary<int, ObjectIndexEntry>();
            }

            _objectIndex.Clear();
            _objectIndexSource = Objects;
            _objectIndexCount = Objects != null ? Objects.Count : 0;
            if (Objects == null)
            {
                return;
            }

            for (int i = 0; i < Objects.Count; i++)
            {
                SceneObject candidate = Objects[i];
                if (candidate == null || _objectIndex.ContainsKey(candidate.Id))
                {
                    continue;
                }

                _objectIndex[candidate.Id] = new ObjectIndexEntry {Index = i, Object = candidate};
            }
        }

        /// <summary>
        ///     Finds an object by identifier using a validated O(1) index. External list mutations
        ///     are detected by reference/count checks and by validating the cached entry.
        /// </summary>
        public SceneObject FindObject(int id)
        {
            if (Objects == null)
            {
                return null;
            }

            if (_objectIndex == null || !ReferenceEquals(_objectIndexSource, Objects) ||
                _objectIndexCount != Objects.Count)
            {
                RebuildObjectIndex();
            }

            if (_objectIndex.TryGetValue(id, out ObjectIndexEntry entry))
            {
                if (entry.Index >= 0 && entry.Index < Objects.Count &&
                    ReferenceEquals(Objects[entry.Index], entry.Object))
                {
                    return entry.Object;
                }

                // The cached slot no longer contains the indexed reference (in-place insert,
                // removal or replacement). Rebuild and validate the refreshed entry.
                RebuildObjectIndex();
                if (_objectIndex.TryGetValue(id, out entry) &&
                    entry.Index >= 0 && entry.Index < Objects.Count &&
                    ReferenceEquals(Objects[entry.Index], entry.Object))
                {
                    return entry.Object;
                }

                return null;
            }

            // A miss can be a genuine missing id or a same-count in-place replacement whose index
            // was never observed before. Scan once for correctness and rebuild when found.
            for (int i = 0; i < Objects.Count; i++)
            {
                SceneObject candidate = Objects[i];
                if (candidate != null && candidate.Id == id)
                {
                    RebuildObjectIndex();
                    return candidate;
                }
            }

            return null;
        }

        /// <summary>
        ///     Finds a joint by identifier.
        /// </summary>
        public SceneJoint FindJoint(int id)
        {
            for (int i = 0; i < Joints.Count; i++)
            {
                if (Joints[i] != null && Joints[i].Id == id)
                {
                    return Joints[i];
                }
            }

            return null;
        }

        /// <summary>
        ///     Finds an animation clip by identifier.
        /// </summary>
        public SceneAnimationClip FindAnimationClip(int id)
        {
            for (int i = 0; i < AnimationClips.Count; i++)
            {
                if (AnimationClips[i] != null && AnimationClips[i].Id == id)
                {
                    return AnimationClips[i];
                }
            }

            return null;
        }

        /// <summary>
        ///     Finds an audio clip by identifier.
        /// </summary>
        public SceneAudioClip FindAudioClip(int id)
        {
            for (int i = 0; i < AudioClips.Count; i++)
            {
                if (AudioClips[i] != null && AudioClips[i].Id == id)
                {
                    return AudioClips[i];
                }
            }

            return null;
        }

        /// <summary>
        ///     Returns the next render order value.
        /// </summary>
        public int GetNextOrder()
        {
            int max = -1;
            for (int i = 0; i < Objects.Count; i++)
            {
                if (Objects[i].Order > max)
                {
                    max = Objects[i].Order;
                }
            }

            return max + 1;
        }

        /// <summary>
        ///     Creates a deep copy of the scene.
        /// </summary>
        public SceneDocument Clone()
        {
            SceneDocument clone = new SceneDocument
            {
                Name = Name,
                WorldSize = WorldSize,
                BackgroundColor = BackgroundColor,
                Gravity = Gravity,
                NextId = NextId,
                NextJointId = NextJointId,
                NextAnimationClipId = NextAnimationClipId,
                NextAudioClipId = NextAudioClipId,
                AudioListenerPosition = AudioListenerPosition,
                Camera = Camera != null ? Camera.Clone() : new SceneCamera2D(),
                SortingLayers = CloneSortingLayers(SortingLayers),
                MaterialLibrary = MaterialLibrary != null ? MaterialLibrary.Clone() : SceneMaterialLibrary.CreateDefault(),
                Objects = new List<SceneObject>(Objects.Count),
                Joints = new List<SceneJoint>(Joints.Count),
                AnimationClips = new List<SceneAnimationClip>(AnimationClips.Count),
                AudioClips = new List<SceneAudioClip>(AudioClips.Count)
            };

            for (int i = 0; i < Objects.Count; i++)
            {
                if (Objects[i] != null)
                {
                    clone.Objects.Add(Objects[i].Clone());
                }
            }

            for (int i = 0; i < Joints.Count; i++)
            {
                if (Joints[i] != null)
                {
                    clone.Joints.Add(Joints[i].Clone());
                }
            }

            for (int i = 0; i < AnimationClips.Count; i++)
            {
                if (AnimationClips[i] != null)
                {
                    clone.AnimationClips.Add(AnimationClips[i].Clone());
                }
            }

            for (int i = 0; i < AudioClips.Count; i++)
            {
                if (AudioClips[i] != null)
                {
                    clone.AudioClips.Add(AudioClips[i].Clone());
                }
            }

            return clone;
        }

        /// <summary>
        ///     Creates the sample scene loaded when the editor starts.
        /// </summary>
        public static SceneDocument CreateSampleScene()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Sample 2D Scene",
                NextId = 17,
                NextJointId = 3,
                NextAnimationClipId = 2,
                NextAudioClipId = 4,
                AudioListenerPosition = new Vector2F(640f, 360f),
                Camera = new SceneCamera2D
                {
                    Enabled = true,
                    Position = new Vector2F(640f, 360f),
                    Zoom = 0.55f,
                    FollowObjectId = 3,
                    Smoothing = 3f,
                    ClampToWorld = true
                }
            };

            scene.Objects.Add(new SceneObject
            {
                Id = 1,
                Name = "Ground",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(640f, 680f),
                Size = new Vector2F(1220f, 60f),
                Color = new Vector4F(0.18f, 0.32f, 0.22f, 1f),
                CornerRadius = 4f,
                Order = 0,
                PhysicsEnabled = true,
                Static = true,
                Friction = 0.7f
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 2,
                Name = "Platform",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(760f, 470f),
                Size = new Vector2F(220f, 24f),
                Color = new Vector4F(1f, 1f, 1f, 1f),
                TexturePath = "Sprites/Engine_platform.bmp",
                CornerRadius = 4f,
                Order = 0,
                PhysicsEnabled = true,
                Static = true,
                Friction = 0.6f
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 3,
                Name = "Player",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(300f, 560f),
                Size = new Vector2F(48f, 64f),
                Color = new Vector4F(0.25f, 0.62f, 0.95f, 1f),
                CornerRadius = 6f,
                Order = 1,
                PhysicsEnabled = true,
                Static = false,
                Velocity = new Vector2F(80f, 0f),
                GravityScale = 1f,
                Restitution = 0.15f,
                Friction = 0.35f,
                Behaviors = new List<SceneBehavior>
                {
                    new SceneBehavior
                    {
                        Name = "Player Controller",
                        Kind = SceneBehaviorKind.PlayerController,
                        Speed = 180f,
                        JumpSpeed = 430f,
                        Actions = new List<SceneAction>
                        {
                            new SceneAction {Kind = SceneActionKind.PlayAudio, ClipId = 1}
                        }
                    }
                }
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 4,
                Name = "Crate",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(120f, 250f),
                Rotation = 12f,
                Size = new Vector2F(72f, 72f),
                Color = new Vector4F(0.88f, 0.56f, 0.22f, 1f),
                CornerRadius = 4f,
                Order = 1,
                PhysicsEnabled = true,
                Static = false,
                Restitution = 0.25f,
                Friction = 0.45f
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 5,
                Name = "Coin",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(820f, 420f),
                Size = new Vector2F(34f, 34f),
                Color = new Vector4F(0.98f, 0.78f, 0.22f, 1f),
                Order = 2,
                PhysicsEnabled = true,
                Static = false,
                Velocity = new Vector2F(60f, -30f),
                GravityScale = 0.35f,
                Restitution = 0.6f,
                AudioClipId = 2,
                AudioEnabled = true,
                AudioSpatial = true,
                AudioPlayOnStart = false,
                AudioVolume = 1f,
                AudioMaxDistance = 520f
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 6,
                Name = "Spikes",
                Shape = SceneShapeKind.Triangle,
                Position = new Vector2F(1060f, 615f),
                Size = new Vector2F(70f, 70f),
                Color = new Vector4F(0.92f, 0.28f, 0.32f, 1f),
                Order = 1,
                PhysicsEnabled = true,
                Static = true
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 7,
                Name = "Hero Sprite",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(470f, 560f),
                Size = new Vector2F(56f, 56f),
                Color = new Vector4F(1f, 1f, 1f, 1f),
                TexturePath = "Sprites/Engine_hero_sheet.png",
                SpriteColumns = 4,
                SpriteRows = 1,
                SpriteFrame = 0,
                Order = 2,
                PhysicsEnabled = true,
                Static = false,
                Restitution = 0.2f,
                Friction = 0.4f,
                AnimationClipId = 1,
                AnimationAutoPlay = true,
                AnimationSpeed = 1f,
                AudioClipId = 1,
                AudioEnabled = true,
                AudioSpatial = true,
                AudioPlayOnStart = false,
                AudioVolume = 0.8f,
                AudioMaxDistance = 450f
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 8,
                Name = "Title Text",
                Shape = SceneShapeKind.Text,
                Position = new Vector2F(640f, 86f),
                Size = new Vector2F(420f, 48f),
                Color = new Vector4F(0.93f, 0.85f, 0.65f, 1f),
                Text = "ALIS 2D ENGINE",
                FontSize = 32f,
                Order = 5
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 9,
                Name = "Hex Gem",
                Shape = SceneShapeKind.Polygon,
                PolygonSides = 6,
                Position = new Vector2F(620f, 310f),
                Size = new Vector2F(72f, 72f),
                Color = new Vector4F(0.62f, 0.35f, 0.95f, 1f),
                Order = 2,
                PhysicsEnabled = true,
                Static = true
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 10,
                Name = "Signal Line",
                Shape = SceneShapeKind.Line,
                Position = new Vector2F(930f, 585f),
                Rotation = -18f,
                Size = new Vector2F(180f, 5f),
                LineThickness = 5f,
                Color = new Vector4F(0.25f, 0.90f, 0.95f, 0.95f),
                Order = 3,
                PhysicsEnabled = false,
                Static = true
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 11,
                Name = "Pendulum Anchor",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(620f, 250f),
                Size = new Vector2F(18f, 18f),
                Color = new Vector4F(0.45f, 0.50f, 0.58f, 1f),
                Order = 1,
                PhysicsEnabled = true,
                Static = true
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 12,
                Name = "Pendulum Ball",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(700f, 250f),
                Size = new Vector2F(38f, 38f),
                Color = new Vector4F(0.94f, 0.48f, 0.26f, 1f),
                Order = 2,
                PhysicsEnabled = true,
                Restitution = 0.35f,
                Friction = 0.4f
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 13,
                Name = "Crank Pivot",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(1060f, 250f),
                Size = new Vector2F(18f, 18f),
                Color = new Vector4F(0.45f, 0.50f, 0.58f, 1f),
                Order = 1,
                PhysicsEnabled = true,
                Static = true
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 14,
                Name = "Crank Arm",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(1060f, 250f),
                Size = new Vector2F(96f, 14f),
                Color = new Vector4F(0.25f, 0.78f, 0.68f, 1f),
                CornerRadius = 3f,
                Order = 2,
                PhysicsEnabled = true,
                Restitution = 0.2f,
                Friction = 0.4f
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 15,
                Name = "Goal Trigger",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(1170f, 605f),
                Size = new Vector2F(140f, 110f),
                Color = new Vector4F(0.25f, 0.90f, 0.55f, 0.35f),
                Order = 0,
                PhysicsEnabled = true,
                Static = true,
                IsTrigger = true,
                Behaviors = new List<SceneBehavior>
                {
                    new SceneBehavior
                    {
                        Name = "Goal Script",
                        Kind = SceneBehaviorKind.TriggerActions,
                        TargetObjectId = 3,
                        Actions = new List<SceneAction>
                        {
                            new SceneAction {Kind = SceneActionKind.PlayAudio, ClipId = 2},
                            new SceneAction {Kind = SceneActionKind.PlayAnimation, TargetObjectId = 7, ClipId = 1}
                        }
                    }
                }
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 16,
                Name = "Patrol Drone",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(480f, 180f),
                Size = new Vector2F(34f, 34f),
                Color = new Vector4F(0.92f, 0.42f, 0.72f, 1f),
                Order = 2,
                PhysicsEnabled = false,
                Behaviors = new List<SceneBehavior>
                {
                    new SceneBehavior
                    {
                        Name = "Drone Patrol",
                        Kind = SceneBehaviorKind.Patrol,
                        Speed = 90f,
                        Range = 120f
                    }
                }
            });

            scene.Joints.Add(new SceneJoint
            {
                Id = 1,
                Name = "Pendulum Rope",
                Kind = SceneJointKind.Distance,
                BodyAId = 11,
                BodyBId = 12,
                Frequency = 0f,
                DampingRatio = 0f
            });

            scene.Joints.Add(new SceneJoint
            {
                Id = 2,
                Name = "Crank Hinge",
                Kind = SceneJointKind.Revolute,
                BodyAId = 13,
                BodyBId = 14,
                Enabled = true
            });

            scene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 1,
                Name = "Hero Walk",
                Frames = new List<int> {0, 1, 2, 3},
                FramesPerSecond = 8f,
                Loop = true,
                Events = new List<SceneAnimationEvent>
                {
                    new SceneAnimationEvent {Frame = 1, Name = "Footstep", AudioClipId = 0},
                    new SceneAnimationEvent {Frame = 3, Name = "Footstep", AudioClipId = 0}
                }
            });

            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 1,
                Name = "Hero Step",
                Resource = "Audio/Engine_jump.wav",
                Bus = Alis.Core.Audio.AudioBus.Effects,
                Loop = false,
                BaseVolume = 0.75f,
                CooldownSeconds = 0.08f,
                MaxInstances = 2,
                Priority = 2
            });

            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 2,
                Name = "Coin Pickup",
                Resource = "Audio/Engine_coin.wav",
                Bus = Alis.Core.Audio.AudioBus.Effects,
                Loop = false,
                BaseVolume = 0.9f,
                CooldownSeconds = 0.1f,
                MaxInstances = 2,
                Priority = 3
            });

            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 3,
                Name = "Ambience Loop",
                Resource = "Audio/Engine_loop.wav",
                Bus = Alis.Core.Audio.AudioBus.Ambience,
                Loop = true,
                BaseVolume = 0.4f,
                CooldownSeconds = 0f,
                MaxInstances = 1,
                Priority = 1
            });

            SceneObject goalTrigger = scene.FindObject(15);
            if (goalTrigger != null)
            {
                goalTrigger.NodeGraph = CreateSampleGoalGraph();
            }

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                scene.Objects[i].RefreshDefaultComponents();
            }

            return scene;
        }

        /// <summary>
        /// Creates the sample goal graph
        /// </summary>
        /// <returns>The graph</returns>
        private static SceneNodeGraph CreateSampleGoalGraph()
        {
            SceneNodeGraph graph = new SceneNodeGraph {Name = "Goal Blueprint"};
            SceneGraphNode start = graph.AddNode(SceneNodeKind.EventStart, new Vector2F(12f, 10f));
            SceneGraphNode ready = graph.AddNode(SceneNodeKind.Log, new Vector2F(200f, 10f));
            ready.Title = "Log Ready";
            ready.Message = "Goal trigger armed";
            SceneGraphNode trigger = graph.AddNode(SceneNodeKind.EventTrigger, new Vector2F(12f, 120f));
            SceneGraphNode branch = graph.AddNode(SceneNodeKind.Branch, new Vector2F(200f, 120f));
            branch.Condition = SceneNodeConditionKind.TargetActive;
            branch.TargetObjectId = 3;
            SceneGraphNode reached = graph.AddNode(SceneNodeKind.Log, new Vector2F(380f, 10f));
            reached.Title = "Log Goal Reached";
            reached.Message = "Goal reached!";
            SceneGraphNode celebrate = graph.AddNode(SceneNodeKind.Action, new Vector2F(380f, 105f));
            celebrate.Title = "Celebrate";
            celebrate.ActionKind = SceneActionKind.PlayAnimation;
            celebrate.TargetObjectId = 7;
            celebrate.ClipId = 1;
            SceneGraphNode missed = graph.AddNode(SceneNodeKind.Log, new Vector2F(380f, 200f));
            missed.Title = "Log Goal Missed";
            missed.Message = "Goal triggered";

            graph.Connect(start.Id, SceneNodePins.ExecOutput, ready.Id, SceneNodePins.ExecInput);
            graph.Connect(trigger.Id, SceneNodePins.ExecOutput, branch.Id, SceneNodePins.ExecInput);
            graph.Connect(branch.Id, SceneNodePins.ExecOutput, reached.Id, SceneNodePins.ExecInput);
            graph.Connect(reached.Id, SceneNodePins.ExecOutput, celebrate.Id, SceneNodePins.ExecInput);
            graph.Connect(branch.Id, SceneNodePins.BranchFalseOutput, missed.Id, SceneNodePins.ExecInput);
            return graph;
        }

        /// <summary>
        /// Clones the sorting layers using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <returns>The copy</returns>
        private static List<SceneSortingLayer> CloneSortingLayers(List<SceneSortingLayer> source)
        {
            List<SceneSortingLayer> copy = new List<SceneSortingLayer>();
            if (source != null)
            {
                for (int i = 0; i < source.Count; i++)
                {
                    if (source[i] != null)
                    {
                        copy.Add(source[i].Clone());
                    }
                }
            }

            if (copy.Count == 0)
            {
                copy = SceneSortingLayer.CreateDefaultList();
            }

            SceneSortingLayerUtility.Normalize(copy);
            return copy;
        }
    }
}
