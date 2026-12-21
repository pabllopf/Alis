//  --------------------------------------------------------------------------
//  File:HudController.FrontEnd.cs
//  Alis: Guerras del Egeo — main menu, campaign, loading, custom, options and credits
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    public sealed partial class HudController
    {
        private int _campaignScroll;

        /// <summary>Draws the active front-end screen (everything outside live gameplay).</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="frame">Per-frame state.</param>
        private void DrawFrontEnd(UiBatch ui, HudFrame frame)
        {
            switch (_game.Screen)
            {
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

        private void DrawOriginalFrame(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            float margin = 18f;
            ui.Rect(margin, margin, w - margin * 2f, 10f, new Color(18, 20, 23, 248));
            ui.Rect(margin, h - margin - 10f, w - margin * 2f, 10f, new Color(18, 20, 23, 248));
            ui.Rect(margin, margin, 10f, h - margin * 2f, new Color(18, 20, 23, 248));
            ui.Rect(w - margin - 10f, margin, 10f, h - margin * 2f, new Color(18, 20, 23, 248));
            ui.Rect(margin + 2f, margin + 2f, w - margin * 2f - 4f, 2f, UiTheme.Bronze);
            ui.Rect(margin + 2f, h - margin - 4f, w - margin * 2f - 4f, 2f, UiTheme.Bronze);
            ui.Rect(margin + 2f, margin + 2f, 2f, h - margin * 2f - 4f, UiTheme.Bronze);
            ui.Rect(w - margin - 4f, margin + 2f, 2f, h - margin * 2f - 4f, UiTheme.Bronze);
            // Corner ornaments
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

        private bool MenuButton(UiBatch ui, float x, float y, float w, float h, string label, Action action, string icon = null, bool active = false, bool enabled = true, string tooltip = null, float scale = 1f)
        {
            bool hovered = _pointerX >= x && _pointerX <= x + w && _pointerY >= y && _pointerY <= y + h;
            UiTheme.DrawButton(ui, x, y, w, h, label, hovered, active, enabled, scale, icon);
            if (enabled)
            {
                _regions.Add(new Region { X = x, Y = y, W = w, H = h, Tooltip = tooltip ?? label, OnClick = action });
            }

            return hovered;
        }

        private bool MenuIconButton(UiBatch ui, float x, float y, float w, float h, string icon, Action action, string tooltip, bool active = false, bool enabled = true)
        {
            bool hovered = _pointerX >= x && _pointerX <= x + w && _pointerY >= y && _pointerY <= y + h;
            UiTheme.DrawIconCell(ui, x, y, w, h, icon, hovered, active, enabled);
            if (enabled)
            {
                _regions.Add(new Region { X = x, Y = y, W = w, H = h, Tooltip = tooltip, OnClick = action });
            }

            return hovered;
        }

        private void BlockRegion(float w, float h, Action onClick = null)
        {
            _regions.Add(new Region { X = 0f, Y = 0f, W = w, H = h, OnClick = onClick ?? (() => { }) });
        }

        // ------------------------------------------------------------------
        // Main menu & profile
        // ------------------------------------------------------------------

        private void DrawMainMenu(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_main.bmp", false);
            // Darken the right side behind the menu panel like the original title screen.
            ui.Rect(w - 440f, 0f, 440f, h, new Color(5, 7, 10, 105));
            ui.Rect(0f, h - 44f, w, 44f, new Color(5, 7, 10, 190));
            ui.Rect(0f, 0f, w, 44f, new Color(5, 7, 10, 120));

            var emblem = UiAssets.Load("ui_emblem.bmp");
            if (emblem != null)
            {
                ui.Image(emblem, 74f, 74f, 112f, 112f);
            }

            ui.Text("ALIS", 198f, 78f, UiTheme.GoldBright, 3f, UiTextAlign.Left, true);
            ui.Text(Loc.T("menu.subtitle").ToUpperInvariant(), 202f, 132f, UiTheme.Parchment, 1f, UiTextAlign.Left, true);
            ui.Text(Loc.T("menu.title_sub"), 200f, 156f, UiTheme.Gold, 1.4f, UiTextAlign.Left, true);
            UiTheme.DrawOrnament(ui, 64f, 210f, 430f, UiTheme.GoldDim);

            // Active profile strip above the menu panel.
            MenuButton(ui, w - 386f, 44f, 330f, 34f, Loc.T("menu.profile_prefix", _game.Profile.ProfileName), _game.ToggleProfilePanel, "hero", false, true, Loc.T("profile.title"));

            UiTheme.DrawPanel(ui, w - 398f, 92f, 356f, 490f);
            ui.Text(Loc.T("menu.campaign"), w - 220f, 104f, UiTheme.Gold, 1.15f, UiTextAlign.Center, false);
            UiTheme.DrawOrnament(ui, w - 370f, 126f, 300f, UiTheme.GoldDim);

            string[] labels =
            {
                Loc.T("menu.single_player"), Loc.T("menu.custom_game"), Loc.T("menu.multiplayer"),
                Loc.T("menu.profile"), Loc.T("menu.load_game"), Loc.T("menu.options"),
                Loc.T("menu.wiki"), Loc.T("menu.credits"), Loc.T("menu.exit")
            };
            string[] icons = { "missions", "soldier", "pop", "hero", "load", "options", "guide", "skill", "exit" };
            Action[] actions =
            {
                _game.OpenCampaignSelect, _game.OpenCustomGame, _game.OpenMultiplayer,
                _game.ToggleProfilePanel, _game.OpenLoadGame, _game.OpenOptions,
                _game.OpenWiki, _game.OpenCredits, _game.ExitGame
            };
            for (int i = 0; i < labels.Length; i++)
            {
                MenuButton(ui, w - 378f, 136f + i * 43f, 316f, 36f, labels[i], actions[i], icons[i], false, true, labels[i], 0.95f);
            }

            // Top-left quick language switch matching the small top-bar buttons.
            MenuButton(ui, 20f, 18f, 96f, 30f, Loc.T("menu.language"), _game.ToggleLanguage, "language", false, true, Loc.T("tip.language"));
            ui.Text(Loc.T("menu.tagline"), 24f, h - 30f, UiTheme.Dim, 1f, UiTextAlign.Left, true);

            if (_game.ProfilePanelVisible)
            {
                DrawProfilePanel(ui, frame);
            }
        }

        private void DrawProfilePanel(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            ui.Rect(0f, 0f, w, h, new Color(4, 6, 8, 165));
            BlockRegion(w, h, _game.ToggleProfilePanel);

            float pw = 590f;
            float ph = 500f;
            float x = (w - pw) * 0.5f;
            float y = (h - ph) * 0.5f;
            UiTheme.DrawPanel(ui, x, y, pw, ph, true);
            _regions.Add(new Region { X = x, Y = y, W = pw, H = ph, OnClick = () => { } });
            ui.Text(Loc.T("profile.title"), x + pw * 0.5f, y + 18f, UiTheme.GoldBright, 1.5f, UiTextAlign.Center, true);
            UiTheme.DrawOrnament(ui, x + 40f, y + 48f, pw - 80f, UiTheme.GoldDim);

            var emblem = UiAssets.Load("ui_emblem.bmp");
            if (emblem != null)
            {
                ui.Image(emblem, x + 42f, y + 72f, 104f, 104f);
            }

            ui.Text(_game.Profile.ProfileName, x + 174f, y + 82f, UiTheme.Gold, 1.5f, UiTextAlign.Left, true);
            ui.Text(Loc.T("profile.local"), x + 174f, y + 110f, UiTheme.Dim, 1f, UiTextAlign.Left, false);
            int completed = _game.Profile.CompletedMissions != null ? _game.Profile.CompletedMissions.Count : 0;
            ui.Text(Loc.T("profile.progress_value", completed, MissionCatalog.Missions.Count), x + 174f, y + 134f, UiTheme.Parchment, 1f, UiTextAlign.Left, false);
            ui.Text(Loc.T("profile.difficulty", Loc.T(FrontEndCatalog.DifficultyKey(_game.Profile.Difficulty))), x + 174f, y + 158f, UiTheme.Parchment, 1f, UiTextAlign.Left, false);
            ui.Text(Loc.T("profile.language", Loc.T("language." + Loc.CurrentCode)), x + 174f, y + 182f, UiTheme.Parchment, 1f, UiTextAlign.Left, false);

            UiTheme.DrawOrnament(ui, x + 40f, y + 234f, pw - 80f, UiTheme.GoldDim);
            ui.Text(Loc.T("profile.progress"), x + 44f, y + 252f, UiTheme.Gold, 1.05f, UiTextAlign.Left, false);
            for (int i = 0; i < MissionCatalog.Missions.Count; i++)
            {
                MissionInfo info = MissionCatalog.Missions[i];
                bool done = _game.Profile.CompletedMissions != null && _game.Profile.CompletedMissions.Contains(info.Id);
                ui.Text((done ? "[OK] " : "[  ] ") + Loc.T(info.Name), x + 60f, y + 266f + i * 14f, done ? UiTheme.Good : UiTheme.Dim, 1f, UiTextAlign.Left, false);
            }

            if (!string.IsNullOrEmpty(_game.FrontEndStatus))
            {
                ui.Text(_game.FrontEndStatus, x + pw * 0.5f, y + ph - 62f, UiTheme.Gold, 1f, UiTextAlign.Center, true);
            }

            MenuButton(ui, x + 44f, y + ph - 44f, 220f, 32f, Loc.T("profile.reset"), _game.ResetProfileProgress, "upgrade", false, true);
            MenuButton(ui, x + pw - 244f, y + ph - 44f, 200f, 32f, Loc.T("profile.back"), _game.ToggleProfilePanel, "back", false, true);
        }

        // ------------------------------------------------------------------
        // Campaign mission selector
        // ------------------------------------------------------------------

        private void DrawCampaignSelect(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);

            CampaignInfo campaign = FrontEndCatalog.Campaigns[_game.SelectedCampaign];
            List<MissionInfo> chain = FrontEndCatalog.MissionsForCampaign(_game.SelectedCampaign);
            float cx = w * 0.5f;
            ui.Text(Loc.T(campaign.Name), cx, 36f, UiTheme.Gold, 1.35f, UiTextAlign.Center, true);
            MenuIconButton(ui, cx - 186f, 34f, 28f, 24f, "arrow_left", () => _game.CycleCampaign(-1), Loc.T("campaign.campaign_prev"));
            MenuIconButton(ui, cx + 158f, 34f, 28f, 24f, "arrow_right", () => _game.CycleCampaign(1), Loc.T("campaign.campaign_next"));

            ui.Text(Loc.T("campaign.select_mission"), 76f, 80f, UiTheme.Parchment, 1f, UiTextAlign.Left, true);
            UiTheme.DrawPanel(ui, 66f, 102f, 424f, 456f, true);
            _regions.Add(new Region { X = 66f, Y = 102f, W = 424f, H = 456f, OnClick = () => { } });

            float rowY = 112f;
            MissionInfo selectedMission = MissionCatalog.Find(_game.SelectedMissionId) ?? (chain.Count > 0 ? chain[0] : MissionCatalog.Missions[0]);
            for (int i = 0; i < chain.Count; i++)
            {
                MissionInfo info = chain[i];
                bool selected = info.Id == _game.SelectedMissionId;
                bool unlocked = MissionCatalog.IsUnlocked(_game.Profile.CompletedMissions, info.Id);
                bool done = _game.Profile.CompletedMissions != null && _game.Profile.CompletedMissions.Contains(info.Id);
                float y = rowY + i * 32f;
                if (selected)
                {
                    ui.Rect(76f, y, 404f, 30f, new Color(64, 78, 92, 238));
                    ui.Rect(76f, y, 404f, 2f, UiTheme.SteelLight);
                    ui.Rect(76f, y + 28f, 404f, 2f, UiTheme.SteelDeep);
                }
                else if (_pointerX >= 76f && _pointerX <= 480f && _pointerY >= y && _pointerY <= y + 30f)
                {
                    ui.Rect(76f, y, 404f, 30f, new Color(42, 50, 58, 210));
                }

                string marker = !unlocked ? Loc.T("campaign.locked") : done ? "[OK]" : "[  ]";
                ui.Text(marker + " " + (i + 1) + ". " + Loc.T(info.Name), 86f, y + 8f,
                    selected ? UiTheme.GoldBright : (unlocked ? UiTheme.Parchment : UiTheme.Muted), 1f, UiTextAlign.Left, selected);
                string missionId = info.Id;
                _regions.Add(new Region { X = 76f, Y = y, W = 404f, H = 30f, Tooltip = Loc.T(info.Name), OnClick = () => _game.SelectCampaignMission(missionId) });
            }

            float descY = rowY + chain.Count * 32f + 12f;
            ui.Rect(88f, descY, 380f, 1f, new Color(70, 66, 56, 180));
            List<string> selectionLines = Wrap(Loc.T(selectedMission.Description), 54).ToList();
            for (int i = 0; i < selectionLines.Count && i < 5; i++)
            {
                ui.Text(selectionLines[i], 88f, descY + 10f + i * 14f, UiTheme.Parchment, 1f, UiTextAlign.Left, false);
            }

            if (!string.IsNullOrEmpty(_game.FrontEndStatus))
            {
                ui.Text(_game.FrontEndStatus, 80f, 532f, UiTheme.Gold, 1f, UiTextAlign.Left, true);
            }

            // Preview illustration.
            UiTheme.DrawPanel(ui, 510f, 102f, 704f, 270f, true);
            _regions.Add(new Region { X = 510f, Y = 102f, W = 704f, H = 270f, OnClick = () => { } });
            var preview = UiAssets.Load(campaign.Art);
            if (preview != null)
            {
                ui.Image(preview, 520f, 112f, 684f, 250f);
            }
            else
            {
                ui.Rect(520f, 112f, 684f, 250f, new Color(36, 32, 25, 255));
            }

            // Story panel with scroll buttons.
            float textX = 524f;
            float textY = 386f;
            float textW = 676f;
            float textH = 174f;
            UiTheme.DrawPanel(ui, 510f, 374f, 704f, 192f, true);
            string intro = Loc.T(campaign.Intro);
            List<string> lines = Wrap(intro, 99).ToList();
            int lineHeight = 13;
            int visibleLines = Math.Max(1, (int) ((textH - 12f) / lineHeight));
            int maxScroll = Math.Max(0, lines.Count - visibleLines);
            _campaignScroll = Math.Clamp(_campaignScroll, 0, maxScroll);
            for (int i = 0; i < visibleLines && _campaignScroll + i < lines.Count; i++)
            {
                ui.Text(lines[_campaignScroll + i], textX, textY + i * lineHeight, UiTheme.Parchment, 1f, UiTextAlign.Left, false);
            }

            float barX = 518f + textW - 16f;
            ui.Rect(barX, 382f, 14f, 170f, new Color(18, 20, 22, 250));
            ui.Rect(barX + 2f, 396f, 10f, 140f, new Color(50, 53, 57, 250));
            float thumbH = maxScroll == 0 ? 140f : Math.Max(22f, 140f * visibleLines / lines.Count);
            float thumbY = 396f + (maxScroll == 0 ? 0f : (140f - thumbH) * _campaignScroll / maxScroll);
            ui.Rect(barX + 2f, thumbY, 10f, thumbH, UiTheme.SteelLight);
            MenuIconButton(ui, barX - 2f, 374f, 18f, 16f, "scroll_up", () =>
            {
                _campaignScroll = Math.Max(0, _campaignScroll - 3);
                _game.Audio?.PlayUi("ui.slider", 0.55f);
            }, Loc.T("tip.equip_prev"), false, maxScroll > 0);
            MenuIconButton(ui, barX - 2f, 538f, 18f, 16f, "scroll_down", () =>
            {
                _campaignScroll = Math.Min(maxScroll, _campaignScroll + 3);
                _game.Audio?.PlayUi("ui.slider", 0.55f);
            }, Loc.T("tip.equip_next"), false, maxScroll > 0);
            _regions.Add(new Region { X = 375f, Y = 166f, W = 28f, H = 24f, Tooltip = Loc.T("wiki.scroll_hint"), OnClick = () => { } });

            // Difficulty selector.
            ui.Text(Loc.T("campaign.select_difficulty"), 84f, 574f, UiTheme.Parchment, 1f, UiTextAlign.Left, true);
            MenuButton(ui, 84f, 596f, 166f, 28f, Loc.T(FrontEndCatalog.DifficultyKey(_game.Profile.Difficulty)), () => _game.CycleDifficulty(1), null, false, true, Loc.T("options.difficulty"));

            // OK / Back buttons.
            MenuButton(ui, 92f, 646f, 248f, 38f, Loc.T("campaign.ok"), _game.ConfirmCampaign, "ok", false, true);
            MenuButton(ui, 398f, 646f, 210f, 38f, Loc.T("campaign.back"), _game.GoBackFromFrontEnd, "back", false, true);
        }

        // ------------------------------------------------------------------
        // Narrative loading screen
        // ------------------------------------------------------------------

        private void DrawLoadingScreen(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            int campaignIndex = _game.CurrentIsSkirmish ? _game.SkirmishFactionIndex : FrontEndCatalog.CampaignIndexForMission(_game.CurrentMissionId);
            CampaignInfo campaign = FrontEndCatalog.Campaigns[campaignIndex];
            var image = UiAssets.Load(campaign.Art);
            if (image != null)
            {
                ui.BackgroundImage(image, 0f, 0f, w, h);
            }
            else
            {
                ui.Rect(0f, 0f, w, h, UiTheme.InkSolid);
            }

            // Left narrative scroll-like panel with dark translucent background.
            float panelX = 118f;
            float panelY = 112f;
            float panelW = 384f;
            float panelH = 430f;
            ui.Rect(panelX, panelY, panelW, panelH, new Color(10, 9, 8, 205));
            ui.Rect(panelX, panelY, panelW, 2f, new Color(118, 98, 66, 240));
            ui.Rect(panelX, panelY + panelH - 2f, panelW, 2f, new Color(42, 36, 28, 240));
            ui.Rect(panelX, panelY, 2f, panelH, new Color(98, 82, 56, 240));
            ui.Rect(panelX + panelW - 2f, panelY, 2f, panelH, new Color(58, 48, 34, 240));
            CampaignDialogue dialogue = _game.Dialogue;
            if (dialogue != null && dialogue.IsActive)
            {
                ui.Text(dialogue.CurrentSpeaker.ToUpperInvariant(), panelX + 14f, panelY + 14f, UiTheme.Gold, 1.05f, UiTextAlign.Left, true);
                UiTheme.DrawOrnament(ui, panelX + 14f, panelY + 36f, panelW - 28f, UiTheme.GoldDim);
                List<string> dialogueLines = Wrap(dialogue.CurrentText, 50).ToList();
                for (int i = 0; i < dialogueLines.Count && i < 17; i++)
                {
                    ui.Text(dialogueLines[i], panelX + 14f, panelY + 48f + i * 14f, UiTheme.Parchment, 1f, UiTextAlign.Left, false);
                }

                IReadOnlyList<string> options = dialogue.CurrentOptions;
                float optionH = 32f;
                float optionY = panelY + panelH - 14f - options.Count * (optionH + 6f);
                for (int i = 0; i < options.Count; i++)
                {
                    int optionIndex = i;
                    MenuButton(ui, panelX + 16f, optionY + i * (optionH + 6f), panelW - 32f, optionH,
                        options[i], () => _game.SelectDialogueOption(optionIndex), i == 0 ? "ok" : "arrow_right", i == 0, true);
                }
            }
            else
            {
                List<string> introLines = Wrap(Loc.T(campaign.Intro), 53).ToList();
                for (int i = 0; i < introLines.Count && i < 29; i++)
                {
                    ui.Text(introLines[i], panelX + 12f, panelY + 12f + i * 13f, UiTheme.Parchment, 1f, UiTextAlign.Left, false);
                }
            }

            // Bottom title strip and progress.
            ui.Rect(0f, h - 132f, w, 132f, new Color(5, 6, 8, 215));
            ui.Rect(0f, h - 132f, w, 2f, UiTheme.Bronze);
            var emblem = UiAssets.Load("ui_emblem.bmp");
            if (emblem != null)
            {
                ui.Image(emblem, w * 0.5f - 192f, h - 112f, 54f, 54f);
            }

            MissionInfo mission = MissionCatalog.Find(_game.CurrentMissionId);
            string loadingTitle = _game.CurrentIsSkirmish ? Loc.T("custom.title") : Loc.T((mission ?? MissionCatalog.Missions[0]).Name);
            ui.Text(loadingTitle, w * 0.5f - 126f, h - 104f, UiTheme.GoldBright, 1.25f, UiTextAlign.Left, true);
            ui.Text(Loc.T("loading.loading"), w * 0.5f - 126f, h - 76f, UiTheme.Dim, 1f, UiTextAlign.Left, false);
            float progress = _game.LoadingDuration > 0f ? Math.Clamp(_game.LoadingTimer / _game.LoadingDuration, 0f, 1f) : 1f;
            UiTheme.DrawBar(ui, w * 0.5f - 126f, h - 52f, 420f, 10f, progress, UiTheme.Gold);

            if (_game.LoadingTimer > 0.7f)
            {
                ui.Text(Loc.T("loading.continue"), w * 0.5f, h - 28f, UiTheme.Gold, 1f, UiTextAlign.Center, true);
            }
        }

        // ------------------------------------------------------------------
        // Custom battle setup
        // ------------------------------------------------------------------

        private void DrawCustomGame(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);
            ui.Text(Loc.T("custom.title"), w * 0.5f, 34f, UiTheme.Gold, 1.35f, UiTextAlign.Center, true);

            ui.Text(Loc.T("custom.select_map"), 86f, 78f, UiTheme.Parchment, 1f, UiTextAlign.Left, true);
            UiTheme.DrawPanel(ui, 72f, 100f, 364f, 302f, true);
            _regions.Add(new Region { X = 72f, Y = 100f, W = 364f, H = 302f, OnClick = () => { } });
            for (int i = 0; i < FrontEndCatalog.Maps.Length; i++)
            {
                CustomMapInfo map = FrontEndCatalog.Maps[i];
                float rowY = 108f + i * 30f;
                bool selected = i == _game.SelectedMap;
                if (selected)
                {
                    ui.Rect(80f, rowY, 348f, 27f, new Color(62, 76, 90, 240));
                    ui.Rect(80f, rowY, 348f, 2f, UiTheme.SteelLight);
                }
                else if (_pointerX >= 80f && _pointerX <= 428f && _pointerY >= rowY && _pointerY <= rowY + 27f)
                {
                    ui.Rect(80f, rowY, 348f, 27f, new Color(42, 50, 58, 210));
                }

                string text = Loc.T("custom.map_row", i + 1, Loc.T(map.Name), map.Players);
                ui.Text(text, 90f, rowY + 7f, selected ? UiTheme.GoldBright : UiTheme.Parchment, 1f, UiTextAlign.Left, true);
                int index = i;
                _regions.Add(new Region { X = 80f, Y = rowY, W = 348f, H = 27f, Tooltip = Loc.T(map.Name), OnClick = () => _game.SelectCustomMap(index) });
            }

            // Player configuration table.
            UiTheme.DrawPanel(ui, 72f, 414f, 364f, 174f, true);
            ui.Text(Loc.T("custom.player"), 82f, 424f, UiTheme.Gold, 1f, UiTextAlign.Left, false);
            ui.Text(Loc.T("custom.race"), 190f, 424f, UiTheme.Gold, 1f, UiTextAlign.Left, false);
            ui.Text(Loc.T("custom.colour"), 268f, 424f, UiTheme.Gold, 1f, UiTextAlign.Left, false);
            ui.Text(Loc.T("custom.team"), 340f, 424f, UiTheme.Gold, 1f, UiTextAlign.Left, false);
            ui.Rect(82f, 440f, 344f, 1f, UiTheme.GoldDim);

            CampaignInfo faction = FrontEndCatalog.Campaigns[_game.CustomFactionIndex];
            Color color = _game.CustomColorIndex == 0 ? new Color(205, 58, 47, 255) : _game.CustomColorIndex == 1 ? new Color(54, 108, 195, 255) : new Color(218, 180, 85, 255);
            MenuButton(ui, 82f, 448f, 104f, 27f, _game.Profile.ProfileName, () => { }, null, false, true);
            MenuButton(ui, 186f, 448f, 82f, 27f, Loc.T(faction.Name).Split(' ')[0], () => _game.CycleCustomFaction(1), null, false, true, Loc.T("custom.race"));
            ui.Rect(274f, 454f, 54f, 15f, color);
            ui.Rect(274f, 454f, 54f, 1f, UiTheme.Parchment);
            _regions.Add(new Region { X = 270f, Y = 448f, W = 62f, H = 27f, Tooltip = Loc.T("custom.colour"), OnClick = _game.CycleCustomColor });
            MenuButton(ui, 336f, 448f, 90f, 27f, Loc.T(_game.CustomTeam == 1 ? "custom.team1" : "custom.team2"), _game.CycleCustomTeam, null, false, true, Loc.T("custom.team"));

            ui.Text("AI", 82f, 486f, UiTheme.Dim, 1f, UiTextAlign.Left, false);
            ui.Text(Loc.T("difficulty." + _game.Profile.Difficulty), 186f, 486f, UiTheme.Dim, 1f, UiTextAlign.Left, false);
            ui.Rect(274f, 488f, 54f, 14f, new Color(74, 84, 96, 255));
            ui.Text(Loc.T(_game.CustomTeam == 1 ? "custom.team2" : "custom.team1"), 336f, 486f, UiTheme.Dim, 1f, UiTextAlign.Left, false);
            MenuButton(ui, 274f, 510f, 112f, 26f, Loc.T(FrontEndCatalog.DifficultyKey(_game.Profile.Difficulty)), () => _game.CycleDifficulty(1), null, false, true, Loc.T("options.difficulty"));

            // Map preview and description.
            UiTheme.DrawPanel(ui, 462f, 100f, 752f, 300f, true);
            _regions.Add(new Region { X = 462f, Y = 100f, W = 752f, H = 300f, OnClick = () => { } });
            CustomMapInfo selectedMap = FrontEndCatalog.Maps[_game.SelectedMap];
            var preview = UiAssets.Load(selectedMap.Art);
            if (preview != null)
            {
                ui.Image(preview, 700f, 116f, 276f, 232f);
            }

            UiTheme.DrawPanel(ui, 462f, 414f, 752f, 174f, true);
            List<string> desc = Wrap(Loc.T(selectedMap.Description), 82).ToList();
            for (int i = 0; i < desc.Count && i < 6; i++)
            {
                ui.Text(desc[i], 478f, 430f + i * 15f, UiTheme.Parchment, 1f, UiTextAlign.Left, false);
            }

            ui.Text(_game.Profile.ProfileName + "  |  " + Loc.T(faction.Name) + "  |  " + Loc.T(FrontEndCatalog.DifficultyKey(_game.Profile.Difficulty)), 480f, 528f, UiTheme.Gold, 1f, UiTextAlign.Left, true);
            MenuButton(ui, 478f, 548f, 190f, 26f, Loc.T("custom.opponents_value", _game.CustomOpponentCount), () => _game.CycleCustomOpponents(1), null, false, true, Loc.T("custom.opponents"));
            MenuButton(ui, 678f, 548f, 190f, 26f, Loc.T("custom.open_slots_value", _game.CustomOpenSlots), () => _game.CycleCustomOpenSlots(1), null, false, true, Loc.T("custom.open_slots"));

            MenuButton(ui, 610f, 646f, 174f, 38f, Loc.T("custom.start"), _game.ConfirmCustomGame, "ok", false, true);
            MenuButton(ui, 802f, 646f, 174f, 38f, Loc.T("custom.back"), _game.GoBackFromFrontEnd, "back", false, true);
        }

        // ------------------------------------------------------------------
        // Options
        // ------------------------------------------------------------------

        private void DrawOptions(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);
            ui.Text(Loc.T("options.title"), w * 0.5f, 34f, UiTheme.Gold, 1.35f, UiTextAlign.Center, true);

            string[] tabs = { Loc.T("options.video"), Loc.T("options.audio"), Loc.T("options.game"), Loc.T("options.controls") };
            for (int i = 0; i < tabs.Length; i++)
            {
                int tab = i;
                MenuButton(ui, 92f + i * 186f, 88f, 176f, 32f, tabs[i], () => _game.SetOptionsTab(tab), i == 0 ? "options" : i == 1 ? "audio" : i == 2 ? "soldier" : "help", _game.OptionsTab == i, true);
            }

            UiTheme.DrawPanel(ui, 80f, 132f, 1120f, 452f, true);
            _regions.Add(new Region { X = 80f, Y = 132f, W = 1120f, H = 452f, OnClick = () => { } });
            float rowX = 122f;
            float rowY = 164f;
            switch (_game.OptionsTab)
            {
                case 0:
                    DrawOptionRow(ui, rowX, rowY, Loc.T("options.quality"), QualityLabel(_game.Profile.Quality), () => _game.CycleQuality(), null);
                    rowY += 62f;
                    DrawOptionSlider(ui, rowX, rowY, Loc.T("options.brightness"), _game.Profile.Brightness.ToString("0.00"), () => _game.AdjustBrightness(-0.05f), () => _game.AdjustBrightness(0.05f));
                    rowY += 62f;
                    DrawOptionSlider(ui, rowX, rowY, Loc.T("options.pan_speed"), _game.Profile.CameraPanSpeed.ToString("0.00") + "x", () => _game.AdjustCameraPanSpeed(-0.05f), () => _game.AdjustCameraPanSpeed(0.05f));
                    rowY += 62f;
                    DrawOptionSlider(ui, rowX, rowY, Loc.T("options.ui_scale"), _game.Profile.UiScale.ToString("0.00") + "x", () => _game.AdjustUiScale(-0.05f), () => _game.AdjustUiScale(0.05f), (_game.Profile.UiScale - 0.8f) / 0.5f);
                    rowY += 70f;
                    foreach (string line in Wrap(Loc.T("options.video_note"), 96).ToList())
                    {
                        ui.Text(line, rowX, rowY, UiTheme.Dim, 1f, UiTextAlign.Left, false);
                        rowY += 15f;
                    }

                    break;
                case 1:
                    DrawAudioTab(ui, rowX, 152f);
                    break;
                case 2:
                    DrawOptionRow(ui, rowX, rowY, Loc.T("options.difficulty"), Loc.T(FrontEndCatalog.DifficultyKey(_game.Profile.Difficulty)), () => _game.CycleDifficulty(1), null);
                    rowY += 62f;
                    DrawOptionRow(ui, rowX, rowY, Loc.T("options.language"), Loc.T("language." + Loc.CurrentCode), _game.ToggleLanguage, null);
                    rowY += 62f;
                    DrawOptionRow(ui, rowX, rowY, Loc.T("options.health_bars"), Loc.T(_game.Profile.AlwaysShowHealthBars ? "options.on" : "options.off"), _game.ToggleHealthBars, null);
                    rowY += 62f;
                    DrawOptionRow(ui, rowX, rowY, Loc.T("options.tutorial_hints"), Loc.T(_game.Profile.ShowTutorialHints ? "options.on" : "options.off"), _game.ToggleTutorialHints, null);
                    rowY += 62f;
                    DrawOptionRow(ui, rowX, rowY, Loc.T("options.autosave"), Loc.T(_game.Profile.AutoSaveOnVictory ? "options.on" : "options.off"), _game.ToggleAutoSaveOnVictory, null);
                    rowY += 62f;
                    DrawOptionRow(ui, rowX, rowY, Loc.T("options.pause_focus"), Loc.T(_game.Profile.PauseOnFocusLost ? "options.on" : "options.off"), _game.TogglePauseOnFocusLost, null);
                    break;
                default:
                    int half = (KeyBindingCatalog.Actions.Length + 1) / 2;
                    for (int i = 0; i < KeyBindingCatalog.Actions.Length; i++)
                    {
                        int column = i / half;
                        int row = i % half;
                        DrawKeyBindingRow(ui, rowX + column * 520f, 146f + row * 34f, KeyBindingCatalog.Actions[i]);
                    }

                    ui.Text(Loc.T("options.controls_remap"), rowX, 512f, UiTheme.Dim, 1f, UiTextAlign.Left, false);
                    break;
            }

            if (!string.IsNullOrEmpty(_game.FrontEndStatus))
            {
                ui.Text(_game.FrontEndStatus, 96f, 598f, UiTheme.Gold, 1f, UiTextAlign.Left, true);
            }

            MenuButton(ui, 96f, 630f, 230f, 34f, Loc.T("options.reset"), _game.ResetOptions, "upgrade", false, true);
            MenuButton(ui, 986f, 630f, 196f, 34f, Loc.T("options.back"), _game.GoBackFromFrontEnd, "back", false, true);
        }

        private static string QualityLabel(string quality)
        {
            switch (quality)
            {
                case "low": return Loc.T("options.quality_low");
                case "medium": return Loc.T("options.quality_medium");
                default: return Loc.T("options.quality_high");
            }
        }

        private void DrawAudioTab(UiBatch ui, float x, float y)
        {
            float colW = 440f;
            float col2 = x + 508f;
            DrawAudioSlider(ui, x, y, colW, Loc.T("options.master"), (int) MathF.Round(_game.Profile.MasterVolume * 100f) + "%",
                () => _game.AdjustMasterVolume(-0.1f), () => _game.AdjustMasterVolume(0.1f), _game.Profile.MasterVolume);
            DrawAudioSlider(ui, x, y + 42f, colW, Loc.T("options.music"), (int) MathF.Round(_game.Profile.MusicVolume * 100f) + "%",
                () => _game.AdjustMusicVolume(-0.1f), () => _game.AdjustMusicVolume(0.1f), _game.Profile.MusicVolume);
            DrawAudioSlider(ui, x, y + 84f, colW, Loc.T("options.ambience"), (int) MathF.Round(_game.Profile.AmbienceVolume * 100f) + "%",
                () => _game.AdjustAmbienceVolume(-0.1f), () => _game.AdjustAmbienceVolume(0.1f), _game.Profile.AmbienceVolume);
            DrawAudioSlider(ui, x, y + 126f, colW, Loc.T("options.sfx"), (int) MathF.Round(_game.Profile.SfxVolume * 100f) + "%",
                () => _game.AdjustSfxVolume(-0.1f), () => _game.AdjustSfxVolume(0.1f), _game.Profile.SfxVolume);
            DrawAudioSlider(ui, x, y + 168f, colW, Loc.T("options.voices"), (int) MathF.Round(_game.Profile.VoicesVolume * 100f) + "%",
                () => _game.AdjustVoicesVolume(-0.1f), () => _game.AdjustVoicesVolume(0.1f), _game.Profile.VoicesVolume);

            string[] muteKeys = { "options.mute", "options.music_mute", "options.ambience_mute", "options.sfx_mute", "options.voices_mute" };
            bool[] muteFlags = { _game.Profile.Muted, _game.Profile.MusicMuted, _game.Profile.AmbienceMuted, _game.Profile.SfxMuted, _game.Profile.VoicesMuted };
            Action[] muteActions = { _game.ToggleMute, _game.ToggleMusicMute, _game.ToggleAmbienceMute, _game.ToggleSfxMute, _game.ToggleVoicesMute };
            for (int i = 0; i < muteKeys.Length; i++)
            {
                float ry = y + i * 42f;
                string key = muteKeys[i];
                bool active = muteFlags[i];
                Action action = muteActions[i];
                ui.Text(Loc.T(key), col2, ry + 6f, active ? UiTheme.Danger : UiTheme.Parchment, 1f, UiTextAlign.Left, true);
                MenuButton(ui, col2 + 248f, ry, 180f, 28f, Loc.T(active ? "options.on" : "options.off"), action, active ? "mute" : "sound", active, true);
            }

            int line = 0;
            foreach (string wrapped in Wrap(Loc.T("options.audio_note"), 128).ToList())
            {
                if (line >= 3) break;
                ui.Text(wrapped, x, y + 226f + line * 14f, UiTheme.Dim, 1f, UiTextAlign.Left, false);
                line++;
            }

            MenuButton(ui, x, y + 288f, 250f, 32f, Loc.T("options.test_audio"), _game.TestAudioPreview, "sound", false, true, Loc.T("options.test_audio"));
        }

        private void DrawAudioSlider(UiBatch ui, float x, float y, float width, string label, string value, Action lower, Action higher, float fraction)
        {
            ui.Text(label, x, y + 5f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, true);
            MenuIconButton(ui, x + width - 168f, y, 28f, 28f, "arrow_left", lower, Loc.T("tip.equip_prev"));
            UiTheme.DrawBar(ui, x + width - 136f, y + 10f, 76f, 8f, Math.Clamp(fraction, 0f, 1f), UiTheme.Gold);
            ui.Text(value, x + width - 44f, y + 5f, UiTheme.GoldBright, 0.9f, UiTextAlign.Center, true);
            MenuIconButton(ui, x + width - 30f, y, 28f, 28f, "arrow_right", higher, Loc.T("tip.equip_next"));
        }

        private void DrawKeyBindingRow(UiBatch ui, float x, float y, string action)
        {
            ui.Text(Loc.T("controls." + action), x, y + 6f, UiTheme.Parchment, 0.95f, UiTextAlign.Left, false);
            MenuButton(ui, x + 292f, y, 150f, 26f, KeyBindingCatalog.Label(_game.GetKeyBinding(action)), () => _game.CycleKeyBinding(action), "keys", false, true, Loc.T("options.controls_remap"));
        }

        private void DrawOptionRow(UiBatch ui, float x, float y, string label, string value, Action cycle, string icon)
        {
            ui.Text(label, x, y + 9f, UiTheme.Parchment, 1.1f, UiTextAlign.Left, true);
            MenuButton(ui, x + 420f, y, 230f, 34f, value, cycle, icon ?? "arrow_right", false, true);
            UiTheme.DrawOrnament(ui, x, y + 46f, 980f, new Color(86, 76, 56, 180));
        }

        private void DrawOptionSlider(UiBatch ui, float x, float y, string label, string value, Action lower, Action higher, float fraction = -1f)
        {
            ui.Text(label, x, y + 9f, UiTheme.Parchment, 1.1f, UiTextAlign.Left, true);
            MenuIconButton(ui, x + 390f, y, 34f, 34f, "arrow_left", lower, Loc.T("tip.equip_prev"));
            if (fraction >= 0f)
            {
                UiTheme.DrawBar(ui, x + 434f, y + 12f, 130f, 10f, fraction, UiTheme.Gold);
            }

            ui.Text(value, x + 512f, y + 9f, UiTheme.GoldBright, 1.1f, UiTextAlign.Center, true);
            MenuIconButton(ui, x + 566f, y, 34f, 34f, "arrow_right", higher, Loc.T("tip.equip_next"));
            UiTheme.DrawOrnament(ui, x, y + 46f, 980f, new Color(86, 76, 56, 180));
        }

        // ------------------------------------------------------------------
        // Load, credits, multiplayer
        // ------------------------------------------------------------------

        private void DrawLoadGame(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);
            ui.Text(Loc.T("load.title"), w * 0.5f, 34f, UiTheme.Gold, 1.35f, UiTextAlign.Center, true);

            UiTheme.DrawPanel(ui, 86f, 94f, 810f, 500f, true);
            _regions.Add(new Region { X = 86f, Y = 94f, W = 810f, H = 500f, OnClick = () => { } });
            for (int i = 0; i < 6; i++)
            {
                int slot = i + 1;
                float rowY = 114f + i * 76f;
                Persistence.SaveSlotInfo slotInfo = Persistence.SaveStore.SlotInfo(slot);
                ui.Rect(106f, rowY, 770f, 64f, new Color(26, 30, 34, 232));
                ui.Rect(106f, rowY, 770f, 1f, new Color(92, 82, 62, 220));
                MissionInfo slotMission = slotInfo.Exists && !slotInfo.IsSkirmish ? MissionCatalog.Find(slotInfo.MissionId) : null;
                string title = slotInfo.Exists ? (slotInfo.IsSkirmish ? Loc.T("custom.title") : Loc.T((slotMission ?? MissionCatalog.Missions[0]).Name)) : Loc.T("load.empty");
                ui.Text(Loc.T("load.slot", slot), 126f, rowY + 10f, UiTheme.Gold, 1.1f, UiTextAlign.Left, true);
                ui.Text(slotInfo.Exists ? title + "  |  " + FormatTime(slotInfo.WorldTime) + "  |  " + slotInfo.SimHash : Loc.T("load.empty"),
                    126f, rowY + 32f, slotInfo.Exists ? UiTheme.Parchment : UiTheme.Muted, 1f, UiTextAlign.Left, false);
                MenuButton(ui, 650f, rowY + 16f, 96f, 30f, Loc.T("load.load"), () => _game.LoadGameSlot(slot), "load", false, slotInfo.Exists);
                MenuButton(ui, 754f, rowY + 16f, 104f, 30f, Loc.T("load.delete"), () => _game.DeleteSaveSlot(slot), "cross", false, slotInfo.Exists);
            }

            UiTheme.DrawPanel(ui, 920f, 94f, 280f, 250f, true);
            List<string> note = Wrap(Loc.T("load.note"), 37).ToList();
            for (int i = 0; i < note.Count; i++)
            {
                ui.Text(note[i], 938f, 118f + i * 16f, UiTheme.Dim, 1f, UiTextAlign.Left, false);
            }

            MenuButton(ui, 986f, 630f, 196f, 34f, Loc.T("load.back"), _game.GoBackFromFrontEnd, "back", false, true);
        }

        private void DrawCredits(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);
            ui.Text(Loc.T("credits.title"), w * 0.5f, 34f, UiTheme.Gold, 1.35f, UiTextAlign.Center, true);
            UiTheme.DrawPanel(ui, 240f, 96f, 800f, 512f, true);
            float y = 126f;
            foreach (string raw in Loc.T("credits.body").Split('\n'))
            {
                bool header = raw.StartsWith("ALIS", StringComparison.Ordinal);
                foreach (string line in Wrap(raw, 90).ToList())
                {
                    ui.Text(line, w * 0.5f, y, header ? UiTheme.GoldBright : UiTheme.Parchment, header ? 1.25f : 1f, UiTextAlign.Center, header);
                    y += header ? 23f : 17f;
                }

                y += 4f;
            }

            MenuButton(ui, w * 0.5f - 100f, 636f, 200f, 36f, Loc.T("credits.back"), _game.GoBackFromFrontEnd, "back", false, true);
        }

        private void DrawMultiplayer(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp");
            DrawOriginalFrame(ui, frame);
            ui.Text(Loc.T("mp.title"), w * 0.5f, 34f, UiTheme.Gold, 1.35f, UiTextAlign.Center, true);
            UiTheme.DrawPanel(ui, 92f, 98f, 1080f, 500f, true);
            ui.Text(Loc.T("mp.lobby"), 122f, 124f, UiTheme.Gold, 1.2f, UiTextAlign.Left, true);
            for (int i = 0; i < 6; i++)
            {
                float rowY = 162f + i * 58f;
                ui.Rect(122f, rowY, 460f, 46f, new Color(28, 32, 36, 235));
                ui.Rect(122f, rowY, 460f, 1f, new Color(92, 82, 62, 220));
                ui.Text(i == 0 ? _game.Profile.ProfileName + "  |  Lacedaemonians" : Loc.T("load.empty"), 136f, rowY + 14f, i == 0 ? UiTheme.Parchment : UiTheme.Muted, 1f, UiTextAlign.Left, false);
            }

            ui.Text(Loc.T("mp.chat"), 660f, 124f, UiTheme.Gold, 1.2f, UiTextAlign.Left, true);
            ui.Rect(660f, 156f, 470f, 238f, new Color(14, 17, 20, 235));
            ui.Rect(660f, 408f, 380f, 34f, new Color(28, 32, 36, 235));
            ui.Text("...", 674f, 416f, UiTheme.Muted, 1f, UiTextAlign.Left, false);
            MenuButton(ui, 1050f, 408f, 80f, 34f, Loc.T("mp.join"), () => { }, "arrow_right", false, false);
            MenuButton(ui, 122f, 474f, 210f, 36f, Loc.T("mp.create"), () => { }, "ok", false, false);
            MenuButton(ui, 348f, 474f, 210f, 36f, Loc.T("mp.join"), () => { }, "arrow_right", false, false);
            List<string> note = Wrap(Loc.T("mp.note"), 88).ToList();
            for (int i = 0; i < note.Count; i++)
            {
                ui.Text(note[i], 122f, 532f + i * 16f, UiTheme.Dim, 1f, UiTextAlign.Left, false);
            }

            MenuButton(ui, 956f, 630f, 200f, 34f, Loc.T("mp.back"), _game.GoBackFromFrontEnd, "back", false, true);
        }
    }
}
