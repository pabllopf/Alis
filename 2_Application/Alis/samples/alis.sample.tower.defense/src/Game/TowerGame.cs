// --------------------------------------------------------------------------
//  File:TowerGame.cs
//  Alis: Tower Defense - Last Bastion - core state, flow, economy and game loop
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    ///     Complete Last Bastion tower defense simulation, independent from rendering and input
    ///     devices. Manages screens/menus, the strategy grid, economy, waves, towers, enemies,
    ///     projectiles, base health, effects and audio cues. Partial files contain wave spawning,
    ///     building/economy rules and combat/projectile updates.
    /// </summary>
    public sealed partial class TowerGame
    {
        /// <summary>
        /// The tower entity
        /// </summary>
        private readonly List<TowerEntity> _towers = new List<TowerEntity>();
        /// <summary>
        /// The enemy entity
        /// </summary>
        private readonly List<EnemyEntity> _enemies = new List<EnemyEntity>();
        /// <summary>
        /// The projectile entity
        /// </summary>
        private readonly List<ProjectileEntity> _projectiles = new List<ProjectileEntity>();
        /// <summary>
        /// The enemy entity
        /// </summary>
        private readonly Dictionary<int, EnemyEntity> _enemyById = new Dictionary<int, EnemyEntity>();
        /// <summary>
        /// The tower entity
        /// </summary>
        private readonly Dictionary<int, TowerEntity> _towerById = new Dictionary<int, TowerEntity>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _soundCues = new List<string>();
        /// <summary>
        /// The particle capacity
        /// </summary>
        private readonly TowerEffects _effects = new TowerEffects(TowerConfig.ParticleCapacity);
        /// <summary>
        /// The selected tower
        /// </summary>
        private TowerEntity _selectedTower;
        /// <summary>
        /// The selected build kind
        /// </summary>
        private TowerKind? _selectedBuildKind;
        /// <summary>
        /// The main menu
        /// </summary>
        private TowerScreen _optionsReturnScreen = TowerScreen.MainMenu;
        /// <summary>
        /// The next tower id
        /// </summary>
        private int _nextTowerId = 1;
        /// <summary>
        /// The next enemy id
        /// </summary>
        private int _nextEnemyId = 1;
        /// <summary>
        /// The next projectile id
        /// </summary>
        private int _nextProjectileId = 1;
        /// <summary>
        /// The game speed level
        /// </summary>
        private int _gameSpeedLevel = 1;
        /// <summary>
        /// The rng state
        /// </summary>
        private uint _rngState = 0xC0FFEE11u;
        /// <summary>
        /// The exit requested
        /// </summary>
        private bool _exitRequested;
        /// <summary>
        /// The debug enabled
        /// </summary>
        private bool _debugEnabled;
        /// <summary>
        /// The banner timer
        /// </summary>
        private float _bannerTimer;
        /// <summary>
        /// The empty
        /// </summary>
        private string _bannerText = string.Empty;
        /// <summary>
        /// The notice timer
        /// </summary>
        private float _noticeTimer;
        /// <summary>
        /// The empty
        /// </summary>
        private string _noticeText = string.Empty;
        /// <summary>
        /// The base damage flash
        /// </summary>
        private float _baseDamageFlash;
        /// <summary>
        /// The shake time
        /// </summary>
        private float _shakeTime;
        /// <summary>
        /// The shake duration
        /// </summary>
        private float _shakeDuration;
        /// <summary>
        /// The shake intensity
        /// </summary>
        private float _shakeIntensity;
        /// <summary>
        /// The shake
        /// </summary>
        private float _shakeX;
        /// <summary>
        /// The shake
        /// </summary>
        private float _shakeY;
        /// <summary>
        /// The ambient timer
        /// </summary>
        private float _ambientTimer;
        /// <summary>
        /// The curse timer
        /// </summary>
        private float _curseTimer;
        /// <summary>
        /// The critical notified
        /// </summary>
        private bool _criticalNotified;

        /// <summary>Initializes menus, settings, map preview and world state.</summary>
        public TowerGame()
        {
            Settings = new TowerSettings();
            Map = new TowerGridMap();
            MainMenu = new UiMenu(new[] { "PLAY", "HOW TO PLAY", "OPTIONS", "EXIT" });
            PauseMenu = new UiMenu(new[] { "RESUME", "RESTART", "OPTIONS", "MAIN MENU" });
            GameOverMenu = new UiMenu(new[] { "TRY AGAIN", "MAIN MENU" });
            VictoryMenu = new UiMenu(new[] { "PLAY AGAIN", "MAIN MENU" });
            ResetWorldState();
            Screen = TowerScreen.MainMenu;
        }

        /// <summary>Gets the current screen.</summary>
        public TowerScreen Screen { get; private set; }

        /// <summary>Gets the audio settings.</summary>
        public TowerSettings Settings { get; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets the victory menu.</summary>
        public UiMenu VictoryMenu { get; }

        /// <summary>Gets the active map grid.</summary>
        public TowerGridMap Map { get; private set; }

        /// <summary>Gets active towers.</summary>
        public IReadOnlyList<TowerEntity> Towers => _towers;

        /// <summary>Gets active enemies (including dead ones playing their death animation).</summary>
        public IReadOnlyList<EnemyEntity> Enemies => _enemies;

        /// <summary>Gets active projectiles.</summary>
        public IReadOnlyList<ProjectileEntity> Projectiles => _projectiles;

        /// <summary>Gets the effects layer.</summary>
        public TowerEffects Effects => _effects;

        /// <summary>Gets current gold.</summary>
        public int Gold { get; private set; }

        /// <summary>Gets total gold earned during the run.</summary>
        public int GoldEarned { get; private set; }

        /// <summary>Gets total gold spent during the run.</summary>
        public int GoldSpent { get; private set; }

        /// <summary>Gets or sets starting gold for new runs.</summary>
        public int StartingGold { get; set; } = TowerConfig.StartingGold;

        /// <summary>Gets or sets sell refund ratio in [0, 1].</summary>
        public float SellRefundRatio { get; set; } = TowerConfig.DefaultSellRatio;

        /// <summary>Gets maximum fortress health.</summary>
        public int BaseMaxHealth { get; } = TowerConfig.BaseMaxHealth;

        /// <summary>Gets current fortress health.</summary>
        public int BaseHealth { get; private set; }

        /// <summary>Gets fortress health ratio in [0, 1].</summary>
        public float BaseHealthRatio => BaseMaxHealth <= 0 ? 0f : Math.Max(0f, Math.Min(1f, (float) BaseHealth / BaseMaxHealth));

        /// <summary>Gets whether the fortress is in critical condition.</summary>
        public bool BaseCritical => BaseHealth > 0 && BaseHealthRatio <= 0.3f;

        /// <summary>Gets remaining dark curse seconds.</summary>
        public float BaseCurseRemaining => _curseTimer;

        /// <summary>Gets remaining fortress damage flash seconds.</summary>
        public float BaseDamageFlash => _baseDamageFlash;

        /// <summary>Gets whether the fortress is currently cursed.</summary>
        public bool BaseCursed => _curseTimer > 0f;

        /// <summary>Gets elapsed gameplay time (scaled by game speed).</summary>
        public float RunTime { get; private set; }

        /// <summary>Gets number of enemies defeated.</summary>
        public int EnemiesDefeated { get; private set; }

        /// <summary>Gets number of enemies that reached the fortress.</summary>
        public int EnemiesLeaked { get; private set; }

        /// <summary>Gets number of towers built.</summary>
        public int TowersBuilt { get; private set; }

        /// <summary>Gets number of towers sold.</summary>
        public int TowersSold { get; private set; }

        /// <summary>Gets number of tower upgrades purchased.</summary>
        public int TowersUpgraded { get; private set; }

        /// <summary>Gets total damage dealt to enemies.</summary>
        public float TotalDamageDealt { get; private set; }

        /// <summary>Gets current game speed level (1..3).</summary>
        public int GameSpeedLevel => _gameSpeedLevel;

        /// <summary>Gets current game speed multiplier (1x, 2x or 3x).</summary>
        public float GameSpeed => _gameSpeedLevel;

        /// <summary>Gets selected tower, or null.</summary>
        public TowerEntity SelectedTower => _selectedTower;

        /// <summary>Gets selected pending build kind, or null.</summary>
        public TowerKind? SelectedBuildKind => _selectedBuildKind;

        /// <summary>Gets whether the player is in placement mode.</summary>
        public bool IsPlacingTower => _selectedBuildKind.HasValue;

        /// <summary>Gets active banner text.</summary>
        public string BannerText => _bannerText;

        /// <summary>Gets remaining banner seconds.</summary>
        public float BannerTimer => _bannerTimer;

        /// <summary>Gets active toast notice text.</summary>
        public string NoticeText => _noticeText;

        /// <summary>Gets remaining notice seconds.</summary>
        public float NoticeTimer => _noticeTimer;

        /// <summary>Gets current camera shake X offset.</summary>
        public float ShakeX => _shakeX;

        /// <summary>Gets current camera shake Y offset.</summary>
        public float ShakeY => _shakeY;

        /// <summary>Gets whether the debug overlay is enabled.</summary>
        public bool DebugEnabled => _debugEnabled;

        /// <summary>Gets whether a quit was requested from the main menu.</summary>
        public bool ExitRequested => _exitRequested;

        /// <summary>Gets pending sound cue ids (for tests and diagnostics).</summary>
        public IReadOnlyList<string> SoundEvents => _soundCues;

        /// <summary>Gets the currently selected option row (0 master, 1 music, 2 sfx, 3 back).</summary>
        public int OptionsRowIndex { get; private set; }

        /// <summary>Gets the number of options rows.</summary>
        public int OptionsRowCount => 4;

        /// <summary>Toggles the debug overlay.</summary>
        public void ToggleDebug()
        {
            _debugEnabled = !_debugEnabled;
        }

        /// <summary>Sets the debug overlay state.</summary>
        /// <param name="enabled">True to enable.</param>
        public void SetDebug(bool enabled)
        {
            _debugEnabled = enabled;
        }

        /// <summary>Drains queued sound cue ids for the presenter/audio facade.</summary>
        /// <returns>Queued cue ids.</returns>
        public List<string> DrainSoundCues()
        {
            List<string> copy = new List<string>(_soundCues);
            _soundCues.Clear();
            return copy;
        }

        /// <summary>Requests application exit from the main menu.</summary>
        public void RequestExit()
        {
            _exitRequested = true;
        }

        /// <summary>Starts a fresh run from wave one.</summary>
        public void StartGame()
        {
            ResetWorldState();
            Screen = TowerScreen.Playing;
            ShowBanner("DEFEND THE LAST BASTION", 2.4f);
        }

        /// <summary>Alias for restarting from a result screen.</summary>
        public void Restart()
        {
            StartGame();
        }

        /// <summary>Pauses active gameplay.</summary>
        public void Pause()
        {
            if (Screen == TowerScreen.Playing)
            {
                Screen = TowerScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes paused gameplay.</summary>
        public void Resume()
        {
            if (Screen == TowerScreen.Paused)
            {
                Screen = TowerScreen.Playing;
            }
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = TowerScreen.MainMenu;
            MainMenu.Select(0);
            _selectedTower = null;
            _selectedBuildKind = null;
            _noticeTimer = 0f;
            _noticeText = string.Empty;
            _shakeTime = 0f;
            _shakeX = 0f;
            _shakeY = 0f;
        }

        /// <summary>Opens the how-to-play screen.</summary>
        public void OpenHowToPlay()
        {
            Screen = TowerScreen.HowToPlay;
        }

        /// <summary>Returns from how-to-play to the main menu.</summary>
        public void ReturnFromHowToPlay()
        {
            Screen = TowerScreen.MainMenu;
            MainMenu.Select(0);
        }

        /// <summary>Opens options from a parent screen.</summary>
        /// <param name="returnScreen">Screen to restore on close.</param>
        public void OpenOptions(TowerScreen returnScreen)
        {
            _optionsReturnScreen = returnScreen;
            Screen = TowerScreen.Options;
            OptionsRowIndex = 0;
        }

        /// <summary>Closes options and restores the parent screen.</summary>
        public void CloseOptions()
        {
            Screen = _optionsReturnScreen;
        }

        /// <summary>Selects an options row directly.</summary>
        /// <param name="row">Row index 0..3.</param>
        public void SelectOptionsRow(int row)
        {
            OptionsRowIndex = Math.Max(0, Math.Min(OptionsRowCount - 1, row));
        }

        /// <summary>Moves the selected options row with wrapping.</summary>
        /// <param name="delta">Row delta.</param>
        public void MoveOptionsRow(int delta)
        {
            int next = (OptionsRowIndex + delta) % OptionsRowCount;
            if (next < 0)
            {
                next += OptionsRowCount;
            }

            OptionsRowIndex = next;
        }

        /// <summary>Adjusts one volume option row.</summary>
        /// <param name="row">Row 0 master, 1 music, 2 sfx.</param>
        /// <param name="delta">Signed delta.</param>
        public void AdjustOption(int row, float delta)
        {
            if (row < 0 || row > 2)
            {
                return;
            }

            Settings.AdjustVolume(row, delta);
            QueueSound("sfx_ui_hover");
        }

        /// <summary>Activates the currently selected options row.</summary>
        public void ActivateOptionsRow()
        {
            if (OptionsRowIndex >= 3)
            {
                CloseOptions();
            }
        }

        /// <summary>Moves selection in the active menu.</summary>
        /// <param name="delta">Selection delta.</param>
        public void NavigateMenu(int delta)
        {
            UiMenu menu = ActiveMenu();
            if (menu != null)
            {
                menu.MoveSelection(delta);
                QueueSound("sfx_ui_hover");
            }
        }

        /// <summary>Activates the current menu selection (or options row).</summary>
        public void MenuActivate()
        {
            if (Screen == TowerScreen.Options)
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
            switch (Screen)
            {
                case TowerScreen.MainMenu:
                    if (item == "PLAY")
                    {
                        StartGame();
                    }
                    else if (item == "HOW TO PLAY")
                    {
                        OpenHowToPlay();
                    }
                    else if (item == "OPTIONS")
                    {
                        OpenOptions(TowerScreen.MainMenu);
                    }
                    else if (item == "EXIT")
                    {
                        RequestExit();
                    }

                    break;
                case TowerScreen.Paused:
                    if (item == "RESUME")
                    {
                        Resume();
                    }
                    else if (item == "RESTART")
                    {
                        StartGame();
                    }
                    else if (item == "OPTIONS")
                    {
                        OpenOptions(TowerScreen.Paused);
                    }
                    else if (item == "MAIN MENU")
                    {
                        ReturnToMenu();
                    }

                    break;
                case TowerScreen.GameOver:
                    if (item == "TRY AGAIN")
                    {
                        StartGame();
                    }
                    else if (item == "MAIN MENU")
                    {
                        ReturnToMenu();
                    }

                    break;
                case TowerScreen.Victory:
                    if (item == "PLAY AGAIN")
                    {
                        StartGame();
                    }
                    else if (item == "MAIN MENU")
                    {
                        ReturnToMenu();
                    }

                    break;
            }
        }

        /// <summary>Performs the back action for the active screen.</summary>
        public void MenuBack()
        {
            switch (Screen)
            {
                case TowerScreen.Paused:
                    Resume();
                    break;
                case TowerScreen.Options:
                    CloseOptions();
                    break;
                case TowerScreen.HowToPlay:
                    ReturnFromHowToPlay();
                    break;
                case TowerScreen.GameOver:
                case TowerScreen.Victory:
                    ReturnToMenu();
                    break;
            }
        }

        /// <summary>Gets the active menu for the current screen, or null.</summary>
        /// <returns>Active menu.</returns>
        public UiMenu ActiveMenu()
        {
            switch (Screen)
            {
                case TowerScreen.MainMenu:
                    return MainMenu;
                case TowerScreen.Paused:
                    return PauseMenu;
                case TowerScreen.GameOver:
                    return GameOverMenu;
                case TowerScreen.Victory:
                    return VictoryMenu;
                default:
                    return null;
            }
        }

        /// <summary>Cycles game speed 1x -> 2x -> 3x -> 1x.</summary>
        public void CycleGameSpeed()
        {
            _gameSpeedLevel = _gameSpeedLevel >= TowerConfig.MaxGameSpeed ? 1 : _gameSpeedLevel + 1;
            QueueSound("sfx_ui_click");
        }

        /// <summary>Sets the game speed level clamped to 1..3.</summary>
        /// <param name="level">Requested speed level.</param>
        public void SetGameSpeed(int level)
        {
            _gameSpeedLevel = Math.Max(1, Math.Min(TowerConfig.MaxGameSpeed, level));
        }

        /// <summary>Advances the simulation by one real frame delta, scaled by game speed.</summary>
        /// <param name="deltaTime">Real frame seconds.</param>
        public void Update(float deltaTime)
        {
            if (Screen != TowerScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            float dt = deltaTime * GameSpeed;
            RunTime += dt;
            UpdatePresentationTimers(dt);
            _effects.Update(dt);
            UpdateWaves(dt);
            UpdateTowers(dt);
            UpdateProjectiles(dt);
            if (Screen != TowerScreen.Playing)
            {
                return;
            }

            UpdateEnemies(dt);
            if (Screen != TowerScreen.Playing)
            {
                return;
            }

            CheckWaveCompletion();
            if (Screen != TowerScreen.Playing)
            {
                return;
            }

            UpdateAmbient(dt);
        }

        /// <summary>Adds gold and records total earned.</summary>
        /// <param name="amount">Positive gold amount.</param>
        public void AddGold(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Gold += amount;
            GoldEarned += amount;
        }

        /// <summary>Attempts to spend gold; never allows negative gold.</summary>
        /// <param name="amount">Cost.</param>
        /// <returns>True when paid.</returns>
        public bool TrySpendGold(int amount)
        {
            if (amount < 0 || Gold < amount)
            {
                return false;
            }

            Gold -= amount;
            GoldSpent += amount;
            return true;
        }

        /// <summary>Shows a centered event banner.</summary>
        /// <param name="text">Banner text.</param>
        /// <param name="seconds">Duration seconds.</param>
        public void ShowBanner(string text, float seconds)
        {
            _bannerText = text ?? string.Empty;
            _bannerTimer = Math.Max(0f, seconds);
        }

        /// <summary>Shows a short toast notice (insufficient gold, blocked route, etc.).</summary>
        /// <param name="text">Notice text.</param>
        /// <param name="seconds">Duration seconds.</param>
        public void ShowNotice(string text, float seconds)
        {
            _noticeText = text ?? string.Empty;
            _noticeTimer = Math.Max(0f, seconds);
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

        /// <summary>
        /// Resets the world state
        /// </summary>
        private void ResetWorldState()
        {
            Map = new TowerGridMap();
            _towers.Clear();
            _enemies.Clear();
            _projectiles.Clear();
            _enemyById.Clear();
            _towerById.Clear();
            _selectedTower = null;
            _selectedBuildKind = null;
            _nextTowerId = 1;
            _nextEnemyId = 1;
            _nextProjectileId = 1;
            _gameSpeedLevel = 1;
            _exitRequested = false;
            _debugEnabled = false;
            Gold = StartingGold;
            GoldEarned = 0;
            GoldSpent = 0;
            BaseHealth = BaseMaxHealth;
            RunTime = 0f;
            EnemiesDefeated = 0;
            EnemiesLeaked = 0;
            TowersBuilt = 0;
            TowersSold = 0;
            TowersUpgraded = 0;
            TotalDamageDealt = 0f;
            _bannerTimer = 0f;
            _bannerText = string.Empty;
            _noticeTimer = 0f;
            _noticeText = string.Empty;
            _baseDamageFlash = 0f;
            _curseTimer = 0f;
            _criticalNotified = false;
            _shakeTime = 0f;
            _shakeDuration = 0f;
            _shakeIntensity = 0f;
            _shakeX = 0f;
            _shakeY = 0f;
            _ambientTimer = 0f;
            _rngState = 0xC0FFEE11u;
            _effects.Clear();
            ResetWaveStateForNewRun();
        }

        /// <summary>
        /// Updates the presentation timers using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdatePresentationTimers(float dt)
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer = Math.Max(0f, _bannerTimer - dt);
            }

            if (_noticeTimer > 0f)
            {
                _noticeTimer = Math.Max(0f, _noticeTimer - dt);
            }

            if (_baseDamageFlash > 0f)
            {
                _baseDamageFlash = Math.Max(0f, _baseDamageFlash - dt);
            }

            if (_curseTimer > 0f)
            {
                _curseTimer = Math.Max(0f, _curseTimer - dt);
            }

            if (_shakeTime > 0f)
            {
                _shakeTime -= dt;
                float factor = _shakeDuration > 0f ? Math.Max(0f, _shakeTime / _shakeDuration) : 0f;
                float amp = _shakeIntensity * factor;
                _rngState ^= _rngState << 13;
                _rngState ^= _rngState >> 17;
                _rngState ^= _rngState << 5;
                float rx = (_rngState & 0xFFFFu) / 65535f * 2f - 1f;
                _rngState ^= _rngState << 13;
                _rngState ^= _rngState >> 17;
                _rngState ^= _rngState << 5;
                float ry = (_rngState & 0xFFFFu) / 65535f * 2f - 1f;
                _shakeX = rx * amp;
                _shakeY = ry * amp;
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
        }

        /// <summary>
        /// Updates the ambient using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateAmbient(float dt)
        {
            _ambientTimer -= dt;
            if (_ambientTimer > 0f)
            {
                return;
            }

            _ambientTimer = 0.16f;
            // Water sparkles near decorations/water cells.
            for (int attempt = 0; attempt < 3; attempt++)
            {
                int x = (int) (NextRandomFloat() * Map.Columns);
                int y = (int) (NextRandomFloat() * Map.Rows);
                GridCell cell = Map.GetCell(x, y);
                if (cell != null && cell.Terrain == TileTerrain.Water)
                {
                    _effects.WaterSparkle(Map.CellCenterX(x) + (NextRandomFloat() - 0.5f) * 12f,
                        Map.CellCenterY(y) + (NextRandomFloat() - 0.5f) * 12f);
                    break;
                }
            }

            // Torch embers around the fortress.
            _effects.AmbientMote(Map.BaseLeft + 14f + NextRandomFloat() * 3f, Map.BaseTop + 34f,
                new Color(255, 196, 92, 220), -26f);
            _effects.AmbientMote(Map.BaseLeft + Map.BaseWidth - 18f + NextRandomFloat() * 3f, Map.BaseTop + 34f,
                new Color(255, 170, 72, 210), -24f);

            if (BaseCursed)
            {
                _effects.CurseBurst(Map.BaseCenterX + (NextRandomFloat() - 0.5f) * 48f,
                    Map.BaseCenterY + (NextRandomFloat() - 0.5f) * 40f);
            }
            else if (BaseCritical)
            {
                _effects.AmbientMote(Map.BaseCenterX + (NextRandomFloat() - 0.5f) * 42f,
                    Map.BaseTop + 20f, new Color(84, 80, 86, 180), -30f);
            }
        }

        /// <summary>
        /// Nexts the random float
        /// </summary>
        /// <returns>The float</returns>
        private float NextRandomFloat()
        {
            _rngState ^= _rngState << 13;
            _rngState ^= _rngState >> 17;
            _rngState ^= _rngState << 5;
            return (_rngState & 0x00FFFFFFu) / 16777215f;
        }

        /// <summary>
        /// Shakes the intensity
        /// </summary>
        /// <param name="intensity">The intensity</param>
        /// <param name="duration">The duration</param>
        private void Shake(float intensity, float duration)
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

        /// <summary>Applies damage to the fortress, respecting the dark curse.</summary>
        /// <param name="amount">Base damage.</param>
        /// <param name="source">Enemy that reached the fortress.</param>
        internal void DamageBase(int amount, EnemyEntity source)
        {
            if (Screen != TowerScreen.Playing || amount <= 0)
            {
                return;
            }

            float multiplier = _curseTimer > 0f ? TowerConfig.CurseDamageMultiplier : 1f;
            int final = Math.Max(1, (int) Math.Round(amount * multiplier, MidpointRounding.AwayFromZero));
            BaseHealth = Math.Max(0, BaseHealth - final);
            _baseDamageFlash = 0.35f;
            bool heavy = source != null && (source.Kind == EnemyKind.Boss || source.Kind == EnemyKind.DarkMage);
            _effects.BaseHit(Map.BaseCenterX, Map.BaseCenterY, heavy);
            _effects.FloatingText(Map.BaseCenterX, Map.BaseTop + 8f, "-" + final + " CORE",
                new Color(255, 136, 136, 255), 0.85f, 0.9f);
            Shake(heavy ? 4.5f : 2.4f, heavy ? 0.3f : 0.16f);
            QueueSound("sfx_base_hit");

            if (source != null && source.Kind == EnemyKind.DarkMage)
            {
                _curseTimer = Math.Max(_curseTimer, TowerConfig.CurseDuration);
                _effects.CurseBurst(Map.BaseCenterX, Map.BaseCenterY);
                ShowNotice("DARK CURSE - FORTRESS DAMAGE +50%", 2.2f);
                QueueSound("sfx_curse");
            }

            if (BaseCritical && !_criticalNotified)
            {
                _criticalNotified = true;
                ShowBanner("THE BASTION IS CRITICAL!", 2.0f);
                QueueSound("sfx_base_critical");
            }

            if (BaseHealth <= 0)
            {
                TriggerGameOver();
            }
        }

        /// <summary>
        /// Triggers the game over
        /// </summary>
        private void TriggerGameOver()
        {
            BaseHealth = 0;
            Screen = TowerScreen.GameOver;
            GameOverMenu.Select(0);
            QueueSound("sfx_defeat");
            _selectedBuildKind = null;
            _selectedTower = null;
        }

        /// <summary>
        /// Triggers the victory
        /// </summary>
        private void TriggerVictory()
        {
            Screen = TowerScreen.Victory;
            VictoryMenu.Select(0);
            ShowBanner("THE LAST BASTION STANDS", 3f);
            QueueSound("sfx_victory");
            _selectedBuildKind = null;
            _selectedTower = null;
        }
    }
}
