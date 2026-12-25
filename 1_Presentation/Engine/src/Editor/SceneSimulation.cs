using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     A lightweight 2D simulation for scene previews.
    /// </summary>
    public static class SceneSimulation
    {
        /// <summary>
        ///     Advances the scene by one time step.
        /// </summary>
        public static void Step(SceneDocument scene, float deltaTime)
        {
            if (scene == null)
            {
                return;
            }

            float dt = Math.Clamp(deltaTime, 0f, 0.05f);
            if (dt <= 0f)
            {
                return;
            }

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                SceneObject sceneObject = scene.Objects[i];
                if (!sceneObject.Active || !sceneObject.PhysicsEnabled || sceneObject.Static)
                {
                    continue;
                }

                Vector2F velocity = sceneObject.Velocity;
                velocity = new Vector2F(velocity.X, velocity.Y + scene.Gravity * sceneObject.GravityScale * dt);
                sceneObject.Velocity = velocity;
                sceneObject.Position = new Vector2F(
                    sceneObject.Position.X + velocity.X * dt,
                    sceneObject.Position.Y + velocity.Y * dt);
                sceneObject.Rotation += sceneObject.AngularVelocity * dt;

                ResolveStaticCollisions(scene, sceneObject);
                ResolveWorldBounds(scene, sceneObject);
            }
        }

        private static void ResolveStaticCollisions(SceneDocument scene, SceneObject dynamicObject)
        {
            for (int i = 0; i < scene.Objects.Count; i++)
            {
                SceneObject staticObject = scene.Objects[i];
                if (ReferenceEquals(staticObject, dynamicObject) ||
                    !staticObject.Active ||
                    !staticObject.Visible ||
                    !staticObject.PhysicsEnabled ||
                    !staticObject.Static)
                {
                    continue;
                }

                Bounds2D a = SceneGeometry.GetBounds(dynamicObject);
                Bounds2D b = SceneGeometry.GetBounds(staticObject);
                if (!a.Intersects(b))
                {
                    continue;
                }

                float overlapX = MathF.Min(a.Max.X, b.Max.X) - MathF.Max(a.Min.X, b.Min.X);
                float overlapY = MathF.Min(a.Max.Y, b.Max.Y) - MathF.Max(a.Min.Y, b.Min.Y);
                if (overlapX <= 0f || overlapY <= 0f)
                {
                    continue;
                }

                Vector2F position = dynamicObject.Position;
                Vector2F velocity = dynamicObject.Velocity;
                if (overlapX < overlapY)
                {
                    bool fromLeft = position.X < b.Center.X;
                    position = new Vector2F(position.X + (fromLeft ? -overlapX : overlapX), position.Y);
                    if ((fromLeft && velocity.X > 0f) || (!fromLeft && velocity.X < 0f))
                    {
                        velocity = new Vector2F(-velocity.X * dynamicObject.Restitution, velocity.Y);
                    }
                    else
                    {
                        velocity = new Vector2F(0f, velocity.Y);
                    }
                }
                else
                {
                    bool fromTop = position.Y < b.Center.Y;
                    position = new Vector2F(position.X, position.Y + (fromTop ? -overlapY : overlapY));
                    if ((fromTop && velocity.Y > 0f) || (!fromTop && velocity.Y < 0f))
                    {
                        velocity = new Vector2F(velocity.X, -velocity.Y * dynamicObject.Restitution);
                        if (MathF.Abs(velocity.Y) < 25f)
                        {
                            velocity = new Vector2F(velocity.X, 0f);
                        }
                    }
                    else
                    {
                        velocity = new Vector2F(velocity.X, 0f);
                    }

                    float frictionFactor = MathF.Max(0f, 1f - dynamicObject.Friction * 0.2f);
                    velocity = new Vector2F(velocity.X * frictionFactor, velocity.Y);
                }

                dynamicObject.Position = position;
                dynamicObject.Velocity = velocity;
            }
        }

        private static void ResolveWorldBounds(SceneDocument scene, SceneObject sceneObject)
        {
            Bounds2D bounds = SceneGeometry.GetBounds(sceneObject);
            Vector2F position = sceneObject.Position;
            Vector2F velocity = sceneObject.Velocity;
            float restitution = sceneObject.Restitution;

            if (bounds.Min.X < 0f)
            {
                position = new Vector2F(position.X - bounds.Min.X, position.Y);
                if (velocity.X < 0f)
                {
                    velocity = new Vector2F(-velocity.X * restitution, velocity.Y);
                }
            }
            else if (bounds.Max.X > scene.WorldSize.X)
            {
                position = new Vector2F(position.X - (bounds.Max.X - scene.WorldSize.X), position.Y);
                if (velocity.X > 0f)
                {
                    velocity = new Vector2F(-velocity.X * restitution, velocity.Y);
                }
            }

            if (bounds.Min.Y < 0f)
            {
                position = new Vector2F(position.X, position.Y - bounds.Min.Y);
                if (velocity.Y < 0f)
                {
                    velocity = new Vector2F(velocity.X, -velocity.Y * restitution);
                }
            }
            else if (bounds.Max.Y > scene.WorldSize.Y)
            {
                position = new Vector2F(position.X, position.Y - (bounds.Max.Y - scene.WorldSize.Y));
                if (velocity.Y > 0f)
                {
                    velocity = new Vector2F(velocity.X, -velocity.Y * restitution);
                    if (MathF.Abs(velocity.Y) < 25f)
                    {
                        velocity = new Vector2F(velocity.X, 0f);
                    }
                }
            }

            sceneObject.Position = position;
            sceneObject.Velocity = velocity;
        }
    }
}
