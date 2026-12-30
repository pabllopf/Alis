// --------------------------------------------------------------------------
//  File:BreakoutDirector.Render.cs
//  Alis: BREAKOUT ULTIMATE ARCADE EDITION - menus, records, options and result screens
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.Breakout
{
    /// <summary>
    /// The breakout director class
    /// </summary>
    public sealed partial class BreakoutDirector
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
            ui.Rect(0f, 0f, 1280f, 720f, new Color(4, 5, 14, 255));
            _blockUiInput = _game.Screen == BreakoutScreen.Paused || _game.Screen == BreakoutScreen.Victory || _game.Screen == BreakoutScreen.GameOver;
            switch (_game.Screen)
            {
                case BreakoutScreen.MainMenu: DrawMainMenu(ui); break;
                case BreakoutScreen.ModeSelect: DrawModeSelect(ui); break;
                case BreakoutScreen.LevelSelect: DrawLevelSelect(ui); break;
                case BreakoutScreen.ChallengeSelect: DrawChallengeSelect(ui); break;
                case BreakoutScreen.Records: DrawRecords(ui); break;
                case BreakoutScreen.Options: DrawOptions(ui); break;
                case BreakoutScreen.Playing: DrawPlayfieldScreen(ui); break;
                case BreakoutScreen.Paused: DrawPlayfieldScreen(ui); DrawPauseOverlay(ui); break;
                case BreakoutScreen.Victory: DrawPlayfieldScreen(ui); DrawVictoryOverlay(ui); break;
                case BreakoutScreen.GameOver: DrawPlayfieldScreen(ui); DrawGameOverOverlay(ui); break;
            }
            if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText)) DrawToast(ui);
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
            bool hover = !_blockUiInput && Hover(x, y, w, h);
            UiWidgets.Button(ui, x, y, w, h, T(label), selected, hover && enabled, Theme, Math.Max(0.62f, scale), enabled && !_blockUiInput);
            if (enabled && hover && _leftPressed && !_blockUiInput)
            {
                _leftPressed = false;
                Sfx("sfx_toggle.wav", 0.65f);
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
        /// <returns>The bool</returns>
        private bool RawButton(UiBatch ui, float x, float y, float w, float h, string label, bool selected = false,
            bool enabled = true, float scale = 0.68f)
        {
            bool hover = !_blockUiInput && Hover(x, y, w, h);
            UiWidgets.Button(ui, x, y, w, h, label, selected, hover && enabled, Theme, Math.Max(0.62f, scale), enabled && !_blockUiInput);
            if (enabled && hover && _leftPressed && !_blockUiInput)
            {
                _leftPressed = false;
                Sfx("sfx_toggle.wav", 0.65f);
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
            bool hover = !_blockUiInput && Hover(x, y, w, h);
            UiWidgets.Panel(ui, x, y, w, h, Theme, selected || hover, false);
            if (hover && _leftPressed && !_blockUiInput)
            {
                _leftPressed = false;
                Sfx("sfx_toggle.wav", 0.6f);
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
            ui.Text(translate ? T(text) : text, x, y, color, Math.Max(0.62f, scale), align);
        }

        /// <summary>
        /// Draws the backdrop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="imageName">The image name</param>
        /// <param name="dim">The dim</param>
        private void DrawBackdrop(UiBatch ui, string imageName, int dim = 108)
        {
            Image bg = GetImage(imageName);
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, 1280f, 720f);
            else ui.Rect(0f, 0f, 1280f, 720f, new Color(8, 9, 24, 255));
            if (dim > 0) UiWidgets.ModalScrim(ui, 1280f, 720f, dim, new Color(3, 4, 14, 255));
        }

        /// <summary>
        /// Draws the toast using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawToast(UiBatch ui)
        {
            float w = Math.Min(760f, 60f + BitmapFont.MeasureWidth(T(_toastText), 0.72f));
            float x = 640f - w * 0.5f, y = 668f;
            UiWidgets.Panel(ui, x, y, w, 34f, Theme, true, true);
            Label(ui, _toastText, 640f, y + 9f, Theme.SelectedText, 0.72f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the decorative playfield using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="alphaScale">The alpha scale</param>
        private void DrawDecorativePlayfield(UiBatch ui, float alphaScale = 1f)
        {
            // Decorative bricks, ball and paddle on menu screens.
            ColorRgba[] cols = { new ColorRgba(255, 82, 148), new ColorRgba(255, 190, 72), new ColorRgba(112, 240, 156), new ColorRgba(78, 214, 255), new ColorRgba(172, 128, 255) };
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    if ((r * 3 + c * 2) % 11 == 0) continue;
                    float x = 780f + c * 58f + (float)Math.Sin(_time * 0.7f + r + c) * 2f;
                    float y = 118f + r * 34f + (float)Math.Sin(_time * 0.9f + c * 0.6f) * 3f;
                    ColorRgba col = cols[(r + c) % cols.Length];
                    ui.Rect(x + 3f, y + 4f, 50f, 22f, new Color(0, 0, 0, 110));
                    ui.Rect(x, y, 50f, 22f, new Color(col.R, col.G, col.B, (int)(230 * alphaScale)));
                    ui.Rect(x + 3f, y + 3f, 44f, 4f, new Color(255, 255, 255, (int)(110 * alphaScale)));
                    ui.Outline(x, y, 50f, 22f, 1.2f, new Color(255, 255, 255, (int)(60 * alphaScale)));
                }
            }
            float px = 800f + (float)Math.Sin(_time * 1.2f) * 90f;
            float py = 472f;
            ui.Rect(px - 68f, py - 12f, 136f, 34f, new Color(60, 200, 255, 42));
            ui.Rect(px - 64f, py - 8f, 128f, 16f, new Color(62, 198, 255, (int)(235 * alphaScale)));
            ui.Rect(px - 52f, py - 5f, 104f, 4f, new Color(228, 250, 255, (int)(200 * alphaScale)));
            float bx = 960f + (float)Math.Sin(_time * 1.9f) * 220f;
            float by = 300f + (float)Math.Abs((float)Math.Sin(_time * 1.4f)) * 140f;
            Image ball = GetImage("ball.bmp");
            if (ball != null) ui.Image(ball, bx - 20f, by - 20f, 40f, 40f, new Color(255, 255, 255, (int)(255 * alphaScale)));
            else ui.Rect(bx - 8f, by - 8f, 16f, 16f, new Color(255, 246, 210, 255));
        }

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            DrawBackdrop(ui, "Backgrounds/bg_neon.bmp", 80);
            DrawDecorativePlayfield(ui, 0.95f);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 40f, 38f, 128f, 128f);
            Label(ui, "BREAKOUT", 184f, 44f, Theme.Accent, 2.55f, UiTextAlign.Left, false);
            Label(ui, "ULTIMATE ARCADE EDITION", 190f, 106f, Theme.AccentSoft, 1.02f, UiTextAlign.Left, false);
            Label(ui, "SMASH BRICKS  •  CHAIN COMBOS  •  BUILD RECORDS", 190f, 140f, Theme.MutedText, 0.76f, UiTextAlign.Left, false);

            UiWidgets.Panel(ui, 60f, 196f, 480f, 336f, Theme, false, true);
            Label(ui, "ARCADE FEATURES", 82f, 212f, Theme.Accent, 0.86f);
            string[] features =
            {
                "• 30 designed levels across 10 formations with unique palettes",
                "• Classic, Time Attack, Survival, Hardcore, Endless and Challenges",
                "• 10 block types, 11 power-ups and 8 interactive obstacles",
                "• Precise sub-stepped ball physics with paddle angle control",
                "• Combo multipliers, persistent records and mouse or keyboard",
                "• Original arcade artwork, music and synthesized sound effects"
            };
            for (int i = 0; i < features.Length; i++)
                Label(ui, features[i], 82f, 244f + i * 34f, Theme.Text, 0.68f, UiTextAlign.Left, false);
            Label(ui, "F8: English / Español / Français    F11: Fullscreen", 82f, 494f, Theme.MutedText, 0.66f);
            float hx = 60f, hy = 552f, hw = 480f;
            UiWidgets.Panel(ui, hx, hy, hw, 140f, Theme, false, true);
            Label(ui, "CONTROLS", hx + 18f, hy + 12f, Theme.Accent, 0.78f);
            Label(ui, "Left / A  and  Right / D  move paddle", hx + 18f, hy + 38f, Theme.Text, 0.66f);
            Label(ui, "SPACE launch ball     F / UP fire laser", hx + 18f, hy + 62f, Theme.Text, 0.66f);
            Label(ui, "ESC pause     Mouse optional in playfield", hx + 18f, hy + 86f, Theme.Text, 0.66f);
            Label(ui, "Aim with the paddle edge to steer rebounds!", hx + 18f, hy + 110f, Theme.AccentSoft, 0.64f);

            float mx = 836f, my = 470f, mw = 390f;
            UiWidgets.Panel(ui, mx, my, mw, 408f, Theme, false, true);
            for (int i = 0; i < MenuItems.Length; i++)
            {
                bool disabled = i == 1 && !_game.HasContinue;
                if (Button(ui, mx + 22f, my + 18f + i * 45f, mw - 44f, 36f, MenuItems[i], _menuIndex == i, !disabled, 0.88f))
                {
                    _menuIndex = i;
                    ActivateMenuItem(i);
                }
            }
            Label(ui, "UP/DOWN SELECT   ENTER CONFIRM   ESC EXIT", 640f, 688f, Theme.MutedText, 0.72f, UiTextAlign.Center);
            Label(ui, "HIGH SCORE  " + _game.Records.HighScore.ToString("N0", CultureInfo.InvariantCulture), 1240f, 32f, Theme.AccentSoft, 0.8f, UiTextAlign.Right);
        }

        /// <summary>
        /// Modes the description using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        private static string ModeDescription(BreakoutMode mode)
        {
            switch (mode)
            {
                case BreakoutMode.Classic: return "Classic arcade campaign. 3 lives, 30 progressive levels and moderate power-ups.";
                case BreakoutMode.TimeAttack: return "Destroy as many bricks as possible before the 120-second clock runs out.";
                case BreakoutMode.Survival: return "Survive endless generated waves while new formations keep arriving.";
                case BreakoutMode.Hardcore: return "Only 1 life, faster balls, double score and very limited power-ups.";
                case BreakoutMode.Endless: return "Procedurally generated formations forever. How deep can you go?";
                default: return "Special rule sets: no-miss, time limits, score targets, launch limits and more.";
            }
        }

        /// <summary>
        /// Draws the mode select using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawModeSelect(UiBatch ui)
        {
            DrawBackdrop(ui, "Backgrounds/bg_void.bmp", 95);
            Label(ui, "GAME MODES", 56f, 34f, Theme.Accent, 1.75f);
            Label(ui, "Choose an arcade ruleset. Every mode has its own pace and scoring identity.", 56f, 76f, Theme.MutedText, 0.76f);
            string[] names = { "CLASSIC MODE", "TIME ATTACK", "SURVIVAL", "HARDCORE", "ENDLESS", "CHALLENGE MODE" };
            string[] desc =
            {
                "Traditional breakout experience with limited lives, progressive levels and balanced power-ups.",
                "Destroy as many bricks as possible against a 120-second timer. Clearing a wave adds time.",
                "Stay alive while new generated formations keep appearing every 12 seconds.",
                "One life, faster balls, double score multiplier and no excessive safety helpers.",
                "Progressive procedural formations until all lives are lost.",
                "Specific objectives: no life lost, time limits, score minimums and limited launches."
            };
            for (int i = 0; i < 6; i++)
            {
                int col = i % 2, row = i / 2;
                float x = 56f + col * 592f, y = 112f + row * 178f;
                bool selected = _selectedModeIndex == i;
                if (Card(ui, x, y, 572f, 158f, selected))
                {
                    _selectedModeIndex = i;
                    StartSelectedMode();
                }
                Label(ui, names[i], x + 20f, y + 14f, selected ? Theme.SelectedText : Theme.Accent, 0.98f, UiTextAlign.Left, true);
                DrawWrapped(ui, desc[i], x + 20f, y + 46f, 530f, Theme.Text, 0.68f, 3, true);
                if (i == 5)
                    Label(ui, T("COMPLETED") + " " + _game.Records.CompletedChallenges.Count + "/" + ChallengeDefinitions.All.Count, x + 20f, y + 126f, Theme.AccentSoft, 0.64f);
                else if (i == 0)
                    Label(ui, T("BEST LEVEL") + " " + _game.Records.BestLevel + "/30", x + 20f, y + 126f, Theme.MutedText, 0.64f);
                else if (i == 1)
                    Label(ui, T("HIGH SCORE") + " " + _game.Records.HighScore, x + 20f, y + 126f, Theme.MutedText, 0.64f);
            }
            if (Button(ui, 56f, 662f, 220f, 38f, "BACK")) EnterScreen(BreakoutScreen.MainMenu);
            Label(ui, "ARROWS/WASD select   ENTER start   ESC back", 640f, 690f, Theme.MutedText, 0.7f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the level select using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLevelSelect(UiBatch ui)
        {
            DrawBackdrop(ui, "Backgrounds/bg_ocean.bmp", 105);
            Label(ui, "LEVEL SELECT", 48f, 28f, Theme.Accent, 1.65f);
            Label(ui, "30 designed levels across 10 formations. Select any level to start Classic Mode.", 48f, 64f, Theme.MutedText, 0.74f);
            for (int i = 0; i < LevelDefinitions.All.Count; i++)
            {
                int col = i % 5, row = i / 5;
                float x = 48f + col * 242f, y = 98f + row * 102f;
                if (Card(ui, x, y, 228f, 86f, _selectedLevelIndex == i + 1))
                {
                    _selectedLevelIndex = i + 1;
                    StartSelectedLevel();
                }
                LevelDefinition l = LevelDefinitions.All[i];
                ColorRgba c = l.PrimaryColor;
                ui.Rect(x + 12f, y + 12f, 8f, 56f, new Color((int)c.R, (int)c.G, (int)c.B, 255));
                Label(ui, (i + 1).ToString("00") + "  " + l.Name, x + 28f, y + 10f, Theme.SelectedText, 0.74f, UiTextAlign.Left, false);
                Label(ui, l.Formation, x + 28f, y + 34f, Theme.AccentSoft, 0.64f, UiTextAlign.Left, false);
                Label(ui, "Difficulty " + l.Difficulty + "   " + (l.Obstacles.Count > 0 ? l.Obstacles.Count + " obstacle" + (l.Obstacles.Count > 1 ? "s" : "") : "clean field"), x + 28f, y + 56f, Theme.MutedText, 0.6f, UiTextAlign.Left, false);
            }
            LevelDefinition selected = LevelDefinitions.Get(_selectedLevelIndex);
            Label(ui, T("SELECTED") + ": " + selected.Name + "  -  " + selected.Hint, 640f, 700f, Theme.SelectedText, 0.66f, UiTextAlign.Center, false);
            if (Button(ui, 1080f, 28f, 164f, 34f, "BACK")) EnterScreen(BreakoutScreen.MainMenu);
        }

        /// <summary>
        /// Draws the challenge select using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawChallengeSelect(UiBatch ui)
        {
            DrawBackdrop(ui, "Backgrounds/bg_sunset.bmp", 100);
            Label(ui, "CHALLENGE MODE", 46f, 28f, Theme.Accent, 1.65f);
            Label(ui, "Special objectives evaluated through real gameplay rules.", 46f, 64f, Theme.MutedText, 0.74f);
            IReadOnlyList<ChallengeDefinition> list = ChallengeDefinitions.All;
            for (int i = 0; i < list.Count; i++)
            {
                ChallengeDefinition def = list[i];
                float y = 96f + i * 56f;
                bool selected = _selectedChallengeIndex == i;
                if (Card(ui, 44f, y, 690f, 50f, selected))
                {
                    _selectedChallengeIndex = i;
                    StartSelectedChallenge();
                }
                bool done = _game.Records.CompletedChallenges.Contains(def.Id);
                Label(ui, (i + 1) + ". " + def.Name, 58f, y + 7f, selected ? Theme.SelectedText : Theme.Text, 0.78f, UiTextAlign.Left, false);
                Label(ui, def.ObjectiveText, 58f, y + 27f, Theme.MutedText, 0.64f, UiTextAlign.Left, false);
                int best = _game.Records.ChallengeScores.TryGetValue(def.Id, out int b) ? b : 0;
                Label(ui, done ? T("COMPLETED") + "  " + best : T("NOT COMPLETED"), 716f, y + 16f, done ? Theme.Positive : Theme.MutedText, 0.66f, UiTextAlign.Right, false);
            }
            ChallengeDefinition current = list[Math.Max(0, Math.Min(list.Count - 1, _selectedChallengeIndex))];
            UiWidgets.Panel(ui, 768f, 96f, 468f, 468f, Theme, true, true);
            Label(ui, current.Name, 792f, 114f, Theme.Accent, 1.12f, UiTextAlign.Left, false);
            DrawWrapped(ui, current.Description, 792f, 150f, 416f, Theme.Text, 0.72f, 3, false);
            Label(ui, T("OBJECTIVE"), 792f, 228f, Theme.AccentSoft, 0.78f);
            DrawWrapped(ui, current.ObjectiveText, 792f, 254f, 416f, Theme.SelectedText, 0.74f, 3, false);
            Label(ui, T("LEVEL") + ": " + current.LevelNumber + "  " + T("LIVES") + ": " + current.Lives, 792f, 330f, Theme.Text, 0.7f);
            if (current.MaxTime > 0f) Label(ui, T("TIME LIMIT") + ": " + current.MaxTime.ToString("0", CultureInfo.InvariantCulture) + "s", 792f, 356f, Theme.MutedText, 0.68f);
            if (current.MinScore > 0) Label(ui, T("MIN SCORE") + ": " + current.MinScore, 792f, 382f, Theme.MutedText, 0.68f);
            if (current.MaxLaunches > 0) Label(ui, T("MAX LAUNCHES") + ": " + current.MaxLaunches, 792f, 408f, Theme.MutedText, 0.68f);
            if (current.NoLifeLoss) Label(ui, T("NO LIFE LOSS ALLOWED"), 792f, 434f, Theme.AccentSoft, 0.7f);
            if (Button(ui, 792f, 512f, 416f, 40f, "START CHALLENGE", true)) StartSelectedChallenge();
            if (Button(ui, 44f, 668f, 200f, 36f, "BACK")) EnterScreen(BreakoutScreen.ModeSelect);
            Label(ui, "UP/DOWN select   ENTER start   ESC back", 640f, 690f, Theme.MutedText, 0.7f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the records using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawRecords(UiBatch ui)
        {
            DrawBackdrop(ui, "Backgrounds/bg_forest.bmp", 105);
            Label(ui, "RECORDS", 56f, 34f, Theme.Accent, 1.75f);
            Label(ui, "Local arcade history persisted automatically.", 56f, 76f, Theme.MutedText, 0.76f);
            BreakoutRecords r = _game.Records;
            string[][] stats =
            {
                new[] { "HIGH SCORE", r.HighScore.ToString("N0", CultureInfo.InvariantCulture) },
                new[] { "BEST LEVEL REACHED", r.BestLevel + " / 30" },
                new[] { "TOTAL PLAY TIME", BreakoutDiagnostics.FormatTime(r.TotalPlayTime) },
                new[] { "BLOCKS DESTROYED", r.TotalBlocksDestroyed.ToString("N0", CultureInfo.InvariantCulture) },
                new[] { "GAMES WON", r.GamesWon.ToString() },
                new[] { "GAMES LOST", r.GamesLost.ToString() },
                new[] { "MAX COMBO", r.MaxCombo.ToString() },
                new[] { "RUNS PLAYED", r.RunsPlayed.ToString() },
                new[] { "CHALLENGES COMPLETED", r.CompletedChallenges.Count + " / " + ChallengeDefinitions.All.Count }
            };
            for (int i = 0; i < stats.Length; i++)
            {
                int col = i % 3, row = i / 3;
                float x = 56f + col * 398f, y = 122f + row * 126f;
                UiWidgets.Panel(ui, x, y, 372f, 104f, Theme, false, true);
                Label(ui, stats[i][0], x + 20f, y + 16f, Theme.MutedText, 0.72f);
                Label(ui, stats[i][1], x + 20f, y + 46f, Theme.Accent, 1.3f, UiTextAlign.Left, false);
            }
            UiWidgets.Panel(ui, 56f, 522f, 1168f, 128f, Theme, false, true);
            Label(ui, "CHALLENGE RECORDS", 78f, 536f, Theme.AccentSoft, 0.8f);
            int shown = 0;
            foreach (ChallengeDefinition def in ChallengeDefinitions.All)
            {
                if (!r.CompletedChallenges.Contains(def.Id)) continue;
                int score = r.ChallengeScores.TryGetValue(def.Id, out int s) ? s : 0;
                float x = 78f + (shown % 3) * 376f;
                float y = 564f + (shown / 3) * 26f;
                Label(ui, def.Name + "  -  " + score, x, y, Theme.Text, 0.66f, UiTextAlign.Left, false);
                shown++;
                if (shown >= 9) break;
            }
            if (shown == 0) Label(ui, "No challenges completed yet. Try Challenge Mode!", 78f, 568f, Theme.MutedText, 0.7f);
            if (Button(ui, 56f, 662f, 220f, 38f, "BACK")) EnterScreen(BreakoutScreen.MainMenu);
            if (Button(ui, 1048f, 662f, 176f, 38f, "RESET RECORDS")) { ResetRecords(); Toast("Records cleared."); }
        }

        /// <summary>
        /// Resets the records
        /// </summary>
        private void ResetRecords()
        {
            _game.Records.HighScore = 0;
            _game.Records.BestLevel = 1;
            _game.Records.TotalPlayTime = 0f;
            _game.Records.TotalBlocksDestroyed = 0;
            _game.Records.GamesWon = 0;
            _game.Records.GamesLost = 0;
            _game.Records.MaxCombo = 0;
            _game.Records.RunsPlayed = 0;
            _game.Records.ChallengeScores.Clear();
            _game.Records.CompletedChallenges.Clear();
            _game.DeleteContinue();
            _game.SaveProgress();
        }

        /// <summary>
        /// Draws the options using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawOptions(UiBatch ui)
        {
            DrawBackdrop(ui, "Backgrounds/bg_sunset.bmp", 112);
            float x = 250f, y = 40f, w = 780f, h = 640f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            Label(ui, "OPTIONS", 640f, y + 16f, Theme.Accent, 1.5f, UiTextAlign.Center);
            float row = y + 70f;
            VolumeRow(ui, T("MUSIC VOLUME"), _game.Settings.MusicVolume + "%", x + 40f, ref row,
                () => { _game.Settings.MusicVolume = Math.Max(0, _game.Settings.MusicVolume - 5); UpdateMusicVolume(); },
                () => { _game.Settings.MusicVolume = Math.Min(100, _game.Settings.MusicVolume + 5); UpdateMusicVolume(); });
            VolumeRow(ui, T("SFX VOLUME"), _game.Settings.SfxVolume + "%", x + 40f, ref row,
                () => { _game.Settings.SfxVolume = Math.Max(0, _game.Settings.SfxVolume - 5); Sfx("sfx_toggle.wav", 0.7f); },
                () => { _game.Settings.SfxVolume = Math.Min(100, _game.Settings.SfxVolume + 5); Sfx("sfx_toggle.wav", 0.7f); });
            VolumeRow(ui, T("PADDLE SPEED"), _game.Settings.PaddleSpeed.ToString("0", CultureInfo.InvariantCulture), x + 40f, ref row,
                () => _game.Settings.PaddleSpeed = Math.Max(280f, _game.Settings.PaddleSpeed - 40f),
                () => _game.Settings.PaddleSpeed = Math.Min(1600f, _game.Settings.PaddleSpeed + 40f));
            VolumeRow(ui, T("MOUSE SENSITIVITY"), _game.Settings.MouseSensitivity.ToString("0.00", CultureInfo.InvariantCulture), x + 40f, ref row,
                () => _game.Settings.MouseSensitivity = Math.Max(0.25f, _game.Settings.MouseSensitivity - 0.1f),
                () => _game.Settings.MouseSensitivity = Math.Min(3f, _game.Settings.MouseSensitivity + 0.1f));
            ToggleRow(ui, T("MOUSE CONTROL"), ref _game.Settings.UseMouse, x + 40f, ref row, "TOGGLE MOUSE");
            ToggleRow(ui, T("PADDLE ACCELERATION"), ref _game.Settings.AccelerationEnabled, x + 40f, ref row, "TOGGLE ACCEL");
            ToggleRow(ui, T("BALL TRAILS"), ref _game.Settings.ShowTrails, x + 40f, ref row, "TOGGLE TRAILS");
            ToggleRow(ui, T("PARTICLE EFFECTS"), ref _game.Settings.ParticlesEnabled, x + 40f, ref row, "TOGGLE PARTICLES");
            ToggleRow(ui, T("SCREEN SHAKE"), ref _game.Settings.ScreenShake, x + 40f, ref row, "TOGGLE SHAKE");
            string full = Context?.GraphicManager != null && Context.GraphicManager.IsFullscreen ? "ON" : "OFF";
            Label(ui, T("FULLSCREEN") + ": " + T(full), x + 40f, row, Theme.Text, 0.82f);
            if (Button(ui, x + 414f, row - 5f, 180f, 30f, "TOGGLE FULLSCREEN", false, Context?.GraphicManager != null))
            {
                Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
            }
            row += 36f;
            Label(ui, T("LANGUAGE") + ": " + SampleLocalization.CurrentLanguageName + "  (F8)", x + 40f, row, Theme.AccentSoft, 0.78f);
            if (Button(ui, x + 40f, y + h - 52f, 220f, 36f, "RESET DEFAULTS"))
            {
                _game.Settings.MusicVolume = 55; _game.Settings.SfxVolume = 80; _game.Settings.PaddleSpeed = 760f;
                _game.Settings.PaddleAcceleration = 5200f; _game.Settings.PaddleDeceleration = 6200f;
                _game.Settings.MouseSensitivity = 1f; _game.Settings.UseMouse = true; _game.Settings.AccelerationEnabled = true;
                _game.Settings.ShowTrails = true; _game.Settings.ParticlesEnabled = true; _game.Settings.ScreenShake = true;
                UpdateMusicVolume();
            }
            if (Button(ui, x + 280f, y + h - 52f, 220f, 36f, "SAVE & BACK")) SaveOptionsAndReturn();
            if (Button(ui, x + w - 260f, y + h - 52f, 220f, 36f, "BACK")) SaveOptionsAndReturn();
        }

        /// <summary>
        /// Volumes the row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="row">The row</param>
        /// <param name="minus">The minus</param>
        /// <param name="plus">The plus</param>
        private void VolumeRow(UiBatch ui, string label, string value, float x, ref float row, Action minus, Action plus)
        {
            Label(ui, label, x, row, Theme.Text, 0.8f, UiTextAlign.Left, false);
            ui.Text(value, x + 390f, row, Theme.Accent, 0.8f, UiTextAlign.Right, false);
            if (RawButton(ui, x + 410f, row - 5f, 36f, 28f, "-", false, true, 0.74f)) minus();
            if (RawButton(ui, x + 452f, row - 5f, 36f, 28f, "+", false, true, 0.74f)) plus();
            row += 40f;
        }

        /// <summary>
        /// Toggles the row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="row">The row</param>
        /// <param name="buttonLabel">The button label</param>
        private void ToggleRow(UiBatch ui, string label, ref bool value, float x, ref float row, string buttonLabel)
        {
            Label(ui, label + ": " + (value ? T("ON") : T("OFF")), x, row, Theme.Text, 0.8f, UiTextAlign.Left, false);
            if (RawButton(ui, x + 414f, row - 5f, 180f, 30f, buttonLabel, value, true, 0.68f)) value = !value;
            row += 40f;
        }

        /// <summary>
        /// Draws the pause overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseOverlay(UiBatch ui)
        {
            _blockUiInput = false;
            UiWidgets.ModalScrim(ui, 1280f, 720f, 190, new Color(3, 4, 14, 255));
            float x = 450f, y = 130f, w = 380f, h = 460f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            Label(ui, "PAUSED", 640f, y + 22f, Theme.Accent, 1.6f, UiTextAlign.Center);
            Label(ui, BreakoutGame.ModeName(_game.Mode) + "  -  " + _game.CurrentLevel.Name, 640f, y + 66f, Theme.MutedText, 0.72f, UiTextAlign.Center, false);
            if (Button(ui, x + 30f, y + 100f, w - 60f, 40f, "RESUME", true)) _game.Resume();
            if (Button(ui, x + 30f, y + 150f, w - 60f, 40f, "RESTART LEVEL")) _game.RestartLevel();
            if (Button(ui, x + 30f, y + 200f, w - 60f, 40f, "OPTIONS"))
            {
                _optionsReturn = BreakoutScreen.Paused;
                EnterScreen(BreakoutScreen.Options);
            }
            if (Button(ui, x + 30f, y + 250f, w - 60f, 40f, "SAVE & MAIN MENU")) _game.SaveAndReturnToMenu();
            if (Button(ui, x + 30f, y + 300f, w - 60f, 40f, "MAIN MENU")) _game.SaveAndReturnToMenu();
            Label(ui, "ESC resume  •  F5 save", 640f, y + h - 44f, Theme.MutedText, 0.66f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the victory overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawVictoryOverlay(UiBatch ui)
        {
            _blockUiInput = false;
            UiWidgets.ModalScrim(ui, 1280f, 720f, 170, new Color(3, 4, 14, 255));
            float x = 360f, y = 128f, w = 560f, h = 470f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            string title = _game.CampaignCompleted ? "CAMPAIGN COMPLETE" : _game.Mode == BreakoutMode.Challenge ? "CHALLENGE PASSED" : "LEVEL COMPLETED";
            Label(ui, title, 640f, y + 20f, Theme.Positive, 1.42f, UiTextAlign.Center);
            Label(ui, _game.CurrentLevel.Name, 640f, y + 64f, Theme.SelectedText, 1.0f, UiTextAlign.Center, false);
            float ly = y + 108f;
            Label(ui, T("LEVEL SCORE") + ": " + ((int)_game.LevelScore).ToString("N0", CultureInfo.InvariantCulture), 640f, ly, Theme.Accent, 1.05f, UiTextAlign.Center); ly += 34f;
            Label(ui, T("TOTAL SCORE") + ": " + ((int)_game.Score).ToString("N0", CultureInfo.InvariantCulture), 640f, ly, Theme.Text, 0.86f, UiTextAlign.Center); ly += 28f;
            Label(ui, T("LEVEL BONUS") + ": +" + _game.LastLevelBonus + "     " + T("TIME") + ": " + BreakoutDiagnostics.FormatTime(_game.LevelTime), 640f, ly, Theme.MutedText, 0.76f, UiTextAlign.Center); ly += 28f;
            Label(ui, T("BLOCKS DESTROYED") + ": " + _game.LevelBlocksDestroyed + "     " + T("MAX COMBO") + ": " + _game.MaxCombo, 640f, ly, Theme.MutedText, 0.76f, UiTextAlign.Center); ly += 34f;
            if (_game.CampaignCompleted) Label(ui, T("You mastered all 30 levels!"), 640f, ly, Theme.AccentSoft, 0.82f, UiTextAlign.Center); ly += 32f;
            if (_game.Mode == BreakoutMode.Challenge && _game.ActiveChallenge != null) Label(ui, _game.ActiveChallenge.Name + "  -  " + _game.ActiveChallenge.ObjectiveText, 640f, ly, Theme.AccentSoft, 0.7f, UiTextAlign.Center, false);
            if (Button(ui, x + 60f, y + h - 70f, w - 120f, 44f, _game.CampaignCompleted ? "FINISH CAMPAIGN" : "CONTINUE", true, true, 0.92f))
                _game.NextLevelAfterVictory();
        }

        /// <summary>
        /// Draws the game over overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameOverOverlay(UiBatch ui)
        {
            _blockUiInput = false;
            UiWidgets.ModalScrim(ui, 1280f, 720f, 188, new Color(3, 4, 14, 255));
            float x = 350f, y = 118f, w = 580f, h = 490f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            string title = _game.TimeAttackComplete ? "TIME ATTACK COMPLETE" : _game.ChallengeFailed ? "CHALLENGE FAILED" : "GAME OVER";
            Color titleColor = _game.TimeAttackComplete ? Theme.Accent : _game.ChallengeFailed ? Theme.Negative : Theme.Negative;
            Label(ui, title, 640f, y + 20f, titleColor, 1.46f, UiTextAlign.Center);
            Label(ui, _game.LastRunNewRecord ? "NEW HIGH SCORE!" : _game.CurrentLevel.Name, 640f, y + 64f, _game.LastRunNewRecord ? Theme.AccentSoft : Theme.MutedText, 0.86f, UiTextAlign.Center);
            Label(ui, T("FINAL SCORE") + ": " + ((int)_game.Score).ToString("N0", CultureInfo.InvariantCulture), 640f, y + 112f, Theme.Accent, 1.25f, UiTextAlign.Center);
            Label(ui, T("HIGH SCORE") + ": " + _game.Records.HighScore.ToString("N0", CultureInfo.InvariantCulture), 640f, y + 152f, Theme.SelectedText, 0.86f, UiTextAlign.Center);
            Label(ui, T("LEVEL REACHED") + ": " + _game.LevelNumber + "     " + T("TIME") + ": " + BreakoutDiagnostics.FormatTime(_game.ElapsedTime), 640f, y + 188f, Theme.Text, 0.76f, UiTextAlign.Center);
            Label(ui, T("BLOCKS DESTROYED") + ": " + _game.BlocksDestroyed + "     " + T("MAX COMBO") + ": " + _game.MaxCombo, 640f, y + 216f, Theme.MutedText, 0.76f, UiTextAlign.Center);
            if (_game.ActiveChallenge != null)
                Label(ui, _game.ChallengeFailed ? T("CHALLENGE FAILED") : _game.ActiveChallenge.Name, 640f, y + 254f, _game.ChallengeFailed ? Theme.Negative : Theme.Positive, 0.78f, UiTextAlign.Center);
            else if (_game.Mode == BreakoutMode.Hardcore) Label(ui, T("HARDCORE RUN - SCORE x2"), 640f, y + 254f, Theme.AccentSoft, 0.76f, UiTextAlign.Center);
            float by = y + h - 112f;
            if (Button(ui, x + 60f, by, w - 120f, 42f, "RESTART", true, true, 0.9f)) _game.RestartLevel();
            if (Button(ui, x + 60f, by + 52f, w - 120f, 38f, "MAIN MENU")) EnterScreen(BreakoutScreen.MainMenu);
        }
    }
}
