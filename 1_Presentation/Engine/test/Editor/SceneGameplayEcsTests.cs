using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio.Interfaces;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Tests for gameplay behaviors, ECS runtime links, camera, input and culling systems.
    /// </summary>
    public class SceneGameplayEcsTests
    {
        /// <summary>
        /// The fake player class
        /// </summary>
        /// <seealso cref="IPlayer"/>
        private sealed class FakePlayer : IPlayer
        {
            /// <summary>
            /// Gets or sets the value of the playing
            /// </summary>
            public bool Playing { get; private set; }
            /// <summary>
            /// Gets or sets the value of the paused
            /// </summary>
            public bool Paused { get; private set; }
            /// <summary>
            /// Gets or sets the value of the last play
            /// </summary>
            public string LastPlay { get; private set; }
            /// <summary>
            /// Gets or sets the value of the last was loop
            /// </summary>
            public bool LastWasLoop { get; private set; }
            public event EventHandler PlaybackFinished;

            /// <summary>
            /// Plays the file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            public Task Play(string fileName)
            {
                LastPlay = fileName;
                LastWasLoop = false;
                Playing = true;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Plays the loop using the specified file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            /// <param name="loop">The loop</param>
            public Task PlayLoop(string fileName, bool loop)
            {
                LastPlay = fileName;
                LastWasLoop = loop;
                Playing = true;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Pauses this instance
            /// </summary>
            public Task Pause()
            {
                Paused = true;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Resumes this instance
            /// </summary>
            public Task Resume()
            {
                Paused = false;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Stops this instance
            /// </summary>
            public Task Stop()
            {
                Playing = false;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Sets the volume using the specified percent
            /// </summary>
            /// <param name="percent">The percent</param>
            public Task SetVolume(byte percent) => Task.CompletedTask;

            /// <summary>
            /// Finishes this instance
            /// </summary>
            public void Finish()
            {
                Playing = false;
                PlaybackFinished?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// The fake backend class
        /// </summary>
        private sealed class FakeBackend
        {
            /// <summary>
            /// Gets the value of the players
            /// </summary>
            public List<FakePlayer> Players { get; } = new List<FakePlayer>();

            /// <summary>
            /// Creates this instance
            /// </summary>
            /// <returns>The player</returns>
            public IPlayer Create()
            {
                FakePlayer player = new FakePlayer();
                Players.Add(player);
                return player;
            }
        }

        /// <summary>
        /// Adds the object using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The scene object</returns>
        private static SceneObject AddObject(SceneDocument scene, int id, string name, float x, float y)
        {
            SceneObject sceneObject = new SceneObject
            {
                Id = id,
                Name = name,
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(x, y),
                Size = new Vector2F(20f, 20f),
                PhysicsEnabled = false
            };
            scene.Objects.Add(sceneObject);
            scene.NextId = Math.Max(scene.NextId, id + 1);
            return sceneObject;
        }

        /// <summary>
        ///     ECS runtime must create one entity per object plus a camera entity and expose linked components.
        /// </summary>
        [Fact]
        public void SceneEcsRuntime_LinksSceneObjectsAndTags()
        {
            SceneDocument scene = new SceneDocument {Name = "ECS Test", Gravity = 0f};
            SceneObject player = AddObject(scene, 1, "Player", 10f, 20f);
            player.Behaviors.Add(new SceneBehavior {Kind = SceneBehaviorKind.PlayerController});
            SceneObject drone = AddObject(scene, 2, "Drone", 50f, 20f);
            drone.Behaviors.Add(new SceneBehavior {Kind = SceneBehaviorKind.Patrol});
            drone.Behaviors.Add(new SceneBehavior {Kind = SceneBehaviorKind.Rotator});
            scene.Camera = new SceneCamera2D {Enabled = true, Position = new Vector2F(100f, 100f), Zoom = 1f};

            using SceneEcsRuntime ecs = new SceneEcsRuntime(scene);

            Assert.Equal(3, ecs.EntityCount);
            Assert.True(ecs.TryGetEntity(1, out GameObject playerEntity));
            Assert.True(playerEntity.IsAlive);
            Assert.True(playerEntity.Has<SceneEcsLink>());
            Assert.True(playerEntity.Has<SceneEcsTransform>());
            Assert.True(playerEntity.Has<SceneEcsVelocity>());
            Assert.True(playerEntity.Has<SceneEcsRenderable>());
            Assert.True(playerEntity.Has<SceneEcsPlayerTag>());
            Assert.False(playerEntity.Has<SceneEcsPatrolTag>());

            Assert.True(ecs.TryGetEntity(2, out GameObject droneEntity));
            Assert.True(droneEntity.Has<SceneEcsPatrolTag>());
            Assert.True(droneEntity.Has<SceneEcsRotatorTag>());

            int playerCount = 0;
            foreach (GameObject entity in ecs.EcsScene.Query<With<SceneEcsPlayerTag>>().EnumerateWithEntities())
            {
                playerCount++;
                Assert.Equal(1, entity.Get<SceneEcsLink>().ObjectId);
            }

            Assert.Equal(1, playerCount);
            int cameraCount = 0;
            foreach (GameObject entity in ecs.EcsScene.Query<With<SceneEcsCameraTag>>().EnumerateWithEntities())
            {
                cameraCount++;
                Assert.Equal(100f, entity.Get<SceneEcsCamera>().Position.X);
            }

            Assert.Equal(1, cameraCount);

            player.Position = new Vector2F(250f, 125f);
            ecs.SyncFromScene();
            Assert.Equal(new Vector2F(250f, 125f), playerEntity.Get<SceneEcsTransform>().Position);
        }

        /// <summary>
        ///     Input system must expose held axes and one-frame press edges.
        /// </summary>
        [Fact]
        public void SceneInputSystem_TracksPressEdges()
        {
            SceneInputSystem input = new SceneInputSystem();
            input.Set(new SceneInputState {MoveRight = true, Jump = true});

            input.BeginStep();
            Assert.Equal(1f, input.MoveX);
            Assert.True(input.JumpPressed);

            input.BeginStep();
            Assert.Equal(1f, input.MoveX);
            Assert.False(input.JumpPressed);

            input.Set(new SceneInputState {MoveLeft = true});
            input.BeginStep();
            Assert.Equal(-1f, input.MoveX);
            Assert.False(input.JumpPressed);
        }

        /// <summary>
        ///     PlayerController behavior must move physics and non-physics bodies from gameplay input.
        /// </summary>
        [Fact]
        public void SceneGameplaySystem_PlayerControllerUsesInput()
        {
            SceneDocument scene = new SceneDocument {Name = "Controller Test", Gravity = 0f};
            SceneObject physicsPlayer = new SceneObject
            {
                Id = 1,
                Name = "Physics Player",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(100f, 100f),
                Size = new Vector2F(20f, 20f),
                PhysicsEnabled = true,
                Behaviors = new List<SceneBehavior>
                {
                    new SceneBehavior
                    {
                        Name = "Player",
                        Kind = SceneBehaviorKind.PlayerController,
                        Speed = 200f,
                        JumpSpeed = 400f
                    }
                }
            };
            SceneObject visualPlayer = new SceneObject
            {
                Id = 2,
                Name = "Visual Player",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(300f, 300f),
                Size = new Vector2F(20f, 20f),
                PhysicsEnabled = false,
                Behaviors = new List<SceneBehavior>
                {
                    new SceneBehavior
                    {
                        Name = "Visual Controller",
                        Kind = SceneBehaviorKind.PlayerController,
                        Speed = 100f,
                        JumpSpeed = 400f
                    }
                }
            };
            scene.Objects.Add(physicsPlayer);
            scene.Objects.Add(visualPlayer);
            scene.NextId = 3;
            scene.Camera = new SceneCamera2D {Enabled = false};

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Input.Set(new SceneInputState {MoveRight = true});
            runtime.Step(0.05f);

            Assert.InRange(physicsPlayer.Position.X, 108f, 112f);
            Assert.InRange(visualPlayer.Position.X, 304f, 306f);

            float physicsY = physicsPlayer.Position.Y;
            float visualY = visualPlayer.Position.Y;
            runtime.Input.Set(new SceneInputState {Jump = true});
            runtime.Step(0.05f);

            Assert.True(physicsPlayer.Position.Y < physicsY - 15f);
            Assert.True(visualPlayer.Position.Y < visualY - 15f);
            Assert.True(runtime.Gameplay.LastBehaviorUpdates >= 2);
        }

        /// <summary>
        ///     Patrol, rotator, oscillator and follow target behaviors must update transforms deterministically.
        /// </summary>
        [Fact]
        public void SceneGameplaySystem_RunsMovementBehaviors()
        {
            SceneDocument scene = new SceneDocument {Name = "Behavior Test", Gravity = 0f};
            SceneObject patrol = AddObject(scene, 1, "Patrol", 100f, 100f);
            patrol.Behaviors.Add(new SceneBehavior {Kind = SceneBehaviorKind.Patrol, Speed = 100f, Range = 50f});
            SceneObject rotator = AddObject(scene, 2, "Rotator", 300f, 100f);
            rotator.Behaviors.Add(new SceneBehavior {Kind = SceneBehaviorKind.Rotator, Speed = 90f});
            SceneObject oscillator = AddObject(scene, 3, "Oscillator", 500f, 100f);
            oscillator.Behaviors.Add(new SceneBehavior {Kind = SceneBehaviorKind.Oscillator, Range = 40f, Frequency = 1f});
            SceneObject follower = AddObject(scene, 4, "Follower", 600f, 100f);
            follower.Behaviors.Add(new SceneBehavior {Kind = SceneBehaviorKind.FollowTarget, TargetObjectId = 5, Speed = 100f});
            AddObject(scene, 5, "Target", 700f, 100f);
            scene.Camera = new SceneCamera2D {Enabled = false};

            using SceneRuntime runtime = new SceneRuntime(scene);
            for (int i = 0; i < 5; i++)
            {
                runtime.Step(0.05f);
            }

            Assert.InRange(patrol.Position.X, 120f, 130f);
            Assert.InRange(rotator.Rotation, 20f, 25f);
            Assert.InRange(oscillator.Position.X, 535f, 545f);
            Assert.InRange(follower.Position.X, 620f, 630f);

            float maxPatrolX = patrol.Position.X;
            float minPatrolX = patrol.Position.X;
            for (int i = 0; i < 40; i++)
            {
                runtime.Step(0.05f);
                maxPatrolX = MathF.Max(maxPatrolX, patrol.Position.X);
                minPatrolX = MathF.Min(minPatrolX, patrol.Position.X);
            }

            Assert.InRange(maxPatrolX, 145f, 150.5f);
            Assert.InRange(minPatrolX, 49.5f, 60f);
        }

        /// <summary>
        ///     Trigger actions must play audio, start animations, change velocity and destroy targets.
        /// </summary>
        [Fact]
        public void SceneRuntime_TriggerActionsRunBuiltInActions()
        {
            SceneDocument scene = new SceneDocument {Name = "Trigger Actions", Gravity = 0f};
            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 1,
                Name = "Jump",
                Resource = "Audio/Engine_jump.wav",
                BaseVolume = 1f,
                MaxInstances = 2
            });
            scene.NextAudioClipId = 2;
            scene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 1,
                Name = "Wake",
                Frames = new List<int> {0, 1},
                FramesPerSecond = 0.5f,
                Loop = false
            });
            scene.NextAnimationClipId = 2;

            SceneObject trigger = new SceneObject
            {
                Id = 1,
                Name = "Trigger",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(200f, 200f),
                Size = new Vector2F(40f, 40f),
                PhysicsEnabled = true,
                Static = true,
                IsTrigger = true,
                Behaviors = new List<SceneBehavior>
                {
                    new SceneBehavior
                    {
                        Kind = SceneBehaviorKind.TriggerActions,
                        TargetObjectId = 2,
                        Actions = new List<SceneAction>
                        {
                            new SceneAction {Kind = SceneActionKind.PlayAudio, ClipId = 1},
                            new SceneAction {Kind = SceneActionKind.PlayAnimation, TargetObjectId = 2, ClipId = 1},
                            new SceneAction {Kind = SceneActionKind.SetVelocity, TargetObjectId = 2, Value = Vector2F.Zero},
                            new SceneAction {Kind = SceneActionKind.Destroy, TargetObjectId = 3}
                        }
                    }
                }
            };
            SceneObject mover = new SceneObject
            {
                Id = 2,
                Name = "Mover",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(100f, 200f),
                Size = new Vector2F(20f, 20f),
                PhysicsEnabled = true,
                Velocity = new Vector2F(200f, 0f)
            };
            SceneObject victim = new SceneObject
            {
                Id = 3,
                Name = "Victim",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(400f, 300f),
                Size = new Vector2F(20f, 20f),
                PhysicsEnabled = false
            };
            scene.Objects.Add(trigger);
            scene.Objects.Add(mover);
            scene.Objects.Add(victim);
            scene.NextId = 4;
            scene.Camera = new SceneCamera2D {Enabled = false};

            FakeBackend backend = new FakeBackend();
            using SceneRuntime runtime = new SceneRuntime(scene, backend.Create);
            bool actionsRan = false;
            for (int i = 0; i < 30; i++)
            {
                runtime.Step(0.05f);
                if (runtime.Gameplay.LastActionsExecuted > 0)
                {
                    actionsRan = true;
                }
            }

            Assert.True(actionsRan);
            Assert.Single(backend.Players);
            Assert.Equal("Audio/Engine_jump.wav", backend.Players[0].LastPlay);
            Assert.True(runtime.Animation.IsPlaying(mover.Id));
            Assert.True(MathF.Abs(mover.Velocity.X) < 0.5f);
            Assert.True(MathF.Abs(mover.Velocity.Y) < 0.5f);
            Assert.False(victim.Active);
            Assert.False(victim.Visible);
        }

        /// <summary>
        ///     Camera system must follow, smooth, clamp and fall back when disabled.
        /// </summary>
        [Fact]
        public void SceneCameraSystem_FollowsSmoothsAndClamps()
        {
            SceneDocument instantScene = new SceneDocument {Name = "Camera", Gravity = 0f};
            AddObject(instantScene, 1, "Target", 700f, 500f).PhysicsEnabled = false;
            instantScene.Camera = new SceneCamera2D
            {
                Enabled = true,
                Position = new Vector2F(100f, 100f),
                Zoom = 1f,
                FollowObjectId = 1,
                Smoothing = 0f,
                ClampToWorld = false
            };
            using (SceneRuntime runtime = new SceneRuntime(instantScene))
            {
                runtime.Step(0.05f);
                Assert.Equal(700f, instantScene.Camera.Position.X, 2);
                Assert.Equal(500f, instantScene.Camera.Position.Y, 2);
                Assert.True(runtime.GetCameraView(out Vector2F center, out float zoom));
                Assert.Equal(700f, center.X, 2);
                Assert.Equal(1f, zoom, 3);
            }

            SceneDocument smoothScene = new SceneDocument {Name = "Camera Smooth", Gravity = 0f};
            AddObject(smoothScene, 1, "Target", 300f, 100f);
            smoothScene.Camera = new SceneCamera2D
            {
                Enabled = true,
                Position = new Vector2F(100f, 100f),
                Zoom = 1f,
                FollowObjectId = 1,
                Smoothing = 5f,
                ClampToWorld = false
            };
            using (SceneRuntime runtime = new SceneRuntime(smoothScene))
            {
                runtime.Step(0.05f);
                Assert.InRange(smoothScene.Camera.Position.X, 110f, 290f);
                Assert.InRange(smoothScene.Camera.Position.X, 110f, 160f);
                for (int i = 0; i < 100; i++)
                {
                    runtime.Step(0.05f);
                }

                Assert.InRange(smoothScene.Camera.Position.X, 299f, 301f);
            }

            SceneDocument clampScene = new SceneDocument
            {
                Name = "Camera Clamp",
                Gravity = 0f,
                WorldSize = new Vector2F(800f, 600f)
            };
            AddObject(clampScene, 1, "Target", 700f, 500f);
            clampScene.Camera = new SceneCamera2D
            {
                Enabled = true,
                Position = new Vector2F(100f, 100f),
                Zoom = 1f,
                FollowObjectId = 1,
                Smoothing = 0f,
                ClampToWorld = true
            };
            using (SceneRuntime runtime = new SceneRuntime(clampScene))
            {
                runtime.ViewportSize = new Vector2F(640f, 360f);
                runtime.Step(0.05f);
                Assert.Equal(480f, clampScene.Camera.Position.X, 1);
                Assert.Equal(420f, clampScene.Camera.Position.Y, 1);
            }

            SceneDocument disabledScene = new SceneDocument
            {
                Name = "Camera Off",
                Gravity = 0f,
                WorldSize = new Vector2F(800f, 600f),
                Camera = new SceneCamera2D {Enabled = false}
            };
            using (SceneRuntime runtime = new SceneRuntime(disabledScene))
            {
                Assert.False(runtime.GetCameraView(out Vector2F center, out float zoom));
                Assert.Equal(400f, center.X, 1);
                Assert.Equal(300f, center.Y, 1);
                Assert.True(zoom > 0f);
            }
        }

        /// <summary>
        ///     Culling system must update ECS renderable flags and visible/culled counters.
        /// </summary>
        [Fact]
        public void SceneCullingSystem_UpdatesEcsRenderableFlags()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Culling",
                Gravity = 0f,
                WorldSize = new Vector2F(800f, 600f),
                Camera = new SceneCamera2D
                {
                    Enabled = true,
                    Position = new Vector2F(100f, 100f),
                    Zoom = 1f,
                    ClampToWorld = false
                }
            };
            AddObject(scene, 1, "In View", 100f, 100f);
            AddObject(scene, 2, "Out View", 500f, 500f);
            SceneObject hidden = AddObject(scene, 3, "Hidden", 100f, 100f);
            hidden.Visible = false;

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.ViewportSize = new Vector2F(200f, 200f);
            runtime.Step(0.05f);

            Assert.Equal(1, runtime.Culling.LastVisible);
            Assert.Equal(2, runtime.Culling.LastCulled);
            Assert.True(runtime.Ecs.TryGetEntity(1, out GameObject inEntity));
            Assert.True(runtime.Ecs.TryGetEntity(2, out GameObject outEntity));
            Assert.True(runtime.Ecs.TryGetEntity(3, out GameObject hiddenEntity));
            Assert.False(inEntity.Get<SceneEcsRenderable>().Culled);
            Assert.True(outEntity.Get<SceneEcsRenderable>().Culled);
            Assert.True(hiddenEntity.Get<SceneEcsRenderable>().Culled);
            Assert.False(hiddenEntity.Get<SceneEcsRenderable>().Visible);
        }

        /// <summary>
        ///     Editor input must reach the runtime controller and behavior editing must support delete/undo.
        /// </summary>
        [Fact]
        public void EditorState_InputAndBehaviorEditing_Work()
        {
            EditorState editor = TestEditorScenes.CreateWithSampleScene();
            editor.Play();
            SceneObject editorPlayer = editor.Scene.FindObject(3);
            float editorStartX = editorPlayer.Position.X;

            editor.SetGameplayInput(new SceneInputState {MoveRight = true});
            editor.Tick(0.05f);

            SceneObject runtimePlayer = editor.RuntimeScene.FindObject(3);
            Assert.True(runtimePlayer.Position.X > editorStartX + 5f);
            Assert.Equal(editorStartX, editorPlayer.Position.X);
            editor.Stop();

            SceneObject ground = editor.Scene.FindObject(1);
            int initialBehaviors = ground.Behaviors.Count;
            SceneBehavior added = editor.AddBehavior(ground, SceneBehaviorKind.Patrol);
            Assert.NotNull(added);
            Assert.Equal(initialBehaviors + 1, ground.Behaviors.Count);
            Assert.True(editor.DeleteBehavior(ground, ground.Behaviors.Count - 1));
            Assert.Equal(initialBehaviors, ground.Behaviors.Count);
            Assert.True(editor.Undo());
            Assert.Equal(initialBehaviors + 1, editor.Scene.FindObject(1).Behaviors.Count);
        }
    }
}
