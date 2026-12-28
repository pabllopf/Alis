//  --------------------------------------------------------------------------
//  File:SupportAbilityTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests support abilities, timed statuses, area damage and vision pulses.</summary>
    public class SupportAbilityTests
    {
        /// <summary>
        /// Databases the with ability unit using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="effect">The effect</param>
        /// <param name="value">The value</param>
        /// <param name="status">The status</param>
        /// <param name="statusValue">The status value</param>
        /// <param name="radius">The radius</param>
        /// <param name="summon">The summon</param>
        /// <returns>The database</returns>
        private static GameDatabase DatabaseWithAbilityUnit(string id, string effect, float value, string status = "",
            float statusValue = 0f, float radius = 4f, string summon = "")
        {
            GameDatabase database = TestWorld.Database();
            database.Units.Add(new UnitDef
            {
                Id = id,
                Name = new LocalizedText(id, id, id),
                Faction = "lacedaemonians",
                Class = "support",
                Description = new LocalizedText("test support", "apoyo de prueba", "soutien de test"),
                Food = 10,
                Gold = 10,
                TrainSeconds = 5f,
                Hp = 100f,
                Speed = 2.5f,
                ArmorType = "light",
                Sight = 7f,
                Pop = 1,
                DefaultPrimaryWeapon = "fists",
                AbilityId = "test_ability",
                AbilityName = new LocalizedText("Test Ability", "Habilidad de prueba", "Capacité de test"),
                AbilityEffect = effect,
                AbilityValue = value,
                AbilityStatus = status,
                AbilityStatusValue = statusValue,
                AbilityStatusDuration = 5f,
                AbilityDuration = 5f,
                AbilityRadius = radius,
                AbilityCooldown = 10f,
                AbilitySummon = summon,
                Sprite = "u_healer.bmp"
            });
            if (!string.IsNullOrEmpty(summon) && !database.Units.Any(u => u.Id == summon))
            {
                database.Units.Add(new UnitDef
                {
                    Id = summon,
                    Name = new LocalizedText("Summon", "Invocado", "Invoqué"),
                    Faction = "lacedaemonians",
                    Class = "light",
                    Description = new LocalizedText("summoned beast", "bestia invocada", "bête invoquée"),
                    Food = 0,
                    Gold = 0,
                    TrainSeconds = 5f,
                    Hp = 70f,
                    Speed = 3f,
                    ArmorType = "light",
                    Sight = 6f,
                    Pop = 1,
                    DefaultPrimaryWeapon = "fists",
                    Sprite = "u_healer.bmp"
                });
            }

            database.EnsureValid();
            return database;
        }

        /// <summary>The healer heals nearby allies, reveals beyond its sight and starts its cooldown.</summary>
        [Fact]
        public void ShouldHealAlliesAndRevealAreaWhenSupportHealerUsesAbility()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            Unit healer = TestWorld.AddUnit(world, "healer", 0, 20.5f, 10.5f);
            Unit ally = TestWorld.AddUnit(world, "hoplite", 0, 22.5f, 10.5f);
            ally.Hp = 30f;
            world.UpdateVisibility();
            Assert.False(world.IsCellVisibleTo(0, 30, 10));

            world.Enqueue(new UseAbilityCommand { PlayerId = 0, UnitId = healer.Id });
            world.Step();

            Assert.InRange(ally.Hp, 75f, 75.2f);
            Assert.Single(world.HealingZones);
            Assert.True(world.IsCellVisibleTo(0, 30, 10));
            Assert.True(healer.AbilityCooldownLeft > 23f);
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.support_ability_used");

            TestWorld.Run(world, 4.2f);
            Assert.False(world.IsCellVisibleTo(0, 30, 10));
            Assert.True(world.IsCellExploredTo(0, 29, 10));
        }

        /// <summary>A healer deploys a persistent field camp that heals allies over time and expires.</summary>
        [Fact]
        public void ShouldDeployPersistentHealingZoneThatHealsAlliesAndExpires()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            Unit healer = TestWorld.AddUnit(world, "healer", 0, 20.5f, 10.5f);
            Unit ally = TestWorld.AddUnit(world, "hoplite", 0, 23.5f, 10.5f);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 1, 21.5f, 10.5f);
            healer.Stance = Stance.Passive;
            ally.Stance = Stance.Passive;
            enemy.Stance = Stance.Passive;
            ally.Hp = 30f;
            enemy.Hp = 30f;

            world.Enqueue(new UseAbilityCommand { PlayerId = 0, UnitId = healer.Id });
            world.Step();

            Assert.Single(world.HealingZones);
            HealingZone zone = world.HealingZones[0];
            Assert.Equal(4.5f, zone.Radius, 3);
            Assert.True(zone.TimeLeft > 7.5f);
            float afterCast = ally.Hp;
            float enemyAfterCast = enemy.Hp;

            TestWorld.Run(world, 2f);
            Assert.True(ally.Hp >= afterCast + 9f, $"The field camp must heal over time (hp={ally.Hp:0.0}).");
            Assert.Equal(enemyAfterCast, enemy.Hp, 2);
            Assert.Single(world.HealingZones);

            TestWorld.Run(world, 8f);
            Assert.Empty(world.HealingZones);
            float afterExpiry = ally.Hp;
            TestWorld.Run(world, 1f);
            Assert.Equal(afterExpiry, ally.Hp, 2);
        }

        /// <summary>Area damage hits enemies inside the radius, applies burn and ignores enemies outside.</summary>
        [Fact]
        public void ShouldDamageAndBurnEnemiesInAreaWhenUsingAreaDamageAbility()
        {
            GameDatabase database = DatabaseWithAbilityUnit("test_acolyte", "areaDamage", 30f, "burn", 4f);
            SimWorld world = SimWorld.Create(database, TestWorld.FlatMission(40, 30));
            Unit caster = world.SpawnUnit(database.Unit("fire_acolyte"), 0, new Vector2(20.5f, 10.5f), false, new Loadout("fists", "", ""));
            Unit inside = TestWorld.AddUnit(world, "immortal", 1, 22.5f, 10.5f);
            Unit outside = TestWorld.AddUnit(world, "immortal", 1, 30.5f, 10.5f);
            float outsideHp = outside.Hp;

            world.Enqueue(new UseAbilityCommand { PlayerId = 0, UnitId = caster.Id });
            world.Step();

            Assert.True(inside.Hp < inside.MaxHp);
            Assert.True(world.HasStatus(inside, StatusKind.Burn));
            Assert.Equal(outsideHp, outside.Hp);
            Assert.False(world.HasStatus(outside, StatusKind.Burn));
            var events = world.DrainEvents();
            Assert.Contains(events, e => e is AreaDamageEvent area && area.CasterId == caster.Id && area.AffectedCount == 1);
            Assert.Contains(events, e => e is StatusAppliedEvent applied && applied.UnitId == inside.Id && applied.Kind == StatusKind.Burn);

            float hpBeforeTick = inside.Hp;
            TestWorld.Run(world, 1f);
            Assert.True(inside.Hp < hpBeforeTick - 2f);
        }

        /// <summary>Blind and burn prevents the target from acquiring while poison and armour break weaken another.</summary>
        [Fact]
        public void ShouldApplyBlindBurnArmorAndPoisonStatusesWhenAbilitiesResolve()
        {
            GameDatabase database = DatabaseWithAbilityUnit("horus", "blindBurn", 5f, statusValue: 5f);
            database.Units.Add(new UnitDef
            {
                Id = "anubis",
                Name = new LocalizedText("Anubis", "Anubis", "Anubis"),
                Faction = "lacedaemonians",
                Class = "support",
                Description = new LocalizedText("test", "prueba", "test"),
                Food = 10,
                Gold = 10,
                TrainSeconds = 5f,
                Hp = 100f,
                Speed = 2.5f,
                ArmorType = "light",
                Sight = 7f,
                Pop = 1,
                DefaultPrimaryWeapon = "fists",
                AbilityId = "anubis_test",
                AbilityName = new LocalizedText("Test", "Prueba", "Test"),
                AbilityEffect = "armorPoison",
                AbilityValue = 0.25f,
                AbilityStatusValue = 4f,
                AbilityDuration = 5f,
                AbilityRadius = 4f,
                AbilityCooldown = 10f,
                Sprite = "u_healer.bmp"
            });
            database.EnsureValid();
            SimWorld world = SimWorld.Create(database, TestWorld.FlatMission(40, 30));
            Unit horus = world.SpawnUnit(database.Unit("horus"), 0, new Vector2(20.5f, 10.5f), false, new Loadout("fists", "", ""));
            Unit anubis = world.SpawnUnit(database.Unit("anubis"), 0, new Vector2(16.5f, 10.5f), false, new Loadout("fists", "", ""));
            Unit blinded = TestWorld.AddUnit(world, "hoplite", 1, 22.5f, 10.5f);
            Unit weakened = TestWorld.AddUnit(world, "hoplite", 1, 14.5f, 10.5f);
            float armorBefore = world.GetUnitArmor(weakened);
            float hpBefore = weakened.Hp;

            world.Enqueue(new UseAbilityCommand { PlayerId = 0, UnitId = horus.Id });
            world.Enqueue(new UseAbilityCommand { PlayerId = 0, UnitId = anubis.Id });
            world.Step();

            Assert.True(world.HasStatus(blinded, StatusKind.Blindness));
            Assert.True(world.HasStatus(blinded, StatusKind.Burn));
            Assert.Equal(-1, blinded.TargetId);
            Assert.True(world.HasStatus(weakened, StatusKind.ArmorBreak));
            Assert.True(world.HasStatus(weakened, StatusKind.Poison));
            Assert.True(world.GetUnitArmor(weakened) < armorBefore - 0.2f);

            TestWorld.Run(world, 1f);
            Assert.True(weakened.Hp < hpBefore - 2f);
        }

        /// <summary>Heal and summon restores allies and spawns the configured beast.</summary>
        [Fact]
        public void ShouldHealAndSummonWhenUsingHealSummonAbility()
        {
            GameDatabase database = DatabaseWithAbilityUnit("bast", "healSummon", 30f, radius: 5f, summon: "sacred_panther");
            SimWorld world = SimWorld.Create(database, TestWorld.FlatMission(40, 30));
            Unit caster = world.SpawnUnit(database.Unit("bast"), 0, new Vector2(20.5f, 10.5f), false, new Loadout("fists", "", ""));
            Unit ally = TestWorld.AddUnit(world, "hoplite", 0, 22.5f, 10.5f);
            ally.Hp = 30f;

            world.Enqueue(new UseAbilityCommand { PlayerId = 0, UnitId = caster.Id });
            world.Step();

            Assert.Equal(60f, ally.Hp, 2);
            Assert.Equal(1, world.Units.Count(u => !u.IsDead && u.OwnerId == 0 && u.DefId == "sacred_panther"));
        }

        /// <summary>Slow, poison, regen and damage buff statuses tick correctly and expire.</summary>
        [Fact]
        public void ShouldTickStatusesAndSlowMovementWhenApplied()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            Unit fast = TestWorld.AddUnit(world, "hoplite", 0, 6.5f, 8.5f);
            Unit slowed = TestWorld.AddUnit(world, "hoplite", 0, 6.5f, 12.5f);
            float damageBefore = world.GetUnitDamageMultiplier(fast);
            world.ApplyStatus(slowed, StatusKind.Slow, 5f, 0.5f, 0);
            world.ApplyStatus(fast, StatusKind.Poison, 2f, 10f, 0);
            world.ApplyStatus(fast, StatusKind.DamageBuff, 5f, 0.25f, 0);
            Assert.True(world.HasStatus(fast, StatusKind.Poison));
            Assert.Contains(world.DrainEvents(), e => e is StatusAppliedEvent applied && applied.Kind == StatusKind.Poison);

            world.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = new[] { fast.Id }, Destination = new Vector2(16.5f, 8.5f), Formation = Formation.Free });
            world.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = new[] { slowed.Id }, Destination = new Vector2(16.5f, 12.5f), Formation = Formation.Free });
            Vector2 fastStart = fast.Pos;
            Vector2 slowStart = slowed.Pos;
            float hpBefore = fast.Hp;
            TestWorld.Run(world, 1f);

            Assert.True(fast.Hp < hpBefore - 8f);
            Assert.True(world.GetUnitDamageMultiplier(fast) > damageBefore * 1.2f);
            Assert.True(Vector2.Distance(fast.Pos, fastStart) > Vector2.Distance(slowed.Pos, slowStart) + 0.3f);

            TestWorld.Run(world, 1.5f);
            Assert.False(world.HasStatus(fast, StatusKind.Poison));
            Assert.True(world.HasStatus(fast, StatusKind.DamageBuff));
            TestWorld.Run(world, 2.8f);
            Assert.False(world.HasStatus(fast, StatusKind.DamageBuff));
        }
    }
}
