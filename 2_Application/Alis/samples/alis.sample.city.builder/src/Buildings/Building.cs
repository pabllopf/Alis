// --------------------------------------------------------------------------
//  File: Building.cs
//  Alis: METROPOLIS - CITY ARCHITECT - runtime building instance, upgrades and states
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Placed building instance with upgrades, occupancy, service states and emergency state.</summary>
    public sealed class Building
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Building"/> class
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="definition">The definition</param>
        /// <param name="originX">The origin</param>
        /// <param name="originY">The origin</param>
        public Building(int id, BuildingDefinition definition, int originX, int originY)
        {
            Id = id;
            DefinitionId = definition.Id;
            Definition = definition;
            OriginX = originX;
            OriginY = originY;
            Level = 1;
            Enabled = true;
            State = BuildingState.Normal;
            Efficiency = 1f;
            PowerState = PowerState.Unpowered;
            WaterState = WaterState.Disconnected;
            ServiceCoverage = 1f;
            SecurityCoverage = 0f;
            FireCoverage = 0f;
            TransportCoverage = 0f;
            FireBurnHours = 0f;
            FireResponseHours = 0f;
            FireNotified = false;
        }

        /// <summary>
        /// Gets the value of the id
        /// </summary>
        public int Id { get; }
        /// <summary>
        /// Gets the value of the definition id
        /// </summary>
        public string DefinitionId { get; }
        /// <summary>
        /// Gets the value of the definition
        /// </summary>
        public BuildingDefinition Definition { get; }
        /// <summary>
        /// Gets the value of the origin x
        /// </summary>
        public int OriginX { get; }
        /// <summary>
        /// Gets the value of the origin y
        /// </summary>
        public int OriginY { get; }
        /// <summary>
        /// Gets the value of the width
        /// </summary>
        public int Width => Definition.Width;
        /// <summary>
        /// Gets the value of the height
        /// </summary>
        public int Height => Definition.Height;
        /// <summary>
        /// Gets or sets the value of the level
        /// </summary>
        public int Level { get; set; }
        /// <summary>
        /// Gets or sets the value of the enabled
        /// </summary>
        public bool Enabled { get; set; }
        /// <summary>
        /// Gets or sets the value of the state
        /// </summary>
        public BuildingState State { get; set; }
        /// <summary>
        /// Gets or sets the value of the is upgrading
        /// </summary>
        public bool IsUpgrading { get; set; }
        /// <summary>
        /// Gets or sets the value of the upgrade hours remaining
        /// </summary>
        public float UpgradeHoursRemaining { get; set; }
        /// <summary>
        /// Gets or sets the value of the upgrade hours total
        /// </summary>
        public float UpgradeHoursTotal { get; set; }
        /// <summary>
        /// Gets or sets the value of the occupants
        /// </summary>
        public int Occupants { get; set; }
        /// <summary>
        /// Gets or sets the value of the workers
        /// </summary>
        public int Workers { get; set; }
        /// <summary>
        /// Gets or sets the value of the students
        /// </summary>
        public int Students { get; set; }
        /// <summary>
        /// Gets or sets the value of the patients
        /// </summary>
        public int Patients { get; set; }
        /// <summary>
        /// Gets or sets the value of the efficiency
        /// </summary>
        public float Efficiency { get; set; }
        /// <summary>
        /// Gets or sets the value of the power state
        /// </summary>
        public PowerState PowerState { get; set; }
        /// <summary>
        /// Gets or sets the value of the water state
        /// </summary>
        public WaterState WaterState { get; set; }
        /// <summary>
        /// Gets or sets the value of the power supply ratio
        /// </summary>
        public float PowerSupplyRatio { get; set; }
        /// <summary>
        /// Gets or sets the value of the water supply ratio
        /// </summary>
        public float WaterSupplyRatio { get; set; }
        /// <summary>
        /// Gets or sets the value of the has road access
        /// </summary>
        public bool HasRoadAccess { get; set; }
        /// <summary>
        /// Gets or sets the value of the has power coverage
        /// </summary>
        public bool HasPowerCoverage { get; set; }
        /// <summary>
        /// Gets or sets the value of the has water coverage
        /// </summary>
        public bool HasWaterCoverage { get; set; }
        /// <summary>
        /// Gets or sets the value of the service coverage
        /// </summary>
        public float ServiceCoverage { get; set; }
        /// <summary>
        /// Gets or sets the value of the security coverage
        /// </summary>
        public float SecurityCoverage { get; set; }
        /// <summary>
        /// Gets or sets the value of the fire coverage
        /// </summary>
        public float FireCoverage { get; set; }
        /// <summary>
        /// Gets or sets the value of the transport coverage
        /// </summary>
        public float TransportCoverage { get; set; }
        /// <summary>
        /// Gets or sets the value of the revenue last hour
        /// </summary>
        public float RevenueLastHour { get; set; }
        /// <summary>
        /// Gets or sets the value of the maintenance ratio
        /// </summary>
        public float MaintenanceRatio { get; set; } = 1f;
        /// <summary>
        /// Gets or sets the value of the fire burn hours
        /// </summary>
        public float FireBurnHours { get; set; }
        /// <summary>
        /// Gets or sets the value of the fire response hours
        /// </summary>
        public float FireResponseHours { get; set; }
        /// <summary>
        /// Gets or sets the value of the fire notified
        /// </summary>
        public bool FireNotified { get; set; }
        /// <summary>
        /// Gets or sets the value of the fire count
        /// </summary>
        public int FireCount { get; set; }
        /// <summary>
        /// Gets or sets the value of the damage events
        /// </summary>
        public int DamageEvents { get; set; }
        /// <summary>
        /// Gets or sets the value of the construction progress
        /// </summary>
        public float ConstructionProgress { get; set; } = 1f;

        /// <summary>Gets whether the building can operate right now.</summary>
        public bool IsOperational => Enabled && State == BuildingState.Normal && ConstructionProgress >= 0.999f;

        /// <summary>Gets whether this is a road-independent decoration or pipe.</summary>
        public bool IsDecoration => Definition.IsDecoration || Definition.IsWaterPipe;

        /// <summary>Gets footprint centre in grid coordinates.</summary>
        public float CenterGridX => OriginX + (Width - 1) * 0.5f;

        /// <summary>Gets footprint centre in grid coordinates.</summary>
        public float CenterGridY => OriginY + (Height - 1) * 0.5f;

        /// <summary>Gets footprint centre in isometric world coordinates.</summary>
        public Vector2F CenterWorld => IsoMath.GridToWorld(CenterGridX, CenterGridY);

        /// <summary>Gets painter depth key for isometric rendering.</summary>
        public int SortDepth => OriginX + OriginY + Width + Height - 1;

        /// <summary>Returns whether this building occupies the cell.</summary>
        public bool Covers(int x, int y)
        {
            return x >= OriginX && y >= OriginY && x < OriginX + Width && y < OriginY + Height;
        }

        /// <summary>Enumerates footprint cells.</summary>
        public IEnumerable<GridPos> Cells()
        {
            for (int y = OriginY; y < OriginY + Height; y++)
            {
                for (int x = OriginX; x < OriginX + Width; x++)
                {
                    yield return new GridPos(x, y);
                }
            }
        }

        /// <summary>Gets level-scaled resident capacity.</summary>
        public float ResidentCapacity => Effective(Definition.ResidentCapacity);

        /// <summary>Gets level-scaled job capacity.</summary>
        public float JobCapacity => Effective(Definition.JobCapacity);

        /// <summary>Gets level-scaled student capacity.</summary>
        public float StudentCapacity => Effective(Definition.StudentCapacity);

        /// <summary>Gets level-scaled patient capacity.</summary>
        public float PatientCapacity => Effective(Definition.PatientCapacity);

        /// <summary>Gets level-scaled power generation capacity before weather/daylight factor.</summary>
        public float PowerOutput => Effective(Definition.PowerOutput);

        /// <summary>Gets level-scaled nominal power demand.</summary>
        public float PowerConsumption => Effective(Definition.PowerConsumption);

        /// <summary>Gets level-scaled water output.</summary>
        public float WaterOutput => Effective(Definition.WaterOutput);

        /// <summary>Gets level-scaled nominal water demand.</summary>
        public float WaterConsumption => Effective(Definition.WaterConsumption);

        /// <summary>Gets level-scaled water storage.</summary>
        public float WaterStorage => Effective(Definition.WaterStorage);

        /// <summary>Gets level-scaled park quality.</summary>
        public float ParkQuality => Effective(Definition.ParkQuality);

        /// <summary>Gets level-scaled transport quality.</summary>
        public float TransportQuality => Effective(Definition.TransportQuality);

        /// <summary>Gets level-scaled security strength.</summary>
        public float SecurityStrength => Effective(Definition.SecurityStrength);

        /// <summary>Gets level-scaled fire response strength.</summary>
        public float FireStrength => Effective(Definition.FireResponse);

        /// <summary>Gets level-scaled goods output.</summary>
        public float GoodsProduction => Effective(Definition.GoodsProduction);

        /// <summary>Gets level-scaled air absorption.</summary>
        public float AirAbsorption => Effective(Definition.AirAbsorption);

        /// <summary>Gets level-scaled noise absorption.</summary>
        public float NoiseAbsorption => Effective(Definition.NoiseAbsorption);

        /// <summary>Gets efficiency multiplier from level.</summary>
        public float LevelMultiplier => BuildingDefinition.LevelMultiplier(Level);

        /// <summary>Gets upgrade cost to next level or 0 when at max.</summary>
        public int UpgradeCost => Level >= 3 ? 0 : Definition.GetUpgradeCost(Level);

        /// <summary>Gets upgrade construction time in game hours.</summary>
        public float UpgradeHours => Definition.GetUpgradeHours(Level);

        /// <summary>Gets refund if demolished.</summary>
        public int RefundValue => (int)Math.Round(Definition.GetInvestedValue(Level) * CityConfig.DemolishRefundRate);

        /// <summary>Gets effective scaled value incorporating operational state and efficiency.</summary>
        private float Effective(float baseValue)
        {
            if (baseValue <= 0f)
            {
                return 0f;
            }

            float stateMultiplier = State == BuildingState.Damaged ? 0.4f : State == BuildingState.Burning ? 0.15f :
                State == BuildingState.Destroyed || !Enabled ? 0f : 1f;
            return baseValue * LevelMultiplier * stateMultiplier * CityConfig.Clamp(Efficiency, 0f, 1.5f);
        }

        /// <summary>Refreshes derived operational efficiency from utilities, road and service coverage.</summary>
        public void RecalculateOperationalEfficiency(bool hasServiceCoverageReduction = false)
        {
            float efficiency = 1f;
            if (State == BuildingState.Destroyed || !Enabled)
            {
                efficiency = 0f;
            }
            else if (State == BuildingState.Burning)
            {
                efficiency = 0.1f;
            }
            else if (State == BuildingState.Damaged)
            {
                efficiency = 0.4f;
            }

            if (Definition.RequiresRoad && !HasRoadAccess)
            {
                efficiency *= 0.45f;
            }

            if (Definition.RequiresPower)
            {
                if (PowerState == PowerState.Powered)
                {
                    efficiency *= 1f;
                }
                else if (PowerState == PowerState.Overloaded)
                {
                    efficiency *= CityConfig.Clamp(PowerSupplyRatio > 0f ? PowerSupplyRatio : 0.55f, 0.25f, 1f);
                }
                else
                {
                    efficiency *= 0.35f;
                }
            }

            if (Definition.RequiresWater)
            {
                if (WaterState == WaterState.Connected)
                {
                    efficiency *= 1f;
                }
                else if (WaterState == WaterState.LowSupply)
                {
                    efficiency *= CityConfig.Clamp(WaterSupplyRatio > 0f ? WaterSupplyRatio : 0.5f, 0.25f, 1f);
                }
                else
                {
                    efficiency *= 0.35f;
                }
            }

            if (hasServiceCoverageReduction)
            {
                efficiency *= CityConfig.Clamp(ServiceCoverage, 0.25f, 1f);
            }

            Efficiency = CityConfig.Clamp(efficiency, 0f, 1.25f);
        }

        /// <summary>Advances an active upgrade timer by game hours.</summary>
        public bool AdvanceUpgrade(float gameHours)
        {
            if (!IsUpgrading || gameHours <= 0f)
            {
                return false;
            }

            UpgradeHoursRemaining -= gameHours;
            if (UpgradeHoursRemaining > 0f)
            {
                return false;
            }

            IsUpgrading = false;
            UpgradeHoursRemaining = 0f;
            if (Level < 3)
            {
                Level++;
            }

            return true;
        }

        /// <summary>Starts an upgrade if possible.</summary>
        public bool StartUpgrade()
        {
            if (IsUpgrading || Level >= 3 || State == BuildingState.Destroyed || State == BuildingState.Burning)
            {
                return false;
            }

            IsUpgrading = true;
            UpgradeHoursTotal = UpgradeHours;
            UpgradeHoursRemaining = UpgradeHoursTotal;
            return true;
        }

        /// <summary>Marks building as burning and resets fire timers.</summary>
        public void Ignite()
        {
            if (State == BuildingState.Destroyed)
            {
                return;
            }

            State = BuildingState.Burning;
            FireBurnHours = 1.25f;
            FireResponseHours = 0f;
            FireNotified = false;
            FireCount++;
        }

        /// <summary>Repairs a damaged building.</summary>
        public void Repair()
        {
            if (State == BuildingState.Damaged)
            {
                State = BuildingState.Normal;
            }
        }

        /// <summary>Returns readable operational label for panels.</summary>
        public string StateLabel
        {
            get
            {
                if (!Enabled)
                {
                    return "Disabled";
                }

                switch (State)
                {
                    case BuildingState.Burning: return "Burning";
                    case BuildingState.Damaged: return "Damaged";
                    case BuildingState.Destroyed: return "Destroyed";
                    default: return HasRoadAccess ? "Normal" : "No Road";
                }
            }
        }
    }
}
