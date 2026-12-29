// --------------------------------------------------------------------------
//
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
//
//  --------------------------------------------------------------------------
//  File:EditorTheme.cs
//
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
//
//  Copyright (c) 2021 GNU General Public License v3.0
//
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
//
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
//
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
//
//  --------------------------------------------------------------------------

using System;
using System.Globalization;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Central visual language for the editor: compact dark surfaces, cool neutral text,
    ///     a single blue interaction accent and semantic status colours shared by every window.
    /// </summary>
    public static class EditorTheme
    {
        /// <summary>Regular font resource used for body text and controls.</summary>
        public const string FontRegularResource = "Engine_JetBrainsMonoNL-Regular.ttf";

        /// <summary>Bold font resource used for section headings and display titles.</summary>
        public const string FontBoldResource = "Engine_JetBrainsMono-Bold.ttf";

        /// <summary>Body and control font size in pixels.</summary>
        public const int FontBodySize = 14;

        /// <summary>Small caption and dense panel font size in pixels.</summary>
        public const int FontCaptionSize = 12;

        /// <summary>Section heading font size in pixels.</summary>
        public const int FontHeadingSize = 28;

        /// <summary>Display title font size in pixels.</summary>
        public const int FontDisplaySize = 40;

        /// <summary>Default icon glyph size in pixels.</summary>
        public const int FontIconSize = 13;

        /// <summary>Default icon glyph advance in pixels.</summary>
        public const float FontIconAdvance = 18f;

        /// <summary>Width of the left and right tool window stripes.</summary>
        public const float ToolStripWidth = 40f;

        /// <summary>Square size of a tool window stripe button.</summary>
        public const float ToolButtonSize = 32f;

        /// <summary>Height of the bottom tool window and status bar.</summary>
        public const float StatusBarHeight = 26f;

        /// <summary>Compact toolbar icon button width.</summary>
        public const float ToolbarButtonWidth = 30f;

        /// <summary>Compact toolbar icon button height.</summary>
        public const float ToolbarButtonHeight = 26f;

        /// <summary>Darkest application chrome, status bar and sidebar background.</summary>
        public static Vector4F Background = Rgb(0x1E, 0x1F, 0x22);

        /// <summary>Standard tool window and panel surface.</summary>
        public static Vector4F Panel = Rgb(0x2B, 0x2D, 0x30);

        /// <summary>Raised panel, active title and table header surface.</summary>
        public static Vector4F PanelAlt = Rgb(0x31, 0x33, 0x38);

        /// <summary>Resting control and button surface.</summary>
        public static Vector4F Surface = Rgb(0x31, 0x33, 0x38);

        /// <summary>Hovered control surface.</summary>
        public static Vector4F SurfaceHover = Rgb(0x39, 0x3B, 0x40);

        /// <summary>Pressed control surface.</summary>
        public static Vector4F SurfacePressed = Rgb(0x43, 0x45, 0x4A);

        /// <summary>Subtle divider and panel border.</summary>
        public static Vector4F Border = Rgb(0x39, 0x3B, 0x40);

        /// <summary>Stronger control border.</summary>
        public static Vector4F BorderStrong = Rgb(0x4E, 0x51, 0x57);

        /// <summary>Highest-contrast neutral text.</summary>
        public static Vector4F TextPrimary = Rgb(0xDF, 0xE1, 0xE5);

        /// <summary>Secondary labels and inactive icons.</summary>
        public static Vector4F TextSecondary = Rgb(0xB4, 0xB8, 0xBF);

        /// <summary>Muted metadata and hints.</summary>
        public static Vector4F TextMuted = Rgb(0x86, 0x8A, 0x91);

        /// <summary>Disabled text and icons.</summary>
        public static Vector4F TextDisabled = Rgb(0x6F, 0x73, 0x7A);

        /// <summary>Primary interaction accent.</summary>
        public static Vector4F Accent = Rgb(0x35, 0x74, 0xF0);

        /// <summary>Hovered interaction accent.</summary>
        public static Vector4F AccentHover = Rgb(0x4A, 0x85, 0xFF);

        /// <summary>Pressed interaction accent.</summary>
        public static Vector4F AccentPressed = Rgb(0x2F, 0x65, 0xD8);

        /// <summary>Selected row, tile or active tool window tint.</summary>
        public static Vector4F Selection = Rgb(0x2E, 0x43, 0x6E);

        /// <summary>Selected item outline.</summary>
        public static Vector4F SelectionBorder = Rgb(0x5A, 0x8D, 0xF5);

        /// <summary>Success, run and connected state.</summary>
        public static Vector4F Success = Rgb(0x57, 0x96, 0x5C);

        /// <summary>Warning and paused state.</summary>
        public static Vector4F Warning = Rgb(0xE5, 0xA1, 0x3A);

        /// <summary>Error and stopped state.</summary>
        public static Vector4F Error = Rgb(0xF7, 0x54, 0x64);

        /// <summary>Informational highlight for links and focus.</summary>
        public static Vector4F Info = Rgb(0x6B, 0xA6, 0xFF);

        /// <summary>Image and texture icon accent.</summary>
        public static Vector4F Cyan = Rgb(0x4C, 0xB8, 0xC4);

        /// <summary>Audio and media playback icon accent.</summary>
        public static Vector4F Green = Success;

        /// <summary>Folder and neutral highlight accent.</summary>
        public static Vector4F Amber = Warning;

        /// <summary>Video and archive icon accent.</summary>
        public static Vector4F Orange = Rgb(0xD9, 0x82, 0x4C);

        /// <summary>Source code and scripting icon accent.</summary>
        public static Vector4F Purple = Rgb(0x98, 0x76, 0xCF);

        /// <summary>Sprite and sheet icon accent.</summary>
        public static Vector4F Pink = Rgb(0xD5, 0x75, 0x9B);

        /// <summary>Error, destructive and stop icon accent.</summary>
        public static Vector4F Red = Error;

        /// <summary>Font and typography icon accent.</summary>
        public static Vector4F Gold = Rgb(0xD6, 0xB4, 0x5C);

        /// <summary>Scene viewport and dark media backdrop.</summary>
        public static Vector4F Canvas = Rgb(0x19, 0x1A, 0x1C);

        /// <summary>Folder icon fill on neutral trees.</summary>
        public static Vector4F FolderIcon = Rgb(0xA7, 0xB1, 0xC2);

        /// <summary>C# keyword highlight colour.</summary>
        public static Vector4F SyntaxKeyword = Rgb(0xCF, 0x8E, 0x6D);

        /// <summary>C# type and class name highlight colour.</summary>
        public static Vector4F SyntaxType = Rgb(0xB5, 0xBC, 0xF0);

        /// <summary>C# method call highlight colour.</summary>
        public static Vector4F SyntaxMethod = Rgb(0x56, 0xA8, 0xF5);

        /// <summary>C# string and character literal highlight colour.</summary>
        public static Vector4F SyntaxString = Rgb(0x6A, 0xAB, 0x73);

        /// <summary>C# numeric literal highlight colour.</summary>
        public static Vector4F SyntaxNumber = Rgb(0x2A, 0xAC, 0xB8);

        /// <summary>C# comment highlight colour.</summary>
        public static Vector4F SyntaxComment = Rgb(0x7A, 0x7E, 0x85);

        /// <summary>C# preprocessor directive highlight colour.</summary>
        public static Vector4F SyntaxPreprocessor = Rgb(0xB3, 0xAE, 0x60);

        /// <summary>C# punctuation highlight colour.</summary>
        public static Vector4F SyntaxPunctuation = TextSecondary;

        /// <summary>Gets the current dynamic corner radius applied to rounded UI controls.</summary>
        public static int CornerRadius { get; private set; } = 4;

        /// <summary>Gets whether compact density spacing is currently applied.</summary>
        public static bool CompactDensity { get; private set; }

        /// <summary>Gets a revision counter incremented whenever theme preferences change.</summary>
        public static int Revision { get; private set; }

        /// <summary>Returns a copy of a colour with a new alpha channel.</summary>
        public static Vector4F WithAlpha(Vector4F color, float alpha)
        {
            return new Vector4F(color.X, color.Y, color.Z, alpha);
        }

        /// <summary>Parses a #RRGGBB color string or returns the supplied fallback.</summary>
        public static Vector4F FromHex(string value, Vector4F fallback)
        {
            string normalized = ScenePreferences.NormalizeHexColor(value, string.Empty);
            if (normalized.Length != 7)
            {
                return fallback;
            }

            if (!int.TryParse(normalized.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb))
            {
                return fallback;
            }

            return new Vector4F(
                ((rgb >> 16) & 0xFF) / 255f,
                ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f,
                1f);
        }

        /// <summary>Formats a color as #RRGGBB.</summary>
        public static string ToHex(Vector4F color)
        {
            int red = Math.Clamp((int) MathF.Round(color.X * 255f), 0, 255);
            int green = Math.Clamp((int) MathF.Round(color.Y * 255f), 0, 255);
            int blue = Math.Clamp((int) MathF.Round(color.Z * 255f), 0, 255);
            return "#" + red.ToString("X2", CultureInfo.InvariantCulture) +
                   green.ToString("X2", CultureInfo.InvariantCulture) +
                   blue.ToString("X2", CultureInfo.InvariantCulture);
        }

        /// <summary>Applies a named theme preset to the supplied preferences and updates the theme.</summary>
        public static void ApplyPresetToPreferences(ScenePreferences preferences, string preset)
        {
            if (preferences == null)
            {
                return;
            }

            string normalized = NormalizePreset(preset);
            preferences.ThemePreset = normalized;
            if (normalized == "Custom")
            {
                ApplyPreferences(preferences);
                return;
            }

            ApplyPresetPalette(normalized);
            CopyPaletteToPreferences(preferences);
            CopyPreferencesToPalette(preferences);
            Revision++;
        }

        /// <summary>Applies persisted theme preset, colors, rounding and density to the editor palette.</summary>
        public static void ApplyPreferences(ScenePreferences preferences)
        {
            if (preferences == null)
            {
                return;
            }

            string preset = NormalizePreset(preferences.ThemePreset);
            if (string.Equals(preset, "Custom", StringComparison.Ordinal))
            {
                CopyPreferencesToPalette(preferences);
            }
            else
            {
                ApplyPresetPalette(preset);
                CopyPaletteToPreferences(preferences);
            }

            Green = Success;
            Amber = Warning;
            Red = Error;
            SyntaxPunctuation = TextSecondary;
            AccentHover = Mix(Accent, new Vector4F(1f, 1f, 1f, 1f), 0.2f);
            AccentPressed = Mix(Accent, new Vector4F(0f, 0f, 0f, 1f), 0.14f);
            SelectionBorder = Mix(Selection, Accent, 0.5f);
            CornerRadius = Math.Clamp(preferences.CornerRadius, 0, 12);
            CompactDensity = preferences.CompactDensity;
            Revision++;
        }

        /// <summary>Returns the normalized canonical name of a theme preset.</summary>
        public static string NormalizePreset(string preset)
        {
            string trimmed = (preset ?? string.Empty).Trim();
            if (string.Equals(trimmed, "Midnight", StringComparison.OrdinalIgnoreCase)) return "Midnight";
            if (string.Equals(trimmed, "Nord", StringComparison.OrdinalIgnoreCase)) return "Nord";
            if (string.Equals(trimmed, "Light", StringComparison.OrdinalIgnoreCase)) return "Light";
            if (string.Equals(trimmed, "HighContrast", StringComparison.OrdinalIgnoreCase)) return "HighContrast";
            if (string.Equals(trimmed, "Custom", StringComparison.OrdinalIgnoreCase)) return "Custom";
            return "Dark";
        }

        /// <summary>Gets the default palette colors for a named theme preset, or Dark when unknown.</summary>
        public static void GetPresetPalette(string preset, out Vector4F accent, out Vector4F background,
            out Vector4F panel, out Vector4F panelAlt, out Vector4F canvas, out Vector4F text,
            out Vector4F selection, out Vector4F success, out Vector4F warning, out Vector4F error)
        {
            switch (NormalizePreset(preset))
            {
                case "Midnight":
                    accent = Rgb(0x5B, 0x8C, 0xFF);
                    background = Rgb(0x10, 0x13, 0x1A);
                    panel = Rgb(0x17, 0x1B, 0x26);
                    panelAlt = Rgb(0x1F, 0x24, 0x33);
                    canvas = Rgb(0x0A, 0x0C, 0x12);
                    text = Rgb(0xE6, 0xEA, 0xF2);
                    selection = Rgb(0x26, 0x3B, 0x66);
                    success = Rgb(0x4C, 0xC3, 0x8A);
                    warning = Rgb(0xF2, 0xB8, 0x4B);
                    error = Rgb(0xFF, 0x6B, 0x7A);
                    break;
                case "Nord":
                    accent = Rgb(0x88, 0xC0, 0xD0);
                    background = Rgb(0x2E, 0x34, 0x40);
                    panel = Rgb(0x3B, 0x42, 0x52);
                    panelAlt = Rgb(0x43, 0x4C, 0x5E);
                    canvas = Rgb(0x24, 0x29, 0x33);
                    text = Rgb(0xD8, 0xDE, 0xE9);
                    selection = Rgb(0x4C, 0x56, 0x6A);
                    success = Rgb(0xA3, 0xBE, 0x8C);
                    warning = Rgb(0xEB, 0xCB, 0x8B);
                    error = Rgb(0xBF, 0x61, 0x6A);
                    break;
                case "Light":
                    accent = Rgb(0x25, 0x63, 0xEB);
                    background = Rgb(0xF4, 0xF5, 0xF7);
                    panel = Rgb(0xFF, 0xFF, 0xFF);
                    panelAlt = Rgb(0xE8, 0xEA, 0xED);
                    canvas = Rgb(0xDD, 0xE1, 0xE6);
                    text = Rgb(0x1F, 0x23, 0x28);
                    selection = Rgb(0xD6, 0xE4, 0xFF);
                    success = Rgb(0x2E, 0x7D, 0x32);
                    warning = Rgb(0xB2, 0x6A, 0x00);
                    error = Rgb(0xC6, 0x28, 0x28);
                    break;
                case "HighContrast":
                    accent = Rgb(0xFF, 0xD4, 0x00);
                    background = Rgb(0x00, 0x00, 0x00);
                    panel = Rgb(0x0D, 0x0D, 0x0D);
                    panelAlt = Rgb(0x1A, 0x1A, 0x1A);
                    canvas = Rgb(0x00, 0x00, 0x00);
                    text = Rgb(0xFF, 0xFF, 0xFF);
                    selection = Rgb(0x4D, 0x3F, 0x00);
                    success = Rgb(0x00, 0xFF, 0x66);
                    warning = Rgb(0xFF, 0xB0, 0x00);
                    error = Rgb(0xFF, 0x30, 0x30);
                    break;
                default:
                    accent = Rgb(0x35, 0x74, 0xF0);
                    background = Rgb(0x1E, 0x1F, 0x22);
                    panel = Rgb(0x2B, 0x2D, 0x30);
                    panelAlt = Rgb(0x31, 0x33, 0x38);
                    canvas = Rgb(0x19, 0x1A, 0x1C);
                    text = Rgb(0xDF, 0xE1, 0xE5);
                    selection = Rgb(0x2E, 0x43, 0x6E);
                    success = Rgb(0x57, 0x96, 0x5C);
                    warning = Rgb(0xE5, 0xA1, 0x3A);
                    error = Rgb(0xF7, 0x54, 0x64);
                    break;
            }
        }

        /// <summary>Applies a preset palette to the live theme fields.</summary>
        private static void ApplyPresetPalette(string preset)
        {
            GetPresetPalette(preset, out Vector4F accent, out Vector4F background, out Vector4F panel,
                out Vector4F panelAlt, out Vector4F canvas, out Vector4F text, out Vector4F selection,
                out Vector4F success, out Vector4F warning, out Vector4F error);
            Accent = accent;
            Background = background;
            Panel = panel;
            PanelAlt = panelAlt;
            Canvas = canvas;
            TextPrimary = text;
            TextSecondary = Mix(text, background, 0.25f);
            TextMuted = Mix(text, background, 0.45f);
            TextDisabled = Mix(text, background, 0.58f);
            Selection = selection;
            Success = success;
            Warning = warning;
            Error = error;
            Info = accent;
            Surface = panelAlt;
            SurfaceHover = Mix(panelAlt, text, 0.08f);
            SurfacePressed = Mix(panelAlt, text, 0.16f);
            Border = Mix(background, panelAlt, 0.5f);
            BorderStrong = Mix(panelAlt, text, 0.25f);
            SyntaxKeyword = FromHex("", Rgb(0xCF, 0x8E, 0x6D));
            if (string.Equals(NormalizePreset(preset), "Light", StringComparison.Ordinal))
            {
                SyntaxKeyword = Rgb(0x8B, 0x22, 0x52);
                SyntaxType = Rgb(0x2B, 0x6C, 0xB0);
                SyntaxMethod = Rgb(0x6B, 0x46, 0xC1);
                SyntaxString = Rgb(0x2E, 0x7D, 0x32);
                SyntaxNumber = Rgb(0x00, 0x6E, 0x7A);
                SyntaxComment = Rgb(0x6A, 0x73, 0x7D);
                SyntaxPreprocessor = Rgb(0x8A, 0x6D, 0x00);
            }
            else if (string.Equals(NormalizePreset(preset), "HighContrast", StringComparison.Ordinal))
            {
                SyntaxKeyword = Rgb(0xFF, 0xC8, 0x57);
                SyntaxType = Rgb(0x7F, 0xD1, 0xFF);
                SyntaxMethod = Rgb(0x7F, 0xFF, 0x7F);
                SyntaxString = Rgb(0xFF, 0x9E, 0x64);
                SyntaxNumber = Rgb(0x00, 0xFF, 0xE5);
                SyntaxComment = Rgb(0xC8, 0xC8, 0xC8);
                SyntaxPreprocessor = Rgb(0xFF, 0x7A, 0xFF);
            }
            else
            {
                SyntaxKeyword = Rgb(0xCF, 0x8E, 0x6D);
                SyntaxType = Rgb(0xB5, 0xBC, 0xF0);
                SyntaxMethod = Rgb(0x56, 0xA8, 0xF5);
                SyntaxString = Rgb(0x6A, 0xAB, 0x73);
                SyntaxNumber = Rgb(0x2A, 0xAC, 0xB8);
                SyntaxComment = Rgb(0x7A, 0x7E, 0x85);
                SyntaxPreprocessor = Rgb(0xB3, 0xAE, 0x60);
            }
        }

        /// <summary>Loads the custom palette from preference color strings.</summary>
        private static void CopyPreferencesToPalette(ScenePreferences preferences)
        {
            Accent = FromHex(preferences.AccentColor, Accent);
            Background = FromHex(preferences.BackgroundColor, Background);
            Panel = FromHex(preferences.PanelColor, Panel);
            PanelAlt = FromHex(preferences.PanelAltColor, PanelAlt);
            Canvas = FromHex(preferences.CanvasColor, Canvas);
            TextPrimary = FromHex(preferences.TextColor, TextPrimary);
            TextSecondary = Mix(TextPrimary, Background, 0.25f);
            TextMuted = Mix(TextPrimary, Background, 0.45f);
            TextDisabled = Mix(TextPrimary, Background, 0.58f);
            Selection = FromHex(preferences.SelectionColor, Selection);
            Success = FromHex(preferences.SuccessColor, Success);
            Warning = FromHex(preferences.WarningColor, Warning);
            Error = FromHex(preferences.ErrorColor, Error);
            Info = Accent;
            Surface = PanelAlt;
            SurfaceHover = Mix(PanelAlt, TextPrimary, 0.08f);
            SurfacePressed = Mix(PanelAlt, TextPrimary, 0.16f);
            Border = Mix(Background, PanelAlt, 0.5f);
            BorderStrong = Mix(PanelAlt, TextPrimary, 0.25f);
            SyntaxKeyword = FromHex(preferences.SyntaxKeywordColor, SyntaxKeyword);
            SyntaxType = FromHex(preferences.SyntaxTypeColor, SyntaxType);
            SyntaxMethod = FromHex(preferences.SyntaxMethodColor, SyntaxMethod);
            SyntaxString = FromHex(preferences.SyntaxStringColor, SyntaxString);
            SyntaxNumber = FromHex(preferences.SyntaxNumberColor, SyntaxNumber);
            SyntaxComment = FromHex(preferences.SyntaxCommentColor, SyntaxComment);
            SyntaxPreprocessor = FromHex(preferences.SyntaxPreprocessorColor, SyntaxPreprocessor);
        }

        /// <summary>Copies the live theme palette into preference color strings.</summary>
        public static void CopyPaletteToPreferences(ScenePreferences preferences)
        {
            if (preferences == null)
            {
                return;
            }

            preferences.AccentColor = ToHex(Accent);
            preferences.BackgroundColor = ToHex(Background);
            preferences.PanelColor = ToHex(Panel);
            preferences.PanelAltColor = ToHex(PanelAlt);
            preferences.CanvasColor = ToHex(Canvas);
            preferences.TextColor = ToHex(TextPrimary);
            preferences.SelectionColor = ToHex(Selection);
            preferences.SuccessColor = ToHex(Success);
            preferences.WarningColor = ToHex(Warning);
            preferences.ErrorColor = ToHex(Error);
            preferences.SyntaxKeywordColor = ToHex(SyntaxKeyword);
            preferences.SyntaxTypeColor = ToHex(SyntaxType);
            preferences.SyntaxMethodColor = ToHex(SyntaxMethod);
            preferences.SyntaxStringColor = ToHex(SyntaxString);
            preferences.SyntaxNumberColor = ToHex(SyntaxNumber);
            preferences.SyntaxCommentColor = ToHex(SyntaxComment);
            preferences.SyntaxPreprocessorColor = ToHex(SyntaxPreprocessor);
        }

        /// <summary>Mixes two colors by the supplied 0..1 weight.</summary>
        private static Vector4F Mix(Vector4F a, Vector4F b, float weight)
        {
            float t = Math.Clamp(weight, 0f, 1f);
            return new Vector4F(
                a.X + (b.X - a.X) * t,
                a.Y + (b.Y - a.Y) * t,
                a.Z + (b.Z - a.Z) * t,
                1f);
        }

        /// <summary>Applies the complete editor palette, spacing and geometry to an ImGui style.</summary>
        public static void Apply(ref ImGuiStyle style)
        {
            style[(int) ImGuiCol.Text] = TextPrimary;
            style[(int) ImGuiCol.TextDisabled] = TextDisabled;
            style[(int) ImGuiCol.WindowBg] = Panel;
            style[(int) ImGuiCol.ChildBg] = Panel;
            style[(int) ImGuiCol.PopupBg] = PanelAlt;
            style[(int) ImGuiCol.Border] = Border;
            style[(int) ImGuiCol.BorderShadow] = new Vector4F(0f, 0f, 0f, 0f);
            style[(int) ImGuiCol.FrameBg] = Background;
            style[(int) ImGuiCol.FrameBgHovered] = SurfaceHover;
            style[(int) ImGuiCol.FrameBgActive] = SurfacePressed;
            style[(int) ImGuiCol.TitleBg] = Background;
            style[(int) ImGuiCol.TitleBgActive] = PanelAlt;
            style[(int) ImGuiCol.TitleBgCollapsed] = Background;
            style[(int) ImGuiCol.MenuBarBg] = Background;
            style[(int) ImGuiCol.ScrollbarBg] = Background;
            style[(int) ImGuiCol.ScrollbarGrab] = SurfacePressed;
            style[(int) ImGuiCol.ScrollbarGrabHovered] = BorderStrong;
            style[(int) ImGuiCol.ScrollbarGrabActive] = TextDisabled;
            style[(int) ImGuiCol.CheckMark] = Accent;
            style[(int) ImGuiCol.SliderGrab] = Accent;
            style[(int) ImGuiCol.SliderGrabActive] = AccentHover;
            style[(int) ImGuiCol.Button] = Surface;
            style[(int) ImGuiCol.ButtonHovered] = SurfaceHover;
            style[(int) ImGuiCol.ButtonActive] = Selection;
            style[(int) ImGuiCol.Header] = Surface;
            style[(int) ImGuiCol.HeaderHovered] = SurfaceHover;
            style[(int) ImGuiCol.HeaderActive] = Selection;
            style[(int) ImGuiCol.Separator] = Border;
            style[(int) ImGuiCol.SeparatorHovered] = Accent;
            style[(int) ImGuiCol.SeparatorActive] = AccentHover;
            style[(int) ImGuiCol.ResizeGrip] = WithAlpha(Accent, 0.35f);
            style[(int) ImGuiCol.ResizeGripHovered] = WithAlpha(Accent, 0.65f);
            style[(int) ImGuiCol.ResizeGripActive] = Accent;
            style[(int) ImGuiCol.Tab] = Background;
            style[(int) ImGuiCol.TabHovered] = SurfaceHover;
            style[(int) ImGuiCol.TabActive] = PanelAlt;
            style[(int) ImGuiCol.TabUnfocused] = Background;
            style[(int) ImGuiCol.TabUnfocusedActive] = Panel;
            style[(int) ImGuiCol.DockingPreview] = WithAlpha(Accent, 0.35f);
            style[(int) ImGuiCol.DockingEmptyBg] = Canvas;
            style[(int) ImGuiCol.PlotLines] = Info;
            style[(int) ImGuiCol.PlotLinesHovered] = AccentHover;
            style[(int) ImGuiCol.PlotHistogram] = Success;
            style[(int) ImGuiCol.PlotHistogramHovered] = AccentHover;
            style[(int) ImGuiCol.TableHeaderBg] = PanelAlt;
            style[(int) ImGuiCol.TableBorderStrong] = BorderStrong;
            style[(int) ImGuiCol.TableBorderLight] = Border;
            style[(int) ImGuiCol.TableRowBg] = new Vector4F(0f, 0f, 0f, 0f);
            style[(int) ImGuiCol.TableRowBgAlt] = WithAlpha(TextPrimary, 0.025f);
            style[(int) ImGuiCol.TextSelectedBg] = WithAlpha(Accent, 0.35f);
            style[(int) ImGuiCol.DragDropTarget] = Accent;
            style[(int) ImGuiCol.NavHighlight] = Accent;
            style[(int) ImGuiCol.NavWindowingHighlight] = WithAlpha(TextPrimary, 0.75f);
            style[(int) ImGuiCol.NavWindowingDimBg] = new Vector4F(0f, 0f, 0f, 0.35f);
            style[(int) ImGuiCol.ModalWindowDimBg] = new Vector4F(0f, 0f, 0f, 0.55f);

            float rounding = Math.Clamp(CornerRadius, 0, 12);
            style.WindowRounding = 0f;
            style.ChildRounding = rounding;
            style.FrameRounding = rounding;
            style.PopupRounding = MathF.Min(12f, rounding + 2f);
            style.ScrollbarRounding = rounding;
            style.GrabRounding = rounding;
            style.TabRounding = rounding;

            style.WindowBorderSize = 1f;
            style.ChildBorderSize = 1f;
            style.PopupBorderSize = 1f;
            style.FrameBorderSize = 1f;
            style.TabBorderSize = 0f;

            float horizontalSpacing = CompactDensity ? 6f : 8f;
            float verticalSpacing = CompactDensity ? 3f : 5f;
            float horizontalPadding = CompactDensity ? 6f : 8f;
            float verticalPadding = CompactDensity ? 4f : 6f;
            style.WindowPadding = new Vector2F(horizontalSpacing, verticalSpacing + 1f);
            style.FramePadding = new Vector2F(horizontalPadding, verticalPadding);
            style.ItemSpacing = new Vector2F(horizontalSpacing, verticalSpacing);
            style.ItemInnerSpacing = new Vector2F(CompactDensity ? 4f : 6f, CompactDensity ? 3f : 4f);
            style.CellPadding = new Vector2F(horizontalSpacing, verticalPadding);
            style.TouchExtraPadding = new Vector2F(0f, 0f);
            style.IndentSpacing = CompactDensity ? 14f : 18f;
            style.ScrollbarSize = CompactDensity ? 10f : 12f;
            style.GrabMinSize = CompactDensity ? 10f : 12f;

            style.WindowTitleAlign = new Vector2F(0f, 0.5f);
            style.WindowMenuButtonPosition = ImGuiDir.None;
            style.ColorButtonPosition = 0;
            style.ButtonTextAlign = new Vector2F(0.5f, 0.5f);
            style.SelectableTextAlign = new Vector2F(0f, 0.5f);
            style.DisplayWindowPadding = new Vector2F(8f, 8f);
            style.DisplaySafeAreaPadding = new Vector2F(3f, 3f);

            style.AntiAliasedLines = 1;
            style.AntiAliasedLinesUseTex = 1;
            style.AntiAliasedFill = 1;
            style.CurveTessellationTol = 1.25f;
            style.CircleTessellationMaxError = 0.2f;
            style.Alpha = 1f;
            style.DisabledAlpha = 0.5f;
        }

        /// <summary>
        /// Rgbs the red
        /// </summary>
        /// <param name="red">The red</param>
        /// <param name="green">The green</param>
        /// <param name="blue">The blue</param>
        /// <returns>The vector</returns>
        private static Vector4F Rgb(byte red, byte green, byte blue)
        {
            return new Vector4F(red / 255f, green / 255f, blue / 255f, 1f);
        }
    }
}
