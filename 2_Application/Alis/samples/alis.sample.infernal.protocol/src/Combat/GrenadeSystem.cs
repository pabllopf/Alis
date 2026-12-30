// --------------------------------------------------------------------------
//  File: GrenadeSystem.cs
//  Alis: INFERNAL PROTOCOL - secondary grenade launcher cooldown and throw logic
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The grenade system class
    /// </summary>
    public sealed class GrenadeSystem
    {
        /// <summary>
        /// Gets or sets the value of the cooldown
        /// </summary>
        public float Cooldown { get; private set; }
        /// <summary>
        /// Gets or sets the value of the max cooldown
        /// </summary>
        public float MaxCooldown { get; set; } = 0.85f;
        /// <summary>
        /// Gets or sets the value of the total thrown
        /// </summary>
        public int TotalThrown { get; private set; }
        /// <summary>
        /// Gets the value of the ready
        /// </summary>
        public bool Ready => Cooldown <= 0f;

        /// <summary>
        /// Resets this instance
        /// </summary>
        public void Reset()
        {
            Cooldown = 0f;
            TotalThrown = 0;
        }

        /// <summary>
        /// Updates the dt
        /// </summary>
        /// <param name="dt">The dt</param>
        public void Update(float dt)
        {
            if (dt > 0f && Cooldown > 0f) Cooldown = System.Math.Max(0f, Cooldown - dt);
        }

        /// <summary>
        /// Tries the throw using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The bool</returns>
        public bool TryThrow(InfernalGame game)
        {
            if (game == null || game.Player == null || game.Player.IsDead || Cooldown > 0f) return false;
            if (!game.Resources.ConsumeGrenade()) return false;
            Vec2 dir = game.Player.Forward;
            Projectile p = game.Projectiles.SpawnGrenade(game.Player.Position + dir * 0.45f, game.Player.EyeZ - 0.12f, dir, 88f);
            if (p == null)
            {
                game.Resources.AddGrenades(1);
                return false;
            }

            Cooldown = MaxCooldown;
            TotalThrown++;
            game.QueueSound("rocket");
            game.Player.AddShake(0.18f);
            return true;
        }
    }
}
