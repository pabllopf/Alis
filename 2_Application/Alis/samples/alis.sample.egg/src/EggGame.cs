// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EggGame.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Egg
{
    /// <summary>
    ///     Identifies which screen the Egg cooking sample is showing.
    /// </summary>
    public enum EggScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Egg type selection before cracking the egg into the pan.</summary>
        ChoosingEgg,

        /// <summary>Whole egg waiting to be cracked into the frying pan.</summary>
        Cracking,

        /// <summary>Egg is cooking in the pan while the player controls heat by moving the pan.</summary>
        Cooking,

        /// <summary>Result summary after serving or burning an egg.</summary>
        RoundResult,

        /// <summary>Paused run.</summary>
        Paused,

        /// <summary>Finished run.</summary>
        GameOver
    }

    /// <summary>
    ///     Identifies the available egg types the player can cook.
    /// </summary>
    public enum EggType
    {
        /// <summary>Classic chicken egg with a golden yolk.</summary>
        Classic,

        /// <summary>Chicken egg with two yolks and a bigger reward.</summary>
        DoubleYolk,

        /// <summary>Large duck egg with a rich orange yolk.</summary>
        Duck,

        /// <summary>Small speckled quail egg with a delicate perfect window.</summary>
        Quail
    }

    /// <summary>
    ///     Identifies how well the egg was cooked when served.
    /// </summary>
    public enum EggDoneness
    {
        /// <summary>Still raw and runny.</summary>
        Raw,

        /// <summary>Set white but undercooked yolk.</summary>
        Undercooked,

        /// <summary>Cooked in the ideal doneness window.</summary>
        Perfect,

        /// <summary>Cooked past the ideal window but not fully burnt.</summary>
        Overcooked,

        /// <summary>Left on the heat too long.</summary>
        Burnt
    }

    /// <summary>
    ///     Static definition for one egg type available in the cooking game.
    /// </summary>
    public sealed class EggTypeInfo
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="EggTypeInfo"/> class
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="name">The name</param>
        /// <param name="description">The description</param>
        /// <param name="basePoints">The base points</param>
        /// <param name="perfectMin">The perfect min</param>
        /// <param name="perfectMax">The perfect max</param>
        /// <param name="burnAt">The burn at</param>
        /// <param name="heatRate">The heat rate</param>
        internal EggTypeInfo(EggType type, string name, string description, int basePoints,
            float perfectMin, float perfectMax, float burnAt, float heatRate)
        {
            Type = type;
            Name = name;
            Description = description;
            BasePoints = basePoints;
            PerfectMin = perfectMin;
            PerfectMax = perfectMax;
            BurnAt = burnAt;
            HeatRate = heatRate;
        }

        /// <summary>Gets the egg type identifier.</summary>
        public EggType Type { get; }

        /// <summary>Gets the display name.</summary>
        public string Name { get; }

        /// <summary>Gets the short cooking description.</summary>
        public string Description { get; }

        /// <summary>Gets the base points awarded for a perfect egg.</summary>
        public int BasePoints { get; }

        /// <summary>Gets the minimum doneness for the perfect window.</summary>
        public float PerfectMin { get; }

        /// <summary>Gets the maximum doneness for the perfect window.</summary>
        public float PerfectMax { get; }

        /// <summary>Gets the doneness where the egg burns.</summary>
        public float BurnAt { get; }

        /// <summary>Gets how quickly this egg type cooks at the same heat.</summary>
        public float HeatRate { get; }

        /// <summary>Gets the midpoint of the perfect doneness window.</summary>
        public float PerfectCenter => (PerfectMin + PerfectMax) * 0.5f;
    }

    /// <summary>
    ///     Deterministic fried-egg cooking simulation: choose an egg type, crack it into the pan,
    ///     move the pan over the heat to reach the perfect doneness window, serve it for points
    ///     and advance through increasingly demanding rounds until lives run out.
    /// </summary>
    public sealed class EggGame
    {
        /// <summary>Logical design width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical design height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Pan visual width in logical pixels.</summary>
        public const float PanWidth = 280f;

        /// <summary>Pan visual height in logical pixels.</summary>
        public const float PanHeight = 180f;

        /// <summary>Minimum pan center X.</summary>
        public const float PanMinX = 176f;

        /// <summary>Maximum pan center X.</summary>
        public const float PanMaxX = DesignWidth - 176f;

        /// <summary>Minimum pan center Y.</summary>
        public const float PanMinY = 384f;

        /// <summary>Maximum pan center Y.</summary>
        public const float PanMaxY = 580f;

        /// <summary>Pan movement speed used by keyboard control.</summary>
        public const float PanSpeed = 560f;

        /// <summary>Burner center X.</summary>
        public const float BurnerX = 640f;

        /// <summary>Burner center Y.</summary>
        public const float BurnerY = 492f;

        /// <summary>Horizontal position where the whole egg waits to be cracked.</summary>
        public const float ThrowX = DesignWidth * 0.5f;

        /// <summary>Maximum horizontal distance between the pan and the waiting egg.</summary>
        public const float ThrowAlignment = 92f;

        /// <summary>Distance from the burner where heat falls to zero.</summary>
        public const float HeatFalloff = 270f;

        /// <summary>Doneness gained per second at full heat with heat rate 1.</summary>
        public const float BaseCookRate = 0.25f;

        /// <summary>Time the egg spends dropping into the pan before it starts cooking.</summary>
        public const float CrackGraceDuration = 0.45f;

        /// <summary>Initial lives.</summary>
        public const int InitialLives = 3;

        /// <summary>Doneness below this value is still raw.</summary>
        public const float RawThreshold = 0.30f;

        /// <summary>
        /// The quail
        /// </summary>
        private static readonly EggTypeInfo[] Definitions =
        {
            new EggTypeInfo(EggType.Classic, "CLASSIC", "Golden yolk, balanced heat", 100, 0.90f, 1.16f, 1.78f, 1.00f),
            new EggTypeInfo(EggType.DoubleYolk, "DOUBLE YOLK", "Two yolks, fast set, big reward", 150, 0.96f, 1.18f, 1.72f, 1.12f),
            new EggTypeInfo(EggType.Duck, "DUCK EGG", "Large rich yolk, steady heat", 130, 0.88f, 1.20f, 1.86f, 0.88f),
            new EggTypeInfo(EggType.Quail, "QUAIL EGG", "Small, delicate, narrow window", 170, 0.78f, 0.98f, 1.58f, 1.28f)
        };

        /// <summary>
        /// The elapsed
        /// </summary>
        private float _elapsed;
        /// <summary>
        /// The cooking
        /// </summary>
        private EggScreen _screenBeforePause = EggScreen.Cooking;
        /// <summary>
        /// The target pan
        /// </summary>
        private float _targetPanX;
        /// <summary>
        /// The target pan
        /// </summary>
        private float _targetPanY;

        /// <summary>Initializes the game in the main menu.</summary>
        public EggGame()
        {
            MainMenu = new UiMenu(new[] { "Play", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Play Again", "Main Menu" });
            Screen = EggScreen.Menu;
            PanX = BurnerX;
            PanY = BurnerY;
            _targetPanX = PanX;
            _targetPanY = PanY;
        }

        /// <summary>Gets all available egg type definitions in selection order.</summary>
        public static IReadOnlyList<EggTypeInfo> EggTypes => Definitions;

        /// <summary>Gets the current screen.</summary>
        public EggScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets the currently selected egg type.</summary>
        public EggType SelectedType { get; private set; }

        /// <summary>Gets the selected egg type definition.</summary>
        public EggTypeInfo SelectedEgg => Definitions[(int) SelectedType];

        /// <summary>Gets the pan center X coordinate.</summary>
        public float PanX { get; private set; }

        /// <summary>Gets the pan center Y coordinate.</summary>
        public float PanY { get; private set; }

        /// <summary>Gets the current target pan X coordinate.</summary>
        public float PanTargetX => _targetPanX;

        /// <summary>Gets the current target pan Y coordinate.</summary>
        public float PanTargetY => _targetPanY;

        /// <summary>Gets whether the pan is positioned under the waiting whole egg.</summary>
        public bool IsPanUnderEgg => Math.Abs(PanX - ThrowX) <= ThrowAlignment;

        /// <summary>Gets the current heat level (0..1) under the pan.</summary>
        public float Heat
        {
            get
            {
                float dx = PanX - BurnerX;
                float dy = PanY - BurnerY;
                float distance = (float) Math.Sqrt(dx * dx + dy * dy);
                return Clamp(1f - distance / HeatFalloff, 0f, 1f);
            }
        }

        /// <summary>Gets the current egg doneness (0 raw, around 1 perfect, burns per type).</summary>
        public float Doneness { get; private set; }

        /// <summary>Gets the remaining crack drop animation time in seconds.</summary>
        public float CrackGrace { get; private set; }

        /// <summary>Gets the doneness band for the current Doneness value.</summary>
        public EggDoneness CurrentDoneness => EvaluateDoneness(Doneness);

        /// <summary>Gets the total score across all rounds.</summary>
        public int Score { get; private set; }

        /// <summary>Gets the best score achieved this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets whether the current run has beaten the previous session record.</summary>
        public bool BeatRecordThisRun { get; private set; }

        /// <summary>Gets the remaining lives.</summary>
        public int Lives { get; private set; } = InitialLives;

        /// <summary>Gets the current round starting at 1.</summary>
        public int Round { get; private set; } = 1;

        /// <summary>Gets the points required to clear the current round.</summary>
        public int RoundGoal => GetRoundGoal(Round);

        /// <summary>Gets the doneness quality of the last cooked egg.</summary>
        public EggDoneness LastDoneness { get; private set; } = EggDoneness.Raw;

        /// <summary>Gets the points earned by the last cooked egg.</summary>
        public int LastPoints { get; private set; }

        /// <summary>Gets whether the last cooked egg cleared the round.</summary>
        public bool LastRoundSuccess { get; private set; }

        /// <summary>Gets elapsed cooking/run seconds.</summary>
        public float Elapsed => _elapsed;

        /// <summary>Gets the points required for a given round.</summary>
        /// <param name="round">1-based round number.</param>
        /// <returns>Points needed to pass the round.</returns>
        public static int GetRoundGoal(int round)
        {
            return 60 + Math.Max(0, round - 1) * 18;
        }

        /// <summary>Starts a new run at the egg selection screen.</summary>
        public void StartGame()
        {
            Score = 0;
            BeatRecordThisRun = false;
            Lives = InitialLives;
            Round = 1;
            SelectedType = EggType.Classic;
            _elapsed = 0f;
            PanX = BurnerX;
            PanY = BurnerY;
            _targetPanX = PanX;
            _targetPanY = PanY;
            ResetRoundState();
            Screen = EggScreen.ChoosingEgg;
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = EggScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses the active cooking run.</summary>
        public void Pause()
        {
            if (Screen == EggScreen.Cracking || Screen == EggScreen.Cooking)
            {
                _screenBeforePause = Screen;
                Screen = EggScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused run.</summary>
        public void Resume()
        {
            if (Screen == EggScreen.Paused)
            {
                Screen = _screenBeforePause == EggScreen.Cracking ? EggScreen.Cracking : EggScreen.Cooking;
            }
        }

        /// <summary>Selects an egg type and moves to the cracking stage.</summary>
        /// <param name="type">Egg type to cook.</param>
        /// <returns>True when the selection was accepted.</returns>
        public bool SelectEgg(EggType type)
        {
            if (Screen != EggScreen.ChoosingEgg)
            {
                return false;
            }

            SelectedType = type;
            ResetRoundState();
            Screen = EggScreen.Cracking;
            return true;
        }

        /// <summary>Cracks the selected whole egg into the frying pan.</summary>
        /// <returns>True when the egg started cooking.</returns>
        public bool CrackEgg()
        {
            if (Screen != EggScreen.Cracking || !IsPanUnderEgg)
            {
                return false;
            }

            ResetRoundState();
            CrackGrace = CrackGraceDuration;
            Screen = EggScreen.Cooking;
            return true;
        }

        /// <summary>Serves the egg currently in the pan and evaluates its doneness.</summary>
        /// <returns>True when the egg was served.</returns>
        public bool ServeEgg()
        {
            if (Screen != EggScreen.Cooking || CrackGrace > 0f)
            {
                return false;
            }

            CompleteCooking(EvaluateDoneness(Doneness));
            return true;
        }

        /// <summary>Continues from the round result to the next round or retry.</summary>
        /// <returns>True when the result was acknowledged.</returns>
        public bool ContinueAfterRound()
        {
            if (Screen != EggScreen.RoundResult)
            {
                return false;
            }

            if (LastRoundSuccess)
            {
                Round++;
            }

            PanX = BurnerX;
            PanY = BurnerY;
            _targetPanX = PanX;
            _targetPanY = PanY;
            ResetRoundState();
            Screen = EggScreen.ChoosingEgg;
            return true;
        }

        /// <summary>Advances the cooking simulation by one frame.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="targetPanX">Target pan center X (mouse position).</param>
        /// <param name="targetPanY">Target pan center Y (mouse position).</param>
        public void Update(float deltaTime, float targetPanX, float targetPanY)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            if (Screen == EggScreen.Menu || Screen == EggScreen.Paused || Screen == EggScreen.GameOver ||
                Screen == EggScreen.RoundResult)
            {
                return;
            }

            _elapsed += deltaTime;
            if (Screen == EggScreen.Cracking || Screen == EggScreen.Cooking)
            {
                _targetPanX = Clamp(targetPanX, PanMinX, PanMaxX);
                _targetPanY = Clamp(targetPanY, PanMinY, PanMaxY);
                float follow = 1f - (float) Math.Exp(-18f * deltaTime);
                PanX += (_targetPanX - PanX) * follow;
                PanY += (_targetPanY - PanY) * follow;
                PanX = Clamp(PanX, PanMinX, PanMaxX);
                PanY = Clamp(PanY, PanMinY, PanMaxY);
            }

            if (Screen != EggScreen.Cooking)
            {
                return;
            }

            if (CrackGrace > 0f)
            {
                CrackGrace = Math.Max(0f, CrackGrace - deltaTime);
                return;
            }

            float heat = Heat;
            if (heat > 0.001f)
            {
                Doneness += deltaTime * BaseCookRate * SelectedEgg.HeatRate * heat;
            }

            if (Doneness >= SelectedEgg.BurnAt)
            {
                Doneness = SelectedEgg.BurnAt;
                CompleteCooking(EggDoneness.Burnt);
            }
        }

        /// <summary>Evaluates a doneness value against the selected egg's windows.</summary>
        /// <param name="doneness">Doneness value.</param>
        /// <returns>The resulting doneness band.</returns>
        public EggDoneness EvaluateDoneness(float doneness)
        {
            if (doneness < RawThreshold)
            {
                return EggDoneness.Raw;
            }

            EggTypeInfo egg = SelectedEgg;
            if (doneness < egg.PerfectMin)
            {
                return EggDoneness.Undercooked;
            }

            if (doneness <= egg.PerfectMax)
            {
                return EggDoneness.Perfect;
            }

            if (doneness < egg.BurnAt)
            {
                return EggDoneness.Overcooked;
            }

            return EggDoneness.Burnt;
        }

        /// <summary>Calculates points for a doneness quality and value.</summary>
        /// <param name="egg">Egg definition.</param>
        /// <param name="quality">Doneness quality band.</param>
        /// <param name="doneness">Raw doneness value.</param>
        /// <returns>Points awarded.</returns>
        public static int CalculatePoints(EggTypeInfo egg, EggDoneness quality, float doneness)
        {
            if (egg == null)
            {
                return 0;
            }

            switch (quality)
            {
                case EggDoneness.Perfect:
                    float half = (egg.PerfectMax - egg.PerfectMin) * 0.5f;
                    float closeness = half <= 0.0001f
                        ? 1f
                        : 1f - Math.Min(1f, Math.Abs(doneness - egg.PerfectCenter) / half);
                    int bonus = (int) Math.Round(egg.BasePoints * 0.15f * closeness, MidpointRounding.AwayFromZero);
                    return egg.BasePoints + bonus;
                case EggDoneness.Undercooked:
                    return (int) Math.Round(egg.BasePoints * 0.35f, MidpointRounding.AwayFromZero);
                case EggDoneness.Overcooked:
                    return (int) Math.Round(egg.BasePoints * 0.30f, MidpointRounding.AwayFromZero);
                default:
                    return 0;
            }
        }

        /// <summary>Places the pan for deterministic tests.</summary>
        internal void SetPanForTest(float x, float y)
        {
            PanX = Clamp(x, PanMinX, PanMaxX);
            PanY = Clamp(y, PanMinY, PanMaxY);
            _targetPanX = PanX;
            _targetPanY = PanY;
        }

        /// <summary>Sets doneness for deterministic tests.</summary>
        internal void SetDonenessForTest(float doneness)
        {
            Doneness = Math.Max(0f, doneness);
        }

        /// <summary>
        /// Resets the round state
        /// </summary>
        private void ResetRoundState()
        {
            Doneness = 0f;
            CrackGrace = 0f;
            LastDoneness = EggDoneness.Raw;
            LastPoints = 0;
            LastRoundSuccess = false;
        }

        /// <summary>
        /// Completes the cooking using the specified doneness
        /// </summary>
        /// <param name="doneness">The doneness</param>
        private void CompleteCooking(EggDoneness doneness)
        {
            LastDoneness = doneness;
            LastPoints = CalculatePoints(SelectedEgg, doneness, Doneness);
            Score += LastPoints;
            if (Score > BestScore)
            {
                BestScore = Score;
                BeatRecordThisRun = true;
            }

            LastRoundSuccess = LastPoints >= RoundGoal;
            CrackGrace = 0f;
            if (!LastRoundSuccess)
            {
                Lives--;
                if (Lives <= 0)
                {
                    Lives = 0;
                    Screen = EggScreen.GameOver;
                    GameOverMenu.Select(0);
                    return;
                }
            }

            Screen = EggScreen.RoundResult;
        }

        /// <summary>
        /// Clamps the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}
