using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for skeleton hierarchy validation, FK, bind pose, two-bone IK and CPU skinning.</summary>
    public class SceneSkeletonTests
    {
        /// <summary>
        /// Creates the skeleton
        /// </summary>
        /// <returns>The skeleton</returns>
        private static SceneSkeleton CreateSkeleton()
        {
            SceneSkeleton skeleton = new SceneSkeleton { Name = "Arm" };
            Assert.True(skeleton.TryAddBone(new SceneBone
            {
                Id = 1, Name = "Upper", ParentId = 0, LocalPosition = new Vector2F(0f, 0f), Length = 10f
            }, out string error), error);
            Assert.True(skeleton.TryAddBone(new SceneBone
            {
                Id = 2, Name = "Lower", ParentId = 1, LocalPosition = new Vector2F(10f, 0f), Length = 10f
            }, out error), error);
            Assert.True(skeleton.TryAddBone(new SceneBone
            {
                Id = 3, Name = "Tip", ParentId = 2, LocalPosition = new Vector2F(10f, 0f), Length = 5f
            }, out error), error);
            skeleton.Slots.Add(new SceneSkeletonSlot { Name = "Body", Attachment = "torso", Order = 2 });
            skeleton.Slots.Add(new SceneSkeletonSlot { Name = "Arm", Attachment = "arm", Order = 1 });
            return skeleton;
        }

        /// <summary>
        /// Tests that hierarchy rejects invalid parents duplicates and cycles
        /// </summary>
        [Fact]
        public void Hierarchy_RejectsInvalidParentsDuplicatesAndCycles()
        {
            SceneSkeleton skeleton = CreateSkeleton();
            Assert.False(skeleton.TryAddBone(new SceneBone { Id = 1 }, out string error));
            Assert.Contains("Duplicate", error);
            Assert.False(skeleton.TryAddBone(new SceneBone { Id = 9, ParentId = 77 }, out error));
            Assert.Contains("does not exist", error);
            Assert.False(skeleton.TryAddBone(new SceneBone { Id = 0 }, out error));
            Assert.False(skeleton.TryAddBone(new SceneBone { Id = 10, ParentId = 1, LocalScale = new Vector2F(0f, 1f) }, out error));
            Assert.False(skeleton.TrySetParent(1, 2, out error));
            Assert.Contains("cycle", error);
            Assert.False(skeleton.TrySetParent(1, 1, out error));
            Assert.False(skeleton.TrySetParent(9, 1, out error));
            Assert.True(skeleton.TrySetParent(3, 0, out error), error);
            Assert.Equal(0, skeleton.FindBone(3).ParentId);
            Assert.NotNull(skeleton.FindBone(2));
            Assert.Null(skeleton.FindBone(99));
            Assert.True(skeleton.TrySetParent(3, 2, out error), error);
            List<string> diagnostics = new List<string>();
            Assert.True(skeleton.RemoveBone(2, diagnostics));
            Assert.NotEmpty(diagnostics);
            Assert.Equal(0, skeleton.FindBone(3).ParentId);
            Assert.False(skeleton.RemoveBone(2));
        }

        /// <summary>
        /// Tests that forward kinematics bind pose and clone are deterministic
        /// </summary>
        [Fact]
        public void ForwardKinematics_BindPoseAndCloneAreDeterministic()
        {
            SceneSkeleton skeleton = CreateSkeleton();
            SceneSkeletonPose pose = SceneSkeletonPose.EvaluateFk(skeleton);
            Assert.Equal(new Vector2F(0f, 0f), pose[1].Position);
            Assert.Equal(new Vector2F(10f, 0f), pose[2].Position);
            Assert.Equal(new Vector2F(20f, 0f), pose[3].Position);
            Assert.Equal(new Vector2F(30f, 0f), pose[3].GetTip(10f));

            skeleton.FindBone(1).LocalRotation = 90f;
            pose = SceneSkeletonPose.EvaluateFk(skeleton);
            Assert.Equal(0f, pose[2].Position.X, 3);
            Assert.Equal(10f, pose[2].Position.Y, 3);
            Assert.Equal(0f, pose[3].Position.X, 3);
            Assert.Equal(20f, pose[3].Position.Y, 3);

            skeleton.FindBone(2).LocalRotation = 90f;
            pose = SceneSkeletonPose.EvaluateFk(skeleton);
            Assert.Equal(-10f, pose[3].Position.X, 3);
            Assert.Equal(10f, pose[3].Position.Y, 3);

            skeleton.CaptureBindPose();
            Assert.True(skeleton.HasBindPose);
            skeleton.FindBone(1).LocalRotation = 45f;
            skeleton.FindBone(2).LocalPosition = new Vector2F(99f, 0f);
            skeleton.ApplyBindPose();
            Assert.Equal(90f, skeleton.FindBone(1).LocalRotation);
            Assert.Equal(new Vector2F(10f, 0f), skeleton.FindBone(2).LocalPosition);

            skeleton.FindBone(1).LocalScale = new Vector2F(-1f, 1f);
            pose = SceneSkeletonPose.EvaluateFk(skeleton);
            Assert.False(float.IsNaN(pose[3].Position.X) || float.IsNaN(pose[3].Position.Y));
            Assert.True(pose.Count == 3);
            Assert.True(pose.Contains(1));
            Assert.True(pose.TryGetPose(1, out SceneBonePose _));

            SceneSkeleton clone = skeleton.Clone();
            Assert.Equal(skeleton.Bones.Count, clone.Bones.Count);
            Assert.True(clone.HasBindPose);
            Assert.Equal(skeleton.Slots.Count, clone.Slots.Count);
            clone.FindBone(1).LocalRotation = 12f;
            Assert.Equal(90f, skeleton.FindBone(1).LocalRotation);
        }

        /// <summary>
        /// Tests that two bone ik reaches clamps bends and stays finite
        /// </summary>
        [Fact]
        public void TwoBoneIk_ReachesClampsBendsAndStaysFinite()
        {
            SceneSkeleton skeleton = CreateSkeleton();
            SceneSkeletonPose pose = SceneSkeletonPose.EvaluateFk(skeleton);
            Vector2F target = new Vector2F(10f, 10f);
            SceneTwoBoneIkResult result = SceneSkeletonSolver.SolveTwoBoneIk(skeleton, pose, 1, 2, target, 1f);
            Assert.True(result.Reached);
            Assert.False(result.Clamped);
            Assert.True(result.IsFinite);
            Assert.InRange(result.Error, 0f, 0.01f);
            Assert.InRange(result.EndPosition.X, 9.99f, 10.01f);
            Assert.InRange(result.EndPosition.Y, 9.99f, 10.01f);

            SceneTwoBoneIkResult flipped = SceneSkeletonSolver.SolveTwoBoneIk(skeleton, pose, 1, 2, target, -1f);
            Assert.True(flipped.Reached);
            Assert.NotEqual(result.UpperWorldRotation, flipped.UpperWorldRotation);
            Assert.InRange(flipped.Error, 0f, 0.01f);

            // Unreachable target clamps to chain length and never produces NaN.
            SceneTwoBoneIkResult far = SceneSkeletonSolver.SolveTwoBoneIk(skeleton, pose, 1, 2,
                new Vector2F(100f, 0f), 1f, applyToPose: true);
            Assert.False(far.Reached);
            Assert.True(far.Clamped);
            Assert.True(far.IsFinite);
            Assert.InRange(System.MathF.Sqrt(far.EndPosition.X * far.EndPosition.X + far.EndPosition.Y * far.EndPosition.Y), 19.99f, 20.01f);
            Assert.True(pose.TryGetPose(2, out SceneBonePose lower));
            Assert.True(lower.Position.X > 0f);
            Assert.InRange(lower.Position.Y, -0.1f, 0.1f);

            // Too-close target clamps to minimum reach.
            SceneTwoBoneIkResult tooClose = SceneSkeletonSolver.SolveTwoBoneIk(skeleton, SceneSkeletonPose.EvaluateFk(skeleton),
                1, 2, new Vector2F(0f, 0f), 1f);
            Assert.True(tooClose.Clamped);
            Assert.True(tooClose.IsFinite);

            // Missing bones report non-finite diagnostic result.
            SceneTwoBoneIkResult missing = SceneSkeletonSolver.SolveTwoBoneIk(skeleton, pose, 1, 99, target);
            Assert.False(missing.IsFinite);
            Assert.False(SceneSkeletonSolver.SolveTwoBoneIk(null, null, 1, 2, target).IsFinite);
        }

        /// <summary>
        /// Tests that skinning normalizes weights limits influences and diagnoses fallback
        /// </summary>
        [Fact]
        public void Skinning_NormalizesWeightsLimitsInfluencesAndDiagnosesFallback()
        {
            SceneSkeleton skeleton = CreateSkeleton();
            skeleton.CaptureBindPose();
            SceneSkinMesh mesh = new SceneSkinMesh(skeleton);
            mesh.Vertices.Add(new SceneSkinVertex
            {
                BindPosition = new Vector2F(5f, 0f),
                Weights = { new SceneSkinWeight(1, 1f) }
            });
            SceneSkeletonPose pose = SceneSkeletonPose.EvaluateFk(skeleton);
            pose.Set(1, new Vector2F(0f, 0f), 90f, new Vector2F(1f, 1f));
            List<string> diagnostics = new List<string>();
            List<Vector2F> skinned = mesh.Skin(pose, diagnostics);
            Assert.Single(skinned);
            Assert.Equal(0f, skinned[0].X, 3);
            Assert.Equal(5f, skinned[0].Y, 3);
            Assert.Empty(diagnostics);

            // Two equal influences blend between bone transforms; weights normalize.
            mesh.Vertices.Clear();
            mesh.Vertices.Add(new SceneSkinVertex
            {
                BindPosition = new Vector2F(10f, 0f),
                Weights = { new SceneSkinWeight(1, 3f), new SceneSkinWeight(2, 1f) }
            });
            SceneSkeletonPose pose2 = SceneSkeletonPose.EvaluateFk(skeleton);
            pose2.Set(1, new Vector2F(0f, 0f), 0f, new Vector2F(1f, 1f));
            pose2.Set(2, new Vector2F(10f, 10f), 0f, new Vector2F(1f, 1f));
            List<Vector2F> blended = mesh.Skin(pose2);
            Assert.Equal(new Vector2F(10f, 2.5f), blended[0]);

            // MaxInfluences keeps only the strongest weight.
            mesh.MaxInfluences = 1;
            blended = mesh.Skin(pose2);
            Assert.Equal(new Vector2F(10f, 0f), blended[0]);

            // Zero / invalid weights fall back to bind position with diagnostics.
            mesh.MaxInfluences = 4;
            mesh.Vertices.Clear();
            mesh.Vertices.Add(new SceneSkinVertex
            {
                BindPosition = new Vector2F(7f, 8f),
                Weights = { new SceneSkinWeight(1, 0f), new SceneSkinWeight(99, 1f) }
            });
            diagnostics.Clear();
            List<Vector2F> fallback = mesh.Skin(pose2, diagnostics);
            Assert.Equal(new Vector2F(7f, 8f), fallback[0]);
            Assert.Equal(2, diagnostics.Count);
            Assert.Contains(diagnostics, d => d.Contains("missing bone 99"));
            Assert.Contains(diagnostics, d => d.Contains("no valid weights"));

            mesh.Vertices.Clear();
            mesh.Vertices.Add(new SceneSkinVertex
            {
                BindPosition = new Vector2F(1f, 2f),
                Weights = { new SceneSkinWeight(1, -1f), new SceneSkinWeight(2, 0f) }
            });
            diagnostics.Clear();
            fallback = mesh.Skin(pose2, diagnostics);
            Assert.Equal(new Vector2F(1f, 2f), fallback[0]);
            Assert.NotEmpty(diagnostics);
            Assert.Throws<System.ArgumentNullException>(() => mesh.Skin(null));
            Assert.Throws<System.ArgumentNullException>(() => new SceneSkinMesh(null));
        }
    }
}
