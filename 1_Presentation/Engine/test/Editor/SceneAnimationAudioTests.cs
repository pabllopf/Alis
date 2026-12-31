using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Tests for runtime sprite animations, events, 2D/spatial audio and runtime integration.
    /// </summary>
    public class SceneAnimationAudioTests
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
            /// <summary>
            /// Gets or sets the value of the play calls
            /// </summary>
            public int PlayCalls { get; private set; }
            /// <summary>
            /// Gets or sets the value of the stop calls
            /// </summary>
            public int StopCalls { get; private set; }
            /// <summary>
            /// Gets the value of the volumes
            /// </summary>
            public List<byte> Volumes { get; } = new List<byte>();
            public event EventHandler PlaybackFinished;

            /// <summary>
            /// Plays the file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            public Task Play(string fileName)
            {
                LastPlay = fileName;
                LastWasLoop = false;
                PlayCalls++;
                Playing = true;
                Paused = false;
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
                PlayCalls++;
                Playing = true;
                Paused = false;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Pauses this instance
            /// </summary>
            public Task Pause()
            {
                Paused = true;
                Playing = false;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Resumes this instance
            /// </summary>
            public Task Resume()
            {
                Paused = false;
                Playing = true;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Stops this instance
            /// </summary>
            public Task Stop()
            {
                StopCalls++;
                Playing = false;
                Paused = false;
                return Task.CompletedTask;
            }

            /// <summary>
            /// Sets the volume using the specified percent
            /// </summary>
            /// <param name="percent">The percent</param>
            public Task SetVolume(byte percent)
            {
                Volumes.Add(percent);
                return Task.CompletedTask;
            }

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
        /// Adds the animated object using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="id">The id</param>
        /// <param name="clipId">The clip id</param>
        /// <returns>The scene object</returns>
        private static SceneObject AddAnimatedObject(SceneDocument scene, int id, int clipId)
        {
            SceneObject sceneObject = new SceneObject
            {
                Id = id,
                Name = "Sprite",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(100f, 100f),
                Size = new Vector2F(32f, 32f),
                PhysicsEnabled = false,
                AnimationClipId = clipId,
                AnimationAutoPlay = true,
                AnimationSpeed = 1f
            };
            scene.Objects.Add(sceneObject);
            scene.NextId = Math.Max(scene.NextId, id + 1);
            return sceneObject;
        }

        /// <summary>
        ///     Looping clips must advance frames, wrap and fire events at the right clip frames.
        /// </summary>
        [Fact]
        public void SceneAnimationPlayer_AdvancesFramesLoopsAndFiresEvents()
        {
            SceneDocument scene = new SceneDocument {Name = "Animation Test", Gravity = 0f};
            scene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 1,
                Name = "Walk",
                Frames = new List<int> {0, 1, 2, 3},
                FramesPerSecond = 8f,
                Loop = true,
                Events = new List<SceneAnimationEvent>
                {
                    new SceneAnimationEvent {Frame = 0, Name = "Start"},
                    new SceneAnimationEvent {Frame = 1, Name = "Hit"},
                    new SceneAnimationEvent {Frame = 3, Name = "Step"}
                }
            });
            scene.NextAnimationClipId = 2;
            SceneObject sprite = AddAnimatedObject(scene, 1, 1);

            SceneAnimationPlayer player = new SceneAnimationPlayer(scene);

            Assert.Equal(0, sprite.SpriteFrame);
            Assert.True(player.IsPlaying(1));
            Assert.Equal(1, player.PlayingCount);

            player.Step(0.125f);
            Assert.Equal(1, sprite.SpriteFrame);
            Assert.Contains(player.Events, e => e.EventName == "Start" && e.ObjectId == 1 && e.Frame == 0);
            Assert.Contains(player.Events, e => e.EventName == "Hit" && e.Frame == 1);

            player.Step(0.125f);
            Assert.Equal(2, sprite.SpriteFrame);
            Assert.Equal(0, player.Events.Count);

            player.Step(0.125f);
            Assert.Equal(3, sprite.SpriteFrame);
            Assert.Contains(player.Events, e => e.EventName == "Step" && e.Frame == 3);

            player.Step(0.125f);
            Assert.Equal(0, sprite.SpriteFrame);
            Assert.Contains(player.Events, e => e.EventName == "Start" && e.Frame == 0);

            player.Step(0.125f);
            Assert.Equal(1, sprite.SpriteFrame);
            Assert.Contains(player.Events, e => e.EventName == "Hit" && e.Frame == 1);
            Assert.True(player.TryGetState(1, out int clipId, out float elapsed, out int framePosition, out bool playing));
            Assert.Equal(1, clipId);
            Assert.True(elapsed > 0.6f);
            Assert.Equal(1, framePosition);
            Assert.True(playing);
        }

        /// <summary>
        ///     Non-looping clips must scale playback speed, fire events and stop on their last frame.
        /// </summary>
        [Fact]
        public void SceneAnimationPlayer_NonLoopingStopsAtEndAndSpeedScales()
        {
            SceneDocument scene = new SceneDocument {Name = "Animation Test", Gravity = 0f};
            scene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 1,
                Name = "Once",
                Frames = new List<int> {2, 3},
                FramesPerSecond = 4f,
                Loop = false,
                Events = new List<SceneAnimationEvent>
                {
                    new SceneAnimationEvent {Frame = 1, Name = "End"}
                }
            });
            scene.NextAnimationClipId = 2;
            SceneObject sprite = AddAnimatedObject(scene, 1, 1);
            sprite.AnimationSpeed = 2f;

            SceneAnimationPlayer player = new SceneAnimationPlayer(scene);
            bool firedEnd = false;
            for (int i = 0; i < 5; i++)
            {
                player.Step(0.05f);
                if (ContainsEvent(player.Events, "End"))
                {
                    firedEnd = true;
                }
            }

            Assert.True(firedEnd);
            Assert.Equal(3, sprite.SpriteFrame);
            Assert.False(player.IsPlaying(1));
            Assert.Equal(0, player.PlayingCount);

            player.Step(0.05f);
            Assert.Equal(3, sprite.SpriteFrame);
        }

        /// <summary>
        ///     Scene runtime must dispatch animation events to the audio system.
        /// </summary>
        [Fact]
        public void SceneRuntime_AnimationEventTriggersAudio()
        {
            SceneDocument scene = new SceneDocument {Name = "Event Audio", Gravity = 0f};
            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 1,
                Name = "Ping",
                Resource = "Audio/Engine_coin.wav",
                Bus = AudioBus.Effects,
                Loop = false,
                BaseVolume = 1f,
                MaxInstances = 4
            });
            scene.NextAudioClipId = 2;
            scene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 1,
                Name = "Ping Clip",
                Frames = new List<int> {0, 1},
                FramesPerSecond = 4f,
                Loop = false,
                Events = new List<SceneAnimationEvent>
                {
                    new SceneAnimationEvent {Frame = 1, Name = "Ping", AudioClipId = 1}
                }
            });
            scene.NextAnimationClipId = 2;
            SceneObject sprite = AddAnimatedObject(scene, 1, 1);
            sprite.AudioSpatial = false;

            FakeBackend backend = new FakeBackend();
            using SceneRuntime runtime = new SceneRuntime(scene, backend.Create);
            Assert.Empty(backend.Players);

            for (int i = 0; i < 4; i++)
            {
                runtime.Step(0.05f);
            }

            Assert.Equal(0, sprite.SpriteFrame);
            Assert.Empty(runtime.Animation.Events);
            Assert.Empty(backend.Players);

            runtime.Step(0.05f);
            Assert.Equal(1, sprite.SpriteFrame);
            Assert.Equal(1, runtime.Animation.Events.Count);
            Assert.Equal("Ping", runtime.Animation.Events[0].EventName);
            Assert.Equal(1, backend.Players.Count);
            Assert.Equal("Audio/Engine_coin.wav", backend.Players[0].LastPlay);
            Assert.False(backend.Players[0].LastWasLoop);
        }

        /// <summary>
        ///     2D sources must ignore position, spatial sources must attenuate with distance and loops must start/stop.
        /// </summary>
        [Fact]
        public void SceneAudioSystem_Plays2DAndSpatialSources()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Audio Test",
                Gravity = 0f,
                AudioListenerPosition = new Vector2F(500f, 300f)
            };
            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 1,
                Name = "Jump",
                Resource = "Audio/Engine_jump.wav",
                Bus = AudioBus.Effects,
                Loop = false,
                BaseVolume = 0.8f,
                MaxInstances = 4
            });
            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 2,
                Name = "Loop",
                Resource = "Audio/Engine_loop.wav",
                Bus = AudioBus.Ambience,
                Loop = true,
                BaseVolume = 0.5f,
                MaxInstances = 1
            });
            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 3,
                Name = "Cooldown",
                Resource = "Audio/Engine_coin.wav",
                Bus = AudioBus.Effects,
                Loop = false,
                BaseVolume = 1f,
                CooldownSeconds = 1f,
                MaxInstances = 4
            });
            scene.NextAudioClipId = 4;

            SceneObject twoD = new SceneObject
            {
                Id = 1, Name = "2D", PhysicsEnabled = false,
                Position = new Vector2F(1000f, 300f),
                AudioClipId = 1, AudioEnabled = true, AudioSpatial = false, AudioVolume = 1f, AudioPlayOnStart = false
            };
            SceneObject nearSpatial = new SceneObject
            {
                Id = 2, Name = "Near", PhysicsEnabled = false,
                Position = new Vector2F(600f, 300f),
                AudioClipId = 1, AudioEnabled = true, AudioSpatial = true, AudioVolume = 1f,
                AudioMaxDistance = 200f, AudioPlayOnStart = false
            };
            SceneObject farSpatial = new SceneObject
            {
                Id = 3, Name = "Far", PhysicsEnabled = false,
                Position = new Vector2F(800f, 300f),
                AudioClipId = 1, AudioEnabled = true, AudioSpatial = true, AudioVolume = 1f,
                AudioMaxDistance = 200f, AudioPlayOnStart = false
            };
            SceneObject loop = new SceneObject
            {
                Id = 4, Name = "Loop", PhysicsEnabled = false,
                Position = new Vector2F(100f, 100f),
                AudioClipId = 2, AudioEnabled = true, AudioSpatial = false, AudioVolume = 0.5f, AudioPlayOnStart = true
            };
            SceneObject disabled = new SceneObject
            {
                Id = 5, Name = "Disabled", PhysicsEnabled = false,
                AudioClipId = 1, AudioEnabled = false, AudioSpatial = false, AudioVolume = 1f
            };
            SceneObject cooldown = new SceneObject
            {
                Id = 6, Name = "Cooldown", PhysicsEnabled = false,
                AudioClipId = 3, AudioEnabled = true, AudioSpatial = false, AudioVolume = 1f
            };
            scene.Objects.Add(twoD);
            scene.Objects.Add(nearSpatial);
            scene.Objects.Add(farSpatial);
            scene.Objects.Add(loop);
            scene.Objects.Add(disabled);
            scene.Objects.Add(cooldown);
            scene.NextId = 7;

            FakeBackend backend = new FakeBackend();
            using SceneAudioSystem audio = new SceneAudioSystem(scene, backend.Create);

            Assert.Equal(1, backend.Players.Count);
            Assert.True(backend.Players[0].LastWasLoop);
            Assert.Equal("Audio/Engine_loop.wav", backend.Players[0].LastPlay);
            Assert.Equal((byte) 20, backend.Players[0].Volumes[backend.Players[0].Volumes.Count - 1]);
            Assert.Equal(1, audio.ActiveLoopCount);

            Assert.True(audio.PlayObject(twoD.Id));
            Assert.Equal(2, backend.Players.Count);
            Assert.Equal("Audio/Engine_jump.wav", backend.Players[1].LastPlay);
            Assert.False(backend.Players[1].LastWasLoop);
            Assert.Equal((byte) 64, backend.Players[1].Volumes[backend.Players[1].Volumes.Count - 1]);

            Assert.True(audio.PlayObject(nearSpatial.Id));
            Assert.Equal(3, backend.Players.Count);
            Assert.Equal((byte) 32, backend.Players[2].Volumes[backend.Players[2].Volumes.Count - 1]);

            Assert.False(audio.PlayObject(farSpatial.Id));
            Assert.Equal(3, backend.Players.Count);
            Assert.False(audio.PlayObject(disabled.Id));
            Assert.Equal(3, backend.Players.Count);

            Assert.True(audio.StopObject(loop.Id));
            Assert.Equal(0, audio.ActiveLoopCount);
            Assert.True(backend.Players[0].StopCalls > 0);

            Assert.True(audio.PlayObject(cooldown.Id));
            Assert.False(audio.PlayObject(cooldown.Id));
            audio.Step(1.1f);
            Assert.True(audio.PlayObject(cooldown.Id));
        }

        /// <summary>
        ///     Editor play mode must advance the sample hero animation and fire its footstep events.
        /// </summary>
        [Fact]
        public void EditorState_Play_AdvancesRuntimeAnimationAndEvents()
        {
            EditorState editor = TestEditorScenes.CreateWithSampleScene();
            SceneObject hero = editor.Scene.FindObject(7);
            Assert.NotNull(hero);
            Assert.Equal(0, hero.SpriteFrame);

            editor.Play();
            Assert.NotNull(editor.RuntimeAnimation);
            Assert.NotNull(editor.RuntimeAudio);
            Assert.Equal(3, editor.RuntimeAudio.ClipCount);

            SceneObject runtimeHero = editor.RuntimeScene.FindObject(7);
            List<string> events = new List<string>();
            for (int i = 0; i < 3; i++)
            {
                editor.Tick(0.05f);
                for (int e = 0; e < editor.RuntimeAnimation.Events.Count; e++)
                {
                    events.Add(editor.RuntimeAnimation.Events[e].EventName);
                }
            }

            Assert.Equal(1, runtimeHero.SpriteFrame);
            Assert.Contains("Footstep", events);
            Assert.True(editor.RuntimeAnimation.IsPlaying(7));
            Assert.Equal(0, editor.RuntimeAudio.ActiveVoices);

            editor.Stop();
            Assert.Null(editor.RuntimeAnimation);
            Assert.Null(editor.RuntimeAudio);
        }

        /// <summary>
        ///     Clip creation and deletion must update object references and support undo.
        /// </summary>
        [Fact]
        public void EditorState_Clips_UndoAndDeleteClearReferences()
        {
            EditorState editor = TestEditorScenes.CreateWithSampleScene();
            SceneObject ground = editor.Scene.FindObject(1);
            int initialAnimationClips = editor.Scene.AnimationClips.Count;
            int initialAudioClips = editor.Scene.AudioClips.Count;

            SceneAnimationClip animationClip = editor.AddAnimationClip(ground);
            Assert.NotNull(animationClip);
            Assert.Equal(animationClip.Id, ground.AnimationClipId);
            Assert.Equal(initialAnimationClips + 1, editor.Scene.AnimationClips.Count);

            Assert.True(editor.DeleteAnimationClip(animationClip.Id));
            Assert.Equal(0, ground.AnimationClipId);
            Assert.Null(editor.Scene.FindAnimationClip(animationClip.Id));
            Assert.True(editor.Undo());
            Assert.NotNull(editor.Scene.FindAnimationClip(animationClip.Id));

            ground = editor.Scene.FindObject(1);
            SceneAudioClip audioClip = editor.AddAudioClip(ground);
            Assert.NotNull(audioClip);
            Assert.Equal(audioClip.Id, ground.AudioClipId);
            Assert.Equal(initialAudioClips + 1, editor.Scene.AudioClips.Count);
            Assert.True(editor.DeleteAudioClip(audioClip.Id));
            Assert.Equal(0, ground.AudioClipId);
            Assert.Null(editor.Scene.FindAudioClip(audioClip.Id));
        }

        /// <summary>
        /// Containses the event using the specified events
        /// </summary>
        /// <param name="events">The events</param>
        /// <param name="name">The name</param>
        /// <returns>The bool</returns>
        private static bool ContainsEvent(IReadOnlyList<SceneAnimationEventInstance> events, string name)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].EventName == name)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
