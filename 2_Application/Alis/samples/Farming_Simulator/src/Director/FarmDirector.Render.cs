// --------------------------------------------------------------------------
//  File:FarmDirector.Render.cs
//  Alis: FARMING SIMULATOR - menus, new game setup, save slots, settings, credits, pause, results, toasts and shared UI helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The farm director class
    /// </summary>
    public sealed partial class FarmDirector
    {
        /// <summary>
        /// The invariant culture
        /// </summary>
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClText = new Color(240, 242, 230, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClMuted = new Color(172, 184, 168, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClAccent = new Color(255, 208, 92, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClAccentSoft = new Color(148, 214, 108, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClGood = new Color(136, 234, 158, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClBad = new Color(255, 124, 116, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClWarn = new Color(255, 176, 92, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClBorder = new Color(86, 102, 72, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClTrack = new Color(10, 16, 10, 255);

        /// <summary>
        /// The color
        /// </summary>
        private readonly UiWidgetTheme _theme = new UiWidgetTheme
        {
            Shape = UiWidgetShape.CutCorner,
            PanelFill = new Color(16, 24, 16, 240), PanelRaised = new Color(26, 38, 24, 244),
            Border = new Color(86, 102, 72, 255), BorderBright = new Color(255, 208, 92, 255),
            Accent = new Color(255, 208, 92, 255), AccentSoft = new Color(148, 214, 108, 255),
            ButtonFill = new Color(28, 40, 26, 248), ButtonHover = new Color(44, 62, 36, 250),
            ButtonSelected = new Color(88, 74, 34, 252), ButtonDisabled = new Color(18, 24, 18, 230),
            Text = new Color(240, 242, 230, 255), MutedText = new Color(172, 184, 168, 255),
            SelectedText = new Color(255, 246, 210, 255), Track = new Color(10, 16, 10, 255),
            Positive = new Color(136, 234, 158, 255), Negative = new Color(255, 124, 116, 255)
        };
        /// <summary>
        /// Gets the value of the theme
        /// </summary>
        private UiWidgetTheme Theme => _theme;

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
        /// Moneys the v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The string</returns>
        private static string Money(double v) => "$" + v.ToString("#,##0", Inv);
        /// <summary>
        /// Moneys the 2 using the specified v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The string</returns>
        private static string Money2(double v) => "$" + v.ToString("#,##0.00", Inv);
        /// <summary>
        /// Pcts the v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The string</returns>
        private static string Pct(float v) => (Math.Round(Math.Max(0f, Math.Min(1f, v)) * 100f)).ToString("0", Inv) + "%";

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
        private void Label(UiBatch ui, string text, float x, float y, Color color, float scale = 0.62f, UiTextAlign align = UiTextAlign.Left, bool shadow = true)
        {
            ui.Text(text ?? string.Empty, x, y, color, Math.Max(0.36f, scale), align, shadow);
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
        private bool Button(UiBatch ui, float x, float y, float w, float h, string label, bool selected = false, bool enabled = true, float scale = 0.62f)
        {
            bool hover = Hover(x, y, w, h);
            UiWidgets.Button(ui, x, y, w, h, label, selected, hover && enabled, Theme, Math.Max(0.38f, scale), enabled);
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
        private bool ToggleRow(UiBatch ui, float x, float y, float w, float h, string label, bool on, Action toggle, float scale = 0.56f)
        {
            bool hover = Hover(x, y, w, h);
            UiWidgets.Toggle(ui, x, y, w, h, label, on, hover, Theme, Math.Max(0.42f, scale));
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
        private bool StepRow(UiBatch ui, float x, float y, float w, float h, string label, string value, Action minus, Action plus, float scale = 0.54f, bool enabled = true)
        {
            Label(ui, label, x + 4f, y + h * 0.24f, ClText, scale);
            float bs = h;
            float vw = Math.Max(74f, BitmapFont.MeasureWidth(value ?? string.Empty, scale) + 14f);
            float mx = x + w - vw - bs, px = x + w - bs;
            bool changed = false;
            if (Button(ui, mx, y, bs, h, "<", false, enabled, 0.62f)) { minus?.Invoke(); changed = true; }
            ui.Text(value ?? string.Empty, mx + bs, y + h * 0.24f, enabled ? ClAccent : ClMuted, scale, UiTextAlign.Center);
            if (Button(ui, px, y, bs, h, ">", false, enabled, 0.62f)) { plus?.Invoke(); changed = true; }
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
            ui.Rect(0f, 0f, DesignW, DesignH, new Color(8, 12, 8, 255));
            Image bg = GetImage(image);
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, DesignW, DesignH);
            ui.Rect(0f, 0f, DesignW, DesignH, new Color(6, 10, 6, dimAlpha));
        }

        /// <summary>
        /// Draws the header using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="title">The title</param>
        /// <param name="subtitle">The subtitle</param>
        private void DrawHeader(UiBatch ui, string title, string subtitle)
        {
            ui.Rect(0f, 0f, DesignW, 64f, new Color(10, 16, 10, 230));
            ui.Rect(0f, 64f, DesignW, 1f, ClBorder);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 26f, 5f, 54f, 54f);
            Label(ui, title, 92f, 8f, ClAccent, 0.94f);
            Label(ui, subtitle, 94f, 35f, ClMuted, 0.52f);
        }

        /// <summary>
        /// Draws the game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="viewport">The viewport</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            _frameTimeSmoothed = Math.Max(1f / 240f, _frameTimeSmoothed);
            ui.Rect(0f, 0f, DesignW, DesignH, new Color(8, 12, 8, 255));
            switch (_screen)
            {
                case FarmScreen.MainMenu: DrawMainMenu(ui); break;
                case FarmScreen.NewGame: DrawNewGame(ui); break;
                case FarmScreen.LoadGame: DrawLoadGame(ui); break;
                case FarmScreen.Settings: DrawSettings(ui); break;
                case FarmScreen.Credits: DrawCredits(ui); break;
                case FarmScreen.Game: DrawGameplay(ui); break;
                case FarmScreen.Management: DrawManagement(ui); break;
                case FarmScreen.Map: DrawManagement(ui); break;
                case FarmScreen.Market: DrawMarket(ui); break;
                case FarmScreen.VehicleShop: DrawVehicleShop(ui); break;
                case FarmScreen.AnimalsUI: DrawAnimals(ui); break;
                case FarmScreen.ProductionUI: DrawProduction(ui); break;
                case FarmScreen.WorkersUI: DrawWorkers(ui); break;
                case FarmScreen.ContractsUI: DrawContracts(ui); break;
                case FarmScreen.BuildMode: DrawGameplay(ui); break;
                case FarmScreen.Statistics: DrawStatistics(ui); break;
            }
            DrawParticles(ui);
            DrawBannerAndToasts(ui);
            if (_screenFade > 0f) ui.Rect(0f, 0f, DesignW, DesignH, new Color(0, 0, 0, (int)(220f * _screenFade * _screenFade)));
        }

        /// <summary>
        /// Draws the particles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawParticles(UiBatch ui)
        {
            if (!_config.Settings.ShowParticles) return;
            for (int i = 0; i < _particles.Count; i++)
            {
                FarmParticle p = _particles[i];
                float a = Math.Max(0f, Math.Min(1f, p.Life / Math.Max(0.01f, p.MaxLife)));
                Image img = GetImage(p.Image);
                Color c = A(p.Color, (int)(p.Color.A * a));
                if (img != null) ui.Image(img, p.X, p.Y, p.Size, p.Size, c);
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
                ui.Rect(0f, 78f, DesignW, 54f, new Color(8, 12, 8, (int)(210f * a)));
                ui.Rect(0f, 78f, DesignW, 2f, A(_bannerColor, (int)(210f * a)));
                Label(ui, _bannerText, DesignW * 0.5f, 92f, A(_bannerColor, (int)(255f * a)), 0.9f, UiTextAlign.Center);
            }
            float y = DesignH - 16f - Math.Min(5, _toasts.Count) * 28f;
            int start = Math.Max(0, _toasts.Count - 5);
            for (int i = start; i < _toasts.Count; i++)
            {
                FarmToast t = _toasts[i];
                float a = Math.Max(0f, Math.Min(1f, t.Life / Math.Max(0.2f, t.MaxLife * 0.35f)));
                float w = Math.Min(880f, BitmapFont.MeasureWidth(t.Text, 0.52f) + 34f);
                ui.Rect((DesignW - w) * 0.5f, y, w, 24f, new Color(8, 12, 8, (int)(212f * a)));
                ui.Rect((DesignW - w) * 0.5f, y, 3f, 24f, A(t.Color, (int)(255f * a)));
                Label(ui, t.Text, DesignW * 0.5f + 4f, y + 4f, A(t.Color, (int)(255f * a)), 0.5f, UiTextAlign.Center);
                y += 27f;
            }
        }

        // ------------------------------------------------------------------
        //  Main menu and navigation screens
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_menu.bmp", 118);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 52f, 54f, 230f, 230f);
            Label(ui, "FARMING SIMULATOR", 302f, 58f, ClAccent, 1.72f);
            Label(ui, "ULTIMATE FARMING EMPIRE", 308f, 122f, ClAccentSoft, 0.86f);
            ui.Rect(308f, 152f, 556f, 2f, ClBorder);
            DrawWrapped(ui, "Grow a living agricultural empire: fifteen field crops, six livestock species, drivable tractors and harvesters, real soil and weather, nine production chains, dynamic markets, supply contracts, workers, seasons and six game modes.", 308f, 170f, 556f, ClText, 0.64f, 5);
            Label(ui, "FROM SEED TO SHELF", 308f, 282f, ClAccent, 0.62f);
            DrawWrapped(ui, "Plough, cultivate, seed, fertilize, spray, irrigate and harvest. Raise cattle, sheep, pigs, chickens, goats and horses. Mill, bake, churn, press, ferment and package goods, then sell to seven buyer types.", 308f, 304f, 556f, ClMuted, 0.56f, 4);

            UiWidgets.Panel(ui, 52f, 448f, 806f, 204f, Theme, false, true);
            float px = 74f, py = 462f;
            Label(ui, "FARM SIMULATION FEATURES", px, py, ClAccentSoft, 0.58f); py += 26f;
            string[] feats =
            {
                "15 crops with full growth, soil and climate lifecycles  -  6 animal species with welfare, breeding and products",
                "5 tractor classes, 5 harvesters, delivery truck and 19+ implements with power compatibility and wear",
                "9 production chains: mill, bakery, dairy, creamery, sawmill, feed factory, oil plant, packaging and winery",
                "Dynamic market prices, 7 buyer types, supply contracts, missions, loans, taxes and asset value",
                "Views: Farm, Field, Vehicle, Animal and Management  -  3 save slots, autosave and original synthesized audio"
            };
            for (int i = 0; i < feats.Length; i++) { DrawWrapped(ui, feats[i], px, py, 760f, i < 2 ? ClText : ClMuted, 0.5f, 2); py += 30f; }
            Label(ui, "Original procedural art and synthesized audio - built on ALIS ImmediateModeGame", 52f, 678f, ClMuted, 0.44f);

            UiWidgets.Panel(ui, 890f, 56f, 338f, 608f, Theme, true, true);
            float x = 910f, w = 298f, y = 78f;
            Label(ui, "MAIN MENU", x + 4f, y, ClAccentSoft, 0.64f); y += 28f;
            if (Button(ui, x, y, w, 42f, "NEW GAME", true, true, 0.72f)) OpenNewGame(); y += 51f;
            if (Button(ui, x, y, w, 38f, "CONTINUE (AUTOSAVE)", false, true, 0.62f)) { if (!LoadAutoSave()) LoadSlot(1); } y += 45f;
            if (Button(ui, x, y, w, 38f, "LOAD GAME", false, true, 0.64f)) OpenLoad(FarmScreen.MainMenu); y += 45f;
            if (Button(ui, x, y, w, 38f, "CHALLENGES", false, true, 0.64f)) { _selectedMode = FarmMode.Challenge; OpenNewGame(); } y += 45f;
            if (Button(ui, x, y, w, 38f, "SETTINGS", false, true, 0.64f)) OpenSettings(FarmScreen.MainMenu); y += 45f;
            if (Button(ui, x, y, w, 38f, "CREDITS & GUIDE", false, true, 0.62f)) GoToScreen(FarmScreen.Credits); y += 45f;
            if (Button(ui, x, y, w, 36f, "EXIT", false, true, 0.6f)) Context?.Exit(); y += 44f;
            Label(ui, "Six modes", x + 4f, y, ClAccentSoft, 0.54f); y += 20f;
            Label(ui, "Career  -  Sandbox  -  6 Challenges", x + 4f, y, ClMuted, 0.46f); y += 19f;
            Label(ui, "Realistic Farming  -  Custom Farm", x + 4f, y, ClMuted, 0.46f);
            FarmSlotInfo[] slots = FarmSaveSystem.ListSlots(_config.Directory);
            int saves = slots.Count(s => s.Exists);
            Label(ui, "Save slots used: " + saves + "/3", x + 4f, 618f, ClMuted, 0.46f);
        }

        /// <summary>
        /// Modes the name using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <returns>The string</returns>
        private static string ModeName(FarmMode m)
        {
            switch (m)
            {
                case FarmMode.Career: return "CAREER";
                case FarmMode.Sandbox: return "SANDBOX";
                case FarmMode.Challenge: return "CHALLENGE";
                case FarmMode.Realistic: return "REALISTIC";
                default: return "CUSTOM";
            }
        }

        /// <summary>
        /// Modes the description using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <returns>The string</returns>
        private static string ModeDescription(FarmMode m)
        {
            switch (m)
            {
                case FarmMode.Career: return "Classic progression from a modest farm to a regional empire. Unlock crops and grow your net worth.";
                case FarmMode.Sandbox: return "All parcels, level 6 and $500,000. Build, experiment and farm freely with no restrictions.";
                case FarmMode.Challenge: return "Six tightly-scoped scenarios with explicit win conditions and deadlines.";
                case FarmMode.Realistic: return "Tighter economy, faster wear, stricter weather delays, higher upkeep and loan interest.";
                default: return "Custom farm name, map size and starting crops for a tailored playthrough.";
            }
        }

        /// <summary>
        /// Draws the new game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawNewGame(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_farm_spring.bmp", 156);
            DrawHeader(ui, "NEW FARM", "Choose a name, a game mode and your starting conditions. Career and challenge starts are balanced for a fresh farm.");
            FarmMode[] modes = { FarmMode.Career, FarmMode.Sandbox, FarmMode.Challenge, FarmMode.Realistic, FarmMode.Custom };
            for (int i = 0; i < modes.Length; i++)
            {
                FarmMode m = modes[i];
                float x = 48f + (i % 3) * 288f, y = 84f + (i / 3) * 112f;
                bool sel = _selectedMode == m, hover = Hover(x, y, 270f, 98f);
                UiWidgets.Panel(ui, x, y, 270f, 98f, Theme, sel || hover, false);
                Label(ui, ModeName(m), x + 12f, y + 8f, sel ? ClAccent : ClText, 0.66f);
                DrawWrapped(ui, ModeDescription(m), x + 12f, y + 34f, 246f, sel ? ClText : ClMuted, 0.46f, 4);
                if (hover && _leftPressed) { _leftPressed = false; _selectedMode = m; Sfx("Audio/ui_button.wav", 0.36f); }
            }
            UiWidgets.Panel(ui, 918f, 84f, 314f, 214f, Theme, true, true);
            Label(ui, "FARM NAME", 936f, 96f, ClAccentSoft, 0.56f);
            ui.Rect(936f, 122f, 278f, 38f, new Color(10, 16, 10, 240));
            ui.Outline(936f, 122f, 278f, 38f, 1f, _newGameNameEditing ? ClAccent : ClBorder);
            Label(ui, string.IsNullOrEmpty(_newFarmName) ? "_" : _newFarmName + (_newGameNameEditing && ((int)(_time * 2f) % 2 == 0) ? "|" : ""), 946f, 132f, ClText, 0.62f);
            if (Hover(936f, 122f, 278f, 38f) && _leftPressed) { _leftPressed = false; _newGameNameEditing = true; }
            Label(ui, "Click the field, type a name, Enter to finish.", 936f, 168f, ClMuted, 0.42f);
            Label(ui, "Selected mode: " + ModeName(_selectedMode), 936f, 198f, ClAccent, 0.56f);
            DrawWrapped(ui, ModeDescription(_selectedMode), 936f, 226f, 278f, ClText, 0.48f, 4);

            if (_selectedMode == FarmMode.Challenge)
            {
                UiWidgets.Panel(ui, 48f, 314f, 868f, 294f, Theme, false, true);
                Label(ui, "SELECT CHALLENGE", 68f, 326f, ClAccentSoft, 0.58f);
                for (int i = 0; i < ChallengeCatalog.All.Length; i++)
                {
                    ChallengeDef ch = ChallengeCatalog.All[i];
                    float x = 68f + (i % 3) * 278f, y = 356f + (i / 3) * 116f;
                    bool sel = _challengeIndex == i, hover = Hover(x, y, 262f, 102f);
                    UiWidgets.Panel(ui, x, y, 262f, 102f, Theme, sel || hover, false);
                    Label(ui, ch.Name, x + 10f, y + 8f, sel ? ClAccent : ClText, 0.56f);
                    Label(ui, ch.Days + " days" + (ch.TargetProfit > 1 ? "  -  profit " + Money(ch.TargetProfit) : string.Empty), x + 10f, y + 32f, ClMuted, 0.44f);
                    DrawWrapped(ui, ch.Description, x + 10f, y + 52f, 242f, sel ? ClText : ClMuted, 0.42f, 3);
                    if (hover && _leftPressed) { _leftPressed = false; _challengeIndex = i; Sfx("Audio/ui_button.wav", 0.34f); }
                }
            }
            else
            {
                UiWidgets.Panel(ui, 48f, 314f, 868f, 294f, Theme, false, true);
                Label(ui, "STARTING OVERVIEW", 68f, 326f, ClAccentSoft, 0.58f);
                string[,] rows =
                {
                    { "Starting cash", _selectedMode == FarmMode.Sandbox ? Money(500000) : _selectedMode == FarmMode.Realistic ? Money(28000) : Money(30000) },
                    { "Starting parcels", "2 owned parcels (Home Field and South Paddock)" },
                    { "Starting machinery", "Utility tractor, plow, cultivator, seed drill, spreader, sprayer and trailer" },
                    { "Starting storage", "Farm warehouse 6,000 kg, silo, cold room, fuel and water reserves" },
                    { "Starting supplies", "Seed, fertilizer, crop protection, hay, animal feed, fuel and water" },
                    { "Crops available", "15 crops across grain, root, fibre, fruit, vegetable and vine classes" },
                    { "Victory / progression", _selectedMode == FarmMode.Career ? "Grow net worth and reach farm level 6" : _selectedMode == FarmMode.Challenge ? "Complete the selected scenario objective" : "Free-form farming" }
                };
                for (int i = 0; i < rows.GetLength(0); i++)
                {
                    float ry = 358f + i * 33f;
                    ui.Rect(68f, ry, 826f, 29f, new Color(12, 20, 12, 232));
                    Label(ui, rows[i, 0], 78f, ry + 6f, ClMuted, 0.48f);
                    Label(ui, rows[i, 1], 884f, ry + 6f, ClText, 0.48f, UiTextAlign.Right);
                }
            }
            if (Button(ui, 48f, 636f, 180f, 44f, "BACK", false, true, 0.62f)) GoToScreen(FarmScreen.MainMenu);
            if (Button(ui, 1018f, 636f, 214f, 44f, "START FARM", true, true, 0.74f)) StartNewGame();
            Label(ui, "You can save at any time to three slots. Autosave also runs every new day.", 344f, 650f, ClMuted, 0.48f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the load game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLoadGame(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_farm_autumn.bmp", 166);
            DrawHeader(ui, "SAVE SLOTS", _loadReturn == FarmScreen.Game ? "Save your current farm or load another slot. Escape returns to the farm." : "Load a saved farm or start a new one.");
            FarmSlotInfo[] slots = FarmSaveSystem.ListSlots(_config.Directory);
            for (int i = 0; i < slots.Length; i++)
            {
                FarmSlotInfo s = slots[i];
                float y = 92f + i * 168f;
                UiWidgets.Panel(ui, 82f, y, 1116f, 150f, Theme, true, false);
                Label(ui, "SLOT " + s.Slot, 104f, y + 12f, ClAccent, 0.84f);
                if (!s.Exists)
                {
                    Label(ui, "Empty slot", 104f, y + 52f, ClMuted, 0.62f);
                    Label(ui, "No farm is stored here.", 104f, y + 82f, ClMuted, 0.48f);
                }
                else
                {
                    Label(ui, s.FarmName, 104f, y + 48f, ClText, 0.76f);
                    Label(ui, s.Mode + "  -  Year " + s.Year + ", " + TimeWeatherSystem.SeasonNames[Math.Max(0, Math.Min(3, s.Season))] + " day " + s.Day + "  -  Farm level " + s.Level, 104f, y + 80f, ClMuted, 0.52f);
                    Label(ui, "Cash " + Money(s.Money) + "   Net worth " + Money(s.NetWorth) + "   Vehicles " + s.Vehicles + "   Animals " + s.Animals, 104f, y + 106f, ClMuted, 0.48f);
                    Label(ui, "Saved " + s.SavedAt, 1176f, y + 18f, ClMuted, 0.44f, UiTextAlign.Right);
                }
                if (Button(ui, 894f, y + 52f, 136f, 40f, "LOAD", true, s.Exists, 0.56f))
                {
                    if (LoadSlot(s.Slot)) { _game.Resume(); }
                }
                if (_loadReturn == FarmScreen.Game)
                {
                    if (Button(ui, 1040f, y + 52f, 136f, 40f, "SAVE HERE", false, true, 0.5f)) { SaveSlot(s.Slot); }
                }
                if (s.Exists && Button(ui, 1040f, y + 98f, 136f, 30f, "DELETE", false, true, 0.44f))
                {
                    FarmSaveSystem.DeleteSlot(_config.Directory, s.Slot); ShowToast("Slot " + s.Slot + " deleted.", ClWarn, 1.8f);
                }
            }
            if (Button(ui, 82f, 644f, 190f, 40f, "BACK", false, true, 0.6f)) GoToScreen(_loadReturn == FarmScreen.Game && _game.World != null ? FarmScreen.Game : FarmScreen.MainMenu);
            Label(ui, "Saved farms include crops, soil, weather, livestock, machinery, storage, market, contracts and ledger.", 1210f, 656f, ClMuted, 0.46f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the settings using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSettings(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_menu.bmp", 160);
            DrawHeader(ui, "SETTINGS", "Tune audio, time flow, HUD and effects. Changes are saved automatically.");
            UiWidgets.Panel(ui, 250f, 76f, 780f, 620f, Theme, true, true);
            float x = 274f, w = 732f, y = 94f;
            bool changed = false;
            FarmSettings s = _config.Settings;
            if (ToggleRow(ui, x, y, w, 34f, "Music enabled", s.MusicEnabled, () => s.MusicEnabled = !s.MusicEnabled)) changed = true; y += 40f;
            if (StepRow(ui, x, y, w, 34f, "Music volume", s.MusicVolume.ToString(Inv), () => s.MusicVolume = Math.Max(0, s.MusicVolume - 5), () => s.MusicVolume = Math.Min(100, s.MusicVolume + 5))) changed = true; y += 40f;
            if (ToggleRow(ui, x, y, w, 34f, "Sound effects enabled", s.SfxEnabled, () => s.SfxEnabled = !s.SfxEnabled)) changed = true; y += 40f;
            if (StepRow(ui, x, y, w, 34f, "Sound effect volume", s.SfxVolume.ToString(Inv), () => s.SfxVolume = Math.Max(0, s.SfxVolume - 5), () => s.SfxVolume = Math.Min(100, s.SfxVolume + 5))) changed = true; y += 40f;
            if (StepRow(ui, x, y, w, 34f, "Game time scale", s.TimeScale.ToString("0.00", Inv) + "x", () => s.TimeScale = Math.Max(0.25f, s.TimeScale - 0.25f), () => s.TimeScale = Math.Min(8f, s.TimeScale + 0.25f))) changed = true; y += 40f;
            if (ToggleRow(ui, x, y, w, 34f, "Show in-game HUD", s.ShowHud, () => s.ShowHud = !s.ShowHud)) changed = true; y += 40f;
            if (ToggleRow(ui, x, y, w, 34f, "Show particles and weather effects", s.ShowParticles, () => s.ShowParticles = !s.ShowParticles)) changed = true; y += 40f;
            if (ToggleRow(ui, x, y, w, 34f, "Autosave every new day", s.AutoSave, () => s.AutoSave = !s.AutoSave)) changed = true; y += 40f;
            if (ToggleRow(ui, x, y, w, 34f, "Edge / free camera mode", s.EdgePan, () => s.EdgePan = !s.EdgePan)) changed = true; y += 44f;
            DrawWrapped(ui, "Controls: W/S or arrows drive, A/D steer; E activates the attached implement; G attaches a compatible implement; Q detaches; R refuels; H quick-harvests. In the HUD, Tab cycles views, F toggles camera follow, +/- zooms and Escape pauses. Shortcuts: M market, B build, V vehicles, N animals, P production, K workers, C contracts, T statistics, F5 quicksave and F9 quickload.", x, y, w, ClMuted, 0.48f, 4);
            if (changed) { s.Sanitize(); _game.Settings = s; _config.SaveSettings(); }
            if (Button(ui, 274f, 634f, 188f, 38f, "RESET DEFAULTS", false, true, 0.52f)) { _config.Settings = new FarmSettings(); _game.Settings = _config.Settings; _config.SaveSettings(); }
            if (Button(ui, 856f, 634f, 152f, 38f, "BACK", true, true, 0.58f)) { _config.SaveSettings(); GoToScreen(_settingsReturn); }
        }

        /// <summary>
        /// Draws the credits using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCredits(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_farm_summer.bmp", 170);
            DrawHeader(ui, "GUIDE & CREDITS", "FARMING SIMULATOR - ULTIMATE FARMING EMPIRE, an original ALIS sample.");
            UiWidgets.Panel(ui, 44f, 80f, 588f, 608f, Theme, false, true);
            UiWidgets.Panel(ui, 648f, 80f, 588f, 608f, Theme, false, true);
            float x = 64f, y = 94f;
            Label(ui, "FARMING LOOP", x, y, ClAccentSoft, 0.62f); y += 26f;
            string[] steps =
            {
                "1. Prepare: plough, cultivate (and optionally subsoil or level) an owned parcel.",
                "2. Seed: choose a crop in Field View, load seed, then seed by hand or with a seed drill.",
                "3. Care: fertilize within nutrient limits, spray weeds/pests/disease and irrigate in drought.",
                "4. Harvest: compatible harvester for grain, corn, potato, beet and cotton; hand-harvest for vegetables, fruit and vines.",
                "5. Store & process: route crops and animal goods through nine factory chains for higher value.",
                "6. Sell: use the Market screen, pick a buyer and fulfil supply contracts before their deadlines.",
                "7. Manage: hire and assign workers, maintain machinery, feed and breed livestock, build and upgrade.",
                "8. Grow: pay daily upkeep, salaries and loan interest; annual land tax is charged every 336 days."
            };
            for (int i = 0; i < steps.Length; i++) { DrawWrapped(ui, steps[i], x, y, 546f, i < 3 ? ClText : ClMuted, 0.5f, 3); y += 48f; }

            float rx = 668f, ry = 94f;
            Label(ui, "KEYS & VIEWS", rx, ry, ClAccentSoft, 0.62f); ry += 26f;
            string[] keys =
            {
                "W/S or Up/Down: throttle and reverse    A/D or Left/Right: steer",
                "E: activate implement    G: attach/detach compatible implement    R: refuel    H: quick harvest",
                "Tab: cycle Farm, Field, Vehicle, Animal, Management views    F: follow vehicle",
                "+ / -: zoom camera    Arrow keys pan when camera is free    Escape: pause",
                "M Market  -  B Build  -  V Vehicle Shop  -  N Animals  -  P Production",
                "K Workers  -  C Contracts  -  T Statistics  -  F5 Save  -  F9 Load"
            };
            for (int i = 0; i < keys.Length; i++) { DrawWrapped(ui, keys[i], rx, ry, 546f, ClText, 0.48f, 2); ry += 34f; }
            ry += 10f;
            Label(ui, "CREDITS", rx, ry, ClAccentSoft, 0.62f); ry += 26f;
            string[] credits =
            {
                "Design & programming: ALIS Samples Team",
                "Engine: ALIS ImmediateModeGame, UiBatch, UiWidgets and embedded asset pipeline",
                "Art: 187 original procedurally generated BMP sprites, tiles, backdrops and icons",
                "Audio: original synthesized WAV music and sound effects",
                "Game systems: soil/crop lifecycle, livestock welfare, machinery physics, production, market and contracts",
                "Documentation and commit messages are maintained in English as required by the repository rules."
            };
            for (int i = 0; i < credits.Length; i++) { DrawWrapped(ui, credits[i], rx, ry, 546f, i < 2 ? ClText : ClMuted, 0.48f, 2); ry += 36f; }
            if (Button(ui, 1052f, 636f, 162f, 38f, "BACK", true, true, 0.58f)) GoToScreen(FarmScreen.MainMenu);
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
            UiWidgets.ModalScrim(ui, DesignW, DesignH, 178, new Color(0, 0, 0, 255));
            UiWidgets.Panel(ui, 350f, 104f, 580f, 520f, Theme, true, true);
            Label(ui, "PAUSED", 640f, 122f, ClAccent, 1.2f, UiTextAlign.Center);
            FarmWorld w = _game.World;
            Label(ui, (w != null ? w.FarmName + "  -  " + TimeWeatherSystem.SeasonNames[(int)w.Time.Season] + " " + w.Time.Day + ", " + w.Time.FormatClock() : string.Empty), 640f, 160f, ClMuted, 0.56f, UiTextAlign.Center);
            float x = 404f, y = 200f, bw = 472f;
            if (Button(ui, x, y, bw, 42f, "RESUME", true, true, 0.68f)) _game.Resume(); y += 50f;
            if (Button(ui, x, y, bw, 38f, "SAVE GAME", false, true, 0.6f)) OpenLoad(FarmScreen.Game); y += 46f;
            if (Button(ui, x, y, bw, 38f, "LOAD GAME", false, true, 0.6f)) OpenLoad(FarmScreen.Game); y += 46f;
            if (Button(ui, x, y, bw, 38f, "SETTINGS", false, true, 0.6f)) OpenSettings(FarmScreen.Game); y += 46f;
            if (Button(ui, x, y, bw, 38f, "MAIN MENU", false, true, 0.6f)) ExitToMenu();
            Label(ui, "The simulation is paused. Escape resumes.", 640f, 586f, ClMuted, 0.46f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the result overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawResultOverlay(UiBatch ui)
        {
            FarmWorld w = _game.World; if (w == null) return;
            bool won = w.ChallengeWon;
            UiWidgets.ModalScrim(ui, DesignW, DesignH, 186, new Color(0, 0, 0, 255));
            UiWidgets.Panel(ui, 330f, 116f, 620f, 484f, Theme, true, true);
            Label(ui, won ? "CHALLENGE COMPLETE" : "CHALLENGE FAILED", 640f, 138f, won ? ClGood : ClBad, 1.08f, UiTextAlign.Center);
            ChallengeDef ch = ChallengeCatalog.All.FirstOrDefault(c => c.Id == w.Options.ChallengeId);
            Label(ui, ch != null ? ch.Name : w.Mode.ToString(), 640f, 182f, ClAccent, 0.74f, UiTextAlign.Center);
            DrawWrapped(ui, won ? "You fulfilled the objective within the deadline. The valley recognizes your achievement." : (string.IsNullOrEmpty(w.ChallengeFailure) ? "The challenge objective was not met before the deadline." : w.ChallengeFailure), 374f, 218f, 532f, ClText, 0.58f, 3);
            string[,] rows =
            {
                { "Days elapsed", (w.Time.Day - 1).ToString(Inv) }, { "Net profit", Money(w.NetProfit) }, { "Total harvested units", w.TotalHarvestedUnits.ToString(Inv) },
                { "Completed contracts", w.CompletedContracts.ToString(Inv) }, { "Animals", w.Animals.Count.ToString(Inv) }, { "Net worth", Money(w.NetWorth()) }
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float ry = 288f + i * 30f;
                ui.Rect(374f, ry, 532f, 26f, new Color(12, 20, 12, 235));
                Label(ui, rows[i, 0], 384f, ry + 5f, ClMuted, 0.5f);
                Label(ui, rows[i, 1], 896f, ry + 5f, ClText, 0.5f, UiTextAlign.Right);
            }
            if (Button(ui, 374f, 500f, 250f, 42f, "CONTINUE FARMING", true, true, 0.6f)) { _game.Resume(); _resultHandled = true; }
            if (Button(ui, 656f, 500f, 250f, 42f, "MAIN MENU", false, true, 0.6f)) ExitToMenu();
            Label(ui, "You may keep playing this farm after the challenge ends.", 640f, 556f, ClMuted, 0.46f, UiTextAlign.Center);
        }
    }
}
