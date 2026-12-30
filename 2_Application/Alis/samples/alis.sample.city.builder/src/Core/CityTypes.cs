// --------------------------------------------------------------------------
//  File: CityTypes.cs
//  Alis: METROPOLIS - CITY ARCHITECT - shared enums, grid and result types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Top-level screens of the sample.</summary>
    public enum CityScreen
    {
        /// <summary>
        /// The main menu city screen
        /// </summary>
        MainMenu,
        /// <summary>
        /// The load game city screen
        /// </summary>
        LoadGame,
        /// <summary>
        /// The options city screen
        /// </summary>
        Options,
        /// <summary>
        /// The playing city screen
        /// </summary>
        Playing,
        /// <summary>
        /// The paused city screen
        /// </summary>
        Paused
    }

    /// <summary>Simulation clock speed modes.</summary>
    public enum GameSpeed
    {
        /// <summary>
        /// The paused game speed
        /// </summary>
        Paused,
        /// <summary>
        /// The normal game speed
        /// </summary>
        Normal,
        /// <summary>
        /// The fast game speed
        /// </summary>
        Fast,
        /// <summary>
        /// The very fast game speed
        /// </summary>
        VeryFast
    }

    /// <summary>Build bar categories.</summary>
    public enum BuildCategory
    {
        /// <summary>
        /// The roads build category
        /// </summary>
        Roads,
        /// <summary>
        /// The residential build category
        /// </summary>
        Residential,
        /// <summary>
        /// The commercial build category
        /// </summary>
        Commercial,
        /// <summary>
        /// The industrial build category
        /// </summary>
        Industrial,
        /// <summary>
        /// The services build category
        /// </summary>
        Services,
        /// <summary>
        /// The decoration build category
        /// </summary>
        Decoration
    }

    /// <summary>Active tool in the world.</summary>
    public enum BuildToolKind
    {
        /// <summary>
        /// The none build tool kind
        /// </summary>
        None,
        /// <summary>
        /// The building build tool kind
        /// </summary>
        Building,
        /// <summary>
        /// The road build tool kind
        /// </summary>
        Road,
        /// <summary>
        /// The zone build tool kind
        /// </summary>
        Zone,
        /// <summary>
        /// The demolish build tool kind
        /// </summary>
        Demolish
    }

    /// <summary>Overlay panels toggled from the HUD.</summary>
    public enum CityPanel
    {
        /// <summary>
        /// The none city panel
        /// </summary>
        None,
        /// <summary>
        /// The economy city panel
        /// </summary>
        Economy,
        /// <summary>
        /// The population city panel
        /// </summary>
        Population,
        /// <summary>
        /// The statistics city panel
        /// </summary>
        Statistics,
        /// <summary>
        /// The objectives city panel
        /// </summary>
        Objectives,
        /// <summary>
        /// The information layers city panel
        /// </summary>
        InformationLayers,
        /// <summary>
        /// The help city panel
        /// </summary>
        Help
    }

    /// <summary>Terrain stored in each map cell.</summary>
    public enum TerrainType
    {
        /// <summary>
        /// The grass terrain type
        /// </summary>
        Grass,
        /// <summary>
        /// The dirt terrain type
        /// </summary>
        Dirt,
        /// <summary>
        /// The sand terrain type
        /// </summary>
        Sand,
        /// <summary>
        /// The water terrain type
        /// </summary>
        Water,
        /// <summary>
        /// The rock terrain type
        /// </summary>
        Rock,
        /// <summary>
        /// The forest terrain type
        /// </summary>
        Forest,
        /// <summary>
        /// The road terrain type
        /// </summary>
        Road,
        /// <summary>
        /// The sidewalk terrain type
        /// </summary>
        Sidewalk
    }

    /// <summary>Urban zoning designation.</summary>
    public enum ZoneType
    {
        /// <summary>
        /// The none zone type
        /// </summary>
        None,
        /// <summary>
        /// The residential zone type
        /// </summary>
        Residential,
        /// <summary>
        /// The commercial zone type
        /// </summary>
        Commercial,
        /// <summary>
        /// The industrial zone type
        /// </summary>
        Industrial
    }

    /// <summary>Road categories drawn on the grid.</summary>
    public enum RoadType
    {
        /// <summary>
        /// The none road type
        /// </summary>
        None,
        /// <summary>
        /// The dirt road road type
        /// </summary>
        DirtRoad,
        /// <summary>
        /// The small road road type
        /// </summary>
        SmallRoad,
        /// <summary>
        /// The main road road type
        /// </summary>
        MainRoad,
        /// <summary>
        /// The highway road type
        /// </summary>
        Highway
    }

    /// <summary>Road visual topology derived from neighbouring road cells.</summary>
    public enum RoadVariant
    {
        /// <summary>
        /// The isolated road variant
        /// </summary>
        Isolated,
        /// <summary>
        /// The dead end road variant
        /// </summary>
        DeadEnd,
        /// <summary>
        /// The straight road variant
        /// </summary>
        Straight,
        /// <summary>
        /// The curve road variant
        /// </summary>
        Curve,
        /// <summary>
        /// The intersection road variant
        /// </summary>
        Intersection,
        /// <summary>
        /// The cross road variant
        /// </summary>
        Cross
    }

    /// <summary>Building catalogue categories.</summary>
    public enum BuildingCategory
    {
        /// <summary>
        /// The residential building category
        /// </summary>
        Residential,
        /// <summary>
        /// The commercial building category
        /// </summary>
        Commercial,
        /// <summary>
        /// The industrial building category
        /// </summary>
        Industrial,
        /// <summary>
        /// The services building category
        /// </summary>
        Services,
        /// <summary>
        /// The decoration building category
        /// </summary>
        Decoration
    }

    /// <summary>Building operational and emergency states.</summary>
    public enum BuildingState
    {
        /// <summary>
        /// The normal building state
        /// </summary>
        Normal,
        /// <summary>
        /// The burning building state
        /// </summary>
        Burning,
        /// <summary>
        /// The damaged building state
        /// </summary>
        Damaged,
        /// <summary>
        /// The destroyed building state
        /// </summary>
        Destroyed
    }

    /// <summary>Electricity service state of a building.</summary>
    public enum PowerState
    {
        /// <summary>
        /// The powered power state
        /// </summary>
        Powered,
        /// <summary>
        /// The unpowered power state
        /// </summary>
        Unpowered,
        /// <summary>
        /// The overloaded power state
        /// </summary>
        Overloaded,
        /// <summary>
        /// The inactive power state
        /// </summary>
        Inactive
    }

    /// <summary>Water service state of a building.</summary>
    public enum WaterState
    {
        /// <summary>
        /// The connected water state
        /// </summary>
        Connected,
        /// <summary>
        /// The disconnected water state
        /// </summary>
        Disconnected,
        /// <summary>
        /// The low supply water state
        /// </summary>
        LowSupply,
        /// <summary>
        /// The no water water state
        /// </summary>
        NoWater
    }

    /// <summary>Road congestion level.</summary>
    public enum TrafficLevel
    {
        /// <summary>
        /// The low traffic level
        /// </summary>
        Low,
        /// <summary>
        /// The medium traffic level
        /// </summary>
        Medium,
        /// <summary>
        /// The high traffic level
        /// </summary>
        High,
        /// <summary>
        /// The jammed traffic level
        /// </summary>
        Jammed
    }

    /// <summary>Information map layers.</summary>
    public enum InfoLayer
    {
        /// <summary>
        /// The normal info layer
        /// </summary>
        Normal,
        /// <summary>
        /// The electricity info layer
        /// </summary>
        Electricity,
        /// <summary>
        /// The water info layer
        /// </summary>
        Water,
        /// <summary>
        /// The traffic info layer
        /// </summary>
        Traffic,
        /// <summary>
        /// The pollution info layer
        /// </summary>
        Pollution,
        /// <summary>
        /// The happiness info layer
        /// </summary>
        Happiness,
        /// <summary>
        /// The security info layer
        /// </summary>
        Security,
        /// <summary>
        /// The health info layer
        /// </summary>
        Health,
        /// <summary>
        /// The education info layer
        /// </summary>
        Education
    }

    /// <summary>Weather states affecting the city.</summary>
    public enum WeatherType
    {
        /// <summary>
        /// The sunny weather type
        /// </summary>
        Sunny,
        /// <summary>
        /// The cloudy weather type
        /// </summary>
        Cloudy,
        /// <summary>
        /// The rainy weather type
        /// </summary>
        Rainy,
        /// <summary>
        /// The storm weather type
        /// </summary>
        Storm,
        /// <summary>
        /// The foggy weather type
        /// </summary>
        Foggy
    }

    /// <summary>Vehicle archetypes.</summary>
    public enum VehicleType
    {
        /// <summary>
        /// The car vehicle type
        /// </summary>
        Car,
        /// <summary>
        /// The bus vehicle type
        /// </summary>
        Bus,
        /// <summary>
        /// The truck vehicle type
        /// </summary>
        Truck,
        /// <summary>
        /// The emergency vehicle type
        /// </summary>
        Emergency
    }

    /// <summary>Citizen visual activities.</summary>
    public enum CitizenActivity
    {
        /// <summary>
        /// The home citizen activity
        /// </summary>
        Home,
        /// <summary>
        /// The to work citizen activity
        /// </summary>
        ToWork,
        /// <summary>
        /// The working citizen activity
        /// </summary>
        Working,
        /// <summary>
        /// The to shop citizen activity
        /// </summary>
        ToShop,
        /// <summary>
        /// The shopping citizen activity
        /// </summary>
        Shopping,
        /// <summary>
        /// The to park citizen activity
        /// </summary>
        ToPark,
        /// <summary>
        /// The park citizen activity
        /// </summary>
        Park,
        /// <summary>
        /// The to school citizen activity
        /// </summary>
        ToSchool,
        /// <summary>
        /// The school citizen activity
        /// </summary>
        School,
        /// <summary>
        /// The to home citizen activity
        /// </summary>
        ToHome
    }

    /// <summary>City events that can affect the simulation.</summary>
    public enum CityEventKind
    {
        /// <summary>
        /// The festival city event kind
        /// </summary>
        Festival,
        /// <summary>
        /// The commercial fair city event kind
        /// </summary>
        CommercialFair,
        /// <summary>
        /// The tourism boost city event kind
        /// </summary>
        TourismBoost,
        /// <summary>
        /// The new investment city event kind
        /// </summary>
        NewInvestment,
        /// <summary>
        /// The economic growth city event kind
        /// </summary>
        EconomicGrowth,
        /// <summary>
        /// The economic crisis city event kind
        /// </summary>
        EconomicCrisis,
        /// <summary>
        /// The blackout city event kind
        /// </summary>
        Blackout,
        /// <summary>
        /// The drought city event kind
        /// </summary>
        Drought,
        /// <summary>
        /// The fire city event kind
        /// </summary>
        Fire,
        /// <summary>
        /// The traffic accident city event kind
        /// </summary>
        TrafficAccident,
        /// <summary>
        /// The epidemic city event kind
        /// </summary>
        Epidemic,
        /// <summary>
        /// The storm city event kind
        /// </summary>
        Storm
    }

    /// <summary>Goal predicates tracked by the objective system.</summary>
    public enum GoalKind
    {
        /// <summary>
        /// The population 100 goal kind
        /// </summary>
        Population100,
        /// <summary>
        /// The positive income goal kind
        /// </summary>
        PositiveIncome,
        /// <summary>
        /// The build hospital goal kind
        /// </summary>
        BuildHospital,
        /// <summary>
        /// The happiness 80 goal kind
        /// </summary>
        Happiness80,
        /// <summary>
        /// The full power goal kind
        /// </summary>
        FullPower,
        /// <summary>
        /// The build university goal kind
        /// </summary>
        BuildUniversity,
        /// <summary>
        /// The population 1000 goal kind
        /// </summary>
        Population1000,
        /// <summary>
        /// The clean pollution goal kind
        /// </summary>
        CleanPollution
    }

    /// <summary>Notification severity.</summary>
    public enum NotificationType
    {
        /// <summary>
        /// The info notification type
        /// </summary>
        Info,
        /// <summary>
        /// The positive notification type
        /// </summary>
        Positive,
        /// <summary>
        /// The warning notification type
        /// </summary>
        Warning,
        /// <summary>
        /// The danger notification type
        /// </summary>
        Danger
    }

    /// <summary>Placement validation status.</summary>
    public enum PlacementStatus
    {
        /// <summary>
        /// The valid placement status
        /// </summary>
        Valid,
        /// <summary>
        /// The valid no connections placement status
        /// </summary>
        ValidNoConnections,
        /// <summary>
        /// The invalid placement status
        /// </summary>
        Invalid
    }

    /// <summary>Optional debug visualization layers.</summary>
    public enum DebugOverlayFlag
    {
        /// <summary>
        /// The grid debug overlay flag
        /// </summary>
        Grid,
        /// <summary>
        /// The building bounds debug overlay flag
        /// </summary>
        BuildingBounds,
        /// <summary>
        /// The influence radii debug overlay flag
        /// </summary>
        InfluenceRadii,
        /// <summary>
        /// The vehicle routes debug overlay flag
        /// </summary>
        VehicleRoutes,
        /// <summary>
        /// The power network debug overlay flag
        /// </summary>
        PowerNetwork,
        /// <summary>
        /// The water network debug overlay flag
        /// </summary>
        WaterNetwork,
        /// <summary>
        /// The zones debug overlay flag
        /// </summary>
        Zones
    }

    /// <summary>Integer grid coordinate.</summary>
    public readonly struct GridPos : IEquatable<GridPos>
    {
        /// <summary>Initializes a grid coordinate.</summary>
        public GridPos(int x, int y)
        {
            X = x;
            Y = y;
        }

        /// <summary>Gets X coordinate.</summary>
        public int X { get; }

        /// <summary>Gets Y coordinate.</summary>
        public int Y { get; }

        /// <summary>Gets an invalid sentinel coordinate.</summary>
        public static GridPos None => new GridPos(-1, -1);

        /// <summary>Returns whether this coordinate is valid (non-negative).</summary>
        public bool IsValid => X >= 0 && Y >= 0;

        /// <summary>Returns coordinate equality.</summary>
        public bool Equals(GridPos other) => X == other.X && Y == other.Y;

        /// <summary>Returns coordinate equality with an object.</summary>
        public override bool Equals(object obj) => obj is GridPos other && Equals(other);

        /// <summary>Returns deterministic hash code.</summary>
        public override int GetHashCode() => (X * 397) ^ Y;

        /// <summary>Returns readable coordinate label.</summary>
        public override string ToString() => "(" + X + "," + Y + ")";

        /// <summary>Equality operator.</summary>
        public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);

        /// <summary>Inequality operator.</summary>
        public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);
    }

    /// <summary>State of a single isometric map cell.</summary>
    public sealed class CityCell
    {
        /// <summary>Initializes a cell.</summary>
        public CityCell(int x, int y)
        {
            X = x;
            Y = y;
            Terrain = TerrainType.Grass;
            BaseTerrain = TerrainType.Grass;
        }

        /// <summary>Gets grid X.</summary>
        public int X { get; }

        /// <summary>Gets grid Y.</summary>
        public int Y { get; }

        /// <summary>Gets or sets the visible terrain type.</summary>
        public TerrainType Terrain { get; set; }

        /// <summary>Gets or sets the original generated terrain used when roads are removed.</summary>
        public TerrainType BaseTerrain { get; set; }

        /// <summary>Gets or sets zoning designation.</summary>
        public ZoneType Zone { get; set; }

        /// <summary>Gets or sets road type on this cell.</summary>
        public RoadType Road { get; set; }

        /// <summary>Gets or sets whether a building occupies this cell.</summary>
        public bool Occupied { get; set; }

        /// <summary>Gets or sets id of the occupying building, or 0.</summary>
        public int BuildingId { get; set; }

        /// <summary>Gets or sets construction cost recorded for this cell.</summary>
        public float BuildCost { get; set; }

        /// <summary>Gets or sets cached road connection mask (N=1, E=2, S=4, W=8).</summary>
        public int RoadMask { get; set; }

        /// <summary>Gets or sets cached power state for overlays.</summary>
        public PowerState PowerState { get; set; }

        /// <summary>Gets or sets cached water state for overlays.</summary>
        public WaterState WaterState { get; set; }

        /// <summary>Gets or sets cached traffic level on road cells.</summary>
        public TrafficLevel Traffic { get; set; }

        /// <summary>Gets whether terrain can host a building or road.</summary>
        public bool IsLand => Terrain != TerrainType.Water;

        /// <summary>Gets whether the cell is free for a new building footprint.</summary>
        public bool IsFreeForBuilding => !Occupied && Road == RoadType.None && Terrain != TerrainType.Road &&
                                         Terrain != TerrainType.Water;

        /// <summary>Gets whether a road can be laid on this cell.</summary>
        public bool IsFreeForRoad => !Occupied && Terrain != TerrainType.Water;
    }

    /// <summary>Result of checking a placement preview.</summary>
    public sealed class PlacementCheck
    {
        /// <summary>Gets or sets tool kind.</summary>
        public BuildToolKind Kind { get; set; }

        /// <summary>Gets or sets definition id or road/zone identifier.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets display name.</summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>Gets or sets origin grid X.</summary>
        public int OriginX { get; set; }

        /// <summary>Gets or sets origin grid Y.</summary>
        public int OriginY { get; set; }

        /// <summary>Gets or sets footprint width.</summary>
        public int Width { get; set; } = 1;

        /// <summary>Gets or sets footprint height.</summary>
        public int Height { get; set; } = 1;

        /// <summary>Gets or sets validation status.</summary>
        public PlacementStatus Status { get; set; } = PlacementStatus.Invalid;

        /// <summary>Gets or sets user-facing reason for status.</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets cost of the action.</summary>
        public int Cost { get; set; }

        /// <summary>Gets or sets whether a road connection is available.</summary>
        public bool HasRoadAccess { get; set; }

        /// <summary>Gets or sets whether power is available.</summary>
        public bool HasPower { get; set; }

        /// <summary>Gets or sets whether water is available.</summary>
        public bool HasWater { get; set; }

        /// <summary>Gets or sets sprite resource for previews.</summary>
        public string SpriteResource { get; set; } = string.Empty;

        /// <summary>Gets whether the check is valid enough to place.</summary>
        public bool CanPlace => Status != PlacementStatus.Invalid;
    }

    /// <summary>Result of a building, road, zone or demolition action.</summary>
    public sealed class PlacementResult
    {
        /// <summary>Gets or sets whether the action succeeded.</summary>
        public bool Success { get; set; }

        /// <summary>Gets or sets failure reason.</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets money spent.</summary>
        public int Cost { get; set; }

        /// <summary>Gets or sets money refunded.</summary>
        public int Refund { get; set; }

        /// <summary>Gets or sets created building, if any.</summary>
        public Building Building { get; set; }

        /// <summary>Gets or sets the placement check that produced the result.</summary>
        public PlacementCheck Check { get; set; }
    }

    /// <summary>Build bar item description.</summary>
    public sealed class BuildMenuItem
    {
        /// <summary>Gets or sets stable id (definition id, road id or zone id).</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets displayed label.</summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>Gets or sets cost shown in the menu.</summary>
        public int Cost { get; set; }

        /// <summary>Gets or sets tool kind.</summary>
        public BuildToolKind Kind { get; set; }

        /// <summary>Gets or sets icon sprite resource.</summary>
        public string IconResource { get; set; } = string.Empty;

        /// <summary>Gets or sets short description.</summary>
        public string Description { get; set; } = string.Empty;
    }

    /// <summary>Short-lived HUD notification.</summary>
    public sealed class CityNotification
    {
        /// <summary>Gets or sets notification text.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets severity type.</summary>
        public NotificationType Type { get; set; } = NotificationType.Info;

        /// <summary>Gets or sets remaining display seconds.</summary>
        public float RemainingSeconds { get; set; }

        /// <summary>Gets or sets total duration seconds.</summary>
        public float DurationSeconds { get; set; }
    }

    /// <summary>Axis-aligned rectangle in world or logical space.</summary>
    public readonly struct Aabb
    {
        /// <summary>Initializes an AABB from edges.</summary>
        public Aabb(float minX, float minY, float maxX, float maxY)
        {
            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
        }

        /// <summary>Gets left edge.</summary>
        public float MinX { get; }

        /// <summary>Gets top edge.</summary>
        public float MinY { get; }

        /// <summary>Gets right edge.</summary>
        public float MaxX { get; }

        /// <summary>Gets bottom edge.</summary>
        public float MaxY { get; }

        /// <summary>Gets width.</summary>
        public float Width => MaxX - MinX;

        /// <summary>Gets height.</summary>
        public float Height => MaxY - MinY;

        /// <summary>Gets centre.</summary>
        public Vector2F Center => new Vector2F((MinX + MaxX) * 0.5f, (MinY + MaxY) * 0.5f);

        /// <summary>Creates a rectangle from top-left and size.</summary>
        public static Aabb FromTopLeft(float x, float y, float width, float height)
        {
            return new Aabb(x, y, x + width, y + height);
        }

        /// <summary>Returns whether a point is inside.</summary>
        public bool Contains(float x, float y) => x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;

        /// <summary>Returns whether a point is inside.</summary>
        public bool Contains(Vector2F p) => Contains(p.X, p.Y);

        /// <summary>Returns whether two rectangles overlap.</summary>
        public bool Intersects(Aabb other) => MinX < other.MaxX && MaxX > other.MinX && MinY < other.MaxY && MaxY > other.MinY;
    }
}
