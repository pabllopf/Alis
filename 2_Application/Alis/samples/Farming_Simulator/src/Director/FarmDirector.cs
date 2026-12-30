// --------------------------------------------------------------------------
//  File:FarmDirector.cs
//  Alis: FARMING SIMULATOR - ImmediateModeGame director: lifecycle, input, simulation driving, camera, audio, toasts and game actions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The farm particle class
    /// </summary>
    internal sealed class FarmParticle
    {
        /// <summary>
        /// The vy
        /// </summary>
        public float X, Y, VX, VY;
        /// <summary>
        /// The size
        /// </summary>
        public float Life, MaxLife, Size;
        /// <summary>
        /// The color
        /// </summary>
        public Color Color;
        /// <summary>
        /// The image
        /// </summary>
        public string Image = "Props/dot.bmp";
        /// <summary>
        /// The gravity
        /// </summary>
        public float Gravity;
    }

    /// <summary>
    /// The farm toast class
    /// </summary>
    internal sealed class FarmToast
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
        /// <summary>
        /// The color
        /// </summary>
        public Color Color;
        /// <summary>
        /// The life
        /// </summary>
        public float Life;
        /// <summary>
        /// The max life
        /// </summary>
        public float MaxLife;
    }

    /// <summary>
    /// The farm director class
    /// </summary>
    /// <seealso cref="ImmediateModeGame"/>
    public sealed partial class FarmDirector : ImmediateModeGame
    {
        /// <summary>
        /// The design
        /// </summary>
        public const float DesignW = 1280f;
        /// <summary>
        /// The design
        /// </summary>
        public const float DesignH = 720f;

        /// <summary>
        /// The config
        /// </summary>
        private readonly FarmConfiguration _config;
        /// <summary>
        /// The farm game
        /// </summary>
        private readonly FarmGame _game = new FarmGame();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The farm particle
        /// </summary>
        private readonly List<FarmParticle> _particles = new List<FarmParticle>();
        /// <summary>
        /// The farm toast
        /// </summary>
        private readonly List<FarmToast> _toasts = new List<FarmToast>();
        /// <summary>
        /// The console key
        /// </summary>
        private readonly HashSet<ConsoleKey> _keysDown = new HashSet<ConsoleKey>();
        /// <summary>
        /// The random
        /// </summary>
        private readonly Random _rng = new Random(20260417);

        /// <summary>
        /// The main menu
        /// </summary>
        private FarmScreen _screen = FarmScreen.MainMenu;
        /// <summary>
        /// The main menu
        /// </summary>
        private FarmScreen _settingsReturn = FarmScreen.MainMenu;
        /// <summary>
        /// The main menu
        /// </summary>
        private FarmScreen _loadReturn = FarmScreen.MainMenu;
        /// <summary>
        /// The career
        /// </summary>
        private FarmMode _selectedMode = FarmMode.Career;
        /// <summary>
        /// The challenge index
        /// </summary>
        private int _challengeIndex;
        /// <summary>
        /// The new farm name
        /// </summary>
        private string _newFarmName = "Oak Valley Farm";
        /// <summary>
        /// The new game name editing
        /// </summary>
        private bool _newGameNameEditing;

        /// <summary>
        /// The family ui state
        /// </summary>
        private FamilyUiState _ui = new FamilyUiState();

        /// <summary>
        /// The time
        /// </summary>
        private float _time;
        /// <summary>
        /// The screen fade
        /// </summary>
        private float _screenFade = 1f;
        /// <summary>
        /// The camera
        /// </summary>
        private float _cameraX, _cameraY;
        /// <summary>
        /// The camera zoom
        /// </summary>
        private float _cameraZoom = 30f;
        /// <summary>
        /// The follow vehicle
        /// </summary>
        private bool _followVehicle = true;
        /// <summary>
        /// The frame time smoothed
        /// </summary>
        private float _frameTimeSmoothed = 1f / 60f;
        /// <summary>
        /// The prev mouse
        /// </summary>
        private float _mouseX, _mouseY, _prevMouseX, _prevMouseY;
        /// <summary>
        /// The right down
        /// </summary>
        private bool _mouseValid, _leftPressed, _leftDown, _rightPressed, _rightDown;
        /// <summary>
        /// The world click
        /// </summary>
        private float _worldClickX, _worldClickY;
        /// <summary>
        /// The world click pending
        /// </summary>
        private bool _worldClickPending;
        /// <summary>
        /// The empty
        /// </summary>
        private string _bannerText = string.Empty;
        /// <summary>
        /// The color
        /// </summary>
        private Color _bannerColor = new Color(255, 214, 120, 255);
        /// <summary>
        /// The banner timer
        /// </summary>
        private float _bannerTimer;
        /// <summary>
        /// The rain timer
        /// </summary>
        private float _rainTimer;
        /// <summary>
        /// The engine sound timer
        /// </summary>
        private float _engineSoundTimer;
        /// <summary>
        /// The last fuel warning time
        /// </summary>
        private float _lastFuelWarningTime;
        /// <summary>
        /// The last day seen
        /// </summary>
        private int _lastDaySeen = -1;
        /// <summary>
        /// The result handled
        /// </summary>
        private bool _resultHandled;

        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The music ready
        /// </summary>
        private bool _musicReady;
        /// <summary>
        /// The empty
        /// </summary>
        private string _musicTrack = string.Empty;
        /// <summary>
        /// The last music volume
        /// </summary>
        private float _lastMusicVolume = -1f;
        /// <summary>
        /// The real game hours
        /// </summary>
        private float _realGameHours;

        /// <summary>
        /// Gets the value of the configuration
        /// </summary>
        public FarmConfiguration Configuration => _config;
        /// <summary>
        /// Gets the value of the game
        /// </summary>
        public FarmGame Game => _game;
        /// <summary>
        /// Gets the value of the screen
        /// </summary>
        public FarmScreen Screen => _screen;
        /// <summary>
        /// Gets the value of the world
        /// </summary>
        public FarmWorld World => _game.World;
        /// <summary>
        /// Gets the value of the design width
        /// </summary>
        protected override float DesignWidth => DesignW;
        /// <summary>
        /// Gets the value of the design height
        /// </summary>
        protected override float DesignHeight => DesignH;

        /// <summary>
        /// Initializes a new instance of the <see cref="FarmDirector"/> class
        /// </summary>
        public FarmDirector() : this(null) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="FarmDirector"/> class
        /// </summary>
        /// <param name="config">The config</param>
        public FarmDirector(FarmConfiguration config)
        {
            _config = config ?? new FarmConfiguration();
            _game.Settings = _config.Settings;
            _newFarmName = "Oak Valley Farm";
        }

        /// <summary>
        /// The family ui state class
        /// </summary>
        private sealed class FamilyUiState
        {
            /// <summary>
            /// The market tab
            /// </summary>
            public int MarketTab;
            /// <summary>
            /// The market selected product
            /// </summary>
            public int MarketSelectedProduct;
            /// <summary>
            /// The market page
            /// </summary>
            public int MarketPage;
            /// <summary>
            /// The vehicle shop tab
            /// </summary>
            public int VehicleShopTab;
            /// <summary>
            /// The vehicle shop page
            /// </summary>
            public int VehicleShopPage;
            /// <summary>
            /// The implement shop page
            /// </summary>
            public int ImplementShopPage;
            /// <summary>
            /// The contract selected
            /// </summary>
            public int ContractSelected;
            /// <summary>
            /// The contracts tab
            /// </summary>
            public int ContractsTab;
            /// <summary>
            /// The vehicle shop index
            /// </summary>
            public int VehicleShopIndex;
            /// <summary>
            /// The implement shop index
            /// </summary>
            public int ImplementShopIndex;
            /// <summary>
            /// The trade quantity
            /// </summary>
            public double TradeQuantity = 20;
            /// <summary>
            /// The build index
            /// </summary>
            public int BuildIndex;
            /// <summary>
            /// The animal buy index
            /// </summary>
            public int AnimalBuyIndex;
            /// <summary>
            /// The worker selected
            /// </summary>
            public int WorkerSelected;
            /// <summary>
            /// The market buyer index
            /// </summary>
            public int MarketBuyerIndex;
        }

        // ------------------------------------------------------------------
        //  Lifecycle, assets and audio
        // ------------------------------------------------------------------

        /// <summary>
        /// Ons the game start
        /// </summary>
        protected override void OnGameStart()
        {
            _config.Settings.Sanitize();
            _game.Settings = _config.Settings;
            FarmSaveSystem.SaveSettings(_config.Directory, _config.Settings, out _);
            UpdateMusicTrack();
        }

        /// <summary>
        /// Ons the game exit
        /// </summary>
        protected override void OnGameExit()
        {
            try { _config.SaveSettings(); } catch (Exception) { }
            try { if (_musicReady) _music.Stop(); } catch (Exception) { }
        }

        /// <summary>
        /// Gets the image using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The loaded</returns>
        private Image GetImage(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            if (_images.TryGetValue(name, out Image img)) return img;
            Image loaded = TryLoadImage(name);
            _images[name] = loaded;
            return loaded;
        }

        /// <summary>
        /// Sfxes the file
        /// </summary>
        /// <param name="file">The file</param>
        /// <param name="scale">The scale</param>
        private void Sfx(string file, float scale = 1f)
        {
            if (string.IsNullOrEmpty(file)) return;
            if (!_config.Settings.SfxEnabled || _config.Settings.SfxVolume <= 0) return;
            try { PlaySound(file, Math.Max(2f, Math.Min(100f, _config.Settings.SfxVolume * scale))); } catch (Exception) { }
        }

        /// <summary>
        /// Updates the music track
        /// </summary>
        private void UpdateMusicTrack()
        {
            string wanted = "Audio/music_menu.wav";
            if (_screen == FarmScreen.Game || _screen == FarmScreen.Management || _screen == FarmScreen.Market || _screen == FarmScreen.VehicleShop ||
                _screen == FarmScreen.AnimalsUI || _screen == FarmScreen.ProductionUI || _screen == FarmScreen.WorkersUI || _screen == FarmScreen.ContractsUI ||
                _screen == FarmScreen.BuildMode || _screen == FarmScreen.Statistics || _screen == FarmScreen.Map)
            {
                if (_game.World != null)
                {
                    Season s = _game.World.Time.Season;
                    if (s == Season.Winter) wanted = "Audio/music_winter.wav";
                    else if (_screen == FarmScreen.Market || _screen == FarmScreen.ContractsUI) wanted = "Audio/music_market.wav";
                    else wanted = "Audio/music_farm.wav";
                }
            }
            float target = _config.Settings.MusicEnabled && _config.Settings.MusicVolume > 0 ? Math.Min(100f, _config.Settings.MusicVolume) * 0.32f : 0f;
            try
            {
                if (wanted != _musicTrack)
                {
                    if (_musicReady) { _music.Stop(); _musicReady = false; }
                    _musicTrack = wanted; _lastMusicVolume = -1f;
                    if (target > 0.1f) { _music = CreateAudioSource(wanted, true, target); _music.Play(); _musicReady = true; _lastMusicVolume = target; }
                }
                else if (_musicReady && Math.Abs(target - _lastMusicVolume) > 0.3f)
                {
                    if (target <= 0.1f) { _music.Stop(); _musicReady = false; _lastMusicVolume = target; }
                    else { _music.Volume = target; _lastMusicVolume = target; }
                }
                else if (!_musicReady && target > 0.1f)
                {
                    _music = CreateAudioSource(wanted, true, target); _music.Play(); _musicReady = true; _lastMusicVolume = target;
                }
            }
            catch (Exception) { }
        }

        /// <summary>
        /// Shows the toast using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        /// <param name="life">The life</param>
        private void ShowToast(string text, Color color, float life = 3.4f)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (_toasts.Count > 0 && _toasts[_toasts.Count - 1].Text == text && _toasts[_toasts.Count - 1].Life > life * 0.5f) return;
            _toasts.Add(new FarmToast { Text = text, Color = color, Life = life, MaxLife = life });
            while (_toasts.Count > 7) _toasts.RemoveAt(0);
        }

        /// <summary>
        /// Shows the banner using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        /// <param name="seconds">The seconds</param>
        private void ShowBanner(string text, Color color, float seconds = 2.4f)
        {
            _bannerText = text ?? string.Empty; _bannerColor = color; _bannerTimer = seconds;
        }

        /// <summary>
        /// Spawns the particle using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="vx">The vx</param>
        /// <param name="vy">The vy</param>
        /// <param name="life">The life</param>
        /// <param name="size">The size</param>
        /// <param name="color">The color</param>
        /// <param name="image">The image</param>
        /// <param name="gravity">The gravity</param>
        private void SpawnParticle(float x, float y, float vx, float vy, float life, float size, Color color, string image = "Props/dot.bmp", float gravity = 0f)
        {
            if (!_config.Settings.ShowParticles || _particles.Count >= 360) return;
            _particles.Add(new FarmParticle { X = x, Y = y, VX = vx, VY = vy, Life = life, MaxLife = life, Size = size, Color = color, Image = image, Gravity = gravity });
        }

        /// <summary>
        /// Spawns the burst using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="color">The color</param>
        /// <param name="count">The count</param>
        /// <param name="speed">The speed</param>
        /// <param name="image">The image</param>
        private void SpawnBurst(float x, float y, Color color, int count = 12, float speed = 110f, string image = "Props/spark.bmp")
        {
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * (float)(Math.PI * 2.0) + (float)_rng.NextDouble() * 0.3f;
                float s = speed * (0.5f + (float)_rng.NextDouble() * 0.7f);
                SpawnParticle(x, y, (float)Math.Cos(a) * s, (float)Math.Sin(a) * s, 0.45f + (float)_rng.NextDouble() * 0.35f, 4f + (float)_rng.NextDouble() * 4f, color, image, 100f);
            }
        }

        /// <summary>
        /// Updates the particles using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateParticles(float dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                FarmParticle p = _particles[i];
                p.Life -= dt;
                if (p.Life <= 0f) { _particles.RemoveAt(i); continue; }
                p.VY += p.Gravity * dt; p.X += p.VX * dt; p.Y += p.VY * dt;
                p.VX *= 0.985f; p.VY *= 0.985f;
            }
        }

        /// <summary>
        /// Reads the pointer
        /// </summary>
        private void ReadPointer()
        {
            _prevMouseX = _mouseX; _prevMouseY = _mouseY;
            PointerState pointer = Context?.Pointer;
            _leftPressed = false; _leftDown = false; _rightPressed = false; _rightDown = false;
            if (pointer != null && pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(pointer.X, pointer.Y);
                _mouseX = logical.X; _mouseY = logical.Y; _mouseValid = true;
                _leftPressed = pointer.WasPressed(PointerButton.Left);
                _leftDown = pointer.IsDown(PointerButton.Left);
                _rightPressed = pointer.WasPressed(PointerButton.Right);
                _rightDown = pointer.IsDown(PointerButton.Right);
            }
            else _mouseValid = false;
        }

        // ------------------------------------------------------------------
        //  Frame update
        // ------------------------------------------------------------------

        /// <summary>
        /// Updates the game using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            _frameTimeSmoothed = _frameTimeSmoothed * 0.92f + deltaTime * 0.08f;
            ReadPointer();
            if (_screenFade > 0f) _screenFade = Math.Max(0f, _screenFade - deltaTime * 2.8f);
            if (_bannerTimer > 0f) _bannerTimer = Math.Max(0f, _bannerTimer - deltaTime);
            for (int i = _toasts.Count - 1; i >= 0; i--) { _toasts[i].Life -= deltaTime; if (_toasts[i].Life <= 0f) _toasts.RemoveAt(i); }
            UpdateParticles(deltaTime);
            UpdateAmbientWeather(deltaTime);

            if (IsGameplayScreen() && _game.World != null)
            {
                UpdateGameplay(deltaTime);
            }
            UpdateMusicTrack();
        }

        /// <summary>
        /// Ises the gameplay screen
        /// </summary>
        /// <returns>The bool</returns>
        private bool IsGameplayScreen()
        {
            return _screen == FarmScreen.Game || _screen == FarmScreen.Management || _screen == FarmScreen.Map || _screen == FarmScreen.Market ||
                   _screen == FarmScreen.VehicleShop || _screen == FarmScreen.AnimalsUI || _screen == FarmScreen.ProductionUI || _screen == FarmScreen.WorkersUI ||
                   _screen == FarmScreen.ContractsUI || _screen == FarmScreen.BuildMode || _screen == FarmScreen.Statistics;
        }

        /// <summary>
        /// Updates the gameplay using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateGameplay(float dt)
        {
            FarmWorld w = _game.World;
            if (w.Paused) { UpdateCamera(dt); return; }
            if (_screen == FarmScreen.Game)
            {
                float throttle = 0f, steer = 0f;
                if (_keysDown.Contains(ConsoleKey.W)) throttle += 1f;
                if (_keysDown.Contains(ConsoleKey.S)) throttle -= 1f;
                if (_keysDown.Contains(ConsoleKey.A)) steer -= 1f;
                if (_keysDown.Contains(ConsoleKey.D)) steer += 1f;
                if (_followVehicle)
                {
                    if (_keysDown.Contains(ConsoleKey.UpArrow)) throttle += 1f;
                    if (_keysDown.Contains(ConsoleKey.DownArrow)) throttle -= 1f;
                    if (_keysDown.Contains(ConsoleKey.LeftArrow)) steer -= 1f;
                    if (_keysDown.Contains(ConsoleKey.RightArrow)) steer += 1f;
                }
                else
                {
                    float panSpeed = 9f * dt / Math.Max(0.5f, _cameraZoom / 30f);
                    if (_keysDown.Contains(ConsoleKey.LeftArrow)) _cameraX -= panSpeed;
                    if (_keysDown.Contains(ConsoleKey.RightArrow)) _cameraX += panSpeed;
                    if (_keysDown.Contains(ConsoleKey.UpArrow)) _cameraY -= panSpeed;
                    if (_keysDown.Contains(ConsoleKey.DownArrow)) _cameraY += panSpeed;
                    if (_rightDown && _mouseValid) { _cameraX -= (_mouseX - _prevMouseX) / _cameraZoom; _cameraY -= (_mouseY - _prevMouseY) / _cameraZoom; }
                }
                _game.DriveSelected(throttle, steer, dt);
                UpdateAmbientEngine(dt, throttle);
            }
            _game.Update(dt);
            _realGameHours += dt * Math.Max(0.25f, _game.Options.TimeMinutesPerSecond) * _config.Settings.TimeScale / 60.0f;
            ProcessEvents();
            UpdateCamera(dt);
            if (w.Mode == FarmMode.Challenge)
            {
                EconomySystem.EvaluateChallenge(w, out bool won, out bool failed, out string reason);
                if ((won || failed) && !_resultHandled)
                {
                    _resultHandled = true; w.Paused = true;
                    ShowBanner(won ? "CHALLENGE COMPLETE" : "CHALLENGE FAILED", won ? new Color(140, 240, 170, 255) : new Color(255, 120, 120, 255), 4f);
                    Sfx(won ? "Audio/win.wav" : "Audio/lose.wav", 0.8f);
                }
            }
            if (w.Time.Day != _lastDaySeen)
            {
                _lastDaySeen = w.Time.Day;
                if (_config.Settings.AutoSave) FarmSaveSystem.SaveAuto(_config.Directory, w, out _);
            }
        }

        /// <summary>
        /// Updates the ambient engine using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="throttle">The throttle</param>
        private void UpdateAmbientEngine(float dt, float throttle)
        {
            VehicleInstance v = _game.World?.GetVehicle(_game.World.SelectedVehicleId);
            if (v == null) return;
            _engineSoundTimer -= dt;
            if (_engineSoundTimer <= 0f)
            {
                _engineSoundTimer = 1.25f;
                if (Math.Abs(throttle) > 0.1f && v.Fuel > 0.01f)
                {
                    string file = v.Category == VehicleCategory.Harvester ? "Audio/engine_harvester.wav" : v.Category == VehicleCategory.Truck ? "Audio/engine_truck.wav" : "Audio/engine_work.wav";
                    Sfx(file, 0.28f);
                }
            }
            if (v.Fuel < v.FuelCapacity * 0.12f && _time - _lastFuelWarningTime > 25f)
            {
                _lastFuelWarningTime = _time; ShowToast(v.Name + " fuel is low (" + v.Fuel.ToString("0") + " L). Refuel at the farm.", new Color(255, 170, 90, 255));
            }
        }

        /// <summary>
        /// Updates the ambient weather using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateAmbientWeather(float dt)
        {
            FarmWorld w = _game.World;
            if (w == null || !IsGameplayScreen() || w.Paused) return;
            if (w.Weather.Current == WeatherKind.Rain || w.Weather.Current == WeatherKind.Storm || w.Weather.Current == WeatherKind.Snow)
            {
                _rainTimer -= dt;
                if (_rainTimer <= 0f && _config.Settings.ShowParticles)
                {
                    _rainTimer = w.Weather.Current == WeatherKind.Snow ? 0.12f : 0.035f;
                    float sx = (float)_rng.NextDouble() * DesignW, sy = w.Weather.Current == WeatherKind.Snow ? -10f : (float)_rng.NextDouble() * 200f - 50f;
                    if (w.Weather.Current == WeatherKind.Snow) SpawnParticle(sx, sy, -18f, 70f, 7f, 4f, new Color(235, 245, 255, 210), "Props/dot.bmp");
                    else SpawnParticle(sx, sy, -110f, 640f, 0.42f, 3f, new Color(170, 208, 255, 170), "Props/rain.bmp");
                }
            }
            if (w.Weather.Current == WeatherKind.Storm && _rng.NextDouble() < dt * 0.05) Sfx("Audio/thunder.wav", 0.35f);
            if (w.Weather.Current == WeatherKind.Wind && _config.Settings.ShowParticles && _rng.NextDouble() < dt * 12.0)
            {
                float sy = (float)_rng.NextDouble() * DesignH;
                SpawnParticle(-20f, sy, 220f, (float)(_rng.NextDouble() - 0.5) * 25f, 2.8f, 6f, new Color(215, 230, 210, 110), "Props/dot.bmp");
            }
        }

        /// <summary>
        /// Processes the events
        /// </summary>
        private void ProcessEvents()
        {
            if (_game.World == null) return;
            List<FarmEvent> events = _game.DrainEvents();
            for (int i = 0; i < events.Count; i++)
            {
                FarmEvent e = events[i];
                if (string.IsNullOrWhiteSpace(e.Text)) continue;
                Color c = new Color(232, 240, 250, 255);
                if (e.Type == FarmEventType.Error) c = new Color(255, 120, 120, 255);
                else if (e.Type == FarmEventType.Harvest || e.Type == FarmEventType.Sell || e.Type == FarmEventType.LevelUp || e.Type == FarmEventType.Mission || e.Type == FarmEventType.Contract) c = new Color(144, 236, 170, 255);
                else if (e.Type == FarmEventType.Weather) c = new Color(158, 212, 255, 255);
                else if (e.Type == FarmEventType.Product || e.Type == FarmEventType.Animal) c = new Color(255, 218, 144, 255);
                else if (e.Type == FarmEventType.Purchase || e.Type == FarmEventType.Build) c = new Color(255, 196, 120, 255);
                if (e.Type != FarmEventType.Weather || events.Count < 5) ShowToast(e.Text, c, e.Type == FarmEventType.Error ? 4.0f : 3.2f);
                if (e.Type == FarmEventType.Harvest) Sfx("Audio/work_harvest.wav", 0.4f);
                else if (e.Type == FarmEventType.Sell || e.Type == FarmEventType.Contract) Sfx("Audio/sell.wav", 0.38f);
                else if (e.Type == FarmEventType.Purchase || e.Type == FarmEventType.Build) Sfx("Audio/coin.wav", 0.35f);
                else if (e.Type == FarmEventType.LevelUp || e.Type == FarmEventType.Mission) Sfx("Audio/win.wav", 0.45f);
                else if (e.Type == FarmEventType.Error) Sfx("Audio/error.wav", 0.35f);
                else if (e.Type == FarmEventType.Plant) Sfx("Audio/work_seed.wav", 0.32f);
                else if (e.Type == FarmEventType.Animal) Sfx("Audio/animal_cow.wav", 0.25f);
                if (e.Type == FarmEventType.LevelUp || e.Type == FarmEventType.Mission || e.Type == FarmEventType.Contract) ShowBanner(e.Text, c, 2.6f);
            }
        }

        /// <summary>
        /// Updates the camera using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateCamera(float dt)
        {
            FarmWorld w = _game.World;
            if (w == null) return;
            float viewW = DesignW / Math.Max(8f, _cameraZoom), viewH = (DesignH - 64f) / Math.Max(8f, _cameraZoom);
            if (_followVehicle || w.ViewMode == FarmViewMode.VehicleView)
            {
                VehicleInstance v = w.GetVehicle(w.SelectedVehicleId);
                if (v != null)
                {
                    float tx = v.X - viewW * 0.5f, ty = v.Y - viewH * 0.42f;
                    _cameraX += (tx - _cameraX) * Math.Min(1f, dt * 4.5f);
                    _cameraY += (ty - _cameraY) * Math.Min(1f, dt * 4.5f);
                }
            }
            _cameraX = Math.Max(0f, Math.Min(Math.Max(0f, w.Width - viewW), _cameraX));
            _cameraY = Math.Max(0f, Math.Min(Math.Max(0f, w.Height - viewH), _cameraY));
        }

        /// <summary>
        /// Snaps the camera to parcel using the specified p
        /// </summary>
        /// <param name="p">The </param>
        private void SnapCameraToParcel(Parcel p)
        {
            FarmWorld w = _game.World; if (w == null || p == null) return;
            _followVehicle = false;
            float viewW = DesignW / _cameraZoom, viewH = (DesignH - 64f) / _cameraZoom;
            _cameraX = p.X + p.Width * 0.5f - viewW * 0.5f; _cameraY = p.Y + p.Height * 0.5f - viewH * 0.5f;
        }

        /// <summary>
        /// Snaps the camera to vehicle using the specified v
        /// </summary>
        /// <param name="v">The </param>
        private void SnapCameraToVehicle(VehicleInstance v)
        {
            FarmWorld w = _game.World; if (w == null || v == null) return;
            float viewW = DesignW / _cameraZoom, viewH = (DesignH - 64f) / _cameraZoom;
            _cameraX = v.X - viewW * 0.5f; _cameraY = v.Y - viewH * 0.5f;
        }

        /// <summary>
        /// Cycles the view
        /// </summary>
        private void CycleView()
        {
            FarmWorld w = _game.World; if (w == null) return;
            w.ViewMode = (FarmViewMode)(((int)w.ViewMode + 1) % 5);
            ApplyViewMode(w.ViewMode);
        }

        /// <summary>
        /// Applies the view mode using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        private void ApplyViewMode(FarmViewMode mode)
        {
            FarmWorld w = _game.World; if (w == null) return;
            w.ViewMode = mode;
            if (mode == FarmViewMode.FarmView) { _followVehicle = false; _cameraZoom = 30f; }
            else if (mode == FarmViewMode.FieldView) { _followVehicle = false; _cameraZoom = 34f; Parcel p = SelectedParcel(); if (p != null) SnapCameraToParcel(p); }
            else if (mode == FarmViewMode.VehicleView) { _followVehicle = true; _cameraZoom = 36f; VehicleInstance v = w.GetVehicle(w.SelectedVehicleId); if (v != null) SnapCameraToVehicle(v); }
            else if (mode == FarmViewMode.AnimalView) { _followVehicle = false; _cameraZoom = 32f; Animal a = w.GetAnimal(w.SelectedAnimalId) ?? (w.Animals.Count > 0 ? w.Animals[0] : null); if (a != null) { _cameraX = a.Value; } BuildingInstance b = w.Buildings.FirstOrDefault(x => BuildingCatalog.Get(x.Type).AnimalCapacity > 0); if (b != null) { _cameraX = b.X - 12f; _cameraY = b.Y - 8f; } else { _cameraX = 12f; _cameraY = 14f; } }
            else if (mode == FarmViewMode.ManagementView) { _followVehicle = false; _cameraZoom = 30f; }
            ShowToast("View: " + ViewName(mode), new Color(158, 212, 255, 255), 1.4f);
        }

        /// <summary>
        /// Views the name using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        public static string ViewName(FarmViewMode mode)
        {
            switch (mode)
            {
                case FarmViewMode.FieldView: return "Field View";
                case FarmViewMode.VehicleView: return "Vehicle View";
                case FarmViewMode.AnimalView: return "Animal View";
                case FarmViewMode.ManagementView: return "Management View";
                default: return "Farm View";
            }
        }

        /// <summary>
        /// Animals the position using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="a">The </param>
        /// <returns>The float float</returns>
        private (float x, float y) AnimalPosition(FarmWorld w, Animal a)
        {
            BuildingInstance baseB = w.Buildings.FirstOrDefault(b => b.Completed && BuildingCatalog.Get(b.Type).AnimalCapacity > 0);
            float bx = baseB != null ? baseB.X - 0.8f : 14f, by = baseB != null ? baseB.Y + 0.8f : 31f;
            int idx = Math.Max(0, w.Animals.IndexOf(a));
            return (bx + 1.0f + (idx % 5) * 1.25f, by + 0.8f + (idx / 5) * 1.25f);
        }

        /// <summary>
        /// Finds the animal at using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="wx">The wx</param>
        /// <param name="wy">The wy</param>
        /// <returns>The best</returns>
        private Animal FindAnimalAt(FarmWorld w, float wx, float wy)
        {
            Animal best = null; float bestD = 1.6f;
            foreach (Animal a in w.Animals)
            {
                (float ax, float ay) = AnimalPosition(w, a);
                float d = (float)Math.Sqrt((ax - wx) * (ax - wx) + (ay - wy) * (ay - wy));
                if (d < bestD) { bestD = d; best = a; }
            }
            return best;
        }

        /// <summary>
        /// Selecteds the parcel
        /// </summary>
        /// <returns>The </returns>
        private Parcel SelectedParcel()
        {
            FarmWorld w = _game.World;
            if (w == null) return null;
            Parcel p = w.GetParcel(w.SelectedParcelId);
            if (p == null && w.Parcels.Count > 0) { p = w.Parcels[0]; w.SelectedParcelId = p.Id; }
            return p;
        }

        // ------------------------------------------------------------------
        //  Navigation and actions
        // ------------------------------------------------------------------

        /// <summary>
        /// Goes the to screen using the specified screen
        /// </summary>
        /// <param name="screen">The screen</param>
        private void GoToScreen(FarmScreen screen)
        {
            _screen = screen; _screenFade = 0.65f;
            if (IsGameplayScreen() && _game.World != null) _game.Resume();
        }

        /// <summary>
        /// Opens the settings using the specified return to
        /// </summary>
        /// <param name="returnTo">The return to</param>
        private void OpenSettings(FarmScreen returnTo) { _settingsReturn = returnTo; GoToScreen(FarmScreen.Settings); }
        /// <summary>
        /// Opens the load using the specified return to
        /// </summary>
        /// <param name="returnTo">The return to</param>
        private void OpenLoad(FarmScreen returnTo) { _loadReturn = returnTo; GoToScreen(FarmScreen.LoadGame); }
        /// <summary>
        /// Opens the new game
        /// </summary>
        private void OpenNewGame() { _screen = FarmScreen.NewGame; _screenFade = 0.65f; _newGameNameEditing = false; }

        /// <summary>
        /// Starts the new game
        /// </summary>
        private void StartNewGame()
        {
            FarmOptions opt = new FarmOptions
            {
                FarmName = string.IsNullOrWhiteSpace(_newFarmName) ? "Oak Valley Farm" : _newFarmName.Trim(),
                Mode = _selectedMode,
                ChallengeId = _selectedMode == FarmMode.Challenge ? ChallengeCatalog.All[Math.Max(0, Math.Min(ChallengeCatalog.All.Length - 1, _challengeIndex))].Id : string.Empty,
                StartingMoney = _selectedMode == FarmMode.Sandbox ? 500000 : _selectedMode == FarmMode.Realistic ? 28000 : 30000,
                RealisticRules = _selectedMode == FarmMode.Realistic,
                TimeMinutesPerSecond = _selectedMode == FarmMode.Realistic ? 3f : 4f,
                Difficulty = _selectedMode == FarmMode.Realistic ? 1.25f : 1f
            };
            _game.NewGame(opt);
            _config.Settings = _game.Settings;
            _lastDaySeen = _game.World.Time.Day; _resultHandled = false; _realGameHours = 0f;
            _ui = new FamilyUiState();
            _cameraZoom = 30f; _followVehicle = false;
            Parcel first = _game.World.Parcels.FirstOrDefault();
            if (first != null) { _game.World.SelectedParcelId = first.Id; SnapCameraToParcel(first); }
            ApplyViewMode(FarmViewMode.FarmView); _screen = FarmScreen.Game; _screenFade = 1f;
            ProcessEvents();
            Sfx("Audio/pickup.wav", 0.5f);
            ShowBanner("WELCOME TO " + _game.World.FarmName.ToUpperInvariant(), new Color(255, 214, 120, 255), 3f);
        }

        /// <summary>
        /// Loads the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        private bool LoadSlot(int slot)
        {
            FarmWorld w = FarmSaveSystem.LoadWorld(_config.Directory, slot, out string err);
            if (w == null) { ShowToast(string.IsNullOrEmpty(err) ? "Slot is empty." : err, new Color(255, 120, 120, 255)); Sfx("Audio/error.wav", 0.4f); return false; }
            ApplyLoadedWorld(w); return true;
        }

        /// <summary>
        /// Loads the auto save
        /// </summary>
        /// <returns>The bool</returns>
        private bool LoadAutoSave()
        {
            FarmWorld w = FarmSaveSystem.LoadAuto(_config.Directory, out string err);
            if (w == null) { ShowToast(string.IsNullOrEmpty(err) ? "No autosave yet." : err, new Color(255, 170, 90, 255)); return false; }
            ApplyLoadedWorld(w); return true;
        }

        /// <summary>
        /// Applies the loaded world using the specified w
        /// </summary>
        /// <param name="w">The </param>
        private void ApplyLoadedWorld(FarmWorld w)
        {
            _game.Load(w); _lastDaySeen = w.Time.Day; _resultHandled = false;
            _cameraZoom = 30f; _followVehicle = false; _ui = new FamilyUiState();
            Parcel p = SelectedParcel(); if (p != null) SnapCameraToParcel(p);
            ApplyViewMode(w.ViewMode); _screen = FarmScreen.Game; _screenFade = 1f;
            ProcessEvents(); ShowBanner("LOADED " + w.FarmName.ToUpperInvariant(), new Color(158, 212, 255, 255), 2.2f); Sfx("Audio/pickup.wav", 0.4f);
        }

        /// <summary>
        /// Saves the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The ok</returns>
        private bool SaveSlot(int slot)
        {
            if (_game.World == null) return false;
            bool ok = FarmSaveSystem.SaveWorld(_config.Directory, slot, _game.World, out string err);
            ShowToast(ok ? "Saved to slot " + slot + "." : err, ok ? new Color(142, 236, 170, 255) : new Color(255, 120, 120, 255));
            Sfx(ok ? "Audio/coin.wav" : "Audio/error.wav", 0.35f);
            return ok;
        }

        /// <summary>
        /// Exits the to menu
        /// </summary>
        private void ExitToMenu()
        {
            if (_game.World != null && _config.Settings.AutoSave) FarmSaveSystem.SaveAuto(_config.Directory, _game.World, out _);
            _screen = FarmScreen.MainMenu; _screenFade = 0.8f; _game.Resume();
        }

        // -------------------------- Field quick actions --------------------------

        /// <summary>
        /// Does the quick land using the specified op
        /// </summary>
        /// <param name="op">The op</param>
        private void DoQuickLand(ToolOperation op)
        {
            Parcel p = SelectedParcel();
            if (p == null) return;
            bool ok = CropSystem.ApplyLandOperation(_game.World, p, op, out string msg);
            FinishQuick(ok, msg, ok ? "Audio/work_plow.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Does the quick seed
        /// </summary>
        private void DoQuickSeed()
        {
            FarmWorld w = _game.World; Parcel p = SelectedParcel(); if (w == null || p == null) return;
            CropDef crop = CropCatalog.Get(w.SelectedCropId);
            if (crop == null) { ShowToast("Select a crop first.", new Color(255, 170, 90, 255)); return; }
            double used = CropSystem.Seed(w, p, crop.Id, 100000, out string msg, true);
            FinishQuick(used > 0, msg, used > 0 ? "Audio/work_seed.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Does the quick fertilize
        /// </summary>
        private void DoQuickFertilize()
        {
            FarmWorld w = _game.World; Parcel p = SelectedParcel(); if (w == null || p == null) return;
            string fert = w.SelectedFertilizer;
            double want = Math.Max(2.0, 20.0 * p.Surface);
            double got = StorageHelper.TakeFromFarm(w, fert, want);
            if (got < 0.5) { ShowToast("No " + (ProductCatalog.Get(fert)?.Name ?? fert) + " in storage.", new Color(255, 120, 120, 255)); Sfx("Audio/error.wav", 0.35f); return; }
            bool ok = CropSystem.ApplyFertilizer(w, p, fert, got, out string msg);
            if (!ok) StorageHelper.AddToFarm(w, fert, got);
            FinishQuick(ok, msg, ok ? "Audio/pickup.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Does the quick spray
        /// </summary>
        private void DoQuickSpray()
        {
            FarmWorld w = _game.World; Parcel p = SelectedParcel(); if (w == null || p == null) return;
            string spray = w.SelectedSpray;
            double want = Math.Max(2.0, 18.0 * p.Surface);
            double got = StorageHelper.TakeFromFarm(w, spray, want);
            if (got < 0.5) { ShowToast("No " + (ProductCatalog.Get(spray)?.Name ?? spray) + " in storage.", new Color(255, 120, 120, 255)); Sfx("Audio/error.wav", 0.35f); return; }
            bool ok = CropSystem.ApplySpray(w, p, spray, got, out string msg);
            if (!ok) StorageHelper.AddToFarm(w, spray, got);
            FinishQuick(ok, msg, ok ? "Audio/work_spray.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Does the quick irrigate
        /// </summary>
        private void DoQuickIrrigate()
        {
            Parcel p = SelectedParcel(); if (p == null) return;
            bool ok = CropSystem.Irrigate(_game.World, p, Math.Min(520.0, Math.Max(50.0, 300.0 * p.Surface)), out string msg);
            FinishQuick(ok, msg, ok ? "Audio/rain.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Does the quick harvest
        /// </summary>
        private void DoQuickHarvest()
        {
            FarmWorld w = _game.World; Parcel p = SelectedParcel(); if (w == null || p == null) return;
            CropDef crop = CropCatalog.Get(p.CropId);
            string reason = string.Empty;
            if (crop != null && CropSystem.CanHarvestManually(p, out reason))
            {
                float yield = CropSystem.HarvestManually(w, p, out float quality, out string msg);
                if (yield > 0)
                {
                    double stored = StorageHelper.AddToFarm(w, crop.Id, yield);
                    w.ProductQuality[crop.Id] = ((w.ProductQuality.TryGetValue(crop.Id, out double old) ? old : 0.8) + quality) * 0.5;
                    if (stored + 0.5 < yield) w.Emit(FarmEventType.Error, "Storage full: " + (yield - stored).ToString("0") + " units lost.");
                    SpawnBurst(_mouseX, _mouseY, new Color(255, 220, 120, 255), 10);
                    FinishQuick(true, msg, "Audio/work_harvest.wav");
                    return;
                }
            }
            else if (!string.IsNullOrEmpty(reason))
            {
                ShowToast(reason, new Color(255, 170, 90, 255)); Sfx("Audio/error.wav", 0.35f); return;
            }
            // Let compatible harvester with worker automate grain crops if present.
            bool harvested = AutoHarvestParcel(w, p, out string autoMsg);
            FinishQuick(harvested, string.IsNullOrEmpty(autoMsg) ? "Use a compatible harvester (Vehicle View or assign a Harvester Operator)." : autoMsg, harvested ? "Audio/work_harvest.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Autoes the harvest parcel using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        private bool AutoHarvestParcel(FarmWorld w, Parcel p, out string msg)
        {
            msg = string.Empty;
            CropDef crop = CropCatalog.Get(p.CropId);
            if (crop == null || !p.ReadyToHarvest) { msg = "Crop is not ready to harvest."; return false; }
            VehicleInstance hv = w.Vehicles.FirstOrDefault(v => CropSystem.HarvesterSupports(VehicleCatalog.Get(v.DefId), crop));
            if (hv == null) { msg = "A compatible harvester is required for " + crop.Name + ". Buy one in the Vehicle Shop."; return false; }
            if (hv.Fuel < 5f) { msg = hv.Name + " is low on fuel (refuel first)."; return false; }
            float yield = CropSystem.Harvest(w, p, 0.86f, out float quality, out msg);
            if (yield <= 0) return false;
            double stored = StorageHelper.AddToFarm(w, crop.Id, yield);
            w.ProductQuality[crop.Id] = ((w.ProductQuality.TryGetValue(crop.Id, out double old) ? old : 0.8) + quality) * 0.5;
            VehicleDef def = VehicleCatalog.Get(hv.DefId);
            hv.Fuel = Math.Max(0f, hv.Fuel - (def.FuelUsePerHour * 0.8f)); hv.Hours += 0.5f; hv.Engine = Math.Max(0.05f, hv.Engine - 0.0003f);
            if (stored + 0.5 < yield) w.Emit(FarmEventType.Error, "Storage full: " + (yield - stored).ToString("0") + " units lost.");
            return true;
        }

        /// <summary>
        /// Finishes the quick using the specified ok
        /// </summary>
        /// <param name="ok">The ok</param>
        /// <param name="msg">The msg</param>
        /// <param name="sound">The sound</param>
        private void FinishQuick(bool ok, string msg, string sound)
        {
            if (!string.IsNullOrWhiteSpace(msg)) { ShowToast(msg, ok ? new Color(142, 236, 170, 255) : new Color(255, 120, 120, 255)); }
            Sfx(sound, 0.4f);
            ProcessEvents();
        }

        /// <summary>
        /// Selects the crop using the specified crop id
        /// </summary>
        /// <param name="cropId">The crop id</param>
        /// <param name="delta">The delta</param>
        private void SelectCrop(string cropId, int delta)
        {
            CropDef[] all = CropCatalog.All;
            int idx = Array.FindIndex(all, c => c.Id == cropId); if (idx < 0) idx = 0;
            idx = (idx + delta + all.Length) % all.Length;
            FarmWorld w = _game.World; if (w == null || w.FarmLevel < all[idx].UnlockLevel)
            {
                if (w != null && w.Mode != FarmMode.Sandbox) { ShowToast(all[idx].Name + " unlocks at farm level " + all[idx].UnlockLevel + ".", new Color(255, 170, 90, 255)); return; }
            }
            w.SelectedCropId = all[idx].Id; w.SelectedSeedProductId = "seed_" + all[idx].Id;
        }

        /// <summary>
        /// The fertilizers
        /// </summary>
        private static readonly string[] Fertilizers = { "fertilizer_mineral", "fertilizer_organic", "fertilizer_nitrogen", "fertilizer_phosphorus", "fertilizer_potassium", "fertilizer_liquid" };
        /// <summary>
        /// The sprays
        /// </summary>
        private static readonly string[] Sprays = { "pesticide", "herbicide", "fungicide" };

        /// <summary>
        /// Cycles the fertilizer using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        private void CycleFertilizer(int delta)
        {
            FarmWorld w = _game.World; if (w == null) return;
            int idx = Array.IndexOf(Fertilizers, w.SelectedFertilizer); if (idx < 0) idx = 0;
            w.SelectedFertilizer = Fertilizers[(idx + delta + Fertilizers.Length) % Fertilizers.Length];
            ShowToast("Fertilizer: " + ProductCatalog.Get(w.SelectedFertilizer).Name, new Color(255, 218, 144, 255), 1.6f);
        }

        /// <summary>
        /// Cycles the spray using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        private void CycleSpray(int delta)
        {
            FarmWorld w = _game.World; if (w == null) return;
            int idx = Array.IndexOf(Sprays, w.SelectedSpray); if (idx < 0) idx = 0;
            w.SelectedSpray = Sprays[(idx + delta + Sprays.Length) % Sprays.Length];
            ShowToast("Spray: " + ProductCatalog.Get(w.SelectedSpray).Name, new Color(255, 218, 144, 255), 1.6f);
        }

        // -------------------------- World selection --------------------------

        /// <summary>
        /// Handles the world click using the specified sx
        /// </summary>
        /// <param name="sx">The sx</param>
        /// <param name="sy">The sy</param>
        private void HandleWorldClick(float sx, float sy)
        {
            FarmWorld w = _game.World; if (w == null) return;
            float wx = _cameraX + sx / _cameraZoom, wy = _cameraY + (sy - 64f) / _cameraZoom;
            if (wx < 0 || wy < 0 || wx >= w.Width || wy >= w.Height) return;
            if (_screen == FarmScreen.BuildMode)
            {
                _buildCursorX = wx; _buildCursorY = wy; ShowToast("Build cursor placed. Press BUILD HERE.", new Color(158, 212, 255, 255), 1.6f);
                return;
            }
            // Vehicles first.
            VehicleInstance bestV = null; float bestD = 2.2f;
            foreach (VehicleInstance v in w.Vehicles) { float d = (float)Math.Sqrt((v.X - wx) * (v.X - wx) + (v.Y - wy) * (v.Y - wy)); if (d < bestD) { bestD = d; bestV = v; } }
            if (bestV != null) { w.SelectedVehicleId = bestV.Id; _followVehicle = true; Sfx("Audio/pickup.wav", 0.25f); ShowToast("Selected " + bestV.Name + " (" + bestV.Fuel.ToString("0") + " L, condition " + Math.Round(bestV.OverallCondition * 100) + "%)", new Color(232, 240, 250, 255), 1.8f); return; }
            Animal a = FindAnimalAt(w, wx, wy);
            if (a != null) { w.SelectedAnimalId = a.Id; Sfx("Audio/animal_cow.wav", 0.25f); ShowToast("Selected " + a.Name + " (" + a.Species + ", health " + Math.Round(a.Health * 100) + "%)", new Color(255, 218, 144, 255), 1.8f); return; }
            BuildingInstance b = w.Buildings.FirstOrDefault(x => Math.Abs(x.X - wx) < 1.5f && Math.Abs(x.Y - wy) < 1.5f);
            if (b != null) { w.SelectedBuildingId = b.Id; Sfx("Audio/ui_button.wav", 0.25f); ShowToast("Selected " + b.Name + " (level " + b.Level + ")", new Color(255, 218, 144, 255), 1.6f); }
            Parcel p = VehicleSystem.ParcelAt(w, wx, wy);
            if (p != null) { w.SelectedParcelId = p.Id; Sfx("Audio/ui_button.wav", 0.22f); ShowToast("Selected " + p.Name + (CropSystem.IsOwned(p) ? " (" + CropSystem.EstimatedYield(p).ToString("0") + " est. yield)" : " (not owned)"), new Color(232, 240, 250, 255), 1.8f); }
        }

        // -------------------------- Market actions --------------------------

        /// <summary>
        /// Trades the sell using the specified product id
        /// </summary>
        /// <param name="productId">The product id</param>
        /// <param name="qty">The qty</param>
        private void TradeSell(string productId, double qty)
        {
            FarmWorld w = _game.World; if (w == null) return;
            string buyer = BuyerCatalog.All[Math.Max(0, Math.Min(BuyerCatalog.All.Length - 1, _ui.MarketBuyerIndex))].Id;
            bool ok = EconomySystem.SellProduct(w, productId, qty, buyer, out double rev, out string msg);
            FinishQuick(ok, msg, ok ? "Audio/sell.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Trades the sell all using the specified product id
        /// </summary>
        /// <param name="productId">The product id</param>
        private void TradeSellAll(string productId)
        {
            FarmWorld w = _game.World; if (w == null) return;
            double have = StorageHelper.TotalAmount(w, productId);
            if (have <= 0.01) { ShowToast("No " + (ProductCatalog.Get(productId)?.Name ?? productId) + " in storage.", new Color(255, 170, 90, 255)); return; }
            TradeSell(productId, have);
        }

        /// <summary>
        /// Trades the buy using the specified product id
        /// </summary>
        /// <param name="productId">The product id</param>
        /// <param name="qty">The qty</param>
        private void TradeBuy(string productId, double qty)
        {
            FarmWorld w = _game.World; if (w == null) return;
            string buyer = BuyerCatalog.All[Math.Max(0, Math.Min(BuyerCatalog.All.Length - 1, _ui.MarketBuyerIndex))].Id;
            bool ok = EconomySystem.SellProduct(w, productId, qty, buyer, out double rev, out string msg);
            FinishQuick(ok, msg, ok ? "Audio/sell.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Buys the input using the specified product id
        /// </summary>
        /// <param name="productId">The product id</param>
        /// <param name="qty">The qty</param>
        private void BuyInput(string productId, double qty)
        {
            bool ok = EconomySystem.BuyInput(_game.World, productId, qty, out string msg);
            FinishQuick(ok, msg, ok ? "Audio/coin.wav" : "Audio/error.wav");
        }

        // -------------------------- Build / vehicle / animal / production / worker / contracts actions --------------------------

        /// <summary>
        /// The build cursor
        /// </summary>
        private float _buildCursorX = 17f, _buildCursorY = 34f;

        /// <summary>
        /// Tries the build selected
        /// </summary>
        private void TryBuildSelected()
        {
            FarmWorld w = _game.World; if (w == null) return;
            BuildingDef def = BuildingCatalog.Get((BuildingType)_ui.BuildIndex);
            bool ok = BuildingSystem.StartConstruction(w, def.Type, _buildCursorX, _buildCursorY, out BuildingInstance b, out string msg);
            if (ok && b != null)
            {
                SpawnBurst((b.X - _cameraX) * _cameraZoom, 64f + (b.Y - _cameraY) * _cameraZoom, new Color(255, 214, 120, 255), 14, 130f);
            }
            FinishQuick(ok, msg, ok ? "Audio/build.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Buys the vehicle selected
        /// </summary>
        private void BuyVehicleSelected()
        {
            VehicleDef def = VehicleCatalog.All[Math.Max(0, Math.Min(VehicleCatalog.All.Length - 1, _ui.VehicleShopIndex))];
            FarmWorld w = _game.World; if (w == null) return;
            if (w.Mode == FarmMode.Challenge && w.Options.ChallengeId == "limited_machinery" && def.Category == VehicleCategory.Tractor && w.Vehicles.Any(v => v.Category == VehicleCategory.Tractor))
            { ShowToast("This challenge allows only one tractor.", new Color(255, 170, 90, 255)); Sfx("Audio/error.wav", 0.35f); return; }
            bool ok = EconomySystem.BuyVehicle(w, def.Id, out VehicleInstance v, out string msg);
            if (ok && v != null) { _game.World.SelectedVehicleId = v.Id; _followVehicle = true; }
            FinishQuick(ok, msg, ok ? "Audio/coin.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Buys the implement selected
        /// </summary>
        private void BuyImplementSelected()
        {
            ImplementDef def = ImplementCatalog.All[Math.Max(0, Math.Min(ImplementCatalog.All.Length - 1, _ui.ImplementShopIndex))];
            bool ok = EconomySystem.BuyImplement(_game.World, def.Id, out ImplementInstance im, out string msg);
            FinishQuick(ok, msg, ok ? "Audio/coin.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Sells the selected vehicle
        /// </summary>
        private void SellSelectedVehicle()
        {
            FarmWorld w = _game.World; if (w == null) return;
            bool ok = EconomySystem.SellVehicle(w, w.SelectedVehicleId, out string msg);
            FinishQuick(ok, msg, ok ? "Audio/sell.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Attaches the first compatible
        /// </summary>
        private void AttachFirstCompatible()
        {
            FarmWorld w = _game.World; if (w == null) return;
            VehicleInstance v = w.GetVehicle(w.SelectedVehicleId);
            if (v == null) { ShowToast("Select a vehicle.", new Color(255, 170, 90, 255)); return; }
            if (v.AttachedImplementId >= 0) { VehicleSystem.Detach(w, v, out string dm); FinishQuick(true, dm, "Audio/pickup.wav"); return; }
            foreach (ImplementInstance im in w.Implements)
                if (VehicleSystem.CanAttach(w, v, im, out _)) { VehicleSystem.Attach(w, v, im, out string am); FinishQuick(true, am, "Audio/pickup.wav"); return; }
            ShowToast("No compatible implement available for " + v.Name + ".", new Color(255, 170, 90, 255));
        }

        /// <summary>
        /// Refuels the selected
        /// </summary>
        private void RefuelSelected()
        {
            FarmWorld w = _game.World; if (w == null) return;
            VehicleInstance v = w.GetVehicle(w.SelectedVehicleId); if (v == null) return;
            bool ok = VehicleSystem.Refuel(w, v, v.FuelCapacity - v.Fuel, out string msg);
            FinishQuick(ok, msg, ok ? "Audio/pickup.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Services the selected using the specified service
        /// </summary>
        /// <param name="service">The service</param>
        private void ServiceSelected(string service)
        {
            bool ok = VehicleSystem.Maintain(_game.World, _game.World?.GetVehicle(_game.World.SelectedVehicleId), service, out string msg);
            FinishQuick(ok, msg, ok ? "Audio/build.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Buys the animal selected
        /// </summary>
        private void BuyAnimalSelected()
        {
            AnimalSpecies sp = (AnimalSpecies)Math.Max(0, Math.Min(5, _ui.AnimalBuyIndex));
            bool ok = AnimalSystem.BuyAnimal(_game.World, sp, out Animal a, out string msg);
            if (ok && a != null) _game.World.SelectedAnimalId = a.Id;
            FinishQuick(ok, msg, ok ? "Audio/animal_cow.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Sells the selected animal
        /// </summary>
        private void SellSelectedAnimal()
        {
            FarmWorld w = _game.World; if (w == null) return;
            Animal a = w.GetAnimal(w.SelectedAnimalId); if (a == null) { ShowToast("Select an animal first.", new Color(255, 170, 90, 255)); return; }
            bool ok = AnimalSystem.SellAnimal(w, a, out string msg);
            FinishQuick(ok, msg, ok ? "Audio/sell.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Feeds the animals
        /// </summary>
        private void FeedAnimals() { bool ok = AnimalSystem.FeedAll(_game.World, out string msg); FinishQuick(ok, msg, ok ? "Audio/pickup.wav" : "Audio/error.wav"); }
        /// <summary>
        /// Waters the animals
        /// </summary>
        private void WaterAnimals() { bool ok = AnimalSystem.WaterAll(_game.World, out string msg); FinishQuick(ok, msg, ok ? "Audio/rain.wav" : "Audio/error.wav"); }
        /// <summary>
        /// Cleans the animals
        /// </summary>
        private void CleanAnimals() { bool ok = AnimalSystem.CleanAll(_game.World, out string msg); FinishQuick(ok, msg, ok ? "Audio/pickup.wav" : "Audio/error.wav"); }

        /// <summary>
        /// Starts the recipe for building using the specified b
        /// </summary>
        /// <param name="b">The </param>
        /// <param name="recipeId">The recipe id</param>
        private void StartRecipeForBuilding(BuildingInstance b, string recipeId)
        {
            bool ok = ProductionSystem.StartProduction(_game.World, b.Id, recipeId, out string msg);
            FinishQuick(ok, msg, ok ? "Audio/build.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Upgrades the building using the specified b
        /// </summary>
        /// <param name="b">The </param>
        private void UpgradeBuilding(BuildingInstance b)
        {
            bool ok = ProductionSystem.UpgradeBuilding(_game.World, b, out string msg);
            FinishQuick(ok, msg, ok ? "Audio/build.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Hires the worker using the specified wk
        /// </summary>
        /// <param name="wk">The wk</param>
        private void HireWorker(Worker wk)
        {
            bool ok = WorkerSystem.Hire(_game.World, wk.Id, out string msg);
            FinishQuick(ok, msg, ok ? "Audio/coin.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Fires the worker using the specified wk
        /// </summary>
        /// <param name="wk">The wk</param>
        private void FireWorker(Worker wk)
        {
            bool ok = WorkerSystem.Fire(_game.World, wk.Id, out string msg);
            FinishQuick(ok, msg, ok ? "Audio/sell.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Assigns the auto job using the specified wk
        /// </summary>
        /// <param name="wk">The wk</param>
        private void AssignAutoJob(Worker wk)
        {
            FarmWorld w = _game.World; if (w == null) return;
            if (!wk.Hired) { ShowToast("Hire " + wk.Name + " first.", new Color(255, 170, 90, 255)); return; }
            if (wk.Busy) { ShowToast(wk.Name + " is already busy.", new Color(255, 170, 90, 255)); return; }
            bool ok = false; string msg = string.Empty;
            if (wk.Role == WorkerRole.TractorOperator)
            {
                Parcel p = w.Parcels.FirstOrDefault(x => CropSystem.IsOwned(x) && x.Stage == CropStage.Unprepared && !CropSystem.IsGrowing(x));
                if (p == null) p = w.Parcels.FirstOrDefault(x => CropSystem.IsOwned(x) && x.Stage == CropStage.Plowed);
                if (p == null) p = w.Parcels.FirstOrDefault(x => CropSystem.IsOwned(x) && x.Stage == CropStage.Cultivated && !CropSystem.IsGrowing(x));
                JobType job = p == null ? JobType.Plow : p.Stage == CropStage.Unprepared ? JobType.Plow : p.Stage == CropStage.Plowed ? JobType.Cultivate : JobType.Seed;
                VehicleInstance v = w.Vehicles.FirstOrDefault(x => x.IsTractor);
                ImplementInstance im = v == null ? null : w.Implements.FirstOrDefault(i => ImplementCatalog.Get(i.DefId).Operation == (job == JobType.Plow ? ToolOperation.Plow : job == JobType.Cultivate ? ToolOperation.Cultivate : ToolOperation.Seed) && VehicleSystem.CanAttach(w, v, i, out _));
                if (p != null && v != null && im != null) ok = WorkerSystem.AssignJob(w, wk.Id, job, p.Id, v.Id, im.Id, w.SelectedCropId, string.Empty, 0, out msg);
                else msg = "No suitable parcel, tractor or implement for field work.";
            }
            else if (wk.Role == WorkerRole.HarvesterOperator)
            {
                Parcel p = w.Parcels.FirstOrDefault(x => CropSystem.IsOwned(x) && x.ReadyToHarvest);
                if (p != null)
                {
                    CropDef crop = CropCatalog.Get(p.CropId);
                    VehicleInstance hv = w.Vehicles.FirstOrDefault(v => CropSystem.HarvesterSupports(VehicleCatalog.Get(v.DefId), crop));
                    if (hv != null) ok = WorkerSystem.AssignJob(w, wk.Id, JobType.Harvest, p.Id, hv.Id, -1, string.Empty, string.Empty, 0, out msg);
                    else msg = "No compatible harvester owned for " + crop?.Name + ".";
                }
                else msg = "No ready-to-harvest parcel.";
            }
            else if (wk.Role == WorkerRole.Herder)
            {
                if (w.Animals.Count == 0) msg = "No animals on the farm.";
                else ok = WorkerSystem.AssignJob(w, wk.Id, JobType.FeedAnimals, -1, -1, -1, string.Empty, string.Empty, 0, out msg);
            }
            else if (wk.Role == WorkerRole.Mechanic)
            {
                VehicleInstance v = w.Vehicles.OrderBy(x => x.OverallCondition).FirstOrDefault();
                if (v != null) ok = WorkerSystem.AssignJob(w, wk.Id, JobType.Repair, -1, v.Id, -1, string.Empty, string.Empty, 0, out msg);
                else msg = "No vehicle to repair.";
            }
            else if (wk.Role == WorkerRole.Driver)
            {
                string[] sellable = { "wheat", "corn", "barley", "potato", "milk", "eggs", "flour", "bread", "cheese", "animal_feed" };
                string prod = sellable.FirstOrDefault(x => StorageHelper.TotalAmount(w, x) > 1);
                VehicleInstance v = w.Vehicles.FirstOrDefault(x => x.IsTruck);
                if (v == null) v = w.Vehicles.FirstOrDefault(x => x.Category == VehicleCategory.Tractor);
                if (string.IsNullOrEmpty(prod)) msg = "Nothing in storage to sell.";
                else if (v == null) msg = "No truck or tractor available for transport.";
                else ok = WorkerSystem.AssignJob(w, wk.Id, JobType.Transport, -1, v.Id, -1, string.Empty, prod, Math.Min(80, StorageHelper.TotalAmount(w, prod)), out msg);
            }
            else if (wk.Role == WorkerRole.ProductionManager)
            {
                RecipeDef chosen = null; BuildingInstance target = null;
                foreach (BuildingInstance b in w.Buildings.Where(x => x.Completed))
                    foreach (RecipeDef r in RecipeCatalog.ForBuilding(b.Type))
                        if (ProductionSystem.HasIngredients(w, r) && ProductionSystem.FreeStorageKg(w) > ProductionSystem.OutputsWeight(r)) { chosen = r; target = b; break; }
                if (chosen == null) msg = "No production building with ingredients and storage space.";
                else ok = WorkerSystem.AssignJob(w, wk.Id, JobType.Process, -1, -1, -1, string.Empty, chosen.Id, 0, out msg);
            }
            else
            {
                // Administrator coordinates any pending useful work.
                if (w.Animals.Count > 0) ok = WorkerSystem.AssignJob(w, wk.Id, JobType.FeedAnimals, -1, -1, -1, string.Empty, string.Empty, 0, out msg);
                else msg = "No administrative task available yet.";
            }
            FinishQuick(ok, msg, ok ? "Audio/ui_button.wav" : "Audio/error.wav");
        }

        /// <summary>
        /// Markets the buyer cycle using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        private void MarketBuyerCycle(int delta)
        {
            _ui.MarketBuyerIndex = (_ui.MarketBuyerIndex + delta + BuyerCatalog.All.Length) % BuyerCatalog.All.Length;
        }

        // -------------------------- Keyboard --------------------------

        /// <summary>
        /// Ons the game key pressed using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            if (key == ConsoleKey.F11)
            {
                if (Context?.GraphicManager != null) Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
                return;
            }
            _keysDown.Add(key);
            if (_screen == FarmScreen.NewGame && _newGameNameEditing)
            {
                if (key == ConsoleKey.Backspace) { if (_newFarmName.Length > 0) _newFarmName = _newFarmName.Substring(0, _newFarmName.Length - 1); return; }
                if (key == ConsoleKey.Enter || key == ConsoleKey.Escape) { _newGameNameEditing = false; return; }
                if (key >= ConsoleKey.A && key <= ConsoleKey.Z && _newFarmName.Length < 24) { _newFarmName += (char)('a' + (int)(key - ConsoleKey.A)); return; }
                if (key == ConsoleKey.Spacebar && _newFarmName.Length < 24) { _newFarmName += " "; return; }
                return;
            }
            if (_screen == FarmScreen.MainMenu)
            {
                if (key == ConsoleKey.Escape) Context?.Exit();
                return;
            }
            if (_screen == FarmScreen.Settings)
            {
                if (key == ConsoleKey.Escape) { _config.SaveSettings(); GoToScreen(_settingsReturn); }
                return;
            }
            if (_screen == FarmScreen.LoadGame)
            {
                if (key == ConsoleKey.Escape) GoToScreen(_loadReturn == FarmScreen.Game ? FarmScreen.Game : FarmScreen.MainMenu);
                return;
            }
            if (_screen == FarmScreen.Credits || _screen == FarmScreen.NewGame)
            {
                if (key == ConsoleKey.Escape) GoToScreen(FarmScreen.MainMenu);
                return;
            }
            if (_screen == FarmScreen.Game || IsGameplayScreen())
            {
                if (key == ConsoleKey.Escape)
                {
                    if (_screen == FarmScreen.Game) { if (_game.World.Paused) _game.Resume(); else _game.Pause(); }
                    else GoToScreen(FarmScreen.Game);
                    return;
                }
                if (_screen != FarmScreen.Game) return;
                if (key == ConsoleKey.Tab) { CycleView(); return; }
                if (key == ConsoleKey.F) { _followVehicle = !_followVehicle; ShowToast(_followVehicle ? "Camera following vehicle." : "Camera free (WASD drives, arrows/right-drag pan).", new Color(158, 212, 255, 255), 1.5f); return; }
                if (key == ConsoleKey.OemPlus || key == ConsoleKey.Add) { _cameraZoom = Math.Min(58f, _cameraZoom * 1.1f); return; }
                if (key == ConsoleKey.OemMinus || key == ConsoleKey.Subtract) { _cameraZoom = Math.Max(14f, _cameraZoom / 1.1f); return; }
                if (key == ConsoleKey.M) { GoToScreen(FarmScreen.Market); return; }
                if (key == ConsoleKey.B) { GoToScreen(FarmScreen.BuildMode); return; }
                if (key == ConsoleKey.V) { GoToScreen(FarmScreen.VehicleShop); return; }
                if (key == ConsoleKey.N) { GoToScreen(FarmScreen.AnimalsUI); return; }
                if (key == ConsoleKey.P) { GoToScreen(FarmScreen.ProductionUI); return; }
                if (key == ConsoleKey.K) { GoToScreen(FarmScreen.WorkersUI); return; }
                if (key == ConsoleKey.C) { GoToScreen(FarmScreen.ContractsUI); return; }
                if (key == ConsoleKey.T) { GoToScreen(FarmScreen.Statistics); return; }
                if (key == ConsoleKey.F5) { SaveSlot(1); return; }
                if (key == ConsoleKey.F9) { LoadSlot(1); return; }
                if (key == ConsoleKey.E)
                {
                    FarmWorld w = _game.World; VehicleInstance v = w.GetVehicle(w.SelectedVehicleId);
                    if (v != null)
                    {
                        ImplementInstance im = VehicleSystem.Attached(w, v);
                        if (im != null) { VehicleSystem.SetWorking(w, v, !im.Working, out string msg); if (!string.IsNullOrEmpty(msg)) ShowToast(msg, new Color(255, 218, 144, 255), 1.6f); }
                        else ShowToast("No implement attached. Press G to attach one.", new Color(255, 170, 90, 255), 1.6f);
                    }
                    return;
                }
                if (key == ConsoleKey.G) { AttachFirstCompatible(); return; }
                if (key == ConsoleKey.R) { RefuelSelected(); return; }
                if (key == ConsoleKey.Q)
                {
                    VehicleInstance v = _game.World.GetVehicle(_game.World.SelectedVehicleId);
                    if (v != null) { VehicleSystem.Detach(_game.World, v, out string msg); if (!string.IsNullOrEmpty(msg)) ShowToast(msg, new Color(232, 240, 250, 255), 1.4f); }
                    return;
                }
                if (key == ConsoleKey.H) { DoQuickHarvest(); return; }
            }
        }

        /// <summary>
        /// Ons the game key released using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            _keysDown.Remove(key);
        }
    }
}
