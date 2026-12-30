// --------------------------------------------------------------------------
//  File:CircuitDirector.Render.cs
//  Alis: CIRCUIT MASTER - menu, options, challenge, tutorial and library screens
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The circuit director class
    /// </summary>
    public sealed partial class CircuitDirector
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
            ui.Rect(0f, 0f, CircuitMasterGame.DesignWidth, CircuitMasterGame.DesignHeight, new Color(5, 8, 14, 255));
            switch (_game.Screen)
            {
                case GameScreen.MainMenu: DrawMainMenu(ui); break;
                case GameScreen.Editor: DrawEditor(ui); break;
                case GameScreen.Challenges: DrawChallengesScreen(ui); break;
                case GameScreen.Tutorials: DrawTutorialsScreen(ui); break;
                case GameScreen.CircuitLibrary: DrawLibraryScreen(ui); break;
                case GameScreen.Options: DrawOptionsScreen(ui); break;
                case GameScreen.SaveSlots: DrawSaveSlotsScreen(ui); break;
                case GameScreen.Credits: DrawCreditsScreen(ui); break;
            }
            if (_game.StatusTimer > 0f && !string.IsNullOrEmpty(_game.StatusMessage) && _game.Screen != GameScreen.Editor)
                DrawStatusToast(ui);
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
        /// <param name="playClick">The play click</param>
        /// <returns>The bool</returns>
        private bool Button(UiBatch ui, float x, float y, float w, float h, string label, bool selected = false,
            bool enabled = true, float scale = 0.7f, bool playClick = true)
        {
            bool hover = !_blockUiInput && Hover(x, y, w, h);
            UiWidgets.Button(ui, x, y, w, h, T(label), selected, hover && enabled, Theme, Math.Max(0.62f, scale), enabled);
            if (enabled && hover && _leftPressed && !_blockUiInput)
            {
                _leftPressed = false;
                if (playClick) Sfx("sfx_click.wav");
                return true;
            }
            return false;
        }

        /// <summary>
        /// Raws the button using the specified ui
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
        /// <param name="playClick">The play click</param>
        /// <returns>The bool</returns>
        private bool RawButton(UiBatch ui, float x, float y, float w, float h, string label, bool selected = false,
            bool enabled = true, float scale = 0.66f, bool playClick = true)
        {
            bool hover = !_blockUiInput && Hover(x, y, w, h);
            UiWidgets.Button(ui, x, y, w, h, label, selected, hover && enabled, Theme, Math.Max(0.62f, scale), enabled);
            if (enabled && hover && _leftPressed && !_blockUiInput)
            {
                _leftPressed = false;
                if (playClick) Sfx("sfx_click.wav");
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
        /// <param name="enabled">The enabled</param>
        /// <returns>The bool</returns>
        private bool Card(UiBatch ui, float x, float y, float w, float h, bool selected, bool enabled = true)
        {
            bool hover = !_blockUiInput && Hover(x, y, w, h);
            UiWidgets.Panel(ui, x, y, w, h, Theme, selected || hover, false);
            if (enabled && hover && _leftPressed && !_blockUiInput)
            {
                _leftPressed = false;
                Sfx("sfx_click.wav");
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
        private void Label(UiBatch ui, string text, float x, float y, Color color, float scale = 0.7f,
            UiTextAlign align = UiTextAlign.Left, bool translate = true)
        {
            ui.Text(translate ? T(text) : text, x, y, color, Math.Max(0.62f, scale), align);
        }

        /// <summary>
        /// Moneys the color using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The color</returns>
        private static Color MoneyColor(int value) => value >= 0 ? new Color(112, 236, 162, 255) : new Color(255, 106, 116, 255);

        /// <summary>
        /// Draws the backdrop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="imageName">The image name</param>
        /// <param name="dim">The dim</param>
        private void DrawBackdrop(UiBatch ui, string imageName, int dim = 170)
        {
            Image bg = GetImage(imageName);
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, CircuitMasterGame.DesignWidth, CircuitMasterGame.DesignHeight);
            else ui.Rect(0f, 0f, CircuitMasterGame.DesignWidth, CircuitMasterGame.DesignHeight, new Color(10, 16, 26, 255));
            if (dim > 0) UiWidgets.ModalScrim(ui, CircuitMasterGame.DesignWidth, CircuitMasterGame.DesignHeight, dim, new Color(3, 6, 12, 255));
        }

        /// <summary>
        /// Wraps the text using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="scale">The scale</param>
        /// <param name="maxWidth">The max width</param>
        /// <returns>The lines</returns>
        private static List<string> WrapText(string text, float scale, float maxWidth)
        {
            List<string> lines = new List<string>();
            if (string.IsNullOrEmpty(text)) return lines;
            string[] paragraphs = text.Split('\n');
            foreach (string para in paragraphs)
            {
                if (para.Length == 0) { lines.Add(string.Empty); continue; }
                string[] words = para.Split(' ');
                string current = string.Empty;
                foreach (string word in words)
                {
                    string candidate = current.Length == 0 ? word : current + " " + word;
                    if (BitmapFont.MeasureWidth(candidate, scale) <= maxWidth)
                    {
                        current = candidate;
                    }
                    else
                    {
                        if (current.Length > 0) lines.Add(current);
                        current = word;
                    }
                }
                if (current.Length > 0) lines.Add(current);
            }
            return lines;
        }

        /// <summary>
        /// Draws the wrapped using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="text">The text</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="maxWidth">The max width</param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        /// <param name="maxLines">The max lines</param>
        /// <param name="translate">The translate</param>
        private void DrawWrapped(UiBatch ui, string text, float x, float y, float maxWidth, Color color, float scale, int maxLines = 8, bool translate = true)
        {
            string input = translate ? T(text) : text;
            List<string> lines = WrapText(input, scale, maxWidth);
            for (int i = 0; i < lines.Count && i < maxLines; i++)
            {
                ui.Text(lines[i], x, y + i * (BitmapFont.LineHeight * scale + 4f), color, scale);
            }
        }

        /// <summary>
        /// Draws the status toast using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawStatusToast(UiBatch ui)
        {
            string msg = T(_game.StatusMessage);
            float w = Math.Min(920f, 80f + BitmapFont.MeasureWidth(msg, 0.72f));
            float x = 640f - w * 0.5f;
            float y = _game.Screen == GameScreen.Editor ? 592f : 660f;
            UiWidgets.Panel(ui, x, y, w, 32f, Theme, true, true);
            Label(ui, msg, 640f, y + 8f, Theme.SelectedText, 0.72f, UiTextAlign.Center, false);
        }

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            DrawBackdrop(ui, "menu_bg.bmp", 90);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 38f, 48f, 136f, 136f);
            Label(ui, "CIRCUIT MASTER", 196f, 54f, Theme.Accent, 2.35f);
            Label(ui, "ADVANCED ELECTRONICS & AUTOMATION SIMULATOR", 200f, 108f, Theme.SelectedText, 0.95f);
            Label(ui, "Design. Wire. Simulate. Measure. Automate.", 200f, 142f, Theme.MutedText, 0.82f);

            UiWidgets.Panel(ui, 70f, 206f, 500f, 286f, Theme, false, true);
            Label(ui, "DIGITAL LAB WORKBENCH", 92f, 222f, Theme.AccentSoft, 0.86f);
            DrawWrapped(ui, "Build real circuits on a professional schematic workbench: logic gates, clocks, flip-flops, counters, registers, buses, memory, ALUs and industrial automation.", 92f, 252f, 456f, Theme.Text, 0.72f, 5);
            Label(ui, "• Reusable event-driven digital simulation engine", 92f, 370f, Theme.Accent, 0.7f);
            Label(ui, "• Multi-segment wires, buses, subcircuits and undo/redo", 92f, 392f, Theme.Accent, 0.7f);
            Label(ui, "• Multimeter, logic analyzer, oscilloscope and signal generator", 92f, 414f, Theme.Accent, 0.7f);
            Label(ui, "• 26 behavioral challenges and interactive tutorials", 92f, 436f, Theme.Accent, 0.7f);
            Label(ui, "F8: English / Español / Français     F5: Save     F9: Load     F11: Fullscreen", 320f, 512f, Theme.MutedText, 0.68f, UiTextAlign.Center);

            float mx = 870f, my = 188f, mw = 338f;
            UiWidgets.Panel(ui, mx, my, mw, 446f, Theme, false, true);
            for (int i = 0; i < MenuItems.Length; i++)
            {
                bool disabled = i == 0 && !_game.HasAnySavedProject();
                if (Button(ui, mx + 20f, my + 18f + i * 44f, mw - 40f, 36f, MenuItems[i], _menuIndex == i, !disabled, 0.84f, false))
                {
                    _menuIndex = i;
                    ActivateMenuItem(i);
                }
            }
            Label(ui, "UP/DOWN SELECT   ENTER CONFIRM   ESC EXIT", 640f, 666f, Theme.MutedText, 0.74f, UiTextAlign.Center);
            Label(ui, "Project save slots: " + _game.SaveDirectory, 70f, 686f, new Color(92, 112, 138, 255), 0.58f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the credits screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCreditsScreen(UiBatch ui)
        {
            DrawBackdrop(ui, "menu_bg.bmp", 210);
            float x = 260f, y = 96f, w = 760f, h = 528f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            Label(ui, "CIRCUIT MASTER", 640f, y + 24f, Theme.Accent, 1.7f, UiTextAlign.Center, false);
            Label(ui, "ADVANCED ELECTRONICS & AUTOMATION SIMULATOR", 640f, y + 66f, Theme.MutedText, 0.9f, UiTextAlign.Center);
            string[] lines =
            {
                "An interactive digital electronics laboratory and circuit editor built with ALIS.",
                "Reusable event-driven simulator: logic states LOW / HIGH / UNKNOWN / HIGH-Z,",
                "propagation delays, combinational cycles, clocks, flip-flops, counters,",
                "registers, memory, buses, subcircuit hierarchy and automation.",
                "Working instruments: multimeter, logic analyzer, oscilloscope and signal generator.",
                "Original procedural artwork, component icons, PCB backdrops and synthesized audio.",
                "Lead developer: Pablo Perdomo Falcón",
                "No external game engines or third-party art were used."
            };
            for (int i = 0; i < lines.Length; i++)
                Label(ui, lines[i], 640f, y + 116f + i * 34f, i == 6 ? Theme.AccentSoft : Theme.Text, 0.76f, UiTextAlign.Center, false);
            if (Button(ui, 470f, y + h - 56f, 340f, 38f, "BACK")) _game.Screen = _creditsReturnScreen;
        }

        /// <summary>
        /// Draws the options screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawOptionsScreen(UiBatch ui)
        {
            DrawBackdrop(ui, "menu_bg.bmp", 200);
            float x = 250f, y = 58f, w = 780f, h = 604f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            Label(ui, "OPTIONS", 640f, y + 18f, Theme.Accent, 1.5f, UiTextAlign.Center);
            float row = y + 76f;
            Label(ui, T("MASTER VOLUME") + ": " + (int)Math.Round(_volume) + "%", x + 40f, row, Theme.Text, 0.86f);
            if (Button(ui, x + 430f, row - 4f, 70f, 30f, "-")) { _volume = Math.Max(0f, _volume - 5f); _game.Settings.MasterVolume = _volume; ApplyAmbienceVolume(); }
            if (Button(ui, x + 510f, row - 4f, 70f, 30f, "+")) { _volume = Math.Min(100f, _volume + 5f); _game.Settings.MasterVolume = _volume; ApplyAmbienceVolume(); }
            row += 44f;
            Label(ui, T("SOUND") + ": " + T(_soundEnabled ? "ON" : "OFF"), x + 40f, row, Theme.Text, 0.86f);
            if (Button(ui, x + 430f, row - 4f, 150f, 30f, _soundEnabled ? "SOUND: ON" : "SOUND: OFF"))
            { _soundEnabled = !_soundEnabled; _game.Settings.SoundEnabled = _soundEnabled; ApplyAmbienceVolume(); }
            row += 44f;
            Label(ui, T("SIMULATION SPEED") + ": " + _game.Settings.SimulationSpeed.ToString("0.00", CultureInfo.InvariantCulture) + "x", x + 40f, row, Theme.Text, 0.86f);
            if (Button(ui, x + 430f, row - 4f, 70f, 30f, "-")) { _game.SetSimulationSpeed(_game.Settings.SimulationSpeed - 0.25f); }
            if (Button(ui, x + 510f, row - 4f, 70f, 30f, "+")) { _game.SetSimulationSpeed(_game.Settings.SimulationSpeed + 0.25f); }
            row += 44f;
            Label(ui, T("GRID SIZE") + ": " + _game.Settings.GridSize + " px", x + 40f, row, Theme.Text, 0.86f);
            if (Button(ui, x + 430f, row - 4f, 70f, 30f, "-")) { _game.Settings.GridSize = Math.Max(8, _game.Settings.GridSize - 4); _game.ApplyUserSettings(); }
            if (Button(ui, x + 510f, row - 4f, 70f, 30f, "+")) { _game.Settings.GridSize = Math.Min(64, _game.Settings.GridSize + 4); _game.ApplyUserSettings(); }
            row += 48f;
            ToggleOption(ui, "SHOW GRID", ref _game.Settings.ShowGrid, x + 40f, ref row);
            ToggleOption(ui, "SHOW SIGNALS", ref _game.Settings.ShowSignals, x + 40f, ref row);
            ToggleOption(ui, "SHOW LABELS", ref _game.Settings.ShowLabels, x + 40f, ref row);
            ToggleOption(ui, "SHOW DIAGNOSTICS", ref _game.Settings.ShowDiagnostics, x + 40f, ref row);
            _game.ApplyUserSettings();
            Label(ui, T("LANGUAGE") + ": " + SampleLocalization.CurrentLanguageName + "  (" + T("F8 TO CHANGE") + ")", x + 40f, row + 6f, Theme.AccentSoft, 0.8f);
            Label(ui, T("SAVE DIRECTORY") + ": " + _game.SaveDirectory, x + 40f, row + 34f, new Color(120, 144, 170, 255), 0.6f, UiTextAlign.Left, false);
            if (Button(ui, x + 40f, y + h - 50f, 260f, 34f, "SAVE SETTINGS"))
            {
                _game.SaveProgress();
                GameShow("Settings saved.");
            }
            if (Button(ui, x + w - 300f, y + h - 50f, 260f, 34f, "BACK"))
            {
                _game.SaveProgress();
                _game.Screen = _optionsReturnScreen;
            }
        }

        /// <summary>
        /// Toggles the option using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="row">The row</param>
        private void ToggleOption(UiBatch ui, string label, ref bool value, float x, ref float row)
        {
            Label(ui, label + ": " + T(value ? "ON" : "OFF"), x, row, Theme.Text, 0.86f);
            if (Button(ui, x + 390f, row - 4f, 150f, 30f, value ? "TOGGLE: ON" : "TOGGLE: OFF"))
            {
                value = !value;
                _game.ApplyUserSettings();
            }
            row += 40f;
        }

        /// <summary>
        /// Games the show using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        private void GameShow(string message)
        {
            _game.ShowStatus(message);
        }

        /// <summary>
        /// Draws the save slots screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSaveSlotsScreen(UiBatch ui)
        {
            DrawBackdrop(ui, "menu_bg.bmp", 200);
            float x = 280f, y = 74f, w = 720f, h = 572f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            Label(ui, "PROJECT SAVE SLOTS", 640f, y + 18f, Theme.Accent, 1.35f, UiTextAlign.Center);
            Label(ui, "Save the current project or load a validated project file.", 640f, y + 54f, Theme.MutedText, 0.76f, UiTextAlign.Center);
            List<ProjectSlotInfo> slots = SaveManager.ListSlots(_game.SaveDirectory, 3);
            for (int i = 0; i < slots.Count; i++)
            {
                ProjectSlotInfo info = slots[i];
                float sy = y + 88f + i * 126f;
                UiWidgets.Panel(ui, x + 24f, sy, w - 48f, 110f, Theme, _selectedSlotIndex == info.Slot, false);
                Label(ui, "SLOT " + info.Slot, x + 40f, sy + 10f, Theme.Accent, 0.86f);
                if (info.Valid)
                {
                    Label(ui, info.Name, x + 40f, sy + 34f, Theme.SelectedText, 0.86f, UiTextAlign.Left, false);
                    Label(ui, T("COMPONENTS") + " " + info.ComponentCount + "   " + T("WIRES") + " " + info.WireCount + "   " + T("SUBCIRCUITS") + " " + info.SubcircuitCount,
                        x + 40f, sy + 60f, Theme.MutedText, 0.66f);
                    Label(ui, info.Modified.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), x + 40f, sy + 82f, Theme.MutedText, 0.62f, UiTextAlign.Left, false);
                }
                else Label(ui, info.Error == "Empty" ? "Empty slot" : info.Error, x + 40f, sy + 42f, info.Error == "Empty" ? Theme.MutedText : Theme.Negative, 0.74f);
                if (Button(ui, x + w - 262f, sy + 32f, 104f, 36f, "LOAD", false, info.Valid))
                {
                    if (_game.LoadFromSlot(info.Slot, out _)) { _needsFit = true; Sfx("sfx_confirm.wav"); }
                    else Sfx("sfx_error.wav");
                }
                if (Button(ui, x + w - 148f, sy + 32f, 104f, 36f, "SAVE", false, true))
                {
                    if (_game.SaveToSlot(info.Slot, out _)) Sfx("sfx_confirm.wav");
                    else Sfx("sfx_error.wav");
                }
            }
            if (Button(ui, 470f, y + h - 50f, 340f, 36f, "BACK")) _game.Screen = _saveReturnScreen;
        }

        /// <summary>
        /// Draws the challenges screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawChallengesScreen(UiBatch ui)
        {
            DrawBackdrop(ui, "menu_bg.bmp", 190);
            Label(ui, "CHALLENGES", 40f, 30f, Theme.Accent, 1.7f);
            Label(ui, "Build circuits that pass complete behavioral tests across input combinations and time.", 40f, 68f, Theme.MutedText, 0.78f);
            for (int level = 1; level <= 5; level++)
            {
                if (Button(ui, 40f + (level - 1) * 184f, 102f, 170f, 34f, "LEVEL " + level + "  " + T(LevelName((ChallengeLevel)level)), _challengeLevel == level, true, 0.72f))
                {
                    _challengeLevel = level;
                    _selectedChallengeIndex = 0;
                }
            }
            IReadOnlyList<ChallengeDefinition> list = ChallengeSystem.ForLevel((ChallengeLevel)_challengeLevel);
            UiWidgets.Panel(ui, 32f, 152f, 478f, 514f, Theme, false, true);
            Label(ui, "LEVEL " + _challengeLevel + " TASKS", 48f, 166f, Theme.AccentSoft, 0.88f);
            for (int i = 0; i < list.Count; i++)
            {
                ChallengeDefinition def = list[i];
                float cy = 198f + i * 88f;
                bool selected = i == Math.Max(0, Math.Min(list.Count - 1, _selectedChallengeIndex));
                if (Card(ui, 44f, cy, 452f, 80f, selected))
                {
                    _selectedChallengeIndex = i;
                }
                int best = _game.Progress.GetChallengeScore(def.Id);
                Label(ui, def.Title, 58f, cy + 10f, selected ? Theme.SelectedText : Theme.Text, 0.82f, UiTextAlign.Left, false);
                Label(ui, best > 0 ? T("COMPLETED") + "  •  " + T("BEST SCORE") + " " + best : T("NOT COMPLETED"),
                    58f, cy + 38f, best > 0 ? Theme.Positive : Theme.MutedText, 0.68f, UiTextAlign.Left, false);
                Label(ui, T("MAX") + " " + def.MaxComponents + "  " + T("IDEAL") + " " + def.IdealComponents, 58f, cy + 58f, Theme.AccentSoft, 0.62f, UiTextAlign.Left, false);
            }
            UiWidgets.Panel(ui, 526f, 152f, 722f, 514f, Theme, false, true);
            ChallengeDefinition current = list.Count > 0 ? list[Math.Max(0, Math.Min(list.Count - 1, _selectedChallengeIndex))] : null;
            if (current != null)
            {
                Label(ui, current.Title, 548f, 170f, Theme.Accent, 1.15f, UiTextAlign.Left, false);
                Label(ui, T("OBJECTIVE"), 548f, 210f, Theme.AccentSoft, 0.8f);
                DrawWrapped(ui, current.Objective, 548f, 236f, 670f, Theme.Text, 0.74f, 4, false);
                Label(ui, T("DESCRIPTION"), 548f, 314f, Theme.AccentSoft, 0.8f);
                DrawWrapped(ui, current.Description, 548f, 340f, 670f, Theme.Text, 0.74f, 3, false);
                Label(ui, T("HINT"), 548f, 412f, Theme.AccentSoft, 0.8f);
                DrawWrapped(ui, current.Hint, 548f, 438f, 670f, Theme.MutedText, 0.7f, 3, false);
                Label(ui, T("ALLOWED COMPONENTS") + ": " + AllowedSummary(current), 548f, 514f, Theme.Accent, 0.68f, UiTextAlign.Left, false);
                if (Button(ui, 548f, 566f, 280f, 42f, "START CHALLENGE", true, true, 0.86f))
                {
                    _game.StartChallenge(current);
                    _needsFit = true;
                    _placing = false;
                    _wireStartTerminal = string.Empty;
                    Sfx("sfx_confirm.wav");
                }
                if (Button(ui, 842f, 566f, 260f, 42f, "BACK TO MENU", false, true, 0.82f)) _game.Screen = GameScreen.MainMenu;
            }
            Label(ui, "UP/DOWN select   ENTER start   ESC menu", 640f, 684f, Theme.MutedText, 0.72f, UiTextAlign.Center);
        }

        /// <summary>
        /// Levels the name using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>The string</returns>
        private static string LevelName(ChallengeLevel level)
        {
            switch (level)
            {
                case ChallengeLevel.Fundamentals: return "FUNDAMENTALS";
                case ChallengeLevel.Combinational: return "COMBINATIONAL";
                case ChallengeLevel.Sequential: return "SEQUENTIAL";
                case ChallengeLevel.Complex: return "COMPLEX";
                default: return "AUTOMATION";
            }
        }

        /// <summary>
        /// Alloweds the summary using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <returns>The text</returns>
        private static string AllowedSummary(ChallengeDefinition def)
        {
            if (def.AllowedKinds == null || def.AllowedKinds.Count == 0) return "All";
            List<string> names = new List<string>();
            foreach (ComponentKind kind in def.AllowedKinds)
            {
                ComponentCatalogEntry entry = ComponentCatalog.Get(kind);
                names.Add(entry != null ? entry.Name : kind.ToString());
            }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            string text = string.Join(", ", names);
            if (text.Length > 88) text = text.Substring(0, 85) + "...";
            return text;
        }

        /// <summary>
        /// Draws the tutorials screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTutorialsScreen(UiBatch ui)
        {
            DrawBackdrop(ui, "menu_bg.bmp", 190);
            Label(ui, "INTERACTIVE TUTORIALS", 40f, 30f, Theme.Accent, 1.6f);
            Label(ui, "Guided circuit labs that verify each step while you place parts, wire and test.", 40f, 68f, Theme.MutedText, 0.78f);
            UiWidgets.Panel(ui, 32f, 106f, 398f, 548f, Theme, false, true);
            for (int i = 0; i < TutorialSystem.All.Count; i++)
            {
                TutorialDefinition def = TutorialSystem.All[i];
                float y = 130f + i * 128f;
                bool selected = i == _selectedTutorialIndex;
                if (Card(ui, 44f, y, 374f, 112f, selected)) _selectedTutorialIndex = i;
                bool done = _game.Progress.IsTutorialCompleted(def.Id);
                Label(ui, def.Title, 58f, y + 12f, selected ? Theme.SelectedText : Theme.Text, 0.9f, UiTextAlign.Left, false);
                DrawWrapped(ui, def.Description, 58f, y + 38f, 340f, Theme.MutedText, 0.66f, 2, false);
                Label(ui, done ? T("COMPLETED") : def.Steps.Count + " " + T("STEPS"), 58f, y + 84f, done ? Theme.Positive : Theme.AccentSoft, 0.68f, UiTextAlign.Left, false);
            }
            UiWidgets.Panel(ui, 454f, 106f, 794f, 548f, Theme, false, true);
            TutorialDefinition current = TutorialSystem.All[Math.Max(0, Math.Min(TutorialSystem.All.Count - 1, _selectedTutorialIndex))];
            Label(ui, current.Title, 476f, 126f, Theme.Accent, 1.2f, UiTextAlign.Left, false);
            DrawWrapped(ui, current.Description, 476f, 160f, 744f, Theme.Text, 0.76f, 2, false);
            Label(ui, T("STEPS"), 476f, 208f, Theme.AccentSoft, 0.84f);
            for (int i = 0; i < current.Steps.Count; i++)
            {
                float sy = 236f + i * 44f;
                UiWidgets.Chip(ui, 476f, sy, 28f, 26f, (i + 1).ToString(), Theme, Theme.Accent, 0.7f);
                DrawWrapped(ui, current.Steps[i].Title + " - " + current.Steps[i].Instruction, 514f, sy, 704f, Theme.Text, 0.66f, 2, false);
            }
            if (Button(ui, 476f, 592f, 280f, 42f, "START TUTORIAL", true, true, 0.86f))
            {
                _game.StartTutorial(current);
                _needsFit = true;
                _placing = false;
                _wireStartTerminal = string.Empty;
                Sfx("sfx_confirm.wav");
            }
            if (Button(ui, 770f, 592f, 220f, 42f, "BACK TO MENU", false, true, 0.8f)) _game.Screen = GameScreen.MainMenu;
            if (Button(ui, 1004f, 592f, 220f, 42f, "CIRCUIT LIBRARY", false, true, 0.8f)) _game.Screen = GameScreen.CircuitLibrary;
        }

        /// <summary>
        /// Draws the library screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLibraryScreen(UiBatch ui)
        {
            DrawBackdrop(ui, "menu_bg.bmp", 190);
            Label(ui, "CIRCUIT LIBRARY", 40f, 28f, Theme.Accent, 1.6f);
            Label(ui, "Ten preloaded sandbox designs ready to inspect, modify and measure.", 40f, 66f, Theme.MutedText, 0.78f);
            IReadOnlyList<ExampleCircuitInfo> list = ExampleCircuits.All;
            for (int i = 0; i < list.Count; i++)
            {
                int col = i % 2, row = i / 2;
                float x = 40f + col * 610f;
                float y = 104f + row * 106f;
                bool selected = i == _selectedLibraryIndex;
                if (Card(ui, x, y, 592f, 94f, selected)) _selectedLibraryIndex = i;
                Label(ui, list[i].Name, x + 18f, y + 12f, selected ? Theme.SelectedText : Theme.Accent, 0.94f, UiTextAlign.Left, false);
                DrawWrapped(ui, list[i].Description, x + 18f, y + 40f, 420f, Theme.Text, 0.68f, 2, false);
                Label(ui, T(list[i].Difficulty), x + 568f, y + 14f, Theme.AccentSoft, 0.68f, UiTextAlign.Right, false);
            }
            ExampleCircuitInfo current = list[Math.Max(0, Math.Min(list.Count - 1, _selectedLibraryIndex))];
            if (Button(ui, 908f, 54f, 326f, 38f, "LOAD SELECTED", true, true, 0.82f))
            {
                _game.LoadExample(current.Id);
                _needsFit = true;
                Sfx("sfx_confirm.wav");
            }
            Label(ui, "ARROWS/WASD select   ENTER load   ESC menu", 640f, 690f, Theme.MutedText, 0.72f, UiTextAlign.Center);
            if (Button(ui, 40f, 690f, 190f, 28f, "BACK TO MENU", false, true, 0.68f)) _game.Screen = GameScreen.MainMenu;
        }
    }
}
