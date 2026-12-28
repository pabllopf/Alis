// --------------------------------------------------------------------------
//  File:RopeDirector.UI.cs
//  Alis: ROPEBOUND - Physics Adventure - menus, HUD, level select and Physics Lab UI
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.RopePhysics
{
    public sealed partial class RopeDirector
    {
        private static readonly Color PanelDark = new Color(10, 14, 22, 238);
        private static readonly Color PanelMid = new Color(22, 28, 42, 236);
        private static readonly Color BorderGold = new Color(208, 176, 104, 225);
        private static readonly Color GoldText = new Color(255, 228, 156, 255);
        private static readonly Color DimText = new Color(176, 188, 210, 255);
        private static readonly Color GoodGreen = new Color(132, 232, 156, 255);
        private static readonly Color BadRed = new Color(255, 110, 110, 255);
        private static readonly Color BlueText = new Color(140, 214, 250, 255);
        private static readonly Color VioletText = new Color(202, 170, 255, 255);

        /// <summary>Draws the active screen.</summary>
        /// <param name="ui">Batch.</param>
        /// <param name="viewport">Viewport.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            switch (_game.Screen)
            {
                case RopeScreen.MainMenu:
                    DrawMainMenu(ui);
                    break;
                case RopeScreen.LevelSelect:
                    DrawLevelSelect(ui);
                    break;
                case RopeScreen.Options:
                    DrawOptionsScreen(ui);
                    break;
                case RopeScreen.Playing:
                    DrawWorldScreen(ui);
                    DrawHud(ui);
                    DrawInteractionPrompt(ui);
                    DrawToastAndBanner(ui);
                    if (_game.DebugEnabled)
                    {
                        DrawDebugToggles(ui);
                    }

                    break;
                case RopeScreen.PhysicsLab:
                    DrawWorldScreen(ui);
                    DrawLabUi(ui);
                    DrawToastAndBanner(ui);
                    if (_game.DebugEnabled)
                    {
                        DrawDebugToggles(ui);
                    }

                    break;
                case RopeScreen.Paused:
                    DrawWorldScreen(ui);
                    DrawPauseOverlay(ui);
                    break;
                case RopeScreen.Victory:
                    DrawWorldScreen(ui);
                    DrawVictoryOverlay(ui);
                    break;
            }

            if (_hurtFlash > 0f)
            {
                ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight,
                    new Color(220, 42, 54, (int) Math.Min(105f, _hurtFlash * 320f)));
            }

            if (_pickupFlash > 0f)
            {
                ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight,
                    new Color(255, 224, 138, (int) Math.Min(58f, _pickupFlash * 180f)));
            }
        }

        private void DrawMainMenu(UiBatch ui)
        {
            Image background = GetImage("UI/bg_title.bmp");
            if (background != null)
            {
                float drift = (float) Math.Sin(_time * 0.25f) * 3f;
                ui.BackgroundImage(background, -3f + drift * 0.4f, -2f, RopeConfig.DesignWidth + 6f,
                    RopeConfig.DesignHeight + 4f);
            }
            else
            {
                ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight, new Color(16, 22, 36, 255));
            }

            ui.Rect(0f, 0f, RopeConfig.DesignWidth, 118f, new Color(4, 8, 16, 105));
            ui.Rect(0f, RopeConfig.DesignHeight - 42f, RopeConfig.DesignWidth, 42f, new Color(4, 8, 16, 170));
            // Animated floating dust/firefly motes over the panorama.
            for (int i = 0; i < 18; i++)
            {
                float fx = 24f + (i * 79 % 380);
                float fy = 100f + (i * 53 % 210) + (float) Math.Sin(_time * (0.7f + i * 0.05f) + i) * 7f;
                fx += (float) Math.Sin(_time * 0.5f + i * 1.2f) * 10f;
                int alpha = 70 + (int) (120f * (0.5f + 0.5f * Math.Sin(_time * 1.8f + i)));
                ui.Rect(fx, fy, 2f, 2f, new Color(255, 236, 164, alpha));
            }

            float titleX = 196f;
            ui.Text("ROPEBOUND", titleX, 24f, new Color(255, 242, 196, 255), 2.65f, UiTextAlign.Center);
            ui.Text("PHYSICS ADVENTURE", titleX, 82f, new Color(150, 224, 186, 255), 0.88f, UiTextAlign.Center);
            ui.Rect(titleX - 126f, 98f, 252f, 2f, new Color(208, 176, 104, 165));
            ui.Text("SWING  •  CLIMB  •  SOLVE  •  SURVIVE THE PHYSICS", titleX, 103f,
                new Color(206, 218, 236, 235), 0.48f, UiTextAlign.Center);

            // Decorative simulated rope curve framing the title.
            Vector2F prev = new Vector2F(22f, 150f);
            for (int i = 1; i <= 26; i++)
            {
                float t = i / 26f;
                float x = 22f + t * 330f;
                float y = 150f + (float) Math.Sin(t * Math.PI * 3f) * 6f * (1f - t * 0.35f) + t * 10f;
                ui.Line(prev.X, prev.Y, x, y, 2f, new Color(148, 112, 74, 140));
                prev = new Vector2F(x, y);
            }

            // Draw menu manually to control panel sizes.
            float cx = RopeUiLayout.MenuCenterX(RopeScreen.MainMenu);
            float top = RopeUiLayout.MenuTopY(RopeScreen.MainMenu);
            UiMenu menu = _game.MainMenu;
            float panelH = menu.GetPanelHeight(RopeUiLayout.MenuItemHeight, RopeUiLayout.MenuSpacing,
                RopeUiLayout.MenuTitleHeight);
            ui.Panel(cx - RopeUiLayout.MenuWidth * 0.5f, top, RopeUiLayout.MenuWidth, panelH,
                new Color(10, 14, 22, 236), BorderGold, 2f);
            ui.Text("MAIN MENU", cx, top + 6f, GoldText, 1.35f, UiTextAlign.Center);
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect item = UiMenu.GetItemRect(i, cx, top, RopeUiLayout.MenuWidth, RopeUiLayout.MenuItemHeight,
                    RopeUiLayout.MenuSpacing, RopeUiLayout.MenuTitleHeight);
                bool selected = menu.SelectedIndex == i;
                ui.Panel(item.X, item.Y, item.Width, item.Height,
                    selected ? new Color(44, 52, 72, 242) : new Color(18, 22, 32, 232),
                    selected ? GoldText : new Color(112, 120, 140, 180), selected ? 1.8f : 1f);
                ui.Text(menu.Items[i], cx, item.Y + 7f, selected ? new Color(255, 246, 218, 255) : DimText, 0.62f,
                    UiTextAlign.Center);
            }

            ui.Text("A/D MOVE   SPACE JUMP   E INTERACT / GRAB ROPE   F3 DEBUG", 320f, 324f,
                new Color(226, 236, 250, 230), 0.53f, UiTextAlign.Center);
            ui.Text("ROPEBOUND  •  8 PHYSICS PUZZLES  •  PHYSICS LAB SANDBOX  •  ALIS", 320f, 342f,
                new Color(156, 176, 204, 220), 0.42f, UiTextAlign.Center);
            DrawNotice(ui, 282f);
        }

        private void DrawLevelSelect(UiBatch ui)
        {
            DrawMenuBackdrop(ui);
            ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight, new Color(5, 9, 16, 120));
            ui.Text("LEVEL SELECT", 320f, 14f, GoldText, 1.65f, UiTextAlign.Center);
            ui.Text("CHOOSE A PHYSICS PUZZLE   •   COMPLETE LEVELS TO UNLOCK THE NEXT", 320f, 44f,
                new Color(194, 210, 234, 235), 0.44f, UiTextAlign.Center);
            for (int i = 0; i < RopeConfig.LevelCount; i++)
            {
                LevelDefinition def = LevelCatalog.Get(i);
                RopeUiRect card = RopeUiLayout.LevelCard(i);
                bool selected = _game.LevelSelectIndex == i;
                bool unlocked = _game.Progress.IsUnlocked(i);
                bool completed = _game.Progress.IsCompleted(i);
                Color fill = selected ? new Color(36, 46, 66, 246) : new Color(12, 18, 28, 238);
                if (!unlocked)
                {
                    fill = new Color(10, 12, 18, 232);
                }

                if (completed && !selected)
                {
                    fill = new Color(18, 30, 34, 240);
                }

                Color border = selected ? GoldText : completed ? new Color(118, 204, 150, 210) :
                    unlocked ? new Color(118, 128, 152, 190) : new Color(70, 74, 90, 170);
                ui.Panel(card.X, card.Y, card.Width, card.Height, fill, border, selected ? 2f : 1.2f);
                ui.Text((i + 1).ToString("00", CultureInfo.InvariantCulture), card.X + 8f, card.Y + 6f,
                    unlocked ? GoldText : new Color(108, 112, 128, 220), 0.64f);
                ui.Text(def.Theme.ToString().ToUpperInvariant(), card.X + card.Width - 6f, card.Y + 10f,
                    unlocked ? new Color(176, 194, 222, 220) : new Color(96, 100, 118, 200), 0.3f,
                    UiTextAlign.Right);
                ui.Text(Fit(def.Name, 17), card.X + 8f, card.Y + 36f, unlocked ? new Color(246, 238, 214, 255) :
                    new Color(120, 122, 136, 220), 0.42f);
                ui.Text(Fit(def.Subtitle, 17), card.X + 8f, card.Y + 51f,
                    unlocked ? new Color(150, 186, 220, 235) : new Color(94, 98, 114, 200), 0.32f);
                ui.Line(card.X + 8f, card.Y + 68f, card.Right - 8f, card.Y + 68f, 1f,
                    new Color(120, 126, 146, 110));
                if (!unlocked)
                {
                    Image lockIcon = GetImage("UI/icon_lock.bmp");
                    if (lockIcon != null)
                    {
                        ui.ImageRegion(lockIcon, card.X + 8f, card.Y + 78f, 12f, 12f, 0f, 0f, lockIcon.Width,
                            lockIcon.Height);
                    }

                    ui.Text("LOCKED", card.X + 25f, card.Y + 80f, new Color(142, 142, 160, 225), 0.38f);
                }
                else if (completed)
                {
                    Image checkIcon = GetImage("UI/icon_check.bmp");
                    if (checkIcon != null)
                    {
                        ui.ImageRegion(checkIcon, card.X + 8f, card.Y + 77f, 13f, 13f, 0f, 0f, checkIcon.Width,
                            checkIcon.Height);
                    }

                    ui.Text("CLEARED  " + FormatTime(_game.Progress.GetBestTime(i)), card.X + 8f, card.Y + 92f,
                        new Color(152, 230, 174, 240), 0.32f);
                    ui.Text("A" + _game.Progress.GetBestAttempts(i).ToString(CultureInfo.InvariantCulture),
                        card.Right - 8f, card.Y + 92f, new Color(176, 204, 226, 230), 0.32f, UiTextAlign.Right);
                }
                else
                {
                    ui.Text("READY TO PLAY", card.X + 8f, card.Y + 80f, new Color(196, 218, 244, 235), 0.36f);
                }
            }

            if (_game.NoticeTimer > 0f)
            {
                float fade = Math.Min(1f, _game.NoticeTimer / 0.3f);
                ui.Panel(210f, 310f, 220f, 16f, new Color(18, 10, 12, (int) (210f * fade)),
                    new Color(220, 116, 96, (int) (190f * fade)), 1f);
                ui.Text(_game.NoticeText, 320f, 313f, new Color(255, 214, 190, (int) (255f * fade)), 0.44f,
                    UiTextAlign.Center);
            }

            ui.Text("ARROWS SELECT   ENTER PLAY   ESC BACK   CLICK A LEVEL CARD", 320f, 340f,
                new Color(214, 226, 244, 235), 0.48f, UiTextAlign.Center);
        }

        private void DrawOptionsScreen(UiBatch ui)
        {
            DrawMenuBackdrop(ui);
            ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight, new Color(6, 8, 16, 135));
            RopeUiRect panel = RopeUiLayout.OptionsPanel;
            ui.Panel(panel.X, panel.Y, panel.Width, panel.Height, new Color(10, 14, 22, 244), BorderGold, 2f);
            ui.Text("OPTIONS", 320f, 70f, GoldText, 1.45f, UiTextAlign.Center);
            ui.Text("AUDIO & PRESENTATION", 320f, 96f, new Color(184, 198, 222, 235), 0.42f, UiTextAlign.Center);
            string[] labels = { "MASTER VOLUME", "MUSIC VOLUME", "SFX VOLUME", "SCREEN SHAKE" };
            for (int row = 0; row < 4; row++)
            {
                RopeUiRect rect = RopeUiLayout.OptionRow(row);
                bool selected = _game.OptionsRowIndex == row;
                ui.Panel(rect.X, rect.Y, rect.Width, rect.Height,
                    selected ? new Color(42, 48, 68, 238) : new Color(16, 20, 30, 228),
                    selected ? GoldText : new Color(112, 118, 140, 180), selected ? 1.8f : 1f);
                ui.Text(labels[row], 180f, rect.Y + 8f, selected ? new Color(255, 246, 220, 255) : DimText, 0.48f);
                if (row <= 2)
                {
                    float volume = _game.Settings.GetVolume(row);
                    float barX = 252f;
                    float barW = 144f;
                    float barY = rect.Y + 8f;
                    ui.Rect(barX, barY, barW, 10f, new Color(24, 26, 38, 255));
                    ui.Rect(barX, barY, barW * volume, 10f, row == 0 ? GoldText : row == 1 ? BlueText :
                        new Color(236, 146, 104, 255));
                    ui.Outline(barX, barY, barW, 10f, 1f, new Color(220, 226, 242, 150));
                    ui.Text(((int) Math.Round(volume * 100f)).ToString(CultureInfo.InvariantCulture) + "%", 442f,
                        rect.Y + 10f, new Color(240, 244, 252, 255), 0.38f, UiTextAlign.Center);
                }
                else
                {
                    ui.Text(_game.Settings.ScreenShake ? "ON" : "OFF", 442f, rect.Y + 8f,
                        _game.Settings.ScreenShake ? GoodGreen : BadRed, 0.48f, UiTextAlign.Center);
                }

                DrawButton(ui, RopeUiLayout.OptionMinus(row), "-", true, false,
                    RopeUiLayout.OptionMinus(row).Contains(_mouseX, _mouseY), GoldText, 0.52f);
                DrawButton(ui, RopeUiLayout.OptionPlus(row), "+", true, false,
                    RopeUiLayout.OptionPlus(row).Contains(_mouseX, _mouseY), GoldText, 0.52f);
            }

            bool backSelected = _game.OptionsRowIndex == 4;
            DrawButton(ui, RopeUiLayout.OptionsBackButton, "BACK", true, backSelected,
                RopeUiLayout.OptionsBackButton.Contains(_mouseX, _mouseY),
                backSelected ? new Color(255, 246, 214, 255) : DimText, 0.56f);
            ui.Text("ARROWS SELECT / ADJUST   ENTER CONFIRM   ESC BACK", 320f, 280f,
                new Color(170, 188, 214, 235), 0.42f, UiTextAlign.Center);
        }

        private void DrawMenuBackdrop(UiBatch ui)
        {
            Image background = GetImage("UI/bg_title.bmp");
            if (background != null)
            {
                ui.BackgroundImage(background, -2f, -2f, RopeConfig.DesignWidth + 4f,
                    RopeConfig.DesignHeight + 4f);
            }
            else
            {
                ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight, new Color(14, 20, 34, 255));
            }
        }

        private void DrawHud(UiBatch ui)
        {
            LevelRuntime level = _game.CurrentLevel;
            PlayerController p = _game.Player;
            if (level == null || p == null)
            {
                return;
            }

            // Top-left: level, time, attempts, state.
            ui.Panel(6f, 5f, 252f, 46f, PanelDark, new Color(170, 142, 90, 210), 1.3f);
            ui.Text("LEVEL " + (level.Index + 1).ToString("00", CultureInfo.InvariantCulture) + "  " + level.Name, 12f, 9f,
                GoldText, 0.44f);
            ui.Text("TIME " + FormatTime(_game.LevelTime) + "   ATTEMPTS " + _game.Attempts + "   DEATHS " +
                    _game.Deaths, 12f, 21f, new Color(220, 232, 248, 250), 0.38f);
            ui.Text("STATE " + p.State.ToString().ToUpperInvariant() + "   HP " + p.Health + "/" + p.MaxHealth +
                    "   ROPES " + _game.RopeGrabs + "   PUSH " + _game.Pushes, 12f, 33f,
                p.IsDead ? BadRed : new Color(176, 224, 202, 245), 0.36f);

            // Top-right: puzzle status + controls.
            ui.Panel(422f, 5f, 212f, 36f, PanelDark, new Color(128, 160, 196, 205), 1.2f);
            ui.Text(_game.PuzzleSolved ? "PUZZLE SOLVED" : "PUZZLE: " + level.Definition.Puzzle.ToString().ToUpperInvariant(),
                428f, 9f, _game.PuzzleSolved ? GoodGreen : VioletText, 0.42f);
            ui.Text("E INTERACT   SPACE JUMP   ESC PAUSE   F3 DEBUG", 428f, 23f,
                new Color(164, 182, 208, 230), 0.32f);
            ui.Text("A/D MOVE   SHIFT RUN   ROPE GRIP WITH E", 8f, 349f,
                new Color(170, 188, 212, 210), 0.34f);

            if (_game.Player != null && _game.Player.InvulnerableTimer > 0f && !_game.Player.IsDead)
            {
                float ratio = Vec.Clamp(_game.Player.InvulnerableTimer / RopeConfig.InvulnerableTime, 0f, 1f);
                ui.Rect(10f, 53f, 72f * ratio, 3f, new Color(180, 240, 210, 190));
            }
        }

        private void DrawInteractionPrompt(UiBatch ui)
        {
            string prompt = _game.InteractionPrompt;
            if (string.IsNullOrEmpty(prompt))
            {
                return;
            }

            float width = Math.Min(388f, 28f + prompt.Length * 4.1f);
            ui.Panel(320f - width * 0.5f, 294f, width, 18f, new Color(10, 12, 18, 226),
                new Color(206, 178, 112, 205), 1.1f);
            ui.Text(prompt, 320f, 298f, new Color(255, 240, 206, 255), 0.44f, UiTextAlign.Center);
        }

        private void DrawToastAndBanner(UiBatch ui)
        {
            if (_game.BannerTimer > 0f && !string.IsNullOrEmpty(_game.BannerText))
            {
                float fade = Math.Min(1f, _game.BannerTimer / 0.35f);
                float w = Math.Min(520f, 30f + _game.BannerText.Length * 3.8f);
                ui.Panel(320f - w * 0.5f, 54f, w, 20f, new Color(8, 10, 18, (int) (218f * fade)),
                    new Color(208, 176, 104, (int) (200f * fade)), 1.3f);
                ui.Text(_game.BannerText, 320f, 58f, new Color(255, 242, 204, (int) (255f * fade)), 0.46f,
                    UiTextAlign.Center);
            }

            DrawNotice(ui, 260f);
        }

        private void DrawNotice(UiBatch ui, float y)
        {
            if (_game.NoticeTimer > 0f && !string.IsNullOrEmpty(_game.NoticeText))
            {
                float fade = Math.Min(1f, _game.NoticeTimer / 0.3f);
                float w = Math.Min(430f, 30f + _game.NoticeText.Length * 3.9f);
                ui.Panel(320f - w * 0.5f, y, w, 16f, new Color(18, 10, 12, (int) (210f * fade)),
                    new Color(220, 116, 96, (int) (190f * fade)), 1f);
                ui.Text(_game.NoticeText, 320f, y + 3f, new Color(255, 214, 190, (int) (255f * fade)), 0.42f,
                    UiTextAlign.Center);
            }
        }

        private void DrawDebugToggles(UiBatch ui)
        {
            RopeUiRect panel = RopeUiLayout.DebugTogglePanel;
            ui.Panel(panel.X, panel.Y, panel.Width, panel.Height, new Color(4, 10, 16, 225),
                new Color(96, 196, 236, 185), 1.1f);
            ui.Text("F3 DEBUG LAYERS", panel.X + 4f, panel.Y + 4f, new Color(160, 240, 255, 255), 0.34f);
            for (int row = 0; row < PhysicsDebug.AllFlags.Length; row++)
            {
                RopeUiRect rect = RopeUiLayout.DebugToggleRow(row);
                DebugFlag flag = PhysicsDebug.AllFlags[row];
                bool on = _game.IsDebugFlagEnabled(flag);
                bool hover = rect.Contains(_mouseX, _mouseY);
                if (hover)
                {
                    ui.Rect(rect.X, rect.Y, rect.Width, rect.Height, new Color(28, 52, 70, 180));
                }

                ui.Rect(rect.X + 1f, rect.Y + 1f, 8f, 8f, on ? new Color(110, 238, 206, 255) :
                    new Color(30, 36, 46, 255));
                ui.Outline(rect.X + 1f, rect.Y + 1f, 8f, 8f, 1f, new Color(156, 196, 214, 210));
                ui.Text(flag.ToString().ToUpperInvariant(), rect.X + 12f, rect.Y, on ?
                    new Color(214, 246, 255, 250) : new Color(118, 128, 142, 225), 0.3f);
            }
        }

        private void DrawPauseOverlay(UiBatch ui)
        {
            ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight, new Color(0, 0, 0, 162));
            UiMenu menu = _game.PauseMenu;
            float cx = 320f;
            float top = RopeUiLayout.MenuTopY(RopeScreen.Paused);
            menu.Draw(ui, cx, top, "PAUSED", null, RopeUiLayout.MenuWidth, RopeUiLayout.MenuItemHeight,
                RopeUiLayout.MenuSpacing, RopeUiLayout.MenuTitleHeight);
            string context;
            if (_game.IsLabMode)
            {
                context = "PHYSICS LAB SANDBOX";
            }
            else if (_game.CurrentLevel != null)
            {
                context = "LEVEL " + (_game.CurrentLevel.Index + 1).ToString("00", CultureInfo.InvariantCulture) +
                          "  " + _game.CurrentLevel.Name + "   TIME " + FormatTime(_game.LevelTime) +
                          "   ATTEMPTS " + _game.Attempts;
            }
            else
            {
                context = "PAUSED";
            }

            ui.Text(context, 320f, 258f, new Color(230, 238, 252, 250), 0.44f, UiTextAlign.Center);
            if (!_game.IsLabMode && _game.CurrentLevel != null)
            {
                ui.Text(_game.CurrentLevel.Hint, 320f, 274f, new Color(176, 198, 224, 235), 0.36f,
                    UiTextAlign.Center);
            }

            ui.Text("ESC RESUME   •   ENTER SELECT   •   F11 FULLSCREEN", 320f, 328f,
                new Color(150, 172, 202, 225), 0.4f, UiTextAlign.Center);
        }

        private void DrawVictoryOverlay(UiBatch ui)
        {
            LevelRuntime level = _game.CurrentLevel;
            ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight, new Color(6, 10, 18, 178));
            bool lastLevel = level != null && !_game.HasNextLevel;
            ui.Text(lastLevel ? "ALL LEVELS CLEARED!" : "LEVEL COMPLETE!", 320f, 10f,
                new Color(255, 236, 164, 255), 1.85f, UiTextAlign.Center);
            if (level != null)
            {
                ui.Text("LEVEL " + (level.Index + 1).ToString("00", CultureInfo.InvariantCulture) + "  " + level.Name +
                        "  •  " + level.Subtitle, 320f, 38f, new Color(190, 230, 204, 250), 0.52f, UiTextAlign.Center);
            }

            ui.Panel(184f, 52f, 272f, 132f, PanelDark, new Color(208, 176, 104, 200), 1.5f);
            float y = 60f;
            DrawStatRow(ui, "TIME", FormatTime(_game.LevelTime), ref y);
            DrawStatRow(ui, "ATTEMPTS", _game.Attempts.ToString(CultureInfo.InvariantCulture), ref y);
            DrawStatRow(ui, "ROPE GRABS", _game.RopeGrabs.ToString(CultureInfo.InvariantCulture), ref y);
            DrawStatRow(ui, "PUSHES", _game.Pushes.ToString(CultureInfo.InvariantCulture), ref y);
            DrawStatRow(ui, "DEATHS", _game.Deaths.ToString(CultureInfo.InvariantCulture), ref y);
            DrawStatRow(ui, "PUZZLE", _game.PuzzleSolved ? "SOLVED" : "CLEARED", ref y);
            DrawStatRow(ui, "RECORD", _game.VictoryNewBest ? "NEW BEST!" : "COMPLETED", ref y);
            if (_game.HasNextLevel)
            {
                LevelDefinition next = LevelCatalog.Get(_game.CurrentLevelIndex + 1);
                if (next != null)
                {
                    ui.Text("NEXT: " + next.Name, 320f, 174f, new Color(190, 214, 242, 235), 0.38f,
                        UiTextAlign.Center);
                }
            }
            else
            {
                ui.Text("THE ISLAND'S MECHANISMS ARE YOURS", 320f, 174f, new Color(190, 214, 242, 235), 0.36f,
                    UiTextAlign.Center);
            }

            UiMenu menu = _game.VictoryMenu;
            float[] itemHeights = { 22f, 22f, 22f, 22f };
            float top = RopeUiLayout.MenuTopY(RopeScreen.Victory);
            menu.Draw(ui, 320f, top, "WHAT NEXT?", null, 248f, 22f, 4f, 28f);
            _ = itemHeights;
            ui.Text("ENTER SELECT   •   ARROWS MOVE   •   ESC LEVEL SELECT", 320f, 348f,
                new Color(170, 190, 216, 235), 0.38f, UiTextAlign.Center);
        }

        private void DrawStatRow(UiBatch ui, string label, string value, ref float y)
        {
            ui.Text(label, 198f, y, DimText, 0.4f);
            ui.Text(value, 442f, y, GoldText, 0.42f, UiTextAlign.Right);
            y += 16f;
        }

        private void DrawLabUi(UiBatch ui)
        {
            PhysicsLab lab = _game.Lab;
            // Toolbar.
            ui.Panel(4f, 4f, 632f, 32f, PanelDark, new Color(128, 160, 196, 200), 1.2f);
            for (int i = 0; i < 7; i++)
            {
                RopeUiRect rect = RopeUiLayout.LabToolButton(i);
                bool selected = (int) lab.SelectedTool == i;
                bool hover = rect.Contains(_mouseX, _mouseY);
                DrawButton(ui, rect, (i + 1) + " " + PhysicsLab.GetToolLabel((LabTool) i), true, selected, hover,
                    selected ? new Color(255, 246, 214, 255) : new Color(194, 212, 238, 240), 0.36f);
            }

            // Parameter panel.
            RopeUiRect panel = RopeUiLayout.LabParamPanel;
            ui.Panel(panel.X, panel.Y, panel.Width, panel.Height, new Color(10, 14, 22, 240),
                new Color(126, 160, 198, 205), 1.2f);
            ui.Text("PARAMETERS", panel.CenterX, panel.Y + 4f, GoldText, 0.5f, UiTextAlign.Center);
            for (int row = 0; row < lab.ParameterCount; row++)
            {
                RopeUiRect rect = RopeUiLayout.LabParamRow(row);
                bool selected = _labParamRow == row;
                ui.Panel(rect.X, rect.Y, rect.Width, rect.Height,
                    selected ? new Color(34, 42, 60, 240) : new Color(16, 20, 30, 224),
                    selected ? GoldText : new Color(94, 102, 124, 170), selected ? 1.5f : 1f);
                ui.Text(lab.GetParameterLabel(row), rect.X + 4f, rect.Y + 5f,
                    selected ? new Color(255, 246, 218, 255) : new Color(180, 196, 222, 245), 0.31f);
                ui.Text(lab.GetParameterValue(row), 592f, rect.Y + 4f, new Color(244, 236, 206, 255), 0.36f,
                    UiTextAlign.Center);
                DrawButton(ui, RopeUiLayout.LabParamMinus(row), "-", true, false,
                    RopeUiLayout.LabParamMinus(row).Contains(_mouseX, _mouseY), GoldText, 0.46f);
                DrawButton(ui, RopeUiLayout.LabParamPlus(row), "+", true, false,
                    RopeUiLayout.LabParamPlus(row).Contains(_mouseX, _mouseY), GoldText, 0.46f);
            }

            DrawButton(ui, RopeUiLayout.LabPauseButton, lab.Paused ? "PLAY" : "PAUSE", true, false,
                RopeUiLayout.LabPauseButton.Contains(_mouseX, _mouseY), GoldText, 0.36f);
            DrawButton(ui, RopeUiLayout.LabStepButton, "STEP", true, false,
                RopeUiLayout.LabStepButton.Contains(_mouseX, _mouseY), BlueText, 0.38f);
            DrawButton(ui, RopeUiLayout.LabResetButton, "RESET", true, false,
                RopeUiLayout.LabResetButton.Contains(_mouseX, _mouseY), new Color(255, 194, 160, 255), 0.36f);
            if (lab.Paused)
            {
                ui.Panel(468f, 292f, 160f, 22f, new Color(40, 30, 12, 230), new Color(255, 216, 120, 220), 1.2f);
                ui.Text("SIMULATION PAUSED - N TO STEP", 548f, 298f, GoldText, 0.34f, UiTextAlign.Center);
            }

            // Bottom-left tool help.
            ui.Panel(6f, 292f, 328f, 60f, new Color(8, 12, 20, 220), new Color(110, 136, 170, 185), 1f);
            string tool = PhysicsLab.GetToolLabel(lab.SelectedTool);
            string usage;
            switch (lab.SelectedTool)
            {
                case LabTool.Rope:
                    usage = lab.HasPendingRopeStart ? "CLICK THE END POINT" : "CLICK START POINT, THEN END POINT";
                    break;
                case LabTool.Pendulum: usage = "CLICK TO HANG A PENDULUM"; break;
                case LabTool.Box: usage = "CLICK TO DROP A BOX"; break;
                case LabTool.Weight: usage = "CLICK TO DROP A WEIGHT"; break;
                case LabTool.Anchor: usage = "CLICK TO PLACE A STATIC ANCHOR"; break;
                case LabTool.Pulley: usage = "CLICK TO PLACE A FIXED PULLEY"; break;
                default: usage = "CLICK A ROPE, ANCHOR OR BODY TO DELETE"; break;
            }

            ui.Text("PHYSICS LAB  •  TOOL: " + tool, 12f, 297f, GoldText, 0.4f);
            ui.Text(usage, 12f, 311f, new Color(220, 232, 248, 245), 0.34f);
            ui.Text("1-7 TOOLS   SPACE PAUSE   N STEP   R RESET   F3 DEBUG", 12f, 325f,
                new Color(170, 192, 222, 235), 0.31f);
            ui.Text("W/S PARAM   A/D ADJUST   RIGHT CLICK DELETE   ESC PAUSE", 12f, 338f,
                new Color(170, 192, 222, 235), 0.31f);
        }

        private static void DrawButton(UiBatch ui, RopeUiRect rect, string label, bool enabled, bool selected,
            bool hovered, Color textColor, float scale)
        {
            Color fill = !enabled ? new Color(18, 16, 22, 226) :
                selected ? new Color(42, 46, 58, 242) : hovered ? new Color(32, 36, 50, 238) :
                    new Color(18, 20, 30, 232);
            Color border = selected ? GoldText : hovered && enabled ? new Color(216, 196, 144, 230) :
                enabled ? new Color(136, 126, 106, 190) : new Color(78, 72, 80, 180);
            ui.Panel(rect.X, rect.Y, rect.Width, rect.Height, fill, border, selected ? 1.7f : 1f);
            ui.Text(label, rect.CenterX, rect.CenterY - 8f * scale, textColor, scale, UiTextAlign.Center);
        }

        private static string FormatTime(float seconds)
        {
            if (float.IsNaN(seconds) || seconds < 0f)
            {
                seconds = 0f;
            }

            int minutes = (int) (seconds / 60f);
            float rest = seconds - minutes * 60f;
            return minutes.ToString("00", CultureInfo.InvariantCulture) + ":" +
                   rest.ToString("00.0", CultureInfo.InvariantCulture);
        }

        private static string Fit(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return text.Length <= maxChars ? text : text.Substring(0, Math.Max(0, maxChars - 2)) + "..";
        }
    }
}
