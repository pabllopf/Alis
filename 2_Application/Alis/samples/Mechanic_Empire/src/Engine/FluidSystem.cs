// --------------------------------------------------------------------------
//  File:FluidSystem.cs
//  Alis: MECHANIC EMPIRE - engine fluids, leaks, drains and refills
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The fluid system class
    /// </summary>
    public static class FluidSystem
    {
        /// <summary>
        /// Fluids the cost using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The int</returns>
        public static int FluidCost(FluidKind kind)
        {
            switch (kind)
            {
                case FluidKind.EngineOil: return 46;
                case FluidKind.Coolant: return 28;
                case FluidKind.BrakeFluid: return 22;
                case FluidKind.PowerSteering: return 18;
                case FluidKind.TransmissionOil: return 54;
                default: return 62;
            }
        }

        /// <summary>
        /// Fluids the stock id using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The string</returns>
        public static string FluidStockId(FluidKind kind)
        {
            switch (kind)
            {
                case FluidKind.EngineOil: return "fluid_engine_oil";
                case FluidKind.Coolant: return "fluid_coolant";
                case FluidKind.BrakeFluid: return "fluid_brake_fluid";
                case FluidKind.PowerSteering: return "fluid_power_steering";
                case FluidKind.TransmissionOil: return "fluid_transmission_oil";
                default: return "fluid_fuel";
            }
        }

        /// <summary>
        /// Checks the fluid using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="kind">The kind</param>
        /// <returns>The service result</returns>
        public static ServiceResult CheckFluid(VehicleRecord vehicle, FluidKind kind)
        {
            if (vehicle == null || !vehicle.Fluids.TryGetValue(kind, out FluidState fluid)) return ServiceResult.Fail("Fluid not found.");
            return ServiceResult.Ok(fluid.Name + ": " + (int)Math.Round(fluid.Level) + "%  Quality " + (int)Math.Round(fluid.Quality) +
                "%  Temp " + (int)Math.Round(fluid.Temperature) + "C" + (fluid.Leaking ? "  LEAK DETECTED" : string.Empty));
        }

        /// <summary>
        /// Drains the fluid using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="kind">The kind</param>
        /// <returns>The service result</returns>
        public static ServiceResult DrainFluid(MechanicGame game, string vehicleId, FluidKind kind)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null || !vehicle.Fluids.TryGetValue(kind, out FluidState fluid)) return ServiceResult.Fail("Fluid not found.");
            if (game.ActiveInteraction != null) return ServiceResult.Fail("Finish the current operation first.");
            if (fluid.Level <= 1f) return ServiceResult.Fail(fluid.Name + " is already drained.");
            fluid.Level = 0f;
            fluid.Temperature = 24f;
            game.AdvanceHours(0.15f / Math.Max(0.5f, game.WorkshopSpeedMultiplier()));
            game.AddLedger("Fluid drain: " + fluid.Name, 0);
            game.ShowNotice(fluid.Name + " drained.");
            game.PlaySfx("sfx_drain.wav");
            game.RefreshVehicleFaults(vehicle);
            return ServiceResult.Ok(fluid.Name);
        }

        /// <summary>
        /// Refills the fluid using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="kind">The kind</param>
        /// <param name="fullChange">The full change</param>
        /// <returns>The service result</returns>
        public static ServiceResult RefillFluid(MechanicGame game, string vehicleId, FluidKind kind, bool fullChange = true)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null || !vehicle.Fluids.TryGetValue(kind, out FluidState fluid)) return ServiceResult.Fail("Fluid not found.");
            if (game.ActiveInteraction != null) return ServiceResult.Fail("Finish the current operation first.");
            if (fluid.Level >= 96f && fluid.Quality >= 90f) return ServiceResult.Fail(fluid.Name + " is already at the correct level.");
            int cost = fullChange ? FluidCost(kind) * 2 : FluidCost(kind);
            if (game.Cash < cost) return ServiceResult.Fail("Not enough cash for " + fluid.Name + ".");
            bool leaking = IsLeakSourcePresent(vehicle, kind);
            if (leaking) return ServiceResult.Fail("Fix the leak before filling " + fluid.Name + ".");
            game.AddLedger("Fluid service: " + fluid.Name, -cost);
            fluid.Level = 100f;
            if (fullChange) fluid.Quality = 100f;
            fluid.Temperature = 22f;
            fluid.Leaking = false;
            game.AdvanceHours((fullChange ? 0.35f : 0.2f) / Math.Max(0.5f, game.WorkshopSpeedMultiplier()));
            game.ShowNotice(fluid.Name + (fullChange ? " changed." : " topped up."));
            game.PlaySfx("sfx_drain.wav");
            game.RefreshVehicleFaults(vehicle);
            return ServiceResult.Ok(fluid.Name);
        }

        /// <summary>
        /// Ises the leak source present using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="kind">The kind</param>
        /// <returns>The bool</returns>
        public static bool IsLeakSourcePresent(VehicleRecord vehicle, FluidKind kind)
        {
            if (kind == FluidKind.Coolant)
            {
                foreach (string id in new[] { "radiator", "coolant_hoses", "expansion_tank", "water_pump", "thermostat" })
                {
                    VehicleComponent c = vehicle.FindComponent(id);
                    if (c != null && c.Installed && (c.Condition < 42f || c.Damage > 18f)) return true;
                }
            }
            if (kind == FluidKind.EngineOil)
            {
                foreach (string id in new[] { "oil_filter", "oil_pump", "engine_block" })
                {
                    VehicleComponent c = vehicle.FindComponent(id);
                    if (c != null && c.Installed && (c.Condition < 38f || c.Damage > 18f)) return true;
                }
            }
            if (kind == FluidKind.BrakeFluid)
            {
                foreach (string id in new[] { "brake_lines", "brake_pump" })
                {
                    VehicleComponent c = vehicle.FindComponent(id);
                    if (c != null && c.Installed && (c.Condition < 38f || c.Damage > 15f)) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Updates the vehicle fluids using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="hours">The hours</param>
        /// <param name="engineRunning">The engine running</param>
        public static void UpdateVehicleFluids(VehicleRecord vehicle, float hours, bool engineRunning)
        {
            if (vehicle == null) return;
            foreach (FluidState fluid in vehicle.Fluids.Values)
            {
                if (engineRunning)
                {
                    float target = fluid.Kind == FluidKind.EngineOil ? 92f : fluid.Kind == FluidKind.Coolant ? 88f : 48f;
                    fluid.Temperature += (target - fluid.Temperature) * Math.Min(1f, hours * 0.5f);
                    float qualityFactor = Math.Max(0.25f, fluid.Quality / 100f);
                    if (fluid.Leaking || IsLeakSourcePresent(vehicle, fluid.Kind))
                    {
                        fluid.Leaking = true;
                        fluid.Level = Math.Max(0f, fluid.Level - hours * 8f);
                    }
                    if (fluid.Kind == FluidKind.Coolant && fluid.Level < 80f)
                    {
                        VehicleComponent fan = vehicle.FindComponent("cooling_fans");
                        VehicleComponent radiator = vehicle.FindComponent("radiator");
                        bool coolingWeak = (fan != null && (fan.Condition < 55f || !fan.Installed)) ||
                                           (radiator != null && (radiator.Condition < 55f || !radiator.Installed));
                        if (coolingWeak) fluid.Temperature += hours * 38f / qualityFactor;
                    }
                }
                else
                {
                    fluid.Temperature += (24f - fluid.Temperature) * Math.Min(1f, hours * 0.3f);
                }
            }
        }
    }
}
