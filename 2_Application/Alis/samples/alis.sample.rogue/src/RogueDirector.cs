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
        private const float MenuCenterX = 640f;
        private const float MainMenuTopY = 302f;
        private const float PauseMenuTopY = 270f;
        private const float ResultMenuTopY = 300f;
        private const float InventoryMenuCenterX = 470f;
        private const float InventoryMenuTopY = 120f;
        private const float InventoryMenuWidth = 760f;
        private const float InventoryItemHeight = 36f;
        private const float InventorySpacing = 4f;
        private const float InventoryTitleHeight = 56f;
        private const float LevelUpCardWidth = 360f;
        private const float LevelUpCardHeight = 360f;
        private const float LevelUpCardGap = 24f;
        private const float LevelUpCardTop = 190f;

        private readonly RogueGame _game = new RogueGame();
        private AudioSource _music;
        private Image _icon;
        private Image _wall;
        private Image _exit;
        private Image _treasure;
        private Image _chest;
        private Image[] _playerFrames = Array.Empty<Image>();
        private bool _up;
        private bool _down;
        private bool _left;
        private bool _right;
        private float _animationTime;
        private int _lastEventSerial;
        private readonly List<RogueParticle> _particles = new List<RogueParticle>();
        private float _hitFlash;
        private float _hurtFlash;
        private float _goldFlash;
        private float _levelFlash;
        private float _shakeTime;
        private uint _visualRandom = 0x20C0E026u;

        private sealed class RogueParticle
        {
            public float X { get; set; }
            public float Y { get; set; }
            public float Vx { get; set; }
            public float Vy { get; set; }
            public float Age { get; set; }
            public float Duration { get; set; }
            public float Size { get; set; }
            public float Rotation { get; set; }
            public float RotationSpeed { get; set; }
            public Color Color { get; set; }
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

            _music = CreateAudioSource("soundtrack.wav", true, 42f);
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
            }
            catch (Exception)
            {
            }
        }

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

        private void ChooseUpgrade(int index)
        {
            if (_game.ChooseUpgrade(index))
            {
                PlaySound("sfx_levelup.wav", 48f);
            }

            ClearMovement();
        }

        private void ToggleFullscreen()
        {
            if (Context?.GraphicManager == null)
            {
                return;
            }

            Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
        }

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

        private void ClearMovement()
        {
            _up = false;
            _down = false;
            _left = false;
            _right = false;
        }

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

        private void ResumeFromPause()
        {
            _game.Resume();
            ClearMovement();
        }

        private void ReturnToMenu()
        {
            _game.ReturnToMenu();
            ClearMovement();
        }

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
                    TryPointer(_game.MainMenu, point, MenuCenterX, MainMenuTopY, UiMenu.DefaultWidth,
                        UiMenu.DefaultItemHeight, UiMenu.DefaultSpacing, UiMenu.DefaultTitleHeight, ActivateMainMenu);
                    break;
                case RogueScreen.Paused:
                    TryPointer(_game.PauseMenu, point, MenuCenterX, PauseMenuTopY, UiMenu.DefaultWidth,
                        UiMenu.DefaultItemHeight, UiMenu.DefaultSpacing, UiMenu.DefaultTitleHeight, ActivatePauseMenu);
                    break;
                case RogueScreen.GameOver:
                    TryPointer(_game.GameOverMenu, point, MenuCenterX, ResultMenuTopY, UiMenu.DefaultWidth,
                        UiMenu.DefaultItemHeight, UiMenu.DefaultSpacing, UiMenu.DefaultTitleHeight, ActivateGameOverMenu);
                    break;
                case RogueScreen.Victory:
                    TryPointer(_game.VictoryMenu, point, MenuCenterX, ResultMenuTopY, UiMenu.DefaultWidth,
                        UiMenu.DefaultItemHeight, UiMenu.DefaultSpacing, UiMenu.DefaultTitleHeight, ActivateVictoryMenu);
                    break;
                case RogueScreen.Inventory:
                    if (TryPointer(_game.InventoryMenu, point, InventoryMenuCenterX, InventoryMenuTopY,
                        InventoryMenuWidth, InventoryItemHeight, InventorySpacing, InventoryTitleHeight, null))
                    {
                        _game.ActivateInventoryEntry(_game.InventoryMenu.SelectedIndex);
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
                    PlaySound("sfx_ability.wav", 20f);
                    SpawnBurst(x, y, 4, new Color(208, 136, 255, 255), 0.55f);
                    break;
            }
        }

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
            DrawHud(ui, theme);
            if (_game.Screen == RogueScreen.Playing && _game.Health > 0 && _game.Health <= 3)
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

        private void DrawBoard(UiBatch ui, RogueTheme theme)
        {
            float boardWidth = RogueGame.GridWidth * RogueGame.TileSize;
            float boardHeight = RogueGame.GridHeight * RogueGame.TileSize;
            ui.Rect(RogueGame.BoardX, RogueGame.BoardY, boardWidth, boardHeight, FloorColor(theme, false));
            Color wallTint = WallTint(theme);
            for (int y = 0; y < RogueGame.GridHeight; y++)
            {
                for (int x = 0; x < RogueGame.GridWidth; x++)
                {
                    float px = RogueGame.BoardX + x * RogueGame.TileSize;
                    float py = RogueGame.BoardY + y * RogueGame.TileSize;
                    if (_game.IsWall(x, y))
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

            ui.Outline(RogueGame.BoardX, RogueGame.BoardY, boardWidth, boardHeight, 3f, AccentColor(theme));
        }

        private void DrawExit(UiBatch ui)
        {
            float size = RogueGame.TileSize;
            float x = _game.ExitX - size * 0.5f;
            float y = _game.ExitY - size * 0.5f;
            Color tint = _game.ExitOpen ? new Color(255, 244, 190, 255) : new Color(145, 148, 160, 190);
            if (_exit != null)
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

        private void DrawChests(UiBatch ui)
        {
            for (int i = 0; i < _game.Chests.Count; i++)
            {
                RogueChest chest = _game.Chests[i];
                float size = 40f;
                float x = chest.X - size * 0.5f;
                float y = chest.Y - size * 0.5f;
                Color tint = chest.Opened ? new Color(130, 134, 150, 220) : new Color(255, 236, 196, 255);
                if (_chest != null)
                {
                    ui.Image(_chest, x, y, size, size, tint);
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
                float size = 32f;
                float x = treasure.X - size * 0.5f;
                float y = treasure.Y - size * 0.5f + bob;
                if (_treasure != null)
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
                    ui.Rect(x - 6f, y - 6f, 12f, 12f, new Color(255, 214, 84, 255));
                    ui.Outline(x - 6f, y - 6f, 12f, 12f, 1f, new Color(120, 84, 24, 255));
                }
                else if (drop.Kind == RogueDropKind.Potion)
                {
                    ui.Rect(x - 5f, y - 8f, 10f, 14f, new Color(226, 72, 90, 255));
                    ui.Rect(x - 6f, y - 10f, 12f, 4f, new Color(240, 226, 210, 255));
                    ui.Outline(x - 6f, y - 10f, 12f, 16f, 1f, new Color(100, 30, 44, 255));
                }
                else if (drop.Kind == RogueDropKind.Equipment)
                {
                    Color color = drop.Item != null ? RarityColor(drop.Item.Rarity) : new Color(220, 220, 230, 255);
                    ui.Rect(x - 8f, y - 8f, 16f, 16f, color);
                    ui.Outline(x - 9f, y - 9f, 18f, 18f, 2f, new Color(255, 255, 255, 220));
                }
            }
        }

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

        private void DrawEnemies(UiBatch ui)
        {
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                RogueEnemy enemy = _game.Enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }

                bool boss = enemy.IsBoss;
                float width = boss ? 48f : 30f;
                float height = boss ? 88f : 54f;
                float x = enemy.X - width * 0.5f;
                float y = enemy.Y - height * 0.56f;
                int row = ResolveSpriteRow(enemy.X, enemy.Y, _game.PlayerX, _game.PlayerY);
                int frameIndex = (int) (_animationTime * (boss ? 4f : 6f) + i) % 4;
                Image frame = ResolveFrame(row, frameIndex);
                Color tint = enemy.HitFlash > 0f ? new Color(255, 255, 255, 255) : EnemyTint(enemy.Type);
                if (frame != null)
                {
                    ui.Image(frame, x, y, width, height, tint);
                }
                else
                {
                    ui.Rect(x + width * 0.15f, y + height * 0.25f, width * 0.7f, height * 0.65f, tint);
                }

                float barWidth = boss ? 58f : 34f;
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

        private void DrawProjectiles(UiBatch ui)
        {
            for (int i = 0; i < _game.Projectiles.Count; i++)
            {
                RogueProjectile projectile = _game.Projectiles[i];
                Color color = projectile.Friendly ? new Color(150, 236, 255, 255) : new Color(255, 120, 210, 255);
                float size = projectile.Radius * 2f;
                ui.Line(projectile.X, projectile.Y, projectile.X - projectile.Vx * 0.03f,
                    projectile.Y - projectile.Vy * 0.03f, 3f,
                    new Color((int) color.R, (int) color.G, (int) color.B, 130));
                ui.Rect(projectile.X - size * 0.5f, projectile.Y - size * 0.5f, size, size, color);
                ui.Outline(projectile.X - size * 0.5f - 1f, projectile.Y - size * 0.5f - 1f, size + 2f, size + 2f, 1f,
                    new Color(255, 255, 255, 220));
            }
        }

        private void DrawPlayer(UiBatch ui)
        {
            int row = (int) _game.FacingDirection;
            int frameIndex = _game.IsMoving ? (int) (_animationTime * 9f) % 4 : 0;
            Image frame = ResolveFrame(row, frameIndex);
            float width = 34f;
            float height = 64f;
            float x = _game.PlayerX - width * 0.5f;
            float y = _game.PlayerY - height * 0.56f;
            Color tint = new Color(255, 255, 255, 255);
            if (_game.Invulnerable > 0f && ((int) (_animationTime * 22f) & 1) == 0)
            {
                tint = new Color(255, 255, 255, 150);
            }

            if (frame != null)
            {
                ui.Image(frame, x, y, width, height, tint);
            }
            else
            {
                ui.Rect(x + 5f, y + 14f, width - 10f, height - 20f, new Color(120, 220, 255, 255));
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

        private void DrawHud(UiBatch ui, RogueTheme theme)
        {
            ui.Rect(0f, 0f, RogueGame.DesignWidth, 68f, new Color(8, 11, 18, 240));
            ui.Line(0f, 68f, RogueGame.DesignWidth, 68f, 2f, AccentColor(theme));

            string floorText = RogueLoc.T("hud.floor", _game.Level, RogueGame.FinalLevel) + " - " +
                               RogueLoc.T(_game.FloorNameKey);
            ui.Text(floorText, 24f, 9f, new Color(255, 226, 142, 255), 1.1f);

            DrawBar(ui, 24f, 36f, 210f, 20f, _game.MaxHealth > 0 ? (float) _game.Health / _game.MaxHealth : 0f,
                new Color(214, 64, 76, 255), new Color(58, 20, 26, 255),
                RogueLoc.T("hud.health", _game.Health, _game.MaxHealth));
            DrawBar(ui, 246f, 36f, 170f, 20f, _game.MaxEnergy > 0 ? (float) _game.Energy / _game.MaxEnergy : 0f,
                new Color(70, 152, 236, 255), new Color(22, 38, 62, 255),
                RogueLoc.T("hud.energy", _game.Energy, _game.MaxEnergy));
            DrawBar(ui, 428f, 36f, 190f, 20f, _game.NextLevelXp > 0 ? (float) _game.Experience / _game.NextLevelXp : 0f,
                new Color(238, 186, 72, 255), new Color(58, 44, 18, 255),
                RogueLoc.T("hud.xp", _game.Experience, _game.NextLevelXp));

            ui.Text(RogueLoc.T("hud.level", _game.HeroLevel) + "  " +
                    RogueLoc.T("hud.relics", _game.CollectedTreasures, _game.TotalTreasures),
                1252f, 9f, new Color(210, 228, 246, 255), 1.0f, UiTextAlign.Right);
            ui.Text(RogueLoc.T("hud.gold", _game.Gold) + "  " + RogueLoc.T("hud.score", _game.Score),
                1252f, 34f, new Color(255, 224, 140, 255), 1.0f, UiTextAlign.Right);

            DrawSidebar(ui, theme);

            ui.Text(RogueLoc.T("hud.controls"), RogueGame.DesignWidth * 0.5f, 682f,
                new Color(150, 172, 200, 255), 0.92f, UiTextAlign.Center);
        }

        private void DrawSidebar(UiBatch ui, RogueTheme theme)
        {
            float x = 1128f;
            float y = 72f;
            float width = 136f;
            float height = 576f;
            ui.Panel(x, y, width, height, new Color(8, 12, 20, 228), AccentColor(theme), 2f);

            float textX = x + 10f;
            float contentY = y + 10f;
            Color header = new Color(255, 226, 142, 255);
            Color body = new Color(214, 228, 244, 255);
            Color empty = new Color(116, 132, 154, 255);

            ui.Text(RogueLoc.T("hud.equipment"), textX, contentY, header, 0.9f);
            contentY += 18f;
            EquipmentSlot[] slots = { EquipmentSlot.Weapon, EquipmentSlot.Armor, EquipmentSlot.Trinket };
            for (int i = 0; i < slots.Length; i++)
            {
                EquipmentSlot slot = slots[i];
                RogueItem item = _game.GetEquipped(slot);
                ui.Text(RogueLoc.T(RogueItemCatalog.SlotKey(slot)), textX, contentY,
                    new Color(154, 176, 204, 255), 0.8f);
                contentY += 12f;
                ui.Text(Truncate(item != null ? item.DisplayName : RogueLoc.T("hud.slot.empty"), 22),
                    textX, contentY, item != null ? RarityColor(item.Rarity) : empty, 0.8f);
                contentY += 18f;
            }

            contentY += 4f;
            ui.Text(RogueLoc.T("hud.abilities"), textX, contentY, header, 0.9f);
            contentY += 18f;
            RogueAbilityDef[] abilities = RogueAbilityCatalog.All;
            for (int i = 0; i < abilities.Length; i++)
            {
                RogueAbilityDef def = abilities[i];
                float remaining = _game.GetAbilityCooldownRemaining(def.Kind);
                ui.Text(def.KeyHint + " " + RogueLoc.T(def.NameKey), textX, contentY, body, 0.8f);
                contentY += 12f;
                string statusText = remaining > 0f
                    ? RogueLoc.T("hud.cooldown", remaining.ToString("0.0", CultureInfo.InvariantCulture))
                    : RogueLoc.T("hud.ready");
                Color statusColor = remaining > 0f ? new Color(140, 152, 172, 255) : new Color(150, 245, 176, 255);
                ui.Text(" " + def.EnergyCost.ToString(CultureInfo.InvariantCulture) + " " +
                        RogueLoc.T("stat.energy_short") + "  " + statusText,
                    textX, contentY, statusColor, 0.8f);
                contentY += 18f;
            }

            ui.Text(RogueLoc.T("hud.potions", _game.Potions), textX, contentY, new Color(255, 170, 186, 255), 0.85f);
            contentY += 22f;

            ui.Text(RogueLoc.T("hud.objective"), textX, contentY, header, 0.9f);
            contentY += 16f;
            string objective = _game.ExitOpen ? RogueLoc.T("hud.exit_open") : RogueLoc.T("hud.exit_locked");
            string wrapped = WrapText(objective, 21);
            ui.Text(wrapped, textX, contentY, _game.ExitOpen ? new Color(255, 232, 150, 255) : body, 0.8f);
            int lines = wrapped.Split('\n').Length;
            contentY += lines * 12f + 6f;

            if (_game.IsBossAlive)
            {
                RogueEnemy boss = FindBoss();
                if (boss != null)
                {
                    ui.Text(RogueLoc.T("hud.boss") + " " + Truncate(RogueLoc.T(RogueEnemyCatalog.NameKey(boss.Type)), 14),
                        textX, contentY, new Color(255, 150, 140, 255), 0.78f);
                    contentY += 13f;
                    float ratio = boss.MaxHealth > 0 ? (float) boss.Health / boss.MaxHealth : 0f;
                    ui.Rect(textX, contentY, 112f, 8f, new Color(44, 18, 22, 255));
                    ui.Rect(textX, contentY, 112f * Math.Max(0f, Math.Min(1f, ratio)), 8f, new Color(255, 168, 84, 255));
                    ui.Outline(textX, contentY, 112f, 8f, 1f, new Color(255, 224, 190, 150));
                }
            }

            DrawMinimap(ui, theme, x + (width - RogueGame.GridWidth * 4f) * 0.5f, y + height - 64f);
        }

        private void DrawMinimap(UiBatch ui, RogueTheme theme, float mapX, float mapY)
        {
            const float cell = 4f;
            float mapWidth = RogueGame.GridWidth * cell;
            float mapHeight = RogueGame.GridHeight * cell;
            ui.Rect(mapX, mapY, mapWidth, mapHeight, new Color(6, 8, 14, 240));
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

            float width = Math.Min(960f, Math.Max(360f, text.Length * 7.2f + 40f));
            float x = RogueGame.DesignWidth * 0.5f - width * 0.5f;
            ui.Panel(x, 78f, width, 36f, new Color(12, 16, 26, 225), new Color(255, 224, 140, 170), 1.5f);
            ui.Text(text, RogueGame.DesignWidth * 0.5f, 89f, new Color(255, 238, 188, 255), 1.05f, UiTextAlign.Center);
        }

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

        private void DrawMenuScreen(UiBatch ui)
        {
            ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight, new Color(4, 6, 12, 205));
            if (_icon != null)
            {
                ui.Image(_icon, 576f, 54f, 128f, 128f);
            }

            ui.Text(RogueLoc.T("game.title"), MenuCenterX, 18f, new Color(255, 222, 136, 255), 4f, UiTextAlign.Center);
            DrawWrappedCentered(ui, RogueLoc.T("game.subtitle"), MenuCenterX, 196f, 72, 1.05f,
                new Color(200, 218, 236, 255), 16f);
            _game.MainMenu.Draw(ui, MenuCenterX, MainMenuTopY, RogueLoc.T("menu.title_main"));
            ui.Text(RogueLoc.T("menu.language_hint"), MenuCenterX, 668f, new Color(150, 176, 206, 255), 1.0f,
                UiTextAlign.Center);
        }

        private void DrawHelpScreen(UiBatch ui)
        {
            ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight, new Color(0, 0, 0, 185));
            ui.Panel(180f, 70f, 920f, 580f, new Color(10, 14, 24, 245), new Color(255, 222, 136, 220), 2f);
            ui.Text(RogueLoc.T("help.title"), MenuCenterX, 92f, new Color(255, 226, 142, 255), 2.2f, UiTextAlign.Center);
            float y = 148f;
            for (int i = 1; i <= 8; i++)
            {
                string line = WrapText(RogueLoc.T("help." + i), 108);
                ui.Text(line, 220f, y, new Color(214, 228, 244, 255), 1.0f);
                y += line.Split('\n').Length * 16f + 9f;
            }

            ui.Text(RogueLoc.T("help.close"), MenuCenterX, 606f, new Color(255, 232, 170, 255), 1.0f, UiTextAlign.Center);
        }

        private void DrawPauseScreen(UiBatch ui)
        {
            ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight, new Color(0, 0, 0, 165));
            _game.PauseMenu.Draw(ui, MenuCenterX, PauseMenuTopY, RogueLoc.T("menu.title_paused"));
            ui.Text(RogueLoc.T("game.run_stats", _game.HeroLevel, _game.Kills, _game.Gold), MenuCenterX, 620f,
                new Color(210, 226, 244, 255), 1.0f, UiTextAlign.Center);
        }

        private void DrawInventoryScreen(UiBatch ui)
        {
            ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight, new Color(0, 0, 0, 170));
            _game.InventoryMenu.Draw(ui, InventoryMenuCenterX, InventoryMenuTopY, RogueLoc.T("menu.title_inventory"),
                null, InventoryMenuWidth, InventoryItemHeight, InventorySpacing, InventoryTitleHeight);

            float detailX = 868f;
            float detailY = 120f;
            float detailWidth = 348f;
            float detailHeight = 552f;
            ui.Panel(detailX, detailY, detailWidth, detailHeight, new Color(10, 14, 24, 242),
                new Color(130, 160, 196, 180), 2f);

            int selected = _game.InventoryMenu.SelectedIndex;
            RogueInventoryEntry entry = selected >= 0 && selected < _game.InventoryEntries.Count
                ? _game.InventoryEntries[selected]
                : null;
            RogueItem item = entry?.Item;
            float x = detailX + 18f;
            float y = detailY + 18f;
            if (item == null)
            {
                ui.Text(RogueLoc.T("inventory.empty_slot"), x, y, new Color(150, 168, 192, 255), 1.1f);
            }
            else
            {
                string name = WrapText(item.DisplayName, 30);
                ui.Text(name, x, y, RarityColor(item.Rarity), 1.1f);
                y += name.Split('\n').Length * 17f + 4f;
                ui.Text(RogueLoc.T(item.RarityKey) + " - " + RogueLoc.T(item.SlotKey), x, y,
                    new Color(166, 188, 214, 255), 1.0f);
                y += 22f;
                string stats = WrapText(item.StatsText, 32);
                ui.Text(stats, x, y, new Color(236, 242, 250, 255), 1.0f);
                y += stats.Split('\n').Length * 16f + 8f;
                ui.Text(RogueLoc.T("hud.gold", item.Value), x, y, new Color(255, 224, 140, 255), 0.95f);
                y += 24f;
                ui.Line(x, y, detailX + detailWidth - 18f, y, 1f, new Color(110, 136, 168, 130));
                y += 12f;
                ui.Text(RogueLoc.T("inventory.current_equipped"), x, y, new Color(255, 226, 142, 255), 0.9f);
                y += 18f;
                RogueItem current = _game.GetEquipped(item.Slot);
                ui.Text(current != null ? WrapText(current.DisplayName, 30) : RogueLoc.T("inventory.no_equipped"),
                    x, y, current != null ? RarityColor(current.Rarity) : new Color(140, 156, 178, 255), 0.9f);
                y += 48f;
            }

            ui.Line(x, y, detailX + detailWidth - 18f, y, 1f, new Color(110, 136, 168, 130));
            y += 12f;
            ui.Text(RogueLoc.T("inventory.current_stats"), x, y, new Color(255, 226, 142, 255), 0.9f);
            y += 20f;
            string[] statLines =
            {
                RogueLoc.T("stat.attack_long") + ": " + _game.AttackPower,
                RogueLoc.T("stat.defense_long") + ": " + _game.Defense,
                RogueLoc.T("stat.health_long") + ": " + _game.MaxHealth,
                RogueLoc.T("stat.energy_long") + ": " + _game.MaxEnergy,
                RogueLoc.T("stat.crit_long") + ": " + _game.CritChance + "%",
                RogueLoc.T("stat.speed_long") + ": " + _game.MoveSpeed.ToString("0", CultureInfo.InvariantCulture),
                RogueLoc.T("stat.lifesteal_long") + ": " + _game.LifestealPercent + "%",
                RogueLoc.T("stat.ability_long") + ": " + _game.AbilityPowerPercent + "%",
                RogueLoc.T("stat.cooldown_long") + ": " + _game.CooldownReductionPercent + "%",
                RogueLoc.T("stat.gold_long") + ": " + _game.GoldBonusPercent + "%",
                RogueLoc.T("stat.potion_long") + ": " + _game.PotionPower
            };
            for (int i = 0; i < statLines.Length; i++)
            {
                ui.Text(statLines[i], x, y, new Color(214, 228, 244, 255), 0.9f);
                y += 17f;
            }

            ui.Text(RogueLoc.T("inventory.hint"), MenuCenterX, 684f, new Color(150, 176, 206, 255), 0.95f,
                UiTextAlign.Center);
        }

        private void DrawLevelUpScreen(UiBatch ui)
        {
            ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight, new Color(4, 8, 16, 190));
            ui.Text(RogueLoc.T("levelup.title"), MenuCenterX, 64f, new Color(255, 226, 142, 255), 2.0f,
                UiTextAlign.Center);
            for (int i = 0; i < _game.PendingUpgradeChoices.Count && i < 3; i++)
            {
                if (!TryGetLevelUpCardRect(i, out UiRect card))
                {
                    continue;
                }

                bool selected = i == _game.LevelUpSelection;
                RogueUpgradeDef upgrade = _game.PendingUpgradeChoices[i];
                ui.Panel(card.X, card.Y, card.Width, card.Height,
                    selected ? new Color(32, 44, 66, 248) : new Color(14, 20, 32, 240),
                    selected ? new Color(255, 222, 136, 255) : new Color(92, 116, 148, 220),
                    selected ? 3f : 2f);
                ui.Text((i + 1).ToString(CultureInfo.InvariantCulture), card.X + card.Width * 0.5f, card.Y + 18f,
                    selected ? new Color(255, 226, 142, 255) : new Color(158, 180, 206, 255), 2.2f, UiTextAlign.Center);
                DrawWrappedCentered(ui, upgrade.DisplayName, card.X + card.Width * 0.5f, card.Y + 92f, 27, 1.5f,
                    new Color(255, 244, 214, 255), 22f);
                DrawWrappedCentered(ui, upgrade.Description, card.X + card.Width * 0.5f, card.Y + 204f, 38, 1.0f,
                    new Color(204, 220, 240, 255), 17f);
            }

            ui.Text(RogueLoc.T("levelup.hint"), MenuCenterX, 612f, new Color(190, 208, 232, 255), 1.0f,
                UiTextAlign.Center);
        }

        private void DrawResultScreen(UiBatch ui, bool victory)
        {
            Color dim = victory ? new Color(4, 20, 14, 178) : new Color(8, 4, 8, 184);
            ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight, dim);
            Color titleColor = victory ? new Color(255, 226, 142, 255) : new Color(255, 150, 150, 255);
            ui.Text(RogueLoc.T(victory ? "menu.title_victory" : "menu.title_game_over"), MenuCenterX, 96f,
                titleColor, 3.0f, UiTextAlign.Center);
            ui.Text(RogueLoc.T("game.score_line", _game.Score, _game.BestScore, _game.Level), MenuCenterX, 180f,
                new Color(255, 232, 170, 255), 1.2f, UiTextAlign.Center);
            ui.Text(RogueLoc.T("game.run_stats", _game.HeroLevel, _game.Kills, _game.Gold), MenuCenterX, 212f,
                new Color(206, 222, 242, 255), 1.0f, UiTextAlign.Center);
            if (victory)
            {
                _game.VictoryMenu.Draw(ui, MenuCenterX, ResultMenuTopY, RogueLoc.T("menu.title_actions"));
            }
            else
            {
                _game.GameOverMenu.Draw(ui, MenuCenterX, ResultMenuTopY, RogueLoc.T("menu.title_actions"));
            }
        }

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

        private static void DrawBar(UiBatch ui, float x, float y, float width, float height, float ratio,
            Color fill, Color background, string label)
        {
            float clamped = Math.Max(0f, Math.Min(1f, ratio));
            ui.Rect(x, y, width, height, background);
            ui.Rect(x, y, width * clamped, height, fill);
            ui.Outline(x, y, width, height, 1f, new Color(220, 230, 244, 150));
            ui.Text(label, x + width * 0.5f, y + 4f, new Color(255, 255, 255, 255), 0.8f, UiTextAlign.Center);
        }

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

        private static Color EnemyTint(RogueEnemyKind kind)
        {
            switch (kind)
            {
                case RogueEnemyKind.Skeleton:
                    return new Color(230, 238, 255, 255);
                case RogueEnemyKind.Cultist:
                    return new Color(220, 160, 255, 255);
                case RogueEnemyKind.Brute:
                    return new Color(255, 166, 138, 255);
                case RogueEnemyKind.Boss:
                    return new Color(255, 212, 126, 255);
                default:
                    return new Color(150, 255, 172, 255);
            }
        }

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

        private static void DrawWrappedCentered(UiBatch ui, string text, float centerX, float y, int maxChars,
            float scale, Color color, float lineStep)
        {
            string wrapped = WrapText(text, maxChars);
            ui.Text(wrapped, centerX, y, color, scale, UiTextAlign.Center);
        }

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
