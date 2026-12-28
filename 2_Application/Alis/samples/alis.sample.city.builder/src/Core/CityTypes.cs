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
        MainMenu,
        LoadGame,
        Options,
        Playing,
        Paused
    }

    /// <summary>Simulation clock speed modes.</summary>
    public enum GameSpeed
    {
        Paused,
        Normal,
        Fast,
        VeryFast
    }

    /// <summary>Build bar categories.</summary>
    public enum BuildCategory
    {
        Roads,
        Residential,
        Commercial,
        Industrial,
        Services,
        Decoration
    }

    /// <summary>Active tool in the world.</summary>
    public enum BuildToolKind
    {
        None,
        Building,
        Road,
        Zone,
        Demolish
    }

    /// <summary>Overlay panels toggled from the HUD.</summary>
    public enum CityPanel
    {
        None,
        Economy,
        Population,
        Statistics,
        Objectives,
        InformationLayers,
        Help
    }

    /// <summary>Terrain stored in each map cell.</summary>
    public enum TerrainType
    {
        Grass,
        Dirt,
        Sand,
        Water,
        Rock,
        Forest,
        Road,
        Sidewalk
    }

    /// <summary>Urban zoning designation.</summary>
    public enum ZoneType
    {
        None,
        Residential,
        Commercial,
        Industrial
    }

    /// <summary>Road categories drawn on the grid.</summary>
    public enum RoadType
    {
        None,
        DirtRoad,
        SmallRoad,
        MainRoad,
        Highway
    }

    /// <summary>Road visual topology derived from neighbouring road cells.</summary>
    public enum RoadVariant
    {
        Isolated,
        DeadEnd,
        Straight,
        Curve,
        Intersection,
        Cross
    }

    /// <summary>Building catalogue categories.</summary>
    public enum BuildingCategory
    {
        Residential,
        Commercial,
        Industrial,
        Services,
        Decoration
    }

    /// <summary>Building operational and emergency states.</summary>
    public enum BuildingState
    {
        Normal,
        Burning,
        Damaged,
        Destroyed
    }

    /// <summary>Electricity service state of a building.</summary>
    public enum PowerState
    {
        Powered,
        Unpowered,
        Overloaded,
        Inactive
    }

    /// <summary>Water service state of a building.</summary>
    public enum WaterState
    {
        Connected,
        Disconnected,
        LowSupply,
        NoWater
    }

    /// <summary>Road congestion level.</summary>
    public enum TrafficLevel
    {
        Low,
        Medium,
        High,
        Jammed
    }

    /// <summary>Information map layers.</summary>
    public enum InfoLayer
    {
        Normal,
        Electricity,
        Water,
        Traffic,
        Pollution,
        Happiness,
        Security,
        Health,
        Education
    }

    /// <summary>Weather states affecting the city.</summary>
    public enum WeatherType
    {
        Sunny,
        Cloudy,
        Rainy,
        Storm,
        Foggy
    }

    /// <summary>Vehicle archetypes.</summary>
    public enum VehicleType
    {
        Car,
        Bus,
        Truck,
        Emergency
    }

    /// <summary>Citizen visual activities.</summary>
    public enum CitizenActivity
    {
        Home,
        ToWork,
        Working,
        ToShop,
        Shopping,
        ToPark,
        Park,
        ToSchool,
        School,
        ToHome
    }

    /// <summary>City events that can affect the simulation.</summary>
    public enum CityEventKind
    {
        Festival,
        CommercialFair,
        TourismBoost,
        NewInvestment,
        EconomicGrowth,
        EconomicCrisis,
        Blackout,
        Drought,
        Fire,
        TrafficAccident,
        Epidemic,
        Storm
    }

    /// <summary>Goal predicates tracked by the objective system.</summary>
    public enum GoalKind
    {
        Population100,
        PositiveIncome,
        BuildHospital,
        Happiness80,
        FullPower,
        BuildUniversity,
        Population1000,
        CleanPollution
    }

    /// <summary>Notification severity.</summary>
    public enum NotificationType
    {
        Info,
        Positive,
        Warning,
        Danger
    }

    /// <summary>Placement validation status.</summary>
    public enum PlacementStatus
    {
        Valid,
        ValidNoConnections,
        Invalid
    }

    /// <summary>Optional debug visualization layers.</summary>
    public enum DebugOverlayFlag
    {
        Grid,
        BuildingBounds,
        InfluenceRadii,
        VehicleRoutes,
        PowerNetwork,
        WaterNetwork,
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
