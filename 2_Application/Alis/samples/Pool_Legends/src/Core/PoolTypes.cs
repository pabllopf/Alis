// --------------------------------------------------------------------------
//  File:PoolTypes.cs
//  Alis: POOL LEGENDS - core enums, catalogs, rules/match setup, customization and event types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The pool constants class
    /// </summary>
    public static class PoolConstants
    {
        /// <summary>
        /// The version
        /// </summary>
        public const int Version = 1;
        /// <summary>
        /// The save header
        /// </summary>
        public const string SaveHeader = "POOL_LEGENDS_SAVE_V1";
        /// <summary>
        /// The profile header
        /// </summary>
        public const string ProfileHeader = "POOL_LEGENDS_PROFILE_V1";
        /// <summary>
        /// The scenario header
        /// </summary>
        public const string ScenarioHeader = "POOL_LEGENDS_SCENARIO_V1";
        /// <summary>
        /// The save end
        /// </summary>
        public const string SaveEnd = "END";
        /// <summary>
        /// The fixed step
        /// </summary>
        public const float FixedStep = 1f / 120f;
        /// <summary>
        /// The table width
        /// </summary>
        public const float TableWidth = 2.24f;
        /// <summary>
        /// The table height
        /// </summary>
        public const float TableHeight = 1.12f;
        /// <summary>
        /// The ball radius
        /// </summary>
        public const float BallRadius = 0.0286f;
        /// <summary>
        /// The ball mass
        /// </summary>
        public const float BallMass = 0.17f;
        /// <summary>
        /// The max shot speed
        /// </summary>
        public const float MaxShotSpeed = 8.6f;
        /// <summary>
        /// The cushion restitution
        /// </summary>
        public const float CushionRestitution = 0.84f;
        /// <summary>
        /// The ball restitution
        /// </summary>
        public const float BallRestitution = 0.94f;
        /// <summary>
        /// The rolling friction
        /// </summary>
        public const float RollingFriction = 1.15f;
        /// <summary>
        /// The sliding friction
        /// </summary>
        public const float SlidingFriction = 2.05f;
        /// <summary>
        /// The spin decay
        /// </summary>
        public const float SpinDecay = 1.35f;
        /// <summary>
        /// The stop speed
        /// </summary>
        public const float StopSpeed = 0.012f;
        /// <summary>
        /// The masse curve strength
        /// </summary>
        public const float MasseCurveStrength = 2.1f;
    }

    /// <summary>
    /// The pool game mode enum
    /// </summary>
    public enum PoolGameMode { /// <summary>
/// The quick match pool game mode
/// </summary>
QuickMatch = 0, /// <summary>
/// The career pool game mode
/// </summary>
Career = 1, /// <summary>
/// The tournament pool game mode
/// </summary>
Tournament = 2, /// <summary>
/// The practice pool game mode
/// </summary>
Practice = 3, /// <summary>
/// The challenge pool game mode
/// </summary>
Challenge = 4, /// <summary>
/// The local multiplayer pool game mode
/// </summary>
LocalMultiplayer = 5 }
    /// <summary>
    /// The rules mode enum
    /// </summary>
    public enum RulesMode { /// <summary>
/// The eight ball rules mode
/// </summary>
EightBall = 0, /// <summary>
/// The simplified eight ball rules mode
/// </summary>
SimplifiedEightBall = 1, /// <summary>
/// The nine ball rules mode
/// </summary>
NineBall = 2, /// <summary>
/// The quick nine rules mode
/// </summary>
QuickNine = 3, /// <summary>
/// The ten ball rules mode
/// </summary>
TenBall = 4, /// <summary>
/// The straight pool rules mode
/// </summary>
StraightPool = 5, /// <summary>
/// The one pocket rules mode
/// </summary>
OnePocket = 6, /// <summary>
/// The cutthroat rules mode
/// </summary>
Cutthroat = 7, /// <summary>
/// The free practice rules mode
/// </summary>
FreePractice = 8 }
    /// <summary>
    /// The ai difficulty enum
    /// </summary>
    public enum AIDifficulty { /// <summary>
/// The beginner ai difficulty
/// </summary>
Beginner = 0, /// <summary>
/// The intermediate ai difficulty
/// </summary>
Intermediate = 1, /// <summary>
/// The advanced ai difficulty
/// </summary>
Advanced = 2, /// <summary>
/// The professional ai difficulty
/// </summary>
Professional = 3 }
    /// <summary>
    /// The aim help mode enum
    /// </summary>
    public enum AimHelpMode { /// <summary>
/// The none aim help mode
/// </summary>
None = 0, /// <summary>
/// The basic line aim help mode
/// </summary>
BasicLine = 1, /// <summary>
/// The first collision aim help mode
/// </summary>
FirstCollision = 2, /// <summary>
/// The full trajectory aim help mode
/// </summary>
FullTrajectory = 3, /// <summary>
/// The training assistant aim help mode
/// </summary>
TrainingAssistant = 4 }
    /// <summary>
    /// The ball kind enum
    /// </summary>
    public enum BallKind { /// <summary>
/// The cue ball kind
/// </summary>
Cue = 0, /// <summary>
/// The solid ball kind
/// </summary>
Solid = 1, /// <summary>
/// The stripe ball kind
/// </summary>
Stripe = 2, /// <summary>
/// The eight ball kind
/// </summary>
Eight = 3, /// <summary>
/// The special ball kind
/// </summary>
Special = 4 }
    /// <summary>
    /// The ball motion state enum
    /// </summary>
    public enum BallMotionState { /// <summary>
/// The stationary ball motion state
/// </summary>
Stationary = 0, /// <summary>
/// The sliding ball motion state
/// </summary>
Sliding = 1, /// <summary>
/// The rolling ball motion state
/// </summary>
Rolling = 2, /// <summary>
/// The pocketed ball motion state
/// </summary>
Pocketed = 3 }
    /// <summary>
    /// The player group enum
    /// </summary>
    public enum PlayerGroup { /// <summary>
/// The none player group
/// </summary>
None = 0, /// <summary>
/// The solids player group
/// </summary>
Solids = 1, /// <summary>
/// The stripes player group
/// </summary>
Stripes = 2 }
    /// <summary>
    /// The cue anim state enum
    /// </summary>
    public enum CueAnimState { /// <summary>
/// The idle cue anim state
/// </summary>
Idle = 0, /// <summary>
/// The pull back cue anim state
/// </summary>
PullBack = 1, /// <summary>
/// The forward cue anim state
/// </summary>
Forward = 2, /// <summary>
/// The follow through cue anim state
/// </summary>
FollowThrough = 3, /// <summary>
/// The recover cue anim state
/// </summary>
Recover = 4 }
    /// <summary>
    /// The pool screen enum
    /// </summary>
    public enum PoolScreen { /// <summary>
/// The main menu pool screen
/// </summary>
MainMenu, /// <summary>
/// The mode select pool screen
/// </summary>
ModeSelect, /// <summary>
/// The difficulty select pool screen
/// </summary>
DifficultySelect, /// <summary>
/// The player select pool screen
/// </summary>
PlayerSelect, /// <summary>
/// The match setup pool screen
/// </summary>
MatchSetup, /// <summary>
/// The game pool screen
/// </summary>
Game, /// <summary>
/// The career pool screen
/// </summary>
Career, /// <summary>
/// The tournaments pool screen
/// </summary>
Tournaments, /// <summary>
/// The training pool screen
/// </summary>
Training, /// <summary>
/// The editor pool screen
/// </summary>
Editor, /// <summary>
/// The statistics pool screen
/// </summary>
Statistics, /// <summary>
/// The customization pool screen
/// </summary>
Customization, /// <summary>
/// The options pool screen
/// </summary>
Options, /// <summary>
/// The load game pool screen
/// </summary>
LoadGame }
    /// <summary>
    /// The pool event type enum
    /// </summary>
    public enum PoolEventType { /// <summary>
/// The menu pool event type
/// </summary>
Menu, /// <summary>
/// The cue strike pool event type
/// </summary>
CueStrike, /// <summary>
/// The ball hit pool event type
/// </summary>
BallHit, /// <summary>
/// The cushion pool event type
/// </summary>
Cushion, /// <summary>
/// The pocket pool event type
/// </summary>
Pocket, /// <summary>
/// The foul pool event type
/// </summary>
Foul, /// <summary>
/// The turn change pool event type
/// </summary>
TurnChange, /// <summary>
/// The win pool event type
/// </summary>
Win, /// <summary>
/// The lose pool event type
/// </summary>
Lose, /// <summary>
/// The ui pool event type
/// </summary>
Ui, /// <summary>
/// The challenge pool event type
/// </summary>
Challenge, /// <summary>
/// The training pool event type
/// </summary>
Training, /// <summary>
/// The save pool event type
/// </summary>
Save, /// <summary>
/// The ball place pool event type
/// </summary>
BallPlace }
    /// <summary>
    /// The exercise objective enum
    /// </summary>
    public enum ExerciseObjective
    {
        /// <summary>
        /// The straight pocket exercise objective
        /// </summary>
        StraightPocket, /// <summary>
/// The cut pocket exercise objective
/// </summary>
CutPocket, /// <summary>
/// The power zone exercise objective
/// </summary>
PowerZone, /// <summary>
/// The backspin exercise objective
/// </summary>
Backspin, /// <summary>
/// The topspin exercise objective
/// </summary>
Topspin, /// <summary>
/// The side spin exercise objective
/// </summary>
SideSpin, /// <summary>
/// The bank one cushion exercise objective
/// </summary>
BankOneCushion, /// <summary>
/// The bank two cushions exercise objective
/// </summary>
BankTwoCushions,
        /// <summary>
        /// The side pocket exercise objective
        /// </summary>
        SidePocket, /// <summary>
/// The corner pocket exercise objective
/// </summary>
CornerPocket, /// <summary>
/// The position zone exercise objective
/// </summary>
PositionZone, /// <summary>
/// The combination exercise objective
/// </summary>
Combination, /// <summary>
/// The defense exercise objective
/// </summary>
Defense, /// <summary>
/// The safety exercise objective
/// </summary>
Safety, /// <summary>
/// The carom exercise objective
/// </summary>
Carom, /// <summary>
/// The two balls one turn exercise objective
/// </summary>
TwoBallsOneTurn, /// <summary>
/// The clear table exercise objective
/// </summary>
ClearTable, /// <summary>
/// The bank pocket exercise objective
/// </summary>
BankPocket, /// <summary>
/// The spin pocket exercise objective
/// </summary>
SpinPocket
    }
    /// <summary>
    /// The scenario play mode enum
    /// </summary>
    public enum ScenarioPlayMode { /// <summary>
/// The free practice scenario play mode
/// </summary>
FreePractice, /// <summary>
/// The eight ball scenario play mode
/// </summary>
EightBall, /// <summary>
/// The nine ball scenario play mode
/// </summary>
NineBall, /// <summary>
/// The ten ball scenario play mode
/// </summary>
TenBall, /// <summary>
/// The straight pool scenario play mode
/// </summary>
StraightPool, /// <summary>
/// The challenge scenario play mode
/// </summary>
Challenge }

    /// <summary>
    /// The rules config class
    /// </summary>
    public sealed class RulesConfig
    {
        /// <summary>
        /// The race to racks
        /// </summary>
        public int RaceToRacks = 1;
        /// <summary>
        /// The straight pool target
        /// </summary>
        public int StraightPoolTarget = 25;
        /// <summary>
        /// The one pocket target
        /// </summary>
        public int OnePocketTarget = 8;
        /// <summary>
        /// The call shot
        /// </summary>
        public bool CallShot;
        /// <summary>
        /// The require rail after contact
        /// </summary>
        public bool RequireRailAfterContact = true;
        /// <summary>
        /// The break requires four cushions
        /// </summary>
        public bool BreakRequiresFourCushions;
        /// <summary>
        /// The simplified opponent ball foul
        /// </summary>
        public bool SimplifiedOpponentBallFoul;
        /// <summary>
        /// The magic nine on break
        /// </summary>
        public bool MagicNineOnBreak = true;

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The rules config</returns>
        public RulesConfig Clone() => (RulesConfig)MemberwiseClone();

        /// <summary>
        /// Fors the mode using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The </returns>
        public static RulesConfig ForMode(RulesMode mode)
        {
            RulesConfig c = new RulesConfig();
            switch (mode)
            {
                case RulesMode.EightBall: c.RaceToRacks = 1; break;
                case RulesMode.SimplifiedEightBall: c.RaceToRacks = 1; c.SimplifiedOpponentBallFoul = true; c.RequireRailAfterContact = false; break;
                case RulesMode.NineBall: c.RaceToRacks = 2; c.RequireRailAfterContact = true; break;
                case RulesMode.QuickNine: c.RaceToRacks = 1; c.RequireRailAfterContact = false; break;
                case RulesMode.TenBall: c.RaceToRacks = 1; c.CallShot = false; break;
                case RulesMode.StraightPool: c.StraightPoolTarget = 25; break;
                case RulesMode.OnePocket: c.OnePocketTarget = 8; break;
                case RulesMode.Cutthroat: break;
                case RulesMode.FreePractice: c.RequireRailAfterContact = false; break;
            }
            return c;
        }
    }

    /// <summary>
    /// The table def class
    /// </summary>
    public sealed class TableDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string FeltAsset = string.Empty;
        /// <summary>
        /// The felt
        /// </summary>
        public int FeltR, FeltG, FeltB;
        /// <summary>
        /// The cushion
        /// </summary>
        public int CushionR, CushionG, CushionB;
        /// <summary>
        /// The wood
        /// </summary>
        public int WoodR, WoodG, WoodB;
        /// <summary>
        /// The accent
        /// </summary>
        public int AccentR, AccentG, AccentB;
        /// <summary>
        /// The price
        /// </summary>
        public float Price;
        /// <summary>
        /// The unlock rating
        /// </summary>
        public int UnlockRating;
        /// <summary>
        /// The default
        /// </summary>
        public bool Default;
    }

    /// <summary>
    /// The table catalog class
    /// </summary>
    public static class TableCatalog
    {
        /// <summary>
        /// The 
        /// </summary>
        public static readonly TableDef[] All =
        {
            T("classic", "Classic Green", "Traditional tournament green baize with warm mahogany rails.", "Tables/felt_classic.bmp", 24, 122, 68, 14, 72, 40, 112, 64, 30, 242, 196, 92, 0, 0, true),
            T("blue", "Professional Blue", "Cool electric-blue cloth with dark walnut and steel-blue cushions.", "Tables/felt_blue.bmp", 28, 86, 158, 14, 50, 104, 74, 46, 28, 102, 186, 255, 1800, 1100),
            T("red", "Competition Red", "Bold crimson cloth with black lacquer rails and gold sights.", "Tables/felt_red.bmp", 142, 36, 42, 78, 18, 22, 34, 28, 26, 255, 176, 92, 2600, 1250),
            T("dark", "Midnight Table", "Deep slate cloth with gunmetal rails for low-light halls.", "Tables/felt_dark.bmp", 28, 38, 42, 14, 20, 24, 46, 52, 58, 142, 218, 206, 3400, 1350),
            T("luxury", "Luxury Royale", "Emerald-teal baize with ivory inlays and a private club finish.", "Tables/felt_luxury.bmp", 44, 78, 86, 20, 42, 48, 88, 62, 34, 255, 214, 124, 5200, 1500)
        };
        /// <summary>
        /// Ts the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="desc">The desc</param>
        /// <param name="felt">The felt</param>
        /// <param name="fr">The fr</param>
        /// <param name="fg">The fg</param>
        /// <param name="fb">The fb</param>
        /// <param name="cr">The cr</param>
        /// <param name="cg">The cg</param>
        /// <param name="cb">The cb</param>
        /// <param name="wr">The wr</param>
        /// <param name="wg">The wg</param>
        /// <param name="wb">The wb</param>
        /// <param name="ar">The ar</param>
        /// <param name="ag">The ag</param>
        /// <param name="ab">The ab</param>
        /// <param name="price">The price</param>
        /// <param name="rating">The rating</param>
        /// <param name="isDefault">The is default</param>
        /// <returns>The table def</returns>
        private static TableDef T(string id, string name, string desc, string felt, int fr, int fg, int fb, int cr, int cg, int cb, int wr, int wg, int wb, int ar, int ag, int ab, float price, int rating, bool isDefault = false)
            => new TableDef { Id = id, Name = name, Description = desc, FeltAsset = felt, FeltR = fr, FeltG = fg, FeltB = fb, CushionR = cr, CushionG = cg, CushionB = cb, WoodR = wr, WoodG = wg, WoodB = wb, AccentR = ar, AccentG = ag, AccentB = ab, Price = price, UnlockRating = rating, Default = isDefault };
        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The table def</returns>
        public static TableDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return All[0];
        }
    }

    /// <summary>
    /// The ball set def class
    /// </summary>
    public sealed class BallSetDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The badge
        /// </summary>
        public int BadgeR, BadgeG, BadgeB;
        /// <summary>
        /// The ring
        /// </summary>
        public int RingR, RingG, RingB;
        /// <summary>
        /// The ring alpha
        /// </summary>
        public int RingAlpha;
        /// <summary>
        /// The price
        /// </summary>
        public float Price;
        /// <summary>
        /// The unlock rating
        /// </summary>
        public int UnlockRating;
        /// <summary>
        /// The default
        /// </summary>
        public bool Default;
    }

    /// <summary>
    /// The ball set catalog class
    /// </summary>
    public static class BallSetCatalog
    {
        /// <summary>
        /// The unlock rating
        /// </summary>
        public static readonly BallSetDef[] All =
        {
            new BallSetDef { Id = "classic", Name = "Classic", Description = "Traditional ivory number badges and clean glossy finish.", BadgeR = 246, BadgeG = 244, BadgeB = 236, RingR = 255, RingG = 240, RingB = 200, RingAlpha = 0, Price = 0, UnlockRating = 0, Default = true },
            new BallSetDef { Id = "modern", Name = "Modern", Description = "Cool cyan badges with a crisp neon rim on every ball.", BadgeR = 176, BadgeG = 228, BadgeB = 244, RingR = 88, RingG = 206, RingB = 255, RingAlpha = 155, Price = 1400, UnlockRating = 1050 },
            new BallSetDef { Id = "custom", Name = "Custom Club", Description = "Gold-trimmed badges and diamond markers for a signature set.", BadgeR = 255, BadgeG = 230, BadgeB = 156, RingR = 255, RingG = 198, RingB = 92, RingAlpha = 180, Price = 2400, UnlockRating = 1250 }
        };
        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The ball set def</returns>
        public static BallSetDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return All[0];
        }
    }

    /// <summary>
    /// The cue def class
    /// </summary>
    public sealed class CueDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string AssetId = string.Empty;
        /// <summary>
        /// The shaft
        /// </summary>
        public int ShaftR, ShaftG, ShaftB;
        /// <summary>
        /// The accent
        /// </summary>
        public int AccentR, AccentG, AccentB;
        /// <summary>
        /// The price
        /// </summary>
        public float Price;
        /// <summary>
        /// The unlock rating
        /// </summary>
        public int UnlockRating;
        /// <summary>
        /// The default
        /// </summary>
        public bool Default;
    }

    /// <summary>
    /// The cue catalog class
    /// </summary>
    public static class CueCatalog
    {
        /// <summary>
        /// The unlock rating
        /// </summary>
        public static readonly CueDef[] All =
        {
            new CueDef { Id = "traditional", Name = "Traditional Wood", Description = "Hand-finished maple shaft with a classic brown Irish linen wrap.", AssetId = "traditional", ShaftR = 196, ShaftG = 138, ShaftB = 78, AccentR = 232, AccentG = 198, AccentB = 146, Price = 0, UnlockRating = 0, Default = true },
            new CueDef { Id = "professional", Name = "Professional", Description = "Matte carbon-black shaft, gold rings and a tournament taper.", AssetId = "professional", ShaftR = 56, ShaftG = 60, ShaftB = 68, AccentR = 226, AccentG = 192, AccentB = 96, Price = 1600, UnlockRating = 1080 },
            new CueDef { Id = "fibre", Name = "Fibre Tour", Description = "Low-deflection blue fibre shaft with a silver ferrule.", AssetId = "fibre", ShaftR = 58, ShaftG = 112, ShaftB = 168, AccentR = 176, AccentG = 214, AccentB = 236, Price = 2800, UnlockRating = 1220 },
            new CueDef { Id = "special", Name = "Legend Special", Description = "Limited royal purple and gold cue for champions.", AssetId = "special", ShaftR = 104, ShaftG = 58, ShaftB = 148, AccentR = 244, AccentG = 202, AccentB = 98, Price = 4800, UnlockRating = 1400 }
        };
        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The cue def</returns>
        public static CueDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return All[0];
        }
    }

    /// <summary>
    /// The ui theme def class
    /// </summary>
    public sealed class UiThemeDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The panel
        /// </summary>
        public int PanelR, PanelG, PanelB;
        /// <summary>
        /// The accent
        /// </summary>
        public int AccentR, AccentG, AccentB;
        /// <summary>
        /// The text
        /// </summary>
        public int TextR, TextG, TextB;
        /// <summary>
        /// The default
        /// </summary>
        public bool Default;
    }

    /// <summary>
    /// The ui theme catalog class
    /// </summary>
    public static class UiThemeCatalog
    {
        /// <summary>
        /// The text
        /// </summary>
        public static readonly UiThemeDef[] All =
        {
            new UiThemeDef { Id = "emerald", Name = "Emerald Club", Description = "Green baize-inspired panels with warm brass accents.", PanelR = 12, PanelG = 26, PanelB = 20, AccentR = 255, AccentG = 208, AccentB = 104, TextR = 238, TextG = 242, TextB = 230, Default = true },
            new UiThemeDef { Id = "midnight", Name = "Midnight Blue", Description = "Deep navy panels with cool cyan highlights.", PanelR = 10, PanelG = 18, PanelB = 34, AccentR = 112, AccentG = 206, AccentB = 255, TextR = 232, TextG = 240, TextB = 252 },
            new UiThemeDef { Id = "royal", Name = "Royal Velvet", Description = "Plum panels with champagne-gold accents.", PanelR = 26, PanelG = 14, PanelB = 34, AccentR = 255, AccentG = 202, AccentB = 122, TextR = 246, TextG = 236, TextB = 246 }
        };
        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The ui theme def</returns>
        public static UiThemeDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return All[0];
        }
    }

    /// <summary>
    /// The pool settings class
    /// </summary>
    public sealed class PoolSettings
    {
        /// <summary>
        /// The master volume
        /// </summary>
        public int MasterVolume = 85;
        /// <summary>
        /// The music volume
        /// </summary>
        public int MusicVolume = 55;
        /// <summary>
        /// The sfx volume
        /// </summary>
        public int SfxVolume = 78;
        /// <summary>
        /// The music enabled
        /// </summary>
        public bool MusicEnabled = true;
        /// <summary>
        /// The sfx enabled
        /// </summary>
        public bool SfxEnabled = true;
        /// <summary>
        /// The first collision
        /// </summary>
        public AimHelpMode AimHelp = AimHelpMode.FirstCollision;
        /// <summary>
        /// The show trajectories
        /// </summary>
        public bool ShowTrajectories = true;
        /// <summary>
        /// The show angles
        /// </summary>
        public bool ShowAngles = true;
        /// <summary>
        /// The show power bar
        /// </summary>
        public bool ShowPowerBar = true;
        /// <summary>
        /// The show hud hints
        /// </summary>
        public bool ShowHudHints = true;
        /// <summary>
        /// The high contrast balls
        /// </summary>
        public bool HighContrastBalls;
        /// <summary>
        /// The colorblind safe
        /// </summary>
        public bool ColorblindSafe;
        /// <summary>
        /// The screen shake
        /// </summary>
        public bool ScreenShake = true;
        /// <summary>
        /// The particles
        /// </summary>
        public bool Particles = true;
        /// <summary>
        /// The auto call shot
        /// </summary>
        public bool AutoCallShot = true;
        /// <summary>
        /// The mouse aim sensitivity
        /// </summary>
        public float MouseAimSensitivity = 1f;
        /// <summary>
        /// The key aim speed
        /// </summary>
        public float KeyAimSpeed = 1.7f;
        /// <summary>
        /// The power step
        /// </summary>
        public int PowerStep = 4;
        /// <summary>
        /// The invert power keys
        /// </summary>
        public bool InvertPowerKeys;
        /// <summary>
        /// The theme id
        /// </summary>
        public string ThemeId = "emerald";

        /// <summary>
        /// Sanitizes this instance
        /// </summary>
        public void Sanitize()
        {
            MasterVolume = Math.Max(0, Math.Min(100, MasterVolume));
            MusicVolume = Math.Max(0, Math.Min(100, MusicVolume));
            SfxVolume = Math.Max(0, Math.Min(100, SfxVolume));
            MouseAimSensitivity = Math.Max(0.25f, Math.Min(2.5f, MouseAimSensitivity));
            KeyAimSpeed = Math.Max(0.4f, Math.Min(4f, KeyAimSpeed));
            PowerStep = Math.Max(1, Math.Min(15, PowerStep));
            if (UiThemeCatalog.Get(ThemeId) == null || string.IsNullOrEmpty(ThemeId)) ThemeId = "emerald";
        }
    }

    /// <summary>
    /// The match setup class
    /// </summary>
    public sealed class MatchSetup
    {
        /// <summary>
        /// The quick match
        /// </summary>
        public PoolGameMode Mode = PoolGameMode.QuickMatch;
        /// <summary>
        /// The eight ball
        /// </summary>
        public RulesMode Rules = RulesMode.EightBall;
        /// <summary>
        /// The intermediate
        /// </summary>
        public AIDifficulty Difficulty = AIDifficulty.Intermediate;
        /// <summary>
        /// The player name
        /// </summary>
        public string Player1Name = "Player 1";
        /// <summary>
        /// The player is ai
        /// </summary>
        public bool Player1IsAI;
        /// <summary>
        /// The player name
        /// </summary>
        public string Player2Name = "Player 2";
        /// <summary>
        /// The player name
        /// </summary>
        public string Player3Name = "Rival";
        /// <summary>
        /// The player is ai
        /// </summary>
        public bool Player2IsAI = true;
        /// <summary>
        /// The player is ai
        /// </summary>
        public bool Player3IsAI = true;
        /// <summary>
        /// The rules config
        /// </summary>
        public RulesConfig RuleConfig = new RulesConfig();
        /// <summary>
        /// The table id
        /// </summary>
        public string TableId = "classic";
        /// <summary>
        /// The ball set id
        /// </summary>
        public string BallSetId = "classic";
        /// <summary>
        /// The cue id
        /// </summary>
        public string CueId = "traditional";
        /// <summary>
        /// The seed
        /// </summary>
        public int Seed = 20260501;
        /// <summary>
        /// The training mode
        /// </summary>
        public bool TrainingMode;
        /// <summary>
        /// The empty
        /// </summary>
        public string ExerciseId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChallengeId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string CareerStageId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string TournamentId = string.Empty;

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The match setup</returns>
        public MatchSetup Clone() => new MatchSetup
        {
            Mode = Mode, Rules = Rules, Difficulty = Difficulty, Player1Name = Player1Name, Player1IsAI = Player1IsAI, Player2Name = Player2Name, Player3Name = Player3Name,
            Player2IsAI = Player2IsAI, Player3IsAI = Player3IsAI, RuleConfig = (RuleConfig ?? new RulesConfig()).Clone(),
            TableId = TableId, BallSetId = BallSetId, CueId = CueId, Seed = Seed, TrainingMode = TrainingMode, ExerciseId = ExerciseId,
            ChallengeId = ChallengeId, CareerStageId = CareerStageId, TournamentId = TournamentId
        };

        /// <summary>
        /// Fors the mode using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <param name="rules">The rules</param>
        /// <param name="diff">The diff</param>
        /// <returns>The </returns>
        public static MatchSetup ForMode(PoolGameMode mode, RulesMode rules = RulesMode.EightBall, AIDifficulty diff = AIDifficulty.Intermediate)
        {
            MatchSetup s = new MatchSetup { Mode = mode, Rules = mode == PoolGameMode.Practice ? RulesMode.FreePractice : rules, Difficulty = diff };
            s.RuleConfig = RulesConfig.ForMode(s.Rules);
            s.Player2IsAI = mode != PoolGameMode.LocalMultiplayer;
            s.TrainingMode = mode == PoolGameMode.Practice;
            if (mode == PoolGameMode.Career) s.Player2Name = "Career Rival";
            if (mode == PoolGameMode.Tournament) s.Player2Name = "Tournament Rival";
            return s;
        }
    }

    /// <summary>
    /// The pool event class
    /// </summary>
    public sealed class PoolEvent
    {
        /// <summary>
        /// The type
        /// </summary>
        public PoolEventType Type;
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The value
        /// </summary>
        public double Value;
        /// <summary>
        /// The ball
        /// </summary>
        public int BallA = -1;
        /// <summary>
        /// The ball
        /// </summary>
        public int BallB = -1;
        /// <summary>
        /// The pocket index
        /// </summary>
        public int PocketIndex = -1;
    }

    /// <summary>
    /// The pool names class
    /// </summary>
    public static class PoolNames
    {
        /// <summary>
        /// Modes the name using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        public static string ModeName(PoolGameMode mode)
        {
            switch (mode)
            {
                case PoolGameMode.QuickMatch: return "Quick Match";
                case PoolGameMode.Career: return "Career";
                case PoolGameMode.Tournament: return "Tournament";
                case PoolGameMode.Practice: return "Practice";
                case PoolGameMode.Challenge: return "Challenge";
                default: return "Local Multiplayer";
            }
        }

        /// <summary>
        /// Ruleses the name using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        public static string RulesName(RulesMode mode)
        {
            switch (mode)
            {
                case RulesMode.EightBall: return "8-Ball";
                case RulesMode.SimplifiedEightBall: return "Simplified 8-Ball";
                case RulesMode.NineBall: return "9-Ball";
                case RulesMode.QuickNine: return "Quick 9-Ball";
                case RulesMode.TenBall: return "10-Ball";
                case RulesMode.StraightPool: return "Straight Pool";
                case RulesMode.OnePocket: return "One Pocket";
                case RulesMode.Cutthroat: return "Cutthroat";
                default: return "Free Practice";
            }
        }

        /// <summary>
        /// Difficulties the name using the specified d
        /// </summary>
        /// <param name="d">The </param>
        /// <returns>The string</returns>
        public static string DifficultyName(AIDifficulty d)
        {
            switch (d)
            {
                case AIDifficulty.Beginner: return "Beginner";
                case AIDifficulty.Intermediate: return "Intermediate";
                case AIDifficulty.Advanced: return "Advanced";
                default: return "Professional";
            }
        }

        /// <summary>
        /// Helps the name using the specified h
        /// </summary>
        /// <param name="h">The </param>
        /// <returns>The string</returns>
        public static string HelpName(AimHelpMode h)
        {
            switch (h)
            {
                case AimHelpMode.None: return "No Aim Help";
                case AimHelpMode.BasicLine: return "Basic Direction Line";
                case AimHelpMode.FirstCollision: return "First Collision + Ghost Ball";
                case AimHelpMode.FullTrajectory: return "Full Trajectory Simulation";
                default: return "Training Assistant";
            }
        }

        /// <summary>
        /// Groups the name using the specified g
        /// </summary>
        /// <param name="g">The </param>
        /// <returns>The string</returns>
        public static string GroupName(PlayerGroup g)
        {
            switch (g)
            {
                case PlayerGroup.Solids: return "Solids 1-7";
                case PlayerGroup.Stripes: return "Stripes 9-15";
                default: return "Open Table";
            }
        }

        /// <summary>
        /// Ises the ball of group using the specified ball id
        /// </summary>
        /// <param name="ballId">The ball id</param>
        /// <param name="group">The group</param>
        /// <returns>The bool</returns>
        public static bool IsBallOfGroup(int ballId, PlayerGroup group)
        {
            if (group == PlayerGroup.Solids) return ballId >= 1 && ballId <= 7;
            if (group == PlayerGroup.Stripes) return ballId >= 9 && ballId <= 15;
            return false;
        }

        /// <summary>
        /// Opposites the g
        /// </summary>
        /// <param name="g">The </param>
        /// <returns>The player group</returns>
        public static PlayerGroup Opposite(PlayerGroup g) => g == PlayerGroup.Solids ? PlayerGroup.Stripes : g == PlayerGroup.Stripes ? PlayerGroup.Solids : PlayerGroup.None;
    }

    /// <summary>
    /// The pool math class
    /// </summary>
    public static class PoolMath
    {
        /// <summary>
        /// Clamps the v
        /// </summary>
        /// <param name="v">The </param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        public static float Clamp(float v, float a, float b) => Math.Max(a, Math.Min(b, v));
        /// <summary>
        /// Clamps the v
        /// </summary>
        /// <param name="v">The </param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The double</returns>
        public static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
        /// <summary>
        /// Clamps the 01 using the specified v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The float</returns>
        public static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
        /// <summary>
        /// Moves the towards using the specified cur
        /// </summary>
        /// <param name="cur">The cur</param>
        /// <param name="target">The target</param>
        /// <param name="delta">The delta</param>
        /// <returns>The float</returns>
        public static float MoveTowards(float cur, float target, float delta) => Math.Abs(target - cur) <= delta ? target : cur + Math.Sign(target - cur) * delta;
        /// <summary>
        /// Lengths the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The float</returns>
        public static float Length(float x, float y) => (float)Math.Sqrt(x * x + y * y);
        /// <summary>
        /// Normalizes the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public static void Normalize(ref float x, ref float y)
        {
            float l = Length(x, y);
            if (l > 1e-7f) { x /= l; y /= l; } else { x = 1f; y = 0f; }
        }
    }
}
