//  --------------------------------------------------------------------------
//  File:SimWorldAuraAndStatsTests.cs
//  Alis Sample RTS - aura, weapon selection, loadout and damage stat tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Validates order-independent aura selection, guard shields, weapons and damage multipliers.</summary>
    public class SimWorldAuraAndStatsTests
    {
        /// <summary>The strongest active support aura wins even when a weaker aura has a larger radius and comes first.</summary>
        [Fact]
        public void GetAuraMultiplier_ShouldSelectStrongestAuraIndependentOfUnitOrder()
        {
            GameDatabase db = TestWorld.Database();
            UnitDef weakLarge = db.Unit("flute_player");
            weakLarge.Aura = 5f;
            weakLarge.AuraDamageMultiplier = 1.2f;
            UnitDef strongSmall = db.Unit("mystery");
            strongSmall.Aura = 3f;
            strongSmall.AuraDamageMultiplier = 1.5f;
            SimWorld world = SimWorld.Create(db, TestWorld.FlatMission(), 5UL);

            TestWorld.AddUnit(world, "flute_player", 0, 9.5f, 8.5f);
            TestWorld.AddUnit(world, "mystery", 0, 11.5f, 8.5f);
            Unit ally = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);

            Assert.Equal(1.5f, world.GetAuraMultiplier(ally), 4);

            world.Step();
            Assert.Equal(1.5f, world.GetAuraMultiplier(ally), 4);
            Assert.Equal(1.5f, world.GetUnitDamageMultiplier(ally), 4);

            // Reversing creation order must not change the result.
            SimWorld reversed = SimWorld.Create(db, TestWorld.FlatMission(), 5UL);
            TestWorld.AddUnit(reversed, "mystery", 0, 11.5f, 8.5f);
            TestWorld.AddUnit(reversed, "flute_player", 0, 9.5f, 8.5f);
            Unit reversedAlly = TestWorld.AddUnit(reversed, "hoplite", 0, 10.5f, 8.5f);
            Assert.Equal(1.5f, reversed.GetAuraMultiplier(reversedAlly), 4);
            reversed.Step();
            Assert.Equal(1.5f, reversed.GetUnitDamageMultiplier(reversedAlly), 4);
        }

        /// <summary>Guard shields require a crewed allied machine inside its radius and stack into clamped armour.</summary>
        [Fact]
        public void GuardAura_ShouldRequireCrewedAlliedShieldAndApplyArmorBonus()
        {
            SimWorld world = TestWorld.Create();
            TestWorld.AddCrewedUnit(world, "stationary_shield", 0, 10.5f, 10.5f);
            Unit ally = TestWorld.AddUnit(world, "hoplite", 0, 12.5f, 10.5f);
            ally.Loadout = new Loadout("long_spear", string.Empty, string.Empty);
            Unit farAlly = TestWorld.AddUnit(world, "hoplite", 0, 16.5f, 10.5f);
            farAlly.Loadout = new Loadout("long_spear", string.Empty, string.Empty);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 1, 11.5f, 10.5f);
            enemy.Loadout = new Loadout("long_spear", string.Empty, string.Empty);

            Assert.Equal(0.08f, world.GetGuardAuraArmorBonus(ally), 4);
            Assert.Equal(0f, world.GetGuardAuraArmorBonus(farAlly), 4);
            Assert.Equal(0f, world.GetGuardAuraArmorBonus(enemy), 4);
            Assert.True(world.GetUnitArmor(ally) > world.GetUnitArmor(enemy));
            Assert.InRange(world.GetUnitArmor(ally), 0f, 0.75f);

            world.ApplyStatus(ally, StatusKind.ArmorBreak, 2f, 0.5f, 1);
            Assert.True(world.GetUnitArmor(ally) < world.GetUnitArmor(farAlly));
            Assert.InRange(world.GetUnitArmor(ally), 0f, 0.75f);

            Unit uncrewedShield = TestWorld.AddUnit(world, "stationary_shield", 0, 25.5f, 25.5f);
            Unit nearUncrewed = TestWorld.AddUnit(world, "hoplite", 0, 26.5f, 25.5f);
            Assert.Equal(0f, world.GetGuardAuraArmorBonus(nearUncrewed));
            Assert.False(uncrewedShield.IsActive);
        }

        /// <summary>Weapon choice honors reach, preference and range while the max-range query sees both slots.</summary>
        [Fact]
        public void PickWeapon_ShouldRespectReachPreferenceAndRangeQueries()
        {
            SimWorld world = TestWorld.Create();
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 10.5f);
            hoplite.Loadout = new Loadout("long_spear", "short_bow", "aspis");

            EquipmentDef longSpear = world.Db.EquipmentById("long_spear");
            EquipmentDef shortBow = world.Db.EquipmentById("short_bow");
            Assert.Equal(5.5f, world.GetMaxWeaponRange(hoplite), 3);
            Assert.Same(longSpear, world.PickWeapon(hoplite, 0.8f));
            Assert.Same(longSpear, world.PickWeapon(hoplite, 1.2f));
            Assert.Same(shortBow, world.PickWeapon(hoplite, 4.5f));
            Assert.Same(longSpear, world.PickWeapon(hoplite, 20f));
            Assert.True(world.CanReachWithAnyWeapon(hoplite, 1f));
            Assert.True(world.CanReachWithAnyWeapon(hoplite, 5f));
            Assert.False(world.CanReachWithAnyWeapon(hoplite, 9f));

            hoplite.WeaponPreference = WeaponPreference.Primary;
            Assert.Same(shortBow, world.PickWeapon(hoplite, 4.5f));
            Assert.Same(longSpear, world.PickWeapon(hoplite, 0.8f));
            hoplite.WeaponPreference = WeaponPreference.Secondary;
            Assert.Same(shortBow, world.PickWeapon(hoplite, 4.5f));
            Assert.Same(shortBow, world.PickWeapon(hoplite, 0.8f));

            hoplite.WeaponPreference = WeaponPreference.Auto;
            hoplite.Loadout = new Loadout("long_spear", null, null);
            Assert.Same(longSpear, world.PickWeapon(hoplite, 10f));
            Assert.Equal(longSpear.Range, world.GetMaxWeaponRange(hoplite), 3);
        }

        /// <summary>Ranged/siege tech multipliers and fire-vulnerable building damage apply to the right weapons.</summary>
        [Fact]
        public void DamageMultipliers_ShouldApplyRangedSiegeAndFireRules()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            player.RangedDamageMultiplier = 1.4f;
            player.SiegeDamageMultiplier = 1.3f;
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 5.5f, 5.5f);
            Unit catapult = TestWorld.AddCrewedUnit(world, "catapult", 0, 6.5f, 5.5f);

            EquipmentDef bow = world.Db.EquipmentById("short_bow");
            EquipmentDef spear = world.Db.EquipmentById("long_spear");
            EquipmentDef catapultStone = world.Db.EquipmentById("catapult_stone");
            Assert.Equal(1.4f, world.GetWeaponMultiplier(hoplite, bow), 4);
            Assert.Equal(1f, world.GetWeaponMultiplier(hoplite, spear), 4);
            Assert.Equal(1.4f * 1.3f, world.GetWeaponMultiplier(catapult, catapultStone), 4);
            Assert.Equal(1f, world.GetWeaponMultiplier(null, bow), 4);
            Assert.Equal(1f, world.GetWeaponMultiplier(new Unit { OwnerId = 99 }, bow), 4);

            Building wall = world.SpawnBuilding("wooden_wall", 1, 12, 12, true);
            Unit normalAttacker = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            Unit fireAcolyte = TestWorld.AddUnit(world, "fire_acolyte", 0, 13.5f, 12.5f);
            float normalDamage = world.ComputeDamageAgainstBuilding(normalAttacker, catapultStone, wall);
            float fireDamage = world.ComputeDamageAgainstBuilding(fireAcolyte, catapultStone, wall);
            Assert.True(fireDamage > normalDamage);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 1, 7.5f, 6.5f);
            Assert.True(world.ComputeDamageAgainstUnit(hoplite, spear, enemy) >= 1f);

            player.DamageMultiplier = 1.2f;
            hoplite.BuffDamageUntil = world.Time + 5f;
            hoplite.BuffDamageMultiplier = 1.1f;
            hoplite.AbilityBuffUntil = world.Time + 5f;
            hoplite.AbilityBuffMultiplier = 1.05f;
            Assert.Equal(1.2f * 1.1f * 1.05f, world.GetUnitDamageMultiplier(hoplite), 3);
            hoplite.VeteranLevel = 3;
            Assert.Equal(1.2f * 1.1f * 1.05f * 1.16f, world.GetUnitDamageMultiplier(hoplite), 3);
            hoplite.Level = 3;
            hoplite.Def.IsHero = true;
            Assert.True(world.GetUnitDamageMultiplier(hoplite) > 1.2f);
        }

        /// <summary>Default loadouts and designer validation cover editable, non-editable and ranged/dual-wield rules.</summary>
        [Fact]
        public void DefaultLoadoutAndDesigner_ShouldValidateSlotsAndRangedTraining()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            UnitDef helot = world.Db.Unit("helot");
            Loadout helotLoadout = world.DefaultLoadout(helot, null, player);
            Assert.Equal(helot.DefaultPrimaryWeapon, helotLoadout.Primary);
            Assert.Equal(helot.DefaultShield, helotLoadout.Shield);

            UnitDef hoplite = world.Db.Unit("hoplite");
            BuildingDef rangedBuilding = world.Db.Buildings.FirstOrDefault(b => b.TrainingMode == "ranged" && b.Trains.Count > 0);
            if (rangedBuilding != null)
            {
                UnitDef rangedUnit = world.Db.Unit(rangedBuilding.Trains[0]);
                Loadout rangedLoadout = world.DefaultLoadout(rangedUnit, rangedBuilding, player);
                Assert.Equal("short_bow", rangedLoadout.Primary);
                Assert.Equal(string.Empty, rangedLoadout.Shield);
            }

            hoplite.CanEquipWeapons = true;
            hoplite.CanEquipShield = true;
            UnitTrainPlan noWeapons = UnitDesigner.Plan(world.Db, player, helot, null, new Loadout("short_spear", null, null), true);
            Assert.Equal("alert.loadout_not_editable", noWeapons.ErrorKey);
            UnitTrainPlan noPrimary = UnitDesigner.Plan(world.Db, player, hoplite, null, new Loadout(null, null, null), true);
            Assert.Equal("alert.loadout_primary_required", noPrimary.ErrorKey);
            UnitTrainPlan badPrimary = UnitDesigner.Plan(world.Db, player, hoplite, null, new Loadout("not_a_weapon", null, null), true);
            Assert.Equal("alert.equipment_not_available", badPrimary.ErrorKey);
            UnitTrainPlan hidden = UnitDesigner.Plan(world.Db, player, hoplite, null, new Loadout("battering_ram", null, null), true);
            Assert.Equal("alert.equipment_not_available", hidden.ErrorKey);
            UnitTrainPlan bowWithShield = UnitDesigner.Plan(world.Db, player, hoplite, null, new Loadout("short_bow", null, "aspis"), true);
            Assert.Equal("alert.no_shield_with_bow", bowWithShield.ErrorKey);
            UnitTrainPlan twoHandedWithShield = UnitDesigner.Plan(world.Db, player, hoplite, null, new Loadout("war_axe", null, "aspis"), true);
            Assert.Equal("alert.no_shield_with_two_handed", twoHandedWithShield.ErrorKey);
            UnitTrainPlan unownedAxe = UnitDesigner.Plan(world.Db, player, hoplite, null, new Loadout("war_axe", null, null), true);
            Assert.Equal("alert.equipment_not_available", unownedAxe.ErrorKey);
            player.AvailableEquipment.Add("war_axe");
            UnitTrainPlan twoHanded = UnitDesigner.Plan(world.Db, player, hoplite, null, new Loadout("war_axe", null, null), true);
            Assert.True(twoHanded.IsValid);
            Assert.True(twoHanded.Gold > hoplite.Gold);
            UnitTrainPlan duplicateWeapon = UnitDesigner.Plan(world.Db, player, hoplite, null, new Loadout("long_spear", "long_spear", null), true);
            Assert.Equal("alert.weapon_two_slots", duplicateWeapon.ErrorKey);
            UnitTrainPlan shieldInWeaponSlot = UnitDesigner.Plan(world.Db, player, hoplite, null, new Loadout("long_spear", "aspis", null), true);
            Assert.Equal("alert.equipment_not_available", shieldInWeaponSlot.ErrorKey);
            UnitTrainPlan shieldInShieldSlot = UnitDesigner.Plan(world.Db, player, hoplite, null, new Loadout("long_spear", null, "long_spear"), true);
            Assert.Equal("alert.equipment_not_available", shieldInShieldSlot.ErrorKey);

            Assert.False(UnitDesigner.HasAccess(null, "long_spear"));
            Assert.False(UnitDesigner.HasAccess(player, string.Empty));
            Assert.False(UnitDesigner.HasAccess(player, "unknown_piece"));
            UnitDesigner.AddStock(player, null);
            UnitDesigner.AddStock(player, string.Empty);
            UnitDesigner.ConsumeOne(null, "long_spear");
            UnitDesigner.ConsumeOne(player, null);
            UnitDesigner.ConsumeOne(player, "never_stocked");
            Assert.Equal(0, UnitDesigner.SellValue(null));
            EquipmentDef hiddenItem = world.Db.EquipmentById("fists");
            Assert.Equal(0, UnitDesigner.SellValue(hiddenItem));
        }
    }
}
