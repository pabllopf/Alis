// --------------------------------------------------------------------------
//  File:VehicleDatabase.cs
//  Alis: MECHANIC EMPIRE - 12 original vehicle models, factory and fault generation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The vehicle database class
    /// </summary>
    public static class VehicleDatabase
    {
        /// <summary>
        /// The build models
        /// </summary>
        private static readonly List<VehicleModelDefinition> Models = BuildModels();

        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<VehicleModelDefinition> All => Models;

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The vehicle model definition</returns>
        public static VehicleModelDefinition Get(string id)
        {
            for (int i = 0; i < Models.Count; i++)
            {
                if (string.Equals(Models[i].Id, id, StringComparison.OrdinalIgnoreCase)) return Models[i];
            }
            return Models[0];
        }

        /// <summary>
        /// Builds the models
        /// </summary>
        /// <returns>A list of vehicle model definition</returns>
        private static List<VehicleModelDefinition> BuildModels()
        {
            return new List<VehicleModelDefinition>
            {
                new VehicleModelDefinition { Id = "vesper_c1", Brand = "Lumen", Model = "Vesper C1", Year = 2018, Category = VehicleCategory.Compact, EngineFamily = "L4-16", EnginePowerHp = 118, WeightKg = 1180, Consumption = 5.8f, FuelType = "Petrol", Transmission = "5-speed manual", Drivetrain = "FWD", BaseValue = 9200, PaintHex = "#3f78b8", DefaultFaultProfile = "prototype" },
                new VehicleModelDefinition { Id = "vesper_eco", Brand = "Lumen", Model = "Vesper Eco", Year = 2021, Category = VehicleCategory.Compact, EngineFamily = "L3-10", EnginePowerHp = 104, WeightKg = 1210, Consumption = 4.9f, FuelType = "Petrol", Transmission = "6-speed automatic", Drivetrain = "FWD", BaseValue = 13800, PaintHex = "#70b49c", DefaultFaultProfile = "misfire" },
                new VehicleModelDefinition { Id = "alder_240", Brand = "Norvik", Model = "Alder 240", Year = 2020, Category = VehicleCategory.Sedan, EngineFamily = "L4-20", EnginePowerHp = 162, WeightKg = 1440, Consumption = 6.6f, FuelType = "Petrol", Transmission = "6-speed manual", Drivetrain = "RWD", BaseValue = 18600, PaintHex = "#b8bec8", DefaultFaultProfile = "brakes" },
                new VehicleModelDefinition { Id = "alder_touring", Brand = "Norvik", Model = "Alder Touring", Year = 2022, Category = VehicleCategory.Sedan, EngineFamily = "L4-20T", EnginePowerHp = 184, WeightKg = 1510, Consumption = 6.2f, FuelType = "Diesel", Transmission = "8-speed automatic", Drivetrain = "AWD", BaseValue = 24800, PaintHex = "#2e405f", DefaultFaultProfile = "coolant" },
                new VehicleModelDefinition { Id = "falco_gt", Brand = "Velocita", Model = "Falco GT", Year = 2021, Category = VehicleCategory.Sports, EngineFamily = "V6-30T", EnginePowerHp = 328, WeightKg = 1390, Consumption = 9.4f, FuelType = "Petrol", Transmission = "6-speed manual", Drivetrain = "RWD", BaseValue = 46500, PaintHex = "#d33e32", DefaultFaultProfile = "overheat" },
                new VehicleModelDefinition { Id = "falco_r", Brand = "Velocita", Model = "Falco R", Year = 2023, Category = VehicleCategory.Sports, EngineFamily = "V8-40T", EnginePowerHp = 412, WeightKg = 1320, Consumption = 10.2f, FuelType = "Petrol", Transmission = "7-speed dual-clutch", Drivetrain = "RWD", BaseValue = 68900, PaintHex = "#e8b52f", DefaultFaultProfile = "oil" },
                new VehicleModelDefinition { Id = "trail_4x4", Brand = "Ironridge", Model = "Trail 4x4", Year = 2019, Category = VehicleCategory.Suv, EngineFamily = "V6-35", EnginePowerHp = 212, WeightKg = 2040, Consumption = 9.8f, FuelType = "Diesel", Transmission = "6-speed automatic", Drivetrain = "4WD", BaseValue = 32400, PaintHex = "#546a48", DefaultFaultProfile = "suspension" },
                new VehicleModelDefinition { Id = "overland_xl", Brand = "Ironridge", Model = "Overland XL", Year = 2021, Category = VehicleCategory.Suv, EngineFamily = "V6-35", EnginePowerHp = 248, WeightKg = 2260, Consumption = 10.4f, FuelType = "Diesel", Transmission = "8-speed automatic", Drivetrain = "4WD", BaseValue = 44200, PaintHex = "#6d727a", DefaultFaultProfile = "transmission" },
                new VehicleModelDefinition { Id = "cargo_9", Brand = "Portway", Model = "Cargo 9", Year = 2017, Category = VehicleCategory.Van, EngineFamily = "L4-22D", EnginePowerHp = 132, WeightKg = 1890, Consumption = 8.2f, FuelType = "Diesel", Transmission = "6-speed manual", Drivetrain = "FWD", BaseValue = 16900, PaintHex = "#d9d9d2", DefaultFaultProfile = "clutch" },
                new VehicleModelDefinition { Id = "regent_54", Brand = "Aurelia", Model = "Regent 54", Year = 1962, Category = VehicleCategory.Classic, EngineFamily = "L6-26", EnginePowerHp = 96, WeightKg = 1260, Consumption = 10.8f, FuelType = "Petrol", Transmission = "4-speed manual", Drivetrain = "RWD", BaseValue = 28700, PaintHex = "#7d2b2b", DefaultFaultProfile = "classic" },
                new VehicleModelDefinition { Id = "sovereign_l", Brand = "Aurelia", Model = "Sovereign L", Year = 2022, Category = VehicleCategory.Luxury, EngineFamily = "V8-44", EnginePowerHp = 286, WeightKg = 2070, Consumption = 11.5f, FuelType = "Petrol", Transmission = "8-speed automatic", Drivetrain = "AWD", BaseValue = 76500, PaintHex = "#1c1d24", DefaultFaultProfile = "electrical" },
                new VehicleModelDefinition { Id = "vortex_cup", Brand = "Apex", Model = "Vortex Cup", Year = 2024, Category = VehicleCategory.Race, EngineFamily = "V8-50R", EnginePowerHp = 486, WeightKg = 1050, Consumption = 14.8f, FuelType = "Race Fuel", Transmission = "6-speed sequential", Drivetrain = "RWD", BaseValue = 124000, PaintHex = "#1f9bd1", DefaultFaultProfile = "race_cooling" }
            };
        }

        /// <summary>
        /// Creates the vehicle using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="modelId">The model id</param>
        /// <param name="seed">The seed</param>
        /// <param name="ownedByPlayer">The owned by player</param>
        /// <returns>The vehicle</returns>
        public static VehicleRecord CreateVehicle(string vehicleId, string modelId, int seed, bool ownedByPlayer = false)
        {
            VehicleModelDefinition model = Get(modelId);
            Random rng = new Random(seed);
            int yearOffset = model.Year >= 2000 ? rng.Next(1, 7) : 0;
            VehicleRecord vehicle = new VehicleRecord
            {
                Id = vehicleId,
                ModelId = model.Id,
                MileageKm = model.Category == VehicleCategory.Classic ? rng.Next(68000, 140000) : rng.Next(12000, 125000) + yearOffset * 3200,
                Plate = (model.Brand.Substring(0, 2) + model.Model.Substring(0, 1) + "-" + rng.Next(100, 999) + "ME").ToUpperInvariant(),
                PaintColor = model.PaintHex,
                Finish = model.Category == VehicleCategory.Luxury ? PaintFinish.Metallic : PaintFinish.Gloss,
                OwnedByPlayer = ownedByPlayer,
                IsRestorationProject = model.Category == VehicleCategory.Classic && rng.Next(0, 2) == 0,
                Components = ComponentDatabase.CreateComponents(model, rng),
                Fluids = ComponentDatabase.CreateFluids(),
                Tires = ComponentDatabase.CreateTires(model.Category == VehicleCategory.Sports ? TireType.Sport : model.Category == VehicleCategory.Suv ? TireType.OffRoad : model.Category == VehicleCategory.Race ? TireType.Racing : TireType.Touring)
            };
            ApplyFaultProfile(model, vehicle, rng);
            return vehicle;
        }

        /// <summary>
        /// Applies the fault profile using the specified model
        /// </summary>
        /// <param name="model">The model</param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="rng">The rng</param>
        public static void ApplyFaultProfile(VehicleModelDefinition model, VehicleRecord vehicle, Random rng)
        {
            void Set(string id, float condition, float wear = -1f, float dirt = -1f, float damage = 0f)
            {
                VehicleComponent c = vehicle.FindComponent(id);
                if (c == null) return;
                c.Condition = condition;
                c.Wear = wear >= 0f ? wear : 100f - condition;
                if (dirt >= 0f) c.Dirt = dirt;
                c.Damage = damage;
                c.Reliability = Math.Max(18f, c.Quality - c.Wear * 0.35f);
            }

            switch (model.DefaultFaultProfile)
            {
                case "prototype":
                    Set("battery", 28f, 72f, 35f);
                    Set("alternator", 36f, 64f);
                    Set("air_filter", 40f, 55f, 86f);
                    Set("radiator", 78f, 22f, 20f);
                    break;
                case "misfire":
                    Set("spark_plugs", 34f, 66f, 40f);
                    Set("ignition_coils", 42f, 58f);
                    break;
                case "brakes":
                    Set("brake_pads", 26f, 74f, 30f);
                    Set("brake_discs", 44f, 56f);
                    break;
                case "coolant":
                    Set("coolant_hoses", 34f, 50f, 20f, 18f);
                    Set("expansion_tank", 42f, 46f);
                    vehicle.Fluids[FluidKind.Coolant].Level = 34f;
                    vehicle.Fluids[FluidKind.Coolant].Leaking = true;
                    break;
                case "overheat":
                    Set("radiator", 32f, 68f, 30f);
                    Set("cooling_fans", 38f, 62f);
                    Set("water_pump", 45f, 55f);
                    vehicle.Fluids[FluidKind.Coolant].Level = 31f;
                    break;
                case "oil":
                    Set("oil_filter", 32f, 58f, 88f);
                    Set("oil_pump", 40f, 60f);
                    vehicle.Fluids[FluidKind.EngineOil].Level = 39f;
                    vehicle.Fluids[FluidKind.EngineOil].Quality = 45f;
                    break;
                case "suspension":
                    Set("shocks", 31f, 69f);
                    Set("springs", 46f, 54f);
                    Set("control_arms", 47f, 53f);
                    break;
                case "transmission":
                    Set("gears", 39f, 61f);
                    Set("gearbox", 46f, 54f);
                    vehicle.Fluids[FluidKind.TransmissionOil].Level = 36f;
                    vehicle.Fluids[FluidKind.TransmissionOil].Quality = 44f;
                    break;
                case "clutch":
                    Set("clutch", 29f, 71f);
                    Set("flywheel", 48f, 52f);
                    break;
                case "classic":
                    Set("engine_block", 44f, 56f, 34f, 18f);
                    Set("radiator", 38f, 62f, 30f);
                    Set("brake_pads", 36f, 64f);
                    Set("upholstery", 34f, 50f, 45f);
                    Set("doors", 42f, 35f, 30f, 24f);
                    Set("glass", 55f, 25f, 35f, 18f);
                    break;
                case "electrical":
                    Set("electrical_sensors", 32f, 48f);
                    Set("wiring_harness", 40f, 52f);
                    Set("fuses", 45f, 44f);
                    Set("battery", 41f, 48f);
                    break;
                case "race_cooling":
                    Set("radiator", 36f, 60f);
                    Set("cooling_fans", 42f, 55f);
                    Set("shocks", 40f, 58f);
                    vehicle.Fluids[FluidKind.Coolant].Level = 42f;
                    break;
            }

            // Slight random wear variation on all vehicles without making them undrivable.
            foreach (VehicleComponent c in vehicle.Components)
            {
                if (rng.Next(0, 4) == 0)
                {
                    float wear = (float)rng.NextDouble() * 10f;
                    c.Condition = Math.Max(8f, c.Condition - wear);
                    c.Wear = Math.Min(100f, Math.Max(c.Wear, 100f - c.Condition));
                    c.Dirt = Math.Min(100f, c.Dirt + (float)rng.NextDouble() * 12f);
                }
            }
        }

        /// <summary>
        /// Creates the faults using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <returns>The list</returns>
        public static List<FaultInstance> CreateFaults(VehicleRecord vehicle)
        {
            List<FaultInstance> list = new List<FaultInstance>();
            int index = 1;
            void Check(string target, FaultKind kind, string name, string desc, DiagnosticTool tool, string symptom, bool visible = false)
            {
                VehicleComponent c = vehicle.FindComponent(target);
                if (c == null) return;
                bool fault;
                switch (kind)
                {
                    case FaultKind.CloggedFilter: fault = c.Dirt >= 65f || c.Condition < 46f; break;
                    case FaultKind.CoolantLeak:
                        fault = c.Condition < 46f || vehicle.Fluids[FluidKind.Coolant].Leaking || vehicle.Fluids[FluidKind.Coolant].Level < 36f;
                        break;
                    case FaultKind.Overheating:
                        fault = c.Condition < 46f || vehicle.Fluids[FluidKind.Coolant].Level < 42f;
                        break;
                    case FaultKind.LowOilPressure:
                        fault = c.Condition < 46f || vehicle.Fluids[FluidKind.EngineOil].Level < 42f;
                        break;
                    case FaultKind.BrakeWear: fault = c.Condition < 46f; break;
                    case FaultKind.SuspensionDamage: fault = c.Condition < 46f; break;
                    case FaultKind.ClutchWear: fault = c.Condition < 46f; break;
                    case FaultKind.TransmissionProblem:
                        fault = c.Condition < 46f || vehicle.Fluids[FluidKind.TransmissionOil].Level < 40f;
                        break;
                    default: fault = c.Condition < 46f; break;
                }
                if (!fault) return;
                list.Add(new FaultInstance
                {
                    Id = vehicle.Id + ":fault" + index++, Kind = kind, TargetId = target, Name = name,
                    Description = desc, RequiredTool = tool, Severity = Math.Max(20f, 100f - c.Condition),
                    Symptom = symptom, VisibleOnInspection = visible
                });
            }

            Check("battery", FaultKind.DeadBattery, "Dead Battery", "Battery cannot hold enough charge to crank the engine reliably.", DiagnosticTool.BatteryTester, "Slow cranking, dashboard lights flicker.");
            Check("alternator", FaultKind.AlternatorFault, "Alternator Fault", "Alternator output is below charging specification.", DiagnosticTool.Multimeter, "Battery warning light and dimming lights.");
            Check("air_filter", FaultKind.CloggedFilter, "Clogged Air Filter", "Air filter is heavily restricted and reduces power and economy.", DiagnosticTool.ObdScanner, "Poor acceleration and increased fuel consumption.");
            Check("spark_plugs", FaultKind.Misfire, "Ignition Misfire", "Worn spark plugs cause an intermittent cylinder misfire.", DiagnosticTool.ObdScanner, "Engine shakes and hesitates at idle.");
            Check("ignition_coils", FaultKind.Misfire, "Ignition Coil Misfire", "Weak ignition coils cause misfire under load.", DiagnosticTool.ObdScanner, "Check-engine light and power loss.");
            Check("injectors", FaultKind.InjectionProblem, "Fuel Injection Problem", "Dirty or worn injectors upset the fuel mixture.", DiagnosticTool.ObdScanner, "Rough idle and rich exhaust smell.");
            Check("electrical_sensors", FaultKind.SensorFault, "Sensor Fault", "A critical engine sensor is sending implausible values.", DiagnosticTool.Multimeter, "False dashboard warnings and poor running.");
            Check("wiring_harness", FaultKind.ElectricalFault, "Wiring Fault", "Damaged wiring causes intermittent electrical faults.", DiagnosticTool.Multimeter, "Lights and accessories cut out over bumps.");
            Check("fuses", FaultKind.ElectricalFault, "Fuse Box Fault", "Corroded fuse contacts interrupt electrical circuits.", DiagnosticTool.Multimeter, "Several electrical circuits are dead.");
            Check("radiator", FaultKind.CoolantLeak, "Radiator Leak", "Radiator core is leaking coolant under pressure.", DiagnosticTool.CoolantPressureTester, "Coolant loss and sweet smell near the front.");
            Check("coolant_hoses", FaultKind.CoolantLeak, "Coolant Hose Leak", "Perished coolant hose leaks under pressure.", DiagnosticTool.CoolantPressureTester, "Coolant stains and overheating.");
            Check("expansion_tank", FaultKind.CoolantLeak, "Expansion Tank Leak", "Cracked expansion tank cannot hold pressure.", DiagnosticTool.CoolantPressureTester, "Coolant loss from the reservoir.");
            Check("cooling_fans", FaultKind.Overheating, "Cooling Fan Fault", "Electric cooling fan does not engage at temperature.", DiagnosticTool.Thermometer, "Temperature climbs in traffic.");
            Check("water_pump", FaultKind.Overheating, "Water Pump Fault", "Water pump impeller is worn and circulation is weak.", DiagnosticTool.Thermometer, "Overheating and whining belt noise.");
            Check("oil_pump", FaultKind.LowOilPressure, "Low Oil Pressure", "Oil pump cannot maintain pressure at idle.", DiagnosticTool.OilPressureGauge, "Oil pressure warning at idle.");
            Check("oil_filter", FaultKind.OilLeak, "Clogged Oil Filter", "Oil filter is clogged and leaking around the seal.", DiagnosticTool.OilPressureGauge, "Low oil pressure and oil drips.");
            Check("brake_pads", FaultKind.BrakeWear, "Brake Wear", "Brake pads are worn below the safe limit.", DiagnosticTool.None, "Squealing under braking and longer stopping distance.", true);
            Check("brake_discs", FaultKind.BrakeWear, "Worn Brake Discs", "Brake discs are scored and below thickness.", DiagnosticTool.None, "Pulsing brake pedal and vibration.", true);
            Check("shocks", FaultKind.SuspensionDamage, "Damaged Shock Absorbers", "Shock absorbers leak and cannot damp the springs.", DiagnosticTool.None, "Bouncy unstable ride and knocking over bumps.", true);
            Check("springs", FaultKind.SuspensionDamage, "Weak Suspension Springs", "Springs are sagging and misalign the suspension.", DiagnosticTool.None, "Low ride height and uneven tire wear.", true);
            Check("control_arms", FaultKind.SuspensionDamage, "Worn Control Arms", "Control arm bushings and joints are worn.", DiagnosticTool.None, "Clunking steering and vague handling.", true);
            Check("clutch", FaultKind.ClutchWear, "Worn Clutch", "Clutch friction disc is slipping under load.", DiagnosticTool.None, "Engine revs rise without acceleration.", true);
            Check("gearbox", FaultKind.TransmissionProblem, "Gearbox Fault", "Gearbox bearings and synchros are worn.", DiagnosticTool.None, "Whining gears and difficult selection.", true);
            Check("gears", FaultKind.TransmissionProblem, "Transmission Gear Wear", "Gear teeth are worn and oil is contaminated.", DiagnosticTool.None, "Grating or jumping out of gear.", true);
            return list;
        }

        /// <summary>
        /// Refreshes the faults using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <returns>The current</returns>
        public static List<FaultInstance> RefreshFaults(VehicleRecord vehicle)
        {
            List<FaultInstance> current = CreateFaults(vehicle);
            foreach (FaultInstance existing in vehicle.Faults)
            {
                if (existing.Resolved) continue;
                bool still = false;
                foreach (FaultInstance candidate in current)
                {
                    if (candidate.Kind == existing.Kind && candidate.TargetId == existing.TargetId)
                    {
                        still = true;
                        break;
                    }
                }
                if (!still) existing.Resolved = true;
            }
            return current;
        }
    }
}
