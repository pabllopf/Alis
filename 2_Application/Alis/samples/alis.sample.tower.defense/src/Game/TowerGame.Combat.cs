// --------------------------------------------------------------------------
//  File:TowerGame.Combat.cs
//  Alis: Tower Defense - Last Bastion - tower firing, projectiles, damage and enemy AI
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    /// The tower game class
    /// </summary>
    public sealed partial class TowerGame
    {
        /// <summary>
        /// Updates the towers using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateTowers(float dt)
        {
            for (int i = 0; i < _towers.Count; i++)
            {
                TowerEntity tower = _towers[i];
                tower.AnimationTime += dt;
                if (tower.Cooldown > 0f)
                {
                    tower.Cooldown = Math.Max(0f, tower.Cooldown - dt);
                }

                if (tower.RecoilTimer > 0f)
                {
                    tower.RecoilTimer = Math.Max(0f, tower.RecoilTimer - dt);
                }

                if (tower.UpgradeFlashTimer > 0f)
                {
                    tower.UpgradeFlashTimer = Math.Max(0f, tower.UpgradeFlashTimer - dt);
                    if (tower.UpgradeFlashTimer <= 0f && tower.State == TowerState.Upgrade)
                    {
                        tower.State = TowerState.Idle;
                    }
                }

                if (tower.StunTimer > 0f)
                {
                    tower.StunTimer = Math.Max(0f, tower.StunTimer - dt);
                    tower.AttackPending = false;
                    tower.CurrentTargetId = 0;
                    if (tower.State == TowerState.Attack)
                    {
                        tower.State = TowerState.Idle;
                    }

                    continue;
                }

                TowerStats stats = tower.Stats;
                if (tower.AttackPending)
                {
                    tower.AttackReleaseTimer -= dt;
                    EnemyEntity pendingTarget = GetEnemyById(tower.CurrentTargetId);
                    if (pendingTarget != null && pendingTarget.IsTargetable)
                    {
                        tower.AimAngleRadians = (float) Math.Atan2(pendingTarget.Y - tower.WorldY,
                            pendingTarget.X - tower.WorldX);
                    }
                    else
                    {
                        tower.AttackPending = false;
                        tower.CurrentTargetId = 0;
                        if (tower.State == TowerState.Attack)
                        {
                            tower.State = TowerState.Idle;
                        }

                        continue;
                    }

                    if (tower.AttackReleaseTimer <= 0f)
                    {
                        tower.AttackPending = false;
                        tower.RecoilTimer = 0.14f;
                        if (tower.UpgradeFlashTimer <= 0f)
                        {
                            tower.State = TowerState.Idle;
                        }

                        FireTowerShot(tower, pendingTarget, stats);
                        tower.Cooldown = Math.Max(0.05f, stats.FireInterval - TowerConfig.AttackWindupSeconds);
                    }

                    continue;
                }

                if (tower.State == TowerState.Upgrade && tower.UpgradeFlashTimer > 0f)
                {
                    continue;
                }

                if (tower.Cooldown > 0f)
                {
                    if (tower.State == TowerState.Attack)
                    {
                        tower.State = TowerState.Idle;
                    }

                    continue;
                }

                EnemyEntity target = TargetingSystem.SelectTarget(tower, _enemies);
                if (target != null)
                {
                    tower.CurrentTargetId = target.Id;
                    tower.AimAngleRadians = (float) Math.Atan2(target.Y - tower.WorldY, target.X - tower.WorldX);
                    tower.State = TowerState.Attack;
                    tower.AttackPending = true;
                    tower.AttackReleaseTimer = TowerConfig.AttackWindupSeconds;
                    tower.Cooldown = 0f;
                }
                else
                {
                    tower.CurrentTargetId = 0;
                    if (tower.State != TowerState.Upgrade)
                    {
                        tower.State = TowerState.Idle;
                    }
                }
            }
        }

        /// <summary>
        /// Fires the tower shot using the specified tower
        /// </summary>
        /// <param name="tower">The tower</param>
        /// <param name="target">The target</param>
        /// <param name="stats">The stats</param>
        private void FireTowerShot(TowerEntity tower, EnemyEntity target, TowerStats stats)
        {
            TowerDef def = tower.Def;
            float angle = (float) Math.Atan2(target.Y - tower.WorldY, target.X - tower.WorldX);
            tower.AimAngleRadians = angle;
            tower.ShotsFired++;
            float mx = tower.WorldX + (float) Math.Cos(angle) * 7f;
            float my = tower.WorldY - 5f + (float) Math.Sin(angle) * 5f;
            _effects.MuzzleFlash(mx, my, angle * 57.29578f, def.Accent);

            switch (tower.Kind)
            {
                case TowerKind.Archer:
                    AddProjectile(new ProjectileEntity
                    {
                        Kind = ProjectileKind.Arrow,
                        SourceTowerKind = tower.Kind,
                        SourceTowerId = tower.Id,
                        X = mx,
                        Y = my,
                        TargetId = target.Id,
                        TargetX = target.X,
                        TargetY = target.Y,
                        Speed = stats.ProjectileSpeed,
                        Damage = stats.Damage,
                        DamageType = DamageType.Physical,
                        Radius = 3.5f,
                        Life = 2.2f,
                        MaxLife = 2.2f,
                        Rotation = angle
                    });
                    QueueSound("sfx_arrow");
                    break;
                case TowerKind.Cannon:
                    AddProjectile(new ProjectileEntity
                    {
                        Kind = ProjectileKind.Cannonball,
                        SourceTowerKind = tower.Kind,
                        SourceTowerId = tower.Id,
                        X = mx,
                        Y = my,
                        TargetId = target.Id,
                        TargetX = target.X,
                        TargetY = target.Y,
                        Speed = stats.ProjectileSpeed,
                        Damage = stats.Damage,
                        DamageType = DamageType.Explosive,
                        Radius = 4.5f,
                        Life = 2.8f,
                        MaxLife = 2.8f,
                        SplashRadius = stats.SplashRadius,
                        Rotation = angle
                    });
                    QueueSound("sfx_cannon");
                    Shake(1.3f, 0.08f);
                    break;
                case TowerKind.Magic:
                    AddProjectile(new ProjectileEntity
                    {
                        Kind = ProjectileKind.MagicOrb,
                        SourceTowerKind = tower.Kind,
                        SourceTowerId = tower.Id,
                        X = mx,
                        Y = my,
                        TargetId = target.Id,
                        TargetX = target.X,
                        TargetY = target.Y,
                        Speed = stats.ProjectileSpeed,
                        Damage = stats.Damage,
                        DamageType = DamageType.Magical,
                        Radius = 4f,
                        Life = 2.8f,
                        MaxLife = 2.8f,
                        Rotation = angle
                    });
                    QueueSound("sfx_magic");
                    break;
                case TowerKind.Ice:
                    AddProjectile(new ProjectileEntity
                    {
                        Kind = ProjectileKind.IceShard,
                        SourceTowerKind = tower.Kind,
                        SourceTowerId = tower.Id,
                        X = mx,
                        Y = my,
                        TargetId = target.Id,
                        TargetX = target.X,
                        TargetY = target.Y,
                        Speed = stats.ProjectileSpeed,
                        Damage = stats.Damage,
                        DamageType = DamageType.Ice,
                        Radius = 4f,
                        Life = 2.6f,
                        MaxLife = 2.6f,
                        SlowFactor = stats.SlowFactor,
                        SlowDuration = stats.SlowDuration,
                        Rotation = angle
                    });
                    QueueSound("sfx_ice");
                    break;
                case TowerKind.Lightning:
                    FireLightning(tower, target, stats, mx, my);
                    break;
            }
        }

        /// <summary>
        /// Fires the lightning using the specified tower
        /// </summary>
        /// <param name="tower">The tower</param>
        /// <param name="primary">The primary</param>
        /// <param name="stats">The stats</param>
        /// <param name="muzzleX">The muzzle</param>
        /// <param name="muzzleY">The muzzle</param>
        private void FireLightning(TowerEntity tower, EnemyEntity primary, TowerStats stats, float muzzleX, float muzzleY)
        {
            List<EnemyEntity> chain = TargetingSystem.SelectChainTargets(tower, primary, _enemies, stats.ChainTargets,
                stats.ChainRange);
            List<Vector2F> points = new List<Vector2F>
            {
                new Vector2F(muzzleX, muzzleY)
            };
            float previousX = muzzleX;
            float previousY = muzzleY;
            for (int i = 0; i < chain.Count; i++)
            {
                EnemyEntity enemy = chain[i];
                points.Add(new Vector2F(enemy.X, enemy.Y));
                float angle = (float) Math.Atan2(enemy.Y - previousY, enemy.X - previousX);
                DamageRequest request = new DamageRequest
                {
                    BaseDamage = stats.Damage,
                    Type = DamageType.Electric,
                    SourceTower = TowerKind.Lightning,
                    Projectile = ProjectileKind.Lightning,
                    SourceTowerId = tower.Id,
                    Modifier = 1f,
                    HitAngle = angle * 57.29578f
                };
                ApplyDamageToEnemy(enemy, request);
                _effects.ElectricSparks(enemy.X, enemy.Y, 9);
                previousX = enemy.X;
                previousY = enemy.Y;
            }

            _effects.ElectricSparks(muzzleX, muzzleY, 7);
            AddProjectile(new ProjectileEntity
            {
                Kind = ProjectileKind.Lightning,
                SourceTowerKind = TowerKind.Lightning,
                SourceTowerId = tower.Id,
                X = muzzleX,
                Y = muzzleY,
                Life = 0.22f,
                MaxLife = 0.22f,
                Radius = 1f,
                Damage = stats.Damage,
                DamageType = DamageType.Electric,
                ChainTargets = stats.ChainTargets,
                ChainRange = stats.ChainRange,
                LightningPoints = points
            });
            QueueSound("sfx_lightning");
            Shake(1.8f, 0.1f);
        }

        /// <summary>
        /// Adds the projectile using the specified projectile
        /// </summary>
        /// <param name="projectile">The projectile</param>
        private void AddProjectile(ProjectileEntity projectile)
        {
            projectile.Id = _nextProjectileId++;
            projectile.PrevX = projectile.X;
            projectile.PrevY = projectile.Y;
            if (_projectiles.Count >= TowerConfig.MaxProjectiles)
            {
                _projectiles.RemoveAt(0);
            }

            _projectiles.Add(projectile);
        }

        /// <summary>
        /// Updates the projectiles using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateProjectiles(float dt)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                ProjectileEntity p = _projectiles[i];
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    _projectiles.RemoveAt(i);
                    continue;
                }

                if (p.IsLightningVisual)
                {
                    continue;
                }

                EnemyEntity target = GetEnemyById(p.TargetId);
                if (target == null || !target.IsTargetable)
                {
                    _effects.ImpactSpark(p.X, p.Y, 0f, new Color(214, 214, 224, 255), 0.5f);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                p.TargetX = target.X;
                p.TargetY = target.Y;
                float dx = target.X - p.X;
                float dy = target.Y - p.Y;
                float dist = (float) Math.Sqrt(dx * dx + dy * dy);
                float hitDistance = p.Radius + target.Radius;
                if (dist <= hitDistance)
                {
                    p.X = target.X;
                    p.Y = target.Y;
                    ResolveProjectileImpact(p, target);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                p.Rotation = (float) Math.Atan2(dy, dx);
                float travel = p.Speed * dt;
                if (travel >= dist)
                {
                    p.PrevX = p.X;
                    p.PrevY = p.Y;
                    p.X = target.X;
                    p.Y = target.Y;
                    ResolveProjectileImpact(p, target);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                if (dist > 0.001f)
                {
                    p.PrevX = p.X;
                    p.PrevY = p.Y;
                    p.X += dx / dist * travel;
                    p.Y += dy / dist * travel;
                }

                p.TrailTimer -= dt;
                if (p.TrailTimer <= 0f)
                {
                    p.TrailTimer = p.Kind == ProjectileKind.Cannonball ? 0.07f : 0.045f;
                    _effects.ProjectileTrail(p.Kind, p.X, p.Y);
                }
            }
        }

        /// <summary>
        /// Resolves the projectile impact using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="target">The target</param>
        private void ResolveProjectileImpact(ProjectileEntity p, EnemyEntity target)
        {
            float hitAngle = (float) Math.Atan2(target.Y - p.PrevY, target.X - p.PrevX) * 57.29578f;
            if (p.Kind == ProjectileKind.Cannonball)
            {
                float cx = target.X;
                float cy = target.Y;
                float radius = Math.Max(8f, p.SplashRadius);
                float radiusSq = radius * radius;
                for (int i = 0; i < _enemies.Count; i++)
                {
                    EnemyEntity enemy = _enemies[i];
                    if (!enemy.IsAlive || enemy.IsFlying)
                    {
                        continue;
                    }

                    float dx = enemy.X - cx;
                    float dy = enemy.Y - cy;
                    if (dx * dx + dy * dy > radiusSq)
                    {
                        continue;
                    }

                    DamageRequest request = new DamageRequest
                    {
                        BaseDamage = p.Damage,
                        Type = DamageType.Explosive,
                        SourceTower = TowerKind.Cannon,
                        Projectile = ProjectileKind.Cannonball,
                        SourceTowerId = p.SourceTowerId,
                        Modifier = 1f,
                        HitAngle = (float) Math.Atan2(dy, dx) * 57.29578f
                    };
                    ApplyDamageToEnemy(enemy, request);
                }

                _effects.Explosion(cx, cy, radius);
                Shake(3.4f, 0.2f);
                QueueSound("sfx_explosion");
                QueueSound("sfx_hit");
                return;
            }

            DamageRequest single = new DamageRequest
            {
                BaseDamage = p.Damage,
                Type = p.Kind == ProjectileKind.MagicOrb ? DamageType.Magical :
                    p.Kind == ProjectileKind.IceShard ? DamageType.Ice : DamageType.Physical,
                SourceTower = p.SourceTowerKind,
                Projectile = p.Kind,
                SourceTowerId = p.SourceTowerId,
                Modifier = 1f,
                HitAngle = hitAngle
            };
            ApplyDamageToEnemy(target, single);
            if (p.Kind == ProjectileKind.IceShard)
            {
                if (target.IsAlive)
                {
                    target.ApplySlow(p.SlowFactor, p.SlowDuration);
                    _effects.IceBurst(target.X, target.Y);
                    _effects.FloatingText(target.X, target.Y - target.Radius - 10f,
                        "-" + (int) Math.Round((1f - target.SlowFactor) * 100f) + "% SPD",
                        new Color(160, 226, 250, 255), 0.65f, 0.5f);
                }

                QueueSound("sfx_ice");
            }
            else if (p.Kind == ProjectileKind.MagicOrb)
            {
                _effects.MagicBurst(target.X, target.Y);
                QueueSound("sfx_magic");
            }
            else
            {
                _effects.ImpactSpark(target.X, target.Y, hitAngle, new Color(246, 224, 168, 255), 0.9f);
                QueueSound("sfx_hit");
            }
        }

        /// <summary>
        /// Applies the damage to enemy using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="request">The request</param>
        /// <returns>The bool</returns>
        private bool ApplyDamageToEnemy(EnemyEntity enemy, DamageRequest request)
        {
            if (enemy == null || !enemy.IsAlive || request.BaseDamage <= 0f)
            {
                return false;
            }

            DamageResult result = DamageSystem.Apply(enemy, request);
            if (result.Damage <= 0)
            {
                return false;
            }

            TotalDamageDealt += result.Damage;
            TowerEntity sourceTower = null;
            if (request.SourceTowerId > 0 && _towerById.TryGetValue(request.SourceTowerId, out TowerEntity tower))
            {
                sourceTower = tower;
                tower.DamageDealt += result.Damage;
            }

            Color color = DamageTextColor(request.Type);
            _effects.FloatingText(enemy.X, enemy.Y - enemy.Radius - 4f, result.Damage.ToString(), color, 0.65f, 0.45f);
            if (result.Killed)
            {
                HandleEnemyKilled(enemy);
                if (sourceTower != null)
                {
                    sourceTower.Kills++;
                }
            }

            return true;
        }

        /// <summary>
        /// Handles the enemy killed using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        private void HandleEnemyKilled(EnemyEntity enemy)
        {
            enemy.State = EnemyState.Dead;
            enemy.DeathTimer = enemy.Kind == EnemyKind.Boss ? 0.6f : 0.32f;
            enemy.AttackApplied = true;
            if (enemy.RewardGranted)
            {
                return;
            }

            enemy.RewardGranted = true;
            int reward = Math.Max(1, (int) Math.Round(enemy.Def.Reward * enemy.RewardMultiplier,
                MidpointRounding.AwayFromZero));
            AddGold(reward);
            EnemiesDefeated++;
            float scale = enemy.Kind == EnemyKind.Boss ? 2.5f : enemy.Kind == EnemyKind.Tank ? 1.35f : 1f;
            _effects.EnemyDeath(enemy.X, enemy.Y, enemy.Def.Accent, scale);
            _effects.FloatingText(enemy.X, enemy.Y - enemy.Radius - 12f, "+" + reward + " GOLD",
                new Color(255, 228, 132, 255), 0.65f, 0.75f);
            QueueSound("sfx_enemy_death");
            if (enemy.Kind == EnemyKind.Boss)
            {
                Shake(6f, 0.45f);
                _effects.StunShock(enemy.X, enemy.Y, 44f);
                ShowBanner("THE WARLORD FALLS!", 2.4f);
                QueueSound("sfx_boss_roar");
            }
        }

        /// <summary>
        /// Updates the enemies using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateEnemies(float dt)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity enemy = _enemies[i];
                if (enemy.State == EnemyState.Dead)
                {
                    enemy.DeathTimer -= dt;
                    continue;
                }

                enemy.AnimationTime += dt;
                if (enemy.HitFlashTimer > 0f)
                {
                    enemy.HitFlashTimer = Math.Max(0f, enemy.HitFlashTimer - dt);
                }

                if (enemy.SlowTimer > 0f)
                {
                    enemy.SlowTimer = Math.Max(0f, enemy.SlowTimer - dt);
                    if (enemy.SlowTimer <= 0f)
                    {
                        enemy.SlowFactor = 0f;
                    }
                }

                if (enemy.State == EnemyState.Idle)
                {
                    enemy.SpawnTimer -= dt;
                    if (enemy.SpawnTimer <= 0f)
                    {
                        enemy.State = EnemyState.Walking;
                    }

                    continue;
                }

                if (enemy.State == EnemyState.Hurt)
                {
                    enemy.HurtTimer -= dt;
                    if (enemy.HurtTimer <= 0f)
                    {
                        enemy.HurtTimer = 0f;
                        enemy.State = EnemyState.Walking;
                    }

                    continue;
                }

                if (enemy.State == EnemyState.Attack)
                {
                    enemy.AttackTimer -= dt;
                    if (enemy.AttackTimer <= 0f && !enemy.AttackApplied)
                    {
                        enemy.AttackApplied = true;
                        ResolveEnemyReachBase(enemy);
                        if (Screen != TowerScreen.Playing)
                        {
                            return;
                        }
                    }

                    continue;
                }

                if (enemy.State == EnemyState.Walking)
                {
                    if (enemy.Kind == EnemyKind.Boss)
                    {
                        enemy.SpecialTimer -= dt;
                        if (enemy.SpecialTimer <= 0f)
                        {
                            TriggerBossStun(enemy);
                        }
                    }

                    MoveEnemyAlongPath(enemy, dt);
                }
            }

            ApplyEnemySeparation();
            CleanupDeadEnemies();
        }

        /// <summary>
        /// Moves the enemy along path using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="dt">The dt</param>
        private void MoveEnemyAlongPath(EnemyEntity enemy, float dt)
        {
            if (enemy.Path == null || enemy.Path.Count == 0)
            {
                EnterAttackState(enemy);
                return;
            }

            float remaining = enemy.EffectiveSpeed * dt;
            int guard = 0;
            while (remaining > 0f && enemy.PathIndex < enemy.Path.Count && guard < 64)
            {
                guard++;
                Vector2F waypoint = enemy.Path[enemy.PathIndex];
                float dx = waypoint.X - enemy.X;
                float dy = waypoint.Y - enemy.Y;
                float dist = (float) Math.Sqrt(dx * dx + dy * dy);
                if (enemy.IsFlying && enemy.PathIndex == enemy.Path.Count - 1 &&
                    dist <= 14f + enemy.Radius)
                {
                    enemy.X = waypoint.X;
                    enemy.Y = waypoint.Y;
                    EnterAttackState(enemy);
                    return;
                }

                if (dist <= remaining && dist > 0.0001f)
                {
                    enemy.X = waypoint.X;
                    enemy.Y = waypoint.Y;
                    remaining -= dist;
                    enemy.PathIndex++;
                    if (enemy.PathIndex >= enemy.Path.Count)
                    {
                        EnterAttackState(enemy);
                        enemy.UpdateRouteMetrics();
                        return;
                    }
                }
                else if (dist > 0.0001f)
                {
                    float step = Math.Min(remaining, dist);
                    enemy.X += dx / dist * step;
                    enemy.Y += dy / dist * step;
                    remaining = 0f;
                }
                else
                {
                    enemy.PathIndex++;
                }
            }

            enemy.UpdateRouteMetrics();
            if (enemy.PathIndex >= enemy.Path.Count)
            {
                EnterAttackState(enemy);
            }
        }

        /// <summary>
        /// Enters the attack state using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        private void EnterAttackState(EnemyEntity enemy)
        {
            enemy.State = EnemyState.Attack;
            enemy.AttackTimer = enemy.AttackDuration;
            enemy.AttackApplied = false;
            enemy.RouteProgress = 1f;
            enemy.RemainingDistance = 0f;
        }

        /// <summary>
        /// Resolves the enemy reach base using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        private void ResolveEnemyReachBase(EnemyEntity enemy)
        {
            enemy.Leaked = true;
            EnemiesLeaked++;
            enemy.State = EnemyState.Dead;
            enemy.DeathTimer = 0.28f;
            enemy.RewardGranted = true;
            _effects.ImpactSpark(Map.BaseCenterX, Map.BaseCenterY, 90f, enemy.Def.Accent, 1.2f);
            DamageBase(enemy.Def.BaseDamage, enemy);
        }

        /// <summary>
        /// Triggers the boss stun using the specified boss
        /// </summary>
        /// <param name="boss">The boss</param>
        private void TriggerBossStun(EnemyEntity boss)
        {
            boss.SpecialTimer = TowerConfig.BossSpecialInterval;
            _effects.StunShock(boss.X, boss.Y, TowerConfig.BossStunRadius);
            _effects.FloatingText(boss.X, boss.Y - boss.Radius - 12f, "ROAR!", new Color(255, 128, 118, 255),
                0.9f, 0.8f);
            QueueSound("sfx_boss_roar");
            QueueSound("sfx_stun");
            ShowNotice("WARLORD ROAR - TOWERS DISABLED!", 1.8f);
            Shake(4f, 0.32f);
            for (int i = 0; i < _towers.Count; i++)
            {
                TowerEntity tower = _towers[i];
                float dx = tower.WorldX - boss.X;
                float dy = tower.WorldY - boss.Y;
                if (dx * dx + dy * dy <= TowerConfig.BossStunRadius * TowerConfig.BossStunRadius)
                {
                    tower.StunTimer = Math.Max(tower.StunTimer, TowerConfig.BossStunDuration);
                    tower.AttackPending = false;
                    tower.CurrentTargetId = 0;
                    tower.State = TowerState.Idle;
                }
            }
        }

        /// <summary>
        /// Applies the enemy separation
        /// </summary>
        private void ApplyEnemySeparation()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity a = _enemies[i];
                if (!a.IsAlive || a.State == EnemyState.Attack || a.State == EnemyState.Idle)
                {
                    continue;
                }

                for (int j = i + 1; j < _enemies.Count; j++)
                {
                    EnemyEntity b = _enemies[j];
                    if (!b.IsAlive || b.State == EnemyState.Attack || b.State == EnemyState.Idle ||
                        a.IsFlying != b.IsFlying)
                    {
                        continue;
                    }

                    float dx = b.X - a.X;
                    float dy = b.Y - a.Y;
                    float dist = (float) Math.Sqrt(dx * dx + dy * dy);
                    float minDist = (a.Radius + b.Radius) * 1.08f;
                    if (dist >= minDist)
                    {
                        continue;
                    }

                    float push;
                    float nx;
                    float ny;
                    if (dist <= 0.0001f)
                    {
                        // Deterministic split for perfectly stacked enemies.
                        nx = ((a.Id + b.Id) & 1) == 0 ? 1f : -1f;
                        ny = ((a.Id * 31 + b.Id * 17) & 1) == 0 ? 0.6f : -0.6f;
                        float nl = (float) Math.Sqrt(nx * nx + ny * ny);
                        nx /= nl;
                        ny /= nl;
                        push = minDist * 0.45f;
                    }
                    else
                    {
                        push = (minDist - dist) * 0.45f;
                        nx = dx / dist;
                        ny = dy / dist;
                    }
                    float ax = a.X - nx * push;
                    float ay = a.Y - ny * push;
                    float bx = b.X + nx * push;
                    float by = b.Y + ny * push;
                    bool allowA = a.IsFlying || Map.IsWalkableWorld(ax, ay);
                    bool allowB = b.IsFlying || Map.IsWalkableWorld(bx, by);
                    if (allowA)
                    {
                        a.X = Math.Max(Map.OriginX + a.Radius, Math.Min(Map.OriginX + Map.Width - a.Radius, ax));
                        a.Y = Math.Max(Map.OriginY + a.Radius, Math.Min(Map.OriginY + Map.Height - a.Radius, ay));
                    }

                    if (allowB)
                    {
                        b.X = Math.Max(Map.OriginX + b.Radius, Math.Min(Map.OriginX + Map.Width - b.Radius, bx));
                        b.Y = Math.Max(Map.OriginY + b.Radius, Math.Min(Map.OriginY + Map.Height - b.Radius, by));
                    }
                }
            }
        }

        /// <summary>
        /// Cleanups the dead enemies
        /// </summary>
        private void CleanupDeadEnemies()
        {
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                EnemyEntity enemy = _enemies[i];
                if (enemy.State == EnemyState.Dead && enemy.DeathTimer <= 0f)
                {
                    _enemyById.Remove(enemy.Id);
                    _enemies.RemoveAt(i);
                }
            }

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                if (_projectiles[i].Life <= 0f)
                {
                    _projectiles.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Gets the enemy by id using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The enemy entity</returns>
        private EnemyEntity GetEnemyById(int id)
        {
            if (id <= 0)
            {
                return null;
            }

            return _enemyById.TryGetValue(id, out EnemyEntity enemy) ? enemy : null;
        }

        /// <summary>
        /// Applies the damage for test using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="request">The request</param>
        /// <returns>The bool</returns>
        internal bool ApplyDamageForTest(EnemyEntity enemy, DamageRequest request)
        {
            return ApplyDamageToEnemy(enemy, request);
        }

        /// <summary>
        /// Damages the text color using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The color</returns>
        private static Color DamageTextColor(DamageType type)
        {
            switch (type)
            {
                case DamageType.Magical:
                    return new Color(206, 176, 255, 255);
                case DamageType.Explosive:
                    return new Color(255, 176, 96, 255);
                case DamageType.Electric:
                    return new Color(255, 240, 140, 255);
                case DamageType.Ice:
                    return new Color(170, 232, 252, 255);
                default:
                    return new Color(246, 240, 218, 255);
            }
        }
    }
}
