// --------------------------------------------------------------------------
//  File: BossStateMachine.cs
//  Alis: INFERNAL PROTOCOL - three-phase boss attack patterns, charges, rings and teleports
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The boss state machine class
    /// </summary>
    public static class BossStateMachine
    {
        /// <summary>
        /// Updates the e
        /// </summary>
        /// <param name="e">The </param>
        /// <param name="game">The game</param>
        /// <param name="dt">The dt</param>
        public static void Update(Enemy e, InfernalGame game, float dt)
        {
            if (e == null || game == null || !e.IsAlive || dt <= 0f) return;
            if (e.SpawnTimer > 0f || e.State == EnemyAIState.Dying || e.State == EnemyAIState.Dead) return;
            if (e.State == EnemyAIState.Staggered)
            {
                e.StaggerTimer -= dt;
                if (e.StaggerTimer <= 0f) { e.State = EnemyAIState.Chase; e.StunTimer = 0f; }
                return;
            }

            if (e.State == EnemyAIState.Stunned)
            {
                e.StunTimer -= dt;
                if (e.StunTimer <= 0f) { e.State = EnemyAIState.Chase; }
                return;
            }

            if (e.HitStun > 0f) return;
            PlayerController player = game.Player;
            WorldMap map = game.Map;
            if (player == null || map == null || player.IsDead) { e.State = EnemyAIState.Idle; return; }
            BossStats stats = e.BossStats;
            float distance = Vec2.Distance(e.Position, player.Position);
            Vec2 toPlayer = distance > 0.001f ? (player.Position - e.Position) / distance : Vec2.UnitX;
            float toPlayerYaw = (float)Math.Atan2(toPlayer.Y, toPlayer.X);

            int desiredPhase = e.HealthRatio > 0.66f ? 1 : e.HealthRatio > 0.33f ? 2 : 3;
            if (desiredPhase != e.Phase)
            {
                e.Phase = desiredPhase;
                e.PhaseBannerTimer = 2.4f;
                e.AttackPending = false;
                e.ChargeTimer = 0f;
                game.QueueSound("boss_roar");
                game.ShowNotification(e.Name + "  //  PHASE " + desiredPhase, NotificationSeverity.Danger, 3f);
                game.Player.AddShake(0.55f);
                game.Statistics?.RecordEvent("BOSS_PHASE");
                if (desiredPhase >= 2)
                {
                    int spawned = 0;
                    for (int i = 0; i < 2; i++)
                    {
                        Vec2 pos = e.Position + Vec2.FromAngle(e.Age + i * 2.5f) * (e.Radius + 1.8f);
                        if (!map.IsPositionFree(pos, 0.4f)) continue;
                        Enemy add = game.Enemies.Spawn(desiredPhase == 2 ? EnemyKind.Imp : EnemyKind.HellWalker, pos, toPlayerYaw, 0.35f, true);
                        if (add != null) { add.State = EnemyAIState.Chase; game.Effects.SpawnPortal(pos, 1.5f); spawned++; }
                    }
                    if (spawned > 0) game.ShowNotification("ESCORTS INBOUND", NotificationSeverity.Warning, 2f);
                }
                else
                {
                    e.Shield = 0f;
                }

                if (desiredPhase == 2 && e.BossKind == BossKind.VoidSovereign) e.Shield = e.MaxHealth * 0.08f;
                e.AttackCooldown = 0.8f;
                e.SpecialCooldown = 1.8f;
            }

            if (e.AttackCooldown > 0f) e.AttackCooldown -= dt;
            if (e.SpecialCooldown > 0f) e.SpecialCooldown -= dt;
            if (e.TeleportCooldown > 0f) e.TeleportCooldown -= dt;
            if (e.StaggerCooldown > 0f) e.StaggerCooldown -= dt;

            if (e.ChargeTimer > 0f)
            {
                e.ChargeTimer -= dt;
                Vec2 next = e.Position + e.ChargeDirection * (8.5f * dt);
                if (map.IsPositionFree(next, e.Radius * 0.9f)) e.Position = next;
                else e.ChargeTimer = 0f;
                e.Facing = EnemyAI.RotateTowards(e.Facing, (float)Math.Atan2(e.ChargeDirection.Y, e.ChargeDirection.X), dt * 8f);
                if (Vec2.Distance(e.Position, player.Position) <= e.Radius + GameConfig.PlayerRadius + 0.35f)
                {
                    game.DamageSystem.DamagePlayer(game, stats.Damage * 1.01f, DamageType.Melee, e.Position);
                    game.Player.AddShake(0.5f);
                    e.ChargeTimer = 0f;
                    game.Effects.Explosion(e.Position, 0.4f, 1.6f, new Color32(255, 140, 60));
                }
                return;
            }

            if (e.AttackPending)
            {
                e.State = EnemyAIState.Attack;
                e.AttackWindup -= dt;
                e.Facing = EnemyAI.RotateTowards(e.Facing, toPlayerYaw, dt * 5f);
                if (e.AttackWindup <= 0f)
                {
                    e.AttackPending = false;
                    if (distance <= e.Radius + 2.6f)
                    {
                        game.DamageSystem.DamagePlayer(game, stats.Damage * (1f + 0.15f * (e.Phase - 1)), DamageType.Melee, e.Position);
                        game.Player.AddShake(0.5f);
                        game.Effects.Explosion(e.Position + toPlayer * (e.Radius + 0.6f), 0.4f, 2.0f, new Color32(255, 110, 50));
                        game.QueueSound("explosion");
                    }

                    e.AttackCooldown = stats.AttackCooldown * (e.Phase == 3 ? 0.78f : 1f);
                    game.CombatDirector.ReleaseAttackToken(e);
                    e.State = EnemyAIState.Chase;
                }

                return;
            }

            if (e.SpecialCooldown <= 0f)
            {
                PerformSpecial(e, game, distance, toPlayer, toPlayerYaw);
                return;
            }

            if (e.AttackCooldown <= 0f && distance <= e.Radius + 2.4f && game.CombatDirector.RequestAttackToken(e, false))
            {
                e.State = EnemyAIState.Attack;
                e.AttackPending = true;
                e.AttackWindup = 0.55f;
                e.Facing = toPlayerYaw;
                return;
            }

            if (e.AttackCooldown <= 0f && distance > e.Radius + 2.2f && game.CombatDirector.RequestAttackToken(e, true))
            {
                int shots = e.Phase;
                Vec2 origin = e.Position + toPlayer * (e.Radius * 0.6f);
                float z = e.Z + e.Height * 0.6f;
                for (int i = 0; i < shots; i++)
                {
                    float offset = (i - (shots - 1) * 0.5f) * 0.16f;
                    Vec2 dir = Vec2.Rotate(toPlayer, offset);
                    Projectile p = game.Projectiles.Spawn(ProjectileKind.EnemyFire, ProjectileOwner.Enemy, origin, z, dir,
                        stats.ProjectileSpeed, stats.Damage * 0.58f, 36f, DamageType.Fire, 0.24f);
                    if (p != null) { p.ExplosiveRadius = 0.8f; p.OwnerId = e.RuntimeId; }
                }

                game.Effects.MuzzleFlash(e.Position, z, false);
                game.QueueSound("rocket");
                e.AttackCooldown = stats.AttackCooldown * (e.Phase == 3 ? 0.8f : 1.05f);
                game.CombatDirector.ReleaseAttackToken(e);
                return;
            }

            // Movement: chase until preferred range, or strafe around the player.
            Vec2 moveDir = Vec2.Zero;
            bool move = false;
            if (distance > Math.Max(2.8f, stats.PreferredRange - 1.2f))
            {
                e.RepathTimer -= dt;
                if (e.RepathTimer <= 0f || e.Path.Count == 0)
                {
                    e.Path = NavigationSystem.FindPath(map, e.Position, player.Position);
                    e.PathIndex = 0;
                    e.RepathTimer = 0.5f;
                }

                if (NavigationSystem.HasLineOfSight(map, e.Position, player.Position, 30f) && distance < 7f)
                {
                    moveDir = toPlayer;
                    move = true;
                }
                else
                {
                    while (e.PathIndex < e.Path.Count)
                    {
                        Vec2 node = NavigationSystem.GridCenter(e.Path[e.PathIndex]);
                        Vec2 diff = node - e.Position;
                        if (diff.LengthSquared < 0.13f) { e.PathIndex++; continue; }
                        moveDir = diff.Normalized;
                        move = true;
                        break;
                    }
                }
            }
            else
            {
                Vec2 perp = new Vec2(-toPlayer.Y, toPlayer.X) * (((game.TimeTicks / 2 + e.RuntimeId) & 1) == 0 ? 1f : -1f);
                moveDir = (perp + toPlayer * (distance < 2.5f ? -0.5f : 0.1f)).Normalized;
                move = true;
            }

            if (move && moveDir.LengthSquared > 0.001f)
            {
                float speed = stats.Speed * (1f + 0.18f * (e.Phase - 1));
                Vec2 next = e.Position + moveDir * (speed * dt);
                if (map.IsPositionFree(next, e.Radius * 0.85f)) e.Position = next;
                e.Facing = EnemyAI.RotateTowards(e.Facing, toPlayerYaw, dt * 2.4f);
            }

            e.Z = map.FloorHeightAt(e.Position);
        }

        /// <summary>
        /// Performs the special using the specified e
        /// </summary>
        /// <param name="e">The </param>
        /// <param name="game">The game</param>
        /// <param name="distance">The distance</param>
        /// <param name="toPlayer">The to player</param>
        /// <param name="toPlayerYaw">The to player yaw</param>
        private static void PerformSpecial(Enemy e, InfernalGame game, float distance, Vec2 toPlayer, float toPlayerYaw)
        {
            WorldMap map = game.Map;
            PlayerController player = game.Player;
            BossStats stats = e.BossStats;
            float z = e.Z + e.Height * 0.58f;
            Vec2 origin = e.Position + toPlayer * (e.Radius * 0.55f);
            game.QueueSound("boss_roar");
            switch (e.BossKind)
            {
                case BossKind.AbyssalTitan:
                    if (e.Phase == 1 && distance > 4.2f)
                    {
                        SpawnFan(game, e, origin, z, toPlayer, 5, 0.18f, stats.ProjectileSpeed, stats.Damage * 0.55f, 1.1f, false);
                        e.SpecialCooldown = 3.1f;
                    }
                    else if (e.Phase == 2)
                    {
                        SpawnFan(game, e, origin, z, toPlayer, 7, 0.16f, stats.ProjectileSpeed * 1.05f, stats.Damage * 0.55f, 1.2f, false);
                        game.Enemies.SummonMinions(game, e);
                        e.SpecialCooldown = 2.8f;
                    }
                    else
                    {
                        SpawnRing(game, e, origin, z, 12, stats.ProjectileSpeed, stats.Damage * 0.5f, 0.9f, false);
                        e.SpecialCooldown = 2.2f;
                    }

                    if (distance <= 3.3f)
                    {
                        game.DamageSystem.DamagePlayer(game, stats.Damage * 1.1f, DamageType.Explosive, e.Position);
                        game.Player.AddShake(0.45f);
                    }

                    break;
                case BossKind.IronDevourer:
                    if (e.Phase == 1 && distance < 9f)
                    {
                        e.ChargeDirection = toPlayer;
                        e.ChargeTimer = 0.55f;
                        e.SpecialCooldown = 3.0f;
                    }
                    else if (e.Phase == 2)
                    {
                        SpawnFan(game, e, origin, z, toPlayer, 6, 0.2f, stats.ProjectileSpeed * 1.1f, stats.Damage * 0.65f, 1.8f, false);
                        e.SpecialCooldown = 2.5f;
                    }
                    else
                    {
                        SpawnRing(game, e, origin, z, 9, stats.ProjectileSpeed, stats.Damage * 0.62f, 1.5f, false);
                        e.ChargeDirection = toPlayer;
                        e.ChargeTimer = 0.42f;
                        e.SpecialCooldown = 1.9f;
                    }

                    break;
                default:
                    // Void Sovereign: teleport, homing orbs and spiral energy rings.
                    if (e.TeleportCooldown <= 0f && (distance < 3.4f || e.Phase >= 2))
                    {
                        game.Effects.Explosion(e.Position, 0.5f, 2.4f, new Color32(130, 90, 255));
                        for (int attempt = 0; attempt < 18; attempt++)
                        {
                            float angle = (attempt * 2.399f) + e.Age;
                            Vec2 candidate = player.Position + Vec2.FromAngle(angle) * (5.5f + (attempt % 3));
                            if (map.IsPositionFree(candidate, e.Radius * 1.2f) && map.FloorHeightAt(candidate) < 0.2f)
                            {
                                e.Position = candidate;
                                game.Effects.SpawnPortal(candidate, 1.8f);
                                break;
                            }
                        }

                        e.TeleportCooldown = 4.6f;
                    }

                    if (e.Phase == 1)
                    {
                        SpawnFan(game, e, origin, z, toPlayer, 3, 0.22f, stats.ProjectileSpeed, stats.Damage * 0.55f, 1.0f, true);
                        e.SpecialCooldown = 2.7f;
                    }
                    else if (e.Phase == 2)
                    {
                        SpawnRing(game, e, origin, z, 7, stats.ProjectileSpeed, stats.Damage * 0.52f, 0.9f, true);
                        e.SpecialCooldown = 2.3f;
                    }
                    else
                    {
                        SpawnRing(game, e, origin, z, 13, stats.ProjectileSpeed, stats.Damage * 0.55f, 0.8f, true);
                        e.SpecialCooldown = 1.75f;
                    }

                    break;
            }

            game.Effects.MuzzleFlash(e.Position, z, false);
            game.Statistics?.RecordEvent("BOSS_SPECIAL");
        }

        /// <summary>
        /// Spawns the fan using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="e">The </param>
        /// <param name="origin">The origin</param>
        /// <param name="z">The </param>
        /// <param name="dir">The dir</param>
        /// <param name="count">The count</param>
        /// <param name="spread">The spread</param>
        /// <param name="speed">The speed</param>
        /// <param name="damage">The damage</param>
        /// <param name="explosiveRadius">The explosive radius</param>
        /// <param name="homing">The homing</param>
        private static void SpawnFan(InfernalGame game, Enemy e, Vec2 origin, float z, Vec2 dir, int count, float spread,
            float speed, float damage, float explosiveRadius, bool homing)
        {
            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * 0.5f) * spread;
                Vec2 shotDir = Vec2.Rotate(dir, offset);
                Projectile p = game.Projectiles.Spawn(ProjectileKind.EnemyFire, ProjectileOwner.Enemy, origin, z, shotDir, speed, damage, 36f,
                    homing ? DamageType.Energy : DamageType.Fire, 0.24f);
                if (p == null) continue;
                p.OwnerId = e.RuntimeId;
                p.ExplosiveRadius = explosiveRadius;
                p.Homing = homing;
            }
        }

        /// <summary>
        /// Spawns the ring using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="e">The </param>
        /// <param name="origin">The origin</param>
        /// <param name="z">The </param>
        /// <param name="count">The count</param>
        /// <param name="speed">The speed</param>
        /// <param name="damage">The damage</param>
        /// <param name="explosiveRadius">The explosive radius</param>
        /// <param name="homing">The homing</param>
        private static void SpawnRing(InfernalGame game, Enemy e, Vec2 origin, float z, int count, float speed, float damage,
            float explosiveRadius, bool homing)
        {
            float baseAngle = e.Age * 1.4f;
            for (int i = 0; i < count; i++)
            {
                Vec2 dir = Vec2.FromAngle(baseAngle + i * (float)Math.PI * 2f / count);
                Projectile p = game.Projectiles.Spawn(ProjectileKind.EnemyFire, ProjectileOwner.Enemy, origin, z, dir, speed, damage, 36f,
                    homing ? DamageType.Energy : DamageType.Fire, 0.22f);
                if (p == null) continue;
                p.OwnerId = e.RuntimeId;
                p.ExplosiveRadius = explosiveRadius;
                p.Homing = homing;
            }
        }
    }
}
