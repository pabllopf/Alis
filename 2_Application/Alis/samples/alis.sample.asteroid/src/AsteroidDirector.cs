// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AsteroidDirector.cs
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
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.Asteroid
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Asteroids sample.
    /// </summary>
    public sealed class AsteroidDirector : ImmediateModeGame
    {
        /// <summary>
        /// The ship sprite size
        /// </summary>
        private const float ShipSpriteSize = 64f;
        /// <summary>
        /// The asteroid game
        /// </summary>
        private readonly AsteroidGame _game = new AsteroidGame();
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _asteroidTextures = new Image[4];
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _explosionFrames = new Image[6];
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _thrustFrames = new Image[2];
        /// <summary>
        /// The visual effect
        /// </summary>
        private readonly List<VisualEffect> _effects = new List<VisualEffect>();
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// Looping engine rumble while thrust is held.
        /// </summary>
        private AudioSource _thrustLoop;
        /// <summary>
        /// Whether the thrust loop is currently playing.
        /// </summary>
        private bool _thrustLoopPlaying;
        /// <summary>
        /// Remaining white hit flash.
        /// </summary>
        private float _hitFlash;
        /// <summary>
        /// Remaining red damage flash.
        /// </summary>
        private float _damageFlash;
        /// <summary>
        /// Remaining shield impact flash.
        /// </summary>
        private float _shieldFlash;
        /// <summary>
        /// Bullet trail emission timer.
        /// </summary>
        private float _bulletTrailTimer;
        /// <summary>
        /// The ship
        /// </summary>
        private Image _ship;
        /// <summary>
        /// The bullet sprite
        /// </summary>
        private Image _bulletSprite;
        /// <summary>
        /// The shield sprite
        /// </summary>
        private Image _shieldSprite;
        /// <summary>
        /// The spark sprite
        /// </summary>
        private Image _sparkSprite;
        /// <summary>
        /// The nebula
        /// </summary>
        private Image _nebula;
        /// <summary>
        /// The planet
        /// </summary>
        private Image _planet;
        /// <summary>
        /// The star small
        /// </summary>
        private Image _starSmall;
        /// <summary>
        /// The star cross
        /// </summary>
        private Image _starCross;
        /// <summary>
        /// The star bright
        /// </summary>
        private Image _starBright;
        /// <summary>
        /// The turn left
        /// </summary>
        private bool _turnLeft;
        /// <summary>
        /// The turn right
        /// </summary>
        private bool _turnRight;
        /// <summary>
        /// The thrust
        /// </summary>
        private bool _thrust;
        /// <summary>
        /// The visual time
        /// </summary>
        private float _visualTime;
        /// <summary>
        /// The trail timer
        /// </summary>
        private float _trailTimer;
        /// <summary>
        /// The wave banner
        /// </summary>
        private float _waveBanner;
        /// <summary>
        /// The last wave
        /// </summary>
        private int _lastWave;
        /// <summary>
        /// The visual random
        /// </summary>
        private uint _visualRandom = 0xBADC0FFEu;
        /// <summary>
        /// Center X shared by all menus.
        /// </summary>
        private const float MenuCenterX = 640f;
        /// <summary>
        /// Top Y of the main menu panel.
        /// </summary>
        private const float MainMenuTopY = 470f;
        /// <summary>
        /// Top Y of the pause menu panel.
        /// </summary>
        private const float PauseMenuTopY = 320f;
        /// <summary>
        /// Top Y of the game-over menu panel.
        /// </summary>
        private const float GameOverMenuTopY = 360f;
        /// <summary>
        /// Left X of the main-menu volume panel.
        /// </summary>
        private const float VolumePanelX = 420f;
        /// <summary>
        /// Top Y of the main-menu volume panel.
        /// </summary>
        private const float VolumePanelY = 380f;
        /// <summary>
        /// Width of the main-menu volume panel.
        /// </summary>
        private const float VolumePanelWidth = 440f;
        /// <summary>
        /// Height of the main-menu volume panel.
        /// </summary>
        private const float VolumePanelHeight = 74f;
        /// <summary>
        /// Left X of the volume slider.
        /// </summary>
        private const float VolumeSliderX = 444f;
        /// <summary>
        /// Top Y of the volume slider.
        /// </summary>
        private const float VolumeSliderY = 398f;
        /// <summary>
        /// Width of the volume slider.
        /// </summary>
        private const float VolumeSliderWidth = 392f;
        /// <summary>
        /// Text scale used by the volume slider.
        /// </summary>
        private const float VolumeSliderScale = 1.1f;
        /// <summary>
        /// Current music volume percentage.
        /// </summary>
        private float _volume = 45f;
        /// <summary>
        /// Whether the pointer is currently dragging the volume slider.
        /// </summary>
        private bool _volumeDragging;
        /// <summary>
        /// Custom space-arcade widget theme for this sample.
        /// </summary>
        private static readonly UiWidgetTheme Theme = CreateTheme();

        /// <summary>
        /// Creates the sample widget theme with its own palette and cut-corner silhouette.
        /// </summary>
        /// <returns>The configured theme.</returns>
        private static UiWidgetTheme CreateTheme()
        {
            return new UiWidgetTheme
            {
                Shape = UiWidgetShape.CutCorner,
                PanelFill = new Color(8, 14, 30, 255),
                PanelRaised = new Color(16, 28, 54, 255),
                Border = new Color(76, 138, 190, 255),
                BorderBright = new Color(255, 214, 112, 255),
                Accent = new Color(255, 214, 112, 255),
                AccentSoft = new Color(96, 204, 244, 255),
                ButtonFill = new Color(14, 28, 54, 255),
                ButtonHover = new Color(24, 46, 84, 255),
                ButtonSelected = new Color(34, 76, 122, 255),
                ButtonDisabled = new Color(12, 18, 30, 255),
                Text = new Color(236, 242, 255, 255),
                MutedText = new Color(172, 196, 226, 255),
                SelectedText = new Color(255, 248, 220, 255),
                Track = new Color(4, 8, 18, 255),
                Positive = new Color(118, 228, 170, 255),
                Negative = new Color(255, 118, 118, 255)
            };
        }

        /// <summary>
        /// The visual effect kind enum
        /// </summary>
        private enum VisualEffectKind
        {
            /// <summary>
            /// The explosion visual effect kind
            /// </summary>
            Explosion,
            /// <summary>
            /// The spark visual effect kind
            /// </summary>
            Spark,
            /// <summary>
            /// The trail visual effect kind
            /// </summary>
            Trail,
            /// <summary>
            /// Expanding shockwave ring.
            /// </summary>
            Ring,
            /// <summary>
            /// Rotating asteroid debris shard.
            /// </summary>
            Debris
        }

        /// <summary>
        /// The visual effect class
        /// </summary>
        private sealed class VisualEffect
        {
            /// <summary>
            /// Gets or sets the value of the kind
            /// </summary>
            public VisualEffectKind Kind { get; set; }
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
            /// Gets or sets the value of the warm
            /// </summary>
            public bool Warm { get; set; }
            /// <summary>
            /// Gets or sets the current rotation in degrees.
            /// </summary>
            public float Rotation { get; set; }
            /// <summary>
            /// Gets or sets the rotation speed in degrees per second.
            /// </summary>
            public float RotationSpeed { get; set; }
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
        public AsteroidGame Game => _game;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static AsteroidDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Loads asteroid assets, visual effects, backgrounds and music.</summary>
        protected override void OnGameStart()
        {
            _ship = TryLoadImage("ship_fighter.bmp") ?? TryLoadImage("player.bmp");
            for (int i = 0; i < _asteroidTextures.Length; i++)
            {
                _asteroidTextures[i] = TryLoadImage("asteroid_rock_" + i + ".bmp") ?? TryLoadImage("asteroid_" + i + ".bmp");
            }

            for (int i = 0; i < _explosionFrames.Length; i++)
            {
                _explosionFrames[i] = TryLoadImage("fx_explosion_" + i + ".bmp");
            }

            for (int i = 0; i < _thrustFrames.Length; i++)
            {
                _thrustFrames[i] = TryLoadImage("fx_thrust_" + i + ".bmp");
            }

            _bulletSprite = TryLoadImage("bullet_plasma.bmp");
            _shieldSprite = TryLoadImage("fx_shield.bmp");
            _sparkSprite = TryLoadImage("fx_spark.bmp");
            _nebula = TryLoadImage("bg_nebula.bmp");
            _planet = TryLoadImage("bg_planet.bmp");
            _starSmall = TryLoadImage("star_small.bmp");
            _starCross = TryLoadImage("star_cross.bmp");
            _starBright = TryLoadImage("star_bright.bmp");
            _music = CreateAudioSource("soundtrack.wav", true, _volume);
            _thrustLoop = CreateAudioSource("thrust.wav", true, 24f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates simulation, audio feedback, particles and pointer menus.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _visualTime += deltaTime;
            UpdateVolumePointer();
            HandlePointer();
            AsteroidEvent before = _game.LastEvent;
            _game.Update(deltaTime, _turnLeft, _turnRight, _thrust);
            if (_game.Wave != _lastWave)
            {
                _lastWave = _game.Wave;
                _waveBanner = 1.35f;
            }

            if (_game.LastEvent != AsteroidEvent.None && _game.LastEvent != before)
            {
                PlayEventSound(_game.LastEvent);
                SpawnEventEffect(_game.LastEvent);
            }

            UpdateEffects(deltaTime);
            UpdateTrail(deltaTime);
            UpdateBulletTrails(deltaTime);
            UpdateThrustAudio();
            if (_hitFlash > 0f)
            {
                _hitFlash = Math.Max(0f, _hitFlash - deltaTime);
            }

            if (_damageFlash > 0f)
            {
                _damageFlash = Math.Max(0f, _damageFlash - deltaTime);
            }

            if (_shieldFlash > 0f)
            {
                _shieldFlash = Math.Max(0f, _shieldFlash - deltaTime);
            }

            if (_waveBanner > 0f)
            {
                _waveBanner = Math.Max(0f, _waveBanner - deltaTime);
            }
        }

        /// <summary>Handles keys for menus and ship controls.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {

            if (key == ConsoleKey.F8)
            {
                SampleLocalization.Toggle();
                return;
            }
            UpdateControlFlags(key, true);
            switch (_game.Screen)
            {
                case AsteroidScreen.Menu:
                    NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case AsteroidScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }
                    else if (key == ConsoleKey.Spacebar)
                    {
                        if (_game.Fire())
                        {
                            PlayEventSound(AsteroidEvent.Fire);
                            SpawnMuzzleEffect();
                        }
                    }

                    break;
                case AsteroidScreen.Paused:
                    NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case AsteroidScreen.GameOver:
                    NavigateOrActivate(key, _game.GameOverMenu, ActivateGameOverMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        ReturnToMenu();
                    }

                    break;
            }
        }

        /// <summary>Keeps control flags synchronized while keys are held.</summary>
        /// <param name="key">Held key.</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            UpdateControlFlags(key, true);
        }

        /// <summary>Clears control flags on release.</summary>
        /// <param name="key">Released key.</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            UpdateControlFlags(key, false);
        }

        /// <summary>Stops soundtrack playback on exit.</summary>
        protected override void OnGameExit()
        {
            try
            {
                _music.Stop();
                _thrustLoop.Stop();
            }
            catch (Exception)
            {
            }

            _thrustLoopPlaying = false;
        }

        /// <summary>
        /// Updates the control flags using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="down">The down</param>
        private void UpdateControlFlags(ConsoleKey key, bool down)
        {
            if (key == ConsoleKey.A || key == ConsoleKey.LeftArrow)
            {
                _turnLeft = down;
            }
            else if (key == ConsoleKey.D || key == ConsoleKey.RightArrow)
            {
                _turnRight = down;
            }
            else if (key == ConsoleKey.W || key == ConsoleKey.UpArrow)
            {
                _thrust = down;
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
            _effects.Clear();
            _trailTimer = 0f;
            _bulletTrailTimer = 0f;
            _hitFlash = 0f;
            _damageFlash = 0f;
            _shieldFlash = 0f;
            _lastWave = _game.Wave;
            _waveBanner = 1.35f;
        }

        /// <summary>
        /// Returns the to menu
        /// </summary>
        private void ReturnToMenu()
        {
            _game.ReturnToMenu();
            _effects.Clear();
            _waveBanner = 0f;
        }

        /// <summary>
        /// Handles the pointer
        /// </summary>
        private void HandlePointer()
        {
            if (Context == null || !Context.Pointer.WasPressed(PointerButton.Left))
            {
                return;
            }

            Vector2F point = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            if (_game.Screen == AsteroidScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, MainMenuTopY, ActivateMainMenu);
            }
            else if (_game.Screen == AsteroidScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, PauseMenuTopY, ActivatePauseMenu);
            }
            else if (_game.Screen == AsteroidScreen.GameOver)
            {
                TryPointer(_game.GameOverMenu, point, GameOverMenuTopY, ActivateGameOverMenu);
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
            int hit = menu.HitTest(point.X, point.Y, MenuCenterX, topY);
            if (hit >= 0)
            {
                menu.Select(hit);
                activate();
            }
        }

        /// <summary>
        /// Updates the main-menu volume slider from pointer press and drag input.
        /// </summary>
        private void UpdateVolumePointer()
        {
            if (Context == null || _game.Screen != AsteroidScreen.Menu)
            {
                _volumeDragging = false;
                return;
            }

            float trackY = VolumeSliderY + BitmapFont.LineHeight * VolumeSliderScale + 8f;
            Vector2F point = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            bool inside = point.X >= VolumeSliderX - 12f && point.X <= VolumeSliderX + VolumeSliderWidth + 12f &&
                          point.Y >= VolumeSliderY - 6f && point.Y <= trackY + 20f;
            if (Context.Pointer.WasPressed(PointerButton.Left) && inside)
            {
                _volumeDragging = true;
            }

            if (!_volumeDragging)
            {
                return;
            }

            if (!Context.Pointer.IsDown(PointerButton.Left))
            {
                _volumeDragging = false;
                return;
            }

            float normalized = Math.Max(0f, Math.Min(1f, (point.X - VolumeSliderX) / VolumeSliderWidth));
            _volume = normalized * 100f;
            _music.Volume = _volume;
        }

        /// <summary>
        /// Draws the main-menu volume panel and themed slider.
        /// </summary>
        /// <param name="ui">Target batch.</param>
        private void DrawVolumeSlider(UiBatch ui)
        {
            UiWidgets.Panel(ui, VolumePanelX, VolumePanelY, VolumePanelWidth, VolumePanelHeight, Theme,
                _volumeDragging, false);
            float normalized = Math.Max(0f, Math.Min(1f, _volume / 100f));
            int percent = (int) Math.Round(normalized * 100f);
            UiWidgets.Slider(ui, VolumeSliderX, VolumeSliderY, VolumeSliderWidth, "VOLUME", normalized,
                percent + "%", Theme, _volumeDragging, VolumeSliderScale);
        }

        /// <summary>
        /// Draws a themed menu panel with upright buttons aligned to UiMenu hit rectangles.
        /// </summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="menu">Menu model.</param>
        /// <param name="centerX">Panel center X.</param>
        /// <param name="topY">Panel top Y.</param>
        /// <param name="title">Localized panel title.</param>
        /// <param name="hasPointer">Whether pointer coordinates are valid.</param>
        /// <param name="pointer">Logical pointer coordinates.</param>
        private static void DrawMenuPanel(UiBatch ui, UiMenu menu, float centerX, float topY, string title,
            bool hasPointer, Vector2F pointer)
        {
            float panelHeight = menu.GetPanelHeight();
            float width = UiMenu.DefaultWidth;
            UiWidgets.Panel(ui, centerX - width * 0.5f, topY, width, panelHeight, Theme, true, true);
            const float titleScale = 1.8f;
            ui.Text(title, centerX, topY + (UiMenu.DefaultTitleHeight - BitmapFont.LineHeight * titleScale) * 0.5f,
                Theme.Accent, titleScale, UiTextAlign.Center);
            ui.Rect(centerX - 36f, topY + UiMenu.DefaultTitleHeight - 12f, 72f, 2f, Theme.AccentSoft);
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY);
                bool selected = menu.SelectedIndex == i;
                bool hovered = hasPointer && pointer.X >= rect.X && pointer.X <= rect.X + rect.Width &&
                               pointer.Y >= rect.Y && pointer.Y <= rect.Y + rect.Height;
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, menu.Items[i], selected,
                    hovered && !selected, Theme, 1.8f);
            }
        }

        /// <summary>
        /// Draws compact score chips below a modal panel for the active run.
        /// </summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="y">Top Y.</param>
        private void DrawModalStats(UiBatch ui, float y)
        {
            UiWidgets.Chip(ui, 416f, y, 204f, 38f, "SCORE " + _game.Score, Theme, null, 1.15f);
            UiWidgets.Chip(ui, 632f, y, 232f, 38f, "BEST " + _game.BestScore, Theme, Theme.AccentSoft, 1.15f);
        }

        /// <summary>
        /// Plays the event sound using the specified game event
        /// </summary>
        /// <param name="gameEvent">The game event</param>
        private void PlayEventSound(AsteroidEvent gameEvent)
        {
            switch (gameEvent)
            {
                case AsteroidEvent.Fire:
                    PlaySound("fire.wav", 65f);
                    break;
                case AsteroidEvent.Hit:
                    PlaySound("bangLarge.wav", 72f);
                    break;
                case AsteroidEvent.Damage:
                    PlaySound("shield_hit.wav", 82f);
                    PlaySound("extraShip.wav", 46f);
                    break;
                case AsteroidEvent.Wave:
                    PlaySound("saucerBig.wav", 60f);
                    PlaySound("extraShip.wav", 34f);
                    break;
            }
        }

        /// <summary>
        /// Spawns the event effect using the specified game event
        /// </summary>
        /// <param name="gameEvent">The game event</param>
        private void SpawnEventEffect(AsteroidEvent gameEvent)
        {
            if (gameEvent == AsteroidEvent.Hit)
            {
                float size = Math.Max(58f, _game.LastEventSize * 1.45f);
                _hitFlash = Math.Max(_hitFlash, 0.14f);
                AddExplosion(_game.LastEventX, _game.LastEventY, size, 0.46f);
                AddSparks(_game.LastEventX, _game.LastEventY, 9, true, 1f);
                AddRing(_game.LastEventX, _game.LastEventY, size * 1.35f, 0.34f, true);
                AddDebris(_game.LastEventX, _game.LastEventY, 6, size);
            }
            else if (gameEvent == AsteroidEvent.Damage)
            {
                _damageFlash = 0.4f;
                _shieldFlash = 0.55f;
                AddExplosion(_game.LastEventX, _game.LastEventY, 154f, 0.66f);
                AddSparks(_game.LastEventX, _game.LastEventY, 18, true, 1.25f);
                AddRing(_game.LastEventX, _game.LastEventY, 190f, 0.5f, false);
                AddDebris(_game.LastEventX, _game.LastEventY, 12, 120f);
            }
            else if (gameEvent == AsteroidEvent.Wave)
            {
                AddRing(_game.LastEventX, _game.LastEventY, 240f, 0.55f, false);
                AddSparks(_game.LastEventX, _game.LastEventY, 8, false, 0.7f);
            }
        }

        /// <summary>
        /// Spawns the muzzle effect
        /// </summary>
        private void SpawnMuzzleEffect()
        {
            AddSparks(_game.LastEventX, _game.LastEventY, 3, false, 0.35f);
        }

        /// <summary>
        /// Adds the explosion using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="duration">The duration</param>
        private void AddExplosion(float x, float y, float size, float duration)
        {
            _effects.Add(new VisualEffect
            {
                Kind = VisualEffectKind.Explosion,
                X = x,
                Y = y,
                Size = size,
                Duration = duration
            });
        }

        /// <summary>
        /// Adds the sparks using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="warm">The warm</param>
        /// <param name="speedScale">The speed scale</param>
        private void AddRing(float x, float y, float size, float duration, bool warm)
        {
            _effects.Add(new VisualEffect
            {
                Kind = VisualEffectKind.Ring,
                X = x,
                Y = y,
                Size = size,
                Duration = duration,
                Warm = warm
            });
        }

        /// <summary>
        /// Adds the debris using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="size">The size</param>
        private void AddDebris(float x, float y, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = NextVisual() * (float) Math.PI * 2f;
                float speed = 45f + NextVisual() * 130f;
                _effects.Add(new VisualEffect
                {
                    Kind = VisualEffectKind.Debris,
                    X = x,
                    Y = y,
                    Vx = (float) Math.Cos(angle) * speed,
                    Vy = (float) Math.Sin(angle) * speed,
                    Size = Math.Max(5f, size * (0.07f + NextVisual() * 0.08f)),
                    Duration = 0.55f + NextVisual() * 0.45f,
                    Rotation = NextVisual() * 360f,
                    RotationSpeed = -260f + NextVisual() * 520f,
                    Warm = true
                });
            }
        }

        /// <summary>
        /// Adds the sparks using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="warm">The warm</param>
        /// <param name="speedScale">The speed scale</param>
        private void AddSparks(float x, float y, int count, bool warm, float speedScale)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = NextVisual() * (float) Math.PI * 2f;
                float speed = (58f + NextVisual() * 142f) * speedScale;
                _effects.Add(new VisualEffect
                {
                    Kind = VisualEffectKind.Spark,
                    X = x,
                    Y = y,
                    Vx = (float) Math.Cos(angle) * speed,
                    Vy = (float) Math.Sin(angle) * speed,
                    Size = 8f + NextVisual() * 8f,
                    Duration = 0.22f + NextVisual() * 0.24f,
                    Warm = warm
                });
            }
        }

        /// <summary>
        /// Updates the effects using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEffects(float deltaTime)
        {
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                VisualEffect effect = _effects[i];
                effect.Age += deltaTime;
                effect.X += effect.Vx * deltaTime;
                effect.Y += effect.Vy * deltaTime;
                effect.Rotation += effect.RotationSpeed * deltaTime;
                if (effect.Kind == VisualEffectKind.Debris)
                {
                    effect.Vy += 26f * deltaTime;
                }

                if (effect.Age >= effect.Duration)
                {
                    _effects.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Updates the trail using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateTrail(float deltaTime)
        {
            if (_game.Screen != AsteroidScreen.Playing || !_thrust)
            {
                _trailTimer = 0f;
                return;
            }

            _trailTimer -= deltaTime;
            while (_trailTimer <= 0f)
            {
                _trailTimer += 0.026f;
                float radians = _game.ShipRotation * (float) Math.PI / 180f;
                float forwardX = (float) Math.Cos(radians);
                float forwardY = (float) Math.Sin(radians);
                float spread = (NextVisual() - 0.5f) * 10f;
                float speed = 54f + NextVisual() * 48f;
                _effects.Add(new VisualEffect
                {
                    Kind = VisualEffectKind.Trail,
                    X = _game.ShipX - forwardX * 20f - forwardY * spread,
                    Y = _game.ShipY - forwardY * 20f + forwardX * spread,
                    Vx = -forwardX * speed + _game.ShipVx * 0.15f,
                    Vy = -forwardY * speed + _game.ShipVy * 0.15f,
                    Size = 9f + NextVisual() * 7f,
                    Duration = 0.32f + NextVisual() * 0.12f
                });
            }
        }

        /// <summary>
        /// Updates the thrust audio
        /// </summary>
        private void UpdateThrustAudio()
        {
            bool active = _game.Screen == AsteroidScreen.Playing && _thrust;
            if (active == _thrustLoopPlaying)
            {
                return;
            }

            _thrustLoopPlaying = active;
            try
            {
                if (active)
                {
                    _thrustLoop.Play();
                }
                else
                {
                    _thrustLoop.Stop();
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Updates the bullet trails using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateBulletTrails(float deltaTime)
        {
            if (_game.Screen != AsteroidScreen.Playing)
            {
                return;
            }

            _bulletTrailTimer -= deltaTime;
            if (_bulletTrailTimer > 0f)
            {
                return;
            }

            _bulletTrailTimer = 0.035f;
            for (int i = 0; i < _game.Bullets.Count; i++)
            {
                AsteroidBullet bullet = _game.Bullets[i];
                _effects.Add(new VisualEffect
                {
                    Kind = VisualEffectKind.Trail,
                    X = bullet.X,
                    Y = bullet.Y,
                    Vx = -bullet.Vx * 0.07f,
                    Vy = -bullet.Vy * 0.07f,
                    Size = 14f,
                    Duration = 0.14f,
                    Warm = false
                });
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

        /// <summary>Draws the space backdrop, sprites, effects, ship and menus.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            if (_nebula != null)
            {
                ui.BackgroundImage(_nebula, 0f, 0f, AsteroidGame.DesignWidth, AsteroidGame.DesignHeight);
            }
            else
            {
                ui.Rect(0f, 0f, AsteroidGame.DesignWidth, AsteroidGame.DesignHeight, new Color(4, 6, 16, 255));
            }

            Vector2F pointer = default;
            bool hasPointer = Context != null && Context.Pointer.HasData;
            if (hasPointer)
            {
                pointer = viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            }

            DrawStars(ui);
            DrawPlanet(ui, _game.Screen == AsteroidScreen.Menu);
            if (_game.Screen == AsteroidScreen.Menu)
            {
                DrawMenuAsteroids(ui);
                DrawMenuShip(ui);
                ui.Rect(0f, 0f, AsteroidGame.DesignWidth, AsteroidGame.DesignHeight, new Color(2, 6, 16, 85));
                ui.Text("ASTEROIDS", MenuCenterX, 44f, new Color(255, 228, 140, 255), 4f, UiTextAlign.Center);
                ui.Rect(360f, 68f, 150f, 3f, new Color(96, 204, 244, 180));
                ui.Rect(770f, 68f, 150f, 3f, new Color(96, 204, 244, 180));
                ui.Text("Rotate, thrust and blast the rocks", MenuCenterX, 276f,
                    new Color(190, 220, 246, 255), 1.35f, UiTextAlign.Center);
                DrawVolumeSlider(ui);
                DrawMenuPanel(ui, _game.MainMenu, MenuCenterX, MainMenuTopY, "MAIN MENU", hasPointer, pointer);
                UiWidgets.Panel(ui, 270f, 676f, 740f, 36f, Theme, false, false);
                ui.Text("A/D ROTATE  •  W THRUST  •  SPACE FIRE  •  ESC PAUSE", MenuCenterX, 686f,
                    Theme.MutedText, 1.05f, UiTextAlign.Center);
                if (_hitFlash > 0f)
                {
                    ui.Rect(0f, 0f, AsteroidGame.DesignWidth, AsteroidGame.DesignHeight,
                        WithAlpha(255, 255, 255, (byte) Math.Min(60f, _hitFlash * 430f)));
                }

                return;
            }

            DrawBullets(ui);
            DrawAsteroids(ui);
            DrawEffects(ui);
            DrawShip(ui);
            bool modal = _game.Screen == AsteroidScreen.Paused || _game.Screen == AsteroidScreen.GameOver;
            if (!modal)
            {
                DrawHud(ui);
            }

            if (_hitFlash > 0f)
            {
                ui.Rect(0f, 0f, AsteroidGame.DesignWidth, AsteroidGame.DesignHeight,
                    WithAlpha(255, 255, 255, (byte) Math.Min(84f, _hitFlash * 620f)));
            }

            if (_damageFlash > 0f)
            {
                ui.Rect(0f, 0f, AsteroidGame.DesignWidth, AsteroidGame.DesignHeight,
                    WithAlpha(255, 58, 72, (byte) Math.Min(120f, _damageFlash * 320f)));
            }

            if (_game.Screen == AsteroidScreen.Paused)
            {
                UiWidgets.ModalScrim(ui, AsteroidGame.DesignWidth, AsteroidGame.DesignHeight, 212,
                    new Color(4, 8, 20, 255));
                DrawMenuPanel(ui, _game.PauseMenu, MenuCenterX, PauseMenuTopY, "PAUSED", hasPointer, pointer);
                DrawModalStats(ui, 532f);
            }
            else if (_game.Screen == AsteroidScreen.GameOver)
            {
                UiWidgets.ModalScrim(ui, AsteroidGame.DesignWidth, AsteroidGame.DesignHeight, 216,
                    new Color(4, 8, 20, 255));
                DrawMenuPanel(ui, _game.GameOverMenu, MenuCenterX, GameOverMenuTopY, "GAME OVER",
                    hasPointer, pointer);
                DrawModalStats(ui, 572f);
            }
        }

        /// <summary>
        /// Draws the planet using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="menu">The menu</param>
        private void DrawPlanet(UiBatch ui, bool menu)
        {
            if (_planet == null)
            {
                return;
            }

            float size = menu ? 260f : 196f;
            float x = menu ? 944f : 1064f;
            float y = menu ? 304f : 474f;
            byte alpha = menu ? (byte) 235 : (byte) 138;
            ui.Image(_planet, x, y, size, size, WithAlpha(255, 255, 255, alpha));
        }

        /// <summary>
        /// Draws the stars using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawStars(UiBatch ui)
        {
            // Draw each star sprite in its own pass so the renderer batches all quads sharing a texture.
            for (int pass = 0; pass < 3; pass++)
            {
                Image sprite = pass == 0 ? _starBright : pass == 1 ? _starCross : _starSmall;
                if (sprite == null && pass < 2)
                {
                    continue;
                }

                for (int i = 0; i < 78; i++)
                {
                    int kind = i % 13 == 0 ? 0 : i % 5 == 0 ? 1 : 2;
                    if (kind != pass)
                    {
                        continue;
                    }

                    float x = (i * 173f + 29f) % 1260f + 10f;
                    float y = (i * 97f + 41f) % 700f + 10f;
                    float pulse = 0.5f + 0.5f * (float) Math.Sin(_visualTime * (0.9f + (i % 5) * 0.27f) + i * 1.71f);
                    byte alpha = (byte) Math.Max(45, Math.Min(255, (int) (70f + 155f * pulse)));
                    if (sprite != null)
                    {
                        float size = pass == 0 ? 19f + (i % 3) * 3f : pass == 1 ? 15f : 8f + (i % 4);
                        ui.Image(sprite, x - size * 0.5f, y - size * 0.5f, size, size,
                            WithAlpha(210 - pass * 10, 232 - pass * 4, 255, alpha));
                    }
                    else
                    {
                        float size = i % 7 == 0 ? 3f : 2f;
                        ui.Rect(x, y, size, size, WithAlpha(170, 190, 225, alpha));
                    }
                }
            }
        }

        /// <summary>
        /// Draws the menu asteroids using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMenuAsteroids(UiBatch ui)
        {
            DrawAsteroidSprite(ui, 0, 178f, 342f, 100f, _visualTime * 10f);
            DrawAsteroidSprite(ui, 1, 1046f, 196f, 78f, -_visualTime * 14f);
            DrawAsteroidSprite(ui, 2, 1088f, 520f, 116f, _visualTime * 8f);
            DrawAsteroidSprite(ui, 3, 208f, 540f, 68f, -_visualTime * 17f);
        }

        /// <summary>
        /// Draws the menu ship using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMenuShip(UiBatch ui)
        {
            float bob = (float) Math.Sin(_visualTime * 2.1f) * 5f;
            float heading = -90f + (float) Math.Sin(_visualTime * 1.4f) * 4f;
            const float centerX = 640f;
            float centerY = 162f + bob;
            const float size = 108f;
            DrawThruster(ui, centerX, centerY, heading, size);
            if (_shieldSprite != null)
            {
                float shieldSize = size * 1.34f;
                byte shieldAlpha = (byte) (65 + 35 * (0.5f + 0.5f * (float) Math.Sin(_visualTime * 3.2f)));
                ui.Image(_shieldSprite, centerX - shieldSize * 0.5f, centerY - shieldSize * 0.5f,
                    shieldSize, shieldSize, WithAlpha(155, 225, 255, shieldAlpha), _visualTime * 32f);
            }

            if (_ship != null)
            {
                ui.Image(_ship, centerX - size * 0.5f, centerY - size * 0.5f, size, size, null, heading + 90f);
            }
            else
            {
                ui.Rect(centerX - size * 0.28f, centerY - size * 0.34f, size * 0.56f, size * 0.68f,
                    new Color(110, 210, 255, 255));
            }
        }

        /// <summary>
        /// Draws the bullets using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBullets(UiBatch ui)
        {
            for (int i = 0; i < _game.Bullets.Count; i++)
            {
                AsteroidBullet bullet = _game.Bullets[i];
                if (_bulletSprite != null)
                {
                    float angle = (float) (Math.Atan2(bullet.Vy, bullet.Vx) * 180.0 / Math.PI) + 90f;
                    const float width = 18f;
                    const float height = 30f;
                    ui.Image(_bulletSprite, bullet.X - width * 0.5f, bullet.Y - height * 0.5f,
                        width, height, null, angle);
                }
                else
                {
                    ui.Rect(bullet.X - 3f, bullet.Y - 3f, 6f, 6f, new Color(255, 246, 170, 255));
                }
            }
        }

        /// <summary>
        /// Draws the asteroids using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawAsteroids(UiBatch ui)
        {
            for (int i = 0; i < _game.Asteroids.Count; i++)
            {
                AsteroidEntity asteroid = _game.Asteroids[i];
                DrawAsteroidSprite(ui, asteroid.Variant, asteroid.X, asteroid.Y, asteroid.Size, asteroid.Rotation);
            }
        }

        /// <summary>
        /// Draws the asteroid sprite using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="variant">The variant</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="rotation">The rotation</param>
        private void DrawAsteroidSprite(UiBatch ui, int variant, float x, float y, float size, float rotation)
        {
            Image texture = _asteroidTextures[Math.Abs(variant) % _asteroidTextures.Length];
            if (texture != null)
            {
                ui.Image(texture, x - size * 0.5f, y - size * 0.5f, size, size, null, rotation);
            }
            else
            {
                ui.Rect(x - size * 0.5f, y - size * 0.5f, size, size, new Color(170, 160, 140, 255));
            }
        }

        /// <summary>
        /// Draws the effects using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEffects(UiBatch ui)
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                VisualEffect effect = _effects[i];
                float t = Math.Max(0f, Math.Min(1f, effect.Age / Math.Max(0.001f, effect.Duration)));
                if (effect.Kind == VisualEffectKind.Explosion)
                {
                    int frame = Math.Min(_explosionFrames.Length - 1, (int) (t * _explosionFrames.Length));
                    Image image = _explosionFrames[frame];
                    if (image != null)
                    {
                        ui.Image(image, effect.X - effect.Size * 0.5f, effect.Y - effect.Size * 0.5f,
                            effect.Size, effect.Size);
                    }
                    else
                    {
                        byte fallbackAlpha = (byte) (255f * (1f - t));
                        float fallbackSize = effect.Size * (0.35f + t * 0.65f);
                        ui.Rect(effect.X - fallbackSize * 0.5f, effect.Y - fallbackSize * 0.5f,
                            fallbackSize, fallbackSize, WithAlpha(255, 150, 64, fallbackAlpha));
                    }

                    continue;
                }

                byte alpha = (byte) Math.Max(0, Math.Min(255, (int) (255f * (1f - t) * (1f - t))));
                if (alpha == 0)
                {
                    continue;
                }

                if (effect.Kind == VisualEffectKind.Ring)
                {
                    float radius = effect.Size * (0.22f + 0.78f * t);
                    Color ringColor = effect.Warm
                        ? WithAlpha(255, 196, 110, (byte) (alpha * 0.8f))
                        : WithAlpha(118, 220, 255, (byte) (alpha * 0.85f));
                    DrawRing(ui, effect.X, effect.Y, radius, ringColor, 3f * (1f - t * 0.5f));
                    continue;
                }

                if (effect.Kind == VisualEffectKind.Debris)
                {
                    Color debrisColor = WithAlpha(226, 180, 124, alpha);
                    float size = effect.Size * (1f - t * 0.35f);
                    float radians = effect.Rotation * (float) Math.PI / 180f;
                    float dx = (float) Math.Cos(radians) * size;
                    float dy = (float) Math.Sin(radians) * size;
                    ui.Line(effect.X - dx, effect.Y - dy, effect.X + dx, effect.Y + dy, 3f, debrisColor);
                    continue;
                }

                float sparkSize = effect.Kind == VisualEffectKind.Trail ? effect.Size * (1f - t * 0.55f) : effect.Size;
                Color tint = effect.Warm
                    ? WithAlpha(255, 192, 92, alpha)
                    : WithAlpha(110, 214, 255, alpha);
                if (_sparkSprite != null)
                {
                    ui.Image(_sparkSprite, effect.X - sparkSize * 0.5f, effect.Y - sparkSize * 0.5f,
                        sparkSize, sparkSize, tint);
                }
                else
                {
                    ui.Rect(effect.X - sparkSize * 0.5f, effect.Y - sparkSize * 0.5f, sparkSize, sparkSize, tint);
                }
            }
        }

        /// <summary>
        /// Draws the ring using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="radius">The radius</param>
        /// <param name="color">The color</param>
        /// <param name="thickness">The thickness</param>
        private static void DrawRing(UiBatch ui, float centerX, float centerY, float radius, Color color, float thickness)
        {
            const int segments = 28;
            float previousX = centerX + radius;
            float previousY = centerY;
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * (float) Math.PI * 2f / segments;
                float x = centerX + (float) Math.Cos(angle) * radius;
                float y = centerY + (float) Math.Sin(angle) * radius;
                ui.Line(previousX, previousY, x, y, thickness, color);
                previousX = x;
                previousY = y;
            }
        }

        /// <summary>
        /// Draws the ship using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawShip(UiBatch ui)
        {
            float heading = _game.ShipRotation;
            float rotation = heading + 90f;
            if (_thrust && _game.Screen == AsteroidScreen.Playing)
            {
                DrawThruster(ui, _game.ShipX, _game.ShipY, heading, ShipSpriteSize);
            }

            if (_ship != null)
            {
                ui.Image(_ship, _game.ShipX - ShipSpriteSize * 0.5f, _game.ShipY - ShipSpriteSize * 0.5f,
                    ShipSpriteSize, ShipSpriteSize, null, rotation);
            }
            else
            {
                ui.Rect(_game.ShipX - ShipSpriteSize * 0.28f, _game.ShipY - ShipSpriteSize * 0.34f,
                    ShipSpriteSize * 0.56f, ShipSpriteSize * 0.68f, new Color(110, 210, 255, 255));
            }

            if ((_game.InvulnerableSeconds > 0f || _shieldFlash > 0f) && _game.Screen == AsteroidScreen.Playing && _shieldSprite != null)
            {
                float shieldSize = ShipSpriteSize * (1.58f + _shieldFlash * 0.35f);
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_visualTime * 7f);
                byte alpha = (byte) Math.Min(255, 110 + 80 * pulse + _shieldFlash * 260f);
                ui.Image(_shieldSprite, _game.ShipX - shieldSize * 0.5f, _game.ShipY - shieldSize * 0.5f,
                    shieldSize, shieldSize, WithAlpha(176, 234, 255, alpha), _visualTime * 46f);
            }
        }

        /// <summary>
        /// Draws the thruster using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="headingDegrees">The heading degrees</param>
        /// <param name="shipSize">The ship size</param>
        private void DrawThruster(UiBatch ui, float centerX, float centerY, float headingDegrees, float shipSize)
        {
            Image frame = _thrustFrames[((int) (_visualTime * 18f)) & 1];
            if (frame == null)
            {
                return;
            }

            float flameHeight = shipSize * 0.72f;
            float flameWidth = flameHeight * 0.62f;
            float radians = headingDegrees * (float) Math.PI / 180f;
            float forwardX = (float) Math.Cos(radians);
            float forwardY = (float) Math.Sin(radians);
            float offset = shipSize * 0.30f + flameHeight * 0.5f;
            float flameCenterX = centerX - forwardX * offset;
            float flameCenterY = centerY - forwardY * offset;
            ui.Image(frame, flameCenterX - flameWidth * 0.5f, flameCenterY - flameHeight * 0.5f,
                flameWidth, flameHeight, null, headingDegrees + 90f);
        }

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHud(UiBatch ui)
        {
            UiWidgets.Panel(ui, 20f, 14f, 264f, 46f, Theme, false, false);
            if (_starCross != null)
            {
                ui.Image(_starCross, 32f, 26f, 22f, 22f, new Color(255, 220, 130, 255));
            }

            ui.Text("SCORE " + _game.Score, 62f, 28f, Theme.Text, 1.4f);
            UiWidgets.Panel(ui, 536f, 14f, 208f, 46f, Theme, false, false);
            ui.Text("WAVE " + _game.Wave, MenuCenterX, 28f, Theme.AccentSoft, 1.4f, UiTextAlign.Center);
            UiWidgets.Panel(ui, 1010f, 14f, 250f, 46f, Theme, false, false);
            ui.Text("LIVES", 1026f, 28f, new Color(255, 176, 176, 255), 1.35f);
            int lifeIcons = Math.Min(5, Math.Max(0, _game.Lives));
            for (int i = 0; i < 5; i++)
            {
                float iconX = 1114f + i * 26f;
                bool active = i < lifeIcons;
                if (_ship != null)
                {
                    ui.Image(_ship, iconX, 26f, 22f, 22f,
                        active ? new Color(255, 255, 255, 255) : new Color(92, 112, 140, 80), -90f);
                }
                else
                {
                    ui.Rect(iconX + 2f, 29f, 18f, 14f,
                        active ? new Color(255, 176, 176, 255) : new Color(72, 86, 108, 140));
                }
            }

            UiWidgets.Panel(ui, 270f, 668f, 740f, 38f, Theme, false, false);
            ui.Text("A/D ROTATE  •  W THRUST  •  SPACE FIRE  •  ESC PAUSE", MenuCenterX, 679f,
                Theme.MutedText, 1.12f, UiTextAlign.Center);
            if (_waveBanner > 0f && _game.Screen == AsteroidScreen.Playing)
            {
                byte alpha = (byte) Math.Max(0, Math.Min(255, (int) (255f * Math.Min(1f, _waveBanner / 0.35f))));
                ui.Rect(470f, 322f, 70f, 2f, WithAlpha(96, 204, 244, (byte) (alpha * 0.7f)));
                ui.Rect(740f, 322f, 70f, 2f, WithAlpha(96, 204, 244, (byte) (alpha * 0.7f)));
                ui.Text("WAVE " + _game.Wave, MenuCenterX, 304f, WithAlpha(188, 238, 255, alpha), 2.3f,
                    UiTextAlign.Center);
            }
        }
    }
}
