// --------------------------------------------------------------------------
//  File:SpaceDirector.cs
//  Alis: Planetary System Simulator - immediate-mode rendering and input
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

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

namespace Alis.Sample.Space.Simulator
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Planetary System Simulator.
    ///     Renders the interactive orrery, editable inspector, live telemetry, toolbar and help.
    /// </summary>
    public sealed class SpaceDirector : ImmediateModeGame
    {
        /// <summary>
        /// The row height
        /// </summary>
        private const float RowHeight = 23f;
        /// <summary>
        /// The inspector
        /// </summary>
        private const float InspectorX = 12f;
        /// <summary>
        /// The inspector
        /// </summary>
        private const float InspectorY = 76f;
        /// <summary>
        /// The inspector width
        /// </summary>
        private const float InspectorWidth = 294f;
        /// <summary>
        /// The inspector height
        /// </summary>
        private const float InspectorHeight = 592f;
        /// <summary>
        /// The info
        /// </summary>
        private const float InfoX = 974f;
        /// <summary>
        /// The info
        /// </summary>
        private const float InfoY = 76f;
        /// <summary>
        /// The info width
        /// </summary>
        private const float InfoWidth = 294f;
        /// <summary>
        /// The info height
        /// </summary>
        private const float InfoHeight = 592f;
        /// <summary>
        /// The toolbar
        /// </summary>
        private const float ToolbarX = 12f;
        /// <summary>
        /// The toolbar
        /// </summary>
        private const float ToolbarY = 674f;
        /// <summary>
        /// The toolbar width
        /// </summary>
        private const float ToolbarWidth = 1256f;
        /// <summary>
        /// The toolbar height
        /// </summary>
        private const float ToolbarHeight = 36f;
        /// <summary>
        /// The orrery center
        /// </summary>
        private const float OrreryCenterX = 640f;
        /// <summary>
        /// The orrery center
        /// </summary>
        private const float OrreryCenterY = 374f;
        /// <summary>
        /// The orrery radius
        /// </summary>
        private const float OrreryRadius = 278f;
        /// <summary>
        /// The menu orrery center
        /// </summary>
        private const float MenuOrreryCenterY = 238f;
        /// <summary>
        /// The menu orrery radius
        /// </summary>
        private const float MenuOrreryRadius = 108f;
        /// <summary>
        /// The menu top
        /// </summary>
        private const float MenuTopY = 430f;
        /// <summary>
        /// The pause top
        /// </summary>
        private const float PauseTopY = 300f;

        /// <summary>
        /// The space game
        /// </summary>
        private readonly SpaceGame _game = new SpaceGame();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The ambient
        /// </summary>
        private AudioSource _ambient;
        /// <summary>
        /// The music playing
        /// </summary>
        private bool _musicPlaying;
        /// <summary>
        /// The ambient playing
        /// </summary>
        private bool _ambientPlaying;
        /// <summary>
        /// The help open
        /// </summary>
        private bool _helpOpen;
        /// <summary>
        /// The frame counter
        /// </summary>
        private int _frameCounter;
        /// <summary>
        /// The auto shot frame
        /// </summary>
        private int _autoShotFrame;
        /// <summary>
        /// The auto shot path
        /// </summary>
        private string _autoShotPath;
        /// <summary>
        /// The time
        /// </summary>
        private float _time;
        /// <summary>
        /// The space particle
        /// </summary>
        private readonly List<SpaceParticle> _particles = new List<SpaceParticle>();
        /// <summary>
        /// The event flash
        /// </summary>
        private float _eventFlash;
        /// <summary>
        /// The color
        /// </summary>
        private Color _eventFlashColor = new Color(140, 220, 255, 255);
        /// <summary>
        /// The visual random
        /// </summary>
        private uint _visualRandom = 0x5A17C0DEu;
        /// <summary>
        /// The mouse
        /// </summary>
        private float _mouseX;
        /// <summary>
        /// The mouse
        /// </summary>
        private float _mouseY;
        /// <summary>
        /// The mouse valid
        /// </summary>
        private bool _mouseValid;
        /// <summary>
        /// The create instrument theme
        /// </summary>
        private static readonly UiWidgetTheme InstrumentTheme = CreateInstrumentTheme();

        /// <summary>
        /// Creates the instrument theme
        /// </summary>
        /// <returns>The ui widget theme</returns>
        private static UiWidgetTheme CreateInstrumentTheme()
        {
            return new UiWidgetTheme
            {
                Shape = UiWidgetShape.Sharp,
                PanelFill = new Color(8, 14, 30, 255),
                PanelRaised = new Color(18, 32, 60, 255),
                Border = new Color(66, 124, 178, 255),
                BorderBright = new Color(255, 214, 128, 255),
                Accent = new Color(122, 216, 255, 255),
                AccentSoft = new Color(255, 204, 122, 255),
                ButtonFill = new Color(18, 34, 62, 255),
                ButtonHover = new Color(28, 56, 96, 255),
                ButtonSelected = new Color(38, 88, 136, 255),
                ButtonDisabled = new Color(14, 22, 38, 255),
                Text = new Color(238, 246, 255, 255),
                MutedText = new Color(154, 184, 218, 255),
                SelectedText = new Color(255, 246, 210, 255),
                Track = new Color(6, 12, 26, 255),
                Positive = new Color(132, 240, 188, 255),
                Negative = new Color(255, 128, 124, 255)
            };
        }

        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color InkCyan = new Color(122, 216, 255, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color InkGold = new Color(255, 214, 128, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color InkDim = new Color(154, 184, 218, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color InkText = new Color(238, 246, 255, 255);

        /// <summary>
        /// The space particle class
        /// </summary>
        private sealed class SpaceParticle
        {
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
            /// Gets or sets the value of the color
            /// </summary>
            public Color Color { get; set; }
            /// <summary>
            /// Gets or sets the value of the ring
            /// </summary>
            public bool Ring { get; set; }
        }

        /// <summary>Gets the pure planetary simulation driven by this director.</summary>
        public SpaceGame Game => _game;

        /// <summary>Gets or sets whether the F1 help overlay is visible.</summary>
        public bool HelpOverlay
        {
            get => _helpOpen;
            set => _helpOpen = value;
        }

        /// <summary>Gets the logical design width.</summary>
        protected override float DesignWidth => SpaceGame.DesignWidth;

        /// <summary>Gets the logical design height.</summary>
        protected override float DesignHeight => SpaceGame.DesignHeight;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static SpaceDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Initializes the soundtrack, optional automation screen and persistent assets.</summary>
        protected override void OnGameStart()
        {
            _time = 0f;
            string screen = Environment.GetEnvironmentVariable("ALIS_SPACE_SCREEN");
            if (string.Equals(screen, "sim", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(screen, "simulator", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(screen, "game", StringComparison.OrdinalIgnoreCase))
            {
                _game.StartSimulation();
            }
            else if (string.Equals(screen, "paused", StringComparison.OrdinalIgnoreCase))
            {
                _game.StartSimulation();
                _game.Pause();
            }
            else if (string.Equals(screen, "help", StringComparison.OrdinalIgnoreCase))
            {
                _helpOpen = true;
            }

            _autoShotPath = Environment.GetEnvironmentVariable("ALIS_SPACE_SHOT");
            _autoShotFrame = 30;
            string shotFrame = Environment.GetEnvironmentVariable("ALIS_SPACE_SHOT_FRAME");
            if (!string.IsNullOrWhiteSpace(shotFrame) && int.TryParse(shotFrame, out int parsedFrame))
            {
                _autoShotFrame = Math.Max(1, parsedFrame);
            }

            _frameCounter = 0;
            try
            {
                _music = CreateAudioSource("soundtrack.wav", true, 32f);
                _music.Play();
                _musicPlaying = true;
            }
            catch (Exception)
            {
                _musicPlaying = false;
            }

            try
            {
                _ambient = CreateAudioSource("ambient_space.wav", true, 18f);
                _ambient.Play();
                _ambientPlaying = true;
            }
            catch (Exception)
            {
                _ambientPlaying = false;
            }
        }

        /// <summary>Advances input, events and the simulation for one frame.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            _frameCounter++;
            PointerState pointer = Context?.Pointer;
            if (pointer != null && pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(pointer.X, pointer.Y);
                _mouseX = logical.X;
                _mouseY = logical.Y;
                _mouseValid = true;
            }

            UpdateParticles(deltaTime);
            if (_eventFlash > 0f)
            {
                _eventFlash = Math.Max(0f, _eventFlash - deltaTime);
            }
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
                _game.ConsumeEvent();
                return;
            }

            HandlePointer();
            SpaceEvent ev = _game.ConsumeEvent();
            if (ev != SpaceEvent.None)
            {
                PlayEvent(ev);
            }

            _game.Update(deltaTime);
        }

        /// <summary>Handles simulator shortcuts, property editing and menus.</summary>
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

            if (_game.Screen == SpaceScreen.Menu)
            {
                NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                if (key == ConsoleKey.Escape)
                {
                    Context?.Exit();
                }

                return;
            }

            if (_game.Screen == SpaceScreen.Paused)
            {
                NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                if (key == ConsoleKey.Escape)
                {
                    _game.Resume();
                }

                return;
            }

            HandleSimulatorKey(key);
        }

        /// <summary>Stops soundtrack playback on exit.</summary>
        protected override void OnGameExit()
        {
            if (_musicPlaying)
            {
                try
                {
                    _music.Stop();
                }
                catch (Exception)
                {
                }

                _musicPlaying = false;
            }

            if (_ambientPlaying)
            {
                try
                {
                    _ambient.Stop();
                }
                catch (Exception)
                {
                }

                _ambientPlaying = false;
            }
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
            DrawGame(ui, UiViewport.Fit(1280, 720, SpaceGame.DesignWidth, SpaceGame.DesignHeight));
        }

        /// <summary>
        /// Handles the simulator key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleSimulatorKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape)
            {
                _game.Pause();
                return;
            }

            if (key == ConsoleKey.Spacebar)
            {
                _game.ToggleRunning();
                return;
            }

            if (key == ConsoleKey.Tab || key == ConsoleKey.PageDown)
            {
                _game.CycleSelection(1);
                return;
            }

            if (key == ConsoleKey.PageUp)
            {
                _game.CycleSelection(-1);
                return;
            }

            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _game.MoveSelectedRow(-1);
                return;
            }

            if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.MoveSelectedRow(1);
                return;
            }

            if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
            {
                _game.AdjustSelectedProperty(-1);
                return;
            }

            if (key == ConsoleKey.RightArrow || key == ConsoleKey.D)
            {
                _game.AdjustSelectedProperty(1);
                return;
            }

            if (key == ConsoleKey.N || key == ConsoleKey.Insert)
            {
                _game.AddPlanet();
                return;
            }

            if (key == ConsoleKey.Delete)
            {
                _game.RemoveSelectedPlanet();
                return;
            }

            if (key == ConsoleKey.F5)
            {
                _game.ResetSystem();
                return;
            }

            if (key == ConsoleKey.Home || key == ConsoleKey.D0)
            {
                _game.SelectSun();
                return;
            }

            if (key == ConsoleKey.E)
            {
                _game.SelectBodyByName("Earth");
                return;
            }

            if (key >= ConsoleKey.D1 && key <= ConsoleKey.D9)
            {
                int index = key - ConsoleKey.D1;
                _game.SelectPlanet(index);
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
            if (item == "Start Simulation")
            {
                _game.StartSimulation();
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
            else if (item == "Reset System")
            {
                _game.ResetSystem();
                _game.Resume();
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
            }
        }

        /// <summary>
        /// Activates the toolbar using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        private void ActivateToolbar(int action)
        {
            switch (action)
            {
                case 0:
                    _game.ToggleRunning();
                    break;
                case 1:
                    _game.ResetSystem();
                    break;
                case 2:
                    _game.AddPlanet();
                    break;
                case 3:
                    _game.RemoveSelectedPlanet();
                    break;
                case 4:
                    _game.SelectBodyByName("Earth");
                    break;
                case 5:
                    _helpOpen = true;
                    break;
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
            if (_game.Screen == SpaceScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, MenuTopY, ActivateMainMenu);
                return;
            }

            if (_game.Screen == SpaceScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, PauseTopY, ActivatePauseMenu);
                return;
            }

            if (_game.Screen != SpaceScreen.Simulator)
            {
                return;
            }

            for (int i = 0; i < 6; i++)
            {
                UiRect button = GetToolbarRect(i);
                if (Contains(button, point))
                {
                    ActivateToolbar(i);
                    return;
                }
            }

            SpaceInspectorRow selectedRow = _game.GetSelectedRow();
            UiRect footerControl = GetFooterControlRect();
            if (selectedRow != null && Contains(footerControl, point))
            {
                if (SpaceGame.IsToggleProperty(selectedRow.Id))
                {
                    _game.AdjustSelectedProperty(1);
                }
                else
                {
                    float fraction = (point.X - (InspectorX + 12f)) / (InspectorWidth - 24f);
                    _game.SetSelectedPropertyFraction(fraction);
                }

                return;
            }

            List<SpaceInspectorRow> rows = _game.GetInspectorRows();
            for (int i = 0; i < rows.Count; i++)
            {
                UiRect row = GetInspectorRowRect(i);
                if (!Contains(row, point))
                {
                    continue;
                }

                UiRect leftArrow = GetInspectorArrowRect(i, false);
                UiRect rightArrow = GetInspectorArrowRect(i, true);
                _game.SelectRow(i);
                if (Contains(leftArrow, point))
                {
                    _game.AdjustSelectedProperty(-1);
                }
                else if (Contains(rightArrow, point))
                {
                    _game.AdjustSelectedProperty(1);
                }

                return;
            }

            SpaceBody hit = HitTestBody(point);
            if (hit != null)
            {
                if (hit.IsStar)
                {
                    _game.SelectSun();
                }
                else
                {
                    _game.SelectBodyByName(hit.Name);
                }
            }
        }

        /// <summary>
        /// Hits the test body using the specified point
        /// </summary>
        /// <param name="point">The point</param>
        /// <returns>The best</returns>
        private SpaceBody HitTestBody(Vector2F point)
        {
            float maxExtent = GetMaxOrbitalExtentAu();
            Vector2F sunPosition = new Vector2F(OrreryCenterX, OrreryCenterY);
            float sunHit = Math.Max(18f, GetBodyDiameter(_game.Sun) * 0.45f);
            if (Distance(point, sunPosition) <= sunHit)
            {
                return _game.Sun;
            }

            SpaceBody best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _game.Planets.Count; i++)
            {
                SpaceBody planet = _game.Planets[i];
                Vector2F position = ProjectPosition(planet.CurrentXAu, planet.CurrentYAu, maxExtent,
                    OrreryCenterX, OrreryCenterY, OrreryRadius, 1f);
                float hitRadius = Math.Max(13f, GetBodyDiameter(planet) * 0.55f + 5f);
                float distance = Distance(point, position);
                if (distance <= hitRadius && distance < bestDistance)
                {
                    bestDistance = distance;
                    best = planet;
                }
            }

            return best;
        }

        /// <summary>
        /// Containses the rect
        /// </summary>
        /// <param name="rect">The rect</param>
        /// <param name="point">The point</param>
        /// <returns>The bool</returns>
        private static bool Contains(UiRect rect, Vector2F point)
        {
            return point.X >= rect.X && point.X <= rect.X + rect.Width &&
                   point.Y >= rect.Y && point.Y <= rect.Y + rect.Height;
        }

        /// <summary>
        /// Distances the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float Distance(Vector2F a, Vector2F b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return (float) Math.Sqrt(dx * dx + dy * dy);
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
            if (hit < 0)
            {
                return;
            }

            menu.Select(hit);
            activate();
        }

        /// <summary>
        /// Plays the event using the specified ev
        /// </summary>
        /// <param name="ev">The ev</param>
        private void PlayEvent(SpaceEvent ev)
        {
            Vector2F focus = GetSelectedBodyScreenPosition();
            switch (ev)
            {
                case SpaceEvent.Select:
                    PlaySound("sfx_select.wav", 26f);
                    _eventFlash = 0.16f;
                    _eventFlashColor = new Color(140, 218, 255, 255);
                    SpawnRing(focus.X, focus.Y, 58f, 0.32f, new Color(170, 228, 255, 255));
                    SpawnBurst(focus.X, focus.Y, 7, new Color(170, 228, 255, 255), 0.8f);
                    break;
                case SpaceEvent.Adjust:
                    PlaySound("sfx_adjust.wav", 22f);
                    _eventFlash = 0.1f;
                    _eventFlashColor = new Color(255, 224, 150, 255);
                    SpawnBurst(focus.X, focus.Y, 5, new Color(255, 226, 154, 255), 0.65f);
                    break;
                case SpaceEvent.Toggle:
                    PlaySound("sfx_toggle.wav", 24f);
                    _eventFlash = 0.12f;
                    _eventFlashColor = new Color(168, 240, 192, 255);
                    SpawnRing(focus.X, focus.Y, 46f, 0.26f, new Color(168, 240, 192, 255));
                    break;
                case SpaceEvent.Reset:
                    PlaySound("sfx_reset.wav", 32f);
                    _eventFlash = 0.28f;
                    _eventFlashColor = new Color(150, 220, 255, 255);
                    SpawnBurst(OrreryCenterX, OrreryCenterY, 26, new Color(170, 228, 255, 255), 1.45f);
                    SpawnRing(OrreryCenterX, OrreryCenterY, 250f, 0.6f, new Color(180, 232, 255, 255));
                    break;
                case SpaceEvent.AddPlanet:
                    PlaySound("sfx_add.wav", 32f);
                    _eventFlash = 0.22f;
                    _eventFlashColor = new Color(170, 240, 196, 255);
                    SpawnBurst(OrreryCenterX, OrreryCenterY, 18, new Color(170, 240, 196, 255), 1.2f);
                    SpawnRing(focus.X, focus.Y, 72f, 0.4f, new Color(184, 244, 206, 255));
                    break;
                case SpaceEvent.RemovePlanet:
                    PlaySound("sfx_remove.wav", 30f);
                    _eventFlash = 0.2f;
                    _eventFlashColor = new Color(255, 136, 124, 255);
                    SpawnBurst(focus.X, focus.Y, 14, new Color(255, 136, 124, 255), 1.05f);
                    SpawnRing(focus.X, focus.Y, 64f, 0.36f, new Color(255, 164, 142, 255));
                    break;
                case SpaceEvent.RunState:
                    PlaySound("sfx_run.wav", 26f);
                    _eventFlash = 0.12f;
                    _eventFlashColor = _game.IsRunning ? new Color(168, 240, 192, 255) : new Color(255, 196, 136, 255);
                    SpawnRing(OrreryCenterX, OrreryCenterY, 130f, 0.35f, _eventFlashColor);
                    break;
            }
        }

        /// <summary>
        /// Gets the selected body screen position
        /// </summary>
        /// <returns>The vector</returns>
        private Vector2F GetSelectedBodyScreenPosition()
        {
            if (_game.Screen == SpaceScreen.Menu)
            {
                return new Vector2F(OrreryCenterX, MenuOrreryCenterY);
            }

            SpaceBody body = _game.SelectedBody;
            if (body == null || body.IsStar)
            {
                return new Vector2F(OrreryCenterX, OrreryCenterY);
            }

            float maxExtent = GetMaxOrbitalExtentAu();
            float inner = Math.Min(26f, OrreryRadius * 0.25f);
            return ProjectPosition(body.CurrentXAu, body.CurrentYAu, maxExtent, OrreryCenterX, OrreryCenterY,
                OrreryRadius, inner);
        }

        /// <summary>
        /// Spawns the burst using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        private void SpawnBurst(float x, float y, int count, Color color, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = NextVisual() * (float) Math.PI * 2f;
                float speed = (42f + NextVisual() * 130f) * scale;
                _particles.Add(new SpaceParticle
                {
                    X = x + (NextVisual() - 0.5f) * 12f,
                    Y = y + (NextVisual() - 0.5f) * 12f,
                    Vx = (float) Math.Cos(angle) * speed,
                    Vy = (float) Math.Sin(angle) * speed,
                    Size = 3.5f + NextVisual() * 4.5f,
                    Duration = 0.3f + NextVisual() * 0.35f,
                    Color = color
                });
            }
        }

        /// <summary>
        /// Spawns the ring using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="duration">The duration</param>
        /// <param name="color">The color</param>
        private void SpawnRing(float x, float y, float size, float duration, Color color)
        {
            _particles.Add(new SpaceParticle
            {
                X = x,
                Y = y,
                Size = size,
                Duration = duration,
                Color = color,
                Ring = true
            });
        }

        /// <summary>
        /// Updates the particles using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateParticles(float deltaTime)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                SpaceParticle particle = _particles[i];
                particle.Age += deltaTime;
                particle.X += particle.Vx * deltaTime;
                particle.Y += particle.Vy * deltaTime;
                particle.Vx *= Math.Max(0f, 1f - deltaTime * 2.4f);
                particle.Vy *= Math.Max(0f, 1f - deltaTime * 2.4f);
                if (particle.Age >= particle.Duration)
                {
                    _particles.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Draws the event particles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEventParticles(UiBatch ui)
        {
            for (int i = 0; i < _particles.Count; i++)
            {
                SpaceParticle particle = _particles[i];
                float t = Math.Max(0f, Math.Min(1f, particle.Age / Math.Max(0.001f, particle.Duration)));
                int alpha = Math.Max(0, Math.Min(255, (int) (particle.Color.A * (1f - t) * (1f - t))));
                if (alpha == 0)
                {
                    continue;
                }

                Color color = new Color(particle.Color.R, particle.Color.G, particle.Color.B, alpha);
                if (particle.Ring)
                {
                    DrawCircleLine(ui, particle.X, particle.Y, particle.Size * (0.2f + 0.8f * t), 34, color, 2.2f);
                    continue;
                }

                float size = particle.Size * (1f - t * 0.4f);
                ui.Rect(particle.X - size * 0.5f, particle.Y - size * 0.5f, size, size, color);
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
        /// Gets the image using the specified resource
        /// </summary>
        /// <param name="resource">The resource</param>
        /// <returns>The loaded</returns>
        private Image GetImage(string resource)
        {
            if (string.IsNullOrEmpty(resource))
            {
                return null;
            }

            if (_images.TryGetValue(resource, out Image cached))
            {
                return cached;
            }

            Image loaded = TryLoadImage(resource);
            _images[resource] = loaded;
            return loaded;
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

            if (_game.Screen == SpaceScreen.Menu)
            {
                DrawMenuScreen(ui);
            }
            else if (_game.Screen == SpaceScreen.Paused)
            {
                DrawPauseScreen(ui);
            }
            else
            {
                DrawSimulatorScreen(ui);
            }

            DrawEventParticles(ui);
            if (_eventFlash > 0f)
            {
                ui.Rect(0f, 0f, SpaceGame.DesignWidth, SpaceGame.DesignHeight,
                    new Color(_eventFlashColor.R, _eventFlashColor.G, _eventFlashColor.B,
                        (int) Math.Min(46f, _eventFlash * 170f)));
            }
        }

        /// <summary>
        /// Draws the starfield using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawStarfield(UiBatch ui)
        {
            ui.Rect(0f, 0f, SpaceGame.DesignWidth, SpaceGame.DesignHeight, new Color(4, 8, 22, 255));
            for (int i = 0; i < 126; i++)
            {
                float x = (i * 173f + 17f) % 1264f + 8f;
                float y = (i * 109f + 53f) % 706f + 6f;
                float pulse = 0.55f + 0.45f * (float) Math.Sin(_time * (0.6f + (i % 5) * 0.17f) + i * 1.31f);
                int alpha = 70 + (int) (120f * pulse);
                float size = i % 11 == 0 ? 2.6f : (i % 4 == 0 ? 2f : 1.5f);
                ui.Rect(x, y, size, size, new Color(188, 214, 255, alpha));
            }

            // Soft nebula band.
            for (int i = 0; i < 24; i++)
            {
                float t = i / 23f;
                float x = 80f + t * 1080f;
                float y = 610f - t * 430f + (float) Math.Sin(i * 1.7f) * 18f;
                ui.Rect(x, y, 54f, 16f, new Color(40, 64, 124, 10));
            }
        }

        /// <summary>
        /// Inks the divider using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="color">The color</param>
        private static void InkDivider(UiBatch ui, float x, float y, float width, Color color)
        {
            ui.Line(x, y, x + width, y, 1f, color);
        }

        /// <summary>
        /// Hovers the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The bool</returns>
        private bool Hover(float x, float y, float width, float height)
        {
            return _mouseValid && _mouseX >= x && _mouseX <= x + width && _mouseY >= y && _mouseY <= y + height;
        }

        /// <summary>
        /// Draws the space menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="menu">The menu</param>
        /// <param name="centerX">The center</param>
        /// <param name="topY">The top</param>
        /// <param name="title">The title</param>
        private void DrawSpaceMenu(UiBatch ui, UiMenu menu, float centerX, float topY, string title)
        {
            const float width = 420f;
            float panelX = centerX - width * 0.5f;
            float panelHeight = menu.GetPanelHeight();
            UiWidgets.Panel(ui, panelX, topY, width, panelHeight, InstrumentTheme, false, true);
            ui.Line(panelX + 14f, topY + 8f, panelX + width - 14f, topY + 8f, 2f, InkCyan);
            float titleY = topY + (72f - BitmapFont.LineHeight * 0.86f) * 0.5f;
            ui.Text(title, centerX, titleY, InkGold, 0.86f, UiTextAlign.Center);
            ui.Line(panelX + 34f, topY + 64f, panelX + width - 34f, topY + 64f, 1f,
                new Color(96, 164, 214, 150));
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY);
                bool selected = i == menu.SelectedIndex;
                bool hovered = Hover(rect.X, rect.Y, rect.Width, rect.Height);
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, menu.Items[i], selected, hovered,
                    InstrumentTheme, 0.76f);
            }
        }

        /// <summary>
        /// Draws the simulator screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSimulatorScreen(UiBatch ui)
        {
            DrawStarfield(ui);
            DrawOrrery(ui, OrreryCenterX, OrreryCenterY, OrreryRadius, 1f, true, true);
            DrawTopBar(ui);
            DrawInspector(ui);
            DrawInfoPanel(ui);
            DrawToolbar(ui);
        }

        /// <summary>
        /// Draws the menu screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMenuScreen(UiBatch ui)
        {
            DrawStarfield(ui);
            DrawOrrery(ui, 640f, MenuOrreryCenterY, MenuOrreryRadius, 0.68f, false, false);

            Image logo = GetImage("app.bmp");
            if (logo != null)
            {
                ui.Image(logo, 88f, 34f, 64f, 64f);
            }

            ui.Text("PLANETARY SYSTEM SIMULATOR", 640f, 24f, InkCyan, 2.05f, UiTextAlign.Center);
            ui.Text("EARTH'S SOLAR SYSTEM - EDIT ORBITS, STAR MASS, MOONS, GRAVITY AND TIME",
                640f, 358f, new Color(198, 218, 242, 255), 0.78f, UiTextAlign.Center);
            InkDivider(ui, 380f, 388f, 520f, new Color(96, 164, 214, 140));
            DrawSpaceMenu(ui, _game.MainMenu, 640f, MenuTopY, "MAIN MENU");
            ui.Text("TAB SELECT BODY  |  UP/DOWN ROW  |  LEFT/RIGHT ADJUST  |  SPACE RUN/PAUSE  |  F1 GUIDE",
                640f, 682f, new Color(170, 196, 228, 255), 0.72f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the pause screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseScreen(UiBatch ui)
        {
            DrawStarfield(ui);
            UiWidgets.ModalScrim(ui, SpaceGame.DesignWidth, SpaceGame.DesignHeight, 150, new Color(4, 8, 22, 255));
            ui.Text("SIMULATION PAUSED", 640f, 92f, InkCyan, 1.8f, UiTextAlign.Center);

            string dayText = "DAY " + _game.SimulatedDays.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            string yearText = "YEAR " + _game.SimulatedYears.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            string selectedText = "SELECTED: " + _game.SelectedBody.Name;
            UiWidgets.Chip(ui, 373f, 144f, 150f, 30f, dayText, InstrumentTheme, InkCyan, 0.68f);
            UiWidgets.Chip(ui, 535f, 144f, 150f, 30f, yearText, InstrumentTheme, InkGold, 0.68f);
            UiWidgets.Chip(ui, 697f, 144f, 210f, 30f, selectedText, InstrumentTheme,
                _game.SelectedBody.IsStar ? InkGold : InkCyan, 0.68f);

            DrawSpaceMenu(ui, _game.PauseMenu, 640f, PauseTopY, "PAUSED");
            ui.Text("ESC RESUME   |   F1 GUIDE   |   F5 RESET SYSTEM", 640f, 682f,
                new Color(170, 196, 228, 255), 0.76f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the top bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTopBar(UiBatch ui)
        {
            UiWidgets.Panel(ui, 12f, 10f, 1256f, 54f, InstrumentTheme, false, false);
            ui.Text("SOLAR SYSTEM SIMULATOR", 24f, 17f, InkCyan, 1.0f);
            ui.Text("EARTH'S PLANETARY SYSTEM", 24f, 38f, InkDim, 0.7f);

            string dayText = "DAY " + _game.SimulatedDays.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            string yearText = "YEAR " + _game.SimulatedYears.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            ui.Text(dayText, 640f, 15f, InkText, 0.9f, UiTextAlign.Center);
            ui.Text(yearText, 640f, 36f, new Color(174, 206, 236, 255), 0.72f, UiTextAlign.Center);

            string speed = "TIME " + _game.TimeScaleDaysPerSecond.ToString("0.0",
                System.Globalization.CultureInfo.InvariantCulture) + " d/s";
            string state = _game.IsRunning ? "RUNNING" : "PAUSED";
            Color stateColor = _game.IsRunning ? InstrumentTheme.Positive : new Color(255, 190, 128, 255);
            UiWidgets.Chip(ui, 904f, 24f, 190f, 26f, state, InstrumentTheme, stateColor, 0.68f);
            UiWidgets.Chip(ui, 1102f, 24f, 150f, 26f, speed, InstrumentTheme, InkCyan, 0.68f);
        }

        /// <summary>
        /// Draws the inspector using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawInspector(UiBatch ui)
        {
            UiWidgets.Panel(ui, InspectorX, InspectorY, InspectorWidth, InspectorHeight, InstrumentTheme, false, false);
            SpaceBody selectedBody = _game.SelectedBody;
            ui.Text("INSPECTOR", InspectorX + 10f, InspectorY + 10f, InkCyan, 0.84f);
            string kind = selectedBody.IsStar ? "CENTRAL STAR" : "PLANET";
            UiWidgets.Chip(ui, InspectorX + InspectorWidth - 132f, InspectorY + 7f, 122f, 22f, kind,
                InstrumentTheme, selectedBody.IsStar ? InkGold : InkCyan, 0.65f);
            ui.Text(selectedBody.Name.ToUpperInvariant(), InspectorX + 10f, InspectorY + 35f,
                new Color(255, 246, 220, 255), 1.05f);
            InkDivider(ui, InspectorX + 8f, InspectorY + 64f, InspectorWidth - 16f, new Color(96, 164, 214, 140));

            List<SpaceInspectorRow> rows = _game.GetInspectorRows();
            for (int i = 0; i < rows.Count; i++)
            {
                float y = InspectorY + 80f + i * RowHeight;
                if (y + RowHeight > InspectorY + InspectorHeight - 4f)
                {
                    break;
                }

                UiRect rowRect = GetInspectorRowRect(i);
                bool selected = i == _game.SelectedRowIndex;
                bool hovered = Hover(rowRect.X, rowRect.Y, rowRect.Width, rowRect.Height);
                if (selected)
                {
                    UiWidgets.Panel(ui, rowRect.X, rowRect.Y, rowRect.Width, rowRect.Height - 1f,
                        InstrumentTheme, true, false);
                }
                else if (hovered)
                {
                    UiWidgets.Panel(ui, rowRect.X, rowRect.Y, rowRect.Width, rowRect.Height - 1f,
                        InstrumentTheme, false, false);
                }
                else
                {
                    ui.Rect(rowRect.X, rowRect.Y, rowRect.Width, rowRect.Height - 1f, new Color(10, 18, 36, 210));
                }

                SpaceInspectorRow row = rows[i];
                Color labelColor = row.IsGlobal ? new Color(174, 204, 232, 255) : InkText;
                Color valueColor = selected ? InkGold : new Color(146, 236, 236, 255);
                ui.Text(row.Label, rowRect.X + 6f, rowRect.Y + 6f, labelColor, 0.7f);
                ui.Text(row.Value, rowRect.X + rowRect.Width - 44f, rowRect.Y + 6f, valueColor, 0.7f,
                    UiTextAlign.Right);

                UiRect leftArrow = GetInspectorArrowRect(i, false);
                UiRect rightArrow = GetInspectorArrowRect(i, true);
                UiWidgets.Button(ui, leftArrow.X, leftArrow.Y, leftArrow.Width, leftArrow.Height, "<", false,
                    Hover(leftArrow.X, leftArrow.Y, leftArrow.Width, leftArrow.Height), InstrumentTheme, 0.65f);
                UiWidgets.Button(ui, rightArrow.X, rightArrow.Y, rightArrow.Width, rightArrow.Height, ">", false,
                    Hover(rightArrow.X, rightArrow.Y, rightArrow.Width, rightArrow.Height), InstrumentTheme, 0.65f);
            }

            SpaceInspectorRow selectedRow = _game.GetSelectedRow();
            if (selectedRow != null)
            {
                InkDivider(ui, InspectorX + 8f, 616f, InspectorWidth - 16f, new Color(96, 164, 214, 140));
                if (SpaceGame.IsToggleProperty(selectedRow.Id))
                {
                    bool on = _game.GetSelectedPropertyFraction() >= 0.5f;
                    UiWidgets.Toggle(ui, InspectorX + 12f, 620f, InspectorWidth - 24f, 30f,
                        selectedRow.Label, on, true, InstrumentTheme, 0.68f);
                }
                else
                {
                    UiWidgets.Slider(ui, InspectorX + 12f, 620f, InspectorWidth - 24f, selectedRow.Label,
                        _game.GetSelectedPropertyFraction(), selectedRow.Value, InstrumentTheme, true, 0.65f);
                }
            }
        }

        /// <summary>
        /// Draws the info panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawInfoPanel(UiBatch ui)
        {
            UiWidgets.Panel(ui, InfoX, InfoY, InfoWidth, InfoHeight, InstrumentTheme, false, false);
            SpaceBody selectedBody = _game.SelectedBody;
            ui.Text("SYSTEM DATA", InfoX + 10f, InfoY + 10f, InkCyan, 0.84f);
            string kind = selectedBody.IsStar ? "CENTRAL STAR" : "PLANET";
            UiWidgets.Chip(ui, InfoX + InfoWidth - 132f, InfoY + 7f, 122f, 22f, kind,
                InstrumentTheme, selectedBody.IsStar ? InkGold : InkCyan, 0.65f);
            ui.Text(selectedBody.Name.ToUpperInvariant(), InfoX + 10f, InfoY + 35f,
                new Color(255, 246, 220, 255), 1.05f);
            InkDivider(ui, InfoX + 8f, InfoY + 64f, InfoWidth - 16f, new Color(96, 164, 214, 140));

            List<SpaceInfoRow> rows = _game.GetInfoRows();
            for (int i = 0; i < rows.Count; i++)
            {
                float y = InfoY + 84f + i * 23f;
                if (y > InfoY + 486f)
                {
                    break;
                }

                if ((i & 1) == 1)
                {
                    ui.Rect(InfoX + 8f, y - 3f, InfoWidth - 16f, 19f, new Color(18, 34, 62, 120));
                }

                ui.Text(rows[i].Label, InfoX + 12f, y, new Color(160, 190, 224, 255), 0.7f);
                ui.Text(rows[i].Value, InfoX + InfoWidth - 12f, y, InkText, 0.7f, UiTextAlign.Right);
            }

            InkDivider(ui, InfoX + 8f, 574f, InfoWidth - 16f, new Color(96, 164, 214, 140));
            float distance = selectedBody.CurrentDistanceAu;
            float maxExtent = Math.Max(0.001f, GetMaxOrbitalExtentAu());
            float distanceFraction = selectedBody.IsStar ? 0f : Math.Max(0f, Math.Min(1f, distance / maxExtent));
            ui.Text("DISTANCE NOW", InfoX + 12f, 582f, new Color(160, 190, 224, 255), 0.66f);
            ui.Text(distance.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " AU",
                InfoX + InfoWidth - 12f, 582f, InkGold, 0.68f, UiTextAlign.Right);
            UiWidgets.ProgressBar(ui, InfoX + 12f, 602f, InfoWidth - 24f, 12f, distanceFraction,
                selectedBody.IsStar ? InkGold : InkCyan, InstrumentTheme, 4);

            InkDivider(ui, InfoX + 8f, 622f, InfoWidth - 16f, new Color(96, 164, 214, 90));
            ui.Text("KEPLER III: T^2 = a^3 / M", InfoX + 12f, 632f,
                new Color(244, 204, 116, 244), 0.66f);
        }

        /// <summary>
        /// Draws the toolbar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawToolbar(UiBatch ui)
        {
            UiWidgets.Panel(ui, ToolbarX, ToolbarY, ToolbarWidth, ToolbarHeight, InstrumentTheme, false, false);
            string[] labels =
            {
                _game.IsRunning ? "PAUSE" : "PLAY",
                "RESET",
                "ADD PLANET",
                "REMOVE",
                "EARTH",
                "HELP"
            };
            for (int i = 0; i < labels.Length; i++)
            {
                UiRect rect = GetToolbarRect(i);
                bool selected = i == 0 && _game.IsRunning;
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, labels[i], selected,
                    Hover(rect.X, rect.Y, rect.Width, rect.Height), InstrumentTheme, 0.7f);
            }

            ui.Text("TAB BODY  |  UP/DOWN ROW  |  LEFT/RIGHT ADJUST  |  SPACE RUN",
                1252f, 687f, new Color(170, 196, 228, 255), 0.68f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the help screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHelpScreen(UiBatch ui)
        {
            DrawStarfield(ui);
            UiWidgets.ModalScrim(ui, SpaceGame.DesignWidth, SpaceGame.DesignHeight, 120, new Color(4, 8, 22, 255));
            UiWidgets.Panel(ui, 50f, 30f, 1180f, 660f, InstrumentTheme, false, true);
            ui.Text("PLANETARY SYSTEM SIMULATOR - FIELD GUIDE", 640f, 44f,
                new Color(255, 224, 156, 255), 1.2f, UiTextAlign.Center);
            ui.Text("F1 / ESC CLOSE   |   EDIT EARTH'S NEIGHBORHOOD LIVE", 640f, 70f,
                new Color(190, 210, 236, 255), 0.68f, UiTextAlign.Center);
            InkDivider(ui, 82f, 96f, 1116f, new Color(255, 214, 128, 130));

            float leftX = 84f;
            ui.Text("CONTROLS", leftX, 108f, InkCyan, 0.84f);
            string[] controls =
            {
                "TAB / PAGE UP-DOWN    Select Sun and planets",
                "UP / DOWN or W / S    Select inspector row",
                "LEFT / RIGHT or A / D Adjust or toggle property",
                "SPACE                 Run / pause simulation",
                "N / INSERT            Add a new planet",
                "DELETE                Remove selected planet",
                "0 / 1-8 / E           Select Sun / planet / Earth",
                "F5                    Reset real Earth baseline",
                "ESC                   Pause or return to menu",
                "F1                    Toggle this guide",
                "MOUSE                 Click planets, rows, arrows, buttons"
            };
            for (int i = 0; i < controls.Length; i++)
            {
                ui.Text(controls[i], leftX, 132f + i * 19f, new Color(224, 234, 248, 248), 0.7f);
            }

            ui.Text("ORBITAL MECHANICS", leftX, 350f, new Color(255, 196, 128, 255), 0.84f);
            string[] equations =
            {
                "KEPLER III:  T^2 = a^3 / M  (years, AU, solar masses)",
                "KEPLER I:    ellipse with the Sun at one focus",
                "VIS-VIVA:    v = 29.78 sqrt(M (2/r - 1/a)) km/s",
                "EQ. TEMP:    255 K * L^0.25 / sqrt(distance in AU)",
                "GRAVITY:     mass / radius^2 in Earth g",
                "ESCAPE:      11.186 sqrt(mass / radius) km/s",
                "MOON:        orbit angle = days / period * 360 deg"
            };
            for (int i = 0; i < equations.Length; i++)
            {
                ui.Text(equations[i], leftX, 374f + i * 19f, new Color(196, 228, 242, 248), 0.7f);
            }

            ui.Text("THINGS TO TRY", leftX, 516f, new Color(170, 255, 196, 255), 0.84f);
            ui.Text("Double the Sun's mass to shrink every planet's year; inflate Earth's eccentricity to stretch the orbit.",
                leftX, 540f, new Color(224, 234, 248, 248), 0.66f);
            ui.Text("Toggle compressed orbits to compare schematic spacing with true linear distances.",
                leftX, 558f, new Color(224, 234, 248, 248), 0.66f);
            ui.Text("Add a planet beyond Neptune, then tune its radius, mass, tint and orbital speed.",
                leftX, 576f, new Color(224, 234, 248, 248), 0.66f);

            float rightX = 672f;
            ui.Text("LIVE SYSTEM", rightX, 108f, InkCyan, 0.84f);
            ui.Text("BODY       DIST(AU)   PERIOD(d)    ECC", rightX, 134f,
                new Color(160, 188, 220, 255), 0.66f);
            int row = 0;
            DrawSystemHelpRow(ui, rightX, 158f + row++ * 20f, _game.Sun, true);
            for (int i = 0; i < _game.Planets.Count; i++)
            {
                DrawSystemHelpRow(ui, rightX, 158f + row++ * 20f, _game.Planets[i], false);
            }

            ui.Text("The selected body is highlighted in the inspector; all derived readings update every edit.",
                rightX, 356f, new Color(190, 210, 234, 248), 0.66f);
            ui.Text("Earth baseline: 8 planets, 1.00 AU, e=0.017, 365.256 d, 1.00 g, 255 K.",
                rightX, 376f, new Color(190, 210, 234, 248), 0.66f);
            ui.Text("F1 OR ESC TO RETURN", 640f, 648f, new Color(255, 224, 156, 245), 0.8f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the system help row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="body">The body</param>
        /// <param name="isStar">The is star</param>
        private void DrawSystemHelpRow(UiBatch ui, float x, float y, SpaceBody body, bool isStar)
        {
            bool selected = ReferenceEquals(_game.SelectedBody, body);
            Color color = selected ? new Color(255, 232, 156, 255) : new Color(220, 232, 248, 244);
            string name = (selected ? "> " : "  ") + body.Name;
            if (name.Length > 10)
            {
                name = name.Substring(0, 10);
            }

            string distance = isStar
                ? "0.000"
                : body.SemiMajorAxisAu.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
            string period = isStar
                ? "-"
                : body.OrbitalPeriodDays.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            string eccentricity = isStar
                ? "-"
                : body.Eccentricity.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
            ui.Text(name, x, y, color, 0.7f);
            ui.Text(distance, x + 160f, y, color, 0.7f, UiTextAlign.Right);
            ui.Text(period, x + 300f, y, color, 0.7f, UiTextAlign.Right);
            ui.Text(eccentricity, x + 400f, y, color, 0.7f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the orrery using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="visualScale">The visual scale</param>
        /// <param name="drawLabels">The draw labels</param>
        /// <param name="showSelection">The show selection</param>
        private void DrawOrrery(UiBatch ui, float centerX, float centerY, float maxRadius, float visualScale,
            bool drawLabels, bool showSelection)
        {
            float maxExtent = GetMaxOrbitalExtentAu();
            float inner = Math.Min(26f * visualScale, maxRadius * 0.25f);

            if (_game.ShowOrbits || _game.ShowTrails)
            {
                for (int i = 0; i < _game.Planets.Count; i++)
                {
                    SpaceBody planet = _game.Planets[i];
                    Color accent = GetBodyAccentColor(planet);
                    bool selected = showSelection && ReferenceEquals(_game.SelectedBody, planet);
                    if (_game.ShowOrbits)
                    {
                        DrawOrbit(ui, planet, accent, selected, centerX, centerY, maxRadius, maxExtent, inner);
                    }

                    if (_game.ShowTrails && !planet.IsStar && planet.OrbitalPeriodDays > 0.0001f)
                    {
                        DrawTrail(ui, planet, accent, centerX, centerY, maxRadius, maxExtent, inner);
                    }
                }
            }

            SpaceBody earth = _game.Earth;
            if (earth != null && earth.ShowMoon && _game.ShowOrbits)
            {
                Vector2F earthPosition = ProjectPosition(earth.CurrentXAu, earth.CurrentYAu, maxExtent,
                    centerX, centerY, maxRadius, inner);
                float earthDiameter = GetBodyDiameter(earth, visualScale);
                float moonOrbit = GetMoonOrbitPixels(earth, earthDiameter);
                DrawCircleLine(ui, earthPosition.X, earthPosition.Y, moonOrbit, 28,
                    new Color(200, 210, 228, 70), 1f);
            }

            if (_game.ShowAsteroidBelt)
            {
                DrawAsteroidBelt(ui, centerX, centerY, maxRadius, maxExtent, inner, visualScale);
            }

            DrawSun(ui, centerX, centerY, visualScale, showSelection);
            for (int i = 0; i < _game.Planets.Count; i++)
            {
                DrawPlanet(ui, _game.Planets[i], centerX, centerY, maxRadius, maxExtent, inner, visualScale,
                    showSelection);
            }

            if (earth != null && earth.ShowMoon)
            {
                DrawMoon(ui, earth, centerX, centerY, maxRadius, maxExtent, inner, visualScale);
            }

            if (drawLabels && _game.ShowLabels)
            {
                DrawOrreryLabels(ui, centerX, centerY, maxRadius, maxExtent, inner, visualScale);
            }
        }

        /// <summary>
        /// The orrery marker
        /// </summary>
        private readonly struct OrreryMarker
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="OrreryMarker"/> class
            /// </summary>
            /// <param name="body">The body</param>
            /// <param name="position">The position</param>
            /// <param name="diameter">The diameter</param>
            /// <param name="isMoon">The is moon</param>
            public OrreryMarker(SpaceBody body, Vector2F position, float diameter, bool isMoon)
            {
                Body = body;
                Position = position;
                Diameter = diameter;
                IsMoon = isMoon;
            }

            /// <summary>
            /// Gets the value of the body
            /// </summary>
            public SpaceBody Body { get; }
            /// <summary>
            /// Gets the value of the position
            /// </summary>
            public Vector2F Position { get; }
            /// <summary>
            /// Gets the value of the diameter
            /// </summary>
            public float Diameter { get; }
            /// <summary>
            /// Gets the value of the is moon
            /// </summary>
            public bool IsMoon { get; }
        }

        /// <summary>
        /// Draws the orrery labels using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="maxExtent">The max extent</param>
        /// <param name="inner">The inner</param>
        /// <param name="visualScale">The visual scale</param>
        private void DrawOrreryLabels(UiBatch ui, float centerX, float centerY, float maxRadius, float maxExtent,
            float inner, float visualScale)
        {
            List<OrreryMarker> markers = new List<OrreryMarker>();
            markers.Add(new OrreryMarker(_game.Sun, new Vector2F(centerX, centerY),
                GetBodyDiameter(_game.Sun, visualScale), false));
            for (int i = 0; i < _game.Planets.Count; i++)
            {
                SpaceBody planet = _game.Planets[i];
                Vector2F position = ProjectPosition(planet.CurrentXAu, planet.CurrentYAu, maxExtent, centerX,
                    centerY, maxRadius, inner);
                markers.Add(new OrreryMarker(planet, position, GetBodyDiameter(planet, visualScale), false));
            }

            SpaceBody earth = _game.Earth;
            if (earth != null && earth.ShowMoon)
            {
                Vector2F earthPosition = ProjectPosition(earth.CurrentXAu, earth.CurrentYAu, maxExtent, centerX,
                    centerY, maxRadius, inner);
                float orbit = GetMoonOrbitPixels(earth, GetBodyDiameter(earth, visualScale));
                float angle = _game.MoonAngleDegrees * (float) Math.PI / 180f;
                Vector2F moonPosition = new Vector2F(earthPosition.X + (float) Math.Cos(angle) * orbit,
                    earthPosition.Y + (float) Math.Sin(angle) * orbit);
                markers.Add(new OrreryMarker(null, moonPosition, GetMoonDiameter(earth, visualScale), true));
            }

            markers.Sort((a, b) =>
            {
                int pa = ReferenceEquals(a.Body, _game.SelectedBody) ? 0 : a.Body != null && a.Body.IsStar ? 1 : a.IsMoon ? 3 : 2;
                int pb = ReferenceEquals(b.Body, _game.SelectedBody) ? 0 : b.Body != null && b.Body.IsStar ? 1 : b.IsMoon ? 3 : 2;
                return pa.CompareTo(pb);
            });

            List<UiRect> occupied = new List<UiRect>();
            for (int i = 0; i < markers.Count; i++)
            {
                OrreryMarker marker = markers[i];
                float half = marker.Diameter * 0.55f;
                occupied.Add(new UiRect(marker.Position.X - half, marker.Position.Y - half, half * 2f, half * 2f,
                    new Color(0, 0, 0, 0)));
            }

            for (int i = 0; i < markers.Count; i++)
            {
                OrreryMarker marker = markers[i];
                bool selected = ReferenceEquals(marker.Body, _game.SelectedBody);
                string text = marker.IsMoon ? "Moon" : marker.Body.Name;
                const float labelScale = 0.72f;
                float width = text.Length * 8f * labelScale + 4f;
                float height = 14f * labelScale + 2f;
                Color color = marker.IsMoon
                    ? new Color(200, 210, 226, 225)
                    : selected
                        ? new Color(255, 236, 176, 255)
                        : new Color(214, 230, 250, 242);

                float dx = marker.Position.X - centerX;
                float dy = marker.Position.Y - centerY;
                float length = (float) Math.Sqrt(dx * dx + dy * dy);
                if (length < 0.001f)
                {
                    dx = 0f;
                    dy = 1f;
                    length = 1f;
                }

                dx /= length;
                dy /= length;
                (float X, float Y)[] directions =
                {
                    (dx, dy), (1f, 0f), (-1f, 0f), (0f, -1f), (0f, 1f),
                    (dx * 0.7f + 0.3f, dy * 0.7f - 0.3f), (dx * 0.7f - 0.3f, dy * 0.7f - 0.3f),
                    (dx * 0.7f + 0.3f, dy * 0.7f + 0.3f), (dx * 0.7f - 0.3f, dy * 0.7f + 0.3f)
                };
                if (marker.Body != null && marker.Body.IsStar)
                {
                    directions = new[] { (0f, 1f), (1f, 0f), (-1f, 0f), (0f, -1f) };
                }
                else if (marker.IsMoon)
                {
                    directions = new[] { (0f, -1f), (0f, 1f), (1f, 0f), (-1f, 0f) };
                }

                bool placed = false;
                for (int d = 0; d < directions.Length; d++)
                {
                    float nx = directions[d].X;
                    float ny = directions[d].Y;
                    float directionLength = (float) Math.Sqrt(nx * nx + ny * ny);
                    if (directionLength < 0.001f)
                    {
                        continue;
                    }

                    nx /= directionLength;
                    ny /= directionLength;
                    float distance = marker.Diameter * 0.56f + 9f;
                    float anchorX = marker.Position.X + nx * distance;
                    float anchorY = marker.Position.Y + ny * distance - 5f;
                    UiTextAlign align = nx > 0.25f
                        ? UiTextAlign.Left
                        : nx < -0.25f
                            ? UiTextAlign.Right
                            : UiTextAlign.Center;
                    float left = align == UiTextAlign.Left ? anchorX : align == UiTextAlign.Right ? anchorX - width : anchorX - width * 0.5f;
                    if (left < centerX - maxRadius - 40f || left + width > centerX + maxRadius + 40f ||
                        anchorY < centerY - maxRadius - 18f || anchorY + height > centerY + maxRadius + 18f)
                    {
                        continue;
                    }

                    UiRect box = new UiRect(left, anchorY, width, height, new Color(0, 0, 0, 0));
                    if (OverlapsAny(box, occupied))
                    {
                        continue;
                    }

                    occupied.Add(box);
                    ui.Text(text, anchorX, anchorY, color, labelScale, align);
                    placed = true;
                    break;
                }

                if (!placed && selected)
                {
                    float fallbackX = marker.Position.X + dx * (marker.Diameter * 0.6f + 8f);
                    float fallbackY = marker.Position.Y + dy * (marker.Diameter * 0.6f + 8f) - 5f;
                    fallbackX = Math.Max(centerX - maxRadius - 20f, Math.Min(centerX + maxRadius + 20f, fallbackX));
                    fallbackY = Math.Max(centerY - maxRadius - 10f, Math.Min(centerY + maxRadius + 10f, fallbackY));
                    ui.Text(text, fallbackX, fallbackY, color, labelScale, UiTextAlign.Center);
                }
            }
        }

        /// <summary>
        /// Overlapses the any using the specified box
        /// </summary>
        /// <param name="box">The box</param>
        /// <param name="occupied">The occupied</param>
        /// <returns>The bool</returns>
        private static bool OverlapsAny(UiRect box, List<UiRect> occupied)
        {
            for (int i = 0; i < occupied.Count; i++)
            {
                UiRect other = occupied[i];
                if (box.X < other.X + other.Width + 2f && other.X < box.X + box.Width + 2f &&
                    box.Y < other.Y + other.Height + 1f && other.Y < box.Y + box.Height + 1f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Draws the orbit using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="planet">The planet</param>
        /// <param name="accent">The accent</param>
        /// <param name="selected">The selected</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="maxExtent">The max extent</param>
        /// <param name="inner">The inner</param>
        private void DrawOrbit(UiBatch ui, SpaceBody planet, Color accent, bool selected, float centerX,
            float centerY, float maxRadius, float maxExtent, float inner)
        {
            int segments = 88;
            double e = Math.Max(0.0, Math.Min(0.85, planet.Eccentricity));
            double a = Math.Max(0.01, planet.SemiMajorAxisAu);
            double rotation = planet.OrbitRotationDegrees * Math.PI / 180.0;
            Vector2F previous = default;
            bool hasPrevious = false;
            for (int i = 0; i <= segments; i++)
            {
                double anomaly = i * Math.PI * 2.0 / segments;
                double radius = a * (1.0 - e * e) / (1.0 + e * Math.Cos(anomaly));
                float xAu = (float) (radius * Math.Cos(rotation + anomaly));
                float yAu = (float) (radius * Math.Sin(rotation + anomaly));
                Vector2F point = ProjectPosition(xAu, yAu, maxExtent, centerX, centerY, maxRadius, inner);
                if (hasPrevious)
                {
                    int alpha = selected ? 195 : 78;
                    ui.Line(previous.X, previous.Y, point.X, point.Y, selected ? 1.7f : 1f,
                        new Color(accent.R, accent.G, accent.B, alpha));
                }

                previous = point;
                hasPrevious = true;
            }
        }

        /// <summary>
        /// Draws the trail using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="planet">The planet</param>
        /// <param name="accent">The accent</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="maxExtent">The max extent</param>
        /// <param name="inner">The inner</param>
        private void DrawTrail(UiBatch ui, SpaceBody planet, Color accent, float centerX, float centerY,
            float maxRadius, float maxExtent, float inner)
        {
            int points = 11;
            double stepDays = planet.OrbitalPeriodDays * 0.012;
            Vector2F previous = default;
            bool hasPrevious = false;
            for (int i = 0; i <= points; i++)
            {
                double days = _game.SimulatedDays - i * stepDays;
                var orbit = SpaceGame.ComputeOrbitalPosition(planet, days, _game.StarMassSolar);
                Vector2F point = ProjectPosition(orbit.XAu, orbit.YAu, maxExtent, centerX, centerY, maxRadius, inner);
                if (hasPrevious)
                {
                    int alpha = Math.Max(10, 110 - i * 9);
                    ui.Line(previous.X, previous.Y, point.X, point.Y, 2.2f,
                        new Color(accent.R, accent.G, accent.B, alpha));
                }

                previous = point;
                hasPrevious = true;
            }
        }

        /// <summary>
        /// Draws the asteroid belt using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="maxExtent">The max extent</param>
        /// <param name="inner">The inner</param>
        /// <param name="visualScale">The visual scale</param>
        private void DrawAsteroidBelt(UiBatch ui, float centerX, float centerY, float maxRadius,
            float maxExtent, float inner, float visualScale)
        {
            Image asteroid = GetImage("space_asteroid.bmp");
            int count = 58;
            float slowAngle = (float) (_game.SimulatedDays * 0.0015);
            for (int i = 0; i < count; i++)
            {
                float fraction = (i % 19) / 19f;
                float au = 2.12f + fraction * 1.18f;
                float angle = i * 2.399963f + slowAngle * (0.6f + (i % 3) * 0.15f);
                float rPx = MapOrbitRadius(au, maxExtent, maxRadius, inner);
                float x = centerX + (float) Math.Cos(angle) * rPx;
                float y = centerY + (float) Math.Sin(angle) * rPx;
                float size = (4.5f + (i % 5) * 1.3f) * visualScale;
                if (asteroid != null)
                {
                    ui.ImageRegion(asteroid, x - size * 0.5f, y - size * 0.5f, size, size, 0f, 0f,
                        asteroid.Width, asteroid.Height, new Color(200, 204, 216, 175), i * 31f);
                }
                else
                {
                    ui.Rect(x - size * 0.5f, y - size * 0.5f, size, size, new Color(154, 148, 138, 150));
                }
            }
        }

        /// <summary>
        /// Draws the sun using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="visualScale">The visual scale</param>
        /// <param name="showSelection">The show selection</param>
        private void DrawSun(UiBatch ui, float centerX, float centerY, float visualScale, bool showSelection)
        {
            SpaceBody sun = _game.Sun;
            float size = GetBodyDiameter(sun, visualScale);
            Image sprite = GetImage(sun.SpriteResource);
            if (sprite != null)
            {
                ui.Image(sprite, centerX - size * 0.5f, centerY - size * 0.5f, size, size);
            }
            else
            {
                ui.Rect(centerX - size * 0.25f, centerY - size * 0.25f, size * 0.5f, size * 0.5f,
                    new Color(255, 196, 72, 255));
            }

            if (showSelection && ReferenceEquals(_game.SelectedBody, sun))
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 6f);
                DrawSelectionBracket(ui, centerX, centerY, size * (0.45f + pulse * 0.06f),
                    new Color(255, 224, 150, 180 + (int) (60f * pulse)));
            }
        }

        /// <summary>
        /// Draws the planet using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="planet">The planet</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="maxExtent">The max extent</param>
        /// <param name="inner">The inner</param>
        /// <param name="visualScale">The visual scale</param>
        /// <param name="showSelection">The show selection</param>
        private void DrawPlanet(UiBatch ui, SpaceBody planet, float centerX, float centerY, float maxRadius,
            float maxExtent, float inner, float visualScale, bool showSelection)
        {
            Vector2F position = ProjectPosition(planet.CurrentXAu, planet.CurrentYAu, maxExtent, centerX, centerY,
                maxRadius, inner);
            float diameter = GetBodyDiameter(planet, visualScale);
            Image sprite = GetImage(planet.SpriteResource);
            Color tint = SpaceTints.Get(planet.TintIndex);
            if (sprite != null)
            {
                ui.Image(sprite, position.X - diameter * 0.5f, position.Y - diameter * 0.5f, diameter, diameter,
                    tint);
            }
            else
            {
                Color fallback = GetBodyAccentColor(planet);
                ui.Rect(position.X - diameter * 0.35f, position.Y - diameter * 0.35f, diameter * 0.7f,
                    diameter * 0.7f, new Color((int) fallback.R, (int) fallback.G, (int) fallback.B, 255));
            }

            if (showSelection && ReferenceEquals(_game.SelectedBody, planet))
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 6f);
                DrawSelectionBracket(ui, position.X, position.Y, diameter * 0.5f + 4f + pulse * 3f,
                    new Color(255, 224, 150, 182 + (int) (58f * pulse)));
            }
        }

        /// <summary>
        /// Draws the moon using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="earth">The earth</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="maxExtent">The max extent</param>
        /// <param name="inner">The inner</param>
        /// <param name="visualScale">The visual scale</param>
        private void DrawMoon(UiBatch ui, SpaceBody earth, float centerX, float centerY, float maxRadius,
            float maxExtent, float inner, float visualScale)
        {
            Vector2F earthPosition = ProjectPosition(earth.CurrentXAu, earth.CurrentYAu, maxExtent, centerX, centerY,
                maxRadius, inner);
            float earthDiameter = GetBodyDiameter(earth, visualScale);
            float orbit = GetMoonOrbitPixels(earth, earthDiameter);
            float angle = _game.MoonAngleDegrees * (float) Math.PI / 180f;
            float x = earthPosition.X + (float) Math.Cos(angle) * orbit;
            float y = earthPosition.Y + (float) Math.Sin(angle) * orbit;
            float size = GetMoonDiameter(earth, visualScale);
            Image moon = GetImage("moon.bmp");
            if (moon != null)
            {
                ui.Image(moon, x - size * 0.5f, y - size * 0.5f, size, size);
            }
            else
            {
                ui.Rect(x - size * 0.4f, y - size * 0.4f, size * 0.8f, size * 0.8f,
                    new Color(190, 194, 202, 255));
            }


        }

        /// <summary>
        /// Draws the selection bracket using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="halfSize">The half size</param>
        /// <param name="color">The color</param>
        private static void DrawSelectionBracket(UiBatch ui, float centerX, float centerY, float halfSize,
            Color color)
        {
            float size = halfSize * 2f;
            float x = centerX - halfSize;
            float y = centerY - halfSize;
            float corner = Math.Min(7f, halfSize * 0.55f);
            float thickness = 1.7f;
            ui.Line(x, y, x + corner, y, thickness, color);
            ui.Line(x, y, x, y + corner, thickness, color);
            ui.Line(x + size, y, x + size - corner, y, thickness, color);
            ui.Line(x + size, y, x + size, y + corner, thickness, color);
            ui.Line(x, y + size, x + corner, y + size, thickness, color);
            ui.Line(x, y + size, x, y + size - corner, thickness, color);
            ui.Line(x + size, y + size, x + size - corner, y + size, thickness, color);
            ui.Line(x + size, y + size, x + size, y + size - corner, thickness, color);
        }

        /// <summary>
        /// Draws the circle line using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="radius">The radius</param>
        /// <param name="segments">The segments</param>
        /// <param name="color">The color</param>
        /// <param name="thickness">The thickness</param>
        private static void DrawCircleLine(UiBatch ui, float centerX, float centerY, float radius, int segments,
            Color color, float thickness)
        {
            Vector2F previous = default;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * (float) (Math.PI * 2.0 / segments);
                Vector2F point = new Vector2F(centerX + (float) Math.Cos(angle) * radius,
                    centerY + (float) Math.Sin(angle) * radius);
                if (i > 0)
                {
                    ui.Line(previous.X, previous.Y, point.X, point.Y, thickness, color);
                }

                previous = point;
            }
        }

        /// <summary>
        /// Gets the max orbital extent au
        /// </summary>
        /// <returns>The maximum</returns>
        private float GetMaxOrbitalExtentAu()
        {
            float maximum = 1f;
            for (int i = 0; i < _game.Planets.Count; i++)
            {
                SpaceBody planet = _game.Planets[i];
                maximum = Math.Max(maximum, planet.SemiMajorAxisAu * (1f + Math.Max(0f, planet.Eccentricity)));
            }

            return maximum;
        }

        /// <summary>
        /// Maps the orbit radius using the specified au
        /// </summary>
        /// <param name="au">The au</param>
        /// <param name="maxExtentAu">The max extent au</param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="inner">The inner</param>
        /// <returns>The float</returns>
        private float MapOrbitRadius(float au, float maxExtentAu, float maxRadius, float inner)
        {
            float safeExtent = Math.Max(0.0001f, maxExtentAu);
            float safeAu = Math.Max(0f, au);
            if (_game.CompressedScale)
            {
                float t = (float) Math.Sqrt(safeAu / safeExtent);
                return inner + t * (maxRadius - inner);
            }

            float linear = Math.Min(1f, safeAu / safeExtent);
            return inner * 0.65f + linear * (maxRadius - inner * 0.65f);
        }

        /// <summary>
        /// Projects the position using the specified x au
        /// </summary>
        /// <param name="xAu">The au</param>
        /// <param name="yAu">The au</param>
        /// <param name="maxExtentAu">The max extent au</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="maxRadius">The max radius</param>
        /// <param name="inner">The inner</param>
        /// <returns>The vector</returns>
        private Vector2F ProjectPosition(float xAu, float yAu, float maxExtentAu, float centerX, float centerY,
            float maxRadius, float inner)
        {
            float rAu = (float) Math.Sqrt(xAu * xAu + yAu * yAu);
            float angle = (float) Math.Atan2(yAu, xAu);
            float rPx = MapOrbitRadius(rAu, maxExtentAu, maxRadius, inner);
            return new Vector2F(centerX + (float) Math.Cos(angle) * rPx,
                centerY + (float) Math.Sin(angle) * rPx);
        }

        /// <summary>
        /// Gets the body diameter using the specified body
        /// </summary>
        /// <param name="body">The body</param>
        /// <param name="visualScale">The visual scale</param>
        /// <returns>The float</returns>
        private float GetBodyDiameter(SpaceBody body, float visualScale = 1f)
        {
            if (body == null)
            {
                return 0f;
            }

            if (body.IsStar)
            {
                float solarRadius = Math.Max(0.2f, Math.Min(3f, _game.StarRadiusSolar));
                return (48f + solarRadius * 34f) * visualScale;
            }

            float radiusEarths = Math.Max(0.05f, body.RadiusEarths);
            float diameter = 10f + (float) Math.Pow(radiusEarths, 0.35) * 10f;
            return diameter * visualScale;
        }

        /// <summary>
        /// Gets the moon orbit pixels using the specified earth
        /// </summary>
        /// <param name="earth">The earth</param>
        /// <param name="earthDiameter">The earth diameter</param>
        /// <returns>The float</returns>
        private static float GetMoonOrbitPixels(SpaceBody earth, float earthDiameter)
        {
            float ratio = Math.Max(0.01f, earth.MoonDistanceKm / 384400f);
            return earthDiameter * (0.85f + 0.85f * (float) Math.Sqrt(ratio));
        }

        /// <summary>
        /// Gets the moon diameter using the specified earth
        /// </summary>
        /// <param name="earth">The earth</param>
        /// <param name="visualScale">The visual scale</param>
        /// <returns>The float</returns>
        private static float GetMoonDiameter(SpaceBody earth, float visualScale)
        {
            float ratio = earth.RadiusEarths > 0.01f ? earth.MoonRadiusEarths / earth.RadiusEarths : 0.27f;
            float diameter = Math.Max(6f, GetPlanetDiameterFromEarthRadius(earth.RadiusEarths) *
                                           Math.Clamp(ratio, 0.12f, 0.8f));
            return diameter * visualScale;
        }

        /// <summary>
        /// Gets the planet diameter from earth radius using the specified radius earths
        /// </summary>
        /// <param name="radiusEarths">The radius earths</param>
        /// <returns>The float</returns>
        private static float GetPlanetDiameterFromEarthRadius(float radiusEarths)
        {
            float radius = Math.Max(0.05f, radiusEarths);
            return 10f + (float) Math.Pow(radius, 0.35) * 10f;
        }

        /// <summary>
        /// Gets the body accent color using the specified body
        /// </summary>
        /// <param name="body">The body</param>
        /// <returns>The color</returns>
        private static Color GetBodyAccentColor(SpaceBody body)
        {
            switch (body.Name)
            {
                case "Sun":
                    return new Color(255, 206, 110, 255);
                case "Mercury":
                    return new Color(176, 176, 188, 255);
                case "Venus":
                    return new Color(238, 198, 128, 255);
                case "Earth":
                    return new Color(96, 178, 255, 255);
                case "Mars":
                    return new Color(236, 122, 88, 255);
                case "Jupiter":
                    return new Color(232, 180, 120, 255);
                case "Saturn":
                    return new Color(232, 210, 158, 255);
                case "Uranus":
                    return new Color(132, 226, 232, 255);
                case "Neptune":
                    return new Color(102, 142, 255, 255);
                default:
                    return new Color(192, 164, 246, 255);
            }
        }

        /// <summary>
        /// Gets the toolbar rect using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The ui rect</returns>
        private static UiRect GetToolbarRect(int index)
        {
            float[] x = { 20f, 138f, 232f, 356f, 454f, 534f };
            float[] w = { 112f, 88f, 118f, 92f, 72f, 92f };
            return new UiRect(x[index], ToolbarY + 5f, w[index], 26f, new Color(0, 0, 0, 0));
        }

        /// <summary>
        /// Gets the inspector row rect using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The ui rect</returns>
        private static UiRect GetInspectorRowRect(int index)
        {
            return new UiRect(InspectorX + 8f, InspectorY + 80f + index * RowHeight, InspectorWidth - 16f,
                RowHeight, new Color(0, 0, 0, 0));
        }

        /// <summary>
        /// Gets the inspector arrow rect using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="right">The right</param>
        /// <returns>The ui rect</returns>
        private static UiRect GetInspectorArrowRect(int index, bool right)
        {
            UiRect row = GetInspectorRowRect(index);
            float x = right ? row.X + row.Width - 20f : row.X + row.Width - 40f;
            return new UiRect(x, row.Y + 2f, 16f, 18f, new Color(0, 0, 0, 0));
        }

        /// <summary>
        /// Gets the footer control rect
        /// </summary>
        /// <returns>The ui rect</returns>
        private UiRect GetFooterControlRect()
        {
            SpaceInspectorRow row = _game.GetSelectedRow();
            if (row != null && SpaceGame.IsToggleProperty(row.Id))
            {
                return new UiRect(InspectorX + 12f, 620f, InspectorWidth - 24f, 30f, new Color(0, 0, 0, 0));
            }

            return new UiRect(InspectorX + 12f, 632f, InspectorWidth - 24f, 20f, new Color(0, 0, 0, 0));
        }
    }
}
