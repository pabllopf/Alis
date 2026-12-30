// --------------------------------------------------------------------------
//  File:SplitCameraDirector.cs
//  Alis: Split Camera - immediate-mode split rendering, animations and UI
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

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

namespace Alis.Sample.SplitCamera
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Split Camera shared arena.
    ///     Renders two independent clipped camera views of the same world and enemies, directional
    ///     player animations, combat effects, HUD/minimap/boss bars and menu/pause/result screens.
    /// </summary>
    public sealed class SplitCameraDirector : ImmediateModeGame
    {
        /// <summary>
        /// The menu width
        /// </summary>
        private const float MenuWidth = 460f;
        /// <summary>
        /// The menu item height
        /// </summary>
        private const float MenuItemHeight = 54f;
        /// <summary>
        /// The menu spacing
        /// </summary>
        private const float MenuSpacing = 10f;
        /// <summary>
        /// The menu title height
        /// </summary>
        private const float MenuTitleHeight = 64f;
        /// <summary>
        /// The menu top
        /// </summary>
        private const float MenuTopY = 386f;
        /// <summary>
        /// The pause top
        /// </summary>
        private const float PauseTopY = 180f;
        /// <summary>
        /// The pause title height
        /// </summary>
        private const float PauseTitleHeight = 132f;
        /// <summary>
        /// The game over top
        /// </summary>
        private const float GameOverTopY = 336f;
        /// <summary>
        /// The game over title height
        /// </summary>
        private const float GameOverTitleHeight = 64f;
        /// <summary>
        /// The tile size
        /// </summary>
        private const float TileSize = 64f;
        /// <summary>
        /// The arena center
        /// </summary>
        private const float ArenaCenterX = 800f;
        /// <summary>
        /// The arena center
        /// </summary>
        private const float ArenaCenterY = 550f;

        /// <summary>
        /// The color
        /// </summary>
        private readonly UiWidgetTheme _baseTheme = CreateThemedPalette(new Color(86, 132, 204, 255),
            new Color(255, 214, 128, 255), new Color(108, 214, 255, 255));
        /// <summary>
        /// The color
        /// </summary>
        private readonly UiWidgetTheme _p1Theme = CreateThemedPalette(new Color(96, 190, 255, 255),
            new Color(96, 190, 255, 255), new Color(164, 230, 255, 255));
        /// <summary>
        /// The color
        /// </summary>
        private readonly UiWidgetTheme _p2Theme = CreateThemedPalette(new Color(255, 154, 108, 255),
            new Color(255, 154, 108, 255), new Color(255, 210, 158, 255));
        /// <summary>
        /// The split camera game
        /// </summary>
        private readonly SplitCameraGame _game = new SplitCameraGame();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The icon
        /// </summary>
        private Image _icon;
        /// <summary>
        /// The pixel
        /// </summary>
        private Image _pixel;
        /// <summary>
        /// The shadow
        /// </summary>
        private Image _shadow;
        /// <summary>
        /// The star
        /// </summary>
        private Image _star;
        /// <summary>
        /// The heart
        /// </summary>
        private Image _heart;
        /// <summary>
        /// The slime sheet
        /// </summary>
        private Image _slimeSheet;
        /// <summary>
        /// The bat sheet
        /// </summary>
        private Image _batSheet;
        /// <summary>
        /// The eye sheet
        /// </summary>
        private Image _eyeSheet;
        /// <summary>
        /// The brute sheet
        /// </summary>
        private Image _bruteSheet;
        /// <summary>
        /// The bolt
        /// </summary>
        private Image _bolt;
        /// <summary>
        /// The fire
        /// </summary>
        private Image _fire;
        /// <summary>
        /// The tree
        /// </summary>
        private Image _tree;
        /// <summary>
        /// The well
        /// </summary>
        private Image _well;
        /// <summary>
        /// The train
        /// </summary>
        private Image _train;
        /// <summary>
        /// The flower
        /// </summary>
        private Image _flower;
        /// <summary>
        /// The grass
        /// </summary>
        private Image _grassA;
        /// <summary>
        /// The grass
        /// </summary>
        private Image _grassB;
        /// <summary>
        /// The path tile
        /// </summary>
        private Image _pathTile;
        /// <summary>
        /// The plaza tile
        /// </summary>
        private Image _plazaTile;
        /// <summary>
        /// The frames
        /// </summary>
        private Image[][] _p1Frames;
        /// <summary>
        /// The frames
        /// </summary>
        private Image[][] _p2Frames;
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The music playing
        /// </summary>
        private bool _musicPlaying;
        /// <summary>
        /// The help open
        /// </summary>
        private bool _helpOpen;
        /// <summary>
        /// The auto shot path
        /// </summary>
        private string _autoShotPath;
        /// <summary>
        /// The auto shot frame
        /// </summary>
        private int _autoShotFrame;
        /// <summary>
        /// The frame counter
        /// </summary>
        private int _frameCounter;
        /// <summary>
        /// The time
        /// </summary>
        private float _time;
        /// <summary>
        /// The hurt flash
        /// </summary>
        private float _hurtFlash;
        /// <summary>
        /// The pickup flash
        /// </summary>
        private float _pickupFlash;
        /// <summary>
        /// The revive flash
        /// </summary>
        private float _reviveFlash;
        /// <summary>
        /// The wave flash
        /// </summary>
        private float _waveFlash;
        /// <summary>
        /// The combo popup time
        /// </summary>
        private float _comboPopupTime;
        /// <summary>
        /// The empty
        /// </summary>
        private string _comboPopupText = string.Empty;
        /// <summary>
        /// The up
        /// </summary>
        private bool _p1Up;
        /// <summary>
        /// The down
        /// </summary>
        private bool _p1Down;
        /// <summary>
        /// The left
        /// </summary>
        private bool _p1Left;
        /// <summary>
        /// The right
        /// </summary>
        private bool _p1Right;
        /// <summary>
        /// The up
        /// </summary>
        private bool _p2Up;
        /// <summary>
        /// The down
        /// </summary>
        private bool _p2Down;
        /// <summary>
        /// The left
        /// </summary>
        private bool _p2Left;
        /// <summary>
        /// The right
        /// </summary>
        private bool _p2Right;

        /// <summary>
        /// The world drawable
        /// </summary>
        private readonly struct WorldDrawable
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="WorldDrawable"/> class
            /// </summary>
            /// <param name="type">The type</param>
            /// <param name="index">The index</param>
            /// <param name="sortY">The sort</param>
            public WorldDrawable(int type, int index, float sortY)
            {
                Type = type;
                Index = index;
                SortY = sortY;
            }

            /// <summary>
            /// Gets the value of the type
            /// </summary>
            public int Type { get; }
            /// <summary>
            /// Gets the value of the index
            /// </summary>
            public int Index { get; }
            /// <summary>
            /// Gets the value of the sort y
            /// </summary>
            public float SortY { get; }
        }

        /// <summary>Gets the pure split-camera simulation driven by this director.</summary>
        public SplitCameraGame Game => _game;

        /// <summary>Gets or sets whether the F1 field guide overlay is visible.</summary>
        public bool HelpOverlay
        {
            get => _helpOpen;
            set => _helpOpen = value;
        }

        /// <summary>Gets the logical design width.</summary>
        protected override float DesignWidth => SplitCameraGame.DesignWidth;

        /// <summary>Gets the logical design height.</summary>
        protected override float DesignHeight => SplitCameraGame.DesignHeight;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static SplitCameraDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Loads all split-arena assets, music and optional automation state.</summary>
        protected override void OnGameStart()
        {
            _icon = TryLoadImage("icon/app.bmp");
            _pixel = TryLoadImage("sprite/fx/ui_pixel.bmp");
            _shadow = TryLoadImage("sprite/fx/shadow.bmp");
            _star = TryLoadImage("sprite/pickups/star.bmp");
            _heart = TryLoadImage("sprite/pickups/heart.bmp");
            _slimeSheet = TryLoadImage("sprite/enemies/slime.bmp");
            _batSheet = TryLoadImage("sprite/enemies/bat.bmp");
            _eyeSheet = TryLoadImage("sprite/enemies/eye.bmp");
            _bruteSheet = TryLoadImage("sprite/enemies/brute.bmp");
            _bolt = TryLoadImage("sprite/fx/bolt.bmp");
            _fire = TryLoadImage("sprite/fx/fire.bmp");
            _tree = TryLoadImage("sprite/tilemap/tree-001.bmp");
            _well = TryLoadImage("sprite/tilemap/well-001.bmp");
            _train = TryLoadImage("sprite/tilemap/train-001.bmp");
            _flower = TryLoadImage("sprite/tilemap/flower-005.bmp");
            _grassA = TryLoadImage("sprite/tiles/grass_a.bmp");
            _grassB = TryLoadImage("sprite/tiles/grass_b.bmp");
            _pathTile = TryLoadImage("sprite/tiles/path.bmp");
            _plazaTile = TryLoadImage("sprite/tiles/plaza.bmp");
            _p1Frames = BuildPlayerFrames(false);
            _p2Frames = BuildPlayerFrames(true);

            _time = 0f;
            string screen = Environment.GetEnvironmentVariable("ALIS_SPLIT_SCREEN");
            if (string.Equals(screen, "game", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(screen, "play", StringComparison.OrdinalIgnoreCase))
            {
                _game.StartGame();
            }
            else if (string.Equals(screen, "boss", StringComparison.OrdinalIgnoreCase))
            {
                _game.StartGame();
                _game.StartWaveForTest(SplitCameraGame.TotalWaves);
            }
            else if (string.Equals(screen, "paused", StringComparison.OrdinalIgnoreCase))
            {
                _game.StartGame();
                _game.Pause();
            }
            else if (string.Equals(screen, "help", StringComparison.OrdinalIgnoreCase))
            {
                _helpOpen = true;
            }

            _autoShotPath = Environment.GetEnvironmentVariable("ALIS_SPLIT_SHOT");
            _autoShotFrame = 30;
            string shotFrame = Environment.GetEnvironmentVariable("ALIS_SPLIT_SHOT_FRAME");
            if (!string.IsNullOrWhiteSpace(shotFrame) && int.TryParse(shotFrame, out int parsedFrame))
            {
                _autoShotFrame = Math.Max(1, parsedFrame);
            }

            _frameCounter = 0;
            try
            {
                _music = CreateAudioSource("audio/soundtrack.wav", true, 34f);
                _music.Play();
                _musicPlaying = true;
            }
            catch (Exception)
            {
                _musicPlaying = false;
            }
        }

        /// <summary>Advances input, simulation and feedback events for one frame.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            _frameCounter++;
            if (_hurtFlash > 0f) _hurtFlash = Math.Max(0f, _hurtFlash - deltaTime);
            if (_pickupFlash > 0f) _pickupFlash = Math.Max(0f, _pickupFlash - deltaTime);
            if (_reviveFlash > 0f) _reviveFlash = Math.Max(0f, _reviveFlash - deltaTime);
            if (_waveFlash > 0f) _waveFlash = Math.Max(0f, _waveFlash - deltaTime);
            if (_comboPopupTime > 0f) _comboPopupTime = Math.Max(0f, _comboPopupTime - deltaTime);
            if (!string.IsNullOrEmpty(_autoShotPath) && _frameCounter == _autoShotFrame &&
                Context != null && Context.GraphicManager != null)
            {
                Context.GraphicManager.CaptureFramePath = _autoShotPath;
                Context.GraphicManager.CaptureFrameDelay = 1;
                Context.GraphicManager.ExitAfterCapture = true;
                _autoShotPath = null;
            }

            if (_helpOpen)
            {
                _game.DrainEvents();
                return;
            }

            HandlePointer();
            float p1X = (_p1Right ? 1f : 0f) - (_p1Left ? 1f : 0f);
            float p1Y = (_p1Down ? 1f : 0f) - (_p1Up ? 1f : 0f);
            float p2X = (_p2Right ? 1f : 0f) - (_p2Left ? 1f : 0f);
            float p2Y = (_p2Down ? 1f : 0f) - (_p2Up ? 1f : 0f);
            _game.Update(deltaTime, p1X, p1Y, p2X, p2Y);
            List<SplitEvent> events = _game.DrainEvents();
            for (int i = 0; i < events.Count && i < 6; i++)
            {
                PlayEvent(events[i]);
            }
        }

        /// <summary>Handles menus, movement, attacks, dashes, bolts and overlays.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {

            if (key == ConsoleKey.F8)
            {
                SampleLocalization.Toggle();
                return;
            }
            if (key == ConsoleKey.F11)
            {
                ToggleFullscreen();
                return;
            }

            if (key == ConsoleKey.F1)
            {
                _helpOpen = !_helpOpen;
                return;
            }

            if (_helpOpen)
            {
                if (key == ConsoleKey.Escape)
                {
                    _helpOpen = false;
                }

                return;
            }

            UpdateMovement(key, true);
            switch (_game.Screen)
            {
                case SplitCameraScreen.Menu:
                    NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case SplitCameraScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }
                    else if (key == ConsoleKey.Spacebar)
                    {
                        _game.TryAttack(0);
                    }
                    else if (key == ConsoleKey.F)
                    {
                        _game.TryDash(0);
                    }
                    else if (key == ConsoleKey.Q)
                    {
                        _game.TryShoot(0);
                    }
                    else if (key == ConsoleKey.Enter)
                    {
                        _game.TryAttack(1);
                    }
                    else if (key == ConsoleKey.M)
                    {
                        _game.TryDash(1);
                    }
                    else if (key == ConsoleKey.P)
                    {
                        _game.TryShoot(1);
                    }

                    break;
                case SplitCameraScreen.Paused:
                    NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case SplitCameraScreen.GameOver:
                    NavigateOrActivate(key, _game.GameOverMenu, ActivateGameOverMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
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
            if (!_musicPlaying)
            {
                return;
            }

            try
            {
                _music.Stop();
            }
            catch (Exception)
            {
            }

            _musicPlaying = false;
        }

        /// <summary>Runs the persistent initialization path for headless tests.</summary>
        internal void StartForTest()
        {
            OnGameStart();
        }

        /// <summary>Renders the current screen directly into a batch for tests.</summary>
        /// <param name="ui">Target UI batch.</param>
        internal void RenderForTest(UiBatch ui)
        {
            DrawGame(ui, UiViewport.Fit(1280, 720, SplitCameraGame.DesignWidth, SplitCameraGame.DesignHeight));
        }

        /// <summary>
        /// Builds the player frames using the specified player two
        /// </summary>
        /// <param name="playerTwo">The player two</param>
        /// <returns>The frames</returns>
        private static Image[][] BuildPlayerFrames(bool playerTwo)
        {
            string prefix = playerTwo ? "p2_" : string.Empty;
            string[] groups =
            {
                "tile000", "tile017", "tile034", "tile051"
            };
            Image[][] frames = new Image[4][];
            for (int direction = 0; direction < 4; direction++)
            {
                string baseName = groups[direction];
                int number = int.Parse(baseName.Substring(4), CultureInfo.InvariantCulture);
                frames[direction] = new Image[4];
                for (int frame = 0; frame < 4; frame++)
                {
                    frames[direction][frame] = TryLoadImage("sprite/player/" + prefix + "tile" +
                        (number + frame).ToString("000", CultureInfo.InvariantCulture) + ".bmp");
                }
            }

            return frames;
        }

        /// <summary>
        /// Updates the movement using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="down">The down</param>
        private void UpdateMovement(ConsoleKey key, bool down)
        {
            if (key == ConsoleKey.W)
            {
                _p1Up = down;
            }
            else if (key == ConsoleKey.S)
            {
                _p1Down = down;
            }
            else if (key == ConsoleKey.A)
            {
                _p1Left = down;
            }
            else if (key == ConsoleKey.D)
            {
                _p1Right = down;
            }
            else if (key == ConsoleKey.UpArrow)
            {
                _p2Up = down;
            }
            else if (key == ConsoleKey.DownArrow)
            {
                _p2Down = down;
            }
            else if (key == ConsoleKey.LeftArrow)
            {
                _p2Left = down;
            }
            else if (key == ConsoleKey.RightArrow)
            {
                _p2Right = down;
            }
        }

        /// <summary>
        /// Navigates the or activate using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="menu">The menu</param>
        /// <param name="activate">The activate</param>
        private void NavigateOrActivate(ConsoleKey key, UiMenu menu, Action activate)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                menu.MoveSelection(-1);
                PlaySound("audio/sfx/select.wav", 26f);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                menu.MoveSelection(1);
                PlaySound("audio/sfx/select.wav", 26f);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                PlaySound("audio/sfx/select.wav", 40f);
                activate();
            }
        }

        /// <summary>
        /// Activates the main menu
        /// </summary>
        private void ActivateMainMenu()
        {
            string item = _game.MainMenu.SelectedItem;
            if (item == "Start Adventure")
            {
                _game.StartGame();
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
                _game.StartGame();
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
            }
        }

        /// <summary>
        /// Activates the game over menu
        /// </summary>
        private void ActivateGameOverMenu()
        {
            string item = _game.GameOverMenu.SelectedItem;
            if (item == "Rematch")
            {
                _game.StartGame();
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
            }
        }

        /// <summary>
        /// Handles the pointer
        /// </summary>
        private void HandlePointer()
        {
            if (Context == null || Context.Pointer == null || !Context.Pointer.WasPressed(PointerButton.Left))
            {
                return;
            }

            Vector2F point = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            if (_game.Screen == SplitCameraScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, MenuTopY, MenuTitleHeight, ActivateMainMenu);
            }
            else if (_game.Screen == SplitCameraScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, PauseTopY, PauseTitleHeight, ActivatePauseMenu);
            }
            else if (_game.Screen == SplitCameraScreen.GameOver)
            {
                TryPointer(_game.GameOverMenu, point, GameOverTopY, GameOverTitleHeight, ActivateGameOverMenu);
            }
        }

        /// <summary>
        /// Tries the pointer using the specified menu
        /// </summary>
        /// <param name="menu">The menu</param>
        /// <param name="point">The point</param>
        /// <param name="topY">The top</param>
        /// <param name="titleHeight">The title height</param>
        /// <param name="activate">The activate</param>
        private void TryPointer(UiMenu menu, Vector2F point, float topY, float titleHeight, Action activate)
        {
            int hit = menu.HitTest(point.X, point.Y, 640f, topY, MenuWidth, MenuItemHeight, MenuSpacing,
                titleHeight);
            if (hit >= 0)
            {
                menu.Select(hit);
                PlaySound("audio/sfx/select.wav", 38f);
                activate();
            }
        }

        /// <summary>
        /// Creates the themed palette using the specified border
        /// </summary>
        /// <param name="border">The border</param>
        /// <param name="accent">The accent</param>
        /// <param name="accentSoft">The accent soft</param>
        /// <returns>The ui widget theme</returns>
        private static UiWidgetTheme CreateThemedPalette(Color border, Color accent, Color accentSoft)
        {
            return new UiWidgetTheme
            {
                PanelFill = new Color(10, 16, 30, 255),
                PanelRaised = new Color(16, 26, 48, 255),
                Border = border,
                BorderBright = accent,
                Accent = accent,
                AccentSoft = accentSoft,
                ButtonFill = new Color(22, 36, 64, 255),
                ButtonHover = new Color(34, 58, 100, 255),
                ButtonSelected = new Color(46, 84, 146, 255),
                ButtonDisabled = new Color(24, 32, 48, 255),
                Text = new Color(242, 246, 255, 255),
                MutedText = new Color(170, 194, 226, 255),
                SelectedText = new Color(255, 250, 232, 255),
                Track = new Color(8, 14, 28, 255),
                Positive = new Color(126, 242, 180, 255),
                Negative = new Color(255, 112, 132, 255),
                Shape = UiWidgetShape.CutCorner
            };
        }

        /// <summary>
        /// Menus the panel height using the specified count
        /// </summary>
        /// <param name="count">The count</param>
        /// <param name="titleHeight">The title height</param>
        /// <returns>The float</returns>
        private static float MenuPanelHeight(int count, float titleHeight)
        {
            float items = count <= 0 ? 0f : count * MenuItemHeight + (count - 1) * MenuSpacing;
            return titleHeight + items + 16f;
        }

        /// <summary>
        /// Ises the pointer over using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The bool</returns>
        private bool IsPointerOver(float x, float y, float width, float height)
        {
            if (Context?.Pointer == null || !Context.Pointer.HasData)
            {
                return false;
            }

            Vector2F point = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            return point.X >= x && point.X <= x + width && point.Y >= y && point.Y <= y + height;
        }

        /// <summary>
        /// Draws the themed menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="menu">The menu</param>
        /// <param name="centerX">The center</param>
        /// <param name="topY">The top</param>
        /// <param name="title">The title</param>
        /// <param name="titleHeight">The title height</param>
        /// <param name="titleScale">The title scale</param>
        /// <param name="titleOffsetY">The title offset</param>
        /// <param name="theme">The theme</param>
        /// <param name="header">The header</param>
        private void DrawThemedMenu(UiBatch ui, UiMenu menu, float centerX, float topY, string title,
            float titleHeight, float titleScale, float titleOffsetY, UiWidgetTheme theme, Action header = null)
        {
            float panelX = centerX - MenuWidth * 0.5f;
            float panelHeight = MenuPanelHeight(menu.Count, titleHeight);
            UiWidgets.Panel(ui, panelX, topY, MenuWidth, panelHeight, theme, true, true);
            if (!string.IsNullOrEmpty(title))
            {
                float lineHeight = BitmapFont.LineHeight * titleScale;
                float titleY = titleOffsetY >= 0f
                    ? topY + titleOffsetY
                    : topY + Math.Max(10f, (Math.Min(titleHeight, 70f) - lineHeight) * 0.5f);
                ui.Text(title, centerX, titleY, theme.BorderBright, titleScale, UiTextAlign.Center);
            }

            header?.Invoke();
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY, MenuWidth, MenuItemHeight, MenuSpacing,
                    titleHeight);
                bool selected = i == menu.SelectedIndex;
                bool hovered = IsPointerOver(rect.X, rect.Y, rect.Width, rect.Height);
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, menu.Items[i], selected, hovered,
                    theme, 1.4f);
            }
        }

        /// <summary>
        /// Draws the chip auto using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="label">The label</param>
        /// <param name="theme">The theme</param>
        /// <param name="accent">The accent</param>
        /// <param name="scale">The scale</param>
        /// <param name="height">The height</param>
        /// <param name="minWidth">The min width</param>
        private static void DrawChipAuto(UiBatch ui, float x, float y, string label, UiWidgetTheme theme,
            Color? accent = null, float scale = 0.95f, float height = 26f, float minWidth = 64f)
        {
            string translated = SampleLocalization.Translate(label);
            float width = Math.Max(minWidth, translated.Length * 8f * Math.Max(0.65f, scale) + 22f);
            UiWidgets.Chip(ui, x, y, width, height, label, theme, accent, scale);
        }

        /// <summary>
        /// Draws the language chip using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rightX">The right</param>
        /// <param name="y">The </param>
        /// <param name="theme">The theme</param>
        private void DrawLanguageChip(UiBatch ui, float rightX, float y, UiWidgetTheme theme)
        {
            string hint = SampleLocalization.LanguageHint;
            float width = Math.Max(150f, hint.Length * 8f * 0.95f + 26f);
            UiWidgets.Chip(ui, rightX - width, y, width, 28f, hint, theme, theme.AccentSoft, 0.95f);
        }

        /// <summary>
        /// Plays the event using the specified ev
        /// </summary>
        /// <param name="ev">The ev</param>
        private void PlayEvent(SplitEvent ev)
        {
            switch (ev)
            {
                case SplitEvent.Attack:
                    PlaySound("audio/sfx/attack.wav", 28f);
                    if (_game.PlayerOne.AttackCombo >= 3 || _game.PlayerTwo.AttackCombo >= 3)
                    {
                        _comboPopupTime = 0.65f;
                        _comboPopupText = "HEAVY COMBO!";
                        _pickupFlash = 0.14f;
                        PlaySound("audio/sfx/combo.wav", 38f);
                    }

                    break;
                case SplitEvent.Hit:
                    PlaySound("audio/sfx/hit.wav", 22f);
                    break;
                case SplitEvent.EnemyDefeat:
                    PlaySound("audio/sfx/hit.wav", 30f);
                    PlaySound("audio/sfx/combo.wav", 18f);
                    break;
                case SplitEvent.Hurt:
                    _hurtFlash = 0.28f;
                    PlaySound("audio/sfx/hurt.wav", 34f);
                    break;
                case SplitEvent.Dash:
                    PlaySound("audio/sfx/dash.wav", 26f);
                    break;
                case SplitEvent.Shoot:
                    PlaySound("audio/sfx/pickup.wav", 16f);
                    break;
                case SplitEvent.PickupStar:
                    _pickupFlash = 0.14f;
                    PlaySound("audio/sfx/pickup.wav", 26f);
                    break;
                case SplitEvent.PickupHeart:
                    _pickupFlash = 0.18f;
                    PlaySound("audio/sfx/pickup.wav", 28f);
                    break;
                case SplitEvent.Revive:
                    _reviveFlash = 0.38f;
                    PlaySound("audio/sfx/revive.wav", 36f);
                    break;
                case SplitEvent.WaveStart:
                    _waveFlash = 0.22f;
                    PlaySound("audio/sfx/wave.wav", 30f);
                    break;
                case SplitEvent.WaveClear:
                    _waveFlash = 0.18f;
                    PlaySound("audio/sfx/wave.wav", 34f);
                    break;
                case SplitEvent.Victory:
                    _reviveFlash = 0.5f;
                    PlaySound("audio/sfx/wave.wav", 38f);
                    PlaySound("audio/sfx/revive.wav", 28f);
                    break;
                case SplitEvent.BossSpawn:
                    _waveFlash = 0.36f;
                    PlaySound("audio/sfx/boss.wav", 36f);
                    break;
                case SplitEvent.BossAttack:
                    PlaySound("audio/sfx/boss.wav", 36f);
                    break;
                case SplitEvent.Defeat:
                    _hurtFlash = 0.4f;
                    PlaySound("audio/sfx/hurt.wav", 36f);
                    break;
            }
        }

        /// <summary>
        /// Toggles the fullscreen
        /// </summary>
        private void ToggleFullscreen()
        {
            if (Context?.GraphicManager == null)
            {
                return;
            }

            Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
        }

        /// <summary>
        /// Insides the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        /// <returns>The bool</returns>
        private static bool Inside(float x, float y, float clipX, float clipY, float clipW, float clipH)
        {
            return x >= clipX && x <= clipX + clipW && y >= clipY && y <= clipY + clipH;
        }

        /// <summary>
        /// Draws the clipped image using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="image">The image</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="tint">The tint</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private static void DrawClippedImage(UiBatch ui, Image image, float x, float y, float width, float height,
            Color? tint, float clipX, float clipY, float clipW, float clipH)
        {
            if (image == null)
            {
                return;
            }

            DrawClippedRegion(ui, image, x, y, width, height, 0f, 0f, image.Width, image.Height, tint,
                clipX, clipY, clipW, clipH);
        }

        /// <summary>
        /// Draws the clipped region using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="image">The image</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="sourceX">The source</param>
        /// <param name="sourceY">The source</param>
        /// <param name="sourceWidth">The source width</param>
        /// <param name="sourceHeight">The source height</param>
        /// <param name="tint">The tint</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private static void DrawClippedRegion(UiBatch ui, Image image, float x, float y, float width, float height,
            float sourceX, float sourceY, float sourceWidth, float sourceHeight, Color? tint,
            float clipX, float clipY, float clipW, float clipH)
        {
            if (image == null || width <= 0f || height <= 0f || sourceWidth <= 0f || sourceHeight <= 0f)
            {
                return;
            }

            float left = Math.Max(x, clipX);
            float top = Math.Max(y, clipY);
            float right = Math.Min(x + width, clipX + clipW);
            float bottom = Math.Min(y + height, clipY + clipH);
            if (right <= left || bottom <= top)
            {
                return;
            }

            float u0 = (left - x) / width;
            float v0 = (top - y) / height;
            float u1 = (right - x) / width;
            float v1 = (bottom - y) / height;
            float sx = sourceX + u0 * sourceWidth;
            float sy = sourceY + v0 * sourceHeight;
            float sw = Math.Max(0.001f, (u1 - u0) * sourceWidth);
            float sh = Math.Max(0.001f, (v1 - v0) * sourceHeight);
            ui.ImageRegion(image, left, top, right - left, bottom - top, sx, sy, sw, sh, tint);
        }

        /// <summary>
        /// Draws the solid using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="color">The color</param>
        private void DrawSolid(UiBatch ui, float x, float y, float width, float height, Color color)
        {
            if (width <= 0f || height <= 0f || color.A == 0)
            {
                return;
            }

            if (_pixel != null)
            {
                ui.ImageRegion(_pixel, x, y, width, height, 0f, 0f, _pixel.Width, _pixel.Height, color);
            }
            else
            {
                ui.Rect(x, y, width, height, color);
            }
        }

        /// <summary>
        /// Draws the solid clipped using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="color">The color</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawSolidClipped(UiBatch ui, float x, float y, float width, float height, Color color,
            float clipX, float clipY, float clipW, float clipH)
        {
            if (_pixel == null)
            {
                return;
            }

            DrawClippedRegion(ui, _pixel, x, y, width, height, 0f, 0f, _pixel.Width, _pixel.Height, color,
                clipX, clipY, clipW, clipH);
        }

        /// <summary>Draws the active screen.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            if (_helpOpen)
            {
                DrawHelpScreen(ui);
                return;
            }

            if (_game.Screen == SplitCameraScreen.Menu)
            {
                DrawMenuScreen(ui);
                return;
            }

            if (_game.Screen == SplitCameraScreen.Paused)
            {
                DrawPauseScreen(ui);
                return;
            }

            if (_game.Screen == SplitCameraScreen.GameOver)
            {
                DrawGameOverScreen(ui);
                return;
            }

            DrawView(ui, 0f, _game.PlayerOne, true);
            DrawView(ui, 640f, _game.PlayerTwo, false);
            DrawLowHealthFrame(ui, 0f, _game.PlayerOne);
            DrawLowHealthFrame(ui, 640f, _game.PlayerTwo);
            DrawSolid(ui, 636f, 0f, 8f, 720f, new Color(6, 10, 16, 255));
            DrawSolid(ui, 638.5f, 0f, 3f, 720f, new Color(228, 236, 248, 255));
            if (_hurtFlash > 0f)
            {
                DrawSolid(ui, 0f, 0f, 1280f, 720f,
                    new Color(255, 72, 80, (int) Math.Min(90f, _hurtFlash * 310f)));
            }

            if (_pickupFlash > 0f)
            {
                DrawSolid(ui, 0f, 0f, 1280f, 720f,
                    new Color(255, 226, 140, (int) Math.Min(48f, _pickupFlash * 280f)));
            }

            if (_reviveFlash > 0f)
            {
                DrawSolid(ui, 0f, 0f, 1280f, 720f,
                    new Color(150, 246, 190, (int) Math.Min(64f, _reviveFlash * 170f)));
            }

            if (_waveFlash > 0f)
            {
                DrawSolid(ui, 0f, 0f, 1280f, 720f,
                    new Color(152, 220, 255, (int) Math.Min(40f, _waveFlash * 150f)));
            }

            if (_comboPopupTime > 0f && !string.IsNullOrEmpty(_comboPopupText))
            {
                float alpha = Math.Min(1f, _comboPopupTime * 2.5f);
                UiWidgets.Panel(ui, 480f, 96f, 320f, 42f, _baseTheme, true, true);
                ui.Text(_comboPopupText, 640f, 108f - (0.65f - _comboPopupTime) * 24f,
                    new Color(255, 236, 156, (int) (255 * alpha)), 1.35f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the low health frame using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="player">The player</param>
        private void DrawLowHealthFrame(UiBatch ui, float x, SplitPlayer player)
        {
            if (_game.Screen != SplitCameraScreen.Playing || player.IsDowned || player.Health > 1)
            {
                return;
            }

            float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 7f);
            int alpha = 50 + (int) (46f * pulse);
            Color red = new Color(230, 34, 46, alpha);
            DrawSolid(ui, x, 0f, 640f, 10f, red);
            DrawSolid(ui, x, 710f, 640f, 10f, red);
            DrawSolid(ui, x, 0f, 10f, 720f, red);
            DrawSolid(ui, x + 630f, 0f, 10f, 720f, red);
        }

        /// <summary>
        /// Draws the backdrop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="leftTint">The left tint</param>
        /// <param name="rightTint">The right tint</param>
        private void DrawBackdrop(UiBatch ui, Color leftTint, Color rightTint)
        {
            for (int i = 0; i < 12; i++)
            {
                float t = i / 11f;
                Color color = new Color(
                    (int) (8 + 12 * t),
                    (int) (14 + 18 * t),
                    (int) (26 + 22 * t),
                    255);
                ui.Rect(0f, i * 60f, 1280f, 60f, color);
            }

            ui.Rect(0f, 0f, 640f, 720f, new Color((int) leftTint.R, (int) leftTint.G, (int) leftTint.B, 14));
            ui.Rect(640f, 0f, 640f, 720f, new Color((int) rightTint.R, (int) rightTint.G, (int) rightTint.B, 14));
            for (int i = 0; i < 70; i++)
            {
                float x = (i * 179f + 23f) % 1264f + 8f;
                float y = (i * 113f + 47f) % 704f + 8f;
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 0.8f + i * 1.41f);
                int alpha = 40 + (int) (50 * pulse);
                ui.Rect(x, y, i % 7 == 0 ? 2f : 1.5f, i % 7 == 0 ? 2f : 1.5f,
                    new Color(170, 204, 246, alpha));
            }
        }

        /// <summary>
        /// Draws the menu screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMenuScreen(UiBatch ui)
        {
            Color cyan = new Color(96, 190, 255, 255);
            Color orange = new Color(255, 154, 108, 255);
            Color gold = new Color(255, 222, 144, 255);
            DrawBackdrop(ui, cyan, orange);
            ui.Rect(0f, 0f, 1280f, 6f, gold);
            ui.Rect(0f, 714f, 1280f, 6f, gold);
            ui.Rect(0f, 6f, 640f, 2f, new Color(96, 190, 255, 140));
            ui.Rect(640f, 6f, 640f, 2f, new Color(255, 154, 108, 140));
            ui.Rect(0f, 712f, 640f, 2f, new Color(255, 154, 108, 140));
            ui.Rect(640f, 712f, 640f, 2f, new Color(96, 190, 255, 140));
            ui.Rect(639f, 118f, 2f, 542f, new Color(255, 255, 255, 26));

            if (_icon != null)
            {
                ui.Image(_icon, 78f, 24f, 76f, 76f);
            }

            ui.Text("SPLIT CAMERA", 640f, 18f, gold, 3.2f, UiTextAlign.Center);
            ui.Text("SHARED GARDEN - TWO HEROES, ONE ARENA", 640f, 74f, cyan, 1.2f, UiTextAlign.Center);
            ui.Text("Same enemies in both cameras  |  directional animations  |  co-op revives  |  5 waves + boss",
                640f, 100f, new Color(204, 220, 244, 255), 1.0f, UiTextAlign.Center);

            DrawControlCard(ui, 98f, 130f, 520f, 172f, "PLAYER 1 - CRIMSON", cyan,
                new[] { "WASD  MOVE", "SPACE  SWORD COMBO", "F  DASH", "Q  ARC BOLT" }, false, _p1Theme);
            DrawControlCard(ui, 662f, 130f, 520f, 172f, "PLAYER 2 - AZURE", orange,
                new[] { "ARROWS  MOVE", "ENTER  SWORD COMBO", "M  DASH", "P  ARC BOLT" }, true, _p2Theme);

            UiWidgets.Panel(ui, 150f, 314f, 980f, 40f, _baseTheme, false, false);
            ui.Rect(150f, 314f, 4f, 40f, cyan);
            ui.Rect(1126f, 314f, 4f, 40f, orange);
            ui.Text("FALLEN HEROES AUTO-REVIVE; STAND NEAR YOUR PARTNER TO SPEED THE REVIVE  |  F1 GUIDE",
                640f, 327f, new Color(214, 228, 248, 255), 0.95f, UiTextAlign.Center);

            DrawThemedMenu(ui, _game.MainMenu, 640f, MenuTopY, "MAIN MENU", MenuTitleHeight, 1.6f, -1f, _baseTheme);
            DrawLanguageChip(ui, 1232f, 28f, _baseTheme);
            ui.Text("ESC PAUSE  |  F1 GUIDE  |  F11 FULLSCREEN", 640f, 674f,
                new Color(190, 212, 240, 255), 1.0f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the control card using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="title">The title</param>
        /// <param name="accent">The accent</param>
        /// <param name="lines">The lines</param>
        /// <param name="playerTwo">The player two</param>
        /// <param name="theme">The theme</param>
        private void DrawControlCard(UiBatch ui, float x, float y, float width, float height, string title,
            Color accent, string[] lines, bool playerTwo, UiWidgetTheme theme)
        {
            UiWidgets.Panel(ui, x, y, width, height, theme, false, false);
            float railX = playerTwo ? x + width - 11f : x + 7f;
            ui.Rect(railX, y + 14f, 4f, height - 28f, accent);
            UiWidgets.Chip(ui, x + 18f, y + 10f, 240f, 28f, title, theme, accent, 0.95f);
            for (int i = 0; i < lines.Length; i++)
            {
                UiWidgets.Chip(ui, x + 18f, y + 46f + i * 30f, 310f, 26f, lines[i], theme,
                    new Color((int) accent.R, (int) accent.G, (int) accent.B, 190), 0.95f);
            }

            Image[][] sheets = playerTwo ? _p2Frames : _p1Frames;
            Image sprite = sheets != null && sheets[0] != null ? sheets[0][0] : null;
            if (sprite != null)
            {
                ui.Image(sprite, x + width - 92f, y + 34f, 48f, 96f);
            }
        }

        /// <summary>
        /// Draws the pause screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseScreen(UiBatch ui)
        {
            Color cyan = new Color(96, 190, 255, 255);
            Color orange = new Color(255, 154, 108, 255);
            DrawBackdrop(ui, cyan, orange);
            UiWidgets.ModalScrim(ui, 1280f, 720f, 208, new Color(4, 8, 18, 255));
            DrawThemedMenu(ui, _game.PauseMenu, 640f, PauseTopY, "SIMULATION PAUSED", PauseTitleHeight, 1.7f,
                14f, _baseTheme, () =>
                {
                    ui.Text("Wave " + _game.Wave + "/" + SplitCameraGame.TotalWaves + "  |  P1 " +
                            _game.PlayerOne.Score + " stars  |  P2 " + _game.PlayerTwo.Score + " stars",
                        640f, PauseTopY + 56f, new Color(214, 228, 248, 255), 1.0f, UiTextAlign.Center);
                });
            DrawLanguageChip(ui, 1232f, 28f, _baseTheme);
            ui.Text("ESC RESUME  |  F1 GUIDE  |  F11 FULLSCREEN", 640f, 674f,
                new Color(190, 212, 240, 255), 1.0f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the game over screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameOverScreen(UiBatch ui)
        {
            Color cyan = new Color(96, 190, 255, 255);
            Color orange = new Color(255, 154, 108, 255);
            Color accent = _game.IsVictory ? new Color(255, 224, 146, 255) : new Color(255, 124, 140, 255);
            DrawBackdrop(ui, cyan, orange);
            UiWidgets.ModalScrim(ui, 1280f, 720f, 196, new Color(4, 8, 18, 255));
            ui.Text(_game.WinnerText, 640f, 30f, accent, 2.4f, UiTextAlign.Center);
            ui.Text(_game.IsVictory ? "VICTORY - ALL SHARED WAVES CLEARED" : "DEFEAT - THE GARDEN OVERWHELMS THE HEROES",
                640f, 74f, new Color(214, 228, 248, 255), 1.05f, UiTextAlign.Center);

            DrawResultCard(ui, 120f, 108f, 500f, 156f, _game.PlayerOne, "PLAYER 1", cyan, _p1Theme, _p1Frames,
                false);
            DrawResultCard(ui, 660f, 108f, 500f, 156f, _game.PlayerTwo, "PLAYER 2", orange, _p2Theme, _p2Frames,
                true);

            ui.Text("TIME " + _game.Elapsed.ToString("0.0", CultureInfo.InvariantCulture) + "s  |  WAVE " +
                    _game.Wave + "/" + SplitCameraGame.TotalWaves + "  |  BOSS " +
                    (_game.BossDefeated ? "DEFEATED" : "ALIVE"), 640f, 282f,
                new Color(200, 216, 240, 255), 1.0f, UiTextAlign.Center);
            DrawThemedMenu(ui, _game.GameOverMenu, 640f, GameOverTopY, "RESULT", GameOverTitleHeight, 1.7f, -1f,
                _baseTheme);
            DrawLanguageChip(ui, 1232f, 28f, _baseTheme);
            ui.Text("ENTER ACTIVATE  |  ESC MAIN MENU", 640f, 674f,
                new Color(190, 212, 240, 255), 1.0f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the result card using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="player">The player</param>
        /// <param name="title">The title</param>
        /// <param name="accent">The accent</param>
        /// <param name="theme">The theme</param>
        /// <param name="frames">The frames</param>
        /// <param name="playerTwo">The player two</param>
        private void DrawResultCard(UiBatch ui, float x, float y, float width, float height, SplitPlayer player,
            string title, Color accent, UiWidgetTheme theme, Image[][] frames, bool playerTwo)
        {
            UiWidgets.Panel(ui, x, y, width, height, theme, false, true);
            float railX = playerTwo ? x + width - 11f : x + 7f;
            ui.Rect(railX, y + 14f, 4f, height - 28f, accent);
            UiWidgets.Chip(ui, x + 18f, y + 12f, 170f, 28f, title, theme, accent, 0.95f);
            ui.Text("STARS " + player.Score + "   KILLS " + player.Kills, x + 18f, y + 52f,
                new Color(240, 246, 255, 255), 1.1f);
            ui.Text("HEALTH " + player.Health + "/" + SplitCameraGame.PlayerMaxHealth, x + 18f, y + 84f,
                new Color(204, 224, 248, 255), 0.95f);
            float ratio = SplitCameraGame.PlayerMaxHealth > 0
                ? player.Health / (float) SplitCameraGame.PlayerMaxHealth
                : 0f;
            UiWidgets.ProgressBar(ui, x + 18f, y + 108f, width - 36f, 16f, ratio, accent, theme,
                SplitCameraGame.PlayerMaxHealth - 1);
            Image sprite = frames != null && frames[0] != null ? frames[0][0] : null;
            if (sprite != null)
            {
                ui.Image(sprite, x + width - 82f, y + 44f, 38f, 76f);
            }
        }

        /// <summary>
        /// Draws the help screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHelpScreen(UiBatch ui)
        {
            Color cyan = new Color(96, 190, 255, 255);
            Color orange = new Color(255, 154, 108, 255);
            Color gold = new Color(255, 224, 156, 255);
            DrawBackdrop(ui, cyan, orange);
            UiWidgets.ModalScrim(ui, 1280f, 720f, 208, new Color(4, 8, 18, 255));
            UiWidgets.Panel(ui, 30f, 20f, 1220f, 680f, _baseTheme, false, true);
            ui.Text("SPLIT CAMERA - FIELD GUIDE", 640f, 30f, gold, 1.8f, UiTextAlign.Center);
            ui.Text("F1 / ESC CLOSE  |  TWO CAMERAS, ONE SHARED WORLD", 640f, 60f,
                new Color(200, 218, 244, 255), 0.95f, UiTextAlign.Center);
            ui.Line(56f, 82f, 1224f, 82f, 1f, new Color(255, 214, 128, 110));
            DrawLanguageChip(ui, 1224f, 30f, _baseTheme);

            DrawChipAuto(ui, 56f, 94f, "CONTROLS", _baseTheme, cyan, 0.95f, 24f, 126f);
            string[] controls =
            {
                "PLAYER 1: WASD move, SPACE sword, F dash, Q bolt",
                "PLAYER 2: ARROWS move, ENTER sword, M dash, P bolt",
                "Sword chains a 3-hit combo; the third hit is heavier and wider",
                "Dash grants brief invulnerability; bolts fly across the arena",
                "Stars add score; hearts restore one heart",
                "Downed players auto-revive after 4s; standing close speeds it up",
                "Both players share every enemy, projectile, pickup and wave",
                "ESC pause  |  F1 guide  |  F11 fullscreen  |  Mouse menus"
            };
            for (int i = 0; i < controls.Length; i++)
            {
                ui.Text(controls[i], 56f, 126f + i * 22f, new Color(230, 238, 252, 255), 0.95f);
            }

            DrawChipAuto(ui, 56f, 304f, "SHARED ENEMIES", _baseTheme, orange, 0.95f, 24f, 190f);
            string[] enemies =
            {
                "SLIME - hops toward the nearest hero and lunges after a windup",
                "BAT   - fast erratic flier that telegraphs a longer dart",
                "EYE   - keeps distance, strafes and fires seeking orb volleys",
                "BRUTE - final boss; charges, slams radial rings and summons adds",
                "The SAME enemy positions and health are drawn in both camera views"
            };
            for (int i = 0; i < enemies.Length; i++)
            {
                ui.Text(enemies[i], 56f, 336f + i * 23f, new Color(214, 230, 248, 255), 0.95f);
            }

            ui.Line(624f, 94f, 624f, 474f, 1f, new Color(255, 214, 128, 75));
            DrawChipAuto(ui, 640f, 94f, "BESTIARY", _baseTheme, cyan, 0.95f, 24f, 112f);
            DrawHelpEnemy(ui, _slimeSheet, 640f, 126f, 42f, "SLIME", "Hopper / melee lunge",
                new Color(112, 236, 184, 255));
            DrawHelpEnemy(ui, _batSheet, 640f, 180f, 42f, "BAT", "Erratic dart",
                new Color(182, 128, 255, 255));
            DrawHelpEnemy(ui, _eyeSheet, 640f, 234f, 42f, "EYE", "Ranged volley",
                new Color(255, 104, 148, 255));
            DrawHelpEnemy(ui, _bruteSheet, 640f, 288f, 52f, "GARDEN WARDEN", "Charge / slam / summon",
                new Color(255, 152, 86, 255));

            DrawChipAuto(ui, 640f, 356f, "PLAYER FRAMES", _baseTheme, orange, 0.95f, 24f, 166f);
            Image p1 = _p1Frames != null ? _p1Frames[0][0] : null;
            Image p2 = _p2Frames != null ? _p2Frames[0][0] : null;
            if (p1 != null)
            {
                ui.Image(p1, 648f, 386f, 38f, 76f);
            }

            if (p2 != null)
            {
                ui.Image(p2, 712f, 386f, 38f, 76f);
            }

            ui.Text("P1 - CRIMSON", 648f, 466f, cyan, 0.95f);
            ui.Text("P2 - AZURE", 712f, 466f, orange, 0.95f);

            DrawChipAuto(ui, 56f, 488f, "ARENA RULES", _baseTheme, new Color(170, 255, 190, 255), 0.95f, 24f,
                150f);
            string[] rules =
            {
                "Clear 5 shared waves. Clear a wave to start a short breather and restore your bearings.",
                "Each view clips its own camera cleanly; edge markers point to your partner and the minimap tracks both.",
                "Enemies drop stars, and every 5th drop chance is a heart to keep the team alive.",
                "Defeat the Garden Warden on wave 5 for victory; losing both heroes ends the run."
            };
            for (int i = 0; i < rules.Length; i++)
            {
                ui.Text(rules[i], 56f, 518f + i * 20f, new Color(214, 230, 248, 255), 0.95f);
            }

            ui.Text("All 16 directional frames from the original pack are used for walking, attacks and dashing.",
                56f, 604f, new Color(204, 220, 242, 255), 0.95f);
            ui.Text("F1 OR ESC TO RETURN", 640f, 652f, gold, 1.0f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the help enemy using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="sheet">The sheet</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="name">The name</param>
        /// <param name="description">The description</param>
        /// <param name="accent">The accent</param>
        private void DrawHelpEnemy(UiBatch ui, Image sheet, float x, float y, float size, string name,
            string description, Color accent)
        {
            if (sheet != null)
            {
                float frameWidth = sheet.Width / 4f;
                ui.ImageRegion(sheet, x, y, size, size, 0f, 0f, frameWidth, sheet.Height);
            }

            ui.Text(name, x + size + 16f, y + 6f, accent, 1.0f);
            ui.Text(description, x + size + 16f, y + 28f, new Color(206, 224, 244, 255), 0.9f);
        }

        /// <summary>
        /// Draws the view using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraOwner">The camera owner</param>
        /// <param name="primary">The primary</param>
        private void DrawView(UiBatch ui, float offsetX, SplitPlayer cameraOwner, bool primary)
        {
            Color accent = primary ? new Color(96, 190, 255, 255) : new Color(255, 154, 108, 255);
            float clipX = offsetX + 2f;
            float clipY = 2f;
            float clipW = SplitCameraGame.ViewWidth - 4f;
            float clipH = SplitCameraGame.DesignHeight - 4f;
            float cameraX = cameraOwner.CameraX + _game.ShakeX;
            float cameraY = cameraOwner.CameraY + _game.ShakeY;

            ui.Rect(offsetX, 0f, SplitCameraGame.ViewWidth, SplitCameraGame.DesignHeight,
                new Color(10, 16, 22, 255));
            DrawGround(ui, offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
            DrawShadows(ui, offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
            DrawPickups(ui, offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
            DrawSortedWorld(ui, offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
            DrawProjectiles(ui, offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
            DrawEffects(ui, offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
            DrawCombatOverlays(ui, offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
            DrawTeammateEdgeMarker(ui, offsetX, cameraOwner, clipX, clipY, clipW, clipH);
            DrawWorldText(ui, offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
            DrawHudImages(ui, offsetX, cameraOwner, accent);
            DrawHudText(ui, offsetX, cameraOwner, accent);
        }

        /// <summary>
        /// Chooses the tile using the specified cell x
        /// </summary>
        /// <param name="cellX">The cell</param>
        /// <param name="cellY">The cell</param>
        /// <returns>The image</returns>
        private Image ChooseTile(int cellX, int cellY)
        {
            float worldX = cellX * TileSize + TileSize * 0.5f;
            float worldY = cellY * TileSize + TileSize * 0.5f;
            float dx = worldX - ArenaCenterX;
            float dy = worldY - ArenaCenterY;
            float distance = (float) Math.Sqrt(dx * dx + dy * dy);
            if (distance < 238f)
            {
                return _plazaTile;
            }

            if (distance < 304f || Math.Abs(dx) < 66f || Math.Abs(dy) < 66f)
            {
                return _pathTile;
            }

            return (cellX + cellY) % 2 == 0 ? _grassA : _grassB;
        }

        /// <summary>
        /// Draws the ground using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawGround(UiBatch ui, float offsetX, float cameraX, float cameraY, float clipX,
            float clipY, float clipW, float clipH)
        {
            int minCellX = (int) Math.Floor(cameraX / TileSize) - 1;
            int maxCellX = (int) Math.Floor((cameraX + SplitCameraGame.ViewWidth) / TileSize) + 1;
            int minCellY = (int) Math.Floor(cameraY / TileSize) - 1;
            int maxCellY = (int) Math.Floor((cameraY + SplitCameraGame.DesignHeight) / TileSize) + 1;
            for (int cy = minCellY; cy <= maxCellY; cy++)
            {
                for (int cx = minCellX; cx <= maxCellX; cx++)
                {
                    float worldX = cx * TileSize;
                    float worldY = cy * TileSize;
                    if (worldX + TileSize < 0f || worldY + TileSize < 0f ||
                        worldX > SplitCameraGame.WorldWidth || worldY > SplitCameraGame.WorldHeight)
                    {
                        continue;
                    }

                    Image tile = ChooseTile(cx, cy);
                    float destX = offsetX + worldX - cameraX;
                    float destY = worldY - cameraY;
                    DrawClippedImage(ui, tile, destX, destY, TileSize + 0.5f, TileSize + 0.5f, null,
                        clipX, clipY, clipW, clipH);
                }
            }

            // Soft vignette bands made from tinted strips (foreground images drawn before world objects).
            DrawSolid(ui, offsetX, 0f, SplitCameraGame.ViewWidth, 76f, new Color(4, 8, 14, 70));
            DrawSolid(ui, offsetX, SplitsBottom(), SplitCameraGame.ViewWidth, 40f, new Color(4, 8, 14, 70));
        }

        /// <summary>
        /// Splitses the bottom
        /// </summary>
        /// <returns>The float</returns>
        private static float SplitsBottom()
        {
            return SplitCameraGame.DesignHeight - 40f;
        }

        /// <summary>
        /// Props the image using the specified prop
        /// </summary>
        /// <param name="prop">The prop</param>
        /// <returns>The image</returns>
        private Image PropImage(SplitProp prop)
        {
            switch (prop.Kind)
            {
                case SplitPropKind.Tree:
                    return _tree;
                case SplitPropKind.Well:
                    return _well;
                case SplitPropKind.Train:
                    return _train;
                default:
                    return _flower;
            }
        }

        /// <summary>
        /// Draws the shadow using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawShadow(UiBatch ui, float offsetX, float worldX, float worldY, float cameraX, float cameraY,
            float width, float height, float clipX, float clipY, float clipW, float clipH)
        {
            if (_shadow == null)
            {
                return;
            }

            float screenX = offsetX + worldX - cameraX - width * 0.5f;
            float screenY = worldY - cameraY - height * 0.5f;
            DrawClippedImage(ui, _shadow, screenX, screenY, width, height, new Color(255, 255, 255, 220),
                clipX, clipY, clipW, clipH);
        }

        /// <summary>
        /// Draws the shadows using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawShadows(UiBatch ui, float offsetX, float cameraX, float cameraY, float clipX,
            float clipY, float clipW, float clipH)
        {
            for (int i = 0; i < _game.Props.Count; i++)
            {
                SplitProp prop = _game.Props[i];
                if (prop.Kind == SplitPropKind.Flower)
                {
                    continue;
                }

                float size = prop.DrawSize * 0.55f;
                DrawShadow(ui, offsetX, prop.X, prop.Y + prop.Radius * 0.5f, cameraX, cameraY, size,
                    size * 0.38f, clipX, clipY, clipW, clipH);
            }

            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                SplitEnemy enemy = _game.Enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                float size = enemy.IsBoss ? 68f : enemy.Radius * 2.6f;
                DrawShadow(ui, offsetX, enemy.X, enemy.Y + enemy.Radius * 0.7f, cameraX, cameraY, size,
                    size * 0.42f, clipX, clipY, clipW, clipH);
            }

            DrawPlayerShadow(ui, offsetX, _game.PlayerOne, cameraX, cameraY, clipX, clipY, clipW, clipH);
            DrawPlayerShadow(ui, offsetX, _game.PlayerTwo, cameraX, cameraY, clipX, clipY, clipW, clipH);
        }

        /// <summary>
        /// Draws the player shadow using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="player">The player</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawPlayerShadow(UiBatch ui, float offsetX, SplitPlayer player, float cameraX, float cameraY,
            float clipX, float clipY, float clipW, float clipH)
        {
            DrawShadow(ui, offsetX, player.X, player.Y + 20f, cameraX, cameraY, 44f, 18f, clipX, clipY, clipW,
                clipH);
        }

        /// <summary>
        /// Draws the pickups using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawPickups(UiBatch ui, float offsetX, float cameraX, float cameraY, float clipX,
            float clipY, float clipW, float clipH)
        {
            for (int i = 0; i < _game.Stars.Count; i++)
            {
                SplitStar star = _game.Stars[i];
                float bob = (float) Math.Sin(star.Phase * 4f) * 4f;
                float screenX = offsetX + star.X - cameraX;
                float screenY = star.Y - cameraY + bob;
                float size = 26f + 2f * (float) Math.Sin(star.Phase * 5f);
                DrawClippedImage(ui, _star, screenX - size * 0.5f, screenY - size * 0.5f, size, size, null,
                    clipX, clipY, clipW, clipH);
            }

            for (int i = 0; i < _game.Hearts.Count; i++)
            {
                SplitHeart heart = _game.Hearts[i];
                float bob = (float) Math.Sin(heart.Phase * 4f) * 4f;
                float screenX = offsetX + heart.X - cameraX;
                float screenY = heart.Y - cameraY + bob;
                float size = 28f + 2f * (float) Math.Sin(heart.Phase * 5f);
                DrawClippedImage(ui, _heart, screenX - size * 0.5f, screenY - size * 0.5f, size, size, null,
                    clipX, clipY, clipW, clipH);
            }
        }

        /// <summary>
        /// Draws the sorted world using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawSortedWorld(UiBatch ui, float offsetX, float cameraX, float cameraY, float clipX,
            float clipY, float clipW, float clipH)
        {
            List<WorldDrawable> drawables = new List<WorldDrawable>(_game.Props.Count + _game.Enemies.Count + 2);
            for (int i = 0; i < _game.Props.Count; i++)
            {
                SplitProp prop = _game.Props[i];
                drawables.Add(new WorldDrawable(0, i, prop.Y + prop.DrawOffsetY));
            }

            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                SplitEnemy enemy = _game.Enemies[i];
                if (enemy.IsAlive)
                {
                    drawables.Add(new WorldDrawable(1, i, enemy.Y + enemy.Radius));
                }
            }

            drawables.Add(new WorldDrawable(2, 0, _game.PlayerOne.Y + SplitCameraGame.PlayerRadius));
            drawables.Add(new WorldDrawable(2, 1, _game.PlayerTwo.Y + SplitCameraGame.PlayerRadius));
            drawables.Sort((a, b) => a.SortY.CompareTo(b.SortY));
            for (int i = 0; i < drawables.Count; i++)
            {
                WorldDrawable item = drawables[i];
                if (item.Type == 0)
                {
                    DrawProp(ui, _game.Props[item.Index], offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
                }
                else if (item.Type == 1)
                {
                    DrawEnemy(ui, _game.Enemies[item.Index], offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
                }
                else
                {
                    SplitPlayer player = item.Index == 0 ? _game.PlayerOne : _game.PlayerTwo;
                    DrawPlayer(ui, player, offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
                }
            }
        }

        /// <summary>
        /// Draws the prop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="prop">The prop</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawProp(UiBatch ui, SplitProp prop, float offsetX, float cameraX, float cameraY,
            float clipX, float clipY, float clipW, float clipH)
        {
            Image image = PropImage(prop);
            if (image == null)
            {
                return;
            }

            float screenX = offsetX + prop.X - cameraX;
            float screenY = prop.Y - cameraY + prop.DrawOffsetY;
            float size = prop.DrawSize;
            DrawClippedImage(ui, image, screenX - size * 0.5f, screenY - size * 0.5f, size, size, null,
                clipX, clipY, clipW, clipH);
        }

        /// <summary>
        /// Draws the enemy using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="enemy">The enemy</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawEnemy(UiBatch ui, SplitEnemy enemy, float offsetX, float cameraX, float cameraY,
            float clipX, float clipY, float clipW, float clipH)
        {
            Image sheet;
            int frameCount = 4;
            float frameWidth = 32f;
            float frameHeight = 32f;
            float size;
            float bobY = 0f;
            switch (enemy.Kind)
            {
                case SplitEnemyKind.Bat:
                    sheet = _batSheet;
                    size = 38f;
                    bobY = (float) Math.Sin(enemy.AnimationTime * 8f) * 5f;
                    break;
                case SplitEnemyKind.Eye:
                    sheet = _eyeSheet;
                    size = 38f;
                    bobY = (float) Math.Sin(enemy.AnimationTime * 3f) * 4f;
                    break;
                case SplitEnemyKind.Brute:
                    sheet = _bruteSheet;
                    frameWidth = 64f;
                    frameHeight = 64f;
                    size = 94f;
                    break;
                default:
                    sheet = _slimeSheet;
                    size = 38f;
                    bobY = -Math.Abs((float) Math.Sin(enemy.AnimationTime * 5f)) * 9f;
                    break;
            }

            if (sheet == null)
            {
                Color fallback = enemy.Kind == SplitEnemyKind.Brute
                    ? new Color(255, 152, 86, 255)
                    : new Color(112, 236, 184, 255);
                float sx = offsetX + enemy.X - cameraX;
                float sy = enemy.Y - cameraY;
                DrawSolidClipped(ui, sx - enemy.Radius, sy - enemy.Radius, enemy.Radius * 2f, enemy.Radius * 2f,
                    fallback, clipX, clipY, clipW, clipH);
                return;
            }

            if (frameWidth <= 0f)
            {
                frameWidth = sheet.Width / 4f;
            }

            if (frameHeight <= 0f)
            {
                frameHeight = sheet.Height;
            }

            float animationSpeed = enemy.State == SplitEnemyState.Attacking ? 12f : enemy.Kind == SplitEnemyKind.Brute ? 5f : 8f;
            int frame = ((int) (enemy.AnimationTime * animationSpeed) % frameCount + frameCount) % frameCount;
            float spawnProgress = enemy.State == SplitEnemyState.Spawning
                ? 1f - Math.Max(0f, enemy.SpawnTimer) / (enemy.IsBoss ? 0.9f : 0.42f)
                : 1f;
            float scale = 0.3f + 0.7f * Math.Clamp(spawnProgress, 0f, 1f);
            float drawSize = size * scale;
            float screenX = offsetX + enemy.X - cameraX;
            float screenY = enemy.Y - cameraY + bobY;
            Color tint = Color.White;
            if (enemy.HitFlash > 0f)
            {
                tint = new Color(255, 252, 236, 255);
            }
            else if (enemy.State == SplitEnemyState.Windup)
            {
                tint = new Color(255, 210, 150, 255);
            }

            float alpha = enemy.State == SplitEnemyState.Spawning
                ? 0.45f + 0.55f * Math.Clamp(spawnProgress, 0f, 1f)
                : 1f;
            tint = new Color((int) tint.R, (int) tint.G, (int) tint.B, (int) (255f * alpha));
            DrawClippedRegion(ui, sheet, screenX - drawSize * 0.5f, screenY - drawSize * 0.5f, drawSize, drawSize,
                frame * frameWidth, 0f, frameWidth, frameHeight, tint, clipX, clipY, clipW, clipH);
        }

        /// <summary>
        /// Draws the player using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="player">The player</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawPlayer(UiBatch ui, SplitPlayer player, float offsetX, float cameraX, float cameraY,
            float clipX, float clipY, float clipW, float clipH)
        {
            Image[][] sheets = player.Index == 0 ? _p1Frames : _p2Frames;
            int directionIndex = (int) player.Facing;
            Image frame = null;
            if (sheets != null && directionIndex >= 0 && directionIndex < sheets.Length &&
                sheets[directionIndex] != null && sheets[directionIndex].Length > 0)
            {
                int frameIndex;
                if (player.DashTime > 0f)
                {
                    frameIndex = (int) (player.AnimationTime * 18f) % 4;
                }
                else if (player.AttackTimer > 0f)
                {
                    frameIndex = (int) (player.AnimationTime * 14f) % 4;
                }
                else if (player.Moving)
                {
                    frameIndex = (int) (player.AnimationTime * 10f) % 4;
                }
                else
                {
                    frameIndex = 0;
                }

                frameIndex = Math.Max(0, Math.Min(sheets[directionIndex].Length - 1, frameIndex));
                frame = sheets[directionIndex][frameIndex];
            }

            float screenX = offsetX + player.X - cameraX;
            float idleBob = player.IsDowned ? 0f : (float) Math.Sin(player.AnimationTime * 4f + player.Index) * 1.2f;
            float screenY = player.Y - cameraY + idleBob;
            Color tint;
            if (player.HitFlash > 0f)
            {
                tint = new Color(255, 220, 220, 255);
            }
            else if (player.IsDowned)
            {
                tint = new Color(120, 126, 148, 190);
            }
            else if (player.Invulnerable > 0f && ((int) (player.AnimationTime * 16f) % 2 == 0))
            {
                tint = new Color(190, 220, 255, 170);
            }
            else
            {
                tint = Color.White;
            }

            if (frame != null)
            {
                float width = 36f;
                float height = 72f;
                if (player.DashTime > 0f)
                {
                    for (int i = 1; i <= 3; i++)
                    {
                        float trailX = screenX - player.DashDirX * i * 12f;
                        float trailY = screenY - player.DashDirY * i * 12f;
                        DrawClippedRegion(ui, frame, trailX - width * 0.5f, trailY - height * 0.5f, width, height,
                            0f, 0f, frame.Width, frame.Height,
                            new Color(130, 206, 255, 80 - i * 18), clipX, clipY, clipW, clipH);
                    }
                }

                DrawClippedImage(ui, frame, screenX - width * 0.5f, screenY - height * 0.5f - 12f, width, height,
                    tint, clipX, clipY, clipW, clipH);
            }
            else
            {
                Color fallback = player.Index == 0 ? new Color(96, 190, 255, 255) : new Color(255, 154, 108, 255);
                DrawSolidClipped(ui, screenX - 16f, screenY - 30f, 32f, 60f, fallback, clipX, clipY, clipW, clipH);
            }

            if (player.AttackTimer > 0f)
            {
                DrawSwordArc(ui, player, offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
            }
        }

        /// <summary>
        /// Draws the sword arc using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="player">The player</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawSwordArc(UiBatch ui, SplitPlayer player, float offsetX, float cameraX, float cameraY,
            float clipX, float clipY, float clipW, float clipH)
        {
            float progress = 1f - Math.Clamp(player.AttackTimer / SplitCameraGame.AttackDuration, 0f, 1f);
            float eased = progress * progress * (3f - 2f * progress);
            float start = player.AttackAngle - player.AttackArc * 0.5f;
            float angle = start + player.AttackArc * eased;
            Color accent = player.Index == 0
                ? new Color(150, 226, 255, 230)
                : new Color(255, 196, 132, 230);
            float screenX = offsetX + player.X - cameraX;
            float screenY = player.Y - cameraY;

            int points = 9;
            for (int i = 0; i < points; i++)
            {
                float t = points <= 1 ? 0.5f : i / (float) (points - 1);
                float a = (start + (angle - start) * t) * (float) Math.PI / 180f;
                float radius = player.AttackRange * 0.86f;
                float px = screenX + (float) Math.Cos(a) * radius;
                float py = screenY + (float) Math.Sin(a) * radius;
                float size = 6f + 3f * (float) Math.Sin(t * Math.PI);
                DrawSolidClipped(ui, px - size * 0.5f, py - size * 0.5f, size, size,
                    new Color((int) accent.R, (int) accent.G, (int) accent.B, (int) (accent.A * (1f - progress * 0.35f))),
                    clipX, clipY, clipW, clipH);
            }

            // Blade bar at the leading edge.
            float leading = angle * (float) Math.PI / 180f;
            float bx = screenX + (float) Math.Cos(leading) * player.AttackRange * 0.62f;
            float by = screenY + (float) Math.Sin(leading) * player.AttackRange * 0.62f;
            DrawSolidClipped(ui, bx - 5f, by - 5f, 10f, 10f,
                new Color(255, 246, 214, 235), clipX, clipY, clipW, clipH);
        }

        /// <summary>
        /// Draws the projectiles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawProjectiles(UiBatch ui, float offsetX, float cameraX, float cameraY, float clipX,
            float clipY, float clipW, float clipH)
        {
            for (int i = 0; i < _game.Projectiles.Count; i++)
            {
                SplitProjectile projectile = _game.Projectiles[i];
                if (!projectile.IsAlive)
                {
                    continue;
                }

                Image image = projectile.Hostile ? _fire : _bolt;
                float screenX = offsetX + projectile.X - cameraX;
                float screenY = projectile.Y - cameraY;
                float speed = (float) Math.Sqrt(projectile.Vx * projectile.Vx + projectile.Vy * projectile.Vy);
                if (speed > 1f)
                {
                    float len = Math.Min(18f, speed * 0.035f);
                    float ux = projectile.Vx / speed;
                    float uy = projectile.Vy / speed;
                    DrawSolidClipped(ui, screenX - ux * len - 3f, screenY - uy * len - 3f, 6f, 6f,
                        projectile.Hostile
                            ? new Color(255, 110, 140, 130)
                            : new Color(120, 220, 255, 130), clipX, clipY, clipW, clipH);
                }

                DrawClippedImage(ui, image, screenX - 11f, screenY - 11f, 22f, 22f, null,
                    clipX, clipY, clipW, clipH);
            }
        }

        /// <summary>
        /// Draws the effects using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawEffects(UiBatch ui, float offsetX, float cameraX, float cameraY, float clipX,
            float clipY, float clipW, float clipH)
        {
            for (int i = 0; i < _game.Particles.Count; i++)
            {
                SplitParticle particle = _game.Particles[i];
                float t = particle.MaxLife > 0f ? 1f - Math.Clamp(particle.Life / particle.MaxLife, 0f, 1f) : 1f;
                float size = particle.Size + (particle.EndSize - particle.Size) * t;
                int alpha = (int) (particle.Color.A * Math.Clamp(particle.Life / Math.Max(0.01f, particle.MaxLife), 0f, 1f));
                float screenX = offsetX + particle.X - cameraX;
                float screenY = particle.Y - cameraY;
                DrawSolidClipped(ui, screenX - size * 0.5f, screenY - size * 0.5f, size, size,
                    new Color((int) particle.Color.R, (int) particle.Color.G, (int) particle.Color.B, alpha),
                    clipX, clipY, clipW, clipH);
            }
        }

        /// <summary>
        /// Draws the combat overlays using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawCombatOverlays(UiBatch ui, float offsetX, float cameraX, float cameraY, float clipX,
            float clipY, float clipW, float clipH)
        {
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                SplitEnemy enemy = _game.Enemies[i];
                if (!enemy.IsAlive || enemy.State == SplitEnemyState.Spawning)
                {
                    continue;
                }

                float screenX = offsetX + enemy.X - cameraX;
                float screenY = enemy.Y - cameraY;
                if (enemy.State == SplitEnemyState.Windup)
                {
                    float pulse = 0.45f + 0.55f * (float) Math.Sin(enemy.AnimationTime * 18f);
                    int alpha = 90 + (int) (130f * pulse);
                    Color warn = enemy.Kind == SplitEnemyKind.Eye
                        ? new Color(255, 120, 160, alpha)
                        : new Color(255, 196, 110, alpha);
                    float radius = enemy.IsBoss ? 112f : enemy.Radius + 24f;
                    DrawRing(ui, screenX, screenY, radius, 28, 3f, warn, clipX, clipY, clipW, clipH);
                }

                if (!enemy.IsBoss)
                {
                    float width = enemy.Kind == SplitEnemyKind.Slime ? 34f : 30f;
                    float ratio = enemy.HealthRatio;
                    float barX = screenX - width * 0.5f;
                    float barY = screenY - enemy.Radius - 18f;
                    if (Inside(screenX, barY, clipX, clipY, clipW, clipH))
                    {
                        DrawSolidClipped(ui, barX, barY, width, 4f, new Color(12, 16, 24, 210),
                            clipX, clipY, clipW, clipH);
                        DrawSolidClipped(ui, barX, barY, width * ratio, 4f,
                            enemy.Kind == SplitEnemyKind.Eye
                                ? new Color(255, 110, 150, 245)
                                : new Color(130, 236, 190, 245), clipX, clipY, clipW, clipH);
                    }
                }
            }

            // Respawn bars above downed players.
            DrawRespawnBar(ui, _game.PlayerOne, offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
            DrawRespawnBar(ui, _game.PlayerTwo, offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
        }

        /// <summary>
        /// Draws the respawn bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="player">The player</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawRespawnBar(UiBatch ui, SplitPlayer player, float offsetX, float cameraX, float cameraY,
            float clipX, float clipY, float clipW, float clipH)
        {
            if (!player.IsDowned)
            {
                return;
            }

            float screenX = offsetX + player.X - cameraX;
            float screenY = player.Y - cameraY - 56f;
            if (!Inside(screenX, screenY, clipX, clipY, clipW, clipH))
            {
                return;
            }

            float ratio = 1f - Math.Clamp(player.RespawnTimer / 4f, 0f, 1f);
            DrawSolidClipped(ui, screenX - 22f, screenY, 44f, 6f, new Color(18, 20, 30, 230),
                clipX, clipY, clipW, clipH);
            DrawSolidClipped(ui, screenX - 22f, screenY, 44f * ratio, 6f,
                new Color(255, 190, 120, 245), clipX, clipY, clipW, clipH);
        }

        /// <summary>
        /// Draws the ring using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="radius">The radius</param>
        /// <param name="segments">The segments</param>
        /// <param name="thickness">The thickness</param>
        /// <param name="color">The color</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawRing(UiBatch ui, float centerX, float centerY, float radius, int segments, float thickness,
            Color color, float clipX, float clipY, float clipW, float clipH)
        {
            for (int i = 0; i < segments; i++)
            {
                float angle = i * (float) (Math.PI * 2.0 / segments);
                float x = centerX + (float) Math.Cos(angle) * radius;
                float y = centerY + (float) Math.Sin(angle) * radius;
                DrawSolidClipped(ui, x - thickness * 0.5f, y - thickness * 0.5f, thickness, thickness, color,
                    clipX, clipY, clipW, clipH);
            }
        }

        /// <summary>
        /// Draws the teammate edge marker using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraOwner">The camera owner</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawTeammateEdgeMarker(UiBatch ui, float offsetX, SplitPlayer cameraOwner, float clipX,
            float clipY, float clipW, float clipH)
        {
            SplitPlayer other = ReferenceEquals(cameraOwner, _game.PlayerOne) ? _game.PlayerTwo : _game.PlayerOne;
            float rawX = offsetX + other.X - cameraOwner.CameraX;
            float rawY = other.Y - cameraOwner.CameraY;
            if (Inside(rawX, rawY, clipX + 26f, clipY + 82f, clipW - 52f, clipH - 120f) || other == cameraOwner)
            {
                return;
            }

            float centerX = offsetX + SplitCameraGame.ViewWidth * 0.5f;
            float centerY = SplitCameraGame.DesignHeight * 0.5f;
            float dx = other.X - cameraOwner.X;
            float dy = other.Y - cameraOwner.Y;
            float length = (float) Math.Sqrt(dx * dx + dy * dy);
            if (length < 0.001f)
            {
                return;
            }

            dx /= length;
            dy /= length;
            float minX = offsetX + 30f;
            float maxX = offsetX + SplitCameraGame.ViewWidth - 30f;
            float minY = 200f;
            float maxY = SplitCameraGame.DesignHeight - 92f;
            float tx = (dx > 0f ? (maxX - centerX) : (minX - centerX)) / dx;
            float ty = (dy > 0f ? (maxY - centerY) : (minY - centerY)) / dy;
            float t = Math.Min(Math.Abs(tx), Math.Abs(ty));
            float markerX = centerX + dx * t;
            float markerY = centerY + dy * t;
            Color accent = other.Index == 0
                ? new Color(96, 190, 255, 255)
                : new Color(255, 154, 108, 255);
            DrawSolid(ui, markerX - 9f, markerY - 9f, 18f, 18f, new Color(8, 12, 20, 230));
            DrawSolid(ui, markerX - 6f, markerY - 6f, 12f, 12f, accent);
            DrawSolid(ui, markerX - 2f, markerY - 2f, 4f, 4f, new Color(255, 255, 255, 255));
            string text = other.Label + " " + (int) (length / 25f) + "m";
            if (other.IsDowned)
            {
                text += " DOWN";
            }

            float textWidth = text.Length * 8f * 0.95f + 10f;
            ui.Rect(markerX - textWidth * 0.5f, markerY + 11f, textWidth, 18f, new Color(6, 10, 20, 215));
            ui.Outline(markerX - textWidth * 0.5f, markerY + 11f, textWidth, 18f, 1f,
                new Color((int) accent.R, (int) accent.G, (int) accent.B, 150));
            ui.Text(text, markerX, markerY + 13f, accent, 0.95f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the hud images using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="owner">The owner</param>
        /// <param name="accent">The accent</param>
        private void DrawHudImages(UiBatch ui, float offsetX, SplitPlayer owner, Color accent)
        {
            float width = SplitCameraGame.ViewWidth;
            UiWidgetTheme theme = owner.Index == 0 ? _p1Theme : _p2Theme;

            // Top player card and bottom action strip use the cut-corner arcade frame.
            UiWidgets.Panel(ui, offsetX + 4f, 4f, 632f, 62f, theme, false, false);
            UiWidgets.Panel(ui, offsetX + 4f, 670f, 632f, 46f, theme, false, false);
            DrawSolid(ui, offsetX, 0f, 3f, 720f, new Color((int) accent.R, (int) accent.G, (int) accent.B, 175));
            DrawSolid(ui, offsetX + width - 3f, 0f, 3f, 720f,
                new Color((int) accent.R, (int) accent.G, (int) accent.B, 175));

            UiWidgets.Chip(ui, offsetX + 12f, 10f, 48f, 26f, owner.Label, theme, accent, 0.95f);

            // Hearts and star icon are foreground images so they stay above the arena sprites.
            for (int i = 0; i < SplitCameraGame.PlayerMaxHealth; i++)
            {
                float hx = offsetX + 68f + i * 21f;
                Color tint = i < owner.Health
                    ? new Color(255, 255, 255, 255)
                    : new Color(60, 66, 84, 210);
                DrawClippedImage(ui, _heart, hx, 11f, 20f, 20f, tint, offsetX, 0f, width, 720f);
            }

            DrawClippedImage(ui, _star, offsetX + 182f, 13f, 18f, 18f, null, offsetX, 0f, width, 720f);
            UiWidgets.Chip(ui, offsetX + 584f, 10f, 44f, 24f, "ESC", theme, accent, 0.85f);

            // Cooldown bars in the bottom strip.
            DrawCooldownBar(ui, offsetX + 14f, 694f, 116f, owner.AttackCooldown, SplitCameraGame.AttackCooldown,
                accent, theme);
            DrawCooldownBar(ui, offsetX + 142f, 694f, 116f, owner.ShootCooldown, SplitCameraGame.ShootCooldown,
                new Color(150, 226, 255, 255), theme);
            DrawCooldownBar(ui, offsetX + 270f, 694f, 116f, owner.DashCooldown, SplitCameraGame.DashCooldown,
                new Color(176, 255, 206, 255), theme);

            // Minimap panel.
            float mapPanelX = offsetX + 482f;
            float mapPanelY = 72f;
            float mapPanelW = 150f;
            float mapPanelH = 108f;
            UiWidgets.Panel(ui, mapPanelX, mapPanelY, mapPanelW, mapPanelH, theme, false, false);
            ui.Text("MAP", mapPanelX + 10f, mapPanelY + 6f, new Color(196, 216, 242, 255), 0.9f);
            float mapX = mapPanelX + 12f;
            float mapY = mapPanelY + 24f;
            float mapW = 126f;
            float mapH = 80f;
            ui.Rect(mapX - 2f, mapY - 2f, mapW + 4f, mapH + 4f, new Color(4, 8, 16, 255));
            ui.Outline(mapX - 2f, mapY - 2f, mapW + 4f, mapH + 4f, 1.5f,
                new Color((int) accent.R, (int) accent.G, (int) accent.B, 160));
            float scaleX = mapW / SplitCameraGame.WorldWidth;
            float scaleY = mapH / SplitCameraGame.WorldHeight;
            for (int i = 0; i < _game.Props.Count; i++)
            {
                SplitProp prop = _game.Props[i];
                if (!prop.Blocking)
                {
                    continue;
                }

                DrawSolid(ui, mapX + prop.X * scaleX - 1.5f, mapY + prop.Y * scaleY - 1.5f, 3f, 3f,
                    new Color(84, 132, 92, 220));
            }

            for (int i = 0; i < _game.Stars.Count; i++)
            {
                SplitStar star = _game.Stars[i];
                DrawSolid(ui, mapX + star.X * scaleX - 1.5f, mapY + star.Y * scaleY - 1.5f, 3f, 3f,
                    new Color(255, 224, 120, 240));
            }

            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                SplitEnemy enemy = _game.Enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                float size = enemy.IsBoss ? 6f : 4f;
                DrawSolid(ui, mapX + enemy.X * scaleX - size * 0.5f, mapY + enemy.Y * scaleY - size * 0.5f,
                    size, size, enemy.IsBoss ? new Color(255, 150, 84, 255) : new Color(255, 96, 112, 245));
            }

            DrawSolid(ui, mapX + _game.PlayerOne.X * scaleX - 3f, mapY + _game.PlayerOne.Y * scaleY - 3f, 6f, 6f,
                _game.PlayerOne.IsAlive ? new Color(96, 190, 255, 255) : new Color(96, 190, 255, 110));
            DrawSolid(ui, mapX + _game.PlayerTwo.X * scaleX - 3f, mapY + _game.PlayerTwo.Y * scaleY - 3f, 6f, 6f,
                _game.PlayerTwo.IsAlive ? new Color(255, 154, 108, 255) : new Color(255, 154, 108, 110));

            // Boss bar under the top strip.
            SplitEnemy boss = _game.Boss;
            if (boss != null)
            {
                float panelX = offsetX + 16f;
                float panelY = 72f;
                float panelW = 452f;
                UiWidgets.Panel(ui, panelX, panelY, panelW, 54f, theme, false, false);
                ui.Outline(panelX, panelY, panelW, 54f, 2f, new Color(255, 96, 120, 205));
                Color fill = boss.BossPhase >= 3
                    ? new Color(255, 84, 96, 255)
                    : boss.BossPhase == 2
                        ? new Color(232, 108, 196, 255)
                        : new Color(198, 126, 255, 255);
                UiWidgets.ProgressBar(ui, panelX + 12f, panelY + 30f, panelW - 24f, 14f, boss.HealthRatio, fill,
                    theme, 8);
            }

            // Wave/event banner panel.
            if (_game.BannerTimer > 0f && !string.IsNullOrEmpty(_game.BannerText))
            {
                float bannerW = 480f;
                float bannerX = offsetX + (width - bannerW) * 0.5f;
                float bannerY = 132f;
                UiWidgets.Panel(ui, bannerX, bannerY, bannerW, 42f, theme, true, true);
            }

            if (!_game.IsBossWave && _game.WaveClearTimer > 0f)
            {
                UiWidgets.Panel(ui, offsetX + 200f, 180f, 240f, 34f, theme, false, true);
            }

            if (owner.IsDowned)
            {
                UiWidgets.Panel(ui, offsetX + 228f, 628f, 184f, 32f, theme, false, true);
            }
        }

        /// <summary>
        /// Draws the cooldown bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="cooldown">The cooldown</param>
        /// <param name="maxCooldown">The max cooldown</param>
        /// <param name="color">The color</param>
        /// <param name="theme">The theme</param>
        private void DrawCooldownBar(UiBatch ui, float x, float y, float width, float cooldown, float maxCooldown,
            Color color, UiWidgetTheme theme)
        {
            float ratio = maxCooldown > 0f ? 1f - Math.Clamp(cooldown / maxCooldown, 0f, 1f) : 1f;
            UiWidgets.ProgressBar(ui, x, y, width, 12f, ratio, ratio >= 0.999f ? color :
                new Color((int) color.R, (int) color.G, (int) color.B, 190), theme, 0);
        }

        /// <summary>
        /// Draws the world text using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawWorldText(UiBatch ui, float offsetX, float cameraX, float cameraY, float clipX,
            float clipY, float clipW, float clipH)
        {
            DrawPlayerName(ui, offsetX, _game.PlayerOne, cameraX, cameraY, clipX, clipY, clipW, clipH);
            DrawPlayerName(ui, offsetX, _game.PlayerTwo, cameraX, cameraY, clipX, clipY, clipW, clipH);

            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                SplitEnemy enemy = _game.Enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                if (enemy.IsBoss && enemy.State == SplitEnemyState.Windup)
                {
                    string label = enemy.ActivePattern == 0 ? "CHARGE" : enemy.ActivePattern == 1 ? "SLAM" : "SUMMON";
                    float sx = offsetX + enemy.X - cameraX;
                    float sy = enemy.Y - cameraY - 66f;
                    if (Inside(sx, sy, clipX, clipY, clipW, clipH))
                    {
                        float labelWidth = label.Length * 8f * 0.95f + 12f;
                        ui.Rect(sx - labelWidth * 0.5f, sy - 2f, labelWidth, 19f,
                            new Color(8, 10, 20, 200));
                        ui.Text(label, sx, sy, new Color(255, 220, 160, 255), 0.95f, UiTextAlign.Center);
                    }
                }
            }

            for (int i = 0; i < _game.FloatingTexts.Count; i++)
            {
                SplitFloatingText entry = _game.FloatingTexts[i];
                float sx = offsetX + entry.X - cameraX;
                float sy = entry.Y - cameraY;
                if (!Inside(sx, sy, clipX, clipY, clipW, clipH) || entry.MaxLife <= 0f)
                {
                    continue;
                }

                int alpha = (int) (entry.Color.A * Math.Clamp(entry.Life / entry.MaxLife, 0f, 1f));
                ui.Text(entry.Text, sx, sy,
                    new Color((int) entry.Color.R, (int) entry.Color.G, (int) entry.Color.B, alpha),
                    entry.Scale, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the player name using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="player">The player</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="clipX">The clip</param>
        /// <param name="clipY">The clip</param>
        /// <param name="clipW">The clip</param>
        /// <param name="clipH">The clip</param>
        private void DrawPlayerName(UiBatch ui, float offsetX, SplitPlayer player, float cameraX, float cameraY,
            float clipX, float clipY, float clipW, float clipH)
        {
            float sx = offsetX + player.X - cameraX;
            float sy = player.Y - cameraY - 68f;
            if (!Inside(sx, sy, clipX, clipY, clipW, clipH))
            {
                return;
            }

            Color color = player.Index == 0
                ? new Color(96, 190, 255, 245)
                : new Color(255, 154, 108, 245);
            string text = player.IsDowned
                ? player.Label + " DOWN " + player.RespawnTimer.ToString("0.0", CultureInfo.InvariantCulture) + "s"
                : player.Label;
            ui.Text(text, sx, sy, color, 0.9f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the hud text using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="owner">The owner</param>
        /// <param name="accent">The accent</param>
        private void DrawHudText(UiBatch ui, float offsetX, SplitPlayer owner, Color accent)
        {
            float width = SplitCameraGame.ViewWidth;
            ui.Text("x" + owner.Score, offsetX + 204f, 9f, new Color(255, 236, 172, 255), 1.05f);
            ui.Text("KILLS " + owner.Kills, offsetX + 260f, 11f, new Color(200, 218, 240, 255), 0.95f);

            ui.Text("WAVE " + _game.Wave + "/" + SplitCameraGame.TotalWaves, offsetX + 416f, 8f,
                new Color(242, 246, 255, 255), 1.0f, UiTextAlign.Center);
            string sub = _game.Boss != null
                ? "BOSS PHASE " + _game.Boss.BossPhase
                : "ENEMIES " + _game.EnemiesRemaining;
            ui.Text(sub, offsetX + 416f, 28f, new Color(186, 212, 242, 255), 0.95f, UiTextAlign.Center);

            ui.Text("SWORD", offsetX + 14f, 673f, new Color(200, 218, 240, 255), 1.0f);
            ui.Text("BOLT", offsetX + 142f, 673f, new Color(200, 218, 240, 255), 1.0f);
            ui.Text("DASH", offsetX + 270f, 673f, new Color(200, 218, 240, 255), 1.0f);
            if (owner.AttackCombo > 1)
            {
                ui.Text("COMBO x" + owner.AttackCombo, offsetX + 402f, 673f, new Color(255, 226, 150, 255), 1.0f);
            }

            if (owner.IsDowned)
            {
                ui.Text("REVIVE IN " + owner.RespawnTimer.ToString("0.0", CultureInfo.InvariantCulture) + "s",
                    offsetX + 320f, 636f, new Color(255, 204, 156, 255), 1.0f, UiTextAlign.Center);
            }

            if (_game.Boss != null)
            {
                SplitEnemy boss = _game.Boss;
                ui.Text("GARDEN WARDEN - PHASE " + boss.BossPhase + "  " + boss.Health + "/" + boss.MaxHealth,
                    offsetX + 28f, 78f, new Color(255, 228, 232, 255), 0.95f);
            }

            if (_game.BannerTimer > 0f && !string.IsNullOrEmpty(_game.BannerText))
            {
                float alpha = Math.Min(1f, _game.BannerTimer / 0.35f);
                ui.Text(_game.BannerText, offsetX + width * 0.5f, 146f,
                    new Color(255, 246, 226, (int) (255 * alpha)), 1.0f, UiTextAlign.Center);
            }

            if (!_game.IsBossWave && _game.WaveClearTimer > 0f)
            {
                ui.Text("NEXT WAVE IN " + _game.WaveClearTimer.ToString("0.0", CultureInfo.InvariantCulture),
                    offsetX + width * 0.5f, 188f, new Color(196, 244, 214, 255), 1.0f, UiTextAlign.Center);
            }
        }
    }
}
