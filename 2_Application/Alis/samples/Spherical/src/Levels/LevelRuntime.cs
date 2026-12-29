// --------------------------------------------------------------------------
//  File:LevelRuntime.cs
//  Alis: SPHERICAL - runtime level state, signals and level loading/validation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    public sealed class RuntimePlatform
    {
        public PlatformDef Def;
        public PhysicsBody Body;
        public bool Broken;
        public bool Melted;
    }

    public sealed class RuntimeObject
    {
        public DynamicObjectDef Def;
        public PhysicsBody Body;
        public bool Destroyed;
    }

    public sealed class RuntimeMechanism
    {
        public MechanismDef Def;
        public PhysicsBody Body;
        public PhysicsBody BodyB;
        public float BaseX, BaseY, BaseX2, BaseY2;
        public float Progress;
        public float Offset;
        public float Angle;
        public float GearAngle;
        public float AngularSpeed;
        public float Timer;
        public float Cooldown;
        public float Pulse;
        public float OpenAmount;
        public bool On;
        public bool Powered;
        public bool Broken;
        public bool Visible = true;
        public bool OutputPulse;
        public float OutputTimer;
        public float X, Y; // live centre for non-body mechanisms (levers, gears, fans, magnets, sensors)
        public float PreviousX, PreviousY;
    }

    public sealed class RuntimePickup
    {
        public PickupDef Def;
        public bool Collected;
    }

    public sealed class RuntimeHazard
    {
        public HazardDef Def;
        public PhysicsBody Body;
        public float BaseX, BaseY;
        public float X, Y;
        public float Angle;
        public bool Active = true;
        public bool Triggered;
    }

    public sealed class RuntimeCheckpoint
    {
        public CheckpointDef Def;
        public bool Reached;
    }

    public sealed class RuntimeSecret
    {
        public SecretDef Def;
        public bool Found;
    }

    public sealed class LevelRuntime
    {
        public SphericalLevelDef Data;
        public PhysicsWorld Physics = new PhysicsWorld();
        public SphereController Player;
        public List<RuntimePlatform> Platforms = new List<RuntimePlatform>();
        public List<RuntimeObject> Objects = new List<RuntimeObject>();
        public List<RuntimeMechanism> Mechanisms = new List<RuntimeMechanism>();
        public List<RuntimePickup> Pickups = new List<RuntimePickup>();
        public List<RuntimeHazard> Hazards = new List<RuntimeHazard>();
        public List<RuntimeCheckpoint> Checkpoints = new List<RuntimeCheckpoint>();
        public List<RuntimeSecret> Secrets = new List<RuntimeSecret>();
        public Dictionary<string, bool> Signals = new Dictionary<string, bool>(StringComparer.Ordinal);
        public Dictionary<string, bool> ExternalSignals = new Dictionary<string, bool>(StringComparer.Ordinal);
        public List<SphericalEvent> Events = new List<SphericalEvent>();
        public List<PhysicsBody> EnergyBarriers = new List<PhysicsBody>();
        public int CurrentSphereIndex;
        public float Elapsed;
        public float SinceRestart;
        public float RespawnX, RespawnY;
        public int OrbsCollected, KeysCollected, GoldenCollected, SecretsFound;
        public int Failures, Deaths;
        public bool Completed;
        public float PreStepX, PreStepY;
        public RuntimeHazard HitHazard;
        public string LastMessage = string.Empty;
        public float MessageTimer;
        public int MechanismActivations;
        public bool ReachedGoalBlockedByKeys;

        public SphereType? ForcedSphere;
        public List<SphereType> AllowedSpheresOverride;
        public IReadOnlyList<SphereType> AllowedSpheres => AllowedSpheresOverride ?? (IReadOnlyList<SphereType>)Data.AllowedSpheres;
        public SphereType CurrentSphere => AllowedSpheres.Count > 0 ? AllowedSpheres[Math.Max(0, Math.Min(AllowedSpheres.Count - 1, CurrentSphereIndex))] : Data.StartSphere;

        public void Emit(SphericalEventType type, float x, float y, float value = 0f, string text = "")
        {
            Events.Add(new SphericalEvent { Type = type, X = x, Y = y, Value = value, Text = text ?? string.Empty });
        }

        public void SetMessage(string text, float seconds = 2.6f)
        {
            LastMessage = text ?? string.Empty; MessageTimer = seconds;
        }

        public void CycleSphere()
        {
            if (AllowedSpheres.Count <= 1) return;
            CurrentSphereIndex = (CurrentSphereIndex + 1) % AllowedSpheres.Count;
            Player.SetType(CurrentSphere);
            Emit(SphericalEventType.Mechanism, Player.Body.X, Player.Body.Y, 0f, "Sphere: " + Player.Def.Name);
        }

        public void RespawnPlayer()
        {
            Player.Reset(RespawnX, RespawnY, 0f, 0f);
            foreach (PhysicsBody b in EnergyBarriers) b.IgnoreBody = null;
        }

        public IEnumerable<RuntimeObject> ActiveObjects
        {
            get
            {
                for (int i = 0; i < Objects.Count; i++) if (!Objects[i].Destroyed && Objects[i].Body != null && Objects[i].Body.Enabled) yield return Objects[i];
            }
        }
    }

    public static class LevelValidator
    {
        public static bool Validate(SphericalLevelDef level, out string error)
        {
            error = string.Empty;
            if (level == null) { error = "Level is null."; return false; }
            if (string.IsNullOrWhiteSpace(level.Id)) { error = "Level id is empty."; return false; }
            if (level.Width < 320f || level.Height < 240f || level.Width > 12000f || level.Height > 6000f) { error = "Level bounds are unrealistic."; return false; }
            if (level.AllowedSpheres == null || level.AllowedSpheres.Count == 0) { error = "Level has no allowed spheres."; return false; }
            if (level.StartX < 0 || level.StartY < 0 || level.StartX > level.Width || level.StartY > level.Height) { error = "Start is outside the level."; return false; }
            if (level.GoalX < 0 || level.GoalY < 0 || level.GoalX > level.Width || level.GoalY > level.Height) { error = "Goal is outside the level."; return false; }
            if (level.GoalRequiredKeys > level.TotalKeys) { error = "Goal requires more keys than the level contains."; return false; }
            if (level.Platforms.Count == 0) { error = "Level has no solid geometry."; return false; }
            HashSet<int> objectIds = new HashSet<int>();
            for (int i = 0; i < level.Objects.Count; i++)
            {
                DynamicObjectDef o = level.Objects[i];
                if (o.Id <= 0 || !objectIds.Add(o.Id)) { error = "Duplicate or invalid object id " + o.Id + "."; return false; }
                if (o.Width <= 0f || o.Height <= 0f) { error = "Object " + o.Id + " has invalid size."; return false; }
            }
            for (int i = 0; i < level.Mechanisms.Count; i++)
            {
                MechanismDef m = level.Mechanisms[i];
                if (m.Width < 0f || m.Height < 0f) { error = "Mechanism " + m.Id + " has negative dimensions."; return false; }
                if (m.Kind == MechanismKind.Door && (m.Width <= 0f || m.Height <= 0f)) { error = "Door " + m.Id + " has no size."; return false; }
            }
            for (int i = 0; i < level.Hazards.Count; i++)
            {
                HazardDef h = level.Hazards[i];
                if (h.Width <= 0f || h.Height <= 0f) { error = "Hazard " + h.Id + " has invalid size."; return false; }
            }
            for (int i = 0; i < level.Ropes.Count; i++)
            {
                RopeDef r = level.Ropes[i];
                if (r.MaxLength <= 4f) { error = "Rope " + i + " is too short."; return false; }
                if (r.IdA >= 0 && !objectIds.Contains(r.IdA)) { error = "Rope references missing object " + r.IdA + "."; return false; }
                if (r.IdB >= 0 && !objectIds.Contains(r.IdB)) { error = "Rope references missing object " + r.IdB + "."; return false; }
            }
            HashSet<string> channels = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < level.Mechanisms.Count; i++)
            {
                MechanismDef m = level.Mechanisms[i];
                if (!string.IsNullOrEmpty(m.Channel)) channels.Add(m.Channel);
            }
            for (int i = 0; i < level.Wires.Count; i++)
            {
                if (string.IsNullOrEmpty(level.Wires[i].FromChannel) || string.IsNullOrEmpty(level.Wires[i].ToChannel)) { error = "Wire " + i + " has an empty channel."; return false; }
            }
            return true;
        }
    }

    public static class LevelLoader
    {
        public static LevelRuntime Load(SphericalLevelDef def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            LevelRuntime rt = new LevelRuntime { Data = def, RespawnX = def.StartX, RespawnY = def.StartY };
            PhysicsWorld w = new PhysicsWorld { GravityX = def.GravityX, GravityY = def.GravityY, SubSteps = 2 };
            rt.Physics = w;
            // Static geometry.
            for (int i = 0; i < def.Platforms.Count; i++)
            {
                PlatformDef p = def.Platforms[i];
                PhysicsBody b = w.AddBox(p.X, p.Y, p.Width * 0.5f, p.Height * 0.5f, p.Material, false, p.Rotation);
                b.Tag = p.Tag ?? string.Empty;
                b.CanBeBroken = p.Breakable;
                b.UserData = p;
                if (b.Tag == "energy_barrier") rt.EnergyBarriers.Add(b);
                rt.Platforms.Add(new RuntimePlatform { Def = p, Body = b });
            }
            // Gravity zones.
            for (int i = 0; i < def.GravityZones.Count; i++)
            {
                GravityZoneDef g = def.GravityZones[i];
                w.AddGravityZone(g.X, g.Y, g.Width, g.Height, g.Mode, g.CustomX, g.CustomY, g.Strength, g.Priority);
            }
            // Mechanisms first (some bodies are referenced by objects later/ropes).
            Dictionary<int, PhysicsBody> objectBodies = new Dictionary<int, PhysicsBody>();
            for (int i = 0; i < def.Mechanisms.Count; i++)
            {
                MechanismDef m = def.Mechanisms[i];
                RuntimeMechanism rm = new RuntimeMechanism { Def = m, BaseX = m.X, BaseY = m.Y, X = m.X, Y = m.Y, BaseX2 = m.MoveX, BaseY2 = m.MoveY, On = m.StartOn };
                switch (m.Kind)
                {
                    case MechanismKind.Door:
                        rm.Body = w.AddBox(m.X, m.Y, m.Width * 0.5f, m.Height * 0.5f, m.Material, false, m.Rotation);
                        rm.Body.Tag = "door"; rm.Body.UserData = rm;
                        break;
                    case MechanismKind.MovingPlatform:
                    case MechanismKind.HydraulicPlatform:
                    case MechanismKind.RetractablePlatform:
                    case MechanismKind.Piston:
                        rm.Body = w.AddBox(m.X, m.Y, m.Width * 0.5f, m.Height * 0.5f, m.Material, false, m.Rotation);
                        rm.Body.IsStatic = false; rm.Body.IsKinematic = true; rm.Body.InvMass = 0f; rm.Body.Tag = "platform"; rm.Body.UserData = rm;
                        break;
                    case MechanismKind.RotatingPlatform:
                    case MechanismKind.Seesaw:
                        rm.Body = w.AddBox(m.X, m.Y, m.Width * 0.5f, m.Height * 0.5f, m.Material, false, m.Rotation);
                        rm.Body.IsStatic = false; rm.Body.IsKinematic = true; rm.Body.InvMass = 0f; rm.Body.Tag = "platform"; rm.Body.UserData = rm;
                        break;
                    case MechanismKind.DisappearingPlatform:
                        rm.Body = w.AddBox(m.X, m.Y, m.Width * 0.5f, m.Height * 0.5f, m.Material, false, m.Rotation);
                        rm.Body.IsStatic = false; rm.Body.IsKinematic = true; rm.Body.InvMass = 0f; rm.Body.Tag = "disappearing"; rm.Body.UserData = rm;
                        break;
                    case MechanismKind.BreakablePlatform:
                        rm.Body = w.AddBox(m.X, m.Y, m.Width * 0.5f, m.Height * 0.5f, m.Material, false, 0f);
                        rm.Body.CanBeBroken = true; rm.Body.Tag = "breakable_mech"; rm.Body.UserData = rm;
                        break;
                    case MechanismKind.Pulley:
                        rm.Body = w.AddBox(m.X, m.Y, m.Width * 0.5f, m.Height * 0.5f, m.Material, false, 0f);
                        rm.Body.IsStatic = false; rm.Body.IsKinematic = true; rm.Body.InvMass = 0f; rm.Body.Tag = "pulley_a"; rm.Body.UserData = rm;
                        rm.BodyB = w.AddBox(m.MoveX, m.MoveY, m.Width * 0.5f, m.Height * 0.5f, m.Material, false, 0f);
                        rm.BodyB.IsStatic = false; rm.BodyB.IsKinematic = true; rm.BodyB.InvMass = 0f; rm.BodyB.Tag = "pulley_b"; rm.BodyB.UserData = rm;
                        rm.BaseX2 = m.MoveX; rm.BaseY2 = m.MoveY;
                        break;
                }
                rt.Mechanisms.Add(rm);
            }
            // Dynamic objects.
            for (int i = 0; i < def.Objects.Count; i++)
            {
                DynamicObjectDef o = def.Objects[i];
                PhysicsBody b;
                if (o.Kind == DynamicObjectKind.Barrel || o.Kind == DynamicObjectKind.Boulder || o.Kind == DynamicObjectKind.SecondarySphere)
                {
                    float radius = Math.Min(o.Width, o.Height) * 0.5f;
                    b = w.AddCircle(o.X, o.Y, radius, o.Material, true);
                    b.Mass = (o.Kind == DynamicObjectKind.Boulder ? 2.8f : o.Kind == DynamicObjectKind.Barrel ? 1.4f : 0.9f) * o.MassScale;
                    b.SetMass(b.Mass);
                    b.RollingScale = o.Kind == DynamicObjectKind.SecondarySphere ? 0.8f : 1.2f;
                }
                else
                {
                    b = w.AddBox(o.X, o.Y, o.Width * 0.5f, o.Height * 0.5f, o.Material, true, 0f);
                    float baseMass = o.Kind == DynamicObjectKind.Weight ? 5.4f : o.Kind == DynamicObjectKind.MetalBox ? 2.4f : o.Kind == DynamicObjectKind.FrozenBlock ? 1.6f : 1.5f;
                    b.Mass = baseMass * o.MassScale; b.SetMass(b.Mass);
                }
                b.Magnetic = o.Magnetic || o.Material == MaterialType.Metal || o.Material == MaterialType.Magnetic;
                b.Tag = "object_" + o.Id; b.UserData = o;
                RuntimeObject ro = new RuntimeObject { Def = o, Body = b };
                rt.Objects.Add(ro); objectBodies[o.Id] = b;
            }
            // Ropes.
            for (int i = 0; i < def.Ropes.Count; i++)
            {
                RopeDef r = def.Ropes[i];
                objectBodies.TryGetValue(r.IdA, out PhysicsBody a);
                objectBodies.TryGetValue(r.IdB, out PhysicsBody b);
                w.AddRope(a, b, r.MaxLength, r.HasAnchorA, r.AnchorAX, r.AnchorAY, r.HasAnchorB, r.AnchorBX, r.AnchorBY);
            }
            // Pickups, checkpoints, secrets.
            for (int i = 0; i < def.Pickups.Count; i++) rt.Pickups.Add(new RuntimePickup { Def = def.Pickups[i] });
            for (int i = 0; i < def.Checkpoints.Count; i++) rt.Checkpoints.Add(new RuntimeCheckpoint { Def = def.Checkpoints[i] });
            for (int i = 0; i < def.Secrets.Count; i++) rt.Secrets.Add(new RuntimeSecret { Def = def.Secrets[i] });
            // Player.
            SphereType startType = def.StartSphere;
            SphereDef sdef = SphereCatalog.Get(startType);
            PhysicsBody player = w.AddCircle(def.StartX, def.StartY, sdef.Radius, MaterialType.Metal, false, true);
            rt.Player = new SphereController(player, startType);
            rt.Player.Reset(def.StartX, def.StartY);
            rt.CurrentSphereIndex = Math.Max(0, def.AllowedSpheres.IndexOf(startType));
            // Hazards (kinematic bodies for moving blocks/crushers).
            for (int i = 0; i < def.Hazards.Count; i++)
            {
                HazardDef h = def.Hazards[i];
                RuntimeHazard rh = new RuntimeHazard { Def = h, BaseX = h.X, BaseY = h.Y, X = h.X, Y = h.Y };
                if (h.Kind == HazardKind.Crusher || h.Kind == HazardKind.FallingBlock)
                {
                    PhysicsBody hb = w.AddBox(h.X, h.Y, h.Width * 0.5f, h.Height * 0.5f, MaterialType.Metal, false, h.Rotation);
                    hb.IsStatic = false; hb.IsKinematic = true; hb.InvMass = 0f; hb.Tag = "hazard_block"; hb.UserData = rh;
                    rh.Body = hb;
                }
                rt.Hazards.Add(rh);
            }
            // Initial mechanism positions & output.
            MechanismSystem.Update(0.0001f, rt);
            rt.Events.Clear();
            return rt;
        }
    }
}
