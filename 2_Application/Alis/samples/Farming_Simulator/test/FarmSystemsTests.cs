using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using Alis.Sample.FarmingSimulator;
using Xunit;

namespace Alis.Sample.FarmingSimulator.Tests
{
    /// <summary>
    /// The farm systems tests class
    /// </summary>
    public sealed class FarmSystemsTests
    {
        /// <summary>
        /// News the career using the specified disable weather
        /// </summary>
        /// <param name="disableWeather">The disable weather</param>
        /// <param name="mode">The mode</param>
        /// <param name="challengeId">The challenge id</param>
        /// <returns>The </returns>
        private static FarmGame NewCareer(bool disableWeather = false, FarmMode mode = FarmMode.Career, string challengeId = "")
        {
            FarmGame g = new FarmGame(new FarmSettings());
            FarmOptions opt = new FarmOptions { Mode = mode, ChallengeId = challengeId, WeatherEnabled = !disableWeather };
            g.NewGame(opt);
            if (disableWeather) CalmWeather(g.World);
            return g;
        }

        /// <summary>
        /// Calms the weather using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private static void CalmWeather(FarmWorld w)
        {
            w.Options.WeatherEnabled = false;
            w.Weather.Current = WeatherKind.Clear; w.Weather.Rain = 0; w.Weather.Wind = 1; w.Weather.Drought = 0; w.Weather.HailDamage = 0; w.Weather.FrostRisk = 0; w.Weather.TemperatureC = 18f;
        }

        /// <summary>
        /// Firsts the owned using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The parcel</returns>
        private static Parcel FirstOwned(FarmWorld w) => w.Parcels.First(p => p.Owner == PlotOwner.Player);
        /// <summary>
        /// Seconds the owned using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The parcel</returns>
        private static Parcel SecondOwned(FarmWorld w) => w.Parcels.Where(p => p.Owner == PlotOwner.Player).Skip(1).First();

        /// <summary>
        /// Prepares the seedbed using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        private static void PrepareSeedbed(FarmWorld w, Parcel p)
        {
            Assert.True(CropSystem.ApplyLandOperation(w, p, ToolOperation.Plow, out _));
            Assert.True(CropSystem.ApplyLandOperation(w, p, ToolOperation.Cultivate, out _));
        }

        /// <summary>
        /// Tests that catalogs are complete and consistent
        /// </summary>
        [Fact]
        public void Catalogs_AreCompleteAndConsistent()
        {
            Assert.Equal(15, CropCatalog.All.Length);
            Assert.Equal(15, CropCatalog.All.Select(c => c.Id).Distinct().Count());
            Assert.Contains(CropCatalog.All, c => c.Id == "wheat");
            Assert.Contains(CropCatalog.All, c => c.Id == "barley");
            Assert.Contains(CropCatalog.All, c => c.Id == "corn");
            Assert.Contains(CropCatalog.All, c => c.Id == "sunflower");
            Assert.Contains(CropCatalog.All, c => c.Id == "soybean");
            Assert.Contains(CropCatalog.All, c => c.Id == "potato");
            Assert.Contains(CropCatalog.All, c => c.Id == "sugar_beet");
            Assert.Contains(CropCatalog.All, c => c.Id == "rice");
            Assert.Contains(CropCatalog.All, c => c.Id == "cotton");
            Assert.Contains(CropCatalog.All, c => c.Id == "oats");
            Assert.Contains(CropCatalog.All, c => c.Id == "tomato");
            Assert.Contains(CropCatalog.All, c => c.Id == "lettuce");
            Assert.Contains(CropCatalog.All, c => c.Id == "carrot");
            Assert.Contains(CropCatalog.All, c => c.Id == "strawberry");
            Assert.Contains(CropCatalog.All, c => c.Id == "grape");
            foreach (CropDef c in CropCatalog.All) Assert.True(c.GrowthHours > 0 && c.BaseYield > 0 && c.Seasons.Length >= 2);

            Assert.Equal(6, AnimalCatalog.All.Length);
            foreach (AnimalSpecies s in Enum.GetValues(typeof(AnimalSpecies))) Assert.NotNull(AnimalCatalog.Get(s));
            Assert.Equal(5, VehicleCatalog.All.Count(v => v.Category == VehicleCategory.Tractor));
            Assert.Equal(5, VehicleCatalog.All.Count(v => v.Category == VehicleCategory.Harvester));
            Assert.True(VehicleCatalog.All.Any(v => v.Category == VehicleCategory.Truck));
            Assert.True(ImplementCatalog.All.Length >= 19);
            Assert.Equal(7, BuyerCatalog.All.Length);
            Assert.Equal(6, ChallengeCatalog.All.Length);
            Assert.Equal(9, RecipeCatalog.All.Length);
            foreach (RecipeDef r in RecipeCatalog.All)
            {
                Assert.True(r.Inputs.Count > 0 && r.Outputs.Count > 0);
                foreach (string id in r.Inputs.Keys.Concat(r.Outputs.Keys)) Assert.True(ProductCatalog.Exists(id), "Missing product " + id + " for recipe " + r.Id);
            }
            Assert.True(BuildingCatalog.All.Length >= 22);
            Assert.Contains(BuildingCatalog.All, b => b.Type == BuildingType.Mill);
            Assert.Contains(BuildingCatalog.All, b => b.Type == BuildingType.Winery);
            Assert.Contains(BuildingCatalog.All, b => b.Type == BuildingType.ColdRoom);
            Assert.All(CropCatalog.All, c => Assert.True(ProductCatalog.Exists("seed_" + c.Id)));
        }

        /// <summary>
        /// Tests that assets embedded archive contains all generated categories
        /// </summary>
        [Fact]
        public void Assets_EmbeddedArchiveContainsAllGeneratedCategories()
        {
            Assembly asm = typeof(FarmWorld).Assembly;
            string[] names = asm.GetManifestResourceNames();
            string zipName = names.FirstOrDefault(n => n.EndsWith("assets.zip", StringComparison.OrdinalIgnoreCase));
            Assert.NotNull(zipName);
            using Stream s = asm.GetManifestResourceStream(zipName);
            Assert.NotNull(s);
            using ZipArchive zip = new ZipArchive(s, ZipArchiveMode.Read);
            List<string> entries = zip.Entries.Select(e => e.FullName.Replace('\\', '/')).ToList();
            Assert.True(entries.Count >= 180, "Expected the full generated asset pack, got " + entries.Count);
            foreach (CropDef c in CropCatalog.All) for (int i = 0; i < 5; i++) Assert.Contains(entries, e => e.EndsWith("Crops/" + c.Id + "_" + i + ".bmp"));
            foreach (AnimalDef a in AnimalCatalog.All) for (int i = 0; i < 2; i++) Assert.Contains(entries, e => e.EndsWith("Animals/" + a.Id + "_" + i + ".bmp"));
            Assert.Contains(entries, e => e.EndsWith("Audio/music_farm.wav"));
            Assert.Contains(entries, e => e.EndsWith("Backgrounds/bg_menu.bmp"));
            Assert.Contains(entries, e => e.EndsWith("app.bmp"));
        }

        /// <summary>
        /// Tests that new game initializes complete farm
        /// </summary>
        [Fact]
        public void NewGame_InitializesCompleteFarm()
        {
            FarmGame g = NewCareer();
            FarmWorld w = g.World;
            Assert.NotNull(w);
            Assert.Equal(2, w.Parcels.Count(p => p.Owner == PlotOwner.Player));
            Assert.True(w.Buildings.Count >= 8);
            Assert.True(w.Vehicles.Count >= 1);
            Assert.True(w.Implements.Count >= 6);
            Assert.True(w.Money > 0);
            Assert.Equal(Season.Spring, w.Time.Season);
            Assert.Equal(1, w.Time.Day);
            Assert.Equal(6, w.Time.Hour);
            Assert.NotNull(w.FarmStorage);
            Assert.True(w.FarmStorage.UsedKg > 0);
            Assert.True(w.FuelReserve > 0 && w.WaterReserve > 0);
            Assert.Equal(3, w.Contracts.Count);
            Assert.True(w.Missions.Count > 0);
            Assert.Equal(7, w.Workers.Count);
            Assert.True(w.RoadTiles.Length == w.Width * w.Height);
            Assert.True(w.WaterTiles.Any(x => x));
            Assert.Equal(0.8f, w.Vehicles[0].Fuel / w.Vehicles[0].FuelCapacity, 2);
            Assert.True(w.NetWorth() > 0);
        }

        /// <summary>
        /// Tests that land purchase transfers ownership charges money and supports lease and sale
        /// </summary>
        [Fact]
        public void LandPurchase_TransfersOwnershipChargesMoneyAndSupportsLeaseAndSale()
        {
            FarmGame g = NewCareer();
            FarmWorld w = g.World;
            Parcel p = w.Parcels.First(x => x.Owner == PlotOwner.Unclaimed);
            double before = w.Money;
            double price = p.PurchasePrice;
            Assert.True(EconomySystem.BuyParcel(w, p.Id, out string msg));
            Assert.Equal(PlotOwner.Player, p.Owner);
            Assert.Equal(before - price, w.Money, 2);
            Assert.Contains(w.Ledger, e => e.Category == "Land" && e.Amount < 0);
            Assert.False(EconomySystem.BuyParcel(w, p.Id, out _));

            Parcel q = w.Parcels.First(x => x.Owner == PlotOwner.Unclaimed);
            Assert.True(EconomySystem.LeaseParcel(w, q.Id, out _));
            Assert.Equal(PlotOwner.Leased, q.Owner);
            Assert.False(EconomySystem.LeaseParcel(w, q.Id, out _));

            double cash = w.Money;
            Assert.True(EconomySystem.SellParcel(w, p.Id, out _));
            Assert.Equal(PlotOwner.Unclaimed, p.Owner);
            Assert.True(w.Money > cash);

            Parcel locked = w.Parcels.First(x => x.Owner == PlotOwner.Locked);
            Assert.False(EconomySystem.BuyParcel(w, locked.Id, out _));
        }

        /// <summary>
        /// Tests that crop cycle plough cultivate seed grow and hand harvest
        /// </summary>
        [Fact]
        public void CropCycle_PloughCultivateSeedGrowAndHandHarvest()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            w.Money = 5000;
            Parcel p = FirstOwned(w);
            PrepareSeedbed(w, p);
            Assert.Equal(CropStage.Cultivated, p.Stage);
            StorageHelper.AddToFarm(w, "seed_lettuce", 100);
            Assert.True(CropSystem.CanSeed(w, p, CropCatalog.Get("lettuce"), out _));
            double used = CropSystem.Seed(w, p, "lettuce", 1000, out string msg, true);
            Assert.True(used > 0, msg);
            Assert.Equal(CropStage.Seeded, p.Stage);
            Assert.Equal("lettuce", p.CropId);
            g.AdvanceHours(120);
            Assert.True(p.ReadyToHarvest, "Expected ready harvest, stage was " + p.Stage + " at " + p.GrowthHours + "h");
            double lettuceBefore = StorageHelper.TotalAmount(w, "lettuce");
            float yield = CropSystem.HarvestManually(w, p, out float quality, out string hmsg);
            Assert.True(yield > 0, hmsg);
            Assert.True(quality > 0.3f && quality <= 1f);
            Assert.Equal(CropStage.Harvested, p.Stage);
            Assert.Equal(string.Empty, p.CropId);
            Assert.Contains("lettuce", p.RotationHistory);
        }

        /// <summary>
        /// Tests that seed consumption deducts stored seed and rejects shortage
        /// </summary>
        [Fact]
        public void SeedConsumption_DeductsStoredSeedAndRejectsShortage()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            Parcel p = FirstOwned(w);
            PrepareSeedbed(w, p);
            CropDef crop = CropCatalog.Get("wheat");
            double required = CropSystem.RequiredSeedKg(p, crop);
            double before = StorageHelper.TotalAmount(w, "seed_wheat");
            Assert.True(before > required);
            double used = CropSystem.Seed(w, p, "wheat", required + 50, out string msg, true);
            Assert.Equal(required, used, 3);
            Assert.Equal(before - required, StorageHelper.TotalAmount(w, "seed_wheat"), 3);
            Assert.Equal(CropStage.Seeded, p.Stage);

            Parcel q = SecondOwned(w);
            PrepareSeedbed(w, q);
            double all = StorageHelper.TakeFromFarm(w, "seed_wheat", 99999);
            Assert.True(all >= 0);
            Assert.Equal(0, StorageHelper.TotalAmount(w, "seed_wheat"), 3);
            double failed = CropSystem.Seed(w, q, "wheat", 1000, out string fmsg, true);
            Assert.Equal(0, failed);
            Assert.NotEqual(CropStage.Seeded, q.Stage);
            Assert.Contains("Insufficient", fmsg);
        }

        /// <summary>
        /// Tests that soil changes operations fertilizer and overuse
        /// </summary>
        [Fact]
        public void SoilChanges_OperationsFertilizerAndOveruse()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            Parcel p = FirstOwned(w);
            p.Weeds = 0.8f; p.Compaction = 0.7f; p.Nitrogen = 0.3f; p.OrganicMatter = 0.55f;
            float weedsBefore = p.Weeds, compactionBefore = p.Compaction;
            Assert.True(CropSystem.ApplyLandOperation(w, p, ToolOperation.Plow, out _));
            Assert.True(p.Weeds < weedsBefore);
            Assert.True(p.Compaction >= compactionBefore);
            Assert.True(CropSystem.ApplyLandOperation(w, p, ToolOperation.Subsoil, out _));
            Assert.True(p.Subsoiled);
            Assert.True(p.Compaction < compactionBefore);
            Assert.True(CropSystem.ApplyLandOperation(w, p, ToolOperation.Cultivate, out _));
            Assert.True(CropSystem.Seed(w, p, "wheat", 1000, out _, false) > 0);
            float nBefore = p.Nitrogen, organicBefore = p.OrganicMatter, contaminationBefore = p.Contamination;
            Assert.True(CropSystem.ApplyFertilizer(w, p, "fertilizer_organic", 8, out _));
            Assert.True(p.Nitrogen > nBefore);
            Assert.True(p.OrganicMatter > organicBefore);
            Assert.True(p.Organic);
            float chemBefore = p.ChemicalLoad, dmgBefore = p.GrowthDamage;
            Assert.True(CropSystem.ApplyFertilizer(w, p, "fertilizer_mineral", 500, out string msg));
            Assert.True(p.ChemicalLoad > chemBefore);
            Assert.True(p.GrowthDamage > dmgBefore);
            Assert.True(p.Contamination > contaminationBefore);
            Assert.False(p.Organic);
            Assert.Contains("over-fertilization", msg);
            Assert.False(CropSystem.ApplyFertilizer(w, p, "wheat", 10, out _));
        }

        /// <summary>
        /// Tests that weather system updates daily forecast and moisture effects
        /// </summary>
        [Fact]
        public void Weather_SystemUpdatesDailyForecastAndMoistureEffects()
        {
            FarmGame g = NewCareer(false);
            FarmWorld w = g.World;
            Assert.Equal(w.Time.Day, w.Weather.LastUpdatedDay);
            Assert.Equal(w.Weather.ForecastDays, w.Weather.Forecast.Count);
            g.AdvanceDays(1);
            Assert.Equal(2, w.Time.Day);
            Assert.Equal(2, w.Weather.LastUpdatedDay);
            Assert.Equal(w.Weather.ForecastDays, w.Weather.Forecast.Count);
            Assert.True(w.Weather.TemperatureC > -30f && w.Weather.TemperatureC < 55f);
            Parcel p = FirstOwned(w);
            p.Moisture = 0.4f; w.Weather.Current = WeatherKind.Rain; w.Weather.Rain = 30f; w.Weather.Drought = 0f;
            CropSystem.UpdateHourly(w, 2);
            float afterRain = p.Moisture;
            Assert.True(afterRain > 0.4f);
            p.Moisture = 0.8f; w.Weather.Current = WeatherKind.Drought; w.Weather.Rain = 0f; w.Weather.Drought = 1f;
            CropSystem.UpdateHourly(w, 10);
            Assert.True(p.Moisture < 0.8f);
            Assert.Equal("Drought", TimeWeatherSystem.WeatherNames[(int)WeatherKind.Drought]);
            Assert.True(TimeWeatherSystem.IsFieldWorkBlocked(w, p) == false);
            p.ExcessWater = 0.9f;
            Assert.True(TimeWeatherSystem.IsFieldWorkBlocked(w, p));
        }

        /// <summary>
        /// Tests that seasons and time roll through four seasons and years
        /// </summary>
        [Fact]
        public void SeasonsAndTime_RollThroughFourSeasonsAndYears()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            Assert.Equal(Season.Spring, w.Time.Season);
            g.AdvanceDays(84);
            Assert.Equal(Season.Summer, w.Time.Season);
            g.AdvanceDays(84);
            Assert.Equal(Season.Autumn, w.Time.Season);
            g.AdvanceDays(84);
            Assert.Equal(Season.Winter, w.Time.Season);
            g.AdvanceDays(84);
            Assert.Equal(Season.Spring, w.Time.Season);
            Assert.Equal(2, w.Time.Year);
            Assert.True(TimeWeatherSystem.SeasonBaseTemp(Season.Summer) > TimeWeatherSystem.SeasonBaseTemp(Season.Winter));
            Assert.Equal(337, w.Time.Day);
        }

        /// <summary>
        /// Tests that machinery configuration power and category compatibility
        /// </summary>
        [Fact]
        public void MachineryConfiguration_PowerAndCategoryCompatibility()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            VehicleInstance utility = w.Vehicles.First(v => v.Category == VehicleCategory.Tractor);
            ImplementInstance plow = w.Implements.First(i => i.DefId == "plow");
            VehicleDef compactDef = VehicleCatalog.Get("tractor_compact");
            Assert.True(compactDef.PowerHp < ImplementCatalog.Get("plow").RequiredPower);
            w.Money = 300000;
            Assert.True(EconomySystem.BuyVehicle(w, "tractor_compact", out VehicleInstance small, out _));
            Assert.False(VehicleSystem.CanAttach(w, small, plow, out string reason));
            Assert.Contains("power", reason.ToLowerInvariant());
            Assert.True(EconomySystem.BuyVehicle(w, "harvester_grain", out VehicleInstance hv, out _));
            Assert.False(VehicleSystem.CanAttach(w, hv, plow, out _));
            Assert.True(EconomySystem.BuyVehicle(w, "truck", out VehicleInstance truck, out _));
            Assert.False(VehicleSystem.CanAttach(w, truck, plow, out _));
            ImplementInstance trailer = w.Implements.First(i => i.DefId == "trailer");
            Assert.True(VehicleSystem.CanAttach(w, truck, trailer, out _));
            // Existing utility tractor can attach the plow and detach cleanly.
            Assert.True(VehicleSystem.CanAttach(w, utility, plow, out _));
            Assert.True(VehicleSystem.Attach(w, utility, plow, out _));
            Assert.Equal(utility.Id, plow.AttachedVehicleId);
            Assert.Equal(plow.Id, utility.AttachedImplementId);
            Assert.True(VehicleSystem.Detach(w, utility, out _));
            Assert.Equal(-1, plow.AttachedVehicleId);
            Assert.Equal(-1, utility.AttachedImplementId);
            Assert.Equal(5, VehicleCatalog.All.Count(v => v.Category == VehicleCategory.Tractor));
            Assert.Equal(5, VehicleCatalog.All.Count(v => v.Category == VehicleCategory.Harvester));
        }

        /// <summary>
        /// Tests that implement compatibility loads only accepted inputs with capacity
        /// </summary>
        [Fact]
        public void ImplementCompatibility_LoadsOnlyAcceptedInputsWithCapacity()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            ImplementInstance drill = w.Implements.First(i => i.DefId == "seed_drill");
            double seedsBefore = w.FarmStorage.Amount("seed_wheat");
            Assert.False(VehicleSystem.LoadImplement(w, drill, "fertilizer_mineral", 10, out _, true));
            Assert.True(VehicleSystem.LoadImplement(w, drill, "seed_wheat", 50, out string msg, true));
            Assert.Equal("seed_wheat", drill.LoadedProductId);
            Assert.Equal(50, drill.LoadedKg, 2);
            Assert.Equal(seedsBefore - 50, w.FarmStorage.Amount("seed_wheat"), 2);
            double loaded = drill.LoadedKg;
            Assert.True(VehicleSystem.LoadImplement(w, drill, "seed_wheat", 10000, out _, true));
            Assert.True(drill.LoadedKg <= 420.01f);
            Assert.True(drill.LoadedKg > loaded);
            Assert.False(VehicleSystem.LoadImplement(w, drill, "seed_corn", 1, out _, true));
            ImplementInstance spreader = w.Implements.First(i => i.DefId == "spreader");
            Assert.False(VehicleSystem.LoadImplement(w, spreader, "seed_wheat", 5, out _, true));
            Assert.True(VehicleSystem.LoadImplement(w, spreader, "fertilizer_mineral", 20, out _, true));
            ImplementInstance sprayer = w.Implements.First(i => i.DefId == "sprayer");
            Assert.True(VehicleSystem.LoadImplement(w, sprayer, "pesticide", 15, out _, true));
            Assert.False(VehicleSystem.LoadImplement(w, sprayer, "fertilizer_mineral", 5, out _, true));
            ImplementInstance trailer = w.Implements.First(i => i.DefId == "trailer");
            Assert.True(VehicleSystem.LoadImplement(w, trailer, "wheat", 25, out _, true));
            Assert.Equal(25, trailer.LoadedKg, 2);
        }

        /// <summary>
        /// Tests that fuel wear and maintenance consume fuel wear parts repair and refuel
        /// </summary>
        [Fact]
        public void FuelWearAndMaintenance_ConsumeFuelWearPartsRepairAndRefuel()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            VehicleInstance v = w.Vehicles.First(x => x.Category == VehicleCategory.Tractor);
            v.X = 25.5f; v.Y = 24.5f;
            float fuel0 = v.Fuel, eng0 = v.Engine, trans0 = v.Transmission, tyr0 = v.Tyres, hyd0 = v.Hydraulic, elec0 = v.Electrical;
            float x0 = v.X;
            for (int i = 0; i < 20; i++) VehicleSystem.UpdateVehicle(w, v, 0.1f, 5.0, 1f, 0.1f);
            Assert.True(v.Fuel < fuel0);
            Assert.True(v.Engine < eng0);
            Assert.True(v.Transmission < trans0);
            Assert.True(v.Tyres < tyr0);
            Assert.True(v.Hydraulic <= hyd0);
            Assert.True(v.Electrical < elec0);
            Assert.True(v.Odometer > 0f);
            Assert.True(v.Hours > 0f);
            Assert.True(v.Fuel < v.FuelCapacity);
            float fuelBeforeRefuel = v.Fuel;
            double reserveBefore = w.FuelReserve;
            Assert.True(VehicleSystem.Refuel(w, v, 5, out _));
            Assert.True(v.Fuel > fuelBeforeRefuel);
            Assert.Equal(reserveBefore - 5, w.FuelReserve, 2);
            // Dry tank stops acceleration.
            v.Fuel = 0f;
            for (int i = 0; i < 5; i++) VehicleSystem.UpdateVehicle(w, v, 0.1f, 0.1, 1f, 0f);
            Assert.True(v.Speed < 0.5f);
            float engBefore = v.Engine;
            double money = w.Money;
            Assert.True(VehicleSystem.Maintain(w, v, "engine", out string msg));
            Assert.True(v.Engine > engBefore);
            Assert.True(w.Money < money);
            Assert.Contains("engine", msg.ToLowerInvariant());
            w.Money = 10;
            Assert.False(VehicleSystem.Maintain(w, v, "full", out _));
            v.Engine = 0.1f; v.Transmission = 0.1f; v.Tyres = 0.1f; v.Hydraulic = 0.1f; v.Electrical = 0.1f; v.Damaged = true;
            w.Money = 5000;
            Assert.True(VehicleSystem.Maintain(w, v, "full", out _));
            Assert.True(v.OverallCondition > 0.3f);
            Assert.False(v.Damaged);
        }

        /// <summary>
        /// Tests that field work tractor with plough prepares parcel
        /// </summary>
        [Fact]
        public void FieldWork_TractorWithPloughPreparesParcel()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            Parcel p = FirstOwned(w);
            VehicleInstance v = w.Vehicles.First(x => x.Category == VehicleCategory.Tractor);
            ImplementInstance plow = w.Implements.First(i => i.DefId == "plow");
            Assert.True(VehicleSystem.Attach(w, v, plow, out _));
            VehicleSystem.LowerImplement(w, v, true, out _);
            VehicleSystem.SetWorking(w, v, true, out _);
            v.X = p.X + p.Width * 0.5f; v.Y = p.Y + p.Height * 0.5f; v.Speed = 3f; v.Fuel = 50f;
            for (int i = 0; i < 30 && p.Stage != CropStage.Plowed; i++) VehicleSystem.UpdateFieldWork(w, v, 0.5f, out _);
            Assert.Equal(CropStage.Plowed, p.Stage);
            Assert.True(p.Weeds <= 0.15f * 0.4f + 0.01f);
            Assert.True(plow.HoursUsed >= 0f); // hours used is tracked by worker/vehicle; condition should not increase
            Assert.True(plow.Condition <= 1f);
        }

        /// <summary>
        /// Tests that harvest coherence plant grow and harvest with compatible harvester
        /// </summary>
        [Fact]
        public void HarvestCoherence_PlantGrowAndHarvestWithCompatibleHarvester()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            Parcel p = FirstOwned(w);
            PrepareSeedbed(w, p);
            Assert.True(CropSystem.Seed(w, p, "wheat", 1000, out _, false) > 0);
            Assert.True(CropSystem.HarvesterSupports(VehicleCatalog.Get("harvester_grain"), CropCatalog.Get("wheat")));
            Assert.False(CropSystem.HarvesterSupports(VehicleCatalog.Get("harvester_corn"), CropCatalog.Get("wheat")));
            Assert.False(CropSystem.HarvesterSupports(VehicleCatalog.Get("harvester_grain"), CropCatalog.Get("corn")));
            g.AdvanceHours(140);
            Assert.True(p.ReadyToHarvest, "Wheat stage " + p.Stage + " after " + p.GrowthHours + "h");
            Assert.False(CropSystem.CanHarvestManually(p, out string manualReason));
            Assert.Contains("harvester", manualReason.ToLowerInvariant());
            w.Money = 200000;
            Assert.True(EconomySystem.BuyVehicle(w, "harvester_grain", out VehicleInstance hv, out _));
            hv.X = p.X + p.Width * 0.5f; hv.Y = p.Y + p.Height * 0.5f; hv.Speed = 4f; hv.Fuel = 200f;
            for (int i = 0; i < 40 && p.Stage != CropStage.Harvested; i++) VehicleSystem.UpdateFieldWork(w, hv, 0.5f, out _);
            Assert.Equal(CropStage.Harvested, p.Stage);
            double stored = hv.Cargo.Amount("wheat");
            Assert.True(stored > 0, "Harvester should collect grain in its cargo");
            Assert.True(stored <= hv.Cargo.CapacityKg);
            Assert.True(w.TotalHarvestedUnits > 0);
            // Unloading transfers the harvested crop into farm storage and clears cargo.
            double beforeFarm = w.FarmStorage.Amount("wheat") + w.Buildings.Where(b => b.Storage != null).Sum(b => b.Storage.Amount("wheat"));
            double unloaded = VehicleSystem.UnloadVehicle(w, hv, "wheat", stored, out string umsg);
            Assert.True(unloaded > 0, umsg);
            double afterFarm = w.FarmStorage.Amount("wheat") + w.Buildings.Where(b => b.Storage != null).Sum(b => b.Storage.Amount("wheat"));
            Assert.True(afterFarm >= beforeFarm + unloaded - 0.01);
            Assert.True(hv.Cargo.Amount("wheat") < 0.01);
        }

        /// <summary>
        /// Tests that animals housing capacity welfare feeding water and cleaning
        /// </summary>
        [Fact]
        public void Animals_HousingCapacityWelfareFeedingWaterAndCleaning()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            Assert.False(AnimalSystem.CanAddAnimal(w, AnimalSpecies.Cow, out string noHouse));
            Assert.Contains("capacity", noHouse.ToLowerInvariant());
            double money = w.Money;
            Assert.False(AnimalSystem.BuyAnimal(w, AnimalSpecies.Cow, out _, out _));
            Assert.Equal(money, w.Money, 2);
            BuildingInstance stable = BuildingSystem.AddExistingBuilding(w, BuildingType.Stable, 12f, 34f);
            Assert.Equal(12, AnimalSystem.HousingCapacity(w, AnimalSpecies.Cow, out int used));
            Assert.Equal(0, used);
            w.Money = 50000;
            Assert.True(AnimalSystem.BuyAnimal(w, AnimalSpecies.Cow, out Animal cow, out _));
            Assert.NotNull(cow);
            Assert.True(cow.IsAdult);
            cow.Hunger = 0.9f; cow.Thirst = 0.9f; cow.Happiness = 0.4f; cow.Health = 0.8f;
            double hayBefore = StorageHelper.TotalAmount(w, "hay");
            Assert.True(AnimalSystem.FeedAll(w, out _));
            Assert.True(cow.Hunger < 0.9f);
            Assert.True(StorageHelper.TotalAmount(w, "hay") < hayBefore);
            double waterBefore = w.WaterReserve;
            Assert.True(AnimalSystem.WaterAll(w, out _));
            Assert.True(cow.Thirst < 0.9f);
            Assert.True(w.WaterReserve < waterBefore);
            stable.Cleanliness = 0.3f;
            double cashBefore = w.Money;
            Assert.True(AnimalSystem.CleanAll(w, out _));
            Assert.Equal(1f, stable.Cleanliness);
            Assert.True(w.Money < cashBefore);
            AnimalSystem.UpdateHourly(w, 24);
            Assert.True(cow.Hunger > 0f);
            // Capacity limit: fill the coop and reject another chicken.
            BuildingInstance coop = BuildingSystem.AddExistingBuilding(w, BuildingType.Coop, 16f, 34f);
            int cap = AnimalSystem.HousingCapacity(w, AnimalSpecies.Chicken, out _);
            Assert.Equal(40, cap);
            for (int i = 0; i < cap; i++) w.Animals.Add(AnimalSystem.CreateAnimal(w, AnimalSpecies.Chicken));
            Assert.False(AnimalSystem.CanAddAnimal(w, AnimalSpecies.Chicken, out _));
            w.Money = 5000;
            Assert.False(AnimalSystem.BuyAnimal(w, AnimalSpecies.Chicken, out _, out _));
        }

        /// <summary>
        /// Tests that animals production breeding and sale
        /// </summary>
        [Fact]
        public void Animals_ProductionBreedingAndSale()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            BuildingSystem.AddExistingBuilding(w, BuildingType.Stable, 12f, 34f);
            BuildingSystem.AddExistingBuilding(w, BuildingType.Sheepfold, 8f, 36f);
            Animal cow = AnimalSystem.CreateAnimal(w, AnimalSpecies.Cow, "Bess", true); cow.LactationHours = 240f;
            w.Animals.Add(cow);
            AnimalSystem.ProduceDaily(w);
            double milkCold = w.Buildings.Where(b => b.Storage != null && b.Storage.Refrigerated).Sum(b => b.Storage.Amount("milk"));
            Assert.True(milkCold > 0, "Milk should be stored in refrigerated storage");
            Assert.Equal(0, w.FarmStorage.Amount("milk"), 3);
            Assert.True(cow.ProducedToday);
            // Gestation and birth.
            Animal ewe = AnimalSystem.CreateAnimal(w, AnimalSpecies.Sheep, "Dolly", true);
            Animal ram = AnimalSystem.CreateAnimal(w, AnimalSpecies.Sheep, "Ramsay", false);
            w.Animals.Add(ewe); w.Animals.Add(ram);
            ewe.Pregnant = true; ewe.PregnancyHours = 1f;
            int countBefore = w.Animals.Count;
            AnimalSystem.UpdateHourly(w, 3);
            Assert.True(w.Animals.Count > countBefore, "Birth should add an offspring when housing is available");
            Assert.False(ewe.Pregnant);
            // Sale.
            double cash = w.Money;
            Assert.True(AnimalSystem.SellAnimal(w, ewe, out _));
            Assert.True(w.Money > cash);
            Assert.DoesNotContain(ewe, w.Animals);
        }

        /// <summary>
        /// Tests that building capacity construction completes and adds storage and housing
        /// </summary>
        [Fact]
        public void BuildingCapacity_ConstructionCompletesAndAddsStorageAndHousing()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            w.Money = 200000;
            // Invalid placements.
            Assert.False(BuildingSystem.ValidatePlacement(w, BuildingType.Silo, 17f, 22f, out _)); // overlaps farmhouse
            int waterIdx = Array.IndexOf(w.WaterTiles, true);
            int wxTile = waterIdx % w.Width, wyTile = waterIdx / w.Width;
            Assert.False(BuildingSystem.ValidatePlacement(w, BuildingType.Silo, wxTile, wyTile, out _));
            float bx = 34f, by = 27f;
            Assert.True(BuildingSystem.ValidatePlacement(w, BuildingType.Silo, bx, by, out string reason), reason);
            double moneyBefore = w.Money;
            Assert.True(BuildingSystem.StartConstruction(w, BuildingType.Silo, bx, by, out BuildingInstance b, out _));
            Assert.NotNull(b);
            Assert.False(b.Completed);
            Assert.Equal(moneyBefore - BuildingCatalog.Get(BuildingType.Silo).Cost, w.Money, 2);
            double freeBefore = ProductionSystem.FreeStorageKg(w);
            g.AdvanceHours(30);
            Assert.True(b.Completed);
            Assert.True(ProductionSystem.FreeStorageKg(w) >= freeBefore + BuildingCatalog.Get(BuildingType.Silo).StorageKg - 1);
            BuildingInstance stable = BuildingSystem.AddExistingBuilding(w, BuildingType.Stable, 12f, 34f);
            Assert.Equal(12, AnimalSystem.HousingCapacity(w, AnimalSpecies.Cow, out _));
            Assert.True(ProductionSystem.UpgradeBuilding(w, stable, out _));
            Assert.Equal(2, stable.Level);
            Assert.Equal(24, AnimalSystem.HousingCapacity(w, AnimalSpecies.Cow, out _));
            Assert.True(ProductionSystem.UpgradeBuilding(w, stable, out _));
            Assert.False(ProductionSystem.UpgradeBuilding(w, stable, out _));
            // Demolish blocked while animals are housed.
            w.Animals.Add(AnimalSystem.CreateAnimal(w, AnimalSpecies.Cow));
            Assert.False(BuildingSystem.Demolish(w, stable, out _));
            w.Animals.Clear();
            double cashBefore = w.Money;
            Assert.True(BuildingSystem.Demolish(w, stable, out _));
            Assert.True(w.Money > cashBefore);
            Assert.DoesNotContain(stable, w.Buildings);
        }

        /// <summary>
        /// Tests that storage capacity limits aggregates and cold chain
        /// </summary>
        [Fact]
        public void Storage_CapacityLimitsAggregatesAndColdChain()
        {
            Storage s = new Storage { CapacityKg = 100f };
            Assert.Equal(50, s.Add("wheat", 50), 2); // 50 * 0.55 kg
            Assert.True(s.FreeKg < 100f && s.FreeKg >= 0f);
            s.Contents["wheat"] = 1000; // force over capacity
            Assert.Equal(0, s.Add("wheat", 10), 2);
            double free = s.FreeKg;
            Assert.Equal(0f, free);
            s.Take("wheat", 1000);
            Assert.True(s.FreeKg > 0f);

            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            double before = StorageHelper.TotalAmount(w, "wheat");
            StorageHelper.AddToFarm(w, "wheat", 10);
            Assert.Equal(before + 10, StorageHelper.TotalAmount(w, "wheat"), 2);
            // Cold-only storage must go to refrigerated buildings, never the ambient warehouse.
            double milkBefore = w.FarmStorage.Amount("milk");
            double coldCap = w.Buildings.Where(b => b.Storage != null && b.Storage.Refrigerated).Sum(b => b.Storage.FreeKg / 1f);
            double added = StorageHelper.AddToFarm(w, "milk", coldCap / 1f + 500, true);
            Assert.True(added > 0);
            Assert.Equal(milkBefore, w.FarmStorage.Amount("milk"), 3);
            double coldMilk = w.Buildings.Where(b => b.Storage != null && b.Storage.Refrigerated).Sum(b => b.Storage.Amount("milk"));
            Assert.True(coldMilk > 0);
            Assert.False(StorageHelper.AddToFarm(w, "milk", 10, true) > 0.01);
            double taken = StorageHelper.TakeFromFarm(w, "milk", 5, true);
            Assert.Equal(5, taken, 2);
        }

        /// <summary>
        /// Tests that factories all nine chains consume real inputs and produce outputs
        /// </summary>
        [Fact]
        public void Factories_AllNineChainsConsumeRealInputsAndProduceOutputs()
        {
            Assert.Equal(9, RecipeCatalog.All.Length);
            foreach (RecipeDef recipe in RecipeCatalog.All)
            {
                FarmGame g = NewCareer(true);
                FarmWorld w = g.World;
                w.Money = 1000000;
                foreach (KeyValuePair<string, double> kv in recipe.Inputs) StorageHelper.AddToFarm(w, kv.Key, kv.Value + 1);
                BuildingInstance b = BuildingSystem.AddExistingBuilding(w, recipe.Building, 50f, 20f);
                Assert.True(ProductionSystem.HasIngredients(w, recipe));
                Dictionary<string, double> before = recipe.Inputs.Keys.ToDictionary(k => k, k => StorageHelper.TotalAmount(w, k));
                Dictionary<string, double> outBefore = recipe.Outputs.Keys.ToDictionary(k => k, k => StorageHelper.TotalAmount(w, k));
                Assert.True(ProductionSystem.CanStart(w, b, recipe, out string reason), recipe.Id + ": " + reason);
                Assert.True(ProductionSystem.StartProduction(w, b.Id, recipe.Id, out string msg), recipe.Id + ": " + msg);
                Assert.Equal(recipe.Id, b.ActiveRecipeId);
                foreach (KeyValuePair<string, double> kv in recipe.Inputs)
                    Assert.Equal(before[kv.Key] - kv.Value, StorageHelper.TotalAmount(w, kv.Key), 2);
                Assert.False(ProductionSystem.CanStart(w, b, recipe, out _));
                g.AdvanceHours(recipe.Hours + 1.5);
                foreach (KeyValuePair<string, double> kv in recipe.Outputs)
                    Assert.True(StorageHelper.TotalAmount(w, kv.Key) >= outBefore[kv.Key] + kv.Value - 0.05, recipe.Id + " did not produce " + kv.Key);
                Assert.True(b.ProducedCount > 0);
                Assert.True(w.EnergyUsed > 0);
                Assert.Contains(w.Ledger, e => e.Category == "Production" && e.Amount < 0);
            }
        }

        /// <summary>
        /// Tests that market dynamic prices buyers and trading
        /// </summary>
        [Fact]
        public void Market_DynamicPricesBuyersAndTrading()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            Assert.Equal(7, BuyerCatalog.All.Length);
            Assert.Equal(7, w.Market.BuyerReputation.Count);
            double p0 = EconomySystem.PriceFor(w, "wheat", 0.85f);
            double buyerA = EconomySystem.PriceFor(w, "wheat", 0.85f, "export");
            double buyerB = EconomySystem.PriceFor(w, "wheat", 0.85f, "food_ind");
            Assert.NotEqual(buyerA, buyerB);
            double highQuality = EconomySystem.PriceFor(w, "wheat", 0.98f, "export");
            double lowQuality = EconomySystem.PriceFor(w, "wheat", 0.4f, "export");
            Assert.True(highQuality > lowQuality);
            // Buy and sell.
            double cash = w.Money;
            Assert.True(EconomySystem.BuyInput(w, "seed_corn", 10, out string bmsg), bmsg);
            Assert.True(w.Money < cash);
            double seedBefore = StorageHelper.TotalAmount(w, "seed_corn");
            Assert.True(EconomySystem.BuyInput(w, "seed_corn", 10, out _));
            Assert.True(StorageHelper.TotalAmount(w, "seed_corn") > seedBefore);
            double wheatBefore = StorageHelper.TotalAmount(w, "wheat");
            Assert.True(wheatBefore > 5);
            double cashBefore = w.Money;
            Assert.True(EconomySystem.SellProduct(w, "wheat", 5, "export", out double revenue, out string smsg), smsg);
            Assert.True(revenue > 0);
            Assert.True(w.Money > cashBefore);
            Assert.Equal(wheatBefore - 5, StorageHelper.TotalAmount(w, "wheat"), 2);
            Assert.True(w.TotalTrades >= 1);
            Assert.False(EconomySystem.SellProduct(w, "wheat", 99999, "export", out _, out _));
            double factorBefore = w.Market.PriceFactors["wheat"]; double indexBefore = w.Market.MarketIndex;
            g.AdvanceDays(10);
            Assert.True(w.Market.PriceFactors["wheat"] != factorBefore || w.Market.MarketIndex != indexBefore);
            Assert.True(w.Market.PriceFactors.Values.All(v => v >= 0.5 && v <= 1.9));
            Assert.True(w.Market.MarketIndex >= 0.8 && w.Market.MarketIndex <= 1.3);
            Assert.NotEmpty(w.Market.News);
        }

        /// <summary>
        /// Tests that contracts accept partial deliver complete and deadline failure
        /// </summary>
        [Fact]
        public void Contracts_AcceptPartialDeliverCompleteAndDeadlineFailure()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            SupplyContract c = EconomySystem.CreateContract(w, "coop", "wheat", 40, 20);
            Assert.NotNull(c);
            Assert.Equal(ContractStatus.Offered, c.Status);
            Assert.True(EconomySystem.AcceptContract(w, c.Id, out _));
            Assert.Equal(ContractStatus.Active, c.Status);
            StorageHelper.AddToFarm(w, "wheat", 40);
            double cash = w.Money;
            Assert.True(EconomySystem.DeliverContract(w, c.Id, 15, out _));
            Assert.Equal(15, c.Delivered, 2);
            Assert.Equal(ContractStatus.Active, c.Status);
            Assert.True(w.Money > cash);
            Assert.False(EconomySystem.DeliverContract(w, c.Id, 999, out _));
            Assert.True(EconomySystem.DeliverContract(w, c.Id, 25, out string dmsg), dmsg);
            Assert.Equal(ContractStatus.Completed, c.Status);
            Assert.Equal(1, w.CompletedContracts);
            Assert.Contains("completed", dmsg.ToLowerInvariant());
            double cashAfter = w.Money;
            Assert.True(cashAfter > cash);
            // Failure path.
            SupplyContract f = EconomySystem.CreateContract(w, "distributor", "corn", 30, 3);
            Assert.True(EconomySystem.AcceptContract(w, f.Id, out _));
            g.AdvanceDays(6);
            Assert.Equal(ContractStatus.Failed, f.Status);
            Assert.Contains(w.Ledger, e => e.Category == "Penalties" && e.Amount < 0);
        }

        /// <summary>
        /// Tests that missions accept track claim rewards
        /// </summary>
        [Fact]
        public void Missions_AcceptTrackClaimRewards()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            MissionDef m = w.Missions.First(x => x.Objective == "prepared_parcels");
            double cash = w.Money; double rep = w.Reputation;
            Assert.True(EconomySystem.AcceptMission(w, m.Id, out _));
            Assert.True(m.Accepted);
            Assert.False(EconomySystem.ClaimMission(w, m.Id, out _));
            Parcel p = FirstOwned(w);
            PrepareSeedbed(w, p);
            EconomySystem.UpdateMissions(w);
            Assert.True(m.Progress >= 1);
            Assert.True(EconomySystem.ClaimMission(w, m.Id, out string msg), msg);
            Assert.True(m.Completed);
            Assert.True(w.Money > cash);
            Assert.True(w.Reputation > rep);
            Assert.Contains(w.Missions, x => x.Completed);
            Assert.False(EconomySystem.ClaimMission(w, m.Id, out _));
            // Deadline failure via daily update.
            MissionDef f = new MissionDef { Id = 99999, Title = "Expired", Objective = "harvest_units", Target = 1, Reward = 10, DeadlineDay = w.Time.Day };
            w.Missions.Add(f);
            Assert.True(EconomySystem.AcceptMission(w, f.Id, out _));
            g.AdvanceDays(1);
            Assert.True(f.Failed);
        }

        /// <summary>
        /// Tests that workers hire role checks assign and complete field job
        /// </summary>
        [Fact]
        public void Workers_HireRoleChecksAssignAndCompleteFieldJob()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            Assert.Equal(7, w.Workers.Count);
            w.Money = 100000;
            Worker op = w.Workers.First(x => x.Role == WorkerRole.TractorOperator);
            Worker admin = w.Workers.First(x => x.Role == WorkerRole.Administrator);
            Worker herder = w.Workers.First(x => x.Role == WorkerRole.Herder);
            double cash = w.Money;
            Assert.True(WorkerSystem.Hire(w, op.Id, out _));
            Assert.True(WorkerSystem.Hire(w, admin.Id, out _));
            Assert.Equal(2, w.Workers.Count(x => x.Hired));
            Assert.True(w.Money < cash);
            Parcel p = FirstOwned(w);
            VehicleInstance tractor = w.Vehicles.First(v => v.IsTractor);
            ImplementInstance plow = w.Implements.First(i => i.DefId == "plow");
            // Wrong role rejected.
            Assert.False(WorkerSystem.AssignJob(w, herder.Id, JobType.Plow, p.Id, tractor.Id, plow.Id, "wheat", "", 0, out _));
            // Tractor operator assigned and completes the job.
            Assert.True(WorkerSystem.AssignJob(w, op.Id, JobType.Plow, p.Id, tractor.Id, plow.Id, "wheat", "", 0, out string amsg), amsg);
            Assert.True(op.Busy);
            Assert.False(WorkerSystem.AssignJob(w, op.Id, JobType.Plow, p.Id, tractor.Id, plow.Id, "wheat", "", 0, out _));
            float fuelBefore = tractor.Fuel;
            g.AdvanceHours(op.JobDurationHours + 8);
            Assert.False(op.Busy);
            Assert.Equal(CropStage.Plowed, p.Stage);
            Assert.True(tractor.Fuel < fuelBefore);
            Assert.True(op.Skill > 0f && op.Experience > 0f);
            Assert.True(op.Fatigue > 0f);
            // Salary is charged on day rollover.
            double preDayCash = w.Money;
            g.AdvanceDays(1);
            Assert.Contains(w.Ledger, e => e.Category == "Wages" && e.Amount < 0);
            Assert.True(w.Money < preDayCash);
            // Firing removes them from payroll.
            Assert.True(WorkerSystem.Fire(w, admin.Id, out _));
            Assert.False(admin.Hired);
            // Driver transport sells stock.
            Worker driver = w.Workers.First(x => x.Role == WorkerRole.Driver);
            StorageHelper.AddToFarm(w, "wheat", 60);
            Assert.True(WorkerSystem.Hire(w, driver.Id, out _));
            Assert.True(WorkerSystem.AssignJob(w, driver.Id, JobType.Transport, -1, -1, -1, "", "wheat", 20, out string tmsg), tmsg);
            double soldBefore = w.SoldUnits.TryGetValue("wheat", out double sold) ? sold : 0;
            g.AdvanceHours(30);
            Assert.False(driver.Busy);
            Assert.True(w.SoldUnits.TryGetValue("wheat", out double soldAfter) && soldAfter > soldBefore);
        }

        /// <summary>
        /// Tests that economy loans interest daily upkeep and annual tax
        /// </summary>
        [Fact]
        public void Economy_LoansInterestDailyUpkeepAndAnnualTax()
        {
            FarmGame g = NewCareer(true);
            FarmWorld w = g.World;
            double cash = w.Money;
            Assert.True(EconomySystem.TakeLoan(w, 10000, out _));
            Assert.Equal(10000, w.LoanBalance, 2);
            Assert.Equal(cash + 10000, w.Money, 2);
            Assert.False(EconomySystem.TakeLoan(w, 99999999, out _));
            double preDay = w.Money;
            g.AdvanceDays(1);
            Assert.Contains(w.Ledger, e => e.Category == "Interest" && e.Amount < 0);
            Assert.Contains(w.Ledger, e => e.Category == "Upkeep" && e.Amount < 0);
            Assert.True(w.Money < preDay);
            double loanBefore = w.LoanBalance;
            double cashBefore = w.Money;
            Assert.True(EconomySystem.RepayLoan(w, 3000, out _));
            Assert.Equal(loanBefore - 3000, w.LoanBalance, 2);
            Assert.Equal(cashBefore - 3000, w.Money, 2);
            Assert.True(EconomySystem.TakeLoan(w, 20000, out _));
            double taxesBefore = w.TotalTaxesPaid;
            g.AdvanceDays(336);
            Assert.True(w.TotalTaxesPaid > taxesBefore);
            Assert.Contains(w.Ledger, e => e.Category == "Taxes" && e.Amount < 0);
            Assert.True(double.IsFinite(w.Money) && double.IsFinite(w.NetWorth()));
        }

        /// <summary>
        /// Tests that save load round trip preserves critical state and rejects corruption
        /// </summary>
        [Fact]
        public void SaveLoad_RoundTripPreservesCriticalStateAndRejectsCorruption()
        {
            string dir = Path.Combine(Path.GetTempPath(), "farming_save_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                FarmGame g = NewCareer(true);
                FarmWorld w = g.World;
                Parcel p = FirstOwned(w);
                PrepareSeedbed(w, p);
                Assert.True(CropSystem.Seed(w, p, "wheat", 1000, out _, false) > 0);
                g.AdvanceHours(50);
                w.Money += 1234.5;
                w.Vehicles[0].X = 37.25f; w.Vehicles[0].Y = 19.75f; w.Vehicles[0].Fuel = 12.5f; w.Vehicles[0].Engine = 0.77f;
                w.SelectedCropId = "corn";
                w.Ledger.Add(new LedgerEntry { Day = 3, Category = "Test", Description = "Round trip", Amount = 55.5 });
                w.Weather.Current = WeatherKind.Rain; w.Market.PriceFactors["wheat"] = 1.23;
                w.Contracts[0].Status = ContractStatus.Active; w.Contracts[0].Delivered = 7;
                double money = w.Money; float growth = p.GrowthHours; float engine = w.Vehicles[0].Engine;
                FarmSettings settings = new FarmSettings { MusicVolume = 35, SfxVolume = 65, TimeScale = 2f, AutoSave = false };
                Assert.True(FarmSaveSystem.SaveWorld(dir, 2, w, out string err), err);
                Assert.True(FarmSaveSystem.SaveSettings(dir, settings, out err), err);
                FarmSlotInfo[] slots = FarmSaveSystem.ListSlots(dir);
                Assert.True(slots[1].Exists);
                Assert.False(slots[0].Exists);
                FarmWorld loaded = FarmSaveSystem.LoadWorld(dir, 2, out err);
                Assert.NotNull(loaded);
                Assert.Equal(string.Empty, err);
                Assert.Equal(w.FarmName, loaded.FarmName);
                Assert.Equal(w.Mode, loaded.Mode);
                Assert.Equal(money, loaded.Money, 2);
                Assert.Equal(w.Time.TotalMinutes, loaded.Time.TotalMinutes, 2);
                Assert.Equal(w.Weather.Current, loaded.Weather.Current);
                Assert.Equal(w.Market.PriceFactors["wheat"], loaded.Market.PriceFactors["wheat"], 3);
                Assert.Equal(w.FarmStorage.Contents.Count, loaded.FarmStorage.Contents.Count);
                foreach (KeyValuePair<string, double> kv in w.FarmStorage.Contents) Assert.Equal(kv.Value, loaded.FarmStorage.Amount(kv.Key), 3);
                Parcel lp = loaded.GetParcel(p.Id);
                Assert.Equal(p.Stage, lp.Stage);
                Assert.Equal(p.CropId, lp.CropId);
                Assert.Equal(growth, lp.GrowthHours, 2);
                Assert.Equal(p.Moisture, lp.Moisture, 4);
                Assert.Equal(p.Nitrogen, lp.Nitrogen, 4);
                Assert.Equal(p.RotationHistory.Count, lp.RotationHistory.Count);
                Assert.Equal(w.Vehicles.Count, loaded.Vehicles.Count);
                Assert.Equal(w.Vehicles[0].X, loaded.Vehicles[0].X, 2);
                Assert.Equal(w.Vehicles[0].Y, loaded.Vehicles[0].Y, 2);
                Assert.Equal(w.Vehicles[0].Fuel, loaded.Vehicles[0].Fuel, 2);
                Assert.Equal(engine, loaded.Vehicles[0].Engine, 3);
                Assert.Equal(w.Contracts.Count, loaded.Contracts.Count);
                Assert.Equal(ContractStatus.Active, loaded.Contracts[0].Status);
                Assert.Equal(7, loaded.Contracts[0].Delivered, 2);
                Assert.Equal("corn", loaded.SelectedCropId);
                Assert.Equal(w.Ledger.Count, loaded.Ledger.Count);
                Assert.True(loaded.RoadTiles.Length == w.RoadTiles.Length && loaded.WaterTiles.SequenceEqual(w.WaterTiles));
                FarmSettings ls = FarmSaveSystem.LoadSettings(dir, out _);
                Assert.Equal(35, ls.MusicVolume); Assert.Equal(65, ls.SfxVolume); Assert.Equal(2f, ls.TimeScale); Assert.False(ls.AutoSave);
                // Loaded world continues simulating.
                FarmGame g2 = new FarmGame(loaded, ls);
                g2.AdvanceHours(100);
                Assert.True(loaded.Time.TotalMinutes > w.Time.TotalMinutes);
                // Corrupt file rejected.
                File.WriteAllText(FarmSaveSystem.SlotPath(dir, 2), "CORRUPT\n{}");
                Assert.Null(FarmSaveSystem.LoadWorld(dir, 2, out string corruptErr));
                Assert.NotEqual(string.Empty, corruptErr);
                Assert.Null(FarmSaveSystem.LoadWorld(dir, 3, out _));
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }

        /// <summary>
        /// Tests that game modes all modes apply their rules and challenges evaluate
        /// </summary>
        [Fact]
        public void GameModes_AllModesApplyTheirRulesAndChallengesEvaluate()
        {
            FarmGame sandbox = NewCareer(true, FarmMode.Sandbox);
            Assert.Equal(FarmMode.Sandbox, sandbox.World.Mode);
            Assert.All(sandbox.World.Parcels, p => Assert.Equal(PlotOwner.Player, p.Owner));
            Assert.True(sandbox.World.Money >= 500000);
            Assert.Equal(6, sandbox.World.FarmLevel);

            FarmGame realistic = NewCareer(true, FarmMode.Realistic);
            Assert.Equal(FarmMode.Realistic, realistic.World.Mode);
            Assert.Equal(28000, realistic.World.StartingMoney, 2);
            Assert.True(realistic.World.LoanRate > 0.06);
            Assert.True(realistic.Options.RealisticRules);

            FarmOptions custom = new FarmOptions { FarmName = "Tiny Acres", Mode = FarmMode.Custom, CustomMapSize = 72, StartingCrops = new List<string> { "potato" } };
            FarmGame cg = new FarmGame(); cg.NewGame(custom);
            Assert.Equal("Tiny Acres", cg.World.FarmName);
            Assert.Equal(72, cg.World.Width);
            Assert.Equal("potato", cg.World.SelectedCropId);
            Assert.True(cg.World.Parcels.Count >= 4);

            FarmGame lim = NewCareer(true, FarmMode.Challenge, "limited_machinery");
            Assert.Equal(1, lim.World.Vehicles.Count(v => v.Category == VehicleCategory.Tractor));
            Assert.Equal("tractor_compact", lim.World.Vehicles.First(v => v.IsTractor).DefId);
            lim.World.Money = 500000;
            Assert.False(EconomySystem.BuyVehicle(lim.World, "tractor_heavy", out _, out string buyErr));
            Assert.Contains("one tractor", buyErr.ToLowerInvariant());
            lim.World.TotalHarvestedUnits = 300;
            EconomySystem.EvaluateChallenge(lim.World, out bool won, out bool failed, out _);
            Assert.True(won); Assert.False(failed);

            FarmGame org = NewCareer(true, FarmMode.Challenge, "organic");
            Assert.Equal(0, StorageHelper.TotalAmount(org.World, "pesticide"), 2);
            Assert.True(org.World.OrganicCertified);
            Assert.True(org.World.OrganicScore >= 0.65);
            Assert.True(StorageHelper.TotalAmount(org.World, "fertilizer_organic") > 100);

            FarmGame drought = NewCareer(true, FarmMode.Challenge, "drought_year");
            // CalmWeather in test disabled weather, but challenge Summer naturally picks Drought when enabled.
            drought.World.Options.WeatherEnabled = true;
            drought.World.Time.TotalMinutes = 120 * 1440 + 6 * 60; // Summer day
            Assert.Equal(Season.Summer, drought.World.Time.Season);
            Assert.Equal(WeatherKind.Drought, TimeWeatherSystem.PickWeather(drought.World, Season.Summer, 0));
        }

        /// <summary>
        /// Tests that long run stability two years of simulation stays finite and bounded
        /// </summary>
        [Fact]
        public void LongRunStability_TwoYearsOfSimulationStaysFiniteAndBounded()
        {
            FarmGame g = NewCareer(false);
            FarmWorld w = g.World;
            Parcel p = FirstOwned(w);
            PrepareSeedbed(w, p);
            StorageHelper.AddToFarm(w, "seed_wheat", 500);
            Assert.True(CropSystem.Seed(w, p, "wheat", 1000, out _, false) > 0);
            for (int d = 0; d < 740; d++)
            {
                g.AdvanceDays(1);
                if (d % 20 == 0)
                {
                    if (p.Stage == CropStage.Harvested) { CropSystem.ApplyLandOperation(w, p, ToolOperation.RemoveResidue, out _); PrepareSeedbed(w, p); CropSystem.Seed(w, p, "wheat", 1000, out _, false); }
                    if (w.Money < 2000) w.Money = 20000;
                }
                Assert.True(double.IsFinite(w.Money));
                Assert.True(double.IsFinite(w.NetWorth()));
                Assert.True(double.IsFinite(w.LoanBalance));
                Assert.True(w.Money > -1000000000 && w.Money < 1e12);
                Assert.All(w.Parcels, x =>
                {
                    Assert.True(x.Moisture >= 0f && x.Moisture <= 1.0001f, "moisture " + x.Moisture);
                    Assert.True(x.Nitrogen >= 0f && x.Nitrogen <= 1.0001f);
                    Assert.True(x.Phosphorus >= 0f && x.Phosphorus <= 1.0001f);
                    Assert.True(x.Potassium >= 0f && x.Potassium <= 1.0001f);
                    Assert.True(x.OrganicMatter >= 0f && x.OrganicMatter <= 1.0001f);
                    Assert.True(x.Weeds >= 0f && x.Weeds <= 1.0001f);
                });
                Assert.InRange(w.Weather.TemperatureC, -50f, 60f);
                Assert.True(w.Market.MarketIndex >= 0.8 && w.Market.MarketIndex <= 1.3);
                Assert.True(w.Weather.Forecast.Count == w.Weather.ForecastDays);
                Assert.True(w.Time.Day >= 1);
            }
            Assert.True(w.SimulationHours > 17000f);
            Assert.True(w.Time.Year >= 3);
            Assert.Equal(Season.Spring, w.Time.Season);
            Assert.True(w.TotalHarvestedUnits >= 0);
            Assert.True(w.Market.News.Count > 0);
            Assert.True(w.Ledger.Count > 0);
            Assert.True(w.OrganicScore >= 0f && w.OrganicScore <= 1f);
            Assert.True(w.WaterReserve >= 0 && w.WaterReserve <= w.WaterCapacity + 0.01);
            Assert.True(w.FuelReserve >= 0);
        }
    }
}
