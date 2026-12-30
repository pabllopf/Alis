// --------------------------------------------------------------------------
//  File:CombatSystem.cs
//  Alis: PROJECT Z - melee, firearms, reload, push, execution, localized zombie damage and structure damage
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The melee profile class
    /// </summary>
    public sealed class MeleeProfile
    {
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "Fists";
        /// <summary>
        /// The damage
        /// </summary>
        public float Damage = 6f;
        /// <summary>
        /// The range tiles
        /// </summary>
        public float RangeTiles = 1.15f;
        /// <summary>
        /// The speed
        /// </summary>
        public float Speed = 1.5f;
        /// <summary>
        /// The stamina cost
        /// </summary>
        public float StaminaCost = 4.5f;
        /// <summary>
        /// The hit chance
        /// </summary>
        public float HitChance = 0.86f;
        /// <summary>
        /// The knockdown
        /// </summary>
        public float Knockdown = 0.08f;
        /// <summary>
        /// The noise radius
        /// </summary>
        public float NoiseRadius = 1.8f;
        /// <summary>
        /// The durability loss
        /// </summary>
        public float DurabilityLoss = 0f;
        /// <summary>
        /// The weapon
        /// </summary>
        public ItemStack Weapon;
        /// <summary>
        /// The definition
        /// </summary>
        public ItemDefinition Definition;
        /// <summary>
        /// Gets the value of the is fists
        /// </summary>
        public bool IsFists => Weapon == null || Definition == null;
    }

    /// <summary>
    /// The combat system class
    /// </summary>
    public static class CombatSystem
    {
        /// <summary>
        /// Gets the melee profile using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The melee profile</returns>
        public static MeleeProfile GetMeleeProfile(CharacterState c)
        {
            ItemStack weapon = c?.Equipment?.Weapon;
            ItemDefinition def = weapon == null ? null : ItemDatabase.Get(weapon.ItemId);
            if (def == null || !def.IsMeleeWeapon)
            {
                return new MeleeProfile();
            }
            return new MeleeProfile
            {
                Name = def.Name, Damage = def.MeleeDamage, RangeTiles = def.MeleeRange, Speed = def.MeleeSpeed,
                StaminaCost = def.MeleeStaminaCost, HitChance = def.MeleeHitChance, Knockdown = def.Knockdown,
                NoiseRadius = Math.Max(1.8f, def.NoiseRadius), DurabilityLoss = 0.014f, Weapon = weapon, Definition = def
            };
        }

        /// <summary>
        /// Ises the firearm equipped using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The bool</returns>
        public static bool IsFirearmEquipped(CharacterState c)
        {
            ItemStack weapon = c?.Equipment?.Weapon;
            ItemDefinition def = weapon == null ? null : ItemDatabase.Get(weapon.ItemId);
            return def != null && def.IsFirearm;
        }

        /// <summary>Performs the currently equipped attack toward a world-space aim point.</summary>
        public static bool Attack(WorldState world, CharacterState c, float aimX, float aimY, List<GameEvent> events = null)
        {
            if (world == null || c == null || c.IsDead || c.IsInVehicle) return false;
            if (c.AttackCooldown > 0f) return false;
            if (c.Survival.Stamina <= 1.0f)
            {
                events?.Add(new GameEvent { Type = GameEventType.Warning, Message = "Too exhausted to attack.", X = c.X, Y = c.Y });
                return false;
            }
            ItemStack weapon = c.Equipment.Weapon;
            ItemDefinition def = weapon == null ? null : ItemDatabase.Get(weapon.ItemId);
            if (def != null && def.IsFirearm) return Fire(world, c, aimX, aimY, weapon, def, events);
            return MeleeAttack(world, c, aimX, aimY, events);
        }

        /// <summary>
        /// Melees the attack using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="aimX">The aim</param>
        /// <param name="aimY">The aim</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool MeleeAttack(WorldState world, CharacterState c, float aimX, float aimY, List<GameEvent> events = null)
        {
            if (world == null || c == null || c.IsDead) return false;
            MeleeProfile profile = GetMeleeProfile(c);
            float ts = ProjectZConstants.TileSize;
            float dx = aimX - c.X, dy = aimY - c.Y;
            float aimLen = (float)Math.Sqrt(dx * dx + dy * dy);
            if (aimLen < 0.01f) { dx = c.FacingX; dy = c.FacingY; aimLen = 1f; }
            dx /= aimLen; dy /= aimLen;
            c.FacingX = dx; c.FacingY = dy;
            int meleeLevel = c.Skills.Level(SkillType.Melee);
            float cooldown = 1f / Math.Max(0.35f, profile.Speed * (1f + meleeLevel * 0.018f));
            c.AttackCooldown = cooldown;
            c.Animation = "attack"; c.AnimTime = 0f;
            SurvivalSystem.RecordExertion(c, profile.StaminaCost, 2.5f);
            SurvivalSystem.AddFear(c, 1.0f);

            Zombie target = null;
            float best = float.MaxValue;
            for (int i = 0; i < world.Zombies.Count; i++)
            {
                Zombie z = world.Zombies[i];
                if (z.IsDead) continue;
                float zx = z.X - c.X, zy = z.Y - c.Y;
                float dist = (float)Math.Sqrt(zx * zx + zy * zy);
                float reach = profile.RangeTiles * ts + z.Radius * ts;
                if (dist > reach) continue;
                if (dist > ts * 0.45f)
                {
                    float dot = (zx * dx + zy * dy) / dist;
                    if (dot < 0.12f) continue;
                }
                if (dist < best) { best = dist; target = z; }
            }
            if (target == null)
            {
                ApplyWeaponWear(c, profile, 0.35f, events);
                SkillSystem.GainXp(c, SkillType.Melee, 4f);
                return false;
            }
            float hitChance = profile.HitChance * SurvivalSystem.GetAccuracyModifier(c) * (1f + meleeLevel * 0.04f);
            if (c.HasTrait(TraitType.Strong)) hitChance += 0.04f;
            if (c.HasTrait(TraitType.Weak)) hitChance -= 0.04f;
            if (c.HasTrait(TraitType.Clumsy)) hitChance -= 0.04f;
            if (target.State == ZombieState.Fallen || target.IsCrawling) hitChance += 0.10f;
            hitChance = Math.Max(0.15f, Math.Min(0.98f, hitChance));
            float damage = profile.Damage;
            damage *= 1f + meleeLevel * 0.04f + c.Skills.Level(SkillType.Strength) * 0.025f;
            if (c.HasTrait(TraitType.Strong)) damage *= 1.10f;
            if (c.HasTrait(TraitType.Weak)) damage *= 0.85f;
            damage *= 1f - Math.Min(0.25f, c.Survival.Fatigue / 100f * 0.12f + c.Survival.Pain / 100f * 0.12f);
            if (c.IsSneaking) damage *= 1.12f;
            ApplyWeaponWear(c, profile, 1f, events);
            if (!world.Rng.Chance(hitChance))
            {
                AlertZombieToAttacker(world, target, c);
                ZombieSystem.EmitNoise(world, c.X, c.Y, profile.NoiseRadius, 0.35f, NoiseType.Melee, 0.2f);
                events?.Add(new GameEvent { Type = GameEventType.Combat, Message = profile.Name + " missed " + EnumNames.ZombieTypeName(target.Type) + " zombie", X = target.X, Y = target.Y, Success = false });
                SkillSystem.GainXp(c, SkillType.Melee, 5f);
                return false;
            }
            HitZone zone = RollHitZone(world, target, false);
            bool hit = ApplyZombieDamage(world, target, damage, zone, c, profile.Definition, false, profile.Knockdown, events);
            ZombieSystem.EmitNoise(world, c.X, c.Y, profile.NoiseRadius, 0.55f, NoiseType.Melee, 0.22f);
            SkillSystem.GainXp(c, SkillType.Melee, 15f);
            SkillSystem.GainXp(c, SkillType.Strength, 4f);
            SkillSystem.GainXp(c, SkillType.Endurance, 2f);
            return hit || !target.IsDead;
        }

        /// <summary>
        /// Applies the weapon wear using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="profile">The profile</param>
        /// <param name="multiplier">The multiplier</param>
        /// <param name="events">The events</param>
        private static void ApplyWeaponWear(CharacterState c, MeleeProfile profile, float multiplier, List<GameEvent> events)
        {
            if (profile.Weapon == null || profile.Definition == null) return;
            profile.Weapon.Condition = Math.Max(0f, profile.Weapon.Condition - profile.DurabilityLoss * multiplier);
            if (profile.Weapon.Condition <= 0f)
            {
                c.Equipment.Weapon = null;
                events?.Add(new GameEvent { Type = GameEventType.Warning, Message = profile.Definition.Name + " broke!", X = c.X, Y = c.Y });
            }
        }

        /// <summary>
        /// Reloads the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool Reload(WorldState world, CharacterState c, List<GameEvent> events = null)
        {
            if (world == null || c == null || c.IsDead) return false;
            ItemStack weapon = c.Equipment.Weapon;
            ItemDefinition def = weapon == null ? null : ItemDatabase.Get(weapon.ItemId);
            if (def == null || !def.IsFirearm || def.MagazineSize <= 0) return false;
            if (weapon.AmmoInMag >= def.MagazineSize) return false;
            int need = def.MagazineSize - weapon.AmmoInMag;
            int available = InventorySystem.CountItem(c.Inventory, def.AmmoId);
            if (available <= 0) { events?.Add(new GameEvent { Type = GameEventType.Warning, Message = "No " + (ItemDatabase.Get(def.AmmoId)?.Name ?? "ammunition") + " to reload.", X = c.X, Y = c.Y }); return false; }
            int load = Math.Min(need, available);
            InventorySystem.RemoveItem(c.Inventory, def.AmmoId, load);
            weapon.AmmoInMag += load;
            c.AttackCooldown = Math.Max(c.AttackCooldown, def.FirearmReloadTime * Math.Max(0.65f, 1f - c.Skills.Level(SkillType.Firearms) * 0.03f));
            c.Animation = "reload"; c.AnimTime = 0f;
            SkillSystem.GainXp(c, SkillType.Firearms, 8f);
            events?.Add(new GameEvent { Type = GameEventType.Info, Message = "Reloaded " + def.Name + " (" + weapon.AmmoInMag + "/" + def.MagazineSize + ")", X = c.X, Y = c.Y, Success = true });
            return true;
        }

        /// <summary>
        /// Fires the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="aimX">The aim</param>
        /// <param name="aimY">The aim</param>
        /// <param name="weapon">The weapon</param>
        /// <param name="def">The def</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool Fire(WorldState world, CharacterState c, float aimX, float aimY, ItemStack weapon, ItemDefinition def, List<GameEvent> events = null)
        {
            float ts = ProjectZConstants.TileSize;
            if (weapon == null || def == null || !def.IsFirearm) return false;
            if (weapon.AmmoInMag <= 0)
            {
                events?.Add(new GameEvent { Type = GameEventType.Warning, Message = def.Name + " is empty - press R to reload.", X = c.X, Y = c.Y, Success = false });
                return false;
            }
            float dx = aimX - c.X, dy = aimY - c.Y;
            float aimLen = (float)Math.Sqrt(dx * dx + dy * dy);
            if (aimLen < 0.01f) { dx = c.FacingX; dy = c.FacingY; aimLen = 1f; }
            dx /= aimLen; dy /= aimLen;
            c.FacingX = dx; c.FacingY = dy;
            int firearms = c.Skills.Level(SkillType.Firearms);
            float spreadDegrees = def.FirearmSpread / Math.Max(0.35f, SurvivalSystem.GetAccuracyModifier(c));
            spreadDegrees *= 1f - Math.Min(0.4f, firearms * 0.04f);
            if (c.HasTrait(TraitType.Anxious) && c.Survival.Fear > 40f) spreadDegrees *= 1.2f;
            spreadDegrees = Math.Max(0.25f, Math.Min(28f, spreadDegrees));
            float baseAngle = (float)Math.Atan2(dy, dx);
            float maxRangePx = def.FirearmRange * ts;
            int hits = 0;
            bool anyKill = false;
            for (int pellet = 0; pellet < Math.Max(1, def.Pellets); pellet++)
            {
                float angle = baseAngle + world.Rng.Range(-spreadDegrees, spreadDegrees) * (float)(Math.PI / 180.0);
                float rx = (float)Math.Cos(angle), ry = (float)Math.Sin(angle);
                Zombie bestZombie = null;
                float bestT = maxRangePx;
                for (int i = 0; i < world.Zombies.Count; i++)
                {
                    Zombie z = world.Zombies[i];
                    if (z.IsDead) continue;
                    float zx = z.X - c.X, zy = z.Y - c.Y;
                    float t = zx * rx + zy * ry;
                    if (t <= 0f || t > maxRangePx) continue;
                    float perp = Math.Abs(zx * ry - zy * rx);
                    float hitRadius = z.Radius * ts * (z.IsCrawling ? 1.1f : 1.2f);
                    if (perp > hitRadius) continue;
                    if (t >= bestT) continue;
                    if (!GridNavigation.HasLineOfSight(world, c.X, c.Y, c.X + rx * t, c.Y + ry * t)) continue;
                    bestT = t; bestZombie = z;
                }
                if (bestZombie == null) continue;
                float damage = def.FirearmDamage * (1f + firearms * 0.025f);
                if (bestT > maxRangePx * 0.78f) damage *= 0.78f;
                if (c.HasTrait(TraitType.Strong)) damage *= 1.03f;
                if (c.HasTrait(TraitType.Weak)) damage *= 0.95f;
                HitZone zone = RollHitZone(world, bestZombie, true);
                bool wasKilled = ApplyZombieDamage(world, bestZombie, damage, zone, c, def, true, 0.35f, events);
                hits++;
                anyKill |= bestZombie.IsDead;
            }
            weapon.AmmoInMag = Math.Max(0, weapon.AmmoInMag - 1);
            weapon.Condition = Math.Max(0f, weapon.Condition - 0.0075f);
            c.AttackCooldown = 0.36f;
            c.Animation = "attack"; c.AnimTime = 0f;
            SurvivalSystem.RecordExertion(c, 2f, 1.5f);
            SurvivalSystem.AddFear(c, 3f);
            SurvivalSystem.AddStress(c, 1.5f);
            ZombieSystem.EmitNoise(world, c.X, c.Y, def.FirearmNoise, 1.0f, NoiseType.Gunshot, 0.4f);
            SkillSystem.GainXp(c, SkillType.Firearms, 10f + hits * 3f);
            if (weapon.Condition <= 0f)
            {
                c.Equipment.Weapon = null;
                events?.Add(new GameEvent { Type = GameEventType.Warning, Message = def.Name + " jammed and broke!", X = c.X, Y = c.Y });
            }
            events?.Add(new GameEvent
            {
                Type = GameEventType.Combat, Message = def.Name + " fired" + (hits > 0 ? " - " + hits + " hit" + (hits == 1 ? string.Empty : "s") : " - miss"), X = c.X, Y = c.Y, Radius = def.FirearmNoise, Success = hits > 0, Value = hits
            });
            if (anyKill) events?.Add(new GameEvent { Type = GameEventType.ZombieKilled, Message = "Zombie down", X = c.X, Y = c.Y, Success = true });
            return hits > 0;
        }

        /// <summary>
        /// Rolls the hit zone using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="firearm">The firearm</param>
        /// <returns>The hit zone</returns>
        public static HitZone RollHitZone(WorldState world, Zombie z, bool firearm)
        {
            double r = world.Rng.NextDouble();
            if (z.IsCrawling) return r < 0.28 ? HitZone.Head : r < 0.78 ? HitZone.Torso : HitZone.Arm;
            if (z.Type == ZombieType.Brute)
            {
                if (firearm) return r < 0.08 ? HitZone.Head : r < 0.70 ? HitZone.Torso : r < 0.86 ? HitZone.Arm : HitZone.Leg;
                return r < 0.06 ? HitZone.Head : r < 0.68 ? HitZone.Torso : r < 0.86 ? HitZone.Arm : HitZone.Leg;
            }
            if (firearm)
                return r < 0.12 ? HitZone.Head : r < 0.64 ? HitZone.Torso : r < 0.83 ? HitZone.Arm : HitZone.Leg;
            return r < 0.16 ? HitZone.Head : r < 0.64 ? HitZone.Torso : r < 0.82 ? HitZone.Arm : HitZone.Leg;
        }

        /// <summary>
        /// Applies the zombie damage using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="damage">The damage</param>
        /// <param name="zone">The zone</param>
        /// <param name="attacker">The attacker</param>
        /// <param name="weapon">The weapon</param>
        /// <param name="firearm">The firearm</param>
        /// <param name="knockdownChance">The knockdown chance</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool ApplyZombieDamage(WorldState world, Zombie z, float damage, HitZone zone, CharacterState attacker, ItemDefinition weapon, bool firearm, float knockdownChance, List<GameEvent> events = null)
        {
            if (world == null || z == null || z.IsDead || damage <= 0f) return false;
            AlertZombieToAttacker(world, z, attacker);
            bool lethal = false;
            if (zone == HitZone.Head)
            {
                z.HeadHp -= damage;
                damage *= firearm ? 1.35f : 1.50f;
                if (z.HeadHp <= 0f || damage >= z.Health * 1.15f) lethal = true;
            }
            else if (zone == HitZone.Arm)
            {
                damage *= 0.68f;
                z.ArmsHp -= damage * 0.9f;
                if (z.ArmsHp <= 0f && !z.ArmsCrippled)
                {
                    z.ArmsCrippled = true;
                    z.Damage *= 0.72f;
                    events?.Add(new GameEvent { Type = GameEventType.Combat, Message = "Zombie's arm is crippled", X = z.X, Y = z.Y, Success = true });
                }
            }
            else if (zone == HitZone.Leg)
            {
                damage *= 0.72f;
                z.LegsHp -= damage * 0.9f;
                if (z.LegsHp <= 0f && !z.LegsCrippled)
                {
                    z.LegsCrippled = true;
                    events?.Add(new GameEvent { Type = GameEventType.Combat, Message = "Zombie's leg gives way", X = z.X, Y = z.Y, Success = true });
                }
            }
            else damage *= 1f;
            z.Health -= damage;
            if (lethal || z.Health <= 0f)
            {
                KillZombie(world, z, events);
                return true;
            }
            if (z.LegsCrippled && z.State != ZombieState.Fallen) ZombieSystem.KnockDown(z, firearm ? 2.0f : 1.7f);
            else if (knockdownChance > 0f && world.Rng.Chance(Math.Min(0.92f, knockdownChance)))
                ZombieSystem.KnockDown(z, 1.1f + world.Rng.NextFloat() * 0.5f);
            else if (damage > 22f && world.Rng.Chance(0.3f))
                ZombieSystem.TriggerStagger(z, 0.36f);
            z.SearchAngle = 0f;
            events?.Add(new GameEvent
            {
                Type = GameEventType.Combat,
                Message = (weapon?.Name ?? "Attack") + " hit " + zone + " for " + damage.ToString("0") + " damage",
                X = z.X, Y = z.Y, Value = (int)damage, Data = zone.ToString(), Success = true
            });
            return false;
        }

        /// <summary>
        /// Alerts the zombie to attacker using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="attacker">The attacker</param>
        private static void AlertZombieToAttacker(WorldState world, Zombie z, CharacterState attacker)
        {
            if (z == null || z.IsDead || attacker == null) return;
            int survivorId = -1;
            if (attacker == world.Player) survivorId = 0;
            else
            {
                for (int i = 0; i < world.Survivors.Count; i++)
                    if (world.Survivors[i].Character == attacker) { survivorId = world.Survivors[i].Id; break; }
            }
            if (survivorId < 0) return;
            z.HasTarget = true; z.TargetSurvivorId = survivorId; z.LastKnownX = attacker.X; z.LastKnownY = attacker.Y;
            z.MemoryTimer = z.MemoryDuration;
            if (z.State != ZombieState.Fallen && z.State != ZombieState.Stagger && z.State != ZombieState.Dead)
            {
                if (z.State != ZombieState.Chase && z.State != ZombieState.Attack) { z.State = ZombieState.Alert; z.StateTimer = 0f; }
            }
            z.PathRefreshTimer = 0f;
        }

        /// <summary>
        /// Kills the zombie using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        /// <param name="events">The events</param>
        public static void KillZombie(WorldState world, Zombie z, List<GameEvent> events = null)
        {
            if (world == null || z == null || z.IsDead) return;
            z.State = ZombieState.Dead;
            z.Health = 0f;
            z.Path.Clear();
            z.HasTarget = false;
            z.TargetSurvivorId = -1;
            world.Corpses.Add(new Corpse { X = z.X, Y = z.Y, ZombieType = z.Type, AgeHours = 0f, Name = EnumNames.ZombieTypeName(z.Type) });
            world.TotalZombiesKilled++;
            DropZombieLoot(world, z);
            events?.Add(new GameEvent { Type = GameEventType.ZombieKilled, Message = EnumNames.ZombieTypeName(z.Type) + " zombie killed", X = z.X, Y = z.Y, Success = true, Value = 1 });
            // A violent death is noisy enough to draw nearby infected.
            ZombieSystem.EmitNoise(world, z.X, z.Y, 3.2f, 0.45f, NoiseType.Melee, 0.2f);
        }

        /// <summary>
        /// Drops the zombie loot using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="z">The </param>
        private static void DropZombieLoot(WorldState world, Zombie z)
        {
            void Drop(string itemId, int qty)
            {
                ItemStack stack = InventorySystem.MakeStack(itemId, qty);
                if (stack == null) return;
                world.GroundItems.Add(new GroundItem { Id = world.NextId(), X = z.X + world.Rng.Range(-10f, 10f), Y = z.Y + world.Rng.Range(-10f, 10f), Stack = stack });
            }
            if (world.Rng.Chance(0.20f)) Drop("bandage", 1);
            if (world.Rng.Chance(0.14f)) Drop("cloth", 1);
            if (world.Rng.Chance(0.07f)) Drop("painkillers", 1);
            if (world.Rng.Chance(0.06f)) Drop("ammo_9mm", world.Rng.NextInt(1, 5));
            if (world.Rng.Chance(0.05f)) Drop("canned_beans", 1);
            if (world.Rng.Chance(0.04f)) Drop("duct_tape", 1);
            if (z.Type == ZombieType.RecentlyInfected && world.Rng.Chance(0.20f)) Drop("battery", 1);
        }

        /// <summary>
        /// Pushes the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="aimX">The aim</param>
        /// <param name="aimY">The aim</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool Push(WorldState world, CharacterState c, float aimX, float aimY, List<GameEvent> events = null)
        {
            if (world == null || c == null || c.IsDead || c.IsInVehicle || c.AttackCooldown > 0f) return false;
            if (c.Survival.Stamina < 6f) { events?.Add(new GameEvent { Type = GameEventType.Warning, Message = "Too exhausted to push.", X = c.X, Y = c.Y }); return false; }
            float ts = ProjectZConstants.TileSize;
            float dx = aimX - c.X, dy = aimY - c.Y;
            float aimLen = (float)Math.Sqrt(dx * dx + dy * dy);
            if (aimLen < 0.01f) { dx = c.FacingX; dy = c.FacingY; aimLen = 1f; }
            dx /= aimLen; dy /= aimLen;
            Zombie target = null; float best = float.MaxValue;
            for (int i = 0; i < world.Zombies.Count; i++)
            {
                Zombie z = world.Zombies[i];
                if (z.IsDead) continue;
                float zx = z.X - c.X, zy = z.Y - c.Y;
                float dist = (float)Math.Sqrt(zx * zx + zy * zy);
                if (dist > (1.45f + z.Radius) * ts) continue;
                if (dist > ts * 0.4f && (zx * dx + zy * dy) / dist < 0.1f) continue;
                if (dist < best) { best = dist; target = z; }
            }
            if (target == null) return false;
            c.AttackCooldown = 0.55f;
            c.Animation = "push"; c.AnimTime = 0f;
            SurvivalSystem.RecordExertion(c, 7f, 3f);
            SurvivalSystem.AddFear(c, 1f);
            float chance = 0.55f + c.Skills.Level(SkillType.Strength) * 0.035f + (c.HasTrait(TraitType.Strong) ? 0.12f : 0f) - (c.HasTrait(TraitType.Weak) ? 0.10f : 0f);
            chance *= 1f - InventorySystem.CarryPenalty(c) * 0.5f;
            chance = Math.Max(0.2f, Math.Min(0.95f, chance));
            AlertZombieToAttacker(world, target, c);
            if (world.Rng.Chance(chance) && target.State != ZombieState.Fallen)
            {
                ZombieSystem.KnockDown(target, 1.2f + world.Rng.NextFloat() * 0.5f);
                events?.Add(new GameEvent { Type = GameEventType.Combat, Message = "Pushed zombie to the ground", X = target.X, Y = target.Y, Success = true });
                SkillSystem.GainXp(c, SkillType.Strength, 6f);
                SkillSystem.GainXp(c, SkillType.Melee, 3f);
            }
            else
            {
                ZombieSystem.TriggerStagger(target, 0.3f);
                events?.Add(new GameEvent { Type = GameEventType.Combat, Message = "Push staggered the zombie", X = target.X, Y = target.Y, Success = true });
            }
            ZombieSystem.EmitNoise(world, c.X, c.Y, 2.5f, 0.4f, NoiseType.Melee, 0.18f);
            return true;
        }

        /// <summary>
        /// Executes the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="aimX">The aim</param>
        /// <param name="aimY">The aim</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool Execute(WorldState world, CharacterState c, float aimX, float aimY, List<GameEvent> events = null)
        {
            if (world == null || c == null || c.IsDead || c.IsInVehicle || c.AttackCooldown > 0f) return false;
            float ts = ProjectZConstants.TileSize;
            Zombie target = null; float best = float.MaxValue;
            for (int i = 0; i < world.Zombies.Count; i++)
            {
                Zombie z = world.Zombies[i];
                if (z.IsDead) continue;
                bool downed = z.State == ZombieState.Fallen || z.IsCrawling || z.State == ZombieState.Stagger;
                if (!downed) continue;
                float dist = GridNavigation.DistanceTiles(c.X, c.Y, z.X, z.Y);
                if (dist > (1.35f + z.Radius) * ts) continue;
                if (dist < best) { best = dist; target = z; }
            }
            if (target == null) return false;
            if (c.Survival.Stamina < 5f) return false;
            c.AttackCooldown = 0.75f;
            c.Animation = "attack"; c.AnimTime = 0f;
            SurvivalSystem.RecordExertion(c, 8f, 3f);
            float angle = (float)Math.Atan2(target.Y - c.Y, target.X - c.X);
            c.FacingX = (float)Math.Cos(angle); c.FacingY = (float)Math.Sin(angle);
            KillZombie(world, target, events);
            SkillSystem.GainXp(c, SkillType.Melee, 12f);
            SkillSystem.GainXp(c, SkillType.Strength, 3f);
            events?.Add(new GameEvent { Type = GameEventType.Combat, Message = "Executed downed zombie", X = target.X, Y = target.Y, Success = true });
            return true;
        }

        /// <summary>Applies damage to a barricade, door, window, fence or player-built wall. Returns true when structure health changed.</summary>
        public static bool DamageTile(WorldState world, int tileX, int tileY, float damage, Zombie attacker, List<GameEvent> events)
        {
            if (world == null || damage <= 0f) return false;
            Tile tile = world.TileAt(tileX, tileY);
            if (tile == null) return false;
            float ts = ProjectZConstants.TileSize;
            float cx = (tileX + 0.5f) * ts, cy = (tileY + 0.5f) * ts;
            bool hit = false;
            if (tile.HasBarricade)
            {
                tile.BarricadeHp = Math.Max(0f, tile.BarricadeHp - damage);
                hit = true;
                if (tile.BarricadeHp <= 0f)
                {
                    tile.BarricadeHp = 0f; tile.MaxBarricadeHp = 0f;
                    ConstructionSystem.RemoveRecord(world, tileX, tileY, ConstructionType.Barricade);
                    events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "Barricade destroyed", X = cx, Y = cy, Success = true });
                    ZombieSystem.EmitNoise(world, cx, cy, 7f, 0.7f, NoiseType.WindowBreak, 0.3f);
                }
                else ZombieSystem.EmitNoise(world, cx, cy, 3.2f, 0.35f, NoiseType.Door, 0.2f);
                return hit;
            }
            switch (tile.Kind)
            {
                case TileKind.Door:
                    if (tile.Open) return false;
                    if (tile.MaxStructureHp <= 0f) return false;
                    tile.StructureHp = Math.Max(0f, tile.StructureHp - damage);
                    hit = true;
                    if (tile.StructureHp <= 0f)
                    {
                        tile.Kind = TileKind.Rubble; tile.Open = true; tile.Locked = false; tile.StructureHp = 0f; tile.MaxStructureHp = 0f;
                        ConstructionSystem.RemoveRecord(world, tileX, tileY, null);
                        events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "Door smashed open", X = cx, Y = cy, Success = true });
                        ZombieSystem.EmitNoise(world, cx, cy, 8.5f, 0.8f, NoiseType.Door, 0.3f);
                    }
                    else ZombieSystem.EmitNoise(world, cx, cy, 3.2f, 0.35f, NoiseType.Door, 0.2f);
                    break;
                case TileKind.Window:
                    if (tile.Broken || tile.MaxStructureHp <= 0f) return false;
                    tile.StructureHp = Math.Max(0f, tile.StructureHp - damage);
                    hit = true;
                    if (tile.StructureHp <= 0f)
                    {
                        tile.Broken = true; tile.StructureHp = 0f;
                        ConstructionSystem.RemoveRecord(world, tileX, tileY, ConstructionType.Window);
                        events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "Window shattered", X = cx, Y = cy, Success = true });
                        ZombieSystem.EmitNoise(world, cx, cy, 10f, 0.9f, NoiseType.WindowBreak, 0.3f);
                    }
                    break;
                case TileKind.Fence:
                case TileKind.Wall:
                    if (tile.Kind == TileKind.Wall && !tile.PlayerBuilt) return false;
                    if (tile.MaxStructureHp <= 0f) return false;
                    tile.StructureHp = Math.Max(0f, tile.StructureHp - damage);
                    hit = true;
                    if (tile.StructureHp <= 0f)
                    {
                        tile.Kind = TileKind.Rubble; tile.StructureHp = 0f; tile.MaxStructureHp = 0f; tile.PlayerBuilt = false;
                        ConstructionSystem.RemoveRecord(world, tileX, tileY, null);
                        events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "Barrier broken", X = cx, Y = cy, Success = true });
                        ZombieSystem.EmitNoise(world, cx, cy, 8f, 0.75f, NoiseType.Melee, 0.3f);
                    }
                    break;
                case TileKind.Furniture:
                    if (tile.Prop == PropKind.Crate || tile.Prop == PropKind.Table || tile.Prop == PropKind.Chair)
                    {
                        tile.Kind = TileKind.Rubble; tile.Prop = PropKind.None; tile.MaxStructureHp = 0f; tile.StructureHp = 0f;
                        events?.Add(new GameEvent { Type = GameEventType.WorldEvent, Message = "Furniture smashed", X = cx, Y = cy, Success = true });
                        hit = true;
                        ZombieSystem.EmitNoise(world, cx, cy, 6f, 0.6f, NoiseType.WindowBreak, 0.25f);
                    }
                    break;
            }
            return hit;
        }
    }
}
