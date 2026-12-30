// --------------------------------------------------------------------------
//  File: EnemyAI.cs
//  Alis: INFERNAL PROTOCOL - enemy state machines, pathing, attacks, dodging and summons
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The enemy ai class
    /// </summary>
    public static class EnemyAI
    {
        /// <summary>
        /// Angles the to using the specified from
        /// </summary>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        /// <returns>The float</returns>
        private static float AngleTo(Vec2 from, Vec2 to) => (float)Math.Atan2(to.Y - from.Y, to.X - from.X);

        /// <summary>
        /// Rotates the towards using the specified current
        /// </summary>
        /// <param name="current">The current</param>
        /// <param name="target">The target</param>
        /// <param name="maxDelta">The max delta</param>
        /// <returns>The float</returns>
        public static float RotateTowards(float current, float target, float maxDelta)
        {
            float diff = target - current;
            while (diff > Math.PI) diff -= (float)Math.PI * 2f;
            while (diff < -Math.PI) diff += (float)Math.PI * 2f;
            if (Math.Abs(diff) <= maxDelta) return target;
            return current + Math.Sign(diff) * maxDelta;
        }

        /// <summary>
        /// Updates the e
        /// </summary>
        /// <param name="e">The </param>
        /// <param name="game">The game</param>
        /// <param name="dt">The dt</param>
        public static void Update(Enemy e, InfernalGame game, float dt)
        {
            if (e == null || game == null || dt <= 0f) return;
            if (e.IsBoss)
            {
                BossStateMachine.Update(e, game, dt);
                return;
            }

            if (e.State == EnemyAIState.Dying || e.State == EnemyAIState.Dead) return;
            if (e.SpawnTimer > 0f) return;
            if (e.State == EnemyAIState.Staggered)
            {
                e.StaggerTimer -= dt;
                if (e.StaggerTimer <= 0f)
                {
                    e.State = EnemyAIState.Chase;
                    e.StateTime = 0f;
                    e.StaggerCooldown = 3.6f;
                }
                return;
            }

            if (e.State == EnemyAIState.Stunned)
            {
                e.StunTimer -= dt;
                if (e.StunTimer <= 0f) { e.State = EnemyAIState.Chase; e.StateTime = 0f; }
                return;
            }

            if (e.State == EnemyAIState.Damaged)
            {
                e.StateTime += dt;
                if (e.StateTime >= 0.16f) { e.State = EnemyAIState.Chase; e.StateTime = 0f; }
                return;
            }

            if (e.HitStun > 0f) return;
            PlayerController player = game.Player;
            WorldMap map = game.Map;
            if (player == null || map == null || player.IsDead)
            {
                e.State = EnemyAIState.Idle;
                return;
            }

            if (e.Age > 0.35f && e.State == EnemyAIState.Idle) e.State = EnemyAIState.Chase;
            if (e.State == EnemyAIState.Patrol) e.State = EnemyAIState.Chase;
            float distance = Vec2.Distance(e.Position, player.Position);
            Vec2 toPlayer = distance > 0.001f ? (player.Position - e.Position) / distance : Vec2.UnitX;
            bool hasLos = NavigationSystem.HasLineOfSight(map, new Vec2(e.Position.X, e.Position.Y), player.Position, 32f);

            if (e.AttackCooldown > 0f) e.AttackCooldown -= dt;
            if (e.SpecialCooldown > 0f) e.SpecialCooldown -= dt;
            if (e.StaggerCooldown > 0f) e.StaggerCooldown -= dt;
            if (e.SummonCooldown > 0f) e.SummonCooldown -= dt;
            if (e.DodgeTimer > 0f)
            {
                e.DodgeTimer -= dt;
                MoveEnemy(e, game, e.DodgeDir, e.Stats.Speed * 1.55f, dt);
                e.Facing = RotateTowards(e.Facing, (float)Math.Atan2(e.DodgeDir.Y, e.DodgeDir.X), dt * 8f);
                return;
            }

            // Active attack wind-up.
            if (e.State == EnemyAIState.Attack || e.State == EnemyAIState.RangedAttack)
            {
                e.StateTime += dt;
                e.Facing = RotateTowards(e.Facing, AngleTo(e.Position, player.Position), dt * 5.5f);
                if (e.AttackPending && e.StateTime >= e.AttackWindup)
                {
                    e.AttackPending = false;
                    PerformAttack(e, game, hasLos);
                    e.AttackCooldown = e.Stats.AttackCooldown * (e.State == EnemyAIState.RangedAttack ? 1.1f : 1f);
                    game.CombatDirector.ReleaseAttackToken(e);
                    e.State = EnemyAIState.Chase;
                    e.StateTime = 0f;
                }
                return;
            }

            // Decide new attacks, requesting an attack slot from the Combat Director so enemies coordinate.
            bool wantRanged = e.IsRanged && hasLos && distance <= e.Stats.PreferredRange + 3.0f && distance >= 1.05f;
            if (wantRanged && e.AttackCooldown <= 0f && game.CombatDirector.RequestAttackToken(e, true))
            {
                e.State = EnemyAIState.RangedAttack;
                e.StateTime = 0f;
                e.AttackPending = true;
                e.AttackWindup = e.Stats.AttackWindup;
                return;
            }

            if (distance <= e.Stats.AttackRange && e.AttackCooldown <= 0f && game.CombatDirector.RequestAttackToken(e, false))
            {
                e.State = EnemyAIState.Attack;
                e.StateTime = 0f;
                e.AttackPending = true;
                e.AttackWindup = e.Stats.AttackWindup * 0.82f;
                return;
            }

            // Summoner support behaviour.
            if (e.Stats.Summoner && e.SummonCooldown <= 0f && hasLos && distance < 13f)
            {
                e.SummonCooldown = 6.8f;
                game.Enemies.SummonMinions(game, e);
            }

            // Agile imps periodically dodge sideways.
            if (e.Kind == EnemyKind.Imp && e.SpecialCooldown <= 0f && hasLos && distance < 11f && distance > 2.2f)
            {
                Vec2 perp = new Vec2(-toPlayer.Y, toPlayer.X);
                if (((game.TimeTicks + e.RuntimeId) & 1) != 0) perp = -perp;
                if (!map.IsPositionFree(e.Position + perp * 0.8f, e.Radius)) perp = -perp;
                e.DodgeDir = perp;
                e.DodgeTimer = 0.28f + 0.06f * (e.RuntimeId % 3);
                e.SpecialCooldown = 2.6f + 0.2f * (e.RuntimeId % 4);
                e.State = EnemyAIState.Dodge;
                return;
            }

            // Movement intent.
            Vec2 moveDir = Vec2.Zero;
            bool move = false;
            float speed = e.Stats.Speed;
            if (e.IsRanged)
            {
                if (!hasLos || distance > e.Stats.PreferredRange + 1.2f)
                {
                    move = true;
                    e.State = EnemyAIState.Chase;
                    FollowPath(e, map, player.Position, dt, out moveDir);
                }
                else if (distance < e.Stats.PreferredRange - 2.0f)
                {
                    move = true;
                    e.State = EnemyAIState.Approach;
                    moveDir = -toPlayer;
                    Vec2 next = e.Position + moveDir * (speed * dt);
                    if (!map.IsPositionFree(next, e.Radius)) moveDir = new Vec2(-toPlayer.Y, toPlayer.X) * (((e.RuntimeId + game.TimeTicks) & 1) == 0 ? 1f : -1f);
                }
                else
                {
                    e.State = EnemyAIState.Chase;
                    Vec2 perp = new Vec2(-toPlayer.Y, toPlayer.X) * (((e.RuntimeId + game.TimeTicks / 2) & 1) == 0 ? 1f : -1f);
                    moveDir = (perp + toPlayer * 0.12f).Normalized;
                    move = map.IsPositionFree(e.Position + moveDir * 0.45f, e.Radius);
                    speed *= 0.72f;
                }
            }
            else
            {
                if (distance > e.Stats.AttackRange * 0.86f)
                {
                    move = true;
                    e.State = EnemyAIState.Chase;
                    FollowPath(e, map, player.Position, dt, out moveDir);
                    if (distance < 2.4f && hasLos)
                    {
                        moveDir = toPlayer;
                        e.Path.Clear();
                    }
                }
                else
                {
                    e.State = EnemyAIState.Approach;
                    Vec2 perp = new Vec2(-toPlayer.Y, toPlayer.X) * (((e.RuntimeId + game.TimeTicks / 3) & 1) == 0 ? 1f : -1f);
                    moveDir = perp * 0.35f;
                    move = map.IsPositionFree(e.Position + moveDir * 0.35f, e.Radius);
                    speed *= 0.5f;
                }
            }

            if (e.Kind == EnemyKind.ArmoredBrute) speed *= 0.94f;
            if (e.Kind == EnemyKind.DreadLord && e.Shield > 0f) speed *= 1.05f;

            if (move && moveDir.LengthSquared > 0.0001f)
            {
                MoveEnemy(e, game, moveDir.Normalized, speed, dt);
                float moveYaw = (float)Math.Atan2(moveDir.Y, moveDir.X);
                e.Facing = RotateTowards(e.Facing, moveYaw, dt * 4.2f);
            }
            else
            {
                float targetYaw = AngleTo(e.Position, player.Position);
                e.Facing = RotateTowards(e.Facing, targetYaw, dt * 2.6f);
            }
        }

        /// <summary>
        /// Follows the path using the specified e
        /// </summary>
        /// <param name="e">The </param>
        /// <param name="map">The map</param>
        /// <param name="target">The target</param>
        /// <param name="dt">The dt</param>
        /// <param name="moveDir">The move dir</param>
        private static void FollowPath(Enemy e, WorldMap map, Vec2 target, float dt, out Vec2 moveDir)
        {
            e.RepathTimer -= dt;
            if (e.RepathTimer <= 0f || e.Path.Count == 0)
            {
                e.RepathTimer = 0.42f + 0.05f * (e.RuntimeId % 5);
                e.Path = NavigationSystem.FindPath(map, e.Position, target);
                e.PathIndex = 0;
            }

            moveDir = Vec2.Zero;
            while (e.PathIndex < e.Path.Count)
            {
                Vec2 node = NavigationSystem.GridCenter(e.Path[e.PathIndex]);
                Vec2 diff = node - e.Position;
                if (diff.LengthSquared < 0.10f)
                {
                    e.PathIndex++;
                    continue;
                }

                moveDir = diff.Normalized;
                return;
            }

            Vec2 direct = target - e.Position;
            if (direct.LengthSquared > 0.001f) moveDir = direct.Normalized;
        }

        /// <summary>
        /// Moves the enemy using the specified e
        /// </summary>
        /// <param name="e">The </param>
        /// <param name="game">The game</param>
        /// <param name="dir">The dir</param>
        /// <param name="speed">The speed</param>
        /// <param name="dt">The dt</param>
        private static void MoveEnemy(Enemy e, InfernalGame game, Vec2 dir, float speed, float dt)
        {
            WorldMap map = game.Map;
            float distance = speed * dt;
            Vec2 next = e.Position + dir * distance;
            if (CanEnemyStand(e, game, next)) e.Position = next;
            else
            {
                Vec2 xNext = new Vec2(e.Position.X + dir.X * distance, e.Position.Y);
                if (CanEnemyStand(e, game, xNext)) e.Position = xNext;
                else
                {
                    Vec2 yNext = new Vec2(e.Position.X, e.Position.Y + dir.Y * distance);
                    if (CanEnemyStand(e, game, yNext)) e.Position = yNext;
                }
            }

            e.Z = map.FloorHeightAt(e.Position) + (e.Stats != null && e.Stats.Flying ? 0.72f + (float)Math.Sin(e.Age * 2.8f + e.RuntimeId) * 0.12f : 0.72f * 0f);
        }

        /// <summary>
        /// Cans the enemy stand using the specified e
        /// </summary>
        /// <param name="e">The </param>
        /// <param name="game">The game</param>
        /// <param name="next">The next</param>
        /// <returns>The bool</returns>
        private static bool CanEnemyStand(Enemy e, InfernalGame game, Vec2 next)
        {
            if (!game.Map.IsPositionFree(next, e.Radius)) return false;
            if (game.Map.FloorHeightAt(next) > 0.2f) return false;
            if (game.Player != null && Vec2.Distance(next, game.Player.Position) < e.Radius + GameConfig.PlayerRadius - 0.05f)
            {
                return false;
            }
            return true;
        }

        /// <summary>
        /// Performs the attack using the specified e
        /// </summary>
        /// <param name="e">The </param>
        /// <param name="game">The game</param>
        /// <param name="hasLos">The has los</param>
        private static void PerformAttack(Enemy e, InfernalGame game, bool hasLos)
        {
            PlayerController player = game.Player;
            if (player == null) return;
            float distance = Vec2.Distance(e.Position, player.Position);
            if (e.State == EnemyAIState.Attack || e.DefinitionIsMelee())
            {
                if (distance <= e.Stats.AttackRange + 0.65f)
                {
                    float damage = e.Stats.Damage * (e.Kind == EnemyKind.ArmoredBrute ? 1.15f : 1f);
                    game.DamageSystem.DamagePlayer(game, damage, DamageType.Melee, e.Position);
                    game.Effects.MeleeImpact(player.Position, e.Position);
                }

                return;
            }

            // Ranged attack.
            if (!hasLos) return;
            Vec2 origin = e.Position + Vec2.FromAngle(e.Facing) * (e.Radius + 0.15f);
            float z = e.Z + e.Height * 0.58f;
            if (e.Stats.Summoner)
            {
                game.Enemies.SummonMinions(game, e);
                if (distance < 8f)
                {
                    SpawnEnemyProjectile(game, e, origin, z, EnemyFireKind.Fireball, 9f, e.Stats.Damage * 0.55f, 0f);
                }
                return;
            }

            if (e.Kind == EnemyKind.Arachnoid)
            {
                for (int i = -1; i <= 1; i++)
                {
                    Vec2 dir = OffsetDirection(e.Position, player.Position, i * 0.10f);
                    SpawnEnemyProjectile(game, e, origin, z, EnemyFireKind.ArachnoidBolt, 13.5f, 15f, 0f, dir);
                }
            }
            else if (e.Kind == EnemyKind.DreadLord)
            {
                for (int i = -1; i <= 1; i++)
                {
                    Vec2 dir = OffsetDirection(e.Position, player.Position, i * 0.14f);
                    SpawnEnemyProjectile(game, e, origin, z, EnemyFireKind.Fireball, 12f, 18f, 1.3f, dir);
                }
            }
            else if (e.Kind == EnemyKind.Cacodemon)
            {
                SpawnEnemyProjectile(game, e, origin, z, EnemyFireKind.LargeFireball, 8.5f, e.Stats.Damage, 1.5f, null);
            }
            else
            {
                SpawnEnemyProjectile(game, e, origin, z, EnemyFireKind.Fireball, 10.5f, e.Stats.Damage, 0f, null);
            }
        }

        /// <summary>
        /// Offsets the direction using the specified from
        /// </summary>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        /// <param name="angleOffset">The angle offset</param>
        /// <returns>The vec</returns>
        public static Vec2 OffsetDirection(Vec2 from, Vec2 to, float angleOffset)
        {
            Vec2 dir = (to - from).Normalized;
            if (dir.LengthSquared < 0.001f) dir = Vec2.UnitX;
            return Vec2.Rotate(dir, angleOffset);
        }

        /// <summary>
        /// Spawns the enemy projectile using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="e">The </param>
        /// <param name="origin">The origin</param>
        /// <param name="z">The </param>
        /// <param name="kind">The kind</param>
        /// <param name="speed">The speed</param>
        /// <param name="damage">The damage</param>
        /// <param name="explosiveRadius">The explosive radius</param>
        /// <param name="directionOverride">The direction override</param>
        public static void SpawnEnemyProjectile(InfernalGame game, Enemy e, Vec2 origin, float z, EnemyFireKind kind,
            float speed, float damage, float explosiveRadius, Vec2? directionOverride = null)
        {
            Vec2 dir = directionOverride ?? (game.Player.Position - e.Position).Normalized;
            Projectile p = game.Projectiles.Spawn(ProjectileKind.EnemyFire, ProjectileOwner.Enemy, origin, z, dir, speed, damage, 32f, DamageType.Fire, kind == EnemyFireKind.LargeFireball ? 0.32f : 0.2f);
            if (p == null) return;
            p.ExplosiveRadius = explosiveRadius;
            p.OwnerId = e.RuntimeId;
            p.Z = z;
            if (kind == EnemyFireKind.LargeFireball) p.DamageType = DamageType.Energy;
            if (kind == EnemyFireKind.HomingOrb) { p.Homing = true; p.Damage = damage; p.DamageType = DamageType.Energy; }
            if (kind == EnemyFireKind.IronBomb) { p.DamageType = DamageType.Explosive; p.ExplosiveRadius = 2.0f; }
            game.Effects.MuzzleFlash(e.Position, z, false);
            game.QueueSound("shotgun");
        }

        /// <summary>
        /// The enemy fire kind enum
        /// </summary>
        public enum EnemyFireKind { /// <summary>
/// The fireball enemy fire kind
/// </summary>
Fireball, /// <summary>
/// The large fireball enemy fire kind
/// </summary>
LargeFireball, /// <summary>
/// The arachnoid bolt enemy fire kind
/// </summary>
ArachnoidBolt, /// <summary>
/// The homing orb enemy fire kind
/// </summary>
HomingOrb, /// <summary>
/// The iron bomb enemy fire kind
/// </summary>
IronBomb }
    }

    /// <summary>
    /// The enemy ai compatibility class
    /// </summary>
    internal static class EnemyAICompatibility
    {
        /// <summary>
        /// Definitions the is melee using the specified e
        /// </summary>
        /// <param name="e">The </param>
        /// <returns>The bool</returns>
        public static bool DefinitionIsMelee(this Enemy e) => e.Stats != null && !e.Stats.Ranged;
    }
}
