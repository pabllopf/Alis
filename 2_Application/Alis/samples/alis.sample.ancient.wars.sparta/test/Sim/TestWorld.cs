//  --------------------------------------------------------------------------
//  File:TestWorld.cs
//  Helpers to build small deterministic simulation worlds for the test suite
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Factory helpers shared by the simulation tests.</summary>
    public static class TestWorld
    {
        /// <summary>Loads the embedded database once and re-validates after tests mutate copies.</summary>
        public static GameDatabase Database()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            database.EnsureValid();
            return database;
        }

        /// <summary>
        ///     Builds a mostly empty flat mission: 20x14 grass, a Lacedemonian Acropolis at (1,1),
        ///     a Persian Tachara at (15,1), plenty of resources and no AI.
        /// </summary>
        public static MissionDef FlatMission(int width = 20, int height = 14)
        {
            MissionDef mission = new MissionDef
            {
                Id = "test",
                Name = new LocalizedText("Test", "Prueba", "Test"),
                Briefing = new LocalizedText("Test briefing", "Informe de prueba", "Briefing de test"),
                Map = new MapDef { Width = width, Height = height, TileSize = 32, ChunkSize = 8 }
            };
            for (int row = 0; row < height; row++)
            {
                mission.Map.Tiles.Add(new string('.', width));
            }

            mission.Players.Add(new PlayerDef { Id = 0, Name = new LocalizedText("Lacedaemonians", "Lacedemonios", "Lacédémoniens"), Faction = "lacedaemonians", Human = true, Gold = 100, Wood = 100, Food = 150 });
            mission.Players.Add(new PlayerDef { Id = 1, Name = new LocalizedText("Persians", "Persas", "Perses"), Faction = "persians", Human = false, Gold = 500, Wood = 500, Food = 500 });
            mission.InitialBuildings.Add(new StartBuildingDef { Def = "acropolis", Owner = 0, Col = 1, Row = 1 });
            mission.InitialBuildings.Add(new StartBuildingDef { Def = "tachara", Owner = 1, Col = width - 5, Row = 1 });
            mission.Objectives.Add(new ObjectiveDef { Id = "win", Primary = true, Kind = "DestroyAll", Building = "tachara", Owner = 1, Text = new LocalizedText("Destroy the Tachara", "Destruye el Tachara", "Détruire le Tachara") });
            mission.Objectives.Add(new ObjectiveDef { Id = "lose", Primary = true, Kind = "ProtectBuilding", Building = "acropolis", Owner = 0, Text = new LocalizedText("Protect the Acropolis", "Protege la Acrópolis", "Protéger l’Acropole") });
            return mission;
        }

        /// <summary>Creates a world from a mission using a fixed seed.</summary>
        public static SimWorld Create(MissionDef mission = null, ulong seed = 12345UL)
        {
            return SimWorld.Create(Database(), mission ?? FlatMission(), seed);
        }

        /// <summary>Adds a wood node at a cell to a mission definition (call before creating the world).</summary>
        public static void AddWoodNode(MissionDef mission, int col, int row, int amount = 70)
        {
            mission.Nodes.Add(new NodeDef { Kind = "wood", Col = col, Row = row, Amount = amount });
        }

        /// <summary>Adds a gold deposit at a cell to a mission definition (call before creating the world).</summary>
        public static void AddGoldNode(MissionDef mission, int col, int row)
        {
            mission.Nodes.Add(new NodeDef { Kind = "gold", Col = col, Row = row, Amount = 999999 });
        }

        /// <summary>Spawns a unit with its default loadout at an exact position.</summary>
        public static Unit AddUnit(SimWorld world, string defId, int ownerId, float x, float y)
        {
            UnitDef def = world.Db.Unit(defId);
            Loadout loadout = world.DefaultLoadout(def, null, world.Player(ownerId));
            return world.SpawnUnit(def, ownerId, new Vector2(x, y), false, loadout);
        }

        /// <summary>Spawns a machine with its required workers already attached as crew.</summary>
        public static Unit AddCrewedUnit(SimWorld world, string defId, int ownerId, float x, float y, string crewDefId = null)
        {
            Unit machine = AddUnit(world, defId, ownerId, x, y);
            if (machine.Def.CrewRequired > 0)
            {
                crewDefId ??= ownerId == 0 ? "helot" : "persian_slave";
                int[] crew = new int[machine.Def.CrewRequired];
                for (int i = 0; i < crew.Length; i++)
                {
                    Unit worker = AddUnit(world, crewDefId, ownerId, x + 0.45f + i * 0.3f, y + 0.4f);
                    crew[i] = worker.Id;
                }

                world.Enqueue(new CrewCommand { PlayerId = ownerId, UnitIds = crew, TargetId = machine.Id });
                world.Step();
            }

            return machine;
        }

        /// <summary>Steps the world for the given number of simulated seconds.</summary>
        public static void Run(SimWorld world, float seconds)
        {
            int ticks = (int) MathF.Round(seconds * SimConstants.TickRate);
            for (int i = 0; i < ticks; i++)
            {
                world.Step();
            }
        }

        /// <summary>Steps until the condition is true or the timeout elapses.</summary>
        /// <returns>True when the condition became true.</returns>
        public static bool RunUntil(SimWorld world, Func<bool> condition, float maxSeconds)
        {
            int ticks = (int) MathF.Round(maxSeconds * SimConstants.TickRate);
            for (int i = 0; i < ticks; i++)
            {
                if (condition())
                {
                    return true;
                }

                world.Step();
            }

            return condition();
        }

        /// <summary>Finds the first alive building of a player with the given definition id.</summary>
        public static Building FindBuilding(SimWorld world, int ownerId, string defId)
        {
            foreach (Building building in world.Buildings)
            {
                if (!building.IsDead && building.OwnerId == ownerId && building.DefId == defId)
                {
                    return building;
                }
            }

            return null;
        }

        /// <summary>Finds the first alive unit of a player with the given definition id.</summary>
        public static Unit FindUnit(SimWorld world, int ownerId, string defId)
        {
            foreach (Unit unit in world.Units)
            {
                if (!unit.IsDead && unit.OwnerId == ownerId && unit.DefId == defId)
                {
                    return unit;
                }
            }

            return null;
        }

        /// <summary>Counts alive units of a player with the given definition id.</summary>
        public static int CountUnits(SimWorld world, int ownerId, string defId)
        {
            int count = 0;
            foreach (Unit unit in world.Units)
            {
                if (!unit.IsDead && unit.OwnerId == ownerId && unit.DefId == defId) count++;
            }

            return count;
        }

        /// <summary>Enqueues a building placement for the human player.</summary>
        public static void Place(SimWorld world, string defId, int col, int row, int playerId = 0)
        {
            world.Enqueue(new PlaceBuildingCommand { PlayerId = playerId, DefId = defId, Col = col, Row = row });
            world.Step();
        }
    }
}
