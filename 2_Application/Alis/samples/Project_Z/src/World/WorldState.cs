// --------------------------------------------------------------------------
//  File:WorldState.cs
//  Alis: PROJECT Z - serializable open-world state: tiles, buildings, containers, vehicles, zombies, survivors, time, weather, utilities, radio and events
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    public sealed class Tile
    {
        public TileKind Kind = TileKind.Grass;
        public int BuildingId = -1;
        public int RoomId = -1;
        public PropKind Prop = PropKind.None;
        public bool Open;
        public bool Locked;
        public bool Broken;
        public bool PlayerBuilt;
        public float StructureHp;
        public float MaxStructureHp;
        public float BarricadeHp;
        public float MaxBarricadeHp;
        public float Fire;
        public int ContainerId = -1;
        public float CropGrowth;
        public bool CropPlanted;
        public float Blood;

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

        public bool IsIndoor()
        {
            return Kind == TileKind.Floor || Kind == TileKind.Furniture || Kind == TileKind.Door || Kind == TileKind.Window;
        }

        public bool IsWalkableFloorForBuild()
        {
            return Kind == TileKind.Floor || Kind == TileKind.Grass || Kind == TileKind.Dirt || Kind == TileKind.Rubble || Kind == TileKind.Sidewalk || Kind == TileKind.Road;
        }
    }

    public sealed class RoomInfo
    {
        public int Id;
        public string Name = string.Empty;
        public int X, Y, W, H;
    }

    public sealed class Building
    {
        public int Id;
        public string Name = string.Empty;
        public BuildingType Type;
        public District District;
        public int X, Y, W, H;
        public int DoorX, DoorY;
        public int RoomCount;
        public List<RoomInfo> Rooms = new List<RoomInfo>();
        public bool Discovered;
        public bool Visited;
        public bool HasAlarm;
        public bool AlarmActive;
        public int AlarmEventId = -1;
        public bool Looted;
        public float LightLevel;

        public bool ContainsTile(int tx, int ty)
        {
            return tx >= X && ty >= Y && tx < X + W && ty < Y + H;
        }
    }

    public sealed class WorldContainer
    {
        public int Id;
        public int TileX, TileY;
        public ContainerKind Kind;
        public string Name = "Container";
        public int BuildingId = -1;
        public List<ItemStack> Items = new List<ItemStack>();
        public bool Searched;
        public float CapacityKg = 35f;
        public bool IsVehicleTrunk;
        public int VehicleId = -1;
    }

    public sealed class GroundItem
    {
        public int Id;
        public float X, Y;
        public ItemStack Stack = new ItemStack();
    }

    public sealed class ConstructionRecord
    {
        public int Id;
        public ConstructionType Type;
        public int TileX, TileY;
        public float Health;
        public int ContainerId = -1;
        public int GeneratorId = -1;
        public int CollectorId = -1;
        public string Label = string.Empty;
    }

    public sealed class GeneratorState
    {
        public int Id;
        public int TileX, TileY;
        public int BuildingId = -1;
        public float FuelLiters = 5f;
        public float MaxFuelLiters = 12f;
        public bool Running;
        public bool PlayerBuilt;
        public float PowerRadiusTiles = 9f;
        public float FuelBurnLitersPerHour = 0.18f;
        public float NoiseTimer;
    }

    public sealed class WaterCollectorState
    {
        public int Id;
        public int TileX, TileY;
        public float WaterLiters;
        public float MaxLiters = 8f;
        public bool Clean;
    }

    public sealed class WorldTimeState
    {
        /// <summary>Total game hours elapsed since the start of day 1 at 00:00. Day 1 begins at 08:00.</summary>
        public double TotalHours = 8.0;
    }

    public sealed class WeatherForecastEntry
    {
        public int DayOffset;
        public WeatherKind Kind;
        public float HighC;
        public float LowC;
    }

    public sealed class WeatherState
    {
        public WeatherKind Current = WeatherKind.Clear;
        public float Intensity = 0.2f;
        public float TemperatureC = 19f;
        public float WindKph = 6f;
        public float Cloudiness = 0.2f;
        public float Precipitation;
        public float FogDensity;
        public float SnowCover;
        public float Wetness;
        public float HoursUntilChange = 4f;
        public float LastHourProcessed = -1f;
        public int ForecastDay = -1;
        public List<WeatherForecastEntry> Forecast = new List<WeatherForecastEntry>();
    }

    public sealed class UtilitiesState
    {
        public bool ElectricityOn = true;
        public bool WaterOn = true;
        public bool PowerGridFailed;
        public bool WaterGridFailed;
        public float ScheduledPowerOutHours = 70f;
        public float ScheduledWaterOutHours = 96f;
        public float BlackoutHoursRemaining;
        public float NextBlackoutCheckHours = 24f;
        public List<GeneratorState> Generators = new List<GeneratorState>();
        public List<WaterCollectorState> Collectors = new List<WaterCollectorState>();
    }

    public sealed class RadioMessage
    {
        public string Id = string.Empty;
        public string Frequency = "101.5";
        public string Title = string.Empty;
        public string Text = string.Empty;
        public RadioMessageKind Kind;
        public float ReceivedAtHours;
        public float ExpiresAtHours = -1f;
        public bool Read;
        public int RevealsBuildingId = -1;
        public bool Temporary;
    }

    public sealed class RadioState
    {
        public bool Listening;
        public float ScannerHours;
        public float MessagePollTimer;
        public List<string> DeliveredBroadcasts = new List<string>();
        public List<RadioMessage> Messages = new List<RadioMessage>();
    }

    public sealed class WorldEvent
    {
        public int Id;
        public EventKind Kind;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public float X, Y;
        public float RadiusTiles;
        public float StartHours;
        public float EndHours;
        public bool Active;
        public bool Resolved;
        public int BuildingId = -1;
        public int VehicleId = -1;
        public int HordeRemaining;
        public float PulseTimer;
        public float Value;
        public int SpawnedEntities;
    }

    public sealed class Zombie
    {
        public int Id;
        public ZombieType Type = ZombieType.Standard;
        public ZombieState State = ZombieState.Idle;
        public float X, Y;
        public float FacingX, FacingY = 1f;
        public float HomeX, HomeY;
        public float PatrolRadiusTiles = 6f;
        public int HomeBuildingId = -1;
        public float Health = 60f;
        public float MaxHealth = 60f;
        public float Speed = 1.1f;
        public float Damage = 12f;
        public float Radius = 0.36f;
        public float VisionRangeTiles = 8f;
        public float VisionFovDegrees = 110f;
        public float HearingRangeTiles = 12f;
        public float Aggression = 0.5f;
        public float AttackCooldown;
        public float StaggerTimer;
        public float KnockedTimer;
        public float StateTimer;
        public float IdleTimer;
        public float GroanTimer;
        public float MemoryDuration = 18f;
        public float MemoryTimer;
        public float LastKnownX, LastKnownY;
        public bool HasTarget;
        public int TargetSurvivorId = -1;
        public float SearchAngle;
        public float AnimTime;
        public float NoiseCooldown;
        public float PerceptionTimer;
        public float PathRefreshTimer;
        public float PathGoalX, PathGoalY;
        public bool PathGoalValid;
        public float AttackAnim;
        public float LegsHp = 40f;
        public float ArmsHp = 40f;
        public float HeadHp = 30f;
        public bool LegsCrippled;
        public bool ArmsCrippled;
        public bool IsCrawling;
        public int CorpseId = -1;
        public List<TilePoint> Path = new List<TilePoint>();
        public int PathIndex;

        public bool IsDead => State == ZombieState.Dead;
        public bool IsDowned => State == ZombieState.Fallen || IsCrawling;
    }

    public sealed class Survivor
    {
        public int Id;
        public CharacterState Character = new CharacterState();
        public SurvivorPersonality Personality = SurvivorPersonality.Practical;
        public SurvivorTask Task = SurvivorTask.Idle;
        public int GroupId;
        public bool Hostile;
        public bool MetPlayer;
        public float Trust = 35f;
        public float Morale = 60f;
        public float TaskTimer;
        public float SayTimer;
        public float FollowX, FollowY;
        public int TargetContainerId = -1;
        public string Goal = string.Empty;
        public float GoalTimer;
        public float InteractionTimer;
        public float NoiseTimer;
        public int Age = 30;
        public string ProfessionLabel = string.Empty;
        public float PathRefreshTimer;
        public float AttackCooldown;
        public string LastDialogue = string.Empty;
        public bool DeathProcessed;
        public float SupplyShareTimer = 15f;
        public List<TilePoint> Path = new List<TilePoint>();
        public int PathIndex;
        public float PathGoalX, PathGoalY;
        public bool PathGoalValid;
        public float SearchSpotX, SearchSpotY;
        public int ClaimedContainerId = -1;
        public float ThinkTimer;

        public bool IsFollowing => Task == SurvivorTask.Follow && !Hostile;
    }

    public sealed class Vehicle
    {
        public int Id;
        public VehicleType Type = VehicleType.Car;
        public string Name = "Sedan";
        public int BuildingId = -1;
        public float X, Y;
        public float Heading;
        public float Speed;
        public float MaxSpeed = 9f;
        public float Acceleration = 4.5f;
        public float Braking = 8f;
        public float ReverseSpeed = 3f;
        public float SteeringRate = 1.8f;
        public float LengthTiles = 3.4f;
        public float WidthTiles = 1.7f;
        public float Fuel = 28f;
        public float MaxFuel = 45f;
        public float FuelBurnPerSecond = 0.035f;
        public float EngineHealth = 82f;
        public float BatteryHealth = 76f;
        public float BodyHealth = 82f;
        public float[] TireHealth = { 80f, 80f, 80f, 80f };
        public float WindowHealth = 80f;
        public float DoorHealth = 85f;
        public bool EngineOn;
        public bool HasKeys = true;
        public bool Occupied;
        public int DriverSurvivorId = -1;
        public float CargoCapacityKg = 45f;
        public List<ItemStack> Cargo = new List<ItemStack>();
        public float NoiseRadiusTiles = 20f;
        public float NoiseTimer;
        public float CollisionCooldown;
        public float LastHitZombieId = -1;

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
        public int Version = ProjectZConstants.Version;
        public ulong Seed = 20260417UL;
        public string WorldName = "Willow Creek";
        public int Width = ProjectZConstants.WorldSize;
        public int Height = ProjectZConstants.WorldSize;
        public Rng Rng = new Rng(20260417UL);
        public ProjectZRules Rules = new ProjectZRules();
        public Tile[] Tiles = Array.Empty<Tile>();
        public List<Building> Buildings = new List<Building>();
        public List<WorldContainer> Containers = new List<WorldContainer>();
        public List<GroundItem> GroundItems = new List<GroundItem>();
        public List<Zombie> Zombies = new List<Zombie>();
        public List<Vehicle> Vehicles = new List<Vehicle>();
        public List<Survivor> Survivors = new List<Survivor>();
        public List<Corpse> Corpses = new List<Corpse>();
        public List<NoiseStimulus> Noises = new List<NoiseStimulus>();
        public List<WorldEvent> Events = new List<WorldEvent>();
        public List<ConstructionRecord> Constructions = new List<ConstructionRecord>();
        public WorldTimeState Time = new WorldTimeState();
        public WeatherState Weather = new WeatherState();
        public UtilitiesState Utilities = new UtilitiesState();
        public RadioState Radio = new RadioState();
        public CharacterState Player = new CharacterState();
        public PendingAction ActiveAction = new PendingAction();
        public List<string> ReadBookIds = new List<string>();
        public float LastProcessedHourIndex = -1f;
        public bool[] ChunkExplored = new bool[64];
        public int NextEntityId = 1;
        public int EventSerial = 1;
        public float NextRandomEventHours = -1f;
        public int CharacterGeneration = 1;
        public float PlaytimeSeconds;
        public float AutosaveTimer;
        public float SimulationHours;
        public int TotalZombiesKilled;
        public int TotalItemsLooted;
        public int TotalCrafted;
        public int TotalBuilt;
        public float TotalDistanceWalked;
        public DeathCause LastDeathCause = DeathCause.None;
        public bool RunEnded;
        public int Deaths;

        public int NextId()
        {
            return NextEntityId++;
        }

        public Tile TileAt(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return null;
            int idx = y * Width + x;
            return idx >= 0 && idx < Tiles.Length ? Tiles[idx] : null;
        }

        public Tile TileAtPixel(float px, float py)
        {
            return TileAt((int)Math.Floor(px / ProjectZConstants.TileSize), (int)Math.Floor(py / ProjectZConstants.TileSize));
        }

        public Building BuildingAt(int x, int y)
        {
            for (int i = 0; i < Buildings.Count; i++)
                if (Buildings[i].ContainsTile(x, y)) return Buildings[i];
            return null;
        }

        public Building GetBuilding(int id)
        {
            for (int i = 0; i < Buildings.Count; i++) if (Buildings[i].Id == id) return Buildings[i];
            return null;
        }

        public WorldContainer GetContainer(int id)
        {
            for (int i = 0; i < Containers.Count; i++) if (Containers[i].Id == id) return Containers[i];
            return null;
        }

        public WorldContainer ContainerAt(int x, int y)
        {
            for (int i = 0; i < Containers.Count; i++)
                if (Containers[i].TileX == x && Containers[i].TileY == y) return Containers[i];
            return null;
        }

        public Vehicle GetVehicle(int id)
        {
            for (int i = 0; i < Vehicles.Count; i++) if (Vehicles[i].Id == id) return Vehicles[i];
            return null;
        }

        public Survivor GetSurvivor(int id)
        {
            for (int i = 0; i < Survivors.Count; i++) if (Survivors[i].Id == id) return Survivors[i];
            return null;
        }

        public Zombie GetZombie(int id)
        {
            for (int i = 0; i < Zombies.Count; i++) if (Zombies[i].Id == id) return Zombies[i];
            return null;
        }

        public GeneratorState GetGenerator(int id)
        {
            for (int i = 0; i < Utilities.Generators.Count; i++) if (Utilities.Generators[i].Id == id) return Utilities.Generators[i];
            return null;
        }

        public WaterCollectorState GetCollector(int id)
        {
            for (int i = 0; i < Utilities.Collectors.Count; i++) if (Utilities.Collectors[i].Id == id) return Utilities.Collectors[i];
            return null;
        }

        public WorldEvent GetEvent(int id)
        {
            for (int i = 0; i < Events.Count; i++) if (Events[i].Id == id) return Events[i];
            return null;
        }
    }
}
