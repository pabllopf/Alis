// --------------------------------------------------------------------------
//  File:Levels.cs
//  Alis: NEON RAMPAGE - five playable zones, arena waves, props and ambient data
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>One delayed enemy spawn definition.</summary>
    public sealed class EnemySpawnDef
    {
        /// <summary>Gets or sets the enemy archetype.</summary>
        public EnemyKind Kind { get; set; }

        /// <summary>Gets or sets the spawn side (-1 left edge, +1 right edge).</summary>
        public int Side { get; set; } = 1;

        /// <summary>Gets or sets the offset from the arena edge.</summary>
        public float EdgeOffset { get; set; } = 90f;

        /// <summary>Gets or sets the depth offset from the lane center.</summary>
        public float LaneOffset { get; set; }

        /// <summary>Gets or sets the spawn delay in seconds.</summary>
        public float Delay { get; set; }
    }

    /// <summary>One wave inside an arena encounter.</summary>
    public sealed class WaveDef
    {
        /// <summary>Gets or sets the spawns in this wave.</summary>
        public List<EnemySpawnDef> Spawns { get; set; } = new List<EnemySpawnDef>();
    }

    /// <summary>Locked arena encounter with one or more waves.</summary>
    public sealed class ArenaDef
    {
        /// <summary>Gets or sets the camera lock X (left edge of the arena screen).</summary>
        public float CameraX { get; set; }

        /// <summary>Gets or sets the player X that triggers the arena.</summary>
        public float TriggerX { get; set; }

        /// <summary>Gets or sets the left gameplay bound while locked.</summary>
        public float LockMinX { get; set; }

        /// <summary>Gets or sets the right gameplay bound while locked.</summary>
        public float LockMaxX { get; set; }

        /// <summary>Gets or sets the display label shown in the arena banner.</summary>
        public string Name { get; set; } = "ENCOUNTER";

        /// <summary>Gets or sets whether this arena contains the final boss.</summary>
        public bool IsBossArena { get; set; }

        /// <summary>Gets or sets the waves of this arena.</summary>
        public List<WaveDef> Waves { get; set; } = new List<WaveDef>();
    }

    /// <summary>Placement definition for a destructible prop.</summary>
    public sealed class PropDef
    {
        /// <summary>Gets or sets prop type.</summary>
        public PropType Type { get; set; }

        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets depth Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets optional pickup dropped when broken.</summary>
        public PickupKind? Drop { get; set; }
    }

    /// <summary>Ambient world emitter (steam, neon dust, smoke).</summary>
    public sealed class AmbientDef
    {
        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets tint color.</summary>
        public Color Color { get; set; }

        /// <summary>Gets or sets emission direction in degrees.</summary>
        public float Angle { get; set; } = -90f;
    }

    /// <summary>Complete definition of one zone.</summary>
    public sealed class LevelDef
    {
        /// <summary>Gets or sets the one-based zone number.</summary>
        public int Number { get; set; } = 1;

        /// <summary>Gets or sets the zone title.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the zone subtitle.</summary>
        public string Subtitle { get; set; } = string.Empty;

        /// <summary>Gets or sets the visual theme.</summary>
        public BeatTheme Theme { get; set; }

        /// <summary>Gets or sets total level width in world pixels.</summary>
        public float Width { get; set; } = 3600f;

        /// <summary>Gets or sets the embedded background resource.</summary>
        public string BackgroundResource { get; set; } = string.Empty;

        /// <summary>Gets or sets the music clip id.</summary>
        public string MusicId { get; set; } = string.Empty;

        /// <summary>Gets or sets the UI accent color.</summary>
        public Color Accent { get; set; } = new Color(64, 230, 240, 255);

        /// <summary>Gets or sets whether rain is drawn over the scene.</summary>
        public bool Rainy { get; set; }

        /// <summary>Gets or sets the arena encounters in order.</summary>
        public List<ArenaDef> Arenas { get; set; } = new List<ArenaDef>();

        /// <summary>Gets or sets destructible props.</summary>
        public List<PropDef> Props { get; set; } = new List<PropDef>();

        /// <summary>Gets or sets ambient emitters.</summary>
        public List<AmbientDef> Ambient { get; set; } = new List<AmbientDef>();

        /// <summary>Gets or sets the starting banner line.</summary>
        public string IntroLine { get; set; } = string.Empty;
    }

    /// <summary>Catalog of the five Neon City zones.</summary>
    public static class LevelCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly List<LevelDef> Levels = Build();

        /// <summary>Gets all zones.</summary>
        public static IReadOnlyList<LevelDef> All => Levels;

        /// <summary>Gets a zone by zero-based index.</summary>
        /// <param name="index">Zone index.</param>
        /// <returns>Zone definition.</returns>
        public static LevelDef Get(int index)
        {
            return Levels[index];
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The levels</returns>
        private static List<LevelDef> Build()
        {
            List<LevelDef> levels = new List<LevelDef>
            {
                BuildDowntown(),
                BuildSubway(),
                BuildIndustrial(),
                BuildHeadquarters(),
                BuildRooftop()
            };
            for (int i = 0; i < levels.Count; i++)
            {
                levels[i].Number = i + 1;
            }

            return levels;
        }

        /// <summary>
        /// Builds the downtown
        /// </summary>
        /// <returns>The level</returns>
        private static LevelDef BuildDowntown()
        {
            LevelDef level = new LevelDef
            {
                Name = "DOWNTOWN STREETS",
                Subtitle = "BLACK VEIL owns the neon strip.",
                Theme = BeatTheme.DowntownStreets,
                Width = 3840f,
                BackgroundResource = "bg_downtown.bmp",
                MusicId = "music_downtown",
                Accent = new Color(255, 88, 170, 255),
                Rainy = true,
                IntroLine = "ZONE 1 - DOWNTOWN STREETS",
                Arenas =
                {
                    Arena(600f, "NEON STRIP", false,
                        Wave(Spawn(EnemyKind.StreetThug, -1, 90f, -34f, 0f), Spawn(EnemyKind.StreetThug, 1, 90f, 36f, 0.15f)),
                        Wave(Spawn(EnemyKind.StreetThug, -1, 80f, 44f, 0f), Spawn(EnemyKind.StreetThug, 1, 80f, -38f, 0f),
                            Spawn(EnemyKind.Runner, 1, 150f, 18f, 0.7f))),
                    Arena(1480f, "TOURIST TRAP", false,
                        Wave(Spawn(EnemyKind.Runner, -1, 90f, -46f, 0f), Spawn(EnemyKind.StreetThug, 1, 80f, 24f, 0f),
                            Spawn(EnemyKind.StreetThug, 1, 150f, -26f, 0.6f)),
                        Wave(Spawn(EnemyKind.StreetThug, -1, 80f, 38f, 0f), Spawn(EnemyKind.Runner, 1, 80f, -34f, 0f),
                            Spawn(EnemyKind.Runner, -1, 150f, 8f, 0.55f))),
                    Arena(2360f, "ARCADE ALLEY", false,
                        Wave(Spawn(EnemyKind.StreetThug, -1, 80f, -30f, 0f), Spawn(EnemyKind.StreetThug, 1, 80f, 30f, 0f),
                            Spawn(EnemyKind.Runner, 1, 150f, 0f, 0.5f)),
                        Wave(Spawn(EnemyKind.Runner, -1, 90f, 36f, 0f), Spawn(EnemyKind.Runner, 1, 90f, -36f, 0f),
                            Spawn(EnemyKind.StreetThug, -1, 150f, -8f, 0.45f), Spawn(EnemyKind.StreetThug, 1, 150f, 24f, 0.45f)))
                },
                Props = Props(
                    (PropType.Crate, 320f, 548f, PickupKind.Health),
                    (PropType.TrashCan, 470f, 604f, null),
                    (PropType.Barrel, 1180f, 520f, PickupKind.Energy),
                    (PropType.Cone, 1300f, 620f, null),
                    (PropType.Crate, 1980f, 560f, null),
                    (PropType.TrashCan, 2140f, 510f, PickupKind.Score),
                    (PropType.Barrel, 2840f, 540f, PickupKind.Health),
                    (PropType.Crate, 3040f, 600f, null),
                    (PropType.Cone, 3320f, 560f, null)),
                Ambient = Ambient(
                    (300f, 500f, new Color(255, 120, 190, 255)),
                    (980f, 470f, new Color(110, 220, 255, 255)),
                    (1710f, 500f, new Color(255, 206, 120, 255)),
                    (2600f, 490f, new Color(180, 130, 255, 255)),
                    (3420f, 510f, new Color(110, 230, 255, 255)))
            };
            return level;
        }

        /// <summary>
        /// Builds the subway
        /// </summary>
        /// <returns>The level</returns>
        private static LevelDef BuildSubway()
        {
            LevelDef level = new LevelDef
            {
                Name = "UNDERGROUND SUBWAY",
                Subtitle = "Last train out of Neon City.",
                Theme = BeatTheme.UndergroundSubway,
                Width = 4520f,
                BackgroundResource = "bg_subway.bmp",
                MusicId = "music_subway",
                Accent = new Color(80, 230, 236, 255),
                IntroLine = "ZONE 2 - UNDERGROUND SUBWAY",
                Arenas =
                {
                    Arena(600f, "PLATFORM 9", false,
                        Wave(Spawn(EnemyKind.Runner, -1, 90f, -40f, 0f), Spawn(EnemyKind.Runner, 1, 90f, 34f, 0.1f),
                            Spawn(EnemyKind.StreetThug, 1, 160f, 0f, 0.55f)),
                        Wave(Spawn(EnemyKind.Runner, -1, 80f, 42f, 0f), Spawn(EnemyKind.Runner, 1, 80f, -30f, 0f),
                            Spawn(EnemyKind.Grappler, 1, 150f, 24f, 0.8f))),
                    Arena(1450f, "TICKET HALL", false,
                        Wave(Spawn(EnemyKind.StreetThug, -1, 80f, -30f, 0f), Spawn(EnemyKind.Grappler, 1, 100f, 26f, 0f),
                            Spawn(EnemyKind.Runner, -1, 150f, 38f, 0.6f)),
                        Wave(Spawn(EnemyKind.Runner, -1, 90f, -44f, 0f), Spawn(EnemyKind.Runner, 1, 90f, 30f, 0f),
                            Spawn(EnemyKind.StreetThug, 1, 150f, -14f, 0.5f), Spawn(EnemyKind.StreetThug, -1, 150f, 22f, 0.6f))),
                    Arena(2300f, "TRACK SWITCH", false,
                        Wave(Spawn(EnemyKind.Grappler, -1, 100f, 30f, 0f), Spawn(EnemyKind.Runner, 1, 90f, -32f, 0f),
                            Spawn(EnemyKind.Runner, 1, 150f, 34f, 0.55f)),
                        Wave(Spawn(EnemyKind.StreetThug, -1, 80f, -36f, 0f), Spawn(EnemyKind.Grappler, 1, 100f, 20f, 0.1f),
                            Spawn(EnemyKind.Runner, -1, 150f, 34f, 0.5f), Spawn(EnemyKind.Runner, 1, 150f, -20f, 0.65f))),
                    Arena(3150f, "DEAD END", false,
                        Wave(Spawn(EnemyKind.Runner, -1, 80f, -34f, 0f), Spawn(EnemyKind.Runner, 1, 80f, 34f, 0f),
                            Spawn(EnemyKind.StreetThug, 1, 150f, 0f, 0.45f)),
                        Wave(Spawn(EnemyKind.Grappler, -1, 100f, -26f, 0f), Spawn(EnemyKind.Grappler, 1, 100f, 28f, 0f),
                            Spawn(EnemyKind.Runner, -1, 150f, 20f, 0.5f), Spawn(EnemyKind.Runner, 1, 150f, -20f, 0.5f)))
                },
                Props = Props(
                    (PropType.TrashCan, 300f, 540f, PickupKind.Energy),
                    (PropType.Crate, 420f, 610f, null),
                    (PropType.Barrel, 1040f, 520f, PickupKind.Health),
                    (PropType.Cone, 1260f, 590f, null),
                    (PropType.Crate, 1800f, 560f, null),
                    (PropType.TrashCan, 2050f, 520f, PickupKind.Score),
                    (PropType.Barrel, 2680f, 590f, PickupKind.Health),
                    (PropType.Crate, 2870f, 530f, null),
                    (PropType.Cone, 3450f, 600f, PickupKind.Energy)),
                Ambient = Ambient(
                    (360f, 380f, new Color(140, 220, 255, 255)),
                    (1180f, 390f, new Color(160, 230, 255, 255)),
                    (1900f, 380f, new Color(140, 220, 255, 255)),
                    (2620f, 390f, new Color(140, 220, 255, 255)),
                    (3400f, 380f, new Color(150, 225, 255, 255)))
            };
            return level;
        }

        /// <summary>
        /// Builds the industrial
        /// </summary>
        /// <returns>The level</returns>
        private static LevelDef BuildIndustrial()
        {
            LevelDef level = new LevelDef
            {
                Name = "INDUSTRIAL DISTRICT",
                Subtitle = "Steel, steam and heavy fists.",
                Theme = BeatTheme.IndustrialDistrict,
                Width = 4520f,
                BackgroundResource = "bg_industrial.bmp",
                MusicId = "music_industrial",
                Accent = new Color(250, 182, 68, 255),
                IntroLine = "ZONE 3 - INDUSTRIAL DISTRICT",
                Arenas =
                {
                    Arena(600f, "LOADING BAY", false,
                        Wave(Spawn(EnemyKind.Bruiser, 1, 110f, 26f, 0f), Spawn(EnemyKind.StreetThug, -1, 80f, -30f, 0f),
                            Spawn(EnemyKind.StreetThug, -1, 150f, 34f, 0.6f)),
                        Wave(Spawn(EnemyKind.StreetThug, -1, 80f, -30f, 0f), Spawn(EnemyKind.StreetThug, 1, 80f, 32f, 0f),
                            Spawn(EnemyKind.Runner, 1, 150f, 0f, 0.5f), Spawn(EnemyKind.Grappler, -1, 150f, 20f, 0.75f))),
                    Arena(1450f, "FOUNDRY FLOOR", false,
                        Wave(Spawn(EnemyKind.Bruiser, -1, 100f, -20f, 0f), Spawn(EnemyKind.Runner, 1, 90f, 32f, 0f),
                            Spawn(EnemyKind.Runner, 1, 150f, -30f, 0.5f)),
                        Wave(Spawn(EnemyKind.Grappler, -1, 100f, 30f, 0f), Spawn(EnemyKind.StreetThug, 1, 80f, -34f, 0f),
                            Spawn(EnemyKind.Bruiser, 1, 160f, 20f, 0.8f))),
                    Arena(2300f, "CONVEYOR LINE", false,
                        Wave(Spawn(EnemyKind.StreetThug, -1, 80f, -34f, 0f), Spawn(EnemyKind.StreetThug, 1, 80f, 34f, 0f),
                            Spawn(EnemyKind.Bruiser, 1, 160f, 0f, 0.7f)),
                        Wave(Spawn(EnemyKind.Runner, -1, 90f, -38f, 0f), Spawn(EnemyKind.Runner, 1, 90f, 38f, 0f),
                            Spawn(EnemyKind.Grappler, -1, 150f, 16f, 0.5f), Spawn(EnemyKind.Grappler, 1, 150f, -16f, 0.7f))),
                    Arena(3150f, "FURNACE GATE", false,
                        Wave(Spawn(EnemyKind.Bruiser, -1, 100f, -26f, 0f), Spawn(EnemyKind.Bruiser, 1, 100f, 28f, 0.2f)),
                        Wave(Spawn(EnemyKind.Grappler, -1, 90f, 30f, 0f), Spawn(EnemyKind.Runner, 1, 80f, -34f, 0f),
                            Spawn(EnemyKind.Runner, 1, 150f, 30f, 0.4f), Spawn(EnemyKind.Bruiser, -1, 160f, -10f, 0.75f)))
                },
                Props = Props(
                    (PropType.Barrel, 310f, 560f, PickupKind.Health),
                    (PropType.Crate, 460f, 600f, null),
                    (PropType.Barrel, 1080f, 520f, null),
                    (PropType.Crate, 1220f, 590f, PickupKind.Energy),
                    (PropType.TrashCan, 1900f, 550f, null),
                    (PropType.Barrel, 2100f, 520f, PickupKind.Health),
                    (PropType.Crate, 2760f, 580f, PickupKind.Score),
                    (PropType.Barrel, 2940f, 530f, null),
                    (PropType.Cone, 3450f, 610f, null)),
                Ambient = Ambient(
                    (420f, 420f, new Color(220, 224, 232, 255)),
                    (760f, 430f, new Color(220, 224, 232, 255)),
                    (1550f, 410f, new Color(230, 230, 236, 255)),
                    (2420f, 420f, new Color(220, 224, 232, 255)),
                    (3260f, 410f, new Color(220, 224, 232, 255)))
            };
            return level;
        }

        /// <summary>
        /// Builds the headquarters
        /// </summary>
        /// <returns>The level</returns>
        private static LevelDef BuildHeadquarters()
        {
            LevelDef level = new LevelDef
            {
                Name = "BLACK VEIL HEADQUARTERS",
                Subtitle = "Security is watching. Trust nothing.",
                Theme = BeatTheme.BlackVeilHeadquarters,
                Width = 4600f,
                BackgroundResource = "bg_hq.bmp",
                MusicId = "music_hq",
                Accent = new Color(178, 112, 255, 255),
                IntroLine = "ZONE 4 - BLACK VEIL HEADQUARTERS",
                Arenas =
                {
                    Arena(620f, "SECURITY CHECKPOINT", false,
                        Wave(Spawn(EnemyKind.Grappler, -1, 100f, 30f, 0f), Spawn(EnemyKind.StreetThug, 1, 80f, -34f, 0f),
                            Spawn(EnemyKind.Runner, 1, 150f, 30f, 0.5f)),
                        Wave(Spawn(EnemyKind.Runner, -1, 80f, -36f, 0f), Spawn(EnemyKind.Runner, 1, 80f, 36f, 0f),
                            Spawn(EnemyKind.Bruiser, 1, 160f, 0f, 0.75f))),
                    Arena(1500f, "SERVER HALL", false,
                        Wave(Spawn(EnemyKind.StreetThug, -1, 80f, -30f, 0f), Spawn(EnemyKind.Grappler, 1, 100f, 28f, 0f),
                            Spawn(EnemyKind.StreetThug, -1, 150f, 32f, 0.5f)),
                        Wave(Spawn(EnemyKind.Bruiser, -1, 100f, 26f, 0f), Spawn(EnemyKind.Runner, 1, 80f, -34f, 0f),
                            Spawn(EnemyKind.Runner, 1, 150f, 30f, 0.45f), Spawn(EnemyKind.Grappler, -1, 160f, -18f, 0.7f))),
                    Arena(2380f, "INTERROGATION WING", false,
                        Wave(Spawn(EnemyKind.Grappler, -1, 90f, 30f, 0f), Spawn(EnemyKind.Grappler, 1, 90f, -26f, 0f),
                            Spawn(EnemyKind.Runner, 1, 160f, 34f, 0.55f)),
                        Wave(Spawn(EnemyKind.Bruiser, -1, 100f, -22f, 0f), Spawn(EnemyKind.Bruiser, 1, 100f, 26f, 0.15f),
                            Spawn(EnemyKind.StreetThug, -1, 160f, 30f, 0.5f), Spawn(EnemyKind.StreetThug, 1, 160f, -30f, 0.5f))),
                    Arena(3260f, "ELEVATOR LOBBY", false,
                        Wave(Spawn(EnemyKind.Runner, -1, 80f, -36f, 0f), Spawn(EnemyKind.Runner, 1, 80f, 36f, 0f),
                            Spawn(EnemyKind.Grappler, 1, 160f, 0f, 0.5f)),
                        Wave(Spawn(EnemyKind.Bruiser, -1, 100f, 26f, 0f), Spawn(EnemyKind.Grappler, 1, 100f, -26f, 0f),
                            Spawn(EnemyKind.Runner, -1, 160f, -20f, 0.45f), Spawn(EnemyKind.Runner, 1, 160f, 20f, 0.55f),
                            Spawn(EnemyKind.StreetThug, 1, 200f, 0f, 0.8f)))
                },
                Props = Props(
                    (PropType.TrashCan, 320f, 540f, PickupKind.Energy),
                    (PropType.Crate, 470f, 610f, null),
                    (PropType.Barrel, 1100f, 530f, PickupKind.Health),
                    (PropType.Crate, 1300f, 600f, null),
                    (PropType.TrashCan, 1900f, 560f, PickupKind.Score),
                    (PropType.Barrel, 2160f, 520f, PickupKind.Health),
                    (PropType.Crate, 2800f, 590f, null),
                    (PropType.Barrel, 3020f, 530f, PickupKind.Energy),
                    (PropType.TrashCan, 3600f, 560f, null)),
                Ambient = Ambient(
                    (380f, 420f, new Color(170, 110, 255, 255)),
                    (1200f, 410f, new Color(110, 220, 255, 255)),
                    (1960f, 420f, new Color(170, 110, 255, 255)),
                    (2740f, 410f, new Color(110, 220, 255, 255)),
                    (3660f, 420f, new Color(170, 110, 255, 255)))
            };
            return level;
        }

        /// <summary>
        /// Builds the rooftop
        /// </summary>
        /// <returns>The level</returns>
        private static LevelDef BuildRooftop()
        {
            LevelDef level = new LevelDef
            {
                Name = "ROOFTOP SHOWDOWN",
                Subtitle = "The Executioner is waiting.",
                Theme = BeatTheme.RooftopShowdown,
                Width = 3800f,
                BackgroundResource = "bg_rooftop.bmp",
                MusicId = "music_rooftop",
                Accent = new Color(255, 196, 76, 255),
                Rainy = true,
                IntroLine = "ZONE 5 - ROOFTOP SHOWDOWN",
                Arenas =
                {
                    Arena(620f, "ROOFTOP ACCESS", false,
                        Wave(Spawn(EnemyKind.Runner, -1, 80f, -34f, 0f), Spawn(EnemyKind.Grappler, 1, 100f, 28f, 0f),
                            Spawn(EnemyKind.Runner, 1, 160f, -26f, 0.5f)),
                        Wave(Spawn(EnemyKind.Bruiser, -1, 100f, 26f, 0f), Spawn(EnemyKind.StreetThug, 1, 80f, -30f, 0f),
                            Spawn(EnemyKind.Grappler, 1, 160f, 30f, 0.65f))),
                    Arena(1500f, "SKYLINE RUN", false,
                        Wave(Spawn(EnemyKind.Runner, -1, 80f, 34f, 0f), Spawn(EnemyKind.Runner, 1, 80f, -34f, 0f),
                            Spawn(EnemyKind.Bruiser, 1, 160f, 0f, 0.65f)),
                        Wave(Spawn(EnemyKind.Grappler, -1, 90f, -26f, 0f), Spawn(EnemyKind.Grappler, 1, 90f, 26f, 0f),
                            Spawn(EnemyKind.Runner, -1, 160f, 30f, 0.4f), Spawn(EnemyKind.Runner, 1, 160f, -30f, 0.4f),
                            Spawn(EnemyKind.StreetThug, 1, 190f, 0f, 0.8f))),
                    Arena(2380f, "FINAL STAND - THE EXECUTIONER", true,
                        Wave(Spawn(EnemyKind.Boss, 1, 280f, 0f, 0.2f)))
                },
                Props = Props(
                    (PropType.Barrel, 310f, 550f, PickupKind.Health),
                    (PropType.Crate, 480f, 610f, null),
                    (PropType.TrashCan, 1050f, 530f, PickupKind.Energy),
                    (PropType.Crate, 1240f, 590f, null),
                    (PropType.Barrel, 1800f, 540f, PickupKind.Health),
                    (PropType.TrashCan, 2020f, 600f, PickupKind.Score),
                    (PropType.Barrel, 2780f, 540f, PickupKind.Health),
                    (PropType.Barrel, 3100f, 600f, PickupKind.Energy)),
                Ambient = Ambient(
                    (420f, 360f, new Color(255, 120, 190, 255)),
                    (1080f, 370f, new Color(120, 220, 255, 255)),
                    (1780f, 360f, new Color(255, 206, 120, 255)),
                    (2540f, 370f, new Color(255, 120, 190, 255)),
                    (3300f, 360f, new Color(120, 220, 255, 255)))
            };
            return level;
        }

        /// <summary>
        /// Arenas the camera x
        /// </summary>
        /// <param name="cameraX">The camera</param>
        /// <param name="name">The name</param>
        /// <param name="boss">The boss</param>
        /// <param name="waves">The waves</param>
        /// <returns>The arena def</returns>
        private static ArenaDef Arena(float cameraX, string name, bool boss, params WaveDef[] waves)
        {
            return new ArenaDef
            {
                CameraX = cameraX,
                TriggerX = cameraX + 80f,
                LockMinX = cameraX + 44f,
                LockMaxX = cameraX + 1236f,
                Name = name,
                IsBossArena = boss,
                Waves = new List<WaveDef>(waves)
            };
        }

        /// <summary>
        /// Waves the spawns
        /// </summary>
        /// <param name="spawns">The spawns</param>
        /// <returns>The wave def</returns>
        private static WaveDef Wave(params EnemySpawnDef[] spawns)
        {
            return new WaveDef { Spawns = new List<EnemySpawnDef>(spawns) };
        }

        /// <summary>
        /// Spawns the kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="side">The side</param>
        /// <param name="edgeOffset">The edge offset</param>
        /// <param name="laneOffset">The lane offset</param>
        /// <param name="delay">The delay</param>
        /// <returns>The enemy spawn def</returns>
        private static EnemySpawnDef Spawn(EnemyKind kind, int side, float edgeOffset, float laneOffset, float delay)
        {
            return new EnemySpawnDef
            {
                Kind = kind,
                Side = side,
                EdgeOffset = edgeOffset,
                LaneOffset = laneOffset,
                Delay = delay
            };
        }

        /// <summary>
        /// Propses the items
        /// </summary>
        /// <param name="items">The items</param>
        /// <returns>The list</returns>
        private static List<PropDef> Props(params (PropType type, float x, float y, PickupKind? drop)[] items)
        {
            List<PropDef> list = new List<PropDef>();
            for (int i = 0; i < items.Length; i++)
            {
                list.Add(new PropDef { Type = items[i].type, X = items[i].x, Y = items[i].y, Drop = items[i].drop });
            }

            return list;
        }

        /// <summary>
        /// Ambients the items
        /// </summary>
        /// <param name="items">The items</param>
        /// <returns>The list</returns>
        private static List<AmbientDef> Ambient(params (float x, float y, Color color)[] items)
        {
            List<AmbientDef> list = new List<AmbientDef>();
            for (int i = 0; i < items.Length; i++)
            {
                list.Add(new AmbientDef { X = items[i].x, Y = items[i].y, Color = items[i].color });
            }

            return list;
        }
    }
}
