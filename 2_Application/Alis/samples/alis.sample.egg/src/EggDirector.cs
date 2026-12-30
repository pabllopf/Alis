// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EggDirector.cs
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
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.Egg
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Egg cooking sample.
    /// </summary>
    public sealed class EggDirector : ImmediateModeGame
    {
        /// <summary>
        /// The card width
        /// </summary>
        private const float CardWidth = 280f;
        /// <summary>
        /// The card height
        /// </summary>
        private const float CardHeight = 320f;
        /// <summary>
        /// The card gap
        /// </summary>
        private const float CardGap = 16f;
        /// <summary>
        /// The card top
        /// </summary>
        private const float CardTop = 176f;
        /// <summary>
        /// The main menu top
        /// </summary>
        private const float MainMenuTop = 470f;
        /// <summary>
        /// The pause menu top
        /// </summary>
        private const float PauseMenuTop = 320f;
        /// <summary>
        /// The game over menu top
        /// </summary>
        private const float GameOverMenuTop = 430f;
        /// <summary>
        /// The doneness meter left
        /// </summary>
        private const float DonenessMeterLeft = 370f;
        /// <summary>
        /// The doneness meter width
        /// </summary>
        private const float DonenessMeterWidth = 540f;
        /// <summary>
        /// The doneness meter max
        /// </summary>
        private const float DonenessMeterMax = 2f;
        /// <summary>Theme shared by all custom widgets in the Egg sample.</summary>
        private readonly UiWidgetTheme _theme = EggUi.CreateTheme();

        /// <summary>
        /// The egg game
        /// </summary>
        private readonly EggGame _game = new EggGame();
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _rawEggs = new Image[4];
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[][] _cookedEggs = new Image[4][];
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _flames = new Image[3];
        /// <summary>
        /// Ingredient sprites indexed by <see cref="EggIngredientKind" />.
        /// </summary>
        private readonly Image[] _ingredientSprites = new Image[4];
        /// <summary>
        /// The kitchen effect
        /// </summary>
        private readonly List<KitchenEffect> _effects = new List<KitchenEffect>();
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>Looping warm pan sizzle while cooking.</summary>
        private AudioSource _sizzleLoop;
        /// <summary>Whether the sizzle loop is active.</summary>
        private bool _sizzlePlaying;
        /// <summary>Previous pan X for movement audio detection.</summary>
        private float _lastPanX;
        /// <summary>Previous pan Y for movement audio detection.</summary>
        private float _lastPanY;
        /// <summary>Cooldown before the next subtle pan movement sound.</summary>
        private float _panSoundCooldown;
        /// <summary>Timer for oil-pop particle emission.</summary>
        private float _oilTimer = 0.12f;
        /// <summary>Remaining golden perfect-serve flash.</summary>
        private float _perfectFlash;
        /// <summary>Remaining red burnt flash.</summary>
        private float _burnFlash;
        /// <summary>Remaining shake time for burn feedback.</summary>
        private float _panShakeTime;
        /// <summary>Floating score/streak popup timer.</summary>
        private float _popupTime;
        /// <summary>Floating score/streak popup text.</summary>
        private string _popupText = string.Empty;
        /// <summary>New order banner timer.</summary>
        private float _orderBannerTime;
        /// <summary>Previously seen order to announce changes.</summary>
        private EggOrder _lastAnnouncedOrder = EggOrder.Standard;
        /// <summary>
        /// The background
        /// </summary>
        private Image _background;
        /// <summary>
        /// The burner
        /// </summary>
        private Image _burner;
        /// <summary>
        /// The pan
        /// </summary>
        private Image _pan;
        /// <summary>
        /// The plate
        /// </summary>
        private Image _plate;
        /// <summary>
        /// The heart
        /// </summary>
        private Image _heart;
        /// <summary>
        /// The heart empty
        /// </summary>
        private Image _heartEmpty;
        /// <summary>
        /// The star
        /// </summary>
        private Image _star;
        /// <summary>
        /// The steam
        /// </summary>
        private Image _steam;
        /// <summary>
        /// The smoke
        /// </summary>
        private Image _smoke;
        /// <summary>
        /// The sparkle
        /// </summary>
        private Image _sparkle;
        /// <summary>
        /// The shell left
        /// </summary>
        private Image _shellLeft;
        /// <summary>
        /// The shell right
        /// </summary>
        private Image _shellRight;
        /// <summary>
        /// The white overlay
        /// </summary>
        private Image _whiteOverlay;
        /// <summary>
        /// The logo
        /// </summary>
        private Image _logo;
        /// <summary>
        /// The left
        /// </summary>
        private bool _left;
        /// <summary>
        /// The right
        /// </summary>
        private bool _right;
        /// <summary>
        /// The up
        /// </summary>
        private bool _up;
        /// <summary>
        /// The down
        /// </summary>
        private bool _down;
        /// <summary>
        /// The visual time
        /// </summary>
        private float _visualTime;
        /// <summary>
        /// The steam timer
        /// </summary>
        private float _steamTimer;
        /// <summary>
        /// The egg choice index
        /// </summary>
        private int _eggChoiceIndex;
        /// <summary>
        /// The hovered egg card
        /// </summary>
        private int _hoveredEggCard = -1;
        /// <summary>
        /// The menu
        /// </summary>
        private EggScreen _lastKnownScreen = EggScreen.Menu;
        /// <summary>
        /// The cooking
        /// </summary>
        private EggScreen _lastNonPausedScreen = EggScreen.Cooking;
        /// <summary>
        /// The visual random
        /// </summary>
        private uint _visualRandom = 0xE660C0DEu;
        /// <summary>
        /// Last observed ingredient collection counter.
        /// </summary>
        private int _lastCollectSerial;
        /// <summary>Logical pointer position for hover feedback.</summary>
        private float _pointerX;
        /// <summary>Logical pointer Y position for hover feedback.</summary>
        private float _pointerY;
        /// <summary>Whether the pointer has reported data.</summary>
        private bool _hasPointer;

        /// <summary>
        /// The kitchen effect kind enum
        /// </summary>
        private enum KitchenEffectKind
        {
            /// <summary>
            /// The steam kitchen effect kind
            /// </summary>
            Steam,
            /// <summary>
            /// The smoke kitchen effect kind
            /// </summary>
            Smoke,
            /// <summary>
            /// The sparkle kitchen effect kind
            /// </summary>
            Sparkle,
            /// <summary>
            /// The shell left kitchen effect kind
            /// </summary>
            ShellLeft,
            /// <summary>
            /// The shell right kitchen effect kind
            /// </summary>
            ShellRight,
            /// <summary>Small toasted crumb particle.</summary>
            Crumb,
            /// <summary>Hot oil pop particle.</summary>
            OilPop,
            /// <summary>Golden star burst particle.</summary>
            Star
        }

        /// <summary>
        /// The kitchen effect class
        /// </summary>
        private sealed class KitchenEffect
        {
            /// <summary>
            /// Gets or sets the value of the kind
            /// </summary>
            public KitchenEffectKind Kind { get; set; }
            /// <summary>
            /// Gets or sets the value of the x
            /// </summary>
            public float X { get; set; }
            /// <summary>
            /// Gets or sets the value of the y
            /// </summary>
            public float Y { get; set; }
            /// <summary>
            /// Gets or sets the value of the vx
            /// </summary>
            public float Vx { get; set; }
            /// <summary>
            /// Gets or sets the value of the vy
            /// </summary>
            public float Vy { get; set; }
            /// <summary>
            /// Gets or sets the value of the age
            /// </summary>
            public float Age { get; set; }
            /// <summary>
            /// Gets or sets the value of the duration
            /// </summary>
            public float Duration { get; set; }
            /// <summary>
            /// Gets or sets the value of the size
            /// </summary>
            public float Size { get; set; }
            /// <summary>
            /// Gets or sets the value of the rotation
            /// </summary>
            public float Rotation { get; set; }
            /// <summary>
            /// Gets or sets the value of the rotation speed
            /// </summary>
            public float RotationSpeed { get; set; }
            /// <summary>Gets or sets the particle tint.</summary>
            public Color Color { get; set; }
            /// <summary>Gets or sets the gravity scale for falling particles.</summary>
            public bool Gravity { get; set; }
        }

        /// <summary>
        /// Adds the alpha using the specified r
        /// </summary>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color WithAlpha(int r, int g, int b, byte alpha) => new Color(r, g, b, (int) alpha);

        /// <summary>Gets the pure game simulation.</summary>
        public EggGame Game => _game;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static EggDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Loads kitchen sprites, eggs and the soundtrack.</summary>
        protected override void OnGameStart()
        {
            _background = TryLoadImage("bg_kitchen.bmp");
            _burner = TryLoadImage("burner_base.bmp");
            _pan = TryLoadImage("pan_top.bmp") ?? TryLoadImage("sarten.bmp");
            _plate = TryLoadImage("plate.bmp") ?? TryLoadImage("vitro.bmp");
            Image legacyEgg = TryLoadImage("egg.bmp");
            _heart = TryLoadImage("ui_heart.bmp");
            _heartEmpty = TryLoadImage("ui_heart_empty.bmp");
            _star = TryLoadImage("ui_star.bmp");
            _steam = TryLoadImage("fx_steam.bmp");
            _smoke = TryLoadImage("fx_smoke.bmp");
            _sparkle = TryLoadImage("fx_sparkle.bmp");
            _shellLeft = TryLoadImage("fx_shell_left.bmp");
            _shellRight = TryLoadImage("fx_shell_right.bmp");
            _whiteOverlay = TryLoadImage("ui_white.bmp");
            _logo = TryLoadImage("app.bmp");
            for (int i = 0; i < _flames.Length; i++)
            {
                _flames[i] = TryLoadImage("flame_" + i + ".bmp");
            }

            _ingredientSprites[0] = TryLoadImage("ingredient_salt.bmp");
            _ingredientSprites[1] = TryLoadImage("ingredient_pepper.bmp");
            _ingredientSprites[2] = TryLoadImage("ingredient_chili.bmp");
            _ingredientSprites[3] = TryLoadImage("ingredient_herb.bmp");

            for (int i = 0; i < EggGame.EggTypes.Count; i++)
            {
                string key = EggKey(EggGame.EggTypes[i].Type);
                _rawEggs[i] = TryLoadImage("egg_" + key + "_raw.bmp") ?? legacyEgg;
                _cookedEggs[i] = new Image[5];
                for (int stage = 0; stage < 5; stage++)
                {
                    _cookedEggs[i][stage] = TryLoadImage("egg_" + key + "_" + stage + ".bmp");
                }
            }

            _music = CreateAudioSource("soundtrack.wav", true, 48f);
            _sizzleLoop = CreateAudioSource("sizzle_loop.wav", true, 18f);
            _lastPanX = _game.PanX;
            _lastPanY = _game.PanY;
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates cooking, pointer input, visual effects and transitions.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _visualTime += deltaTime;
            EggScreen beforeScreen = _lastKnownScreen;
            Vector2F pointer = GetPointerLogical(out bool hasPointer);
            _hasPointer = hasPointer;
            _pointerX = pointer.X;
            _pointerY = pointer.Y;
            UpdateEggCardHover(pointer, hasPointer);
            bool pointerPressed = Context != null && Context.Pointer.WasPressed(PointerButton.Left);
            HandlePointer(pointer, hasPointer, pointerPressed);

            float targetX = _game.PanX;
            float targetY = _game.PanY;
            if (_game.Screen == EggScreen.Cracking || _game.Screen == EggScreen.Cooking)
            {
                if (_left || _right || _up || _down)
                {
                    float moveX = (_right ? 1f : 0f) - (_left ? 1f : 0f);
                    float moveY = (_down ? 1f : 0f) - (_up ? 1f : 0f);
                    float step = EggGame.PanSpeed * Math.Max(deltaTime, 0.016f);
                    targetX += moveX * step;
                    targetY += moveY * step;
                }
                else if (hasPointer)
                {
                    targetX = pointer.X;
                    targetY = pointer.Y;
                }
            }

            _game.Update(deltaTime, targetX, targetY);
            HandleIngredientCollection();
            EggScreen afterScreen = _game.Screen;
            HandleScreenTransition(beforeScreen, afterScreen);
            if (afterScreen == EggScreen.Cooking || afterScreen == EggScreen.Cracking)
            {
                _lastNonPausedScreen = afterScreen;
            }

            if (afterScreen == EggScreen.Cooking)
            {
                UpdateSteam(deltaTime);
                UpdateCookingEffects(deltaTime);
            }

            if (_game.Order != _lastAnnouncedOrder)
            {
                _lastAnnouncedOrder = _game.Order;
                _orderBannerTime = 1.45f;
                PlaySound("order.wav", 52f);
            }

            UpdatePanFeedback(deltaTime, beforeScreen, afterScreen);
            UpdateSizzleAudio(afterScreen);
            UpdateEffects(deltaTime);
            if (_perfectFlash > 0f) _perfectFlash = Math.Max(0f, _perfectFlash - deltaTime);
            if (_burnFlash > 0f) _burnFlash = Math.Max(0f, _burnFlash - deltaTime);
            if (_popupTime > 0f) _popupTime = Math.Max(0f, _popupTime - deltaTime);
            if (_orderBannerTime > 0f) _orderBannerTime = Math.Max(0f, _orderBannerTime - deltaTime);
            _lastKnownScreen = afterScreen;
        }

        /// <summary>Handles keyboard controls for menus, egg selection, pan and serving.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {

            if (key == ConsoleKey.F8)
            {
                SampleLocalization.Toggle();
                return;
            }
            UpdateMovement(key, true);
            switch (_game.Screen)
            {
                case EggScreen.Menu:
                    NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case EggScreen.ChoosingEgg:
                    if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
                    {
                        _eggChoiceIndex = (_eggChoiceIndex + 3) % EggGame.EggTypes.Count;
                        PlaySound("select.wav", 32f);
                    }
                    else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D)
                    {
                        _eggChoiceIndex = (_eggChoiceIndex + 1) % EggGame.EggTypes.Count;
                        PlaySound("select.wav", 32f);
                    }
                    else if (key == ConsoleKey.D1 || key == ConsoleKey.NumPad1)
                    {
                        _eggChoiceIndex = 0;
                        PlaySound("select.wav", 32f);
                    }
                    else if (key == ConsoleKey.D2 || key == ConsoleKey.NumPad2)
                    {
                        _eggChoiceIndex = 1;
                        PlaySound("select.wav", 32f);
                    }
                    else if (key == ConsoleKey.D3 || key == ConsoleKey.NumPad3)
                    {
                        _eggChoiceIndex = 2;
                        PlaySound("select.wav", 32f);
                    }
                    else if (key == ConsoleKey.D4 || key == ConsoleKey.NumPad4)
                    {
                        _eggChoiceIndex = 3;
                        PlaySound("select.wav", 32f);
                    }
                    else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        _game.SelectEgg((EggType) _eggChoiceIndex);
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        ReturnToMenu();
                    }

                    break;
                case EggScreen.Cracking:
                    if (key == ConsoleKey.Spacebar || key == ConsoleKey.Enter)
                    {
                        _game.CrackEgg();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }

                    break;
                case EggScreen.Cooking:
                    if (key == ConsoleKey.Spacebar || key == ConsoleKey.Enter)
                    {
                        _game.ServeEgg();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }

                    break;
                case EggScreen.RoundResult:
                    if (key == ConsoleKey.Spacebar || key == ConsoleKey.Enter || key == ConsoleKey.Escape)
                    {
                        _game.ContinueAfterRound();
                    }

                    break;
                case EggScreen.Paused:
                    NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case EggScreen.GameOver:
                    NavigateOrActivate(key, _game.GameOverMenu, ActivateGameOverMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        ReturnToMenu();
                    }

                    break;
            }
        }

        /// <summary>Keeps movement flags synchronized while keys are held.</summary>
        /// <param name="key">Held key.</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            UpdateMovement(key, true);
        }

        /// <summary>Clears movement flags on release.</summary>
        /// <param name="key">Released key.</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            UpdateMovement(key, false);
        }

        /// <summary>Stops soundtrack playback on exit.</summary>
        protected override void OnGameExit()
        {
            try
            {
                _music.Stop();
                _sizzleLoop.Stop();
            }
            catch (Exception)
            {
            }

            _sizzlePlaying = false;
        }

        /// <summary>
        /// Updates the movement using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="down">The down</param>
        private void UpdateMovement(ConsoleKey key, bool down)
        {
            if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
            {
                _left = down;
            }
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D)
            {
                _right = down;
            }
            else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _up = down;
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _down = down;
            }
        }

        /// <summary>
        /// Navigates the or activate using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="menu">The menu</param>
        /// <param name="activate">The activate</param>
        private static void NavigateOrActivate(ConsoleKey key, UiMenu menu, Action activate)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                menu.MoveSelection(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                menu.MoveSelection(1);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                activate();
            }
        }

        /// <summary>
        /// Activates the main menu
        /// </summary>
        private void ActivateMainMenu()
        {
            string item = _game.MainMenu.SelectedItem;
            if (item == "Play")
            {
                StartRun();
            }
            else if (item == "Quit")
            {
                Context?.Exit();
            }
        }

        /// <summary>
        /// Activates the pause menu
        /// </summary>
        private void ActivatePauseMenu()
        {
            string item = _game.PauseMenu.SelectedItem;
            if (item == "Resume")
            {
                _game.Resume();
            }
            else if (item == "Restart")
            {
                StartRun();
            }
            else if (item == "Main Menu")
            {
                ReturnToMenu();
            }
        }

        /// <summary>
        /// Activates the game over menu
        /// </summary>
        private void ActivateGameOverMenu()
        {
            string item = _game.GameOverMenu.SelectedItem;
            if (item == "Play Again")
            {
                StartRun();
            }
            else if (item == "Main Menu")
            {
                ReturnToMenu();
            }
        }

        /// <summary>
        /// Starts the run
        /// </summary>
        private void StartRun()
        {
            _game.StartGame();
            _eggChoiceIndex = 0;
            _hoveredEggCard = -1;
            _effects.Clear();
            _steamTimer = 0f;
            _lastNonPausedScreen = EggScreen.ChoosingEgg;
            _lastCollectSerial = _game.CollectSerial;
        }

        /// <summary>
        /// Returns the to menu
        /// </summary>
        private void ReturnToMenu()
        {
            _game.ReturnToMenu();
            _effects.Clear();
            _steamTimer = 0f;
            _hoveredEggCard = -1;
            _lastCollectSerial = _game.CollectSerial;
        }

        /// <summary>
        /// Gets the pointer logical using the specified has pointer
        /// </summary>
        /// <param name="hasPointer">The has pointer</param>
        /// <returns>The vector</returns>
        private Vector2F GetPointerLogical(out bool hasPointer)
        {
            hasPointer = false;
            if (Context?.Pointer == null || !Context.Pointer.HasData)
            {
                return Vector2F.Zero;
            }

            hasPointer = true;
            return Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
        }

        /// <summary>
        /// Updates the egg card hover using the specified point
        /// </summary>
        /// <param name="point">The point</param>
        /// <param name="hasPointer">The has pointer</param>
        private void UpdateEggCardHover(Vector2F point, bool hasPointer)
        {
            if (_game.Screen != EggScreen.ChoosingEgg || !hasPointer || !TryGetEggCard(point, out int index))
            {
                _hoveredEggCard = -1;
                return;
            }

            _hoveredEggCard = index;
        }

        /// <summary>
        /// Handles the pointer using the specified point
        /// </summary>
        /// <param name="point">The point</param>
        /// <param name="hasPointer">The has pointer</param>
        /// <param name="pressed">The pressed</param>
        private void HandlePointer(Vector2F point, bool hasPointer, bool pressed)
        {
            if (!pressed)
            {
                return;
            }

            switch (_game.Screen)
            {
                case EggScreen.Menu:
                    TryPointer(_game.MainMenu, point, MainMenuTop, ActivateMainMenu);
                    break;
                case EggScreen.ChoosingEgg:
                    if (hasPointer && TryGetEggCard(point, out int index))
                    {
                        _eggChoiceIndex = index;
                        _game.SelectEgg((EggType) index);
                    }

                    break;
                case EggScreen.Cracking:
                    _game.CrackEgg();
                    break;
                case EggScreen.Cooking:
                    _game.ServeEgg();
                    break;
                case EggScreen.RoundResult:
                    _game.ContinueAfterRound();
                    break;
                case EggScreen.Paused:
                    TryPointer(_game.PauseMenu, point, PauseMenuTop, ActivatePauseMenu);
                    break;
                case EggScreen.GameOver:
                    TryPointer(_game.GameOverMenu, point, GameOverMenuTop, ActivateGameOverMenu);
                    break;
            }
        }

        /// <summary>
        /// Tries the pointer using the specified menu
        /// </summary>
        /// <param name="menu">The menu</param>
        /// <param name="point">The point</param>
        /// <param name="topY">The top</param>
        /// <param name="activate">The activate</param>
        private static void TryPointer(UiMenu menu, Vector2F point, float topY, Action activate)
        {
            int hit = menu.HitTest(point.X, point.Y, 640f, topY);
            if (hit >= 0)
            {
                menu.Select(hit);
                activate();
            }
        }

        /// <summary>
        /// Tries the get egg card using the specified point
        /// </summary>
        /// <param name="point">The point</param>
        /// <param name="index">The index</param>
        /// <returns>The bool</returns>
        private static bool TryGetEggCard(Vector2F point, out int index)
        {
            index = -1;
            if (point.Y < CardTop || point.Y > CardTop + CardHeight)
            {
                return false;
            }

            float totalWidth = EggGame.EggTypes.Count * CardWidth + (EggGame.EggTypes.Count - 1) * CardGap;
            float startX = (EggGame.DesignWidth - totalWidth) * 0.5f;
            for (int i = 0; i < EggGame.EggTypes.Count; i++)
            {
                float x = startX + i * (CardWidth + CardGap);
                if (point.X >= x && point.X <= x + CardWidth)
                {
                    index = i;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Handles the screen transition using the specified before
        /// </summary>
        /// <param name="before">The before</param>
        /// <param name="after">The after</param>
        private void HandleScreenTransition(EggScreen before, EggScreen after)
        {
            if (before == EggScreen.ChoosingEgg && after == EggScreen.Cracking)
            {
                PlaySound("select.wav", 42f);
            }
            else if (before == EggScreen.Cracking && after == EggScreen.Cooking)
            {
                SpawnShellBurst();
                PlaySound("crack.wav", 72f);
            }
            else if (before == EggScreen.Cooking && (after == EggScreen.RoundResult || after == EggScreen.GameOver))
            {
                SpawnServeEffects();
                PlayResultSound(_game.LastDoneness);
                if (!_game.LastRoundSuccess)
                {
                    PlaySound("life_lost.wav", 56f);
                    _burnFlash = Math.Max(_burnFlash, 0.45f);
                }
                else if (_game.LastDoneness == EggDoneness.Perfect)
                {
                    _perfectFlash = 0.55f;
                    SpawnPerfectBurst();
                }
                else
                {
                    _burnFlash = Math.Max(_burnFlash, 0.08f);
                }

                _popupText = "+" + _game.LastPoints + (_game.Streak > 1 ? "  x" + _game.Streak : string.Empty);
                _popupTime = 1.1f;
            }
            else if (before == EggScreen.RoundResult && after == EggScreen.ChoosingEgg)
            {
                PlaySound("select.wav", 36f);
            }

            if (after == EggScreen.ChoosingEgg && before != EggScreen.ChoosingEgg)
            {
                _eggChoiceIndex = 0;
                _hoveredEggCard = -1;
                _lastCollectSerial = _game.CollectSerial;
            }
        }

        /// <summary>Spawns sparkles and plays feedback when the pan collects an ingredient.</summary>
        private void HandleIngredientCollection()
        {
            if (_game.CollectSerial == _lastCollectSerial)
            {
                return;
            }

            _lastCollectSerial = _game.CollectSerial;
            for (int i = 0; i < 7; i++)
            {
                float angle = NextVisual() * (float) Math.PI * 2f;
                float speed = 55f + NextVisual() * 120f;
                _effects.Add(new KitchenEffect
                {
                    Kind = KitchenEffectKind.Sparkle,
                    X = _game.PanX + (NextVisual() - 0.5f) * 80f,
                    Y = _game.PanY - 22f + (NextVisual() - 0.5f) * 44f,
                    Vx = (float) Math.Cos(angle) * speed,
                    Vy = (float) Math.Sin(angle) * speed - 20f,
                    Size = 16f + NextVisual() * 10f,
                    Duration = 0.45f + NextVisual() * 0.22f,
                    Rotation = NextVisual() * 180f,
                    RotationSpeed = -120f + NextVisual() * 240f
                });
            }

            PlaySound("pickup.wav", 54f);
            _popupText = "+" + _game.IngredientBonusPerItem;
            _popupTime = 0.7f;
        }

        /// <summary>
        /// Plays the result sound using the specified doneness
        /// </summary>
        /// <param name="doneness">The doneness</param>
        private void PlayResultSound(EggDoneness doneness)
        {
            if (doneness == EggDoneness.Perfect)
            {
                PlaySound("perfect.wav", 76f);
            }
            else if (doneness == EggDoneness.Burnt)
            {
                PlaySound("burn.wav", 78f);
            }
            else
            {
                PlaySound("good.wav", 58f);
            }
        }

        /// <summary>
        /// Spawns the shell burst
        /// </summary>
        private void SpawnShellBurst()
        {
            _effects.Add(new KitchenEffect
            {
                Kind = KitchenEffectKind.ShellLeft,
                X = _game.PanX - 24f,
                Y = _game.PanY - 34f,
                Vx = -125f,
                Vy = -210f,
                Size = 38f,
                Duration = 0.72f,
                Rotation = -25f,
                RotationSpeed = -220f
            });
            _effects.Add(new KitchenEffect
            {
                Kind = KitchenEffectKind.ShellRight,
                X = _game.PanX + 24f,
                Y = _game.PanY - 34f,
                Vx = 125f,
                Vy = -210f,
                Size = 38f,
                Duration = 0.72f,
                Rotation = 25f,
                RotationSpeed = 220f
            });
            SpawnCrumbs(_game.PanX, _game.PanY - 22f, 8);
            for (int i = 0; i < 5; i++)
            {
                _effects.Add(new KitchenEffect
                {
                    Kind = KitchenEffectKind.Steam,
                    X = _game.PanX + (NextVisual() - 0.5f) * 80f,
                    Y = _game.PanY - 30f,
                    Vx = (NextVisual() - 0.5f) * 40f,
                    Vy = -35f - NextVisual() * 35f,
                    Size = 18f + NextVisual() * 12f,
                    Duration = 0.48f + NextVisual() * 0.18f,
                    Rotation = NextVisual() * 180f,
                    RotationSpeed = -45f + NextVisual() * 90f
                });
            }
        }

        /// <summary>
        /// Updates the cooking effects using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateCookingEffects(float deltaTime)
        {
            float heat = _game.Heat;
            if (heat > 0.25f && _game.Doneness > 0.15f)
            {
                _oilTimer -= deltaTime;
                if (_oilTimer <= 0f)
                {
                    _oilTimer = 0.08f + NextVisual() * 0.08f;
                    float angle = -MathF.PI * 0.5f + (NextVisual() - 0.5f) * 1.6f;
                    float speed = 18f + NextVisual() * 34f * (0.5f + heat);
                    _effects.Add(new KitchenEffect
                    {
                        Kind = KitchenEffectKind.OilPop,
                        X = _game.PanX + (NextVisual() - 0.5f) * 110f,
                        Y = _game.PanY - 16f + (NextVisual() - 0.5f) * 48f,
                        Vx = (float) Math.Cos(angle) * speed,
                        Vy = (float) Math.Sin(angle) * speed - 10f,
                        Size = 4f + NextVisual() * 4f,
                        Duration = 0.3f + NextVisual() * 0.25f,
                        Color = heat > 0.72f ? new Color(255, 190, 96, 255) : new Color(255, 232, 168, 255)
                    });
                }
            }
        }

        /// <summary>
        /// Updates the pan feedback using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        /// <param name="before">The before</param>
        /// <param name="after">The after</param>
        private void UpdatePanFeedback(float deltaTime, EggScreen before, EggScreen after)
        {
            if (_panSoundCooldown > 0f)
            {
                _panSoundCooldown -= deltaTime;
            }

            if (_panShakeTime > 0f)
            {
                _panShakeTime = Math.Max(0f, _panShakeTime - deltaTime);
            }

            if (after != EggScreen.Cracking && after != EggScreen.Cooking)
            {
                _lastPanX = _game.PanX;
                _lastPanY = _game.PanY;
                return;
            }

            float dx = _game.PanX - _lastPanX;
            float dy = _game.PanY - _lastPanY;
            if (_panSoundCooldown <= 0f && dx * dx + dy * dy > 16f)
            {
                PlaySound("pan_move.wav", 20f);
                _panSoundCooldown = 0.22f;
            }

            if (before == EggScreen.Cooking && after == EggScreen.GameOver)
            {
                _panShakeTime = 0.35f;
                _burnFlash = 0.6f;
            }

            _lastPanX = _game.PanX;
            _lastPanY = _game.PanY;
        }

        /// <summary>
        /// Updates the sizzle audio using the specified screen
        /// </summary>
        /// <param name="screen">The screen</param>
        private void UpdateSizzleAudio(EggScreen screen)
        {
            bool active = screen == EggScreen.Cooking && _game.Heat > 0.08f;
            if (active == _sizzlePlaying)
            {
                return;
            }

            _sizzlePlaying = active;
            try
            {
                if (active)
                {
                    _sizzleLoop.Play();
                }
                else
                {
                    _sizzleLoop.Stop();
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Spawns the perfect burst
        /// </summary>
        private void SpawnPerfectBurst()
        {
            for (int i = 0; i < 14; i++)
            {
                float angle = NextVisual() * MathF.PI * 2f;
                float speed = 60f + NextVisual() * 180f;
                _effects.Add(new KitchenEffect
                {
                    Kind = i % 3 == 0 ? KitchenEffectKind.Star : KitchenEffectKind.Sparkle,
                    X = _game.PanX + (NextVisual() - 0.5f) * 60f,
                    Y = _game.PanY - 22f + (NextVisual() - 0.5f) * 34f,
                    Vx = (float) Math.Cos(angle) * speed,
                    Vy = (float) Math.Sin(angle) * speed - 34f,
                    Size = 16f + NextVisual() * 16f,
                    Duration = 0.55f + NextVisual() * 0.35f,
                    Rotation = NextVisual() * 180f,
                    RotationSpeed = -180f + NextVisual() * 360f,
                    Color = new Color(255, 220, 104, 255)
                });
            }
        }

        /// <summary>
        /// Spawns the crumbs using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        private void SpawnCrumbs(float x, float y, int count)
        {
            for (int i = 0; i < count; i++)
            {
                _effects.Add(new KitchenEffect
                {
                    Kind = KitchenEffectKind.Crumb,
                    X = x + (NextVisual() - 0.5f) * 70f,
                    Y = y + (NextVisual() - 0.5f) * 20f,
                    Vx = (NextVisual() - 0.5f) * 120f,
                    Vy = -40f - NextVisual() * 90f,
                    Size = 5f + NextVisual() * 7f,
                    Duration = 0.45f + NextVisual() * 0.3f,
                    Rotation = NextVisual() * 360f,
                    RotationSpeed = -420f + NextVisual() * 840f,
                    Color = new Color(236, 202, 150, 255),
                    Gravity = true
                });
            }
        }

        /// <summary>
        /// Spawns the serve effects
        /// </summary>
        private void SpawnServeEffects()
        {
            EggDoneness doneness = _game.LastDoneness;
            if (doneness == EggDoneness.Perfect)
            {
                for (int i = 0; i < 10; i++)
                {
                    float angle = NextVisual() * (float) Math.PI * 2f;
                    float speed = 70f + NextVisual() * 150f;
                    _effects.Add(new KitchenEffect
                    {
                        Kind = KitchenEffectKind.Sparkle,
                        X = _game.PanX + (NextVisual() - 0.5f) * 110f,
                        Y = _game.PanY - 25f + (NextVisual() - 0.5f) * 50f,
                        Vx = (float) Math.Cos(angle) * speed,
                        Vy = (float) Math.Sin(angle) * speed - 30f,
                        Size = 18f + NextVisual() * 16f,
                        Duration = 0.62f + NextVisual() * 0.35f,
                        Rotation = NextVisual() * 180f,
                        RotationSpeed = -120f + NextVisual() * 240f
                    });
                }

                for (int i = 0; i < 3; i++)
                {
                    _effects.Add(new KitchenEffect
                    {
                        Kind = KitchenEffectKind.Steam,
                        X = _game.PanX + (NextVisual() - 0.5f) * 100f,
                        Y = _game.PanY - 36f,
                        Vx = (NextVisual() - 0.5f) * 30f,
                        Vy = -36f - NextVisual() * 30f,
                        Size = 24f + NextVisual() * 12f,
                        Duration = 0.7f + NextVisual() * 0.25f,
                        Rotation = NextVisual() * 180f,
                        RotationSpeed = -35f + NextVisual() * 70f
                    });
                }
            }
            else if (doneness == EggDoneness.Burnt)
            {
                for (int i = 0; i < 9; i++)
                {
                    _effects.Add(new KitchenEffect
                    {
                        Kind = KitchenEffectKind.Smoke,
                        X = _game.PanX + (NextVisual() - 0.5f) * 110f,
                        Y = _game.PanY - 30f - NextVisual() * 20f,
                        Vx = (NextVisual() - 0.5f) * 55f,
                        Vy = -44f - NextVisual() * 46f,
                        Size = 28f + NextVisual() * 18f,
                        Duration = 0.75f + NextVisual() * 0.35f,
                        Rotation = NextVisual() * 180f,
                        RotationSpeed = -60f + NextVisual() * 120f
                    });
                }
            }
            else
            {
                for (int i = 0; i < 5; i++)
                {
                    _effects.Add(new KitchenEffect
                    {
                        Kind = KitchenEffectKind.Steam,
                        X = _game.PanX + (NextVisual() - 0.5f) * 100f,
                        Y = _game.PanY - 32f,
                        Vx = (NextVisual() - 0.5f) * 32f,
                        Vy = -36f - NextVisual() * 34f,
                        Size = 22f + NextVisual() * 12f,
                        Duration = 0.64f + NextVisual() * 0.22f,
                        Rotation = NextVisual() * 180f,
                        RotationSpeed = -40f + NextVisual() * 80f
                    });
                }
            }
        }

        /// <summary>
        /// Updates the steam using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateSteam(float deltaTime)
        {
            if (_game.CrackGrace > 0f || _game.Heat <= 0.04f || _game.Doneness <= 0.22f)
            {
                _steamTimer = Math.Min(_steamTimer, 0.08f);
                return;
            }

            _steamTimer -= deltaTime;
            if (_steamTimer > 0f)
            {
                return;
            }

            EggTypeInfo egg = _game.SelectedEgg;
            bool smoking = _game.Doneness >= egg.BurnAt - 0.22f || _game.CurrentDoneness == EggDoneness.Overcooked;
            _steamTimer = smoking ? 0.12f : 0.21f;
            _effects.Add(new KitchenEffect
            {
                Kind = smoking ? KitchenEffectKind.Smoke : KitchenEffectKind.Steam,
                X = _game.PanX + (NextVisual() - 0.5f) * 102f,
                Y = _game.PanY - 32f - NextVisual() * 12f,
                Vx = (NextVisual() - 0.5f) * 24f,
                Vy = -34f - NextVisual() * 30f,
                Size = (smoking ? 26f : 20f) + NextVisual() * 12f,
                Duration = 0.62f + NextVisual() * 0.24f,
                Rotation = NextVisual() * 180f,
                RotationSpeed = -45f + NextVisual() * 90f
            });
        }

        /// <summary>
        /// Updates the effects using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEffects(float deltaTime)
        {
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                KitchenEffect effect = _effects[i];
                effect.Age += deltaTime;
                effect.X += effect.Vx * deltaTime;
                effect.Y += effect.Vy * deltaTime;
                effect.Rotation += effect.RotationSpeed * deltaTime;
                if (effect.Kind == KitchenEffectKind.ShellLeft || effect.Kind == KitchenEffectKind.ShellRight ||
                    effect.Kind == KitchenEffectKind.Crumb || effect.Kind == KitchenEffectKind.OilPop)
                {
                    effect.Vy += (effect.Gravity ? 520f : 130f) * deltaTime;
                }

                if (effect.Age >= effect.Duration)
                {
                    _effects.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Nexts the visual
        /// </summary>
        /// <returns>The float</returns>
        private float NextVisual()
        {
            _visualRandom = _visualRandom * 1664525u + 1013904223u;
            return (_visualRandom >> 8 & 0x00FFFFFFu) / 16777216f;
        }

        /// <summary>Draws the kitchen, eggs, pan, effects and menus in logical coordinates.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            DrawBackground(ui);
            switch (_game.Screen)
            {
                case EggScreen.Menu:
                    DrawMenu(ui);
                    break;
                case EggScreen.ChoosingEgg:
                    DrawEggChoice(ui);
                    break;
                case EggScreen.Cracking:
                    DrawCracking(ui);
                    break;
                case EggScreen.Cooking:
                    DrawCooking(ui);
                    break;
                case EggScreen.RoundResult:
                    DrawRoundResult(ui);
                    break;
                case EggScreen.Paused:
                    DrawPaused(ui);
                    break;
                case EggScreen.GameOver:
                    DrawGameOver(ui);
                    break;
            }

            if (_perfectFlash > 0f)
            {
                ui.Rect(0f, 0f, EggGame.DesignWidth, EggGame.DesignHeight,
                    new Color(255, 226, 130, (int) Math.Min(72f, _perfectFlash * 150f)));
            }

            if (_burnFlash > 0f)
            {
                ui.Rect(0f, 0f, EggGame.DesignWidth, EggGame.DesignHeight,
                    new Color(190, 48, 36, (int) Math.Min(105f, _burnFlash * 235f)));
            }

            if (_popupTime > 0f && !string.IsNullOrEmpty(_popupText))
            {
                float alpha = Math.Min(1f, _popupTime * 2.4f);
                float y = 330f - (1.1f - _popupTime) * 52f;
                ui.Text(_popupText, 640f, y, new Color(255, 236, 136, (int) (255 * alpha)), 2.1f,
                    UiTextAlign.Center, false);
            }

            if (_orderBannerTime > 0f)
            {
                float alpha = Math.Min(1f, _orderBannerTime * 2.1f);
                ui.Panel(370f, 84f, 540f, 44f, new Color(42, 25, 19, 255),
                    new Color(255, 198, 104, (int) (240 * alpha)), 2f);
                ui.Text("NEW ORDER: " + EggGame.GetOrderName(_game.Order), 640f, 98f,
                    new Color(255, 238, 186, (int) (255 * alpha)), 1.35f, UiTextAlign.Center, true);
            }
        }

        /// <summary>
        /// Draws the background using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBackground(UiBatch ui)
        {
            if (_background != null)
            {
                ui.BackgroundImage(_background, 0f, 0f, EggGame.DesignWidth, EggGame.DesignHeight);
            }
            else
            {
                ui.Rect(0f, 0f, EggGame.DesignWidth, EggGame.DesignHeight, new Color(246, 233, 210, 255));
            }
        }

        /// <summary>
        /// Draws the menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMenu(UiBatch ui)
        {
            UiWidgets.Panel(ui, 160f, 196f, 960f, 236f, _theme, false, true);
            EggUi.DrawHeaderMotif(ui, 160f, 196f, 960f, _theme);
            if (_plate != null)
            {
                ui.Image(_plate, 510f, 205f, 260f, 190f);
            }
            else
            {
                ui.Rect(520f, 250f, 240f, 120f, _theme.PanelRaised);
            }

            Image classic = CookedEgg(EggType.Classic, 2);
            if (classic != null)
            {
                ui.Image(classic, 550f, 241f, 180f, 130f);
            }
            else if (_logo != null)
            {
                ui.Image(_logo, 566f, 224f, 148f, 148f);
            }

            if (_rawEggs[0] != null)
            {
                ui.Image(_rawEggs[0], 206f, 258f, 88f, 112f, null, -12f);
            }

            if (_rawEggs[2] != null)
            {
                ui.Image(_rawEggs[2], 976f, 252f, 88f, 112f, null, 13f);
            }

            float sparkle = 0.5f + 0.5f * (float) Math.Sin(_visualTime * 3f);
            if (_sparkle != null)
            {
                byte sparkleAlpha = (byte) (120 + 110 * sparkle);
                ui.Image(_sparkle, 520f, 258f, 26f, 26f, WithAlpha(255, 255, 255, sparkleAlpha), _visualTime * 25f);
                ui.Image(_sparkle, 766f, 288f, 20f, 20f, WithAlpha(255, 255, 255, sparkleAlpha), -_visualTime * 18f);
            }

            ui.Text("THE EGG", 640f, 24f, new Color(255, 238, 190, 255), 4f, UiTextAlign.Center);
            UiWidgets.Chip(ui, 450f, 86f, 380f, 30f, "Choose it  •  Crack it  •  Cook it to perfection",
                _theme, _theme.AccentSoft, 0.95f);
            ui.Text("Collect ingredients  •  Chain perfect streaks  •  Master chef orders", 640f, 128f,
                new Color(246, 222, 190, 255), 1.1f, UiTextAlign.Center);
            UiWidgets.Chip(ui, 1030f, 28f, 220f, 30f, "BEST " + _game.BestScore, _theme, _theme.Accent, 0.95f);
            UiWidgets.Chip(ui, 28f, 28f, 260f, 30f, SampleLocalization.LanguageHint, _theme, _theme.AccentSoft, 0.95f);
            int hover = EggUi.HoverIndex(_game.MainMenu, _pointerX, _pointerY, _hasPointer, 640f, MainMenuTop);
            EggUi.DrawMenu(ui, _game.MainMenu, 640f, MainMenuTop, "MAIN MENU", _theme, hover);
            DrawBottomHint(ui, "CLICK OR USE ARROWS + ENTER  •  ESC MAIN MENU");
        }

        /// <summary>
        /// Draws the egg choice using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEggChoice(UiBatch ui)
        {
            DrawHud(ui);
            ui.Text("ROUND " + _game.Round + "  •  CHOOSE YOUR EGG", 640f, 86f,
                new Color(255, 238, 190, 255), 2f, UiTextAlign.Center);
            ui.Text("Reach " + _game.RoundGoal + " points with one egg to advance", 640f, 120f,
                new Color(226, 196, 162, 255), 1.05f, UiTextAlign.Center);
            DrawOrderStatus(ui, 146f, false);

            int selectedIndex = _hoveredEggCard >= 0 ? _hoveredEggCard : _eggChoiceIndex;
            float totalWidth = EggGame.EggTypes.Count * CardWidth + (EggGame.EggTypes.Count - 1) * CardGap;
            float startX = (EggGame.DesignWidth - totalWidth) * 0.5f;
            for (int i = 0; i < EggGame.EggTypes.Count; i++)
            {
                EggTypeInfo info = EggGame.EggTypes[i];
                bool selected = i == selectedIndex;
                float x = startX + i * (CardWidth + CardGap);
                UiWidgets.Panel(ui, x, CardTop, CardWidth, CardHeight, _theme, selected, true);
                ui.Rect(x + 12f, CardTop + 10f, CardWidth - 24f, 2f, selected ? _theme.Accent : _theme.Border);
                if (selected)
                {
                    ui.Rect(x + 12f, CardTop + 10f, 40f, 5f, _theme.BorderBright);
                    ui.Rect(x + CardWidth - 52f, CardTop + 10f, 40f, 5f, _theme.BorderBright);
                }

                Image raw = _rawEggs[i];
                if (raw != null)
                {
                    ui.Image(raw, x + (CardWidth - 101f) * 0.5f, CardTop + 22f, 101f, 129f);
                }

                ui.Text(info.Name, x + CardWidth * 0.5f, CardTop + 160f,
                    selected ? _theme.BorderBright : _theme.Text, 1.9f, UiTextAlign.Center);
                ui.Text(info.Description, x + CardWidth * 0.5f, CardTop + 194f, _theme.MutedText, 0.95f,
                    UiTextAlign.Center);
                ui.Text(info.BasePoints + " PTS", x + CardWidth * 0.5f, CardTop + 224f,
                    _theme.Accent, 1.8f, UiTextAlign.Center);
                ui.Text("PERFECT " + Format(info.PerfectMin) + " - " + Format(info.PerfectMax),
                    x + CardWidth * 0.5f, CardTop + 254f, new Color(244, 232, 214, 255), 1.0f,
                    UiTextAlign.Center);
                ui.Text("HEAT x" + Format(info.HeatRate), x + CardWidth * 0.5f, CardTop + 274f,
                    _theme.MutedText, 1.0f, UiTextAlign.Center);
                if (selected)
                {
                    UiWidgets.Chip(ui, x + (CardWidth - 132f) * 0.5f, CardTop + 293f, 132f, 20f,
                        "SELECTED", _theme, _theme.Accent, 0.9f);
                }
            }

            DrawBottomHint(ui, "CLICK A CARD OR USE LEFT / RIGHT + ENTER  •  ESC MENU");
        }

        /// <summary>
        /// Draws the cracking using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCracking(UiBatch ui)
        {
            DrawBurnerAndFlames(ui);
            DrawPan(ui);
            float bob = (float) Math.Sin(_visualTime * 3.2f) * 7f;
            Image raw = _rawEggs[(int) _game.SelectedType];
            if (raw != null)
            {
                ui.Image(raw, EggGame.ThrowX - 44f, 178f + bob, 88f, 112f);
            }

            if (_game.IsPanUnderEgg)
            {
                ui.Line(EggGame.ThrowX, 306f, _game.PanX, _game.PanY - 64f, 2f, new Color(228, 139, 56, 170));
            }

            DrawHud(ui);
            ui.Text("CRACK THE " + _game.SelectedEgg.Name, 640f, 82f,
                new Color(255, 238, 190, 255), 2f, UiTextAlign.Center);
            string instruction = _game.IsPanUnderEgg
                ? "ALIGNED!  CLICK OR PRESS SPACE TO CRACK THE EGG INTO THE PAN"
                : "MOVE THE PAN UNDER THE EGG TO ALIGN IT";
            Color instructionColor = _game.IsPanUnderEgg
                ? new Color(150, 236, 164, 255)
                : new Color(255, 170, 146, 255);
            ui.Panel(260f, 112f, 760f, 26f, new Color(42, 25, 19, 255), instructionColor, 1f);
            ui.Text(instruction, 640f, 119f, instructionColor, 0.95f, UiTextAlign.Center);
            DrawOrderStatus(ui, 148f, false);
            DrawBottomHint(ui, "MOVE MOUSE / WASD TO POSITION THE PAN  •  CLICK OR SPACE TO CRACK  •  ESC PAUSE");
        }

        /// <summary>
        /// Draws the cooking using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCooking(UiBatch ui)
        {
            DrawBurnerAndFlames(ui);
            DrawIngredients(ui);
            DrawPanWithEgg(ui);
            DrawEffects(ui);
            DrawHud(ui);
            DrawDonenessMeter(ui);
            DrawOrderStatus(ui, 148f, true);
            DrawBottomHint(ui, "MOVE PAN ONTO THE BURNER TO COOK  •  GRAB INGREDIENTS  •  CLICK OR SPACE TO SERVE  •  ESC PAUSE");
        }

        /// <summary>
        /// Draws the paused using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPaused(UiBatch ui)
        {
            if (_lastNonPausedScreen == EggScreen.Cracking)
            {
                DrawBurnerAndFlames(ui);
                DrawPan(ui);
                Image raw = _rawEggs[(int) _game.SelectedType];
                if (raw != null)
                {
                    ui.Image(raw, EggGame.ThrowX - 44f, 184f, 88f, 112f);
                }
            }
            else
            {
                DrawBurnerAndFlames(ui);
                DrawPanWithEgg(ui);
                DrawDonenessMeter(ui);
            }

            DrawEffects(ui);
            UiWidgets.ModalScrim(ui, EggGame.DesignWidth, EggGame.DesignHeight, 225, new Color(30, 17, 12, 255));
            UiWidgets.Panel(ui, 380f, 196f, 520f, 78f, _theme, true, true);
            ui.Text("ROUND " + _game.Round, 640f, 210f, _theme.BorderBright, 1.6f, UiTextAlign.Center);
            UiWidgets.ProgressBar(ui, 420f, 246f, 440f, 14f, _game.Lives / (float) EggGame.InitialLives,
                _theme.Positive, _theme, EggGame.InitialLives - 1);
            int hover = EggUi.HoverIndex(_game.PauseMenu, _pointerX, _pointerY, _hasPointer, 640f, PauseMenuTop);
            EggUi.DrawMenu(ui, _game.PauseMenu, 640f, PauseMenuTop, "PAUSED", _theme, hover);
            DrawBottomHint(ui, "CLICK OR USE ARROWS + ENTER  •  ESC RESUME");
        }

        /// <summary>
        /// Draws the round result using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawRoundResult(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, EggGame.DesignWidth, EggGame.DesignHeight, 210, new Color(34, 19, 14, 255));
            const float panelX = 300f;
            const float panelY = 34f;
            const float panelW = 680f;
            const float panelH = 652f;
            UiWidgets.Panel(ui, panelX, panelY, panelW, panelH, _theme, true, true);
            EggUi.DrawHeaderMotif(ui, panelX, panelY, panelW, _theme);
            string title = QualityLabel(_game.LastDoneness);
            Color titleColor = QualityColor(_game.LastDoneness);
            if (titleColor.R < 120)
            {
                titleColor = _theme.BorderBright;
            }

            ui.Text(title, 640f, 58f, titleColor, 3.2f, UiTextAlign.Center);
            if (_plate != null)
            {
                ui.Image(_plate, 500f, 112f, 280f, 200f);
            }

            Image egg = CookedEgg(_game.SelectedType, StageFor(_game.LastDoneness));
            if (egg != null)
            {
                ui.Image(egg, 550f, 145f, 180f, 130f);
            }

            DrawEffects(ui);
            ui.Text("+" + _game.LastPoints + " POINTS", 640f, 330f, _theme.BorderBright, 2.2f,
                UiTextAlign.Center);
            EggUi.DrawDivider(ui, 640f, 372f, 420f, _theme);
            ui.Text("BASE " + _game.LastBasePoints + "  •  BONUS +" + _game.LastBonus +
                    "  •  GRADE " + _game.LastGrade, 640f, 388f, new Color(244, 230, 210, 255), 1.05f,
                UiTextAlign.Center);
            ui.Text("ROUND " + _game.Round + " GOAL: " + _game.RoundGoal + "  •  STREAK x" + _game.Streak +
                    "  •  SPICE " + _game.CollectedIngredients, 640f, 416f,
                _theme.MutedText, 1.05f, UiTextAlign.Center);
            string status = _game.TimedOut
                ? "TIME IS UP!  ROUND FAILED  •  LIVES LEFT: " + _game.Lives
                : _game.LastRoundSuccess
                    ? "ROUND CLEARED! NEXT ROUND IS WAITING."
                    : "ROUND FAILED  •  LIVES LEFT: " + _game.Lives;
            Color statusColor = _game.LastRoundSuccess ? _theme.Positive : _theme.Negative;
            ui.Panel(370f, 460f, 540f, 42f, _theme.PanelRaised, statusColor, 1.5f);
            ui.Text(status, 640f, 473f, statusColor, 1.05f, UiTextAlign.Center);
            UiWidgets.ProgressBar(ui, 420f, 522f, 440f, 14f,
                _game.RoundGoal > 0 ? Math.Min(1f, _game.LastPoints / (float) _game.RoundGoal) : 0f,
                statusColor, _theme, 3);
            UiWidgets.Chip(ui, 458f, 564f, 364f, 34f, "CLICK OR PRESS SPACE TO CONTINUE", _theme,
                _theme.Accent, 1.0f);
            ui.Text("TOTAL SCORE " + _game.Score + "  •  BEST " + _game.BestScore, 640f, 624f,
                _theme.MutedText, 1.05f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the game over using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameOver(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, EggGame.DesignWidth, EggGame.DesignHeight, 228, new Color(26, 15, 12, 255));
            ui.Text("GAME OVER", 640f, 48f, _theme.Negative, 3.2f, UiTextAlign.Center);
            ui.Text("THE KITCHEN IS CLOSED", 640f, 116f, _theme.MutedText, 1.15f, UiTextAlign.Center);
            if (_plate != null)
            {
                ui.Image(_plate, 510f, 146f, 260f, 176f);
            }

            Image egg = CookedEgg(_game.SelectedType, StageFor(_game.LastDoneness));
            if (egg != null)
            {
                ui.Image(egg, 555f, 178f, 170f, 122f);
            }

            UiWidgets.Panel(ui, 380f, 318f, 520f, 100f, _theme, _game.BeatRecordThisRun, true);
            ui.Text("ROUND " + _game.Round + "  •  SCORE " + _game.Score + "  •  BEST " + _game.BestScore,
                640f, 332f, _theme.Text, 1.1f, UiTextAlign.Center);
            ui.Text("BEST STREAK x" + _game.BestStreak + "  •  INGREDIENTS " + _game.CollectedIngredients,
                640f, 360f, _theme.MutedText, 1.05f, UiTextAlign.Center);
            if (_game.BeatRecordThisRun)
            {
                UiWidgets.Chip(ui, 520f, 384f, 240f, 26f, "NEW RECORD!", _theme, _theme.BorderBright, 1.0f);
            }

            int hover = EggUi.HoverIndex(_game.GameOverMenu, _pointerX, _pointerY, _hasPointer, 640f,
                GameOverMenuTop);
            EggUi.DrawMenu(ui, _game.GameOverMenu, 640f, GameOverMenuTop, "KITCHEN CLOSED", _theme, hover);
            DrawBottomHint(ui, "CLICK OR USE ARROWS + ENTER  •  ESC MAIN MENU");
        }

        /// <summary>
        /// Draws the burner and flames using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBurnerAndFlames(UiBatch ui)
        {
            if (_burner != null)
            {
                ui.Image(_burner, EggGame.BurnerX - 130f, EggGame.BurnerY - 90f, 260f, 180f);
            }

            if (_game.Heat > 0.02f)
            {
                Image flame = _flames[((int) (_visualTime * 12f)) % _flames.Length];
                if (flame != null)
                {
                    byte alpha = (byte) (60 + 185 * _game.Heat);
                    ui.Image(flame, EggGame.BurnerX - 110f, EggGame.BurnerY - 70f, 220f, 140f,
                        WithAlpha(255, 255, 255, alpha));
                }
            }
        }

        /// <summary>
        /// Draws the pan using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPan(UiBatch ui)
        {
            float shakeX = _panShakeTime > 0f ? MathF.Sin(_visualTime * 85f) * 6f * (_panShakeTime / 0.35f) : 0f;
            float shakeY = _panShakeTime > 0f ? MathF.Cos(_visualTime * 67f) * 4f * (_panShakeTime / 0.35f) : 0f;
            float x = _game.PanX + shakeX - EggGame.PanWidth * 0.5f;
            float y = _game.PanY + shakeY - EggGame.PanHeight * 0.5f;
            if (_pan != null)
            {
                ui.Image(_pan, x, y, EggGame.PanWidth, EggGame.PanHeight);
            }
            else
            {
                ui.Rect(x + 40f, y + 30f, EggGame.PanWidth - 90f, EggGame.PanHeight - 60f,
                    new Color(60, 63, 72, 255));
            }
        }

        /// <summary>
        /// Draws the pan with egg using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPanWithEgg(UiBatch ui)
        {
            DrawPan(ui);
            Image egg = CookedEgg(_game.SelectedType, StageFor(_game.CurrentDoneness));
            if (egg == null)
            {
                return;
            }

            float scale = 1f;
            if (_game.CrackGrace > 0f)
            {
                float progress = 1f - _game.CrackGrace / EggGame.CrackGraceDuration;
                scale = 0.78f + 0.22f * Clamp(progress, 0f, 1f);
            }

            float width = 180f * scale;
            float height = 130f * scale;
            float shakeX = _panShakeTime > 0f ? MathF.Sin(_visualTime * 85f) * 6f * (_panShakeTime / 0.35f) : 0f;
            float shakeY = _panShakeTime > 0f ? MathF.Cos(_visualTime * 67f) * 4f * (_panShakeTime / 0.35f) : 0f;
            ui.Image(egg, _game.PanX + shakeX - width * 0.5f, _game.PanY + shakeY - height * 0.5f - 2f,
                width, height);
        }

        /// <summary>
        /// Draws the effects using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEffects(UiBatch ui)
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                KitchenEffect effect = _effects[i];
                float t = Clamp(effect.Age / Math.Max(0.001f, effect.Duration), 0f, 1f);
                byte alpha = (byte) Math.Max(0, Math.Min(255, (int) (220f * (1f - t) * (1f - t))));
                if (alpha == 0)
                {
                    continue;
                }

                if (effect.Kind == KitchenEffectKind.Steam)
                {
                    float size = effect.Size * (0.8f + t * 0.75f);
                    if (_steam != null)
                    {
                        ui.Image(_steam, effect.X - size * 0.5f, effect.Y - size * 0.5f, size, size,
                            WithAlpha(245, 252, 255, alpha), effect.Rotation);
                    }
                }
                else if (effect.Kind == KitchenEffectKind.Smoke)
                {
                    float size = effect.Size * (0.78f + t * 0.9f);
                    if (_smoke != null)
                    {
                        ui.Image(_smoke, effect.X - size * 0.5f, effect.Y - size * 0.5f, size, size,
                            WithAlpha(210, 202, 196, alpha), effect.Rotation);
                    }
                }
                else if (effect.Kind == KitchenEffectKind.Sparkle)
                {
                    float size = effect.Size * (0.75f + 0.5f * (float) Math.Sin(t * Math.PI));
                    if (_sparkle != null)
                    {
                        ui.Image(_sparkle, effect.X - size * 0.5f, effect.Y - size * 0.5f, size, size,
                            WithAlpha(255, 255, 255, alpha), effect.Rotation);
                    }
                }
                else if (effect.Kind == KitchenEffectKind.Crumb)
                {
                    float size = effect.Size * (1f - t * 0.35f);
                    Color color = new Color(effect.Color.R, effect.Color.G, effect.Color.B, alpha);
                    ui.Rect(effect.X - size * 0.5f, effect.Y - size * 0.5f, size, size, color);
                }
                else if (effect.Kind == KitchenEffectKind.OilPop)
                {
                    float size = effect.Size * (1f - t * 0.5f);
                    Color color = new Color(effect.Color.R, effect.Color.G, effect.Color.B, alpha);
                    if (_sparkle != null)
                    {
                        ui.Image(_sparkle, effect.X - size * 0.5f, effect.Y - size * 0.5f, size, size, color,
                            effect.Rotation);
                    }
                    else
                    {
                        ui.Rect(effect.X - size * 0.5f, effect.Y - size * 0.5f, size, size, color);
                    }
                }
                else if (effect.Kind == KitchenEffectKind.Star)
                {
                    float size = effect.Size * (0.82f + 0.35f * (float) Math.Sin(t * Math.PI));
                    if (_star != null)
                    {
                        ui.Image(_star, effect.X - size * 0.5f, effect.Y - size * 0.5f, size, size,
                            new Color(255, 230, 140, (int) alpha), effect.Rotation);
                    }
                    else
                    {
                        ui.Rect(effect.X - size * 0.5f, effect.Y - size * 0.5f, size, size,
                            new Color(255, 220, 104, (int) alpha));
                    }
                }
                else
                {
                    Image shell = effect.Kind == KitchenEffectKind.ShellLeft ? _shellLeft : _shellRight;
                    if (shell != null)
                    {
                        float width = effect.Size * (0.9f + 0.1f * (1f - t));
                        float height = width * 1.21f;
                        ui.Image(shell, effect.X - width * 0.5f, effect.Y - height * 0.5f, width, height,
                            WithAlpha(255, 255, 255, alpha), effect.Rotation);
                    }
                }
            }
        }

        /// <summary>Draws collectible ingredients on the counter while cooking.</summary>
        private void DrawIngredients(UiBatch ui)
        {
            for (int i = 0; i < _game.Ingredients.Count; i++)
            {
                EggIngredient ingredient = _game.Ingredients[i];
                float remaining = ingredient.Remaining;
                byte alpha = remaining < 1.2f
                    ? (byte) Math.Max(45f, Math.Min(1f, remaining / 1.2f) * 255f)
                    : (byte) 255;
                float bob = (float) Math.Sin(_visualTime * 5f + i * 1.3f) * 4f;
                float size = 44f;
                Image sprite = _ingredientSprites[(int) ingredient.Kind];
                ui.Rect(ingredient.X - 18f, ingredient.Y + 10f, 36f, 10f,
                    new Color(40, 25, 18, (int) (70f * alpha / 255f)));
                if (sprite != null)
                {
                    ui.Image(sprite, ingredient.X - size * 0.5f, ingredient.Y - size * 0.5f + bob, size, size,
                        WithAlpha(255, 255, 255, alpha),
                        (float) Math.Sin(_visualTime * 2.5f + i) * 9f);
                }
                else
                {
                    ui.Rect(ingredient.X - 14f, ingredient.Y - 14f + bob, 28f, 28f,
                        WithAlpha(IngredientColor(ingredient.Kind).R, IngredientColor(ingredient.Kind).G,
                            IngredientColor(ingredient.Kind).B, alpha));
                }

                ui.Outline(ingredient.X - 24f, ingredient.Y - 24f + bob, 48f, 48f, 1f,
                    WithAlpha(255, 214, 120, (byte) (95 + 90 * (0.5f + 0.5f * (float) Math.Sin(_visualTime * 4f)))));
            }
        }

        /// <summary>Draws the active order, description and optional rush timer.</summary>
        private void DrawOrderStatus(UiBatch ui, float y, bool showTimer)
        {
            Color color = OrderColor(_game.Order);
            Color bright = new Color(Math.Min(255, color.R + 130), Math.Min(255, color.G + 130),
                Math.Min(255, color.B + 110), 255);
            string line = "ORDER: " + EggGame.GetOrderName(_game.Order) + "  •  " +
                          EggGame.GetOrderDescription(_game.Order);
            if (_game.HasTimeLimit)
            {
                line += "  •  TIME " + Format(_game.TimeRemaining) + "s";
            }

            UiWidgets.Panel(ui, 240f, y - 6f, 800f, 32f, _theme, false, false);
            ui.Rect(244f, y - 2f, 4f, 24f, bright);
            ui.Text(line, 640f, y, new Color(255, 242, 220, 255), 1.0f, UiTextAlign.Center);
            if (showTimer && _game.HasTimeLimit)
            {
                float ratio = Math.Max(0f, Math.Min(1f, _game.TimeRemaining / EggGame.RushTimeLimit));
                Color timerColor = ratio < 0.3f ? _theme.Negative : _theme.Accent;
                UiWidgets.ProgressBar(ui, 440f, y + 28f, 400f, 10f, ratio, timerColor, _theme, 4);
            }
        }

        /// <summary>Returns the accent color used for an order.</summary>
        private static Color OrderColor(EggOrder order)
        {
            switch (order)
            {
                case EggOrder.Golden:
                    return new Color(176, 116, 10, 255);
                case EggOrder.Rush:
                    return new Color(186, 62, 46, 255);
                case EggOrder.Harvest:
                    return new Color(48, 126, 62, 255);
                default:
                    return new Color(102, 68, 46, 255);
            }
        }

        /// <summary>Returns the fallback color used for an ingredient kind.</summary>
        private static Color IngredientColor(EggIngredientKind kind)
        {
            switch (kind)
            {
                case EggIngredientKind.Pepper:
                    return new Color(106, 74, 52, 255);
                case EggIngredientKind.Chili:
                    return new Color(222, 50, 42, 255);
                case EggIngredientKind.Herb:
                    return new Color(96, 170, 74, 255);
                default:
                    return new Color(238, 242, 250, 255);
            }
        }

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHud(UiBatch ui)
        {
            UiWidgets.Panel(ui, 0f, 0f, EggGame.DesignWidth, 76f, _theme, false, false);
            ui.Rect(0f, 73f, EggGame.DesignWidth, 3f, _theme.Accent);
            ui.Rect(0f, 0f, EggGame.DesignWidth, 2f, new Color(255, 224, 156, 120));
            if (_star != null)
            {
                ui.Image(_star, 18f, 12f, 28f, 28f);
            }

            ui.Text("SCORE " + _game.Score, 54f, 14f, _theme.Text, 1.8f, UiTextAlign.Left);
            DrawHearts(ui, 248f, 14f, 26f);
            ui.Text("ROUND " + _game.Round + "  •  GOAL " + _game.RoundGoal, 640f, 14f,
                _theme.BorderBright, 1.6f, UiTextAlign.Center);
            ui.Text("BEST " + _game.BestScore, 1256f, 14f, _theme.MutedText, 1.5f, UiTextAlign.Right);
            string extra = "STREAK x" + _game.Streak + "  •  SPICE " + _game.CollectedIngredients;
            if (_game.HasTimeLimit)
            {
                extra += "  •  TIME " + Format(_game.TimeRemaining) + "s";
            }

            ui.Rect(0f, 46f, EggGame.DesignWidth, 24f, new Color(30, 17, 12, 255));
            ui.Text(extra, 640f, 51f, _theme.AccentSoft, 1.05f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the hearts using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        private void DrawHearts(UiBatch ui, float x, float y, float size)
        {
            for (int i = 0; i < EggGame.InitialLives; i++)
            {
                Image heart = i < _game.Lives ? _heart : _heartEmpty;
                if (heart != null)
                {
                    ui.Image(heart, x + i * (size + 4f), y, size, size);
                }
                else
                {
                    ui.Rect(x + i * (size + 4f), y + 4f, size, size - 4f,
                        i < _game.Lives ? new Color(224, 68, 90, 255) : new Color(130, 120, 120, 200));
                }
            }
        }

        /// <summary>
        /// Draws the doneness meter using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDonenessMeter(UiBatch ui)
        {
            EggTypeInfo egg = _game.SelectedEgg;
            float x = DonenessMeterLeft;
            float y = 88f;
            float width = DonenessMeterWidth;
            UiWidgets.Panel(ui, x - 14f, y - 10f, width + 28f, 60f, _theme, false, false);
            ui.Rect(x, y, width, 22f, new Color(24, 14, 10, 255));

            float rawEnd = Clamp(EggGame.RawThreshold / DonenessMeterMax, 0f, 1f);
            float underEnd = Clamp(egg.PerfectMin / DonenessMeterMax, 0f, 1f);
            float perfectEnd = Clamp(egg.PerfectMax / DonenessMeterMax, 0f, 1f);
            float burnEnd = Clamp(egg.BurnAt / DonenessMeterMax, 0f, 1f);
            DrawMeterSegment(ui, x, y + 2f, width, 18f, 0f, rawEnd, new Color(210, 205, 196, 230));
            DrawMeterSegment(ui, x, y + 2f, width, 18f, rawEnd, underEnd, new Color(245, 206, 126, 240));
            DrawMeterSegment(ui, x, y + 2f, width, 18f, underEnd, perfectEnd, new Color(94, 190, 102, 250));
            DrawMeterSegment(ui, x, y + 2f, width, 18f, perfectEnd, burnEnd, new Color(231, 145, 73, 245));
            DrawMeterSegment(ui, x, y + 2f, width, 18f, burnEnd, 1f, new Color(74, 48, 43, 245));
            ui.Outline(x, y, width, 22f, 1.5f, _theme.Border);

            float pos = Clamp(_game.Doneness / DonenessMeterMax, 0f, 1f);
            float markerX = x + pos * width;
            ui.Rect(markerX - 5f, y - 6f, 10f, 34f, new Color(18, 10, 8, 255));
            ui.Rect(markerX - 3f, y - 4f, 6f, 30f, new Color(255, 248, 232, 255));
            ui.Rect(markerX - 1f, y - 2f, 2f, 26f, _theme.Accent);
            Color qualityColor = QualityColor(_game.CurrentDoneness);
            if (qualityColor.R < 120 && qualityColor.G < 130)
            {
                qualityColor = _theme.BorderBright;
            }

            ui.Text(egg.Name + "  •  " + QualityLabel(_game.CurrentDoneness), x, y + 30f,
                qualityColor, 1.05f, UiTextAlign.Left);
            string heatText = "HEAT " + (int) Math.Round(_game.Heat * 100f) + "%";
            ui.Text(heatText, x + width, y + 30f, _theme.AccentSoft, 1.05f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the meter segment using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        /// <param name="color">The color</param>
        private static void DrawMeterSegment(UiBatch ui, float x, float y, float width, float height,
            float from, float to, Color color)
        {
            if (to <= from)
            {
                return;
            }

            float left = x + from * width;
            float segmentWidth = (to - from) * width;
            ui.Rect(left, y, segmentWidth, height, color);
        }

        /// <summary>
        /// Draws the bottom hint using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="text">The text</param>
        private void DrawBottomHint(UiBatch ui, string text)
        {
            ui.Rect(0f, 676f, EggGame.DesignWidth, 44f, new Color(34, 20, 15, 255));
            ui.Rect(0f, 676f, EggGame.DesignWidth, 2f, _theme.Border);
            ui.Rect(520f, 676f, 240f, 3f, _theme.Accent);
            ui.Text(text, 640f, 686f, new Color(242, 218, 188, 255), 1.0f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        private void DrawOverlay(UiBatch ui, int alpha, int r, int g, int b)
        {
            if (_whiteOverlay != null)
            {
                ui.Image(_whiteOverlay, 0f, 0f, EggGame.DesignWidth, EggGame.DesignHeight,
                    WithAlpha(r, g, b, (byte) alpha));
            }
            else
            {
                ui.Rect(0f, 0f, EggGame.DesignWidth, EggGame.DesignHeight, new Color(r, g, b, alpha));
            }
        }

        /// <summary>
        /// Cookeds the egg using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="stage">The stage</param>
        /// <returns>The image</returns>
        private Image CookedEgg(EggType type, int stage)
        {
            Image[] stages = _cookedEggs[(int) type];
            if (stages == null)
            {
                return null;
            }

            return stages[Math.Max(0, Math.Min(stages.Length - 1, stage))];
        }

        /// <summary>
        /// Stages the for using the specified doneness
        /// </summary>
        /// <param name="doneness">The doneness</param>
        /// <returns>The int</returns>
        private static int StageFor(EggDoneness doneness)
        {
            switch (doneness)
            {
                case EggDoneness.Raw:
                    return 0;
                case EggDoneness.Undercooked:
                    return 1;
                case EggDoneness.Perfect:
                    return 2;
                case EggDoneness.Overcooked:
                    return 3;
                default:
                    return 4;
            }
        }

        /// <summary>
        /// Eggs the key using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
        private static string EggKey(EggType type)
        {
            switch (type)
            {
                case EggType.DoubleYolk:
                    return "double";
                case EggType.Duck:
                    return "duck";
                case EggType.Quail:
                    return "quail";
                default:
                    return "classic";
            }
        }

        /// <summary>
        /// Qualities the label using the specified doneness
        /// </summary>
        /// <param name="doneness">The doneness</param>
        /// <returns>The string</returns>
        private static string QualityLabel(EggDoneness doneness)
        {
            switch (doneness)
            {
                case EggDoneness.Raw:
                    return "RAW";
                case EggDoneness.Undercooked:
                    return "UNDERCOOKED";
                case EggDoneness.Perfect:
                    return "PERFECT!";
                case EggDoneness.Overcooked:
                    return "OVERCOOKED";
                default:
                    return "BURNT!";
            }
        }

        /// <summary>
        /// Qualities the color using the specified doneness
        /// </summary>
        /// <param name="doneness">The doneness</param>
        /// <returns>The color</returns>
        private static Color QualityColor(EggDoneness doneness)
        {
            switch (doneness)
            {
                case EggDoneness.Raw:
                    return new Color(116, 113, 106, 255);
                case EggDoneness.Undercooked:
                    return new Color(172, 116, 36, 255);
                case EggDoneness.Perfect:
                    return new Color(48, 137, 68, 255);
                case EggDoneness.Overcooked:
                    return new Color(178, 88, 35, 255);
                default:
                    return new Color(93, 48, 42, 255);
            }
        }

        /// <summary>
        /// Formats the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string Format(float value)
        {
            return value.ToString("0.00", CultureInfo.InvariantCulture);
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
