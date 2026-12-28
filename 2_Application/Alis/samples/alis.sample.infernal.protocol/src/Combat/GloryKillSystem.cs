// --------------------------------------------------------------------------
//  File: GloryKillSystem.cs
//  Alis: INFERNAL PROTOCOL - stagger executions, foreground sequence and health recovery
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    public sealed class GloryKillSystem
    {
        public bool Active { get; private set; }
        public Enemy Target { get; private set; }
        public float Timer { get; private set; }
        public float Duration { get; private set; } = GameConfig.GloryDuration;
        public int Variation { get; private set; }
        public bool ImpactApplied { get; private set; }
        public Enemy PromptTarget { get; private set; }
        public bool PromptVisible => !Active && PromptTarget != null;
        public bool PlayerInvulnerable => Active;
        public int TotalGloryKills { get; private set; }
        public float HealthRestored { get; private set; }

        public void Reset()
        {
            Active = false;
            Target = null;
            Timer = 0f;
            ImpactApplied = false;
            PromptTarget = null;
            TotalGloryKills = 0;
            HealthRestored = 0f;
        }

        public void UpdatePrompt(InfernalGame game)
        {
            if (game == null || game.Player == null || game.Player.IsDead || Active)
            {
                PromptTarget = null;
                return;
            }

            PromptTarget = game.Enemies.NearestStaggered(game.Player.Position, GameConfig.GloryRange, game.Player.Forward, true);
        }

        public bool TryStart(InfernalGame game)
        {
            if (Active || game == null || game.Player == null || game.Player.IsDead) return false;
            Enemy target = game.Enemies.NearestStaggered(game.Player.Position, GameConfig.GloryRange, game.Player.Forward, true);
            if (target == null) return false;
            Active = true;
            Target = target;
            Timer = 0f;
            Duration = GameConfig.GloryDuration;
            ImpactApplied = false;
            Variation = ((int)target.Kind + target.RuntimeId) % 4;
            target.AttackPending = false;
            target.State = EnemyAIState.Staggered;
            target.StaggerTimer = Math.Max(target.StaggerTimer, Duration + 0.2f);
            game.CombatDirector.ReleaseAttackToken(target);
            Vec2 to = target.Position - game.Player.Position;
            if (to.LengthSquared > 0.001f) game.Player.Yaw = (float)Math.Atan2(to.Y, to.X);
            game.WeaponManager.CancelReload();
            game.QueueSound("glory_kill");
            game.Player.AddShake(0.22f);
            game.Effects.GlorySlash(target.Position, target.Z + target.Height * 0.5f, Variation);
            return true;
        }

        public void Update(InfernalGame game, float dt)
        {
            if (!Active) { UpdatePrompt(game); return; }
            if (game == null || game.Player == null) { Cancel(); return; }
            Timer += dt;
            if (Target == null || !Target.IsAlive)
            {
                if (Timer >= 0.25f) Cancel();
                return;
            }

            Vec2 to = Target.Position - game.Player.Position;
            if (to.LengthSquared > 0.001f) game.Player.Yaw = (float)Math.Atan2(to.Y, to.X);
            if (!ImpactApplied && Timer >= 0.20f)
            {
                ImpactApplied = true;
                game.DamageSystem.DamageEnemy(game, Target, new DamageInfo
                {
                    Amount = Target.Health + 999f, Type = DamageType.Glory, FromPlayer = true, IsWeakPoint = true,
                    IsExplosive = true, Origin = game.Player.Position, Direction = game.Player.Forward
                });
                float healed = game.Resources.Heal(GameConfig.GloryHeal);
                HealthRestored += healed;
                TotalGloryKills++;
                game.Player.AddShake(0.55f);
                game.Effects.GloryImpact(Target.Position, Target.Z + Target.Height * 0.35f, Variation);
                game.ShowNotification("GLORY KILL  +" + (int)Math.Round(healed) + " HEALTH", NotificationSeverity.Positive, 1.8f);
            }

            if (Timer >= Duration)
            {
                Active = false;
                Target = null;
                PromptTarget = null;
            }
        }

        public void Cancel()
        {
            Active = false;
            Target = null;
            Timer = 0f;
            ImpactApplied = false;
        }
    }
}
