// --------------------------------------------------------------------------
//  File:SphericalDirector.Render.cs
//  Alis: SPHERICAL - menus, world select, level select, challenges, settings, controls, credits and overlays
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The spherical director class
    /// </summary>
    public sealed partial class SphericalDirector
    {
        /// <summary>
        /// The invariant culture
        /// </summary>
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClText = new Color(236, 242, 250, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClMuted = new Color(164, 180, 200, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClAccent = new Color(255, 204, 96, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClAccentSoft = new Color(112, 204, 232, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClGood = new Color(126, 232, 166, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClBad = new Color(255, 118, 118, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClWarn = new Color(255, 172, 96, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClBorder = new Color(58, 80, 108, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClTrack = new Color(6, 10, 16, 255);

        /// <summary>
        /// The color
        /// </summary>
        private readonly UiWidgetTheme _theme = new UiWidgetTheme
        {
            Shape = UiWidgetShape.CutCorner,
            PanelFill = new Color(10, 16, 26, 240), PanelRaised = new Color(18, 28, 42, 244),
            Border = new Color(58, 80, 108, 255), BorderBright = new Color(255, 204, 96, 255),
            Accent = new Color(255, 204, 96, 255), AccentSoft = new Color(112, 204, 232, 255),
            ButtonFill = new Color(20, 30, 44, 248), ButtonHover = new Color(32, 48, 68, 250),
            ButtonSelected = new Color(76, 62, 34, 252), ButtonDisabled = new Color(16, 20, 28, 230),
            Text = new Color(236, 242, 250, 255), MutedText = new Color(164, 180, 200, 255),
            SelectedText = new Color(255, 246, 214, 255), Track = new Color(6, 10, 16, 255),
            Positive = new Color(126, 232, 166, 255), Negative = new Color(255, 118, 118, 255)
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
        /// Formats the time using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        private static string FormatTime(float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f) seconds = 0f;
            int total = (int)Math.Floor(seconds);
            int mins = total / 60; int secs = total % 60;
            return mins.ToString("00", Inv) + ":" + secs.ToString("00", Inv);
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
        private void Label(UiBatch ui, string text, float x, float y, Color color, float scale = 0.62f, UiTextAlign align = UiTextAlign.Left, bool shadow = true)
        {
            ui.Text(text ?? string.Empty, x, y, color, Math.Max(0.38f, scale), align, shadow);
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
            UiWidgets.Button(ui, x, y, w, h, label, selected, hover && enabled, Theme, Math.Max(0.4f, scale), enabled);
            if (enabled && hover && _leftPressed)
            {
                _leftPressed = false; Sfx("Audio/ui_button.wav", 0.42f); return true;
            }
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
        private bool ToggleRow(UiBatch ui, float x, float y, float w, float h, string label, bool on, Action toggle, float scale = 0.58f)
        {
            bool hover = Hover(x, y, w, h);
            UiWidgets.Toggle(ui, x, y, w, h, label, on, hover, Theme, Math.Max(0.44f, scale));
            if (hover && _leftPressed) { _leftPressed = false; Sfx("Audio/ui_button.wav", 0.36f); toggle?.Invoke(); return true; }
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
        private bool StepRow(UiBatch ui, float x, float y, float w, float h, string label, string value, Action minus, Action plus, float scale = 0.56f, bool enabled = true)
        {
            Label(ui, label, x + 4f, y + h * 0.24f, ClText, scale);
            float bs = h;
            float vw = Math.Max(76f, BitmapFont.MeasureWidth(value ?? string.Empty, scale) + 14f);
            float mx = x + w - vw - bs, px = x + w - bs;
            bool changed = false;
            if (Button(ui, mx, y, bs, h, "<", false, enabled, 0.64f)) { minus?.Invoke(); changed = true; }
            ui.Text(value ?? string.Empty, mx + bs, y + h * 0.24f, enabled ? ClAccent : ClMuted, scale, UiTextAlign.Center);
            if (Button(ui, px, y, bs, h, ">", false, enabled, 0.64f)) { plus?.Invoke(); changed = true; }
            return changed;
        }

        /// <summary>
        /// Draws the bar simple using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="fraction">The fraction</param>
        /// <param name="color">The color</param>
        private void DrawBarSimple(UiBatch ui, float x, float y, float w, float h, float fraction, Color color)
        {
            float frac = Math.Max(0f, Math.Min(1f, fraction));
            ui.Rect(x, y, w, h, ClTrack);
            ui.Rect(x, y, w * frac, h, color);
            ui.Outline(x, y, w, h, 1f, A(ClBorder, 150));
        }

        /// <summary>
        /// Draws the background using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="image">The image</param>
        /// <param name="dimAlpha">The dim alpha</param>
        private void DrawBackground(UiBatch ui, string image, int dimAlpha = 150)
        {
            ui.Rect(0f, 0f, DesignW, DesignH, new Color(6, 10, 16, 255));
            Image bg = GetImage(image);
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, DesignW, DesignH);
            ui.Rect(0f, 0f, DesignW, DesignH, new Color(4, 8, 14, dimAlpha));
        }

        /// <summary>
        /// Draws the header using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="title">The title</param>
        /// <param name="subtitle">The subtitle</param>
        private void DrawHeader(UiBatch ui, string title, string subtitle)
        {
            ui.Rect(0f, 0f, DesignW, 64f, new Color(5, 9, 15, 222));
            ui.Rect(0f, 64f, DesignW, 1f, ClBorder);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 30f, 6f, 52f, 52f);
            Label(ui, title, 94f, 10f, ClAccent, 0.94f);
            Label(ui, subtitle, 96f, 36f, ClMuted, 0.54f);
        }

        /// <summary>
        /// Draws the stars using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="stars">The stars</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        private void DrawStars(UiBatch ui, int stars, float x, float y, float size = 22f)
        {
            Image star = GetImage("Props/golden_sphere.bmp");
            for (int i = 0; i < 3; i++)
            {
                float sx = x + i * (size + 6f);
                if (star != null) ui.Image(star, sx, y, size, size, i < stars ? new Color(255, 222, 132, 255) : new Color(90, 100, 114, 150));
                else ui.Rect(sx, y, size, size, i < stars ? ClAccent : new Color(70, 80, 94, 150));
            }
        }

        /// <summary>
        /// Draws the game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="viewport">The viewport</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            _frameTimeSmoothed = Math.Max(1f / 240f, _frameTimeSmoothed);
            ui.Rect(0f, 0f, DesignW, DesignH, new Color(6, 10, 16, 255));
            switch (_screen)
            {
                case SphericalScreen.MainMenu: DrawMainMenu(ui); break;
                case SphericalScreen.Worlds: DrawWorlds(ui); break;
                case SphericalScreen.LevelSelect: DrawLevelSelect(ui); break;
                case SphericalScreen.Challenges: DrawChallenges(ui); break;
                case SphericalScreen.Editor: DrawEditorScreen(ui, false); break;
                case SphericalScreen.Sandbox: DrawEditorScreen(ui, true); break;
                case SphericalScreen.Settings: DrawSettings(ui); break;
                case SphericalScreen.Controls: DrawControls(ui); break;
                case SphericalScreen.Credits: DrawCredits(ui); break;
                case SphericalScreen.Game: DrawGameScreen(ui); break;
            }
            if (_screenFade > 0f) ui.Rect(0f, 0f, DesignW, DesignH, new Color(0, 0, 0, (int)(220f * _screenFade * _screenFade)));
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
            DrawBackground(ui, "Backgrounds/bg_menu.bmp", 132);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 64f, 84f, 286f, 286f);
            Label(ui, "SPHERICAL", 356f, 84f, ClAccent, 2.0f);
            Label(ui, "THE PHYSICS PUZZLE ADVENTURE", 362f, 154f, ClAccentSoft, 0.82f);
            ui.Rect(362f, 184f, 430f, 2f, ClBorder);
            DrawWrapped(ui, "Roll, bounce, slide and manipulate the world. Fifty hand-designed physics puzzles across five worlds, seven special spheres, real materials, mechanisms, hazards and a complete level editor.", 362f, 202f, 430f, ClText, 0.68f, 5);
            Label(ui, "PHYSICS IS THE PUZZLE", 362f, 306f, ClAccent, 0.62f);
            DrawWrapped(ui, "Master inertia on ramps, weigh plates with crates, melt ice with Fire, phase barriers with Energy, bend gravity in the core and build your own mechanisms.", 362f, 326f, 430f, ClMuted, 0.58f, 4);
            // Profile card.
            UiWidgets.Panel(ui, 60f, 486f, 730f, 172f, Theme, false, true);
            float px = 80f, py = 500f;
            Label(ui, "CAMPAIGN PROFILE", px, py, ClAccentSoft, 0.6f);
            Label(ui, "Completion " + Math.Round(_config.Progress.CompletionPercent()) + "%   -   Stars " + ProgressionSystem.TotalStars(_config.Progress) + "/150   -   Achievements " + _config.Progress.Achievements.Count + "/" + AchievementCatalog.All.Length, px, py + 26f, ClText, 0.56f);
            Label(ui, "Levels completed " + _config.Progress.TotalCompletions + "   -   Orbs " + _config.Progress.TotalOrbs + "   -   Keys " + _config.Progress.TotalKeys + "   -   Golden " + _config.Progress.TotalGolden + "   -   Secrets " + _config.Progress.TotalSecrets, px, py + 50f, ClMuted, 0.5f);
            Label(ui, "Total play " + FormatTime(_config.Progress.TotalPlaySeconds) + "   -   Restarts " + _config.Progress.TotalRestarts + "   -   Deaths/Failures " + _config.Progress.TotalDeaths, px, py + 72f, ClMuted, 0.5f);
            Label(ui, "Custom levels saved: " + _config.Progress.CustomLevels.Count + "   -   Challenges completed: " + _config.Progress.CompletedChallenges.Count + "/" + ChallengeCatalog.All.Length, px, py + 94f, ClMuted, 0.5f);
            Label(ui, "Original procedural art and audio - built with ALIS ImmediateModeGame", 60f, 678f, ClMuted, 0.46f);

            UiWidgets.Panel(ui, 850f, 72f, 368f, 602f, Theme, true, true);
            float x = 870f, w = 328f, y = 94f;
            Label(ui, "MAIN MENU", x + 4f, y, ClAccentSoft, 0.64f); y += 28f;
            if (Button(ui, x, y, w, 40f, "PLAY", true, true, 0.72f)) { OpenLevelSelect(_selectedWorld); }
            y += 48f;
            if (Button(ui, x, y, w, 38f, "CONTINUE", false, true, 0.66f)) ContinueLast();
            y += 45f;
            if (Button(ui, x, y, w, 38f, "LEVEL SELECT", false, true, 0.66f)) OpenLevelSelect(_selectedWorld);
            y += 45f;
            if (Button(ui, x, y, w, 38f, "WORLDS", false, true, 0.66f)) OpenWorlds();
            y += 45f;
            if (Button(ui, x, y, w, 38f, "CHALLENGE MODE", false, true, 0.66f)) { _challengeIndex = 0; GoToScreen(SphericalScreen.Challenges); }
            y += 45f;
            if (Button(ui, x, y, w, 38f, "SANDBOX", false, true, 0.66f)) OpenSandbox();
            y += 45f;
            if (Button(ui, x, y, w, 38f, "LEVEL EDITOR", false, true, 0.66f)) OpenEditor();
            y += 45f;
            if (Button(ui, x, y, w, 38f, "SETTINGS", false, true, 0.66f)) OpenSettings(SphericalScreen.MainMenu);
            y += 45f;
            if (Button(ui, x, y, w, 38f, "CREDITS", false, true, 0.66f)) GoToScreen(SphericalScreen.Credits);
            y += 45f;
            if (Button(ui, x, y, w, 36f, "EXIT", false, true, 0.62f)) Context?.Exit();
        }

        /// <summary>
        /// Worlds the subtitle using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The string</returns>
        private static string WorldSubtitle(WorldTheme theme)
        {
            switch (theme)
            {
                case WorldTheme.IndustrialComplex: return "Metal, conveyors, gears, pistons and counterweights.";
                case WorldTheme.FrozenDomain: return "Low friction ice, fragile blocks, wind and fire.";
                case WorldTheme.MagneticLab: return "Magnetic fields, circuits, energy barriers and receivers.";
                case WorldTheme.GravityCore: return "Inverted, zero, high, sideways and custom gravity.";
                default: return "Stone, wood, ramps, springs, pulleys and rolling hills.";
            }
        }

        /// <summary>
        /// Worlds the accent using the specified theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The color</returns>
        private static Color WorldAccent(WorldTheme theme)
        {
            switch (theme)
            {
                case WorldTheme.IndustrialComplex: return new Color(255, 166, 96, 255);
                case WorldTheme.FrozenDomain: return new Color(154, 226, 255, 255);
                case WorldTheme.MagneticLab: return new Color(188, 142, 255, 255);
                case WorldTheme.GravityCore: return new Color(112, 236, 226, 255);
                default: return new Color(158, 226, 132, 255);
            }
        }

        /// <summary>
        /// Draws the worlds using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorlds(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_menu.bmp", 156);
            DrawHeader(ui, "WORLDS", "Five themed physics worlds, ten handcrafted levels each. Finish a world to unlock the next.");
            for (int i = 0; i < 5; i++)
            {
                WorldTheme theme = (WorldTheme)i;
                int first = i * 10 + 1, last = first + 9;
                int stars = 0, completed = 0, orbs = 0, totalOrbs = 0, secrets = 0;
                for (int n = first; n <= last; n++)
                {
                    SphericalLevelDef def = LevelCatalog.Get(n);
                    LevelProgress lp = _config.Progress.Get(def.Id);
                    stars += lp.Stars; if (lp.Completions > 0) completed++;
                    orbs += lp.BestOrbs; totalOrbs += def.TotalOrbs; secrets += lp.SecretsFound;
                }
                bool unlocked = _config.Progress.IsWorldUnlocked(theme);
                float y = 92f + i * 118f;
                bool hover = Hover(110f, y, 1060f, 104f);
                UiWidgets.Panel(ui, 110f, y, 1060f, 104f, Theme, _selectedWorld == theme || hover, false);
                Color acc = WorldAccent(theme);
                Image thumb = GetImage(LevelCatalog.WorldBackground(theme));
                if (thumb != null) ui.Image(thumb, 124f, y + 10f, 150f, 84f, unlocked ? (Color?)null : new Color(100, 106, 116, 255));
                Label(ui, (i + 1) + ". " + LevelCatalog.WorldName(theme), 294f, y + 10f, unlocked ? acc : ClMuted, 0.82f);
                Label(ui, WorldSubtitle(theme), 296f, y + 40f, unlocked ? ClText : ClMuted, 0.52f);
                Label(ui, "Levels " + first + "-" + last + "   -   Completed " + completed + "/10   -   Stars " + stars + "/30   -   Orbs " + orbs + "/" + totalOrbs + "   -   Secrets " + secrets, 296f, y + 68f, ClMuted, 0.5f);
                if (!unlocked) Label(ui, "LOCKED", 1136f, y + 38f, ClWarn, 0.64f, UiTextAlign.Right);
                else UiWidgets.Chip(ui, 1020f, y + 30f, 120f, 34f, "EXPLORE", Theme, acc, 0.56f);
                if (hover && _leftPressed)
                {
                    _leftPressed = false; Sfx("Audio/ui_button.wav", 0.42f);
                    if (!unlocked) ShowToast("Complete the previous world to unlock " + LevelCatalog.WorldName(theme) + ".", ClWarn);
                    else OpenLevelSelect(theme);
                }
            }
            if (Button(ui, 110f, 676f, 150f, 32f, "BACK", true, true, 0.58f)) GoToScreen(SphericalScreen.MainMenu);
            Label(ui, "Complete levels in any order once unlocked. Every level can earn up to three stars.", 1136f, 684f, ClMuted, 0.48f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the level select using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLevelSelect(UiBatch ui)
        {
            DrawBackground(ui, LevelCatalog.WorldBackground(_selectedWorld), 166);
            DrawHeader(ui, "LEVEL SELECT - " + LevelCatalog.WorldName(_selectedWorld), "Pick a puzzle, then choose Campaign, Time Attack or Perfect Run.");
            for (int i = 0; i < 5; i++)
            {
                WorldTheme theme = (WorldTheme)i;
                bool unlocked = _config.Progress.IsWorldUnlocked(theme);
                float tx = 48f + i * 178f;
                if (Button(ui, tx, 74f, 170f, 30f, (i + 1) + " " + LevelCatalog.WorldName(theme).Split(' ')[0], theme == _selectedWorld, unlocked, 0.46f))
                {
                    if (!unlocked) ShowToast("World locked.", ClWarn); else OpenLevelSelect(theme);
                }
            }
            GameMode[] modes = { GameMode.Campaign, GameMode.TimeAttack, GameMode.PerfectRun };
            string[] modeNames = { "CAMPAIGN", "TIME ATTACK", "PERFECT RUN" };
            for (int i = 0; i < modes.Length; i++)
                if (Button(ui, 710f + i * 148f, 74f, 142f, 30f, modeNames[i], _selectedGameMode == modes[i], true, 0.46f)) _selectedGameMode = modes[i];

            int firstLevel = 1 + (int)_selectedWorld * 10;
            for (int i = 0; i < 10; i++)
            {
                int idx = firstLevel + i;
                SphericalLevelDef def = LevelCatalog.Get(idx);
                LevelProgress lp = _config.Progress.Get(def.Id);
                float x = 48f + (i % 2) * 410f, y = 120f + (i / 2) * 106f;
                bool selected = idx == _selectedLevelIndex;
                bool hover = Hover(x, y, 396f, 96f);
                UiWidgets.Panel(ui, x, y, 396f, 96f, Theme, selected || hover, false);
                Label(ui, idx.ToString("00"), x + 14f, y + 10f, lp.Unlocked ? ClAccent : ClMuted, 0.92f);
                Label(ui, def.Name, x + 64f, y + 10f, lp.Unlocked ? ClText : ClMuted, 0.68f);
                Label(ui, lp.Unlocked ? (lp.Completions > 0 ? "Best " + FormatTime(lp.BestTime) : "Not completed") : "LOCKED", x + 64f, y + 36f, lp.Unlocked ? ClMuted : ClWarn, 0.5f);
                DrawStars(ui, lp.Stars, x + 64f, y + 58f, 20f);
                Label(ui, "Par " + Math.Floor(def.ParTime) + "s   Gold " + Math.Floor(def.GoldTime) + "s", x + 380f, y + 66f, ClMuted, 0.44f, UiTextAlign.Right);
                if (hover && _leftPressed)
                {
                    _leftPressed = false; Sfx("Audio/ui_button.wav", 0.36f);
                    if (!lp.Unlocked) ShowToast("Locked: complete previous levels first.", ClWarn);
                    else _selectedLevelIndex = idx;
                }
            }
            SphericalLevelDef sel = LevelCatalog.Get(_selectedLevelIndex);
            LevelProgress slp = _config.Progress.Get(sel.Id);
            UiWidgets.Panel(ui, 900f, 120f, 336f, 548f, Theme, true, true);
            Label(ui, sel.CampaignIndex.ToString("00") + "  " + sel.Name, 920f, 136f, ClAccent, 0.82f);
            Label(ui, sel.Theme + "  -  " + (slp.Completions > 0 ? "Completed" : "Not completed"), 920f, 168f, ClMuted, 0.52f);
            DrawWrapped(ui, sel.Hint, 920f, 198f, 296f, ClText, 0.58f, 5);
            float ry = 252f;
            string[,] rows =
            {
                { "Par time", FormatTime(sel.ParTime) }, { "Gold time", FormatTime(sel.GoldTime) }, { "Best time", slp.BestTime >= 0f ? FormatTime(slp.BestTime) : "--:--" },
                { "Stars", slp.Stars + " / 3" }, { "Orbs", slp.BestOrbs + " / " + sel.TotalOrbs }, { "Golden", slp.BestGolden + " / " + sel.TotalGolden },
                { "Hidden keys", slp.BestKeys + " / " + sel.TotalKeys }, { "Secrets", slp.SecretsFound + " / " + sel.Secrets.Count }, { "Required sphere", sel.StartSphere.ToString() },
                { "Mechanisms", sel.Mechanisms.Count.ToString() }, { "Hazards", sel.Hazards.Count.ToString() }, { "Par time rating", "1-3 stars" }
            };
            for (int r = 0; r < rows.GetLength(0); r++)
            {
                ui.Rect(920f, ry, 296f, 21f, new Color(15, 23, 35, 230));
                Label(ui, rows[r, 0], 928f, ry + 3f, ClMuted, 0.46f);
                Label(ui, rows[r, 1], 1208f, ry + 3f, ClText, 0.46f, UiTextAlign.Right);
                ry += 24f;
            }
            Label(ui, "Stars reward time, clean runs, collectibles and secrets.", 920f, 548f, ClMuted, 0.4f);
            if (!slp.Unlocked)
            {
                DrawWrapped(ui, "This level is locked. Complete earlier levels to unlock it.", 920f, 478f, 296f, ClWarn, 0.58f, 3);
            }
            else
            {
                string playLabel = _selectedGameMode == GameMode.Campaign ? "PLAY CAMPAIGN" : _selectedGameMode == GameMode.TimeAttack ? "START TIME ATTACK" : "START PERFECT RUN";
                if (Button(ui, 920f, 570f, 296f, 38f, playLabel, true, true, 0.58f)) StartSelectedLevel(_selectedGameMode);
                Label(ui, _selectedGameMode == GameMode.PerfectRun ? "Perfect Run fails on any restart, respawn or hazard." : _selectedGameMode == GameMode.TimeAttack ? "Time Attack records your fastest clear." : "Campaign unlocks the next level and world.", 920f, 612f, ClMuted, 0.42f);
            }
            if (Button(ui, 920f, 632f, 124f, 30f, "BACK", false, true, 0.5f)) GoToScreen(SphericalScreen.Worlds);
            if (Button(ui, 1056f, 632f, 160f, 30f, "RESET PROGRESS", false, true, 0.4f))
            {
                _config.Progress = new ProgressState(); _config.Progress.EnsureDefaults(); _config.SaveProgress();
                _selectedLevelIndex = 1; ShowToast("Progress reset.", ClWarn);
            }
        }

        /// <summary>
        /// Restrictions the label using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The string</returns>
        private static string RestrictionLabel(ChallengeDef c)
        {
            switch (c.Restriction)
            {
                case ChallengeRestriction.NoJump: return "NO JUMPING";
                case ChallengeRestriction.TimeLimit: return "TIME LIMIT " + Math.Round(c.TimeLimit) + "s";
                case ChallengeRestriction.HeavyOnly: return "HEAVY BALL ONLY";
                case ChallengeRestriction.NoLostObjects: return "NO LOST OBJECTS";
                case ChallengeRestriction.ForbidMaterial: return "AVOID " + MaterialCatalog.Get(c.ForbiddenMaterial).Name.ToUpperInvariant();
                case ChallengeRestriction.NoRestart: return "NO RESTARTS OR RESPAWNS";
                case ChallengeRestriction.EnergyOnly: return "ENERGY BALL ONLY " + Math.Round(c.TimeLimit) + "s";
                default: return "SPECIAL RULE";
            }
        }

        /// <summary>
        /// Draws the challenges using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawChallenges(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_magnetic.bmp", 164);
            DrawHeader(ui, "CHALLENGE MODE", "Constrained remixes of campaign puzzles. Each trial has one strict rule and a separate completion record.");
            if (_challengeIndex < 0 || _challengeIndex >= ChallengeCatalog.All.Length) _challengeIndex = 0;
            for (int i = 0; i < ChallengeCatalog.All.Length; i++)
            {
                ChallengeDef c = ChallengeCatalog.All[i];
                SphericalLevelDef lv = LevelCatalog.Get(c.LevelIndex);
                bool unlocked = lv != null && _config.Progress.IsLevelUnlocked(lv.Id);
                bool done = _config.Progress.CompletedChallenges.Contains(c.Id);
                float x = 48f + (i % 2) * 456f, y = 88f + (i / 2) * 102f;
                bool selected = i == _challengeIndex;
                bool hover = Hover(x, y, 440f, 92f);
                UiWidgets.Panel(ui, x, y, 440f, 92f, Theme, selected || hover, false);
                Label(ui, c.Name, x + 14f, y + 8f, unlocked ? ClAccent : ClMuted, 0.66f);
                Label(ui, RestrictionLabel(c), x + 14f, y + 32f, unlocked ? ClWarn : ClMuted, 0.48f);
                DrawWrapped(ui, c.Description, x + 14f, y + 52f, 412f, unlocked ? ClText : ClMuted, 0.48f, 2);
                if (done) UiWidgets.Chip(ui, x + 332f, y + 8f, 94f, 24f, "COMPLETED", Theme, ClGood, 0.42f);
                else if (!unlocked) Label(ui, "LOCKED", x + 426f, y + 10f, ClWarn, 0.46f, UiTextAlign.Right);
                if (hover && _leftPressed) { _leftPressed = false; _challengeIndex = i; Sfx("Audio/ui_button.wav", 0.36f); }
            }
            ChallengeDef sel = ChallengeCatalog.All[_challengeIndex];
            SphericalLevelDef selLevel = LevelCatalog.Get(sel.LevelIndex);
            UiWidgets.Panel(ui, 48f, 604f, 880f, 84f, Theme, true, true);
            Label(ui, sel.Name + "  -  " + selLevel.Name + "  -  " + RestrictionLabel(sel), 66f, 614f, ClAccent, 0.62f);
            DrawWrapped(ui, sel.Description, 66f, 640f, 844f, ClText, 0.52f, 2);
            if (Button(ui, 948f, 612f, 280f, 40f, "START CHALLENGE", true, selLevel != null && _config.Progress.IsLevelUnlocked(selLevel.Id), 0.62f)) StartSelectedChallenge();
            if (Button(ui, 948f, 660f, 134f, 28f, "BACK", false, true, 0.5f)) GoToScreen(SphericalScreen.MainMenu);
            if (Button(ui, 1092f, 660f, 136f, 28f, "LEVELS", false, true, 0.5f)) OpenLevelSelect(selLevel?.Theme ?? WorldTheme.GreenValley);
        }

        /// <summary>
        /// Draws the settings using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSettings(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_menu.bmp", 150);
            DrawHeader(ui, "SETTINGS", "Tune audio, presentation and sphere control. Changes are saved automatically.");
            UiWidgets.Panel(ui, 250f, 72f, 780f, 632f, Theme, true, true);
            float x = 274f, w = 732f, y = 88f;
            bool changed = false;
            SphericalSettings s = _config.Settings;
            if (ToggleRow(ui, x, y, w, 32f, "Music enabled", s.MusicEnabled, () => s.MusicEnabled = !s.MusicEnabled)) changed = true; y += 36f;
            if (StepRow(ui, x, y, w, 32f, "Music volume", s.MusicVolume.ToString(Inv), () => s.MusicVolume = Math.Max(0, s.MusicVolume - 5), () => s.MusicVolume = Math.Min(100, s.MusicVolume + 5))) changed = true; y += 36f;
            if (ToggleRow(ui, x, y, w, 32f, "Sound effects enabled", s.SfxEnabled, () => s.SfxEnabled = !s.SfxEnabled)) changed = true; y += 36f;
            if (StepRow(ui, x, y, w, 32f, "Sound effect volume", s.SfxVolume.ToString(Inv), () => s.SfxVolume = Math.Max(0, s.SfxVolume - 5), () => s.SfxVolume = Math.Min(100, s.SfxVolume + 5))) changed = true; y += 36f;
            if (ToggleRow(ui, x, y, w, 32f, "Show in-game HUD", s.ShowHud, () => s.ShowHud = !s.ShowHud)) changed = true; y += 36f;
            if (ToggleRow(ui, x, y, w, 32f, "Show particles and ambient effects", s.ShowParticles, () => s.ShowParticles = !s.ShowParticles)) changed = true; y += 36f;
            ControlSettings c = s.Controls;
            if (StepRow(ui, x, y, w, 32f, "Acceleration scale", c.AccelerationScale.ToString("0.00", Inv), () => c.AccelerationScale = Math.Max(0.4f, c.AccelerationScale - 0.05f), () => c.AccelerationScale = Math.Min(2f, c.AccelerationScale + 0.05f))) changed = true; y += 36f;
            if (StepRow(ui, x, y, w, 32f, "Max speed scale", c.MaxSpeedScale.ToString("0.00", Inv), () => c.MaxSpeedScale = Math.Max(0.5f, c.MaxSpeedScale - 0.05f), () => c.MaxSpeedScale = Math.Min(1.8f, c.MaxSpeedScale + 0.05f))) changed = true; y += 36f;
            if (StepRow(ui, x, y, w, 32f, "Jump impulse scale", c.JumpScale.ToString("0.00", Inv), () => c.JumpScale = Math.Max(0.5f, c.JumpScale - 0.05f), () => c.JumpScale = Math.Min(1.8f, c.JumpScale + 0.05f))) changed = true; y += 36f;
            if (StepRow(ui, x, y, w, 32f, "Air control scale", c.AirControlScale.ToString("0.00", Inv), () => c.AirControlScale = Math.Max(0.2f, c.AirControlScale - 0.05f), () => c.AirControlScale = Math.Min(1.8f, c.AirControlScale + 0.05f))) changed = true; y += 36f;
            if (StepRow(ui, x, y, w, 32f, "Input sensitivity", c.Sensitivity.ToString("0.00", Inv), () => c.Sensitivity = Math.Max(0.5f, c.Sensitivity - 0.05f), () => c.Sensitivity = Math.Min(2f, c.Sensitivity + 0.05f))) changed = true; y += 36f;
            if (StepRow(ui, x, y, w, 32f, "Camera smoothing", c.CameraSmoothing.ToString("0.0", Inv), () => c.CameraSmoothing = Math.Max(2f, c.CameraSmoothing - 0.5f), () => c.CameraSmoothing = Math.Min(18f, c.CameraSmoothing + 0.5f))) changed = true; y += 36f;
            if (ToggleRow(ui, x, y, w, 32f, "Camera shake on impacts", c.ScreenShake, () => c.ScreenShake = !c.ScreenShake)) changed = true; y += 36f;
            if (ToggleRow(ui, x, y, w, 32f, "Editor grid snap (grid " + c.GridSize + "px)", c.GridSnap, () => c.GridSnap = !c.GridSnap)) changed = true;
            if (changed) { s.Sanitize(); if (_editor != null) _editor.GridSnap = s.Controls.GridSnap; if (_sandboxEditor != null) _sandboxEditor.GridSnap = s.Controls.GridSnap; _config.SaveSettings(); }
            if (Button(ui, 274f, 640f, 170f, 36f, "RESET DEFAULTS", false, true, 0.52f))
            {
                _config.Progress.Settings = new SphericalSettings(); _config.SaveSettings(); Sfx("Audio/ui_button.wav", 0.4f);
            }
            if (Button(ui, 860f, 640f, 152f, 36f, "BACK", true, true, 0.58f)) { _config.SaveSettings(); GoToScreen(_settingsReturn); }
        }

        /// <summary>
        /// Draws the controls using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawControls(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_gravity.bmp", 160);
            DrawHeader(ui, "CONTROLS & PHYSICS GUIDE", "Simple controls, deep physics. Every sphere type changes how movement feels.");
            UiWidgets.Panel(ui, 46f, 84f, 600f, 598f, Theme, false, true);
            UiWidgets.Panel(ui, 660f, 84f, 574f, 598f, Theme, false, true);
            float x = 66f, y = 98f;
            Label(ui, "KEYBOARD", x, y, ClAccentSoft, 0.62f); y += 26f;
            string[] rows =
            {
                "A / D or Left / Right  -  apply force left or right",
                "W / Up / Space  -  jump away from local gravity (hold for height)",
                "Q  -  switch between allowed spheres in levels with several",
                "E  -  interact with levers, timer switches and toggle magnet polarity",
                "R  -  restart the level",
                "Escape  -  pause and open the pause menu",
                "In magnetic-ball mode E toggles attract / repel.",
                "In Gravity Core, movement follows the wall tangent on side gravity.",
                "In the editor: WASD pans, +/- zooms, Del deletes, R rotates, F duplicates, G grid."
            };
            for (int i = 0; i < rows.Length; i++) { DrawWrapped(ui, rows[i], x, y, 556f, i < 6 ? ClText : ClMuted, 0.56f, 2); y += 44f; }
            y += 8f;
            Label(ui, "SPHERE PHYSICS", x, y, ClAccentSoft, 0.62f); y += 26f;
            DrawWrapped(ui, "The sphere accelerates with force, rolls on its tangent, bounces according to material elasticity and loses energy to rolling resistance. Ice has very low friction; adhesive bleeds speed quickly; rubber and gel return strong rebounds. Fixed-step simulation keeps behaviour stable across frame rates.", x, y, 556f, ClText, 0.54f, 6);

            float rx = 682f, ry = 98f;
            Label(ui, "SPECIAL SPHERES  (seven functional types)", rx, ry, ClAccentSoft, 0.62f); ry += 28f;
            foreach (SphereType type in SphereCatalog.AllTypes)
            {
                SphereDef d = SphereCatalog.Get(type);
                Image icon = GetImage(d.Sprite);
                if (icon != null) ui.Image(icon, rx, ry - 4f, 38f, 38f);
                Label(ui, d.Name, rx + 48f, ry, ClAccent, 0.56f);
                DrawWrapped(ui, d.Description, rx + 48f, ry + 22f, 480f, ClText, 0.46f, 2);
                ry += 66f;
            }
            if (Button(ui, 1062f, 632f, 146f, 36f, "BACK", true, true, 0.58f)) GoToScreen(_controlsReturn);
        }

        /// <summary>
        /// Draws the credits using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCredits(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_valley.bmp", 162);
            DrawHeader(ui, "CREDITS & ACHIEVEMENTS", "SPHERICAL - The Physics Puzzle Adventure, built as an original ALIS sample.");
            UiWidgets.Panel(ui, 48f, 84f, 560f, 594f, Theme, false, true);
            UiWidgets.Panel(ui, 630f, 84f, 602f, 594f, Theme, false, true);
            float x = 68f, y = 102f;
            Label(ui, "CREDITS", x, y, ClAccentSoft, 0.62f); y += 28f;
            string[] lines =
            {
                "Design & programming: ALIS Samples Team",
                "Engine & runtime: ALIS 2D ImmediateModeGame, UiBatch, UiWidgets",
                "Art direction: original procedural BMP sprites, backdrops and tiles",
                "Audio: original synthesized WAV music and sound effects",
                "Physics: custom fixed-step sphere/OBB solver, materials, gravity zones, ropes",
                "Mechanisms: plates, levers, timers, circuits, doors, lifts, pistons, fans, magnets, gears, pulleys, hydraulics",
                "Campaign: 50 hand-authored levels across Green Valley, Industrial Complex, Frozen Domain, Magnetic Lab and Gravity Core",
                "Modes: Campaign, Time Attack, Perfect Run, Challenge, Sandbox and Level Editor",
                "Thank you for playing the ALIS open game samples."
            };
            for (int i = 0; i < lines.Length; i++) { DrawWrapped(ui, lines[i], x, y, 516f, i < 2 ? ClText : ClMuted, 0.56f, 3); y += 50f; }
            Label(ui, "Campaign completion " + Math.Round(_config.Progress.CompletionPercent()) + "%   -   " + ProgressionSystem.TotalStars(_config.Progress) + "/150 stars", x, 630f, ClAccent, 0.56f);

            float rx = 650f, ry = 100f;
            Label(ui, "ACHIEVEMENTS  (" + _config.Progress.Achievements.Count + "/" + AchievementCatalog.All.Length + ")", rx, ry, ClAccentSoft, 0.62f); ry += 28f;
            for (int i = 0; i < AchievementCatalog.All.Length; i++)
            {
                AchievementDef a = AchievementCatalog.All[i];
                bool unlocked = _config.Progress.Achievements.Contains(a.Id);
                ui.Rect(rx, ry, 560f, 31f, new Color(15, 23, 35, 235));
                ui.Rect(rx, ry, 3f, 31f, unlocked ? ClGood : ClBorder);
                Label(ui, (unlocked ? "[X] " : "[ ] ") + a.Name, rx + 10f, ry + 4f, unlocked ? ClText : ClMuted, 0.52f);
                Label(ui, a.Description, rx + 554f, ry + 6f, unlocked ? ClMuted : new Color(112, 126, 144, 220), 0.44f, UiTextAlign.Right);
                ry += 34f;
            }
            if (Button(ui, 1086f, 632f, 128f, 36f, "BACK", true, true, 0.58f)) GoToScreen(SphericalScreen.MainMenu);
        }

        // ------------------------------------------------------------------
        //  Pause, completion and failure overlays
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the pause overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseOverlay(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, DesignW, DesignH, 175, new Color(0, 0, 0, 255));
            UiWidgets.Panel(ui, 360f, 118f, 560f, 490f, Theme, true, true);
            Label(ui, "PAUSED", 640f, 136f, ClAccent, 1.24f, UiTextAlign.Center);
            Label(ui, _game.LevelDef.Name + "  -  " + FormatTime(_game.LevelTime) + "  -  " + (_game.Challenge != null ? _game.Challenge.Name : Enum.GetName(typeof(GameMode), _game.Mode)), 640f, 174f, ClMuted, 0.56f, UiTextAlign.Center);
            float x = 400f, y = 208f, w = 480f;
            if (Button(ui, x, y, w, 42f, "RESUME", true, true, 0.68f)) ResumeGame(); y += 50f;
            if (Button(ui, x, y, w, 38f, "RESTART LEVEL", false, true, 0.6f)) { ResumeGame(); RestartDuringPlay(); } y += 46f;
            if (Button(ui, x, y, w, 38f, "SETTINGS", false, true, 0.6f)) OpenSettings(SphericalScreen.Game); y += 46f;
            if (Button(ui, x, y, w, 38f, "CONTROLS", false, true, 0.6f)) OpenControls(SphericalScreen.Game); y += 46f;
            if (Button(ui, x, y, w, 38f, _playtestFromEditor ? "BACK TO EDITOR" : "RETURN TO LEVEL SELECT", false, true, 0.58f)) { ResumeGame(); ExitGameToLevelSelect(); } y += 46f;
            if (Button(ui, x, y, w, 38f, "MAIN MENU", false, true, 0.6f)) { ResumeGame(); ExitGameToMainMenu(); }
            Label(ui, "Escape resumes. R restarts. Progress is saved on completed levels.", 640f, 574f, ClMuted, 0.46f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the complete overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCompleteOverlay(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, DesignW, DesignH, 178, new Color(0, 0, 0, 255));
            SphericalRunResult r = _game.LastResult;
            if (r == null) return;
            UiWidgets.Panel(ui, 310f, 84f, 660f, 552f, Theme, true, true);
            string title = _playtestFromEditor ? "CUSTOM LEVEL COMPLETE" : _game.Challenge != null ? "CHALLENGE COMPLETE" : "LEVEL COMPLETE";
            Label(ui, title, 640f, 102f, ClAccent, 1.14f, UiTextAlign.Center);
            Label(ui, _game.LevelDef.CampaignIndex.ToString("00") + "  " + _game.LevelDef.Name + "  -  " + LevelCatalog.WorldName(_game.LevelDef.Theme), 640f, 140f, ClText, 0.64f, UiTextAlign.Center);
            DrawStars(ui, r.Stars, 616f - 28f, 170f, 38f);
            Label(ui, r.NewBestTime ? "NEW PERSONAL BEST!" : "Personal best " + FormatTime(_config.Progress.Get(_game.LevelDef.Id).BestTime), 640f, 220f, r.NewBestTime ? ClGood : ClMuted, 0.56f, UiTextAlign.Center);
            float x = 356f, y = 254f, w = 568f;
            string[,] rows =
            {
                { "Time", FormatTime(r.TimeSeconds) + "   (par " + FormatTime(_game.LevelDef.ParTime) + ", gold " + FormatTime(_game.LevelDef.GoldTime) + ")" },
                { "Restarts / failures", r.Restarts + " / " + r.Failures },
                { "Energy orbs", r.Orbs + " / " + r.TotalOrbs },
                { "Hidden keys", r.Keys + " / " + r.TotalKeys },
                { "Golden spheres", r.GoldenSpheres + " / " + r.TotalGolden },
                { "Secrets found", r.SecretsFound + " / " + r.TotalSecrets },
                { "Score", r.Score.ToString(Inv) },
                { "Stars earned", r.Stars + " / 3" }
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float ry = y + i * 31f;
                ui.Rect(x, ry, w, 27f, new Color(15, 23, 35, 235));
                Label(ui, rows[i, 0], x + 10f, ry + 5f, ClMuted, 0.52f);
                Label(ui, rows[i, 1], x + w - 10f, ry + 5f, i == 7 ? ClAccent : ClText, 0.52f, UiTextAlign.Right);
            }
            if (Button(ui, 356f, 548f, 270f, 40f, "CONTINUE", true, true, 0.64f)) ContinueAfterComplete();
            if (Button(ui, 636f, 548f, 132f, 40f, "RETRY", false, true, 0.56f)) RetryCurrent();
            if (Button(ui, 778f, 548f, 146f, 40f, _playtestFromEditor ? "EDITOR" : "LEVEL SELECT", false, true, 0.5f))
            {
                if (_playtestFromEditor) { _playtestFromEditor = false; _editorPreviewDirty = true; GoToScreen(SphericalScreen.Editor); }
                else if (_currentChallenge != null) GoToScreen(SphericalScreen.Challenges);
                else OpenLevelSelect(_currentLevel?.Theme ?? _selectedWorld);
            }
            if (Button(ui, 540f, 596f, 200f, 30f, "MAIN MENU", false, true, 0.5f)) ExitGameToMainMenu();
        }

        /// <summary>
        /// Draws the failed overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawFailedOverlay(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, DesignW, DesignH, 185, new Color(0, 0, 0, 255));
            UiWidgets.Panel(ui, 350f, 160f, 580f, 406f, Theme, true, true);
            Label(ui, _game.Challenge != null ? "CHALLENGE FAILED" : "PERFECT RUN FAILED", 640f, 180f, ClBad, 1.1f, UiTextAlign.Center);
            Label(ui, _game.LevelDef.Name + "  -  " + FormatTime(_game.LevelTime), 640f, 222f, ClText, 0.64f, UiTextAlign.Center);
            DrawWrapped(ui, string.IsNullOrEmpty(_game.FailureReason) ? "The run ended before reaching the exit." : _game.FailureReason, 390f, 260f, 500f, ClWarn, 0.62f, 3);
            Label(ui, "Restarts " + _game.Restarts + "   Failures " + _game.Failures + "   Time " + FormatTime(_game.LevelTime), 640f, 334f, ClMuted, 0.52f, UiTextAlign.Center);
            if (Button(ui, 390f, 376f, 240f, 44f, "RETRY", true, true, 0.66f)) RetryCurrent();
            if (Button(ui, 650f, 376f, 240f, 44f, _game.Challenge != null ? "CHALLENGES" : "LEVEL SELECT", false, true, 0.58f))
            {
                _game.Resume();
                if (_game.Challenge != null) GoToScreen(SphericalScreen.Challenges);
                else OpenLevelSelect(_currentLevel?.Theme ?? _selectedWorld);
            }
            if (Button(ui, 516f, 442f, 248f, 38f, "MAIN MENU", false, true, 0.56f)) { _game.Resume(); ExitGameToMainMenu(); }
            Label(ui, "Enter or R retries. Escape leaves the run.", 640f, 512f, ClMuted, 0.46f, UiTextAlign.Center);
        }
    }
}
