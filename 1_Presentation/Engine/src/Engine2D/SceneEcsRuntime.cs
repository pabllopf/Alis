using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;
using EcsWorld = Alis.Core.Ecs.Scene;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>ECS link from an entity to its scene object identifier.</summary>
    public struct SceneEcsLink
    {
        /// <summary>
        /// The object id
        /// </summary>
        public int ObjectId;
    }

    /// <summary>ECS transform snapshot for a scene object.</summary>
    public struct SceneEcsTransform
    {
        /// <summary>
        /// The position
        /// </summary>
        public Vector2F Position;
        /// <summary>
        /// The rotation
        /// </summary>
        public float Rotation;
        /// <summary>
        /// The scale
        /// </summary>
        public Vector2F Scale;
    }

    /// <summary>ECS velocity snapshot for a scene object.</summary>
    public struct SceneEcsVelocity
    {
        /// <summary>
        /// The velocity
        /// </summary>
        public Vector2F Velocity;
        /// <summary>
        /// The angular velocity
        /// </summary>
        public float AngularVelocity;
    }

    /// <summary>ECS render/culling state for a scene object.</summary>
    public struct SceneEcsRenderable
    {
        /// <summary>
        /// The visible
        /// </summary>
        public bool Visible;
        /// <summary>
        /// The culled
        /// </summary>
        public bool Culled;
    }

    /// <summary>ECS camera state component.</summary>
    public struct SceneEcsCamera
    {
        /// <summary>
        /// The enabled
        /// </summary>
        public bool Enabled;
        /// <summary>
        /// The position
        /// </summary>
        public Vector2F Position;
        /// <summary>
        /// The zoom
        /// </summary>
        public float Zoom;
        /// <summary>
        /// The follow object id
        /// </summary>
        public int FollowObjectId;
        /// <summary>
        /// The smoothing
        /// </summary>
        public float Smoothing;
        /// <summary>
        /// The clamp to world
        /// </summary>
        public bool ClampToWorld;
    }

    /// <summary>Marker component for renderable scene entities.</summary>
    public struct SceneEcsRenderableTag
    {
    }

    /// <summary>Marker component for the camera entity.</summary>
    public struct SceneEcsCameraTag
    {
    }

    /// <summary>Marker component for objects with a player controller behavior.</summary>
    public struct SceneEcsPlayerTag
    {
    }

    /// <summary>Marker component for objects with a patrol behavior.</summary>
    public struct SceneEcsPatrolTag
    {
    }

    /// <summary>Marker component for objects with a rotator behavior.</summary>
    public struct SceneEcsRotatorTag
    {
    }

    /// <summary>Marker component for objects with a follow target behavior.</summary>
    public struct SceneEcsFollowTag
    {
    }

    /// <summary>Marker component for objects with an oscillator behavior.</summary>
    public struct SceneEcsOscillatorTag
    {
    }

    /// <summary>Marker component for objects with trigger actions.</summary>
    public struct SceneEcsTriggerTag
    {
    }

    /// <summary>
    ///     Runtime ECS scene linked with the editor's scene objects and gameplay components.
    /// </summary>
    public sealed class SceneEcsRuntime : IDisposable
    {
        /// <summary>
        /// The scene
        /// </summary>
        private readonly SceneDocument _scene;
        /// <summary>
        /// The game object
        /// </summary>
        private readonly Dictionary<int, GameObject> _entities = new Dictionary<int, GameObject>();
        /// <summary>
        /// The camera entity
        /// </summary>
        private GameObject _cameraEntity;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>
        ///     Creates the ECS scene, object entities, behavior tags and camera entity.
        /// </summary>
        public SceneEcsRuntime(SceneDocument scene)
        {
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
            EcsScene = new EcsWorld();
            for (int i = 0; i < _scene.Objects.Count; i++)
            {
                SceneObject sceneObject = _scene.Objects[i];
                if (sceneObject == null)
                {
                    continue;
                }

                SceneWorldTransform world = SceneHierarchy.Resolve(_scene, sceneObject);
                GameObject entity = EcsScene.Create(
                    new SceneEcsLink {ObjectId = sceneObject.Id},
                    new SceneEcsTransform
                    {
                        Position = world.Position,
                        Rotation = world.Rotation,
                        Scale = world.Scale
                    },
                    new SceneEcsVelocity
                    {
                        Velocity = sceneObject.Velocity,
                        AngularVelocity = sceneObject.AngularVelocity
                    },
                    new SceneEcsRenderable {Visible = world.Visible, Culled = false});
                entity.Add(new SceneEcsRenderableTag());
                AddBehaviorTags(entity, sceneObject);
                _entities[sceneObject.Id] = entity;
            }

            SceneCamera2D camera = _scene.Camera ?? new SceneCamera2D();
            _cameraEntity = EcsScene.Create(new SceneEcsCamera
            {
                Enabled = camera.Enabled,
                Position = camera.Position,
                Zoom = camera.Zoom,
                FollowObjectId = camera.FollowObjectId,
                Smoothing = camera.Smoothing,
                ClampToWorld = camera.ClampToWorld
            });
            _cameraEntity.Add(new SceneEcsCameraTag());
        }

        /// <summary>Gets the underlying Alis.Core.Ecs scene.</summary>
        public EcsWorld EcsScene { get; }

        /// <summary>Gets the number of ECS entities in the runtime scene.</summary>
        public int EntityCount => EcsScene.EntityCount;

        /// <summary>Gets the number of entities tagged as renderable through an Alis.Core.Ecs query.</summary>
        public int RenderableEntityCount
        {
            get
            {
                int count = 0;
                GameObjectQueryEnumerator.QueryEnumerable entities =
                    EcsScene.Query<With<SceneEcsRenderableTag>>().EnumerateWithEntities();
                foreach (GameObject _ in entities)
                {
                    count++;
                }

                return count;
            }
        }

        /// <summary>Tries to get the ECS entity linked to a scene object.</summary>
        public bool TryGetEntity(int objectId, out GameObject entity)
        {
            if (_entities.TryGetValue(objectId, out entity))
            {
                return true;
            }

            entity = default;
            return false;
        }

        /// <summary>
        ///     Mirrors scene object transforms and velocities into ECS components.
        /// </summary>
        public void SyncFromScene()
        {
            if (_disposed)
            {
                return;
            }

            foreach (KeyValuePair<int, GameObject> pair in _entities)
            {
                SceneObject sceneObject = _scene.FindObject(pair.Key);
                if (sceneObject == null)
                {
                    continue;
                }

                SceneWorldTransform world = SceneHierarchy.Resolve(_scene, sceneObject);
                ref SceneEcsTransform transform = ref pair.Value.Get<SceneEcsTransform>();
                transform.Position = world.Position;
                transform.Rotation = world.Rotation;
                transform.Scale = world.Scale;

                ref SceneEcsVelocity velocity = ref pair.Value.Get<SceneEcsVelocity>();
                velocity.Velocity = sceneObject.Velocity;
                velocity.AngularVelocity = sceneObject.AngularVelocity;

                ref SceneEcsRenderable renderable = ref pair.Value.Get<SceneEcsRenderable>();
                renderable.Visible = world.Visible;
            }
        }

        /// <summary>
        ///     Disposes the underlying ECS scene.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            EcsScene.Dispose();
            _entities.Clear();
            _disposed = true;
        }

        /// <summary>
        /// Adds the behavior tags using the specified entity
        /// </summary>
        /// <param name="entity">The entity</param>
        /// <param name="sceneObject">The scene object</param>
        private static void AddBehaviorTags(GameObject entity, SceneObject sceneObject)
        {
            if (sceneObject.Behaviors == null)
            {
                return;
            }

            for (int i = 0; i < sceneObject.Behaviors.Count; i++)
            {
                SceneBehavior behavior = sceneObject.Behaviors[i];
                if (behavior == null || !behavior.Enabled)
                {
                    continue;
                }

                switch (behavior.Kind)
                {
                    case SceneBehaviorKind.PlayerController:
                        if (!entity.Has<SceneEcsPlayerTag>())
                        {
                            entity.Add(new SceneEcsPlayerTag());
                        }

                        break;
                    case SceneBehaviorKind.Patrol:
                        if (!entity.Has<SceneEcsPatrolTag>())
                        {
                            entity.Add(new SceneEcsPatrolTag());
                        }

                        break;
                    case SceneBehaviorKind.Rotator:
                        if (!entity.Has<SceneEcsRotatorTag>())
                        {
                            entity.Add(new SceneEcsRotatorTag());
                        }

                        break;
                    case SceneBehaviorKind.FollowTarget:
                        if (!entity.Has<SceneEcsFollowTag>())
                        {
                            entity.Add(new SceneEcsFollowTag());
                        }

                        break;
                    case SceneBehaviorKind.Oscillator:
                        if (!entity.Has<SceneEcsOscillatorTag>())
                        {
                            entity.Add(new SceneEcsOscillatorTag());
                        }

                        break;
                    case SceneBehaviorKind.TriggerActions:
                        if (!entity.Has<SceneEcsTriggerTag>())
                        {
                            entity.Add(new SceneEcsTriggerTag());
                        }

                        break;
                }
            }
        }
    }
}
