// --------------------------------------------------------------------------
//  File:LevelCatalog.World2.cs
//  Alis: SPHERICAL - World 2 INDUSTRIAL COMPLEX: crates, conveyors, pistons, hydraulics, gears, pulleys, presses and circuits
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
        /// Builds the world 2 using the specified list
        /// </summary>
        /// <param name="list">The list</param>
        private static void BuildWorld2(System.Collections.Generic.List<SphericalLevelDef> list)
        {
            SphericalLevelDef l;

            // 11 - Assembly Line: conveyor carries a crate toward a weight plate.
            l = LevelBuild.New("w2_11", "Assembly Line", 11, WorldTheme.IndustrialComplex, 1480f, 720f, 34f, 24f, "Conveyors add surface velocity. Guide the crate onto the plate to release the gate.");
            Floor(l, 0f, 1480f, 630f, MaterialType.Metal);
            l.Conveyor(520f, 621f, 220f, 16f, 185f, 1f);
            l.Obj(DynamicObjectKind.Crate, 360f, 600f, 38f, 38f, MaterialType.Wood);
            l.Spikes(740f, 619f, 42f, 20f);
            l.Plate(900f, 611f, 100f, 14f, "gate", 1.2f);
            l.Door(1180f, 570f, 28f, 120f, "gate", false);
            l.Checkpoint(970f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1400f, 600f);
            O(l, 520f, 560f); O(l, 900f, 570f); G(l, 1310f, 590f);
            S(l, 1300f, 560f, 180f, 140f, "Machine Niche");
            list.Add(l);

            // 12 - Counterweight: pulley platform and a heavy weight crate.
            l = LevelBuild.New("w2_12", "Counterweight", 12, WorldTheme.IndustrialComplex, 1500f, 720f, 40f, 29f, "Place the weights on a pulley platform. The heavier side sinks and lifts the other.");
            Floor(l, 0f, 420f, 630f, MaterialType.Metal); Floor(l, 980f, 1500f, 630f, MaterialType.Metal);
            l.Spikes(700f, 670f, 540f, 30f);
            l.Pulley(550f, 570f, 140f, 16f, 820f, 500f, 82f, 70f);
            l.Obj(DynamicObjectKind.Weight, 300f, 600f, 44f, 36f);
            l.Obj(DynamicObjectKind.Crate, 350f, 600f, 36f, 36f);
            l.Plate(1120f, 611f, 96f, 14f, "gate", 1.2f);
            l.Door(1280f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1030f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1410f, 600f);
            O(l, 550f, 515f); O(l, 820f, 445f); G(l, 1350f, 590f);
            S(l, 1320f, 560f, 170f, 140f, "Counterweight Nook");
            list.Add(l);

            // 13 - Gearworks: a rotating gear latches a wire to raise a hydraulic bridge.
            l = LevelBuild.New("w2_13", "Gearworks", 13, WorldTheme.IndustrialComplex, 1580f, 720f, 44f, 32f, "A driven gear powers a circuit when it turns. Follow the wire to the hydraulic platform.");
            Floor(l, 0f, 420f, 630f, MaterialType.Metal); Floor(l, 800f, 1580f, 630f, MaterialType.Metal);
            l.Spikes(610f, 670f, 380f, 30f);
            l.Gear(240f, 555f, 42f, 82f, 4f, true, "").Channel = "gearOut";
            l.Wire("gearOut", "lift");
            l.Hydraulic(670f, 600f, 128f, 16f, 0f, -94f, 82f, "lift");
            l.Door(1240f, 570f, 28f, 120f, "gearOut");
            l.Checkpoint(980f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1480f, 600f);
            O(l, 400f, 560f); O(l, 670f, 540f); G(l, 1370f, 590f);
            S(l, 1350f, 560f, 180f, 140f, "Gear Loft");
            list.Add(l);

            // 14 - Piston Alley: two synchronized pistons over a spike pit.
            l = LevelBuild.New("w2_14", "Piston Alley", 14, WorldTheme.IndustrialComplex, 1580f, 720f, 46f, 34f, "Pistons extend and retract on fixed periods. Time each crossing.");
            Floor(l, 0f, 480f, 630f, MaterialType.Metal); Floor(l, 880f, 1580f, 630f, MaterialType.Metal);
            l.Spikes(680f, 690f, 400f, 30f);
            l.Piston(560f, 590f, 130f, 16f, 100f, 0f, 150f, 2.4f, 0f, true, "");
            l.Piston(760f, 560f, 130f, 16f, 0f, -90f, 140f, 2.8f, 0.2f, true, "");
            l.Lever(200f, 596f, "gate");
            l.Door(1280f, 570f, 28f, 120f, "gate");
            l.Checkpoint(980f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1480f, 600f);
            O(l, 560f, 535f); O(l, 760f, 470f); G(l, 1360f, 590f);
            S(l, 1350f, 560f, 180f, 140f, "Piston Cache");
            list.Add(l);

            // 15 - Conveyor Junction: opposing conveyors and a crate on a plate.
            l = LevelBuild.New("w2_15", "Conveyor Junction", 15, WorldTheme.IndustrialComplex, 1640f, 720f, 48f, 36f, "Opposing belts fight each other. Use momentum and the crate to hold the plate.");
            Floor(l, 0f, 1640f, 630f, MaterialType.Metal);
            l.Conveyor(420f, 621f, 220f, 16f, 180f, 1f);
            l.Conveyor(900f, 621f, 220f, 16f, 200f, -1f);
            l.Obj(DynamicObjectKind.Crate, 360f, 600f, 38f, 38f);
            l.Spikes(780f, 619f, 40f, 20f);
            l.Plate(1240f, 611f, 100f, 14f, "gate", 1.2f);
            l.Door(1430f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1080f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1550f, 600f);
            O(l, 420f, 560f); O(l, 900f, 560f); G(l, 1510f, 590f);
            S(l, 1510f, 560f, 180f, 140f, "Belt Cache");
            list.Add(l);

            // 16 - Hydraulic Lift: a lever raises the lift to the upper loading dock and opens its gate.
            l = LevelBuild.New("w2_16", "Hydraulic Lift", 16, WorldTheme.IndustrialComplex, 1560f, 720f, 42f, 31f, "The lever powers the hydraulic platform and the upper dock gate. Ride the lift to the key and exit.");
            Floor(l, 0f, 520f, 630f, MaterialType.Metal); Floor(l, 1000f, 1560f, 480f, MaterialType.Metal, 220f);
            l.Spikes(760f, 690f, 480f, 30f);
            l.Lever(180f, 596f, "lift");
            l.Hydraulic(720f, 620f, 140f, 18f, 0f, -160f, 112f, "lift");
            l.Door(1360f, 420f, 28f, 120f, "lift");
            l.Checkpoint(1080f, 450f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1490f, 450f);
            O(l, 400f, 590f); O(l, 720f, 420f); G(l, 1440f, 450f);
            S(l, 1420f, 360f, 180f, 130f, "Upper Dock");
            list.Add(l);

            // 17 - The Press: periodic crusher, conveyor and crate plate.
            l = LevelBuild.New("w2_17", "The Press", 17, WorldTheme.IndustrialComplex, 1600f, 720f, 50f, 37f, "Crushers kill on overlap. Watch the cycle and roll through immediately after it rises.");
            Floor(l, 0f, 1600f, 630f, MaterialType.Metal);
            l.Crusher(720f, 360f, 120f, 80f, 0f, 170f, 3.2f, 0f);
            l.Box(260f, 623f, 140f, 14f, MaterialType.Adhesive);
            l.Conveyor(1000f, 621f, 180f, 16f, 160f, 1f);
            l.Obj(DynamicObjectKind.Crate, 480f, 600f, 38f, 38f);
            l.Plate(1220f, 611f, 100f, 14f, "gate", 1.5f);
            l.Door(1400f, 570f, 28f, 120f, "gate");
            l.Checkpoint(900f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1520f, 600f);
            O(l, 600f, 580f); O(l, 1000f, 560f); G(l, 1480f, 590f);
            S(l, 1480f, 560f, 180f, 140f, "Press Niche");
            list.Add(l);

            // 18 - Weight Room: heavy ball crushes crystal and holds a heavy plate.
            l = LevelBuild.New("w2_18", "Weight Room", 18, WorldTheme.IndustrialComplex, 1520f, 720f, 46f, 34f, "Only the Heavy Ball can hold the heavy plate. Its momentum shatters crystal barriers.");
            Floor(l, 0f, 1520f, 630f, MaterialType.Metal);
            l.CrystalBlock(980f, 570f, 34f, 100f, true);
            l.Spikes(860f, 619f, 40f, 20f);
            l.Plate(760f, 611f, 110f, 14f, "gate", 2.4f, SphereType.Heavy);
            l.Door(1220f, 570f, 28f, 120f, "gate");
            l.Obj(DynamicObjectKind.Weight, 460f, 600f, 44f, 36f);
            l.Checkpoint(700f, 600f);
            l.Start(80f, 600f, SphereType.Heavy);
            l.Goal(1420f, 600f);
            O(l, 520f, 560f); O(l, 1060f, 560f); G(l, 1340f, 590f);
            S(l, 1340f, 560f, 180f, 140f, "Lead Vault");
            list.Add(l);

            // 19 - Gear Train: gear one powers gear two, gear two raises the bridge and opens the exit.
            l = LevelBuild.New("w2_19", "Gear Train", 19, WorldTheme.IndustrialComplex, 1680f, 720f, 54f, 40f, "Gears transmit rotation through circuits. Let the gear train engage before crossing.");
            Floor(l, 0f, 420f, 630f, MaterialType.Metal); Floor(l, 900f, 1680f, 630f, MaterialType.Metal);
            l.Spikes(790f, 670f, 420f, 30f);
            l.Gear(300f, 545f, 40f, 76f, 4f, true, "").Channel = "g1";
            l.Gear(760f, 520f, 52f, 72f, 4f, false, "g1").Channel = "g2";
            l.Wire("g2", "bridge");
            l.MovingPlatform(630f, 600f, 124f, 16f, 0f, -86f, 4f, 0f, false, "bridge");
            l.Door(1520f, 570f, 28f, 120f, "bridge");
            l.Checkpoint(1010f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1600f, 600f);
            O(l, 420f, 570f); O(l, 630f, 550f); G(l, 1560f, 590f);
            S(l, 1560f, 560f, 180f, 140f, "Gear Vault");
            list.Add(l);

            // 20 - Industrial Escape: conveyor, gear lift, key, moving span and two gates.
            l = LevelBuild.New("w2_20", "Industrial Escape", 20, WorldTheme.IndustrialComplex, 1900f, 720f, 72f, 54f, "Combine the conveyor start, the gear-driven lift, the hidden key and the final lever gate.");
            Floor(l, 0f, 520f, 630f, MaterialType.Metal); Floor(l, 1200f, 1900f, 630f, MaterialType.Metal);
            l.Conveyor(260f, 621f, 180f, 16f, 165f, 1f);
            l.Gear(170f, 540f, 40f, 78f, 4f, true, "").Channel = "g";
            l.Wire("g", "lift");
            l.Hydraulic(690f, 600f, 140f, 16f, 0f, -140f, 100f, "lift");
            l.Box(690f, 470f, 150f, 18f, MaterialType.Metal);
            l.MovingPlatform(960f, 585f, 114f, 16f, 105f, 0f, 4.0f, 0.2f, true, "", MaterialType.Metal);
            l.Spikes(810f, 690f, 320f, 30f);
            l.Lever(1320f, 596f, "gate");
            l.Door(1540f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1230f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1800f, 600f, 1);
            K(l, 690f, 430f); O(l, 440f, 540f); O(l, 960f, 520f); G(l, 1710f, 590f);
            S(l, 1700f, 560f, 180f, 140f, "Factory Reliquary");
            list.Add(l);
        }
    }
}
