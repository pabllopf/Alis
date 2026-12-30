// --------------------------------------------------------------------------
//  File:FarmGame.cs
//  Alis: FARMING SIMULATOR - complete game orchestration: world creation, modes, fixed-step simulation, economic ticks, input driving and save hand-off
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The farm game class
    /// </summary>
    public sealed class FarmGame
    {
        /// <summary>
        /// Gets or sets the value of the world
        /// </summary>
        public FarmWorld World { get; private set; }
        /// <summary>
        /// Gets or sets the value of the options
        /// </summary>
        public FarmOptions Options { get; private set; } = new FarmOptions();
        /// <summary>
        /// Gets or sets the value of the settings
        /// </summary>
        public FarmSettings Settings { get; set; } = new FarmSettings();
        /// <summary>
        /// Gets or sets the value of the accumulator
        /// </summary>
        public float Accumulator { get; private set; }
        /// <summary>
        /// Gets the value of the has world
        /// </summary>
        public bool HasWorld => World != null;
        /// <summary>
        /// Gets or sets the value of the last step count
        /// </summary>
        public int LastStepCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the real time
        /// </summary>
        public float RealTime { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last message
        /// </summary>
        public string LastMessage { get; private set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the session start money
        /// </summary>
        public double SessionStartMoney { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="FarmGame"/> class
        /// </summary>
        /// <param name="settings">The settings</param>
        public FarmGame(FarmSettings settings = null)
        {
            Settings = settings ?? new FarmSettings();
            Settings.Sanitize();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="FarmGame"/> class
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="settings">The settings</param>
        public FarmGame(FarmWorld world, FarmSettings settings = null) : this(settings)
        {
            if (world != null) { World = world; Options = world.Options ?? new FarmOptions(); SessionStartMoney = world.StartingMoney; }
        }

        /// <summary>
        /// News the game using the specified options
        /// </summary>
        /// <param name="options">The options</param>
        public void NewGame(FarmOptions options = null)
        {
            Options = (options ?? new FarmOptions()).Clone();
            if (Options.Mode == FarmMode.Custom && Options.CustomMapSize >= 64 && Options.CustomMapSize <= 128) { }
            Options.CustomMapSize = Math.Max(64, Math.Min(128, Options.CustomMapSize));
            World = BuildWorld(Options);
            Options = World.Options;
            SessionStartMoney = World.StartingMoney;
            LastMessage = "Welcome to " + World.FarmName + "!";
        }

        /// <summary>
        /// Loads the world
        /// </summary>
        /// <param name="world">The world</param>
        public void Load(FarmWorld world)
        {
            if (world == null) return;
            World = world; Options = world.Options ?? new FarmOptions(); SessionStartMoney = world.StartingMoney;
            World.Paused = false;
            LastMessage = "Farm loaded: " + World.FarmName;
        }

        /// <summary>
        /// Builds the world using the specified opts
        /// </summary>
        /// <param name="opts">The opts</param>
        /// <returns>The </returns>
        public static FarmWorld BuildWorld(FarmOptions opts)
        {
            FarmOptions options = opts ?? new FarmOptions();
            FarmWorld w = new FarmWorld
            {
                Width = options.Mode == FarmMode.Custom ? Math.Max(64, Math.Min(128, options.CustomMapSize)) : FarmConstants.MapWidth,
                Height = options.Mode == FarmMode.Custom ? Math.Max(56, Math.Min(96, (int)(options.CustomMapSize * 0.66f))) : FarmConstants.MapHeight,
                FarmName = string.IsNullOrWhiteSpace(options.FarmName) ? "Oak Valley Farm" : options.FarmName,
                Mode = options.Mode, Options = options.Clone(), Seed = 20260417
            };
            w.RngState = (ulong)(w.Seed + 17);
            w.Time = new FarmTimeState { TotalMinutes = 6 * 60 };
            w.Money = options.StartingMoney; w.StartingMoney = options.StartingMoney;
            w.FarmStorage = new Storage { Name = "Farm Warehouse", CapacityKg = 6000f };
            w.WaterReserve = 5000; w.WaterCapacity = 12000; w.FuelReserve = 800;
            GenerateTerrain(w);
            GenerateParcels(w);
            SetupStartingBuildings(w);
            SetupStartingFleet(w);
            SetupStartingInventory(w);
            TimeWeatherSystem.InitializeWeather(w);
            EconomySystem.InitializeMarket(w);
            EconomySystem.GenerateContracts(w, 3);
            EconomySystem.GenerateMissions(w);
            WorkerSystem.GenerateCandidates(w);
            ApplyModeSetup(w);
            w.LastProcessedHour = -1; w.LastProcessedDay = w.Time.Day;
            w.Emit(FarmEventType.Menu, "New farm started: " + w.FarmName + " (" + w.Mode + ")");
            return w;
        }

        /// <summary>
        /// Generates the terrain using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private static void GenerateTerrain(FarmWorld w)
        {
            int n = w.Width * w.Height;
            w.RoadTiles = new bool[n]; w.WaterTiles = new bool[n]; w.ForestTiles = new bool[n]; w.HillTiles = new bool[n];
            // Horizontal main road with a short farm lane.
            for (int x = 2; x < w.Width - 2; x++) { w.RoadTiles[30 * w.Width + x] = true; if (w.Width > 50) w.RoadTiles[31 * w.Width + x] = true; }
            for (int y = 18; y < 30; y++) w.RoadTiles[y * w.Width + 24] = true;
            for (int y = 18; y < 30; y++) w.RoadTiles[y * w.Width + 25] = true;
            // Pond in the south-east corner.
            int cx = w.Width - 12, cy = w.Height - 10, rx = 7, ry = 5;
            for (int y = 0; y < w.Height; y++)
                for (int x = 0; x < w.Width; x++)
                {
                    float dx = (x - cx) / (float)rx, dy = (y - cy) / (float)ry;
                    if (dx * dx + dy * dy <= 1f) w.WaterTiles[y * w.Width + x] = true;
                }
            // Forest border patches and hills.
            for (int y = 2; y < w.Height - 2; y++)
                for (int x = 2; x < w.Width - 2; x++)
                {
                    int idx = y * w.Width + x;
                    if (w.WaterTiles[idx] || w.RoadTiles[idx]) continue;
                    bool border = x < 8 || y < 7 || x > w.Width - 9 || y > w.Height - 6;
                    if (border && ((x * 13 + y * 7) % 5 == 0)) w.ForestTiles[idx] = true;
                    if ((x > 68 && y < 9) || (x > 4 && x < 12 && y > 44 && y < 52)) w.HillTiles[idx] = ((x + y) % 3 != 0);
                }
        }

        /// <summary>
        /// Generates the parcels using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private static void GenerateParcels(FarmWorld w)
        {
            w.Parcels.Clear();
            float scale = w.Width / 96f;
            if (w.Mode == FarmMode.Custom)
            {
                for (int i = 0; i < 6; i++)
                {
                    int x = 12 + (i % 3) * (w.Width / 4) + (i / 3) * 2;
                    int y = 12 + (i / 3) * (w.Height / 3);
                    int pw = Math.Max(8, w.Width / 5), ph = Math.Max(7, w.Height / 5);
                    AddParcel(w, i + 1, "Custom Field " + (i + 1), x, y, pw, ph, i < 2 ? PlotOwner.Player : PlotOwner.Unclaimed, 16000 + i * 4500, 0.74f - i * 0.035f + (i == 0 ? 0.03f : 0f));
                }
                return;
            }
            AddParcel(w, 1, "Home Field", 28, 12, 13, 11, PlotOwner.Player, 18000, 0.78f);
            AddParcel(w, 2, "South Paddock", 42, 34, 14, 11, PlotOwner.Player, 15000, 0.69f);
            AddParcel(w, 3, "North Meadow", 44, 10, 14, 12, PlotOwner.Unclaimed, 24000, 0.72f);
            AddParcel(w, 4, "Riverbend", 62, 18, 13, 12, PlotOwner.Unclaimed, 31000, 0.81f);
            AddParcel(w, 5, "East Prairie", 64, 36, 15, 11, PlotOwner.Unclaimed, 35000, 0.75f);
            AddParcel(w, 6, "Valley Bottom", 10, 42, 12, 9, PlotOwner.Unclaimed, 16000, 0.68f);
            AddParcel(w, 7, "Forest Edge", 10, 10, 10, 9, PlotOwner.Unclaimed, 12500, 0.62f);
            AddParcel(w, 8, "Hilltop Reserve", 78, 8, 12, 13, PlotOwner.Locked, 48000, 0.86f);
        }

        /// <summary>
        /// Adds the parcel using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="pw">The pw</param>
        /// <param name="ph">The ph</param>
        /// <param name="owner">The owner</param>
        /// <param name="price">The price</param>
        /// <param name="quality">The quality</param>
        private static void AddParcel(FarmWorld w, int id, string name, int x, int y, int pw, int ph, PlotOwner owner, float price, float quality)
        {
            w.Parcels.Add(new Parcel
            {
                Id = id, Name = name, X = x, Y = y, Width = pw, Height = ph, Owner = owner, Surface = (pw * ph) / 130f,
                PurchasePrice = price, LeasePerDay = price * 0.0055f, TaxPerYear = price * 0.022f, SoilQuality = quality,
                Moisture = 0.58f, Nitrogen = 0.58f, Phosphorus = 0.52f, Potassium = 0.56f, OrganicMatter = 0.56f, Compaction = 0.16f,
                Acidity = 6.5f + (id % 3 - 1) * 0.15f, Stage = CropStage.Unprepared, LandType = name.Contains("Paddock") ? LandType.Pasture : LandType.Farmland
            });
            if (id > w.NextParcelId) w.NextParcelId = id + 1;
        }

        /// <summary>
        /// Setup the starting buildings using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private static void SetupStartingBuildings(FarmWorld w)
        {
            w.Buildings.Clear();
            BuildingSystem.AddExistingBuilding(w, BuildingType.Farmhouse, 18f, 22f);
            BuildingSystem.AddExistingBuilding(w, BuildingType.Garage, 18f, 27f);
            BuildingSystem.AddExistingBuilding(w, BuildingType.Barn, 14f, 27f);
            BuildingSystem.AddExistingBuilding(w, BuildingType.Silo, 21f, 18f);
            BuildingSystem.AddExistingBuilding(w, BuildingType.Workshop, 8f, 26f);
            BuildingInstance fuel = BuildingSystem.AddExistingBuilding(w, BuildingType.FuelTank, 27f, 27f);
            fuel.Storage.CapacityKg = 14000f;
            BuildingSystem.AddExistingBuilding(w, BuildingType.WaterTank, 11f, 18f);
            BuildingInstance cold = BuildingSystem.AddExistingBuilding(w, BuildingType.ColdRoom, 15f, 31f);
            cold.Storage.CapacityKg = 3500f; cold.Storage.Refrigerated = true;
        }

        /// <summary>
        /// Setup the starting fleet using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private static void SetupStartingFleet(FarmWorld w)
        {
            w.Vehicles.Clear(); w.Implements.Clear();
            string tractorId = w.Mode == FarmMode.Challenge && w.Options.ChallengeId == "limited_machinery" ? "tractor_compact" : "tractor_utility";
            VehicleInstance tractor = AddVehicle(w, tractorId, 25.5f, 24.5f);
            AddImplement(w, "plow", 23.5f, 25f);
            AddImplement(w, "cultivator", 23.5f, 26f);
            AddImplement(w, "seed_drill", 21f, 25f);
            AddImplement(w, "spreader", 21f, 26f);
            AddImplement(w, "sprayer", 19f, 25f);
            AddImplement(w, "trailer", 19f, 26.5f);
            w.SelectedVehicleId = tractor.Id; w.SelectedParcelId = w.Parcels.Count > 0 ? w.Parcels[0].Id : -1;
        }

        /// <summary>
        /// Adds the vehicle using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="defId">The def id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The </returns>
        private static VehicleInstance AddVehicle(FarmWorld w, string defId, float x, float y)
        {
            VehicleDef def = VehicleCatalog.Get(defId);
            if (def == null) return null;
            VehicleInstance v = new VehicleInstance { Id = w.NextId(), DefId = def.Id, Name = def.Name, Category = def.Category, X = x, Y = y, Angle = 0f, Fuel = def.FuelCapacity * 0.8f, FuelCapacity = def.FuelCapacity, Engine = 1f, Transmission = 1f, Tyres = 1f, Hydraulic = 1f, Electrical = 1f };
            v.Cargo.CapacityKg = def.CargoCapacityKg; v.Cargo.Name = def.Name + " Cargo";
            w.Vehicles.Add(v); return v;
        }

        /// <summary>
        /// Adds the implement using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="defId">The def id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The im</returns>
        private static ImplementInstance AddImplement(FarmWorld w, string defId, float x, float y)
        {
            ImplementInstance im = new ImplementInstance { Id = w.NextId(), DefId = defId, X = x, Y = y, Condition = 1f };
            w.Implements.Add(im); return im;
        }

        /// <summary>
        /// Setup the starting inventory using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private static void SetupStartingInventory(FarmWorld w)
        {
            w.Emit(FarmEventType.Menu, "Starting inventory loaded.");
            Dictionary<string, double> starter = new Dictionary<string, double>(StringComparer.Ordinal)
            {
                ["seed_wheat"] = 180, ["seed_barley"] = 80, ["seed_corn"] = 90, ["seed_potato"] = 80,
                ["fertilizer_mineral"] = 260, ["fertilizer_organic"] = 120, ["pesticide"] = 120, ["herbicide"] = 70, ["fungicide"] = 40,
                ["hay"] = 260, ["animal_feed"] = 80, ["wheat"] = 60, ["wood"] = 40
            };
            foreach (KeyValuePair<string, double> kv in starter) StorageHelper.AddToFarm(w, kv.Key, kv.Value);
            w.ProductQuality["wheat"] = 0.82; w.ProductQuality["hay"] = 0.8;
        }

        /// <summary>
        /// Applies the mode setup using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private static void ApplyModeSetup(FarmWorld w)
        {
            switch (w.Mode)
            {
                case FarmMode.Sandbox:
                    w.Money = 500000; w.StartingMoney = w.Money; w.FarmLevel = 6;
                    foreach (Parcel p in w.Parcels) if (p.Owner != PlotOwner.Player) { p.Owner = PlotOwner.Player; }
                    break;
                case FarmMode.Challenge:
                    w.Money = 30000; w.StartingMoney = w.Money;
                    if (w.Options.ChallengeId == "limited_machinery")
                    {
                        // Enforce the one-tractor rule immediately: convert the starter tractor to a compact model and remove any extra tractors.
                        VehicleDef compact = VehicleCatalog.Get("tractor_compact");
                        VehicleInstance starter = w.Vehicles.FirstOrDefault(v => v.Category == VehicleCategory.Tractor);
                        if (starter == null) { starter = AddVehicle(w, compact.Id, 25.5f, 24.5f); }
                        else
                        {
                            starter.DefId = compact.Id; starter.Name = compact.Name; starter.FuelCapacity = compact.FuelCapacity; starter.Fuel = compact.FuelCapacity * 0.8f;
                            starter.Cargo.CapacityKg = compact.CargoCapacityKg;
                        }
                        foreach (VehicleInstance v in w.Vehicles.Where(v => v.Category == VehicleCategory.Tractor && v.Id != starter.Id).ToList()) w.Vehicles.Remove(v);
                        w.SelectedVehicleId = starter.Id;
                        w.Money = 45000; w.StartingMoney = w.Money;
                    }
                    else if (w.Options.ChallengeId == "organic")
                    {
                        foreach (string chem in new[] { "fertilizer_mineral", "fertilizer_nitrogen", "fertilizer_phosphorus", "fertilizer_potassium", "fertilizer_liquid", "pesticide", "herbicide", "fungicide" })
                            StorageHelper.TakeFromFarm(w, chem, 9999);
                        StorageHelper.AddToFarm(w, "fertilizer_organic", 500);
                        w.OrganicScore = 0.72; w.OrganicCertified = true;
                    }
                    else if (w.Options.ChallengeId == "drought_year") w.WaterReserve = 8000;
                    w.Emit(FarmEventType.Menu, "Challenge: " + w.Options.ChallengeId);
                    break;
                case FarmMode.Custom:
                    w.Money = w.Options.StartingMoney; w.StartingMoney = w.Money;
                    if (w.Options.StartingCrops != null && w.Options.StartingCrops.Count > 0 && !string.IsNullOrEmpty(w.Options.StartingCrops[0]))
                        w.SelectedCropId = CropCatalog.Get(w.Options.StartingCrops[0]) != null ? w.Options.StartingCrops[0] : "wheat";
                    break;
                case FarmMode.Realistic:
                    w.Money = 28000; w.StartingMoney = w.Money; w.Options.StartingMoney = w.Money; w.LoanRate = 0.075;
                    w.Options.RealisticRules = true; w.Options.Difficulty = 1.25f;
                    break;
                default:
                    w.Money = w.Options.StartingMoney; w.StartingMoney = w.Money; break;
            }
            w.SelectedCropId = CropCatalog.Get(w.SelectedCropId) != null ? w.SelectedCropId : "wheat";
            w.SelectedSeedProductId = "seed_" + w.SelectedCropId;
        }

        /// <summary>
        /// Pauses this instance
        /// </summary>
        public void Pause() { if (World != null) World.Paused = true; }
        /// <summary>
        /// Resumes this instance
        /// </summary>
        public void Resume() { if (World != null) World.Paused = false; }
        /// <summary>
        /// Toggles the pause
        /// </summary>
        public void TogglePause() { if (World != null) World.Paused = !World.Paused; }

        /// <summary>
        /// Updates the delta seconds
        /// </summary>
        /// <param name="deltaSeconds">The delta seconds</param>
        public void Update(float deltaSeconds)
        {
            if (World == null || World.Paused) return;
            if (float.IsNaN(deltaSeconds) || deltaSeconds <= 0f) return;
            float dt = Math.Min(0.25f, deltaSeconds);
            RealTime += dt;
            World.PlaytimeHours += dt / 3600f;
            double minutes = dt * Math.Max(0.25f, Options.TimeMinutesPerSecond) * Settings.TimeScale;
            double hours = minutes / 60.0;
            if (hours > 0) AdvanceHours(hours);
        }

        /// <summary>
        /// Advances the hours using the specified hours
        /// </summary>
        /// <param name="hours">The hours</param>
        public void AdvanceHours(double hours)
        {
            if (World == null || hours <= 0) return;
            double remaining = hours;
            int guard = 0;
            while (remaining > 0.00001 && guard++ < 500000)
            {
                double step = Math.Min(remaining, 1.0);
                int dayBefore = World.Time.Day;
                TimeWeatherSystem.AdvanceHours(World, step);
                World.SimulationHours += (float)step;
                CropSystem.UpdateHourly(World, step);
                AnimalSystem.UpdateHourly(World, step);
                BuildingSystem.UpdateHourly(World, step);
                ProductionSystem.UpdateHourly(World, step);
                WorkerSystem.UpdateHourly(World, step);
                remaining -= step;
                int dayAfter = World.Time.Day;
                if (dayAfter != dayBefore)
                {
                    for (int d = dayBefore + 1; d <= dayAfter; d++) ProcessNewDay(d);
                }
            }
            if (World.Mode == FarmMode.Challenge)
            {
                EconomySystem.EvaluateChallenge(World, out bool won, out bool failed, out string reason);
                if (won) World.ChallengeWon = true;
                if (failed) { World.ChallengeFailed = true; World.ChallengeFailure = reason; }
            }
        }

        /// <summary>
        /// Processes the new day using the specified day
        /// </summary>
        /// <param name="day">The day</param>
        private void ProcessNewDay(int day)
        {
            World.LastProcessedDay = day;
            TimeWeatherSystem.UpdateDailyWeather(World, day);
            AnimalSystem.UpdateDaily(World);
            EconomySystem.UpdateDaily(World);
            if (World.Animals.Count > 0)
            {
                if (World.Mode == FarmMode.Sandbox || World.Mode == FarmMode.Career || World.Mode == FarmMode.Custom)
                {
                    // Automatic morning watering from reserve is handled hourly; no paid auto-feed to preserve player agency.
                }
            }
            if (World.Mode == FarmMode.Sandbox) World.Money = Math.Max(World.Money, 250000);
            World.ProgressLevelCheck();
            UpdateOrganicScore();
        }

        /// <summary>
        /// Updates the organic score
        /// </summary>
        private void UpdateOrganicScore()
        {
            if (World.Parcels.Count == 0) return;
            float sum = 0; int owned = 0;
            foreach (Parcel p in World.Parcels) if (CropSystem.IsOwned(p)) { sum += p.Organic ? 1f : Math.Max(0f, 1f - p.ChemicalLoad * 2.4f - p.Contamination * 2f); owned++; }
            if (owned == 0) return;
            float target = FarmMath.Clamp01(sum / owned);
            World.OrganicScore = FarmMath.Clamp01((float)(World.OrganicScore * 0.94 + target * 0.06));
            if (World.Mode == FarmMode.Challenge && World.Options.ChallengeId == "organic") World.OrganicCertified = World.OrganicScore >= 0.65f;
            else if (World.OrganicScore >= 0.8f && World.Mode != FarmMode.Realistic) World.OrganicCertified = true;
        }

        /// <summary>
        /// Advances the days using the specified days
        /// </summary>
        /// <param name="days">The days</param>
        public void AdvanceDays(int days) { if (days > 0) AdvanceHours(days * 24.0); }

        /// <summary>
        /// Drives the selected using the specified throttle
        /// </summary>
        /// <param name="throttle">The throttle</param>
        /// <param name="steer">The steer</param>
        /// <param name="deltaSeconds">The delta seconds</param>
        public void DriveSelected(float throttle, float steer, float deltaSeconds)
        {
            if (World == null || World.Paused || deltaSeconds <= 0f) return;
            VehicleInstance v = World.GetVehicle(World.SelectedVehicleId);
            if (v == null) return;
            float dt = Math.Min(0.1f, deltaSeconds);
            double gameHours = dt * Math.Max(0.25f, Options.TimeMinutesPerSecond) * Settings.TimeScale / 60.0;
            VehicleSystem.UpdateVehicle(World, v, dt, gameHours, throttle, steer);
            VehicleSystem.UpdateFieldWork(World, v, dt, out string msg);
            if (!string.IsNullOrEmpty(msg)) LastMessage = msg;
        }

        /// <summary>
        /// Applies the field work tick using the specified delta seconds
        /// </summary>
        /// <param name="deltaSeconds">The delta seconds</param>
        /// <param name="message">The message</param>
        public void ApplyFieldWorkTick(float deltaSeconds, out string message)
        {
            message = string.Empty;
            if (World == null) return;
            VehicleInstance v = World.GetVehicle(World.SelectedVehicleId);
            if (v == null) return;
            VehicleSystem.UpdateFieldWork(World, v, deltaSeconds, out message);
            if (!string.IsNullOrEmpty(message)) LastMessage = message;
        }

        /// <summary>
        /// Drains the events
        /// </summary>
        /// <returns>The list</returns>
        public List<FarmEvent> DrainEvents()
        {
            List<FarmEvent> list = new List<FarmEvent>();
            if (World == null) return list;
            for (int i = 0; i < World.Events.Count; i++) if (World.Events[i].Type != FarmEventType.Menu) list.Add(World.Events[i]);
            World.Events.Clear();
            return list;
        }

        /// <summary>
        /// Saves the slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public bool Save(int slot, out string error)
        {
            if (World == null) { error = "No world."; return false; }
            return FarmSaveSystem.SaveWorld(FarmSaveSystem.GetDefaultDirectory(), slot, World, out error);
        }
    }
}
