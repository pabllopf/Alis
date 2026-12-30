// --------------------------------------------------------------------------
//  File:PoolDirector.Render.cs
//  Alis: POOL LEGENDS - menus, setup flow, HUD, overlays, career, tournaments, training, statistics, customization, options and save slots
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The pool director class
    /// </summary>
    public sealed partial class PoolDirector
    {
        /// <summary>
        /// The invariant culture
        /// </summary>
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClText = new Color(240, 242, 232, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClMuted = new Color(172, 186, 176, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClAccent = new Color(255, 208, 104, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClAccentSoft = new Color(132, 226, 170, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClGood = new Color(140, 236, 164, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClBad = new Color(255, 126, 120, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClWarn = new Color(255, 178, 92, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClCyan = new Color(122, 210, 255, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClBorder = new Color(68, 98, 82, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClTrack = new Color(8, 16, 12, 255);

        /// <summary>
        /// The color
        /// </summary>
        private UiWidgetTheme _theme = new UiWidgetTheme
        {
            Shape = UiWidgetShape.CutCorner,
            PanelFill = new Color(10, 24, 18, 242), PanelRaised = new Color(18, 36, 26, 246),
            Border = new Color(68, 98, 82, 255), BorderBright = new Color(255, 208, 104, 255),
            Accent = new Color(255, 208, 104, 255), AccentSoft = new Color(132, 226, 170, 255),
            ButtonFill = new Color(20, 40, 28, 248), ButtonHover = new Color(34, 62, 42, 250),
            ButtonSelected = new Color(86, 72, 34, 252), ButtonDisabled = new Color(14, 24, 18, 230),
            Text = new Color(240, 242, 232, 255), MutedText = new Color(172, 186, 176, 255),
            SelectedText = new Color(255, 248, 224, 255), Track = new Color(8, 16, 12, 255),
            Positive = new Color(140, 236, 164, 255), Negative = new Color(255, 126, 120, 255)
        };
        /// <summary>
        /// Gets the value of the theme
        /// </summary>
        private UiWidgetTheme Theme => _theme;

        /// <summary>
        /// Refreshes the theme colors
        /// </summary>
        private void RefreshThemeColors()
        {
            UiThemeDef t = UiThemeCatalog.Get(_config.Settings.ThemeId);
            _theme.PanelFill = new Color(t.PanelR, t.PanelG, t.PanelB, 242);
            _theme.PanelRaised = new Color(Math.Min(255, t.PanelR + 10), Math.Min(255, t.PanelG + 14), Math.Min(255, t.PanelB + 10), 246);
            _theme.Accent = new Color(t.AccentR, t.AccentG, t.AccentB, 255);
            _theme.BorderBright = new Color(t.AccentR, t.AccentG, t.AccentB, 255);
            _theme.AccentSoft = new Color(Math.Min(255, t.AccentR / 2 + 60), Math.Min(255, t.AccentG), Math.Min(255, t.AccentB), 255);
            _theme.ButtonFill = new Color(Math.Min(255, t.PanelR + 12), Math.Min(255, t.PanelG + 16), Math.Min(255, t.PanelB + 12), 248);
            _theme.ButtonHover = new Color(Math.Min(255, t.PanelR + 26), Math.Min(255, t.PanelG + 34), Math.Min(255, t.PanelB + 22), 250);
            _theme.ButtonSelected = new Color(Math.Min(255, t.PanelR + 62), Math.Min(255, t.PanelG + 44), Math.Min(255, t.PanelB + 14), 252);
            _theme.Text = new Color(t.TextR, t.TextG, t.TextB, 255);
            _theme.SelectedText = new Color(255, 248, 224, 255);
        }

        /// <summary>
        /// Cs the r
        /// </summary>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="a">The </param>
        /// <returns>The color</returns>
        private static Color C(int r, int g, int b, int a = 255) => new Color(r, g, b, a);
        /// <summary>
        /// As the c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color A(Color c, int alpha) => new Color((int)c.R, (int)c.G, (int)c.B, Math.Max(0, Math.Min(255, alpha)));
        /// <summary>
        /// Moneys the coins
        /// </summary>
        /// <param name="coins">The coins</param>
        /// <returns>The string</returns>
        private static string Money(int coins) => coins.ToString("#,##0", Inv);
        /// <summary>
        /// Pcts the v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The string</returns>
        private static string Pct(double v) => (Math.Round(Math.Max(0, Math.Min(100, v)))).ToString("0", Inv) + "%";
        /// <summary>
        /// Times the str using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        private static string TimeStr(float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f) seconds = 0f;
            int total = (int)Math.Floor(seconds);
            return (total / 60).ToString("00", Inv) + ":" + (total % 60).ToString("00", Inv);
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
        /// <param name="shadow">The shadow</param>
        private void Label(UiBatch ui, string text, float x, float y, Color color, float scale = 0.6f, UiTextAlign align = UiTextAlign.Left, bool shadow = true)
        {
            ui.Text(text ?? string.Empty, x, y, color, Math.Max(0.34f, scale), align, shadow);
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
        private void DrawWrapped(UiBatch ui, string text, float x, float y, float maxWidth, Color color, float scale, int maxLines)
        {
            string[] words = (text ?? string.Empty).Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            string current = string.Empty; int lines = 0;
            float lineHeight = 16.5f * Math.Max(0.55f, scale) / 0.7f;
            foreach (string word in words)
            {
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (BitmapFont.MeasureWidth(candidate, scale) <= maxWidth || current.Length == 0) current = candidate;
                else { ui.Text(current, x, y + lines * lineHeight, color, scale); lines++; current = word; if (lines >= maxLines) return; }
            }
            if (current.Length > 0 && lines < maxLines) ui.Text(current, x, y + lines * lineHeight, color, scale);
        }

        /// <summary>
        /// Hovers the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <returns>The bool</returns>
        private bool Hover(float x, float y, float w, float h) => _mouseValid && _mouseX >= x && _mouseX <= x + w && _mouseY >= y && _mouseY <= y + h;
        /// <summary>
        /// Clickeds the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <returns>The bool</returns>
        private bool Clicked(float x, float y, float w, float h) { if (Hover(x, y, w, h) && _leftPressed) { _leftPressed = false; return true; } return false; }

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
        private bool Button(UiBatch ui, float x, float y, float w, float h, string label, bool selected = false, bool enabled = true, float scale = 0.58f)
        {
            bool hover = Hover(x, y, w, h);
            UiWidgets.Button(ui, x, y, w, h, label, selected, hover && enabled, Theme, Math.Max(0.36f, scale), enabled);
            if (enabled && hover && _leftPressed) { _leftPressed = false; Sfx("Audio/ui_button.wav", 0.4f); return true; }
            return false;
        }

        /// <summary>
        /// Toggles the row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="label">The label</param>
        /// <param name="on">The on</param>
        /// <param name="toggle">The toggle</param>
        /// <param name="scale">The scale</param>
        /// <returns>The bool</returns>
        private bool ToggleRow(UiBatch ui, float x, float y, float w, float h, string label, bool on, Action toggle, float scale = 0.46f)
        {
            bool hover = Hover(x, y, w, h);
            UiWidgets.Toggle(ui, x, y, w, h, label, on, hover, Theme, Math.Max(0.38f, scale));
            if (hover && _leftPressed) { _leftPressed = false; Sfx("Audio/ui_button.wav", 0.34f); toggle?.Invoke(); return true; }
            return false;
        }

        /// <summary>
        /// Steps the row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="minus">The minus</param>
        /// <param name="plus">The plus</param>
        /// <param name="scale">The scale</param>
        /// <param name="enabled">The enabled</param>
        /// <returns>The changed</returns>
        private bool StepRow(UiBatch ui, float x, float y, float w, float h, string label, string value, Action minus, Action plus, float scale = 0.44f, bool enabled = true)
        {
            Label(ui, label, x + 4f, y + h * 0.22f, ClText, scale);
            float bs = h;
            float vw = Math.Max(72f, BitmapFont.MeasureWidth(value ?? string.Empty, scale) + 14f);
            float mx = x + w - vw - bs, px = x + w - bs;
            bool changed = false;
            if (Button(ui, mx, y, bs, h, "<", false, enabled, 0.52f)) { minus?.Invoke(); changed = true; }
            ui.Text(value ?? string.Empty, mx + bs, y + h * 0.22f, enabled ? ClAccent : ClMuted, scale, UiTextAlign.Center);
            if (Button(ui, px, y, bs, h, ">", false, enabled, 0.52f)) { plus?.Invoke(); changed = true; }
            return changed;
        }

        /// <summary>
        /// Draws the bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="fraction">The fraction</param>
        /// <param name="color">The color</param>
        private void DrawBar(UiBatch ui, float x, float y, float w, float h, float fraction, Color color)
        {
            float frac = Math.Max(0f, Math.Min(1f, fraction));
            ui.Rect(x, y, w, h, ClTrack);
            ui.Rect(x, y, w * frac, h, color);
            ui.Outline(x, y, w, h, 1f, A(ClBorder, 170));
        }

        /// <summary>
        /// Draws the background using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="image">The image</param>
        /// <param name="dimAlpha">The dim alpha</param>
        private void DrawBackground(UiBatch ui, string image, int dimAlpha = 145)
        {
            ui.Rect(0f, 0f, DesignW, DesignH, new Color(5, 10, 8, 255));
            Image bg = GetImage(image);
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, DesignW, DesignH);
            ui.Rect(0f, 0f, DesignW, DesignH, new Color(4, 9, 7, dimAlpha));
        }

        /// <summary>
        /// Draws the header using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="title">The title</param>
        /// <param name="subtitle">The subtitle</param>
        private void DrawHeader(UiBatch ui, string title, string subtitle)
        {
            ui.Rect(0f, 0f, DesignW, 64f, new Color(7, 16, 12, 236));
            ui.Rect(0f, 64f, DesignW, 1f, ClBorder);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 22f, 5f, 54f, 54f);
            Label(ui, title, 88f, 8f, ClAccent, 0.92f);
            Label(ui, subtitle, 90f, 35f, ClMuted, 0.5f);
        }

        /// <summary>
        /// Draws the game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="viewport">The viewport</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            _frameTimeSmoothed = Math.Max(1f / 240f, _frameTimeSmoothed);
            ui.Rect(0f, 0f, DesignW, DesignH, new Color(5, 10, 8, 255));
            switch (_screen)
            {
                case PoolScreen.MainMenu: DrawMainMenu(ui); break;
                case PoolScreen.ModeSelect: DrawModeSelect(ui); break;
                case PoolScreen.PlayerSelect: DrawPlayerSelect(ui); break;
                case PoolScreen.DifficultySelect: DrawDifficultySelect(ui); break;
                case PoolScreen.MatchSetup: DrawMatchSetup(ui); break;
                case PoolScreen.Game: DrawGameplay(ui); break;
                case PoolScreen.Career: DrawCareer(ui); break;
                case PoolScreen.Tournaments: DrawTournaments(ui); break;
                case PoolScreen.Training: DrawTraining(ui); break;
                case PoolScreen.Editor: DrawEditor(ui); break;
                case PoolScreen.Statistics: DrawStatistics(ui); break;
                case PoolScreen.Customization: DrawCustomization(ui); break;
                case PoolScreen.Options: DrawOptions(ui); break;
                case PoolScreen.LoadGame: DrawLoadGame(ui); break;
            }
            if (_screen == PoolScreen.Game && _game.Match != null)
            {
                if (IsResultOverlayVisible()) DrawResultOverlay(ui);
                else if (_paused) DrawPauseOverlay(ui);
            }
            DrawParticles(ui);
            DrawBannerAndToasts(ui);
            if (_screenFade > 0f) ui.Rect(0f, 0f, DesignW, DesignH, new Color(0, 0, 0, (int)(210f * _screenFade * _screenFade)));
            if (_screen == PoolScreen.Game) ResolvePendingTableClick();
        }

        /// <summary>
        /// Draws the particles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawParticles(UiBatch ui)
        {
            for (int i = 0; i < _particles.Count; i++)
            {
                PoolParticle p = _particles[i];
                float a = Math.Max(0f, Math.Min(1f, p.Life / Math.Max(0.01f, p.MaxLife)));
                Image img = GetImage(p.Image);
                Color c = A(p.Color, (int)(p.Color.A * a));
                if (img != null) ui.Image(img, p.X - p.Size * 0.5f, p.Y - p.Size * 0.5f, p.Size, p.Size, c);
                else ui.Rect(p.X, p.Y, p.Size, p.Size, c);
            }
        }

        /// <summary>
        /// Draws the banner and toasts using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBannerAndToasts(UiBatch ui)
        {
            if (_bannerTimer > 0f && !string.IsNullOrEmpty(_bannerText))
            {
                float a = Math.Min(1f, _bannerTimer * 1.8f);
                float w = Math.Min(980f, BitmapFont.MeasureWidth(_bannerText, 0.86f) + 120f);
                ui.Rect((DesignW - w) * 0.5f, 76f, w, 44f, new Color(6, 14, 10, (int)(206f * a)));
                ui.Rect((DesignW - w) * 0.5f, 76f, w, 2f, A(_bannerColor, (int)(220f * a)));
                Label(ui, _bannerText, DesignW * 0.5f, 88f, A(_bannerColor, (int)(255f * a)), 0.78f, UiTextAlign.Center);
            }
            float y = DesignH - 12f - Math.Min(4, _toasts.Count) * 27f;
            int start = Math.Max(0, _toasts.Count - 4);
            for (int i = start; i < _toasts.Count; i++)
            {
                PoolToast t = _toasts[i];
                float a = Math.Max(0f, Math.Min(1f, t.Life / Math.Max(0.2f, t.MaxLife * 0.35f)));
                float w = Math.Min(880f, BitmapFont.MeasureWidth(t.Text, 0.46f) + 36f);
                ui.Rect((DesignW - w) * 0.5f, y, w, 23f, new Color(6, 14, 10, (int)(214f * a)));
                ui.Rect((DesignW - w) * 0.5f, y, 3f, 23f, A(t.Color, (int)(255f * a)));
                Label(ui, t.Text, DesignW * 0.5f + 4f, y + 5f, A(t.Color, (int)(255f * a)), 0.44f, UiTextAlign.Center);
                y += 26f;
            }
        }

        // ------------------------------------------------------------------
        //  Main menu
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_menu.bmp", 126);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 46f, 42f, 232f, 232f);
            Label(ui, "POOL LEGENDS", 302f, 48f, ClAccent, 1.82f);
            Label(ui, "ULTIMATE BILLIARDS SIMULATOR", 308f, 118f, ClAccentSoft, 0.88f);
            ui.Rect(308f, 148f, 560f, 2f, ClBorder);
            DrawWrapped(ui, "A complete 2D top-down billiards simulation: realistic fixed-step ball physics, authentic rules for 8-ball, 9-ball, 10-ball, straight pool, one pocket and cutthroat, rational AI opponents, trajectory prediction, guided training, challenges, career, tournaments and a full scenario editor.", 308f, 166f, 560f, ClText, 0.62f, 5);
            Label(ui, "PRECISION PHYSICS. PURE POOL.", 308f, 282f, ClAccent, 0.6f);
            DrawWrapped(ui, "Control power, side spin, draw, follow and masse. Read the table with ghost-ball, bank and full-trajectory prediction. Play solo against four AI levels, local two-player matches, or build your own legend from rookie to professional.", 308f, 304f, 560f, ClMuted, 0.54f, 4);
            // Decorative ball row.
            int[] deco = { 1, 9, 3, 10, 8, 11, 5, 13, 0 };
            for (int i = 0; i < deco.Length; i++)
            {
                Image bi = GetImage("Balls/ball_" + deco[i] + ".bmp");
                float bx = 310f + i * 58f, by = 392f + (float)Math.Sin(_time * 0.8f + i * 0.6f) * 4f;
                if (bi != null) ui.Image(bi, bx, by, 48f, 48f);
                if (deco[i] >= 1)
                {
                    Image num = GetImage("Balls/num_" + deco[i] + ".bmp");
                    if (num != null) ui.Image(num, bx + 13f, by + 13f, 22f, 22f);
                }
            }
            // Profile card.
            UiWidgets.Panel(ui, 46f, 492f, 704f, 176f, Theme, false, true);
            PoolProfile prof = _config.Profile; prof.EnsureDefaults();
            float px = 66f, py = 504f;
            Label(ui, "PLAYER PROFILE", px, py, ClAccentSoft, 0.54f); py += 24f;
            Label(ui, prof.PlayerName + "   -   Rating " + prof.Rating + "   -   " + Money(prof.Coins) + " coins   -   " + RankTitle(prof.Rating), px, py, ClText, 0.6f); py += 26f;
            Label(ui, "Matches " + prof.Stats.MatchesPlayed + "   Wins " + prof.Stats.Wins + "   Win rate " + Pct(prof.Stats.WinRate) + "   Best run " + prof.Stats.BestRun + "   Tournaments won " + prof.TournamentsCompleted, px, py, ClMuted, 0.46f); py += 22f;
            string career = prof.CareerCompleted ? "Career complete - legend status" : (prof.CareerStageIndex < CareerCatalog.Stages.Length ? "Career " + (prof.CareerStageIndex + 1) + "/" + CareerCatalog.Stages.Length + ": " + CareerCatalog.Stages[prof.CareerStageIndex].Title : "Career complete");
            Label(ui, career + "   -   Exercises " + prof.CompletedExercises.Count + "/" + TrainingCatalog.Exercises.Length + "   Challenges " + prof.ChallengesCompleted + "/" + TrainingCatalog.Challenges.Length, px, py, ClMuted, 0.44f);
            if (Button(ui, 590f, 628f, 142f, 28f, "EDIT NAME", false, true, 0.4f)) _editingName = 0;
            if (_editingName == 0) Label(ui, "Typing name: " + _p1Name + "_  (Enter to finish)", px, 636f, ClAccent, 0.42f);
            Label(ui, "Original procedural art and synthesized audio - built with ALIS ImmediateModeGame", 46f, 682f, ClMuted, 0.42f);

            UiWidgets.Panel(ui, 876f, 44f, 356f, 628f, Theme, true, true);
            float x = 896f, w = 316f, y = 60f;
            Label(ui, "MAIN MENU", x + 2f, y, ClAccentSoft, 0.58f); y += 24f;
            if (Button(ui, x, y, w, 40f, "PLAY", true, true, 0.68f)) GoToScreen(PoolScreen.ModeSelect); y += 47f;
            if (Button(ui, x, y, w, 34f, "CONTINUE (AUTOSAVE)", false, true, 0.56f)) { if (LoadAutoMatch()) { _paused = false; _screen = PoolScreen.Game; } } y += 39f;
            if (Button(ui, x, y, w, 34f, "CAREER", false, true, 0.58f)) GoToScreen(PoolScreen.Career); y += 39f;
            if (Button(ui, x, y, w, 34f, "TOURNAMENTS", false, true, 0.58f)) GoToScreen(PoolScreen.Tournaments); y += 39f;
            if (Button(ui, x, y, w, 34f, "TRAINING & CHALLENGES", false, true, 0.52f)) { _trainingTab = 0; GoToScreen(PoolScreen.Training); } y += 39f;
            if (Button(ui, x, y, w, 34f, "SCENARIO EDITOR", false, true, 0.56f)) GoToScreen(PoolScreen.Editor); y += 39f;
            if (Button(ui, x, y, w, 34f, "STATISTICS", false, true, 0.58f)) GoToScreen(PoolScreen.Statistics); y += 39f;
            if (Button(ui, x, y, w, 34f, "CUSTOMIZATION", false, true, 0.56f)) GoToScreen(PoolScreen.Customization); y += 39f;
            if (Button(ui, x, y, w, 34f, "OPTIONS", false, true, 0.58f)) OpenOptions(PoolScreen.MainMenu); y += 39f;
            if (Button(ui, x, y, w, 34f, "LOAD MATCH", false, true, 0.58f)) OpenLoad(PoolScreen.MainMenu); y += 39f;
            if (Button(ui, x, y, w, 32f, "EXIT", false, true, 0.52f)) Context?.Exit();
            Label(ui, "Mouse aim  -  click to shoot", x + 2f, 636f, ClMuted, 0.4f);
        }

        /// <summary>
        /// Ranks the title using the specified rating
        /// </summary>
        /// <param name="rating">The rating</param>
        /// <returns>The string</returns>
        private static string RankTitle(int rating)
        {
            if (rating >= 1350) return "Legend";
            if (rating >= 1250) return "Master";
            if (rating >= 1150) return "Professional";
            if (rating >= 1050) return "Advanced";
            return "Amateur";
        }

        // ------------------------------------------------------------------
        //  Mode, player, difficulty and match setup screens
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the mode select using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawModeSelect(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_menu.bmp", 154);
            DrawHeader(ui, "SELECT GAME MODE", "Choose how you want to play. Rule sets are selected in the match setup after picking players and difficulty.");
            PoolGameMode[] modes = { PoolGameMode.QuickMatch, PoolGameMode.LocalMultiplayer, PoolGameMode.Career, PoolGameMode.Tournament, PoolGameMode.Practice, PoolGameMode.Challenge };
            for (int i = 0; i < modes.Length; i++)
            {
                PoolGameMode m = modes[i];
                float x = 48f + (i % 2) * 602f, y = 86f + (i / 2) * 172f;
                bool hover = Hover(x, y, 580f, 154f);
                UiWidgets.Panel(ui, x, y, 580f, 154f, Theme, hover || _modeCard == i, false);
                Label(ui, PoolNames.ModeName(m).ToUpperInvariant(), x + 18f, y + 12f, ClAccent, 0.74f);
                DrawWrapped(ui, ModeDescription(m), x + 18f, y + 48f, 540f, ClText, 0.54f, 5);
                if (hover && _leftPressed)
                {
                    _leftPressed = false; _modeCard = i; Sfx("Audio/ui_button.wav", 0.38f);
                    if (m == PoolGameMode.QuickMatch) { _selectedMode = PoolGameMode.QuickMatch; _playerSetupKind = 0; _selectedRules = RulesMode.EightBall; _draftConfig = RulesConfig.ForMode(_selectedRules); GoToScreen(PoolScreen.PlayerSelect); }
                    else if (m == PoolGameMode.LocalMultiplayer) { _selectedMode = PoolGameMode.LocalMultiplayer; _playerSetupKind = 1; _selectedRules = RulesMode.EightBall; _draftConfig = RulesConfig.ForMode(_selectedRules); GoToScreen(PoolScreen.PlayerSelect); }
                    else if (m == PoolGameMode.Career) GoToScreen(PoolScreen.Career);
                    else if (m == PoolGameMode.Tournament) GoToScreen(PoolScreen.Tournaments);
                    else if (m == PoolGameMode.Practice) { _trainingTab = 0; GoToScreen(PoolScreen.Training); }
                    else { _trainingTab = 1; GoToScreen(PoolScreen.Training); }
                }
            }
            if (Button(ui, 48f, 640f, 170f, 38f, "BACK", true, true, 0.54f)) GoToScreen(PoolScreen.MainMenu);
            Label(ui, "Six modes  -  nine rule sets  -  four AI difficulties  -  full local multiplayer", 1228f, 652f, ClMuted, 0.46f, UiTextAlign.Right);
        }

        /// <summary>
        /// Modes the description using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <returns>The string</returns>
        private static string ModeDescription(PoolGameMode m)
        {
            switch (m)
            {
                case PoolGameMode.QuickMatch: return "Jump straight to the table against an AI opponent. Pick your rule set, difficulty, table and cue, then break.";
                case PoolGameMode.LocalMultiplayer: return "Two players share the same screen and alternate shots. The active player is always highlighted in the HUD.";
                case PoolGameMode.Career: return "Start as a rookie and climb eight stages from local club nights to the Legend Final. Earn rating, coins and gear unlocks.";
                case PoolGameMode.Tournament: return "Enter a four- or eight-player knockout bracket with quarterfinals, semifinals and final. Rewards scale with difficulty.";
                case PoolGameMode.Practice: return "Free table, fourteen guided training exercises and saved scenarios. Reposition the cue ball with right-click and learn at your pace.";
                default: return "Six skill challenges: tough corner, carom, double drop, spin shot, clear the table and bank shot.";
            }
        }

        /// <summary>
        /// Draws the player select using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPlayerSelect(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_menu.bmp", 154);
            DrawHeader(ui, "SELECT PLAYERS", "Choose a solo match against the AI, local two-player alternation, or a three-player Cutthroat table.");
            string[] titles = { "SOLO VS AI", "LOCAL 2 PLAYERS", "CUTTHROAT 3 PLAYERS" };
            string[] descs =
            {
                "You control Player 1 and face an AI opponent. Difficulty is chosen on the next screen.",
                "Two humans share the keyboard and mouse. Turns alternate automatically with the active player highlighted.",
                "You face two AI rivals in Cutthroat: three groups of five balls, protect yours and eliminate the others."
            };
            for (int i = 0; i < 3; i++)
            {
                float x = 64f + i * 388f, y = 96f, w = 368f, h = 164f;
                bool hover = Hover(x, y, w, h);
                UiWidgets.Panel(ui, x, y, w, h, Theme, _playerSetupKind == i || hover, false);
                Label(ui, titles[i], x + 16f, y + 14f, _playerSetupKind == i ? ClAccent : ClText, 0.64f);
                DrawWrapped(ui, descs[i], x + 16f, y + 48f, w - 32f, ClMuted, 0.5f, 5);
                if (hover && _leftPressed) { _leftPressed = false; _playerSetupKind = i; _selectedRules = i == 1 ? RulesMode.EightBall : i == 2 ? RulesMode.Cutthroat : RulesMode.EightBall; _draftConfig = RulesConfig.ForMode(_selectedRules); _selectedMode = i == 1 ? PoolGameMode.LocalMultiplayer : PoolGameMode.QuickMatch; Sfx("Audio/ui_button.wav", 0.36f); }
            }
            UiWidgets.Panel(ui, 64f, 286f, 1132f, 318f, Theme, true, true);
            Label(ui, "PLAYER NAMES", 84f, 300f, ClAccentSoft, 0.58f);
            DrawNameField(ui, 0, "Player 1", _p1Name, 84f, 336f, 338f);
            DrawNameField(ui, 1, _selectedRules == RulesMode.Cutthroat ? "AI Rival 1" : "Player 2 / AI", _p2Name, 456f, 336f, 338f);
            DrawNameField(ui, 2, "Player 3 / AI", _p3Name, 828f, 336f, 338f);
            Label(ui, "Click a name field and type to change it. Press Enter to confirm.", 84f, 430f, ClMuted, 0.46f);
            string lineup = _playerSetupKind == 0 ? _p1Name + " (you)  vs  " + _p2Name + " (AI)" : _playerSetupKind == 1 ? _p1Name + " (human)  vs  " + _p2Name + " (human)" : _p1Name + " (you)  vs  " + _p2Name + " (AI)  vs  " + _p3Name + " (AI)";
            Label(ui, "Lineup: " + lineup, 84f, 462f, ClText, 0.56f);
            Label(ui, "Rule preview: " + PoolNames.RulesName(_selectedRules), 84f, 494f, ClAccent, 0.52f);
            if (_selectedRules == RulesMode.Cutthroat) DrawWrapped(ui, "Cutthroat always uses three players, each owning a block of five balls: 1-5, 6-10 and 11-15. The last player with balls on the table wins.", 84f, 526f, 1060f, ClMuted, 0.5f, 3);
            else if (_selectedRules == RulesMode.TenBall) DrawWrapped(ui, "10-ball uses balls 1-10 and the lowest ball must be contacted first. Called ball and pocket can be toggled in the match setup.", 84f, 526f, 1060f, ClMuted, 0.5f, 3);
            else DrawWrapped(ui, "You can change the rule set and rule options on the match setup screen after choosing the AI difficulty.", 84f, 526f, 1060f, ClMuted, 0.5f, 3);
            if (Button(ui, 64f, 640f, 180f, 42f, "BACK", false, true, 0.56f)) GoToScreen(PoolScreen.ModeSelect);
            if (Button(ui, 1016f, 640f, 180f, 42f, "NEXT: DIFFICULTY", true, true, 0.52f)) GoToScreen(PoolScreen.DifficultySelect);
        }

        /// <summary>
        /// Draws the name field using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="idx">The idx</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        private void DrawNameField(UiBatch ui, int idx, string label, string value, float x, float y, float w)
        {
            Label(ui, label, x, y - 22f, ClMuted, 0.44f);
            ui.Rect(x, y, w, 40f, new Color(8, 16, 12, 242));
            ui.Outline(x, y, w, 40f, 1f, _editingName == idx ? ClAccent : ClBorder);
            string text = string.IsNullOrEmpty(value) ? "_" : value + (_editingName == idx && ((int)(_time * 2f) % 2 == 0) ? "|" : string.Empty);
            Label(ui, text, x + 12f, y + 10f, ClText, 0.58f);
            if (Hover(x, y, w, 40f) && _leftPressed) { _leftPressed = false; _editingName = idx; Sfx("Audio/ui_button.wav", 0.3f); }
        }

        /// <summary>
        /// Draws the difficulty select using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDifficultySelect(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_tournament.bmp", 154);
            DrawHeader(ui, "SELECT AI DIFFICULTY", "The AI uses the same physics and rules as you. Higher levels simulate more candidates, use banks, spin and plan position.");
            AIDifficulty[] diffs = { AIDifficulty.Beginner, AIDifficulty.Intermediate, AIDifficulty.Advanced, AIDifficulty.Professional };
            string[] styles =
            {
                "Aims at accessible balls with noticeable error. Little planning and no advanced spin. Great for learning controls and rules.",
                "Evaluates direct pot lines, uses simple position play and avoids many fouls. Controls power reasonably.",
                "Calculates cut angles, considers one-rail banks, uses basic spin and values leaving a good next shot.",
                "Evaluates many direct, bank and safety candidates, applies advanced spin, plans cue-ball position and punishes mistakes."
            };
            for (int i = 0; i < diffs.Length; i++)
            {
                AIDifficulty d = diffs[i]; float x = 120f + (i % 2) * 530f, y = 96f + (i / 2) * 244f;
                bool hover = Hover(x, y, 510f, 224f);
                UiWidgets.Panel(ui, x, y, 510f, 224f, Theme, _selectedDifficulty == d || hover, false);
                Label(ui, PoolNames.DifficultyName(d).ToUpperInvariant(), x + 18f, y + 14f, _selectedDifficulty == d ? ClAccent : ClText, 0.8f);
                string stats = d == AIDifficulty.Beginner ? "Aim error: high  -  Direct shots only  -  No spin planning" : d == AIDifficulty.Intermediate ? "Aim error: medium  -  Direct shots  -  Basic spin" : d == AIDifficulty.Advanced ? "Aim error: low  -  Banks + safeties  -  Position planning" : "Aim error: minimal  -  Banks + safeties  -  Full planning";
                Label(ui, stats, x + 18f, y + 54f, ClAccentSoft, 0.46f);
                DrawWrapped(ui, styles[i], x + 18f, y + 84f, 474f, ClText, 0.52f, 5);
                if (hover && _leftPressed) { _leftPressed = false; _selectedDifficulty = d; Sfx("Audio/ui_button.wav", 0.36f); }
            }
            if (Button(ui, 120f, 628f, 180f, 42f, "BACK", false, true, 0.56f)) GoToScreen(PoolScreen.PlayerSelect);
            if (Button(ui, 980f, 628f, 180f, 42f, "NEXT: MATCH SETUP", true, true, 0.5f)) GoToScreen(PoolScreen.MatchSetup);
            Label(ui, "Local two-player matches ignore AI difficulty. In Cutthroat it controls both AI rivals.", 640f, 644f, ClMuted, 0.44f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the match setup using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMatchSetup(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_hall.bmp", 158);
            DrawHeader(ui, "MATCH SETUP", "Configure the rule set, rule variants and table before starting. Customization is visual only.");
            float lx = 44f, ly = 82f, lw = 656f;
            UiWidgets.Panel(ui, lx, ly, lw, 570f, Theme, true, true);
            float cx = lx + 18f, cy = ly + 12f, cw = lw - 36f;
            Label(ui, "RULE SET", cx, cy, ClAccentSoft, 0.58f); cy += 28f;
            if (Button(ui, cx, cy, 42f, 34f, "<", false, true, 0.54f)) ChangeSetupRules(-1);
            Label(ui, PoolNames.RulesName(_selectedRules), cx + cw * 0.5f, cy + 6f, ClAccent, 0.72f, UiTextAlign.Center);
            if (Button(ui, cx + cw - 42f, cy, 42f, 34f, ">", false, true, 0.54f)) ChangeSetupRules(1);
            cy += 44f;
            DrawWrapped(ui, RulesFactory.RulesSummary(_selectedRules), cx, cy, cw, ClText, 0.48f, 4);
            cy += 74f;
            Label(ui, "RULE OPTIONS", cx, cy, ClAccentSoft, 0.58f); cy += 28f;
            if (_selectedRules == RulesMode.NineBall || _selectedRules == RulesMode.QuickNine || _selectedRules == RulesMode.TenBall)
            {
                StepRow(ui, cx, cy, cw, 30f, "Race to racks", _draftConfig.RaceToRacks.ToString(), () => _draftConfig.RaceToRacks = Math.Max(1, _draftConfig.RaceToRacks - 1), () => _draftConfig.RaceToRacks = Math.Min(5, _draftConfig.RaceToRacks + 1), 0.48f); cy += 36f;
            }
            if (_selectedRules == RulesMode.StraightPool)
            {
                StepRow(ui, cx, cy, cw, 30f, "Target score", _draftConfig.StraightPoolTarget.ToString(), () => _draftConfig.StraightPoolTarget = Math.Max(5, _draftConfig.StraightPoolTarget - 5), () => _draftConfig.StraightPoolTarget = Math.Min(100, _draftConfig.StraightPoolTarget + 5), 0.48f); cy += 36f;
            }
            if (_selectedRules == RulesMode.OnePocket)
            {
                StepRow(ui, cx, cy, cw, 30f, "Target score", _draftConfig.OnePocketTarget.ToString(), () => _draftConfig.OnePocketTarget = Math.Max(1, _draftConfig.OnePocketTarget - 1), () => _draftConfig.OnePocketTarget = Math.Min(20, _draftConfig.OnePocketTarget + 1), 0.48f); cy += 36f;
            }
            if (_selectedRules == RulesMode.TenBall)
            {
                ToggleRow(ui, cx, cy, cw, 30f, "Call ball and pocket (called-shot 10-ball)", _draftConfig.CallShot, () => _draftConfig.CallShot = !_draftConfig.CallShot, 0.48f); cy += 36f;
            }
            if (_selectedRules != RulesMode.FreePractice && _selectedRules != RulesMode.QuickNine && _selectedRules != RulesMode.SimplifiedEightBall)
            {
                ToggleRow(ui, cx, cy, cw, 30f, "Require a ball to reach a cushion after contact", _draftConfig.RequireRailAfterContact, () => _draftConfig.RequireRailAfterContact = !_draftConfig.RequireRailAfterContact, 0.46f); cy += 36f;
            }
            if (_selectedRules != RulesMode.FreePractice)
            {
                ToggleRow(ui, cx, cy, cw, 30f, "Break must drive four balls to cushions", _draftConfig.BreakRequiresFourCushions, () => _draftConfig.BreakRequiresFourCushions = !_draftConfig.BreakRequiresFourCushions, 0.46f); cy += 36f;
            }
            if (_selectedRules == RulesMode.SimplifiedEightBall)
            {
                ToggleRow(ui, cx, cy, cw, 30f, "Pocketing an opponent's ball is a foul", _draftConfig.SimplifiedOpponentBallFoul, () => _draftConfig.SimplifiedOpponentBallFoul = !_draftConfig.SimplifiedOpponentBallFoul, 0.46f); cy += 36f;
            }
            cy += 6f;
            Label(ui, "RULES QUICK GUIDE", cx, cy, ClAccentSoft, 0.54f); cy += 24f;
            DrawWrapped(ui, RulesGuide(_selectedRules), cx, cy, cw, ClMuted, 0.44f, 6);

            float rx = 720f, ry = 82f, rw = 516f;
            UiWidgets.Panel(ui, rx, ry, rw, 570f, Theme, true, true);
            float sx = rx + 18f, sy = ry + 12f, sw = rw - 36f;
            Label(ui, "MATCH SUMMARY", sx, sy, ClAccentSoft, 0.58f); sy += 28f;
            string opponent = _selectedRules == RulesMode.Cutthroat ? _p2Name + " (AI) + " + _p3Name + " (AI)" : (_playerSetupKind == 1 ? _p2Name + " (local human)" : _p2Name + " (AI)");
            string[,] rows =
            {
                { "Mode", PoolNames.ModeName(_selectedMode) }, { "Rule set", PoolNames.RulesName(_selectedRules) }, { "AI difficulty", PoolNames.DifficultyName(_selectedDifficulty) },
                { "Player 1", _p1Name + " (you)" }, { "Opponent(s)", opponent }, { "Players", _selectedRules == RulesMode.Cutthroat ? "3" : "2" },
                { "Table", TableCatalog.Get(_config.Profile.SelectedTable).Name }, { "Ball set", BallSetCatalog.Get(_config.Profile.SelectedBallSet).Name }, { "Cue", CueCatalog.Get(_config.Profile.SelectedCue).Name }
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float rowY = sy + i * 29f; ui.Rect(sx, rowY, sw, 25f, new Color(8, 16, 12, 230));
                Label(ui, rows[i, 0], sx + 8f, rowY + 4f, ClMuted, 0.44f); Label(ui, rows[i, 1], sx + sw - 8f, rowY + 4f, ClText, 0.44f, UiTextAlign.Right);
            }
            sy += 9 * 29f + 12f;
            // Mini table/ball preview.
            TableDef td = TableCatalog.Get(_config.Profile.SelectedTable);
            ui.Rect(sx, sy, sw, 86f, new Color(td.WoodR, td.WoodG, td.WoodB, 255));
            ui.Rect(sx + 10f, sy + 10f, sw - 20f, 66f, new Color(td.FeltR, td.FeltG, td.FeltB, 255));
            Image feltImg = GetImage(td.FeltAsset); if (feltImg != null) ui.Image(feltImg, sx + 10f, sy + 10f, sw - 20f, 66f);
            for (int i = 0; i < 5; i++)
            {
                Image b = GetImage("Balls/ball_" + new[] { 0, 8, 9, 3, 11 }[i] + ".bmp");
                if (b != null) ui.Image(b, sx + 28f + i * 46f, sy + 32f, 38f, 38f);
            }
            sy += 104f;
            if (Button(ui, sx, sy, sw, 42f, "START MATCH", true, true, 0.64f)) StartConfiguredMatch();
            sy += 50f;
            if (Button(ui, sx, sy, 242f, 34f, "CUSTOMIZE LOOKS", false, true, 0.46f)) GoToScreen(PoolScreen.Customization);
            if (Button(ui, sx + 250f, sy, 248f, 34f, "OPTIONS", false, true, 0.46f)) OpenOptions(PoolScreen.MatchSetup);
            sy += 44f;
            Label(ui, "Rules are enforced by dedicated rule engines, independent from the physics simulation.", sx, sy, ClMuted, 0.4f);
            if (Button(ui, 44f, 662f, 170f, 38f, "BACK", false, true, 0.54f)) GoToScreen(PoolScreen.DifficultySelect);
            if (Button(ui, 1044f, 662f, 192f, 38f, "MODE SELECT", false, true, 0.48f)) GoToScreen(PoolScreen.ModeSelect);
        }

        /// <summary>
        /// Changes the setup rules using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        private void ChangeSetupRules(int delta)
        {
            RulesMode[] all = (RulesMode[])Enum.GetValues(typeof(RulesMode));
            int idx = Array.IndexOf(all, _selectedRules);
            idx = (idx + delta + all.Length) % all.Length;
            _selectedRules = all[idx];
            _draftConfig = RulesConfig.ForMode(_selectedRules);
            if (_selectedRules == RulesMode.Cutthroat) { _playerSetupKind = 0; _selectedMode = PoolGameMode.QuickMatch; }
            else if (_selectedMode == PoolGameMode.QuickMatch && _playerSetupKind == 0) { }
            _selectedMode = _playerSetupKind == 1 ? PoolGameMode.LocalMultiplayer : PoolGameMode.QuickMatch;
            Sfx("Audio/power_adjust.wav", 0.3f);
        }

        /// <summary>
        /// Ruleses the guide using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <returns>The string</returns>
        private static string RulesGuide(RulesMode m)
        {
            switch (m)
            {
                case RulesMode.EightBall: return "Open table until the first legal pocket assigns solids (1-7) or stripes (9-15). Hit your group first, then the 8-ball after clearing it. Early 8-ball or 8 on a foul loses. Fouls give ball in hand.";
                case RulesMode.SimplifiedEightBall: return "Arcade 8-ball: groups assign on the first legal pocket, no rail-after-contact requirement, and pocketing an opponent's ball is a foul. Great for fast games.";
                case RulesMode.NineBall: return "Always contact the lowest-numbered ball first. Any legally pocketed ball continues the turn, and a legal 9-ball wins the rack. Fouls give ball in hand; the 9 is spotted if pocketed on a foul.";
                case RulesMode.QuickNine: return "Fast single-rack 9-ball: lowest ball first, no rail-after-contact requirement, pocket the 9 legally to win immediately.";
                case RulesMode.TenBall: return "Balls 1-10, lowest ball first. Optionally call a ball and pocket: wrong-pocket or uncalled pocketed balls are spotted and the turn passes. Legal 10-ball wins.";
                case RulesMode.StraightPool: return "Any object ball is legal. Each pocketed ball scores one point; fouls cost one point and spot pocketed balls. Reach the target score. When one ball remains, re-rack 14; clearing all re-racks all 15.";
                case RulesMode.OnePocket: return "Any ball is legal, but only balls pocketed in your assigned foot corner pocket score. Balls in other pockets are spotted. Fouls cost a point and give ball in hand.";
                case RulesMode.Cutthroat: return "Three players own five balls each. Pocket rivals' balls while protecting yours. A player is eliminated when all their balls are gone; the last player with balls wins.";
                default: return "No fouls or turn pressure. Right-click the table to move the cue ball anywhere. Full trajectory prediction is available for experimentation.";
            }
        }

        // ------------------------------------------------------------------
        //  Gameplay HUD and side panel
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the gameplay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameplay(UiBatch ui)
        {
            if (_game.Physics == null || _game.Match == null) { DrawBackground(ui, "Backgrounds/bg_hall.bmp", 150); DrawHeader(ui, "POOL LEGENDS", "No match loaded."); if (Button(ui, 48f, 92f, 180f, 40f, "MAIN MENU", true, true, 0.56f)) GoToScreen(PoolScreen.MainMenu); return; }
            DrawBackground(ui, "Backgrounds/bg_hall.bmp", 176);
            TableLayout layout = GetTableLayout();
            DrawTableScene(ui, layout, _game.Physics, true, true);
            DrawTopHud(ui);
            DrawSidePanel(ui);
            DrawBottomBar(ui);
        }

        /// <summary>
        /// Draws the top hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTopHud(UiBatch ui)
        {
            MatchState m = _game.Match;
            ui.Rect(0f, 0f, DesignW, 70f, new Color(6, 14, 10, 240));
            ui.Rect(0f, 69f, DesignW, 1f, ClBorder);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 6f, 4f, 60f, 60f);
            int pc = Math.Max(1, m.Players.Count);
            float cardsStart = 70f;
            float gap = 8f;
            float cardsTotal = pc == 1 ? 320f : pc == 2 ? 600f : 600f;
            float cardW = (cardsTotal - gap * (pc - 1)) / pc;
            for (int i = 0; i < pc; i++)
            {
                float x = cardsStart + i * (cardW + gap);
                DrawPlayerCard(ui, i, x, 6f, cardW, 58f);
            }
            float cx = cardsStart + cardsTotal + 14f;
            float cw = 1198f - cx;
            Label(ui, PoolNames.ModeName(_game.Setup.Mode).ToUpperInvariant() + "  -  " + PoolNames.RulesName(_game.Setup.Rules).ToUpperInvariant(), cx, 8f, ClAccent, 0.52f);
            Label(ui, "Time " + TimeStr(_game.ElapsedSeconds) + "   Shots " + _game.Match.ShotNumber + "   Table: " + CurrentTableDef.Name, cx, 32f, ClMuted, 0.4f);
            if (_game.Match.IsBallInHand) Label(ui, "BALL IN HAND - click table to place cue ball", cx, 50f, ClWarn, 0.42f);
            else Label(ui, _game.GetObjectiveText(), cx, 50f, ClText, 0.4f);
            if (Button(ui, 1210f, 14f, 58f, 38f, "II", false, true, 0.56f)) TogglePause();
        }

        /// <summary>
        /// Draws the player card using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="index">The index</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        private void DrawPlayerCard(UiBatch ui, int index, float x, float y, float w, float h)
        {
            MatchState m = _game.Match;
            if (index >= m.Players.Count) return;
            PlayerState p = m.Players[index];
            bool active = index == m.CurrentPlayerIndex && !m.GameOver;
            bool winner = m.GameOver && index == m.WinnerIndex;
            Color accent = active ? ClAccent : winner ? ClGood : ClBorder;
            ui.Rect(x, y, w, h, new Color(10, 22, 16, active ? 250 : 222));
            ui.Rect(x, y, 4f, h, accent);
            if (active || winner) ui.Outline(x, y, w, h, 1.5f, A(accent, 220));
            Label(ui, (p.IsAI ? "AI  " : "HUMAN  ") + p.Name, x + 12f, y + 5f, active || winner ? ClAccent : ClText, 0.5f);
            string group = m.Rules == RulesMode.EightBall || m.Rules == RulesMode.SimplifiedEightBall ? PoolNames.GroupName(p.Group) : m.Rules == RulesMode.Cutthroat ? "Group " + (index + 1) + " (" + CutthroatRules.OwnerOfBall(1) + ")" : "Score " + p.Score;
            if (m.Rules == RulesMode.Cutthroat) group = "Balls " + (index * 5 + 1) + "-" + (index * 5 + 5) + "  Left " + _game.Physics.Balls.Count(b => b.Active && b.Id >= index * 5 + 1 && b.Id <= index * 5 + 5);
            Label(ui, group + "   Fouls " + p.Fouls, x + 12f, y + 28f, p.Eliminated ? ClBad : ClMuted, 0.4f);
            Label(ui, "Pocketed " + p.BallsPocketed + (m.Rules == RulesMode.NineBall || m.Rules == RulesMode.QuickNine || m.Rules == RulesMode.TenBall ? "  Racks " + p.RacksWon : string.Empty), x + 12f, y + 44f, p.Eliminated ? ClBad : ClMuted, 0.36f);
            if (active) UiWidgets.Chip(ui, x + w - 58f, y + 6f, 50f, 20f, "TURN", Theme, ClAccent, 0.3f);
            if (p.Eliminated) UiWidgets.Chip(ui, x + w - 80f, y + 6f, 72f, 20f, "OUT", Theme, ClBad, 0.3f);
        }

        /// <summary>
        /// Draws the side panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSidePanel(UiBatch ui)
        {
            MatchState m = _game.Match;
            float x = 1026f, y = 74f, w = 242f, h = 584f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            float cx = x + 12f, cy = y + 10f, cw = w - 24f;
            bool humanCanAct = !m.GameOver && !_game.IsAiTurn && !_game.IsShotInProgress && !IsResultOverlayVisible();
            // Power.
            Label(ui, "POWER  " + Math.Round(_game.CurrentPower * 100) + "%", cx, cy, ClAccent, 0.48f);
            if (_config.Settings.ShowPowerBar) DrawBar(ui, cx, cy + 19f, cw, 10f, _game.CurrentPower, _game.CurrentPower > 0.8f ? ClWarn : ClAccentSoft);
            else ui.Outline(cx, cy + 19f, cw, 10f, 1f, A(ClBorder, 170));
            if (Button(ui, cx, cy + 35f, 34f, 24f, "-", false, true, 0.44f)) _game.AdjustPower(-0.04f);
            if (Button(ui, cx + 38f, cy + 35f, 54f, 24f, "25%", false, true, 0.36f)) _game.SetPower(0.25f);
            if (Button(ui, cx + 96f, cy + 35f, 54f, 24f, "55%", false, true, 0.36f)) _game.SetPower(0.55f);
            if (Button(ui, cx + 154f, cy + 35f, 54f, 24f, "85%", false, true, 0.36f)) _game.SetPower(0.85f);
            if (Button(ui, cx + cw - 34f, cy + 35f, 34f, 24f, "+", false, true, 0.44f)) _game.AdjustPower(0.04f);
            cy += 68f;
            // Spin pad.
            Label(ui, "TIP CONTACT", cx, cy, ClAccentSoft, 0.46f);
            float padSize = 122f, padX = cx + (cw - padSize) * 0.5f, padY = cy + 22f;
            ui.Rect(padX - 4f, padY - 4f, padSize + 8f, padSize + 8f, new Color(7, 16, 12, 220));
            ui.Outline(padX - 4f, padY - 4f, padSize + 8f, padSize + 8f, 1f, ClBorder);
            Image cueImg = GetImage("Balls/ball_0.bmp");
            if (cueImg != null) ui.Image(cueImg, padX, padY, padSize, padSize);
            else ui.Rect(padX, padY, padSize, padSize, new Color(240, 236, 220, 255));
            float centerX = padX + padSize * 0.5f, centerY = padY + padSize * 0.5f, padR = padSize * 0.5f - 10f;
            ui.Line(centerX - padR, centerY, centerX + padR, centerY, 1f, new Color(20, 40, 34, 110));
            ui.Line(centerX, centerY - padR, centerX, centerY + padR, 1f, new Color(20, 40, 34, 110));
            ui.Outline(centerX - 12f, centerY - 12f, 24f, 24f, 1f, new Color(20, 40, 34, 90));
            float dotX = centerX + _game.SideSpin * padR, dotY = centerY - _game.TopSpin * padR;
            ui.Rect(dotX - 5f, dotY - 5f, 10f, 10f, new Color(226, 68, 60, 255));
            ui.Outline(dotX - 6f, dotY - 6f, 12f, 12f, 1.5f, new Color(255, 240, 230, 240));
            // Spin pad click/drag.
            if (humanCanAct)
            {
                if (_leftPressed && _mouseValid && _mouseX >= padX && _mouseX <= padX + padSize && _mouseY >= padY && _mouseY <= padY + padSize)
                {
                    _leftPressed = false; _spinPadDragging = true;
                }
                if (_spinPadDragging && _leftDown && _mouseValid)
                {
                    float sx = (_mouseX - centerX) / padR, sy = -( _mouseY - centerY) / padR;
                    float len = PoolMath.Length(sx, sy);
                    if (len > 1f) { sx /= len; sy /= len; }
                    _game.SetSpin(sx, sy, _game.Masse);
                    if (_time - _lastSpinSound > 0.08f) { Sfx("Audio/spin_adjust.wav", 0.3f); _lastSpinSound = _time; }
                }
                if (!_leftDown) _spinPadDragging = false;
            }
            else { _spinPadDragging = false; }
            cy = padY + padSize + 8f;
            Label(ui, "Side " + _game.SideSpin.ToString("+0.00;-0.00;0.00", Inv) + "  Top " + _game.TopSpin.ToString("+0.00;-0.00;0.00", Inv) + "  Masse " + _game.Masse.ToString("+0.00;-0.00;0.00", Inv), cx, cy, ClMuted, 0.38f); cy += 18f;
            if (Button(ui, cx, cy, 64f, 22f, "CENTRE", false, true, 0.34f)) _game.SetSpin(0f, 0f, 0f);
            if (Button(ui, cx + 68f, cy, 48f, 22f, "M-", false, true, 0.36f)) _game.SetSpin(_game.SideSpin, _game.TopSpin, _game.Masse - 0.15f);
            if (Button(ui, cx + 120f, cy, 48f, 22f, "M+", false, true, 0.36f)) _game.SetSpin(_game.SideSpin, _game.TopSpin, _game.Masse + 0.15f);
            if (Button(ui, cx + 172f, cy, 46f, 22f, "HELP " + ((int)_config.Settings.AimHelp + 1), false, true, 0.32f)) CycleAimHelp();
            cy += 28f;
            // AIM HELP label.
            Label(ui, "AIM: " + PoolNames.HelpName(_config.Settings.AimHelp), cx, cy, ClCyan, 0.38f); cy += 20f;
            // Info / feedback box.
            ui.Rect(cx, cy, cw, 86f, new Color(7, 16, 12, 228));
            ui.Outline(cx, cy, cw, 86f, 1f, A(ClBorder, 180));
            string info = string.Empty;
            if (_game.TrainingActive && _game.Training != null && _game.Training.Current != null)
            {
                ExerciseDef d = _game.Training.Current;
                info = "TRAINING " + _game.Training.CurrentIndex + "/" + _game.Training.Exercises.Count + " - " + d.Name + "\nAttempt " + Math.Min(d.MaxAttempts, _game.Training.AttemptsUsed + 1) + "/" + d.MaxAttempts + "  Shots " + _game.Training.ShotsUsed + "/" + d.MaxShots + "\n" + Truncate(_game.LastMessage, 90);
            }
            else if (_game.ChallengeActive && _game.Challenges != null && _game.Challenges.Current != null)
            {
                ChallengeDef d = _game.Challenges.Current;
                info = "CHALLENGE - " + d.Name + "\nAttempt " + Math.Min(d.MaxAttempts, _game.Challenges.AttemptsUsed + 1) + "/" + d.MaxAttempts + "  Shots " + _game.Challenges.ShotsUsed + "/" + d.MaxShots + "\n" + Truncate(_game.LastMessage, 90);
            }
            else if (_game.IsAiTurn) info = "OPPONENT TURN\n" + (_game.AiPreparing ? "AI is lining up the shot - pullback " + Math.Round(PoolMath.Clamp01(_game.AiThinkTimer / Math.Max(0.1f, _game.AiThinkSeconds)) * 100) + "%" : "Opponent is thinking...");
            else info = Truncate(_game.LastMessage, 190);
            DrawWrapped(ui, info, cx + 5f, cy + 5f, cw - 10f, ClText, 0.38f, 4);
            cy += 92f;
            // Shot history.
            Label(ui, "SHOT HISTORY", cx, cy, ClAccentSoft, 0.44f); cy += 18f;
            int shown = 0;
            for (int i = _game.History.Count - 1; i >= 0 && shown < 4; i--)
            {
                ShotHistoryEntry hist = _game.History[i];
                Color hc = hist.Foul ? ClBad : hist.ContinueTurn ? ClGood : ClMuted;
                string balls = hist.PocketedBalls.Count > 0 ? " P" + string.Join(",", hist.PocketedBalls) : string.Empty;
                string line = "#" + hist.ShotNumber + " " + (hist.PlayerIndex == 0 ? "P1" : hist.PlayerIndex == 1 ? "P2" : "P3") + " " + Math.Round(hist.Power * 100) + "%" + balls + (hist.Foul ? " FOUL" : string.Empty);
                Label(ui, Truncate(line, 42), cx, cy, hc, 0.36f);
                cy += 15f;
                shown++;
            }
            if (shown == 0) { Label(ui, "No shots yet.", cx, cy, ClMuted, 0.38f); cy += 15f; }
            // Result of last shot message handled in info box; remaining vertical space is breathing room.
        }

        /// <summary>
        /// The last spin sound
        /// </summary>
        private float _lastSpinSound;
        /// <summary>
        /// The spin pad dragging
        /// </summary>
        private bool _spinPadDragging;

        /// <summary>
        /// Truncates the s
        /// </summary>
        /// <param name="s">The </param>
        /// <param name="max">The max</param>
        /// <returns>The string</returns>
        private static string Truncate(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            s = s.Replace("\n", " ");
            if (s.Length <= max) return s;
            return s.Substring(0, Math.Max(0, max - 3)) + "...";
        }

        /// <summary>
        /// Draws the bottom bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBottomBar(UiBatch ui)
        {
            ui.Rect(0f, 664f, DesignW, 56f, new Color(6, 14, 10, 238));
            ui.Rect(0f, 664f, DesignW, 1f, ClBorder);
            if (Button(ui, 12f, 676f, 96f, 32f, "RESTART", false, true, 0.42f)) RestartCurrentMatch();
            if (Button(ui, 114f, 676f, 92f, 32f, "SAVE", false, true, 0.42f)) OpenLoad(PoolScreen.Game);
            if (Button(ui, 212f, 676f, 92f, 32f, "LOAD", false, true, 0.42f)) OpenLoad(PoolScreen.Game);
            if (Button(ui, 310f, 676f, 100f, 32f, "OPTIONS", false, true, 0.4f)) OpenOptions(PoolScreen.Game);
            if (Button(ui, 416f, 676f, 92f, 32f, "PAUSE", true, true, 0.42f)) TogglePause();
            string hint = _config.Settings.ShowHudHints ? "Mouse aim / click or Space: shoot  |  W/S: power  |  A/D or arrows: rotate aim  |  Q/E: side spin  |  R/F: top/back  |  Z/X: masse  |  G: centre  |  T: aim help  |  Right-click in practice: move cue ball" : "Esc: pause  |  F5: quick save  |  F9: quick load";
            DrawWrapped(ui, hint, 520f, 676f, 746f, ClMuted, 0.38f, 2);
        }

        // ------------------------------------------------------------------
        //  Pause and result overlays
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the pause overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseOverlay(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, DesignW, DesignH, 180, new Color(0, 0, 0, 255));
            UiWidgets.Panel(ui, 360f, 100f, 560f, 520f, Theme, true, true);
            Label(ui, "PAUSED", 640f, 118f, ClAccent, 1.18f, UiTextAlign.Center);
            Label(ui, PoolNames.ModeName(_game.Setup.Mode) + "  -  " + PoolNames.RulesName(_game.Setup.Rules) + "  -  " + TimeStr(_game.ElapsedSeconds), 640f, 158f, ClMuted, 0.52f, UiTextAlign.Center);
            float x = 410f, y = 198f, w = 460f;
            if (Button(ui, x, y, w, 42f, "RESUME", true, true, 0.66f)) _paused = false; y += 50f;
            if (Button(ui, x, y, w, 36f, "RESTART MATCH", false, true, 0.56f)) RestartCurrentMatch(); y += 44f;
            if (Button(ui, x, y, w, 36f, "SAVE MATCH (SLOT 1)", false, true, 0.54f)) SaveMatchSlot(1); y += 44f;
            if (Button(ui, x, y, w, 36f, "SAVE / LOAD SLOTS", false, true, 0.54f)) OpenLoad(PoolScreen.Game); y += 44f;
            if (Button(ui, x, y, w, 36f, "OPTIONS", false, true, 0.56f)) OpenOptions(PoolScreen.Game); y += 44f;
            if (Button(ui, x, y, w, 36f, "MAIN MENU", false, true, 0.56f)) ExitToMenu();
            Label(ui, "Esc resumes. Mouse aim, click or Space shoots, F5 quick-saves, F9 quick-loads.", 640f, 584f, ClMuted, 0.4f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the result overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawResultOverlay(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, DesignW, DesignH, 188, new Color(0, 0, 0, 255));
            UiWidgets.Panel(ui, 326f, 92f, 628f, 536f, Theme, true, true);
            Color titleCol = _resultWon ? ClGood : ClBad;
            Label(ui, _resultTitle, 640f, 110f, titleCol, 1.08f, UiTextAlign.Center);
            string subtitle = _game.TrainingActive && _game.Training != null && _game.Training.Current != null ? _game.Training.Current.Name :
                _game.ChallengeActive && _game.Challenges != null && _game.Challenges.Current != null ? _game.Challenges.Current.Name :
                (_game.Setup.Player1Name + " vs " + _game.Setup.Player2Name + "  -  " + PoolNames.RulesName(_game.Setup.Rules));
            Label(ui, subtitle, 640f, 152f, ClAccent, 0.62f, UiTextAlign.Center);
            float y = 186f;
            if (_game.TrainingActive && _game.Training != null && _game.Training.Current != null)
            {
                TrainingManager t = _game.Training;
                string[,] rows = { { "Exercise", t.Current.Name }, { "Category", t.Current.Category }, { "Attempts used", t.AttemptsUsed + " / " + t.Current.MaxAttempts }, { "Score", t.Score.ToString(Inv) }, { "Stars", t.BestStars + " / 3" } };
                DrawResultRows(ui, rows, ref y);
                DrawWrapped(ui, t.LastFeedback, 366f, y + 8f, 548f, ClText, 0.52f, 4);
            }
            else if (_game.ChallengeActive && _game.Challenges != null && _game.Challenges.Current != null)
            {
                ChallengeManager c = _game.Challenges;
                string[,] rows = { { "Challenge", c.Current.Name }, { "Attempts used", c.AttemptsUsed + " / " + c.Current.MaxAttempts }, { "Score", c.Score.ToString(Inv) }, { "Coins earned", Money(c.CoinsEarned) }, { "Rating earned", "+" + c.RatingEarned } };
                DrawResultRows(ui, rows, ref y);
                DrawWrapped(ui, c.LastFeedback, 366f, y + 8f, 548f, ClText, 0.52f, 4);
            }
            else if (_lastSummary != null)
            {
                MatchSummary s = _lastSummary;
                string[,] rows =
                {
                    { "Mode / Rules", PoolNames.ModeName(s.Mode) + "  -  " + PoolNames.RulesName(s.Rules) }, { "Opponent", s.Opponent },
                    { "Score", s.PlayerScore + "  -  " + s.OpponentScore }, { "Balls pocketed / Fouls / Shots", s.BallsPocketed + " / " + s.Fouls + " / " + s.Shots },
                    { "Accuracy (non-foul shots)", Pct(s.Shots > 0 ? (s.Shots - s.Fouls) * 100.0 / s.Shots : 0) }, { "Best run", s.BestRun.ToString(Inv) },
                    { "Match time", TimeStr((float)s.Seconds) }, { "Rewards", _lastRewardMessage }
                };
                DrawResultRows(ui, rows, ref y);
                if (!string.IsNullOrEmpty(_lastCareerSummary) && _game.Setup.Mode == PoolGameMode.Career) DrawWrapped(ui, _lastCareerSummary, 366f, y + 8f, 548f, ClAccentSoft, 0.48f, 3);
                if (_lastTournamentReport != null) DrawWrapped(ui, _lastTournamentReport.Message + (string.IsNullOrEmpty(_lastTournamentReport.ChampionName) ? string.Empty : " Champion: " + _lastTournamentReport.ChampionName), 366f, y + 8f, 548f, ClAccentSoft, 0.48f, 3);
            }
            float by = 542f;
            if (_game.TrainingActive)
            {
                if (Button(ui, 360f, by, 160f, 40f, "RETRY", false, true, 0.52f)) RestartCurrentMatch();
                if (Button(ui, 534f, by, 190f, 40f, "NEXT EXERCISE", true, _game.Training.CurrentIndex + 1 < _game.Training.Exercises.Count, 0.48f)) StartTrainingIndex(_game.Training.CurrentIndex + 1);
                if (Button(ui, 738f, by, 180f, 40f, "TRAINING MENU", false, true, 0.46f)) DismissResultAndGo(PoolScreen.Training, 0);
                Label(ui, "Training progress and best scores are saved to your profile.", 640f, 594f, ClMuted, 0.42f, UiTextAlign.Center);
            }
            else if (_game.ChallengeActive)
            {
                if (Button(ui, 360f, by, 180f, 40f, "RETRY CHALLENGE", false, true, 0.48f)) RestartCurrentMatch();
                if (Button(ui, 554f, by, 190f, 40f, "CHALLENGES MENU", true, true, 0.46f)) DismissResultAndGo(PoolScreen.Training, 1);
                if (Button(ui, 758f, by, 160f, 40f, "MAIN MENU", false, true, 0.46f)) ExitToMenu();
                Label(ui, "Challenge rewards are applied once per completion.", 640f, 594f, ClMuted, 0.42f, UiTextAlign.Center);
            }
            else if (_game.Setup.Mode == PoolGameMode.Career)
            {
                if (Button(ui, 360f, by, 250f, 40f, "CONTINUE CAREER", true, true, 0.52f)) DismissResultAndGo(PoolScreen.Career);
                if (Button(ui, 626f, by, 294f, 40f, "MAIN MENU", false, true, 0.5f)) ExitToMenu();
                Label(ui, "Progression, rewards and unlocks have been saved.", 640f, 594f, ClMuted, 0.42f, UiTextAlign.Center);
            }
            else if (_game.Setup.Mode == PoolGameMode.Tournament)
            {
                if (Button(ui, 360f, by, 250f, 40f, "CONTINUE TOURNAMENT", true, true, 0.5f)) DismissResultAndGo(PoolScreen.Tournaments);
                if (Button(ui, 626f, by, 294f, 40f, "MAIN MENU", false, true, 0.5f)) ExitToMenu();
                Label(ui, "Tournament bracket and rewards have been updated.", 640f, 594f, ClMuted, 0.42f, UiTextAlign.Center);
            }
            else
            {
                if (Button(ui, 360f, by, 250f, 40f, "REMATCH", true, true, 0.54f)) RestartCurrentMatch();
                if (Button(ui, 626f, by, 294f, 40f, "MAIN MENU", false, true, 0.5f)) ExitToMenu();
                Label(ui, "Statistics have been recorded to your player profile.", 640f, 594f, ClMuted, 0.42f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the result rows using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rows">The rows</param>
        /// <param name="y">The </param>
        private void DrawResultRows(UiBatch ui, string[,] rows, ref float y)
        {
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float ry = y + i * 28f;
                ui.Rect(360f, ry, 560f, 24f, new Color(7, 16, 12, 232));
                Label(ui, rows[i, 0], 370f, ry + 4f, ClMuted, 0.42f);
                Label(ui, rows[i, 1], 910f, ry + 4f, ClText, 0.42f, UiTextAlign.Right);
            }
            y += rows.GetLength(0) * 28f + 3f;
        }

        // ------------------------------------------------------------------
        //  Career and tournament screens
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the career using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCareer(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_tournament.bmp", 170);
            DrawHeader(ui, "CAREER MODE", "Climb eight stages from Rookie Night to the Legend Final. Win to earn rating, coins and exclusive unlocks.");
            PoolProfile p = _config.Profile; p.EnsureDefaults();
            UiWidgets.Panel(ui, 40f, 82f, 620f, 574f, Theme, true, true);
            float cx = 60f, cy = 96f, cw = 580f;
            Label(ui, "CAREER LADDER", cx, cy, ClAccentSoft, 0.58f); cy += 28f;
            for (int i = 0; i < CareerCatalog.Stages.Length; i++)
            {
                CareerStageDef s = CareerCatalog.Stages[i];
                bool done = i < p.CareerStageIndex, current = i == p.CareerStageIndex;
                float ry = cy + i * 56f;
                ui.Rect(cx, ry, cw, 50f, new Color(8, 16, 12, done ? (int)214 : current ? (int)244 : 190));
                ui.Rect(cx, ry, 4f, 50f, done ? ClGood : current ? ClAccent : ClBorder);
                if (current) ui.Outline(cx, ry, cw, 50f, 1.5f, ClAccent);
                Label(ui, (i + 1) + ". " + s.Title + (done ? "  [CLEARED]" : current ? "  [CURRENT]" : string.Empty), cx + 14f, ry + 5f, done ? ClGood : current ? ClAccent : ClMuted, 0.5f);
                Label(ui, "vs " + s.OpponentName + "  -  " + PoolNames.DifficultyName(s.Difficulty) + "  -  " + PoolNames.RulesName(s.Rules) + (s.RaceToRacks > 1 ? " (race " + s.RaceToRacks + ")" : string.Empty), cx + 14f, ry + 27f, ClMuted, 0.4f);
                Label(ui, "+" + s.RewardCoins + " coins  +" + s.RewardRating + " rating", cx + cw - 12f, ry + 16f, current ? ClAccent : ClMuted, 0.4f, UiTextAlign.Right);
            }
            Label(ui, "Visual reward unlocks are granted automatically on stage wins; special stages also unlock tables, cues and ball sets.", cx, 626f, ClMuted, 0.4f);

            UiWidgets.Panel(ui, 686f, 82f, 552f, 574f, Theme, true, true);
            float rx = 706f, ry2 = 96f, rw = 512f;
            Label(ui, "YOUR CAREER", rx, ry2, ClAccentSoft, 0.58f); ry2 += 28f;
            Label(ui, p.PlayerName + "  -  Rating " + p.Rating + "  -  " + RankTitle(p.Rating) + "  -  " + Money(p.Coins) + " coins", rx, ry2, ClText, 0.56f); ry2 += 26f;
            Label(ui, "Stages cleared " + p.CareerStageIndex + "/" + CareerCatalog.Stages.Length + "   Tournaments won " + p.TournamentsCompleted + "   Achievements " + p.Achievements.Count, rx, ry2, ClMuted, 0.44f); ry2 += 30f;
            CareerStageDef stage = CareerManager.CurrentStage(p);
            if (stage != null)
            {
                ui.Rect(rx, ry2, rw, 190f, new Color(8, 16, 12, 232));
                ui.Outline(rx, ry2, rw, 190f, 1.5f, ClAccent);
                Label(ui, "NEXT MATCH: " + stage.Title, rx + 14f, ry2 + 10f, ClAccent, 0.6f);
                Label(ui, "Opponent: " + stage.OpponentName + "   (" + PoolNames.DifficultyName(stage.Difficulty) + ")", rx + 14f, ry2 + 42f, ClText, 0.48f);
                Label(ui, "Rules: " + PoolNames.RulesName(stage.Rules) + (stage.RaceToRacks > 1 ? "  -  race to " + stage.RaceToRacks + " racks" : string.Empty), rx + 14f, ry2 + 66f, ClMuted, 0.44f);
                DrawWrapped(ui, stage.Description, rx + 14f, ry2 + 94f, rw - 28f, ClMuted, 0.46f, 2);
                Label(ui, "Reward: " + stage.RewardCoins + " coins, +" + stage.RewardRating + " rating", rx + 14f, ry2 + 146f, ClGood, 0.46f);
                string unlock = string.Empty;
                if (!string.IsNullOrEmpty(stage.UnlockTableId)) unlock += "Table: " + TableCatalog.Get(stage.UnlockTableId).Name + "  ";
                if (!string.IsNullOrEmpty(stage.UnlockCueId)) unlock += "Cue: " + CueCatalog.Get(stage.UnlockCueId).Name + "  ";
                if (!string.IsNullOrEmpty(stage.UnlockBallSetId)) unlock += "Balls: " + BallSetCatalog.Get(stage.UnlockBallSetId).Name;
                if (!string.IsNullOrEmpty(unlock)) Label(ui, "Unlock: " + unlock, rx + 14f, ry2 + 166f, ClCyan, 0.4f);
                ry2 += 206f;
                if (Button(ui, rx, ry2, rw, 44f, "PLAY STAGE: " + stage.Title.ToUpperInvariant(), true, true, 0.54f)) StartCareerStage();
                ry2 += 54f;
            }
            else
            {
                ui.Rect(rx, ry2, rw, 100f, new Color(8, 16, 12, 232));
                Label(ui, "CAREER COMPLETE - YOU ARE A POOL LEGEND!", rx + 14f, ry2 + 14f, ClGood, 0.56f);
                DrawWrapped(ui, "You defeated every rival through the Legend Final. Replay stages in Quick Match or test yourself in tournaments and challenges.", rx + 14f, ry2 + 44f, rw - 28f, ClMuted, 0.46f, 3);
                ry2 += 112f;
            }
            if (!string.IsNullOrEmpty(_lastCareerSummary))
            {
                ui.Rect(rx, ry2, rw, 66f, new Color(8, 16, 12, 226));
                DrawWrapped(ui, _lastCareerSummary, rx + 10f, ry2 + 8f, rw - 20f, ClAccentSoft, 0.46f, 3);
                ry2 += 74f;
            }
            if (Button(ui, rx, 622f, 160f, 34f, "BACK", false, true, 0.48f)) GoToScreen(PoolScreen.MainMenu);
            if (Button(ui, rx + rw - 210f, 622f, 210f, 34f, "CUSTOMIZE", false, true, 0.46f)) GoToScreen(PoolScreen.Customization);
        }

        /// <summary>
        /// Draws the tournaments using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTournaments(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_tournament.bmp", 170);
            DrawHeader(ui, "TOURNAMENT MODE", "Create a four- or eight-player knockout, play your matches and follow the bracket to the final.");
            PoolProfile p = _config.Profile; p.EnsureDefaults();
            UiWidgets.Panel(ui, 40f, 82f, 500f, 574f, Theme, true, true);
            float cx = 60f, cy = 96f, cw = 460f;
            Label(ui, "CREATE TOURNAMENT", cx, cy, ClAccentSoft, 0.58f); cy += 30f;
            Label(ui, "Bracket size", cx, cy + 4f, ClText, 0.46f);
            if (Button(ui, cx + cw - 170f, cy, 80f, 28f, "4 PLAYERS", _tournamentSize == 4, true, 0.38f)) _tournamentSize = 4;
            if (Button(ui, cx + cw - 84f, cy, 84f, 28f, "8 PLAYERS", _tournamentSize == 8, true, 0.38f)) _tournamentSize = 8;
            cy += 38f;
            StepRow(ui, cx, cy, cw, 30f, "Rules", PoolNames.RulesName(_tournamentRules), () => CycleTournamentRules(-1), () => CycleTournamentRules(1), 0.46f); cy += 36f;
            StepRow(ui, cx, cy, cw, 30f, "AI difficulty", PoolNames.DifficultyName(_tournamentDifficulty), () => _tournamentDifficulty = (AIDifficulty)Math.Max(0, (int)_tournamentDifficulty - 1), () => _tournamentDifficulty = (AIDifficulty)Math.Min(3, (int)_tournamentDifficulty + 1), 0.46f); cy += 40f;
            DrawWrapped(ui, "Four players: semifinal then final. Eight players: quarterfinals, semifinals and final. Win every round to become champion and earn the full coin and rating reward. Losing eliminates you while the remaining AI bracket is simulated.", cx, cy, cw, ClMuted, 0.46f, 6); cy += 106f;
            int coinsPreview = (_tournamentSize == 8 ? 1600 : 800) + (int)_tournamentDifficulty * 150;
            int ratingPreview = (_tournamentSize == 8 ? 120 : 70) + (int)_tournamentDifficulty * 15;
            Label(ui, "Champion reward: " + coinsPreview + " coins  +" + ratingPreview + " rating", cx, cy, ClGood, 0.46f); cy += 28f;
            bool canCreate = p.ActiveTournament == null || !p.ActiveTournament.Active;
            if (Button(ui, cx, cy, cw, 42f, canCreate ? "CREATE TOURNAMENT" : "TOURNAMENT IN PROGRESS", true, canCreate, 0.56f)) StartTournament(_tournamentSize); cy += 52f;
            Label(ui, "Tournaments completed: " + p.TournamentsCompleted + "   -   Rating " + p.Rating, cx, cy, ClMuted, 0.44f);
            if (!canCreate) DrawWrapped(ui, "Finish or lose your active tournament before creating another one. Progress is saved automatically.", cx, cy + 26f, cw, ClMuted, 0.42f, 3);

            UiWidgets.Panel(ui, 560f, 82f, 680f, 574f, Theme, true, true);
            float rx = 580f, ry = 96f, rw = 640f;
            TournamentState t = p.ActiveTournament;
            Label(ui, "ACTIVE TOURNAMENT", rx, ry, ClAccentSoft, 0.58f); ry += 28f;
            if (t == null)
            {
                DrawWrapped(ui, "No active tournament. Configure a bracket on the left and press CREATE TOURNAMENT. Your first match setup will use the selected profile table, ball set and cue.", rx, ry, rw, ClMuted, 0.52f, 5);
            }
            else
            {
                Color stateCol = t.Completed ? ClGood : t.Active ? ClAccent : ClMuted;
                Label(ui, t.Name + "  -  " + PoolNames.RulesName(t.Rules) + "  -  " + t.Size + " players", rx, ry, ClAccent, 0.62f); ry += 26f;
                Label(ui, "Round: " + t.RoundName + "   Status: " + (t.Active ? "IN PROGRESS" : t.Completed ? "COMPLETED" : "INACTIVE") + "   Matches won: " + t.MatchesWon, rx, ry, stateCol, 0.46f); ry += 26f;
                // Bracket list in pairing rows.
                int pairsShown = Math.Min(4, Math.Max(1, t.Bracket.Count / 2));
                for (int i = 0; i < t.Bracket.Count && i < 8; i++)
                {
                    TournamentParticipant tp = t.Participants[t.Bracket[i]];
                    bool human = tp.IsHuman;
                    float bx = rx + (i / 2) * (rw * 0.5f), by = ry + (i / 2) * 0f;
                    if (i < pairsShown * 2)
                    {
                        float rowY = ry + i * 25f;
                        ui.Rect(rx, rowY, 310f, 21f, new Color(8, 16, 12, human ? (int)242 : 212));
                        Label(ui, t.Bracket[i] + ". " + tp.Name + (human ? " (YOU)" : string.Empty) + "  -  " + PoolNames.DifficultyName(tp.Difficulty), rx + 8f, rowY + 3f, human ? ClAccent : ClText, 0.4f);
                    }
                }
                ry += pairsShown * 2 * 25f + 10f;
                if (t.Active)
                {
                    int opp = TournamentManager.CurrentOpponent(t);
                    Label(ui, "Next opponent: " + (opp >= 0 ? t.Participants[opp].Name : "TBD") + "  (" + PoolNames.DifficultyName(t.Participants[opp].Difficulty) + ")", rx, ry, ClText, 0.48f); ry += 22f;
                    Label(ui, "Champion reward: " + t.RewardCoins + " coins, +" + t.RewardRating + " rating", rx, ry, ClGood, 0.46f); ry += 30f;
                    if (Button(ui, rx, ry, rw, 44f, "PLAY " + t.RoundName.ToUpperInvariant() + " VS " + t.Participants[opp].Name.ToUpperInvariant(), true, true, 0.52f)) PlayTournamentMatch();
                    ry += 54f;
                }
                else if (t.Completed)
                {
                    string champ = t.ChampionIndex >= 0 && t.ChampionIndex < t.Participants.Count ? t.Participants[t.ChampionIndex].Name : "Unknown";
                    Label(ui, "Champion: " + champ + (t.ChampionIndex == t.PlayerParticipantIndex ? "  (YOU!)" : string.Empty), rx, ry, t.ChampionIndex == t.PlayerParticipantIndex ? ClGood : ClAccent, 0.56f); ry += 28f;
                    Label(ui, t.PlayerEliminated ? "You were eliminated in this tournament." : "Tournament complete. Start a new one to climb again.", rx, ry, ClMuted, 0.46f); ry += 26f;
                }
                if (!string.IsNullOrEmpty(_lastTournamentReport?.Message)) DrawWrapped(ui, _lastTournamentReport.Message, rx, ry, rw, ClAccentSoft, 0.46f, 3);
            }
            if (Button(ui, 580f, 622f, 160f, 32f, "BACK", false, true, 0.46f)) GoToScreen(PoolScreen.MainMenu);
            if (Button(ui, 580f + 640f - 200f, 622f, 200f, 32f, "STATISTICS", false, true, 0.44f)) GoToScreen(PoolScreen.Statistics);
        }

        /// <summary>
        /// Cycles the tournament rules using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        private void CycleTournamentRules(int delta)
        {
            RulesMode[] options = { RulesMode.EightBall, RulesMode.NineBall, RulesMode.TenBall, RulesMode.StraightPool };
            int idx = Array.IndexOf(options, _tournamentRules); if (idx < 0) idx = 0;
            idx = (idx + delta + options.Length) % options.Length;
            _tournamentRules = options[idx];
        }

        // ------------------------------------------------------------------
        //  Training, challenges and scenario library
        // ------------------------------------------------------------------

        /// <summary>
        /// Gets the scenario library
        /// </summary>
        /// <returns>The list</returns>
        private List<PoolScenario> GetScenarioLibrary()
        {
            List<PoolScenario> list = new List<PoolScenario>();
            for (int i = 0; i < ScenarioCatalog.All.Length; i++) list.Add(ScenarioCatalog.All[i]);
            List<PoolScenario> saved = PoolSaveSystem.ListScenarios(_config.Directory);
            list.AddRange(saved);
            return list;
        }

        /// <summary>
        /// Draws the training using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTraining(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_practice.bmp", 166);
            DrawHeader(ui, "TRAINING & CHALLENGES", "Fourteen guided exercises teach every technique. Six challenges test precision, spin, caroms and clearing the table.");
            string[] tabs = { "EXERCISES (14)", "CHALLENGES (6)", "SCENARIO LIBRARY" };
            for (int i = 0; i < 3; i++)
                if (Button(ui, 42f + i * 172f, 74f, 164f, 32f, tabs[i], _trainingTab == i, true, 0.46f)) { _trainingTab = i; Sfx("Audio/ui_button.wav", 0.32f); }
            if (Button(ui, 1054f, 74f, 186f, 32f, "FREE PRACTICE TABLE", true, true, 0.44f)) StartFreePractice();

            UiWidgets.Panel(ui, 36f, 116f, 520f, 550f, Theme, true, true);
            UiWidgets.Panel(ui, 574f, 116f, 670f, 550f, Theme, true, true);
            PoolProfile profile = _config.Profile; profile.EnsureDefaults();
            if (_trainingTab == 0)
            {
                _trainingSelected = Math.Max(0, Math.Min(TrainingCatalog.Exercises.Length - 1, _trainingSelected));
                Label(ui, "EXERCISES", 54f, 128f, ClAccentSoft, 0.54f);
                for (int i = 0; i < TrainingCatalog.Exercises.Length; i++)
                {
                    ExerciseDef ex = TrainingCatalog.Exercises[i];
                    float ry = 156f + i * 34f; bool isSel = i == _trainingSelected, hover = Hover(48f, ry, 496f, 30f);
                    bool solved = profile.CompletedExercises.Contains(ex.Id);
                    ui.Rect(48f, ry, 496f, 30f, new Color(8, 16, 12, isSel ? (int)242 : 204));
                    if (isSel || hover) ui.Outline(48f, ry, 496f, 30f, 1.5f, isSel ? ClAccent : A(ClBorder, 200));
                    Label(ui, (i + 1).ToString("00") + "  " + ex.Name, 58f, ry + 6f, isSel ? ClAccent : ClText, 0.44f);
                    Label(ui, ex.Category + (solved ? "  [SOLVED " + (profile.ExerciseBestScores.TryGetValue(ex.Id, out int sc) ? sc : 0) + "]" : string.Empty), 536f, ry + 8f, solved ? ClGood : ClMuted, 0.36f, UiTextAlign.Right);
                    if (hover && _leftPressed) { _leftPressed = false; _trainingSelected = i; Sfx("Audio/ui_button.wav", 0.28f); }
                }
                ExerciseDef selectedExercise = TrainingCatalog.Exercises[_trainingSelected];
                DrawExerciseDetail(ui, selectedExercise, 594f, 128f, 630f, true);
                if (Button(ui, 594f, 610f, 280f, 42f, "START EXERCISE", true, true, 0.56f)) StartTrainingIndex(_trainingSelected);
                if (Button(ui, 894f, 610f, 150f, 34f, "PREV", false, _trainingSelected > 0, 0.44f)) _trainingSelected = Math.Max(0, _trainingSelected - 1);
                if (Button(ui, 1054f, 610f, 150f, 34f, "NEXT", false, _trainingSelected + 1 < TrainingCatalog.Exercises.Length, 0.44f)) _trainingSelected = Math.Min(TrainingCatalog.Exercises.Length - 1, _trainingSelected + 1);
            }
            else if (_trainingTab == 1)
            {
                _challengeSelected = Math.Max(0, Math.Min(TrainingCatalog.Challenges.Length - 1, _challengeSelected));
                Label(ui, "CHALLENGES", 54f, 128f, ClAccentSoft, 0.54f);
                for (int i = 0; i < TrainingCatalog.Challenges.Length; i++)
                {
                    ChallengeDef ch = TrainingCatalog.Challenges[i];
                    float ry = 156f + i * 64f; bool isSel = i == _challengeSelected, hover = Hover(48f, ry, 496f, 58f);
                    bool done = profile.CompletedChallenges.Contains(ch.Id);
                    ui.Rect(48f, ry, 496f, 58f, new Color(8, 16, 12, isSel ? (int)242 : 204));
                    if (isSel || hover) ui.Outline(48f, ry, 496f, 58f, 1.5f, isSel ? ClAccent : A(ClBorder, 200));
                    Label(ui, ch.Name + (done ? "  [COMPLETED]" : string.Empty), 58f, ry + 5f, isSel ? ClAccent : ClText, 0.48f);
                    Label(ui, "Reward " + ch.RewardCoins + " coins  +" + ch.RewardRating + " rating  -  " + ch.MaxAttempts + " attempts", 58f, ry + 24f, done ? ClGood : ClMuted, 0.38f);
                    DrawWrapped(ui, ch.Description, 58f, ry + 39f, 470f, ClMuted, 0.34f, 1);
                    if (hover && _leftPressed) { _leftPressed = false; _challengeSelected = i; Sfx("Audio/ui_button.wav", 0.28f); }
                }
                ChallengeDef selectedChallenge = TrainingCatalog.Challenges[_challengeSelected];
                DrawExerciseDetail(ui, selectedChallenge.ToExercise(), 594f, 128f, 630f, false);
                Label(ui, "Reward: " + selectedChallenge.RewardCoins + " coins, +" + selectedChallenge.RewardRating + " rating", 594f, 566f, ClGood, 0.52f);
                if (Button(ui, 594f, 610f, 280f, 42f, "START CHALLENGE", true, true, 0.56f)) StartChallengeIndex(_challengeSelected);
            }
            else
            {
                List<PoolScenario> lib = GetScenarioLibrary();
                _scenarioSelected = Math.Max(0, Math.Min(lib.Count - 1, _scenarioSelected));
                Label(ui, "PRESET AND SAVED SCENARIOS (" + lib.Count + ")", 54f, 128f, ClAccentSoft, 0.52f);
                for (int i = 0; i < lib.Count && i < 12; i++)
                {
                    PoolScenario scItem = lib[i]; float ry = 156f + i * 39f; bool isSel = i == _scenarioSelected, hover = Hover(48f, ry, 496f, 35f);
                    ui.Rect(48f, ry, 496f, 35f, new Color(8, 16, 12, isSel ? (int)242 : 204));
                    if (isSel || hover) ui.Outline(48f, ry, 496f, 35f, 1.5f, isSel ? ClAccent : A(ClBorder, 200));
                    Label(ui, scItem.Name, 58f, ry + 4f, isSel ? ClAccent : ClText, 0.44f);
                    Label(ui, scItem.PlayMode + "  -  " + scItem.Balls.Count + " balls" + (i >= ScenarioCatalog.All.Length ? "  [CUSTOM]" : string.Empty), 536f, ry + 7f, ClMuted, 0.36f, UiTextAlign.Right);
                    if (hover && _leftPressed) { _leftPressed = false; _scenarioSelected = i; Sfx("Audio/ui_button.wav", 0.28f); }
                }
                PoolScenario selectedScenario = lib.Count > 0 ? lib[_scenarioSelected] : null;
                if (selectedScenario != null)
                {
                    Label(ui, selectedScenario.Name, 594f, 128f, ClAccent, 0.76f);
                    Label(ui, "Play mode: " + selectedScenario.PlayMode + "   Balls on table: " + selectedScenario.Balls.Count, 594f, 162f, ClMuted, 0.46f);
                    DrawWrapped(ui, selectedScenario.Description, 594f, 194f, 630f, ClText, 0.52f, 3);
                    Label(ui, "Ball layout:", 594f, 246f, ClAccentSoft, 0.48f);
                    string layoutText = string.Join(", ", selectedScenario.Balls.OrderBy(b => b.BallId).Select(b => (b.BallId == 0 ? "Cue" : "#" + b.BallId) + " (" + b.X.ToString("0.00") + "," + b.Y.ToString("0.00") + ")"));
                    DrawWrapped(ui, layoutText, 594f, 272f, 630f, ClMuted, 0.42f, 5);
                    if (Button(ui, 594f, 392f, 200f, 38f, "LOAD IN EDITOR", true, true, 0.48f)) { _game.Editor.LoadScenario(selectedScenario); MarkEditorPreviewDirty(); _editorTool = 0; GoToScreen(PoolScreen.Editor); }
                    if (Button(ui, 806f, 392f, 190f, 38f, "PLAY PRACTICE", false, true, 0.46f)) PlayScenario(selectedScenario, false);
                    if (Button(ui, 1008f, 392f, 196f, 38f, "PLAY VS AI", false, selectedScenario.PlayMode != ScenarioPlayMode.FreePractice, 0.46f)) PlayScenario(selectedScenario, true);
                    DrawWrapped(ui, "Practice mode lets you right-click to reposition the cue ball between shots. In VS AI mode the scenario's play mode selects the rule set and an AI opponent takes the alternate turns.", 594f, 452f, 630f, ClMuted, 0.44f, 4);
                }
            }
            if (Button(ui, 36f, 678f, 160f, 32f, "BACK", true, true, 0.46f)) GoToScreen(PoolScreen.MainMenu);
            if (Button(ui, 208f, 678f, 190f, 32f, "SCENARIO EDITOR", false, true, 0.44f)) GoToScreen(PoolScreen.Editor);
            Label(ui, "Exercises: " + profile.CompletedExercises.Count + "/" + TrainingCatalog.Exercises.Length + "   Challenges: " + profile.ChallengesCompleted + "/" + TrainingCatalog.Challenges.Length, 1228f, 686f, ClMuted, 0.42f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the exercise detail using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="d">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="showBest">The show best</param>
        private void DrawExerciseDetail(UiBatch ui, ExerciseDef d, float x, float y, float w, bool showBest)
        {
            PoolProfile p = _config.Profile;
            Label(ui, d.Name, x, y, ClAccent, 0.76f);
            Label(ui, d.Category + "  -  " + d.Objective, x, y + 34f, ClAccentSoft, 0.44f);
            DrawWrapped(ui, d.Description, x, y + 62f, w, ClText, 0.52f, 3);
            Label(ui, "INSTRUCTIONS", x, y + 128f, ClAccentSoft, 0.46f);
            DrawWrapped(ui, d.Instructions, x, y + 150f, w, ClText, 0.48f, 4);
            Label(ui, "TIP", x, y + 220f, ClAccentSoft, 0.46f);
            DrawWrapped(ui, d.Tip, x, y + 242f, w, ClMuted, 0.46f, 3);
            string[,] rows =
            {
                { "Max attempts", d.MaxAttempts.ToString() }, { "Max shots per attempt", d.MaxShots.ToString() }, { "Target ball", d.TargetBallId >= 0 ? "#" + d.TargetBallId : "any" },
                { "Target pocket", d.TargetPocketIndex >= 0 ? PoolAI.PocketName(d.TargetPocketIndex) : "any pocket / open" },
                { "Required cushion hits", d.RequiredCushions.ToString() }
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float ry = y + 304f + i * 25f; ui.Rect(x, ry, w, 22f, new Color(8, 16, 12, 228));
                Label(ui, rows[i, 0], x + 8f, ry + 3f, ClMuted, 0.4f); Label(ui, rows[i, 1], x + w - 8f, ry + 3f, ClText, 0.4f, UiTextAlign.Right);
            }
            if (showBest && p != null)
            {
                int best = p.ExerciseBestScores.TryGetValue(d.Id, out int sc) ? sc : 0;
                int stars = p.ExerciseBestStars.TryGetValue(d.Id, out int st) ? st : 0;
                Label(ui, "Best score: " + (best > 0 ? best.ToString() : "-") + "   Best rating: " + stars + "/3 stars   " + (p.CompletedExercises.Contains(d.Id) ? "SOLVED" : "NOT YET SOLVED"), x, y + 444f, best > 0 ? ClGood : ClMuted, 0.46f);
            }
        }

        // ------------------------------------------------------------------
        //  Statistics
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the statistics using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawStatistics(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_hall.bmp", 170);
            DrawHeader(ui, "STATISTICS & PROFILE", "Every match, shot, foul, pocketed ball, training exercise and tournament updates your saved profile.");
            PoolProfile p = _config.Profile; p.EnsureDefaults();
            PoolStats s = p.Stats;
            UiWidgets.Panel(ui, 34f, 82f, 392f, 574f, Theme, true, true);
            UiWidgets.Panel(ui, 438f, 82f, 392f, 574f, Theme, true, true);
            UiWidgets.Panel(ui, 842f, 82f, 404f, 574f, Theme, true, true);
            float x = 54f, y = 96f;
            Label(ui, "OVERALL PERFORMANCE", x, y, ClAccentSoft, 0.54f); y += 26f;
            string[,] left =
            {
                { "Player", p.PlayerName }, { "Rating / Rank", p.Rating + "  -  " + RankTitle(p.Rating) }, { "Coins", Money(p.Coins) },
                { "Matches played", s.MatchesPlayed.ToString() }, { "Wins / Losses", s.Wins + " / " + s.Losses }, { "Win rate", Pct(s.WinRate) },
                { "Balls pocketed", s.BallsPocketed.ToString() }, { "Fouls", s.Fouls.ToString() }, { "Shots", s.Shots.ToString() },
                { "Average power", s.AveragePower.ToString("0.0", Inv) + "%" }, { "Accuracy (non-foul shots)", Pct(s.Accuracy) },
                { "Best run", s.BestRun.ToString() }, { "Current win streak", s.CurrentWinStreak.ToString() }, { "Longest win streak", s.LongestWinStreak.ToString() },
                { "Average match time", TimeStr((float)s.AverageMatchSeconds) }, { "Tournaments completed", s.TournamentsCompleted.ToString() },
                { "Training exercises solved", p.CompletedExercises.Count + " / " + TrainingCatalog.Exercises.Length }, { "Challenges completed", s.ChallengesCompleted.ToString() },
                { "Achievements", p.Achievements.Count.ToString() }
            };
            for (int i = 0; i < left.GetLength(0); i++)
            {
                float ry = y + i * 25f; ui.Rect(x, ry, 352f, 21f, new Color(8, 16, 12, 230));
                Label(ui, left[i, 0], x + 8f, ry + 3f, ClMuted, 0.4f); Label(ui, left[i, 1], x + 344f, ry + 3f, ClText, 0.4f, UiTextAlign.Right);
            }
            float mx = 458f, my = 96f;
            Label(ui, "STATISTICS BY RULE SET", mx, my, ClAccentSoft, 0.54f); my += 26f;
            if (p.ModeStats.Count == 0) Label(ui, "No completed matches yet.", mx, my, ClMuted, 0.44f);
            int row = 0;
            foreach (KeyValuePair<string, PoolStats> kv in p.ModeStats.OrderByDescending(k => k.Value.MatchesPlayed).ThenBy(k => k.Key))
            {
                if (row >= 10) break;
                PoolStats ms = kv.Value; float ry = my + row * 48f;
                ui.Rect(mx, ry, 352f, 42f, new Color(8, 16, 12, 228));
                Label(ui, kv.Key, mx + 8f, ry + 4f, ClAccent, 0.44f);
                Label(ui, "Played " + ms.MatchesPlayed + "  W " + ms.Wins + "  L " + ms.Losses + "  Win " + Pct(ms.WinRate), mx + 8f, ry + 23f, ClMuted, 0.36f);
                Label(ui, "Balls " + ms.BallsPocketed + "  Fouls " + ms.Fouls + "  Best run " + ms.BestRun, mx + 344f, ry + 23f, ClMuted, 0.34f, UiTextAlign.Right);
                row++;
            }
            if (row == 0)
            {
                Label(ui, "Complete a match in any rule set to populate per-mode statistics.", mx, my + 30f, ClMuted, 0.42f);
            }
            float rx = 862f, ry2 = 96f;
            Label(ui, "RECENT MATCHES", rx, ry2, ClAccentSoft, 0.54f); ry2 += 26f;
            int shown = 0;
            for (int i = p.MatchHistory.Count - 1; i >= 0 && shown < 7; i--)
            {
                MatchHistoryEntry h = p.MatchHistory[i];
                float fy = ry2 + shown * 38f;
                ui.Rect(rx, fy, 364f, 33f, new Color(8, 16, 12, 228));
                Label(ui, (h.Won ? "WIN " : "LOSS ") + "vs " + h.Opponent + "  -  " + h.Rules, rx + 8f, fy + 3f, h.Won ? ClGood : ClBad, 0.4f);
                Label(ui, h.PlayerScore + "-" + h.OpponentScore + "  Balls " + h.BallsPocketed + "  Fouls " + h.Fouls + "  " + TimeStr((float)h.Seconds) + "  R" + (h.RatingDelta >= 0 ? "+" : "") + h.RatingDelta, rx + 8f, fy + 18f, ClMuted, 0.34f);
                shown++;
            }
            if (shown == 0) Label(ui, "No matches played yet.", rx, ry2, ClMuted, 0.44f);
            ry2 += Math.Max(1, shown) * 38f + 14f;
            Label(ui, "ACHIEVEMENTS (" + p.Achievements.Count + "/8)", rx, ry2, ClAccentSoft, 0.54f); ry2 += 24f;
            string[,] ach =
            {
                { "first_match", "First Match" }, { "first_win", "First Victory" }, { "ten_wins", "Ten Victories" }, { "break_run", "Break of 8+" },
                { "tournament_champion", "Tournament Champion" }, { "student", "Dedicated Student" }, { "challenger", "Challenge Hunter" }, { "career_legend", "Career Legend" }
            };
            for (int i = 0; i < ach.GetLength(0); i++)
            {
                bool unlocked = p.Achievements.Contains(ach[i, 0]);
                float ay = ry2 + (i % 4) * 22f, ax = rx + (i / 4) * 186f;
                Label(ui, (unlocked ? "[X] " : "[ ] ") + ach[i, 1], ax, ay, unlocked ? ClGood : ClMuted, 0.36f);
            }
            if (Button(ui, 34f, 670f, 160f, 34f, "BACK", true, true, 0.48f)) GoToScreen(PoolScreen.MainMenu);
            if (Button(ui, 206f, 670f, 170f, 34f, "CUSTOMIZATION", false, true, 0.46f)) GoToScreen(PoolScreen.Customization);
        }

        // ------------------------------------------------------------------
        //  Customization
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the customization using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCustomization(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_practice.bmp", 170);
            DrawHeader(ui, "CUSTOMIZATION", "Unlock and select tables, ball sets and cues with earned coins. Customization is purely visual and never changes rules.");
            PoolProfile p = _config.Profile; p.EnsureDefaults();
            Label(ui, "Coins: " + Money(p.Coins) + "   Rating: " + p.Rating + "   Rank: " + RankTitle(p.Rating), 1228f, 24f, ClAccent, 0.5f, UiTextAlign.Right);
            string[] tabs = { "TABLES", "BALL SETS", "CUES" };
            for (int i = 0; i < 3; i++)
                if (Button(ui, 42f + i * 162f, 74f, 154f, 32f, tabs[i], _customTab == i, true, 0.46f)) { _customTab = i; _customSelected = 0; Sfx("Audio/ui_button.wav", 0.32f); }
            UiWidgets.Panel(ui, 36f, 116f, 780f, 550f, Theme, true, true);
            UiWidgets.Panel(ui, 834f, 116f, 410f, 550f, Theme, true, true);
            float cy = 128f, cw = 748f;
            if (_customTab == 0)
            {
                _customSelected = Math.Max(0, Math.Min(TableCatalog.All.Length - 1, _customSelected));
                for (int i = 0; i < TableCatalog.All.Length; i++)
                {
                    TableDef d = TableCatalog.All[i]; float ry = cy + i * 100f;
                    bool sel = i == _customSelected, hover = Hover(50f, ry, cw, 92f), unlocked = CustomizationManager.IsTableUnlocked(p, d.Id), selected = p.SelectedTable == d.Id;
                    ui.Rect(50f, ry, cw, 92f, new Color(8, 16, 12, sel ? (int)242 : 208));
                    if (sel || hover) ui.Outline(50f, ry, cw, 92f, 1.6f, sel ? ClAccent : A(ClBorder, 200));
                    ui.Rect(64f, ry + 12f, 150f, 68f, new Color(d.WoodR, d.WoodG, d.WoodB, 255));
                    ui.Rect(72f, ry + 20f, 134f, 52f, new Color(d.FeltR, d.FeltG, d.FeltB, 255));
                    Image felt = GetImage(d.FeltAsset); if (felt != null) ui.Image(felt, 72f, ry + 20f, 134f, 52f);
                    Label(ui, d.Name, 232f, ry + 8f, sel ? ClAccent : ClText, 0.56f);
                    DrawWrapped(ui, d.Description, 232f, ry + 34f, 420f, ClMuted, 0.42f, 2);
                    Label(ui, selected ? "SELECTED" : unlocked ? "OWNED" : d.Price <= 0 ? "FREE" : Money((int)d.Price) + " coins / rating " + d.UnlockRating, 786f, ry + 14f, selected ? ClGood : unlocked ? ClMuted : ClWarn, 0.4f, UiTextAlign.Right);
                    Label(ui, unlocked ? "Unlocked" : "Rating req " + d.UnlockRating, 786f, ry + 38f, unlocked ? ClGood : ClMuted, 0.36f, UiTextAlign.Right);
                    if (hover && _leftPressed) { _leftPressed = false; _customSelected = i; Sfx("Audio/ui_button.wav", 0.28f); }
                }
                TableDef td = TableCatalog.All[_customSelected];
                DrawCustomPreview(ui, "TABLE PREVIEW", td.Name, td.Description, 854f, 130f, 370f);
                DrawTableBasePreview(ui, td, 862f, 250f, 354f, 190f);
                if (CustomizationManager.IsTableUnlocked(p, td.Id))
                {
                    bool selected = p.SelectedTable == td.Id;
                    if (Button(ui, 854f, 602f, 370f, 42f, selected ? "CURRENTLY SELECTED" : "SELECT TABLE", !selected, !selected, 0.52f))
                    { bool ok = CustomizationManager.SelectTable(p, td.Id, out string m); ShowToast(m, ok ? ClGood : ClBad, 2f); if (ok) { _config.SaveProfile(); Sfx("Audio/ball_place.wav", 0.45f); } }
                }
                else
                {
                    if (Button(ui, 854f, 602f, 370f, 42f, "UNLOCK FOR " + Money((int)td.Price) + " COINS", true, true, 0.48f))
                    {
                        bool ok = CustomizationManager.UnlockTable(p, td.Id, out string m);
                        if (ok) { CustomizationManager.SelectTable(p, td.Id, out _); _config.SaveProfile(); Sfx("Audio/coin.wav", 0.5f); ShowBanner("TABLE UNLOCKED", ClAccent, 1.8f); }
                        ShowToast(m, ok ? ClGood : ClBad, 2.2f);
                    }
                }
            }
            else if (_customTab == 1)
            {
                _customSelected = Math.Max(0, Math.Min(BallSetCatalog.All.Length - 1, _customSelected));
                for (int i = 0; i < BallSetCatalog.All.Length; i++)
                {
                    BallSetDef d = BallSetCatalog.All[i]; float ry = cy + i * 112f;
                    bool sel = i == _customSelected, hover = Hover(50f, ry, cw, 102f), unlocked = CustomizationManager.IsBallSetUnlocked(p, d.Id), selected = p.SelectedBallSet == d.Id;
                    ui.Rect(50f, ry, cw, 102f, new Color(8, 16, 12, sel ? (int)242 : 208));
                    if (sel || hover) ui.Outline(50f, ry, cw, 102f, 1.6f, sel ? ClAccent : A(ClBorder, 200));
                    for (int k = 0; k < 6; k++)
                    {
                        int id = new[] { 1, 2, 3, 8, 9, 11 }[k];
                        Image bi = GetImage("Balls/ball_" + id + ".bmp"); Image num = GetImage("Balls/num_" + id + ".bmp");
                        if (bi != null) { ui.Image(bi, 62f + k * 48f, ry + 18f, 44f, 44f, new Color(255, 255, 255, 255)); }
                        if (num != null && id != 0) ui.Image(num, 62f + k * 48f + 12f, ry + 30f, 20f, 20f, new Color(d.BadgeR, d.BadgeG, d.BadgeB, 255));
                        if (d.RingAlpha > 0 || true)
                        {
                            Image ring = GetImage("Props/ghost_ball.bmp");
                            if (ring != null) ui.Image(ring, 60f + k * 48f, ry + 16f, 48f, 48f, d.RingAlpha > 0 ? new Color(d.RingR, d.RingG, d.RingB, d.RingAlpha) : new Color(240, 240, 240, 20));
                        }
                    }
                    Label(ui, d.Name, 372f, ry + 12f, sel ? ClAccent : ClText, 0.58f);
                    DrawWrapped(ui, d.Description, 372f, ry + 42f, 270f, ClMuted, 0.42f, 3);
                    Label(ui, selected ? "SELECTED" : unlocked ? "OWNED" : Money((int)d.Price) + " coins / rating " + d.UnlockRating, 786f, ry + 18f, selected ? ClGood : unlocked ? ClMuted : ClWarn, 0.4f, UiTextAlign.Right);
                    if (hover && _leftPressed) { _leftPressed = false; _customSelected = i; Sfx("Audio/ui_button.wav", 0.28f); }
                }
                BallSetDef bd = BallSetCatalog.All[_customSelected];
                DrawCustomPreview(ui, "BALL SET PREVIEW", bd.Name, bd.Description, 854f, 130f, 370f);
                DrawBallSetPreview(ui, bd, 862f, 250f, 354f, 190f);
                if (CustomizationManager.IsBallSetUnlocked(p, bd.Id))
                {
                    bool selected = p.SelectedBallSet == bd.Id;
                    if (Button(ui, 854f, 602f, 370f, 42f, selected ? "CURRENTLY SELECTED" : "SELECT BALL SET", !selected, !selected, 0.52f))
                    { bool ok = CustomizationManager.SelectBallSet(p, bd.Id, out string m); ShowToast(m, ok ? ClGood : ClBad, 2f); if (ok) { _config.SaveProfile(); Sfx("Audio/ball_place.wav", 0.45f); } }
                }
                else if (Button(ui, 854f, 602f, 370f, 42f, "UNLOCK FOR " + Money((int)bd.Price) + " COINS", true, true, 0.48f))
                {
                    bool ok = CustomizationManager.UnlockBallSet(p, bd.Id, out string m);
                    if (ok) { CustomizationManager.SelectBallSet(p, bd.Id, out _); _config.SaveProfile(); Sfx("Audio/coin.wav", 0.5f); ShowBanner("BALL SET UNLOCKED", ClAccent, 1.8f); }
                    ShowToast(m, ok ? ClGood : ClBad, 2.2f);
                }
            }
            else
            {
                _customSelected = Math.Max(0, Math.Min(CueCatalog.All.Length - 1, _customSelected));
                for (int i = 0; i < CueCatalog.All.Length; i++)
                {
                    CueDef d = CueCatalog.All[i]; float ry = cy + i * 112f;
                    bool sel = i == _customSelected, hover = Hover(50f, ry, cw, 102f), unlocked = CustomizationManager.IsCueUnlocked(p, d.Id), selected = p.SelectedCue == d.Id;
                    ui.Rect(50f, ry, cw, 102f, new Color(8, 16, 12, sel ? (int)242 : 208));
                    if (sel || hover) ui.Outline(50f, ry, cw, 102f, 1.6f, sel ? ClAccent : A(ClBorder, 200));
                    Image cueImg = GetImage("Cues/cue_" + d.AssetId + ".bmp");
                    if (cueImg != null) ui.Image(cueImg, 66f, ry + 28f, 240f, 42f);
                    Label(ui, d.Name, 324f, ry + 12f, sel ? ClAccent : ClText, 0.58f);
                    DrawWrapped(ui, d.Description, 324f, ry + 42f, 320f, ClMuted, 0.42f, 3);
                    Label(ui, selected ? "SELECTED" : unlocked ? "OWNED" : Money((int)d.Price) + " coins / rating " + d.UnlockRating, 786f, ry + 18f, selected ? ClGood : unlocked ? ClMuted : ClWarn, 0.4f, UiTextAlign.Right);
                    if (hover && _leftPressed) { _leftPressed = false; _customSelected = i; Sfx("Audio/ui_button.wav", 0.28f); }
                }
                CueDef cd = CueCatalog.All[_customSelected];
                DrawCustomPreview(ui, "CUE PREVIEW", cd.Name, cd.Description, 854f, 130f, 370f);
                ui.Rect(862f, 250f, 354f, 190f, new Color(8, 16, 12, 235));
                ui.Rect(862f, 290f, 354f, 110f, new Color(24, 78, 48, 220));
                Image cueBig = GetImage("Cues/cue_" + cd.AssetId + ".bmp");
                if (cueBig != null) ui.Image(cueBig, 870f, 318f, 338f, 52f);
                Label(ui, "Shaft colour", 880f, 398f, ClMuted, 0.4f);
                ui.Rect(880f, 416f, 130f, 10f, new Color(cd.ShaftR, cd.ShaftG, cd.ShaftB, 255));
                Label(ui, "Accent colour", 1036f, 398f, ClMuted, 0.4f);
                ui.Rect(1036f, 416f, 130f, 10f, new Color(cd.AccentR, cd.AccentG, cd.AccentB, 255));
                if (CustomizationManager.IsCueUnlocked(p, cd.Id))
                {
                    bool selected = p.SelectedCue == cd.Id;
                    if (Button(ui, 854f, 602f, 370f, 42f, selected ? "CURRENTLY SELECTED" : "SELECT CUE", !selected, !selected, 0.52f))
                    { bool ok = CustomizationManager.SelectCue(p, cd.Id, out string m); ShowToast(m, ok ? ClGood : ClBad, 2f); if (ok) { _config.SaveProfile(); Sfx("Audio/ball_place.wav", 0.45f); } }
                }
                else if (Button(ui, 854f, 602f, 370f, 42f, "UNLOCK FOR " + Money((int)cd.Price) + " COINS", true, true, 0.48f))
                {
                    bool ok = CustomizationManager.UnlockCue(p, cd.Id, out string m);
                    if (ok) { CustomizationManager.SelectCue(p, cd.Id, out _); _config.SaveProfile(); Sfx("Audio/coin.wav", 0.5f); ShowBanner("CUE UNLOCKED", ClAccent, 1.8f); }
                    ShowToast(m, ok ? ClGood : ClBad, 2.2f);
                }
            }
            if (Button(ui, 38f, 678f, 160f, 32f, "BACK", true, true, 0.46f)) GoToScreen(PoolScreen.MainMenu);
            Label(ui, "Unlock requirements: rating plus coins. Visual items never affect ball physics, AI or rules.", 1228f, 686f, ClMuted, 0.42f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the custom preview using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="name">The name</param>
        /// <param name="desc">The desc</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        private void DrawCustomPreview(UiBatch ui, string label, string name, string desc, float x, float y, float w)
        {
            Label(ui, label, x, y, ClAccentSoft, 0.52f);
            Label(ui, name, x, y + 24f, ClAccent, 0.68f);
            DrawWrapped(ui, desc, x, y + 56f, w, ClMuted, 0.46f, 3);
        }

        /// <summary>
        /// Draws the table base preview using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="d">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        private void DrawTableBasePreview(UiBatch ui, TableDef d, float x, float y, float w, float h)
        {
            ui.Rect(x, y, w, h, new Color(5, 12, 10, 220));
            float fw = Math.Min(w - 30f, (h - 30f) * 2.05f); float fh = fw * 0.56f;
            float fx = x + (w - fw) * 0.5f, fy = y + (h - fh) * 0.5f;
            ui.Rect(fx, fy, fw, fh, new Color(d.WoodR, d.WoodG, d.WoodB, 255));
            ui.Rect(fx + 10f, fy + 10f, fw - 20f, fh - 20f, new Color(d.FeltR, d.FeltG, d.FeltB, 255));
            Image felt = GetImage(d.FeltAsset); if (felt != null) ui.Image(felt, fx + 10f, fy + 10f, fw - 20f, fh - 20f);
            for (int k = 0; k < 4; k++)
            {
                Image p = GetImage("Props/pocket.bmp"); float ps = 24f;
                float px = k == 0 || k == 2 ? fx + 4f : fx + fw * 0.5f - ps * 0.5f; float py = k < 2 ? fy + 4f : fy + fh - ps - 4f;
                if (p != null) ui.Image(p, px, py, ps, ps);
            }
        }

        /// <summary>
        /// Draws the ball set preview using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="d">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        private void DrawBallSetPreview(UiBatch ui, BallSetDef d, float x, float y, float w, float h)
        {
            ui.Rect(x, y, w, h, new Color(8, 16, 12, 232));
            ui.Rect(x + 10f, y + 10f, w - 20f, h - 20f, new Color(24, 86, 50, 225));
            for (int k = 0; k < 7; k++)
            {
                int id = new[] { 0, 1, 2, 3, 8, 9, 11 }[k];
                float bx = x + 28f + (k % 4) * 78f, by = y + 28f + (k / 4) * 75f;
                Image bi = GetImage("Balls/ball_" + id + ".bmp");
                if (bi != null) ui.Image(bi, bx, by, 54f, 54f);
                if (id >= 1)
                {
                    Image num = GetImage("Balls/num_" + id + ".bmp");
                    if (num != null) ui.Image(num, bx + 15f, by + 15f, 24f, 24f, new Color(d.BadgeR, d.BadgeG, d.BadgeB, 255));
                }
                Image ring = GetImage("Props/ghost_ball.bmp");
                if (ring != null && d.RingAlpha > 0) ui.Image(ring, bx - 3f, by - 3f, 60f, 60f, new Color(d.RingR, d.RingG, d.RingB, d.RingAlpha));
            }
        }

        // ------------------------------------------------------------------
        //  Options
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the options using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawOptions(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_menu.bmp", 162);
            DrawHeader(ui, "OPTIONS & ACCESSIBILITY", "Audio, aim assistance, visual effects, controls and interface theme. Changes are saved automatically.");
            UiWidgets.Panel(ui, 220f, 74f, 840f, 628f, Theme, true, true);
            float x = 244f, w = 792f, y = 86f, h = 26f, step = 29.5f, sc = 0.44f;
            PoolSettings s = _config.Settings;
            bool changed = false;
            if (ToggleRow(ui, x, y, w, h, "Music enabled", s.MusicEnabled, () => s.MusicEnabled = !s.MusicEnabled, sc)) changed = true; y += step;
            if (StepRow(ui, x, y, w, h, "Music volume", s.MusicVolume.ToString(), () => s.MusicVolume = Math.Max(0, s.MusicVolume - 5), () => s.MusicVolume = Math.Min(100, s.MusicVolume + 5), sc)) changed = true; y += step;
            if (StepRow(ui, x, y, w, h, "Master volume", s.MasterVolume.ToString(), () => s.MasterVolume = Math.Max(0, s.MasterVolume - 5), () => s.MasterVolume = Math.Min(100, s.MasterVolume + 5), sc)) changed = true; y += step;
            if (ToggleRow(ui, x, y, w, h, "Sound effects enabled", s.SfxEnabled, () => s.SfxEnabled = !s.SfxEnabled, sc)) changed = true; y += step;
            if (StepRow(ui, x, y, w, h, "Sound effect volume", s.SfxVolume.ToString(), () => s.SfxVolume = Math.Max(0, s.SfxVolume - 5), () => s.SfxVolume = Math.Min(100, s.SfxVolume + 5), sc)) changed = true; y += step;
            if (StepRow(ui, x, y, w, h, "Aim help mode", PoolNames.HelpName(s.AimHelp), () => { s.AimHelp = (AimHelpMode)(((int)s.AimHelp + 4) % 5); _cachedPrediction = null; }, () => { s.AimHelp = (AimHelpMode)(((int)s.AimHelp + 1) % 5); _cachedPrediction = null; }, sc)) changed = true; y += step;
            if (ToggleRow(ui, x, y, w, h, "Show impact angles and timing hints", s.ShowAngles, () => s.ShowAngles = !s.ShowAngles, sc)) changed = true; y += step;
            if (ToggleRow(ui, x, y, w, h, "Show power bar in HUD", s.ShowPowerBar, () => s.ShowPowerBar = !s.ShowPowerBar, sc)) changed = true; y += step;
            if (ToggleRow(ui, x, y, w, h, "Show control hints bar", s.ShowHudHints, () => s.ShowHudHints = !s.ShowHudHints, sc)) changed = true; y += step;
            if (ToggleRow(ui, x, y, w, h, "High contrast ball rings", s.HighContrastBalls, () => s.HighContrastBalls = !s.HighContrastBalls, sc)) changed = true; y += step;
            if (ToggleRow(ui, x, y, w, h, "Colorblind-friendly ball rings", s.ColorblindSafe, () => s.ColorblindSafe = !s.ColorblindSafe, sc)) changed = true; y += step;
            if (ToggleRow(ui, x, y, w, h, "Screen shake on impacts", s.ScreenShake, () => s.ScreenShake = !s.ScreenShake, sc)) changed = true; y += step;
            if (ToggleRow(ui, x, y, w, h, "Particles and impact effects", s.Particles, () => s.Particles = !s.Particles, sc)) changed = true; y += step;
            if (ToggleRow(ui, x, y, w, h, "Auto-call ball and pocket in called 10-ball", s.AutoCallShot, () => s.AutoCallShot = !s.AutoCallShot, sc)) changed = true; y += step;
            if (StepRow(ui, x, y, w, h, "Interface theme", UiThemeCatalog.Get(s.ThemeId).Name, () => CycleTheme(-1), () => CycleTheme(1), sc)) { changed = true; RefreshThemeColors(); } y += step;
            if (StepRow(ui, x, y, w, h, "Mouse aim sensitivity", s.MouseAimSensitivity.ToString("0.00", Inv), () => s.MouseAimSensitivity = Math.Max(0.25f, s.MouseAimSensitivity - 0.1f), () => s.MouseAimSensitivity = Math.Min(2.5f, s.MouseAimSensitivity + 0.1f), sc)) changed = true; y += step;
            if (StepRow(ui, x, y, w, h, "Keyboard aim speed", s.KeyAimSpeed.ToString("0.0", Inv), () => s.KeyAimSpeed = Math.Max(0.4f, s.KeyAimSpeed - 0.2f), () => s.KeyAimSpeed = Math.Min(4f, s.KeyAimSpeed + 0.2f), sc)) changed = true; y += step;
            if (StepRow(ui, x, y, w, h, "Power key step", s.PowerStep.ToString(), () => s.PowerStep = Math.Max(1, s.PowerStep - 1), () => s.PowerStep = Math.Min(15, s.PowerStep + 1), sc)) changed = true; y += step;
            if (ToggleRow(ui, x, y, w, h, "Invert power keys (S/Up increases power)", s.InvertPowerKeys, () => s.InvertPowerKeys = !s.InvertPowerKeys, sc)) changed = true; y += step;
            if (changed) { s.Sanitize(); _config.SaveSettings(); }
            DrawWrapped(ui, "Controls: Mouse move aims; left-click or Space shoots; in ball-in-hand mode left-click places the cue. W/S or Up/Down adjusts power, A/D or Left/Right rotates aim, Q/E side spin, R/F top/back spin, Z/X masse, G resets spin. T cycles aim help; F5/F9 quick save/load; Esc pauses. In Practice, right-click moves the cue ball.", x, y + 4f, w, ClMuted, 0.4f, 4);
            if (Button(ui, 244f, 644f, 200f, 38f, "RESET DEFAULTS", false, true, 0.48f)) { _config.Settings = new PoolSettings(); _game.Settings = _config.Settings; _config.SaveSettings(); RefreshThemeColors(); Sfx("Audio/ui_button.wav", 0.4f); }
            if (Button(ui, 844f, 644f, 190f, 38f, "BACK", true, true, 0.54f)) { _config.SaveSettings(); GoToScreen(_optionsReturn); }
        }

        /// <summary>
        /// Cycles the theme using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        private void CycleTheme(int delta)
        {
            UiThemeDef[] all = UiThemeCatalog.All;
            int idx = Array.IndexOf(all, UiThemeCatalog.Get(_config.Settings.ThemeId));
            if (idx < 0) idx = 0;
            idx = (idx + delta + all.Length) % all.Length;
            _config.Settings.ThemeId = all[idx].Id;
            _config.SaveSettings();
        }

        // ------------------------------------------------------------------
        //  Load / save slots
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the load game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLoadGame(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_hall.bmp", 170);
            DrawHeader(ui, "MATCH SAVE SLOTS", _loadReturn == PoolScreen.Game ? "Save your current match or load another slot. Escape returns to the table." : "Load a saved match or autosave. Matches store every ball, turn, rule and score.");
            PoolSlotInfo[] slots = PoolSaveSystem.ListSlots(_config.Directory);
            for (int i = 0; i < slots.Length; i++)
            {
                PoolSlotInfo s = slots[i]; float y = 84f + i * 164f;
                UiWidgets.Panel(ui, 82f, y, 1116f, 146f, Theme, true, false);
                Label(ui, "SLOT " + s.Slot, 104f, y + 10f, ClAccent, 0.8f);
                if (!s.Exists) { Label(ui, "Empty slot", 104f, y + 50f, ClMuted, 0.6f); Label(ui, "No match is stored here.", 104f, y + 80f, ClMuted, 0.46f); }
                else
                {
                    Label(ui, s.Player1 + "  vs  " + s.Player2, 104f, y + 46f, ClText, 0.72f);
                    Label(ui, s.Mode + "  -  " + s.Rules + "  -  Shot " + s.DayShot + "  -  Time " + TimeStr(s.ElapsedSeconds) + (s.GameOver ? "  -  FINISHED" : "  -  Player " + (s.CurrentPlayer + 1) + " to shoot"), 104f, y + 78f, ClMuted, 0.48f);
                    Label(ui, "Saved " + s.SavedAt, 1176f, y + 16f, ClMuted, 0.42f, UiTextAlign.Right);
                }
                if (Button(ui, 886f, y + 50f, 138f, 40f, "LOAD", true, s.Exists, 0.54f))
                {
                    if (LoadMatchSlot(s.Slot)) { _paused = false; _screen = PoolScreen.Game; }
                }
                if (_loadReturn == PoolScreen.Game)
                {
                    if (Button(ui, 1038f, y + 50f, 138f, 40f, "SAVE HERE", false, true, 0.46f)) SaveMatchSlot(s.Slot);
                }
                if (s.Exists && Button(ui, 1038f, y + 96f, 138f, 28f, "DELETE", false, true, 0.4f))
                {
                    try { string path = PoolSaveSystem.SlotPath(_config.Directory, s.Slot); if (System.IO.File.Exists(path)) System.IO.File.Delete(path); } catch (Exception) { }
                    ShowToast("Slot " + s.Slot + " deleted.", ClWarn, 1.8f);
                }
            }
            bool hasAuto = System.IO.File.Exists(PoolSaveSystem.AutoSavePath(_config.Directory));
            if (Button(ui, 82f, 596f, 220f, 38f, "LOAD AUTOSAVE", false, hasAuto, 0.5f))
            {
                if (LoadAutoMatch()) { _paused = false; _screen = PoolScreen.Game; }
            }
            if (Button(ui, 82f, 646f, 190f, 38f, "BACK", false, true, 0.54f)) GoToScreen(_loadReturn == PoolScreen.Game && _game.Match != null ? PoolScreen.Game : PoolScreen.MainMenu);
            Label(ui, "Autosave runs after every completed shot. Profiles and settings have their own files.", 1210f, 658f, ClMuted, 0.42f, UiTextAlign.Right);
        }
    }
}
