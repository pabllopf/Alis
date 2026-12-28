// --------------------------------------------------------------------------
//  File:SurvivalGame.cs
//  Alis: WILDERNESS - The Last Survivor - core state, flow, menus and update loop
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Survival
{
    /// <summary>
    ///     Complete WILDERNESS survival sandbox simulation independent of rendering/input devices.
    ///     Partial files hold player controls, world streaming, interactions/crafting/building,
    ///     combat/AI and persistence.
    /// </summary>
    public sealed partial class SurvivalGame
    {
        private readonly SurvivalSaveManager _saveManager;
        private readonly SurvivalSettings _settings = new SurvivalSettings();
        private readonly WorldClock _clock = new WorldClock(1);
        private readonly WeatherSystem _weather;
        private readonly SurvivalPlayer _player = new SurvivalPlayer();
        private readonly SurvivalEffects _effects = new SurvivalEffects();
        private readonly SurvivalProgression _progression = new SurvivalProgression();
        private readonly List<ResourceNode> _activeResources = new List<ResourceNode>();
        private readonly List<AnimalEntity> _activeAnimals = new List<AnimalEntity>();
        private readonly List<EnemyEntity> _enemies = new List<EnemyEntity>();
        private readonly List<StructureEntity> _structures = new List<StructureEntity>();
        private readonly List<SurvivalDrop> _drops = new List<SurvivalDrop>();
        private readonly Dictionary<string, ResourceNode> _activeResourceById =
            new Dictionary<string, ResourceNode>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SavedResource> _resourceOverrides =
            new Dictionary<string, SavedResource>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<int> _discoveredChunks = new HashSet<int>();
        private readonly HashSet<BiomeType> _discoveredBiomes = new HashSet<BiomeType>();
        private readonly List<string> _soundCues = new List<string>();
        private readonly List<RecipeDef> _uiRecipes = new List<RecipeDef>();
        private readonly List<RecipeDef> _stationRecipes = new List<RecipeDef>();
        private SurvivalWorldMap _map;
        private SurvivalChunkManager _chunks;
        private SurvivalRandom _rng;
        private int _seed = SurvivalConfig.DefaultSeed;
        private int _selectedSeed = SurvivalConfig.DefaultSeed;
        private int _nextStructureId = 1;
        private int _nextEnemyId = 1;
        private int _nextDropId = 1;
        private SurvivalScreen _screen = SurvivalScreen.MainMenu;
        private SurvivalScreen _optionsReturnScreen = SurvivalScreen.MainMenu;
        private SurvivalPanel _panel = SurvivalPanel.None;
        private int _optionsRow;
        private int _selectedInventorySlot = -1;
        private int _selectedRecipeIndex;
        private int _selectedStationRecipeIndex;
        private RecipeCategory _craftingCategory = RecipeCategory.Materials;
        private int _buildSelectionIndex;
        private StructureKind? _placementKind;
        private int _placementRotation;
        private StructureEntity _openStructure;
        private bool _interactHeld;
        private ResourceNode _gatherNode;
        private float _gatherProgress;
        private float _gatherDuration = 1f;
        private bool _fishingActive;
        private string _interactionPrompt = string.Empty;
        private float _interactionMarkerX;
        private float _interactionMarkerY;
        private bool _hasInteractionMarker;
        private RecipeDef _craftRecipe;
        private float _craftTimer;
        private float _craftTotal;
        private string _craftResultItemId = string.Empty;
        private int _craftResultCount;
        private float _playTime;
        private int _resourcesGathered;
        private int _enemiesDefeated;
        private int _animalsHunted;
        private int _daysSurvived;
        private float _cameraX;
        private float _cameraY;
        private float _bannerTimer;
        private string _bannerText = string.Empty;
        private float _noticeTimer;
        private string _noticeText = string.Empty;
        private float _enemySpawnTimer;
        private float _ambientTimer;
        private float _autoSaveTimer;
        private float _inventoryFullNoticeCooldown;
        private float _shakeTime;
        private float _shakeDuration;
        private float _shakeIntensity;
        private float _shakeX;
        private float _shakeY;
        private bool _debugEnabled;
        private bool _exitRequested;
        private TimePhase _lastPhase = TimePhase.Day;
        private int _lastDay = 1;
        private float _lastRainIntensity;

        /// <summary>Initializes menus, settings, save manager and a preview world.</summary>
        public SurvivalGame()
        {
            _saveManager = new SurvivalSaveManager();
            _weather = new WeatherSystem(SurvivalConfig.DefaultSeed);
            MainMenu = new UiMenu(new[] { "NEW GAME", "CONTINUE", "LOAD GAME", "OPTIONS", "EXIT" });
            PauseMenu = new UiMenu(new[] { "RESUME", "INVENTORY", "CRAFTING", "OPTIONS", "SAVE GAME", "MAIN MENU" });
            DeathMenu = new UiMenu(new[] { "RESPAWN AT BED", "LOAD GAME", "NEW GAME", "MAIN MENU" });
            AutoSaveEnabled = false;
            AutoSaveInterval = SurvivalConfig.AutoSaveIntervalSeconds;
            BuildWorld(SurvivalConfig.DefaultSeed, false);
            _screen = SurvivalScreen.MainMenu;
            _panel = SurvivalPanel.None;
        }

        /// <summary>Gets current top-level screen.</summary>
        public SurvivalScreen Screen => _screen;

        /// <summary>Gets current modal panel.</summary>
        public SurvivalPanel Panel => _panel;

        /// <summary>Gets the world map.</summary>
        public SurvivalWorldMap Map => _map;

        /// <summary>Gets chunk manager.</summary>
        public SurvivalChunkManager Chunks => _chunks;

        /// <summary>Gets day/night clock.</summary>
        public WorldClock Clock => _clock;

        /// <summary>Gets weather system.</summary>
        public WeatherSystem Weather => _weather;

        /// <summary>Gets player state.</summary>
        public SurvivalPlayer Player => _player;

        /// <summary>Gets audio settings.</summary>
        public SurvivalSettings Settings => _settings;

        /// <summary>Gets effects facade.</summary>
        public SurvivalEffects Effects => _effects;

        /// <summary>Gets survival progression.</summary>
        public SurvivalProgression Progression => _progression;

        /// <summary>Gets active resource nodes.</summary>
        public IReadOnlyList<ResourceNode> Resources => _activeResources;

        /// <summary>Gets active animals.</summary>
        public IReadOnlyList<AnimalEntity> Animals => _activeAnimals;

        /// <summary>Gets active enemies.</summary>
        public IReadOnlyList<EnemyEntity> Enemies => _enemies;

        /// <summary>Gets placed structures.</summary>
        public IReadOnlyList<StructureEntity> Structures => _structures;

        /// <summary>Gets dropped items.</summary>
        public IReadOnlyList<SurvivalDrop> Drops => _drops;

        /// <summary>Gets main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets death menu.</summary>
        public UiMenu DeathMenu { get; }

        /// <summary>Gets world seed currently loaded.</summary>
        public int Seed => _seed;

        /// <summary>Gets seed configured for the next new game.</summary>
        public int SelectedSeed => _selectedSeed;

        /// <summary>Gets total simulation play seconds.</summary>
        public float PlayTime => _playTime;

        /// <summary>Gets resources gathered statistic.</summary>
        public int ResourcesGathered => _resourcesGathered;

        /// <summary>Gets enemies defeated statistic.</summary>
        public int EnemiesDefeated => _enemiesDefeated;

        /// <summary>Gets animals hunted statistic.</summary>
        public int AnimalsHunted => _animalsHunted;

        /// <summary>Gets days survived statistic.</summary>
        public int DaysSurvived => _daysSurvived;

        /// <summary>Gets camera X.</summary>
        public float CameraX => _cameraX;

        /// <summary>Gets camera Y.</summary>
        public float CameraY => _cameraY;

        /// <summary>Gets current banner text.</summary>
        public string BannerText => _bannerText;

        /// <summary>Gets banner remaining seconds.</summary>
        public float BannerTimer => _bannerTimer;

        /// <summary>Gets current notice text.</summary>
        public string NoticeText => _noticeText;

        /// <summary>Gets notice remaining seconds.</summary>
        public float NoticeTimer => _noticeTimer;

        /// <summary>Gets screen shake X offset.</summary>
        public float ShakeX => _shakeX;

        /// <summary>Gets screen shake Y offset.</summary>
        public float ShakeY => _shakeY;

        /// <summary>Gets whether debug overlay is enabled.</summary>
        public bool DebugEnabled => _debugEnabled;

        /// <summary>Gets whether exit was requested.</summary>
        public bool ExitRequested => _exitRequested;

        /// <summary>Gets selected inventory slot index, or -1.</summary>
        public int SelectedInventorySlot => _selectedInventorySlot;

        /// <summary>Gets selected crafting category.</summary>
        public RecipeCategory CraftingCategory => _craftingCategory;

        /// <summary>Gets selected recipe index in current recipe list.</summary>
        public int SelectedRecipeIndex => _selectedRecipeIndex;

        /// <summary>Gets displayed crafting recipe list.</summary>
        public IReadOnlyList<RecipeDef> DisplayedRecipes => _uiRecipes;

        /// <summary>Gets displayed station recipe list.</summary>
        public IReadOnlyList<RecipeDef> StationRecipes => _stationRecipes;

        /// <summary>Gets selected station recipe index.</summary>
        public int SelectedStationRecipeIndex => _selectedStationRecipeIndex;

        /// <summary>Gets selected build structure index.</summary>
        public int SelectedBuildStructureIndex => _buildSelectionIndex;

        /// <summary>Gets whether building placement mode is active.</summary>
        public bool PlacementActive => _placementKind.HasValue;

        /// <summary>Gets structure being placed, or null.</summary>
        public StructureKind? PlacementKind => _placementKind;

        /// <summary>Gets current placement rotation quarter turns.</summary>
        public int PlacementRotation => _placementRotation;

        /// <summary>Gets structure currently opened in a station/storage panel, or null.</summary>
        public StructureEntity OpenStructure => _openStructure;

        /// <summary>Gets interaction prompt shown in HUD.</summary>
        public string InteractionPrompt => _interactionPrompt;

        /// <summary>Gets interaction/gather progress in [0, 1].</summary>
        public float InteractionProgress =>
            _gatherDuration <= 0f ? 0f : Math.Max(0f, Math.Min(1f, _gatherProgress / _gatherDuration));

        /// <summary>Gets whether player is holding an interaction gather/fishing action.</summary>
        public bool IsInteractHolding => _interactHeld || _fishingActive;

        /// <summary>Gets whether an interaction marker exists.</summary>
        public bool HasInteractionMarker => _hasInteractionMarker;

        /// <summary>Gets interaction marker world X.</summary>
        public float InteractionMarkerX => _interactionMarkerX;

        /// <summary>Gets interaction marker world Y.</summary>
        public float InteractionMarkerY => _interactionMarkerY;

        /// <summary>Gets whether a craft job is running.</summary>
        public bool CraftingInProgress => _craftRecipe != null && _craftTimer > 0f;

        /// <summary>Gets craft progress in [0, 1].</summary>
        public float CraftingProgress => _craftTotal <= 0f ? 0f : 1f - _craftTimer / _craftTotal;

        /// <summary>Gets active crafting recipe, or null.</summary>
        public RecipeDef ActiveCraftRecipe => _craftRecipe;

        /// <summary>Gets pending sound cues.</summary>
        public IReadOnlyList<string> SoundEvents => _soundCues;

        /// <summary>Gets/sets the save file path.</summary>
        public string SaveFilePath
        {
            get => _saveManager.SaveFilePath;
            set => _saveManager.SaveFilePath = value;
        }

        /// <summary>Gets or sets whether optional autosave is enabled.</summary>
        public bool AutoSaveEnabled { get; set; }

        /// <summary>Gets or sets autosave interval seconds.</summary>
        public float AutoSaveInterval { get; set; }

        /// <summary>Gets selected options row.</summary>
        public int OptionsRowIndex => _optionsRow;

        /// <summary>Gets number of options rows (Master, Music, SFX, Seed, Back).</summary>
        public int OptionsRowCount => 5;

        /// <summary>Gets whether a save file exists.</summary>
        public bool HasSave => _saveManager.HasSave();

        /// <summary>Gets current biome under player.</summary>
        public BiomeType CurrentBiome => _map.GetBiomeAtWorld(_player.X, _player.Y);

        /// <summary>Gets whether simulation is paused by a panel or placement mode.</summary>
        public bool IsSimulationPaused => _screen != SurvivalScreen.Playing || _panel != SurvivalPanel.None ||
                                          _placementKind.HasValue;

        /// <summary>Drains queued sound cues.</summary>
        /// <returns>Copy of sound cue ids.</returns>
        public List<string> DrainSoundCues()
        {
            List<string> copy = new List<string>(_soundCues);
            _soundCues.Clear();
            return copy;
        }

        /// <summary>Queues a sound cue id.</summary>
        /// <param name="cue">Cue id.</param>
        internal void QueueSound(string cue)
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

        /// <summary>Shows a centered banner.</summary>
        /// <param name="text">Text.</param>
        /// <param name="seconds">Duration.</param>
        public void ShowBanner(string text, float seconds)
        {
            _bannerText = text ?? string.Empty;
            _bannerTimer = Math.Max(0f, seconds);
        }

        /// <summary>Shows a toast notice.</summary>
        /// <param name="text">Text.</param>
        /// <param name="seconds">Duration.</param>
        public void ShowNotice(string text, float seconds)
        {
            _noticeText = text ?? string.Empty;
            _noticeTimer = Math.Max(0f, seconds);
        }

        /// <summary>Toggles debug overlay.</summary>
        public void ToggleDebug()
        {
            _debugEnabled = !_debugEnabled;
        }

        /// <summary>Sets debug overlay state.</summary>
        /// <param name="enabled">State.</param>
        public void SetDebug(bool enabled)
        {
            _debugEnabled = enabled;
        }

        /// <summary>Requests application exit.</summary>
        public void RequestExit()
        {
            _exitRequested = true;
        }

        /// <summary>Starts a fresh run with the given or configured seed.</summary>
        /// <param name="seed">Optional seed override.</param>
        public void NewGame(int? seed = null)
        {
            int usedSeed = seed ?? _selectedSeed;
            BuildWorld(usedSeed, false);
            _screen = SurvivalScreen.Playing;
            _chunks.RefreshAround(_player.X, _player.Y, OnChunkLoaded, OnChunkUnloaded);
            RefreshDynamicBlockedTiles();
            MarkCurrentChunkDiscovered();
            _lastPhase = _clock.Phase;
            _lastDay = _clock.DayNumber;
            ShowBanner("DAY 1  -  SURVIVE THE WILDERNESS", 2.5f);
        }

        /// <summary>Pauses gameplay.</summary>
        public void Pause()
        {
            if (_screen == SurvivalScreen.Playing && _panel == SurvivalPanel.None && !_placementKind.HasValue)
            {
                _screen = SurvivalScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes gameplay.</summary>
        public void Resume()
        {
            if (_screen == SurvivalScreen.Paused)
            {
                _screen = SurvivalScreen.Playing;
            }
        }

        /// <summary>Returns to main menu.</summary>
        public void ReturnToMenu()
        {
            _screen = SurvivalScreen.MainMenu;
            _panel = SurvivalPanel.None;
            _placementKind = null;
            _interactHeld = false;
            _fishingActive = false;
            _openStructure = null;
            MainMenu.Select(0);
            ReleaseInputStates();
        }

        /// <summary>Opens options from a parent screen.</summary>
        /// <param name="returnScreen">Return screen.</param>
        public void OpenOptions(SurvivalScreen returnScreen)
        {
            _optionsReturnScreen = returnScreen;
            _screen = SurvivalScreen.Options;
            _optionsRow = 0;
        }

        /// <summary>Closes options.</summary>
        public void CloseOptions()
        {
            _screen = _optionsReturnScreen;
        }

        /// <summary>Moves options selection with wrapping.</summary>
        /// <param name="delta">Delta.</param>
        public void MoveOptionsRow(int delta)
        {
            int next = (_optionsRow + delta) % OptionsRowCount;
            if (next < 0)
            {
                next += OptionsRowCount;
            }

            _optionsRow = next;
            QueueSound("ui_click");
        }

        /// <summary>Selects an options row directly.</summary>
        /// <param name="row">Row.</param>
        public void SelectOptionsRow(int row)
        {
            _optionsRow = Math.Max(0, Math.Min(OptionsRowCount - 1, row));
        }

        /// <summary>Adjusts a volume or seed option row.</summary>
        /// <param name="row">Row 0..3.</param>
        /// <param name="delta">Signed delta.</param>
        public void AdjustOption(int row, float delta)
        {
            if (row >= 0 && row <= 2)
            {
                _settings.Adjust(row, delta);
                QueueSound("ui_click");
            }
            else if (row == 3)
            {
                int step = delta >= 0f ? 1 : -1;
                _selectedSeed = Math.Max(1, Math.Min(999999999, _selectedSeed + step));
                QueueSound("ui_click");
            }
        }

        /// <summary>Activates selected options row.</summary>
        public void ActivateOptionsRow()
        {
            if (_optionsRow == 4)
            {
                CloseOptions();
                QueueSound("ui_click");
            }
        }

        /// <summary>Gets active menu for current screen.</summary>
        /// <returns>Menu or null.</returns>
        public UiMenu ActiveMenu()
        {
            switch (_screen)
            {
                case SurvivalScreen.MainMenu:
                    return MainMenu;
                case SurvivalScreen.Paused:
                    return PauseMenu;
                case SurvivalScreen.Death:
                    return DeathMenu;
                default:
                    return null;
            }
        }

        /// <summary>Navigates active menu selection.</summary>
        /// <param name="delta">Delta.</param>
        public void NavigateMenu(int delta)
        {
            UiMenu menu = ActiveMenu();
            if (menu != null)
            {
                menu.MoveSelection(delta);
                QueueSound("ui_click");
            }
        }

        /// <summary>Activates current menu item.</summary>
        public void MenuActivate()
        {
            if (_screen == SurvivalScreen.Options)
            {
                ActivateOptionsRow();
                return;
            }

            UiMenu menu = ActiveMenu();
            if (menu == null)
            {
                return;
            }

            string item = menu.SelectedItem;
            switch (_screen)
            {
                case SurvivalScreen.MainMenu:
                    if (item == "NEW GAME")
                    {
                        NewGame();
                    }
                    else if (item == "CONTINUE" || item == "LOAD GAME")
                    {
                        if (!LoadGame())
                        {
                            ShowNotice("NO SAVE FILE FOUND", 2f);
                            QueueSound("ui_deny");
                        }
                    }
                    else if (item == "OPTIONS")
                    {
                        OpenOptions(SurvivalScreen.MainMenu);
                    }
                    else if (item == "EXIT")
                    {
                        RequestExit();
                    }

                    break;
                case SurvivalScreen.Paused:
                    if (item == "RESUME")
                    {
                        Resume();
                    }
                    else if (item == "INVENTORY")
                    {
                        Resume();
                        OpenInventoryPanel();
                    }
                    else if (item == "CRAFTING")
                    {
                        Resume();
                        OpenCraftingPanel();
                    }
                    else if (item == "OPTIONS")
                    {
                        OpenOptions(SurvivalScreen.Paused);
                    }
                    else if (item == "SAVE GAME")
                    {
                        SaveGame();
                    }
                    else if (item == "MAIN MENU")
                    {
                        ReturnToMenu();
                    }

                    break;
                case SurvivalScreen.Death:
                    if (item == "RESPAWN AT BED")
                    {
                        if (!RespawnAtBed())
                        {
                            ShowNotice("NO BED RESPAWN POINT", 2f);
                            QueueSound("ui_deny");
                        }
                    }
                    else if (item == "LOAD GAME")
                    {
                        if (!LoadGame())
                        {
                            ShowNotice("NO SAVE FILE FOUND", 2f);
                            QueueSound("ui_deny");
                        }
                    }
                    else if (item == "NEW GAME")
                    {
                        NewGame();
                    }
                    else if (item == "MAIN MENU")
                    {
                        ReturnToMenu();
                    }

                    break;
            }
        }

        /// <summary>Performs menu back action.</summary>
        public void MenuBack()
        {
            switch (_screen)
            {
                case SurvivalScreen.Paused:
                    Resume();
                    break;
                case SurvivalScreen.Options:
                    CloseOptions();
                    break;
                case SurvivalScreen.Death:
                    ReturnToMenu();
                    break;
                case SurvivalScreen.MainMenu:
                    RequestExit();
                    break;
            }
        }

        /// <summary>Closes the active modal panel or placement mode.</summary>
        public void ClosePanel()
        {
            if (_placementKind.HasValue)
            {
                CancelPlacement();
                return;
            }

            _panel = SurvivalPanel.None;
            _openStructure = null;
            _selectedInventorySlot = -1;
            _stationRecipes.Clear();
            _interactHeld = false;
            _fishingActive = false;
            _gatherNode = null;
            _gatherProgress = 0f;
        }

        /// <summary>Main simulation update. Panels and placement pause the world.</summary>
        /// <param name="deltaTime">Real frame seconds.</param>
        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            if (_screen != SurvivalScreen.Playing)
            {
                UpdateTimersUnscaled(deltaTime);
                return;
            }

            if (_panel != SurvivalPanel.None || _placementKind.HasValue)
            {
                UpdatePanelAnimations(deltaTime);
                return;
            }

            UpdateTimersUnscaled(deltaTime);

            _playTime += deltaTime;
            _clock.Update(deltaTime);
            HandleClockTransitions();
            _weather.Update(deltaTime, _clock);
            if (_weather.ConsumeThunder())
            {
                QueueSound("thunder");
                Shake(3.5f, 0.25f);
            }

            _player.Inventory.UpdateSpoilage(deltaTime, _player.Temperature >= 55f ? 0.7f : 1f);
            if (_player.Sleeping)
            {
                UpdateSleep(deltaTime);
                return;
            }

            UpdateChunks();
            UpdatePlayer(deltaTime);
            if (_screen != SurvivalScreen.Playing)
            {
                return;
            }

            UpdateInteraction(deltaTime);
            UpdateCraftingJob(deltaTime);
            UpdateStructures(deltaTime);
            UpdateResources(deltaTime);
            UpdateAnimals(deltaTime);
            UpdateEnemies(deltaTime);
            UpdateDrops(deltaTime);
            UpdateEnemySpawning(deltaTime);
            UpdateAmbient(deltaTime);
            UpdateDiscovery();
            UpdateAutoSave(deltaTime);
        }

        /// <summary>Resets all input-driven flags when screen/panel changes.</summary>
        internal void ReleaseInputStates()
        {
            _interactHeld = false;
            _fishingActive = false;
            _gatherNode = null;
            _gatherProgress = 0f;
            _interactionPrompt = string.Empty;
            _hasInteractionMarker = false;
        }

        /// <summary>Advances timers that should run even while panels are open.</summary>
        /// <param name="deltaTime">Delta.</param>
        public void UpdatePanelAnimations(float deltaTime)
        {
            UpdateTimersUnscaled(deltaTime);
        }

        private void UpdateTimersUnscaled(float deltaTime)
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer = Math.Max(0f, _bannerTimer - deltaTime);
            }

            if (_noticeTimer > 0f)
            {
                _noticeTimer = Math.Max(0f, _noticeTimer - deltaTime);
            }

            if (_inventoryFullNoticeCooldown > 0f)
            {
                _inventoryFullNoticeCooldown = Math.Max(0f, _inventoryFullNoticeCooldown - deltaTime);
            }

            if (_shakeTime > 0f)
            {
                _shakeTime -= deltaTime;
                float factor = _shakeDuration > 0f ? Math.Max(0f, _shakeTime / _shakeDuration) : 0f;
                float amp = _shakeIntensity * factor;
                float rx = (NextRandomFloat() * 2f - 1f) * amp;
                float ry = (NextRandomFloat() * 2f - 1f) * amp;
                _shakeX = rx;
                _shakeY = ry;
                if (_shakeTime <= 0f)
                {
                    _shakeTime = 0f;
                    _shakeIntensity = 0f;
                    _shakeX = 0f;
                    _shakeY = 0f;
                }
            }
            else
            {
                _shakeX = 0f;
                _shakeY = 0f;
            }

            _player.AnimTime += deltaTime;
            _effects.Update(deltaTime);
        }

        /// <summary>Applies screen shake.</summary>
        /// <param name="intensity">Pixel amplitude.</param>
        /// <param name="duration">Seconds.</param>
        internal void Shake(float intensity, float duration)
        {
            if (intensity <= 0f || duration <= 0f)
            {
                return;
            }

            if (intensity >= _shakeIntensity || _shakeTime <= 0f)
            {
                _shakeIntensity = intensity;
                _shakeTime = duration;
                _shakeDuration = duration;
            }
        }

        private float NextRandomFloat()
        {
            return _rng.NextFloat();
        }

        private int NextRandomRange(int minInclusive, int maxExclusive)
        {
            return _rng.Range(minInclusive, maxExclusive);
        }

        /// <summary>Builds a fresh deterministic world without starting gameplay.</summary>
        /// <param name="seed">World seed.</param>
        /// <param name="activateInitialChunks">Whether to stream initial chunks.</param>
        private void BuildWorld(int seed, bool activateInitialChunks)
        {
            _seed = seed;
            _selectedSeed = seed;
            _map = new SurvivalWorldMap(seed);
            _chunks = new SurvivalChunkManager(_map);
            _rng = new SurvivalRandom((uint) seed ^ 0xA11CE55u);
            _activeResources.Clear();
            _activeAnimals.Clear();
            _enemies.Clear();
            _structures.Clear();
            _drops.Clear();
            _activeResourceById.Clear();
            _resourceOverrides.Clear();
            _discoveredChunks.Clear();
            _discoveredBiomes.Clear();
            _effects.Clear();
            _progression.Reset();
            _clock.SetState(1, 0.01f, 0f);
            _weather.ResetForSeed(seed, WeatherType.Sunny, 75f);
            _nextStructureId = 1;
            _nextEnemyId = 1;
            _nextDropId = 1;
            _playTime = 0f;
            _resourcesGathered = 0;
            _enemiesDefeated = 0;
            _animalsHunted = 0;
            _daysSurvived = 0;
            _enemySpawnTimer = 2.5f;
            _ambientTimer = 0f;
            _autoSaveTimer = 0f;
            _craftRecipe = null;
            _craftTimer = 0f;
            _craftTotal = 0f;
            _placementKind = null;
            _panel = SurvivalPanel.None;
            _openStructure = null;
            _bannerTimer = 0f;
            _noticeTimer = 0f;
            _interactHeld = false;
            _fishingActive = false;
            _gatherNode = null;
            _gatherProgress = 0f;
            _interactionPrompt = string.Empty;
            _hasInteractionMarker = false;
            _lastPhase = TimePhase.Day;
            _lastDay = 1;
            _lastRainIntensity = 0f;
            Vector2F spawn = _map.FindSpawnPoint();
            _player.ResetForNewGame(spawn.X, spawn.Y);
            _cameraX = _player.X;
            _cameraY = _player.Y;
            if (activateInitialChunks)
            {
                _chunks.RefreshAround(_player.X, _player.Y, OnChunkLoaded, OnChunkUnloaded);
            }
        }
    }
}
