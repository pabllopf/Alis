using System;
using System.Collections.Generic;
using System.Linq;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Physic.Collisions.Shapes;
using Alis.Core.Physic.Dynamics;
using Alis.Core.Physic.Dynamics.Joints;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Tests for the 2D physics world integrated with Alis.Core.Physic.
    /// </summary>
    public class ScenePhysicsTests
    {
        /// <summary>
        /// Creates the physics scene using the specified gravity
        /// </summary>
        /// <param name="gravity">The gravity</param>
        /// <returns>The scene document</returns>
        private static SceneDocument CreatePhysicsScene(float gravity = 980f)
        {
            return new SceneDocument
            {
                Name = "Physics Test Scene",
                WorldSize = new Vector2F(800f, 600f),
                Gravity = gravity
            };
        }

        /// <summary>
        /// Adds the box using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="isStatic">The is static</param>
        /// <param name="physicsEnabled">The physics enabled</param>
        /// <returns>The scene object</returns>
        private static SceneObject AddBox(SceneDocument scene, int id, string name, float x, float y, float width, float height, bool isStatic, bool physicsEnabled = true)
        {
            SceneObject sceneObject = new SceneObject
            {
                Id = id,
                Name = name,
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(x, y),
                Size = new Vector2F(width, height),
                PhysicsEnabled = physicsEnabled,
                Static = isStatic,
                Restitution = 0.05f,
                Friction = 0.5f
            };
            scene.Objects.Add(sceneObject);
            if (id >= scene.NextId)
            {
                scene.NextId = id + 1;
            }

            return sceneObject;
        }

        /// <summary>
        ///     Rectangle, circle and polygon shapes must create polygon and circle colliders; triggers become sensors.
        /// </summary>
        [Fact]
        public void ScenePhysicsWorld_CreatesAabbCircleAndPolygonColliders()
        {
            SceneDocument scene = CreatePhysicsScene(0f);
            SceneObject rect = AddBox(scene, 1, "Box", 150f, 150f, 80f, 40f, true);
            SceneObject circle = new SceneObject
            {
                Id = 2,
                Name = "Circle",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(300f, 150f),
                Size = new Vector2F(60f, 60f),
                PhysicsEnabled = true,
                Static = true
            };
            SceneObject polygon = new SceneObject
            {
                Id = 3,
                Name = "Polygon",
                Shape = SceneShapeKind.Polygon,
                PolygonSides = 5,
                Position = new Vector2F(450f, 150f),
                Size = new Vector2F(70f, 70f),
                PhysicsEnabled = true,
                Static = true
            };
            SceneObject trigger = AddBox(scene, 4, "Trigger", 600f, 400f, 60f, 60f, true);
            trigger.IsTrigger = true;
            scene.Objects.Add(circle);
            scene.Objects.Add(polygon);
            scene.NextId = 5;

            ScenePhysicsWorld world = new ScenePhysicsWorld(scene);

            Assert.Equal(4, world.BodyCount);
            Assert.Equal(4, world.FixtureCount);
            Assert.True(world.TryGetFixture(rect.Id, out Fixture rectFixture));
            Assert.Equal(ShapeType.Polygon, rectFixture.GetShape.ShapeType);
            Assert.True(world.TryGetFixture(circle.Id, out Fixture circleFixture));
            Assert.Equal(ShapeType.Circle, circleFixture.GetShape.ShapeType);
            Assert.True(world.TryGetFixture(polygon.Id, out Fixture polygonFixture));
            Assert.Equal(ShapeType.Polygon, polygonFixture.GetShape.ShapeType);
            Assert.True(world.TryGetFixture(trigger.Id, out Fixture triggerFixture));
            Assert.True(triggerFixture.GetIsSensor);
        }

        /// <summary>
        ///     A dynamic body must fall under gravity and come to rest on top of a static ground.
        /// </summary>
        [Fact]
        public void ScenePhysicsWorld_DynamicBodyFallsAndRestsOnGround()
        {
            SceneDocument scene = CreatePhysicsScene();
            AddBox(scene, 1, "Ground", 400f, 400f, 600f, 40f, true);
            SceneObject ball = new SceneObject
            {
                Id = 2,
                Name = "Ball",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(400f, 100f),
                Size = new Vector2F(40f, 40f),
                PhysicsEnabled = true,
                Static = false,
                Restitution = 0.1f,
                Friction = 0.5f
            };
            scene.Objects.Add(ball);
            scene.NextId = 3;

            ScenePhysicsWorld world = new ScenePhysicsWorld(scene);
            for (int i = 0; i < 240; i++)
            {
                world.Step(1f / 60f);
            }

            Assert.True(ball.Position.Y > 300f);
            Assert.InRange(ball.Position.Y, 350f, 370f);
            Assert.True(MathF.Abs(ball.Velocity.Y) < 20f);
            Assert.True(world.ContactCount > 0);
        }

        /// <summary>
        ///     Gravity scale must scale the per-body gravity applied by the physics world.
        /// </summary>
        [Fact]
        public void ScenePhysicsWorld_GravityScaleScalesFalling()
        {
            SceneDocument scene = CreatePhysicsScene();
            SceneObject weightless = new SceneObject
            {
                Id = 1,
                Name = "Weightless",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(200f, 150f),
                Size = new Vector2F(30f, 30f),
                PhysicsEnabled = true,
                GravityScale = 0f
            };
            SceneObject heavy = new SceneObject
            {
                Id = 2,
                Name = "Heavy",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(400f, 150f),
                Size = new Vector2F(30f, 30f),
                PhysicsEnabled = true,
                GravityScale = 2f
            };
            scene.Objects.Add(weightless);
            scene.Objects.Add(heavy);
            scene.NextId = 3;

            ScenePhysicsWorld world = new ScenePhysicsWorld(scene);
            for (int i = 0; i < 30; i++)
            {
                world.Step(1f / 60f);
            }

            Assert.InRange(weightless.Position.Y, 149f, 151f);
            Assert.True(heavy.Position.Y > 160f);
        }

        /// <summary>
        ///     A trigger zone must report enter and exit events without blocking a passing body.
        /// </summary>
        [Fact]
        public void ScenePhysicsWorld_TriggerDetectsEnterAndExitWithoutBlocking()
        {
            SceneDocument scene = CreatePhysicsScene(0f);
            AddBox(scene, 1, "Sensor", 200f, 200f, 40f, 40f, true).IsTrigger = true;
            SceneObject ball = new SceneObject
            {
                Id = 2,
                Name = "Mover",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(100f, 200f),
                Size = new Vector2F(20f, 20f),
                PhysicsEnabled = true,
                Velocity = new Vector2F(200f, 0f),
                Friction = 0f,
                Restitution = 0f
            };
            scene.Objects.Add(ball);
            scene.NextId = 3;

            ScenePhysicsWorld world = new ScenePhysicsWorld(scene);
            List<ScenePhysicsTriggerEvent> events = new List<ScenePhysicsTriggerEvent>();
            for (int i = 0; i < 60; i++)
            {
                world.Step(1f / 60f);
                for (int e = 0; e < world.TriggerEvents.Count; e++)
                {
                    events.Add(world.TriggerEvents[e]);
                }
            }

            Assert.True(ball.Position.X > 250f, $"x={ball.Position.X} vx={ball.Velocity.X} wx={world.World.GetGravity.X} contacts={world.ContactCount}");
            Assert.Contains(events, e => e.Entered);
            Assert.Contains(events, e => !e.Entered);
            Assert.Equal(0, world.ActiveTriggerCount);
        }

        /// <summary>
        ///     Restitution must produce a bounce and friction must slow a sliding body.
        /// </summary>
        [Fact]
        public void ScenePhysicsWorld_RestitutionBouncesAndFrictionSlowsSlidingBody()
        {
            SceneDocument bounceScene = CreatePhysicsScene();
            SceneObject bounceGround = AddBox(bounceScene, 1, "Ground", 400f, 400f, 600f, 40f, true);
            bounceGround.Restitution = 0.9f;
            SceneObject bouncyBall = new SceneObject
            {
                Id = 2,
                Name = "Bouncy Ball",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(400f, 100f),
                Size = new Vector2F(30f, 30f),
                PhysicsEnabled = true,
                Restitution = 0.9f,
                Friction = 0.3f
            };
            bounceScene.Objects.Add(bouncyBall);
            bounceScene.NextId = 3;
            ScenePhysicsWorld bounceWorld = new ScenePhysicsWorld(bounceScene);
            bool bounced = false;
            for (int i = 0; i < 180; i++)
            {
                bounceWorld.Step(1f / 60f);
                if (bouncyBall.Velocity.Y < -50f)
                {
                    bounced = true;
                }
            }

            Assert.True(bounced, $"min not reached; y={bouncyBall.Position.Y} vy={bouncyBall.Velocity.Y}");

            SceneDocument frictionScene = CreatePhysicsScene();
            SceneObject ground = AddBox(frictionScene, 1, "Ground", 400f, 400f, 600f, 40f, true);
            ground.Friction = 0.9f;
            SceneObject slippery = AddBox(frictionScene, 2, "Slippery", 250f, 360f, 40f, 40f, false);
            slippery.Friction = 0f;
            slippery.FixedRotation = true;
            slippery.Velocity = new Vector2F(300f, 0f);
            frictionScene.NextId = 4;

            ScenePhysicsWorld frictionWorld = new ScenePhysicsWorld(frictionScene);
            for (int i = 0; i < 60; i++)
            {
                frictionWorld.Step(1f / 60f);
            }

            float slipperyVelocity = slippery.Velocity.X;

            SceneDocument grippyScene = CreatePhysicsScene();
            SceneObject grippyGround = AddBox(grippyScene, 1, "Ground", 400f, 400f, 600f, 40f, true);
            grippyGround.Friction = 0.9f;
            SceneObject grippy = AddBox(grippyScene, 2, "Grippy", 250f, 360f, 40f, 40f, false);
            grippy.Friction = 1f;
            grippy.FixedRotation = true;
            grippy.Velocity = new Vector2F(300f, 0f);
            grippyScene.NextId = 3;

            ScenePhysicsWorld grippyWorld = new ScenePhysicsWorld(grippyScene);
            for (int i = 0; i < 60; i++)
            {
                grippyWorld.Step(1f / 60f);
            }

            Assert.True(slipperyVelocity > 200f, $"slippery={slipperyVelocity}");
            Assert.True(grippy.Velocity.X + 50f < slipperyVelocity, $"grippy={grippy.Velocity.X} slippery={slipperyVelocity}");
        }

        /// <summary>
        ///     Distance, revolute and weld joints must constrain the connected bodies.
        /// </summary>
        [Fact]
        public void ScenePhysicsWorld_JointsConstrainBodies()
        {
            SceneDocument distanceScene = CreatePhysicsScene();
            AddBox(distanceScene, 1, "Anchor", 400f, 150f, 20f, 20f, true);
            SceneObject bob = new SceneObject
            {
                Id = 2,
                Name = "Bob",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(500f, 150f),
                Size = new Vector2F(30f, 30f),
                PhysicsEnabled = true
            };
            distanceScene.Objects.Add(bob);
            distanceScene.NextId = 3;
            distanceScene.NextJointId = 2;
            distanceScene.Joints.Add(new SceneJoint
            {
                Id = 1,
                Name = "Rope",
                Kind = SceneJointKind.Distance,
                BodyAId = 1,
                BodyBId = 2
            });

            ScenePhysicsWorld distanceWorld = new ScenePhysicsWorld(distanceScene);
            for (int i = 0; i < 120; i++)
            {
                distanceWorld.Step(1f / 60f);
            }

            SceneObject anchor = distanceScene.FindObject(1);
            float distance = new Vector2F(bob.Position.X - anchor.Position.X, bob.Position.Y - anchor.Position.Y).Length();
            Assert.InRange(distance, 98f, 102f);
            Assert.Equal(1, distanceWorld.JointCount);
            Assert.True(distanceWorld.TryGetJoint(1, out Joint distanceJoint));
            Assert.IsType<DistanceJoint>(distanceJoint);

            SceneDocument revoluteScene = CreatePhysicsScene(0f);
            AddBox(revoluteScene, 1, "Pivot", 400f, 200f, 20f, 20f, true);
            SceneObject arm = AddBox(revoluteScene, 2, "Arm", 400f, 200f, 80f, 20f, false);
            arm.AngularVelocity = 180f;
            revoluteScene.NextId = 3;
            revoluteScene.NextJointId = 2;
            revoluteScene.Joints.Add(new SceneJoint
            {
                Id = 1,
                Name = "Hinge",
                Kind = SceneJointKind.Revolute,
                BodyAId = 1,
                BodyBId = 2
            });
            ScenePhysicsWorld revoluteWorld = new ScenePhysicsWorld(revoluteScene);
            for (int i = 0; i < 30; i++)
            {
                revoluteWorld.Step(1f / 60f);
            }

            Assert.True(MathF.Abs(arm.Rotation) > 30f);
            Assert.True(MathF.Abs(arm.Position.X - 400f) < 1.5f);
            Assert.True(MathF.Abs(arm.Position.Y - 200f) < 1.5f);
            Assert.True(revoluteWorld.TryGetJoint(1, out Joint revoluteJoint));
            Assert.IsType<RevoluteJoint>(revoluteJoint);

            SceneDocument weldScene = CreatePhysicsScene();
            AddBox(weldScene, 1, "Base", 300f, 200f, 40f, 40f, true);
            SceneObject welded = AddBox(weldScene, 2, "Welded", 340f, 200f, 40f, 20f, false);
            welded.Restitution = 0f;
            weldScene.NextId = 3;
            weldScene.NextJointId = 2;
            weldScene.Joints.Add(new SceneJoint
            {
                Id = 1,
                Name = "Weld",
                Kind = SceneJointKind.Weld,
                BodyAId = 1,
                BodyBId = 2,
                AnchorA = new Vector2F(40f, 0f),
                AnchorB = new Vector2F(0f, 0f)
            });
            ScenePhysicsWorld weldWorld = new ScenePhysicsWorld(weldScene);
            for (int i = 0; i < 60; i++)
            {
                weldWorld.Step(1f / 60f);
            }

            Assert.True(MathF.Abs(welded.Position.X - 340f) < 3f);
            Assert.True(MathF.Abs(welded.Position.Y - 200f) < 3f);
            Assert.True(MathF.Abs(welded.Rotation) < 8f);
            Assert.True(weldWorld.TryGetJoint(1, out Joint weldJoint));
            Assert.IsType<WeldJoint>(weldJoint);
        }

        /// <summary>
        ///     Editor state must create/delete joints with undo support and cascade deletions.
        /// </summary>
        [Fact]
        public void EditorState_Joints_UndoRedoAndDeleteCascades()
        {
            EditorState editor = TestEditorScenes.CreateWithSampleScene();
            int initialJoints = editor.Scene.Joints.Count;
            SceneObject crate = editor.Scene.FindObject(4);
            SceneObject ground = editor.Scene.FindObject(1);

            SceneJoint joint = editor.AddJoint(SceneJointKind.Distance, crate.Id, ground.Id);
            Assert.NotNull(joint);
            Assert.Equal(initialJoints + 1, editor.Scene.Joints.Count);
            Assert.Contains(editor.Scene.Joints, j => j.Id == joint.Id);

            Assert.True(editor.DeleteJoint(joint.Id));
            Assert.Equal(initialJoints, editor.Scene.Joints.Count);
            Assert.True(editor.Undo());
            Assert.Equal(initialJoints + 1, editor.Scene.Joints.Count);

            editor.SelectObject(crate.Id);
            Assert.True(editor.DeleteSelected());
            Assert.DoesNotContain(editor.Scene.Joints, j => j.BodyAId == crate.Id || j.BodyBId == crate.Id);
        }
    }
}
