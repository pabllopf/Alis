// --------------------------------------------------------------------------
//  File:MechanicDirector.Panels.cs
//  Alis: MECHANIC EMPIRE - engine bay, diagnostics, inventory, orders, economy,
//  employees, upgrades, customization and test track screens
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The mechanic director class
    /// </summary>
    public sealed partial class MechanicDirector
    {
        /// <summary>
        /// Draws the engine screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEngineScreen(UiBatch ui)
        {
            DrawTopBar(ui);
            VehicleRecord v = _game.ActiveVehicle;
            if (v == null)
            {
                Label(ui, "No active vehicle.", 640f, 320f, Theme.MutedText, 1f, UiTextAlign.Center);
                if (Button(ui, 500f, 380f, 280f, 40f, "BACK")) _game.Screen = GameScreen.Workshop;
                return;
            }
            if (string.IsNullOrEmpty(_game.SelectedComponentTemplateId) && v.Components.Count > 0)
            {
                _game.SelectedComponentTemplateId = v.Components[0].TemplateId;
            }
            UiWidgets.Panel(ui, 14f, 76f, 778f, 560f, Theme, false, true);
            Label(ui, "ENGINE BAY  •  " + MechanicGame.VehicleDisplayName(v) + "  " + v.Plate, 30f, 88f, Theme.Accent, 0.88f);
            const float ex = 34f, ey = 110f, ew = 738f, eh = 390f;
            Image bay = GetImage("engine_bay.bmp");
            if (bay != null) ui.Image(bay, ex, ey, ew, eh);
            else ui.Rect(ex, ey, ew, eh, new Color(18, 22, 30, 255));
            float sx = ew / 640f, sy = eh / 360f;
            float zoom = Math.Max(0.72f, Math.Min(1.35f, _game.EngineZoom));
            VehicleComponent selected = SelectedComponent();
            foreach (KeyValuePair<string, ComponentTemplate> pair in ComponentDatabase.All)
            {
                ComponentTemplate t = pair.Value;
                if (t.DiagramX <= 0f && t.DiagramY <= 0f) continue;
                VehicleComponent c = v.FindComponent(t.Id);
                if (c == null) continue;
                float cx = ex + ew * 0.5f + (t.DiagramX + t.DiagramW * 0.5f - 320f) * sx * zoom;
                float cy = ey + eh * 0.5f + (t.DiagramY + t.DiagramH * 0.5f - 180f) * sy * zoom;
                float w = t.DiagramW * sx * zoom;
                float h = t.DiagramH * sy * zoom;
                float rx = cx - w * 0.5f, ry = cy - h * 0.5f;
                if (c == selected && t.Prerequisites.Count > 0)
                {
                    foreach (string req in t.Prerequisites)
                    {
                        ComponentTemplate rt = ComponentDatabase.Get(req);
                        VehicleComponent rc = v.FindComponent(req);
                        if (rt != null && rc != null && rt.DiagramX > 0f)
                        {
                            float px = ex + ew * 0.5f + (rt.DiagramX + rt.DiagramW * 0.5f - 320f) * sx * zoom;
                            float py = ey + eh * 0.5f + (rt.DiagramY + rt.DiagramH * 0.5f - 180f) * sy * zoom;
                            ui.Line(cx, cy, px, py, 2f, rc.Installed ? new Color(255, 92, 92, 190) : new Color(92, 214, 255, 180));
                        }
                    }
                }
                Image icon = ComponentImage(t.Id);
                if (icon != null)
                {
                    Color tint = c.Installed ? new Color(255, 255, 255, 255) : new Color(255, 255, 255, 55);
                    ui.Image(icon, rx, ry, w, h, tint);
                }
                if (c == selected) ui.Outline(rx - 3f, ry - 3f, w + 6f, h + 6f, 2.5f, Theme.BorderBright);
                else if (!c.Installed) ui.Outline(rx - 2f, ry - 2f, w + 4f, h + 4f, 1f, new Color(255, 110, 110, 170));
                else if (c.Misinstalled) ui.Outline(rx - 2f, ry - 2f, w + 4f, h + 4f, 2f, new Color(255, 150, 60, 230));
                if (_clickPending && Hover(rx, ry, w, h))
                {
                    _clickPending = false;
                    _game.SelectedComponentTemplateId = c.TemplateId;
                    _game.SelectedToolId = DisassemblySystem.DefaultToolFor(v, c, "extract");
                    _game.PlaySfx("sfx_click.wav");
                }
            }
            if (selected != null)
            {
                string blocking = DisassemblySystem.FirstBlockingPrerequisite(_game, v, selected);
                Label(ui, blocking.Length > 0 ? T("BLOCKED") + ": " + T(blocking) : T("ACCESS READY"), 44f, 482f,
                    blocking.Length > 0 ? Theme.Negative : Theme.Positive, 0.7f);
            }
            ActiveInteraction activeTask = _game.ActiveInteraction;
            if (activeTask != null)
            {
                Image animTool = ToolImage(activeTask.ToolId);
                ComponentTemplate activeTemplate = selected != null ? ComponentDatabase.Get(selected.TemplateId) : null;
                float targetX = ex + ew * 0.5f;
                float targetY = ey + eh * 0.5f;
                if (activeTemplate != null && activeTemplate.DiagramX > 0f)
                {
                    targetX = ex + ew * 0.5f + (activeTemplate.DiagramX + activeTemplate.DiagramW * 0.5f - 320f) * sx * zoom;
                    targetY = ey + eh * 0.5f + (activeTemplate.DiagramY + activeTemplate.DiagramH * 0.5f - 180f) * sy * zoom;
                }
                float t = activeTask.Elapsed * 9f;
                float toolX = ex + ew - 126f + (float)Math.Cos(t) * 12f;
                float toolY = ey + 26f + (float)Math.Sin(t * 1.4f) * 10f;
                float toolAngle = (float)Math.Sin(t * 1.6f) * 12f;
                ui.Rect(toolX - 8f, toolY - 8f, 78f, 78f, new Color(255, 170, 70, 34));
                ui.Line(toolX + 32f, toolY + 32f, targetX, targetY, 2f, new Color(255, 178, 74, 130));
                if (animTool != null) ui.Image(animTool, toolX, toolY, 62f, 62f, new Color(255, 255, 255, 255), toolAngle);
                float spark = (activeTask.Elapsed * 7f) % 1f;
                ui.Rect(targetX - 4f, targetY - 4f, 8f + spark * 10f, 8f + spark * 10f, new Color(255, 214, 120, (int)(160 * (1f - spark))));
                ui.Rect(toolX + 56f, toolY + 6f, 52f, 18f, new Color(8, 12, 20, 200));
                Label(ui, T(ActionName(activeTask.Action)), toolX + 60f, toolY + 9f, Theme.SelectedText, 0.62f, UiTextAlign.Left, false);
            }
            // Fluid service buttons.
            FluidKind[] fluids = { FluidKind.EngineOil, FluidKind.Coolant, FluidKind.BrakeFluid, FluidKind.TransmissionOil, FluidKind.Fuel };
            string[] fluidNames = { "OIL", "COOLANT", "BRAKE", "TRANS", "FUEL" };
            for (int i = 0; i < fluids.Length; i++)
            {
                FluidState fluid = v.Fluids[fluids[i]];
                bool drain = fluids[i] != FluidKind.Fuel && fluid.Level > 8f;
                string fluidLabel = (drain ? "DRAIN " : "CHANGE ") + fluidNames[i];
                if (Button(ui, 28f + i * 150f, 518f, 142f, 30f, fluidLabel, false, true, 0.68f))
                {
                    if (drain) ApplyResult(FluidSystem.DrainFluid(_game, v.Id, fluids[i]));
                    else ApplyResult(FluidSystem.RefillFluid(_game, v.Id, fluids[i], true));
                }
            }
            TireState tire = v.Tires.Count > 0 ? v.Tires[Math.Max(0, Math.Min(v.Tires.Count - 1, _tireIndex))] : null;
            if (Button(ui, 28f, 554f, 82f, 30f, "TIRE " + (_tireIndex + 1) + "/4", false, true, 0.66f)) _tireIndex = (_tireIndex + 1) % Math.Max(1, v.Tires.Count);
            if (Button(ui, 116f, 554f, 96f, 30f, "PRESSURE -", false, true, 0.66f) && tire != null)
                ApplyResult(TireSystem.SetPressure(_game, v.Id, _tireIndex, tire.PressurePsi - 2f, false));
            if (Button(ui, 218f, 554f, 96f, 30f, "PRESSURE +", false, true, 0.66f) && tire != null)
                ApplyResult(TireSystem.SetPressure(_game, v.Id, _tireIndex, tire.PressurePsi + 2f, true));
            if (Button(ui, 320f, 554f, 120f, 30f, tire != null && tire.Mounted ? "REMOVE WHEEL" : "MOUNT WHEEL", false, true, 0.66f) && tire != null)
            {
                ApplyResult(tire.Mounted ? TireSystem.RemoveWheel(_game, v.Id, _tireIndex) : TireSystem.MountWheel(_game, v.Id, _tireIndex));
                if (tire.Mounted) _tireIndex = (_tireIndex + 1) % Math.Max(1, v.Tires.Count);
            }
            if (Button(ui, 446f, 554f, 92f, 30f, "NEW TIRE", false, true, 0.66f))
                ApplyResult(TireSystem.ReplaceTire(_game, v.Id, _tireIndex, TireType.Touring));
            if (Button(ui, 544f, 554f, 92f, 30f, "BALANCE", false, true, 0.66f))
                ApplyResult(TireSystem.BalanceWheel(_game, v.Id, _tireIndex));
            if (Button(ui, 642f, 554f, 122f, 30f, "ALIGN", false, true, 0.66f))
                ApplyResult(TireSystem.AlignVehicle(_game, v.Id));
            if (tire != null)
            {
                Label(ui, tire.Position + "  " + tire.PressurePsi.ToString("0.0") + " PSI  " + T("WEAR") + " " + (int)tire.Wear + "%  " + T(tire.Type.ToString()) +
                    (tire.Balanced ? "  BALANCED" : "  UNBALANCED"), 34f, 596f, Theme.MutedText, 0.68f);
            }
            Label(ui, "Hold E: next dependency step  •  Q: tool  •  R: repair  •  X: replace  •  W/S/TAB: component", 394f, 682f, Theme.MutedText, 0.68f, UiTextAlign.Center);

            // Right inspector.
            UiWidgets.Panel(ui, 802f, 76f, 464f, 560f, Theme, false, true);
            Label(ui, "COMPONENT INSPECTOR", 818f, 88f, Theme.Accent, 0.9f);
            if (Button(ui, 1030f, 84f, 54f, 28f, "<", false, true, 0.72f)) CycleComponent(-1);
            if (Button(ui, 1090f, 84f, 54f, 28f, ">", false, true, 0.72f)) CycleComponent(1);
            if (Button(ui, 1160f, 84f, 42f, 28f, "+", false, true, 0.72f)) _game.EngineZoom = Math.Min(1.35f, _game.EngineZoom + 0.1f);
            if (Button(ui, 1208f, 84f, 42f, 28f, "-", false, true, 0.72f)) _game.EngineZoom = Math.Max(0.72f, _game.EngineZoom - 0.1f);
            if (selected != null)
            {
                Image icon = ComponentImage(selected.TemplateId);
                if (icon != null) ui.Image(icon, 818f, 112f, 82f, 82f);
                Label(ui, selected.Name, 912f, 116f, Theme.SelectedText, 0.92f);
                Label(ui, T(selected.Subsystem.ToString()) + "  •  " + (selected.Installed ? T("INSTALLED") : T("EXTRACTED")) + (selected.Connected ? "  •  " + T("CONNECTED") : "  •  " + T("DISCONNECTED")), 912f, 144f, Theme.MutedText, 0.68f);
                Label(ui, T("CONDITION") + " " + (int)selected.Condition + "%  " + T("WEAR") + " " + (int)selected.Wear + "%", 912f, 166f, Theme.Text, 0.7f);
                Label(ui, T("DAMAGE") + " " + (int)selected.Damage + "%  " + T("DIRT") + " " + (int)selected.Dirt + "%  " + T("CORROSION") + " " + (int)selected.Corrosion + "%", 818f, 204f, Theme.Text, 0.68f);
                Label(ui, T("QUALITY") + " " + (int)selected.Quality + "%  " + T("RELIABILITY") + " " + (int)selected.Reliability + "%  " + T("PRICE") + " $" + (int)selected.Price, 818f, 226f, Theme.Text, 0.68f);
                UiWidgets.ProgressBar(ui, 818f, 252f, 430f, 12f, selected.Condition / 100f, selected.Condition < 45f ? Theme.Negative : Theme.Accent, Theme, 4);
                string stateLine = T("FASTENERS") + ": " + (selected.FastenersRemoved ? T("REMOVED") : T("FITTED")) +
                    (selected.TemplateId == "battery" ? "   NEG: " + (selected.NegativeDisconnected ? T("OUT") : T("IN")) + "   POS: " + (selected.PositiveDisconnected ? T("OUT") : T("IN")) : string.Empty);
                Label(ui, stateLine, 818f, 274f, Theme.AccentSoft, 0.68f);
                string compat = DisassemblySystem.IsCompatible(v, selected) ? T("COMPATIBLE") : T("INCOMPATIBLE");
                Label(ui, compat + (selected.Misinstalled ? "  •  " + T("MISINSTALLED") : ""), 818f, 296f,
                    selected.Misinstalled || !DisassemblySystem.IsCompatible(v, selected) ? Theme.Negative : Theme.Positive, 0.68f);
                List<string> next = DisassemblySystem.NextActions(_game, v, selected);
                string nextLabel = next.Count > 0 ? ActionName(next[0]) : (selected.Installed && selected.Connected ? "CONNECTED / READY" : "NO ACTION");
                Label(ui, T("NEXT ACTION"), 818f, 324f, Theme.Accent, 0.78f);
                if (next.Count > 0)
                {
                    if (Button(ui, 818f, 348f, 430f, 38f, nextLabel, true, _game.ActiveInteraction == null, 0.76f))
                        PerformNextActionFor(v, selected);
                }
                else
                {
                    UiWidgets.Panel(ui, 818f, 348f, 430f, 38f, Theme, false, false);
                    Label(ui, nextLabel, 1033f, 358f, Theme.Positive, 0.72f, UiTextAlign.Center);
                }
                ToolDefinition tool = _game.Tool(_game.SelectedToolId);
                Label(ui, T("TOOL") + ": " + (tool != null ? T(tool.Name) : "-"), 818f, 400f, Theme.Text, 0.72f);
                if (Button(ui, 1050f, 392f, 92f, 30f, "NEXT TOOL", false, true, 0.66f)) CycleTool(1);
                if (Button(ui, 1148f, 392f, 100f, 30f, "AUTO TOOL", false, true, 0.66f))
                {
                    string auto = DisassemblySystem.DefaultToolFor(v, selected, next.Count > 0 ? next[0] : "extract");
                    _game.SelectedToolId = auto;
                    Flash("Tool: " + (_game.Tool(auto) != null ? _game.Tool(auto).Name : auto));
                }
                Label(ui, T("REPAIR & SERVICE"), 818f, 438f, Theme.Accent, 0.78f);
                if (Button(ui, 818f, 462f, 136f, 34f, "CLEAN")) ApplyResult(DisassemblySystem.StartRepair(_game, v.Id, selected.TemplateId, "clean", "ratchet"));
                if (Button(ui, 962f, 462f, 136f, 34f, "REPAIR")) ApplyResult(DisassemblySystem.StartRepair(_game, v.Id, selected.TemplateId, "repair_component", "ratchet"));
                if (Button(ui, 1106f, 462f, 142f, 34f, "DERUST")) ApplyResult(DisassemblySystem.StartRepair(_game, v.Id, selected.TemplateId, "derust", "grinder"));
                if (Button(ui, 818f, 504f, 430f, 38f, "REPLACE WITH NEW PART", false, _game.ActiveInteraction == null, 0.76f))
                {
                    ApplyResult(DisassemblySystem.InstallPartFromWarehouse(_game, v.Id, selected.TemplateId));
                }
                if (Button(ui, 818f, 552f, 204f, 34f, "OPEN VEHICLE")) _game.Screen = GameScreen.Vehicle;
                if (Button(ui, 1028f, 552f, 220f, 34f, "BACK TO WORKSHOP")) _game.Screen = GameScreen.Workshop;
                Label(ui, T("DEPENDENCIES") + ": " + (selected.Prerequisites.Count > 0 ? string.Join(", ", selected.Prerequisites.ConvertAll(p => T(p.Replace("_", " ")))) : T("NONE")), 818f, 604f, Theme.MutedText, 0.65f);
            }
            DrawInteractionBar(ui);
        }

        /// <summary>
        /// Draws the diagnostics screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDiagnosticsScreen(UiBatch ui)
        {
            DrawTopBar(ui);
            VehicleRecord v = _game.ActiveVehicle;
            WorkOrder order = _game.FindOrderForVehicle(_game.ActiveVehicleId);
            UiWidgets.Panel(ui, 14f, 76f, 392f, 560f, Theme, false, true);
            Label(ui, "DIAGNOSTIC BAY", 30f, 90f, Theme.Accent, 0.95f);
            if (v != null && order != null)
            {
                Customer c = _game.FindCustomer(order.CustomerId);
                Label(ui, MechanicGame.VehicleDisplayName(v) + "  " + v.Plate, 30f, 124f, Theme.Text, 0.82f);
                Label(ui, T("CLIENT") + ": " + (c != null ? c.Name : "-"), 30f, 154f, Theme.MutedText, 0.72f);
                Label(ui, T("REPORTED PROBLEM"), 30f, 192f, Theme.Accent, 0.78f);
                Label(ui, order.ReportedProblem, 30f, 218f, Theme.Text, 0.7f);
                Label(ui, T("ORDER STATE") + ": " + T(order.State.ToString()), 30f, 274f, Theme.AccentSoft, 0.78f);
                Label(ui, T("QUOTE") + ": " + (order.QuoteSent ? "$" + order.QuoteAmount + (order.QuoteApproved ? " " + T("APPROVED") : " " + T("REJECTED")) : T("NOT SENT")), 30f, 304f, order.QuoteApproved ? Theme.Positive : Theme.MutedText, 0.72f);
                if (order.State == WorkOrderState.Pending)
                {
                    if (Button(ui, 30f, 340f, 360f, 38f, "ACCEPT VEHICLE", true)) ApplyResult(_game.AcceptOrder(order.Id));
                }
                else
                {
                    if (Button(ui, 30f, 340f, 176f, 36f, "VISUAL INSPECT")) ApplyResult(DiagnosticSystem.InspectVehicle(_game, v.Id));
                    if (Button(ui, 214f, 340f, 176f, 36f, "SEND QUOTE")) ApplyResult(_game.SendQuote(order.Id));
                }
                Label(ui, T("CUSTOMER SYMPTOMS"), 30f, 402f, Theme.Accent, 0.78f);
                int sy = 430;
                foreach (FaultInstance f in v.Faults)
                {
                    if (f.Resolved || !f.Discovered) continue;
                    Label(ui, "• " + f.Symptom, 30f, sy, Theme.Text, 0.68f);
                    sy += 24;
                    if (sy > 580) break;
                }
                if (sy == 430) Label(ui, T("Run inspection and diagnostic tools to reveal hidden faults."), 30f, 430f, Theme.MutedText, 0.7f);
            }
            else Label(ui, "No active order.", 30f, 140f, Theme.MutedText, 0.8f);

            UiWidgets.Panel(ui, 418f, 76f, 430f, 560f, Theme, false, true);
            Label(ui, "DIAGNOSTIC TOOLS", 434f, 90f, Theme.Accent, 0.95f);
            for (int i = 0; i < AllDiagnosticTools.Length; i++)
            {
                DiagnosticTool dt = AllDiagnosticTools[i];
                string toolId = DiagnosticSystem.ToolId(dt);
                ToolDefinition def = _game.Tool(toolId);
                bool owned = def != null && _game.HasTool(toolId);
                string label = (i + 1) + ". " + T(DiagnosticSystem.ToolName(dt)) + (owned ? "" : "  [" + T("LOCKED") + "]");
                bool hover = Hover(434f, 118f + i * 40f, 398f, 34f);
                UiWidgets.Button(ui, 434f, 118f + i * 40f, 398f, 34f, label, _game.SelectedDiagnosticTool == dt, hover && owned, Theme, 0.72f, owned);
                if (owned && hover && _clickPending) { _clickPending = false; _game.SelectedDiagnosticTool = dt; _game.PlaySfx("sfx_click.wav"); }
                    _game.SelectedDiagnosticTool = dt;
            }
            if (Button(ui, 434f, 414f, 398f, 42f, "RUN TEST / SCAN", true, _game.ActiveVehicle != null && _game.ActiveInteraction == null, 0.84f))
                ApplyResult(DiagnosticSystem.RunTool(_game, _game.ActiveVehicleId, _game.SelectedDiagnosticTool));
            if (Button(ui, 434f, 468f, 190f, 36f, "CONFIRM DISCOVERED"))
            {
                if (v != null)
                {
                    int count = 0;
                    foreach (FaultInstance f in v.Faults) if (f.Discovered && !f.Resolved) { f.Confirmed = true; count++; }
                    Flash(count + " fault(s) confirmed.");
                }
            }
            if (Button(ui, 634f, 468f, 198f, 36f, "BACK")) _game.Screen = GameScreen.Workshop;
            Label(ui, "TEST LOG", 434f, 526f, Theme.Accent, 0.78f);
            int logStart = Math.Max(0, _game.DiagnosisLog.Count - 3);
            for (int i = logStart; i < _game.DiagnosisLog.Count; i++)
            {
                Label(ui, _game.DiagnosisLog[i].Summary, 434f, 552f + (i - logStart) * 24f, Theme.MutedText, 0.66f);
            }

            UiWidgets.Panel(ui, 860f, 76f, 406f, 560f, Theme, false, true);
            Label(ui, "FAULTS & EVIDENCE", 876f, 90f, Theme.Accent, 0.95f);
            if (v != null)
            {
                int shown = 0;
                foreach (FaultInstance f in v.Faults)
                {
                    if (f.Resolved) continue;
                    if (!f.Discovered)
                    {
                        Label(ui, "• " + T("UNDISCOVERED FAULT") + "  (diagnose with " + T(DiagnosticSystem.ToolName(f.RequiredTool)) + ")", 876f, 124f + shown * 82f, Theme.MutedText, 0.68f);
                        shown++;
                        if (shown >= 5) break;
                        continue;
                    }
                    float fy = 124f + shown * 82f;
                    UiWidgets.Panel(ui, 872f, fy, 382f, 74f, Theme, f.Confirmed, false);
                    Label(ui, f.Name + (f.Confirmed ? "  [" + T("CONFIRMED") + "]" : "  [" + T("DETECTED") + "]"), 884f, fy + 8f, f.Confirmed ? Theme.Positive : Theme.Accent, 0.78f);
                    Label(ui, T("PART") + ": " + T(f.TargetId.Replace("_", " ")) + "  •  " + T(DiagnosticSystem.ToolName(f.RequiredTool)), 884f, fy + 32f, Theme.Text, 0.66f);
                    if (!f.Confirmed && Button(ui, 1124f, fy + 38f, 118f, 28f, "CONFIRM", false, true, 0.66f))
                    {
                        ApplyResult(DiagnosticSystem.ConfirmFault(_game, v.Id, f.Id));
                    }
                    shown++;
                    if (shown >= 5) break;
                }
                if (shown == 0) Label(ui, T("NO ACTIVE FAULTS"), 876f, 130f, Theme.Positive, 0.82f);
            }
            Label(ui, "1-7 select tool  •  ENTER run test  •  C confirm  •  Q quote  •  ESC back", 640f, 660f, Theme.MutedText, 0.72f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the inventory screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawInventoryScreen(UiBatch ui)
        {
            DrawTopBar(ui);
            UiWidgets.Panel(ui, 14f, 76f, 792f, 560f, Theme, false, true);
            Label(ui, "WAREHOUSE & TOOL STORE", 30f, 90f, Theme.Accent, 0.95f);
            List<InventoryEntry> list = InventoryList;
            if (_inventoryIndex >= list.Count) _inventoryIndex = Math.Max(0, list.Count - 1);
            int start = Math.Max(0, Math.Min(Math.Max(0, list.Count - 14), _inventoryIndex - 7));
            for (int row = 0; row < 14 && start + row < list.Count; row++)
            {
                InventoryEntry e = list[start + row];
                float ry = 120f + row * 35f;
                bool sel = _inventoryIndex == start + row;
                if (Card(ui, 28f, ry, 756f, 32f, sel)) _inventoryIndex = start + row;
                Image icon = e.IsTool ? ToolImage(e.Id) : ComponentImage(e.Id);
                if (icon != null) ui.Image(icon, 34f, ry + 1f, 28f, 28f);
                Label(ui, e.Name, 70f, ry + 6f, sel ? Theme.SelectedText : Theme.Text, 0.72f);
                Label(ui, e.Detail, 420f, ry + 6f, Theme.MutedText, 0.68f);
                Label(ui, "$" + e.Price, 772f, ry + 6f, Theme.Accent, 0.72f, UiTextAlign.Right);
            }
            Label(ui, "UP/DOWN select  •  ENTER buy  •  ESC back", 410f, 622f, Theme.MutedText, 0.7f, UiTextAlign.Center);

            UiWidgets.Panel(ui, 818f, 76f, 448f, 560f, Theme, false, true);
            Label(ui, "PURCHASE", 834f, 90f, Theme.Accent, 0.95f);
            if (_inventoryIndex >= 0 && _inventoryIndex < list.Count)
            {
                InventoryEntry e = list[_inventoryIndex];
                Image icon = e.IsTool ? ToolImage(e.Id) : ComponentImage(e.Id);
                if (icon != null) ui.Image(icon, 838f, 124f, 96f, 96f);
                Label(ui, e.Name, 950f, 132f, Theme.SelectedText, 0.92f);
                Label(ui, e.IsTool ? T("TOOL") : T("COMPONENT") + "  •  " + T("STOCK") + " " + e.Stock, 950f, 164f, Theme.MutedText, 0.72f);
                Label(ui, T("LIST PRICE") + " $" + e.Price, 950f, 190f, Theme.Accent, 0.76f);
                if (Button(ui, 838f, 242f, 404f, 40f, "BUY SELECTED", true, true, 0.82f)) BuySelectedInventory();
            }
            Label(ui, "SUPPLIER", 834f, 306f, Theme.Accent, 0.8f);
            Supplier supplier = BusinessDatabase.AllSuppliers[Math.Max(0, Math.Min(_supplierIndex, BusinessDatabase.AllSuppliers.Count - 1))];
            UiWidgets.Panel(ui, 834f, 332f, 404f, 90f, Theme, false, false);
            Label(ui, supplier.Name, 850f, 344f, Theme.Text, 0.84f);
            Label(ui, T("PRICE") + " x" + supplier.PriceMultiplier.ToString("0.00") + "  " + T("AVAILABILITY") + " " + (int)(supplier.Availability * 100f) + "%  " + T("DELIVERY") + " " + supplier.DeliveryHours + "h", 850f, 372f, Theme.MutedText, 0.68f);
            if (Button(ui, 850f, 396f, 112f, 26f, "PREV", false, true, 0.66f)) _supplierIndex = (_supplierIndex + BusinessDatabase.AllSuppliers.Count - 1) % BusinessDatabase.AllSuppliers.Count;
            if (Button(ui, 970f, 396f, 112f, 26f, "NEXT", false, true, 0.66f)) _supplierIndex = (_supplierIndex + 1) % BusinessDatabase.AllSuppliers.Count;
            if (Button(ui, 834f, 446f, 404f, 38f, "SERVICE WORKSHOP TOOLS")) ApplyResult(_game.RepairWorkshopTools());
            Label(ui, T("LOW STOCK"), 834f, 502f, Theme.Accent, 0.78f);
            float wy = 528f;
            foreach (KeyValuePair<string, ComponentTemplate> pair in ComponentDatabase.All)
            {
                int qty = _game.WarehouseQuantity(pair.Key);
                if (qty > 0) continue;
                Label(ui, "• " + pair.Value.Name, 834f, wy, Theme.Negative, 0.66f);
                wy += 20f;
                if (wy > 618) break;
            }
            if (Button(ui, 1070f, 594f, 170f, 32f, "BACK")) _game.Screen = GameScreen.Workshop;
        }

        /// <summary>
        /// Draws the work orders screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorkOrdersScreen(UiBatch ui)
        {
            DrawTopBar(ui);
            UiWidgets.Panel(ui, 14f, 76f, 552f, 560f, Theme, false, true);
            Label(ui, "WORK ORDERS", 30f, 90f, Theme.Accent, 0.95f);
            for (int i = 0; i < _game.Orders.Count && i < 9; i++)
            {
                WorkOrder o = _game.Orders[i];
                float oy = 122f + i * 58f;
                bool sel = o.Id == _game.ActiveOrderId;
                if (Card(ui, 28f, oy, 520f, 52f, sel)) { _orderIndex = i; _game.SelectVehicle(o.VehicleId); }
                Customer c = _game.FindCustomer(o.CustomerId);
                VehicleRecord v = _game.FindVehicle(o.VehicleId);
                Label(ui, o.Id + (o.Urgent ? "  [URGENT]" : "") + "  " + T(o.State.ToString()), 40f, oy + 6f, o.Urgent ? Theme.Negative : Theme.Accent, 0.72f);
                Label(ui, (c != null ? c.Name : "-") + "  •  " + (v != null ? MechanicGame.VehicleDisplayName(v) : "-"), 40f, oy + 28f, Theme.Text, 0.68f);
            }
            WorkOrder order = _game.ActiveOrder;
            UiWidgets.Panel(ui, 580f, 76f, 686f, 560f, Theme, false, true);
            Label(ui, "ORDER DETAILS", 596f, 90f, Theme.Accent, 0.95f);
            if (order != null)
            {
                VehicleRecord v = _game.FindVehicle(order.VehicleId);
                Customer c = _game.FindCustomer(order.CustomerId);
                Label(ui, order.Id + "  —  " + T(order.State.ToString()), 596f, 124f, Theme.SelectedText, 1.0f);
                Label(ui, T("CLIENT") + ": " + (c != null ? c.Name : "-") + "   " + T("BUDGET") + " $" + (c != null ? c.Budget : 0) + "   " + T("DEADLINE") + " D" + order.DeadlineDay + " " + order.DeadlineHour + ":00", 596f, 154f, Theme.MutedText, 0.72f);
                Label(ui, T("VEHICLE") + ": " + (v != null ? MechanicGame.VehicleDisplayName(v) + "  " + v.Plate : "-"), 596f, 184f, Theme.Text, 0.82f);
                Label(ui, T("REPORTED PROBLEM"), 596f, 222f, Theme.Accent, 0.78f);
                Label(ui, order.ReportedProblem, 596f, 248f, Theme.Text, 0.72f);
                Label(ui, T("QUOTE") + ": " + (order.QuoteSent ? "$" + order.QuoteAmount + (order.QuoteApproved ? " " + T("APPROVED") : " " + T("REJECTED")) : T("NOT SENT")), 596f, 286f, Theme.AccentSoft, 0.76f);
                Label(ui, T("REWARD") + ": $" + (order.Reward > 0 ? order.Reward : order.QuoteAmount) + "   " + T("ASSIGNED") + ": " +
                    (string.IsNullOrEmpty(order.AssignedEmployeeId) ? T("NONE") : EmployeeName(order.AssignedEmployeeId)), 596f, 314f, Theme.MutedText, 0.72f);
                if (order.State == WorkOrderState.Pending)
                {
                    if (Button(ui, 596f, 356f, 200f, 40f, "ACCEPT VEHICLE", true)) ApplyResult(_game.AcceptOrder(order.Id));
                }
                if (order.State == WorkOrderState.Inspection || order.State == WorkOrderState.Diagnosis)
                {
                    if (Button(ui, 596f, 356f, 200f, 40f, "INSPECT")) ApplyResult(DiagnosticSystem.InspectVehicle(_game, order.VehicleId));
                    if (Button(ui, 806f, 356f, 200f, 40f, "DIAGNOSTICS")) { _game.Screen = GameScreen.Diagnostics; return; }
                    if (Button(ui, 1016f, 356f, 220f, 40f, "SEND QUOTE")) ApplyResult(_game.SendQuote(order.Id));
                }
                if (order.State == WorkOrderState.InProgress || order.State == WorkOrderState.WaitingParts || order.State == WorkOrderState.Testing)
                {
                    if (Button(ui, 596f, 356f, 200f, 40f, "ENGINE BAY")) { _game.Screen = GameScreen.Engine; return; }
                    if (Button(ui, 806f, 356f, 200f, 40f, "TEST TRACK")) { _game.Screen = GameScreen.TestTrack; return; }
                    if (Button(ui, 1016f, 356f, 220f, 40f, "BUY PARTS")) { _game.Screen = GameScreen.Inventory; return; }
                }
                if (order.State == WorkOrderState.Completed)
                {
                    if (Button(ui, 596f, 356f, 300f, 44f, "DELIVER & COLLECT PAYMENT", true)) ApplyResult(_game.DeliverOrder(order.Id));
                }
                if (Button(ui, 596f, 416f, 200f, 36f, "ASSIGN STAFF")) AssignNextEmployee(order);
                if (Button(ui, 806f, 416f, 200f, 36f, "OPEN VEHICLE")) { _game.Screen = GameScreen.Vehicle; return; }
                Label(ui, T("PARTS AVAILABLE") + ": " + (_game.PartsAvailableForOrder(v) ? T("YES") : T("NO")), 596f, 472f, _game.PartsAvailableForOrder(v) ? Theme.Positive : Theme.Negative, 0.74f);
                if (v != null)
                {
                    Label(ui, T("COMPONENTS") + ": " + v.Components.Count + "   " + T("ACTIVE FAULTS") + ": " + CountActiveFaults(v), 596f, 498f, Theme.MutedText, 0.72f);
                }
                if (Button(ui, 1064f, 590f, 176f, 34f, "BACK")) _game.Screen = GameScreen.Workshop;
            }
            Label(ui, "UP/DOWN select order  •  ENTER open vehicle  •  ESC back", 404f, 660f, Theme.MutedText, 0.72f, UiTextAlign.Center);
        }

        /// <summary>
        /// Employees the name using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The string</returns>
        private string EmployeeName(string id)
        {
            foreach (Employee e in _game.Employees) if (e.Id == id) return e.Name;
            return "-";
        }

        /// <summary>
        /// Counts the active faults using the specified v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The </returns>
        private int CountActiveFaults(VehicleRecord v)
        {
            int n = 0;
            foreach (FaultInstance f in v.Faults) if (!f.Resolved) n++;
            return n;
        }

        /// <summary>
        /// Assigns the next employee using the specified order
        /// </summary>
        /// <param name="order">The order</param>
        private void AssignNextEmployee(WorkOrder order)
        {
            List<Employee> hired = new List<Employee>();
            foreach (Employee e in _game.Employees) if (e.Hired) hired.Add(e);
            if (hired.Count == 0) { Flash("No employees hired."); return; }
            Employee chosen = hired[Math.Abs(_employeeIndex) % hired.Count];
            _employeeIndex = (_employeeIndex + 1) % hired.Count;
            ApplyResult(_game.AssignEmployee(order.Id, chosen.Id));
        }

        /// <summary>
        /// Draws the economy screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEconomyScreen(UiBatch ui)
        {
            DrawTopBar(ui);
            UiWidgets.Panel(ui, 14f, 76f, 460f, 560f, Theme, false, true);
            Label(ui, "ECONOMY & INVOICES", 30f, 90f, Theme.Accent, 0.95f);
            int income = 0, expense = 0;
            foreach (LedgerEntry entry in _game.Ledger)
            {
                if (entry.Amount >= 0) income += entry.Amount; else expense += -entry.Amount;
            }
            UiWidgets.Panel(ui, 32f, 126f, 198f, 92f, Theme, false, false);
            Label(ui, "CASH", 48f, 140f, Theme.MutedText, 0.72f);
            Label(ui, "$" + _game.Cash, 48f, 168f, MoneyColor(_game.Cash), 1.2f);
            UiWidgets.Panel(ui, 244f, 126f, 198f, 92f, Theme, false, false);
            Label(ui, "DEBT", 260f, 140f, Theme.MutedText, 0.72f);
            Label(ui, "$" + _game.Debt, 260f, 168f, _game.Debt > 0 ? Theme.Negative : Theme.Positive, 1.2f);
            Label(ui, T("INCOME") + ": $" + income, 34f, 248f, Theme.Positive, 0.82f);
            Label(ui, T("EXPENSES") + ": $" + expense, 34f, 278f, Theme.Negative, 0.82f);
            Label(ui, T("NET PROFIT") + ": $" + (income - expense), 34f, 308f, MoneyColor(income - expense), 0.9f);
            Label(ui, T("DAILY COSTS") + ": Rent $180 + electricity $" + (45 + _game.Upgrades.Count * 12) + " + salaries", 34f, 352f, Theme.MutedText, 0.7f);
            Label(ui, T("REPUTATION") + ": " + T(_game.CurrentReputationName) + " (" + _game.ReputationXp + " XP)", 34f, 388f, Theme.Accent, 0.8f);
            int next;
            _game.NextLevelProgress(out next);
            UiWidgets.ProgressBar(ui, 34f, 420f, 420f, 14f, next > 0 ? Math.Min(1f, _game.ReputationXp / (float)next) : 1f, Theme.Accent, Theme, 4);
            Label(ui, T("WORKSHOP ZONES") + ": " + _game.Upgrades.Count + " " + T("UPGRADES INSTALLED"), 34f, 464f, Theme.MutedText, 0.72f);
            if (Button(ui, 34f, 500f, 190f, 34f, "UPGRADES")) { _game.Screen = GameScreen.Upgrades; return; }
            if (Button(ui, 238f, 500f, 190f, 34f, "BACK")) { _game.Screen = GameScreen.Workshop; return; }
            UiWidgets.Panel(ui, 488f, 76f, 778f, 560f, Theme, false, true);
            Label(ui, "LEDGER", 504f, 90f, Theme.Accent, 0.95f);
            int start = Math.Max(0, _game.Ledger.Count - 15);
            for (int i = _game.Ledger.Count - 1, row = 0; i >= start && row < 15; i--, row++)
            {
                LedgerEntry entry = _game.Ledger[i];
                float ly = 124f + row * 32f;
                UiWidgets.Panel(ui, 504f, ly, 744f, 28f, Theme, false, false);
                Label(ui, "D" + entry.Day + "  " + entry.Description, 516f, ly + 5f, Theme.Text, 0.68f);
                Label(ui, (entry.Amount >= 0 ? "+$" : "-$") + Math.Abs(entry.Amount), 1234f, ly + 5f, MoneyColor(entry.Amount), 0.68f, UiTextAlign.Right);
            }
            string activeEventText = T("NO ACTIVE EVENTS");
            foreach (MechanicEventInstance evt in _game.Events)
            {
                if (evt.Active) { activeEventText = T("EVENT") + ": " + evt.Title + " - " + evt.Description; break; }
            }
            Label(ui, activeEventText, 504f, 608f, Theme.AccentSoft, 0.66f);
        }

        /// <summary>
        /// Draws the employees screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEmployeesScreen(UiBatch ui)
        {
            DrawTopBar(ui);
            Label(ui, "EMPLOYEES & WORKSHOP STAFF", 640f, 84f, Theme.Accent, 1.1f, UiTextAlign.Center);
            for (int i = 0; i < _game.Employees.Count; i++)
            {
                Employee e = _game.Employees[i];
                int col = i % 2;
                int row = i / 2;
                float x = 26f + col * 622f;
                float y = 118f + row * 128f;
                UiWidgets.Panel(ui, x, y, 606f, 118f, Theme, e.Hired, false);
                Image p = Portrait(e.PortraitIndex);
                if (p != null) ui.Image(p, x + 10f, y + 12f, 76f, 76f);
                Label(ui, e.Name, x + 98f, y + 10f, Theme.SelectedText, 0.9f);
                Label(ui, T(e.Role.ToString()), x + 98f, y + 38f, Theme.AccentSoft, 0.74f);
                Label(ui, T("SKILL") + " " + (int)e.Skill + "  " + T("SPEED") + " " + e.Speed.ToString("0.00") + "  " + T("PRECISION") + " " + (int)(e.Precision * 100f) + "%  " + T("SALARY") + " $" + e.Salary + "/d", x + 98f, y + 62f, Theme.MutedText, 0.68f);
                Label(ui, T("FATIGUE") + " " + (int)(e.Fatigue * 100f) + "%  " + T("ASSIGNED") + ": " + (string.IsNullOrEmpty(e.AssignedOrderId) ? "-" : e.AssignedOrderId), x + 98f, y + 86f, e.Fatigue > 0.8f ? Theme.Negative : Theme.Text, 0.68f);
                if (!e.Hired)
                {
                    if (Button(ui, x + 466f, y + 38f, 126f, 38f, "HIRE", true, true, 0.72f)) ApplyResult(_game.HireEmployee(e.Id));
                }
                else
                {
                    if (Button(ui, x + 430f, y + 28f, 160f, 32f, "ASSIGN ORDER", false, true, 0.66f))
                    {
                        WorkOrder order = _game.ActiveOrder;
                        if (order != null) ApplyResult(_game.AssignEmployee(order.Id, e.Id));
                        else Flash("No active order selected.");
                    }
                    if (Button(ui, x + 430f, y + 66f, 160f, 32f, "DISMISS", false, true, 0.66f))
                    {
                        e.Hired = false; e.AssignedOrderId = string.Empty;
                        Flash(e.Name + " left the workshop.");
                    }
                }
            }
            if (Button(ui, 500f, 652f, 280f, 38f, "BACK")) _game.Screen = GameScreen.Workshop;
        }

        /// <summary>
        /// Draws the upgrades screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawUpgradesScreen(UiBatch ui)
        {
            DrawTopBar(ui);
            Label(ui, "WORKSHOP EXPANSION & EQUIPMENT", 640f, 82f, Theme.Accent, 1.1f, UiTextAlign.Center);
            for (int i = 0; i < BusinessDatabase.AllUpgrades.Count; i++)
            {
                WorkshopUpgradeDefinition def = BusinessDatabase.AllUpgrades[i];
                int col = i % 2;
                int row = i / 2;
                float x = 26f + col * 622f;
                float y = 112f + row * 104f;
                bool owned = _game.HasUpgrade(def.Id);
                UiWidgets.Panel(ui, x, y, 606f, 94f, Theme, owned, false);
                Label(ui, def.Name, x + 14f, y + 10f, owned ? Theme.Positive : Theme.SelectedText, 0.88f);
                Label(ui, def.Description, x + 14f, y + 36f, Theme.MutedText, 0.68f);
                Label(ui, T("ZONE") + ": " + def.ZoneName + "   " + T("COST") + " $" + def.Cost + "   " + T("REP REQ") + " " + MechanicGame.ReputationNames[Math.Min(def.ReputationRequired, MechanicGame.ReputationNames.Length - 1)], x + 14f, y + 62f, Theme.AccentSoft, 0.68f);
                if (owned) Label(ui, "INSTALLED", x + 506f, y + 34f, Theme.Positive, 0.72f);
                else if (Button(ui, x + 486f, y + 28f, 106f, 38f, "BUY", true, true, 0.74f)) ApplyResult(_game.BuyUpgrade(def.Id));
            }
            if (Button(ui, 500f, 652f, 280f, 38f, "BACK")) _game.Screen = GameScreen.Workshop;
        }

        /// <summary>
        /// Draws the customization screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCustomizationScreen(UiBatch ui)
        {
            DrawTopBar(ui);
            VehicleRecord v = _game.ActiveVehicle;
            if (v == null) { if (Button(ui, 500f, 360f, 280f, 40f, "BACK")) _game.Screen = GameScreen.Workshop; return; }
            UiWidgets.Panel(ui, 14f, 76f, 610f, 560f, Theme, false, true);
            Label(ui, "PAINT, BODY & RESTORATION", 30f, 88f, Theme.Accent, 0.95f);
            Image view = VehicleImage(v, VehicleView.Exterior);
            if (view != null) ui.Image(view, 100f, 110f, 420f, 150f);
            Label(ui, MechanicGame.VehicleDisplayName(v) + "  •  " + T("VALUE") + " $" + _game.CalculateVehicleValue(v.Id), 320f, 264f, Theme.SelectedText, 0.86f, UiTextAlign.Center);
            Label(ui, T("CURRENT PAINT") + ": " + v.PaintColor + "  " + T(v.Finish.ToString()) + "  " + T("VINYL") + ": " + (string.IsNullOrEmpty(v.Vinyl) ? "-" : T(v.Vinyl)), 320f, 286f, Theme.MutedText, 0.7f, UiTextAlign.Center);

            Label(ui, T("PAINT COLOR"), 32f, 308f, Theme.Accent, 0.76f);
            for (int i = 0; i < PaintColors.Length && i < 10; i++)
            {
                float bx = 32f + (i % 5) * 114f;
                float by = 330f + (i / 5) * 32f;
                bool sel = _paintColorIndex == i;
                if (Card(ui, bx, by, 104f, 28f, sel))
                {
                    _paintColorIndex = i;
                    _game.PlaySfx("sfx_click.wav");
                }
                Color swatch = ParseColor(PaintColors[i]);
                ui.Rect(bx + 6f, by + 5f, 18f, 18f, swatch);
                Label(ui, PaintColors[i], bx + 30f, by + 6f, Theme.Text, 0.64f, UiTextAlign.Left, false);
            }
            Label(ui, T("FINISH"), 32f, 398f, Theme.Accent, 0.76f);
            string[] finishes = { "MATTE", "GLOSS", "METALLIC", "PEARL" };
            for (int i = 0; i < finishes.Length; i++)
            {
                if (Button(ui, 32f + i * 69f, 418f, 64f, 28f, finishes[i], _paintFinishIndex == i, true, 0.66f)) _paintFinishIndex = i;
            }
            if (Button(ui, 32f, 484f, 272f, 36f, "APPLY PAINT", true, true, 0.78f))
                ApplyResult(_game.ApplyPaint(v.Id, PaintColors[Math.Max(0, Math.Min(PaintColors.Length - 1, _paintColorIndex))], (PaintFinish)Math.Max(0, Math.Min(3, _paintFinishIndex))));

            Label(ui, T("VINYL"), 324f, 398f, Theme.Accent, 0.76f);
            for (int i = 0; i < Vinyls.Length; i++)
            {
                bool sel = _newVinyl == Vinyls[i];
                if (Button(ui, 324f + (i % 2) * 138f, 418f + (i / 2) * 32f, 132f, 28f, Vinyls[i], sel, true, 0.64f)) _newVinyl = Vinyls[i];
            }
            if (Button(ui, 324f, 484f, 272f, 36f, "APPLY VINYL", true, true, 0.78f))
                ApplyResult(_game.ApplyVinyl(v.Id, _newVinyl == "None" ? string.Empty : _newVinyl));

            if (Button(ui, 32f, 530f, 210f, 30f, "RIMS: " + T(v.RimStyle), false, true, 0.66f))
            {
                int currentRim = 0;
                for (int r = 0; r < RimStyles.Length; r++) if (RimStyles[r] == v.RimStyle) currentRim = r;
                string nextRim = RimStyles[(currentRim + 1) % RimStyles.Length];
                ApplyResult(_game.ApplyRims(v.Id, nextRim));
            }
            MechanicEventInstance classicOffer = null;
            foreach (MechanicEventInstance evt in _game.Events)
            {
                if (evt.Active && evt.Kind == MechanicEventKind.ClassicOffer) { classicOffer = evt; break; }
            }
            string buyClassicLabel = classicOffer != null ? T("CLASSIC OFFER $") + classicOffer.Value : T("BUY CLASSIC");
            if (Button(ui, 32f, 572f, 140f, 30f, buyClassicLabel, classicOffer != null, true, 0.62f))
            {
                if (classicOffer != null) ApplyResult(_game.BuyClassicOffer(classicOffer.Id));
                else ApplyResult(_game.BuyRestorationProject("regent_54"));
            }
            if (Button(ui, 180f, 572f, 140f, 30f, "RESTORE DONE", false, true, 0.62f)) ApplyResult(_game.CompleteRestoration(v.Id));
            if (Button(ui, 328f, 572f, 140f, 30f, "SELL CAR", false, true, 0.62f)) ApplyResult(_game.SellRestoredVehicle(v.Id));
            if (Button(ui, 476f, 572f, 140f, 30f, "BACK TO WORKSHOP", false, true, 0.62f)) _game.Screen = GameScreen.Workshop;

            UiWidgets.Panel(ui, 638f, 76f, 628f, 560f, Theme, false, true);
            Label(ui, "PERFORMANCE & STYLE MODS", 654f, 90f, Theme.Accent, 0.95f);
            int modIndex = 0;
            foreach (VehicleModificationDefinition def in BusinessDatabase.AllMods)
            {
                if (modIndex >= 13) break;
                float y = 122f + modIndex * 38f;
                bool installed = v.InstalledMods.Contains(def.Id);
                UiWidgets.Panel(ui, 652f, y, 598f, 34f, Theme, installed, false);
                Label(ui, T(def.Name) + "  •  $" + def.Price + (installed ? "  " + T("INSTALLED") : ""), 664f, y + 7f, installed ? Theme.Positive : Theme.Text, 0.68f, UiTextAlign.Left, false);
                Label(ui, T(def.Category) + "  +" + (int)(def.PowerBonus * 100f) + "% pw  +" + (int)(def.HandlingBonus * 100f) + "% hnd  +" + (int)(def.BrakingBonus * 100f) + "% brk", 930f, y + 8f, Theme.MutedText, 0.64f, UiTextAlign.Left, false);
                if (!installed && Button(ui, 1152f, y + 4f, 88f, 26f, "BUY", true, true, 0.66f)) ApplyResult(_game.InstallMod(v.Id, def.Id));
                modIndex++;
            }
            Label(ui, T("OWNER") + ": " + (v.OwnedByPlayer ? T("WORKSHOP STOCK") : T("CUSTOMER VEHICLE")), 654f, 632f, Theme.MutedText, 0.72f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Parses the color using the specified hex
        /// </summary>
        /// <param name="hex">The hex</param>
        /// <returns>The color</returns>
        private static Color ParseColor(string hex)
        {
            try
            {
                string h = (hex ?? "#3f78b8").TrimStart('#');
                return new Color(Convert.ToInt32(h.Substring(0, 2), 16), Convert.ToInt32(h.Substring(2, 2), 16), Convert.ToInt32(h.Substring(4, 2), 16), 255);
            }
            catch (Exception)
            {
                return new Color(63, 120, 184, 255);
            }
        }

        /// <summary>
        /// Draws the test track screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTestTrackScreen(UiBatch ui)
        {
            Image bg = GetImage("test_track.bmp");
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, MechanicGame.DesignWidth, MechanicGame.DesignHeight);
            else ui.Rect(0f, 0f, MechanicGame.DesignWidth, MechanicGame.DesignHeight, new Color(18, 36, 24, 255));
            DrawTopBar(ui);
            TestTrackState state = _game.Track;
            VehicleRecord v = _game.ActiveVehicle;
            if (state != null && state.Active && v != null)
            {
                Image car = GetImage(v.ModelId + "_top.bmp");
                float angle = state.Heading * 180f / (float)Math.PI;
                if (car != null) ui.Image(car, state.X - 36f, state.Y - 58f, 72f, 116f, new Color(255, 255, 255, 255), angle);
                else ui.Rect(state.X - 20f, state.Y - 30f, 40f, 60f, Theme.Accent);
                UiWidgets.Panel(ui, 20f, 84f, 340f, 204f, Theme, false, true);
                Label(ui, "TEST TRACK", 36f, 96f, Theme.Accent, 0.95f);
                Label(ui, T("SPEED") + ": " + (int)state.Speed + " km/h", 36f, 130f, Theme.SelectedText, 0.9f);
                Label(ui, T("RPM") + ": " + (int)state.Rpm + "   " + T("TEMP") + ": " + (int)state.EngineTemp + "°C", 36f, 158f, state.EngineTemp > 102f ? Theme.Negative : Theme.Text, 0.76f);
                Label(ui, T("DISTANCE") + ": " + (int)state.Distance + " m   " + T("PEAK") + ": " + (int)state.PeakSpeed + " km/h", 36f, 186f, Theme.Text, 0.72f);
                Label(ui, T("BRAKE TEST") + ": " + (state.BrakingDistance > 0f ? (int)state.BrakingDistance + " m" : T("HOLD S AT SPEED")), 36f, 214f, Theme.MutedText, 0.72f);
                Label(ui, T("STABILITY") + ": " + (int)(state.Stability * 100f) + "%", 36f, 242f, Theme.MutedText, 0.72f);
                Label(ui, state.ResultMessage, 640f, 86f, state.EngineTemp > 112f ? Theme.Negative : Theme.Accent, 0.86f, UiTextAlign.Center);
                if (Button(ui, 490f, 640f, 300f, 42f, "FINISH TEST", true, true, 0.85f)) ApplyResult(TestTrackSystem.CompleteTest(_game));
                Label(ui, "W/S THROTTLE & BRAKE  •  A/D STEER  •  SPACE HANDBRAKE / BRAKE TEST  •  ENTER FINISH", 640f, 692f, Theme.MutedText, 0.72f, UiTextAlign.Center);
                return;
            }
            UiWidgets.ModalScrim(ui, MechanicGame.DesignWidth, MechanicGame.DesignHeight, 140, new Color(4, 8, 12, 255));
            UiWidgets.Panel(ui, 390f, 170f, 500f, 370f, Theme, true, true);
            Label(ui, "TEST TRACK & VEHICLE VALIDATION", 640f, 190f, Theme.Accent, 1.1f, UiTextAlign.Center);
            WorkOrder order = _game.ActiveOrder;
            if (v != null) Label(ui, MechanicGame.VehicleDisplayName(v) + "  " + v.Plate, 640f, 232f, Theme.SelectedText, 0.9f, UiTextAlign.Center);
            Label(ui, T("TEST RESULTS") + ": " + (order != null ? T(order.State.ToString()) : "-"), 640f, 266f, Theme.MutedText, 0.76f, UiTextAlign.Center);
            if (state != null && !string.IsNullOrEmpty(state.ResultMessage)) Label(ui, state.ResultMessage, 640f, 300f, state.TestPassed ? Theme.Positive : Theme.Negative, 0.76f, UiTextAlign.Center);
            if (Button(ui, 430f, 344f, 420f, 42f, "START TEST DRIVE", true, order != null && _game.ActiveVehicle != null, 0.86f))
                ApplyResult(TestTrackSystem.BeginTest(_game, order != null ? order.Id : string.Empty));
            if (Button(ui, 430f, 400f, 420f, 38f, "COMPLETE TEST", false, order != null && order.State == WorkOrderState.Testing, 0.8f))
                ApplyResult(TestTrackSystem.CompleteTest(_game));
            if (Button(ui, 430f, 456f, 420f, 38f, "BACK TO WORKSHOP")) _game.Screen = GameScreen.Workshop;
        }
    }
}
