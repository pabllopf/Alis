using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     The 2D scene document used by the editor and the preview runtime.
    /// </summary>
    public sealed class SceneDocument
    {
        /// <summary>
        ///     Gets or sets the scene name.
        /// </summary>
        public string Name { get; set; } = "Untitled Scene";

        /// <summary>
        ///     Gets or sets the world size in world units.
        /// </summary>
        public Vector2F WorldSize { get; set; } = new Vector2F(1280f, 720f);

        /// <summary>
        ///     Gets or sets the background color.
        /// </summary>
        public Vector4F BackgroundColor { get; set; } = new Vector4F(0.08f, 0.09f, 0.11f, 1f);

        /// <summary>
        ///     Gets or sets the gravity used by the simple 2D simulation.
        /// </summary>
        public float Gravity { get; set; } = 980f;

        /// <summary>
        ///     Gets or sets the next object identifier.
        /// </summary>
        public int NextId { get; set; } = 1;

        /// <summary>
        ///     Gets or sets the scene objects.
        /// </summary>
        public List<SceneObject> Objects { get; set; } = new List<SceneObject>();

        /// <summary>
        ///     Finds an object by identifier.
        /// </summary>
        public SceneObject FindObject(int id)
        {
            for (int i = 0; i < Objects.Count; i++)
            {
                if (Objects[i].Id == id)
                {
                    return Objects[i];
                }
            }

            return null;
        }

        /// <summary>
        ///     Returns the next render order value.
        /// </summary>
        public int GetNextOrder()
        {
            int max = -1;
            for (int i = 0; i < Objects.Count; i++)
            {
                if (Objects[i].Order > max)
                {
                    max = Objects[i].Order;
                }
            }

            return max + 1;
        }

        /// <summary>
        ///     Creates a deep copy of the scene.
        /// </summary>
        public SceneDocument Clone()
        {
            SceneDocument clone = new SceneDocument
            {
                Name = Name,
                WorldSize = WorldSize,
                BackgroundColor = BackgroundColor,
                Gravity = Gravity,
                NextId = NextId,
                Objects = new List<SceneObject>(Objects.Count)
            };

            for (int i = 0; i < Objects.Count; i++)
            {
                clone.Objects.Add(Objects[i].Clone());
            }

            return clone;
        }

        /// <summary>
        ///     Creates the sample scene loaded when the editor starts.
        /// </summary>
        public static SceneDocument CreateSampleScene()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Sample 2D Scene",
                NextId = 7
            };

            scene.Objects.Add(new SceneObject
            {
                Id = 1,
                Name = "Ground",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(640f, 680f),
                Size = new Vector2F(1220f, 60f),
                Color = new Vector4F(0.18f, 0.32f, 0.22f, 1f),
                CornerRadius = 4f,
                Order = 0,
                PhysicsEnabled = true,
                Static = true,
                Friction = 0.7f
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 2,
                Name = "Platform",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(760f, 470f),
                Size = new Vector2F(220f, 24f),
                Color = new Vector4F(0.28f, 0.34f, 0.42f, 1f),
                CornerRadius = 4f,
                Order = 0,
                PhysicsEnabled = true,
                Static = true,
                Friction = 0.6f
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 3,
                Name = "Player",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(300f, 560f),
                Size = new Vector2F(48f, 64f),
                Color = new Vector4F(0.25f, 0.62f, 0.95f, 1f),
                CornerRadius = 6f,
                Order = 1,
                PhysicsEnabled = true,
                Static = false,
                Velocity = new Vector2F(80f, 0f),
                GravityScale = 1f,
                Restitution = 0.15f,
                Friction = 0.35f
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 4,
                Name = "Crate",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(120f, 250f),
                Rotation = 12f,
                Size = new Vector2F(72f, 72f),
                Color = new Vector4F(0.88f, 0.56f, 0.22f, 1f),
                CornerRadius = 4f,
                Order = 1,
                PhysicsEnabled = true,
                Static = false,
                Restitution = 0.25f,
                Friction = 0.45f
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 5,
                Name = "Coin",
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(820f, 420f),
                Size = new Vector2F(34f, 34f),
                Color = new Vector4F(0.98f, 0.78f, 0.22f, 1f),
                Order = 2,
                PhysicsEnabled = true,
                Static = false,
                Velocity = new Vector2F(60f, -30f),
                GravityScale = 0.35f,
                Restitution = 0.6f
            });

            scene.Objects.Add(new SceneObject
            {
                Id = 6,
                Name = "Spikes",
                Shape = SceneShapeKind.Triangle,
                Position = new Vector2F(1060f, 615f),
                Size = new Vector2F(70f, 70f),
                Color = new Vector4F(0.92f, 0.28f, 0.32f, 1f),
                Order = 1,
                PhysicsEnabled = true,
                Static = true
            });

            return scene;
        }
    }
}
