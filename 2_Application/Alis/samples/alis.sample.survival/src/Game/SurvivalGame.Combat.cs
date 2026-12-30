// --------------------------------------------------------------------------
//  File:SurvivalGame.Combat.cs
//  Alis: WILDERNESS - The Last Survivor - combat, wildlife AI and hostile AI
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.Survival
{
    /// <summary>
    /// The survival game class
    /// </summary>
    public sealed partial class SurvivalGame
    {
        /// <summary>Applies incoming damage to the player, respecting armor, dodge and invulnerability.</summary>
        /// <param name="amount">Raw damage.</param>
        /// <param name="sourceX">Source X for knockback.</param>
        /// <param name="sourceY">Source Y for knockback.</param>
        /// <returns>True when damage was applied.</returns>
        public bool ApplyDamageToPlayer(float amount, float sourceX, float sourceY)
        {
            if (_player.Dead || amount <= 0f || _player.InvulnerableTimer > 0f)
            {
                return false;
            }

            float final = amount;
            if (!_player.ArmorSlot.IsEmpty)
            {
                ItemDef armor = _player.ArmorSlot.Def;
                if (armor != null && armor.IsArmor)
                {
                    final *= 1f - Math.Max(0f, Math.Min(0.8f, armor.ArmorReduction));
                    _player.ArmorSlot.Durability -= 1f;
                    if (_player.ArmorSlot.Durability <= 0f)
                    {
                        _player.ArmorSlot.Clear();
                        ShowNotice("ARMOR BROKE!", 1.6f);
                    }
                }
            }

            int applied = Math.Max(1, (int) Math.Round(final, MidpointRounding.AwayFromZero));
            _player.SetHealth(_player.Health - applied);
            _player.InvulnerableTimer = 0.7f;
            _player.HurtTimer = 0.25f;
            _player.AnimState = PlayerAnimState.Hurt;
            _player.AttackTimer = 0f;
            _player.DodgeTimer = 0f;
            _player.ActionTimer = 0f;
            ReleaseInteractionForAction();

            float dx = _player.X - sourceX;
            float dy = _player.Y - sourceY;
            float len = (float) Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.01f)
            {
                dx = -FacingVectorX(_player.Facing);
                dy = -FacingVectorY(_player.Facing);
                len = 1f;
            }

            float nx = _player.X;
            float ny = _player.Y;
            TryMoveCircle(ref nx, ref ny, dx / len * 18f, dy / len * 18f, SurvivalConfig.PlayerRadius);
            _player.X = nx;
            _player.Y = ny;
            _effects.Sparks(_player.X, _player.Y - 4f, new Color(244, 96, 96, 255), 5);
            _effects.FloatingText(_player.X, _player.Y - 18f, "-" + applied + " HP",
                new Color(255, 116, 116, 255), 0.65f, 0.8f);
            Shake(3.2f, 0.18f);
            QueueSound("player_hurt");
            if (_player.Health <= 0f)
            {
                KillPlayer();
            }

            return true;
        }

        /// <summary>Applies damage to an enemy with armor reduction, knockback and death loot.</summary>
        /// <param name="enemy">Target.</param>
        /// <param name="baseDamage">Raw damage.</param>
        /// <param name="dirX">Knockback direction X.</param>
        /// <param name="dirY">Knockback direction Y.</param>
        /// <param name="fromPlayer">Whether source was player attack.</param>
        public void ApplyDamageToEnemy(EnemyEntity enemy, float baseDamage, float dirX, float dirY, bool fromPlayer)
        {
            if (enemy == null || !enemy.IsAlive || baseDamage <= 0f)
            {
                return;
            }

            EnemyDef def = enemy.Def;
            float reduction = Math.Max(0f, Math.Min(0.8f, def.Armor));
            int damage = Math.Max(1, (int) Math.Round(baseDamage * (1f - reduction), MidpointRounding.AwayFromZero));
            enemy.Health = Math.Max(0f, enemy.Health - damage);
            enemy.HitFlashTimer = 0.15f;
            enemy.AttackApplied = true;
            enemy.State = EnemyState.Hurt;
            enemy.StateTimer = 0.18f;
            float len = (float) Math.Sqrt(dirX * dirX + dirY * dirY);
            if (len < 0.01f)
            {
                dirX = 1f;
                dirY = 0f;
                len = 1f;
            }

            float knock = enemy.Kind == EnemyKind.CaveMonster ? 35f : enemy.Kind == EnemyKind.DarkKnight ? 70f : 150f;
            enemy.KnockbackX = dirX / len * knock;
            enemy.KnockbackY = dirY / len * knock;
            _effects.Sparks(enemy.X, enemy.Y - 4f, new Color(255, 206, 140, 255), 5);
            _effects.FloatingText(enemy.X, enemy.Y - def.DrawSize * 0.4f - 6f, "-" + damage,
                new Color(255, 236, 180, 255), 0.65f, 0.65f);
            if (enemy.Health <= 0f)
            {
                HandleEnemyDeath(enemy);
            }
        }

        /// <summary>Applies damage to a wild animal and resolves hunting loot.</summary>
        /// <param name="animal">Target.</param>
        /// <param name="baseDamage">Raw damage.</param>
        /// <param name="dirX">Knockback direction X.</param>
        /// <param name="dirY">Knockback direction Y.</param>
        public void ApplyDamageToAnimal(AnimalEntity animal, float baseDamage, float dirX, float dirY)
        {
            if (animal == null || !animal.IsAlive || baseDamage <= 0f)
            {
                return;
            }

            int damage = Math.Max(1, (int) Math.Round(baseDamage, MidpointRounding.AwayFromZero));
            animal.Health = Math.Max(0f, animal.Health - damage);
            animal.HitFlashTimer = 0.15f;
            animal.Provoked = true;
            animal.State = AnimalState.Hurt;
            animal.StateTimer = 0.2f;
            animal.HurtTimer = 0.2f;
            animal.AttackApplied = true;
            float len = (float) Math.Sqrt(dirX * dirX + dirY * dirY);
            if (len < 0.01f)
            {
                dirX = 1f;
                dirY = 0f;
                len = 1f;
            }

            animal.KnockbackX = dirX / len * 130f;
            animal.KnockbackY = dirY / len * 130f;
            _effects.Sparks(animal.X, animal.Y - 3f, new Color(255, 190, 170, 255), 4);
            _effects.FloatingText(animal.X, animal.Y - 12f, "-" + damage, new Color(255, 224, 188, 255), 0.65f, 0.6f);
            if (animal.Health <= 0f)
            {
                AnimalDef def = animal.Def;
                animal.State = AnimalState.Dead;
                animal.StateTimer = 0.32f;
                if (!animal.DroppedLoot)
                {
                    animal.DroppedLoot = true;
                    DropLoot(def.Drops, animal.X, animal.Y);
                }

                _animalsHunted++;
                _effects.DeathBurst(animal.X, animal.Y, new Color(196, 104, 112, 255));
                QueueSound("creature_die");
                _chunks.RemoveAnimal(animal);
                animal.Active = false;
            }
        }

        /// <summary>
        /// Handles the enemy death using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        private void HandleEnemyDeath(EnemyEntity enemy)
        {
            enemy.State = EnemyState.Death;
            enemy.Health = 0f;
            enemy.StateTimer = enemy.Kind == EnemyKind.CaveMonster ? 0.55f : 0.34f;
            if (!enemy.DroppedLoot)
            {
                enemy.DroppedLoot = true;
                DropLoot(enemy.Def.Drops, enemy.X, enemy.Y);
            }

            _enemiesDefeated++;
            _effects.DeathBurst(enemy.X, enemy.Y, new Color(154, 112, 206, 255));
            _effects.SmokePuff(enemy.X, enemy.Y, 4);
            QueueSound("creature_die");
        }

        /// <summary>
        /// Drops the loot using the specified drops
        /// </summary>
        /// <param name="drops">The drops</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void DropLoot(ItemDrop[] drops, float x, float y)
        {
            if (drops == null)
            {
                return;
            }

            for (int i = 0; i < drops.Length; i++)
            {
                ItemDrop drop = drops[i];
                if (drop.Chance < 1f && NextRandomFloat() > drop.Chance)
                {
                    continue;
                }

                int count = NextRandomRange(drop.MinCount, drop.MaxCount + 1);
                if (count <= 0)
                {
                    continue;
                }

                float angle = NextRandomFloat() * (float) (Math.PI * 2.0);
                float radius = 4f + NextRandomFloat() * 8f;
                SpawnDrop(drop.ItemId, count, -1f, 0, false, x + (float) Math.Cos(angle) * radius,
                    y + (float) Math.Sin(angle) * radius);
            }
        }

        /// <summary>
        /// Updates the animals using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateAnimals(float deltaTime)
        {
            float playerX = _player.X;
            float playerY = _player.Y;
            for (int i = _activeAnimals.Count - 1; i >= 0; i--)
            {
                AnimalEntity animal = _activeAnimals[i];
                if (animal == null || !animal.Active)
                {
                    _activeAnimals.RemoveAt(i);
                    continue;
                }

                AnimalDef def = animal.Def;
                animal.AnimationTime += deltaTime;
                if (animal.State == AnimalState.Dead)
                {
                    animal.StateTimer -= deltaTime;
                    if (animal.StateTimer <= 0f)
                    {
                        _activeAnimals.RemoveAt(i);
                    }

                    continue;
                }

                if (animal.HitFlashTimer > 0f)
                {
                    animal.HitFlashTimer = Math.Max(0f, animal.HitFlashTimer - deltaTime);
                }

                if (animal.AttackCooldown > 0f)
                {
                    animal.AttackCooldown = Math.Max(0f, animal.AttackCooldown - deltaTime);
                }

                ApplyKnockback(animal, deltaTime, true);

                float dx = playerX - animal.X;
                float dy = playerY - animal.Y;
                float distSq = dx * dx + dy * dy;
                float dist = (float) Math.Sqrt(distSq);
                if (def.IsAquatic)
                {
                    UpdateFish(animal, dx, dy, dist, deltaTime);
                    continue;
                }

                if (distSq > 520f * 520f && animal.State != AnimalState.Hurt)
                {
                    continue;
                }

                if (animal.State == AnimalState.Hurt)
                {
                    animal.HurtTimer -= deltaTime;
                    animal.StateTimer -= deltaTime;
                    if (animal.HurtTimer <= 0f)
                    {
                        animal.HurtTimer = 0f;
                        animal.State = def.IsPredator || animal.Provoked ? AnimalState.Chase : AnimalState.Flee;
                        animal.StateTimer = def.IsPredator ? 2f : 1.3f;
                    }

                    continue;
                }

                if (def.IsPredator)
                {
                    UpdatePredatorAnimal(animal, dx, dy, dist, deltaTime);
                }
                else
                {
                    UpdatePassiveAnimal(animal, dx, dy, dist, deltaTime);
                }
            }
        }

        /// <summary>
        /// Updates the fish using the specified animal
        /// </summary>
        /// <param name="animal">The animal</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="dist">The dist</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateFish(AnimalEntity animal, float dx, float dy, float dist, float deltaTime)
        {
            AnimalDef def = animal.Def;
            if (animal.State == AnimalState.Flee && animal.StateTimer > 0f)
            {
                animal.StateTimer -= deltaTime;
                float len = Math.Max(0.01f, dist);
                float speed = def.Speed;
                float vx = -dx / len * speed;
                float vy = -dy / len * speed;
                float nx = animal.X;
                float ny = animal.Y;
                if (!TryMoveCircle(ref nx, ref ny, vx * deltaTime, vy * deltaTime, def.Radius, true))
                {
                    animal.State = AnimalState.Wander;
                    animal.StateTimer = 1.2f;
                    animal.TargetX = animal.HomeX + (NextRandomFloat() - 0.5f) * 32f;
                    animal.TargetY = animal.HomeY + (NextRandomFloat() - 0.5f) * 32f;
                }
                else
                {
                    animal.X = nx;
                    animal.Y = ny;
                    animal.Facing = FacingFromDelta(vx, vy, animal.Facing);
                    if (animal.StateTimer <= 0f)
                    {
                        animal.State = AnimalState.Wander;
                        animal.StateTimer = 1.5f;
                    }
                }

                return;
            }

            if (dist < def.DetectRadius && animal.State == AnimalState.Wander && animal.StateTimer > 0.4f)
            {
                animal.State = AnimalState.Flee;
                animal.StateTimer = 1.0f;
                return;
            }

            if (animal.State == AnimalState.Wander && animal.StateTimer > 0f)
            {
                animal.StateTimer -= deltaTime;
                float tx = animal.TargetX - animal.X;
                float ty = animal.TargetY - animal.Y;
                float len = (float) Math.Sqrt(tx * tx + ty * ty);
                if (len < 1.5f)
                {
                    animal.StateTimer = 0f;
                }
                else
                {
                    float nx = animal.X;
                    float ny = animal.Y;
                    if (TryMoveCircle(ref nx, ref ny, tx / len * def.Speed * deltaTime,
                            ty / len * def.Speed * deltaTime, def.Radius, true))
                    {
                        animal.X = nx;
                        animal.Y = ny;
                        animal.Facing = FacingFromDelta(tx, ty, animal.Facing);
                    }
                    else
                    {
                        animal.StateTimer = 0f;
                    }
                }

                return;
            }

            animal.StateTimer -= deltaTime;
            if (animal.StateTimer <= 0f)
            {
                animal.State = AnimalState.Wander;
                animal.StateTimer = 1.2f + NextRandomFloat() * 2f;
                animal.TargetX = animal.HomeX + (NextRandomFloat() - 0.5f) * 40f;
                animal.TargetY = animal.HomeY + (NextRandomFloat() - 0.5f) * 40f;
            }
        }

        /// <summary>
        /// Updates the passive animal using the specified animal
        /// </summary>
        /// <param name="animal">The animal</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="dist">The dist</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePassiveAnimal(AnimalEntity animal, float dx, float dy, float dist, float deltaTime)
        {
            AnimalDef def = animal.Def;
            if (dist < def.DetectRadius && animal.State != AnimalState.Flee)
            {
                animal.State = AnimalState.Flee;
                animal.StateTimer = 1.3f;
            }

            if (animal.State == AnimalState.Flee)
            {
                animal.StateTimer -= deltaTime;
                float len = Math.Max(0.01f, dist);
                float vx = -dx / len * def.Speed * 1.15f;
                float vy = -dy / len * def.Speed * 1.15f;
                float nx = animal.X;
                float ny = animal.Y;
                if (!TryMoveCircle(ref nx, ref ny, vx * deltaTime, vy * deltaTime, def.Radius))
                {
                    animal.State = AnimalState.Wander;
                    animal.StateTimer = 0.5f;
                }
                else
                {
                    animal.X = nx;
                    animal.Y = ny;
                    animal.Facing = FacingFromDelta(vx, vy, animal.Facing);
                    if (animal.StateTimer <= 0f && dist > def.DetectRadius * 1.4f)
                    {
                        animal.State = AnimalState.Idle;
                        animal.StateTimer = 0.8f + NextRandomFloat() * 1.2f;
                    }
                }

                return;
            }

            UpdateWander(animal, def, deltaTime, def.Speed);
        }

        /// <summary>
        /// Updates the predator animal using the specified animal
        /// </summary>
        /// <param name="animal">The animal</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="dist">The dist</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePredatorAnimal(AnimalEntity animal, float dx, float dy, float dist, float deltaTime)
        {
            AnimalDef def = animal.Def;
            if (animal.State == AnimalState.Attack)
            {
                animal.AttackTimer -= deltaTime;
                if (animal.AttackTimer <= 0f && !animal.AttackApplied)
                {
                    animal.AttackApplied = true;
                    if (dist <= def.AttackRange + 10f)
                    {
                        ApplyDamageToPlayer(def.Damage, animal.X, animal.Y);
                    }

                    animal.AttackCooldown = def.AttackCooldown;
                    animal.State = AnimalState.Chase;
                    animal.StateTimer = 0.5f;
                }

                return;
            }

            if ((animal.Provoked || dist < def.DetectRadius) && animal.State != AnimalState.Chase &&
                animal.State != AnimalState.Attack)
            {
                animal.State = AnimalState.Chase;
            }

            if (animal.State == AnimalState.Chase)
            {
                if (!animal.Provoked && dist > def.DetectRadius * 2.1f)
                {
                    animal.State = AnimalState.Wander;
                    animal.StateTimer = 1.5f;
                    return;
                }

                if (dist <= def.AttackRange && animal.AttackCooldown <= 0f)
                {
                    animal.State = AnimalState.Attack;
                    animal.AttackTimer = 0.28f;
                    animal.AttackApplied = false;
                    animal.Facing = FacingFromDelta(dx, dy, animal.Facing);
                    return;
                }

                float len = Math.Max(0.01f, dist);
                float vx = dx / len * def.Speed;
                float vy = dy / len * def.Speed;
                float nx = animal.X;
                float ny = animal.Y;
                if (TryMoveCircle(ref nx, ref ny, vx * deltaTime, vy * deltaTime, def.Radius))
                {
                    animal.X = nx;
                    animal.Y = ny;
                    animal.Facing = FacingFromDelta(vx, vy, animal.Facing);
                }
                else
                {
                    // Slide around obstacle using perpendicular attempt.
                    float px = animal.X;
                    float py = animal.Y;
                    if (TryMoveCircle(ref px, ref py, -vy * deltaTime, vx * deltaTime, def.Radius))
                    {
                        animal.X = px;
                        animal.Y = py;
                    }
                    else
                    {
                        px = animal.X;
                        py = animal.Y;
                        if (TryMoveCircle(ref px, ref py, vy * deltaTime, -vx * deltaTime, def.Radius))
                        {
                            animal.X = px;
                            animal.Y = py;
                        }
                    }
                }

                return;
            }

            UpdateWander(animal, def, deltaTime, def.Speed * 0.5f);
        }

        /// <summary>
        /// Updates the wander using the specified animal
        /// </summary>
        /// <param name="animal">The animal</param>
        /// <param name="def">The def</param>
        /// <param name="deltaTime">The delta time</param>
        /// <param name="speed">The speed</param>
        private void UpdateWander(AnimalEntity animal, AnimalDef def, float deltaTime, float speed)
        {
            if (animal.State == AnimalState.Wander && animal.StateTimer > 0f)
            {
                animal.StateTimer -= deltaTime;
                float tx = animal.TargetX - animal.X;
                float ty = animal.TargetY - animal.Y;
                float len = (float) Math.Sqrt(tx * tx + ty * ty);
                if (len < 1.5f)
                {
                    animal.State = AnimalState.Idle;
                    animal.StateTimer = 0.6f + NextRandomFloat() * 1.5f;
                    return;
                }

                float nx = animal.X;
                float ny = animal.Y;
                if (TryMoveCircle(ref nx, ref ny, tx / len * speed * deltaTime, ty / len * speed * deltaTime,
                        def.Radius))
                {
                    animal.X = nx;
                    animal.Y = ny;
                    animal.Facing = FacingFromDelta(tx, ty, animal.Facing);
                }
                else
                {
                    animal.State = AnimalState.Idle;
                    animal.StateTimer = 0.4f;
                }

                return;
            }

            animal.StateTimer -= deltaTime;
            if (animal.StateTimer <= 0f)
            {
                animal.State = AnimalState.Wander;
                animal.StateTimer = 1.2f + NextRandomFloat() * 2.2f;
                float angle = NextRandomFloat() * (float) (Math.PI * 2.0);
                animal.TargetX = animal.HomeX + (float) Math.Cos(angle) * 34f;
                animal.TargetY = animal.HomeY + (float) Math.Sin(angle) * 34f;
            }
        }

        /// <summary>
        /// Updates the enemies using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEnemies(float deltaTime)
        {
            float px = _player.X;
            float py = _player.Y;
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                EnemyEntity enemy = _enemies[i];
                if (enemy.State == EnemyState.Death)
                {
                    enemy.StateTimer -= deltaTime;
                    if (enemy.StateTimer <= 0f)
                    {
                        _enemies.RemoveAt(i);
                    }

                    continue;
                }

                EnemyDef def = enemy.Def;
                enemy.AnimationTime += deltaTime;
                if (enemy.HitFlashTimer > 0f)
                {
                    enemy.HitFlashTimer = Math.Max(0f, enemy.HitFlashTimer - deltaTime);
                }

                if (enemy.AttackCooldown > 0f)
                {
                    enemy.AttackCooldown = Math.Max(0f, enemy.AttackCooldown - deltaTime);
                }

                if (enemy.PathTimer > 0f)
                {
                    enemy.PathTimer = Math.Max(0f, enemy.PathTimer - deltaTime);
                }

                // Night creatures burn away in daylight.
                if (def.IsNightCreature && !_clock.IsDuskOrNight)
                {
                    enemy.Health -= SurvivalConfig.SunBurnDamagePerSecond * deltaTime;
                    enemy.HitFlashTimer = 0.08f;
                    if (NextRandomInt(12) == 0)
                    {
                        _effects.SmokePuff(enemy.X, enemy.Y - 3f, 1);
                    }

                    if (enemy.Health <= 0f)
                    {
                        enemy.State = EnemyState.Death;
                        enemy.StateTimer = 0.22f;
                        _effects.SmokePuff(enemy.X, enemy.Y, 4);
                        QueueSound("creature_die");
                        continue;
                    }
                }

                ApplyKnockback(enemy, deltaTime, false);

                float dx = px - enemy.X;
                float dy = py - enemy.Y;
                float distSq = dx * dx + dy * dy;
                float dist = (float) Math.Sqrt(distSq);
                if (distSq > 760f * 760f)
                {
                    enemy.InactiveTimer += deltaTime;
                    if (enemy.InactiveTimer > 8f)
                    {
                        _enemies.RemoveAt(i);
                    }

                    continue;
                }

                enemy.InactiveTimer = 0f;
                if (enemy.State == EnemyState.Hurt)
                {
                    enemy.StateTimer -= deltaTime;
                    if (enemy.StateTimer <= 0f)
                    {
                        enemy.State = enemy.HealthRatio < 0.28f && enemy.Kind != EnemyKind.CaveMonster
                            ? EnemyState.Retreat
                            : EnemyState.Chase;
                        enemy.StateTimer = enemy.State == EnemyState.Retreat ? 2.2f : 0f;
                    }

                    continue;
                }

                if (enemy.State == EnemyState.Attack)
                {
                    enemy.AttackTimer -= deltaTime;
                    enemy.Facing = FacingFromDelta(dx, dy, enemy.Facing);
                    if (enemy.AttackTimer <= 0f && !enemy.AttackApplied)
                    {
                        enemy.AttackApplied = true;
                        if (dist <= def.AttackRange + 12f)
                        {
                            ApplyDamageToPlayer(def.Damage, enemy.X, enemy.Y);
                            if (_screen != SurvivalScreen.Playing)
                            {
                                return;
                            }
                        }

                        enemy.AttackCooldown = def.AttackCooldown;
                        enemy.State = EnemyState.Chase;
                        enemy.StateTimer = 0f;
                    }

                    continue;
                }

                if (enemy.HealthRatio < 0.28f && enemy.Kind != EnemyKind.CaveMonster &&
                    enemy.State != EnemyState.Retreat && enemy.State != EnemyState.Detect)
                {
                    enemy.State = EnemyState.Retreat;
                    enemy.StateTimer = 2.4f;
                }

                float detectMultiplier = _clock.IsNight ? 1.0f : 0.78f;
                bool lineOfSight = SurvivalNavigation.HasLineOfSight(_map, enemy.X, enemy.Y, px, py,
                    (tx, ty) => IsSolidAtPoint(tx, ty, 3f));

                switch (enemy.State)
                {
                    case EnemyState.Idle:
                        enemy.StateTimer -= deltaTime;
                        if (dist <= def.DetectRadius * detectMultiplier && lineOfSight)
                        {
                            BeginDetect(enemy);
                        }
                        else if (enemy.StateTimer <= 0f)
                        {
                            ChoosePatrolTarget(enemy);
                            enemy.State = EnemyState.Patrol;
                            enemy.StateTimer = 2.6f;
                        }

                        break;
                    case EnemyState.Patrol:
                        enemy.StateTimer -= deltaTime;
                        if (dist <= def.DetectRadius * detectMultiplier && lineOfSight)
                        {
                            BeginDetect(enemy);
                            break;
                        }

                        if (MoveTowardPoint(enemy, enemy.PatrolX, enemy.PatrolY, def.Speed * 0.5f, deltaTime) ||
                            enemy.StateTimer <= 0f)
                        {
                            enemy.State = EnemyState.Idle;
                            enemy.StateTimer = 0.8f + NextRandomFloat() * 1.6f;
                        }

                        break;
                    case EnemyState.Detect:
                        enemy.StateTimer -= deltaTime;
                        enemy.Facing = FacingFromDelta(dx, dy, enemy.Facing);
                        if (enemy.StateTimer <= 0f)
                        {
                            enemy.State = EnemyState.Chase;
                            enemy.Aggro = true;
                            enemy.StateTimer = 0f;
                        }

                        break;
                    case EnemyState.Chase:
                        if (dist > 520f || (!enemy.Aggro && dist > def.DetectRadius * 1.8f))
                        {
                            enemy.State = EnemyState.Retreat;
                            enemy.StateTimer = 1.8f;
                            break;
                        }

                        if (dist <= def.AttackRange && enemy.AttackCooldown <= 0f)
                        {
                            enemy.State = EnemyState.Attack;
                            enemy.AttackTimer = def.AttackWindup;
                            enemy.AttackApplied = false;
                            enemy.Facing = FacingFromDelta(dx, dy, enemy.Facing);
                            QueueSound("creature");
                            break;
                        }

                        if (lineOfSight)
                        {
                            enemy.Path.Clear();
                            MoveTowardPoint(enemy, px, py, def.Speed, deltaTime);
                        }
                        else
                        {
                            FollowEnemyPath(enemy, px, py, def.Speed, deltaTime);
                        }

                        break;
                    case EnemyState.Retreat:
                        enemy.StateTimer -= deltaTime;
                        float len = Math.Max(0.01f, dist);
                        MoveTowardPoint(enemy, enemy.X - dx / len * 60f, enemy.Y - dy / len * 60f,
                            def.Speed * 1.05f, deltaTime);
                        if (enemy.StateTimer <= 0f && dist > def.DetectRadius)
                        {
                            enemy.State = EnemyState.Patrol;
                            enemy.Aggro = false;
                            enemy.StateTimer = 2f;
                            ChoosePatrolTarget(enemy);
                        }
                        else if (enemy.StateTimer <= 0f)
                        {
                            enemy.State = EnemyState.Idle;
                            enemy.StateTimer = 0.6f;
                        }

                        break;
                }
            }
        }

        /// <summary>
        /// Begins the detect using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        private void BeginDetect(EnemyEntity enemy)
        {
            enemy.State = EnemyState.Detect;
            enemy.StateTimer = 0.26f;
            enemy.Path.Clear();
            float dx = _player.X - enemy.X;
            float dy = _player.Y - enemy.Y;
            enemy.Facing = FacingFromDelta(dx, dy, enemy.Facing);
            _effects.FloatingText(enemy.X, enemy.Y - enemy.Def.DrawSize * 0.5f - 6f, "!",
                new Color(255, 120, 120, 255), 0.75f, 0.5f);
        }

        /// <summary>
        /// Chooses the patrol target using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        private void ChoosePatrolTarget(EnemyEntity enemy)
        {
            float angle = NextRandomFloat() * (float) (Math.PI * 2.0);
            float radius = 16f + NextRandomFloat() * 36f;
            float tx = enemy.HomeX + (float) Math.Cos(angle) * radius;
            float ty = enemy.HomeY + (float) Math.Sin(angle) * radius;
            if (_map.IsWalkableWorld(tx, ty) && !IsSolidAtPoint(tx, ty, enemy.Def.Radius))
            {
                enemy.PatrolX = tx;
                enemy.PatrolY = ty;
            }
            else
            {
                enemy.PatrolX = enemy.X;
                enemy.PatrolY = enemy.Y;
            }
        }

        /// <summary>
        /// Moves the toward point using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="targetX">The target</param>
        /// <param name="targetY">The target</param>
        /// <param name="speed">The speed</param>
        /// <param name="deltaTime">The delta time</param>
        /// <returns>The bool</returns>
        private bool MoveTowardPoint(EnemyEntity enemy, float targetX, float targetY, float speed, float deltaTime)
        {
            float dx = targetX - enemy.X;
            float dy = targetY - enemy.Y;
            float len = (float) Math.Sqrt(dx * dx + dy * dy);
            if (len < 1f)
            {
                return true;
            }

            float vx = dx / len * speed;
            float vy = dy / len * speed;
            float nx = enemy.X;
            float ny = enemy.Y;
            bool moved = TryMoveCircle(ref nx, ref ny, vx * deltaTime, vy * deltaTime, enemy.Def.Radius);
            if (moved)
            {
                enemy.X = nx;
                enemy.Y = ny;
                enemy.Facing = FacingFromDelta(vx, vy, enemy.Facing);
            }
            else
            {
                float px = enemy.X;
                float py = enemy.Y;
                if (TryMoveCircle(ref px, ref py, -vy * deltaTime, vx * deltaTime, enemy.Def.Radius))
                {
                    enemy.X = px;
                    enemy.Y = py;
                    enemy.Facing = FacingFromDelta(-vy, vx, enemy.Facing);
                }
                else
                {
                    px = enemy.X;
                    py = enemy.Y;
                    if (TryMoveCircle(ref px, ref py, vy * deltaTime, -vx * deltaTime, enemy.Def.Radius))
                    {
                        enemy.X = px;
                        enemy.Y = py;
                        enemy.Facing = FacingFromDelta(vy, -vx, enemy.Facing);
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Follows the enemy path using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="px">The px</param>
        /// <param name="py">The py</param>
        /// <param name="speed">The speed</param>
        /// <param name="deltaTime">The delta time</param>
        private void FollowEnemyPath(EnemyEntity enemy, float px, float py, float speed, float deltaTime)
        {
            if (enemy.PathTimer <= 0f || enemy.Path.Count == 0)
            {
                enemy.PathTimer = 0.45f + NextRandomFloat() * 0.15f;
                List<Vector2F> path = SurvivalNavigation.FindPath(_map, enemy.X, enemy.Y, px, py,
                    (tx, ty) => IsTileBlockedDynamic(tx, ty), 16);
                enemy.Path = path;
                enemy.PathIndex = 0;
            }

            if (enemy.Path.Count == 0)
            {
                MoveTowardPoint(enemy, px, py, speed, deltaTime);
                return;
            }

            while (enemy.PathIndex < enemy.Path.Count)
            {
                Vector2F point = enemy.Path[enemy.PathIndex];
                float ddx = point.X - enemy.X;
                float ddy = point.Y - enemy.Y;
                if (ddx * ddx + ddy * ddy <= 6f * 6f)
                {
                    enemy.PathIndex++;
                    continue;
                }

                MoveTowardPoint(enemy, point.X, point.Y, speed, deltaTime);
                break;
            }
        }

        /// <summary>
        /// Applies the knockback using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="deltaTime">The delta time</param>
        /// <param name="dummy">The dummy</param>
        private void ApplyKnockback(EnemyEntity enemy, float deltaTime, bool dummy)
        {
            if (Math.Abs(enemy.KnockbackX) < 0.5f && Math.Abs(enemy.KnockbackY) < 0.5f)
            {
                enemy.KnockbackX = 0f;
                enemy.KnockbackY = 0f;
                return;
            }

            float nx = enemy.X;
            float ny = enemy.Y;
            TryMoveCircle(ref nx, ref ny, enemy.KnockbackX * deltaTime, enemy.KnockbackY * deltaTime,
                enemy.Def.Radius);
            enemy.X = nx;
            enemy.Y = ny;
            float decay = 1f - Math.Min(1f, 7.5f * deltaTime);
            enemy.KnockbackX *= decay;
            enemy.KnockbackY *= decay;
        }

        /// <summary>
        /// Applies the knockback using the specified animal
        /// </summary>
        /// <param name="animal">The animal</param>
        /// <param name="deltaTime">The delta time</param>
        /// <param name="dummy">The dummy</param>
        private void ApplyKnockback(AnimalEntity animal, float deltaTime, bool dummy)
        {
            if (Math.Abs(animal.KnockbackX) < 0.5f && Math.Abs(animal.KnockbackY) < 0.5f)
            {
                animal.KnockbackX = 0f;
                animal.KnockbackY = 0f;
                return;
            }

            float nx = animal.X;
            float ny = animal.Y;
            TryMoveCircle(ref nx, ref ny, animal.KnockbackX * deltaTime, animal.KnockbackY * deltaTime,
                animal.Def.Radius, animal.Def.IsAquatic);
            animal.X = nx;
            animal.Y = ny;
            float decay = 1f - Math.Min(1f, 7.5f * deltaTime);
            animal.KnockbackX *= decay;
            animal.KnockbackY *= decay;
        }
    }
}
