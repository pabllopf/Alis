// --------------------------------------------------------------------------
//  File:MechanicGame.Save.cs
//  Alis: MECHANIC EMPIRE - persistent text save/load and quick slots
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The mechanic game class
    /// </summary>
    public sealed partial class MechanicGame
    {
        /// <summary>
        /// The save header
        /// </summary>
        public const string SaveHeader = "MECHANIC_EMPIRE_SAVE_V1";

        /// <summary>
        /// Resolves the save directory
        /// </summary>
        /// <returns>The string</returns>
        public string ResolveSaveDirectory()
        {
            if (!string.IsNullOrWhiteSpace(SaveDirectory)) return SaveDirectory;
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Path.GetTempPath();
            return Path.Combine(root, "MechanicEmpire", "Saves");
        }

        /// <summary>
        /// Saves the path using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The string</returns>
        public string SavePath(int slot)
        {
            return Path.Combine(ResolveSaveDirectory(), "slot" + Math.Max(1, slot).ToString(CultureInfo.InvariantCulture) + ".sav");
        }

        /// <summary>
        /// Hases the save using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        public bool HasSave(int slot)
        {
            return File.Exists(SavePath(slot));
        }

        /// <summary>
        /// Saves the to slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <param name="message">The message</param>
        /// <returns>The bool</returns>
        public bool SaveToSlot(int slot, out string message)
        {
            SaveSlot = Math.Max(1, slot);
            return SaveToFile(SavePath(slot), out message);
        }

        /// <summary>
        /// Loads the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <param name="message">The message</param>
        /// <returns>The ok</returns>
        public bool LoadSlot(int slot, out string message)
        {
            bool ok = LoadFromFile(SavePath(slot), out message);
            if (ok) SaveSlot = Math.Max(1, slot);
            return ok;
        }

        /// <summary>
        /// Saves the to file using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="message">The message</param>
        /// <returns>The bool</returns>
        public bool SaveToFile(string path, out string message)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                CultureInfo inv = CultureInfo.InvariantCulture;
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(SaveHeader);
                sb.AppendLine("CORE|" + Day + "|" + TimeOfDay.ToString("R", inv) + "|" + Cash + "|" + Debt + "|" +
                              ReputationXp + "|" + ReputationTier + "|" + NextId + "|" + _nextLedgerId + "|" +
                              _nextEventId + "|" + _eventTimerHours.ToString("R", inv) + "|" + ActiveVehicleId + "|" +
                              ActiveOrderId + "|" + (int)ActiveView + "|" + SelectedToolId + "|" + (int)SelectedDiagnosticTool + "|" +
                              EngineZoom.ToString("R", inv));
                foreach (ToolDefinition tool in Tools.Values)
                {
                    sb.AppendLine("TOOL|" + tool.Id + "|" + (tool.Owned ? 1 : 0) + "|" + tool.Condition.ToString("R", inv));
                }
                foreach (string id in Upgrades) sb.AppendLine("UPG|" + id);
                foreach (WarehouseItem item in Warehouse)
                {
                    sb.AppendLine("STOCK|" + item.TemplateId + "|" + item.Quantity + "|" + item.Quality.ToString("R", inv) + "|" +
                                  item.UnitCost + "|" + item.SupplierId);
                }
                foreach (Customer c in Customers)
                {
                    sb.AppendLine("CUS|" + c.Id + "|" + Escape(c.Name) + "|" + c.PortraitIndex + "|" + c.Budget + "|" +
                                  c.Exigency + "|" + c.PatienceHours.ToString("R", inv) + "|" + Escape(c.Preference) + "|" + c.History);
                }
                foreach (VehicleRecord v in Vehicles)
                {
                    sb.AppendLine("VEH|" + v.Id + "|" + v.ModelId + "|" + v.MileageKm + "|" + Escape(v.Plate) + "|" +
                                  Escape(v.PaintColor) + "|" + (int)v.Finish + "|" + Escape(v.RimStyle) + "|" + Escape(v.Vinyl) + "|" +
                                  (v.OwnedByPlayer ? 1 : 0) + "|" + (v.IsRestorationProject ? 1 : 0) + "|" + (v.Restored ? 1 : 0) + "|" +
                                  (v.InWorkshop ? 1 : 0) + "|" + (v.Sold ? 1 : 0) + "|" + v.ValueMultiplier.ToString("R", inv) + "|" +
                                  (v.AlignmentOk ? 1 : 0) + "|" + Escape(string.Join(",", v.InstalledMods)));
                    foreach (VehicleComponent c in v.Components)
                    {
                        sb.AppendLine("CMP|" + v.Id + "|" + c.Id + "|" + c.TemplateId + "|" + Escape(c.Name) + "|" +
                                      c.Condition.ToString("R", inv) + "|" + c.Wear.ToString("R", inv) + "|" + c.Damage.ToString("R", inv) + "|" +
                                      c.Dirt.ToString("R", inv) + "|" + c.Corrosion.ToString("R", inv) + "|" + c.Temperature.ToString("R", inv) + "|" +
                                      c.Quality.ToString("R", inv) + "|" + c.Reliability.ToString("R", inv) + "|" + (c.Installed ? 1 : 0) + "|" +
                                      (c.Connected ? 1 : 0) + "|" + (c.FastenersRemoved ? 1 : 0) + "|" + (c.NegativeDisconnected ? 1 : 0) + "|" +
                                      (c.PositiveDisconnected ? 1 : 0) + "|" + (c.Misinstalled ? 1 : 0) + "|" + (c.Repairable ? 1 : 0) + "|" +
                                      c.Price.ToString("R", inv) + "|" + Escape(c.EngineFamily) + "|" + (c.TorqueSensitive ? 1 : 0) + "|" +
                                      Escape(string.Join(",", c.Prerequisites)) + "|" + Escape(string.Join(",", c.CompletedSteps)));
                    }
                    foreach (FluidState f in v.Fluids.Values)
                    {
                        sb.AppendLine("FLU|" + v.Id + "|" + (int)f.Kind + "|" + f.Level.ToString("R", inv) + "|" +
                                      f.Capacity.ToString("R", inv) + "|" + f.Quality.ToString("R", inv) + "|" +
                                      f.Temperature.ToString("R", inv) + "|" + (f.Leaking ? 1 : 0));
                    }
                    foreach (TireState t in v.Tires)
                    {
                        sb.AppendLine("TRE|" + v.Id + "|" + t.Index + "|" + Escape(t.Position) + "|" + (int)t.Type + "|" +
                                      t.PressurePsi.ToString("R", inv) + "|" + t.Wear.ToString("R", inv) + "|" + t.Damage.ToString("R", inv) + "|" +
                                      (t.Mounted ? 1 : 0) + "|" + (t.Balanced ? 1 : 0));
                    }
                    foreach (FaultInstance f in v.Faults)
                    {
                        sb.AppendLine("FLT|" + v.Id + "|" + f.Id + "|" + (int)f.Kind + "|" + f.TargetId + "|" + Escape(f.Name) + "|" +
                                      Escape(f.Description) + "|" + (int)f.RequiredTool + "|" + f.Severity.ToString("R", inv) + "|" +
                                      (f.Discovered ? 1 : 0) + "|" + (f.Confirmed ? 1 : 0) + "|" + (f.Resolved ? 1 : 0) + "|" +
                                      (f.VisibleOnInspection ? 1 : 0) + "|" + Escape(f.Symptom));
                    }
                }
                foreach (WorkOrder o in Orders)
                {
                    sb.AppendLine("ORD|" + o.Id + "|" + o.CustomerId + "|" + o.VehicleId + "|" + Escape(o.ReportedProblem) + "|" +
                                  (int)o.State + "|" + o.QuoteAmount + "|" + (o.QuoteSent ? 1 : 0) + "|" + (o.QuoteApproved ? 1 : 0) + "|" +
                                  o.DeadlineDay + "|" + o.DeadlineHour + "|" + o.Reward + "|" + o.Satisfaction + "|" + (o.Paid ? 1 : 0) + "|" +
                                  (o.InvoiceIssued ? 1 : 0) + "|" + o.AssignedEmployeeId + "|" + (o.Urgent ? 1 : 0) + "|" + o.CreatedDay);
                }
                foreach (Employee e in Employees)
                {
                    sb.AppendLine("EMP|" + e.Id + "|" + Escape(e.Name) + "|" + (int)e.Role + "|" + e.Skill.ToString("R", inv) + "|" +
                                  e.Experience.ToString("R", inv) + "|" + e.Speed.ToString("R", inv) + "|" + e.Precision.ToString("R", inv) + "|" +
                                  e.Salary + "|" + e.Fatigue.ToString("R", inv) + "|" + (e.Hired ? 1 : 0) + "|" + e.AssignedOrderId + "|" + e.PortraitIndex);
                }
                foreach (LedgerEntry l in Ledger)
                {
                    sb.AppendLine("LED|" + l.Id + "|" + l.Day + "|" + Escape(l.Description) + "|" + l.Amount + "|" + Escape(l.Category));
                }
                foreach (DiagnosisRecord r in DiagnosisLog)
                {
                    sb.AppendLine("DIA|" + r.Day + "|" + r.VehicleId + "|" + (int)r.Tool + "|" + Escape(r.Summary) + "|" + Escape(r.Detail) + "|" + r.Findings);
                }
                foreach (MechanicEventInstance e in Events)
                {
                    sb.AppendLine("EVT|" + e.Id + "|" + (int)e.Kind + "|" + Escape(e.Title) + "|" + Escape(e.Description) + "|" +
                                  e.RemainingHours.ToString("R", inv) + "|" + (e.Active ? 1 : 0) + "|" + e.TargetId + "|" + e.Value);
                }
                File.WriteAllText(path, sb.ToString());
                message = "Saved to slot " + SaveSlot;
                ShowNotice("Game saved.");
                return true;
            }
            catch (Exception ex)
            {
                message = "Save failed: " + ex.Message;
                ShowNotice(message);
                return false;
            }
        }

        /// <summary>
        /// Loads the from file using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="message">The message</param>
        /// <returns>The bool</returns>
        public bool LoadFromFile(string path, out string message)
        {
            try
            {
                if (!File.Exists(path))
                {
                    message = "Save file not found.";
                    return false;
                }
                string[] lines = File.ReadAllLines(path);
                if (lines.Length == 0 || lines[0].Trim() != SaveHeader)
                {
                    message = "Invalid save file header.";
                    return false;
                }
                CultureInfo inv = CultureInfo.InvariantCulture;
                ResetGameState(false);
                Vehicles.Clear();
                Customers.Clear();
                Orders.Clear();
                Employees.Clear();
                Warehouse.Clear();
                Ledger.Clear();
                DiagnosisLog.Clear();
                Events.Clear();
                Upgrades.Clear();
                _employeeProgress.Clear();
                ActiveVehicleId = string.Empty;
                ActiveOrderId = string.Empty;
                Screen = GameScreen.Workshop;
                foreach (string raw in lines)
                {
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    string[] p = raw.Split('|');
                    switch (p[0])
                    {
                        case "CORE":
                            Day = int.Parse(p[1], inv);
                            TimeOfDay = float.Parse(p[2], inv);
                            Cash = int.Parse(p[3], inv);
                            Debt = int.Parse(p[4], inv);
                            ReputationXp = int.Parse(p[5], inv);
                            ReputationTier = int.Parse(p[6], inv);
                            NextId = int.Parse(p[7], inv);
                            _nextLedgerId = int.Parse(p[8], inv);
                            _nextEventId = int.Parse(p[9], inv);
                            _eventTimerHours = float.Parse(p[10], inv);
                            ActiveVehicleId = p[11];
                            ActiveOrderId = p[12];
                            ActiveView = (VehicleView)int.Parse(p[13], inv);
                            SelectedToolId = p[14];
                            SelectedDiagnosticTool = (DiagnosticTool)int.Parse(p[15], inv);
                            EngineZoom = float.Parse(p[16], inv);
                            break;
                        case "TOOL":
                            if (Tools.TryGetValue(p[1], out ToolDefinition tool))
                            {
                                tool.Owned = p[2] == "1";
                                tool.Condition = float.Parse(p[3], inv);
                            }
                            break;
                        case "UPG":
                            Upgrades.Add(p[1]);
                            break;
                        case "STOCK":
                            Warehouse.Add(new WarehouseItem { TemplateId = p[1], Quantity = int.Parse(p[2], inv), Quality = float.Parse(p[3], inv), UnitCost = int.Parse(p[4], inv), SupplierId = p[5] });
                            break;
                        case "CUS":
                            Customers.Add(new Customer { Id = p[1], Name = Unescape(p[2]), PortraitIndex = int.Parse(p[3], inv), Budget = int.Parse(p[4], inv), Exigency = int.Parse(p[5], inv), PatienceHours = float.Parse(p[6], inv), Preference = Unescape(p[7]), History = int.Parse(p[8], inv) });
                            break;
                        case "VEH":
                        {
                            VehicleRecord v = new VehicleRecord
                            {
                                Id = p[1], ModelId = p[2], MileageKm = int.Parse(p[3], inv), Plate = Unescape(p[4]),
                                PaintColor = Unescape(p[5]), Finish = (PaintFinish)int.Parse(p[6], inv), RimStyle = Unescape(p[7]),
                                Vinyl = Unescape(p[8]), OwnedByPlayer = p[9] == "1", IsRestorationProject = p[10] == "1",
                                Restored = p[11] == "1", InWorkshop = p[12] == "1", Sold = p[13] == "1",
                                ValueMultiplier = float.Parse(p[14], inv), AlignmentOk = p[15] == "1"
                            };
                            string mods = Unescape(p[16]);
                            if (!string.IsNullOrEmpty(mods)) v.InstalledMods.AddRange(mods.Split(',', StringSplitOptions.RemoveEmptyEntries));
                            Vehicles.Add(v);
                            break;
                        }
                        case "CMP":
                        {
                            VehicleRecord v = FindVehicle(p[1]);
                            if (v == null) break;
                            VehicleComponent c = new VehicleComponent
                            {
                                Id = p[2], TemplateId = p[3], Name = Unescape(p[4]), Condition = float.Parse(p[5], inv),
                                Wear = float.Parse(p[6], inv), Damage = float.Parse(p[7], inv), Dirt = float.Parse(p[8], inv),
                                Corrosion = float.Parse(p[9], inv), Temperature = float.Parse(p[10], inv), Quality = float.Parse(p[11], inv),
                                Reliability = float.Parse(p[12], inv), Installed = p[13] == "1", Connected = p[14] == "1",
                                FastenersRemoved = p[15] == "1", NegativeDisconnected = p[16] == "1", PositiveDisconnected = p[17] == "1",
                                Misinstalled = p[18] == "1", Repairable = p[19] == "1", Price = float.Parse(p[20], inv),
                                EngineFamily = Unescape(p[21]), TorqueSensitive = p[22] == "1"
                            };
                            ComponentTemplate template = ComponentDatabase.Get(c.TemplateId);
                            if (template != null) c.Subsystem = template.Subsystem;
                            string prereq = Unescape(p[23]);
                            if (!string.IsNullOrEmpty(prereq)) c.Prerequisites.AddRange(prereq.Split(',', StringSplitOptions.RemoveEmptyEntries));
                            string steps = Unescape(p[24]);
                            if (!string.IsNullOrEmpty(steps))
                            {
                                foreach (string step in steps.Split(',', StringSplitOptions.RemoveEmptyEntries)) c.CompletedSteps.Add(step);
                            }
                            v.Components.Add(c);
                            break;
                        }
                        case "FLU":
                        {
                            VehicleRecord v = FindVehicle(p[1]);
                            if (v != null)
                            {
                                FluidKind kind = (FluidKind)int.Parse(p[2], inv);
                                v.Fluids[kind] = new FluidState { Kind = kind, Name = kind.ToString(), Level = float.Parse(p[3], inv), Capacity = float.Parse(p[4], inv), Quality = float.Parse(p[5], inv), Temperature = float.Parse(p[6], inv), Leaking = p[7] == "1" };
                            }
                            break;
                        }
                        case "TRE":
                        {
                            VehicleRecord v = FindVehicle(p[1]);
                            if (v != null)
                            {
                                v.Tires.Add(new TireState { Index = int.Parse(p[2], inv), Position = Unescape(p[3]), Type = (TireType)int.Parse(p[4], inv), PressurePsi = float.Parse(p[5], inv), Wear = float.Parse(p[6], inv), Damage = float.Parse(p[7], inv), Mounted = p[8] == "1", Balanced = p[9] == "1" });
                            }
                            break;
                        }
                        case "FLT":
                        {
                            VehicleRecord v = FindVehicle(p[1]);
                            if (v != null)
                            {
                                v.Faults.Add(new FaultInstance { Id = p[2], Kind = (FaultKind)int.Parse(p[3], inv), TargetId = p[4], Name = Unescape(p[5]), Description = Unescape(p[6]), RequiredTool = (DiagnosticTool)int.Parse(p[7], inv), Severity = float.Parse(p[8], inv), Discovered = p[9] == "1", Confirmed = p[10] == "1", Resolved = p[11] == "1", VisibleOnInspection = p[12] == "1", Symptom = Unescape(p[13]) });
                            }
                            break;
                        }
                        case "ORD":
                            Orders.Add(new WorkOrder { Id = p[1], CustomerId = p[2], VehicleId = p[3], ReportedProblem = Unescape(p[4]), State = (WorkOrderState)int.Parse(p[5], inv), QuoteAmount = int.Parse(p[6], inv), QuoteSent = p[7] == "1", QuoteApproved = p[8] == "1", DeadlineDay = int.Parse(p[9], inv), DeadlineHour = int.Parse(p[10], inv), Reward = int.Parse(p[11], inv), Satisfaction = int.Parse(p[12], inv), Paid = p[13] == "1", InvoiceIssued = p[14] == "1", AssignedEmployeeId = p[15], Urgent = p[16] == "1", CreatedDay = int.Parse(p[17], inv) });
                            break;
                        case "EMP":
                            Employees.Add(new Employee { Id = p[1], Name = Unescape(p[2]), Role = (EmployeeRole)int.Parse(p[3], inv), Skill = float.Parse(p[4], inv), Experience = float.Parse(p[5], inv), Speed = float.Parse(p[6], inv), Precision = float.Parse(p[7], inv), Salary = int.Parse(p[8], inv), Fatigue = float.Parse(p[9], inv), Hired = p[10] == "1", AssignedOrderId = p[11], PortraitIndex = int.Parse(p[12], inv) });
                            break;
                        case "LED":
                            Ledger.Add(new LedgerEntry { Id = int.Parse(p[1], inv), Day = int.Parse(p[2], inv), Description = Unescape(p[3]), Amount = int.Parse(p[4], inv), Category = Unescape(p[5]) });
                            break;
                        case "DIA":
                            DiagnosisLog.Add(new DiagnosisRecord { Day = int.Parse(p[1], inv), VehicleId = p[2], Tool = (DiagnosticTool)int.Parse(p[3], inv), Summary = Unescape(p[4]), Detail = Unescape(p[5]), Findings = int.Parse(p[6], inv) });
                            break;
                        case "EVT":
                            Events.Add(new MechanicEventInstance { Id = p[1], Kind = (MechanicEventKind)int.Parse(p[2], inv), Title = Unescape(p[3]), Description = Unescape(p[4]), RemainingHours = float.Parse(p[5], inv), Active = p[6] == "1", TargetId = p[7], Value = int.Parse(p[8], inv) });
                            break;
                    }
                }
                if (string.IsNullOrEmpty(ActiveVehicleId) || FindVehicle(ActiveVehicleId) == null)
                {
                    ActiveVehicleId = Vehicles.Count > 0 ? Vehicles[0].Id : string.Empty;
                }
                if (string.IsNullOrEmpty(ActiveOrderId) || FindOrder(ActiveOrderId) == null)
                {
                    ActiveOrderId = Orders.Count > 0 ? Orders[0].Id : string.Empty;
                }
                message = "Game loaded.";
                ShowNotice(message);
                return true;
            }
            catch (Exception ex)
            {
                message = "Load failed: " + ex.Message;
                ShowNotice(message);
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
            return (value ?? string.Empty).Replace("|", "/").Replace("\r", " ").Replace("\n", " ");
        }

        /// <summary>
        /// Unescapes the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string Unescape(string value)
        {
            return value ?? string.Empty;
        }
    }
}
