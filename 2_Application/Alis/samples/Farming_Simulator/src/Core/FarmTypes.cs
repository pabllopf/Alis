// --------------------------------------------------------------------------
//  File:FarmTypes.cs
//  Alis: FARMING SIMULATOR - core enums, catalogs (crops, products, vehicles, implements, animals, buildings, recipes, buyers, challenges) and settings
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Alis.Sample.FarmingSimulator
{
    public static class FarmConstants
    {
        public const int Version = 1;
        public const string SaveHeader = "FARMING_SAVE_V1";
        public const string SaveEnd = "END";
        public const float TileSize = 32f;
        public const int MapWidth = 96;
        public const int MapHeight = 64;
    }

    public enum Season { Spring = 0, Summer = 1, Autumn = 2, Winter = 3 }
    public enum WeatherKind { Clear = 0, Cloudy = 1, Rain = 2, Storm = 3, Wind = 4, Fog = 5, Drought = 6, Frost = 7, Hail = 8, Snow = 9 }
    public enum FarmMode { Career = 0, Sandbox = 1, Challenge = 2, Realistic = 3, Custom = 4 }
    public enum CropStage { Unprepared = 0, Plowed = 1, Cultivated = 2, Seeded = 3, Germinating = 4, Sprout = 5, EarlyGrowth = 6, MidGrowth = 7, AdvancedGrowth = 8, Mature = 9, ReadyHarvest = 10, Harvested = 11 }
    public enum CropHarvestClass { Grain = 0, Corn = 1, Potato = 2, Beet = 3, Cotton = 4, Fruit = 5, Vegetable = 6, Vine = 7 }
    public enum ToolOperation { None = 0, RemoveResidue = 1, Plow = 2, Subsoil = 3, Cultivate = 4, Level = 5, Seed = 6, Fertilize = 7, Spray = 8, Harvest = 9 }
    public enum VehicleCategory { Tractor = 0, Harvester = 1, Truck = 2 }
    public enum ImplementCategory { Plow = 0, Cultivator = 1, Subsoiler = 2, Leveler = 3, Seeder = 4, Fertilizer = 5, Sprayer = 6, Trailer = 7, Tanker = 8, Baler = 9, Mower = 10, Rake = 11, Loader = 12, Misc = 13 }
    public enum AnimalSpecies { Cow = 0, Sheep = 1, Pig = 2, Chicken = 3, Goat = 4, Horse = 5 }
    public enum BuildingType { Farmhouse = 0, Garage = 1, Barn = 2, Silo = 3, Stable = 4, Coop = 5, Pigsty = 6, Sheepfold = 7, Workshop = 8, Mill = 9, Bakery = 10, Dairy = 11, Creamery = 12, FeedFactory = 13, OilPlant = 14, Packaging = 15, Winery = 16, Sawmill = 17, Warehouse = 18, FuelTank = 19, WaterTank = 20, Market = 21, ColdRoom = 22 }
    public enum ProductCategory { Crop = 0, Seed = 1, Fertilizer = 2, Fuel = 3, AnimalProduct = 4, Processed = 5, AnimalFeed = 6, Material = 7, Pesticide = 8, Water = 9 }
    public enum WorkerRole { TractorOperator = 0, HarvesterOperator = 1, Herder = 2, Mechanic = 3, Driver = 4, ProductionManager = 5, Administrator = 6 }
    public enum JobType { Plow = 0, Cultivate = 1, Seed = 2, Fertilize = 3, Spray = 4, Harvest = 5, Transport = 6, FeedAnimals = 7, CleanFacilities = 8, Process = 9, Repair = 10 }
    public enum ContractStatus { Offered = 0, Active = 1, Completed = 2, Failed = 3 }
    public enum IrrigationType { None = 0, Manual = 1, Sprinkler = 2, Drip = 3 }
    public enum FertilizerType { Organic = 0, Mineral = 1, Nitrogen = 2, Phosphorus = 3, Potassium = 4, Liquid = 5 }
    public enum PlotOwner { Unclaimed = 0, Player = 1, Leased = 2, Npc = 3, Locked = 4 }
    public enum LandType { Farmland = 0, Pasture = 1, Orchard = 2, Paddy = 3 }
    public enum FarmViewMode { FarmView = 0, FieldView = 1, VehicleView = 2, AnimalView = 3, ManagementView = 4 }
    public enum FarmScreen { MainMenu, NewGame, LoadGame, Settings, Credits, Game, Management, Map, Market, VehicleShop, AnimalsUI, ProductionUI, WorkersUI, ContractsUI, BuildMode, Statistics }
    public enum FarmEventType { Menu, Purchase, Sell, Build, FieldWork, Harvest, Plant, Animal, Product, Weather, Contract, Mission, Error, Hire, Repair, Save, LevelUp }

    public sealed class CropDef
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public float GerminationHours = 12f;
        public float GrowthHours = 120f;
        public float OptimalTempMin = 12f;
        public float OptimalTempMax = 26f;
        public float WaterNeed = 0.5f;
        public float NutrientNeed = 0.5f;
        public float DiseaseResistance = 0.5f;
        public float WeatherResistance = 0.5f;
        public float BaseYield = 120f;
        public float SalePrice = 8f;
        public float SeedCost = 2.4f;
        public float SeedRate = 0.25f; // kg seeds per area unit
        public Season[] Seasons = { Season.Spring, Season.Summer };
        public CropHarvestClass HarvestClass = CropHarvestClass.Grain;
        public int UnlockLevel = 1;
    }

    public static class CropCatalog
    {
        public static readonly CropDef[] All =
        {
            C("wheat", "Wheat", 10f, 110f, 8f, 24f, 0.45f, 0.55f, 0.65f, 0.70f, 130f, 7.5f, 2.2f, Season.Spring, Season.Summer, CropHarvestClass.Grain, 1),
            C("barley", "Barley", 8f, 95f, 7f, 22f, 0.40f, 0.50f, 0.70f, 0.78f, 115f, 6.8f, 1.9f, Season.Spring, Season.Summer, CropHarvestClass.Grain, 1),
            C("corn", "Corn", 14f, 150f, 16f, 32f, 0.65f, 0.75f, 0.48f, 0.55f, 170f, 9.5f, 2.8f, Season.Spring, Season.Summer, CropHarvestClass.Corn, 1),
            C("sunflower", "Sunflower", 12f, 130f, 15f, 30f, 0.50f, 0.65f, 0.55f, 0.60f, 145f, 11.0f, 3.1f, Season.Spring, Season.Summer, CropHarvestClass.Corn, 2),
            C("soybean", "Soybean", 12f, 125f, 15f, 30f, 0.55f, 0.45f, 0.62f, 0.58f, 135f, 10.2f, 3.0f, Season.Spring, Season.Summer, CropHarvestClass.Grain, 2),
            C("potato", "Potato", 10f, 100f, 10f, 23f, 0.60f, 0.70f, 0.40f, 0.45f, 190f, 8.8f, 3.4f, Season.Spring, Season.Summer, CropHarvestClass.Potato, 1),
            C("sugar_beet", "Sugar Beet", 12f, 140f, 12f, 26f, 0.62f, 0.72f, 0.46f, 0.52f, 230f, 7.2f, 3.2f, Season.Spring, Season.Autumn, CropHarvestClass.Beet, 2),
            C("rice", "Rice", 12f, 145f, 20f, 34f, 0.85f, 0.65f, 0.50f, 0.50f, 165f, 10.5f, 3.6f, Season.Spring, Season.Summer, CropHarvestClass.Grain, 3),
            C("cotton", "Cotton", 15f, 160f, 20f, 36f, 0.60f, 0.75f, 0.42f, 0.48f, 150f, 14.5f, 4.2f, Season.Spring, Season.Summer, CropHarvestClass.Cotton, 3),
            C("oats", "Oats", 8f, 90f, 6f, 21f, 0.42f, 0.45f, 0.68f, 0.76f, 105f, 6.2f, 1.8f, Season.Spring, Season.Autumn, CropHarvestClass.Grain, 1),
            C("tomato", "Tomato", 14f, 115f, 18f, 32f, 0.70f, 0.72f, 0.36f, 0.40f, 160f, 13.0f, 4.4f, Season.Spring, Season.Summer, CropHarvestClass.Vegetable, 2),
            C("lettuce", "Lettuce", 8f, 70f, 10f, 24f, 0.68f, 0.60f, 0.42f, 0.44f, 120f, 10.0f, 3.2f, Season.Spring, Season.Autumn, CropHarvestClass.Vegetable, 1),
            C("carrot", "Carrot", 10f, 85f, 10f, 24f, 0.58f, 0.55f, 0.48f, 0.56f, 140f, 9.2f, 3.0f, Season.Spring, Season.Autumn, CropHarvestClass.Vegetable, 1),
            C("strawberry", "Strawberry", 14f, 105f, 14f, 27f, 0.72f, 0.62f, 0.34f, 0.36f, 125f, 16.5f, 5.5f, Season.Spring, Season.Summer, CropHarvestClass.Fruit, 2),
            C("grape", "Grape", 18f, 170f, 17f, 32f, 0.55f, 0.60f, 0.50f, 0.55f, 155f, 17.0f, 5.0f, Season.Spring, Season.Autumn, CropHarvestClass.Vine, 3)
        };
        private static CropDef C(string id, string name, float germ, float grow, float tmin, float tmax, float water, float nut, float disease, float weather, float yield, float price, float seedCost, Season s1, Season s2, CropHarvestClass hc, int unlock)
        {
            return new CropDef { Id = id, Name = name, GerminationHours = germ, GrowthHours = grow, OptimalTempMin = tmin, OptimalTempMax = tmax, WaterNeed = water, NutrientNeed = nut, DiseaseResistance = disease, WeatherResistance = weather, BaseYield = yield, SalePrice = price, SeedCost = seedCost, Seasons = new[] { s1, s2 }, HarvestClass = hc, UnlockLevel = unlock };
        }
        public static CropDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }

    public sealed class ProductDef
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public ProductCategory Category = ProductCategory.Crop;
        public float BasePrice = 1f;
        public float WeightKg = 1f;
        public float SpoilHours = -1f;
        public float FeedValue;
        public bool StoredInCold;
        public bool OrganicEligible;
    }

    public static class ProductCatalog
    {
        private static readonly Dictionary<string, ProductDef> Map = Build();
        public static ProductDef Get(string id) => id != null && Map.TryGetValue(id, out ProductDef d) ? d : null;
        public static bool Exists(string id) => id != null && Map.ContainsKey(id);
        public static IEnumerable<ProductDef> All => Map.Values;
        private static void Add(Dictionary<string, ProductDef> m, ProductDef d) => m[d.Id] = d;
        private static Dictionary<string, ProductDef> Build()
        {
            Dictionary<string, ProductDef> m = new Dictionary<string, ProductDef>(StringComparer.Ordinal);
            foreach (CropDef c in CropCatalog.All) Add(m, new ProductDef { Id = c.Id, Name = c.Name, Category = ProductCategory.Crop, BasePrice = c.SalePrice, WeightKg = 0.55f, FeedValue = c.HarvestClass == CropHarvestClass.Grain || c.HarvestClass == CropHarvestClass.Corn ? 0.85f : 0.3f, OrganicEligible = true });
            Add(m, new ProductDef { Id = "seed_wheat", Name = "Wheat Seeds", Category = ProductCategory.Seed, BasePrice = 2.2f, WeightKg = 1f });
            foreach (CropDef c in CropCatalog.All) Add(m, new ProductDef { Id = "seed_" + c.Id, Name = c.Name + " Seeds", Category = ProductCategory.Seed, BasePrice = c.SeedCost, WeightKg = 1f });
            Add(m, new ProductDef { Id = "fertilizer_organic", Name = "Organic Fertilizer", Category = ProductCategory.Fertilizer, BasePrice = 4.2f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "fertilizer_mineral", Name = "Mineral Fertilizer", Category = ProductCategory.Fertilizer, BasePrice = 5.5f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "fertilizer_nitrogen", Name = "Nitrogen Fertilizer", Category = ProductCategory.Fertilizer, BasePrice = 6.2f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "fertilizer_phosphorus", Name = "Phosphorus Fertilizer", Category = ProductCategory.Fertilizer, BasePrice = 6.0f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "fertilizer_potassium", Name = "Potassium Fertilizer", Category = ProductCategory.Fertilizer, BasePrice = 6.1f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "fertilizer_liquid", Name = "Liquid Fertilizer", Category = ProductCategory.Fertilizer, BasePrice = 7.0f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "pesticide", Name = "Pesticide", Category = ProductCategory.Pesticide, BasePrice = 8.0f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "herbicide", Name = "Herbicide", Category = ProductCategory.Pesticide, BasePrice = 7.2f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "fungicide", Name = "Fungicide", Category = ProductCategory.Pesticide, BasePrice = 7.6f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "fuel", Name = "Diesel Fuel", Category = ProductCategory.Fuel, BasePrice = 1.55f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "water", Name = "Water", Category = ProductCategory.Water, BasePrice = 0.05f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "milk", Name = "Milk", Category = ProductCategory.AnimalProduct, BasePrice = 4.8f, WeightKg = 1f, SpoilHours = 72f, StoredInCold = true, OrganicEligible = true });
            Add(m, new ProductDef { Id = "wool", Name = "Wool", Category = ProductCategory.AnimalProduct, BasePrice = 12.0f, WeightKg = 0.4f, OrganicEligible = true });
            Add(m, new ProductDef { Id = "eggs", Name = "Eggs", Category = ProductCategory.AnimalProduct, BasePrice = 6.5f, WeightKg = 0.7f, SpoilHours = 240f, StoredInCold = true, OrganicEligible = true });
            Add(m, new ProductDef { Id = "meat", Name = "Meat", Category = ProductCategory.AnimalProduct, BasePrice = 10.5f, WeightKg = 1f, SpoilHours = 96f, StoredInCold = true });
            Add(m, new ProductDef { Id = "hay", Name = "Hay", Category = ProductCategory.AnimalFeed, BasePrice = 2.6f, WeightKg = 1f, FeedValue = 0.8f });
            Add(m, new ProductDef { Id = "straw", Name = "Straw", Category = ProductCategory.AnimalFeed, BasePrice = 1.4f, WeightKg = 1f, FeedValue = 0.4f });
            Add(m, new ProductDef { Id = "animal_feed", Name = "Animal Feed", Category = ProductCategory.AnimalFeed, BasePrice = 5.0f, WeightKg = 1f, FeedValue = 1.0f });
            Add(m, new ProductDef { Id = "flour", Name = "Flour", Category = ProductCategory.Processed, BasePrice = 14.0f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "bread", Name = "Bread", Category = ProductCategory.Processed, BasePrice = 26.0f, WeightKg = 0.7f, SpoilHours = 120f });
            Add(m, new ProductDef { Id = "butter", Name = "Butter", Category = ProductCategory.Processed, BasePrice = 22.0f, WeightKg = 0.5f, SpoilHours = 240f, StoredInCold = true });
            Add(m, new ProductDef { Id = "cheese", Name = "Cheese", Category = ProductCategory.Processed, BasePrice = 34.0f, WeightKg = 0.8f, SpoilHours = 720f, StoredInCold = true });
            Add(m, new ProductDef { Id = "wood", Name = "Timber", Category = ProductCategory.Material, BasePrice = 9.0f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "planks", Name = "Planks", Category = ProductCategory.Material, BasePrice = 16.0f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "oil", Name = "Sunflower Oil", Category = ProductCategory.Processed, BasePrice = 28.0f, WeightKg = 0.9f });
            Add(m, new ProductDef { Id = "wine", Name = "Wine", Category = ProductCategory.Processed, BasePrice = 42.0f, WeightKg = 1f });
            Add(m, new ProductDef { Id = "packaged_goods", Name = "Packaged Goods", Category = ProductCategory.Processed, BasePrice = 45.0f, WeightKg = 1f });
            return m;
        }
    }

    public sealed class VehicleDef
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public VehicleCategory Category = VehicleCategory.Tractor;
        public float PowerHp = 60f;
        public float MaxSpeed = 8f;
        public float WeightKg = 1800f;
        public float FuelCapacity = 80f;
        public float FuelUsePerHour = 6f;
        public float TurnRate = 1.7f;
        public float CargoCapacityKg = 0f;
        public float Price = 20000f;
        public float WorkSpeed = 1.0f;
        public CropHarvestClass? HarvestClass;
        public float MaintenanceCost = 600f;
    }

    public static class VehicleCatalog
    {
        public static readonly VehicleDef[] All =
        {
            V("tractor_compact", "Compact Tractor", 0, 42f, 7.3f, 1300f, 55f, 4.2f, 2.1f, 0f, 15500f, 0.85f, null),
            V("tractor_utility", "Utility Tractor", 0, 68f, 8.2f, 2100f, 80f, 5.4f, 1.9f, 0f, 28500f, 1.0f, null),
            V("tractor_medium", "Medium Farm Tractor", 0, 110f, 9.0f, 3400f, 120f, 7.0f, 1.7f, 0f, 52000f, 1.2f, null),
            V("tractor_heavy", "Heavy Tractor", 0, 185f, 9.6f, 5600f, 180f, 10.5f, 1.5f, 0f, 88000f, 1.45f, null),
            V("tractor_articulated", "Articulated Tractor", 0, 290f, 10.2f, 8200f, 250f, 14.5f, 1.3f, 0f, 132000f, 1.75f, null),
            V("harvester_grain", "Grain Harvester", 1, 190f, 7.0f, 7800f, 320f, 12.0f, 1.35f, 4200f, 98000f, 1.3f, CropHarvestClass.Grain),
            V("harvester_corn", "Corn Harvester", 1, 220f, 6.8f, 8400f, 340f, 13.0f, 1.3f, 3800f, 112000f, 1.35f, CropHarvestClass.Corn),
            V("harvester_potato", "Potato Harvester", 1, 170f, 6.4f, 7000f, 280f, 11.0f, 1.4f, 3600f, 86000f, 1.25f, CropHarvestClass.Potato),
            V("harvester_beet", "Beet Harvester", 1, 200f, 6.2f, 7600f, 300f, 12.0f, 1.3f, 3600f, 92000f, 1.25f, CropHarvestClass.Beet),
            V("harvester_cotton", "Cotton Harvester", 1, 210f, 6.9f, 7200f, 300f, 12.5f, 1.4f, 3000f, 108000f, 1.4f, CropHarvestClass.Cotton),
            V("truck", "Farm Delivery Truck", 2, 170f, 11.0f, 6200f, 200f, 13.0f, 1.6f, 8000f, 64000f, 1.2f, null)
        };
        private static VehicleDef V(string id, string name, int cat, float power, float speed, float weight, float fuel, float use, float turn, float cargo, float price, float work, CropHarvestClass? hc)
            => new VehicleDef { Id = id, Name = name, Category = (VehicleCategory)cat, PowerHp = power, MaxSpeed = speed, WeightKg = weight, FuelCapacity = fuel, FuelUsePerHour = use, TurnRate = turn, CargoCapacityKg = cargo, Price = price, WorkSpeed = work, HarvestClass = hc, MaintenanceCost = price * 0.018f };
        public static VehicleDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }

    public sealed class ImplementDef
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public ImplementCategory Category = ImplementCategory.Plow;
        public float RequiredPower = 30f;
        public float WorkingWidth = 3f;
        public float WorkSpeed = 1f;
        public float CapacityKg = 0f;
        public float Price = 5000f;
        public ToolOperation Operation = ToolOperation.Plow;
        public bool AcceptsSeed;
        public bool AcceptsFertilizer;
        public bool AcceptsSpray;
        public bool AcceptsWater;
        public bool RoadLegal = true;
    }

    public static class ImplementCatalog
    {
        public static readonly ImplementDef[] All =
        {
            I("plow", "Mouldboard Plow", ImplementCategory.Plow, 45f, 3.0f, 1.0f, 0f, 6200f, ToolOperation.Plow),
            I("cultivator", "Cultivator", ImplementCategory.Cultivator, 40f, 4.0f, 1.1f, 0f, 5800f, ToolOperation.Cultivate),
            I("subsoiler", "Subsoiler", ImplementCategory.Subsoiler, 75f, 2.5f, 0.8f, 0f, 8200f, ToolOperation.Subsoil),
            I("leveler", "Land Leveler", ImplementCategory.Leveler, 55f, 4.5f, 1.15f, 0f, 6600f, ToolOperation.Level),
            I("residue_rake", "Residue Remover", ImplementCategory.Rake, 35f, 4.0f, 1.1f, 0f, 4800f, ToolOperation.RemoveResidue),
            I("seed_drill", "Seed Drill", ImplementCategory.Seeder, 45f, 3.5f, 1.1f, 420f, 14500f, ToolOperation.Seed, seed: true),
            I("planter", "Row Planter", ImplementCategory.Seeder, 55f, 3.0f, 0.95f, 320f, 18500f, ToolOperation.Seed, seed: true),
            I("sprayer", "Field Sprayer", ImplementCategory.Sprayer, 55f, 6.0f, 1.2f, 650f, 16200f, ToolOperation.Spray, spray: true),
            I("spreader", "Fertilizer Spreader", ImplementCategory.Fertilizer, 40f, 5.0f, 1.15f, 700f, 11200f, ToolOperation.Fertilize, fert: true),
            I("trailer", "Tipping Trailer", ImplementCategory.Trailer, 35f, 0f, 1f, 6000f, 9800f, ToolOperation.None, road: true),
            I("tanker", "Water / Slurry Tanker", ImplementCategory.Tanker, 40f, 0f, 1f, 5000f, 13500f, ToolOperation.None, water: true),
            I("baler", "Round Baler", ImplementCategory.Baler, 50f, 4.0f, 1f, 1200f, 15800f, ToolOperation.None),
            I("mower", "Disc Mower", ImplementCategory.Mower, 40f, 4.0f, 1.1f, 0f, 6900f, ToolOperation.None),
            I("rake", "Hay Rake", ImplementCategory.Rake, 35f, 4.5f, 1.15f, 0f, 5200f, ToolOperation.None),
            I("tedder", "Hay Tedder", ImplementCategory.Misc, 35f, 4.5f, 1.15f, 0f, 5600f, ToolOperation.None),
            I("forage_harvester", "Forage Harvester", ImplementCategory.Misc, 95f, 4.0f, 1.1f, 2200f, 42000f, ToolOperation.Harvest),
            I("shredder", "Stalk Shredder", ImplementCategory.Misc, 55f, 4.5f, 1.2f, 0f, 8700f, ToolOperation.RemoveResidue),
            I("front_loader", "Front Loader", ImplementCategory.Loader, 45f, 0f, 1f, 800f, 7600f, ToolOperation.None),
            I("excavator", "Backhoe Excavator", ImplementCategory.Loader, 70f, 0f, 1f, 0f, 12400f, ToolOperation.None),
            I("telehandler", "Telehandler", ImplementCategory.Loader, 80f, 0f, 1f, 1200f, 16800f, ToolOperation.None)
        };
        private static ImplementDef I(string id, string name, ImplementCategory cat, float power, float width, float speed, float cap, float price, ToolOperation op, bool seed = false, bool fert = false, bool spray = false, bool water = false, bool road = true)
            => new ImplementDef { Id = id, Name = name, Category = cat, RequiredPower = power, WorkingWidth = width, WorkSpeed = speed, CapacityKg = cap, Price = price, Operation = op, AcceptsSeed = seed, AcceptsFertilizer = fert, AcceptsSpray = spray, AcceptsWater = water, RoadLegal = road };
        public static ImplementDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }

    public sealed class AnimalDef
    {
        public AnimalSpecies Species;
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Breed = string.Empty;
        public float FeedPerDayKg = 12f;
        public float WaterPerDayL = 30f;
        public string PreferredFeed = "hay";
        public string ProductId = string.Empty;
        public float ProductPerDay = 0f;
        public int MaturityDays = 60;
        public float GestationHours = 100f;
        public float BuyPrice = 1200f;
        public float SalePrice = 900f;
        public float SpaceRequired = 1f;
        public BuildingType Housing = BuildingType.Barn;
        public float LifespanDays = 3000f;
    }

    public static class AnimalCatalog
    {
        public static readonly AnimalDef[] All =
        {
            A(AnimalSpecies.Cow, "cow", "Cow", "Holstein", 14f, 40f, "hay", "milk", 14f, 70, 240f, 1500f, 1100f, 1.0f, BuildingType.Stable, 3650f),
            A(AnimalSpecies.Sheep, "sheep", "Sheep", "Merino", 4f, 8f, "hay", "wool", 2.2f, 50, 130f, 260f, 190f, 0.5f, BuildingType.Sheepfold, 2800f),
            A(AnimalSpecies.Pig, "pig", "Pig", "Landrace", 6f, 14f, "animal_feed", "meat", 0f, 45, 110f, 280f, 210f, 0.6f, BuildingType.Pigsty, 2200f),
            A(AnimalSpecies.Chicken, "chicken", "Chicken", "Leghorn", 0.35f, 0.5f, "animal_feed", "eggs", 3.0f, 25, 24f, 28f, 18f, 0.15f, BuildingType.Coop, 1100f),
            A(AnimalSpecies.Goat, "goat", "Goat", "Alpine", 3.5f, 8f, "hay", "milk", 6f, 40, 140f, 320f, 240f, 0.5f, BuildingType.Stable, 2400f),
            A(AnimalSpecies.Horse, "horse", "Horse", "Quarter Horse", 7f, 18f, "hay", "", 0f, 90, 160f, 1800f, 1200f, 1.2f, BuildingType.Stable, 5000f)
        };
        private static AnimalDef A(AnimalSpecies sp, string id, string name, string breed, float feed, float water, string pref, string prod, float perDay, int mature, float gestation, float buy, float sell, float space, BuildingType housing, float life)
            => new AnimalDef { Species = sp, Id = id, Name = name, Breed = breed, FeedPerDayKg = feed, WaterPerDayL = water, PreferredFeed = pref, ProductId = prod, ProductPerDay = perDay, MaturityDays = mature, GestationHours = gestation, BuyPrice = buy, SalePrice = sell, SpaceRequired = space, Housing = housing, LifespanDays = life };
        public static AnimalDef Get(AnimalSpecies sp) => All.First(a => a.Species == sp);
        public static AnimalDef Get(string id) => All.FirstOrDefault(a => a.Id == id);
    }

    public sealed class BuildingDef
    {
        public BuildingType Type;
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Category = "Facility";
        public float Cost = 10000f;
        public float BuildHours = 24f;
        public float StorageKg = 0f;
        public bool Refrigerated;
        public int AnimalCapacity;
        public AnimalSpecies? HousesSpecies;
        public bool IsFacility;
        public float DailyUpkeep = 0f;
    }

    public static class BuildingCatalog
    {
        public static readonly BuildingDef[] All =
        {
            B(BuildingType.Farmhouse, "farmhouse", "Farmhouse", "Housing", 0f, 0f, 0f, 0, null, 0f),
            B(BuildingType.Garage, "garage", "Machinery Garage", "Housing", 8000f, 12f, 0f, 0, null, 5f),
            B(BuildingType.Barn, "barn", "Hay Barn", "Storage", 12000f, 18f, 9000f, 0, null, 8f),
            B(BuildingType.Silo, "silo", "Grain Silo", "Storage", 18000f, 24f, 40000f, 0, null, 10f),
            B(BuildingType.Stable, "stable", "Cattle Stable", "Housing", 22000f, 36f, 1500f, 12, AnimalSpecies.Cow, 18f),
            B(BuildingType.Coop, "coop", "Chicken Coop", "Housing", 6500f, 14f, 400f, 40, AnimalSpecies.Chicken, 6f),
            B(BuildingType.Pigsty, "pigsty", "Pigsty", "Housing", 14000f, 24f, 800f, 16, AnimalSpecies.Pig, 11f),
            B(BuildingType.Sheepfold, "sheepfold", "Sheepfold", "Housing", 12000f, 20f, 700f, 20, AnimalSpecies.Sheep, 9f),
            B(BuildingType.Workshop, "workshop", "Maintenance Workshop", "Facility", 25000f, 36f, 2000f, 0, null, 22f),
            B(BuildingType.Mill, "mill", "Flour Mill", "Industry", 38000f, 48f, 6000f, 0, null, 40f),
            B(BuildingType.Bakery, "bakery", "Bakery", "Industry", 46000f, 54f, 4000f, 0, null, 52f),
            B(BuildingType.Dairy, "dairy", "Dairy Plant", "Industry", 52000f, 60f, 5000f, 0, null, 58f),
            B(BuildingType.Creamery, "creamery", "Creamery / Cheesery", "Industry", 48000f, 54f, 4500f, 0, null, 50f),
            B(BuildingType.FeedFactory, "feed_factory", "Feed Factory", "Industry", 42000f, 48f, 8000f, 0, null, 44f),
            B(BuildingType.OilPlant, "oil_plant", "Oil Mill", "Industry", 58000f, 60f, 5000f, 0, null, 56f),
            B(BuildingType.Packaging, "packaging", "Packaging Centre", "Industry", 50000f, 54f, 7000f, 0, null, 48f),
            B(BuildingType.Winery, "winery", "Winery", "Industry", 66000f, 72f, 6500f, 0, null, 60f),
            B(BuildingType.Sawmill, "sawmill", "Sawmill", "Industry", 32000f, 42f, 5000f, 0, null, 34f),
            B(BuildingType.Warehouse, "warehouse", "Warehouse", "Storage", 22000f, 30f, 15000f, 0, null, 14f),
            B(BuildingType.FuelTank, "fuel_tank", "Fuel Tank", "Storage", 12000f, 16f, 12000f, 0, null, 6f),
            B(BuildingType.WaterTank, "water_tank", "Water Reservoir", "Storage", 15000f, 18f, 25000f, 0, null, 7f),
            B(BuildingType.Market, "market", "Farm Shop", "Facility", 30000f, 42f, 4000f, 0, null, 26f),
            B(BuildingType.ColdRoom, "cold_room", "Refrigerated Cold Room", "Storage", 16000f, 20f, 3500f, 0, null, 12f, cold: true)
        };
        private static BuildingDef B(BuildingType t, string id, string name, string cat, float cost, float hours, float storage, int animals, AnimalSpecies? species, float upkeep, bool cold = false)
            => new BuildingDef { Type = t, Id = id, Name = name, Category = cat, Cost = cost, BuildHours = hours, StorageKg = storage, AnimalCapacity = animals, HousesSpecies = species, IsFacility = cat == "Industry" || cat == "Facility", DailyUpkeep = upkeep, Refrigerated = cold || t == BuildingType.Dairy || t == BuildingType.Creamery };
        public static BuildingDef Get(BuildingType t) => All.First(b => b.Type == t);
    }

    public sealed class RecipeDef
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public BuildingType Building;
        public Dictionary<string, double> Inputs = new Dictionary<string, double>();
        public Dictionary<string, double> Outputs = new Dictionary<string, double>();
        public float Hours = 2f;
        public float CostPerBatch = 20f;
        public float EnergyPerHour = 2f;
    }

    public static class RecipeCatalog
    {
        public static readonly RecipeDef[] All =
        {
            R("flour", "Mill Wheat into Flour", BuildingType.Mill, H("wheat", 4), H("flour", 3), 2f, 12f),
            R("bread", "Bake Bread", BuildingType.Bakery, H("flour", 3), H("bread", 4), 2.5f, 18f),
            R("butter", "Churn Butter", BuildingType.Dairy, H("milk", 10), H("butter", 2), 2f, 15f),
            R("cheese", "Make Cheese", BuildingType.Creamery, H("milk", 12), H("cheese", 3), 4f, 22f),
            R("planks", "Saw Planks", BuildingType.Sawmill, H("wood", 4), H("planks", 4), 1.5f, 10f),
            R("animal_feed", "Make Animal Feed", BuildingType.FeedFactory, H2("corn", 4, "wheat", 2), H("animal_feed", 8), 2f, 14f),
            R("oil", "Press Sunflower Oil", BuildingType.OilPlant, H("sunflower", 5), H("oil", 3), 3f, 20f),
            R("wine", "Ferment Wine", BuildingType.Winery, H("grape", 5), H("wine", 3), 12f, 26f),
            R("packaged_goods", "Package Finished Goods", BuildingType.Packaging, H2("bread", 2, "cheese", 2), H("packaged_goods", 4), 2f, 12f)
        };
        private static Dictionary<string, double> H(string id, double q) => new Dictionary<string, double> { [id] = q };
        private static Dictionary<string, double> H2(string a, double qa, string b, double qb) => new Dictionary<string, double> { [a] = qa, [b] = qb };
        private static RecipeDef R(string id, string name, BuildingType b, Dictionary<string, double> input, Dictionary<string, double> output, float hours, float cost)
            => new RecipeDef { Id = id, Name = name, Building = b, Inputs = input, Outputs = output, Hours = hours, CostPerBatch = cost };
        public static RecipeDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
        public static List<RecipeDef> ForBuilding(BuildingType b) => All.Where(r => r.Building == b).ToList();
    }

    public sealed class BuyerDef
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public float PriceMultiplier = 1f;
        public ProductCategory Preferred = ProductCategory.Crop;
        public float DemandBias = 1f;
        public float ReputationStart = 20f;
    }

    public static class BuyerCatalog
    {
        public static readonly BuyerDef[] All =
        {
            new BuyerDef { Id = "coop", Name = "Valley Cooperative", PriceMultiplier = 0.98f, Preferred = ProductCategory.Crop, DemandBias = 1.1f },
            new BuyerDef { Id = "local", Name = "Local Market", PriceMultiplier = 1.05f, Preferred = ProductCategory.Crop, DemandBias = 1.0f },
            new BuyerDef { Id = "food_ind", Name = "Regional Food Industry", PriceMultiplier = 0.95f, Preferred = ProductCategory.Processed, DemandBias = 1.25f },
            new BuyerDef { Id = "distributor", Name = "City Distributor", PriceMultiplier = 1.10f, Preferred = ProductCategory.Processed, DemandBias = 0.9f },
            new BuyerDef { Id = "restaurant", Name = "Harbour Restaurants", PriceMultiplier = 1.22f, Preferred = ProductCategory.AnimalProduct, DemandBias = 0.8f },
            new BuyerDef { Id = "shop", Name = "Village Shops", PriceMultiplier = 1.06f, Preferred = ProductCategory.AnimalFeed, DemandBias = 0.9f },
            new BuyerDef { Id = "export", Name = "Export Trader", PriceMultiplier = 1.15f, Preferred = ProductCategory.Crop, DemandBias = 0.75f }
        };
        public static BuyerDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return All[0];
        }
    }

    public sealed class ChallengeDef
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public int Days = 360;
        public double TargetProfit = 50000;
        public int TargetAnimals = 0;
        public double TargetProduct = 0;
        public string TargetProductId = string.Empty;
        public bool OrganicRequired;
        public bool LimitedMachinery;
        public bool Drought;
    }

    public static class ChallengeCatalog
    {
        public static readonly ChallengeDef[] All =
        {
            new ChallengeDef { Id = "profit_year", Name = "Profitable Year", Description = "End the year with a positive net profit of at least 50,000.", Days = 360, TargetProfit = 50000 },
            new ChallengeDef { Id = "livestock", Name = "Livestock Steward", Description = "Own and feed at least 6 productive animals within 120 days.", Days = 120, TargetAnimals = 6 },
            new ChallengeDef { Id = "limited_machinery", Name = "Small Machinery", Description = "Harvest 300 units of crops in one season using only one tractor.", Days = 90, TargetProduct = 300, LimitedMachinery = true },
            new ChallengeDef { Id = "drought_year", Name = "Year of Drought", Description = "Survive a drought and still deliver 250 units of crops.", Days = 180, TargetProduct = 250, Drought = true },
            new ChallengeDef { Id = "contracts", Name = "Contract Master", Description = "Complete at least 3 supply contracts within 180 days.", Days = 180, TargetProfit = 1 },
            new ChallengeDef { Id = "organic", Name = "Organic Pioneer", Description = "Earn 40,000 with an organic farm and no chemical overuse.", Days = 240, TargetProfit = 40000, OrganicRequired = true }
        };
    }

    public sealed class FarmSettings
    {
        public int MusicVolume = 55;
        public int SfxVolume = 72;
        public bool MusicEnabled = true;
        public bool SfxEnabled = true;
        public float TimeScale = 1f;
        public bool ShowHud = true;
        public bool ShowParticles = true;
        public bool AutoSave = true;
        public bool EdgePan = true;
        public void Sanitize()
        {
            MusicVolume = Math.Max(0, Math.Min(100, MusicVolume));
            SfxVolume = Math.Max(0, Math.Min(100, SfxVolume));
            TimeScale = Math.Max(0.25f, Math.Min(8f, TimeScale));
        }
    }

    public sealed class FarmOptions
    {
        public string FarmName = "Oak Valley Farm";
        public FarmMode Mode = FarmMode.Career;
        public double StartingMoney = 30000;
        public float TimeMinutesPerSecond = 4f;
        public float Difficulty = 1f;
        public bool AnimalsEnabled = true;
        public bool WeatherEnabled = true;
        public bool RealisticRules;
        public string ChallengeId = string.Empty;
        public int CustomMapSize = 96;
        public List<string> StartingCrops = new List<string> { "wheat", "corn" };

        public FarmOptions Clone()
        {
            return new FarmOptions
            {
                FarmName = FarmName, Mode = Mode, StartingMoney = StartingMoney, TimeMinutesPerSecond = TimeMinutesPerSecond, Difficulty = Difficulty,
                AnimalsEnabled = AnimalsEnabled, WeatherEnabled = WeatherEnabled, RealisticRules = RealisticRules, ChallengeId = ChallengeId,
                CustomMapSize = CustomMapSize, StartingCrops = StartingCrops != null ? new List<string>(StartingCrops) : new List<string>()
            };
        }
    }

    public sealed class FarmEvent
    {
        public FarmEventType Type;
        public string Text = string.Empty;
        public float X, Y;
        public double Value;
    }

    public static class FarmMath
    {
        public static float Clamp(float v, float a, float b) => Math.Max(a, Math.Min(b, v));
        public static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
        public static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
        public static float MoveTowards(float cur, float target, float delta) => Math.Abs(target - cur) <= delta ? target : cur + Math.Sign(target - cur) * delta;
    }
}
