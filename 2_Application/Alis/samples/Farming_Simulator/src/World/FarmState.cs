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
    public sealed class Storage
    {
        public string Name = "Storage";
        public float CapacityKg = 1000f;
        public bool Refrigerated;
        public Dictionary<string, double> Contents = new Dictionary<string, double>(StringComparer.Ordinal);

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
        public float FreeKg => Math.Max(0f, CapacityKg - UsedKg);
        public double Amount(string productId) => Contents.TryGetValue(productId, out double v) ? v : 0.0;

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

        public double Take(string productId, double amount)
        {
            double have = Amount(productId);
            double taken = Math.Min(have, Math.Max(0, amount));
            if (taken <= 0) return 0;
            double left = have - taken;
            if (left <= 0.00001) Contents.Remove(productId); else Contents[productId] = left;
            return taken;
        }
        public int StackCount => Contents.Count;
    }

    public sealed class Parcel
    {
        public int Id;
        public string Name = "Parcel";
        public int X, Y, Width, Height; // map tile rectangle
        public PlotOwner Owner = PlotOwner.Unclaimed;
        public LandType LandType = LandType.Farmland;
        public float Surface = 1f; // relative area multiplier
        public float PurchasePrice = 15000f;
        public float LeasePerDay = 80f;
        public float TaxPerYear = 400f;
        public float Slope = 0.08f;
        public float SoilQuality = 0.72f;
        public float Moisture = 0.55f;
        public float Nitrogen = 0.55f;
        public float Phosphorus = 0.5f;
        public float Potassium = 0.55f;
        public float OrganicMatter = 0.5f;
        public float Compaction = 0.18f;
        public float Acidity = 6.6f;
        public float Weeds = 0.15f;
        public float Pests = 0.05f;
        public float Disease = 0.04f;
        public float ChemicalLoad = 0f;
        public float Contamination = 0f;
        public float WeatherDamage = 0f;
        public float GrowthDamage = 0f;
        public float WaterStress = 0f;
        public float ExcessWater = 0f;
        public bool Subsoiled;
        public bool Leveled;
        public CropStage Stage = CropStage.Unprepared;
        public string CropId = string.Empty;
        public float GrowthHours;
        public float CareHours;
        public float MoistureSumHours;
        public float NutrientSumHours;
        public float TemperatureStressHours;
        public float WorkProgress;
        public float Coverage;
        public bool ReadyToHarvest => Stage == CropStage.ReadyHarvest || Stage == CropStage.Mature;
        public float HarvestedYield;
        public float HarvestedQuality = 1f;
        public int CropAge;
        public List<string> RotationHistory = new List<string>();
        public float RotationBonus;
        public IrrigationType Irrigation = IrrigationType.None;
        public bool Organic;
        public float TotalProduced;
        public float LastYield;
        public float FirstPlantDay;
        public int LastHarvestSeason = -1;
        public Parcel CloneForSave() => (Parcel)MemberwiseClone();
    }

    public sealed class BuildingInstance
    {
        public int Id;
        public BuildingType Type;
        public string Name = string.Empty;
        public float X, Y;
        public float Rotation;
        public bool Completed = true;
        public float BuildProgressHours;
        public int Level = 1;
        public Storage Storage = new Storage();
        public string ActiveRecipeId = string.Empty;
        public float ProductionProgressHours;
        public bool AutoProduce = true;
        public float Condition = 1f;
        public float Cleanliness = 1f;
        public float Xp;
        public int ProducedCount;
    }

    public sealed class ImplementInstance
    {
        public int Id;
        public string DefId = string.Empty;
        public float X, Y;
        public int AttachedVehicleId = -1;
        public string LoadedProductId = string.Empty;
        public double LoadedKg;
        public float Condition = 1f;
        public float HoursUsed;
        public bool Working;
        public bool Lowered;
    }

    public sealed class VehicleInstance
    {
        public int Id;
        public string DefId = string.Empty;
        public string Name = string.Empty;
        public VehicleCategory Category;
        public float X, Y, Angle, Speed, Steering;
        public float Fuel = 50f;
        public float FuelCapacity = 80f;
        public float Engine = 1f, Transmission = 1f, Tyres = 1f, Hydraulic = 1f, Electrical = 1f;
        public float Hours;
        public int AttachedImplementId = -1;
        public Storage Cargo = new Storage();
        public float Odometer;
        public bool EngineOn;
        public bool Damaged;
        public float WorkSpeedScale = 1f;

        public float OverallCondition => (Engine + Transmission + Tyres + Hydraulic + Electrical) / 5f;
        public bool IsTractor => Category == VehicleCategory.Tractor;
        public bool IsHarvester => Category == VehicleCategory.Harvester;
        public bool IsTruck => Category == VehicleCategory.Truck;
    }

    public sealed class Animal
    {
        public int Id;
        public AnimalSpecies Species;
        public string Name = "Animal";
        public string Breed = string.Empty;
        public float AgeDays;
        public float WeightKg;
        public float Health = 1f;
        public float Hunger;
        public float Thirst;
        public float Happiness = 0.75f;
        public float Productivity;
        public bool Female = true;
        public bool Pregnant;
        public float PregnancyHours;
        public float LactationHours;
        public bool ProducedToday;
        public float Value;
        public float Sickness;
        public string LastProductId = string.Empty;
        public float DaysSinceProduct;
        public bool IsAdult => AgeDays >= AnimalCatalog.Get(Species).MaturityDays;
    }

    public sealed class Worker
    {
        public int Id;
        public string Name = string.Empty;
        public WorkerRole Role;
        public double SalaryPerDay = 90;
        public float Skill = 0.6f;
        public float Experience;
        public float Fatigue;
        public float Precision = 0.7f;
        public string Specialty = string.Empty;
        public bool Hired;
        public bool Busy;
        public JobType Job = JobType.Plow;
        public int JobParcelId = -1;
        public int JobVehicleId = -1;
        public int JobImplementId = -1;
        public float JobProgressHours;
        public float JobDurationHours;
        public string JobCropId = string.Empty;
        public string JobProductId = string.Empty;
        public double JobAmount;
        public int Priority = 1;
    }

    public sealed class SupplyContract
    {
        public int Id;
        public string BuyerId = string.Empty;
        public string ProductId = string.Empty;
        public double Quantity;
        public double Delivered;
        public double PricePerUnit;
        public int DeadlineDay;
        public double Penalty;
        public double Bonus;
        public ContractStatus Status = ContractStatus.Offered;
        public int CreatedDay;
    }

    public sealed class MissionDef
    {
        public int Id;
        public string Title = string.Empty;
        public string Description = string.Empty;
        public string Objective = string.Empty;
        public string ProductId = string.Empty;
        public double Target;
        public double Progress;
        public double Reward;
        public double ReputationReward = 5;
        public int DeadlineDay;
        public bool Completed;
        public bool Failed;
        public bool Accepted;
        public int X;
        public int Y;
    }

    public sealed class MarketState
    {
        public Dictionary<string, double> PriceFactors = new Dictionary<string, double>(StringComparer.Ordinal);
        public Dictionary<string, double> Supply = new Dictionary<string, double>(StringComparer.Ordinal);
        public Dictionary<string, double> Demand = new Dictionary<string, double>(StringComparer.Ordinal);
        public Dictionary<string, double> BuyerReputation = new Dictionary<string, double>(StringComparer.Ordinal);
        public List<string> News = new List<string>();
        public double MarketIndex = 1.0;
        public int LastEventDay = -1;
    }

    public sealed class LedgerEntry
    {
        public int Day;
        public string Category = string.Empty;
        public string Description = string.Empty;
        public double Amount; // positive income, negative expense
    }

    public sealed class WeatherState
    {
        public WeatherKind Current = WeatherKind.Clear;
        public float TemperatureC = 18f;
        public float Rain;
        public float Wind;
        public float HailDamage;
        public float FrostRisk;
        public float Drought;
        public int ForecastDays = 3;
        public List<WeatherKind> Forecast = new List<WeatherKind>();
        public int LastUpdatedDay = -1;
    }

    public sealed class FarmTimeState
    {
        public double TotalMinutes = 6 * 60; // start day 1 06:00
        public int Day => (int)Math.Floor(TotalMinutes / 1440.0) + 1;
        public int Hour => (int)Math.Floor((TotalMinutes % 1440.0) / 60.0);
        public int Minute => (int)Math.Floor(TotalMinutes % 60.0);
        public const int DaysPerSeason = 84;
        public const int DaysPerYear = 336;
        public int Year => ((Day - 1) / DaysPerYear) + 1;
        public int DayOfYear => ((Day - 1) % DaysPerYear);
        public Season Season => (Season)(DayOfYear / DaysPerSeason % 4);
        public float DayFraction => (float)((TotalMinutes % 1440.0) / 1440.0);
        public string FormatClock() => Hour.ToString("00") + ":" + Minute.ToString("00");
    }

    public sealed class FarmWorld
    {
        public int Width = FarmConstants.MapWidth;
        public int Height = FarmConstants.MapHeight;
        public int Seed = 20260417;
        public ulong RngState = 20260417UL;
        public string FarmName = "Oak Valley Farm";
        public FarmMode Mode = FarmMode.Career;
        public FarmOptions Options = new FarmOptions();
        public FarmTimeState Time = new FarmTimeState();
        public WeatherState Weather = new WeatherState();
        public MarketState Market = new MarketState();
        public List<Parcel> Parcels = new List<Parcel>();
        public List<BuildingInstance> Buildings = new List<BuildingInstance>();
        public List<VehicleInstance> Vehicles = new List<VehicleInstance>();
        public List<ImplementInstance> Implements = new List<ImplementInstance>();
        public List<Animal> Animals = new List<Animal>();
        public List<Worker> Workers = new List<Worker>();
        public List<SupplyContract> Contracts = new List<SupplyContract>();
        public List<MissionDef> Missions = new List<MissionDef>();
        public List<LedgerEntry> Ledger = new List<LedgerEntry>();
        public Storage FarmStorage = new Storage { Name = "Farm Warehouse", CapacityKg = 6000f };
        public double WaterReserve = 5000.0;
        public double WaterCapacity = 12000.0;
        public double FuelReserve = 800.0;
        public double Money = 30000.0;
        public double TotalIncome;
        public double TotalExpenses;
        public double LoanBalance;
        public double LoanRate = 0.06;
        public double Reputation = 25.0;
        public double OrganicScore = 0.5;
        public int HiredWorkers;
        public int CompletedContracts;
        public int CompletedMissions;
        public int FarmLevel = 1;
        public Dictionary<string, double> ProductQuality = new Dictionary<string, double>(StringComparer.Ordinal);
        public Dictionary<string, double> SoldUnits = new Dictionary<string, double>(StringComparer.Ordinal);
        public int TotalHarvestedUnits;
        public int TotalTrades;
        public float PlaytimeHours;
        public float SimulationHours;
        public double LastProcessedHour = -1;
        public int LastProcessedDay = 0;
        public int NextEntityId = 1;
        public int NextParcelId = 1;
        public double StartingMoney = 30000.0;
        public bool ChallengeFailed;
        public bool ChallengeWon;
        public string ChallengeFailure = string.Empty;
        public bool OrganicCertified;
        public double TotalTaxesPaid;
        public double EnergyUsed;
        public double NetWorthCache;
        public List<FarmEvent> Events = new List<FarmEvent>();
        public bool[] RoadTiles = Array.Empty<bool>();
        public bool[] WaterTiles = Array.Empty<bool>();
        public bool[] ForestTiles = Array.Empty<bool>();
        public bool[] HillTiles = Array.Empty<bool>();
        public int SelectedVehicleId = -1;
        public int SelectedParcelId = -1;
        public int SelectedBuildingId = -1;
        public int SelectedAnimalId = -1;
        public FarmViewMode ViewMode = FarmViewMode.FarmView;
        public string SelectedCropId = "wheat";
        public string SelectedFertilizer = "fertilizer_mineral";
        public string SelectedSpray = "pesticide";
        public string SelectedSeedProductId = "seed_wheat";
        public int SelectedMarketBuyer = 0;
        public bool Paused;
        public float CameraZoom = 1f;

        public int NextId() => NextEntityId++;
        public Parcel GetParcel(int id) => Parcels.FirstOrDefault(p => p.Id == id);
        public BuildingInstance GetBuilding(int id) => Buildings.FirstOrDefault(b => b.Id == id);
        public VehicleInstance GetVehicle(int id) => Vehicles.FirstOrDefault(v => v.Id == id);
        public ImplementInstance GetImplement(int id) => Implements.FirstOrDefault(i => i.Id == id);
        public Animal GetAnimal(int id) => Animals.FirstOrDefault(a => a.Id == id);
        public Worker GetWorker(int id) => Workers.FirstOrDefault(w => w.Id == id);
        public ContractStatus ContractStatusOf(SupplyContract c) => c.Status;
        public void Emit(FarmEventType type, string text, double value = 0, float x = 0, float y = 0) => Events.Add(new FarmEvent { Type = type, Text = text ?? string.Empty, Value = value, X = x, Y = y });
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
        public double NetProfit => TotalIncome - TotalExpenses;
        public double DailyProfitToday()
        {
            double sum = 0; int day = Time.Day;
            for (int i = Ledger.Count - 1; i >= 0; i--) { if (Ledger[i].Day != day) break; sum += Ledger[i].Amount; }
            return sum;
        }
    }

    public static class StorageHelper
    {
        public static double TotalAmount(FarmWorld w, string productId)
        {
            double total = w.FarmStorage.Amount(productId);
            for (int i = 0; i < w.Buildings.Count; i++) if (w.Buildings[i].Storage != null && w.Buildings[i].Storage != w.FarmStorage) total += w.Buildings[i].Storage.Amount(productId);
            for (int i = 0; i < w.Vehicles.Count; i++) total += w.Vehicles[i].Cargo.Amount(productId);
            for (int i = 0; i < w.Implements.Count; i++) if (w.Implements[i].LoadedProductId == productId) total += w.Implements[i].LoadedKg;
            return total;
        }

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

        public static void TransferToBuilding(FarmWorld w, BuildingInstance target, string productId, double amount)
        {
            if (target == null || target.Storage == null) return;
            double taken = TakeFromFarm(w, productId, amount);
            double added = target.Storage.Add(productId, taken);
            if (added < taken) w.FarmStorage.Add(productId, taken - added);
        }
    }
}
