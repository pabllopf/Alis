using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for advanced camera dead-zone, look-ahead, shake, zoom limits, pixel snapping and codec.</summary>
    public class SceneCameraAdvancedTests
    {
        /// <summary>
        /// Adds the target using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="id">The id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The target</returns>
        private static SceneObject AddTarget(SceneDocument scene, int id, float x, float y)
        {
            SceneObject target = new SceneObject { Id = id, Name = "Target", Position = new Vector2F(x, y), PhysicsEnabled = false };
            scene.Objects.Add(target);
            return target;
        }

        /// <summary>
        /// Tests that dead zone keeps camera still until target exits then follows edges
        /// </summary>
        [Fact]
        public void DeadZone_KeepsCameraStillUntilTargetExits_ThenFollowsEdges()
        {
            SceneDocument scene = new SceneDocument { Name = "DeadZone", Gravity = 0f, WorldSize = new Vector2F(2000f, 2000f) };
            SceneObject target = AddTarget(scene, 1, 100f, 100f);
            scene.Camera = new SceneCamera2D
            {
                Position = new Vector2F(100f, 100f),
                Zoom = 1f,
                FollowObjectId = 1,
                Smoothing = 0f,
                ClampToWorld = false,
                DeadZoneSize = new Vector2F(100f, 60f)
            };

            using (SceneRuntime runtime = new SceneRuntime(scene))
            {
                target.Position = new Vector2F(130f, 110f);
                runtime.Step(0.05f);
                Assert.Equal(100f, scene.Camera.Position.X, 3);
                Assert.Equal(100f, scene.Camera.Position.Y, 3);

                target.Position = new Vector2F(200f, 140f);
                runtime.Step(0.05f);
                Assert.Equal(150f, scene.Camera.Position.X, 3);
                Assert.Equal(110f, scene.Camera.Position.Y, 3);
            }
        }

        /// <summary>
        /// Tests that look ahead offsets by velocity and clamps max distance
        /// </summary>
        [Fact]
        public void LookAhead_OffsetsByVelocity_AndClampsMaxDistance()
        {
            SceneDocument scene = new SceneDocument { Name = "LookAhead", Gravity = 0f };
            SceneObject target = AddTarget(scene, 1, 100f, 100f);
            target.Velocity = new Vector2F(200f, 0f);
            scene.Camera = new SceneCamera2D
            {
                Position = new Vector2F(100f, 100f),
                Zoom = 1f,
                FollowObjectId = 1,
                Smoothing = 0f,
                ClampToWorld = false,
                LookAheadTime = 0.25f,
                MaxLookAhead = 20f
            };

            using (SceneRuntime runtime = new SceneRuntime(scene))
            {
                runtime.Step(0.05f);
                Assert.Equal(120f, scene.Camera.Position.X, 3);
                Assert.Equal(100f, scene.Camera.Position.Y, 3);
            }

            scene.Camera.MaxLookAhead = 100f;
            using (SceneRuntime runtime = new SceneRuntime(scene))
            {
                runtime.Step(0.05f);
                Assert.Equal(150f, scene.Camera.Position.X, 3);
            }
        }

        /// <summary>
        /// Tests that shake is deterministic bounded and decays to zero
        /// </summary>
        [Fact]
        public void Shake_IsDeterministicBoundedAndDecaysToZero()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Shake",
                Gravity = 0f,
                Camera = new SceneCamera2D
                {
                    Position = new Vector2F(50f, 50f),
                    Zoom = 1f,
                    ClampToWorld = false,
                    Trauma = 1f,
                    ShakeMaxOffset = 12f,
                    ShakeDecay = 2f
                }
            };

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Step(0.02f);
            Vector2F offset = runtime.Camera.CurrentShakeOffset;
            float magnitude = EngineMathF.Sqrt(offset.X * offset.X + offset.Y * offset.Y);
            Assert.True(magnitude > 0.01f);
            Assert.True(magnitude <= 12.01f);
            Assert.True(runtime.GetCameraView(out Vector2F center, out _));
            Assert.Equal(50f + offset.X, center.X, 3);
            Assert.Equal(50f + offset.Y, center.Y, 3);

            for (int i = 0; i < 100; i++)
            {
                runtime.Step(0.05f);
            }

            Assert.Equal(0f, scene.Camera.Trauma, 4);
            Assert.Equal(default, runtime.Camera.CurrentShakeOffset);
            Assert.True(runtime.GetCameraView(out center, out _));
            Assert.Equal(50f, center.X, 3);
            Assert.Equal(50f, center.Y, 3);
        }

        /// <summary>
        /// Tests that zoom limits and pixel snap are applied by runtime view
        /// </summary>
        [Fact]
        public void ZoomLimitsAndPixelSnap_AreAppliedByRuntimeView()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "ZoomSnap",
                Gravity = 0f,
                Camera = new SceneCamera2D
                {
                    Position = new Vector2F(10.4f, 20.6f),
                    Zoom = 100f,
                    MinZoom = 0.5f,
                    MaxZoom = 4f,
                    PixelSnap = true,
                    ClampToWorld = false
                }
            };

            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Step(0.01f);
            Assert.Equal(4f, scene.Camera.Zoom, 4);
            Assert.True(runtime.GetCameraView(out Vector2F center, out float zoom));
            Assert.Equal(4f, zoom, 4);
            Assert.Equal(10.5f, center.X, 4);
            Assert.Equal(20.5f, center.Y, 4);

            scene.Camera.PixelSnap = false;
            Assert.True(runtime.GetCameraView(out center, out _));
            Assert.Equal(10.4f, center.X, 4);
            Assert.Equal(20.6f, center.Y, 4);
        }

        /// <summary>
        /// Tests that codec round trips advanced camera and collision settings
        /// </summary>
        [Fact]
        public void Codec_RoundTripsAdvancedCameraAndCollisionSettings()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "RoundTrip",
                Camera = new SceneCamera2D
                {
                    Position = new Vector2F(12f, 34f),
                    Zoom = 2f,
                    FollowObjectId = 7,
                    DeadZoneSize = new Vector2F(80f, 40f),
                    LookAheadTime = 0.3f,
                    MaxLookAhead = 90f,
                    Trauma = 0.5f,
                    ShakeDecay = 2.5f,
                    ShakeMaxOffset = 18f,
                    MinZoom = 0.25f,
                    MaxZoom = 8f,
                    PixelSnap = true
                }
            };
            scene.Objects.Add(new SceneObject
            {
                Id = 7,
                Name = "LayerObject",
                CollisionCategories = 0x00000002u,
                CollisionMask = 0x00000005u,
                CollisionGroup = -3
            });

            string json = SceneDocumentCodec.Serialize(scene);
            Assert.True(SceneDocumentCodec.TryDeserialize(json, out SceneDocument restored));
            Assert.Equal(80f, restored.Camera.DeadZoneSize.X, 3);
            Assert.Equal(40f, restored.Camera.DeadZoneSize.Y, 3);
            Assert.Equal(0.3f, restored.Camera.LookAheadTime, 3);
            Assert.Equal(90f, restored.Camera.MaxLookAhead, 3);
            Assert.Equal(0.5f, restored.Camera.Trauma, 3);
            Assert.Equal(2.5f, restored.Camera.ShakeDecay, 3);
            Assert.Equal(18f, restored.Camera.ShakeMaxOffset, 3);
            Assert.Equal(0.25f, restored.Camera.MinZoom, 3);
            Assert.Equal(8f, restored.Camera.MaxZoom, 3);
            Assert.True(restored.Camera.PixelSnap);
            SceneObject restoredObject = restored.FindObject(7);
            Assert.Equal(0x00000002u, restoredObject.CollisionCategories);
            Assert.Equal(0x00000005u, restoredObject.CollisionMask);
            Assert.Equal(-3, restoredObject.CollisionGroup);
        }
    }
}
