// --------------------------------------------------------------------------
//  File:FarmState.cs
//  Alis: FARMING SIMULATOR - serializable farm world state: time, weather, parcels, buildings, storages, vehicles, animals, workers, market, contracts, missions and ledger
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The storage class
    /// </summary>
    public sealed class Storage
    {
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "Storage";
        /// <summary>
        /// The capacity kg
        /// </summary>
        public float CapacityKg = 1000f;
        /// <summary>
        /// The refrigerated
        /// </summary>
        public bool Refrigerated;
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, double> Contents = new Dictionary<string, double>(StringComparer.Ordinal);

        /// <summary>
        /// Gets the value of the used kg
        /// </summary>
        public float UsedKg
        {
            get
            {
                double total = 0;
                foreach (KeyValuePair<string, double> kv in Contents)
                {
                    ProductDef def = ProductCatalog.Get(kv.Key);
                    total += kv.Value * (def != null ? def.WeightKg : 1f);
                }
                return (float)total;
            }
        }
        /// <summary>
        /// Gets the value of the free kg
        /// </summary>
        public float FreeKg => Math.Max(0f, CapacityKg - UsedKg);
        /// <summary>
        /// Amounts the product id
        /// </summary>
        /// <param name="productId">The product id</param>
        /// <returns>The double</returns>
        public double Amount(string productId) => Contents.TryGetValue(productId, out double v) ? v : 0.0;

        /// <summary>
        /// Adds the product id
        /// </summary>
        /// <param name="productId">The product id</param>
        /// <param name="amount">The amount</param>
        /// <returns>The can add</returns>
        public double Add(string productId, double amount)
        {
            if (string.IsNullOrEmpty(productId) || amount <= 0) return 0;
            ProductDef def = ProductCatalog.Get(productId);
            float weight = def != null ? def.WeightKg : 1f;
            if (weight <= 0.0001f) weight = 0.001f;
            double canAdd = Math.Min(amount, FreeKg / weight);
            if (canAdd <= 0.00001) return 0;
            Contents[productId] = Amount(productId) + canAdd;
            return canAdd;
        }

        /// <summary>
        /// Takes the product id
        /// </summary>
        /// <param name="productId">The product id</param>
        /// <param name="amount">The amount</param>
        /// <returns>The taken</returns>
        public double Take(string productId, double amount)
        {
            double have = Amount(productId);
            double taken = Math.Min(have, Math.Max(0, amount));
            if (taken <= 0) return 0;
            double left = have - taken;
            if (left <= 0.00001) Contents.Remove(productId); else Contents[productId] = left;
            return taken;
        }
        /// <summary>
        /// Gets the value of the stack count
        /// </summary>
        public int StackCount => Contents.Count;
    }

    /// <summary>
    /// The parcel class
    /// </summary>
    public sealed class Parcel
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "Parcel";
        /// <summary>
        /// The height
        /// </summary>
        public int X, Y, Width, Height; // map tile rectangle
        /// <summary>
        /// The unclaimed
        /// </summary>
        public PlotOwner Owner = PlotOwner.Unclaimed;
        /// <summary>
        /// The farmland
        /// </summary>
        public LandType LandType = LandType.Farmland;
        /// <summary>
        /// The surface
        /// </summary>
        public float Surface = 1f; // relative area multiplier
        /// <summary>
        /// The purchase price
        /// </summary>
        public float PurchasePrice = 15000f;
        /// <summary>
        /// The lease per day
        /// </summary>
        public float LeasePerDay = 80f;
        /// <summary>
        /// The tax per year
        /// </summary>
        public float TaxPerYear = 400f;
        /// <summary>
        /// The slope
        /// </summary>
        public float Slope = 0.08f;
        /// <summary>
        /// The soil quality
        /// </summary>
        public float SoilQuality = 0.72f;
        /// <summary>
        /// The moisture
        /// </summary>
        public float Moisture = 0.55f;
        /// <summary>
        /// The nitrogen
        /// </summary>
        public float Nitrogen = 0.55f;
        /// <summary>
        /// The phosphorus
        /// </summary>
        public float Phosphorus = 0.5f;
        /// <summary>
        /// The potassium
        /// </summary>
        public float Potassium = 0.55f;
        /// <summary>
        /// The organic matter
        /// </summary>
        public float OrganicMatter = 0.5f;
        /// <summary>
        /// The compaction
        /// </summary>
        public float Compaction = 0.18f;
        /// <summary>
        /// The acidity
        /// </summary>
        public float Acidity = 6.6f;
        /// <summary>
        /// The weeds
        /// </summary>
        public float Weeds = 0.15f;
        /// <summary>
        /// The pests
        /// </summary>
        public float Pests = 0.05f;
        /// <summary>
        /// The disease
        /// </summary>
        public float Disease = 0.04f;
        /// <summary>
        /// The chemical load
        /// </summary>
        public float ChemicalLoad = 0f;
        /// <summary>
        /// The contamination
        /// </summary>
        public float Contamination = 0f;
        /// <summary>
        /// The weather damage
        /// </summary>
        public float WeatherDamage = 0f;
        /// <summary>
        /// The growth damage
        /// </summary>
        public float GrowthDamage = 0f;
        /// <summary>
        /// The water stress
        /// </summary>
        public float WaterStress = 0f;
        /// <summary>
        /// The excess water
        /// </summary>
        public float ExcessWater = 0f;
        /// <summary>
        /// The subsoiled
        /// </summary>
        public bool Subsoiled;
        /// <summary>
        /// The leveled
        /// </summary>
        public bool Leveled;
        /// <summary>
        /// The unprepared
        /// </summary>
        public CropStage Stage = CropStage.Unprepared;
        /// <summary>
        /// The empty
        /// </summary>
        public string CropId = string.Empty;
        /// <summary>
        /// The growth hours
        /// </summary>
        public float GrowthHours;
        /// <summary>
        /// The care hours
        /// </summary>
        public float CareHours;
        /// <summary>
        /// The moisture sum hours
        /// </summary>
        public float MoistureSumHours;
        /// <summary>
        /// The nutrient sum hours
        /// </summary>
        public float NutrientSumHours;
        /// <summary>
        /// The temperature stress hours
        /// </summary>
        public float TemperatureStressHours;
        /// <summary>
        /// The work progress
        /// </summary>
        public float WorkProgress;
        /// <summary>
        /// The coverage
        /// </summary>
        public float Coverage;
        /// <summary>
        /// Gets the value of the ready to harvest
        /// </summary>
        public bool ReadyToHarvest => Stage == CropStage.ReadyHarvest || Stage == CropStage.Mature;
        /// <summary>
        /// The harvested yield
        /// </summary>
        public float HarvestedYield;
        /// <summary>
        /// The harvested quality
        /// </summary>
        public float HarvestedQuality = 1f;
        /// <summary>
        /// The crop age
        /// </summary>
        public int CropAge;
        /// <summary>
        /// The list
        /// </summary>
        public List<string> RotationHistory = new List<string>();
        /// <summary>
        /// The rotation bonus
        /// </summary>
        public float RotationBonus;
        /// <summary>
        /// The none
        /// </summary>
        public IrrigationType Irrigation = IrrigationType.None;
        /// <summary>
        /// The organic
        /// </summary>
        public bool Organic;
        /// <summary>
        /// The total produced
        /// </summary>
        public float TotalProduced;
        /// <summary>
        /// The last yield
        /// </summary>
        public float LastYield;
        /// <summary>
        /// The first plant day
        /// </summary>
        public float FirstPlantDay;
        /// <summary>
        /// The last harvest season
        /// </summary>
        public int LastHarvestSeason = -1;
        /// <summary>
        /// Clones the for save
        /// </summary>
        /// <returns>The parcel</returns>
        public Parcel CloneForSave() => (Parcel)MemberwiseClone();
    }

    /// <summary>
    /// The building instance class
    /// </summary>
    public sealed class BuildingInstance
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The type
        /// </summary>
        public BuildingType Type;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The rotation
        /// </summary>
        public float Rotation;
        /// <summary>
        /// The completed
        /// </summary>
        public bool Completed = true;
        /// <summary>
        /// The build progress hours
        /// </summary>
        public float BuildProgressHours;
        /// <summary>
        /// The level
        /// </summary>
        public int Level = 1;
        /// <summary>
        /// The storage
        /// </summary>
        public Storage Storage = new Storage();
        /// <summary>
        /// The empty
        /// </summary>
        public string ActiveRecipeId = string.Empty;
        /// <summary>
        /// The production progress hours
        /// </summary>
        public float ProductionProgressHours;
        /// <summary>
        /// The auto produce
        /// </summary>
        public bool AutoProduce = true;
        /// <summary>
        /// The condition
        /// </summary>
        public float Condition = 1f;
        /// <summary>
        /// The cleanliness
        /// </summary>
        public float Cleanliness = 1f;
        /// <summary>
        /// The xp
        /// </summary>
        public float Xp;
        /// <summary>
        /// The produced count
        /// </summary>
        public int ProducedCount;
    }

    /// <summary>
    /// The implement instance class
    /// </summary>
    public sealed class ImplementInstance
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The empty
        /// </summary>
        public string DefId = string.Empty;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The attached vehicle id
        /// </summary>
        public int AttachedVehicleId = -1;
        /// <summary>
        /// The empty
        /// </summary>
        public string LoadedProductId = string.Empty;
        /// <summary>
        /// The loaded kg
        /// </summary>
        public double LoadedKg;
        /// <summary>
        /// The condition
        /// </summary>
        public float Condition = 1f;
        /// <summary>
        /// The hours used
        /// </summary>
        public float HoursUsed;
        /// <summary>
        /// The working
        /// </summary>
        public bool Working;
        /// <summary>
        /// The lowered
        /// </summary>
        public bool Lowered;
    }

    /// <summary>
    /// The vehicle instance class
    /// </summary>
    public sealed class VehicleInstance
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The empty
        /// </summary>
        public string DefId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The category
        /// </summary>
        public VehicleCategory Category;
        /// <summary>
        /// The steering
        /// </summary>
        public float X, Y, Angle, Speed, Steering;
        /// <summary>
        /// The fuel
        /// </summary>
        public float Fuel = 50f;
        /// <summary>
        /// The fuel capacity
        /// </summary>
        public float FuelCapacity = 80f;
        /// <summary>
        /// The electrical
        /// </summary>
        public float Engine = 1f, Transmission = 1f, Tyres = 1f, Hydraulic = 1f, Electrical = 1f;
        /// <summary>
        /// The hours
        /// </summary>
        public float Hours;
        /// <summary>
        /// The attached implement id
        /// </summary>
        public int AttachedImplementId = -1;
        /// <summary>
        /// The storage
        /// </summary>
        public Storage Cargo = new Storage();
        /// <summary>
        /// The odometer
        /// </summary>
        public float Odometer;
        /// <summary>
        /// The engine on
        /// </summary>
        public bool EngineOn;
        /// <summary>
        /// The damaged
        /// </summary>
        public bool Damaged;
        /// <summary>
        /// The work speed scale
        /// </summary>
        public float WorkSpeedScale = 1f;

        /// <summary>
        /// Gets the value of the overall condition
        /// </summary>
        public float OverallCondition => (Engine + Transmission + Tyres + Hydraulic + Electrical) / 5f;
        /// <summary>
        /// Gets the value of the is tractor
        /// </summary>
        public bool IsTractor => Category == VehicleCategory.Tractor;
        /// <summary>
        /// Gets the value of the is harvester
        /// </summary>
        public bool IsHarvester => Category == VehicleCategory.Harvester;
        /// <summary>
        /// Gets the value of the is truck
        /// </summary>
        public bool IsTruck => Category == VehicleCategory.Truck;
    }

    /// <summary>
    /// The animal class
    /// </summary>
    public sealed class Animal
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The species
        /// </summary>
        public AnimalSpecies Species;
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "Animal";
        /// <summary>
        /// The empty
        /// </summary>
        public string Breed = string.Empty;
        /// <summary>
        /// The age days
        /// </summary>
        public float AgeDays;
        /// <summary>
        /// The weight kg
        /// </summary>
        public float WeightKg;
        /// <summary>
        /// The health
        /// </summary>
        public float Health = 1f;
        /// <summary>
        /// The hunger
        /// </summary>
        public float Hunger;
        /// <summary>
        /// The thirst
        /// </summary>
        public float Thirst;
        /// <summary>
        /// The happiness
        /// </summary>
        public float Happiness = 0.75f;
        /// <summary>
        /// The productivity
        /// </summary>
        public float Productivity;
        /// <summary>
        /// The female
        /// </summary>
        public bool Female = true;
        /// <summary>
        /// The pregnant
        /// </summary>
        public bool Pregnant;
        /// <summary>
        /// The pregnancy hours
        /// </summary>
        public float PregnancyHours;
        /// <summary>
        /// The lactation hours
        /// </summary>
        public float LactationHours;
        /// <summary>
        /// The produced today
        /// </summary>
        public bool ProducedToday;
        /// <summary>
        /// The value
        /// </summary>
        public float Value;
        /// <summary>
        /// The sickness
        /// </summary>
        public float Sickness;
        /// <summary>
        /// The empty
        /// </summary>
        public string LastProductId = string.Empty;
        /// <summary>
        /// The days since product
        /// </summary>
        public float DaysSinceProduct;
        /// <summary>
        /// Gets the value of the is adult
        /// </summary>
        public bool IsAdult => AgeDays >= AnimalCatalog.Get(Species).MaturityDays;
    }

    /// <summary>
    /// The worker class
    /// </summary>
    public sealed class Worker
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The role
        /// </summary>
        public WorkerRole Role;
        /// <summary>
        /// The salary per day
        /// </summary>
        public double SalaryPerDay = 90;
        /// <summary>
        /// The skill
        /// </summary>
        public float Skill = 0.6f;
        /// <summary>
        /// The experience
        /// </summary>
        public float Experience;
        /// <summary>
        /// The fatigue
        /// </summary>
        public float Fatigue;
        /// <summary>
        /// The precision
        /// </summary>
        public float Precision = 0.7f;
        /// <summary>
        /// The empty
        /// </summary>
        public string Specialty = string.Empty;
        /// <summary>
        /// The hired
        /// </summary>
        public bool Hired;
        /// <summary>
        /// The busy
        /// </summary>
        public bool Busy;
        /// <summary>
        /// The plow
        /// </summary>
        public JobType Job = JobType.Plow;
        /// <summary>
        /// The job parcel id
        /// </summary>
        public int JobParcelId = -1;
        /// <summary>
        /// The job vehicle id
        /// </summary>
        public int JobVehicleId = -1;
        /// <summary>
        /// The job implement id
        /// </summary>
        public int JobImplementId = -1;
        /// <summary>
        /// The job progress hours
        /// </summary>
        public float JobProgressHours;
        /// <summary>
        /// The job duration hours
        /// </summary>
        public float JobDurationHours;
        /// <summary>
        /// The empty
        /// </summary>
        public string JobCropId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string JobProductId = string.Empty;
        /// <summary>
        /// The job amount
        /// </summary>
        public double JobAmount;
        /// <summary>
        /// The priority
        /// </summary>
        public int Priority = 1;
    }

    /// <summary>
    /// The supply contract class
    /// </summary>
    public sealed class SupplyContract
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The empty
        /// </summary>
        public string BuyerId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ProductId = string.Empty;
        /// <summary>
        /// The quantity
        /// </summary>
        public double Quantity;
        /// <summary>
        /// The delivered
        /// </summary>
        public double Delivered;
        /// <summary>
        /// The price per unit
        /// </summary>
        public double PricePerUnit;
        /// <summary>
        /// The deadline day
        /// </summary>
        public int DeadlineDay;
        /// <summary>
        /// The penalty
        /// </summary>
        public double Penalty;
        /// <summary>
        /// The bonus
        /// </summary>
        public double Bonus;
        /// <summary>
        /// The offered
        /// </summary>
        public ContractStatus Status = ContractStatus.Offered;
        /// <summary>
        /// The created day
        /// </summary>
        public int CreatedDay;
    }

    /// <summary>
    /// The mission def class
    /// </summary>
    public sealed class MissionDef
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The empty
        /// </summary>
        public string Title = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Objective = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ProductId = string.Empty;
        /// <summary>
        /// The target
        /// </summary>
        public double Target;
        /// <summary>
        /// The progress
        /// </summary>
        public double Progress;
        /// <summary>
        /// The reward
        /// </summary>
        public double Reward;
        /// <summary>
        /// The reputation reward
        /// </summary>
        public double ReputationReward = 5;
        /// <summary>
        /// The deadline day
        /// </summary>
        public int DeadlineDay;
        /// <summary>
        /// The completed
        /// </summary>
        public bool Completed;
        /// <summary>
        /// The failed
        /// </summary>
        public bool Failed;
        /// <summary>
        /// The accepted
        /// </summary>
        public bool Accepted;
        /// <summary>
        /// The 
        /// </summary>
        public int X;
        /// <summary>
        /// The 
        /// </summary>
        public int Y;
    }

    /// <summary>
    /// The market state class
    /// </summary>
    public sealed class MarketState
    {
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, double> PriceFactors = new Dictionary<string, double>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, double> Supply = new Dictionary<string, double>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, double> Demand = new Dictionary<string, double>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, double> BuyerReputation = new Dictionary<string, double>(StringComparer.Ordinal);
        /// <summary>
        /// The list
        /// </summary>
        public List<string> News = new List<string>();
        /// <summary>
        /// The market index
        /// </summary>
        public double MarketIndex = 1.0;
        /// <summary>
        /// The last event day
        /// </summary>
        public int LastEventDay = -1;
    }

    /// <summary>
    /// The ledger entry class
    /// </summary>
    public sealed class LedgerEntry
    {
        /// <summary>
        /// The day
        /// </summary>
        public int Day;
        /// <summary>
        /// The empty
        /// </summary>
        public string Category = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The amount
        /// </summary>
        public double Amount; // positive income, negative expense
    }

    /// <summary>
    /// The weather state class
    /// </summary>
    public sealed class WeatherState
    {
        /// <summary>
        /// The clear
        /// </summary>
        public WeatherKind Current = WeatherKind.Clear;
        /// <summary>
        /// The temperature
        /// </summary>
        public float TemperatureC = 18f;
        /// <summary>
        /// The rain
        /// </summary>
        public float Rain;
        /// <summary>
        /// The wind
        /// </summary>
        public float Wind;
        /// <summary>
        /// The hail damage
        /// </summary>
        public float HailDamage;
        /// <summary>
        /// The frost risk
        /// </summary>
        public float FrostRisk;
        /// <summary>
        /// The drought
        /// </summary>
        public float Drought;
        /// <summary>
        /// The forecast days
        /// </summary>
        public int ForecastDays = 3;
        /// <summary>
        /// The weather kind
        /// </summary>
        public List<WeatherKind> Forecast = new List<WeatherKind>();
        /// <summary>
        /// The last updated day
        /// </summary>
        public int LastUpdatedDay = -1;
    }

    /// <summary>
    /// The farm time state class
    /// </summary>
    public sealed class FarmTimeState
    {
        /// <summary>
        /// The total minutes
        /// </summary>
        public double TotalMinutes = 6 * 60; // start day 1 06:00
        /// <summary>
        /// Gets the value of the day
        /// </summary>
        public int Day => (int)Math.Floor(TotalMinutes / 1440.0) + 1;
        /// <summary>
        /// Gets the value of the hour
        /// </summary>
        public int Hour => (int)Math.Floor((TotalMinutes % 1440.0) / 60.0);
        /// <summary>
        /// Gets the value of the minute
        /// </summary>
        public int Minute => (int)Math.Floor(TotalMinutes % 60.0);
        /// <summary>
        /// The days per season
        /// </summary>
        public const int DaysPerSeason = 84;
        /// <summary>
        /// The days per year
        /// </summary>
        public const int DaysPerYear = 336;
        /// <summary>
        /// Gets the value of the year
        /// </summary>
        public int Year => ((Day - 1) / DaysPerYear) + 1;
        /// <summary>
        /// Gets the value of the day of year
        /// </summary>
        public int DayOfYear => ((Day - 1) % DaysPerYear);
        /// <summary>
        /// Gets the value of the season
        /// </summary>
        public Season Season => (Season)(DayOfYear / DaysPerSeason % 4);
        /// <summary>
        /// Gets the value of the day fraction
        /// </summary>
        public float DayFraction => (float)((TotalMinutes % 1440.0) / 1440.0);
        /// <summary>
        /// Formats the clock
        /// </summary>
        /// <returns>The string</returns>
        public string FormatClock() => Hour.ToString("00") + ":" + Minute.ToString("00");
    }

    /// <summary>
    /// The farm world class
    /// </summary>
    public sealed class FarmWorld
    {
        /// <summary>
        /// The map width
        /// </summary>
        public int Width = FarmConstants.MapWidth;
        /// <summary>
        /// The map height
        /// </summary>
        public int Height = FarmConstants.MapHeight;
        /// <summary>
        /// The seed
        /// </summary>
        public int Seed = 20260417;
        /// <summary>
        /// The rng state
        /// </summary>
        public ulong RngState = 20260417UL;
        /// <summary>
        /// The farm name
        /// </summary>
        public string FarmName = "Oak Valley Farm";
        /// <summary>
        /// The career
        /// </summary>
        public FarmMode Mode = FarmMode.Career;
        /// <summary>
        /// The farm options
        /// </summary>
        public FarmOptions Options = new FarmOptions();
        /// <summary>
        /// The farm time state
        /// </summary>
        public FarmTimeState Time = new FarmTimeState();
        /// <summary>
        /// The weather state
        /// </summary>
        public WeatherState Weather = new WeatherState();
        /// <summary>
        /// The market state
        /// </summary>
        public MarketState Market = new MarketState();
        /// <summary>
        /// The parcel
        /// </summary>
        public List<Parcel> Parcels = new List<Parcel>();
        /// <summary>
        /// The building instance
        /// </summary>
        public List<BuildingInstance> Buildings = new List<BuildingInstance>();
        /// <summary>
        /// The vehicle instance
        /// </summary>
        public List<VehicleInstance> Vehicles = new List<VehicleInstance>();
        /// <summary>
        /// The implement instance
        /// </summary>
        public List<ImplementInstance> Implements = new List<ImplementInstance>();
        /// <summary>
        /// The animal
        /// </summary>
        public List<Animal> Animals = new List<Animal>();
        /// <summary>
        /// The worker
        /// </summary>
        public List<Worker> Workers = new List<Worker>();
        /// <summary>
        /// The supply contract
        /// </summary>
        public List<SupplyContract> Contracts = new List<SupplyContract>();
        /// <summary>
        /// The mission def
        /// </summary>
        public List<MissionDef> Missions = new List<MissionDef>();
        /// <summary>
        /// The ledger entry
        /// </summary>
        public List<LedgerEntry> Ledger = new List<LedgerEntry>();
        /// <summary>
        /// The capacity kg
        /// </summary>
        public Storage FarmStorage = new Storage { Name = "Farm Warehouse", CapacityKg = 6000f };
        /// <summary>
        /// The water reserve
        /// </summary>
        public double WaterReserve = 5000.0;
        /// <summary>
        /// The water capacity
        /// </summary>
        public double WaterCapacity = 12000.0;
        /// <summary>
        /// The fuel reserve
        /// </summary>
        public double FuelReserve = 800.0;
        /// <summary>
        /// The money
        /// </summary>
        public double Money = 30000.0;
        /// <summary>
        /// The total income
        /// </summary>
        public double TotalIncome;
        /// <summary>
        /// The total expenses
        /// </summary>
        public double TotalExpenses;
        /// <summary>
        /// The loan balance
        /// </summary>
        public double LoanBalance;
        /// <summary>
        /// The loan rate
        /// </summary>
        public double LoanRate = 0.06;
        /// <summary>
        /// The reputation
        /// </summary>
        public double Reputation = 25.0;
        /// <summary>
        /// The organic score
        /// </summary>
        public double OrganicScore = 0.5;
        /// <summary>
        /// The hired workers
        /// </summary>
        public int HiredWorkers;
        /// <summary>
        /// The completed contracts
        /// </summary>
        public int CompletedContracts;
        /// <summary>
        /// The completed missions
        /// </summary>
        public int CompletedMissions;
        /// <summary>
        /// The farm level
        /// </summary>
        public int FarmLevel = 1;
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, double> ProductQuality = new Dictionary<string, double>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, double> SoldUnits = new Dictionary<string, double>(StringComparer.Ordinal);
        /// <summary>
        /// The total harvested units
        /// </summary>
        public int TotalHarvestedUnits;
        /// <summary>
        /// The total trades
        /// </summary>
        public int TotalTrades;
        /// <summary>
        /// The playtime hours
        /// </summary>
        public float PlaytimeHours;
        /// <summary>
        /// The simulation hours
        /// </summary>
        public float SimulationHours;
        /// <summary>
        /// The last processed hour
        /// </summary>
        public double LastProcessedHour = -1;
        /// <summary>
        /// The last processed day
        /// </summary>
        public int LastProcessedDay = 0;
        /// <summary>
        /// The next entity id
        /// </summary>
        public int NextEntityId = 1;
        /// <summary>
        /// The next parcel id
        /// </summary>
        public int NextParcelId = 1;
        /// <summary>
        /// The starting money
        /// </summary>
        public double StartingMoney = 30000.0;
        /// <summary>
        /// The challenge failed
        /// </summary>
        public bool ChallengeFailed;
        /// <summary>
        /// The challenge won
        /// </summary>
        public bool ChallengeWon;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChallengeFailure = string.Empty;
        /// <summary>
        /// The organic certified
        /// </summary>
        public bool OrganicCertified;
        /// <summary>
        /// The total taxes paid
        /// </summary>
        public double TotalTaxesPaid;
        /// <summary>
        /// The energy used
        /// </summary>
        public double EnergyUsed;
        /// <summary>
        /// The net worth cache
        /// </summary>
        public double NetWorthCache;
        /// <summary>
        /// The farm event
        /// </summary>
        public List<FarmEvent> Events = new List<FarmEvent>();
        /// <summary>
        /// The empty
        /// </summary>
        public bool[] RoadTiles = Array.Empty<bool>();
        /// <summary>
        /// The empty
        /// </summary>
        public bool[] WaterTiles = Array.Empty<bool>();
        /// <summary>
        /// The empty
        /// </summary>
        public bool[] ForestTiles = Array.Empty<bool>();
        /// <summary>
        /// The empty
        /// </summary>
        public bool[] HillTiles = Array.Empty<bool>();
        /// <summary>
        /// The selected vehicle id
        /// </summary>
        public int SelectedVehicleId = -1;
        /// <summary>
        /// The selected parcel id
        /// </summary>
        public int SelectedParcelId = -1;
        /// <summary>
        /// The selected building id
        /// </summary>
        public int SelectedBuildingId = -1;
        /// <summary>
        /// The selected animal id
        /// </summary>
        public int SelectedAnimalId = -1;
        /// <summary>
        /// The farm view
        /// </summary>
        public FarmViewMode ViewMode = FarmViewMode.FarmView;
        /// <summary>
        /// The selected crop id
        /// </summary>
        public string SelectedCropId = "wheat";
        /// <summary>
        /// The selected fertilizer
        /// </summary>
        public string SelectedFertilizer = "fertilizer_mineral";
        /// <summary>
        /// The selected spray
        /// </summary>
        public string SelectedSpray = "pesticide";
        /// <summary>
        /// The selected seed product id
        /// </summary>
        public string SelectedSeedProductId = "seed_wheat";
        /// <summary>
        /// The selected market buyer
        /// </summary>
        public int SelectedMarketBuyer = 0;
        /// <summary>
        /// The paused
        /// </summary>
        public bool Paused;
        /// <summary>
        /// The camera zoom
        /// </summary>
        public float CameraZoom = 1f;

        /// <summary>
        /// Nexts the id
        /// </summary>
        /// <returns>The int</returns>
        public int NextId() => NextEntityId++;
        /// <summary>
        /// Gets the parcel using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The parcel</returns>
        public Parcel GetParcel(int id) => Parcels.FirstOrDefault(p => p.Id == id);
        /// <summary>
        /// Gets the building using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The building instance</returns>
        public BuildingInstance GetBuilding(int id) => Buildings.FirstOrDefault(b => b.Id == id);
        /// <summary>
        /// Gets the vehicle using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The vehicle instance</returns>
        public VehicleInstance GetVehicle(int id) => Vehicles.FirstOrDefault(v => v.Id == id);
        /// <summary>
        /// Gets the implement using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The implement instance</returns>
        public ImplementInstance GetImplement(int id) => Implements.FirstOrDefault(i => i.Id == id);
        /// <summary>
        /// Gets the animal using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The animal</returns>
        public Animal GetAnimal(int id) => Animals.FirstOrDefault(a => a.Id == id);
        /// <summary>
        /// Gets the worker using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The worker</returns>
        public Worker GetWorker(int id) => Workers.FirstOrDefault(w => w.Id == id);
        /// <summary>
        /// Contracts the status of using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The contract status</returns>
        public ContractStatus ContractStatusOf(SupplyContract c) => c.Status;
        /// <summary>
        /// Emits the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="text">The text</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public void Emit(FarmEventType type, string text, double value = 0, float x = 0, float y = 0) => Events.Add(new FarmEvent { Type = type, Text = text ?? string.Empty, Value = value, X = x, Y = y });
        /// <summary>
        /// Nets the worth
        /// </summary>
        /// <returns>The </returns>
        public double NetWorth()
        {
            double v = Money - LoanBalance;
            foreach (Parcel p in Parcels) if (p.Owner == PlotOwner.Player || p.Owner == PlotOwner.Leased) v += p.PurchasePrice * 0.75 * Math.Max(0.5f, p.SoilQuality);
            foreach (VehicleInstance vh in Vehicles) { VehicleDef d = VehicleCatalog.Get(vh.DefId); if (d != null) v += d.Price * 0.55 * vh.OverallCondition; }
            foreach (ImplementInstance im in Implements) { ImplementDef d = ImplementCatalog.Get(im.DefId); if (d != null) v += d.Price * 0.5 * im.Condition; }
            foreach (BuildingInstance b in Buildings) { BuildingDef d = BuildingCatalog.Get(b.Type); if (d != null) v += d.Cost * 0.6 * (b.Completed ? 1f : 0f); }
            foreach (Animal a in Animals) v += a.Value;
            foreach (KeyValuePair<string, double> kv in FarmStorage.Contents) { ProductDef pd = ProductCatalog.Get(kv.Key); v += kv.Value * (pd != null ? pd.BasePrice : 1f) * 0.8; }
            return v;
        }
        /// <summary>
        /// Gets the value of the net profit
        /// </summary>
        public double NetProfit => TotalIncome - TotalExpenses;
        /// <summary>
        /// Dailies the profit today
        /// </summary>
        /// <returns>The sum</returns>
        public double DailyProfitToday()
        {
            double sum = 0; int day = Time.Day;
            for (int i = Ledger.Count - 1; i >= 0; i--) { if (Ledger[i].Day != day) break; sum += Ledger[i].Amount; }
            return sum;
        }
    }

    /// <summary>
    /// The storage helper class
    /// </summary>
    public static class StorageHelper
    {
        /// <summary>
        /// Totals the amount using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="productId">The product id</param>
        /// <returns>The total</returns>
        public static double TotalAmount(FarmWorld w, string productId)
        {
            double total = w.FarmStorage.Amount(productId);
            for (int i = 0; i < w.Buildings.Count; i++) if (w.Buildings[i].Storage != null && w.Buildings[i].Storage != w.FarmStorage) total += w.Buildings[i].Storage.Amount(productId);
            for (int i = 0; i < w.Vehicles.Count; i++) total += w.Vehicles[i].Cargo.Amount(productId);
            for (int i = 0; i < w.Implements.Count; i++) if (w.Implements[i].LoadedProductId == productId) total += w.Implements[i].LoadedKg;
            return total;
        }

        /// <summary>
        /// Adds the to farm using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="productId">The product id</param>
        /// <param name="amount">The amount</param>
        /// <param name="coldOnly">The cold only</param>
        /// <returns>The double</returns>
        public static double AddToFarm(FarmWorld w, string productId, double amount, bool coldOnly = false)
        {
            double remaining = amount;
            if (!coldOnly && w.FarmStorage != null) remaining -= w.FarmStorage.Add(productId, remaining);
            for (int i = 0; i < w.Buildings.Count && remaining > 0.0001; i++)
            {
                BuildingInstance b = w.Buildings[i];
                if (b.Storage == null || b.Storage == w.FarmStorage || !b.Completed) continue;
                if (coldOnly && !b.Storage.Refrigerated) continue;
                remaining -= b.Storage.Add(productId, remaining);
            }
            if (!coldOnly && remaining > 0.0001) remaining -= w.FarmStorage.Add(productId, remaining);
            return amount - Math.Max(0, remaining);
        }

        /// <summary>
        /// Takes the from farm using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="productId">The product id</param>
        /// <param name="amount">The amount</param>
        /// <param name="coldOnly">The cold only</param>
        /// <returns>The double</returns>
        public static double TakeFromFarm(FarmWorld w, string productId, double amount, bool coldOnly = false)
        {
            double remaining = amount;
            for (int i = 0; i < w.Buildings.Count && remaining > 0.0001; i++)
            {
                BuildingInstance b = w.Buildings[i];
                if (b.Storage == null || b.Storage == w.FarmStorage || !b.Completed) continue;
                if (coldOnly && !b.Storage.Refrigerated) continue;
                remaining -= b.Storage.Take(productId, remaining);
            }
            if (!coldOnly && w.FarmStorage != null && remaining > 0.0001) remaining -= w.FarmStorage.Take(productId, remaining);
            return amount - Math.Max(0, remaining);
        }

        /// <summary>
        /// Transfers the to building using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="target">The target</param>
        /// <param name="productId">The product id</param>
        /// <param name="amount">The amount</param>
        public static void TransferToBuilding(FarmWorld w, BuildingInstance target, string productId, double amount)
        {
            if (target == null || target.Storage == null) return;
            double taken = TakeFromFarm(w, productId, amount);
            double added = target.Storage.Add(productId, taken);
            if (added < taken) w.FarmStorage.Add(productId, taken - added);
        }
    }
}
