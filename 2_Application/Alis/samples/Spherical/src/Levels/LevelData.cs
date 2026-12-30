// --------------------------------------------------------------------------
//  File:LevelData.cs
//  Alis: SPHERICAL - serializable level schema and fluent authoring builder shared by campaign and editor
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The platform def class
    /// </summary>
    public sealed class PlatformDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Tag = string.Empty;
        /// <summary>
        /// The height
        /// </summary>
        public float X, Y, Width = 128f, Height = 24f;
        /// <summary>
        /// The rotation
        /// </summary>
        public float Rotation;
        /// <summary>
        /// The stone
        /// </summary>
        public MaterialType Material = MaterialType.Stone;
        /// <summary>
        /// The breakable
        /// </summary>
        public bool Breakable;
        /// <summary>
        /// The meltable
        /// </summary>
        public bool Meltable;
        /// <summary>
        /// The empty
        /// </summary>
        public string Channel = string.Empty;
        /// <summary>
        /// The has break output
        /// </summary>
        public bool HasBreakOutput;
    }

    /// <summary>
    /// The dynamic object def class
    /// </summary>
    public sealed class DynamicObjectDef
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The crate
        /// </summary>
        public DynamicObjectKind Kind = DynamicObjectKind.Crate;
        /// <summary>
        /// The rotation
        /// </summary>
        public float X, Y, Width = 36f, Height = 36f, Rotation;
        /// <summary>
        /// The wood
        /// </summary>
        public MaterialType Material = MaterialType.Wood;
        /// <summary>
        /// The mass scale
        /// </summary>
        public float MassScale = 1f;
        /// <summary>
        /// The magnetic
        /// </summary>
        public bool Magnetic;
    }

    /// <summary>
    /// The mechanism def class
    /// </summary>
    public sealed class MechanismDef
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The pressure plate
        /// </summary>
        public MechanismKind Kind = MechanismKind.PressurePlate;
        /// <summary>
        /// The height
        /// </summary>
        public float X, Y, Width = 64f, Height = 16f;
        /// <summary>
        /// The rotation
        /// </summary>
        public float Rotation;
        /// <summary>
        /// The metal
        /// </summary>
        public MaterialType Material = MaterialType.Metal;
        /// <summary>
        /// The empty
        /// </summary>
        public string Channel = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string RequiresChannel = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string RequiredSphere = string.Empty;
        /// <summary>
        /// The min weight
        /// </summary>
        public float MinWeight = 0.45f;
        /// <summary>
        /// The range
        /// </summary>
        public float Range = 34f;
        /// <summary>
        /// The speed
        /// </summary>
        public float Speed = 90f;
        /// <summary>
        /// The move
        /// </summary>
        public float MoveX, MoveY;
        /// <summary>
        /// The period
        /// </summary>
        public float Period = 4f;
        /// <summary>
        /// The phase
        /// </summary>
        public float Phase;
        /// <summary>
        /// The strength
        /// </summary>
        public float Strength = 1f;
        /// <summary>
        /// The start on
        /// </summary>
        public bool StartOn;
        /// <summary>
        /// The auto
        /// </summary>
        public bool Auto = true;
        /// <summary>
        /// The pair id
        /// </summary>
        public int PairId = -1;
        /// <summary>
        /// The target id
        /// </summary>
        public int TargetId = -1;
        /// <summary>
        /// The empty
        /// </summary>
        public string Label = string.Empty;
        /// <summary>
        /// The param
        /// </summary>
        public float ParamA;
        /// <summary>
        /// The param
        /// </summary>
        public float ParamB;
    }

    /// <summary>
    /// The hazard def class
    /// </summary>
    public sealed class HazardDef
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The spikes
        /// </summary>
        public HazardKind Kind = HazardKind.Spikes;
        /// <summary>
        /// The height
        /// </summary>
        public float X, Y, Width = 48f, Height = 24f;
        /// <summary>
        /// The rotation
        /// </summary>
        public float Rotation;
        /// <summary>
        /// The move
        /// </summary>
        public float MoveX, MoveY;
        /// <summary>
        /// The range
        /// </summary>
        public float Range = 64f;
        /// <summary>
        /// The period
        /// </summary>
        public float Period = 3f;
        /// <summary>
        /// The phase
        /// </summary>
        public float Phase;
        /// <summary>
        /// The active ratio
        /// </summary>
        public float ActiveRatio = 0.6f;
        /// <summary>
        /// The speed
        /// </summary>
        public float Speed = 90f;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius = 22f;
        /// <summary>
        /// The start on
        /// </summary>
        public bool StartOn = true;
    }

    /// <summary>
    /// The pickup def class
    /// </summary>
    public sealed class PickupDef
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The energy orb
        /// </summary>
        public PickupKind Kind = PickupKind.EnergyOrb;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius = 16f;
    }

    /// <summary>
    /// The gravity zone def class
    /// </summary>
    public sealed class GravityZoneDef
    {
        /// <summary>
        /// The height
        /// </summary>
        public float X, Y, Width = 160f, Height = 160f;
        /// <summary>
        /// The low
        /// </summary>
        public GravityZoneMode Mode = GravityZoneMode.Low;
        /// <summary>
        /// The custom
        /// </summary>
        public float CustomX, CustomY;
        /// <summary>
        /// The strength
        /// </summary>
        public float Strength = 1f;
        /// <summary>
        /// The priority
        /// </summary>
        public int Priority;
    }

    /// <summary>
    /// The checkpoint def class
    /// </summary>
    public sealed class CheckpointDef
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
    }

    /// <summary>
    /// The secret def class
    /// </summary>
    public sealed class SecretDef
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "Secret Chamber";
        /// <summary>
        /// The height
        /// </summary>
        public float X, Y, Width = 160f, Height = 120f;
    }

    /// <summary>
    /// The wire def class
    /// </summary>
    public sealed class WireDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string FromChannel = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ToChannel = string.Empty;
    }

    /// <summary>
    /// The rope def class
    /// </summary>
    public sealed class RopeDef
    {
        /// <summary>
        /// The id
        /// </summary>
        public int IdA = -1;
        /// <summary>
        /// The id
        /// </summary>
        public int IdB = -1;
        /// <summary>
        /// The has anchor
        /// </summary>
        public bool HasAnchorA, HasAnchorB;
        /// <summary>
        /// The anchor by
        /// </summary>
        public float AnchorAX, AnchorAY, AnchorBX, AnchorBY;
        /// <summary>
        /// The max length
        /// </summary>
        public float MaxLength = 180f;
        /// <summary>
        /// The stiffness
        /// </summary>
        public float Stiffness = 0.65f;
    }

    /// <summary>
    /// The spherical level def class
    /// </summary>
    public sealed class SphericalLevelDef
    {
        /// <summary>
        /// The id
        /// </summary>
        public string Id = "custom";
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "Custom Level";
        /// <summary>
        /// The empty
        /// </summary>
        public string Hint = string.Empty;
        /// <summary>
        /// The campaign index
        /// </summary>
        public int CampaignIndex; // 1..50 for campaign, 0 for custom/sandbox
        /// <summary>
        /// The green valley
        /// </summary>
        public WorldTheme Theme = WorldTheme.GreenValley;
        /// <summary>
        /// The width
        /// </summary>
        public float Width = 1280f;
        /// <summary>
        /// The height
        /// </summary>
        public float Height = 720f;
        /// <summary>
        /// The par time
        /// </summary>
        public float ParTime = 30f;
        /// <summary>
        /// The gold time
        /// </summary>
        public float GoldTime = 20f;
        /// <summary>
        /// The start
        /// </summary>
        public float StartX = 96f, StartY = 600f;
        /// <summary>
        /// The normal
        /// </summary>
        public SphereType StartSphere = SphereType.Normal;
        /// <summary>
        /// The normal
        /// </summary>
        public List<SphereType> AllowedSpheres = new List<SphereType> { SphereType.Normal };
        /// <summary>
        /// The goal
        /// </summary>
        public float GoalX = 1180f, GoalY = 600f;
        /// <summary>
        /// The goal radius
        /// </summary>
        public float GoalRadius = 26f;
        /// <summary>
        /// The goal required keys
        /// </summary>
        public int GoalRequiredKeys;
        /// <summary>
        /// The platform def
        /// </summary>
        public List<PlatformDef> Platforms = new List<PlatformDef>();
        /// <summary>
        /// The dynamic object def
        /// </summary>
        public List<DynamicObjectDef> Objects = new List<DynamicObjectDef>();
        /// <summary>
        /// The mechanism def
        /// </summary>
        public List<MechanismDef> Mechanisms = new List<MechanismDef>();
        /// <summary>
        /// The hazard def
        /// </summary>
        public List<HazardDef> Hazards = new List<HazardDef>();
        /// <summary>
        /// The pickup def
        /// </summary>
        public List<PickupDef> Pickups = new List<PickupDef>();
        /// <summary>
        /// The gravity zone def
        /// </summary>
        public List<GravityZoneDef> GravityZones = new List<GravityZoneDef>();
        /// <summary>
        /// The checkpoint def
        /// </summary>
        public List<CheckpointDef> Checkpoints = new List<CheckpointDef>();
        /// <summary>
        /// The secret def
        /// </summary>
        public List<SecretDef> Secrets = new List<SecretDef>();
        /// <summary>
        /// The wire def
        /// </summary>
        public List<WireDef> Wires = new List<WireDef>();
        /// <summary>
        /// The rope def
        /// </summary>
        public List<RopeDef> Ropes = new List<RopeDef>();
        /// <summary>
        /// The is custom
        /// </summary>
        public bool IsCustom;

        /// <summary>
        /// The gravity
        /// </summary>
        public float GravityX;
        /// <summary>
        /// The default gravity
        /// </summary>
        public float GravityY = SphericalConstants.DefaultGravity;

        /// <summary>
        /// Gets the value of the total orbs
        /// </summary>
        public int TotalOrbs => Pickups.Count(p => p.Kind == PickupKind.EnergyOrb);
        /// <summary>
        /// Gets the value of the total keys
        /// </summary>
        public int TotalKeys => Pickups.Count(p => p.Kind == PickupKind.HiddenKey);
        /// <summary>
        /// Gets the value of the total golden
        /// </summary>
        public int TotalGolden => Pickups.Count(p => p.Kind == PickupKind.GoldenSphere);
        /// <summary>
        /// Gets the value of the total collectibles
        /// </summary>
        public int TotalCollectibles => Pickups.Count;

        /// <summary>
        /// Signatures this instance
        /// </summary>
        /// <returns>The string</returns>
        public string Signature()
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + (int)Theme; h = h * 31 + (int)StartSphere;
                h = h * 31 + (int)Width; h = h * 31 + (int)Height;
                h = h * 31 + (int)StartX; h = h * 31 + (int)StartY;
                h = h * 31 + (int)GoalX; h = h * 31 + (int)GoalY;
                for (int i = 0; i < Platforms.Count; i++) { PlatformDef p = Platforms[i]; h = h * 31 + (int)p.X ^ (int)p.Y ^ (int)p.Width ^ (int)p.Height ^ (int)p.Rotation * 7 ^ (int)p.Material; }
                for (int i = 0; i < Mechanisms.Count; i++) { MechanismDef m = Mechanisms[i]; h = h * 31 + (int)m.Kind ^ (int)m.X ^ (int)m.Y ^ (int)m.Width ^ (int)m.MoveX ^ (int)m.MoveY; }
                for (int i = 0; i < Hazards.Count; i++) { HazardDef z = Hazards[i]; h = h * 31 + (int)z.Kind ^ (int)z.X ^ (int)z.Y ^ (int)z.Width; }
                for (int i = 0; i < Objects.Count; i++) { DynamicObjectDef o = Objects[i]; h = h * 31 + (int)o.Kind ^ (int)o.X ^ (int)o.Y; }
                return h.ToString("X8");
            }
        }
    }

    /// <summary>Fluent helpers used by the campaign catalogue and built-in sandbox templates.</summary>
    public static class LevelBuild
    {
        /// <summary>
        /// News the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="campaignIndex">The campaign index</param>
        /// <param name="theme">The theme</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="parTime">The par time</param>
        /// <param name="goldTime">The gold time</param>
        /// <param name="hint">The hint</param>
        /// <returns>The spherical level def</returns>
        public static SphericalLevelDef New(string id, string name, int campaignIndex, WorldTheme theme, float width, float height, float parTime, float goldTime, string hint = "")
        {
            return new SphericalLevelDef
            {
                Id = id, Name = name, CampaignIndex = campaignIndex, Theme = theme, Width = width, Height = height,
                ParTime = parTime, GoldTime = goldTime, Hint = hint
            };
        }

        /// <summary>
        /// Starts the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="type">The type</param>
        /// <param name="extra">The extra</param>
        /// <returns>The </returns>
        public static SphericalLevelDef Start(this SphericalLevelDef l, float x, float y, SphereType type, params SphereType[] extra)
        {
            l.StartX = x; l.StartY = y; l.StartSphere = type;
            l.AllowedSpheres.Clear(); l.AllowedSpheres.Add(type);
            foreach (SphereType t in extra) if (!l.AllowedSpheres.Contains(t)) l.AllowedSpheres.Add(t);
            return l;
        }

        /// <summary>
        /// Goals the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="requiredKeys">The required keys</param>
        /// <param name="radius">The radius</param>
        /// <returns>The </returns>
        public static SphericalLevelDef Goal(this SphericalLevelDef l, float x, float y, int requiredKeys = 0, float radius = 26f)
        {
            l.GoalX = x; l.GoalY = y; l.GoalRequiredKeys = requiredKeys; l.GoalRadius = radius; return l;
        }

        /// <summary>
        /// Boxes the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="mat">The mat</param>
        /// <param name="rotationDeg">The rotation deg</param>
        /// <param name="tag">The tag</param>
        /// <returns>The </returns>
        public static SphericalLevelDef Box(this SphericalLevelDef l, float cx, float cy, float w, float h, MaterialType mat = MaterialType.Stone, float rotationDeg = 0f, string tag = "")
        {
            l.Platforms.Add(new PlatformDef { X = cx, Y = cy, Width = w, Height = h, Material = mat, Rotation = rotationDeg * (float)Math.PI / 180f, Tag = tag ?? string.Empty });
            return l;
        }

        /// <summary>
        /// Adds the box using the specified l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="mat">The mat</param>
        /// <param name="rotationDeg">The rotation deg</param>
        /// <param name="tag">The tag</param>
        /// <returns>The </returns>
        public static PlatformDef AddBox(this SphericalLevelDef l, float cx, float cy, float w, float h, MaterialType mat = MaterialType.Stone, float rotationDeg = 0f, string tag = "")
        {
            PlatformDef d = new PlatformDef { X = cx, Y = cy, Width = w, Height = h, Material = mat, Rotation = rotationDeg * (float)Math.PI / 180f, Tag = tag ?? string.Empty };
            l.Platforms.Add(d); return d;
        }

        /// <summary>
        /// Ices the block using the specified l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="meltable">The meltable</param>
        /// <param name="channel">The channel</param>
        /// <param name="breakable">The breakable</param>
        /// <returns>The </returns>
        public static PlatformDef IceBlock(this SphericalLevelDef l, float cx, float cy, float w, float h, bool meltable = true, string channel = "", bool breakable = true)
        {
            PlatformDef d = new PlatformDef { X = cx, Y = cy, Width = w, Height = h, Material = MaterialType.Ice, Breakable = breakable, Meltable = meltable, Channel = channel ?? string.Empty, HasBreakOutput = !string.IsNullOrEmpty(channel), Tag = "ice" };
            l.Platforms.Add(d); return d;
        }

        /// <summary>
        /// Crystals the block using the specified l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="breakable">The breakable</param>
        /// <returns>The </returns>
        public static PlatformDef CrystalBlock(this SphericalLevelDef l, float cx, float cy, float w, float h, bool breakable = true)
        {
            PlatformDef d = new PlatformDef { X = cx, Y = cy, Width = w, Height = h, Material = MaterialType.Crystal, Breakable = breakable, Tag = "crystal" };
            l.Platforms.Add(d); return d;
        }

        /// <summary>
        /// Objs the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="kind">The kind</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="material">The material</param>
        /// <param name="massScale">The mass scale</param>
        /// <returns>The id</returns>
        public static int Obj(this SphericalLevelDef l, DynamicObjectKind kind, float cx, float cy, float w = 36f, float h = 36f, MaterialType? material = null, float massScale = 1f)
        {
            int id = 1; foreach (DynamicObjectDef o in l.Objects) if (o.Id >= id) id = o.Id + 1;
            MaterialType mat = material ?? (kind == DynamicObjectKind.Crate ? MaterialType.Wood : kind == DynamicObjectKind.Barrel ? MaterialType.Metal : kind == DynamicObjectKind.Boulder ? MaterialType.Stone : kind == DynamicObjectKind.Weight ? MaterialType.Metal : kind == DynamicObjectKind.MetalBox ? MaterialType.Metal : kind == DynamicObjectKind.FrozenBlock ? MaterialType.Ice : MaterialType.Rubber);
            DynamicObjectDef def = new DynamicObjectDef { Id = id, Kind = kind, X = cx, Y = cy, Width = w, Height = h, Material = mat, MassScale = massScale, Magnetic = mat == MaterialType.Metal || mat == MaterialType.Magnetic };
            l.Objects.Add(def); return id;
        }

        /// <summary>
        /// Meches the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="def">The def</param>
        /// <returns>The def</returns>
        public static MechanismDef Mech(this SphericalLevelDef l, MechanismDef def)
        {
            int id = 1; foreach (MechanismDef m in l.Mechanisms) if (m.Id >= id) id = m.Id + 1;
            def.Id = id; l.Mechanisms.Add(def); return def;
        }

        /// <summary>
        /// Plates the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="channel">The channel</param>
        /// <param name="minWeight">The min weight</param>
        /// <param name="required">The required</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Plate(this SphericalLevelDef l, float cx, float cy, float w, float h, string channel, float minWeight = 0.45f, SphereType? required = null)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.PressurePlate, X = cx, Y = cy, Width = w, Height = h, Channel = channel, MinWeight = minWeight, RequiredSphere = required?.ToString() ?? string.Empty, Material = MaterialType.Metal });
        }

        /// <summary>
        /// Levers the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="channel">The channel</param>
        /// <param name="startOn">The start on</param>
        /// <param name="requiresChannel">The requires channel</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Lever(this SphericalLevelDef l, float cx, float cy, string channel, bool startOn = false, string requiresChannel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Lever, X = cx, Y = cy, Width = 40f, Height = 44f, Channel = channel, StartOn = startOn, RequiresChannel = requiresChannel ?? string.Empty, Range = 78f, Material = MaterialType.Metal });
        }

        /// <summary>
        /// Sensors the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="range">The range</param>
        /// <param name="channel">The channel</param>
        /// <param name="required">The required</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Sensor(this SphericalLevelDef l, float cx, float cy, float range, string channel, SphereType? required = null)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.ProximitySensor, X = cx, Y = cy, Width = 28f, Height = 28f, Range = range, Channel = channel, RequiredSphere = required?.ToString() ?? string.Empty, Material = MaterialType.Magnetic });
        }

        /// <summary>
        /// Timers the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="channel">The channel</param>
        /// <param name="seconds">The seconds</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Timer(this SphericalLevelDef l, float cx, float cy, string channel, float seconds)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.TimerSwitch, X = cx, Y = cy, Width = 40f, Height = 44f, Channel = channel, Period = seconds, Range = 78f, Material = MaterialType.Metal });
        }

        /// <summary>
        /// Doors the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="requiresChannel">The requires channel</param>
        /// <param name="auto">The auto</param>
        /// <param name="required">The required</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Door(this SphericalLevelDef l, float cx, float cy, float w, float h, string requiresChannel = "", bool auto = false, SphereType? required = null)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Door, X = cx, Y = cy, Width = w, Height = h, RequiresChannel = requiresChannel ?? string.Empty, Auto = auto, RequiredSphere = required?.ToString() ?? string.Empty, Range = 90f, Material = MaterialType.Metal });
        }

        /// <summary>
        /// Movings the platform using the specified l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="moveX">The move</param>
        /// <param name="moveY">The move</param>
        /// <param name="period">The period</param>
        /// <param name="phase">The phase</param>
        /// <param name="auto">The auto</param>
        /// <param name="requiresChannel">The requires channel</param>
        /// <param name="mat">The mat</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef MovingPlatform(this SphericalLevelDef l, float cx, float cy, float w, float h, float moveX, float moveY, float period, float phase = 0f, bool auto = true, string requiresChannel = "", MaterialType mat = MaterialType.Metal)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.MovingPlatform, X = cx, Y = cy, Width = w, Height = h, MoveX = moveX, MoveY = moveY, Period = period, Phase = phase, Auto = auto, RequiresChannel = requiresChannel ?? string.Empty, Material = mat, Speed = 110f });
        }

        /// <summary>
        /// Hydraulics the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="moveX">The move</param>
        /// <param name="moveY">The move</param>
        /// <param name="speed">The speed</param>
        /// <param name="requiresChannel">The requires channel</param>
        /// <param name="mat">The mat</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Hydraulic(this SphericalLevelDef l, float cx, float cy, float w, float h, float moveX, float moveY, float speed, string requiresChannel, MaterialType mat = MaterialType.Metal)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.HydraulicPlatform, X = cx, Y = cy, Width = w, Height = h, MoveX = moveX, MoveY = moveY, Speed = speed, RequiresChannel = requiresChannel ?? string.Empty, Auto = false, Material = mat });
        }

        /// <summary>
        /// Rotatings the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="speedDeg">The speed deg</param>
        /// <param name="requiresChannel">The requires channel</param>
        /// <param name="auto">The auto</param>
        /// <param name="mat">The mat</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Rotating(this SphericalLevelDef l, float cx, float cy, float w, float h, float speedDeg, string requiresChannel = "", bool auto = true, MaterialType mat = MaterialType.Metal)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.RotatingPlatform, X = cx, Y = cy, Width = w, Height = h, Speed = speedDeg, RequiresChannel = requiresChannel ?? string.Empty, Auto = auto, Material = mat });
        }

        /// <summary>
        /// Seesaws the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="maxAngleDeg">The max angle deg</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Seesaw(this SphericalLevelDef l, float cx, float cy, float w, float h, float maxAngleDeg = 16f)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Seesaw, X = cx, Y = cy, Width = w, Height = h, Strength = maxAngleDeg, Material = MaterialType.Wood });
        }

        /// <summary>
        /// Retractables the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="moveX">The move</param>
        /// <param name="moveY">The move</param>
        /// <param name="speed">The speed</param>
        /// <param name="requiresChannel">The requires channel</param>
        /// <param name="auto">The auto</param>
        /// <param name="period">The period</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Retractable(this SphericalLevelDef l, float cx, float cy, float w, float h, float moveX, float moveY, float speed, string requiresChannel, bool auto = false, float period = 4f)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.RetractablePlatform, X = cx, Y = cy, Width = w, Height = h, MoveX = moveX, MoveY = moveY, Speed = speed, RequiresChannel = requiresChannel ?? string.Empty, Auto = auto, Period = period, Material = MaterialType.Metal });
        }

        /// <summary>
        /// Disappearings the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="onTime">The on time</param>
        /// <param name="offTime">The off time</param>
        /// <param name="phase">The phase</param>
        /// <param name="auto">The auto</param>
        /// <param name="requiresChannel">The requires channel</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Disappearing(this SphericalLevelDef l, float cx, float cy, float w, float h, float onTime, float offTime, float phase = 0f, bool auto = true, string requiresChannel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.DisappearingPlatform, X = cx, Y = cy, Width = w, Height = h, Period = onTime + offTime, ParamA = onTime, Phase = phase, Auto = auto, RequiresChannel = requiresChannel ?? string.Empty, Material = MaterialType.Metal });
        }

        /// <summary>
        /// Breakables the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="mat">The mat</param>
        /// <param name="channel">The channel</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Breakable(this SphericalLevelDef l, float cx, float cy, float w, float h, MaterialType mat = MaterialType.Crystal, string channel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.BreakablePlatform, X = cx, Y = cy, Width = w, Height = h, Material = mat, Channel = channel ?? string.Empty });
        }

        /// <summary>
        /// Springs the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="impulseX">The impulse</param>
        /// <param name="impulseY">The impulse</param>
        /// <param name="speed">The speed</param>
        /// <param name="cooldown">The cooldown</param>
        /// <param name="requiresChannel">The requires channel</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Spring(this SphericalLevelDef l, float cx, float cy, float w, float h, float impulseX, float impulseY, float speed, float cooldown = 0.3f, string requiresChannel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Spring, X = cx, Y = cy, Width = w, Height = h, MoveX = impulseX, MoveY = impulseY, Speed = speed, Period = cooldown, RequiresChannel = requiresChannel ?? string.Empty, Material = MaterialType.Rubber });
        }

        /// <summary>
        /// Launchers the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="angleDeg">The angle deg</param>
        /// <param name="speed">The speed</param>
        /// <param name="cooldown">The cooldown</param>
        /// <param name="requiresChannel">The requires channel</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Launcher(this SphericalLevelDef l, float cx, float cy, float angleDeg, float speed, float cooldown = 0.6f, string requiresChannel = "")
        {
            float a = angleDeg * (float)Math.PI / 180f;
            return l.Mech(new MechanismDef { Kind = MechanismKind.Launcher, X = cx, Y = cy, Width = 56f, Height = 30f, MoveX = (float)Math.Cos(a), MoveY = (float)Math.Sin(a), Speed = speed, Period = cooldown, RequiresChannel = requiresChannel ?? string.Empty, Material = MaterialType.Metal });
        }

        /// <summary>
        /// Pistons the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="moveX">The move</param>
        /// <param name="moveY">The move</param>
        /// <param name="speed">The speed</param>
        /// <param name="period">The period</param>
        /// <param name="phase">The phase</param>
        /// <param name="auto">The auto</param>
        /// <param name="requiresChannel">The requires channel</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Piston(this SphericalLevelDef l, float cx, float cy, float w, float h, float moveX, float moveY, float speed, float period, float phase = 0f, bool auto = true, string requiresChannel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Piston, X = cx, Y = cy, Width = w, Height = h, MoveX = moveX, MoveY = moveY, Speed = speed, Period = period, Phase = phase, Auto = auto, RequiresChannel = requiresChannel ?? string.Empty, Material = MaterialType.Metal });
        }

        /// <summary>
        /// Fans the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="forceX">The force</param>
        /// <param name="forceY">The force</param>
        /// <param name="strength">The strength</param>
        /// <param name="requiresChannel">The requires channel</param>
        /// <param name="auto">The auto</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Fan(this SphericalLevelDef l, float cx, float cy, float w, float h, float forceX, float forceY, float strength = 1f, string requiresChannel = "", bool auto = true)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Fan, X = cx, Y = cy, Width = w, Height = h, MoveX = forceX, MoveY = forceY, Strength = strength, Speed = 900f * strength, RequiresChannel = requiresChannel ?? string.Empty, Auto = auto, Material = MaterialType.Metal });
        }

        /// <summary>
        /// Magnets the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="range">The range</param>
        /// <param name="strength">The strength</param>
        /// <param name="requiresChannel">The requires channel</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Magnet(this SphericalLevelDef l, float cx, float cy, float range, float strength, string requiresChannel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Magnet, X = cx, Y = cy, Range = range, Strength = strength, RequiresChannel = requiresChannel ?? string.Empty, Auto = true, Material = MaterialType.Magnetic });
        }

        /// <summary>
        /// Conveyors the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="speed">The speed</param>
        /// <param name="dir">The dir</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Conveyor(this SphericalLevelDef l, float cx, float cy, float w, float h, float speed, float dir = 1f)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Conveyor, X = cx, Y = cy, Width = w, Height = h, Speed = speed, MoveX = dir, Material = MaterialType.Metal });
        }

        /// <summary>
        /// Pulleys the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="secondX">The second</param>
        /// <param name="secondY">The second</param>
        /// <param name="maxTravel">The max travel</param>
        /// <param name="speed">The speed</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Pulley(this SphericalLevelDef l, float cx, float cy, float w, float h, float secondX, float secondY, float maxTravel = 120f, float speed = 70f)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Pulley, X = cx, Y = cy, Width = w, Height = h, TargetId = 0, MoveX = secondX, MoveY = secondY, ParamA = maxTravel, Speed = speed, Material = MaterialType.Wood });
        }

        /// <summary>
        /// Gears the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <param name="speedDeg">The speed deg</param>
        /// <param name="period">The period</param>
        /// <param name="auto">The auto</param>
        /// <param name="requiresChannel">The requires channel</param>
        /// <returns>The mechanism def</returns>
        public static MechanismDef Gear(this SphericalLevelDef l, float cx, float cy, float radius, float speedDeg, float period, bool auto = true, string requiresChannel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Gear, X = cx, Y = cy, Width = radius * 2f, Height = radius * 2f, Speed = speedDeg, Period = period, Auto = auto, RequiresChannel = requiresChannel ?? string.Empty, Material = MaterialType.Metal });
        }

        /// <summary>
        /// Pickups the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The id</returns>
        public static int Pickup(this SphericalLevelDef l, PickupKind kind, float x, float y)
        {
            int id = 1; foreach (PickupDef p in l.Pickups) if (p.Id >= id) id = p.Id + 1;
            l.Pickups.Add(new PickupDef { Id = id, Kind = kind, X = x, Y = y }); return id;
        }

        /// <summary>
        /// Hazards the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="def">The def</param>
        /// <returns>The def</returns>
        public static HazardDef Hazard(this SphericalLevelDef l, HazardDef def)
        {
            int id = 1; foreach (HazardDef h in l.Hazards) if (h.Id >= id) id = h.Id + 1;
            def.Id = id; l.Hazards.Add(def); return def;
        }

        /// <summary>
        /// Spikeses the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <returns>The hazard def</returns>
        public static HazardDef Spikes(this SphericalLevelDef l, float cx, float cy, float w, float h = 24f)
            => l.Hazard(new HazardDef { Kind = HazardKind.Spikes, X = cx, Y = cy, Width = w, Height = h });
        /// <summary>
        /// Lasers the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="period">The period</param>
        /// <param name="phase">The phase</param>
        /// <param name="activeRatio">The active ratio</param>
        /// <returns>The hazard def</returns>
        public static HazardDef Laser(this SphericalLevelDef l, float cx, float cy, float w, float h, float period = 3f, float phase = 0f, float activeRatio = 0.55f)
            => l.Hazard(new HazardDef { Kind = HazardKind.Laser, X = cx, Y = cy, Width = w, Height = h, Period = period, Phase = phase, ActiveRatio = activeRatio });
        /// <summary>
        /// Crushers the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="moveX">The move</param>
        /// <param name="moveY">The move</param>
        /// <param name="period">The period</param>
        /// <param name="phase">The phase</param>
        /// <returns>The hazard def</returns>
        public static HazardDef Crusher(this SphericalLevelDef l, float cx, float cy, float w, float h, float moveX, float moveY, float period, float phase = 0f)
            => l.Hazard(new HazardDef { Kind = HazardKind.Crusher, X = cx, Y = cy, Width = w, Height = h, MoveX = moveX, MoveY = moveY, Period = period, Phase = phase });
        /// <summary>
        /// Saws the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <param name="speedDeg">The speed deg</param>
        /// <param name="moveX">The move</param>
        /// <param name="moveY">The move</param>
        /// <param name="period">The period</param>
        /// <param name="phase">The phase</param>
        /// <returns>The hazard def</returns>
        public static HazardDef Saw(this SphericalLevelDef l, float cx, float cy, float radius, float speedDeg, float moveX = 0f, float moveY = 0f, float period = 4f, float phase = 0f)
            => l.Hazard(new HazardDef { Kind = HazardKind.Saw, X = cx, Y = cy, Width = radius * 2f, Height = radius * 2f, Radius = radius, Speed = speedDeg, MoveX = moveX, MoveY = moveY, Period = period, Phase = phase });
        /// <summary>
        /// Electrics the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="period">The period</param>
        /// <param name="phase">The phase</param>
        /// <param name="activeRatio">The active ratio</param>
        /// <returns>The hazard def</returns>
        public static HazardDef Electric(this SphericalLevelDef l, float cx, float cy, float w, float h, float period = 3f, float phase = 0f, float activeRatio = 0.5f)
            => l.Hazard(new HazardDef { Kind = HazardKind.ElectricZone, X = cx, Y = cy, Width = w, Height = h, Period = period, Phase = phase, ActiveRatio = activeRatio });
        /// <summary>
        /// Fires the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <returns>The hazard def</returns>
        public static HazardDef Fire(this SphericalLevelDef l, float cx, float cy, float w, float h = 36f)
            => l.Hazard(new HazardDef { Kind = HazardKind.Fire, X = cx, Y = cy, Width = w, Height = h });
        /// <summary>
        /// Waters the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <returns>The hazard def</returns>
        public static HazardDef Water(this SphericalLevelDef l, float cx, float cy, float w, float h = 90f)
            => l.Hazard(new HazardDef { Kind = HazardKind.DeepWater, X = cx, Y = cy, Width = w, Height = h });
        /// <summary>
        /// Fallings the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="period">The period</param>
        /// <param name="phase">The phase</param>
        /// <param name="drop">The drop</param>
        /// <returns>The hazard def</returns>
        public static HazardDef Falling(this SphericalLevelDef l, float cx, float cy, float w, float h, float period = 3.5f, float phase = 0f, float drop = 240f)
            => l.Hazard(new HazardDef { Kind = HazardKind.FallingBlock, X = cx, Y = cy, Width = w, Height = h, Period = period, Phase = phase, MoveY = drop });
        /// <summary>
        /// Crushes the zone using the specified l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="period">The period</param>
        /// <param name="phase">The phase</param>
        /// <param name="activeRatio">The active ratio</param>
        /// <returns>The hazard def</returns>
        public static HazardDef CrushZone(this SphericalLevelDef l, float cx, float cy, float w, float h, float period = 4f, float phase = 0f, float activeRatio = 0.4f)
            => l.Hazard(new HazardDef { Kind = HazardKind.CrushZone, X = cx, Y = cy, Width = w, Height = h, Period = period, Phase = phase, ActiveRatio = activeRatio });

        /// <summary>
        /// Gravities the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="mode">The mode</param>
        /// <param name="strength">The strength</param>
        /// <param name="priority">The priority</param>
        /// <param name="customX">The custom</param>
        /// <param name="customY">The custom</param>
        /// <returns>The </returns>
        public static GravityZoneDef Gravity(this SphericalLevelDef l, float cx, float cy, float w, float h, GravityZoneMode mode, float strength = 1f, int priority = 0, float customX = 0f, float customY = 0f)
        {
            GravityZoneDef z = new GravityZoneDef { X = cx - w * 0.5f, Y = cy - h * 0.5f, Width = w, Height = h, Mode = mode, Strength = strength, Priority = priority, CustomX = customX, CustomY = customY };
            l.GravityZones.Add(z); return z;
        }

        /// <summary>
        /// Energies the barrier using the specified l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <returns>The </returns>
        public static PlatformDef EnergyBarrier(this SphericalLevelDef l, float cx, float cy, float w, float h)
        {
            PlatformDef d = new PlatformDef { X = cx, Y = cy, Width = w, Height = h, Material = MaterialType.Crystal, Tag = "energy_barrier" };
            l.Platforms.Add(d); return d;
        }

        /// <summary>
        /// Breakables the box using the specified l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="mat">The mat</param>
        /// <param name="channel">The channel</param>
        /// <param name="meltable">The meltable</param>
        /// <returns>The </returns>
        public static PlatformDef BreakableBox(this SphericalLevelDef l, float cx, float cy, float w, float h, MaterialType mat = MaterialType.Crystal, string channel = "", bool meltable = false)
        {
            PlatformDef d = new PlatformDef { X = cx, Y = cy, Width = w, Height = h, Material = mat, Breakable = true, Meltable = meltable, Channel = channel ?? string.Empty, HasBreakOutput = !string.IsNullOrEmpty(channel), Tag = meltable ? "ice" : "breakable" };
            l.Platforms.Add(d); return d;
        }

        /// <summary>
        /// Checkpoints the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The cp</returns>
        public static CheckpointDef Checkpoint(this SphericalLevelDef l, float x, float y)
        {
            int id = 1; foreach (CheckpointDef c in l.Checkpoints) if (c.Id >= id) id = c.Id + 1;
            CheckpointDef cp = new CheckpointDef { Id = id, X = x, Y = y }; l.Checkpoints.Add(cp); return cp;
        }

        /// <summary>
        /// Secrets the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="name">The name</param>
        /// <returns>The sec</returns>
        public static SecretDef Secret(this SphericalLevelDef l, float cx, float cy, float w, float h, string name = "Secret Chamber")
        {
            int id = 1; foreach (SecretDef s in l.Secrets) if (s.Id >= id) id = s.Id + 1;
            SecretDef sec = new SecretDef { Id = id, Name = name, X = cx - w * 0.5f, Y = cy - h * 0.5f, Width = w, Height = h }; l.Secrets.Add(sec); return sec;
        }

        /// <summary>
        /// Wires the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        /// <returns>The </returns>
        public static SphericalLevelDef Wire(this SphericalLevelDef l, string from, string to)
        {
            l.Wires.Add(new WireDef { FromChannel = from, ToChannel = to }); return l;
        }

        /// <summary>
        /// Ropes the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="idA">The id</param>
        /// <param name="idB">The id</param>
        /// <param name="maxLength">The max length</param>
        /// <param name="anchorA">The anchor</param>
        /// <param name="ax">The ax</param>
        /// <param name="ay">The ay</param>
        /// <returns>The </returns>
        public static RopeDef Rope(this SphericalLevelDef l, int idA, int idB, float maxLength, bool anchorA = false, float ax = 0f, float ay = 0f)
        {
            RopeDef r = new RopeDef { IdA = idA, IdB = idB, MaxLength = maxLength, HasAnchorA = anchorA, AnchorAX = ax, AnchorAY = ay };
            l.Ropes.Add(r); return r;
        }
    }
}
