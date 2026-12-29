// --------------------------------------------------------------------------
//  File:BeatDirector.cs
//  Alis: NEON RAMPAGE - immediate-mode input routing, audio and frame orchestration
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

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Immediate-mode presentation and input director for NEON RAMPAGE.
    /// </summary>
    public sealed partial class BeatDirector : ImmediateModeGame
    {
        private const float TitleMenuCenterX = 640f;
        private const float TitleMenuTopY = 348f;
        private const float CharacterMenuCenterX = 930f;
        private const float CharacterMenuTopY = 260f;
        private const float PauseMenuTopY = 240f;
        private const float ResultMenuTopY = 390f;
        private const float OptionsPanelX = 250f;
        private const float OptionsPanelY = 16f;
        private const float OptionsPanelW = 780f;
        private const float OptionsPanelH = 650f;
        private const float OptionsRowStartY = 96f;
        private const float OptionsRowHeight = 38f;
        /// <summary>Theme shared by all custom widgets in NEON RAMPAGE.</summary>
        private readonly UiWidgetTheme _theme = BeatUi.CreateTheme();

        private readonly BeatGame _game = new BeatGame();
        private readonly BeatInputCollector _input = new BeatInputCollector();
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private readonly List<DepthEntry> _drawEntries = new List<DepthEntry>();
        private BeatAudio _audio;
        private float _time;
        private float _smoothedFps = 60f;
        private BeatScreen _lastScreen = BeatScreen.Title;
        private float _lastMaster = -1f;
        private float _lastMusic = -1f;
        private float _lastSfx = -1f;
        /// <summary>Logical pointer position for hover feedback.</summary>
        private Vector2F _pointer;
        /// <summary>Whether the pointer has reported data.</summary>
        private bool _hasPointer;

        /// <summary>Gets the simulation driven by this director.</summary>
        public BeatGame Game => _game;

        /// <summary>
        ///     Gets or sets an optional gamepad source. ALIS exposes native keyboard/pointer
        ///     input through its public platform contract; a host or test can inject a real
        ///     provider here to merge gamepad state with keyboard controls.
        /// </summary>
        public IGamepadSource GamepadSource { get; set; }

        /// <summary>Gets the logical design width.</summary>
        protected override float DesignWidth => BeatConfig.DesignWidth;

        /// <summary>Gets the logical design height.</summary>
        protected override float DesignHeight => BeatConfig.DesignHeight;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static BeatDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Initializes audio and starts the title music.</summary>
        protected override void OnGameStart()
        {
            _audio = new BeatAudio();
            _audio.ApplySettings(_game.Settings);
            CacheVolumes();
            _audio.SetMusic("music_menu");
            _lastScreen = _game.Screen;
        }

        /// <summary>Updates simulation, audio, pointers and screen transitions.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            if (deltaTime > 0.0001f)
            {
                float instant = 1f / deltaTime;
                _smoothedFps = BeatGeometry.Lerp(_smoothedFps, instant, 0.08f);
            }

            HandlePointer();
            if (_game.Screen == BeatScreen.Playing)
            {
                PlayerInput input = _input.Build(_game.Settings.Bindings);
                if (GamepadSource != null)
                {
                    _input.ApplyGamepad(GamepadSource.Poll(), ref input);
                }

                if (input.PausePressed)
                {
                    _game.Pause();
                    _input.Clear();
                }
                else
                {
                    _game.Update(deltaTime, input);
                }
            }
            else
            {
                _input.ClearEdges();
            }

            if (_game.ExitRequested)
            {
                Context?.Exit();
                return;
            }

            List<SoundCue> cues = _game.DrainSoundCues();
            for (int i = 0; i < cues.Count; i++)
            {
                _audio.PlaySfx(cues[i].Id, cues[i].Gain);
            }

            SyncAudioSettings();
            UpdateMusic();
            if (_audio != null)
            {
                _audio.Update(deltaTime);
            }

            if (_lastScreen != _game.Screen)
            {
                _input.Clear();
                _lastScreen = _game.Screen;
            }
        }

        /// <summary>Routes pressed keys to fullscreen/debug, gameplay actions or menus.</summary>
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
                return;
            }

            if (_game.Screen == BeatScreen.Playing)
            {
                if (key == ConsoleKey.Escape)
                {
                    _game.Pause();
                    _input.Clear();
                    return;
                }

                _input.OnKeyPressed(key, _game.Settings.Bindings);
                return;
            }

            _game.HandleMenuKey(key);
        }

        /// <summary>Forwards held keys to the input collector.</summary>
        /// <param name="key">Held key.</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            _input.OnKeyHeld(key);
        }

        /// <summary>Forwards released keys to the input collector.</summary>
        /// <param name="key">Released key.</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            _input.OnKeyReleased(key);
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
            DrawGame(ui, UiViewport.Fit(1280, 720, BeatConfig.DesignWidth, BeatConfig.DesignHeight));
        }

        /// <summary>Loads and caches an image from the embedded asset pack.</summary>
        /// <param name="resource">Resource file name.</param>
        /// <returns>Image or null.</returns>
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

        private void ToggleFullscreen()
        {
            if (Context?.GraphicManager == null)
            {
                return;
            }

            Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
        }

        private void CacheVolumes()
        {
            _lastMaster = _game.Settings.MasterVolume;
            _lastMusic = _game.Settings.MusicVolume;
            _lastSfx = _game.Settings.SfxVolume;
        }

        private void SyncAudioSettings()
        {
            BeatSettings settings = _game.Settings;
            if (Math.Abs(settings.MasterVolume - _lastMaster) > 0.0001f ||
                Math.Abs(settings.MusicVolume - _lastMusic) > 0.0001f ||
                Math.Abs(settings.SfxVolume - _lastSfx) > 0.0001f)
            {
                CacheVolumes();
                _audio?.ApplySettings(settings);
            }
        }

        private void UpdateMusic()
        {
            if (_audio == null)
            {
                return;
            }

            string desired = DesiredMusicId();
            if (!string.IsNullOrEmpty(desired))
            {
                _audio.SetMusic(desired);
            }
        }

        private string DesiredMusicId()
        {
            switch (_game.Screen)
            {
                case BeatScreen.Title:
                case BeatScreen.Story:
                case BeatScreen.CharacterSelect:
                case BeatScreen.GameOver:
                case BeatScreen.Victory:
                    return "music_menu";
                case BeatScreen.Options:
                    return _game.OptionsReturnScreen == BeatScreen.Paused ? _game.CurrentLevel.MusicId : "music_menu";
                default:
                    return _game.CurrentLevel.MusicId;
            }
        }

        private void HandlePointer()
        {
            _hasPointer = Context?.Pointer != null && Context.Pointer.HasData;
            if (_hasPointer)
            {
                _pointer = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            }

            if (Context == null || !Context.Pointer.WasPressed(PointerButton.Left) || !_hasPointer)
            {
                return;
            }

            Vector2F point = _pointer;
            if (_game.Screen == BeatScreen.Story)
            {
                _game.AdvanceStory();
                return;
            }

            if (_game.Screen == BeatScreen.Options)
            {
                HandleOptionsPointer(point);
                return;
            }

            UiMenu menu = _game.GetActiveMenu();
            if (menu == null)
            {
                return;
            }

            float centerX = BeatConfig.DesignWidth * 0.5f;
            float topY = ResultMenuTopY;
            switch (_game.Screen)
            {
                case BeatScreen.Title:
                    centerX = TitleMenuCenterX;
                    topY = TitleMenuTopY;
                    break;
                case BeatScreen.CharacterSelect:
                    centerX = CharacterMenuCenterX;
                    topY = CharacterMenuTopY;
                    break;
                case BeatScreen.Paused:
                    centerX = BeatConfig.DesignWidth * 0.5f;
                    topY = PauseMenuTopY;
                    break;
            }

            int hit = menu.HitTest(point.X, point.Y, centerX, topY);
            if (hit >= 0)
            {
                menu.Select(hit);
                _game.MenuActivate();
                _audio?.PlaySfx("sfx_ui_confirm", 0.55f);
            }
        }

        private void HandleOptionsPointer(Vector2F point)
        {
            if (point.X < OptionsPanelX || point.X > OptionsPanelX + OptionsPanelW ||
                point.Y < OptionsRowStartY)
            {
                return;
            }

            int row = (int) ((point.Y - OptionsRowStartY) / OptionsRowHeight);
            if (row < 0 || row >= _game.OptionsRowCount)
            {
                return;
            }

            _game.SelectOptionsRow(row);
            if (row == 13)
            {
                _game.CloseOptions();
            }
            else if (row < 3)
            {
                _game.Settings.AdjustVolume(row, 0.1f);
            }
        }
    }
}
