//  --------------------------------------------------------------------------
//  File:SkirmishStartingForcesTests.cs
//  Alis Sample RTS - showcase mounts, riders and siege machines in custom battles
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Missions
{
    /// <summary>Verifies that custom battles showcase mounted, special-mount and siege options from the start.</summary>
    public class SkirmishStartingForcesTests
    {
        /// <summary>Each faction starts a custom battle with a horse and rider, its special mount with riders and a crewed siege machine.</summary>
        [Theory]
        [InlineData("lacedaemonians", "horse", "hoplite", "battle_chariot", "catapult")]
        [InlineData("persians", "persian_horse", "persian_spearman", "war_elephant", "persian_battering_ram")]
        [InlineData("egyptians", "egyptian_horse", "pharaohs_guard", "heavy_battle_chariot", "stone_thrower")]
        public void Skirmish_ShouldStartWithHorseSpecialMountAndSiegeShowcase(string faction, string horseDef,
            string riderDef, string specialMountDef, string siegeMachineDef)
        {
            GameDatabase db = TestWorld.Database();
            MissionDef mission = SkirmishBuilder.Build(db, "sparta_plain", faction, "normal", 1, 0);
            Assert.Empty(db.ValidateMission(mission));
            AssertShowcaseMission(db, mission, 0, horseDef, riderDef, specialMountDef, siegeMachineDef);
        }

        /// <summary>Every seat of a multiplayer custom battle receives the showcase group for its own faction.</summary>
        [Fact]
        public void SkirmishMultiplayer_ShouldGiveEverySeatItsFactionShowcase()
        {
            GameDatabase db = TestWorld.Database();
            List<SkirmishSeat> seats = new List<SkirmishSeat>
            {
                new SkirmishSeat { OwnerId = 0, Name = "Host", FactionId = "lacedaemonians", IsHuman = true, Team = 1 },
                new SkirmishSeat { OwnerId = 1, Name = "Persian AI", FactionId = "persians", IsAi = true, Team = 2 },
                new SkirmishSeat { OwnerId = 2, Name = "Egyptian AI", FactionId = "egyptians", IsAi = true, Team = 2 }
            };
            MissionDef mission = SkirmishBuilder.BuildMultiplayer(db, "sparta_islands", "normal", seats);
            Assert.Empty(db.ValidateMission(mission));
            AssertShowcaseMission(db, mission, 0, "horse", "hoplite", "battle_chariot", "catapult");
            AssertShowcaseMission(db, mission, 1, "persian_horse", "persian_spearman", "war_elephant", "persian_battering_ram");
            AssertShowcaseMission(db, mission, 2, "egyptian_horse", "pharaohs_guard", "heavy_battle_chariot", "stone_thrower");
        }

        /// <summary>
        /// Asserts the showcase mission using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="mission">The mission</param>
        /// <param name="ownerId">The owner id</param>
        /// <param name="horseDef">The horse def</param>
        /// <param name="riderDef">The rider def</param>
        /// <param name="specialMountDef">The special mount def</param>
        /// <param name="siegeMachineDef">The siege machine def</param>
        private static void AssertShowcaseMission(GameDatabase db, MissionDef mission, int ownerId,
            string horseDef, string riderDef, string specialMountDef, string siegeMachineDef)
        {
            List<StartUnitDef> starts = mission.InitialUnits.Where(u => u.Owner == ownerId).ToList();
            Assert.Contains(starts, u => u.Def == horseDef);
            Assert.Contains(starts, u => u.Def == riderDef);
            Assert.Contains(starts, u => u.Def == specialMountDef);
            Assert.Contains(starts, u => u.Def == siegeMachineDef);
            Assert.Contains(starts, u => u.Def == riderDef && !u.AsCrew && u.CarrierIndex >= 0 && mission.InitialUnits[u.CarrierIndex].Def == horseDef);
            Assert.Contains(starts, u => u.AsCrew && u.CarrierIndex >= 0 && mission.InitialUnits[u.CarrierIndex].Def == siegeMachineDef);

            SimWorld world = SimWorld.Create(db, mission, 777UL + (ulong) ownerId);
            Unit horse = world.Units.Single(u => u.OwnerId == ownerId && u.DefId == horseDef);
            Assert.Equal(1, horse.Passengers.Count);
            Assert.True(world.TryGetUnit(horse.Passengers[0], out Unit mountedRider));
            Assert.Equal(horse.Id, mountedRider.BoardedIn);
            Assert.Equal(riderDef, mountedRider.DefId);

            Unit special = world.Units.Single(u => u.OwnerId == ownerId && u.DefId == specialMountDef);
            Assert.Equal(special.Def.TransportCapacity, special.Passengers.Count);
            Assert.All(special.Passengers, id =>
            {
                Assert.True(world.TryGetUnit(id, out Unit rider));
                Assert.Equal(special.Id, rider.BoardedIn);
                Assert.True(rider.Def.IsMilitary);
            });
            if (special.Def.NeedsCrew)
            {
                Assert.Equal(special.Def.CrewRequired, special.CrewCount);
                Assert.True(world.HasEnoughCrew(special));
            }

            Unit siege = world.Units.Single(u => u.OwnerId == ownerId && u.DefId == siegeMachineDef);
            Assert.Equal(siege.Def.CrewRequired, siege.CrewCount);
            Assert.True(world.HasEnoughCrew(siege));
            Assert.All(siege.CrewUnitIds, id =>
            {
                Assert.True(world.TryGetUnit(id, out Unit crew));
                Assert.Equal(siege.Id, crew.CrewOf);
                Assert.True(crew.Def.IsWorker);
            });
        }
    }
}
