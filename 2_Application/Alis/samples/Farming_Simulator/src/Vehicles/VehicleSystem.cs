// --------------------------------------------------------------------------
//  File:VehicleSystem.cs
//  Alis: FARMING SIMULATOR - tractors, harvesters, trucks, driving physics, implements, fuel, wear, field operations and maintenance
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The vehicle system class
    /// </summary>
    public static class VehicleSystem
    {
        /// <summary>
        /// Attacheds the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="v">The </param>
        /// <returns>The implement instance</returns>
        public static ImplementInstance Attached(FarmWorld w, VehicleInstance v)
        {
            return v == null || v.AttachedImplementId < 0 ? null : w.GetImplement(v.AttachedImplementId);
        }

        /// <summary>
        /// Cans the attach using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="v">The </param>
        /// <param name="im">The im</param>
        /// <param name="reason">The reason</param>
        /// <returns>The bool</returns>
        public static bool CanAttach(FarmWorld w, VehicleInstance v, ImplementInstance im, out string reason)
        {
            reason = string.Empty;
            if (v == null || im == null) { reason = "No vehicle or implement."; return false; }
            ImplementDef idef = ImplementCatalog.Get(im.DefId);
            VehicleDef vdef = VehicleCatalog.Get(v.DefId);
            if (idef == null || vdef == null) { reason = "Unknown machine."; return false; }
            if (im.AttachedVehicleId >= 0 && im.AttachedVehicleId != v.Id) { reason = "Implement is attached to another vehicle."; return false; }
            if (v.Category == VehicleCategory.Harvester) { reason = "Harvesters use built-in headers and cannot attach this implement."; return false; }
            if (v.Category == VehicleCategory.Truck && idef.Category != ImplementCategory.Trailer && idef.Category != ImplementCategory.Tanker) { reason = "Trucks can only pull trailers or tankers."; return false; }
            if (v.Category == VehicleCategory.Tractor && vdef.PowerHp + 0.01f < idef.RequiredPower) { reason = "Not enough engine power: needs " + idef.RequiredPower + " hp, tractor has " + vdef.PowerHp + " hp."; return false; }
            return true;
        }

        /// <summary>
        /// Attaches the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="v">The </param>
        /// <param name="im">The im</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool Attach(FarmWorld w, VehicleInstance v, ImplementInstance im, out string msg)
        {
            if (!CanAttach(w, v, im, out msg)) return false;
            if (v.AttachedImplementId >= 0) Detach(w, v, out _);
            v.AttachedImplementId = im.Id; im.AttachedVehicleId = v.Id; im.X = v.X; im.Y = v.Y;
            msg = "Attached " + ImplementCatalog.Get(im.DefId).Name + " to " + v.Name + ".";
            w.Emit(FarmEventType.Purchase, msg);
            return true;
        }

        /// <summary>
        /// Detaches the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="v">The </param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool Detach(FarmWorld w, VehicleInstance v, out string msg)
        {
            msg = string.Empty;
            if (v == null || v.AttachedImplementId < 0) { msg = "No implement attached."; return false; }
            ImplementInstance im = w.GetImplement(v.AttachedImplementId);
            if (im != null) { im.AttachedVehicleId = -1; im.Working = false; im.Lowered = false; im.X = v.X + 1.5f; im.Y = v.Y + 1.5f; }
            v.AttachedImplementId = -1; msg = "Implement detached.";
            return true;
        }

        /// <summary>
        /// Acceptses the product using the specified im
        /// </summary>
        /// <param name="im">The im</param>
        /// <param name="productId">The product id</param>
        /// <returns>The bool</returns>
        public static bool AcceptsProduct(ImplementInstance im, string productId)
        {
            ImplementDef d = ImplementCatalog.Get(im?.DefId);
            ProductDef p = ProductCatalog.Get(productId);
            if (d == null || p == null) return false;
            if (d.AcceptsSeed && p.Category == ProductCategory.Seed) return true;
            if (d.AcceptsFertilizer && p.Category == ProductCategory.Fertilizer) return true;
            if (d.AcceptsSpray && p.Category == ProductCategory.Pesticide) return true;
            if (d.AcceptsWater && p.Category == ProductCategory.Water) return true;
            if (d.Category == ImplementCategory.Trailer && p.Category != ProductCategory.Seed) return true;
            return false;
        }

        /// <summary>
        /// Loads the implement using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="im">The im</param>
        /// <param name="productId">The product id</param>
        /// <param name="kg">The kg</param>
        /// <param name="msg">The msg</param>
        /// <param name="takeFromFarmStorage">The take from farm storage</param>
        /// <returns>The bool</returns>
        public static bool LoadImplement(FarmWorld w, ImplementInstance im, string productId, double kg, out string msg, bool takeFromFarmStorage = true)
        {
            msg = string.Empty;
            ImplementDef d = ImplementCatalog.Get(im?.DefId);
            if (d == null) { msg = "Unknown implement."; return false; }
            if (!AcceptsProduct(im, productId)) { msg = d.Name + " cannot hold " + (ProductCatalog.Get(productId)?.Name ?? productId) + "."; return false; }
            if (kg <= 0) { msg = "Nothing to load."; return false; }
            if (!string.IsNullOrEmpty(im.LoadedProductId) && im.LoadedProductId != productId) { msg = "Implement already contains " + ProductCatalog.Get(im.LoadedProductId).Name + "."; return false; }
            double space = Math.Max(0, d.CapacityKg - im.LoadedKg);
            double amount = Math.Min(kg, space);
            if (amount <= 0) { msg = "Implement is full."; return false; }
            if (takeFromFarmStorage)
            {
                double taken = StorageHelper.TakeFromFarm(w, productId, amount, false);
                if (taken <= 0.001) { msg = "No " + (ProductCatalog.Get(productId)?.Name ?? productId) + " in storage."; return false; }
                amount = taken;
            }
            im.LoadedProductId = productId; im.LoadedKg += amount;
            msg = "Loaded " + amount.ToString("0.0") + " kg of " + (ProductCatalog.Get(productId)?.Name ?? productId) + " into " + d.Name + ".";
            return true;
        }

        /// <summary>
        /// Loads the trailer from storage using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="trailer">The trailer</param>
        /// <param name="productId">The product id</param>
        /// <param name="amount">The amount</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool LoadTrailerFromStorage(FarmWorld w, VehicleInstance vehicle, ImplementInstance trailer, string productId, double amount, out string msg)
        {
            if (trailer == null || trailer.AttachedVehicleId != vehicle?.Id) { msg = "Trailer is not attached."; return false; }
            return LoadImplement(w, trailer, productId, amount, out msg, true);
        }

        /// <summary>
        /// Unloads the vehicle using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="v">The </param>
        /// <param name="productId">The product id</param>
        /// <param name="amount">The amount</param>
        /// <param name="msg">The msg</param>
        /// <returns>The stored</returns>
        public static double UnloadVehicle(FarmWorld w, VehicleInstance v, string productId, double amount, out string msg)
        {
            msg = string.Empty;
            double taken = v.Cargo.Take(productId, amount);
            double stored = StorageHelper.AddToFarm(w, productId, taken);
            if (stored < taken) v.Cargo.Add(productId, taken - stored);
            if (stored > 0) msg = "Unloaded " + stored.ToString("0") + " units of " + (ProductCatalog.Get(productId)?.Name ?? productId) + " into storage.";
            else msg = "Storage is full.";
            return stored;
        }

        /// <summary>
        /// Terrains the factor using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The float</returns>
        public static float TerrainFactor(FarmWorld w, float x, float y)
        {
            int tx = (int)Math.Floor(x), ty = (int)Math.Floor(y);
            if (tx < 0 || ty < 0 || tx >= w.Width || ty >= w.Height) return 0f;
            int idx = ty * w.Width + tx;
            if (w.WaterTiles != null && idx < w.WaterTiles.Length && w.WaterTiles[idx]) return -1f;
            if (w.RoadTiles != null && idx < w.RoadTiles.Length && w.RoadTiles[idx]) return 1.0f;
            foreach (Parcel p in w.Parcels)
                if (tx >= p.X && tx < p.X + p.Width && ty >= p.Y && ty < p.Y + p.Height) return p.ExcessWater > 0.6f ? 0.5f : 0.72f;
            return 0.82f;
        }

        /// <summary>
        /// Blockeds the by building using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public static bool BlockedByBuilding(FarmWorld w, float x, float y)
        {
            foreach (BuildingInstance b in w.Buildings)
            {
                if (!b.Completed) continue;
                if (Math.Abs(x - b.X) < 1.4f && Math.Abs(y - b.Y) < 1.4f) return true;
            }
            return false;
        }

        /// <summary>
        /// Updates the vehicle using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="v">The </param>
        /// <param name="dt">The dt</param>
        /// <param name="gameHours">The game hours</param>
        /// <param name="throttle">The throttle</param>
        /// <param name="steer">The steer</param>
        public static void UpdateVehicle(FarmWorld w, VehicleInstance v, float dt, double gameHours, float throttle, float steer)
        {
            if (v == null || dt <= 0f) return;
            VehicleDef def = VehicleCatalog.Get(v.DefId);
            if (def == null) return;
            throttle = FarmMath.Clamp(throttle, -1f, 1f);
            steer = FarmMath.Clamp(steer, -1f, 1f);
            ImplementInstance im = Attached(w, v);
            bool hasFuel = v.Fuel > 0.001f && v.Engine > 0.08f && !v.Damaged;
            if (!hasFuel)
            {
                v.Speed = FarmMath.MoveTowards(v.Speed, 0f, 3.5f * dt);
                v.EngineOn = false;
                if (v.Fuel <= 0.001f) v.EngineOn = false;
            }
            else if (throttle != 0f)
            {
                v.EngineOn = true;
                float terrain = TerrainFactor(w, v.X, v.Y);
                if (terrain < 0f) terrain = 0f;
                float loadPenalty = im != null ? (im.DefId == "trailer" ? 0.92f : 0.97f) : 1f;
                float condPenalty = 0.55f + 0.45f * Math.Min(1f, v.Engine * 0.7f + v.Transmission * 0.3f);
                float workingPenalty = im != null && im.Working ? 0.55f : 1f;
                float maxSpeed = def.MaxSpeed * condPenalty * (terrain < 0.6f ? 0.72f : terrain) * loadPenalty * workingPenalty;
                float accel = Math.Max(1.0f, def.PowerHp * 0.045f) * (0.7f + 0.3f * v.Transmission);
                if (throttle > 0f)
                {
                    if (v.Speed < 0f) v.Speed = FarmMath.MoveTowards(v.Speed, 0f, accel * 1.8f * dt);
                    else v.Speed = Math.Min(maxSpeed, v.Speed + accel * dt * throttle);
                }
                else
                {
                    if (v.Speed > 0.15f) v.Speed = Math.Max(0f, v.Speed - accel * 1.7f * dt);
                    else v.Speed = Math.Max(-maxSpeed * 0.45f, v.Speed + accel * 0.75f * dt * throttle);
                }
                float steeringFactor = Math.Min(1f, Math.Abs(v.Speed) / Math.Max(1f, def.MaxSpeed * 0.35f));
                v.Angle += steer * def.TurnRate * dt * steeringFactor * (v.Speed >= 0f ? 1f : -1f) * (0.65f + 0.35f * v.Tyres);
                v.Steering = steer;
            }
            else
            {
                float drag = 1.4f + Math.Abs(v.Speed) * 0.35f;
                v.Speed = FarmMath.MoveTowards(v.Speed, 0f, drag * dt);
                v.Steering = 0f;
                if (Math.Abs(v.Speed) < 0.02f) v.EngineOn = false;
            }
            // Fuel and wear based on game hours; ensure enough consumption for short real interactions too.
            float load = 0.22f + Math.Abs(throttle) * 0.75f + (im != null && im.Working ? 0.55f : 0f) + Math.Abs(v.Speed) / Math.Max(1f, def.MaxSpeed) * 0.25f;
            float burn = (float)gameHours * def.FuelUsePerHour * load + dt * 0.006f * load;
            if (v.Fuel > 0f) v.Fuel = Math.Max(0f, v.Fuel - burn);
            float wearHours = (float)gameHours * (0.5f + load * 0.8f);
            if (wearHours > 0f)
            {
                v.Hours += wearHours;
                float wearScale = 0.00022f * (w.Mode == FarmMode.Realistic || w.Options.RealisticRules ? 1.6f : 1f);
                v.Engine = Math.Max(0f, v.Engine - wearHours * wearScale * (0.7f + Math.Abs(throttle) * 0.6f));
                v.Transmission = Math.Max(0f, v.Transmission - wearHours * wearScale * 0.55f);
                v.Tyres = Math.Max(0f, v.Tyres - wearHours * wearScale * (0.8f + (im != null && im.Lowered ? 0.6f : 0f)));
                v.Hydraulic = Math.Max(0f, v.Hydraulic - wearHours * wearScale * (im != null && im.Lowered ? 1.2f : 0.3f));
                v.Electrical = Math.Max(0f, v.Electrical - wearHours * wearScale * 0.35f);
                if (v.OverallCondition < 0.12f && !v.Damaged) { v.Damaged = true; w.Emit(FarmEventType.Error, v.Name + " has broken down and needs workshop repair!"); }
            }
            if (v.Fuel <= 0.001f && throttle != 0f) w.Emit(FarmEventType.Error, v.Name + " is out of fuel.");
            // Move with collision and inertia.
            float move = v.Speed * dt;
            float nx = v.X + (float)Math.Cos(v.Angle) * move;
            float ny = v.Y + (float)Math.Sin(v.Angle) * move;
            if (TerrainFactor(w, nx, ny) < 0f || BlockedByBuilding(w, nx, ny) || nx < 1f || ny < 1f || nx > w.Width - 2f || ny > w.Height - 2f)
            {
                if (Math.Abs(v.Speed) > 1.5f) { v.Tyres = Math.Max(0f, v.Tyres - 0.005f); v.Engine = Math.Max(0f, v.Engine - 0.002f); }
                v.Speed = -v.Speed * 0.15f;
            }
            else { v.X = nx; v.Y = ny; v.Odometer += Math.Abs(move); }
            if (im != null && im.AttachedVehicleId == v.Id) { im.X = v.X + (float)Math.Cos(v.Angle) * 1.8f; im.Y = v.Y + (float)Math.Sin(v.Angle) * 1.8f; }
        }

        /// <summary>
        /// Refuels the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="v">The </param>
        /// <param name="liters">The liters</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool Refuel(FarmWorld w, VehicleInstance v, double liters, out string msg)
        {
            msg = string.Empty;
            if (v == null || liters <= 0) { msg = "No vehicle or fuel."; return false; }
            double space = v.FuelCapacity - v.Fuel;
            double amount = Math.Min(liters, space);
            if (amount <= 0.001) { msg = "Tank is already full."; return false; }
            if (w.FuelReserve + 0.001 < amount) { msg = "Not enough fuel in the farm fuel tank."; return false; }
            w.FuelReserve -= amount; v.Fuel += (float)amount; msg = "Refuelled " + v.Name + " (+" + amount.ToString("0.0") + " L).";
            return true;
        }

        /// <summary>
        /// Lowers the implement using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="v">The </param>
        /// <param name="lowered">The lowered</param>
        /// <param name="msg">The msg</param>
        public static void LowerImplement(FarmWorld w, VehicleInstance v, bool lowered, out string msg)
        {
            ImplementInstance im = Attached(w, v); msg = string.Empty;
            if (im == null) { msg = "No implement attached."; return; }
            if (lowered && v.Hydraulic < 0.1f) { msg = "Hydraulics are too weak to lower the implement."; return; }
            im.Lowered = lowered; if (!lowered) im.Working = false;
            msg = (lowered ? "Lowered " : "Raised ") + ImplementCatalog.Get(im.DefId).Name + ".";
        }

        /// <summary>
        /// Sets the working using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="v">The </param>
        /// <param name="working">The working</param>
        /// <param name="msg">The msg</param>
        public static void SetWorking(FarmWorld w, VehicleInstance v, bool working, out string msg)
        {
            ImplementInstance im = Attached(w, v); msg = string.Empty;
            if (im == null) { msg = "No implement attached."; return; }
            if (working && !im.Lowered) { msg = "Lower the implement before activating it."; return; }
            if (working && v.Fuel <= 0.001f) { msg = "Out of fuel."; return; }
            im.Working = working;
            msg = (working ? "Activated " : "Stopped ") + ImplementCatalog.Get(im.DefId).Name + ".";
        }

        /// <summary>
        /// Parcels the at using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The parcel</returns>
        public static Parcel ParcelAt(FarmWorld w, float x, float y)
        {
            foreach (Parcel p in w.Parcels)
                if (x >= p.X && x < p.X + p.Width && y >= p.Y && y < p.Y + p.Height) return p;
            return null;
        }

        /// <summary>
        /// Updates the field work using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="v">The </param>
        /// <param name="dt">The dt</param>
        /// <param name="message">The message</param>
        public static void UpdateFieldWork(FarmWorld w, VehicleInstance v, float dt, out string message)
        {
            message = string.Empty;
            if (v == null || dt <= 0f) return;
            ImplementInstance im = Attached(w, v);
            bool harvesterMode = im == null && v.IsHarvester;
            if (im == null && !harvesterMode) return;
            ImplementDef idef = im != null ? ImplementCatalog.Get(im.DefId) : null;
            VehicleDef vdef = VehicleCatalog.Get(v.DefId);
            if ((im != null && idef == null) || vdef == null) return;
            if (!harvesterMode && (!im.Lowered || !im.Working)) return;
            if (v.Fuel <= 0.001f || Math.Abs(v.Speed) < 0.2f) { return; }
            ToolOperation op = harvesterMode ? ToolOperation.Harvest : idef.Operation;
            if (op == ToolOperation.None) { message = idef.Name + " is not a field working implement."; return; }
            Parcel p = ParcelAt(w, v.X, v.Y);
            if (p == null) return;
            if (!CropSystem.IsOwned(p) && w.Mode != FarmMode.Sandbox) { message = "You do not own this parcel."; return; }
            if (TimeWeatherSystem.IsFieldWorkBlocked(w, p)) { message = "Field conditions too wet for work."; return; }
            float speedFactor = 0.55f + 0.45f * Math.Min(1f, Math.Abs(v.Speed) / Math.Max(1f, vdef.MaxSpeed));
            float cond = 0.55f + 0.45f * v.OverallCondition;
            float workSpeed = harvesterMode ? 1f : idef.WorkSpeed;
            p.WorkProgress += dt * workSpeed * vdef.WorkSpeed * speedFactor * cond * 0.32f;
            p.Coverage = FarmMath.Clamp01(p.WorkProgress);
            if (harvesterMode) { v.Engine = Math.Max(0f, v.Engine - dt * 0.00025f); v.Tyres = Math.Max(0f, v.Tyres - dt * 0.0002f); }
            else { v.Hydraulic = Math.Max(0f, v.Hydraulic - dt * 0.0006f); im.Condition = Math.Max(0f, im.Condition - dt * 0.0005f); }
            if (p.WorkProgress < 1f) return;
            p.WorkProgress = 0f;
            bool ok = false;
            string msg = string.Empty;
            switch (op)
            {
                case ToolOperation.RemoveResidue:
                case ToolOperation.Plow:
                case ToolOperation.Subsoil:
                case ToolOperation.Cultivate:
                case ToolOperation.Level:
                    ok = CropSystem.ApplyLandOperation(w, p, idef.Operation, out msg); break;
                case ToolOperation.Seed:
                {
                    if (string.IsNullOrEmpty(im.LoadedProductId) || !im.LoadedProductId.StartsWith("seed_", StringComparison.Ordinal)) { msg = "Load seeds into the " + idef.Name + " first."; break; }
                    string cropId = im.LoadedProductId.Substring(5);
                    CropDef crop = CropCatalog.Get(cropId);
                    if (crop == null) { msg = "Unknown seed type."; break; }
                    double required = CropSystem.RequiredSeedKg(p, crop);
                    if (im.LoadedKg + 0.001 < required) { msg = "Seed drill needs " + required.ToString("0.0") + " kg of seed; only " + im.LoadedKg.ToString("0.0") + " kg left."; break; }
                    double used = CropSystem.Seed(w, p, cropId, required, out msg, false);
                    if (used > 0) { im.LoadedKg -= used; if (im.LoadedKg <= 0.001) { im.LoadedKg = 0; im.LoadedProductId = string.Empty; } ok = true; }
                    break;
                }
                case ToolOperation.Fertilize:
                {
                    if (string.IsNullOrEmpty(im.LoadedProductId) || ProductCatalog.Get(im.LoadedProductId)?.Category != ProductCategory.Fertilizer) { msg = "Load fertilizer into the spreader first."; break; }
                    double kg = Math.Min(im.LoadedKg, Math.Max(2.0, 26.0 * p.Surface));
                    if (kg <= 0.001) { msg = "Spreader is empty."; break; }
                    ok = CropSystem.ApplyFertilizer(w, p, im.LoadedProductId, kg, out msg);
                    if (ok) { im.LoadedKg -= kg; if (im.LoadedKg <= 0.001) { im.LoadedKg = 0; im.LoadedProductId = string.Empty; } }
                    break;
                }
                case ToolOperation.Spray:
                {
                    if (string.IsNullOrEmpty(im.LoadedProductId) || ProductCatalog.Get(im.LoadedProductId)?.Category != ProductCategory.Pesticide) { msg = "Load pesticide, herbicide or fungicide into the sprayer first."; break; }
                    double liters = Math.Min(im.LoadedKg, Math.Max(2.0, 24.0 * p.Surface));
                    if (liters <= 0.001) { msg = "Sprayer tank is empty."; break; }
                    ok = CropSystem.ApplySpray(w, p, im.LoadedProductId, liters, out msg);
                    if (ok) { im.LoadedKg -= liters; if (im.LoadedKg <= 0.001) { im.LoadedKg = 0; im.LoadedProductId = string.Empty; } }
                    break;
                }
                case ToolOperation.Harvest:
                {
                    CropDef crop = CropCatalog.Get(p.CropId);
                    if (crop == null) { msg = "Nothing to harvest on this parcel."; break; }
                    if (!CropSystem.HarvesterSupports(vdef, crop) && (idef == null || idef.Id != "forage_harvester")) { msg = vdef.Name + " cannot harvest " + crop.Name + ". Use a compatible harvester."; break; }
                    if (!p.ReadyToHarvest) { msg = crop.Name + " is not ready to harvest yet."; break; }
                    if (v.Cargo.CapacityKg <= 0.01f) { msg = v.Name + " has no grain tank capacity."; break; }
                    ProductDef pd = ProductCatalog.Get(crop.Id);
                    double freeKg = v.Cargo.FreeKg;
                    float projected = CropSystem.YieldPotential(p);
                    if (freeKg < (pd?.WeightKg ?? 1f)) { msg = v.Name + " grain tank is full. Unload before continuing."; break; }
                    float efficiency = FarmMath.Clamp(0.62f + 0.28f * v.OverallCondition + 0.12f * vdef.WorkSpeed - Math.Max(0f, Math.Abs(v.Speed) / Math.Max(1f, vdef.MaxSpeed) - 0.8f) * 0.3f, 0.35f, 0.97f);
                    float expected = projected * efficiency;
                    double maxUnitsBySpace = freeKg / Math.Max(0.01f, pd?.WeightKg ?? 1f);
                    float limitedEff = expected > maxUnitsBySpace ? efficiency * (float)(maxUnitsBySpace / Math.Max(0.01f, expected)) : efficiency;
                    float yield = CropSystem.Harvest(w, p, Math.Max(0.05f, limitedEff), out float quality, out msg);
                    if (yield <= 0) break;
                    double spaceFactor = 0.85 + 0.15 * quality;
                    double stored = v.Cargo.Add(crop.Id, yield * spaceFactor);
                    double lost = yield - stored;
                    p.HarvestedYield = yield;
                    msg = msg + " Stored " + stored.ToString("0") + " units in " + v.Name + (lost > 0.5 ? " (" + lost.ToString("0") + " lost - tank full)." : ".") + " Quality " + Math.Round(quality * 100) + "%.";
                    ok = true;
                    break;
                }
            }
            if (im != null) im.Working = ok ? im.Working : false;
            p.Coverage = 0f;
            if (!string.IsNullOrEmpty(msg)) { message = msg; w.Emit(ok ? FarmEventType.FieldWork : FarmEventType.Error, msg, ok ? 1 : 0, v.X, v.Y); }
        }

        /// <summary>
        /// Effectives the work speed using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="v">The </param>
        /// <returns>The float</returns>
        public static float EffectiveWorkSpeed(FarmWorld w, VehicleInstance v)
        {
            if (v == null) return 0f;
            VehicleDef d = VehicleCatalog.Get(v.DefId);
            return d == null ? 0f : Math.Max(0.2f, d.MaxSpeed * (0.5f + 0.5f * v.OverallCondition));
        }

        /// <summary>
        /// Maintains the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="v">The </param>
        /// <param name="service">The service</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool Maintain(FarmWorld w, VehicleInstance v, string service, out string msg)
        {
            msg = string.Empty;
            if (v == null) { msg = "No vehicle."; return false; }
            double cost = 0; string label = service;
            switch (service)
            {
                case "oil": cost = 150; v.Engine = Math.Min(1f, v.Engine + 0.12f); v.Transmission = Math.Min(1f, v.Transmission + 0.05f); break;
                case "filters": cost = 110; v.Engine = Math.Min(1f, v.Engine + 0.06f); v.Electrical = Math.Min(1f, v.Electrical + 0.04f); break;
                case "engine": cost = 900; v.Engine = Math.Min(1f, v.Engine + 0.3f); break;
                case "tyres": cost = 480; v.Tyres = Math.Min(1f, v.Tyres + 0.35f); break;
                case "hydraulic": cost = 420; v.Hydraulic = Math.Min(1f, v.Hydraulic + 0.35f); break;
                case "electrical": cost = 360; v.Electrical = Math.Min(1f, v.Electrical + 0.35f); break;
                case "grease": cost = 90; v.Hydraulic = Math.Min(1f, v.Hydraulic + 0.12f); v.Transmission = Math.Min(1f, v.Transmission + 0.1f); break;
                case "clean": cost = 50; v.Engine = Math.Min(1f, v.Engine + 0.04f); v.Tyres = Math.Min(1f, v.Tyres + 0.04f); v.Hydraulic = Math.Min(1f, v.Hydraulic + 0.04f); break;
                case "full": cost = 1800; v.Engine = Math.Min(1f, v.Engine + 0.35f); v.Transmission = Math.Min(1f, v.Transmission + 0.3f); v.Tyres = Math.Min(1f, v.Tyres + 0.3f); v.Hydraulic = Math.Min(1f, v.Hydraulic + 0.3f); v.Electrical = Math.Min(1f, v.Electrical + 0.3f); break;
                default: msg = "Unknown maintenance service."; return false;
            }
            if (w.Money < cost) { msg = "Not enough money for " + service + " service (" + cost.ToString("0") + ")."; return false; }
            w.Money -= cost; w.TotalExpenses += cost; w.Ledger.Add(new LedgerEntry { Day = w.Time.Day, Category = "Maintenance", Description = label + " - " + v.Name, Amount = -cost });
            if (v.OverallCondition >= 0.25f) v.Damaged = false;
            msg = "Service '" + label + "' done on " + v.Name + " (-" + cost.ToString("0") + ").";
            w.Emit(FarmEventType.Repair, msg, cost);
            return true;
        }
    }
}
