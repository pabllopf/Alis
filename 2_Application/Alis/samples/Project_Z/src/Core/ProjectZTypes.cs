// --------------------------------------------------------------------------
//  File:ProjectZTypes.cs
//  Alis: PROJECT Z - core enums, rules, options, events and value types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The project constants class
    /// </summary>
    public static class ProjectZConstants
    {
        /// <summary>
        /// The world size
        /// </summary>
        public const int WorldSize = 128;
        /// <summary>
        /// The block size
        /// </summary>
        public const int BlockSize = 16;
        /// <summary>
        /// The blocks per side
        /// </summary>
        public const int BlocksPerSide = 8;
        /// <summary>
        /// The chunk size
        /// </summary>
        public const int ChunkSize = 16;
        /// <summary>
        /// The chunk size
        /// </summary>
        public const int TilesPerChunk = ChunkSize * ChunkSize;
        /// <summary>
        /// The tile size
        /// </summary>
        public const float TileSize = 32f;
        /// <summary>
        /// The fixed step
        /// </summary>
        public const double FixedStep = 1.0 / 60.0;
        /// <summary>
        /// The version
        /// </summary>
        public const int Version = 1;
    }

    /// <summary>
    /// The game mode enum
    /// </summary>
    public enum GameMode { /// <summary>
/// The survival game mode
/// </summary>
Survival = 0, /// <summary>
/// The permadeath game mode
/// </summary>
Permadeath = 1, /// <summary>
/// The sandbox game mode
/// </summary>
Sandbox = 2 }

    /// <summary>
    /// The district enum
    /// </summary>
    public enum District
    {
        /// <summary>
        /// The residential district
        /// </summary>
        Residential = 0, /// <summary>
/// The downtown district
/// </summary>
Downtown = 1, /// <summary>
/// The commercial district
/// </summary>
Commercial = 2, /// <summary>
/// The hospital district
/// </summary>
Hospital = 3, /// <summary>
/// The police district
/// </summary>
Police = 4, /// <summary>
/// The industrial district
/// </summary>
Industrial = 5,
        /// <summary>
        /// The gas station district
        /// </summary>
        GasStation = 6, /// <summary>
/// The supermarket district
/// </summary>
Supermarket = 7, /// <summary>
/// The warehouse district
/// </summary>
Warehouse = 8, /// <summary>
/// The school district
/// </summary>
School = 9, /// <summary>
/// The farm district
/// </summary>
Farm = 10, /// <summary>
/// The forest district
/// </summary>
Forest = 11,
        /// <summary>
        /// The rural district
        /// </summary>
        Rural = 12, /// <summary>
/// The abandoned district
/// </summary>
Abandoned = 13, /// <summary>
/// The military district
/// </summary>
Military = 14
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
    /// The time of day phase enum
    /// </summary>
    public enum TimeOfDayPhase { /// <summary>
/// The dawn time of day phase
/// </summary>
Dawn = 0, /// <summary>
/// The day time of day phase
/// </summary>
Day = 1, /// <summary>
/// The dusk time of day phase
/// </summary>
Dusk = 2, /// <summary>
/// The night time of day phase
/// </summary>
Night = 3 }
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
/// The overcast weather kind
/// </summary>
Overcast = 2, /// <summary>
/// The rain weather kind
/// </summary>
Rain = 3, /// <summary>
/// The storm weather kind
/// </summary>
Storm = 4, /// <summary>
/// The fog weather kind
/// </summary>
Fog = 5, /// <summary>
/// The snow weather kind
/// </summary>
Snow = 6, /// <summary>
/// The heatwave weather kind
/// </summary>
Heatwave = 7, /// <summary>
/// The cold snap weather kind
/// </summary>
ColdSnap = 8 }

    /// <summary>
    /// The tile kind enum
    /// </summary>
    public enum TileKind
    {
        /// <summary>
        /// The grass tile kind
        /// </summary>
        Grass = 0, /// <summary>
/// The dirt tile kind
/// </summary>
Dirt = 1, /// <summary>
/// The road tile kind
/// </summary>
Road = 2, /// <summary>
/// The sidewalk tile kind
/// </summary>
Sidewalk = 3, /// <summary>
/// The floor tile kind
/// </summary>
Floor = 4, /// <summary>
/// The wall tile kind
/// </summary>
Wall = 5, /// <summary>
/// The door tile kind
/// </summary>
Door = 6, /// <summary>
/// The window tile kind
/// </summary>
Window = 7,
        /// <summary>
        /// The furniture tile kind
        /// </summary>
        Furniture = 8, /// <summary>
/// The rubble tile kind
/// </summary>
Rubble = 9, /// <summary>
/// The water tile kind
/// </summary>
Water = 10, /// <summary>
/// The tree tile kind
/// </summary>
Tree = 11, /// <summary>
/// The fence tile kind
/// </summary>
Fence = 12, /// <summary>
/// The farmland tile kind
/// </summary>
Farmland = 13, /// <summary>
/// The concrete tile kind
/// </summary>
Concrete = 14
    }

    /// <summary>
    /// The prop kind enum
    /// </summary>
    public enum PropKind
    {
        /// <summary>
        /// The none prop kind
        /// </summary>
        None = 0, /// <summary>
/// The table prop kind
/// </summary>
Table = 1, /// <summary>
/// The chair prop kind
/// </summary>
Chair = 2, /// <summary>
/// The bed prop kind
/// </summary>
Bed = 3, /// <summary>
/// The fridge prop kind
/// </summary>
Fridge = 4, /// <summary>
/// The stove prop kind
/// </summary>
Stove = 5, /// <summary>
/// The shelf prop kind
/// </summary>
Shelf = 6, /// <summary>
/// The wardrobe prop kind
/// </summary>
Wardrobe = 7,
        /// <summary>
        /// The drawer prop kind
        /// </summary>
        Drawer = 8, /// <summary>
/// The crate prop kind
/// </summary>
Crate = 9, /// <summary>
/// The locker prop kind
/// </summary>
Locker = 10, /// <summary>
/// The counter prop kind
/// </summary>
Counter = 11, /// <summary>
/// The workbench prop kind
/// </summary>
Workbench = 12, /// <summary>
/// The couch prop kind
/// </summary>
Couch = 13, /// <summary>
/// The trash prop kind
/// </summary>
Trash = 14,
        /// <summary>
        /// The sink prop kind
        /// </summary>
        Sink = 15, /// <summary>
/// The toilet prop kind
/// </summary>
Toilet = 16, /// <summary>
/// The computer prop kind
/// </summary>
Computer = 17, /// <summary>
/// The generator prop kind
/// </summary>
Generator = 18, /// <summary>
/// The fuel pump prop kind
/// </summary>
FuelPump = 19, /// <summary>
/// The water collector prop kind
/// </summary>
WaterCollector = 20, /// <summary>
/// The trap prop kind
/// </summary>
Trap = 21
    }

    /// <summary>
    /// The container kind enum
    /// </summary>
    public enum ContainerKind { /// <summary>
/// The fridge container kind
/// </summary>
Fridge = 0, /// <summary>
/// The wardrobe container kind
/// </summary>
Wardrobe = 1, /// <summary>
/// The drawer container kind
/// </summary>
Drawer = 2, /// <summary>
/// The shelf container kind
/// </summary>
Shelf = 3, /// <summary>
/// The crate container kind
/// </summary>
Crate = 4, /// <summary>
/// The locker container kind
/// </summary>
Locker = 5, /// <summary>
/// The trash container kind
/// </summary>
Trash = 6, /// <summary>
/// The counter container kind
/// </summary>
Counter = 7 }

    /// <summary>
    /// The building type enum
    /// </summary>
    public enum BuildingType
    {
        /// <summary>
        /// The house building type
        /// </summary>
        House = 0, /// <summary>
/// The apartment building type
/// </summary>
Apartment = 1, /// <summary>
/// The shop building type
/// </summary>
Shop = 2, /// <summary>
/// The office building type
/// </summary>
Office = 3, /// <summary>
/// The hospital building type
/// </summary>
Hospital = 4, /// <summary>
/// The police station building type
/// </summary>
PoliceStation = 5, /// <summary>
/// The garage building type
/// </summary>
Garage = 6,
        /// <summary>
        /// The warehouse building type
        /// </summary>
        Warehouse = 7, /// <summary>
/// The restaurant building type
/// </summary>
Restaurant = 8, /// <summary>
/// The workshop building type
/// </summary>
Workshop = 9, /// <summary>
/// The school building type
/// </summary>
School = 10, /// <summary>
/// The farmhouse building type
/// </summary>
Farmhouse = 11, /// <summary>
/// The barn building type
/// </summary>
Barn = 12, /// <summary>
/// The cabin building type
/// </summary>
Cabin = 13,
        /// <summary>
        /// The military building type
        /// </summary>
        Military = 14, /// <summary>
/// The gas station building type
/// </summary>
GasStation = 15, /// <summary>
/// The supermarket building type
/// </summary>
Supermarket = 16
    }

    /// <summary>
    /// The item category enum
    /// </summary>
    public enum ItemCategory
    {
        /// <summary>
        /// The food item category
        /// </summary>
        Food = 0, /// <summary>
/// The drink item category
/// </summary>
Drink = 1, /// <summary>
/// The weapon item category
/// </summary>
Weapon = 2, /// <summary>
/// The ammo item category
/// </summary>
Ammo = 3, /// <summary>
/// The tool item category
/// </summary>
Tool = 4, /// <summary>
/// The material item category
/// </summary>
Material = 5, /// <summary>
/// The medical item category
/// </summary>
Medical = 6, /// <summary>
/// The clothing item category
/// </summary>
Clothing = 7,
        /// <summary>
        /// The book item category
        /// </summary>
        Book = 8, /// <summary>
/// The electronic item category
/// </summary>
Electronic = 9, /// <summary>
/// The mechanical item category
/// </summary>
Mechanical = 10, /// <summary>
/// The special item category
/// </summary>
Special = 11
    }

    /// <summary>
    /// The equipment slot enum
    /// </summary>
    public enum EquipmentSlot { /// <summary>
/// The weapon equipment slot
/// </summary>
Weapon = 0, /// <summary>
/// The bag equipment slot
/// </summary>
Bag = 1, /// <summary>
/// The body equipment slot
/// </summary>
Body = 2, /// <summary>
/// The feet equipment slot
/// </summary>
Feet = 3, /// <summary>
/// The head equipment slot
/// </summary>
Head = 4, /// <summary>
/// The light equipment slot
/// </summary>
Light = 5 }

    /// <summary>
    /// The construction type enum
    /// </summary>
    public enum ConstructionType
    {
        /// <summary>
        /// The wall construction type
        /// </summary>
        Wall = 0, /// <summary>
/// The floor construction type
/// </summary>
Floor = 1, /// <summary>
/// The door construction type
/// </summary>
Door = 2, /// <summary>
/// The window construction type
/// </summary>
Window = 3, /// <summary>
/// The barricade construction type
/// </summary>
Barricade = 4, /// <summary>
/// The fence construction type
/// </summary>
Fence = 5, /// <summary>
/// The storage construction type
/// </summary>
Storage = 6, /// <summary>
/// The table construction type
/// </summary>
Table = 7,
        /// <summary>
        /// The bed construction type
        /// </summary>
        Bed = 8, /// <summary>
/// The generator construction type
/// </summary>
Generator = 9, /// <summary>
/// The trap construction type
/// </summary>
Trap = 10, /// <summary>
/// The stairs construction type
/// </summary>
Stairs = 11, /// <summary>
/// The water collector construction type
/// </summary>
WaterCollector = 12
    }

    /// <summary>
    /// The radio message kind enum
    /// </summary>
    public enum RadioMessageKind { /// <summary>
/// The emergency radio message kind
/// </summary>
Emergency = 0, /// <summary>
/// The weather radio message kind
/// </summary>
Weather = 1, /// <summary>
/// The location radio message kind
/// </summary>
Location = 2, /// <summary>
/// The survivor radio message kind
/// </summary>
Survivor = 3, /// <summary>
/// The static radio message kind
/// </summary>
Static = 4 }

    /// <summary>
    /// The medical effect enum
    /// </summary>
    public enum MedicalEffect
    {
        /// <summary>
        /// The none medical effect
        /// </summary>
        None = 0, /// <summary>
/// The bandage medical effect
/// </summary>
Bandage = 1, /// <summary>
/// The disinfect medical effect
/// </summary>
Disinfect = 2, /// <summary>
/// The painkiller medical effect
/// </summary>
Painkiller = 3, /// <summary>
/// The antibiotic medical effect
/// </summary>
Antibiotic = 4, /// <summary>
/// The splint medical effect
/// </summary>
Splint = 5, /// <summary>
/// The suture medical effect
/// </summary>
Suture = 6,
        /// <summary>
        /// The heal medical effect
        /// </summary>
        Heal = 7, /// <summary>
/// The vitamins medical effect
/// </summary>
Vitamins = 8, /// <summary>
/// The purify medical effect
/// </summary>
Purify = 9, /// <summary>
/// The calm medical effect
/// </summary>
Calm = 10
    }

    /// <summary>
    /// The body part enum
    /// </summary>
    public enum BodyPart
    {
        /// <summary>
        /// The head body part
        /// </summary>
        Head = 0, /// <summary>
/// The neck body part
/// </summary>
Neck = 1, /// <summary>
/// The torso body part
/// </summary>
Torso = 2, /// <summary>
/// The left arm body part
/// </summary>
LeftArm = 3, /// <summary>
/// The right arm body part
/// </summary>
RightArm = 4, /// <summary>
/// The left hand body part
/// </summary>
LeftHand = 5, /// <summary>
/// The right hand body part
/// </summary>
RightHand = 6,
        /// <summary>
        /// The left leg body part
        /// </summary>
        LeftLeg = 7, /// <summary>
/// The right leg body part
/// </summary>
RightLeg = 8, /// <summary>
/// The left foot body part
/// </summary>
LeftFoot = 9, /// <summary>
/// The right foot body part
/// </summary>
RightFoot = 10
    }

    /// <summary>
    /// The injury type enum
    /// </summary>
    public enum InjuryType
    {
        /// <summary>
        /// The cut injury type
        /// </summary>
        Cut = 0, /// <summary>
/// The bite injury type
/// </summary>
Bite = 1, /// <summary>
/// The scratch injury type
/// </summary>
Scratch = 2, /// <summary>
/// The fracture injury type
/// </summary>
Fracture = 3, /// <summary>
/// The bleeding injury type
/// </summary>
Bleeding = 4, /// <summary>
/// The burn injury type
/// </summary>
Burn = 5, /// <summary>
/// The bruise injury type
/// </summary>
Bruise = 6, /// <summary>
/// The sprain injury type
/// </summary>
Sprain = 7,
        /// <summary>
        /// The infection injury type
        /// </summary>
        Infection = 8, /// <summary>
/// The deep wound injury type
/// </summary>
DeepWound = 9
    }

    /// <summary>
    /// The death cause enum
    /// </summary>
    public enum DeathCause
    {
        /// <summary>
        /// The none death cause
        /// </summary>
        None = 0, /// <summary>
/// The zombie attack death cause
/// </summary>
ZombieAttack = 1, /// <summary>
/// The bleeding death cause
/// </summary>
Bleeding = 2, /// <summary>
/// The infection death cause
/// </summary>
Infection = 3, /// <summary>
/// The starvation death cause
/// </summary>
Starvation = 4, /// <summary>
/// The dehydration death cause
/// </summary>
Dehydration = 5,
        /// <summary>
        /// The exposure death cause
        /// </summary>
        Exposure = 6, /// <summary>
/// The exhaustion death cause
/// </summary>
Exhaustion = 7, /// <summary>
/// The fire death cause
/// </summary>
Fire = 8, /// <summary>
/// The vehicle accident death cause
/// </summary>
VehicleAccident = 9, /// <summary>
/// The other death cause
/// </summary>
Other = 10
    }

    /// <summary>
    /// The zombie type enum
    /// </summary>
    public enum ZombieType { /// <summary>
/// The standard zombie type
/// </summary>
Standard = 0, /// <summary>
/// The runner zombie type
/// </summary>
Runner = 1, /// <summary>
/// The brute zombie type
/// </summary>
Brute = 2, /// <summary>
/// The crawler zombie type
/// </summary>
Crawler = 3, /// <summary>
/// The recently infected zombie type
/// </summary>
RecentlyInfected = 4, /// <summary>
/// The deteriorated zombie type
/// </summary>
Deteriorated = 5 }

    /// <summary>
    /// The zombie state enum
    /// </summary>
    public enum ZombieState
    {
        /// <summary>
        /// The idle zombie state
        /// </summary>
        Idle = 0, /// <summary>
/// The wander zombie state
/// </summary>
Wander = 1, /// <summary>
/// The patrol zombie state
/// </summary>
Patrol = 2, /// <summary>
/// The investigate zombie state
/// </summary>
Investigate = 3, /// <summary>
/// The alert zombie state
/// </summary>
Alert = 4, /// <summary>
/// The chase zombie state
/// </summary>
Chase = 5, /// <summary>
/// The attack zombie state
/// </summary>
Attack = 6,
        /// <summary>
        /// The search zombie state
        /// </summary>
        Search = 7, /// <summary>
/// The feed zombie state
/// </summary>
Feed = 8, /// <summary>
/// The stagger zombie state
/// </summary>
Stagger = 9, /// <summary>
/// The fallen zombie state
/// </summary>
Fallen = 10, /// <summary>
/// The dead zombie state
/// </summary>
Dead = 11
    }

    /// <summary>
    /// The hit zone enum
    /// </summary>
    public enum HitZone { /// <summary>
/// The head hit zone
/// </summary>
Head = 0, /// <summary>
/// The torso hit zone
/// </summary>
Torso = 1, /// <summary>
/// The arm hit zone
/// </summary>
Arm = 2, /// <summary>
/// The leg hit zone
/// </summary>
Leg = 3 }

    /// <summary>
    /// The noise type enum
    /// </summary>
    public enum NoiseType { /// <summary>
/// The footstep noise type
/// </summary>
Footstep = 0, /// <summary>
/// The run noise type
/// </summary>
Run = 1, /// <summary>
/// The door noise type
/// </summary>
Door = 2, /// <summary>
/// The window break noise type
/// </summary>
WindowBreak = 3, /// <summary>
/// The gunshot noise type
/// </summary>
Gunshot = 4, /// <summary>
/// The melee noise type
/// </summary>
Melee = 5, /// <summary>
/// The vehicle noise type
/// </summary>
Vehicle = 6, /// <summary>
/// The alarm noise type
/// </summary>
Alarm = 7, /// <summary>
/// The explosion noise type
/// </summary>
Explosion = 8, /// <summary>
/// The item drop noise type
/// </summary>
ItemDrop = 9, /// <summary>
/// The zombie groan noise type
/// </summary>
ZombieGroan = 10, /// <summary>
/// The trap noise type
/// </summary>
Trap = 11, /// <summary>
/// The plane noise type
/// </summary>
Plane = 12, /// <summary>
/// The fire noise type
/// </summary>
Fire = 13 }

    /// <summary>
    /// The skill type enum
    /// </summary>
    public enum SkillType
    {
        /// <summary>
        /// The strength skill type
        /// </summary>
        Strength = 0, /// <summary>
/// The endurance skill type
/// </summary>
Endurance = 1, /// <summary>
/// The speed skill type
/// </summary>
Speed = 2, /// <summary>
/// The melee skill type
/// </summary>
Melee = 3, /// <summary>
/// The firearms skill type
/// </summary>
Firearms = 4, /// <summary>
/// The carpentry skill type
/// </summary>
Carpentry = 5, /// <summary>
/// The mechanics skill type
/// </summary>
Mechanics = 6,
        /// <summary>
        /// The electrical skill type
        /// </summary>
        Electrical = 7, /// <summary>
/// The cooking skill type
/// </summary>
Cooking = 8, /// <summary>
/// The farming skill type
/// </summary>
Farming = 9, /// <summary>
/// The first aid skill type
/// </summary>
FirstAid = 10, /// <summary>
/// The fishing skill type
/// </summary>
Fishing = 11, /// <summary>
/// The foraging skill type
/// </summary>
Foraging = 12, /// <summary>
/// The stealth skill type
/// </summary>
Stealth = 13
    }

    /// <summary>
    /// The profession type enum
    /// </summary>
    public enum ProfessionType
    {
        /// <summary>
        /// The unemployed profession type
        /// </summary>
        Unemployed = 0, /// <summary>
/// The firefighter profession type
/// </summary>
Firefighter = 1, /// <summary>
/// The police officer profession type
/// </summary>
PoliceOfficer = 2, /// <summary>
/// The doctor profession type
/// </summary>
Doctor = 3, /// <summary>
/// The mechanic profession type
/// </summary>
Mechanic = 4, /// <summary>
/// The carpenter profession type
/// </summary>
Carpenter = 5,
        /// <summary>
        /// The cook profession type
        /// </summary>
        Cook = 6, /// <summary>
/// The electrician profession type
/// </summary>
Electrician = 7, /// <summary>
/// The farmer profession type
/// </summary>
Farmer = 8, /// <summary>
/// The security guard profession type
/// </summary>
SecurityGuard = 9, /// <summary>
/// The teacher profession type
/// </summary>
Teacher = 10, /// <summary>
/// The warehouse worker profession type
/// </summary>
WarehouseWorker = 11
    }

    /// <summary>
    /// The trait type enum
    /// </summary>
    public enum TraitType
    {
        /// <summary>
        /// The strong trait type
        /// </summary>
        Strong = 0, /// <summary>
/// The agile trait type
/// </summary>
Agile = 1, /// <summary>
/// The resilient trait type
/// </summary>
Resilient = 2, /// <summary>
/// The organized trait type
/// </summary>
Organized = 3, /// <summary>
/// The good memory trait type
/// </summary>
GoodMemory = 4, /// <summary>
/// The insomniac trait type
/// </summary>
Insomniac = 5, /// <summary>
/// The smoker trait type
/// </summary>
Smoker = 6,
        /// <summary>
        /// The clumsy trait type
        /// </summary>
        Clumsy = 7, /// <summary>
/// The anxious trait type
/// </summary>
Anxious = 8, /// <summary>
/// The weak trait type
/// </summary>
Weak = 9
    }

    /// <summary>
    /// The vehicle type enum
    /// </summary>
    public enum VehicleType { /// <summary>
/// The car vehicle type
/// </summary>
Car = 0, /// <summary>
/// The van vehicle type
/// </summary>
Van = 1, /// <summary>
/// The pickup vehicle type
/// </summary>
Pickup = 2, /// <summary>
/// The ambulance vehicle type
/// </summary>
Ambulance = 3, /// <summary>
/// The police car vehicle type
/// </summary>
PoliceCar = 4, /// <summary>
/// The truck vehicle type
/// </summary>
Truck = 5 }

    /// <summary>
    /// The survivor personality enum
    /// </summary>
    public enum SurvivorPersonality { /// <summary>
/// The brave survivor personality
/// </summary>
Brave = 0, /// <summary>
/// The cautious survivor personality
/// </summary>
Cautious = 1, /// <summary>
/// The kind survivor personality
/// </summary>
Kind = 2, /// <summary>
/// The greedy survivor personality
/// </summary>
Greedy = 3, /// <summary>
/// The loner survivor personality
/// </summary>
Loner = 4, /// <summary>
/// The optimistic survivor personality
/// </summary>
Optimistic = 5, /// <summary>
/// The nervous survivor personality
/// </summary>
Nervous = 6, /// <summary>
/// The practical survivor personality
/// </summary>
Practical = 7 }

    /// <summary>
    /// The survivor task enum
    /// </summary>
    public enum SurvivorTask { /// <summary>
/// The idle survivor task
/// </summary>
Idle = 0, /// <summary>
/// The follow survivor task
/// </summary>
Follow = 1, /// <summary>
/// The scavenge survivor task
/// </summary>
Scavenge = 2, /// <summary>
/// The gather water survivor task
/// </summary>
GatherWater = 3, /// <summary>
/// The rest survivor task
/// </summary>
Rest = 4, /// <summary>
/// The defend survivor task
/// </summary>
Defend = 5, /// <summary>
/// The build survivor task
/// </summary>
Build = 6, /// <summary>
/// The repair survivor task
/// </summary>
Repair = 7, /// <summary>
/// The cook survivor task
/// </summary>
Cook = 8 }

    /// <summary>
    /// The event kind enum
    /// </summary>
    public enum EventKind
    {
        /// <summary>
        /// The building alarm event kind
        /// </summary>
        BuildingAlarm = 0, /// <summary>
/// The fire event kind
/// </summary>
Fire = 1, /// <summary>
/// The wandering horde event kind
/// </summary>
WanderingHorde = 2, /// <summary>
/// The survivor group event kind
/// </summary>
SurvivorGroup = 3, /// <summary>
/// The abandoned vehicle event kind
/// </summary>
AbandonedVehicle = 4, /// <summary>
/// The power cut event kind
/// </summary>
PowerCut = 5,
        /// <summary>
        /// The heavy rain event kind
        /// </summary>
        HeavyRain = 6, /// <summary>
/// The radio signal event kind
/// </summary>
RadioSignal = 7, /// <summary>
/// The plane flyover event kind
/// </summary>
PlaneFlyover = 8, /// <summary>
/// The contaminated zone event kind
/// </summary>
ContaminatedZone = 9, /// <summary>
/// The hostile camp event kind
/// </summary>
HostileCamp = 10
    }

    /// <summary>
    /// The action kind enum
    /// </summary>
    public enum ActionKind
    {
        /// <summary>
        /// The none action kind
        /// </summary>
        None = 0, /// <summary>
/// The search container action kind
/// </summary>
SearchContainer = 1, /// <summary>
/// The craft action kind
/// </summary>
Craft = 2, /// <summary>
/// The build action kind
/// </summary>
Build = 3, /// <summary>
/// The treat injury action kind
/// </summary>
TreatInjury = 4, /// <summary>
/// The cook action kind
/// </summary>
Cook = 5, /// <summary>
/// The boil water action kind
/// </summary>
BoilWater = 6,
        /// <summary>
        /// The purify water action kind
        /// </summary>
        PurifyWater = 7, /// <summary>
/// The refuel action kind
/// </summary>
Refuel = 8, /// <summary>
/// The repair vehicle action kind
/// </summary>
RepairVehicle = 9, /// <summary>
/// The replace tire action kind
/// </summary>
ReplaceTire = 10, /// <summary>
/// The replace battery action kind
/// </summary>
ReplaceBattery = 11, /// <summary>
/// The read book action kind
/// </summary>
ReadBook = 12,
        /// <summary>
        /// The collect water action kind
        /// </summary>
        CollectWater = 13, /// <summary>
/// The disassemble action kind
/// </summary>
Disassemble = 14, /// <summary>
/// The disarm alarm action kind
/// </summary>
DisarmAlarm = 15, /// <summary>
/// The plant seed action kind
/// </summary>
PlantSeed = 16, /// <summary>
/// The harvest action kind
/// </summary>
Harvest = 17, /// <summary>
/// The forage action kind
/// </summary>
Forage = 18, /// <summary>
/// The fish action kind
/// </summary>
Fish = 19
    }

    /// <summary>
    /// The game event type enum
    /// </summary>
    public enum GameEventType
    {
        /// <summary>
        /// The info game event type
        /// </summary>
        Info = 0, /// <summary>
/// The warning game event type
/// </summary>
Warning = 1, /// <summary>
/// The combat game event type
/// </summary>
Combat = 2, /// <summary>
/// The injury game event type
/// </summary>
Injury = 3, /// <summary>
/// The infection game event type
/// </summary>
Infection = 4, /// <summary>
/// The zombie killed game event type
/// </summary>
ZombieKilled = 5, /// <summary>
/// The noise game event type
/// </summary>
Noise = 6, /// <summary>
/// The loot game event type
/// </summary>
Loot = 7,
        /// <summary>
        /// The crafted game event type
        /// </summary>
        Crafted = 8, /// <summary>
/// The built game event type
/// </summary>
Built = 9, /// <summary>
/// The vehicle game event type
/// </summary>
Vehicle = 10, /// <summary>
/// The npc game event type
/// </summary>
Npc = 11, /// <summary>
/// The world event game event type
/// </summary>
WorldEvent = 12, /// <summary>
/// The radio game event type
/// </summary>
Radio = 13, /// <summary>
/// The death game event type
/// </summary>
Death = 14, /// <summary>
/// The level up game event type
/// </summary>
LevelUp = 15,
        /// <summary>
        /// The save game event type
        /// </summary>
        Save = 16, /// <summary>
/// The skill game event type
/// </summary>
Skill = 17
    }

    /// <summary>
    /// The tile point
    /// </summary>
    public struct TilePoint
    {
        /// <summary>
        /// The 
        /// </summary>
        public int X;
        /// <summary>
        /// The 
        /// </summary>
        public int Y;
        /// <summary>
        /// Initializes a new instance of the <see cref="TilePoint"/> class
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public TilePoint(int x, int y) { X = x; Y = y; }
    }

    /// <summary>
    /// The game event
    /// </summary>
    public struct GameEvent
    {
        /// <summary>
        /// The type
        /// </summary>
        public GameEventType Type;
        /// <summary>
        /// The message
        /// </summary>
        public string Message;
        /// <summary>
        /// The radius
        /// </summary>
        public float X, Y, Radius;
        /// <summary>
        /// The value
        /// </summary>
        public int Value;
        /// <summary>
        /// The data
        /// </summary>
        public string Data;
        /// <summary>
        /// The success
        /// </summary>
        public bool Success;
    }

    /// <summary>
    /// The noise stimulus class
    /// </summary>
    public sealed class NoiseStimulus
    {
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius;
        /// <summary>
        /// The intensity
        /// </summary>
        public float Intensity = 1f;
        /// <summary>
        /// The duration
        /// </summary>
        public float Duration = 0.25f;
        /// <summary>
        /// The age
        /// </summary>
        public float Age;
        /// <summary>
        /// The type
        /// </summary>
        public NoiseType Type;
        /// <summary>
        /// The alerted
        /// </summary>
        public bool Alerted;
    }

    /// <summary>
    /// The corpse class
    /// </summary>
    public sealed class Corpse
    {
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The zombie type
        /// </summary>
        public ZombieType ZombieType;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The age hours
        /// </summary>
        public float AgeHours;
        /// <summary>
        /// The is survivor
        /// </summary>
        public bool IsSurvivor;
        /// <summary>
        /// The fed
        /// </summary>
        public bool Fed;
    }

    /// <summary>
    /// The pending action class
    /// </summary>
    public sealed class PendingAction
    {
        /// <summary>
        /// The none
        /// </summary>
        public ActionKind Kind = ActionKind.None;
        /// <summary>
        /// The empty
        /// </summary>
        public string Label = string.Empty;
        /// <summary>
        /// The target id
        /// </summary>
        public int TargetId = -1;
        /// <summary>
        /// The tile
        /// </summary>
        public int TileX = -1, TileY = -1;
        /// <summary>
        /// The empty
        /// </summary>
        public string RecipeId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ItemId = string.Empty;
        /// <summary>
        /// The injury index
        /// </summary>
        public int InjuryIndex = -1;
        /// <summary>
        /// The torso
        /// </summary>
        public BodyPart BodyPart = BodyPart.Torso;
        /// <summary>
        /// The extra
        /// </summary>
        public int Extra = -1;
        /// <summary>
        /// The duration
        /// </summary>
        public float Duration;
        /// <summary>
        /// The elapsed
        /// </summary>
        public float Elapsed;
        /// <summary>
        /// The consumes item
        /// </summary>
        public bool ConsumesItem;
    }

    /// <summary>Rules that govern simulation, difficulty and death handling. Stored with the world.</summary>
    public sealed class ProjectZRules
    {
        /// <summary>
        /// The survival
        /// </summary>
        public GameMode Mode = GameMode.Survival;
        /// <summary>
        /// The permadeath
        /// </summary>
        public bool Permadeath;
        /// <summary>
        /// The infection enabled
        /// </summary>
        public bool InfectionEnabled = true;
        /// <summary>
        /// The bite infection chance
        /// </summary>
        public float BiteInfectionChance = 0.75f;
        /// <summary>
        /// The scratch infection chance
        /// </summary>
        public float ScratchInfectionChance = 0.12f;
        /// <summary>
        /// The deep wound infection chance
        /// </summary>
        public float DeepWoundInfectionChance = 0.25f;
        /// <summary>
        /// The incubation hours
        /// </summary>
        public float IncubationHours = 24f;
        /// <summary>
        /// The incubation variance hours
        /// </summary>
        public float IncubationVarianceHours = 12f;
        /// <summary>
        /// The terminal hours
        /// </summary>
        public float TerminalHours = 48f;
        /// <summary>
        /// The loot abundance
        /// </summary>
        public float LootAbundance = 1f;
        /// <summary>
        /// The zombie population multiplier
        /// </summary>
        public float ZombiePopulationMultiplier = 1f;
        /// <summary>
        /// The time minutes per second
        /// </summary>
        public float TimeMinutesPerSecond = 1f;
        /// <summary>
        /// The need rate scale
        /// </summary>
        public float NeedRateScale = 1f;
        /// <summary>
        /// The zombie damage scale
        /// </summary>
        public float ZombieDamageScale = 1f;
        /// <summary>
        /// The day night enabled
        /// </summary>
        public bool DayNightEnabled = true;
        /// <summary>
        /// The weather enabled
        /// </summary>
        public bool WeatherEnabled = true;
        /// <summary>
        /// The needs enabled
        /// </summary>
        public bool NeedsEnabled = true;
        /// <summary>
        /// The events enabled
        /// </summary>
        public bool EventsEnabled = true;
        /// <summary>
        /// The hordes enabled
        /// </summary>
        public bool HordesEnabled = true;
        /// <summary>
        /// The manual save allowed
        /// </summary>
        public bool ManualSaveAllowed = true;
        /// <summary>
        /// The allow new character after death
        /// </summary>
        public bool AllowNewCharacterAfterDeath = true;
        /// <summary>
        /// The zombie respawn
        /// </summary>
        public bool ZombieRespawn = false;
        /// <summary>
        /// The zombie respawn hours
        /// </summary>
        public float ZombieRespawnHours = 72f;
    }

    /// <summary>
    /// The project game options class
    /// </summary>
    public sealed class ProjectZGameOptions
    {
        /// <summary>
        /// The player name
        /// </summary>
        public string PlayerName = "Alex";
        /// <summary>
        /// The unemployed
        /// </summary>
        public ProfessionType Profession = ProfessionType.Unemployed;
        /// <summary>
        /// The trait type
        /// </summary>
        public List<TraitType> Traits = new List<TraitType>();
        /// <summary>
        /// The survival
        /// </summary>
        public GameMode Mode = GameMode.Survival;
        /// <summary>
        /// The use custom seed
        /// </summary>
        public bool UseCustomSeed;
        /// <summary>
        /// The seed
        /// </summary>
        public ulong Seed = 20260417UL;
        /// <summary>
        /// The time minutes per second
        /// </summary>
        public float TimeMinutesPerSecond = 1f;
        /// <summary>
        /// The infection enabled
        /// </summary>
        public bool InfectionEnabled = true;
        /// <summary>
        /// The infection chance scale
        /// </summary>
        public float InfectionChanceScale = 1f;
        /// <summary>
        /// The loot abundance
        /// </summary>
        public float LootAbundance = 1f;
        /// <summary>
        /// The zombie population multiplier
        /// </summary>
        public float ZombiePopulationMultiplier = 1f;
        /// <summary>
        /// The need rate scale
        /// </summary>
        public float NeedRateScale = 1f;
        /// <summary>
        /// The zombie damage scale
        /// </summary>
        public float ZombieDamageScale = 1f;
        /// <summary>
        /// The day night enabled
        /// </summary>
        public bool DayNightEnabled = true;
        /// <summary>
        /// The weather enabled
        /// </summary>
        public bool WeatherEnabled = true;
        /// <summary>
        /// The events enabled
        /// </summary>
        public bool EventsEnabled = true;
        /// <summary>
        /// The hordes enabled
        /// </summary>
        public bool HordesEnabled = true;
        /// <summary>
        /// The manual save allowed
        /// </summary>
        public bool ManualSaveAllowed = true;
        /// <summary>
        /// The allow new character after death
        /// </summary>
        public bool AllowNewCharacterAfterDeath = true;

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The project game options</returns>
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

        /// <summary>
        /// Builds the rules
        /// </summary>
        /// <returns>The rules</returns>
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

    /// <summary>
    /// The enum names class
    /// </summary>
    public static class EnumNames
    {
        /// <summary>
        /// Modes the name using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        public static string ModeName(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Permadeath: return "Permadeath";
                case GameMode.Sandbox: return "Sandbox";
                default: return "Survival";
            }
        }

        /// <summary>
        /// Districts the name using the specified district
        /// </summary>
        /// <param name="district">The district</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Buildings the name using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Bodies the part name using the specified part
        /// </summary>
        /// <param name="part">The part</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Injuries the name using the specified injury
        /// </summary>
        /// <param name="injury">The injury</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Zombies the type name using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Zombies the state name using the specified state
        /// </summary>
        /// <param name="state">The state</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Skills the name using the specified skill
        /// </summary>
        /// <param name="skill">The skill</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Professions the name using the specified profession
        /// </summary>
        /// <param name="profession">The profession</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Traits the name using the specified trait
        /// </summary>
        /// <param name="trait">The trait</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Vehicles the name using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Actions the name using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The string</returns>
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
