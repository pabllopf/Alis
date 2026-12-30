// --------------------------------------------------------------------------
//  File: CityDirector.cs
//  Alis: METROPOLIS - CITY ARCHITECT - ALIS ImmediateModeGame director and input routing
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

namespace Alis.Sample.CityBuilder
{
    /// <summary>ALIS ImmediateModeGame director for METROPOLIS: input, audio, rendering and test hooks.</summary>
    public sealed partial class CityDirector : ImmediateModeGame
    {
        /// <summary>
        /// The city game
        /// </summary>
        private readonly CityGame _game = new CityGame();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images =
            new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The audio
        /// </summary>
        private CityAudio _audio;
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
        /// The previous mouse
        /// </summary>
        private float _previousMouseX;
        /// <summary>
        /// The previous mouse
        /// </summary>
        private float _previousMouseY;
        /// <summary>
        /// The mouse valid
        /// </summary>
        private bool _mouseValid;
        /// <summary>
        /// The pan up
        /// </summary>
        private bool _panUp;
        /// <summary>
        /// The pan down
        /// </summary>
        private bool _panDown;
        /// <summary>
        /// The pan left
        /// </summary>
        private bool _panLeft;
        /// <summary>
        /// The pan right
        /// </summary>
        private bool _panRight;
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
        /// Gets the value of the game
        /// </summary>
        public CityGame Game => _game;
        /// <summary>
        /// Gets the value of the smoothed fps
        /// </summary>
        public float SmoothedFps => _smoothedFps;
        /// <summary>
        /// Gets the value of the design width
        /// </summary>
        protected override float DesignWidth => CityConfig.DesignWidth;
        /// <summary>
        /// Gets the value of the design height
        /// </summary>
        protected override float DesignHeight => CityConfig.DesignHeight;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static CityDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>
        /// Ons the game start
        /// </summary>
        protected override void OnGameStart()
        {
            _audio = new CityAudio();
            _audio.ApplySettings(_game.Settings);
            CacheSettings();
            UpdateMusic();
        }

        /// <summary>
        /// Ons the game exit
        /// </summary>
        protected override void OnGameExit()
        {
            if (_audio != null)
            {
                _audio.Dispose();
                _audio = null;
            }
        }

        /// <summary>
        /// Updates the game using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            _lastDelta = deltaTime;
            if (deltaTime > 0.0001f)
            {
                float instant = 1f / deltaTime;
                _smoothedFps += (instant - _smoothedFps) * 0.08f;
            }

            UpdatePointer(deltaTime);
            _game.PanInputX = (_panRight ? 1f : 0f) - (_panLeft ? 1f : 0f);
            _game.PanInputY = (_panDown ? 1f : 0f) - (_panUp ? 1f : 0f);
            if (_game.Screen != CityScreen.Playing)
            {
                _game.PanInputX = 0f;
                _game.PanInputY = 0f;
            }

            _game.Update(deltaTime);
            UpdateHover();
            List<string> cues = _game.DrainSoundCues();
            for (int i = 0; i < cues.Count; i++)
            {
                _audio?.PlaySfx(cues[i]);
            }

            SyncSettings();
            UpdateMusic();
            _audio?.Update(deltaTime);
            if (_game.ExitRequested)
            {
                Context?.Exit();
            }
        }

        /// <summary>
        /// Updates the pointer using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePointer(float deltaTime)
        {
            if (Context?.Pointer == null || !Context.Pointer.HasData)
            {
                _mouseValid = false;
                return;
            }

            Vector2F logical = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            _mouseX = logical.X;
            _mouseY = logical.Y;
            _mouseValid = true;
            if (Context.Pointer.Middle)
            {
                float dx = _mouseX - _previousMouseX;
                float dy = _mouseY - _previousMouseY;
                _game.PanCamera(-dx / Math.Max(0.35f, _game.Camera.Zoom), -dy / Math.Max(0.35f, _game.Camera.Zoom));
            }

            if (Math.Abs(Context.Pointer.Wheel) > 0.001f)
            {
                _game.ZoomCamera(Context.Pointer.Wheel * 0.55f);
            }

            UpdateHover();

            bool left = Context.Pointer.WasPressed(PointerButton.Left);
            bool right = Context.Pointer.WasPressed(PointerButton.Right);
            if (left || right)
            {
                HandlePointerAction(left, right);
            }

            _previousMouseX = _mouseX;
            _previousMouseY = _mouseY;
        }

        /// <summary>
        /// Updates the hover
        /// </summary>
        private void UpdateHover()
        {
            if (_game.Screen != CityScreen.Playing || _game.Map == null)
            {
                return;
            }

            GridPos cell = IsoMath.ScreenToGrid(new Vector2F(_mouseX, _mouseY), _game.Camera);
            _game.UpdateHoverCell(cell.X, cell.Y);
        }

        /// <summary>
        /// Handles the pointer action using the specified left
        /// </summary>
        /// <param name="left">The left</param>
        /// <param name="right">The right</param>
        private void HandlePointerAction(bool left, bool right)
        {
            if (left && right)
            {
                right = false;
            }

            switch (_game.Screen)
            {
                case CityScreen.MainMenu:
                    if (left)
                    {
                        int hit = CityUiLayout.HitTestMenu(_game.MainMenu, _mouseX, _mouseY, true);
                        if (hit >= 0)
                        {
                            _game.MainMenu.Select(hit);
                            _game.MenuActivate();
                        }
                    }

                    return;
                case CityScreen.Paused:
                    if (left)
                    {
                        int hit = CityUiLayout.HitTestMenu(_game.PauseMenu, _mouseX, _mouseY, false);
                        if (hit >= 0)
                        {
                            _game.PauseMenu.Select(hit);
                            _game.MenuActivate();
                        }
                    }

                    return;
                case CityScreen.Options:
                    if (left)
                    {
                        HandleOptionsClick();
                    }

                    return;
                case CityScreen.LoadGame:
                    if (left)
                    {
                        HandleLoadClick();
                    }

                    return;
                case CityScreen.Playing:
                    HandlePlayingClick(left, right);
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
                if (CityUiLayout.OptionMinusButton(row).Contains(_mouseX, _mouseY))
                {
                    _game.SelectOptionsRow(row);
                    _game.AdjustOption(row, -0.1f);
                    return;
                }

                if (CityUiLayout.OptionPlusButton(row).Contains(_mouseX, _mouseY))
                {
                    _game.SelectOptionsRow(row);
                    _game.AdjustOption(row, 0.1f);
                    return;
                }

                if (CityUiLayout.OptionRow(row).Contains(_mouseX, _mouseY))
                {
                    _game.SelectOptionsRow(row);
                    return;
                }
            }

            if (CityUiLayout.OptionsBackButton.Contains(_mouseX, _mouseY))
            {
                _game.SelectOptionsRow(3);
                _game.CloseOptions();
            }
        }

        /// <summary>
        /// Handles the load click
        /// </summary>
        private void HandleLoadClick()
        {
            for (int i = 0; i <= CitySaveManager.MaxSlot; i++)
            {
                if (CityUiLayout.LoadSlotRow(i).Contains(_mouseX, _mouseY))
                {
                    _game.SelectLoadSlot(i);
                    _game.ConfirmLoadSlot();
                    return;
                }
            }

            if (CityUiLayout.LoadBackButton.Contains(_mouseX, _mouseY))
            {
                _game.MenuBack();
            }
        }

        /// <summary>
        /// Handles the playing click using the specified left
        /// </summary>
        /// <param name="left">The left</param>
        /// <param name="right">The right</param>
        private void HandlePlayingClick(bool left, bool right)
        {
            if (left && _game.ActivePanel != CityPanel.None)
            {
                if (CityUiLayout.ModalCloseButton.Contains(_mouseX, _mouseY))
                {
                    _game.ClosePanel();
                    return;
                }

                if (_game.ActivePanel == CityPanel.Economy)
                {
                    for (int row = 0; row < 3; row++)
                    {
                        if (CityUiLayout.TaxMinusButton(row).Contains(_mouseX, _mouseY))
                        {
                            _game.Economy.Tax.Adjust(row, -0.02f);
                            _game.QueueSound("ui_click");
                            return;
                        }

                        if (CityUiLayout.TaxPlusButton(row).Contains(_mouseX, _mouseY))
                        {
                            _game.Economy.Tax.Adjust(row, 0.02f);
                            _game.QueueSound("ui_click");
                            return;
                        }

                        if (CityUiLayout.TaxRow(row).Contains(_mouseX, _mouseY))
                        {
                            return;
                        }
                    }
                }
                else if (_game.ActivePanel == CityPanel.InformationLayers)
                {
                    int layerIndex = CityUiLayout.HitTestInfoLayer(_mouseX, _mouseY);
                    if (layerIndex >= 0)
                    {
                        _game.SetInfoLayer((InfoLayer)layerIndex);
                        return;
                    }
                }

                if (CityUiLayout.ModalPanel.Contains(_mouseX, _mouseY))
                {
                    return;
                }

                _game.ClosePanel();
                return;
            }

            if (left && _game.SelectedBuilding != null)
            {
                int action = CityUiLayout.HitTestBuildingAction(_mouseX, _mouseY);
                if (action >= 0)
                {
                    HandleBuildingAction(action);
                    return;
                }

                if (CityUiLayout.BuildingPanel.Contains(_mouseX, _mouseY))
                {
                    return;
                }
            }

            if (left)
            {
                int hud = CityUiLayout.HitTestHudButton(_mouseX, _mouseY);
                if (hud >= 0)
                {
                    HandleHudButton(hud);
                    return;
                }
            }

            if (CityUiLayout.BuildBar.Contains(_mouseX, _mouseY))
            {
                if (right)
                {
                    _game.CancelTool();
                    return;
                }

                if (!left)
                {
                    return;
                }

                int category = CityUiLayout.HitTestCategory(_mouseX, _mouseY);
                if (category >= 0)
                {
                    _game.SelectCategory((BuildCategory)category);
                    return;
                }

                if (CityUiLayout.BrushMinusButton.Contains(_mouseX, _mouseY))
                {
                    _game.ZoneBrushSize = Math.Max(1, _game.ZoneBrushSize - 1);
                    _game.QueueSound("ui_click");
                    return;
                }

                if (CityUiLayout.BrushPlusButton.Contains(_mouseX, _mouseY))
                {
                    _game.ZoneBrushSize = Math.Min(6, _game.ZoneBrushSize + 1);
                    _game.QueueSound("ui_click");
                    return;
                }

                List<BuildMenuItem> items = _game.GetBuildMenuItems();
                int item = CityUiLayout.HitTestBuildItem(_mouseX, _mouseY, items.Count);
                if (item >= 0)
                {
                    _game.SelectBuildMenuItem(items[item]);
                }

                return;
            }

            if (left && _game.DebugEnabled)
            {
                for (int i = 0; i < CityDebug.AllFlags.Length; i++)
                {
                    CityUiRect row = CityUiLayout.DebugFlagRow(i);
                    if (row.Contains(_mouseX, _mouseY))
                    {
                        _game.ToggleDebugFlag(CityDebug.AllFlags[i]);
                        return;
                    }
                }
            }

            if (_game.HoverGridX < 0 || !_game.Map.InBounds(_game.HoverGridX, _game.HoverGridY))
            {
                return;
            }

            if (left)
            {
                _game.ClickCell(_game.HoverGridX, _game.HoverGridY);
            }
            else if (right)
            {
                if (_game.ToolKind != BuildToolKind.None)
                {
                    _game.CancelTool();
                }
                else
                {
                    _game.ClearSelection();
                }
            }
        }

        /// <summary>
        /// Handles the hud button using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        private void HandleHudButton(int index)
        {
            switch (index)
            {
                case 0: _game.TogglePanel(CityPanel.Economy); break;
                case 1: _game.TogglePanel(CityPanel.Population); break;
                case 2: _game.TogglePanel(CityPanel.Statistics); break;
                case 3: _game.TogglePanel(CityPanel.Objectives); break;
                case 4: _game.TogglePanel(CityPanel.InformationLayers); break;
                case 5: _game.CycleSpeed(); break;
                case 6: _game.Pause(); break;
            }
        }

        /// <summary>
        /// Handles the building action using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        private void HandleBuildingAction(int index)
        {
            switch (index)
            {
                case 0: _game.TryUpgradeSelected(); break;
                case 1: _game.ToggleSelectedEnabled(); break;
                case 2: _game.TryRepairSelected(); break;
                case 3: _game.TryDemolishSelected(); break;
                case 4: _game.OpenPanel(CityPanel.Statistics); break;
            }
        }

        /// <summary>
        /// Ons the game key pressed using the specified key
        /// </summary>
        /// <param name="key">The key</param>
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
                return;
            }

            if (_game.Screen == CityScreen.Options)
            {
                HandleOptionsKey(key);
                return;
            }

            if (_game.Screen == CityScreen.MainMenu || _game.Screen == CityScreen.Paused)
            {
                HandleMenuKey(key);
                return;
            }

            if (_game.Screen == CityScreen.LoadGame)
            {
                HandleLoadKey(key);
                return;
            }

            if (_game.Screen == CityScreen.Playing)
            {
                HandlePlayingKey(key);
            }
        }

        /// <summary>
        /// Ons the game key held using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            UpdatePanKey(key, true);
        }

        /// <summary>
        /// Ons the game key released using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            UpdatePanKey(key, false);
        }

        /// <summary>
        /// Updates the pan key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="down">The down</param>
        private void UpdatePanKey(ConsoleKey key, bool down)
        {
            if (key == ConsoleKey.W || key == ConsoleKey.UpArrow) _panUp = down;
            else if (key == ConsoleKey.S || key == ConsoleKey.DownArrow) _panDown = down;
            else if (key == ConsoleKey.A || key == ConsoleKey.LeftArrow) _panLeft = down;
            else if (key == ConsoleKey.D || key == ConsoleKey.RightArrow) _panRight = down;
        }

        /// <summary>
        /// Clears the pan keys
        /// </summary>
        private void ClearPanKeys()
        {
            _panUp = false;
            _panDown = false;
            _panLeft = false;
            _panRight = false;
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
                string before = _game.Screen.ToString();
                _game.MenuActivate();
                if (_game.Screen != CityScreen.Playing)
                {
                    _game.QueueSound("ui_click");
                }
            }
            else if (key == ConsoleKey.Escape)
            {
                _game.MenuBack();
                _game.QueueSound("ui_click");
            }
        }

        /// <summary>
        /// Handles the options key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleOptionsKey(ConsoleKey key)
        {
            int row = _game.OptionsRowIndex;
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) _game.MoveOptionsRow(-1);
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) _game.MoveOptionsRow(1);
            else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) _game.AdjustOption(row, -0.1f);
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) _game.AdjustOption(row, 0.1f);
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) _game.ActivateOptionsRow();
            else if (key == ConsoleKey.Escape) _game.CloseOptions();
        }

        /// <summary>
        /// Handles the load key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleLoadKey(ConsoleKey key)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) _game.MoveLoadSlot(-1);
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) _game.MoveLoadSlot(1);
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) _game.ConfirmLoadSlot();
            else if (key == ConsoleKey.Escape) _game.MenuBack();
        }

        /// <summary>
        /// Handles the playing key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandlePlayingKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape)
            {
                if (_game.ActivePanel != CityPanel.None) _game.ClosePanel();
                else if (_game.SelectedBuilding != null) _game.ClearSelection();
                else if (_game.ToolKind != BuildToolKind.None) _game.CancelTool();
                else _game.Pause();
                return;
            }

            if (key == ConsoleKey.F1) _game.SetSpeed(GameSpeed.Paused);
            else if (key == ConsoleKey.F2) _game.SetSpeed(GameSpeed.Normal);
            else if (key == ConsoleKey.F4) _game.SetSpeed(GameSpeed.Fast);
            else if (key == ConsoleKey.F6) _game.SetSpeed(GameSpeed.VeryFast);
            else if (key == ConsoleKey.F5)
            {
                _game.SaveSlot(_game.CurrentSaveSlot);
                _game.ShowNotification("CITY SAVED", NotificationType.Positive, 1.8f);
            }
            else if (key == ConsoleKey.Spacebar) _game.ToggleSimulationPause();
            else if (key == ConsoleKey.T) _game.CycleSpeed();
            else if (key == ConsoleKey.Tab) _game.CycleInfoLayer(1);
            else if (key == ConsoleKey.E) _game.TogglePanel(CityPanel.Economy);
            else if (key == ConsoleKey.P) _game.TogglePanel(CityPanel.Population);
            else if (key == ConsoleKey.S) _game.TogglePanel(CityPanel.Statistics);
            else if (key == ConsoleKey.G) _game.TogglePanel(CityPanel.Objectives);
            else if (key == ConsoleKey.I) _game.TogglePanel(CityPanel.InformationLayers);
            else if (key == ConsoleKey.U) _game.TryUpgradeSelected();
            else if (key == ConsoleKey.H) _game.ToggleSelectedEnabled();
            else if (key == ConsoleKey.Y) _game.TryRepairSelected();
            else if (key == ConsoleKey.X || key == ConsoleKey.Delete)
            {
                if (_game.SelectedBuilding != null) _game.TryDemolishSelected();
                else if (_game.HoverGridX >= 0) _game.DemolishAt(_game.HoverGridX, _game.HoverGridY);
            }
            else if (key == ConsoleKey.Add || key == ConsoleKey.OemPlus) _game.ZoomCamera(1f);
            else if (key == ConsoleKey.Subtract || key == ConsoleKey.OemMinus) _game.ZoomCamera(-1f);
            UpdatePanKey(key, true);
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

            bool mainContext = _game.Screen == CityScreen.MainMenu || _game.Screen == CityScreen.LoadGame ||
                               (_game.Screen == CityScreen.Options &&
                                _game.OptionsReturnScreen == CityScreen.MainMenu);
            if (mainContext)
            {
                _audio.SetMusic("music_menu");
                _audio.SetAmbience(string.Empty);
            }
            else
            {
                string music = _game.Time != null && _game.Time.IsNightActivity ? "music_night" : "music_city";
                _audio.SetMusic(music);
                _audio.SetAmbience(_game.Screen == CityScreen.Playing ? "ambience_city" : string.Empty);
            }
        }

        /// <summary>
        /// Caches the settings
        /// </summary>
        private void CacheSettings()
        {
            _lastMaster = _game.Settings.MasterVolume;
            _lastMusic = _game.Settings.MusicVolume;
            _lastSfx = _game.Settings.SfxVolume;
        }

        /// <summary>
        /// Syncs the settings
        /// </summary>
        private void SyncSettings()
        {
            if (_audio == null)
            {
                return;
            }

            CitySettings s = _game.Settings;
            if (Math.Abs(s.MasterVolume - _lastMaster) > 0.0001f || Math.Abs(s.MusicVolume - _lastMusic) > 0.0001f ||
                Math.Abs(s.SfxVolume - _lastSfx) > 0.0001f)
            {
                CacheSettings();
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

        /// <summary>Renders the active screen into a batch for headless tests.</summary>
        internal void RenderForTest(UiBatch ui)
        {
            DrawGame(ui, UiViewport.Fit(1280, 720, CityConfig.DesignWidth, CityConfig.DesignHeight));
        }

        /// <summary>Checks whether an embedded image decodes.</summary>
        internal bool HasImageForTest(string resource)
        {
            return GetImage(resource) != null;
        }

        /// <summary>Simulates clicking logical coordinates for headless tests.</summary>
        internal void ClickForTest(float x, float y, bool left = true, bool right = false)
        {
            _mouseX = x;
            _mouseY = y;
            _mouseValid = true;
            UpdateHover();
            HandlePointerAction(left, right);
        }

        /// <summary>Simulates a key press for headless tests.</summary>
        internal void PressKeyForTest(ConsoleKey key)
        {
            OnGameKeyPressed(key);
        }

        /// <summary>Simulates releasing a key for headless tests.</summary>
        internal void ReleaseKeyForTest(ConsoleKey key)
        {
            OnGameKeyReleased(key);
        }

        /// <summary>Advances the game headlessly including input/hover for tests.</summary>
        internal void UpdateForTest(float deltaTime)
        {
            UpdateGame(deltaTime);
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
