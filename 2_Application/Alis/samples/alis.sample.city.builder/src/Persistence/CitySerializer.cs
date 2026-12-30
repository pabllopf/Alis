// --------------------------------------------------------------------------
//  File: CitySerializer.cs
//  Alis: METROPOLIS - CITY ARCHITECT - complete versioned plain-text save codec
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Serializes and restores complete city state without object references.</summary>
    public static class CitySerializer
    {
        /// <summary>
        /// The header
        /// </summary>
        public const string Header = "METROPOLIS_CITY_SAVE_V1";
        /// <summary>
        /// The invariant culture
        /// </summary>
        private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        /// <summary>Serializes a running city to versioned text.</summary>
        public static string Serialize(CityGame game)
        {
            if (game == null)
            {
                return string.Empty;
            }

            StringBuilder sb = new StringBuilder(65536);
            sb.AppendLine(Header);
            sb.AppendLine("seed=" + game.Map.Seed);
            sb.AppendLine("width=" + game.Map.Width);
            sb.AppendLine("height=" + game.Map.Height);
            sb.AppendLine("time_minutes=" + game.Time.TotalMinutes.ToString("R", Ci));
            sb.AppendLine("speed=" + game.Time.Speed);
            sb.AppendLine("money=" + game.Economy.Money.ToString("R", Ci));
            sb.AppendLine("total_income=" + game.Economy.TotalIncome.ToString("R", Ci));
            sb.AppendLine("total_expenses=" + game.Economy.TotalExpenses.ToString("R", Ci));
            sb.AppendLine("budget_periods=" + game.Economy.BudgetPeriods);
            sb.AppendLine("last_income=" + game.Economy.LastIncome.ToString("R", Ci));
            sb.AppendLine("last_expenses=" + game.Economy.LastExpenses.ToString("R", Ci));
            sb.AppendLine("last_res_revenue=" + game.Economy.LastResidentialTaxRevenue.ToString("R", Ci));
            sb.AppendLine("last_com_revenue=" + game.Economy.LastCommercialTaxRevenue.ToString("R", Ci));
            sb.AppendLine("last_ind_revenue=" + game.Economy.LastIndustrialTaxRevenue.ToString("R", Ci));
            sb.AppendLine("last_other_income=" + game.Economy.LastOtherIncome.ToString("R", Ci));
            sb.AppendLine("last_maintenance=" + game.Economy.LastMaintenanceCosts.ToString("R", Ci));
            sb.AppendLine("last_service=" + game.Economy.LastServiceCosts.ToString("R", Ci));
            sb.AppendLine("last_salary=" + game.Economy.LastSalaryCosts.ToString("R", Ci));
            sb.AppendLine("last_infrastructure=" + game.Economy.LastInfrastructureCosts.ToString("R", Ci));
            sb.AppendLine("last_repair=" + game.Economy.LastRepairCosts.ToString("R", Ci));
            sb.AppendLine("last_transport=" + game.Economy.LastTransportCosts.ToString("R", Ci));
            sb.AppendLine("tax_res=" + game.Economy.Tax.ResidentialTax.ToString("R", Ci));
            sb.AppendLine("tax_com=" + game.Economy.Tax.CommercialTax.ToString("R", Ci));
            sb.AppendLine("tax_ind=" + game.Economy.Tax.IndustrialTax.ToString("R", Ci));
            sb.AppendLine("next_building_id=" + game.Buildings.NextId);
            sb.AppendLine("weather=" + game.Weather.Current);
            sb.AppendLine("weather_intensity=" + game.Weather.Intensity.ToString("R", Ci));
            sb.AppendLine("weather_remaining=" + game.Weather.RemainingGameMinutes.ToString("R", Ci));
            sb.AppendLine("weather_random=" + game.Weather.RandomState);
            sb.AppendLine("events_random=" + game.Events.RandomState);
            sb.AppendLine("events_total=" + game.Events.TotalTriggered);
            sb.AppendLine("events_last=" + (game.Events.LastEventKind.HasValue
                ? game.Events.LastEventKind.Value.ToString()
                : string.Empty));
            sb.AppendLine("events_roll_timer=" + game.Events.RollTimer.ToString("R", Ci));
            sb.AppendLine("traffic_random=" + game.Traffic.SerializedRandomState);
            sb.AppendLine("traffic_routes=" + game.Traffic.RouteCalculations);
            sb.AppendLine("traffic_trips=" + game.Traffic.TotalTrips);
            sb.AppendLine("traffic_spawned=" + game.Traffic.SpawnedVehicles);
            sb.AppendLine("population_random=" + game.Population.RandomState);
            sb.AppendLine("population_next_citizen=" + game.Population.NextCitizenId);
            sb.AppendLine("population_next_agent=" + game.Population.NextAgentId);
            sb.AppendLine("population_moved_in=" + game.Population.TotalMovedIn);
            sb.AppendLine("population_moved_out=" + game.Population.TotalMovedOut);
            sb.AppendLine("population_births=" + game.Population.Births);
            sb.AppendLine("population_max=" + game.Population.MaxPopulationReached);
            sb.AppendLine("population_agents_spawned=" + game.Population.TotalAgentsSpawned);
            sb.AppendLine("fire_random=" + game.Fire.RandomState);
            sb.AppendLine("fire_started=" + game.Fire.TotalFiresStarted);
            sb.AppendLine("fire_extinguished=" + game.Fire.TotalExtinguished);
            sb.AppendLine("fire_damaged=" + game.Fire.TotalDamaged);
            sb.AppendLine("fire_destroyed=" + game.Fire.TotalDestroyed);
            sb.AppendLine("building_count=" + game.Buildings.Count);
            sb.AppendLine("population_count=" + game.Population.Population);
            sb.AppendLine("goals_completed=" + game.Goals.CompletedCount);
            sb.AppendLine("date_label=" + game.Time.DateString + " " + game.Time.TimeString);

            // Map cells.
            for (int y = 0; y < game.Map.Height; y++)
            {
                for (int x = 0; x < game.Map.Width; x++)
                {
                    CityCell c = game.Map.GetCell(x, y);
                    sb.Append("cell=").Append(x).Append('|').Append(y).Append('|')
                        .Append((int)c.Terrain).Append('|').Append((int)c.BaseTerrain).Append('|')
                        .Append((int)c.Zone).Append('|').Append((int)c.Road).Append('|')
                        .Append(c.Occupied ? 1 : 0).Append('|').Append(c.BuildingId).Append('|')
                        .Append(c.BuildCost.ToString("R", Ci)).Append('|').Append((int)c.Traffic).AppendLine();
                }
            }

            // Pollution grids (heatmaps are part of the persistent city state).
            game.Pollution.ExportGrids(out float[] airGrid, out float[] noiseGrid, out float[] waterGrid);
            for (int y = 0; y < game.Pollution.GridHeight; y++)
            {
                for (int x = 0; x < game.Pollution.GridWidth; x++)
                {
                    int gridIndex = y * game.Pollution.GridWidth + x;
                    if (airGrid[gridIndex] <= 0f && noiseGrid[gridIndex] <= 0f && waterGrid[gridIndex] <= 0f)
                    {
                        continue;
                    }

                    sb.Append("pollution=").Append(x).Append('|').Append(y).Append('|')
                        .Append(airGrid[gridIndex].ToString("R", Ci)).Append('|')
                        .Append(noiseGrid[gridIndex].ToString("R", Ci)).Append('|')
                        .Append(waterGrid[gridIndex].ToString("R", Ci)).AppendLine();
                }
            }

            // Buildings.
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                sb.Append("building=").Append(b.Id).Append('|').Append(b.DefinitionId).Append('|')
                    .Append(b.OriginX).Append('|').Append(b.OriginY).Append('|').Append(b.Level).Append('|')
                    .Append(b.Enabled ? 1 : 0).Append('|').Append((int)b.State).Append('|')
                    .Append(b.IsUpgrading ? 1 : 0).Append('|').Append(b.UpgradeHoursRemaining.ToString("R", Ci))
                    .Append('|').Append(b.UpgradeHoursTotal.ToString("R", Ci)).Append('|')
                    .Append(b.Occupants).Append('|').Append(b.Workers).Append('|').Append(b.Students).Append('|')
                    .Append(b.Patients).Append('|').Append(b.FireBurnHours.ToString("R", Ci)).Append('|')
                    .Append(b.FireResponseHours.ToString("R", Ci)).Append('|').Append(b.FireNotified ? 1 : 0)
                    .Append('|').Append(b.FireCount).Append('|').Append(b.DamageEvents).Append('|')
                    .Append(b.ConstructionProgress.ToString("R", Ci)).AppendLine();
            }

            // Citizens.
            for (int i = 0; i < game.Population.Citizens.Count; i++)
            {
                Citizen c = game.Population.Citizens[i];
                sb.Append("citizen=").Append(c.Id).Append('|').Append(c.Age).Append('|').Append(c.HomeBuildingId)
                    .Append('|').Append(c.JobBuildingId).Append('|').Append(c.Income.ToString("R", Ci)).Append('|')
                    .Append(c.Satisfaction.ToString("R", Ci)).Append('|').Append(c.Health.ToString("R", Ci))
                    .Append('|').Append(c.Education.ToString("R", Ci)).Append('|')
                    .Append(c.Happiness.ToString("R", Ci)).Append('|')
                    .Append(c.Needs.Housing.ToString("R", Ci)).Append('|')
                    .Append(c.Needs.Food.ToString("R", Ci)).Append('|')
                    .Append(c.Needs.Utilities.ToString("R", Ci)).Append('|')
                    .Append(c.Needs.Services.ToString("R", Ci)).Append('|')
                    .Append(c.Needs.Leisure.ToString("R", Ci)).Append('|')
                    .Append(c.Needs.Safety.ToString("R", Ci)).AppendLine();
            }

            // Active events.
            for (int i = 0; i < game.Events.ActiveEvents.Count; i++)
            {
                CityEventInstance e = game.Events.ActiveEvents[i];
                sb.Append("event=").Append((int)e.Kind).Append('|').Append(e.RemainingMinutes.ToString("R", Ci))
                    .Append('|').Append(e.DurationMinutes.ToString("R", Ci)).AppendLine();
            }

            // Vehicles (paths stored as x:y;x:y).
            for (int i = 0; i < game.Traffic.Vehicles.Count; i++)
            {
                Vehicle v = game.Traffic.Vehicles[i];
                sb.Append("vehicle=").Append(v.Id).Append('|').Append((int)v.Type).Append('|')
                    .Append(v.SegmentIndex).Append('|').Append(v.SegmentProgress.ToString("R", Ci)).Append('|')
                    .Append(v.BaseSpeedCells.ToString("R", Ci)).Append('|').Append(v.TripsCompleted).Append('|')
                    .Append(v.Active ? 1 : 0).Append('|').Append(v.LaneOffset.X.ToString("R", Ci)).Append(',')
                    .Append(v.LaneOffset.Y.ToString("R", Ci)).Append('|');
                for (int p = 0; p < v.Path.Count; p++)
                {
                    if (p > 0) sb.Append(';');
                    sb.Append(v.Path[p].X).Append(':').Append(v.Path[p].Y);
                }

                sb.AppendLine();
            }

            // Goals.
            for (int i = 0; i < game.Goals.Goals.Count; i++)
            {
                sb.Append("goal=").Append(i).Append('|').Append(game.Goals.Goals[i].Completed ? 1 : 0).AppendLine();
            }

            // Statistics history.
            for (int i = 0; i < game.Statistics.History.Count; i++)
            {
                CityStatisticsSnapshot s = game.Statistics.History[i];
                sb.Append("stat=").Append(s.GameMinutes.ToString("R", Ci)).Append('|')
                    .Append(Escape(s.DateLabel)).Append('|').Append(s.Population).Append('|')
                    .Append(s.GrowthRate.ToString("R", Ci)).Append('|').Append(s.Unemployment.ToString("R", Ci))
                    .Append('|').Append(s.Income.ToString("R", Ci)).Append('|')
                    .Append(s.Expenses.ToString("R", Ci)).Append('|').Append(s.Balance.ToString("R", Ci))
                    .Append('|').Append(s.Happiness.ToString("R", Ci)).Append('|')
                    .Append(s.Crime.ToString("R", Ci)).Append('|').Append(s.Pollution.ToString("R", Ci))
                    .Append('|').Append(s.PowerProduction.ToString("R", Ci)).Append('|')
                    .Append(s.PowerConsumption.ToString("R", Ci)).Append('|')
                    .Append(s.WaterProduction.ToString("R", Ci)).Append('|')
                    .Append(s.WaterConsumption.ToString("R", Ci)).Append('|')
                    .Append(s.Traffic.ToString("R", Ci)).Append('|').Append(s.HealthCoverage.ToString("R", Ci))
                    .Append('|').Append(s.EducationCoverage.ToString("R", Ci)).Append('|')
                    .Append(s.Money.ToString("R", Ci)).AppendLine();
            }

            return sb.ToString();
        }

        /// <summary>Parses summary metadata from save text.</summary>
        public static CitySaveInfo ReadSummary(string text)
        {
            CitySaveInfo info = new CitySaveInfo();
            if (string.IsNullOrWhiteSpace(text))
            {
                return info;
            }

            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines.Length == 0 || lines[0].Trim() != Header)
            {
                return info;
            }

            info.Exists = true;
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq);
                string val = line.Substring(eq + 1);
                if (key == "population_count")
                {
                    int.TryParse(val, out int population);
                    info.Population = population;
                }
                else if (key == "money")
                {
                    float.TryParse(val, NumberStyles.Float, Ci, out float money);
                    info.Money = money;
                }
                else if (key == "building_count")
                {
                    int.TryParse(val, out int buildings);
                    info.Buildings = buildings;
                }
                else if (key == "goals_completed")
                {
                    int.TryParse(val, out int goals);
                    info.CompletedGoals = goals;
                }
                else if (key == "date_label")
                {
                    info.DateLabel = Uri.UnescapeDataString(val);
                }
                else if (key == "time_minutes")
                {
                    double.TryParse(val, NumberStyles.Float, Ci, out double tm);
                    info.GameMinutes = tm;
                }
            }

            return info;
        }

        /// <summary>Deserializes a city save into the supplied game instance.</summary>
        public static bool Deserialize(CityGame game, string text)
        {
            if (game == null || string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            try
            {
                string[] lines = text.Replace("\r\n", "\n").Split('\n');
                if (lines.Length == 0 || lines[0].Trim() != Header)
                {
                    return false;
                }

                Dictionary<string, string> scalars = new Dictionary<string, string>(StringComparer.Ordinal);
                List<string> cellLines = new List<string>();
                List<string> buildingLines = new List<string>();
                List<string> citizenLines = new List<string>();
                List<string> eventLines = new List<string>();
                List<string> vehicleLines = new List<string>();
                List<string> goalLines = new List<string>();
                List<string> statLines = new List<string>();
                List<string> pollutionLines = new List<string>();
                for (int i = 1; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq);
                    string val = line.Substring(eq + 1);
                    if (key == "cell") cellLines.Add(val);
                    else if (key == "building") buildingLines.Add(val);
                    else if (key == "citizen") citizenLines.Add(val);
                    else if (key == "event") eventLines.Add(val);
                    else if (key == "vehicle") vehicleLines.Add(val);
                    else if (key == "goal") goalLines.Add(val);
                    else if (key == "stat") statLines.Add(val);
                    else if (key == "pollution") pollutionLines.Add(val);
                    else scalars[key] = val;
                }

                int seed = ParseInt(scalars, "seed", CityConfig.DefaultSeed);
                int width = ParseInt(scalars, "width", CityConfig.DefaultMapWidth);
                int height = ParseInt(scalars, "height", CityConfig.DefaultMapHeight);
                if (width < CityConfig.MinMapSize || height < CityConfig.MinMapSize ||
                    width > CityConfig.MaxMapSize || height > CityConfig.MaxMapSize ||
                    cellLines.Count != width * height)
                {
                    return false;
                }

                for (int i = 0; i < cellLines.Count; i++)
                {
                    string[] p = cellLines[i].Split('|');
                    if (p.Length < 10)
                    {
                        return false;
                    }

                    int x = ParseInt(p[0]);
                    int y = ParseInt(p[1]);
                    if (x < 0 || y < 0 || x >= width || y >= height)
                    {
                        return false;
                    }
                }

                for (int i = 0; i < buildingLines.Count; i++)
                {
                    if (buildingLines[i].Split('|').Length < 20)
                    {
                        return false;
                    }
                }

                game.PrepareForLoad(seed, width, height);

                // Cells first.
                for (int i = 0; i < cellLines.Count; i++)
                {
                    string[] p = cellLines[i].Split('|');
                    if (p.Length < 10) continue;
                    int x = ParseInt(p[0]);
                    int y = ParseInt(p[1]);
                    CityCell cell = game.Map.GetCellOrNull(x, y);
                    if (cell == null) continue;
                    cell.Terrain = (TerrainType)ParseInt(p[2]);
                    cell.BaseTerrain = (TerrainType)ParseInt(p[3]);
                    cell.Zone = (ZoneType)ParseInt(p[4]);
                    cell.Road = (RoadType)ParseInt(p[5]);
                    cell.Occupied = ParseInt(p[6]) != 0;
                    cell.BuildingId = ParseInt(p[7]);
                    cell.BuildCost = ParseFloat(p[8]);
                    cell.Traffic = (TrafficLevel)ParseInt(p[9]);
                }

                // Pollution grids.
                if (pollutionLines.Count > 0)
                {
                    int gridCount = width * height;
                    float[] airGrid = new float[gridCount];
                    float[] noiseGrid = new float[gridCount];
                    float[] waterGrid = new float[gridCount];
                    for (int i = 0; i < pollutionLines.Count; i++)
                    {
                        string[] p = pollutionLines[i].Split('|');
                        if (p.Length < 5) continue;
                        int px = ParseInt(p[0]);
                        int py = ParseInt(p[1]);
                        if (px < 0 || py < 0 || px >= width || py >= height) continue;
                        int gridIndex = py * width + px;
                        airGrid[gridIndex] = ParseFloat(p[2]);
                        noiseGrid[gridIndex] = ParseFloat(p[3]);
                        waterGrid[gridIndex] = ParseFloat(p[4]);
                    }

                    game.Pollution.RestoreGrids(airGrid, noiseGrid, waterGrid);
                }

                // Buildings.
                for (int i = 0; i < buildingLines.Count; i++)
                {
                    string[] p = buildingLines[i].Split('|');
                    if (p.Length < 20) continue;
                    BuildingDefinition def = BuildingDatabase.Get(p[1]);
                    if (def == null) continue;
                    int id = ParseInt(p[0]);
                    int ox = ParseInt(p[2]);
                    int oy = ParseInt(p[3]);
                    Building b = game.Buildings.Add(def, ox, oy, id);
                    if (b == null) continue;
                    b.Level = CityConfig.ClampInt(ParseInt(p[4]), 1, 3);
                    b.Enabled = ParseInt(p[5]) != 0;
                    b.State = (BuildingState)ParseInt(p[6]);
                    b.IsUpgrading = ParseInt(p[7]) != 0;
                    b.UpgradeHoursRemaining = ParseFloat(p[8]);
                    b.UpgradeHoursTotal = ParseFloat(p[9]);
                    b.Occupants = ParseInt(p[10]);
                    b.Workers = ParseInt(p[11]);
                    b.Students = ParseInt(p[12]);
                    b.Patients = ParseInt(p[13]);
                    b.FireBurnHours = ParseFloat(p[14]);
                    b.FireResponseHours = ParseFloat(p[15]);
                    b.FireNotified = ParseInt(p[16]) != 0;
                    b.FireCount = ParseInt(p[17]);
                    b.DamageEvents = ParseInt(p[18]);
                    b.ConstructionProgress = ParseFloat(p[19]);
                }

                game.Buildings.EnsureNextId(ParseInt(scalars, "next_building_id", game.Buildings.NextId));

                // Citizens.
                for (int i = 0; i < citizenLines.Count; i++)
                {
                    string[] p = citizenLines[i].Split('|');
                    if (p.Length < 9) continue;
                    int id = ParseInt(p[0]);
                    int age = ParseInt(p[1]);
                    int home = ParseInt(p[2]);
                    int job = ParseInt(p[3]);
                    float income = ParseFloat(p[4]);
                    float satisfaction = ParseFloat(p[5]);
                    float health = ParseFloat(p[6]);
                    float education = ParseFloat(p[7]);
                    float happiness = ParseFloat(p[8]);
                    Citizen c = game.Population.AddRestoredCitizen(id, age, home, job, income, education, health,
                        happiness, satisfaction);
                    if (p.Length >= 15)
                    {
                        c.Needs.Housing = ParseFloat(p[9]);
                        c.Needs.Food = ParseFloat(p[10]);
                        c.Needs.Utilities = ParseFloat(p[11]);
                        c.Needs.Services = ParseFloat(p[12]);
                        c.Needs.Leisure = ParseFloat(p[13]);
                        c.Needs.Safety = ParseFloat(p[14]);
                    }
                }

                game.Population.RestoreRandomState(ParseUInt(scalars, "population_random", game.Population.RandomState));
                game.Population.RestoreCounters(ParseInt(scalars, "population_next_citizen", game.Population.NextCitizenId),
                    ParseInt(scalars, "population_next_agent", 1),
                    ParseInt(scalars, "population_moved_in", 0), ParseInt(scalars, "population_moved_out", 0),
                    ParseInt(scalars, "population_births", 0), ParseInt(scalars, "population_max", 0),
                    ParseInt(scalars, "population_agents_spawned", 0));

                // Events.
                for (int i = 0; i < eventLines.Count; i++)
                {
                    string[] p = eventLines[i].Split('|');
                    if (p.Length < 3) continue;
                    CityEventKind kind = (CityEventKind)ParseInt(p[0]);
                    game.Events.RestoreActive(kind, ParseFloat(p[1]), ParseFloat(p[2]));
                }

                game.Events.RandomState = ParseUInt(scalars, "events_random", game.Events.RandomState);
                CityEventKind? lastEvent = null;
                if (scalars.TryGetValue("events_last", out string lastEventText) &&
                    Enum.TryParse(lastEventText, out CityEventKind parsedLastEvent))
                {
                    lastEvent = parsedLastEvent;
                }

                game.Events.RestoreCounters(ParseInt(scalars, "events_total", 0), lastEvent,
                    ParseFloat(scalars, "events_roll_timer", 0f));

                // Vehicles.
                for (int i = 0; i < vehicleLines.Count; i++)
                {
                    string[] p = vehicleLines[i].Split('|');
                    if (p.Length < 9) continue;
                    Vehicle v = new Vehicle
                    {
                        Id = ParseInt(p[0]),
                        Type = (VehicleType)ParseInt(p[1]),
                        SegmentIndex = ParseInt(p[2]),
                        SegmentProgress = ParseFloat(p[3]),
                        BaseSpeedCells = ParseFloat(p[4]),
                        TripsCompleted = ParseInt(p[5]),
                        Active = ParseInt(p[6]) != 0
                    };
                    string[] lane = p[7].Split(',');
                    if (lane.Length >= 2)
                    {
                        v.LaneOffset = new Alis.Core.Aspect.Math.Vector.Vector2F(ParseFloat(lane[0]), ParseFloat(lane[1]));
                    }

                    if (!string.IsNullOrEmpty(p[8]))
                    {
                        string[] cells = p[8].Split(';');
                        for (int c = 0; c < cells.Length; c++)
                        {
                            string[] xy = cells[c].Split(':');
                            if (xy.Length >= 2)
                            {
                                v.Path.Add(new GridPos(ParseInt(xy[0]), ParseInt(xy[1])));
                            }
                        }
                    }

                    if (v.Path.Count >= 2)
                    {
                        game.Traffic.RestoreVehicle(v);
                    }
                }

                game.Traffic.SerializedRandomState = ParseUInt(scalars, "traffic_random", game.Traffic.SerializedRandomState);
                game.Traffic.RestoreCounters(ParseInt(scalars, "traffic_routes", 0), ParseInt(scalars, "traffic_trips", 0),
                    ParseInt(scalars, "traffic_spawned", 0));

                // Goals.
                for (int i = 0; i < goalLines.Count; i++)
                {
                    string[] p = goalLines[i].Split('|');
                    if (p.Length >= 2)
                    {
                        game.Goals.RestoreCompleted(ParseInt(p[0]), ParseInt(p[1]) != 0);
                    }
                }

                // Statistics.
                for (int i = 0; i < statLines.Count; i++)
                {
                    string[] p = statLines[i].Split('|');
                    if (p.Length < 19) continue;
                    game.Statistics.AddRestored(new CityStatisticsSnapshot
                    {
                        GameMinutes = ParseDouble(p[0]),
                        DateLabel = Uri.UnescapeDataString(p[1]),
                        Population = ParseInt(p[2]),
                        GrowthRate = ParseFloat(p[3]),
                        Unemployment = ParseFloat(p[4]),
                        Income = ParseFloat(p[5]),
                        Expenses = ParseFloat(p[6]),
                        Balance = ParseFloat(p[7]),
                        Happiness = ParseFloat(p[8]),
                        Crime = ParseFloat(p[9]),
                        Pollution = ParseFloat(p[10]),
                        PowerProduction = ParseFloat(p[11]),
                        PowerConsumption = ParseFloat(p[12]),
                        WaterProduction = ParseFloat(p[13]),
                        WaterConsumption = ParseFloat(p[14]),
                        Traffic = ParseFloat(p[15]),
                        HealthCoverage = ParseFloat(p[16]),
                        EducationCoverage = ParseFloat(p[17]),
                        Money = ParseFloat(p[18])
                    });
                }

                // Economy.
                game.Economy.SetMoney(ParseFloat(scalars, "money", CityConfig.StartingMoney));
                game.Economy.Tax.SetResidentialTax(ParseFloat(scalars, "tax_res", CityConfig.DefaultResidentialTax));
                game.Economy.Tax.SetCommercialTax(ParseFloat(scalars, "tax_com", CityConfig.DefaultCommercialTax));
                game.Economy.Tax.SetIndustrialTax(ParseFloat(scalars, "tax_ind", CityConfig.DefaultIndustrialTax));
                game.Economy.RestoreTotals(ParseFloat(scalars, "total_income", 0f),
                    ParseFloat(scalars, "total_expenses", 0f), ParseInt(scalars, "budget_periods", 0));
                game.Economy.RestoreLastReport(ParseFloat(scalars, "last_income", 0f),
                    ParseFloat(scalars, "last_expenses", 0f),
                    ParseFloat(scalars, "last_res_revenue", 0f),
                    ParseFloat(scalars, "last_com_revenue", 0f),
                    ParseFloat(scalars, "last_ind_revenue", 0f),
                    ParseFloat(scalars, "last_other_income", 0f),
                    ParseFloat(scalars, "last_maintenance", 0f),
                    ParseFloat(scalars, "last_service", 0f),
                    ParseFloat(scalars, "last_salary", 0f),
                    ParseFloat(scalars, "last_infrastructure", 0f),
                    ParseFloat(scalars, "last_repair", 0f),
                    ParseFloat(scalars, "last_transport", 0f));

                // Time/weather/fire/traffic state.
                game.Time.RestoreTotalMinutes(ParseDouble(scalars, "time_minutes", 8.0 * 60.0));
                if (scalars.TryGetValue("speed", out string speedText) && Enum.TryParse(speedText, out GameSpeed speed))
                {
                    game.Time.SetSpeed(speed);
                }

                game.Weather.Restore(ParseWeather(scalars, "weather"),
                    ParseFloat(scalars, "weather_intensity", 0.4f),
                    ParseFloat(scalars, "weather_remaining", 180f),
                    ParseUInt(scalars, "weather_random", game.Weather.RandomState));
                game.Fire.Reset(seed);
                game.Fire.RestoreRandomState(ParseUInt(scalars, "fire_random", (uint)game.Fire.RandomState));
                game.Fire.RestoreCounters(ParseInt(scalars, "fire_started", 0),
                    ParseInt(scalars, "fire_extinguished", 0), ParseInt(scalars, "fire_damaged", 0),
                    ParseInt(scalars, "fire_destroyed", 0));

                game.FinalizeLoadedCity();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Escapes the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string Escape(string value)
        {
            return Uri.EscapeDataString(value ?? string.Empty);
        }

        /// <summary>
        /// Parses the int using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The int</returns>
        private static int ParseInt(string value)
        {
            return int.TryParse(value, NumberStyles.Integer, Ci, out int result) ? result : 0;
        }

        /// <summary>
        /// Parses the int using the specified scalars
        /// </summary>
        /// <param name="scalars">The scalars</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        private static int ParseInt(Dictionary<string, string> scalars, string key, int fallback)
        {
            return scalars.TryGetValue(key, out string val) && int.TryParse(val, NumberStyles.Integer, Ci,
                out int result) ? result : fallback;
        }

        /// <summary>
        /// Parses the u int using the specified scalars
        /// </summary>
        /// <param name="scalars">The scalars</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The uint</returns>
        private static uint ParseUInt(Dictionary<string, string> scalars, string key, uint fallback)
        {
            return scalars.TryGetValue(key, out string val) && uint.TryParse(val, NumberStyles.Integer, Ci,
                out uint result) ? result : fallback;
        }

        /// <summary>
        /// Parses the float using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        private static float ParseFloat(string value)
        {
            return float.TryParse(value, NumberStyles.Float, Ci, out float result) ? result : 0f;
        }

        /// <summary>
        /// Parses the float using the specified scalars
        /// </summary>
        /// <param name="scalars">The scalars</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float ParseFloat(Dictionary<string, string> scalars, string key, float fallback)
        {
            return scalars.TryGetValue(key, out string val) && float.TryParse(val, NumberStyles.Float, Ci,
                out float result) ? result : fallback;
        }

        /// <summary>
        /// Parses the double using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The double</returns>
        private static double ParseDouble(string value)
        {
            return double.TryParse(value, NumberStyles.Float, Ci, out double result) ? result : 0.0;
        }

        /// <summary>
        /// Parses the double using the specified scalars
        /// </summary>
        /// <param name="scalars">The scalars</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The double</returns>
        private static double ParseDouble(Dictionary<string, string> scalars, string key, double fallback)
        {
            return scalars.TryGetValue(key, out string val) && double.TryParse(val, NumberStyles.Float, Ci,
                out double result) ? result : fallback;
        }

        /// <summary>
        /// Parses the weather using the specified scalars
        /// </summary>
        /// <param name="scalars">The scalars</param>
        /// <param name="key">The key</param>
        /// <returns>The weather type</returns>
        private static WeatherType ParseWeather(Dictionary<string, string> scalars, string key)
        {
            return scalars.TryGetValue(key, out string val) && Enum.TryParse(val, out WeatherType type)
                ? type
                : WeatherType.Sunny;
        }
    }
}
