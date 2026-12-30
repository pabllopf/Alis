// --------------------------------------------------------------------------
//  File:ToolDatabase.cs
//  Alis: MECHANIC EMPIRE - interactive tools and repair operations
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The tool database class
    /// </summary>
    public static class ToolDatabase
    {
        /// <summary>
        /// The build tools
        /// </summary>
        private static readonly Dictionary<string, ToolDefinition> Tools = BuildTools();
        /// <summary>
        /// The build repairs
        /// </summary>
        private static readonly Dictionary<string, RepairOptionDefinition> Repairs = BuildRepairs();

        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyDictionary<string, ToolDefinition> All => Tools;
        /// <summary>
        /// Gets the value of the repair options
        /// </summary>
        public static IReadOnlyDictionary<string, RepairOptionDefinition> RepairOptions => Repairs;

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The tool definition</returns>
        public static ToolDefinition Get(string id)
        {
            return Tools.TryGetValue(id ?? string.Empty, out ToolDefinition tool) ? tool : null;
        }

        /// <summary>
        /// Gets the repair using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The repair option definition</returns>
        public static RepairOptionDefinition GetRepair(string id)
        {
            return Repairs.TryGetValue(id ?? string.Empty, out RepairOptionDefinition repair) ? repair : null;
        }

        /// <summary>
        /// Fors the action using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        /// <returns>An enumerable of tool definition</returns>
        public static IEnumerable<ToolDefinition> ForAction(string action)
        {
            foreach (KeyValuePair<string, ToolDefinition> pair in Tools)
            {
                if (ToolCanPerform(pair.Value.Id, action)) yield return pair.Value;
            }
        }

        /// <summary>
        /// Tools the can perform using the specified tool id
        /// </summary>
        /// <param name="toolId">The tool id</param>
        /// <param name="action">The action</param>
        /// <returns>The bool</returns>
        public static bool ToolCanPerform(string toolId, string action)
        {
            if (string.IsNullOrEmpty(action)) return true;
            if (string.IsNullOrEmpty(toolId)) return false;
            switch (action)
            {
                case "inspect": return true;
                case "disconnect_negative":
                case "disconnect_positive":
                case "connect_negative":
                case "connect_positive": return toolId == "wrench_set" || toolId == "ratchet" || toolId == "socket_set";
                case "remove_fasteners":
                case "attach_fasteners":
                case "disconnect": return toolId == "wrench_set" || toolId == "ratchet" || toolId == "socket_set" || toolId == "screwdriver" || toolId == "pliers" || toolId == "impact_gun";
                case "extract":
                case "install": return toolId == "ratchet" || toolId == "socket_set" || toolId == "wrench_set" || toolId == "engine_crane" || toolId == "lift" || toolId == "press" || toolId == "hammer" || toolId == "impact_gun";
                case "clean": return true;
                case "repair": return toolId == "ratchet" || toolId == "wrench_set" || toolId == "screwdriver" || toolId == "welder" || toolId == "grinder" || toolId == "sander" || toolId == "press" || toolId == "torque_wrench";
                case "diagnose": return toolId == "obd_scanner" || toolId == "multimeter" || toolId == "battery_tester" || toolId == "pressure_gauge" || toolId == "compression_tester" || toolId == "thermometer" || toolId == "coolant_tester";
                case "tire": return toolId == "tire_machine" || toolId == "balancer" || toolId == "compressor" || toolId == "pressure_gauge";
                case "lift": return toolId == "lift" || toolId == "jack";
                default: return true;
            }
        }

        /// <summary>
        /// Builds the tools
        /// </summary>
        /// <returns>The </returns>
        private static Dictionary<string, ToolDefinition> BuildTools()
        {
            Dictionary<string, ToolDefinition> d = new Dictionary<string, ToolDefinition>(StringComparer.OrdinalIgnoreCase);
            void Add(string id, string name, ToolCategory cat, int price, float speed, float precision, bool owned = false, string desc = "")
            {
                d[id] = new ToolDefinition { Id = id, Name = name, Category = cat, Price = price, Speed = speed, Precision = precision, Owned = owned, Description = desc };
            }
            Add("wrench_set", "Wrench Set", ToolCategory.Hand, 120, 1.0f, 0.85f, true, "Combination wrenches for fasteners and terminals.");
            Add("socket_set", "Socket Set", ToolCategory.Hand, 180, 1.15f, 0.9f, true, "Sockets and extensions for general disassembly.");
            Add("ratchet", "Ratchet", ToolCategory.Hand, 90, 1.15f, 0.88f, true, "Fast socket ratchet for tight spaces.");
            Add("screwdriver", "Screwdrivers", ToolCategory.Hand, 55, 1.05f, 0.86f, true, "Flat and Phillips drivers for trim, sensors and hoses.");
            Add("pliers", "Pliers", ToolCategory.Hand, 45, 0.9f, 0.8f, true, "Grips clips, connectors and small hoses.");
            Add("hammer", "Hammer", ToolCategory.Hand, 40, 0.85f, 0.72f, true, "Mechanical persuasion for joints and bushings.");
            Add("puller", "Bearing Puller", ToolCategory.Hand, 150, 0.95f, 0.9f, false, "Removes stubborn bearings and hubs.");
            Add("torque_wrench", "Torque Wrench", ToolCategory.Hand, 220, 0.95f, 0.99f, true, "Calibrated torque for head bolts and spark plugs.");
            Add("impact_gun", "Impact Gun", ToolCategory.Electric, 360, 1.7f, 0.8f, false, "High-speed loosening for suspension and wheel bolts.");
            Add("drill", "Drill", ToolCategory.Electric, 160, 1.3f, 0.78f, false, "Drilling and screw extraction.");
            Add("grinder", "Angle Grinder", ToolCategory.Electric, 190, 1.4f, 0.74f, false, "Removes rust, cuts metal and resurfaces discs.");
            Add("sander", "Sander", ToolCategory.Electric, 140, 1.35f, 0.8f, false, "Sands paint and polishes damaged surfaces.");
            Add("welder", "Welder", ToolCategory.Electric, 720, 1.0f, 0.82f, false, "Welds exhausts, body panels and brackets.");
            Add("lift", "Hydraulic Lift", ToolCategory.Machine, 1800, 1.5f, 0.9f, true, "Lifts vehicles for underside and wheel work.");
            Add("engine_crane", "Engine Crane", ToolCategory.Machine, 950, 1.0f, 0.84f, true, "Required for extracting heavy engine and gearbox assemblies.");
            Add("compressor", "Air Compressor", ToolCategory.Machine, 620, 1.25f, 0.82f, false, "Powers pneumatic tools and inflates tires.");
            Add("jack", "Hydraulic Jack", ToolCategory.Machine, 110, 1.0f, 0.8f, true, "Portable jack for wheel and brake jobs.");
            Add("press", "Hydraulic Press", ToolCategory.Machine, 860, 1.1f, 0.9f, false, "Presses bearings, bushings and ball joints.");
            Add("tire_machine", "Tire Changer", ToolCategory.Machine, 980, 1.3f, 0.86f, false, "Mounts and removes tires from rims.");
            Add("balancer", "Wheel Balancer", ToolCategory.Machine, 760, 1.25f, 0.9f, false, "Balances wheels to remove vibration.");
            Add("obd_scanner", "OBD Scanner", ToolCategory.Diagnostic, 240, 1.2f, 0.94f, true, "Reads engine and electrical fault codes.");
            Add("multimeter", "Multimeter", ToolCategory.Diagnostic, 120, 1.15f, 0.94f, true, "Tests voltage, continuity and charging output.");
            Add("battery_tester", "Battery Tester", ToolCategory.Diagnostic, 140, 1.25f, 0.96f, true, "Measures battery state of charge and cranking health.");
            Add("pressure_gauge", "Pressure Gauge", ToolCategory.Diagnostic, 110, 1.1f, 0.9f, true, "Checks oil, tire and hydraulic pressures.");
            Add("compression_tester", "Compression Tester", ToolCategory.Diagnostic, 190, 1.0f, 0.93f, false, "Checks cylinder compression and mechanical sealing.");
            Add("thermometer", "Infrared Thermometer", ToolCategory.Diagnostic, 90, 1.2f, 0.92f, true, "Measures engine and coolant temperature.");
            Add("coolant_tester", "Coolant Pressure Tester", ToolCategory.Diagnostic, 170, 1.0f, 0.93f, false, "Pressurises the cooling system to find leaks.");
            return d;
        }

        /// <summary>
        /// Builds the repairs
        /// </summary>
        /// <returns>The </returns>
        private static Dictionary<string, RepairOptionDefinition> BuildRepairs()
        {
            Dictionary<string, RepairOptionDefinition> d = new Dictionary<string, RepairOptionDefinition>(StringComparer.OrdinalIgnoreCase);
            void Add(string id, string name, string tool, int cost, float hours, float gain, float wear, float dirt, float corr, float dmg, string target = "")
            {
                d[id] = new RepairOptionDefinition { Id = id, Name = name, ToolId = tool, Cost = cost, Hours = hours, ConditionGain = gain, WearReduction = wear, DirtReduction = dirt, CorrosionReduction = corr, DamageReduction = dmg, TargetTemplateId = target };
            }
            Add("clean", "Clean Component", "", 6, 0.15f, 4, 0, 70, 0, 0);
            Add("derust", "Remove Rust", "grinder", 22, 0.4f, 10, 0, 10, 60, 5);
            Add("polish", "Polish & Refinish", "sander", 18, 0.35f, 10, 5, 10, 0, 22);
            Add("repair_electrical", "Repair Electrical", "welder", 28, 0.4f, 24, 0, 0, 0, 10);
            Add("repair_wiring", "Repair Wiring", "screwdriver", 14, 0.25f, 26, 0, 0, 0, 8, "wiring_harness");
            Add("replace_pads", "Fit New Pads", "ratchet", 34, 0.35f, 72, 0, 0, 0, 0, "brake_pads");
            Add("rectify_discs", "Resurface Discs", "grinder", 26, 0.4f, 30, 12, 0, 10, 0, "brake_discs");
            Add("repair_leak", "Seal Leak", "ratchet", 32, 0.35f, 30, 0, 0, 0, 10);
            Add("replace_filters", "Service Filter", "screwdriver", 12, 0.2f, 70, 0, 75, 0, 0);
            Add("replace_joints", "Rebuild Joint", "press", 42, 0.45f, 42, 10, 0, 0, 14);
            Add("repair_component", "Workshop Rebuild", "ratchet", 45, 0.5f, 28, 6, 0, 4, 8);
            return d;
        }
    }
}
