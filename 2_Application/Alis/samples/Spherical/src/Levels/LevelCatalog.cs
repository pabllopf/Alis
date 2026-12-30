// --------------------------------------------------------------------------
//  File:LevelCatalog.cs
//  Alis: SPHERICAL - hand-authored 50 level campaign catalogue, worlds and sandbox template
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The level catalog class
    /// </summary>
    public static partial class LevelCatalog
    {
        /// <summary>
        /// The all
        /// </summary>
        private static List<SphericalLevelDef> _all;

        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<SphericalLevelDef> All
        {
            get
            {
                if (_all == null) _all = BuildAll();
                return _all;
            }
        }

        /// <summary>
        /// Gets the campaign index
        /// </summary>
        /// <param name="campaignIndex">The campaign index</param>
        /// <returns>The spherical level def</returns>
        public static SphericalLevelDef Get(int campaignIndex)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].CampaignIndex == campaignIndex) return All[i];
            return All.Count > 0 ? All[Math.Max(0, Math.Min(All.Count - 1, campaignIndex - 1))] : null;
        }

        /// <summary>
        /// Gets the by id using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The spherical level def</returns>
        public static SphericalLevelDef GetById(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return All[i];
            return null;
        }

        /// <summary>
        /// Fors the world using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>A list of spherical level def</returns>
        public static List<SphericalLevelDef> ForWorld(WorldTheme theme)
        {
            return All.Where(l => l.Theme == theme).OrderBy(l => l.CampaignIndex).ToList();
        }

        /// <summary>
        /// Worlds the name using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The string</returns>
        public static string WorldName(WorldTheme theme)
        {
            switch (theme)
            {
                case WorldTheme.IndustrialComplex: return "INDUSTRIAL COMPLEX";
                case WorldTheme.FrozenDomain: return "FROZEN DOMAIN";
                case WorldTheme.MagneticLab: return "MAGNETIC LAB";
                case WorldTheme.GravityCore: return "GRAVITY CORE";
                default: return "GREEN VALLEY";
            }
        }

        /// <summary>
        /// Worlds the background using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The string</returns>
        public static string WorldBackground(WorldTheme theme)
        {
            switch (theme)
            {
                case WorldTheme.IndustrialComplex: return "Backgrounds/bg_industrial.bmp";
                case WorldTheme.FrozenDomain: return "Backgrounds/bg_frozen.bmp";
                case WorldTheme.MagneticLab: return "Backgrounds/bg_magnetic.bmp";
                case WorldTheme.GravityCore: return "Backgrounds/bg_gravity.bmp";
                default: return "Backgrounds/bg_valley.bmp";
            }
        }

        /// <summary>
        /// Worlds the music using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The string</returns>
        public static string WorldMusic(WorldTheme theme)
        {
            switch (theme)
            {
                case WorldTheme.IndustrialComplex: return "Audio/music_industrial.wav";
                case WorldTheme.FrozenDomain: return "Audio/music_frozen.wav";
                case WorldTheme.MagneticLab: return "Audio/music_magnetic.wav";
                case WorldTheme.GravityCore: return "Audio/music_gravity.wav";
                default: return "Audio/music_valley.wav";
            }
        }

        /// <summary>
        /// Builds the all
        /// </summary>
        /// <returns>The list</returns>
        private static List<SphericalLevelDef> BuildAll()
        {
            List<SphericalLevelDef> list = new List<SphericalLevelDef>();
            BuildWorld1(list); BuildWorld2(list); BuildWorld3(list); BuildWorld4(list); BuildWorld5(list);
            return list;
        }

        // Shared authoring helpers keep the 50 hand-designed definitions readable.
        /// <summary>
        /// Floors the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="x0">The </param>
        /// <param name="x1">The </param>
        /// <param name="top">The top</param>
        /// <param name="mat">The mat</param>
        /// <param name="thickness">The thickness</param>
        private static void Floor(SphericalLevelDef l, float x0, float x1, float top = 630f, MaterialType mat = MaterialType.Stone, float thickness = 90f)
        {
            if (x1 - x0 <= 1f) return;
            l.Box((x0 + x1) * 0.5f, top + thickness * 0.5f, x1 - x0, thickness, mat);
        }

        /// <summary>
        /// Walls the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="x">The </param>
        /// <param name="yTop">The top</param>
        /// <param name="yBottom">The bottom</param>
        /// <param name="width">The width</param>
        /// <param name="mat">The mat</param>
        private static void Wall(SphericalLevelDef l, float x, float yTop, float yBottom, float width = 28f, MaterialType mat = MaterialType.Stone)
        {
            l.Box(x, (yTop + yBottom) * 0.5f, width, yBottom - yTop, mat);
        }

        /// <summary>
        /// Ramps the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="width">The width</param>
        /// <param name="angleDeg">The angle deg</param>
        /// <param name="mat">The mat</param>
        private static void Ramp(SphericalLevelDef l, float cx, float cy, float width, float angleDeg, MaterialType mat = MaterialType.Wood)
        {
            l.AddBox(cx, cy, width, 18f, mat, angleDeg, "ramp");
        }

        /// <summary>
        /// Oes the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The int</returns>
        private static int O(SphericalLevelDef l, float x, float y) => l.Pickup(PickupKind.EnergyOrb, x, y);
        /// <summary>
        /// Ks the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The int</returns>
        private static int K(SphericalLevelDef l, float x, float y) => l.Pickup(PickupKind.HiddenKey, x, y);
        /// <summary>
        /// Gs the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The int</returns>
        private static int G(SphericalLevelDef l, float x, float y) => l.Pickup(PickupKind.GoldenSphere, x, y);
        /// <summary>
        /// Ses the l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="name">The name</param>
        private static void S(SphericalLevelDef l, float cx, float cy, float w, float h, string name = "Secret Chamber") => l.Secret(cx, cy, w, h, name);

        /// <summary>
        /// Creates the sandbox
        /// </summary>
        /// <returns>The </returns>
        public static SphericalLevelDef CreateSandbox()
        {
            SphericalLevelDef l = LevelBuild.New("sandbox", "Physics Sandbox", 0, WorldTheme.GreenValley, 1600f, 900f, 60f, 45f, "Place mechanisms, objects and spheres from the palette. Physics is live.");
            l.IsCustom = true;
            Floor(l, 0f, 1600f, 760f);
            Wall(l, 20f, 120f, 760f, 40f); Wall(l, 1580f, 120f, 760f, 40f);
            l.Start(120f, 720f, SphereType.Normal, SphereType.Heavy, SphereType.Bouncy, SphereType.Ice, SphereType.Magnetic, SphereType.Fire, SphereType.Energy);
            l.Goal(1480f, 720f);
            l.Obj(DynamicObjectKind.Crate, 420f, 720f);
            l.Obj(DynamicObjectKind.Barrel, 520f, 720f);
            l.Obj(DynamicObjectKind.Weight, 620f, 720f);
            l.Obj(DynamicObjectKind.MetalBox, 720f, 720f);
            l.Obj(DynamicObjectKind.Boulder, 820f, 720f);
            l.Obj(DynamicObjectKind.FrozenBlock, 920f, 720f);
            l.Obj(DynamicObjectKind.SecondarySphere, 1020f, 720f);
            Ramp(l, 1160f, 720f, 220f, -18f);
            Ramp(l, 1160f, 720f, 220f, 18f);
            l.MovingPlatform(1180f, 560f, 140f, 18f, 160f, 0f, 4f);
            l.Gear(350f, 580f, 40f, 60f, 4f, false);
            l.Fan(1360f, 560f, 120f, 160f, 0f, -1f, 0.9f);
            l.Magnet(1340f, 420f, 180f, 0.8f);
            l.Conveyor(1100f, 752f, 220f, 16f, 150f, -1f);
            l.Spring(900f, 748f, 54f, 16f, 0f, -1f, 540f);
            l.Saw(1300f, 700f, 26f, 120f, 0f, -120f, 3.6f);
            l.Spikes(1400f, 748f, 60f);
            l.Plate(300f, 748f, 90f, 16f, "gate");
            l.Door(1500f, 700f, 28f, 120f, "gate");
            l.Wire("gate", "door");
            O(l, 300f, 680f); K(l, 1360f, 500f); G(l, 1100f, 460f);
            return l;
        }
    }
}
