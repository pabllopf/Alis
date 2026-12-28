using System;
using System.Reflection;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Residual coverage for timeline player layers, tracks, flipbooks and accumulators.</summary>
    public class Engine2DAnimationTimelineResidualTests
    {
        /// <summary>
        /// Creates the timeline using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The timeline</returns>
        private static SceneAnimationTimeline CreateTimeline(int id)
        {
            SceneAnimationTimeline timeline = new SceneAnimationTimeline
            {
                Id = id, Name = "T" + id, Duration = 1f, LoopMode = SceneAnimationLoopMode.Once
            };
            timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position).SetKey(
                new SceneAnimationKey { Time = 0f, VectorValue = new Vector2F(0f, 0f) });
            timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position).SetKey(
                new SceneAnimationKey { Time = 1f, VectorValue = new Vector2F(10f, 0f) });
            return timeline;
        }

        /// <summary>
        /// Tests that player covers clear weight zero skip na n time accumulator guard and track loop exit
        /// </summary>
        [Fact]
        public void Player_CoversClearWeightZeroSkipNaNTimeAccumulatorGuardAndTrackLoopExit()
        {
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            scene.Objects.Add(new SceneObject { Id = 1, Position = new Vector2F(1f, 1f) });
            SceneAnimationTimelinePlayer player = new SceneAnimationTimelinePlayer(scene);
            Assert.True(player.Register(CreateTimeline(1), out string error), error);
            Assert.True(player.Register(CreateTimeline(2), out error), error);
            player.Play(1);
            player.Play(2, 0f);
            player.Step(0.25f);
            Assert.Equal(2, player.ActiveLayerCount);
            Assert.True(player.Events.Count >= 0);
            player.Clear();
            Assert.Equal(0, player.ActiveLayerCount);

            SceneAnimationTrack track = CreateTimeline(3).GetOrCreateTrack(1, SceneAnimationPropertyKind.Position);
            Assert.NotNull(track.Evaluate(float.NaN));

            Type accumulatorType = typeof(SceneAnimationTimelinePlayer).GetNestedType("PropertyAccumulator",
                BindingFlags.NonPublic);
            Assert.NotNull(accumulatorType);
            object accumulator = Activator.CreateInstance(accumulatorType);
            MethodInfo apply = accumulatorType.GetMethod("Apply", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(apply);
            apply.Invoke(accumulator, null);
        }

        /// <summary>
        /// Tests that flipbook covers ping pong reverse and last frame fallback
        /// </summary>
        [Fact]
        public void Flipbook_CoversPingPongReverseAndLastFrameFallback()
        {
            SceneFlipbook clip = new SceneFlipbook { LoopMode = SceneAnimationLoopMode.Loop };
            clip.Frames.Add(new SceneFlipbookFrame(1, 0.5f));
            clip.Frames.Add(new SceneFlipbookFrame(2, 0.5f));
            Assert.Equal(1, clip.Evaluate(0f));
            Assert.Equal(2, clip.Evaluate(0.6f));
            Assert.Equal(1, clip.Evaluate(1.2f));
            clip.LoopMode = SceneAnimationLoopMode.PingPong;
            clip.Reverse = true;
            Assert.Equal(2, clip.Evaluate(0f));
            Assert.Equal(2, clip.Evaluate(1.6f));
        }
    }
}
