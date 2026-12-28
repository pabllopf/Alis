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
        public static readonly Vector4F Background = Rgb(0x1E, 0x1F, 0x22);

        /// <summary>Standard tool window and panel surface.</summary>
        public static readonly Vector4F Panel = Rgb(0x2B, 0x2D, 0x30);

        /// <summary>Raised panel, active title and table header surface.</summary>
        public static readonly Vector4F PanelAlt = Rgb(0x31, 0x33, 0x38);

        /// <summary>Resting control and button surface.</summary>
        public static readonly Vector4F Surface = Rgb(0x31, 0x33, 0x38);

        /// <summary>Hovered control surface.</summary>
        public static readonly Vector4F SurfaceHover = Rgb(0x39, 0x3B, 0x40);

        /// <summary>Pressed control surface.</summary>
        public static readonly Vector4F SurfacePressed = Rgb(0x43, 0x45, 0x4A);

        /// <summary>Subtle divider and panel border.</summary>
        public static readonly Vector4F Border = Rgb(0x39, 0x3B, 0x40);

        /// <summary>Stronger control border.</summary>
        public static readonly Vector4F BorderStrong = Rgb(0x4E, 0x51, 0x57);

        /// <summary>Highest-contrast neutral text.</summary>
        public static readonly Vector4F TextPrimary = Rgb(0xDF, 0xE1, 0xE5);

        /// <summary>Secondary labels and inactive icons.</summary>
        public static readonly Vector4F TextSecondary = Rgb(0xB4, 0xB8, 0xBF);

        /// <summary>Muted metadata and hints.</summary>
        public static readonly Vector4F TextMuted = Rgb(0x86, 0x8A, 0x91);

        /// <summary>Disabled text and icons.</summary>
        public static readonly Vector4F TextDisabled = Rgb(0x6F, 0x73, 0x7A);

        /// <summary>Primary interaction accent.</summary>
        public static readonly Vector4F Accent = Rgb(0x35, 0x74, 0xF0);

        /// <summary>Hovered interaction accent.</summary>
        public static readonly Vector4F AccentHover = Rgb(0x4A, 0x85, 0xFF);

        /// <summary>Pressed interaction accent.</summary>
        public static readonly Vector4F AccentPressed = Rgb(0x2F, 0x65, 0xD8);

        /// <summary>Selected row, tile or active tool window tint.</summary>
        public static readonly Vector4F Selection = Rgb(0x2E, 0x43, 0x6E);

        /// <summary>Selected item outline.</summary>
        public static readonly Vector4F SelectionBorder = Rgb(0x5A, 0x8D, 0xF5);

        /// <summary>Success, run and connected state.</summary>
        public static readonly Vector4F Success = Rgb(0x57, 0x96, 0x5C);

        /// <summary>Warning and paused state.</summary>
        public static readonly Vector4F Warning = Rgb(0xE5, 0xA1, 0x3A);

        /// <summary>Error and stopped state.</summary>
        public static readonly Vector4F Error = Rgb(0xF7, 0x54, 0x64);

        /// <summary>Informational highlight for links and focus.</summary>
        public static readonly Vector4F Info = Rgb(0x6B, 0xA6, 0xFF);

        /// <summary>Image and texture icon accent.</summary>
        public static readonly Vector4F Cyan = Rgb(0x4C, 0xB8, 0xC4);

        /// <summary>Audio and media playback icon accent.</summary>
        public static readonly Vector4F Green = Success;

        /// <summary>Folder and neutral highlight accent.</summary>
        public static readonly Vector4F Amber = Warning;

        /// <summary>Video and archive icon accent.</summary>
        public static readonly Vector4F Orange = Rgb(0xD9, 0x82, 0x4C);

        /// <summary>Source code and scripting icon accent.</summary>
        public static readonly Vector4F Purple = Rgb(0x98, 0x76, 0xCF);

        /// <summary>Sprite and sheet icon accent.</summary>
        public static readonly Vector4F Pink = Rgb(0xD5, 0x75, 0x9B);

        /// <summary>Error, destructive and stop icon accent.</summary>
        public static readonly Vector4F Red = Error;

        /// <summary>Font and typography icon accent.</summary>
        public static readonly Vector4F Gold = Rgb(0xD6, 0xB4, 0x5C);

        /// <summary>Scene viewport and dark media backdrop.</summary>
        public static readonly Vector4F Canvas = Rgb(0x19, 0x1A, 0x1C);

        /// <summary>Folder icon fill on neutral trees.</summary>
        public static readonly Vector4F FolderIcon = Rgb(0xA7, 0xB1, 0xC2);

        /// <summary>C# keyword highlight colour.</summary>
        public static readonly Vector4F SyntaxKeyword = Rgb(0xCF, 0x8E, 0x6D);

        /// <summary>C# type and class name highlight colour.</summary>
        public static readonly Vector4F SyntaxType = Rgb(0xB5, 0xBC, 0xF0);

        /// <summary>C# method call highlight colour.</summary>
        public static readonly Vector4F SyntaxMethod = Rgb(0x56, 0xA8, 0xF5);

        /// <summary>C# string and character literal highlight colour.</summary>
        public static readonly Vector4F SyntaxString = Rgb(0x6A, 0xAB, 0x73);

        /// <summary>C# numeric literal highlight colour.</summary>
        public static readonly Vector4F SyntaxNumber = Rgb(0x2A, 0xAC, 0xB8);

        /// <summary>C# comment highlight colour.</summary>
        public static readonly Vector4F SyntaxComment = Rgb(0x7A, 0x7E, 0x85);

        /// <summary>C# preprocessor directive highlight colour.</summary>
        public static readonly Vector4F SyntaxPreprocessor = Rgb(0xB3, 0xAE, 0x60);

        /// <summary>C# punctuation highlight colour.</summary>
        public static readonly Vector4F SyntaxPunctuation = TextSecondary;

        /// <summary>Returns a copy of a colour with a new alpha channel.</summary>
        public static Vector4F WithAlpha(Vector4F color, float alpha)
        {
            return new Vector4F(color.X, color.Y, color.Z, alpha);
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

            style.WindowRounding = 0f;
            style.ChildRounding = 4f;
            style.FrameRounding = 4f;
            style.PopupRounding = 6f;
            style.ScrollbarRounding = 4f;
            style.GrabRounding = 4f;
            style.TabRounding = 4f;

            style.WindowBorderSize = 1f;
            style.ChildBorderSize = 1f;
            style.PopupBorderSize = 1f;
            style.FrameBorderSize = 1f;
            style.TabBorderSize = 0f;

            style.WindowPadding = new Vector2F(8f, 6f);
            style.FramePadding = new Vector2F(8f, 4f);
            style.ItemSpacing = new Vector2F(8f, 5f);
            style.ItemInnerSpacing = new Vector2F(6f, 4f);
            style.CellPadding = new Vector2F(8f, 4f);
            style.TouchExtraPadding = new Vector2F(0f, 0f);
            style.IndentSpacing = 18f;
            style.ScrollbarSize = 12f;
            style.GrabMinSize = 12f;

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
