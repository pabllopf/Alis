//  --------------------------------------------------------------------------
//  File:TransportAndSiegeTests.cs
//  Tests for crews, capture, mounts, transports, stationary weapons, walls, traps and naval
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Numerics;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Covers advanced siege, transport, defensive and naval mechanics.</summary>
    public class TransportAndSiegeTests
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

        /// <summary>A catapult is inert without crew, fires when crewed and cannot be captured while crewed.</summary>
        [Fact]
        public void ShouldRequireCrewToOperateSiegeMachineAndFireCatapult()
        {
            SimWorld world = TestWorld.Create();
            Building tachara = TestWorld.FindBuilding(world, 1, "tachara");
            Unit catapult = TestWorld.AddUnit(world, "catapult", 0, 10.5f, 6.5f);
            Assert.False(world.CanUnitAct(catapult));
            Assert.True(world.CanBeCaptured(catapult));

            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { catapult.Id }, TargetId = tachara.Id });
            TestWorld.Run(world, 3f);
            Assert.Equal(tachara.MaxHp, tachara.Hp);

            int[] crew = new int[2];
            for (int i = 0; i < crew.Length; i++)
            {
                crew[i] = TestWorld.AddUnit(world, "helot", 0, 10.5f + i * 0.4f, 7.3f).Id;
            }

            world.Enqueue(new CrewCommand { PlayerId = 0, UnitIds = crew, TargetId = catapult.Id });
            world.Step();
            Assert.Equal(2, catapult.CrewCount);
            Assert.True(world.CanUnitAct(catapult));
            Assert.False(world.CanBeCaptured(catapult));

            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { catapult.Id }, TargetId = tachara.Id });
            TestWorld.Run(world, 12f);
            Assert.True(tachara.Hp < tachara.MaxHp, "A crewed catapult must damage buildings at range.");
            Assert.Equal(2, catapult.CrewCount);
        }


        /// <summary>Distant workers walk to a machine and board it on arrival before it can act.</summary>
        [Fact]
        public void ShouldWalkDistantWorkersToCrewMachineOnArrival()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
            Unit catapult = TestWorld.AddUnit(world, "catapult", 0, 14.5f, 7.5f);
            Unit first = TestWorld.AddUnit(world, "helot", 0, 4.5f, 7.5f);
            Unit second = TestWorld.AddUnit(world, "helot", 0, 4.5f, 8.5f);
            Assert.False(world.CanUnitAct(catapult));

            world.Enqueue(new CrewCommand { PlayerId = 0, UnitIds = new[] { first.Id }, TargetId = catapult.Id });
            world.Step();
            Assert.Equal(UnitOrder.Crew, first.Order);
            Assert.Equal(catapult.Id, first.TargetId);
            Assert.True(TestWorld.RunUntil(world, () => catapult.CrewCount == 1, 12f), "The worker must walk over and crew the catapult.");
            Assert.Equal(catapult.Id, first.CrewOf);
            Assert.False(world.CanUnitAct(catapult));

            world.Enqueue(new CrewCommand { PlayerId = 0, UnitIds = new[] { second.Id }, TargetId = catapult.Id });
            Assert.True(TestWorld.RunUntil(world, () => catapult.CrewCount == 2, 12f), "The second worker must also reach the machine.");
            Assert.True(world.CanUnitAct(catapult));
        }

        /// <summary>Assault ladders carry two passengers across a wall and unload them on the other side.</summary>
        [Fact]
        public void ShouldCarryTwoPassengersAcrossWallWithAssaultLadders()
        {
            MissionDef mission = TestWorld.FlatMission(22, 14);
            SimWorld world = TestWorld.Create(mission);
            for (int row = 0; row < 14; row++)
            {
                world.SpawnBuilding("stone_wall", 0, 10, row, true);
            }

            Unit ladder = TestWorld.AddCrewedUnit(world, "siege_ladders", 0, 8.5f, 7.0f, "helot");
            Unit first = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 6.6f);
            Unit second = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 7.4f);
            Assert.True(world.CanUnitAct(ladder), "The ladder needs its operator before moving.");

            world.Enqueue(new EmbarkCommand { PlayerId = 0, UnitIds = new[] { first.Id, second.Id }, TargetId = ladder.Id });
            world.Step();
            Assert.Equal(2, ladder.Passengers.Count);
            Assert.Equal(ladder.Id, first.BoardedIn);

            world.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = new[] { ladder.Id }, Destination = new Vector2(12.5f, 7.0f) });
            bool crossed = TestWorld.RunUntil(world, () => ladder.Pos.X > 11.0f, 10f);
            Assert.True(crossed, $"Ladders must cross walls (x={ladder.Pos.X:0.0}).");
            Assert.Equal(2, ladder.Passengers.Count);

            world.Enqueue(new DisembarkCommand { PlayerId = 0, UnitIds = new[] { ladder.Id } });
            world.Step();
            Assert.Empty(ladder.Passengers);
            Assert.True(first.BoardedIn < 0 && second.BoardedIn < 0);
            Assert.True(first.Pos.X > 10.5f && second.Pos.X > 10.5f, "Passengers must unload beyond the breached wall line.");
        }

        /// <summary>An unmanned enemy machine can be captured by attacking it.</summary>
        [Fact]
        public void ShouldCaptureUnmannedMachineWhenAttacked()
        {
            SimWorld world = TestWorld.Create();
            Unit enemyCatapult = TestWorld.AddUnit(world, "catapult", 1, 10.5f, 7.5f);
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 9.5f, 7.5f);
            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { hoplite.Id }, TargetId = enemyCatapult.Id });

            bool captured = TestWorld.RunUntil(world, () => enemyCatapult.OwnerId == 0, 6f);

            Assert.True(captured, "An unmanned catapult must be captured instead of destroyed.");
            Assert.False(enemyCatapult.IsDead);
            Assert.Contains(world.DrainEvents(), e => e is UnitCapturedEvent capturedEvent && capturedEvent.UnitId == enemyCatapult.Id && capturedEvent.ToOwnerId == 0);
        }

        /// <summary>A transport embarks, moves on water, carries its passenger and disembarks on the shore.</summary>
        [Fact]
        public void ShouldEmbarkSailOnWaterAndDisembarkOnShore()
        {
            SimWorld world = TestWorld.Create(CoastalMission());
            Unit barge = TestWorld.AddUnit(world, "barge", 0, 5.5f, 12.5f);
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 5.5f, 11.5f);
            world.Enqueue(new EmbarkCommand { PlayerId = 0, UnitIds = new[] { hoplite.Id }, TargetId = barge.Id });
            world.Step();
            Assert.Equal(barge.Id, hoplite.BoardedIn);
            Assert.Contains(hoplite.Id, barge.Passengers);
            Assert.True(world.CanUnitAct(barge));

            world.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = new[] { barge.Id }, Destination = new Vector2(11.5f, 12.5f) });
            TestWorld.Run(world, 3f);
            Assert.True(barge.Pos.X > 8f, "Ship must sail across water cells.");
            Assert.Equal(barge.Pos, hoplite.Pos);

            world.Enqueue(new DisembarkCommand { PlayerId = 0, UnitIds = new[] { barge.Id } });
            world.Step();
            Assert.Equal(-1, hoplite.BoardedIn);
            Assert.DoesNotContain(hoplite.Id, barge.Passengers);
            Assert.True(world.Map.IsTerrainWalkable((int) hoplite.Pos.X, (int) hoplite.Pos.Y), "Disembark must land on shore terrain.");
        }

        /// <summary>Land units cannot walk on water and ships snap their destination to water.</summary>
        [Fact]
        public void ShouldKeepShipsOnWaterAndLandUnitsOnLand()
        {
            SimWorld world = TestWorld.Create(CoastalMission());
            Unit barge = TestWorld.AddUnit(world, "barge", 0, 5.5f, 12.5f);
            world.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = new[] { barge.Id }, Destination = new Vector2(5.5f, 4.5f) });
            TestWorld.Run(world, 2f);
            Assert.True(world.Map.IsWaterCell((int) barge.Pos.X, (int) barge.Pos.Y), "A ship must never sail onto land.");

            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 5.5f, 9.5f);
            world.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = new[] { hoplite.Id }, Destination = new Vector2(5.5f, 12.5f) });
            TestWorld.Run(world, 2f);
            Assert.False(world.Map.IsWaterCell((int) hoplite.Pos.X, (int) hoplite.Pos.Y), "A land unit must not enter water cells.");
        }

        /// <summary>Mounts carry one rider and dismount them again.</summary>
        [Fact]
        public void ShouldMountAndDismountRider()
        {
            SimWorld world = TestWorld.Create();
            Unit horse = TestWorld.AddUnit(world, "horse", 0, 10.5f, 8.5f);
            Unit noble = TestWorld.AddUnit(world, "noble", 0, 11.0f, 9.0f);
            world.Enqueue(new MountCommand { PlayerId = 0, UnitIds = new[] { noble.Id }, TargetId = horse.Id });
            world.Step();
            Assert.Equal(horse.Id, noble.BoardedIn);
            Assert.Contains(noble.Id, horse.Passengers);

            world.Enqueue(new DismountCommand { PlayerId = 0, UnitIds = new[] { horse.Id } });
            world.Step();
            Assert.Equal(-1, noble.BoardedIn);
            Assert.Empty(horse.Passengers);
        }

        /// <summary>Stationary bolt throwers need crew, stay in place and spend wood on each shot.</summary>
        [Fact]
        public void ShouldSpendWoodPerShotWhenStationaryBallistaFires()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            Unit ballista = TestWorld.AddCrewedUnit(world, "bolt_thrower", 0, 10.5f, 8.5f, "helot");
            Assert.True(world.CanUnitAct(ballista));
            Assert.Equal(1, ballista.CrewCount);
            Unit target = TestWorld.AddUnit(world, "hoplite", 1, 15.5f, 8.5f);

            player.Wood = 0f;
            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { ballista.Id }, TargetId = target.Id });
            TestWorld.Run(world, 3f);
            Assert.Equal(target.MaxHp, target.Hp);

            player.Wood = 3f;
            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { ballista.Id }, TargetId = target.Id });
            TestWorld.Run(world, 4f);
            Assert.True(target.Hp < target.MaxHp, "A crewed ballista must shoot at distant enemies.");
            Assert.True(player.Wood < 3f, "Each ballista bolt must consume wood.");
            Assert.InRange(ballista.Pos.X, 10.4f, 10.6f);
        }

        /// <summary>Gates let their owner pass while blocking enemies and walls block both sides.</summary>
        [Fact]
        public void ShouldAllowOwnerThroughGateButBlockEnemyAndWalls()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
            for (int row = 0; row < 14; row++)
            {
                if (row == 7)
                {
                    world.SpawnBuilding("gate", 0, 10, row, true);
                }
                else
                {
                    world.SpawnBuilding("stone_wall", 0, 10, row, true);
                }
            }

            Unit own = TestWorld.AddUnit(world, "hoplite", 0, 7.5f, 7.5f);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 1, 8.5f, 7.5f);
            world.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = new[] { own.Id }, Destination = new Vector2(13.5f, 7.5f) });
            world.Enqueue(new MoveCommand { PlayerId = 1, UnitIds = new[] { enemy.Id }, Destination = new Vector2(13.5f, 7.5f) });
            TestWorld.Run(world, 5f);
            Assert.True(own.Pos.X > 11f, $"Owner must pass through the gate (x={own.Pos.X}).");
            Assert.True(enemy.Pos.X < 10f, $"Enemies must be blocked by wall and gate (x={enemy.Pos.X}).");
        }

        /// <summary>Enemy units walking over a trap trigger its area damage and consume the trap.</summary>
        [Fact]
        public void ShouldTriggerTrapWhenEnemyWalksOverIt()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
            Building trap = world.SpawnBuilding("stone_trap", 0, 10, 7, true);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 1, 8.5f, 7.5f);
            world.Enqueue(new MoveCommand { PlayerId = 1, UnitIds = new[] { enemy.Id }, Destination = new Vector2(12.5f, 7.5f) });

            bool triggered = TestWorld.RunUntil(world, () => trap.IsDead, 5f);

            Assert.True(triggered, "The trap must trigger when an enemy enters its cell.");
            Assert.True(enemy.Hp < enemy.MaxHp || enemy.IsDead);
        }

        /// <summary>Elephants damage nearby units when they die and chariots add charge damage.</summary>
        [Fact]
        public void ShouldApplyElephantDeathSplashAndChariotChargeDamage()
        {
            SimWorld world = TestWorld.Create();
            Unit camel = TestWorld.AddUnit(world, "camel", 0, 5.5f, 8.5f);
            Unit victim = TestWorld.AddUnit(world, "hoplite", 1, 12.5f, 8.5f);
            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { camel.Id }, TargetId = victim.Id });
            EquipmentDef weapon = TestWorld.Database().EquipmentById("short_spear");
            float normal = world.ComputeDamageAgainstUnit(camel, weapon, victim);
            float maxHit = 0f;
            for (int i = 0; i < 240 && victim.Hp > 0f; i++)
            {
                world.Step();
                foreach (SimEvent e in world.DrainEvents())
                {
                    if (e is AttackEvent attack && attack.AttackerId == camel.Id) maxHit = System.MathF.Max(maxHit, attack.Damage);
                }
            }

            Assert.True(maxHit > normal * 1.05f, $"Charging camel must deal extra damage (max {maxHit:0.0}, normal {normal:0.0}).");

            SimWorld world2 = TestWorld.Create();
            Unit elephant = TestWorld.AddUnit(world2, "elephant", 0, 10.5f, 8.5f);
            elephant.Hp = 1f;
            Unit attacker = TestWorld.AddUnit(world2, "hoplite", 1, 9.5f, 8.5f);
            Unit bystander = TestWorld.AddUnit(world2, "hoplite", 1, 11.5f, 8.5f);
            world2.Enqueue(new AttackCommand { PlayerId = 1, UnitIds = new[] { attacker.Id }, TargetId = elephant.Id });
            Assert.True(TestWorld.RunUntil(world2, () => elephant.IsDead, 6f));
            Assert.True(attacker.IsDead || attacker.Hp < attacker.MaxHp);
            Assert.True(bystander.IsDead || bystander.Hp < bystander.MaxHp, "Elephant death must hurt nearby units.");
        }

        /// <summary>Fire-vulnerable wooden walls take extra damage from fire acolytes and stone throwers splash allies or foes.</summary>
        [Fact]
        public void ShouldDoubleDamageAgainstWoodenWallsAndSplashStoneThrower()
        {
            SimWorld world = TestWorld.Create();
            Building woodWall = world.SpawnBuilding("wooden_wall", 0, 12, 6, true);
            Building stoneWall = world.SpawnBuilding("stone_wall", 0, 12, 8, true);
            EquipmentDef weapon = TestWorld.Database().EquipmentById("short_spear");
            Unit acolyte = TestWorld.AddUnit(world, "fire_acolyte", 1, 5.5f, 9.5f);
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 1, 5.5f, 9.5f + 1f);
            float fireDamage = world.ComputeDamageAgainstBuilding(acolyte, weapon, woodWall);
            float normalDamage = world.ComputeDamageAgainstBuilding(hoplite, weapon, woodWall);
            Assert.True(fireDamage > normalDamage * 1.5f, "Fire attacks must hurt wooden walls more.");

            SimWorld siege = TestWorld.Create();
            Unit thrower = TestWorld.AddCrewedUnit(siege, "stone_thrower", 0, 10.5f, 8.5f, "helot");
            Unit allyNear = TestWorld.AddUnit(siege, "hoplite", 0, 11.5f, 8.5f);
            Unit enemyTarget = TestWorld.AddUnit(siege, "hoplite", 1, 15.5f, 8.5f);
            Unit enemyNear = TestWorld.AddUnit(siege, "hoplite", 1, 16.1f, 8.5f);
            siege.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { thrower.Id }, TargetId = enemyTarget.Id });
            TestWorld.Run(siege, 12f);
            Assert.True(enemyTarget.Hp < enemyTarget.MaxHp || enemyTarget.IsDead);
            Assert.True(enemyNear.Hp < enemyNear.MaxHp || enemyNear.IsDead || allyNear.Hp < allyNear.MaxHp || allyNear.IsDead,
                "Stone thrower splash must hurt units around the impact, allies included.");
        }

        /// <summary>Slot occupancy drives carrier load modifiers for speed, damage, cooldown and actual travel.</summary>
        [Fact]
        public void LoadedCarriers_ShouldUseSlotOccupancyAndModifyLoadStats()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(30, 20));
            Unit chariot = TestWorld.AddCrewedUnit(world, "chariot", 0, 8.5f, 8.5f, "helot");
            Assert.Equal(3, chariot.SlotCapacity);
            Assert.Equal(1, chariot.OccupiedSlots);
            Assert.Equal(2, chariot.FreeSlots);
            float lightSpeed = world.GetUnitLoadSpeedMultiplier(chariot);
            float lightDamage = world.GetUnitLoadDamageMultiplier(chariot);
            float lightCooldown = world.GetUnitLoadCooldownMultiplier(chariot);

            Unit first = TestWorld.AddUnit(world, "hoplite", 0, 8.8f, 8.5f);
            Unit second = TestWorld.AddUnit(world, "hoplite", 0, 9.2f, 8.9f);
            world.Enqueue(new EmbarkCommand { PlayerId = 0, UnitIds = new[] { first.Id, second.Id }, TargetId = chariot.Id });
            world.Step();
            Assert.Equal(3, chariot.OccupiedSlots);
            Assert.Equal(0, chariot.FreeSlots);
            Assert.Equal(1f, chariot.SlotLoadFraction, 3);
            Assert.Equal(1f, chariot.PassengerLoadFraction, 3);
            Assert.True(world.GetUnitLoadSpeedMultiplier(chariot) < lightSpeed);
            Assert.True(world.GetUnitLoadDamageMultiplier(chariot) > lightDamage);
            Assert.True(world.GetUnitLoadCooldownMultiplier(chariot) < lightCooldown);

            Unit emptyCatapult = TestWorld.AddUnit(world, "catapult", 0, 14.5f, 12.5f);
            Assert.Equal(2, emptyCatapult.SlotCapacity);
            Assert.Equal(0, emptyCatapult.OccupiedSlots);
            Unit crewedCatapult = TestWorld.AddCrewedUnit(world, "catapult", 0, 17.5f, 12.5f, "helot");
            Assert.Equal(2, crewedCatapult.OccupiedSlots);
            Assert.Equal(0, crewedCatapult.FreeSlots);

            SimWorld movement = TestWorld.Create(TestWorld.FlatMission(30, 20));
            Unit lightChariot = TestWorld.AddCrewedUnit(movement, "chariot", 0, 5.5f, 8.5f, "helot");
            Unit loadedChariot = TestWorld.AddCrewedUnit(movement, "chariot", 0, 5.5f, 12.5f, "helot");
            Unit riderOne = TestWorld.AddUnit(movement, "hoplite", 0, 5.8f, 12.5f);
            Unit riderTwo = TestWorld.AddUnit(movement, "hoplite", 0, 6.2f, 12.8f);
            movement.Enqueue(new EmbarkCommand { PlayerId = 0, UnitIds = new[] { riderOne.Id, riderTwo.Id }, TargetId = loadedChariot.Id });
            movement.Step();
            movement.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = new[] { lightChariot.Id }, Destination = new Vector2(20.5f, 8.5f), Formation = Formation.Free });
            movement.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = new[] { loadedChariot.Id }, Destination = new Vector2(20.5f, 12.5f), Formation = Formation.Free });
            TestWorld.Run(movement, 1f);
            Assert.True(lightChariot.Pos.X > loadedChariot.Pos.X + 0.15f,
                $"A loaded chariot must move slower than a light one ({lightChariot.Pos.X:0.00} vs {loadedChariot.Pos.X:0.00}).");
        }
    }
}
