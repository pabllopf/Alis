// --------------------------------------------------------------------------
//  File:TireSystem.cs
//  Alis: MECHANIC EMPIRE - tire pressure, condition, balancing and alignment
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The tire system class
    /// </summary>
    public static class TireSystem
    {
        /// <summary>
        /// The min pressure
        /// </summary>
        public const float MinPressure = 18f;
        /// <summary>
        /// The max pressure
        /// </summary>
        public const float MaxPressure = 45f;

        /// <summary>
        /// Grips the multiplier using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <returns>The float</returns>
        public static float GripMultiplier(VehicleRecord vehicle)
        {
            if (vehicle == null || vehicle.Tires.Count == 0) return 0.7f;
            float total = 0f;
            foreach (TireState tire in vehicle.Tires)
            {
                if (!tire.Mounted) continue;
                float pressureFactor = 1f - Math.Min(0.55f, Math.Abs(tire.PressurePsi - 32f) / 34f);
                float condition = Math.Max(0.25f, tire.Overall / 100f);
                float balance = tire.Balanced ? 1f : 0.86f;
                float type = tire.Type == TireType.Sport ? 1.08f : tire.Type == TireType.Racing ? 1.18f : tire.Type == TireType.Winter ? 0.96f : tire.Type == TireType.OffRoad ? 0.94f : 1f;
                total += pressureFactor * condition * balance * type * (vehicle.AlignmentOk ? 1f : 0.84f);
            }
            return Math.Max(0.25f, total / 4f);
        }

        /// <summary>
        /// Checks the tires using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <returns>The service result</returns>
        public static ServiceResult CheckTires(VehicleRecord vehicle)
        {
            if (vehicle == null || vehicle.Tires.Count == 0) return ServiceResult.Fail("Tires not found.");
            float sum = 0f;
            foreach (TireState tire in vehicle.Tires) sum += tire.PressurePsi;
            return ServiceResult.Ok("Tire pressure average " + (sum / vehicle.Tires.Count).ToString("0.0") + " PSI, grip " +
                (int)(GripMultiplier(vehicle) * 100f) + "%. Alignment " + (vehicle.AlignmentOk ? "OK" : "OUT"));
        }

        /// <summary>
        /// Checks the pressure using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="index">The index</param>
        /// <returns>The service result</returns>
        public static ServiceResult CheckPressure(MechanicGame game, string vehicleId, int index)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null || index < 0 || index >= vehicle.Tires.Count) return ServiceResult.Fail("Tire not found.");
            TireState tire = vehicle.Tires[index];
            return ServiceResult.Ok(tire.Position + ": " + tire.PressurePsi.ToString("0.0") + " PSI, wear " +
                (int)tire.Wear + "%, damage " + (int)tire.Damage + "%, " + tire.Type);
        }

        /// <summary>
        /// Sets the pressure using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="index">The index</param>
        /// <param name="psi">The psi</param>
        /// <param name="inflate">The inflate</param>
        /// <returns>The service result</returns>
        public static ServiceResult SetPressure(MechanicGame game, string vehicleId, int index, float psi, bool inflate)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null || index < 0 || index >= vehicle.Tires.Count) return ServiceResult.Fail("Tire not found.");
            if (!vehicle.Tires[index].Mounted) return ServiceResult.Fail("Fit the wheel before checking pressure.");
            if (inflate && !game.HasTool("compressor") && !game.HasUpgrade("pro_tools")) return ServiceResult.Fail("Air compressor required.");
            if (!inflate && !game.HasTool("pressure_gauge")) return ServiceResult.Fail("Pressure gauge required.");
            TireState tire = vehicle.Tires[index];
            float clamped = Math.Max(MinPressure, Math.Min(MaxPressure, psi));
            tire.PressurePsi = clamped;
            game.ShowNotice(tire.Position + " pressure set to " + clamped.ToString("0.0") + " PSI.");
            game.PlaySfx("sfx_click.wav");
            return ServiceResult.Ok(clamped.ToString("0.0"));
        }

        /// <summary>
        /// Removes the wheel using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="index">The index</param>
        /// <returns>The service result</returns>
        public static ServiceResult RemoveWheel(MechanicGame game, string vehicleId, int index)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null || index < 0 || index >= vehicle.Tires.Count) return ServiceResult.Fail("Tire not found.");
            if (game.ActiveInteraction != null) return ServiceResult.Fail("Finish the current operation first.");
            if (!game.HasTool("jack") && !game.HasTool("lift") && !game.HasUpgrade("lift_2")) return ServiceResult.Fail("Jack or lift required.");
            TireState tire = vehicle.Tires[index];
            if (!tire.Mounted) return ServiceResult.Fail("Wheel is already removed.");
            tire.Mounted = false;
            game.AdvanceHours(0.12f / Math.Max(0.5f, game.WorkshopSpeedMultiplier()));
            game.ShowNotice(tire.Position + " wheel removed.");
            game.PlaySfx("sfx_ratchet.wav");
            return ServiceResult.Ok(tire.Position);
        }

        /// <summary>
        /// Mounts the wheel using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="index">The index</param>
        /// <returns>The service result</returns>
        public static ServiceResult MountWheel(MechanicGame game, string vehicleId, int index)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null || index < 0 || index >= vehicle.Tires.Count) return ServiceResult.Fail("Tire not found.");
            if (game.ActiveInteraction != null) return ServiceResult.Fail("Finish the current operation first.");
            TireState tire = vehicle.Tires[index];
            if (tire.Mounted) return ServiceResult.Fail("Wheel is already mounted.");
            if (!game.HasTool("ratchet") && !game.HasTool("impact_gun")) return ServiceResult.Fail("Wheel wrench required.");
            tire.Mounted = true;
            tire.Balanced = tire.Balanced && tire.Wear < 35f;
            game.AdvanceHours(0.12f / Math.Max(0.5f, game.WorkshopSpeedMultiplier()));
            game.ShowNotice(tire.Position + " wheel mounted.");
            game.PlaySfx("sfx_ratchet.wav");
            return ServiceResult.Ok(tire.Position);
        }

        /// <summary>
        /// Replaces the tire using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="index">The index</param>
        /// <param name="type">The type</param>
        /// <returns>The service result</returns>
        public static ServiceResult ReplaceTire(MechanicGame game, string vehicleId, int index, TireType type)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null || index < 0 || index >= vehicle.Tires.Count) return ServiceResult.Fail("Tire not found.");
            if (game.ActiveInteraction != null) return ServiceResult.Fail("Finish the current operation first.");
            if (!game.HasTool("tire_machine") && !game.HasUpgrade("tire_bay")) return ServiceResult.Fail("Tire changer required.");
            int cost = type == TireType.Racing ? 320 : type == TireType.Sport ? 210 : type == TireType.OffRoad ? 190 : type == TireType.Winter ? 170 : 130;
            if (game.Cash < cost) return ServiceResult.Fail("Not enough cash for a new tire.");
            game.AddLedger("Tire: " + type, -cost);
            TireState tire = vehicle.Tires[index];
            tire.Type = type;
            tire.Wear = 0f;
            tire.Damage = 0f;
            tire.PressurePsi = 32f;
            tire.Mounted = true;
            tire.Balanced = false;
            game.AdvanceHours(0.5f / Math.Max(0.5f, game.WorkshopSpeedMultiplier()));
            game.ShowNotice(tire.Position + " fitted with a new " + type + " tire. Balance required.");
            game.PlaySfx("sfx_impact.wav");
            return ServiceResult.Ok(type.ToString());
        }

        /// <summary>
        /// Balances the wheel using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="index">The index</param>
        /// <returns>The service result</returns>
        public static ServiceResult BalanceWheel(MechanicGame game, string vehicleId, int index)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null || index < 0 || index >= vehicle.Tires.Count) return ServiceResult.Fail("Tire not found.");
            if (!game.HasTool("balancer") && !game.HasUpgrade("tire_bay")) return ServiceResult.Fail("Wheel balancer required.");
            TireState tire = vehicle.Tires[index];
            if (!tire.Mounted) return ServiceResult.Fail("Mount the wheel before balancing.");
            tire.Balanced = true;
            game.AdvanceHours(0.25f / Math.Max(0.5f, game.WorkshopSpeedMultiplier()));
            game.ShowNotice(tire.Position + " wheel balanced.");
            game.PlaySfx("sfx_repair.wav");
            return ServiceResult.Ok(tire.Position);
        }

        /// <summary>
        /// Aligns the vehicle using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <returns>The service result</returns>
        public static ServiceResult AlignVehicle(MechanicGame game, string vehicleId)
        {
            VehicleRecord vehicle = game.FindVehicle(vehicleId);
            if (vehicle == null) return ServiceResult.Fail("Vehicle not found.");
            if (!game.HasUpgrade("tire_bay") && !game.HasTool("balancer")) return ServiceResult.Fail("Alignment equipment required.");
            if (game.Cash < 80) return ServiceResult.Fail("Not enough cash for alignment.");
            game.AddLedger("Wheel alignment", -80);
            vehicle.AlignmentOk = true;
            game.AdvanceHours(0.45f / Math.Max(0.5f, game.WorkshopSpeedMultiplier()));
            game.ShowNotice("Wheel alignment completed.");
            game.PlaySfx("sfx_confirm.wav");
            return ServiceResult.Ok();
        }
    }
}
