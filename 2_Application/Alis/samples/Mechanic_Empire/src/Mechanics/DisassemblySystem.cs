// --------------------------------------------------------------------------
//  File:DisassemblySystem.cs
//  Alis: MECHANIC EMPIRE - dependency-aware disassembly, assembly, tasks and repairs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The disassembly system class
    /// </summary>
    public static class DisassemblySystem
    {
        /// <summary>
        /// Nexts the actions using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="component">The component</param>
        /// <returns>The actions</returns>
        public static List<string> NextActions(MechanicGame game, VehicleRecord vehicle, VehicleComponent component)
        {
            List<string> actions = new List<string>();
            if (vehicle == null || component == null) return actions;
            bool reinstalled = component.CompletedSteps.Contains("installed_again");
            if (!component.Installed)
            {
                actions.Add("install");
                return actions;
            }
            if (reinstalled)
            {
                if (component.TemplateId == "battery")
                {
                    if (component.FastenersRemoved) actions.Add("attach_fasteners");
                    else if (component.PositiveDisconnected) actions.Add("connect_positive");
                    else if (component.NegativeDisconnected) actions.Add("connect_negative");
                }
                else
                {
                    if (component.FastenersRemoved) actions.Add("attach_fasteners");
                    else if (!component.Connected) actions.Add("connect");
                }
                return actions;
            }

            if (component.TemplateId == "battery")
            {
                if (!component.NegativeDisconnected) actions.Add("disconnect_negative");
                else if (!component.PositiveDisconnected) actions.Add("disconnect_positive");
                else if (!component.FastenersRemoved) actions.Add("remove_fasteners");
                else actions.Add("extract");
            }
            else
            {
                if (component.Connected) actions.Add("disconnect");
                else if (!component.FastenersRemoved) actions.Add("remove_fasteners");
                else actions.Add("extract");
            }
            return actions;
        }

        /// <summary>
        /// Prerequisiteses the satisfied using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="component">The component</param>
        /// <returns>The bool</returns>
        public static bool PrerequisitesSatisfied(MechanicGame game, VehicleRecord vehicle, VehicleComponent component)
        {
            if (vehicle == null || component == null) return false;
            foreach (string req in component.Prerequisites)
            {
                if (req == "engine_oil_drained" && vehicle.Fluids[FluidKind.EngineOil].Level > 8f) return false;
                if (req == "transmission_oil_drained" && vehicle.Fluids[FluidKind.TransmissionOil].Level > 8f) return false;
                if (req == "brake_fluid_drained" && vehicle.Fluids[FluidKind.BrakeFluid].Level > 8f) return false;
                if (req == "coolant_drained" && vehicle.Fluids[FluidKind.Coolant].Level > 8f) return false;
                if (req == "wheels_removed")
                {
                    foreach (TireState tire in vehicle.Tires) if (tire.Mounted) return false;
                }
                if (req == "battery_negative_disconnected")
                {
                    VehicleComponent battery = vehicle.FindComponent("battery");
                    if (battery != null && battery.Installed && !battery.NegativeDisconnected) return false;
                    continue;
                }
                if (req == "lift")
                {
                    if (!game.HasTool("lift") && !game.HasUpgrade("lift_2")) return false;
                    continue;
                }
                VehicleComponent prereq = vehicle.FindComponent(req);
                if (prereq != null && prereq.Installed) return false;
            }
            return true;
        }

        /// <summary>
        /// Firsts the blocking prerequisite using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="component">The component</param>
        /// <returns>The string</returns>
        public static string FirstBlockingPrerequisite(MechanicGame game, VehicleRecord vehicle, VehicleComponent component)
        {
            foreach (string req in component.Prerequisites)
            {
                bool ok = true;
                if (req == "engine_oil_drained") { ok = vehicle.Fluids[FluidKind.EngineOil].Level <= 8f; if (!ok) return "Drain Engine Oil first"; }
                else if (req == "transmission_oil_drained") { ok = vehicle.Fluids[FluidKind.TransmissionOil].Level <= 8f; if (!ok) return "Drain Transmission Oil first"; }
                else if (req == "brake_fluid_drained") { ok = vehicle.Fluids[FluidKind.BrakeFluid].Level <= 8f; if (!ok) return "Drain Brake Fluid first"; }
                else if (req == "coolant_drained") { ok = vehicle.Fluids[FluidKind.Coolant].Level <= 8f; if (!ok) return "Drain Coolant first"; }
                else if (req == "wheels_removed")
                {
                    ok = true;
                    if (vehicle.Tires != null) foreach (TireState tire in vehicle.Tires) if (tire.Mounted) { ok = false; break; }
                    if (!ok) return "Remove all four wheels first";
                }
                else if (req == "battery_negative_disconnected")
                {
                    VehicleComponent b = vehicle.FindComponent("battery");
                    ok = b == null || !b.Installed || b.NegativeDisconnected;
                    if (!ok) return "Disconnect battery negative terminal first";
                }
                else if (req == "lift") { ok = game.HasTool("lift") || game.HasUpgrade("lift_2"); if (!ok) return "Hydraulic lift required"; }
                else
                {
                    VehicleComponent pre = vehicle.FindComponent(req);
                    if (pre != null && pre.Installed) return "Remove " + pre.Name + " first";
                }
            }
            return string.Empty;
        }

        /// <summary>
        /// Defaults the tool for using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="component">The component</param>
        /// <param name="action">The action</param>
        /// <returns>The string</returns>
        public static string DefaultToolFor(VehicleRecord vehicle, VehicleComponent component, string action)
        {
            if (action == "extract" || action == "install")
            {
                if (component.TemplateId == "engine_block" || component.TemplateId == "gearbox" ||
                    component.TemplateId == "cylinder_head") return "engine_crane";
                return "ratchet";
            }
            if (action == "remove_fasteners" || action == "attach_fasteners" || action == "disconnect") return "ratchet";
            if (action == "disconnect_negative" || action == "disconnect_positive" ||
                action == "connect_negative" || action == "connect_positive") return "wrench_set";
            return "screwdriver";
        }

        /// <summary>
        /// Starts the action using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="templateId">The template id</param>
        /// <param name="action">The action</param>
        /// <param name="toolId">The tool id</param>
        /// <returns>The service result</returns>
        public static ServiceResult StartAction(MechanicGame game, string vehicleId, string templateId, string action, string toolId)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null) return ServiceResult.Fail("Vehicle not found.");
            if (game.ActiveInteraction != null) return ServiceResult.Fail("Finish the current operation first.");
            VehicleComponent component = vehicle.FindComponent(templateId);
            if (component == null) return ServiceResult.Fail("Component not found.");
            if (string.IsNullOrEmpty(action)) return ServiceResult.Fail("Choose an action.");
            List<string> next = NextActions(game, vehicle, component);
            if (action == "extract" || action == "install" || action == "disconnect" || action == "remove_fasteners" ||
                action.StartsWith("disconnect_") || action.StartsWith("connect_"))
            {
                if (!next.Contains(action))
                {
                    if (action == "extract" || action == "install")
                    {
                        string block = FirstBlockingPrerequisite(game, vehicle, component);
                        if (!string.IsNullOrEmpty(block)) return ServiceResult.Fail(block);
                    }
                    return ServiceResult.Fail("Action not available now.");
                }
            }
            if (action == "extract" || action == "install")
            {
                string block = FirstBlockingPrerequisite(game, vehicle, component);
                if (!string.IsNullOrEmpty(block)) return ServiceResult.Fail(block);
            }
            if (action == "install" && !IsCompatible(vehicle, component))
            {
                return ServiceResult.Fail("Incompatible component for this vehicle.");
            }
            ToolDefinition tool = game.Tool(toolId);
            if (tool == null || !game.HasTool(toolId)) return ServiceResult.Fail("Required tool is not owned.");
            if (!ToolDatabase.ToolCanPerform(toolId, action)) return ServiceResult.Fail(tool.Name + " cannot perform " + action + ".");
            if (component.TorqueSensitive && action == "install" && toolId == "impact_gun")
            {
                // Allowed but risks a misinstalled part.
            }

            float hours = action == "extract" || action == "install" ? 0.65f : 0.28f;
            if (component.TemplateId == "engine_block" || component.TemplateId == "gearbox") hours *= 1.8f;
            if (action == "install" && component.TorqueSensitive && toolId != "torque_wrench" && toolId != "ratchet") hours *= 1.2f;
            float speed = Math.Max(0.4f, tool.Speed) * game.WorkshopSpeedMultiplier();
            ActiveInteraction interaction = new ActiveInteraction
            {
                VehicleId = vehicleId, ComponentId = component.Id, Action = action, ToolId = toolId,
                Duration = hours / speed, Label = ActionLabel(action, component.Name)
            };
            game.ActiveInteraction = interaction;
            game.PlaySfx(action == "extract" || action == "install" ? "sfx_impact.wav" : "sfx_ratchet.wav");
            return ServiceResult.Ok(interaction.Label);
        }

        /// <summary>
        /// Completes the action using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="interaction">The interaction</param>
        public static void CompleteAction(MechanicGame game, ActiveInteraction interaction)
        {
            VehicleRecord vehicle = game.FindVehicle(interaction.VehicleId);
            if (vehicle == null) return;
            VehicleComponent component = vehicle.FindComponentByInstanceId(interaction.ComponentId);
            if (component == null) return;
            ToolDefinition tool = game.Tool(interaction.ToolId);
            switch (interaction.Action)
            {
                case "disconnect_negative":
                    component.NegativeDisconnected = true;
                    component.Connected = false;
                    component.CompletedSteps.Add("disconnect_negative");
                    game.ShowNotice("Battery negative terminal disconnected.");
                    break;
                case "disconnect_positive":
                    component.PositiveDisconnected = true;
                    component.CompletedSteps.Add("disconnect_positive");
                    game.ShowNotice("Battery positive terminal disconnected.");
                    break;
                case "remove_fasteners":
                    component.FastenersRemoved = true;
                    game.ShowNotice(component.Name + " fasteners removed.");
                    break;
                case "disconnect":
                    component.Connected = false;
                    game.ShowNotice(component.Name + " disconnected.");
                    break;
                case "extract":
                    component.Installed = false;
                    component.Connected = false;
                    component.FastenersRemoved = true;
                    component.CompletedSteps.Remove("installed_again");
                    game.ShowNotice(component.Name + " extracted.");
                    break;
                case "install":
                    component.Installed = true;
                    component.Connected = false;
                    component.FastenersRemoved = true;
                    component.NegativeDisconnected = true;
                    component.PositiveDisconnected = true;
                    component.CompletedSteps.Add("installed_again");
                    if (component.TorqueSensitive && tool != null && tool.Precision < 0.8f)
                    {
                        component.Misinstalled = true;
                        game.ShowNotice(component.Name + " installed without accurate torque - possible misinstallation.");
                    }
                    else
                    {
                        component.Misinstalled = false;
                        game.ShowNotice(component.Name + " positioned. Fit fasteners and reconnect.");
                    }
                    break;
                case "attach_fasteners":
                    component.FastenersRemoved = false;
                    game.ShowNotice(component.Name + " fasteners torqued.");
                    break;
                case "connect_positive":
                    component.PositiveDisconnected = false;
                    game.ShowNotice("Battery positive terminal connected.");
                    break;
                case "connect_negative":
                    component.NegativeDisconnected = false;
                    component.Connected = true;
                    component.CompletedSteps.Remove("installed_again");
                    game.ShowNotice("Battery negative terminal connected.");
                    break;
                case "connect":
                    component.Connected = true;
                    component.CompletedSteps.Remove("installed_again");
                    game.ShowNotice(component.Name + " reconnected.");
                    break;
                case "repair":
                    RepairSystem.ApplyCompletedRepair(game, vehicle, component, interaction.RepairId);
                    break;
            }
            if (!component.Connected && component.Installed && component.CompletedSteps.Contains("installed_again") &&
                component.TemplateId != "battery" && !component.FastenersRemoved)
            {
                // remains in assembly stage until connect finishes
            }
            game.RefreshVehicleFaults(vehicle);
        }

        /// <summary>
        /// Actions the label using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        /// <param name="componentName">The component name</param>
        /// <returns>The string</returns>
        public static string ActionLabel(string action, string componentName)
        {
            switch (action)
            {
                case "disconnect_negative": return "Disconnect Negative Terminal - " + componentName;
                case "disconnect_positive": return "Disconnect Positive Terminal - " + componentName;
                case "connect_negative": return "Connect Negative Terminal - " + componentName;
                case "connect_positive": return "Connect Positive Terminal - " + componentName;
                case "remove_fasteners": return "Remove Fasteners - " + componentName;
                case "attach_fasteners": return "Torque Fasteners - " + componentName;
                case "disconnect": return "Disconnect - " + componentName;
                case "connect": return "Connect - " + componentName;
                case "extract": return "Extract - " + componentName;
                case "install": return "Install - " + componentName;
                case "repair": return "Repair - " + componentName;
                default: return action + " - " + componentName;
            }
        }

        /// <summary>
        /// Ises the compatible using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="component">The component</param>
        /// <returns>The bool</returns>
        public static bool IsCompatible(VehicleRecord vehicle, VehicleComponent component)
        {
            VehicleModelDefinition model = VehicleDatabase.Get(vehicle.ModelId);
            ComponentTemplate template = ComponentDatabase.Get(component.TemplateId);
            if (template == null) return false;
            if (template.EngineFamily == "sport") return model.Category == VehicleCategory.Sports || model.Category == VehicleCategory.Race;
            if (string.IsNullOrEmpty(template.EngineFamily)) return true;
            return string.Equals(template.EngineFamily, model.EngineFamily, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Cans the install template using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="templateId">The template id</param>
        /// <returns>The bool</returns>
        public static bool CanInstallTemplate(VehicleRecord vehicle, string templateId)
        {
            ComponentTemplate template = ComponentDatabase.Get(templateId);
            if (template == null) return false;
            VehicleModelDefinition model = VehicleDatabase.Get(vehicle.ModelId);
            if (template.EngineFamily == "sport") return model.Category == VehicleCategory.Sports || model.Category == VehicleCategory.Race;
            if (string.IsNullOrEmpty(template.EngineFamily)) return true;
            return string.Equals(template.EngineFamily, model.EngineFamily, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Installs the part from warehouse using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="templateId">The template id</param>
        /// <returns>The service result</returns>
        public static ServiceResult InstallPartFromWarehouse(MechanicGame game, string vehicleId, string templateId)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null) return ServiceResult.Fail("Vehicle not found.");
            VehicleComponent component = vehicle.FindComponent(templateId);
            if (component == null) return ServiceResult.Fail("Component not found.");
            if (!CanInstallTemplate(vehicle, templateId)) return ServiceResult.Fail("Part is not compatible with this vehicle.");
            if (component.Installed && component.Condition >= 95f && component.Connected && !component.FastenersRemoved) return ServiceResult.Fail("Component is already in good condition.");
            string blocking = FirstBlockingPrerequisite(game, vehicle, component);
            if (!string.IsNullOrEmpty(blocking)) return ServiceResult.Fail(blocking);
            if (!game.ConsumeWarehousePart(templateId, out WarehouseItem item))
            {
                return ServiceResult.Fail("Missing part: " + component.Name + ". Buy it from a supplier.");
            }
            component.Condition = 100f;
            component.Wear = 0f;
            component.Damage = 0f;
            component.Dirt = 0f;
            component.Corrosion = 0f;
            component.Quality = item != null ? item.Quality : 90f;
            component.Reliability = Math.Max(80f, component.Quality + 5f);
            component.Installed = true;
            component.Connected = false;
            component.FastenersRemoved = true;
            component.NegativeDisconnected = true;
            component.PositiveDisconnected = true;
            component.Misinstalled = false;
            component.CompletedSteps.Clear();
            component.CompletedSteps.Add("installed_again");
            game.ShowNotice(component.Name + " replaced with new part. Fit and connect it.");
            game.PlaySfx("sfx_impact.wav");
            game.AdvanceHours(0.2f / Math.Max(0.5f, game.WorkshopSpeedMultiplier()));
            game.RefreshVehicleFaults(vehicle);
            return ServiceResult.Ok(component.Name);
        }

        /// <summary>
        /// Starts the repair using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="templateId">The template id</param>
        /// <param name="repairId">The repair id</param>
        /// <param name="toolId">The tool id</param>
        /// <returns>The service result</returns>
        public static ServiceResult StartRepair(MechanicGame game, string vehicleId, string templateId, string repairId, string toolId)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null) return ServiceResult.Fail("Vehicle not found.");
            if (game.ActiveInteraction != null) return ServiceResult.Fail("Finish the current operation first.");
            VehicleComponent component = vehicle.FindComponent(templateId);
            if (component == null) return ServiceResult.Fail("Component not found.");
            RepairOptionDefinition option = ToolDatabase.GetRepair(repairId);
            if (option == null) return ServiceResult.Fail("Repair operation not found.");
            if (!string.IsNullOrEmpty(option.TargetTemplateId) && !string.Equals(option.TargetTemplateId, component.TemplateId, StringComparison.OrdinalIgnoreCase))
            {
                return ServiceResult.Fail("This repair does not fit that component.");
            }
            if (!component.Repairable && string.IsNullOrEmpty(option.TargetTemplateId))
            {
                return ServiceResult.Fail(component.Name + " cannot be repaired; replace it.");
            }
            string required = string.IsNullOrEmpty(option.ToolId) ? toolId : option.ToolId;
            if (!string.IsNullOrEmpty(required))
            {
                ToolDefinition catalogTool = ToolDatabase.Get(required);
                if (!game.HasTool(required)) return ServiceResult.Fail("Required tool not owned: " + (catalogTool != null ? catalogTool.Name : required));
            }
            if (game.Cash < option.Cost) return ServiceResult.Fail("Not enough cash for materials.");
            ToolDefinition usedTool = game.Tool(string.IsNullOrEmpty(required) ? "ratchet" : required);
            float speed = (usedTool != null ? Math.Max(0.4f, usedTool.Speed) : 1f) * game.WorkshopSpeedMultiplier();
            game.AddLedger("Repair material: " + option.Name, -option.Cost);
            ActiveInteraction interaction = new ActiveInteraction
            {
                VehicleId = vehicleId, ComponentId = component.Id, Action = "repair", RepairId = repairId,
                ToolId = string.IsNullOrEmpty(required) ? "ratchet" : required,
                Duration = option.Hours / speed, Label = ActionLabel("repair", component.Name)
            };
            game.ActiveInteraction = interaction;
            game.PlaySfx("sfx_repair.wav");
            return ServiceResult.Ok(interaction.Label);
        }
    }

    /// <summary>
    /// The repair system class
    /// </summary>
    public static class RepairSystem
    {
        /// <summary>
        /// Applies the completed repair using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="component">The component</param>
        /// <param name="repairId">The repair id</param>
        public static void ApplyCompletedRepair(MechanicGame game, VehicleRecord vehicle, VehicleComponent component, string repairId)
        {
            RepairOptionDefinition option = ToolDatabase.GetRepair(repairId);
            if (option == null) return;
            component.Condition = Math.Min(100f, component.Condition + option.ConditionGain);
            component.Wear = Math.Max(0f, component.Wear - option.WearReduction);
            component.Dirt = Math.Max(0f, component.Dirt - option.DirtReduction);
            component.Corrosion = Math.Max(0f, component.Corrosion - option.CorrosionReduction);
            component.Damage = Math.Max(0f, component.Damage - option.DamageReduction);
            if (repairId == "replace_pads" || repairId == "replace_filters")
            {
                component.Condition = Math.Max(component.Condition, 88f);
                component.Wear = Math.Min(component.Wear, 8f);
            }
            if (component.Condition >= 88f) component.Misinstalled = false;
            component.Reliability = Math.Max(30f, component.Quality - component.Wear * 0.3f + (component.Condition - 50f) * 0.2f);
            game.ShowNotice(component.Name + " repaired: " + option.Name + ".");
            game.RefreshVehicleFaults(vehicle);
        }
    }
}
