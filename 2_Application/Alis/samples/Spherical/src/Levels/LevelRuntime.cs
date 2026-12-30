// --------------------------------------------------------------------------
//  File:LevelRuntime.cs
//  Alis: SPHERICAL - runtime level state, signals and level loading/validation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The runtime platform class
    /// </summary>
    public sealed class RuntimePlatform
    {
        /// <summary>
        /// The def
        /// </summary>
        public PlatformDef Def;
        /// <summary>
        /// The body
        /// </summary>
        public PhysicsBody Body;
        /// <summary>
        /// The broken
        /// </summary>
        public bool Broken;
        /// <summary>
        /// The melted
        /// </summary>
        public bool Melted;
    }

    /// <summary>
    /// The runtime object class
    /// </summary>
    public sealed class RuntimeObject
    {
        /// <summary>
        /// The def
        /// </summary>
        public DynamicObjectDef Def;
        /// <summary>
        /// The body
        /// </summary>
        public PhysicsBody Body;
        /// <summary>
        /// The destroyed
        /// </summary>
        public bool Destroyed;
    }

    /// <summary>
    /// The runtime mechanism class
    /// </summary>
    public sealed class RuntimeMechanism
    {
        /// <summary>
        /// The def
        /// </summary>
        public MechanismDef Def;
        /// <summary>
        /// The body
        /// </summary>
        public PhysicsBody Body;
        /// <summary>
        /// The body
        /// </summary>
        public PhysicsBody BodyB;
        /// <summary>
        /// The base
        /// </summary>
        public float BaseX, BaseY, BaseX2, BaseY2;
        /// <summary>
        /// The progress
        /// </summary>
        public float Progress;
        /// <summary>
        /// The offset
        /// </summary>
        public float Offset;
        /// <summary>
        /// The angle
        /// </summary>
        public float Angle;
        /// <summary>
        /// The gear angle
        /// </summary>
        public float GearAngle;
        /// <summary>
        /// The angular speed
        /// </summary>
        public float AngularSpeed;
        /// <summary>
        /// The timer
        /// </summary>
        public float Timer;
        /// <summary>
        /// The cooldown
        /// </summary>
        public float Cooldown;
        /// <summary>
        /// The pulse
        /// </summary>
        public float Pulse;
        /// <summary>
        /// The open amount
        /// </summary>
        public float OpenAmount;
        /// <summary>
        /// The on
        /// </summary>
        public bool On;
        /// <summary>
        /// The powered
        /// </summary>
        public bool Powered;
        /// <summary>
        /// The broken
        /// </summary>
        public bool Broken;
        /// <summary>
        /// The visible
        /// </summary>
        public bool Visible = true;
        /// <summary>
        /// The output pulse
        /// </summary>
        public bool OutputPulse;
        /// <summary>
        /// The output timer
        /// </summary>
        public float OutputTimer;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y; // live centre for non-body mechanisms (levers, gears, fans, magnets, sensors)
        /// <summary>
        /// The previous
        /// </summary>
        public float PreviousX, PreviousY;
    }

    /// <summary>
    /// The runtime pickup class
    /// </summary>
    public sealed class RuntimePickup
    {
        /// <summary>
        /// The def
        /// </summary>
        public PickupDef Def;
        /// <summary>
        /// The collected
        /// </summary>
        public bool Collected;
    }

    /// <summary>
    /// The runtime hazard class
    /// </summary>
    public sealed class RuntimeHazard
    {
        /// <summary>
        /// The def
        /// </summary>
        public HazardDef Def;
        /// <summary>
        /// The body
        /// </summary>
        public PhysicsBody Body;
        /// <summary>
        /// The base
        /// </summary>
        public float BaseX, BaseY;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The angle
        /// </summary>
        public float Angle;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active = true;
        /// <summary>
        /// The triggered
        /// </summary>
        public bool Triggered;
    }

    /// <summary>
    /// The runtime checkpoint class
    /// </summary>
    public sealed class RuntimeCheckpoint
    {
        /// <summary>
        /// The def
        /// </summary>
        public CheckpointDef Def;
        /// <summary>
        /// The reached
        /// </summary>
        public bool Reached;
    }

    /// <summary>
    /// The runtime secret class
    /// </summary>
    public sealed class RuntimeSecret
    {
        /// <summary>
        /// The def
        /// </summary>
        public SecretDef Def;
        /// <summary>
        /// The found
        /// </summary>
        public bool Found;
    }

    /// <summary>
    /// The level runtime class
    /// </summary>
    public sealed class LevelRuntime
    {
        /// <summary>
        /// The data
        /// </summary>
        public SphericalLevelDef Data;
        /// <summary>
        /// The physics world
        /// </summary>
        public PhysicsWorld Physics = new PhysicsWorld();
        /// <summary>
        /// The player
        /// </summary>
        public SphereController Player;
        /// <summary>
        /// The runtime platform
        /// </summary>
        public List<RuntimePlatform> Platforms = new List<RuntimePlatform>();
        /// <summary>
        /// The runtime object
        /// </summary>
        public List<RuntimeObject> Objects = new List<RuntimeObject>();
        /// <summary>
        /// The runtime mechanism
        /// </summary>
        public List<RuntimeMechanism> Mechanisms = new List<RuntimeMechanism>();
        /// <summary>
        /// The runtime pickup
        /// </summary>
        public List<RuntimePickup> Pickups = new List<RuntimePickup>();
        /// <summary>
        /// The runtime hazard
        /// </summary>
        public List<RuntimeHazard> Hazards = new List<RuntimeHazard>();
        /// <summary>
        /// The runtime checkpoint
        /// </summary>
        public List<RuntimeCheckpoint> Checkpoints = new List<RuntimeCheckpoint>();
        /// <summary>
        /// The runtime secret
        /// </summary>
        public List<RuntimeSecret> Secrets = new List<RuntimeSecret>();
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, bool> Signals = new Dictionary<string, bool>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, bool> ExternalSignals = new Dictionary<string, bool>(StringComparer.Ordinal);
        /// <summary>
        /// The spherical event
        /// </summary>
        public List<SphericalEvent> Events = new List<SphericalEvent>();
        /// <summary>
        /// The physics body
        /// </summary>
        public List<PhysicsBody> EnergyBarriers = new List<PhysicsBody>();
        /// <summary>
        /// The current sphere index
        /// </summary>
        public int CurrentSphereIndex;
        /// <summary>
        /// The elapsed
        /// </summary>
        public float Elapsed;
        /// <summary>
        /// The since restart
        /// </summary>
        public float SinceRestart;
        /// <summary>
        /// The respawn
        /// </summary>
        public float RespawnX, RespawnY;
        /// <summary>
        /// The secrets found
        /// </summary>
        public int OrbsCollected, KeysCollected, GoldenCollected, SecretsFound;
        /// <summary>
        /// The deaths
        /// </summary>
        public int Failures, Deaths;
        /// <summary>
        /// The completed
        /// </summary>
        public bool Completed;
        /// <summary>
        /// The pre step
        /// </summary>
        public float PreStepX, PreStepY;
        /// <summary>
        /// The hit hazard
        /// </summary>
        public RuntimeHazard HitHazard;
        /// <summary>
        /// The empty
        /// </summary>
        public string LastMessage = string.Empty;
        /// <summary>
        /// The message timer
        /// </summary>
        public float MessageTimer;
        /// <summary>
        /// The mechanism activations
        /// </summary>
        public int MechanismActivations;
        /// <summary>
        /// The reached goal blocked by keys
        /// </summary>
        public bool ReachedGoalBlockedByKeys;

        /// <summary>
        /// The forced sphere
        /// </summary>
        public SphereType? ForcedSphere;
        /// <summary>
        /// The allowed spheres override
        /// </summary>
        public List<SphereType> AllowedSpheresOverride;
        /// <summary>
        /// Gets the value of the allowed spheres
        /// </summary>
        public IReadOnlyList<SphereType> AllowedSpheres => AllowedSpheresOverride ?? (IReadOnlyList<SphereType>)Data.AllowedSpheres;
        /// <summary>
        /// Gets the value of the current sphere
        /// </summary>
        public SphereType CurrentSphere => AllowedSpheres.Count > 0 ? AllowedSpheres[Math.Max(0, Math.Min(AllowedSpheres.Count - 1, CurrentSphereIndex))] : Data.StartSphere;

        /// <summary>
        /// Emits the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="value">The value</param>
        /// <param name="text">The text</param>
        public void Emit(SphericalEventType type, float x, float y, float value = 0f, string text = "")
        {
            Events.Add(new SphericalEvent { Type = type, X = x, Y = y, Value = value, Text = text ?? string.Empty });
        }

        /// <summary>
        /// Sets the message using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="seconds">The seconds</param>
        public void SetMessage(string text, float seconds = 2.6f)
        {
            LastMessage = text ?? string.Empty; MessageTimer = seconds;
        }

        /// <summary>
        /// Cycles the sphere
        /// </summary>
        public void CycleSphere()
        {
            if (AllowedSpheres.Count <= 1) return;
            CurrentSphereIndex = (CurrentSphereIndex + 1) % AllowedSpheres.Count;
            Player.SetType(CurrentSphere);
            Emit(SphericalEventType.Mechanism, Player.Body.X, Player.Body.Y, 0f, "Sphere: " + Player.Def.Name);
        }

        /// <summary>
        /// Respawns the player
        /// </summary>
        public void RespawnPlayer()
        {
            Player.Reset(RespawnX, RespawnY, 0f, 0f);
            foreach (PhysicsBody b in EnergyBarriers) b.IgnoreBody = null;
        }

        /// <summary>
        /// Gets the value of the active objects
        /// </summary>
        public IEnumerable<RuntimeObject> ActiveObjects
        {
            get
            {
                for (int i = 0; i < Objects.Count; i++) if (!Objects[i].Destroyed && Objects[i].Body != null && Objects[i].Body.Enabled) yield return Objects[i];
            }
        }
    }

    /// <summary>
    /// The level validator class
    /// </summary>
    public static class LevelValidator
    {
        /// <summary>
        /// Validates the level
        /// </summary>
        /// <param name="level">The level</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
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

    /// <summary>
    /// The level loader class
    /// </summary>
    public static class LevelLoader
    {
        /// <summary>
        /// Loads the def
        /// </summary>
        /// <param name="def">The def</param>
        /// <exception cref="ArgumentNullException"></exception>
        /// <returns>The rt</returns>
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
