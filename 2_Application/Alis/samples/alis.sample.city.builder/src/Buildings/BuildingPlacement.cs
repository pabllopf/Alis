// --------------------------------------------------------------------------
//  File: BuildingPlacement.cs
//  Alis: METROPOLIS - CITY ARCHITECT - placement preview, placement, demolition and upgrades
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Validates and executes building placement, free zone growth, demolition and upgrades.</summary>
    public sealed class BuildingPlacement
    {
        /// <summary>
        /// The map
        /// </summary>
        private readonly CityMap _map;
        /// <summary>
        /// The buildings
        /// </summary>
        private readonly BuildingManager _buildings;
        /// <summary>
        /// The roads
        /// </summary>
        private readonly RoadSystem _roads;
        /// <summary>
        /// The economy
        /// </summary>
        private readonly EconomyManager _economy;

        /// <summary>
        /// Initializes a new instance of the <see cref="BuildingPlacement"/> class
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="buildings">The buildings</param>
        /// <param name="roads">The roads</param>
        /// <param name="economy">The economy</param>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ArgumentNullException"></exception>
        /// <exception cref="ArgumentNullException"></exception>
        public BuildingPlacement(CityMap map, BuildingManager buildings, RoadSystem roads, EconomyManager economy)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
            _roads = roads ?? throw new ArgumentNullException(nameof(roads));
            _economy = economy ?? throw new ArgumentNullException(nameof(economy));
        }

        /// <summary>Checks a building placement for preview and validation.</summary>
        public PlacementCheck Check(CityGame game, string definitionId, int originX, int originY)
        {
            return CheckInternal(game, definitionId, originX, originY, true);
        }

        /// <summary>
        /// Checks the internal using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="definitionId">The definition id</param>
        /// <param name="originX">The origin</param>
        /// <param name="originY">The origin</param>
        /// <param name="enforceCost">The enforce cost</param>
        /// <returns>The check</returns>
        private PlacementCheck CheckInternal(CityGame game, string definitionId, int originX, int originY,
            bool enforceCost)
        {
            PlacementCheck check = new PlacementCheck
            {
                Kind = BuildToolKind.Building,
                Id = definitionId ?? string.Empty,
                OriginX = originX,
                OriginY = originY,
                Width = 1,
                Height = 1,
                Status = PlacementStatus.Invalid
            };
            BuildingDefinition def = BuildingDatabase.Get(definitionId);
            if (def == null)
            {
                check.DisplayName = definitionId ?? string.Empty;
                check.Reason = "Unknown building definition";
                return check;
            }

            check.DisplayName = def.Name;
            check.Width = def.Width;
            check.Height = def.Height;
            check.Cost = def.Cost;
            check.SpriteResource = def.SpriteResource;
            if (originX < 0 || originY < 0 || originX + def.Width > _map.Width ||
                originY + def.Height > _map.Height)
            {
                check.Reason = "Outside map";
                return check;
            }

            for (int y = originY; y < originY + def.Height; y++)
            {
                for (int x = originX; x < originX + def.Width; x++)
                {
                    CityCell cell = _map.GetCell(x, y);
                    if (!cell.IsLand)
                    {
                        check.Reason = "Cannot build on water";
                        return check;
                    }

                    if (cell.Occupied || cell.BuildingId > 0)
                    {
                        check.Reason = "Cell occupied by a building";
                        return check;
                    }

                    if (cell.Road != RoadType.None || cell.Terrain == TerrainType.Road)
                    {
                        check.Reason = "Cell occupied by a road";
                        return check;
                    }
                }
            }

            if (def.IsZonedBuilding && game != null && game.Zoning != null &&
                !game.Zoning.FootprintHasZone(originX, originY, def.Width, def.Height, def.RequiredZone))
            {
                check.Reason = "Requires " + def.RequiredZone + " zone";
                return check;
            }

            if (enforceCost && _economy.Money < def.Cost)
            {
                check.Reason = "Not enough money";
                return check;
            }

            check.HasRoadAccess = !def.RequiresRoad || _roads.HasRoadAccess(originX, originY, def.Width, def.Height);
            check.HasPower = !def.RequiresPower || (game != null && game.Electricity != null &&
                                                     game.Electricity.CanServiceFootprint(originX, originY, def.Width,
                                                         def.Height));
            check.HasWater = !def.RequiresWater || (game != null && game.Water != null &&
                                                     game.Water.CanServiceFootprint(originX, originY, def.Width,
                                                         def.Height));
            bool connected = check.HasRoadAccess && check.HasPower && check.HasWater;
            check.Status = connected ? PlacementStatus.Valid : PlacementStatus.ValidNoConnections;
            check.Reason = connected ? "Ready to build" :
                !check.HasRoadAccess ? "No road access" :
                !check.HasPower ? "No electricity connection" : "No water connection";
            return check;
        }

        /// <summary>Places a building, charges money on success and refreshes infrastructure.</summary>
        public PlacementResult TryPlace(CityGame game, string definitionId, int originX, int originY,
            bool charge = true)
        {
            PlacementCheck check = Check(game, definitionId, originX, originY);
            PlacementResult result = new PlacementResult
            {
                Check = check,
                Success = false,
                Reason = check.Reason,
                Cost = check.Cost
            };
            if (!check.CanPlace)
            {
                return result;
            }

            BuildingDefinition def = BuildingDatabase.Get(definitionId);
            if (charge && !_economy.Charge(def.Cost))
            {
                result.Reason = "Not enough money";
                return result;
            }

            Building building = _buildings.Add(def, originX, originY);
            building.HasRoadAccess = check.HasRoadAccess;
            building.HasPowerCoverage = check.HasPower;
            building.HasWaterCoverage = check.HasWater;
            result.Success = true;
            result.Building = building;
            result.Cost = charge ? def.Cost : 0;
            result.Reason = check.Status == PlacementStatus.ValidNoConnections ? check.Reason : "Built";
            return result;
        }

        /// <summary>Places a private auto-grown building for free without money checks.</summary>
        public PlacementResult TryPlaceFree(CityGame game, string definitionId, int originX, int originY)
        {
            PlacementCheck check = CheckInternal(game, definitionId, originX, originY, false);
            if (!check.CanPlace || !check.HasRoadAccess)
            {
                return new PlacementResult
                {
                    Success = false,
                    Reason = check.CanPlace ? "No road access" : check.Reason,
                    Check = check
                };
            }

            BuildingDefinition def = BuildingDatabase.Get(definitionId);
            Building building = _buildings.Add(def, originX, originY);
            building.HasRoadAccess = true;
            building.HasPowerCoverage = check.HasPower;
            building.HasWaterCoverage = check.HasWater;
            return new PlacementResult { Success = true, Building = building, Check = check, Reason = "Grown" };
        }

        /// <summary>Demolishes a building and refunds part of its invested value.</summary>
        public PlacementResult TryDemolish(CityGame game, Building building)
        {
            PlacementResult result = new PlacementResult();
            if (building == null || _buildings.Get(building.Id) == null)
            {
                result.Reason = "No building selected";
                return result;
            }

            int refund = building.RefundValue;
            _buildings.Remove(building.Id);
            _economy.AddMoney(refund);
            result.Success = true;
            result.Refund = refund;
            result.Reason = "Demolished";
            if (game != null)
            {
                game.OnBuildingRemoved(building);
            }

            return result;
        }

        /// <summary>Starts a timed upgrade on a building, charging its upgrade cost.</summary>
        public PlacementResult TryUpgrade(CityGame game, Building building)
        {
            PlacementResult result = new PlacementResult();
            if (building == null || _buildings.Get(building.Id) == null)
            {
                result.Reason = "No building selected";
                return result;
            }

            if (building.State == BuildingState.Destroyed || building.State == BuildingState.Burning)
            {
                result.Reason = "Building cannot be upgraded now";
                return result;
            }

            if (building.IsUpgrading)
            {
                result.Reason = "Upgrade already in progress";
                return result;
            }

            if (building.Level >= 3)
            {
                result.Reason = "Maximum level reached";
                return result;
            }

            int cost = building.UpgradeCost;
            result.Cost = cost;
            if (!_economy.Charge(cost))
            {
                result.Reason = "Not enough money";
                return result;
            }

            building.StartUpgrade();
            result.Success = true;
            result.Building = building;
            result.Reason = "Upgrading";
            return result;
        }

        /// <summary>Scans zones and grows buildings when demand and road access allow.</summary>
        public List<Building> TryAutoGrow(CityGame game, int maxBuildings = 2, int seed = 991)
        {
            List<Building> created = new List<Building>();
            if (game == null || game.Population == null || game.Zoning == null || maxBuildings <= 0)
            {
                return created;
            }

            CityRandom rng = new CityRandom(seed + game.Buildings.Count * 31 + game.Time.TotalDaysElapsed);
            TryGrowZone(game, ZoneType.Residential, rng, created, maxBuildings);
            TryGrowZone(game, ZoneType.Commercial, rng, created, maxBuildings);
            TryGrowZone(game, ZoneType.Industrial, rng, created, maxBuildings);
            return created;
        }

        /// <summary>
        /// Tries the grow zone using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="zone">The zone</param>
        /// <param name="rng">The rng</param>
        /// <param name="created">The created</param>
        /// <param name="maxBuildings">The max buildings</param>
        private void TryGrowZone(CityGame game, ZoneType zone, CityRandom rng, List<Building> created, int maxBuildings)
        {
            if (created.Count >= maxBuildings)
            {
                return;
            }

            float demand = zone == ZoneType.Residential ? game.Population.ResidentialDemand :
                zone == ZoneType.Commercial ? game.Population.CommercialDemand : game.Population.IndustrialDemand;
            if (demand < 0.18f)
            {
                return;
            }

            List<BuildingDefinition> defs = BuildingDatabase.ByCategory(zone == ZoneType.Residential
                ? BuildingCategory.Residential
                : zone == ZoneType.Commercial ? BuildingCategory.Commercial : BuildingCategory.Industrial);
            if (defs.Count == 0)
            {
                return;
            }

            int population = game.Population.Population;
            List<BuildingDefinition> eligible = new List<BuildingDefinition>();
            for (int i = 0; i < defs.Count; i++)
            {
                BuildingDefinition d = defs[i];
                if (d.IsPowerGenerator && zone == ZoneType.Industrial)
                {
                    continue;
                }

                // Larger buildings unlock as the city and demand grow.
                if (d.Width <= 2 && d.Height <= 2)
                {
                    eligible.Add(d);
                }
                else if (population >= 25 && demand >= 0.35f)
                {
                    eligible.Add(d);
                }
                else if (population >= 80)
                {
                    eligible.Add(d);
                }
            }

            if (eligible.Count == 0)
            {
                return;
            }

            int attempts = 0;
            int width = _map.Width;
            int start = rng.Range(0, _map.CellCount);
            for (int n = 0; n < _map.CellCount && created.Count < maxBuildings && attempts < 160; n++)
            {
                int index = (start + n) % _map.CellCount;
                int x = index % width;
                int y = index / width;
                CityCell cell = _map.GetCell(x, y);
                if (cell.Zone != zone || !cell.IsFreeForBuilding)
                {
                    continue;
                }

                attempts++;
                BuildingDefinition def = eligible[rng.Range(0, eligible.Count)];
                // Prefer smaller buildings early to fit zoned blocks.
                if (demand < 0.45f && (def.Width > 2 || def.Height > 2))
                {
                    def = eligible[0];
                }

                if (!_roads.HasRoadAccess(x, y, def.Width, def.Height))
                {
                    continue;
                }

                PlacementResult placement = TryPlaceFree(game, def.Id, x, y);
                if (placement.Success && placement.Building != null)
                {
                    created.Add(placement.Building);
                    if (game.Effects != null)
                    {
                        game.Effects.ConstructionDust(placement.Building.CenterWorld.X,
                            placement.Building.CenterWorld.Y, 0.7f);
                    }
                }
            }
        }
    }
}
