// --------------------------------------------------------------------------
//  File:RopeGame.cs
//  Alis: ROPEBOUND - Physics Adventure - core state, menus, options and frame loop
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Complete ROPEBOUND simulation independent of rendering/input devices. Partial files
    ///     hold gameplay/physics stepping, player interaction, level flow, persistence and the
    ///     PHYSICS LAB sandbox.
    /// </summary>
    public sealed partial class RopeGame
    {
        /// <summary>
        /// The world
        /// </summary>
        private readonly PhysicsWorld _world;
        /// <summary>
        /// The ropes
        /// </summary>
        private readonly RopeManager _ropes;
        /// <summary>
        /// The effects
        /// </summary>
        private readonly RopeEffects _effects;
        /// <summary>
        /// The rope settings
        /// </summary>
        private readonly RopeSettings _settings = new RopeSettings();
        /// <summary>
        /// The camera
        /// </summary>
        private readonly Camera2D _camera = new Camera2D();
        /// <summary>
        /// The level manager
        /// </summary>
        private readonly LevelManager _levelManager = new LevelManager();
        /// <summary>
        /// The puzzle manager
        /// </summary>
        private readonly PuzzleManager _puzzles = new PuzzleManager();
        /// <summary>
        /// The physics debug
        /// </summary>
        private readonly PhysicsDebug _debug = new PhysicsDebug();
        /// <summary>
        /// The rope progress
        /// </summary>
        private readonly RopeProgress _progress = new RopeProgress();
        /// <summary>
        /// The save manager
        /// </summary>
        private readonly RopeSaveManager _saveManager;
        /// <summary>
        /// The lab
        /// </summary>
        private readonly PhysicsLab _lab;
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _soundCues = new List<string>();
        /// <summary>
        /// The main menu
        /// </summary>
        private RopeScreen _screen = RopeScreen.MainMenu;
        /// <summary>
        /// The playing
        /// </summary>
        private RopeScreen _pausedFromScreen = RopeScreen.Playing;
        /// <summary>
        /// The main menu
        /// </summary>
        private RopeScreen _optionsReturnScreen = RopeScreen.MainMenu;
        /// <summary>
        /// The is lab mode
        /// </summary>
        private bool _isLabMode;
        /// <summary>
        /// The options row
        /// </summary>
        private int _optionsRow;
        /// <summary>
        /// The level select index
        /// </summary>
        private int _levelSelectIndex;
        /// <summary>
        /// The exit requested
        /// </summary>
        private bool _exitRequested;
        /// <summary>
        /// The empty
        /// </summary>
        private string _bannerText = string.Empty;
        /// <summary>
        /// The banner timer
        /// </summary>
        private float _bannerTimer;
        /// <summary>
        /// The empty
        /// </summary>
        private string _noticeText = string.Empty;
        /// <summary>
        /// The notice timer
        /// </summary>
        private float _noticeTimer;
        /// <summary>
        /// The visual time
        /// </summary>
        private float _visualTime;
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
        /// The victory new best
        /// </summary>
        private bool _victoryNewBest;

        /// <summary>Initializes menus, world, rope manager, lab, effects and save manager.</summary>
        public RopeGame()
        {
            _world = new PhysicsWorld();
            _ropes = new RopeManager(_world, _world.Constraints);
            _effects = new RopeEffects();
            _lab = new PhysicsLab(_world, _ropes, _world.Constraints);
            _saveManager = new RopeSaveManager();
            MainMenu = new UiMenu(new[] { "PLAY", "LEVEL SELECT", "PHYSICS LAB", "OPTIONS", "EXIT" });
            PauseMenu = new UiMenu(new[] { "RESUME", "RESTART", "OPTIONS", "MAIN MENU" });
            VictoryMenu = new UiMenu(new[] { "NEXT LEVEL", "REPLAY", "LEVEL SELECT", "MAIN MENU" });
            _screen = RopeScreen.MainMenu;
            _optionsReturnScreen = RopeScreen.MainMenu;
            _pausedFromScreen = RopeScreen.Playing;
        }

        /// <summary>Gets active top-level screen.</summary>
        public RopeScreen Screen => _screen;

        /// <summary>Gets whether the active session is the Physics Lab (including paused/options).</summary>
        public bool IsLabMode => _isLabMode;

        /// <summary>Gets screen that opened the pause menu.</summary>
        public RopeScreen PausedFromScreen => _pausedFromScreen;

        /// <summary>Gets physics world.</summary>
        public PhysicsWorld World => _world;

        /// <summary>Gets rope manager.</summary>
        public RopeManager Ropes => _ropes;

        /// <summary>Gets constraint solver.</summary>
        public ConstraintSolver Solver => _world.Constraints;

        /// <summary>Gets effects facade.</summary>
        public RopeEffects Effects => _effects;

        /// <summary>Gets session settings.</summary>
        public RopeSettings Settings => _settings;

        /// <summary>Gets camera.</summary>
        public Camera2D Camera => _camera;

        /// <summary>Gets campaign progress.</summary>
        public RopeProgress Progress => _progress;

        /// <summary>Gets level manager.</summary>
        public LevelManager LevelManager => _levelManager;

        /// <summary>Gets puzzle manager.</summary>
        public PuzzleManager PuzzleManager => _puzzles;

        /// <summary>Gets Physics Lab sandbox.</summary>
        public PhysicsLab Lab => _lab;

        /// <summary>Gets debug renderer/flags.</summary>
        public PhysicsDebug Debug => _debug;

        /// <summary>Gets main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets victory menu.</summary>
        public UiMenu VictoryMenu { get; }

        /// <summary>Gets banner text.</summary>
        public string BannerText => _bannerText;

        /// <summary>Gets banner remaining time.</summary>
        public float BannerTimer => _bannerTimer;

        /// <summary>Gets notice text.</summary>
        public string NoticeText => _noticeText;

        /// <summary>Gets notice remaining time.</summary>
        public float NoticeTimer => _noticeTimer;

        /// <summary>Gets whether exit was requested.</summary>
        public bool ExitRequested => _exitRequested;

        /// <summary>Gets options row index.</summary>
        public int OptionsRowIndex => _optionsRow;

        /// <summary>Gets options row count.</summary>
        public int OptionsRowCount => RopeSettings.OptionRowCount;

        /// <summary>Gets selected level-select card index.</summary>
        public int LevelSelectIndex => _levelSelectIndex;

        /// <summary>Gets current screen shake X offset.</summary>
        public float ShakeX => _shakeX;

        /// <summary>Gets current screen shake Y offset.</summary>
        public float ShakeY => _shakeY;

        /// <summary>Gets whether debug master overlay is active.</summary>
        public bool DebugEnabled => _debug.Enabled;

        /// <summary>Gets whether simulation is paused by screen/options/lab pause.</summary>
        public bool IsSimulationPaused => _screen == RopeScreen.Paused || _screen == RopeScreen.Options ||
                                          _screen == RopeScreen.Victory || _screen == RopeScreen.LevelSelect ||
                                          _screen == RopeScreen.MainMenu ||
                                          (_isLabMode && _screen == RopeScreen.PhysicsLab && _lab.Paused);

        /// <summary>Gets or sets save file path.</summary>
        public string SaveFilePath
        {
            get => _saveManager.SaveFilePath;
            set => _saveManager.SaveFilePath = value;
        }

        /// <summary>Gets whether a progress save file exists.</summary>
        public bool HasSave => _saveManager.HasSave();

        /// <summary>Gets whether the last completed level was a new best/unlock.</summary>
        public bool VictoryNewBest => _victoryNewBest;

        /// <summary>Queues a sound cue id.</summary>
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

        /// <summary>Drains queued sound cue ids.</summary>
        public List<string> DrainSoundCues()
        {
            List<string> copy = new List<string>(_soundCues);
            _soundCues.Clear();
            return copy;
        }

        /// <summary>Shows centered banner.</summary>
        public void ShowBanner(string text, float seconds)
        {
            _bannerText = text ?? string.Empty;
            _bannerTimer = Math.Max(0f, seconds);
        }

        /// <summary>Shows toast notice.</summary>
        public void ShowNotice(string text, float seconds)
        {
            _noticeText = text ?? string.Empty;
            _noticeTimer = Math.Max(0f, seconds);
        }

        /// <summary>Requests application exit.</summary>
        public void RequestExit()
        {
            _exitRequested = true;
        }

        /// <summary>Toggles master debug overlay.</summary>
        public void ToggleDebug()
        {
            _debug.Enabled = !_debug.Enabled;
        }

        /// <summary>Sets master debug overlay.</summary>
        public void SetDebug(bool enabled)
        {
            _debug.Enabled = enabled;
        }

        /// <summary>Toggles an individual debug visualization layer.</summary>
        public void ToggleDebugFlag(DebugFlag flag)
        {
            _debug.Toggle(flag);
        }

        /// <summary>Sets an individual debug visualization layer.</summary>
        public void SetDebugFlag(DebugFlag flag, bool enabled)
        {
            _debug.Set(flag, enabled);
        }

        /// <summary>Returns whether a debug visualization layer is enabled.</summary>
        public bool IsDebugFlagEnabled(DebugFlag flag)
        {
            return _debug.IsEnabled(flag);
        }

        /// <summary>Applies screen shake if enabled in settings.</summary>
        internal void Shake(float intensity, float duration)
        {
            if (!_settings.ScreenShake || intensity <= 0f || duration <= 0f)
            {
                return;
            }

            if (intensity >= _shakeIntensity || _shakeTime <= 0f)
            {
                _shakeIntensity = intensity;
                _shakeDuration = duration;
                _shakeTime = duration;
            }
        }

        /// <summary>Loads campaign progress from the configured save path.</summary>
        public bool LoadProgress()
        {
            RopeProgress loaded = _saveManager.Load();
            if (loaded == null)
            {
                return false;
            }

            _progress.Reset();
            for (int i = 0; i < RopeConfig.LevelCount; i++)
            {
                if (loaded.IsCompleted(i))
                {
                    _progress.CompleteLevel(i, loaded.GetBestTime(i), loaded.GetBestAttempts(i));
                }
            }

            return true;
        }

        /// <summary>Saves campaign progress to the configured save path.</summary>
        public bool SaveProgress()
        {
            return _saveManager.Save(_progress);
        }

        /// <summary>Resets campaign progress and deletes the save file.</summary>
        public void ResetProgress()
        {
            _progress.Reset();
            _saveManager.Delete();
        }

        /// <summary>Opens options from a parent screen.</summary>
        public void OpenOptions(RopeScreen returnScreen)
        {
            _optionsReturnScreen = returnScreen;
            _screen = RopeScreen.Options;
            _optionsRow = 0;
            QueueSound("ui_click");
        }

        /// <summary>Closes options returning to parent screen.</summary>
        public void CloseOptions()
        {
            _screen = _optionsReturnScreen;
        }

        /// <summary>Moves options selection.</summary>
        public void MoveOptionsRow(int delta)
        {
            int count = OptionsRowCount;
            int next = (_optionsRow + delta) % count;
            if (next < 0)
            {
                next += count;
            }

            _optionsRow = next;
            QueueSound("ui_click");
        }

        /// <summary>Selects options row directly.</summary>
        public void SelectOptionsRow(int row)
        {
            _optionsRow = Vec.ClampInt(row, 0, OptionsRowCount - 1);
        }

        /// <summary>Adjusts an option row.</summary>
        public void AdjustOption(int row, float delta)
        {
            if (row >= 0 && row <= 3)
            {
                if (row == 3)
                {
                    if (delta != 0f)
                    {
                        _settings.ScreenShake = !_settings.ScreenShake;
                    }
                }
                else
                {
                    _settings.Adjust(row, delta);
                }

                QueueSound("ui_click");
            }
        }

        /// <summary>Activates options row (Back closes).</summary>
        public void ActivateOptionsRow()
        {
            if (_optionsRow == 4)
            {
                CloseOptions();
                QueueSound("ui_click");
            }
        }

        /// <summary>Gets active UiMenu for current screen, or null.</summary>
        public UiMenu ActiveMenu()
        {
            switch (_screen)
            {
                case RopeScreen.MainMenu: return MainMenu;
                case RopeScreen.Paused: return PauseMenu;
                case RopeScreen.Victory: return VictoryMenu;
                default: return null;
            }
        }

        /// <summary>Navigates active menu selection.</summary>
        public void NavigateMenu(int delta)
        {
            UiMenu menu = ActiveMenu();
            if (menu != null)
            {
                menu.MoveSelection(delta);
                QueueSound("ui_click");
            }
        }

        /// <summary>Activates current menu selection.</summary>
        public void MenuActivate()
        {
            if (_screen == RopeScreen.Options)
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
                case RopeScreen.MainMenu:
                    if (item == "PLAY")
                    {
                        StartLevel(GetNextPlayableLevel());
                    }
                    else if (item == "LEVEL SELECT")
                    {
                        OpenLevelSelect();
                    }
                    else if (item == "PHYSICS LAB")
                    {
                        StartLab();
                    }
                    else if (item == "OPTIONS")
                    {
                        OpenOptions(RopeScreen.MainMenu);
                    }
                    else if (item == "EXIT")
                    {
                        RequestExit();
                    }

                    break;
                case RopeScreen.Paused:
                    if (item == "RESUME")
                    {
                        Resume();
                    }
                    else if (item == "RESTART")
                    {
                        if (_isLabMode)
                        {
                            RestartLab();
                        }
                        else
                        {
                            RestartLevel();
                        }
                    }
                    else if (item == "OPTIONS")
                    {
                        OpenOptions(RopeScreen.Paused);
                    }
                    else if (item == "MAIN MENU")
                    {
                        ReturnToMenu();
                    }

                    break;
                case RopeScreen.Victory:
                    if (item == "NEXT LEVEL")
                    {
                        if (_levelManager.HasNext)
                        {
                            StartLevel(_levelManager.CurrentIndex + 1);
                        }
                        else
                        {
                            OpenLevelSelect();
                        }
                    }
                    else if (item == "REPLAY")
                    {
                        StartLevel(_levelManager.CurrentIndex);
                    }
                    else if (item == "LEVEL SELECT")
                    {
                        OpenLevelSelect();
                    }
                    else if (item == "MAIN MENU")
                    {
                        ReturnToMenu();
                    }

                    break;
            }
        }

        /// <summary>Performs menu back action for active screen.</summary>
        public void MenuBack()
        {
            switch (_screen)
            {
                case RopeScreen.MainMenu:
                    RequestExit();
                    break;
                case RopeScreen.Paused:
                    Resume();
                    break;
                case RopeScreen.Options:
                    CloseOptions();
                    break;
                case RopeScreen.Victory:
                    OpenLevelSelect();
                    break;
                case RopeScreen.LevelSelect:
                    CloseLevelSelect();
                    break;
                case RopeScreen.PhysicsLab:
                    Pause();
                    break;
            }
        }

        /// <summary>Opens level selection screen.</summary>
        public void OpenLevelSelect()
        {
            _isLabMode = false;
            _screen = RopeScreen.LevelSelect;
            _levelSelectIndex = GetNextPlayableLevel();
            if (!_progress.IsUnlocked(_levelSelectIndex))
            {
                _levelSelectIndex = 0;
            }

            QueueSound("ui_click");
        }

        /// <summary>Closes level select returning to main menu.</summary>
        public void CloseLevelSelect()
        {
            _screen = RopeScreen.MainMenu;
            MainMenu.Select(0);
            QueueSound("ui_click");
        }

        /// <summary>Moves level selection card index with wrapping.</summary>
        public void MoveLevelSelect(int delta)
        {
            int count = RopeConfig.LevelCount;
            int next = (_levelSelectIndex + delta) % count;
            if (next < 0)
            {
                next += count;
            }

            _levelSelectIndex = next;
            QueueSound("ui_click");
        }

        /// <summary>Selects level card directly.</summary>
        public void SelectLevelCard(int index)
        {
            _levelSelectIndex = Vec.ClampInt(index, 0, RopeConfig.LevelCount - 1);
        }

        /// <summary>Starts selected level if unlocked.</summary>
        public bool ConfirmLevelSelect()
        {
            if (!_progress.IsUnlocked(_levelSelectIndex))
            {
                ShowNotice("LOCKED - COMPLETE PREVIOUS LEVEL", 1.8f);
                QueueSound("ui_deny");
                return false;
            }

            StartLevel(_levelSelectIndex);
            return true;
        }

        /// <summary>Gets first unlocked not-yet-completed level, or 0 when all completed.</summary>
        public int GetNextPlayableLevel()
        {
            for (int i = 0; i < RopeConfig.LevelCount; i++)
            {
                if (_progress.IsUnlocked(i) && !_progress.IsCompleted(i))
                {
                    return i;
                }
            }

            return 0;
        }

        /// <summary>Pauses current gameplay/lab session.</summary>
        public void Pause()
        {
            if (_screen == RopeScreen.Playing || (_screen == RopeScreen.PhysicsLab && _isLabMode))
            {
                _pausedFromScreen = _screen;
                _screen = RopeScreen.Paused;
                PauseMenu.Select(0);
                QueueSound("ui_click");
            }
        }

        /// <summary>Resumes paused session.</summary>
        public void Resume()
        {
            if (_screen == RopeScreen.Paused)
            {
                _screen = _pausedFromScreen;
                QueueSound("ui_click");
            }
        }

        /// <summary>Returns to main menu, clearing active world state.</summary>
        public void ReturnToMenu()
        {
            _screen = RopeScreen.MainMenu;
            _isLabMode = false;
            _pausedFromScreen = RopeScreen.Playing;
            _level = null;
            _player = null;
            _playerBody = null;
            _grab = null;
            _world.Clear();
            _effects.Clear();
            _puzzles.ClearEvents();
            _reportedBrokenRopes.Clear();
            _ropeCreakCooldown = 0f;
            MainMenu.Select(0);
            ReleaseInputState();
        }

        /// <summary>Main frame update. Physics advances in fixed substeps on active screens.</summary>
        /// <param name="deltaTime">Real frame seconds.</param>
        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            float dt = Math.Min(deltaTime, RopeConfig.MaxFrameDelta);
            _visualTime += dt;
            if (_bannerTimer > 0f)
            {
                _bannerTimer = Math.Max(0f, _bannerTimer - dt);
            }

            if (_noticeTimer > 0f)
            {
                _noticeTimer = Math.Max(0f, _noticeTimer - dt);
            }

            UpdateShake(dt);

            if (_screen == RopeScreen.Playing && !_isLabMode)
            {
                UpdatePlayFrame(dt);
            }
            else if (_screen == RopeScreen.PhysicsLab && _isLabMode)
            {
                UpdateLabFrame(dt);
            }
            else
            {
                _effects.Update(dt);
            }
        }

        /// <summary>
        /// Updates the shake using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateShake(float dt)
        {
            if (!_settings.ScreenShake || _shakeTime <= 0f)
            {
                _shakeTime = 0f;
                _shakeIntensity = 0f;
                _shakeX = 0f;
                _shakeY = 0f;
                return;
            }

            _shakeTime = Math.Max(0f, _shakeTime - dt);
            float factor = _shakeDuration > 0f ? _shakeTime / _shakeDuration : 0f;
            float amp = _shakeIntensity * factor;
            _shakeX = (float) Math.Sin(_visualTime * 113f) * amp;
            _shakeY = (float) Math.Cos(_visualTime * 91f) * amp;
            if (_shakeTime <= 0f)
            {
                _shakeIntensity = 0f;
                _shakeX = 0f;
                _shakeY = 0f;
            }
        }
    }
}
