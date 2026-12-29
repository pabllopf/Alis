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
        /// <summary>Theme shared by all custom widgets in the minimal sample.</summary>
        private readonly UiWidgetTheme _theme = EmptyUi.CreateTheme();
        /// <summary>
        /// The empty game
        /// </summary>
        private readonly EmptyGame _game = new EmptyGame();
        /// <summary>
        /// The icon
        /// </summary>
        private Image _icon;
        /// <summary>Logical pointer position for hover feedback.</summary>
        private Vector2F _pointer;
        /// <summary>Whether the pointer has reported data.</summary>
        private bool _hasPointer;

        /// <summary>Gets the minimal sample state.</summary>
        public EmptyGame Game => _game;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static EmptyDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Loads the only sample asset used to verify the asset system.</summary>
        protected override void OnGameStart()
        {
            _icon = TryLoadImage("empty_emblem.bmp") ?? TryLoadImage("app.bmp");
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
            _hasPointer = Context?.Pointer != null && Context.Pointer.HasData;
            if (_hasPointer)
            {
                _pointer = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            }

            if (Context == null || !Context.Pointer.WasPressed(PointerButton.Left) || !_hasPointer)
            {
                return;
            }

            if (_game.Screen == EmptyScreen.Menu)
            {
                int hit = _game.MainMenu.HitTest(_pointer.X, _pointer.Y, EmptyUi.MenuCenterX, MenuTop);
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
            DrawBackdrop(ui);
            if (_game.Screen == EmptyScreen.Menu)
            {
                DrawMenu(ui);
            }
            else
            {
                DrawHealthCheck(ui);
            }
        }

        /// <summary>Draws the dark circuit backdrop, header band and decorative traces.</summary>
        /// <param name="ui">UI batch.</param>
        private void DrawBackdrop(UiBatch ui)
        {
            ui.Rect(0f, 0f, EmptyGame.DesignWidth, EmptyGame.DesignHeight, new Color(9, 14, 24, 255));
            ui.Rect(0f, 0f, EmptyGame.DesignWidth, 96f, new Color(16, 26, 42, 255));
            ui.Rect(0f, 96f, EmptyGame.DesignWidth, 3f, _theme.Accent);
            ui.Rect(0f, 99f, EmptyGame.DesignWidth, 1f, new Color(58, 96, 132, 120));
            for (int i = 0; i < 18; i++)
            {
                float x = 40f + i * 72f;
                ui.Rect(x, 118f, 1f, EmptyGame.DesignHeight - 150f, new Color(38, 62, 92, 70));
            }

            for (int i = 0; i < 9; i++)
            {
                float y = 130f + i * 64f;
                ui.Rect(40f, y, EmptyGame.DesignWidth - 80f, 1f, new Color(38, 62, 92, 46));
            }

            ui.Rect(0f, 660f, EmptyGame.DesignWidth, 60f, new Color(12, 19, 32, 230));
            ui.Rect(0f, 660f, EmptyGame.DesignWidth, 2f, new Color(58, 96, 132, 180));
            if (_icon != null)
            {
                ui.Image(_icon, 32f, 20f, 56f, 56f);
            }

            ui.Rect(104f, 30f, 4f, 36f, _theme.AccentSoft);
            ui.Rect(104f, 30f, 44f, 3f, _theme.AccentSoft);
            ui.Rect(104f, 63f, 44f, 3f, _theme.AccentSoft);
        }

        /// <summary>
        /// Draws the menu using custom themed panels and buttons.
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMenu(UiBatch ui)
        {
            ui.Text("ALIS SAMPLE", 640f, 22f, new Color(255, 228, 148, 255), 3.0f, UiTextAlign.Center);
            ui.Text("Minimal base sample", 640f, 112f, new Color(176, 214, 232, 255), 1.5f, UiTextAlign.Center);
            ui.Text("Start runs the system check. Exit closes the sample.", 640f, 152f,
                new Color(140, 166, 196, 255), 1.05f, UiTextAlign.Center);

            UiWidgets.Chip(ui, 528f, 198f, 224f, 30f, "ALIS SAMPLE", _theme, _theme.Accent, 0.95f);
            ui.Rect(210f, 320f, 300f, 2f, new Color(58, 96, 132, 180));
            ui.Rect(770f, 320f, 300f, 2f, new Color(58, 96, 132, 180));
            ui.Rect(502f, 313f, 14f, 14f, _theme.Accent);
            ui.Rect(764f, 313f, 14f, 14f, _theme.AccentSoft);

            int hover = _hasPointer
                ? EmptyUi.HoverIndex(_game.MainMenu, _pointer.X, _pointer.Y, EmptyUi.MenuCenterX, MenuTop)
                : -1;
            EmptyUi.DrawMenu(ui, _game.MainMenu, EmptyUi.MenuCenterX, MenuTop, "START / EXIT", _theme, hover);

            UiWidgets.Chip(ui, 1042f, 676f, 190f, 28f, SampleLocalization.LanguageHint, _theme,
                _theme.AccentSoft, 0.9f);
            ui.Text("UP / DOWN  •  ENTER / CLICK  •  ESC EXIT", 640f, 678f,
                new Color(156, 180, 208, 255), 1.05f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the health check using themed panels, chips and a progress bar.
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHealthCheck(UiBatch ui)
        {
            ui.Text("SYSTEM CHECK", 640f, 22f, new Color(255, 228, 148, 255), 3.0f, UiTextAlign.Center);
            bool allOk = _game.AllSystemsOk;
            IReadOnlyList<SystemCheck> checks = _game.Checks;
            Color statusColor = allOk ? new Color(120, 228, 156, 255) : new Color(246, 198, 104, 255);
            ui.Text(allOk ? "ALL SYSTEMS OPERATIONAL" : "CHECKING SYSTEMS...", 640f, 112f,
                statusColor, 1.45f, UiTextAlign.Center);
            ui.Text("Read-only verification screen", 640f, 146f, new Color(140, 166, 196, 255), 1.05f,
                UiTextAlign.Center);

            const float panelX = 210f;
            const float panelY = 178f;
            const float panelW = 860f;
            const float panelH = 454f;
            UiWidgets.Panel(ui, panelX, panelY, panelW, panelH, _theme, allOk, true);
            EmptyUi.DrawHeaderMotif(ui, panelX, panelY, panelW, _theme);
            ui.Rect(panelX + 20f, panelY + 34f, panelW - 40f, 30f, _theme.PanelRaised);
            ui.Text("SYSTEM CHECK", panelX + 34f, panelY + 41f, _theme.BorderBright, 1.1f);
            ui.Text("OK", panelX + panelW - 150f, panelY + 41f, _theme.Positive, 1.1f, UiTextAlign.Right);

            int healthy = 0;
            for (int i = 0; i < checks.Count; i++)
            {
                if (checks[i].Ok)
                {
                    healthy++;
                }
            }

            float rowHeight = 32f;
            float top = panelY + 74f;
            for (int i = 0; i < checks.Count; i++)
            {
                SystemCheck check = checks[i];
                float y = top + i * rowHeight;
                if (i % 2 == 0)
                {
                    ui.Rect(panelX + 20f, y - 4f, panelW - 40f, rowHeight - 2f, new Color(20, 32, 50, 255));
                }

                ui.Rect(panelX + 30f, y + 5f, 8f, 8f, check.Ok ? _theme.Positive : _theme.Negative);
                ui.Text(check.Name, panelX + 52f, y, new Color(210, 226, 244, 255), 1.1f);
                ui.Text(check.Detail, panelX + panelW * 0.52f, y, new Color(136, 160, 190, 255), 1.0f,
                    UiTextAlign.Center);
                Color rowColor = check.Ok ? _theme.Positive : _theme.Negative;
                ui.Rect(panelX + panelW - 140f, y - 1f, 112f, 24f, new Color(12, 19, 32, 255));
                ui.Rect(panelX + panelW - 140f, y - 1f, 4f, 24f, rowColor);
                ui.Outline(panelX + panelW - 140f, y - 1f, 112f, 24f, 1f, rowColor);
                ui.Text(check.Ok ? "OK" : "FAILED", panelX + panelW - 84f, y + 2f, rowColor, 1.0f,
                    UiTextAlign.Center);
            }

            float ratio = checks.Count > 0 ? (float) healthy / checks.Count : 0f;
            float barY = panelY + panelH - 36f;
            ui.Text("SYSTEM CHECK", panelX + 32f, barY - 26f, _theme.MutedText, 1.0f);
            UiWidgets.ProgressBar(ui, panelX + 170f, barY - 16f, panelW - 202f, 16f, ratio,
                allOk ? _theme.Positive : _theme.AccentSoft, _theme, 8);

            UiWidgets.Chip(ui, 1042f, 676f, 190f, 28f, SampleLocalization.LanguageHint, _theme,
                _theme.AccentSoft, 0.9f);
            ui.Text("ESC EXIT", 640f, 678f, new Color(156, 180, 208, 255), 1.05f, UiTextAlign.Center);
        }
    }
}
