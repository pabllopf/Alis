// --------------------------------------------------------------------------
//  File: InfernalGame.cs
//  Alis: INFERNAL PROTOCOL - root game state, campaign flow, menus, input and frame update
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The infernal game class
    /// </summary>
    public sealed partial class InfernalGame
    {
        /// <summary>
        /// The game notification
        /// </summary>
        private readonly List<GameNotification> _notifications = new List<GameNotification>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _soundCues = new List<string>();
        /// <summary>
        /// The console key
        /// </summary>
        private readonly HashSet<ConsoleKey> _heldKeys = new HashSet<ConsoleKey>();
        /// <summary>
        /// The console key
        /// </summary>
        private readonly HashSet<ConsoleKey> _justPressed = new HashSet<ConsoleKey>();
        /// <summary>
        /// The player action
        /// </summary>
        private static readonly PlayerAction[] ControlActions = (PlayerAction[])Enum.GetValues(typeof(PlayerAction));
        /// <summary>
        /// The death timer
        /// </summary>
        private float _deathTimer;
        /// <summary>
        /// The exit requested
        /// </summary>
        private bool _exitRequested;
        /// <summary>
        /// The main menu
        /// </summary>
        private GameScreen _optionsReturnScreen = GameScreen.MainMenu;
        /// <summary>
        /// The options row
        /// </summary>
        private int _optionsRow;
        /// <summary>
        /// The controls row
        /// </summary>
        private int _controlsRow;
        /// <summary>
        /// The level card index
        /// </summary>
        private int _levelCardIndex;
        /// <summary>
        /// The awaiting rebind
        /// </summary>
        private bool _awaitingRebind;
        /// <summary>
        /// The last victory
        /// </summary>
        private bool _lastVictory;
        /// <summary>
        /// The last final
        /// </summary>
        private bool _lastFinal;

        /// <summary>
        /// Initializes a new instance of the <see cref="InfernalGame"/> class
        /// </summary>
        public InfernalGame()
        {
            MainMenu = new GameMenu("NEW GAME", "CONTINUE", "LEVEL SELECT", "SETTINGS", "EXIT");
            PauseMenu = new GameMenu("RESUME", "SAVE CHECKPOINT", "SETTINGS", "RESTART LEVEL", "MAIN MENU");
            ResultsMenu = new GameMenu("NEXT LEVEL", "LEVEL SELECT", "MAIN MENU");
            Screen = GameScreen.MainMenu;
        }

        /// <summary>
        /// Gets the value of the settings
        /// </summary>
        public GameSettings Settings { get; } = new GameSettings();
        /// <summary>
        /// Gets or sets the value of the level
        /// </summary>
        public LevelRuntime Level { get; private set; }
        /// <summary>
        /// Gets the value of the map
        /// </summary>
        public WorldMap Map => Level != null ? Level.Map : null;
        /// <summary>
        /// Gets the value of the player
        /// </summary>
        public PlayerController Player { get; } = new PlayerController();
        /// <summary>
        /// Gets the value of the resources
        /// </summary>
        public PlayerResources Resources { get; } = new PlayerResources();
        /// <summary>
        /// Gets the value of the weapons
        /// </summary>
        public WeaponManager Weapons { get; } = new WeaponManager();
        /// <summary>
        /// Gets the value of the weapon manager
        /// </summary>
        public WeaponManager WeaponManager => Weapons;
        /// <summary>
        /// Gets the value of the projectiles
        /// </summary>
        public ProjectileSystem Projectiles { get; } = new ProjectileSystem();
        /// <summary>
        /// Gets the value of the damage system
        /// </summary>
        public DamageSystem DamageSystem { get; } = new DamageSystem();
        /// <summary>
        /// Gets the value of the enemies
        /// </summary>
        public EnemyManager Enemies { get; } = new EnemyManager();
        /// <summary>
        /// Gets the value of the bosses
        /// </summary>
        public BossManager Bosses { get; } = new BossManager();
        /// <summary>
        /// Gets the value of the combat director
        /// </summary>
        public CombatDirector CombatDirector { get; } = new CombatDirector();
        /// <summary>
        /// Gets the value of the glory
        /// </summary>
        public GloryKillSystem Glory { get; } = new GloryKillSystem();
        /// <summary>
        /// Gets the value of the chainsaw
        /// </summary>
        public ChainsawSystem Chainsaw { get; } = new ChainsawSystem();
        /// <summary>
        /// Gets the value of the flamethrower
        /// </summary>
        public FlamethrowerSystem Flamethrower { get; } = new FlamethrowerSystem();
        /// <summary>
        /// Gets the value of the grenades
        /// </summary>
        public GrenadeSystem Grenades { get; } = new GrenadeSystem();
        /// <summary>
        /// Gets the value of the effects
        /// </summary>
        public ExplosionSystem Effects { get; } = new ExplosionSystem();
        /// <summary>
        /// Gets the value of the statistics
        /// </summary>
        public GameStatistics Statistics { get; } = new GameStatistics();
        /// <summary>
        /// Gets the value of the progress
        /// </summary>
        public CampaignProgress Progress { get; } = new CampaignProgress();
        /// <summary>
        /// Gets the value of the save manager
        /// </summary>
        public SaveManager SaveManager { get; } = new SaveManager();
        /// <summary>
        /// Gets the value of the main menu
        /// </summary>
        public GameMenu MainMenu { get; }
        /// <summary>
        /// Gets the value of the pause menu
        /// </summary>
        public GameMenu PauseMenu { get; }
        /// <summary>
        /// Gets the value of the results menu
        /// </summary>
        public GameMenu ResultsMenu { get; }

        /// <summary>
        /// Gets or sets the value of the screen
        /// </summary>
        public GameScreen Screen { get; private set; }
        /// <summary>
        /// Gets the value of the options return screen
        /// </summary>
        public GameScreen OptionsReturnScreen => _optionsReturnScreen;
        /// <summary>
        /// Gets or sets the value of the current level index
        /// </summary>
        public int CurrentLevelIndex { get; private set; }
        /// <summary>
        /// Gets the value of the options row index
        /// </summary>
        public int OptionsRowIndex => _optionsRow;
        /// <summary>
        /// Gets the value of the controls row index
        /// </summary>
        public int ControlsRowIndex => _controlsRow;
        /// <summary>
        /// Gets the value of the level card index
        /// </summary>
        public int LevelCardIndex => _levelCardIndex;
        /// <summary>
        /// Gets the value of the awaiting rebind
        /// </summary>
        public bool AwaitingRebind => _awaitingRebind;
        /// <summary>
        /// Gets the value of the exit requested
        /// </summary>
        public bool ExitRequested => _exitRequested;
        /// <summary>
        /// Gets the value of the is playing
        /// </summary>
        public bool IsPlaying => Screen == GameScreen.Playing;
        /// <summary>
        /// Gets the value of the is paused
        /// </summary>
        public bool IsPaused => Screen == GameScreen.Paused;
        /// <summary>
        /// Gets or sets the value of the debug enabled
        /// </summary>
        public bool DebugEnabled { get; private set; }
        /// <summary>
        /// Gets or sets the value of the debug god mode
        /// </summary>
        public bool DebugGodMode { get; set; }
        /// <summary>
        /// Gets or sets the value of the time
        /// </summary>
        public float Time { get; private set; }
        /// <summary>
        /// Gets or sets the value of the time ticks
        /// </summary>
        public long TimeTicks { get; private set; }
        /// <summary>
        /// Gets or sets the value of the frame count
        /// </summary>
        public long FrameCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the current save slot
        /// </summary>
        public int CurrentSaveSlot { get; private set; } = 1;
        /// <summary>
        /// Gets or sets the value of the primary fire held
        /// </summary>
        public bool PrimaryFireHeld { get; private set; }
        /// <summary>
        /// Gets or sets the value of the alt fire held
        /// </summary>
        public bool AltFireHeld { get; private set; }
        /// <summary>
        /// Gets the value of the notifications
        /// </summary>
        public IReadOnlyList<GameNotification> Notifications => _notifications;
        /// <summary>
        /// Gets the value of the objective text
        /// </summary>
        public string ObjectiveText => Level != null ? CombatDirector.ObjectiveText(this) : string.Empty;
        /// <summary>
        /// Gets or sets the value of the interaction prompt
        /// </summary>
        public string InteractionPrompt { get; private set; } = string.Empty;
        /// <summary>
        /// Gets the value of the last victory
        /// </summary>
        public bool LastVictory => _lastVictory;
        /// <summary>
        /// Gets the value of the last final
        /// </summary>
        public bool LastFinal => _lastFinal;
        /// <summary>
        /// Gets or sets the value of the last score
        /// </summary>
        public float LastScore { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last time
        /// </summary>
        public float LastTime { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last kills
        /// </summary>
        public int LastKills { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last secrets
        /// </summary>
        public int LastSecrets { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last level index
        /// </summary>
        public int LastLevelIndex { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last accuracy
        /// </summary>
        public float LastAccuracy { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last glory kills
        /// </summary>
        public int LastGloryKills { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last weak points
        /// </summary>
        public int LastWeakPoints { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last deaths
        /// </summary>
        public int LastDeaths { get; private set; }
        /// <summary>
        /// Gets or sets the value of the save directory
        /// </summary>
        public string SaveDirectory
        {
            get => SaveManager.SaveDirectory;
            set => SaveManager.SaveDirectory = value;
        }

        /// <summary>
        /// Gets the value of the player invulnerable
        /// </summary>
        public bool PlayerInvulnerable => Glory.PlayerInvulnerable || Chainsaw.PlayerInvulnerable;
        /// <summary>
        /// Gets the value of the boss active
        /// </summary>
        public bool BossActive => Bosses.IsBossActive;

        /// <summary>
        /// Requests the exit
        /// </summary>
        public void RequestExit() => _exitRequested = true;
        /// <summary>
        /// Toggles the debug
        /// </summary>
        public void ToggleDebug() => DebugEnabled = !DebugEnabled;
        /// <summary>
        /// Sets the debug using the specified enabled
        /// </summary>
        /// <param name="enabled">The enabled</param>
        public void SetDebug(bool enabled) => DebugEnabled = enabled;

        /// <summary>
        /// Looks the delta x
        /// </summary>
        /// <param name="deltaX">The delta</param>
        /// <param name="deltaY">The delta</param>
        public void Look(float deltaX, float deltaY)
        {
            if (Screen != GameScreen.Playing || Player.IsDead || Glory.Active) return;
            Player.Look(deltaX, deltaY, Settings.MouseSensitivity);
        }

        /// <summary>
        /// Sets the fire input using the specified primary
        /// </summary>
        /// <param name="primary">The primary</param>
        /// <param name="alt">The alt</param>
        public void SetFireInput(bool primary, bool alt)
        {
            if (Screen != GameScreen.Playing)
            {
                PrimaryFireHeld = false;
                AltFireHeld = false;
                _primaryPrevious = false;
                _altPrevious = false;
                return;
            }

            PrimaryFireHeld = primary;
            AltFireHeld = alt;
            if (!primary) _primaryPrevious = false;
            if (!alt) _altPrevious = false;
        }

        /// <summary>
        /// News the game
        /// </summary>
        public void NewGame() => NewGame(Settings.Difficulty);

        /// <summary>
        /// News the game using the specified difficulty
        /// </summary>
        /// <param name="difficulty">The difficulty</param>
        public void NewGame(Difficulty difficulty)
        {
            Settings.SetDifficulty(difficulty);
            Progress.ResetCampaign();
            Resources.ResetForLevel(false);
            StartLevel(0);
        }

        /// <summary>
        /// Continues the game
        /// </summary>
        /// <returns>The ok</returns>
        public bool ContinueGame()
        {
            if (!SaveManager.HasCheckpoint)
            {
                ShowNotification("NO CHECKPOINT FOUND", NotificationSeverity.Warning, 1.8f);
                QueueSound("empty");
                return false;
            }

            bool ok = SaveManager.LoadCheckpoint(this);
            if (!ok)
            {
                ShowNotification("CHECKPOINT CORRUPT", NotificationSeverity.Warning, 2f);
                QueueSound("empty");
            }

            return ok;
        }

        /// <summary>
        /// Starts the level using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        public void StartLevel(int index)
        {
            int safe = GameConfig.ClampInt(index, 0, GameConfig.LevelCount - 1);
            CurrentLevelIndex = safe;
            Level = LevelManager.BuildLevel(safe);
            ResetTransientSystems();
            Statistics.ResetLevel(safe);
            Settings.SetDifficulty(Settings.Difficulty);
            Resources.ResetForLevel(true);
            EnsureWeaponsForLevel(safe);
            Weapons.Reset(Resources);
            Player.Reset(Level.PlayerStart, Level.StartYaw);
            Screen = GameScreen.Playing;
            ClearTransientInput();
            _deathTimer = 0f;
            Flamethrower.Reset();
            Effects.Screen.Reset();
            ShowNotification(Level.Definition.Code + "  //  " + Level.Definition.Name, NotificationSeverity.Info, 3.4f);
            QueueSound("ui_click");
            SaveCheckpoint(false);
        }

        /// <summary>
        /// Resets the transient systems
        /// </summary>
        private void ResetTransientSystems()
        {
            Enemies.Reset();
            Projectiles.Reset();
            Effects.Reset();
            Bosses.Reset();
            DamageSystem.Reset();
            Glory.Reset();
            Chainsaw.Reset();
            Flamethrower.Reset();
            Grenades.Reset();
            CombatDirector.ResetForLevel(Level);
            EndMeatHook();
        }

        /// <summary>
        /// Clears the transient input
        /// </summary>
        private void ClearTransientInput()
        {
            _heldKeys.Clear();
            _justPressed.Clear();
            PrimaryFireHeld = false;
            AltFireHeld = false;
            _primaryPrevious = false;
            _altPrevious = false;
            InteractionPrompt = string.Empty;
        }

        /// <summary>
        /// Ensures the weapons for level using the specified level index
        /// </summary>
        /// <param name="levelIndex">The level index</param>
        private void EnsureWeaponsForLevel(int levelIndex)
        {
            UnlockWeaponWithMods(WeaponId.CombatShotgun);
            UnlockWeaponWithMods(WeaponId.HeavyAssaultRifle);
            for (int i = 0; i < levelIndex; i++)
            {
                LevelDefinition def = LevelManager.GetDefinition(i);
                if (def.HasRewardWeapon) UnlockWeaponWithMods(def.RewardWeapon);
            }
        }

        /// <summary>
        /// Unlocks the weapon with mods using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        public void UnlockWeaponWithMods(WeaponId id)
        {
            Resources.UnlockWeapon(id);
            Resources.UnlockMod(id, 0);
            Resources.UnlockMod(id, 1);
        }

        /// <summary>
        /// Unlocks the all weapons and mods
        /// </summary>
        public void UnlockAllWeaponsAndMods()
        {
            Resources.UnlockAll();
            Weapons.RefillAllMagazines();
        }

        /// <summary>
        /// Restarts the level
        /// </summary>
        public void RestartLevel()
        {
            if (Level == null)
            {
                NewGame();
                return;
            }

            StartLevel(CurrentLevelIndex);
        }

        /// <summary>
        /// Nexts the level
        /// </summary>
        /// <returns>The bool</returns>
        public bool NextLevel()
        {
            int next = CurrentLevelIndex + 1;
            if (next >= GameConfig.LevelCount) return false;
            StartLevel(next);
            return true;
        }

        /// <summary>
        /// Completes the level
        /// </summary>
        public void CompleteLevel()
        {
            if (Screen != GameScreen.Playing || Level == null) return;
            LastLevelIndex = CurrentLevelIndex;
            LastTime = Statistics.TimeSeconds;
            LastKills = Statistics.Kills;
            LastSecrets = Statistics.SecretsFound;
            LastAccuracy = Statistics.Accuracy;
            LastGloryKills = Statistics.GloryKills;
            LastWeakPoints = Statistics.WeakPointHits;
            LastDeaths = Statistics.Deaths;
            LastScore = Statistics.ComputeFinalScore();
            _lastVictory = true;
            Progress.CompleteLevel(CurrentLevelIndex, LastTime, LastScore);
            LevelDefinition def = Level.Definition;
            if (def.HasRewardWeapon) UnlockWeaponWithMods(def.RewardWeapon);
            _lastFinal = Progress.AllCompleted;
            SaveManager.SaveProgress(Progress);
            Screen = GameScreen.Results;
            ResultsMenu.Select(0);
            ClearTransientInput();
            Flamethrower.SetHeld(false);
            QueueSound("level_complete");
            ShowNotification("LEVEL COMPLETE  //  " + def.Name, NotificationSeverity.Positive, 3.2f);
        }

        /// <summary>
        /// Shows the defeat results
        /// </summary>
        private void ShowDefeatResults()
        {
            LastLevelIndex = CurrentLevelIndex;
            LastTime = Level != null ? Statistics.TimeSeconds : 0f;
            LastKills = Level != null ? Statistics.Kills : 0;
            LastSecrets = Level != null ? Statistics.SecretsFound : 0;
            LastAccuracy = Level != null ? Statistics.Accuracy : 0f;
            LastGloryKills = Level != null ? Statistics.GloryKills : 0;
            LastWeakPoints = Level != null ? Statistics.WeakPointHits : 0;
            LastDeaths = Level != null ? Statistics.Deaths : 1;
            LastScore = 0f;
            _lastVictory = false;
            _lastFinal = false;
            Screen = GameScreen.Results;
            ResultsMenu.Select(0);
            ClearTransientInput();
            Flamethrower.SetHeld(false);
        }

        /// <summary>
        /// Saves the checkpoint
        /// </summary>
        /// <returns>The bool</returns>
        public bool SaveCheckpoint() => SaveCheckpoint(true);

        /// <summary>
        /// Saves the checkpoint using the specified notify
        /// </summary>
        /// <param name="notify">The notify</param>
        /// <returns>The saved</returns>
        public bool SaveCheckpoint(bool notify)
        {
            if (Level == null) return false;
            bool saved = SaveManager.SaveCheckpoint(this);
            if (saved && notify)
            {
                ShowNotification("CHECKPOINT SAVED", NotificationSeverity.Positive, 1.8f);
                QueueSound("ui_click");
            }

            return saved;
        }

        /// <summary>
        /// Saves the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The saved</returns>
        public bool SaveSlot(int slot)
        {
            if (Level == null) return false;
            bool saved = SaveManager.SaveSlot(this, slot);
            if (saved)
            {
                CurrentSaveSlot = GameConfig.ClampInt(slot, 1, SaveManager.MaxSlot);
                ShowNotification("SLOT " + CurrentSaveSlot + " SAVED", NotificationSeverity.Positive, 1.6f);
                QueueSound("ui_click");
            }
            return saved;
        }

        /// <summary>
        /// Loads the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The loaded</returns>
        public bool LoadSlot(int slot)
        {
            bool loaded = SaveManager.LoadSlot(this, slot);
            if (loaded) CurrentSaveSlot = GameConfig.ClampInt(slot, 1, SaveManager.MaxSlot);
            return loaded;
        }

        /// <summary>
        /// Deletes the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        public bool DeleteSlot(int slot) => SaveManager.DeleteSlot(slot);
        /// <summary>
        /// Gets the slot summary using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The save summary</returns>
        public SaveSummary GetSlotSummary(int slot) => SaveManager.GetSlotSummary(slot);

        /// <summary>
        /// Applies the checkpoint using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        public void ApplyCheckpoint(CheckpointData data)
        {
            if (data == null) return;
            CurrentLevelIndex = GameConfig.ClampInt(data.LevelIndex, 0, GameConfig.LevelCount - 1);
            Level = LevelManager.BuildLevel(CurrentLevelIndex);
            ResetTransientSystems();
            Settings.SetDifficulty(data.Difficulty);
            Resources.ResetForLevel(true);
            Resources.ImportUnlocks(data.UnlockedWeapons, data.UnlockedMods, data.ActiveMods, data.Skills);
            Resources.RestoreState(data.Health, data.Armor, data.Ammo, data.Fuel, data.Grenades,
                data.MaxHealth, data.MaxArmor, data.MaxAmmo, data.MaxFuel);
            if (Resources.UnlockedWeaponCount == 0) EnsureWeaponsForLevel(CurrentLevelIndex);
            Weapons.Reset(Resources);
            for (int i = 0; i < GameConfig.WeaponCount; i++)
            {
                Weapons.SetMagazine((WeaponId)i, i < data.Magazines.Length ? data.Magazines[i] : 0);
            }

            Weapons.RestoreWeapon(Resources, data.CurrentWeapon, data.PreviousWeapon);
            Statistics.Restore(CurrentLevelIndex, data.Kills, data.BossKills, data.Shots, data.Hits, data.WeakPoints,
                data.Staggers, data.GloryKills, data.ChainsawKills, data.Waves, data.Summons, data.Secrets, data.Deaths,
                data.DamageDealt, data.DamageTaken, data.ArmorFromFlame, data.TimeSeconds, data.Score);
            for (int i = 0; i < Level.Arenas.Count && i < data.ArenasCompleted.Length; i++)
            {
                Level.Arenas[i].Completed = data.ArenasCompleted[i];
                Level.Arenas[i].Active = false;
            }

            CombatDirector.SyncCompletedArenas();
            if (Level.ExitPortal != null)
            {
                Level.ExitPortal.Active = CombatDirector.CompletedArenas >= CombatDirector.TotalArenas && CombatDirector.TotalArenas > 0;
            }

            Vec2 pos = new Vec2(data.PlayerX, data.PlayerY);
            if (!Level.Map.IsPositionFree(pos, GameConfig.PlayerRadius)) pos = Level.PlayerStart;
            Player.Reset(pos, data.Yaw);
            Player.Pitch = GameConfig.Clamp(data.Pitch, -GameConfig.MaxPitch, GameConfig.MaxPitch);
            Player.Z = Math.Max(0f, data.PlayerZ);
            Screen = GameScreen.Playing;
            ClearTransientInput();
            _deathTimer = 0f;
            Effects.Screen.Reset();
            ShowNotification("CHECKPOINT LOADED  //  " + Level.Definition.Name, NotificationSeverity.Positive, 2.8f);
            QueueSound("ui_click");
        }

        /// <summary>
        /// Pauses this instance
        /// </summary>
        public void Pause()
        {
            if (Screen != GameScreen.Playing) return;
            Screen = GameScreen.Paused;
            PauseMenu.Select(0);
            ClearTransientInput();
            Flamethrower.SetHeld(false);
            QueueSound("ui_click");
        }

        /// <summary>
        /// Resumes this instance
        /// </summary>
        public void Resume()
        {
            if (Screen == GameScreen.Paused)
            {
                Screen = GameScreen.Playing;
                QueueSound("ui_click");
            }
        }

        /// <summary>
        /// Returns the to main menu
        /// </summary>
        public void ReturnToMainMenu()
        {
            Screen = GameScreen.MainMenu;
            MainMenu.Select(0);
            ClearTransientInput();
            Flamethrower.SetHeld(false);
            QueueSound("ui_click");
        }

        /// <summary>
        /// Opens the level select
        /// </summary>
        public void OpenLevelSelect()
        {
            Screen = GameScreen.LevelSelect;
            _levelCardIndex = GameConfig.ClampInt(CurrentLevelIndex, 0, GameConfig.LevelCount - 1);
            QueueSound("ui_click");
        }

        /// <summary>
        /// Selects the level card using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        public void SelectLevelCard(int index) => _levelCardIndex = GameConfig.ClampInt(index, 0, GameConfig.LevelCount - 1);

        /// <summary>
        /// Moves the level card using the specified dx
        /// </summary>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        public void MoveLevelCard(int dx, int dy)
        {
            int col = _levelCardIndex % 4;
            int row = _levelCardIndex / 4;
            col = (col + dx + 4) % 4;
            row = (row + dy + 2) % 2;
            _levelCardIndex = row * 4 + col;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Confirms the level card
        /// </summary>
        /// <returns>The bool</returns>
        public bool ConfirmLevelCard()
        {
            if (!Progress.IsLevelUnlocked(_levelCardIndex))
            {
                ShowNotification("LEVEL LOCKED  //  COMPLETE PREVIOUS LEVEL", NotificationSeverity.Warning, 1.8f);
                QueueSound("empty");
                return false;
            }

            StartLevel(_levelCardIndex);
            return true;
        }

        /// <summary>
        /// Opens the options using the specified return screen
        /// </summary>
        /// <param name="returnScreen">The return screen</param>
        public void OpenOptions(GameScreen returnScreen)
        {
            _optionsReturnScreen = returnScreen == GameScreen.Options ? GameScreen.MainMenu : returnScreen;
            Screen = GameScreen.Options;
            _optionsRow = 0;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Closes the options
        /// </summary>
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
            int count = GameSettings.OptionRowCount;
            int next = (_optionsRow + delta) % count;
            if (next < 0) next += count;
            _optionsRow = next;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Selects the options row using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        public void SelectOptionsRow(int row) => _optionsRow = GameConfig.ClampInt(row, 0, GameSettings.OptionRowCount - 1);

        /// <summary>
        /// Adjusts the option using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        /// <param name="delta">The delta</param>
        public void AdjustOption(int row, float delta)
        {
            if (row >= 0 && row < GameSettings.OptionRowCount)
            {
                Settings.Adjust(row, delta);
                if (row == 6) ShowNotification(Settings.Fullscreen ? "FULLSCREEN ON" : "FULLSCREEN OFF", NotificationSeverity.Info, 1.3f);
                QueueSound("ui_click");
            }
        }

        /// <summary>
        /// Activates the options row
        /// </summary>
        public void ActivateOptionsRow()
        {
            if (_optionsRow == 8) OpenControls();
        }

        /// <summary>
        /// Opens the controls
        /// </summary>
        public void OpenControls()
        {
            Screen = GameScreen.Controls;
            _controlsRow = 0;
            _awaitingRebind = false;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Closes the controls
        /// </summary>
        public void CloseControls()
        {
            _awaitingRebind = false;
            Screen = GameScreen.Options;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Moves the controls row using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        public void MoveControlsRow(int delta)
        {
            if (_awaitingRebind) return;
            int count = ControlActions.Length;
            int next = (_controlsRow + delta) % count;
            if (next < 0) next += count;
            _controlsRow = next;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Selects the controls row using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        public void SelectControlsRow(int index) => _controlsRow = GameConfig.ClampInt(index, 0, ControlActions.Length - 1);
        /// <summary>
        /// Actions the for row using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The player action</returns>
        public PlayerAction ActionForRow(int index) => ControlActions[GameConfig.ClampInt(index, 0, ControlActions.Length - 1)];
        /// <summary>
        /// Gets the value of the control action count
        /// </summary>
        public int ControlActionCount => ControlActions.Length;

        /// <summary>
        /// Begins the rebind selected
        /// </summary>
        public void BeginRebindSelected()
        {
            if (Screen != GameScreen.Controls) return;
            _awaitingRebind = true;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Cancels the rebind
        /// </summary>
        public void CancelRebind()
        {
            _awaitingRebind = false;
            QueueSound("empty");
        }

        /// <summary>
        /// Completes the rebind using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The ok</returns>
        public bool CompleteRebind(ConsoleKey key)
        {
            if (!_awaitingRebind) return false;
            _awaitingRebind = false;
            if (key == ConsoleKey.Escape || key == ConsoleKey.None) return false;
            bool ok = Settings.Rebind(ActionForRow(_controlsRow), key);
            ShowNotification((ok ? "BOUND " : "INVALID KEY ") + ActionForRow(_controlsRow), ok ? NotificationSeverity.Positive : NotificationSeverity.Warning, 1.3f);
            QueueSound(ok ? "ui_click" : "ui_deny");
            return ok;
        }

        /// <summary>
        /// Resets the bindings
        /// </summary>
        public void ResetBindings()
        {
            Settings.ResetBindings();
            _awaitingRebind = false;
            QueueSound("ui_click");
        }

        /// <summary>
        /// Activates the main menu item using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        public void ActivateMainMenuItem(int index)
        {
            switch (index)
            {
                case 0: NewGame(); break;
                case 1: ContinueGame(); break;
                case 2: OpenLevelSelect(); break;
                case 3: OpenOptions(GameScreen.MainMenu); break;
                case 4: RequestExit(); break;
            }
        }

        /// <summary>
        /// Activates the pause item using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        public void ActivatePauseItem(int index)
        {
            switch (index)
            {
                case 0: Resume(); break;
                case 1: SaveCheckpoint(true); break;
                case 2: OpenOptions(GameScreen.Paused); break;
                case 3: StartLevel(CurrentLevelIndex); break;
                case 4: ReturnToMainMenu(); break;
            }
        }

        /// <summary>
        /// Activates the results item using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        public void ActivateResultsItem(int index)
        {
            if (index == 0)
            {
                if (_lastVictory)
                {
                    if (_lastFinal) OpenLevelSelect();
                    else NextLevel();
                }
                else
                {
                    RestartLevel();
                }
            }
            else if (index == 1)
            {
                OpenLevelSelect();
            }
            else if (index == 2)
            {
                ReturnToMainMenu();
            }
        }

        /// <summary>
        /// Shows the notification using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="severity">The severity</param>
        /// <param name="seconds">The seconds</param>
        public void ShowNotification(string text, NotificationSeverity severity = NotificationSeverity.Info, float seconds = 2.6f)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            for (int i = 0; i < _notifications.Count; i++)
            {
                if (_notifications[i].Text == text)
                {
                    _notifications[i].RemainingSeconds = Math.Max(_notifications[i].RemainingSeconds, seconds);
                    _notifications[i].Severity = severity;
                    return;
                }
            }

            _notifications.Add(new GameNotification
            {
                Text = text, Severity = severity, RemainingSeconds = Math.Max(0.4f, seconds), DurationSeconds = Math.Max(0.4f, seconds)
            });
            while (_notifications.Count > GameConfig.MaxNotifications) _notifications.RemoveAt(0);
        }

        /// <summary>
        /// Queues the sound using the specified cue
        /// </summary>
        /// <param name="cue">The cue</param>
        public void QueueSound(string cue)
        {
            if (string.IsNullOrEmpty(cue)) return;
            if (_soundCues.Count >= 48) _soundCues.RemoveAt(0);
            _soundCues.Add(cue);
        }

        /// <summary>
        /// Drains the sound cues
        /// </summary>
        /// <returns>The copy</returns>
        public List<string> DrainSoundCues()
        {
            List<string> copy = new List<string>(_soundCues);
            _soundCues.Clear();
            return copy;
        }

        /// <summary>
        /// Clears the held keys
        /// </summary>
        public void ClearHeldKeys()
        {
            ClearTransientInput();
        }

        /// <summary>
        /// Ises the action held using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        /// <returns>The bool</returns>
        private bool IsActionHeld(PlayerAction action)
        {
            ConsoleKey key = Settings.GetKey(action);
            if (key != ConsoleKey.None && _heldKeys.Contains(key)) return true;
            if (action == PlayerAction.MoveForward && _heldKeys.Contains(ConsoleKey.UpArrow)) return true;
            if (action == PlayerAction.MoveBackward && _heldKeys.Contains(ConsoleKey.DownArrow)) return true;
            if (action == PlayerAction.StrafeLeft && _heldKeys.Contains(ConsoleKey.LeftArrow)) return true;
            if (action == PlayerAction.StrafeRight && _heldKeys.Contains(ConsoleKey.RightArrow)) return true;
            return false;
        }

        /// <summary>
        /// Wases the just pressed action using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        /// <returns>The bool</returns>
        private bool WasJustPressedAction(PlayerAction action)
        {
            ConsoleKey key = Settings.GetKey(action);
            return key != ConsoleKey.None && _justPressed.Contains(key);
        }

        /// <summary>
        /// Ons the key pressed using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        public void OnKeyPressed(ConsoleKey key)
        {
            if (key == ConsoleKey.None) return;
            bool wasHeld = _heldKeys.Contains(key);
            _heldKeys.Add(key);
            if (!wasHeld) _justPressed.Add(key);

            if (_awaitingRebind && Screen == GameScreen.Controls)
            {
                CompleteRebind(key);
                _heldKeys.Remove(key);
                _justPressed.Remove(key);
                return;
            }

            if (key == ConsoleKey.F3)
            {
                ToggleDebug();
                return;
            }

            if (key == ConsoleKey.F5 && Screen == GameScreen.Playing)
            {
                SaveCheckpoint(true);
                return;
            }

            switch (Screen)
            {
                case GameScreen.MainMenu:
                    HandleMenuKeys(MainMenu, key, ActivateMainMenuItem, () => RequestExit());
                    break;
                case GameScreen.Paused:
                    HandleMenuKeys(PauseMenu, key, ActivatePauseItem, Resume);
                    break;
                case GameScreen.Results:
                    HandleMenuKeys(ResultsMenu, key, ActivateResultsItem, ReturnToMainMenu);
                    break;
                case GameScreen.LevelSelect:
                    HandleLevelSelectKey(key);
                    break;
                case GameScreen.Options:
                    HandleOptionsKey(key);
                    break;
                case GameScreen.Controls:
                    HandleControlsKey(key);
                    break;
                case GameScreen.Playing:
                    HandlePlayingKey(key);
                    break;
            }
        }

        /// <summary>
        /// Handles the menu keys using the specified menu
        /// </summary>
        /// <param name="menu">The menu</param>
        /// <param name="key">The key</param>
        /// <param name="activate">The activate</param>
        /// <param name="back">The back</param>
        private static void HandleMenuKeys(GameMenu menu, ConsoleKey key, Action<int> activate, Action back)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) menu.MoveSelection(-1);
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) menu.MoveSelection(1);
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) activate(menu.SelectedIndex);
            else if (key == ConsoleKey.Escape) back();
        }

        /// <summary>
        /// Handles the level select key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleLevelSelectKey(ConsoleKey key)
        {
            if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) MoveLevelCard(-1, 0);
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) MoveLevelCard(1, 0);
            else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) MoveLevelCard(0, -1);
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) MoveLevelCard(0, 1);
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) ConfirmLevelCard();
            else if (key == ConsoleKey.Escape) ReturnToMainMenu();
        }

        /// <summary>
        /// Handles the options key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleOptionsKey(ConsoleKey key)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) MoveOptionsRow(-1);
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) MoveOptionsRow(1);
            else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) AdjustOption(_optionsRow, -1f);
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) AdjustOption(_optionsRow, 1f);
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) ActivateOptionsRow();
            else if (key == ConsoleKey.Escape) CloseOptions();
        }

        /// <summary>
        /// Handles the controls key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleControlsKey(ConsoleKey key)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) MoveControlsRow(-1);
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) MoveControlsRow(1);
            else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) MoveControlsRow(-1);
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) MoveControlsRow(1);
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) BeginRebindSelected();
            else if (key == ConsoleKey.Escape) CloseControls();
            else if (key == ConsoleKey.F2) ResetBindings();
        }

        /// <summary>
        /// Handles the playing key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandlePlayingKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape)
            {
                Pause();
                return;
            }

            if (key >= ConsoleKey.D1 && key <= ConsoleKey.D8)
            {
                TrySelectWeaponSlot((int)(key - ConsoleKey.D1));
                return;
            }

            if (key >= ConsoleKey.NumPad1 && key <= ConsoleKey.NumPad8)
            {
                TrySelectWeaponSlot((int)(key - ConsoleKey.NumPad1));
                return;
            }

            foreach (PlayerAction action in ControlActions)
            {
                ConsoleKey bound = Settings.GetKey(action);
                if (bound == ConsoleKey.None || bound != key) continue;
                switch (action)
                {
                    case PlayerAction.Reload:
                        if (Weapons.BeginReload(Resources)) QueueSound("ui_click");
                        break;
                    case PlayerAction.Interact:
                        TryInteract();
                        break;
                    case PlayerAction.Chainsaw:
                        Chainsaw.TryActivate(this);
                        break;
                    case PlayerAction.PreviousWeapon:
                        if (Weapons.SwitchPrevious(Resources)) QueueSound("ui_click");
                        break;
                    case PlayerAction.Special:
                        ToggleSelectedMod();
                        break;
                    case PlayerAction.Fire:
                        TryUseWeapon(false);
                        break;
                    case PlayerAction.AltFire:
                        TryUseWeapon(true);
                        break;
                }
            }
        }

        /// <summary>
        /// Tries the select weapon slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        public bool TrySelectWeaponSlot(int slot)
        {
            if (slot < 0 || slot >= GameConfig.WeaponCount) return false;
            WeaponId id = (WeaponId)slot;
            if (!Resources.HasWeapon(id))
            {
                ShowNotification("WEAPON LOCKED  //  PROGRESS THE CAMPAIGN", NotificationSeverity.Warning, 1.5f);
                QueueSound("empty");
                return false;
            }

            if (Weapons.SwitchTo(Resources, id))
            {
                QueueSound("ui_click");
                return true;
            }

            return false;
        }

        /// <summary>
        /// Toggles the selected mod
        /// </summary>
        public void ToggleSelectedMod()
        {
            WeaponId id = Weapons.Current;
            bool has0 = Resources.IsModUnlocked(id, 0);
            bool has1 = Resources.IsModUnlocked(id, 1);
            if (!has1)
            {
                ShowNotification("MOD NOT UNLOCKED", NotificationSeverity.Warning, 1.4f);
                QueueSound("empty");
                return;
            }

            Resources.ToggleActiveMod(id);
            ShowNotification("MOD: " + CurrentModName(), NotificationSeverity.Info, 1.6f);
            QueueSound("ui_click");
        }

        /// <summary>
        /// Currents the mod name
        /// </summary>
        /// <returns>The string</returns>
        public string CurrentModName()
        {
            WeaponDefinition def = Weapons.Definition;
            int mod = Resources.GetActiveMod(def.Id);
            if (mod == 1 && Resources.IsModUnlocked(def.Id, 1)) return def.Mod1Name;
            return def.Mod0Name;
        }

        /// <summary>
        /// Ons the key held using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        public void OnKeyHeld(ConsoleKey key)
        {
            _heldKeys.Add(key);
        }

        /// <summary>
        /// Ons the key released using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        public void OnKeyReleased(ConsoleKey key)
        {
            _heldKeys.Remove(key);
        }

        /// <summary>
        /// Debugs the spawn enemy using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="position">The position</param>
        /// <returns>The </returns>
        public Enemy DebugSpawnEnemy(EnemyKind kind, Vec2? position = null)
        {
            if (Map == null) return null;
            Vec2 pos = position ?? (Player.Position + Player.Forward * 4f);
            if (!Map.IsPositionFree(pos, 0.4f)) pos = NavigationSystem.GridCenter(NavigationSystem.NearestWalkable(Map, pos));
            float facing = (float)Math.Atan2(Player.Position.Y - pos.Y, Player.Position.X - pos.X);
            Enemy e = Enemies.Spawn(kind, pos, facing, 0f);
            if (e != null)
            {
                e.State = EnemyAIState.Chase;
                e.RefreshOrientation(Player.Position);
            }
            return e;
        }

        /// <summary>
        /// Updates the delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            float dt = Math.Min(deltaTime, 0.1f);
            FrameCount++;
            if (Screen == GameScreen.Playing)
            {
                UpdatePlaying(dt);
            }
            else
            {
                UpdateNotifications(dt);
            }

            _justPressed.Clear();
        }

        /// <summary>
        /// Updates the playing using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdatePlaying(float dt)
        {
            Time += dt;
            TimeTicks++;
            Statistics.AddTime(dt);
            WorldMap map = Map;
            if (map == null || Level == null) return;

            bool frozen = Glory.Active || Chainsaw.Active || Player.IsDead;
            Effects.Camera = Player;
            PlayerInputFrame input = new PlayerInputFrame();
            if (!frozen)
            {
                input.MoveForward = (IsActionHeld(PlayerAction.MoveForward) ? 1f : 0f) - (IsActionHeld(PlayerAction.MoveBackward) ? 1f : 0f);
                input.Strafe = (IsActionHeld(PlayerAction.StrafeRight) ? 1f : 0f) - (IsActionHeld(PlayerAction.StrafeLeft) ? 1f : 0f);
                input.JumpPressed = WasJustPressedAction(PlayerAction.Jump);
                input.SprintHeld = IsActionHeld(PlayerAction.Sprint) && !Settings.ShiftDashMode;
                input.DashPressed = WasJustPressedAction(PlayerAction.Dash) || (Settings.ShiftDashMode && WasJustPressedAction(PlayerAction.Sprint));
                input.ShiftDashMode = Settings.ShiftDashMode;
            }

            Player.Update(map, dt, input);
            if (Player.JustJumped) QueueSound("jump");
            if (Player.JustDashed) QueueSound("dash");
            if (Player.JustLanded && !Player.IsDead) Player.AddShake(0.05f);
            UpdateMeatHook(dt);
            HandleFireInput();
            Weapons.Update(dt, Resources);
            if (!Player.IsDead && !Glory.Active && !Chainsaw.Active && !Weapons.IsReloading && !Weapons.IsSwitching &&
                Weapons.CurrentRuntime.MagazineAmmo <= 0 && Resources.Ammo > 0.5f)
            {
                Weapons.BeginReload(Resources);
            }

            bool flameHeld = !Player.IsDead && !Glory.Active && !Chainsaw.Active && !Weapons.IsSwitching && !Weapons.IsReloading &&
                             IsActionHeld(PlayerAction.Flamethrower);
            Flamethrower.SetHeld(flameHeld);
            Flamethrower.Update(this, dt);
            Glory.Update(this, dt);
            Chainsaw.Update(this, dt);
            Grenades.Update(dt);
            CombatDirector.Update(this, dt);
            Enemies.Update(this, dt);
            Enemies.Separate();
            Bosses.Update(this, dt);
            Projectiles.Update(this, dt);
            UpdatePickups();
            UpdateFeatures(dt);
            Effects.LevelEmbers(dt, false);
            Effects.Update(dt);
            UpdateNotifications(dt);
            UpdateInteractionPrompt();

            if (Player.IsDead)
            {
                _deathTimer += dt;
                if (_deathTimer >= GameConfig.ResultsDelay && Screen == GameScreen.Playing)
                {
                    ShowDefeatResults();
                }
            }
        }

        /// <summary>
        /// Updates the interaction prompt
        /// </summary>
        private void UpdateInteractionPrompt()
        {
            if (Player.IsDead || Level == null)
            {
                InteractionPrompt = string.Empty;
                return;
            }

            if (Glory.PromptVisible)
            {
                InteractionPrompt = "E  //  GLORY KILL";
                return;
            }

            if (Chainsaw.FindTarget(this) != null && Resources.Fuel >= GameConfig.ChainsawFuelPerExecution)
            {
                InteractionPrompt = "F  //  CHAINSAW EXECUTION";
                return;
            }

            for (int i = 0; i < Level.Map.Features.Count; i++)
            {
                WorldFeature f = Level.Map.Features[i];
                if (f.Kind == WorldFeatureKind.Secret && !f.Collected && Vec2.Distance(Player.Position, f.Position) <= GameConfig.InteractRange)
                {
                    InteractionPrompt = "E  //  RECOVER SECRET";
                    return;
                }
            }

            if (Level.ExitPortal != null && Level.ExitPortal.Active &&
                Vec2.Distance(Player.Position, Level.ExitPortal.Position) <= GameConfig.InteractRange)
            {
                InteractionPrompt = "E  //  EXTRACT";
                return;
            }

            InteractionPrompt = string.Empty;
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
                if (_notifications[i].RemainingSeconds <= 0f) _notifications.RemoveAt(i);
            }
        }
    }
}
