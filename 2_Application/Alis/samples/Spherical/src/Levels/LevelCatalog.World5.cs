// --------------------------------------------------------------------------
//  File:LevelCatalog.World5.cs
//  Alis: SPHERICAL - World 5 GRAVITY CORE: inverted, zero, high, low, sideways and custom gravity with all mechanisms
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The level catalog class
    /// </summary>
    public static partial class LevelCatalog
    {
        /// <summary>
        /// Builds the world 5 using the specified list
        /// </summary>
        /// <param name="list">The list</param>
        private static void BuildWorld5(System.Collections.Generic.List<SphericalLevelDef> list)
        {
            SphericalLevelDef l;

            // 41 - Upside Down: gravity flips in the central chamber; use the ceiling runway over spikes.
            l = LevelBuild.New("w5_41", "Upside Down", 41, WorldTheme.GravityCore, 1600f, 720f, 48f, 35f, "Gravity zones change the fall direction and jump direction. Enter the inverted chamber to run along the ceiling.");
            Floor(l, 0f, 1600f);
            l.Gravity(800f, 360f, 400f, 720f, GravityZoneMode.Inverted, 1f, 5);
            l.Gravity(1420f, 600f, 170f, 140f, GravityZoneMode.Low, 1f, 2);
            l.Box(800f, 80f, 400f, 80f, MaterialType.Stone);
            l.Spikes(800f, 619f, 320f, 22f);
            l.Lever(1120f, 596f, "gate");
            l.Door(1320f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1150f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1520f, 600f);
            O(l, 800f, 160f); O(l, 1200f, 560f); G(l, 1440f, 590f);
            S(l, 1440f, 550f, 180f, 140f, "Ceiling Cache");
            list.Add(l);

            // 42 - Zero-G Drift: zero gravity shaft over spikes; drift with air control.
            l = LevelBuild.New("w5_42", "Zero-G Drift", 42, WorldTheme.GravityCore, 1660f, 720f, 52f, 38f, "In zero gravity there is no fall. Jump into the chamber and use air control to drift across.");
            Floor(l, 0f, 500f); Floor(l, 1100f, 1660f);
            l.Gravity(800f, 360f, 600f, 720f, GravityZoneMode.Zero, 1f, 5);
            l.Spikes(800f, 680f, 600f, 40f);
            l.Box(700f, 560f, 72f, 16f, MaterialType.Metal);
            l.Box(900f, 500f, 72f, 16f, MaterialType.Metal);
            l.Lever(1250f, 596f, "gate");
            l.Door(1450f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1150f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1580f, 600f);
            O(l, 700f, 500f); O(l, 900f, 450f); G(l, 1510f, 590f);
            S(l, 1510f, 550f, 180f, 140f, "Zero-G Cache");
            list.Add(l);

            // 43 - Sideways: horizontal gravity pulls onto the wall; climb the wall along the tangent.
            l = LevelBuild.New("w5_43", "Sideways", 43, WorldTheme.GravityCore, 1700f, 800f, 58f, 42f, "In sideways gravity, movement input rolls along the wall tangent and jump pushes away from the wall.");
            Floor(l, 0f, 1700f, 720f);
            l.Gravity(800f, 400f, 480f, 800f, GravityZoneMode.Right, 1f, 5);
            l.Box(1060f, 470f, 40f, 560f, MaterialType.Metal);
            l.Spikes(800f, 700f, 220f, 20f);
            l.Lever(1260f, 686f, "gate");
            l.Door(1420f, 660f, 28f, 120f, "gate");
            l.Checkpoint(1160f, 690f);
            l.Start(80f, 690f, SphereType.Normal);
            l.Goal(1620f, 690f);
            O(l, 980f, 300f); O(l, 1200f, 650f); G(l, 1540f, 680f);
            S(l, 1450f, 600f, 190f, 130f, "Wall Climb Cache");
            list.Add(l);

            // 44 - Heavy Core: high gravity chamber with heavy sphere and heavy plate.
            l = LevelBuild.New("w5_44", "Heavy Core", 44, WorldTheme.GravityCore, 1600f, 720f, 54f, 40f, "High gravity increases weight and fall speed. The Heavy Ball can hold the heavy plate inside the core.");
            Floor(l, 0f, 1600f);
            l.Gravity(800f, 360f, 600f, 720f, GravityZoneMode.High, 1f, 5);
            l.Spikes(540f, 619f, 40f, 20f);
            l.Plate(800f, 611f, 120f, 14f, "gate", 2.4f, SphereType.Heavy);
            l.Door(1240f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1100f, 600f);
            l.Obj(DynamicObjectKind.Weight, 320f, 600f, 44f, 36f);
            l.Start(80f, 600f, SphereType.Heavy, SphereType.Normal);
            l.Goal(1520f, 600f);
            O(l, 420f, 560f); O(l, 1020f, 580f); G(l, 1450f, 590f);
            S(l, 1450f, 550f, 180f, 140f, "Heavy Core Cache");
            list.Add(l);

            // 45 - Gravity Well: custom low-gravity gap with a moving platform.
            l = LevelBuild.New("w5_45", "Gravity Well", 45, WorldTheme.GravityCore, 1680f, 760f, 56f, 42f, "The custom gravity well weakens the fall. Long jumps and floaty arcs cross the spike gap.");
            Floor(l, 0f, 420f, 670f); Floor(l, 1120f, 1680f, 670f);
            l.Gravity(770f, 330f, 700f, 660f, GravityZoneMode.Custom, 1f, 5, 0f, 410f);
            l.Spikes(770f, 690f, 700f, 30f);
            l.MovingPlatform(700f, 600f, 112f, 16f, 140f, 0f, 4.5f, 0.15f, true, "", MaterialType.Metal);
            l.Lever(1240f, 636f, "gate");
            l.Door(1440f, 610f, 28f, 120f, "gate");
            l.Checkpoint(1180f, 640f);
            l.Start(80f, 640f, SphereType.Normal);
            l.Goal(1590f, 640f);
            O(l, 700f, 540f); O(l, 950f, 500f); G(l, 1530f, 630f);
            S(l, 1520f, 590f, 180f, 140f, "Gravity Well Cache");
            list.Add(l);

            // 46 - Flip Chamber: ceiling lever opens the ground exit gate after a full grav-flip traversal.
            l = LevelBuild.New("w5_46", "Flip Chamber", 46, WorldTheme.GravityCore, 1700f, 800f, 62f, 46f, "Roll along the ceiling in the inverted chamber, pull the ceiling lever and drop back to the exit.");
            l.Box(1100f, 760f, 2200f, 80f, MaterialType.Stone); // ground top 720
            l.Gravity(1020f, 400f, 920f, 800f, GravityZoneMode.Inverted, 1f, 5);
            l.Box(1050f, 70f, 700f, 90f, MaterialType.Stone);
            l.Spikes(800f, 699f, 660f, 24f);
            l.Lever(1150f, 130f, "gate");
            l.Door(1570f, 660f, 28f, 120f, "gate");
            l.Checkpoint(1530f, 690f);
            l.Start(80f, 690f, SphereType.Normal);
            l.Goal(1640f, 690f);
            O(l, 800f, 160f); O(l, 1400f, 160f); G(l, 1600f, 680f);
            S(l, 1580f, 590f, 190f, 130f, "Flip Chamber Cache");
            list.Add(l);

            // 47 - Core Conveyor: right-gravity chamber, conveyor and moving platform.
            l = LevelBuild.New("w5_47", "Core Conveyor", 47, WorldTheme.GravityCore, 1760f, 720f, 64f, 48f, "Horizontal gravity and a conveyor cooperate to cross the core gap. Keep momentum.");
            Floor(l, 0f, 420f); Floor(l, 1320f, 1760f);
            l.Gravity(860f, 360f, 700f, 720f, GravityZoneMode.Right, 1f, 4);
            l.Spikes(870f, 690f, 900f, 30f);
            l.Box(720f, 560f, 200f, 16f, MaterialType.Metal);
            l.Conveyor(720f, 551f, 200f, 14f, 205f, 1f);
            l.Fan(1080f, 520f, 140f, 150f, 1f, 0f, 1.1f);
            l.MovingPlatform(630f, 600f, 110f, 16f, 150f, 0f, 4.6f, 0.1f, true, "", MaterialType.Metal);
            l.Plate(1420f, 611f, 100f, 14f, "gate", 1.2f);
            l.Door(1600f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1370f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1690f, 600f);
            O(l, 720f, 500f); O(l, 1080f, 500f); G(l, 1640f, 590f);
            S(l, 1640f, 550f, 180f, 140f, "Conveyor Core Cache");
            list.Add(l);

            // 48 - Sphere Vault: Heavy breaks crystal, Fire melts ice, Energy passes the barrier and Heavy holds the plate.
            l = LevelBuild.New("w5_48", "Sphere Vault", 48, WorldTheme.GravityCore, 1900f, 720f, 80f, 60f, "Switch between Heavy, Fire and Energy with Q. Each sphere unlocks one stage of the vault.");
            Floor(l, 0f, 1900f);
            l.CrystalBlock(440f, 590f, 36f, 80f, true);
            l.IceBlock(800f, 590f, 42f, 80f, true, "", true);
            l.Spikes(620f, 619f, 40f, 20f);
            l.Lever(1040f, 596f, "lift");
            l.Wire("lift", "hyd");
            l.Hydraulic(1180f, 600f, 130f, 16f, 0f, -112f, 96f, "hyd");
            l.Plate(1400f, 611f, 110f, 14f, "gate", 2.4f, SphereType.Heavy);
            l.EnergyBarrier(1540f, 570f, 28f, 120f);
            l.Door(1700f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1100f, 600f);
            l.Start(80f, 600f, SphereType.Heavy, SphereType.Fire, SphereType.Energy);
            l.Goal(1820f, 600f, 1);
            K(l, 1630f, 600f); O(l, 340f, 560f); O(l, 1180f, 460f); G(l, 1750f, 590f);
            S(l, 1760f, 550f, 180f, 140f, "Vault Reliquary");
            list.Add(l);

            // 49 - Collapsing Core: falling blocks, low gravity, rotating platform and a hidden key.
            l = LevelBuild.New("w5_49", "Collapsing Core", 49, WorldTheme.GravityCore, 1880f, 780f, 84f, 62f, "Cross the collapsing core using low gravity, moving platforms and perfect timing. Grab the key before the exit.");
            Floor(l, 0f, 420f, 700f); Floor(l, 1480f, 1880f, 700f);
            l.Spikes(950f, 730f, 1060f, 24f);
            l.Falling(520f, 260f, 60f, 60f, 3.2f, 0f, 260f);
            l.MovingPlatform(620f, 620f, 112f, 16f, 140f, 0f, 4.2f, 0.1f, true, "", MaterialType.Metal);
            l.Gravity(970f, 390f, 380f, 780f, GravityZoneMode.Custom, 1f, 4, 0f, 390f);
            l.Rotating(990f, 580f, 170f, 16f, 40f, "", true, MaterialType.Metal);
            l.Crusher(1250f, 320f, 90f, 70f, 0f, 200f, 3.6f, 0.15f);
            l.Box(1230f, 470f, 140f, 18f, MaterialType.Stone);
            l.Lever(1620f, 656f, "gate");
            l.Door(1760f, 630f, 28f, 120f, "gate");
            l.Checkpoint(1520f, 660f);
            l.Start(80f, 660f, SphereType.Normal, SphereType.Bouncy);
            l.Goal(1830f, 660f, 1);
            K(l, 1230f, 430f); O(l, 620f, 560f); O(l, 990f, 500f); G(l, 1780f, 650f);
            S(l, 1750f, 600f, 180f, 140f, "Collapsing Cache");
            list.Add(l);

            // 50 - The Singularity: every mechanic combined across a long final gauntlet.
            l = LevelBuild.New("w5_50", "The Singularity", 50, WorldTheme.GravityCore, 2200f, 900f, 130f, 95f, "The final test: gear lift, inverted gravity, hidden keys, Heavy plate, lever gate and the last door. Use every sphere.");
            Floor(l, 0f, 440f, 820f); Floor(l, 1760f, 2200f, 820f);
            l.Spikes(1150f, 860f, 900f, 30f);
            l.Gear(300f, 720f, 40f, 82f, 4f, true, "").Channel = "g";
            l.Wire("g", "lift");
            l.Hydraulic(760f, 760f, 126f, 16f, 0f, -112f, 94f, "lift");
            l.MovingPlatform(560f, 780f, 116f, 16f, 140f, 0f, 4.2f, 0.1f, true, "", MaterialType.Metal);
            l.Gravity(1120f, 450f, 280f, 900f, GravityZoneMode.Inverted, 1f, 6);
            l.Box(1120f, 70f, 280f, 80f, MaterialType.Stone);
            l.Box(1380f, 660f, 180f, 18f, MaterialType.Metal);
            l.Conveyor(1380f, 652f, 180f, 14f, 185f, 1f);
            l.Magnet(1530f, 560f, 190f, 1.0f);
            l.Obj(DynamicObjectKind.Weight, 1380f, 610f, 44f, 36f);
            l.Lever(1800f, 776f, "gateA");
            l.Plate(1890f, 801f, 120f, 14f, "gateB", 4.2f, SphereType.Heavy);
            l.Door(1970f, 760f, 28f, 120f, "gateA");
            l.Door(2080f, 760f, 28f, 120f, "gateB");
            l.Checkpoint(1790f, 780f);
            l.Start(80f, 790f, SphereType.Normal, SphereType.Heavy, SphereType.Bouncy, SphereType.Ice, SphereType.Magnetic, SphereType.Fire, SphereType.Energy);
            l.Goal(2160f, 790f, 2);
            K(l, 1120f, 150f); K(l, 1840f, 780f);
            O(l, 560f, 710f); O(l, 1120f, 160f); O(l, 1380f, 600f); O(l, 1890f, 740f);
            G(l, 2140f, 780f);
            S(l, 2120f, 720f, 170f, 130f, "Singularity Vault");
            list.Add(l);
        }
    }
}
