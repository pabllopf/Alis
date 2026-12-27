using System;
using Alis.App.Engine.Engine2D;

namespace Alis.Game.Scripts
{
    /// <summary>
    ///     Project C# script behaviour. Register it in the script registry to attach it to scene objects.
    /// </summary>
    public sealed class PlayerController : SceneScriptBehaviour
    {
        /// <summary>Gets or sets the movement speed in world units per second.</summary>
        public float Speed { get; set; } = 120f;

        /// <summary>Called once when the script instance starts.</summary>
        public override void OnStart()
        {
            base.OnStart();
        }

        /// <summary>Called once per simulation step.</summary>
        public override void OnUpdate(float deltaTime)
        {
            Owner.Position = new Alis.Core.Aspect.Math.Vector.Vector2F(
                Owner.Position.X + (Speed * deltaTime), Owner.Position.Y);
        }
    }
}
