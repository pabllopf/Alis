// --------------------------------------------------------------------------
//  File: InfernalDirector.cs
//  Alis: INFERNAL PROTOCOL - ALIS ImmediateModeGame input, audio, update loop and test hooks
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

namespace Alis.Sample.InfernalProtocol
{
    public sealed partial class InfernalDirector : ImmediateModeGame
    {
        private readonly InfernalGame _game = new InfernalGame();
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private readonly WorldRenderer _worldRenderer = new WorldRenderer();
        private AudioManager _audio;
        private float _time;
        private float _smoothedFps = 60f;
        private float _lastDelta;
        private float _mouseX;
        private float _mouseY;
        private bool _mouseValid;
        private float _lastMaster = -1f;
        private float _lastMusic = -1f;
        private float _lastSfx = -1f;
        private int _lastResolution = -1;
        private bool _lastFullscreen;

        public InfernalGame Game => _game;
        public float SmoothedFps => _smoothedFps;
        public WorldRenderer WorldRenderer => _worldRenderer;
        protected override float DesignWidth => GameConfig.DesignWidth;
        protected override float DesignHeight => GameConfig.DesignHeight;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static InfernalDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        protected override void OnGameStart()
        {
            _audio = new AudioManager();
            _audio.ApplySettings(_game.Settings);
            CacheSettings();
            UpdateMusic();
        }

        protected override void OnGameExit()
        {
            if (_audio != null)
            {
                _audio.Dispose();
                _audio = null;
            }
        }

        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            _lastDelta = deltaTime;
            if (deltaTime > 0.0001f)
            {
                float instant = 1f / deltaTime;
                _smoothedFps += (instant - _smoothedFps) * 0.08f;
            }

            PointerState pointer = Context?.Pointer;
            if (pointer != null && pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(pointer.X, pointer.Y);
                _mouseX = logical.X;
                _mouseY = logical.Y;
                _mouseValid = true;
                if (_game.Screen == GameScreen.Playing)
                {
                    _game.Look(pointer.DeltaX, pointer.DeltaY);
                }

                _game.SetFireInput(_game.Screen == GameScreen.Playing && pointer.IsDown(PointerButton.Left),
                    _game.Screen == GameScreen.Playing && pointer.IsDown(PointerButton.Right));
                if (pointer.WasPressed(PointerButton.Left)) HandlePointerClick(_mouseX, _mouseY, true);
                if (pointer.WasPressed(PointerButton.Right)) HandlePointerClick(_mouseX, _mouseY, false);
            }
            else if (_game.Screen != GameScreen.Playing)
            {
                _game.SetFireInput(false, false);
            }

            _game.Update(deltaTime);
            List<string> cues = _game.DrainSoundCues();
            for (int i = 0; i < cues.Count; i++) _audio?.PlaySfx(cues[i]);
            SyncSettings();
            UpdateMusic();
            _audio?.Update(deltaTime);
            if (_game.ExitRequested) Context?.Exit();
        }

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

            _game.OnKeyPressed(key);
        }

        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            _game.OnKeyHeld(key);
        }

        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            _game.OnKeyReleased(key);
        }

        private void HandlePointerClick(float x, float y, bool left)
        {
            _mouseX = x;
            _mouseY = y;
            _mouseValid = true;
            if (!left) return;
            switch (_game.Screen)
            {
                case GameScreen.MainMenu:
                    ClickMenu(_game.MainMenu, x, y, InfernalUiLayout.MainMenuCenterX, InfernalUiLayout.MainMenuTopY,
                        InfernalUiLayout.MainMenuWidth, InfernalUiLayout.MainMenuItemHeight, InfernalUiLayout.MainMenuSpacing,
                        InfernalUiLayout.MainMenuTitleHeight, _game.ActivateMainMenuItem);
                    break;
                case GameScreen.Paused:
                    ClickMenu(_game.PauseMenu, x, y, InfernalUiLayout.PauseMenuCenterX, InfernalUiLayout.PauseMenuTopY,
                        InfernalUiLayout.PauseMenuWidth, InfernalUiLayout.PauseMenuItemHeight, InfernalUiLayout.PauseMenuSpacing,
                        InfernalUiLayout.PauseMenuTitleHeight, _game.ActivatePauseItem);
                    break;
                case GameScreen.Results:
                    for (int i = 0; i < InfernalUiLayout.ResultsMenuItemCount; i++)
                    {
                        if (InfernalUiLayout.ResultsRow(i).Contains(x, y))
                        {
                            _game.ResultsMenu.Select(i);
                            _game.ActivateResultsItem(i);
                            return;
                        }
                    }
                    break;
                case GameScreen.LevelSelect:
                    int card = InfernalUiLayout.HitTestLevelCard(x, y);
                    if (card >= 0)
                    {
                        bool same = _game.LevelCardIndex == card;
                        _game.SelectLevelCard(card);
                        if (same) _game.ConfirmLevelCard();
                    }
                    break;
                case GameScreen.Options:
                    HandleOptionsClick(x, y);
                    break;
                case GameScreen.Controls:
                    int row = InfernalUiLayout.HitTestControlsRow(x, y);
                    if (row >= 0)
                    {
                        _game.SelectControlsRow(row);
                        _game.QueueSound("ui_click");
                    }
                    else if (InfernalUiLayout.ControlsBackButton.Contains(x, y))
                    {
                        _game.CloseControls();
                    }
                    break;
            }
        }

        private static void ClickMenu(GameMenu menu, float x, float y, float centerX, float topY, float width,
            float itemHeight, float spacing, float titleHeight, Action<int> activate)
        {
            for (int i = 0; i < menu.Count; i++)
            {
                InfernalRect rect = MenuItemRect(i, centerX, topY, width, itemHeight, spacing, titleHeight);
                if (rect.Contains(x, y))
                {
                    menu.Select(i);
                    activate(i);
                    return;
                }
            }
        }

        private static InfernalRect MenuItemRect(int index, float centerX, float topY, float width, float itemHeight,
            float spacing, float titleHeight)
        {
            float x = centerX - width * 0.5f;
            float y = topY + titleHeight + index * (itemHeight + spacing);
            return new InfernalRect(x, y, width, itemHeight);
        }

        private void HandleOptionsClick(float x, float y)
        {
            for (int i = 0; i < GameSettings.OptionRowCount; i++)
            {
                if (InfernalUiLayout.SettingsMinusButton(i).Contains(x, y))
                {
                    _game.SelectOptionsRow(i);
                    _game.AdjustOption(i, -1f);
                    return;
                }

                if (InfernalUiLayout.SettingsPlusButton(i).Contains(x, y))
                {
                    _game.SelectOptionsRow(i);
                    _game.AdjustOption(i, 1f);
                    return;
                }

                if (InfernalUiLayout.SettingsRow(i).Contains(x, y))
                {
                    _game.SelectOptionsRow(i);
                    _game.QueueSound("ui_click");
                    if (i == 8) _game.OpenControls();
                    return;
                }
            }

            if (InfernalUiLayout.SettingsBackButton.Contains(x, y)) _game.CloseOptions();
        }

        private void CacheSettings()
        {
            _lastMaster = _game.Settings.MasterVolume;
            _lastMusic = _game.Settings.MusicVolume;
            _lastSfx = _game.Settings.SfxVolume;
            _lastResolution = _game.Settings.ResolutionIndex;
            _lastFullscreen = _game.Settings.Fullscreen;
        }

        private void SyncSettings()
        {
            GameSettings s = _game.Settings;
            if (_audio != null && (Math.Abs(s.MasterVolume - _lastMaster) > 0.0001f ||
                                   Math.Abs(s.MusicVolume - _lastMusic) > 0.0001f ||
                                   Math.Abs(s.SfxVolume - _lastSfx) > 0.0001f))
            {
                _lastMaster = s.MasterVolume;
                _lastMusic = s.MusicVolume;
                _lastSfx = s.SfxVolume;
                _audio.ApplySettings(s);
            }

            if (s.ResolutionIndex != _lastResolution || s.Fullscreen != _lastFullscreen)
            {
                bool fullscreenChanged = s.Fullscreen != _lastFullscreen;
                _lastResolution = s.ResolutionIndex;
                _lastFullscreen = s.Fullscreen;
                var manager = Context?.GraphicManager;
                if (manager != null)
                {
                    if (fullscreenChanged) manager.SetFullscreen(s.Fullscreen);
                    if (!s.Fullscreen && fullscreenChanged)
                    {
                        var res = GameSettings.Resolutions[s.ResolutionIndex];
                        manager.ResizeWindow(res.Width, res.Height);
                    }
                }
            }
        }

        private void UpdateMusic()
        {
            if (_audio == null) return;
            bool inMenu = _game.Screen == GameScreen.MainMenu || _game.Screen == GameScreen.LevelSelect ||
                          ((_game.Screen == GameScreen.Options || _game.Screen == GameScreen.Controls) &&
                           _game.OptionsReturnScreen == GameScreen.MainMenu);
            if (inMenu)
            {
                _audio.SetMusic("music_menu");
                _audio.SetAmbience(string.Empty);
                return;
            }

            if (_game.Screen == GameScreen.Results)
            {
                _audio.SetMusic("music_menu");
                _audio.SetAmbience(string.Empty);
                return;
            }

            string music = _game.BossActive ? "music_boss" :
                (_game.CombatDirector.IsCombatActive ? "music_combat" : "music_explore");
            _audio.SetMusic(music);
            _audio.SetAmbience(_game.Level != null ? "ambience" : string.Empty);
        }

        private void ToggleFullscreen()
        {
            if (Context?.GraphicManager == null) return;
            Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
        }

        internal void RenderForTest(UiBatch ui)
        {
            DrawGame(ui, UiViewport.Fit(1280, 720, GameConfig.DesignWidth, GameConfig.DesignHeight));
        }

        internal bool HasImageForTest(string resource)
        {
            return GetImage(resource) != null;
        }

        internal Image ResolveImageForTest(string resource) => GetImage(resource);

        internal void ClickForTest(float x, float y, bool left = true, bool right = false)
        {
            _mouseX = x;
            _mouseY = y;
            _mouseValid = true;
            HandlePointerClick(x, y, left);
            _ = right;
        }

        internal void MoveMouseForTest(float x, float y)
        {
            _mouseX = x;
            _mouseY = y;
            _mouseValid = true;
        }

        internal void PressKeyForTest(ConsoleKey key)
        {
            OnGameKeyPressed(key);
        }

        internal void ReleaseKeyForTest(ConsoleKey key)
        {
            OnGameKeyReleased(key);
        }

        internal void UpdateForTest(float deltaTime)
        {
            UpdateGame(deltaTime);
        }

        private Image GetImage(string resource)
        {
            if (string.IsNullOrEmpty(resource)) return null;
            if (_images.TryGetValue(resource, out Image cached)) return cached;
            Image loaded = TryLoadImage(resource);
            _images[resource] = loaded;
            return loaded;
        }
    }
}
