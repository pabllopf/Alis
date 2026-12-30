// --------------------------------------------------------------------------
//  File:ComponentDatabase.cs
//  Alis: MECHANIC EMPIRE - component templates, dependencies and factory
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The component database class
    /// </summary>
    public static class ComponentDatabase
    {
        /// <summary>
        /// The build templates
        /// </summary>
        private static readonly Dictionary<string, ComponentTemplate> Templates = BuildTemplates();

        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyDictionary<string, ComponentTemplate> All => Templates;

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The component template</returns>
        public static ComponentTemplate Get(string id)
        {
            return Templates.TryGetValue(id ?? string.Empty, out ComponentTemplate template) ? template : null;
        }

        /// <summary>
        /// Fors the subsystem using the specified subsystem
        /// </summary>
        /// <param name="subsystem">The subsystem</param>
        /// <returns>An enumerable of component template</returns>
        public static IEnumerable<ComponentTemplate> ForSubsystem(Subsystem subsystem)
        {
            foreach (KeyValuePair<string, ComponentTemplate> pair in Templates)
            {
                if (pair.Value.Subsystem == subsystem) yield return pair.Value;
            }
        }

        /// <summary>
        /// Builds the templates
        /// </summary>
        /// <returns>The </returns>
        private static Dictionary<string, ComponentTemplate> BuildTemplates()
        {
            Dictionary<string, ComponentTemplate> d = new Dictionary<string, ComponentTemplate>(StringComparer.OrdinalIgnoreCase);
            void Add(string id, string name, string description, Subsystem sub, float price, string repairTool,
                string prereq = "", bool repairable = true, string family = null, bool torque = false,
                bool needsLift = false, FluidKind? drain = null)
            {
                ComponentTemplate t = new ComponentTemplate
                {
                    Id = id, Name = name, Description = description, Subsystem = sub, BasePrice = price,
                    RepairTool = repairTool, Repairable = repairable, EngineFamily = family, TorqueSensitive = torque,
                    NeedsLift = needsLift, DrainedFluid = drain
                };
                if (!string.IsNullOrEmpty(prereq))
                {
                    foreach (string p in prereq.Split(','))
                    {
                        if (!string.IsNullOrWhiteSpace(p)) t.Prerequisites.Add(p.Trim());
                    }
                }
                d[id] = t;
            }

            // Engine subsystem.
            Add("hood", "Hood", "Bonnet panel covering the engine bay.", Subsystem.Body, 420, "ratchet", "", true, null, false, false);
            Add("engine_block", "Engine Block", "Cast engine block housing cylinders and coolant passages.", Subsystem.Engine, 1450, "ratchet", "hood,intake_manifold,exhaust_manifold,timing_belt,coolant_hoses", false, null, true, true);
            Add("cylinder_head", "Cylinder Head", "Aluminium head sealing combustion chambers.", Subsystem.Engine, 720, "torque_wrench", "hood,air_filter,intake_manifold,coolant_hoses", true, null, true, true, FluidKind.Coolant);
            Add("pistons", "Pistons", "Forged piston set with rings.", Subsystem.Engine, 560, "ratchet", "hood,cylinder_head,engine_block", false, null, true, true);
            Add("connecting_rods", "Connecting Rods", "Steel rods linking pistons to crankshaft.", Subsystem.Engine, 380, "ratchet", "hood,pistons", true, null, true, true);
            Add("crankshaft", "Crankshaft", "Balanced crankshaft converting piston stroke to rotation.", Subsystem.Engine, 640, "torque_wrench", "hood,pistons,connecting_rods", true, null, true, true);
            Add("camshaft", "Camshaft", "Shaft actuating the valves.", Subsystem.Engine, 410, "torque_wrench", "hood,cylinder_head,timing_belt", true, null, true, true);
            Add("valves", "Valves", "Intake and exhaust valve set.", Subsystem.Engine, 260, "torque_wrench", "hood,cylinder_head,camshaft", true, null, true, true);
            Add("timing_belt", "Timing Belt", "Toothed belt synchronising camshaft and crankshaft.", Subsystem.Engine, 120, "ratchet", "hood,air_filter", false, null, false, false);
            Add("timing_chain", "Timing Chain", "Durable metal timing chain.", Subsystem.Engine, 220, "ratchet", "hood,timing_belt", true, null, true, false);
            Add("oil_pump", "Oil Pump", "Pressurises engine oil.", Subsystem.Engine, 290, "ratchet", "hood,engine_oil_drained,oil_filter", true, null, true, true, FluidKind.EngineOil);
            Add("oil_filter", "Oil Filter", "Spin-on filter trapping metal particles.", Subsystem.Engine, 24, "ratchet", "hood", false, null, false, false, FluidKind.EngineOil);
            Add("air_filter", "Air Filter", "Paper element filtering intake air.", Subsystem.Engine, 32, "screwdriver", "hood", false);
            Add("spark_plugs", "Spark Plugs", "Four spark plugs igniting the mixture.", Subsystem.Engine, 64, "torque_wrench", "hood,ignition_coils", false, null, true, false);
            Add("ignition_coils", "Ignition Coils", "Coil packs feeding the spark plugs.", Subsystem.Engine, 180, "ratchet", "hood,air_filter", true, null, false, false);
            Add("injectors", "Fuel Injectors", "Solenoid injectors metering fuel.", Subsystem.Engine, 240, "screwdriver", "hood,air_filter,intake_manifold", true, null, false, false);
            Add("turbo", "Turbocharger", "Exhaust-driven forced induction unit.", Subsystem.Engine, 980, "ratchet", "hood,exhaust_manifold,intake_manifold,engine_oil_drained", false, "sport", true, true, FluidKind.EngineOil);
            Add("starter_motor", "Starter Motor", "Electric motor cranking the engine.", Subsystem.Engine, 230, "ratchet", "hood,battery", true, null, false, false);
            Add("intake_manifold", "Intake Manifold", "Air passage feeding the cylinder head.", Subsystem.Engine, 190, "ratchet", "hood,air_filter", true);
            Add("exhaust_manifold", "Exhaust Manifold", "Cast manifold routing exhaust gas.", Subsystem.Engine, 260, "ratchet", "hood", true);

            // Transmission.
            Add("clutch", "Clutch", "Friction disc and pressure plate assembly.", Subsystem.Transmission, 420, "ratchet", "gearbox", true, null, true, true);
            Add("gearbox", "Gearbox", "Manual transmission casing and shafts.", Subsystem.Transmission, 1280, "ratchet", "engine_block,clutch,transmission_oil_drained", true, null, true, true, FluidKind.TransmissionOil);
            Add("gears", "Gear Set", "Synchro and gear cluster.", Subsystem.Transmission, 540, "ratchet", "gearbox", true, null, true, true);
            Add("axle_shafts", "Axle Shafts", "Drive axle steel shafts.", Subsystem.Transmission, 310, "impact_gun", "gearbox,differential", true, null, false, true);
            Add("differential", "Differential", "Final drive differential unit.", Subsystem.Transmission, 680, "ratchet", "transmission_oil_drained,half_shafts", true, null, true, true, FluidKind.TransmissionOil);
            Add("half_shafts", "Half Shafts", "Drive half shafts to the wheels.", Subsystem.Transmission, 280, "impact_gun", "lift", true, null, false, true);
            Add("gaskets", "Gasket Set", "Seals and gaskets for driveline joints.", Subsystem.Transmission, 48, "ratchet", "", true);
            Add("flywheel", "Flywheel", "Heavy flywheel storing rotational energy.", Subsystem.Transmission, 340, "torque_wrench", "gearbox,clutch", true, null, true, true);

            // Brakes.
            Add("brake_discs", "Brake Discs", "Ventilated brake rotors.", Subsystem.Brakes, 190, "impact_gun", "lift,wheels_removed,brake_calipers", true, null, false, true);
            Add("brake_pads", "Brake Pads", "Friction pads pressing the discs.", Subsystem.Brakes, 58, "ratchet", "lift,wheels_removed,brake_calipers", false, null, false, false);
            Add("brake_calipers", "Brake Calipers", "Hydraulic calipers clamping the pads.", Subsystem.Brakes, 260, "ratchet", "lift,wheels_removed,brake_lines", true, null, false, true);
            Add("brake_pump", "Brake Master Cylinder", "Master cylinder building brake pressure.", Subsystem.Brakes, 180, "ratchet", "brake_fluid_drained", true, null, false, true, FluidKind.BrakeFluid);
            Add("brake_lines", "Brake Lines", "Rigid hydraulic brake lines.", Subsystem.Brakes, 86, "ratchet", "lift,brake_fluid_drained", true, null, false, true, FluidKind.BrakeFluid);
            Add("brake_fluid", "Brake Fluid Reservoir", "Brake fluid reservoir and level sensor.", Subsystem.Brakes, 46, "screwdriver", "", true);
            Add("abs_module", "ABS Module", "Anti-lock braking hydraulic controller.", Subsystem.Brakes, 420, "screwdriver", "brake_lines", true);
            Add("brake_sensors", "Brake Sensors", "Wheel speed and wear sensors.", Subsystem.Brakes, 62, "screwdriver", "brake_calipers", true);

            // Suspension.
            Add("shocks", "Shock Absorbers", "Gas-charged damping struts.", Subsystem.Suspension, 210, "impact_gun", "lift,wheels_removed", true, null, false, true);
            Add("springs", "Coil Springs", "Steel coil springs supporting the body.", Subsystem.Suspension, 130, "impact_gun", "lift,wheels_removed,shocks", true, null, false, true);
            Add("control_arms", "Control Arms", "Forged suspension control arms.", Subsystem.Suspension, 190, "impact_gun", "lift,wheels_removed,shocks,springs", true, null, false, true);
            Add("ball_joints", "Ball Joints", "Ball joints linking arms to knuckles.", Subsystem.Suspension, 74, "press", "lift,wheels_removed,control_arms", true, null, false, true);
            Add("bushings", "Bushings", "Rubber suspension bushings.", Subsystem.Suspension, 44, "press", "lift,wheels_removed,control_arms", true, null, false, true);
            Add("anti_roll_bar", "Anti-Roll Bar", "Torsion bar resisting body roll.", Subsystem.Suspension, 120, "impact_gun", "lift,wheels_removed", true, null, false, true);
            Add("wheel_bearings", "Wheel Bearings", "Sealed wheel hub bearings.", Subsystem.Suspension, 96, "press", "lift,wheels_removed,brake_discs", true, null, false, true);

            // Electrical.
            Add("battery", "Battery", "12V lead-acid starter battery.", Subsystem.Electrical, 145, "ratchet", "", false, null, false, false);
            Add("alternator", "Alternator", "Belt-driven charging alternator.", Subsystem.Electrical, 320, "ratchet", "hood,battery_negative_disconnected,timing_belt", true, null, false, false);
            Add("fuses", "Fuse Box", "Blade fuse distribution box.", Subsystem.Electrical, 54, "screwdriver", "battery_negative_disconnected", true);
            Add("relays", "Relays", "Automotive relay set.", Subsystem.Electrical, 48, "screwdriver", "battery_negative_disconnected", true);
            Add("wiring_harness", "Wiring Harness", "Main electrical wiring loom.", Subsystem.Electrical, 290, "screwdriver", "battery_negative_disconnected,hood", true);
            Add("electrical_sensors", "Sensors", "Temperature, pressure and position sensors.", Subsystem.Electrical, 178, "screwdriver", "battery_negative_disconnected", true);
            Add("ecu", "ECU", "Engine control unit and fuel map.", Subsystem.Electrical, 620, "screwdriver", "battery_negative_disconnected", false);

            // Cooling.
            Add("radiator", "Radiator", "Aluminium radiator core for coolant heat exchange.", Subsystem.Cooling, 260, "ratchet", "hood,coolant_hoses,coolant_drained", true, null, false, false, FluidKind.Coolant);
            Add("cooling_fans", "Cooling Fans", "Electric radiator cooling fans.", Subsystem.Cooling, 190, "screwdriver", "battery_negative_disconnected,radiator", true);
            Add("thermostat", "Thermostat", "Coolant temperature regulating valve.", Subsystem.Cooling, 64, "ratchet", "coolant_drained,coolant_hoses", true, null, false, false);
            Add("water_pump", "Water Pump", "Impeller pump circulating coolant.", Subsystem.Cooling, 150, "ratchet", "coolant_drained,coolant_hoses,timing_belt", true, null, false, true);
            Add("coolant_hoses", "Coolant Hoses", "Rubber radiator and heater hoses.", Subsystem.Cooling, 52, "screwdriver", "hood", true);
            Add("expansion_tank", "Expansion Tank", "Coolant expansion reservoir and cap.", Subsystem.Cooling, 58, "screwdriver", "coolant_drained", true, null, false, false, FluidKind.Coolant);

            // Body.
            Add("doors", "Doors", "Left and right door shells.", Subsystem.Body, 480, "ratchet", "", true);
            Add("bumpers", "Bumpers", "Front and rear bumper covers.", Subsystem.Body, 310, "ratchet", "", true);
            Add("fenders", "Fenders", "Front wing panels.", Subsystem.Body, 340, "ratchet", "", true);
            Add("roof", "Roof", "Roof skin and headliner frame.", Subsystem.Body, 520, "welder", "", true);
            Add("trunk", "Trunk", "Boot lid panel.", Subsystem.Body, 280, "ratchet", "", true);
            Add("glass", "Glass", "Windscreen and side glass set.", Subsystem.Body, 360, "screwdriver", "", false);
            Add("headlights", "Headlights", "Front headlight assemblies.", Subsystem.Body, 240, "screwdriver", "", true);
            Add("mirrors", "Mirrors", "Side mirror pair.", Subsystem.Body, 94, "screwdriver", "", true);

            // Interior.
            Add("seats", "Seats", "Front and rear seat set.", Subsystem.Interior, 340, "ratchet", "", true);
            Add("dashboard", "Dashboard", "Dashboard shell and trim.", Subsystem.Interior, 260, "screwdriver", "", true);
            Add("steering_wheel", "Steering Wheel", "Leather steering wheel.", Subsystem.Interior, 120, "ratchet", "", true);
            Add("pedals", "Pedals", "Pedal box assembly.", Subsystem.Interior, 86, "ratchet", "", true);
            Add("instrument_cluster", "Instrument Cluster", "Gauge cluster and display.", Subsystem.Interior, 190, "screwdriver", "", true);
            Add("console", "Center Console", "Center console and shifter trim.", Subsystem.Interior, 140, "screwdriver", "", true);
            Add("upholstery", "Upholstery", "Seat fabric and headliner trim.", Subsystem.Interior, 220, "welder", "", true);

            // Assign engine-bay diagram positions for visual interactive views.
            List<string> bayOrder = new List<string>
            {
                "hood", "radiator", "cooling_fans", "coolant_hoses", "expansion_tank", "battery", "fuses", "relays", "ecu",
                "thermostat", "water_pump", "alternator", "wiring_harness", "electrical_sensors", "starter_motor", "ignition_coils", "air_filter", "brake_fluid",
                "engine_block", "cylinder_head", "intake_manifold", "exhaust_manifold", "oil_filter", "timing_belt", "timing_chain", "oil_pump", "turbo",
                "pistons", "connecting_rods", "crankshaft", "camshaft", "valves", "spark_plugs", "injectors"
            };
            for (int i = 0; i < bayOrder.Count; i++)
            {
                ComponentTemplate t = d[bayOrder[i]];
                t.DiagramX = 8f + (i % 9) * 68f;
                t.DiagramY = 28f + (i / 9) * 74f;
                t.DiagramW = 60f;
                t.DiagramH = 54f;
            }

            return d;
        }

        /// <summary>
        /// Creates the components using the specified model
        /// </summary>
        /// <param name="model">The model</param>
        /// <param name="rng">The rng</param>
        /// <returns>The list</returns>
        public static List<VehicleComponent> CreateComponents(VehicleModelDefinition model, Random rng)
        {
            List<VehicleComponent> list = new List<VehicleComponent>();
            foreach (KeyValuePair<string, ComponentTemplate> pair in Templates)
            {
                ComponentTemplate t = pair.Value;
                // Turbo and racing-specific items are only present on performance models.
                if (t.Id == "turbo" && model.Category != VehicleCategory.Sports && model.Category != VehicleCategory.Race) continue;
                if (t.Id == "timing_chain" && model.Category != VehicleCategory.Luxury && model.Category != VehicleCategory.Race) continue;
                float quality = 70f + (float)rng.NextDouble() * 25f;
                float baseCondition = 72f + (float)rng.NextDouble() * 26f;
                VehicleComponent c = new VehicleComponent
                {
                    Id = model.Id + ":" + t.Id,
                    TemplateId = t.Id,
                    Name = t.Name,
                    Subsystem = t.Subsystem,
                    Condition = baseCondition,
                    Wear = 100f - baseCondition,
                    Damage = Math.Max(0f, (float)rng.NextDouble() * 6f),
                    Dirt = (float)rng.NextDouble() * 12f,
                    Corrosion = (float)rng.NextDouble() * 5f,
                    Temperature = 24f,
                    Quality = quality,
                    Reliability = Math.Max(30f, quality - (100f - baseCondition) * 0.25f),
                    Installed = true,
                    Connected = true,
                    Repairable = t.Repairable,
                    Price = (int)Math.Round(t.BasePrice * (0.8f + quality / 500f)),
                    EngineFamily = t.EngineFamily ?? string.Empty,
                    TorqueSensitive = t.TorqueSensitive,
                    Prerequisites = new List<string>(t.Prerequisites)
                };
                list.Add(c);
            }
            return list;
        }

        /// <summary>
        /// Creates the fluids
        /// </summary>
        /// <returns>The </returns>
        public static Dictionary<FluidKind, FluidState> CreateFluids()
        {
            Dictionary<FluidKind, FluidState> d = new Dictionary<FluidKind, FluidState>();
            d[FluidKind.EngineOil] = new FluidState { Kind = FluidKind.EngineOil, Name = "Engine Oil", Level = 88f, Capacity = 4.5f, Quality = 88f };
            d[FluidKind.Coolant] = new FluidState { Kind = FluidKind.Coolant, Name = "Coolant", Level = 90f, Capacity = 6f, Quality = 90f };
            d[FluidKind.BrakeFluid] = new FluidState { Kind = FluidKind.BrakeFluid, Name = "Brake Fluid", Level = 92f, Capacity = 1f, Quality = 90f };
            d[FluidKind.PowerSteering] = new FluidState { Kind = FluidKind.PowerSteering, Name = "Power Steering Fluid", Level = 90f, Capacity = 1f, Quality = 90f };
            d[FluidKind.TransmissionOil] = new FluidState { Kind = FluidKind.TransmissionOil, Name = "Transmission Oil", Level = 90f, Capacity = 2.2f, Quality = 88f };
            d[FluidKind.Fuel] = new FluidState { Kind = FluidKind.Fuel, Name = "Fuel", Level = 65f, Capacity = 50f, Quality = 92f };
            return d;
        }

        /// <summary>
        /// Creates the tires using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The list</returns>
        public static List<TireState> CreateTires(TireType type = TireType.Touring)
        {
            string[] positions = { "Front Left", "Front Right", "Rear Left", "Rear Right" };
            List<TireState> list = new List<TireState>();
            for (int i = 0; i < 4; i++)
            {
                list.Add(new TireState
                {
                    Index = i, Position = positions[i], Type = type, PressurePsi = 32f, Wear = 8f, Damage = 0f,
                    Mounted = true, Balanced = true
                });
            }
            return list;
        }
    }
}
