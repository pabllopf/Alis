// --------------------------------------------------------------------------
//  File:LevelCatalog.World3.cs
//  Alis: SPHERICAL - World 3 FROZEN DOMAIN: ice friction, thin ice, frozen blocks, fire melting and wind currents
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
        /// Builds the world 3 using the specified list
        /// </summary>
        /// <param name="list">The list</param>
        private static void BuildWorld3(System.Collections.Generic.List<SphericalLevelDef> list)
        {
            SphericalLevelDef l;

            // 21 - First Slide: learn low friction on the ice sheet with the Ice Ball.
            l = LevelBuild.New("w3_21", "First Slide", 21, WorldTheme.FrozenDomain, 1500f, 720f, 36f, 26f, "Ice has almost no friction. The Ice Ball slides far; plan your braking early.");
            Floor(l, 0f, 1500f, 630f, MaterialType.Ice);
            Ramp(l, 480f, 606f, 160f, -6f, MaterialType.Ice);
            l.Spikes(720f, 619f, 38f, 20f);
            l.Lever(920f, 596f, "gate");
            l.Door(1220f, 570f, 28f, 120f, "gate");
            l.Checkpoint(840f, 600f);
            l.Start(80f, 600f, SphereType.Ice);
            l.Goal(1410f, 600f);
            O(l, 480f, 560f); O(l, 820f, 590f); G(l, 1340f, 590f);
            S(l, 1340f, 560f, 180f, 140f, "Frost Nook");
            list.Add(l);

            // 22 - Thin Ice: fragile ice tiles over a spike pit.
            l = LevelBuild.New("w3_22", "Thin Ice", 22, WorldTheme.FrozenDomain, 1560f, 720f, 42f, 30f, "Thin ice shatters on hard impacts. Cross carefully or jump between the solid sections.");
            Floor(l, 0f, 420f, 630f, MaterialType.Stone); Floor(l, 900f, 1560f, 630f, MaterialType.Stone);
            l.Spikes(660f, 690f, 500f, 30f);
            l.IceBlock(520f, 612f, 78f, 22f, false, "", true);
            l.IceBlock(620f, 612f, 78f, 22f, false, "", true);
            l.IceBlock(720f, 612f, 78f, 22f, false, "", true);
            l.IceBlock(820f, 612f, 78f, 22f, false, "", true);
            l.Lever(200f, 596f, "gate");
            l.Door(1200f, 570f, 28f, 120f, "gate");
            l.Checkpoint(980f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1480f, 600f);
            O(l, 520f, 565f); O(l, 820f, 560f); G(l, 1400f, 590f);
            S(l, 1400f, 540f, 180f, 140f, "Under Ice Cache");
            list.Add(l);

            // 23 - Frozen Falls: ice ledges, two moving platforms and a saw.
            l = LevelBuild.New("w3_23", "Frozen Falls", 23, WorldTheme.FrozenDomain, 1560f, 720f, 46f, 34f, "Ice platforms are slippery; moving platforms are reliable. Avoid the ice saw.");
            Floor(l, 0f, 420f, 630f, MaterialType.Ice); Floor(l, 1120f, 1560f, 630f, MaterialType.Ice);
            l.Spikes(780f, 690f, 420f, 30f);
            l.MovingPlatform(560f, 585f, 120f, 16f, 170f, 0f, 4.0f, 0f, true, "", MaterialType.Ice);
            l.MovingPlatform(880f, 570f, 120f, 16f, 0f, -95f, 4.4f, 0.25f, true, "", MaterialType.Ice);
            l.Saw(700f, 520f, 24f, 140f, 0f, 0f, 3f, 0f);
            l.Lever(160f, 596f, "gate");
            l.Door(1360f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1180f, 600f);
            l.Start(80f, 600f, SphereType.Normal);
            l.Goal(1480f, 600f);
            O(l, 560f, 530f); O(l, 880f, 470f); G(l, 1400f, 590f);
            S(l, 1390f, 550f, 180f, 140f, "Frozen Falls Niche");
            list.Add(l);

            // 24 - Meltpoint: Fire Ball melts ice walls and walks through fire.
            l = LevelBuild.New("w3_24", "Meltpoint", 24, WorldTheme.FrozenDomain, 1600f, 720f, 44f, 32f, "The Fire Ball melts meltable ice on contact, ignores fire hazards and ignites thermal plates.");
            Floor(l, 0f, 1600f, 630f, MaterialType.Stone);
            l.IceBlock(620f, 590f, 48f, 80f, true, "", true);
            l.IceBlock(760f, 570f, 48f, 120f, true, "", true);
            l.Fire(930f, 615f, 76f, 30f);
            l.Obj(DynamicObjectKind.Crate, 830f, 600f);
            l.Plate(1040f, 611f, 100f, 14f, "gate", 1.2f);
            l.Door(1320f, 570f, 28f, 120f, "gate");
            l.Checkpoint(600f, 600f);
            l.Start(80f, 600f, SphereType.Fire, SphereType.Normal);
            l.Goal(1510f, 600f);
            O(l, 420f, 560f); O(l, 1060f, 560f); G(l, 1430f, 590f);
            S(l, 1430f, 550f, 180f, 140f, "Warm Hollow");
            list.Add(l);

            // 25 - Wind Tunnel: two fans push the ball across slippery ice islands.
            l = LevelBuild.New("w3_25", "Wind Tunnel", 25, WorldTheme.FrozenDomain, 1680f, 720f, 48f, 36f, "Fans push everything in their current. Ride the airflow over the ice islands.");
            Floor(l, 0f, 420f, 630f, MaterialType.Ice); Floor(l, 1080f, 1680f, 630f, MaterialType.Ice);
            l.Spikes(760f, 690f, 600f, 30f);
            l.Box(520f, 600f, 110f, 16f, MaterialType.Ice);
            l.Box(780f, 585f, 110f, 16f, MaterialType.Ice);
            l.Fan(600f, 520f, 150f, 150f, 1f, 0f, 1.05f);
            l.Fan(930f, 520f, 160f, 150f, 1f, 0f, 1.15f);
            l.Lever(1140f, 596f, "gate");
            l.Door(1400f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1160f, 600f);
            l.Start(80f, 600f, SphereType.Normal, SphereType.Ice);
            l.Goal(1590f, 600f);
            O(l, 520f, 550f); O(l, 930f, 520f); G(l, 1510f, 590f);
            S(l, 1510f, 560f, 180f, 140f, "Windward Nook");
            list.Add(l);

            // 26 - Ice Vault: melt the vault wall, find the key and clear the crystal door.
            l = LevelBuild.New("w3_26", "Ice Vault", 26, WorldTheme.FrozenDomain, 1640f, 720f, 52f, 38f, "Switch to Fire to melt the ice wall, grab the hidden key and escape through both doors.");
            Floor(l, 0f, 1640f, 630f, MaterialType.Ice);
            l.Box(300f, 629f, 240f, 22f, MaterialType.Stone);
            l.IceBlock(620f, 580f, 42f, 100f, true, "", true);
            l.CrystalBlock(900f, 580f, 40f, 100f, true);
            l.Spikes(520f, 619f, 40f, 20f);
            l.Lever(160f, 596f, "gate");
            l.Door(1320f, 570f, 28f, 120f, "gate");
            l.Checkpoint(700f, 600f);
            l.Start(80f, 600f, SphereType.Normal, SphereType.Fire);
            l.Goal(1540f, 600f, 1);
            K(l, 760f, 600f); O(l, 420f, 590f); O(l, 1000f, 590f); G(l, 1450f, 590f);
            S(l, 1440f, 550f, 180f, 140f, "Frozen Reliquary");
            list.Add(l);

            // 27 - Chill Reservoir: frozen lake with vertical lift and a wind crossing.
            l = LevelBuild.New("w3_27", "Chill Reservoir", 27, WorldTheme.FrozenDomain, 1680f, 720f, 54f, 40f, "Use the vertical lift and the airflow over the reservoir; the water is lethal.");
            Floor(l, 0f, 440f, 630f, MaterialType.Ice); Floor(l, 1160f, 1680f, 630f, MaterialType.Ice);
            l.Water(800f, 690f, 720f, 80f);
            l.Box(540f, 600f, 120f, 16f, MaterialType.Ice);
            l.MovingPlatform(770f, 580f, 120f, 16f, 0f, -100f, 4.2f, 0.1f, true, "", MaterialType.Ice);
            l.Fan(970f, 560f, 140f, 160f, 1f, 0f, 1.0f);
            l.Lever(1220f, 596f, "gate");
            l.Door(1460f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1200f, 600f);
            l.Start(80f, 600f, SphereType.Normal, SphereType.Ice);
            l.Goal(1590f, 600f);
            O(l, 540f, 550f); O(l, 770f, 480f); G(l, 1540f, 590f);
            S(l, 1540f, 560f, 180f, 140f, "Reservoir Cache");
            list.Add(l);

            // 28 - Frozen Gear: a motor gear raises the lift across a conveyor belt.
            l = LevelBuild.New("w3_28", "Frozen Gear", 28, WorldTheme.FrozenDomain, 1700f, 720f, 56f, 42f, "The gear circuit raises the hydraulic bridge. The conveyor helps carry the crate to the plate.");
            Floor(l, 0f, 1700f, 630f, MaterialType.Ice);
            l.Gear(340f, 540f, 42f, 90f, 4f, true, "").Channel = "g";
            l.Wire("g", "lift");
            l.Hydraulic(760f, 595f, 130f, 16f, 0f, -110f, 86f, "lift");
            l.Conveyor(1020f, 621f, 180f, 16f, 150f, 1f);
            l.Obj(DynamicObjectKind.Crate, 880f, 600f, 38f, 38f);
            l.Plate(1320f, 611f, 100f, 14f, "gate", 1.2f);
            l.Door(1470f, 570f, 28f, 120f, "gate");
            l.Spikes(560f, 619f, 40f, 20f);
            l.Checkpoint(930f, 600f);
            l.Start(80f, 600f, SphereType.Ice, SphereType.Normal);
            l.Goal(1600f, 600f);
            O(l, 340f, 480f); O(l, 760f, 460f); G(l, 1550f, 590f);
            S(l, 1550f, 550f, 180f, 140f, "Gear Icebox");
            list.Add(l);

            // 29 - Glacier Crush: falling blocks, a crusher and breakable ice.
            l = LevelBuild.New("w3_29", "Glacier Crush", 29, WorldTheme.FrozenDomain, 1680f, 720f, 60f, 45f, "Watch falling blocks and the crusher. Use Fire to melt the ice wall and the crate to hold the plate.");
            Floor(l, 0f, 1680f, 630f, MaterialType.Stone);
            l.Falling(620f, 250f, 70f, 70f, 3.4f, 0f, 300f);
            l.Crusher(980f, 360f, 100f, 70f, 0f, 170f, 3.8f, 0.2f);
            l.IceBlock(800f, 590f, 42f, 80f, true, "", true);
            l.Spikes(400f, 619f, 40f, 20f);
            l.Obj(DynamicObjectKind.Crate, 1100f, 600f, 38f, 38f);
            l.Plate(1220f, 611f, 100f, 14f, "gate", 1.4f);
            l.Door(1480f, 570f, 28f, 120f, "gate");
            l.Checkpoint(700f, 600f);
            l.Start(80f, 600f, SphereType.Normal, SphereType.Fire);
            l.Goal(1610f, 600f);
            O(l, 520f, 560f); O(l, 980f, 560f); G(l, 1560f, 590f);
            S(l, 1550f, 550f, 180f, 140f, "Glacier Cache");
            list.Add(l);

            // 30 - Frost Escape: ice slide, fan, gear lift, hidden key and lever door.
            l = LevelBuild.New("w3_30", "Frost Escape", 30, WorldTheme.FrozenDomain, 1900f, 720f, 74f, 56f, "Combine the ice slide, fan jump, gear-driven lift and hidden key to leave the Frozen Domain.");
            Floor(l, 0f, 420f, 630f, MaterialType.Ice); Floor(l, 1280f, 1900f, 630f, MaterialType.Ice);
            l.Spikes(1020f, 690f, 360f, 30f);
            l.Box(520f, 600f, 110f, 16f, MaterialType.Ice);
            l.MovingPlatform(720f, 585f, 110f, 16f, 125f, 0f, 4.0f, 0.1f, true, "", MaterialType.Ice);
            l.Fan(1030f, 540f, 140f, 150f, 1f, 0f, 1.1f);
            l.Gear(230f, 540f, 38f, 82f, 4f, true, "").Channel = "g";
            l.Wire("g", "lift");
            l.Hydraulic(1130f, 600f, 130f, 16f, 0f, -140f, 100f, "lift");
            l.Box(1130f, 460f, 150f, 18f, MaterialType.Ice);
            l.Lever(1380f, 596f, "gate");
            l.Door(1600f, 570f, 28f, 120f, "gate");
            l.Checkpoint(1310f, 600f);
            l.Start(80f, 600f, SphereType.Normal, SphereType.Fire, SphereType.Ice);
            l.Goal(1810f, 600f, 1);
            K(l, 1130f, 420f); O(l, 520f, 550f); O(l, 830f, 520f); G(l, 1720f, 590f);
            S(l, 1710f, 550f, 180f, 140f, "Frost Reliquary");
            list.Add(l);
        }
    }
}
