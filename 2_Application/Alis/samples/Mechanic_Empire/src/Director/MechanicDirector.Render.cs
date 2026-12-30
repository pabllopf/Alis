// --------------------------------------------------------------------------
//  File:MechanicDirector.Render.cs
//  Alis: MECHANIC EMPIRE - menu, workshop, vehicle and engine views
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The mechanic director class
    /// </summary>
    public sealed partial class MechanicDirector
    {
        /// <summary>
        /// Ts the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The string</returns>
        private string T(string text) => SampleLocalization.Translate(text);

        /// <summary>
        /// Draws the game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="viewport">The viewport</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            ui.Rect(0f, 0f, MechanicGame.DesignWidth, MechanicGame.DesignHeight, new Color(8, 11, 18, 255));
            switch (_game.Screen)
            {
                case GameScreen.MainMenu: DrawMainMenu(ui); break;
                case GameScreen.SaveSelect: DrawSaveSelect(ui); break;
                case GameScreen.Settings: DrawSettings(ui); break;
                case GameScreen.Credits: DrawCredits(ui); break;
                case GameScreen.Workshop: DrawWorkshop(ui); break;
                case GameScreen.Vehicle: DrawVehicleScreen(ui); break;
                case GameScreen.Engine: DrawEngineScreen(ui); break;
                case GameScreen.Diagnostics: DrawDiagnosticsScreen(ui); break;
                case GameScreen.Inventory: DrawInventoryScreen(ui); break;
                case GameScreen.WorkOrders: DrawWorkOrdersScreen(ui); break;
                case GameScreen.Economy: DrawEconomyScreen(ui); break;
                case GameScreen.Employees: DrawEmployeesScreen(ui); break;
                case GameScreen.Upgrades: DrawUpgradesScreen(ui); break;
                case GameScreen.Customization: DrawCustomizationScreen(ui); break;
                case GameScreen.TestTrack: DrawTestTrackScreen(ui); break;
            }
            if (_paused && _game.Screen == GameScreen.Workshop) DrawPauseOverlay(ui);
            if (!string.IsNullOrEmpty(_focus) && _focusTimer > 0f) DrawFocusBanner(ui);
        }

        /// <summary>
        /// Hovers the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <returns>The bool</returns>
        private bool Hover(float x, float y, float w, float h)
        {
            return _mouseValid && _mouseX >= x && _mouseX <= x + w && _mouseY >= y && _mouseY <= y + h;
        }

        /// <summary>
        /// Buttons the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="label">The label</param>
        /// <param name="selected">The selected</param>
        /// <param name="enabled">The enabled</param>
        /// <param name="scale">The scale</param>
        /// <returns>The bool</returns>
        private bool Button(UiBatch ui, float x, float y, float w, float h, string label, bool selected = false,
            bool enabled = true, float scale = 0.72f)
        {
            bool hover = Hover(x, y, w, h);
            UiWidgets.Button(ui, x, y, w, h, T(label), selected, hover && enabled, Theme, Math.Max(0.65f, scale), enabled);
            if (enabled && hover && _clickPending)
            {
                _clickPending = false;
                _game.PlaySfx("sfx_click.wav");
                return true;
            }
            return false;
        }

        /// <summary>
        /// Cards the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="selected">The selected</param>
        /// <returns>The bool</returns>
        private bool Card(UiBatch ui, float x, float y, float w, float h, bool selected)
        {
            bool hover = Hover(x, y, w, h);
            UiWidgets.Panel(ui, x, y, w, h, Theme, selected || hover, false);
            if (hover && _clickPending)
            {
                _clickPending = false;
                _game.PlaySfx("sfx_click.wav");
                return true;
            }
            return false;
        }

        /// <summary>
        /// Labels the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="text">The text</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        /// <param name="align">The align</param>
        /// <param name="translate">The translate</param>
        private void Label(UiBatch ui, string text, float x, float y, Color color, float scale = 0.72f,
            UiTextAlign align = UiTextAlign.Left, bool translate = true)
        {
            ui.Text(translate ? T(text) : text, x, y, color, Math.Max(0.65f, scale), align);
        }

        /// <summary>
        /// Moneys the color using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The color</returns>
        private static Color MoneyColor(int value) => value >= 0 ? new Color(116, 232, 158, 255) : new Color(255, 112, 112, 255);

        /// <summary>
        /// Draws the backdrop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="imageName">The image name</param>
        /// <param name="dim">The dim</param>
        private void DrawBackdrop(UiBatch ui, string imageName, int dim = 150)
        {
            Image bg = GetImage(imageName);
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, MechanicGame.DesignWidth, MechanicGame.DesignHeight);
            else ui.Rect(0f, 0f, MechanicGame.DesignWidth, MechanicGame.DesignHeight, new Color(12, 16, 24, 255));
            if (dim > 0) UiWidgets.ModalScrim(ui, MechanicGame.DesignWidth, MechanicGame.DesignHeight, dim, new Color(4, 7, 14, 255));
        }

        /// <summary>
        /// Draws the top bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTopBar(UiBatch ui)
        {
            UiWidgets.Panel(ui, 0f, 0f, MechanicGame.DesignWidth, 64f, Theme, false, false);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 14f, 6f, 52f, 52f);
            Label(ui, "MECHANIC EMPIRE", 76f, 10f, Theme.Accent, 1.1f);
            Label(ui, "AUTOMOTIVE WORKSHOP SIMULATOR", 76f, 34f, Theme.MutedText, 0.7f);
            UiWidgets.Chip(ui, 376f, 16f, 160f, 30f, T("DAY") + " " + _game.Day + "  " + _game.ClockLabel(), Theme, Theme.AccentSoft, 0.72f);
            int next;
            _game.NextLevelProgress(out next);
            UiWidgets.Chip(ui, 548f, 16f, 290f, 30f, "$" + _game.Cash + "   " + T("REP") + " " + T(_game.CurrentReputationName), Theme,
                _game.Cash >= 0 ? Theme.Positive : Theme.Negative, 0.72f);
            UiWidgets.ProgressBar(ui, 850f, 22f, 210f, 16f, next > 0 ? (float)_game.ReputationXp / Math.Max(1, next) : 1f,
                Theme.Accent, Theme);
            Label(ui, "XP " + _game.ReputationXp, 850f, 42f, Theme.MutedText, 0.65f);
            UiWidgets.Chip(ui, 1076f, 16f, 188f, 30f, T("F8") + " " + SampleLocalization.CurrentLanguageName, Theme, Theme.AccentSoft, 0.7f);
        }

        /// <summary>
        /// Draws the focus banner using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawFocusBanner(UiBatch ui)
        {
            float w = Math.Min(900f, 120f + BitmapFont.MeasureWidth(T(_focus), 0.72f));
            float x = 640f - w * 0.5f;
            UiWidgets.Panel(ui, x, 642f, w, 34f, Theme, true, true);
            Label(ui, _focus, 640f, 652f, Theme.SelectedText, 0.72f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the interaction bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawInteractionBar(UiBatch ui)
        {
            ActiveInteraction task = _game.ActiveInteraction;
            if (task == null) return;
            float w = 560f, x = 640f - w * 0.5f, y = 596f;
            UiWidgets.Panel(ui, x, y, w, 52f, Theme, true, true);
            Label(ui, task.Label, x + 14f, y + 7f, Theme.SelectedText, 0.72f);
            UiWidgets.ProgressBar(ui, x + 14f, y + 30f, w - 28f, 12f, task.Progress, Theme.Accent, Theme, 4);
        }

        /// <summary>
        /// Draws the pause overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseOverlay(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, MechanicGame.DesignWidth, MechanicGame.DesignHeight, 215, new Color(4, 7, 14, 255));
            float x = 470f, y = 190f, w = 340f, h = 330f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            Label(ui, "PAUSED", 640f, y + 20f, Theme.Accent, 1.4f, UiTextAlign.Center);
            if (Button(ui, x + 24f, y + 76f, w - 48f, 38f, "RESUME", true)) _paused = false;
            if (Button(ui, x + 24f, y + 122f, w - 48f, 38f, "SAVE GAME")) SaveNow(1);
            if (Button(ui, x + 24f, y + 168f, w - 48f, 38f, "LOAD GAME")) LoadNow(1);
            if (Button(ui, x + 24f, y + 214f, w - 48f, 38f, "SETTINGS"))
            {
                _settingsReturn = GameScreen.Workshop;
                _paused = false;
                _game.Screen = GameScreen.Settings;
            }
            if (Button(ui, x + 24f, y + 260f, w - 48f, 38f, "MAIN MENU"))
            {
                _paused = false;
                SaveNow(1);
                _game.Screen = GameScreen.MainMenu;
            }
        }

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            DrawBackdrop(ui, "workshop_bg.bmp", 150);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 950f, 82f, 200f, 200f);
            Label(ui, "MECHANIC", 72f, 84f, new Color(255, 226, 174, 255), 2.6f);
            Label(ui, "EMPIRE", 72f, 150f, Theme.Accent, 2.9f);
            Label(ui, "AUTOMOTIVE WORKSHOP SIMULATOR", 76f, 228f, Theme.MutedText, 1.1f);
            Label(ui, "Diagnose. Disassemble. Repair. Restore. Build an automotive empire.", 76f, 268f, Theme.Text, 0.8f);
            UiWidgets.Panel(ui, 0f, 580f, MechanicGame.DesignWidth, 140f, Theme, false, false);
            UiWidgets.Panel(ui, 112f, 310f, 430f, 250f, Theme, false, false);
            Label(ui, "NEW GAME  •  CONTINUE  •  FULL CAMPAIGN", 136f, 326f, Theme.Accent, 0.82f);
            Label(ui, "Real components, hidden faults, dependency-based", 136f, 366f, Theme.Text, 0.76f);
            Label(ui, "disassembly, tools, diagnostics, test track, staff,", 136f, 392f, Theme.Text, 0.76f);
            Label(ui, "inventory, suppliers, paint booth and restoration.", 136f, 418f, Theme.Text, 0.76f);
            Label(ui, "F8: English / Español / Français    F5: Save    F9: Load", 136f, 470f, Theme.MutedText, 0.72f);

            float px = 870f, py = 300f, pw = 330f;
            UiWidgets.Panel(ui, px, py, pw, 320f, Theme, false, true);
            for (int i = 0; i < MenuItems.Length; i++)
            {
                bool disabled = i == 1 && !_game.HasSave(1);
                if (Button(ui, px + 20f, py + 20f + i * 47f, pw - 40f, 38f, MenuItems[i], _menuIndex == i, !disabled, 0.86f))
                {
                    _menuIndex = i;
                    ActivateMenuItem(i);
                }
            }
            Label(ui, "UP/DOWN SELECT   ENTER CONFIRM   ESC EXIT", 640f, 668f, Theme.MutedText, 0.78f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the save select using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSaveSelect(UiBatch ui)
        {
            DrawBackdrop(ui, "workshop_bg.bmp", 190);
            float x = 340f, y = 110f, w = 600f, h = 500f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            Label(ui, "GAME SLOTS", 640f, y + 22f, Theme.Accent, 1.4f, UiTextAlign.Center);
            Label(ui, "Select a save slot to load or overwrite.", 640f, y + 60f, Theme.MutedText, 0.8f, UiTextAlign.Center);
            for (int slot = 1; slot <= 3; slot++)
            {
                float sy = y + 104f + (slot - 1) * 100f;
                UiWidgets.Panel(ui, x + 32f, sy, w - 64f, 82f, Theme, false, false);
                string path = _game.SavePath(slot);
                bool exists = _game.HasSave(slot);
                Label(ui, "SLOT " + slot, x + 52f, sy + 14f, Theme.Accent, 0.95f);
                Label(ui, exists ? "Saved game available" : "Empty slot", x + 52f, sy + 46f,
                    exists ? Theme.Text : Theme.MutedText, 0.78f);
                if (Button(ui, x + 330f, sy + 20f, 100f, 40f, "LOAD", false, exists))
                {
                    _game.SaveSlot = slot;
                    LoadNow(slot);
                    if (_game.Screen == GameScreen.Workshop) return;
                }
                if (Button(ui, x + 444f, sy + 20f, 100f, 40f, "SAVE", false, true)) SaveNow(slot);
            }
            if (Button(ui, 470f, y + h - 58f, 340f, 40f, "BACK")) _game.Screen = GameScreen.MainMenu;
        }

        /// <summary>
        /// Draws the settings using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSettings(UiBatch ui)
        {
            DrawBackdrop(ui, "workshop_bg.bmp", 195);
            float x = 340f, y = 130f, w = 600f, h = 440f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            Label(ui, "SETTINGS", 640f, y + 22f, Theme.Accent, 1.4f, UiTextAlign.Center);
            UiWidgets.Slider(ui, 500f, 270f, 280f, T("MASTER VOLUME"), _volume / 100f,
                ((int)Math.Round(_volume)).ToString(CultureInfo.InvariantCulture) + "%", Theme, _volumeDragging, 0.8f);
            if (Button(ui, 500f, 336f, 280f, 40f, _musicEnabled ? "AUDIO: ON" : "AUDIO: OFF"))
            {
                _musicEnabled = !_musicEnabled;
                ApplyVolume();
            }
            if (Button(ui, 500f, 388f, 280f, 40f, "FULLSCREEN"))
            {
                if (Context?.GraphicManager != null) Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
            }
            Label(ui, "Language: " + SampleLocalization.CurrentLanguageName + "  (F8 to change)", 640f, 446f, Theme.MutedText, 0.78f, UiTextAlign.Center);
            if (Button(ui, 470f, y + h - 56f, 340f, 40f, "BACK")) _game.Screen = _settingsReturn;
        }

        /// <summary>
        /// Draws the credits using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCredits(UiBatch ui)
        {
            DrawBackdrop(ui, "workshop_bg.bmp", 200);
            float x = 280f, y = 110f, w = 720f, h = 500f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            Label(ui, "MECHANIC EMPIRE", 640f, y + 26f, Theme.Accent, 1.7f, UiTextAlign.Center);
            Label(ui, "AUTOMOTIVE WORKSHOP SIMULATOR", 640f, y + 68f, Theme.MutedText, 0.9f, UiTextAlign.Center);
            string[] lines =
            {
                "Built entirely with ALIS Engine immediate-mode 2D graphics,",
                "ALIS audio, ECS components and the Alis language translator.",
                "Original procedural artwork, vehicle models, components and audio.",
                "Lead developer: Pablo Perdomo Falcón",
                "No external game engines or third-party art were used.",
                "",
                "Diagnose hidden faults with real tools, depend on component",
                "connections, repair or replace parts, test-drive the result,",
                "deliver the vehicle and grow your workshop into an empire."
            };
            for (int i = 0; i < lines.Length; i++) Label(ui, lines[i], 640f, y + 120f + i * 32f, Theme.Text, 0.78f, UiTextAlign.Center, false);
            if (Button(ui, 470f, y + h - 58f, 340f, 40f, "BACK")) _game.Screen = GameScreen.MainMenu;
        }

        /// <summary>
        /// Draws the workshop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorkshop(UiBatch ui)
        {
            DrawBackdrop(ui, "workshop_bg.bmp", 0);
            DrawTopBar(ui);
            VehicleRecord active = _game.ActiveVehicle;
            // Left column: order queue and selected vehicle summary.
            UiWidgets.Panel(ui, 14f, 76f, 286f, 560f, Theme, false, true);
            Label(ui, "WORK ORDERS", 30f, 90f, Theme.Accent, 0.95f);
            float oy = 122f;
            for (int i = 0; i < _game.Orders.Count && i < 4; i++)
            {
                WorkOrder order = _game.Orders[i];
                bool selected = order.Id == _game.ActiveOrderId;
                if (Card(ui, 26f, oy, 262f, 78f, selected))
                {
                    _orderIndex = i;
                    _game.SelectVehicle(order.VehicleId);
                    _game.Screen = GameScreen.WorkOrders;
                }
                Customer c = _game.FindCustomer(order.CustomerId);
                VehicleRecord v = _game.FindVehicle(order.VehicleId);
                Label(ui, order.Id + "  " + T(order.State.ToString()), 36f, oy + 8f,
                    order.State == WorkOrderState.Completed ? Theme.Positive : Theme.Accent, 0.72f);
                Label(ui, c != null ? c.Name : "", 36f, oy + 29f, Theme.Text, 0.72f);
                Label(ui, v != null ? MechanicGame.VehicleDisplayName(v) : "", 36f, oy + 50f, Theme.MutedText, 0.68f);
                oy += 84f;
            }
            if (active != null)
            {
                Label(ui, "SELECTED VEHICLE", 30f, 466f, Theme.Accent, 0.8f);
                Label(ui, MechanicGame.VehicleDisplayName(active), 30f, 488f, Theme.Text, 0.82f);
                Label(ui, active.Plate + "   " + active.MileageKm + " km", 30f, 510f, Theme.MutedText, 0.7f);
                Label(ui, T("CONDITION") + " " + (int)active.OverallCondition() + "%", 30f, 532f, Theme.Text, 0.72f);
                UiWidgets.ProgressBar(ui, 30f, 554f, 248f, 10f, active.OverallCondition() / 100f, Theme.Accent, Theme);
                WorkOrder ord = _game.FindOrderForVehicle(active.Id);
                if (ord != null) Label(ui, T("ORDER") + ": " + T(ord.State.ToString()), 30f, 572f, Theme.Text, 0.68f);
            }

            // Center scene: car in bay, employees, active task.
            UiWidgets.Panel(ui, 314f, 76f, 632f, 560f, Theme, false, true);
            if (active != null)
            {
                Image car = VehicleImage(active, VehicleView.Exterior);
                if (car != null)
                {
                    ui.Rect(430f, 404f, 404f, 24f, new Color(0, 0, 0, 105));
                    ui.Image(car, 428f, 232f, 404f, 168f);
                }
                else
                {
                    ui.Rect(500f, 292f, 260f, 110f, new Color(72, 118, 154, 255));
                }
                UiWidgets.Chip(ui, 426f, 188f, 410f, 32f, MechanicGame.VehicleDisplayName(active) + "  •  " + active.Plate, Theme, Theme.Accent, 0.78f);
                Label(ui, T("BAY") + " 1  •  " + T("LIFT READY"), 630f, 420f, Theme.MutedText, 0.72f, UiTextAlign.Center);
                if (_game.EngineRunning) Label(ui, "ENGINE RUNNING  •  " + (int)active.Fluids[FluidKind.Coolant].Temperature + "°C", 630f, 448f, Theme.Positive, 0.78f, UiTextAlign.Center);
            }
            else
            {
                Label(ui, "NO VEHICLE IN THE ACTIVE BAY", 630f, 330f, Theme.MutedText, 1.0f, UiTextAlign.Center);
                Label(ui, "Accept a work order from the left panel.", 630f, 366f, Theme.Text, 0.78f, UiTextAlign.Center);
            }
            // Hired employees visible around the workshop.
            float ex = 340f;
            foreach (Employee e in _game.Employees)
            {
                if (!e.Hired) continue;
                Image p = Portrait(e.PortraitIndex);
                if (p != null) ui.Image(p, ex, 512f, 64f, 64f);
                Label(ui, e.Name, ex + 32f, 580f, Theme.Text, 0.66f, UiTextAlign.Center);
                Label(ui, T(e.Role.ToString()), ex + 32f, 598f, Theme.MutedText, 0.65f, UiTextAlign.Center);
                ex += 82f;
            }
            DrawInteractionBar(ui);

            // Right column: quick navigation/actions.
            UiWidgets.Panel(ui, 960f, 76f, 306f, 560f, Theme, false, true);
            Label(ui, "WORKSHOP ACTIONS", 976f, 90f, Theme.Accent, 0.95f);
            string[] nav = { "INSPECT", "VEHICLE VIEW", "ENGINE BAY", "DIAGNOSTICS", "INVENTORY", "WORK ORDERS", "ECONOMY", "EMPLOYEES", "UPGRADES", "CUSTOMIZATION", "TEST TRACK", "SAVE GAME", "LOAD GAME" };
            for (int i = 0; i < nav.Length; i++)
            {
                if (Button(ui, 976f, 118f + i * 38f, 274f, 32f, nav[i], false, true, 0.7f))
                {
                    switch (i)
                    {
                        case 0: ApplyResult(DiagnosticSystem.InspectVehicle(_game, _game.ActiveVehicleId)); break;
                        case 1: _game.Screen = GameScreen.Vehicle; break;
                        case 2: _game.Screen = GameScreen.Engine; break;
                        case 3: _game.Screen = GameScreen.Diagnostics; break;
                        case 4: _game.Screen = GameScreen.Inventory; break;
                        case 5: _game.Screen = GameScreen.WorkOrders; break;
                        case 6: _game.Screen = GameScreen.Economy; break;
                        case 7: _game.Screen = GameScreen.Employees; break;
                        case 8: _game.Screen = GameScreen.Upgrades; break;
                        case 9: _game.Screen = GameScreen.Customization; break;
                        case 10: _game.Screen = GameScreen.TestTrack; break;
                        case 11: SaveNow(1); break;
                        case 12: LoadNow(1); break;
                    }
                    break;
                }
            }
            Label(ui, "V Vehicle  G Engine  D Diag  I Inventory  O Orders", 640f, 670f, Theme.MutedText, 0.7f, UiTextAlign.Center);
            Label(ui, "M Custom  B Economy  E Staff  U Upgrades  T Test Track  ESC Pause", 640f, 692f, Theme.MutedText, 0.7f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the vehicle screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawVehicleScreen(UiBatch ui)
        {
            DrawTopBar(ui);
            VehicleRecord v = _game.ActiveVehicle;
            if (v == null)
            {
                Label(ui, "No active vehicle.", 640f, 320f, Theme.MutedText, 1.0f, UiTextAlign.Center);
                if (Button(ui, 500f, 380f, 280f, 40f, "BACK")) _game.Screen = GameScreen.Workshop;
                return;
            }
            UiWidgets.Panel(ui, 14f, 76f, 760f, 560f, Theme, false, true);
            string[] views = { "EXTERIOR", "FRONT", "REAR", "TOP", "UNDERSIDE", "ENGINE BAY", "INTERIOR" };
            for (int i = 0; i < views.Length; i++)
            {
                if (i < 5 || i > 5)
                {
                    if (Button(ui, 28f + i * 104f, 92f, 98f, 30f, views[i], (int)_game.ActiveView == i, true, 0.66f))
                    {
                        _game.ActiveView = (VehicleView)i;
                        if (i == 5) _game.Screen = GameScreen.Engine;
                    }
                }
            }
            // Engine Bay button updated separately to guarantee access.
            if (_game.ActiveView == VehicleView.EngineBay) _game.Screen = GameScreen.Engine;
            Image view = VehicleImage(v, _game.ActiveView);
            if (_game.ActiveView == VehicleView.Underside) view = GetImage("underside.bmp");
            else if (_game.ActiveView == VehicleView.Interior) view = GetImage("interior.bmp");
            else if (_game.ActiveView == VehicleView.EngineBay) view = GetImage("engine_bay.bmp");
            if (view != null)
            {
                float iw = _game.ActiveView == VehicleView.Top ? 210f : _game.ActiveView == VehicleView.Underside || _game.ActiveView == VehicleView.Interior ? 560f : 480f;
                float ih = _game.ActiveView == VehicleView.Top ? 350f : _game.ActiveView == VehicleView.Underside || _game.ActiveView == VehicleView.Interior ? 315f : 200f;
                ui.Rect(394f - iw * 0.5f + 10f, 408f, iw, 18f, new Color(0, 0, 0, 90));
                ui.Image(view, 394f - iw * 0.5f, 136f + (260f - ih) * 0.5f, iw, ih);
            }
            Label(ui, MechanicGame.VehicleDisplayName(v) + "  " + v.Plate, 394f, 408f, Theme.Accent, 1.0f, UiTextAlign.Center);
            Label(ui, v.ModelId + "  " + v.MileageKm + " km  •  " + T("VALUE") + " $" + _game.CalculateVehicleValue(v.Id), 394f, 434f, Theme.MutedText, 0.74f, UiTextAlign.Center);
            UiWidgets.ProgressBar(ui, 104f, 472f, 580f, 16f, v.OverallCondition() / 100f, Theme.Accent, Theme, 4);
            Label(ui, T("CONDITION") + " " + (int)v.OverallCondition() + "%    " + T("PAINT") + " " + v.PaintColor + "  (" + T(v.Finish.ToString()) + ")  " + T("VINYL") + " " + (string.IsNullOrEmpty(v.Vinyl) ? "-" : v.Vinyl), 394f, 496f, Theme.Text, 0.72f, UiTextAlign.Center);
            // Fluids summary.
            float fx = 34f;
            foreach (FluidState f in v.Fluids.Values)
            {
                UiWidgets.Chip(ui, fx, 528f, 118f, 26f, T(FluidShort(f.Kind)) + " " + (int)f.Level + "%", Theme,
                    f.Level < 35f ? Theme.Negative : Theme.AccentSoft, 0.66f);
                fx += 122f;
            }
            float avgPressure = 0f;
            foreach (TireState tire in v.Tires) avgPressure += tire.PressurePsi;
            avgPressure /= Math.Max(1, v.Tires.Count);
            Label(ui, T("TIRES") + " " + avgPressure.ToString("0.0") + " PSI  Grip " + (int)(TireSystem.GripMultiplier(v) * 100f) + "%  " + T("ALIGN") + " " + (v.AlignmentOk ? "OK" : "OUT"), 394f, 572f, Theme.Text, 0.72f, UiTextAlign.Center);
            if (Button(ui, 44f, 588f, 170f, 34f, "INSPECT")) ApplyResult(DiagnosticSystem.InspectVehicle(_game, v.Id));
            if (Button(ui, 224f, 588f, 170f, 34f, "DIAGNOSTICS")) { _game.Screen = GameScreen.Diagnostics; }
            if (Button(ui, 404f, 588f, 170f, 34f, "ENGINE BAY")) { _game.Screen = GameScreen.Engine; }
            if (Button(ui, 584f, 588f, 160f, 34f, "BACK")) { _game.Screen = GameScreen.Workshop; }

            // Right column: component list and selected details.
            UiWidgets.Panel(ui, 788f, 76f, 478f, 560f, Theme, false, true);
            Label(ui, "COMPONENTS", 804f, 90f, Theme.Accent, 0.95f);
            List<VehicleComponent> comps = v.Components;
            if (comps.Count > 0)
            {
                if (string.IsNullOrEmpty(_game.SelectedComponentTemplateId))
                {
                    _componentIndex = Math.Max(0, Math.Min(comps.Count - 1, _componentIndex));
                    _game.SelectedComponentTemplateId = comps[_componentIndex].TemplateId;
                }
                else
                {
                    for (int i = 0; i < comps.Count; i++) if (comps[i].TemplateId == _game.SelectedComponentTemplateId) { _componentIndex = i; break; }
                }
                int start = Math.Max(0, Math.Min(Math.Max(0, comps.Count - 13), _componentIndex - 6));
                for (int row = 0; row < 13 && start + row < comps.Count; row++)
                {
                    VehicleComponent c = comps[start + row];
                    bool sel = c.TemplateId == _game.SelectedComponentTemplateId;
                    float ry = 118f + row * 31f;
                    if (Card(ui, 802f, ry, 450f, 28f, sel))
                    {
                        _componentIndex = start + row;
                        _game.SelectedComponentTemplateId = c.TemplateId;
                        _game.SelectedToolId = DisassemblySystem.DefaultToolFor(v, c, DisassemblySystem.NextActions(_game, v, c).Count > 0 ? DisassemblySystem.NextActions(_game, v, c)[0] : "inspect");
                    }
                    UiWidgets.ProgressBar(ui, 802f, ry + 21f, 450f, 5f, c.Condition / 100f, c.Condition < 45f ? Theme.Negative : Theme.Accent, Theme);
                    Label(ui, c.Name + (c.Installed ? "" : "  [REMOVED]"), 810f, ry + 5f, sel ? Theme.SelectedText : Theme.Text, 0.68f);
                    Label(ui, (int)c.Condition + "%", 1240f, ry + 5f, c.Condition < 45f ? Theme.Negative : Theme.Positive, 0.68f, UiTextAlign.Right);
                }
                VehicleComponent selected = v.FindComponent(_game.SelectedComponentTemplateId);
                if (selected != null)
                {
                    float dy = 532f;
                    Label(ui, selected.Name + "  •  " + T(selected.Subsystem.ToString()), 804f, dy, Theme.Accent, 0.82f);
                    Label(ui, T("COND") + " " + (int)selected.Condition + "%  " + T("WEAR") + " " + (int)selected.Wear + "%  " + T("DIRT") + " " + (int)selected.Dirt + "%  " + T("CORROSION") + " " + (int)selected.Corrosion + "%", 804f, dy + 26f, Theme.Text, 0.66f);
                    Label(ui, T("DAMAGE") + " " + (int)selected.Damage + "%  " + T("QUALITY") + " " + (int)selected.Quality + "%  " + T("RELIABILITY") + " " + (int)selected.Reliability + "%  " + T("PRICE") + " $" + (int)selected.Price, 804f, dy + 48f, Theme.Text, 0.66f);
                    List<string> next = DisassemblySystem.NextActions(_game, v, selected);
                    Label(ui, T("NEXT") + ": " + (next.Count > 0 ? T(ActionName(next[0])) : T("NONE")), 804f, dy + 70f, Theme.AccentSoft, 0.68f);
                }
            }
            Label(ui, "A/D change view  •  W/S select component  •  ESC back", 394f, 668f, Theme.MutedText, 0.72f, UiTextAlign.Center);
        }

        /// <summary>
        /// Fluids the short using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The string</returns>
        private static string FluidShort(FluidKind kind)
        {
            switch (kind)
            {
                case FluidKind.EngineOil: return "OIL";
                case FluidKind.Coolant: return "COOLANT";
                case FluidKind.BrakeFluid: return "BRAKE";
                case FluidKind.PowerSteering: return "STEER";
                case FluidKind.TransmissionOil: return "TRANS";
                default: return "FUEL";
            }
        }

        /// <summary>
        /// Actions the name using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        /// <returns>The string</returns>
        private static string ActionName(string action)
        {
            switch (action)
            {
                case "disconnect_negative": return "DISCONNECT NEGATIVE";
                case "disconnect_positive": return "DISCONNECT POSITIVE";
                case "connect_negative": return "CONNECT NEGATIVE";
                case "connect_positive": return "CONNECT POSITIVE";
                case "remove_fasteners": return "REMOVE FASTENERS";
                case "attach_fasteners": return "TORQUE FASTENERS";
                case "disconnect": return "DISCONNECT";
                case "connect": return "CONNECT";
                case "extract": return "EXTRACT";
                case "install": return "INSTALL";
                default: return action.ToUpperInvariant();
            }
        }
    }
}
