// --------------------------------------------------------------------------
//  File: ChainsawSystem.cs
//  Alis: INFERNAL PROTOCOL - fuel-driven chainsaw execution that restores ammunition
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The chainsaw system class
    /// </summary>
    public sealed class ChainsawSystem
    {
        /// <summary>
        /// Gets or sets the value of the equipped
        /// </summary>
        public bool Equipped { get; private set; }
        /// <summary>
        /// Gets or sets the value of the active
        /// </summary>
        public bool Active { get; private set; }
        /// <summary>
        /// Gets or sets the value of the target
        /// </summary>
        public Enemy Target { get; private set; }
        /// <summary>
        /// Gets or sets the value of the timer
        /// </summary>
        public float Timer { get; private set; }
        /// <summary>
        /// Gets or sets the value of the duration
        /// </summary>
        public float Duration { get; private set; } = GameConfig.ChainsawKillTime;
        /// <summary>
        /// Gets or sets the value of the consumed
        /// </summary>
        public bool Consumed { get; private set; }
        /// <summary>
        /// Gets or sets the value of the damage applied
        /// </summary>
        public bool DamageApplied { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total executions
        /// </summary>
        public int TotalExecutions { get; private set; }
        /// <summary>
        /// Gets or sets the value of the ammo restored
        /// </summary>
        public float AmmoRestored { get; private set; }
        /// <summary>
        /// Gets the value of the player invulnerable
        /// </summary>
        public bool PlayerInvulnerable => Active;
        /// <summary>
        /// Gets the value of the progress
        /// </summary>
        public float Progress => Active ? GameConfig.Clamp(Timer / Math.Max(0.01f, Duration), 0f, 1f) : 0f;

        /// <summary>
        /// Resets this instance
        /// </summary>
        public void Reset()
        {
            Equipped = false;
            Active = false;
            Target = null;
            Timer = 0f;
            Consumed = false;
            DamageApplied = false;
        }

        /// <summary>
        /// Finds the target using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The best</returns>
        public Enemy FindTarget(InfernalGame game)
        {
            if (game == null || game.Player == null) return null;
            Enemy best = null;
            float bestScore = float.MaxValue;
            Vec2 forward = game.Player.Forward;
            for (int i = 0; i < game.Enemies.Enemies.Count; i++)
            {
                Enemy e = game.Enemies.Enemies[i];
                if (!e.IsAlive || e.IsBoss) continue;
                float dist = Vec2.Distance(game.Player.Position, e.Position);
                if (dist > GameConfig.ChainsawRange + e.Radius * 0.4f) continue;
                if (dist > 1.25f)
                {
                    Vec2 to = (e.Position - game.Player.Position).Normalized;
                    if (Vec2.Dot(to, forward) < 0.15f) continue;
                }

                float score = dist - Vec2.Dot((e.Position - game.Player.Position).Normalized, forward) * 0.6f;
                if (score < bestScore) { bestScore = score; best = e; }
            }

            return best;
        }

        /// <summary>
        /// Tries the activate using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The bool</returns>
        public bool TryActivate(InfernalGame game)
        {
            if (Active || game == null || game.Player == null || game.Player.IsDead) return false;
            Enemy target = FindTarget(game);
            if (target == null || game.Resources.Fuel < GameConfig.ChainsawFuelPerExecution)
            {
                if (target != null && game.Resources.Fuel < GameConfig.ChainsawFuelPerExecution)
                {
                    game.ShowNotification("NOT ENOUGH FUEL FOR CHAINSAW", NotificationSeverity.Warning, 1.6f);
                    game.QueueSound("empty");
                    Equipped = false;
                }
                else
                {
                    Equipped = !Equipped;
                    if (Equipped) game.QueueSound("chainsaw");
                }

                return false;
            }

            Active = true;
            Equipped = true;
            Target = target;
            Timer = 0f;
            Consumed = false;
            DamageApplied = false;
            target.AttackPending = false;
            target.State = EnemyAIState.Stunned;
            target.StunTimer = Math.Max(target.StunTimer, Duration + 0.15f);
            target.Path.Clear();
            game.CombatDirector.ReleaseAttackToken(target);
            game.WeaponManager.CancelReload();
            Vec2 to = target.Position - game.Player.Position;
            if (to.LengthSquared > 0.001f) game.Player.Yaw = (float)Math.Atan2(to.Y, to.X);
            game.QueueSound("chainsaw");
            game.Player.AddShake(0.25f);
            return true;
        }

        /// <summary>
        /// Updates the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="dt">The dt</param>
        public void Update(InfernalGame game, float dt)
        {
            if (!Active || game == null) return;
            Timer += dt;
            if (Target == null || !Target.IsAlive)
            {
                Active = false;
                Equipped = false;
                Target = null;
                return;
            }

            Vec2 to = Target.Position - game.Player.Position;
            if (to.LengthSquared > 0.001f) game.Player.Yaw = (float)Math.Atan2(to.Y, to.X);

            if (!Consumed && Timer >= 0.16f)
            {
                Consumed = true;
                if (!game.Resources.ConsumeFuel(GameConfig.ChainsawFuelPerExecution))
                {
                    Active = false;
                    Equipped = false;
                    return;
                }
            }

            if (!DamageApplied && Timer >= 0.26f)
            {
                DamageApplied = true;
                DamageInfo info = new DamageInfo
                {
                    Amount = Target.Health + 999f, Type = DamageType.Chainsaw, FromPlayer = true,
                    IsExplosive = true, Origin = game.Player.Position, Direction = game.Player.Forward
                };
                game.DamageSystem.DamageEnemy(game, Target, info);
                float restored = game.Resources.AddAmmo(GameConfig.ChainsawAmmoRestore);
                AmmoRestored += restored;
                TotalExecutions++;
                game.Player.AddShake(0.65f);
                game.Effects.ChainsawSpray(Target.Position, Target.Z + Target.Height * 0.5f);
                game.ShowNotification("CHAINSAW EXECUTION  +" + (int)Math.Round(restored) + " AMMO", NotificationSeverity.Positive, 2.0f);
            }

            if (Timer >= Duration)
            {
                Active = false;
                Equipped = false;
                Target = null;
            }
        }
    }
}
