//  --------------------------------------------------------------------------
//  File:BalanceTelemetry.cs
//  Headless balance telemetry: match durations, casualties and unit compositions (F5-03)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Balance
{
    /// <summary>Summary metrics from one headless battle.</summary>
    public sealed class BalanceReport
    {
        /// <summary>Mission or scenario id.</summary>
        public string Scenario { get; set; } = string.Empty;
        /// <summary>Seconds simulated.</summary>
        public float SimulatedSeconds { get; set; }
        /// <summary>True when the mission ended before the time limit.</summary>
        public bool Ended { get; set; }
        /// <summary>True when player 0 won.</summary>
        public bool Victory { get; set; }
        /// <summary>Units spawned per player during the battle (from production queues).</summary>
        public Dictionary<int, Dictionary<string, int>> Trained { get; } = new Dictionary<int, Dictionary<string, int>>();
        /// <summary>Units killed per player during the battle.</summary>
        public Dictionary<int, int> Losses { get; } = new Dictionary<int, int>();
        /// <summary>Resources collected per player (gold, wood, food).</summary>
        public Dictionary<int, float[]> Collected { get; } = new Dictionary<int, float[]>();
        /// <summary>Alive buildings per player at the end.</summary>
        public Dictionary<int, int> BuildingsAlive { get; } = new Dictionary<int, int>();
        /// <summary>Alive units per player at the end.</summary>
        public Dictionary<int, int> UnitsAlive { get; } = new Dictionary<int, int>();

        /// <summary>Returns the most trained unit id for a player, or an empty string.</summary>
        /// <param name="playerId">Player id.</param>
        /// <returns>Dominant composition entry.</returns>
        public string DominantUnit(int playerId)
        {
            if (!Trained.TryGetValue(playerId, out Dictionary<string, int> counts) || counts.Count == 0)
            {
                return string.Empty;
            }

            string best = string.Empty;
            int bestCount = -1;
            foreach (KeyValuePair<string, int> pair in counts)
            {
                if (pair.Value > bestCount || (pair.Value == bestCount && string.CompareOrdinal(pair.Key, best) < 0))
                {
                    best = pair.Key;
                    bestCount = pair.Value;
                }
            }

            return best;
        }

        /// <summary>Formats the report as stable one-line CSV telemetry for logs and documentation.</summary>
        /// <returns>CSV line.</returns>
        public string ToCsv()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(Scenario).Append(',');
            sb.Append(SimulatedSeconds.ToString("0.0", CultureInfo.InvariantCulture)).Append(',');
            sb.Append(Ended ? "1" : "0").Append(',');
            sb.Append(Victory ? "1" : "0");
            foreach (int owner in new[] { 0, 1 })
            {
                sb.Append(',').Append(DominantUnit(owner));
                sb.Append(',').Append(Losses.TryGetValue(owner, out int losses) ? losses : 0);
                float[] resources = Collected.TryGetValue(owner, out float[] values) ? values : new[] { 0f, 0f, 0f };
                sb.Append(',').Append(MathF.Round(resources[0]) + "/" + MathF.Round(resources[1]) + "/" + MathF.Round(resources[2]));
            }

            return sb.ToString();
        }
    }

    /// <summary>Runs deterministic headless simulations and returns balance metrics.</summary>
    public static class BalanceTelemetry
    {
        /// <summary>Header matching <see cref="BalanceReport.ToCsv" />.</summary>
        public const string CsvHeader = "scenario,seconds,ended,victory,p0_dominant,p0_losses,p0_gold_wood_food,p1_dominant,p1_losses,p1_gold_wood_food";

        /// <summary>Runs a catalog mission headless for a fixed duration or until it ends.</summary>
        /// <param name="db">Game database.</param>
        /// <param name="missionId">Catalog mission id.</param>
        /// <param name="seconds">Maximum simulated seconds.</param>
        /// <param name="seed">Deterministic seed.</param>
        /// <returns>Telemetry report.</returns>
        public static BalanceReport RunMission(GameDatabase db, string missionId, float seconds, ulong seed = 20261220UL)
        {
            MissionDef mission = GameDatabase.LoadMission(missionId);
            return Run(SimWorld.Create(db, mission, seed), missionId, seconds, db);
        }

        /// <summary>Runs an AI-vs-AI skirmish mirror match on a map template.</summary>
        /// <param name="db">Game database.</param>
        /// <param name="templateMissionId">Map template mission id.</param>
        /// <param name="faction">Faction controlled by player 0 and the opponent (via skirmish builder rules).</param>
        /// <param name="difficulty">Difficulty for both AIs.</param>
        /// <param name="seconds">Maximum simulated seconds.</param>
        /// <param name="seed">Deterministic seed.</param>
        /// <returns>Telemetry report.</returns>
        public static BalanceReport RunMirror(GameDatabase db, string templateMissionId, string faction, string difficulty,
            float seconds, ulong seed = 20261220UL)
        {
            MissionDef mission = SkirmishBuilder.Build(db, templateMissionId, faction, difficulty, 1, 0);
            StartBuildingDef home = mission.InitialBuildings.Find(b => b.Owner == 0);
            if (home != null)
            {
                AiConfig humanAi = SkirmishBuilder.CreateAiConfig(db, faction, 0, difficulty, home.Col + 2.5f, home.Row + 6.5f, 0);
                humanAi.WaveFirstSeconds = 70f;
                mission.Ais.Insert(0, humanAi);
                mission.Ai = humanAi;
            }

            return Run(SimWorld.Create(db, mission, seed), "mirror_" + faction + "_" + templateMissionId, seconds, db);
        }

        /// <summary>
        /// Runs the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="scenario">The scenario</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="db">The db</param>
        /// <returns>The report</returns>
        private static BalanceReport Run(SimWorld world, string scenario, float seconds, GameDatabase db)
        {
            BalanceReport report = new BalanceReport { Scenario = scenario };
            foreach (PlayerState player in world.Players)
            {
                if (player == null) continue;
                report.Trained[player.Id] = new Dictionary<string, int>();
                report.Losses[player.Id] = 0;
            }

            int maxTicks = (int) MathF.Round(seconds * SimConstants.TickRate);
            for (int i = 0; i < maxTicks; i++)
            {
                world.Step();
                foreach (SimEvent simEvent in world.DrainEvents())
                {
                    if (simEvent is UnitSpawnedEvent spawned && spawned.FromQueue)
                    {
                        if (!report.Trained.TryGetValue(spawned.OwnerId, out Dictionary<string, int> counts))
                        {
                            counts = new Dictionary<string, int>();
                            report.Trained[spawned.OwnerId] = counts;
                        }

                        counts[spawned.DefId] = counts.TryGetValue(spawned.DefId, out int count) ? count + 1 : 1;
                    }
                    else if (simEvent is UnitDiedEvent died)
                    {
                        report.Losses[died.OwnerId] = report.Losses.TryGetValue(died.OwnerId, out int losses) ? losses + 1 : 1;
                    }
                }

                if (world.Ended)
                {
                    break;
                }
            }

            report.SimulatedSeconds = world.Time;
            report.Ended = world.Ended;
            report.Victory = world.Victory;
            foreach (PlayerState player in world.Players)
            {
                if (player == null) continue;
                report.Collected[player.Id] = new[] { player.TotalGoldCollected, player.TotalWoodCollected, player.TotalFoodCollected };
                report.BuildingsAlive[player.Id] = 0;
                report.UnitsAlive[player.Id] = 0;
            }

            foreach (Building building in world.Buildings)
            {
                if (!building.IsDead && report.BuildingsAlive.ContainsKey(building.OwnerId))
                {
                    report.BuildingsAlive[building.OwnerId]++;
                }
            }

            foreach (Unit unit in world.Units)
            {
                if (!unit.IsDead && report.UnitsAlive.ContainsKey(unit.OwnerId))
                {
                    report.UnitsAlive[unit.OwnerId]++;
                }
            }

            return report;
        }
    }
}
