// --------------------------------------------------------------------------
//  File:RopeDirector.cs
//  Alis: ROPEBOUND - Physics Adventure - input, audio and frame orchestration
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.RopePhysics
{
    /// <summary>ALIS ImmediateModeGame director for RopeBound.</summary>
    public sealed partial class RopeDirector : ImmediateModeGame
    {
        /// <summary>
        /// The rope game
        /// </summary>
        private readonly RopeGame _game = new RopeGame();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images =
            new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The audio
        /// </summary>
        private RopeAudio _audio;
        /// <summary>
        /// The time
        /// </summary>
        private float _time;
        /// <summary>
        /// The last delta
        /// </summary>
        private float _lastDelta;
        /// <summary>
        /// The smoothed fps
        /// </summary>
        private float _smoothedFps = 60f;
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
        /// The up
        /// </summary>
        private bool _up;
        /// <summary>
        /// The down
        /// </summary>
        private bool _down;
        /// <summary>
        /// The left
        /// </summary>
        private bool _left;
        /// <summary>
        /// The right
        /// </summary>
        private bool _right;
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
        /// The last shake
        /// </summary>
        private bool _lastShake = true;
        /// <summary>
        /// The lab param row
        /// </summary>
        private int _labParamRow;
        /// <summary>
        /// The hurt flash
        /// </summary>
        private float _hurtFlash;
        /// <summary>
        /// The pickup flash
        /// </summary>
        private float _pickupFlash;

        /// <summary>Gets simulation driven by this director.</summary>
        public RopeGame Game => _game;

        /// <summary>Gets logical design width.</summary>
        protected override float DesignWidth => RopeConfig.DesignWidth;

        /// <summary>Gets logical design height.</summary>
        protected override float DesignHeight => RopeConfig.DesignHeight;

        /// <summary>Gets selected lab parameter row (keyboard lab navigation).</summary>
        public int LabParamRow => _labParamRow;

        /// <summary>Sets selected lab parameter row.</summary>
        public void SetLabParamRow(int row)
        {
            _labParamRow = Vec.ClampInt(row, 0, 7);
        }

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static RopeDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Initializes audio and loads progress.</summary>
        protected override void OnGameStart()
        {
            _audio = new RopeAudio();
            _audio.ApplySettings(_game.Settings);
            CacheVolumes();
            _game.LoadProgress();
            UpdateMusic();
        }

        /// <summary>Disposes audio.</summary>
        protected override void OnGameExit()
        {
            if (_audio != null)
            {
                _audio.Dispose();
                _audio = null;
            }
        }

        /// <summary>Updates input, simulation, sounds and presentation each frame.</summary>
        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            _lastDelta = deltaTime;
            if (_hurtFlash > 0f) _hurtFlash = Math.Max(0f, _hurtFlash - deltaTime);
            if (_pickupFlash > 0f) _pickupFlash = Math.Max(0f, _pickupFlash - deltaTime);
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

            if (_game.Screen == RopeScreen.Playing && !_game.IsLabMode)
            {
                _game.SetMoveInput((_right ? 1f : 0f) - (_left ? 1f : 0f),
                    (_down ? 1f : 0f) - (_up ? 1f : 0f));
                _game.SetRunHeld(Context?.Modifiers.HasFlag(KeyModifiers.Shift) == true);
            }
            else
            {
                _game.SetMoveInput(0f, 0f);
                _game.SetRunHeld(false);
            }

            _game.Update(deltaTime);

            List<string> cues = _game.DrainSoundCues();
            for (int i = 0; i < cues.Count; i++)
            {
                _audio?.PlaySfx(cues[i]);
                if (cues[i] == "hurt" || cues[i] == "death")
                {
                    _hurtFlash = cues[i] == "death" ? 0.5f : 0.3f;
                }
                else if (cues[i] == "checkpoint" || cues[i] == "victory")
                {
                    _pickupFlash = cues[i] == "victory" ? 0.55f : 0.28f;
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

        /// <summary>Routes key presses for menus, lab and gameplay.</summary>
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
                _audio?.PlaySfx("ui_click", 0.5f);
                return;
            }

            if (_game.Screen == RopeScreen.Options)
            {
                HandleOptionsKey(key);
                return;
            }

            if (_game.Screen == RopeScreen.MainMenu || _game.Screen == RopeScreen.Paused ||
                _game.Screen == RopeScreen.Victory)
            {
                HandleMenuKey(key);
                return;
            }

            if (_game.Screen == RopeScreen.LevelSelect)
            {
                HandleLevelSelectKey(key);
                return;
            }

            if (_game.Screen == RopeScreen.PhysicsLab)
            {
                HandleLabKey(key);
                return;
            }

            if (_game.Screen == RopeScreen.Playing)
            {
                UpdateMovementKey(key, true);
                HandlePlayingKey(key);
            }
        }

        /// <summary>Updates held movement keys.</summary>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            if (_game.Screen == RopeScreen.Playing && !_game.IsLabMode)
            {
                UpdateMovementKey(key, true);
            }
        }

        /// <summary>Releases held movement keys.</summary>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            UpdateMovementKey(key, false);
        }

        /// <summary>
        /// Updates the movement key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="down">The down</param>
        private void UpdateMovementKey(ConsoleKey key, bool down)
        {
            if (key == ConsoleKey.W || key == ConsoleKey.UpArrow)
            {
                _up = down;
            }
            else if (key == ConsoleKey.S || key == ConsoleKey.DownArrow)
            {
                _down = down;
            }
            else if (key == ConsoleKey.A || key == ConsoleKey.LeftArrow)
            {
                _left = down;
            }
            else if (key == ConsoleKey.D || key == ConsoleKey.RightArrow)
            {
                _right = down;
            }
        }

        /// <summary>
        /// Handles the menu key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleMenuKey(ConsoleKey key)
        {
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
                _audio?.PlaySfx("ui_click", 0.7f);
                _game.MenuActivate();
            }
            else if (key == ConsoleKey.Escape)
            {
                if (_game.Screen == RopeScreen.MainMenu)
                {
                    _game.RequestExit();
                }
                else
                {
                    _game.MenuBack();
                    _audio?.PlaySfx("ui_click", 0.6f);
                }
            }
        }

        /// <summary>
        /// Handles the options key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleOptionsKey(ConsoleKey key)
        {
            int row = _game.OptionsRowIndex;
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _game.MoveOptionsRow(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.MoveOptionsRow(1);
            }
            else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
            {
                _game.AdjustOption(row, row == 3 ? -1f : -0.1f);
            }
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D)
            {
                _game.AdjustOption(row, row == 3 ? 1f : 0.1f);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                _game.ActivateOptionsRow();
            }
            else if (key == ConsoleKey.Escape || key == ConsoleKey.Backspace)
            {
                _game.CloseOptions();
                _audio?.PlaySfx("ui_click", 0.65f);
            }
        }

        /// <summary>
        /// Handles the level select key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleLevelSelectKey(ConsoleKey key)
        {
            if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
            {
                _game.MoveLevelSelect(-1);
            }
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D)
            {
                _game.MoveLevelSelect(1);
            }
            else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _game.MoveLevelSelect(-4);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.MoveLevelSelect(4);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                _audio?.PlaySfx("ui_click", 0.7f);
                _game.ConfirmLevelSelect();
            }
            else if (key == ConsoleKey.Escape || key == ConsoleKey.Backspace)
            {
                _game.CloseLevelSelect();
                _audio?.PlaySfx("ui_click", 0.6f);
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
                _game.Pause();
                _audio?.PlaySfx("ui_click", 0.6f);
            }
            else if (key == ConsoleKey.Spacebar)
            {
                _game.RequestJump();
            }
            else if (key == ConsoleKey.E)
            {
                _game.TryInteract();
            }
        }

        /// <summary>
        /// Handles the lab key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleLabKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape)
            {
                _game.Pause();
                _audio?.PlaySfx("ui_click", 0.6f);
                return;
            }

            if (key >= ConsoleKey.D1 && key <= ConsoleKey.D7)
            {
                int tool = (int) (key - ConsoleKey.D1);
                if (tool >= 0 && tool <= 6)
                {
                    _game.SelectLabTool((LabTool) tool);
                }

                return;
            }

            if (key == ConsoleKey.Spacebar)
            {
                _game.ToggleLabPause();
                return;
            }

            if (key == ConsoleKey.N)
            {
                _game.LabSingleStep();
                return;
            }

            if (key == ConsoleKey.R)
            {
                _game.RestartLab();
                return;
            }

            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _labParamRow = (_labParamRow + 7) % 8;
                _audio?.PlaySfx("ui_click", 0.5f);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _labParamRow = (_labParamRow + 1) % 8;
                _audio?.PlaySfx("ui_click", 0.5f);
            }
            else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
            {
                _game.AdjustLabParameter(_labParamRow, -1f);
            }
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D)
            {
                _game.AdjustLabParameter(_labParamRow, 1f);
            }
            else if (key == ConsoleKey.Q)
            {
                _game.AdjustLabParameter(0, -1f);
            }
            else if (key == ConsoleKey.Z)
            {
                _game.AdjustLabParameter(0, 1f);
            }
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

            bool left = Context.Pointer.WasPressed(PointerButton.Left);
            bool right = Context.Pointer.WasPressed(PointerButton.Right);
            if (!left && !right)
            {
                return;
            }

            HandlePointerAction(left, right);
        }

        /// <summary>
        /// Handles the pointer action using the specified left
        /// </summary>
        /// <param name="left">The left</param>
        /// <param name="right">The right</param>
        private void HandlePointerAction(bool left, bool right)
        {
            if (_game.Screen == RopeScreen.Options)
            {
                if (left)
                {
                    HandleOptionsClick();
                }

                return;
            }

            if (_game.Screen == RopeScreen.MainMenu || _game.Screen == RopeScreen.Paused ||
                _game.Screen == RopeScreen.Victory)
            {
                if (left)
                {
                    UiMenu menu = _game.ActiveMenu();
                    int hit = RopeUiLayout.HitTestMenu(menu, _mouseX, _mouseY, _game.Screen);
                    if (hit >= 0)
                    {
                        menu.Select(hit);
                        _audio?.PlaySfx("ui_click", 0.7f);
                        _game.MenuActivate();
                    }
                }

                return;
            }

            if (_game.Screen == RopeScreen.LevelSelect)
            {
                if (left)
                {
                    for (int i = 0; i < RopeConfig.LevelCount; i++)
                    {
                        if (RopeUiLayout.LevelCard(i).Contains(_mouseX, _mouseY))
                        {
                            _game.SelectLevelCard(i);
                            _game.ConfirmLevelSelect();
                            return;
                        }
                    }
                }

                return;
            }

            // Debug toggle panel is clickable in gameplay and lab.
            if (_game.DebugEnabled && (left || right) && HandleDebugToggleClick())
            {
                return;
            }

            if (_game.Screen == RopeScreen.PhysicsLab)
            {
                if (left)
                {
                    if (HandleLabToolbarClick())
                    {
                        return;
                    }

                    if (HandleLabParamClick())
                    {
                        return;
                    }

                    if (RopeUiLayout.LabPauseButton.Contains(_mouseX, _mouseY))
                    {
                        _game.ToggleLabPause();
                        return;
                    }

                    if (RopeUiLayout.LabStepButton.Contains(_mouseX, _mouseY))
                    {
                        _game.LabSingleStep();
                        return;
                    }

                    if (RopeUiLayout.LabResetButton.Contains(_mouseX, _mouseY))
                    {
                        _game.RestartLab();
                        return;
                    }
                }

                if (!IsLabPointerOverUi(_mouseX, _mouseY))
                {
                    _game.LabClick(_mouseX, _mouseY, right);
                }
            }
        }

        /// <summary>
        /// Ises the lab pointer over ui using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private static bool IsLabPointerOverUi(float x, float y)
        {
            return RopeUiLayout.LabToolbarPanel.Contains(x, y) ||
                   RopeUiLayout.LabParamPanel.Contains(x, y) ||
                   RopeUiLayout.LabHelpPanel.Contains(x, y);
        }

        /// <summary>
        /// Handles the debug toggle click
        /// </summary>
        /// <returns>The bool</returns>
        private bool HandleDebugToggleClick()
        {
            for (int row = 0; row < PhysicsDebug.AllFlags.Length; row++)
            {
                if (RopeUiLayout.DebugToggleRow(row).Contains(_mouseX, _mouseY))
                {
                    _game.ToggleDebugFlag(PhysicsDebug.AllFlags[row]);
                    _audio?.PlaySfx("ui_click", 0.45f);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Handles the lab toolbar click
        /// </summary>
        /// <returns>The bool</returns>
        private bool HandleLabToolbarClick()
        {
            for (int i = 0; i < 7; i++)
            {
                if (RopeUiLayout.LabToolButton(i).Contains(_mouseX, _mouseY))
                {
                    _game.SelectLabTool((LabTool) i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Handles the lab param click
        /// </summary>
        /// <returns>The bool</returns>
        private bool HandleLabParamClick()
        {
            for (int row = 0; row < _game.Lab.ParameterCount; row++)
            {
                if (RopeUiLayout.LabParamMinus(row).Contains(_mouseX, _mouseY))
                {
                    _labParamRow = row;
                    _game.AdjustLabParameter(row, -1f);
                    return true;
                }

                if (RopeUiLayout.LabParamPlus(row).Contains(_mouseX, _mouseY))
                {
                    _labParamRow = row;
                    _game.AdjustLabParameter(row, 1f);
                    return true;
                }

                if (RopeUiLayout.LabParamRow(row).Contains(_mouseX, _mouseY))
                {
                    _labParamRow = row;
                    _audio?.PlaySfx("ui_click", 0.4f);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Handles the options click
        /// </summary>
        private void HandleOptionsClick()
        {
            for (int row = 0; row < 4; row++)
            {
                if (RopeUiLayout.OptionMinus(row).Contains(_mouseX, _mouseY))
                {
                    _game.SelectOptionsRow(row);
                    _game.AdjustOption(row, row == 3 ? -1f : -0.1f);
                    return;
                }

                if (RopeUiLayout.OptionPlus(row).Contains(_mouseX, _mouseY))
                {
                    _game.SelectOptionsRow(row);
                    _game.AdjustOption(row, row == 3 ? 1f : 0.1f);
                    return;
                }

                if (RopeUiLayout.OptionRow(row).Contains(_mouseX, _mouseY))
                {
                    _game.SelectOptionsRow(row);
                    _audio?.PlaySfx("ui_click", 0.4f);
                    return;
                }
            }

            if (RopeUiLayout.OptionsBackButton.Contains(_mouseX, _mouseY) ||
                RopeUiLayout.OptionRow(4).Contains(_mouseX, _mouseY))
            {
                _game.SelectOptionsRow(4);
                _game.CloseOptions();
                _audio?.PlaySfx("ui_click", 0.65f);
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

            string music;
            if (_game.Screen == RopeScreen.MainMenu || _game.Screen == RopeScreen.LevelSelect)
            {
                music = "music_menu";
            }
            else if (_game.IsLabMode)
            {
                music = "music_lab";
            }
            else
            {
                music = "music_adventure";
            }

            _audio.SetMusic(music);
        }

        /// <summary>
        /// Caches the volumes
        /// </summary>
        private void CacheVolumes()
        {
            _lastMaster = _game.Settings.MasterVolume;
            _lastMusic = _game.Settings.MusicVolume;
            _lastSfx = _game.Settings.SfxVolume;
            _lastShake = _game.Settings.ScreenShake;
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

            RopeSettings s = _game.Settings;
            if (Math.Abs(s.MasterVolume - _lastMaster) > 0.0001f ||
                Math.Abs(s.MusicVolume - _lastMusic) > 0.0001f ||
                Math.Abs(s.SfxVolume - _lastSfx) > 0.0001f ||
                s.ScreenShake != _lastShake)
            {
                CacheVolumes();
                _audio.ApplySettings(s);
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

        /// <summary>Renders into a batch for headless tests.</summary>
        internal void RenderForTest(UiBatch ui)
        {
            DrawGame(ui, UiViewport.Fit(1280, 720, RopeConfig.DesignWidth, RopeConfig.DesignHeight));
        }

        /// <summary>Checks whether an embedded image decodes (tests).</summary>
        internal bool HasImageForTest(string resource)
        {
            return GetImage(resource) != null;
        }

        /// <summary>Simulates clicking a logical coordinate for headless tests.</summary>
        internal void ClickForTest(float x, float y, bool left = true, bool right = false)
        {
            _mouseX = x;
            _mouseY = y;
            _mouseValid = true;
            HandlePointerAction(left, right);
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
