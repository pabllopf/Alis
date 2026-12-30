using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Complete editable snapshot of an ImGui style: all 55 colors and every style variable.
    ///     Profiles are serialized to deterministic JSON so they can be persisted as overrides and
    ///     saved as portable named styles in the user style library.
    /// </summary>
    public sealed class EditorStyleProfile
    {
        /// <summary>Number of ImGui colors supported by the style struct.</summary>
        public const int ColorCount = 55;

        /// <summary>Gets or sets the profile schema version.</summary>
        public int SchemaVersion { get; set; } = 1;

        /// <summary>Gets or sets the profile display name.</summary>
        public string Name { get; set; } = "Custom";

        /// <summary>Gets or sets the base preset name this profile was derived from.</summary>
        public string BasePreset { get; set; } = "Dark";

        /// <summary>Gets or sets all ImGui colors indexed by <see cref="ImGuiCol" />.</summary>
        public Vector4F[] Colors { get; set; } = new Vector4F[ColorCount];

        /// <summary>Gets or sets the global style opacity.</summary>
        public float Alpha { get; set; } = 1f;

        /// <summary>Gets or sets the disabled controls opacity.</summary>
        public float DisabledAlpha { get; set; } = 0.5f;

        /// <summary>Gets or sets the window padding.</summary>
        public Vector2F WindowPadding { get; set; } = new Vector2F(8f, 6f);

        /// <summary>Gets or sets the window corner rounding.</summary>
        public float WindowRounding { get; set; }

        /// <summary>Gets or sets the window border size.</summary>
        public float WindowBorderSize { get; set; } = 1f;

        /// <summary>Gets or sets the minimum window size.</summary>
        public Vector2F WindowMinSize { get; set; } = new Vector2F(32f, 32f);

        /// <summary>Gets or sets the window title alignment.</summary>
        public Vector2F WindowTitleAlign { get; set; } = new Vector2F(0f, 0.5f);

        /// <summary>Gets or sets the collapse/menu button side on window titles.</summary>
        public ImGuiDir WindowMenuButtonPosition { get; set; } = ImGuiDir.None;

        /// <summary>Gets or sets the child window corner rounding.</summary>
        public float ChildRounding { get; set; } = 4f;

        /// <summary>Gets or sets the child window border size.</summary>
        public float ChildBorderSize { get; set; } = 1f;

        /// <summary>Gets or sets the popup corner rounding.</summary>
        public float PopupRounding { get; set; } = 6f;

        /// <summary>Gets or sets the popup border size.</summary>
        public float PopupBorderSize { get; set; } = 1f;

        /// <summary>Gets or sets the frame padding.</summary>
        public Vector2F FramePadding { get; set; } = new Vector2F(8f, 6f);

        /// <summary>Gets or sets the frame corner rounding.</summary>
        public float FrameRounding { get; set; } = 4f;

        /// <summary>Gets or sets the frame border size.</summary>
        public float FrameBorderSize { get; set; } = 1f;

        /// <summary>Gets or sets the item spacing.</summary>
        public Vector2F ItemSpacing { get; set; } = new Vector2F(8f, 5f);

        /// <summary>Gets or sets the inner item spacing.</summary>
        public Vector2F ItemInnerSpacing { get; set; } = new Vector2F(6f, 4f);

        /// <summary>Gets or sets the table cell padding.</summary>
        public Vector2F CellPadding { get; set; } = new Vector2F(8f, 6f);

        /// <summary>Gets or sets extra touch padding for touch/controller input.</summary>
        public Vector2F TouchExtraPadding { get; set; } = new Vector2F(0f, 0f);

        /// <summary>Gets or sets the tree/indent spacing.</summary>
        public float IndentSpacing { get; set; } = 18f;

        /// <summary>Gets or sets the minimum spacing between columns.</summary>
        public float ColumnsMinSpacing { get; set; } = 6f;

        /// <summary>Gets or sets the vertical scrollbar width.</summary>
        public float ScrollbarSize { get; set; } = 12f;

        /// <summary>Gets or sets the scrollbar corner rounding.</summary>
        public float ScrollbarRounding { get; set; } = 4f;

        /// <summary>Gets or sets the minimum grab size.</summary>
        public float GrabMinSize { get; set; } = 12f;

        /// <summary>Gets or sets the grab corner rounding.</summary>
        public float GrabRounding { get; set; } = 4f;

        /// <summary>Gets or sets the logarithmic slider deadzone.</summary>
        public float LogSliderDeadzone { get; set; } = 4f;

        /// <summary>Gets or sets the tab corner rounding.</summary>
        public float TabRounding { get; set; } = 4f;

        /// <summary>Gets or sets the tab border size.</summary>
        public float TabBorderSize { get; set; }

        /// <summary>Gets or sets the minimum tab width showing a close button.</summary>
        public float TabMinWidthForCloseButton { get; set; }

        /// <summary>Gets or sets the color button position in color pickers.</summary>
        public ImGuiDir ColorButtonPosition { get; set; } = ImGuiDir.Left;

        /// <summary>Gets or sets button text alignment.</summary>
        public Vector2F ButtonTextAlign { get; set; } = new Vector2F(0.5f, 0.5f);

        /// <summary>Gets or sets selectable text alignment.</summary>
        public Vector2F SelectableTextAlign { get; set; } = new Vector2F(0f, 0.5f);

        /// <summary>Gets or sets padding applied to floating windows kept inside the display.</summary>
        public Vector2F DisplayWindowPadding { get; set; } = new Vector2F(8f, 8f);

        /// <summary>Gets or sets padding for display safe areas.</summary>
        public Vector2F DisplaySafeAreaPadding { get; set; } = new Vector2F(3f, 3f);

        /// <summary>Gets or sets the mouse cursor rendering scale.</summary>
        public float MouseCursorScale { get; set; } = 1f;

        /// <summary>Gets or sets whether line anti-aliasing is enabled (0 or 1).</summary>
        public byte AntiAliasedLines { get; set; } = 1;

        /// <summary>Gets or sets whether textured line anti-aliasing is enabled (0 or 1).</summary>
        public byte AntiAliasedLinesUseTex { get; set; } = 1;

        /// <summary>Gets or sets whether fill anti-aliasing is enabled (0 or 1).</summary>
        public byte AntiAliasedFill { get; set; } = 1;

        /// <summary>Gets or sets the curve tessellation tolerance.</summary>
        public float CurveTessellationTol { get; set; } = 1.25f;

        /// <summary>Gets or sets the circle tessellation maximum error.</summary>
        public float CircleTessellationMaxError { get; set; } = 0.2f;

        /// <summary>Creates a profile snapshot from a live ImGui style.</summary>
        public static EditorStyleProfile FromStyle(string name, ImGuiStyle style)
        {
            EditorStyleProfile profile = new EditorStyleProfile
            {
                Name = string.IsNullOrWhiteSpace(name) ? "Custom" : name.Trim(),
                Alpha = style.Alpha,
                DisabledAlpha = style.DisabledAlpha,
                WindowPadding = style.WindowPadding,
                WindowRounding = style.WindowRounding,
                WindowBorderSize = style.WindowBorderSize,
                WindowMinSize = style.WindowMinSize,
                WindowTitleAlign = style.WindowTitleAlign,
                WindowMenuButtonPosition = style.WindowMenuButtonPosition,
                ChildRounding = style.ChildRounding,
                ChildBorderSize = style.ChildBorderSize,
                PopupRounding = style.PopupRounding,
                PopupBorderSize = style.PopupBorderSize,
                FramePadding = style.FramePadding,
                FrameRounding = style.FrameRounding,
                FrameBorderSize = style.FrameBorderSize,
                ItemSpacing = style.ItemSpacing,
                ItemInnerSpacing = style.ItemInnerSpacing,
                CellPadding = style.CellPadding,
                TouchExtraPadding = style.TouchExtraPadding,
                IndentSpacing = style.IndentSpacing,
                ColumnsMinSpacing = style.ColumnsMinSpacing,
                ScrollbarSize = style.ScrollbarSize,
                ScrollbarRounding = style.ScrollbarRounding,
                GrabMinSize = style.GrabMinSize,
                GrabRounding = style.GrabRounding,
                LogSliderDeadzone = style.LogSliderDeadzone,
                TabRounding = style.TabRounding,
                TabBorderSize = style.TabBorderSize,
                TabMinWidthForCloseButton = style.TabMinWidthForCloseButton,
                ColorButtonPosition = style.ColorButtonPosition,
                ButtonTextAlign = style.ButtonTextAlign,
                SelectableTextAlign = style.SelectableTextAlign,
                DisplayWindowPadding = style.DisplayWindowPadding,
                DisplaySafeAreaPadding = style.DisplaySafeAreaPadding,
                MouseCursorScale = style.MouseCursorScale,
                AntiAliasedLines = style.AntiAliasedLines,
                AntiAliasedLinesUseTex = style.AntiAliasedLinesUseTex,
                AntiAliasedFill = style.AntiAliasedFill,
                CurveTessellationTol = style.CurveTessellationTol,
                CircleTessellationMaxError = style.CircleTessellationMaxError
            };
            for (int i = 0; i < ColorCount; i++)
            {
                profile.Colors[i] = style[i];
            }

            profile.Normalize();
            return profile;
        }

        /// <summary>Applies every color and style variable in this profile to an ImGui style.</summary>
        public void ApplyTo(ref ImGuiStyle style)
        {
            EditorStyleProfile normalized = Clone();
            normalized.Normalize();
            style.Alpha = normalized.Alpha;
            style.DisabledAlpha = normalized.DisabledAlpha;
            style.WindowPadding = normalized.WindowPadding;
            style.WindowRounding = normalized.WindowRounding;
            style.WindowBorderSize = normalized.WindowBorderSize;
            style.WindowMinSize = normalized.WindowMinSize;
            style.WindowTitleAlign = normalized.WindowTitleAlign;
            style.WindowMenuButtonPosition = normalized.WindowMenuButtonPosition;
            style.ChildRounding = normalized.ChildRounding;
            style.ChildBorderSize = normalized.ChildBorderSize;
            style.PopupRounding = normalized.PopupRounding;
            style.PopupBorderSize = normalized.PopupBorderSize;
            style.FramePadding = normalized.FramePadding;
            style.FrameRounding = normalized.FrameRounding;
            style.FrameBorderSize = normalized.FrameBorderSize;
            style.ItemSpacing = normalized.ItemSpacing;
            style.ItemInnerSpacing = normalized.ItemInnerSpacing;
            style.CellPadding = normalized.CellPadding;
            style.TouchExtraPadding = normalized.TouchExtraPadding;
            style.IndentSpacing = normalized.IndentSpacing;
            style.ColumnsMinSpacing = normalized.ColumnsMinSpacing;
            style.ScrollbarSize = normalized.ScrollbarSize;
            style.ScrollbarRounding = normalized.ScrollbarRounding;
            style.GrabMinSize = normalized.GrabMinSize;
            style.GrabRounding = normalized.GrabRounding;
            style.LogSliderDeadzone = normalized.LogSliderDeadzone;
            style.TabRounding = normalized.TabRounding;
            style.TabBorderSize = normalized.TabBorderSize;
            style.TabMinWidthForCloseButton = normalized.TabMinWidthForCloseButton;
            style.ColorButtonPosition = normalized.ColorButtonPosition;
            style.ButtonTextAlign = normalized.ButtonTextAlign;
            style.SelectableTextAlign = normalized.SelectableTextAlign;
            style.DisplayWindowPadding = normalized.DisplayWindowPadding;
            style.DisplaySafeAreaPadding = normalized.DisplaySafeAreaPadding;
            style.MouseCursorScale = normalized.MouseCursorScale;
            style.AntiAliasedLines = normalized.AntiAliasedLines;
            style.AntiAliasedLinesUseTex = normalized.AntiAliasedLinesUseTex;
            style.AntiAliasedFill = normalized.AntiAliasedFill;
            style.CurveTessellationTol = normalized.CurveTessellationTol;
            style.CircleTessellationMaxError = normalized.CircleTessellationMaxError;
            for (int i = 0; i < ColorCount; i++)
            {
                style[i] = normalized.Colors[i];
            }
        }

        /// <summary>Returns a deep copy of this profile.</summary>
        public EditorStyleProfile Clone()
        {
            EditorStyleProfile copy = new EditorStyleProfile
            {
                SchemaVersion = SchemaVersion,
                Name = Name,
                BasePreset = BasePreset,
                Colors = new Vector4F[ColorCount],
                Alpha = Alpha,
                DisabledAlpha = DisabledAlpha,
                WindowPadding = WindowPadding,
                WindowRounding = WindowRounding,
                WindowBorderSize = WindowBorderSize,
                WindowMinSize = WindowMinSize,
                WindowTitleAlign = WindowTitleAlign,
                WindowMenuButtonPosition = WindowMenuButtonPosition,
                ChildRounding = ChildRounding,
                ChildBorderSize = ChildBorderSize,
                PopupRounding = PopupRounding,
                PopupBorderSize = PopupBorderSize,
                FramePadding = FramePadding,
                FrameRounding = FrameRounding,
                FrameBorderSize = FrameBorderSize,
                ItemSpacing = ItemSpacing,
                ItemInnerSpacing = ItemInnerSpacing,
                CellPadding = CellPadding,
                TouchExtraPadding = TouchExtraPadding,
                IndentSpacing = IndentSpacing,
                ColumnsMinSpacing = ColumnsMinSpacing,
                ScrollbarSize = ScrollbarSize,
                ScrollbarRounding = ScrollbarRounding,
                GrabMinSize = GrabMinSize,
                GrabRounding = GrabRounding,
                LogSliderDeadzone = LogSliderDeadzone,
                TabRounding = TabRounding,
                TabBorderSize = TabBorderSize,
                TabMinWidthForCloseButton = TabMinWidthForCloseButton,
                ColorButtonPosition = ColorButtonPosition,
                ButtonTextAlign = ButtonTextAlign,
                SelectableTextAlign = SelectableTextAlign,
                DisplayWindowPadding = DisplayWindowPadding,
                DisplaySafeAreaPadding = DisplaySafeAreaPadding,
                MouseCursorScale = MouseCursorScale,
                AntiAliasedLines = AntiAliasedLines,
                AntiAliasedLinesUseTex = AntiAliasedLinesUseTex,
                AntiAliasedFill = AntiAliasedFill,
                CurveTessellationTol = CurveTessellationTol,
                CircleTessellationMaxError = CircleTessellationMaxError
            };
            for (int i = 0; i < ColorCount; i++)
            {
                copy.Colors[i] = Colors != null && i < Colors.Length ? Colors[i] : default;
            }

            return copy;
        }

        /// <summary>Clamps and repairs all values so the profile is safe to serialize and apply.</summary>
        public EditorStyleProfile Normalize()
        {
            if (Colors == null || Colors.Length != ColorCount)
            {
                Vector4F[] repaired = new Vector4F[ColorCount];
                if (Colors != null)
                {
                    Array.Copy(Colors, repaired, Math.Min(Colors.Length, ColorCount));
                }

                Colors = repaired;
            }

            for (int i = 0; i < ColorCount; i++)
            {
                Colors[i] = ClampColor(Colors[i]);
            }

            Name = string.IsNullOrWhiteSpace(Name) ? "Custom" : Name.Trim();
            if (Name.Length > 64)
            {
                Name = Name.Substring(0, 64);
            }

            BasePreset = string.IsNullOrWhiteSpace(BasePreset) ? "Custom" : BasePreset.Trim();
            SchemaVersion = 1;
            Alpha = ClampFloat(Alpha, 0f, 1f, 1f);
            DisabledAlpha = ClampFloat(DisabledAlpha, 0f, 1f, 0.5f);
            WindowPadding = ClampVector(WindowPadding, 0f, 256f, new Vector2F(8f, 6f));
            WindowRounding = ClampFloat(WindowRounding, 0f, 64f, 0f);
            WindowBorderSize = ClampFloat(WindowBorderSize, 0f, 32f, 1f);
            WindowMinSize = ClampVector(WindowMinSize, 0f, 4096f, new Vector2F(32f, 32f));
            WindowTitleAlign = ClampVector(WindowTitleAlign, 0f, 1f, new Vector2F(0f, 0.5f));
            WindowMenuButtonPosition = CanonicalDirection(WindowMenuButtonPosition, ImGuiDir.None, true);
            ChildRounding = ClampFloat(ChildRounding, 0f, 64f, 4f);
            ChildBorderSize = ClampFloat(ChildBorderSize, 0f, 32f, 1f);
            PopupRounding = ClampFloat(PopupRounding, 0f, 64f, 6f);
            PopupBorderSize = ClampFloat(PopupBorderSize, 0f, 32f, 1f);
            FramePadding = ClampVector(FramePadding, 0f, 256f, new Vector2F(8f, 6f));
            FrameRounding = ClampFloat(FrameRounding, 0f, 64f, 4f);
            FrameBorderSize = ClampFloat(FrameBorderSize, 0f, 32f, 1f);
            ItemSpacing = ClampVector(ItemSpacing, 0f, 256f, new Vector2F(8f, 5f));
            ItemInnerSpacing = ClampVector(ItemInnerSpacing, 0f, 256f, new Vector2F(6f, 4f));
            CellPadding = ClampVector(CellPadding, 0f, 256f, new Vector2F(8f, 6f));
            TouchExtraPadding = ClampVector(TouchExtraPadding, 0f, 256f, new Vector2F(0f, 0f));
            IndentSpacing = ClampFloat(IndentSpacing, 0f, 256f, 18f);
            ColumnsMinSpacing = ClampFloat(ColumnsMinSpacing, 0f, 256f, 6f);
            ScrollbarSize = ClampFloat(ScrollbarSize, 1f, 128f, 12f);
            ScrollbarRounding = ClampFloat(ScrollbarRounding, 0f, 64f, 4f);
            GrabMinSize = ClampFloat(GrabMinSize, 1f, 256f, 12f);
            GrabRounding = ClampFloat(GrabRounding, 0f, 64f, 4f);
            LogSliderDeadzone = ClampFloat(LogSliderDeadzone, 0f, 128f, 4f);
            TabRounding = ClampFloat(TabRounding, 0f, 64f, 4f);
            TabBorderSize = ClampFloat(TabBorderSize, 0f, 32f, 0f);
            TabMinWidthForCloseButton = ClampFloat(TabMinWidthForCloseButton, 0f, 512f, 0f);
            ColorButtonPosition = CanonicalDirection(ColorButtonPosition, ImGuiDir.Left, false);
            ButtonTextAlign = ClampVector(ButtonTextAlign, 0f, 1f, new Vector2F(0.5f, 0.5f));
            SelectableTextAlign = ClampVector(SelectableTextAlign, 0f, 1f, new Vector2F(0f, 0.5f));
            DisplayWindowPadding = ClampVector(DisplayWindowPadding, 0f, 256f, new Vector2F(8f, 8f));
            DisplaySafeAreaPadding = ClampVector(DisplaySafeAreaPadding, 0f, 256f, new Vector2F(3f, 3f));
            MouseCursorScale = ClampFloat(MouseCursorScale, 0.1f, 8f, 1f);
            AntiAliasedLines = AntiAliasedLines == 0 ? (byte) 0 : (byte) 1;
            AntiAliasedLinesUseTex = AntiAliasedLinesUseTex == 0 ? (byte) 0 : (byte) 1;
            AntiAliasedFill = AntiAliasedFill == 0 ? (byte) 0 : (byte) 1;
            CurveTessellationTol = ClampFloat(CurveTessellationTol, 0.01f, 10f, 1.25f);
            CircleTessellationMaxError = ClampFloat(CircleTessellationMaxError, 0.001f, 2f, 0.2f);
            return this;
        }

        /// <summary>Gets the canonical enum name for an ImGui color index.</summary>
        public static string GetColorName(int index)
        {
            if (index < 0 || index >= ColorCount)
            {
                return "Unknown";
            }

            return ((ImGuiCol) index).ToString();
        }

        /// <summary>Serializes this profile to deterministic readable JSON.</summary>
        public string ToJson()
        {
            EditorStyleProfile normalized = Clone().Normalize();
            using MemoryStream stream = new MemoryStream();
            using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                normalized.WriteJson(writer);
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        /// <summary>Writes the profile JSON object to an existing JSON writer.</summary>
        public void WriteJson(Utf8JsonWriter writer)
        {
            writer.WriteStartObject();
            writer.WriteNumber("schemaVersion", SchemaVersion);
            writer.WriteString("name", Name ?? "Custom");
            writer.WriteString("basePreset", BasePreset ?? "Custom");
            writer.WriteStartObject("colors");
            for (int i = 0; i < ColorCount; i++)
            {
                writer.WriteString(GetColorName(i), ColorToHex(Colors[i]));
            }

            writer.WriteEndObject();
            writer.WriteStartObject("style");
            WriteFloat(writer, "Alpha", Alpha);
            WriteFloat(writer, "DisabledAlpha", DisabledAlpha);
            WriteVector(writer, "WindowPadding", WindowPadding);
            WriteFloat(writer, "WindowRounding", WindowRounding);
            WriteFloat(writer, "WindowBorderSize", WindowBorderSize);
            WriteVector(writer, "WindowMinSize", WindowMinSize);
            WriteVector(writer, "WindowTitleAlign", WindowTitleAlign);
            writer.WriteString("WindowMenuButtonPosition", WindowMenuButtonPosition.ToString());
            WriteFloat(writer, "ChildRounding", ChildRounding);
            WriteFloat(writer, "ChildBorderSize", ChildBorderSize);
            WriteFloat(writer, "PopupRounding", PopupRounding);
            WriteFloat(writer, "PopupBorderSize", PopupBorderSize);
            WriteVector(writer, "FramePadding", FramePadding);
            WriteFloat(writer, "FrameRounding", FrameRounding);
            WriteFloat(writer, "FrameBorderSize", FrameBorderSize);
            WriteVector(writer, "ItemSpacing", ItemSpacing);
            WriteVector(writer, "ItemInnerSpacing", ItemInnerSpacing);
            WriteVector(writer, "CellPadding", CellPadding);
            WriteVector(writer, "TouchExtraPadding", TouchExtraPadding);
            WriteFloat(writer, "IndentSpacing", IndentSpacing);
            WriteFloat(writer, "ColumnsMinSpacing", ColumnsMinSpacing);
            WriteFloat(writer, "ScrollbarSize", ScrollbarSize);
            WriteFloat(writer, "ScrollbarRounding", ScrollbarRounding);
            WriteFloat(writer, "GrabMinSize", GrabMinSize);
            WriteFloat(writer, "GrabRounding", GrabRounding);
            WriteFloat(writer, "LogSliderDeadzone", LogSliderDeadzone);
            WriteFloat(writer, "TabRounding", TabRounding);
            WriteFloat(writer, "TabBorderSize", TabBorderSize);
            WriteFloat(writer, "TabMinWidthForCloseButton", TabMinWidthForCloseButton);
            writer.WriteString("ColorButtonPosition", ColorButtonPosition.ToString());
            WriteVector(writer, "ButtonTextAlign", ButtonTextAlign);
            WriteVector(writer, "SelectableTextAlign", SelectableTextAlign);
            WriteVector(writer, "DisplayWindowPadding", DisplayWindowPadding);
            WriteVector(writer, "DisplaySafeAreaPadding", DisplaySafeAreaPadding);
            WriteFloat(writer, "MouseCursorScale", MouseCursorScale);
            writer.WriteNumber("AntiAliasedLines", AntiAliasedLines);
            writer.WriteNumber("AntiAliasedLinesUseTex", AntiAliasedLinesUseTex);
            writer.WriteNumber("AntiAliasedFill", AntiAliasedFill);
            WriteFloat(writer, "CurveTessellationTol", CurveTessellationTol);
            WriteFloat(writer, "CircleTessellationMaxError", CircleTessellationMaxError);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        /// <summary>Reads a profile JSON object from a parsed document element.</summary>
        public static bool TryReadJson(JsonElement root, EditorStyleProfile fallback, out EditorStyleProfile profile,
            out string error)
        {
            profile = null;
            error = string.Empty;
            try
            {
                if (root.ValueKind != JsonValueKind.Object)
                {
                    error = "Style profile root must be an object.";
                    return false;
                }

                EditorStyleProfile defaults = fallback != null
                    ? fallback.Clone()
                    : EditorTheme.CreateDefaultStyleProfile();
                EditorStyleProfile result = defaults.Clone();
                if (root.TryGetProperty("schemaVersion", out JsonElement versionElement) &&
                    versionElement.ValueKind == JsonValueKind.Number &&
                    versionElement.TryGetInt32(out int version) && version > 1)
                {
                    error = "Style profile schema version " + version + " is newer than supported 1.";
                    return false;
                }

                if (root.TryGetProperty("name", out JsonElement nameElement) &&
                    nameElement.ValueKind == JsonValueKind.String)
                {
                    result.Name = nameElement.GetString() ?? "Custom";
                }

                if (root.TryGetProperty("basePreset", out JsonElement baseElement) &&
                    baseElement.ValueKind == JsonValueKind.String)
                {
                    result.BasePreset = baseElement.GetString() ?? "Custom";
                }

                if (root.TryGetProperty("colors", out JsonElement colorsElement) &&
                    colorsElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (JsonProperty property in colorsElement.EnumerateObject())
                    {
                        if (Enum.TryParse(property.Name, true, out ImGuiCol color) &&
                            (int) color >= 0 && (int) color < ColorCount &&
                            property.Value.ValueKind == JsonValueKind.String)
                        {
                            result.Colors[(int) color] = FromHex(property.Value.GetString(), result.Colors[(int) color]);
                        }
                    }
                }

                if (root.TryGetProperty("style", out JsonElement styleElement) &&
                    styleElement.ValueKind == JsonValueKind.Object)
                {
                    ReadStyle(result, styleElement);
                }

                result.Normalize();
                profile = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not parse style profile: " + exception.Message;
                return false;
            }
        }

        /// <summary>Parses a complete profile JSON document.</summary>
        public static bool TryParse(string json, out EditorStyleProfile profile, out string error)
        {
            profile = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Style profile JSON is empty.";
                return false;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                return TryReadJson(document.RootElement, null, out profile, out error);
            }
            catch (Exception exception)
            {
                error = "Could not parse style profile: " + exception.Message;
                return false;
            }
        }

        /// <summary>Formats an RGBA color as #RRGGBBAA.</summary>
        public static string ColorToHex(Vector4F color)
        {
            int red = Math.Clamp((int) MathF.Round(color.X * 255f), 0, 255);
            int green = Math.Clamp((int) MathF.Round(color.Y * 255f), 0, 255);
            int blue = Math.Clamp((int) MathF.Round(color.Z * 255f), 0, 255);
            int alpha = Math.Clamp((int) MathF.Round(color.W * 255f), 0, 255);
            return "#" + red.ToString("X2", CultureInfo.InvariantCulture) +
                   green.ToString("X2", CultureInfo.InvariantCulture) +
                   blue.ToString("X2", CultureInfo.InvariantCulture) +
                   alpha.ToString("X2", CultureInfo.InvariantCulture);
        }

        /// <summary>Parses #RRGGBB or #RRGGBBAA and returns the supplied fallback when invalid.</summary>
        public static Vector4F FromHex(string value, Vector4F fallback)
        {
            string candidate = (value ?? string.Empty).Trim();
            if (candidate.StartsWith("#", StringComparison.Ordinal))
            {
                candidate = candidate.Substring(1);
            }

            if (candidate.Length != 6 && candidate.Length != 8)
            {
                return fallback;
            }

            if (!uint.TryParse(candidate, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgba))
            {
                return fallback;
            }

            if (candidate.Length == 6)
            {
                return new Vector4F(
                    ((rgba >> 16) & 0xFF) / 255f,
                    ((rgba >> 8) & 0xFF) / 255f,
                    (rgba & 0xFF) / 255f,
                    1f);
            }

            return new Vector4F(
                ((rgba >> 24) & 0xFF) / 255f,
                ((rgba >> 16) & 0xFF) / 255f,
                ((rgba >> 8) & 0xFF) / 255f,
                (rgba & 0xFF) / 255f);
        }

        /// <summary>
        /// Reads the style using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="style">The style</param>
        private static void ReadStyle(EditorStyleProfile result, JsonElement style)
        {
            result.Alpha = ReadFloat(style, "Alpha", result.Alpha);
            result.DisabledAlpha = ReadFloat(style, "DisabledAlpha", result.DisabledAlpha);
            result.WindowPadding = ReadVector(style, "WindowPadding", result.WindowPadding);
            result.WindowRounding = ReadFloat(style, "WindowRounding", result.WindowRounding);
            result.WindowBorderSize = ReadFloat(style, "WindowBorderSize", result.WindowBorderSize);
            result.WindowMinSize = ReadVector(style, "WindowMinSize", result.WindowMinSize);
            result.WindowTitleAlign = ReadVector(style, "WindowTitleAlign", result.WindowTitleAlign);
            result.WindowMenuButtonPosition = ReadDirection(style, "WindowMenuButtonPosition", result.WindowMenuButtonPosition);
            result.ChildRounding = ReadFloat(style, "ChildRounding", result.ChildRounding);
            result.ChildBorderSize = ReadFloat(style, "ChildBorderSize", result.ChildBorderSize);
            result.PopupRounding = ReadFloat(style, "PopupRounding", result.PopupRounding);
            result.PopupBorderSize = ReadFloat(style, "PopupBorderSize", result.PopupBorderSize);
            result.FramePadding = ReadVector(style, "FramePadding", result.FramePadding);
            result.FrameRounding = ReadFloat(style, "FrameRounding", result.FrameRounding);
            result.FrameBorderSize = ReadFloat(style, "FrameBorderSize", result.FrameBorderSize);
            result.ItemSpacing = ReadVector(style, "ItemSpacing", result.ItemSpacing);
            result.ItemInnerSpacing = ReadVector(style, "ItemInnerSpacing", result.ItemInnerSpacing);
            result.CellPadding = ReadVector(style, "CellPadding", result.CellPadding);
            result.TouchExtraPadding = ReadVector(style, "TouchExtraPadding", result.TouchExtraPadding);
            result.IndentSpacing = ReadFloat(style, "IndentSpacing", result.IndentSpacing);
            result.ColumnsMinSpacing = ReadFloat(style, "ColumnsMinSpacing", result.ColumnsMinSpacing);
            result.ScrollbarSize = ReadFloat(style, "ScrollbarSize", result.ScrollbarSize);
            result.ScrollbarRounding = ReadFloat(style, "ScrollbarRounding", result.ScrollbarRounding);
            result.GrabMinSize = ReadFloat(style, "GrabMinSize", result.GrabMinSize);
            result.GrabRounding = ReadFloat(style, "GrabRounding", result.GrabRounding);
            result.LogSliderDeadzone = ReadFloat(style, "LogSliderDeadzone", result.LogSliderDeadzone);
            result.TabRounding = ReadFloat(style, "TabRounding", result.TabRounding);
            result.TabBorderSize = ReadFloat(style, "TabBorderSize", result.TabBorderSize);
            result.TabMinWidthForCloseButton = ReadFloat(style, "TabMinWidthForCloseButton", result.TabMinWidthForCloseButton);
            result.ColorButtonPosition = ReadDirection(style, "ColorButtonPosition", result.ColorButtonPosition);
            result.ButtonTextAlign = ReadVector(style, "ButtonTextAlign", result.ButtonTextAlign);
            result.SelectableTextAlign = ReadVector(style, "SelectableTextAlign", result.SelectableTextAlign);
            result.DisplayWindowPadding = ReadVector(style, "DisplayWindowPadding", result.DisplayWindowPadding);
            result.DisplaySafeAreaPadding = ReadVector(style, "DisplaySafeAreaPadding", result.DisplaySafeAreaPadding);
            result.MouseCursorScale = ReadFloat(style, "MouseCursorScale", result.MouseCursorScale);
            result.AntiAliasedLines = ReadByte(style, "AntiAliasedLines", result.AntiAliasedLines);
            result.AntiAliasedLinesUseTex = ReadByte(style, "AntiAliasedLinesUseTex", result.AntiAliasedLinesUseTex);
            result.AntiAliasedFill = ReadByte(style, "AntiAliasedFill", result.AntiAliasedFill);
            result.CurveTessellationTol = ReadFloat(style, "CurveTessellationTol", result.CurveTessellationTol);
            result.CircleTessellationMaxError = ReadFloat(style, "CircleTessellationMaxError", result.CircleTessellationMaxError);
        }

        /// <summary>
        /// Writes the float using the specified writer
        /// </summary>
        /// <param name="writer">The writer</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void WriteFloat(Utf8JsonWriter writer, string name, float value)
        {
            writer.WriteNumber(name, float.IsNaN(value) || float.IsInfinity(value) ? 0f : value);
        }

        /// <summary>
        /// Writes the vector using the specified writer
        /// </summary>
        /// <param name="writer">The writer</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void WriteVector(Utf8JsonWriter writer, string name, Vector2F value)
        {
            writer.WriteStartArray(name);
            writer.WriteNumberValue(float.IsNaN(value.X) || float.IsInfinity(value.X) ? 0f : value.X);
            writer.WriteNumberValue(float.IsNaN(value.Y) || float.IsInfinity(value.Y) ? 0f : value.Y);
            writer.WriteEndArray();
        }

        /// <summary>
        /// Reads the float using the specified parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static float ReadFloat(JsonElement parent, string name, float fallback)
        {
            if (parent.TryGetProperty(name, out JsonElement element) && element.ValueKind == JsonValueKind.Number &&
                element.TryGetSingle(out float value))
            {
                return value;
            }

            return fallback;
        }

        /// <summary>
        /// Reads the byte using the specified parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static byte ReadByte(JsonElement parent, string name, byte fallback)
        {
            if (parent.TryGetProperty(name, out JsonElement element) && element.ValueKind == JsonValueKind.Number &&
                element.TryGetInt32(out int value))
            {
                return value == 0 ? (byte) 0 : (byte) 1;
            }

            return fallback;
        }

        /// <summary>
        /// Reads the vector using the specified parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static Vector2F ReadVector(JsonElement parent, string name, Vector2F fallback)
        {
            if (parent.TryGetProperty(name, out JsonElement element) && element.ValueKind == JsonValueKind.Array &&
                element.GetArrayLength() >= 2 &&
                element[0].ValueKind == JsonValueKind.Number && element[0].TryGetSingle(out float x) &&
                element[1].ValueKind == JsonValueKind.Number && element[1].TryGetSingle(out float y))
            {
                return new Vector2F(x, y);
            }

            return fallback;
        }

        /// <summary>
        /// Reads the direction using the specified parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static ImGuiDir ReadDirection(JsonElement parent, string name, ImGuiDir fallback)
        {
            if (parent.TryGetProperty(name, out JsonElement element) && element.ValueKind == JsonValueKind.String &&
                Enum.TryParse(element.GetString(), true, out ImGuiDir parsed))
            {
                return parsed;
            }

            return fallback;
        }

        /// <summary>
        /// Clamps the color using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <returns>The vector</returns>
        private static Vector4F ClampColor(Vector4F color)
        {
            return new Vector4F(
                ClampFloat(color.X, 0f, 1f, 0f),
                ClampFloat(color.Y, 0f, 1f, 0f),
                ClampFloat(color.Z, 0f, 1f, 0f),
                ClampFloat(color.W, 0f, 1f, 1f));
        }

        /// <summary>
        /// Clamps the vector using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The vector</returns>
        private static Vector2F ClampVector(Vector2F value, float min, float max, Vector2F fallback)
        {
            return new Vector2F(
                ClampFloat(value.X, min, max, fallback.X),
                ClampFloat(value.Y, min, max, fallback.Y));
        }

        /// <summary>
        /// Clamps the float using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float ClampFloat(float value, float min, float max, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return fallback;
            }

            return value < min ? min : value > max ? max : value;
        }

        /// <summary>
        /// Canonicals the direction using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="fallback">The fallback</param>
        /// <param name="allowNone">The allow none</param>
        /// <returns>The value</returns>
        private static ImGuiDir CanonicalDirection(ImGuiDir value, ImGuiDir fallback, bool allowNone)
        {
            if (value == ImGuiDir.None && !allowNone)
            {
                return fallback;
            }

            if (value != ImGuiDir.None && value != ImGuiDir.Left && value != ImGuiDir.Right)
            {
                return fallback;
            }

            return value;
        }
    }
}
