// --------------------------------------------------------------------------
//  File:RogueDirector.cs
//  Alis: Rogue sample - immediate-mode presentation and input director
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Rogue
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the complete Rogue dungeon sample.
    /// </summary>
    public sealed class RogueDirector : ImmediateModeGame
    {
        /// <summary>
        /// The menu center
        /// </summary>
        private const float MenuCenterX = 640f;
        /// <summary>
        /// The main menu top
        /// </summary>
        private const float MainMenuTopY = 246f;
        /// <summary>
        /// The main menu width
        /// </summary>
        private const float MainMenuWidth = 480f;
        /// <summary>
        /// The main menu item height
        /// </summary>
        private const float MainMenuItemHeight = 56f;
        /// <summary>
        /// The main menu spacing
        /// </summary>
        private const float MainMenuSpacing = 10f;
        /// <summary>
        /// The main menu title height
        /// </summary>
        private const float MainMenuTitleHeight = 58f;
        /// <summary>
        /// The pause menu top
        /// </summary>
        private const float PauseMenuTopY = 190f;
        /// <summary>
        /// The pause menu width
        /// </summary>
        private const float PauseMenuWidth = 460f;
        /// <summary>
        /// The pause menu item height
        /// </summary>
        private const float PauseMenuItemHeight = 54f;
        /// <summary>
        /// The pause menu spacing
        /// </summary>
        private const float PauseMenuSpacing = 10f;
        /// <summary>
        /// The pause menu title height
        /// </summary>
        private const float PauseMenuTitleHeight = 58f;
        /// <summary>
        /// The result menu top
        /// </summary>
        private const float ResultMenuTopY = 310f;
        /// <summary>
        /// The result menu width
        /// </summary>
        private const float ResultMenuWidth = 460f;
        /// <summary>
        /// The result menu item height
        /// </summary>
        private const float ResultMenuItemHeight = 54f;
        /// <summary>
        /// The result menu spacing
        /// </summary>
        private const float ResultMenuSpacing = 12f;
        /// <summary>
        /// The result menu title height
        /// </summary>
        private const float ResultMenuTitleHeight = 58f;
        /// <summary>
        /// The inventory panel
        /// </summary>
        private const float InventoryPanelX = 56f;
        /// <summary>
        /// The inventory panel
        /// </summary>
        private const float InventoryPanelY = 56f;
        /// <summary>
        /// The inventory panel width
        /// </summary>
        private const float InventoryPanelWidth = 784f;
        /// <summary>
        /// The inventory panel height
        /// </summary>
        private const float InventoryPanelHeight = 604f;
        /// <summary>
        /// The inventory detail
        /// </summary>
        private const float InventoryDetailX = 856f;
        /// <summary>
        /// The inventory detail width
        /// </summary>
        private const float InventoryDetailWidth = 368f;
        /// <summary>
        /// The inventory panel
        /// </summary>
        private const float InventoryRowsX = InventoryPanelX + 16f;
        /// <summary>
        /// The inventory panel width
        /// </summary>
        private const float InventoryRowsWidth = InventoryPanelWidth - 32f;
        /// <summary>
        /// The inventory row height
        /// </summary>
        private const float InventoryRowHeight = 36f;
        /// <summary>
        /// The inventory row step
        /// </summary>
        private const float InventoryRowStep = 38f;
        /// <summary>
        /// The inventory equipped first
        /// </summary>
        private const float InventoryEquippedFirstY = 142f;
        /// <summary>
        /// The inventory backpack first
        /// </summary>
        private const float InventoryBackpackFirstY = 296f;
        /// <summary>
        /// The level up card width
        /// </summary>
        private const float LevelUpCardWidth = 360f;
        /// <summary>
        /// The level up card height
        /// </summary>
        private const float LevelUpCardHeight = 308f;
        /// <summary>
        /// The level up card gap
        /// </summary>
        private const float LevelUpCardGap = 24f;
        /// <summary>
        /// The level up card top
        /// </summary>
        private const float LevelUpCardTop = 190f;
        /// <summary>
        /// The audio panel
        /// </summary>
        private const float AudioPanelX = 920f;
        /// <summary>
        /// The audio panel
        /// </summary>
        private const float AudioPanelY = 286f;
        /// <summary>
        /// The audio panel width
        /// </summary>
        private const float AudioPanelWidth = 320f;
        /// <summary>
        /// The audio panel height
        /// </summary>
        private const float AudioPanelHeight = 172f;
        /// <summary>
        /// The audio panel
        /// </summary>
        private const float AudioToggleY = AudioPanelY + 48f;
        /// <summary>
        /// The audio panel
        /// </summary>
        private const float AudioSliderY = AudioPanelY + 104f;

        /// <summary>
        /// The rogue game
        /// </summary>
        private readonly RogueGame _game = new RogueGame();
        /// <summary>
        /// The music volume
        /// </summary>
        private float _musicVolume = 42f;
        /// <summary>
        /// The music enabled
        /// </summary>
        private bool _musicEnabled = true;
        /// <summary>
        /// The volume dragging
        /// </summary>
        private bool _volumeDragging;
        /// <summary>
        /// The has pointer position
        /// </summary>
        private bool _hasPointerPosition;
        /// <summary>
        /// The pointer
        /// </summary>
        private float _pointerX;
        /// <summary>
        /// The pointer
        /// </summary>
        private float _pointerY;
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The icon
        /// </summary>
        private Image _icon;
        /// <summary>
        /// The wall
        /// </summary>
        private Image _wall;
        /// <summary>
        /// The exit
        /// </summary>
        private Image _exit;
        /// <summary>
        /// The treasure
        /// </summary>
        private Image _treasure;
        /// <summary>
        /// The chest
        /// </summary>
        private Image _chest;
        /// <summary>
        /// The image
        /// </summary>
        private Image[] _playerFrames = Array.Empty<Image>();
        /// <summary>
        /// The player sheet
        /// </summary>
        private Image _playerSheet;
        /// <summary>
        /// The image
        /// </summary>
        private Image[] _enemySheets = Array.Empty<Image>();
        /// <summary>
        /// The image
        /// </summary>
        private Image[] _tileSheets = Array.Empty<Image>();
        /// <summary>
        /// The chest closed
        /// </summary>
        private Image _chestClosed;
        /// <summary>
        /// The chest open
        /// </summary>
        private Image _chestOpen;
        /// <summary>
        /// The exit sheet
        /// </summary>
        private Image _exitSheet;
        /// <summary>
        /// The relic sheet
        /// </summary>
        private Image _relicSheet;
        /// <summary>
        /// The gold sheet
        /// </summary>
        private Image _goldSheet;
        /// <summary>
        /// The potion sprite
        /// </summary>
        private Image _potionSprite;
        /// <summary>
        /// The equipment sprite
        /// </summary>
        private Image _equipmentSprite;
        /// <summary>
        /// The brazier sheet
        /// </summary>
        private Image _brazierSheet;
        /// <summary>
        /// The friendly bolt sheet
        /// </summary>
        private Image _friendlyBoltSheet;
        /// <summary>
        /// The enemy bolt sheet
        /// </summary>
        private Image _enemyBoltSheet;
        /// <summary>
        /// The slash sheet
        /// </summary>
        private Image _slashSheet;
        /// <summary>
        /// The glow sprite
        /// </summary>
        private Image _glowSprite;
        /// <summary>
        /// The shadow sprite
        /// </summary>
        private Image _shadowSprite;
        /// <summary>
        /// The logo
        /// </summary>
        private Image _logo;
        /// <summary>
        /// The ambience
        /// </summary>
        private AudioSource _ambience;
        /// <summary>
        /// The ambience active
        /// </summary>
        private bool _ambienceActive;
        /// <summary>
        /// The ambience theme
        /// </summary>
        private int _ambienceTheme = -1;
        /// <summary>
        /// The footstep parity
        /// </summary>
        private int _footstepParity;
        /// <summary>
        /// The footstep timer
        /// </summary>
        private float _footstepTimer;
        /// <summary>
        /// The ambient sound timer
        /// </summary>
        private float _ambientSoundTimer = 3.2f;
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
        /// The animation time
        /// </summary>
        private float _animationTime;
        /// <summary>
        /// The last event serial
        /// </summary>
        private int _lastEventSerial;
        /// <summary>
        /// The rogue particle
        /// </summary>
        private readonly List<RogueParticle> _particles = new List<RogueParticle>();
        /// <summary>
        /// The hit flash
        /// </summary>
        private float _hitFlash;
        /// <summary>
        /// The hurt flash
        /// </summary>
        private float _hurtFlash;
        /// <summary>
        /// The gold flash
        /// </summary>
        private float _goldFlash;
        /// <summary>
        /// The level flash
        /// </summary>
        private float _levelFlash;
        /// <summary>
        /// The shake time
        /// </summary>
        private float _shakeTime;
        /// <summary>
        /// The visual random
        /// </summary>
        private uint _visualRandom = 0x20C0E026u;

        /// <summary>
        /// The rogue particle class
        /// </summary>
        private sealed class RogueParticle
        {
            /// <summary>
            /// Gets or sets the value of the x
            /// </summary>
            public float X { get; set; }
            /// <summary>
            /// Gets or sets the value of the y
            /// </summary>
            public float Y { get; set; }
            /// <summary>
            /// Gets or sets the value of the vx
            /// </summary>
            public float Vx { get; set; }
            /// <summary>
            /// Gets or sets the value of the vy
            /// </summary>
            public float Vy { get; set; }
            /// <summary>
            /// Gets or sets the value of the age
            /// </summary>
            public float Age { get; set; }
            /// <summary>
            /// Gets or sets the value of the duration
            /// </summary>
            public float Duration { get; set; }
            /// <summary>
            /// Gets or sets the value of the size
            /// </summary>
            public float Size { get; set; }
            /// <summary>
            /// Gets or sets the value of the rotation
            /// </summary>
            public float Rotation { get; set; }
            /// <summary>
            /// Gets or sets the value of the rotation speed
            /// </summary>
            public float RotationSpeed { get; set; }
            /// <summary>
            /// Gets or sets the value of the color
            /// </summary>
            public Color Color { get; set; }
            /// <summary>
            /// Gets or sets the value of the ring
            /// </summary>
            public bool Ring { get; set; }
        }

        /// <summary>Gets the pure game simulation.</summary>
        public RogueGame Game => _game;

        /// <summary>Gets the logical design width.</summary>
        protected override float DesignWidth => RogueGame.DesignWidth;

        /// <summary>Gets the logical design height.</summary>
        protected override float DesignHeight => RogueGame.DesignHeight;

        /// <summary>Loads every dungeon asset and starts the soundtrack.</summary>
        protected override void OnGameStart()
        {
            _icon = TryLoadImage("app.bmp");
            _wall = TryLoadImage("tree-001.bmp");
            _exit = TryLoadImage("well-001.bmp");
            _treasure = TryLoadImage("flower-005.bmp");
            _chest = TryLoadImage("train-001.bmp");
            string[] tileNames =
            {
                "tile000.bmp", "tile001.bmp", "tile002.bmp", "tile003.bmp",
                "tile017.bmp", "tile018.bmp", "tile019.bmp", "tile020.bmp",
                "tile034.bmp", "tile035.bmp", "tile036.bmp", "tile037.bmp",
                "tile051.bmp", "tile052.bmp", "tile053.bmp", "tile054.bmp"
            };
            _playerFrames = new Image[tileNames.Length];
            for (int i = 0; i < tileNames.Length; i++)
            {
                _playerFrames[i] = TryLoadImage(tileNames[i]);
            }

            _logo = TryLoadImage("logo.bmp");
            _playerSheet = TryLoadImage("player_sheet.bmp");
            string[] enemyNames =
            {
                "enemy_goblin.bmp", "enemy_skeleton.bmp", "enemy_cultist.bmp", "enemy_brute.bmp",
                "enemy_boss.bmp", "enemy_rat.bmp", "enemy_wraith.bmp"
            };
            _enemySheets = new Image[enemyNames.Length];
            for (int i = 0; i < enemyNames.Length; i++)
            {
                _enemySheets[i] = TryLoadImage(enemyNames[i]);
            }

            string[] themeTileNames = { "tiles_cellar.bmp", "tiles_flooded.bmp", "tiles_ember.bmp", "tiles_throne.bmp" };
            _tileSheets = new Image[themeTileNames.Length];
            for (int i = 0; i < themeTileNames.Length; i++)
            {
                _tileSheets[i] = TryLoadImage(themeTileNames[i]);
            }

            _chestClosed = TryLoadImage("chest_closed.bmp");
            _chestOpen = TryLoadImage("chest_open.bmp");
            _exitSheet = TryLoadImage("exit_portal.bmp");
            _relicSheet = TryLoadImage("relic_bloom.bmp");
            _goldSheet = TryLoadImage("gold.bmp");
            _potionSprite = TryLoadImage("potion.bmp");
            _equipmentSprite = TryLoadImage("equipment.bmp");
            _brazierSheet = TryLoadImage("brazier.bmp");
            _friendlyBoltSheet = TryLoadImage("projectile_friendly.bmp");
            _enemyBoltSheet = TryLoadImage("projectile_enemy.bmp");
            _slashSheet = TryLoadImage("slash.bmp");
            _glowSprite = TryLoadImage("glow.bmp");
            _shadowSprite = TryLoadImage("shadow.bmp");

            _music = CreateAudioSource("soundtrack.wav", true, _musicVolume);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates the dungeon simulation, pointer menus and on-screen input.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _animationTime += deltaTime;
            UpdateWorldAudio(deltaTime);
            UpdateAudioControls();
            HandlePointer();
            RogueScreen beforeScreen = _game.Screen;
            if (_game.Screen == RogueScreen.Playing)
            {
                float moveX = (_right ? 1f : 0f) - (_left ? 1f : 0f);
                float moveY = (_down ? 1f : 0f) - (_up ? 1f : 0f);
                _game.Update(deltaTime, moveX, moveY);
            }
            else
            {
                _game.Update(0f, 0f, 0f);
            }

            ProcessGameEvents();
            if (beforeScreen != RogueScreen.Playing && _game.Screen == RogueScreen.Playing)
            {
                _particles.Clear();
                _hitFlash = 0f;
                _hurtFlash = 0f;
                _goldFlash = 0f;
                _levelFlash = 0f;
                _shakeTime = 0f;
            }

            UpdateParticles(deltaTime);
            if (_hitFlash > 0f) _hitFlash = Math.Max(0f, _hitFlash - deltaTime);
            if (_hurtFlash > 0f) _hurtFlash = Math.Max(0f, _hurtFlash - deltaTime);
            if (_goldFlash > 0f) _goldFlash = Math.Max(0f, _goldFlash - deltaTime);
            if (_levelFlash > 0f) _levelFlash = Math.Max(0f, _levelFlash - deltaTime);
            if (_shakeTime > 0f) _shakeTime = Math.Max(0f, _shakeTime - deltaTime);
        }

        /// <summary>Handles keys for menus, movement, attacks, abilities and screens.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            if (key == ConsoleKey.F11)
            {
                ToggleFullscreen();
                return;
            }

            if (key == ConsoleKey.L)
            {
                _game.ToggleLanguage();
                return;
            }

            UpdateMovement(key, true);
            switch (_game.Screen)
            {
                case RogueScreen.Menu:
                    NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case RogueScreen.Help:
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar || key == ConsoleKey.Escape)
                    {
                        _game.CloseHelp();
                    }

                    break;
                case RogueScreen.Playing:
                    HandlePlayingKey(key);
                    break;
                case RogueScreen.Paused:
                    NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        ResumeFromPause();
                    }

                    break;
                case RogueScreen.Inventory:
                    HandleInventoryKey(key);
                    break;
                case RogueScreen.LevelUp:
                    HandleLevelUpKey(key);
                    break;
                case RogueScreen.GameOver:
                    NavigateOrActivate(key, _game.GameOverMenu, ActivateGameOverMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        ReturnToMenu();
                    }

                    break;
                case RogueScreen.Victory:
                    NavigateOrActivate(key, _game.VictoryMenu, ActivateVictoryMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        ReturnToMenu();
                    }

                    break;
            }

            ProcessGameEvents();
        }

        /// <summary>Keeps movement flags synchronized while keys are held.</summary>
        /// <param name="key">Held key.</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            UpdateMovement(key, true);
        }

        /// <summary>Clears movement flags on release.</summary>
        /// <param name="key">Released key.</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            UpdateMovement(key, false);
        }

        /// <summary>Stops soundtrack playback on exit.</summary>
        protected override void OnGameExit()
        {
            try
            {
                _music.Stop();
                if (_ambienceActive) _ambience.Stop();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Handles the playing key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandlePlayingKey(ConsoleKey key)
        {
            switch (key)
            {
                case ConsoleKey.Escape:
                    _game.Pause();
                    PlaySound("sfx_select.wav", 34f);
                    break;
                case ConsoleKey.Spacebar:
                    _game.Attack();
                    break;
                case ConsoleKey.E:
                    _game.Interact();
                    break;
                case ConsoleKey.Q:
                    if (_game.UseWhirlwind())
                    {
                        PlaySound("sfx_ability.wav", 48f);
                    }

                    break;
                case ConsoleKey.R:
                    if (_game.UseShadowBolt())
                    {
                        PlaySound("sfx_ability.wav", 44f);
                    }

                    break;
                case ConsoleKey.F:
                    if (_game.UseBlink())
                    {
                        PlaySound("sfx_ability.wav", 40f);
                    }

                    break;
                case ConsoleKey.H:
                    _game.UsePotion();
                    break;
                case ConsoleKey.I:
                case ConsoleKey.Tab:
                    _game.OpenInventory();
                    PlaySound("sfx_select.wav", 34f);
                    ClearMovement();
                    break;
            }
        }

        /// <summary>
        /// Handles the inventory key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleInventoryKey(ConsoleKey key)
        {
            if (key == ConsoleKey.I || key == ConsoleKey.Escape)
            {
                _game.CloseInventory();
                PlaySound("sfx_select.wav", 30f);
                ClearMovement();
                return;
            }

            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _game.InventoryMenu.MoveSelection(-1);
                PlaySound("sfx_select.wav", 24f);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.InventoryMenu.MoveSelection(1);
                PlaySound("sfx_select.wav", 24f);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                PlaySound("sfx_select.wav", 42f);
                _game.ActivateInventoryEntry(_game.InventoryMenu.SelectedIndex);
            }
        }

        /// <summary>
        /// Handles the level up key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleLevelUpKey(ConsoleKey key)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W || key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
            {
                _game.MoveLevelUpSelection(-1);
                PlaySound("sfx_select.wav", 24f);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S || key == ConsoleKey.RightArrow || key == ConsoleKey.D)
            {
                _game.MoveLevelUpSelection(1);
                PlaySound("sfx_select.wav", 24f);
            }
            else if (key == ConsoleKey.D1)
            {
                ChooseUpgrade(0);
            }
            else if (key == ConsoleKey.D2)
            {
                ChooseUpgrade(1);
            }
            else if (key == ConsoleKey.D3)
            {
                ChooseUpgrade(2);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                ChooseUpgrade(_game.LevelUpSelection);
            }
        }

        /// <summary>
        /// Chooses the upgrade using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        private void ChooseUpgrade(int index)
        {
            if (_game.ChooseUpgrade(index))
            {
                PlaySound("sfx_levelup.wav", 48f);
            }

            ClearMovement();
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
        /// Updates the audio controls
        /// </summary>
        private void UpdateAudioControls()
        {
            if (_game.Screen != RogueScreen.Menu || Context == null)
            {
                _volumeDragging = false;
                return;
            }

            Vector2F point = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            float toggleX = AudioPanelX + 18f;
            float toggleWidth = AudioPanelWidth - 36f;
            float sliderX = toggleX;
            float sliderWidth = toggleWidth;
            float trackY = AudioSliderY + BitmapFont.LineHeight + 8f;
            bool toggleHit = point.X >= toggleX && point.X <= toggleX + toggleWidth &&
                             point.Y >= AudioToggleY && point.Y <= AudioToggleY + 40f;
            bool sliderHit = point.X >= sliderX - 10f && point.X <= sliderX + sliderWidth + 10f &&
                             point.Y >= AudioSliderY - 4f && point.Y <= trackY + 18f;
            if (Context.Pointer.WasPressed(PointerButton.Left))
            {
                if (toggleHit)
                {
                    _musicEnabled = !_musicEnabled;
                    ApplyMusicVolume();
                    PlaySound("sfx_select.wav", 30f);
                    return;
                }

                _volumeDragging = sliderHit;
            }

            if (!_volumeDragging)
            {
                return;
            }

            if (!Context.Pointer.IsDown(PointerButton.Left))
            {
                _volumeDragging = false;
                return;
            }

            float normalized = Math.Max(0f, Math.Min(1f, (point.X - sliderX) / sliderWidth));
            _musicVolume = normalized * 100f;
            ApplyMusicVolume();
        }

        /// <summary>
        /// Applies the music volume
        /// </summary>
        private void ApplyMusicVolume()
        {
            try
            {
                _music.Volume = _musicEnabled ? _musicVolume : 0f;
                if (_ambienceActive)
                {
                    _ambience.Volume = _musicEnabled ? Math.Max(8f, _musicVolume * 0.55f) : 0f;
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Updates the world audio using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateWorldAudio(float deltaTime)
        {
            if (_game.Screen == RogueScreen.Playing)
            {
                EnsureAmbience(_game.Theme);
                if (_game.IsMoving)
                {
                    _footstepTimer -= deltaTime;
                    if (_footstepTimer <= 0f)
                    {
                        _footstepTimer = 0.27f;
                        _footstepParity ^= 1;
                        PlaySound(_footstepParity == 0 ? "sfx_footstep_0.wav" : "sfx_footstep_1.wav", 11f);
                    }
                }
                else
                {
                    _footstepTimer = 0f;
                }

                _ambientSoundTimer -= deltaTime;
                if (_ambientSoundTimer <= 0f)
                {
                    _ambientSoundTimer = 3.8f + NextVisual() * 3.8f;
                    PlaySound(ThemeAmbientEnemySound(_game.Theme), 15f);
                }
            }
            else
            {
                _footstepTimer = 0f;
            }
        }

        /// <summary>
        /// Ensures the ambience using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        private void EnsureAmbience(RogueTheme theme)
        {
            int index = (int) theme;
            if (_ambienceTheme == index && _ambienceActive)
            {
                return;
            }

            try
            {
                if (_ambienceActive)
                {
                    _ambience.Stop();
                }
            }
            catch (Exception)
            {
            }

            string[] names = { "ambience_cellar.wav", "ambience_flooded.wav", "ambience_ember.wav", "ambience_throne.wav" };
            _ambienceTheme = index;
            _ambience = CreateAudioSource(names[Math.Max(0, Math.Min(names.Length - 1, index))], true,
                _musicEnabled ? Math.Max(8f, _musicVolume * 0.55f) : 0f);
            _ambienceActive = true;
            try
            {
                _ambience.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Themes the ambient enemy sound using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The string</returns>
        private static string ThemeAmbientEnemySound(RogueTheme theme)
        {
            switch (theme)
            {
                case RogueTheme.FloodedHalls:
                    return "sfx_cultist.wav";
                case RogueTheme.EmberCatacombs:
                    return "sfx_brute.wav";
                case RogueTheme.ThroneOfAsh:
                    return "sfx_wraith.wav";
                default:
                    return "sfx_goblin.wav";
            }
        }

        /// <summary>
        /// Updates the movement using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="down">The down</param>
        private void UpdateMovement(ConsoleKey key, bool down)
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
        /// Clears the movement
        /// </summary>
        private void ClearMovement()
        {
            _up = false;
            _down = false;
            _left = false;
            _right = false;
        }

        /// <summary>
        /// Navigates the or activate using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="menu">The menu</param>
        /// <param name="activate">The activate</param>
        private void NavigateOrActivate(ConsoleKey key, UiMenu menu, Action activate)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                menu.MoveSelection(-1);
                PlaySound("sfx_select.wav", 24f);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                menu.MoveSelection(1);
                PlaySound("sfx_select.wav", 24f);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                PlaySound("sfx_select.wav", 40f);
                activate();
            }
        }

        /// <summary>
        /// Activates the main menu
        /// </summary>
        private void ActivateMainMenu()
        {
            switch (_game.MainMenu.SelectedIndex)
            {
                case 0:
                    StartRun();
                    break;
                case 1:
                    _game.ToggleLanguage();
                    break;
                case 2:
                    _game.OpenHelp();
                    break;
                case 3:
                    Context?.Exit();
                    break;
            }
        }

        /// <summary>
        /// Activates the pause menu
        /// </summary>
        private void ActivatePauseMenu()
        {
            switch (_game.PauseMenu.SelectedIndex)
            {
                case 0:
                    ResumeFromPause();
                    break;
                case 1:
                    _game.OpenInventory();
                    ClearMovement();
                    break;
                case 2:
                    StartRun();
                    break;
                case 3:
                    ReturnToMenu();
                    break;
            }
        }

        /// <summary>
        /// Activates the game over menu
        /// </summary>
        private void ActivateGameOverMenu()
        {
            if (_game.GameOverMenu.SelectedIndex == 0)
            {
                StartRun();
            }
            else
            {
                ReturnToMenu();
            }
        }

        /// <summary>
        /// Activates the victory menu
        /// </summary>
        private void ActivateVictoryMenu()
        {
            if (_game.VictoryMenu.SelectedIndex == 0)
            {
                StartRun();
            }
            else
            {
                ReturnToMenu();
            }
        }

        /// <summary>
        /// Starts the run
        /// </summary>
        private void StartRun()
        {
            _game.StartGame();
            ClearMovement();
            _particles.Clear();
            _hitFlash = 0f;
            _hurtFlash = 0f;
            _goldFlash = 0f;
            _levelFlash = 0f;
            _shakeTime = 0f;
        }

        /// <summary>
        /// Resumes the from pause
        /// </summary>
        private void ResumeFromPause()
        {
            _game.Resume();
            ClearMovement();
        }

        /// <summary>
        /// Returns the to menu
        /// </summary>
        private void ReturnToMenu()
        {
            _game.ReturnToMenu();
            ClearMovement();
        }

        /// <summary>
        /// Handles the pointer
        /// </summary>
        private void HandlePointer()
        {
            if (Context == null || !Context.Pointer.WasPressed(PointerButton.Left))
            {
                return;
            }

            Vector2F point = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            switch (_game.Screen)
            {
                case RogueScreen.Menu:
                    TryPointer(_game.MainMenu, point, MenuCenterX, MainMenuTopY, MainMenuWidth,
                        MainMenuItemHeight, MainMenuSpacing, MainMenuTitleHeight, ActivateMainMenu);
                    break;
                case RogueScreen.Paused:
                    TryPointer(_game.PauseMenu, point, MenuCenterX, PauseMenuTopY, PauseMenuWidth,
                        PauseMenuItemHeight, PauseMenuSpacing, PauseMenuTitleHeight, ActivatePauseMenu);
                    break;
                case RogueScreen.GameOver:
                    TryPointer(_game.GameOverMenu, point, MenuCenterX, ResultMenuTopY, ResultMenuWidth,
                        ResultMenuItemHeight, ResultMenuSpacing, ResultMenuTitleHeight, ActivateGameOverMenu);
                    break;
                case RogueScreen.Victory:
                    TryPointer(_game.VictoryMenu, point, MenuCenterX, ResultMenuTopY, ResultMenuWidth,
                        ResultMenuItemHeight, ResultMenuSpacing, ResultMenuTitleHeight, ActivateVictoryMenu);
                    break;
                case RogueScreen.Inventory:
                    for (int i = 0; i < _game.InventoryEntries.Count; i++)
                    {
                        UiRect row = GetInventoryRowRect(i);
                        if (point.X < row.X || point.X > row.X + row.Width ||
                            point.Y < row.Y || point.Y > row.Y + row.Height)
                        {
                            continue;
                        }

                        _game.InventoryMenu.Select(i);
                        PlaySound("sfx_select.wav", 38f);
                        _game.ActivateInventoryEntry(i);
                        break;
                    }

                    break;
                case RogueScreen.LevelUp:
                    for (int i = 0; i < _game.PendingUpgradeChoices.Count && i < 3; i++)
                    {
                        if (TryGetLevelUpCardRect(i, out UiRect card) &&
                            point.X >= card.X && point.X <= card.X + card.Width &&
                            point.Y >= card.Y && point.Y <= card.Y + card.Height)
                        {
                            ChooseUpgrade(i);
                            break;
                        }
                    }

                    break;
                case RogueScreen.Help:
                    _game.CloseHelp();
                    break;
            }
        }

        /// <summary>
        /// Tries the pointer using the specified menu
        /// </summary>
        /// <param name="menu">The menu</param>
        /// <param name="point">The point</param>
        /// <param name="centerX">The center</param>
        /// <param name="topY">The top</param>
        /// <param name="width">The width</param>
        /// <param name="itemHeight">The item height</param>
        /// <param name="spacing">The spacing</param>
        /// <param name="titleHeight">The title height</param>
        /// <param name="activate">The activate</param>
        /// <returns>The bool</returns>
        private bool TryPointer(UiMenu menu, Vector2F point, float centerX, float topY, float width,
            float itemHeight, float spacing, float titleHeight, Action activate)
        {
            int hit = menu.HitTest(point.X, point.Y, centerX, topY, width, itemHeight, spacing, titleHeight);
            if (hit < 0)
            {
                return false;
            }

            menu.Select(hit);
            PlaySound("sfx_select.wav", 38f);
            activate?.Invoke();
            return true;
        }

        /// <summary>
        /// Processes the game events
        /// </summary>
        private void ProcessGameEvents()
        {
            if (_lastEventSerial == _game.EventSerial)
            {
                return;
            }

            _lastEventSerial = _game.EventSerial;
            if (_game.LastEvent != RogueEvent.None)
            {
                HandleGameEvent(_game.LastEvent);
            }
        }

        /// <summary>
        /// Handles the game event using the specified game event
        /// </summary>
        /// <param name="gameEvent">The game event</param>
        private void HandleGameEvent(RogueEvent gameEvent)
        {
            float x = _game.LastEventX;
            float y = _game.LastEventY;
            switch (gameEvent)
            {
                case RogueEvent.Attack:
                    PlaySound("sfx_attack.wav", 34f);
                    SpawnBurst(x + _game.FacingX * 24f, y + _game.FacingY * 24f, 5,
                        new Color(255, 244, 214, 220), 0.7f);
                    break;
                case RogueEvent.Hit:
                    _hitFlash = 0.18f;
                    _shakeTime = Math.Max(_shakeTime, 0.09f);
                    PlaySound("sfx_hit.wav", 44f);
                    SpawnBurst(x, y, 8, new Color(255, 226, 152, 255), 0.95f);
                    SpawnRing(x, y, 34f, 0.22f, new Color(255, 236, 176, 255));
                    break;
                case RogueEvent.EnemyDied:
                    _hitFlash = 0.3f;
                    _shakeTime = Math.Max(_shakeTime, 0.16f);
                    PlaySound("sfx_enemy_die.wav", 48f);
                    SpawnBurst(x, y, 16, new Color(255, 142, 112, 255), 1.25f);
                    SpawnRing(x, y, 58f, 0.32f, new Color(255, 196, 132, 255));
                    break;
                case RogueEvent.BossDied:
                    _hitFlash = 0.5f;
                    _levelFlash = 0.45f;
                    _shakeTime = 0.45f;
                    PlaySound("sfx_boss.wav", 68f);
                    PlaySound("sfx_enemy_die.wav", 52f);
                    SpawnBurst(x, y, 34, new Color(255, 108, 104, 255), 1.8f);
                    SpawnRing(x, y, 150f, 0.65f, new Color(255, 220, 148, 255));
                    SpawnRing(x, y, 90f, 0.45f, new Color(255, 120, 108, 255));
                    break;
                case RogueEvent.Hurt:
                    _hurtFlash = 0.3f;
                    _shakeTime = 0.24f;
                    PlaySound("sfx_hurt.wav", 60f);
                    SpawnBurst(x, y, 12, new Color(255, 88, 96, 255), 1.15f);
                    break;
                case RogueEvent.Potion:
                    _levelFlash = 0.18f;
                    PlaySound("sfx_potion.wav", 52f);
                    SpawnBurst(x, y, 14, new Color(140, 255, 176, 255), 1.1f);
                    SpawnRing(x, y, 68f, 0.38f, new Color(150, 255, 184, 255));
                    break;
                case RogueEvent.Treasure:
                    _goldFlash = 0.26f;
                    PlaySound("sfx_pickup.wav", 58f);
                    SpawnBurst(x, y, 16, new Color(255, 228, 126, 255), 1.15f);
                    SpawnRing(x, y, 68f, 0.36f, new Color(255, 236, 160, 255));
                    break;
                case RogueEvent.PickupGold:
                    _goldFlash = 0.12f;
                    PlaySound("sfx_pickup.wav", 42f);
                    SpawnBurst(x, y, 6, new Color(255, 220, 110, 255), 0.7f);
                    break;
                case RogueEvent.PickupPotion:
                    PlaySound("sfx_pickup.wav", 46f);
                    SpawnBurst(x, y, 7, new Color(255, 156, 180, 255), 0.75f);
                    break;
                case RogueEvent.PickupItem:
                    PlaySound("sfx_chest.wav", 42f);
                    SpawnBurst(x, y, 8, new Color(190, 224, 255, 255), 0.8f);
                    break;
                case RogueEvent.Chest:
                    _goldFlash = 0.28f;
                    PlaySound("sfx_chest.wav", 58f);
                    SpawnBurst(x, y, 16, new Color(255, 220, 122, 255), 1.15f);
                    SpawnRing(x, y, 62f, 0.35f, new Color(255, 236, 164, 255));
                    break;
                case RogueEvent.LevelUp:
                    _levelFlash = 0.4f;
                    PlaySound("sfx_levelup.wav", 64f);
                    SpawnBurst(x, y, 24, new Color(255, 230, 136, 255), 1.45f);
                    SpawnRing(x, y, 120f, 0.55f, new Color(255, 236, 160, 255));
                    break;
                case RogueEvent.Stairs:
                    _goldFlash = 0.28f;
                    PlaySound("sfx_stairs.wav", 58f);
                    SpawnBurst(x, y, 18, new Color(160, 230, 255, 255), 1.25f);
                    SpawnRing(x, y, 96f, 0.5f, new Color(190, 238, 255, 255));
                    break;
                case RogueEvent.GameOver:
                    _hurtFlash = 0.5f;
                    _shakeTime = 0.45f;
                    PlaySound("sfx_hurt.wav", 68f);
                    SpawnBurst(x, y, 24, new Color(255, 84, 96, 255), 1.5f);
                    break;
                case RogueEvent.Victory:
                    _levelFlash = 0.55f;
                    PlaySound("sfx_levelup.wav", 68f);
                    PlaySound("sfx_stairs.wav", 44f);
                    SpawnBurst(x, y, 34, new Color(255, 230, 138, 255), 1.7f);
                    SpawnRing(x, y, 160f, 0.7f, new Color(255, 238, 168, 255));
                    break;
                case RogueEvent.EnemyShot:
                    PlaySound("sfx_projectile.wav", 20f);
                    SpawnBurst(x, y, 4, new Color(208, 136, 255, 255), 0.55f);
                    break;
            }
        }

        /// <summary>
        /// Spawns the burst using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        private void SpawnBurst(float x, float y, int count, Color color, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = NextVisual() * (float) Math.PI * 2f;
                float speed = (45f + NextVisual() * 140f) * scale;
                _particles.Add(new RogueParticle
                {
                    X = x + (NextVisual() - 0.5f) * 12f,
                    Y = y + (NextVisual() - 0.5f) * 12f,
                    Vx = (float) Math.Cos(angle) * speed,
                    Vy = (float) Math.Sin(angle) * speed - 14f,
                    Size = 5f + NextVisual() * 6f,
                    Duration = 0.26f + NextVisual() * 0.3f,
                    Rotation = NextVisual() * 360f,
                    RotationSpeed = -260f + NextVisual() * 520f,
                    Color = color
                });
            }
        }

        /// <summary>
        /// Spawns the ring using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="duration">The duration</param>
        /// <param name="color">The color</param>
        private void SpawnRing(float x, float y, float size, float duration, Color color)
        {
            _particles.Add(new RogueParticle
            {
                X = x,
                Y = y,
                Size = size,
                Duration = duration,
                Color = color,
                Ring = true
            });
        }

        /// <summary>
        /// Updates the particles using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateParticles(float deltaTime)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                RogueParticle particle = _particles[i];
                particle.Age += deltaTime;
                particle.X += particle.Vx * deltaTime;
                particle.Y += particle.Vy * deltaTime;
                particle.Vx *= Math.Max(0f, 1f - deltaTime * 2f);
                particle.Vy *= Math.Max(0f, 1f - deltaTime * 2f);
                particle.Rotation += particle.RotationSpeed * deltaTime;
                if (particle.Age >= particle.Duration)
                {
                    _particles.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Draws the particles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawParticles(UiBatch ui)
        {
            for (int i = 0; i < _particles.Count; i++)
            {
                RogueParticle particle = _particles[i];
                float t = Math.Max(0f, Math.Min(1f, particle.Age / Math.Max(0.001f, particle.Duration)));
                int alpha = Math.Max(0, Math.Min(255, (int) (particle.Color.A * (1f - t) * (1f - t))));
                if (alpha == 0)
                {
                    continue;
                }

                if (particle.Ring)
                {
                    DrawRing(ui, particle.X, particle.Y, particle.Size * (0.2f + 0.8f * t),
                        new Color(particle.Color.R, particle.Color.G, particle.Color.B, alpha));
                    continue;
                }

                float size = particle.Size * (1f - t * 0.35f);
                float radians = particle.Rotation * (float) Math.PI / 180f;
                float dx = (float) Math.Cos(radians) * size;
                float dy = (float) Math.Sin(radians) * size;
                ui.Line(particle.X - dx * 0.5f, particle.Y - dy * 0.5f,
                    particle.X + dx * 0.5f, particle.Y + dy * 0.5f, 2.5f,
                    new Color(particle.Color.R, particle.Color.G, particle.Color.B, alpha));
            }
        }

        /// <summary>
        /// Draws the ring using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="radius">The radius</param>
        /// <param name="color">The color</param>
        private static void DrawRing(UiBatch ui, float centerX, float centerY, float radius, Color color)
        {
            const int segments = 26;
            float previousX = centerX + radius;
            float previousY = centerY;
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * (float) Math.PI * 2f / segments;
                float x = centerX + (float) Math.Cos(angle) * radius;
                float y = centerY + (float) Math.Sin(angle) * radius;
                ui.Line(previousX, previousY, x, y, 2.5f, color);
                previousX = x;
                previousY = y;
            }
        }

        /// <summary>
        /// Nexts the visual
        /// </summary>
        /// <returns>The float</returns>
        private float NextVisual()
        {
            _visualRandom = _visualRandom * 1664525u + 1013904223u;
            return (_visualRandom >> 8 & 0x00FFFFFFu) / 16777216f;
        }

        /// <summary>Draws the dungeon, HUD, overlays and menus.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            if (Context != null)
            {
                Vector2F pointer = viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
                _pointerX = pointer.X;
                _pointerY = pointer.Y;
                _hasPointerPosition = true;
            }
            else
            {
                _hasPointerPosition = false;
            }

            RogueTheme theme = _game.Theme;
            ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight, BackgroundColor(theme));
            DrawBoard(ui, theme);
            DrawExit(ui);
            DrawChests(ui);
            DrawTreasures(ui);
            DrawDrops(ui);
            DrawEffects(ui);
            DrawParticles(ui);
            DrawEnemies(ui);
            DrawProjectiles(ui);
            DrawPlayer(ui);
            DrawFloatingTexts(ui);
            bool hudVisible = _game.Screen == RogueScreen.Playing;
            if (hudVisible)
            {
                DrawHud(ui, theme);
            }

            if (hudVisible && _game.Health > 0 && _game.Health <= 3)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_animationTime * 6.5f);
                int alpha = _game.Health == 1 ? (int) (55 + 45 * pulse) : (int) (22 + 26 * pulse);
                ui.Rect(0f, 0f, RogueGame.DesignWidth, 10f, new Color(220, 30, 44, alpha));
                ui.Rect(0f, RogueGame.DesignHeight - 10f, RogueGame.DesignWidth, 10f, new Color(220, 30, 44, alpha));
                ui.Rect(0f, 0f, 10f, RogueGame.DesignHeight, new Color(220, 30, 44, alpha));
                ui.Rect(RogueGame.DesignWidth - 10f, 0f, 10f, RogueGame.DesignHeight, new Color(220, 30, 44, alpha));
            }

            if (_hitFlash > 0f)
            {
                ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight,
                    new Color(255, 236, 184, (int) Math.Min(46f, _hitFlash * 150f)));
            }

            if (_goldFlash > 0f)
            {
                ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight,
                    new Color(255, 218, 116, (int) Math.Min(44f, _goldFlash * 160f)));
            }

            if (_levelFlash > 0f)
            {
                ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight,
                    new Color(255, 234, 150, (int) Math.Min(58f, _levelFlash * 150f)));
            }

            if (_hurtFlash > 0f)
            {
                ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight,
                    new Color(220, 42, 54, (int) Math.Min(110f, _hurtFlash * 310f)));
            }

            DrawNotification(ui);
            DrawOverlay(ui);
        }

        /// <summary>
        /// Draws the board using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="theme">The theme</param>
        private void DrawBoard(UiBatch ui, RogueTheme theme)
        {
            float boardWidth = RogueGame.GridWidth * RogueGame.TileSize;
            float boardHeight = RogueGame.GridHeight * RogueGame.TileSize;
            int themeIndex = Math.Max(0, Math.Min(3, (int) theme));
            Image tileSheet = _tileSheets.Length > themeIndex ? _tileSheets[themeIndex] : null;
            ui.Rect(RogueGame.BoardX, RogueGame.BoardY, boardWidth, boardHeight, FloorColor(theme, false));
            Color wallTint = WallTint(theme);
            const int sourceTile = 48;
            for (int y = 0; y < RogueGame.GridHeight; y++)
            {
                for (int x = 0; x < RogueGame.GridWidth; x++)
                {
                    float px = RogueGame.BoardX + x * RogueGame.TileSize;
                    float py = RogueGame.BoardY + y * RogueGame.TileSize;
                    bool wall = _game.IsWall(x, y);
                    if (tileSheet != null)
                    {
                        int index = wall ? 2 + ((x * 13 + y * 7) & 1) : ((x * 5 + y * 3) & 1);
                        ui.ImageRegion(tileSheet, px, py, RogueGame.TileSize, RogueGame.TileSize,
                            index * sourceTile, 0f, sourceTile, sourceTile);
                        continue;
                    }

                    if (wall)
                    {
                        ui.Rect(px, py, RogueGame.TileSize, RogueGame.TileSize, WallBaseColor(theme));
                        if (_wall != null)
                        {
                            ui.Image(_wall, px, py, RogueGame.TileSize, RogueGame.TileSize, wallTint);
                        }
                        else
                        {
                            ui.Rect(px + 4f, py + 4f, RogueGame.TileSize - 8f, RogueGame.TileSize - 8f, new Color(52, 84, 62, 255));
                        }
                    }
                    else
                    {
                        bool checker = ((x + y) & 1) == 0;
                        ui.Rect(px, py, RogueGame.TileSize, RogueGame.TileSize, FloorColor(theme, checker));
                        if ((x + y) % 5 == 0)
                        {
                            ui.Line(px + 6f, py + RogueGame.TileSize - 6f, px + RogueGame.TileSize - 6f,
                                py + RogueGame.TileSize - 6f, 1f, FloorAccent(theme));
                        }
                    }
                }
            }

            // Animated wall braziers and soft light pools bring the dungeon corridors to life.
            if (_brazierSheet != null)
            {
                for (int y = 1; y < RogueGame.GridHeight - 1; y++)
                {
                    for (int x = 1; x < RogueGame.GridWidth - 1; x++)
                    {
                        if (!_game.IsWall(x, y) || _game.IsWall(x - 1, y) || _game.IsWall(x + 1, y) ||
                            _game.IsWall(x, y - 1) || _game.IsWall(x, y + 1))
                        {
                            continue;
                        }

                        if (((x * 31 + y * 17 + themeIndex * 7) % 9) != 0)
                        {
                            continue;
                        }

                        float px = RogueGame.BoardX + x * RogueGame.TileSize;
                        float py = RogueGame.BoardY + y * RogueGame.TileSize;
                        int brazierFrame = (int) (_animationTime * 8f + x + y * 0.7f) & 3;
                        float pulse = 0.5f + 0.5f * (float) Math.Sin(_animationTime * 7f + x * 1.3f + y);
                        if (_glowSprite != null)
                        {
                            float glowSize = 70f + pulse * 14f;
                            ui.Image(_glowSprite, px + 24f - glowSize * 0.5f, py + 22f - glowSize * 0.5f,
                                glowSize, glowSize, new Color(255, 146, 58, (int) (36 + pulse * 28)));
                        }

                        ui.ImageRegion(_brazierSheet, px + 12f, py + 8f, 24f, 32f,
                            brazierFrame * 24f, 0f, 24f, 32f);
                    }
                }
            }

            // Theme-coloured motes drift lazily across the chamber.
            if (_glowSprite != null)
            {
                Color mote = theme == RogueTheme.FloodedHalls ? new Color(130, 214, 255, 255) :
                    theme == RogueTheme.EmberCatacombs ? new Color(255, 148, 86, 255) :
                    theme == RogueTheme.ThroneOfAsh ? new Color(194, 150, 255, 255) : new Color(170, 228, 168, 255);
                for (int i = 0; i < 22; i++)
                {
                    float speed = 4f + (i % 5) * 1.6f;
                    float mx = RogueGame.BoardX + ((i * 137.3f + _animationTime * speed) % boardWidth);
                    float my = RogueGame.BoardY + ((i * 83.7f + (float) Math.Sin(_animationTime * 0.7f + i) * 18f +
                        boardHeight) % boardHeight);
                    float pulse = 0.5f + 0.5f * (float) Math.Sin(_animationTime * 1.9f + i * 1.7f);
                    float size = 7f + (i % 3) * 2f;
                    ui.Image(_glowSprite, mx, my, size, size, new Color((int) mote.R, (int) mote.G, (int) mote.B,
                        (int) (18 + 38 * pulse)));
                }
            }

            ui.Outline(RogueGame.BoardX, RogueGame.BoardY, boardWidth, boardHeight, 3f, AccentColor(theme));
        }

        /// <summary>
        /// Draws the exit using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawExit(UiBatch ui)
        {
            float size = RogueGame.TileSize;
            float x = _game.ExitX - size * 0.5f;
            float y = _game.ExitY - size * 0.5f;
            Color tint = _game.ExitOpen ? new Color(255, 244, 190, 255) : new Color(150, 152, 168, 210);
            int portalFrame = (int) (_animationTime * (_game.ExitOpen ? 9f : 3.5f)) & 3;
            if (_game.ExitOpen && _glowSprite != null)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_animationTime * 5f);
                float glowSize = 90f + pulse * 14f;
                ui.Image(_glowSprite, _game.ExitX - glowSize * 0.5f, _game.ExitY - glowSize * 0.5f,
                    glowSize, glowSize, new Color(154, 120, 255, (int) (42 + pulse * 42)));
            }

            if (_exitSheet != null)
            {
                ui.ImageRegion(_exitSheet, x - 4f, y - 4f, size + 8f, size + 8f,
                    portalFrame * 48f, 0f, 48f, 48f, tint);
            }
            else if (_exit != null)
            {
                ui.Image(_exit, x - 4f, y - 4f, size + 8f, size + 8f, tint);
            }
            else
            {
                ui.Rect(x + 4f, y + 4f, size - 8f, size - 8f, new Color(110, 180, 240, 255));
            }

            if (_game.ExitOpen)
            {
                float pulse = 2f + (float) Math.Sin(_animationTime * 5f) * 1.5f;
                ui.Outline(x - 6f, y - 6f, size + 12f, size + 12f, pulse, new Color(255, 230, 130, 255));
            }
        }

        /// <summary>
        /// Draws the chests using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawChests(UiBatch ui)
        {
            for (int i = 0; i < _game.Chests.Count; i++)
            {
                RogueChest chest = _game.Chests[i];
                float size = 40f;
                float x = chest.X - size * 0.5f;
                float y = chest.Y - size * 0.5f;
                Image chestSprite = chest.Opened ? _chestOpen : _chestClosed;
                Color tint = chest.Opened ? new Color(188, 184, 190, 235) : new Color(255, 255, 255, 255);
                if (chestSprite != null)
                {
                    ui.Image(chestSprite, x, y, size, size, tint);
                }
                else if (_chest != null)
                {
                    ui.Image(_chest, x, y, size, size, chest.Opened ? new Color(130, 134, 150, 220) : new Color(255, 236, 196, 255));
                }
                else
                {
                    ui.Panel(x + 4f, y + 10f, size - 8f, size - 16f, new Color(126, 98, 62, 255),
                        new Color(240, 214, 152, 255), 2f);
                }

                if (!chest.Opened)
                {
                    float dx = chest.X - _game.PlayerX;
                    float dy = chest.Y - _game.PlayerY;
                    if (dx * dx + dy * dy <= 72f * 72f)
                    {
                        ui.Outline(x - 3f, y - 3f, size + 6f, size + 6f, 2f, new Color(255, 226, 130, 255));
                        ui.Text("E", chest.X, y - 20f, new Color(255, 244, 180, 255), 1.1f, UiTextAlign.Center);
                    }
                }
            }
        }

        /// <summary>
        /// Draws the treasures using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTreasures(UiBatch ui)
        {
            for (int i = 0; i < _game.Treasures.Count; i++)
            {
                RogueTreasure treasure = _game.Treasures[i];
                if (treasure.Collected)
                {
                    continue;
                }

                float bob = (float) Math.Sin(_animationTime * 4f + i) * 2.5f;
                float size = 34f;
                float x = treasure.X - size * 0.5f;
                float y = treasure.Y - size * 0.5f + bob;
                if (_glowSprite != null)
                {
                    float pulse = 0.5f + 0.5f * (float) Math.Sin(_animationTime * 4.5f + i);
                    float glowSize = 52f + pulse * 10f;
                    ui.Image(_glowSprite, treasure.X - glowSize * 0.5f, treasure.Y - glowSize * 0.5f + bob,
                        glowSize, glowSize, new Color(255, 214, 110, (int) (26 + pulse * 34)));
                }

                if (_relicSheet != null)
                {
                    int frame = (int) (_animationTime * 6f + i) & 3;
                    ui.ImageRegion(_relicSheet, x, y, size, size, frame * 32f, 0f, 32f, 32f);
                }
                else if (_treasure != null)
                {
                    ui.Image(_treasure, x, y, size, size);
                }
                else
                {
                    ui.Rect(x + 6f, y + 6f, size - 12f, size - 12f, new Color(255, 214, 90, 255));
                }

                ui.Outline(x + 2f, y + 2f, size - 4f, size - 4f, 1f, new Color(255, 238, 170, 110));
            }
        }

        /// <summary>
        /// Draws the drops using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDrops(UiBatch ui)
        {
            for (int i = 0; i < _game.Drops.Count; i++)
            {
                RogueDrop drop = _game.Drops[i];
                if (drop.Collected)
                {
                    continue;
                }

                float bob = (float) Math.Sin(_animationTime * 5f + i) * 1.5f;
                float x = drop.X;
                float y = drop.Y + bob;
                if (drop.Kind == RogueDropKind.Gold)
                {
                    if (_goldSheet != null)
                    {
                        int frame = (int) (_animationTime * 8f + i) & 3;
                        ui.ImageRegion(_goldSheet, x - 8f, y - 8f, 16f, 16f, frame * 16f, 0f, 16f, 16f);
                    }
                    else
                    {
                        ui.Rect(x - 6f, y - 6f, 12f, 12f, new Color(255, 214, 84, 255));
                        ui.Outline(x - 6f, y - 6f, 12f, 12f, 1f, new Color(120, 84, 24, 255));
                    }
                }
                else if (drop.Kind == RogueDropKind.Potion)
                {
                    if (_potionSprite != null)
                    {
                        ui.Image(_potionSprite, x - 8f, y - 10f, 16f, 20f);
                    }
                    else
                    {
                        ui.Rect(x - 5f, y - 8f, 10f, 14f, new Color(226, 72, 90, 255));
                        ui.Rect(x - 6f, y - 10f, 12f, 4f, new Color(240, 226, 210, 255));
                        ui.Outline(x - 6f, y - 10f, 12f, 16f, 1f, new Color(100, 30, 44, 255));
                    }
                }
                else if (drop.Kind == RogueDropKind.Equipment)
                {
                    Color color = drop.Item != null ? RarityColor(drop.Item.Rarity) : new Color(220, 220, 230, 255);
                    if (_equipmentSprite != null)
                    {
                        ui.Image(_equipmentSprite, x - 10f, y - 10f, 20f, 20f, color);
                    }
                    else
                    {
                        ui.Rect(x - 8f, y - 8f, 16f, 16f, color);
                        ui.Outline(x - 9f, y - 9f, 18f, 18f, 2f, new Color(255, 255, 255, 220));
                    }
                }
            }
        }

        /// <summary>
        /// Draws the effects using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEffects(UiBatch ui)
        {
            for (int i = 0; i < _game.Effects.Count; i++)
            {
                RogueEffect effect = _game.Effects[i];
                float progress = effect.MaxLife > 0f ? 1f - effect.Life / effect.MaxLife : 1f;
                float radius = effect.Radius * (0.35f + 0.65f * progress);
                int alpha = (int) Math.Max(0f, 220f * (1f - progress));
                switch (effect.Kind)
                {
                    case RogueEffectKind.Whirlwind:
                        ui.Outline(effect.X - radius, effect.Y - radius, radius * 2f, radius * 2f, 3f,
                            new Color(255, 236, 164, alpha));
                        ui.Line(effect.X - radius, effect.Y, effect.X + radius, effect.Y, 2f,
                            new Color(255, 244, 190, alpha));
                        ui.Line(effect.X, effect.Y - radius, effect.X, effect.Y + radius, 2f,
                            new Color(255, 244, 190, alpha));
                        break;
                    case RogueEffectKind.Blink:
                        ui.Outline(effect.X - radius, effect.Y - radius, radius * 2f, radius * 2f, 2f,
                            new Color(150, 230, 255, alpha));
                        break;
                    case RogueEffectKind.Death:
                        ui.Outline(effect.X - radius, effect.Y - radius, radius * 2f, radius * 2f, 2f,
                            new Color(255, 130, 130, alpha));
                        break;
                    case RogueEffectKind.Impact:
                        ui.Outline(effect.X - radius, effect.Y - radius, radius * 2f, radius * 2f, 2f,
                            new Color(200, 230, 255, alpha));
                        break;
                    case RogueEffectKind.Heal:
                        ui.Outline(effect.X - radius, effect.Y - radius, radius * 2f, radius * 2f, 2f,
                            new Color(140, 255, 170, alpha));
                        ui.Line(effect.X - radius * 0.5f, effect.Y, effect.X + radius * 0.5f, effect.Y, 2f,
                            new Color(180, 255, 190, alpha));
                        ui.Line(effect.X, effect.Y - radius * 0.5f, effect.X, effect.Y + radius * 0.5f, 2f,
                            new Color(180, 255, 190, alpha));
                        break;
                    case RogueEffectKind.LevelUp:
                        ui.Outline(effect.X - radius, effect.Y - radius, radius * 2f, radius * 2f, 3f,
                            new Color(255, 226, 130, alpha));
                        break;
                }
            }
        }

        /// <summary>
        /// Draws the enemies using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEnemies(UiBatch ui)
        {
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                RogueEnemy enemy = _game.Enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }

                int kindIndex = (int) enemy.Type;
                Image sheet = kindIndex >= 0 && kindIndex < _enemySheets.Length ? _enemySheets[kindIndex] : null;
                bool boss = enemy.IsBoss;
                float height = boss ? 82f : enemy.Type == RogueEnemyKind.Rat ? 28f :
                    enemy.Type == RogueEnemyKind.Brute ? 54f : 48f;
                float width = height;
                if (sheet != null && sheet.Width > 0 && sheet.Height > 0)
                {
                    float cellW = sheet.Width / 4f;
                    float cellH = sheet.Height / 4f;
                    width = height * cellW / Math.Max(1f, cellH);
                }

                float x = enemy.X - width * 0.5f;
                float y = enemy.Y - height * 0.62f;
                int row = ResolveSpriteRow(enemy.X, enemy.Y, _game.PlayerX, _game.PlayerY);
                int frameIndex = (int) (_animationTime * (boss ? 3.6f : enemy.Type == RogueEnemyKind.Rat ? 9f : 6f) + i) & 3;
                if (_shadowSprite != null)
                {
                    float shadowW = width * 0.88f;
                    ui.Image(_shadowSprite, enemy.X - shadowW * 0.5f, enemy.Y + height * 0.22f, shadowW, shadowW * 0.5f);
                }

                Color tint = enemy.HitFlash > 0f ? new Color(255, 244, 232, 255) : new Color(255, 255, 255, 255);
                if (sheet != null)
                {
                    ui.ImageRegion(sheet, x, y, width, height, frameIndex * (sheet.Width / 4f),
                        row * (sheet.Height / 4f), sheet.Width / 4f, sheet.Height / 4f, tint);
                }
                else
                {
                    Image fallback = ResolveFrame(row, frameIndex);
                    if (fallback != null)
                    {
                        ui.Image(fallback, x, y, width, height, EnemyTint(enemy.Type));
                    }
                    else
                    {
                        ui.Rect(x + width * 0.15f, y + height * 0.25f, width * 0.7f, height * 0.65f, EnemyTint(enemy.Type));
                    }
                }

                if (enemy.HitFlash > 0f && _glowSprite != null)
                {
                    ui.Image(_glowSprite, enemy.X - width * 0.7f, y - height * 0.15f, width * 1.4f, height * 1.25f,
                        new Color(255, 248, 228, 70));
                }

                float barWidth = boss ? 58f : enemy.Type == RogueEnemyKind.Rat ? 22f : 34f;
                float barHeight = boss ? 6f : 4f;
                float barX = enemy.X - barWidth * 0.5f;
                float barY = y - (boss ? 16f : 9f);
                float ratio = enemy.MaxHealth > 0 ? (float) enemy.Health / enemy.MaxHealth : 0f;
                ui.Rect(barX, barY, barWidth, barHeight, new Color(30, 16, 20, 220));
                ui.Rect(barX, barY, barWidth * Math.Max(0f, Math.Min(1f, ratio)), barHeight,
                    boss ? new Color(255, 178, 90, 255) : new Color(238, 88, 96, 255));
                ui.Outline(barX, barY, barWidth, barHeight, 1f, new Color(255, 224, 210, 120));

                if (boss)
                {
                    ui.Text(RogueLoc.T(RogueEnemyCatalog.NameKey(enemy.Type)), enemy.X, barY - 18f,
                        new Color(255, 224, 140, 255), 1.0f, UiTextAlign.Center);
                }
            }
        }

        /// <summary>
        /// Draws the projectiles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawProjectiles(UiBatch ui)
        {
            for (int i = 0; i < _game.Projectiles.Count; i++)
            {
                RogueProjectile projectile = _game.Projectiles[i];
                Color color = projectile.Friendly ? new Color(150, 236, 255, 255) : new Color(255, 120, 210, 255);
                float size = projectile.Radius * 2f;
                Image sheet = projectile.Friendly ? _friendlyBoltSheet : _enemyBoltSheet;
                float speed = (float) Math.Sqrt(projectile.Vx * projectile.Vx + projectile.Vy * projectile.Vy);
                float angle = speed > 0.01f ? (float) (Math.Atan2(projectile.Vy, projectile.Vx) * 180.0 / Math.PI) : 0f;
                ui.Line(projectile.X, projectile.Y, projectile.X - projectile.Vx * 0.025f,
                    projectile.Y - projectile.Vy * 0.025f, 3f,
                    new Color((int) color.R, (int) color.G, (int) color.B, 120));
                if (sheet != null)
                {
                    int frame = (int) (_animationTime * 14f + i) & 3;
                    float drawSize = Math.Max(22f, size * 3.4f);
                    ui.ImageRegion(sheet, projectile.X - drawSize * 0.5f, projectile.Y - drawSize * 0.5f,
                        drawSize, drawSize, frame * 24f, 0f, 24f, 24f, new Color(255, 255, 255, 255), angle);
                }
                else
                {
                    ui.Rect(projectile.X - size * 0.5f, projectile.Y - size * 0.5f, size, size, color);
                    ui.Outline(projectile.X - size * 0.5f - 1f, projectile.Y - size * 0.5f - 1f, size + 2f, size + 2f, 1f,
                        new Color(255, 255, 255, 220));
                }
            }
        }

        /// <summary>
        /// Draws the player using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPlayer(UiBatch ui)
        {
            int row = (int) _game.FacingDirection;
            int frameIndex = _game.IsMoving ? (int) (_animationTime * 9f) % 4 : 0;
            float width = 38f;
            float height = 48f;
            float x = _game.PlayerX - width * 0.5f;
            float y = _game.PlayerY - height * 0.62f;
            Color tint = new Color(255, 255, 255, 255);
            if (_game.Invulnerable > 0f && ((int) (_animationTime * 22f) & 1) == 0)
            {
                tint = new Color(255, 255, 255, 150);
            }

            if (_shadowSprite != null)
            {
                ui.Image(_shadowSprite, _game.PlayerX - 17f, _game.PlayerY + 10f, 34f, 16f);
            }

            if (_playerSheet != null)
            {
                float cellW = _playerSheet.Width / 4f;
                float cellH = _playerSheet.Height / 4f;
                ui.ImageRegion(_playerSheet, x, y, width, height, frameIndex * cellW, row * cellH, cellW, cellH, tint);
            }
            else
            {
                Image frame = ResolveFrame(row, frameIndex);
                if (frame != null)
                {
                    ui.Image(frame, x, y, width, height, tint);
                }
                else
                {
                    ui.Rect(x + 5f, y + 14f, width - 10f, height - 20f, new Color(120, 220, 255, 255));
                }
            }

            if (_game.AttackSwing > 0f)
            {
                float fx = _game.FacingX;
                float fy = _game.FacingY;
                float length = (float) Math.Sqrt(fx * fx + fy * fy);
                if (length < 0.001f)
                {
                    fx = 1f;
                    fy = 0f;
                }
                else
                {
                    fx /= length;
                    fy /= length;
                }

                float angle = (float) (Math.Atan2(fy, fx) * 180.0 / Math.PI);
                if (_slashSheet != null)
                {
                    float progress = 1f - Math.Max(0f, Math.Min(1f, _game.AttackSwing / 0.2f));
                    int slashFrame = Math.Max(0, Math.Min(3, (int) (progress * 4f)));
                    float slashSize = 78f;
                    float cx = _game.PlayerX + fx * 26f;
                    float cy = _game.PlayerY + fy * 26f;
                    ui.ImageRegion(_slashSheet, cx - slashSize * 0.5f, cy - slashSize * 0.5f,
                        slashSize, slashSize, slashFrame * 64f, 0f, 64f, 64f, new Color(255, 255, 255, 255), angle);
                }
                else
                {
                    float perpX = -fy;
                    float perpY = fx;
                    Color swing = new Color(255, 244, 170, 255);
                    ui.Line(_game.PlayerX + fx * 18f, _game.PlayerY + fy * 18f,
                        _game.PlayerX + fx * 58f, _game.PlayerY + fy * 58f, 3f, swing);
                    ui.Line(_game.PlayerX + fx * 34f + perpX * 18f, _game.PlayerY + fy * 34f + perpY * 18f,
                        _game.PlayerX + fx * 62f + perpX * 10f, _game.PlayerY + fy * 62f + perpY * 10f, 2f, swing);
                    ui.Line(_game.PlayerX + fx * 34f - perpX * 18f, _game.PlayerY + fy * 34f - perpY * 18f,
                        _game.PlayerX + fx * 62f - perpX * 10f, _game.PlayerY + fy * 62f - perpY * 10f, 2f, swing);
                }
            }
        }

        /// <summary>
        /// Draws the floating texts using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawFloatingTexts(UiBatch ui)
        {
            for (int i = 0; i < _game.FloatingTexts.Count; i++)
            {
                RogueFloatingText floating = _game.FloatingTexts[i];
                string text = floating.Literal
                    ? floating.Text
                    : RogueLoc.T(floating.Text, floating.Args ?? Array.Empty<object>());
                float progress = floating.MaxLife > 0f ? 1f - floating.Life / floating.MaxLife : 1f;
                float y = floating.Y - progress * 22f;
                ui.Text(text, floating.X, y, floating.Color, 1.0f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="floorTheme">The floor theme</param>
        private void DrawHud(UiBatch ui, RogueTheme floorTheme)
        {
            UiWidgetTheme theme = RogueUi.Theme(floorTheme);
            Color floorAccent = AccentColor(floorTheme);
            ui.Rect(0f, 0f, RogueGame.DesignWidth, 68f, new Color(10, 12, 22, 255));
            ui.Rect(0f, 0f, RogueGame.DesignWidth, 2f, new Color(30, 34, 54, 255));
            ui.Line(0f, 68f, RogueGame.DesignWidth, 68f, 2f, floorAccent);

            string floorLabel = RogueLoc.T("hud.floor", _game.Level, RogueGame.FinalLevel) + " • " +
                                RogueLoc.T(_game.FloorNameKey);
            RogueUi.DrawChip(ui, 16f, 10f, floorLabel, theme, theme.Accent, 1.05f, 24f);

            string[] statLabels =
            {
                RogueLoc.T("hud.level", _game.HeroLevel),
                RogueLoc.T("hud.relics", _game.CollectedTreasures, _game.TotalTreasures),
                RogueLoc.T("hud.gold", _game.Gold),
                RogueLoc.T("hud.score", _game.Score)
            };
            Color[] statAccents =
            {
                theme.Accent, RarityColor(EquipmentRarity.Legendary), theme.Accent, theme.AccentSoft
            };
            float totalStatsWidth = -8f;
            for (int i = 0; i < statLabels.Length; i++)
            {
                totalStatsWidth += RogueUi.ChipWidth(statLabels[i], 1.05f) + 8f;
            }

            float statCursor = RogueGame.DesignWidth - 16f - totalStatsWidth;
            for (int i = 0; i < statLabels.Length; i++)
            {
                RogueUi.DrawChip(ui, statCursor, 10f, statLabels[i], theme, statAccents[i], 1.05f, 24f);
                statCursor += RogueUi.ChipWidth(statLabels[i], 1.05f) + 8f;
            }

            RogueUi.DrawBar(ui, 16f, 40f, 250f, 22f,
                _game.MaxHealth > 0 ? (float) _game.Health / _game.MaxHealth : 0f,
                new Color(214, 64, 76, 255), RogueLoc.T("hud.health", _game.Health, _game.MaxHealth), theme);
            RogueUi.DrawBar(ui, 274f, 40f, 200f, 22f,
                _game.MaxEnergy > 0 ? (float) _game.Energy / _game.MaxEnergy : 0f,
                new Color(70, 152, 236, 255), RogueLoc.T("hud.energy", _game.Energy, _game.MaxEnergy), theme);
            RogueUi.DrawBar(ui, 482f, 40f, 220f, 22f,
                _game.NextLevelXp > 0 ? (float) _game.Experience / _game.NextLevelXp : 0f,
                new Color(238, 186, 72, 255), RogueLoc.T("hud.xp", _game.Experience, _game.NextLevelXp), theme);
            RogueUi.DrawChipRight(ui, RogueGame.DesignWidth - 16f, 39f,
                RogueLoc.T("hud.potions", _game.Potions), theme, new Color(255, 160, 184, 255), 1.05f, 24f);

            DrawSidebar(ui, floorTheme, theme);

            ui.Rect(0f, 660f, RogueGame.DesignWidth, 60f, new Color(8, 10, 18, 255));
            ui.Line(0f, 660f, RogueGame.DesignWidth, 660f, 2f, RogueUi.WithAlpha(floorAccent, 190));
            ui.Text(RogueLoc.T("hud.controls"), RogueGame.DesignWidth * 0.5f, 682f,
                new Color(176, 190, 214, 255), 1.05f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the sidebar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="floorTheme">The floor theme</param>
        /// <param name="theme">The theme</param>
        private void DrawSidebar(UiBatch ui, RogueTheme floorTheme, UiWidgetTheme theme)
        {
            float x = 1088f;
            float y = 72f;
            float width = 180f;
            float height = 576f;
            UiWidgets.Panel(ui, x, y, width, height, theme, false, false);

            float textX = x + 12f;
            float innerWidth = width - 24f;
            float contentY = y + 12f;
            Color header = theme.Accent;
            Color body = theme.Text;
            Color muted = theme.MutedText;

            DrawSectionHeader(ui, RogueLoc.T("hud.equipment"), textX, contentY, innerWidth, header, theme);
            contentY += 22f;
            EquipmentSlot[] slots = { EquipmentSlot.Weapon, EquipmentSlot.Armor, EquipmentSlot.Trinket };
            for (int i = 0; i < slots.Length; i++)
            {
                EquipmentSlot slot = slots[i];
                RogueItem item = _game.GetEquipped(slot);
                ui.Text(RogueLoc.T(RogueItemCatalog.SlotKey(slot)), textX, contentY, muted, 1.0f);
                contentY += 15f;
                string itemLabel = item != null ? RogueLoc.T(item.NameKey) : RogueLoc.T("hud.slot.empty");
                string wrappedItem = WrapText(itemLabel, 19);
                ui.Text(wrappedItem, textX, contentY, item != null ? RarityColor(item.Rarity) : muted, 1.0f);
                contentY += wrappedItem.Split('\n').Length * 14f + 6f;
            }

            contentY += 2f;
            ui.Rect(textX, contentY, innerWidth, 1f, RogueUi.WithAlpha(theme.Border, 160));
            contentY += 9f;

            DrawSectionHeader(ui, RogueLoc.T("hud.abilities"), textX, contentY, innerWidth, header, theme);
            contentY += 22f;
            RogueAbilityDef[] abilities = RogueAbilityCatalog.All;
            for (int i = 0; i < abilities.Length; i++)
            {
                RogueAbilityDef def = abilities[i];
                float remaining = _game.GetAbilityCooldownRemaining(def.Kind);
                UiWidgets.Chip(ui, textX, contentY, 22f, 20f, def.KeyHint, theme, theme.Accent, 1.0f);
                ui.Text(Truncate(RogueLoc.T(def.NameKey), 16), textX + 28f, contentY + 3f, body, 1.0f);
                contentY += 20f;
                string statusText = remaining > 0f
                    ? RogueLoc.T("hud.cooldown", remaining.ToString("0.0", CultureInfo.InvariantCulture))
                    : RogueLoc.T("hud.ready");
                Color statusColor = remaining > 0f ? muted : theme.Positive;
                string statusLine = def.EnergyCost.ToString(CultureInfo.InvariantCulture) + " " +
                                    RogueLoc.T("stat.energy_short") + "  " + statusText;
                ui.Text(statusLine, textX + 28f, contentY, statusColor, 1.0f);
                contentY += 16f;
            }

            contentY += 2f;
            ui.Rect(textX, contentY, innerWidth, 1f, RogueUi.WithAlpha(theme.Border, 160));
            contentY += 9f;

            UiWidgets.Chip(ui, textX, contentY, innerWidth, 24f, RogueLoc.T("hud.potions", _game.Potions),
                theme, new Color(255, 160, 184, 255), 1.0f);
            contentY += 32f;

            DrawSectionHeader(ui, RogueLoc.T("hud.objective"), textX, contentY, innerWidth, header, theme);
            contentY += 20f;
            string objective = _game.ExitOpen ? RogueLoc.T("hud.exit_open") : RogueLoc.T("hud.exit_locked");
            string wrappedObjective = WrapText(objective, 19);
            ui.Text(wrappedObjective, textX, contentY, _game.ExitOpen ? theme.Accent : body, 1.0f);
            contentY += wrappedObjective.Split('\n').Length * 14f + 8f;

            if (_game.IsBossAlive)
            {
                RogueEnemy boss = FindBoss();
                if (boss != null)
                {
                    string bossLabel = RogueLoc.T("hud.boss") + " " +
                                       RogueLoc.T(RogueEnemyCatalog.NameKey(boss.Type));
                    string wrappedBoss = WrapText(bossLabel, 19);
                    ui.Text(wrappedBoss, textX, contentY, theme.Negative, 1.0f);
                    contentY += wrappedBoss.Split('\n').Length * 14f + 4f;
                    float ratio = boss.MaxHealth > 0 ? (float) boss.Health / boss.MaxHealth : 0f;
                    UiWidgets.ProgressBar(ui, textX, contentY, innerWidth, 16f, ratio,
                        new Color(255, 168, 84, 255), theme);
                }
            }

            DrawMinimap(ui, floorTheme, x + (width - RogueGame.GridWidth * 5f) * 0.5f, y + height - 72f);
        }

        /// <summary>
        /// Draws the section header using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="color">The color</param>
        /// <param name="theme">The theme</param>
        private static void DrawSectionHeader(UiBatch ui, string label, float x, float y, float width,
            Color color, UiWidgetTheme theme)
        {
            ui.Text(label, x, y, color, 1.0f);
            ui.Rect(x, y + 16f, Math.Min(width, 42f), 2f, theme.AccentSoft);
        }

        /// <summary>
        /// Draws the minimap using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="theme">The theme</param>
        /// <param name="mapX">The map</param>
        /// <param name="mapY">The map</param>
        private void DrawMinimap(UiBatch ui, RogueTheme theme, float mapX, float mapY)
        {
            const float cell = 5f;
            float mapWidth = RogueGame.GridWidth * cell;
            float mapHeight = RogueGame.GridHeight * cell;
            ui.Rect(mapX, mapY, mapWidth, mapHeight, new Color(6, 8, 14, 255));
            for (int y = 0; y < RogueGame.GridHeight; y++)
            {
                for (int x = 0; x < RogueGame.GridWidth; x++)
                {
                    if (!_game.IsWall(x, y))
                    {
                        ui.Rect(mapX + x * cell, mapY + y * cell, cell, cell, FloorColor(theme, true));
                    }
                }
            }

            for (int i = 0; i < _game.Treasures.Count; i++)
            {
                RogueTreasure treasure = _game.Treasures[i];
                if (!treasure.Collected)
                {
                    DrawMapDot(ui, mapX, mapY, treasure.X, treasure.Y, cell, new Color(255, 224, 120, 255));
                }
            }

            for (int i = 0; i < _game.Chests.Count; i++)
            {
                RogueChest chest = _game.Chests[i];
                if (!chest.Opened)
                {
                    DrawMapDot(ui, mapX, mapY, chest.X, chest.Y, cell, new Color(255, 156, 90, 255));
                }
            }

            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                RogueEnemy enemy = _game.Enemies[i];
                if (enemy.Alive)
                {
                    DrawMapDot(ui, mapX, mapY, enemy.X, enemy.Y, cell,
                        enemy.IsBoss ? new Color(255, 92, 236, 255) : new Color(238, 92, 104, 255));
                }
            }

            DrawMapDot(ui, mapX, mapY, _game.ExitX, _game.ExitY, cell,
                _game.ExitOpen ? new Color(255, 240, 160, 255) : new Color(120, 130, 150, 255));
            DrawMapDot(ui, mapX, mapY, _game.PlayerX, _game.PlayerY, cell, new Color(130, 236, 255, 255));
            ui.Outline(mapX - 1f, mapY - 1f, mapWidth + 2f, mapHeight + 2f, 1f, new Color(130, 160, 196, 160));
        }

        /// <summary>
        /// Draws the map dot using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="mapX">The map</param>
        /// <param name="mapY">The map</param>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        /// <param name="cell">The cell</param>
        /// <param name="color">The color</param>
        private static void DrawMapDot(UiBatch ui, float mapX, float mapY, float worldX, float worldY, float cell, Color color)
        {
            int gridX = (int) Math.Floor((worldX - RogueGame.BoardX) / RogueGame.TileSize);
            int gridY = (int) Math.Floor((worldY - RogueGame.BoardY) / RogueGame.TileSize);
            if (gridX < 0 || gridY < 0 || gridX >= RogueGame.GridWidth || gridY >= RogueGame.GridHeight)
            {
                return;
            }

            ui.Rect(mapX + gridX * cell, mapY + gridY * cell, cell, cell, color);
        }

        /// <summary>
        /// Draws the notification using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawNotification(UiBatch ui)
        {
            if (_game.Screen != RogueScreen.Playing || _game.NotificationTimer <= 0f ||
                string.IsNullOrEmpty(_game.NotificationKey))
            {
                return;
            }

            string text = RogueLoc.T(_game.NotificationKey, _game.NotificationArgs ?? Array.Empty<object>());
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            const float textScale = 1.1f;
            float width = Math.Min(1080f, Math.Max(360f, BitmapFont.MeasureWidth(text, textScale) + 56f));
            float height = 40f;
            float x = RogueGame.DesignWidth * 0.5f - width * 0.5f;
            UiWidgets.Panel(ui, x, 84f, width, height, RogueUi.Inset(_game.Theme), true, true);
            float textHeight = BitmapFont.LineHeight * textScale;
            ui.Text(text, MenuCenterX, 84f + (height - textHeight) * 0.5f, new Color(255, 238, 188, 255),
                textScale, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawOverlay(UiBatch ui)
        {
            switch (_game.Screen)
            {
                case RogueScreen.Menu:
                    DrawMenuScreen(ui);
                    break;
                case RogueScreen.Help:
                    DrawHelpScreen(ui);
                    break;
                case RogueScreen.Paused:
                    DrawPauseScreen(ui);
                    break;
                case RogueScreen.Inventory:
                    DrawInventoryScreen(ui);
                    break;
                case RogueScreen.LevelUp:
                    DrawLevelUpScreen(ui);
                    break;
                case RogueScreen.GameOver:
                    DrawResultScreen(ui, false);
                    break;
                case RogueScreen.Victory:
                    DrawResultScreen(ui, true);
                    break;
            }
        }

        /// <summary>
        /// Draws the menu screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMenuScreen(UiBatch ui)
        {
            UiWidgetTheme theme = RogueUi.Theme(_game.Theme);
            UiWidgets.ModalScrim(ui, RogueGame.DesignWidth, RogueGame.DesignHeight, 224, new Color(4, 6, 14, 255));
            ui.Outline(14f, 14f, RogueGame.DesignWidth - 28f, RogueGame.DesignHeight - 28f, 1f,
                RogueUi.WithAlpha(theme.Border, 110));
            Image menuLogo = _logo ?? _icon;
            if (menuLogo != null)
            {
                ui.Image(menuLogo, MenuCenterX - 36f, 20f, 72f, 72f);
            }

            ui.Text(RogueLoc.T("game.title"), MenuCenterX, 94f, theme.Accent, 4.4f, UiTextAlign.Center);
            ui.Rect(MenuCenterX - 232f, 126f, 100f, 2f, RogueUi.WithAlpha(theme.Accent, 170));
            ui.Rect(MenuCenterX + 132f, 126f, 100f, 2f, RogueUi.WithAlpha(theme.Accent, 170));
            string subtitle = WrapText(RogueLoc.T("game.subtitle"), 64);
            ui.Text(subtitle, MenuCenterX, 166f, new Color(202, 218, 238, 255), 1.15f, UiTextAlign.Center);
            ui.Rect(MenuCenterX - 110f, 214f, 220f, 1f, RogueUi.WithAlpha(theme.Border, 160));
            ui.Rect(MenuCenterX - 5f, 210f, 10f, 9f, theme.Accent);

            DrawMenuPanel(ui, _game.MainMenu, MenuCenterX, MainMenuTopY, MainMenuWidth,
                MainMenuItemHeight, MainMenuSpacing, MainMenuTitleHeight, RogueLoc.T("menu.title_main"), theme);
            DrawAudioPanel(ui, theme);
            ui.Text(RogueLoc.T("menu.language_hint"), MenuCenterX, 668f, new Color(176, 190, 214, 255), 1.05f,
                UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the audio panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="theme">The theme</param>
        private void DrawAudioPanel(UiBatch ui, UiWidgetTheme theme)
        {
            UiWidgets.Panel(ui, AudioPanelX, AudioPanelY, AudioPanelWidth, AudioPanelHeight, theme,
                _volumeDragging, true);
            ui.Text(RogueLoc.T("audio.title"), AudioPanelX + AudioPanelWidth * 0.5f, AudioPanelY + 16f,
                theme.Accent, 1.3f, UiTextAlign.Center);
            UiWidgets.Toggle(ui, AudioPanelX + 18f, AudioToggleY, AudioPanelWidth - 36f, 40f,
                RogueLoc.T("audio.music"), _musicEnabled, false, theme, 1.05f);
            string percent = ((int) Math.Round(_musicVolume)).ToString(CultureInfo.InvariantCulture) + "%";
            UiWidgets.Slider(ui, AudioPanelX + 18f, AudioSliderY, AudioPanelWidth - 36f,
                RogueLoc.T("audio.volume"), _musicVolume / 100f, percent, theme, _volumeDragging, 1.0f);
        }

        /// <summary>
        /// Draws the menu panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="menu">The menu</param>
        /// <param name="centerX">The center</param>
        /// <param name="topY">The top</param>
        /// <param name="width">The width</param>
        /// <param name="itemHeight">The item height</param>
        /// <param name="spacing">The spacing</param>
        /// <param name="titleHeight">The title height</param>
        /// <param name="title">The title</param>
        /// <param name="theme">The theme</param>
        private void DrawMenuPanel(UiBatch ui, UiMenu menu, float centerX, float topY, float width,
            float itemHeight, float spacing, float titleHeight, string title, UiWidgetTheme theme)
        {
            float panelX = centerX - width * 0.5f;
            float panelHeight = menu.GetPanelHeight(itemHeight, spacing, titleHeight);
            UiWidgets.Panel(ui, panelX, topY, width, panelHeight, theme, false, true);
            const float titleScale = 1.6f;
            ui.Text(title, centerX, topY + (titleHeight - BitmapFont.LineHeight * titleScale) * 0.5f,
                theme.Accent, titleScale, UiTextAlign.Center);
            ui.Rect(centerX - 44f, topY + titleHeight - 12f, 88f, 2f, theme.AccentSoft);
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY, width, itemHeight, spacing, titleHeight);
                bool selected = menu.SelectedIndex == i;
                bool hovered = IsPointerInside(rect);
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, menu.Items[i], selected,
                    hovered && !selected, theme, 1.75f);
            }
        }

        /// <summary>
        /// Draws the help screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHelpScreen(UiBatch ui)
        {
            UiWidgetTheme theme = RogueUi.Theme(_game.Theme);
            UiWidgetTheme inset = RogueUi.Inset(_game.Theme);
            UiWidgets.ModalScrim(ui, RogueGame.DesignWidth, RogueGame.DesignHeight, 226, new Color(4, 6, 14, 255));
            const float panelX = 140f;
            const float panelY = 40f;
            const float panelWidth = 1000f;
            const float panelHeight = 636f;
            UiWidgets.Panel(ui, panelX, panelY, panelWidth, panelHeight, theme, false, true);
            ui.Text(RogueLoc.T("help.title"), MenuCenterX, 60f, theme.Accent, 2.3f, UiTextAlign.Center);
            ui.Rect(MenuCenterX - 70f, 102f, 140f, 2f, theme.AccentSoft);
            const float rowX = panelX + 24f;
            const float rowWidth = panelWidth - 48f;
            const float textScale = 1.2f;
            float lineHeight = BitmapFont.LineHeight * textScale;
            float y = 122f;
            for (int i = 1; i <= 8; i++)
            {
                string wrapped = WrapText(RogueLoc.T("help." + i), 88);
                int lines = wrapped.Split('\n').Length;
                float rowHeight = Math.Max(36f, lines * lineHeight + 16f);
                UiWidgets.Panel(ui, rowX, y, rowWidth, rowHeight, inset, false, false);
                UiWidgets.Chip(ui, rowX + 12f, y + (rowHeight - 24f) * 0.5f, 28f, 24f,
                    i.ToString(CultureInfo.InvariantCulture), theme, theme.Accent, 1.0f);
                ui.Text(wrapped, rowX + 52f, y + (rowHeight - lines * lineHeight) * 0.5f, theme.Text, textScale);
                y += rowHeight + 6f;
            }

            UiRect closeRect = new UiRect(MenuCenterX - 230f, 620f, 460f, 38f, new Color(0, 0, 0, 0));
            UiWidgets.Button(ui, closeRect.X, closeRect.Y, closeRect.Width, closeRect.Height,
                RogueLoc.T("help.close"), false, IsPointerInside(closeRect), theme, 1.0f);
        }

        /// <summary>
        /// Draws the pause screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseScreen(UiBatch ui)
        {
            UiWidgetTheme theme = RogueUi.Theme(_game.Theme);
            UiWidgets.ModalScrim(ui, RogueGame.DesignWidth, RogueGame.DesignHeight, 224, new Color(4, 6, 12, 255));
            DrawMenuPanel(ui, _game.PauseMenu, MenuCenterX, PauseMenuTopY, PauseMenuWidth,
                PauseMenuItemHeight, PauseMenuSpacing, PauseMenuTitleHeight,
                RogueLoc.T("menu.title_paused"), theme);
            float statsY = PauseMenuTopY +
                           _game.PauseMenu.GetPanelHeight(PauseMenuItemHeight, PauseMenuSpacing, PauseMenuTitleHeight) +
                           18f;
            const float statsWidth = 500f;
            const float statsHeight = 46f;
            float statsX = MenuCenterX - statsWidth * 0.5f;
            UiWidgets.Panel(ui, statsX, statsY, statsWidth, statsHeight, RogueUi.Inset(_game.Theme), false, true);
            const float textScale = 1.1f;
            float textHeight = BitmapFont.LineHeight * textScale;
            ui.Text(RogueLoc.T("game.run_stats", _game.HeroLevel, _game.Kills, _game.Gold), MenuCenterX,
                statsY + (statsHeight - textHeight) * 0.5f, theme.Text, textScale, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the inventory screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawInventoryScreen(UiBatch ui)
        {
            UiWidgetTheme theme = RogueUi.Theme(_game.Theme);
            UiWidgets.ModalScrim(ui, RogueGame.DesignWidth, RogueGame.DesignHeight, 226, new Color(4, 6, 12, 255));
            UiWidgets.Panel(ui, InventoryPanelX, InventoryPanelY, InventoryPanelWidth, InventoryPanelHeight,
                theme, false, true);
            UiWidgets.Panel(ui, InventoryDetailX, InventoryPanelY, InventoryDetailWidth, InventoryPanelHeight,
                theme, false, true);

            float innerX = InventoryPanelX + 16f;
            ui.Text(RogueLoc.T("menu.title_inventory"), innerX, InventoryPanelY + 14f, theme.Accent, 1.8f);
            RogueUi.DrawChipRight(ui, InventoryPanelX + InventoryPanelWidth - 16f, InventoryPanelY + 14f,
                RogueLoc.T("hud.gold", _game.Gold), theme, theme.Accent, 1.0f, 24f);
            ui.Rect(innerX, InventoryPanelY + 46f, InventoryPanelWidth - 32f, 1f,
                RogueUi.WithAlpha(theme.Border, 160));

            string equippedHeader = RogueLoc.T("inventory.equipped_header");
            UiWidgets.Chip(ui, innerX, 110f, RogueUi.ChipWidth(equippedHeader, 1f), 24f, equippedHeader,
                theme, theme.AccentSoft, 1.0f);
            string backpackHeader = RogueLoc.T("inventory.backpack_header", _game.Backpack.Count,
                RogueGame.BackpackCapacity);
            UiWidgets.Chip(ui, innerX, 264f, RogueUi.ChipWidth(backpackHeader, 1f), 24f, backpackHeader,
                theme, theme.Accent, 1.0f);

            for (int i = 0; i < _game.InventoryEntries.Count; i++)
            {
                RogueInventoryEntry entry = _game.InventoryEntries[i];
                UiRect rect = GetInventoryRowRect(i);
                bool selected = _game.InventoryMenu.SelectedIndex == i;
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, string.Empty, selected,
                    IsPointerInside(rect) && !selected, theme, 1.0f);
                RogueItem item = entry.Item;
                EquipmentSlot slot = entry.IsEquipped ? entry.Slot : item != null ? item.Slot : entry.Slot;
                string slotLabel = RogueLoc.T(RogueItemCatalog.SlotKey(slot));
                UiWidgets.Chip(ui, rect.X + 8f, rect.Y + 6f, 104f, 24f, slotLabel, theme,
                    selected ? theme.Accent : theme.AccentSoft, 1.0f);
                string valueLabel = item != null ? RogueLoc.T("hud.gold", item.Value) : string.Empty;
                float valueWidth = item != null ? RogueUi.ChipWidth(valueLabel, 1.0f) : 0f;
                if (item != null)
                {
                    UiWidgets.Chip(ui, rect.X + rect.Width - 8f - valueWidth, rect.Y + 6f, valueWidth, 24f,
                        valueLabel, theme, theme.Accent, 1.0f);
                }

                float nameX = rect.X + 8f + 104f + 12f;
                float nameRight = item != null ? rect.X + rect.Width - 8f - valueWidth - 10f : rect.X + rect.Width - 8f;
                int maxChars = Math.Max(4, (int) ((nameRight - nameX) / (BitmapFont.Advance * 1.05f)));
                string display = item != null ? item.DisplayName : RogueLoc.T("hud.slot.empty");
                ui.Text(Truncate(display, maxChars), nameX,
                    rect.Y + (rect.Height - BitmapFont.LineHeight * 1.05f) * 0.5f,
                    item != null ? RarityColor(item.Rarity) : theme.MutedText, 1.05f);
            }

            int selectedIndex = _game.InventoryMenu.SelectedIndex;
            RogueInventoryEntry detailEntry = selectedIndex >= 0 && selectedIndex < _game.InventoryEntries.Count
                ? _game.InventoryEntries[selectedIndex]
                : null;
            DrawInventoryDetail(ui, detailEntry, theme);
            ui.Text(RogueLoc.T("inventory.hint"), MenuCenterX, 682f, new Color(176, 190, 214, 255), 1.0f,
                UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the inventory detail using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="entry">The entry</param>
        /// <param name="theme">The theme</param>
        private void DrawInventoryDetail(UiBatch ui, RogueInventoryEntry entry, UiWidgetTheme theme)
        {
            float x = InventoryDetailX + 18f;
            float innerWidth = InventoryDetailWidth - 36f;
            float y = InventoryPanelY + 16f;
            RogueItem item = entry?.Item;
            if (entry != null)
            {
                EquipmentSlot slot = entry.IsEquipped ? entry.Slot : item != null ? item.Slot : entry.Slot;
                string slotLabel = RogueLoc.T(RogueItemCatalog.SlotKey(slot));
                float slotWidth = RogueUi.ChipWidth(slotLabel, 1.0f);
                UiWidgets.Chip(ui, x, y, slotWidth, 24f, slotLabel, theme, theme.AccentSoft, 1.0f);
                if (item != null)
                {
                    string rarityLabel = RogueLoc.T(item.RarityKey);
                    float rarityWidth = RogueUi.ChipWidth(rarityLabel, 1.0f);
                    UiWidgets.Chip(ui, x + slotWidth + 8f, y, rarityWidth, 24f, rarityLabel, theme,
                        RarityColor(item.Rarity), 1.0f);
                }

                y += 32f;
            }

            if (item == null)
            {
                ui.Text(RogueLoc.T("inventory.empty_slot"), x, y, theme.MutedText, 1.15f);
                y += 26f;
            }
            else
            {
                string name = WrapText(item.DisplayName, 30);
                ui.Text(name, x, y, RarityColor(item.Rarity), 1.3f);
                y += name.Split('\n').Length * BitmapFont.LineHeight * 1.3f + 8f;
                string stats = WrapText(item.StatsText, 38);
                ui.Text(stats, x, y, theme.Text, 1.05f);
                y += stats.Split('\n').Length * BitmapFont.LineHeight * 1.05f + 8f;
                string valueLabel = RogueLoc.T("hud.gold", item.Value);
                float valueWidth = Math.Max(90f, RogueUi.ChipWidth(valueLabel, 1.0f));
                UiWidgets.Chip(ui, x, y, valueWidth, 24f, valueLabel, theme, theme.Accent, 1.0f);
                y += 34f;
                ui.Rect(x, y, innerWidth, 1f, RogueUi.WithAlpha(theme.Border, 160));
                y += 12f;
                ui.Text(RogueLoc.T("inventory.current_equipped"), x, y, theme.Accent, 1.05f);
                y += 18f;
                RogueItem current = _game.GetEquipped(item.Slot);
                string currentName = current != null
                    ? WrapText(current.DisplayName, 34)
                    : RogueLoc.T("inventory.no_equipped");
                ui.Text(currentName, x, y, current != null ? RarityColor(current.Rarity) : theme.MutedText, 1.05f);
                y += currentName.Split('\n').Length * BitmapFont.LineHeight * 1.05f + 8f;
            }

            ui.Rect(x, y, innerWidth, 1f, RogueUi.WithAlpha(theme.Border, 160));
            y += 12f;
            ui.Text(RogueLoc.T("inventory.current_stats"), x, y, theme.Accent, 1.05f);
            y += 20f;
            string[] statLabels =
            {
                RogueLoc.T("stat.attack_long"),
                RogueLoc.T("stat.defense_long"),
                RogueLoc.T("stat.health_long"),
                RogueLoc.T("stat.energy_long"),
                RogueLoc.T("stat.crit_long"),
                RogueLoc.T("stat.speed_long"),
                RogueLoc.T("stat.lifesteal_long"),
                RogueLoc.T("stat.ability_long"),
                RogueLoc.T("stat.cooldown_long"),
                RogueLoc.T("stat.gold_long"),
                RogueLoc.T("stat.potion_long")
            };
            string[] statValues =
            {
                _game.AttackPower.ToString(CultureInfo.InvariantCulture),
                _game.Defense.ToString(CultureInfo.InvariantCulture),
                _game.MaxHealth.ToString(CultureInfo.InvariantCulture),
                _game.MaxEnergy.ToString(CultureInfo.InvariantCulture),
                _game.CritChance.ToString(CultureInfo.InvariantCulture) + "%",
                _game.MoveSpeed.ToString("0", CultureInfo.InvariantCulture),
                _game.LifestealPercent.ToString(CultureInfo.InvariantCulture) + "%",
                _game.AbilityPowerPercent.ToString(CultureInfo.InvariantCulture) + "%",
                _game.CooldownReductionPercent.ToString(CultureInfo.InvariantCulture) + "%",
                _game.GoldBonusPercent.ToString(CultureInfo.InvariantCulture) + "%",
                _game.PotionPower.ToString(CultureInfo.InvariantCulture)
            };
            for (int i = 0; i < statLabels.Length; i++)
            {
                ui.Text(statLabels[i], x, y, theme.MutedText, 1.0f);
                ui.Text(statValues[i], x + innerWidth, y, theme.Text, 1.0f, UiTextAlign.Right);
                y += 20f;
            }
        }

        /// <summary>
        /// Draws the level up screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLevelUpScreen(UiBatch ui)
        {
            UiWidgetTheme theme = RogueUi.Theme(_game.Theme);
            UiWidgets.ModalScrim(ui, RogueGame.DesignWidth, RogueGame.DesignHeight, 226, new Color(4, 8, 18, 255));
            ui.Text(RogueLoc.T("levelup.title"), MenuCenterX, 70f, theme.Accent, 2.3f, UiTextAlign.Center);
            for (int i = 0; i < _game.PendingUpgradeChoices.Count && i < 3; i++)
            {
                if (!TryGetLevelUpCardRect(i, out UiRect card))
                {
                    continue;
                }

                bool selected = i == _game.LevelUpSelection;
                RogueUpgradeDef upgrade = _game.PendingUpgradeChoices[i];
                UiWidgets.Panel(ui, card.X, card.Y, card.Width, card.Height, theme, selected, true);
                string number = (i + 1).ToString(CultureInfo.InvariantCulture);
                float numberWidth = RogueUi.ChipWidth(number, 1.1f);
                UiWidgets.Chip(ui, card.X + (card.Width - numberWidth) * 0.5f, card.Y + 16f, numberWidth, 26f,
                    number, theme, selected ? theme.Accent : theme.Border, 1.1f);
                float centerX = card.X + card.Width * 0.5f;
                string name = WrapText(upgrade.DisplayName, 26);
                ui.Text(name, centerX, card.Y + 66f, selected ? theme.SelectedText : theme.Text, 1.5f,
                    UiTextAlign.Center);
                ui.Rect(card.X + 60f, card.Y + 112f, card.Width - 120f, 1f,
                    RogueUi.WithAlpha(theme.Border, 160));
                string description = WrapText(upgrade.Description, 33);
                ui.Text(description, centerX, card.Y + 128f, new Color(204, 220, 240, 255), 1.12f,
                    UiTextAlign.Center);
                DrawUpgradeBonusChips(ui, upgrade, card, theme, selected ? theme.Accent : theme.AccentSoft);
            }

            ui.Text(RogueLoc.T("levelup.hint"), MenuCenterX, 600f, new Color(204, 218, 238, 255), 1.05f,
                UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the upgrade bonus chips using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="upgrade">The upgrade</param>
        /// <param name="card">The card</param>
        /// <param name="theme">The theme</param>
        /// <param name="accent">The accent</param>
        private static void DrawUpgradeBonusChips(UiBatch ui, RogueUpgradeDef upgrade, UiRect card,
            UiWidgetTheme theme, Color accent)
        {
            List<string> labels = new List<string>();
            AddBonusChip(labels, upgrade.MaxHealth, "stat.health_short", string.Empty);
            AddBonusChip(labels, upgrade.Attack, "stat.attack_short", string.Empty);
            AddBonusChip(labels, upgrade.Defense, "stat.defense_short", string.Empty);
            AddBonusChip(labels, upgrade.MaxEnergy, "stat.energy_short", string.Empty);
            AddBonusChip(labels, upgrade.CritPercent, "stat.crit_short", "%");
            AddBonusChip(labels, upgrade.SpeedPercent, "stat.speed_short", "%");
            AddBonusChip(labels, upgrade.LifestealPercent, "stat.lifesteal_short", "%");
            AddBonusChip(labels, upgrade.PotionPower, "stat.potion_short", string.Empty);
            AddBonusChip(labels, upgrade.PotionCount, "stat.potion_short", string.Empty);
            AddBonusChip(labels, upgrade.CooldownReductionPercent, "stat.cooldown_short", "%");
            AddBonusChip(labels, upgrade.AbilityPowerPercent, "stat.ability_short", "%");
            AddBonusChip(labels, upgrade.GoldBonusPercent, "stat.gold_short", "%");
            AddBonusChip(labels, upgrade.AreaPercent, "stat.area_short", "%");
            AddBonusChip(labels, upgrade.EnergyRegenPercent, "stat.regen_short", "%");
            float chipX = card.X + 20f;
            float chipY = card.Y + 228f;
            float maxRight = card.X + card.Width - 20f;
            for (int i = 0; i < labels.Count; i++)
            {
                float width = RogueUi.ChipWidth(labels[i], 1.0f);
                if (chipX + width > maxRight && chipX > card.X + 20f)
                {
                    chipX = card.X + 20f;
                    chipY += 30f;
                }

                UiWidgets.Chip(ui, chipX, chipY, width, 24f, labels[i], theme, accent, 1.0f);
                chipX += width + 6f;
            }
        }

        /// <summary>
        /// Adds the bonus chip using the specified labels
        /// </summary>
        /// <param name="labels">The labels</param>
        /// <param name="value">The value</param>
        /// <param name="key">The key</param>
        /// <param name="suffix">The suffix</param>
        private static void AddBonusChip(List<string> labels, int value, string key, string suffix)
        {
            if (value == 0)
            {
                return;
            }

            labels.Add(RogueLoc.T(key) + " +" + value.ToString(CultureInfo.InvariantCulture) + suffix);
        }

        /// <summary>
        /// Draws the result screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="victory">The victory</param>
        private void DrawResultScreen(UiBatch ui, bool victory)
        {
            UiWidgetTheme theme = RogueUi.Theme(_game.Theme);
            Color dim = victory ? new Color(6, 20, 14, 255) : new Color(20, 6, 10, 255);
            UiWidgets.ModalScrim(ui, RogueGame.DesignWidth, RogueGame.DesignHeight, 226, dim);
            Color titleColor = victory ? new Color(255, 224, 140, 255) : new Color(255, 138, 142, 255);
            ui.Text(RogueLoc.T(victory ? "menu.title_victory" : "menu.title_game_over"), MenuCenterX, 70f,
                titleColor, 3.0f, UiTextAlign.Center);
            ui.Rect(MenuCenterX - 90f, 128f, 180f, 2f, victory ? theme.Accent : new Color(255, 120, 128, 255));
            const float summaryWidth = 560f;
            const float summaryHeight = 136f;
            float summaryX = MenuCenterX - summaryWidth * 0.5f;
            const float summaryY = 146f;
            UiWidgets.Panel(ui, summaryX, summaryY, summaryWidth, summaryHeight, theme, victory, true);
            ui.Text(RogueLoc.T("game.score_line", _game.Score, _game.BestScore, _game.Level), MenuCenterX, 170f,
                theme.SelectedText, 1.25f, UiTextAlign.Center);
            ui.Rect(summaryX + 40f, 206f, summaryWidth - 80f, 1f, RogueUi.WithAlpha(theme.Border, 180));
            ui.Text(RogueLoc.T("game.run_stats", _game.HeroLevel, _game.Kills, _game.Gold), MenuCenterX, 222f,
                theme.Text, 1.1f, UiTextAlign.Center);
            UiMenu menu = victory ? _game.VictoryMenu : _game.GameOverMenu;
            DrawMenuPanel(ui, menu, MenuCenterX, ResultMenuTopY, ResultMenuWidth, ResultMenuItemHeight,
                ResultMenuSpacing, ResultMenuTitleHeight, RogueLoc.T("menu.title_actions"), theme);
        }

        /// <summary>
        /// Gets the inventory row rect using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The ui rect</returns>
        private static UiRect GetInventoryRowRect(int index)
        {
            float y = index < 3
                ? InventoryEquippedFirstY + index * InventoryRowStep
                : InventoryBackpackFirstY + (index - 3) * InventoryRowStep;
            return new UiRect(InventoryRowsX, y, InventoryRowsWidth, InventoryRowHeight,
                new Color(0, 0, 0, 0));
        }

        /// <summary>
        /// Ises the pointer inside using the specified rect
        /// </summary>
        /// <param name="rect">The rect</param>
        /// <returns>The bool</returns>
        private bool IsPointerInside(UiRect rect)
        {
            return _hasPointerPosition &&
                   _pointerX >= rect.X && _pointerX <= rect.X + rect.Width &&
                   _pointerY >= rect.Y && _pointerY <= rect.Y + rect.Height;
        }

        /// <summary>
        /// Tries the get level up card rect using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="rect">The rect</param>
        /// <returns>The bool</returns>
        private static bool TryGetLevelUpCardRect(int index, out UiRect rect)
        {
            float totalWidth = LevelUpCardWidth * 3f + LevelUpCardGap * 2f;
            float startX = (RogueGame.DesignWidth - totalWidth) * 0.5f;
            if (index < 0 || index >= 3)
            {
                rect = default;
                return false;
            }

            rect = new UiRect(startX + index * (LevelUpCardWidth + LevelUpCardGap), LevelUpCardTop,
                LevelUpCardWidth, LevelUpCardHeight, new Color(0, 0, 0, 0));
            return true;
        }

        /// <summary>
        /// Resolves the frame using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        /// <param name="frameIndex">The frame index</param>
        /// <returns>The image</returns>
        private Image ResolveFrame(int row, int frameIndex)
        {
            if (_playerFrames.Length == 0)
            {
                return null;
            }

            int safeRow = Math.Max(0, Math.Min(3, row));
            int safeFrame = Math.Abs(frameIndex) % 4;
            int index = safeRow * 4 + safeFrame;
            return index < _playerFrames.Length ? _playerFrames[index] : null;
        }

        /// <summary>
        /// Resolves the sprite row using the specified from x
        /// </summary>
        /// <param name="fromX">The from</param>
        /// <param name="fromY">The from</param>
        /// <param name="toX">The to</param>
        /// <param name="toY">The to</param>
        /// <returns>The int</returns>
        private static int ResolveSpriteRow(float fromX, float fromY, float toX, float toY)
        {
            float dx = toX - fromX;
            float dy = toY - fromY;
            if (Math.Abs(dx) >= Math.Abs(dy))
            {
                return dx >= 0f ? (int) RogueDirection.Right : (int) RogueDirection.Left;
            }

            return dy >= 0f ? (int) RogueDirection.Down : (int) RogueDirection.Up;
        }

        /// <summary>
        /// Finds the boss
        /// </summary>
        /// <returns>The rogue enemy</returns>
        private RogueEnemy FindBoss()
        {
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                RogueEnemy enemy = _game.Enemies[i];
                if (enemy.Alive && enemy.IsBoss)
                {
                    return enemy;
                }
            }

            return null;
        }

        /// <summary>
        /// Enemies the tint using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The color</returns>
        private static Color EnemyTint(RogueEnemyKind kind)
        {
            return new Color(255, 255, 255, 255);
        }

        /// <summary>
        /// Rarities the color using the specified rarity
        /// </summary>
        /// <param name="rarity">The rarity</param>
        /// <returns>The color</returns>
        private static Color RarityColor(EquipmentRarity rarity)
        {
            switch (rarity)
            {
                case EquipmentRarity.Rare:
                    return new Color(130, 190, 255, 255);
                case EquipmentRarity.Epic:
                    return new Color(214, 150, 255, 255);
                case EquipmentRarity.Legendary:
                    return new Color(255, 204, 110, 255);
                default:
                    return new Color(226, 232, 240, 255);
            }
        }

        /// <summary>
        /// Backgrounds the color using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The color</returns>
        private static Color BackgroundColor(RogueTheme theme)
        {
            switch (theme)
            {
                case RogueTheme.FloodedHalls:
                    return new Color(6, 12, 20, 255);
                case RogueTheme.EmberCatacombs:
                    return new Color(18, 8, 10, 255);
                case RogueTheme.ThroneOfAsh:
                    return new Color(10, 8, 16, 255);
                default:
                    return new Color(8, 12, 12, 255);
            }
        }

        /// <summary>
        /// Floors the color using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <param name="alternate">The alternate</param>
        /// <returns>The color</returns>
        private static Color FloorColor(RogueTheme theme, bool alternate)
        {
            switch (theme)
            {
                case RogueTheme.FloodedHalls:
                    return alternate ? new Color(24, 46, 64, 255) : new Color(20, 38, 54, 255);
                case RogueTheme.EmberCatacombs:
                    return alternate ? new Color(54, 26, 26, 255) : new Color(44, 21, 22, 255);
                case RogueTheme.ThroneOfAsh:
                    return alternate ? new Color(34, 28, 46, 255) : new Color(28, 23, 38, 255);
                default:
                    return alternate ? new Color(30, 48, 38, 255) : new Color(25, 40, 32, 255);
            }
        }

        /// <summary>
        /// Floors the accent using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The color</returns>
        private static Color FloorAccent(RogueTheme theme)
        {
            switch (theme)
            {
                case RogueTheme.FloodedHalls:
                    return new Color(70, 122, 156, 120);
                case RogueTheme.EmberCatacombs:
                    return new Color(142, 74, 62, 120);
                case RogueTheme.ThroneOfAsh:
                    return new Color(104, 88, 142, 120);
                default:
                    return new Color(76, 118, 88, 110);
            }
        }

        /// <summary>
        /// Walls the base color using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The color</returns>
        private static Color WallBaseColor(RogueTheme theme)
        {
            switch (theme)
            {
                case RogueTheme.FloodedHalls:
                    return new Color(14, 28, 40, 255);
                case RogueTheme.EmberCatacombs:
                    return new Color(32, 16, 18, 255);
                case RogueTheme.ThroneOfAsh:
                    return new Color(20, 16, 30, 255);
                default:
                    return new Color(16, 28, 22, 255);
            }
        }

        /// <summary>
        /// Walls the tint using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The color</returns>
        private static Color WallTint(RogueTheme theme)
        {
            switch (theme)
            {
                case RogueTheme.FloodedHalls:
                    return new Color(170, 210, 232, 255);
                case RogueTheme.EmberCatacombs:
                    return new Color(232, 170, 150, 255);
                case RogueTheme.ThroneOfAsh:
                    return new Color(190, 178, 220, 255);
                default:
                    return new Color(196, 228, 196, 255);
            }
        }

        /// <summary>
        /// Accents the color using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The color</returns>
        private static Color AccentColor(RogueTheme theme)
        {
            switch (theme)
            {
                case RogueTheme.FloodedHalls:
                    return new Color(114, 178, 220, 255);
                case RogueTheme.EmberCatacombs:
                    return new Color(220, 132, 106, 255);
                case RogueTheme.ThroneOfAsh:
                    return new Color(188, 152, 236, 255);
                default:
                    return new Color(142, 196, 152, 255);
            }
        }

        /// <summary>
        /// Wraps the text using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="maxChars">The max chars</param>
        /// <returns>The string</returns>
        private static string WrapText(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            if (maxChars <= 0)
            {
                return text;
            }

            string[] words = text.Split(' ');
            List<string> lines = new List<string>();
            string current = string.Empty;
            for (int i = 0; i < words.Length; i++)
            {
                string word = words[i];
                if (word.Length == 0)
                {
                    continue;
                }

                if (current.Length == 0)
                {
                    current = word;
                }
                else if (current.Length + 1 + word.Length <= maxChars)
                {
                    current += " " + word;
                }
                else
                {
                    lines.Add(current);
                    current = word;
                }
            }

            if (current.Length > 0)
            {
                lines.Add(current);
            }

            return string.Join("\n", lines);
        }

        /// <summary>
        /// Truncates the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="maxChars">The max chars</param>
        /// <returns>The string</returns>
        private static string Truncate(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxChars)
            {
                return text ?? string.Empty;
            }

            if (maxChars <= 2)
            {
                return text.Substring(0, Math.Max(0, maxChars));
            }

            return text.Substring(0, maxChars - 2) + "..";
        }
    }
}
