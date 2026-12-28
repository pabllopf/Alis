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

        /// <summary>Time limit in seconds for rush orders.</summary>
        public const float RushTimeLimit = 16f;

        /// <summary>Distance from the pan center where an ingredient is collected.</summary>
        public const float IngredientPickupRadius = 66f;

        /// <summary>Maximum ingredients present on the counter at the same time.</summary>
        public const int MaxIngredients = 3;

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
        /// <summary>
        /// The ingredients
        /// </summary>
        private readonly List<EggIngredient> _ingredients = new List<EggIngredient>();
        /// <summary>
        /// The ingredient timer
        /// </summary>
        private float _ingredientTimer;
        /// <summary>
        /// The ingredient random
        /// </summary>
        private uint _ingredientRandom = 0x16A11E55u;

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

        /// <summary>Gets the special order active in the current round.</summary>
        public EggOrder Order { get; private set; } = EggOrder.Standard;

        /// <summary>Gets active ingredient pickups on the counter.</summary>
        public IReadOnlyList<EggIngredient> Ingredients => _ingredients;

        /// <summary>Gets whether the current order has a countdown timer.</summary>
        public bool HasTimeLimit => Order == EggOrder.Rush;

        /// <summary>Gets remaining rush-order seconds, or zero when untimed.</summary>
        public float TimeRemaining { get; private set; }

        /// <summary>Gets whether the current round failed because the rush timer expired.</summary>
        public bool TimedOut { get; private set; }

        /// <summary>Gets the number of ingredients collected during the current round.</summary>
        public int CollectedIngredients { get; private set; }

        /// <summary>Gets the perfect-serving streak across rounds.</summary>
        public int Streak { get; private set; }

        /// <summary>Gets the best perfect streak achieved during the run.</summary>
        public int BestStreak { get; private set; }

        /// <summary>Gets the base points of the last served egg before bonuses.</summary>
        public int LastBasePoints { get; private set; }

        /// <summary>Gets the total bonus points awarded for the last served egg.</summary>
        public int LastBonus { get; private set; }

        /// <summary>Gets the value multiplier applied to collected ingredients.</summary>
        public int IngredientBonusPerItem => Order == EggOrder.Harvest ? 20 : 8;

        /// <summary>Gets the last ingredient collected by the pan.</summary>
        public EggIngredientKind LastCollectedIngredient { get; private set; }

        /// <summary>Gets a counter incremented each time an ingredient is collected.</summary>
        public int CollectSerial { get; private set; }

        /// <summary>Gets the letter grade awarded for the last served egg.</summary>
        public string LastGrade { get; private set; } = "C";

        /// <summary>Gets the points required for a given round.</summary>
        /// <param name="round">1-based round number.</param>
        /// <returns>Points needed to pass the round.</returns>
        public static int GetRoundGoal(int round)
        {
            return 60 + Math.Max(0, round - 1) * 18;
        }

        /// <summary>Returns the order scheduled for a round.</summary>
        /// <param name="round">1-based round number.</param>
        /// <returns>The active order.</returns>
        public static EggOrder GetOrderForRound(int round)
        {
            if (round <= 1)
            {
                return EggOrder.Standard;
            }

            switch ((round - 1) % 4)
            {
                case 1:
                    return EggOrder.Golden;
                case 2:
                    return EggOrder.Rush;
                case 3:
                    return EggOrder.Harvest;
                default:
                    return EggOrder.Standard;
            }
        }

        /// <summary>Returns the display name for an order.</summary>
        public static string GetOrderName(EggOrder order)
        {
            switch (order)
            {
                case EggOrder.Golden:
                    return "GOLDEN ORDER";
                case EggOrder.Rush:
                    return "RUSH ORDER";
                case EggOrder.Harvest:
                    return "HARVEST SPECIAL";
                default:
                    return "CHEF'S CHOICE";
            }
        }

        /// <summary>Returns the short description for an order.</summary>
        public static string GetOrderDescription(EggOrder order)
        {
            switch (order)
            {
                case EggOrder.Golden:
                    return "Perfect eggs pay +50% bonus";
                case EggOrder.Rush:
                    return "Beat the clock, serve before time runs out";
                case EggOrder.Harvest:
                    return "Collected ingredients are worth double";
                default:
                    return "Cook to the perfect window for top points";
            }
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
            Streak = 0;
            BestStreak = 0;
            Order = GetOrderForRound(Round);
            _ingredientRandom = 0x16A11E55u;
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

            Order = GetOrderForRound(Round);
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

            if (Order == EggOrder.Rush)
            {
                TimeRemaining = Math.Max(0f, TimeRemaining - deltaTime);
                if (TimeRemaining <= 0f)
                {
                    TimedOut = true;
                    CompleteCooking(EggDoneness.Burnt);
                    return;
                }
            }

            UpdateIngredients(deltaTime);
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

        /// <summary>Sets the active order for deterministic tests.</summary>
        internal void SetOrderForTest(EggOrder order)
        {
            Order = order;
            TimeRemaining = order == EggOrder.Rush ? RushTimeLimit : 0f;
            _ingredientTimer = order == EggOrder.Harvest ? 1.1f : 2.2f;
        }

        /// <summary>Adds an ingredient at the pan for deterministic tests.</summary>
        internal void AddIngredientForTest(EggIngredientKind kind)
        {
            _ingredients.Add(new EggIngredient { Kind = kind, X = PanX, Y = PanY, Lifetime = 5.8f });
        }

        /// <summary>
        /// Resets the round state
        /// </summary>
        private void ResetRoundState()
        {
            Doneness = 0f;
            CrackGrace = 0f;
            LastDoneness = EggDoneness.Raw;
            LastBasePoints = 0;
            LastPoints = 0;
            LastBonus = 0;
            LastRoundSuccess = false;
            LastGrade = "C";
            TimedOut = false;
            CollectedIngredients = 0;
            CollectSerial = 0;
            LastCollectedIngredient = EggIngredientKind.Salt;
            _ingredients.Clear();
            _ingredientTimer = Order == EggOrder.Harvest ? 1.1f : 2.2f;
            TimeRemaining = Order == EggOrder.Rush ? RushTimeLimit : 0f;
        }

        /// <summary>Spawns ingredients and collects any touched by the pan.</summary>
        private void UpdateIngredients(float deltaTime)
        {
            _ingredientTimer -= deltaTime;
            if (_ingredientTimer <= 0f && _ingredients.Count < MaxIngredients)
            {
                SpawnIngredient();
                _ingredientTimer = Order == EggOrder.Harvest ? 1.35f : 2.4f;
            }

            for (int i = _ingredients.Count - 1; i >= 0; i--)
            {
                EggIngredient ingredient = _ingredients[i];
                ingredient.Age += deltaTime;
                if (ingredient.Age >= ingredient.Lifetime)
                {
                    _ingredients.RemoveAt(i);
                    continue;
                }

                float dx = PanX - ingredient.X;
                float dy = PanY - ingredient.Y;
                if (dx * dx + dy * dy <= IngredientPickupRadius * IngredientPickupRadius)
                {
                    _ingredients.RemoveAt(i);
                    CollectedIngredients++;
                    LastCollectedIngredient = ingredient.Kind;
                    CollectSerial++;
                }
            }
        }

        /// <summary>Spawns one deterministic ingredient around the counter edges.</summary>
        private void SpawnIngredient()
        {
            _ingredientRandom = _ingredientRandom * 1664525u + 1013904223u;
            int lane = (int) (_ingredientRandom % 4u);
            float x;
            float y;
            if (lane == 0)
            {
                x = 214f + (_ingredientRandom >> 8 & 127u);
                y = 410f + (_ingredientRandom >> 16 & 127u);
            }
            else if (lane == 1)
            {
                x = 940f + (_ingredientRandom >> 8 & 127u);
                y = 410f + (_ingredientRandom >> 16 & 127u);
            }
            else if (lane == 2)
            {
                x = 240f + (_ingredientRandom >> 8 & 159u);
                y = 548f + (_ingredientRandom >> 16 & 31u);
            }
            else
            {
                x = 880f + (_ingredientRandom >> 8 & 159u);
                y = 548f + (_ingredientRandom >> 16 & 31u);
            }

            EggIngredientKind kind = (EggIngredientKind) (_ingredientRandom >> 24 & 3u);
            _ingredients.Add(new EggIngredient
            {
                Kind = kind,
                X = Clamp(x, PanMinX, PanMaxX),
                Y = Clamp(y, PanMinY, PanMaxY),
                Lifetime = 5.8f
            });
        }

        /// <summary>
        /// Completes the cooking using the specified doneness
        /// </summary>
        /// <param name="doneness">The doneness</param>
        private void CompleteCooking(EggDoneness doneness)
        {
            LastDoneness = doneness;
            LastBasePoints = CalculatePoints(SelectedEgg, doneness, Doneness);
            int bonus = 0;
            if (doneness == EggDoneness.Perfect)
            {
                Streak++;
                if (Streak > BestStreak)
                {
                    BestStreak = Streak;
                }

                if (Streak > 1)
                {
                    bonus += (Streak - 1) * 15;
                }

                if (Order == EggOrder.Golden)
                {
                    bonus += (int) Math.Round(LastBasePoints * 0.5f, MidpointRounding.AwayFromZero);
                }
                else if (Order == EggOrder.Rush)
                {
                    bonus += (int) Math.Round(LastBasePoints * 0.25f + TimeRemaining * 3f,
                        MidpointRounding.AwayFromZero);
                }
            }
            else
            {
                Streak = 0;
            }

            if (doneness == EggDoneness.Undercooked || doneness == EggDoneness.Perfect ||
                doneness == EggDoneness.Overcooked)
            {
                bonus += CollectedIngredients * IngredientBonusPerItem;
            }

            LastBonus = bonus;
            LastPoints = LastBasePoints + LastBonus;
            LastGrade = CalculateGrade(doneness, LastBonus);
            Score += LastPoints;
            if (Score > BestScore)
            {
                BestScore = Score;
                BeatRecordThisRun = true;
            }

            LastRoundSuccess = LastPoints >= RoundGoal;
            CrackGrace = 0f;
            TimeRemaining = 0f;
            _ingredients.Clear();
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

        /// <summary>Returns the letter grade for a cooked egg and its bonus.</summary>
        private static string CalculateGrade(EggDoneness doneness, int bonus)
        {
            if (doneness == EggDoneness.Perfect)
            {
                return bonus >= 40 ? "S" : bonus > 0 ? "A+" : "A";
            }

            if (doneness == EggDoneness.Overcooked || doneness == EggDoneness.Undercooked)
            {
                return "B";
            }

            return "C";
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
