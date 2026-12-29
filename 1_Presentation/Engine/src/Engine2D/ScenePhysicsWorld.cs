using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Physic.Collisions;
using Alis.Core.Physic.Common;
using Alis.Core.Physic.Dynamics;
using Alis.Core.Physic.Dynamics.Contacts;
using Alis.Core.Physic.Dynamics.Joints;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>First object hit by a scene-space physics ray cast.</summary>
    public readonly struct ScenePhysicsRayHit
    {
        /// <summary>Initializes a new ray hit result.</summary>
        public ScenePhysicsRayHit(int objectId, Vector2F point, Vector2F normal, float fraction)
        {
            ObjectId = objectId;
            Point = point;
            Normal = normal;
            Fraction = fraction;
        }

        /// <summary>Gets the hit scene object identifier.</summary>
        public int ObjectId { get; }

        /// <summary>Gets the hit position in scene units.</summary>
        public Vector2F Point { get; }

        /// <summary>Gets the surface normal in scene orientation.</summary>
        public Vector2F Normal { get; }

        /// <summary>Gets the normalized fraction along the ray in [0, 1].</summary>
        public float Fraction { get; }
    }

    /// <summary>
    ///     A trigger overlap event recorded during a physics step.
    /// </summary>
    public readonly struct ScenePhysicsTriggerEvent
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="ScenePhysicsTriggerEvent" /> struct.
        /// </summary>
        public ScenePhysicsTriggerEvent(int bodyAId, int bodyBId, bool entered)
        {
            BodyAId = bodyAId;
            BodyBId = bodyBId;
            Entered = entered;
        }

        /// <summary>
        ///     Gets the first object identifier.
        /// </summary>
        public int BodyAId { get; }

        /// <summary>
        ///     Gets the second object identifier.
        /// </summary>
        public int BodyBId { get; }

        /// <summary>
        ///     Gets whether the pair entered the trigger.
        /// </summary>
        public bool Entered { get; }
    }

    /// <summary>
    ///     Runtime 2D physics world backed by <see cref="WorldPhysic" />.
    /// </summary>
    public sealed class ScenePhysicsWorld
    {
        /// <summary>
        /// The physics scale
        /// </summary>
        private const float PhysicsScale = 100f;
        /// <summary>
        /// The max sub step
        /// </summary>
        private const float MaxSubStep = 1f / 60f;

        /// <summary>Mask containing every physics collision category supported by the backend.</summary>
        public const uint AllCollisionCategories = 0x7FFFFFFFu;

        /// <summary>Returns the category bit for a zero-based layer index (0..30).</summary>
        public static uint LayerBit(int layerIndex) => 1u << EngineMath.Clamp(layerIndex, 0, 30);

        /// <summary>
        /// The scene
        /// </summary>
        private readonly SceneDocument _scene;
        /// <summary>
        /// The world
        /// </summary>
        private readonly WorldPhysic _world;
        /// <summary>
        /// The body binding
        /// </summary>
        private readonly Dictionary<int, BodyBinding> _bindings = new Dictionary<int, BodyBinding>();
        /// <summary>
        /// The joint
        /// </summary>
        private readonly Dictionary<int, Joint> _jointsById = new Dictionary<int, Joint>();
        /// <summary>
        /// The scene physics trigger event
        /// </summary>
        private readonly List<ScenePhysicsTriggerEvent> _triggerEvents = new List<ScenePhysicsTriggerEvent>();
        /// <summary>
        /// The hash set
        /// </summary>
        private readonly HashSet<long> _activeTriggerPairs = new HashSet<long>();

        /// <summary>
        /// The body binding class
        /// </summary>
        private sealed class BodyBinding
        {
            /// <summary>
            /// The scene object
            /// </summary>
            public SceneObject SceneObject;
            /// <summary>
            /// The body
            /// </summary>
            public Body Body;
            /// <summary>
            /// The fixture
            /// </summary>
            public Fixture Fixture;
        }

        /// <summary>
        ///     Initializes a new instance and builds the rigid bodies, colliders and joints.
        /// </summary>
        public ScenePhysicsWorld(SceneDocument scene)
        {
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
            _world = new WorldPhysic(new Vector2F(0f, Sanitize(scene.Gravity, 0f) / PhysicsScale));
            CreateWorldBounds();
            CreateBodies();
            CreateJoints();
        }

        /// <summary>
        ///     Gets the underlying physics world.
        /// </summary>
        public WorldPhysic World => _world;

        /// <summary>
        ///     Gets the number of simulated scene bodies.
        /// </summary>
        public int BodyCount => _bindings.Count;

        /// <summary>
        ///     Gets the number of fixtures attached to simulated bodies.
        /// </summary>
        public int FixtureCount => _bindings.Count;

        /// <summary>
        ///     Gets the number of runtime joints.
        /// </summary>
        public int JointCount => _jointsById.Count;

        /// <summary>
        ///     Gets the number of active contacts in the physics world.
        /// </summary>
        public int ContactCount => _world.ContactCount;

        /// <summary>
        ///     Gets the number of currently overlapping trigger pairs.
        /// </summary>
        public int ActiveTriggerCount => _activeTriggerPairs.Count;

        /// <summary>
        ///     Gets the trigger enter/exit events produced by the last step.
        /// </summary>
        public IReadOnlyList<ScenePhysicsTriggerEvent> TriggerEvents => _triggerEvents;

        /// <summary>
        ///     Casts a scene-space ray through the Alis.Core.Physic world and returns the closest scene
        ///     object hit, excluding the optional object identifier and world boundary fixtures.
        /// </summary>
        /// <param name="from">Ray start in scene units.</param>
        /// <param name="to">Ray end in scene units.</param>
        /// <param name="hit">Closest hit result when found.</param>
        /// <param name="ignoreObjectId">Optional scene object id to ignore.</param>
        /// <returns>True when a scene object was hit.</returns>
        public bool RayCast(Vector2F from, Vector2F to, out ScenePhysicsRayHit hit, int ignoreObjectId = 0)
        {
            float bestFraction = 1f;
            int bestId = 0;
            Vector2F bestPoint = default;
            Vector2F bestNormal = default;
            _world.RayCast((fixture, point, normal, fraction) =>
            {
                if (!(fixture.Tag is SceneObject sceneObject) || sceneObject.Id == ignoreObjectId)
                {
                    return -1f;
                }

                bestFraction = fraction;
                bestId = sceneObject.Id;
                bestPoint = ToScene(point);
                bestNormal = ToScene(normal);
                return fraction;
            }, ToPhysics(from), ToPhysics(to));

            if (bestId == 0)
            {
                hit = default;
                return false;
            }

            hit = new ScenePhysicsRayHit(bestId, bestPoint, bestNormal, bestFraction);
            return true;
        }

        /// <summary>
        ///     Queries scene objects whose physics fixtures potentially overlap a scene-space AABB using
        ///     the Alis.Core.Physic broadphase.
        /// </summary>
        /// <param name="min">Lower corner in scene units.</param>
        /// <param name="max">Upper corner in scene units.</param>
        /// <param name="results">Receives distinct object ids sorted ascending.</param>
        /// <returns>Number of matching scene objects.</returns>
        public int QueryAabb(Vector2F min, Vector2F max, List<int> results)
        {
            if (results == null)
            {
                return 0;
            }

            results.Clear();
            Vector2F lower = new Vector2F(EngineMathF.Min(min.X, max.X), EngineMathF.Min(min.Y, max.Y));
            Vector2F upper = new Vector2F(EngineMathF.Max(min.X, max.X), EngineMathF.Max(min.Y, max.Y));
            Aabb aabb = new Aabb(ToPhysics(lower), ToPhysics(upper));
            _world.QueryAabb(fixture =>
            {
                if (fixture != null && fixture.Tag is SceneObject sceneObject && !results.Contains(sceneObject.Id))
                {
                    results.Add(sceneObject.Id);
                }

                return true;
            }, ref aabb);
            results.Sort();
            return results.Count;
        }

        /// <summary>
        ///     Tests a scene-space point against fixtures using the Alis.Core.Physic world query and
        ///     returns the first matching scene object.
        /// </summary>
        /// <param name="point">Point in scene units.</param>
        /// <param name="objectId">Matching object id when found.</param>
        /// <returns>True when a scene object contains the point.</returns>
        public bool QueryPoint(Vector2F point, out int objectId)
        {
            Vector2F physicsPoint = ToPhysics(point);
            int found = 0;
            Aabb aabb = new Aabb(physicsPoint, 0.004f, 0.004f);
            _world.QueryAabb(fixture =>
            {
                if (fixture != null && fixture.Tag is SceneObject sceneObject && fixture.TestPoint(ref physicsPoint))
                {
                    found = sceneObject.Id;
                    return false;
                }

                return true;
            }, ref aabb);
            objectId = found;
            return found != 0;
        }

        /// <summary>
        ///     Tries to get the physics body for a scene object.
        /// </summary>
        public bool TryGetBody(int objectId, out Body body)
        {
            if (_bindings.TryGetValue(objectId, out BodyBinding binding))
            {
                body = binding.Body;
                return true;
            }

            body = null;
            return false;
        }

        /// <summary>
        ///     Tries to get the primary fixture for a scene object.
        /// </summary>
        public bool TryGetFixture(int objectId, out Fixture fixture)
        {
            if (_bindings.TryGetValue(objectId, out BodyBinding binding))
            {
                fixture = binding.Fixture;
                return true;
            }

            fixture = null;
            return false;
        }

        /// <summary>
        ///     Tries to get the runtime joint for a scene joint.
        /// </summary>
        public bool TryGetJoint(int jointId, out Joint joint)
        {
            if (_jointsById.TryGetValue(jointId, out joint))
            {
                return true;
            }

            joint = null;
            return false;
        }

        /// <summary>
        ///     Sets the linear velocity of a dynamic body in scene units.
        /// </summary>
        public bool SetLinearVelocity(int objectId, Vector2F velocity)
        {
            if (!_bindings.TryGetValue(objectId, out BodyBinding binding))
            {
                return false;
            }

            binding.SceneObject.Velocity = velocity;
            if (binding.Body.GetBodyType == BodyType.Dynamic)
            {
                binding.Body.LinearVelocity = ToPhysics(velocity);
            }

            return true;
        }

        /// <summary>
        ///     Gets the linear velocity of a body in scene units.
        /// </summary>
        public bool GetLinearVelocity(int objectId, out Vector2F velocity)
        {
            if (_bindings.TryGetValue(objectId, out BodyBinding binding))
            {
                velocity = ToScene(binding.Body.LinearVelocity);
                return true;
            }

            velocity = Vector2F.Zero;
            return false;
        }

        /// <summary>
        ///     Applies a linear impulse to a dynamic body in scene units.
        /// </summary>
        public bool ApplyLinearImpulse(int objectId, Vector2F impulse)
        {
            if (!_bindings.TryGetValue(objectId, out BodyBinding binding) ||
                binding.Body.GetBodyType != BodyType.Dynamic)
            {
                return false;
            }

            binding.Body.ApplyLinearImpulse(ToPhysics(impulse));
            return true;
        }

        /// <summary>
        ///     Enables or disables the physics body of an object.
        /// </summary>
        public bool SetBodyActive(int objectId, bool active)
        {
            if (!_bindings.TryGetValue(objectId, out BodyBinding binding))
            {
                return false;
            }

            binding.SceneObject.Active = active;
            foreach (KeyValuePair<int, BodyBinding> pair in _bindings)
            {
                BodyBinding candidate = pair.Value;
                candidate.Body.Enabled = SceneHierarchy.IsActiveInHierarchy(_scene, candidate.SceneObject);
            }

            return true;
        }

        /// <summary>
        ///     Teleports a body to a scene-space position and rotation.
        /// </summary>
        public bool SetBodyTransform(int objectId, Vector2F position, float rotationDegrees)
        {
            if (!_bindings.TryGetValue(objectId, out BodyBinding binding))
            {
                return false;
            }

            float rotationRadians = rotationDegrees * SceneGeometry.DegreesToRadians;
            binding.Body.Position = ToPhysics(position);
            binding.Body.Rotation = rotationRadians;
            binding.Body.Awake = true;
            SceneHierarchy.SetWorldTransform(_scene, binding.SceneObject, position, rotationDegrees,
                SceneHierarchy.GetWorldScale(_scene, binding.SceneObject));
            return true;
        }

        /// <summary>
        ///     Advances the physics simulation and writes the resulting transforms back to the scene.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime))
            {
                EngineDiagnostics.Warning("Physics", "PHYSICS_INVALID_DELTA",
                    "Invalid physics delta ignored.", "scene=" + _scene.Name);
                return;
            }

            float remaining = EngineMath.Clamp(Sanitize(deltaTime, 0f), 0f, 0.05f);
            if (remaining <= 0f)
            {
                return;
            }

            try
            {
                _triggerEvents.Clear();
                while (remaining > 0.00001f)
                {
                    float step = EngineMathF.Min(remaining, MaxSubStep);
                    ApplyScaledGravity();
                    _world.Step(step);
                    remaining -= step;
                }

                SynchronizeSceneObjects();
            }
            catch (Exception exception)
            {
                EngineDiagnostics.Critical("Physics", "PHYSICS_STEP_FAILED",
                    "Physics world step failed.", exception, "scene=" + _scene.Name);
                throw new EngineValidationException("PHYSICS_STEP_FAILED", exception.Message,
                    EngineIssueSeverity.Critical, "scene=" + _scene.Name, exception);
            }
        }

        /// <summary>
        /// Creates the world bounds
        /// </summary>
        private void CreateWorldBounds()
        {
            float width = EngineMathF.Max(1f, Sanitize(_scene.WorldSize.X, 1280f)) / PhysicsScale;
            float height = EngineMathF.Max(1f, Sanitize(_scene.WorldSize.Y, 720f)) / PhysicsScale;
            const float thickness = 1f;
            Body bounds = _world.CreateBody(new Vector2F(width * 0.5f, height * 0.5f), 0f, BodyType.Static);
            bounds.Tag = null;
            bounds.Awake = true;

            Fixture left = bounds.CreateRectangle(thickness, height + thickness * 2f, 0f, new Vector2F(-width * 0.5f - thickness * 0.5f, 0f));
            Fixture right = bounds.CreateRectangle(thickness, height + thickness * 2f, 0f, new Vector2F(width * 0.5f + thickness * 0.5f, 0f));
            Fixture top = bounds.CreateRectangle(width + thickness * 2f, thickness, 0f, new Vector2F(0f, -height * 0.5f - thickness * 0.5f));
            Fixture bottom = bounds.CreateRectangle(width + thickness * 2f, thickness, 0f, new Vector2F(0f, height * 0.5f + thickness * 0.5f));
            ConfigureBoundaryFixture(left);
            ConfigureBoundaryFixture(right);
            ConfigureBoundaryFixture(top);
            ConfigureBoundaryFixture(bottom);
        }

        /// <summary>
        /// Configures the boundary fixture using the specified fixture
        /// </summary>
        /// <param name="fixture">The fixture</param>
        private static void ConfigureBoundaryFixture(Fixture fixture)
        {
            fixture.GetFriction = 0.3f;
            fixture.GetRestitution = 0f;
        }

        /// <summary>
        /// Creates the bodies
        /// </summary>
        private void CreateBodies()
        {
            for (int i = 0; i < _scene.Objects.Count; i++)
            {
                SceneObject sceneObject = _scene.Objects[i];
                if (sceneObject == null || !SceneHierarchy.IsActiveInHierarchy(_scene, sceneObject) || !sceneObject.PhysicsEnabled)
                {
                    continue;
                }

                try
                {
                    CreateBodyForObject(sceneObject);
                }
                catch (Exception exception)
                {
                    EngineDiagnostics.Error("Physics", "PHYSICS_BODY_CREATE_FAILED",
                        "Invalid or degenerate collider ignored for object #" + sceneObject.Id + ".", exception,
                        "object=" + sceneObject.Id + " name=" + sceneObject.Name);
                }
            }
        }

        /// <summary>
        /// Creates the body for object using the specified scene object
        /// </summary>
        /// <param name="sceneObject">The scene object</param>
        private void CreateBodyForObject(SceneObject sceneObject)
        {
            BodyType bodyType = sceneObject.Static ? BodyType.Static : BodyType.Dynamic;
            SceneWorldTransform world = SceneHierarchy.Resolve(_scene, sceneObject);
            float rotation = Sanitize(world.Rotation, 0f) * SceneGeometry.DegreesToRadians;
            Body body = _world.CreateBody(ToPhysics(world.Position), rotation, bodyType);
            body.Tag = sceneObject;
            body.FixedRotation = sceneObject.FixedRotation;
            body.IgnoreGravity = true;
            body.Awake = true;

            Fixture fixture = CreateFixtureWithScale(body, sceneObject, world.Scale);
            fixture.Tag = sceneObject;
            fixture.GetFriction = EngineMath.Clamp(Sanitize(sceneObject.Friction, 0.5f), 0f, 10f);
            fixture.GetRestitution = EngineMath.Clamp(Sanitize(sceneObject.Restitution, 0.25f), 0f, 1f);
            fixture.GetIsSensor = sceneObject.IsTrigger;
            fixture.GetCollisionCategories = (Categories) (sceneObject.CollisionCategories & AllCollisionCategories);
            fixture.GetCollidesWith = (Categories) (sceneObject.CollisionMask & AllCollisionCategories);
            fixture.GetCollisionGroup = (short) EngineMath.Clamp(sceneObject.CollisionGroup, short.MinValue, short.MaxValue);
            fixture.OnCollision = HandleFixtureCollision;
            fixture.OnSeparation = HandleFixtureSeparation;

            if (bodyType == BodyType.Dynamic)
            {
                body.LinearVelocity = ToPhysics(sceneObject.Velocity);
                body.AngularVelocity = Sanitize(sceneObject.AngularVelocity, 0f) * SceneGeometry.DegreesToRadians;
            }

            _bindings[sceneObject.Id] = new BodyBinding
            {
                SceneObject = sceneObject,
                Body = body,
                Fixture = fixture
            };
        }

        /// <summary>
        /// Creates the fixture using the specified body
        /// </summary>
        /// <param name="body">The body</param>
        /// <param name="sceneObject">The scene object</param>
        /// <returns>The fixture</returns>
        private static Fixture CreateFixture(Body body, SceneObject sceneObject) =>
            CreateFixtureWithScale(body, sceneObject, sceneObject.Scale);

        /// <summary>
        /// Creates the fixture using the specified body, scene object and composed world scale.
        /// </summary>
        private static Fixture CreateFixtureWithScale(Body body, SceneObject sceneObject, Vector2F worldScale)
        {
            float density = EngineMathF.Max(0.0001f, Sanitize(sceneObject.Density, 1f));
            float scaleX = EngineMathF.Max(0.001f, EngineMathF.Abs(Sanitize(worldScale.X, 1f)));
            float scaleY = EngineMathF.Max(0.001f, EngineMathF.Abs(Sanitize(worldScale.Y, 1f)));

            if (sceneObject.Shape == SceneShapeKind.Circle)
            {
                float width = EngineMathF.Max(0.5f, Sanitize(sceneObject.Size.X, 10f) * scaleX) / PhysicsScale;
                float height = EngineMathF.Max(0.5f, Sanitize(sceneObject.Size.Y, 10f) * scaleY) / PhysicsScale;
                float radius = EngineMathF.Max(0.0025f, EngineMathF.Min(width, height) * 0.5f);
                return body.CreateCircle(radius, density);
            }

            if (sceneObject.Shape == SceneShapeKind.Triangle || sceneObject.Shape == SceneShapeKind.Polygon)
            {
                Vector2F[] localPolygon = SceneGeometry.GetLocalPolygon(sceneObject);
                Vertices vertices = new Vertices(localPolygon.Length);
                for (int i = 0; i < localPolygon.Length; i++)
                {
                    vertices.Add(new Vector2F(
                        localPolygon[i].X * scaleX / PhysicsScale,
                        localPolygon[i].Y * scaleY / PhysicsScale));
                }

                if (vertices.Count >= 3)
                {
                    Fixture polygonFixture = null;
                    try
                    {
                        polygonFixture = body.CreatePolygon(vertices, density);
                    }
                    catch
                    {
                        // Fall through to a box collider for degenerate hulls.
                    }

                    if (polygonFixture != null)
                    {
                        return polygonFixture;
                    }
                }
            }

            float boxWidth = EngineMathF.Max(0.5f, Sanitize(sceneObject.Size.X, 10f) * scaleX) / PhysicsScale;
            float boxHeight = EngineMathF.Max(0.5f, Sanitize(sceneObject.Size.Y, 10f) * scaleY) / PhysicsScale;
            if (sceneObject.Shape == SceneShapeKind.Line)
            {
                float lineHeight = EngineMathF.Max(0.5f, EngineMathF.Max(Sanitize(sceneObject.Size.Y, 4f), Sanitize(sceneObject.LineThickness, 4f)) * scaleY) / PhysicsScale;
                boxWidth = EngineMathF.Max(0.005f, boxWidth);
                boxHeight = EngineMathF.Max(0.005f, lineHeight);
            }

            return body.CreateRectangle(boxWidth, boxHeight, density, Vector2F.Zero);
        }

        /// <summary>
        /// Creates the joints
        /// </summary>
        private void CreateJoints()
        {
            for (int i = 0; i < _scene.Joints.Count; i++)
            {
                SceneJoint sceneJoint = _scene.Joints[i];
                if (sceneJoint == null ||
                    sceneJoint.BodyAId == sceneJoint.BodyBId ||
                    !_bindings.TryGetValue(sceneJoint.BodyAId, out BodyBinding bindingA) ||
                    !_bindings.TryGetValue(sceneJoint.BodyBId, out BodyBinding bindingB))
                {
                    continue;
                }

                try
                {
                    Joint joint = sceneJoint.Kind switch
                    {
                        SceneJointKind.Revolute => CreateRevoluteJoint(sceneJoint, bindingA.Body, bindingB.Body),
                        SceneJointKind.Weld => CreateWeldJoint(sceneJoint, bindingA.Body, bindingB.Body),
                        _ => CreateDistanceJoint(sceneJoint, bindingA.Body, bindingB.Body)
                    };
                    joint.Tag = sceneJoint;
                    joint.Enabled = sceneJoint.Enabled;
                    joint.CollideConnected = sceneJoint.CollideConnected;
                    _jointsById[sceneJoint.Id] = joint;
                }
                catch (Exception exception)
                {
                    EngineDiagnostics.Warning("Physics", "PHYSICS_JOINT_CREATE_FAILED",
                        "Could not create physics joint: " + exception.Message,
                        "joint=" + sceneJoint.Id + ", a=" + sceneJoint.BodyAId + ", b=" + sceneJoint.BodyBId);
                }
            }
        }

        /// <summary>
        /// Creates the distance joint using the specified scene joint
        /// </summary>
        /// <param name="sceneJoint">The scene joint</param>
        /// <param name="bodyA">The body</param>
        /// <param name="bodyB">The body</param>
        /// <returns>The joint</returns>
        private DistanceJoint CreateDistanceJoint(SceneJoint sceneJoint, Body bodyA, Body bodyB)
        {
            DistanceJoint joint = JointFactory.CreateDistanceJoint(_world, bodyA, bodyB, ToPhysics(sceneJoint.AnchorA), ToPhysics(sceneJoint.AnchorB), false);
            joint.Frequency = EngineMathF.Max(0f, Sanitize(sceneJoint.Frequency, 0f));
            joint.DampingRatio = EngineMath.Clamp(Sanitize(sceneJoint.DampingRatio, 0.2f), 0f, 1f);
            return joint;
        }

        /// <summary>
        /// Creates the revolute joint using the specified scene joint
        /// </summary>
        /// <param name="sceneJoint">The scene joint</param>
        /// <param name="bodyA">The body</param>
        /// <param name="bodyB">The body</param>
        /// <returns>The joint</returns>
        private RevoluteJoint CreateRevoluteJoint(SceneJoint sceneJoint, Body bodyA, Body bodyB)
        {
            RevoluteJoint joint = JointFactory.CreateRevoluteJoint(_world, bodyA, bodyB, ToPhysics(sceneJoint.AnchorA), ToPhysics(sceneJoint.AnchorB), false);
            joint.MotorEnabled = sceneJoint.MotorEnabled;
            joint.MotorSpeed = Sanitize(sceneJoint.MotorSpeed, 0f) * SceneGeometry.DegreesToRadians;
            joint.MaxMotorTorque = EngineMathF.Max(0f, Sanitize(sceneJoint.MaxMotorTorque, 0f));
            return joint;
        }

        /// <summary>
        /// Creates the weld joint using the specified scene joint
        /// </summary>
        /// <param name="sceneJoint">The scene joint</param>
        /// <param name="bodyA">The body</param>
        /// <param name="bodyB">The body</param>
        /// <returns>The joint</returns>
        private WeldJoint CreateWeldJoint(SceneJoint sceneJoint, Body bodyA, Body bodyB)
        {
            WeldJoint joint = JointFactory.CreateWeldJoint(_world, bodyA, bodyB, ToPhysics(sceneJoint.AnchorA), ToPhysics(sceneJoint.AnchorB), false);
            joint.FrequencyHz = EngineMathF.Max(0f, Sanitize(sceneJoint.Frequency, 0f));
            joint.DampingRatio = EngineMath.Clamp(Sanitize(sceneJoint.DampingRatio, 0.2f), 0f, 1f);
            return joint;
        }

        /// <summary>
        /// Applies the scaled gravity
        /// </summary>
        private void ApplyScaledGravity()
        {
            float gravity = Sanitize(_scene.Gravity, 0f) / PhysicsScale;
            if (gravity == 0f)
            {
                return;
            }

            foreach (KeyValuePair<int, BodyBinding> pair in _bindings)
            {
                BodyBinding binding = pair.Value;
                SceneObject sceneObject = binding.SceneObject;
                if (binding.Body.GetBodyType != BodyType.Dynamic)
                {
                    continue;
                }

                float scale = Sanitize(sceneObject.GravityScale, 1f);
                if (scale == 0f)
                {
                    continue;
                }

                float mass = binding.Body.Mass;
                binding.Body.ApplyForce(new Vector2F(0f, mass * gravity * scale));
            }
        }

        /// <summary>
        /// Synchronizes the scene objects
        /// </summary>
        private void SynchronizeSceneObjects()
        {
            foreach (KeyValuePair<int, BodyBinding> pair in _bindings)
            {
                BodyBinding binding = pair.Value;
                Body body = binding.Body;
                SceneObject sceneObject = binding.SceneObject;
                SceneWorldTransform current = SceneHierarchy.Resolve(_scene, sceneObject);
                SceneHierarchy.SetWorldTransform(_scene, sceneObject, ToScene(body.Position),
                    body.Rotation / SceneGeometry.DegreesToRadians, current.Scale);
                sceneObject.Velocity = ToScene(body.LinearVelocity);
                sceneObject.AngularVelocity = body.AngularVelocity / SceneGeometry.DegreesToRadians;
            }
        }

        /// <summary>
        /// Handles the fixture collision using the specified sender
        /// </summary>
        /// <param name="sender">The sender</param>
        /// <param name="other">The other</param>
        /// <param name="contact">The contact</param>
        /// <returns>The bool</returns>
        private bool HandleFixtureCollision(Fixture sender, Fixture other, Contact contact)
        {
            _ = contact;
            SceneObject objectA = sender.Tag as SceneObject;
            SceneObject objectB = other.Tag as SceneObject;
            if (!IsTriggerPair(objectA, objectB))
            {
                return true;
            }

            long key = MakePairKey(objectA.Id, objectB.Id);
            if (_activeTriggerPairs.Add(key))
            {
                _triggerEvents.Add(new ScenePhysicsTriggerEvent(objectA.Id, objectB.Id, true));
            }

            return true;
        }

        /// <summary>
        /// Handles the fixture separation using the specified sender
        /// </summary>
        /// <param name="sender">The sender</param>
        /// <param name="other">The other</param>
        /// <param name="contact">The contact</param>
        private void HandleFixtureSeparation(Fixture sender, Fixture other, Contact contact)
        {
            _ = contact;
            SceneObject objectA = sender.Tag as SceneObject;
            SceneObject objectB = other.Tag as SceneObject;
            if (!IsTriggerPair(objectA, objectB))
            {
                return;
            }

            long key = MakePairKey(objectA.Id, objectB.Id);
            if (_activeTriggerPairs.Remove(key))
            {
                _triggerEvents.Add(new ScenePhysicsTriggerEvent(objectA.Id, objectB.Id, false));
            }
        }

        /// <summary>
        /// Ises the trigger pair using the specified object a
        /// </summary>
        /// <param name="objectA">The object</param>
        /// <param name="objectB">The object</param>
        /// <returns>The bool</returns>
        private static bool IsTriggerPair(SceneObject objectA, SceneObject objectB) =>
            objectA != null && objectB != null && (objectA.IsTrigger || objectB.IsTrigger);

        /// <summary>
        /// Makes the pair key using the specified id a
        /// </summary>
        /// <param name="idA">The id</param>
        /// <param name="idB">The id</param>
        /// <returns>The long</returns>
        private static long MakePairKey(int idA, int idB)
        {
            uint min = (uint) EngineMath.Min(idA, idB);
            uint max = (uint) EngineMath.Max(idA, idB);
            return ((long) min << 32) | max;
        }

        /// <summary>
        /// Returns the physics using the specified scene value
        /// </summary>
        /// <param name="sceneValue">The scene value</param>
        /// <returns>The vector</returns>
        private static Vector2F ToPhysics(Vector2F sceneValue) =>
            new Vector2F(sceneValue.X / PhysicsScale, sceneValue.Y / PhysicsScale);

        /// <summary>
        /// Returns the scene using the specified physics value
        /// </summary>
        /// <param name="physicsValue">The physics value</param>
        /// <returns>The vector</returns>
        private static Vector2F ToScene(Vector2F physicsValue) =>
            new Vector2F(physicsValue.X * PhysicsScale, physicsValue.Y * PhysicsScale);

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
