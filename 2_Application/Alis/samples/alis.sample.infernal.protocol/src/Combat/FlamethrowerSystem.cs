// --------------------------------------------------------------------------
//  File: FlamethrowerSystem.cs
//  Alis: INFERNAL PROTOCOL - continuous cone flames, burning states and armor generation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The flamethrower system class
    /// </summary>
    public sealed class FlamethrowerSystem
    {
        /// <summary>
        /// The range
        /// </summary>
        public const float Range = 4.3f;
        /// <summary>
        /// The half angle radians
        /// </summary>
        public const float HalfAngleRadians = 0.50f;
        /// <summary>
        /// Gets or sets the value of the equipped
        /// </summary>
        public bool Equipped { get; private set; }
        /// <summary>
        /// Gets or sets the value of the held
        /// </summary>
        public bool Held { get; private set; }
        /// <summary>
        /// Gets the value of the is active
        /// </summary>
        public bool IsActive => Equipped && Held;
        /// <summary>
        /// The tick timer
        /// </summary>
        public float TickTimer;
        /// <summary>
        /// The sound timer
        /// </summary>
        public float SoundTimer;
        /// <summary>
        /// Gets or sets the value of the total ignitions
        /// </summary>
        public int TotalIgnitions { get; private set; }
        /// <summary>
        /// Gets or sets the value of the damage dealt
        /// </summary>
        public float DamageDealt { get; private set; }
        /// <summary>
        /// Gets or sets the value of the fuel burned
        /// </summary>
        public float FuelBurned { get; private set; }

        /// <summary>
        /// Resets this instance
        /// </summary>
        public void Reset()
        {
            Equipped = false;
            Held = false;
            TickTimer = 0f;
            SoundTimer = 0f;
            TotalIgnitions = 0;
            DamageDealt = 0f;
            FuelBurned = 0f;
        }

        /// <summary>
        /// Sets the held using the specified held
        /// </summary>
        /// <param name="held">The held</param>
        public void SetHeld(bool held) => Held = held;

        /// <summary>
        /// Updates the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="dt">The dt</param>
        public void Update(InfernalGame game, float dt)
        {
            if (game == null || dt <= 0f) return;
            if (SoundTimer > 0f) SoundTimer -= dt;
            if (!Held || game.Player == null || game.Player.IsDead || game.PlayerInvulnerable)
            {
                Equipped = false;
                return;
            }

            if (game.Resources.Fuel <= 0f)
            {
                Held = false;
                Equipped = false;
                game.QueueSound("empty");
                game.ShowNotification("FLAMETHROWER OUT OF FUEL", NotificationSeverity.Warning, 1.6f);
                return;
            }

            if (!Equipped)
            {
                Equipped = true;
                game.QueueSound("chainsaw");
            }

            float burn = Math.Min(game.Resources.Fuel, GameConfig.FlameFuelPerSecond * dt);
            if (burn > 0f)
            {
                game.Resources.ConsumeFuel(burn);
                FuelBurned += burn;
            }

            TickTimer -= dt;
            if (TickTimer <= 0f)
            {
                TickTimer = 0.085f;
                ApplyFlameCone(game);
            }

            if (SoundTimer <= 0f)
            {
                SoundTimer = 0.22f;
                game.QueueSound("flamethrower");
                game.Effects.FlameCone(game.Player.Position, game.Player.Forward, Range);
            }
        }

        /// <summary>
        /// Applies the flame cone using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private void ApplyFlameCone(InfernalGame game)
        {
            PlayerController player = game.Player;
            Vec2 forward = player.Forward;
            float cosHalf = (float)Math.Cos(HalfAngleRadians);
            for (int i = 0; i < game.Enemies.Enemies.Count; i++)
            {
                Enemy e = game.Enemies.Enemies[i];
                if (!e.IsAlive) continue;
                Vec2 delta = e.Position - player.Position;
                float dist = delta.Length;
                if (dist > Range + e.Radius) continue;
                if (dist > 0.5f && Vec2.Dot(delta / dist, forward) < cosHalf) continue;
                float falloff = GameConfig.Clamp(1f - dist / Range * 0.55f, 0.35f, 1f);
                e.BurnTimer = Math.Max(e.BurnTimer, 3.6f);
                e.WasBurning = true;
                if (e.BurnTick <= 0f) e.BurnTick = 0.2f;
                if (e.State == EnemyAIState.Idle) { e.State = EnemyAIState.Chase; }
                if (e.BurnTimer >= 3.6f - 0.0001f) TotalIgnitions++;
                DamageResult result = game.DamageSystem.DamageEnemy(game, e, new DamageInfo
                {
                    Amount = 3.4f * falloff, Type = DamageType.Fire, FromPlayer = true, Origin = player.Position,
                    Direction = forward, IsWeakPoint = false, IsExplosive = false
                });
                DamageDealt += result.Applied;
            }
        }
    }
}
