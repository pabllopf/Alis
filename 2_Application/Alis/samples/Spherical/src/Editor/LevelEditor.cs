// --------------------------------------------------------------------------
//  File:LevelEditor.cs
//  Alis: SPHERICAL - 2D level editor model: placement, selection, move, rotate, scale, duplicate, erase, layers, properties, save/load and validation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The editor tool enum
    /// </summary>
    public enum EditorTool
    {
        /// <summary>
        /// The select editor tool
        /// </summary>
        Select, /// <summary>
/// The platform editor tool
/// </summary>
Platform, /// <summary>
/// The ramp editor tool
/// </summary>
Ramp, /// <summary>
/// The crate editor tool
/// </summary>
Crate, /// <summary>
/// The barrel editor tool
/// </summary>
Barrel, /// <summary>
/// The weight editor tool
/// </summary>
Weight, /// <summary>
/// The metal box editor tool
/// </summary>
MetalBox, /// <summary>
/// The frozen block editor tool
/// </summary>
FrozenBlock, /// <summary>
/// The boulder editor tool
/// </summary>
Boulder, /// <summary>
/// The secondary sphere editor tool
/// </summary>
SecondarySphere,
        /// <summary>
        /// The pressure plate editor tool
        /// </summary>
        PressurePlate, /// <summary>
/// The lever editor tool
/// </summary>
Lever, /// <summary>
/// The door editor tool
/// </summary>
Door, /// <summary>
/// The moving platform editor tool
/// </summary>
MovingPlatform, /// <summary>
/// The hydraulic editor tool
/// </summary>
Hydraulic, /// <summary>
/// The spring editor tool
/// </summary>
Spring, /// <summary>
/// The fan editor tool
/// </summary>
Fan, /// <summary>
/// The magnet editor tool
/// </summary>
Magnet, /// <summary>
/// The gear editor tool
/// </summary>
Gear, /// <summary>
/// The conveyor editor tool
/// </summary>
Conveyor, /// <summary>
/// The pulley editor tool
/// </summary>
Pulley,
        /// <summary>
        /// The spikes editor tool
        /// </summary>
        Spikes, /// <summary>
/// The saw editor tool
/// </summary>
Saw, /// <summary>
/// The laser editor tool
/// </summary>
Laser, /// <summary>
/// The crusher editor tool
/// </summary>
Crusher, /// <summary>
/// The electric zone editor tool
/// </summary>
ElectricZone, /// <summary>
/// The water editor tool
/// </summary>
Water, /// <summary>
/// The gravity zone editor tool
/// </summary>
GravityZone, /// <summary>
/// The orb editor tool
/// </summary>
Orb, /// <summary>
/// The hidden key editor tool
/// </summary>
HiddenKey, /// <summary>
/// The golden sphere editor tool
/// </summary>
GoldenSphere, /// <summary>
/// The checkpoint editor tool
/// </summary>
Checkpoint, /// <summary>
/// The secret editor tool
/// </summary>
Secret, /// <summary>
/// The erase editor tool
/// </summary>
Erase
    }

    /// <summary>
    /// The editor layer enum
    /// </summary>
    public enum EditorLayer { /// <summary>
/// The all editor layer
/// </summary>
All, /// <summary>
/// The geometry editor layer
/// </summary>
Geometry, /// <summary>
/// The objects editor layer
/// </summary>
Objects, /// <summary>
/// The mechanisms editor layer
/// </summary>
Mechanisms, /// <summary>
/// The hazards editor layer
/// </summary>
Hazards, /// <summary>
/// The collectibles editor layer
/// </summary>
Collectibles }

    /// <summary>
    /// The level editor class
    /// </summary>
    public sealed class LevelEditor
    {
        /// <summary>
        /// The level
        /// </summary>
        public SphericalLevelDef Level;
        /// <summary>
        /// The select
        /// </summary>
        public EditorTool Tool = EditorTool.Select;
        /// <summary>
        /// The all
        /// </summary>
        public EditorLayer Layer = EditorLayer.All;
        /// <summary>
        /// The grid snap
        /// </summary>
        public bool GridSnap = true;
        /// <summary>
        /// The grid size
        /// </summary>
        public float GridSize = 32f;
        /// <summary>
        /// The zoom
        /// </summary>
        public float Zoom = 1f;
        /// <summary>
        /// The pan
        /// </summary>
        public float PanX, PanY;
        /// <summary>
        /// The stone
        /// </summary>
        public MaterialType Material = MaterialType.Stone;
        /// <summary>
        /// The wood
        /// </summary>
        public MaterialType ObjectMaterial = MaterialType.Wood;
        /// <summary>
        /// The normal
        /// </summary>
        public SphereType Sphere = SphereType.Normal;
        /// <summary>
        /// The default width
        /// </summary>
        public float DefaultWidth = 128f;
        /// <summary>
        /// The default height
        /// </summary>
        public float DefaultHeight = 18f;
        /// <summary>
        /// The rotation deg
        /// </summary>
        public float RotationDeg;
        /// <summary>
        /// The channel
        /// </summary>
        public string Channel = "gate";
        /// <summary>
        /// The target channel
        /// </summary>
        public string TargetChannel = "gate";
        /// <summary>
        /// The move
        /// </summary>
        public float MoveX = 120f, MoveY = 0f;
        /// <summary>
        /// The period
        /// </summary>
        public float Period = 4f;
        /// <summary>
        /// The strength
        /// </summary>
        public float Strength = 1f;
        /// <summary>
        /// The selected kind
        /// </summary>
        public int SelectedKind; // 0 none, 1 platform, 2 object, 3 mechanism, 4 hazard, 5 pickup
        /// <summary>
        /// The selected index
        /// </summary>
        public int SelectedIndex = -1;
        /// <summary>
        /// The status
        /// </summary>
        public string Status = "Select a tool and click the canvas.";
        /// <summary>
        /// The layer filter mask
        /// </summary>
        public int LayerFilterMask = 31;

        /// <summary>
        /// Initializes a new instance of the <see cref="LevelEditor"/> class
        /// </summary>
        public LevelEditor()
        {
            NewLevel();
        }

        /// <summary>
        /// News the level
        /// </summary>
        public void NewLevel()
        {
            Level = LevelBuild.New("custom_" + Guid.NewGuid().ToString("N").Substring(0, 8), "Custom Puzzle", 0, WorldTheme.GreenValley, 1400f, 800f, 45f, 32f, "Custom level built in the Spherical editor.");
            Level.IsCustom = true;
            Level.Platforms.Add(new PlatformDef { X = 700f, Y = 760f, Width = 1400f, Height = 80f, Material = MaterialType.Stone });
            Level.Platforms.Add(new PlatformDef { X = 10f, Y = 420f, Width = 20f, Height = 680f, Material = MaterialType.Stone });
            Level.Platforms.Add(new PlatformDef { X = 1390f, Y = 420f, Width = 20f, Height = 680f, Material = MaterialType.Stone });
            Level.Start(120f, 700f, SphereType.Normal, SphereType.Heavy, SphereType.Bouncy);
            Level.Goal(1240f, 700f);
            Level.Pickups.Add(new PickupDef { Id = 1, Kind = PickupKind.EnergyOrb, X = 600f, Y = 650f });
            SelectedKind = 0; SelectedIndex = -1;
            Status = "New blank level ready.";
        }

        /// <summary>
        /// Loads the def
        /// </summary>
        /// <param name="def">The def</param>
        public void Load(SphericalLevelDef def)
        {
            Level = LevelSerializer.Clone(def) ?? LevelCatalog.CreateSandbox();
            Level.IsCustom = true; Level.CampaignIndex = 0;
            SelectedKind = 0; SelectedIndex = -1;
            Status = "Loaded " + Level.Name + ".";
        }

        /// <summary>
        /// Snaps the v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The float</returns>
        public float Snap(float v) => GridSnap ? (float)Math.Round(v / Math.Max(4f, GridSize)) * Math.Max(4f, GridSize) : v;

        /// <summary>
        /// Clicks the world x
        /// </summary>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        /// <param name="erase">The erase</param>
        /// <returns>The bool</returns>
        public bool Click(float worldX, float worldY, bool erase = false)
        {
            float x = Snap(worldX), y = Snap(worldY);
            SelectedKind = 0; SelectedIndex = -1;
            switch (Tool)
            {
                case EditorTool.Select:
                    return SelectAt(worldX, worldY);
                case EditorTool.Platform:
                    Level.Platforms.Add(new PlatformDef { X = x, Y = y, Width = DefaultWidth, Height = DefaultHeight, Material = Material, Rotation = RotationDeg * (float)Math.PI / 180f }); Status = "Platform placed."; return true;
                case EditorTool.Ramp:
                    Level.Platforms.Add(new PlatformDef { X = x, Y = y, Width = Math.Max(120f, DefaultWidth), Height = 18f, Material = Material, Rotation = RotationDeg * (float)Math.PI / 180f, Tag = "ramp" }); Status = "Ramp placed."; return true;
                case EditorTool.Crate: AddObj(DynamicObjectKind.Crate, x, y, ObjectMaterial); return true;
                case EditorTool.Barrel: AddObj(DynamicObjectKind.Barrel, x, y, MaterialType.Metal); return true;
                case EditorTool.Weight: AddObj(DynamicObjectKind.Weight, x, y, MaterialType.Metal); return true;
                case EditorTool.MetalBox: AddObj(DynamicObjectKind.MetalBox, x, y, MaterialType.Metal); return true;
                case EditorTool.FrozenBlock: AddObj(DynamicObjectKind.FrozenBlock, x, y, MaterialType.Ice); return true;
                case EditorTool.Boulder: AddObj(DynamicObjectKind.Boulder, x, y, MaterialType.Stone); return true;
                case EditorTool.SecondarySphere: AddObj(DynamicObjectKind.SecondarySphere, x, y, MaterialType.Rubber); return true;
                case EditorTool.PressurePlate:
                    Level.Mech(new MechanismDef { Kind = MechanismKind.PressurePlate, X = x, Y = y, Width = 96f, Height = 14f, Channel = TargetChannel, MinWeight = 1.2f, Material = MaterialType.Metal }); Status = "Pressure plate placed."; return true;
                case EditorTool.Lever:
                    Level.Mech(new MechanismDef { Kind = MechanismKind.Lever, X = x, Y = y, Width = 40f, Height = 44f, Channel = Channel, Range = 78f, Material = MaterialType.Metal }); Status = "Lever placed."; return true;
                case EditorTool.Door:
                    Level.Mech(new MechanismDef { Kind = MechanismKind.Door, X = x, Y = y, Width = 28f, Height = 120f, RequiresChannel = TargetChannel, Material = MaterialType.Metal }); Status = "Door placed."; return true;
                case EditorTool.MovingPlatform:
                    Level.Mech(new MechanismDef { Kind = MechanismKind.MovingPlatform, X = x, Y = y, Width = DefaultWidth, Height = DefaultHeight, MoveX = MoveX, MoveY = MoveY, Period = Math.Max(0.5f, Period), Speed = 110f, Auto = true, Material = Material }); Status = "Moving platform placed."; return true;
                case EditorTool.Hydraulic:
                    Level.Mech(new MechanismDef { Kind = MechanismKind.HydraulicPlatform, X = x, Y = y, Width = DefaultWidth, Height = DefaultHeight, MoveX = MoveX, MoveY = MoveY, Speed = 100f, Auto = false, RequiresChannel = TargetChannel, Material = Material }); Status = "Hydraulic platform placed."; return true;
                case EditorTool.Spring:
                    Level.Mech(new MechanismDef { Kind = MechanismKind.Spring, X = x, Y = y, Width = 60f, Height = 16f, MoveX = 0f, MoveY = -1f, Speed = 620f, Period = 0.35f, Material = MaterialType.Rubber }); Status = "Spring placed."; return true;
                case EditorTool.Fan:
                    Level.Mech(new MechanismDef { Kind = MechanismKind.Fan, X = x, Y = y, Width = 140f, Height = 150f, MoveX = MoveX >= 0f ? 1f : -1f, MoveY = 0f, Strength = Strength, Speed = 900f * Strength, Auto = true, Material = MaterialType.Metal }); Status = "Fan placed."; return true;
                case EditorTool.Magnet:
                    Level.Mech(new MechanismDef { Kind = MechanismKind.Magnet, X = x, Y = y, Range = 200f, Strength = Strength, Auto = true, Material = MaterialType.Magnetic }); Status = "Magnet field placed."; return true;
                case EditorTool.Gear:
                    Level.Mech(new MechanismDef { Kind = MechanismKind.Gear, X = x, Y = y, Width = 84f, Height = 84f, Speed = 80f, Period = 4f, Auto = true, Channel = Channel, Material = MaterialType.Metal }); Status = "Gear placed."; return true;
                case EditorTool.Conveyor:
                    Level.Mech(new MechanismDef { Kind = MechanismKind.Conveyor, X = x, Y = y, Width = 180f, Height = 16f, Speed = 170f, MoveX = 1f, Material = MaterialType.Metal }); Status = "Conveyor placed."; return true;
                case EditorTool.Pulley:
                    Level.Mech(new MechanismDef { Kind = MechanismKind.Pulley, X = x, Y = y, Width = 130f, Height = 16f, MoveX = x + 240f, MoveY = y - 40f, ParamA = 90f, Speed = 72f, Material = MaterialType.Wood }); Status = "Pulley placed."; return true;
                case EditorTool.Spikes:
                    Level.Hazards.Add(new HazardDef { Id = NextHazardId(), Kind = HazardKind.Spikes, X = x, Y = y, Width = 64f, Height = 24f }); Status = "Spikes placed."; return true;
                case EditorTool.Saw:
                    Level.Hazards.Add(new HazardDef { Id = NextHazardId(), Kind = HazardKind.Saw, X = x, Y = y, Width = 56f, Height = 56f, Radius = 26f, Speed = 130f, MoveX = MoveX, MoveY = MoveY, Period = Math.Max(0.5f, Period) }); Status = "Saw placed."; return true;
                case EditorTool.Laser:
                    Level.Hazards.Add(new HazardDef { Id = NextHazardId(), Kind = HazardKind.Laser, X = x, Y = y, Width = 128f, Height = 12f, Period = 3f, ActiveRatio = 0.55f }); Status = "Laser placed."; return true;
                case EditorTool.Crusher:
                    Level.Hazards.Add(new HazardDef { Id = NextHazardId(), Kind = HazardKind.Crusher, X = x, Y = y, Width = 96f, Height = 64f, MoveX = 0f, MoveY = 150f, Period = 3.2f }); Status = "Crusher placed."; return true;
                case EditorTool.ElectricZone:
                    Level.Hazards.Add(new HazardDef { Id = NextHazardId(), Kind = HazardKind.ElectricZone, X = x, Y = y, Width = 96f, Height = 34f, Period = 2.6f, ActiveRatio = 0.5f }); Status = "Electric zone placed."; return true;
                case EditorTool.Water:
                {
                    Level.Hazards.Add(new HazardDef { Id = NextHazardId(), Kind = HazardKind.DeepWater, X = x, Y = y, Width = DefaultWidth, Height = Math.Max(60f, DefaultHeight * 2f) }); Status = "Deep water placed."; return true;
                }
                case EditorTool.GravityZone:
                {
                    Level.GravityZones.Add(new GravityZoneDef { X = x - 100f, Y = y - 100f, Width = 200f, Height = 200f, Mode = GravityZoneMode.Low, Strength = Strength });
                    Status = "Gravity zone placed."; return true;
                }
                case EditorTool.Orb: AddPickup(PickupKind.EnergyOrb, x, y); return true;
                case EditorTool.HiddenKey: AddPickup(PickupKind.HiddenKey, x, y); return true;
                case EditorTool.GoldenSphere: AddPickup(PickupKind.GoldenSphere, x, y); return true;
                case EditorTool.Checkpoint:
                {
                    int id = 1; foreach (CheckpointDef c in Level.Checkpoints) if (c.Id >= id) id = c.Id + 1;
                    Level.Checkpoints.Add(new CheckpointDef { Id = id, X = x, Y = y }); Status = "Checkpoint placed."; return true;
                }
                case EditorTool.Secret:
                    Level.Secrets.Add(new SecretDef { Id = Level.Secrets.Count + 1, Name = "Secret Chamber", X = x - 80f, Y = y - 60f, Width = 160f, Height = 120f });
                    Status = "Secret chamber placed."; return true;
                case EditorTool.Erase:
                    return EraseAt(worldX, worldY);
            }
            return false;
        }

        /// <summary>
        /// Adds the obj using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="mat">The mat</param>
        private void AddObj(DynamicObjectKind kind, float x, float y, MaterialType mat)
        {
            int id = 1; foreach (DynamicObjectDef o in Level.Objects) if (o.Id >= id) id = o.Id + 1;
            float w = kind == DynamicObjectKind.Weight ? 44f : kind == DynamicObjectKind.Boulder || kind == DynamicObjectKind.Barrel ? 40f : 38f;
            float h = kind == DynamicObjectKind.Weight ? 36f : w;
            Level.Objects.Add(new DynamicObjectDef { Id = id, Kind = kind, X = x, Y = y, Width = w, Height = h, Material = mat, Magnetic = mat == MaterialType.Metal || mat == MaterialType.Magnetic });
            Status = kind + " placed.";
        }

        /// <summary>
        /// Adds the pickup using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void AddPickup(PickupKind kind, float x, float y)
        {
            int id = 1; foreach (PickupDef p in Level.Pickups) if (p.Id >= id) id = p.Id + 1;
            Level.Pickups.Add(new PickupDef { Id = id, Kind = kind, X = x, Y = y }); Status = kind + " placed.";
        }

        /// <summary>
        /// Nexts the hazard id
        /// </summary>
        /// <returns>The id</returns>
        private int NextHazardId()
        {
            int id = 1; foreach (HazardDef h in Level.Hazards) if (h.Id >= id) id = h.Id + 1;
            return id;
        }

        /// <summary>
        /// Selects the at using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool SelectAt(float x, float y)
        {
            float best = 44f; SelectedKind = 0; SelectedIndex = -1;
            if (LayerAllows(EditorLayer.Collectibles))
            {
                for (int i = 0; i < Level.Pickups.Count; i++)
                {
                    float d = Dist(Level.Pickups[i].X, Level.Pickups[i].Y, x, y);
                    if (d < best) { best = d; SelectedKind = 5; SelectedIndex = i; }
                }
            }
            if (LayerAllows(EditorLayer.Hazards))
            {
                for (int i = 0; i < Level.Hazards.Count; i++)
                {
                    HazardDef h = Level.Hazards[i]; float d = Dist(h.X, h.Y, x, y);
                    if (d < Math.Max(best, 36f)) { best = Math.Max(30f, d); SelectedKind = 4; SelectedIndex = i; }
                }
            }
            if (LayerAllows(EditorLayer.Mechanisms))
            {
                for (int i = 0; i < Level.Mechanisms.Count; i++)
                {
                    MechanismDef m = Level.Mechanisms[i]; float d = Dist(m.X, m.Y, x, y);
                    if (d < Math.Max(best, Math.Max(m.Width, m.Height) * 0.6f)) { best = Math.Max(30f, d); SelectedKind = 3; SelectedIndex = i; }
                }
            }
            if (LayerAllows(EditorLayer.Objects))
            {
                for (int i = 0; i < Level.Objects.Count; i++)
                {
                    DynamicObjectDef o = Level.Objects[i]; float d = Dist(o.X, o.Y, x, y);
                    if (d < Math.Max(best, Math.Max(o.Width, o.Height) * 0.6f)) { best = Math.Max(28f, d); SelectedKind = 2; SelectedIndex = i; }
                }
            }
            if (LayerAllows(EditorLayer.Geometry))
            {
                for (int i = 0; i < Level.Platforms.Count; i++)
                {
                    PlatformDef p = Level.Platforms[i];
                    float dx = Math.Abs(x - p.X), dy = Math.Abs(y - p.Y);
                    if (dx <= p.Width * 0.5f + 12f && dy <= p.Height * 0.5f + 24f)
                    {
                        SelectedKind = 1; SelectedIndex = i; break;
                    }
                }
            }
            if (SelectedKind != 0) { Status = "Selected " + SelectedName() + "."; return true; }
            Status = "Nothing selected."; return false;
        }

        /// <summary>
        /// Dists the ax
        /// </summary>
        /// <param name="ax">The ax</param>
        /// <param name="ay">The ay</param>
        /// <param name="bx">The bx</param>
        /// <param name="by">The by</param>
        /// <returns>The float</returns>
        private static float Dist(float ax, float ay, float bx, float by) { float dx = ax - bx, dy = ay - by; return (float)Math.Sqrt(dx * dx + dy * dy); }

        /// <summary>
        /// Selecteds the name
        /// </summary>
        /// <returns>The string</returns>
        public string SelectedName()
        {
            switch (SelectedKind)
            {
                case 1: return "Platform";
                case 2: return "Object";
                case 3: return "Mechanism " + (SelectedIndex >= 0 && SelectedIndex < Level.Mechanisms.Count ? Level.Mechanisms[SelectedIndex].Kind.ToString() : string.Empty);
                case 4: return "Hazard " + (SelectedIndex >= 0 && SelectedIndex < Level.Hazards.Count ? Level.Hazards[SelectedIndex].Kind.ToString() : string.Empty);
                case 5: return "Pickup";
                default: return "nothing";
            }
        }

        /// <summary>
        /// Moves the selected using the specified dx
        /// </summary>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        public void MoveSelected(float dx, float dy)
        {
            if (SelectedKind == 0) return;
            float nx = dx, ny = dy;
            if (SelectedKind == 1 && SelectedIndex >= 0 && SelectedIndex < Level.Platforms.Count) { PlatformDef p = Level.Platforms[SelectedIndex]; p.X += nx; p.Y += ny; }
            else if (SelectedKind == 2 && SelectedIndex >= 0 && SelectedIndex < Level.Objects.Count) { DynamicObjectDef o = Level.Objects[SelectedIndex]; o.X += nx; o.Y += ny; }
            else if (SelectedKind == 3 && SelectedIndex >= 0 && SelectedIndex < Level.Mechanisms.Count) { MechanismDef m = Level.Mechanisms[SelectedIndex]; m.X += nx; m.Y += ny; }
            else if (SelectedKind == 4 && SelectedIndex >= 0 && SelectedIndex < Level.Hazards.Count) { HazardDef h = Level.Hazards[SelectedIndex]; h.X += nx; h.Y += ny; }
            else if (SelectedKind == 5 && SelectedIndex >= 0 && SelectedIndex < Level.Pickups.Count) { PickupDef p = Level.Pickups[SelectedIndex]; p.X += nx; p.Y += ny; }
            Status = "Moved " + SelectedName() + ".";
        }

        /// <summary>
        /// Rotates the selected using the specified delta deg
        /// </summary>
        /// <param name="deltaDeg">The delta deg</param>
        public void RotateSelected(float deltaDeg)
        {
            if (SelectedKind == 1 && SelectedIndex >= 0 && SelectedIndex < Level.Platforms.Count) Level.Platforms[SelectedIndex].Rotation += deltaDeg * (float)Math.PI / 180f;
            else if (SelectedKind == 2 && SelectedIndex >= 0 && SelectedIndex < Level.Objects.Count) Level.Objects[SelectedIndex].Rotation += deltaDeg * (float)Math.PI / 180f;
            else if (SelectedKind == 3 && SelectedIndex >= 0 && SelectedIndex < Level.Mechanisms.Count) Level.Mechanisms[SelectedIndex].Rotation += deltaDeg * (float)Math.PI / 180f;
            else if (SelectedKind == 4 && SelectedIndex >= 0 && SelectedIndex < Level.Hazards.Count) Level.Hazards[SelectedIndex].Rotation += deltaDeg * (float)Math.PI / 180f;
            else return;
            Status = "Rotated " + SelectedName() + " by " + deltaDeg + " deg.";
        }

        /// <summary>
        /// Scales the selected using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        public void ScaleSelected(float delta)
        {
            if (SelectedKind == 1 && SelectedIndex >= 0 && SelectedIndex < Level.Platforms.Count)
            {
                PlatformDef p = Level.Platforms[SelectedIndex];
                if (Math.Abs(p.Rotation) < 0.01f) { p.Width = Math.Max(16f, p.Width + delta); p.Height = Math.Max(8f, p.Height + delta * 0.15f); }
                else { p.Width = Math.Max(24f, p.Width + delta); }
            }
            else if (SelectedKind == 2 && SelectedIndex >= 0 && SelectedIndex < Level.Objects.Count)
            {
                DynamicObjectDef o = Level.Objects[SelectedIndex]; float v = Math.Max(12f, Math.Min(140f, o.Width + delta)); o.Width = v; o.Height = o.Kind == DynamicObjectKind.Weight ? v * 0.82f : v;
            }
            else if (SelectedKind == 3 && SelectedIndex >= 0 && SelectedIndex < Level.Mechanisms.Count)
            {
                MechanismDef m = Level.Mechanisms[SelectedIndex]; m.Width = Math.Max(8f, m.Width + delta); if (m.Kind != MechanismKind.PressurePlate && m.Kind != MechanismKind.Lever) m.Height = Math.Max(8f, m.Height + delta * 0.2f);
            }
            else if (SelectedKind == 4 && SelectedIndex >= 0 && SelectedIndex < Level.Hazards.Count)
            {
                HazardDef h = Level.Hazards[SelectedIndex]; h.Width = Math.Max(12f, h.Width + delta); h.Height = Math.Max(12f, h.Height + delta * 0.25f); if (h.Kind == HazardKind.Saw) h.Radius = Math.Max(8f, h.Width * 0.5f);
            }
            else return;
            Status = "Scaled " + SelectedName() + ".";
        }

        /// <summary>
        /// Duplicates the selected
        /// </summary>
        public void DuplicateSelected()
        {
            if (SelectedKind == 0) return;
            if (SelectedKind == 1 && SelectedIndex >= 0 && SelectedIndex < Level.Platforms.Count) { PlatformDef c = LevelSerializer.Clone(new SphericalLevelDef { Platforms = { Level.Platforms[SelectedIndex] } }).Platforms[0]; c.X += 48f; c.Y -= 48f; Level.Platforms.Add(c); SelectedIndex = Level.Platforms.Count - 1; }
            else if (SelectedKind == 2 && SelectedIndex >= 0 && SelectedIndex < Level.Objects.Count) { DynamicObjectDef o = Level.Objects[SelectedIndex]; int id = 1; foreach (DynamicObjectDef x in Level.Objects) if (x.Id >= id) id = x.Id + 1; Level.Objects.Add(new DynamicObjectDef { Id = id, Kind = o.Kind, X = o.X + 48f, Y = o.Y, Width = o.Width, Height = o.Height, Material = o.Material, Magnetic = o.Magnetic, MassScale = o.MassScale }); SelectedIndex = Level.Objects.Count - 1; }
            else if (SelectedKind == 3 && SelectedIndex >= 0 && SelectedIndex < Level.Mechanisms.Count) { MechanismDef m = Level.Mechanisms[SelectedIndex]; MechanismDef c = LevelSerializer.Clone(new SphericalLevelDef { Mechanisms = { m } }).Mechanisms[0]; c.Id = 0; c.X += 120f; Level.Mech(c); SelectedIndex = Level.Mechanisms.Count - 1; }
            else if (SelectedKind == 4 && SelectedIndex >= 0 && SelectedIndex < Level.Hazards.Count) { HazardDef h = Level.Hazards[SelectedIndex]; Level.Hazards.Add(new HazardDef { Id = NextHazardId(), Kind = h.Kind, X = h.X + 72f, Y = h.Y, Width = h.Width, Height = h.Height, Radius = h.Radius, MoveX = h.MoveX, MoveY = h.MoveY, Period = h.Period, Speed = h.Speed, ActiveRatio = h.ActiveRatio }); SelectedIndex = Level.Hazards.Count - 1; }
            else if (SelectedKind == 5 && SelectedIndex >= 0 && SelectedIndex < Level.Pickups.Count) { PickupDef p = Level.Pickups[SelectedIndex]; AddPickup(p.Kind, p.X + 48f, p.Y); SelectedIndex = Level.Pickups.Count - 1; }
            Status = "Duplicated " + SelectedName() + ".";
        }

        /// <summary>
        /// Deletes the selected
        /// </summary>
        public void DeleteSelected()
        {
            if (SelectedKind == 1 && SelectedIndex >= 0 && SelectedIndex < Level.Platforms.Count) Level.Platforms.RemoveAt(SelectedIndex);
            else if (SelectedKind == 2 && SelectedIndex >= 0 && SelectedIndex < Level.Objects.Count) Level.Objects.RemoveAt(SelectedIndex);
            else if (SelectedKind == 3 && SelectedIndex >= 0 && SelectedIndex < Level.Mechanisms.Count) Level.Mechanisms.RemoveAt(SelectedIndex);
            else if (SelectedKind == 4 && SelectedIndex >= 0 && SelectedIndex < Level.Hazards.Count) Level.Hazards.RemoveAt(SelectedIndex);
            else if (SelectedKind == 5 && SelectedIndex >= 0 && SelectedIndex < Level.Pickups.Count) Level.Pickups.RemoveAt(SelectedIndex);
            else return;
            SelectedKind = 0; SelectedIndex = -1; Status = "Deleted selection.";
        }

        /// <summary>
        /// Erases the at using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private bool EraseAt(float x, float y)
        {
            if (SelectAt(x, y)) { DeleteSelected(); Status = "Erased element."; return true; }
            return false;
        }

        /// <summary>
        /// Layers the allows using the specified layer
        /// </summary>
        /// <param name="layer">The layer</param>
        /// <returns>The bool</returns>
        private bool LayerAllows(EditorLayer layer)
        {
            if (Layer == EditorLayer.All) return true;
            return Layer == layer;
        }

        /// <summary>
        /// Cycles the material using the specified dir
        /// </summary>
        /// <param name="dir">The dir</param>
        /// <returns>The bool</returns>
        public bool CycleMaterial(int dir = 1)
        {
            if (SelectedKind == 1 && SelectedIndex >= 0 && SelectedIndex < Level.Platforms.Count)
            {
                PlatformDef p = Level.Platforms[SelectedIndex]; p.Material = Cycle(p.Material, dir); p.Breakable = MaterialCatalog.Get(p.Material).Breakable; Status = "Material: " + MaterialCatalog.Get(p.Material).Name; return true;
            }
            if (SelectedKind == 2 && SelectedIndex >= 0 && SelectedIndex < Level.Objects.Count)
            {
                DynamicObjectDef o = Level.Objects[SelectedIndex]; o.Material = Cycle(o.Material, dir); o.Magnetic = o.Material == MaterialType.Metal || o.Material == MaterialType.Magnetic; Status = "Object material: " + MaterialCatalog.Get(o.Material).Name; return true;
            }
            if (SelectedKind == 3 && SelectedIndex >= 0 && SelectedIndex < Level.Mechanisms.Count)
            {
                MechanismDef m = Level.Mechanisms[SelectedIndex]; m.Material = Cycle(m.Material, dir); Status = "Mechanism material: " + MaterialCatalog.Get(m.Material).Name; return true;
            }
            return false;
        }

        /// <summary>
        /// Cycles the current
        /// </summary>
        /// <param name="current">The current</param>
        /// <param name="dir">The dir</param>
        /// <returns>The material type</returns>
        private static MaterialType Cycle(MaterialType current, int dir)
        {
            int count = 10;
            int idx = ((int)current + dir) % count;
            if (idx < 0) idx += count;
            return (MaterialType)idx;
        }

        /// <summary>
        /// Saves the custom using the specified config
        /// </summary>
        /// <param name="config">The config</param>
        /// <param name="error">The error</param>
        /// <returns>The ok</returns>
        public bool SaveCustom(SphericalConfiguration config, out string error)
        {
            error = string.Empty;
            if (config == null) { error = "No configuration."; return false; }
            Level.IsCustom = true; Level.CampaignIndex = 0;
            if (string.IsNullOrWhiteSpace(Level.Id)) Level.Id = "custom_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            if (string.IsNullOrWhiteSpace(Level.Name)) Level.Name = "Custom Level";
            if (!LevelValidator.Validate(Level, out string validation)) { error = "Validation failed: " + validation; Status = error; return false; }
            config.Progress.EnsureDefaults();
            int found = -1;
            for (int i = 0; i < config.Progress.CustomLevels.Count; i++) if (config.Progress.CustomLevels[i].Id == Level.Id) { found = i; break; }
            SphericalLevelDef copy = LevelSerializer.Clone(Level);
            copy.IsCustom = true;
            if (found >= 0) config.Progress.CustomLevels[found] = copy; else config.Progress.CustomLevels.Add(copy);
            bool ok = config.SaveProgress();
            error = config.LastError;
            Status = ok ? "Saved custom level '" + Level.Name + "'." : "Save failed: " + error;
            return ok;
        }

        /// <summary>
        /// Validates the error
        /// </summary>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public bool Validate(out string error) => LevelValidator.Validate(Level, out error);
    }
}
