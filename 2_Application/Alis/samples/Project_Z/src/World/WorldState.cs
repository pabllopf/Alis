// --------------------------------------------------------------------------
//  File:WorldState.cs
//  Alis: PROJECT Z - serializable open-world state: tiles, buildings, containers, vehicles, zombies, survivors, time, weather, utilities, radio and events
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The tile class
    /// </summary>
    public sealed class Tile
    {
        /// <summary>
        /// The grass
        /// </summary>
        public TileKind Kind = TileKind.Grass;
        /// <summary>
        /// The building id
        /// </summary>
        public int BuildingId = -1;
        /// <summary>
        /// The room id
        /// </summary>
        public int RoomId = -1;
        /// <summary>
        /// The none
        /// </summary>
        public PropKind Prop = PropKind.None;
        /// <summary>
        /// The open
        /// </summary>
        public bool Open;
        /// <summary>
        /// The locked
        /// </summary>
        public bool Locked;
        /// <summary>
        /// The broken
        /// </summary>
        public bool Broken;
        /// <summary>
        /// The player built
        /// </summary>
        public bool PlayerBuilt;
        /// <summary>
        /// The structure hp
        /// </summary>
        public float StructureHp;
        /// <summary>
        /// The max structure hp
        /// </summary>
        public float MaxStructureHp;
        /// <summary>
        /// The barricade hp
        /// </summary>
        public float BarricadeHp;
        /// <summary>
        /// The max barricade hp
        /// </summary>
        public float MaxBarricadeHp;
        /// <summary>
        /// The fire
        /// </summary>
        public float Fire;
        /// <summary>
        /// The container id
        /// </summary>
        public int ContainerId = -1;
        /// <summary>
        /// The crop growth
        /// </summary>
        public float CropGrowth;
        /// <summary>
        /// The crop planted
        /// </summary>
        public bool CropPlanted;
        /// <summary>
        /// The blood
        /// </summary>
        public float Blood;

        /// <summary>
        /// Gets the value of the has barricade
        /// </summary>
        public bool HasBarricade => BarricadeHp > 0f;

        /// <summary>Walkability for the player. Closed doors, intact windows, walls, trees, fences, water and furniture are solid.</summary>
        public bool IsSolidForPlayer()
        {
            if (HasBarricade) return true;
            switch (Kind)
            {
                case TileKind.Wall:
                case TileKind.Tree:
                case TileKind.Fence:
                case TileKind.Water:
                    return true;
                case TileKind.Furniture:
                    return Prop != PropKind.Trap && Prop != PropKind.WaterCollector;
                case TileKind.Door:
                    return !Open;
                case TileKind.Window:
                    return !Broken; // a broken window can be climbed through slowly
                default:
                    return false;
            }
        }

        /// <summary>Zombies cannot vault broken windows; they smash or climb awkwardly. Intact and broken windows count as obstacles to attack.</summary>
        public bool IsObstacleForZombie()
        {
            if (HasBarricade) return true;
            switch (Kind)
            {
                case TileKind.Wall:
                case TileKind.Tree:
                case TileKind.Fence:
                case TileKind.Water:
                    return true;
                case TileKind.Window:
                    return !Broken;
                case TileKind.Door:
                    return !Open;
                case TileKind.Furniture:
                    return Prop != PropKind.Trap;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Blockses the sight
        /// </summary>
        /// <returns>The bool</returns>
        public bool BlocksSight()
        {
            switch (Kind)
            {
                case TileKind.Wall:
                case TileKind.Tree:
                case TileKind.Window:
                case TileKind.Furniture:
                    return true;
                case TileKind.Door:
                    return !Open;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Ises the indoor
        /// </summary>
        /// <returns>The bool</returns>
        public bool IsIndoor()
        {
            return Kind == TileKind.Floor || Kind == TileKind.Furniture || Kind == TileKind.Door || Kind == TileKind.Window;
        }

        /// <summary>
        /// Ises the walkable floor for build
        /// </summary>
        /// <returns>The bool</returns>
        public bool IsWalkableFloorForBuild()
        {
            return Kind == TileKind.Floor || Kind == TileKind.Grass || Kind == TileKind.Dirt || Kind == TileKind.Rubble || Kind == TileKind.Sidewalk || Kind == TileKind.Road;
        }
    }

    /// <summary>
    /// The room info class
    /// </summary>
    public sealed class RoomInfo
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
        /// The 
        /// </summary>
        public int X, Y, W, H;
    }

    /// <summary>
    /// The building class
    /// </summary>
    public sealed class Building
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
        /// The type
        /// </summary>
        public BuildingType Type;
        /// <summary>
        /// The district
        /// </summary>
        public District District;
        /// <summary>
        /// The 
        /// </summary>
        public int X, Y, W, H;
        /// <summary>
        /// The door
        /// </summary>
        public int DoorX, DoorY;
        /// <summary>
        /// The room count
        /// </summary>
        public int RoomCount;
        /// <summary>
        /// The room info
        /// </summary>
        public List<RoomInfo> Rooms = new List<RoomInfo>();
        /// <summary>
        /// The discovered
        /// </summary>
        public bool Discovered;
        /// <summary>
        /// The visited
        /// </summary>
        public bool Visited;
        /// <summary>
        /// The has alarm
        /// </summary>
        public bool HasAlarm;
        /// <summary>
        /// The alarm active
        /// </summary>
        public bool AlarmActive;
        /// <summary>
        /// The alarm event id
        /// </summary>
        public int AlarmEventId = -1;
        /// <summary>
        /// The looted
        /// </summary>
        public bool Looted;
        /// <summary>
        /// The light level
        /// </summary>
        public float LightLevel;

        /// <summary>
        /// Containses the tile using the specified tx
        /// </summary>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <returns>The bool</returns>
        public bool ContainsTile(int tx, int ty)
        {
            return tx >= X && ty >= Y && tx < X + W && ty < Y + H;
        }
    }

    /// <summary>
    /// The world container class
    /// </summary>
    public sealed class WorldContainer
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The tile
        /// </summary>
        public int TileX, TileY;
        /// <summary>
        /// The kind
        /// </summary>
        public ContainerKind Kind;
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "Container";
        /// <summary>
        /// The building id
        /// </summary>
        public int BuildingId = -1;
        /// <summary>
        /// The item stack
        /// </summary>
        public List<ItemStack> Items = new List<ItemStack>();
        /// <summary>
        /// The searched
        /// </summary>
        public bool Searched;
        /// <summary>
        /// The capacity kg
        /// </summary>
        public float CapacityKg = 35f;
        /// <summary>
        /// The is vehicle trunk
        /// </summary>
        public bool IsVehicleTrunk;
        /// <summary>
        /// The vehicle id
        /// </summary>
        public int VehicleId = -1;
    }

    /// <summary>
    /// The ground item class
    /// </summary>
    public sealed class GroundItem
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The item stack
        /// </summary>
        public ItemStack Stack = new ItemStack();
    }

    /// <summary>
    /// The construction record class
    /// </summary>
    public sealed class ConstructionRecord
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The type
        /// </summary>
        public ConstructionType Type;
        /// <summary>
        /// The tile
        /// </summary>
        public int TileX, TileY;
        /// <summary>
        /// The health
        /// </summary>
        public float Health;
        /// <summary>
        /// The container id
        /// </summary>
        public int ContainerId = -1;
        /// <summary>
        /// The generator id
        /// </summary>
        public int GeneratorId = -1;
        /// <summary>
        /// The collector id
        /// </summary>
        public int CollectorId = -1;
        /// <summary>
        /// The empty
        /// </summary>
        public string Label = string.Empty;
    }

    /// <summary>
    /// The generator state class
    /// </summary>
    public sealed class GeneratorState
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The tile
        /// </summary>
        public int TileX, TileY;
        /// <summary>
        /// The building id
        /// </summary>
        public int BuildingId = -1;
        /// <summary>
        /// The fuel liters
        /// </summary>
        public float FuelLiters = 5f;
        /// <summary>
        /// The max fuel liters
        /// </summary>
        public float MaxFuelLiters = 12f;
        /// <summary>
        /// The running
        /// </summary>
        public bool Running;
        /// <summary>
        /// The player built
        /// </summary>
        public bool PlayerBuilt;
        /// <summary>
        /// The power radius tiles
        /// </summary>
        public float PowerRadiusTiles = 9f;
        /// <summary>
        /// The fuel burn liters per hour
        /// </summary>
        public float FuelBurnLitersPerHour = 0.18f;
        /// <summary>
        /// The noise timer
        /// </summary>
        public float NoiseTimer;
    }

    /// <summary>
    /// The water collector state class
    /// </summary>
    public sealed class WaterCollectorState
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The tile
        /// </summary>
        public int TileX, TileY;
        /// <summary>
        /// The water liters
        /// </summary>
        public float WaterLiters;
        /// <summary>
        /// The max liters
        /// </summary>
        public float MaxLiters = 8f;
        /// <summary>
        /// The clean
        /// </summary>
        public bool Clean;
    }

    /// <summary>
    /// The world time state class
    /// </summary>
    public sealed class WorldTimeState
    {
        /// <summary>Total game hours elapsed since the start of day 1 at 00:00. Day 1 begins at 08:00.</summary>
        public double TotalHours = 8.0;
    }

    /// <summary>
    /// The weather forecast entry class
    /// </summary>
    public sealed class WeatherForecastEntry
    {
        /// <summary>
        /// The day offset
        /// </summary>
        public int DayOffset;
        /// <summary>
        /// The kind
        /// </summary>
        public WeatherKind Kind;
        /// <summary>
        /// The high
        /// </summary>
        public float HighC;
        /// <summary>
        /// The low
        /// </summary>
        public float LowC;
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
        /// The intensity
        /// </summary>
        public float Intensity = 0.2f;
        /// <summary>
        /// The temperature
        /// </summary>
        public float TemperatureC = 19f;
        /// <summary>
        /// The wind kph
        /// </summary>
        public float WindKph = 6f;
        /// <summary>
        /// The cloudiness
        /// </summary>
        public float Cloudiness = 0.2f;
        /// <summary>
        /// The precipitation
        /// </summary>
        public float Precipitation;
        /// <summary>
        /// The fog density
        /// </summary>
        public float FogDensity;
        /// <summary>
        /// The snow cover
        /// </summary>
        public float SnowCover;
        /// <summary>
        /// The wetness
        /// </summary>
        public float Wetness;
        /// <summary>
        /// The hours until change
        /// </summary>
        public float HoursUntilChange = 4f;
        /// <summary>
        /// The last hour processed
        /// </summary>
        public float LastHourProcessed = -1f;
        /// <summary>
        /// The forecast day
        /// </summary>
        public int ForecastDay = -1;
        /// <summary>
        /// The weather forecast entry
        /// </summary>
        public List<WeatherForecastEntry> Forecast = new List<WeatherForecastEntry>();
    }

    /// <summary>
    /// The utilities state class
    /// </summary>
    public sealed class UtilitiesState
    {
        /// <summary>
        /// The electricity on
        /// </summary>
        public bool ElectricityOn = true;
        /// <summary>
        /// The water on
        /// </summary>
        public bool WaterOn = true;
        /// <summary>
        /// The power grid failed
        /// </summary>
        public bool PowerGridFailed;
        /// <summary>
        /// The water grid failed
        /// </summary>
        public bool WaterGridFailed;
        /// <summary>
        /// The scheduled power out hours
        /// </summary>
        public float ScheduledPowerOutHours = 70f;
        /// <summary>
        /// The scheduled water out hours
        /// </summary>
        public float ScheduledWaterOutHours = 96f;
        /// <summary>
        /// The blackout hours remaining
        /// </summary>
        public float BlackoutHoursRemaining;
        /// <summary>
        /// The next blackout check hours
        /// </summary>
        public float NextBlackoutCheckHours = 24f;
        /// <summary>
        /// The generator state
        /// </summary>
        public List<GeneratorState> Generators = new List<GeneratorState>();
        /// <summary>
        /// The water collector state
        /// </summary>
        public List<WaterCollectorState> Collectors = new List<WaterCollectorState>();
    }

    /// <summary>
    /// The radio message class
    /// </summary>
    public sealed class RadioMessage
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The frequency
        /// </summary>
        public string Frequency = "101.5";
        /// <summary>
        /// The empty
        /// </summary>
        public string Title = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
        /// <summary>
        /// The kind
        /// </summary>
        public RadioMessageKind Kind;
        /// <summary>
        /// The received at hours
        /// </summary>
        public float ReceivedAtHours;
        /// <summary>
        /// The expires at hours
        /// </summary>
        public float ExpiresAtHours = -1f;
        /// <summary>
        /// The read
        /// </summary>
        public bool Read;
        /// <summary>
        /// The reveals building id
        /// </summary>
        public int RevealsBuildingId = -1;
        /// <summary>
        /// The temporary
        /// </summary>
        public bool Temporary;
    }

    /// <summary>
    /// The radio state class
    /// </summary>
    public sealed class RadioState
    {
        /// <summary>
        /// The listening
        /// </summary>
        public bool Listening;
        /// <summary>
        /// The scanner hours
        /// </summary>
        public float ScannerHours;
        /// <summary>
        /// The message poll timer
        /// </summary>
        public float MessagePollTimer;
        /// <summary>
        /// The list
        /// </summary>
        public List<string> DeliveredBroadcasts = new List<string>();
        /// <summary>
        /// The radio message
        /// </summary>
        public List<RadioMessage> Messages = new List<RadioMessage>();
    }

    /// <summary>
    /// The world event class
    /// </summary>
    public sealed class WorldEvent
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The kind
        /// </summary>
        public EventKind Kind;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The radius tiles
        /// </summary>
        public float RadiusTiles;
        /// <summary>
        /// The start hours
        /// </summary>
        public float StartHours;
        /// <summary>
        /// The end hours
        /// </summary>
        public float EndHours;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active;
        /// <summary>
        /// The resolved
        /// </summary>
        public bool Resolved;
        /// <summary>
        /// The building id
        /// </summary>
        public int BuildingId = -1;
        /// <summary>
        /// The vehicle id
        /// </summary>
        public int VehicleId = -1;
        /// <summary>
        /// The horde remaining
        /// </summary>
        public int HordeRemaining;
        /// <summary>
        /// The pulse timer
        /// </summary>
        public float PulseTimer;
        /// <summary>
        /// The value
        /// </summary>
        public float Value;
        /// <summary>
        /// The spawned entities
        /// </summary>
        public int SpawnedEntities;
    }

    /// <summary>
    /// The zombie class
    /// </summary>
    public sealed class Zombie
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The standard
        /// </summary>
        public ZombieType Type = ZombieType.Standard;
        /// <summary>
        /// The idle
        /// </summary>
        public ZombieState State = ZombieState.Idle;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The facing
        /// </summary>
        public float FacingX, FacingY = 1f;
        /// <summary>
        /// The home
        /// </summary>
        public float HomeX, HomeY;
        /// <summary>
        /// The patrol radius tiles
        /// </summary>
        public float PatrolRadiusTiles = 6f;
        /// <summary>
        /// The home building id
        /// </summary>
        public int HomeBuildingId = -1;
        /// <summary>
        /// The health
        /// </summary>
        public float Health = 60f;
        /// <summary>
        /// The max health
        /// </summary>
        public float MaxHealth = 60f;
        /// <summary>
        /// The speed
        /// </summary>
        public float Speed = 1.1f;
        /// <summary>
        /// The damage
        /// </summary>
        public float Damage = 12f;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius = 0.36f;
        /// <summary>
        /// The vision range tiles
        /// </summary>
        public float VisionRangeTiles = 8f;
        /// <summary>
        /// The vision fov degrees
        /// </summary>
        public float VisionFovDegrees = 110f;
        /// <summary>
        /// The hearing range tiles
        /// </summary>
        public float HearingRangeTiles = 12f;
        /// <summary>
        /// The aggression
        /// </summary>
        public float Aggression = 0.5f;
        /// <summary>
        /// The attack cooldown
        /// </summary>
        public float AttackCooldown;
        /// <summary>
        /// The stagger timer
        /// </summary>
        public float StaggerTimer;
        /// <summary>
        /// The knocked timer
        /// </summary>
        public float KnockedTimer;
        /// <summary>
        /// The state timer
        /// </summary>
        public float StateTimer;
        /// <summary>
        /// The idle timer
        /// </summary>
        public float IdleTimer;
        /// <summary>
        /// The groan timer
        /// </summary>
        public float GroanTimer;
        /// <summary>
        /// The memory duration
        /// </summary>
        public float MemoryDuration = 18f;
        /// <summary>
        /// The memory timer
        /// </summary>
        public float MemoryTimer;
        /// <summary>
        /// The last known
        /// </summary>
        public float LastKnownX, LastKnownY;
        /// <summary>
        /// The has target
        /// </summary>
        public bool HasTarget;
        /// <summary>
        /// The target survivor id
        /// </summary>
        public int TargetSurvivorId = -1;
        /// <summary>
        /// The search angle
        /// </summary>
        public float SearchAngle;
        /// <summary>
        /// The anim time
        /// </summary>
        public float AnimTime;
        /// <summary>
        /// The noise cooldown
        /// </summary>
        public float NoiseCooldown;
        /// <summary>
        /// The perception timer
        /// </summary>
        public float PerceptionTimer;
        /// <summary>
        /// The path refresh timer
        /// </summary>
        public float PathRefreshTimer;
        /// <summary>
        /// The path goal
        /// </summary>
        public float PathGoalX, PathGoalY;
        /// <summary>
        /// The path goal valid
        /// </summary>
        public bool PathGoalValid;
        /// <summary>
        /// The attack anim
        /// </summary>
        public float AttackAnim;
        /// <summary>
        /// The legs hp
        /// </summary>
        public float LegsHp = 40f;
        /// <summary>
        /// The arms hp
        /// </summary>
        public float ArmsHp = 40f;
        /// <summary>
        /// The head hp
        /// </summary>
        public float HeadHp = 30f;
        /// <summary>
        /// The legs crippled
        /// </summary>
        public bool LegsCrippled;
        /// <summary>
        /// The arms crippled
        /// </summary>
        public bool ArmsCrippled;
        /// <summary>
        /// The is crawling
        /// </summary>
        public bool IsCrawling;
        /// <summary>
        /// The corpse id
        /// </summary>
        public int CorpseId = -1;
        /// <summary>
        /// The tile point
        /// </summary>
        public List<TilePoint> Path = new List<TilePoint>();
        /// <summary>
        /// The path index
        /// </summary>
        public int PathIndex;

        /// <summary>
        /// Gets the value of the is dead
        /// </summary>
        public bool IsDead => State == ZombieState.Dead;
        /// <summary>
        /// Gets the value of the is downed
        /// </summary>
        public bool IsDowned => State == ZombieState.Fallen || IsCrawling;
    }

    /// <summary>
    /// The survivor class
    /// </summary>
    public sealed class Survivor
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The character state
        /// </summary>
        public CharacterState Character = new CharacterState();
        /// <summary>
        /// The practical
        /// </summary>
        public SurvivorPersonality Personality = SurvivorPersonality.Practical;
        /// <summary>
        /// The idle
        /// </summary>
        public SurvivorTask Task = SurvivorTask.Idle;
        /// <summary>
        /// The group id
        /// </summary>
        public int GroupId;
        /// <summary>
        /// The hostile
        /// </summary>
        public bool Hostile;
        /// <summary>
        /// The met player
        /// </summary>
        public bool MetPlayer;
        /// <summary>
        /// The trust
        /// </summary>
        public float Trust = 35f;
        /// <summary>
        /// The morale
        /// </summary>
        public float Morale = 60f;
        /// <summary>
        /// The task timer
        /// </summary>
        public float TaskTimer;
        /// <summary>
        /// The say timer
        /// </summary>
        public float SayTimer;
        /// <summary>
        /// The follow
        /// </summary>
        public float FollowX, FollowY;
        /// <summary>
        /// The target container id
        /// </summary>
        public int TargetContainerId = -1;
        /// <summary>
        /// The empty
        /// </summary>
        public string Goal = string.Empty;
        /// <summary>
        /// The goal timer
        /// </summary>
        public float GoalTimer;
        /// <summary>
        /// The interaction timer
        /// </summary>
        public float InteractionTimer;
        /// <summary>
        /// The noise timer
        /// </summary>
        public float NoiseTimer;
        /// <summary>
        /// The age
        /// </summary>
        public int Age = 30;
        /// <summary>
        /// The empty
        /// </summary>
        public string ProfessionLabel = string.Empty;
        /// <summary>
        /// The path refresh timer
        /// </summary>
        public float PathRefreshTimer;
        /// <summary>
        /// The attack cooldown
        /// </summary>
        public float AttackCooldown;
        /// <summary>
        /// The empty
        /// </summary>
        public string LastDialogue = string.Empty;
        /// <summary>
        /// The death processed
        /// </summary>
        public bool DeathProcessed;
        /// <summary>
        /// The supply share timer
        /// </summary>
        public float SupplyShareTimer = 15f;
        /// <summary>
        /// The tile point
        /// </summary>
        public List<TilePoint> Path = new List<TilePoint>();
        /// <summary>
        /// The path index
        /// </summary>
        public int PathIndex;
        /// <summary>
        /// The path goal
        /// </summary>
        public float PathGoalX, PathGoalY;
        /// <summary>
        /// The path goal valid
        /// </summary>
        public bool PathGoalValid;
        /// <summary>
        /// The search spot
        /// </summary>
        public float SearchSpotX, SearchSpotY;
        /// <summary>
        /// The claimed container id
        /// </summary>
        public int ClaimedContainerId = -1;
        /// <summary>
        /// The think timer
        /// </summary>
        public float ThinkTimer;

        /// <summary>
        /// Gets the value of the is following
        /// </summary>
        public bool IsFollowing => Task == SurvivorTask.Follow && !Hostile;
    }

    /// <summary>
    /// The vehicle class
    /// </summary>
    public sealed class Vehicle
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The car
        /// </summary>
        public VehicleType Type = VehicleType.Car;
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "Sedan";
        /// <summary>
        /// The building id
        /// </summary>
        public int BuildingId = -1;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The heading
        /// </summary>
        public float Heading;
        /// <summary>
        /// The speed
        /// </summary>
        public float Speed;
        /// <summary>
        /// The max speed
        /// </summary>
        public float MaxSpeed = 9f;
        /// <summary>
        /// The acceleration
        /// </summary>
        public float Acceleration = 4.5f;
        /// <summary>
        /// The braking
        /// </summary>
        public float Braking = 8f;
        /// <summary>
        /// The reverse speed
        /// </summary>
        public float ReverseSpeed = 3f;
        /// <summary>
        /// The steering rate
        /// </summary>
        public float SteeringRate = 1.8f;
        /// <summary>
        /// The length tiles
        /// </summary>
        public float LengthTiles = 3.4f;
        /// <summary>
        /// The width tiles
        /// </summary>
        public float WidthTiles = 1.7f;
        /// <summary>
        /// The fuel
        /// </summary>
        public float Fuel = 28f;
        /// <summary>
        /// The max fuel
        /// </summary>
        public float MaxFuel = 45f;
        /// <summary>
        /// The fuel burn per second
        /// </summary>
        public float FuelBurnPerSecond = 0.035f;
        /// <summary>
        /// The engine health
        /// </summary>
        public float EngineHealth = 82f;
        /// <summary>
        /// The battery health
        /// </summary>
        public float BatteryHealth = 76f;
        /// <summary>
        /// The body health
        /// </summary>
        public float BodyHealth = 82f;
        /// <summary>
        /// The tire health
        /// </summary>
        public float[] TireHealth = { 80f, 80f, 80f, 80f };
        /// <summary>
        /// The window health
        /// </summary>
        public float WindowHealth = 80f;
        /// <summary>
        /// The door health
        /// </summary>
        public float DoorHealth = 85f;
        /// <summary>
        /// The engine on
        /// </summary>
        public bool EngineOn;
        /// <summary>
        /// The has keys
        /// </summary>
        public bool HasKeys = true;
        /// <summary>
        /// The occupied
        /// </summary>
        public bool Occupied;
        /// <summary>
        /// The driver survivor id
        /// </summary>
        public int DriverSurvivorId = -1;
        /// <summary>
        /// The cargo capacity kg
        /// </summary>
        public float CargoCapacityKg = 45f;
        /// <summary>
        /// The item stack
        /// </summary>
        public List<ItemStack> Cargo = new List<ItemStack>();
        /// <summary>
        /// The noise radius tiles
        /// </summary>
        public float NoiseRadiusTiles = 20f;
        /// <summary>
        /// The noise timer
        /// </summary>
        public float NoiseTimer;
        /// <summary>
        /// The collision cooldown
        /// </summary>
        public float CollisionCooldown;
        /// <summary>
        /// The last hit zombie id
        /// </summary>
        public float LastHitZombieId = -1;

        /// <summary>
        /// Averages the tire health
        /// </summary>
        /// <returns>The float</returns>
        public float AverageTireHealth()
        {
            if (TireHealth == null || TireHealth.Length == 0) return 0f;
            float sum = 0f;
            for (int i = 0; i < TireHealth.Length; i++) sum += TireHealth[i];
            return sum / TireHealth.Length;
        }
    }

    /// <summary>Complete serializable state of one open world and its current character.</summary>
    public sealed class WorldState
    {
        /// <summary>
        /// The version
        /// </summary>
        public int Version = ProjectZConstants.Version;
        /// <summary>
        /// The seed
        /// </summary>
        public ulong Seed = 20260417UL;
        /// <summary>
        /// The world name
        /// </summary>
        public string WorldName = "Willow Creek";
        /// <summary>
        /// The world size
        /// </summary>
        public int Width = ProjectZConstants.WorldSize;
        /// <summary>
        /// The world size
        /// </summary>
        public int Height = ProjectZConstants.WorldSize;
        /// <summary>
        /// The rng
        /// </summary>
        public Rng Rng = new Rng(20260417UL);
        /// <summary>
        /// The project rules
        /// </summary>
        public ProjectZRules Rules = new ProjectZRules();
        /// <summary>
        /// The tile
        /// </summary>
        public Tile[] Tiles = Array.Empty<Tile>();
        /// <summary>
        /// The building
        /// </summary>
        public List<Building> Buildings = new List<Building>();
        /// <summary>
        /// The world container
        /// </summary>
        public List<WorldContainer> Containers = new List<WorldContainer>();
        /// <summary>
        /// The ground item
        /// </summary>
        public List<GroundItem> GroundItems = new List<GroundItem>();
        /// <summary>
        /// The zombie
        /// </summary>
        public List<Zombie> Zombies = new List<Zombie>();
        /// <summary>
        /// The vehicle
        /// </summary>
        public List<Vehicle> Vehicles = new List<Vehicle>();
        /// <summary>
        /// The survivor
        /// </summary>
        public List<Survivor> Survivors = new List<Survivor>();
        /// <summary>
        /// The corpse
        /// </summary>
        public List<Corpse> Corpses = new List<Corpse>();
        /// <summary>
        /// The noise stimulus
        /// </summary>
        public List<NoiseStimulus> Noises = new List<NoiseStimulus>();
        /// <summary>
        /// The world event
        /// </summary>
        public List<WorldEvent> Events = new List<WorldEvent>();
        /// <summary>
        /// The construction record
        /// </summary>
        public List<ConstructionRecord> Constructions = new List<ConstructionRecord>();
        /// <summary>
        /// The world time state
        /// </summary>
        public WorldTimeState Time = new WorldTimeState();
        /// <summary>
        /// The weather state
        /// </summary>
        public WeatherState Weather = new WeatherState();
        /// <summary>
        /// The utilities state
        /// </summary>
        public UtilitiesState Utilities = new UtilitiesState();
        /// <summary>
        /// The radio state
        /// </summary>
        public RadioState Radio = new RadioState();
        /// <summary>
        /// The character state
        /// </summary>
        public CharacterState Player = new CharacterState();
        /// <summary>
        /// The pending action
        /// </summary>
        public PendingAction ActiveAction = new PendingAction();
        /// <summary>
        /// The list
        /// </summary>
        public List<string> ReadBookIds = new List<string>();
        /// <summary>
        /// The last processed hour index
        /// </summary>
        public float LastProcessedHourIndex = -1f;
        /// <summary>
        /// The chunk explored
        /// </summary>
        public bool[] ChunkExplored = new bool[64];
        /// <summary>
        /// The next entity id
        /// </summary>
        public int NextEntityId = 1;
        /// <summary>
        /// The event serial
        /// </summary>
        public int EventSerial = 1;
        /// <summary>
        /// The next random event hours
        /// </summary>
        public float NextRandomEventHours = -1f;
        /// <summary>
        /// The character generation
        /// </summary>
        public int CharacterGeneration = 1;
        /// <summary>
        /// The playtime seconds
        /// </summary>
        public float PlaytimeSeconds;
        /// <summary>
        /// The autosave timer
        /// </summary>
        public float AutosaveTimer;
        /// <summary>
        /// The simulation hours
        /// </summary>
        public float SimulationHours;
        /// <summary>
        /// The total zombies killed
        /// </summary>
        public int TotalZombiesKilled;
        /// <summary>
        /// The total items looted
        /// </summary>
        public int TotalItemsLooted;
        /// <summary>
        /// The total crafted
        /// </summary>
        public int TotalCrafted;
        /// <summary>
        /// The total built
        /// </summary>
        public int TotalBuilt;
        /// <summary>
        /// The total distance walked
        /// </summary>
        public float TotalDistanceWalked;
        /// <summary>
        /// The none
        /// </summary>
        public DeathCause LastDeathCause = DeathCause.None;
        /// <summary>
        /// The run ended
        /// </summary>
        public bool RunEnded;
        /// <summary>
        /// The deaths
        /// </summary>
        public int Deaths;

        /// <summary>
        /// Nexts the id
        /// </summary>
        /// <returns>The int</returns>
        public int NextId()
        {
            return NextEntityId++;
        }

        /// <summary>
        /// Tiles the at using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The tile</returns>
        public Tile TileAt(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return null;
            int idx = y * Width + x;
            return idx >= 0 && idx < Tiles.Length ? Tiles[idx] : null;
        }

        /// <summary>
        /// Tiles the at pixel using the specified px
        /// </summary>
        /// <param name="px">The px</param>
        /// <param name="py">The py</param>
        /// <returns>The tile</returns>
        public Tile TileAtPixel(float px, float py)
        {
            return TileAt((int)Math.Floor(px / ProjectZConstants.TileSize), (int)Math.Floor(py / ProjectZConstants.TileSize));
        }

        /// <summary>
        /// Buildings the at using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The building</returns>
        public Building BuildingAt(int x, int y)
        {
            for (int i = 0; i < Buildings.Count; i++)
                if (Buildings[i].ContainsTile(x, y)) return Buildings[i];
            return null;
        }

        /// <summary>
        /// Gets the building using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The building</returns>
        public Building GetBuilding(int id)
        {
            for (int i = 0; i < Buildings.Count; i++) if (Buildings[i].Id == id) return Buildings[i];
            return null;
        }

        /// <summary>
        /// Gets the container using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The world container</returns>
        public WorldContainer GetContainer(int id)
        {
            for (int i = 0; i < Containers.Count; i++) if (Containers[i].Id == id) return Containers[i];
            return null;
        }

        /// <summary>
        /// Containers the at using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The world container</returns>
        public WorldContainer ContainerAt(int x, int y)
        {
            for (int i = 0; i < Containers.Count; i++)
                if (Containers[i].TileX == x && Containers[i].TileY == y) return Containers[i];
            return null;
        }

        /// <summary>
        /// Gets the vehicle using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The vehicle</returns>
        public Vehicle GetVehicle(int id)
        {
            for (int i = 0; i < Vehicles.Count; i++) if (Vehicles[i].Id == id) return Vehicles[i];
            return null;
        }

        /// <summary>
        /// Gets the survivor using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The survivor</returns>
        public Survivor GetSurvivor(int id)
        {
            for (int i = 0; i < Survivors.Count; i++) if (Survivors[i].Id == id) return Survivors[i];
            return null;
        }

        /// <summary>
        /// Gets the zombie using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The zombie</returns>
        public Zombie GetZombie(int id)
        {
            for (int i = 0; i < Zombies.Count; i++) if (Zombies[i].Id == id) return Zombies[i];
            return null;
        }

        /// <summary>
        /// Gets the generator using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The generator state</returns>
        public GeneratorState GetGenerator(int id)
        {
            for (int i = 0; i < Utilities.Generators.Count; i++) if (Utilities.Generators[i].Id == id) return Utilities.Generators[i];
            return null;
        }

        /// <summary>
        /// Gets the collector using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The water collector state</returns>
        public WaterCollectorState GetCollector(int id)
        {
            for (int i = 0; i < Utilities.Collectors.Count; i++) if (Utilities.Collectors[i].Id == id) return Utilities.Collectors[i];
            return null;
        }

        /// <summary>
        /// Gets the event using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The world event</returns>
        public WorldEvent GetEvent(int id)
        {
            for (int i = 0; i < Events.Count; i++) if (Events[i].Id == id) return Events[i];
            return null;
        }
    }
}
