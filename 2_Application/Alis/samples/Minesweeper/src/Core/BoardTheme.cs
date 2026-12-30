// --------------------------------------------------------------------------
//  File:BoardTheme.cs
//  Alis: MINESWEEPER EVOLUTION - six complete visual themes and readable number colors
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Minesweeper
{
    /// <summary>
    /// The minesweeper palette class
    /// </summary>
    public sealed class MinesweeperPalette
    {
        /// <summary>
        /// The theme
        /// </summary>
        public VisualTheme Theme;
        /// <summary>
        /// The empty
        /// </summary>
        public string Key = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string BackgroundImage = string.Empty;
        /// <summary>
        /// The accent soft
        /// </summary>
        public Rgba BackgroundTop, BackgroundBottom, Panel, PanelRaised, Border, Accent, AccentSoft;
        /// <summary>
        /// The warning
        /// </summary>
        public Rgba Text, MutedText, SelectedText, Danger, Success, Warning;
        /// <summary>
        /// The exploded
        /// </summary>
        public Rgba Hidden, HiddenHi, HiddenLo, Revealed, RevealedAlt, Frame, Flag, Question, Mine, Exploded;
        /// <summary>
        /// The rgba
        /// </summary>
        public Rgba[] Numbers = new Rgba[9];
    }

    /// <summary>
    /// The board themes class
    /// </summary>
    public static class BoardThemes
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly MinesweeperPalette[] Palettes = Build();

        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<MinesweeperPalette> All => Palettes;

        /// <summary>
        /// Gets the theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The minesweeper palette</returns>
        public static MinesweeperPalette Get(VisualTheme theme)
        {
            for (int i = 0; i < Palettes.Length; i++) if (Palettes[i].Theme == theme) return Palettes[i];
            return Palettes[0];
        }

        /// <summary>
        /// Nexts the theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The visual theme</returns>
        public static VisualTheme Next(VisualTheme theme) => (VisualTheme)(((int)theme + 1) % Palettes.Length);
        /// <summary>
        /// Previouses the theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The visual theme</returns>
        public static VisualTheme Previous(VisualTheme theme) => (VisualTheme)(((int)theme + Palettes.Length - 1) % Palettes.Length);

        /// <summary>
        /// Makes the theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <param name="key">The key</param>
        /// <param name="name">The name</param>
        /// <param name="description">The description</param>
        /// <param name="bgTop">The bg top</param>
        /// <param name="bgBottom">The bg bottom</param>
        /// <param name="panel">The panel</param>
        /// <param name="panelRaised">The panel raised</param>
        /// <param name="border">The border</param>
        /// <param name="accent">The accent</param>
        /// <param name="accentSoft">The accent soft</param>
        /// <param name="text">The text</param>
        /// <param name="muted">The muted</param>
        /// <param name="selected">The selected</param>
        /// <param name="danger">The danger</param>
        /// <param name="success">The success</param>
        /// <param name="warning">The warning</param>
        /// <param name="hidden">The hidden</param>
        /// <param name="hiddenHi">The hidden hi</param>
        /// <param name="hiddenLo">The hidden lo</param>
        /// <param name="revealed">The revealed</param>
        /// <param name="revealedAlt">The revealed alt</param>
        /// <param name="frame">The frame</param>
        /// <param name="flag">The flag</param>
        /// <param name="question">The question</param>
        /// <param name="mine">The mine</param>
        /// <param name="exploded">The exploded</param>
        /// <param name="numbers">The numbers</param>
        /// <returns>The minesweeper palette</returns>
        private static MinesweeperPalette Make(VisualTheme theme, string key, string name, string description,
            Rgba bgTop, Rgba bgBottom, Rgba panel, Rgba panelRaised, Rgba border, Rgba accent, Rgba accentSoft,
            Rgba text, Rgba muted, Rgba selected, Rgba danger, Rgba success, Rgba warning,
            Rgba hidden, Rgba hiddenHi, Rgba hiddenLo, Rgba revealed, Rgba revealedAlt, Rgba frame,
            Rgba flag, Rgba question, Rgba mine, Rgba exploded, Rgba[] numbers)
        {
            return new MinesweeperPalette
            {
                Theme = theme, Key = key, Name = name, Description = description, BackgroundImage = "Backgrounds/bg_" + key + ".bmp",
                BackgroundTop = bgTop, BackgroundBottom = bgBottom, Panel = panel, PanelRaised = panelRaised, Border = border,
                Accent = accent, AccentSoft = accentSoft, Text = text, MutedText = muted, SelectedText = selected, Danger = danger,
                Success = success, Warning = warning, Hidden = hidden, HiddenHi = hiddenHi, HiddenLo = hiddenLo, Revealed = revealed,
                RevealedAlt = revealedAlt, Frame = frame, Flag = flag, Question = question, Mine = mine, Exploded = exploded, Numbers = numbers
            };
        }

        /// <summary>
        /// Numberses the values
        /// </summary>
        /// <param name="values">The values</param>
        /// <returns>The result</returns>
        private static Rgba[] Numbers(int[] values)
        {
            // values are packed RGB triplets: r,g,b per number 1..8.
            Rgba[] result = new Rgba[9];
            for (int n = 1; n <= 8; n++)
            {
                int i = (n - 1) * 3;
                result[n] = new Rgba(values[i], values[i + 1], values[i + 2]);
            }
            return result;
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The minesweeper palette array</returns>
        private static MinesweeperPalette[] Build()
        {
            return new[]
            {
                Make(VisualTheme.Classic, "classic", "Classic", "Traditional raised tiles, warm paper-like revealed cells and classic digit colors.",
                    new Rgba(86, 108, 138), new Rgba(38, 56, 84), new Rgba(212, 210, 202), new Rgba(224, 222, 214), new Rgba(70, 76, 88),
                    new Rgba(196, 62, 52), new Rgba(48, 100, 176), new Rgba(28, 30, 38), new Rgba(92, 96, 108), new Rgba(255, 250, 238),
                    new Rgba(206, 48, 44), new Rgba(34, 132, 68), new Rgba(224, 162, 40),
                    new Rgba(188, 190, 186), new Rgba(238, 238, 234), new Rgba(112, 116, 112), new Rgba(204, 200, 190), new Rgba(190, 186, 176), new Rgba(50, 54, 60),
                    new Rgba(210, 50, 44), new Rgba(30, 70, 160), new Rgba(28, 30, 36), new Rgba(230, 74, 46),
                    Numbers(new[] { 30, 82, 214, 24, 124, 54, 206, 52, 46, 24, 38, 140, 124, 24, 34, 20, 132, 138, 34, 34, 40, 92, 96, 104 })),
                Make(VisualTheme.Modern, "modern", "Modern", "Minimal flat slate tiles with a calm navy palette and bright accents.",
                    new Rgba(30, 38, 56), new Rgba(10, 16, 28), new Rgba(20, 28, 44), new Rgba(28, 38, 58), new Rgba(62, 84, 118),
                    new Rgba(86, 180, 255), new Rgba(255, 96, 118), new Rgba(228, 236, 248), new Rgba(136, 152, 178), new Rgba(255, 248, 232),
                    new Rgba(255, 92, 108), new Rgba(86, 222, 158), new Rgba(255, 192, 82),
                    new Rgba(52, 66, 94), new Rgba(94, 114, 152), new Rgba(24, 32, 50), new Rgba(20, 28, 44), new Rgba(26, 36, 54), new Rgba(118, 158, 220),
                    new Rgba(255, 96, 118), new Rgba(255, 192, 82), new Rgba(236, 242, 255), new Rgba(255, 92, 80),
                    Numbers(new[] { 98, 182, 255, 98, 224, 158, 255, 110, 124, 140, 160, 255, 255, 114, 154, 86, 224, 222, 236, 238, 252, 160, 172, 194 })),
                Make(VisualTheme.Dark, "dark", "Dark", "Deep charcoal surfaces with violet highlights for low-light play.",
                    new Rgba(26, 26, 34), new Rgba(8, 8, 14), new Rgba(16, 16, 24), new Rgba(24, 24, 36), new Rgba(74, 76, 104),
                    new Rgba(168, 142, 255), new Rgba(104, 198, 255), new Rgba(224, 226, 242), new Rgba(140, 142, 168), new Rgba(232, 224, 255),
                    new Rgba(255, 82, 108), new Rgba(96, 214, 150), new Rgba(255, 192, 94),
                    new Rgba(48, 50, 66), new Rgba(82, 86, 114), new Rgba(24, 24, 34), new Rgba(14, 14, 22), new Rgba(20, 20, 30), new Rgba(74, 76, 104),
                    new Rgba(255, 82, 108), new Rgba(104, 198, 255), new Rgba(222, 226, 248), new Rgba(255, 78, 62),
                    Numbers(new[] { 112, 164, 255, 112, 214, 152, 255, 104, 120, 150, 132, 255, 255, 116, 140, 92, 212, 224, 224, 228, 244, 150, 156, 178 })),
                Make(VisualTheme.Neon, "neon", "Neon", "Electric cyan and magenta glows on a dark violet arcade grid.",
                    new Rgba(22, 10, 46), new Rgba(6, 4, 18), new Rgba(10, 8, 26), new Rgba(20, 14, 44), new Rgba(72, 238, 255),
                    new Rgba(255, 62, 194), new Rgba(84, 246, 255), new Rgba(240, 236, 255), new Rgba(156, 132, 198), new Rgba(255, 250, 255),
                    new Rgba(255, 62, 146), new Rgba(72, 246, 178), new Rgba(255, 224, 80),
                    new Rgba(44, 22, 92), new Rgba(116, 64, 230), new Rgba(20, 10, 42), new Rgba(10, 8, 26), new Rgba(14, 12, 36), new Rgba(72, 238, 255),
                    new Rgba(255, 66, 162), new Rgba(255, 224, 80), new Rgba(84, 246, 255), new Rgba(255, 72, 92),
                    Numbers(new[] { 84, 214, 255, 92, 255, 168, 255, 78, 138, 126, 148, 255, 255, 96, 214, 92, 248, 238, 240, 242, 255, 176, 188, 220 })),
                Make(VisualTheme.Retro, "retro", "Retro", "Classic green-phosphor terminal styling with chunky raised keys.",
                    new Rgba(46, 64, 48), new Rgba(16, 24, 18), new Rgba(24, 34, 26), new Rgba(34, 46, 36), new Rgba(74, 96, 74),
                    new Rgba(230, 190, 70), new Rgba(130, 214, 142), new Rgba(226, 238, 214), new Rgba(140, 162, 140), new Rgba(255, 248, 208),
                    new Rgba(226, 86, 66), new Rgba(120, 214, 124), new Rgba(234, 188, 74),
                    new Rgba(138, 148, 126), new Rgba(206, 216, 190), new Rgba(68, 78, 62), new Rgba(168, 174, 148), new Rgba(158, 164, 138), new Rgba(24, 30, 24),
                    new Rgba(214, 68, 48), new Rgba(44, 104, 88), new Rgba(22, 24, 20), new Rgba(226, 86, 42),
                    Numbers(new[] { 34, 60, 148, 28, 112, 48, 168, 46, 36, 30, 38, 120, 112, 32, 40, 20, 104, 92, 26, 28, 24, 76, 82, 74 })),
                Make(VisualTheme.HighContrast, "highcontrast", "High Contrast", "Maximum-contrast black background, vivid digits and bold symbol shapes.",
                    new Rgba(0, 0, 0), new Rgba(0, 0, 0), new Rgba(6, 8, 12), new Rgba(18, 22, 30), new Rgba(255, 255, 255),
                    new Rgba(255, 230, 0), new Rgba(0, 230, 255), new Rgba(255, 255, 255), new Rgba(210, 214, 224), new Rgba(255, 255, 0),
                    new Rgba(255, 90, 90), new Rgba(0, 255, 150), new Rgba(255, 224, 0),
                    new Rgba(30, 36, 46), new Rgba(255, 255, 255), new Rgba(10, 12, 16), new Rgba(0, 0, 0), new Rgba(10, 12, 16), new Rgba(255, 255, 255),
                    new Rgba(255, 70, 70), new Rgba(0, 230, 255), new Rgba(255, 255, 255), new Rgba(255, 120, 0),
                    Numbers(new[] { 96, 184, 255, 84, 255, 132, 255, 92, 92, 190, 132, 255, 255, 122, 200, 0, 240, 230, 255, 255, 255, 206, 214, 226 }))
            };
        }
    }
}
