//  --------------------------------------------------------------------------
//  File:NavalBoardingTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests naval grappling, marine superiority, prize crews and boarding alerts.</summary>
    public class NavalBoardingTests
    {
        /// <summary>
        /// Coastals the mission
        /// </summary>
        /// <returns>The mission</returns>
        private static MissionDef CoastalMission()
        {
            MissionDef mission = TestWorld.FlatMission(20, 14);
            mission.Map.Tiles[12] = new string('~', 20);
            mission.Map.Tiles[13] = new string('~', 20);
            return mission;
        }

        /// <summary>A warship with more embarked marines boards an adjacent enemy ship and leaves a prize crew.</summary>
        [Fact]
        public void ShouldBoardAndCaptureAdjacentEnemyWarshipWithPrizeCrew()
        {
            SimWorld world = TestWorld.Create(CoastalMission());
            Unit attacker = TestWorld.AddCrewedUnit(world, "trireme", 0, 5.5f, 12.5f, "helot");
            Unit marineOne = TestWorld.AddUnit(world, "hoplite", 0, 5.5f, 11.5f);
            Unit marineTwo = TestWorld.AddUnit(world, "hoplite", 0, 6.2f, 11.5f);
            world.Enqueue(new EmbarkCommand
            {
                PlayerId = 0,
                UnitIds = new[] { marineOne.Id, marineTwo.Id },
                TargetId = attacker.Id
            });
            world.Step();
            Assert.Equal(2, world.CountBoardingParty(attacker));

            attacker.Stance = Stance.Passive;
            Unit target = TestWorld.AddCrewedUnit(world, "trireme", 1, 6.5f, 12.5f, "persian_slave");
            attacker.Stance = Stance.Aggressive;
            Assert.Equal(1, world.CountShipDefenders(target));
            Assert.True(world.CanBoardShip(attacker, target));
            world.DrainEvents();

            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { attacker.Id }, TargetId = target.Id });
            bool captured = TestWorld.RunUntil(world, () => target.OwnerId == 0, 8f);

            Assert.True(captured, "Marine superiority must capture the adjacent enemy ship.");
            Assert.False(target.IsDead);
            Assert.Equal(0, target.OwnerId);
            Assert.Single(target.Passengers);
            Assert.Equal(1, world.CountBoardingParty(target));
            Assert.Single(attacker.Passengers);
            Assert.True(world.CanUnitAct(target), "The prize crew must satisfy the captured ship's crew requirement.");
            var events = world.DrainEvents();
            Assert.Contains(events, e => e is UnitCapturedEvent capturedEvent && capturedEvent.UnitId == target.Id && capturedEvent.ToOwnerId == 0);
            Assert.Contains(events, e => e is AlertEvent alert && alert.Key == "alert.boarding_captured");
        }

        /// <summary>Boarding requires a warship, a marine majority (or a weakened equal crew) and grappling range.</summary>
        [Fact]
        public void ShouldRequireWarshipMarineSuperiorityAndGrappleRange()
        {
            SimWorld world = TestWorld.Create(CoastalMission());
            Unit attacker = TestWorld.AddCrewedUnit(world, "trireme", 0, 5.5f, 12.5f, "helot");
            Unit marine = TestWorld.AddUnit(world, "hoplite", 0, 5.5f, 11.5f);
            world.Enqueue(new EmbarkCommand { PlayerId = 0, UnitIds = new[] { marine.Id }, TargetId = attacker.Id });
            world.Step();
            attacker.Stance = Stance.Passive;
            Unit target = TestWorld.AddCrewedUnit(world, "trireme", 1, 6.5f, 12.5f, "persian_slave");
            Unit barge = TestWorld.AddCrewedUnit(world, "barge", 0, 8.5f, 12.5f, "helot");
            Unit bargeMarine = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 11.5f);
            world.Enqueue(new EmbarkCommand { PlayerId = 0, UnitIds = new[] { bargeMarine.Id }, TargetId = barge.Id });
            world.Step();

            Assert.False(world.CanBoardShip(attacker, target), "Equal marines cannot board an intact ship.");
            Assert.False(world.CanBoardShip(barge, target), "Unarmed transport barges cannot board.");

            target.Hp = target.MaxHp * 0.4f;
            Assert.True(world.CanBoardShip(attacker, target), "Equal marines can board a weakened ship.");

            target.Pos = new System.Numerics.Vector2(9.5f, 12.5f);
            Assert.False(world.CanBoardShip(attacker, target), "Boarding must respect grapple range.");
        }
    }
}
