// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:InefableDirector.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.Inefable
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Inefable dungeon wave sample.
    /// </summary>
    public sealed class InefableDirector : ImmediateModeGame
    {
        /// <summary>
        /// The inefable game
        /// </summary>
        private readonly InefableGame _game = new InefableGame();
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The menu background
        /// </summary>
        private Image _menuBackground;
        /// <summary>
        /// The floor
        /// </summary>
        private Image _floor;
        /// <summary>
        /// The wall left
        /// </summary>
        private Image _wallLeft;
        /// <summary>
        /// The wall right
        /// </summary>
        private Image _wallRight;
        /// <summary>
        /// The player
        /// </summary>
        private Image _player;
        /// <summary>
        /// The enemy frames
        /// </summary>
        private Image[] _enemyFrames;
        /// <summary>
        /// The coin image
        /// </summary>
        private Image _coin;
        /// <summary>
        /// The heart image
        /// </summary>
        private Image _heart;
        /// <summary>
        /// The power image
        /// </summary>
        private Image _power;
        /// <summary>
        /// The projectile image
        /// </summary>
        private Image _projectile;
        /// <summary>
        /// The enemy projectile image
        /// </summary>
        private Image _enemyProjectile;
        /// <summary>
        /// The column image
        /// </summary>
        private Image _column;
        /// <summary>
        /// The icon
        /// </summary>
        private Image _icon;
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
        /// Whether the fire key is held for automatic shooting.
        /// </summary>
        private bool _fireHeld;
        /// <summary>
        /// The animation time
        /// </summary>
        private float _animationTime;
        /// <summary>
        /// Remaining wave banner time.
        /// </summary>
        private float _bannerTime;
        /// <summary>
        /// Wave banner text.
        /// </summary>
        private string _bannerText = string.Empty;
        /// <summary>
        /// Remaining damage flash time.
        /// </summary>
        private float _damageFlash;
        /// <summary>Remaining white impact flash.</summary>
        private float _impactFlash;
        /// <summary>Remaining golden event flash.</summary>
        private float _eventFlash;
        /// <summary>Ambient and gameplay particles.</summary>
        private readonly List<InefableParticle> _particles = new List<InefableParticle>();
        /// <summary>Floating score popup timer.</summary>
        private float _popupTime;
        /// <summary>Floating score popup text.</summary>
        private string _popupText = string.Empty;
        /// <summary>Deterministic visual random state.</summary>
        private uint _visualRandom = 0x1EEFAF00u;
        /// <summary>Previous screen for one-shot transitions.</summary>
        private InefableScreen _lastScreen = InefableScreen.Menu;

        private sealed class InefableParticle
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
            public bool Ambient { get; set; }
        }

        /// <summary>Gets the pure game simulation.</summary>
        public InefableGame Game => _game;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static InefableDirector()
        {
            SampleLocalization.Initialize(typeof(InefableDirector).Assembly);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Loads dungeon assets and starts the soundtrack.</summary>
        protected override void OnGameStart()
        {
            _menuBackground = TryLoadImage("Sprites/UI/Background/Draw001.bmp");
            _floor = TryLoadImage("Sprites/Dungeons/Landlord/Board/Floor/Floor.bmp");
            _wallLeft = TryLoadImage("Sprites/Dungeons/Landlord/Board/WallLeft/WallL.bmp");
            _wallRight = TryLoadImage("Sprites/Dungeons/Landlord/Board/WallRight/WallR.bmp");
            _player = TryLoadImage("Sprites/Players/Allard/Allard.bmp");
            _enemyFrames = new[]
            {
                TryLoadImage("Sprites/Enemys/Blob/Idle/IdleRight.bmp"),
                TryLoadImage("Sprites/Enemys/Skeleton/Idle/IdleRight.bmp"),
                TryLoadImage("Sprites/Enemys/Witch/Idle/IdleRight.bmp")
            };
            _coin = TryLoadImage("Sprites/Items/Coin-001/Coin-001.bmp");
            _heart = TryLoadImage("Sprites/Items/Heart-001/Heart-001.bmp");
            _power = TryLoadImage("Sprites/Items/Potion-004/Potion-004.bmp");
            _projectile = TryLoadImage("Sprites/Projectiles/RedBall.bmp");
            _enemyProjectile = TryLoadImage("Sprites/Enemys/Bullets/Laser-001.bmp");
            _column = TryLoadImage("Sprites/Dungeons/AtlanTys/Decoration/Column-001.bmp");
            _icon = TryLoadImage("Icon/app.bmp");
            _music = CreateAudioSource("Sounds/Effect/Extra/RetroUseItem.wav", true, 35f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates simulation, events and pointer menus.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _animationTime += deltaTime;
            if (_bannerTime > 0f)
            {
                _bannerTime -= deltaTime;
            }

            if (_damageFlash > 0f)
            {
                _damageFlash -= deltaTime;
            }

            HandlePointer();
            UpdateAmbientParticles(deltaTime);
            float moveX = (_right ? 1f : 0f) - (_left ? 1f : 0f);
            float moveY = (_down ? 1f : 0f) - (_up ? 1f : 0f);
            if (_game.Screen == InefableScreen.Playing && _fireHeld && _game.TryShoot())
            {
                PlayEvent(InefableEvent.Shoot);
            }

            InefableEvent before = _game.LastEvent;
            _game.Update(deltaTime, moveX, moveY);
            if (_game.LastEvent != InefableEvent.None && _game.LastEvent != before)
            {
                HandleEvent(_game.LastEvent);
            }

            if (_game.Screen == InefableScreen.Playing && _lastScreen != InefableScreen.Playing)
            {
                _particles.Clear();
                _impactFlash = 0f;
                _eventFlash = 0f;
                _damageFlash = 0f;
                _popupTime = 0f;
            }

            if (_game.Screen == InefableScreen.GameOver && _lastScreen != InefableScreen.GameOver)
            {
                PlaySound("Sounds/Effect/Extra/GameOver.wav", 68f);
                SpawnRing(_game.PlayerX, _game.PlayerY, 170f, 0.6f, new Color(255, 86, 98, 255));
            }

            _lastScreen = _game.Screen;
            UpdateParticles(deltaTime);
            if (_impactFlash > 0f)
            {
                _impactFlash = Math.Max(0f, _impactFlash - deltaTime);
            }

            if (_eventFlash > 0f)
            {
                _eventFlash = Math.Max(0f, _eventFlash - deltaTime);
            }

            if (_popupTime > 0f)
            {
                _popupTime = Math.Max(0f, _popupTime - deltaTime);
            }
        }

        /// <summary>Handles keyboard input for menus and dungeon controls.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {

            if (key == ConsoleKey.F8)
            {
                SampleLocalization.Toggle();
                return;
            }
            UpdateMovement(key, true);
            switch (_game.Screen)
            {
                case InefableScreen.Menu:
                    Navigate(key, _game.MainMenu);
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivateMainMenu();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case InefableScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _fireHeld = false;
                        _game.Pause();
                    }
                    else if (key == ConsoleKey.Spacebar)
                    {
                        _fireHeld = true;
                        if (_game.TryShoot())
                        {
                            PlayEvent(InefableEvent.Shoot);
                        }
                    }
                    else if (key == ConsoleKey.X)
                    {
                        if (_game.TryDash())
                        {
                            HandleEvent(InefableEvent.Dash);
                        }
                    }

                    break;
                case InefableScreen.Paused:
                    Navigate(key, _game.PauseMenu);
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivatePauseMenu();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case InefableScreen.GameOver:
                    Navigate(key, _game.GameOverMenu);
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivateGameOverMenu();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
                case InefableScreen.Victory:
                    Navigate(key, _game.VictoryMenu);
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivateVictoryMenu();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
            }
        }

        /// <summary>Keeps movement flags synchronized and supports hold-to-fire.</summary>
        /// <param name="key">Held key.</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            UpdateMovement(key, true);
            if (key == ConsoleKey.Spacebar && _game.Screen == InefableScreen.Playing)
            {
                _fireHeld = true;
                if (_game.TryShoot())
                {
                    PlayEvent(InefableEvent.Shoot);
                }
            }
        }

        /// <summary>Clears movement and firing flags on release.</summary>
        /// <param name="key">Released key.</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            UpdateMovement(key, false);
            if (key == ConsoleKey.Spacebar)
            {
                _fireHeld = false;
            }
        }

        /// <summary>Stops music on exit.</summary>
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
        /// Navigates the key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="menu">The menu</param>
        private static void Navigate(ConsoleKey key, UiMenu menu)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                menu.MoveSelection(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                menu.MoveSelection(1);
            }
        }

        /// <summary>
        /// Activates the main menu
        /// </summary>
        private void ActivateMainMenu()
        {
            string item = _game.MainMenu.SelectedItem;
            if (item == "Enter Dungeon")
            {
                _fireHeld = false;
                _game.StartGame();
                SetBanner("WAVE 1");
                PlaySound("Sounds/Effect/MainMenu/Accept.wav", 60f);
            }
            else if (item == "Quit")
            {
                Context?.Exit();
            }
        }

        /// <summary>
        /// Activates the pause menu
        /// </summary>
        private void ActivatePauseMenu()
        {
            string item = _game.PauseMenu.SelectedItem;
            if (item == "Resume")
            {
                _game.Resume();
                PlaySound("Sounds/Effect/PauseMenu/Accept.wav", 60f);
            }
            else if (item == "Restart")
            {
                _fireHeld = false;
                _game.StartGame();
                SetBanner("WAVE 1");
            }
            else if (item == "Main Menu")
            {
                _fireHeld = false;
                _game.ReturnToMenu();
                PlaySound("Sounds/Effect/PauseMenu/Cancel.wav", 55f);
            }
        }

        /// <summary>
        /// Activates the game over menu
        /// </summary>
        private void ActivateGameOverMenu()
        {
            string item = _game.GameOverMenu.SelectedItem;
            if (item == "Try Again")
            {
                _fireHeld = false;
                _game.StartGame();
                SetBanner("WAVE 1");
            }
            else if (item == "Main Menu")
            {
                _fireHeld = false;
                _game.ReturnToMenu();
            }
        }

        /// <summary>
        /// Activates the victory menu
        /// </summary>
        private void ActivateVictoryMenu()
        {
            string item = _game.VictoryMenu.SelectedItem;
            if (item == "Delve Again")
            {
                _fireHeld = false;
                _game.StartGame();
                SetBanner("WAVE 1");
            }
            else if (item == "Main Menu")
            {
                _fireHeld = false;
                _game.ReturnToMenu();
            }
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
            if (_game.Screen == InefableScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, 470f, ActivateMainMenu);
            }
            else if (_game.Screen == InefableScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, 320f, ActivatePauseMenu);
            }
            else if (_game.Screen == InefableScreen.GameOver)
            {
                TryPointer(_game.GameOverMenu, point, 360f, ActivateGameOverMenu);
            }
            else if (_game.Screen == InefableScreen.Victory)
            {
                TryPointer(_game.VictoryMenu, point, 360f, ActivateVictoryMenu);
            }
        }

        /// <summary>
        /// Tries the pointer using the specified menu
        /// </summary>
        /// <param name="menu">The menu</param>
        /// <param name="point">The point</param>
        /// <param name="topY">The top</param>
        /// <param name="activate">The activate</param>
        private static void TryPointer(UiMenu menu, Vector2F point, float topY, Action activate)
        {
            int hit = menu.HitTest(point.X, point.Y, 640f, topY);
            if (hit >= 0)
            {
                menu.Select(hit);
                activate();
            }
        }

        /// <summary>Sets the temporary wave banner.</summary>
        private void SetBanner(string text)
        {
            _bannerText = text ?? string.Empty;
            _bannerTime = 1.8f;
        }

        /// <summary>Applies visual feedback and audio for one gameplay event.</summary>
        private void HandleEvent(InefableEvent gameEvent)
        {
            if (gameEvent == InefableEvent.Wave)
            {
                SetBanner("WAVE " + _game.Wave);
                _eventFlash = 0.3f;
                SpawnRing(InofableCenterX, InofableCenterY, 360f, 0.65f, new Color(255, 210, 118, 255));
                SpawnBurst(InofableCenterX, InofableCenterY, 16, new Color(255, 214, 122, 255), 1.1f);
            }
            else if (gameEvent == InefableEvent.Boss)
            {
                SetBanner("WARDEN OF THE DEEP");
                _eventFlash = 0.45f;
                SpawnRing(InofableCenterX, InofableCenterY, 520f, 0.8f, new Color(255, 96, 112, 255));
                SpawnBurst(InofableCenterX, InofableCenterY, 26, new Color(255, 104, 116, 255), 1.5f);
            }
            else if (gameEvent == InefableEvent.Damage)
            {
                _damageFlash = 0.28f;
                SpawnBurst(_game.LastEventX, _game.LastEventY, 12, new Color(255, 84, 96, 255), 1.15f);
            }
            else if (gameEvent == InefableEvent.Victory)
            {
                SetBanner("DUNGEON CLEARED");
                _eventFlash = 0.55f;
                SpawnRing(InofableCenterX, InofableCenterY, 560f, 0.9f, new Color(255, 222, 118, 255));
                SpawnBurst(InofableCenterX, InofableCenterY, 32, new Color(255, 222, 118, 255), 1.6f);
            }
            else if (gameEvent == InefableEvent.Hit)
            {
                _impactFlash = _game.LastEventKill ? 0.28f : 0.16f;
                if (_game.LastEventKill)
                {
                    PlaySound("Sounds/Effect/Extra/EnemyDeath.wav", 42f);
                    SpawnBurst(_game.LastEventX, _game.LastEventY, 16,
                        _game.LastEventX < InofableCenterX ? new Color(180, 240, 168, 255) : new Color(255, 174, 108, 255), 1.25f);
                    SpawnRing(_game.LastEventX, _game.LastEventY, 72f, 0.34f, new Color(255, 230, 166, 255));
                }
                else
                {
                    SpawnBurst(_game.LastEventX, _game.LastEventY, 7, new Color(255, 226, 152, 255), 0.82f);
                }
            }
            else if (gameEvent == InefableEvent.Pickup)
            {
                _popupText = "+10";
                _popupTime = 0.65f;
                SpawnBurst(_game.LastEventX, _game.LastEventY, 10, new Color(255, 216, 96, 255), 0.95f);
                SpawnRing(_game.LastEventX, _game.LastEventY, 52f, 0.28f, new Color(255, 228, 132, 255));
            }
            else if (gameEvent == InefableEvent.Powerup)
            {
                _popupText = "OVERCHARGE";
                _popupTime = 0.9f;
                _eventFlash = 0.28f;
                SpawnBurst(_game.LastEventX, _game.LastEventY, 16, new Color(132, 238, 255, 255), 1.15f);
                SpawnRing(_game.LastEventX, _game.LastEventY, 92f, 0.4f, new Color(132, 238, 255, 255));
            }
            else if (gameEvent == InefableEvent.Dash)
            {
                SpawnBurst(_game.LastEventX, _game.LastEventY, 10, new Color(128, 226, 255, 255), 1f);
            }
            else if (gameEvent == InefableEvent.Shoot)
            {
                SpawnMuzzle();
            }
            else if (gameEvent == InefableEvent.EnemyShot)
            {
                SpawnBurst(_game.LastEventX, _game.LastEventY, 5, new Color(236, 122, 236, 255), 0.65f);
            }

            PlayEvent(gameEvent);
        }

        private const float InofableCenterX = InefableGame.DesignWidth * 0.5f;
        private const float InofableCenterY = InefableGame.DesignHeight * 0.5f;

        /// <summary>
        /// Plays the event using the specified game event
        /// </summary>
        /// <param name="gameEvent">The game event</param>
        private void PlayEvent(InefableEvent gameEvent)
        {
            if (gameEvent == InefableEvent.Shoot)
            {
                PlaySound("Sounds/Effect/Extra/RetroUseItem.wav", 22f);
            }
            else if (gameEvent == InefableEvent.Hit)
            {
                PlaySound("Sounds/Effect/Extra/HitEnemy.mp3", 32f);
            }
            else if (gameEvent == InefableEvent.Pickup)
            {
                PlaySound("Sounds/Effect/Extra/TakeCoin.wav", 55f);
            }
            else if (gameEvent == InefableEvent.Powerup)
            {
                PlaySound("Sounds/Effect/Extra/ItemPickup.wav", 62f);
            }
            else if (gameEvent == InefableEvent.Damage)
            {
                PlaySound("Sounds/Effect/Extra/TimeBomb.wav", 65f);
            }
            else if (gameEvent == InefableEvent.Dash)
            {
                PlaySound("Sounds/Effect/Extra/Dash.wav", 52f);
            }
            else if (gameEvent == InefableEvent.EnemyShot)
            {
                PlaySound("Sounds/Effect/Extra/SpendCoin.wav", 24f);
            }
            else if (gameEvent == InefableEvent.Wave)
            {
                PlaySound("Sounds/Effect/Extra/WaveStart.wav", 52f);
            }
            else if (gameEvent == InefableEvent.Boss)
            {
                PlaySound("Sounds/Effect/Extra/BossRoar.wav", 66f);
            }
            else if (gameEvent == InefableEvent.Victory)
            {
                PlaySound("Sounds/Effect/MainMenu/Accept.wav", 58f);
                PlaySound("Sounds/Effect/Extra/WaveStart.wav", 42f);
            }
        }

        private void SpawnMuzzle()
        {
            float angle = (float) Math.Atan2(_game.FacingY, _game.FacingX);
            for (int i = 0; i < 5; i++)
            {
                float spread = angle + (NextVisual() - 0.5f) * 0.7f;
                float speed = 70f + NextVisual() * 90f;
                _particles.Add(new InefableParticle
                {
                    X = _game.LastEventX,
                    Y = _game.LastEventY,
                    Vx = (float) Math.Cos(spread) * speed,
                    Vy = (float) Math.Sin(spread) * speed,
                    Size = 5f + NextVisual() * 5f,
                    Duration = 0.16f + NextVisual() * 0.12f,
                    Color = _game.IsPowerActive ? new Color(130, 238, 255, 255) : new Color(255, 226, 152, 255)
                });
            }
        }

        private void SpawnBurst(float x, float y, int count, Color color, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = NextVisual() * (float) Math.PI * 2f;
                float speed = (55f + NextVisual() * 150f) * scale;
                _particles.Add(new InefableParticle
                {
                    X = x + (NextVisual() - 0.5f) * 18f,
                    Y = y + (NextVisual() - 0.5f) * 18f,
                    Vx = (float) Math.Cos(angle) * speed,
                    Vy = (float) Math.Sin(angle) * speed,
                    Size = 5f + NextVisual() * 7f,
                    Duration = 0.26f + NextVisual() * 0.3f,
                    Rotation = NextVisual() * 360f,
                    RotationSpeed = -260f + NextVisual() * 520f,
                    Color = color
                });
            }
        }

        private void SpawnRing(float x, float y, float size, float duration, Color color)
        {
            _particles.Add(new InefableParticle
            {
                X = x,
                Y = y,
                Size = size,
                Duration = duration,
                Color = color,
                Ring = true
            });
        }

        private void UpdateAmbientParticles(float deltaTime)
        {
            if (_game.Screen != InefableScreen.Playing)
            {
                return;
            }

            if (_particles.Count > 140)
            {
                return;
            }

            if (NextVisual() < deltaTime * 8f)
            {
                _particles.Add(new InefableParticle
                {
                    X = InefableGame.ArenaLeft + NextVisual() * (InefableGame.ArenaRight - InefableGame.ArenaLeft),
                    Y = InefableGame.ArenaTop + NextVisual() * (InefableGame.ArenaBottom - InefableGame.ArenaTop),
                    Vx = 8f + NextVisual() * 18f,
                    Vy = -10f - NextVisual() * 16f,
                    Size = 2f + NextVisual() * 3f,
                    Duration = 1.8f + NextVisual() * 2.2f,
                    Color = new Color(140, 170, 220, 180),
                    Ambient = true
                });
            }
        }

        private void UpdateParticles(float deltaTime)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                InefableParticle particle = _particles[i];
                particle.Age += deltaTime;
                particle.X += particle.Vx * deltaTime;
                particle.Y += particle.Vy * deltaTime;
                particle.Vx *= Math.Max(0f, 1f - deltaTime * 1.8f);
                particle.Vy *= Math.Max(0f, 1f - deltaTime * 1.8f);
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
                InefableParticle particle = _particles[i];
                float t = Math.Max(0f, Math.Min(1f, particle.Age / Math.Max(0.001f, particle.Duration)));
                byte alpha = (byte) Math.Max(0, Math.Min(255, (int) (particle.Color.A * (1f - t) * (1f - (particle.Ambient ? 0f : t)))));
                if (alpha == 0)
                {
                    continue;
                }

                if (particle.Ring)
                {
                    float radius = particle.Size * (0.18f + 0.82f * t);
                    DrawRing(ui, particle.X, particle.Y, radius,
                        new Color(particle.Color.R, particle.Color.G, particle.Color.B, (int) (alpha * 0.82f)), 3f);
                    continue;
                }

                float size = particle.Size * (1f - t * 0.45f);
                Color color = new Color(particle.Color.R, particle.Color.G, particle.Color.B, (int) alpha);
                if (particle.Ambient)
                {
                    ui.Rect(particle.X - size * 0.5f, particle.Y - size * 0.5f, size, size, color);
                }
                else
                {
                    ui.Rect(particle.X - size * 0.5f, particle.Y - size * 0.5f, size, size, color);
                }
            }
        }

        private static void DrawRing(UiBatch ui, float centerX, float centerY, float radius, Color color, float thickness)
        {
            const int segments = 30;
            float previousX = centerX + radius;
            float previousY = centerY;
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * (float) Math.PI * 2f / segments;
                float x = centerX + (float) Math.Cos(angle) * radius;
                float y = centerY + (float) Math.Sin(angle) * radius;
                ui.Line(previousX, previousY, x, y, thickness, color);
                previousX = x;
                previousY = y;
            }
        }

        private float NextVisual()
        {
            _visualRandom = _visualRandom * 1664525u + 1013904223u;
            return (_visualRandom >> 8 & 0x00FFFFFFu) / 16777216f;
        }

        /// <summary>Draws the arena, actors, HUD and menus.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(8, 10, 16, 255));
            DrawArena(ui);
            DrawPickups(ui);
            DrawShots(ui);
            DrawEnemyShots(ui);
            DrawEnemies(ui);
            DrawPlayer(ui);
            DrawParticles(ui);
            DrawHud(ui);

            if (_game.Screen == InefableScreen.Playing && _game.Health <= 2)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_animationTime * 6.5f);
                int borderAlpha = _game.Health <= 1 ? (int) (55 + 45 * pulse) : (int) (22 + 24 * pulse);
                ui.Rect(0f, 0f, InefableGame.DesignWidth, 12f, new Color(220, 30, 44, borderAlpha));
                ui.Rect(0f, InefableGame.DesignHeight - 12f, InefableGame.DesignWidth, 12f,
                    new Color(220, 30, 44, borderAlpha));
                ui.Rect(0f, 0f, 12f, InefableGame.DesignHeight, new Color(220, 30, 44, borderAlpha));
                ui.Rect(InefableGame.DesignWidth - 12f, 0f, 12f, InefableGame.DesignHeight,
                    new Color(220, 30, 44, borderAlpha));
            }

            if (_impactFlash > 0f)
            {
                ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight,
                    new Color(255, 236, 184, (int) Math.Min(60f, _impactFlash * 225f)));
            }

            if (_eventFlash > 0f)
            {
                ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight,
                    new Color(255, 220, 130, (int) Math.Min(48f, _eventFlash * 150f)));
            }

            if (_popupTime > 0f && !string.IsNullOrEmpty(_popupText))
            {
                float alpha = Math.Min(1f, _popupTime * 2.4f);
                ui.Text(_popupText, _game.PlayerX, _game.PlayerY - 72f - (0.9f - _popupTime) * 34f,
                    new Color(255, 236, 146, (int) (255 * alpha)), 1.15f, UiTextAlign.Center);
            }

            if (_damageFlash > 0f)
            {
                int alpha = (int) Math.Min(110f, _damageFlash * 460f);
                ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(200, 24, 40, alpha));
            }

            if (_bannerTime > 0f && !string.IsNullOrEmpty(_bannerText))
            {
                float alpha = Math.Min(1f, _bannerTime * 1.4f);
                ui.Panel(370f, 112f, 540f, 64f, new Color(10, 14, 24, (int) (185 * alpha)),
                    new Color(255, 206, 120, (int) (220 * alpha)), 2f);
                ui.Text(_bannerText, 640f, 130f, new Color(255, 232, 168, (int) (255 * alpha)), 1.8f,
                    UiTextAlign.Center);
            }

            if (_game.Screen == InefableScreen.Menu)
            {
                DrawMenuOverlay(ui, "INEFABLE", "Clear five waves. Survive the Warden.", _game.MainMenu, 470f);
            }
            else if (_game.Screen == InefableScreen.Paused)
            {
                ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(0, 0, 0, 160));
                _game.PauseMenu.Draw(ui, 640f, 320f, "PAUSED");
                DrawRunStats(ui, 570f);
            }
            else if (_game.Screen == InefableScreen.GameOver)
            {
                ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(0, 0, 0, 175));
                _game.GameOverMenu.Draw(ui, 640f, 360f, "GAME OVER");
                DrawRunStats(ui, 570f);
            }
            else if (_game.Screen == InefableScreen.Victory)
            {
                ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(0, 0, 0, 155));
                _game.VictoryMenu.Draw(ui, 640f, 360f, "DUNGEON CLEARED");
                DrawRunStats(ui, 570f);
            }
        }

        /// <summary>Draws the main menu overlay and controls hint.</summary>
        private void DrawMenuOverlay(UiBatch ui, string title, string subtitle, UiMenu menu, float menuTop)
        {
            if (_menuBackground != null)
            {
                ui.BackgroundImage(_menuBackground, 0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight,
                    new Color(110, 110, 130, 255));
            }
            else
            {
                ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(8, 10, 20, 230));
            }

            ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(0, 0, 0, 120));
            if (_icon != null)
            {
                ui.Image(_icon, 576f, 36f, 128f, 128f);
            }

            ui.Text(title, 640f, 166f, new Color(255, 222, 146, 255), 4f, UiTextAlign.Center);
            ui.Text(subtitle, 640f, 382f, new Color(220, 226, 240, 255), 1.35f, UiTextAlign.Center);
            ui.Text("WASD / ARROWS MOVE  •  HOLD SPACE SHOOT  •  X DASH", 640f, 414f,
                new Color(165, 205, 255, 255), 1.08f, UiTextAlign.Center);
            ui.Text("Blobs chase, Skeletons weave, Witches shoot. Grab potions for triple shot.",
                640f, 438f, new Color(158, 174, 202, 255), 0.95f, UiTextAlign.Center);
            menu.Draw(ui, 640f, menuTop, "MAIN MENU");
        }

        /// <summary>Draws compact run statistics below a menu.</summary>
        private void DrawRunStats(UiBatch ui, float y)
        {
            ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore + "   Kills: " + _game.Kills +
                    "   Wave: " + _game.Wave + "/" + InefableGame.TotalWaves, 640f, y,
                new Color(255, 232, 170, 255), 1.25f, UiTextAlign.Center);
        }

        /// <summary>Draws the arena floor, walls and solid obstacles.</summary>
        private void DrawArena(UiBatch ui)
        {
            float width = InefableGame.ArenaRight - InefableGame.ArenaLeft;
            float height = InefableGame.ArenaBottom - InefableGame.ArenaTop;
            ui.Rect(InefableGame.ArenaLeft, InefableGame.ArenaTop, width, height, new Color(24, 28, 38, 255));
            if (_floor != null)
            {
                for (float y = InefableGame.ArenaTop; y < InefableGame.ArenaBottom; y += 56f)
                {
                    for (float x = InefableGame.ArenaLeft; x < InefableGame.ArenaRight; x += 56f)
                    {
                        float drawWidth = Math.Min(56f, InefableGame.ArenaRight - x);
                        float drawHeight = Math.Min(56f, InefableGame.ArenaBottom - y);
                        ui.Image(_floor, x, y, drawWidth, drawHeight, new Color(130, 140, 160, 255));
                    }
                }
            }

            if (_wallLeft != null)
            {
                for (float y = 0f; y < InefableGame.DesignHeight; y += 48f)
                {
                    ui.Image(_wallLeft, 22f, y, 48f, 48f);
                }
            }

            if (_wallRight != null)
            {
                for (float y = 0f; y < InefableGame.DesignHeight; y += 48f)
                {
                    ui.Image(_wallRight, 1210f, y, 48f, 48f);
                }
            }

            ui.Outline(InefableGame.ArenaLeft, InefableGame.ArenaTop, width, height, 3f, new Color(110, 142, 190, 255));
            for (int i = 0; i < _game.Obstacles.Count; i++)
            {
                InefableObstacle obstacle = _game.Obstacles[i];
                ui.Rect(obstacle.X + 4f, obstacle.Y + 6f, obstacle.Width, obstacle.Height, new Color(0, 0, 0, 90));
                if (_column != null)
                {
                    ui.Image(_column, obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height,
                        new Color(170, 180, 205, 255));
                    ui.Outline(obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height, 2f,
                        new Color(86, 102, 134, 255));
                }
                else
                {
                    ui.Panel(obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height,
                        new Color(58, 66, 86, 255), new Color(120, 138, 174, 255), 2f);
                }
            }
        }

        /// <summary>Draws animated pickups.</summary>
        private void DrawPickups(UiBatch ui)
        {
            for (int i = 0; i < _game.Pickups.Count; i++)
            {
                InefablePickup pickup = _game.Pickups[i];
                float bob = (float) Math.Sin(_animationTime * 5f + i) * 4f;
                Image image = pickup.IsPower ? _power : pickup.IsHeart ? _heart : _coin;
                Color tint = pickup.IsPower
                    ? new Color(150, 240, 255, 255)
                    : pickup.IsHeart ? new Color(255, 170, 190, 255) : new Color(255, 244, 190, 255);
                if (image != null)
                {
                    ui.Image(image, pickup.X - 19f, pickup.Y - 19f + bob, 38f, 38f, tint,
                        (float) Math.Sin(_animationTime * 2.5f + i) * 9f);
                }
                else
                {
                    Color color = pickup.IsPower
                        ? new Color(120, 232, 255, 255)
                        : pickup.IsHeart ? new Color(255, 96, 120, 255) : new Color(255, 214, 90, 255);
                    ui.Rect(pickup.X - 12f, pickup.Y - 12f + bob, 24f, 24f, color);
                }
            }
        }

        /// <summary>Draws the player with movement animation and aim indicator.</summary>
        private void DrawPlayer(UiBatch ui)
        {
            if (_game.InvulnerableSeconds > 0f && ((int) (_animationTime * 12f) % 2 == 0))
            {
                return;
            }

            float size = 86f;
            float x = _game.PlayerX - size * 0.5f;
            float y = _game.PlayerY - size * 0.5f;
            ui.Rect(_game.PlayerX - 28f, _game.PlayerY + 22f, 56f, 12f, new Color(0, 0, 0, 95));
            if (_player != null)
            {
                int frame = _game.IsPowerActive || Math.Abs(_game.FacingX) + Math.Abs(_game.FacingY) > 0.01f
                    ? (int) (_animationTime * 10f) % 4
                    : 0;
                ui.ImageRegion(_player, x, y, size, size, frame * 32f, 0f, 32f, 48f,
                    _game.InvulnerableSeconds > 0f ? new Color(170, 220, 255, 255) : new Color(255, 255, 255, 255));
            }
            else
            {
                ui.Rect(x + 16f, y + 12f, 54f, 64f, new Color(120, 220, 255, 255));
            }

            if (_game.IsPowerActive)
            {
                ui.Outline(x - 4f, y - 4f, size + 8f, size + 8f, 2f, new Color(120, 235, 255, 210));
            }

            float aimX = _game.PlayerX + _game.FacingX * 44f;
            float aimY = _game.PlayerY + _game.FacingY * 44f;
            ui.Line(_game.PlayerX, _game.PlayerY, aimX, aimY, 2f,
                _game.IsPowerActive ? new Color(120, 245, 255, 230) : new Color(255, 236, 172, 190));
        }

        /// <summary>Draws player shots.</summary>
        private void DrawShots(UiBatch ui)
        {
            for (int i = 0; i < _game.Shots.Count; i++)
            {
                InefableShot shot = _game.Shots[i];
                if (_projectile != null)
                {
                    ui.Image(_projectile, shot.X - 12f, shot.Y - 12f, 24f, 24f,
                        _game.IsPowerActive ? new Color(150, 240, 255, 255) : new Color(255, 255, 255, 255));
                }
                else
                {
                    ui.Rect(shot.X - 6f, shot.Y - 6f, 12f, 12f, new Color(255, 230, 150, 255));
                }
            }
        }

        /// <summary>Draws enemy projectiles.</summary>
        private void DrawEnemyShots(UiBatch ui)
        {
            for (int i = 0; i < _game.EnemyShots.Count; i++)
            {
                InefableEnemyShot shot = _game.EnemyShots[i];
                if (_enemyProjectile != null)
                {
                    ui.Image(_enemyProjectile, shot.X - 11f, shot.Y - 11f, 22f, 22f,
                        new Color(255, 135, 220, 255), _animationTime * 260f);
                }
                else
                {
                    ui.Rect(shot.X - 6f, shot.Y - 6f, 12f, 12f, new Color(255, 100, 220, 255));
                }
            }
        }

        /// <summary>Draws enemies with hit flash, boss aura and health bars.</summary>
        private void DrawEnemies(UiBatch ui)
        {
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                InefableEnemy enemy = _game.Enemies[i];
                float size = enemy.IsBoss ? 128f : enemy.Kind == InefableEnemy.WitchKind ? 76f : 68f;
                float x = enemy.X - size * 0.5f;
                float y = enemy.Y - size * 0.5f;
                ui.Rect(enemy.X - size * 0.34f, enemy.Y + size * 0.3f, size * 0.68f, size * 0.14f,
                    new Color(0, 0, 0, 100));
                if (enemy.IsBoss)
                {
                    float pulse = 0.5f + 0.5f * (float) Math.Sin(_animationTime * 4f);
                    ui.Outline(x - 10f - pulse * 4f, y - 10f - pulse * 4f, size + 20f + pulse * 8f,
                        size + 20f + pulse * 8f, 3f, new Color(255, 112, 122, (int) (150 + 100 * pulse)));
                }

                Image frame = _enemyFrames.Length > 0 ? _enemyFrames[enemy.Kind % _enemyFrames.Length] : null;
                Color tint = enemy.HitFlash > 0f
                    ? new Color(255, 255, 255, 255)
                    : enemy.IsBoss
                        ? new Color(255, 146, 146, 255)
                        : enemy.Kind == InefableEnemy.WitchKind
                            ? new Color(210, 160, 255, 255)
                            : enemy.Kind == InefableEnemy.SkeletonKind
                                ? new Color(220, 230, 240, 255)
                                : new Color(150, 235, 170, 255);
                if (frame != null)
                {
                    float bob = (float) Math.Sin(_animationTime * 4.5f + i * 1.1f) * (enemy.IsBoss ? 5f : 2.5f);
                    ui.Image(frame, x, y + bob, size, size, tint);
                }
                else
                {
                    ui.Rect(x, y, size, size, tint);
                }

                if (enemy.IsBoss || enemy.Health < enemy.MaxHealth)
                {
                    float barWidth = enemy.IsBoss ? 120f : 44f;
                    float barX = enemy.X - barWidth * 0.5f;
                    float barY = enemy.IsBoss ? y - 26f : y - 12f;
                    ui.Panel(barX, barY, barWidth, 8f, new Color(20, 22, 30, 230), new Color(90, 98, 118, 255), 1f);
                    float ratio = enemy.MaxHealth > 0 ? Math.Max(0f, (float) enemy.Health / enemy.MaxHealth) : 0f;
                    ui.Rect(barX + 1f, barY + 1f, (barWidth - 2f) * ratio, 6f,
                        enemy.IsBoss ? new Color(255, 100, 120, 255) : new Color(255, 190, 92, 255));
                }
            }
        }

        /// <summary>Draws the HUD with health, wave, score, combo, kills and ability gauges.</summary>
        private void DrawHud(UiBatch ui)
        {
            ui.Panel(20f, 12f, 1240f, 48f, new Color(8, 12, 22, 190), new Color(72, 92, 132, 180), 1f);
            ui.Text("WAVE " + _game.Wave + "/" + InefableGame.TotalWaves, 36f, 24f,
                new Color(255, 228, 140, 255), 1.3f);
            ui.Text("SCORE " + _game.Score, 640f, 24f, new Color(240, 244, 255, 255), 1.3f, UiTextAlign.Center);
            ui.Text("HEALTH " + _game.Health + "/" + InefableGame.MaxHealth, 1180f, 24f,
                _game.Health <= 2 ? new Color(255, 118, 132, 255) : new Color(170, 246, 188, 255), 1.3f,
                UiTextAlign.Right);
            ui.Text("KILLS " + _game.Kills, 360f, 24f, new Color(190, 204, 232, 255), 1.1f, UiTextAlign.Right);
            if (_game.Combo > 1)
            {
                ui.Text("COMBO x" + _game.Combo, 420f, 24f, new Color(255, 196, 104, 255), 1.15f);
            }

            float dashRatio = 1f - Math.Max(0f, Math.Min(1f, _game.DashCooldown / InefableGame.DashCooldownSeconds));
            ui.Panel(36f, 72f, 150f, 10f, new Color(20, 24, 34, 220), new Color(76, 88, 112, 255), 1f);
            ui.Rect(38f, 74f, 146f * dashRatio, 6f, new Color(120, 220, 255, 255));
            ui.Text("X DASH", 196f, 68f, new Color(150, 190, 230, 255), 0.9f);

            if (_game.PowerSeconds > 0f)
            {
                float powerRatio = Math.Min(1f, _game.PowerSeconds / InefableGame.PowerDuration);
                ui.Panel(36f, 88f, 150f, 10f, new Color(20, 24, 34, 220), new Color(76, 88, 112, 255), 1f);
                ui.Rect(38f, 90f, 146f * powerRatio, 6f, new Color(130, 245, 255, 255));
                ui.Text("OVERCHARGE TRIPLE SHOT", 196f, 84f, new Color(150, 238, 255, 255), 0.9f);
            }

            ui.Text("WASD / ARROWS MOVE  •  SPACE SHOOT  •  X DASH  •  ESC PAUSE", 640f, 682f,
                new Color(150, 174, 204, 255), 1.05f, UiTextAlign.Center);
        }
    }
}
