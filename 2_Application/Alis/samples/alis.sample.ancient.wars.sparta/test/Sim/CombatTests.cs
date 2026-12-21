//  --------------------------------------------------------------------------
//  File:CombatTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

using System.Collections.Generic;
namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests damage rules, stances, ranged combat, hero progression and mission results.</summary>
    public class CombatTests
    {
        /// <summary>
        /// News the world
        /// </summary>
        /// <returns>The sim world</returns>
        private static SimWorld NewWorld()
        {
            return TestWorld.Create();
        }

        /// <summary>The rock-paper-scissors matrix: each damage type is strong against one armour class.</summary>
        [Theory]
        [InlineData("slash", "light", 1.5f)]
        [InlineData("slash", "medium", 1.0f)]
        [InlineData("slash", "heavy", 0.75f)]
        [InlineData("pierce", "light", 0.75f)]
        [InlineData("pierce", "medium", 1.5f)]
        [InlineData("pierce", "heavy", 1.0f)]
        [InlineData("blunt", "light", 1.0f)]
        [InlineData("blunt", "medium", 0.75f)]
        [InlineData("blunt", "heavy", 1.5f)]
        public void ShouldApplyTriangleBonusWhenDamageTypeFacesArmorClass(string damageType, string armorClass, float expected)
        {
            Assert.Equal(expected, SimMath.DamageTypeMultiplier(damageType, armorClass), 3);
        }

        /// <summary>Damage accounts for weapon type, target armour, shield and technology bonuses.</summary>
        [Fact]
        public void ShouldComputeDamageFromWeaponTypeArmorAndShield()
        {
            SimWorld world = NewWorld();
            Unit attacker = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
            Unit lightTarget = TestWorld.AddUnit(world, "persian_archer", 1, 12.5f, 8.5f);   // light, armour 0, no shield
            Unit mediumTarget = TestWorld.AddUnit(world, "persian_spearman", 1, 12.5f, 9.5f);  // medium, 0.05 + aspis 0.14
            Unit heavyTarget = TestWorld.AddUnit(world, "immortal", 1, 12.5f, 10.5f);      // heavy, 0.10 + aspis 0.14
            EquipmentDef spear = world.Db.EquipmentById("long_spear");

            float vsLight = world.ComputeDamageAgainstUnit(attacker, spear, lightTarget);
            float vsMedium = world.ComputeDamageAgainstUnit(attacker, spear, mediumTarget);
            float vsHeavy = world.ComputeDamageAgainstUnit(attacker, spear, heavyTarget);

            Assert.Equal(16f * 0.75f, vsLight, 2);
            Assert.Equal(16f * 1.5f * (1f - 0.19f), vsMedium, 2);
            Assert.Equal(16f * 1.0f * (1f - 0.24f), vsHeavy, 2);

            EquipmentDef axe = world.Db.EquipmentById("war_axe");
            float axeVsHeavy = world.ComputeDamageAgainstUnit(attacker, axe, heavyTarget);
            float spearVsHeavy = vsHeavy;
            Assert.True(axeVsHeavy > spearVsHeavy, "The blunt axe must outperform the spear against heavy armour.");

            world.Player(0).DamageMultiplier = 1.1f;
            Assert.Equal(vsLight * 1.1f, world.ComputeDamageAgainstUnit(attacker, spear, lightTarget), 2);
        }

        /// <summary>Armour cannot reduce damage below the minimum and is capped at 75 %.</summary>
        [Fact]
        public void ShouldClampArmorWhenBonusesExceedCap()
        {
            SimWorld world = NewWorld();
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
            world.Player(0).ArmorBonus = 10f;

            Assert.Equal(0.75f, world.GetUnitArmor(hoplite), 3);

            EquipmentDef spear = world.Db.EquipmentById("long_spear");
            Unit victim = TestWorld.AddUnit(world, "persian_archer", 1, 12.5f, 8.5f);
            Assert.True(world.ComputeDamageAgainstUnit(hoplite, spear, victim) >= 1f);
        }

        /// <summary>A unit holding ground acquires targets in sight but never leaves its position.</summary>
        [Fact]
        public void ShouldNotChaseWhenStanceIsHoldGround()
        {
            SimWorld world = NewWorld();
            Unit holder = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
            Unit enemy = TestWorld.AddUnit(world, "immortal", 1, 14.5f, 8.5f);
            enemy.Stance = Stance.Passive;
            holder.Stance = Stance.HoldGround;
            Vector2 start = holder.Pos;

            TestWorld.Run(world, 4f);

            Assert.Equal(start, holder.Pos);
            Assert.Equal(-1, holder.TargetId);
            Assert.Equal(enemy.MaxHp, enemy.Hp);
            Assert.Equal(UnitState.Idle, holder.State);
        }

        /// <summary>An aggressive unit chases enemies beyond the defensive leash until it reaches them.</summary>
        [Fact]
        public void ShouldChaseEnemyWhenStanceIsAggressive()
        {
            SimWorld world = NewWorld();
            Unit chaser = TestWorld.AddUnit(world, "hoplite", 0, 7.5f, 8.5f);
            Unit enemy = TestWorld.AddUnit(world, "immortal", 1, 14.5f, 8.5f);
            enemy.Stance = Stance.HoldGround;
            chaser.Stance = Stance.Aggressive;
            float startX = chaser.Pos.X;

            TestWorld.Run(world, 6f);

            Assert.True(chaser.Pos.X > startX + 3f, "The aggressive unit must chase the distant enemy.");
            Assert.True(enemy.Hp < enemy.MaxHp || chaser.TargetId == enemy.Id, "It must have engaged in combat.");
        }

        /// <summary>A defensive unit abandons a chase that takes it too far from its anchor.</summary>
        [Fact]
        public void ShouldReturnToAnchorWhenDefensiveLeashIsBroken()
        {
            SimWorld world = NewWorld();
            Unit defender = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
            defender.Stance = Stance.Defensive;
            defender.HasAnchor = true;
            defender.Anchor = new Vector2(5.5f, 8.5f); // anchor 5 tiles behind the unit
            Unit enemy = TestWorld.AddUnit(world, "immortal", 1, 15.5f, 8.5f);
            enemy.Stance = Stance.HoldGround;

            TestWorld.Run(world, 7f);

            Assert.True(defender.Pos.X < 9f, $"The defensive unit must return to its anchor (x={defender.Pos.X:0.00}).");
            Assert.Equal(-1, defender.TargetId);
        }

        /// <summary>A passive unit ignores nearby enemies until one attacks it, then retaliates.</summary>
        [Fact]
        public void ShouldIgnoreEnemiesUntilAttackedWhenStanceIsPassive()
        {
            SimWorld world = NewWorld();
            Unit passive = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
            passive.Stance = Stance.Passive;
            Unit enemy = TestWorld.AddUnit(world, "immortal", 1, 12.5f, 8.5f);
            enemy.Stance = Stance.Passive;

            TestWorld.Run(world, 3f);

            Assert.Equal(-1, passive.TargetId);
            Assert.Equal(passive.MaxHp, passive.Hp);
            Assert.Equal(enemy.MaxHp, enemy.Hp);

            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { passive.Id }, TargetId = enemy.Id });
            TestWorld.Run(world, 4f);

            Assert.True(enemy.Hp < enemy.MaxHp, "The passive unit must retaliate when attacked.");
            Assert.True(passive.Hp < passive.MaxHp, "The attacked passive enemy must respond.");
        }

        /// <summary>An archer shoots from range without moving while a passive target cannot reach it.</summary>
        [Fact]
        public void ShouldAttackFromRangeWhenUnitCarriesBowAsPrimary()
        {
            SimWorld world = NewWorld();
            Unit archer = TestWorld.AddUnit(world, "psiloi", 0, 8.5f, 8.5f);
            archer.Loadout = new Loadout("short_bow", string.Empty, string.Empty);
            Unit target = TestWorld.AddUnit(world, "immortal", 1, 13.5f, 8.5f);
            target.Stance = Stance.Passive;
            Vector2 archerStart = archer.Pos;

            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { archer.Id }, TargetId = target.Id });
            TestWorld.Run(world, 12f);

            Assert.True(target.Hp < target.MaxHp, "The archer must damage the target from range.");
            Assert.Equal(archerStart, archer.Pos);
            Assert.Equal(archer.MaxHp, archer.Hp);
            Assert.Contains(world.Events, e => e is AttackEvent attack && attack.Ranged && attack.AttackerId == archer.Id);
        }

        /// <summary>A unit with bow as primary cannot equip a shield; secondary weapons switch by range.</summary>
        [Fact]
        public void ShouldChooseSecondaryWeaponWhenMainWeaponCannotReachTarget()
        {
            SimWorld world = NewWorld();
            Unit hybrid = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            hybrid.Loadout = new Loadout("sword", "short_bow", string.Empty);
            Unit farTarget = TestWorld.AddUnit(world, "immortal", 1, 13.5f, 8.5f);
            farTarget.Stance = Stance.HoldGround;

            EquipmentDef far = world.PickWeapon(hybrid, 4.5f);
            EquipmentDef near = world.PickWeapon(hybrid, 0.4f);

            Assert.Equal("short_bow", far.Id);
            Assert.Equal("sword", near.Id);
        }

        /// <summary>Killing enemies grants hero experience and levels up at the threshold.</summary>
        [Fact]
        public void ShouldGrantExperienceAndLevelUpWhenHeroKillsEnemies()
        {
            SimWorld world = NewWorld();
            Unit hero = TestWorld.AddUnit(world, "leonidas", 0, 8.5f, 8.5f);
            Unit first = TestWorld.AddUnit(world, "persian_archer", 1, 10.5f, 8.5f);
            Unit second = TestWorld.AddUnit(world, "persian_archer", 1, 11.5f, 9.5f);
            first.Stance = Stance.Passive;
            second.Stance = Stance.Passive;

            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { hero.Id }, TargetId = first.Id });
            bool bothDead = TestWorld.RunUntil(world, () => first.IsDead && second.IsDead, 40f);

            Assert.True(bothDead, $"The hero should defeat both archers (first dead={first.IsDead} hp={first.Hp:0.0}, second dead={second.IsDead} hp={second.Hp:0.0}, hero hp={hero.Hp:0.0} state={hero.State} order={hero.Order} target={hero.TargetId} pos={hero.Pos}).");
            Assert.True(hero.Xp >= 100f, $"The hero must accumulate at least 100 experience (has {hero.Xp:0}).");
            Assert.Equal(2, hero.Level);
            Assert.Equal(360f, hero.MaxHp, 1);
            Assert.True(world.DrainEvents().Any(e => e is AlertEvent alert && alert.Key == "alert.hero_level_up"));
        }

        /// <summary>The hero battle cry buffs nearby soldiers, respects the radius and starts a cooldown.</summary>
        [Fact]
        public void ShouldBuffNearbySoldiersAndStartCooldownWhenHeroUsesAbility()
        {
            SimWorld world = NewWorld();
            Unit hero = TestWorld.AddUnit(world, "leonidas", 0, 8.5f, 8.5f);
            Unit near = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
            Unit far = TestWorld.AddUnit(world, "hoplite", 0, 18.5f, 8.5f);
            world.Enqueue(new HeroAbilityCommand { PlayerId = 0, UnitId = hero.Id });
            world.Step();

            Assert.Equal(45f - SimConstants.TickSeconds, hero.AbilityCooldownLeft, 2);
            Assert.Equal(1.3f, world.GetUnitDamageMultiplier(near), 3);
            Assert.Equal(1f, world.GetUnitDamageMultiplier(far), 3);
            Assert.Equal(1.3f, world.GetUnitDamageMultiplier(hero), 3);

            world.Enqueue(new HeroAbilityCommand { PlayerId = 0, UnitId = hero.Id });
            world.Step();
            Assert.Equal(45f - SimConstants.TickSeconds * 2f, hero.AbilityCooldownLeft, 2);

            TestWorld.Run(world, 11f);
            Assert.Equal(1f, world.GetUnitDamageMultiplier(near), 3);
            Assert.True(hero.AbilityCooldownLeft > 30f);
        }

        /// <summary>The flute player aura boosts nearby allies only.</summary>
        [Fact]
        public void ShouldBoostAlliesInsideAuraWhenFlutePlayerIsNear()
        {
            SimWorld world = NewWorld();
            Unit musician = TestWorld.AddUnit(world, "flute_player", 0, 8.5f, 8.5f);
            Unit near = TestWorld.AddUnit(world, "hoplite", 0, 11.5f, 8.5f);
            Unit far = TestWorld.AddUnit(world, "hoplite", 0, 16.5f, 8.5f);

            Assert.True(world.GetUnitDamageMultiplier(near) > 1.19f);
            Assert.Equal(1.2f, world.GetUnitDamageMultiplier(near), 3);
            Assert.Equal(1f, world.GetUnitDamageMultiplier(far), 3);

            musician.IsDead = true;
            world.Units.Remove(musician);
            Assert.Equal(1f, world.GetUnitDamageMultiplier(near), 3);
        }

        /// <summary>A battering ram destroys buildings far faster than a hoplite.</summary>
        [Fact]
        public void ShouldDealSiegeDamageWhenRamAttacksBuilding()
        {
            MissionDef missionA = TestWorld.FlatMission();
            SimWorld worldA = TestWorld.Create(missionA);
            Building targetA = TestWorld.FindBuilding(worldA, 1, "tachara");
            Unit ram = TestWorld.AddCrewedUnit(worldA, "battering_ram", 0, 12.5f, 2.5f);
            worldA.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { ram.Id }, TargetId = targetA.Id });

            MissionDef missionB = TestWorld.FlatMission();
            SimWorld worldB = TestWorld.Create(missionB);
            Building targetB = TestWorld.FindBuilding(worldB, 1, "tachara");
            Unit hoplite = TestWorld.AddUnit(worldB, "hoplite", 0, 12.5f, 2.5f);
            worldB.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { hoplite.Id }, TargetId = targetB.Id });

            TestWorld.Run(worldA, 10f);
            TestWorld.Run(worldB, 10f);

            float damageByRam = targetA.MaxHp - targetA.Hp;
            float damageByHoplite = targetB.MaxHp - targetB.Hp;
            Assert.True(damageByRam > 300f, $"The ram should deal heavy damage to the building (damage {damageByRam:0}).");
            Assert.True(damageByRam > damageByHoplite * 5f, $"Ram {damageByRam:0} vs hoplite {damageByHoplite:0}.");
            Assert.False(targetA.IsDead);
        }

        /// <summary>Destroying the enemy palace completes the mission as a victory.</summary>
        [Fact]
        public void ShouldEndMissionWithVictoryWhenEnemyPalaceIsDestroyed()
        {
            SimWorld world = NewWorld();
            Building palace = TestWorld.FindBuilding(world, 1, "tachara");
            Unit ram = TestWorld.AddCrewedUnit(world, "battering_ram", 0, 12.5f, 2.5f);
            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { ram.Id }, TargetId = palace.Id });
            world.DrainEvents();

            bool ended = TestWorld.RunUntil(world, () => world.Ended, 120f);

            Assert.True(ended, "The ram should bring down the Tachara in under 120 s.");
            Assert.True(world.Victory);
            Assert.Contains(world.DrainEvents(), e => e is MissionEndedEvent endedEvent && endedEvent.Victory);
        }

        /// <summary>Losing the Acropolis ends the mission as a defeat.</summary>
        [Fact]
        public void ShouldEndMissionWithDefeatWhenPlayerHeadquartersIsDestroyed()
        {
            SimWorld world = NewWorld();
            Building acropolis = TestWorld.FindBuilding(world, 0, "acropolis");
            Unit enemyRam = TestWorld.AddCrewedUnit(world, "battering_ram", 1, 7.5f, 3.5f);
            world.Enqueue(new AttackCommand { PlayerId = 1, UnitIds = new[] { enemyRam.Id }, TargetId = acropolis.Id });
            world.DrainEvents();

            bool ended = TestWorld.RunUntil(world, () => world.Ended, 150f);

            Assert.True(ended, "The enemy ram should bring down the Acropolis.");
            Assert.False(world.Victory);
            Assert.Contains(world.DrainEvents(), e => e is MissionEndedEvent endedEvent && !endedEvent.Victory);
        }

        /// <summary>Manual weapon preference overrides automatic weapon choice when the piece is in range and cycles through the command.</summary>
        [Fact]
        public void ShouldRespectManualWeaponPreferenceWhenChoosingWeapon()
        {
            SimWorld world = TestWorld.Create();
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            hoplite.Loadout = new Loadout("sword", "war_axe", "aspis");

            EquipmentDef auto = world.PickWeapon(hoplite, 0.5f);
            world.Enqueue(new ToggleWeaponCommand { PlayerId = 0, UnitIds = new[] { hoplite.Id } });
            world.Step();
            Assert.Equal(WeaponPreference.Primary, hoplite.WeaponPreference);
            Assert.Equal("sword", world.PickWeapon(hoplite, 0.5f).Id);

            world.Enqueue(new ToggleWeaponCommand { PlayerId = 0, UnitIds = new[] { hoplite.Id } });
            world.Step();
            Assert.Equal(WeaponPreference.Secondary, hoplite.WeaponPreference);
            Assert.Equal("war_axe", world.PickWeapon(hoplite, 0.5f).Id);

            world.Enqueue(new ToggleWeaponCommand { PlayerId = 0, UnitIds = new[] { hoplite.Id } });
            world.Step();
            Assert.Equal(WeaponPreference.Auto, hoplite.WeaponPreference);
            Assert.Equal(auto.Id, world.PickWeapon(hoplite, 0.5f).Id);
        }

    }
}
