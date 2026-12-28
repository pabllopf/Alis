// --------------------------------------------------------------------------
//  File: InfernalGame.cs
//  Alis: INFERNAL PROTOCOL - root game state, campaign flow, menus, input and frame update
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    public sealed partial class InfernalGame
    {
        private readonly List<GameNotification> _notifications = new List<GameNotification>();
        private readonly List<string> _soundCues = new List<string>();
        private readonly HashSet<ConsoleKey> _heldKeys = new HashSet<ConsoleKey>();
        private readonly HashSet<ConsoleKey> _justPressed = new HashSet<ConsoleKey>();
        private static readonly PlayerAction[] ControlActions = (PlayerAction[])Enum.GetValues(typeof(PlayerAction));
        private float _deathTimer;
        private bool _exitRequested;
        private GameScreen _optionsReturnScreen = GameScreen.MainMenu;
        private int _optionsRow;
        private int _controlsRow;
        private int _levelCardIndex;
        private bool _awaitingRebind;
        private bool _lastVictory;
        private bool _lastFinal;

        public InfernalGame()
        {
            MainMenu = new GameMenu("NEW GAME", "CONTINUE", "LEVEL SELECT", "SETTINGS", "EXIT");
            PauseMenu = new GameMenu("RESUME", "SAVE CHECKPOINT", "SETTINGS", "RESTART LEVEL", "MAIN MENU");
            ResultsMenu = new GameMenu("NEXT LEVEL", "LEVEL SELECT", "MAIN MENU");
            Screen = GameScreen.MainMenu;
        }

        public GameSettings Settings { get; } = new GameSettings();
        public LevelRuntime Level { get; private set; }
        public WorldMap Map => Level != null ? Level.Map : null;
        public PlayerController Player { get; } = new PlayerController();
        public PlayerResources Resources { get; } = new PlayerResources();
        public WeaponManager Weapons { get; } = new WeaponManager();
        public WeaponManager WeaponManager => Weapons;
        public ProjectileSystem Projectiles { get; } = new ProjectileSystem();
        public DamageSystem DamageSystem { get; } = new DamageSystem();
        public EnemyManager Enemies { get; } = new EnemyManager();
        public BossManager Bosses { get; } = new BossManager();
        public CombatDirector CombatDirector { get; } = new CombatDirector();
        public GloryKillSystem Glory { get; } = new GloryKillSystem();
        public ChainsawSystem Chainsaw { get; } = new ChainsawSystem();
        public FlamethrowerSystem Flamethrower { get; } = new FlamethrowerSystem();
        public GrenadeSystem Grenades { get; } = new GrenadeSystem();
        public ExplosionSystem Effects { get; } = new ExplosionSystem();
        public GameStatistics Statistics { get; } = new GameStatistics();
        public CampaignProgress Progress { get; } = new CampaignProgress();
        public SaveManager SaveManager { get; } = new SaveManager();
        public GameMenu MainMenu { get; }
        public GameMenu PauseMenu { get; }
        public GameMenu ResultsMenu { get; }

        public GameScreen Screen { get; private set; }
        public GameScreen OptionsReturnScreen => _optionsReturnScreen;
        public int CurrentLevelIndex { get; private set; }
        public int OptionsRowIndex => _optionsRow;
        public int ControlsRowIndex => _controlsRow;
        public int LevelCardIndex => _levelCardIndex;
        public bool AwaitingRebind => _awaitingRebind;
        public bool ExitRequested => _exitRequested;
        public bool IsPlaying => Screen == GameScreen.Playing;
        public bool IsPaused => Screen == GameScreen.Paused;
        public bool DebugEnabled { get; private set; }
        public bool DebugGodMode { get; set; }
        public float Time { get; private set; }
        public long TimeTicks { get; private set; }
        public long FrameCount { get; private set; }
        public int CurrentSaveSlot { get; private set; } = 1;
        public bool PrimaryFireHeld { get; private set; }
        public bool AltFireHeld { get; private set; }
        public IReadOnlyList<GameNotification> Notifications => _notifications;
        public string ObjectiveText => Level != null ? CombatDirector.ObjectiveText(this) : string.Empty;
        public string InteractionPrompt { get; private set; } = string.Empty;
        public bool LastVictory => _lastVictory;
        public bool LastFinal => _lastFinal;
        public float LastScore { get; private set; }
        public float LastTime { get; private set; }
        public int LastKills { get; private set; }
        public int LastSecrets { get; private set; }
        public int LastLevelIndex { get; private set; }
        public float LastAccuracy { get; private set; }
        public int LastGloryKills { get; private set; }
        public int LastWeakPoints { get; private set; }
        public int LastDeaths { get; private set; }
        public string SaveDirectory
        {
            get => SaveManager.SaveDirectory;
            set => SaveManager.SaveDirectory = value;
        }

        public bool PlayerInvulnerable => Glory.PlayerInvulnerable || Chainsaw.PlayerInvulnerable;
        public bool BossActive => Bosses.IsBossActive;

        public void RequestExit() => _exitRequested = true;
        public void ToggleDebug() => DebugEnabled = !DebugEnabled;
        public void SetDebug(bool enabled) => DebugEnabled = enabled;

        public void Look(float deltaX, float deltaY)
        {
            if (Screen != GameScreen.Playing || Player.IsDead || Glory.Active) return;
            Player.Look(deltaX, deltaY, Settings.MouseSensitivity);
        }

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

        public void NewGame() => NewGame(Settings.Difficulty);

        public void NewGame(Difficulty difficulty)
        {
            Settings.SetDifficulty(difficulty);
            Progress.ResetCampaign();
            Resources.ResetForLevel(false);
            StartLevel(0);
        }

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

        public void UnlockWeaponWithMods(WeaponId id)
        {
            Resources.UnlockWeapon(id);
            Resources.UnlockMod(id, 0);
            Resources.UnlockMod(id, 1);
        }

        public void UnlockAllWeaponsAndMods()
        {
            Resources.UnlockAll();
            Weapons.RefillAllMagazines();
        }

        public void RestartLevel()
        {
            if (Level == null)
            {
                NewGame();
                return;
            }

            StartLevel(CurrentLevelIndex);
        }

        public bool NextLevel()
        {
            int next = CurrentLevelIndex + 1;
            if (next >= GameConfig.LevelCount) return false;
            StartLevel(next);
            return true;
        }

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

        public bool SaveCheckpoint() => SaveCheckpoint(true);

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

        public bool LoadSlot(int slot)
        {
            bool loaded = SaveManager.LoadSlot(this, slot);
            if (loaded) CurrentSaveSlot = GameConfig.ClampInt(slot, 1, SaveManager.MaxSlot);
            return loaded;
        }

        public bool DeleteSlot(int slot) => SaveManager.DeleteSlot(slot);
        public SaveSummary GetSlotSummary(int slot) => SaveManager.GetSlotSummary(slot);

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

        public void Pause()
        {
            if (Screen != GameScreen.Playing) return;
            Screen = GameScreen.Paused;
            PauseMenu.Select(0);
            ClearTransientInput();
            Flamethrower.SetHeld(false);
            QueueSound("ui_click");
        }

        public void Resume()
        {
            if (Screen == GameScreen.Paused)
            {
                Screen = GameScreen.Playing;
                QueueSound("ui_click");
            }
        }

        public void ReturnToMainMenu()
        {
            Screen = GameScreen.MainMenu;
            MainMenu.Select(0);
            ClearTransientInput();
            Flamethrower.SetHeld(false);
            QueueSound("ui_click");
        }

        public void OpenLevelSelect()
        {
            Screen = GameScreen.LevelSelect;
            _levelCardIndex = GameConfig.ClampInt(CurrentLevelIndex, 0, GameConfig.LevelCount - 1);
            QueueSound("ui_click");
        }

        public void SelectLevelCard(int index) => _levelCardIndex = GameConfig.ClampInt(index, 0, GameConfig.LevelCount - 1);

        public void MoveLevelCard(int dx, int dy)
        {
            int col = _levelCardIndex % 4;
            int row = _levelCardIndex / 4;
            col = (col + dx + 4) % 4;
            row = (row + dy + 2) % 2;
            _levelCardIndex = row * 4 + col;
            QueueSound("ui_click");
        }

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

        public void OpenOptions(GameScreen returnScreen)
        {
            _optionsReturnScreen = returnScreen == GameScreen.Options ? GameScreen.MainMenu : returnScreen;
            Screen = GameScreen.Options;
            _optionsRow = 0;
            QueueSound("ui_click");
        }

        public void CloseOptions()
        {
            Screen = _optionsReturnScreen;
            QueueSound("ui_click");
        }

        public void MoveOptionsRow(int delta)
        {
            int count = GameSettings.OptionRowCount;
            int next = (_optionsRow + delta) % count;
            if (next < 0) next += count;
            _optionsRow = next;
            QueueSound("ui_click");
        }

        public void SelectOptionsRow(int row) => _optionsRow = GameConfig.ClampInt(row, 0, GameSettings.OptionRowCount - 1);

        public void AdjustOption(int row, float delta)
        {
            if (row >= 0 && row < GameSettings.OptionRowCount)
            {
                Settings.Adjust(row, delta);
                if (row == 6) ShowNotification(Settings.Fullscreen ? "FULLSCREEN ON" : "FULLSCREEN OFF", NotificationSeverity.Info, 1.3f);
                QueueSound("ui_click");
            }
        }

        public void ActivateOptionsRow()
        {
            if (_optionsRow == 8) OpenControls();
        }

        public void OpenControls()
        {
            Screen = GameScreen.Controls;
            _controlsRow = 0;
            _awaitingRebind = false;
            QueueSound("ui_click");
        }

        public void CloseControls()
        {
            _awaitingRebind = false;
            Screen = GameScreen.Options;
            QueueSound("ui_click");
        }

        public void MoveControlsRow(int delta)
        {
            if (_awaitingRebind) return;
            int count = ControlActions.Length;
            int next = (_controlsRow + delta) % count;
            if (next < 0) next += count;
            _controlsRow = next;
            QueueSound("ui_click");
        }

        public void SelectControlsRow(int index) => _controlsRow = GameConfig.ClampInt(index, 0, ControlActions.Length - 1);
        public PlayerAction ActionForRow(int index) => ControlActions[GameConfig.ClampInt(index, 0, ControlActions.Length - 1)];
        public int ControlActionCount => ControlActions.Length;

        public void BeginRebindSelected()
        {
            if (Screen != GameScreen.Controls) return;
            _awaitingRebind = true;
            QueueSound("ui_click");
        }

        public void CancelRebind()
        {
            _awaitingRebind = false;
            QueueSound("empty");
        }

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

        public void ResetBindings()
        {
            Settings.ResetBindings();
            _awaitingRebind = false;
            QueueSound("ui_click");
        }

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

        public void QueueSound(string cue)
        {
            if (string.IsNullOrEmpty(cue)) return;
            if (_soundCues.Count >= 48) _soundCues.RemoveAt(0);
            _soundCues.Add(cue);
        }

        public List<string> DrainSoundCues()
        {
            List<string> copy = new List<string>(_soundCues);
            _soundCues.Clear();
            return copy;
        }

        public void ClearHeldKeys()
        {
            ClearTransientInput();
        }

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

        private bool WasJustPressedAction(PlayerAction action)
        {
            ConsoleKey key = Settings.GetKey(action);
            return key != ConsoleKey.None && _justPressed.Contains(key);
        }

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

        private static void HandleMenuKeys(GameMenu menu, ConsoleKey key, Action<int> activate, Action back)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) menu.MoveSelection(-1);
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) menu.MoveSelection(1);
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) activate(menu.SelectedIndex);
            else if (key == ConsoleKey.Escape) back();
        }

        private void HandleLevelSelectKey(ConsoleKey key)
        {
            if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) MoveLevelCard(-1, 0);
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) MoveLevelCard(1, 0);
            else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) MoveLevelCard(0, -1);
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) MoveLevelCard(0, 1);
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) ConfirmLevelCard();
            else if (key == ConsoleKey.Escape) ReturnToMainMenu();
        }

        private void HandleOptionsKey(ConsoleKey key)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) MoveOptionsRow(-1);
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) MoveOptionsRow(1);
            else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) AdjustOption(_optionsRow, -1f);
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) AdjustOption(_optionsRow, 1f);
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) ActivateOptionsRow();
            else if (key == ConsoleKey.Escape) CloseOptions();
        }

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

        public string CurrentModName()
        {
            WeaponDefinition def = Weapons.Definition;
            int mod = Resources.GetActiveMod(def.Id);
            if (mod == 1 && Resources.IsModUnlocked(def.Id, 1)) return def.Mod1Name;
            return def.Mod0Name;
        }

        public void OnKeyHeld(ConsoleKey key)
        {
            _heldKeys.Add(key);
        }

        public void OnKeyReleased(ConsoleKey key)
        {
            _heldKeys.Remove(key);
        }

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
