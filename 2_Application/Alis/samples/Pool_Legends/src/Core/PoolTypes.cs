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
    public static class PoolConstants
    {
        public const int Version = 1;
        public const string SaveHeader = "POOL_LEGENDS_SAVE_V1";
        public const string ProfileHeader = "POOL_LEGENDS_PROFILE_V1";
        public const string ScenarioHeader = "POOL_LEGENDS_SCENARIO_V1";
        public const string SaveEnd = "END";
        public const float FixedStep = 1f / 120f;
        public const float TableWidth = 2.24f;
        public const float TableHeight = 1.12f;
        public const float BallRadius = 0.0286f;
        public const float BallMass = 0.17f;
        public const float MaxShotSpeed = 8.6f;
        public const float CushionRestitution = 0.84f;
        public const float BallRestitution = 0.94f;
        public const float RollingFriction = 1.15f;
        public const float SlidingFriction = 2.05f;
        public const float SpinDecay = 1.35f;
        public const float StopSpeed = 0.012f;
        public const float MasseCurveStrength = 2.1f;
    }

    public enum PoolGameMode { QuickMatch = 0, Career = 1, Tournament = 2, Practice = 3, Challenge = 4, LocalMultiplayer = 5 }
    public enum RulesMode { EightBall = 0, SimplifiedEightBall = 1, NineBall = 2, QuickNine = 3, TenBall = 4, StraightPool = 5, OnePocket = 6, Cutthroat = 7, FreePractice = 8 }
    public enum AIDifficulty { Beginner = 0, Intermediate = 1, Advanced = 2, Professional = 3 }
    public enum AimHelpMode { None = 0, BasicLine = 1, FirstCollision = 2, FullTrajectory = 3, TrainingAssistant = 4 }
    public enum BallKind { Cue = 0, Solid = 1, Stripe = 2, Eight = 3, Special = 4 }
    public enum BallMotionState { Stationary = 0, Sliding = 1, Rolling = 2, Pocketed = 3 }
    public enum PlayerGroup { None = 0, Solids = 1, Stripes = 2 }
    public enum CueAnimState { Idle = 0, PullBack = 1, Forward = 2, FollowThrough = 3, Recover = 4 }
    public enum PoolScreen { MainMenu, ModeSelect, DifficultySelect, PlayerSelect, MatchSetup, Game, Career, Tournaments, Training, Editor, Statistics, Customization, Options, LoadGame }
    public enum PoolEventType { Menu, CueStrike, BallHit, Cushion, Pocket, Foul, TurnChange, Win, Lose, Ui, Challenge, Training, Save, BallPlace }
    public enum ExerciseObjective
    {
        StraightPocket, CutPocket, PowerZone, Backspin, Topspin, SideSpin, BankOneCushion, BankTwoCushions,
        SidePocket, CornerPocket, PositionZone, Combination, Defense, Safety, Carom, TwoBallsOneTurn, ClearTable, BankPocket, SpinPocket
    }
    public enum ScenarioPlayMode { FreePractice, EightBall, NineBall, TenBall, StraightPool, Challenge }

    public sealed class RulesConfig
    {
        public int RaceToRacks = 1;
        public int StraightPoolTarget = 25;
        public int OnePocketTarget = 8;
        public bool CallShot;
        public bool RequireRailAfterContact = true;
        public bool BreakRequiresFourCushions;
        public bool SimplifiedOpponentBallFoul;
        public bool MagicNineOnBreak = true;

        public RulesConfig Clone() => (RulesConfig)MemberwiseClone();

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

    public sealed class TableDef
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public string FeltAsset = string.Empty;
        public int FeltR, FeltG, FeltB;
        public int CushionR, CushionG, CushionB;
        public int WoodR, WoodG, WoodB;
        public int AccentR, AccentG, AccentB;
        public float Price;
        public int UnlockRating;
        public bool Default;
    }

    public static class TableCatalog
    {
        public static readonly TableDef[] All =
        {
            T("classic", "Classic Green", "Traditional tournament green baize with warm mahogany rails.", "Tables/felt_classic.bmp", 24, 122, 68, 14, 72, 40, 112, 64, 30, 242, 196, 92, 0, 0, true),
            T("blue", "Professional Blue", "Cool electric-blue cloth with dark walnut and steel-blue cushions.", "Tables/felt_blue.bmp", 28, 86, 158, 14, 50, 104, 74, 46, 28, 102, 186, 255, 1800, 1100),
            T("red", "Competition Red", "Bold crimson cloth with black lacquer rails and gold sights.", "Tables/felt_red.bmp", 142, 36, 42, 78, 18, 22, 34, 28, 26, 255, 176, 92, 2600, 1250),
            T("dark", "Midnight Table", "Deep slate cloth with gunmetal rails for low-light halls.", "Tables/felt_dark.bmp", 28, 38, 42, 14, 20, 24, 46, 52, 58, 142, 218, 206, 3400, 1350),
            T("luxury", "Luxury Royale", "Emerald-teal baize with ivory inlays and a private club finish.", "Tables/felt_luxury.bmp", 44, 78, 86, 20, 42, 48, 88, 62, 34, 255, 214, 124, 5200, 1500)
        };
        private static TableDef T(string id, string name, string desc, string felt, int fr, int fg, int fb, int cr, int cg, int cb, int wr, int wg, int wb, int ar, int ag, int ab, float price, int rating, bool isDefault = false)
            => new TableDef { Id = id, Name = name, Description = desc, FeltAsset = felt, FeltR = fr, FeltG = fg, FeltB = fb, CushionR = cr, CushionG = cg, CushionB = cb, WoodR = wr, WoodG = wg, WoodB = wb, AccentR = ar, AccentG = ag, AccentB = ab, Price = price, UnlockRating = rating, Default = isDefault };
        public static TableDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return All[0];
        }
    }

    public sealed class BallSetDef
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public int BadgeR, BadgeG, BadgeB;
        public int RingR, RingG, RingB;
        public int RingAlpha;
        public float Price;
        public int UnlockRating;
        public bool Default;
    }

    public static class BallSetCatalog
    {
        public static readonly BallSetDef[] All =
        {
            new BallSetDef { Id = "classic", Name = "Classic", Description = "Traditional ivory number badges and clean glossy finish.", BadgeR = 246, BadgeG = 244, BadgeB = 236, RingR = 255, RingG = 240, RingB = 200, RingAlpha = 0, Price = 0, UnlockRating = 0, Default = true },
            new BallSetDef { Id = "modern", Name = "Modern", Description = "Cool cyan badges with a crisp neon rim on every ball.", BadgeR = 176, BadgeG = 228, BadgeB = 244, RingR = 88, RingG = 206, RingB = 255, RingAlpha = 155, Price = 1400, UnlockRating = 1050 },
            new BallSetDef { Id = "custom", Name = "Custom Club", Description = "Gold-trimmed badges and diamond markers for a signature set.", BadgeR = 255, BadgeG = 230, BadgeB = 156, RingR = 255, RingG = 198, RingB = 92, RingAlpha = 180, Price = 2400, UnlockRating = 1250 }
        };
        public static BallSetDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return All[0];
        }
    }

    public sealed class CueDef
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public string AssetId = string.Empty;
        public int ShaftR, ShaftG, ShaftB;
        public int AccentR, AccentG, AccentB;
        public float Price;
        public int UnlockRating;
        public bool Default;
    }

    public static class CueCatalog
    {
        public static readonly CueDef[] All =
        {
            new CueDef { Id = "traditional", Name = "Traditional Wood", Description = "Hand-finished maple shaft with a classic brown Irish linen wrap.", AssetId = "traditional", ShaftR = 196, ShaftG = 138, ShaftB = 78, AccentR = 232, AccentG = 198, AccentB = 146, Price = 0, UnlockRating = 0, Default = true },
            new CueDef { Id = "professional", Name = "Professional", Description = "Matte carbon-black shaft, gold rings and a tournament taper.", AssetId = "professional", ShaftR = 56, ShaftG = 60, ShaftB = 68, AccentR = 226, AccentG = 192, AccentB = 96, Price = 1600, UnlockRating = 1080 },
            new CueDef { Id = "fibre", Name = "Fibre Tour", Description = "Low-deflection blue fibre shaft with a silver ferrule.", AssetId = "fibre", ShaftR = 58, ShaftG = 112, ShaftB = 168, AccentR = 176, AccentG = 214, AccentB = 236, Price = 2800, UnlockRating = 1220 },
            new CueDef { Id = "special", Name = "Legend Special", Description = "Limited royal purple and gold cue for champions.", AssetId = "special", ShaftR = 104, ShaftG = 58, ShaftB = 148, AccentR = 244, AccentG = 202, AccentB = 98, Price = 4800, UnlockRating = 1400 }
        };
        public static CueDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return All[0];
        }
    }

    public sealed class UiThemeDef
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public int PanelR, PanelG, PanelB;
        public int AccentR, AccentG, AccentB;
        public int TextR, TextG, TextB;
        public bool Default;
    }

    public static class UiThemeCatalog
    {
        public static readonly UiThemeDef[] All =
        {
            new UiThemeDef { Id = "emerald", Name = "Emerald Club", Description = "Green baize-inspired panels with warm brass accents.", PanelR = 12, PanelG = 26, PanelB = 20, AccentR = 255, AccentG = 208, AccentB = 104, TextR = 238, TextG = 242, TextB = 230, Default = true },
            new UiThemeDef { Id = "midnight", Name = "Midnight Blue", Description = "Deep navy panels with cool cyan highlights.", PanelR = 10, PanelG = 18, PanelB = 34, AccentR = 112, AccentG = 206, AccentB = 255, TextR = 232, TextG = 240, TextB = 252 },
            new UiThemeDef { Id = "royal", Name = "Royal Velvet", Description = "Plum panels with champagne-gold accents.", PanelR = 26, PanelG = 14, PanelB = 34, AccentR = 255, AccentG = 202, AccentB = 122, TextR = 246, TextG = 236, TextB = 246 }
        };
        public static UiThemeDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return All[0];
        }
    }

    public sealed class PoolSettings
    {
        public int MasterVolume = 85;
        public int MusicVolume = 55;
        public int SfxVolume = 78;
        public bool MusicEnabled = true;
        public bool SfxEnabled = true;
        public AimHelpMode AimHelp = AimHelpMode.FirstCollision;
        public bool ShowTrajectories = true;
        public bool ShowAngles = true;
        public bool ShowPowerBar = true;
        public bool ShowHudHints = true;
        public bool HighContrastBalls;
        public bool ColorblindSafe;
        public bool ScreenShake = true;
        public bool Particles = true;
        public bool AutoCallShot = true;
        public float MouseAimSensitivity = 1f;
        public float KeyAimSpeed = 1.7f;
        public int PowerStep = 4;
        public bool InvertPowerKeys;
        public string ThemeId = "emerald";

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

    public sealed class MatchSetup
    {
        public PoolGameMode Mode = PoolGameMode.QuickMatch;
        public RulesMode Rules = RulesMode.EightBall;
        public AIDifficulty Difficulty = AIDifficulty.Intermediate;
        public string Player1Name = "Player 1";
        public bool Player1IsAI;
        public string Player2Name = "Player 2";
        public string Player3Name = "Rival";
        public bool Player2IsAI = true;
        public bool Player3IsAI = true;
        public RulesConfig RuleConfig = new RulesConfig();
        public string TableId = "classic";
        public string BallSetId = "classic";
        public string CueId = "traditional";
        public int Seed = 20260501;
        public bool TrainingMode;
        public string ExerciseId = string.Empty;
        public string ChallengeId = string.Empty;
        public string CareerStageId = string.Empty;
        public string TournamentId = string.Empty;

        public MatchSetup Clone() => new MatchSetup
        {
            Mode = Mode, Rules = Rules, Difficulty = Difficulty, Player1Name = Player1Name, Player1IsAI = Player1IsAI, Player2Name = Player2Name, Player3Name = Player3Name,
            Player2IsAI = Player2IsAI, Player3IsAI = Player3IsAI, RuleConfig = (RuleConfig ?? new RulesConfig()).Clone(),
            TableId = TableId, BallSetId = BallSetId, CueId = CueId, Seed = Seed, TrainingMode = TrainingMode, ExerciseId = ExerciseId,
            ChallengeId = ChallengeId, CareerStageId = CareerStageId, TournamentId = TournamentId
        };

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

    public sealed class PoolEvent
    {
        public PoolEventType Type;
        public string Text = string.Empty;
        public float X, Y;
        public double Value;
        public int BallA = -1;
        public int BallB = -1;
        public int PocketIndex = -1;
    }

    public static class PoolNames
    {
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

        public static string GroupName(PlayerGroup g)
        {
            switch (g)
            {
                case PlayerGroup.Solids: return "Solids 1-7";
                case PlayerGroup.Stripes: return "Stripes 9-15";
                default: return "Open Table";
            }
        }

        public static bool IsBallOfGroup(int ballId, PlayerGroup group)
        {
            if (group == PlayerGroup.Solids) return ballId >= 1 && ballId <= 7;
            if (group == PlayerGroup.Stripes) return ballId >= 9 && ballId <= 15;
            return false;
        }

        public static PlayerGroup Opposite(PlayerGroup g) => g == PlayerGroup.Solids ? PlayerGroup.Stripes : g == PlayerGroup.Stripes ? PlayerGroup.Solids : PlayerGroup.None;
    }

    public static class PoolMath
    {
        public static float Clamp(float v, float a, float b) => Math.Max(a, Math.Min(b, v));
        public static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
        public static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
        public static float MoveTowards(float cur, float target, float delta) => Math.Abs(target - cur) <= delta ? target : cur + Math.Sign(target - cur) * delta;
        public static float Length(float x, float y) => (float)Math.Sqrt(x * x + y * y);
        public static void Normalize(ref float x, ref float y)
        {
            float l = Length(x, y);
            if (l > 1e-7f) { x /= l; y /= l; } else { x = 1f; y = 0f; }
        }
    }
}
