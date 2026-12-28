//  --------------------------------------------------------------------------
//  File:AllianceTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests player teams, shared vision, allied targeting, traps and skirmish objectives.</summary>
    public class AllianceTests
    {
        /// <summary>
        /// Teams the mission
        /// </summary>
        /// <returns>The mission</returns>
        private static MissionDef TeamMission()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            mission.Players[0].Team = 1;
            mission.Players[1].Team = 1;
            mission.Players.Add(new PlayerDef
            {
                Id = 2,
                Name = new LocalizedText("Egyptians", "Egipcios", "Égyptiens"),
                Faction = "egyptians",
                Human = false,
                Team = 0,
                Gold = 500,
                Wood = 500,
                Food = 500
            });
            return mission;
        }

        /// <summary>Skirmish missions pass custom teams through and only target hostile opponents.</summary>
        [Fact]
        public void ShouldApplySkirmishTeamsAndSkipAlliedObjectives()
        {
            GameDatabase db = TestWorld.Database();
            MissionDef mission = SkirmishBuilder.Build(db, "persia_plain", "lacedaemonians", "normal", 2, 0,
                new[] { "persians", "egyptians" }, 1, new[] { 1, 2 });

            Assert.Equal(1, mission.Players[0].Team);
            Assert.Equal(1, mission.Players[1].Team);
            Assert.Equal(2, mission.Players[2].Team);
            Assert.DoesNotContain(mission.Objectives, o => o.Id == "destroy_1");
            Assert.Contains(mission.Objectives, o => o.Id == "destroy_2" && o.Kind == "DestroyAll" && o.Owner == 2);
            Assert.Empty(db.ValidateMission(mission));

            SimWorld world = SimWorld.Create(db, mission, 55UL);
            Assert.True(world.AreAllied(0, 1));
            Assert.False(world.AreAllied(0, 2));
            Assert.True(world.AreHostile(0, 2));
            Assert.False(world.AreHostile(0, 1));
            TestWorld.Run(world, 1f);
            Assert.False(world.Ended);
        }

        /// <summary>Allies share vision, cannot be attacked and are ignored by automatic targeting.</summary>
        [Fact]
        public void ShouldShareVisionAndIgnoreAlliedTargets()
        {
            SimWorld world = TestWorld.Create(TeamMission());
            Unit own = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 25.5f);
            Unit allyScout = TestWorld.AddUnit(world, "hoplite", 1, 30.5f, 15.5f);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 2, 31.5f, 15.5f);
            own.Stance = Stance.Passive;
            allyScout.Stance = Stance.Passive;
            enemy.Stance = Stance.Passive;
            world.UpdateVisibility();

            Assert.True(world.IsUnitVisibleTo(enemy, 0));
            Assert.True(world.IsCellVisibleTo(0, 31, 15));
            Assert.True(world.IsPositionVisibleTo(enemy.Pos, 0));
            Assert.False(world.IsCellVisibleTo(2, 10, 25));

            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { own.Id }, TargetId = own.Id });
            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { own.Id }, TargetId = allyScout.Id });
            world.Step();
            Assert.Equal(-1, own.TargetId);
            Assert.Equal(allyScout.MaxHp, allyScout.Hp);

            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { own.Id }, TargetId = enemy.Id });
            world.Step();
            Assert.Equal(enemy.Id, own.TargetId);
        }

        /// <summary>Allied units walking over a trap do not trigger it, while hostile units do.</summary>
        [Fact]
        public void ShouldIgnoreAlliedUnitsWhenResolvingTraps()
        {
            SimWorld world = TestWorld.Create(TeamMission());
            Building trap = world.SpawnBuilding("stone_trap", 0, 10, 7, true);
            Unit allyWalker = TestWorld.AddUnit(world, "hoplite", 1, 8.5f, 7.5f);
            allyWalker.Stance = Stance.Passive;
            world.Enqueue(new MoveCommand
            {
                PlayerId = 1,
                UnitIds = new[] { allyWalker.Id },
                Destination = new Vector2(12.5f, 7.5f)
            });
            TestWorld.Run(world, 2f);

            Assert.False(trap.IsDead);
            Assert.Equal(allyWalker.MaxHp, allyWalker.Hp);

            Unit enemyWalker = TestWorld.AddUnit(world, "hoplite", 2, 8.5f, 7.5f);
            enemyWalker.Stance = Stance.Passive;
            world.Enqueue(new MoveCommand
            {
                PlayerId = 2,
                UnitIds = new[] { enemyWalker.Id },
                Destination = new Vector2(12.5f, 7.5f)
            });
            Assert.True(TestWorld.RunUntil(world, () => trap.IsDead, 4f), "A hostile unit must trigger the trap.");
        }
    }
}
