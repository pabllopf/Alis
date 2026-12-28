// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SpaceDirector.cs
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
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Space.Simulator
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Space Simulator sample.
    /// </summary>
    public sealed class SpaceDirector : ImmediateModeGame
    {
        /// <summary>
        /// The space game
        /// </summary>
        private readonly SpaceGame _game = new SpaceGame();
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The logo
        /// </summary>
        private Image _logo;
        /// <summary>
        /// The ship
        /// </summary>
        private Image _ship;
        /// <summary>
        /// The asteroid
        /// </summary>
        private Image _asteroid;
        /// <summary>
        /// The crystal
        /// </summary>
        private Image _crystal;
        /// <summary>
        /// The station
        /// </summary>
        private Image _station;
        /// <summary>
        /// The turn left
        /// </summary>
        private bool _turnLeft;
        /// <summary>
        /// The turn right
        /// </summary>
        private bool _turnRight;
        /// <summary>
        /// The thrust
        /// </summary>
        private bool _thrust;

        /// <summary>Gets the pure game simulation.</summary>
        public SpaceGame Game => _game;

        /// <summary>Loads space assets and starts the soundtrack.</summary>
        protected override void OnGameStart()
        {
            _logo = TryLoadImage("app.bmp");
            _ship = TryLoadImage("space_ship.bmp");
            _asteroid = TryLoadImage("space_asteroid.bmp");
            _crystal = TryLoadImage("space_crystal.bmp");
            _station = TryLoadImage("space_station.bmp");
            _music = CreateAudioSource("soundtrack.wav", true, 45f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates the simulation, events and pointer menus.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            HandlePointer();
            _game.Update(deltaTime, _turnLeft, _turnRight, _thrust);
            if (_game.LastEvent != SpaceEvent.None)
            {
                PlayEvent(_game.LastEvent);
            }
        }

        /// <summary>Handles keyboard controls for menus and flight.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            UpdateFlightFlags(key, true);
            switch (_game.Screen)
            {
                case SpaceScreen.Menu:
                    NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case SpaceScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }

                    break;
                case SpaceScreen.Paused:
                    NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case SpaceScreen.GameOver:
                    NavigateOrActivate(key, _game.GameOverMenu, ActivateGameOverMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
                case SpaceScreen.Victory:
                    NavigateOrActivate(key, _game.VictoryMenu, ActivateVictoryMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
            }
        }

        /// <summary>Keeps flight flags synchronized while keys are held.</summary>
        /// <param name="key">Held key.</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            UpdateFlightFlags(key, true);
        }

        /// <summary>Clears flight flags on release.</summary>
        /// <param name="key">Released key.</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            UpdateFlightFlags(key, false);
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

        /// <summary>
        /// Updates the flight flags using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="down">The down</param>
        private void UpdateFlightFlags(ConsoleKey key, bool down)
        {
            if (key == ConsoleKey.A || key == ConsoleKey.LeftArrow)
            {
                _turnLeft = down;
            }
            else if (key == ConsoleKey.D || key == ConsoleKey.RightArrow)
            {
                _turnRight = down;
            }
            else if (key == ConsoleKey.W || key == ConsoleKey.UpArrow)
            {
                _thrust = down;
            }
        }

        /// <summary>
        /// Navigates the or activate using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="menu">The menu</param>
        /// <param name="activate">The activate</param>
        private static void NavigateOrActivate(ConsoleKey key, UiMenu menu, Action activate)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                menu.MoveSelection(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                menu.MoveSelection(1);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                activate();
            }
        }

        /// <summary>
        /// Activates the main menu
        /// </summary>
        private void ActivateMainMenu()
        {
            string item = _game.MainMenu.SelectedItem;
            if (item == "Start Mission")
            {
                _game.StartGame();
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
            }
            else if (item == "Restart")
            {
                _game.StartGame();
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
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
                _game.StartGame();
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
            }
        }

        /// <summary>
        /// Activates the victory menu
        /// </summary>
        private void ActivateVictoryMenu()
        {
            string item = _game.VictoryMenu.SelectedItem;
            if (item == "Fly Again")
            {
                _game.StartGame();
            }
            else if (item == "Main Menu")
            {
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
            if (_game.Screen == SpaceScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, 470f, ActivateMainMenu);
            }
            else if (_game.Screen == SpaceScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, 320f, ActivatePauseMenu);
            }
            else if (_game.Screen == SpaceScreen.GameOver)
            {
                TryPointer(_game.GameOverMenu, point, 360f, ActivateGameOverMenu);
            }
            else if (_game.Screen == SpaceScreen.Victory)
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

        /// <summary>
        /// Plays the event using the specified game event
        /// </summary>
        /// <param name="gameEvent">The game event</param>
        private void PlayEvent(SpaceEvent gameEvent)
        {
            if (gameEvent == SpaceEvent.Pickup)
            {
                PlaySound("soundtrack.wav", 42f);
            }
            else if (gameEvent == SpaceEvent.Dock)
            {
                PlaySound("soundtrack.wav", 46f);
            }
            else if (gameEvent == SpaceEvent.Damage)
            {
                PlaySound("soundtrack.wav", 38f);
            }
        }

        /// <summary>Draws the space scene, HUD and overlay menus.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            ui.Rect(0f, 0f, SpaceGame.DesignWidth, SpaceGame.DesignHeight, new Color(5, 8, 20, 255));
            DrawStars(ui);
            DrawStation(ui);
            DrawCrystals(ui);
            DrawAsteroids(ui);
            DrawShip(ui);
            DrawHud(ui);
            ui.Text("A/D ROTATE  •  W THRUST  •  ESC PAUSE", 640f, 684f, new Color(145, 175, 210, 255), 1.1f, UiTextAlign.Center);

            if (_game.Screen == SpaceScreen.Menu)
            {
                if (_logo != null)
                {
                    ui.Image(_logo, 576f, 68f, 128f, 128f);
                }

                ui.Text("SPACE SIMULATOR", 640f, 30f, new Color(150, 220, 255, 255), 3.6f, UiTextAlign.Center);
                ui.Text("Collect crystals, dock at the station, deliver 5 cargo loads", 640f, 300f,
                    new Color(190, 210, 235, 255), 1.35f, UiTextAlign.Center);
                _game.MainMenu.Draw(ui, 640f, 470f, "MAIN MENU");
            }
            else if (_game.Screen == SpaceScreen.Paused)
            {
                ui.Rect(0f, 0f, SpaceGame.DesignWidth, SpaceGame.DesignHeight, new Color(0, 0, 0, 160));
                _game.PauseMenu.Draw(ui, 640f, 320f, "PAUSED");
            }
            else if (_game.Screen == SpaceScreen.GameOver)
            {
                ui.Rect(0f, 0f, SpaceGame.DesignWidth, SpaceGame.DesignHeight, new Color(0, 0, 0, 175));
                _game.GameOverMenu.Draw(ui, 640f, 360f, "SHIELDS OFFLINE");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(255, 232, 170, 255), 1.4f, UiTextAlign.Center);
            }
            else if (_game.Screen == SpaceScreen.Victory)
            {
                ui.Rect(0f, 0f, SpaceGame.DesignWidth, SpaceGame.DesignHeight, new Color(0, 0, 0, 155));
                _game.VictoryMenu.Draw(ui, 640f, 360f, "MISSION COMPLETE");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(255, 232, 170, 255), 1.4f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the stars using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private static void DrawStars(UiBatch ui)
        {
            for (int i = 0; i < 90; i++)
            {
                float x = (i * 173f + 17f) % 1260f + 10f;
                float y = (i * 109f + 53f) % 700f + 10f;
                float size = i % 9 == 0 ? 3f : 2f;
                ui.Rect(x, y, size, size, new Color(170, 200, 240, 140));
            }
        }

        /// <summary>
        /// Draws the station using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawStation(UiBatch ui)
        {
            float x = SpaceGame.StationX;
            float y = SpaceGame.StationY;
            ui.Outline(x - SpaceGame.StationRadius, y - SpaceGame.StationRadius,
                SpaceGame.StationRadius * 2f, SpaceGame.StationRadius * 2f, 2f, new Color(90, 200, 255, 180));
            if (_station != null)
            {
                ui.Image(_station, x - 54f, y - 54f, 108f, 108f);
            }
            else
            {
                ui.Rect(x - 44f, y - 44f, 88f, 88f, new Color(70, 140, 200, 255));
            }

            ui.Text("DOCK", x, y + 82f, new Color(150, 220, 255, 230), 1.2f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the crystals using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCrystals(UiBatch ui)
        {
            for (int i = 0; i < _game.Crystals.Count; i++)
            {
                SpaceCrystal crystal = _game.Crystals[i];
                if (_crystal != null)
                {
                    ui.Image(_crystal, crystal.X - 22f, crystal.Y - 22f, 44f, 44f, null, crystal.Rotation);
                }
                else
                {
                    ui.Rect(crystal.X - 11f, crystal.Y - 11f, 22f, 22f, new Color(110, 240, 230, 255));
                }
            }
        }

        /// <summary>
        /// Draws the asteroids using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawAsteroids(UiBatch ui)
        {
            for (int i = 0; i < _game.Asteroids.Count; i++)
            {
                SpaceAsteroid asteroid = _game.Asteroids[i];
                float x = asteroid.X - asteroid.Size * 0.5f;
                float y = asteroid.Y - asteroid.Size * 0.5f;
                if (_asteroid != null)
                {
                    ui.Image(_asteroid, x, y, asteroid.Size, asteroid.Size, null, asteroid.Rotation);
                }
                else
                {
                    ui.Rect(x, y, asteroid.Size, asteroid.Size, new Color(150, 142, 132, 255));
                }
            }
        }

        /// <summary>
        /// Draws the ship using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawShip(UiBatch ui)
        {
            if (_game.InvulnerableSeconds > 0f && ((int) (_game.Elapsed * 12f) % 2 == 0))
            {
                return;
            }

            float x = _game.ShipX - 28f;
            float y = _game.ShipY - 28f;
            if (_ship != null)
            {
                ui.Image(_ship, x, y, 56f, 56f, null, _game.ShipRotation + 90f);
            }
            else
            {
                ui.Rect(x, y, 56f, 56f, new Color(130, 220, 255, 255));
            }
        }

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHud(UiBatch ui)
        {
            ui.Text("SCORE " + _game.Score, 20f, 18f, new Color(240, 244, 255, 255), 1.35f);
            ui.Text("CARGO " + _game.Cargo + "/" + SpaceGame.MaxCargo, 20f, 48f, new Color(160, 240, 226, 255), 1.25f);
            ui.Text("DELIVERIES " + _game.Deliveries + "/" + SpaceGame.TargetDeliveries, 640f, 18f,
                new Color(255, 224, 140, 255), 1.35f, UiTextAlign.Center);
            ui.Text("SHIELDS " + _game.Shields, 1260f, 18f, new Color(255, 170, 170, 255), 1.35f, UiTextAlign.Right);
            float fuelWidth = 220f * (_game.Fuel / 100f);
            ui.Rect(1260f - 220f, 50f, 220f, 12f, new Color(32, 42, 62, 255));
            ui.Rect(1260f - fuelWidth, 50f, fuelWidth, 12f, new Color(110, 220, 150, 255));
            ui.Text("FUEL", 1260f - 228f, 45f, new Color(180, 210, 200, 255), 1.1f, UiTextAlign.Right);
        }
    }
}
