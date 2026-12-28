// --------------------------------------------------------------------------
//  File: GrenadeSystem.cs
//  Alis: INFERNAL PROTOCOL - secondary grenade launcher cooldown and throw logic
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.InfernalProtocol
{
    public sealed class GrenadeSystem
    {
        public float Cooldown { get; private set; }
        public float MaxCooldown { get; set; } = 0.85f;
        public int TotalThrown { get; private set; }
        public bool Ready => Cooldown <= 0f;

        public void Reset()
        {
            Cooldown = 0f;
            TotalThrown = 0;
        }

        public void Update(float dt)
        {
            if (dt > 0f && Cooldown > 0f) Cooldown = System.Math.Max(0f, Cooldown - dt);
        }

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
