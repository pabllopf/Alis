// --------------------------------------------------------------------------
//  File:CircuitDirector.Panels.cs
//  Alis: CIRCUIT MASTER - top bar, library, properties, instruments and overlays
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The circuit director class
    /// </summary>
    public sealed partial class CircuitDirector
    {
        /// <summary>
        /// The library item class
        /// </summary>
        private sealed class LibraryItem
        {
            /// <summary>
            /// The empty
            /// </summary>
            public string Key = string.Empty;
            /// <summary>
            /// The kind
            /// </summary>
            public ComponentKind Kind;
            /// <summary>
            /// The empty
            /// </summary>
            public string Name = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string Description = string.Empty;
            /// <summary>
            /// The is custom
            /// </summary>
            public bool IsCustom;
            /// <summary>
            /// The empty
            /// </summary>
            public string SubcircuitId = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string IconKey = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string FavoriteKey = string.Empty;
        }

        /// <summary>
        /// Checks the challenge
        /// </summary>
        private void CheckChallenge()
        {
            ChallengeEvaluation result = _game.EvaluateActiveChallenge();
            if (result == null) return;
            if (result.Passed) Sfx("sfx_success.wav"); else Sfx("sfx_fail.wav");
        }

        /// <summary>
        /// Draws the top bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTopBar(UiBatch ui)
        {
            UiWidgets.Panel(ui, 0f, 0f, CircuitMasterGame.DesignWidth, TopBarH, Theme, false, false);
            float y1 = 5f, y2 = 35f, h = 24f;
            if (Button(ui, 8f, y1, 54f, h, "MENU", false, true, 0.62f))
            {
                _placing = false; CancelWire(); _game.Screen = GameScreen.MainMenu;
            }
            if (_textFocus == "project")
            {
                ui.Rect(66f, y1, 192f, h, new Color(8, 14, 24, 255));
                ui.Outline(66f, y1, 192f, h, 1.6f, Theme.BorderBright);
                ui.Text(_textBuffer + "_", 72f, y1 + 5f, Theme.SelectedText, 0.66f, UiTextAlign.Left, false);
            }
            else
            {
                string pname = _game.Project.Name;
                if (BitmapFont.MeasureWidth(pname, 0.64f) > 172f) pname = pname.Substring(0, Math.Min(pname.Length, 24)) + "...";
                if (RawButton(ui, 66f, y1, 192f, h, pname, false, true, 0.64f))
                    BeginTextEdit("project", _game.Project.Name);
            }
            if (Button(ui, 262f, y1, 54f, h, "UNDO", false, _game.UndoRedo.CanUndo, 0.6f)) { _game.Undo(); Sfx("sfx_step.wav"); }
            if (Button(ui, 320f, y1, 54f, h, "REDO", false, _game.UndoRedo.CanRedo, 0.6f)) { _game.Redo(); Sfx("sfx_step.wav"); }
            if (Button(ui, 378f, y1, 54f, h, "SAVE")) QuickSave();
            if (Button(ui, 436f, y1, 54f, h, "LOAD")) { _saveReturnScreen = GameScreen.Editor; _game.Screen = GameScreen.SaveSlots; }
            string runLabel = _game.Simulation.Settings.Paused ? "RUN" : "PAUSE";
            if (Button(ui, 494f, y1, 74f, h, runLabel, !_game.Simulation.Settings.Paused, true, 0.64f))
            { _game.TogglePause(); Sfx("sfx_click.wav"); }
            if (Button(ui, 572f, y1, 50f, h, "STEP")) { _game.StepSimulation(); Sfx("sfx_step.wav"); }
            if (Button(ui, 626f, y1, 58f, h, "RESET")) { _game.ResetSimulation(); Sfx("sfx_click.wav"); }
            if (Button(ui, 688f, y1, 64f, h, "OPTIONS")) { _optionsReturnScreen = GameScreen.Editor; _game.Screen = GameScreen.Options; }
            if (Button(ui, 756f, y1, 62f, h, "SLOT " + _selectedSlotIndex))
            {
                _selectedSlotIndex = _selectedSlotIndex % 3 + 1;
                Sfx("sfx_click.wav");
            }
            string contextLabel = _game.ActiveChallenge != null ? _game.ActiveChallenge.Title :
                _game.ActiveTutorial != null ? _game.ActiveTutorial.Title : "SANDBOX LABORATORY";
            UiWidgets.Chip(ui, 824f, y1, 230f, h, T(contextLabel), Theme, _game.ActiveChallenge != null ? Theme.AccentSoft : Theme.Accent, 0.62f);
            if (Button(ui, 1060f, y1, 132f, h, "CHECK CHALLENGE", true, _game.ActiveChallenge != null && _game.LastEvaluation == null, 0.6f))
                CheckChallenge();
            if (Button(ui, 1200f, y1, 72f, h, "SLOTS")) { _saveReturnScreen = GameScreen.Editor; _game.Screen = GameScreen.SaveSlots; }

            float x = 8f;
            bool ro = _game.SubcircuitReadOnly;
            if (Button(ui, x, y2, 60f, h, "SELECT", _game.Tool == EditorTool.Select, true, 0.6f)) { _game.Tool = EditorTool.Select; _placing = false; } x += 64f;
            if (Button(ui, x, y2, 52f, h, "WIRE", _game.Tool == EditorTool.Wire, true, 0.6f)) { _game.Tool = EditorTool.Wire; _placing = false; } x += 56f;
            if (Button(ui, x, y2, 46f, h, "PAN", _game.Tool == EditorTool.Pan, true, 0.6f)) { _game.Tool = EditorTool.Pan; _placing = false; } x += 50f;
            if (Button(ui, x, y2, 62f, h, "ROTATE", false, !ro && _game.SelectedComponents.Count > 0, 0.6f)) { _game.RotateSelected(); Sfx("sfx_step.wav"); } x += 66f;
            if (Button(ui, x, y2, 72f, h, "DUPLICATE", false, !ro && _game.SelectedComponents.Count > 0, 0.6f)) { _game.DuplicateSelected(); Sfx("sfx_place.wav"); } x += 76f;
            if (Button(ui, x, y2, 60f, h, "DELETE", false, !ro && (_game.SelectedComponents.Count > 0 || _game.SelectedWires.Count > 0), 0.6f)) { _game.DeleteSelected(); Sfx("sfx_click.wav"); } x += 64f;
            if (Button(ui, x, y2, 50f, h, "COPY", false, !_game.SubcircuitReadOnly && _game.SelectedComponents.Count > 0, 0.6f)) { _game.CopySelection(); Sfx("sfx_click.wav"); } x += 54f;
            if (Button(ui, x, y2, 52f, h, "PASTE", false, !ro && _game.Clipboard.HasData, 0.6f)) { _game.PasteClipboard(); Sfx("sfx_place.wav"); } x += 56f;
            if (Button(ui, x, y2, 56f, h, "GROUP", false, !ro && _game.SelectedComponents.Count > 0, 0.6f)) { _game.GroupSelected(); Sfx("sfx_click.wav"); } x += 60f;
            if (Button(ui, x, y2, 62f, h, "UNGROUP", false, !ro && _game.SelectedComponents.Count > 0, 0.6f)) { _game.UngroupSelected(); Sfx("sfx_click.wav"); } x += 66f;
            if (Button(ui, x, y2, 76f, h, "SUBCIRCUIT", false, !ro && _game.SelectedComponents.Count > 0, 0.6f))
            {
                BeginTextEdit("subcircuit", "SUB" + (_game.Project.Subcircuits.Count + 1));
            }
            x += 80f;
            if (Button(ui, x, y2, 46f, h, "ZOOM-")) ZoomAtCenter(1f / 1.15f); x += 50f;
            if (Button(ui, x, y2, 46f, h, "ZOOM+")) ZoomAtCenter(1.15f); x += 50f;
            if (Button(ui, x, y2, 40f, h, "FIT")) { FitView(); Sfx("sfx_click.wav"); } x += 44f;
            if (Button(ui, x, y2, 84f, h, "WIRE COLOR"))
            {
                _wireColorIndex = (_wireColorIndex + 1) % WireColors.Length;
                Sfx("sfx_click.wav");
            }
            x += 88f;
            ui.Rect(x, y2 + 7f, 16f, 10f, ParseColor(CurrentWireColor()));
            string info = T("SELECTED") + ": " + _game.SelectedComponents.Count + "   " + T("COMPONENTS") + ": " + _game.CurrentComponents.Count + "   " + T("WIRES") + ": " + _game.CurrentWires.Count;
            ui.Text(info, x + 24f, y2 + 5f, Theme.MutedText, 0.64f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Builds the library items
        /// </summary>
        /// <returns>The items</returns>
        private List<LibraryItem> BuildLibraryItems()
        {
            List<LibraryItem> items = new List<LibraryItem>();
            string search = (_game.SearchText ?? string.Empty).Trim().ToLowerInvariant();
            bool favorites = _categoryIndex == 10;
            ComponentCategory category = (ComponentCategory)Math.Max(0, Math.Min(9, _categoryIndex));
            if (search.Length > 0)
            {
                foreach (ComponentCatalogEntry e in ComponentCatalog.All)
                {
                    if (e.Name.ToLowerInvariant().Contains(search) || e.Description.ToLowerInvariant().Contains(search) ||
                        e.Key.ToLowerInvariant().Contains(search) || e.Function.ToLowerInvariant().Contains(search))
                        items.Add(FromCatalog(e));
                }
                foreach (SubcircuitDefinition def in _game.Project.Subcircuits)
                {
                    if (def.Name.ToLowerInvariant().Contains(search)) items.Add(FromSubcircuit(def));
                }
                return items;
            }
            if (_categoryIndex == 9 || _categoryIndex == 10)
            {
                if (!favorites || _categoryIndex == 9)
                {
                    foreach (SubcircuitDefinition def in _game.Project.Subcircuits) items.Add(FromSubcircuit(def));
                }
                else
                {
                    foreach (ComponentCatalogEntry e in ComponentCatalog.All)
                        if (_game.Favorites.Contains(e.Key)) items.Add(FromCatalog(e));
                    foreach (SubcircuitDefinition def in _game.Project.Subcircuits)
                        if (_game.Favorites.Contains("sub:" + def.Id)) items.Add(FromSubcircuit(def));
                }
                return items;
            }
            foreach (ComponentCatalogEntry e in ComponentCatalog.ForCategory(category))
            {
                if (favorites && !_game.Favorites.Contains(e.Key)) continue;
                items.Add(FromCatalog(e));
            }
            return items;
        }

        /// <summary>
        /// Creates the catalog using the specified e
        /// </summary>
        /// <param name="e">The </param>
        /// <returns>The library item</returns>
        private static LibraryItem FromCatalog(ComponentCatalogEntry e)
        {
            return new LibraryItem
            {
                Key = e.Key, Kind = e.Kind, Name = e.Name, Description = e.Description,
                IconKey = e.Key, FavoriteKey = e.Key
            };
        }

        /// <summary>
        /// Creates the subcircuit using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <returns>The library item</returns>
        private static LibraryItem FromSubcircuit(SubcircuitDefinition def)
        {
            return new LibraryItem
            {
                Key = string.Empty, Kind = ComponentKind.CustomSubcircuit, Name = def.Name,
                Description = def.Description, IsCustom = true, SubcircuitId = def.Id,
                FavoriteKey = "sub:" + def.Id
            };
        }

        /// <summary>
        /// Draws the left panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLeftPanel(UiBatch ui)
        {
            UiWidgets.Panel(ui, 0f, TopBarH, LeftW, 720f - TopBarH, Theme, false, false);
            Label(ui, "COMPONENT LIBRARY", 10f, 72f, Theme.Accent, 0.84f);
            bool searchFocus = _textFocus == "search";
            ui.Rect(8f, 92f, 216f, 26f, new Color(6, 12, 20, 255));
            ui.Outline(8f, 92f, 216f, 26f, searchFocus ? 1.8f : 1f, searchFocus ? Theme.BorderBright : Theme.Border);
            string searchText = searchFocus ? _textBuffer + "_" : (_game.SearchText ?? string.Empty);
            if (string.IsNullOrEmpty(searchText)) ui.Text(T("SEARCH..."), 14f, 99f, new Color(120, 144, 170, 255), 0.66f);
            else ui.Text(searchText, 14f, 99f, Theme.SelectedText, 0.66f, UiTextAlign.Left, false);
            if (_leftPressed && Hover(8f, 92f, 216f, 26f) && !_blockUiInput)
            {
                _leftPressed = false;
                BeginTextEdit("search", _game.SearchText ?? string.Empty);
            }
            for (int i = 0; i < 11; i++)
            {
                float bx = 8f + (i % 2) * 110f;
                float by = 124f + (i / 2) * 22f;
                string name = i < 10 ? ComponentCatalog.CategoryName((ComponentCategory)i) : "Favorites";
                if (Button(ui, bx, by, 106f, 20f, name, _categoryIndex == i, true, 0.58f, false))
                {
                    _categoryIndex = i;
                    _libraryScroll = 0;
                    Sfx("sfx_click.wav");
                }
            }
            List<LibraryItem> items = BuildLibraryItems();
            int maxScroll = Math.Max(0, items.Count - 12);
            if (_mouseValid && Hover(0f, 282f, LeftW, 434f) && Math.Abs(_wheel) > 0.01f)
            {
                _libraryScroll -= _wheel > 0 ? 1 : -1;
                _wheel = 0f;
            }
            _libraryScroll = Math.Max(0, Math.Min(maxScroll, _libraryScroll));
            Label(ui, T("ITEMS") + " " + items.Count + "   " + (_game.SearchText.Length > 0 ? T("SEARCH RESULTS") : T("CATEGORY")), 10f, 264f, Theme.MutedText, 0.62f);
            if (items.Count == 0)
            {
                Label(ui, _categoryIndex == 9 || _categoryIndex == 10 ? "No subcircuits or favorites yet." : "No components match.", 16f, 300f, Theme.MutedText, 0.68f);
            }
            for (int row = 0; row < 12 && _libraryScroll + row < items.Count; row++)
            {
                LibraryItem item = items[_libraryScroll + row];
                float ry = 284f + row * 34f;
                bool isPlacing = _placing && ((item.IsCustom && _placementSubcircuitId == item.SubcircuitId) ||
                                              (!item.IsCustom && _placementKey == item.Key));
                bool hover = !_blockUiInput && Hover(8f, ry, 216f, 30f);
                bool starHover = !_blockUiInput && Hover(196f, ry, 26f, 30f);
                UiWidgets.Panel(ui, 8f, ry, 216f, 30f, Theme, isPlacing || (hover && !starHover), false);
                Image icon = item.IsCustom ? null : ComponentIcon(item.IconKey);
                if (icon != null) ui.Image(icon, 12f, ry + 4f, 34f, 22f);
                else
                {
                    ui.Rect(12f, ry + 4f, 34f, 22f, new Color(42, 54, 78, 255));
                    ui.Outline(12f, ry + 4f, 34f, 22f, 1f, Theme.AccentSoft);
                    ui.Text("IC", 29f, ry + 9f, Theme.SelectedText, 0.6f, UiTextAlign.Center);
                }
                string name = T(item.Name);
                if (BitmapFont.MeasureWidth(name, 0.64f) > 136f) name = name.Substring(0, Math.Min(name.Length, 22)) + "..";
                ui.Text(name, 50f, ry + 8f, isPlacing ? Theme.SelectedText : Theme.Text, 0.64f, UiTextAlign.Left, false);
                bool fav = _game.Favorites.Contains(item.FavoriteKey);
                ui.Text(fav ? "FAV" : "---", 210f, ry + 9f, fav ? Theme.AccentSoft : new Color(82, 100, 124, 255), 0.6f, UiTextAlign.Center, false);
                if (starHover && _leftPressed)
                {
                    _leftPressed = false;
                    _game.ToggleFavorite(item.FavoriteKey);
                    Sfx("sfx_click.wav");
                }
                else if (hover && _leftPressed)
                {
                    _leftPressed = false;
                    if (_game.SubcircuitReadOnly) { _game.ShowStatus("Subcircuit view is read-only."); }
                    else
                    {
                        _placing = true;
                        _placementKind = item.Kind;
                        _placementKey = item.Key;
                        _placementSubcircuitId = item.IsCustom ? item.SubcircuitId : string.Empty;
                        _libraryDragCandidate = true;
                        _libraryDragKey = item.FavoriteKey;
                        CancelWire();
                        Sfx("sfx_click.wav");
                    }
                }
            }
            if (maxScroll > 0)
            {
                float trackH = 420f;
                float thumbH = Math.Max(24f, trackH * 12f / Math.Max(13, items.Count));
                float thumbY = 284f + (trackH - thumbH) * (_libraryScroll / (float)Math.Max(1, maxScroll));
                ui.Rect(226f, 284f, 4f, trackH, new Color(12, 20, 30, 255));
                ui.Rect(226f, thumbY, 4f, thumbH, Theme.Accent);
            }
            Label(ui, "WHEEL scroll  •  click item then click canvas", 116f, 704f, Theme.MutedText, 0.58f, UiTextAlign.Center);
        }

        /// <summary>
        /// Smalls the button using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="label">The label</param>
        /// <param name="selected">The selected</param>
        /// <param name="enabled">The enabled</param>
        /// <returns>The bool</returns>
        private bool SmallButton(UiBatch ui, float x, float y, float w, string label, bool selected = false, bool enabled = true)
        {
            return Button(ui, x, y, w, 22f, label, selected, enabled, 0.58f);
        }

        /// <summary>
        /// Ints the prop row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="c">The </param>
        /// <param name="key">The key</param>
        /// <param name="label">The label</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="step">The step</param>
        /// <param name="y">The </param>
        /// <param name="suffix">The suffix</param>
        private void IntPropRow(UiBatch ui, CircuitComponent c, string key, string label, int min, int max, int step, ref float y, string suffix = "")
        {
            if (_blockUiInput || _game.SubcircuitReadOnly) { }
            int current = c.GetInt(key, min);
            Label(ui, label, 1014f, y, Theme.Text, 0.66f);
            ui.Text(current + suffix, 1134f, y, Theme.Accent, 0.66f, UiTextAlign.Right, false);
            if (SmallButton(ui, 1142f, y - 4f, 26f, "-", false, !_game.SubcircuitReadOnly) && current > min)
                _game.SetComponentProperty(c.Id, key, Math.Max(min, current - step).ToString(CultureInfo.InvariantCulture));
            if (SmallButton(ui, 1172f, y - 4f, 26f, "+", false, !_game.SubcircuitReadOnly) && current < max)
                _game.SetComponentProperty(c.Id, key, Math.Min(max, current + step).ToString(CultureInfo.InvariantCulture));
            y += 27f;
        }

        /// <summary>
        /// Floats the prop row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="c">The </param>
        /// <param name="key">The key</param>
        /// <param name="label">The label</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="step">The step</param>
        /// <param name="y">The </param>
        /// <param name="suffix">The suffix</param>
        /// <param name="format">The format</param>
        private void FloatPropRow(UiBatch ui, CircuitComponent c, string key, string label, float min, float max, float step, ref float y, string suffix = "", string format = "0.##")
        {
            float current = c.GetFloat(key, min);
            Label(ui, label, 1014f, y, Theme.Text, 0.66f);
            ui.Text(current.ToString(format, CultureInfo.InvariantCulture) + suffix, 1134f, y, Theme.Accent, 0.66f, UiTextAlign.Right, false);
            if (SmallButton(ui, 1142f, y - 4f, 26f, "-", false, !_game.SubcircuitReadOnly))
            {
                float next = Math.Max(min, current - step);
                _game.SetComponentProperty(c.Id, key, next.ToString("R", CultureInfo.InvariantCulture));
            }
            if (SmallButton(ui, 1172f, y - 4f, 26f, "+", false, !_game.SubcircuitReadOnly))
            {
                float next = Math.Min(max, current + step);
                _game.SetComponentProperty(c.Id, key, next.ToString("R", CultureInfo.InvariantCulture));
            }
            y += 27f;
        }

        /// <summary>
        /// Bools the prop row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="c">The </param>
        /// <param name="key">The key</param>
        /// <param name="label">The label</param>
        /// <param name="y">The </param>
        private void BoolPropRow(UiBatch ui, CircuitComponent c, string key, string label, ref float y)
        {
            bool current = c.GetBool(key, false);
            Label(ui, label, 1014f, y, Theme.Text, 0.66f);
            ui.Text(current ? T("ON") : T("OFF"), 1134f, y, current ? Theme.Positive : Theme.MutedText, 0.66f, UiTextAlign.Right);
            if (SmallButton(ui, 1142f, y - 4f, 56f, "TOGGLE", current, !_game.SubcircuitReadOnly))
                _game.SetComponentProperty(c.Id, key, current ? "0" : "1");
            y += 27f;
        }

        /// <summary>
        /// Cycles the color row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="c">The </param>
        /// <param name="y">The </param>
        private void CycleColorRow(UiBatch ui, CircuitComponent c, ref float y)
        {
            string current = c.GetProperty("Color", "red");
            Label(ui, "Color", 1014f, y, Theme.Text, 0.66f);
            ui.Text(current, 1134f, y, ComponentColor(current), 0.66f, UiTextAlign.Right, false);
            if (SmallButton(ui, 1142f, y - 4f, 56f, "NEXT", false, !_game.SubcircuitReadOnly))
            {
                string[] colors = { "red", "green", "amber", "blue", "cyan", "white", "purple" };
                int idx = Array.FindIndex(colors, x => x.Equals(current, StringComparison.OrdinalIgnoreCase));
                _game.SetComponentProperty(c.Id, "Color", colors[(idx + 1 + colors.Length) % colors.Length]);
            }
            y += 27f;
        }

        /// <summary>
        /// Draws the component properties using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="c">The </param>
        /// <param name="y">The </param>
        private void DrawComponentProperties(UiBatch ui, CircuitComponent c, ref float y)
        {
            bool ro = _game.SubcircuitReadOnly;
            switch (c.Kind)
            {
                case ComponentKind.And:
                case ComponentKind.Or:
                case ComponentKind.Nand:
                case ComponentKind.Nor:
                case ComponentKind.Xor:
                case ComponentKind.Xnor:
                    IntPropRow(ui, c, "Inputs", "Inputs", 2, 8, 1, ref y);
                    IntPropRow(ui, c, "DelayTicks", "DelayTicks", 0, 8, 1, ref y);
                    break;
                case ComponentKind.Not:
                case ComponentKind.Buffer:
                case ComponentKind.TriStateBuffer:
                    IntPropRow(ui, c, "DelayTicks", "DelayTicks", 0, 8, 1, ref y);
                    break;
                case ComponentKind.Switch:
                case ComponentKind.DigitalInput:
                case ComponentKind.PresenceSensor:
                {
                    bool value = c.GetBool("Value", false);
                    Label(ui, "Value", 1014f, y, Theme.Text, 0.66f);
                    ui.Text(value ? "HIGH" : "LOW", 1134f, y, value ? Theme.Positive : Theme.MutedText, 0.66f);
                    if (SmallButton(ui, 1142f, y - 4f, 76f, "TOGGLE", value, !ro))
                    {
                        _game.SetInput(c.Id, !value);
                        Sfx("sfx_toggle.wav");
                    }
                    y += 27f;
                    break;
                }
                case ComponentKind.PushButton:
                {
                    bool value = c.GetBool("Value", false);
                    Label(ui, "Momentary", 1014f, y, Theme.Text, 0.66f);
                    if (SmallButton(ui, 1142f, y - 4f, 76f, "PULSE", value, !ro))
                    {
                        _game.SetInput(c.Id, true);
                        _momentaryReleases.Add(new KeyValuePair<string, float>(c.Id, _time + 0.22f));
                        Sfx("sfx_toggle.wav");
                    }
                    y += 27f;
                    break;
                }
                case ComponentKind.DipSwitch:
                {
                    IntPropRow(ui, c, "Bits", "Bits", 1, 16, 1, ref y);
                    int bits = Math.Max(1, Math.Min(16, c.GetInt("Bits", 4)));
                    IntPropRow(ui, c, "Value", "Value", 0, (1 << Math.Min(bits, 15)) - 1, 1, ref y);
                    break;
                }
                case ComponentKind.Selector:
                {
                    IntPropRow(ui, c, "Width", "Width", 1, 16, 1, ref y, " bit");
                    int w = Math.Max(1, Math.Min(16, c.GetInt("Width", 4)));
                    IntPropRow(ui, c, "Value", "Value", 0, (1 << Math.Min(w, 15)) - 1, 1, ref y);
                    break;
                }
                case ComponentKind.TemperatureSensor:
                    FloatPropRow(ui, c, "Temperature", "Temperature", -20f, 120f, 5f, ref y, " C", "0");
                    FloatPropRow(ui, c, "Threshold", "Threshold", -20f, 120f, 1f, ref y, " C", "0");
                    break;
                case ComponentKind.Clock:
                case ComponentKind.Oscillator:
                case ComponentKind.PulseGenerator:
                case ComponentKind.SignalGenerator:
                    FloatPropRow(ui, c, "Frequency", "Frequency", 0.1f, 100f, 0.5f, ref y, " Hz", "0.##");
                    FloatPropRow(ui, c, "Duty", "Duty", 0.05f, 0.95f, 0.05f, ref y, string.Empty, "0.00");
                    BoolPropRow(ui, c, "Enabled", "Enabled", ref y);
                    BoolPropRow(ui, c, "InitialHigh", "InitialHigh", ref y);
                    break;
                case ComponentKind.Led:
                case ComponentKind.LedRgb:
                case ComponentKind.Lamp:
                case ComponentKind.Buzzer:
                case ComponentKind.SevenSegment:
                case ComponentKind.LedMatrix:
                case ComponentKind.HexDisplay:
                    CycleColorRow(ui, c, ref y);
                    if (c.Kind == ComponentKind.HexDisplay) IntPropRow(ui, c, "Width", "Width", 4, 16, 4, ref y);
                    break;
                case ComponentKind.BinaryIndicator:
                case ComponentKind.DigitalOutput:
                    IntPropRow(ui, c, "Width", "Width", 1, 16, 1, ref y, " bit");
                    break;
                case ComponentKind.Mux:
                case ComponentKind.Demux:
                case ComponentKind.Decoder:
                    IntPropRow(ui, c, "SelectBits", "SelectBits", 1, 3, 1, ref y);
                    IntPropRow(ui, c, "DelayTicks", "DelayTicks", 0, 8, 1, ref y);
                    break;
                case ComponentKind.Encoder:
                    IntPropRow(ui, c, "Inputs", "Inputs", 4, 8, 4, ref y);
                    break;
                case ComponentKind.HalfAdder:
                case ComponentKind.FullAdder:
                case ComponentKind.Comparator:
                    IntPropRow(ui, c, "DelayTicks", "DelayTicks", 0, 8, 1, ref y);
                    break;
                case ComponentKind.Adder:
                case ComponentKind.Subtractor:
                case ComponentKind.Alu:
                case ComponentKind.ShiftRegister:
                case ComponentKind.BusCustom:
                case ComponentKind.BusSplitter:
                case ComponentKind.BusMerger:
                    IntPropRow(ui, c, "Width", "Width", 1, 16, 1, ref y, " bit");
                    break;
                case ComponentKind.Register:
                case ComponentKind.BinaryCounter:
                    IntPropRow(ui, c, "Width", "Width", 1, 16, 1, ref y, " bit");
                    IntPropRow(ui, c, "Initial", "Initial", 0, 15, 1, ref y, " / 255");
                    break;
                case ComponentKind.DecadeCounter:
                    IntPropRow(ui, c, "Initial", "Initial", 0, 9, 1, ref y);
                    break;
                case ComponentKind.SrLatch:
                case ComponentKind.SrFlipFlop:
                case ComponentKind.DFlipFlop:
                case ComponentKind.JkFlipFlop:
                case ComponentKind.TFlipFlop:
                case ComponentKind.DLatch:
                case ComponentKind.MemoryBit:
                    IntPropRow(ui, c, "Initial", "Initial", 0, 1, 1, ref y);
                    break;
                case ComponentKind.RegisterFile:
                    IntPropRow(ui, c, "Width", "Width", 1, 16, 1, ref y, " bit");
                    IntPropRow(ui, c, "Count", "Count", 2, 16, 1, ref y);
                    break;
                case ComponentKind.Ram:
                    IntPropRow(ui, c, "Width", "Width", 1, 16, 1, ref y, " bit");
                    IntPropRow(ui, c, "AddrBits", "AddrBits", 1, 8, 1, ref y);
                    break;
                case ComponentKind.Rom:
                    IntPropRow(ui, c, "Width", "Width", 4, 16, 4, ref y, " bit");
                    IntPropRow(ui, c, "AddrBits", "AddrBits", 1, 8, 1, ref y);
                    Label(ui, "Data", 1014f, y, Theme.Text, 0.66f);
                    ui.Text(c.GetProperty("Data", "0123456789ABCDEF"), 1134f, y, Theme.Accent, 0.58f, UiTextAlign.Right, false);
                    if (SmallButton(ui, 1142f, y - 4f, 76f, "PATTERN", false, !ro))
                    {
                        string[] patterns = { "0123456789ABCDEF", "0011223344556677", "F0F0F0F0F0F0F0F0", "0001020304050607" };
                        string cur = c.GetProperty("Data", patterns[0]);
                        int idx = Array.IndexOf(patterns, cur);
                        _game.SetComponentProperty(c.Id, "Data", patterns[(idx + 1 + patterns.Length) % patterns.Length]);
                    }
                    y += 27f;
                    break;
                case ComponentKind.Timer:
                case ComponentKind.TimeComparator:
                    FloatPropRow(ui, c, "DurationMs", "DurationMs", 100f, 10000f, 100f, ref y, " ms", "0");
                    break;
                case ComponentKind.ProgrammableCounter:
                    IntPropRow(ui, c, "Target", "Target", 1, 255, 1, ref y);
                    IntPropRow(ui, c, "Width", "Width", 1, 16, 1, ref y, " bit");
                    break;
                case ComponentKind.SequenceGenerator:
                    IntPropRow(ui, c, "Steps", "Steps", 2, 8, 1, ref y);
                    break;
                case ComponentKind.StateController:
                    IntPropRow(ui, c, "Initial", "Initial", 0, 3, 1, ref y);
                    break;
                case ComponentKind.AutomationModule:
                    FloatPropRow(ui, c, "StepMs", "StepMs", 50f, 5000f, 50f, ref y, " ms", "0");
                    Label(ui, "Mode", 1014f, y, Theme.Text, 0.66f);
                    ui.Text(c.GetProperty("Mode", "TrafficLight"), 1134f, y, Theme.Accent, 0.62f, UiTextAlign.Right, false);
                    if (SmallButton(ui, 1142f, y - 4f, 76f, "NEXT", false, !ro))
                    {
                        string[] modes = { "TrafficLight", "Door", "Sorter", "Conveyor", "Elevator", "Temperature" };
                        string cur = c.GetProperty("Mode", "TrafficLight");
                        int idx = Array.IndexOf(modes, cur);
                        _game.SetComponentProperty(c.Id, "Mode", modes[(idx + 1 + modes.Length) % modes.Length]);
                    }
                    y += 27f;
                    break;
                case ComponentKind.LogicRelay:
                    CycleColorRow(ui, c, ref y);
                    break;
                case ComponentKind.CustomSubcircuit:
                {
                    SubcircuitDefinition def = _game.Project.FindSubcircuit(c.GetProperty("SubcircuitId"));
                    Label(ui, def != null ? "Subcircuit: " + def.Name : "Missing definition", 1014f, y, def != null ? Theme.AccentSoft : Theme.Negative, 0.66f);
                    y += 26f;
                    if (def != null) { Label(ui, def.Ports.Count + " exposed ports  •  " + def.Components.Count + " inner components", 1014f, y, Theme.MutedText, 0.62f); y += 26f; }
                    break;
                }
            }
            if ((c.Kind == ComponentKind.Ram || c.Kind == ComponentKind.RegisterFile) && y < 520f)
            {
                uint[] memory = _game.Simulation.GetComponentMemory(c.Id);
                if (memory != null && memory.Length > 0)
                {
                    Label(ui, "MEMORY (click cell +1)", 1014f, y, Theme.AccentSoft, 0.62f);
                    y += 24f;
                    int width = Math.Max(1, Math.Min(16, c.GetInt("Width", 4)));
                    uint mask = SignalMath.Mask(width);
                    int rows = Math.Min(2, (memory.Length + 7) / 8);
                    for (int r = 0; r < rows; r++)
                    {
                        for (int col = 0; col < 8; col++)
                        {
                            int addr = r * 8 + col;
                            if (addr >= memory.Length) break;
                            string label = addr.ToString("X") + ":" + memory[addr].ToString("X");
                            if (RawButton(ui, 1014f + col * 31f, y, 29f, 20f, label, false, !_blockUiInput, 0.52f, false))
                            {
                                _game.Simulation.WriteMemoryValue(c.Id, addr, (memory[addr] + 1u) & mask);
                                Sfx("sfx_toggle.wav");
                            }
                        }
                        y += 24f;
                    }
                }
            }
        }

        /// <summary>
        /// Draws the right panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawRightPanel(UiBatch ui)
        {
            UiWidgets.Panel(ui, CanvasRight, TopBarH, RightW, 720f - TopBarH - BottomH, Theme, false, false);
            Label(ui, "PROPERTIES / INFO", CanvasRight + 12f, 72f, Theme.Accent, 0.84f);
            string selId = FirstSelectedComponent();
            CircuitComponent selected = _game.FindActiveComponent(selId);
            if (selected != null)
            {
                float y = 98f;
                ComponentCatalogEntry entry = ComponentCatalog.Get(selected.Kind);
                Label(ui, T(selected.Label), 1014f, y, Theme.SelectedText, 0.86f, UiTextAlign.Left, false); y += 22f;
                Label(ui, entry != null ? T(entry.Name) : selected.Kind.ToString(), 1014f, y, Theme.AccentSoft, 0.68f, UiTextAlign.Left, false); y += 20f;
                ui.Text("#" + selected.Id + "  " + T("ROT") + " " + (selected.Rotation * 90) + "  (" + selected.X.ToString("0") + ", " + selected.Y.ToString("0") + ")", 1014f, y, Theme.MutedText, 0.6f, UiTextAlign.Left, false); y += 20f;
                if (selected.Terminals.Count > 0)
                {
                    string stateText = T("STATE") + ": ";
                    LogicState st = _game.Simulation.GetSinkState(selected.Id);
                    bool sink = selected.Kind == ComponentKind.Led || selected.Kind == ComponentKind.LedRgb || selected.Kind == ComponentKind.Lamp ||
                                selected.Kind == ComponentKind.Buzzer || selected.Kind == ComponentKind.SevenSegment || selected.Kind == ComponentKind.LedMatrix ||
                                selected.Kind == ComponentKind.HexDisplay || selected.Kind == ComponentKind.BinaryIndicator || selected.Kind == ComponentKind.DigitalOutput;
                    if (sink) stateText += st.ToString().ToUpperInvariant();
                    else
                    {
                        List<string> outs = selected.OutputNames();
                        if (outs.Count > 0)
                        {
                            LogicSignal sig = _game.Simulation.GetTerminalSignal(selected.Id + "." + outs[0]);
                            stateText += sig.ToString();
                        }
                        else stateText += st.ToString().ToUpperInvariant();
                    }
                    LogicSignal probe = !string.IsNullOrEmpty(_game.ProbeTerminalId) ? _game.Simulation.GetTerminalSignal(_game.ProbeTerminalId) : LogicSignal.HighZ;
                    Label(ui, stateText, 1014f, y, Theme.Text, 0.64f, UiTextAlign.Left, false); y += 22f;
                }
                if (_game.SubcircuitReadOnly) { Label(ui, "READ-ONLY HIERARCHY VIEW", 1014f, y, Theme.AccentSoft, 0.62f); y += 20f; }
                DrawComponentProperties(ui, selected, ref y);
                y += 4f;
                bool ro = _game.SubcircuitReadOnly;
                if (SmallButton(ui, 1014f, y, 58f, "ROTATE", false, !ro)) { _game.RotateSelected(); Sfx("sfx_step.wav"); }
                if (SmallButton(ui, 1076f, y, 56f, "LABEL", false, !ro)) BeginTextEdit("label", selected.Label);
                if (SmallButton(ui, 1136f, y, 58f, "DUP", false, !ro)) { _game.DuplicateSelected(); Sfx("sfx_place.wav"); }
                if (SmallButton(ui, 1198f, y, 62f, "DELETE", false, !ro)) { _game.DeleteSelected(); Sfx("sfx_click.wav"); }
                y += 26f;
                if (SmallButton(ui, 1014f, y, 56f, "COPY", false, !ro)) { _game.CopySelection(); Sfx("sfx_click.wav"); }
                if (SmallButton(ui, 1074f, y, 56f, "GROUP", false, !ro)) { _game.GroupSelected(); Sfx("sfx_click.wav"); }
                if (SmallButton(ui, 1134f, y, 62f, "UNGROUP", false, !ro)) { _game.UngroupSelected(); Sfx("sfx_click.wav"); }
                if (selected.Kind == ComponentKind.CustomSubcircuit)
                {
                    if (SmallButton(ui, 1200f, y, 60f, "VIEW", true, true))
                    {
                        _game.EnterSubcircuit(selected.GetProperty("SubcircuitId"));
                        _needsFit = true;
                    }
                }
                else if (SmallButton(ui, 1200f, y, 60f, "SUB", false, !ro))
                {
                    BeginTextEdit("subcircuit", "SUB" + (_game.Project.Subcircuits.Count + 1));
                }
                y += 30f;
                if (entry != null && _showTechnical)
                {
                    ui.Rect(1010f, y, 260f, 1f, Theme.Border); y += 8f;
                    Label(ui, "TECHNICAL CARD", 1014f, y, Theme.Accent, 0.72f); y += 20f;
                    DrawTechnicalText(ui, entry, ref y);
                }
            }
            else if (_game.SelectedWires.Count > 0)
            {
                string wireId = string.Empty;
                foreach (string id in _game.SelectedWires) { wireId = id; break; }
                CircuitWire wire = _game.FindActiveWire(wireId);
                float y = 100f;
                Label(ui, "WIRE " + wireId, 1014f, y, Theme.SelectedText, 0.82f, UiTextAlign.Left, false); y += 24f;
                if (wire != null)
                {
                    Label(ui, "FROM " + _game.TerminalDisplay(wire.FromTerminalId), 1014f, y, Theme.Text, 0.64f, UiTextAlign.Left, false); y += 20f;
                    Label(ui, "TO " + _game.TerminalDisplay(wire.ToTerminalId), 1014f, y, Theme.Text, 0.64f, UiTextAlign.Left, false); y += 22f;
                    LogicSignal sig = _game.Simulation.GetTerminalSignal(wire.FromTerminalId);
                    Label(ui, T("SIGNAL") + ": " + sig, 1014f, y, StateColor(sig), 0.66f, UiTextAlign.Left, false); y += 24f;
                    Label(ui, T("WIRE COLOR"), 1014f, y, Theme.AccentSoft, 0.66f); y += 22f;
                    for (int i = 0; i < WireColors.Length; i++)
                    {
                        float bx = 1014f + (i % 4) * 44f;
                        float by = y + (i / 4) * 30f;
                        bool hover = !_blockUiInput && Hover(bx, by, 40f, 24f);
                        ui.Rect(bx, by, 40f, 24f, ParseColor(WireColors[i]));
                        ui.Outline(bx, by, 40f, 24f, hover ? 2f : 1f, hover ? Theme.BorderBright : new Color(10, 16, 24, 255));
                        if (hover && _leftPressed && !_game.SubcircuitReadOnly)
                        {
                            _leftPressed = false;
                            _game.SetWireColor(wireId, WireColors[i]);
                            Sfx("sfx_click.wav");
                        }
                    }
                    y += 62f;
                    if (SmallButton(ui, 1014f, y, 110f, "DELETE WIRE", false, !_game.SubcircuitReadOnly)) { _game.DisconnectWire(wireId); Sfx("sfx_click.wav"); }
                    y += 34f;
                    Label(ui, "Click endpoints in the canvas to probe terminals.", 1014f, y, Theme.MutedText, 0.62f);
                }
            }
            else
            {
                float y = 100f;
                if (!string.IsNullOrEmpty(_game.ProbeTerminalId))
                {
                    MultimeterReading probe = _game.MeasureProbe();
                    Label(ui, "PROBE", 1014f, y, Theme.AccentSoft, 0.76f); y += 20f;
                    Label(ui, _game.TerminalDisplay(_game.ProbeTerminalId), 1014f, y, Theme.SelectedText, 0.68f, UiTextAlign.Left, false); y += 20f;
                    Label(ui, probe.Display, 1014f, y, StateColor(probe.State), 0.66f, UiTextAlign.Left, false); y += 24f;
                }
                Label(ui, "SELECT SOMETHING TO EDIT", 1014f, y, Theme.Accent, 0.72f); y += 24f;
                DrawWrapped(ui, "Click a component to inspect its live state and properties. Click a terminal to probe it or start a wire. Drag components or selection boxes; use mouse wheel to zoom and middle mouse to pan.", 1014f, y, 254f, Theme.Text, 0.66f, 7, false);
                y += 136f;
                ui.Rect(1010f, y, 260f, 1f, Theme.Border); y += 10f;
                Label(ui, T("PROJECT STATS"), 1014f, y, Theme.Accent, 0.72f); y += 22f;
                ui.Text(T("COMPONENTS") + ": " + _game.CurrentComponents.Count, 1014f, y, Theme.Text, 0.66f); y += 18f;
                ui.Text(T("WIRES") + ": " + _game.CurrentWires.Count, 1014f, y, Theme.Text, 0.66f); y += 18f;
                ui.Text(T("SUBCIRCUITS") + ": " + _game.Project.Subcircuits.Count, 1014f, y, Theme.Text, 0.66f); y += 18f;
                ui.Text(T("NETS") + ": " + _game.Simulation.Nets.Count, 1014f, y, Theme.Text, 0.66f); y += 18f;
                ui.Text(T("TICK") + ": " + _game.Simulation.TickCount + "  " + _game.Simulation.SimTimeMs.ToString("0", CultureInfo.InvariantCulture) + " ms", 1014f, y, Theme.Text, 0.66f); y += 18f;
                ui.Text(T("SPEED") + ": " + _game.Simulation.Settings.Speed.ToString("0.00", CultureInfo.InvariantCulture) + "x", 1014f, y, Theme.Text, 0.66f); y += 18f;
                ui.Text(T("ERRORS") + ": " + _game.Diagnostics.Count(d => d.Severity == DiagnosticSeverity.Error) + "  " + T("WARNINGS") + ": " + _game.Diagnostics.Count(d => d.Severity == DiagnosticSeverity.Warning), 1014f, y, Theme.MutedText, 0.64f); y += 22f;
                DrawWrapped(ui, "Shortcuts: Space run/pause, N step, R rotate, Del delete, C/V copy/paste, D duplicate, G group, Z/Y undo/redo, F fit, wheel zoom.", 1014f, y, 254f, Theme.MutedText, 0.62f, 6, false);
            }
        }

        /// <summary>
        /// Draws the technical text using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="entry">The entry</param>
        /// <param name="y">The </param>
        private void DrawTechnicalText(UiBatch ui, ComponentCatalogEntry entry, ref float y)
        {
            float scale = 0.62f;
            TechnicalSection(ui, ref y, "FUNCTION", entry.Function, Theme.Text, scale);
            TechnicalSection(ui, ref y, "INPUTS / OUTPUTS", entry.Description, Theme.MutedText, scale);
            if (!string.IsNullOrEmpty(entry.TruthTable)) TechnicalSection(ui, ref y, "TRUTH / BEHAVIOR", entry.TruthTable, Theme.Accent, scale);
            if (!string.IsNullOrEmpty(entry.Example)) TechnicalSection(ui, ref y, "EXAMPLE", entry.Example, Theme.Text, scale);
        }

        /// <summary>
        /// Technicals the section using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="y">The </param>
        /// <param name="title">The title</param>
        /// <param name="body">The body</param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        private void TechnicalSection(UiBatch ui, ref float y, string title, string body, Color color, float scale)
        {
            float bottom = 584f;
            if (y > bottom - 18f) return;
            Label(ui, title, 1014f, y, Theme.AccentSoft, 0.62f);
            y += 16f;
            if (string.IsNullOrEmpty(body)) return;
            List<string> lines = WrapText(T(body), scale, 252f);
            for (int i = 0; i < lines.Count && y < bottom - 12f; i++)
            {
                ui.Text(lines[i], 1014f, y, color, scale, UiTextAlign.Left, false);
                y += 14f;
            }
            y += 2f;
        }

        /// <summary>
        /// Draws the bottom panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBottomPanel(UiBatch ui)
        {
            UiWidgets.Panel(ui, CanvasLeft, CanvasBottom, CircuitMasterGame.DesignWidth - CanvasLeft, BottomH, Theme, false, false);
            string[] tabs = { "CONSOLE", "ERRORS", "ANALYZER", "SCOPE", "MULTIMETER", "STATS", "GENERATOR" };
            float x = CanvasLeft + 8f;
            for (int i = 0; i < tabs.Length; i++)
            {
                float w = i == 4 ? 108f : i == 1 ? 92f : i == 5 ? 74f : i == 3 ? 78f : 96f;
                string label = tabs[i] == "ERRORS" ? "ERRORS (" + _game.Diagnostics.Count + ")" : tabs[i];
                if (Button(ui, x, CanvasBottom + 6f, w, 22f, label, _bottomTab == i, true, 0.62f, false))
                {
                    _bottomTab = i;
                    Sfx("sfx_click.wav");
                }
                x += w + 4f;
            }
            float cy = CanvasBottom + 32f;
            switch (_bottomTab)
            {
                case 0: DrawConsoleTab(ui, cy); break;
                case 1: DrawErrorsTab(ui, cy); break;
                case 2: DrawAnalyzerTab(ui, cy); break;
                case 3: DrawScopeTab(ui, cy); break;
                case 4: DrawMultimeterTab(ui, cy); break;
                case 5: DrawStatsTab(ui, cy); break;
                default: DrawGeneratorTab(ui, cy); break;
            }
        }

        /// <summary>
        /// Draws the console tab using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="y">The </param>
        private void DrawConsoleTab(UiBatch ui, float y)
        {
            if (!string.IsNullOrEmpty(_game.ProbeTerminalId))
            {
                ui.Text(T("PROBE") + ": " + _game.TerminalDisplay(_game.ProbeTerminalId) + " -> " + _game.Simulation.GetTerminalSignal(_game.ProbeTerminalId),
                    CanvasLeft + 14f, y, Theme.AccentSoft, 0.64f, UiTextAlign.Left, false);
                y += 17f;
            }
            int start = Math.Max(0, _game.ConsoleLog.Count - 5);
            for (int i = start; i < _game.ConsoleLog.Count; i++)
            {
                ui.Text(_game.ConsoleLog[i], CanvasLeft + 14f, y, i == _game.ConsoleLog.Count - 1 ? Theme.SelectedText : Theme.MutedText, 0.62f, UiTextAlign.Left, false);
                y += 16f;
            }
        }

        /// <summary>
        /// Draws the errors tab using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="y">The </param>
        private void DrawErrorsTab(UiBatch ui, float y)
        {
            if (_game.Diagnostics.Count == 0)
            {
                ui.Text(T("No problems detected. Diagnostics check floating inputs, output conflicts, loops and configuration."), CanvasLeft + 14f, y + 6f, Theme.Positive, 0.68f);
                return;
            }
            int start = Math.Max(0, _game.Diagnostics.Count - 4);
            for (int i = start; i < _game.Diagnostics.Count && i < start + 4; i++)
            {
                CircuitDiagnostic diag = _game.Diagnostics[i];
                float ry = y + (i - start) * 18f;
                bool hover = !_blockUiInput && Hover(CanvasLeft + 8f, ry - 2f, 1024f, 17f);
                if (hover) ui.Rect(CanvasLeft + 8f, ry - 2f, 1024f, 17f, new Color(28, 44, 66, 200));
                Color col = diag.Severity == DiagnosticSeverity.Error ? Theme.Negative : diag.Severity == DiagnosticSeverity.Warning ? Theme.AccentSoft : Theme.MutedText;
                string text = "[" + diag.Code + "] " + T(diag.Message);
                ui.Text(text, CanvasLeft + 14f, ry, col, 0.62f, UiTextAlign.Left, false);
                if (hover && _leftPressed)
                {
                    _leftPressed = false;
                    if (!string.IsNullOrEmpty(diag.ComponentId)) _game.SelectComponent(diag.ComponentId);
                    if (!string.IsNullOrEmpty(diag.TerminalId)) _game.ProbeTerminalId = diag.TerminalId;
                    Sfx("sfx_click.wav");
                }
            }
        }

        /// <summary>
        /// Probes the terminal for history
        /// </summary>
        /// <returns>The string</returns>
        private string ProbeTerminalForHistory()
        {
            if (!string.IsNullOrEmpty(_game.ProbeTerminalId)) return _game.ProbeTerminalId;
            foreach (SimNode node in _game.Simulation.NodeList)
            {
                if (node.Outputs.Count > 0) return node.Outputs[0].Id;
            }
            return string.Empty;
        }

        /// <summary>
        /// Draws the analyzer tab using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="y">The </param>
        private void DrawAnalyzerTab(UiBatch ui, float y)
        {
            string probe = ProbeTerminalForHistory();
            if (string.IsNullOrEmpty(probe) || _game.Simulation.GetHistoryCount(probe) == 0)
            {
                ui.Text(T("Click a terminal to probe it, or run the simulation to capture waveforms."), CanvasLeft + 14f, y + 6f, Theme.MutedText, 0.68f);
                return;
            }
            SignalAnalysis analysis = LogicAnalyzer.Analyze(_game.Simulation, probe, _game.Simulation.Settings.TickMs);
            ui.Text(T("CHANNEL") + ": " + _game.TerminalDisplay(probe) + "   " + T("RISING") + " " + analysis.RisingEdges + "   " + T("FALLING") + " " + analysis.FallingEdges +
                    "   " + T("FREQ") + " " + analysis.FrequencyHz.ToString("0.00", CultureInfo.InvariantCulture) + " Hz   " + T("PERIOD") + " " + analysis.PeriodMs.ToString("0", CultureInfo.InvariantCulture) + " ms",
                CanvasLeft + 14f, y, Theme.Accent, 0.62f, UiTextAlign.Left, false);
            float waveY = y + 20f, waveH = 68f;
            DrawWaveform(ui, analysis.Samples, CanvasLeft + 14f, waveY, 680f, waveH, Theme.Accent, _game.Simulation.Settings.TickMs, _scopeTimeScale);
            // Additional channels from connected outputs.
            float x2 = CanvasLeft + 710f;
            int ch = 0;
            foreach (SimNode node in _game.Simulation.NodeList)
            {
                if (ch >= 3) break;
                if (node.Id + "." == probe) continue;
                if (node.Outputs.Count == 0) continue;
                string tid = node.Outputs[0].Id;
                if (tid == probe) continue;
                int[] samples = _game.Simulation.GetHistory(tid);
                if (samples.Length == 0) continue;
                ui.Text(node.Source.Label, x2, waveY + ch * 23f, Theme.MutedText, 0.58f, UiTextAlign.Left, false);
                DrawMiniWave(ui, samples, x2, waveY + ch * 23f + 10f, 210f, 9f, StateColor(LogicState.High));
                ch++;
            }
        }

        /// <summary>
        /// Draws the waveform using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="samples">The samples</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="color">The color</param>
        /// <param name="tickMs">The tick ms</param>
        /// <param name="timeScale">The time scale</param>
        private void DrawWaveform(UiBatch ui, int[] samples, float x, float y, float w, float h, Color color, float tickMs, float timeScale)
        {
            ui.Rect(x, y, w, h, new Color(4, 9, 16, 255));
            ui.Outline(x, y, w, h, 1f, new Color(46, 74, 104, 255));
            for (int g = 1; g < 4; g++) ui.Line(x, y + h * g / 4f, x + w, y + h * g / 4f, 1f, new Color(28, 46, 68, 255));
            if (samples.Length == 0) return;
            int count = Math.Min(samples.Length, Math.Max(8, (int)(w / (2f * Math.Max(0.25f, timeScale)))));
            int start = samples.Length - count;
            float step = w / Math.Max(1, count - 1);
            float lastX = x, lastY = y + h - (samples[start] == 1 ? h - 8f : 8f);
            for (int i = 1; i < count; i++)
            {
                int val = samples[start + i];
                float nx = x + i * step;
                float ny = y + h - (val == 1 ? h - 8f : val == 0 ? 8f : h * 0.5f);
                ui.Line(lastX, lastY, nx, lastY, 1.6f, color);
                if (Math.Abs(ny - lastY) > 0.5f) ui.Line(nx, lastY, nx, ny, 1.6f, color);
                lastX = nx; lastY = ny;
            }
            ui.Text(tickMs.ToString("0", CultureInfo.InvariantCulture) + " ms/tick", x + 6f, y + 5f, Theme.MutedText, 0.58f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the mini wave using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="samples">The samples</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="color">The color</param>
        private void DrawMiniWave(UiBatch ui, int[] samples, float x, float y, float w, float h, Color color)
        {
            if (samples.Length == 0) return;
            int count = Math.Min(samples.Length, 96);
            int start = samples.Length - count;
            float step = w / Math.Max(1, count - 1);
            float lastX = x, lastY = y + (samples[start] == 1 ? 0f : h);
            for (int i = 1; i < count; i++)
            {
                float nx = x + i * step;
                float ny = y + (samples[start + i] == 1 ? 0f : h);
                ui.Line(lastX, lastY, nx, lastY, 1.2f, color);
                if (Math.Abs(ny - lastY) > 0.4f) ui.Line(nx, lastY, nx, ny, 1.2f, color);
                lastX = nx; lastY = ny;
            }
        }

        /// <summary>
        /// Draws the scope tab using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="y">The </param>
        private void DrawScopeTab(UiBatch ui, float y)
        {
            if (Button(ui, CanvasLeft + 8f, y, 78f, 20f, _game.Oscilloscope.Settings.Paused ? "RESUME" : "PAUSE", false, true, 0.6f))
                _game.Oscilloscope.Settings.Paused = !_game.Oscilloscope.Settings.Paused;
            if (Button(ui, CanvasLeft + 90f, y, 74f, 20f, "TIME -")) { _scopeTimeScale = Math.Max(0.25f, _scopeTimeScale / 1.4f); _game.Oscilloscope.SetTimeScale(_scopeTimeScale); }
            if (Button(ui, CanvasLeft + 168f, y, 74f, 20f, "TIME +")) { _scopeTimeScale = Math.Min(8f, _scopeTimeScale * 1.4f); _game.Oscilloscope.SetTimeScale(_scopeTimeScale); }
            if (Button(ui, CanvasLeft + 246f, y, 74f, 20f, "VERT -")) _scopeVerticalScale = Math.Max(0.25f, _scopeVerticalScale / 1.25f);
            if (Button(ui, CanvasLeft + 324f, y, 74f, 20f, "VERT +")) _scopeVerticalScale = Math.Min(4f, _scopeVerticalScale * 1.25f);
            string probe = ProbeTerminalForHistory();
            if (string.IsNullOrEmpty(probe) || _game.Simulation.GetHistoryCount(probe) == 0)
            {
                ui.Text(T("No captured signal yet. Run the simulation and click a terminal to probe."), CanvasLeft + 14f, y + 30f, Theme.MutedText, 0.68f);
                return;
            }
            int[] samples = _game.Simulation.GetHistory(probe);
            ui.Text(T("CH A") + ": " + _game.TerminalDisplay(probe), CanvasLeft + 414f, y + 3f, Theme.Accent, 0.6f, UiTextAlign.Left, false);
            DrawWaveform(ui, samples, CanvasLeft + 8f, y + 24f, 700f, 64f, Theme.Accent, _game.Simulation.Settings.TickMs, _scopeTimeScale / Math.Max(0.25f, _scopeVerticalScale));
            string second = string.Empty;
            foreach (SimNode node in _game.Simulation.NodeList)
            {
                if (node.Outputs.Count > 0)
                {
                    string tid = node.Outputs[0].Id;
                    if (tid != probe && _game.Simulation.GetHistoryCount(tid) > 0) { second = tid; break; }
                }
            }
            if (!string.IsNullOrEmpty(second))
            {
                ui.Text(T("CH B") + ": " + _game.TerminalDisplay(second), CanvasLeft + 718f, y + 3f, Theme.AccentSoft, 0.6f, UiTextAlign.Left, false);
                DrawWaveform(ui, _game.Simulation.GetHistory(second), CanvasLeft + 718f, y + 24f, 310f, 64f, Theme.AccentSoft, _game.Simulation.Settings.TickMs, _scopeTimeScale / Math.Max(0.25f, _scopeVerticalScale));
            }
        }

        /// <summary>
        /// Draws the multimeter tab using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="y">The </param>
        private void DrawMultimeterTab(UiBatch ui, float y)
        {
            string probe = _game.ProbeTerminalId;
            if (string.IsNullOrEmpty(probe))
            {
                ui.Text(T("Click a terminal in the circuit to probe it with the multimeter."), CanvasLeft + 14f, y + 8f, Theme.MutedText, 0.7f);
                return;
            }
            MultimeterReading r = _game.MeasureProbe();
            ui.Text(_game.TerminalDisplay(probe), CanvasLeft + 14f, y, Theme.AccentSoft, 0.68f, UiTextAlign.Left, false);
            ui.Text(r.Display, CanvasLeft + 14f, y + 20f, StateColor(r.State), 0.92f, UiTextAlign.Left, false);
            ui.Text(T("VOLTAGE") + ": " + r.Voltage.ToString("0.0", CultureInfo.InvariantCulture) + " V", CanvasLeft + 310f, y + 4f, Theme.Text, 0.68f, UiTextAlign.Left, false);
            ui.Text(T("CONTINUITY") + ": " + T(r.Continuous ? "YES" : "NO") + "    " + T("OPEN") + ": " + T(r.Open ? "YES" : "NO"), CanvasLeft + 310f, y + 26f, Theme.Text, 0.68f, UiTextAlign.Left, false);
            ui.Text(T("WIDTH") + ": " + r.Width + " bit", CanvasLeft + 620f, y + 4f, Theme.MutedText, 0.68f, UiTextAlign.Left, false);
            if (r.Width > 1) ui.Text(T("BUS VALUE") + ": 0x" + r.Value.ToString("X"), CanvasLeft + 620f, y + 26f, Theme.Accent, 0.68f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the stats tab using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="y">The </param>
        private void DrawStatsTab(UiBatch ui, float y)
        {
            string[] lines =
            {
                T("COMPONENTS") + ": " + _game.CurrentComponents.Count + "   " + T("WIRES") + ": " + _game.CurrentWires.Count + "   " + T("SUBCIRCUITS") + ": " + _game.Project.Subcircuits.Count + "   " + T("NETS") + ": " + _game.Simulation.Nets.Count,
                T("TICK") + ": " + _game.Simulation.TickCount + "   " + T("SIM TIME") + ": " + _game.Simulation.SimTimeMs.ToString("0", CultureInfo.InvariantCulture) + " ms   " + T("EVALUATIONS/TICK") + ": " + _game.Simulation.LastTickEvaluations,
                T("SPEED") + ": " + _game.Simulation.Settings.Speed.ToString("0.00", CultureInfo.InvariantCulture) + "x   " + T("FIXED STEP") + ": " + _game.Simulation.Settings.TickMs.ToString("0", CultureInfo.InvariantCulture) + " ms   " + T("GRID") + ": " + _game.Settings.GridSize + " px   " + T("ZOOM") + ": " + (_zoom * 100f).ToString("0", CultureInfo.InvariantCulture) + "%",
                T("ERRORS") + ": " + _game.Diagnostics.Count(d => d.Severity == DiagnosticSeverity.Error) + "   " + T("WARNINGS") + ": " + _game.Diagnostics.Count(d => d.Severity == DiagnosticSeverity.Warning) + "   " + T("CONFLICTS") + ": " + _game.Simulation.NetConflictCount + "   " + T("OSCILLATION") + ": " + T(_game.Simulation.HadOscillation ? "YES" : "NO"),
                T("UNDO DEPTH") + ": " + _game.UndoRedo.UndoCount + "   " + T("REDO DEPTH") + ": " + _game.UndoRedo.RedoCount + "   " + T("FPS-INDEPENDENT FIXED TICK SIMULATION")
            };
            for (int i = 0; i < lines.Length; i++) ui.Text(lines[i], CanvasLeft + 14f, y + i * 16f, i == 4 ? Theme.AccentSoft : Theme.Text, 0.62f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the generator tab using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="y">The </param>
        private void DrawGeneratorTab(UiBatch ui, float y)
        {
            CircuitComponent gen = _game.SelectedComponents.Count > 0 ? _game.FindActiveComponent(FirstSelectedComponent()) : null;
            if (gen != null && gen.Kind != ComponentKind.SignalGenerator) gen = null;
            if (gen == null)
            {
                foreach (CircuitComponent c in _game.CurrentComponents)
                    if (c.Kind == ComponentKind.SignalGenerator) { gen = c; break; }
            }
            if (gen == null)
            {
                ui.Text(T("No signal generator in the project. Add one to inject a configurable square wave."), CanvasLeft + 14f, y + 4f, Theme.MutedText, 0.68f);
                if (Button(ui, CanvasLeft + 690f, y, 180f, 24f, "ADD SIGNAL GENERATOR", true, !_game.SubcircuitReadOnly, 0.64f))
                {
                    float wx = Snap(ScreenToWorldX((CanvasLeft + CanvasRight) * 0.5f));
                    float wy = Snap(ScreenToWorldY((CanvasTop + CanvasBottom) * 0.5f));
                    _game.PlaceComponent(ComponentKind.SignalGenerator, wx, wy, "signal_generator");
                    Sfx("sfx_place.wav");
                }
                return;
            }
            Label(ui, gen.Label + "  (" + gen.Id + ")", CanvasLeft + 14f, y + 2f, Theme.Accent, 0.68f, UiTextAlign.Left, false);
            float fx = gen.GetFloat("Frequency", 5f), duty = gen.GetFloat("Duty", 0.5f);
            bool enabled = gen.GetBool("Enabled", true), initial = gen.GetBool("InitialHigh", false);
            if (Button(ui, CanvasLeft + 220f, y, 82f, 22f, enabled ? "ENABLED" : "DISABLED", enabled, true, 0.6f))
                _game.SetComponentProperty(gen.Id, "Enabled", enabled ? "0" : "1");
            if (Button(ui, CanvasLeft + 306f, y, 76f, 22f, initial ? "INIT HI" : "INIT LO", initial, true, 0.6f))
                _game.SetComponentProperty(gen.Id, "InitialHigh", initial ? "0" : "1");
            Label(ui, "FREQ " + fx.ToString("0.##", CultureInfo.InvariantCulture) + " Hz", CanvasLeft + 394f, y + 3f, Theme.Text, 0.64f);
            if (Button(ui, CanvasLeft + 500f, y, 30f, 22f, "-")) _game.SetComponentProperty(gen.Id, "Frequency", Math.Max(0.1f, fx - 0.5f).ToString("R", CultureInfo.InvariantCulture));
            if (Button(ui, CanvasLeft + 534f, y, 30f, 22f, "+")) _game.SetComponentProperty(gen.Id, "Frequency", Math.Min(100f, fx + 0.5f).ToString("R", CultureInfo.InvariantCulture));
            Label(ui, "DUTY " + (duty * 100f).ToString("0", CultureInfo.InvariantCulture) + "%", CanvasLeft + 578f, y + 3f, Theme.Text, 0.64f);
            if (Button(ui, CanvasLeft + 680f, y, 30f, 22f, "-")) _game.SetComponentProperty(gen.Id, "Duty", Math.Max(0.05f, duty - 0.05f).ToString("R", CultureInfo.InvariantCulture));
            if (Button(ui, CanvasLeft + 714f, y, 30f, 22f, "+")) _game.SetComponentProperty(gen.Id, "Duty", Math.Min(0.95f, duty + 0.05f).ToString("R", CultureInfo.InvariantCulture));
            LogicSignal q = _game.Simulation.GetTerminalSignal(gen.Id + ".Q");
            LogicSignal qn = _game.Simulation.GetTerminalSignal(gen.Id + ".QN");
            ui.Text("Q=" + q + "   QN=" + qn, CanvasLeft + 760f, y + 3f, StateColor(q), 0.64f, UiTextAlign.Left, false);
            if (Button(ui, CanvasLeft + 930f, y, 96f, 22f, "ADD ANOTHER")) _game.PlaceComponent(ComponentKind.SignalGenerator, Snap(ScreenToWorldX(CanvasRight - 120f)), Snap(ScreenToWorldY(CanvasBottom - 120f)), "signal_generator");
            int[] samples = _game.Simulation.GetHistory(gen.Id + ".Q");
            if (samples.Length > 0) DrawWaveform(ui, samples, CanvasLeft + 14f, y + 28f, 1000f, 48f, Theme.Accent, _game.Simulation.Settings.TickMs, _scopeTimeScale);
        }

        /// <summary>
        /// Draws the tutorial and challenge overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTutorialAndChallengeOverlay(UiBatch ui)
        {
            if (_game.ActiveChallenge != null)
            {
                float x = CanvasLeft + 10f, y = CanvasTop + 10f, w = 326f, h = 108f;
                UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
                Label(ui, _game.ActiveChallenge.Title, x + 12f, y + 8f, Theme.Accent, 0.78f, UiTextAlign.Left, false);
                Label(ui, T("OBJECTIVE"), x + 12f, y + 30f, Theme.AccentSoft, 0.62f);
                DrawWrapped(ui, _game.ActiveChallenge.Objective, x + 12f, y + 48f, w - 24f, Theme.Text, 0.62f, 3, false);
                Label(ui, T("TIME") + " " + _game.ChallengeTime.ToString("0.0", CultureInfo.InvariantCulture) + "s", x + w - 12f, y + 8f, Theme.MutedText, 0.6f, UiTextAlign.Right);
            }
            if (_game.ActiveTutorial != null)
            {
                TutorialDefinition def = _game.ActiveTutorial;
                float x = CanvasLeft + 10f, y = CanvasTop + 10f, w = 352f, h = _game.IsTutorialComplete ? 104f : 144f;
                UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
                Label(ui, def.Title, x + 12f, y + 8f, Theme.Accent, 0.78f, UiTextAlign.Left, false);
                if (_game.IsTutorialComplete)
                {
                    Label(ui, T("TUTORIAL COMPLETED"), x + 12f, y + 34f, Theme.Positive, 0.82f);
                    if (Button(ui, x + 12f, y + 64f, 160f, 26f, "BACK TO TUTORIALS", false, true, 0.62f))
                    { _game.Screen = GameScreen.Tutorials; return; }
                }
                else
                {
                    TutorialStep step = def.Steps[_game.TutorialStep];
                    Label(ui, T("STEP") + " " + (_game.TutorialStep + 1) + "/" + def.Steps.Count + "  " + step.Title, x + 12f, y + 30f, Theme.AccentSoft, 0.66f, UiTextAlign.Left, false);
                    DrawWrapped(ui, step.Instruction, x + 12f, y + 50f, w - 24f, Theme.Text, 0.64f, 4, false);
                    UiWidgets.ProgressBar(ui, x + 12f, y + h - 18f, w - 24f, 8f, (_game.TutorialStep) / (float)Math.Max(1, def.Steps.Count), Theme.Accent, Theme);
                }
            }
            if (_hoverTerminalId.Length > 0 && _game.Settings.ShowLabels)
            {
                string info = T("TERMINAL") + ": " + _game.TerminalDisplay(_hoverTerminalId) + "  " + _game.Simulation.GetTerminalSignal(_hoverTerminalId);
                float w = BitmapFont.MeasureWidth(info, 0.6f) + 16f;
                ui.Rect(CanvasRight - w - 10f, CanvasBottom - 28f, w, 22f, new Color(5, 10, 17, 225));
                ui.Text(info, CanvasRight - w - 2f, CanvasBottom - 23f, Theme.SelectedText, 0.6f, UiTextAlign.Left, false);
            }
        }

        /// <summary>
        /// Draws the evaluation modal using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEvaluationModal(UiBatch ui)
        {
            ChallengeEvaluation result = _game.LastEvaluation;
            ChallengeDefinition def = _game.ActiveChallenge;
            UiWidgets.ModalScrim(ui, CircuitMasterGame.DesignWidth, CircuitMasterGame.DesignHeight, 190, new Color(2, 5, 10, 255));
            float x = 300f, y = 112f, w = 680f, h = 500f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            Label(ui, result.Passed ? "CHALLENGE PASSED" : "CHALLENGE FAILED", 640f, y + 22f, result.Passed ? Theme.Positive : Theme.Negative, 1.45f, UiTextAlign.Center);
            Label(ui, def != null ? def.Title : string.Empty, 640f, y + 62f, Theme.SelectedText, 0.95f, UiTextAlign.Center, false);
            Label(ui, T("SCORE") + ": " + result.Score + " / 1000", 640f, y + 96f, Theme.Accent, 1.05f, UiTextAlign.Center);
            Label(ui, T("CHECKS") + ": " + result.ChecksPassed + " / " + result.ChecksTotal + "   " + T("COMPONENTS") + ": " + result.ComponentsUsed +
                "   " + T("ERRORS") + ": " + result.Errors + "   " + T("WARNINGS") + ": " + result.Warnings + "   " + T("TIME") + ": " + result.TimeSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s",
                640f, y + 126f, Theme.Text, 0.7f, UiTextAlign.Center);
            UiWidgets.Panel(ui, x + 28f, y + 160f, w - 56f, 108f, Theme, false, false);
            DrawWrapped(ui, result.Feedback, x + 42f, y + 172f, w - 84f, result.Passed ? Theme.Positive : Theme.AccentSoft, 0.72f, 5, false);
            if (def != null)
            {
                Label(ui, T("TECHNICAL EXPLANATION"), x + 32f, y + 284f, Theme.Accent, 0.74f);
                DrawWrapped(ui, def.Explanation, x + 32f, y + 306f, w - 64f, Theme.Text, 0.66f, 4, false);
            }
            float by = y + h - 60f;
            if (result.Passed)
            {
                if (Button(ui, x + 24f, by, 150f, 38f, "RETRY")) { _game.StartChallenge(def); _needsFit = true; }
                if (Button(ui, x + 184f, by, 150f, 38f, "EDIT CIRCUIT")) _game.DismissEvaluation();
                if (Button(ui, x + 344f, by, 170f, 38f, "NEXT CHALLENGE", true))
                {
                    IReadOnlyList<ChallengeDefinition> all = ChallengeSystem.All;
                    int idx = -1;
                    for (int i = 0; i < all.Count; i++) if (all[i].Id == def.Id) { idx = i; break; }
                    if (idx >= 0 && idx + 1 < all.Count) { _game.StartChallenge(all[idx + 1]); _challengeLevel = (int)all[idx + 1].Level; _needsFit = true; }
                    else { _game.DismissEvaluation(); _game.Screen = GameScreen.Challenges; }
                }
                if (Button(ui, x + 524f, by, 136f, 38f, "CHALLENGES")) { _game.DismissEvaluation(); _game.Screen = GameScreen.Challenges; }
            }
            else
            {
                if (Button(ui, x + 70f, by, 170f, 38f, "TRY AGAIN", true)) _game.DismissEvaluation();
                if (Button(ui, x + 252f, by, 170f, 38f, "RESTART")) { _game.StartChallenge(def); _needsFit = true; }
                if (Button(ui, x + 434f, by, 170f, 38f, "BACK TO CHALLENGES")) { _game.DismissEvaluation(); _game.Screen = GameScreen.Challenges; }
            }
        }
    }
}
