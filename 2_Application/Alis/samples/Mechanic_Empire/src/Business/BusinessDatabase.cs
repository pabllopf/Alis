// --------------------------------------------------------------------------
//  File:BusinessDatabase.cs
//  Alis: MECHANIC EMPIRE - upgrades, modifications, suppliers and staff catalog
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The business database class
    /// </summary>
    public static class BusinessDatabase
    {
        /// <summary>
        /// The build upgrades
        /// </summary>
        private static readonly List<WorkshopUpgradeDefinition> Upgrades = BuildUpgrades();
        /// <summary>
        /// The build mods
        /// </summary>
        private static readonly List<VehicleModificationDefinition> Mods = BuildMods();
        /// <summary>
        /// The build suppliers
        /// </summary>
        private static readonly List<Supplier> Suppliers = BuildSuppliers();

        /// <summary>
        /// Gets the value of the all upgrades
        /// </summary>
        public static IReadOnlyList<WorkshopUpgradeDefinition> AllUpgrades => Upgrades;
        /// <summary>
        /// Gets the value of the all mods
        /// </summary>
        public static IReadOnlyList<VehicleModificationDefinition> AllMods => Mods;
        /// <summary>
        /// Gets the value of the all suppliers
        /// </summary>
        public static IReadOnlyList<Supplier> AllSuppliers => Suppliers;

        /// <summary>
        /// Gets the upgrade using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The workshop upgrade definition</returns>
        public static WorkshopUpgradeDefinition GetUpgrade(string id)
        {
            for (int i = 0; i < Upgrades.Count; i++) if (Upgrades[i].Id == id) return Upgrades[i];
            return null;
        }

        /// <summary>
        /// Gets the mod using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The vehicle modification definition</returns>
        public static VehicleModificationDefinition GetMod(string id)
        {
            for (int i = 0; i < Mods.Count; i++) if (Mods[i].Id == id) return Mods[i];
            return null;
        }

        /// <summary>
        /// Gets the supplier using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The supplier</returns>
        public static Supplier GetSupplier(string id)
        {
            for (int i = 0; i < Suppliers.Count; i++) if (Suppliers[i].Id == id) return Suppliers[i];
            return null;
        }

        /// <summary>
        /// Builds the upgrades
        /// </summary>
        /// <returns>A list of workshop upgrade definition</returns>
        private static List<WorkshopUpgradeDefinition> BuildUpgrades()
        {
            return new List<WorkshopUpgradeDefinition>
            {
                new WorkshopUpgradeDefinition { Id = "lift_2", Name = "Second Lift Bay", Description = "Adds another service bay and speeds up underbody jobs.", Cost = 2400, ZoneName = "Mechanics Bay II", UnlocksTask = "bay", SpeedBonus = 0.1f, ReputationRequired = 1 },
                new WorkshopUpgradeDefinition { Id = "tire_bay", Name = "Tire & Alignment Bay", Description = "Unlocks tire changing, balancing and alignment work.", Cost = 1800, ZoneName = "Tire Bay", UnlocksTask = "tire", PrecisionBonus = 0.06f, ReputationRequired = 1 },
                new WorkshopUpgradeDefinition { Id = "paint_booth", Name = "Paint Booth", Description = "Professional paint, finish, vinyl and booth baking.", Cost = 3200, ZoneName = "Paint Booth", UnlocksTask = "paint", SpeedBonus = 0.08f, ReputationRequired = 2 },
                new WorkshopUpgradeDefinition { Id = "restoration_bay", Name = "Restoration Bay", Description = "Dedicated classic restoration area with body jigs.", Cost = 4200, ZoneName = "Restoration Bay", UnlocksTask = "restore", SpeedBonus = 0.06f, ReputationRequired = 2 },
                new WorkshopUpgradeDefinition { Id = "warehouse_expansion", Name = "Expanded Warehouse", Description = "More storage shelves and better supplier prices.", Cost = 1600, ZoneName = "Warehouse", UnlocksTask = "stock", PrecisionBonus = 0.04f, ReputationRequired = 1 },
                new WorkshopUpgradeDefinition { Id = "lighting", Name = "LED Lighting", Description = "Bright inspection lighting improves precision.", Cost = 900, ZoneName = "Lighting", UnlocksTask = "lighting", PrecisionBonus = 0.08f, ReputationRequired = 0 },
                new WorkshopUpgradeDefinition { Id = "pro_tools", Name = "Professional Tool Wall", Description = "Adds impact gun, drill, grinder, sander and welder.", Cost = 1500, ZoneName = "Tool Wall", UnlocksTask = "tools", SpeedBonus = 0.12f, PrecisionBonus = 0.05f, ReputationRequired = 1 },
                new WorkshopUpgradeDefinition { Id = "advanced_diagnostics", Name = "Advanced Diagnostic Station", Description = "Adds compression tester and coolant pressure tester.", Cost = 1700, ZoneName = "Diagnostics", UnlocksTask = "diagnostics", PrecisionBonus = 0.07f, ReputationRequired = 1 },
                new WorkshopUpgradeDefinition { Id = "wash_bay", Name = "Wash & Detailing Bay", Description = "Cleaning stations improve cleaning speed and finish.", Cost = 1100, ZoneName = "Wash Bay", UnlocksTask = "wash", SpeedBonus = 0.08f, ReputationRequired = 1 },
                new WorkshopUpgradeDefinition { Id = "showroom", Name = "Showroom", Description = "Increases sale value of restored and modified vehicles.", Cost = 3600, ZoneName = "Showroom", UnlocksTask = "sell", PrecisionBonus = 0.05f, ReputationRequired = 3 }
            };
        }

        /// <summary>
        /// Builds the mods
        /// </summary>
        /// <returns>A list of vehicle modification definition</returns>
        private static List<VehicleModificationDefinition> BuildMods()
        {
            return new List<VehicleModificationDefinition>
            {
                new VehicleModificationDefinition { Id = "turbo_kit", Name = "Turbo Kit", Description = "Adds forced induction for a major power increase.", Category = "Engine", Price = 1650, PowerBonus = 0.28f, ValueBonus = 1800 },
                new VehicleModificationDefinition { Id = "sport_intake", Name = "Sport Intake", Description = "Higher-flow intake for better throttle response.", Category = "Engine", Price = 320, PowerBonus = 0.06f, ValueBonus = 420 },
                new VehicleModificationDefinition { Id = "sport_exhaust", Name = "Sport Exhaust", Description = "Stainless exhaust for power and sound.", Category = "Engine", Price = 640, PowerBonus = 0.09f, ValueBonus = 700 },
                new VehicleModificationDefinition { Id = "ecu_tune", Name = "ECU Tune", Description = "Custom ignition and fuel map.", Category = "Engine", Price = 880, PowerBonus = 0.14f, ValueBonus = 1000 },
                new VehicleModificationDefinition { Id = "sport_radiator", Name = "Alloy Radiator", Description = "Upgraded cooling capacity for sustained power.", Category = "Engine", Price = 540, PowerBonus = 0.02f, ValueBonus = 480 },
                new VehicleModificationDefinition { Id = "coilover_suspension", Name = "Coilover Suspension", Description = "Adjustable height and damping.", Category = "Suspension", Price = 1120, HandlingBonus = 0.16f, BrakingBonus = 0.05f, ValueBonus = 1200 },
                new VehicleModificationDefinition { Id = "lowering_springs", Name = "Lowering Springs", Description = "Lower ride height and reduced roll.", Category = "Suspension", Price = 420, HandlingBonus = 0.08f, ValueBonus = 380 },
                new VehicleModificationDefinition { Id = "big_brake_kit", Name = "Big Brake Kit", Description = "Drilled discs and multi-piston calipers.", Category = "Brakes", Price = 1380, BrakingBonus = 0.22f, HandlingBonus = 0.04f, ValueBonus = 1500 },
                new VehicleModificationDefinition { Id = "sport_pads", Name = "Sport Pads & Discs", Description = "Better fade resistance and stopping power.", Category = "Brakes", Price = 480, BrakingBonus = 0.1f, ValueBonus = 420 },
                new VehicleModificationDefinition { Id = "body_kit", Name = "Body Kit", Description = "Performance bumpers, skirts and spoiler.", Category = "Exterior", Price = 1250, HandlingBonus = 0.03f, ValueBonus = 1400 },
                new VehicleModificationDefinition { Id = "alloy_rims", Name = "Alloy Rims", Description = "Lightweight alloy wheels.", Category = "Exterior", Price = 840, HandlingBonus = 0.05f, ValueBonus = 900 },
                new VehicleModificationDefinition { Id = "sport_seats", Name = "Sport Seats", Description = "Bucket seats and upgraded trim.", Category = "Interior", Price = 760, HandlingBonus = 0.02f, ValueBonus = 800 },
                new VehicleModificationDefinition { Id = "digital_dash", Name = "Digital Instrument Cluster", Description = "Modern configurable gauge display.", Category = "Interior", Price = 560, ValueBonus = 620 }
            };
        }

        /// <summary>
        /// Builds the suppliers
        /// </summary>
        /// <returns>A list of supplier</returns>
        private static List<Supplier> BuildSuppliers()
        {
            return new List<Supplier>
            {
                new Supplier { Id = "pacific_parts", Name = "Pacific Parts Co.", PriceMultiplier = 1.0f, Availability = 1.0f, DeliveryHours = 1 },
                new Supplier { Id = "torque_direct", Name = "Torque Direct", PriceMultiplier = 1.18f, Availability = 0.95f, DeliveryHours = 1 },
                new Supplier { Id = "budget_barn", Name = "Budget Barn", PriceMultiplier = 0.82f, Availability = 0.7f, DeliveryHours = 3 }
            };
        }
    }
}
