// --------------------------------------------------------------------------
//  File:BeatGame.Combat.cs
//  Alis: NEON RAMPAGE - hitbox resolution, damage, knockback, hitstop, props, pickups
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Shapes.Rectangle;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    /// The beat game class
    /// </summary>
    public sealed partial class BeatGame
    {
        /// <summary>
        /// Resolves the combat using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void ResolveCombat(float deltaTime)
        {
            ResolvePlayerAttack();
            ResolveThrownProps();
            ResolveEnemyAttacks();
        }

        /// <summary>
        /// Resolves the player attack
        /// </summary>
        private void ResolvePlayerAttack()
        {
            if (!Player.HitboxActive || Player.CurrentAttack == null || Player.State != FighterState.Attacking)
            {
                return;
            }

            AttackDefinition attack = Player.CurrentAttack;
            RectangleF hitbox = Player.ActiveHitbox;
            if (hitbox.W <= 0f || hitbox.H <= 0f)
            {
                return;
            }

            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy enemy = _enemies[i];
                if (!enemy.IsAlive || enemy.State == FighterState.Dead || enemy.IsInvulnerable)
                {
                    continue;
                }

                if (Player.AttackHitTargets.Contains(enemy.Id))
                {
                    continue;
                }

                if (!BeatGeometry.Overlaps(hitbox, enemy.Hurtbox))
                {
                    continue;
                }

                Player.AttackHitTargets.Add(enemy.Id);
                ApplyPlayerAttackToEnemy(enemy, attack);
            }

            for (int i = 0; i < _props.Count; i++)
            {
                Prop prop = _props[i];
                if (!prop.Alive || prop.Held || prop.Thrown || Player.AttackHitProps.Contains(prop.Id))
                {
                    continue;
                }

                if (!BeatGeometry.Overlaps(hitbox, prop.Hurtbox))
                {
                    continue;
                }

                Player.AttackHitProps.Add(prop.Id);
                int propDamage = Math.Max(1, attack.BaseDamage + (int) (Player.Strength * 0.5f));
                bool broke = prop.ApplyDamage(propDamage);
                LastFrameHitCount++;
                EnqueueSound("sfx_hit_prop", 0.72f);
                Effects.EmitHitSpark(prop.X, prop.Y, prop.Z + 16f, Player.Facing, 1.1f, new Color(255, 210, 150, 255));
                Hitstop.Trigger(0.025f);
                Camera.Shake(1.8f, 0.1f);
                if (broke)
                {
                    HandlePropBroken(prop, true);
                }
            }
        }

        /// <summary>
        /// Applies the player attack to enemy using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="attack">The attack</param>
        private void ApplyPlayerAttackToEnemy(Enemy enemy, AttackDefinition attack)
        {
            int rawDamage = Math.Max(1, attack.BaseDamage + (int) Math.Round(Player.Strength * 0.5f));
            bool wasAlive = enemy.IsAlive;
            DamageOutcome outcome = enemy.ReceiveDamage(rawDamage, attack.Knockback, attack.KnockbackForce,
                attack.LaunchForce, Player.Facing, false);
            if (outcome.Damage <= 0)
            {
                return;
            }

            LastFrameHitCount++;
            TotalHits++;
            Combo.AddHit();
            Player.Energy = Math.Min(Player.MaxEnergy, Player.Energy + attack.EnergyGain);
            int points = (int) Math.Round(attack.ScoreValue * Combo.Multiplier);
            Score += points;

            float power = attack.Knockback == KnockbackType.Heavy || attack.Knockback == KnockbackType.Launch ? 2.3f :
                attack.Knockback == KnockbackType.Medium ? 1.5f : 1.1f;
            Color accent = attack.IsHeavy || attack.Knockback == KnockbackType.Launch
                ? new Color(255, 204, 96, 255)
                : new Color(255, 240, 200, 255);
            Effects.EmitHitSpark(enemy.X + Player.Facing * 10f, enemy.Y, enemy.Z + 18f, Player.Facing, power, accent);
            Effects.AddFloatingText(enemy.X, enemy.Y, enemy.Z + 122f, outcome.Blocked ? "BLOCK" : outcome.Damage.ToString(),
                outcome.Blocked ? new Color(150, 230, 255, 255) : new Color(255, 248, 220, 255),
                outcome.Blocked ? 0.9f : 1.05f, 0.55f);
            if (outcome.Killed)
            {
                Effects.AddFloatingText(enemy.X, enemy.Y, enemy.Z + 150f, "K.O.", new Color(255, 214, 110, 255), 1.35f, 0.8f);
            }

            if (outcome.Blocked)
            {
                EnqueueSound("sfx_block", 0.72f);
            }
            else
            {
                EnqueueSound(attack.HitSound, attack.IsHeavy ? 0.95f : 0.72f);
                EnqueueSound("sfx_hit_enemy", attack.IsHeavy ? 0.58f : 0.42f);
            }

            if (!outcome.Blocked && Combo.Hits > 0 && Combo.Hits % 5 == 0)
            {
                Effects.AddFloatingText(Player.X, Player.Y, 188f, "COMBO x" + Combo.Hits,
                    new Color(255, 218, 112, 255), 1.22f, 0.9f);
                Effects.EmitShockwave(enemy.X, enemy.Y, 64f + Math.Min(90f, Combo.Hits * 4f),
                    new Color(255, 204, 96, 255));
                EnqueueSound("sfx_ui_confirm", 0.5f);
            }

            Hitstop.Trigger(attack.Hitstop);
            Camera.Shake(attack.Shake, 0.18f);
            if (outcome.Killed && wasAlive)
            {
                HandleEnemyDefeated(enemy);
            }
        }

        /// <summary>
        /// Applies the player hit using the specified raw damage
        /// </summary>
        /// <param name="rawDamage">The raw damage</param>
        /// <param name="knockback">The knockback</param>
        /// <param name="force">The force</param>
        /// <param name="launchForce">The launch force</param>
        /// <param name="attackerFacing">The attacker facing</param>
        /// <param name="isHeavy">The is heavy</param>
        /// <param name="label">The label</param>
        private void ApplyPlayerHit(int rawDamage, KnockbackType knockback, float force, float launchForce,
            int attackerFacing, bool isHeavy, string label)
        {
            if (!Player.IsAlive || Player.IsInvulnerable || Player.State == FighterState.Dead)
            {
                return;
            }

            if (Player.State == FighterState.Grabbed && !string.IsNullOrEmpty(label))
            {
                // Grab release damage bypasses normal reaction lock.
                Player.State = FighterState.Neutral;
            }

            DamageOutcome outcome = Player.ReceiveDamage(rawDamage, knockback, force, launchForce, attackerFacing, false);
            if (outcome.Damage <= 0)
            {
                return;
            }

            LastFrameHitCount++;
            if (outcome.Blocked)
            {
                EnqueueSound("sfx_block", 0.85f);
                Effects.AddFloatingText(Player.X, Player.Y, 150f, "BLOCK", new Color(140, 230, 255, 255), 0.95f, 0.45f);
                Effects.EmitHitSpark(Player.X - attackerFacing * 12f, Player.Y, 70f, -attackerFacing, 1.0f,
                    new Color(130, 220, 255, 255));
                Hitstop.Trigger(0.025f);
                Camera.Shake(1.5f, 0.1f);
                return;
            }

            Combo.Reset();
            ReleaseHeldProp(false);
            EnqueueSound("sfx_player_hurt", 0.88f);
            Effects.AddFloatingText(Player.X, Player.Y, 150f,
                string.IsNullOrEmpty(label) ? "-" + outcome.Damage : label,
                new Color(255, 126, 126, 255), 1.0f, 0.55f);
            Effects.EmitHitSpark(Player.X, Player.Y, 6f, attackerFacing, isHeavy ? 2.2f : 1.2f,
                new Color(255, 130, 120, 255));
            Hitstop.Trigger(isHeavy ? 0.06f : 0.032f);
            Camera.Shake(isHeavy ? 6.5f : 3.2f, 0.2f);
        }

        /// <summary>
        /// Resolves the enemy attacks
        /// </summary>
        private void ResolveEnemyAttacks()
        {
            if (!Player.IsAlive || Player.State == FighterState.Dead || Player.State == FighterState.Grabbed)
            {
                return;
            }

            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy enemy = _enemies[i];
                if (!enemy.IsAlive || !enemy.HitboxActive || enemy.CurrentAttack == null ||
                    enemy.State != FighterState.Attacking)
                {
                    continue;
                }

                if (enemy.AttackHitTargets.Contains(Player.Id))
                {
                    continue;
                }

                RectangleF hitbox = enemy.ActiveHitbox;
                if (!BeatGeometry.Overlaps(hitbox, Player.Hurtbox))
                {
                    continue;
                }

                enemy.AttackHitTargets.Add(Player.Id);
                AttackDefinition attack = enemy.CurrentAttack;
                if (attack.IsGrab)
                {
                    BeginPlayerGrab(enemy, attack);
                    continue;
                }

                int rawDamage = Math.Max(1, attack.BaseDamage + (int) Math.Round(enemy.Strength * 0.5f));
                ApplyPlayerHit(rawDamage, attack.Knockback, attack.KnockbackForce, attack.LaunchForce,
                    enemy.Facing, attack.IsHeavy, null);
            }
        }

        /// <summary>
        /// Begins the player grab using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="attack">The attack</param>
        private void BeginPlayerGrab(Enemy enemy, AttackDefinition attack)
        {
            if (!Player.IsAlive || Player.IsInvulnerable || Player.State == FighterState.Dead || Player.State == FighterState.Grabbed)
            {
                return;
            }

            LastFrameHitCount++;
            Player.CancelAttack();
            Player.IsBlocking = false;
            Player.State = FighterState.Grabbed;
            Player.GrabTimer = 1.45f;
            Player.GrabbedBy = enemy;
            Player.VelocityX = 0f;
            Player.VelocityY = 0f;
            Player.Z = 0f;
            Player.VelocityZ = 0f;
            Player.HitFlashTimer = 0.15f;
            Player.PlayAnimation(AnimationId.Hurt, true);
            ReleaseHeldProp(false);

            enemy.IsGrabbing = true;
            enemy.CancelAttack();
            enemy.State = FighterState.Attacking;
            enemy.HitboxActive = false;
            EnemyCoordinator coordinator = Coordinator;
            coordinator.ReleaseAttackToken(enemy);
            EnqueueSound(attack.HitSound, 0.85f);
            Hitstop.Trigger(0.035f);
            Camera.Shake(3.4f, 0.16f);
            Effects.AddFloatingText(Player.X, Player.Y, 165f, "GRABBED! MASH!", new Color(255, 186, 120, 255), 0.95f, 0.9f);
            Effects.EmitHitSpark(Player.X, Player.Y, 64f, enemy.Facing, 1.1f, new Color(255, 190, 120, 255));
        }

        /// <summary>
        /// Resolves the thrown props
        /// </summary>
        private void ResolveThrownProps()
        {
            for (int i = 0; i < _props.Count; i++)
            {
                Prop prop = _props[i];
                if (!prop.Alive || !prop.Thrown || !prop.ThrownHitboxActive)
                {
                    continue;
                }

                RectangleF hitbox = prop.ThrowHitbox;
                for (int j = 0; j < _enemies.Count; j++)
                {
                    Enemy enemy = _enemies[j];
                    if (!enemy.IsAlive || enemy.State == FighterState.Dead || enemy.IsInvulnerable ||
                        prop.ThrownHitTargets.Contains(enemy.Id))
                    {
                        continue;
                    }

                    if (!BeatGeometry.Overlaps(hitbox, enemy.Hurtbox))
                    {
                        continue;
                    }

                    prop.ThrownHitTargets.Add(enemy.Id);
                    int direction = prop.VelocityX >= 0f ? 1 : -1;
                    int damage = 20 + (int) Math.Round(Player.Strength * 0.4f);
                    bool wasAlive = enemy.IsAlive;
                    DamageOutcome outcome = enemy.ReceiveDamage(damage, KnockbackType.Heavy, 380f, 0f, direction, false);
                    if (outcome.Damage > 0)
                    {
                        LastFrameHitCount++;
                        TotalHits++;
                        Combo.AddHit();
                        int points = (int) Math.Round(45f * Combo.Multiplier);
                        Score += points;
                        Effects.EmitHitSpark(enemy.X, enemy.Y, enemy.Z + 20f, direction, 2.2f,
                            new Color(255, 190, 110, 255));
                        Effects.AddFloatingText(enemy.X, enemy.Y, enemy.Z + 126f, outcome.Damage.ToString(),
                            new Color(255, 238, 190, 255), 1.1f, 0.6f);
                        EnqueueSound("sfx_hit_heavy", 0.95f);
                        Hitstop.Trigger(0.075f);
                        Camera.Shake(6.5f, 0.2f);
                        if (outcome.Killed && wasAlive)
                        {
                            HandleEnemyDefeated(enemy);
                        }
                    }

                    prop.ThrownHitboxActive = false;
                    prop.ApplyDamage(999);
                    HandlePropBroken(prop, true);
                    break;
                }
            }
        }

        /// <summary>
        /// Updates the props using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateProps(float deltaTime)
        {
            for (int i = 0; i < _props.Count; i++)
            {
                Prop prop = _props[i];
                if (!prop.Alive)
                {
                    continue;
                }

                if (prop.Held && prop == Player.HeldProp)
                {
                    prop.X = Player.X;
                    prop.Y = Player.Y;
                    prop.Z = 96f + (float) Math.Sin(RunTime * 8f) * 2f;
                    prop.VelocityX = 0f;
                    prop.VelocityY = 0f;
                    continue;
                }

                if (!prop.Thrown)
                {
                    continue;
                }

                prop.ThrowLife -= deltaTime;
                prop.VelocityZ -= 700f * deltaTime;
                prop.Z += prop.VelocityZ * deltaTime;
                prop.X += prop.VelocityX * deltaTime;
                prop.Y += prop.VelocityY * deltaTime;

                GetWorldBounds(out float minX, out float maxX);
                bool hitBound = prop.X < minX || prop.X > maxX;
                prop.X = BeatGeometry.Clamp(prop.X, minX, maxX);
                prop.Y = BeatGeometry.Clamp(prop.Y, BeatConfig.LaneTop, BeatConfig.LaneBottom);

                if (prop.ThrowLife <= 0f || hitBound || prop.Z <= 0f)
                {
                    prop.Z = Math.Max(0f, prop.Z);
                    prop.Thrown = false;
                    prop.ThrownHitboxActive = false;
                    prop.ApplyDamage(999);
                    HandlePropBroken(prop, true);
                }
            }
        }

        /// <summary>
        /// Handles the prop broken using the specified prop
        /// </summary>
        /// <param name="prop">The prop</param>
        /// <param name="byPlayer">The by player</param>
        private void HandlePropBroken(Prop prop, bool byPlayer)
        {
            if (prop == null || prop.DeathHandled)
            {
                return;
            }

            prop.DeathHandled = true;
            prop.Alive = false;
            prop.Held = false;
            prop.Thrown = false;
            prop.ThrownHitboxActive = false;
            if (Player.HeldProp == prop)
            {
                Player.HeldProp = null;
            }

            Color debrisColor;
            switch (prop.Type)
            {
                case PropType.Barrel:
                    debrisColor = new Color(190, 70, 64, 255);
                    break;
                case PropType.TrashCan:
                    debrisColor = new Color(104, 118, 136, 255);
                    break;
                case PropType.Cone:
                    debrisColor = new Color(255, 146, 44, 255);
                    break;
                default:
                    debrisColor = new Color(152, 104, 62, 255);
                    break;
            }

            Effects.EmitDebris(prop.X, prop.Y, debrisColor, prop.Type == PropType.Barrel ? 1.4f : 1.0f);
            EnqueueSound("sfx_prop_break", 0.85f);
            Camera.Shake(prop.Type == PropType.Barrel ? 5f : 3.2f, 0.16f);
            int points = (int) Math.Round(prop.ScoreValue * Math.Max(1f, Combo.Multiplier));
            Score += points;
            Effects.AddFloatingText(prop.X, prop.Y, 60f, "+" + points, new Color(255, 224, 140, 255), 0.95f, 0.6f);
            if (prop.DropPickup.HasValue)
            {
                _pickups.Add(new Pickup(prop.DropPickup.Value, prop.X, prop.Y));
            }
        }

        /// <summary>
        /// Updates the pickups using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePickups(float deltaTime)
        {
            for (int i = 0; i < _pickups.Count; i++)
            {
                Pickup pickup = _pickups[i];
                if (!pickup.IsActive)
                {
                    continue;
                }

                pickup.Age += deltaTime;
                if (!Player.IsAlive || Player.AwaitingRespawn)
                {
                    continue;
                }

                float dx = pickup.X - Player.X;
                float dy = pickup.Y - Player.Y;
                if (dx * dx + dy * dy > 48f * 48f)
                {
                    continue;
                }

                pickup.Collected = true;
                if (pickup.Kind == PickupKind.Health)
                {
                    Player.Health = Math.Min(Player.MaxHealth, Player.Health + 28f);
                    Effects.AddFloatingText(Player.X, Player.Y, 156f, "+28 HP", new Color(140, 255, 170, 255), 1.0f, 0.75f);
                }
                else if (pickup.Kind == PickupKind.Energy)
                {
                    Player.Energy = Math.Min(Player.MaxEnergy, Player.Energy + 32f);
                    Effects.AddFloatingText(Player.X, Player.Y, 156f, "+32 EN", new Color(140, 226, 255, 255), 1.0f, 0.75f);
                }
                else
                {
                    int bonus = (int) Math.Round(150f * Math.Max(1f, Combo.Multiplier));
                    Score += bonus;
                    Effects.AddFloatingText(Player.X, Player.Y, 156f, "+" + bonus, new Color(255, 224, 140, 255), 1.0f, 0.75f);
                }

                EnqueueSound("sfx_pickup", 0.85f);
                Effects.EmitHitSpark(pickup.X, pickup.Y, 16f, 1, 0.8f, new Color(180, 250, 255, 255));
            }
        }

        /// <summary>
        /// Handles the enemy defeated using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        private void HandleEnemyDefeated(Enemy enemy)
        {
            if (enemy == null || enemy.DeathProcessed)
            {
                return;
            }

            enemy.DeathProcessed = true;
            DefeatedEnemies++;
            Coordinator.ReleaseAttackToken(enemy);
            if (enemy.IsGrabbing)
            {
                enemy.IsGrabbing = false;
            }

            if (Player.GrabbedBy == enemy)
            {
                Player.GrabbedBy = null;
                if (Player.State == FighterState.Grabbed)
                {
                    Player.State = FighterState.Neutral;
                    Player.PlayAnimation(AnimationId.Idle, true);
                }
            }

            int bonus = (int) Math.Round(enemy.ScoreValue * Math.Max(1f, Combo.Multiplier));
            Score += bonus;
            Effects.AddFloatingText(enemy.X, enemy.Y, 140f, "+" + bonus, new Color(255, 228, 140, 255), 1.05f, 0.8f);
            Effects.EmitDebris(enemy.X, enemy.Y, new Color(180, 70, 90, 255), 0.7f);
            EnqueueSound("sfx_death", 0.7f);
            if (enemy.IsBoss)
            {
                EnqueueSound("sfx_boss_defeat", 1f);
                Effects.EmitShockwave(enemy.X, enemy.Y, 220f, new Color(255, 196, 96, 255));
                Camera.Shake(11f, 0.55f);
                Hitstop.Trigger(0.16f);
            }

            if (enemy.Kind != EnemyKind.Boss && (enemy.Id % 3) == 0)
            {
                _pickups.Add(new Pickup(PickupKind.Health, enemy.X, enemy.Y));
            }
            else if (enemy.Kind == EnemyKind.Bruiser)
            {
                _pickups.Add(new Pickup(PickupKind.Energy, enemy.X + 18f, enemy.Y));
            }
        }
    }
}
