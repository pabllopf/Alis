using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;
using Alis.Core.Physic.Dynamics;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Verifies the 2D runtime uses the Alis physics, ECS, audio and graphics modules.</summary>
    public class EngineModuleIntegrationTests
    {
        /// <summary>
        /// Creates the scene
        /// </summary>
        /// <returns>The scene</returns>
        private static SceneDocument CreateScene()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Module Integration Scene",
                WorldSize = new Vector2F(1280f, 720f),
                Gravity = 980f
            };
            scene.Objects.Add(new SceneObject
            {
                Id = 1,
                Name = "Ground",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(640f, 680f),
                Size = new Vector2F(1200f, 40f),
                PhysicsEnabled = true,
                Static = true
            });
            scene.Objects.Add(new SceneObject
            {
                Id = 2,
                Name = "Player",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(300f, 300f),
                Size = new Vector2F(48f, 64f),
                PhysicsEnabled = true,
                Static = false,
                Behaviors = new List<SceneBehavior>
                {
                    new SceneBehavior
                    {
                        Name = "Controller",
                        Kind = SceneBehaviorKind.PlayerController,
                        Speed = 120f,
                        JumpSpeed = 300f
                    }
                }
            });
            scene.Objects.Add(new SceneObject
            {
                Id = 3,
                Name = "Marker",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(700f, 200f),
                Size = new Vector2F(30f, 30f),
                PhysicsEnabled = false
            });
            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 1,
                Name = "Test Clip",
                Resource = "Audio/Engine_jump.wav",
                Bus = AudioBus.Effects
            });
            scene.NextId = 4;
            scene.NextAudioClipId = 2;
            return scene;
        }

        /// <summary>
        /// Tests that runtime should use alis physics ecs audio graphics and particle modules
        /// </summary>
        [Fact]
        public void Runtime_ShouldUseAlisPhysicsEcsAudioGraphicsAndParticleModules()
        {
            SceneDocument scene = CreateScene();
            using SceneRuntime runtime = new SceneRuntime(scene);

            Assert.NotNull(runtime.Physics.World);
            Assert.Same(runtime.Physics.World, runtime.PhysicsWorld);
            Assert.IsAssignableFrom<WorldPhysic>(runtime.PhysicsWorld);
            Assert.NotNull(runtime.Audio.Engine);
            Assert.Same(runtime.Audio.Engine, runtime.AudioEngine);
            Assert.NotNull(runtime.Ecs.EcsScene);
            Assert.Same(runtime.Ecs.EcsScene, runtime.EcsWorld);
            Assert.NotNull(runtime.Vfx);

            Assert.Equal(1, runtime.Audio.ClipCount);
            Assert.Equal(4, runtime.Ecs.EntityCount); // 3 scene objects + camera entity
            Assert.Equal(3, runtime.Ecs.RenderableEntityCount);

            EngineModuleSnapshot snapshot = runtime.ModuleStatus();
            Assert.True(snapshot.Available);
            Assert.True(snapshot.AllCoreModulesPresent);
            Assert.Equal("Alis.Core.Physic.WorldPhysic", snapshot.PhysicsModule);
            Assert.Equal("Alis.Core.Ecs.Scene", snapshot.EcsModule);
            Assert.Equal("Alis.Core.Audio.AudioEngine", snapshot.AudioModule);
            Assert.StartsWith("Alis.Core.Graphic", snapshot.GraphicsModule);
            Assert.Equal(runtime.Physics.BodyCount, snapshot.PhysicsBodies);
            Assert.Equal(runtime.Physics.ContactCount, snapshot.PhysicsContacts);
            Assert.Equal(runtime.Ecs.EntityCount, snapshot.EcsEntities);
            Assert.Equal(runtime.Audio.ClipCount, snapshot.AudioClips);
            string summary = snapshot.Describe();
            Assert.Contains("Alis.Core.Physic.WorldPhysic", summary);
            Assert.Contains("Alis.Core.Ecs.Scene", summary);
            Assert.Contains("Alis.Core.Audio.AudioEngine", summary);
            Assert.Contains("Alis.Core.Graphic", summary);
            Assert.True(EngineModuleStatus.VerifyModulesPresent(runtime, out string missing), missing);
            Assert.Equal(string.Empty, missing);

            SceneVfxEmitter emitter = new SceneVfxEmitter
            {
                MaxParticles = 64,
                Duration = 1f,
                Rate = 20f,
                LifeMin = 0.5f,
                LifeMax = 0.5f
            };
            runtime.Vfx.Spawn(emitter, new Vector2F(320f, 240f));
            runtime.Step(0.1f);
            Assert.Equal(1, runtime.Vfx.ActiveEffectCount);
            Assert.True(runtime.Vfx.ActiveParticleCount > 0);
            EngineModuleSnapshot afterStep = runtime.ModuleStatus();
            Assert.Equal(1, afterStep.VfxEffects);
            Assert.True(afterStep.VfxParticles > 0);
        }

        /// <summary>
        /// Tests that physics queries should use alis physic broadphase and ray cast
        /// </summary>
        [Fact]
        public void PhysicsQueries_ShouldUseAlisPhysicBroadphaseAndRayCast()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Query Scene",
                WorldSize = new Vector2F(800f, 600f),
                Gravity = 0f
            };
            scene.Objects.Add(new SceneObject
            {
                Id = 7,
                Name = "Target",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(300f, 300f),
                Size = new Vector2F(100f, 100f),
                PhysicsEnabled = true,
                Static = true
            });
            scene.NextId = 8;
            ScenePhysicsWorld physics = new ScenePhysicsWorld(scene);

            Assert.True(physics.RayCast(new Vector2F(100f, 300f), new Vector2F(500f, 300f), out ScenePhysicsRayHit hit));
            Assert.Equal(7, hit.ObjectId);
            Assert.InRange(hit.Point.X, 240f, 260f);
            Assert.InRange(hit.Fraction, 0.35f, 0.40f);
            Assert.False(physics.RayCast(new Vector2F(100f, 300f), new Vector2F(500f, 300f), out _,
                ignoreObjectId: 7));
            Assert.False(physics.RayCast(new Vector2F(100f, 50f), new Vector2F(500f, 50f), out _));

            List<int> results = new List<int>();
            Assert.Equal(1, physics.QueryAabb(new Vector2F(240f, 240f), new Vector2F(360f, 360f), results));
            Assert.Equal(new[] { 7 }, results);
            Assert.Equal(0, physics.QueryAabb(new Vector2F(600f, 500f), new Vector2F(700f, 550f), results));
            Assert.Empty(results);

            Assert.True(physics.QueryPoint(new Vector2F(300f, 300f), out int objectId));
            Assert.Equal(7, objectId);
            Assert.False(physics.QueryPoint(new Vector2F(50f, 50f), out _));
        }

        /// <summary>
        /// Tests that ecs should sync transforms and query components through alis ecs
        /// </summary>
        [Fact]
        public void Ecs_ShouldSyncTransformsAndQueryComponentsThroughAlisEcs()
        {
            SceneDocument scene = CreateScene();
            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Step(1f / 60f);

            Assert.True(runtime.Ecs.TryGetEntity(2, out GameObject playerEntity));
            ref SceneEcsTransform transform = ref playerEntity.Get<SceneEcsTransform>();
            Assert.Equal(scene.FindObject(2).Position.X, transform.Position.X, 3);
            Assert.True(playerEntity.Has<SceneEcsPlayerTag>());
            Assert.True(playerEntity.Has<SceneEcsRenderableTag>());

            int playerTags = 0;
            GameObjectQueryEnumerator.QueryEnumerable tagged =
                runtime.Ecs.EcsScene.Query<With<SceneEcsPlayerTag>>().EnumerateWithEntities();
            foreach (GameObject _ in tagged)
            {
                playerTags++;
            }

            Assert.Equal(1, playerTags);
            int cameraTags = 0;
            GameObjectQueryEnumerator.QueryEnumerable cameras =
                runtime.Ecs.EcsScene.Query<With<SceneEcsCameraTag>>().EnumerateWithEntities();
            foreach (GameObject _ in cameras)
            {
                cameraTags++;
            }

            Assert.Equal(1, cameraTags);

            SceneObject player = scene.FindObject(2);
            player.Position = new Vector2F(640f, 320f);
            runtime.Ecs.SyncFromScene();
            Assert.Equal(640f, playerEntity.Get<SceneEcsTransform>().Position.X, 3);
            Assert.Equal(320f, playerEntity.Get<SceneEcsTransform>().Position.Y, 3);
        }
    }
}
