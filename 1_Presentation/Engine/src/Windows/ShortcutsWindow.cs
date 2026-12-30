using System;
using System.Collections.Generic;
using System.Text;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Shortcut;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Unity-style Shortcuts configuration window: preset toolbar, keyboard legend/key-map
    ///     visualization, category browser, searchable command table and chord capture.
    /// </summary>
    public class ShortcutsWindow : IWindow
    {
        /// <summary>Window title used by ImGui.</summary>
        public static string WindowName => $"{FontAwesome5.Keyboard} {Loc.T("Shortcuts")}###ShortcutsWindow";

        /// <summary>
        /// The all commands category
        /// </summary>
        private const string AllCommandsCategory = "All Editor Commands";
        /// <summary>
        /// The conflicts category
        /// </summary>
        private const string ConflictsCategory = "Binding Conflicts";

        /// <summary>
        /// The open
        /// </summary>
        private bool _open;
        /// <summary>
        /// The center pending
        /// </summary>
        private bool _centerPending;
        /// <summary>
        /// The empty
        /// </summary>
        private string _searchQuery = string.Empty;
        /// <summary>
        /// The all commands category
        /// </summary>
        private string _selectedCategory = AllCommandsCategory;
        /// <summary>
        /// The empty
        /// </summary>
        private string _statusMessage = string.Empty;
        /// <summary>
        /// The status is error
        /// </summary>
        private bool _statusIsError;
        /// <summary>
        /// The empty
        /// </summary>
        private string _captureId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _exportText = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _importText = string.Empty;
        /// <summary>
        /// The open export popup
        /// </summary>
        private bool _openExportPopup;
        /// <summary>
        /// The open import popup
        /// </summary>
        private bool _openImportPopup;

        /// <summary>Creates the shortcuts window for the active workspace.</summary>
        public ShortcutsWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>Gets the owning workspace.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Gets whether the window is currently open.</summary>
        public bool IsOpen => _open;

        /// <summary>Gets whether a command is currently capturing a new shortcut.</summary>
        public bool IsCapturing => !string.IsNullOrEmpty(_captureId);

        /// <summary>Opens and focuses the shortcuts window.</summary>
        public void Open()
        {
            _open = true;
            _centerPending = true;
        }

        /// <summary>Closes the shortcuts window.</summary>
        public void Close()
        {
            _open = false;
            CancelCapture();
        }

        /// <summary>Initializes this instance.</summary>
        public void Initialize()
        {
        }

        /// <summary>Starts this instance.</summary>
        public void Start()
        {
        }

        /// <summary>Renders the Shortcuts window when open.</summary>
        public void Render()
        {
            RenderModals();
            if (!_open)
            {
                ShortcutManager.IsCapturing = false;
                return;
            }

            if (_centerPending && SpaceWork?.Viewport != null)
            {
                Vector2F workPos = EditorChromeLayout.GetWorkPos(SpaceWork.Viewport);
                Vector2F workSize = EditorChromeLayout.GetWorkSize(SpaceWork.Viewport);
                Vector2F desired = new Vector2F(1080f, 760f);
                Vector2F pos = new Vector2F(
                    workPos.X + MathF.Max(0f, (workSize.X - desired.X) * 0.5f),
                    workPos.Y + MathF.Max(0f, (workSize.Y - desired.Y) * 0.5f));
                ImGui.SetNextWindowPos(pos, ImGuiCond.Always);
                ImGui.SetNextWindowSize(desired, ImGuiCond.Always);
                _centerPending = false;
            }
            else
            {
                ImGui.SetNextWindowSize(new Vector2F(1080f, 760f), ImGuiCond.FirstUseEver);
            }

            bool open = _open;
            if (ImGui.Begin(WindowName, ref open, ImGuiWindowFlags.NoCollapse))
            {
                if (IsCapturing && ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows))
                {
                    HandleCaptureInput();
                }

                RenderHeader();
                RenderKeyboard();
                RenderBottomPanels();
            }

            ImGui.End();
            if (!open)
            {
                Close();
            }
        }

        /// <summary>
        /// Renders the header
        /// </summary>
        private void RenderHeader()
        {
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextSecondary);
            ImGui.TextUnformatted(Loc.T("Shortcuts"));
            ImGui.PopStyleColor();
            ImGui.SameLine(0f, 16f);
            DrawLegendItem(Loc.T("Unassigned Key"), EditorTheme.Surface);
            ImGui.SameLine(0f, 12f);
            DrawLegendItem(Loc.T("Assigned Key"), EditorTheme.Accent);
            ImGui.SameLine(0f, 12f);
            DrawLegendItem(Loc.T("Global Key"), EditorTheme.Warning);
            ImGui.SameLine(0f, 12f);
            DrawLegendItem(Loc.T("Mixed Key"), EditorTheme.Purple);

            ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 4f);
            ImGui.SetNextItemWidth(190f);
            if (ImGui.BeginCombo("##ShortcutsPreset", Loc.T(ShortcutManager.PresetName)))
            {
                if (ImGui.Selectable(Loc.T("Default") + "##ShortcutPresetDefault",
                        ShortcutManager.PresetName == "Default"))
                {
                    ShortcutManager.ResetDefaults();
                    SaveShortcutPreferences();
                    _statusMessage = Loc.T("Shortcuts reset to defaults.");
                    _statusIsError = false;
                }

                if (ImGui.Selectable(Loc.T("Custom") + "##ShortcutPresetCustom",
                        ShortcutManager.PresetName == "Custom"))
                {
                    // Custom keeps the current per-command overrides.
                }

                ImGui.EndCombo();
            }

            ImGui.SameLine(0f, 6f);
            if (ImGui.Button(Loc.T("Import") + "##ShortcutsImport"))
            {
                _importText = ImGui.GetClipboardText() ?? string.Empty;
                _openImportPopup = true;
            }

            ImGui.SameLine(0f, 6f);
            if (ImGui.Button(Loc.T("Export") + "##ShortcutsExport"))
            {
                _exportText = ShortcutManager.ExportAll();
                ImGui.SetClipboardText(_exportText);
                _openExportPopup = true;
            }

            ImGui.SameLine(0f, 6f);
            if (ImGui.Button(Loc.T("Reset defaults") + "##ShortcutsResetAll"))
            {
                ShortcutManager.ResetDefaults();
                SaveShortcutPreferences();
                _statusMessage = Loc.T("Shortcuts reset to defaults.");
                _statusIsError = false;
            }

            if (!string.IsNullOrEmpty(_statusMessage))
            {
                ImGui.SameLine(0f, 12f);
                ImGui.AlignTextToFramePadding();
                ImGui.TextColored(_statusIsError ? EditorTheme.Error : EditorTheme.Success, _statusMessage);
            }

            if (IsCapturing)
            {
                ShortcutDefinition definition = ShortcutManager.Find(_captureId);
                string label = definition != null ? Loc.T(definition.LabelKey) : _captureId;
                ImGui.TextColored(EditorTheme.Warning,
                    Loc.F("Press a shortcut for '{0}'... Press Esc to cancel.", label));
            }
        }

        /// <summary>
        /// Draws the legend item using the specified label
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="color">The color</param>
        private static void DrawLegendItem(string label, Vector4F color)
        {
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            Vector2F cursor = ImGui.GetCursorScreenPos();
            float size = ImGui.GetFrameHeight();
            drawList.AddRectFilled(new Vector2F(cursor.X, cursor.Y + 3f),
                new Vector2F(cursor.X + 14f, cursor.Y + 17f), ImGui.GetColorU32(color), 2f);
            ImGui.Dummy(new Vector2F(18f, size));
            ImGui.SameLine(0f, 2f);
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(EditorTheme.TextSecondary, label);
        }

        /// <summary>
        /// Renders the keyboard
        /// </summary>
        private void RenderKeyboard()
        {
            Dictionary<string, int> keyStates = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < ShortcutManager.Definitions.Count; i++)
            {
                ShortcutDefinition definition = ShortcutManager.Definitions[i];
                string shortcut = ShortcutManager.GetShortcut(definition.Id);
                if (string.IsNullOrWhiteSpace(shortcut) ||
                    !ShortcutBinding.TryParse(shortcut, out ShortcutBinding binding) || !binding.IsValid)
                {
                    continue;
                }

                string key = ShortcutBinding.GetKeyDisplayName(binding.Key);
                int flag = definition.Type == ShortcutType.Global ? 2 : 1;
                keyStates.TryGetValue(key, out int state);
                keyStates[key] = state | flag;
            }

            float width = MathF.Max(520f, ImGui.GetContentRegionAvail().X);
            float keyboardWidth = MathF.Min(width - 150f, 820f);
            float height = 186f;
            Vector2F origin = ImGui.GetCursorScreenPos();
            ImGui.Dummy(new Vector2F(width, height));
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();

            float keyHeight = 22f;
            float gap = 4f;
            float y = origin.Y + 2f;

            DrawKeyRow(drawList, keyStates, origin.X, ref y, keyHeight, gap, keyboardWidth, new[] {"Esc"});
            y = origin.Y + 2f;
            DrawKeyRow(drawList, keyStates, origin.X + 44f, ref y, keyHeight, gap, keyboardWidth - 44f,
                new[] {"F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12"});

            y = origin.Y + 29f;
            DrawKeyRow(drawList, keyStates, origin.X, ref y, keyHeight, gap, keyboardWidth,
                new[] {"`", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=", "Backspace"});
            y += 3f;
            DrawKeyRow(drawList, keyStates, origin.X, ref y, keyHeight, gap, keyboardWidth,
                new[] {"Tab", "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "[", "]", "\\"});
            y += 3f;
            DrawKeyRow(drawList, keyStates, origin.X, ref y, keyHeight, gap, keyboardWidth,
                new[] {"Caps", "A", "S", "D", "F", "G", "H", "J", "K", "L", ";", "'", "Enter"});
            y += 3f;
            DrawKeyRow(drawList, keyStates, origin.X, ref y, keyHeight, gap, keyboardWidth,
                new[] {"Shift", "Z", "X", "C", "V", "B", "N", "M", ",", ".", "/", "Shift"});
            y += 3f;
            DrawKeyRow(drawList, keyStates, origin.X, ref y, keyHeight, gap, keyboardWidth,
                new[] {"Ctrl", "Alt", "Cmd", "Space", "Cmd", "Alt", "Left", "Down", "Right"});

            // Simple mouse silhouette matching the Unity legend.
            float mouseX = origin.X + keyboardWidth + 18f;
            Vector2F mouseMin = new Vector2F(mouseX, origin.Y + 22f);
            Vector2F mouseMax = new Vector2F(mouseX + 108f, mouseMin.Y + 128f);
            drawList.AddRectFilled(mouseMin, mouseMax, ImGui.GetColorU32(EditorTheme.Surface), 26f);
            drawList.AddRect(mouseMin, mouseMax, ImGui.GetColorU32(EditorTheme.BorderStrong), 26f, ImDrawFlags.None, 1.5f);
            DrawMouseKey(drawList, "M0", new Vector2F(mouseMin.X + 7f, mouseMin.Y + 7f),
                new Vector2F(mouseMin.X + 52f, mouseMin.Y + 62f));
            DrawMouseKey(drawList, "M1", new Vector2F(mouseMin.X + 56f, mouseMin.Y + 7f),
                new Vector2F(mouseMin.X + 101f, mouseMin.Y + 62f));
            DrawMouseKey(drawList, "M2", new Vector2F(mouseMin.X + 43f, mouseMin.Y + 18f),
                new Vector2F(mouseMin.X + 65f, mouseMin.Y + 42f));
            DrawMouseKey(drawList, "M4", new Vector2F(mouseMin.X + 10f, mouseMin.Y + 78f),
                new Vector2F(mouseMin.X + 34f, mouseMin.Y + 100f));
            DrawMouseKey(drawList, "M3", new Vector2F(mouseMin.X + 10f, mouseMin.Y + 104f),
                new Vector2F(mouseMin.X + 34f, mouseMin.Y + 124f));
        }

        /// <summary>
        /// Draws the key row using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="states">The states</param>
        /// <param name="startX">The start</param>
        /// <param name="y">The </param>
        /// <param name="keyHeight">The key height</param>
        /// <param name="gap">The gap</param>
        /// <param name="totalWidth">The total width</param>
        /// <param name="labels">The labels</param>
        private static void DrawKeyRow(ImDrawListPtr drawList, Dictionary<string, int> states, float startX,
            ref float y, float keyHeight, float gap, float totalWidth, string[] labels)
        {
            float unit = MathF.Max(14f, (totalWidth - (gap * (labels.Length - 1))) / MathF.Max(1, labels.Length));
            float x = startX;
            for (int i = 0; i < labels.Length; i++)
            {
                string label = labels[i];
                float width = unit;
                if (label == "Space") width = unit * 3.4f;
                else if (label == "Tab" || label == "Caps" || label == "Shift" || label == "Enter") width = unit * 1.7f;
                else if (label == "Backspace" || label == "Ctrl" || label == "Alt" || label == "Cmd") width = unit * 1.35f;
                else if (label == "Esc") width = unit * 1.2f;

                Vector2F min = new Vector2F(x, y);
                Vector2F max = new Vector2F(x + width, y + keyHeight);
                states.TryGetValue(label, out int state);
                Vector4F color = state == 3
                    ? EditorTheme.Purple
                    : state == 2
                        ? EditorTheme.Warning
                        : state == 1
                            ? EditorTheme.Accent
                            : EditorTheme.Surface;
                bool modifierOnly = label == "Tab" || label == "Caps" || label == "Shift" || label == "Enter" ||
                                    label == "Ctrl" || label == "Alt" || label == "Cmd" || label == "Esc" ||
                                    label == "Backspace";
                if (modifierOnly)
                {
                    color = EditorTheme.Surface;
                }

                drawList.AddRectFilled(min, max, ImGui.GetColorU32(color), 4f);
                drawList.AddRect(min, max, ImGui.GetColorU32(EditorTheme.Border), 4f, ImDrawFlags.None, 1f);
                float fontSize = MathF.Max(10f, ImGui.GetFontSize() - 2f);
                string display = label.Length > 4 && label != "Space" ? label.Substring(0, 4) : label;
                Vector2F textSize = EditorUi.MeasureText(display);
                drawList.AddText(new Vector2F(min.X + MathF.Max(2f, (width - textSize.X) * 0.5f),
                    min.Y + ((keyHeight - textSize.Y) * 0.5f)), ImGui.GetColorU32(EditorTheme.TextPrimary), display);
                x += width + gap;
            }
        }

        /// <summary>
        /// Draws the mouse key using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="label">The label</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        private static void DrawMouseKey(ImDrawListPtr drawList, string label, Vector2F min, Vector2F max)
        {
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.Accent), 7f);
            EditorUi.DrawTextCentered(drawList, label, min, max, ImGui.GetColorU32(EditorTheme.TextPrimary));
        }

        /// <summary>
        /// Renders the bottom panels
        /// </summary>
        private void RenderBottomPanels()
        {
            float remaining = MathF.Max(190f, ImGui.GetContentRegionAvail().Y - 4f);
            ImGui.BeginChild("##ShortcutsCategories", new Vector2F(204f, remaining), true);
            ImGui.TextDisabled(Loc.T("Category"));
            ImGui.Separator();
            RenderCategoryItem(AllCommandsCategory);
            RenderCategoryItem(ConflictsCategory);
            List<string> categories = ShortcutManager.GetCategories();
            for (int i = 0; i < categories.Count; i++)
            {
                RenderCategoryItem(categories[i]);
            }

            ImGui.EndChild();

            ImGui.SameLine(0f, 8f);
            ImGui.BeginChild("##ShortcutsCommands", new Vector2F(0f, remaining), true);
            float searchWidth = MathF.Min(250f, MathF.Max(120f, ImGui.GetContentRegionAvail().X * 0.34f));
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, ImGui.GetContentRegionAvail().X - searchWidth));
            ImGui.SetNextItemWidth(searchWidth);
            ImGui.InputTextWithHint("##ShortcutsSearch", Loc.T("Search") + "...", ref _searchQuery, 128);
            RenderCommandsTable(MathF.Max(80f, remaining - 38f));
            ImGui.EndChild();
        }

        /// <summary>
        /// Renders the category item using the specified category
        /// </summary>
        /// <param name="category">The category</param>
        private void RenderCategoryItem(string category)
        {
            string key = category == AllCommandsCategory ? "All Editor Commands" :
                category == ConflictsCategory ? "Binding Conflicts" : category;
            bool selected = string.Equals(_selectedCategory, category, StringComparison.Ordinal);
            float width = MathF.Max(80f, ImGui.GetContentRegionAvail().X);
            if (ImGui.Selectable(Loc.T(key) + "##ShortcutCategory" + category, selected,
                    ImGuiSelectableFlags.None, new Vector2F(width, 24f)))
            {
                _selectedCategory = category;
            }
        }

        /// <summary>
        /// Renders the commands table using the specified height
        /// </summary>
        /// <param name="height">The height</param>
        private void RenderCommandsTable(float height)
        {
            string query = (_searchQuery ?? string.Empty).Trim();
            List<ShortcutDefinition> rows = new List<ShortcutDefinition>();
            for (int i = 0; i < ShortcutManager.Definitions.Count; i++)
            {
                ShortcutDefinition definition = ShortcutManager.Definitions[i];
                bool categoryMatch;
                if (string.Equals(_selectedCategory, AllCommandsCategory, StringComparison.Ordinal))
                {
                    categoryMatch = true;
                }
                else if (string.Equals(_selectedCategory, ConflictsCategory, StringComparison.Ordinal))
                {
                    categoryMatch = !string.IsNullOrEmpty(ShortcutManager.FindConflict(definition.Id));
                }
                else
                {
                    categoryMatch = string.Equals(definition.Category, _selectedCategory, StringComparison.Ordinal);
                }

                if (!categoryMatch)
                {
                    continue;
                }

                if (query.Length > 0)
                {
                    string haystack = Loc.T(definition.LabelKey) + " " + definition.Category + " " +
                                      definition.Context + " " + ShortcutManager.GetShortcut(definition.Id);
                    if (haystack.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }
                }

                rows.Add(definition);
            }

            ImGuiTableFlags flags = ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY |
                                    ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.Resizable;
            if (!ImGui.BeginTable("##ShortcutsTable", 4, flags, new Vector2F(0f, height)))
            {
                return;
            }

            ImGui.TableSetupColumn(Loc.T("Command"), ImGuiTableColumnFlags.WidthStretch, 0.38f);
            ImGui.TableSetupColumn(Loc.T("Context"), ImGuiTableColumnFlags.WidthStretch, 0.24f);
            ImGui.TableSetupColumn(Loc.T("Type"), ImGuiTableColumnFlags.WidthStretch, 0.13f);
            ImGui.TableSetupColumn(Loc.T("Shortcut"), ImGuiTableColumnFlags.WidthStretch, 0.25f);
            ImGui.TableSetupScrollFreeze(0, 1);
            ImGui.TableHeadersRow();

            for (int i = 0; i < rows.Count; i++)
            {
                ShortcutDefinition definition = rows[i];
                ImGui.TableNextRow();
                ImGui.PushId(definition.Id);

                ImGui.TableSetColumnIndex(0);
                ImGui.AlignTextToFramePadding();
                ImGui.Selectable(Loc.T(definition.LabelKey) + "##ShortcutCommand", _captureId == definition.Id);
                if (ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                {
                    BeginCapture(definition.Id);
                }

                if (ImGui.BeginPopupContextItem("##ShortcutContext", ImGuiPopupFlags.MouseButtonRight))
                {
                    if (ImGui.Selectable(Loc.T("Edit Shortcut") + "##ShortcutEdit"))
                    {
                        BeginCapture(definition.Id);
                    }

                    if (ShortcutManager.HasOverride(definition.Id) &&
                        ImGui.Selectable(Loc.T("Reset to Default") + "##ShortcutResetDefault"))
                    {
                        ShortcutManager.ResetShortcut(definition.Id);
                        SaveShortcutPreferences();
                    }

                    if (ImGui.Selectable(Loc.T("Clear Shortcut") + "##ShortcutClear"))
                    {
                        ShortcutManager.SetShortcut(definition.Id, string.Empty, out _, out _);
                        SaveShortcutPreferences();
                    }

                    ImGui.EndPopup();
                }

                ImGui.TableSetColumnIndex(1);
                ImGui.TextDisabled(Loc.T(definition.Context));
                ImGui.TableSetColumnIndex(2);
                string typeKey = definition.Type == ShortcutType.Global ? "Global" :
                    definition.Type == ShortcutType.Clutch ? "Clutch" : "Action";
                ImGui.TextDisabled(Loc.T(typeKey));
                ImGui.TableSetColumnIndex(3);
                string shortcut = ShortcutManager.GetShortcut(definition.Id);
                string displayShortcut = string.IsNullOrEmpty(shortcut) ? Loc.T("None") : shortcut;
                string conflict = ShortcutManager.FindConflict(definition.Id);
                Vector4F shortcutColor = !string.IsNullOrEmpty(conflict)
                    ? EditorTheme.Error
                    : string.IsNullOrEmpty(shortcut)
                        ? EditorTheme.TextMuted
                        : EditorTheme.TextPrimary;
                ImGui.PushStyleColor(ImGuiCol.Text, shortcutColor);
                if (ImGui.Selectable(displayShortcut + "##ShortcutValue"))
                {
                    BeginCapture(definition.Id);
                }

                ImGui.PopStyleColor();
                if (!string.IsNullOrEmpty(conflict))
                {
                    if (ImGui.IsItemHovered())
                    {
                        ShortcutDefinition other = ShortcutManager.Find(conflict);
                        ImGui.SetTooltip(Loc.F("Conflict with {0}", other != null ? Loc.T(other.LabelKey) : conflict));
                    }
                }

                ImGui.PopId();
            }

            ImGui.EndTable();
        }

        /// <summary>
        /// Begins the capture using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        private void BeginCapture(string id)
        {
            _captureId = id;
            ShortcutManager.IsCapturing = true;
            _statusMessage = string.Empty;
            _statusIsError = false;
        }

        /// <summary>
        /// Cancels the capture
        /// </summary>
        private void CancelCapture()
        {
            _captureId = string.Empty;
            ShortcutManager.IsCapturing = false;
        }

        /// <summary>
        /// Handles the capture input
        /// </summary>
        private void HandleCaptureInput()
        {
            if (ImGui.IsKeyPressed(ImGuiKey.Escape, false))
            {
                CancelCapture();
                return;
            }

            ImGuiIoPtr io = ImGui.GetIo();
            if (!ShortcutManager.TryCapture(io, out string shortcut))
            {
                return;
            }

            if (ShortcutManager.SetShortcut(_captureId, shortcut, out string conflictId, out string error))
            {
                _captureId = string.Empty;
                ShortcutManager.IsCapturing = false;
                _statusMessage = Loc.F("Shortcut set to {0}.", shortcut);
                _statusIsError = false;
                SaveShortcutPreferences();
            }
            else
            {
                _statusMessage = string.IsNullOrEmpty(conflictId)
                    ? error
                    : Loc.F("Binding conflict: {0}", conflictId);
                _statusIsError = true;
            }
        }

        /// <summary>
        /// Renders the modals
        /// </summary>
        private void RenderModals()
        {
            if (_openExportPopup)
            {
                _openExportPopup = false;
                ImGui.OpenPopup("Export Shortcuts");
            }

            if (_openImportPopup)
            {
                _openImportPopup = false;
                ImGui.OpenPopup("Import Shortcuts");
            }

            if (ImGui.BeginPopupModal("Export Shortcuts"))
            {
                ImGui.TextWrapped(Loc.T("Shortcut preset copied to the clipboard. You can edit or share this JSON."));
                ImGui.InputTextMultiline("##ShortcutsExportJson", ref _exportText, 8192,
                    new Vector2F(720f, 280f), ImGuiInputTextFlags.ReadOnly);
                if (ImGui.Button(Loc.T("Copy") + "##ShortcutsExportCopy"))
                {
                    ImGui.SetClipboardText(_exportText);
                }

                ImGui.SameLine();
                if (ImGui.Button(Loc.T("Close") + "##ShortcutsExportClose"))
                {
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
            }

            if (ImGui.BeginPopupModal("Import Shortcuts"))
            {
                ImGui.TextWrapped(Loc.T("Paste a shortcut preset JSON exported from Alis."));
                ImGui.InputTextMultiline("##ShortcutsImportJson", ref _importText, 8192,
                    new Vector2F(720f, 280f));
                if (ImGui.Button(Loc.T("Import") + "##ShortcutsImportConfirm"))
                {
                    if (ShortcutManager.ImportAll(_importText, out string error))
                    {
                        SaveShortcutPreferences();
                        _statusMessage = Loc.T("Shortcuts imported.");
                        _statusIsError = false;
                        ImGui.CloseCurrentPopup();
                    }
                    else
                    {
                        _statusMessage = error;
                        _statusIsError = true;
                    }
                }

                ImGui.SameLine();
                if (ImGui.Button(Loc.T("Cancel") + "##ShortcutsImportCancel"))
                {
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
            }
        }

        /// <summary>
        /// Saves the shortcut preferences
        /// </summary>
        private static void SaveShortcutPreferences()
        {
            try
            {
                ScenePreferencesStore store = new ScenePreferencesStore();
                ScenePreferences preferences = store.LoadOrDefault(out _);
                preferences.ShortcutOverridesJson = ShortcutManager.SerializeOverrides();
                store.Save(preferences, out _);
            }
            catch
            {
                // Persistence failure should not break the shortcut editor.
            }
        }
    }
}
