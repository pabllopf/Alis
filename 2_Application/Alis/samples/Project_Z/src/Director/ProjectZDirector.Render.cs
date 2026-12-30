// --------------------------------------------------------------------------
//  File:ProjectZDirector.Render.cs
//  Alis: PROJECT Z - menus, character creation, slots, settings, HUD and survival panels
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The project director class
    /// </summary>
    public sealed partial class ProjectZDirector
    {
        /// <summary>
        /// The invariant culture
        /// </summary>
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClText = new Color(236, 240, 246, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClMuted = new Color(164, 176, 194, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClAccent = new Color(255, 196, 92, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClAccentSoft = new Color(112, 196, 224, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClGood = new Color(126, 228, 156, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClBad = new Color(255, 112, 112, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClWarn = new Color(255, 170, 84, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClPanel = new Color(11, 15, 22, 236);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClPanelRaised = new Color(19, 25, 36, 244);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClBorder = new Color(52, 66, 88, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ClTrack = new Color(5, 8, 12, 255);

        /// <summary>
        /// The color
        /// </summary>
        private readonly UiWidgetTheme _theme = new UiWidgetTheme
        {
            Shape = UiWidgetShape.CutCorner,
            PanelFill = new Color(11, 15, 22, 240), PanelRaised = new Color(19, 25, 36, 244),
            Border = new Color(52, 66, 88, 255), BorderBright = new Color(255, 196, 92, 255),
            Accent = new Color(255, 196, 92, 255), AccentSoft = new Color(112, 196, 224, 255),
            ButtonFill = new Color(22, 29, 42, 246), ButtonHover = new Color(34, 46, 66, 248),
            ButtonSelected = new Color(72, 62, 38, 250), ButtonDisabled = new Color(18, 21, 28, 230),
            Text = new Color(236, 240, 246, 255), MutedText = new Color(164, 176, 194, 255),
            SelectedText = new Color(255, 246, 214, 255), Track = new Color(5, 8, 12, 255),
            Positive = new Color(126, 228, 156, 255), Negative = new Color(255, 112, 112, 255)
        };

        /// <summary>
        /// The selected load slot
        /// </summary>
        private int _selectedLoadSlot;
        /// <summary>
        /// The fps smoothed
        /// </summary>
        private float _fpsSmoothed = 60f;
        /// <summary>
        /// The empty
        /// </summary>
        private string _hoverTraitText = string.Empty;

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
        /// Fs the 1 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string F1(float value) => value.ToString("0.0", Inv);
        /// <summary>
        /// Fs the 2 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string F2(float value) => value.ToString("0.00", Inv);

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
        private void Label(UiBatch ui, string text, float x, float y, Color color, float scale = 0.66f, UiTextAlign align = UiTextAlign.Left, bool shadow = true)
        {
            ui.Text(text ?? string.Empty, x, y, color, Math.Max(0.42f, scale), align, shadow);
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
            string current = string.Empty;
            int lines = 0;
            float lineHeight = 16.5f * Math.Max(0.55f, scale) / 0.70f;
            foreach (string word in words)
            {
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (BitmapFont.MeasureWidth(candidate, scale) <= maxWidth || current.Length == 0) current = candidate;
                else
                {
                    ui.Text(current, x, y + lines * lineHeight, color, scale);
                    lines++;
                    current = word;
                    if (lines >= maxLines) return;
                }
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
        private bool Button(UiBatch ui, float x, float y, float w, float h, string label, bool selected = false, bool enabled = true, float scale = 0.66f)
        {
            bool hover = !_blockUiInput && Hover(x, y, w, h);
            UiWidgets.Button(ui, x, y, w, h, label, selected, hover && enabled, Theme, Math.Max(0.48f, scale), enabled);
            if (enabled && hover && _leftPressed && !_blockUiInput)
            {
                _leftPressed = false;
                Sfx("Audio/sfx_button.wav", 0.45f);
                return true;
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
        private bool ToggleRow(UiBatch ui, float x, float y, float w, float h, string label, bool on, Action toggle, float scale = 0.62f)
        {
            bool hover = !_blockUiInput && Hover(x, y, w, h);
            UiWidgets.Toggle(ui, x, y, w, h, label, on, hover, Theme, Math.Max(0.48f, scale));
            if (hover && _leftPressed && !_blockUiInput)
            {
                _leftPressed = false;
                Sfx("Audio/sfx_button.wav", 0.4f);
                toggle?.Invoke();
                return true;
            }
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
        private bool StepRow(UiBatch ui, float x, float y, float w, float h, string label, string value, Action minus, Action plus, float scale = 0.62f, bool enabled = true)
        {
            Label(ui, label, x + 4f, y + h * 0.25f, ClText, scale);
            float buttonSize = h;
            float valueWidth = Math.Max(96f, BitmapFont.MeasureWidth(value ?? string.Empty, scale) + 18f);
            float minusX = x + w - valueWidth - buttonSize;
            float plusX = x + w - buttonSize;
            bool changed = false;
            if (Button(ui, minusX, y, buttonSize, h, "<", false, enabled, 0.7f)) { minus?.Invoke(); changed = true; }
            ui.Text(value ?? string.Empty, minusX + buttonSize, y + h * 0.25f, enabled ? ClAccent : ClMuted, scale, UiTextAlign.Center);
            if (Button(ui, plusX, y, buttonSize, h, ">", false, enabled, 0.7f)) { plus?.Invoke(); changed = true; }
            return changed;
        }

        /// <summary>
        /// Draws the bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="label">The label</param>
        /// <param name="fraction">The fraction</param>
        /// <param name="color">The color</param>
        /// <param name="valueText">The value text</param>
        private void DrawBar(UiBatch ui, float x, float y, float w, string label, float fraction, Color color, string valueText)
        {
            float frac = Math.Max(0f, Math.Min(1f, fraction));
            Label(ui, label, x, y, ClMuted, 0.54f);
            float barX = x + 74f;
            float barW = Math.Max(30f, w - 74f - 58f);
            ui.Rect(barX, y + 6f, barW, 9f, ClTrack);
            ui.Rect(barX, y + 6f, barW * frac, 9f, color);
            ui.Outline(barX, y + 5f, barW, 11f, 1f, A(ClBorder, 160));
            Label(ui, valueText ?? string.Empty, x + w, y, ClText, 0.52f, UiTextAlign.Right);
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
        }

        /// <summary>
        /// Slots the summary using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The string</returns>
        private string SlotSummary(string slot)
        {
            ProjectZSaveMeta meta = ProjectZSaveSystem.ReadMeta(_config.Directory, slot);
            if (meta == null) return "Empty slot";
            return meta.PlayerName + "  -  Day " + meta.Days + "  -  " + meta.ModeName + "  -  " + meta.Status;
        }

        /// <summary>
        /// Modes the description using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        private static string ModeDescription(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Permadeath: return "One life. Manual saves are disabled; the world autosaves and a dead run is kept.";
                case GameMode.Sandbox: return "Relaxed exploration with configurable infection, events and population.";
                default: return "Intended survival rules: infection, weather, scarcity, consequences and manual saves.";
            }
        }

        /// <summary>
        /// Weathers the name using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The string</returns>
        private static string WeatherName(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Cloudy: return "Cloudy";
                case WeatherKind.Overcast: return "Overcast";
                case WeatherKind.Rain: return "Rain";
                case WeatherKind.Storm: return "Storm";
                case WeatherKind.Fog: return "Fog";
                case WeatherKind.Snow: return "Snow";
                case WeatherKind.Heatwave: return "Heatwave";
                case WeatherKind.ColdSnap: return "Cold Snap";
                default: return "Clear";
            }
        }

        /// <summary>
        /// Phases the name using the specified phase
        /// </summary>
        /// <param name="phase">The phase</param>
        /// <returns>The string</returns>
        private static string PhaseName(TimeOfDayPhase phase)
        {
            switch (phase)
            {
                case TimeOfDayPhase.Dawn: return "Dawn";
                case TimeOfDayPhase.Day: return "Day";
                case TimeOfDayPhase.Dusk: return "Dusk";
                default: return "Night";
            }
        }

        /// <summary>
        /// Items the display name using the specified item id
        /// </summary>
        /// <param name="itemId">The item id</param>
        /// <returns>The string</returns>
        private static string ItemDisplayName(string itemId)
        {
            ItemDefinition def = ItemDatabase.Get(itemId);
            return def != null ? def.Name : itemId;
        }

        /// <summary>
        /// Items the stack label using the specified stack
        /// </summary>
        /// <param name="stack">The stack</param>
        /// <returns>The string</returns>
        private static string ItemStackLabel(ItemStack stack)
        {
            ItemDefinition def = ItemDatabase.Get(stack.ItemId);
            string name = def != null ? def.Name : stack.ItemId;
            string extra = stack.Quantity > 1 ? " x" + stack.Quantity : string.Empty;
            if (def != null && def.IsFood && def.IsPerishable) extra += " [" + FoodSystem.FreshnessLabel(stack) + "]";
            else if (def != null && (def.IsMeleeWeapon || def.IsFirearm) && stack.Condition < 0.999f) extra += " [" + Math.Round(stack.Condition * 100f) + "%]";
            if (def != null && def.IsFirearm && stack.AmmoInMag > 0) extra += " [" + stack.AmmoInMag + "/" + def.MagazineSize + "]";
            return name + extra;
        }

        /// <summary>
        /// Requirements the line using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="recipe">The recipe</param>
        /// <returns>The string</returns>
        private static string RequirementLine(CharacterState p, RecipeDefinition recipe)
        {
            string missing = CraftingSystem.MissingRequirement(p, recipe);
            return string.IsNullOrEmpty(missing) ? "READY" : missing;
        }

        /// <summary>
        /// Uniques the medical items using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The ids</returns>
        private static List<string> UniqueMedicalItems(CharacterState p)
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < p.Inventory.Items.Count; i++)
            {
                string id = p.Inventory.Items[i].ItemId;
                ItemDefinition def = ItemDatabase.Get(id);
                if (def == null || def.Medical == MedicalEffect.None) continue;
                if (!ids.Contains(id)) ids.Add(id);
            }
            return ids;
        }

        // ------------------------------------------------------------------
        //  Main draw
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="viewport">The viewport</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            _blockUiInput = false;
            _fpsSmoothed = _fpsSmoothed * 0.94f + (DeltaTime > 0.0001f ? 1f / DeltaTime : 60f) * 0.06f;
            ui.Rect(0f, 0f, DesignW, DesignH, new Color(6, 8, 12, 255));
            switch (_screen)
            {
                case ProjectZScreen.MainMenu: DrawBackground(ui, "Backgrounds/bg_menu.bmp"); DrawMainMenu(ui); break;
                case ProjectZScreen.NewGame: DrawBackground(ui, "Backgrounds/bg_menu.bmp"); DrawNewGame(ui); break;
                case ProjectZScreen.LoadGame: DrawBackground(ui, "Backgrounds/bg_menu.bmp"); DrawLoadGame(ui); break;
                case ProjectZScreen.Settings: DrawBackground(ui, "Backgrounds/bg_menu.bmp"); DrawSettings(ui); break;
                case ProjectZScreen.Help: DrawBackground(ui, "Backgrounds/bg_menu.bmp"); DrawHelp(ui); break;
                case ProjectZScreen.Game:
                    if (_game != null && _game.World != null && _game.World.Player != null)
                    {
                        DrawWorld(ui);
                        DrawHud(ui);
                        if (!_game.RunEnded && _panel != ProjectZPanel.None && _panel != ProjectZPanel.Pause) DrawPanel(ui);
                        else if (!_game.RunEnded && _panel == ProjectZPanel.Pause) DrawPauseOverlay(ui);
                        if (_game.RunEnded) DrawDeathOverlay(ui);
                    }
                    else
                    {
                        ui.Rect(0f, 0f, DesignW, DesignH, new Color(8, 10, 14, 255));
                        Label(ui, "No world loaded.", 640f, 340f, ClMuted, 0.9f, UiTextAlign.Center);
                    }
                    break;
            }
            if (_bannerTimer > 0f && !string.IsNullOrEmpty(_bannerText))
            {
                float alpha = Math.Min(1f, _bannerTimer * 1.8f);
                float w = Math.Max(320f, BitmapFont.MeasureWidth(_bannerText, 1.2f) + 90f);
                float bx = (DesignW - w) * 0.5f;
                ui.Rect(bx, 86f, w, 54f, new Color(6, 9, 14, (int)(205f * alpha)));
                ui.Rect(bx, 86f, 4f, 54f, A(_bannerColor, (int)(235f * alpha)));
                ui.Outline(bx, 86f, w, 54f, 1f, A(_bannerColor, (int)(150f * alpha)));
                ui.Text(_bannerText, DesignW * 0.5f, 101f, A(_bannerColor, (int)(255f * alpha)), 1.2f, UiTextAlign.Center, false);
            }
            if (_screenFade > 0f) ui.Rect(0f, 0f, DesignW, DesignH, new Color(0, 0, 0, (int)(230f * _screenFade * _screenFade)));
        }

        /// <summary>
        /// Draws the background using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="imagePath">The image path</param>
        private void DrawBackground(UiBatch ui, string imagePath)
        {
            ui.Rect(0f, 0f, DesignW, DesignH, new Color(6, 9, 14, 255));
            Image bg = GetImage(imagePath);
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, DesignW, DesignH);
            else
            {
                for (int i = 0; i < 24; i++)
                {
                    float y = 40f + i * 30f;
                    ui.Line(0f, y, DesignW, y, 1f, new Color(24, 34, 44, 70));
                }
            }
            ui.Rect(0f, 0f, DesignW, DesignH, new Color(4, 7, 11, 150));
        }

        /// <summary>
        /// Draws the header using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="title">The title</param>
        /// <param name="subtitle">The subtitle</param>
        private void DrawHeader(UiBatch ui, string title, string subtitle)
        {
            Image logo = GetImage("Sprites/logo.bmp");
            if (logo != null) ui.Image(logo, 62f, 10f, 52f, 52f);
            Label(ui, title, 126f, 12f, ClAccent, 0.95f);
            Label(ui, subtitle, 128f, 38f, ClMuted, 0.56f);
            ui.Rect(48f, 66f, DesignW - 96f, 2f, ClBorder);
        }

        // ------------------------------------------------------------------
        //  Menus
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            Image logo = GetImage("Sprites/logo.bmp");
            if (logo != null) ui.Image(logo, 68f, 112f, 310f, 310f);
            else
            {
                ui.Rect(82f, 128f, 270f, 270f, new Color(20, 26, 36, 220));
                ui.Outline(82f, 128f, 270f, 270f, 2f, ClAccent);
            }
            Label(ui, "PROJECT Z", 406f, 126f, ClAccent, 2.0f);
            Label(ui, "OPEN WORLD ZOMBIE SURVIVAL SIMULATOR", 412f, 196f, ClAccentSoft, 0.76f);
            ui.Rect(412f, 224f, 430f, 2f, ClBorder);
            DrawWrapped(ui, "Fifteen districts, real interiors, scarce food and water, wounds that bleed and infect, weather that changes how far sound travels, and a city that remembers every barricade you nail to a door.", 412f, 242f, 440f, ClText, 0.68f, 4);
            Label(ui, "SYSTEMIC SURVIVAL", 412f, 344f, ClAccentSoft, 0.6f);
            DrawWrapped(ui, "Search, craft, cook, barricade, farm, fish, drive, recruit survivors, listen to the radio and decide when to sleep. The dead see, hear, remember and hunt in packs.", 412f, 362f, 440f, ClMuted, 0.6f, 3);
            Label(ui, "128 x 128 WORLD  -  15 DISTRICTS  -  PERSISTENT SAVES", 412f, 454f, ClMuted, 0.56f);
            Label(ui, "ALIS 2D IMMEDIATE MODE SAMPLE", 412f, 474f, ClMuted, 0.52f);

            UiWidgets.Panel(ui, 886f, 112f, 336f, 486f, Theme, true, true);
            float x = 904f, w = 300f, y = 136f;
            Label(ui, "SURVIVOR MENU", x + 4f, y, ClAccentSoft, 0.64f);
            y += 30f;
            if (Button(ui, x, y, w, 42f, "NEW SURVIVOR", true, true, 0.76f)) OpenNewGame();
            y += 50f;
            ProjectZSaveMeta auto = ProjectZSaveSystem.ReadMeta(_config.Directory, "autosave");
            if (Button(ui, x, y, w, 40f, auto != null ? "CONTINUE AUTOSAVE" : "NO AUTOSAVE YET", false, auto != null, 0.7f)) LoadSlot("autosave");
            if (auto != null) Label(ui, auto.PlayerName + " - Day " + auto.Days + " - " + auto.Status, x + 4f, y + 42f, ClMuted, 0.52f);
            y += 62f;
            if (Button(ui, x, y, w, 40f, "LOAD GAME", false, true, 0.7f)) { _selectedLoadSlot = 0; _lastLoadError = string.Empty; GoToScreen(ProjectZScreen.LoadGame); }
            y += 48f;
            if (Button(ui, x, y, w, 40f, "SETTINGS", false, true, 0.7f)) GoToScreen(ProjectZScreen.Settings);
            y += 48f;
            if (Button(ui, x, y, w, 40f, "HOW TO PLAY", false, true, 0.7f)) GoToScreen(ProjectZScreen.Help);
            y += 58f;
            ui.Rect(x, y - 10f, w, 1f, ClBorder);
            if (Button(ui, x, y + 2f, w, 38f, "EXIT", false, true, 0.68f)) Context?.Exit();

            ProjectZSaveMeta latest = ProjectZSaveSystem.ListSlots(_config.Directory).FirstOrDefault();
            UiWidgets.Panel(ui, 68f, 520f, 780f, 116f, Theme, false, true);
            Label(ui, "LATEST SAVE", 86f, 534f, ClMuted, 0.54f);
            if (latest != null)
            {
                Label(ui, latest.PlayerName + "  -  " + latest.WorldName, 86f, 556f, ClText, 0.72f);
                Label(ui, "Day " + latest.Days + "  -  " + latest.ModeName + "  -  " + latest.Status + "  -  Score " + latest.SurvivalScore + "  -  " + latest.SavedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", Inv), 86f, 580f, ClMuted, 0.56f);
                Label(ui, "Slot " + latest.Slot + "  -  " + (latest.FileBytes / 1024) + " KB", 86f, 602f, ClMuted, 0.52f);
            }
            else
            {
                Label(ui, "No saves yet. Start a new survivor in Willow Creek.", 86f, 562f, ClMuted, 0.64f);
                Label(ui, "Autosave, manual slots and permadeath runs are stored locally.", 86f, 588f, ClMuted, 0.52f);
            }
            Label(ui, "Original procedural art and audio - built on the ALIS engine", 68f, 674f, ClMuted, 0.52f);
        }

        /// <summary>
        /// Draws the new game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawNewGame(UiBatch ui)
        {
            DrawHeader(ui, _successorMode ? "NEW SURVIVOR - SAME WORLD" : "NEW SURVIVOR", _successorMode ? "The city and everything you changed in it remains." : "Choose a name, profession, traits, rules and world seed.");

            // Left panel: identity, profession and traits.
            UiWidgets.Panel(ui, 40f, 84f, 600f, 598f, Theme, false, true);
            float lx = 60f, lw = 560f;
            Label(ui, "IDENTITY", lx, 98f, ClAccentSoft, 0.62f);
            Label(ui, "Name", lx, 134f, ClMuted, 0.62f);
            float nameX = lx + 90f;
            bool nameHover = Hover(nameX, 124f, 270f, 34f);
            ui.Rect(nameX, 124f, 270f, 34f, _editingField == 1 ? new Color(36, 46, 62, 255) : new Color(18, 24, 34, 255));
            ui.Outline(nameX, 124f, 270f, 34f, 1.5f, _editingField == 1 ? ClAccent : nameHover ? ClAccentSoft : ClBorder);
            Label(ui, string.IsNullOrEmpty(_nameText) ? "Type a name..." : _nameText, nameX + 10f, 132f, string.IsNullOrEmpty(_nameText) ? ClMuted : ClText, 0.68f);
            if (nameHover && _leftPressed) { _leftPressed = false; _editingField = 1; _replaceOnType = true; }
            if (Button(ui, nameX + 280f, 124f, 40f, 34f, "<", false, true, 0.66f)) { _namePresetIndex = (_namePresetIndex - 1 + NamePresets.Length) % NamePresets.Length; _nameText = NamePresets[_namePresetIndex]; _editingField = 0; }
            if (Button(ui, nameX + 326f, 124f, 40f, 34f, ">", false, true, 0.66f)) { _namePresetIndex = (_namePresetIndex + 1) % NamePresets.Length; _nameText = NamePresets[_namePresetIndex]; _editingField = 0; }
            Label(ui, _editingField == 1 ? "Typing... Enter to finish" : "Click the field to type", nameX, 160f, _editingField == 1 ? ClAccent : ClMuted, 0.48f);

            Label(ui, "PROFESSION", lx, 184f, ClAccentSoft, 0.62f);
            ProfessionType profession = ProfessionDatabase.SelectableProfessions[_professionIndex];
            ProfessionDefinition pdef = ProfessionDatabase.Get(profession);
            if (Button(ui, lx, 206f, 40f, 36f, "<", false, true, 0.7f)) _professionIndex = (_professionIndex - 1 + ProfessionDatabase.SelectableProfessions.Length) % ProfessionDatabase.SelectableProfessions.Length;
            UiWidgets.Panel(ui, lx + 46f, 206f, lw - 92f, 36f, Theme, true, false);
            Label(ui, pdef.Name.ToUpperInvariant(), lx + lw * 0.5f, 215f, ClAccent, 0.72f, UiTextAlign.Center);
            if (Button(ui, lx + lw - 40f, 206f, 40f, 36f, ">", false, true, 0.7f)) _professionIndex = (_professionIndex + 1) % ProfessionDatabase.SelectableProfessions.Length;
            DrawWrapped(ui, pdef.Description, lx, 250f, lw, ClText, 0.58f, 2);
            string skills = "Skills: ";
            int sc = 0;
            foreach (KeyValuePair<SkillType, int> kv in pdef.SkillBonuses) { if (sc++ > 0) skills += "  "; skills += EnumNames.SkillName(kv.Key) + " +" + kv.Value; }
            if (sc == 0) skills += "none";
            Label(ui, skills + "    Gear: " + (pdef.StartingItems.Count > 0 ? string.Join(", ", pdef.StartingItems.Select(kv => ItemDisplayName(kv.Key) + (kv.Value > 1 ? " x" + kv.Value : string.Empty))) : "basic clothing"), lx, 288f, ClAccentSoft, 0.5f);

            Label(ui, "TRAITS  (" + _selectedTraits.Count + "/4)", lx, 316f, ClAccentSoft, 0.62f);
            Label(ui, _hoverTraitText.Length > 0 ? _hoverTraitText : "Positive and negative traits change real survival systems. Hover one for details.", lx, 336f, _hoverTraitText.Length > 0 ? ClText : ClMuted, 0.5f);
            _hoverTraitText = string.Empty;
            float cellW = lw * 0.5f - 4f, cellH = 34f;
            for (int i = 0; i < TraitDatabase.AllTraits.Length; i++)
            {
                TraitType trait = TraitDatabase.AllTraits[i];
                TraitDefinition tdef = TraitDatabase.Get(trait);
                float cx = lx + (i % 2) * (cellW + 8f);
                float cy = 362f + (i / 2) * (cellH + 6f);
                bool on = _selectedTraits.Contains(trait);
                if (Hover(cx, cy, cellW, cellH)) _hoverTraitText = tdef.Name + ": " + tdef.Description;
                string label = (tdef.Positive ? "+ " : "- ") + tdef.Name;
                if (ToggleRow(ui, cx, cy, cellW, cellH, label, on, () =>
                {
                    if (_selectedTraits.Contains(trait)) _selectedTraits.Remove(trait);
                    else if (_selectedTraits.Count >= 4) ShowToast("Choose at most four traits.", ClWarn, 2.2f);
                    else _selectedTraits.Add(trait);
                }, 0.58f)) { }
            }

            Label(ui, "GAME MODE", lx, 574f, ClAccentSoft, 0.62f);
            if (_successorMode && _game != null)
            {
                Label(ui, EnumNames.ModeName(_game.World.Rules.Mode) + "  -  " + ModeDescription(_game.World.Rules.Mode), lx, 602f, ClText, 0.56f);
            }
            else
            {
                GameMode mode = Modes[_modeIndex];
                if (Button(ui, lx, 598f, 40f, 34f, "<", false, true, 0.66f)) _modeIndex = (_modeIndex - 1 + Modes.Length) % Modes.Length;
                UiWidgets.Panel(ui, lx + 46f, 598f, lw - 92f, 34f, Theme, true, false);
                Label(ui, EnumNames.ModeName(mode).ToUpperInvariant(), lx + lw * 0.5f, 606f, mode == GameMode.Permadeath ? ClBad : ClAccent, 0.68f, UiTextAlign.Center);
                if (Button(ui, lx + lw - 40f, 598f, 40f, 34f, ">", false, true, 0.66f)) _modeIndex = (_modeIndex + 1) % Modes.Length;
                Label(ui, ModeDescription(mode), lx, 642f, ClMuted, 0.5f);
            }

            // Right panel: world rules or successor summary.
            UiWidgets.Panel(ui, 660f, 84f, 580f, 598f, Theme, false, true);
            float rx = 682f, rw = 536f;
            if (_successorMode && _game != null)
            {
                WorldState w = _game.World;
                Label(ui, "THE WORLD REMEMBERS", rx, 98f, ClAccentSoft, 0.62f);
                int built = w.Constructions != null ? w.Constructions.Count : 0;
                int discovered = w.Buildings.Count(b => b.Discovered);
                int searched = w.Containers.Count(c => c.Searched);
                int living = w.Survivors.Count(s => s.Character != null && !s.Character.IsDead);
                string[] lines =
                {
                    "World: " + w.WorldName + "   Seed: " + w.Seed,
                    "Day " + TimeSystem.Day(w) + "  -  " + TimeSystem.FormatClock(w) + "  -  " + WeatherName(w.Weather.Current) + " " + F1(w.Weather.TemperatureC) + " C",
                    "Character generation: " + (w.CharacterGeneration + 1),
                    "Buildings discovered: " + discovered + " / " + w.Buildings.Count,
                    "Player-built structures still standing: " + built,
                    "Containers searched: " + searched + " / " + w.Containers.Count,
                    "Living survivors in the city: " + living,
                    "Vehicles in the city: " + w.Vehicles.Count,
                    "Zombies roaming: " + w.Zombies.Count(z => !z.IsDead),
                    "Items looted: " + w.TotalItemsLooted + "   Crafted: " + w.TotalCrafted + "   Kills: " + w.TotalZombiesKilled
                };
                for (int i = 0; i < lines.Length; i++)
                {
                    ui.Rect(rx, 132f + i * 36f, rw, 30f, new Color(18, 24, 34, 235));
                    ui.Rect(rx, 132f + i * 36f, 3f, 30f, i < 2 ? ClAccent : ClBorder);
                    Label(ui, lines[i], rx + 12f, 140f + i * 36f, i == 2 ? ClAccent : ClText, 0.58f);
                }
                Label(ui, "Rules lock to the world: " + EnumNames.ModeName(w.Rules.Mode) + "  -  Infection " + (w.Rules.InfectionEnabled ? "on" : "off") + "  -  Events " + (w.Rules.EventsEnabled ? "on" : "off") + "  -  Hordes " + (w.Rules.HordesEnabled ? "on" : "off"), rx, 516f, ClMuted, 0.52f);
                Label(ui, "Your old body, dropped gear and any damage you caused remain where you left them.", rx, 540f, ClMuted, 0.52f);
                Label(ui, "New survivors always begin near the same starting district with only their own kit.", rx, 562f, ClMuted, 0.52f);
            }
            else
            {
                Label(ui, "WORLD RULES", rx, 98f, ClAccentSoft, 0.62f);
                float y = 126f;
                if (ToggleRow(ui, rx, y, rw, 32f, "Custom seed (off = random city)", _useCustomSeed, () => _useCustomSeed = !_useCustomSeed)) { }
                y += 38f;
                bool seedHover = Hover(rx + 64f, y, 220f, 32f);
                Label(ui, "Seed", rx + 4f, y + 8f, ClMuted, 0.58f);
                ui.Rect(rx + 64f, y, 220f, 32f, _useCustomSeed ? new Color(24, 32, 46, 250) : new Color(18, 22, 30, 200));
                ui.Outline(rx + 64f, y, 220f, 32f, 1.5f, _editingField == 2 ? ClAccent : seedHover && _useCustomSeed ? ClAccentSoft : ClBorder);
                Label(ui, _useCustomSeed ? _seedText : "Random each run", rx + 74f, y + 7f, _useCustomSeed ? ClText : ClMuted, 0.62f);
                if (_useCustomSeed && seedHover && _leftPressed) { _leftPressed = false; _editingField = 2; _replaceOnType = true; }
                if (Button(ui, rx + 292f, y, 40f, 32f, "-", false, _useCustomSeed, 0.66f)) { ulong sv = ParseSeed(); if (sv > 1UL) sv--; _seedText = sv.ToString(Inv); }
                if (Button(ui, rx + 338f, y, 40f, 32f, "+", false, _useCustomSeed, 0.66f)) { ulong sv = ParseSeed(); if (sv < ulong.MaxValue) sv++; _seedText = sv.ToString(Inv); }
                Label(ui, _editingField == 2 ? "Typing digits..." : (_useCustomSeed ? "Click to type" : ""), rx + 384f, y + 8f, _editingField == 2 ? ClAccent : ClMuted, 0.48f);
                y += 42f;
                StepRow(ui, rx, y, rw, 32f, "Loot abundance", F2(LootValues[_lootIndex]) + "x", () => _lootIndex = Math.Max(0, _lootIndex - 1), () => _lootIndex = Math.Min(LootValues.Length - 1, _lootIndex + 1));
                y += 40f;
                StepRow(ui, rx, y, rw, 32f, "Zombie density", F2(ZombieValues[_zombieIndex]) + "x", () => _zombieIndex = Math.Max(0, _zombieIndex - 1), () => _zombieIndex = Math.Min(ZombieValues.Length - 1, _zombieIndex + 1));
                y += 40f;
                StepRow(ui, rx, y, rw, 32f, "World speed", F1(TimeSpeeds[_timeIndex]) + " min/s", () => _timeIndex = Math.Max(0, _timeIndex - 1), () => _timeIndex = Math.Min(TimeSpeeds.Length - 1, _timeIndex + 1));
                y += 46f;
                ui.Rect(rx, y - 8f, rw, 1f, ClBorder);
                if (ToggleRow(ui, rx, y, rw, 32f, "Zombie infection enabled", _optInfection, () => _optInfection = !_optInfection)) { }
                y += 38f;
                if (ToggleRow(ui, rx, y, rw, 32f, "World events, alarms, fires, storms", _optEvents, () => _optEvents = !_optEvents)) { }
                y += 38f;
                if (ToggleRow(ui, rx, y, rw, 32f, "Hordes and roaming groups", _optHordes, () => _optHordes = !_optHordes)) { }
                y += 38f;
                if (ToggleRow(ui, rx, y, rw, 32f, "Allow a new character after death", _optAllowNewCharacter, () => _optAllowNewCharacter = !_optAllowNewCharacter)) { }
                y += 44f;
                ui.Rect(rx, y - 8f, rw, 1f, ClBorder);
                Label(ui, "Map: 128 x 128 tiles  -  15 districts  -  8 x 8 streaming chunks", rx, y, ClMuted, 0.52f);
                Label(ui, "Start: residential house in the west side of Willow Creek", rx, y + 22f, ClMuted, 0.52f);
                Label(ui, "Permadeath turns off manual saves; autosave and death save still run.", rx, y + 44f, ClMuted, 0.52f);
            }
            if (!string.IsNullOrEmpty(_creationError)) DrawWrapped(ui, _creationError, rx, 614f, rw, ClBad, 0.52f, 1);

            if (Button(ui, 40f, 692f, 150f, 24f, "BACK", false, true, 0.56f))
            {
                if (_successorMode) { _successorMode = false; GoToScreen(ProjectZScreen.Game); }
                else GoToScreen(ProjectZScreen.MainMenu);
            }
            if (Button(ui, 1050f, 690f, 190f, 28f, _successorMode ? "ENTER THE WORLD" : "START SURVIVING", true, true, 0.58f)) StartFromCreation();
        }

        /// <summary>
        /// Draws the load game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLoadGame(UiBatch ui)
        {
            DrawHeader(ui, "LOAD GAME", "Slots are validated on load; corrupted or truncated files are rejected safely.");
            UiWidgets.Panel(ui, 60f, 90f, 560f, 560f, Theme, false, true);
            Label(ui, "SAVE SLOTS", 82f, 104f, ClAccentSoft, 0.62f);
            for (int i = 0; i < ProjectZSaveSystem.Slots.Length; i++)
            {
                string slot = ProjectZSaveSystem.Slots[i];
                ProjectZSaveMeta meta = ProjectZSaveSystem.ReadMeta(_config.Directory, slot);
                float y = 134f + i * 112f;
                bool selected = _selectedLoadSlot == i;
                bool hover = Hover(82f, y, 516f, 96f);
                UiWidgets.Panel(ui, 82f, y, 516f, 96f, Theme, selected || hover, false);
                if (hover && _leftPressed) { _leftPressed = false; _selectedLoadSlot = i; Sfx("Audio/sfx_button.wav", 0.35f); }
                Label(ui, slot.ToUpperInvariant(), 96f, y + 10f, selected ? ClAccent : ClAccentSoft, 0.66f);
                if (meta == null)
                {
                    Label(ui, "Empty slot", 96f, y + 38f, ClMuted, 0.6f);
                    continue;
                }
                Label(ui, meta.PlayerName + "  -  " + meta.WorldName, 96f, y + 34f, ClText, 0.68f);
                Label(ui, "Day " + meta.Days + " - " + meta.ModeName + " - " + meta.Status, 96f, y + 56f, ClMuted, 0.54f);
                Label(ui, meta.SavedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", Inv) + "  -  " + (meta.FileBytes / 1024) + " KB", 96f, y + 74f, ClMuted, 0.5f);
                UiWidgets.Chip(ui, 476f, y + 10f, 108f, 26f, meta.Dead ? "DEAD" : meta.Autosave ? "AUTO" : "MANUAL", Theme, meta.Dead ? ClBad : ClAccent, 0.5f);
            }
            UiWidgets.Panel(ui, 644f, 90f, 576f, 560f, Theme, true, true);
            string selSlot = ProjectZSaveSystem.Slots[Math.Max(0, Math.Min(ProjectZSaveSystem.Slots.Length - 1, _selectedLoadSlot))];
            ProjectZSaveMeta sel = ProjectZSaveSystem.ReadMeta(_config.Directory, selSlot);
            Label(ui, "SLOT DETAILS - " + selSlot.ToUpperInvariant(), 666f, 106f, ClAccentSoft, 0.62f);
            if (sel == null)
            {
                DrawWrapped(ui, "This slot is empty. Select another slot, start a new survivor or load the autosave.", 666f, 146f, 530f, ClMuted, 0.68f, 3);
            }
            else
            {
                Label(ui, sel.PlayerName, 666f, 144f, ClAccent, 1.15f);
                Label(ui, sel.ModeName + "  -  " + sel.Status + (sel.Permadeath ? "  -  PERMADEATH" : string.Empty), 666f, 180f, sel.Dead ? ClBad : ClText, 0.66f);
                float y = 222f;
                string[] rows =
                {
                    "World", sel.WorldName,
                    "Survived", "Day " + sel.Days + "  (" + F1((float)sel.TotalHours) + " game hours)",
                    "Character generation", sel.CharacterGeneration.ToString(Inv),
                    "Survival score", sel.SurvivalScore.ToString(Inv),
                    "Zombies killed", sel.ZombiesKilled.ToString(Inv),
                    "Autosave", sel.Autosave ? "Yes" : "No",
                    "Saved", sel.SavedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", Inv),
                    "File size", (sel.FileBytes / 1024) + " KB"
                };
                for (int i = 0; i + 1 < rows.Length; i += 2)
                {
                    ui.Rect(666f, y, 530f, 28f, new Color(18, 24, 34, 230));
                    Label(ui, rows[i], 676f, y + 7f, ClMuted, 0.56f);
                    Label(ui, rows[i + 1], 1186f, y + 7f, ClText, 0.56f, UiTextAlign.Right);
                    y += 34f;
                }
                if (sel.Dead) DrawWrapped(ui, "This survivor is dead. If the world allowed successors you can enter the same world with a new character and continue from the death screen.", 666f, y + 8f, 530f, ClWarn, 0.56f, 2);
            }
            if (!string.IsNullOrEmpty(_lastLoadError)) DrawWrapped(ui, _lastLoadError, 666f, 560f, 530f, ClBad, 0.56f, 2);
            if (Button(ui, 666f, 596f, 180f, 38f, "LOAD SLOT", true, sel != null, 0.64f)) LoadSlot(selSlot);
            if (Button(ui, 856f, 596f, 150f, 38f, "DELETE", false, sel != null, 0.62f))
            {
                if (_config.DeleteSlot(selSlot)) { _lastLoadError = string.Empty; ShowToast("Deleted " + selSlot + ".", ClWarn, 2.4f); }
            }
            if (Button(ui, 1020f, 596f, 140f, 38f, "BACK", false, true, 0.62f)) GoToScreen(ProjectZScreen.MainMenu);
        }

        /// <summary>
        /// Draws the settings using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSettings(UiBatch ui)
        {
            DrawHeader(ui, "SETTINGS", "Audio, interface and autosave preferences persist in settings.json.");
            UiWidgets.Panel(ui, 300f, 96f, 640f, 520f, Theme, true, true);
            float x = 326f, w = 588f, y = 118f;
            bool changed = false;
            if (ToggleRow(ui, x, y, w, 36f, "Music enabled", _config.Settings.MusicEnabled, () => _config.Settings.MusicEnabled = !_config.Settings.MusicEnabled)) changed = true;
            y += 44f;
            if (StepRow(ui, x, y, w, 36f, "Music volume", _config.Settings.MusicVolume.ToString(Inv), () => _config.Settings.MusicVolume = Math.Max(0, _config.Settings.MusicVolume - 5), () => _config.Settings.MusicVolume = Math.Min(100, _config.Settings.MusicVolume + 5))) changed = true;
            y += 44f;
            if (ToggleRow(ui, x, y, w, 36f, "Sound effects enabled", _config.Settings.SfxEnabled, () => _config.Settings.SfxEnabled = !_config.Settings.SfxEnabled)) changed = true;
            y += 44f;
            if (StepRow(ui, x, y, w, 36f, "Sound effect volume", _config.Settings.SfxVolume.ToString(Inv), () => _config.Settings.SfxVolume = Math.Max(0, _config.Settings.SfxVolume - 5), () => _config.Settings.SfxVolume = Math.Min(100, _config.Settings.SfxVolume + 5))) changed = true;
            y += 44f;
            if (StepRow(ui, x, y, w, 36f, "Autosave minutes", _config.Settings.AutosaveMinutes <= 0 ? "Off" : _config.Settings.AutosaveMinutes.ToString(Inv), () => _config.Settings.AutosaveMinutes = Math.Max(0, _config.Settings.AutosaveMinutes - 1), () => _config.Settings.AutosaveMinutes = Math.Min(30, _config.Settings.AutosaveMinutes + 1))) changed = true;
            y += 48f;
            ui.Rect(x, y - 8f, w, 1f, ClBorder);
            if (ToggleRow(ui, x, y, w, 36f, "Show gameplay hints and prompts", _config.Settings.ShowHints, () => _config.Settings.ShowHints = !_config.Settings.ShowHints)) changed = true;
            y += 44f;
            if (ToggleRow(ui, x, y, w, 36f, "Show minimap in game", _config.Settings.ShowMinimap, () => _config.Settings.ShowMinimap = !_config.Settings.ShowMinimap)) changed = true;
            y += 44f;
            if (ToggleRow(ui, x, y, w, 36f, "Show debug performance info", _config.Settings.ShowFps, () => _config.Settings.ShowFps = !_config.Settings.ShowFps)) changed = true;
            y += 52f;
            Label(ui, "Directory: " + _config.Directory, x, y, ClMuted, 0.48f);
            if (changed && _game != null) _game.AutosaveIntervalSeconds = _config.Settings.AutosaveMinutes <= 0 ? 0f : _config.Settings.AutosaveMinutes * 60f;
            if (changed) _config.SaveSettings();
            if (Button(ui, x, 552f, 170f, 40f, "RESET DEFAULTS", false, true, 0.6f)) { _config.Settings = new ProjectZSettings(); _config.SaveSettings(); }
            if (Button(ui, 744f, 552f, 170f, 40f, "BACK", true, true, 0.64f)) { _config.SaveSettings(); GoToScreen(ProjectZScreen.MainMenu); }
        }

        /// <summary>
        /// Draws the help using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHelp(UiBatch ui)
        {
            DrawHeader(ui, "HOW TO PLAY", "Project Z is a systemic survival game: you are vulnerable, noise matters and every choice leaves a mark.");
            UiWidgets.Panel(ui, 48f, 86f, 590f, 594f, Theme, false, true);
            UiWidgets.Panel(ui, 656f, 86f, 576f, 594f, Theme, false, true);
            float x = 70f, y = 102f;
            Label(ui, "CONTROLS", x, y, ClAccentSoft, 0.64f); y += 28f;
            string[] controls =
            {
                "WASD / Arrows  -  move (or drive when inside a vehicle)",
                "Shift  -  sprint (loud, drains stamina)    Ctrl  -  sneak (quiet, slower)",
                "E  -  interact: search/use containers, doors, windows, loot, talk, vehicles",
                "F / Space / Left click  -  melee or firearm attack toward cursor",
                "R  -  reload    Q  -  shove zombie    X  -  finish a downed zombie",
                "G  -  enter/exit vehicle    V  -  engine on/off",
                "Shift + move + driving  -  throttle / steer (W/S throttle, A/D steer)",
                "Tab  Inventory    H  Health    C  Crafting    K  Cooking    B  Build",
                "M  Map    O  Radio    P  Survivors    U  Vehicle    Z  Sleep / rest",
                "F5  quick save slot1    Backspace  cancel timed action    Esc  panel / pause",
                "F11  fullscreen    Mouse  aim, choose panels, push buttons"
            };
            for (int i = 0; i < controls.Length; i++)
            {
                DrawWrapped(ui, controls[i], x, y, 546f, i == 0 ? ClText : ClMuted, 0.58f, 1);
                y += 30f;
            }
            y += 10f;
            Label(ui, "SURVIVAL LOOP", x, y, ClAccentSoft, 0.64f); y += 28f;
            DrawWrapped(ui, "Search containers (E) for food, water, tools and medical supplies. Boil or purify dirty water in the cooking panel; eat before hunger or thirst kills you. Wounds bleed, hurt and may infect: bandage, disinfect, splint, suture and take antibiotics from the Health panel. Zombie bites can transmit a terminal infection.", x, y, 546f, ClText, 0.58f, 6);
            y += 150f;
            DrawWrapped(ui, "Night is dark. A flashlight helps you see but makes you easier to notice. Rain, storms, fog and snow change visibility, hearing, traction and body temperature. Generators burn fuel and make noise. Weather and utilities fail over time.", x, y, 546f, ClMuted, 0.58f, 5);
            y += 130f;
            DrawWrapped(ui, "Save the game from the pause menu or with F5. Survival allows manual saves, Permadeath disables them and keeps an autosave/death save instead. Sandbox lets you tune infection, events and population.", x, y, 546f, ClMuted, 0.58f, 5);

            float rx = 678f; y = 102f;
            Label(ui, "SYSTEMS", rx, y, ClAccentSoft, 0.64f); y += 28f;
            string[] systems =
            {
                "World: 128x128 tiles, 15 districts, 8x8 chunks, enterable buildings with rooms, doors, windows, furniture and loot containers.",
                "Zombies: six archetypes with line of sight, cones, hearing, memory, search behaviour, horde alerts, barricade smashing and feeding.",
                "Combat: body-part targeting, bleeding, fractures, knockback, shoving, executions, weapon wear and finite ammunition.",
                "Building: walls, floors, doors, windows, layered barricades, fences, storage crates, beds, generators, traps, rain collectors and disassembly.",
                "Crafting: real materials, required tools and skills; traps, weapons, bandages, engine parts and disassembly salvage.",
                "Skills & professions: twelve starting professions, ten traits and fourteen skills that grow through use.",
                "Vehicles: six vehicle types with fuel, battery, tyres, engine and body condition, cargo, hotwiring, repair and ramming.",
                "Survivors: autonomous scavenging, water gathering, resting, defending, building, repairing and cooking; trust, gifts and community.",
                "Events & radio: alarms, fires, wandering hordes, storms, toxic zones, supply planes, hostile camps and radio broadcasts that reveal locations.",
                "Farming & fishing: plant seeds, harvest crops, forage and fish; food spoils unless kept fresh.",
                "Persistence: versioned plain-text saves with autosave slots and a separate settings file."
            };
            for (int i = 0; i < systems.Length; i++)
            {
                DrawWrapped(ui, "- " + systems[i], rx, y, 532f, i % 2 == 0 ? ClText : ClMuted, 0.54f, 3);
                y += 42f;
            }
            if (Button(ui, 1064f, 630f, 146f, 36f, "BACK", true, true, 0.62f)) GoToScreen(ProjectZScreen.MainMenu);
        }

        // ------------------------------------------------------------------
        //  HUD
        // ------------------------------------------------------------------

        /// <summary>
        /// Contexts the hint
        /// </summary>
        /// <returns>The string</returns>
        private string ContextHint()
        {
            if (_game?.World?.Player == null) return string.Empty;
            WorldState w = _game.World; CharacterState p = w.Player;
            if (w.ActiveAction.Kind != ActionKind.None) return "Working... Backspace cancels the action.";
            if (p.IsInVehicle)
            {
                Vehicle v = w.GetVehicle(p.VehicleId);
                return "Driving " + (v?.Name ?? "vehicle") + " - W/S throttle, A/D steer, V engine, E exit, U vehicle panel.";
            }
            WorldContainer c = FindNearbyContainer(2.6f);
            if (c != null) return c.Searched ? "E: browse " + c.Name + " contents." : "E: search " + c.Name + ".";
            GroundItem gi = InventorySystem.FindNearestGroundItem(w, p, 1.7f);
            if (gi != null) return "E: pick up " + ItemDisplayName(gi.Stack.ItemId) + (gi.Stack.Quantity > 1 ? " x" + gi.Stack.Quantity : string.Empty) + ".";
            Survivor sv = _game.FindNearbySurvivor(2.8f);
            if (sv != null) return "E: talk to " + sv.Character.Name + " (" + sv.Character.Profession + ").";
            Vehicle vh = VehicleSystem.FindNearestVehicle(w, p, 2.6f);
            if (vh != null) return "E: enter " + vh.Name + " (needs keys or Mechanics/Electrical to hotwire).";
            Tile t = w.TileAt(p.TileX + (int)Math.Round(p.FacingX), p.TileY + (int)Math.Round(p.FacingY));
            if (t != null && t.Kind == TileKind.Door) return t.Locked ? "Locked door. A crowbar can pry it open." : "E: open/close the door.";
            if (t != null && t.Kind == TileKind.Window && !t.Broken) return "E: break the window (loud and dangerous).";
            return string.Empty;
        }

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHud(UiBatch ui)
        {
            WorldState w = _game.World; CharacterState p = w.Player;
            if (p == null) return;
            // Top bar.
            ui.Rect(0f, 0f, DesignW, 38f, new Color(6, 9, 14, 225));
            ui.Rect(0f, 38f, DesignW, 1f, ClBorder);
            Building inside = w.BuildingAt(p.TileX, p.TileY);
            string location = inside != null ? inside.Name : EnumNames.DistrictName(CityGenerator.DistrictForTile(p.TileX, p.TileY)) + " District";
            Label(ui, "DAY " + TimeSystem.Day(w) + "  " + TimeSystem.FormatClock(w) + "  " + PhaseName(TimeSystem.GetPhase(w)).ToUpperInvariant() + "  -  " + location, 14f, 10f, ClText, 0.62f);
            Label(ui, WeatherName(w.Weather.Current) + "  " + F1(w.Weather.TemperatureC) + " C  -  Wind " + Math.Round(w.Weather.WindKph) + " km/h  -  " + TimeSystem.GetSeason(w), 520f, 10f, ClAccentSoft, 0.6f, UiTextAlign.Center);
            string status = EnumNames.ModeName(w.Rules.Mode) + "  -  " + (w.Utilities.ElectricityOn ? "Power OK" : "Blackout") + (w.Rules.ManualSaveAllowed ? "  -  F5 Save" : "  -  Autosave only");
            Label(ui, status, DesignW - 14f, 10f, w.Rules.ManualSaveAllowed ? ClMuted : ClWarn, 0.56f, UiTextAlign.Right);
            if (_config.Settings.ShowFps) Label(ui, Math.Round(_fpsSmoothed) + " FPS  -  chunks " + _game.Chunks.LoadedCount + "  -  zombies " + w.Zombies.Count(z => !z.IsDead), 14f, 44f, ClMuted, 0.5f);

            int unread = RadioSystem.UnreadCount(w);
            if (unread > 0) UiWidgets.Chip(ui, 1136f, 46f, 134f, 26f, "RADIO " + unread + " UNREAD", Theme, ClAccent, 0.5f);

            // Timed action progress.
            PendingAction action = w.ActiveAction;
            if (action != null && action.Kind != ActionKind.None)
            {
                float frac = action.Duration > 0.01f ? Math.Max(0f, Math.Min(1f, action.Elapsed / action.Duration)) : 1f;
                UiWidgets.Panel(ui, 430f, 50f, 420f, 52f, Theme, true, true);
                Label(ui, action.Label, 446f, 58f, ClAccent, 0.62f);
                Label(ui, Math.Round(frac * 100f) + "%  -  Backspace to cancel", 834f, 58f, ClMuted, 0.5f, UiTextAlign.Right);
                UiWidgets.ProgressBar(ui, 446f, 80f, 388f, 10f, frac, ClAccent, Theme, 8);
            }

            // Toasts above the vitals panel.
            int toastCount = Math.Min(5, _toasts.Count);
            for (int k = 0; k < toastCount; k++)
            {
                ToastEntry t = _toasts[_toasts.Count - 1 - k];
                float a = Math.Max(0f, Math.Min(1f, t.Life / 0.8f));
                float ty = 522f - k * 25f;
                string msg = t.Text ?? string.Empty;
                if (msg.Length > 94) msg = msg.Substring(0, 91) + "...";
                float tw = Math.Min(520f, BitmapFont.MeasureWidth(msg, 0.52f) + 24f);
                ui.Rect(10f, ty, tw, 21f, new Color(7, 10, 15, (int)(190f * a)));
                ui.Rect(10f, ty, 3f, 21f, A(t.Color, (int)(230f * a)));
                Label(ui, msg, 20f, ty + 4f, A(t.Color, (int)(245f * a)), 0.52f, UiTextAlign.Left, false);
            }

            // Vitals panel.
            UiWidgets.Panel(ui, 10f, 540f, 304f, 170f, Theme, false, true);
            float vx = 22f, vw = 280f;
            Label(ui, p.Name.ToUpperInvariant() + "  -  " + p.Profession, vx, 549f, ClAccent, 0.6f);
            Label(ui, F1(InventorySystem.TotalWeight(p)) + " / " + F1(InventorySystem.CapacityKg(p)) + " kg" + (InventorySystem.IsOverburdened(p) ? " OVERLOADED" : string.Empty), vx + vw, 549f, InventorySystem.IsOverburdened(p) ? ClBad : ClMuted, 0.5f, UiTextAlign.Right);
            float hp = HealthSystem.OverallHealthPercent(p);
            float stamina = SurvivalSystem.MaxStamina(p) > 0f ? p.Survival.Stamina / SurvivalSystem.MaxStamina(p) : 0f;
            DrawBar(ui, vx, 568f, vw, "Health", hp / 100f, hp > 55f ? ClGood : hp > 25f ? ClWarn : ClBad, Math.Round(hp) + "%");
            DrawBar(ui, vx, 585f, vw, "Stamina", stamina, new Color(255, 214, 92, 255), Math.Round(p.Survival.Stamina) + "%");
            DrawBar(ui, vx, 602f, vw, "Hunger", p.Survival.Hunger / 100f, p.Survival.Hunger > 75f ? ClBad : ClWarn, Math.Round(p.Survival.Hunger) + "%");
            DrawBar(ui, vx, 619f, vw, "Thirst", p.Survival.Thirst / 100f, p.Survival.Thirst > 75f ? ClBad : new Color(104, 184, 240, 255), Math.Round(p.Survival.Thirst) + "%");
            DrawBar(ui, vx, 636f, vw, "Fatigue", p.Survival.Fatigue / 100f, p.Survival.Fatigue > 75f ? ClBad : new Color(174, 142, 232, 255), Math.Round(p.Survival.Fatigue) + "%");
            DrawBar(ui, vx, 653f, vw, "Sleep", p.Survival.Sleepiness / 100f, p.Survival.Sleepiness > 75f ? ClBad : new Color(134, 150, 232, 255), Math.Round(p.Survival.Sleepiness) + "%");
            string flags = "Temp " + F1(p.Survival.BodyTemperature) + " C  Pain " + Math.Round(p.Survival.Pain) + "  Stress " + Math.Round(p.Survival.Stress) + "  Fear " + Math.Round(p.Survival.Fear);
            Label(ui, flags, vx, 672f, p.Survival.Pain > 50f || p.Survival.BodyTemperature > 38.2f || p.Survival.BodyTemperature < 35.5f ? ClBad : ClMuted, 0.46f);
            string condition = SurvivalSystem.ConditionLabel(p) + (p.IsInfected ? "  -  INFECTED" + (p.InfectionSymptomatic ? " (symptomatic)" : " (incubating)") : string.Empty) + (p.Survival.IsSleeping ? "  -  SLEEPING" : string.Empty);
            Label(ui, condition, vx, 688f, p.IsInfected ? ClBad : SurvivalSystem.ConditionLabel(p) == "Strained" ? ClWarn : ClMuted, 0.46f);

            // Minimap.
            if (_config.Settings.ShowMinimap)
            {
                UiWidgets.Panel(ui, 1106f, 540f, 164f, 170f, Theme, false, true);
                Label(ui, "LOCAL MAP", 1118f, 548f, ClAccentSoft, 0.5f);
                DrawMapContent(ui, w, 1121f, 568f, 132f, 32, false);
                Label(ui, "M: full map", 1258f, 690f, ClMuted, 0.42f, UiTextAlign.Right);
            }

            // Vehicle dashboard.
            if (p.IsInVehicle)
            {
                Vehicle v = w.GetVehicle(p.VehicleId);
                if (v != null)
                {
                    UiWidgets.Panel(ui, 336f, 566f, 312f, 90f, Theme, true, true);
                    Label(ui, v.Name.ToUpperInvariant() + (v.EngineOn ? "  -  ENGINE ON" : "  -  ENGINE OFF"), 348f, 574f, ClAccent, 0.58f);
                    Label(ui, Math.Abs(v.Speed * 3.6f).ToString("0", Inv) + " km/h", 636f, 574f, ClText, 0.58f, UiTextAlign.Right);
                    DrawBar(ui, 348f, 594f, 284f, "Fuel", v.MaxFuel > 0f ? v.Fuel / v.MaxFuel : 0f, ClAccentSoft, F1(v.Fuel) + " L");
                    DrawBar(ui, 348f, 611f, 284f, "Engine", v.EngineHealth / 100f, v.EngineHealth > 35f ? ClGood : ClBad, Math.Round(v.EngineHealth) + "%");
                    DrawBar(ui, 348f, 628f, 284f, "Body", v.BodyHealth / 100f, v.BodyHealth > 35f ? ClGood : ClWarn, Math.Round(v.BodyHealth) + "%");
                }
            }

            // Context prompt and hotkey legend.
            if (_panel == ProjectZPanel.None)
            {
                string hint = ContextHint();
                if (_config.Settings.ShowHints && hint.Length > 0)
                {
                    float hw = Math.Min(760f, BitmapFont.MeasureWidth(hint, 0.58f) + 30f);
                    ui.Rect(640f - hw * 0.5f, 654f, hw, 24f, new Color(7, 10, 15, 195));
                    ui.Outline(640f - hw * 0.5f, 654f, hw, 24f, 1f, A(ClBorder, 180));
                    Label(ui, hint, 640f, 659f, ClText, 0.58f, UiTextAlign.Center, false);
                }
                Label(ui, "E Interact  -  F/Space Attack  -  R Reload  -  Q Shove  -  X Execute  -  G Vehicle  -  V Engine  -  Z Sleep", 650f, 682f, ClMuted, 0.46f, UiTextAlign.Center);
                Label(ui, "Tab Bag  -  H Health  -  C Craft  -  K Cook  -  B Build  -  M Map  -  O Radio  -  P People  -  U Vehicle  -  Esc Pause", 650f, 696f, ClMuted, 0.44f, UiTextAlign.Center);
            }
        }

        // ------------------------------------------------------------------
        //  Panels
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPanel(UiBatch ui)
        {
            WorldState w = _game.World; CharacterState p = w.Player;
            string title, subtitle;
            switch (_panel)
            {
                case ProjectZPanel.Inventory: title = "INVENTORY & CONTAINERS"; subtitle = "Weight limits, equipment, stacking, transfers and ground drops."; break;
                case ProjectZPanel.Health: title = "BODY & TREATMENT"; subtitle = "Localized injuries, bleeding, infection, bandages, splints, sutures and medicine."; break;
                case ProjectZPanel.Crafting: title = "CRAFTING"; subtitle = "Recipes use real materials, tools and skill; failures waste ingredients."; break;
                case ProjectZPanel.Cook: title = "COOKING & WATER"; subtitle = "Boil, purify and cook with pots and heat sources; food spoils over time."; break;
                case ProjectZPanel.Build: title = "BUILD & DISMANTLE"; subtitle = "Place structures within reach, reinforce doors/windows and recover materials."; break;
                case ProjectZPanel.Map: title = "CITY MAP"; subtitle = "Explored chunks, discovered buildings, vehicles, survivors and hostile movement."; break;
                case ProjectZPanel.Radio: title = "RADIO & FORECAST"; subtitle = "Broadcasts reveal locations and weather; the walkie-talkie contacts nearby survivors."; break;
                case ProjectZPanel.Survivors: title = "SURVIVORS & COMMUNITY"; subtitle = "Talk, gift, recruit and assign autonomous tasks; trust and morale matter."; break;
                case ProjectZPanel.Vehicle: title = "VEHICLE WORKSHOP"; subtitle = "Enter, start, refuel, repair panels, replace tyres and batteries, and manage cargo."; break;
                default: title = "PROJECT Z"; subtitle = string.Empty; break;
            }
            UiWidgets.ModalScrim(ui, DesignW, DesignH, 158, new Color(0, 0, 0, 255));
            UiWidgets.Panel(ui, 54f, 64f, 1172f, 620f, Theme, true, true);
            Label(ui, title, 82f, 78f, ClAccent, 0.95f);
            Label(ui, subtitle, 82f, 104f, ClMuted, 0.52f);
            if (Button(ui, 1108f, 78f, 98f, 30f, "CLOSE", false, true, 0.56f)) { TogglePanel(_panel); return; }
            string[] tabs = { "BAG", "HEALTH", "CRAFT", "COOK", "BUILD", "MAP", "RADIO", "PEOPLE", "VEHICLE" };
            ProjectZPanel[] panels = { ProjectZPanel.Inventory, ProjectZPanel.Health, ProjectZPanel.Crafting, ProjectZPanel.Cook, ProjectZPanel.Build, ProjectZPanel.Map, ProjectZPanel.Radio, ProjectZPanel.Survivors, ProjectZPanel.Vehicle };
            for (int i = 0; i < tabs.Length; i++)
            {
                float tx = 82f + i * 119.5f;
                if (Button(ui, tx, 128f, 116f, 30f, tabs[i], panels[i] == _panel, true, 0.56f))
                {
                    _panel = panels[i];
                    if (_panel == ProjectZPanel.Inventory) { _inventoryPage = 0; _containerPage = 0; }
                    if (_panel == ProjectZPanel.Health) _healthInjuryIndex = 0;
                    if (_panel == ProjectZPanel.Crafting) { _craftPage = 0; _craftSelected = 0; }
                    if (_panel == ProjectZPanel.Cook) { _cookPage = 0; _cookSelected = 0; }
                    if (_panel == ProjectZPanel.Build) { _buildPage = 0; _buildSelected = 0; }
                    if (_panel == ProjectZPanel.Radio) { _radioPage = 0; _radioSelected = 0; }
                    if (_panel == ProjectZPanel.Survivors) _survivorPage = 0;
                    break;
                }
            }
            ui.Rect(82f, 162f, 1116f, 1f, ClBorder);
            switch (_panel)
            {
                case ProjectZPanel.Inventory: DrawInventoryPanel(ui, w, p); break;
                case ProjectZPanel.Health: DrawHealthPanel(ui, w, p); break;
                case ProjectZPanel.Crafting: DrawCraftingPanel(ui, w, p); break;
                case ProjectZPanel.Cook: DrawCookingPanel(ui, w, p); break;
                case ProjectZPanel.Build: DrawBuildPanel(ui, w, p); break;
                case ProjectZPanel.Map: DrawMapPanel(ui, w, p); break;
                case ProjectZPanel.Radio: DrawRadioPanel(ui, w, p); break;
                case ProjectZPanel.Survivors: DrawSurvivorsPanel(ui, w, p); break;
                case ProjectZPanel.Vehicle: DrawVehiclePanel(ui, w, p); break;
            }
            if (_game.World.ActiveAction.Kind != ActionKind.None)
            {
                Label(ui, "Active: " + _game.World.ActiveAction.Label + " (" + Math.Round(_game.World.ActiveAction.Elapsed / Math.Max(0.01f, _game.World.ActiveAction.Duration) * 100f) + "%) - Backspace cancels", 82f, 674f, ClAccent, 0.5f);
            }
            else
            {
                Label(ui, "Press the same hotkey or Esc to close. The world keeps moving while these pages are open.", 82f, 674f, ClMuted, 0.48f);
            }
        }

        /// <summary>
        /// Draws the inventory panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        private void DrawInventoryPanel(UiBatch ui, WorldState w, CharacterState p)
        {
            float leftX = 82f, leftW = 508f, rightX = 614f, rightW = 568f, top = 172f;
            // Left: equipment, weight and backpack.
            Label(ui, "BACKPACK", leftX, top, ClAccentSoft, 0.6f);
            float weight = InventorySystem.TotalWeight(p), cap = InventorySystem.CapacityKg(p);
            Label(ui, F1(weight) + " / " + F1(cap) + " kg" + (InventorySystem.IsOverburdened(p) ? "  OVERLOADED" : string.Empty), leftX + leftW, top, InventorySystem.IsOverburdened(p) ? ClBad : ClText, 0.58f, UiTextAlign.Right);
            DrawBarSimple(ui, leftX, top + 18f, leftW, 8f, cap > 0f ? weight / cap : 0f, weight > cap ? ClBad : ClAccentSoft);
            string weapon = p.Equipment.Weapon != null ? ItemStackLabel(p.Equipment.Weapon) : "fists";
            string bag = p.Equipment.Bag != null ? ItemDatabase.Get(p.Equipment.Bag.ItemId)?.Name : "none";
            string light = p.Equipment.Light != null ? ItemDatabase.Get(p.Equipment.Light.ItemId)?.Name : "none";
            string body = p.Equipment.Body != null ? ItemDatabase.Get(p.Equipment.Body.ItemId)?.Name : "none";
            string head = p.Equipment.Head != null ? ItemDatabase.Get(p.Equipment.Head.ItemId)?.Name : "none";
            string feet = p.Equipment.Feet != null ? ItemDatabase.Get(p.Equipment.Feet.ItemId)?.Name : "none";
            Label(ui, "Weapon: " + weapon, leftX, top + 34f, ClText, 0.54f);
            Label(ui, "Bag: " + bag + "   Light: " + light, leftX, top + 52f, ClMuted, 0.52f);
            Label(ui, "Body: " + body + "   Head: " + head + "   Feet: " + feet, leftX, top + 70f, ClMuted, 0.5f);

            List<ItemStack> inv = p.Inventory.Items;
            const int invRows = 8;
            if (_inventorySelected >= inv.Count) _inventorySelected = Math.Max(0, inv.Count - 1);
            if (_inventorySelected < 0) _inventorySelected = 0;
            int invPages = Math.Max(1, (inv.Count + invRows - 1) / invRows);
            _inventoryPage = Math.Max(0, Math.Min(invPages - 1, _inventoryPage));
            float listY = top + 94f;
            if (inv.Count == 0) Label(ui, "Empty. Search containers and pick up supplies.", leftX + 6f, listY + 12f, ClMuted, 0.58f);
            for (int row = 0; row < invRows; row++)
            {
                int idx = _inventoryPage * invRows + row;
                if (idx >= inv.Count) break;
                ItemStack stack = inv[idx];
                ItemDefinition def = ItemDatabase.Get(stack.ItemId);
                float ry = listY + row * 32f;
                bool hover = Hover(leftX, ry, leftW, 30f);
                bool selected = idx == _inventorySelected;
                ui.Rect(leftX, ry, leftW, 30f, selected ? new Color(54, 58, 48, 250) : hover ? new Color(30, 40, 56, 245) : new Color(17, 23, 33, 235));
                ui.Rect(leftX, ry, 3f, 30f, def != null && def.Category == ItemCategory.Weapon ? ClWarn : def != null && def.Category == ItemCategory.Medical ? ClGood : def != null && def.Category == ItemCategory.Food ? ClAccent : ClBorder);
                Label(ui, ItemStackLabel(stack), leftX + 10f, ry + 6f, selected ? ClAccent : ClText, 0.56f);
                Label(ui, F1(InventorySystem.StackWeight(stack)) + " kg", leftX + leftW - 8f, ry + 6f, ClMuted, 0.5f, UiTextAlign.Right);
                if (hover && _leftPressed && !_blockUiInput) { _leftPressed = false; _inventorySelected = idx; Sfx("Audio/sfx_button.wav", 0.3f); }
            }
            float navY = listY + invRows * 32f + 4f;
            if (Button(ui, leftX, navY, 72f, 26f, "PREV", false, _inventoryPage > 0, 0.52f)) _inventoryPage = Math.Max(0, _inventoryPage - 1);
            Label(ui, "Page " + (_inventoryPage + 1) + " / " + invPages, leftX + leftW * 0.5f, navY + 6f, ClMuted, 0.52f, UiTextAlign.Center);
            if (Button(ui, leftX + leftW - 72f, navY, 72f, 26f, "NEXT", false, _inventoryPage < invPages - 1, 0.52f)) _inventoryPage = Math.Min(invPages - 1, _inventoryPage + 1);

            ItemStack selectedStack = inv.Count > 0 && _inventorySelected < inv.Count ? inv[_inventorySelected] : null;
            ItemDefinition selectedDef = selectedStack != null ? ItemDatabase.Get(selectedStack.ItemId) : null;
            WorldContainer container = FindNearbyContainer(2.6f);
            float actionY = navY + 36f;
            string useLabel = selectedDef == null ? "USE" : selectedDef.IsFood ? "EAT / DRINK" : selectedDef.Medical != MedicalEffect.None ? "USE MEDICAL" : InventorySystem.SlotFor(selectedDef).HasValue ? "EQUIP" : selectedDef.Category == ItemCategory.Book ? "READ" : "NO USE";
            if (Button(ui, leftX, actionY, 142f, 34f, useLabel, false, selectedStack != null, 0.56f))
            {
                if (selectedStack != null)
                {
                    if (selectedDef != null && selectedDef.IsFood) { bool ok = FoodSystem.Eat(w, p, selectedStack); Sfx(selectedDef.IsDrink ? "Audio/sfx_drink.wav" : "Audio/sfx_eat.wav", 0.5f); ShowToast(ok ? "Consumed " + selectedDef.Name + "." : "Cannot consume that.", ok ? ClGood : ClBad); }
                    else if (selectedDef != null && selectedDef.Medical != MedicalEffect.None) _game.UseMedicalNow(selectedStack.ItemId);
                    else if (selectedDef != null && InventorySystem.SlotFor(selectedDef).HasValue) { bool ok = InventorySystem.Equip(p, selectedStack); ShowToast(ok ? "Equipped " + selectedDef.Name + "." : "Cannot equip while overloaded.", ok ? ClGood : ClBad); Sfx("Audio/sfx_pickup.wav", 0.4f); }
                    else if (selectedDef != null && selectedDef.Category == ItemCategory.Book) _game.BeginReadBook(selectedStack.ItemId);
                    else ShowToast("This item is used for crafting, building or vehicle repairs.", ClMuted, 2.2f);
                }
            }
            if (Button(ui, leftX + 150f, actionY, 110f, 34f, "DROP 1", false, selectedStack != null && selectedStack.Quantity >= 1, 0.56f))
            {
                if (selectedStack != null) { InventorySystem.DropFromInventory(w, p, selectedStack.ItemId, 1); Sfx("Audio/sfx_pickup.wav", 0.3f); }
            }
            if (Button(ui, leftX + 268f, actionY, 120f, 34f, "TO CRATE", false, selectedStack != null && container != null && container.Searched, 0.56f))
            {
                if (selectedStack != null && container != null)
                {
                    int moved = InventorySystem.TransferFromCharacter(p, container, selectedStack, 1);
                    ShowToast(moved > 0 ? "Stored " + ItemDisplayName(selectedStack.ItemId) + "." : "No room in the container.", moved > 0 ? ClGood : ClBad, 2.4f);
                }
            }
            if (Button(ui, leftX + 396f, actionY, 112f, 34f, "DROP 5", false, selectedStack != null && selectedStack.Quantity >= 1, 0.56f))
            {
                if (selectedStack != null) InventorySystem.DropFromInventory(w, p, selectedStack.ItemId, Math.Min(5, selectedStack.Quantity));
            }
            if (selectedDef != null) DrawWrapped(ui, selectedDef.Description, leftX, actionY + 44f, leftW, ClMuted, 0.52f, 2);

            // Right: nearby container.
            Label(ui, "CONTAINER", rightX, top, ClAccentSoft, 0.6f);
            if (container == null)
            {
                DrawWrapped(ui, "No container within reach. Stand next to a crate, fridge, wardrobe, drawer, locker or shelf and press E to search or browse it.", rightX, top + 34f, rightW, ClMuted, 0.6f, 3);
                Label(ui, "Tip: search takes time and makes a little noise. Searching a building's containers is the main source of food, tools and medicine.", rightX, top + 102f, ClMuted, 0.52f);
                return;
            }
            Label(ui, container.Name + (container.BuildingId >= 0 ? "  -  " + (w.GetBuilding(container.BuildingId)?.Name ?? "building") : string.Empty), rightX, top + 24f, ClText, 0.62f);
            if (!container.Searched)
            {
                DrawWrapped(ui, "This container has not been searched yet. Search it to reveal its contents. Searching is a timed action and can attract infected nearby.", rightX, top + 56f, rightW, ClMuted, 0.58f, 2);
                if (Button(ui, rightX, top + 118f, 190f, 38f, "SEARCH CONTAINER", true, true, 0.58f)) _game.BeginSearchContainer(container.Id);
                return;
            }
            float cw = container.Items.Sum(s => InventorySystem.StackWeight(s));
            Label(ui, "Searched  -  " + F1(cw) + " / " + F1(container.CapacityKg) + " kg", rightX, top + 42f, ClMuted, 0.54f);
            List<ItemStack> citems = container.Items;
            if (_containerSelected >= citems.Count) _containerSelected = Math.Max(0, citems.Count - 1);
            if (_containerSelected < 0) _containerSelected = 0;
            int cpages = Math.Max(1, (citems.Count + invRows - 1) / invRows);
            _containerPage = Math.Max(0, Math.Min(cpages - 1, _containerPage));
            float cListY = top + 66f;
            if (citems.Count == 0) Label(ui, "Empty.", rightX + 6f, cListY + 12f, ClMuted, 0.6f);
            for (int row = 0; row < invRows; row++)
            {
                int idx = _containerPage * invRows + row;
                if (idx >= citems.Count) break;
                ItemStack stack = citems[idx];
                ItemDefinition def = ItemDatabase.Get(stack.ItemId);
                float ry = cListY + row * 30f;
                bool hover = Hover(rightX, ry, rightW, 28f);
                bool selected = idx == _containerSelected;
                ui.Rect(rightX, ry, rightW, 28f, selected ? new Color(54, 58, 48, 250) : hover ? new Color(30, 40, 56, 245) : new Color(17, 23, 33, 235));
                ui.Rect(rightX, ry, 3f, 28f, def != null && def.Category == ItemCategory.Medical ? ClGood : def != null && def.Category == ItemCategory.Food ? ClAccent : ClBorder);
                Label(ui, ItemStackLabel(stack), rightX + 10f, ry + 5f, selected ? ClAccent : ClText, 0.56f);
                Label(ui, F1(InventorySystem.StackWeight(stack)) + " kg", rightX + rightW - 8f, ry + 5f, ClMuted, 0.5f, UiTextAlign.Right);
                if (hover && _leftPressed && !_blockUiInput) { _leftPressed = false; _containerSelected = idx; Sfx("Audio/sfx_button.wav", 0.3f); }
            }
            float cNavY = cListY + invRows * 30f + 2f;
            if (Button(ui, rightX, cNavY, 72f, 26f, "PREV", false, _containerPage > 0, 0.52f)) _containerPage = Math.Max(0, _containerPage - 1);
            Label(ui, "Page " + (_containerPage + 1) + " / " + cpages, rightX + rightW * 0.5f, cNavY + 6f, ClMuted, 0.52f, UiTextAlign.Center);
            if (Button(ui, rightX + rightW - 72f, cNavY, 72f, 26f, "NEXT", false, _containerPage < cpages - 1, 0.52f)) _containerPage = Math.Min(cpages - 1, _containerPage + 1);
            ItemStack csel = citems.Count > 0 && _containerSelected < citems.Count ? citems[_containerSelected] : null;
            float cActY = cNavY + 36f;
            if (Button(ui, rightX, cActY, 126f, 34f, "TAKE 1", false, csel != null, 0.56f))
            {
                if (csel != null)
                {
                    int moved = InventorySystem.TransferToCharacter(p, container, csel, 1);
                    ShowToast(moved > 0 ? "Took " + ItemDisplayName(csel.ItemId) + "." : "Too heavy to carry more.", moved > 0 ? ClGood : ClBad, 2.4f);
                    if (moved > 0) Sfx("Audio/sfx_pickup.wav", 0.35f);
                }
            }
            if (Button(ui, rightX + 136f, cActY, 142f, 34f, "TAKE STACK", false, csel != null, 0.56f))
            {
                if (csel != null)
                {
                    int want = csel.Quantity;
                    int moved = InventorySystem.TransferToCharacter(p, container, csel, want);
                    ShowToast(moved > 0 ? "Took " + ItemDisplayName(csel.ItemId) + " x" + moved + "." : "No room or too heavy.", moved > 0 ? ClGood : ClBad, 2.4f);
                }
            }
            Label(ui, "Searched containers can be looted at any time; unsearched ones require E.", rightX, cActY + 44f, ClMuted, 0.5f);
        }

        /// <summary>
        /// Draws the health panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        private void DrawHealthPanel(UiBatch ui, WorldState w, CharacterState p)
        {
            float top = 172f;
            // Body parts.
            Label(ui, "BODY", 82f, top, ClAccentSoft, 0.6f);
            float hp = HealthSystem.OverallHealthPercent(p);
            Label(ui, "Overall " + Math.Round(hp) + "%  -  " + SurvivalSystem.ConditionLabel(p), 82f, top + 22f, hp > 60f ? ClGood : hp > 30f ? ClWarn : ClBad, 0.56f);
            DrawBarSimple(ui, 82f, top + 42f, 330f, 8f, hp / 100f, hp > 60f ? ClGood : hp > 30f ? ClWarn : ClBad);
            if (p.Body.Count == 0) p.EnsureBody();
            _healthPartIndex = Math.Max(0, Math.Min(p.Body.Count - 1, _healthPartIndex));
            for (int i = 0; i < p.Body.Count; i++)
            {
                BodyPartState part = p.Body[i];
                float ry = top + 62f + i * 29f;
                bool hover = Hover(82f, ry, 330f, 26f);
                bool selected = i == _healthPartIndex;
                float frac = part.MaxHp > 0f ? Math.Max(0f, Math.Min(1f, part.Hp / part.MaxHp)) : 0f;
                ui.Rect(82f, ry, 330f, 26f, selected ? new Color(54, 58, 48, 250) : hover ? new Color(30, 40, 56, 245) : new Color(17, 23, 33, 235));
                Label(ui, EnumNames.BodyPartName(part.Part), 92f, ry + 5f, selected ? ClAccent : ClText, 0.54f);
                DrawBarSimple(ui, 196f, ry + 9f, 136f, 8f, frac, frac > 0.55f ? ClGood : frac > 0.25f ? ClWarn : ClBad);
                string note = part.Injuries.Count > 0 ? part.Injuries.Count + " inj" : string.Empty;
                Label(ui, Math.Round(part.Hp) + "% " + note, 404f, ry + 5f, part.Injuries.Count > 0 ? ClWarn : ClMuted, 0.48f, UiTextAlign.Right);
                if (hover && _leftPressed && !_blockUiInput) { _leftPressed = false; _healthPartIndex = i; _healthInjuryIndex = 0; Sfx("Audio/sfx_button.wav", 0.3f); }
            }

            // Selected part injuries and treatments.
            BodyPartState current = p.Body[_healthPartIndex];
            Label(ui, "INJURIES - " + EnumNames.BodyPartName(current.Part).ToUpperInvariant(), 432f, top, ClAccentSoft, 0.6f);
            Label(ui, "Bleeding wounds: " + TestSupportBleedingCount(p) + "   Pain: " + Math.Round(p.Survival.Pain) + "   Stamina cap: " + Math.Round(SurvivalSystem.MaxStamina(p)) + "%", 432f, top + 20f, ClMuted, 0.5f);
            if (current.Injuries.Count == 0)
            {
                DrawWrapped(ui, "No injuries on this body part. Deep wounds, fractures, bites and infections will appear here as they happen.", 432f, top + 54f, 470f, ClMuted, 0.58f, 3);
            }
            else
            {
                if (_healthInjuryIndex >= current.Injuries.Count) _healthInjuryIndex = 0;
                for (int i = 0; i < current.Injuries.Count && i < 4; i++)
                {
                    Injury inj = current.Injuries[i];
                    float ry = top + 48f + i * 104f;
                    UiWidgets.Panel(ui, 432f, ry, 470f, 96f, Theme, i == _healthInjuryIndex, false);
                    Label(ui, EnumNames.InjuryName(inj.Type) + "  (" + Math.Round(inj.Severity * 100f) + "%)", 444f, ry + 6f, ClText, 0.56f);
                    string flags = "Bleed " + F1(inj.BleedingRate) + "/h  " + (inj.Bandaged ? "Bandaged " : string.Empty) + (inj.Disinfected ? "Clean " : string.Empty) + (inj.Splinted ? "Splinted " : string.Empty) + (inj.Sutured ? "Sutured " : string.Empty) + (inj.WoundInfected ? "INFECTED" : string.Empty);
                    Label(ui, flags, 444f, ry + 24f, inj.WoundInfected || inj.BleedingRate > 0f ? ClBad : ClMuted, 0.46f);
                    List<string> treatments = new List<string>();
                    for (int k = 0; k < p.Inventory.Items.Count; k++)
                    {
                        string id = p.Inventory.Items[k].ItemId;
                        if (treatments.Contains(id)) continue;
                        if (HealthSystem.CanTreatWith(p, inj, id)) treatments.Add(id);
                        if (treatments.Count >= 3) break;
                    }
                    if (treatments.Count == 0)
                    {
                        Label(ui, "No suitable supplies carried. Search medical buildings or craft bandages.", 444f, ry + 54f, ClMuted, 0.48f);
                    }
                    else
                    {
                        float bw = Math.Min(150f, (458f - (treatments.Count - 1) * 4f) / treatments.Count);
                        for (int k = 0; k < treatments.Count; k++)
                        {
                            string id = treatments[k];
                            ItemDefinition def = ItemDatabase.Get(id);
                            int have = InventorySystem.CountItem(p.Inventory, id);
                            string label = (def != null ? def.Name : id) + " (" + have + ")";
                            if (Button(ui, 444f + k * (bw + 4f), ry + 52f, bw, 30f, label, false, true, 0.46f))
                            {
                                _game.BeginTreatInjury(current.Part, inj.Id, id);
                                Sfx("Audio/sfx_heal.wav", 0.35f);
                                _healthInjuryIndex = i;
                            }
                        }
                    }
                }
            }

            // Medicine use and infection summary.
            float mx = 920f, mw = 262f;
            Label(ui, "QUICK MEDICINE", mx, top, ClAccentSoft, 0.6f);
            List<string> meds = UniqueMedicalItems(p);
            if (meds.Count == 0) DrawWrapped(ui, "No medical items in your pack.", mx, top + 28f, mw, ClMuted, 0.54f, 2);
            for (int i = 0; i < meds.Count && i < 8; i++)
            {
                string id = meds[i];
                ItemDefinition def = ItemDatabase.Get(id);
                string label = (def != null ? def.Name : id) + " x" + InventorySystem.CountItem(p.Inventory, id);
                if (Button(ui, mx, top + 28f + i * 36f, mw, 30f, "USE " + label, false, true, 0.46f)) _game.UseMedicalNow(id);
            }
            float iy = top + 318f;
            UiWidgets.Panel(ui, mx, iy, mw, 170f, Theme, p.IsInfected, false);
            Label(ui, "INFECTION", mx + 12f, iy + 8f, p.IsInfected ? ClBad : ClMuted, 0.56f);
            if (!p.IsInfected)
            {
                DrawWrapped(ui, "No active zombie infection. Bites carry the highest transmission risk; disinfect and bandage wounds quickly.", mx + 12f, iy + 36f, mw - 24f, ClMuted, 0.5f, 4);
            }
            else
            {
                Label(ui, p.InfectionSymptomatic ? "SYMPTOMATIC - terminal" : "Incubating", mx + 12f, iy + 34f, p.InfectionSymptomatic ? ClBad : ClWarn, 0.58f);
                Label(ui, "Elapsed " + F1(p.InfectionTimeHours) + "h / " + F1(p.InfectionTotalHours) + "h", mx + 12f, iy + 56f, ClText, 0.5f);
                Label(ui, p.InfectionSymptomatic ? "Terminal in " + F1(p.InfectionTerminalRemaining) + "h" : "Symptoms in " + F1(p.InfectionIncubationRemaining) + "h", mx + 12f, iy + 78f, ClBad, 0.52f);
                Label(ui, "Fever " + F1(p.InfectionFever) + " C", mx + 12f, iy + 100f, ClText, 0.5f);
                DrawWrapped(ui, "Antibiotics can settle wound infections, but the zombie virus is terminal. Decide what to do with the time you have.", mx + 12f, iy + 124f, mw - 24f, ClMuted, 0.46f, 3);
            }
            Label(ui, "Temperature " + F1(p.Survival.BodyTemperature) + " C  -  antibiotics " + F1(p.Survival.AntibioticHours) + "h  -  painkillers " + F1(p.Survival.PainkillerHours) + "h", 82f, 636f, ClMuted, 0.48f);
        }

        /// <summary>
        /// Tests the support bleeding count using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The </returns>
        private static int TestSupportBleedingCount(CharacterState c)
        {
            int n = 0;
            for (int p = 0; p < c.Body.Count; p++)
                for (int i = 0; i < c.Body[p].Injuries.Count; i++)
                    if (c.Body[p].Injuries[i].BleedingRate > 0f && !c.Body[p].Injuries[i].Bandaged && !c.Body[p].Injuries[i].Sutured) n++;
            return n;
        }

        /// <summary>
        /// Draws the crafting panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        private void DrawCraftingPanel(UiBatch ui, WorldState w, CharacterState p)
        {
            IReadOnlyList<RecipeDefinition> recipes = RecipeDatabase.All;
            const int rows = 9;
            int pages = Math.Max(1, (recipes.Count + rows - 1) / rows);
            _craftPage = Math.Max(0, Math.Min(pages - 1, _craftPage));
            if (_craftSelected >= recipes.Count) _craftSelected = 0;
            float top = 174f;
            Label(ui, "RECIPES", 82f, top, ClAccentSoft, 0.6f);
            for (int row = 0; row < rows; row++)
            {
                int idx = _craftPage * rows + row;
                if (idx >= recipes.Count) break;
                RecipeDefinition r = recipes[idx];
                float ry = top + 26f + row * 40f;
                bool selected = idx == _craftSelected;
                bool hover = Hover(82f, ry, 520f, 36f);
                bool can = CraftingSystem.CanCraft(p, r);
                ui.Rect(82f, ry, 520f, 36f, selected ? new Color(54, 58, 48, 250) : hover ? new Color(30, 40, 56, 245) : new Color(17, 23, 33, 235));
                ui.Rect(82f, ry, 3f, 36f, can ? ClGood : ClBorder);
                Label(ui, r.Name, 94f, ry + 5f, selected ? ClAccent : ClText, 0.56f);
                Label(ui, r.IsDisassembly ? "Disassemble" : EnumNames.SkillName(r.Skill) + " " + r.MinSkill, 94f, ry + 20f, ClMuted, 0.44f);
                Label(ui, can ? "READY" : "MISSING", 590f, ry + 9f, can ? ClGood : ClMuted, 0.48f, UiTextAlign.Right);
                if (hover && _leftPressed && !_blockUiInput) { _leftPressed = false; _craftSelected = idx; Sfx("Audio/sfx_button.wav", 0.3f); }
            }
            float navY = top + 26f + rows * 40f + 2f;
            if (Button(ui, 82f, navY, 76f, 28f, "PREV", false, _craftPage > 0, 0.52f)) _craftPage = Math.Max(0, _craftPage - 1);
            Label(ui, "Page " + (_craftPage + 1) + " / " + pages, 342f, navY + 7f, ClMuted, 0.52f, UiTextAlign.Center);
            if (Button(ui, 526f, navY, 76f, 28f, "NEXT", false, _craftPage < pages - 1, 0.52f)) _craftPage = Math.Min(pages - 1, _craftPage + 1);

            if (_craftSelected < 0 || _craftSelected >= recipes.Count) return;
            RecipeDefinition recipe = recipes[_craftSelected];
            float rx = 626f, rw = 556f;
            UiWidgets.Panel(ui, rx, top, rw, 456f, Theme, true, false);
            Label(ui, recipe.Name, rx + 16f, top + 12f, ClAccent, 0.82f);
            DrawWrapped(ui, recipe.Description, rx + 16f, top + 44f, rw - 32f, ClText, 0.58f, 3);
            float y = top + 108f;
            Label(ui, "INGREDIENTS", rx + 16f, y, ClAccentSoft, 0.56f); y += 24f;
            foreach (KeyValuePair<string, int> kv in recipe.Ingredients)
            {
                int have = InventorySystem.CountItem(p.Inventory, kv.Key);
                ui.Rect(rx + 16f, y, rw - 32f, 26f, new Color(18, 24, 34, 230));
                Label(ui, ItemDisplayName(kv.Key), rx + 26f, y + 5f, have >= kv.Value ? ClText : ClBad, 0.54f);
                Label(ui, have + " / " + kv.Value, rx + rw - 26f, y + 5f, have >= kv.Value ? ClGood : ClBad, 0.52f, UiTextAlign.Right);
                y += 30f;
            }
            y += 8f;
            string tools = recipe.Tools.Length > 0 ? string.Join(", ", recipe.Tools) : "none";
            Label(ui, "Tools: " + tools, rx + 16f, y, ClMuted, 0.52f); y += 22f;
            Label(ui, "Skill: " + EnumNames.SkillName(recipe.Skill) + " " + recipe.MinSkill + "  (yours " + p.Skills.Level(recipe.Skill) + ")", rx + 16f, y, ClMuted, 0.52f); y += 22f;
            Label(ui, "Time: " + F1(recipe.TimeSeconds) + "s   Failure: " + Math.Round(recipe.FailureChance * 100f) + "%", rx + 16f, y, ClMuted, 0.52f); y += 28f;
            string outputs = string.Join(", ", recipe.Outputs.Select(o => ItemDisplayName(o.ItemId) + (o.Quantity > 1 ? " x" + o.Quantity : string.Empty)));
            Label(ui, "Produces: " + outputs, rx + 16f, y, ClGood, 0.54f);
            string missing = CraftingSystem.MissingRequirement(p, recipe);
            Label(ui, string.IsNullOrEmpty(missing) ? "Ready to craft." : "Missing: " + missing, rx + 16f, top + 372f, string.IsNullOrEmpty(missing) ? ClGood : ClWarn, 0.56f);
            if (Button(ui, rx + 16f, top + 404f, 200f, 38f, recipe.IsDisassembly ? "DISASSEMBLE" : "CRAFT ITEM", true, string.IsNullOrEmpty(missing), 0.64f)) _game.BeginCraft(recipe.Id);
            Label(ui, "Crafting takes time and roots you in place.", rx + 232f, top + 414f, ClMuted, 0.46f);
        }

        /// <summary>
        /// Draws the cooking panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        private void DrawCookingPanel(UiBatch ui, WorldState w, CharacterState p)
        {
            IReadOnlyList<CookingRecipe> recipes = FoodSystem.AllCookingRecipes;
            const int rows = 8;
            int pages = Math.Max(1, (recipes.Count + rows - 1) / rows);
            _cookPage = Math.Max(0, Math.Min(pages - 1, _cookPage));
            if (_cookSelected >= recipes.Count) _cookSelected = 0;
            float top = 174f;
            Label(ui, "COOKING RECIPES", 82f, top, ClAccentSoft, 0.6f);
            for (int row = 0; row < rows; row++)
            {
                int idx = _cookPage * rows + row;
                if (idx >= recipes.Count) break;
                CookingRecipe r = recipes[idx];
                float ry = top + 26f + row * 42f;
                bool selected = idx == _cookSelected;
                bool hover = Hover(82f, ry, 520f, 38f);
                bool can = FoodSystem.CanCook(w, p, r);
                ui.Rect(82f, ry, 520f, 38f, selected ? new Color(54, 58, 48, 250) : hover ? new Color(30, 40, 56, 245) : new Color(17, 23, 33, 235));
                ui.Rect(82f, ry, 3f, 38f, can ? ClGood : ClBorder);
                Label(ui, r.Name, 94f, ry + 5f, selected ? ClAccent : ClText, 0.58f);
                Label(ui, "Produces " + ItemDisplayName(r.ResultItemId) + "  -  " + F1(r.TimeSeconds) + "s", 94f, ry + 21f, ClMuted, 0.44f);
                Label(ui, can ? "READY" : "MISSING", 590f, ry + 10f, can ? ClGood : ClMuted, 0.48f, UiTextAlign.Right);
                if (hover && _leftPressed && !_blockUiInput) { _leftPressed = false; _cookSelected = idx; Sfx("Audio/sfx_button.wav", 0.3f); }
            }
            float navY = top + 26f + rows * 42f + 2f;
            if (Button(ui, 82f, navY, 76f, 28f, "PREV", false, _cookPage > 0, 0.52f)) _cookPage = Math.Max(0, _cookPage - 1);
            Label(ui, "Page " + (_cookPage + 1) + " / " + pages, 342f, navY + 7f, ClMuted, 0.52f, UiTextAlign.Center);
            if (Button(ui, 526f, navY, 76f, 28f, "NEXT", false, _cookPage < pages - 1, 0.52f)) _cookPage = Math.Min(pages - 1, _cookPage + 1);

            if (_cookSelected < 0 || _cookSelected >= recipes.Count) return;
            CookingRecipe recipe = recipes[_cookSelected];
            float rx = 626f, rw = 556f;
            UiWidgets.Panel(ui, rx, top, rw, 448f, Theme, true, false);
            Label(ui, recipe.Name, rx + 16f, top + 12f, ClAccent, 0.82f);
            DrawWrapped(ui, recipe.Description, rx + 16f, top + 44f, rw - 32f, ClText, 0.58f, 3);
            float y = top + 110f;
            Label(ui, "INGREDIENTS", rx + 16f, y, ClAccentSoft, 0.56f); y += 24f;
            foreach (KeyValuePair<string, int> kv in recipe.Ingredients)
            {
                int have = InventorySystem.CountItem(p.Inventory, kv.Key);
                ui.Rect(rx + 16f, y, rw - 32f, 26f, new Color(18, 24, 34, 230));
                Label(ui, ItemDisplayName(kv.Key), rx + 26f, y + 5f, have >= kv.Value ? ClText : ClBad, 0.54f);
                Label(ui, have + " / " + kv.Value, rx + rw - 26f, y + 5f, have >= kv.Value ? ClGood : ClBad, 0.52f, UiTextAlign.Right);
                y += 32f;
            }
            y += 12f;
            string tools = recipe.Tools.Length > 0 ? string.Join(", ", recipe.Tools) : "none";
            Label(ui, "Tools: " + tools, rx + 16f, y, ClMuted, 0.54f); y += 24f;
            Label(ui, "Produces: " + ItemDisplayName(recipe.ResultItemId), rx + 16f, y, ClGood, 0.56f); y += 26f;
            bool canCook = FoodSystem.CanCook(w, p, recipe);
            Label(ui, canCook ? "Ready to cook." : "Missing ingredients, a cooking pot or a heat source (lighter, matches, stove or powered generator).", rx + 16f, top + 318f, canCook ? ClGood : ClWarn, 0.54f);
            if (Button(ui, rx + 16f, top + 372f, 200f, 40f, "COOK / PREPARE", true, canCook, 0.64f)) _game.BeginCooking(recipe.Id);
            Label(ui, "Boiled and purified water is safe; raw meat and fish carry food poisoning risk.", rx + 16f, top + 426f, ClMuted, 0.46f);
        }

        /// <summary>
        /// Draws the build panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        private void DrawBuildPanel(UiBatch ui, WorldState w, CharacterState p)
        {
            ConstructionType[] types = ConstructionCatalog.BuildableTypes;
            const int rows = 9;
            int pages = Math.Max(1, (types.Length + rows - 1) / rows);
            _buildPage = Math.Max(0, Math.Min(pages - 1, _buildPage));
            if (_buildSelected >= types.Length) _buildSelected = 0;
            float top = 174f;
            // Target tile: mouse world tile if nearby, otherwise tile in front of the player.
            float ts = Ts;
            int targetX = p.TileX + (int)Math.Round(p.FacingX), targetY = p.TileY + (int)Math.Round(p.FacingY);
            if (_mouseValid)
            {
                int mx = (int)Math.Floor((_mouseX + _cameraX) / ts), my = (int)Math.Floor((_mouseY + _cameraY) / ts);
                float ddx = (mx + 0.5f) * ts - p.X, ddy = (my + 0.5f) * ts - p.Y;
                if (Math.Sqrt(ddx * ddx + ddy * ddy) <= 2.35f * ts) { targetX = mx; targetY = my; }
            }
            Label(ui, "STRUCTURES", 82f, top, ClAccentSoft, 0.6f);
            Label(ui, "Target tile: " + targetX + ", " + targetY + " (move mouse nearby to aim)", 602f, top, ClMuted, 0.5f, UiTextAlign.Right);
            for (int row = 0; row < rows; row++)
            {
                int idx = _buildPage * rows + row;
                if (idx >= types.Length) break;
                ConstructionType type = types[idx];
                ConstructionDefinition def = ConstructionCatalog.Get(type);
                float ry = top + 26f + row * 38f;
                bool selected = idx == _buildSelected;
                bool hover = Hover(82f, ry, 520f, 34f);
                bool can = ConstructionSystem.CanBuild(w, p, type, targetX, targetY, out _);
                ui.Rect(82f, ry, 520f, 34f, selected ? new Color(54, 58, 48, 250) : hover ? new Color(30, 40, 56, 245) : new Color(17, 23, 33, 235));
                ui.Rect(82f, ry, 3f, 34f, can ? ClGood : ClBorder);
                Label(ui, def.Name, 94f, ry + 4f, selected ? ClAccent : ClText, 0.56f);
                Label(ui, EnumNames.SkillName(def.Skill) + " " + def.MinSkill + "  -  " + F1(def.TimeSeconds) + "s", 94f, ry + 19f, ClMuted, 0.43f);
                Label(ui, can ? "READY" : "BLOCKED", 590f, ry + 8f, can ? ClGood : ClMuted, 0.46f, UiTextAlign.Right);
                if (hover && _leftPressed && !_blockUiInput) { _leftPressed = false; _buildSelected = idx; Sfx("Audio/sfx_button.wav", 0.3f); }
            }
            float navY = top + 26f + rows * 38f + 2f;
            if (Button(ui, 82f, navY, 76f, 28f, "PREV", false, _buildPage > 0, 0.52f)) _buildPage = Math.Max(0, _buildPage - 1);
            Label(ui, "Page " + (_buildPage + 1) + " / " + pages, 342f, navY + 7f, ClMuted, 0.52f, UiTextAlign.Center);
            if (Button(ui, 526f, navY, 76f, 28f, "NEXT", false, _buildPage < pages - 1, 0.52f)) _buildPage = Math.Min(pages - 1, _buildPage + 1);

            ConstructionType selType = types[Math.Max(0, Math.Min(types.Length - 1, _buildSelected))];
            ConstructionDefinition selDef = ConstructionCatalog.Get(selType);
            float rx = 626f, rw = 556f;
            UiWidgets.Panel(ui, rx, top, rw, 300f, Theme, true, false);
            Label(ui, selDef.Name, rx + 16f, top + 12f, ClAccent, 0.82f);
            DrawWrapped(ui, selDef.Description, rx + 16f, top + 44f, rw - 32f, ClText, 0.58f, 2);
            float y = top + 98f;
            Label(ui, "MATERIALS", rx + 16f, y, ClAccentSoft, 0.54f); y += 22f;
            foreach (KeyValuePair<string, int> kv in selDef.Materials)
            {
                int have = InventorySystem.CountItem(p.Inventory, kv.Key);
                Label(ui, ItemDisplayName(kv.Key), rx + 24f, y, have >= kv.Value ? ClText : ClBad, 0.52f);
                Label(ui, have + " / " + kv.Value, rx + rw - 24f, y, have >= kv.Value ? ClGood : ClBad, 0.52f, UiTextAlign.Right);
                y += 23f;
            }
            y += 6f;
            string tools = selDef.Tools.Length > 0 ? string.Join(", ", selDef.Tools) : "none";
            Label(ui, "Tools: " + tools + "   Skill: " + EnumNames.SkillName(selDef.Skill) + " " + selDef.MinSkill, rx + 16f, y, ClMuted, 0.5f); y += 22f;
            Label(ui, "Time: " + F1(selDef.TimeSeconds) + "s   Tile: " + targetX + ", " + targetY, rx + 16f, y, ClMuted, 0.5f);
            bool canBuild = ConstructionSystem.CanBuild(w, p, selType, targetX, targetY, out string reason);
            Label(ui, canBuild ? "Ready to build on the target tile." : "Cannot build: " + reason, rx + 16f, top + 232f, canBuild ? ClGood : ClWarn, 0.54f);
            if (Button(ui, rx + 16f, top + 258f, 190f, 36f, "BUILD HERE", true, canBuild, 0.62f)) _game.BeginBuild(selType, targetX, targetY);
            if (selType == ConstructionType.Barricade) Label(ui, "Barricades go on doors or windows inside reach and stack up to 320 HP.", rx + 218f, top + 266f, ClMuted, 0.44f);
            else if (selType == ConstructionType.Storage) Label(ui, "Places a real 40 kg crate you can fill and loot.", rx + 218f, top + 266f, ClMuted, 0.44f);

            // Nearby player-built structures for disassembly.
            UiWidgets.Panel(ui, rx, top + 312f, rw, 144f, Theme, false, false);
            Label(ui, "PLAYER-BUILT STRUCTURES NEARBY", rx + 16f, top + 322f, ClAccentSoft, 0.56f);
            ConstructionRecord nearest = null; float best = 2.2f * ts;
            for (int i = 0; i < w.Constructions.Count; i++)
            {
                ConstructionRecord rec = w.Constructions[i];
                float dx = (rec.TileX + 0.5f) * ts - p.X, dy = (rec.TileY + 0.5f) * ts - p.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d <= best) { best = d; nearest = rec; }
            }
            if (nearest == null)
            {
                DrawWrapped(ui, "No player-made structure within 2.2 tiles. Walls, doors, windows, barricades, crates, beds, generators, traps and collectors can all be dismantled for materials.", rx + 16f, top + 350f, rw - 32f, ClMuted, 0.52f, 3);
            }
            else
            {
                Label(ui, nearest.Label + " at " + nearest.TileX + ", " + nearest.TileY + "  (" + Math.Round(nearest.Health) + " HP)", rx + 16f, top + 350f, ClText, 0.58f);
                Label(ui, "Dismantling takes 6.5s and recovers part of the materials. Barricades and furniture push: use Q to shove furniture.", rx + 16f, top + 374f, ClMuted, 0.46f);
                if (Button(ui, rx + 16f, top + 402f, 210f, 36f, "DISMANTLE NEAREST", true, true, 0.58f)) _game.BeginDisassemble(nearest.TileX, nearest.TileY);
            }
        }

        /// <summary>
        /// Draws the map panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        private void DrawMapPanel(UiBatch ui, WorldState w, CharacterState p)
        {
            float x = 86f, y = 176f, size = 480f;
            DrawMapContent(ui, w, x, y, size, 64, true);
            Label(ui, "Explored " + Math.Round(CountExplored(w) / 64f * 100f) + "%  -  " + w.Width + " x " + w.Height + " tiles  -  " + w.Buildings.Count + " buildings", x, y + size + 10f, ClMuted, 0.52f);
            Label(ui, "Green player  -  Cyan vehicles  -  Yellow friendly survivors  -  Red hostile/zombies  -  Outlined buildings discovered", x, y + size + 30f, ClMuted, 0.46f);
            Label(ui, "Grid squares are 8x8 chunks. Unexplored chunks stay dark until you travel near them.", x, y + size + 48f, ClMuted, 0.46f);

            float lx = 600f, lw = 582f, top = 172f;
            Label(ui, "DISCOVERED BUILDINGS", lx, top, ClAccentSoft, 0.6f);
            List<Building> discovered = w.Buildings.Where(b => b.Discovered).OrderBy(b => b.Visited ? 0 : 1).ThenBy(b => b.Name).ToList();
            int pages = Math.Max(1, (discovered.Count + 11) / 12);
            _mapPage = Math.Max(0, Math.Min(pages - 1, _mapPage));
            for (int row = 0; row < 12; row++)
            {
                int idx = _mapPage * 12 + row;
                if (idx >= discovered.Count) break;
                Building b = discovered[idx];
                float ry = top + 26f + row * 30f;
                ui.Rect(lx, ry, lw, 27f, new Color(17, 23, 33, 235));
                ui.Rect(lx, ry, 3f, 27f, b.AlarmActive ? ClBad : b.Visited ? ClAccent : ClBorder);
                string district = EnumNames.DistrictName(b.District);
                string state = b.AlarmActive ? "ALARM" : b.Visited ? "Visited" : "Discovered";
                Label(ui, b.Name + " (" + EnumNames.BuildingName(b.Type) + ")", lx + 10f, ry + 5f, b.AlarmActive ? ClBad : ClText, 0.52f);
                Label(ui, district + " - " + b.X + "," + b.Y + " - " + state, lx + lw - 8f, ry + 5f, b.AlarmActive ? ClBad : ClMuted, 0.46f, UiTextAlign.Right);
            }
            if (discovered.Count == 0) Label(ui, "No buildings discovered yet. Explore the city to mark hospitals, police stations, shops and military sites.", lx + 4f, top + 34f, ClMuted, 0.58f);
            float navY = top + 26f + 12 * 30f + 4f;
            if (Button(ui, lx, navY, 76f, 28f, "PREV", false, _mapPage > 0, 0.52f)) _mapPage = Math.Max(0, _mapPage - 1);
            Label(ui, "Page " + (_mapPage + 1) + " / " + pages, lx + lw * 0.5f, navY + 7f, ClMuted, 0.52f, UiTextAlign.Center);
            if (Button(ui, lx + lw - 76f, navY, 76f, 28f, "NEXT", false, _mapPage < pages - 1, 0.52f)) _mapPage = Math.Min(pages - 1, _mapPage + 1);
            UiWidgets.Panel(ui, lx, 574f, lw, 88f, Theme, false, true);
            Label(ui, "WORLD STATUS", lx + 14f, 582f, ClAccentSoft, 0.56f);
            Label(ui, "Day " + TimeSystem.Day(w) + "  " + TimeSystem.FormatClock(w) + "  " + WeatherName(w.Weather.Current) + " " + F1(w.Weather.TemperatureC) + " C  -  " + (w.Utilities.ElectricityOn ? "Power on" : "Blackout " + F1(w.Utilities.BlackoutHoursRemaining) + "h") + "  -  " + (w.Utilities.WaterOn ? "Water on" : "Water out"), lx + 14f, 606f, ClText, 0.5f);
            Label(ui, "Killed " + w.TotalZombiesKilled + "  -  Looted " + w.TotalItemsLooted + "  -  Crafted " + w.TotalCrafted + "  -  Built " + w.TotalBuilt + "  -  Walked " + F1(w.TotalDistanceWalked / Ts) + " tiles", lx + 14f, 630f, ClMuted, 0.5f);
        }

        /// <summary>
        /// Counts the explored using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The </returns>
        private static int CountExplored(WorldState w)
        {
            if (w.ChunkExplored == null) return 0;
            int n = 0;
            for (int i = 0; i < w.ChunkExplored.Length; i++) if (w.ChunkExplored[i]) n++;
            return n;
        }

        /// <summary>
        /// Draws the radio panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        private void DrawRadioPanel(UiBatch ui, WorldState w, CharacterState p)
        {
            float top = 172f, lx = 82f, lw = 330f;
            UiWidgets.Panel(ui, lx, top, lw, 290f, Theme, w.Radio.Listening, false);
            Label(ui, "RECEIVER", lx + 14f, top + 10f, ClAccentSoft, 0.6f);
            bool hasRadio = InventorySystem.HasItem(p, "battery_radio", 1);
            bool hasWalkie = InventorySystem.HasItem(p, "walkie_talkie", 1);
            Label(ui, hasRadio ? "Battery radio carried" : "No battery radio in pack", lx + 14f, top + 36f, hasRadio ? ClGood : ClBad, 0.54f);
            Label(ui, w.Radio.Listening ? "Listening on 101.5 / 98.7 / 93.1" : "Receiver is off", lx + 14f, top + 58f, w.Radio.Listening ? ClAccent : ClMuted, 0.54f);
            if (Button(ui, lx + 14f, top + 86f, lw - 28f, 36f, w.Radio.Listening ? "STOP LISTENING" : "LISTEN FOR BROADCASTS", true, hasRadio, 0.58f)) _game.ToggleRadio();
            Label(ui, "Unread messages: " + RadioSystem.UnreadCount(w), lx + 14f, top + 132f, ClMuted, 0.52f);
            Label(ui, hasWalkie ? "Walkie-talkie carried" : "No walkie-talkie", lx + 14f, top + 154f, hasWalkie ? ClGood : ClMuted, 0.52f);
            if (Button(ui, lx + 14f, top + 178f, lw - 28f, 36f, "CALL NEARBY SURVIVOR", false, hasWalkie, 0.56f)) _game.UseWalkieTalkie();
            DrawWrapped(ui, "Listening advances hourly as game time passes. Broadcasts reveal marked locations and temporary alerts; walkie-talkie contact can share supplies.", lx + 14f, top + 224f, lw - 28f, ClMuted, 0.48f, 3);

            UiWidgets.Panel(ui, lx, top + 304f, lw, 150f, Theme, false, false);
            Label(ui, "FORECAST", lx + 14f, top + 314f, ClAccentSoft, 0.56f);
            DrawWrapped(ui, WeatherSystem.GetForecastSummary(w), lx + 14f, top + 340f, lw - 28f, ClText, 0.5f, 4);
            Label(ui, "Now: " + WeatherName(w.Weather.Current) + " " + F1(w.Weather.TemperatureC) + " C, feels " + F1(SurvivalSystem.GetTemperatureTarget(w, p)) + " C", lx + 14f, top + 414f, ClMuted, 0.46f);

            float rx = 434f, rw = 762f;
            Label(ui, "MESSAGES", rx, top, ClAccentSoft, 0.6f);
            List<RadioMessage> messages = w.Radio.Messages;
            const int rows = 7;
            int pages = Math.Max(1, (messages.Count + rows - 1) / rows);
            _radioPage = Math.Max(0, Math.Min(pages - 1, _radioPage));
            if (_radioSelected >= messages.Count) _radioSelected = 0;
            for (int row = 0; row < rows; row++)
            {
                int idx = _radioPage * rows + row;
                if (idx >= messages.Count) break;
                RadioMessage msg = messages[idx];
                bool expired = RadioSystem.IsExpired(w, msg);
                float ry = top + 24f + row * 66f;
                bool selected = idx == _radioSelected;
                bool hover = Hover(rx, ry, rw, 60f);
                ui.Rect(rx, ry, rw, 60f, selected ? new Color(48, 52, 46, 250) : hover ? new Color(28, 37, 52, 245) : new Color(16, 22, 32, 235));
                ui.Rect(rx, ry, 3f, 60f, msg.Read ? ClBorder : ClAccent);
                Label(ui, "[" + msg.Frequency + "] " + msg.Title, rx + 10f, ry + 4f, expired ? ClMuted : msg.Read ? ClText : ClAccent, 0.54f);
                string meta = (msg.Kind + (msg.Temporary ? " - temporary" : string.Empty) + (expired ? " - expired" : string.Empty));
                Label(ui, meta, rx + rw - 8f, ry + 4f, expired ? ClMuted : ClMuted, 0.44f, UiTextAlign.Right);
                DrawWrapped(ui, msg.Text, rx + 10f, ry + 22f, rw - 20f, expired ? ClMuted : ClText, 0.46f, 2);
                if (hover && _leftPressed && !_blockUiInput)
                {
                    _leftPressed = false; _radioSelected = idx; msg.Read = true; Sfx("Audio/sfx_radio.wav", 0.3f);
                }
            }
            if (messages.Count == 0) DrawWrapped(ui, "No messages yet. Carry a battery radio and listen; broadcasts arrive on schedule through the day and night.", rx + 4f, top + 34f, rw - 8f, ClMuted, 0.6f, 2);
            float navY = top + 24f + rows * 66f + 2f;
            if (Button(ui, rx, navY, 80f, 28f, "PREV", false, _radioPage > 0, 0.52f)) _radioPage = Math.Max(0, _radioPage - 1);
            Label(ui, "Page " + (_radioPage + 1) + " / " + pages, rx + rw * 0.5f, navY + 7f, ClMuted, 0.52f, UiTextAlign.Center);
            if (Button(ui, rx + rw - 80f, navY, 80f, 28f, "NEXT", false, _radioPage < pages - 1, 0.52f)) _radioPage = Math.Min(pages - 1, _radioPage + 1);
            if (Button(ui, rx + rw - 220f, navY, 130f, 28f, "MARK ALL READ", false, RadioSystem.UnreadCount(w) > 0, 0.48f))
            {
                for (int i = 0; i < messages.Count; i++) messages[i].Read = true;
            }
        }

        /// <summary>
        /// Draws the survivors panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        private void DrawSurvivorsPanel(UiBatch ui, WorldState w, CharacterState p)
        {
            float top = 172f, lx = 82f, lw = 380f;
            Label(ui, "KNOWN SURVIVORS", lx, top, ClAccentSoft, 0.6f);
            Label(ui, "Community: " + w.Survivors.Count(s => !s.Hostile && s.GroupId == 1 && s.Character != null && !s.Character.IsDead) + "  -  Morale " + Math.Round(SurvivorSystem.CommunityMorale(w)) + "%", lx + lw, top, ClMuted, 0.5f, UiTextAlign.Right);
            List<Survivor> known = w.Survivors.Where(s => s.Character != null && !s.Character.IsDead).ToList();
            const int rows = 8;
            int pages = Math.Max(1, (known.Count + rows - 1) / rows);
            _survivorPage = Math.Max(0, Math.Min(pages - 1, _survivorPage));
            if (known.Count > 0 && !known.Any(s => s.Id == _selectedSurvivorId)) _selectedSurvivorId = known[0].Id;
            for (int row = 0; row < rows; row++)
            {
                int idx = _survivorPage * rows + row;
                if (idx >= known.Count) break;
                Survivor sv = known[idx];
                float ry = top + 26f + row * 56f;
                bool selected = sv.Id == _selectedSurvivorId;
                bool hover = Hover(lx, ry, lw, 52f);
                float rowDist = GridNavigation.DistanceTiles(p.X, p.Y, sv.Character.X, sv.Character.Y) / Ts;
                ui.Rect(lx, ry, lw, 52f, selected ? new Color(50, 54, 46, 250) : hover ? new Color(28, 37, 52, 245) : new Color(16, 22, 32, 235));
                ui.Rect(lx, ry, 3f, 52f, sv.Hostile ? ClBad : sv.GroupId == 1 ? ClAccentSoft : ClBorder);
                Label(ui, sv.Character.Name + "  -  " + sv.ProfessionLabel, lx + 10f, ry + 5f, sv.Hostile ? ClBad : ClText, 0.56f);
                string state = sv.Hostile ? "HOSTILE" : sv.GroupId == 1 ? "Group - " + sv.Task : sv.MetPlayer ? "Trust " + Math.Round(sv.Trust) + "%" : "Not met";
                Label(ui, state + "  -  " + F1(rowDist) + " tiles", lx + 10f, ry + 24f, sv.Hostile ? ClBad : ClMuted, 0.46f);
                if (sv.MetPlayer && !sv.Hostile)
                {
                    DrawBarSimple(ui, lx + 10f, ry + 42f, lw - 20f, 5f, sv.Trust / 100f, ClGood);
                }
                if (hover && _leftPressed && !_blockUiInput) { _leftPressed = false; _selectedSurvivorId = sv.Id; Sfx("Audio/sfx_button.wav", 0.3f); }
            }
            if (known.Count == 0) DrawWrapped(ui, "No other living survivors remain in Willow Creek.", lx + 4f, top + 34f, lw, ClMuted, 0.58f, 2);
            float navY = top + 26f + rows * 56f + 2f;
            if (Button(ui, lx, navY, 80f, 28f, "PREV", false, _survivorPage > 0, 0.52f)) _survivorPage = Math.Max(0, _survivorPage - 1);
            Label(ui, "Page " + (_survivorPage + 1) + " / " + pages, lx + lw * 0.5f, navY + 7f, ClMuted, 0.52f, UiTextAlign.Center);
            if (Button(ui, lx + lw - 80f, navY, 80f, 28f, "NEXT", false, _survivorPage < pages - 1, 0.52f)) _survivorPage = Math.Min(pages - 1, _survivorPage + 1);

            Survivor sel = w.GetSurvivor(_selectedSurvivorId);
            float rx = 486f, rw = 710f;
            if (sel == null)
            {
                DrawWrapped(ui, "Select a survivor to see their profile, trust and orders.", rx, top + 30f, rw, ClMuted, 0.64f, 2);
                return;
            }
            UiWidgets.Panel(ui, rx, top, rw, 468f, Theme, true, false);
            Label(ui, sel.Character.Name + ", " + sel.Age, rx + 16f, top + 12f, sel.Hostile ? ClBad : ClAccent, 0.86f);
            Label(ui, sel.ProfessionLabel + "  -  " + sel.Personality + (sel.Hostile ? "  -  HOSTILE CAMP" : sel.GroupId == 1 ? "  -  YOUR COMMUNITY" : "  -  INDEPENDENT"), rx + 16f, top + 44f, sel.Hostile ? ClBad : ClMuted, 0.56f);
            float dist = GridNavigation.DistanceTiles(p.X, p.Y, sel.Character.X, sel.Character.Y) / Ts;
            Label(ui, "Task: " + sel.Task + (string.IsNullOrEmpty(sel.Goal) ? string.Empty : "  (" + sel.Goal + ")") + "   Distance " + F1(dist) + " tiles", rx + 16f, top + 66f, ClText, 0.52f);
            DrawBar(ui, rx + 16f, top + 88f, rw - 32f, "Trust", sel.Trust / 100f, ClGood, Math.Round(sel.Trust) + "%");
            DrawBar(ui, rx + 16f, top + 106f, rw - 32f, "Morale", sel.Morale / 100f, ClAccent, Math.Round(sel.Morale) + "%");
            DrawBar(ui, rx + 16f, top + 124f, rw - 32f, "Health", HealthSystem.OverallHealthPercent(sel.Character) / 100f, ClBad, Math.Round(HealthSystem.OverallHealthPercent(sel.Character)) + "%");
            if (!string.IsNullOrEmpty(sel.LastDialogue))
            {
                ui.Rect(rx + 16f, top + 150f, rw - 32f, 46f, new Color(18, 24, 34, 235));
                DrawWrapped(ui, "\"" + sel.LastDialogue + "\"", rx + 24f, top + 158f, rw - 48f, ClText, 0.52f, 2);
            }
            bool canTalk = dist <= 2.8f && !sel.Hostile;
            bool canOrder = dist <= 4.5f && !sel.Hostile;
            if (sel.Hostile) DrawWrapped(ui, "Hostile survivors guard their camp and attack intruders. Fight, sneak past or avoid their camp.", rx + 16f, top + 206f, rw - 32f, ClWarn, 0.54f, 2);
            else
            {
                if (Button(ui, rx + 16f, top + 204f, 150f, 34f, "TALK", true, canTalk, 0.58f)) { string line = SurvivorSystem.Talk(w, sel, null); Sfx("Audio/sfx_radio.wav", 0.3f); if (!string.IsNullOrEmpty(line)) ShowToast(sel.Character.Name + ": " + line, ClText, 4.0f); }
                string[] gifts = { "canned_beans", "water_bottle", "bandage" };
                for (int i = 0; i < gifts.Length; i++)
                {
                    int have = InventorySystem.CountItem(p.Inventory, gifts[i]);
                    if (Button(ui, rx + 176f + i * 152f, top + 204f, 144f, 34f, "GIFT " + ItemDisplayName(gifts[i]) + " (" + have + ")", false, canOrder && have > 0, 0.44f))
                    {
                        bool ok = SurvivorSystem.GiveItem(w, sel, gifts[i], null);
                        ShowToast(ok ? "Gave " + ItemDisplayName(gifts[i]) + " to " + sel.Character.Name + "." : "Cannot give that item now.", ok ? ClGood : ClBad, 2.6f);
                    }
                }
                Label(ui, "ORDERS (recruits independent survivors into your community)", rx + 16f, top + 250f, ClAccentSoft, 0.56f);
                SurvivorTask[] tasks = { SurvivorTask.Follow, SurvivorTask.Scavenge, SurvivorTask.GatherWater, SurvivorTask.Rest, SurvivorTask.Defend, SurvivorTask.Build, SurvivorTask.Repair, SurvivorTask.Cook };
                for (int i = 0; i < tasks.Length; i++)
                {
                    SurvivorTask task = tasks[i];
                    float bx = rx + 16f + (i % 4) * 166f;
                    float by = top + 276f + (i / 4) * 42f;
                    if (Button(ui, bx, by, 156f, 34f, task.ToString().ToUpperInvariant(), sel.GroupId == 1 && sel.Task == task, canOrder, 0.5f))
                    {
                        bool ok = _game.AssignTask(sel.Id, task);
                        ShowToast(ok ? sel.Character.Name + " assigned: " + task : "Cannot assign that order now.", ok ? ClGood : ClBad, 2.6f);
                        sel = w.GetSurvivor(_selectedSurvivorId);
                    }
                }
                Label(ui, "Trust grows through conversation and gifts. At 55% an independent survivor joins. Tasks require the survivor to be within 4.5 tiles.", rx + 16f, top + 372f, ClMuted, 0.5f);
                string gear = "Weapon: " + (sel.Character.Equipment.Weapon != null ? ItemDatabase.Get(sel.Character.Equipment.Weapon.ItemId)?.Name : "unarmed") + "   Carrying " + sel.Character.Inventory.Items.Count + " stacks (" + F1(InventorySystem.TotalWeight(sel.Character)) + " kg)";
                Label(ui, gear, rx + 16f, top + 402f, ClMuted, 0.5f);
                Label(ui, "Hostile survivors exist too: armed camps will fight and drop their gear and a corpse remains.", rx + 16f, top + 428f, ClMuted, 0.46f);
            }
        }

        /// <summary>
        /// Selecteds the vehicle using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        /// <returns>The vehicle</returns>
        private Vehicle SelectedVehicle(WorldState w, CharacterState p)
        {
            if (p.IsInVehicle) return w.GetVehicle(p.VehicleId);
            Vehicle specific = w.GetVehicle(_selectedVehicleId);
            if (specific != null) return specific;
            return VehicleSystem.FindNearestVehicle(w, p, 8f);
        }

        /// <summary>
        /// Draws the vehicle panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        private void DrawVehiclePanel(UiBatch ui, WorldState w, CharacterState p)
        {
            float top = 172f, lx = 82f, lw = 470f;
            Vehicle v = SelectedVehicle(w, p);
            if (v == null)
            {
                DrawWrapped(ui, "No vehicle nearby. Vehicles are parked around streets, garages, fuel stations and hospitals. Approach one and press G or E to enter (keys, or hotwire with Mechanics/Electrical and a screwdriver).", lx, top + 20f, 1100f, ClMuted, 0.68f, 3);
                return;
            }
            _selectedVehicleId = v.Id;
            float dist = GridNavigation.DistanceTiles(p.X, p.Y, v.X, v.Y) / Ts;
            UiWidgets.Panel(ui, lx, top, lw, 420f, Theme, true, false);
            Label(ui, v.Name, lx + 16f, top + 12f, ClAccent, 0.9f);
            Label(ui, (p.IsInVehicle ? "YOU ARE INSIDE" : "Parked " + F1(dist) + " tiles away") + (v.HasKeys ? "  -  keys" : "  -  no keys (hotwire)") + (v.EngineOn ? "  -  ENGINE ON" : "  -  engine off"), lx + 16f, top + 46f, v.EngineOn ? ClGood : ClMuted, 0.54f);
            DrawBar(ui, lx + 16f, top + 74f, lw - 32f, "Fuel", v.MaxFuel > 0f ? v.Fuel / v.MaxFuel : 0f, ClAccentSoft, F1(v.Fuel) + " / " + F1(v.MaxFuel) + " L");
            DrawBar(ui, lx + 16f, top + 94f, lw - 32f, "Engine", v.EngineHealth / 100f, v.EngineHealth > 40f ? ClGood : ClBad, Math.Round(v.EngineHealth) + "%");
            DrawBar(ui, lx + 16f, top + 114f, lw - 32f, "Battery", v.BatteryHealth / 100f, v.BatteryHealth > 40f ? ClGood : ClBad, Math.Round(v.BatteryHealth) + "%");
            DrawBar(ui, lx + 16f, top + 134f, lw - 32f, "Body", v.BodyHealth / 100f, v.BodyHealth > 40f ? ClGood : ClWarn, Math.Round(v.BodyHealth) + "%");
            DrawBar(ui, lx + 16f, top + 154f, lw - 32f, "Cabin", v.DoorHealth / 100f, ClMuted, Math.Round(v.DoorHealth) + "%");
            for (int i = 0; i < 4; i++)
            {
                float tire = v.TireHealth != null && i < v.TireHealth.Length ? v.TireHealth[i] : 0f;
                Label(ui, "Tyre " + (i + 1) + " " + Math.Round(tire) + "%", lx + 16f + i * 112f, top + 174f, tire > 40f ? ClMuted : ClBad, 0.5f);
            }
            Label(ui, "Speed " + F1(Math.Abs(v.Speed) * 3.6f) + " km/h  -  Cargo " + F1(v.Cargo.Sum(s => InventorySystem.StackWeight(s))) + " / " + F1(v.CargoCapacityKg) + " kg", lx + 16f, top + 198f, ClMuted, 0.52f);
            Label(ui, "Cargo items: " + v.Cargo.Count, lx + 16f, top + 218f, ClMuted, 0.5f);

            float by = top + 248f;
            bool near = dist <= 3.4f;
            if (Button(ui, lx + 16f, by, 208f, 36f, p.IsInVehicle ? "EXIT VEHICLE (E)" : "ENTER VEHICLE (E)", true, p.IsInVehicle || VehicleSystem.FindNearestVehicle(w, p, 2.6f) == v, 0.56f))
            {
                if (p.IsInVehicle) _game.ExitVehicle(); else _game.EnterNearestVehicle();
            }
            if (Button(ui, lx + 234f, by, 220f, 36f, "ENGINE ON / OFF (V)", false, p.IsInVehicle, 0.56f)) _game.ToggleVehicleEngine();
            by += 44f;
            if (Button(ui, lx + 16f, by, 208f, 34f, "REFUEL (fuel can)", false, near && InventorySystem.HasItem(p, "fuel_can", 1), 0.52f)) _game.BeginRefuelVehicle(v.Id);
            if (Button(ui, lx + 234f, by, 220f, 34f, "REPAIR ENGINE", false, near, 0.52f)) _game.BeginRepairVehicle(v.Id, "engine");
            by += 40f;
            if (Button(ui, lx + 16f, by, 208f, 34f, "REPAIR BODY", false, near, 0.52f)) _game.BeginRepairVehicle(v.Id, "body");
            if (Button(ui, lx + 234f, by, 220f, 34f, "REPLACE BATTERY", false, near && InventorySystem.HasItem(p, "car_battery", 1) && InventorySystem.HasToolTag(p, "screwdriver"), 0.5f)) _game.BeginReplaceBattery(v.Id);
            by += 40f;
            for (int i = 0; i < 4; i++)
            {
                int tireIndex = i;
                if (Button(ui, lx + 16f + i * 112f, by, 106f, 32f, "TYRE " + (i + 1), false, near && InventorySystem.HasItem(p, "tire", 1) && InventorySystem.HasToolTag(p, "wrench"), 0.48f)) _game.BeginReplaceTire(v.Id, tireIndex);
            }
            string fail = VehicleSystem.StartFailureReason(v);
            Label(ui, string.IsNullOrEmpty(fail) ? "Engine ready to start." : "Start blocked: " + fail, lx + 16f, top + 388f, string.IsNullOrEmpty(fail) ? ClGood : ClWarn, 0.5f);

            // Cargo column.
            float rx = 572f, rw = 624f;
            UiWidgets.Panel(ui, rx, top, rw, 420f, Theme, false, false);
            Label(ui, "CARGO", rx + 16f, top + 12f, ClAccentSoft, 0.62f);
            Label(ui, "Click a stack to unload one item into your pack.", rx + 16f, top + 36f, ClMuted, 0.5f);
            List<ItemStack> cargo = v.Cargo;
            if (_vehicleCargoSelected >= cargo.Count) _vehicleCargoSelected = Math.Max(0, cargo.Count - 1);
            for (int row = 0; row < 9; row++)
            {
                if (row >= cargo.Count) break;
                ItemStack stack = cargo[row];
                float ry = top + 62f + row * 34f;
                bool hover = Hover(rx + 16f, ry, rw - 32f, 30f);
                bool selected = row == _vehicleCargoSelected;
                ui.Rect(rx + 16f, ry, rw - 32f, 30f, selected ? new Color(54, 58, 48, 250) : hover ? new Color(30, 40, 56, 245) : new Color(17, 23, 33, 235));
                Label(ui, ItemStackLabel(stack), rx + 26f, ry + 6f, selected ? ClAccent : ClText, 0.54f);
                Label(ui, F1(InventorySystem.StackWeight(stack)) + " kg", rx + rw - 26f, ry + 6f, ClMuted, 0.48f, UiTextAlign.Right);
                if (hover && _leftPressed && !_blockUiInput) { _leftPressed = false; _vehicleCargoSelected = row; Sfx("Audio/sfx_button.wav", 0.3f); }
            }
            if (cargo.Count == 0) Label(ui, "Cargo hold is empty. Use the Inventory panel to store items in the vehicle.", rx + 26f, top + 70f, ClMuted, 0.56f);
            ItemStack csel = cargo.Count > 0 && _vehicleCargoSelected < cargo.Count ? cargo[_vehicleCargoSelected] : null;
            if (Button(ui, rx + 16f, top + 372f, 130f, 34f, "UNLOAD 1", true, csel != null, 0.52f))
            {
                if (csel != null)
                {
                    int moved = InventorySystem.TransferVehicleToCharacter(p, v, csel, 1);
                    ShowToast(moved > 0 ? "Unloaded " + ItemDisplayName(csel.ItemId) + "." : "Too heavy to carry more.", moved > 0 ? ClGood : ClBad, 2.4f);
                }
            }
            if (Button(ui, rx + 154f, top + 372f, 130f, 34f, "UNLOAD ALL", false, csel != null, 0.52f))
            {
                if (csel != null)
                {
                    int moved = InventorySystem.TransferVehicleToCharacter(p, v, csel, csel.Quantity);
                    ShowToast(moved > 0 ? "Unloaded " + ItemDisplayName(csel.ItemId) + " x" + moved + "." : "No room or too heavy.", moved > 0 ? ClGood : ClBad, 2.4f);
                }
            }
            Label(ui, "Nearby vehicles in the world: " + w.Vehicles.Count + ". Exit and re-enter to select a different one.", rx + 16f, top + 418f, ClMuted, 0.46f);
        }

        /// <summary>
        /// Draws the pause overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseOverlay(UiBatch ui)
        {
            WorldState w = _game.World; CharacterState p = w.Player;
            _blockUiInput = false;
            UiWidgets.ModalScrim(ui, DesignW, DesignH, 172, new Color(0, 0, 0, 255));
            UiWidgets.Panel(ui, 360f, 108f, 560f, 504f, Theme, true, true);
            Label(ui, "PAUSED", 640f, 124f, ClAccent, 1.3f, UiTextAlign.Center);
            Label(ui, p.Name + "  -  Day " + TimeSystem.Day(w) + "  -  " + TimeSystem.FormatClock(w) + "  -  " + EnumNames.ModeName(w.Rules.Mode), 640f, 162f, ClMuted, 0.6f, UiTextAlign.Center);
            float x = 390f, y = 196f, bw = 500f;
            if (Button(ui, x, y, bw, 40f, "RESUME", true, true, 0.68f)) TogglePanel(ProjectZPanel.Pause);
            y += 48f;
            if (Button(ui, x, y, bw, 36f, _game.IsBedNear(2.4f) ? "SLEEP IN BED FOR 6 HOURS (Z)" : "REST FOR 6 HOURS (Z)", false, true, 0.6f))
            {
                _panel = ProjectZPanel.None; _game.Paused = false;
                SleepNow();
            }
            y += 44f;
            if (Button(ui, x, y, 160f, 36f, "SAVE SLOT 1", false, w.Rules.ManualSaveAllowed, 0.54f)) { SaveSlot("slot1"); }
            if (Button(ui, x + 170f, y, 160f, 36f, "SAVE SLOT 2", false, w.Rules.ManualSaveAllowed, 0.54f)) { SaveSlot("slot2"); }
            if (Button(ui, x + 340f, y, 160f, 36f, "SAVE SLOT 3", false, w.Rules.ManualSaveAllowed, 0.54f)) { SaveSlot("slot3"); }
            y += 42f;
            Label(ui, w.Rules.ManualSaveAllowed ? "Manual saves, F5 quick save and the periodic autosave are available." : "Permadeath: manual saves are disabled. The game autosaves periodically and writes a death save.", x, y, w.Rules.ManualSaveAllowed ? ClMuted : ClWarn, 0.48f);
            y += 34f;
            if (!string.IsNullOrEmpty(_lastSaveMessage)) Label(ui, _lastSaveMessage, x, y, ClAccentSoft, 0.52f);
            y += 30f;
            ui.Rect(x, y - 8f, bw, 1f, ClBorder);
            Label(ui, "CONTROLS REMINDER", x, y, ClAccentSoft, 0.54f);
            DrawWrapped(ui, "WASD/Arrows move or drive; Shift sprint; Ctrl sneak; E interact; F/Space/click attack; R reload; Q shove; X execute; G enter/exit vehicle; V engine; Tab inventory; H health; C craft; K cook; B build; M map; O radio; P survivors; U vehicle; Z sleep; Backspace cancel action; F5 quick save.", x, y + 24f, bw, ClMuted, 0.46f, 5);
            y += 106f;
            if (Button(ui, x, y, 240f, 36f, "SAVE AND MAIN MENU", false, w.Rules.ManualSaveAllowed && w.Rules.Mode != GameMode.Permadeath, 0.52f))
            {
                SaveSlot("slot1");
                ReturnToMainMenu();
            }
            if (Button(ui, x + 260f, y, 240f, 36f, "ABANDON TO MENU", false, true, 0.52f)) ReturnToMainMenu();
        }

        /// <summary>
        /// Draws the death overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDeathOverlay(UiBatch ui)
        {
            WorldState w = _game.World;
            ProjectZRunResult r = _game.CreateResult();
            _blockUiInput = false;
            Image bg = GetImage("Backgrounds/bg_death.bmp");
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, DesignW, DesignH);
            UiWidgets.ModalScrim(ui, DesignW, DesignH, 188, new Color(12, 0, 0, 255));
            UiWidgets.Panel(ui, 300f, 86f, 680f, 552f, Theme, true, true);
            Label(ui, "YOU DIED", 640f, 102f, ClBad, 1.45f, UiTextAlign.Center);
            Label(ui, r.CharacterName + "  -  " + EnumNames.ProfessionName(r.Profession) + "  -  " + w.LastDeathCause, 640f, 148f, ClText, 0.72f, UiTextAlign.Center);
            Label(ui, "Generation " + r.CharacterGeneration + "  -  " + r.WorldName + "  -  " + EnumNames.ModeName(r.Mode), 640f, 176f, ClMuted, 0.56f, UiTextAlign.Center);
            float x = 336f, y = 214f, ww = 608f;
            string[,] rows =
            {
                { "Survived", r.DaysSurvived + " days  (" + F1((float)r.SurvivalHours) + " game hours)" },
                { "Survival score", r.SurvivalScore.ToString(Inv) },
                { "Zombies killed", r.ZombiesKilled.ToString(Inv) },
                { "Items looted / crafted", r.ItemsLooted + " / " + r.ItemsCrafted },
                { "Structures built", r.StructuresBuilt.ToString(Inv) },
                { "Buildings discovered", r.BuildingsDiscovered.ToString(Inv) },
                { "Survivors met / recruited", r.SurvivorsMet + " / " + r.SurvivorsRecruited },
                { "Distance walked", F1(r.DistanceWalkedTiles) + " tiles" },
                { "Skill levels total", r.SkillsTotal.ToString(Inv) }
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float ry = y + i * 30f;
                ui.Rect(x, ry, ww, 27f, new Color(17, 23, 33, 235));
                Label(ui, rows[i, 0], x + 10f, ry + 5f, ClMuted, 0.54f);
                Label(ui, rows[i, 1], x + ww - 10f, ry + 5f, ClText, 0.54f, UiTextAlign.Right);
            }
            if (r.Permadeath) Label(ui, "PERMADEATH - this run is final. The world is saved as a dead survivor.", 640f, 492f, ClWarn, 0.56f, UiTextAlign.Center);
            else if (!w.Rules.AllowNewCharacterAfterDeath) Label(ui, "This world does not allow a new character after death.", 640f, 492f, ClWarn, 0.56f, UiTextAlign.Center);
            else Label(ui, "The world remembers your barricades, stashes and mistakes. A new survivor can continue in the same city.", 640f, 492f, ClMuted, 0.52f, UiTextAlign.Center);
            bool canSuccessor = w.Rules.AllowNewCharacterAfterDeath;
            if (Button(ui, 336f, 536f, 296f, 44f, "NEW SURVIVOR (SAME WORLD)", true, canSuccessor, 0.58f)) OpenSuccessorCreation();
            if (Button(ui, 648f, 536f, 296f, 44f, "MAIN MENU", false, true, 0.64f)) ReturnToMainMenu();
            Label(ui, "Enter: new survivor    Esc / M: main menu", 640f, 596f, ClMuted, 0.48f, UiTextAlign.Center);
        }
    }
}
