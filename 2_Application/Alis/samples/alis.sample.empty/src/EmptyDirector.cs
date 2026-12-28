// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EmptyDirector.cs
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
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.Empty
{
    /// <summary>
    ///     Minimal input and health-check presentation director for the base sample.
    /// </summary>
    public sealed class EmptyDirector : ImmediateModeGame
    {
        /// <summary>
        /// The menu top
        /// </summary>
        private const float MenuTop = 430f;
        /// <summary>
        /// The empty game
        /// </summary>
        private readonly EmptyGame _game = new EmptyGame();
        /// <summary>
        /// The icon
        /// </summary>
        private Image _icon;

        /// <summary>Gets the minimal sample state.</summary>
        public EmptyGame Game => _game;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static EmptyDirector()
        {
            SampleLocalization.Initialize(typeof(EmptyDirector).Assembly);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Loads the only sample asset used to verify the asset system.</summary>
        protected override void OnGameStart()
        {
            _icon = TryLoadImage("app.bmp");
        }

        /// <summary>Refreshes health rows while the check screen is open. No gameplay runs.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            HandlePointer();
            if (_game.Screen == EmptyScreen.Running)
            {
                RefreshChecks();
            }
        }

        /// <summary>Handles menu navigation and Escape.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {

            if (key == ConsoleKey.F8)
            {
                SampleLocalization.Toggle();
                return;
            }
            if (_game.Screen == EmptyScreen.Menu)
            {
                if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
                {
                    _game.MainMenu.MoveSelection(-1);
                }
                else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
                {
                    _game.MainMenu.MoveSelection(1);
                }
                else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                {
                    ActivateMainMenu();
                }
                else if (key == ConsoleKey.Escape)
                {
                    ExitSample();
                }
            }
            else if (key == ConsoleKey.Escape)
            {
                ExitSample();
            }
        }

        /// <summary>
        /// Activates the main menu
        /// </summary>
        private void ActivateMainMenu()
        {
            if (_game.MainMenu.SelectedItem == "Start")
            {
                _game.Start();
                RefreshChecks();
            }
            else if (_game.MainMenu.SelectedItem == "Exit")
            {
                ExitSample();
            }
        }

        /// <summary>
        /// Exits the sample
        /// </summary>
        private void ExitSample()
        {
            _game.RequestExit();
            Context?.Exit();
        }

        /// <summary>
        /// Refreshes the checks
        /// </summary>
        private void RefreshChecks()
        {
            _game.ClearChecks();
            _game.ReportSystem("ECS / Scene", Context?.SceneManager != null, "scene manager");
            _game.ReportSystem("Graphics", Context?.GraphicManager != null, "graphics manager");
            _game.ReportSystem("Immediate UI", Context?.Ui != null, "ui batch");
            _game.ReportSystem("Input", Context?.InputManager != null, "input manager");
            _game.ReportSystem("Audio", Context?.AudioManager != null, "audio manager");
            _game.ReportSystem("Physics", Context?.PhysicManager != null, "physics manager");
            _game.ReportSystem("Time", Context?.TimeManager != null, "time manager");
            _game.ReportSystem("Network", Context?.NetworkManager != null, "network manager");
            _game.ReportSystem("Assets", _icon != null, _icon != null ? "app.bmp loaded" : "app.bmp missing");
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
            if (_game.Screen == EmptyScreen.Menu)
            {
                int hit = _game.MainMenu.HitTest(point.X, point.Y, 640f, MenuTop);
                if (hit >= 0)
                {
                    _game.MainMenu.Select(hit);
                    ActivateMainMenu();
                }
            }
        }

        /// <summary>Draws the minimal Start / Exit menu or the read-only system check screen.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            ui.Rect(0f, 0f, EmptyGame.DesignWidth, EmptyGame.DesignHeight, new Color(13, 17, 26, 255));
            ui.Rect(0f, 0f, EmptyGame.DesignWidth, 96f, new Color(22, 31, 48, 255));
            DrawCenteredPanel(ui, 250f, 196f, 780f, 372f);
            if (_game.Screen == EmptyScreen.Menu)
            {
                DrawMenu(ui);
            }
            else
            {
                DrawHealthCheck(ui);
            }
        }

        /// <summary>
        /// Draws the menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMenu(UiBatch ui)
        {
            ui.Text("ALIS SAMPLE", 640f, 30f, new Color(255, 224, 132, 255), 3.2f, UiTextAlign.Center);
            ui.Text("Minimal base sample", 640f, 118f, new Color(178, 197, 222, 255), 1.35f, UiTextAlign.Center);
            ui.Text("Start runs the system check. Exit closes the sample.", 640f, 154f,
                new Color(132, 153, 181, 255), 1.05f, UiTextAlign.Center);
            _game.MainMenu.Draw(ui, 640f, MenuTop, "START / EXIT");
            ui.Text("UP / DOWN  •  ENTER / CLICK  •  ESC EXIT", 640f, 672f,
                new Color(112, 132, 158, 255), 1.0f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the health check using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHealthCheck(UiBatch ui)
        {
            ui.Text("SYSTEM CHECK", 640f, 30f, new Color(255, 224, 132, 255), 3.0f, UiTextAlign.Center);
            bool allOk = _game.AllSystemsOk;
            ui.Text(allOk ? "ALL SYSTEMS OPERATIONAL" : "CHECKING SYSTEMS...", 640f, 118f,
                allOk ? new Color(126, 226, 151, 255) : new Color(238, 194, 108, 255), 1.4f, UiTextAlign.Center);
            ui.Text("Read-only verification screen", 640f, 154f, new Color(132, 153, 181, 255), 1.05f,
                UiTextAlign.Center);
            IReadOnlyList<SystemCheck> checks = _game.Checks;
            float rowHeight = 34f;
            float top = checks.Count > 0 ? 196f + (372f - checks.Count * rowHeight - 28f) * 0.5f : 196f;
            for (int i = 0; i < checks.Count; i++)
            {
                SystemCheck check = checks[i];
                float y = top + i * rowHeight;
                ui.Text(check.Name, 344f, y, new Color(203, 217, 238, 255), 1.15f);
                Color statusColor = check.Ok ? new Color(123, 226, 148, 255) : new Color(255, 130, 130, 255);
                ui.Text(check.Ok ? "OK" : "FAILED", 908f, y, statusColor, 1.15f, UiTextAlign.Right);
                ui.Text(check.Detail, 640f, y, new Color(111, 132, 160, 255), 0.9f, UiTextAlign.Center);
            }

            ui.Text("ESC EXIT", 640f, 672f, new Color(112, 132, 158, 255), 1.0f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the centered panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        private static void DrawCenteredPanel(UiBatch ui, float x, float y, float width, float height)
        {
            ui.Panel(x, y, width, height, new Color(17, 23, 36, 235), new Color(52, 72, 104, 255), 2f);
        }
    }
}
