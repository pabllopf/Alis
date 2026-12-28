// --------------------------------------------------------------------------
//  File:SurvivalDirector.UI.cs
//  Alis: WILDERNESS - The Last Survivor - menus, HUD, hotbar, minimap and panels
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Globalization;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Survival
{
    public sealed partial class SurvivalDirector
    {
        private static readonly Color PanelDark = new Color(10, 14, 22, 238);
        private static readonly Color PanelLight = new Color(22, 28, 42, 238);
        private static readonly Color BorderGold = new Color(208, 176, 104, 225);
        private static readonly Color GoldText = new Color(255, 228, 156, 255);
        private static readonly Color DimText = new Color(176, 188, 210, 255);
        private static readonly Color GoodGreen = new Color(132, 232, 156, 255);
        private static readonly Color BadRed = new Color(255, 110, 110, 255);
        private static readonly Color BlueText = new Color(140, 214, 250, 255);

        /// <summary>Draws the active screen and overlays.</summary>
        /// <param name="ui">Batch.</param>
        /// <param name="viewport">Viewport.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            switch (_game.Screen)
            {
                case SurvivalScreen.MainMenu:
                    DrawMainMenu(ui);
                    return;
                case SurvivalScreen.Options:
                    DrawOptionsScreen(ui);
                    return;
            }

            DrawWorldWorld(ui);
            if (_game.Screen == SurvivalScreen.Playing || _game.Screen == SurvivalScreen.Paused)
            {
                DrawHud(ui);
                DrawHotbar(ui);
                DrawBannerAndNotice(ui);
            }

            if (_game.Screen == SurvivalScreen.Playing && _game.Panel != SurvivalPanel.None)
            {
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight, new Color(0, 0, 0, 118));
                DrawPanel(ui);
            }
            else if (_game.Screen == SurvivalScreen.Paused)
            {
                DrawPauseOverlay(ui);
            }
            else if (_game.Screen == SurvivalScreen.Death)
            {
                DrawDeathOverlay(ui);
            }

            if (_stormFlash > 0f)
            {
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight,
                    new Color(206, 226, 255, (int) Math.Min(110f, _stormFlash * 260f)));
            }

            if (_pickupFlash > 0f)
            {
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight,
                    new Color(255, 228, 148, (int) Math.Min(46f, _pickupFlash * 200f)));
            }

            if (_hurtFlash > 0f)
            {
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight,
                    new Color(220, 42, 54, (int) Math.Min(96f, _hurtFlash * 330f)));
            }
        }

        private void DrawBackdropImage(UiBatch ui, float alphaOverride = 255)
        {
            Image background = GetImage("UI/bg_title.bmp");
            if (background != null)
            {
                ui.BackgroundImage(background, 0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight,
                    new Color((int) alphaOverride, (int) alphaOverride, (int) alphaOverride, 255));
            }
            else
            {
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight, new Color(16, 24, 38, 255));
            }
        }

        private void DrawMainMenu(UiBatch ui)
        {
            Image background = GetImage("UI/bg_title.bmp");
            if (background != null)
            {
                // Keep the pixel-art panorama on its native 640x360 grid so nearest sampling does
                // not duplicate or drop rows and columns while the menu animates.
                ui.BackgroundImage(background, 0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight);
            }
            else
            {
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight, new Color(16, 24, 38, 255));
            }

            ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight, new Color(6, 8, 14, 105));
            ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, 108f, new Color(4, 6, 12, 120));
            ui.Rect(0f, SurvivalConfig.DesignHeight - 38f, SurvivalConfig.DesignWidth, 38f,
                new Color(4, 6, 12, 165));

            // Animated fireflies / sea sparkle over the panorama.
            for (int i = 0; i < 16; i++)
            {
                float fx = 28f + (i * 89 % 420);
                float fy = 112f + (i * 47 % 220) + (float) Math.Sin(_time * (0.8f + i * 0.06f) + i) * 8f;
                float fx2 = fx + (float) Math.Sin(_time * 0.6f + i * 1.4f) * 12f;
                int alpha = 90 + (int) (110f * (0.5f + 0.5f * Math.Sin(_time * 2f + i * 1.1f)));
                ui.Rect(fx2, fy, 2f, 2f, new Color(255, 240, 168, alpha));
            }

            ui.Text("WILDERNESS", 196f, 22f, new Color(255, 244, 204, 255), 2.6f, UiTextAlign.Center);
            ui.Text("THE LAST SURVIVOR", 196f, 78f, new Color(170, 228, 196, 255), 0.95f, UiTextAlign.Center);
            ui.Rect(72f, 96f, 248f, 2f, new Color(208, 176, 104, 170));
            ui.Text("EXPLORE  •  CRAFT  •  BUILD  •  SURVIVE", 196f, 100f, new Color(206, 218, 236, 235), 0.52f,
                UiTextAlign.Center);

            _game.MainMenu.Draw(ui, SurvivalUiLayout.MenuCenterX(SurvivalScreen.MainMenu),
                SurvivalUiLayout.MenuTopY(SurvivalScreen.MainMenu), "MAIN MENU", null, SurvivalUiLayout.MenuWidth,
                SurvivalUiLayout.MenuItemHeight, SurvivalUiLayout.MenuSpacing, SurvivalUiLayout.MenuTitleHeight);

            ui.Text("ARROWS / WASD SELECT   ENTER CONFIRM   F11 FULLSCREEN", 320f, 338f,
                new Color(214, 224, 242, 235), 0.55f, UiTextAlign.Center);
            ui.Text("PROCEDURAL ISLAND  •  5 BIOMES  •  CRAFTING  •  BUILDING  •  DAY/NIGHT  •  WEATHER  •  SAVE/LOAD",
                320f, 350f, new Color(156, 176, 204, 220), 0.44f, UiTextAlign.Center);

            if (_game.NoticeTimer > 0f)
            {
                float fade = Math.Min(1f, _game.NoticeTimer / 0.3f);
                ui.Panel(240f, 282f, 160f, 18f, new Color(18, 10, 12, (int) (210f * fade)),
                    new Color(220, 116, 96, (int) (200f * fade)), 1f);
                ui.Text(_game.NoticeText, 320f, 286f, new Color(255, 214, 190, (int) (255f * fade)), 0.5f,
                    UiTextAlign.Center);
            }
        }

        private void DrawOptionsScreen(UiBatch ui)
        {
            DrawBackdropImage(ui, 150);
            ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight, new Color(6, 8, 16, 120));
            SurvivalUiRect panel = SurvivalUiLayout.OptionsPanel;
            ui.Panel(panel.X, panel.Y, panel.Width, panel.Height, new Color(10, 14, 22, 242), BorderGold, 2f);
            ui.Text("OPTIONS", 320f, 72f, GoldText, 1.45f, UiTextAlign.Center);
            ui.Text("AUDIO & WORLD GENERATION", 320f, 98f, new Color(184, 198, 222, 235), 0.46f, UiTextAlign.Center);
            string[] labels = { "MASTER VOLUME", "MUSIC VOLUME", "SFX VOLUME", "WORLD SEED" };
            for (int row = 0; row < 4; row++)
            {
                SurvivalUiRect rect = SurvivalUiLayout.OptionRow(row);
                bool selected = _game.OptionsRowIndex == row;
                ui.Panel(rect.X, rect.Y, rect.Width, rect.Height,
                    selected ? new Color(42, 48, 68, 238) : new Color(16, 20, 30, 228),
                    selected ? GoldText : new Color(112, 118, 140, 180), selected ? 1.8f : 1f);
                ui.Text(labels[row], 180f, rect.Y + 9f, selected ? new Color(255, 246, 220, 255) : DimText, 0.5f);
                if (row <= 2)
                {
                    float volume = _game.Settings.GetVolume(row);
                    float barX = 250f;
                    float barY = rect.Y + 9f;
                    float barW = 148f;
                    ui.Rect(barX, barY, barW, 10f, new Color(24, 26, 38, 255));
                    ui.Rect(barX, barY, barW * volume, 10f, row == 0 ? GoldText : row == 1 ? BlueText :
                        new Color(236, 146, 104, 255));
                    ui.Outline(barX, barY, barW, 10f, 1f, new Color(220, 226, 242, 150));
                    ui.Text(((int) Math.Round(volume * 100f)) + "%", 438f, rect.Y + 11f,
                        new Color(240, 244, 252, 255), 0.42f, UiTextAlign.Center);
                }
                else
                {
                    ui.Text(_game.SelectedSeed.ToString(CultureInfo.InvariantCulture), 438f, rect.Y + 9f,
                        new Color(255, 232, 164, 255), 0.52f, UiTextAlign.Center);
                }

                DrawButton(ui, SurvivalUiLayout.OptionMinus(row), "-", true, false,
                    SurvivalUiLayout.OptionMinus(row).Contains(_mouseX, _mouseY), GoldText, 0.62f);
                DrawButton(ui, SurvivalUiLayout.OptionPlus(row), "+", true, false,
                    SurvivalUiLayout.OptionPlus(row).Contains(_mouseX, _mouseY), GoldText, 0.62f);
            }

            bool backSelected = _game.OptionsRowIndex == 4;
            DrawButton(ui, SurvivalUiLayout.OptionsBackButton, "BACK", true, backSelected,
                SurvivalUiLayout.OptionsBackButton.Contains(_mouseX, _mouseY),
                backSelected ? new Color(255, 246, 214, 255) : DimText, 0.58f);
            ui.Text("ARROWS SELECT / ADJUST   ENTER CONFIRM   ESC BACK", 320f, 280f,
                new Color(170, 188, 214, 235), 0.43f, UiTextAlign.Center);
        }

        private void DrawPauseOverlay(UiBatch ui)
        {
            ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight, new Color(0, 0, 0, 168));
            _game.PauseMenu.Draw(ui, 320f, SurvivalUiLayout.MenuTopY(SurvivalScreen.Paused), "PAUSED", null,
                SurvivalUiLayout.MenuWidth, SurvivalUiLayout.MenuItemHeight, SurvivalUiLayout.MenuSpacing,
                SurvivalUiLayout.MenuTitleHeight);
            string info = "DAY " + _game.Clock.DayNumber + "  " + _game.Clock.TimeLabel + "   BIOME " +
                          _game.CurrentBiome + "   " + _game.Weather.WeatherName;
            ui.Text(info, 320f, 304f, new Color(224, 234, 250, 255), 0.5f, UiTextAlign.Center);
            ui.Text("TIER " + _game.Progression.TierLabel + "   ENEMIES " + _game.EnemiesDefeated +
                    "   GATHERED " + _game.ResourcesGathered, 320f, 318f, new Color(176, 198, 224, 235), 0.46f,
                UiTextAlign.Center);
            ui.Text("F5 QUICK SAVE   •   ESC RESUME", 320f, 334f, new Color(150, 172, 202, 225), 0.42f,
                UiTextAlign.Center);
        }

        private void DrawDeathOverlay(UiBatch ui)
        {
            ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight, new Color(16, 3, 8, 190));
            ui.Text("YOU DIED", 320f, 18f, new Color(255, 96, 104, 255), 2.6f, UiTextAlign.Center);
            ui.Text("THE ISLAND CLAIMED ANOTHER SURVIVOR", 320f, 64f, new Color(218, 172, 180, 255), 0.72f,
                UiTextAlign.Center);
            ui.Panel(180f, 84f, 280f, 84f, new Color(8, 10, 18, 230), new Color(208, 176, 104, 170), 1.4f);
            ui.Text("DAYS SURVIVED", 194f, 92f, DimText, 0.46f);
            ui.Text(_game.DaysSurvived.ToString(CultureInfo.InvariantCulture), 446f, 92f, GoldText, 0.5f,
                UiTextAlign.Right);
            ui.Text("ENEMIES DEFEATED", 194f, 106f, DimText, 0.46f);
            ui.Text(_game.EnemiesDefeated.ToString(CultureInfo.InvariantCulture), 446f, 106f,
                new Color(240, 244, 252, 255), 0.5f, UiTextAlign.Right);
            ui.Text("RESOURCES GATHERED", 194f, 120f, DimText, 0.46f);
            ui.Text(_game.ResourcesGathered.ToString(CultureInfo.InvariantCulture), 446f, 120f,
                new Color(190, 238, 200, 255), 0.5f, UiTextAlign.Right);
            ui.Text("ANIMALS HUNTED", 194f, 134f, DimText, 0.46f);
            ui.Text(_game.AnimalsHunted.ToString(CultureInfo.InvariantCulture), 446f, 134f,
                new Color(240, 214, 170, 255), 0.5f, UiTextAlign.Right);
            ui.Text("PROGRESSION", 194f, 148f, DimText, 0.46f);
            ui.Text(_game.Progression.TierLabel, 446f, 148f, BlueText, 0.5f, UiTextAlign.Right);

            _game.DeathMenu.Draw(ui, 320f, SurvivalUiLayout.MenuTopY(SurvivalScreen.Death), "WHAT NOW?", null,
                SurvivalUiLayout.MenuWidth, SurvivalUiLayout.MenuItemHeight, SurvivalUiLayout.MenuSpacing,
                SurvivalUiLayout.MenuTitleHeight);
            if (_game.NoticeTimer > 0f)
            {
                ui.Text(_game.NoticeText, 320f, 172f, new Color(255, 176, 150, 240), 0.55f, UiTextAlign.Center);
            }
        }

        private void DrawHud(UiBatch ui)
        {
            SurvivalPlayer p = _game.Player;
            // Vitals panel.
            ui.Panel(4f, 4f, 196f, 56f, PanelDark, new Color(170, 142, 90, 210), 1.3f);
            DrawVitalRow(ui, 9f, "ui_health.bmp", "HP", p.Health, SurvivalConfig.MaxHealth,
                new Color(234, 78, 84, 255), 8f);
            DrawVitalRow(ui, 21f, "ui_hunger.bmp", "FOOD", p.Hunger, SurvivalConfig.MaxHunger,
                new Color(238, 170, 82, 255), 8f);
            DrawVitalRow(ui, 33f, "ui_thirst.bmp", "WATER", p.Thirst, SurvivalConfig.MaxThirst,
                new Color(88, 184, 242, 255), 8f);
            DrawVitalRow(ui, 45f, "ui_energy.bmp", "STAM", p.Energy, SurvivalConfig.MaxEnergy,
                new Color(144, 222, 118, 255), 8f);

            ui.Panel(4f, 64f, 128f, 14f, PanelDark, StatusColor(p.Status), 1f);
            ui.Text("STATUS: " + p.Status.ToString().ToUpperInvariant(), 68f, 68f, StatusColor(p.Status), 0.4f,
                UiTextAlign.Center);

            // Clock / weather panel.
            ui.Panel(232f, 4f, 176f, 38f, PanelDark, new Color(128, 160, 196, 210), 1.3f);
            ui.Text("DAY " + _game.Clock.DayNumber + "   " + _game.Clock.TimeLabel, 320f, 8f,
                new Color(246, 242, 220, 255), 0.6f, UiTextAlign.Center);
            Color phaseColor = _game.Clock.IsNight ? new Color(170, 180, 255, 255) :
                _game.Clock.Phase == TimePhase.Sunset ? new Color(255, 168, 104, 255) :
                _game.Clock.Phase == TimePhase.Dawn ? new Color(255, 214, 156, 255) :
                new Color(180, 232, 156, 255);
            ui.Text(_game.Clock.Phase.ToString().ToUpperInvariant() + "   " + _game.Weather.WeatherName, 320f, 20f,
                phaseColor, 0.46f, UiTextAlign.Center);
            ui.Rect(242f, 32f, 156f, 3f, new Color(28, 30, 44, 255));
            ui.Rect(242f, 32f, 156f * _game.Clock.NormalizedTime, 3f, new Color(255, 214, 132, 220));

            // Small minimap.
            DrawMiniMap(ui);

            if (_game.CraftingInProgress && _game.ActiveCraftRecipe != null)
            {
                ui.Panel(232f, 46f, 176f, 16f, PanelDark, new Color(170, 142, 90, 190), 1f);
                ui.Rect(238f, 54f, 112f, 4f, new Color(28, 28, 40, 255));
                ui.Rect(238f, 54f, 112f * _game.CraftingProgress, 4f, GoodGreen);
                ui.Text("CRAFT " + _game.ActiveCraftRecipe.Name, 354f, 49f, new Color(232, 240, 250, 240), 0.34f,
                    UiTextAlign.Right);
            }

            // Interaction prompt + progress.
            if (!_game.PlacementActive && !string.IsNullOrEmpty(_game.InteractionPrompt))
            {
                float w = Math.Min(310f, 26f + _game.InteractionPrompt.Length * 3.9f);
                ui.Panel(320f - w * 0.5f, 284f, w, 18f, new Color(10, 12, 18, 224), new Color(206, 178, 112, 200),
                    1.1f);
                ui.Text(_game.InteractionPrompt, 320f, 288f, new Color(255, 240, 206, 255), 0.47f,
                    UiTextAlign.Center);
                if (_game.IsInteractHolding && _game.InteractionProgress > 0f)
                {
                    ui.Rect(268f, 304f, 104f, 5f, new Color(16, 16, 24, 230));
                    ui.Rect(268f, 304f, 104f * _game.InteractionProgress, 5f, new Color(255, 216, 120, 255));
                    ui.Outline(268f, 304f, 104f, 5f, 1f, new Color(238, 230, 204, 160));
                }
            }
        }

        private void DrawVitalRow(UiBatch ui, float y, string iconResource, string label, float value, float max,
            Color fillColor, float barY)
        {
            Image icon = GetImage("UI/" + iconResource);
            if (icon != null)
            {
                ui.ImageRegion(icon, 8f, y - 2f, icon.Width, icon.Height, 0f, 0f, icon.Width, icon.Height);
            }

            ui.Text(label, 21f, y - 1f, new Color(206, 216, 234, 255), 0.4f);
            float ratio = max <= 0f ? 0f : Math.Max(0f, Math.Min(1f, value / max));
            ui.Rect(46f, y, 114f, 8f, new Color(24, 24, 34, 255));
            ui.Rect(46f, y, 114f * ratio, 8f, fillColor);
            ui.Rect(46f, y, 114f * ratio, 2f, new Color(255, 255, 255, 42));
            ui.Outline(46f, y, 114f, 8f, 1f, new Color(220, 226, 240, 130));
            ui.Text(((int) Math.Ceiling(value)).ToString(CultureInfo.InvariantCulture), 192f, y - 2f,
                new Color(240, 244, 252, 255), 0.4f, UiTextAlign.Right);
        }

        private void DrawHotbar(UiBatch ui)
        {
            SurvivalPlayer p = _game.Player;
            // Left bottom: tier & armor.
            ui.Panel(4f, 322f, 176f, 34f, PanelDark, new Color(136, 128, 104, 190), 1.1f);
            ui.Text("TIER: " + _game.Progression.TierLabel, 10f, 326f, GoldText, 0.44f);
            string armorText = p.ArmorSlot.IsEmpty
                ? "ARMOR: NONE"
                : "ARMOR: " + p.ArmorSlot.Def.Name + " " + (int) p.ArmorSlot.Durability + "/" +
                  (int) (p.ArmorSlot.Def != null ? p.ArmorSlot.Def.MaxDurability : 0f);
            ui.Text(armorText, 10f, 339f, new Color(196, 214, 240, 255), 0.4f);

            // Hotbar slots.
            for (int i = 0; i < SurvivalConfig.HotbarSlots; i++)
            {
                SurvivalUiRect rect = SurvivalUiLayout.HotbarSlot(i);
                InventorySlot slot = p.Inventory.GetSlot(i);
                bool selected = p.SelectedHotbar == i;
                bool hover = rect.Contains(_mouseX, _mouseY) && _game.Panel == SurvivalPanel.None;
                DrawSlot(ui, rect, slot, selected, true, hover, 20f);
                ui.Text((i + 1).ToString(CultureInfo.InvariantCulture), rect.X + 2f, rect.Y + 2f,
                    selected ? new Color(255, 246, 214, 255) : new Color(140, 152, 176, 220), 0.34f);
            }

            // Selected item label and job/objective panel.
            ItemDef selectedDef = p.SelectedItemDef;
            string selText;
            if (selectedDef == null)
            {
                selText = "EMPTY HAND";
            }
            else
            {
                InventorySlot selSlot = p.SelectedSlot;
                selText = selectedDef.Name;
                if (selectedDef.MaxDurability > 0f && selSlot != null)
                {
                    selText += "  " + (int) selSlot.Durability + "/" + (int) selectedDef.MaxDurability;
                }
                else if (selectedDef.WaterCapacity > 0 && selSlot != null)
                {
                    selText += "  WATER " + selSlot.Charges + "/" + selectedDef.WaterCapacity +
                               (selSlot.Contaminated ? " (DIRTY)" : string.Empty);
                }
            }

            float labelWidth = Math.Max(80f, selText.Length * 3.6f + 12f);
            ui.Panel(320f - labelWidth * 0.5f, 312f, labelWidth, 12f, new Color(8, 10, 16, 200),
                new Color(136, 128, 104, 160), 1f);
            ui.Text(selText, 320f, 314f, new Color(244, 238, 214, 245), 0.42f, UiTextAlign.Center);

            ui.Panel(460f, 322f, 176f, 34f, PanelDark, new Color(136, 128, 104, 190), 1.1f);
            ui.Text("SEED " + _game.Seed.ToString(CultureInfo.InvariantCulture), 466f, 326f,
                new Color(176, 194, 220, 235), 0.4f);
            ui.Text("I INV  C CRAFT  B BUILD  M MAP", 466f, 338f, new Color(190, 204, 226, 230), 0.36f);
        }

        private void DrawMiniMap(UiBatch ui)
        {
            SurvivalUiRect panel = new SurvivalUiRect(532f, 4f, 104f, 104f);
            ui.Panel(panel.X, panel.Y, panel.Width, panel.Height, new Color(8, 12, 20, 232),
                new Color(128, 160, 196, 200), 1.2f);
            float mapX = 536f;
            float mapY = 8f;
            float size = 96f;
            ui.Rect(mapX, mapY, size, size, new Color(30, 74, 108, 220));
            int chunks = _game.Chunks.ChunkCount;
            float cell = size / chunks;
            for (int cy = 0; cy < chunks; cy++)
            {
                for (int cx = 0; cx < chunks; cx++)
                {
                    if (!_game.IsChunkDiscovered(cx, cy))
                    {
                        continue;
                    }

                    int tx = Math.Min(_game.Map.WidthTiles - 1, cx * SurvivalConfig.ChunkTiles + 8);
                    int ty = Math.Min(_game.Map.HeightTiles - 1, cy * SurvivalConfig.ChunkTiles + 8);
                    TileType tile = _game.Map.GetTile(tx, ty);
                    Color color = MinimapTileColor(tile, _game.Map.GetBiome(tx, ty));
                    ui.Rect(mapX + cx * cell, mapY + cy * cell, cell + 0.3f, cell + 0.3f, color);
                }
            }

            for (int i = 0; i < _game.Map.PointsOfInterest.Count; i++)
            {
                PointOfInterest poi = _game.Map.PointsOfInterest[i];
                if (!poi.Discovered)
                {
                    continue;
                }

                float px = mapX + poi.X / _game.Map.PixelWidth * size;
                float py = mapY + poi.Y / _game.Map.PixelHeight * size;
                ui.Rect(px - 1.5f, py - 1.5f, 3f, 3f, new Color(255, 220, 112, 255));
            }

            for (int i = 0; i < _game.Structures.Count; i++)
            {
                StructureEntity structure = _game.Structures[i];
                float px = mapX + structure.X / _game.Map.PixelWidth * size;
                float py = mapY + structure.Y / _game.Map.PixelHeight * size;
                ui.Rect(px - 1.5f, py - 1.5f, 3f, 3f, new Color(255, 170, 96, 255));
            }

            float playerX = mapX + _game.Player.X / _game.Map.PixelWidth * size;
            float playerY = mapY + _game.Player.Y / _game.Map.PixelHeight * size;
            ui.Rect(playerX - 2f, playerY - 2f, 4f, 4f, new Color(255, 255, 255, 255));
            ui.Outline(playerX - 3f, playerY - 3f, 6f, 6f, 1f, new Color(120, 240, 255, 230));
            ui.Outline(mapX, mapY, size, size, 1f, new Color(190, 214, 240, 180));
        }

        private static Color MinimapTileColor(TileType tile, BiomeType biome)
        {
            switch (tile)
            {
                case TileType.Water:
                    return new Color(32, 76, 118, 255);
                case TileType.ShallowWater:
                    return new Color(54, 122, 160, 255);
                case TileType.Sand:
                    return new Color(206, 188, 128, 255);
                case TileType.Rock:
                    return new Color(122, 126, 136, 255);
                case TileType.Snow:
                    return new Color(216, 226, 236, 255);
                case TileType.Mud:
                    return new Color(92, 76, 58, 255);
                case TileType.DarkGrass:
                    return biome == BiomeType.AncientRuins ? new Color(78, 108, 118, 255) :
                        new Color(48, 88, 62, 255);
                default:
                    return biome == BiomeType.AncientRuins ? new Color(96, 124, 128, 255) :
                        new Color(72, 124, 78, 255);
            }
        }

        private void DrawBannerAndNotice(UiBatch ui)
        {
            if (_game.BannerTimer > 0f && !string.IsNullOrEmpty(_game.BannerText))
            {
                float fade = Math.Min(1f, _game.BannerTimer / 0.35f);
                ui.Panel(190f, 48f, 260f, 22f, new Color(8, 10, 18, (int) (220f * fade)),
                    new Color(208, 176, 104, (int) (200f * fade)), 1.3f);
                ui.Text(_game.BannerText, 320f, 53f, new Color(255, 242, 204, (int) (255f * fade)), 0.54f,
                    UiTextAlign.Center);
            }

            if (_game.NoticeTimer > 0f && !string.IsNullOrEmpty(_game.NoticeText))
            {
                float fade = Math.Min(1f, _game.NoticeTimer / 0.3f);
                float w = Math.Min(380f, 30f + _game.NoticeText.Length * 3.9f);
                ui.Panel(320f - w * 0.5f, 264f, w, 16f, new Color(18, 10, 12, (int) (210f * fade)),
                    new Color(220, 116, 96, (int) (190f * fade)), 1f);
                ui.Text(_game.NoticeText, 320f, 267f, new Color(255, 214, 190, (int) (255f * fade)), 0.44f,
                    UiTextAlign.Center);
            }
        }

        // ------------------------------------------------------------------
        // Panels
        // ------------------------------------------------------------------

        private void DrawPanel(UiBatch ui)
        {
            switch (_game.Panel)
            {
                case SurvivalPanel.Inventory:
                    DrawInventoryPanel(ui);
                    break;
                case SurvivalPanel.Crafting:
                    DrawCraftingPanel(ui);
                    break;
                case SurvivalPanel.Build:
                    DrawBuildPanel(ui);
                    break;
                case SurvivalPanel.Map:
                    DrawMapPanel(ui);
                    break;
                case SurvivalPanel.Storage:
                    DrawStoragePanel(ui);
                    break;
                case SurvivalPanel.Campfire:
                case SurvivalPanel.Furnace:
                    DrawStationPanel(ui);
                    break;
            }
        }

        private void DrawPanelFrame(UiBatch ui, SurvivalUiRect rect, string title)
        {
            ui.Panel(rect.X, rect.Y, rect.Width, rect.Height, new Color(10, 14, 24, 246), BorderGold, 2f);
            ui.Text(title, rect.CenterX, rect.Y + 8f, GoldText, 1.0f, UiTextAlign.Center);
            ui.Line(rect.X + 14f, rect.Y + 27f, rect.Right - 14f, rect.Y + 27f, 1.2f,
                new Color(208, 176, 104, 120));
            SurvivalUiRect close = SurvivalUiLayout.CloseButton(rect);
            DrawButton(ui, close, "X", true, false, close.Contains(_mouseX, _mouseY), GoldText, 0.5f);
        }

        private void DrawInventoryPanel(UiBatch ui)
        {
            SurvivalUiRect panel = SurvivalUiLayout.InventoryPanel;
            DrawPanelFrame(ui, panel, "INVENTORY & EQUIPMENT");
            SurvivalPlayer p = _game.Player;
            for (int i = 0; i < p.Inventory.Capacity; i++)
            {
                SurvivalUiRect rect = SurvivalUiLayout.InventorySlot(i);
                InventorySlot slot = p.Inventory.GetSlot(i);
                bool selected = _game.SelectedInventorySlot == i;
                bool hover = rect.Contains(_mouseX, _mouseY);
                DrawSlot(ui, rect, slot, selected, i < SurvivalConfig.HotbarSlots, hover, 28f);
                if (i < SurvivalConfig.HotbarSlots)
                {
                    ui.Text((i + 1).ToString(CultureInfo.InvariantCulture), rect.X + 2f, rect.Y + 2f,
                        new Color(150, 162, 186, 220), 0.32f);
                }
            }

            ui.Text("ARMOR", 478f, 70f, new Color(196, 208, 230, 255), 0.4f);
            DrawSlot(ui, SurvivalUiLayout.ArmorSlotRect, p.ArmorSlot, false, false,
                SurvivalUiLayout.ArmorSlotRect.Contains(_mouseX, _mouseY), 28f);
            DrawButton(ui, SurvivalUiLayout.InventoryUseButton, "USE", !p.Inventory.GetSlot(
                Math.Max(0, _game.SelectedInventorySlot)).IsEmpty, false,
                SurvivalUiLayout.InventoryUseButton.Contains(_mouseX, _mouseY), GoldText, 0.42f);
            DrawButton(ui, SurvivalUiLayout.InventoryDropButton, "DROP", true, false,
                SurvivalUiLayout.InventoryDropButton.Contains(_mouseX, _mouseY), new Color(255, 206, 176, 255),
                0.42f);
            DrawButton(ui, SurvivalUiLayout.InventoryRepairButton, "REPAIR", true, false,
                SurvivalUiLayout.InventoryRepairButton.Contains(_mouseX, _mouseY), GoodGreen, 0.4f);
            DrawButton(ui, SurvivalUiLayout.InventoryUnequipButton, "UNEQUIP", !p.ArmorSlot.IsEmpty, false,
                SurvivalUiLayout.InventoryUnequipButton.Contains(_mouseX, _mouseY), BlueText, 0.38f);

            int sel = _game.SelectedInventorySlot;
            InventorySlot selSlot = sel >= 0 ? p.Inventory.GetSlot(sel) : null;
            float detailY = 228f;
            ui.Line(90f, detailY - 6f, 550f, detailY - 6f, 1f, new Color(136, 142, 160, 120));
            if (selSlot != null && !selSlot.IsEmpty && selSlot.Def != null)
            {
                ItemDef def = selSlot.Def;
                ui.Text(def.Name + "  x" + selSlot.Count, 92f, detailY, GetCategoryColor(def.Category), 0.56f);
                ui.Text(def.Category.ToString().ToUpperInvariant() +
                        (def.MaxDurability > 0f ? "   DURABILITY " + (int) selSlot.Durability + "/" +
                                                  (int) def.MaxDurability : string.Empty) +
                        (def.WaterCapacity > 0 ? "   WATER " + selSlot.Charges + "/" + def.WaterCapacity +
                                                  (selSlot.Contaminated ? " DIRTY" : string.Empty) : string.Empty) +
                        (def.SpoilageSeconds > 0f ? "   AGE " + (int) selSlot.Age + "s" : string.Empty),
                    92f, detailY + 12f, new Color(176, 192, 218, 255), 0.4f);
                ui.Text(Fit(def.Description, 108), 92f, detailY + 24f, new Color(206, 218, 238, 255), 0.42f);
                if (def.HungerRestore > 0f || def.ThirstRestore > 0f || def.HealthRestore > 0f || def.CuresPoison)
                {
                    string effects = "USE:";
                    if (def.HungerRestore > 0f) effects += " +" + (int) def.HungerRestore + " FOOD";
                    if (def.ThirstRestore > 0f) effects += " +" + (int) def.ThirstRestore + " WATER";
                    if (def.HealthRestore > 0f) effects += " +" + (int) def.HealthRestore + " HP";
                    if (def.CuresPoison) effects += " CURES POISON";
                    if (def.PoisonChance > 0f) effects += "  POISON RISK " + (int) (def.PoisonChance * 100f) + "%";
                    ui.Text(effects, 92f, detailY + 40f, new Color(206, 232, 174, 255), 0.4f);
                }
                else if (def.AttackDamage > 0f)
                {
                    ui.Text("WEAPON: " + (int) def.AttackDamage + " DMG  REACH " + (int) def.AttackRange +
                            "  SPEED " + (def.AttackCooldown > 0f ? (1f / def.AttackCooldown).ToString("0.0", CultureInfo.InvariantCulture) : "0") + "/s" +
                            (def.GatherEfficiency > 1.01f ? "  GATHER x" + def.GatherEfficiency.ToString("0.0", CultureInfo.InvariantCulture) : string.Empty) +
                            (def.ToolKind != ToolKind.None ? "  TYPE " + def.ToolKind.ToString().ToUpperInvariant() : string.Empty),
                        92f, detailY + 40f, new Color(206, 232, 174, 255), 0.4f);
                }
                else if (def.ArmorReduction > 0f)
                {
                    ui.Text("ARMOR: REDUCES DAMAGE BY " + (int) (def.ArmorReduction * 100f) + "%", 92f, detailY + 40f,
                        new Color(206, 232, 174, 255), 0.4f);
                }
            }
            else
            {
                ui.Text("CLICK A SLOT TO SELECT IT. CLICK ANOTHER SLOT TO MOVE / SWAP. RIGHT CLICK SPLITS A STACK.",
                    320f, detailY + 2f, new Color(190, 204, 226, 240), 0.42f, UiTextAlign.Center);
                ui.Text("HOTBAR = FIRST 8 SLOTS.  DOUBLE USE ARMOR TO EQUIP.  DROP + REPAIR AVAILABLE FOR TOOLS.",
                    320f, detailY + 16f, new Color(164, 180, 208, 235), 0.4f, UiTextAlign.Center);
                ui.Text("USE: ENTER/F/CLICK   DROP: X   REPAIR: R   CLOSE: I / ESC", 320f, detailY + 32f,
                    new Color(206, 176, 120, 235), 0.4f, UiTextAlign.Center);
            }

            ui.Text("SLOTS " + p.Inventory.UsedSlots + "/" + p.Inventory.Capacity + "   HOTBAR SLOT " +
                    (p.SelectedHotbar + 1), 548f, 224f, new Color(186, 202, 228, 230), 0.38f, UiTextAlign.Right);
        }

        private void DrawSlot(UiBatch ui, SurvivalUiRect rect, InventorySlot slot, bool selected, bool hotbarSlot,
            bool hovered, float iconSize)
        {
            Color fill = selected ? new Color(58, 64, 78, 245) : hotbarSlot ? new Color(26, 28, 36, 240) :
                new Color(20, 22, 30, 238);
            if (hovered)
            {
                fill = new Color(42, 48, 62, 245);
            }

            Color border = selected ? new Color(255, 236, 170, 255) : hovered ? new Color(214, 196, 146, 230) :
                hotbarSlot ? new Color(140, 126, 92, 190) : new Color(88, 92, 108, 190);
            ui.Panel(rect.X, rect.Y, rect.Width, rect.Height, fill, border, selected ? 1.8f : 1f);
            if (slot == null || slot.IsEmpty)
            {
                return;
            }

            ItemDef def = slot.Def;
            Image icon = def != null ? GetImage(def.IconResource) : null;
            float drawWidth = iconSize;
            float drawHeight = iconSize;
            if (icon != null && icon.Width > 0 && icon.Height > 0)
            {
                int scaleX = Math.Max(1, (int) ((rect.Width - 4f) / icon.Width));
                int scaleY = Math.Max(1, (int) ((rect.Height - 4f) / icon.Height));
                int scale = Math.Max(1, Math.Min(scaleX, scaleY));
                drawWidth = icon.Width * scale;
                drawHeight = icon.Height * scale;
            }

            float iconX = (float) Math.Round(rect.CenterX - drawWidth * 0.5f);
            float iconY = (float) Math.Round(rect.CenterY - drawHeight * 0.5f - 1f);
            if (icon != null)
            {
                ui.ImageRegion(icon, iconX, iconY, drawWidth, drawHeight, 0f, 0f, icon.Width, icon.Height);
            }
            else
            {
                ui.Rect(iconX + 4f, iconY + 4f, Math.Max(4f, drawWidth - 8f), Math.Max(4f, drawHeight - 8f),
                    def != null ? GetCategoryColor(def.Category) : GoldText);
            }

            if (slot.Count > 1)
            {
                ui.Text(slot.Count.ToString(CultureInfo.InvariantCulture), rect.Right - 2f, rect.Bottom - 11f,
                    new Color(255, 248, 226, 255), 0.38f, UiTextAlign.Right);
            }

            if (def != null && def.MaxDurability > 0f)
            {
                float ratio = Math.Max(0f, Math.Min(1f, slot.Durability / def.MaxDurability));
                ui.Rect(rect.X + 3f, rect.Bottom - 5f, rect.Width - 6f, 2.5f, new Color(30, 22, 24, 220));
                ui.Rect(rect.X + 3f, rect.Bottom - 5f, (rect.Width - 6f) * ratio, 2.5f,
                    ratio > 0.45f ? GoodGreen : ratio > 0.2f ? GoldText : BadRed);
            }

            if (def != null && def.WaterCapacity > 0)
            {
                for (int i = 0; i < def.WaterCapacity; i++)
                {
                    Color pip = i < slot.Charges
                        ? (slot.Contaminated ? new Color(186, 128, 242, 255) : BlueText)
                        : new Color(62, 70, 86, 220);
                    ui.Rect(rect.X + 3f + i * 5f, rect.Bottom - 6f, 3f, 3f, pip);
                }
            }

            if (def != null && def.IsFood && def.SpoilageSeconds > 0f && slot.Age > def.SpoilageSeconds * 0.8f)
            {
                ui.Rect(rect.X + 2f, rect.Y + 2f, 3f, 3f, new Color(196, 230, 102, 255));
            }
        }

        private static Color GetCategoryColor(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Resources:
                    return new Color(206, 214, 190, 255);
                case ItemCategory.Tools:
                    return new Color(196, 230, 160, 255);
                case ItemCategory.Weapons:
                    return new Color(255, 186, 142, 255);
                case ItemCategory.Food:
                    return new Color(255, 214, 136, 255);
                case ItemCategory.Consumables:
                    return new Color(194, 238, 214, 255);
                case ItemCategory.Equipment:
                    return new Color(156, 210, 250, 255);
                default:
                    return new Color(224, 224, 234, 255);
            }
        }

        private void DrawCraftingPanel(UiBatch ui)
        {
            SurvivalUiRect panel = SurvivalUiLayout.CraftingPanel;
            DrawPanelFrame(ui, panel, "CRAFTING");
            string[] tabLabels = { "MATERIALS", "TOOLS", "CONSUMABLES" };
            for (int i = 0; i < 3; i++)
            {
                SurvivalUiRect tab = SurvivalUiLayout.CraftCategoryTab(i);
                bool active = (int) _game.CraftingCategory == i;
                DrawButton(ui, tab, tabLabels[i], true, active, tab.Contains(_mouseX, _mouseY),
                    active ? new Color(255, 246, 214, 255) : DimText, 0.42f);
            }

            int scroll = GetRecipeScrollOffset();
            IReadOnlyList<RecipeDef> recipes = _game.DisplayedRecipes;
            if (recipes.Count == 0)
            {
                ui.Text("NO RECIPES IN THIS CATEGORY", 190f, 150f, DimText, 0.5f, UiTextAlign.Center);
            }

            for (int row = 0; row < 9; row++)
            {
                int index = scroll + row;
                if (index >= recipes.Count)
                {
                    break;
                }

                RecipeDef recipe = recipes[index];
                SurvivalUiRect rect = SurvivalUiLayout.CraftRecipeRow(row);
                bool selected = _game.SelectedRecipeIndex == index;
                bool unlocked = _game.Progression.IsTierUnlocked(recipe.RequiredTier);
                bool craftable = unlocked && _game.HasIngredients(recipe) &&
                                 (recipe.RequiredStation != StationType.Workbench || _game.IsNearWorkbench());
                Color textColor = !unlocked ? new Color(134, 128, 140, 230) : craftable ? GoodGreen :
                    new Color(224, 208, 186, 240);
                ui.Panel(rect.X, rect.Y, rect.Width, rect.Height,
                    selected ? new Color(46, 54, 70, 242) : rect.Contains(_mouseX, _mouseY)
                        ? new Color(30, 36, 50, 234) : new Color(16, 20, 30, 225),
                    selected ? GoldText : new Color(94, 98, 116, 170), selected ? 1.6f : 1f);
                ui.Text((unlocked ? string.Empty : "LOCK  ") + recipe.Name, rect.X + 5f, rect.Y + 4f, textColor, 0.44f);
                if (recipe.RequiredTier != ProgressionTier.Primitive)
                {
                    ui.Text(recipe.RequiredTier.ToString().ToUpperInvariant(), rect.Right - 4f, rect.Y + 5f,
                        unlocked ? new Color(156, 196, 228, 220) : BadRed, 0.32f, UiTextAlign.Right);
                }
            }

            if (recipes.Count > 9)
            {
                ui.Text("SCROLL " + (scroll + 1) + "-" + Math.Min(recipes.Count, scroll + 9) + "/" + recipes.Count,
                    190f, 268f, new Color(156, 176, 204, 220), 0.36f, UiTextAlign.Center);
            }

            RecipeDef selectedRecipe = _game.SelectedRecipeIndex >= 0 &&
                                       _game.SelectedRecipeIndex < recipes.Count
                ? recipes[_game.SelectedRecipeIndex]
                : null;
            ui.Line(306f, 50f, 306f, 326f, 1f, new Color(120, 126, 144, 120));
            if (selectedRecipe != null)
            {
                ui.Text(selectedRecipe.Name, 318f, 54f, GoldText, 0.62f);
                ui.Text(Fit(selectedRecipe.Description, 54), 318f, 68f, new Color(194, 208, 230, 245), 0.38f);
                ui.Text("TIER: " + selectedRecipe.RequiredTier.ToString().ToUpperInvariant(), 318f, 86f,
                    _game.Progression.IsTierUnlocked(selectedRecipe.RequiredTier) ? GoodGreen : BadRed, 0.4f);
                ui.Text("STATION: " + (selectedRecipe.RequiredStation == StationType.Workbench
                    ? (_game.IsNearWorkbench() ? "WORKBENCH (NEARBY)" : "WORKBENCH (NOT NEARBY)")
                    : "HAND CRAFTING"), 318f, 98f,
                    selectedRecipe.RequiredStation == StationType.Workbench && !_game.IsNearWorkbench()
                        ? BadRed
                        : new Color(178, 204, 236, 245), 0.4f);
                ui.Text("INGREDIENTS", 318f, 114f, new Color(196, 208, 230, 255), 0.44f);
                float iy = 128f;
                for (int i = 0; i < selectedRecipe.Ingredients.Length; i++)
                {
                    ItemRequirement req = selectedRecipe.Ingredients[i];
                    ItemDef ingDef = ItemDatabase.Get(req.ItemId);
                    int have = _game.Player.Inventory.Count(req.ItemId);
                    bool enough = have >= req.Count;
                    ui.Text((ingDef != null ? ingDef.Name : req.ItemId) + "  " + have + "/" + req.Count,
                        322f, iy, enough ? GoodGreen : BadRed, 0.42f);
                    iy += 12f;
                }

                ui.Text("RESULT: " + selectedRecipe.ResultCount + "x " +
                        (ItemDatabase.Get(selectedRecipe.ResultItemId) != null
                            ? ItemDatabase.Get(selectedRecipe.ResultItemId).Name
                            : selectedRecipe.ResultItemId), 318f, 190f,
                    new Color(226, 236, 250, 245), 0.42f);
                ui.Text("CRAFT TIME: " + selectedRecipe.CraftSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s",
                    318f, 204f, DimText, 0.4f);
            }

            if (_game.CraftingInProgress && _game.ActiveCraftRecipe != null)
            {
                ui.Text("CRAFTING " + _game.ActiveCraftRecipe.Name, 318f, 226f, GoldText, 0.46f);
                ui.Rect(318f, 240f, 234f, 10f, new Color(26, 28, 40, 255));
                ui.Rect(318f, 240f, 234f * _game.CraftingProgress, 10f, GoodGreen);
                ui.Outline(318f, 240f, 234f, 10f, 1f, new Color(224, 232, 246, 150));
                ui.Text("CRAFTING CONTINUES WHEN THIS PANEL CLOSES", 318f, 256f,
                    new Color(176, 194, 220, 235), 0.36f);
            }

            bool canCraft = selectedRecipe != null && !_game.CraftingInProgress &&
                            _game.Progression.IsTierUnlocked(selectedRecipe.RequiredTier) &&
                            (selectedRecipe.RequiredStation != StationType.Workbench || _game.IsNearWorkbench()) &&
                            _game.HasIngredients(selectedRecipe) &&
                            _game.Player.Inventory.CanAdd(selectedRecipe.ResultItemId, selectedRecipe.ResultCount);
            DrawButton(ui, SurvivalUiLayout.CraftButton, "CRAFT", canCraft, false,
                SurvivalUiLayout.CraftButton.Contains(_mouseX, _mouseY),
                canCraft ? GoldText : new Color(150, 146, 150, 230), 0.52f);
            ui.Text("UP/DOWN RECIPE   LEFT/RIGHT CATEGORY   ENTER CRAFT   ESC CLOSE", 320f, 326f,
                new Color(156, 174, 200, 225), 0.34f, UiTextAlign.Center);
        }

        private void DrawBuildPanel(UiBatch ui)
        {
            SurvivalUiRect panel = SurvivalUiLayout.BuildPanel;
            DrawPanelFrame(ui, panel, "BUILD STRUCTURES");
            for (int i = 0; i < StructureCatalog.Order.Length; i++)
            {
                StructureKind kind = StructureCatalog.Order[i];
                StructureDef def = StructureCatalog.Get(kind);
                RecipeDef recipe = RecipeDatabase.GetForStructure(kind);
                SurvivalUiRect rect = SurvivalUiLayout.BuildRow(i);
                bool selected = _game.SelectedBuildStructureIndex == i;
                bool unlocked = recipe == null || _game.Progression.IsTierUnlocked(recipe.RequiredTier);
                bool affordable = recipe == null || _game.HasIngredients(recipe);
                Color textColor = !unlocked ? new Color(134, 128, 140, 230) : affordable ? GoodGreen :
                    new Color(224, 208, 186, 240);
                ui.Panel(rect.X, rect.Y, rect.Width, rect.Height,
                    selected ? new Color(46, 54, 70, 242) : rect.Contains(_mouseX, _mouseY)
                        ? new Color(30, 36, 50, 234) : new Color(16, 20, 30, 225),
                    selected ? GoldText : new Color(94, 98, 116, 170), selected ? 1.6f : 1f);
                ui.Text((unlocked ? string.Empty : "LOCK  ") + def.Name, rect.X + 5f, rect.Y + 4f, textColor, 0.45f);
            }

            StructureKind selectedKind = _game.GetSelectedBuildStructure();
            StructureDef selectedDef = StructureCatalog.Get(selectedKind);
            RecipeDef selectedRecipe = RecipeDatabase.GetForStructure(selectedKind);
            ui.Line(310f, 48f, 310f, 326f, 1f, new Color(120, 126, 144, 120));
            Image icon = GetImage(selectedDef.SpriteResource);
            if (icon != null)
            {
                float previewW = icon.Width * 2f;
                float previewH = icon.Height * 2f;
                float previewX = (float) Math.Round(338f - previewW * 0.5f);
                float previewY = (float) Math.Round(98f - previewH);
                ui.ImageRegion(icon, previewX, previewY, previewW, previewH, 0f, 0f, icon.Width, icon.Height);
            }

            ui.Text(selectedDef.Name, 366f, 54f, GoldText, 0.62f);
            ui.Text(Fit(selectedDef.Description, 48), 322f, 100f, new Color(194, 208, 230, 245), 0.38f);
            if (selectedRecipe != null)
            {
                ui.Text("TIER: " + selectedRecipe.RequiredTier.ToString().ToUpperInvariant(), 322f, 120f,
                    _game.Progression.IsTierUnlocked(selectedRecipe.RequiredTier) ? GoodGreen : BadRed, 0.42f);
                ui.Text("MATERIALS", 322f, 136f, new Color(196, 208, 230, 255), 0.44f);
                float y = 150f;
                for (int i = 0; i < selectedRecipe.Ingredients.Length; i++)
                {
                    ItemRequirement req = selectedRecipe.Ingredients[i];
                    ItemDef ingDef = ItemDatabase.Get(req.ItemId);
                    int have = _game.Player.Inventory.Count(req.ItemId);
                    bool enough = have >= req.Count;
                    ui.Text((ingDef != null ? ingDef.Name : req.ItemId) + "  " + have + "/" + req.Count,
                        326f, y, enough ? GoodGreen : BadRed, 0.42f);
                    y += 12f;
                }
            }

            bool hasHammer = _game.HasWoodenHammer();
            ui.Text(hasHammer ? "WOODEN HAMMER: READY" : "WOODEN HAMMER REQUIRED", 322f, 208f,
                hasHammer ? GoodGreen : BadRed, 0.46f);
            ui.Text("PLACE MODE: MOUSE SNAPS TO GRID", 322f, 226f, new Color(180, 200, 226, 240), 0.38f);
            ui.Text("R ROTATE   LEFT CLICK CONFIRM", 322f, 240f, new Color(180, 200, 226, 240), 0.38f);
            ui.Text("RIGHT CLICK / ESC CANCEL", 322f, 254f, new Color(180, 200, 226, 240), 0.38f);
            bool canPlace = hasHammer && selectedRecipe != null &&
                            _game.Progression.IsTierUnlocked(selectedRecipe.RequiredTier) &&
                            _game.HasIngredients(selectedRecipe);
            DrawButton(ui, SurvivalUiLayout.BuildPlaceButton, "PLACE", canPlace, false,
                SurvivalUiLayout.BuildPlaceButton.Contains(_mouseX, _mouseY),
                canPlace ? GoldText : new Color(150, 146, 150, 230), 0.5f);
            ui.Text("UP/DOWN SELECT   ENTER PLACE   ESC CLOSE", 320f, 326f, new Color(156, 174, 200, 225), 0.36f,
                UiTextAlign.Center);
        }

        private void DrawMapPanel(UiBatch ui)
        {
            SurvivalUiRect panel = SurvivalUiLayout.MapPanel;
            DrawPanelFrame(ui, panel, "ISLAND MAP");
            float mapX = 86f;
            float mapY = 40f;
            float mapSize = 288f;
            ui.Rect(mapX, mapY, mapSize, mapSize, new Color(24, 64, 96, 255));
            int chunks = _game.Chunks.ChunkCount;
            float chunkPixels = mapSize / chunks;
            for (int cy = 0; cy < chunks; cy++)
            {
                for (int cx = 0; cx < chunks; cx++)
                {
                    if (!_game.IsChunkDiscovered(cx, cy))
                    {
                        continue;
                    }

                    float cell = chunkPixels / 4f;
                    for (int sy = 0; sy < 4; sy++)
                    {
                        for (int sx = 0; sx < 4; sx++)
                        {
                            int tx = cx * SurvivalConfig.ChunkTiles + sx * 4 + 2;
                            int ty = cy * SurvivalConfig.ChunkTiles + sy * 4 + 2;
                            TileType tile = _game.Map.GetTile(tx, ty);
                            Color color = MinimapTileColor(tile, _game.Map.GetBiome(tx, ty));
                            color = new Color(Math.Min(255, color.R + 8 * sx), Math.Min(255, color.G + 6 * sy),
                                color.B, 255);
                            ui.Rect(mapX + cx * chunkPixels + sx * cell, mapY + cy * chunkPixels + sy * cell,
                                cell + 0.4f, cell + 0.4f, color);
                        }
                    }
                }
            }

            for (int i = 0; i < _game.Map.PointsOfInterest.Count; i++)
            {
                PointOfInterest poi = _game.Map.PointsOfInterest[i];
                if (!poi.Discovered)
                {
                    continue;
                }

                float px = mapX + poi.X / _game.Map.PixelWidth * mapSize;
                float py = mapY + poi.Y / _game.Map.PixelHeight * mapSize;
                ui.Rect(px - 2f, py - 2f, 4f, 4f, new Color(255, 220, 112, 255));
                ui.Text(poi.Kind, px + 3f, py - 4f, new Color(255, 230, 160, 210), 0.3f);
            }

            for (int i = 0; i < _game.Structures.Count; i++)
            {
                StructureEntity s = _game.Structures[i];
                float px = mapX + s.X / _game.Map.PixelWidth * mapSize;
                float py = mapY + s.Y / _game.Map.PixelHeight * mapSize;
                ui.Rect(px - 2f, py - 2f, 4f, 4f, new Color(255, 164, 86, 255));
            }

            float playerX = mapX + _game.Player.X / _game.Map.PixelWidth * mapSize;
            float playerY = mapY + _game.Player.Y / _game.Map.PixelHeight * mapSize;
            ui.Rect(playerX - 2.5f, playerY - 2.5f, 5f, 5f, new Color(255, 255, 255, 255));
            ui.Outline(playerX - 4f, playerY - 4f, 8f, 8f, 1f, new Color(120, 240, 255, 230));
            ui.Outline(mapX, mapY, mapSize, mapSize, 1.2f, new Color(200, 220, 240, 190));

            float ix = 390f;
            ui.Text("ISLAND OF THE LOST", ix, 44f, GoldText, 0.58f);
            ui.Text("SEED " + _game.Seed.ToString(CultureInfo.InvariantCulture), ix, 58f, DimText, 0.42f);
            ui.Text("BIOME " + _game.CurrentBiome, ix, 72f, new Color(190, 236, 204, 255), 0.42f);
            ui.Text("CHUNKS " + _game.Chunks.PlayerChunkX + "," + _game.Chunks.PlayerChunkY +
                    "  ACTIVE " + _game.Chunks.ActiveChunkCount, ix, 86f, new Color(178, 206, 238, 245), 0.38f);
            ui.Text("LEGEND", ix, 106f, new Color(220, 226, 242, 255), 0.46f);
            ui.Rect(ix, 120f, 5f, 5f, new Color(255, 255, 255, 255));
            ui.Text("ALEX", ix + 10f, 118f, DimText, 0.4f);
            ui.Rect(ix, 132f, 5f, 5f, new Color(255, 164, 86, 255));
            ui.Text("STRUCTURES / BASE", ix + 10f, 130f, DimText, 0.4f);
            ui.Rect(ix, 144f, 5f, 5f, new Color(255, 220, 112, 255));
            ui.Text("RUINS / CAVE / WRECK", ix + 10f, 142f, DimText, 0.4f);
            ui.Text("DISCOVERED BIOMES", ix, 162f, new Color(220, 226, 242, 255), 0.44f);
            float by = 176f;
            foreach (BiomeType biome in Enum.GetValues(typeof(BiomeType)))
            {
                bool discovered = _game.IsBiomeDiscovered(biome);
                ui.Text((discovered ? "" : "? ") + biome.ToString().ToUpperInvariant(), ix, by,
                    discovered ? GoodGreen : new Color(112, 118, 136, 220), 0.4f);
                by += 12f;
            }

            ui.Text("UNDISCOVERED AREAS STAY FOGGED", ix, 244f, new Color(160, 178, 204, 230), 0.36f);
            ui.Text("TOP-LEFT MINIMAP SHOWS THE SAME MAP", ix, 256f, new Color(160, 178, 204, 230), 0.36f);
            ui.Text("M / ESC CLOSE", 320f, 334f, new Color(156, 174, 200, 225), 0.4f, UiTextAlign.Center);
        }

        private void DrawStoragePanel(UiBatch ui)
        {
            StructureEntity chest = _game.OpenStructure;
            SurvivalUiRect panel = SurvivalUiLayout.StoragePanel;
            DrawPanelFrame(ui, panel, "WOODEN CHEST");
            if (chest == null || chest.Storage == null)
            {
                return;
            }

            ui.Text("CHEST STORAGE", 82f, 58f, GoldText, 0.5f);
            ui.Text("ALEX INVENTORY", 260f, 58f, GoldText, 0.5f);
            for (int i = 0; i < chest.Storage.Capacity && i < SurvivalConfig.ChestSlots; i++)
            {
                SurvivalUiRect rect = SurvivalUiLayout.ChestSlot(i);
                DrawSlot(ui, rect, chest.Storage.GetSlot(i), false, false, rect.Contains(_mouseX, _mouseY), 24f);
            }

            for (int i = 0; i < _game.Player.Inventory.Capacity; i++)
            {
                SurvivalUiRect rect = SurvivalUiLayout.StorageInventorySlot(i);
                DrawSlot(ui, rect, _game.Player.Inventory.GetSlot(i), false,
                    i < SurvivalConfig.HotbarSlots, rect.Contains(_mouseX, _mouseY), 19f);
            }

            ui.Text("CLICK A CHEST SLOT TO TAKE THE STACK", 82f, 252f, new Color(196, 210, 236, 245), 0.42f);
            ui.Text("CLICK AN INVENTORY SLOT TO STORE THE STACK", 82f, 264f, new Color(196, 210, 236, 245), 0.42f);
            ui.Text("CHEST SLOTS " + chest.Storage.UsedSlots + "/" + chest.Storage.Capacity +
                    "   INVENTORY SLOTS " + _game.Player.Inventory.UsedSlots + "/" + _game.Player.Inventory.Capacity,
                82f, 280f, new Color(166, 188, 216, 235), 0.4f);
            ui.Text("E / ESC CLOSE - CONTENTS ARE KEPT", 82f, 294f, new Color(206, 180, 128, 240), 0.4f);
        }

        private void DrawStationPanel(UiBatch ui)
        {
            StructureEntity station = _game.OpenStructure;
            SurvivalUiRect panel = SurvivalUiLayout.StationPanel;
            string title = _game.Panel == SurvivalPanel.Campfire ? "CAMPFIRE COOKING" : "FURNACE SMELTING";
            DrawPanelFrame(ui, panel, title);
            if (station == null)
            {
                return;
            }

            if (station.Kind == StructureKind.Campfire)
            {
                ui.Text(station.Lit ? "FIRE: LIT - READY TO COOK" : "FIRE: OUT - CLOSE AND RELIGHT WITH WOOD",
                    320f, 94f, station.Lit ? GoodGreen : BadRed, 0.44f, UiTextAlign.Center);
            }
            else
            {
                ui.Text("SMELTS ORE INTO IRON INGOTS", 320f, 94f, new Color(190, 214, 244, 245), 0.42f,
                    UiTextAlign.Center);
            }

            for (int i = 0; i < _game.StationRecipes.Count; i++)
            {
                RecipeDef recipe = _game.StationRecipes[i];
                SurvivalUiRect rect = SurvivalUiLayout.StationRecipeRow(i);
                bool selected = _game.SelectedStationRecipeIndex == i;
                bool ready = _game.HasIngredients(recipe) &&
                             _game.Progression.IsTierUnlocked(recipe.RequiredTier) &&
                             (station.Kind != StructureKind.Campfire || station.Lit) && !station.HasActiveJob;
                ui.Panel(rect.X, rect.Y, rect.Width, rect.Height,
                    selected ? new Color(46, 54, 70, 242) : rect.Contains(_mouseX, _mouseY)
                        ? new Color(30, 36, 50, 234) : new Color(16, 20, 30, 225),
                    selected ? GoldText : new Color(94, 98, 116, 170), selected ? 1.5f : 1f);
                string ingredients = string.Empty;
                for (int k = 0; k < recipe.Ingredients.Length; k++)
                {
                    ItemRequirement req = recipe.Ingredients[k];
                    int have = _game.Player.Inventory.Count(req.ItemId);
                    if (k > 0) ingredients += "  ";
                    ingredients += req.ItemId.Replace("_", " ").ToUpperInvariant() + " " + have + "/" + req.Count;
                }

                ui.Text(recipe.Name + "  -  " + ingredients, rect.X + 5f, rect.Y + 6f,
                    ready ? GoodGreen : new Color(226, 212, 190, 240), 0.4f);
            }

            if (station.HasActiveJob)
            {
                RecipeDef active = RecipeDatabase.Get(station.JobRecipeId);
                ui.Text("PROCESSING: " + (active != null ? active.Name : station.JobRecipeId), 320f, 198f,
                    GoldText, 0.44f, UiTextAlign.Center);
                ui.Rect(180f, 212f, 280f, 10f, new Color(26, 28, 40, 255));
                ui.Rect(180f, 212f, 280f * station.JobProgress, 10f, new Color(255, 196, 96, 255));
                ui.Outline(180f, 212f, 280f, 10f, 1f, new Color(236, 230, 206, 160));
                ui.Text(station.JobTimer.ToString("0.0", CultureInfo.InvariantCulture) + "s remaining", 320f, 226f,
                    new Color(204, 218, 242, 245), 0.4f, UiTextAlign.Center);
            }
            else
            {
                ui.Text("PROCESSING CONTINUES WHILE YOU EXPLORE", 320f, 214f, new Color(176, 194, 220, 235), 0.4f,
                    UiTextAlign.Center);
            }

            bool canStart = !station.HasActiveJob && _game.SelectedStationRecipeIndex >= 0 &&
                            _game.SelectedStationRecipeIndex < _game.StationRecipes.Count;
            if (canStart)
            {
                RecipeDef selected = _game.StationRecipes[_game.SelectedStationRecipeIndex];
                canStart = _game.HasIngredients(selected) && _game.Progression.IsTierUnlocked(selected.RequiredTier) &&
                           (station.Kind != StructureKind.Campfire || station.Lit);
            }

            DrawButton(ui, SurvivalUiLayout.StationStartButton, "START", canStart, false,
                SurvivalUiLayout.StationStartButton.Contains(_mouseX, _mouseY),
                canStart ? GoldText : new Color(150, 146, 150, 230), 0.5f);
            ui.Text("UP/DOWN RECIPE   ENTER START   ESC CLOSE", 320f, 286f, new Color(156, 174, 200, 225), 0.34f,
                UiTextAlign.Center);
        }

        private static void DrawButton(UiBatch ui, SurvivalUiRect rect, string label, bool enabled, bool selected,
            bool hovered, Color textColor, float scale)
        {
            Color fill = !enabled ? new Color(18, 16, 22, 226) :
                selected ? new Color(42, 46, 58, 242) : hovered ? new Color(32, 34, 48, 238) :
                    new Color(18, 20, 30, 232);
            Color border = selected ? GoldText : hovered && enabled ? new Color(216, 196, 144, 230) :
                enabled ? new Color(136, 126, 106, 190) : new Color(78, 72, 80, 180);
            ui.Panel(rect.X, rect.Y, rect.Width, rect.Height, fill, border, selected ? 1.7f : 1f);
            ui.Text(label, rect.CenterX, rect.CenterY - 7f * scale, textColor, scale, UiTextAlign.Center);
        }

        private static Color StatusColor(PlayerStatus status)
        {
            switch (status)
            {
                case PlayerStatus.Normal:
                    return new Color(150, 224, 168, 255);
                case PlayerStatus.Hungry:
                    return new Color(244, 188, 96, 255);
                case PlayerStatus.Thirsty:
                    return new Color(112, 202, 246, 255);
                case PlayerStatus.Exhausted:
                    return new Color(226, 218, 128, 255);
                case PlayerStatus.Injured:
                    return new Color(255, 132, 124, 255);
                case PlayerStatus.Poisoned:
                    return new Color(180, 232, 104, 255);
                default:
                    return new Color(255, 96, 104, 255);
            }
        }

        private static string Fit(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            if (text.Length <= maxChars)
            {
                return text;
            }

            return text.Substring(0, Math.Max(0, maxChars - 2)) + "..";
        }
    }
}
