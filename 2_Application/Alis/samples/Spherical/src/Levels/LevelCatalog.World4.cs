// --------------------------------------------------------------------------
//  File:LevelCatalog.World4.cs
//  Alis: SPHERICAL - World 4 MAGNETIC LAB: magnetic attraction/repulsion, metal crates, circuits, energy barriers and receivers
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
        /// Builds the world 4 using the specified list
        /// </summary>
        /// <param name="list">The list</param>
        private static void BuildWorld4(System.Collections.Generic.List<SphericalLevelDef> list)
        {
            SphericalLevelDef l;

            // 31 - Magnetic Pull: attract the metal box onto the plate.
            l = LevelBuild.New("w4_31", "Magnetic Pull", 31, WorldTheme.MagneticLab, 1560f, 720f, 42f, 30f, "The Magnetic Ball pulls metal objects toward itself. Hold E to toggle polarity (attract/repel).");
            Floor(l, 0f, 1560f, 630f, MaterialType.Metal);
            l.Obj(DynamicObjectKind.MetalBox, 760f, 600f, 38f, 38f, MaterialType.Metal);
            l.Plate(1060f, 611f, 100f, 14f, "gate", 2.2f);
            l.Door(1290f, 570f, 28f, 120f, "gate");
            l.Box(560f, 622f, 130f, 16f, MaterialType.Magnetic);
            l.Spikes(480f, 619f, 36f, 20f);
            l.Checkpoint(690f, 600f);
            l.Start(80f, 600f, SphereType.Magnetic);
            l.Goal(1480f, 600f);
            O(l, 360f, 560f); O(l, 1060f, 560f); G(l, 1410f, 590f);
            S(l, 1410f, 550f, 180f, 140f, "Magnet Nook");
            list.Add(l);

            // 32 - Polarity: repel the metal box over the spike strip, then weigh the plate.
            l = LevelBuild.New("w4_32", "Polarity", 32, WorldTheme.MagneticLab, 1600f, 720f, 48f, 34f, "Repel the metal box to send it right. A field magnet in the middle can help or hinder depending on polarity.");
            Floor(l, 0f, 1600f, 630f, MaterialType.Metal);
            l.Obj(DynamicObjectKind.MetalBox, 600f, 600f, 38f, 38f, MaterialType.Metal);
            l.Spikes(820f, 619f, 80f, 20f);
            l.Magnet(900f, 560f, 170f, -1.2f);
            l.Plate(1060f, 611f, 100f, 14f, "gate", 2.2f);
            l.Door(1290f, 570f, 28f, 120f, "gate");
            l.Checkpoint(900f, 600f);
            l.Start(80f, 600f, SphereType.Magnetic, SphereType.Normal);
            l.Goal(1520f, 600f);
            O(l, 400f, 560f); O(l, 1060f, 560f); G(l, 1450f, 590f);
            S(l, 1450f, 550f, 180f, 140f, "Polarity Cache");
            list.Add(l);

            // 33 - Circuit Lab: levers and plates wired to independent circuit doors.
            l = LevelBuild.New("w4_33", "Circuit Lab", 33, WorldTheme.MagneticLab, 1620f, 720f, 50f, 36f, "Wires carry signals between channels. A lever and a weighted plate power separate doors.");
            Floor(l, 0f, 1620f, 630f, MaterialType.Metal);
            l.Lever(240f, 596f, "swA");
            l.Wire("swA", "circuitA");
            l.Obj(DynamicObjectKind.Crate, 470f, 600f, 38f, 38f);
            l.Plate(600f, 611f, 100f, 14f, "swB", 1.2f);
            l.Wire("swB", "circuitB");
            l.Door(780f, 570f, 28f, 120f, "circuitA");
            l.Spikes(950f, 619f, 38f, 20f);
            l.Laser(930f, 610f, 100f, 12f, 2.4f, 0f, 0.5f);
            l.Door(1110f, 570f, 28f, 120f, "circuitB");
            l.Checkpoint(1240f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1540f, 600f);
            O(l, 360f, 560f); O(l, 950f, 580f); G(l, 1480f, 590f);
            S(l, 1480f, 550f, 180f, 140f, "Circuit Nook");
            list.Add(l);

            // 34 - Magnetic Lift: a magnetic field lifts the ball toward the upper lab.
            l = LevelBuild.New("w4_34", "Magnetic Lift", 34, WorldTheme.MagneticLab, 1600f, 720f, 54f, 40f, "A field magnet pulls the Magnetic Ball upward. Let the field lift you to the upper lab.");
            Floor(l, 0f, 520f, 630f, MaterialType.Metal); Floor(l, 1000f, 1600f, 470f, MaterialType.Metal, 250f);
            l.Spikes(760f, 690f, 480f, 30f);
            l.Magnet(760f, 360f, 310f, 1.25f);
            l.MovingPlatform(760f, 580f, 120f, 16f, 0f, -80f, 4.0f, 0.1f, true, "", MaterialType.Magnetic);
            l.Plate(760f, 611f, 100f, 14f, "gate", 1.1f);
            l.Lever(1080f, 446f, "gate2");
            l.Door(1320f, 410f, 28f, 120f, "gate2");
            l.Checkpoint(1070f, 440f);
            l.Start(80f, 600f, SphereType.Magnetic);
            l.Goal(1530f, 440f);
            O(l, 360f, 570f); O(l, 760f, 360f); G(l, 1470f, 430f);
            S(l, 1460f, 350f, 180f, 140f, "Upper Magnetic Lab");
            list.Add(l);

            // 35 - Conductive Path: the Energy Ball phases through energy barriers and ignores electric arcs.
            l = LevelBuild.New("w4_35", "Conductive Path", 35, WorldTheme.MagneticLab, 1640f, 720f, 52f, 38f, "The Energy Ball spends charge to pass energy barriers and is immune to electric arcs. Charge on metal.");
            Floor(l, 0f, 1640f, 630f, MaterialType.Metal);
            l.EnergyBarrier(620f, 570f, 28f, 120f);
            l.EnergyBarrier(880f, 570f, 28f, 120f);
            l.Electric(1050f, 618f, 54f, 22f, 2.2f, 0f, 0.55f);
            l.Lever(1180f, 596f, "gate");
            l.Door(1380f, 570f, 28f, 120f, "gate");
            l.Checkpoint(960f, 600f);
            l.Start(80f, 600f, SphereType.Energy, SphereType.Normal);
            l.Goal(1560f, 600f);
            O(l, 450f, 560f); O(l, 760f, 560f); G(l, 1500f, 590f);
            S(l, 1500f, 550f, 180f, 140f, "Conductive Cache");
            list.Add(l);

            // 36 - Electromagnetic Crane: a strong magnet field suspends the metal box over the gap.
            l = LevelBuild.New("w4_36", "Electromagnetic Crane", 36, WorldTheme.MagneticLab, 1700f, 720f, 60f, 44f, "The crane magnet pulls metal objects and the Magnetic Ball toward the centre. Use it to carry weight across.");
            Floor(l, 0f, 420f, 630f, MaterialType.Metal); Floor(l, 1100f, 1700f, 630f, MaterialType.Metal);
            l.Spikes(780f, 690f, 660f, 30f);
            l.Obj(DynamicObjectKind.MetalBox, 300f, 600f, 38f, 38f, MaterialType.Metal);
            l.Magnet(900f, 420f, 360f, 1.35f);
            l.MovingPlatform(610f, 600f, 112f, 16f, 180f, 0f, 4.5f, 0.15f, true, "", MaterialType.Metal);
            l.Plate(1320f, 611f, 100f, 14f, "gate", 2.2f);
            l.Door(1520f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1150f, 600f);
            l.Start(80f, 600f, SphereType.Magnetic);
            l.Goal(1620f, 600f);
            O(l, 610f, 550f); O(l, 900f, 420f); G(l, 1580f, 590f);
            S(l, 1580f, 550f, 180f, 140f, "Crane Nook");
            list.Add(l);

            // 37 - Repulsion Gap: a repelling field shoves the Magnetic Ball across the spike pit.
            l = LevelBuild.New("w4_37", "Repulsion Gap", 37, WorldTheme.MagneticLab, 1620f, 720f, 54f, 40f, "A negative field repels the Magnetic Ball. Repel yourself across the gap and hold the plate.");
            Floor(l, 0f, 460f, 630f, MaterialType.Metal); Floor(l, 1040f, 1620f, 630f, MaterialType.Metal);
            l.Spikes(750f, 690f, 580f, 30f);
            l.Magnet(740f, 540f, 270f, -1.55f);
            l.MovingPlatform(690f, 590f, 116f, 16f, 150f, 0f, 4.2f, 0.2f, true, "", MaterialType.Magnetic);
            l.Plate(1180f, 611f, 100f, 14f, "gate", 1.1f);
            l.Door(1400f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1080f, 600f);
            l.Start(80f, 600f, SphereType.Magnetic);
            l.Goal(1540f, 600f);
            O(l, 690f, 540f); O(l, 1040f, 575f); G(l, 1490f, 590f);
            S(l, 1490f, 550f, 180f, 140f, "Repulsion Vault");
            list.Add(l);

            // 38 - Circuit Breaker: two levers and a plate feed three separate doors.
            l = LevelBuild.New("w4_38", "Circuit Breaker", 38, WorldTheme.MagneticLab, 1740f, 720f, 58f, 44f, "Every door listens to its own channel. Wire the levers, carry the crate to the plate and keep moving.");
            Floor(l, 0f, 1740f, 630f, MaterialType.Metal);
            l.Lever(240f, 596f, "a");
            l.Lever(460f, 596f, "b");
            l.Wire("a", "s1"); l.Wire("b", "s2");
            l.Door(820f, 570f, 28f, 120f, "s1");
            l.Spikes(980f, 619f, 38f, 20f);
            l.Door(1100f, 570f, 28f, 120f, "s2");
            l.Obj(DynamicObjectKind.Crate, 650f, 600f, 38f, 38f);
            l.Plate(1300f, 611f, 100f, 14f, "s3", 1.2f);
            l.Wire("s3", "s4");
            l.Door(1520f, 570f, 28f, 120f, "s4");
            l.Checkpoint(1220f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1660f, 600f);
            O(l, 360f, 560f); O(l, 980f, 580f); G(l, 1600f, 590f);
            S(l, 1600f, 550f, 180f, 140f, "Breaker Room");
            list.Add(l);

            // 39 - Magnetic Foundry: gear lift, belt and magnet-driven metal box plate.
            l = LevelBuild.New("w4_39", "Magnetic Foundry", 39, WorldTheme.MagneticLab, 1800f, 720f, 66f, 50f, "Chain the gear lift, the conveyor and the magnetic crane to feed the final metal plate.");
            Floor(l, 0f, 420f, 630f, MaterialType.Metal); Floor(l, 1220f, 1800f, 630f, MaterialType.Metal);
            l.Spikes(810f, 690f, 560f, 30f);
            l.Gear(210f, 540f, 40f, 80f, 4f, true, "").Channel = "g";
            l.Wire("g", "lift");
            l.Hydraulic(680f, 600f, 130f, 16f, 0f, -94f, 88f, "lift");
            l.Box(1030f, 620f, 160f, 16f, MaterialType.Metal);
            l.Conveyor(1030f, 612f, 160f, 14f, 165f, 1f);
            l.Fan(880f, 520f, 130f, 150f, 1f, 0f, 1.05f);
            l.Obj(DynamicObjectKind.MetalBox, 1280f, 600f, 38f, 38f, MaterialType.Metal);
            l.Plate(1420f, 611f, 100f, 14f, "gate", 2.2f);
            l.Door(1600f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1260f, 600f);
            l.Start(80f, 600f, SphereType.Magnetic);
            l.Goal(1720f, 600f);
            O(l, 440f, 560f); O(l, 1030f, 550f); G(l, 1680f, 590f);
            S(l, 1680f, 550f, 180f, 140f, "Foundry Cache");
            list.Add(l);

            // 40 - Lab Escape: Magnetic and Energy spheres, energy barrier, hidden key and magnet gap.
            l = LevelBuild.New("w4_40", "Lab Escape", 40, WorldTheme.MagneticLab, 1900f, 720f, 78f, 58f, "Switch spheres with Q. The Energy Ball passes the barrier; the Magnetic Ball crosses the crane gap.");
            Floor(l, 0f, 480f, 630f, MaterialType.Metal); Floor(l, 1000f, 1900f, 630f, MaterialType.Metal);
            l.Spikes(740f, 680f, 500f, 30f);
            l.Magnet(740f, 530f, 260f, 1.1f);
            l.MovingPlatform(620f, 600f, 112f, 16f, 165f, 0f, 4.2f, 0.1f, true, "", MaterialType.Magnetic);
            l.Obj(DynamicObjectKind.MetalBox, 300f, 600f, 38f, 38f, MaterialType.Metal);
            l.EnergyBarrier(1140f, 570f, 28f, 120f);
            l.Lever(1380f, 596f, "gate");
            l.Door(1600f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1050f, 600f);
            l.Start(80f, 600f, SphereType.Magnetic, SphereType.Energy);
            l.Goal(1810f, 600f, 1);
            K(l, 1230f, 600f); O(l, 620f, 550f); O(l, 1050f, 560f); G(l, 1740f, 590f);
            S(l, 1740f, 550f, 180f, 140f, "Lab Reliquary");
            list.Add(l);
        }
    }
}
