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
    /// <summary>
    /// The farm constants class
    /// </summary>
    public static class FarmConstants
    {
        /// <summary>
        /// The version
        /// </summary>
        public const int Version = 1;
        /// <summary>
        /// The save header
        /// </summary>
        public const string SaveHeader = "FARMING_SAVE_V1";
        /// <summary>
        /// The save end
        /// </summary>
        public const string SaveEnd = "END";
        /// <summary>
        /// The tile size
        /// </summary>
        public const float TileSize = 32f;
        /// <summary>
        /// The map width
        /// </summary>
        public const int MapWidth = 96;
        /// <summary>
        /// The map height
        /// </summary>
        public const int MapHeight = 64;
    }

    /// <summary>
    /// The season enum
    /// </summary>
    public enum Season { /// <summary>
/// The spring season
/// </summary>
Spring = 0, /// <summary>
/// The summer season
/// </summary>
Summer = 1, /// <summary>
/// The autumn season
/// </summary>
Autumn = 2, /// <summary>
/// The winter season
/// </summary>
Winter = 3 }
    /// <summary>
    /// The weather kind enum
    /// </summary>
    public enum WeatherKind { /// <summary>
/// The clear weather kind
/// </summary>
Clear = 0, /// <summary>
/// The cloudy weather kind
/// </summary>
Cloudy = 1, /// <summary>
/// The rain weather kind
/// </summary>
Rain = 2, /// <summary>
/// The storm weather kind
/// </summary>
Storm = 3, /// <summary>
/// The wind weather kind
/// </summary>
Wind = 4, /// <summary>
/// The fog weather kind
/// </summary>
Fog = 5, /// <summary>
/// The drought weather kind
/// </summary>
Drought = 6, /// <summary>
/// The frost weather kind
/// </summary>
Frost = 7, /// <summary>
/// The hail weather kind
/// </summary>
Hail = 8, /// <summary>
/// The snow weather kind
/// </summary>
Snow = 9 }
    /// <summary>
    /// The farm mode enum
    /// </summary>
    public enum FarmMode { /// <summary>
/// The career farm mode
/// </summary>
Career = 0, /// <summary>
/// The sandbox farm mode
/// </summary>
Sandbox = 1, /// <summary>
/// The challenge farm mode
/// </summary>
Challenge = 2, /// <summary>
/// The realistic farm mode
/// </summary>
Realistic = 3, /// <summary>
/// The custom farm mode
/// </summary>
Custom = 4 }
    /// <summary>
    /// The crop stage enum
    /// </summary>
    public enum CropStage { /// <summary>
/// The unprepared crop stage
/// </summary>
Unprepared = 0, /// <summary>
/// The plowed crop stage
/// </summary>
Plowed = 1, /// <summary>
/// The cultivated crop stage
/// </summary>
Cultivated = 2, /// <summary>
/// The seeded crop stage
/// </summary>
Seeded = 3, /// <summary>
/// The germinating crop stage
/// </summary>
Germinating = 4, /// <summary>
/// The sprout crop stage
/// </summary>
Sprout = 5, /// <summary>
/// The early growth crop stage
/// </summary>
EarlyGrowth = 6, /// <summary>
/// The mid growth crop stage
/// </summary>
MidGrowth = 7, /// <summary>
/// The advanced growth crop stage
/// </summary>
AdvancedGrowth = 8, /// <summary>
/// The mature crop stage
/// </summary>
Mature = 9, /// <summary>
/// The ready harvest crop stage
/// </summary>
ReadyHarvest = 10, /// <summary>
/// The harvested crop stage
/// </summary>
Harvested = 11 }
    /// <summary>
    /// The crop harvest enum
    /// </summary>
    public enum CropHarvestClass { /// <summary>
/// The grain crop harvest
/// </summary>
Grain = 0, /// <summary>
/// The corn crop harvest
/// </summary>
Corn = 1, /// <summary>
/// The potato crop harvest
/// </summary>
Potato = 2, /// <summary>
/// The beet crop harvest
/// </summary>
Beet = 3, /// <summary>
/// The cotton crop harvest
/// </summary>
Cotton = 4, /// <summary>
/// The fruit crop harvest
/// </summary>
Fruit = 5, /// <summary>
/// The vegetable crop harvest
/// </summary>
Vegetable = 6, /// <summary>
/// The vine crop harvest
/// </summary>
Vine = 7 }
    /// <summary>
    /// The tool operation enum
    /// </summary>
    public enum ToolOperation { /// <summary>
/// The none tool operation
/// </summary>
None = 0, /// <summary>
/// The remove residue tool operation
/// </summary>
RemoveResidue = 1, /// <summary>
/// The plow tool operation
/// </summary>
Plow = 2, /// <summary>
/// The subsoil tool operation
/// </summary>
Subsoil = 3, /// <summary>
/// The cultivate tool operation
/// </summary>
Cultivate = 4, /// <summary>
/// The level tool operation
/// </summary>
Level = 5, /// <summary>
/// The seed tool operation
/// </summary>
Seed = 6, /// <summary>
/// The fertilize tool operation
/// </summary>
Fertilize = 7, /// <summary>
/// The spray tool operation
/// </summary>
Spray = 8, /// <summary>
/// The harvest tool operation
/// </summary>
Harvest = 9 }
    /// <summary>
    /// The vehicle category enum
    /// </summary>
    public enum VehicleCategory { /// <summary>
/// The tractor vehicle category
/// </summary>
Tractor = 0, /// <summary>
/// The harvester vehicle category
/// </summary>
Harvester = 1, /// <summary>
/// The truck vehicle category
/// </summary>
Truck = 2 }
    /// <summary>
    /// The implement category enum
    /// </summary>
    public enum ImplementCategory { /// <summary>
/// The plow implement category
/// </summary>
Plow = 0, /// <summary>
/// The cultivator implement category
/// </summary>
Cultivator = 1, /// <summary>
/// The subsoiler implement category
/// </summary>
Subsoiler = 2, /// <summary>
/// The leveler implement category
/// </summary>
Leveler = 3, /// <summary>
/// The seeder implement category
/// </summary>
Seeder = 4, /// <summary>
/// The fertilizer implement category
/// </summary>
Fertilizer = 5, /// <summary>
/// The sprayer implement category
/// </summary>
Sprayer = 6, /// <summary>
/// The trailer implement category
/// </summary>
Trailer = 7, /// <summary>
/// The tanker implement category
/// </summary>
Tanker = 8, /// <summary>
/// The baler implement category
/// </summary>
Baler = 9, /// <summary>
/// The mower implement category
/// </summary>
Mower = 10, /// <summary>
/// The rake implement category
/// </summary>
Rake = 11, /// <summary>
/// The loader implement category
/// </summary>
Loader = 12, /// <summary>
/// The misc implement category
/// </summary>
Misc = 13 }
    /// <summary>
    /// The animal species enum
    /// </summary>
    public enum AnimalSpecies { /// <summary>
/// The cow animal species
/// </summary>
Cow = 0, /// <summary>
/// The sheep animal species
/// </summary>
Sheep = 1, /// <summary>
/// The pig animal species
/// </summary>
Pig = 2, /// <summary>
/// The chicken animal species
/// </summary>
Chicken = 3, /// <summary>
/// The goat animal species
/// </summary>
Goat = 4, /// <summary>
/// The horse animal species
/// </summary>
Horse = 5 }
    /// <summary>
    /// The building type enum
    /// </summary>
    public enum BuildingType { /// <summary>
/// The farmhouse building type
/// </summary>
Farmhouse = 0, /// <summary>
/// The garage building type
/// </summary>
Garage = 1, /// <summary>
/// The barn building type
/// </summary>
Barn = 2, /// <summary>
/// The silo building type
/// </summary>
Silo = 3, /// <summary>
/// The stable building type
/// </summary>
Stable = 4, /// <summary>
/// The coop building type
/// </summary>
Coop = 5, /// <summary>
/// The pigsty building type
/// </summary>
Pigsty = 6, /// <summary>
/// The sheepfold building type
/// </summary>
Sheepfold = 7, /// <summary>
/// The workshop building type
/// </summary>
Workshop = 8, /// <summary>
/// The mill building type
/// </summary>
Mill = 9, /// <summary>
/// The bakery building type
/// </summary>
Bakery = 10, /// <summary>
/// The dairy building type
/// </summary>
Dairy = 11, /// <summary>
/// The creamery building type
/// </summary>
Creamery = 12, /// <summary>
/// The feed factory building type
/// </summary>
FeedFactory = 13, /// <summary>
/// The oil plant building type
/// </summary>
OilPlant = 14, /// <summary>
/// The packaging building type
/// </summary>
Packaging = 15, /// <summary>
/// The winery building type
/// </summary>
Winery = 16, /// <summary>
/// The sawmill building type
/// </summary>
Sawmill = 17, /// <summary>
/// The warehouse building type
/// </summary>
Warehouse = 18, /// <summary>
/// The fuel tank building type
/// </summary>
FuelTank = 19, /// <summary>
/// The water tank building type
/// </summary>
WaterTank = 20, /// <summary>
/// The market building type
/// </summary>
Market = 21, /// <summary>
/// The cold room building type
/// </summary>
ColdRoom = 22 }
    /// <summary>
    /// The product category enum
    /// </summary>
    public enum ProductCategory { /// <summary>
/// The crop product category
/// </summary>
Crop = 0, /// <summary>
/// The seed product category
/// </summary>
Seed = 1, /// <summary>
/// The fertilizer product category
/// </summary>
Fertilizer = 2, /// <summary>
/// The fuel product category
/// </summary>
Fuel = 3, /// <summary>
/// The animal product product category
/// </summary>
AnimalProduct = 4, /// <summary>
/// The processed product category
/// </summary>
Processed = 5, /// <summary>
/// The animal feed product category
/// </summary>
AnimalFeed = 6, /// <summary>
/// The material product category
/// </summary>
Material = 7, /// <summary>
/// The pesticide product category
/// </summary>
Pesticide = 8, /// <summary>
/// The water product category
/// </summary>
Water = 9 }
    /// <summary>
    /// The worker role enum
    /// </summary>
    public enum WorkerRole { /// <summary>
/// The tractor operator worker role
/// </summary>
TractorOperator = 0, /// <summary>
/// The harvester operator worker role
/// </summary>
HarvesterOperator = 1, /// <summary>
/// The herder worker role
/// </summary>
Herder = 2, /// <summary>
/// The mechanic worker role
/// </summary>
Mechanic = 3, /// <summary>
/// The driver worker role
/// </summary>
Driver = 4, /// <summary>
/// The production manager worker role
/// </summary>
ProductionManager = 5, /// <summary>
/// The administrator worker role
/// </summary>
Administrator = 6 }
    /// <summary>
    /// The job type enum
    /// </summary>
    public enum JobType { /// <summary>
/// The plow job type
/// </summary>
Plow = 0, /// <summary>
/// The cultivate job type
/// </summary>
Cultivate = 1, /// <summary>
/// The seed job type
/// </summary>
Seed = 2, /// <summary>
/// The fertilize job type
/// </summary>
Fertilize = 3, /// <summary>
/// The spray job type
/// </summary>
Spray = 4, /// <summary>
/// The harvest job type
/// </summary>
Harvest = 5, /// <summary>
/// The transport job type
/// </summary>
Transport = 6, /// <summary>
/// The feed animals job type
/// </summary>
FeedAnimals = 7, /// <summary>
/// The clean facilities job type
/// </summary>
CleanFacilities = 8, /// <summary>
/// The process job type
/// </summary>
Process = 9, /// <summary>
/// The repair job type
/// </summary>
Repair = 10 }
    /// <summary>
    /// The contract status enum
    /// </summary>
    public enum ContractStatus { /// <summary>
/// The offered contract status
/// </summary>
Offered = 0, /// <summary>
/// The active contract status
/// </summary>
Active = 1, /// <summary>
/// The completed contract status
/// </summary>
Completed = 2, /// <summary>
/// The failed contract status
/// </summary>
Failed = 3 }
    /// <summary>
    /// The irrigation type enum
    /// </summary>
    public enum IrrigationType { /// <summary>
/// The none irrigation type
/// </summary>
None = 0, /// <summary>
/// The manual irrigation type
/// </summary>
Manual = 1, /// <summary>
/// The sprinkler irrigation type
/// </summary>
Sprinkler = 2, /// <summary>
/// The drip irrigation type
/// </summary>
Drip = 3 }
    /// <summary>
    /// The fertilizer type enum
    /// </summary>
    public enum FertilizerType { /// <summary>
/// The organic fertilizer type
/// </summary>
Organic = 0, /// <summary>
/// The mineral fertilizer type
/// </summary>
Mineral = 1, /// <summary>
/// The nitrogen fertilizer type
/// </summary>
Nitrogen = 2, /// <summary>
/// The phosphorus fertilizer type
/// </summary>
Phosphorus = 3, /// <summary>
/// The potassium fertilizer type
/// </summary>
Potassium = 4, /// <summary>
/// The liquid fertilizer type
/// </summary>
Liquid = 5 }
    /// <summary>
    /// The plot owner enum
    /// </summary>
    public enum PlotOwner { /// <summary>
/// The unclaimed plot owner
/// </summary>
Unclaimed = 0, /// <summary>
/// The player plot owner
/// </summary>
Player = 1, /// <summary>
/// The leased plot owner
/// </summary>
Leased = 2, /// <summary>
/// The npc plot owner
/// </summary>
Npc = 3, /// <summary>
/// The locked plot owner
/// </summary>
Locked = 4 }
    /// <summary>
    /// The land type enum
    /// </summary>
    public enum LandType { /// <summary>
/// The farmland land type
/// </summary>
Farmland = 0, /// <summary>
/// The pasture land type
/// </summary>
Pasture = 1, /// <summary>
/// The orchard land type
/// </summary>
Orchard = 2, /// <summary>
/// The paddy land type
/// </summary>
Paddy = 3 }
    /// <summary>
    /// The farm view mode enum
    /// </summary>
    public enum FarmViewMode { /// <summary>
/// The farm view farm view mode
/// </summary>
FarmView = 0, /// <summary>
/// The field view farm view mode
/// </summary>
FieldView = 1, /// <summary>
/// The vehicle view farm view mode
/// </summary>
VehicleView = 2, /// <summary>
/// The animal view farm view mode
/// </summary>
AnimalView = 3, /// <summary>
/// The management view farm view mode
/// </summary>
ManagementView = 4 }
    /// <summary>
    /// The farm screen enum
    /// </summary>
    public enum FarmScreen { /// <summary>
/// The main menu farm screen
/// </summary>
MainMenu, /// <summary>
/// The new game farm screen
/// </summary>
NewGame, /// <summary>
/// The load game farm screen
/// </summary>
LoadGame, /// <summary>
/// The settings farm screen
/// </summary>
Settings, /// <summary>
/// The credits farm screen
/// </summary>
Credits, /// <summary>
/// The game farm screen
/// </summary>
Game, /// <summary>
/// The management farm screen
/// </summary>
Management, /// <summary>
/// The map farm screen
/// </summary>
Map, /// <summary>
/// The market farm screen
/// </summary>
Market, /// <summary>
/// The vehicle shop farm screen
/// </summary>
VehicleShop, /// <summary>
/// The animals ui farm screen
/// </summary>
AnimalsUI, /// <summary>
/// The production ui farm screen
/// </summary>
ProductionUI, /// <summary>
/// The workers ui farm screen
/// </summary>
WorkersUI, /// <summary>
/// The contracts ui farm screen
/// </summary>
ContractsUI, /// <summary>
/// The build mode farm screen
/// </summary>
BuildMode, /// <summary>
/// The statistics farm screen
/// </summary>
Statistics }
    /// <summary>
    /// The farm event type enum
    /// </summary>
    public enum FarmEventType { /// <summary>
/// The menu farm event type
/// </summary>
Menu, /// <summary>
/// The purchase farm event type
/// </summary>
Purchase, /// <summary>
/// The sell farm event type
/// </summary>
Sell, /// <summary>
/// The build farm event type
/// </summary>
Build, /// <summary>
/// The field work farm event type
/// </summary>
FieldWork, /// <summary>
/// The harvest farm event type
/// </summary>
Harvest, /// <summary>
/// The plant farm event type
/// </summary>
Plant, /// <summary>
/// The animal farm event type
/// </summary>
Animal, /// <summary>
/// The product farm event type
/// </summary>
Product, /// <summary>
/// The weather farm event type
/// </summary>
Weather, /// <summary>
/// The contract farm event type
/// </summary>
Contract, /// <summary>
/// The mission farm event type
/// </summary>
Mission, /// <summary>
/// The error farm event type
/// </summary>
Error, /// <summary>
/// The hire farm event type
/// </summary>
Hire, /// <summary>
/// The repair farm event type
/// </summary>
Repair, /// <summary>
/// The save farm event type
/// </summary>
Save, /// <summary>
/// The level up farm event type
/// </summary>
LevelUp }

    /// <summary>
    /// The crop def class
    /// </summary>
    public sealed class CropDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The germination hours
        /// </summary>
        public float GerminationHours = 12f;
        /// <summary>
        /// The growth hours
        /// </summary>
        public float GrowthHours = 120f;
        /// <summary>
        /// The optimal temp min
        /// </summary>
        public float OptimalTempMin = 12f;
        /// <summary>
        /// The optimal temp max
        /// </summary>
        public float OptimalTempMax = 26f;
        /// <summary>
        /// The water need
        /// </summary>
        public float WaterNeed = 0.5f;
        /// <summary>
        /// The nutrient need
        /// </summary>
        public float NutrientNeed = 0.5f;
        /// <summary>
        /// The disease resistance
        /// </summary>
        public float DiseaseResistance = 0.5f;
        /// <summary>
        /// The weather resistance
        /// </summary>
        public float WeatherResistance = 0.5f;
        /// <summary>
        /// The base yield
        /// </summary>
        public float BaseYield = 120f;
        /// <summary>
        /// The sale price
        /// </summary>
        public float SalePrice = 8f;
        /// <summary>
        /// The seed cost
        /// </summary>
        public float SeedCost = 2.4f;
        /// <summary>
        /// The seed rate
        /// </summary>
        public float SeedRate = 0.25f; // kg seeds per area unit
        /// <summary>
        /// The summer
        /// </summary>
        public Season[] Seasons = { Season.Spring, Season.Summer };
        /// <summary>
        /// The grain
        /// </summary>
        public CropHarvestClass HarvestClass = CropHarvestClass.Grain;
        /// <summary>
        /// The unlock level
        /// </summary>
        public int UnlockLevel = 1;
    }

    /// <summary>
    /// The crop catalog class
    /// </summary>
    public static class CropCatalog
    {
        /// <summary>
        /// The vine
        /// </summary>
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
        /// <summary>
        /// Cs the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="germ">The germ</param>
        /// <param name="grow">The grow</param>
        /// <param name="tmin">The tmin</param>
        /// <param name="tmax">The tmax</param>
        /// <param name="water">The water</param>
        /// <param name="nut">The nut</param>
        /// <param name="disease">The disease</param>
        /// <param name="weather">The weather</param>
        /// <param name="yield">The yield</param>
        /// <param name="price">The price</param>
        /// <param name="seedCost">The seed cost</param>
        /// <param name="s1">The </param>
        /// <param name="s2">The </param>
        /// <param name="hc">The hc</param>
        /// <param name="unlock">The unlock</param>
        /// <returns>The crop def</returns>
        private static CropDef C(string id, string name, float germ, float grow, float tmin, float tmax, float water, float nut, float disease, float weather, float yield, float price, float seedCost, Season s1, Season s2, CropHarvestClass hc, int unlock)
        {
            return new CropDef { Id = id, Name = name, GerminationHours = germ, GrowthHours = grow, OptimalTempMin = tmin, OptimalTempMax = tmax, WaterNeed = water, NutrientNeed = nut, DiseaseResistance = disease, WeatherResistance = weather, BaseYield = yield, SalePrice = price, SeedCost = seedCost, Seasons = new[] { s1, s2 }, HarvestClass = hc, UnlockLevel = unlock };
        }
        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The crop def</returns>
        public static CropDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }

    /// <summary>
    /// The product def class
    /// </summary>
    public sealed class ProductDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The crop
        /// </summary>
        public ProductCategory Category = ProductCategory.Crop;
        /// <summary>
        /// The base price
        /// </summary>
        public float BasePrice = 1f;
        /// <summary>
        /// The weight kg
        /// </summary>
        public float WeightKg = 1f;
        /// <summary>
        /// The spoil hours
        /// </summary>
        public float SpoilHours = -1f;
        /// <summary>
        /// The feed value
        /// </summary>
        public float FeedValue;
        /// <summary>
        /// The stored in cold
        /// </summary>
        public bool StoredInCold;
        /// <summary>
        /// The organic eligible
        /// </summary>
        public bool OrganicEligible;
    }

    /// <summary>
    /// The product catalog class
    /// </summary>
    public static class ProductCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly Dictionary<string, ProductDef> Map = Build();
        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The product def</returns>
        public static ProductDef Get(string id) => id != null && Map.TryGetValue(id, out ProductDef d) ? d : null;
        /// <summary>
        /// Existses the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        public static bool Exists(string id) => id != null && Map.ContainsKey(id);
        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IEnumerable<ProductDef> All => Map.Values;
        /// <summary>
        /// Adds the m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="d">The </param>
        private static void Add(Dictionary<string, ProductDef> m, ProductDef d) => m[d.Id] = d;
        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The </returns>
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

    /// <summary>
    /// The vehicle def class
    /// </summary>
    public sealed class VehicleDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The tractor
        /// </summary>
        public VehicleCategory Category = VehicleCategory.Tractor;
        /// <summary>
        /// The power hp
        /// </summary>
        public float PowerHp = 60f;
        /// <summary>
        /// The max speed
        /// </summary>
        public float MaxSpeed = 8f;
        /// <summary>
        /// The weight kg
        /// </summary>
        public float WeightKg = 1800f;
        /// <summary>
        /// The fuel capacity
        /// </summary>
        public float FuelCapacity = 80f;
        /// <summary>
        /// The fuel use per hour
        /// </summary>
        public float FuelUsePerHour = 6f;
        /// <summary>
        /// The turn rate
        /// </summary>
        public float TurnRate = 1.7f;
        /// <summary>
        /// The cargo capacity kg
        /// </summary>
        public float CargoCapacityKg = 0f;
        /// <summary>
        /// The price
        /// </summary>
        public float Price = 20000f;
        /// <summary>
        /// The work speed
        /// </summary>
        public float WorkSpeed = 1.0f;
        /// <summary>
        /// The harvest
        /// </summary>
        public CropHarvestClass? HarvestClass;
        /// <summary>
        /// The maintenance cost
        /// </summary>
        public float MaintenanceCost = 600f;
    }

    /// <summary>
    /// The vehicle catalog class
    /// </summary>
    public static class VehicleCatalog
    {
        /// <summary>
        /// The 
        /// </summary>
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
        /// <summary>
        /// Vs the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="cat">The cat</param>
        /// <param name="power">The power</param>
        /// <param name="speed">The speed</param>
        /// <param name="weight">The weight</param>
        /// <param name="fuel">The fuel</param>
        /// <param name="use">The use</param>
        /// <param name="turn">The turn</param>
        /// <param name="cargo">The cargo</param>
        /// <param name="price">The price</param>
        /// <param name="work">The work</param>
        /// <param name="hc">The hc</param>
        /// <returns>The vehicle def</returns>
        private static VehicleDef V(string id, string name, int cat, float power, float speed, float weight, float fuel, float use, float turn, float cargo, float price, float work, CropHarvestClass? hc)
            => new VehicleDef { Id = id, Name = name, Category = (VehicleCategory)cat, PowerHp = power, MaxSpeed = speed, WeightKg = weight, FuelCapacity = fuel, FuelUsePerHour = use, TurnRate = turn, CargoCapacityKg = cargo, Price = price, WorkSpeed = work, HarvestClass = hc, MaintenanceCost = price * 0.018f };
        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The vehicle def</returns>
        public static VehicleDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }

    /// <summary>
    /// The implement def class
    /// </summary>
    public sealed class ImplementDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The plow
        /// </summary>
        public ImplementCategory Category = ImplementCategory.Plow;
        /// <summary>
        /// The required power
        /// </summary>
        public float RequiredPower = 30f;
        /// <summary>
        /// The working width
        /// </summary>
        public float WorkingWidth = 3f;
        /// <summary>
        /// The work speed
        /// </summary>
        public float WorkSpeed = 1f;
        /// <summary>
        /// The capacity kg
        /// </summary>
        public float CapacityKg = 0f;
        /// <summary>
        /// The price
        /// </summary>
        public float Price = 5000f;
        /// <summary>
        /// The plow
        /// </summary>
        public ToolOperation Operation = ToolOperation.Plow;
        /// <summary>
        /// The accepts seed
        /// </summary>
        public bool AcceptsSeed;
        /// <summary>
        /// The accepts fertilizer
        /// </summary>
        public bool AcceptsFertilizer;
        /// <summary>
        /// The accepts spray
        /// </summary>
        public bool AcceptsSpray;
        /// <summary>
        /// The accepts water
        /// </summary>
        public bool AcceptsWater;
        /// <summary>
        /// The road legal
        /// </summary>
        public bool RoadLegal = true;
    }

    /// <summary>
    /// The implement catalog class
    /// </summary>
    public static class ImplementCatalog
    {
        /// <summary>
        /// The none
        /// </summary>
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
        /// <summary>
        /// Is the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="cat">The cat</param>
        /// <param name="power">The power</param>
        /// <param name="width">The width</param>
        /// <param name="speed">The speed</param>
        /// <param name="cap">The cap</param>
        /// <param name="price">The price</param>
        /// <param name="op">The op</param>
        /// <param name="seed">The seed</param>
        /// <param name="fert">The fert</param>
        /// <param name="spray">The spray</param>
        /// <param name="water">The water</param>
        /// <param name="road">The road</param>
        /// <returns>The implement def</returns>
        private static ImplementDef I(string id, string name, ImplementCategory cat, float power, float width, float speed, float cap, float price, ToolOperation op, bool seed = false, bool fert = false, bool spray = false, bool water = false, bool road = true)
            => new ImplementDef { Id = id, Name = name, Category = cat, RequiredPower = power, WorkingWidth = width, WorkSpeed = speed, CapacityKg = cap, Price = price, Operation = op, AcceptsSeed = seed, AcceptsFertilizer = fert, AcceptsSpray = spray, AcceptsWater = water, RoadLegal = road };
        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The implement def</returns>
        public static ImplementDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }

    /// <summary>
    /// The animal def class
    /// </summary>
    public sealed class AnimalDef
    {
        /// <summary>
        /// The species
        /// </summary>
        public AnimalSpecies Species;
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Breed = string.Empty;
        /// <summary>
        /// The feed per day kg
        /// </summary>
        public float FeedPerDayKg = 12f;
        /// <summary>
        /// The water per day
        /// </summary>
        public float WaterPerDayL = 30f;
        /// <summary>
        /// The preferred feed
        /// </summary>
        public string PreferredFeed = "hay";
        /// <summary>
        /// The empty
        /// </summary>
        public string ProductId = string.Empty;
        /// <summary>
        /// The product per day
        /// </summary>
        public float ProductPerDay = 0f;
        /// <summary>
        /// The maturity days
        /// </summary>
        public int MaturityDays = 60;
        /// <summary>
        /// The gestation hours
        /// </summary>
        public float GestationHours = 100f;
        /// <summary>
        /// The buy price
        /// </summary>
        public float BuyPrice = 1200f;
        /// <summary>
        /// The sale price
        /// </summary>
        public float SalePrice = 900f;
        /// <summary>
        /// The space required
        /// </summary>
        public float SpaceRequired = 1f;
        /// <summary>
        /// The barn
        /// </summary>
        public BuildingType Housing = BuildingType.Barn;
        /// <summary>
        /// The lifespan days
        /// </summary>
        public float LifespanDays = 3000f;
    }

    /// <summary>
    /// The animal catalog class
    /// </summary>
    public static class AnimalCatalog
    {
        /// <summary>
        /// The stable
        /// </summary>
        public static readonly AnimalDef[] All =
        {
            A(AnimalSpecies.Cow, "cow", "Cow", "Holstein", 14f, 40f, "hay", "milk", 14f, 70, 240f, 1500f, 1100f, 1.0f, BuildingType.Stable, 3650f),
            A(AnimalSpecies.Sheep, "sheep", "Sheep", "Merino", 4f, 8f, "hay", "wool", 2.2f, 50, 130f, 260f, 190f, 0.5f, BuildingType.Sheepfold, 2800f),
            A(AnimalSpecies.Pig, "pig", "Pig", "Landrace", 6f, 14f, "animal_feed", "meat", 0f, 45, 110f, 280f, 210f, 0.6f, BuildingType.Pigsty, 2200f),
            A(AnimalSpecies.Chicken, "chicken", "Chicken", "Leghorn", 0.35f, 0.5f, "animal_feed", "eggs", 3.0f, 25, 24f, 28f, 18f, 0.15f, BuildingType.Coop, 1100f),
            A(AnimalSpecies.Goat, "goat", "Goat", "Alpine", 3.5f, 8f, "hay", "milk", 6f, 40, 140f, 320f, 240f, 0.5f, BuildingType.Stable, 2400f),
            A(AnimalSpecies.Horse, "horse", "Horse", "Quarter Horse", 7f, 18f, "hay", "", 0f, 90, 160f, 1800f, 1200f, 1.2f, BuildingType.Stable, 5000f)
        };
        /// <summary>
        /// As the sp
        /// </summary>
        /// <param name="sp">The sp</param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="breed">The breed</param>
        /// <param name="feed">The feed</param>
        /// <param name="water">The water</param>
        /// <param name="pref">The pref</param>
        /// <param name="prod">The prod</param>
        /// <param name="perDay">The per day</param>
        /// <param name="mature">The mature</param>
        /// <param name="gestation">The gestation</param>
        /// <param name="buy">The buy</param>
        /// <param name="sell">The sell</param>
        /// <param name="space">The space</param>
        /// <param name="housing">The housing</param>
        /// <param name="life">The life</param>
        /// <returns>The animal def</returns>
        private static AnimalDef A(AnimalSpecies sp, string id, string name, string breed, float feed, float water, string pref, string prod, float perDay, int mature, float gestation, float buy, float sell, float space, BuildingType housing, float life)
            => new AnimalDef { Species = sp, Id = id, Name = name, Breed = breed, FeedPerDayKg = feed, WaterPerDayL = water, PreferredFeed = pref, ProductId = prod, ProductPerDay = perDay, MaturityDays = mature, GestationHours = gestation, BuyPrice = buy, SalePrice = sell, SpaceRequired = space, Housing = housing, LifespanDays = life };
        /// <summary>
        /// Gets the sp
        /// </summary>
        /// <param name="sp">The sp</param>
        /// <returns>The animal def</returns>
        public static AnimalDef Get(AnimalSpecies sp) => All.First(a => a.Species == sp);
        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The animal def</returns>
        public static AnimalDef Get(string id) => All.FirstOrDefault(a => a.Id == id);
    }

    /// <summary>
    /// The building def class
    /// </summary>
    public sealed class BuildingDef
    {
        /// <summary>
        /// The type
        /// </summary>
        public BuildingType Type;
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The category
        /// </summary>
        public string Category = "Facility";
        /// <summary>
        /// The cost
        /// </summary>
        public float Cost = 10000f;
        /// <summary>
        /// The build hours
        /// </summary>
        public float BuildHours = 24f;
        /// <summary>
        /// The storage kg
        /// </summary>
        public float StorageKg = 0f;
        /// <summary>
        /// The refrigerated
        /// </summary>
        public bool Refrigerated;
        /// <summary>
        /// The animal capacity
        /// </summary>
        public int AnimalCapacity;
        /// <summary>
        /// The houses species
        /// </summary>
        public AnimalSpecies? HousesSpecies;
        /// <summary>
        /// The is facility
        /// </summary>
        public bool IsFacility;
        /// <summary>
        /// The daily upkeep
        /// </summary>
        public float DailyUpkeep = 0f;
    }

    /// <summary>
    /// The building catalog class
    /// </summary>
    public static class BuildingCatalog
    {
        /// <summary>
        /// The cold
        /// </summary>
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
        /// <summary>
        /// Bs the t
        /// </summary>
        /// <param name="t">The </param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="cat">The cat</param>
        /// <param name="cost">The cost</param>
        /// <param name="hours">The hours</param>
        /// <param name="storage">The storage</param>
        /// <param name="animals">The animals</param>
        /// <param name="species">The species</param>
        /// <param name="upkeep">The upkeep</param>
        /// <param name="cold">The cold</param>
        /// <returns>The building def</returns>
        private static BuildingDef B(BuildingType t, string id, string name, string cat, float cost, float hours, float storage, int animals, AnimalSpecies? species, float upkeep, bool cold = false)
            => new BuildingDef { Type = t, Id = id, Name = name, Category = cat, Cost = cost, BuildHours = hours, StorageKg = storage, AnimalCapacity = animals, HousesSpecies = species, IsFacility = cat == "Industry" || cat == "Facility", DailyUpkeep = upkeep, Refrigerated = cold || t == BuildingType.Dairy || t == BuildingType.Creamery };
        /// <summary>
        /// Gets the t
        /// </summary>
        /// <param name="t">The </param>
        /// <returns>The building def</returns>
        public static BuildingDef Get(BuildingType t) => All.First(b => b.Type == t);
    }

    /// <summary>
    /// The recipe def class
    /// </summary>
    public sealed class RecipeDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The building
        /// </summary>
        public BuildingType Building;
        /// <summary>
        /// The dictionary
        /// </summary>
        public Dictionary<string, double> Inputs = new Dictionary<string, double>();
        /// <summary>
        /// The dictionary
        /// </summary>
        public Dictionary<string, double> Outputs = new Dictionary<string, double>();
        /// <summary>
        /// The hours
        /// </summary>
        public float Hours = 2f;
        /// <summary>
        /// The cost per batch
        /// </summary>
        public float CostPerBatch = 20f;
        /// <summary>
        /// The energy per hour
        /// </summary>
        public float EnergyPerHour = 2f;
    }

    /// <summary>
    /// The recipe catalog class
    /// </summary>
    public static class RecipeCatalog
    {
        /// <summary>
        /// The 
        /// </summary>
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
        /// <summary>
        /// Hs the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="q">The </param>
        /// <returns>A dictionary of string and double</returns>
        private static Dictionary<string, double> H(string id, double q) => new Dictionary<string, double> { [id] = q };
        /// <summary>
        /// Hs the 2 using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="qa">The qa</param>
        /// <param name="b">The </param>
        /// <param name="qb">The qb</param>
        /// <returns>A dictionary of string and double</returns>
        private static Dictionary<string, double> H2(string a, double qa, string b, double qb) => new Dictionary<string, double> { [a] = qa, [b] = qb };
        /// <summary>
        /// Rs the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="b">The </param>
        /// <param name="input">The input</param>
        /// <param name="output">The output</param>
        /// <param name="hours">The hours</param>
        /// <param name="cost">The cost</param>
        /// <returns>The recipe def</returns>
        private static RecipeDef R(string id, string name, BuildingType b, Dictionary<string, double> input, Dictionary<string, double> output, float hours, float cost)
            => new RecipeDef { Id = id, Name = name, Building = b, Inputs = input, Outputs = output, Hours = hours, CostPerBatch = cost };
        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The recipe def</returns>
        public static RecipeDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
        /// <summary>
        /// Fors the building using the specified b
        /// </summary>
        /// <param name="b">The </param>
        /// <returns>A list of recipe def</returns>
        public static List<RecipeDef> ForBuilding(BuildingType b) => All.Where(r => r.Building == b).ToList();
    }

    /// <summary>
    /// The buyer def class
    /// </summary>
    public sealed class BuyerDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The price multiplier
        /// </summary>
        public float PriceMultiplier = 1f;
        /// <summary>
        /// The crop
        /// </summary>
        public ProductCategory Preferred = ProductCategory.Crop;
        /// <summary>
        /// The demand bias
        /// </summary>
        public float DemandBias = 1f;
        /// <summary>
        /// The reputation start
        /// </summary>
        public float ReputationStart = 20f;
    }

    /// <summary>
    /// The buyer catalog class
    /// </summary>
    public static class BuyerCatalog
    {
        /// <summary>
        /// The demand bias
        /// </summary>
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
        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The buyer def</returns>
        public static BuyerDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return All[0];
        }
    }

    /// <summary>
    /// The challenge def class
    /// </summary>
    public sealed class ChallengeDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The days
        /// </summary>
        public int Days = 360;
        /// <summary>
        /// The target profit
        /// </summary>
        public double TargetProfit = 50000;
        /// <summary>
        /// The target animals
        /// </summary>
        public int TargetAnimals = 0;
        /// <summary>
        /// The target product
        /// </summary>
        public double TargetProduct = 0;
        /// <summary>
        /// The empty
        /// </summary>
        public string TargetProductId = string.Empty;
        /// <summary>
        /// The organic required
        /// </summary>
        public bool OrganicRequired;
        /// <summary>
        /// The limited machinery
        /// </summary>
        public bool LimitedMachinery;
        /// <summary>
        /// The drought
        /// </summary>
        public bool Drought;
    }

    /// <summary>
    /// The challenge catalog class
    /// </summary>
    public static class ChallengeCatalog
    {
        /// <summary>
        /// The organic required
        /// </summary>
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

    /// <summary>
    /// The farm settings class
    /// </summary>
    public sealed class FarmSettings
    {
        /// <summary>
        /// The music volume
        /// </summary>
        public int MusicVolume = 55;
        /// <summary>
        /// The sfx volume
        /// </summary>
        public int SfxVolume = 72;
        /// <summary>
        /// The music enabled
        /// </summary>
        public bool MusicEnabled = true;
        /// <summary>
        /// The sfx enabled
        /// </summary>
        public bool SfxEnabled = true;
        /// <summary>
        /// The time scale
        /// </summary>
        public float TimeScale = 1f;
        /// <summary>
        /// The show hud
        /// </summary>
        public bool ShowHud = true;
        /// <summary>
        /// The show particles
        /// </summary>
        public bool ShowParticles = true;
        /// <summary>
        /// The auto save
        /// </summary>
        public bool AutoSave = true;
        /// <summary>
        /// The edge pan
        /// </summary>
        public bool EdgePan = true;
        /// <summary>
        /// Sanitizes this instance
        /// </summary>
        public void Sanitize()
        {
            MusicVolume = Math.Max(0, Math.Min(100, MusicVolume));
            SfxVolume = Math.Max(0, Math.Min(100, SfxVolume));
            TimeScale = Math.Max(0.25f, Math.Min(8f, TimeScale));
        }
    }

    /// <summary>
    /// The farm options class
    /// </summary>
    public sealed class FarmOptions
    {
        /// <summary>
        /// The farm name
        /// </summary>
        public string FarmName = "Oak Valley Farm";
        /// <summary>
        /// The career
        /// </summary>
        public FarmMode Mode = FarmMode.Career;
        /// <summary>
        /// The starting money
        /// </summary>
        public double StartingMoney = 30000;
        /// <summary>
        /// The time minutes per second
        /// </summary>
        public float TimeMinutesPerSecond = 4f;
        /// <summary>
        /// The difficulty
        /// </summary>
        public float Difficulty = 1f;
        /// <summary>
        /// The animals enabled
        /// </summary>
        public bool AnimalsEnabled = true;
        /// <summary>
        /// The weather enabled
        /// </summary>
        public bool WeatherEnabled = true;
        /// <summary>
        /// The realistic rules
        /// </summary>
        public bool RealisticRules;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChallengeId = string.Empty;
        /// <summary>
        /// The custom map size
        /// </summary>
        public int CustomMapSize = 96;
        /// <summary>
        /// The list
        /// </summary>
        public List<string> StartingCrops = new List<string> { "wheat", "corn" };

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The farm options</returns>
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

    /// <summary>
    /// The farm event class
    /// </summary>
    public sealed class FarmEvent
    {
        /// <summary>
        /// The type
        /// </summary>
        public FarmEventType Type;
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The value
        /// </summary>
        public double Value;
    }

    /// <summary>
    /// The farm math class
    /// </summary>
    public static class FarmMath
    {
        /// <summary>
        /// Clamps the v
        /// </summary>
        /// <param name="v">The </param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        public static float Clamp(float v, float a, float b) => Math.Max(a, Math.Min(b, v));
        /// <summary>
        /// Clamps the v
        /// </summary>
        /// <param name="v">The </param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The double</returns>
        public static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
        /// <summary>
        /// Clamps the 01 using the specified v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The float</returns>
        public static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
        /// <summary>
        /// Moves the towards using the specified cur
        /// </summary>
        /// <param name="cur">The cur</param>
        /// <param name="target">The target</param>
        /// <param name="delta">The delta</param>
        /// <returns>The float</returns>
        public static float MoveTowards(float cur, float target, float delta) => Math.Abs(target - cur) <= delta ? target : cur + Math.Sign(target - cur) * delta;
    }
}
