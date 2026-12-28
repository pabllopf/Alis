using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for property timelines, blends, events, retargeting, flipbooks and physics safety.</summary>
    public class SceneAnimationTimelineTests
    {
        /// <summary>
        /// Adds the object using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="id">The id</param>
        /// <param name="physics">The physics</param>
        /// <returns>The obj</returns>
        private static SceneObject AddObject(SceneDocument scene, int id, bool physics = false)
        {
            SceneObject obj = new SceneObject
            {
                Id = id,
                Name = "Obj" + id,
                Position = new Vector2F(5f, 5f),
                Rotation = 0f,
                Scale = new Vector2F(1f, 1f),
                Color = new Vector4F(0f, 0f, 0f, 1f),
                PhysicsEnabled = physics
            };
            scene.Objects.Add(obj);
            scene.NextId = id + 1;
            return obj;
        }

        /// <summary>
        /// Creates the timeline using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="mode">The mode</param>
        /// <returns>The timeline</returns>
        private static SceneAnimationTimeline CreateTimeline(int id, SceneAnimationLoopMode mode = SceneAnimationLoopMode.Once)
        {
            SceneAnimationTimeline timeline = new SceneAnimationTimeline
            {
                Id = id,
                Name = "Move",
                Duration = 1f,
                LoopMode = mode,
                Speed = 1f
            };
            SceneAnimationTrack position = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position);
            position.SetKey(new SceneAnimationKey { Time = 0f, VectorValue = new Vector2F(0f, 0f), Interpolation = SceneAnimationInterpolation.Linear });
            position.SetKey(new SceneAnimationKey { Time = 1f, VectorValue = new Vector2F(100f, 50f), Interpolation = SceneAnimationInterpolation.Linear });
            SceneAnimationTrack rotation = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Rotation);
            rotation.SetKey(new SceneAnimationKey { Time = 0f, FloatValue = 0f, Interpolation = SceneAnimationInterpolation.Cubic, TangentOut = 0f });
            rotation.SetKey(new SceneAnimationKey { Time = 1f, FloatValue = 90f, Interpolation = SceneAnimationInterpolation.Cubic, TangentIn = 0f });
            SceneAnimationTrack frame = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.SpriteFrame);
            frame.SetKey(new SceneAnimationKey { Time = 0f, IntValue = 3, Interpolation = SceneAnimationInterpolation.Linear });
            frame.SetKey(new SceneAnimationKey { Time = 0.5f, IntValue = 7, Interpolation = SceneAnimationInterpolation.Linear });
            SceneAnimationTrack active = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Active);
            active.SetKey(new SceneAnimationKey { Time = 0f, BoolValue = true, Interpolation = SceneAnimationInterpolation.Step });
            active.SetKey(new SceneAnimationKey { Time = 0.5f, BoolValue = false, Interpolation = SceneAnimationInterpolation.Step });
            timeline.Events.Add(new SceneAnimationTimelineEvent { Time = 0.25f, Name = "Quarter", StringParameter = "a", FloatParameter = 1.5f, AudioClipId = 9 });
            timeline.Events.Add(new SceneAnimationTimelineEvent { Time = 0.75f, Name = "ThreeQuarter" });
            return timeline;
        }

        /// <summary>
        /// Tests that timeline interpolates linear cubic and discrete properties and validates
        /// </summary>
        [Fact]
        public void Timeline_InterpolatesLinearCubicAndDiscretePropertiesAndValidates()
        {
            SceneAnimationTimeline timeline = CreateTimeline(1);
            Assert.True(timeline.Validate(out string error), error);
            SceneAnimationTrack position = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position);
            Assert.Equal(new Vector2F(50f, 25f), position.Evaluate(0.5f).VectorValue);
            SceneAnimationTrack rotation = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Rotation);
            // Cubic with zero tangents is smoothstep: at t=0.5 the scalar is 45 deg for a smoothstep ease?
            SceneAnimationKey mid = rotation.Evaluate(0.5f);
            Assert.InRange(mid.FloatValue, 44f, 46f);
            Assert.InRange(rotation.Evaluate(0.25f).FloatValue, 14f, 18f);
            SceneAnimationTrack frame = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.SpriteFrame);
            Assert.Equal(3, frame.Evaluate(0.5f - 0.001f).IntValue);
            Assert.Equal(7, frame.Evaluate(0.5f + 0.001f).IntValue);
            Assert.Equal(7, frame.Evaluate(0.99f).IntValue);
            SceneAnimationTrack active = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Active);
            Assert.True(active.Evaluate(0.49f).BoolValue);
            Assert.False(active.Evaluate(0.5f).BoolValue);

            timeline.Events.Add(new SceneAnimationTimelineEvent { Time = 2f, Name = "Bad" });
            Assert.False(timeline.Validate(out error));
            SceneAnimationTimeline invalid = new SceneAnimationTimeline { Id = 2, Duration = 0f };
            invalid.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position).Keys.Add(new SceneAnimationKey { Time = 0f });
            Assert.True(invalid.Validate(out _));
            SceneAnimationTimeline empty = new SceneAnimationTimeline { Id = 3 };
            Assert.False(new SceneAnimationTimelinePlayer().Register(empty, out error));
        }

        /// <summary>
        /// Tests that player applies tracks retargets skips physics and emits events once per crossing
        /// </summary>
        [Fact]
        public void Player_AppliesTracksRetargetsSkipsPhysicsAndEmitsEventsOncePerCrossing()
        {
            SceneDocument scene = new SceneDocument();
            SceneObject animated = AddObject(scene, 1);
            SceneAnimationTimeline timeline = CreateTimeline(1);
            SceneAnimationTimelinePlayer player = new SceneAnimationTimelinePlayer(scene);
            Assert.True(player.Register(timeline, out string error), error);
            int layerId = player.Play(1);
            Assert.True(layerId > 0);

            player.Step(0.5f);
            Assert.Equal(new Vector2F(50f, 25f), animated.Position);
            Assert.InRange(animated.Rotation, 44f, 46f);
            Assert.Equal(7, animated.SpriteFrame);
            Assert.False(animated.Active);
            Assert.Single(player.Events);
            Assert.Equal("Quarter", player.Events[0].Name);
            Assert.Equal("a", player.Events[0].Event.StringParameter);
            Assert.Equal(1.5f, player.Events[0].Event.FloatParameter);
            Assert.Equal(9, player.Events[0].Event.AudioClipId);

            player.Step(0.25f);
            Assert.Single(player.Events);
            Assert.Equal("ThreeQuarter", player.Events[0].Name);
            player.Step(0.5f); // beyond end, clamped, no new event
            Assert.Empty(player.Events);
            Assert.Equal(100f, animated.Position.X);

            player.Stop(layerId);
            Assert.Equal(0, player.ActiveLayerCount);

            // Physics object is opt-out from transform tracks by default.
            SceneDocument physicsScene = new SceneDocument();
            SceneObject body = AddObject(physicsScene, 1, physics: true);
            body.Position = new Vector2F(9f, 9f);
            SceneAnimationTimelinePlayer physicsPlayer = new SceneAnimationTimelinePlayer(physicsScene);
            Assert.True(physicsPlayer.Register(CreateTimeline(2), out error), error);
            physicsPlayer.Play(2);
            physicsPlayer.Step(0.5f);
            Assert.Equal(new Vector2F(9f, 9f), body.Position);
            Assert.Equal(2, physicsPlayer.LastEvaluatedTracks); // frame/active tracks run; position/rotation skipped
            physicsPlayer.AllowPhysicsTransformOverride = true;
            physicsPlayer.Step(0.01f);
            Assert.True(body.Position.X > 9f);

            // Retarget maps local IDs to arbitrary scene IDs and reports missing targets.
            SceneDocument retargetScene = new SceneDocument();
            AddObject(retargetScene, 7);
            SceneAnimationTimelinePlayer retargetPlayer = new SceneAnimationTimelinePlayer(retargetScene);
            Assert.True(retargetPlayer.Register(CreateTimeline(3), out error), error);
            retargetPlayer.Play(3, retargetMap: new Dictionary<int, int> { { 1, 7 } });
            retargetPlayer.Step(0.25f);
            Assert.True(retargetScene.FindObject(7).Position.X > 20f);
            SceneAnimationTimelinePlayer missingPlayer = new SceneAnimationTimelinePlayer(new SceneDocument());
            Assert.True(missingPlayer.Register(CreateTimeline(4), out error), error);
            missingPlayer.Play(4);
            missingPlayer.Step(0.1f);
            Assert.Equal(4, missingPlayer.LastMissingTargets);
        }

        /// <summary>
        /// Tests that player loop ping pong reverse and weighted layers
        /// </summary>
        [Fact]
        public void Player_LoopPingPongReverseAndWeightedLayers()
        {
            SceneDocument scene = new SceneDocument();
            SceneObject obj = AddObject(scene, 1);
            SceneAnimationTimeline loop = CreateTimeline(1, SceneAnimationLoopMode.Loop);
            loop.Speed = 1f;
            SceneAnimationTimelinePlayer player = new SceneAnimationTimelinePlayer(scene);
            Assert.True(player.Register(loop, out string error), error);
            player.Play(1, reverse: true, startTime: 0f); // reverse starts at duration
            player.Step(0.25f);
            Assert.Equal(new Vector2F(75f, 37.5f), new Vector2F(obj.Position.X, obj.Position.Y));
            // Event at 0.75 crossed immediately in reverse from duration to 0.75? The start event at t=1 not defined; next quarter crosses .75.
            Assert.Contains(player.Events, e => e.Name == "ThreeQuarter");

            // Loop wrap crossing an event at 0.25 during a large delta emits two events in order.
            SceneDocument scene2 = new SceneDocument();
            AddObject(scene2, 1);
            SceneAnimationTimeline loop2 = CreateTimeline(2, SceneAnimationLoopMode.Loop);
            SceneAnimationTimelinePlayer loopPlayer = new SceneAnimationTimelinePlayer(scene2);
            Assert.True(loopPlayer.Register(loop2, out error), error);
            loopPlayer.Play(2);
            loopPlayer.Step(1.5f); // crosses 0.25 and 0.75 and next 0.25
            Assert.Equal(3, loopPlayer.Events.Count);
            Assert.Equal("Quarter", loopPlayer.Events[0].Name);
            Assert.Equal("ThreeQuarter", loopPlayer.Events[1].Name);
            Assert.Equal("Quarter", loopPlayer.Events[2].Name);

            // Ping-pong reverses at the end and returns.
            SceneDocument scene3 = new SceneDocument();
            AddObject(scene3, 1);
            SceneAnimationTimeline ping = CreateTimeline(3, SceneAnimationLoopMode.PingPong);
            SceneAnimationTimelinePlayer pingPlayer = new SceneAnimationTimelinePlayer(scene3);
            Assert.True(pingPlayer.Register(ping, out error), error);
            pingPlayer.Play(3);
            pingPlayer.Step(1f);
            Assert.Equal(100f, scene3.FindObject(1).Position.X);
            pingPlayer.Step(0.25f);
            Assert.Equal(75f, scene3.FindObject(1).Position.X);
            Assert.Contains(pingPlayer.Events, e => e.Name == "ThreeQuarter");

            // Weighted layers normalize contribution; mixer explicit blend gives exact 25%.
            SceneDocument scene4 = new SceneDocument();
            AddObject(scene4, 1);
            SceneAnimationTimeline a = CreateTimeline(4);
            SceneAnimationTimeline b = new SceneAnimationTimeline { Id = 5, Duration = 1f };
            b.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position).SetKey(new SceneAnimationKey { Time = 0f, VectorValue = new Vector2F(0f, 0f) });
            b.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position).SetKey(new SceneAnimationKey { Time = 1f, VectorValue = new Vector2F(200f, 0f) });
            SceneAnimationTimelinePlayer weighted = new SceneAnimationTimelinePlayer(scene4);
            Assert.True(weighted.Register(a, out error), error);
            Assert.True(weighted.Register(b, out error), error);
            weighted.Play(4, 0.75f);
            weighted.Play(5, 0.25f);
            weighted.Step(0.5f);
            // 75% of pose A (50) + 25% of pose B (100) = 62.5.
            Assert.InRange(scene4.FindObject(1).Position.X, 61f, 64f);

            SceneAnimationKey blended = SceneAnimationMixer.Blend(
                a.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position),
                b.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position), 0.5f, 0.25f);
            Assert.Equal(62.5f, blended.VectorValue.X, 3);
            Assert.False(weighted.Stop(99) > 0);
        }

        /// <summary>
        /// Tests that flipbook variable durations reverse ping pong and loop
        /// </summary>
        [Fact]
        public void Flipbook_VariableDurationsReversePingPongAndLoop()
        {
            SceneFlipbook flipbook = new SceneFlipbook { LoopMode = SceneAnimationLoopMode.Loop };
            flipbook.Frames.Add(new SceneFlipbookFrame(10, 0.1f));
            flipbook.Frames.Add(new SceneFlipbookFrame(20, 0.2f));
            flipbook.Frames.Add(new SceneFlipbookFrame(30, 0.1f));
            Assert.Equal(0.4f, flipbook.Duration, 3);
            Assert.Equal(10, flipbook.Evaluate(0f));
            Assert.Equal(10, flipbook.Evaluate(0.05f));
            Assert.Equal(20, flipbook.Evaluate(0.15f));
            Assert.Equal(30, flipbook.Evaluate(0.35f));
            Assert.Equal(10, flipbook.Evaluate(0.41f));

            flipbook.Reverse = true;
            Assert.Equal(30, flipbook.Evaluate(0.05f));
            Assert.Equal(20, flipbook.Evaluate(0.15f));
            flipbook.Reverse = false;

            flipbook.LoopMode = SceneAnimationLoopMode.PingPong;
            Assert.Equal(30, flipbook.Evaluate(0.45f));
            Assert.Equal(20, flipbook.Evaluate(0.55f));
            Assert.Equal(10, flipbook.Evaluate(0.75f));
            flipbook.LoopMode = SceneAnimationLoopMode.Once;
            Assert.Equal(30, flipbook.Evaluate(99f));
        }
    }
}
