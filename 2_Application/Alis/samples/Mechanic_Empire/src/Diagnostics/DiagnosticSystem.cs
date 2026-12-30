// --------------------------------------------------------------------------
//  File:DiagnosticSystem.cs
//  Alis: MECHANIC EMPIRE - inspection, OBD/electrical/pressure diagnostics and fault discovery
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The diagnostic system class
    /// </summary>
    public static class DiagnosticSystem
    {
        /// <summary>
        /// Tools the id using the specified tool
        /// </summary>
        /// <param name="tool">The tool</param>
        /// <returns>The string</returns>
        public static string ToolId(DiagnosticTool tool)
        {
            switch (tool)
            {
                case DiagnosticTool.ObdScanner: return "obd_scanner";
                case DiagnosticTool.Multimeter: return "multimeter";
                case DiagnosticTool.BatteryTester: return "battery_tester";
                case DiagnosticTool.OilPressureGauge: return "pressure_gauge";
                case DiagnosticTool.CompressionTester: return "compression_tester";
                case DiagnosticTool.Thermometer: return "thermometer";
                case DiagnosticTool.CoolantPressureTester: return "coolant_tester";
                default: return string.Empty;
            }
        }

        /// <summary>
        /// Tools the name using the specified tool
        /// </summary>
        /// <param name="tool">The tool</param>
        /// <returns>The string</returns>
        public static string ToolName(DiagnosticTool tool)
        {
            switch (tool)
            {
                case DiagnosticTool.ObdScanner: return "OBD Scanner";
                case DiagnosticTool.Multimeter: return "Multimeter";
                case DiagnosticTool.BatteryTester: return "Battery Tester";
                case DiagnosticTool.OilPressureGauge: return "Pressure Gauge";
                case DiagnosticTool.CompressionTester: return "Compression Tester";
                case DiagnosticTool.Thermometer: return "Infrared Thermometer";
                case DiagnosticTool.CoolantPressureTester: return "Coolant Pressure Tester";
                default: return "Visual Inspection";
            }
        }

        /// <summary>
        /// Inspects the vehicle using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <returns>The service result</returns>
        public static ServiceResult InspectVehicle(MechanicGame game, string vehicleId)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null) return ServiceResult.Fail("Vehicle not found.");
            WorkOrder order = game.FindOrderForVehicle(vehicleId);
            game.EnsureFaults(vehicle);
            int revealed = 0;
            foreach (FaultInstance fault in vehicle.Faults)
            {
                if (fault.Resolved) continue;
                if (fault.VisibleOnInspection && !fault.Discovered)
                {
                    fault.Discovered = true;
                    revealed++;
                }
            }
            if (order != null && order.State == WorkOrderState.Pending) order.State = WorkOrderState.Inspection;
            game.AdvanceHours(0.2f);
            game.AddLedger("Inspection", 0);
            game.ShowNotice(revealed > 0
                ? "Visual inspection found " + revealed + " visible problem(s)."
                : "Visual inspection complete. Use diagnostic tools to find hidden faults.");
            return ServiceResult.Ok(revealed.ToString());
        }

        /// <summary>
        /// Tools the for using the specified tool
        /// </summary>
        /// <param name="tool">The tool</param>
        /// <returns>The tool</returns>
        public static DiagnosticTool ToolFor(DiagnosticTool tool)
        {
            return tool;
        }

        /// <summary>
        /// Runs the tool using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="tool">The tool</param>
        /// <returns>The service result</returns>
        public static ServiceResult RunTool(MechanicGame game, string vehicleId, DiagnosticTool tool)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null) return ServiceResult.Fail("Vehicle not found.");
            string requiredTool = ToolId(tool);
            if (!string.IsNullOrEmpty(requiredTool))
            {
                if (!game.HasTool(requiredTool)) return ServiceResult.Fail("Tool not owned: " + ToolName(tool));
            }
            game.EnsureFaults(vehicle);
            WorkOrder order = game.FindOrderForVehicle(vehicleId);
            if (order != null && order.State == WorkOrderState.Pending) order.State = WorkOrderState.Inspection;
            if (order != null && order.State == WorkOrderState.Inspection) order.State = WorkOrderState.Diagnosis;

            int found = 0;
            List<string> names = new List<string>();
            foreach (FaultInstance fault in vehicle.Faults)
            {
                if (fault.Resolved) continue;
                bool matches = tool == DiagnosticTool.None
                    ? fault.VisibleOnInspection
                    : fault.RequiredTool == tool ||
                      (tool == DiagnosticTool.CompressionTester && (fault.Kind == FaultKind.Misfire || fault.Kind == FaultKind.Overheating)) ||
                      (tool == DiagnosticTool.ObdScanner && (fault.Kind == FaultKind.Misfire || fault.Kind == FaultKind.InjectionProblem ||
                                                              fault.Kind == FaultKind.SensorFault || fault.Kind == FaultKind.ElectricalFault ||
                                                              fault.Kind == FaultKind.CloggedFilter));
                if (!matches) continue;
                if (!fault.Discovered)
                {
                    fault.Discovered = true;
                    found++;
                }
                if (!names.Contains(fault.Name)) names.Add(fault.Name);
            }

            float duration = tool == DiagnosticTool.None ? 0.15f : 0.35f;
            game.AdvanceHours(duration);
            DiagnosisRecord record = new DiagnosisRecord
            {
                Day = game.Day,
                VehicleId = vehicleId,
                Tool = tool,
                Findings = found,
                Summary = found > 0 ? ToolName(tool) + " found " + found + " new fault(s)." : ToolName(tool) + " found no new faults.",
                Detail = names.Count > 0 ? string.Join(", ", names) : "System readings nominal."
            };
            game.DiagnosisLog.Add(record);
            game.AddLedger("Diagnostic: " + ToolName(tool), 0);
            game.ShowNotice(record.Summary);
            game.PlaySfx("sfx_scan.wav");
            return ServiceResult.Ok(record.Summary);
        }

        /// <summary>
        /// Confirms the fault using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="faultId">The fault id</param>
        /// <returns>The service result</returns>
        public static ServiceResult ConfirmFault(MechanicGame game, string vehicleId, string faultId)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null) return ServiceResult.Fail("Vehicle not found.");
            foreach (FaultInstance fault in vehicle.Faults)
            {
                if (fault.Id == faultId && fault.Discovered && !fault.Resolved)
                {
                    fault.Confirmed = true;
                    game.ShowNotice("Fault confirmed: " + fault.Name);
                    return ServiceResult.Ok(fault.Name);
                }
            }
            return ServiceResult.Fail("Fault cannot be confirmed yet.");
        }

        /// <summary>
        /// Actives the discovered using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <returns>The list</returns>
        public static List<FaultInstance> ActiveDiscovered(VehicleRecord vehicle)
        {
            List<FaultInstance> list = new List<FaultInstance>();
            for (int i = 0; i < vehicle.Faults.Count; i++)
            {
                if (!vehicle.Faults[i].Resolved && vehicle.Faults[i].Discovered) list.Add(vehicle.Faults[i]);
            }
            return list;
        }

        /// <summary>
        /// Requireds the repair quote using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicle">The vehicle</param>
        /// <returns>The int</returns>
        public static int RequiredRepairQuote(MechanicGame game, VehicleRecord vehicle)
        {
            int total = 0;
            foreach (FaultInstance fault in vehicle.Faults)
            {
                if (fault.Resolved) continue;
                ComponentTemplate template = ComponentDatabase.Get(fault.TargetId);
                if (template != null)
                {
                    int part = Math.Max(20, (int)Math.Round(template.BasePrice * 0.72f));
                    int labor = 70 + (int)fault.Severity;
                    total += part + labor;
                }
                else
                {
                    total += 140;
                }
            }
            return Math.Max(120, total);
        }
    }
}
