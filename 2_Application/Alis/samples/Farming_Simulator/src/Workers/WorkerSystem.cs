// --------------------------------------------------------------------------
//  File:WorkerSystem.cs
//  Alis: FARMING SIMULATOR - employees, roles, hiring, job assignment, automation, fatigue, skills and salaries
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The worker system class
    /// </summary>
    public static class WorkerSystem
    {
        /// <summary>
        /// The candidate names
        /// </summary>
        public static readonly string[] CandidateNames = { "Marta Ruiz", "Tomás Vega", "Elena Park", "Hugo Lind", "Nora Blake", "Iván Costa", "Sofía Marín" };

        /// <summary>
        /// Generates the candidates using the specified w
        /// </summary>
        /// <param name="w">The </param>
        public static void GenerateCandidates(FarmWorld w)
        {
            if (w.Workers.Count > 0) return;
            WorkerRole[] roles = { WorkerRole.TractorOperator, WorkerRole.HarvesterOperator, WorkerRole.Herder, WorkerRole.Mechanic, WorkerRole.Driver, WorkerRole.ProductionManager, WorkerRole.Administrator };
            for (int i = 0; i < roles.Length; i++)
            {
                WorkerRole role = roles[i];
                double baseSalary = role == WorkerRole.Administrator ? 150 : role == WorkerRole.ProductionManager ? 130 : role == WorkerRole.Mechanic ? 120 : role == WorkerRole.Herder ? 95 : 105;
                Worker wk = new Worker
                {
                    Id = w.NextId(), Name = CandidateNames[i % CandidateNames.Length], Role = role, SalaryPerDay = baseSalary + FarmRng.Range(w, -10, 25),
                    Skill = (float)FarmRng.Range(w, 0.5, 0.82), Precision = (float)FarmRng.Range(w, 0.55, 0.88), Experience = (float)FarmRng.Range(w, 0, 60), Hired = false,
                    Specialty = role == WorkerRole.TractorOperator ? "Field work" : role == WorkerRole.HarvesterOperator ? "Harvesting" : role == WorkerRole.Herder ? "Animal welfare" : role == WorkerRole.Mechanic ? "Repairs" : role == WorkerRole.Driver ? "Logistics" : role == WorkerRole.ProductionManager ? "Processing" : "Administration"
                };
                w.Workers.Add(wk);
            }
        }

        /// <summary>
        /// Hires the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="workerId">The worker id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool Hire(FarmWorld w, int workerId, out string msg)
        {
            msg = string.Empty;
            Worker wk = w.GetWorker(workerId);
            if (wk == null) { msg = "Worker not found."; return false; }
            if (wk.Hired) { msg = wk.Name + " is already employed."; return false; }
            if (w.Mode == FarmMode.Realistic && w.FarmLevel < 2 && w.Workers.Count(x => x.Hired) >= 2) { msg = "Realistic mode limits early hiring to two workers until farm level 2."; return false; }
            double fee = wk.SalaryPerDay * 2;
            if (w.Money < fee) { msg = "Not enough money for hiring fee (" + fee.ToString("0") + ")."; return false; }
            EconomySystem.Pay(w, fee, "Wages", "Hiring fee for " + wk.Name, true);
            wk.Hired = true; w.HiredWorkers = w.Workers.Count(x => x.Hired);
            msg = "Hired " + wk.Name + " (" + wk.Role + ", " + wk.SalaryPerDay.ToString("0") + "/day).";
            w.Emit(FarmEventType.Hire, msg, fee);
            return true;
        }

        /// <summary>
        /// Fires the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="workerId">The worker id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool Fire(FarmWorld w, int workerId, out string msg)
        {
            msg = string.Empty; Worker wk = w.GetWorker(workerId);
            if (wk == null || !wk.Hired) { msg = "Worker is not employed."; return false; }
            EconomySystem.Pay(w, wk.SalaryPerDay, "Wages", "Severance for " + wk.Name);
            wk.Hired = false; wk.Busy = false; w.HiredWorkers = w.Workers.Count(x => x.Hired);
            msg = "Let " + wk.Name + " go.";
            return true;
        }

        /// <summary>
        /// Cans the assign role using the specified wk
        /// </summary>
        /// <param name="wk">The wk</param>
        /// <param name="job">The job</param>
        /// <returns>The bool</returns>
        public static bool CanAssignRole(Worker wk, JobType job)
        {
            if (wk == null) return false;
            if (wk.Role == WorkerRole.Administrator) return true;
            switch (job)
            {
                case JobType.Plow: case JobType.Cultivate: case JobType.Seed: case JobType.Fertilize: case JobType.Spray: return wk.Role == WorkerRole.TractorOperator;
                case JobType.Harvest: return wk.Role == WorkerRole.HarvesterOperator;
                case JobType.FeedAnimals: case JobType.CleanFacilities: return wk.Role == WorkerRole.Herder;
                case JobType.Transport: return wk.Role == WorkerRole.Driver;
                case JobType.Process: return wk.Role == WorkerRole.ProductionManager;
                case JobType.Repair: return wk.Role == WorkerRole.Mechanic || wk.Role == WorkerRole.TractorOperator;
                default: return false;
            }
        }

        /// <summary>
        /// Operations the for using the specified job
        /// </summary>
        /// <param name="job">The job</param>
        /// <returns>The tool operation</returns>
        private static ToolOperation OperationFor(JobType job)
        {
            switch (job)
            {
                case JobType.Plow: return ToolOperation.Plow;
                case JobType.Cultivate: return ToolOperation.Cultivate;
                case JobType.Seed: return ToolOperation.Seed;
                case JobType.Fertilize: return ToolOperation.Fertilize;
                case JobType.Spray: return ToolOperation.Spray;
                case JobType.Harvest: return ToolOperation.Harvest;
                default: return ToolOperation.None;
            }
        }

        /// <summary>
        /// Assigns the job using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="workerId">The worker id</param>
        /// <param name="job">The job</param>
        /// <param name="parcelId">The parcel id</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="implementId">The implement id</param>
        /// <param name="cropId">The crop id</param>
        /// <param name="productId">The product id</param>
        /// <param name="amount">The amount</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool AssignJob(FarmWorld w, int workerId, JobType job, int parcelId, int vehicleId, int implementId, string cropId, string productId, double amount, out string msg)
        {
            msg = string.Empty;
            Worker wk = w.GetWorker(workerId);
            if (wk == null || !wk.Hired) { msg = "Worker is not employed."; return false; }
            if (wk.Busy) { msg = wk.Name + " is already busy."; return false; }
            if (wk.Fatigue > 0.85f) { msg = wk.Name + " is exhausted and needs rest."; return false; }
            if (!CanAssignRole(wk, job)) { msg = wk.Name + " (" + wk.Role + ") cannot perform " + job + "."; return false; }
            bool fieldJob = job == JobType.Plow || job == JobType.Cultivate || job == JobType.Seed || job == JobType.Fertilize || job == JobType.Spray || job == JobType.Harvest;
            Parcel parcel = w.GetParcel(parcelId);
            VehicleInstance vehicle = w.GetVehicle(vehicleId);
            ImplementInstance implement = w.GetImplement(implementId);
            if (fieldJob)
            {
                if (parcel == null || !CropSystem.IsOwned(parcel)) { msg = "Select an owned parcel for field work."; return false; }
                if (vehicle == null) { msg = "Select a vehicle for field work."; return false; }
                if (job == JobType.Harvest)
                {
                    if (!vehicle.IsHarvester) { msg = "Harvest jobs require a harvester."; return false; }
                    CropDef crop = CropCatalog.Get(parcel.CropId);
                    if (crop == null || !CropSystem.HarvesterSupports(VehicleCatalog.Get(vehicle.DefId), crop)) { msg = "Assigned harvester is not compatible with this crop."; return false; }
                }
                else
                {
                    if (!vehicle.IsTractor) { msg = "This operation requires a tractor."; return false; }
                    if (implement == null) { msg = "Select a compatible implement."; return false; }
                    ImplementDef idef = ImplementCatalog.Get(implement.DefId);
                    if (idef == null || idef.Operation != OperationFor(job)) { msg = idef?.Name + " is not suitable for " + job + "."; return false; }
                    if (!VehicleSystem.CanAttach(w, vehicle, implement, out string attachErr) && vehicle.AttachedImplementId != implement.Id) { msg = attachErr; return false; }
                }
            }
            if (job == JobType.Repair && vehicle == null) { msg = "Select a vehicle to repair."; return false; }
            if (job == JobType.Transport && amount <= 0) { msg = "Set a transport amount."; return false; }
            if (job == JobType.Process && string.IsNullOrEmpty(productId)) { msg = "Select a recipe."; return false; }
            wk.Job = job; wk.JobParcelId = parcelId; wk.JobVehicleId = vehicleId; wk.JobImplementId = implementId; wk.JobCropId = cropId ?? string.Empty;
            wk.JobProductId = productId ?? string.Empty; wk.JobAmount = amount; wk.JobProgressHours = 0f; wk.Busy = true;
            float skill = Math.Max(0.25f, wk.Skill * (1f - wk.Fatigue * 0.3f));
            if (fieldJob)
            {
                float width = job == JobType.Harvest ? 3.2f : (implement != null ? ImplementCatalog.Get(implement.DefId).WorkingWidth : 3f);
                wk.JobDurationHours = Math.Max(0.6f, parcel.Surface * 4.2f / Math.Max(0.4f, skill * Math.Max(0.6f, width * 0.5f + 0.5f)));
            }
            else if (job == JobType.FeedAnimals || job == JobType.CleanFacilities) wk.JobDurationHours = Math.Max(0.5f, Math.Max(1, w.Animals.Count) * 0.12f);
            else if (job == JobType.Repair) wk.JobDurationHours = 3f;
            else if (job == JobType.Process) wk.JobDurationHours = 1.5f;
            else wk.JobDurationHours = Math.Max(1f, 1.5f + (float)(amount / 120.0));
            msg = wk.Name + " assigned to " + job + (parcel != null ? " on " + parcel.Name : string.Empty) + " (~" + wk.JobDurationHours.ToString("0.0") + "h).";
            w.Emit(FarmEventType.Hire, msg);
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
            float h = (float)hours;
            for (int i = 0; i < w.Workers.Count; i++)
            {
                Worker wk = w.Workers[i];
                if (!wk.Hired) continue;
                if (!wk.Busy)
                {
                    wk.Fatigue = Math.Max(0f, wk.Fatigue - 0.018f * h);
                    continue;
                }
                wk.Fatigue = FarmMath.Clamp01(wk.Fatigue + 0.014f * h);
                float speed = Math.Max(0.25f, wk.Skill * wk.Precision * (1f - wk.Fatigue * 0.35f));
                wk.JobProgressHours += h * speed;
                if (wk.JobProgressHours < wk.JobDurationHours) continue;
                bool ok = ExecuteJob(w, wk, out string msg);
                wk.Busy = false; wk.JobProgressHours = 0f; wk.Experience += 1f;
                if (ok)
                {
                    wk.Skill = Math.Min(1f, wk.Skill + 0.004f); wk.Precision = Math.Min(1f, wk.Precision + 0.003f);
                    if (wk.Role == WorkerRole.TractorOperator || wk.Role == WorkerRole.HarvesterOperator) wk.Specialty = "Field work";
                    w.Emit(FarmEventType.Hire, wk.Name + " completed " + wk.Job + "." + (string.IsNullOrEmpty(msg) ? "" : " " + msg));
                    w.Reputation = Math.Min(100, w.Reputation + 0.05);
                }
                else if (!string.IsNullOrEmpty(msg)) w.Emit(FarmEventType.Error, wk.Name + " job failed: " + msg);
            }
        }

        /// <summary>
        /// Executes the job using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="wk">The wk</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        private static bool ExecuteJob(FarmWorld w, Worker wk, out string msg)
        {
            msg = string.Empty;
            switch (wk.Job)
            {
                case JobType.Plow:
                case JobType.Cultivate:
                case JobType.Seed:
                case JobType.Fertilize:
                case JobType.Spray:
                case JobType.Harvest:
                    return ExecuteFieldJob(w, wk, out msg);
                case JobType.FeedAnimals:
                    bool fed = AnimalSystem.FeedAll(w, out string fmsg);
                    AnimalSystem.WaterAll(w, out string wmsg);
                    msg = fmsg + " " + wmsg; return fed;
                case JobType.CleanFacilities:
                    return AnimalSystem.CleanAll(w, out msg);
                case JobType.Repair:
                {
                    VehicleInstance v = w.GetVehicle(wk.JobVehicleId);
                    if (v == null) { msg = "Vehicle missing."; return false; }
                    float before = v.OverallCondition;
                    v.Engine = Math.Min(1f, v.Engine + 0.15f); v.Transmission = Math.Min(1f, v.Transmission + 0.12f); v.Tyres = Math.Min(1f, v.Tyres + 0.1f); v.Hydraulic = Math.Min(1f, v.Hydraulic + 0.12f); v.Electrical = Math.Min(1f, v.Electrical + 0.1f);
                    if (v.OverallCondition >= 0.25f) v.Damaged = false;
                    EconomySystem.Pay(w, 120, "Maintenance", "Worker repair " + v.Name);
                    msg = v.Name + " serviced."; return v.OverallCondition > before;
                }
                case JobType.Process:
                {
                    RecipeDef recipe = RecipeCatalog.Get(wk.JobProductId);
                    if (recipe == null) { msg = "Unknown recipe."; return false; }
                    BuildingInstance b = w.Buildings.FirstOrDefault(x => x.Completed && x.Type == recipe.Building && (x.ActiveRecipeId == recipe.Id || string.IsNullOrEmpty(x.ActiveRecipeId)));
                    if (b == null) { msg = "No suitable production building."; return false; }
                    return ProductionSystem.StartProduction(w, b.Id, recipe.Id, out msg);
                }
                case JobType.Transport:
                    return ExecuteTransport(w, wk, out msg);
            }
            return false;
        }

        /// <summary>
        /// Executes the field job using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="wk">The wk</param>
        /// <param name="msg">The msg</param>
        /// <returns>The ok</returns>
        private static bool ExecuteFieldJob(FarmWorld w, Worker wk, out string msg)
        {
            msg = string.Empty;
            Parcel p = w.GetParcel(wk.JobParcelId); VehicleInstance v = w.GetVehicle(wk.JobVehicleId); ImplementInstance im = w.GetImplement(wk.JobImplementId);
            if (p == null || v == null) { msg = "Parcel or vehicle missing."; return false; }
            if (v.Fuel <= 0.5f) { msg = v.Name + " has no fuel."; return false; }
            ImplementDef idef = im != null ? ImplementCatalog.Get(im.DefId) : null;
            if (wk.Job != JobType.Harvest)
            {
                if (im == null) { msg = "Implement missing."; return false; }
                if (v.AttachedImplementId != im.Id)
                {
                    if (!VehicleSystem.CanAttach(w, v, im, out msg)) return false;
                    if (v.AttachedImplementId >= 0) VehicleSystem.Detach(w, v, out _);
                    VehicleSystem.Attach(w, v, im, out _);
                }
                if (idef.Operation != OperationFor(wk.Job)) { msg = idef.Name + " does not match " + wk.Job + "."; return false; }
            }
            VehicleDef vdef = VehicleCatalog.Get(v.DefId);
            v.X = p.X + p.Width * 0.5f; v.Y = p.Y + p.Height * 0.5f;
            p.WorkProgress = 1f;
            bool ok;
            switch (wk.Job)
            {
                case JobType.Plow: ok = CropSystem.ApplyLandOperation(w, p, ToolOperation.Plow, out msg); break;
                case JobType.Cultivate: ok = CropSystem.ApplyLandOperation(w, p, ToolOperation.Cultivate, out msg); break;
                case JobType.Seed:
                {
                    CropDef crop = CropCatalog.Get(wk.JobCropId);
                    if (crop == null) { msg = "No crop selected."; return false; }
                    double required = CropSystem.RequiredSeedKg(p, crop);
                    if (!CropSystem.CanSeed(w, p, crop, out msg)) return false;
                    string seedId = "seed_" + crop.Id;
                    if (im.LoadedProductId != seedId && im.LoadedKg > 0.001) { StorageHelper.AddToFarm(w, im.LoadedProductId, im.LoadedKg, false); im.LoadedKg = 0; im.LoadedProductId = string.Empty; }
                    if (im.LoadedKg + 0.001 < required) { if (!VehicleSystem.LoadImplement(w, im, seedId, required - im.LoadedKg, out msg, true)) return false; }
                    double used = CropSystem.Seed(w, p, crop.Id, required, out msg, false);
                    if (used <= 0) return false;
                    im.LoadedKg = Math.Max(0, im.LoadedKg - used); if (im.LoadedKg <= 0.001) { im.LoadedKg = 0; im.LoadedProductId = string.Empty; }
                    ok = true; break;
                }
                case JobType.Fertilize:
                {
                    string fert = string.IsNullOrEmpty(wk.JobProductId) ? w.SelectedFertilizer : wk.JobProductId;
                    if (ProductCatalog.Get(fert)?.Category != ProductCategory.Fertilizer) { msg = "Invalid fertilizer."; return false; }
                    if (im.LoadedProductId != fert && im.LoadedKg > 0.001) { StorageHelper.AddToFarm(w, im.LoadedProductId, im.LoadedKg, false); im.LoadedKg = 0; im.LoadedProductId = string.Empty; }
                    if (im.LoadedKg < 1) { if (!VehicleSystem.LoadImplement(w, im, fert, idef.CapacityKg, out msg, true)) return false; }
                    double kg = Math.Min(im.LoadedKg, Math.Max(2.0, 20.0 * p.Surface));
                    ok = CropSystem.ApplyFertilizer(w, p, fert, kg, out msg);
                    if (ok) { im.LoadedKg = Math.Max(0, im.LoadedKg - kg); if (im.LoadedKg <= 0.001) { im.LoadedKg = 0; im.LoadedProductId = string.Empty; } }
                    break;
                }
                case JobType.Spray:
                {
                    string spray = string.IsNullOrEmpty(wk.JobProductId) ? w.SelectedSpray : wk.JobProductId;
                    if (ProductCatalog.Get(spray)?.Category != ProductCategory.Pesticide) { msg = "Invalid spray product."; return false; }
                    if (im.LoadedProductId != spray && im.LoadedKg > 0.001) { StorageHelper.AddToFarm(w, im.LoadedProductId, im.LoadedKg, false); im.LoadedKg = 0; im.LoadedProductId = string.Empty; }
                    if (im.LoadedKg < 1) { if (!VehicleSystem.LoadImplement(w, im, spray, idef.CapacityKg, out msg, true)) return false; }
                    double liters = Math.Min(im.LoadedKg, Math.Max(2.0, 18.0 * p.Surface));
                    ok = CropSystem.ApplySpray(w, p, spray, liters, out msg);
                    if (ok) { im.LoadedKg = Math.Max(0, im.LoadedKg - liters); if (im.LoadedKg <= 0.001) { im.LoadedKg = 0; im.LoadedProductId = string.Empty; } }
                    break;
                }
                case JobType.Harvest:
                {
                    if (!v.IsHarvester) { msg = "Vehicle is not a harvester."; return false; }
                    CropDef crop = CropCatalog.Get(p.CropId);
                    if (crop == null || !p.ReadyToHarvest) { msg = "Crop not ready."; return false; }
                    if (!CropSystem.HarvesterSupports(vdef, crop)) { msg = "Harvester incompatible with crop."; return false; }
                    float before = p.HarvestedYield;
                    if (v.Cargo.UsedKg > v.Cargo.CapacityKg * 0.85f) VehicleSystem.UnloadVehicle(w, v, crop.Id, v.Cargo.Amount(crop.Id), out _);
                    float yield = CropSystem.Harvest(w, p, FarmMath.Clamp(0.6f + 0.3f * wk.Skill + 0.08f * v.OverallCondition, 0.4f, 0.94f), out float quality, out msg);
                    if (yield <= 0) return false;
                    double stored = v.Cargo.Add(crop.Id, yield);
                    if (stored < yield) VehicleSystem.UnloadVehicle(w, v, crop.Id, v.Cargo.Amount(crop.Id), out _);
                    double storedFarm = StorageHelper.AddToFarm(w, crop.Id, yield);
                    if (storedFarm > 0) w.ProductQuality[crop.Id] = ((w.ProductQuality.TryGetValue(crop.Id, out double oldq) ? oldq : 0.8) + quality) * 0.5;
                    else { msg = "Storage full, harvest lost."; return false; }
                    // If the harvester cargo has content, unload into storage (automation logistics).
                    if (v.Cargo.UsedKg > 0.1f) VehicleSystem.UnloadVehicle(w, v, crop.Id, v.Cargo.Amount(crop.Id), out _);
                    ok = true; break;
                }
                default: return false;
            }
            // Fuel and wear for the machine hours.
            double fuelUse = vdef.FuelUsePerHour * (wk.JobDurationHours * 0.75 + 0.6);
            v.Fuel = Math.Max(0f, v.Fuel - (float)fuelUse);
            float wear = (float)(wk.JobDurationHours * 0.18);
            v.Hours += (float)wk.JobDurationHours * 0.5f;
            v.Engine = Math.Max(0.05f, v.Engine - wear * 0.00022f); v.Transmission = Math.Max(0.05f, v.Transmission - wear * 0.00016f);
            v.Tyres = Math.Max(0.05f, v.Tyres - wear * 0.00024f); v.Hydraulic = Math.Max(0.05f, v.Hydraulic - wear * 0.00018f);
            if (im != null) { im.Condition = Math.Max(0.05f, im.Condition - wear * 0.0002f); im.Lowered = false; im.Working = false; }
            return ok;
        }

        /// <summary>
        /// Executes the transport using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="wk">The wk</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        private static bool ExecuteTransport(FarmWorld w, Worker wk, out string msg)
        {
            msg = string.Empty;
            string product = wk.JobProductId;
            double amount = wk.JobAmount;
            if (string.IsNullOrEmpty(product) || amount <= 0) { msg = "Invalid transport request."; return false; }
            // Deliver to the best buyer market rate as automated logistics; requires vehicle or driver.
            double available = StorageHelper.TakeFromFarm(w, product, amount, false);
            if (available <= 0.001) { msg = "No " + product + " in storage."; return false; }
            double revenue = 0;
            string buyer = BuyerCatalog.All[0].Id;
            // Put back temporarily to use SellProduct path cleanly.
            StorageHelper.AddToFarm(w, product, available, false);
            bool sold = EconomySystem.SellProduct(w, product, available, buyer, out revenue, out msg);
            if (!sold) return false;
            if (wk.JobVehicleId >= 0)
            {
                VehicleInstance v = w.GetVehicle(wk.JobVehicleId);
                if (v != null)
                {
                    VehicleDef d = VehicleCatalog.Get(v.DefId);
                    v.Fuel = Math.Max(0f, v.Fuel - (d != null ? d.FuelUsePerHour * 2f + 3f : 5f));
                    v.Hours += 2f; v.Engine = Math.Max(0.05f, v.Engine - 0.0015f); v.Tyres = Math.Max(0.05f, v.Tyres - 0.002f);
                }
            }
            return true;
        }
    }
}
