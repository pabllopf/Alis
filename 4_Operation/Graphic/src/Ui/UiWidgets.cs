// --------------------------------------------------------------------------
//  File:UiWidgets.cs
//  Alis: reusable themed immediate-mode widgets for sample menus and HUDs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Core.Graphic.Ui
{
    /// <summary>Silhouette and ornament family used by <see cref="UiWidgets" />.</summary>
    public enum UiWidgetShape
    {
        /// <summary>Clean rectangular panels with a single accent stripe.</summary>
        Sharp,

        /// <summary>Chamfered corner brackets for tactical and industrial interfaces.</summary>
        CutCorner,

        /// <summary>Layered bevel edges for classic arcade and fantasy interfaces.</summary>
        Beveled,

        /// <summary>Chunky double borders and corner studs for pixel-art games.</summary>
        Pixel,

        /// <summary>Double frames and diamond corner ornaments for ornate fantasy menus.</summary>
        Ornate
    }

    /// <summary>
    ///     Palette and ornament set for <see cref="UiWidgets" />. Samples override the colors and
    ///     shape so shared widgets still match each game's own visual identity.
    /// </summary>
    public sealed class UiWidgetTheme
    {
        /// <summary>Gets or sets the opaque panel fill.</summary>
        public Color PanelFill { get; set; } = new Color(18, 22, 34, 248);

        /// <summary>Gets or sets the secondary panel/header fill.</summary>
        public Color PanelRaised { get; set; } = new Color(28, 36, 54, 250);

        /// <summary>Gets or sets the default border color.</summary>
        public Color Border { get; set; } = new Color(86, 116, 168, 255);

        /// <summary>Gets or sets the highlighted border color.</summary>
        public Color BorderBright { get; set; } = new Color(244, 202, 94, 255);

        /// <summary>Gets or sets the primary accent color.</summary>
        public Color Accent { get; set; } = new Color(244, 202, 94, 255);

        /// <summary>Gets or sets the secondary accent color.</summary>
        public Color AccentSoft { get; set; } = new Color(92, 178, 214, 255);

        /// <summary>Gets or sets the unselected button fill.</summary>
        public Color ButtonFill { get; set; } = new Color(32, 42, 64, 248);

        /// <summary>Gets or sets the hovered button fill.</summary>
        public Color ButtonHover { get; set; } = new Color(46, 62, 92, 250);

        /// <summary>Gets or sets the selected button fill.</summary>
        public Color ButtonSelected { get; set; } = new Color(58, 96, 150, 252);

        /// <summary>Gets or sets a dimmed/disabled fill.</summary>
        public Color ButtonDisabled { get; set; } = new Color(28, 32, 42, 230);

        /// <summary>Gets or sets the primary text color.</summary>
        public Color Text { get; set; } = new Color(240, 244, 252, 255);

        /// <summary>Gets or sets the muted/secondary text color.</summary>
        public Color MutedText { get; set; } = new Color(168, 186, 212, 255);

        /// <summary>Gets or sets the selected text color.</summary>
        public Color SelectedText { get; set; } = new Color(255, 250, 228, 255);

        /// <summary>Gets or sets the progress/slider track color.</summary>
        public Color Track { get; set; } = new Color(12, 16, 26, 255);

        /// <summary>Gets or sets the success/positive color.</summary>
        public Color Positive { get; set; } = new Color(126, 228, 156, 255);

        /// <summary>Gets or sets the warning/negative color.</summary>
        public Color Negative { get; set; } = new Color(255, 116, 116, 255);

        /// <summary>Gets or sets the ornament silhouette.</summary>
        public UiWidgetShape Shape { get; set; } = UiWidgetShape.Sharp;

        /// <summary>Creates a copy of this theme so a sample can derive a variant safely.</summary>
        public UiWidgetTheme Clone()
        {
            return (UiWidgetTheme) MemberwiseClone();
        }
    }

    /// <summary>Theme-aware immediate-mode widgets drawn exclusively through <see cref="UiBatch" />.</summary>
    public static class UiWidgets
    {
        /// <summary>Draws an opaque themed panel with shape-specific framing.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="x">Left.</param>
        /// <param name="y">Top.</param>
        /// <param name="width">Width.</param>
        /// <param name="height">Height.</param>
        /// <param name="theme">Theme palette and shape.</param>
        /// <param name="selected">Highlights the frame with the bright border.</param>
        /// <param name="modal">Adds a soft drop shadow for modal panels.</param>
        public static void Panel(UiBatch ui, float x, float y, float width, float height, UiWidgetTheme theme,
            bool selected = false, bool modal = false)
        {
            if (ui == null || theme == null || width <= 0f || height <= 0f)
            {
                return;
            }

            Color fill = Opaque(theme.PanelFill);
            Color border = selected ? theme.BorderBright : theme.Border;
            if (modal)
            {
                ui.Rect(x + 4f, y + 5f, width, height, new Color(0, 0, 0, 120));
                ui.Rect(x + 2f, y + 2f, width, height, new Color(0, 0, 0, 70));
            }

            switch (theme.Shape)
            {
                case UiWidgetShape.CutCorner:
                    DrawCutCornerPanel(ui, x, y, width, height, fill, border, theme);
                    break;
                case UiWidgetShape.Beveled:
                    DrawBeveledPanel(ui, x, y, width, height, fill, border, theme);
                    break;
                case UiWidgetShape.Pixel:
                    DrawPixelPanel(ui, x, y, width, height, fill, border, theme);
                    break;
                case UiWidgetShape.Ornate:
                    DrawOrnatePanel(ui, x, y, width, height, fill, border, theme);
                    break;
                default:
                    ui.Rect(x, y, width, height, fill);
                    ui.Rect(x, y, width, 3f, Darken(fill, 0.18f));
                    ui.Rect(x + 1f, y + 3f, width - 2f, 1f, Lighten(fill, 0.12f));
                    ui.Outline(x, y, width, height, 2f, border);
                    ui.Rect(x + 4f, y + height - 4f, width - 8f, 1f, WithAlpha(border, 96));
                    break;
            }
        }

        /// <summary>Draws a themed menu/HUD button with selection and hover feedback.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="x">Left.</param>
        /// <param name="y">Top.</param>
        /// <param name="width">Width.</param>
        /// <param name="height">Height.</param>
        /// <param name="label">Localizable label.</param>
        /// <param name="selected">Whether keyboard/mouse selection is on this button.</param>
        /// <param name="hovered">Whether the pointer hovers the button.</param>
        /// <param name="theme">Theme palette and shape.</param>
        /// <param name="textScale">Bitmap font scale; values below 0.65 are raised for readability.</param>
        /// <param name="enabled">Whether the control accepts input.</param>
        public static void Button(UiBatch ui, float x, float y, float width, float height, string label,
            bool selected, bool hovered, UiWidgetTheme theme, float textScale = 1.8f, bool enabled = true)
        {
            if (ui == null || theme == null || width <= 0f || height <= 0f)
            {
                return;
            }

            float scale = Math.Max(0.65f, textScale);
            Color fill = ResolveButtonFill(theme, enabled, selected, hovered);
            Color border = ResolveButtonBorder(theme, selected, hovered);

            ui.Rect(x + 2f, y + 3f, width, height, new Color(0, 0, 0, selected ? 105 : 70));
            ui.Rect(x, y, width, height, fill);
            ui.Rect(x + 1f, y + 1f, width - 2f, Math.Max(2f, height * 0.28f), Lighten(fill, 0.12f));
            ui.Rect(x + 1f, y + height - 3f, width - 2f, 2f, Darken(fill, 0.20f));

            DrawButtonFrame(ui, x, y, width, height, theme, border, selected, hovered);

            if (!string.IsNullOrEmpty(label))
            {
                Color textColor = ResolveButtonTextColor(theme, enabled, selected);
                float textHeight = BitmapFont.LineHeight * scale;
                ui.Text(label, x + width * 0.5f, y + (height - textHeight) * 0.5f,
                    textColor, scale, UiTextAlign.Center);
            }
        }

        /// <summary>Resolves the button fill color for its current interaction state.</summary>
        private static Color ResolveButtonFill(UiWidgetTheme theme, bool enabled, bool selected, bool hovered)
        {
            if (!enabled)
            {
                return theme.ButtonDisabled;
            }

            if (selected)
            {
                return theme.ButtonSelected;
            }

            return hovered ? theme.ButtonHover : theme.ButtonFill;
        }

        /// <summary>Resolves the button border color for its current interaction state.</summary>
        private static Color ResolveButtonBorder(UiWidgetTheme theme, bool selected, bool hovered)
        {
            if (selected)
            {
                return theme.BorderBright;
            }

            return hovered ? theme.AccentSoft : theme.Border;
        }

        /// <summary>Resolves the button label color for its enabled and selection state.</summary>
        private static Color ResolveButtonTextColor(UiWidgetTheme theme, bool enabled, bool selected)
        {
            if (!enabled)
            {
                return theme.MutedText;
            }

            return selected ? theme.SelectedText : theme.Text;
        }

        /// <summary>Draws the shape-specific frame of a themed button.</summary>
        private static void DrawButtonFrame(UiBatch ui, float x, float y, float width, float height,
            UiWidgetTheme theme, Color border, bool selected, bool hovered)
        {
            switch (theme.Shape)
            {
                case UiWidgetShape.CutCorner:
                    DrawButtonCutCorners(ui, x, y, width, height, border, selected);
                    break;
                case UiWidgetShape.Pixel:
                    ui.Outline(x, y, width, height, 3f, border);
                    ui.Rect(x + 3f, y + 3f, 3f, 3f, border);
                    ui.Rect(x + width - 6f, y + 3f, 3f, 3f, border);
                    ui.Rect(x + 3f, y + height - 6f, 3f, 3f, border);
                    ui.Rect(x + width - 6f, y + height - 6f, 3f, 3f, border);
                    break;
                case UiWidgetShape.Ornate:
                    ui.Outline(x, y, width, height, 2f, border);
                    ui.Outline(x + 3f, y + 3f, width - 6f, height - 6f, 1f, WithAlpha(border, 140));
                    DrawDiamond(ui, x + 8f, y + height * 0.5f, 3f, selected || hovered ? theme.Accent : border);
                    DrawDiamond(ui, x + width - 8f, y + height * 0.5f, 3f, selected || hovered ? theme.Accent : border);
                    break;
                default:
                    ui.Outline(x, y, width, height, selected ? 2.5f : 1.5f, border);
                    if (selected)
                    {
                        ui.Rect(x + 4f, y + 4f, 3f, height - 8f, theme.Accent);
                        ui.Rect(x + width - 7f, y + 4f, 3f, height - 8f, theme.Accent);
                    }

                    break;
            }
        }

        /// <summary>Draws a themed horizontal slider with label, value readout, ticks and knob.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="x">Left.</param>
        /// <param name="y">Top.</param>
        /// <param name="width">Total width.</param>
        /// <param name="label">Localizable label.</param>
        /// <param name="value">Normalized value in 0..1.</param>
        /// <param name="valueText">Formatted value displayed at the right.</param>
        /// <param name="theme">Theme palette and shape.</param>
        /// <param name="focused">Highlights the control.</param>
        /// <param name="labelScale">Label scale (minimum 0.65).</param>
        public static void Slider(UiBatch ui, float x, float y, float width, string label, float value,
            string valueText, UiWidgetTheme theme, bool focused, float labelScale = 0.8f)
        {
            if (ui == null || theme == null || width <= 0f)
            {
                return;
            }

            float scale = Math.Max(0.65f, labelScale);
            float normalized = Math.Max(0f, Math.Min(1f, value));
            ui.Text(label ?? string.Empty, x, y, focused ? theme.SelectedText : theme.Text, scale);
            if (!string.IsNullOrEmpty(valueText))
            {
                ui.Text(valueText, x + width, y, theme.Accent, scale, UiTextAlign.Right);
            }

            float trackY = y + BitmapFont.LineHeight * scale + 8f;
            const float trackHeight = 10f;
            ui.Rect(x, trackY, width, trackHeight, theme.Track);
            ui.Rect(x + 1f, trackY + 1f, width - 2f, 2f, new Color(255, 255, 255, 18));

            float fillWidth = Math.Max(trackHeight, width * normalized);
            ui.Rect(x, trackY, fillWidth, trackHeight, focused ? theme.Accent : theme.AccentSoft);
            ui.Rect(x + 1f, trackY + 1f, Math.Max(0f, fillWidth - 2f), 2f, new Color(255, 255, 255, 56));

            for (int i = 1; i < 4; i++)
            {
                float tickX = x + width * i / 4f;
                ui.Rect(tickX, trackY - 2f, 1f, trackHeight + 4f, WithAlpha(theme.Border, 170));
            }

            float knobX = x + (width - 14f) * normalized;
            ui.Rect(knobX + 1f, trackY - 4f, 14f, 18f, new Color(0, 0, 0, 110));
            ui.Rect(knobX, trackY - 5f, 14f, 18f, focused ? theme.BorderBright : theme.Border);
            ui.Rect(knobX + 2f, trackY - 2f, 10f, 12f, theme.PanelRaised);
            ui.Rect(knobX + 4f, trackY + 1f, 6f, 5f, focused ? theme.Accent : theme.AccentSoft);
            ui.Outline(x, trackY, width, trackHeight, 1.5f,
                focused ? theme.BorderBright : WithAlpha(theme.Border, 210));
        }

        /// <summary>Draws a themed on/off toggle pill with label.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="x">Left.</param>
        /// <param name="y">Top.</param>
        /// <param name="width">Width.</param>
        /// <param name="height">Height.</param>
        /// <param name="label">Localizable label.</param>
        /// <param name="on">Current state.</param>
        /// <param name="focused">Highlights the control.</param>
        /// <param name="theme">Theme palette and shape.</param>
        /// <param name="textScale">Text scale (minimum 0.65).</param>
        public static void Toggle(UiBatch ui, float x, float y, float width, float height, string label,
            bool on, bool focused, UiWidgetTheme theme, float textScale = 0.8f)
        {
            if (ui == null || theme == null || width <= 0f || height <= 0f)
            {
                return;
            }

            float scale = Math.Max(0.65f, textScale);
            ui.Rect(x, y, width, height, Opaque(focused ? theme.ButtonHover : theme.ButtonFill));
            ui.Outline(x, y, width, height, focused ? 2f : 1f, focused ? theme.BorderBright : theme.Border);
            float textHeight = BitmapFont.LineHeight * scale;
            ui.Text(label ?? string.Empty, x + 12f, y + (height - textHeight) * 0.5f,
                theme.Text, scale);

            float switchW = 42f;
            float switchH = 18f;
            float sx = x + width - switchW - 12f;
            float sy = y + (height - switchH) * 0.5f;
            ui.Rect(sx, sy, switchW, switchH, on ? Darken(theme.Positive, 0.35f) : theme.Track);
            ui.Outline(sx, sy, switchW, switchH, 1.5f, on ? theme.Positive : theme.MutedText);
            float knobX = on ? sx + switchW - 16f : sx + 2f;
            ui.Rect(knobX, sy + 2f, 14f, switchH - 4f, on ? theme.Positive : theme.MutedText);
        }

        /// <summary>Draws a framed progress/stat bar with a glossy highlight and optional ticks.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="x">Left.</param>
        /// <param name="y">Top.</param>
        /// <param name="width">Width.</param>
        /// <param name="height">Height.</param>
        /// <param name="value">Normalized value in 0..1.</param>
        /// <param name="fill">Fill color.</param>
        /// <param name="theme">Theme palette and shape.</param>
        /// <param name="ticks">Number of internal tick dividers.</param>
        public static void ProgressBar(UiBatch ui, float x, float y, float width, float height, float value,
            Color fill, UiWidgetTheme theme, int ticks = 0)
        {
            if (ui == null || theme == null || width <= 0f || height <= 0f)
            {
                return;
            }

            float normalized = Math.Max(0f, Math.Min(1f, value));
            ui.Rect(x, y, width, height, theme.Track);
            float fillWidth = width * normalized;
            if (fillWidth > 0f)
            {
                ui.Rect(x, y, fillWidth, height, fill);
                ui.Rect(x + 1f, y + 1f, Math.Max(0f, fillWidth - 2f), Math.Max(1f, height * 0.32f),
                    new Color(255, 255, 255, 55));
                ui.Rect(x, y + height - Math.Max(1f, height * 0.25f), fillWidth,
                    Math.Max(1f, height * 0.25f), new Color(0, 0, 0, 42));
            }

            for (int i = 1; i <= ticks; i++)
            {
                float tx = x + width * i / (ticks + 1f);
                ui.Rect(tx, y + 1f, 1f, height - 2f, new Color(0, 0, 0, 75));
            }

            ui.Outline(x, y, width, height, 1.5f, WithAlpha(theme.Border, 235));
        }

        /// <summary>Draws a compact themed badge/chip for metadata such as level, tier or language.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="x">Left.</param>
        /// <param name="y">Top.</param>
        /// <param name="width">Width.</param>
        /// <param name="height">Height.</param>
        /// <param name="label">Localizable label.</param>
        /// <param name="theme">Theme palette and shape.</param>
        /// <param name="accent">Optional accent override; defaults to the theme accent.</param>
        /// <param name="textScale">Text scale (minimum 0.65).</param>
        public static void Chip(UiBatch ui, float x, float y, float width, float height, string label,
            UiWidgetTheme theme, Color? accent = null, float textScale = 0.75f)
        {
            if (ui == null || theme == null || width <= 0f || height <= 0f)
            {
                return;
            }

            float scale = Math.Max(0.65f, textScale);
            Color color = accent ?? theme.Accent;
            ui.Rect(x, y, width, height, Opaque(theme.PanelRaised));
            ui.Rect(x, y, 4f, height, color);
            ui.Outline(x, y, width, height, 1f, WithAlpha(color, 210));
            if (!string.IsNullOrEmpty(label))
            {
                float textHeight = BitmapFont.LineHeight * scale;
                ui.Text(label, x + 8f, y + (height - textHeight) * 0.5f, theme.Text, scale);
            }
        }

        /// <summary>Draws a dimmed scrim behind modal overlays so underlying HUD text cannot clash.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="width">Logical width.</param>
        /// <param name="height">Logical height.</param>
        /// <param name="alpha">Scrim alpha; defaults to a strong 210.</param>
        /// <param name="tint">Optional base tint; defaults to black.</param>
        public static void ModalScrim(UiBatch ui, float width, float height, int alpha = 210, Color? tint = null)
        {
            if (ui == null || width <= 0f || height <= 0f)
            {
                return;
            }

            Color baseColor = tint ?? new Color(0, 0, 0, 255);
            ui.Rect(0f, 0f, width, height,
                new Color(baseColor.R, baseColor.G, baseColor.B, Math.Max(0, Math.Min(255, alpha))));
        }

        /// <summary>
        /// Draws the cut corner panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="fill">The fill</param>
        /// <param name="border">The border</param>
        /// <param name="theme">The theme</param>
        private static void DrawCutCornerPanel(UiBatch ui, float x, float y, float width, float height,
            Color fill, Color border, UiWidgetTheme theme)
        {
            ui.Rect(x, y, width, height, fill);
            ui.Rect(x, y, width, 3f, Darken(fill, 0.18f));
            float cut = Math.Min(14f, Math.Min(width, height) * 0.15f);
            ui.Line(x, y, x + cut, y, 2f, border);
            ui.Line(x, y, x, y + cut, 2f, border);
            ui.Line(x + width - cut, y, x + width, y, 2f, border);
            ui.Line(x + width, y, x + width, y + cut, 2f, border);
            ui.Line(x, y + height - cut, x, y + height, 2f, border);
            ui.Line(x, y + height, x + cut, y + height, 2f, border);
            ui.Line(x + width - cut, y + height, x + width, y + height, 2f, border);
            ui.Line(x + width, y + height - cut, x + width, y + height, 2f, border);
            ui.Rect(x + cut + 4f, y + 1f, Math.Max(0f, width - cut * 2f - 8f), 1f, theme.AccentSoft);
        }

        /// <summary>
        /// Draws the beveled panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="fill">The fill</param>
        /// <param name="border">The border</param>
        /// <param name="theme">The theme</param>
        private static void DrawBeveledPanel(UiBatch ui, float x, float y, float width, float height,
            Color fill, Color border, UiWidgetTheme theme)
        {
            ui.Rect(x, y, width, height, fill);
            ui.Rect(x + 2f, y + 2f, width - 4f, height - 4f, Lighten(fill, 0.08f));
            ui.Rect(x + 2f, y + 2f, width - 4f, 3f, Lighten(fill, 0.22f));
            ui.Rect(x + 2f, y + height - 5f, width - 4f, 3f, Darken(fill, 0.24f));
            ui.Rect(x + 2f, y + 5f, 3f, height - 10f, Lighten(fill, 0.16f));
            ui.Rect(x + width - 5f, y + 5f, 3f, height - 10f, Darken(fill, 0.20f));
            ui.Outline(x, y, width, height, 2f, border);
            ui.Rect(x + 6f, y + 6f, 10f, 2f, theme.Accent);
        }

        /// <summary>
        /// Draws the pixel panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="fill">The fill</param>
        /// <param name="border">The border</param>
        /// <param name="theme">The theme</param>
        private static void DrawPixelPanel(UiBatch ui, float x, float y, float width, float height,
            Color fill, Color border, UiWidgetTheme theme)
        {
            ui.Rect(x, y, width, height, fill);
            ui.Outline(x, y, width, height, 3f, border);
            ui.Outline(x + 4f, y + 4f, Math.Max(0f, width - 8f), Math.Max(0f, height - 8f), 1f,
                WithAlpha(theme.AccentSoft, 130));
            ui.Rect(x + 3f, y + 3f, 4f, 4f, theme.Accent);
            ui.Rect(x + width - 7f, y + 3f, 4f, 4f, theme.Accent);
            ui.Rect(x + 3f, y + height - 7f, 4f, 4f, theme.Accent);
            ui.Rect(x + width - 7f, y + height - 7f, 4f, 4f, theme.Accent);
        }

        /// <summary>
        /// Draws the ornate panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="fill">The fill</param>
        /// <param name="border">The border</param>
        /// <param name="theme">The theme</param>
        private static void DrawOrnatePanel(UiBatch ui, float x, float y, float width, float height,
            Color fill, Color border, UiWidgetTheme theme)
        {
            ui.Rect(x, y, width, height, fill);
            ui.Rect(x + 4f, y + 4f, width - 8f, height - 8f, theme.PanelRaised);
            ui.Outline(x, y, width, height, 2f, border);
            ui.Outline(x + 5f, y + 5f, width - 10f, height - 10f, 1f, WithAlpha(border, 170));
            DrawDiamond(ui, x + 8f, y + 8f, 4f, theme.Accent);
            DrawDiamond(ui, x + width - 8f, y + 8f, 4f, theme.Accent);
            DrawDiamond(ui, x + 8f, y + height - 8f, 4f, theme.Accent);
            DrawDiamond(ui, x + width - 8f, y + height - 8f, 4f, theme.Accent);
        }

        /// <summary>
        /// Draws the button cut corners using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="border">The border</param>
        /// <param name="selected">The selected</param>
        private static void DrawButtonCutCorners(UiBatch ui, float x, float y, float width, float height,
            Color border, bool selected)
        {
            float cut = Math.Min(8f, height * 0.25f);
            ui.Line(x, y + cut, x + cut, y, 2f, border);
            ui.Line(x + width - cut, y, x + width, y + cut, 2f, border);
            ui.Line(x, y + height - cut, x + cut, y + height, 2f, border);
            ui.Line(x + width - cut, y + height, x + width, y + height - cut, 2f, border);
            ui.Rect(x + cut, y, width - cut * 2f, 2f, border);
            ui.Rect(x + cut, y + height - 2f, width - cut * 2f, 2f, border);
            if (selected)
            {
                ui.Rect(x + 4f, y + 4f, 3f, height - 8f, border);
            }
        }

        /// <summary>
        /// Draws the diamond using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <param name="color">The color</param>
        private static void DrawDiamond(UiBatch ui, float cx, float cy, float radius, Color color)
        {
            ui.Rect(cx - radius, cy - 1f, radius * 2f, 2f, color);
            ui.Rect(cx - 1f, cy - radius, 2f, radius * 2f, color);
            ui.Rect(cx - radius * 0.5f, cy - radius * 0.5f, radius, radius, color);
        }

        /// <summary>
        /// Opaques the color
        /// </summary>
        /// <param name="color">The color</param>
        /// <returns>The color</returns>
        private static Color Opaque(Color color)
        {
            return new Color((int) color.R, (int) color.G, (int) color.B, 255);
        }

        /// <summary>
        /// Adds the alpha using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color WithAlpha(Color color, int alpha)
        {
            return new Color((int) color.R, (int) color.G, (int) color.B, Math.Max(0, Math.Min(255, alpha)));
        }

        /// <summary>
        /// Lightens the color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="amount">The amount</param>
        /// <returns>The color</returns>
        private static Color Lighten(Color color, float amount)
        {
            float t = Math.Max(0f, Math.Min(1f, amount));
            return new Color(
                color.R + (int) ((255 - color.R) * t),
                color.G + (int) ((255 - color.G) * t),
                color.B + (int) ((255 - color.B) * t),
                color.A);
        }

        /// <summary>
        /// Darkens the color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="amount">The amount</param>
        /// <returns>The color</returns>
        private static Color Darken(Color color, float amount)
        {
            float t = Math.Max(0f, Math.Min(1f, amount));
            return new Color(
                (int) (color.R * (1f - t)),
                (int) (color.G * (1f - t)),
                (int) (color.B * (1f - t)),
                color.A);
        }
    }
}
