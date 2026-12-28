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
        private const float MenuTopY = 430f;
        private const float PauseTopY = 300f;
        private const float GameOverTopY = 360f;
        private const float TileSize = 64f;
        private const float ArenaCenterX = 800f;
        private const float ArenaCenterY = 550f;

        private readonly SplitCameraGame _game = new SplitCameraGame();
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private Image _icon;
        private Image _pixel;
        private Image _shadow;
        private Image _star;
        private Image _heart;
        private Image _slimeSheet;
        private Image _batSheet;
        private Image _eyeSheet;
        private Image _bruteSheet;
        private Image _bolt;
        private Image _fire;
        private Image _tree;
        private Image _well;
        private Image _train;
        private Image _flower;
        private Image _grassA;
        private Image _grassB;
        private Image _pathTile;
        private Image _plazaTile;
        private Image[][] _p1Frames;
        private Image[][] _p2Frames;
        private AudioSource _music;
        private bool _musicPlaying;
        private bool _helpOpen;
        private string _autoShotPath;
        private int _autoShotFrame;
        private int _frameCounter;
        private float _time;
        private float _hurtFlash;
        private float _pickupFlash;
        private float _reviveFlash;
        private float _waveFlash;
        private float _comboPopupTime;
        private string _comboPopupText = string.Empty;
        private bool _p1Up;
        private bool _p1Down;
        private bool _p1Left;
        private bool _p1Right;
        private bool _p2Up;
        private bool _p2Down;
        private bool _p2Left;
        private bool _p2Right;

        private readonly struct WorldDrawable
        {
            public WorldDrawable(int type, int index, float sortY)
            {
                Type = type;
                Index = index;
                SortY = sortY;
            }

            public int Type { get; }
            public int Index { get; }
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
            SampleLocalization.Initialize(typeof(SplitCameraDirector).Assembly);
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

        private void HandlePointer()
        {
            if (Context == null || Context.Pointer == null || !Context.Pointer.WasPressed(PointerButton.Left))
            {
                return;
            }

            Vector2F point = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            if (_game.Screen == SplitCameraScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, MenuTopY, ActivateMainMenu);
            }
            else if (_game.Screen == SplitCameraScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, PauseTopY, ActivatePauseMenu);
            }
            else if (_game.Screen == SplitCameraScreen.GameOver)
            {
                TryPointer(_game.GameOverMenu, point, GameOverTopY, ActivateGameOverMenu);
            }
        }

        private void TryPointer(UiMenu menu, Vector2F point, float topY, Action activate)
        {
            int hit = menu.HitTest(point.X, point.Y, 640f, topY);
            if (hit >= 0)
            {
                menu.Select(hit);
                PlaySound("audio/sfx/select.wav", 38f);
                activate();
            }
        }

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

        private void ToggleFullscreen()
        {
            if (Context?.GraphicManager == null)
            {
                return;
            }

            Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
        }

        private static bool Inside(float x, float y, float clipX, float clipY, float clipW, float clipH)
        {
            return x >= clipX && x <= clipX + clipW && y >= clipY && y <= clipY + clipH;
        }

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
                ui.Text(_comboPopupText, 640f, 112f - (0.65f - _comboPopupTime) * 24f,
                    new Color(255, 236, 156, (int) (255 * alpha)), 1.45f, UiTextAlign.Center);
            }
        }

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

        private void DrawMenuScreen(UiBatch ui)
        {
            Color cyan = new Color(96, 190, 255, 255);
            Color orange = new Color(255, 154, 108, 255);
            DrawBackdrop(ui, cyan, orange);
            ui.Rect(0f, 0f, 1280f, 6f, new Color(255, 214, 128, 255));
            ui.Rect(0f, 714f, 1280f, 6f, new Color(255, 214, 128, 255));

            if (_icon != null)
            {
                ui.Image(_icon, 86f, 34f, 72f, 72f);
            }

            ui.Text("SPLIT CAMERA", 640f, 26f, new Color(255, 222, 144, 255), 3.0f, UiTextAlign.Center);
            ui.Text("SHARED GARDEN - TWO HEROES, ONE ARENA", 640f, 89f, cyan, 1.12f, UiTextAlign.Center);
            ui.Text("Same enemies in both cameras  |  directional animations  |  co-op revives  |  5 waves + boss",
                640f, 118f, new Color(188, 207, 232, 255), 0.92f, UiTextAlign.Center);

            DrawControlCard(ui, 110f, 152f, 500f, 172f, "PLAYER 1 - CRIMSON", cyan,
                new[] { "WASD  MOVE", "SPACE  SWORD COMBO", "F  DASH", "Q  ARC BOLT" }, false);
            DrawControlCard(ui, 670f, 152f, 500f, 172f, "PLAYER 2 - AZURE", orange,
                new[] { "ARROWS  MOVE", "ENTER  SWORD COMBO", "M  DASH", "P  ARC BOLT" }, true);

            ui.Rect(110f, 344f, 1060f, 44f, new Color(10, 16, 28, 220));
            ui.Outline(110f, 344f, 1060f, 44f, 1.5f, new Color(110, 152, 200, 160));
            ui.Text("FALLEN HEROES AUTO-REVIVE; STAND NEAR YOUR PARTNER TO SPEED THE REVIVE  |  F1 GUIDE",
                640f, 354f, new Color(204, 220, 244, 255), 0.86f, UiTextAlign.Center);

            _game.MainMenu.Draw(ui, 640f, MenuTopY, "MAIN MENU");
            ui.Text("ESC PAUSE  |  F1 GUIDE  |  F11 FULLSCREEN", 640f, 682f,
                new Color(160, 188, 222, 255), 0.86f, UiTextAlign.Center);
        }

        private void DrawControlCard(UiBatch ui, float x, float y, float width, float height, string title,
            Color accent, string[] lines, bool playerTwo)
        {
            ui.Rect(x, y, width, height, new Color(10, 16, 28, 225));
            ui.Outline(x, y, width, height, 2f, new Color((int) accent.R, (int) accent.G, (int) accent.B, 220));
            ui.Text(title, x + 20f, y + 14f, accent, 1.1f);
            for (int i = 0; i < lines.Length; i++)
            {
                ui.Text(lines[i], x + 24f, y + 48f + i * 26f, new Color(224, 232, 246, 245), 0.86f);
            }

            Image[][] sheets = playerTwo ? _p2Frames : _p1Frames;
            Image sprite = sheets != null && sheets[0] != null ? sheets[0][0] : null;
            if (sprite != null)
            {
                ui.Image(sprite, x + width - 92f, y + 32f, 48f, 96f);
            }
        }

        private void DrawPauseScreen(UiBatch ui)
        {
            Color cyan = new Color(96, 190, 255, 255);
            Color orange = new Color(255, 154, 108, 255);
            DrawBackdrop(ui, cyan, orange);
            ui.Rect(0f, 0f, 1280f, 720f, new Color(0, 0, 0, 120));
            ui.Text("SIMULATION PAUSED", 640f, 88f, new Color(150, 224, 255, 255), 2.2f, UiTextAlign.Center);
            ui.Text("Wave " + _game.Wave + "/" + SplitCameraGame.TotalWaves + "  |  P1 " +
                    _game.PlayerOne.Score + " stars  |  P2 " + _game.PlayerTwo.Score + " stars",
                640f, 146f, new Color(200, 218, 242, 255), 1.0f, UiTextAlign.Center);
            _game.PauseMenu.Draw(ui, 640f, PauseTopY, "PAUSED");
            ui.Text("ESC RESUME  |  F1 GUIDE  |  F11 FULLSCREEN", 640f, 682f,
                new Color(160, 188, 222, 255), 0.88f, UiTextAlign.Center);
        }

        private void DrawGameOverScreen(UiBatch ui)
        {
            Color cyan = new Color(96, 190, 255, 255);
            Color orange = new Color(255, 154, 108, 255);
            Color accent = _game.IsVictory ? new Color(255, 224, 146, 255) : new Color(255, 124, 140, 255);
            DrawBackdrop(ui, cyan, orange);
            ui.Rect(0f, 0f, 1280f, 720f, new Color(0, 0, 0, 130));
            ui.Text(_game.WinnerText, 640f, 84f, accent, 2.2f, UiTextAlign.Center);
            ui.Text(_game.IsVictory ? "VICTORY - ALL SHARED WAVES CLEARED" : "DEFEAT - THE GARDEN OVERWHELMS THE HEROES",
                640f, 146f, new Color(204, 220, 242, 255), 1.0f, UiTextAlign.Center);

            ui.Rect(190f, 190f, 430f, 130f, new Color(10, 16, 28, 225));
            ui.Outline(190f, 190f, 430f, 130f, 2f, new Color(96, 190, 255, 220));
            ui.Text("PLAYER 1", 210f, 204f, cyan, 1.05f);
            ui.Text("STARS " + _game.PlayerOne.Score + "   KILLS " + _game.PlayerOne.Kills, 210f, 236f,
                new Color(238, 244, 255, 255), 1.0f);
            ui.Text("HEALTH " + _game.PlayerOne.Health + "/" + SplitCameraGame.PlayerMaxHealth, 210f, 268f,
                new Color(190, 222, 245, 255), 0.9f);

            ui.Rect(660f, 190f, 430f, 130f, new Color(10, 16, 28, 225));
            ui.Outline(660f, 190f, 430f, 130f, 2f, new Color(255, 154, 108, 220));
            ui.Text("PLAYER 2", 680f, 204f, orange, 1.05f);
            ui.Text("STARS " + _game.PlayerTwo.Score + "   KILLS " + _game.PlayerTwo.Kills, 680f, 236f,
                new Color(238, 244, 255, 255), 1.0f);
            ui.Text("HEALTH " + _game.PlayerTwo.Health + "/" + SplitCameraGame.PlayerMaxHealth, 680f, 268f,
                new Color(245, 214, 198, 255), 0.9f);

            ui.Text("TIME " + _game.Elapsed.ToString("0.0", CultureInfo.InvariantCulture) + "s  |  WAVE " +
                    _game.Wave + "/" + SplitCameraGame.TotalWaves + "  |  BOSS " +
                    (_game.BossDefeated ? "DEFEATED" : "ALIVE"), 640f, 334f,
                new Color(192, 208, 232, 255), 0.9f, UiTextAlign.Center);
            _game.GameOverMenu.Draw(ui, 640f, GameOverTopY, "RESULT");
            ui.Text("ENTER ACTIVATE  |  ESC MAIN MENU", 640f, 682f,
                new Color(160, 188, 222, 255), 0.88f, UiTextAlign.Center);
        }

        private void DrawHelpScreen(UiBatch ui)
        {
            Color cyan = new Color(96, 190, 255, 255);
            Color orange = new Color(255, 154, 108, 255);
            DrawBackdrop(ui, cyan, orange);
            ui.Rect(50f, 30f, 1180f, 660f, new Color(8, 12, 24, 242));
            ui.Outline(50f, 30f, 1180f, 660f, 2f, new Color(255, 214, 128, 210));
            ui.Text("SPLIT CAMERA - FIELD GUIDE", 640f, 46f, new Color(255, 224, 156, 255), 1.65f,
                UiTextAlign.Center);
            ui.Text("F1 / ESC CLOSE  |  TWO CAMERAS, ONE SHARED WORLD", 640f, 82f,
                new Color(188, 206, 232, 255), 0.82f, UiTextAlign.Center);
            ui.Line(82f, 106f, 1198f, 106f, 1f, new Color(255, 214, 128, 100));

            ui.Text("CONTROLS", 84f, 120f, cyan, 0.92f);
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
                ui.Text(controls[i], 84f, 148f + i * 22f, new Color(222, 232, 246, 244), 0.72f);
            }

            ui.Text("SHARED ENEMIES", 84f, 356f, orange, 0.92f);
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
                ui.Text(enemies[i], 84f, 386f + i * 24f, new Color(206, 224, 244, 244), 0.70f);
            }

            ui.Text("ARENA RULES", 84f, 512f, new Color(170, 255, 190, 255), 0.92f);
            ui.Text("Clear 5 shared waves. Clear a wave to start a short breather and restore your bearings.",
                84f, 540f, new Color(214, 232, 246, 244), 0.70f);
            ui.Text("Each view clips its own camera cleanly; edge markers point to your partner and the minimap tracks both.",
                84f, 562f, new Color(214, 232, 246, 244), 0.70f);
            ui.Text("Enemies drop stars, and every 5th drop chance is a heart to keep the team alive.",
                84f, 584f, new Color(214, 232, 246, 244), 0.70f);
            ui.Text("Defeat the Garden Warden on wave 5 for victory; losing both heroes ends the run.",
                84f, 606f, new Color(214, 232, 246, 244), 0.70f);

            ui.Line(640f, 118f, 640f, 628f, 1f, new Color(255, 214, 128, 70));
            ui.Text("BESTIARY", 670f, 120f, cyan, 0.92f);
            DrawHelpEnemy(ui, _slimeSheet, 670f, 154f, 42f, "SLIME", "Hopper / melee lunge", new Color(112, 236, 184, 255));
            DrawHelpEnemy(ui, _batSheet, 670f, 214f, 42f, "BAT", "Erratic dart", new Color(182, 128, 255, 255));
            DrawHelpEnemy(ui, _eyeSheet, 670f, 274f, 42f, "EYE", "Ranged volley", new Color(255, 104, 148, 255));
            DrawHelpEnemy(ui, _bruteSheet, 670f, 334f, 64f, "GARDEN WARDEN", "Charge / slam / summon", new Color(255, 152, 86, 255));

            ui.Text("PLAYER FRAMES", 670f, 430f, orange, 0.92f);
            Image p1 = _p1Frames != null ? _p1Frames[0][0] : null;
            Image p2 = _p2Frames != null ? _p2Frames[0][0] : null;
            if (p1 != null)
            {
                ui.Image(p1, 676f, 462f, 38f, 76f);
            }

            if (p2 != null)
            {
                ui.Image(p2, 738f, 462f, 38f, 76f);
            }

            ui.Text("P1 - CRIMSON", 676f, 546f, cyan, 0.76f);
            ui.Text("P2 - AZURE", 738f, 546f, orange, 0.76f);
            ui.Text("All 16 directional frames from the original pack are used for walking, attacks and dashing.",
                670f, 584f, new Color(204, 218, 240, 244), 0.68f);
            ui.Text("F1 OR ESC TO RETURN", 640f, 654f, new Color(255, 224, 156, 235), 0.9f, UiTextAlign.Center);
        }

        private void DrawHelpEnemy(UiBatch ui, Image sheet, float x, float y, float size, string name,
            string description, Color accent)
        {
            if (sheet != null)
            {
                float frameWidth = sheet.Width / 4f;
                ui.ImageRegion(sheet, x, y, size, size, 0f, 0f, frameWidth, sheet.Height);
            }

            ui.Text(name, x + size + 16f, y + 8f, accent, 0.9f);
            ui.Text(description, x + size + 16f, y + 30f, new Color(206, 222, 242, 245), 0.7f);
        }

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
            DrawHudImages(ui, offsetX, cameraOwner, accent);
            DrawWorldText(ui, offsetX, cameraX, cameraY, clipX, clipY, clipW, clipH);
            DrawHudText(ui, offsetX, cameraOwner, accent);
        }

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

        private static float SplitsBottom()
        {
            return SplitCameraGame.DesignHeight - 40f;
        }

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

        private void DrawPlayerShadow(UiBatch ui, float offsetX, SplitPlayer player, float cameraX, float cameraY,
            float clipX, float clipY, float clipW, float clipH)
        {
            DrawShadow(ui, offsetX, player.X, player.Y + 20f, cameraX, cameraY, 44f, 18f, clipX, clipY, clipW,
                clipH);
        }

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
            float minY = 92f;
            float maxY = SplitCameraGame.DesignHeight - 54f;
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

            ui.Text(text, markerX, markerY + 14f, accent, 0.66f, UiTextAlign.Center);
        }

        private void DrawHudImages(UiBatch ui, float offsetX, SplitPlayer owner, Color accent)
        {
            float width = SplitCameraGame.ViewWidth;
            DrawSolid(ui, offsetX, 0f, width, 58f, new Color(7, 11, 19, 224));
            DrawSolid(ui, offsetX, 56f, width, 2f, new Color((int) accent.R, (int) accent.G, (int) accent.B, 180));
            DrawSolid(ui, offsetX, 684f, width, 36f, new Color(7, 11, 19, 224));
            DrawSolid(ui, offsetX, 684f, width, 2f, new Color((int) accent.R, (int) accent.G, (int) accent.B, 150));
            DrawSolid(ui, offsetX, 0f, 2f, 720f, new Color((int) accent.R, (int) accent.G, (int) accent.B, 160));
            DrawSolid(ui, offsetX + width - 2f, 0f, 2f, 720f,
                new Color((int) accent.R, (int) accent.G, (int) accent.B, 160));

            // Hearts and star icon are foreground images so they stay above the arena sprites.
            for (int i = 0; i < SplitCameraGame.PlayerMaxHealth; i++)
            {
                float hx = offsetX + 56f + i * 21f;
                Color tint = i < owner.Health
                    ? new Color(255, 255, 255, 255)
                    : new Color(60, 66, 84, 210);
                DrawClippedImage(ui, _heart, hx, 8f, 19f, 19f, tint, offsetX, 0f, width, 720f);
            }

            DrawClippedImage(ui, _star, offsetX + 170f, 9f, 18f, 18f, null, offsetX, 0f, width, 720f);

            // Cooldown bars in the bottom strip.
            DrawCooldownBar(ui, offsetX + 56f, 692f, 64f, owner.AttackCooldown, SplitCameraGame.AttackCooldown,
                accent);
            DrawCooldownBar(ui, offsetX + 172f, 692f, 56f, owner.ShootCooldown, SplitCameraGame.ShootCooldown,
                new Color(150, 226, 255, 255));
            DrawCooldownBar(ui, offsetX + 276f, 692f, 56f, owner.DashCooldown, SplitCameraGame.DashCooldown,
                new Color(176, 255, 206, 255));

            // Minimap panel.
            float mapX = offsetX + 492f;
            float mapY = 68f;
            float mapW = 136f;
            float mapH = 94f;
            DrawSolid(ui, mapX - 4f, mapY - 4f, mapW + 8f, mapH + 8f, new Color(6, 10, 17, 220));
            DrawSolid(ui, mapX - 4f, mapY - 4f, mapW + 8f, 2f, new Color((int) accent.R, (int) accent.G, (int) accent.B, 180));
            DrawSolid(ui, mapX - 4f, mapY + mapH + 2f, mapW + 8f, 2f,
                new Color((int) accent.R, (int) accent.G, (int) accent.B, 180));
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
                    new Color(74, 116, 82, 200));
            }

            for (int i = 0; i < _game.Stars.Count; i++)
            {
                SplitStar star = _game.Stars[i];
                DrawSolid(ui, mapX + star.X * scaleX - 1f, mapY + star.Y * scaleY - 1f, 2f, 2f,
                    new Color(255, 224, 120, 230));
            }

            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                SplitEnemy enemy = _game.Enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                float size = enemy.IsBoss ? 5f : 3f;
                DrawSolid(ui, mapX + enemy.X * scaleX - size * 0.5f, mapY + enemy.Y * scaleY - size * 0.5f,
                    size, size, enemy.IsBoss ? new Color(255, 150, 84, 255) : new Color(255, 96, 112, 245));
            }

            DrawSolid(ui, mapX + _game.PlayerOne.X * scaleX - 3f, mapY + _game.PlayerOne.Y * scaleY - 3f, 6f, 6f,
                _game.PlayerOne.IsAlive ? new Color(96, 190, 255, 255) : new Color(96, 190, 255, 100));
            DrawSolid(ui, mapX + _game.PlayerTwo.X * scaleX - 3f, mapY + _game.PlayerTwo.Y * scaleY - 3f, 6f, 6f,
                _game.PlayerTwo.IsAlive ? new Color(255, 154, 108, 255) : new Color(255, 154, 108, 100));

            // Boss bar under the top strip.
            SplitEnemy boss = _game.Boss;
            if (boss != null)
            {
                float barX = offsetX + 104f;
                float barW = 374f;
                float barY = 72f;
                DrawSolid(ui, barX - 8f, barY - 8f, barW + 16f, 34f, new Color(8, 10, 18, 226));
                DrawSolid(ui, barX - 8f, barY - 8f, barW + 16f, 2f, new Color(255, 118, 132, 200));
                DrawSolid(ui, barX, barY + 12f, barW, 10f, new Color(22, 18, 28, 235));
                Color fill = boss.BossPhase >= 3
                    ? new Color(255, 84, 96, 255)
                    : boss.BossPhase == 2
                        ? new Color(232, 108, 196, 255)
                        : new Color(198, 126, 255, 255);
                DrawSolid(ui, barX, barY + 12f, barW * boss.HealthRatio, 10f, fill);
            }

            // Wave/event banner panel.
            if (_game.BannerTimer > 0f && !string.IsNullOrEmpty(_game.BannerText))
            {
                float alpha = Math.Min(1f, _game.BannerTimer / 0.35f);
                float bannerW = 430f;
                float bannerX = offsetX + (width - bannerW) * 0.5f;
                float bannerY = 132f;
                DrawSolid(ui, bannerX, bannerY, bannerW, 34f, new Color(6, 10, 18, (int) (205 * alpha)));
                DrawSolid(ui, bannerX, bannerY, bannerW, 2f,
                    new Color((int) accent.R, (int) accent.G, (int) accent.B, (int) (190 * alpha)));
                DrawSolid(ui, bannerX, bannerY + 32f, bannerW, 2f,
                    new Color((int) accent.R, (int) accent.G, (int) accent.B, (int) (190 * alpha)));
            }
        }

        private void DrawCooldownBar(UiBatch ui, float x, float y, float width, float cooldown, float maxCooldown,
            Color color)
        {
            float ratio = maxCooldown > 0f ? 1f - Math.Clamp(cooldown / maxCooldown, 0f, 1f) : 1f;
            DrawSolid(ui, x, y, width, 8f, new Color(20, 28, 42, 235));
            DrawSolid(ui, x, y, width * ratio, 8f, ratio >= 0.999f ? color : new Color((int) color.R, (int) color.G,
                (int) color.B, 190));
        }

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
                        ui.Text(label, sx, sy, new Color(255, 220, 160, 255), 0.76f, UiTextAlign.Center);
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
            ui.Text(text, sx, sy, color, 0.68f, UiTextAlign.Center);
        }

        private void DrawHudText(UiBatch ui, float offsetX, SplitPlayer owner, Color accent)
        {
            float width = SplitCameraGame.ViewWidth;
            ui.Text(owner.Label, offsetX + 12f, 10f, accent, 1.08f);
            ui.Text("x" + owner.Score, offsetX + 194f, 10f, new Color(255, 236, 172, 255), 0.92f);
            ui.Text("KILLS " + owner.Kills, offsetX + 238f, 11f, new Color(190, 208, 232, 255), 0.7f);

            ui.Text("WAVE " + _game.Wave + "/" + SplitCameraGame.TotalWaves, offsetX + 404f, 10f,
                new Color(238, 244, 255, 255), 0.9f, UiTextAlign.Center);
            string sub = _game.Boss != null
                ? "BOSS PHASE " + _game.Boss.BossPhase
                : "ENEMIES " + _game.EnemiesRemaining;
            ui.Text(sub, offsetX + 404f, 34f, new Color(176, 204, 234, 255), 0.68f, UiTextAlign.Center);
            ui.Text("MAP", offsetX + 500f, 70f, new Color(160, 190, 220, 255), 0.52f);
            ui.Text("ESC", offsetX + 630f, 34f, new Color(170, 192, 220, 255), 0.62f, UiTextAlign.Right);

            ui.Text("SWORD", offsetX + 10f, 690f, new Color(188, 206, 230, 255), 0.6f);
            ui.Text("BOLT", offsetX + 132f, 690f, new Color(188, 206, 230, 255), 0.6f);
            ui.Text("DASH", offsetX + 232f, 690f, new Color(188, 206, 230, 255), 0.6f);
            if (owner.AttackCombo > 1)
            {
                ui.Text("COMBO x" + owner.AttackCombo, offsetX + 340f, 690f, new Color(255, 226, 150, 255), 0.62f);
            }

            if (owner.IsDowned)
            {
                ui.Text("REVIVE IN " + owner.RespawnTimer.ToString("0.0", CultureInfo.InvariantCulture) + "s",
                    offsetX + 320f, 646f, new Color(255, 200, 150, 255), 0.84f, UiTextAlign.Center);
            }

            if (_game.Boss != null)
            {
                SplitEnemy boss = _game.Boss;
                ui.Text("GARDEN WARDEN - PHASE " + boss.BossPhase + "  " + boss.Health + "/" + boss.MaxHealth,
                    offsetX + 291f, 69f, new Color(255, 226, 230, 255), 0.68f, UiTextAlign.Center);
            }

            if (_game.BannerTimer > 0f && !string.IsNullOrEmpty(_game.BannerText))
            {
                float alpha = Math.Min(1f, _game.BannerTimer / 0.35f);
                ui.Text(_game.BannerText, offsetX + width * 0.5f, 142f,
                    new Color(255, 244, 220, (int) (255 * alpha)), 0.88f, UiTextAlign.Center);
            }

            if (!_game.IsBossWave)
            {
                // Keep the minimap label compact; the next-wave timer appears while waiting.
                if (_game.WaveClearTimer > 0f)
                {
                    ui.Text("NEXT WAVE IN " + _game.WaveClearTimer.ToString("0.0", CultureInfo.InvariantCulture),
                        offsetX + width * 0.5f, 178f, new Color(190, 236, 210, 255), 0.78f, UiTextAlign.Center);
                }
            }
        }
    }
}
