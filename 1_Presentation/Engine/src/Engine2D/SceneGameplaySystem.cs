using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Runtime gameplay system executing built-in behaviors, input actions and trigger scripts.
    /// </summary>
    public sealed class SceneGameplaySystem
    {
        /// <summary>
        /// The behavior state class
        /// </summary>
        private sealed class BehaviorState
        {
            /// <summary>
            /// The origin
            /// </summary>
            public Vector2F Origin;
            /// <summary>
            /// The direction
            /// </summary>
            public int Direction = 1;
            /// <summary>
            /// The elapsed
            /// </summary>
            public float Elapsed;
            /// <summary>
            /// The initialized
            /// </summary>
            public bool Initialized;
        }

        /// <summary>
        /// The behavior state
        /// </summary>
        private readonly Dictionary<long, BehaviorState> _states = new Dictionary<long, BehaviorState>();

        /// <summary>Gets the number of actions executed during the last frame.</summary>
        public int LastActionsExecuted { get; private set; }

        /// <summary>Gets the number of behavior updates performed during the last frame.</summary>
        public int LastBehaviorUpdates { get; private set; }

        /// <summary>Gets the number of trigger events processed during the last frame.</summary>
        public int LastTriggerEvents { get; private set; }

        /// <summary>
        ///     Resets behavior runtime state.
        /// </summary>
        public void Reset()
        {
            _states.Clear();
            LastActionsExecuted = 0;
            LastBehaviorUpdates = 0;
            LastTriggerEvents = 0;
        }

        /// <summary>
        ///     Runs input-driven behaviors before the physics step.
        /// </summary>
        public void Step(SceneRuntime runtime, float deltaTime)
        {
            LastActionsExecuted = 0;
            LastBehaviorUpdates = 0;
            LastTriggerEvents = 0;
            if (runtime == null)
            {
                return;
            }

            ProcessTagged<SceneEcsPlayerTag>(runtime, SceneBehaviorKind.PlayerController, deltaTime);
            ProcessTagged<SceneEcsPatrolTag>(runtime, SceneBehaviorKind.Patrol, deltaTime);
            ProcessTagged<SceneEcsRotatorTag>(runtime, SceneBehaviorKind.Rotator, deltaTime);
            ProcessTagged<SceneEcsFollowTag>(runtime, SceneBehaviorKind.FollowTarget, deltaTime);
            ProcessTagged<SceneEcsOscillatorTag>(runtime, SceneBehaviorKind.Oscillator, deltaTime);
        }

        /// <summary>
        ///     Executes trigger action behaviors for trigger enter events produced by physics.
        /// </summary>
        public void ProcessTriggerEvents(SceneRuntime runtime)
        {
            if (runtime == null || runtime.Physics == null)
            {
                return;
            }

            IReadOnlyList<ScenePhysicsTriggerEvent> triggerEvents = runtime.Physics.TriggerEvents;
            if (triggerEvents.Count == 0)
            {
                return;
            }

            GameObjectQueryEnumerator.QueryEnumerable triggerEntities =
                runtime.Ecs.EcsScene.Query<With<SceneEcsTriggerTag>>().EnumerateWithEntities();
            foreach (GameObject entity in triggerEntities)
            {
                ref SceneEcsLink link = ref entity.Get<SceneEcsLink>();
                SceneObject sceneObject = runtime.Scene.FindObject(link.ObjectId);
                if (sceneObject == null || sceneObject.Behaviors == null ||
                    !SceneHierarchy.IsActiveInHierarchy(runtime.Scene, sceneObject))
                {
                    continue;
                }

                for (int e = 0; e < triggerEvents.Count; e++)
                {
                    ScenePhysicsTriggerEvent triggerEvent = triggerEvents[e];
                    if (!triggerEvent.Entered)
                    {
                        continue;
                    }

                    int otherId = triggerEvent.BodyAId == sceneObject.Id
                        ? triggerEvent.BodyBId
                        : triggerEvent.BodyBId == sceneObject.Id ? triggerEvent.BodyAId : 0;
                    if (otherId == 0)
                    {
                        continue;
                    }

                    for (int i = 0; i < sceneObject.Behaviors.Count; i++)
                    {
                        SceneBehavior behavior = sceneObject.Behaviors[i];
                        if (behavior == null ||
                            !behavior.Enabled ||
                            behavior.Kind != SceneBehaviorKind.TriggerActions)
                        {
                            continue;
                        }

                        if (behavior.TargetObjectId != 0 && behavior.TargetObjectId != otherId)
                        {
                            continue;
                        }

                        LastTriggerEvents++;
                        ExecuteActions(runtime, sceneObject, behavior.Actions);
                    }
                }
            }
        }

        /// <summary>
        /// Processes the tagged using the specified runtime
        /// </summary>
        /// <typeparam name="TComponent">The component</typeparam>
        /// <param name="runtime">The runtime</param>
        /// <param name="kind">The kind</param>
        /// <param name="deltaTime">The delta time</param>
        private void ProcessTagged<TComponent>(SceneRuntime runtime, SceneBehaviorKind kind, float deltaTime)
            where TComponent : struct
        {
            GameObjectQueryEnumerator.QueryEnumerable entities =
                runtime.Ecs.EcsScene.Query<With<TComponent>>().EnumerateWithEntities();
            foreach (GameObject entity in entities)
            {
                ref SceneEcsLink link = ref entity.Get<SceneEcsLink>();
                SceneObject sceneObject = runtime.Scene.FindObject(link.ObjectId);
                if (sceneObject == null || sceneObject.Behaviors == null ||
                    !SceneHierarchy.IsActiveInHierarchy(runtime.Scene, sceneObject))
                {
                    continue;
                }

                for (int i = 0; i < sceneObject.Behaviors.Count; i++)
                {
                    SceneBehavior behavior = sceneObject.Behaviors[i];
                    if (behavior == null || !behavior.Enabled || behavior.Kind != kind)
                    {
                        continue;
                    }

                    ProcessBehavior(runtime, sceneObject, behavior, i, deltaTime);
                    LastBehaviorUpdates++;
                }
            }
        }

        /// <summary>
        /// Processes the behavior using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="behavior">The behavior</param>
        /// <param name="behaviorIndex">The behavior index</param>
        /// <param name="deltaTime">The delta time</param>
        private void ProcessBehavior(SceneRuntime runtime, SceneObject sceneObject, SceneBehavior behavior, int behaviorIndex, float deltaTime)
        {
            BehaviorState state = GetState(sceneObject.Id, behaviorIndex);
            switch (behavior.Kind)
            {
                case SceneBehaviorKind.PlayerController:
                    UpdatePlayerController(runtime, sceneObject, behavior, deltaTime);
                    break;
                case SceneBehaviorKind.Patrol:
                    UpdatePatrol(runtime, sceneObject, behavior, state, deltaTime);
                    break;
                case SceneBehaviorKind.Rotator:
                    UpdateRotator(runtime, sceneObject, behavior, deltaTime);
                    break;
                case SceneBehaviorKind.FollowTarget:
                    UpdateFollowTarget(runtime, sceneObject, behavior, deltaTime);
                    break;
                case SceneBehaviorKind.Oscillator:
                    UpdateOscillator(runtime, sceneObject, behavior, state, deltaTime);
                    break;
            }
        }

        /// <summary>
        /// Updates the player controller using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="behavior">The behavior</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePlayerController(SceneRuntime runtime, SceneObject sceneObject, SceneBehavior behavior, float deltaTime)
        {
            float speed = EngineMathF.Abs(Sanitize(behavior.Speed, 150f));
            float jump = EngineMathF.Abs(Sanitize(behavior.JumpSpeed, 420f));
            SceneInputSystem input = runtime.Input;
            float moveX = input != null ? input.MoveX : 0f;
            float moveY = input != null ? input.MoveY : 0f;
            bool jumpPressed = input != null && input.JumpPressed;

            if (runtime.Physics != null && runtime.Physics.TryGetBody(sceneObject.Id, out _))
            {
                runtime.Physics.GetLinearVelocity(sceneObject.Id, out Vector2F velocity);
                float targetVx = moveX * speed;
                float targetVy = jumpPressed ? -jump : velocity.Y;
                runtime.Physics.SetLinearVelocity(sceneObject.Id, new Vector2F(targetVx, targetVy));
                if (!jumpPressed)
                {
                    // Preserve vertical physics velocity while allowing horizontal control.
                    sceneObject.Velocity = new Vector2F(targetVx, velocity.Y);
                }
            }
            else
            {
                Vector2F worldDelta = new Vector2F(
                    moveX * speed * deltaTime,
                    moveY * speed * deltaTime - (jumpPressed ? jump * deltaTime : 0f));
                Vector2F localDelta = SceneHierarchy.WorldDeltaToLocalDelta(runtime.Scene, sceneObject, worldDelta);
                sceneObject.Position = new Vector2F(
                    sceneObject.Position.X + localDelta.X,
                    sceneObject.Position.Y + localDelta.Y);
                sceneObject.Velocity = new Vector2F(moveX * speed, moveY * speed);
            }

            if (input != null && (input.ActionPressed || input.FirePressed))
            {
                ExecuteActions(runtime, sceneObject, behavior.Actions);
            }
        }

        /// <summary>
        /// Updates the patrol using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="behavior">The behavior</param>
        /// <param name="state">The state</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePatrol(SceneRuntime runtime, SceneObject sceneObject, SceneBehavior behavior, BehaviorState state, float deltaTime)
        {
            if (!state.Initialized)
            {
                state.Origin = sceneObject.Position;
                state.Direction = 1;
                state.Initialized = true;
            }

            float speed = EngineMathF.Abs(Sanitize(behavior.Speed, 120f));
            float range = EngineMathF.Max(1f, EngineMathF.Abs(Sanitize(behavior.Range, 100f)));
            if (speed <= 0f)
            {
                return;
            }

            if (sceneObject.Position.X >= state.Origin.X + range)
            {
                state.Direction = -1;
            }
            else if (sceneObject.Position.X <= state.Origin.X - range)
            {
                state.Direction = 1;
            }

            if (runtime.Physics != null && runtime.Physics.TryGetBody(sceneObject.Id, out _))
            {
                runtime.Physics.GetLinearVelocity(sceneObject.Id, out Vector2F velocity);
                runtime.Physics.SetLinearVelocity(sceneObject.Id, new Vector2F(state.Direction * speed, velocity.Y));
            }
            else
            {
                float nextX = sceneObject.Position.X + state.Direction * speed * deltaTime;
                if (nextX > state.Origin.X + range)
                {
                    nextX = state.Origin.X + range;
                    state.Direction = -1;
                }
                else if (nextX < state.Origin.X - range)
                {
                    nextX = state.Origin.X - range;
                    state.Direction = 1;
                }

                sceneObject.Position = new Vector2F(nextX, sceneObject.Position.Y);
                sceneObject.Velocity = new Vector2F(state.Direction * speed, 0f);
            }
        }

        /// <summary>
        /// Updates the rotator using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="behavior">The behavior</param>
        /// <param name="deltaTime">The delta time</param>
        private static void UpdateRotator(SceneRuntime runtime, SceneObject sceneObject, SceneBehavior behavior, float deltaTime)
        {
            float angularSpeed = Sanitize(behavior.Speed, 90f);
            if (angularSpeed == 0f)
            {
                return;
            }

            float rotation = sceneObject.Rotation + angularSpeed * deltaTime;
            sceneObject.Rotation = rotation;
            sceneObject.AngularVelocity = angularSpeed;
            if (runtime.Physics != null)
            {
                SceneWorldTransform world = SceneHierarchy.Resolve(runtime.Scene, sceneObject);
                runtime.Physics.SetBodyTransform(sceneObject.Id, world.Position, world.Rotation);
            }
        }

        /// <summary>
        /// Updates the follow target using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="behavior">The behavior</param>
        /// <param name="deltaTime">The delta time</param>
        private static void UpdateFollowTarget(SceneRuntime runtime, SceneObject sceneObject, SceneBehavior behavior, float deltaTime)
        {
            SceneObject target = runtime.Scene.FindObject(behavior.TargetObjectId);
            if (target == null)
            {
                return;
            }

            float speed = EngineMathF.Abs(Sanitize(behavior.Speed, 120f));
            if (speed <= 0f)
            {
                return;
            }

            Vector2F targetWorld = SceneHierarchy.GetWorldPosition(runtime.Scene, target);
            Vector2F selfWorld = SceneHierarchy.GetWorldPosition(runtime.Scene, sceneObject);
            Vector2F delta = new Vector2F(targetWorld.X - selfWorld.X, targetWorld.Y - selfWorld.Y);
            float distance = EngineMathF.Sqrt(delta.X * delta.X + delta.Y * delta.Y);
            if (distance <= 0.0001f)
            {
                sceneObject.Velocity = Vector2F.Zero;
                if (runtime.Physics != null)
                {
                    runtime.Physics.SetLinearVelocity(sceneObject.Id, Vector2F.Zero);
                }

                return;
            }

            Vector2F direction = new Vector2F(delta.X / distance, delta.Y / distance);
            Vector2F velocity = new Vector2F(direction.X * speed, direction.Y * speed);
            if (runtime.Physics != null && runtime.Physics.TryGetBody(sceneObject.Id, out _))
            {
                runtime.Physics.SetLinearVelocity(sceneObject.Id, velocity);
            }
            else
            {
                float step = EngineMathF.Min(distance, speed * deltaTime);
                Vector2F localStep = SceneHierarchy.WorldDeltaToLocalDelta(runtime.Scene, sceneObject,
                    new Vector2F(direction.X * step, direction.Y * step));
                sceneObject.Position = new Vector2F(
                    sceneObject.Position.X + localStep.X,
                    sceneObject.Position.Y + localStep.Y);
                sceneObject.Velocity = velocity;
            }
        }

        /// <summary>
        /// Updates the oscillator using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="behavior">The behavior</param>
        /// <param name="state">The state</param>
        /// <param name="deltaTime">The delta time</param>
        private static void UpdateOscillator(SceneRuntime runtime, SceneObject sceneObject, SceneBehavior behavior, BehaviorState state, float deltaTime)
        {
            if (!state.Initialized)
            {
                state.Origin = sceneObject.Position;
                state.Elapsed = 0f;
                state.Initialized = true;
            }

            state.Elapsed += deltaTime;
            float frequency = EngineMathF.Abs(Sanitize(behavior.Frequency, 1f));
            float range = Sanitize(behavior.Range, 100f);
            float phase = state.Elapsed * EngineMathF.PI * 2f * frequency;
            float offsetX = EngineMathF.Sin(phase) * range;
            Vector2F position = new Vector2F(state.Origin.X + offsetX, state.Origin.Y);
            Vector2F velocity = new Vector2F(EngineMathF.Cos(phase) * EngineMathF.PI * 2f * frequency * range, 0f);

            sceneObject.Position = position;
            sceneObject.Velocity = velocity;
            if (runtime.Physics != null && runtime.Physics.TryGetBody(sceneObject.Id, out _))
            {
                SceneWorldTransform world = SceneHierarchy.Resolve(runtime.Scene, sceneObject);
                runtime.Physics.SetBodyTransform(sceneObject.Id, world.Position, world.Rotation);
            }
        }

        /// <summary>
        ///     Executes a single gameplay action, used by behaviors and node-script action nodes.
        /// </summary>
        public bool ExecuteAction(SceneRuntime runtime, SceneObject owner, SceneAction action)
        {
            if (runtime == null || action == null)
            {
                return false;
            }

            SceneObject target = action.TargetObjectId > 0
                ? runtime.Scene.FindObject(action.TargetObjectId)
                : owner;
            switch (action.Kind)
            {
                case SceneActionKind.PlayAudio:
                    if (action.ClipId > 0)
                    {
                        if (target != null && target.AudioSpatial)
                        {
                            runtime.Audio.PlayClipAt(action.ClipId,
                                SceneHierarchy.GetWorldPosition(runtime.Scene, target), 1f, target.AudioMaxDistance);
                        }
                        else
                        {
                            runtime.Audio.PlayClip(action.ClipId, 1f);
                        }
                    }
                    else if (target != null)
                    {
                        runtime.Audio.PlayObject(target);
                    }

                    break;
                case SceneActionKind.PlayAnimation:
                    if (target != null)
                    {
                        if (action.ClipId > 0)
                        {
                            runtime.Animation.Play(target.Id, action.ClipId);
                        }
                        else
                        {
                            runtime.Animation.Play(target.Id);
                        }
                    }

                    break;
                case SceneActionKind.SetVelocity:
                    if (target != null)
                    {
                        target.Velocity = action.Value;
                        if (runtime.Physics != null)
                        {
                            runtime.Physics.SetLinearVelocity(target.Id, action.Value);
                        }
                    }

                    break;
                case SceneActionKind.ApplyImpulse:
                    if (target != null && runtime.Physics != null)
                    {
                        runtime.Physics.ApplyLinearImpulse(target.Id, action.Value);
                    }

                    break;
                case SceneActionKind.SetActive:
                    if (target != null)
                    {
                        target.Active = action.BoolValue;
                        if (runtime.Physics != null)
                        {
                            runtime.Physics.SetBodyActive(target.Id, action.BoolValue);
                        }
                    }

                    break;
                case SceneActionKind.Destroy:
                    if (target != null)
                    {
                        target.Active = false;
                        target.Visible = false;
                        if (runtime.Physics != null)
                        {
                            runtime.Physics.SetBodyActive(target.Id, false);
                        }
                    }

                    break;
            }

            LastActionsExecuted++;
            return true;
        }

        /// <summary>
        /// Executes the actions using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="owner">The owner</param>
        /// <param name="actions">The actions</param>
        private void ExecuteActions(SceneRuntime runtime, SceneObject owner, List<SceneAction> actions)
        {
            if (actions == null)
            {
                return;
            }

            for (int i = 0; i < actions.Count; i++)
            {
                ExecuteAction(runtime, owner, actions[i]);
            }
        }

        /// <summary>
        /// Gets the state using the specified object id
        /// </summary>
        /// <param name="objectId">The object id</param>
        /// <param name="behaviorIndex">The behavior index</param>
        /// <returns>The state</returns>
        private BehaviorState GetState(int objectId, int behaviorIndex)
        {
            long key = ((long) objectId << 32) | (uint) behaviorIndex;
            if (!_states.TryGetValue(key, out BehaviorState state))
            {
                state = new BehaviorState();
                _states[key] = state;
            }

            return state;
        }

        /// <summary>
        /// Sanitizes the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float Sanitize(float value, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;
    }
}
