// --------------------------------------------------------------------------
//  File: CityGame.cs
//  Alis: METROPOLIS - CITY ARCHITECT - root simulation, screens, tools and actions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.CityBuilder
{
    /// <summary>
    ///     Headless root of METROPOLIS: owns every city system, menu/screen state, build tools,
    ///     placement actions, camera interaction, notifications, saves and frame updates.
    /// </summary>
    public sealed class CityGame
    {
        /// <summary>
        /// The city notification
        /// </summary>
        private readonly List<CityNotification> _notifications = new List<CityNotification>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _soundCues = new List<string>();
        /// <summary>
        /// The save manager
        /// </summary>
        private readonly CitySaveManager _saveManager;
        /// <summary>
        /// The main menu
        /// </summary>
        private CityScreen _optionsReturnScreen = CityScreen.MainMenu;
        /// <summary>
        /// The options row
        /// </summary>
        private int _optionsRow;
        /// <summary>
        /// The load slot index
        /// </summary>
        private int _loadSlotIndex;
        /// <summary>
        /// The exit requested
        /// </summary>
        private bool _exitRequested;
        /// <summary>
        /// The visual time
        /// </summary>
        private float _visualTime;
        /// <summary>
        /// The last autosave minute
        /// </summary>
        private double _lastAutosaveMinute;
        /// <summary>
        /// The effect timer
        /// </summary>
        private float _effectTimer;

        /// <summary>
        /// Initializes a new instance of the <see cref="CityGame"/> class
        /// </summary>
        public CityGame()
        {
            Map = new CityMap();
            Camera = new CityCamera();
            Roads = new RoadSystem(Map);
            Zoning = new ZoningSystem(Map);
            Buildings = new BuildingManager(Map);
            Economy = new EconomyManager();
            Placement = new BuildingPlacement(Map, Buildings, Roads, Economy);
            Electricity = new ElectricitySystem();
            Water = new WaterSystem();
            Traffic = new TrafficSystem();
            PublicTransport = new PublicTransport();
            Education = new EducationSystem();
            Healthcare = new HealthcareSystem();
            Police = new PoliceSystem();
            Fire = new FireSystem();
            Parks = new ParkSystem();
            Pollution = new PollutionSystem();
            Weather = new WeatherSystem();
            DayNight = new DayNightCycle();
            Lighting = new LightingSystem();
            Population = new PopulationManager();
            Employment = new EmploymentSystem();
            Happiness = new HappinessSystem();
            Events = new EventSystem();
            Statistics = new StatisticsManager();
            Goals = new GoalSystem();
            Simulation = new SimulationManager(this);
            Time = new TimeManager();
            Settings = new CitySettings();
            Effects = new CityEffects();
            Debug = new CityDebug();
            _saveManager = new CitySaveManager();
            MainMenu = new UiMenu(new[] { "NEW CITY", "LOAD CITY", "OPTIONS", "EXIT" });
            PauseMenu = new UiMenu(new[] { "RESUME", "SAVE", "OPTIONS", "MAIN MENU" });
            SelectedCategory = BuildCategory.Roads;
            ZoneBrushSize = 1;
            ResetSystems(CityConfig.DefaultSeed, CityConfig.DefaultMapWidth, CityConfig.DefaultMapHeight);
            Screen = CityScreen.MainMenu;
        }

        /// <summary>
        /// Gets the value of the map
        /// </summary>
        public CityMap Map { get; }
        /// <summary>
        /// Gets the value of the camera
        /// </summary>
        public CityCamera Camera { get; }
        /// <summary>
        /// Gets the value of the roads
        /// </summary>
        public RoadSystem Roads { get; }
        /// <summary>
        /// Gets the value of the zoning
        /// </summary>
        public ZoningSystem Zoning { get; }
        /// <summary>
        /// Gets the value of the buildings
        /// </summary>
        public BuildingManager Buildings { get; }
        /// <summary>
        /// Gets the value of the placement
        /// </summary>
        public BuildingPlacement Placement { get; }
        /// <summary>
        /// Gets the value of the electricity
        /// </summary>
        public ElectricitySystem Electricity { get; }
        /// <summary>
        /// Gets the value of the water
        /// </summary>
        public WaterSystem Water { get; }
        /// <summary>
        /// Gets the value of the traffic
        /// </summary>
        public TrafficSystem Traffic { get; }
        /// <summary>
        /// Gets the value of the public transport
        /// </summary>
        public PublicTransport PublicTransport { get; }
        /// <summary>
        /// Gets the value of the education
        /// </summary>
        public EducationSystem Education { get; }
        /// <summary>
        /// Gets the value of the healthcare
        /// </summary>
        public HealthcareSystem Healthcare { get; }
        /// <summary>
        /// Gets the value of the police
        /// </summary>
        public PoliceSystem Police { get; }
        /// <summary>
        /// Gets the value of the fire
        /// </summary>
        public FireSystem Fire { get; }
        /// <summary>
        /// Gets the value of the parks
        /// </summary>
        public ParkSystem Parks { get; }
        /// <summary>
        /// Gets the value of the pollution
        /// </summary>
        public PollutionSystem Pollution { get; }
        /// <summary>
        /// Gets the value of the weather
        /// </summary>
        public WeatherSystem Weather { get; }
        /// <summary>
        /// Gets the value of the day night
        /// </summary>
        public DayNightCycle DayNight { get; }
        /// <summary>
        /// Gets the value of the lighting
        /// </summary>
        public LightingSystem Lighting { get; }
        /// <summary>
        /// Gets the value of the population
        /// </summary>
        public PopulationManager Population { get; }
        /// <summary>
        /// Gets the value of the employment
        /// </summary>
        public EmploymentSystem Employment { get; }
        /// <summary>
        /// Gets the value of the happiness
        /// </summary>
        public HappinessSystem Happiness { get; }
        /// <summary>
        /// Gets the value of the time
        /// </summary>
        public TimeManager Time { get; }
        /// <summary>
        /// Gets the value of the economy
        /// </summary>
        public EconomyManager Economy { get; }
        /// <summary>
        /// Gets the value of the events
        /// </summary>
        public EventSystem Events { get; }
        /// <summary>
        /// Gets the value of the statistics
        /// </summary>
        public StatisticsManager Statistics { get; }
        /// <summary>
        /// Gets the value of the goals
        /// </summary>
        public GoalSystem Goals { get; }
        /// <summary>
        /// Gets the value of the simulation
        /// </summary>
        public SimulationManager Simulation { get; }
        /// <summary>
        /// Gets the value of the settings
        /// </summary>
        public CitySettings Settings { get; }
        /// <summary>
        /// Gets the value of the effects
        /// </summary>
        public CityEffects Effects { get; }
        /// <summary>
        /// Gets the value of the debug
        /// </summary>
        public CityDebug Debug { get; }
        /// <summary>
        /// Gets the value of the main menu
        /// </summary>
        public UiMenu MainMenu { get; }
        /// <summary>
        /// Gets the value of the pause menu
        /// </summary>
        public UiMenu PauseMenu { get; }

        /// <summary>
        /// Gets or sets the value of the screen
        /// </summary>
        public CityScreen Screen { get; private set; }
        /// <summary>
        /// Gets the value of the is playing
        /// </summary>
        public bool IsPlaying => Screen == CityScreen.Playing;
        /// <summary>
        /// Gets the value of the is paused
        /// </summary>
        public bool IsPaused => Screen == CityScreen.Paused;
        /// <summary>
        /// Gets the value of the exit requested
        /// </summary>
        public bool ExitRequested => _exitRequested;
        /// <summary>
        /// Gets the value of the debug enabled
        /// </summary>
        public bool DebugEnabled => Debug != null && Debug.Enabled;
        /// <summary>
        /// Gets or sets the value of the active panel
        /// </summary>
        public CityPanel ActivePanel { get; private set; } = CityPanel.None;
        /// <summary>
        /// Gets or sets the value of the current info layer
        /// </summary>
        public InfoLayer CurrentInfoLayer { get; private set; } = InfoLayer.Normal;
        /// <summary>
        /// Gets the value of the notifications
        /// </summary>
        public IReadOnlyList<CityNotification> Notifications => _notifications;
        /// <summary>
        /// Gets the value of the options row index
        /// </summary>
        public int OptionsRowIndex => _optionsRow;
        /// <summary>
        /// Gets the value of the options row count
        /// </summary>
        public int OptionsRowCount => CitySettings.OptionRowCount;
        /// <summary>
        /// Gets the value of the load slot index
        /// </summary>
        public int LoadSlotIndex => _loadSlotIndex;
        /// <summary>
        /// Gets the value of the options return screen
        /// </summary>
        public CityScreen OptionsReturnScreen => _optionsReturnScreen;
        /// <summary>
        /// Gets the value of the visual time
        /// </summary>
        public float VisualTime => _visualTime;
        /// <summary>
        /// Gets the value of the last autosave minute
        /// </summary>
        public double LastAutosaveMinute => _lastAutosaveMinute;
        /// <summary>
        /// Gets or sets the value of the autosave enabled
        /// </summary>
        public bool AutosaveEnabled { get; set; } = true;
        /// <summary>
        /// Gets or sets the value of the autosave interval minutes
        /// </summary>
        public double AutosaveIntervalMinutes { get; set; } = 720.0;
        /// <summary>
        /// Gets or sets the value of the current save slot
        /// </summary>
        public int CurrentSaveSlot { get; set; } = 1;
        /// <summary>
        /// Gets or sets the value of the save directory
        /// </summary>
        public string SaveDirectory
        {
            get => _saveManager.SaveDirectory;
            set => _saveManager.SaveDirectory = value;
        }

        // Build and selection state.
        /// <summary>
        /// Gets or sets the value of the selected category
        /// </summary>
        public BuildCategory SelectedCategory { get; private set; }
        /// <summary>
        /// Gets or sets the value of the tool kind
        /// </summary>
        public BuildToolKind ToolKind { get; private set; } = BuildToolKind.None;
        /// <summary>
        /// Gets or sets the value of the selected build item id
        /// </summary>
        public string SelectedBuildItemId { get; private set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the placement building id
        /// </summary>
        public string PlacementBuildingId { get; private set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the placement road type
        /// </summary>
        public RoadType PlacementRoadType { get; private set; } = RoadType.None;
        /// <summary>
        /// Gets or sets the value of the placement zone type
        /// </summary>
        public ZoneType PlacementZoneType { get; private set; } = ZoneType.None;
        /// <summary>
        /// Gets or sets the value of the zone brush size
        /// </summary>
        public int ZoneBrushSize { get; set; } = 1;
        /// <summary>
        /// Gets or sets the value of the selected building
        /// </summary>
        public Building SelectedBuilding { get; private set; }
        /// <summary>
        /// Gets or sets the value of the hover grid x
        /// </summary>
        public int HoverGridX { get; private set; } = -1;
        /// <summary>
        /// Gets or sets the value of the hover grid y
        /// </summary>
        public int HoverGridY { get; private set; } = -1;
        /// <summary>
        /// Gets or sets the value of the pan input x
        /// </summary>
        public float PanInputX { get; set; }
        /// <summary>
        /// Gets or sets the value of the pan input y
        /// </summary>
        public float PanInputY { get; set; }

        /// <summary>Creates a fresh city on a generated map and starts simulation.</summary>
        public void NewCity(int seed = CityConfig.DefaultSeed, int width = CityConfig.DefaultMapWidth,
            int height = CityConfig.DefaultMapHeight)
        {
            ResetSystems(seed, width, height);
            Screen = CityScreen.Playing;
            ActivePanel = CityPanel.None;
            CurrentInfoLayer = InfoLayer.Normal;
            SelectedBuilding = null;
            ToolKind = BuildToolKind.None;
            SelectedCategory = BuildCategory.Roads;
            SelectedBuildItemId = string.Empty;
            PlacementBuildingId = string.Empty;
            PlacementRoadType = RoadType.None;
            PlacementZoneType = ZoneType.None;
            CancelTool();
            _notifications.Clear();
            Time.Reset();
            Economy.Reset();
            Weather.Reset(seed);
            Events.Reset(seed);
            Fire.Reset(seed);
            Population.Reset(seed);
            Simulation.Reset();
            DaysReset();
            Simulation.ForceUpdateAll();
            Statistics.Capture(this);
            _lastAutosaveMinute = Time.TotalMinutes;
            ShowNotification("WELCOME TO METROPOLIS - zone land, lay roads and power the city", NotificationType.Info, 4.5f);
            QueueSound("ui_click");
        }

        /// <summary>
        /// Dayses the reset
        /// </summary>
        private void DaysReset()
        {
            Time.RestoreTotalMinutes(8.0 * 60.0);
            DayNight.Update(Time);
            Lighting.Update(this);
        }

        /// <summary>
        /// Resets the systems using the specified seed
        /// </summary>
        /// <param name="seed">The seed</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        private void ResetSystems(int seed, int width, int height)
        {
            Map.Generate(seed, width, height);
            Roads.UpdateAllConnections();
            Buildings.Clear();
            Electricity.Reset();
            Water.Reset();
            Traffic.Reset(seed);
            PublicTransport.Reset();
            Education.Reset();
            Healthcare.Reset();
            Police.Reset();
            Fire.Reset(seed);
            Parks.Reset();
            Pollution.Reset(Map.Width, Map.Height);
            DayNight.Update(Time);
            Lighting.Update(this);
            Employment.Reset();
            Happiness.Reset(Map);
            Statistics.Reset();
            Goals.Reset();
            Weather.Reset(seed);
            Events.Reset(seed);
            Camera.Configure(Map);
            _lastAutosaveMinute = Time.TotalMinutes;
            _notifications.Clear();
            _soundCues.Clear();
            _effectTimer = 0f;
            SelectedBuilding = null;
            ActivePanel = CityPanel.None;
            CurrentInfoLayer = InfoLayer.Normal;
            ToolKind = BuildToolKind.None;
            _exitRequested = false;
        }

        /// <summary>Main per-frame update for simulation, camera, notifications and effects.</summary>
        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime))
            {
                return;
            }

            float dt = Math.Min(deltaTime, 0.1f);
            _visualTime += dt;
            UpdateNotifications(dt);
            Effects.Update(dt);
            if (Screen == CityScreen.Playing)
            {
                Camera.Update(dt, PanInputX, PanInputY);
                Simulation.Update(dt);
                UpdateAmbientEffects(dt);
            }
            else
            {
                Camera.Update(dt, PanInputX, PanInputY);
                if (Screen == CityScreen.Paused || Screen == CityScreen.Options || Screen == CityScreen.LoadGame)
                {
                    // Overlays still show the city but simulation stays frozen.
                }
            }

            if (Screen == CityScreen.Playing && Time.Speed == GameSpeed.Paused)
            {
                Effects.Update(0f);
            }
        }

        /// <summary>
        /// Updates the notifications using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateNotifications(float dt)
        {
            for (int i = _notifications.Count - 1; i >= 0; i--)
            {
                _notifications[i].RemainingSeconds -= dt;
                if (_notifications[i].RemainingSeconds <= 0f)
                {
                    _notifications.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Updates the ambient effects using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateAmbientEffects(float dt)
        {
            if (Effects == null || Map == null)
            {
                return;
            }

            if (Time.Speed == GameSpeed.Paused)
            {
                return;
            }

            float simDt = dt * Time.SpeedMultiplier;
            _effectTimer -= simDt;
            if (_effectTimer > 0f)
            {
                return;
            }

            _effectTimer = 0.35f;
            for (int i = 0; i < Buildings.Count; i++)
            {
                Building b = Buildings.Buildings[i];
                if (!b.IsOperational)
                {
                    continue;
                }

                if (b.Definition.PollutionAir >= 8 && Camera.IsPointVisible(b.CenterWorld, 160f))
                {
                    Effects.IndustrialSmoke(b.CenterWorld.X, b.CenterWorld.Y - 24f - b.Level * 5f,
                        0.7f + b.Definition.PollutionAir / 60f);
                }
            }

            if (Weather != null && Weather.IsRaining && Camera != null)
            {
                int drops = Weather.Current == WeatherType.Storm ? 6 : 3;
                for (int i = 0; i < drops; i++)
                {
                    float rx = Camera.Position.X + ((VisualTime * 131f + i * 173f) % 1f - 0.5f) * Camera.VisibleWidth;
                    float ry = Camera.Position.Y + Camera.VisibleHeight * 0.35f;
                    Effects.RainSplash(rx, ry, Weather.RainIntensity);
                }
            }
        }

        /// <summary>Shows a HUD notification (bounded list).</summary>
        public void ShowNotification(string text, NotificationType type = NotificationType.Info, float seconds = 2.8f)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            for (int i = 0; i < _notifications.Count; i++)
            {
                if (_notifications[i].Text == text)
                {
                    _notifications[i].RemainingSeconds = Math.Max(_notifications[i].RemainingSeconds, seconds);
                    _notifications[i].Type = type;
                    return;
                }
            }

            _notifications.Add(new CityNotification
            {
                Text = text,
                Type = type,
                RemainingSeconds = Math.Max(0.5f, seconds),
                DurationSeconds = Math.Max(0.5f, seconds)
            });
            while (_notifications.Count > CityConfig.MaxNotifications)
            {
                _notifications.RemoveAt(0);
            }
        }

        /// <summary>Queues a sound cue for the director/audio facade.</summary>
        public void QueueSound(string cue)
        {
            if (string.IsNullOrEmpty(cue))
            {
                return;
            }

            if (_soundCues.Count >= 64)
            {
                _soundCues.RemoveAt(0);
            }

            _soundCues.Add(cue);
        }

        /// <summary>Drains pending sound cues.</summary>
        public List<string> DrainSoundCues()
        {
            List<string> copy = new List<string>(_soundCues);
            _soundCues.Clear();
            return copy;
        }

        /// <summary>Requests application exit.</summary>
        public void RequestExit()
        {
            _exitRequested = true;
        }

        /// <summary>Pauses gameplay with the pause menu.</summary>
        public void Pause()
        {
            if (Screen == CityScreen.Playing)
            {
                Screen = CityScreen.Paused;
                PauseMenu.Select(0);
                ActivePanel = CityPanel.None;
                QueueSound("ui_click");
            }
        }

        /// <summary>Resumes gameplay from pause or options.</summary>
        public void Resume()
        {
            if (Screen == CityScreen.Paused || Screen == CityScreen.Options || Screen == CityScreen.LoadGame)
            {
                Screen = CityScreen.Playing;
                QueueSound("ui_click");
            }
        }

        /// <summary>Returns to main menu (presentation background remains while simulation stops).</summary>
        public void ReturnToMenu()
        {
            Screen = CityScreen.MainMenu;
            ActivePanel = CityPanel.None;
            MainMenu.Select(0);
            CancelTool();
            SelectedBuilding = null;
            QueueSound("ui_click");
        }

        /// <summary>Opens options from a parent screen.</summary>
        public void OpenOptions(CityScreen returnScreen)
        {
            _optionsReturnScreen = returnScreen == CityScreen.Options ? CityScreen.MainMenu : returnScreen;
            Screen = CityScreen.Options;
            _optionsRow = 0;
            QueueSound("ui_click");
        }

        /// <summary>Closes options returning to parent screen.</summary>
        public void CloseOptions()
        {
            Screen = _optionsReturnScreen;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Moves the options row using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        public void MoveOptionsRow(int delta)
        {
            int next = (_optionsRow + delta) % OptionsRowCount;
            if (next < 0) next += OptionsRowCount;
            _optionsRow = next;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Selects the options row using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        public void SelectOptionsRow(int row) => _optionsRow = CityConfig.ClampInt(row, 0, OptionsRowCount - 1);

        /// <summary>
        /// Adjusts the option using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        /// <param name="delta">The delta</param>
        public void AdjustOption(int row, float delta)
        {
            if (row >= 0 && row <= 2)
            {
                Settings.Adjust(row, delta);
                QueueSound("ui_click");
            }
        }

        /// <summary>
        /// Activates the options row
        /// </summary>
        public void ActivateOptionsRow()
        {
            if (_optionsRow == 3)
            {
                CloseOptions();
            }
        }

        /// <summary>
        /// Navigates the menu using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        public void NavigateMenu(int delta)
        {
            UiMenu menu = ActiveMenu();
            if (menu != null)
            {
                menu.MoveSelection(delta);
                QueueSound("ui_click");
            }
        }

        /// <summary>
        /// Actives the menu
        /// </summary>
        /// <returns>The ui menu</returns>
        public UiMenu ActiveMenu()
        {
            if (Screen == CityScreen.MainMenu) return MainMenu;
            if (Screen == CityScreen.Paused) return PauseMenu;
            return null;
        }

        /// <summary>
        /// Menus the activate
        /// </summary>
        public void MenuActivate()
        {
            if (Screen == CityScreen.Options)
            {
                ActivateOptionsRow();
                return;
            }

            if (Screen == CityScreen.LoadGame)
            {
                ConfirmLoadSlot();
                return;
            }

            UiMenu menu = ActiveMenu();
            if (menu == null)
            {
                return;
            }

            string item = menu.SelectedItem;
            if (Screen == CityScreen.MainMenu)
            {
                if (item == "NEW CITY")
                {
                    NewCity();
                }
                else if (item == "LOAD CITY")
                {
                    OpenLoadGame();
                }
                else if (item == "OPTIONS")
                {
                    OpenOptions(CityScreen.MainMenu);
                }
                else if (item == "EXIT")
                {
                    RequestExit();
                }
            }
            else if (Screen == CityScreen.Paused)
            {
                if (item == "RESUME")
                {
                    Resume();
                }
                else if (item == "SAVE")
                {
                    SaveSlot(CurrentSaveSlot);
                    ShowNotification("CITY SAVED TO SLOT " + CurrentSaveSlot, NotificationType.Positive, 2.5f);
                    SaveSlot(0);
                    QueueSound("ui_click");
                    Resume();
                }
                else if (item == "OPTIONS")
                {
                    OpenOptions(CityScreen.Paused);
                }
                else if (item == "MAIN MENU")
                {
                    Autosave();
                    ReturnToMenu();
                }
            }
        }

        /// <summary>
        /// Menus the back
        /// </summary>
        public void MenuBack()
        {
            switch (Screen)
            {
                case CityScreen.MainMenu:
                    RequestExit();
                    break;
                case CityScreen.Paused:
                    Resume();
                    break;
                case CityScreen.Options:
                    CloseOptions();
                    break;
                case CityScreen.LoadGame:
                    Screen = CityScreen.MainMenu;
                    MainMenu.Select(0);
                    QueueSound("ui_click");
                    break;
            }
        }

        /// <summary>
        /// Opens the load game
        /// </summary>
        public void OpenLoadGame()
        {
            Screen = CityScreen.LoadGame;
            _loadSlotIndex = 0;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Moves the load slot using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        public void MoveLoadSlot(int delta)
        {
            int count = CitySaveManager.MaxSlot + 1;
            int next = (_loadSlotIndex + delta) % count;
            if (next < 0) next += count;
            _loadSlotIndex = next;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Selects the load slot using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        public void SelectLoadSlot(int index) => _loadSlotIndex = CityConfig.ClampInt(index, 0, CitySaveManager.MaxSlot);

        /// <summary>
        /// Confirms the load slot
        /// </summary>
        /// <returns>The bool</returns>
        public bool ConfirmLoadSlot()
        {
            if (LoadSlot(_loadSlotIndex))
            {
                QueueSound("ui_click");
                return true;
            }

            ShowNotification("EMPTY OR INVALID SAVE SLOT", NotificationType.Warning, 2.5f);
            QueueSound("ui_deny");
            return false;
        }

        /// <summary>Returns save slot display metadata or null.</summary>
        public CitySaveInfo GetSaveInfo(int slot)
        {
            return _saveManager.GetInfo(slot);
        }

        /// <summary>Saves the running city to a slot (0 autosave, 1-3 manual).</summary>
        public bool SaveSlot(int slot)
        {
            if (Map == null || Buildings == null)
            {
                return false;
            }

            string text = CitySerializer.Serialize(this);
            bool saved = _saveManager.WriteSlot(slot, text);
            if (saved && slot > 0)
            {
                CurrentSaveSlot = slot;
            }

            return saved;
        }

        /// <summary>Writes the autosave slot.</summary>
        public bool Autosave()
        {
            if (!AutosaveEnabled)
            {
                return false;
            }

            bool saved = SaveSlot(0);
            _lastAutosaveMinute = Time.TotalMinutes;
            return saved;
        }

        /// <summary>Loads a saved city slot.</summary>
        public bool LoadSlot(int slot)
        {
            string text = _saveManager.ReadSlot(slot);
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            bool loaded = CitySerializer.Deserialize(this, text);
            if (loaded)
            {
                CurrentSaveSlot = slot;
                Screen = CityScreen.Playing;
                ActivePanel = CityPanel.None;
                _lastAutosaveMinute = Time.TotalMinutes;
                QueueSound("ui_click");
            }

            return loaded;
        }

        /// <summary>Deletes a save slot.</summary>
        public bool DeleteSlot(int slot)
        {
            return _saveManager.DeleteSlot(slot);
        }

        /// <summary>Called by the simulation scheduler to trigger periodic autosaves.</summary>
        public void MaybeAutosave()
        {
            if (!AutosaveEnabled || Screen != CityScreen.Playing)
            {
                return;
            }

            if (Time.TotalMinutes - _lastAutosaveMinute >= AutosaveIntervalMinutes)
            {
                Autosave();
            }
        }

        // ------------------------------------------------------------------
        // Build categories, menus and tools
        // ------------------------------------------------------------------

        /// <summary>Selects a build bar category.</summary>
        public void SelectCategory(BuildCategory category)
        {
            SelectedCategory = category;
            QueueSound("ui_click");
        }

        /// <summary>Returns build bar items for the active category.</summary>
        public List<BuildMenuItem> GetBuildMenuItems()
        {
            return GetBuildMenuItems(SelectedCategory);
        }

        /// <summary>Returns build bar items for a category including zone/demolish tools.</summary>
        public List<BuildMenuItem> GetBuildMenuItems(BuildCategory category)
        {
            List<BuildMenuItem> items = new List<BuildMenuItem>();
            if (category == BuildCategory.Roads)
            {
                for (int i = 0; i < RoadCatalog.All.Count; i++)
                {
                    RoadDefinition r = RoadCatalog.All[i];
                    items.Add(new BuildMenuItem
                    {
                        Id = r.Id,
                        DisplayName = r.Name,
                        Cost = r.Cost,
                        Kind = BuildToolKind.Road,
                        IconResource = r.SpriteForMask(5),
                        Description = r.Description
                    });
                }

                items.Add(new BuildMenuItem
                {
                    Id = "DEMOLISH",
                    DisplayName = "Demolish",
                    Cost = 0,
                    Kind = BuildToolKind.Demolish,
                    IconResource = "UI/icon_demolish.bmp",
                    Description = "Remove a building or road and recover part of its value."
                });
                return items;
            }

            if (category == BuildCategory.Residential)
            {
                items.Add(new BuildMenuItem
                {
                    Id = "ZONE_Residential",
                    DisplayName = "Zone: Residential",
                    Cost = 0,
                    Kind = BuildToolKind.Zone,
                    IconResource = "UI/icon_zone_residential.bmp",
                    Description = "Paint residential zones for private housing growth."
                });
            }
            else if (category == BuildCategory.Commercial)
            {
                items.Add(new BuildMenuItem
                {
                    Id = "ZONE_Commercial",
                    DisplayName = "Zone: Commercial",
                    Cost = 0,
                    Kind = BuildToolKind.Zone,
                    IconResource = "UI/icon_zone_commercial.bmp",
                    Description = "Paint commercial zones for shops and offices."
                });
            }
            else if (category == BuildCategory.Industrial)
            {
                items.Add(new BuildMenuItem
                {
                    Id = "ZONE_Industrial",
                    DisplayName = "Zone: Industrial",
                    Cost = 0,
                    Kind = BuildToolKind.Zone,
                    IconResource = "UI/icon_zone_industrial.bmp",
                    Description = "Paint industrial zones for factories and utilities."
                });
            }

            BuildingCategory targetCategory = category == BuildCategory.Residential ? BuildingCategory.Residential :
                category == BuildCategory.Commercial ? BuildingCategory.Commercial :
                category == BuildCategory.Industrial ? BuildingCategory.Industrial :
                category == BuildCategory.Services ? BuildingCategory.Services : BuildingCategory.Decoration;
            List<BuildingDefinition> defs = BuildingDatabase.ByCategory(targetCategory);
            for (int i = 0; i < defs.Count; i++)
            {
                BuildingDefinition def = defs[i];
                items.Add(new BuildMenuItem
                {
                    Id = def.Id,
                    DisplayName = def.Name,
                    Cost = def.Cost,
                    Kind = BuildToolKind.Building,
                    IconResource = def.SpriteResource,
                    Description = def.Description
                });
            }

            return items;
        }

        /// <summary>Selects a build bar item by id within the active category.</summary>
        public bool SelectBuildMenuItem(string itemId)
        {
            List<BuildMenuItem> items = GetBuildMenuItems();
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i].Id, itemId, StringComparison.OrdinalIgnoreCase))
                {
                    return SelectBuildMenuItem(items[i]);
                }
            }

            return false;
        }

        /// <summary>Activates a build menu item as the current tool.</summary>
        public bool SelectBuildMenuItem(BuildMenuItem item)
        {
            if (item == null)
            {
                return false;
            }

            SelectedBuildItemId = item.Id;
            if (item.Kind == BuildToolKind.Building)
            {
                PlacementBuildingId = item.Id;
                ToolKind = BuildToolKind.Building;
                PlacementRoadType = RoadType.None;
                PlacementZoneType = ZoneType.None;
            }
            else if (item.Kind == BuildToolKind.Road)
            {
                RoadDefinition def = RoadCatalog.GetById(item.Id);
                if (def == null) return false;
                PlacementRoadType = def.Type;
                ToolKind = BuildToolKind.Road;
                PlacementBuildingId = string.Empty;
            }
            else if (item.Kind == BuildToolKind.Zone)
            {
                if (item.Id.EndsWith("Residential", StringComparison.OrdinalIgnoreCase)) PlacementZoneType = ZoneType.Residential;
                else if (item.Id.EndsWith("Commercial", StringComparison.OrdinalIgnoreCase)) PlacementZoneType = ZoneType.Commercial;
                else PlacementZoneType = ZoneType.Industrial;
                ToolKind = BuildToolKind.Zone;
                PlacementBuildingId = string.Empty;
            }
            else if (item.Kind == BuildToolKind.Demolish)
            {
                ToolKind = BuildToolKind.Demolish;
                PlacementBuildingId = string.Empty;
            }

            SelectedBuilding = null;
            QueueSound("ui_click");
            return true;
        }

        /// <summary>
        /// Selects the building tool using the specified definition id
        /// </summary>
        /// <param name="definitionId">The definition id</param>
        public void SelectBuildingTool(string definitionId)
        {
            BuildingDefinition def = BuildingDatabase.Get(definitionId);
            if (def == null) return;
            SelectedCategory = CategoryForBuilding(def.Category);
            PlacementBuildingId = def.Id;
            SelectedBuildItemId = def.Id;
            ToolKind = BuildToolKind.Building;
            PlacementRoadType = RoadType.None;
            PlacementZoneType = ZoneType.None;
            SelectedBuilding = null;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Selects the road tool using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        public void SelectRoadTool(RoadType type)
        {
            if (type == RoadType.None) return;
            RoadDefinition def = RoadCatalog.Get(type);
            if (def == null) return;
            SelectedCategory = BuildCategory.Roads;
            PlacementRoadType = type;
            PlacementBuildingId = string.Empty;
            SelectedBuildItemId = def.Id;
            ToolKind = BuildToolKind.Road;
            SelectedBuilding = null;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Selects the zone tool using the specified zone
        /// </summary>
        /// <param name="zone">The zone</param>
        public void SelectZoneTool(ZoneType zone)
        {
            SelectedCategory = zone == ZoneType.Residential ? BuildCategory.Residential :
                zone == ZoneType.Commercial ? BuildCategory.Commercial :
                zone == ZoneType.Industrial ? BuildCategory.Industrial : BuildCategory.Roads;
            PlacementZoneType = zone;
            PlacementBuildingId = string.Empty;
            SelectedBuildItemId = "ZONE_" + zone;
            ToolKind = zone == ZoneType.None ? BuildToolKind.None : BuildToolKind.Zone;
            SelectedBuilding = null;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Selects the demolish tool
        /// </summary>
        public void SelectDemolishTool()
        {
            SelectedCategory = BuildCategory.Roads;
            SelectedBuildItemId = "DEMOLISH";
            PlacementBuildingId = string.Empty;
            PlacementRoadType = RoadType.None;
            PlacementZoneType = ZoneType.None;
            ToolKind = BuildToolKind.Demolish;
            SelectedBuilding = null;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Cancels the tool
        /// </summary>
        public void CancelTool()
        {
            ToolKind = BuildToolKind.None;
            SelectedBuildItemId = string.Empty;
            PlacementBuildingId = string.Empty;
            PlacementRoadType = RoadType.None;
            PlacementZoneType = ZoneType.None;
        }

        /// <summary>Checks the current tool preview at a grid cell.</summary>
        public PlacementCheck GetPlacementCheck(int gx, int gy)
        {
            if (ToolKind == BuildToolKind.Building && !string.IsNullOrEmpty(PlacementBuildingId))
            {
                return Placement.Check(this, PlacementBuildingId, gx, gy);
            }

            if (ToolKind == BuildToolKind.Road && PlacementRoadType != RoadType.None)
            {
                RoadDefinition def = RoadCatalog.Get(PlacementRoadType);
                PlacementCheck check = new PlacementCheck
                {
                    Kind = BuildToolKind.Road,
                    Id = def?.Id ?? string.Empty,
                    DisplayName = def?.Name ?? "Road",
                    OriginX = gx,
                    OriginY = gy,
                    Width = 1,
                    Height = 1,
                    Cost = def != null ? def.Cost : 0,
                    SpriteResource = def != null ? def.SpriteForMask(5) : string.Empty
                };
                bool canPlace = Roads.CanPlaceRoad(gx, gy, PlacementRoadType, out string reason);
                if (!canPlace)
                {
                    check.Status = PlacementStatus.Invalid;
                    check.Reason = reason;
                }
                else if (Economy.Money < check.Cost)
                {
                    check.Status = PlacementStatus.Invalid;
                    check.Reason = "Not enough money";
                }
                else
                {
                    check.Status = PlacementStatus.Valid;
                    check.Reason = "Ready to build road";
                }

                return check;
            }

            if (ToolKind == BuildToolKind.Zone && PlacementZoneType != ZoneType.None)
            {
                int size = CityConfig.ClampInt(ZoneBrushSize, 1, 6);
                PlacementCheck check = new PlacementCheck
                {
                    Kind = BuildToolKind.Zone,
                    Id = "ZONE_" + PlacementZoneType,
                    DisplayName = "Zone " + PlacementZoneType,
                    OriginX = gx,
                    OriginY = gy,
                    Width = size,
                    Height = size,
                    Cost = 0,
                    Status = PlacementStatus.Valid,
                    Reason = "Paint " + PlacementZoneType + " zone"
                };
                for (int y = gy; y < gy + size; y++)
                {
                    for (int x = gx; x < gx + size; x++)
                    {
                        CityCell cell = Map.GetCellOrNull(x, y);
                        if (cell == null || !cell.IsLand)
                        {
                            check.Status = PlacementStatus.Invalid;
                            check.Reason = "Cannot zone water or outside map";
                            return check;
                        }

                        if (cell.Occupied || cell.Road != RoadType.None)
                        {
                            check.Status = PlacementStatus.Invalid;
                            check.Reason = "Zone blocked by road or building";
                            return check;
                        }
                    }
                }

                return check;
            }

            if (ToolKind == BuildToolKind.Demolish)
            {
                PlacementCheck check = new PlacementCheck
                {
                    Kind = BuildToolKind.Demolish,
                    Id = "DEMOLISH",
                    DisplayName = "Demolish",
                    OriginX = gx,
                    OriginY = gy,
                    Width = 1,
                    Height = 1,
                    Status = PlacementStatus.Invalid,
                    Reason = "Nothing to demolish"
                };
                Building b = Buildings.GetAt(gx, gy);
                if (b != null)
                {
                    check.Status = PlacementStatus.Valid;
                    check.Reason = "Demolish " + b.Definition.Name;
                    check.Cost = 0;
                    return check;
                }

                CityCell cell = Map.GetCellOrNull(gx, gy);
                if (cell != null && cell.Road != RoadType.None)
                {
                    check.Status = PlacementStatus.Valid;
                    check.Reason = "Remove road";
                }

                return check;
            }

            return null;
        }

        /// <summary>Handles a primary click on the world grid using the current tool or selection.</summary>
        public PlacementResult ClickCell(int gx, int gy)
        {
            HoverGridX = gx;
            HoverGridY = gy;
            PlacementResult result = new PlacementResult();
            if (Screen != CityScreen.Playing || !Map.InBounds(gx, gy))
            {
                result.Reason = "No active city cell";
                return result;
            }

            switch (ToolKind)
            {
                case BuildToolKind.Building:
                    return TryPlaceBuildingAt(PlacementBuildingId, gx, gy);
                case BuildToolKind.Road:
                    return TryBuildRoad(PlacementRoadType, gx, gy);
                case BuildToolKind.Zone:
                    return PaintZoneAt(PlacementZoneType, gx, gy, ZoneBrushSize);
                case BuildToolKind.Demolish:
                    return DemolishAt(gx, gy);
                default:
                    SelectBuildingAt(gx, gy);
                    result.Success = SelectedBuilding != null;
                    result.Building = SelectedBuilding;
                    result.Reason = result.Success ? "Selected" : "No building";
                    return result;
            }
        }

        /// <summary>
        /// Updates the hover cell using the specified gx
        /// </summary>
        /// <param name="gx">The gx</param>
        /// <param name="gy">The gy</param>
        public void UpdateHoverCell(int gx, int gy)
        {
            HoverGridX = gx;
            HoverGridY = gy;
        }

        /// <summary>Places a building directly using its definition id.</summary>
        public PlacementResult TryPlaceBuildingAt(string definitionId, int originX, int originY)
        {
            PlacementResult result = Placement.TryPlace(this, definitionId, originX, originY, true);
            if (!result.Success)
            {
                ShowNotification(result.Reason, NotificationType.Warning, 1.8f);
                QueueSound("ui_deny");
                return result;
            }

            Building building = result.Building;
            QueueSound("build");
            ShowNotification("Built " + building.Definition.Name + "  -$" + result.Cost, NotificationType.Positive, 2.2f);
            Effects.ConstructionDust(building.CenterWorld.X, building.CenterWorld.Y - 8f, 1f);
            Effects.BuildSparkle(building.CenterWorld.X, building.CenterWorld.Y - 10f, new Color(255, 224, 140, 255));
            Simulation.RefreshInfrastructureAndServices();
            Goals.Evaluate(this);
            return result;
        }

        /// <summary>Builds a road cell, charging its catalog cost.</summary>
        public PlacementResult TryBuildRoad(RoadType type, int x, int y)
        {
            PlacementResult result = new PlacementResult();
            if (type == RoadType.None)
            {
                result.Reason = "No road selected";
                return result;
            }

            if (!Roads.CanPlaceRoad(x, y, type, out string reason))
            {
                result.Reason = reason;
                ShowNotification(reason, NotificationType.Warning, 1.6f);
                QueueSound("ui_deny");
                return result;
            }

            RoadDefinition def = RoadCatalog.Get(type);
            if (def == null || !Economy.Charge(def.Cost))
            {
                result.Reason = "Not enough money";
                ShowNotification("NOT ENOUGH MONEY", NotificationType.Warning, 1.8f);
                QueueSound("ui_deny");
                return result;
            }

            Roads.PlaceRoad(x, y, type);
            result.Success = true;
            result.Cost = def.Cost;
            result.Reason = "Road built";
            QueueSound("road");
            Vector2F roadWorld = IsoMath.GridToWorld(x, y);
            Effects.ConstructionDust(roadWorld.X, roadWorld.Y, 0.6f);
            Effects.BuildSparkle(roadWorld.X, roadWorld.Y - 4f, new Color(196, 214, 230, 255));
            Simulation.RefreshInfrastructureAndServices();
            Goals.Evaluate(this);
            return result;
        }

        /// <summary>Paints a zoning brush area.</summary>
        public PlacementResult PaintZoneAt(ZoneType zone, int originX, int originY, int brushSize)
        {
            PlacementResult result = new PlacementResult();
            if (zone == ZoneType.None)
            {
                result.Reason = "No zone selected";
                return result;
            }

            int size = CityConfig.ClampInt(brushSize <= 0 ? ZoneBrushSize : brushSize, 1, 6);
            int painted = 0;
            for (int y = originY; y < originY + size; y++)
            {
                for (int x = originX; x < originX + size; x++)
                {
                    if (Zoning.CanZone(x, y, out _))
                    {
                        painted++;
                    }
                }
            }

            if (painted == 0)
            {
                result.Reason = "No cells can be zoned here";
                QueueSound("ui_deny");
                return result;
            }

            Zoning.PaintArea(zone, originX, originY, size);
            result.Success = true;
            result.Reason = "Zone painted";
            QueueSound("zone");
            Vector2F zoneWorld = IsoMath.GridToWorld(originX + size * 0.5f, originY + size * 0.5f);
            Effects.BuildSparkle(zoneWorld.X, zoneWorld.Y, new Color(144, 232, 176, 255));
            Simulation.RefreshInfrastructureAndServices();
            return result;
        }

        /// <summary>Demolishes a building or removes a road cell.</summary>
        public PlacementResult DemolishAt(int x, int y)
        {
            Building b = Buildings.GetAt(x, y);
            if (b != null)
            {
                PlacementResult result = Placement.TryDemolish(this, b);
                if (result.Success)
                {
                    ShowNotification("Demolished " + b.Definition.Name + "  +$" + result.Refund,
                        NotificationType.Info, 2.2f);
                }

                return result;
            }

            CityCell cell = Map.GetCellOrNull(x, y);
            if (cell != null && cell.Road != RoadType.None)
            {
                RoadDefinition def = RoadCatalog.Get(cell.Road);
                int refund = def != null ? (int)Math.Round(def.Cost * CityConfig.DemolishRefundRate) : 0;
                Roads.RemoveRoad(x, y);
                Economy.AddMoney(refund);
                QueueSound("demolish");
                Vector2F removedWorld = IsoMath.GridToWorld(x, y);
                Effects.DemolitionDebris(removedWorld.X, removedWorld.Y, 0.8f);
                Simulation.RefreshInfrastructureAndServices();
                return new PlacementResult { Success = true, Refund = refund, Reason = "Road removed" };
            }

            return new PlacementResult { Success = false, Reason = "Nothing to demolish" };
        }

        /// <summary>Selects a building at a cell for the info panel.</summary>
        public bool SelectBuildingAt(int x, int y)
        {
            Building b = Buildings.GetAt(x, y);
            SelectedBuilding = b;
            if (b != null)
            {
                QueueSound("select");
            }

            return b != null;
        }

        /// <summary>
        /// Clears the selection
        /// </summary>
        public void ClearSelection()
        {
            SelectedBuilding = null;
        }

        /// <summary>
        /// Tries the upgrade selected
        /// </summary>
        /// <returns>The result</returns>
        public PlacementResult TryUpgradeSelected()
        {
            if (SelectedBuilding == null)
            {
                return new PlacementResult { Reason = "No building selected" };
            }

            PlacementResult result = Placement.TryUpgrade(this, SelectedBuilding);
            if (result.Success)
            {
                QueueSound("upgrade");
                ShowNotification("Upgrading " + SelectedBuilding.Definition.Name + "  -$" + result.Cost,
                    NotificationType.Info, 2.2f);
                Effects.ConstructionDust(SelectedBuilding.CenterWorld.X, SelectedBuilding.CenterWorld.Y - 6f, 1f);
                Effects.BuildSparkle(SelectedBuilding.CenterWorld.X, SelectedBuilding.CenterWorld.Y - 12f,
                    new Color(255, 210, 116, 255));
                Simulation.RefreshInfrastructureAndServices();
            }
            else
            {
                QueueSound("ui_deny");
                ShowNotification(result.Reason, NotificationType.Warning, 1.6f);
            }

            return result;
        }

        /// <summary>
        /// Toggles the selected enabled
        /// </summary>
        /// <returns>The bool</returns>
        public bool ToggleSelectedEnabled()
        {
            if (SelectedBuilding == null || SelectedBuilding.State == BuildingState.Destroyed)
            {
                return false;
            }

            SelectedBuilding.Enabled = !SelectedBuilding.Enabled;
            ShowNotification(SelectedBuilding.Definition.Name + (SelectedBuilding.Enabled ? " enabled" : " disabled"),
                NotificationType.Info, 1.8f);
            QueueSound("ui_click");
            Simulation.RefreshInfrastructureAndServices();
            return true;
        }

        /// <summary>
        /// Tries the demolish selected
        /// </summary>
        /// <returns>The result</returns>
        public PlacementResult TryDemolishSelected()
        {
            if (SelectedBuilding == null)
            {
                return new PlacementResult { Reason = "No building selected" };
            }

            PlacementResult result = Placement.TryDemolish(this, SelectedBuilding);
            if (result.Success)
            {
                QueueSound("demolish");
                SelectedBuilding = null;
                Simulation.RefreshInfrastructureAndServices();
            }

            return result;
        }

        /// <summary>
        /// Tries the repair selected
        /// </summary>
        /// <returns>The bool</returns>
        public bool TryRepairSelected()
        {
            if (SelectedBuilding == null || SelectedBuilding.State != BuildingState.Damaged)
            {
                return false;
            }

            int cost = Math.Max(100, (int)(SelectedBuilding.Definition.Cost * 0.25f));
            if (!Economy.Charge(cost))
            {
                ShowNotification("NOT ENOUGH MONEY FOR REPAIR", NotificationType.Warning, 1.8f);
                QueueSound("ui_deny");
                return false;
            }

            SelectedBuilding.Repair();
            ShowNotification("Repaired " + SelectedBuilding.Definition.Name + "  -$" + cost, NotificationType.Positive, 2f);
            QueueSound("build");
            Effects.BuildSparkle(SelectedBuilding.CenterWorld.X, SelectedBuilding.CenterWorld.Y - 8f,
                new Color(164, 236, 190, 255));
            Simulation.RefreshInfrastructureAndServices();
            return true;
        }

        /// <summary>Called by placement demolition to clear selection and notify systems.</summary>
        public void OnBuildingRemoved(Building building)
        {
            if (building == null)
            {
                return;
            }

            if (SelectedBuilding == building)
            {
                SelectedBuilding = null;
            }

            QueueSound("demolish");
            Effects.DemolitionDebris(building.CenterWorld.X, building.CenterWorld.Y, 1f);
            Simulation.RefreshInfrastructureAndServices();
        }

        /// <summary>
        /// Opens the panel using the specified panel
        /// </summary>
        /// <param name="panel">The panel</param>
        public void OpenPanel(CityPanel panel)
        {
            ActivePanel = panel;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Toggles the panel using the specified panel
        /// </summary>
        /// <param name="panel">The panel</param>
        public void TogglePanel(CityPanel panel)
        {
            ActivePanel = ActivePanel == panel ? CityPanel.None : panel;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Closes the panel
        /// </summary>
        public void ClosePanel()
        {
            ActivePanel = CityPanel.None;
        }

        /// <summary>
        /// Sets the info layer using the specified layer
        /// </summary>
        /// <param name="layer">The layer</param>
        public void SetInfoLayer(InfoLayer layer)
        {
            CurrentInfoLayer = layer;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Cycles the info layer using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        public void CycleInfoLayer(int delta = 1)
        {
            int count = Enum.GetValues(typeof(InfoLayer)).Length;
            int next = ((int)CurrentInfoLayer + delta) % count;
            if (next < 0) next += count;
            CurrentInfoLayer = (InfoLayer)next;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Sets the speed using the specified speed
        /// </summary>
        /// <param name="speed">The speed</param>
        public void SetSpeed(GameSpeed speed)
        {
            Time.SetSpeed(speed);
            QueueSound("ui_click");
        }

        /// <summary>
        /// Toggles the simulation pause
        /// </summary>
        public void ToggleSimulationPause()
        {
            if (Time.Speed == GameSpeed.Paused)
            {
                Time.SetSpeed(GameSpeed.Normal);
            }
            else
            {
                Time.SetSpeed(GameSpeed.Paused);
            }

            QueueSound("ui_click");
        }

        /// <summary>
        /// Cycles the speed
        /// </summary>
        public void CycleSpeed()
        {
            switch (Time.Speed)
            {
                case GameSpeed.Paused: Time.SetSpeed(GameSpeed.Normal); break;
                case GameSpeed.Normal: Time.SetSpeed(GameSpeed.Fast); break;
                case GameSpeed.Fast: Time.SetSpeed(GameSpeed.VeryFast); break;
                default: Time.SetSpeed(GameSpeed.Paused); break;
            }

            QueueSound("ui_click");
        }

        /// <summary>Pans the camera by screen-relative world offset.</summary>
        public void PanCamera(float dx, float dy)
        {
            Camera.PanWorld(dx, dy);
        }

        /// <summary>Zooms the camera by steps.</summary>
        public void ZoomCamera(float steps)
        {
            Camera.ZoomBy(steps);
        }

        /// <summary>
        /// Focuses the camera using the specified gx
        /// </summary>
        /// <param name="gx">The gx</param>
        /// <param name="gy">The gy</param>
        public void FocusCamera(int gx, int gy)
        {
            Camera.FocusCell(gx, gy);
        }

        /// <summary>
        /// Toggles the debug
        /// </summary>
        public void ToggleDebug()
        {
            Debug.Enabled = !Debug.Enabled;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Sets the debug using the specified enabled
        /// </summary>
        /// <param name="enabled">The enabled</param>
        public void SetDebug(bool enabled)
        {
            Debug.Enabled = enabled;
        }

        /// <summary>
        /// Toggles the debug flag using the specified flag
        /// </summary>
        /// <param name="flag">The flag</param>
        public void ToggleDebugFlag(DebugOverlayFlag flag)
        {
            Debug.Toggle(flag);
            QueueSound("ui_click");
        }

        /// <summary>
        /// Sets the debug flag using the specified flag
        /// </summary>
        /// <param name="flag">The flag</param>
        /// <param name="enabled">The enabled</param>
        public void SetDebugFlag(DebugOverlayFlag flag, bool enabled)
        {
            Debug.Set(flag, enabled);
        }

        /// <summary>
        /// Ises the debug flag enabled using the specified flag
        /// </summary>
        /// <param name="flag">The flag</param>
        /// <returns>The bool</returns>
        public bool IsDebugFlagEnabled(DebugOverlayFlag flag)
        {
            return Debug.IsEnabled(flag);
        }

        /// <summary>Clears systems and allocates an empty grid for deserialization.</summary>
        internal void PrepareForLoad(int seed, int width, int height)
        {
            Map.PrepareEmpty(seed, width, height);
            Buildings.Clear();
            Roads.UpdateAllConnections();
            Electricity.Reset();
            Water.Reset();
            Traffic.Reset(seed);
            PublicTransport.Reset();
            Education.Reset();
            Healthcare.Reset();
            Police.Reset();
            Fire.Reset(seed);
            Parks.Reset();
            Pollution.Reset(Map.Width, Map.Height);
            Weather.Reset(seed);
            Events.Reset(seed);
            Population.Reset(seed);
            Employment.Reset();
            Happiness.Reset(Map);
            Economy.Reset();
            Statistics.Reset();
            Goals.Reset();
            Simulation.Reset();
            Time.Reset();
            _notifications.Clear();
            _soundCues.Clear();
            SelectedBuilding = null;
            ActivePanel = CityPanel.None;
            CurrentInfoLayer = InfoLayer.Normal;
            ToolKind = BuildToolKind.None;
            SelectedBuildItemId = string.Empty;
            PlacementBuildingId = string.Empty;
            PlacementRoadType = RoadType.None;
            PlacementZoneType = ZoneType.None;
            HoverGridX = -1;
            HoverGridY = -1;
            _exitRequested = false;
            Screen = CityScreen.Playing;
        }

        /// <summary>Finalizes a loaded city: rebuilds networks, services, camera and notifications.</summary>
        internal void FinalizeLoadedCity()
        {
            Roads.UpdateAllConnections();
            Camera.Configure(Map);
            DayNight.Update(Time);
            Simulation.ForceUpdateAll(false);
            Screen = CityScreen.Playing;
            ActivePanel = CityPanel.None;
            CancelTool();
            _lastAutosaveMinute = Time.TotalMinutes;
            ShowNotification("CITY LOADED", NotificationType.Positive, 2.5f);
        }

        /// <summary>
        /// Categories the for building using the specified category
        /// </summary>
        /// <param name="category">The category</param>
        /// <returns>The build category</returns>
        private static BuildCategory CategoryForBuilding(BuildingCategory category)
        {
            switch (category)
            {
                case BuildingCategory.Residential: return BuildCategory.Residential;
                case BuildingCategory.Commercial: return BuildCategory.Commercial;
                case BuildingCategory.Industrial: return BuildCategory.Industrial;
                case BuildingCategory.Decoration: return BuildCategory.Decoration;
                default: return BuildCategory.Services;
            }
        }
    }
}
