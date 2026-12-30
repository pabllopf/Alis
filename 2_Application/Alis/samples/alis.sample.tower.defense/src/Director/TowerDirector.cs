// --------------------------------------------------------------------------
//  File:TowerDirector.cs
//  Alis: Tower Defense - Last Bastion - immediate-mode input routing and frame orchestration
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    ///     Immediate-mode input and presentation director for Last Bastion. Translates keyboard and
    ///     pointer input into game commands, advances the simulation with real delta time, drives
    ///     the ALIS AudioEngine facade and draws the complete game through <see cref="UiBatch" />.
    /// </summary>
    public sealed partial class TowerDirector : ImmediateModeGame
    {
        /// <summary>
        /// The tower game
        /// </summary>
        private readonly TowerGame _game = new TowerGame();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The audio
        /// </summary>
        private TowerAudio _audio;
        /// <summary>
        /// The time
        /// </summary>
        private float _time;
        /// <summary>
        /// The smoothed fps
        /// </summary>
        private float _smoothedFps = 60f;
        /// <summary>
        /// The last delta time
        /// </summary>
        private float _lastDeltaTime;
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
        /// The last master
        /// </summary>
        private float _lastMaster = -1f;
        /// <summary>
        /// The last music
        /// </summary>
        private float _lastMusic = -1f;
        /// <summary>
        /// The last sfx
        /// </summary>
        private float _lastSfx = -1f;
        /// <summary>
        /// The hurt flash
        /// </summary>
        private float _hurtFlash;
        /// <summary>
        /// The buff flash
        /// </summary>
        private float _buffFlash;
        /// <summary>
        /// The wave flash
        /// </summary>
        private float _waveFlash;
        /// <summary>
        /// The curse flash
        /// </summary>
        private float _curseFlash;

        /// <summary>Gets the simulation driven by this director.</summary>
        public TowerGame Game => _game;

        /// <summary>Gets the logical design width.</summary>
        protected override float DesignWidth => TowerConfig.DesignWidth;

        /// <summary>Gets the logical design height.</summary>
        protected override float DesignHeight => TowerConfig.DesignHeight;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static TowerDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Initializes audio and starts the menu music.</summary>
        protected override void OnGameStart()
        {
            _audio = new TowerAudio();
            _audio.ApplySettings(_game.Settings);
            CacheVolumes();
            UpdateMusic();
        }

        /// <summary>Routes pointer input, advances the simulation, plays cues and updates audio.</summary>
        /// <param name="deltaTime">Clamped frame seconds.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            _lastDeltaTime = deltaTime;
            if (deltaTime > 0.0001f)
            {
                float instant = 1f / deltaTime;
                _smoothedFps += (instant - _smoothedFps) * 0.08f;
            }

            if (Context?.Pointer != null && Context.Pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
                _mouseX = logical.X;
                _mouseY = logical.Y;
                _mouseValid = true;
            }
            else
            {
                _mouseValid = false;
            }

            HandlePointer();
            if (_game.Screen == TowerScreen.Playing)
            {
                _game.Update(deltaTime);
            }

            if (_hurtFlash > 0f) _hurtFlash = Math.Max(0f, _hurtFlash - deltaTime);
            if (_buffFlash > 0f) _buffFlash = Math.Max(0f, _buffFlash - deltaTime);
            if (_waveFlash > 0f) _waveFlash = Math.Max(0f, _waveFlash - deltaTime);
            if (_curseFlash > 0f) _curseFlash = Math.Max(0f, _curseFlash - deltaTime);
            List<string> cues = _game.DrainSoundCues();
            for (int i = 0; i < cues.Count; i++)
            {
                _audio?.PlaySfx(cues[i]);
                if (cues[i] == "sfx_base_hit" || cues[i] == "sfx_base_critical")
                {
                    _hurtFlash = Math.Max(_hurtFlash, cues[i] == "sfx_base_critical" ? 0.45f : 0.24f);
                }
                else if (cues[i] == "sfx_build" || cues[i] == "sfx_upgrade" || cues[i] == "sfx_wave_clear")
                {
                    _buffFlash = Math.Max(_buffFlash, cues[i] == "sfx_wave_clear" ? 0.32f : 0.22f);
                }
                else if (cues[i] == "sfx_wave_start" || cues[i] == "sfx_victory")
                {
                    _waveFlash = Math.Max(_waveFlash, cues[i] == "sfx_victory" ? 0.5f : 0.26f);
                }
                else if (cues[i] == "sfx_curse")
                {
                    _curseFlash = Math.Max(_curseFlash, 0.4f);
                }
            }

            SyncAudioSettings();
            UpdateMusic();
            if (_audio != null)
            {
                _audio.Update(deltaTime);
            }

            if (_game.ExitRequested)
            {
                Context?.Exit();
            }
        }

        /// <summary>Routes key presses for gameplay, menus, options and debug/fullscreen.</summary>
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

            if (key == ConsoleKey.F3)
            {
                _game.ToggleDebug();
                _audio?.PlaySfx("sfx_ui_click", 0.5f);
                return;
            }

            if (_game.Screen == TowerScreen.Options)
            {
                HandleOptionsKey(key);
                return;
            }

            if (_game.Screen == TowerScreen.HowToPlay)
            {
                if (key == ConsoleKey.Escape || key == ConsoleKey.Enter || key == ConsoleKey.Spacebar ||
                    key == ConsoleKey.Backspace)
                {
                    _game.ReturnFromHowToPlay();
                    _audio?.PlaySfx("sfx_ui_click", 0.65f);
                }

                return;
            }

            if (_game.Screen == TowerScreen.Playing)
            {
                HandlePlayingKey(key);
                return;
            }

            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _game.NavigateMenu(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.NavigateMenu(1);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                _audio?.PlaySfx("sfx_ui_click", 0.7f);
                _game.MenuActivate();
            }
            else if (key == ConsoleKey.Escape)
            {
                if (_game.Screen == TowerScreen.MainMenu)
                {
                    _game.RequestExit();
                }
                else
                {
                    _game.MenuBack();
                    _audio?.PlaySfx("sfx_ui_click", 0.6f);
                }
            }
        }

        /// <summary>Stops audio and releases resources.</summary>
        protected override void OnGameExit()
        {
            if (_audio != null)
            {
                _audio.Dispose();
                _audio = null;
            }
        }

        /// <summary>Renders the current screen directly into a batch (used by headless UI tests).</summary>
        /// <param name="ui">Target UI batch.</param>
        internal void RenderForTest(UiBatch ui)
        {
            DrawGame(ui, UiViewport.Fit(1280, 720, TowerConfig.DesignWidth, TowerConfig.DesignHeight));
        }

        /// <summary>
        /// Handles the options key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleOptionsKey(ConsoleKey key)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _game.MoveOptionsRow(-1);
                _audio?.PlaySfx("sfx_ui_hover");
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.MoveOptionsRow(1);
                _audio?.PlaySfx("sfx_ui_hover");
            }
            else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
            {
                if (_game.OptionsRowIndex < 3)
                {
                    _game.AdjustOption(_game.OptionsRowIndex, -0.1f);
                }
            }
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D)
            {
                if (_game.OptionsRowIndex < 3)
                {
                    _game.AdjustOption(_game.OptionsRowIndex, 0.1f);
                }
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                _audio?.PlaySfx("sfx_ui_click", 0.65f);
                _game.ActivateOptionsRow();
            }
            else if (key == ConsoleKey.Escape || key == ConsoleKey.Backspace)
            {
                _game.CloseOptions();
                _audio?.PlaySfx("sfx_ui_click", 0.65f);
            }
        }

        /// <summary>
        /// Handles the playing key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandlePlayingKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape)
            {
                if (_game.IsPlacingTower)
                {
                    _game.CancelBuild();
                }
                else if (_game.SelectedTower != null)
                {
                    _game.DeselectTower();
                }
                else
                {
                    _game.Pause();
                }

                _audio?.PlaySfx("sfx_ui_click", 0.6f);
                return;
            }

            if (key == ConsoleKey.P)
            {
                _game.Pause();
                _audio?.PlaySfx("sfx_ui_click", 0.6f);
                return;
            }

            if (key == ConsoleKey.D1 || key == ConsoleKey.NumPad1)
            {
                ToggleBuildHotkey(TowerKind.Archer);
            }
            else if (key == ConsoleKey.D2 || key == ConsoleKey.NumPad2)
            {
                ToggleBuildHotkey(TowerKind.Cannon);
            }
            else if (key == ConsoleKey.D3 || key == ConsoleKey.NumPad3)
            {
                ToggleBuildHotkey(TowerKind.Magic);
            }
            else if (key == ConsoleKey.D4 || key == ConsoleKey.NumPad4)
            {
                ToggleBuildHotkey(TowerKind.Ice);
            }
            else if (key == ConsoleKey.D5 || key == ConsoleKey.NumPad5)
            {
                ToggleBuildHotkey(TowerKind.Lightning);
            }
            else if (key == ConsoleKey.Spacebar || key == ConsoleKey.N)
            {
                if (_game.StartWaveNow())
                {
                    // wave_start cue is queued by the game
                }
                else
                {
                    _audio?.PlaySfx("sfx_ui_deny", 0.45f);
                }
            }
            else if (key == ConsoleKey.Tab)
            {
                _game.CycleGameSpeed();
            }
            else if (key == ConsoleKey.T)
            {
                _game.CycleSelectedTargeting();
            }
            else if (key == ConsoleKey.U)
            {
                _game.UpgradeSelectedTower();
            }
            else if (key == ConsoleKey.X)
            {
                _game.SellSelectedTower();
            }
        }

        /// <summary>
        /// Toggles the build hotkey using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        private void ToggleBuildHotkey(TowerKind kind)
        {
            if (_game.SelectedBuildKind == kind)
            {
                _game.CancelBuild();
                _audio?.PlaySfx("sfx_ui_click", 0.55f);
                return;
            }

            _game.SelectBuild(kind);
        }

        /// <summary>
        /// Handles the pointer
        /// </summary>
        private void HandlePointer()
        {
            if (Context?.Pointer == null || !Context.Pointer.HasData || !_mouseValid)
            {
                return;
            }

            if (Context.Pointer.WasPressed(PointerButton.Left))
            {
                HandleLeftClick();
            }

            if (Context.Pointer.WasPressed(PointerButton.Right) && _game.Screen == TowerScreen.Playing)
            {
                if (_game.IsPlacingTower)
                {
                    _game.CancelBuild();
                }
                else
                {
                    _game.DeselectTower();
                }

                _audio?.PlaySfx("sfx_ui_click", 0.55f);
            }
        }

        /// <summary>
        /// Handles the left click
        /// </summary>
        private void HandleLeftClick()
        {
            switch (_game.Screen)
            {
                case TowerScreen.MainMenu:
                case TowerScreen.Paused:
                case TowerScreen.GameOver:
                case TowerScreen.Victory:
                {
                    UiMenu menu = _game.ActiveMenu();
                    int hit = TowerUiLayout.HitTestMenu(menu, _mouseX, _mouseY, _game.Screen);
                    if (hit >= 0)
                    {
                        menu.Select(hit);
                        _audio?.PlaySfx("sfx_ui_click", 0.7f);
                        _game.MenuActivate();
                    }

                    return;
                }
                case TowerScreen.HowToPlay:
                    if (TowerUiLayout.HowToPlayBackButton.Contains(_mouseX, _mouseY))
                    {
                        _game.ReturnFromHowToPlay();
                        _audio?.PlaySfx("sfx_ui_click", 0.65f);
                    }

                    return;
                case TowerScreen.Options:
                    HandleOptionsClick();
                    return;
                case TowerScreen.Playing:
                    HandlePlayingClick();
                    return;
            }
        }

        /// <summary>
        /// Handles the options click
        /// </summary>
        private void HandleOptionsClick()
        {
            for (int row = 0; row < 3; row++)
            {
                if (TowerUiLayout.OptionMinus(row).Contains(_mouseX, _mouseY))
                {
                    _game.SelectOptionsRow(row);
                    _game.AdjustOption(row, -0.1f);
                    return;
                }

                if (TowerUiLayout.OptionPlus(row).Contains(_mouseX, _mouseY))
                {
                    _game.SelectOptionsRow(row);
                    _game.AdjustOption(row, 0.1f);
                    return;
                }

                if (TowerUiLayout.OptionRow(row).Contains(_mouseX, _mouseY))
                {
                    _game.SelectOptionsRow(row);
                    _audio?.PlaySfx("sfx_ui_hover");
                    return;
                }
            }

            if (TowerUiLayout.OptionRow(3).Contains(_mouseX, _mouseY) ||
                TowerUiLayout.OptionsBackButton.Contains(_mouseX, _mouseY))
            {
                _game.SelectOptionsRow(3);
                _game.CloseOptions();
                _audio?.PlaySfx("sfx_ui_click", 0.65f);
            }
        }

        /// <summary>
        /// Handles the playing click
        /// </summary>
        private void HandlePlayingClick()
        {
            if (TowerUiLayout.StartWaveButton.Contains(_mouseX, _mouseY))
            {
                if (!_game.StartWaveNow())
                {
                    _audio?.PlaySfx("sfx_ui_deny", 0.45f);
                }

                return;
            }

            if (TowerUiLayout.SpeedButton.Contains(_mouseX, _mouseY))
            {
                _game.CycleGameSpeed();
                return;
            }

            if (TowerUiLayout.PauseButton.Contains(_mouseX, _mouseY))
            {
                _game.Pause();
                _audio?.PlaySfx("sfx_ui_click", 0.6f);
                return;
            }

            if (_mouseY >= TowerConfig.BuildPanelTop)
            {
                int slot = TowerUiLayout.HitTestBuildButton(_mouseX, _mouseY);
                if (slot >= 0)
                {
                    TowerKind kind = (TowerKind) slot;
                    if (_game.SelectedBuildKind == kind)
                    {
                        _game.CancelBuild();
                        _audio?.PlaySfx("sfx_ui_click", 0.55f);
                    }
                    else
                    {
                        _game.SelectBuild(kind);
                    }

                    return;
                }

                if (_game.SelectedTower != null)
                {
                    if (TowerUiLayout.UpgradeButton.Contains(_mouseX, _mouseY))
                    {
                        _game.UpgradeSelectedTower();
                        return;
                    }

                    if (TowerUiLayout.SellButton.Contains(_mouseX, _mouseY))
                    {
                        _game.SellSelectedTower();
                        return;
                    }

                    if (TowerUiLayout.TargetButton.Contains(_mouseX, _mouseY))
                    {
                        _game.CycleSelectedTargeting();
                        return;
                    }
                }

                return;
            }

            if (!_mouseValid || !_game.Map.WorldToCell(_mouseX, _mouseY, out int cellX, out int cellY))
            {
                return;
            }

            if (_game.IsPlacingTower)
            {
                GridCell cell = _game.Map.GetCell(cellX, cellY);
                if (cell != null && cell.Occupied)
                {
                    _game.CancelBuild();
                    _game.SelectTowerAtCell(cellX, cellY);
                    return;
                }

                _game.TryBuildTower(_game.SelectedBuildKind.Value, cellX, cellY);
            }
            else if (!_game.SelectTowerAtCell(cellX, cellY))
            {
                _game.DeselectTower();
            }
        }

        /// <summary>
        /// Updates the music
        /// </summary>
        private void UpdateMusic()
        {
            if (_audio == null)
            {
                return;
            }

            string desired = _game.Screen == TowerScreen.Playing || _game.Screen == TowerScreen.Paused
                ? "music_battle"
                : "music_menu";
            _audio.SetMusic(desired);
        }

        /// <summary>
        /// Caches the volumes
        /// </summary>
        private void CacheVolumes()
        {
            _lastMaster = _game.Settings.MasterVolume;
            _lastMusic = _game.Settings.MusicVolume;
            _lastSfx = _game.Settings.SfxVolume;
        }

        /// <summary>
        /// Syncs the audio settings
        /// </summary>
        private void SyncAudioSettings()
        {
            if (_audio == null)
            {
                return;
            }

            TowerSettings settings = _game.Settings;
            if (Math.Abs(settings.MasterVolume - _lastMaster) > 0.0001f ||
                Math.Abs(settings.MusicVolume - _lastMusic) > 0.0001f ||
                Math.Abs(settings.SfxVolume - _lastSfx) > 0.0001f)
            {
                CacheVolumes();
                _audio.ApplySettings(settings);
            }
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
        /// Hases the image for test using the specified resource
        /// </summary>
        /// <param name="resource">The resource</param>
        /// <returns>The bool</returns>
        internal bool HasImageForTest(string resource)
        {
            return GetImage(resource) != null;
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
    }
}
