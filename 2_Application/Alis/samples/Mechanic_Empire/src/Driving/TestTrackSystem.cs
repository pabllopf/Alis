// --------------------------------------------------------------------------
//  File:TestTrackSystem.cs
//  Alis: MECHANIC EMPIRE - test track, engine behaviour and basic 2D vehicle physics
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The test track system class
    /// </summary>
    public static class TestTrackSystem
    {
        /// <summary>
        /// Parts the factor using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="templateId">The template id</param>
        /// <param name="wearPenalty">The wear penalty</param>
        /// <returns>The float</returns>
        public static float PartFactor(VehicleRecord vehicle, string templateId, float wearPenalty)
        {
            VehicleComponent c = vehicle.FindComponent(templateId);
            if (c == null || !c.Installed || !c.Connected) return 0.35f;
            float condition = Math.Max(0f, c.Condition / 100f);
            float wear = Math.Max(0f, 1f - c.Wear / 100f);
            float reliability = Math.Max(0.2f, c.Reliability / 100f);
            return Math.Max(0.25f, (condition * 0.55f + wear * 0.25f + reliability * 0.2f) + (1f - wearPenalty) * 0.15f);
        }

        /// <summary>
        /// Effectives the power using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <returns>The float</returns>
        public static float EffectivePower(VehicleRecord vehicle)
        {
            if (vehicle == null) return 0f;
            VehicleModelDefinition model = VehicleDatabase.Get(vehicle.ModelId);
            float power = model.EnginePowerHp;
            float factor = 1f;
            factor *= 0.55f + PartFactor(vehicle, "engine_block", 0.1f) * 0.45f;
            factor *= 0.7f + PartFactor(vehicle, "cylinder_head", 0.08f) * 0.3f;
            factor *= 0.75f + PartFactor(vehicle, "pistons", 0.08f) * 0.25f;
            factor *= 0.85f + PartFactor(vehicle, "crankshaft", 0.05f) * 0.15f;
            factor *= 0.9f + PartFactor(vehicle, "spark_plugs", 0.08f) * 0.12f;
            factor *= 0.92f + PartFactor(vehicle, "ignition_coils", 0.06f) * 0.1f;
            factor *= 0.92f + PartFactor(vehicle, "injectors", 0.06f) * 0.1f;
            VehicleComponent battery = vehicle.FindComponent("battery");
            if (battery == null || !battery.Installed || !battery.Connected || battery.Condition < 22f) factor *= 0.2f;
            else factor *= 0.8f + battery.Condition / 500f;
            VehicleComponent alternator = vehicle.FindComponent("alternator");
            if (alternator == null || !alternator.Installed || !alternator.Connected) factor *= 0.84f;
            else factor *= 0.82f + alternator.Condition / 560f;
            VehicleComponent air = vehicle.FindComponent("air_filter");
            if (air != null)
            {
                factor *= 1f - Math.Min(0.28f, air.Dirt / 100f * 0.28f);
                if (!air.Installed) factor *= 0.7f;
            }
            if (vehicle.Fluids[FluidKind.EngineOil].Level < 35f) factor *= 0.72f;
            if (vehicle.Fluids[FluidKind.EngineOil].Quality < 40f) factor *= 0.9f;
            if (vehicle.Fluids[FluidKind.Coolant].Level < 30f) factor *= 0.85f;
            if (vehicle.Fluids[FluidKind.Fuel].Level < 5f) factor *= 0.08f;
            foreach (FaultInstance fault in vehicle.Faults)
            {
                if (fault.Resolved) continue;
                switch (fault.Kind)
                {
                    case FaultKind.Misfire: factor *= 0.62f; break;
                    case FaultKind.InjectionProblem: factor *= 0.78f; break;
                    case FaultKind.DeadBattery: factor *= 0.55f; break;
                    case FaultKind.AlternatorFault: factor *= 0.9f; break;
                    case FaultKind.Overheating: factor *= 0.82f; break;
                    case FaultKind.LowOilPressure: factor *= 0.74f; break;
                    default: factor *= 0.94f; break;
                }
            }
            foreach (string mod in vehicle.InstalledMods)
            {
                VehicleModificationDefinition def = BusinessDatabase.GetMod(mod);
                if (def != null) factor *= 1f + def.PowerBonus;
            }
            foreach (VehicleComponent c in vehicle.Components)
            {
                if (c.Misinstalled && c.Installed) factor *= 0.88f;
            }
            return Math.Max(0f, power * factor);
        }

        /// <summary>
        /// Engines the temperature rate using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="engineRunning">The engine running</param>
        /// <param name="hours">The hours</param>
        /// <returns>The float</returns>
        public static float EngineTemperatureRate(VehicleRecord vehicle, bool engineRunning, float hours)
        {
            if (vehicle == null || !engineRunning) return 0f;
            FluidState coolant = vehicle.Fluids[FluidKind.Coolant];
            float rate = 4.5f;
            VehicleComponent radiator = vehicle.FindComponent("radiator");
            VehicleComponent fans = vehicle.FindComponent("cooling_fans");
            VehicleComponent pump = vehicle.FindComponent("water_pump");
            VehicleComponent thermostat = vehicle.FindComponent("thermostat");
            if (radiator == null || !radiator.Installed || !radiator.Connected || radiator.Condition < 45f) rate += 14f;
            if (fans == null || !fans.Installed || !fans.Connected || fans.Condition < 45f) rate += 8f;
            if (pump == null || !pump.Installed || pump.Condition < 45f) rate += 6f;
            if (thermostat == null || !thermostat.Installed || thermostat.Condition < 45f) rate += 5f;
            if (coolant.Level < 35f) rate += 15f;
            if (coolant.Leaking) rate += 12f;
            if (coolant.Quality < 40f) rate += 3f;
            foreach (FaultInstance fault in vehicle.Faults)
            {
                if (!fault.Resolved && (fault.Kind == FaultKind.Overheating || fault.Kind == FaultKind.CoolantLeak)) rate += 6f;
            }
            return rate * hours;
        }

        /// <summary>
        /// Cans the start engine using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="reason">The reason</param>
        /// <returns>The bool</returns>
        public static bool CanStartEngine(VehicleRecord vehicle, out string reason)
        {
            reason = string.Empty;
            if (vehicle == null) { reason = "Vehicle not found."; return false; }
            VehicleComponent battery = vehicle.FindComponent("battery");
            if (battery == null || !battery.Installed) { reason = "Battery is missing."; return false; }
            if (!battery.Connected) { reason = "Battery terminals are disconnected."; return false; }
            if (battery.Condition < 20f) { reason = "Battery is too weak to crank the engine."; return false; }
            VehicleComponent starter = vehicle.FindComponent("starter_motor");
            if (starter == null || !starter.Installed || !starter.Connected || starter.Condition < 20f)
            {
                reason = "Starter motor is not operational.";
                return false;
            }
            if (vehicle.Fluids[FluidKind.Fuel].Level < 3f) { reason = "Fuel tank is empty."; return false; }
            foreach (string id in new[] { "engine_block", "cylinder_head", "pistons", "crankshaft" })
            {
                VehicleComponent c = vehicle.FindComponent(id);
                if (c == null || !c.Installed || !c.Connected)
                {
                    reason = (c != null ? c.Name : id) + " is not installed and connected.";
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Begins the test using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="orderId">The order id</param>
        /// <returns>The service result</returns>
        public static ServiceResult BeginTest(MechanicGame game, string orderId)
        {
            WorkOrder order = game.FindOrder(orderId);
            if (order == null) return ServiceResult.Fail("Work order not found.");
            if (order.State == WorkOrderState.Delivered) return ServiceResult.Fail("Order is already delivered.");
            if (order.State != WorkOrderState.InProgress && order.State != WorkOrderState.Testing &&
                order.State != WorkOrderState.Completed)
            {
                return ServiceResult.Fail("Accept the quote and start work before testing.");
            }
            VehicleRecord vehicle = game.FindVehicle(order.VehicleId);
            if (!CanStartEngine(vehicle, out string reason)) return ServiceResult.Fail(reason);
            order.State = WorkOrderState.Testing;
            game.ActiveInteraction = null;
            game.Track = new TestTrackState
            {
                Active = true, VehicleId = vehicle.Id, OrderId = order.Id, X = 220f, Y = 360f, Heading = 0f,
                EngineTemp = vehicle.Fluids[FluidKind.Coolant].Temperature,
                Rpm = 900f, ResultMessage = "Engine running on the test track."
            };
            game.PlaySfx("sfx_car_start.wav");
            game.ShowNotice("Test drive started. W/S throttle/brake, A/D steer, SPACE brake test, ENTER finish.");
            return ServiceResult.Ok("Testing");
        }

        /// <summary>
        /// Updates the track using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="dt">The dt</param>
        /// <param name="throttle">The throttle</param>
        /// <param name="brake">The brake</param>
        /// <param name="steer">The steer</param>
        /// <param name="handbrake">The handbrake</param>
        public static void UpdateTrack(MechanicGame game, float dt, float throttle, float brake, float steer, bool handbrake)
        {
            TestTrackState state = game.Track;
            if (state == null || !state.Active) return;
            VehicleRecord vehicle = game.FindVehicle(state.VehicleId);
            if (vehicle == null) { state.Active = false; return; }
            float hours = dt / 3600f;
            state.TestTime += dt;
            state.Throttle = Math.Max(0f, Math.Min(1f, throttle));
            state.Brake = Math.Max(0f, Math.Min(1f, brake));
            state.Steer = Math.Max(-1f, Math.Min(1f, steer));
            VehicleModelDefinition model = VehicleDatabase.Get(vehicle.ModelId);
            float power = EffectivePower(vehicle);
            float grip = TireSystem.GripMultiplier(vehicle);
            float handling = 1f;
            float braking = 1f;
            foreach (string mod in vehicle.InstalledMods)
            {
                VehicleModificationDefinition def = BusinessDatabase.GetMod(mod);
                if (def != null) { handling += def.HandlingBonus; braking += def.BrakingBonus; }
            }
            VehicleComponent shocks = vehicle.FindComponent("shocks");
            VehicleComponent pads = vehicle.FindComponent("brake_pads");
            VehicleComponent discs = vehicle.FindComponent("brake_discs");
            float stability = 1f;
            if (shocks == null || !shocks.Installed || shocks.Condition < 45f) stability *= 0.6f;
            if (pads == null || !pads.Installed || pads.Condition < 40f) braking *= 0.55f;
            if (discs == null || !discs.Installed || discs.Condition < 40f) braking *= 0.7f;
            if (vehicle.AlignmentOk) handling += 0.05f; else handling *= 0.78f;
            float accel = power * 0.22f * (0.65f + grip * 0.35f);
            float drag = 0.025f + (1f - grip) * 0.02f;
            state.Speed += (state.Throttle * accel - drag * state.Speed) * dt;
            if (state.Brake > 0f)
            {
                float decel = (160f + power * 0.9f) * braking * grip * state.Brake;
                float before = state.Speed;
                state.Speed = Math.Max(0f, state.Speed - decel * dt);
                if (state.BrakeTestArmed && before > 5f)
                {
                    state.BrakingDistance += Math.Max(0f, (before + state.Speed) * 0.5f * dt);
                    if (state.Speed <= 0.5f)
                    {
                        state.BrakeTestArmed = false;
                    }
                }
            }
            if (handbrake)
            {
                state.Speed = Math.Max(0f, state.Speed - 240f * grip * dt);
            }
            state.Speed = Math.Min(state.Speed, power * 0.62f + 40f);
            state.PeakSpeed = Math.Max(state.PeakSpeed, state.Speed);
            if (state.AccelerationTime < 0f && state.PeakSpeed >= 100f) state.AccelerationTime = state.TestTime;
            float speedRatio = Math.Min(1f, state.Speed / 80f);
            state.Heading += state.Steer * dt * (0.5f + speedRatio * 1.7f) * handling * Math.Max(0.45f, grip);
            state.X += (float)Math.Cos(state.Heading) * state.Speed * dt;
            state.Y += (float)Math.Sin(state.Heading) * state.Speed * dt;
            state.X = Math.Max(190f, Math.Min(1090f, state.X));
            state.Y = Math.Max(210f, Math.Min(510f, state.Y));
            state.Distance += state.Speed * dt;
            float tempRate = EngineTemperatureRate(vehicle, true, 1f);
            state.EngineTemp += tempRate * dt * 0.08f;
            float coolingRate = 0.65f;
            if (state.EngineTemp > 95f) coolingRate = 0.25f;
            state.EngineTemp += (24f - state.EngineTemp) * coolingRate * dt * 0.02f;
            state.Rpm = 850f + state.Speed * 32f * state.Throttle + (state.Throttle > 0.05f ? 650f : 0f);
            state.Stability = stability;
            FluidSystem.UpdateVehicleFluids(vehicle, hours * 120f, true);
            if (state.EngineTemp > 115f)
            {
                state.ResultMessage = "ENGINE OVERHEATING - stop the test and repair cooling.";
                state.Speed *= 0.92f;
            }
            else if (state.Speed > 0.5f || state.Throttle > 0.1f)
            {
                state.ResultMessage = (state.EngineTemp > 100f ? "Temperature high" : "Running") + "  " +
                    (int)state.Speed + " km/h";
            }
        }

        /// <summary>
        /// Completes the test using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The service result</returns>
        public static ServiceResult CompleteTest(MechanicGame game)
        {
            TestTrackState state = game.Track;
            if (state == null || !state.Active) return ServiceResult.Fail("No active test drive.");
            VehicleRecord vehicle = game.FindVehicle(state.VehicleId);
            WorkOrder order = game.FindOrder(state.OrderId);
            state.Active = false;
            if (vehicle == null || order == null) return ServiceResult.Fail("Order or vehicle missing.");
            bool engineOk = CanStartEngine(vehicle, out string reason);
            bool allFaults = vehicle.AllFaultsResolved();
            bool coolingOk = state.EngineTemp < 112f;
            bool brakeOk = (vehicle.FindComponent("brake_pads")?.Condition ?? 100f) >= 45f &&
                           (vehicle.FindComponent("brake_discs")?.Condition ?? 100f) >= 40f;
            bool tiresOk = TireSystem.GripMultiplier(vehicle) >= 0.55f;
            bool drivenOk = state.Distance >= 30f || state.PeakSpeed >= 25f;
            bool assembledOk = vehicle.AllComponentsAssembled();
            state.TestPassed = engineOk && allFaults && coolingOk && brakeOk && tiresOk && drivenOk && assembledOk;
            if (state.TestPassed)
            {
                order.State = WorkOrderState.Completed;
                state.ResultMessage = "Test passed. Vehicle ready for delivery.";
                game.ShowNotice(state.ResultMessage);
                game.PlaySfx("sfx_confirm.wav");
                return ServiceResult.Ok(state.ResultMessage);
            }
            order.State = WorkOrderState.InProgress;
            state.ResultMessage = !allFaults ? "Test failed: active faults remain." :
                !engineOk ? "Test failed: " + reason :
                !coolingOk ? "Test failed: engine overheating." :
                !brakeOk ? "Test failed: brakes below safe condition." :
                !tiresOk ? "Test failed: tire grip too low." :
                !assembledOk ? "Test failed: reassemble and connect all components." :
                !drivenOk ? "Test failed: drive the vehicle on the track first." : "Test failed.";
            game.ShowNotice(state.ResultMessage);
            game.PlaySfx("sfx_error.wav");
            return ServiceResult.Fail(state.ResultMessage);
        }
    }
}
