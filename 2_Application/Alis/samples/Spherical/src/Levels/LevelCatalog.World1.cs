// --------------------------------------------------------------------------
//  File:LevelCatalog.World1.cs
//  Alis: SPHERICAL - World 1 GREEN VALLEY: rolling, ramps, pressure plates, wooden platforms, springs, pulleys and ruins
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
        /// Builds the world 1 using the specified list
        /// </summary>
        /// <param name="list">The list</param>
        private static void BuildWorld1(System.Collections.Generic.List<SphericalLevelDef> list)
        {
            SphericalLevelDef l;

            // 1 - First Roll: inertia, gentle ramp, lever door and a first jump over spikes.
            l = LevelBuild.New("w1_01", "First Roll", 1, WorldTheme.GreenValley, 1280f, 720f, 26f, 18f, "Roll with A/D. Build momentum, jump with Space and press E at the lever to open the gate.");
            Floor(l, 0f, 1280f);
            Ramp(l, 390f, 610f, 170f, -7f, MaterialType.Wood);
            l.Box(750f, 600f, 130f, 20f, MaterialType.Wood);
            l.Spikes(880f, 619f, 44f, 22f);
            l.Lever(620f, 596f, "gate", false, "");
            l.Door(1030f, 570f, 28f, 120f, "gate");
            l.Obj(DynamicObjectKind.Crate, 300f, 600f);
            l.Start(90f, 600f, SphereType.Normal);
            l.Goal(1190f, 600f);
            O(l, 750f, 555f); O(l, 520f, 610f); G(l, 200f, 520f);
            S(l, 180f, 490f, 170f, 130f, "Mossy Nook");
            list.Add(l);

            // 2 - Inertia Hill: water gap, horizontal moving platform and a crate on a weight plate.
            l = LevelBuild.New("w1_02", "Inertia Hill", 2, WorldTheme.GreenValley, 1400f, 720f, 32f, 22f, "Push the crate onto the pressure plate. The moving platform carries you across the water.");
            Floor(l, 0f, 520f); Floor(l, 880f, 1400f);
            l.Water(700f, 690f, 360f, 90f);
            l.MovingPlatform(680f, 600f, 116f, 16f, 200f, 0f, 4.6f, 0.1f, true, "", MaterialType.Wood);
            l.Plate(440f, 611f, 90f, 14f, "bridge", 1.2f);
            l.Door(1120f, 570f, 28f, 120f, "bridge");
            l.Obj(DynamicObjectKind.Crate, 240f, 600f, 36f, 36f, MaterialType.Wood);
            l.Start(90f, 600f, SphereType.Normal);
            l.Goal(1310f, 600f);
            O(l, 680f, 550f); O(l, 1000f, 585f); G(l, 1260f, 590f);
            S(l, 1240f, 560f, 190f, 140f, "Under the Bridge");
            list.Add(l);

            // 3 - Bridge of Planks: spike pit, wooden moving span and a secret ledge.
            l = LevelBuild.New("w1_03", "Bridge of Planks", 3, WorldTheme.GreenValley, 1500f, 720f, 34f, 24f, "Check the timing of the wooden lift. The spikes below do not forgive a careless jump.");
            Floor(l, 0f, 420f); Floor(l, 1020f, 1500f);
            l.Spikes(720f, 670f, 520f, 30f);
            l.Box(530f, 610f, 110f, 16f, MaterialType.Wood);
            l.MovingPlatform(720f, 610f, 116f, 16f, 0f, -90f, 4.0f, 0.2f, true, "", MaterialType.Wood);
            l.Lever(240f, 596f, "gate");
            l.Door(1160f, 570f, 28f, 120f, "gate");
            l.Box(120f, 560f, 96f, 16f, MaterialType.Wood);
            l.Box(240f, 505f, 96f, 16f, MaterialType.Wood);
            l.Obj(DynamicObjectKind.Barrel, 350f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1400f, 600f);
            O(l, 720f, 520f); O(l, 1080f, 585f); G(l, 240f, 470f);
            S(l, 230f, 480f, 190f, 130f, "Plank Loft");
            list.Add(l);

            // 4 - Spring Meadow: spring launch to the high meadow, checkpoint and lever door.
            l = LevelBuild.New("w1_04", "Spring Meadow", 4, WorldTheme.GreenValley, 1480f, 720f, 38f, 27f, "A spring pad launches you high. Hold Jump to go higher and land on the raised meadow.");
            Floor(l, 0f, 560f); Floor(l, 780f, 1480f);
            l.Water(670f, 690f, 220f, 90f);
            l.Spring(500f, 618f, 60f, 16f, 0f, -1f, 660f, 0.35f);
            l.Box(690f, 505f, 190f, 18f, MaterialType.Stone);
            l.Box(950f, 585f, 80f, 18f, MaterialType.Gel);
            l.Lever(880f, 596f, "gate");
            l.Door(1200f, 570f, 28f, 120f, "gate");
            l.Checkpoint(850f, 600f);
            l.Start(90f, 600f, SphereType.Normal);
            l.Goal(1410f, 600f);
            O(l, 690f, 455f); O(l, 1010f, 545f); G(l, 1330f, 590f);
            S(l, 1290f, 560f, 180f, 140f, "Clover Alcove");
            list.Add(l);

            // 5 - Rolling Stones: boulder, slope and heavy pressure plate.
            l = LevelBuild.New("w1_05", "Rolling Stones", 5, WorldTheme.GreenValley, 1480f, 720f, 42f, 30f, "Use the slope and the boulder to weigh down the plate. Heavy objects keep their momentum.");
            Floor(l, 0f, 1480f);
            l.Box(180f, 565f, 360f, 24f, MaterialType.Stone);
            Ramp(l, 500f, 590f, 220f, 15f, MaterialType.Stone);
            l.Box(560f, 480f, 120f, 18f, MaterialType.Stone);
            l.Obj(DynamicObjectKind.Boulder, 240f, 520f, 40f, 40f, MaterialType.Stone);
            l.Plate(900f, 611f, 100f, 14f, "gate", 2.4f);
            l.Box(1040f, 622f, 130f, 16f, MaterialType.Sand);
            l.Door(1140f, 570f, 28f, 120f, "gate");
            l.Checkpoint(660f, 600f);
            l.Spikes(720f, 620f, 38f, 18f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1390f, 610f);
            O(l, 560f, 435f); O(l, 1020f, 585f); G(l, 1240f, 480f);
            S(l, 1240f, 490f, 180f, 130f, "Stone Hollow");
            list.Add(l);

            // 6 - Windmill Lake: two moving platforms over a lake and a timed jump.
            l = LevelBuild.New("w1_06", "Windmill Lake", 6, WorldTheme.GreenValley, 1560f, 720f, 44f, 32f, "Two platforms move in different directions. Wait for the vertical lift before committing.");
            Floor(l, 0f, 480f); Floor(l, 1000f, 1560f);
            l.Water(740f, 690f, 520f, 90f);
            l.MovingPlatform(570f, 600f, 116f, 16f, 150f, 0f, 5.0f, 0f, true, "", MaterialType.Wood);
            l.MovingPlatform(830f, 590f, 108f, 16f, 0f, -76f, 4.0f, 0.25f, true, "", MaterialType.Wood);
            l.Lever(220f, 596f, "gate");
            l.Door(1160f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1060f, 600f);
            l.Obj(DynamicObjectKind.Crate, 330f, 600f);
            l.Start(90f, 600f, SphereType.Normal);
            l.Goal(1470f, 600f);
            O(l, 570f, 545f); O(l, 830f, 500f); G(l, 1370f, 590f);
            S(l, 1320f, 560f, 180f, 140f, "Reed Cache");
            list.Add(l);

            // 7 - Seesaw Grove: wooden seesaw bridge, spikes below and a rotating saw.
            l = LevelBuild.New("w1_07", "Seesaw Grove", 7, WorldTheme.GreenValley, 1500f, 720f, 46f, 34f, "The wooden seesaw tips with your weight. Cross it while keeping momentum.");
            Floor(l, 0f, 420f); Floor(l, 980f, 1500f);
            l.Spikes(700f, 670f, 540f, 30f);
            l.Seesaw(640f, 600f, 280f, 16f, 15f);
            l.MovingPlatform(880f, 600f, 108f, 16f, 120f, 0f, 4.2f, 0.15f, true, "", MaterialType.Wood);
            l.Lever(170f, 596f, "gate");
            l.Door(1180f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1000f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1410f, 600f);
            O(l, 640f, 545f); O(l, 1000f, 560f); G(l, 1320f, 590f);
            S(l, 1280f, 560f, 190f, 140f, "Root Hollow");
            list.Add(l);

            // 8 - Pulley Falls: counterweight pulley platform with crate/weight.
            l = LevelBuild.New("w1_08", "Pulley Falls", 8, WorldTheme.GreenValley, 1560f, 720f, 50f, 37f, "A pulley trades height between two platforms. Add weight to one side and watch the other rise.");
            Floor(l, 0f, 440f); Floor(l, 1000f, 1560f);
            l.Spikes(720f, 670f, 540f, 30f);
            l.Pulley(590f, 590f, 124f, 16f, 860f, 510f, 90f, 72f);
            l.Obj(DynamicObjectKind.Weight, 270f, 600f, 44f, 36f, MaterialType.Metal);
            l.Obj(DynamicObjectKind.Crate, 340f, 600f, 36f, 36f, MaterialType.Wood);
            l.Lever(1080f, 596f, "gate");
            l.Door(1280f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1030f, 600f);
            l.Start(90f, 600f, SphereType.Normal);
            l.Goal(1470f, 600f);
            O(l, 590f, 535f); O(l, 860f, 455f); G(l, 1370f, 590f);
            S(l, 1330f, 560f, 180f, 140f, "Pulley Cache");
            list.Add(l);

            // 9 - Moving Ruins: horizontal, vertical and rotating wooden platforms.
            l = LevelBuild.New("w1_09", "Moving Ruins", 9, WorldTheme.GreenValley, 1640f, 720f, 54f, 40f, "Three different platform motions guard the ruins. Rotating platforms sweep anything standing on them.");
            Floor(l, 0f, 320f); Floor(l, 1400f, 1640f);
            l.Spikes(860f, 680f, 560f, 30f);
            l.MovingPlatform(470f, 600f, 116f, 16f, 140f, 0f, 4.0f, 0f, true, "", MaterialType.Stone);
            l.MovingPlatform(800f, 575f, 116f, 16f, 0f, -88f, 4.4f, 0.2f, true, "", MaterialType.Wood);
            l.Rotating(1080f, 560f, 180f, 16f, 42f, "", true, MaterialType.Wood);
            l.Lever(160f, 596f, "gate");
            l.Door(1500f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1280f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1580f, 600f);
            O(l, 470f, 545f); O(l, 800f, 470f); G(l, 1350f, 580f);
            S(l, 1540f, 520f, 180f, 130f, "Ruined Vault");
            list.Add(l);

            // 10 - Valley Guardian: spring key, water gap, plate crate and sequential doors.
            l = LevelBuild.New("w1_10", "Valley Guardian", 10, WorldTheme.GreenValley, 1800f, 720f, 68f, 50f, "Find the hidden key, push the crate onto the plate and defeat both gates to leave Green Valley.");
            Floor(l, 0f, 520f); Floor(l, 900f, 1800f);
            l.Water(710f, 690f, 380f, 90f);
            l.Spring(430f, 618f, 60f, 16f, 0f, -1f, 660f, 0.35f);
            l.Box(520f, 470f, 170f, 18f, MaterialType.Stone);
            l.MovingPlatform(720f, 575f, 114f, 16f, 0f, -92f, 4.2f, 0.1f, true, "", MaterialType.Wood);
            l.Plate(1080f, 611f, 100f, 14f, "gate", 1.35f);
            l.Obj(DynamicObjectKind.Crate, 980f, 600f);
            l.Lever(1340f, 596f, "gate2");
            l.Door(1230f, 570f, 28f, 120f, "gate");
            l.Door(1570f, 570f, 28f, 120f, "gate2");
            l.Checkpoint(1300f, 600f);
            l.Start(80f, 600f, SphereType.Normal, SphereType.Bouncy);
            l.Goal(1710f, 600f, 1);
            K(l, 590f, 425f); O(l, 720f, 520f); O(l, 1120f, 580f); G(l, 1640f, 590f);
            S(l, 1620f, 560f, 190f, 140f, "Guardian Reliquary");
            list.Add(l);
        }
    }
}
