//  --------------------------------------------------------------------------
//  File:GuardAuraTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests the protective armour aura projected by crewed stationary shields.</summary>
    public class GuardAuraTests
    {
        /// <summary>A crewed stationary shield grants armour to nearby allies but not to enemies.</summary>
        [Fact]
        public void ShouldGrantArmorBonusFromCrewedAlliedStationaryShield()
        {
            SimWorld world = TestWorld.Create();
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
            Unit enemy = TestWorld.AddUnit(world, "immortal", 1, 10.5f, 9.5f);
            float baseArmor = world.GetUnitArmor(hoplite);
            Unit shield = TestWorld.AddUnit(world, "stationary_shield", 0, 11.5f, 8.5f);

            Assert.False(world.HasEnoughCrew(shield));
            Assert.Equal(0f, world.GetGuardAuraArmorBonus(hoplite), 3);

            Unit crew = TestWorld.AddUnit(world, "helot", 0, 11.5f, 9.2f);
            world.Enqueue(new CrewCommand { PlayerId = 0, UnitIds = new[] { crew.Id }, TargetId = shield.Id });
            world.Step();

            Assert.True(world.HasEnoughCrew(shield));
            Assert.Equal(0.08f, world.GetGuardAuraArmorBonus(hoplite), 3);
            Assert.Equal(baseArmor + 0.08f, world.GetUnitArmor(hoplite), 3);
            Assert.Equal(0f, world.GetGuardAuraArmorBonus(enemy), 3);
        }

        /// <summary>Teammates benefit from the guard aura while hostile players do not.</summary>
        [Fact]
        public void ShouldShareGuardAuraWithTeammatesOnly()
        {
            var mission = TestWorld.FlatMission(40, 30);
            mission.Players[0].Team = 1;
            mission.Players[1].Team = 1;
            SimWorld world = TestWorld.Create(mission);
            TestWorld.AddCrewedUnit(world, "stationary_shield", 0, 20.5f, 10.5f, "helot");
            Unit ally = TestWorld.AddUnit(world, "hoplite", 1, 21.5f, 10.5f);

            Assert.Equal(0.08f, world.GetGuardAuraArmorBonus(ally), 3);
        }
    }
}
