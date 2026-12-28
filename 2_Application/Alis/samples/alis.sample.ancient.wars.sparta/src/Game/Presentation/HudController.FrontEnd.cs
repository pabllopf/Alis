//  --------------------------------------------------------------------------
//  File:HudController.FrontEnd.cs
//  Alis: Aegean Wars — main menu, players, campaign, loading, custom,
//  options, load/save, credits and multiplayer screens
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    /// The hud controller class
    /// </summary>
    public sealed partial class HudController
    {
        /// <summary>
        /// The campaign scroll
        /// </summary>
        private int _campaignScroll;

        /// <summary>Draws the active front-end screen (everything outside live gameplay).</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="frame">Per-frame state.</param>
        private void DrawFrontEnd(UiBatch ui, HudFrame frame)
        {
            switch (_game.Screen)
            {
                case GameScreen.FactionSelect:
                    DrawFactionSelect(ui, frame);
                    break;
                case GameScreen.CampaignSelect:
                    DrawCampaignSelect(ui, frame);
                    break;
                case GameScreen.Loading:
                    DrawLoadingScreen(ui, frame);
                    break;
                case GameScreen.CustomGame:
                    DrawCustomGame(ui, frame);
                    break;
                case GameScreen.Options:
                    DrawOptions(ui, frame);
                    break;
                case GameScreen.LoadGame:
                    DrawLoadGame(ui, frame);
                    break;
                case GameScreen.SaveGame:
                    DrawSaveGame(ui, frame);
                    break;
                case GameScreen.Credits:
                    DrawCredits(ui, frame);
                    break;
                case GameScreen.Multiplayer:
                    DrawMultiplayer(ui, frame);
                    break;
                case GameScreen.Wiki:
                    DrawWiki(ui, frame);
                    break;
                default:
                    DrawMainMenu(ui, frame);
                    break;
            }
        }

        /// <summary>
        /// Draws the screen backdrop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="backgroundFile">The background file</param>
        /// <param name="dim">The dim</param>
        private void DrawScreenBackdrop(UiBatch ui, HudFrame frame, string backgroundFile, bool dim = true)
        {
            var image = UiAssets.Load(backgroundFile);
            if (image != null)
            {
                ui.BackgroundImage(image, 0f, 0f, frame.ViewportWidth, frame.ViewportHeight);
            }
            else
            {
                ui.Rect(0f, 0f, frame.ViewportWidth, frame.ViewportHeight, UiTheme.InkSolid);
            }

            if (dim)
            {
                ui.Rect(0f, 0f, frame.ViewportWidth, frame.ViewportHeight, new Color(4, 6, 8, 92));
            }
        }

        /// <summary>
        /// Draws the original frame using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawOriginalFrame(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            float margin = 16f;
            ui.Rect(margin, margin, w - margin * 2f, 10f, new Color(18, 20, 23, 255));
            ui.Rect(margin, h - margin - 10f, w - margin * 2f, 10f, new Color(18, 20, 23, 255));
            ui.Rect(margin, margin, 10f, h - margin * 2f, new Color(18, 20, 23, 255));
            ui.Rect(w - margin - 10f, margin, 10f, h - margin * 2f, new Color(18, 20, 23, 255));
            ui.Rect(margin + 2f, margin + 2f, w - margin * 2f - 4f, 2f, UiTheme.Bronze);
            ui.Rect(margin + 2f, h - margin - 4f, w - margin * 2f - 4f, 2f, UiTheme.Bronze);
            ui.Rect(margin + 2f, margin + 2f, 2f, h - margin * 2f - 4f, UiTheme.Bronze);
            ui.Rect(w - margin - 4f, margin + 2f, 2f, h - margin * 2f - 4f, UiTheme.Bronze);
            for (int i = 0; i < 4; i++)
            {
                float cx = i % 2 == 0 ? margin + 8f : w - margin - 8f;
                float cy = i < 2 ? margin + 8f : h - margin - 8f;
                float sx = i % 2 == 0 ? 1f : -1f;
                float sy = i < 2 ? 1f : -1f;
                ui.Line(cx, cy, cx + 36f * sx, cy, 2f, UiTheme.GoldDim);
                ui.Line(cx, cy, cx, cy + 36f * sy, 2f, UiTheme.GoldDim);
                ui.Rect(cx + 8f * sx - (sx < 0 ? 8f : 0f), cy + 8f * sy - (sy < 0 ? 8f : 0f), 8f, 8f, UiTheme.Bronze);
            }
        }

        /// <summary>Draws a framed title plaque in the safe header band above the frieze.</summary>
        private void DrawScreenTitle(UiBatch ui, float w, string title, float scale = 1.3f)
        {
            string fitted = UiTheme.FitText(title, w - 180f, scale);
            float width = fitted.Length * 6f * scale + 38f;
            float x = (w - width) * 0.5f;
            ui.Rect(x, 3f, width, 25f, new Color(12, 10, 8, 255));
            ui.Rect(x, 3f, width, 1f, new Color(133, 105, 63, 220));
            ui.Rect(x, 27f, width, 1f, UiTheme.Bronze);
            ui.Text(fitted, w * 0.5f, 7f, UiTheme.GoldBright, scale, UiTextAlign.Center, true);
        }

        /// <summary>
        /// Menus the button using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="label">The label</param>
        /// <param name="action">The action</param>
        /// <param name="icon">The icon</param>
        /// <param name="active">The active</param>
        /// <param name="enabled">The enabled</param>
        /// <param name="tooltip">The tooltip</param>
        /// <param name="scale">The scale</param>
        /// <param name="cursorIcon">The cursor icon</param>
        /// <returns>The hovered</returns>
        private bool MenuButton(UiBatch ui, float x, float y, float w, float h, string label, Action action, string icon = null, bool active = false, bool enabled = true, string tooltip = null, float scale = 1f, string cursorIcon = null)
        {
            bool hovered = _pointerX >= x && _pointerX <= x + w && _pointerY >= y && _pointerY <= y + h;
            UiTheme.DrawButton(ui, x, y, w, h, label, hovered, active, enabled, scale, icon);
            if (enabled)
            {
                _regions.Add(new Region { X = x, Y = y, W = w, H = h, Tooltip = tooltip ?? label, CursorIcon = cursorIcon ?? icon, OnClick = action });
            }

            return hovered;
        }

        /// <summary>
        /// Menus the icon button using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="icon">The icon</param>
        /// <param name="action">The action</param>
        /// <param name="tooltip">The tooltip</param>
        /// <param name="active">The active</param>
        /// <param name="enabled">The enabled</param>
        /// <returns>The hovered</returns>
        private bool MenuIconButton(UiBatch ui, float x, float y, float w, float h, string icon, Action action, string tooltip, bool active = false, bool enabled = true)
        {
            bool hovered = _pointerX >= x && _pointerX <= x + w && _pointerY >= y && _pointerY <= y + h;
            UiTheme.DrawIconCell(ui, x, y, w, h, icon, hovered, active, enabled);
            if (enabled)
            {
                _regions.Add(new Region { X = x, Y = y, W = w, H = h, Tooltip = tooltip, CursorIcon = icon, OnClick = action });
            }

            return hovered;
        }

        /// <summary>
        /// Blocks the region using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="onClick">The on click</param>
        private void BlockRegion(float w, float h, Action onClick = null)
        {
            _regions.Add(new Region { X = 0f, Y = 0f, W = w, H = h, OnClick = onClick ?? (() => { }) });
        }

        /// <summary>
        /// Draws the text input using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="text">The text</param>
        /// <param name="focused">The focused</param>
        private void DrawTextInput(UiBatch ui, float x, float y, float w, float h, string text, bool focused = true)
        {
            ui.Rect(x, y, w, h, new Color(12, 15, 18, 255));
            ui.Rect(x, y, w, 1f, focused ? UiTheme.Gold : UiTheme.Bronze);
            ui.Rect(x, y + h - 1f, w, 1f, UiTheme.SteelDeep);
            ui.Rect(x, y, 1f, h, new Color(84, 75, 57, 220));
            ui.Rect(x + w - 1f, y, 1f, h, UiTheme.SteelDeep);
            string raw = text ?? string.Empty;
            int maxChars = Math.Max(1, (int) ((w - 16f) / 6f));
            string shown;
            if (raw.Length + (focused ? 1 : 0) <= maxChars)
            {
                shown = raw + (focused ? "_" : string.Empty);
            }
            else if (focused)
            {
                // Keep the caret visible by showing the tail of the field.
                shown = raw.Substring(raw.Length - maxChars + 1) + "_";
            }
            else
            {
                shown = maxChars > 3 ? raw.Substring(0, maxChars - 3) + "..." : raw.Substring(0, maxChars);
            }

            ui.Text(shown, x + 8f, y + (h - 13f) * 0.5f, raw.Length == 0 ? UiTheme.Muted : UiTheme.Parchment, 1f, UiTextAlign.Left, true);
        }

        /// <summary>
        /// Factions the label using the specified faction index
        /// </summary>
        /// <param name="factionIndex">The faction index</param>
        /// <returns>The string</returns>
        private static string FactionLabel(int factionIndex)
        {
            return Loc.T("faction.short." + FrontEndCatalog.FactionIdForCampaign(factionIndex));
        }

        /// <summary>
        /// Armies the color using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The color</returns>
        private static Color ArmyColor(int index)
        {
            switch (((index % 3) + 3) % 3)
            {
                case 1: return new Color(68, 126, 216, 255);
                case 2: return new Color(222, 182, 84, 255);
                default: return new Color(206, 68, 56, 255);
            }
        }

        /// <summary>
        /// Teams the label using the specified team
        /// </summary>
        /// <param name="team">The team</param>
        /// <returns>The string</returns>
        private static string TeamLabel(int team)
        {
            switch (team)
            {
                case 1: return Loc.T("custom.team1");
                case 2: return Loc.T("custom.team2");
                case 3: return Loc.T("custom.team3");
                default: return Loc.T("custom.team") + " " + team;
            }
        }

        /// <summary>
        /// Resolutions the label using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string ResolutionLabel(string value) => value ?? "1280x720";

        // ------------------------------------------------------------------
        // Main menu & players panel
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawMainMenu(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_main.bmp", false);
            if (_game.ProfilePanelVisible)
            {
                DrawProfilePanel(ui, frame);
                return;
            }

            // Keep the title plaque below the top quick-access strip so the frame line never cuts it.
            ui.Rect(0f, 0f, w, 56f, new Color(5, 7, 10, 155));
            ui.Rect(0f, 56f, w, 2f, new Color(133, 105, 63, 150));
            float titleX = 26f;
            float titleY = 74f;
            float titleW = 500f;
            float titleH = 146f;
            ui.Rect(titleX + 3f, titleY + 4f, titleW, titleH, new Color(0, 0, 0, 110));
            ui.Rect(titleX, titleY, titleW, titleH, new Color(9, 11, 15, 255));
            ui.Outline(titleX, titleY, titleW, titleH, 2f, new Color(150, 114, 60, 255));
            ui.Rect(titleX + 6f, titleY + 6f, titleW - 12f, 1f, new Color(214, 178, 108, 110));
            ui.Rect(titleX + 6f, titleY + titleH - 7f, titleW - 12f, 1f, new Color(58, 44, 28, 220));
            var emblem = UiAssets.Load("ui_emblem.bmp");
            if (emblem != null)
            {
                ui.Image(emblem, titleX + 20f, titleY + 20f, 104f, 104f);
            }

            string titleMain = UiTheme.FitText(Loc.T("menu.title_main"), 330f, 2f);
            string titleSub = UiTheme.FitText(Loc.T("menu.title_sub"), 330f, 1.7f);
            ui.Text(titleMain, 162f, titleY + 20f, UiTheme.GoldBright, 2f, UiTextAlign.Left, true);
            ui.Text(titleSub, 164f, titleY + 54f, UiTheme.Gold, 1.7f, UiTextAlign.Left, true);
            ui.Text(UiTheme.FitText(Loc.T("menu.subtitle"), 332f, 0.88f), 164f, titleY + 88f, UiTheme.Dim, 0.88f, UiTextAlign.Left, false);
            UiTheme.DrawOrnament(ui, titleX + 26f, titleY + 126f, titleW - 52f, UiTheme.GoldDim);

            // Top quick-access strip.
            MenuButton(ui, 18f, 12f, 112f, 30f, Loc.T("menu.language"), _game.ToggleLanguage, "language", false, true, Loc.T("tip.language"), 0.85f);
            MenuIconButton(ui, 136f, 12f, 32f, 30f, "guide", _game.OpenWiki, Loc.T("wiki.open_tip"));
            MenuIconButton(ui, 174f, 12f, 32f, 30f, "sound", _game.ToggleMute, Loc.T("tip.mute"), _game.Profile.Muted);
#if DEBUG
            MenuButton(ui, 212f, 12f, 108f, 30f, Loc.T("debug.panel.toggle"), _game.ToggleDebugPanel, "debug",
                _game.DebugPanelVisible, true, Loc.T("debug.panel.toggle_tip"), 0.82f);
#endif

            // Right menu panel with the active profile banner above it.
            float panelW = 352f;
            float panelX = w - panelW - 26f;
            float panelY = 64f;
            float panelH = 602f;
            MenuButton(ui, panelX, 18f, panelW, 36f, Loc.T("menu.profile_prefix", _game.Profile.ProfileName), _game.ToggleProfilePanel, "profile", _game.ProfilePanelVisible, true, Loc.T("menu.profile_prefix", _game.Profile.ProfileName), 1f);
            UiTheme.DrawPanel(ui, panelX, panelY, panelW, panelH, true);
            ui.Text(Loc.T("menu.heading"), panelX + panelW * 0.5f, panelY + 14f, UiTheme.Gold, 1.25f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, panelX + 26f, panelY + 40f, panelW - 52f, UiTheme.GoldDim);

            string[] labels =
            {
                Loc.T("menu.single_player"), Loc.T("menu.custom_game"), Loc.T("menu.multiplayer"),
                Loc.T("menu.load_game"), Loc.T("menu.options"), Loc.T("menu.players"),
                Loc.T("menu.wiki"), Loc.T("menu.credits"), Loc.T("menu.exit")
            };
            string[] icons = { "missions", "soldier", "network", "load", "options", "profile", "guide", "skill", "exit" };
            Action[] actions =
            {
                _game.OpenCampaignSelect, _game.OpenCustomGame, _game.OpenMultiplayer,
                _game.OpenLoadGame, _game.OpenOptions, _game.ToggleProfilePanel,
                _game.OpenWiki, _game.OpenCredits, _game.ExitGame
            };
            float by = panelY + 56f;
            for (int i = 0; i < labels.Length; i++)
            {
                MenuButton(ui, panelX + 18f, by + i * 52f, panelW - 36f, 44f, labels[i], actions[i], icons[i], false, true, labels[i], 1f);
            }

            ui.Text(Loc.T("menu.tagline"), 22f, h - 28f, UiTheme.Dim, 1f, UiTextAlign.Left, true);
#if DEBUG
            ui.Text(Loc.T("debug.build_banner"), 22f, h - 48f, UiTheme.GoldBright, 0.9f, UiTextAlign.Left, true);
#endif
            ui.Text(UiTheme.FitText(Loc.T("profile.switch_hint"), panelW - 24f, 0.85f), panelX + panelW * 0.5f, panelY + panelH - 28f, UiTheme.Muted, 0.85f, UiTextAlign.Center, false);
        }

        /// <summary>
        /// Draws the profile panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawProfilePanel(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            ui.Rect(0f, 0f, w, h, new Color(3, 5, 8, 225));
            BlockRegion(w, h, _game.ToggleProfilePanel);

            float pw = 820f;
            float ph = 604f;
            float x = (w - pw) * 0.5f;
            float y = (h - ph) * 0.5f;
            UiTheme.DrawPanel(ui, x, y, pw, ph, true);
            _regions.Add(new Region { X = x, Y = y, W = pw, H = ph, OnClick = () => { } });
            ui.Text(Loc.T("profile.players_title"), x + pw * 0.5f, y + 16f, UiTheme.GoldBright, 1.5f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, x + 36f, y + 44f, pw - 72f, UiTheme.GoldDim);

            // Left: profile list and new-profile input.
            float leftX = x + 22f;
            float leftW = 350f;
            ui.Text(Loc.T("profile.list"), leftX, y + 58f, UiTheme.Gold, 1f, UiTextAlign.Left, true);
            ui.Rect(leftX, y + 76f, leftW, 298f, new Color(12, 15, 18, 255));
            ui.Rect(leftX, y + 76f, leftW, 1f, UiTheme.Bronze);
            ui.Rect(leftX, y + 373f, leftW, 1f, UiTheme.SteelDeep);
            IReadOnlyList<string> profiles = ProfileStore.ListProfiles();
            for (int i = 0; i < profiles.Count && i < 8; i++)
            {
                string name = profiles[i];
                float rowY = y + 84f + i * 36f;
                bool selected = string.Equals(name, _game.SelectedProfileName, StringComparison.OrdinalIgnoreCase);
                bool active = string.Equals(name, _game.Profile.ProfileName, StringComparison.OrdinalIgnoreCase);
                if (selected)
                {
                    ui.Rect(leftX + 4f, rowY, leftW - 8f, 32f, new Color(62, 76, 90, 255));
                    ui.Rect(leftX + 4f, rowY, leftW - 8f, 2f, UiTheme.SteelLight);
                }
                else if (_pointerX >= leftX + 4f && _pointerX <= leftX + leftW - 4f && _pointerY >= rowY && _pointerY <= rowY + 32f)
                {
                    ui.Rect(leftX + 4f, rowY, leftW - 8f, 32f, new Color(42, 50, 58, 255));
                }

                ui.Text(UiTheme.FitText(name, leftW - 100f, 1.05f), leftX + 14f, rowY + 8f, active ? UiTheme.GoldBright : UiTheme.Parchment, 1.05f, UiTextAlign.Left, true);
                if (active)
                {
                    ui.Text(Loc.T("profile.active_tag"), leftX + leftW - 74f, rowY + 10f, UiTheme.Good, 0.85f, UiTextAlign.Left, true);
                }

                string captured = name;
                _regions.Add(new Region { X = leftX + 4f, Y = rowY, W = leftW - 8f, H = 32f, Tooltip = name, CursorIcon = "profile", OnClick = () => _game.SelectProfileRow(captured) });
            }

            ui.Text(Loc.T("profile.new_profile"), leftX, y + 390f, UiTheme.Gold, 1f, UiTextAlign.Left, true);
            DrawTextInput(ui, leftX, y + 410f, leftW, 34f, _game.ProfileNameInput.Text, true);
            _regions.Add(new Region { X = leftX, Y = y + 410f, W = leftW, H = 34f, Tooltip = Loc.T("profile.name_hint"), CursorIcon = "profile", OnClick = () => { } });
            MenuButton(ui, leftX, y + 452f, leftW, 32f, Loc.T("profile.create"), _game.CreateProfileFromInput, "ok", false, true, Loc.T("profile.name_hint"));
            List<string> hintLines = Wrap(Loc.T("profile.name_hint"), 46).ToList();
            for (int i = 0; i < hintLines.Count && i < 2; i++)
            {
                ui.Text(hintLines[i], leftX, y + 492f + i * 13f, UiTheme.Dim, 0.9f, UiTextAlign.Left, false);
            }

            // Right: active identity summary and campaign progress.
            float rightX = x + 396f;
            float rightW = 402f;
            UiTheme.DrawPanel(ui, rightX, y + 58f, rightW, 464f, true);
            _regions.Add(new Region { X = rightX, Y = y + 58f, W = rightW, H = 464f, OnClick = () => { } });
            var emblem = UiAssets.Load("ui_emblem.bmp");
            if (emblem != null)
            {
                ui.Image(emblem, rightX + 18f, y + 74f, 96f, 96f);
            }

            ui.Text(UiTheme.FitText(_game.Profile.ProfileName, rightW - 150f, 1.5f), rightX + 130f, y + 82f, UiTheme.GoldBright, 1.5f, UiTextAlign.Left, true);
            ui.Text(Loc.T("profile.local"), rightX + 130f, y + 110f, UiTheme.Dim, 0.95f, UiTextAlign.Left, false);
            int completed = _game.Profile.CompletedMissions != null ? _game.Profile.CompletedMissions.Count : 0;
            ui.Text(UiTheme.FitText(Loc.T("profile.progress_value", completed, MissionCatalog.Missions.Count), rightW - 150f, 0.95f), rightX + 130f, y + 130f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, false);
            ui.Text(UiTheme.FitText(Loc.T("profile.difficulty", Loc.T(FrontEndCatalog.DifficultyKey(_game.Profile.Difficulty))), rightW - 150f, 0.95f), rightX + 130f, y + 150f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, false);
            ui.Text(UiTheme.FitText(Loc.T("profile.language", Loc.T("language." + Loc.CurrentCode)), rightW - 150f, 0.95f), rightX + 130f, y + 170f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, false);
            UiTheme.DrawOrnament(ui, rightX + 18f, y + 190f, rightW - 36f, UiTheme.GoldDim);
            ui.Text(Loc.T("profile.progress"), rightX + 20f, y + 204f, UiTheme.Gold, 1f, UiTextAlign.Left, true);
            IReadOnlyList<MissionInfo> missions = MissionCatalog.Missions;
            int columns = missions.Count > 6 ? 2 : 1;
            int perColumn = (missions.Count + columns - 1) / columns;
            float missionColW = rightW * 0.5f - 34f;
            for (int i = 0; i < missions.Count; i++)
            {
                MissionInfo info = missions[i];
                bool done = _game.Profile.CompletedMissions != null && _game.Profile.CompletedMissions.Contains(info.Id);
                int bestStars = _game.BestStarsForMission(info.Id);
                int col = i / perColumn;
                int row = i % perColumn;
                float mx = rightX + 22f + col * (rightW * 0.5f);
                float my = y + 224f + row * 18f;
                string prefix = done ? "[" + MissionStars.Glyphs(bestStars) + "] " : "[  ] ";
                ui.Text(UiTheme.FitText(prefix + Loc.T(info.Name), missionColW, 0.86f), mx, my, done ? UiTheme.Good : UiTheme.Dim, 0.86f, UiTextAlign.Left, false);
            }

            // Footer actions.
            float footerY = y + ph - 50f;
            MenuButton(ui, x + 22f, footerY, 176f, 34f, Loc.T("profile.use"), () => _game.SelectProfileByName(_game.SelectedProfileName), "ok", false, true, Loc.T("profile.use"), 0.86f);
            MenuButton(ui, x + 206f, footerY, 176f, 34f, Loc.T("profile.delete"), () => _game.DeleteProfileByName(_game.SelectedProfileName), "cross", false, true, Loc.T("profile.delete"), 0.86f);
            MenuButton(ui, x + 390f, footerY, 224f, 34f, Loc.T("profile.reset"), _game.ResetProfileProgress, "upgrade", false, true, Loc.T("profile.reset"), 0.86f);
            MenuButton(ui, x + pw - 196f, footerY, 174f, 34f, Loc.T("profile.back"), _game.ToggleProfilePanel, "back", false, true, Loc.T("profile.back"), 0.86f);
            if (!string.IsNullOrEmpty(_game.FrontEndStatus))
            {
                ui.Text(UiTheme.FitText(_game.FrontEndStatus, pw - 60f, 0.92f), x + pw * 0.5f, y + ph - 76f, UiTheme.Gold, 0.92f, UiTextAlign.Center, true);
            }
        }

        // ------------------------------------------------------------------
        // Campaign faction selector (first step) and mission selector
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the faction select using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawFactionSelect(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);
            DrawScreenTitle(ui, w, Loc.T("faction.select_title"), 1.3f);

            const float bannerW = 280f;
            const float bannerH = 500f;
            const float gap = 36f;
            const float bannerY = 82f;
            int count = FrontEndCatalog.FactionSelectOrder.Length;
            float startX = (w - (count * bannerW + (count - 1) * gap)) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                int campaignIndex = FrontEndCatalog.FactionSelectOrder[i];
                CampaignInfo campaign = FrontEndCatalog.Campaigns[campaignIndex];
                float x = startX + i * (bannerW + gap);
                bool selected = campaignIndex == _game.SelectedCampaign;
                bool hovered = _pointerX >= x && _pointerX <= x + bannerW && _pointerY >= bannerY && _pointerY <= bannerY + bannerH;
                if (hovered || selected)
                {
                    ui.Rect(x - 8f, bannerY + 4f, bannerW + 16f, bannerH - 10f, hovered ? new Color(64, 78, 92, 105) : new Color(48, 58, 70, 72));
                    ui.Rect(x - 8f, bannerY + 2f, bannerW + 16f, selected ? 3f : 1f, selected ? UiTheme.GoldBright : UiTheme.Bronze);
                    ui.Rect(x - 8f, bannerY + bannerH - 8f, bannerW + 16f, 2f, selected ? UiTheme.Gold : new Color(70, 58, 40, 190));
                }

                var banner = UiAssets.Load(FrontEndCatalog.FactionBannerArt(campaignIndex));
                if (banner != null)
                {
                    ui.Image(banner, x, bannerY, bannerW, bannerH);
                }
                else
                {
                    ui.Rect(x + 50f, bannerY + 20f, bannerW - 100f, bannerH - 60f, new Color(50, 42, 30, 255));
                    ui.Rect(x + 50f, bannerY + 20f, bannerW - 100f, 2f, UiTheme.Bronze);
                }

                float centerX = x + bannerW * 0.5f;
                float plateY = bannerY + 286f;
                ui.Rect(x + 58f, plateY, bannerW - 116f, 88f, new Color(8, 10, 12, 255));
                ui.Rect(x + 58f, plateY, bannerW - 116f, 1f, new Color(222, 184, 106, 125));
                string factionName = Loc.T(FrontEndCatalog.FactionSelectNameKey(campaignIndex));
                ui.Text(UiTheme.FitText(factionName, bannerW - 128f, 1.5f), centerX, plateY + 9f, UiTheme.GoldBright, 1.5f, UiTextAlign.Center, true);
                List<string> subtitle = Wrap(Loc.T(campaign.Subtitle), 22).ToList();
                for (int line = 0; line < subtitle.Count && line < 2; line++)
                {
                    ui.Text(UiTheme.FitText(subtitle[line], bannerW - 126f, 0.88f), centerX, plateY + 44f + line * 14f, UiTheme.Parchment, 0.88f, UiTextAlign.Center, true);
                }

                _regions.Add(new Region { X = x, Y = bannerY, W = bannerW, H = bannerH, Tooltip = factionName, CursorIcon = "faction", OnClick = () => _game.ChooseFaction(campaignIndex) });
            }

            MenuButton(ui, w * 0.5f - 110f, 614f, 220f, 38f, Loc.T("faction.back"), _game.GoBackFromFrontEnd, "back", false, true);
        }

        /// <summary>
        /// Draws the campaign select using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawCampaignSelect(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);

            CampaignInfo campaign = FrontEndCatalog.Campaigns[_game.SelectedCampaign];
            List<MissionInfo> chain = FrontEndCatalog.MissionsForCampaign(_game.SelectedCampaign);
            float cx = w * 0.5f;
            DrawScreenTitle(ui, w, Loc.T(campaign.Name), 1.3f);
            MenuIconButton(ui, cx - 260f, 4f, 30f, 26f, "arrow_left", () => _game.CycleCampaign(-1), Loc.T("campaign.campaign_prev"));
            MenuIconButton(ui, cx + 230f, 4f, 30f, 26f, "arrow_right", () => _game.CycleCampaign(1), Loc.T("campaign.campaign_next"));

            // Mission list panel.
            UiTheme.DrawPanel(ui, 40f, 86f, 430f, 444f, true);
            _regions.Add(new Region { X = 40f, Y = 86f, W = 430f, H = 444f, OnClick = () => { } });
            ui.Text(Loc.T("campaign.select_mission"), 54f, 94f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, true);
            ui.Text(UiTheme.FitText(Loc.T(campaign.Subtitle), 270f, 0.85f), 456f, 94f, UiTheme.Dim, 0.85f, UiTextAlign.Right, false);
            ui.Rect(54f, 110f, 402f, 1f, new Color(70, 66, 56, 190));

            MissionInfo selectedMission = MissionCatalog.Find(_game.SelectedMissionId) ?? (chain.Count > 0 ? chain[0] : MissionCatalog.Missions[0]);
            float rowY = 118f;
            for (int i = 0; i < chain.Count; i++)
            {
                MissionInfo info = chain[i];
                bool selected = info.Id == _game.SelectedMissionId;
                bool unlocked = _game.IsMissionUnlocked(info.Id);
                int bestStars = _game.BestStarsForMission(info.Id);
                bool done = bestStars > 0 || (_game.Profile.CompletedMissions != null && _game.Profile.CompletedMissions.Contains(info.Id));
                float y = rowY + i * 38f;
                if (selected)
                {
                    ui.Rect(50f, y, 410f, 34f, new Color(62, 76, 90, 255));
                    ui.Rect(50f, y, 410f, 2f, UiTheme.SteelLight);
                    ui.Rect(50f, y + 32f, 410f, 2f, UiTheme.SteelDeep);
                }
                else if (_pointerX >= 50f && _pointerX <= 460f && _pointerY >= y && _pointerY <= y + 34f)
                {
                    ui.Rect(50f, y, 410f, 34f, new Color(42, 50, 58, 255));
                }

                string marker = !unlocked ? Loc.T("campaign.locked") : "[" + MissionStars.Glyphs(bestStars) + "]";
                ui.Text(UiTheme.FitText(marker + " " + (i + 1) + ". " + Loc.T(info.Name), 390f, 1f), 60f, y + 10f,
                    selected ? UiTheme.GoldBright : (unlocked ? UiTheme.Parchment : UiTheme.Muted), 1f, UiTextAlign.Left, selected);
                string missionId = info.Id;
                string rowTip = Loc.T(info.Name) + "\n" + Loc.T("campaign.stars_tip", bestStars, MissionStars.Max);
                _regions.Add(new Region { X = 50f, Y = y, W = 410f, H = 34f, Tooltip = rowTip, CursorIcon = "missions", OnClick = () => _game.SelectCampaignMission(missionId) });
            }

            float listEnd = rowY + chain.Count * 38f + 8f;
            ui.Rect(54f, listEnd, 402f, 1f, new Color(70, 66, 56, 190));
            int descLine = 0;
            foreach (string line in Wrap(Loc.T(selectedMission.Description), 52))
            {
                if (descLine >= 4) break;
                ui.Text(line, 58f, listEnd + 12f + descLine * 14f, UiTheme.Parchment, 1f, UiTextAlign.Left, false);
                descLine++;
            }

            CampaignRewardInfo campaignReward = CampaignRewardCatalog.ForCampaign(_game.SelectedCampaign);
            if (campaignReward != null)
            {
                float rewardY = listEnd + 72f;
                bool campaignDone = CampaignProgress.IsCampaignCompleted(_game.Profile, _game.SelectedCampaign);
                bool allPerfect = CampaignProgress.AreAllMissionsPerfect(_game.Profile);
                ui.Text(Loc.T("campaign.rewards_title"), 58f, rewardY, UiTheme.Gold, 0.95f, UiTextAlign.Left, true);
                CustomMapInfo rewardMap = FrontEndCatalog.FindMapByTemplate(campaignReward.SpecialMapId);
                string mapName = rewardMap != null ? Loc.T(rewardMap.Name) : campaignReward.SpecialMapId;
                string mapStatus = campaignDone ? Loc.T("campaign.reward_unlocked") : Loc.T("campaign.reward_locked");
                string lineMap = Loc.T("campaign.reward_map", mapName) + " [" + mapStatus + "]";
                ui.Text(UiTheme.FitText(lineMap, 394f, 0.87f), 58f, rewardY + 18f, campaignDone ? UiTheme.Good : UiTheme.Dim, 0.87f, UiTextAlign.Left, false);
                string specialName = campaignReward.SpecialUnitId;
                if (_game.Database != null && _game.Database.TryUnit(campaignReward.SpecialUnitId, out UnitDef specialDef))
                {
                    specialName = Loc.T(specialDef.Name);
                }

                string lineSpecial = Loc.T("campaign.reward_special_unit", specialName) + " [" + mapStatus + "]";
                ui.Text(UiTheme.FitText(lineSpecial, 394f, 0.87f), 58f, rewardY + 34f, campaignDone ? UiTheme.Good : UiTheme.Dim, 0.87f, UiTextAlign.Left, false);
                string uniqueName = campaignReward.UniqueUnitId;
                if (_game.Database != null && _game.Database.TryUnit(campaignReward.UniqueUnitId, out UnitDef uniqueDef))
                {
                    uniqueName = Loc.T(uniqueDef.Name);
                }

                string uniqueStatus = allPerfect ? Loc.T("campaign.reward_unlocked") : Loc.T("campaign.reward_locked");
                string lineUnique = Loc.T("campaign.reward_unique_unit", uniqueName) + " [" + uniqueStatus + "]";
                ui.Text(UiTheme.FitText(lineUnique, 394f, 0.87f), 58f, rewardY + 50f, allPerfect ? UiTheme.Good : UiTheme.Dim, 0.87f, UiTextAlign.Left, false);
                ui.Text(UiTheme.FitText(Loc.T("campaign.reward_unique_requirement"), 394f, 0.82f), 58f, rewardY + 68f, UiTheme.Muted, 0.82f, UiTextAlign.Left, false);
            }

            // Keep the hint inside the panel footer, clear of the mission description.
            float hintY = 86f + 444f - 26f;
#if DEBUG
            ui.Text(UiTheme.FitText(Loc.T("debug.build_banner"), 394f, 0.85f), 58f, hintY, UiTheme.GoldBright, 0.85f, UiTextAlign.Left, true);
#else
            ui.Text(UiTheme.FitText(Loc.T("campaign.mission_list_hint"), 394f, 0.85f), 58f, hintY, UiTheme.Muted, 0.85f, UiTextAlign.Left, false);
#endif

            // Preview illustration.
            UiTheme.DrawPanel(ui, 492f, 86f, 748f, 286f, true);
            _regions.Add(new Region { X = 492f, Y = 86f, W = 748f, H = 286f, OnClick = () => { } });
            var preview = UiAssets.Load(campaign.Art);
            if (preview != null)
            {
                ui.Image(preview, 504f, 98f, 724f, 262f);
            }
            else
            {
                ui.Rect(504f, 98f, 724f, 262f, new Color(36, 32, 25, 255));
            }

            // Story panel with scroll buttons.
            UiTheme.DrawPanel(ui, 492f, 384f, 748f, 216f, true);
            _regions.Add(new Region { X = 492f, Y = 384f, W = 748f, H = 216f, OnClick = () => { } });
            ui.Text(Loc.T("campaign.story"), 510f, 392f, UiTheme.Gold, 1f, UiTextAlign.Left, true);
            float textX = 510f;
            float textY = 416f;
            float textH = 164f;
            List<string> lines = Wrap(Loc.T(campaign.Intro), 98).ToList();
            int lineHeight = 13;
            int visibleLines = Math.Max(1, (int) (textH / lineHeight));
            int maxScroll = Math.Max(0, lines.Count - visibleLines);
            _campaignScroll = Math.Clamp(_campaignScroll, 0, maxScroll);
            for (int i = 0; i < visibleLines && _campaignScroll + i < lines.Count; i++)
            {
                ui.Text(lines[_campaignScroll + i], textX, textY + i * lineHeight, UiTheme.Parchment, 1f, UiTextAlign.Left, false);
            }

            float barX = 1206f;
            float trackY = 430f;
            float trackH = 128f;
            ui.Rect(barX - 2f, 402f, 22f, trackH + 54f, new Color(18, 20, 22, 255));
            ui.Rect(barX + 2f, trackY, 14f, trackH, new Color(50, 53, 57, 250));
            float thumbH = maxScroll == 0 ? trackH : Math.Max(22f, trackH * visibleLines / lines.Count);
            float thumbY = trackY + (maxScroll == 0 ? 0f : (trackH - thumbH) * _campaignScroll / maxScroll);
            ui.Rect(barX + 2f, thumbY, 14f, thumbH, UiTheme.SteelLight);
            MenuIconButton(ui, barX, 404f, 18f, 20f, "scroll_up", () =>
            {
                _campaignScroll = Math.Max(0, _campaignScroll - 3);
                _game.Audio?.PlayUi("ui.slider", 0.55f);
            }, Loc.T("tip.equip_prev"), false, maxScroll > 0);
            MenuIconButton(ui, barX, 566f, 18f, 20f, "scroll_down", () =>
            {
                _campaignScroll = Math.Min(maxScroll, _campaignScroll + 3);
                _game.Audio?.PlayUi("ui.slider", 0.55f);
            }, Loc.T("tip.equip_next"), false, maxScroll > 0);

            // Difficulty selector and confirm/back buttons.
            ui.Text(Loc.T("campaign.select_difficulty"), 48f, 542f, UiTheme.Parchment, 1f, UiTextAlign.Left, true);
            MenuButton(ui, 48f, 562f, 204f, 34f, Loc.T(FrontEndCatalog.DifficultyKey(_game.Profile.Difficulty)), () => _game.CycleDifficulty(1), "faction", false, true, Loc.T("options.difficulty"));
            if (!string.IsNullOrEmpty(_game.FrontEndStatus))
            {
                ui.Text(UiTheme.FitText(_game.FrontEndStatus, 250f, 0.9f), 272f, 570f, UiTheme.Gold, 0.9f, UiTextAlign.Left, true);
            }

            MenuButton(ui, 500f, 612f, 226f, 38f, Loc.T("campaign.ok"), _game.ConfirmCampaign, "ok", false, true);
            MenuButton(ui, 738f, 612f, 196f, 38f, Loc.T("campaign.back"), _game.GoBackFromFrontEnd, "back", false, true);
        }

        // ------------------------------------------------------------------
        // Narrative loading screen
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the loading screen using the specified ui. When a cinematic sequence is active it
        /// frames the live battlefield with letterboxing, dynamic subtitles and shot controls;
        /// otherwise it falls back to the legacy narrative panel.
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawLoadingScreen(UiBatch ui, HudFrame frame)
        {
            CinematicDirector cinematic = _game.Cinematic;
            if (cinematic != null && cinematic.HasSequence && cinematic.Sequence != null && cinematic.CurrentShot != null)
            {
                DrawCinematicOverlay(ui, frame, cinematic);
                return;
            }

            DrawLegacyLoadingScreen(ui, frame);
        }

        /// <summary>
        /// Draws the cinematic overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="cinematic">The cinematic</param>
        private void DrawCinematicOverlay(UiBatch ui, HudFrame frame, CinematicDirector cinematic)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            CinematicShot shot = cinematic.CurrentShot;
            if (shot == null)
            {
                return;
            }

            int campaignIndex = _game.CurrentIsSkirmish ? _game.SkirmishFactionIndex : FrontEndCatalog.CampaignIndexForMission(_game.CurrentMissionId);
            CampaignInfo campaign = FrontEndCatalog.Campaigns[((campaignIndex % 3) + 3) % 3];
            MissionInfo mission = MissionCatalog.Find(_game.CurrentMissionId);
            float elapsed = cinematic.ShotElapsed;
            float duration = MathF.Max(0.1f, shot.Duration);
            float time = cinematic.TotalElapsed;

            DrawCinematicAtmosphere(ui, w, h, shot, time);
            float fadeAlpha = CinematicFadeAlpha(elapsed, duration);
            if (fadeAlpha > 0.5f)
            {
                ui.Rect(0f, 0f, w, h, new Color(0, 0, 0, (int) fadeAlpha));
            }

            float topH = MathF.Max(54f, h * 0.085f);
            float bottomH = MathF.Max(142f, h * 0.24f);
            ui.Rect(0f, 0f, w, topH, new Color(5, 6, 8, 255));
            ui.Rect(0f, topH, w, 2f, UiTheme.Bronze);
            ui.Rect(0f, h - bottomH, w, bottomH, new Color(5, 6, 8, 255));
            ui.Rect(0f, h - bottomH - 2f, w, 2f, UiTheme.Bronze);

            string campaignTitle = Loc.T(campaign.Name).ToUpperInvariant();
            string missionTitle = _game.CurrentIsSkirmish ? Loc.T("custom.title") : Loc.T((mission ?? MissionCatalog.Missions[0]).Name);
            ui.Text(UiTheme.FitText(campaignTitle, 300f, 0.95f), 24f, 10f, UiTheme.Gold, 0.95f, UiTextAlign.Left, true);
            ui.Text(UiTheme.FitText(missionTitle, 500f, 1.15f), 24f, 28f, UiTheme.GoldBright, 1.15f, UiTextAlign.Left, true);
            string counter = Loc.T("cine.shot_counter", cinematic.ShotIndex + 1, cinematic.ShotCount);
            ui.Text(counter, w - 214f, 20f, UiTheme.Parchment, 0.9f, UiTextAlign.Right, true);

            MenuButton(ui, w - 196f, (topH - 30f) * 0.5f, 176f, 30f, Loc.T("cine.skip"), _game.SkipCinematic, "cross", false, true, Loc.T("cine.skip"), 0.85f);

            // Title card at the opening of the sequence.
            if (cinematic.ShotIndex == 0 && elapsed < 2.6f)
            {
                float alpha = Math.Clamp(1f - elapsed / 2.6f, 0f, 1f);
                int a = (int) (alpha * 235f);
                float cardW = MathF.Min(720f, w - 140f);
                float cardX = (w - cardW) * 0.5f;
                float cardY = h * 0.24f;
                ui.Rect(cardX, cardY, cardW, 84f, new Color(7, 8, 10, (int) (alpha * 190f)));
                ui.Rect(cardX, cardY, cardW, 2f, new Color(UiTheme.Gold.R, UiTheme.Gold.G, UiTheme.Gold.B, a));
                ui.Rect(cardX, cardY + 82f, cardW, 2f, new Color(UiTheme.Bronze.R, UiTheme.Bronze.G, UiTheme.Bronze.B, a));
                ui.Text(UiTheme.FitText(campaignTitle, cardW - 36f, 1.0f), w * 0.5f, cardY + 16f, new Color(UiTheme.Gold.R, UiTheme.Gold.G, UiTheme.Gold.B, a), 1.0f, UiTextAlign.Center, true);
                ui.Text(UiTheme.FitText(missionTitle, cardW - 36f, 1.5f), w * 0.5f, cardY + 38f, new Color(UiTheme.GoldBright.R, UiTheme.GoldBright.G, UiTheme.GoldBright.B, a), 1.5f, UiTextAlign.Center, true);
            }

            string bannerFile = FrontEndCatalog.FactionBannerArt(campaignIndex);
            var banner = UiAssets.Load(bannerFile);
            float subX = 96f;
            float barTop = h - bottomH;
            if (banner != null)
            {
                ui.Image(banner, 28f, barTop + 18f, 54f, 54f);
                ui.Rect(82f, barTop + 14f, 2f, bottomH - 30f, new Color(112, 92, 58, 190));
            }
            else
            {
                subX = 34f;
            }

            ui.Text(UiTheme.FitText(cinematic.CurrentSpeaker.ToUpperInvariant(), w - subX - 230f, 1.0f), subX, barTop + 12f, UiTheme.Gold, 1.0f, UiTextAlign.Left, true);
            UiTheme.DrawOrnament(ui, subX, barTop + 30f, MathF.Min(360f, w - subX - 240f), UiTheme.GoldDim);

            string text = cinematic.CurrentText;
            List<string> lines = Wrap(text, 104).ToList();
            int visibleChars = CinematicRevealCharacters(text.Length, elapsed);
            float lineY = barTop + 40f;
            int remaining = visibleChars;
            int maxLines = bottomH >= 168f ? 4 : 3;
            for (int i = 0; i < lines.Count && i < maxLines; i++)
            {
                string line = lines[i];
                if (remaining <= 0)
                {
                    break;
                }

                string shown = remaining >= line.Length ? line : line.Substring(0, remaining);
                ui.Text(shown, subX, lineY + i * 16f, UiTheme.Parchment, 1.05f, UiTextAlign.Left, false);
                remaining -= line.Length + 1;
            }

            float barX = subX;
            float barW = MathF.Max(120f, w - subX - 230f);
            float barY = h - 16f;
            ui.Rect(barX, barY, barW, 6f, new Color(24, 28, 32, 255));
            ui.Rect(barX, barY, barW * cinematic.TotalProgress, 6f, UiTheme.Gold);
            for (int i = 0; i < cinematic.ShotCount; i++)
            {
                float px = barX + barW * (i / (float) Math.Max(1, cinematic.ShotCount));
                ui.Rect(px - 1f, barY - 2f, 2f, 10f, i == cinematic.ShotIndex ? UiTheme.GoldBright : UiTheme.Bronze);
            }

            ui.Text(UiTheme.FitText(Loc.T("cine.hint"), MathF.Max(80f, w - subX - 220f), 0.85f), subX, h - 38f, UiTheme.Muted, 0.85f, UiTextAlign.Left, true);
            MenuButton(ui, w - 196f, h - 54f, 168f, 30f, Loc.T("cine.next"), _game.AdvanceCinematic, "arrow_right", false, true, Loc.T("cine.hint"), 0.85f);
        }

        /// <summary>
        /// Draws the cinematic atmosphere using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="shot">The shot</param>
        /// <param name="time">The time</param>
        private static void DrawCinematicAtmosphere(UiBatch ui, float w, float h, CinematicShot shot, float time)
        {
            string effect = shot.Effect ?? string.Empty;
            Color tint;
            switch (effect)
            {
                case "battle": tint = new Color(120, 34, 24, 24); break;
                case "storm": tint = new Color(26, 44, 70, 34); break;
                case "sea": tint = new Color(24, 64, 86, 26); break;
                case "sand": tint = new Color(122, 92, 44, 24); break;
                case "smoke": tint = new Color(60, 56, 52, 30); break;
                case "march": tint = new Color(88, 58, 34, 22); break;
                default: tint = new Color(94, 68, 38, 20); break;
            }

            ui.Rect(0f, 0f, w, h, tint);
            // Soft cinematic vignette built from layered edge bands.
            for (int i = 0; i < 4; i++)
            {
                int alpha = 74 - i * 15;
                float inset = i * 16f;
                ui.Rect(inset, 0f, 16f, h, new Color(4, 6, 9, alpha));
                ui.Rect(w - inset - 16f, 0f, 16f, h, new Color(4, 6, 9, alpha));
                ui.Rect(0f, inset, w, 16f, new Color(4, 6, 9, alpha));
                ui.Rect(0f, h - inset - 16f, w, 16f, new Color(4, 6, 9, alpha));
            }

            bool rain = effect == "storm" || effect == "sea";
            int count = rain ? 22 : 16;
            for (int i = 0; i < count; i++)
            {
                float seed = (i * 37 + 11) % 97 / 97f;
                float speed = rain ? 280f + (i % 5) * 34f : 22f + (i % 4) * 9f;
                float x = (seed * w + (rain ? -time * speed * 0.35f : time * speed)) % w;
                if (x < 0f) x += w;
                float y = (i * 53) % (int) MathF.Max(1f, h * 0.72f) + h * 0.14f;
                if (rain)
                {
                    float length = 14f + (i % 4) * 5f;
                    ui.Line(x, y, x - length * 0.45f, y + length, 1f, new Color(186, 214, 236, 70 + i % 4 * 12));
                }
                else if (effect == "battle")
                {
                    float fy = y - (time * (18f + i % 5 * 5f) + seed * 80f) % 120f;
                    ui.Rect(x, fy, 2f, 2f, new Color(255, 148, 66, 95));
                }
                else if (effect == "smoke")
                {
                    ui.Rect(x, y - 20f + (i % 3) * 14f, 5f + i % 4 * 2f, 2f, new Color(180, 176, 166, 42));
                }
                else
                {
                    ui.Rect(x, y + MathF.Sin(time * 0.7f + i) * 12f, 2f, 2f, new Color(245, 220, 156, 64));
                }
            }
        }

        /// <summary>
        /// Cinematics the fade alpha using the specified elapsed
        /// </summary>
        /// <param name="elapsed">The elapsed</param>
        /// <param name="duration">The duration</param>
        /// <returns>The int</returns>
        internal static int CinematicFadeAlpha(float elapsed, float duration)
        {
            float d = MathF.Max(0.1f, duration);
            float fadeIn = Math.Clamp(1f - elapsed / 0.45f, 0f, 1f);
            float fadeOutStart = d - 0.45f;
            float fadeOut = fadeOutStart > 0.2f ? Math.Clamp((elapsed - fadeOutStart) / 0.45f, 0f, 1f) : 0f;
            return (int) (MathF.Max(fadeIn, fadeOut) * 128f);
        }

        /// <summary>
        /// Cinematics the reveal characters using the specified total chars
        /// </summary>
        /// <param name="totalChars">The total chars</param>
        /// <param name="elapsed">The elapsed</param>
        /// <param name="charactersPerSecond">The characters per second</param>
        /// <returns>The int</returns>
        internal static int CinematicRevealCharacters(int totalChars, float elapsed, float charactersPerSecond = 62f)
        {
            if (totalChars <= 0)
            {
                return 0;
            }

            return Math.Clamp(1 + (int) (MathF.Max(0f, elapsed) * charactersPerSecond), 0, totalChars);
        }

        /// <summary>
        /// Draws the legacy loading screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawLegacyLoadingScreen(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            int campaignIndex = _game.CurrentIsSkirmish ? _game.SkirmishFactionIndex : FrontEndCatalog.CampaignIndexForMission(_game.CurrentMissionId);
            CampaignInfo campaign = FrontEndCatalog.Campaigns[campaignIndex];
            _ = campaignIndex;
            var image = UiAssets.Load(campaign.Art);
            if (image != null)
            {
                ui.BackgroundImage(image, 0f, 0f, w, h);
            }
            else
            {
                ui.Rect(0f, 0f, w, h, UiTheme.InkSolid);
            }

            ui.Rect(0f, 0f, w, 44f, new Color(6, 8, 10, 255));
            ui.Rect(0f, 44f, w, 2f, new Color(100, 82, 54, 150));
            ui.Text(UiTheme.FitText(Loc.T(campaign.Name), 420f, 0.95f), 24f, 15f, UiTheme.Gold, 0.95f, UiTextAlign.Left, true);
            ui.Text(UiTheme.FitText(Loc.T(campaign.Subtitle), 420f, 0.9f), w - 24f, 16f, UiTheme.Dim, 0.9f, UiTextAlign.Right, false);

            // Left narrative panel over the artwork.
            float panelX = 104f;
            float panelY = 102f;
            float panelW = 392f;
            float panelH = 480f;
            ui.Rect(panelX, panelY, panelW, panelH, new Color(10, 9, 8, 255));
            ui.Rect(panelX, panelY, panelW, 2f, new Color(118, 98, 66, 240));
            ui.Rect(panelX, panelY + panelH - 2f, panelW, 2f, new Color(42, 36, 28, 240));
            ui.Rect(panelX, panelY, 2f, panelH, new Color(98, 82, 56, 240));
            ui.Rect(panelX + panelW - 2f, panelY, 2f, panelH, new Color(58, 48, 34, 240));
            CampaignDialogue dialogue = _game.Dialogue;
            if (dialogue != null && dialogue.IsActive)
            {
                ui.Text(UiTheme.FitText(dialogue.CurrentSpeaker.ToUpperInvariant(), panelW - 32f, 1.05f), panelX + 16f, panelY + 16f, UiTheme.Gold, 1.05f, UiTextAlign.Left, true);
                UiTheme.DrawOrnament(ui, panelX + 16f, panelY + 38f, panelW - 32f, UiTheme.GoldDim);
                List<string> dialogueLines = Wrap(dialogue.CurrentText, 50).ToList();
                for (int i = 0; i < dialogueLines.Count && i < 17; i++)
                {
                    ui.Text(dialogueLines[i], panelX + 16f, panelY + 48f + i * 14f, UiTheme.Parchment, 1f, UiTextAlign.Left, false);
                }

                IReadOnlyList<string> options = dialogue.CurrentOptions;
                float optionH = 32f;
                float optionY = panelY + panelH - 16f - options.Count * (optionH + 6f);
                for (int i = 0; i < options.Count; i++)
                {
                    int optionIndex = i;
                    MenuButton(ui, panelX + 16f, optionY + i * (optionH + 6f), panelW - 32f, optionH,
                        options[i], () => _game.SelectDialogueOption(optionIndex), i == 0 ? "ok" : "arrow_right", i == 0, true);
                }
            }
            else
            {
                ui.Text(Loc.T("campaign.story").ToUpperInvariant(), panelX + 16f, panelY + 16f, UiTheme.Gold, 1.05f, UiTextAlign.Left, true);
                UiTheme.DrawOrnament(ui, panelX + 16f, panelY + 38f, panelW - 32f, UiTheme.GoldDim);
                List<string> introLines = Wrap(Loc.T(campaign.Intro), 52).ToList();
                for (int i = 0; i < introLines.Count && i < 29; i++)
                {
                    ui.Text(introLines[i], panelX + 16f, panelY + 48f + i * 14f, UiTheme.Parchment, 1f, UiTextAlign.Left, false);
                }
            }

            // Bottom title strip and progress.
            ui.Rect(0f, h - 132f, w, 132f, new Color(5, 6, 8, 255));
            ui.Rect(0f, h - 132f, w, 2f, UiTheme.Bronze);
            var emblem = UiAssets.Load("ui_emblem.bmp");
            if (emblem != null)
            {
                ui.Image(emblem, w * 0.5f - 206f, h - 112f, 54f, 54f);
            }

            MissionInfo mission = MissionCatalog.Find(_game.CurrentMissionId);
            string loadingTitle = _game.CurrentIsSkirmish ? Loc.T("custom.title") : Loc.T((mission ?? MissionCatalog.Missions[0]).Name);
            ui.Text(UiTheme.FitText(loadingTitle, 420f, 1.3f), w * 0.5f - 140f, h - 106f, UiTheme.GoldBright, 1.3f, UiTextAlign.Left, true);
            ui.Text(Loc.T("loading.loading"), w * 0.5f - 140f, h - 78f, UiTheme.Dim, 1f, UiTextAlign.Left, false);
            float progress = _game.LoadingDuration > 0f ? Math.Clamp(_game.LoadingTimer / _game.LoadingDuration, 0f, 1f) : 1f;
            UiTheme.DrawBar(ui, w * 0.5f - 140f, h - 54f, 420f, 10f, progress, UiTheme.Gold);
            ui.Text(Loc.T("loading.skip_tip"), w * 0.5f - 140f, h - 32f, UiTheme.Muted, 0.9f, UiTextAlign.Left, true);
        }

        // ------------------------------------------------------------------
        // Custom battle setup
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the custom game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawCustomGame(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);
            DrawScreenTitle(ui, w, Loc.T("custom.title"), 1.3f);

            // Map list: nine regular maps, three special reward maps and the Debug-only testing grounds.
            ui.Text(Loc.T("custom.select_map"), 48f, 62f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, true);
            UiTheme.DrawPanel(ui, 40f, 82f, 370f, 246f, true);
            _regions.Add(new Region { X = 40f, Y = 82f, W = 370f, H = 246f, OnClick = () => { } });
            float mapRowStep = FrontEndCatalog.MapCount > 12 ? 18f : 19f;
            for (int i = 0; i < FrontEndCatalog.MapCount; i++)
            {
                CustomMapInfo map = FrontEndCatalog.MapAt(i);
                bool mapUnlocked = _game.IsMapUnlocked(i);
                float rowY = 86f + i * mapRowStep;
                bool selected = i == _game.SelectedMap;
                if (selected)
                {
                    ui.Rect(48f, rowY, 354f, mapRowStep - 1f, new Color(62, 76, 90, 255));
                    ui.Rect(48f, rowY, 354f, 2f, UiTheme.SteelLight);
                }
                else if (_pointerX >= 48f && _pointerX <= 402f && _pointerY >= rowY && _pointerY <= rowY + mapRowStep - 1f)
                {
                    ui.Rect(48f, rowY, 354f, mapRowStep - 1f, new Color(42, 50, 58, 255));
                }

                string text = Loc.T("custom.map_row", i + 1, Loc.T(map.Name), map.Players);
                if (map.IsDebugOnly)
                {
                    text += " [" + Loc.T("custom.debug_tag") + "]";
                }

                if (map.IsSpecial)
                {
                    text += " [" + Loc.T(mapUnlocked ? "custom.special_tag" : "custom.special_locked") + "]";
                }

                Color rowColor = selected ? UiTheme.GoldBright : (map.IsDebugOnly ? UiTheme.Good : (map.IsSpecial ? (mapUnlocked ? UiTheme.Gold : UiTheme.Muted) : UiTheme.Parchment));
                ui.Text(UiTheme.FitText(text, 336f, 0.82f), 58f, rowY + 3f, rowColor, 0.82f, UiTextAlign.Left, true);
                int index = i;
                _regions.Add(new Region { X = 48f, Y = rowY, W = 354f, H = mapRowStep - 1f, Tooltip = Loc.T(map.Name), CursorIcon = "map", OnClick = () => _game.SelectCustomMap(index) });
            }

            CustomMapInfo selectedMap = FrontEndCatalog.MapAt(_game.SelectedMap);

            // Player configuration table (human plus up to seven map seats).
            UiTheme.DrawPanel(ui, 40f, 336f, 370f, 268f, true);
            _regions.Add(new Region { X = 40f, Y = 336f, W = 370f, H = 268f, OnClick = () => { } });
            float tableX = 50f;
            float colPlayer = tableX;
            float colRace = tableX + 96f;
            float colColour = tableX + 188f;
            float colTeam = tableX + 234f;
            ui.Text(Loc.T("custom.player"), colPlayer, 346f, UiTheme.Gold, 0.82f, UiTextAlign.Left, true);
            ui.Text(Loc.T("custom.race"), colRace, 346f, UiTheme.Gold, 0.82f, UiTextAlign.Left, true);
            ui.Text(Loc.T("custom.colour"), colColour, 346f, UiTheme.Gold, 0.82f, UiTextAlign.Left, true);
            ui.Text(Loc.T("custom.team"), colTeam, 346f, UiTheme.Gold, 0.82f, UiTextAlign.Left, true);
            ui.Rect(48f, 359f, 354f, 1f, UiTheme.GoldDim);

            CampaignInfo faction = FrontEndCatalog.Campaigns[_game.CustomFactionIndex];
            float humanY = 366f;
            ui.Rect(colPlayer, humanY, 92f, 22f, new Color(24, 28, 32, 255));
            ui.Rect(colPlayer, humanY, 92f, 1f, UiTheme.Bronze);
            ui.Text(UiTheme.FitText(_game.Profile.ProfileName, 80f, 0.76f), colPlayer + 6f, humanY + 6f, UiTheme.Parchment, 0.76f, UiTextAlign.Left, true);
            MenuButton(ui, colRace, humanY, 88f, 22f, FactionLabel(_game.CustomFactionIndex), () => _game.CycleCustomFaction(1), null, false, true, Loc.T(faction.Name), 0.76f);
            DrawColorCell(ui, colColour, humanY, 42f, 22f, _game.CustomColorIndex, _game.CycleCustomColor);
            MenuButton(ui, colTeam, humanY, 98f, 22f, TeamLabel(_game.CustomTeam), _game.CycleCustomTeam, null, false, true, Loc.T("custom.team"), 0.76f, "team");

            int maxOpponentRows = System.Math.Min(SkirmishBuilder.MaxPlayers - 1, selectedMap.Players - 1);
            for (int i = 0; i < maxOpponentRows; i++)
            {
                float rowY = 394f + i * 23f;
                if (i < _game.CustomOpponentCount)
                {
                    int index = i;
                    ui.Rect(colPlayer, rowY, 92f, 22f, new Color(20, 24, 28, 255));
                    ui.Text(Loc.T("custom.ai_row", i + 1), colPlayer + 6f, rowY + 6f, UiTheme.Dim, 0.76f, UiTextAlign.Left, false);
                    MenuButton(ui, colRace, rowY, 88f, 22f, FactionLabel(_game.CustomOpponentFaction(i)), () => _game.CycleCustomOpponentFaction(index, 1), null, false, true, Loc.T("custom.race") + " " + Loc.T("custom.ai_row", index + 1), 0.74f, "faction");
                    DrawColorCell(ui, colColour, rowY, 42f, 22f, _game.CustomOpponentColour(i), () => _game.CycleCustomOpponentColour(index, 1));
                    MenuButton(ui, colTeam, rowY, 98f, 22f, TeamLabel(_game.CustomOpponentTeam(i)), () => _game.CycleCustomOpponentTeam(index, 1), null, false, true, Loc.T("custom.team"), 0.74f, "team");
                }
                else
                {
                    bool includedOpen = i < _game.CustomOpponentCount + _game.CustomOpenSlots;
                    ui.Rect(colPlayer, rowY, 332f, 22f, new Color(14, 17, 20, includedOpen ? 185 : 110));
                    if (includedOpen)
                    {
                        ui.Rect(colPlayer, rowY, 2f, 22f, UiTheme.Bronze);
                    }

                    ui.Text(Loc.T("custom.open_row", i + 1), colPlayer + 6f, rowY + 6f, includedOpen ? UiTheme.Dim : UiTheme.Muted, 0.76f, UiTextAlign.Left, false);
                }
            }

            float footerY = 557f;
            MenuIconButton(ui, 48f, footerY, 24f, 24f, "arrow_left", () => _game.CycleCustomOpponents(-1), Loc.T("custom.opponents"));
            ui.Text(UiTheme.FitText(Loc.T("custom.opponents_value", _game.CustomOpponentCount), 116f, 0.72f), 76f, footerY + 7f, UiTheme.Parchment, 0.72f, UiTextAlign.Left, false);
            MenuIconButton(ui, 196f, footerY, 24f, 24f, "arrow_right", () => _game.CycleCustomOpponents(1), Loc.T("custom.opponents"));
            MenuIconButton(ui, 230f, footerY, 24f, 24f, "arrow_left", () => _game.CycleCustomOpenSlots(-1), Loc.T("custom.open_slots"));
            ui.Text(UiTheme.FitText(Loc.T("custom.open_slots_value", _game.CustomOpenSlots), 118f, 0.72f), 258f, footerY + 7f, UiTheme.Parchment, 0.72f, UiTextAlign.Left, false);
            MenuIconButton(ui, 380f, footerY, 24f, 24f, "arrow_right", () => _game.CycleCustomOpenSlots(1), Loc.T("custom.open_slots"));
            ui.Text(UiTheme.FitText(Loc.T("custom.table_hint"), 354f, 0.7f), 50f, 585f, UiTheme.Muted, 0.7f, UiTextAlign.Left, false);

            // Preview + description panel.
            UiTheme.DrawPanel(ui, 424f, 82f, 816f, 522f, true);
            _regions.Add(new Region { X = 424f, Y = 82f, W = 816f, H = 522f, OnClick = () => { } });
            string mapTitle = Loc.T(selectedMap.Name) + (selectedMap.IsDebugOnly ? " [" + Loc.T("custom.debug_tag") + "]" : string.Empty) + (selectedMap.IsSpecial ? " [" + Loc.T("custom.special_tag") + "]" : string.Empty);
            ui.Text(UiTheme.FitText(mapTitle, 760f, 1.22f), 446f, 98f, UiTheme.GoldBright, 1.22f, UiTextAlign.Left, true);
            SkirmishPreview selectedPreview = GetCustomPreview(selectedMap);
            string meta = Loc.T("custom.map_players", selectedMap.Players) + "  |  " + Loc.T("custom.suggested_faction", FactionLabel(selectedMap.SuggestedFaction));
            if (selectedPreview != null)
            {
                meta += "  |  " + Loc.T("custom.map_size", selectedPreview.Width, selectedPreview.Height);
            }

            ui.Text(UiTheme.FitText(meta, 760f, 0.88f), 446f, 124f, UiTheme.Dim, 0.88f, UiTextAlign.Left, false);

            float frameX = 446f;
            float frameY = 148f;
            float frameW = 556f;
            float frameH = 274f;
            DrawCustomMapPreview(ui, selectedMap, frameX, frameY, frameW, frameH);
            DrawCustomPreviewLegend(ui, selectedPreview, 1014f, frameY, 210f, frameH);

            float infoY = 432f;
            int descriptionChars = Math.Clamp((int) (766f / (6f * 0.92f)), 24, 140);
            List<string> desc = Wrap(Loc.T(selectedMap.Description), descriptionChars).ToList();
            for (int i = 0; i < desc.Count && i < 3; i++)
            {
                ui.Text(UiTheme.FitText(desc[i], 766f, 0.92f), 446f, infoY, UiTheme.Parchment, 0.92f, UiTextAlign.Left, false);
                infoY += 14f;
            }

            if (selectedMap.IsSpecial)
            {
                int rewardCampaign = System.Math.Clamp(selectedMap.UnlockCampaign, 0, FrontEndCatalog.Campaigns.Length - 1);
                string specialNote = Loc.T("custom.map_special_note", Loc.T(FrontEndCatalog.Campaigns[rewardCampaign].Name));
                ui.Text(UiTheme.FitText(specialNote, 760f, 0.84f), 446f, infoY, UiTheme.Gold, 0.84f, UiTextAlign.Left, false);
                infoY += 16f;
            }
            else if (selectedMap.IsDebugOnly)
            {
                string debugNote = Loc.T("custom.map_debug_note");
                ui.Text(UiTheme.FitText(debugNote, 760f, 0.84f), 446f, infoY, UiTheme.Good, 0.84f, UiTextAlign.Left, false);
                infoY += 16f;
            }

            float diffY = MathF.Max(infoY + 4f, 480f);
            ui.Text(Loc.T("custom.difficulty"), 446f, diffY + 8f, UiTheme.Gold, 0.86f, UiTextAlign.Left, true);
            MenuButton(ui, 590f, diffY, 190f, 26f, Loc.T(FrontEndCatalog.DifficultyKey(_game.Profile.Difficulty)),
                () => _game.CycleDifficulty(1), "faction", false, true, Loc.T("options.difficulty"), 0.82f);
            ui.Rect(446f, diffY + 34f, 766f, 1f, new Color(76, 68, 54, 190));

            float summaryY = diffY + 42f;
            string summary = Loc.T("custom.player") + ": " + _game.Profile.ProfileName + "  |  " + Loc.T("custom.race") + ": " + FactionLabel(_game.CustomFactionIndex) +
                             "  |  " + Loc.T("custom.team") + ": " + TeamLabel(_game.CustomTeam) + "  |  " + Loc.T("custom.opponents_value", _game.CustomOpponentCount) + "  |  " + Loc.T("custom.open_slots_value", _game.CustomOpenSlots);
            int summaryChars = Math.Clamp((int) (766f / (6f * 0.86f)), 32, 160);
            int summaryLine = 0;
            foreach (string wrapped in Wrap(summary, summaryChars))
            {
                if (summaryLine >= 2) break;
                ui.Text(UiTheme.FitText(wrapped, 766f, 0.86f), 446f, summaryY + summaryLine * 14f, UiTheme.Dim, 0.86f, UiTextAlign.Left, false);
                summaryLine++;
            }

            float rosterY = summaryY + Math.Max(1, summaryLine) * 14f + 4f;
            int rosterChars = Math.Clamp((int) (766f / (6f * 0.78f)), 32, 180);
            List<string> roster = Wrap(Loc.T("custom.note"), rosterChars).ToList();
            int rosterDrawn = 0;
            for (int i = 0; i < roster.Count && i < 2; i++)
            {
                ui.Text(UiTheme.FitText(roster[i], 766f, 0.78f), 446f, rosterY + i * 13f, UiTheme.Muted, 0.78f, UiTextAlign.Left, false);
                rosterDrawn++;
            }

            if (!string.IsNullOrEmpty(_game.FrontEndStatus))
            {
                float statusY = MathF.Min(rosterY + rosterDrawn * 13f + 2f, 590f);
                ui.Text(UiTheme.FitText(_game.FrontEndStatus, 766f, 0.9f), 446f, statusY, UiTheme.Gold, 0.9f, UiTextAlign.Left, true);
            }

            MenuButton(ui, 474f, 614f, 206f, 36f, Loc.T("custom.start"), _game.ConfirmCustomGame, "ok", false, true);
            MenuButton(ui, 692f, 614f, 190f, 36f, Loc.T("custom.back"), _game.GoBackFromFrontEnd, "back", false, true);
        }

        /// <summary>
        /// Draws the color cell using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="colourIndex">The colour index</param>
        /// <param name="onClick">The on click</param>
        private void DrawColorCell(UiBatch ui, float x, float y, float w, float h, int colourIndex, Action onClick)
        {
            Color color = ArmyColor(colourIndex);
            bool hovered = _pointerX >= x && _pointerX <= x + w && _pointerY >= y && _pointerY <= y + h;
            ui.Rect(x, y, w, h, hovered ? new Color(74, 84, 96, 255) : new Color(30, 34, 39, 255));
            ui.Rect(x, y, w, 1f, hovered ? UiTheme.GoldBright : UiTheme.Bronze);
            ui.Rect(x + 5f, y + 6f, w - 10f, h - 12f, color);
            ui.Rect(x + 5f, y + 6f, w - 10f, 1f, UiTheme.Parchment);
            _regions.Add(new Region { X = x, Y = y, W = w, H = h, Tooltip = Loc.T("custom.colour"), CursorIcon = "color", OnClick = onClick });
        }

        // ------------------------------------------------------------------
        // Options
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the options using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawOptions(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);
            DrawScreenTitle(ui, w, Loc.T("options.title"), 1.3f);
            ui.Text(UiTheme.FitText(Loc.T("menu.profile_prefix", _game.Profile.ProfileName), 320f, 0.82f), w - 44f, 10f, UiTheme.Dim, 0.82f, UiTextAlign.Right, false);

            string[] tabs = { Loc.T("options.video"), Loc.T("options.audio"), Loc.T("options.game"), Loc.T("options.network"), Loc.T("options.controls"), Loc.T("options.effects") };
            string[] tabIcons = { "options", "audio", "soldier", "network", "keys", "speed" };
            int[] tabOrder = _game.OptionsOpenedFromGame ? new[] { 0, 1, 2, 4, 5 } : new[] { 0, 1, 2, 3, 4, 5 };
            float tabWidth = tabOrder.Length >= 6 ? 180f : 224f;
            float tabStep = tabOrder.Length >= 6 ? 188f : 230f;
            for (int i = 0; i < tabOrder.Length; i++)
            {
                int tab = tabOrder[i];
                MenuButton(ui, 68f + i * tabStep, 62f, tabWidth, 34f, tabs[tab], () => _game.SetOptionsTab(tab), tabIcons[tab], _game.OptionsTab == tab, true, tabs[tab], 0.95f);
            }

            UiTheme.DrawPanel(ui, 56f, 104f, 1168f, 466f, true);
            _regions.Add(new Region { X = 56f, Y = 104f, W = 1168f, H = 466f, OnClick = () => { } });
            switch (_game.OptionsTab)
            {
                case 0:
                    DrawVideoTab(ui);
                    break;
                case 1:
                    DrawAudioTab(ui);
                    break;
                case 2:
                    DrawGameTab(ui);
                    break;
                case 3:
                    if (_game.OptionsOpenedFromGame)
                    {
                        DrawVideoTab(ui);
                    }
                    else
                    {
                        DrawNetworkTab(ui);
                    }

                    break;
                case 4:
                    DrawControlsTab(ui);
                    break;
                default:
                    DrawEffectsTab(ui);
                    break;
            }

            string footer = !string.IsNullOrEmpty(_game.FrontEndStatus) ? _game.FrontEndStatus : Loc.T("options.auto_saved_hint");
            ui.Text(UiTheme.FitText(footer, 880f, 0.86f), 68f, 577f, string.IsNullOrEmpty(_game.FrontEndStatus) ? UiTheme.Muted : UiTheme.Gold, 0.86f, UiTextAlign.Left, true);
            ui.Text(Loc.T("options.footer_esc"), 1212f, 577f, UiTheme.Muted, 0.85f, UiTextAlign.Right, false);

            MenuButton(ui, 72f, 600f, 238f, 38f, Loc.T("options.reset"), _game.ResetOptions, "upgrade", false, true, Loc.T("options.reset"));
            MenuButton(ui, 970f, 600f, 238f, 38f, Loc.T("options.back"), _game.GoBackFromFrontEnd, "back", false, true);
        }

        /// <summary>
        /// Draws the option card using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="title">The title</param>
        /// <param name="icon">The icon</param>
        private void DrawOptionCard(UiBatch ui, float x, float y, float w, float h, string title, string icon)
        {
            ui.Rect(x + 3f, y + 4f, w, h, new Color(0, 0, 0, 80));
            ui.Rect(x, y, w, h, new Color(15, 18, 22, 255));
            ui.Rect(x, y, w, 2f, UiTheme.Bronze);
            ui.Rect(x, y + h - 2f, w, 2f, UiTheme.SteelDeep);
            ui.Rect(x, y, 2f, h, new Color(92, 78, 54, 255));
            ui.Rect(x + w - 2f, y, 2f, h, new Color(30, 36, 42, 255));
            ui.Rect(x + 4f, y + 4f, w - 8f, 1f, new Color(120, 102, 68, 110));
            var iconImage = UiAssets.Icon(icon);
            float textX = x + 16f;
            if (iconImage != null)
            {
                ui.Image(iconImage, x + 12f, y + 8f, 18f, 18f);
                textX = x + 36f;
            }

            ui.Text(UiTheme.FitText(title, x + w - textX - 12f, 0.98f), textX, y + 10f, UiTheme.Gold, 0.98f, UiTextAlign.Left, true);
            ui.Rect(x + 14f, y + 32f, w - 28f, 1f, new Color(84, 72, 54, 180));
        }

        /// <summary>
        /// Draws the option note using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="text">The text</param>
        /// <param name="maxLines">The max lines</param>
        private void DrawOptionNote(UiBatch ui, float x, float y, float width, string text, int maxLines = 3)
        {
            int line = 0;
            int chars = Math.Max(24, (int) (width / (6f * 0.86f)));
            foreach (string wrapped in Wrap(text, chars).ToList())
            {
                if (line >= maxLines)
                {
                    break;
                }

                ui.Text(UiTheme.FitText(wrapped, width, 0.86f), x, y + line * 14f, UiTheme.Muted, 0.86f, UiTextAlign.Left, false);
                line++;
            }
        }

        /// <summary>
        /// Draws the display info using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        private void DrawDisplayInfo(UiBatch ui, float x, float y, float width)
        {
            ui.Rect(x, y, width, 52f, new Color(10, 13, 16, 255));
            ui.Rect(x, y, width, 1f, new Color(88, 74, 52, 200));
            ui.Rect(x, y + 51f, width, 1f, UiTheme.SteelDeep);
            var gm = _game.Context != null ? _game.Context.GraphicManager : null;
            int windowW = gm != null ? gm.WindowWidth : _game.WindowLogicalWidth;
            int windowH = gm != null ? gm.WindowHeight : _game.WindowLogicalHeight;
            int fbW = gm != null ? gm.FramebufferWidth : windowW;
            int fbH = gm != null ? gm.FramebufferHeight : windowH;
            ui.Text(UiTheme.FitText(Loc.T("options.display_info", windowW, windowH, fbW, fbH, _game.RenderScale), width - 24f, 0.82f), x + 12f, y + 7f, UiTheme.Parchment, 0.82f, UiTextAlign.Left, false);
            int line = 0;
            foreach (string wrapped in Wrap(Loc.T("options.resolution_hint"), Math.Max(24, (int) ((width - 24f) / 4.5f))))
            {
                if (line >= 2) break;
                ui.Text(UiTheme.FitText(wrapped, width - 24f, 0.75f), x + 12f, y + 21f + line * 12f, UiTheme.Muted, 0.75f, UiTextAlign.Left, false);
                line++;
            }
        }

        /// <summary>
        /// Draws the video tab using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawVideoTab(UiBatch ui)
        {
            DrawOptionCard(ui, 72f, 116f, 556f, 442f, Loc.T("options.section.display"), "options");
            float x = 94f;
            float width = 512f;
            float y = 160f;
            DrawCycleRow(ui, x, y, width, Loc.T("options.quality"), QualityLabel(_game.Profile.Quality), _game.CycleQuality, Loc.T("options.quality"));
            y += 40f;
            if (!_game.OptionsOpenedFromGame)
            {
                DrawCycleRow(ui, x, y, width, Loc.T("options.resolution"), ResolutionLabel(_game.Profile.Resolution), _game.CycleResolution, Loc.T("options.resolution"));
                y += 40f;
                DrawCycleRow(ui, x, y, width, Loc.T("options.display_mode"), Loc.T(_game.Profile.Windowed ? "options.display_windowed" : "options.display_fullscreen"), _game.ToggleWindowMode, Loc.T("options.display_mode"));
                y += 40f;
            }

            DrawCycleRow(ui, x, y, width, Loc.T("options.fps_limit"), _game.Profile.FpsLimit + " FPS", () => _game.CycleFpsLimit(1), Loc.T("options.fps_limit"));
            y += 40f;
            DrawCycleRow(ui, x, y, width, Loc.T("options.shadows"), QualityLabel(_game.Profile.ShadowsQuality), _game.CycleShadowsQuality, Loc.T("options.shadows"));
            y += 40f;
            DrawCycleRow(ui, x, y, width, Loc.T("options.terrain_textures"), QualityLabel(_game.Profile.TerrainTextureQuality), _game.CycleTerrainTextureQuality, Loc.T("options.terrain_textures"));
            y += 40f;
            DrawCycleRow(ui, x, y, width, Loc.T("options.object_textures"), QualityLabel(_game.Profile.ObjectTextureQuality), _game.CycleObjectTextureQuality, Loc.T("options.object_textures"));
            y += 40f;
            DrawCycleRow(ui, x, y, width, Loc.T("options.actor_textures"), QualityLabel(_game.Profile.ActorTextureQuality), _game.CycleActorTextureQuality, Loc.T("options.actor_textures"));
            if (_game.OptionsOpenedFromGame)
            {
                DrawOptionNote(ui, x, 410f, width, Loc.T("options.in_game_window_note"), 3);
            }
            else
            {
                DrawDisplayInfo(ui, x, 484f, width);
            }

            DrawOptionCard(ui, 646f, 116f, 562f, 442f, Loc.T("options.section.visuals"), "speed");
            x = 668f;
            width = 518f;
            y = 160f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.brightness"), _game.Profile.Brightness.ToString("0.00"), () => _game.AdjustBrightness(-0.05f), () => _game.AdjustBrightness(0.05f), (_game.Profile.Brightness - 0.6f) / 0.8f);
            y += 38f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.contrast"), _game.Profile.Contrast.ToString("0.00"), () => _game.AdjustContrast(-0.05f), () => _game.AdjustContrast(0.05f), (_game.Profile.Contrast - 0.7f) / 0.6f);
            y += 38f;
            DrawToggleRow(ui, x, y, width, Loc.T("options.reflections"), _game.Profile.WaterReflections, _game.ToggleWaterReflections);
            y += 38f;
            DrawToggleRow(ui, x, y, width, Loc.T("options.refraction"), _game.Profile.WaterRefraction, _game.ToggleWaterRefraction);
            y += 38f;
            DrawToggleRow(ui, x, y, width, Loc.T("options.lights"), _game.Profile.DynamicLights, _game.ToggleDynamicLights);
            y += 38f;
            DrawToggleRow(ui, x, y, width, Loc.T("options.footprints"), _game.Profile.Footprints, _game.ToggleFootprints);
            y += 38f;
            DrawToggleRow(ui, x, y, width, Loc.T("options.particles"), _game.Profile.ParticlesEnabled, _game.ToggleParticlesEnabled);
            DrawOptionNote(ui, x, 462f, width, Loc.T("options.video_note"), 4);
        }

        /// <summary>
        /// Draws the effects tab using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEffectsTab(UiBatch ui)
        {
            PlayerProfile profile = _game.Profile;
            DrawOptionCard(ui, 72f, 116f, 556f, 442f, Loc.T("options.section.particles"), "speed");
            float x = 94f;
            float width = 512f;
            float y = 150f;
            DrawToggleRow(ui, x, y, width, Loc.T("options.particles"), profile.ParticlesEnabled, _game.ToggleParticlesEnabled);
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.particle_density"),
                profile.ParticleDensity.ToString("0.00") + "x", () => _game.AdjustParticleDensity(-0.05f),
                () => _game.AdjustParticleDensity(0.05f),
                GraphicsOptions.SliderFraction(profile.ParticleDensity, GraphicsOptions.ParticleDensityMin, GraphicsOptions.ParticleDensityMax));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.particle_size"),
                profile.ParticleSize.ToString("0.00") + "x", () => _game.AdjustParticleSize(-0.05f),
                () => _game.AdjustParticleSize(0.05f),
                GraphicsOptions.SliderFraction(profile.ParticleSize, GraphicsOptions.ParticleSizeMin, GraphicsOptions.ParticleSizeMax));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.particle_lifetime"),
                profile.ParticleLifetime.ToString("0.00") + "x", () => _game.AdjustParticleLifetime(-0.05f),
                () => _game.AdjustParticleLifetime(0.05f),
                GraphicsOptions.SliderFraction(profile.ParticleLifetime, GraphicsOptions.ParticleLifetimeMin, GraphicsOptions.ParticleLifetimeMax));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.particle_speed"),
                profile.ParticleSpeed.ToString("0.00") + "x", () => _game.AdjustParticleSpeed(-0.05f),
                () => _game.AdjustParticleSpeed(0.05f),
                GraphicsOptions.SliderFraction(profile.ParticleSpeed, GraphicsOptions.ParticleSpeedMin, GraphicsOptions.ParticleSpeedMax));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.particle_opacity"),
                profile.ParticleOpacity.ToString("0.00") + "x", () => _game.AdjustParticleOpacity(-0.05f),
                () => _game.AdjustParticleOpacity(0.05f),
                GraphicsOptions.SliderFraction(profile.ParticleOpacity, GraphicsOptions.ParticleOpacityMin, GraphicsOptions.ParticleOpacityMax));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.particle_budget"),
                profile.ParticleBudget.ToString(), () => _game.AdjustParticleBudget(-GraphicsOptions.ParticleBudgetStep),
                () => _game.AdjustParticleBudget(GraphicsOptions.ParticleBudgetStep),
                GraphicsOptions.SliderFraction(profile.ParticleBudget, GraphicsOptions.ParticleBudgetMin, GraphicsOptions.ParticleBudgetMax));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.particle_wind"),
                profile.ParticleWind.ToString("0.00") + "x", () => _game.AdjustParticleWind(-0.05f),
                () => _game.AdjustParticleWind(0.05f),
                GraphicsOptions.SliderFraction(profile.ParticleWind, GraphicsOptions.ParticleWindMin, GraphicsOptions.ParticleWindMax));
            y += 35f;
            DrawToggleRow(ui, x, y, width, Loc.T("options.footprints"), profile.Footprints, _game.ToggleFootprints);
            DrawOptionNote(ui, x, 468f, width, Loc.T("options.particles_note"), 3);

            DrawOptionCard(ui, 646f, 116f, 562f, 442f, Loc.T("options.section.shadows_lights"), "options");
            x = 668f;
            width = 518f;
            y = 150f;
            DrawCycleRow(ui, x, y, width, Loc.T("options.shadows"), QualityLabel(profile.ShadowsQuality),
                _game.CycleShadowsQuality, Loc.T("options.shadows"));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.shadow_opacity"),
                profile.ShadowOpacity.ToString("0.00") + "x", () => _game.AdjustShadowOpacity(-0.05f),
                () => _game.AdjustShadowOpacity(0.05f),
                GraphicsOptions.SliderFraction(profile.ShadowOpacity, GraphicsOptions.ShadowOpacityMin, GraphicsOptions.ShadowOpacityMax));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.shadow_softness"),
                profile.ShadowSoftness.ToString("0.00") + "x", () => _game.AdjustShadowSoftness(-0.05f),
                () => _game.AdjustShadowSoftness(0.05f),
                GraphicsOptions.SliderFraction(profile.ShadowSoftness, GraphicsOptions.ShadowSoftnessMin, GraphicsOptions.ShadowSoftnessMax));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.shadow_size"),
                profile.ShadowSize.ToString("0.00") + "x", () => _game.AdjustShadowSize(-0.05f),
                () => _game.AdjustShadowSize(0.05f),
                GraphicsOptions.SliderFraction(profile.ShadowSize, GraphicsOptions.ShadowSizeMin, GraphicsOptions.ShadowSizeMax));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.shadow_offset_x"),
                profile.ShadowOffsetX.ToString("0.00"), () => _game.AdjustShadowOffsetX(-0.05f),
                () => _game.AdjustShadowOffsetX(0.05f),
                GraphicsOptions.SliderFraction(profile.ShadowOffsetX, GraphicsOptions.ShadowOffsetMin, GraphicsOptions.ShadowOffsetMax));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.shadow_offset_y"),
                profile.ShadowOffsetY.ToString("0.00"), () => _game.AdjustShadowOffsetY(-0.05f),
                () => _game.AdjustShadowOffsetY(0.05f),
                GraphicsOptions.SliderFraction(profile.ShadowOffsetY, GraphicsOptions.ShadowOffsetMin, GraphicsOptions.ShadowOffsetMax));
            y += 35f;
            DrawToggleRow(ui, x, y, width, Loc.T("options.lights"), profile.DynamicLights, _game.ToggleDynamicLights);
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.light_intensity"),
                profile.LightIntensity.ToString("0.00") + "x", () => _game.AdjustLightIntensity(-0.05f),
                () => _game.AdjustLightIntensity(0.05f),
                GraphicsOptions.SliderFraction(profile.LightIntensity, GraphicsOptions.LightIntensityMin, GraphicsOptions.LightIntensityMax));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.light_radius"),
                profile.LightRadius.ToString("0.00") + "x", () => _game.AdjustLightRadius(-0.05f),
                () => _game.AdjustLightRadius(0.05f),
                GraphicsOptions.SliderFraction(profile.LightRadius, GraphicsOptions.LightRadiusMin, GraphicsOptions.LightRadiusMax));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.light_flicker"),
                profile.LightFlicker.ToString("0.00") + "x", () => _game.AdjustLightFlicker(-0.05f),
                () => _game.AdjustLightFlicker(0.05f),
                GraphicsOptions.SliderFraction(profile.LightFlicker, GraphicsOptions.LightFlickerMin, GraphicsOptions.LightFlickerMax));
            y += 35f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.night_darkness"),
                profile.NightDarkness.ToString("0.00") + "x", () => _game.AdjustNightDarkness(-0.05f),
                () => _game.AdjustNightDarkness(0.05f),
                GraphicsOptions.SliderFraction(profile.NightDarkness, GraphicsOptions.NightDarknessMin, GraphicsOptions.NightDarknessMax));
        }

        /// <summary>
        /// Draws the game tab using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameTab(UiBatch ui)
        {
            DrawOptionCard(ui, 72f, 116f, 556f, 442f, Loc.T("options.section.gameplay"), "soldier");
            float x = 94f;
            float width = 512f;
            float y = 160f;
            DrawCycleRow(ui, x, y, width, Loc.T("options.difficulty"), Loc.T(FrontEndCatalog.DifficultyKey(_game.Profile.Difficulty)), () => _game.CycleDifficulty(1), Loc.T("options.difficulty"));
            y += 44f;
            DrawCycleRow(ui, x, y, width, Loc.T("options.language"), Loc.T("language." + Loc.CurrentCode), _game.ToggleLanguage, Loc.T("options.language"));
            y += 44f;
            DrawToggleRow(ui, x, y, width, Loc.T("options.health_bars"), _game.Profile.AlwaysShowHealthBars, _game.ToggleHealthBars);
            y += 44f;
            DrawToggleRow(ui, x, y, width, Loc.T("options.tutorial_hints"), _game.Profile.ShowTutorialHints, _game.ToggleTutorialHints);
            y += 44f;
            DrawToggleRow(ui, x, y, width, Loc.T("options.autosave"), _game.Profile.AutoSaveOnVictory, _game.ToggleAutoSaveOnVictory);
            y += 44f;
            DrawToggleRow(ui, x, y, width, Loc.T("options.pause_focus"), _game.Profile.PauseOnFocusLost, _game.TogglePauseOnFocusLost);
            y += 44f;
            DrawToggleRow(ui, x, y, width, Loc.T("options.objectives_hud"), _game.Profile.ShowObjectivesHud, _game.ToggleObjectivesHud);

            DrawOptionCard(ui, 646f, 116f, 562f, 442f, Loc.T("options.section.camera"), "options");
            x = 668f;
            width = 518f;
            y = 160f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.pan_speed"), _game.Profile.CameraPanSpeed.ToString("0.00") + "x", () => _game.AdjustCameraPanSpeed(-0.05f), () => _game.AdjustCameraPanSpeed(0.05f), (_game.Profile.CameraPanSpeed - 0.5f) / 1.5f);
            y += 42f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.camera_key_speed"), _game.Profile.CameraKeySpeed.ToString("0.00") + "x", () => _game.AdjustCameraKeySpeed(-0.05f), () => _game.AdjustCameraKeySpeed(0.05f), (_game.Profile.CameraKeySpeed - 0.5f) / 1.5f);
            y += 42f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.mouse_sensitivity"), _game.Profile.MouseSensitivity.ToString("0.00") + "x", () => _game.AdjustMouseSensitivity(-0.05f), () => _game.AdjustMouseSensitivity(0.05f), (_game.Profile.MouseSensitivity - 0.5f) / 1.5f);
            y += 42f;
            DrawCompactSliderRow(ui, x, y, width, Loc.T("options.ui_scale"), _game.Profile.UiScale.ToString("0.00") + "x", () => _game.AdjustUiScale(-0.05f), () => _game.AdjustUiScale(0.05f), (_game.Profile.UiScale - 0.8f) / 0.5f);
            DrawOptionNote(ui, x, 352f, width, Loc.T("options.gameplay_note"), 3);
            DrawDisplayInfo(ui, x, 424f, width);
        }

        /// <summary>
        /// Draws the network tab using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawNetworkTab(UiBatch ui)
        {
            DrawOptionCard(ui, 72f, 116f, 556f, 442f, Loc.T("options.section.network"), "network");
            float x = 94f;
            float width = 512f;
            float y = 164f;
            DrawCycleRow(ui, x, y, width, Loc.T("options.adapter"), _game.Profile.NetworkAdapter ?? "Auto", _game.CycleNetworkAdapter, Loc.T("options.adapter"));
            y += 48f;
            DrawCycleRow(ui, x, y, width, Loc.T("options.port"), _game.Profile.NetworkPort.ToString(), _game.CycleNetworkPort, Loc.T("options.port"));
            DrawOptionNote(ui, x, 286f, width, Loc.T("options.network_note"), 5);

            DrawOptionCard(ui, 646f, 116f, 562f, 442f, Loc.T("options.section.session"), "faction");
            x = 668f;
            width = 518f;
            ui.Text(Loc.T("profile.local") + ": " + _game.Profile.ProfileName, x, 164f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, false);
            ui.Text(Loc.T("options.adapter") + ": " + (_game.Profile.NetworkAdapter ?? "Auto"), x, 192f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, false);
            ui.Text(Loc.T("options.port") + ": " + _game.Profile.NetworkPort, x, 220f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, false);
            string lobbyState = _game.Lobby != null ? _game.Lobby.Mode.ToString() : "Browser";
            ui.Text(Loc.T("mp.title") + ": " + lobbyState, x, 248f, UiTheme.Dim, 0.92f, UiTextAlign.Left, false);
            DrawOptionNote(ui, x, 286f, width, Loc.T("mp.browser_note"), 4);
            MenuButton(ui, x, 378f, 280f, 38f, Loc.T("menu.multiplayer"), _game.OpenMultiplayer, "network", false, true, Loc.T("mp.browser_note"));
            DrawOptionNote(ui, x, 438f, width, Loc.T("mp.offline_note"), 3);
        }

        /// <summary>
        /// Draws the controls tab using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawControlsTab(UiBatch ui)
        {
            DrawOptionCard(ui, 72f, 116f, 1136f, 442f, Loc.T("options.section.bindings"), "keys");
            int half = (KeyBindingCatalog.Actions.Length + 1) / 2;
            ui.Rect(628f, 160f, 1f, 332f, new Color(74, 66, 54, 160));
            for (int i = 0; i < KeyBindingCatalog.Actions.Length; i++)
            {
                int column = i / half;
                int row = i % half;
                bool alternate = row % 2 == 1;
                float rowX = column == 0 ? 92f : 640f;
                float rowY = 164f + row * 33f;
                if (alternate)
                {
                    ui.Rect(rowX - 6f, rowY - 2f, 524f, 28f, new Color(22, 26, 31, 150));
                }

                DrawKeyBindingRow(ui, rowX, rowY, KeyBindingCatalog.Actions[i]);
            }

            ui.Text(Loc.T("options.controls_remap"), 94f, 500f, UiTheme.Dim, 0.88f, UiTextAlign.Left, false);
            int infoLine = 0;
            foreach (string key in new[] { "help.l9", "help.l10", "help.l11", "help.l13" })
            {
                foreach (string wrapped in Wrap(Loc.T(key), 160).ToList())
                {
                    if (infoLine >= 2)
                    {
                        break;
                    }

                    ui.Text(wrapped, 94f, 516f + infoLine * 14f, UiTheme.Muted, 0.82f, UiTextAlign.Left, false);
                    infoLine++;
                }
            }
        }

        /// <summary>
        /// Qualities the label using the specified quality
        /// </summary>
        /// <param name="quality">The quality</param>
        /// <returns>The string</returns>
        private static string QualityLabel(string quality)
        {
            switch (quality)
            {
                case "low": return Loc.T("options.quality_low");
                case "medium": return Loc.T("options.quality_medium");
                case "custom": return Loc.T("options.quality_custom");
                default: return Loc.T("options.quality_high");
            }
        }

        /// <summary>
        /// Draws the cycle row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="cycle">The cycle</param>
        /// <param name="tooltip">The tooltip</param>
        private void DrawCycleRow(UiBatch ui, float x, float y, float width, string label, string value, Action cycle, string tooltip)
        {
            bool hovered = _pointerX >= x && _pointerX <= x + width && _pointerY >= y && _pointerY <= y + 34f;
            if (hovered)
            {
                ui.Rect(x - 6f, y - 2f, width + 12f, 34f, new Color(30, 36, 42, 130));
            }

            ui.Text(label, x, y + 8f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, true);
            MenuButton(ui, x + width - 220f, y, 216f, 30f, value, cycle, "arrow_right", false, true, tooltip, 0.88f);
            ui.Rect(x, y + 35f, width, 1f, new Color(70, 64, 52, 120));
        }

        /// <summary>
        /// Draws the toggle row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="label">The label</param>
        /// <param name="active">The active</param>
        /// <param name="toggle">The toggle</param>
        private void DrawToggleRow(UiBatch ui, float x, float y, float width, string label, bool active, Action toggle)
        {
            bool hovered = _pointerX >= x && _pointerX <= x + width && _pointerY >= y && _pointerY <= y + 34f;
            if (hovered)
            {
                ui.Rect(x - 6f, y - 2f, width + 12f, 34f, new Color(30, 36, 42, 130));
            }

            ui.Text(label, x, y + 8f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, true);
            float bx = x + width - 136f;
            float by = y;
            bool buttonHover = _pointerX >= bx && _pointerX <= bx + 132f && _pointerY >= by && _pointerY <= by + 30f;
            ui.Rect(bx + 2f, by + 2f, 132f, 30f, new Color(0, 0, 0, 110));
            ui.Rect(bx, by, 132f, 30f, active ? new Color(58, 76, 44, 255) : new Color(28, 32, 38, 255));
            ui.Rect(bx, by, 132f, 2f, active ? UiTheme.Good : new Color(80, 78, 72, 255));
            ui.Rect(bx, by + 28f, 132f, 2f, active ? new Color(26, 52, 26, 255) : UiTheme.SteelDeep);
            ui.Rect(bx, by, 2f, 30f, active ? UiTheme.Good : new Color(74, 72, 66, 255));
            ui.Rect(bx + 130f, by, 2f, 30f, UiTheme.SteelDeep);
            ui.Rect(bx + 10f, by + 10f, 10f, 10f, active ? UiTheme.GoldBright : new Color(72, 76, 82, 255));
            ui.Rect(bx + 10f, by + 10f, 10f, 1f, active ? UiTheme.Gold : new Color(100, 104, 110, 255));
            var icon = UiAssets.Icon(active ? "check" : "cross");
            if (icon != null)
            {
                ui.Image(icon, bx + 26f, by + 6f, 18f, 18f);
            }

            ui.Text(Loc.T(active ? "options.on" : "options.off"), bx + 64f, by + 8f, active ? UiTheme.GoldBright : UiTheme.Dim, 0.9f, UiTextAlign.Center, true);
            _regions.Add(new Region { X = bx, Y = by, W = 132f, H = 30f, Tooltip = label, CursorIcon = active ? "check" : "cross", OnClick = toggle });
            ui.Rect(x, y + 35f, width, 1f, new Color(70, 64, 52, 120));
        }

        /// <summary>
        /// Draws the compact slider row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="lower">The lower</param>
        /// <param name="higher">The higher</param>
        /// <param name="fraction">The fraction</param>
        private void DrawCompactSliderRow(UiBatch ui, float x, float y, float width, string label, string value, Action lower, Action higher, float fraction)
        {
            bool hovered = _pointerX >= x && _pointerX <= x + width && _pointerY >= y && _pointerY <= y + 34f;
            if (hovered)
            {
                ui.Rect(x - 6f, y - 2f, width + 12f, 34f, new Color(30, 36, 42, 130));
            }

            ui.Text(label, x, y + 8f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, true);
            float controlX = x + width - 240f;
            MenuIconButton(ui, controlX, y, 28f, 28f, "arrow_left", lower, Loc.T("tip.equip_prev"));
            float trackX = controlX + 36f;
            float trackW = 104f;
            ui.Rect(trackX, y + 8f, trackW, 12f, new Color(8, 10, 13, 255));
            ui.Rect(trackX, y + 8f, trackW, 1f, new Color(60, 56, 48, 220));
            float clamped = Math.Clamp(fraction, 0f, 1f);
            ui.Rect(trackX + 1f, y + 10f, (trackW - 2f) * clamped, 8f, UiTheme.Gold);
            ui.Rect(trackX + 1f, y + 10f, (trackW - 2f) * clamped, 1f, UiTheme.GoldBright);
            ui.Rect(trackX + 1f + (trackW - 6f) * clamped, y + 6f, 4f, 16f, UiTheme.Parchment);
            ui.Rect(x + width - 104f, y + 2f, 68f, 24f, new Color(14, 17, 21, 255));
            ui.Rect(x + width - 104f, y + 2f, 68f, 1f, new Color(84, 74, 54, 220));
            ui.Text(value, x + width - 70f, y + 8f, UiTheme.GoldBright, 0.88f, UiTextAlign.Center, true);
            MenuIconButton(ui, x + width - 32f, y, 28f, 28f, "arrow_right", higher, Loc.T("tip.equip_next"));
            ui.Rect(x, y + 35f, width, 1f, new Color(70, 64, 52, 120));
        }

        /// <summary>
        /// Draws the audio slider using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="lower">The lower</param>
        /// <param name="higher">The higher</param>
        /// <param name="fraction">The fraction</param>
        private void DrawAudioSlider(UiBatch ui, float x, float y, float width, string label, string value, Action lower, Action higher, float fraction)
        {
            DrawCompactSliderRow(ui, x, y, width, label, value, lower, higher, fraction);
        }

        /// <summary>
        /// Draws the key binding row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="action">The action</param>
        private void DrawKeyBindingRow(UiBatch ui, float x, float y, string action)
        {
            ui.Text(Loc.T("controls." + action), x, y + 6f, UiTheme.Parchment, 0.9f, UiTextAlign.Left, false);
            bool hovered = _pointerX >= x + 352f && _pointerX <= x + 514f && _pointerY >= y && _pointerY <= y + 26f;
            MenuButton(ui, x + 352f, y, 162f, 26f, KeyBindingCatalog.Label(_game.GetKeyBinding(action)), () => _game.CycleKeyBinding(action), "keys", hovered, true, Loc.T("options.controls_remap"), 0.84f);
        }

        /// <summary>
        /// Draws the audio tab using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawAudioTab(UiBatch ui)
        {
            DrawOptionCard(ui, 72f, 116f, 556f, 442f, Loc.T("options.section.volumes"), "audio");
            float x = 94f;
            float width = 512f;
            float y = 164f;
            DrawAudioSlider(ui, x, y, width, Loc.T("options.master"), (int) MathF.Round(_game.Profile.MasterVolume * 100f) + "%",
                () => _game.AdjustMasterVolume(-0.1f), () => _game.AdjustMasterVolume(0.1f), _game.Profile.MasterVolume);
            y += 48f;
            DrawAudioSlider(ui, x, y, width, Loc.T("options.music"), (int) MathF.Round(_game.Profile.MusicVolume * 100f) + "%",
                () => _game.AdjustMusicVolume(-0.1f), () => _game.AdjustMusicVolume(0.1f), _game.Profile.MusicVolume);
            y += 48f;
            DrawAudioSlider(ui, x, y, width, Loc.T("options.ambience"), (int) MathF.Round(_game.Profile.AmbienceVolume * 100f) + "%",
                () => _game.AdjustAmbienceVolume(-0.1f), () => _game.AdjustAmbienceVolume(0.1f), _game.Profile.AmbienceVolume);
            y += 48f;
            DrawAudioSlider(ui, x, y, width, Loc.T("options.sfx"), (int) MathF.Round(_game.Profile.SfxVolume * 100f) + "%",
                () => _game.AdjustSfxVolume(-0.1f), () => _game.AdjustSfxVolume(0.1f), _game.Profile.SfxVolume);
            y += 48f;
            DrawAudioSlider(ui, x, y, width, Loc.T("options.voices"), (int) MathF.Round(_game.Profile.VoicesVolume * 100f) + "%",
                () => _game.AdjustVoicesVolume(-0.1f), () => _game.AdjustVoicesVolume(0.1f), _game.Profile.VoicesVolume);
            DrawOptionNote(ui, x, 456f, width, Loc.T("options.audio_note"), 3);

            DrawOptionCard(ui, 646f, 116f, 562f, 442f, Loc.T("options.section.channels"), "sound");
            x = 668f;
            width = 518f;
            y = 164f;
            string[] muteKeys = { "options.mute", "options.music_mute", "options.ambience_mute", "options.sfx_mute", "options.voices_mute" };
            bool[] muteFlags = { _game.Profile.Muted, _game.Profile.MusicMuted, _game.Profile.AmbienceMuted, _game.Profile.SfxMuted, _game.Profile.VoicesMuted };
            Action[] muteActions = { _game.ToggleMute, _game.ToggleMusicMute, _game.ToggleAmbienceMute, _game.ToggleSfxMute, _game.ToggleVoicesMute };
            for (int i = 0; i < muteKeys.Length; i++)
            {
                string key = muteKeys[i];
                bool active = muteFlags[i];
                Action action = muteActions[i];
                DrawToggleRow(ui, x, y, width, Loc.T(key), active, action);
                y += 44f;
            }

            ui.Rect(x, y + 6f, width, 1f, new Color(70, 64, 52, 140));
            MenuButton(ui, x, y + 22f, 270f, 38f, Loc.T("options.test_audio"), _game.TestAudioPreview, "sound", false, true, Loc.T("options.test_audio"));
            DrawOptionNote(ui, x, y + 78f, width, Loc.T("options.audio_note"), 3);
        }

        // ------------------------------------------------------------------
        // Load, save, credits and multiplayer
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the load game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawLoadGame(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);
            DrawScreenTitle(ui, w, Loc.T("load.title"), 1.3f);

            UiTheme.DrawPanel(ui, 56f, 82f, 860f, 470f, true);
            _regions.Add(new Region { X = 56f, Y = 82f, W = 860f, H = 470f, OnClick = () => { } });
            for (int i = 0; i < SaveStore.SlotCount; i++)
            {
                int slot = i + 1;
                float rowY = 98f + i * 72f;
                SaveSlotInfo slotInfo = SaveStore.SlotInfo(slot);
                ui.Rect(74f, rowY, 824f, 64f, new Color(26, 30, 34, 255));
                ui.Rect(74f, rowY, 824f, 1f, new Color(92, 82, 62, 220));
                ui.Text(Loc.T("load.slot", slot), 90f, rowY + 9f, UiTheme.Gold, 1.05f, UiTextAlign.Left, true);
                string title = !slotInfo.Exists ? Loc.T("load.empty") : string.IsNullOrEmpty(slotInfo.Name) ? DefaultSlotTitle(slotInfo) : slotInfo.Name;
                string titleLine = slotInfo.Exists ? title + "  |  " + DefaultSlotMission(slotInfo) : title;
                ui.Text(UiTheme.FitText(titleLine, 472f, 0.93f), 190f, rowY + 9f, slotInfo.Exists ? UiTheme.Parchment : UiTheme.Muted, 0.93f, UiTextAlign.Left, true);
                if (slotInfo.Exists)
                {
                    string detail = FormatTime(slotInfo.WorldTime) + "  |  " + slotInfo.SimHash;
                    ui.Text(UiTheme.FitText(detail, 472f, 0.86f), 190f, rowY + 34f, UiTheme.Dim, 0.86f, UiTextAlign.Left, false);
                }
                MenuButton(ui, 672f, rowY + 16f, 108f, 32f, Loc.T("load.load"), () => _game.LoadGameSlot(slot), "load", false, slotInfo.Exists);
                MenuButton(ui, 790f, rowY + 16f, 96f, 32f, Loc.T("load.delete"), () => _game.DeleteSaveSlot(slot), "cross", false, slotInfo.Exists);
            }

            UiTheme.DrawPanel(ui, 936f, 82f, 290f, 352f, true);
            int noteChars = Math.Clamp((int) (254f / (6f * 0.9f)), 24, 60);
            List<string> note = Wrap(Loc.T("load.note"), noteChars).ToList();
            for (int i = 0; i < note.Count && i < 6; i++)
            {
                ui.Text(UiTheme.FitText(note[i], 254f, 0.9f), 954f, 102f + i * 15f, UiTheme.Dim, 0.9f, UiTextAlign.Left, false);
            }

            ui.Text(Loc.T("profile.list"), 954f, 214f, UiTheme.Gold, 0.95f, UiTextAlign.Left, true);
            ui.Text(UiTheme.FitText(_game.Profile.ProfileName, 250f, 1.05f), 954f, 236f, UiTheme.Parchment, 1.05f, UiTextAlign.Left, true);
            int completed = _game.Profile.CompletedMissions != null ? _game.Profile.CompletedMissions.Count : 0;
            ui.Text(UiTheme.FitText(Loc.T("profile.progress_value", completed, MissionCatalog.Missions.Count), 250f, 0.9f), 954f, 258f, UiTheme.Dim, 0.9f, UiTextAlign.Left, false);
            int f5Line = 0;
            int f5Chars = Math.Clamp((int) (254f / (6f * 0.85f)), 24, 60);
            foreach (string line in Wrap(Loc.T("save.f5_hint"), f5Chars))
            {
                if (f5Line >= 2) break;
                ui.Text(UiTheme.FitText(line, 254f, 0.85f), 954f, 300f + f5Line * 14f, UiTheme.Muted, 0.85f, UiTextAlign.Left, false);
                f5Line++;
            }

            if (!string.IsNullOrEmpty(_game.FrontEndStatus))
            {
                ui.Text(UiTheme.FitText(_game.FrontEndStatus, 900f, 0.93f), 68f, 570f, UiTheme.Gold, 0.93f, UiTextAlign.Left, true);
            }

            MenuButton(ui, 1028f, 604f, 196f, 36f, Loc.T("load.back"), _game.GoBackFromFrontEnd, "back", false, true);
        }

        /// <summary>
        /// Defaults the slot mission using the specified slot info
        /// </summary>
        /// <param name="slotInfo">The slot info</param>
        /// <returns>The string</returns>
        private static string DefaultSlotMission(SaveSlotInfo slotInfo)
        {
            if (!slotInfo.Exists)
            {
                return string.Empty;
            }

            if (slotInfo.IsSkirmish)
            {
                return Loc.T("custom.title");
            }

            MissionInfo mission = MissionCatalog.Find(slotInfo.MissionId);
            return mission != null ? Loc.T(mission.Name) : slotInfo.MissionId;
        }

        /// <summary>
        /// Defaults the slot title using the specified slot info
        /// </summary>
        /// <param name="slotInfo">The slot info</param>
        /// <returns>The string</returns>
        private static string DefaultSlotTitle(SaveSlotInfo slotInfo)
        {
            return slotInfo.IsSkirmish ? Loc.T("custom.title") : Loc.T((MissionCatalog.Find(slotInfo.MissionId) ?? MissionCatalog.Missions[0]).Name);
        }

        /// <summary>
        /// Draws the save game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawSaveGame(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);
            DrawScreenTitle(ui, w, Loc.T("save.title"), 1.3f);

            UiTheme.DrawPanel(ui, 56f, 82f, 860f, 470f, true);
            _regions.Add(new Region { X = 56f, Y = 82f, W = 860f, H = 470f, OnClick = () => { } });
            for (int i = 0; i < SaveStore.SlotCount; i++)
            {
                int slot = i + 1;
                float rowY = 98f + i * 72f;
                SaveSlotInfo slotInfo = SaveStore.SlotInfo(slot);
                bool selected = _game.SaveSlotIndex == slot;
                ui.Rect(74f, rowY, 824f, 64f, selected ? new Color(54, 68, 82, 255) : new Color(26, 30, 34, 255));
                ui.Rect(74f, rowY, 824f, selected ? 2f : 1f, selected ? UiTheme.GoldBright : new Color(92, 82, 62, 220));
                ui.Text(Loc.T("load.slot", slot), 90f, rowY + 9f, selected ? UiTheme.GoldBright : UiTheme.Gold, 1.05f, UiTextAlign.Left, true);
                string title = !slotInfo.Exists ? Loc.T("load.empty") : string.IsNullOrEmpty(slotInfo.Name) ? DefaultSlotTitle(slotInfo) : slotInfo.Name;
                string titleLine = slotInfo.Exists ? title + "  |  " + DefaultSlotMission(slotInfo) : title;
                ui.Text(UiTheme.FitText(titleLine, 420f, 0.93f), 190f, rowY + 9f, slotInfo.Exists ? UiTheme.Parchment : UiTheme.Muted, 0.93f, UiTextAlign.Left, true);
                if (slotInfo.Exists)
                {
                    ui.Text(UiTheme.FitText(FormatTime(slotInfo.WorldTime) + "  |  " + slotInfo.SimHash, 420f, 0.86f), 190f, rowY + 34f, UiTheme.Dim, 0.86f, UiTextAlign.Left, false);
                }
                MenuButton(ui, 620f, rowY + 16f, 138f, 32f, Loc.T("save.button"), () => _game.SaveGameToSlot(slot), "save", false, true, Loc.T("save.button"), 0.82f);
                MenuButton(ui, 770f, rowY + 16f, 116f, 32f, Loc.T("load.delete"), () => _game.DeleteSaveSlot(slot), "cross", false, slotInfo.Exists, Loc.T("load.delete"), 0.82f);
                _regions.Add(new Region { X = 74f, Y = rowY, W = 536f, H = 64f, OnClick = () => _game.SelectSaveSlot(slot) });
            }

            UiTheme.DrawPanel(ui, 936f, 82f, 290f, 470f, true);
            ui.Text(Loc.T("save.name_label"), 954f, 102f, UiTheme.Gold, 0.95f, UiTextAlign.Left, true);
            DrawTextInput(ui, 954f, 124f, 254f, 36f, _game.SaveNameInput.Text, true);
            _regions.Add(new Region { X = 954f, Y = 124f, W = 254f, H = 36f, Tooltip = Loc.T("save.name_label"), CursorIcon = "save", OnClick = () => { } });
            ui.Text(Loc.T("save.select_slot"), 954f, 172f, UiTheme.Dim, 0.88f, UiTextAlign.Left, false);
            MenuButton(ui, 954f, 198f, 254f, 38f, Loc.T("pause.save_game"), _game.SaveCurrentGame, "save", false, true);
            ui.Rect(954f, 254f, 254f, 1f, new Color(76, 68, 54, 170));
            int line = 0;
            int infoChars = Math.Clamp((int) (254f / (6f * 0.88f)), 24, 60);
            foreach (string wrapped in Wrap(Loc.T("save.info"), infoChars).ToList())
            {
                if (line >= 8) break;
                ui.Text(UiTheme.FitText(wrapped, 254f, 0.88f), 954f, 268f + line * 15f, UiTheme.Dim, 0.88f, UiTextAlign.Left, false);
                line++;
            }

            int f5Line = 0;
            int f5Chars = Math.Clamp((int) (254f / (6f * 0.85f)), 24, 60);
            foreach (string wrapped in Wrap(Loc.T("save.f5_hint"), f5Chars))
            {
                if (f5Line >= 2) break;
                ui.Text(UiTheme.FitText(wrapped, 254f, 0.85f), 954f, 428f + f5Line * 14f, UiTheme.Muted, 0.85f, UiTextAlign.Left, false);
                f5Line++;
            }

            ui.Text(Loc.T("load.slot", _game.SaveSlotIndex), 954f, 466f, UiTheme.Gold, 0.95f, UiTextAlign.Left, true);
            ui.Text(FormatTime(_game.World != null ? _game.World.Time : 0f), 954f, 486f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, false);

            if (!string.IsNullOrEmpty(_game.FrontEndStatus))
            {
                ui.Text(UiTheme.FitText(_game.FrontEndStatus, 900f, 0.93f), 68f, 570f, UiTheme.Gold, 0.93f, UiTextAlign.Left, true);
            }

            MenuButton(ui, 1028f, 604f, 196f, 36f, Loc.T("save.back"), _game.GoBackFromFrontEnd, "back", false, true);
        }

        /// <summary>
        /// Draws the credits using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawCredits(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);
            DrawScreenTitle(ui, w, Loc.T("credits.title"), 1.3f);

            string body = Loc.T("credits.body") ?? string.Empty;
            const int wrapChars = 104;
            float contentHeight = 0f;
            foreach (string raw in body.Split('\n'))
            {
                bool header = raw.StartsWith("ANCIENT WARS", StringComparison.Ordinal);
                foreach (string _ in Wrap(raw, wrapChars))
                {
                    contentHeight += header ? 22f : 16f;
                }

                contentHeight += 4f;
            }

            float ph = Math.Clamp(contentHeight + 72f, 320f, 500f);
            float py = MathF.Max(64f, (h - ph) * 0.5f - 12f);
            UiTheme.DrawPanel(ui, 240f, py, 800f, ph, true);
            _regions.Add(new Region { X = 240f, Y = py, W = 800f, H = ph, OnClick = () => { } });
            float y = py + 30f;
            foreach (string raw in body.Split('\n'))
            {
                bool header = raw.StartsWith("ANCIENT WARS", StringComparison.Ordinal);
                foreach (string line in Wrap(raw, wrapChars).ToList())
                {
                    ui.Text(UiTheme.FitText(line, 744f, header ? 1.2f : 0.95f), w * 0.5f, y, header ? UiTheme.GoldBright : UiTheme.Parchment, header ? 1.2f : 0.95f, UiTextAlign.Center, header);
                    y += header ? 22f : 16f;
                }

                y += 4f;
            }

            float backY = MathF.Min(614f, py + ph + 14f);
            MenuButton(ui, w * 0.5f - 100f, backY, 200f, 36f, Loc.T("credits.back"), _game.GoBackFromFrontEnd, "back", false, true);
        }

        // ------------------------------------------------------------------
        // Multiplayer: browser, create, join and local room
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the multiplayer using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawMultiplayer(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);
            DrawScreenTitle(ui, w, Loc.T("mp.title"), 1.3f);
            LocalLobby lobby = _game.Lobby;
            if (lobby == null)
            {
                MenuButton(ui, 1028f, 604f, 196f, 36f, Loc.T("mp.back"), _game.GoBackFromFrontEnd, "back", false, true);
                return;
            }

            switch (lobby.Mode)
            {
                case LobbyMode.Create:
                    DrawLobbyCreate(ui, lobby);
                    break;
                case LobbyMode.Join:
                    DrawLobbyJoin(ui, lobby);
                    break;
                case LobbyMode.Room:
                    DrawLobbyRoom(ui, lobby);
                    break;
                default:
                    DrawLobbyBrowser(ui, lobby);
                    break;
            }
        }

        /// <summary>
        /// Draws the lobby browser using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="lobby">The lobby</param>
        private void DrawLobbyBrowser(UiBatch ui, LocalLobby lobby)
        {
            UiTheme.DrawPanel(ui, 120f, 82f, 1040f, 486f, true);
            _regions.Add(new Region { X = 120f, Y = 82f, W = 1040f, H = 486f, OnClick = () => { } });
            ui.Text(Loc.T("mp.browser_title"), 640f, 98f, UiTheme.Gold, 1.1f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, 164f, 124f, 952f, UiTheme.GoldDim);

            ui.Rect(164f, 150f, 456f, 320f, new Color(20, 24, 28, 255));
            ui.Rect(164f, 150f, 456f, 2f, UiTheme.Bronze);
            ui.Rect(660f, 150f, 456f, 320f, new Color(20, 24, 28, 255));
            ui.Rect(660f, 150f, 456f, 2f, UiTheme.Bronze);
            var createIcon = UiAssets.Icon("network");
            if (createIcon != null) ui.Image(createIcon, 368f, 176f, 48f, 48f);
            var joinIcon = UiAssets.Icon("faction");
            if (joinIcon != null) ui.Image(joinIcon, 864f, 176f, 48f, 48f);
            ui.Text(Loc.T("mp.create_title"), 392f, 238f, UiTheme.Gold, 1.15f, UiTextAlign.Center, true);
            ui.Text(Loc.T("mp.join_title"), 888f, 238f, UiTheme.Gold, 1.15f, UiTextAlign.Center, true);
            List<string> createDesc = Wrap(Loc.T("mp.browser_note"), 50).ToList();
            for (int i = 0; i < createDesc.Count && i < 3; i++)
            {
                ui.Text(createDesc[i], 196f, 266f + i * 14f, UiTheme.Dim, 0.88f, UiTextAlign.Left, false);
            }

            List<string> offlineLines = Wrap(Loc.T("mp.offline_note"), 48).ToList();
            for (int i = 0; i < offlineLines.Count && i < 2; i++)
            {
                ui.Text(offlineLines[i], 196f, 316f + i * 14f, UiTheme.Muted, 0.82f, UiTextAlign.Left, false);
            }

            MenuButton(ui, 238f, 392f, 308f, 44f, Loc.T("mp.create"), _game.LobbyOpenCreate, "ok", false, true, Loc.T("mp.create"));
            List<string> joinDesc = Wrap(Loc.T("mp.note"), 50).ToList();
            for (int i = 0; i < joinDesc.Count && i < 3; i++)
            {
                ui.Text(joinDesc[i], 692f, 266f + i * 14f, UiTheme.Dim, 0.88f, UiTextAlign.Left, false);
            }

            ui.Text(Loc.T("mp.found_games") + ": " + lobby.Sessions.Count, 692f, 320f, UiTheme.Parchment, 0.9f, UiTextAlign.Left, false);
            MenuButton(ui, 734f, 392f, 308f, 44f, Loc.T("mp.join"), _game.LobbyOpenJoin, "arrow_right", false, true, Loc.T("mp.join"));
            MenuButton(ui, 1028f, 604f, 196f, 36f, Loc.T("mp.back"), _game.GoBackFromFrontEnd, "back", false, true);
            if (!string.IsNullOrEmpty(_game.FrontEndStatus))
            {
                ui.Text(UiTheme.FitText(_game.FrontEndStatus, 700f, 0.93f), 640f, 574f, UiTheme.Gold, 0.93f, UiTextAlign.Center, true);
            }
        }

        /// <summary>
        /// Draws the lobby create using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="lobby">The lobby</param>
        private void DrawLobbyCreate(UiBatch ui, LocalLobby lobby)
        {
            UiTheme.DrawPanel(ui, 140f, 74f, 1000f, 532f, true);
            _regions.Add(new Region { X = 140f, Y = 74f, W = 1000f, H = 532f, OnClick = () => { } });
            ui.Text(Loc.T("mp.create_title"), 640f, 88f, UiTheme.Gold, 1.15f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, 184f, 112f, 912f, UiTheme.GoldDim);

            ui.Text(Loc.T("mp.game_name"), 180f, 130f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, true);
            DrawTextInput(ui, 180f, 152f, 430f, 36f, _game.MultiplayerNameInput.Text, _game.MultiplayerInputFocus == 0);
            _regions.Add(new Region { X = 180f, Y = 152f, W = 430f, H = 36f, Tooltip = Loc.T("mp.game_name"), CursorIcon = "network", OnClick = () => _game.SetMultiplayerInputFocus(0) });

            int mapIndex = lobby.ClampedMapIndex(FrontEndCatalog.Maps.Length);
            CustomMapInfo map = FrontEndCatalog.Maps[mapIndex];
            ui.Text(Loc.T("mp.select_map"), 180f, 212f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, true);
            MenuIconButton(ui, 180f, 234f, 34f, 34f, "arrow_left", () => _game.LobbyCycleMap(-1), Loc.T("campaign.campaign_prev"));
            ui.Rect(218f, 234f, 356f, 34f, new Color(14, 17, 20, 255));
            ui.Text(UiTheme.FitText(Loc.T("custom.map_row", mapIndex + 1, Loc.T(map.Name), map.Players), 336f, 0.98f), 228f, 243f, UiTheme.GoldBright, 0.98f, UiTextAlign.Left, true);
            MenuIconButton(ui, 578f, 234f, 34f, 34f, "arrow_right", () => _game.LobbyCycleMap(1), Loc.T("campaign.campaign_next"));

            float frameX = 670f;
            float frameY = 130f;
            float frameW = 430f;
            float frameH = 250f;
            ui.Rect(frameX, frameY, frameW, frameH, new Color(8, 10, 12, 255));
            ui.Rect(frameX, frameY, frameW, 2f, UiTheme.Bronze);
            var preview = UiAssets.Load(map.Art);
            if (preview != null) ui.Image(preview, frameX + 8f, frameY + 8f, frameW - 16f, frameH - 16f);

            int descChars = Math.Clamp((int) (474f / (6f * 0.9f)), 24, 96);
            List<string> desc = Wrap(Loc.T(map.Description), descChars).ToList();
            for (int i = 0; i < desc.Count && i < 4; i++)
            {
                ui.Text(UiTheme.FitText(desc[i], 474f, 0.9f), 180f, 296f + i * 15f, UiTheme.Dim, 0.9f, UiTextAlign.Left, false);
            }

            ui.Text(UiTheme.FitText(Loc.T("custom.suggested_faction", FactionLabel(map.SuggestedFaction)), 474f, 0.9f), 180f, 364f, UiTheme.Parchment, 0.9f, UiTextAlign.Left, false);
            ui.Text(Loc.T("mp.host_address"), 180f, 396f, UiTheme.Dim, 0.9f, UiTextAlign.Left, false);
            DrawTextInput(ui, 180f, 418f, 430f, 34f, _game.MultiplayerHostAddressInput.Text, _game.MultiplayerInputFocus == 1);
            _regions.Add(new Region { X = 180f, Y = 418f, W = 430f, H = 34f, Tooltip = Loc.T("mp.address_hint"), CursorIcon = "network", OnClick = () => _game.SetMultiplayerInputFocus(1) });
            int offlineChars = Math.Clamp((int) (430f / (6f * 0.82f)), 24, 96);
            List<string> offlineNoteLines = Wrap(Loc.T("mp.offline_note"), offlineChars).ToList();
            for (int i = 0; i < offlineNoteLines.Count && i < 2; i++)
            {
                ui.Text(UiTheme.FitText(offlineNoteLines[i], 430f, 0.82f), 180f, 466f + i * 13f, UiTheme.Muted, 0.82f, UiTextAlign.Left, false);
            }

            MenuButton(ui, 180f, 548f, 244f, 40f, Loc.T("mp.enter_room"), _game.LobbyCreateFromInput, "ok", false, true, Loc.T("mp.enter_room"));
            MenuButton(ui, 440f, 548f, 188f, 40f, Loc.T("mp.back"), _game.LobbyBackToBrowser, "back", false, true);
            if (!string.IsNullOrEmpty(_game.FrontEndStatus))
            {
                ui.Text(UiTheme.FitText(_game.FrontEndStatus, 760f, 0.93f), 640f, 616f, UiTheme.Gold, 0.93f, UiTextAlign.Center, true);
            }
        }

        /// <summary>
        /// Draws the lobby join using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="lobby">The lobby</param>
        private void DrawLobbyJoin(UiBatch ui, LocalLobby lobby)
        {
            UiTheme.DrawPanel(ui, 100f, 74f, 560f, 510f, true);
            _regions.Add(new Region { X = 100f, Y = 74f, W = 560f, H = 510f, OnClick = () => { } });
            UiTheme.DrawPanel(ui, 680f, 74f, 500f, 510f, true);
            _regions.Add(new Region { X = 680f, Y = 74f, W = 500f, H = 510f, OnClick = () => { } });
            ui.Text(Loc.T("mp.found_games"), 380f, 88f, UiTheme.Gold, 1.1f, UiTextAlign.Center, true);
            ui.Text(Loc.T("mp.join_title"), 930f, 88f, UiTheme.Gold, 1.1f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, 140f, 112f, 480f, UiTheme.GoldDim);

            ui.Text(Loc.T("mp.join_address"), 116f, 124f, UiTheme.Dim, 0.86f, UiTextAlign.Left, false);
            DrawTextInput(ui, 116f, 142f, 380f, 32f, _game.MultiplayerJoinAddressInput.Text, _game.MultiplayerInputFocus == 0);
            _regions.Add(new Region { X = 116f, Y = 142f, W = 380f, H = 32f, Tooltip = Loc.T("mp.address_hint"), CursorIcon = "network", OnClick = () => _game.SetMultiplayerInputFocus(0) });
            MenuButton(ui, 504f, 142f, 140f, 32f, Loc.T("mp.refresh"), _game.LobbyRefresh, "load", false, true, Loc.T("mp.refresh"), 0.84f);

            IReadOnlyList<LobbySessionInfo> sessions = lobby.Sessions;
            if (sessions.Count == 0)
            {
                ui.Text(UiTheme.FitText(_game.FrontEndStatus.Length > 0 ? _game.FrontEndStatus : Loc.T("mp.no_games"), 512f, 0.95f), 124f, 196f, UiTheme.Dim, 0.95f, UiTextAlign.Left, false);
            }

            int visibleSessions = Math.Min(5, sessions.Count);
            int firstSession = sessions.Count <= visibleSessions ? 0 : Math.Clamp(lobby.SelectedSession - visibleSessions / 2, 0, sessions.Count - visibleSessions);
            for (int row = 0; row < visibleSessions; row++)
            {
                int i = firstSession + row;
                LobbySessionInfo session = sessions[i];
                float rowY = 186f + row * 80f;
                bool selected = i == lobby.SelectedSession;
                if (selected)
                {
                    ui.Rect(116f, rowY, 528f, 70f, new Color(62, 76, 90, 255));
                    ui.Rect(116f, rowY, 528f, 2f, UiTheme.SteelLight);
                }
                else if (_pointerX >= 116f && _pointerX <= 644f && _pointerY >= rowY && _pointerY <= rowY + 70f)
                {
                    ui.Rect(116f, rowY, 528f, 70f, new Color(42, 50, 58, 255));
                }

                ui.Text(UiTheme.FitText(session.Name, 502f, 1.05f), 130f, rowY + 8f, selected ? UiTheme.GoldBright : UiTheme.Parchment, 1.05f, UiTextAlign.Left, true);
                CustomMapInfo map = FrontEndCatalog.Maps[Math.Clamp(session.MapIndex, 0, FrontEndCatalog.Maps.Length - 1)];
                ui.Text(UiTheme.FitText(Loc.T(map.Name) + "  |  " + Loc.T("mp.host") + ": " + session.Host, 502f, 0.88f), 130f, rowY + 29f, UiTheme.Dim, 0.88f, UiTextAlign.Left, false);
                string roomState = session.Players + "/" + session.MaxPlayers + " " + Loc.T("custom.players_count", session.MaxPlayers);
                if (!session.CanJoin)
                {
                    roomState += "  |  " + Loc.T("mp.room_started");
                }

                ui.Text(UiTheme.FitText(roomState, 496f, 0.82f), 130f, rowY + 47f, UiTheme.Info, 0.82f, UiTextAlign.Left, false);
                int index = i;
                _regions.Add(new Region { X = 116f, Y = rowY, W = 528f, H = 70f, Tooltip = session.Name, CursorIcon = "network", OnClick = () => { _game.LobbySelectSession(index); _game.Audio?.PlayUi("ui.tab", 0.7f); } });
            }

            LobbySessionInfo selectedSession = sessions.Count > 0 ? sessions[Math.Clamp(lobby.SelectedSession, 0, sessions.Count - 1)] : null;
            if (selectedSession != null)
            {
                CustomMapInfo map = FrontEndCatalog.Maps[Math.Clamp(selectedSession.MapIndex, 0, FrontEndCatalog.Maps.Length - 1)];
                ui.Rect(700f, 122f, 460f, 250f, new Color(8, 10, 12, 255));
                ui.Rect(700f, 122f, 460f, 2f, UiTheme.Bronze);
                var preview = UiAssets.Load(map.Art);
                if (preview != null) ui.Image(preview, 708f, 130f, 444f, 234f);
                ui.Text(UiTheme.FitText(selectedSession.Name, 460f, 1.15f), 700f, 386f, UiTheme.GoldBright, 1.15f, UiTextAlign.Left, true);
                ui.Text(UiTheme.FitText(Loc.T(map.Name) + "  |  " + Loc.T("custom.map_players", map.Players), 460f, 0.9f), 700f, 410f, UiTheme.Dim, 0.9f, UiTextAlign.Left, false);
                int descChars = Math.Clamp((int) (468f / (6f * 0.88f)), 24, 96);
                List<string> desc = Wrap(Loc.T(map.Description), descChars).ToList();
                for (int i = 0; i < desc.Count && i < 4; i++)
                {
                    ui.Text(UiTheme.FitText(desc[i], 468f, 0.88f), 700f, 432f + i * 14f, UiTheme.Parchment, 0.88f, UiTextAlign.Left, false);
                }

                MenuButton(ui, 700f, 512f, 260f, 40f, Loc.T("mp.join_selected"), _game.LobbyJoinSelected, "ok", false, selectedSession.CanJoin, selectedSession.CanJoin ? Loc.T("mp.join_selected") : Loc.T("mp.room_started"));
                MenuButton(ui, 972f, 512f, 188f, 40f, Loc.T("mp.refresh"), _game.LobbyRefresh, "load", false, true);
            }
            else
            {
                MenuButton(ui, 700f, 512f, 260f, 40f, Loc.T("mp.refresh"), _game.LobbyRefresh, "load", false, true);
            }

            MenuButton(ui, 100f, 604f, 196f, 36f, Loc.T("mp.back"), _game.LobbyBackToBrowser, "back", false, true);
            if (!string.IsNullOrEmpty(_game.FrontEndStatus))
            {
                string statusText = _game.FrontEndStatus;
                if (sessions.Count == 0 && string.Equals(statusText, Loc.T("mp.no_games"), StringComparison.Ordinal))
                {
                    return;
                }

                ui.Text(UiTheme.FitText(statusText, 680f, 0.93f), 640f, 612f, UiTheme.Gold, 0.93f, UiTextAlign.Center, true);
            }
        }

        /// <summary>
        /// Draws the lobby room using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="lobby">The lobby</param>
        private void DrawLobbyRoom(UiBatch ui, LocalLobby lobby)
        {
            int mapIndex = lobby.ClampedMapIndex(FrontEndCatalog.Maps.Length);
            CustomMapInfo map = FrontEndCatalog.Maps[mapIndex];
            int capacity = LocalLobby.RoomCapacity(map.Players);
            string roomLine = Loc.T("mp.room_title") + " - " + lobby.GameName + "  |  " + Loc.T(map.Name) + "  |  " + lobby.Players.Count + "/" + capacity;
            ui.Text(UiTheme.FitText(roomLine, 960f, 0.98f), 640f, 62f, UiTheme.Gold, 0.98f, UiTextAlign.Center, true);

            // Participants table.
            UiTheme.DrawPanel(ui, 70f, 82f, 620f, 448f, true);
            _regions.Add(new Region { X = 70f, Y = 82f, W = 620f, H = 448f, OnClick = () => { } });
            float colPlayer = 88f;
            float colRace = 244f;
            float colColour = 366f;
            float colTeam = 420f;
            float colStatus = 526f;
            ui.Text(Loc.T("mp.players_col"), colPlayer, 96f, UiTheme.Gold, 0.88f, UiTextAlign.Left, true);
            ui.Text(Loc.T("mp.race_col"), colRace, 96f, UiTheme.Gold, 0.88f, UiTextAlign.Left, true);
            ui.Text(Loc.T("mp.colour_col"), colColour, 96f, UiTheme.Gold, 0.88f, UiTextAlign.Left, true);
            ui.Text(Loc.T("mp.team_col"), colTeam, 96f, UiTheme.Gold, 0.88f, UiTextAlign.Left, true);
            ui.Text(Loc.T("mp.status_col"), colStatus, 96f, UiTheme.Gold, 0.88f, UiTextAlign.Left, true);
            ui.Rect(86f, 114f, 588f, 1f, UiTheme.GoldDim);

            int localIndex = lobby.LocalPlayerIndex;
            int rows = Math.Max(capacity, lobby.Players.Count);
            for (int i = 0; i < rows; i++)
            {
                float rowY = 122f + i * 44f;
                ui.Rect(86f, rowY, 588f, 40f, new Color(18, 22, 26, i % 2 == 0 ? 235 : 210));
                if (i >= lobby.Players.Count)
                {
                    ui.Text(Loc.T("load.empty"), colPlayer, rowY + 12f, UiTheme.Muted, 0.9f, UiTextAlign.Left, false);
                    continue;
                }

                LobbyPlayer player = lobby.Players[i];
                int index = i;
                bool isLocal = i == localIndex;
                string name = player.Name + (player.IsHost ? " [" + Loc.T("mp.host_badge") + "]" : player.IsAi ? " [" + Loc.T("mp.ai") + "]" : string.Empty);
                ui.Text(UiTheme.FitText(name, colRace - colPlayer - 10f, 0.86f), colPlayer, rowY + 12f, isLocal ? UiTheme.GoldBright : player.IsAi ? UiTheme.Dim : UiTheme.Parchment, 0.86f, UiTextAlign.Left, true);
                MenuButton(ui, colRace, rowY + 5f, 114f, 28f, FactionLabel(player.FactionIndex), () => _game.LobbyCycleFaction(index, 1), null, false, true, Loc.T("mp.race_col"), 0.78f, "faction");
                DrawColorCell(ui, colColour, rowY + 5f, 44f, 28f, player.ColourIndex, () => _game.LobbyCycleColour(index, 1));
                MenuButton(ui, colTeam, rowY + 5f, 94f, 28f, TeamLabel(player.Team), () => _game.LobbyCycleTeam(index, 1), null, false, true, Loc.T("mp.team_col"), 0.78f, "team");
                Color statusColor = player.Ready ? UiTheme.Good : UiTheme.Warning;
                string status = player.Ready ? Loc.T("mp.ready") : Loc.T("mp.not_ready_status");
                if (isLocal && player.IsHuman)
                {
                    MenuButton(ui, colStatus, rowY + 5f, 136f, 28f, status, _game.LobbyToggleReady, player.Ready ? "check" : "cross", player.Ready, true, Loc.T("mp.toggle_ready"), 0.78f);
                }
                else
                {
                    ui.Text(status, colStatus + 6f, rowY + 12f, statusColor, 0.82f, UiTextAlign.Left, true);
                }
            }

            float buttonsY = 478f;
            MenuButton(ui, 86f, buttonsY, 132f, 36f, Loc.T("mp.add_ai"), _game.LobbyAddAi, "upgrade", false, lobby.IsHost, Loc.T("mp.add_ai"), 0.82f);
            MenuButton(ui, 224f, buttonsY, 132f, 36f, Loc.T("mp.remove_ai"), _game.LobbyRemoveAi, "delete", false, lobby.IsHost, Loc.T("mp.remove_ai"), 0.82f);
            MenuButton(ui, 362f, buttonsY, 168f, 36f, Loc.T("mp.start_game"), _game.LobbyStartGame, "play", false, lobby.CanStart, Loc.T("mp.not_ready"), 0.9f);

            // Chat panel.
            UiTheme.DrawPanel(ui, 710f, 82f, 500f, 448f, true);
            _regions.Add(new Region { X = 710f, Y = 82f, W = 500f, H = 448f, OnClick = () => { } });
            ui.Text(Loc.T("mp.chat"), 730f, 96f, UiTheme.Gold, 1.05f, UiTextAlign.Left, true);
            ui.Rect(728f, 120f, 464f, 284f, new Color(10, 13, 16, 255));
            IReadOnlyList<string> chat = lobby.Chat;
            int shown = Math.Min(chat.Count, 16);
            for (int i = 0; i < shown; i++)
            {
                string line = chat[chat.Count - shown + i];
                if (line.Length > 62) line = line.Substring(0, 61) + "...";
                ui.Text(line, 738f, 128f + i * 16f, line.StartsWith("System:", StringComparison.Ordinal) ? UiTheme.Info : UiTheme.Parchment, 0.88f, UiTextAlign.Left, false);
            }

            DrawTextInput(ui, 728f, 418f, 340f, 34f, _game.MultiplayerChatInput.Text, true);
            _regions.Add(new Region { X = 728f, Y = 418f, W = 340f, H = 34f, Tooltip = Loc.T("mp.chat_hint"), CursorIcon = "chat", OnClick = () => { } });
            MenuButton(ui, 1076f, 418f, 116f, 34f, Loc.T("mp.chat_send"), _game.LobbySendChat, "chat", false, true, Loc.T("mp.chat_hint"), 0.85f);
            ui.Text(Loc.T("mp.chat_hint"), 728f, 462f, UiTheme.Muted, 0.82f, UiTextAlign.Left, false);
            List<string> offlineLines = Wrap(Loc.T("mp.offline_note"), 64).ToList();
            for (int i = 0; i < offlineLines.Count && i < 2; i++)
            {
                ui.Text(offlineLines[i], 728f, 482f + i * 13f, UiTheme.Muted, 0.78f, UiTextAlign.Left, false);
            }

            MenuButton(ui, 1014f, 604f, 196f, 36f, Loc.T("mp.leave"), _game.RequestLobbyLeaveRoom, "back", false, true);
            if (!string.IsNullOrEmpty(_game.FrontEndStatus))
            {
                ui.Text(UiTheme.FitText(_game.FrontEndStatus, 760f, 0.93f), 640f, 576f, UiTheme.Gold, 0.93f, UiTextAlign.Center, true);
            }
        }
    }
}
