// --------------------------------------------------------------------------
//  File:BuildingSystem.cs
//  Alis: FARMING SIMULATOR - construction, placement validation, upgrades, storage initialization and demolition
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The building system class
    /// </summary>
    public static class BuildingSystem
    {
        /// <summary>
        /// Adds the existing building using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="type">The type</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="completed">The completed</param>
        /// <param name="level">The level</param>
        /// <returns>The </returns>
        public static BuildingInstance AddExistingBuilding(FarmWorld w, BuildingType type, float x, float y, bool completed = true, int level = 1)
        {
            BuildingDef def = BuildingCatalog.Get(type);
            BuildingInstance b = new BuildingInstance
            {
                Id = w.NextId(), Type = type, Name = def.Name, X = x, Y = y, Completed = completed, Level = level,
                BuildProgressHours = completed ? 0f : def.BuildHours,
                Storage = new Storage { Name = def.Name + " Storage", CapacityKg = def.StorageKg * (1f + 0.35f * (level - 1)), Refrigerated = def.Refrigerated }
            };
            w.Buildings.Add(b);
            return b;
        }

        /// <summary>
        /// Validates the placement using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="type">The type</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="reason">The reason</param>
        /// <returns>The bool</returns>
        public static bool ValidatePlacement(FarmWorld w, BuildingType type, float x, float y, out string reason)
        {
            reason = string.Empty;
            BuildingDef def = BuildingCatalog.Get(type);
            if (def == null) { reason = "Unknown building type."; return false; }
            if (x < 2 || y < 2 || x > w.Width - 3 || y > w.Height - 3) { reason = "Outside the farm map."; return false; }
            int tx = (int)Math.Floor(x), ty = (int)Math.Floor(y);
            int idx = ty * w.Width + tx;
            if (w.WaterTiles != null && idx >= 0 && idx < w.WaterTiles.Length && w.WaterTiles[idx]) { reason = "Cannot build on water."; return false; }
            if (w.WaterTiles != null && idx + 1 < w.WaterTiles.Length && w.WaterTiles[idx + 1]) { reason = "Too close to water."; return false; }
            foreach (BuildingInstance b in w.Buildings)
            {
                if (Math.Abs(b.X - x) < 3.2f && Math.Abs(b.Y - y) < 3.0f) { reason = "Too close to " + b.Name + "."; return false; }
            }
            foreach (Parcel p in w.Parcels)
            {
                if (!CropSystem.IsOwned(p)) continue;
                if (x >= p.X && x < p.X + p.Width && y >= p.Y && y < p.Y + p.Height && CropSystem.IsGrowing(p)) { reason = "Cannot build inside a field with a growing crop."; return false; }
                if (Math.Abs(x - (p.X + p.Width * 0.5f)) < 1.5f && Math.Abs(y - (p.Y + p.Height * 0.5f)) < 1.5f) { reason = "Cannot block the centre of a working parcel."; return false; }
            }
            if (type != BuildingType.Farmhouse && w.Buildings.All(b => b.Type != BuildingType.Farmhouse) && type != BuildingType.Farmhouse) { }
            return true;
        }

        /// <summary>
        /// Starts the construction using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="type">The type</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="building">The building</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool StartConstruction(FarmWorld w, BuildingType type, float x, float y, out BuildingInstance building, out string msg)
        {
            building = null; msg = string.Empty;
            BuildingDef def = BuildingCatalog.Get(type);
            if (!ValidatePlacement(w, type, x, y, out msg)) return false;
            if (w.Money < def.Cost) { msg = "Not enough money for " + def.Name + " (" + def.Cost.ToString("0") + ")."; return false; }
            EconomySystem.Pay(w, def.Cost, "Construction", "Building " + def.Name, true);
            building = AddExistingBuilding(w, type, x, y, def.BuildHours <= 0f);
            msg = "Construction started: " + def.Name + " (" + def.BuildHours.ToString("0") + "h).";
            w.Emit(FarmEventType.Build, msg, def.Cost, x * FarmConstants.TileSize, y * FarmConstants.TileSize);
            w.ProgressLevelCheck();
            return true;
        }

        /// <summary>
        /// Updates the hourly using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="hours">The hours</param>
        public static void UpdateHourly(FarmWorld w, double hours)
        {
            if (hours <= 0) return;
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                BuildingInstance b = w.Buildings[i];
                if (b.Completed) continue;
                float speed = (w.Weather.Current == WeatherKind.Storm || w.Weather.Current == WeatherKind.Snow) && (w.Mode == FarmMode.Realistic || w.Options.RealisticRules) ? 0.5f : 1f;
                b.BuildProgressHours -= (float)hours * speed;
                if (b.BuildProgressHours <= 0f)
                {
                    b.BuildProgressHours = 0f; b.Completed = true;
                    w.Emit(FarmEventType.Build, b.Name + " construction complete.", 0, b.X * FarmConstants.TileSize, b.Y * FarmConstants.TileSize);
                }
            }
        }

        /// <summary>
        /// Demolishes the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="b">The </param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool Demolish(FarmWorld w, BuildingInstance b, out string msg)
        {
            msg = string.Empty;
            if (b == null || !w.Buildings.Contains(b)) { msg = "Building not found."; return false; }
            if (b.Type == BuildingType.Farmhouse) { msg = "The farmhouse cannot be demolished."; return false; }
            BuildingDef def = BuildingCatalog.Get(b.Type);
            if (def.HousesSpecies.HasValue)
            {
                int housed = w.Animals.Count(a => a.Species == def.HousesSpecies.Value);
                if (housed > 0) { msg = "Move or sell the " + housed + " animals housed here before demolishing."; return false; }
            }
            if (b.Storage != null && b.Storage.Contents.Count > 0)
            {
                double free = w.FarmStorage.FreeKg;
                if (b.Storage.UsedKg > free + 0.1) { msg = "Not enough free storage to empty this building before demolition."; return false; }
                foreach (KeyValuePair<string, double> kv in b.Storage.Contents.ToList()) StorageHelper.AddToFarm(w, kv.Key, kv.Value, false);
            }
            double refund = def.Cost * 0.25 * (b.Completed ? 1f : 0.5f);
            w.Buildings.Remove(b);
            if (b.Id == w.SelectedBuildingId) w.SelectedBuildingId = -1;
            if (refund > 0) EconomySystem.Receive(w, refund, "Construction", "Demolished " + b.Name, true);
            msg = "Demolished " + b.Name + " (+" + refund.ToString("0") + " salvage).";
            return true;
        }

        /// <summary>
        /// Rotates the building using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="buildingId">The building id</param>
        /// <param name="deltaDeg">The delta deg</param>
        /// <returns>The bool</returns>
        public static bool RotateBuilding(FarmWorld w, int buildingId, float deltaDeg)
        {
            BuildingInstance b = w.GetBuilding(buildingId); if (b == null) return false;
            b.Rotation += deltaDeg * (float)Math.PI / 180f; return true;
        }

        /// <summary>
        /// Finds the nearest using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="type">The type</param>
        /// <returns>The building instance</returns>
        public static BuildingInstance FindNearest(FarmWorld w, BuildingType type) => w.Buildings.FirstOrDefault(b => b.Type == type && b.Completed);
        /// <summary>
        /// Buildings the count using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="type">The type</param>
        /// <returns>The int</returns>
        public static int BuildingCount(FarmWorld w, BuildingType type) => w.Buildings.Count(b => b.Type == type);
        /// <summary>
        /// Gets the storage using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="type">The type</param>
        /// <returns>The storage</returns>
        public static Storage GetStorage(FarmWorld w, BuildingType type) => w.Buildings.FirstOrDefault(b => b.Type == type && b.Completed && b.Storage != null)?.Storage;
    }
}
