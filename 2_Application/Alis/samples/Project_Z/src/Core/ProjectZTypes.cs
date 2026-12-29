// --------------------------------------------------------------------------
//  File:ProjectZTypes.cs
//  Alis: PROJECT Z - core enums, rules, options, events and value types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    public static class ProjectZConstants
    {
        public const int WorldSize = 128;
        public const int BlockSize = 16;
        public const int BlocksPerSide = 8;
        public const int ChunkSize = 16;
        public const int TilesPerChunk = ChunkSize * ChunkSize;
        public const float TileSize = 32f;
        public const double FixedStep = 1.0 / 60.0;
        public const int Version = 1;
    }

    public enum GameMode { Survival = 0, Permadeath = 1, Sandbox = 2 }

    public enum District
    {
        Residential = 0, Downtown = 1, Commercial = 2, Hospital = 3, Police = 4, Industrial = 5,
        GasStation = 6, Supermarket = 7, Warehouse = 8, School = 9, Farm = 10, Forest = 11,
        Rural = 12, Abandoned = 13, Military = 14
    }

    public enum Season { Spring = 0, Summer = 1, Autumn = 2, Winter = 3 }
    public enum TimeOfDayPhase { Dawn = 0, Day = 1, Dusk = 2, Night = 3 }
    public enum WeatherKind { Clear = 0, Cloudy = 1, Overcast = 2, Rain = 3, Storm = 4, Fog = 5, Snow = 6, Heatwave = 7, ColdSnap = 8 }

    public enum TileKind
    {
        Grass = 0, Dirt = 1, Road = 2, Sidewalk = 3, Floor = 4, Wall = 5, Door = 6, Window = 7,
        Furniture = 8, Rubble = 9, Water = 10, Tree = 11, Fence = 12, Farmland = 13, Concrete = 14
    }

    public enum PropKind
    {
        None = 0, Table = 1, Chair = 2, Bed = 3, Fridge = 4, Stove = 5, Shelf = 6, Wardrobe = 7,
        Drawer = 8, Crate = 9, Locker = 10, Counter = 11, Workbench = 12, Couch = 13, Trash = 14,
        Sink = 15, Toilet = 16, Computer = 17, Generator = 18, FuelPump = 19, WaterCollector = 20, Trap = 21
    }

    public enum ContainerKind { Fridge = 0, Wardrobe = 1, Drawer = 2, Shelf = 3, Crate = 4, Locker = 5, Trash = 6, Counter = 7 }

    public enum BuildingType
    {
        House = 0, Apartment = 1, Shop = 2, Office = 3, Hospital = 4, PoliceStation = 5, Garage = 6,
        Warehouse = 7, Restaurant = 8, Workshop = 9, School = 10, Farmhouse = 11, Barn = 12, Cabin = 13,
        Military = 14, GasStation = 15, Supermarket = 16
    }

    public enum ItemCategory
    {
        Food = 0, Drink = 1, Weapon = 2, Ammo = 3, Tool = 4, Material = 5, Medical = 6, Clothing = 7,
        Book = 8, Electronic = 9, Mechanical = 10, Special = 11
    }

    public enum EquipmentSlot { Weapon = 0, Bag = 1, Body = 2, Feet = 3, Head = 4, Light = 5 }

    public enum ConstructionType
    {
        Wall = 0, Floor = 1, Door = 2, Window = 3, Barricade = 4, Fence = 5, Storage = 6, Table = 7,
        Bed = 8, Generator = 9, Trap = 10, Stairs = 11, WaterCollector = 12
    }

    public enum RadioMessageKind { Emergency = 0, Weather = 1, Location = 2, Survivor = 3, Static = 4 }

    public enum MedicalEffect
    {
        None = 0, Bandage = 1, Disinfect = 2, Painkiller = 3, Antibiotic = 4, Splint = 5, Suture = 6,
        Heal = 7, Vitamins = 8, Purify = 9, Calm = 10
    }

    public enum BodyPart
    {
        Head = 0, Neck = 1, Torso = 2, LeftArm = 3, RightArm = 4, LeftHand = 5, RightHand = 6,
        LeftLeg = 7, RightLeg = 8, LeftFoot = 9, RightFoot = 10
    }

    public enum InjuryType
    {
        Cut = 0, Bite = 1, Scratch = 2, Fracture = 3, Bleeding = 4, Burn = 5, Bruise = 6, Sprain = 7,
        Infection = 8, DeepWound = 9
    }

    public enum DeathCause
    {
        None = 0, ZombieAttack = 1, Bleeding = 2, Infection = 3, Starvation = 4, Dehydration = 5,
        Exposure = 6, Exhaustion = 7, Fire = 8, VehicleAccident = 9, Other = 10
    }

    public enum ZombieType { Standard = 0, Runner = 1, Brute = 2, Crawler = 3, RecentlyInfected = 4, Deteriorated = 5 }

    public enum ZombieState
    {
        Idle = 0, Wander = 1, Patrol = 2, Investigate = 3, Alert = 4, Chase = 5, Attack = 6,
        Search = 7, Feed = 8, Stagger = 9, Fallen = 10, Dead = 11
    }

    public enum HitZone { Head = 0, Torso = 1, Arm = 2, Leg = 3 }

    public enum NoiseType { Footstep = 0, Run = 1, Door = 2, WindowBreak = 3, Gunshot = 4, Melee = 5, Vehicle = 6, Alarm = 7, Explosion = 8, ItemDrop = 9, ZombieGroan = 10, Trap = 11, Plane = 12, Fire = 13 }

    public enum SkillType
    {
        Strength = 0, Endurance = 1, Speed = 2, Melee = 3, Firearms = 4, Carpentry = 5, Mechanics = 6,
        Electrical = 7, Cooking = 8, Farming = 9, FirstAid = 10, Fishing = 11, Foraging = 12, Stealth = 13
    }

    public enum ProfessionType
    {
        Unemployed = 0, Firefighter = 1, PoliceOfficer = 2, Doctor = 3, Mechanic = 4, Carpenter = 5,
        Cook = 6, Electrician = 7, Farmer = 8, SecurityGuard = 9, Teacher = 10, WarehouseWorker = 11
    }

    public enum TraitType
    {
        Strong = 0, Agile = 1, Resilient = 2, Organized = 3, GoodMemory = 4, Insomniac = 5, Smoker = 6,
        Clumsy = 7, Anxious = 8, Weak = 9
    }

    public enum VehicleType { Car = 0, Van = 1, Pickup = 2, Ambulance = 3, PoliceCar = 4, Truck = 5 }

    public enum SurvivorPersonality { Brave = 0, Cautious = 1, Kind = 2, Greedy = 3, Loner = 4, Optimistic = 5, Nervous = 6, Practical = 7 }

    public enum SurvivorTask { Idle = 0, Follow = 1, Scavenge = 2, GatherWater = 3, Rest = 4, Defend = 5, Build = 6, Repair = 7, Cook = 8 }

    public enum EventKind
    {
        BuildingAlarm = 0, Fire = 1, WanderingHorde = 2, SurvivorGroup = 3, AbandonedVehicle = 4, PowerCut = 5,
        HeavyRain = 6, RadioSignal = 7, PlaneFlyover = 8, ContaminatedZone = 9, HostileCamp = 10
    }

    public enum ActionKind
    {
        None = 0, SearchContainer = 1, Craft = 2, Build = 3, TreatInjury = 4, Cook = 5, BoilWater = 6,
        PurifyWater = 7, Refuel = 8, RepairVehicle = 9, ReplaceTire = 10, ReplaceBattery = 11, ReadBook = 12,
        CollectWater = 13, Disassemble = 14, DisarmAlarm = 15, PlantSeed = 16, Harvest = 17, Forage = 18, Fish = 19
    }

    public enum GameEventType
    {
        Info = 0, Warning = 1, Combat = 2, Injury = 3, Infection = 4, ZombieKilled = 5, Noise = 6, Loot = 7,
        Crafted = 8, Built = 9, Vehicle = 10, Npc = 11, WorldEvent = 12, Radio = 13, Death = 14, LevelUp = 15,
        Save = 16, Skill = 17
    }

    public struct TilePoint
    {
        public int X;
        public int Y;
        public TilePoint(int x, int y) { X = x; Y = y; }
    }

    public struct GameEvent
    {
        public GameEventType Type;
        public string Message;
        public float X, Y, Radius;
        public int Value;
        public string Data;
        public bool Success;
    }

    public sealed class NoiseStimulus
    {
        public float X, Y;
        public float Radius;
        public float Intensity = 1f;
        public float Duration = 0.25f;
        public float Age;
        public NoiseType Type;
        public bool Alerted;
    }

    public sealed class Corpse
    {
        public float X, Y;
        public ZombieType ZombieType;
        public string Name = string.Empty;
        public float AgeHours;
        public bool IsSurvivor;
        public bool Fed;
    }

    public sealed class PendingAction
    {
        public ActionKind Kind = ActionKind.None;
        public string Label = string.Empty;
        public int TargetId = -1;
        public int TileX = -1, TileY = -1;
        public string RecipeId = string.Empty;
        public string ItemId = string.Empty;
        public int InjuryIndex = -1;
        public BodyPart BodyPart = BodyPart.Torso;
        public int Extra = -1;
        public float Duration;
        public float Elapsed;
        public bool ConsumesItem;
    }

    /// <summary>Rules that govern simulation, difficulty and death handling. Stored with the world.</summary>
    public sealed class ProjectZRules
    {
        public GameMode Mode = GameMode.Survival;
        public bool Permadeath;
        public bool InfectionEnabled = true;
        public float BiteInfectionChance = 0.75f;
        public float ScratchInfectionChance = 0.12f;
        public float DeepWoundInfectionChance = 0.25f;
        public float IncubationHours = 24f;
        public float IncubationVarianceHours = 12f;
        public float TerminalHours = 48f;
        public float LootAbundance = 1f;
        public float ZombiePopulationMultiplier = 1f;
        public float TimeMinutesPerSecond = 1f;
        public float NeedRateScale = 1f;
        public float ZombieDamageScale = 1f;
        public bool DayNightEnabled = true;
        public bool WeatherEnabled = true;
        public bool NeedsEnabled = true;
        public bool EventsEnabled = true;
        public bool HordesEnabled = true;
        public bool ManualSaveAllowed = true;
        public bool AllowNewCharacterAfterDeath = true;
        public bool ZombieRespawn = false;
        public float ZombieRespawnHours = 72f;
    }

    public sealed class ProjectZGameOptions
    {
        public string PlayerName = "Alex";
        public ProfessionType Profession = ProfessionType.Unemployed;
        public List<TraitType> Traits = new List<TraitType>();
        public GameMode Mode = GameMode.Survival;
        public bool UseCustomSeed;
        public ulong Seed = 20260417UL;
        public float TimeMinutesPerSecond = 1f;
        public bool InfectionEnabled = true;
        public float InfectionChanceScale = 1f;
        public float LootAbundance = 1f;
        public float ZombiePopulationMultiplier = 1f;
        public float NeedRateScale = 1f;
        public float ZombieDamageScale = 1f;
        public bool DayNightEnabled = true;
        public bool WeatherEnabled = true;
        public bool EventsEnabled = true;
        public bool HordesEnabled = true;
        public bool ManualSaveAllowed = true;
        public bool AllowNewCharacterAfterDeath = true;

        public ProjectZGameOptions Clone()
        {
            return new ProjectZGameOptions
            {
                PlayerName = PlayerName, Profession = Profession, Traits = Traits != null ? new List<TraitType>(Traits) : new List<TraitType>(),
                Mode = Mode, UseCustomSeed = UseCustomSeed, Seed = Seed, TimeMinutesPerSecond = TimeMinutesPerSecond,
                InfectionEnabled = InfectionEnabled, InfectionChanceScale = InfectionChanceScale, LootAbundance = LootAbundance,
                ZombiePopulationMultiplier = ZombiePopulationMultiplier, NeedRateScale = NeedRateScale, ZombieDamageScale = ZombieDamageScale,
                DayNightEnabled = DayNightEnabled, WeatherEnabled = WeatherEnabled, EventsEnabled = EventsEnabled, HordesEnabled = HordesEnabled,
                ManualSaveAllowed = ManualSaveAllowed, AllowNewCharacterAfterDeath = AllowNewCharacterAfterDeath
            };
        }

        public ProjectZRules BuildRules()
        {
            ProjectZRules rules = new ProjectZRules
            {
                Mode = Mode, Permadeath = Mode == GameMode.Permadeath,
                BiteInfectionChance = 0.75f * InfectionChanceScale, ScratchInfectionChance = 0.12f * InfectionChanceScale,
                DeepWoundInfectionChance = 0.25f * InfectionChanceScale,
                TimeMinutesPerSecond = TimeMinutesPerSecond, LootAbundance = LootAbundance,
                ZombiePopulationMultiplier = ZombiePopulationMultiplier, NeedRateScale = NeedRateScale,
                ZombieDamageScale = ZombieDamageScale, InfectionEnabled = InfectionEnabled,
                DayNightEnabled = DayNightEnabled, WeatherEnabled = WeatherEnabled, EventsEnabled = EventsEnabled,
                HordesEnabled = HordesEnabled, ManualSaveAllowed = Mode == GameMode.Permadeath ? false : ManualSaveAllowed,
                AllowNewCharacterAfterDeath = AllowNewCharacterAfterDeath
            };
            if (Mode == GameMode.Permadeath) { rules.ManualSaveAllowed = false; }
            return rules;
        }
    }

    public static class EnumNames
    {
        public static string ModeName(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Permadeath: return "Permadeath";
                case GameMode.Sandbox: return "Sandbox";
                default: return "Survival";
            }
        }

        public static string DistrictName(District district)
        {
            switch (district)
            {
                case District.Residential: return "Residential";
                case District.Downtown: return "Downtown";
                case District.Commercial: return "Commercial";
                case District.Hospital: return "Hospital";
                case District.Police: return "Police";
                case District.Industrial: return "Industrial";
                case District.GasStation: return "Gas Station";
                case District.Supermarket: return "Supermarket";
                case District.Warehouse: return "Warehouse";
                case District.School: return "School";
                case District.Farm: return "Farm";
                case District.Forest: return "Forest";
                case District.Rural: return "Rural";
                case District.Abandoned: return "Abandoned";
                default: return "Military";
            }
        }

        public static string BuildingName(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.House: return "House";
                case BuildingType.Apartment: return "Apartment";
                case BuildingType.Shop: return "Shop";
                case BuildingType.Office: return "Office";
                case BuildingType.Hospital: return "Hospital";
                case BuildingType.PoliceStation: return "Police Station";
                case BuildingType.Garage: return "Garage";
                case BuildingType.Warehouse: return "Warehouse";
                case BuildingType.Restaurant: return "Restaurant";
                case BuildingType.Workshop: return "Workshop";
                case BuildingType.School: return "School";
                case BuildingType.Farmhouse: return "Farmhouse";
                case BuildingType.Barn: return "Barn";
                case BuildingType.Cabin: return "Cabin";
                case BuildingType.Military: return "Military Compound";
                case BuildingType.GasStation: return "Gas Station";
                default: return "Supermarket";
            }
        }

        public static string BodyPartName(BodyPart part)
        {
            switch (part)
            {
                case BodyPart.Head: return "Head";
                case BodyPart.Neck: return "Neck";
                case BodyPart.Torso: return "Torso";
                case BodyPart.LeftArm: return "Left Arm";
                case BodyPart.RightArm: return "Right Arm";
                case BodyPart.LeftHand: return "Left Hand";
                case BodyPart.RightHand: return "Right Hand";
                case BodyPart.LeftLeg: return "Left Leg";
                case BodyPart.RightLeg: return "Right Leg";
                case BodyPart.LeftFoot: return "Left Foot";
                default: return "Right Foot";
            }
        }

        public static string InjuryName(InjuryType injury)
        {
            switch (injury)
            {
                case InjuryType.Cut: return "Cut";
                case InjuryType.Bite: return "Bite Wound";
                case InjuryType.Scratch: return "Scratch";
                case InjuryType.Fracture: return "Fracture";
                case InjuryType.Bleeding: return "Bleeding";
                case InjuryType.Burn: return "Burn";
                case InjuryType.Bruise: return "Bruise";
                case InjuryType.Sprain: return "Sprain";
                case InjuryType.Infection: return "Wound Infection";
                default: return "Deep Wound";
            }
        }

        public static string ZombieTypeName(ZombieType type)
        {
            switch (type)
            {
                case ZombieType.Runner: return "Runner";
                case ZombieType.Brute: return "Brute";
                case ZombieType.Crawler: return "Crawler";
                case ZombieType.RecentlyInfected: return "Recently Infected";
                case ZombieType.Deteriorated: return "Deteriorated";
                default: return "Standard";
            }
        }

        public static string ZombieStateName(ZombieState state)
        {
            switch (state)
            {
                case ZombieState.Idle: return "IDLE";
                case ZombieState.Wander: return "WANDER";
                case ZombieState.Patrol: return "PATROL";
                case ZombieState.Investigate: return "INVESTIGATE";
                case ZombieState.Alert: return "ALERT";
                case ZombieState.Chase: return "CHASE";
                case ZombieState.Attack: return "ATTACK";
                case ZombieState.Search: return "SEARCH";
                case ZombieState.Feed: return "FEED";
                case ZombieState.Stagger: return "STAGGER";
                case ZombieState.Fallen: return "FALLEN";
                default: return "DEAD";
            }
        }

        public static string SkillName(SkillType skill)
        {
            switch (skill)
            {
                case SkillType.Strength: return "Strength";
                case SkillType.Endurance: return "Endurance";
                case SkillType.Speed: return "Speed";
                case SkillType.Melee: return "Melee";
                case SkillType.Firearms: return "Firearms";
                case SkillType.Carpentry: return "Carpentry";
                case SkillType.Mechanics: return "Mechanics";
                case SkillType.Electrical: return "Electrical";
                case SkillType.Cooking: return "Cooking";
                case SkillType.Farming: return "Farming";
                case SkillType.FirstAid: return "First Aid";
                case SkillType.Fishing: return "Fishing";
                case SkillType.Foraging: return "Foraging";
                default: return "Stealth";
            }
        }

        public static string ProfessionName(ProfessionType profession)
        {
            switch (profession)
            {
                case ProfessionType.Firefighter: return "Firefighter";
                case ProfessionType.PoliceOfficer: return "Police Officer";
                case ProfessionType.Doctor: return "Doctor";
                case ProfessionType.Mechanic: return "Mechanic";
                case ProfessionType.Carpenter: return "Carpenter";
                case ProfessionType.Cook: return "Cook";
                case ProfessionType.Electrician: return "Electrician";
                case ProfessionType.Farmer: return "Farmer";
                case ProfessionType.SecurityGuard: return "Security Guard";
                case ProfessionType.Teacher: return "Teacher";
                case ProfessionType.WarehouseWorker: return "Warehouse Worker";
                default: return "Unemployed";
            }
        }

        public static string TraitName(TraitType trait)
        {
            switch (trait)
            {
                case TraitType.Strong: return "Strong";
                case TraitType.Agile: return "Agile";
                case TraitType.Resilient: return "Resilient";
                case TraitType.Organized: return "Organized";
                case TraitType.GoodMemory: return "Good Memory";
                case TraitType.Insomniac: return "Insomniac";
                case TraitType.Smoker: return "Smoker";
                case TraitType.Clumsy: return "Clumsy";
                case TraitType.Anxious: return "Anxious";
                default: return "Weak";
            }
        }

        public static string VehicleName(VehicleType type)
        {
            switch (type)
            {
                case VehicleType.Van: return "Van";
                case VehicleType.Pickup: return "Pickup";
                case VehicleType.Ambulance: return "Ambulance";
                case VehicleType.PoliceCar: return "Police Cruiser";
                case VehicleType.Truck: return "Cargo Truck";
                default: return "Sedan";
            }
        }

        public static string ActionName(ActionKind kind)
        {
            switch (kind)
            {
                case ActionKind.SearchContainer: return "Searching";
                case ActionKind.Craft: return "Crafting";
                case ActionKind.Build: return "Building";
                case ActionKind.TreatInjury: return "Treating injury";
                case ActionKind.Cook: return "Cooking";
                case ActionKind.BoilWater: return "Boiling water";
                case ActionKind.PurifyWater: return "Purifying water";
                case ActionKind.Refuel: return "Refueling";
                case ActionKind.RepairVehicle: return "Repairing vehicle";
                case ActionKind.ReplaceTire: return "Changing tire";
                case ActionKind.ReplaceBattery: return "Changing battery";
                case ActionKind.ReadBook: return "Reading";
                case ActionKind.CollectWater: return "Collecting water";
                case ActionKind.Disassemble: return "Disassembling";
                case ActionKind.DisarmAlarm: return "Disarming alarm";
                case ActionKind.PlantSeed: return "Planting seeds";
                case ActionKind.Harvest: return "Harvesting";
                case ActionKind.Forage: return "Foraging";
                case ActionKind.Fish: return "Fishing";
                default: return "Working";
            }
        }
    }
}
