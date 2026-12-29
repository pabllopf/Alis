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
    public sealed class PlatformDef
    {
        public string Tag = string.Empty;
        public float X, Y, Width = 128f, Height = 24f;
        public float Rotation;
        public MaterialType Material = MaterialType.Stone;
        public bool Breakable;
        public bool Meltable;
        public string Channel = string.Empty;
        public bool HasBreakOutput;
    }

    public sealed class DynamicObjectDef
    {
        public int Id;
        public DynamicObjectKind Kind = DynamicObjectKind.Crate;
        public float X, Y, Width = 36f, Height = 36f, Rotation;
        public MaterialType Material = MaterialType.Wood;
        public float MassScale = 1f;
        public bool Magnetic;
    }

    public sealed class MechanismDef
    {
        public int Id;
        public MechanismKind Kind = MechanismKind.PressurePlate;
        public float X, Y, Width = 64f, Height = 16f;
        public float Rotation;
        public MaterialType Material = MaterialType.Metal;
        public string Channel = string.Empty;
        public string RequiresChannel = string.Empty;
        public string RequiredSphere = string.Empty;
        public float MinWeight = 0.45f;
        public float Range = 34f;
        public float Speed = 90f;
        public float MoveX, MoveY;
        public float Period = 4f;
        public float Phase;
        public float Strength = 1f;
        public bool StartOn;
        public bool Auto = true;
        public int PairId = -1;
        public int TargetId = -1;
        public string Label = string.Empty;
        public float ParamA;
        public float ParamB;
    }

    public sealed class HazardDef
    {
        public int Id;
        public HazardKind Kind = HazardKind.Spikes;
        public float X, Y, Width = 48f, Height = 24f;
        public float Rotation;
        public float MoveX, MoveY;
        public float Range = 64f;
        public float Period = 3f;
        public float Phase;
        public float ActiveRatio = 0.6f;
        public float Speed = 90f;
        public float Radius = 22f;
        public bool StartOn = true;
    }

    public sealed class PickupDef
    {
        public int Id;
        public PickupKind Kind = PickupKind.EnergyOrb;
        public float X, Y;
        public float Radius = 16f;
    }

    public sealed class GravityZoneDef
    {
        public float X, Y, Width = 160f, Height = 160f;
        public GravityZoneMode Mode = GravityZoneMode.Low;
        public float CustomX, CustomY;
        public float Strength = 1f;
        public int Priority;
    }

    public sealed class CheckpointDef
    {
        public int Id;
        public float X, Y;
    }

    public sealed class SecretDef
    {
        public int Id;
        public string Name = "Secret Chamber";
        public float X, Y, Width = 160f, Height = 120f;
    }

    public sealed class WireDef
    {
        public string FromChannel = string.Empty;
        public string ToChannel = string.Empty;
    }

    public sealed class RopeDef
    {
        public int IdA = -1;
        public int IdB = -1;
        public bool HasAnchorA, HasAnchorB;
        public float AnchorAX, AnchorAY, AnchorBX, AnchorBY;
        public float MaxLength = 180f;
        public float Stiffness = 0.65f;
    }

    public sealed class SphericalLevelDef
    {
        public string Id = "custom";
        public string Name = "Custom Level";
        public string Hint = string.Empty;
        public int CampaignIndex; // 1..50 for campaign, 0 for custom/sandbox
        public WorldTheme Theme = WorldTheme.GreenValley;
        public float Width = 1280f;
        public float Height = 720f;
        public float ParTime = 30f;
        public float GoldTime = 20f;
        public float StartX = 96f, StartY = 600f;
        public SphereType StartSphere = SphereType.Normal;
        public List<SphereType> AllowedSpheres = new List<SphereType> { SphereType.Normal };
        public float GoalX = 1180f, GoalY = 600f;
        public float GoalRadius = 26f;
        public int GoalRequiredKeys;
        public List<PlatformDef> Platforms = new List<PlatformDef>();
        public List<DynamicObjectDef> Objects = new List<DynamicObjectDef>();
        public List<MechanismDef> Mechanisms = new List<MechanismDef>();
        public List<HazardDef> Hazards = new List<HazardDef>();
        public List<PickupDef> Pickups = new List<PickupDef>();
        public List<GravityZoneDef> GravityZones = new List<GravityZoneDef>();
        public List<CheckpointDef> Checkpoints = new List<CheckpointDef>();
        public List<SecretDef> Secrets = new List<SecretDef>();
        public List<WireDef> Wires = new List<WireDef>();
        public List<RopeDef> Ropes = new List<RopeDef>();
        public bool IsCustom;

        public float GravityX;
        public float GravityY = SphericalConstants.DefaultGravity;

        public int TotalOrbs => Pickups.Count(p => p.Kind == PickupKind.EnergyOrb);
        public int TotalKeys => Pickups.Count(p => p.Kind == PickupKind.HiddenKey);
        public int TotalGolden => Pickups.Count(p => p.Kind == PickupKind.GoldenSphere);
        public int TotalCollectibles => Pickups.Count;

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
        public static SphericalLevelDef New(string id, string name, int campaignIndex, WorldTheme theme, float width, float height, float parTime, float goldTime, string hint = "")
        {
            return new SphericalLevelDef
            {
                Id = id, Name = name, CampaignIndex = campaignIndex, Theme = theme, Width = width, Height = height,
                ParTime = parTime, GoldTime = goldTime, Hint = hint
            };
        }

        public static SphericalLevelDef Start(this SphericalLevelDef l, float x, float y, SphereType type, params SphereType[] extra)
        {
            l.StartX = x; l.StartY = y; l.StartSphere = type;
            l.AllowedSpheres.Clear(); l.AllowedSpheres.Add(type);
            foreach (SphereType t in extra) if (!l.AllowedSpheres.Contains(t)) l.AllowedSpheres.Add(t);
            return l;
        }

        public static SphericalLevelDef Goal(this SphericalLevelDef l, float x, float y, int requiredKeys = 0, float radius = 26f)
        {
            l.GoalX = x; l.GoalY = y; l.GoalRequiredKeys = requiredKeys; l.GoalRadius = radius; return l;
        }

        public static SphericalLevelDef Box(this SphericalLevelDef l, float cx, float cy, float w, float h, MaterialType mat = MaterialType.Stone, float rotationDeg = 0f, string tag = "")
        {
            l.Platforms.Add(new PlatformDef { X = cx, Y = cy, Width = w, Height = h, Material = mat, Rotation = rotationDeg * (float)Math.PI / 180f, Tag = tag ?? string.Empty });
            return l;
        }

        public static PlatformDef AddBox(this SphericalLevelDef l, float cx, float cy, float w, float h, MaterialType mat = MaterialType.Stone, float rotationDeg = 0f, string tag = "")
        {
            PlatformDef d = new PlatformDef { X = cx, Y = cy, Width = w, Height = h, Material = mat, Rotation = rotationDeg * (float)Math.PI / 180f, Tag = tag ?? string.Empty };
            l.Platforms.Add(d); return d;
        }

        public static PlatformDef IceBlock(this SphericalLevelDef l, float cx, float cy, float w, float h, bool meltable = true, string channel = "", bool breakable = true)
        {
            PlatformDef d = new PlatformDef { X = cx, Y = cy, Width = w, Height = h, Material = MaterialType.Ice, Breakable = breakable, Meltable = meltable, Channel = channel ?? string.Empty, HasBreakOutput = !string.IsNullOrEmpty(channel), Tag = "ice" };
            l.Platforms.Add(d); return d;
        }

        public static PlatformDef CrystalBlock(this SphericalLevelDef l, float cx, float cy, float w, float h, bool breakable = true)
        {
            PlatformDef d = new PlatformDef { X = cx, Y = cy, Width = w, Height = h, Material = MaterialType.Crystal, Breakable = breakable, Tag = "crystal" };
            l.Platforms.Add(d); return d;
        }

        public static int Obj(this SphericalLevelDef l, DynamicObjectKind kind, float cx, float cy, float w = 36f, float h = 36f, MaterialType? material = null, float massScale = 1f)
        {
            int id = 1; foreach (DynamicObjectDef o in l.Objects) if (o.Id >= id) id = o.Id + 1;
            MaterialType mat = material ?? (kind == DynamicObjectKind.Crate ? MaterialType.Wood : kind == DynamicObjectKind.Barrel ? MaterialType.Metal : kind == DynamicObjectKind.Boulder ? MaterialType.Stone : kind == DynamicObjectKind.Weight ? MaterialType.Metal : kind == DynamicObjectKind.MetalBox ? MaterialType.Metal : kind == DynamicObjectKind.FrozenBlock ? MaterialType.Ice : MaterialType.Rubber);
            DynamicObjectDef def = new DynamicObjectDef { Id = id, Kind = kind, X = cx, Y = cy, Width = w, Height = h, Material = mat, MassScale = massScale, Magnetic = mat == MaterialType.Metal || mat == MaterialType.Magnetic };
            l.Objects.Add(def); return id;
        }

        public static MechanismDef Mech(this SphericalLevelDef l, MechanismDef def)
        {
            int id = 1; foreach (MechanismDef m in l.Mechanisms) if (m.Id >= id) id = m.Id + 1;
            def.Id = id; l.Mechanisms.Add(def); return def;
        }

        public static MechanismDef Plate(this SphericalLevelDef l, float cx, float cy, float w, float h, string channel, float minWeight = 0.45f, SphereType? required = null)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.PressurePlate, X = cx, Y = cy, Width = w, Height = h, Channel = channel, MinWeight = minWeight, RequiredSphere = required?.ToString() ?? string.Empty, Material = MaterialType.Metal });
        }

        public static MechanismDef Lever(this SphericalLevelDef l, float cx, float cy, string channel, bool startOn = false, string requiresChannel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Lever, X = cx, Y = cy, Width = 40f, Height = 44f, Channel = channel, StartOn = startOn, RequiresChannel = requiresChannel ?? string.Empty, Range = 78f, Material = MaterialType.Metal });
        }

        public static MechanismDef Sensor(this SphericalLevelDef l, float cx, float cy, float range, string channel, SphereType? required = null)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.ProximitySensor, X = cx, Y = cy, Width = 28f, Height = 28f, Range = range, Channel = channel, RequiredSphere = required?.ToString() ?? string.Empty, Material = MaterialType.Magnetic });
        }

        public static MechanismDef Timer(this SphericalLevelDef l, float cx, float cy, string channel, float seconds)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.TimerSwitch, X = cx, Y = cy, Width = 40f, Height = 44f, Channel = channel, Period = seconds, Range = 78f, Material = MaterialType.Metal });
        }

        public static MechanismDef Door(this SphericalLevelDef l, float cx, float cy, float w, float h, string requiresChannel = "", bool auto = false, SphereType? required = null)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Door, X = cx, Y = cy, Width = w, Height = h, RequiresChannel = requiresChannel ?? string.Empty, Auto = auto, RequiredSphere = required?.ToString() ?? string.Empty, Range = 90f, Material = MaterialType.Metal });
        }

        public static MechanismDef MovingPlatform(this SphericalLevelDef l, float cx, float cy, float w, float h, float moveX, float moveY, float period, float phase = 0f, bool auto = true, string requiresChannel = "", MaterialType mat = MaterialType.Metal)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.MovingPlatform, X = cx, Y = cy, Width = w, Height = h, MoveX = moveX, MoveY = moveY, Period = period, Phase = phase, Auto = auto, RequiresChannel = requiresChannel ?? string.Empty, Material = mat, Speed = 110f });
        }

        public static MechanismDef Hydraulic(this SphericalLevelDef l, float cx, float cy, float w, float h, float moveX, float moveY, float speed, string requiresChannel, MaterialType mat = MaterialType.Metal)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.HydraulicPlatform, X = cx, Y = cy, Width = w, Height = h, MoveX = moveX, MoveY = moveY, Speed = speed, RequiresChannel = requiresChannel ?? string.Empty, Auto = false, Material = mat });
        }

        public static MechanismDef Rotating(this SphericalLevelDef l, float cx, float cy, float w, float h, float speedDeg, string requiresChannel = "", bool auto = true, MaterialType mat = MaterialType.Metal)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.RotatingPlatform, X = cx, Y = cy, Width = w, Height = h, Speed = speedDeg, RequiresChannel = requiresChannel ?? string.Empty, Auto = auto, Material = mat });
        }

        public static MechanismDef Seesaw(this SphericalLevelDef l, float cx, float cy, float w, float h, float maxAngleDeg = 16f)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Seesaw, X = cx, Y = cy, Width = w, Height = h, Strength = maxAngleDeg, Material = MaterialType.Wood });
        }

        public static MechanismDef Retractable(this SphericalLevelDef l, float cx, float cy, float w, float h, float moveX, float moveY, float speed, string requiresChannel, bool auto = false, float period = 4f)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.RetractablePlatform, X = cx, Y = cy, Width = w, Height = h, MoveX = moveX, MoveY = moveY, Speed = speed, RequiresChannel = requiresChannel ?? string.Empty, Auto = auto, Period = period, Material = MaterialType.Metal });
        }

        public static MechanismDef Disappearing(this SphericalLevelDef l, float cx, float cy, float w, float h, float onTime, float offTime, float phase = 0f, bool auto = true, string requiresChannel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.DisappearingPlatform, X = cx, Y = cy, Width = w, Height = h, Period = onTime + offTime, ParamA = onTime, Phase = phase, Auto = auto, RequiresChannel = requiresChannel ?? string.Empty, Material = MaterialType.Metal });
        }

        public static MechanismDef Breakable(this SphericalLevelDef l, float cx, float cy, float w, float h, MaterialType mat = MaterialType.Crystal, string channel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.BreakablePlatform, X = cx, Y = cy, Width = w, Height = h, Material = mat, Channel = channel ?? string.Empty });
        }

        public static MechanismDef Spring(this SphericalLevelDef l, float cx, float cy, float w, float h, float impulseX, float impulseY, float speed, float cooldown = 0.3f, string requiresChannel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Spring, X = cx, Y = cy, Width = w, Height = h, MoveX = impulseX, MoveY = impulseY, Speed = speed, Period = cooldown, RequiresChannel = requiresChannel ?? string.Empty, Material = MaterialType.Rubber });
        }

        public static MechanismDef Launcher(this SphericalLevelDef l, float cx, float cy, float angleDeg, float speed, float cooldown = 0.6f, string requiresChannel = "")
        {
            float a = angleDeg * (float)Math.PI / 180f;
            return l.Mech(new MechanismDef { Kind = MechanismKind.Launcher, X = cx, Y = cy, Width = 56f, Height = 30f, MoveX = (float)Math.Cos(a), MoveY = (float)Math.Sin(a), Speed = speed, Period = cooldown, RequiresChannel = requiresChannel ?? string.Empty, Material = MaterialType.Metal });
        }

        public static MechanismDef Piston(this SphericalLevelDef l, float cx, float cy, float w, float h, float moveX, float moveY, float speed, float period, float phase = 0f, bool auto = true, string requiresChannel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Piston, X = cx, Y = cy, Width = w, Height = h, MoveX = moveX, MoveY = moveY, Speed = speed, Period = period, Phase = phase, Auto = auto, RequiresChannel = requiresChannel ?? string.Empty, Material = MaterialType.Metal });
        }

        public static MechanismDef Fan(this SphericalLevelDef l, float cx, float cy, float w, float h, float forceX, float forceY, float strength = 1f, string requiresChannel = "", bool auto = true)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Fan, X = cx, Y = cy, Width = w, Height = h, MoveX = forceX, MoveY = forceY, Strength = strength, Speed = 900f * strength, RequiresChannel = requiresChannel ?? string.Empty, Auto = auto, Material = MaterialType.Metal });
        }

        public static MechanismDef Magnet(this SphericalLevelDef l, float cx, float cy, float range, float strength, string requiresChannel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Magnet, X = cx, Y = cy, Range = range, Strength = strength, RequiresChannel = requiresChannel ?? string.Empty, Auto = true, Material = MaterialType.Magnetic });
        }

        public static MechanismDef Conveyor(this SphericalLevelDef l, float cx, float cy, float w, float h, float speed, float dir = 1f)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Conveyor, X = cx, Y = cy, Width = w, Height = h, Speed = speed, MoveX = dir, Material = MaterialType.Metal });
        }

        public static MechanismDef Pulley(this SphericalLevelDef l, float cx, float cy, float w, float h, float secondX, float secondY, float maxTravel = 120f, float speed = 70f)
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Pulley, X = cx, Y = cy, Width = w, Height = h, TargetId = 0, MoveX = secondX, MoveY = secondY, ParamA = maxTravel, Speed = speed, Material = MaterialType.Wood });
        }

        public static MechanismDef Gear(this SphericalLevelDef l, float cx, float cy, float radius, float speedDeg, float period, bool auto = true, string requiresChannel = "")
        {
            return l.Mech(new MechanismDef { Kind = MechanismKind.Gear, X = cx, Y = cy, Width = radius * 2f, Height = radius * 2f, Speed = speedDeg, Period = period, Auto = auto, RequiresChannel = requiresChannel ?? string.Empty, Material = MaterialType.Metal });
        }

        public static int Pickup(this SphericalLevelDef l, PickupKind kind, float x, float y)
        {
            int id = 1; foreach (PickupDef p in l.Pickups) if (p.Id >= id) id = p.Id + 1;
            l.Pickups.Add(new PickupDef { Id = id, Kind = kind, X = x, Y = y }); return id;
        }

        public static HazardDef Hazard(this SphericalLevelDef l, HazardDef def)
        {
            int id = 1; foreach (HazardDef h in l.Hazards) if (h.Id >= id) id = h.Id + 1;
            def.Id = id; l.Hazards.Add(def); return def;
        }

        public static HazardDef Spikes(this SphericalLevelDef l, float cx, float cy, float w, float h = 24f)
            => l.Hazard(new HazardDef { Kind = HazardKind.Spikes, X = cx, Y = cy, Width = w, Height = h });
        public static HazardDef Laser(this SphericalLevelDef l, float cx, float cy, float w, float h, float period = 3f, float phase = 0f, float activeRatio = 0.55f)
            => l.Hazard(new HazardDef { Kind = HazardKind.Laser, X = cx, Y = cy, Width = w, Height = h, Period = period, Phase = phase, ActiveRatio = activeRatio });
        public static HazardDef Crusher(this SphericalLevelDef l, float cx, float cy, float w, float h, float moveX, float moveY, float period, float phase = 0f)
            => l.Hazard(new HazardDef { Kind = HazardKind.Crusher, X = cx, Y = cy, Width = w, Height = h, MoveX = moveX, MoveY = moveY, Period = period, Phase = phase });
        public static HazardDef Saw(this SphericalLevelDef l, float cx, float cy, float radius, float speedDeg, float moveX = 0f, float moveY = 0f, float period = 4f, float phase = 0f)
            => l.Hazard(new HazardDef { Kind = HazardKind.Saw, X = cx, Y = cy, Width = radius * 2f, Height = radius * 2f, Radius = radius, Speed = speedDeg, MoveX = moveX, MoveY = moveY, Period = period, Phase = phase });
        public static HazardDef Electric(this SphericalLevelDef l, float cx, float cy, float w, float h, float period = 3f, float phase = 0f, float activeRatio = 0.5f)
            => l.Hazard(new HazardDef { Kind = HazardKind.ElectricZone, X = cx, Y = cy, Width = w, Height = h, Period = period, Phase = phase, ActiveRatio = activeRatio });
        public static HazardDef Fire(this SphericalLevelDef l, float cx, float cy, float w, float h = 36f)
            => l.Hazard(new HazardDef { Kind = HazardKind.Fire, X = cx, Y = cy, Width = w, Height = h });
        public static HazardDef Water(this SphericalLevelDef l, float cx, float cy, float w, float h = 90f)
            => l.Hazard(new HazardDef { Kind = HazardKind.DeepWater, X = cx, Y = cy, Width = w, Height = h });
        public static HazardDef Falling(this SphericalLevelDef l, float cx, float cy, float w, float h, float period = 3.5f, float phase = 0f, float drop = 240f)
            => l.Hazard(new HazardDef { Kind = HazardKind.FallingBlock, X = cx, Y = cy, Width = w, Height = h, Period = period, Phase = phase, MoveY = drop });
        public static HazardDef CrushZone(this SphericalLevelDef l, float cx, float cy, float w, float h, float period = 4f, float phase = 0f, float activeRatio = 0.4f)
            => l.Hazard(new HazardDef { Kind = HazardKind.CrushZone, X = cx, Y = cy, Width = w, Height = h, Period = period, Phase = phase, ActiveRatio = activeRatio });

        public static GravityZoneDef Gravity(this SphericalLevelDef l, float cx, float cy, float w, float h, GravityZoneMode mode, float strength = 1f, int priority = 0, float customX = 0f, float customY = 0f)
        {
            GravityZoneDef z = new GravityZoneDef { X = cx - w * 0.5f, Y = cy - h * 0.5f, Width = w, Height = h, Mode = mode, Strength = strength, Priority = priority, CustomX = customX, CustomY = customY };
            l.GravityZones.Add(z); return z;
        }

        public static PlatformDef EnergyBarrier(this SphericalLevelDef l, float cx, float cy, float w, float h)
        {
            PlatformDef d = new PlatformDef { X = cx, Y = cy, Width = w, Height = h, Material = MaterialType.Crystal, Tag = "energy_barrier" };
            l.Platforms.Add(d); return d;
        }

        public static PlatformDef BreakableBox(this SphericalLevelDef l, float cx, float cy, float w, float h, MaterialType mat = MaterialType.Crystal, string channel = "", bool meltable = false)
        {
            PlatformDef d = new PlatformDef { X = cx, Y = cy, Width = w, Height = h, Material = mat, Breakable = true, Meltable = meltable, Channel = channel ?? string.Empty, HasBreakOutput = !string.IsNullOrEmpty(channel), Tag = meltable ? "ice" : "breakable" };
            l.Platforms.Add(d); return d;
        }

        public static CheckpointDef Checkpoint(this SphericalLevelDef l, float x, float y)
        {
            int id = 1; foreach (CheckpointDef c in l.Checkpoints) if (c.Id >= id) id = c.Id + 1;
            CheckpointDef cp = new CheckpointDef { Id = id, X = x, Y = y }; l.Checkpoints.Add(cp); return cp;
        }

        public static SecretDef Secret(this SphericalLevelDef l, float cx, float cy, float w, float h, string name = "Secret Chamber")
        {
            int id = 1; foreach (SecretDef s in l.Secrets) if (s.Id >= id) id = s.Id + 1;
            SecretDef sec = new SecretDef { Id = id, Name = name, X = cx - w * 0.5f, Y = cy - h * 0.5f, Width = w, Height = h }; l.Secrets.Add(sec); return sec;
        }

        public static SphericalLevelDef Wire(this SphericalLevelDef l, string from, string to)
        {
            l.Wires.Add(new WireDef { FromChannel = from, ToChannel = to }); return l;
        }

        public static RopeDef Rope(this SphericalLevelDef l, int idA, int idB, float maxLength, bool anchorA = false, float ax = 0f, float ay = 0f)
        {
            RopeDef r = new RopeDef { IdA = idA, IdB = idB, MaxLength = maxLength, HasAnchorA = anchorA, AnchorAX = ax, AnchorAY = ay };
            l.Ropes.Add(r); return r;
        }
    }
}
