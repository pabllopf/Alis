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
        private const float RowHeight = 23f;
        private const float InspectorX = 12f;
        private const float InspectorY = 76f;
        private const float InspectorWidth = 294f;
        private const float InspectorHeight = 592f;
        private const float InfoX = 974f;
        private const float InfoY = 76f;
        private const float InfoWidth = 294f;
        private const float InfoHeight = 592f;
        private const float ToolbarX = 12f;
        private const float ToolbarY = 674f;
        private const float ToolbarWidth = 1256f;
        private const float ToolbarHeight = 36f;
        private const float OrreryCenterX = 640f;
        private const float OrreryCenterY = 374f;
        private const float OrreryRadius = 278f;
        private const float MenuOrreryCenterY = 238f;
        private const float MenuOrreryRadius = 108f;
        private const float MenuTopY = 430f;
        private const float PauseTopY = 300f;

        private readonly SpaceGame _game = new SpaceGame();
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private AudioSource _music;
        private AudioSource _ambient;
        private bool _musicPlaying;
        private bool _ambientPlaying;
        private bool _helpOpen;
        private int _frameCounter;
        private int _autoShotFrame;
        private string _autoShotPath;
        private float _time;
        private readonly List<SpaceParticle> _particles = new List<SpaceParticle>();
        private float _eventFlash;
        private Color _eventFlashColor = new Color(140, 220, 255, 255);
        private uint _visualRandom = 0x5A17C0DEu;

        private sealed class SpaceParticle
        {
            public float X { get; set; }
            public float Y { get; set; }
            public float Vx { get; set; }
            public float Vy { get; set; }
            public float Age { get; set; }
            public float Duration { get; set; }
            public float Size { get; set; }
            public Color Color { get; set; }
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
            SampleLocalization.Initialize(typeof(SpaceDirector).Assembly);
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

        private static bool Contains(UiRect rect, Vector2F point)
        {
            return point.X >= rect.X && point.X <= rect.X + rect.Width &&
                   point.Y >= rect.Y && point.Y <= rect.Y + rect.Height;
        }

        private static float Distance(Vector2F a, Vector2F b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return (float) Math.Sqrt(dx * dx + dy * dy);
        }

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

        private float NextVisual()
        {
            _visualRandom = _visualRandom * 1664525u + 1013904223u;
            return (_visualRandom >> 8 & 0x00FFFFFFu) / 16777216f;
        }

        private void ToggleFullscreen()
        {
            if (Context?.GraphicManager == null)
            {
                return;
            }

            Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
        }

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

        private void DrawSimulatorScreen(UiBatch ui)
        {
            DrawStarfield(ui);
            DrawOrrery(ui, OrreryCenterX, OrreryCenterY, OrreryRadius, 1f, true, true);
            DrawTopBar(ui);
            DrawInspector(ui);
            DrawInfoPanel(ui);
            DrawToolbar(ui);
        }

        private void DrawMenuScreen(UiBatch ui)
        {
            DrawStarfield(ui);
            DrawOrrery(ui, 640f, MenuOrreryCenterY, MenuOrreryRadius, 0.68f, false, false);

            Image logo = GetImage("app.bmp");
            if (logo != null)
            {
                ui.Image(logo, 88f, 34f, 64f, 64f);
            }

            ui.Text("PLANETARY SYSTEM SIMULATOR", 640f, 28f, new Color(150, 224, 255, 255), 2.45f,
                UiTextAlign.Center);
            ui.Text("EARTH'S SOLAR SYSTEM - EDIT ORBITS, STAR MASS, MOONS, GRAVITY AND TIME",
                640f, 362f, new Color(190, 212, 238, 255), 1.0f, UiTextAlign.Center);
            _game.MainMenu.Draw(ui, 640f, MenuTopY, "MAIN MENU");
            ui.Text("TAB SELECT BODY  |  UP/DOWN ROW  |  LEFT/RIGHT ADJUST  |  SPACE RUN/PAUSE  |  F1 GUIDE",
                640f, 682f, new Color(160, 188, 222, 255), 0.86f, UiTextAlign.Center);
        }

        private void DrawPauseScreen(UiBatch ui)
        {
            DrawStarfield(ui);
            ui.Text("SIMULATION PAUSED", 640f, 92f, new Color(150, 224, 255, 255), 2.2f, UiTextAlign.Center);
            ui.Text("Day " + _game.SimulatedDays.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) +
                    "  |  Year " +
                    _game.SimulatedYears.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) +
                    "  |  Selected: " + _game.SelectedBody.Name, 640f, 150f,
                new Color(198, 214, 238, 255), 1.0f, UiTextAlign.Center);
            _game.PauseMenu.Draw(ui, 640f, PauseTopY, "PAUSED");
            ui.Text("ESC RESUME   |   F1 GUIDE   |   F5 RESET SYSTEM", 640f, 682f,
                new Color(160, 188, 222, 255), 0.88f, UiTextAlign.Center);
        }

        private void DrawTopBar(UiBatch ui)
        {
            ui.Panel(12f, 10f, 1256f, 54f, new Color(8, 13, 24, 232), new Color(90, 172, 226, 190), 1.5f);
            ui.Text("SOLAR SYSTEM SIMULATOR", 24f, 19f, new Color(154, 226, 255, 255), 1.08f);
            ui.Text("EARTH'S PLANETARY SYSTEM", 24f, 40f, new Color(154, 176, 210, 255), 0.66f);

            string dayText = "DAY " + _game.SimulatedDays.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            string yearText = "YEAR " + _game.SimulatedYears.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            ui.Text(dayText, 640f, 18f, new Color(238, 244, 255, 255), 1.0f, UiTextAlign.Center);
            ui.Text(yearText, 640f, 39f, new Color(174, 206, 236, 255), 0.78f, UiTextAlign.Center);

            string speed = "TIME " + _game.TimeScaleDaysPerSecond.ToString("0.0",
                System.Globalization.CultureInfo.InvariantCulture) + " d/s";
            string state = _game.IsRunning ? "RUNNING" : "PAUSED";
            Color stateColor = _game.IsRunning ? new Color(160, 244, 182, 255) : new Color(255, 190, 128, 255);
            ui.Text(speed, 1254f, 18f, new Color(216, 228, 248, 255), 0.88f, UiTextAlign.Right);
            ui.Text(state, 1254f, 38f, stateColor, 0.88f, UiTextAlign.Right);
        }

        private void DrawInspector(UiBatch ui)
        {
            ui.Panel(InspectorX, InspectorY, InspectorWidth, InspectorHeight, new Color(9, 14, 28, 236),
                new Color(92, 178, 232, 190), 1.5f);
            ui.Text("INSPECTOR", InspectorX + 10f, InspectorY + 10f, new Color(140, 224, 255, 255), 0.92f);
            ui.Text(_game.SelectedBody.Name.ToUpperInvariant(), InspectorX + 10f, InspectorY + 32f,
                new Color(248, 246, 230, 255), 1.15f);
            ui.Text(_game.SelectedBody.IsStar ? "CENTRAL STAR" : "PLANET", InspectorX + 10f, InspectorY + 53f,
                new Color(156, 180, 212, 255), 0.62f);
            ui.Line(InspectorX + 8f, InspectorY + 72f, InspectorX + InspectorWidth - 8f, InspectorY + 72f, 1f,
                new Color(96, 164, 214, 120));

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
                SpaceInspectorRow row = rows[i];
                if (selected)
                {
                    ui.Rect(rowRect.X, rowRect.Y, rowRect.Width, rowRect.Height - 1f,
                        new Color(44, 102, 156, 170));
                    ui.Outline(rowRect.X, rowRect.Y, rowRect.Width, rowRect.Height - 1f, 1f,
                        new Color(244, 202, 94, 220));
                }

                Color labelColor = row.IsGlobal
                    ? new Color(174, 204, 232, 255)
                    : new Color(232, 238, 250, 255);
                Color valueColor = selected
                    ? new Color(255, 238, 176, 255)
                    : new Color(158, 228, 232, 255);
                ui.Text(row.Label, rowRect.X + 4f, y + 5f, labelColor, 0.64f);
                ui.Text(row.Value, rowRect.X + rowRect.Width - 42f, y + 5f, valueColor, 0.64f,
                    UiTextAlign.Right);

                UiRect leftArrow = GetInspectorArrowRect(i, false);
                UiRect rightArrow = GetInspectorArrowRect(i, true);
                ui.Rect(leftArrow.X, leftArrow.Y, leftArrow.Width, leftArrow.Height,
                    new Color(18, 30, 54, 245));
                ui.Rect(rightArrow.X, rightArrow.Y, rightArrow.Width, rightArrow.Height,
                    new Color(18, 30, 54, 245));
                ui.Outline(leftArrow.X, leftArrow.Y, leftArrow.Width, leftArrow.Height, 1f,
                    new Color(104, 164, 212, 180));
                ui.Outline(rightArrow.X, rightArrow.Y, rightArrow.Width, rightArrow.Height, 1f,
                    new Color(104, 164, 212, 180));
                ui.Text("<", leftArrow.X + leftArrow.Width * 0.5f, leftArrow.Y + 3f,
                    new Color(230, 242, 255, 255), 0.68f, UiTextAlign.Center);
                ui.Text(">", rightArrow.X + rightArrow.Width * 0.5f, rightArrow.Y + 3f,
                    new Color(230, 242, 255, 255), 0.68f, UiTextAlign.Center);
            }
        }

        private void DrawInfoPanel(UiBatch ui)
        {
            ui.Panel(InfoX, InfoY, InfoWidth, InfoHeight, new Color(9, 14, 28, 236),
                new Color(92, 178, 232, 190), 1.5f);
            ui.Text("SYSTEM DATA", InfoX + 10f, InfoY + 10f, new Color(140, 224, 255, 255), 0.92f);
            ui.Text(_game.SelectedBody.Name.ToUpperInvariant(), InfoX + 10f, InfoY + 32f,
                new Color(248, 246, 230, 255), 1.15f);
            ui.Text(_game.SelectedBody.IsStar ? "CENTRAL STAR" : "PLANET", InfoX + 10f, InfoY + 53f,
                new Color(156, 180, 212, 255), 0.62f);
            ui.Line(InfoX + 8f, InfoY + 72f, InfoX + InfoWidth - 8f, InfoY + 72f, 1f,
                new Color(96, 164, 214, 120));

            List<SpaceInfoRow> rows = _game.GetInfoRows();
            for (int i = 0; i < rows.Count; i++)
            {
                float y = InfoY + 84f + i * 23f;
                if (y > InfoY + InfoHeight - 48f)
                {
                    break;
                }

                ui.Text(rows[i].Label, InfoX + 10f, y, new Color(160, 188, 220, 255), 0.66f);
                ui.Text(rows[i].Value, InfoX + InfoWidth - 10f, y, new Color(236, 244, 255, 255), 0.66f,
                    UiTextAlign.Right);
            }

            ui.Line(InfoX + 8f, InfoY + InfoHeight - 40f, InfoX + InfoWidth - 8f, InfoY + InfoHeight - 40f, 1f,
                new Color(96, 164, 214, 100));
            ui.Text("KEPLER III: T^2 = a^3 / M", InfoX + 10f, InfoY + InfoHeight - 28f,
                new Color(244, 204, 116, 235), 0.66f);
        }

        private void DrawToolbar(UiBatch ui)
        {
            ui.Panel(ToolbarX, ToolbarY, ToolbarWidth, ToolbarHeight, new Color(8, 13, 24, 236),
                new Color(92, 178, 232, 170), 1.5f);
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
                Color fill = i == 0
                    ? (_game.IsRunning ? new Color(42, 104, 84, 230) : new Color(124, 86, 36, 230))
                    : new Color(24, 42, 74, 230);
                ui.Panel(rect.X, rect.Y, rect.Width, rect.Height, fill, new Color(106, 170, 218, 190), 1f);
                ui.Text(labels[i], rect.X + rect.Width * 0.5f, rect.Y + 7f, new Color(238, 244, 255, 255),
                    0.68f, UiTextAlign.Center);
            }

            ui.Text("TAB BODY  |  UP/DOWN ROW  |  LEFT/RIGHT ADJUST  |  SPACE RUN",
                1252f, 686f, new Color(158, 184, 216, 255), 0.64f, UiTextAlign.Right);
        }

        private void DrawHelpScreen(UiBatch ui)
        {
            DrawStarfield(ui);
            ui.Panel(50f, 30f, 1180f, 660f, new Color(8, 12, 26, 242), new Color(255, 214, 128, 210), 2f);
            ui.Text("PLANETARY SYSTEM SIMULATOR - FIELD GUIDE", 640f, 46f,
                new Color(255, 224, 156, 255), 1.55f, UiTextAlign.Center);
            ui.Text("F1 / ESC CLOSE   |   EDIT EARTH'S NEIGHBORHOOD LIVE", 640f, 80f,
                new Color(188, 206, 232, 255), 0.82f, UiTextAlign.Center);
            ui.Line(82f, 104f, 1198f, 104f, 1f, new Color(255, 214, 128, 100));

            float leftX = 84f;
            ui.Text("CONTROLS", leftX, 118f, new Color(150, 226, 255, 255), 0.9f);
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
                ui.Text(controls[i], leftX, 144f + i * 20f, new Color(224, 232, 246, 244), 0.70f);
            }

            ui.Text("ORBITAL MECHANICS", leftX, 384f, new Color(255, 196, 128, 255), 0.9f);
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
                ui.Text(equations[i], leftX, 410f + i * 20f, new Color(196, 226, 238, 244), 0.68f);
            }

            ui.Text("THINGS TO TRY", leftX, 566f, new Color(170, 255, 190, 255), 0.9f);
            ui.Text("Double the Sun's mass to shrink every planet's year; inflate Earth's eccentricity to stretch the orbit.",
                leftX, 590f, new Color(222, 232, 246, 244), 0.68f);
            ui.Text("Toggle compressed orbits to compare schematic spacing with true linear distances.",
                leftX, 608f, new Color(222, 232, 246, 244), 0.68f);
            ui.Text("Add a planet beyond Neptune, then tune its radius, mass, tint and orbital speed.",
                leftX, 626f, new Color(222, 232, 246, 244), 0.68f);

            float rightX = 690f;
            ui.Text("LIVE SYSTEM", rightX, 118f, new Color(150, 226, 255, 255), 0.9f);
            ui.Text("BODY       DIST(AU)   PERIOD(d)    ECC", rightX, 144f,
                new Color(156, 184, 216, 255), 0.68f);
            int row = 0;
            DrawSystemHelpRow(ui, rightX, 166f + row++ * 21f, _game.Sun, true);
            for (int i = 0; i < _game.Planets.Count; i++)
            {
                DrawSystemHelpRow(ui, rightX, 166f + row++ * 21f, _game.Planets[i], false);
            }

            ui.Text("The selected body is highlighted in the inspector; all derived readings update every edit.",
                rightX, 484f, new Color(186, 206, 230, 244), 0.66f);
            ui.Text("Earth baseline: 8 planets, 1.00 AU, e=0.017, 365.256 d, 1.00 g, 255 K.",
                rightX, 504f, new Color(186, 206, 230, 244), 0.66f);
            ui.Text("F1 OR ESC TO RETURN", 640f, 654f, new Color(255, 224, 156, 235), 0.9f, UiTextAlign.Center);
        }

        private void DrawSystemHelpRow(UiBatch ui, float x, float y, SpaceBody body, bool isStar)
        {
            bool selected = ReferenceEquals(_game.SelectedBody, body);
            Color color = selected ? new Color(255, 232, 156, 255) : new Color(218, 228, 246, 240);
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
            ui.Text(name, x, y, color, 0.66f);
            ui.Text(distance, x + 150f, y, color, 0.66f, UiTextAlign.Right);
            ui.Text(period, x + 290f, y, color, 0.66f, UiTextAlign.Right);
            ui.Text(eccentricity, x + 390f, y, color, 0.66f, UiTextAlign.Right);
        }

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

        private readonly struct OrreryMarker
        {
            public OrreryMarker(SpaceBody body, Vector2F position, float diameter, bool isMoon)
            {
                Body = body;
                Position = position;
                Diameter = diameter;
                IsMoon = isMoon;
            }

            public SpaceBody Body { get; }
            public Vector2F Position { get; }
            public float Diameter { get; }
            public bool IsMoon { get; }
        }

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
                float width = text.Length * 4.4f;
                float height = 10f;
                Color color = marker.IsMoon
                    ? new Color(196, 204, 220, 215)
                    : selected
                        ? new Color(255, 236, 176, 255)
                        : new Color(206, 224, 246, 235);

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
                    UiRect box = new UiRect(left, anchorY, width, height, new Color(0, 0, 0, 0));
                    if (OverlapsAny(box, occupied))
                    {
                        continue;
                    }

                    occupied.Add(box);
                    ui.Text(text, anchorX, anchorY, color, 0.64f, align);
                    placed = true;
                    break;
                }

                if (!placed && selected)
                {
                    ui.Text(text, marker.Position.X + dx * (marker.Diameter * 0.6f + 8f),
                        marker.Position.Y + dy * (marker.Diameter * 0.6f + 8f) - 5f, color, 0.64f,
                        UiTextAlign.Center);
                }
            }
        }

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

        private Vector2F ProjectPosition(float xAu, float yAu, float maxExtentAu, float centerX, float centerY,
            float maxRadius, float inner)
        {
            float rAu = (float) Math.Sqrt(xAu * xAu + yAu * yAu);
            float angle = (float) Math.Atan2(yAu, xAu);
            float rPx = MapOrbitRadius(rAu, maxExtentAu, maxRadius, inner);
            return new Vector2F(centerX + (float) Math.Cos(angle) * rPx,
                centerY + (float) Math.Sin(angle) * rPx);
        }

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

        private static float GetMoonOrbitPixels(SpaceBody earth, float earthDiameter)
        {
            float ratio = Math.Max(0.01f, earth.MoonDistanceKm / 384400f);
            return earthDiameter * (0.85f + 0.85f * (float) Math.Sqrt(ratio));
        }

        private static float GetMoonDiameter(SpaceBody earth, float visualScale)
        {
            float ratio = earth.RadiusEarths > 0.01f ? earth.MoonRadiusEarths / earth.RadiusEarths : 0.27f;
            float diameter = Math.Max(6f, GetPlanetDiameterFromEarthRadius(earth.RadiusEarths) *
                                           Math.Clamp(ratio, 0.12f, 0.8f));
            return diameter * visualScale;
        }

        private static float GetPlanetDiameterFromEarthRadius(float radiusEarths)
        {
            float radius = Math.Max(0.05f, radiusEarths);
            return 10f + (float) Math.Pow(radius, 0.35) * 10f;
        }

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

        private static UiRect GetToolbarRect(int index)
        {
            float[] x = { 20f, 138f, 232f, 356f, 454f, 534f };
            float[] w = { 112f, 88f, 118f, 92f, 72f, 92f };
            return new UiRect(x[index], ToolbarY + 5f, w[index], 26f, new Color(0, 0, 0, 0));
        }

        private static UiRect GetInspectorRowRect(int index)
        {
            return new UiRect(InspectorX + 8f, InspectorY + 80f + index * RowHeight, InspectorWidth - 16f,
                RowHeight, new Color(0, 0, 0, 0));
        }

        private static UiRect GetInspectorArrowRect(int index, bool right)
        {
            UiRect row = GetInspectorRowRect(index);
            float x = right ? row.X + row.Width - 20f : row.X + row.Width - 38f;
            return new UiRect(x, row.Y + 3f, 14f, 17f, new Color(0, 0, 0, 0));
        }
    }
}
