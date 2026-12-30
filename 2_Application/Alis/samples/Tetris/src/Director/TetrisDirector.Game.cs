// --------------------------------------------------------------------------
//  File:TetrisDirector.Game.cs
//  Alis: TETRIS BLOCK MASTER - board, blocks, HUD, overlays, particles and themed previews
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Tetris
{
    /// <summary>
    /// The tetris director class
    /// </summary>
    public sealed partial class TetrisDirector
    {
        /// <summary>
        /// The theme palette class
        /// </summary>
        private sealed class ThemePalette
        {
            /// <summary>
            /// The button disabled
            /// </summary>
            public Rgba PanelFill, PanelRaised, Border, BorderBright, Accent, AccentSoft, ButtonFill, ButtonHover, ButtonSelected, ButtonDisabled;
            /// <summary>
            /// The backdrop
            /// </summary>
            public Rgba Text, MutedText, SelectedText, Track, Positive, Negative, BoardBg, BoardGrid, BoardFrame, Backdrop;
            /// <summary>
            /// The pieces
            /// </summary>
            public Rgba[] Pieces;
            /// <summary>
            /// The high contrast
            /// </summary>
            public bool HighContrast;
        }

        /// <summary>
        /// Rs the rgb
        /// </summary>
        /// <param name="rgb">The rgb</param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The rgba</returns>
        private static Rgba R(int rgb, int alpha = 255)
        {
            return new Rgba((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255, alpha);
        }

        /// <summary>
        /// Ps the colors
        /// </summary>
        /// <param name="colors">The colors</param>
        /// <returns>The pieces</returns>
        private static Rgba[] P(params int[] colors)
        {
            Rgba[] pieces = new Rgba[7];
            for (int i = 0; i < 7; i++) pieces[i] = R(colors[i % colors.Length]);
            return pieces;
        }

        /// <summary>
        /// The 
        /// </summary>
        private static readonly ThemePalette ClassicPalette = new ThemePalette
        {
            PanelFill = R(0x060C24, 246), PanelRaised = R(0x0A1436, 248), Border = R(0x2C56C4), BorderBright = R(0x54A6FF),
            Accent = R(0xFFDC46), AccentSoft = R(0x56D6FF), ButtonFill = R(0x0C1842, 248), ButtonHover = R(0x162E74, 250),
            ButtonSelected = R(0x283E94, 252), ButtonDisabled = R(0x070916, 228), Text = R(0xF0F4FF), MutedText = R(0x92A4CE),
            SelectedText = R(0xFFF6B4), Track = R(0x02030A), Positive = R(0x66E89E), Negative = R(0xFF5C6E),
            BoardBg = R(0x020512), BoardGrid = R(0x2A4A94), BoardFrame = R(0x3668E8), Backdrop = R(0x000208),
            Pieces = P(0x22D4FC, 0xFAD02E, 0xAA58F6, 0x46D66E, 0xF4424E, 0x3A70F6, 0xFC8C2A)
        };

        /// <summary>
        /// The 
        /// </summary>
        private static readonly ThemePalette ModernPalette = new ThemePalette
        {
            PanelFill = R(0x0E1218, 246), PanelRaised = R(0x161C24, 248), Border = R(0x3A4858), BorderBright = R(0x60DCC6),
            Accent = R(0x60DCC6), AccentSoft = R(0xF4A25C), ButtonFill = R(0x1A222C, 248), ButtonHover = R(0x263440, 250),
            ButtonSelected = R(0x2C484C, 252), ButtonDisabled = R(0x0A0D12, 228), Text = R(0xF2F6FA), MutedText = R(0x98A6B6),
            SelectedText = R(0xFFE6C2), Track = R(0x06080C), Positive = R(0x6EE2A0), Negative = R(0xFF6674),
            BoardBg = R(0x080B10), BoardGrid = R(0x2E3A48), BoardFrame = R(0x50647A), Backdrop = R(0x020306),
            Pieces = P(0x2ED8E6, 0xF5C84C, 0xA675F8, 0x4FD27A, 0xF25560, 0x4C84F4, 0xFA913E)
        };

        /// <summary>
        /// The 
        /// </summary>
        private static readonly ThemePalette NeonPalette = new ThemePalette
        {
            PanelFill = R(0x0E0622, 246), PanelRaised = R(0x180A36, 248), Border = R(0x702CC8), BorderBright = R(0xFF48D6),
            Accent = R(0xFF4EDC), AccentSoft = R(0x38ECFF), ButtonFill = R(0x1E0C3E, 248), ButtonHover = R(0x361266, 250),
            ButtonSelected = R(0x561C8C, 252), ButtonDisabled = R(0x0A0418, 228), Text = R(0xF6EEFF), MutedText = R(0xB29CDE),
            SelectedText = R(0xFFFFC8), Track = R(0x050210), Positive = R(0x56FFB2), Negative = R(0xFF4A78),
            BoardBg = R(0x050210), BoardGrid = R(0x502898), BoardFrame = R(0x9A44F0), Backdrop = R(0x04010C),
            Pieces = P(0x14F1FF, 0xFFE94A, 0xD65CFF, 0x3DFF84, 0xFF3D6E, 0x3D7BFF, 0xFF8A2B)
        };

        /// <summary>
        /// The 
        /// </summary>
        private static readonly ThemePalette RetroPalette = new ThemePalette
        {
            PanelFill = R(0x0C160E, 246), PanelRaised = R(0x142216, 248), Border = R(0x38582E), BorderBright = R(0x8ED662),
            Accent = R(0xF0D060), AccentSoft = R(0x8ED662), ButtonFill = R(0x182A1A, 248), ButtonHover = R(0x243E26, 250),
            ButtonSelected = R(0x40562A, 252), ButtonDisabled = R(0x08100A, 228), Text = R(0xECECCC), MutedText = R(0x98A47C),
            SelectedText = R(0xFFF2A8), Track = R(0x040A06), Positive = R(0x8ED662), Negative = R(0xE26650),
            BoardBg = R(0x060C08), BoardGrid = R(0x2C442C), BoardFrame = R(0x568C4A), Backdrop = R(0x020604),
            Pieces = P(0x3CB8C8, 0xD8B040, 0x9A60C8, 0x4CB060, 0xD05050, 0x4870C0, 0xD87838)
        };

        /// <summary>
        /// The 
        /// </summary>
        private static readonly ThemePalette MinimalPalette = new ThemePalette
        {
            PanelFill = R(0x121214, 246), PanelRaised = R(0x1C1C20, 248), Border = R(0x3E3E44), BorderBright = R(0xECECEC),
            Accent = R(0xF5F5F5), AccentSoft = R(0xB0B0B6), ButtonFill = R(0x1E1E22, 248), ButtonHover = R(0x303036, 250),
            ButtonSelected = R(0x484850, 252), ButtonDisabled = R(0x0C0C0E, 228), Text = R(0xF4F4F6), MutedText = R(0x96969C),
            SelectedText = R(0xFFFFFF), Track = R(0x060608), Positive = R(0xA0E0B8), Negative = R(0xF48086),
            BoardBg = R(0x0A0A0C), BoardGrid = R(0x2E2E34), BoardFrame = R(0x5A5A62), Backdrop = R(0x020203),
            Pieces = P(0x6EC6E8, 0xE8D070, 0xB48AE0, 0x78D094, 0xE87A82, 0x7A9AE8, 0xE8A06E)
        };

        /// <summary>
        /// The 
        /// </summary>
        private static readonly ThemePalette HighContrastPalette = new ThemePalette
        {
            PanelFill = R(0x000000, 250), PanelRaised = R(0x0A0A0A, 250), Border = R(0xFFFFFF), BorderBright = R(0xFFFF00),
            Accent = R(0xFFFF00), AccentSoft = R(0x00FFFF), ButtonFill = R(0x000000, 250), ButtonHover = R(0x282828, 252),
            ButtonSelected = R(0x464600, 252), ButtonDisabled = R(0x050505, 230), Text = R(0xFFFFFF), MutedText = R(0xDCDCDC),
            SelectedText = R(0xFFFF80), Track = R(0x000000), Positive = R(0x00FF80), Negative = R(0xFF4040),
            BoardBg = R(0x000000), BoardGrid = R(0x6E6E6E), BoardFrame = R(0xFFFFFF), Backdrop = R(0x000000), HighContrast = true,
            Pieces = P(0x00FFFF, 0xFFFF00, 0xFF00FF, 0x00FF66, 0xFF2020, 0x3388FF, 0xFF8800)
        };

        /// <summary>
        /// The demo rows
        /// </summary>
        private static readonly string[] DemoRows =
        {
            "..........", "..........", "..........", "..........", "..........", "..........", "..........",
            "..........", "..........", "..........", "..........", "..........", "..........", "..........",
            ".....TT...", ".....T....", "..JJ.TT...", "..J..TT...", ".JJJ..SS..", "Z.I...OOLL"
        };

        /// <summary>
        /// The block offset
        /// </summary>
        private readonly BlockOffset[] _ghostBuffer = new BlockOffset[4];
        /// <summary>
        /// The theme cache
        /// </summary>
        private UiWidgetTheme _themeCache;
        /// <summary>
        /// The theme cache id
        /// </summary>
        private int _themeCacheId = -1;

        /// <summary>
        /// Gets the value of the palette
        /// </summary>
        private ThemePalette Palette
        {
            get
            {
                switch (_config.Settings.Theme)
                {
                    case VisualTheme.Modern: return ModernPalette;
                    case VisualTheme.Neon: return NeonPalette;
                    case VisualTheme.Retro: return RetroPalette;
                    case VisualTheme.Minimal: return MinimalPalette;
                    case VisualTheme.HighContrast: return HighContrastPalette;
                    default: return ClassicPalette;
                }
            }
        }

        /// <summary>
        /// Gets the value of the theme
        /// </summary>
        private UiWidgetTheme Theme
        {
            get
            {
                int id = (int)_config.Settings.Theme;
                if (_themeCache == null || _themeCacheId != id)
                {
                    _themeCache = BuildWidgetTheme(Palette);
                    _themeCacheId = id;
                }
                return _themeCache;
            }
        }

        /// <summary>
        /// Cols the c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color Col(Rgba c, int alpha = 255)
        {
            return new Color((int)c.R, (int)c.G, (int)c.B, alpha);
        }

        /// <summary>
        /// Cols the a using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color ColA(Rgba c, float alpha)
        {
            return new Color((int)c.R, (int)c.G, (int)c.B, Math.Max(0, Math.Min(255, (int)Math.Round(alpha * 255f))));
        }

        /// <summary>
        /// Builds the widget theme using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The ui widget theme</returns>
        private static UiWidgetTheme BuildWidgetTheme(ThemePalette p)
        {
            return new UiWidgetTheme
            {
                Shape = UiWidgetShape.CutCorner,
                PanelFill = Col(p.PanelFill, 246), PanelRaised = Col(p.PanelRaised, 248),
                Border = Col(p.Border), BorderBright = Col(p.BorderBright),
                Accent = Col(p.Accent), AccentSoft = Col(p.AccentSoft),
                ButtonFill = Col(p.ButtonFill, 248), ButtonHover = Col(p.ButtonHover, 250),
                ButtonSelected = Col(p.ButtonSelected, 252), ButtonDisabled = Col(p.ButtonDisabled, 228),
                Text = Col(p.Text), MutedText = Col(p.MutedText), SelectedText = Col(p.SelectedText),
                Track = Col(p.Track), Positive = Col(p.Positive), Negative = Col(p.Negative)
            };
        }

        /// <summary>
        /// Resolves the piece color using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The rgba</returns>
        private Rgba ResolvePieceColor(int index)
        {
            if (index < 0 || index >= 7) index = 0;
            int[] overrides = _config.Settings.PieceColorOverrides;
            if (overrides != null && index < overrides.Length && overrides[index] >= 0) return R(overrides[index] & 0xFFFFFF);
            Rgba[] pieces = Palette.Pieces;
            return pieces != null && index < pieces.Length ? pieces[index] : R(0xFFFFFF);
        }

        /// <summary>
        /// Scales the color using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="mul">The mul</param>
        /// <param name="add">The add</param>
        /// <returns>The rgba</returns>
        private static Rgba ScaleColor(Rgba c, float mul, float add = 0f)
        {
            return new Rgba(
                (int)Math.Max(0f, Math.Min(255f, c.R * mul + add)),
                (int)Math.Max(0f, Math.Min(255f, c.G * mul + add)),
                (int)Math.Max(0f, Math.Min(255f, c.B * mul + add)),
                c.A);
        }

        /// <summary>
        /// Mixes the color using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="t">The </param>
        /// <returns>The rgba</returns>
        private static Rgba MixColor(Rgba a, Rgba b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return new Rgba(
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t),
                (int)Math.Round(a.A + (b.A - a.A) * t));
        }

        /// <summary>
        /// Ises the light using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The bool</returns>
        private static bool IsLight(Rgba c)
        {
            return 0.299f * c.R + 0.587f * c.G + 0.114f * c.B > 150f;
        }

        /// <summary>
        /// Boards the metrics using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="tile">The tile</param>
        private void BoardMetrics(out float x, out float y, out float tile)
        {
            int size = _config.Settings.BoardSize;
            tile = size == 0 ? 27f : size == 2 ? 31f : 29f;
            float bw = TetrisBoard.Width * tile;
            float bh = TetrisBoard.VisibleHeight * tile;
            x = (DesignW - bw) * 0.5f;
            y = 64f + (628f - bh) * 0.5f;
        }

        // ------------------------------------------------------------------
        //  Block and board rendering
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the block using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="color">The color</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="ghost">The ghost</param>
        /// <param name="glow">The glow</param>
        /// <param name="style">The style</param>
        private void DrawBlock(UiBatch ui, float x, float y, float size, Rgba color, float alpha = 1f, bool ghost = false, bool glow = false, BlockStyle style = BlockStyle.Beveled)
        {
            float a = Math.Max(0f, Math.Min(1f, alpha));
            if (a <= 0.01f) return;
            if (ghost)
            {
                float inset = Math.Max(1.2f, size * 0.08f);
                ui.Rect(x + inset, y + inset, size - inset * 2f, size - inset * 2f, ColA(color, a * 0.16f));
                ui.Outline(x + inset, y + inset, size - inset * 2f, size - inset * 2f, Math.Max(1.4f, size * 0.08f), ColA(color, a * 0.92f));
                ui.Line(x + inset + 2f, y + inset + 2f, x + size - inset - 2f, y + inset + 2f, 1f, ColA(color, a * 0.35f));
                return;
            }
            Rgba light = ScaleColor(color, 1.18f, 34f);
            Rgba dark = ScaleColor(color, 0.52f, 0f);
            Color darkCol = ColA(dark, a);
            Color baseCol = ColA(color, a);
            Color lightCol = ColA(light, a);
            float insetPx = Math.Max(1.2f, size * 0.06f);

            if (glow || style == BlockStyle.Glow)
            {
                ui.Rect(x - 2f, y - 2f, size + 4f, size + 4f, ColA(color, a * 0.22f));
                ui.Outline(x - 1f, y - 1f, size + 2f, size + 2f, 1.5f, ColA(light, a * 0.45f));
            }
            ui.Rect(x + 1.5f, y + 2.5f, size - 1.5f, size - 1.5f, new Color(0, 0, 0, (int)(95 * a)));

            if (style == BlockStyle.Flat)
            {
                ui.Rect(x, y, size, size, ColA(color, a * 0.96f));
                ui.Outline(x, y, size, size, Math.Max(1.2f, size * 0.065f), darkCol);
                ui.Rect(x + insetPx, y + insetPx, size - insetPx * 2f, Math.Max(2f, size * 0.11f), new Color(255, 255, 255, (int)(42 * a)));
            }
            else
            {
                ui.Rect(x, y, size, size, darkCol);
                ui.Rect(x + insetPx, y + insetPx, size - insetPx * 2f, size * 0.56f, lightCol);
                ui.Rect(x + insetPx, y + insetPx, size - insetPx * 2f, size - insetPx * 2f, ColA(color, a * 0.55f));
                float thick = Math.Max(1.4f, size * 0.075f);
                ui.Line(x + insetPx, y + insetPx, x + size - insetPx, y + insetPx, thick, ColA(light, a * 0.95f));
                ui.Line(x + insetPx, y + insetPx, x + insetPx, y + size - insetPx, Math.Max(1f, thick * 0.8f), ColA(light, a * 0.6f));
                ui.Line(x + insetPx, y + size - insetPx, x + size - insetPx, y + size - insetPx, thick, ColA(dark, a * 0.96f));
                ui.Line(x + size - insetPx, y + insetPx, x + size - insetPx, y + size - insetPx, Math.Max(1f, thick * 0.8f), ColA(dark, a * 0.65f));
                ui.Outline(x, y, size, size, Math.Max(1.2f, size * 0.06f), ColA(dark, a * 0.95f));
                ui.Rect(x + size * 0.22f, y + size * 0.20f, size * 0.28f, Math.Max(2f, size * 0.10f), new Color(255, 255, 255, (int)(105 * a)));
                if (style == BlockStyle.Glow)
                {
                    ui.Outline(x + size * 0.16f, y + size * 0.16f, size * 0.68f, size * 0.68f, 1f, ColA(light, a * 0.38f));
                }
            }
        }

        /// <summary>
        /// Draws the game screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameScreen(UiBatch ui)
        {
            if (_game == null) { GoToScreen(TetrisScreen.MainMenu); return; }
            DrawBoard(ui);
            DrawTopBar(ui);
            DrawLeftPanel(ui);
            DrawRightPanel(ui);
            if (_toastTimer <= 0f) DrawFooter(ui);
        }

        /// <summary>
        /// Draws the board using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBoard(UiBatch ui)
        {
            ThemePalette p = Palette;
            BoardMetrics(out float bx, out float by, out float tile);
            float w = TetrisBoard.Width * tile;
            float h = TetrisBoard.VisibleHeight * tile;
            float shake = _boardShake;
            if (shake > 0f)
            {
                bx += (float)Math.Sin(_time * 77.0) * shake;
                by += (float)Math.Cos(_time * 63.0) * shake * 0.7f;
            }
            bool highContrast = p.HighContrast;

            // Ambient glow behind the well.
            ui.Rect(bx - 16f, by - 16f, w + 32f, h + 32f, new Color(0, 0, 0, 120));
            ui.Panel(bx - 8f, by - 8f, w + 16f, h + 16f, Col(highContrast ? p.BoardBg : p.PanelFill, 252), Col(p.BoardFrame), highContrast ? 3.5f : 3f);
            ui.Rect(bx, by, w, h, Col(p.BoardBg));
            ui.Rect(bx, by, w, h * 0.10f, ColA(p.BoardGrid, 0.16f));
            ui.Rect(bx, by + h * 0.90f, w, h * 0.10f, ColA(p.BoardGrid, 0.12f));

            if (_config.Settings.ShowGrid)
            {
                for (int x = 1; x < TetrisBoard.Width; x++)
                    ui.Line(bx + x * tile, by, bx + x * tile, by + h, 1f, ColA(p.BoardGrid, highContrast ? 0.58f : 0.42f));
                for (int y = 1; y < TetrisBoard.VisibleHeight; y++)
                    ui.Line(bx, by + y * tile, bx + w, by + y * tile, 1f, ColA(p.BoardGrid, highContrast ? 0.58f : 0.42f));
            }

            // Ghost piece before the solid stack.
            if (_game.State == TetrisGameState.Playing && _game.Options.GhostEnabled && _game.Current != null)
            {
                if (_game.GetGhostBlocks(_ghostBuffer))
                {
                    float ghostAlpha = (float)Math.Max(0.10, Math.Min(0.85, _game.Options.GhostOpacity));
                    for (int i = 0; i < 4; i++)
                    {
                        int row = _ghostBuffer[i].Y;
                        int col = _ghostBuffer[i].X;
                        if (row < TetrisBoard.HiddenRows || row >= TetrisBoard.TotalHeight) continue;
                        if (col < 0 || col >= TetrisBoard.Width) continue;
                        DrawBlock(ui, bx + col * tile, by + (row - TetrisBoard.HiddenRows) * tile, tile, ResolvePieceColor((int)_game.Current.Type), ghostAlpha, true, false, _config.Settings.BlockStyle);
                    }
                }
            }

            // Locked matrix (visible rows only).
            for (int row = TetrisBoard.HiddenRows; row < TetrisBoard.TotalHeight; row++)
            {
                for (int col = 0; col < TetrisBoard.Width; col++)
                {
                    BoardCell cell = _game.Board.CellAt(col, row);
                    if (cell == null || !cell.Occupied) continue;
                    DrawBlock(ui, bx + col * tile, by + (row - TetrisBoard.HiddenRows) * tile, tile, ResolvePieceColor((int)cell.Type), 1f, false, false, _config.Settings.BlockStyle);
                }
            }

            // Active piece.
            if (_game.Current != null && _game.State != TetrisGameState.GameOver)
            {
                Tetromino.GetAbsoluteBlocks(_game.Current.Type, _game.Current.Rotation, _game.Current.X, _game.Current.Y, _ghostBuffer);
                for (int i = 0; i < 4; i++)
                {
                    int row = _ghostBuffer[i].Y;
                    int col = _ghostBuffer[i].X;
                    if (row < TetrisBoard.HiddenRows || row >= TetrisBoard.TotalHeight) continue;
                    if (col < 0 || col >= TetrisBoard.Width) continue;
                    DrawBlock(ui, bx + col * tile, by + (row - TetrisBoard.HiddenRows) * tile, tile, ResolvePieceColor((int)_game.Current.Type), 1f, false, _config.Settings.BlockStyle == BlockStyle.Glow, _config.Settings.BlockStyle);
                }
            }

            // Hard-drop trails.
            for (int i = 0; i < _dropTrails.Count; i++)
            {
                DropTrail trail = _dropTrails[i];
                float a = Math.Max(0f, Math.Min(1f, trail.Life / Math.Max(0.01f, trail.MaxLife)));
                float height = Math.Max(0f, trail.YEnd - trail.YStart);
                if (height <= 0f) continue;
                ui.Rect(trail.X - tile * 0.20f, trail.YStart, tile * 0.40f, height, ColA(trail.Color, a * 0.25f));
                ui.Rect(trail.X - 1.5f, trail.YStart, 3f, height, ColA(trail.Color, a * 0.65f));
            }

            // Line-clear flash bands over the original cleared rows.
            for (int i = 0; i < _lineFlashes.Count; i++)
            {
                LineFlash flash = _lineFlashes[i];
                if (flash.Row < TetrisBoard.HiddenRows) continue;
                float a = Math.Max(0f, Math.Min(1f, flash.Life / Math.Max(0.01f, flash.MaxLife)));
                float y = by + (flash.Row - TetrisBoard.HiddenRows) * tile;
                ui.Rect(bx, y + tile * 0.14f, w, tile * 0.72f, ColA(flash.Color, a * 0.55f));
                ui.Line(bx, y + tile * 0.15f, bx + w, y + tile * 0.15f, 2f, ColA(flash.Color, a * 0.95f));
                ui.Line(bx, y + tile * 0.85f, bx + w, y + tile * 0.85f, 2f, ColA(flash.Color, a * 0.95f));
            }

            // Particles.
            for (int i = 0; i < _particles.Count; i++)
            {
                EffectParticle part = _particles[i];
                float a = Math.Max(0f, Math.Min(1f, part.Life / Math.Max(0.01f, part.MaxLife)));
                ui.Rect(part.X - part.Size * 0.5f, part.Y - part.Size * 0.5f, part.Size, part.Size, ColA(part.Color, a));
            }

            // Floating score numbers.
            for (int i = 0; i < _floating.Count; i++)
            {
                FloatingText ft = _floating[i];
                float a = Math.Max(0f, Math.Min(1f, ft.Life / Math.Max(0.01f, ft.MaxLife) * 1.7f));
                ui.Text(ft.Text, ft.X, ft.Y, ColA(ft.Color, a), ft.Scale, UiTextAlign.Center);
            }

            // Result transition title drawn over the well before the modal appears. Text is used directly rather than
            // a nested panel so the engine's line/text layer ordering cannot draw grid lines through the card.
            if (_game.GameEnded && _resultDelay > 0f)
            {
                TetrisRunResult preview = _lastResult ?? _game.CreateResult();
                GetResultTitle(preview, out string endTitle, out Rgba endColor);
                ui.Rect(bx, by, w, h, new Color(0, 0, 0, 150));
                ui.Text(endTitle, bx + w * 0.5f, by + h * 0.36f, new Color(0, 0, 0, 230), 1.08f, UiTextAlign.Center, false);
                ui.Text(endTitle, bx + w * 0.5f - 2f, by + h * 0.36f - 2f, Col(endColor), 1.08f, UiTextAlign.Center);
                ui.Text(_game.Score.ToString("N0", Inv) + " PTS", bx + w * 0.5f, by + h * 0.36f + 34f, Col(p.Text), 0.72f, UiTextAlign.Center);
            }

            // Banner notifications (Tetris, T-Spin, combo, level up...). Plain big text with the arcade font shadow
            // stays crisp over blocks and grid lines without introducing an overlapping panel background.
            if (_bannerTimer > 0f && !string.IsNullOrEmpty(_bannerTitle) && !(_game.GameEnded && _resultDelay > 0f))
            {
                float alpha = Math.Min(1f, _bannerTimer * 5f) * Math.Min(1f, (_bannerMax - _bannerTimer) * 12f + 0.35f);
                float scale = _bannerScale + 0.035f * (float)Math.Sin(_time * 14.0);
                float cx = bx + w * 0.5f;
                float cy = by + h * 0.30f;
                ui.Text(_bannerTitle, cx + 2f, cy + 3f, new Color(0, 0, 0, (int)(220 * alpha)), scale, UiTextAlign.Center, false);
                ui.Text(_bannerTitle, cx, cy, ColA(_bannerColor, alpha), scale, UiTextAlign.Center);
                if (!string.IsNullOrEmpty(_bannerSub))
                {
                    ui.Text(_bannerSub, cx + 1f, cy + 37f, new Color(0, 0, 0, (int)(215 * alpha)), 0.66f, UiTextAlign.Center, false);
                    ui.Text(_bannerSub, cx, cy + 36f, ColA(Palette.Text, alpha * 0.95f), 0.66f, UiTextAlign.Center);
                }
                float lineWidth = Math.Min(w - 18f, 210f);
                ui.Line(cx - lineWidth * 0.5f, cy - 7f, cx - lineWidth * 0.18f, cy - 7f, 2f, ColA(_bannerColor, alpha * 0.75f));
                ui.Line(cx + lineWidth * 0.18f, cy - 7f, cx + lineWidth * 0.5f, cy - 7f, 2f, ColA(_bannerColor, alpha * 0.75f));
            }

            // Corner accents on the well.
            float tick = 15f;
            Color accent = Col(p.Accent);
            ui.Line(bx - 8f, by - 8f, bx - 8f + tick, by - 8f, 3f, accent);
            ui.Line(bx - 8f, by - 8f, bx - 8f, by - 8f + tick, 3f, accent);
            ui.Line(bx + w + 8f, by - 8f, bx + w + 8f - tick, by - 8f, 3f, accent);
            ui.Line(bx + w + 8f, by - 8f, bx + w + 8f, by - 8f + tick, 3f, accent);
            ui.Line(bx - 8f, by + h + 8f, bx - 8f + tick, by + h + 8f, 3f, accent);
            ui.Line(bx - 8f, by + h + 8f, bx - 8f, by + h + 8f - tick, 3f, accent);
            ui.Line(bx + w + 8f, by + h + 8f, bx + w + 8f - tick, by + h + 8f, 3f, accent);
            ui.Line(bx + w + 8f, by + h + 8f, bx + w + 8f, by + h + 8f - tick, 3f, accent);
        }

        // ------------------------------------------------------------------
        //  HUD chrome
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the top bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTopBar(UiBatch ui)
        {
            ThemePalette p = Palette;
            UiWidgets.Panel(ui, 0f, 0f, DesignW, TopBarHeight, Theme, false, false);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 10f, 5f, 42f, 42f);
            ui.Text("TETRIS", 60f, 8f, Col(p.Accent), 0.94f, UiTextAlign.Left, false);
            ui.Text("BLOCK MASTER", 60f, 32f, Col(p.MutedText), 0.54f, UiTextAlign.Left, false);

            string modeText = TetrominoInfo.ModeName(_game.Options.Mode).ToUpperInvariant();
            if (_game.Options.Mode == GameMode.Challenge && _game.Challenge != null) modeText = "CHALLENGE - " + _game.Challenge.Name.ToUpperInvariant();
            UiWidgets.Chip(ui, 216f, 11f, 296f, 30f, modeText, Theme, Col(p.AccentSoft), 0.62f);

            string statusText;
            Rgba statusColor = p.Text;
            if (_game.HasTimeLimit)
            {
                statusText = "TIME  " + FormatTime(_game.TimeRemaining);
                statusColor = _game.TimeRemaining <= 15.0 ? p.Negative : p.Accent;
            }
            else if (_game.Options.GoalLines > 0)
            {
                statusText = "GOAL  " + _game.LinesCleared + " / " + _game.Options.GoalLines;
                statusColor = p.Accent;
            }
            else
            {
                statusText = "RUN  " + FormatTime(_game.ElapsedTime);
                statusColor = p.Text;
            }
            UiWidgets.Chip(ui, 526f, 11f, 212f, 30f, statusText, Theme, Col(statusColor), 0.68f);
            UiWidgets.Chip(ui, 750f, 11f, 132f, 30f, "LEVEL " + _game.Level.ToString("00", Inv), Theme, Col(p.Text), 0.68f);
            ui.Text("HI  " + Math.Max(_config.GetModeHighScore(_game.Options.Mode), _game.Score).ToString("N0", Inv), 1132f, 17f, Col(p.Accent), 0.74f, UiTextAlign.Right);
            if (Button(ui, 1144f, 9f, 120f, 34f, _paused ? "PAUSED" : "PAUSE", _paused, !_game.GameEnded, 0.66f)) TogglePause();
        }

        /// <summary>
        /// Draws the hud row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="valueColor">The value color</param>
        private void DrawHudRow(UiBatch ui, string label, string value, float x, float y, float w, Color valueColor)
        {
            ui.Text(label, x, y, Col(Palette.MutedText), 0.6f);
            ui.Text(value, x + w, y, valueColor, 0.68f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the left panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLeftPanel(UiBatch ui)
        {
            ThemePalette p = Palette;
            BoardMetrics(out float bx, out _, out _);
            float panelX = 24f;
            float panelW = Math.Max(320f, bx - 40f);
            UiWidgets.Panel(ui, panelX, 64f, panelW, 626f, Theme, false, true);
            float x = panelX + 16f, w = panelW - 32f, y0 = 76f;
            float holdW = 138f, holdH = 126f;
            UiWidgets.Panel(ui, x, y0, holdW, holdH, Theme, false, true);
            ui.Text("HOLD", x + 12f, y0 + 8f, Col(p.MutedText), 0.6f);
            if (_game.HoldPiece.HasValue)
            {
                float alpha = _game.HoldUsed ? 0.32f : 1f;
                DrawPiecePreview(ui, _game.HoldPiece.Value, x + 10f, y0 + 30f, holdW - 20f, 76f, alpha);
            }
            else ui.Text("EMPTY", x + holdW * 0.5f, y0 + 62f, Col(p.MutedText), 0.64f, UiTextAlign.Center);
            if (_game.HoldUsed) ui.Text("USED", x + holdW - 10f, y0 + 8f, Col(p.Negative), 0.55f, UiTextAlign.Right);
            if (_holdFlash > 0f) ui.Outline(x - 2f, y0 - 2f, holdW + 4f, holdH + 4f, 2f, ColA(p.Accent, _holdFlash));

            float sx = x + holdW + 18f;
            float sw = x + w - sx;
            ui.Text("SCORE", sx, y0, Col(p.MutedText), 0.6f);
            ui.Text(_game.Score.ToString("N0", Inv), sx, y0 + 13f, Col(p.Text), 1.22f);
            ui.Text("HIGH SCORE", sx, y0 + 46f, Col(p.MutedText), 0.56f);
            ui.Text(Math.Max(_config.GetModeHighScore(_game.Options.Mode), _game.Score).ToString("N0", Inv), sx + sw, y0 + 44f, Col(p.Accent), 0.74f, UiTextAlign.Right);

            float half = sw * 0.5f;
            ui.Text("LEVEL", sx, y0 + 72f, Col(p.MutedText), 0.56f);
            ui.Text(_game.Level.ToString("00", Inv), sx, y0 + 86f, Col(p.Text), 0.76f);
            ui.Text("LINES", sx + half, y0 + 72f, Col(p.MutedText), 0.56f);
            ui.Text(_game.LinesCleared.ToString("N0", Inv), sx + sw, y0 + 86f, Col(p.Text), 0.76f, UiTextAlign.Right);
            ui.Text("TIME", sx, y0 + 106f, Col(p.MutedText), 0.56f);
            ui.Text(FormatTime(_game.HasTimeLimit ? _game.TimeRemaining : _game.ElapsedTime), sx, y0 + 118f, Col(_game.HasTimeLimit && _game.TimeRemaining <= 15.0 ? p.Negative : p.Text), 0.68f);
            ui.Text("PIECES", sx + half, y0 + 106f, Col(p.MutedText), 0.56f);
            ui.Text(_game.PiecesUsed.ToString("N0", Inv), sx + sw, y0 + 118f, Col(p.Text), 0.68f, UiTextAlign.Right);

            ui.Rect(x, 210f, w, 1f, Col(p.Border, 150));
            ui.Text(TetrominoInfo.ModeName(_game.Options.Mode).ToUpperInvariant(), x, 220f, Col(p.Accent), 0.74f);
            DrawWrapped(ui, ModeRunDescription(), x, 242f, w, Col(p.Text), 0.63f, 2);
            DrawRunProgress(ui, x, 280f, w, p);

            ui.Rect(x, 316f, w, 1f, Col(p.Border, 150));
            ui.Text("RUN STATS", x, 324f, Col(p.AccentSoft), 0.68f);
            float sy = 346f;
            DrawHudRow(ui, "COMBO", _game.Combo >= 2 ? "x" + _game.Combo + "  ACTIVE" : "x" + _game.Combo, x, sy, w, Col(_game.Combo >= 2 ? p.Accent : p.Text)); sy += 23f;
            DrawHudRow(ui, "BACK-TO-BACK", _game.BackToBackChain >= 2 ? "x" + _game.BackToBackChain + "  ACTIVE" : "x" + _game.BackToBackChain, x, sy, w, Col(_game.BackToBackChain >= 2 ? p.Accent : p.Text)); sy += 23f;
            DrawHudRow(ui, "T-SPINS", _game.TSpinsTotal + "  (mini " + _game.TSpinMinis + " / full " + _game.TSpinFulls + ")", x, sy, w, Col(p.Text)); sy += 23f;
            DrawHudRow(ui, "TETRISES / PERFECT CLEARS", _game.Tetrises + " / " + _game.PerfectClears, x, sy, w, Col(p.Text)); sy += 23f;
            DrawHudRow(ui, "HOLD USES", _game.HoldUses.ToString("N0", Inv), x, sy, w, Col(p.Text)); sy += 23f;
            DrawHudRow(ui, "BEST CHAIN / MAX B2B", "x" + _game.MaxCombo + " / x" + _game.MaxBackToBack, x, sy, w, Col(p.Text)); sy += 23f;

            ui.Rect(x, sy + 4f, w, 1f, Col(p.Border, 150));
            float ry = sy + 14f;
            ui.Text("SCORING REFERENCE", x, ry, Col(p.AccentSoft), 0.68f);
            ry += 24f;
            string[] rules =
            {
                "Line clear: 100 / 300 / 500 / 800, x level",
                "T-Spin Mini: 100 / 200 / 400  •  Full: 400 / 800 / 1200 / 1600",
                "Combo: +50 x chain x level  •  Back-to-back: +50%",
                "Soft drop +1/cell  •  Hard drop +2/cell  •  Perfect clear bonus",
                "Level rises every " + _game.Options.LinesPerLevel + " lines  •  7-bag randomizer  •  SRS kicks"
            };
            for (int i = 0; i < rules.Length; i++)
            {
                DrawWrapped(ui, rules[i], x, ry + i * 23f, w, Col(i == 4 ? p.MutedText : p.Text), 0.6f, 1);
            }
            ui.Text("USE PAUSE TO FREEZE GRAVITY, LOCK DELAY AND ALL TIMERS", x, 662f, Col(p.MutedText), 0.55f);
        }

        /// <summary>
        /// Modes the run description
        /// </summary>
        /// <returns>The string</returns>
        private string ModeRunDescription()
        {
            GameMode mode = _game.Options.Mode;
            if (mode == GameMode.Challenge && _game.Challenge != null) return _game.Challenge.Name + " - " + _game.Challenge.ObjectiveText();
            switch (mode)
            {
                case GameMode.Sprint40: return "Clear 40 lines as fast as possible. Level stays fixed so the race is pure speed and efficiency.";
                case GameMode.Ultra: return "Score attack with two minutes on the clock. Going out or topping out ends the run.";
                case GameMode.Survival: return "High starting gravity. Level rises every five lines. Survive against the stack.";
                case GameMode.Master: return "Expert rules: fast level-10 gravity, tighter lock delay, fewer resets and faster level pacing.";
                case GameMode.Custom:
                    string goal = _game.Options.GoalLines > 0 ? _game.Options.GoalLines + " line goal" : "Endless";
                    string time = _game.Options.TimeLimitSeconds > 0 ? FormatTime(_game.Options.TimeLimitSeconds) + " limit" : "no time limit";
                    return "Custom run: level " + _game.StartLevel + " start, " + goal + ", " + time + ". HOLD " + (_game.Options.HoldEnabled ? "on" : "off") + ", " + (_game.Options.Scoring == ScoringStyle.Modern ? "modern" : "classic") + " scoring.";
                default: return "Classic endless climb. Gravity rises every ten lines, with all seven-bag pieces, T-Spins, combos and back-to-back bonuses.";
            }
        }

        /// <summary>
        /// Draws the run progress using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        private void DrawRunProgress(UiBatch ui, float x, float y, float w, ThemePalette p)
        {
            float fraction;
            string label, value;
            Rgba barColor = p.Accent;
            if (_game.HasTimeLimit)
            {
                double limit = Math.Max(0.001, _game.Options.TimeLimitSeconds);
                fraction = (float)Math.Max(0.0, Math.Min(1.0, _game.TimeRemaining / limit));
                label = "TIME LEFT";
                value = FormatTime(_game.TimeRemaining);
                barColor = _game.TimeRemaining <= 15.0 ? p.Negative : p.AccentSoft;
            }
            else if (_game.Options.Mode == GameMode.Challenge && _game.Challenge != null)
            {
                TetrisChallengeDefinition c = _game.Challenge;
                if (c.TargetTSpins > 0) { fraction = (float)_game.TSpinsTotal / c.TargetTSpins; label = "T-SPINS"; value = _game.TSpinsTotal + " / " + c.TargetTSpins; }
                else if (c.TargetConsecutiveTetrises > 0) { fraction = (float)_game.MaxConsecutiveTetrises / c.TargetConsecutiveTetrises; label = "CONSECUTIVE TETRISES"; value = _game.MaxConsecutiveTetrises + " / " + c.TargetConsecutiveTetrises; }
                else { int goal = Math.Max(1, c.GoalLines); fraction = (float)_game.LinesCleared / goal; label = "LINES"; value = _game.LinesCleared + " / " + goal; }
                barColor = p.AccentSoft;
            }
            else if (_game.Options.GoalLines > 0)
            {
                fraction = (float)_game.LinesCleared / _game.Options.GoalLines;
                label = "GOAL PROGRESS";
                value = _game.LinesCleared + " / " + _game.Options.GoalLines + " lines";
            }
            else if (!_game.Options.LevelProgression)
            {
                fraction = 0f;
                label = "FIXED LEVEL";
                value = "Level " + _game.Level;
            }
            else
            {
                int per = Math.Max(1, _game.Options.LinesPerLevel);
                int mod = _game.LinesCleared % per;
                fraction = (float)mod / per;
                label = "NEXT LEVEL";
                value = (per - mod) + " lines";
            }
            fraction = Math.Max(0f, Math.Min(1f, fraction));
            ui.Text(label, x, y, Col(p.MutedText), 0.58f);
            ui.Text(value, x + w, y, Col(barColor), 0.66f, UiTextAlign.Right);
            ui.Rect(x, y + 20f, w, 10f, Col(p.Track));
            ui.Rect(x + 1f, y + 21f, Math.Max(3f, (w - 2f) * fraction), 8f, Col(barColor));
        }

        /// <summary>
        /// Draws the right panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawRightPanel(UiBatch ui)
        {
            ThemePalette p = Palette;
            BoardMetrics(out float bx, out _, out float tile);
            float panelX = bx + TetrisBoard.Width * tile + 16f;
            float panelW = Math.Max(320f, 1256f - panelX);
            UiWidgets.Panel(ui, panelX, 64f, panelW, 626f, Theme, false, true);
            float x = panelX + 16f, w = panelW - 32f;
            ui.Text("NEXT", x, 76f, Col(p.AccentSoft), 0.7f);
            ui.Text("7-BAG QUEUE", x + w, 78f, Col(p.MutedText), 0.58f, UiTextAlign.Right);
            int count = Math.Max(1, Math.Min(5, _game.Options.NextCount));
            IReadOnlyList<TetrominoType> preview = _game.NextPreview;
            for (int i = 0; i < count; i++)
            {
                float y = 102f + i * 78f;
                float h = 66f;
                UiWidgets.Panel(ui, x, y, w, h, Theme, false, true);
                if (i == 0) ui.Outline(x, y, w, h, 1.6f, ColA(p.AccentSoft, 0.72f));
                ui.Text("NEXT " + (i + 1), x + 12f, y + 7f, Col(p.MutedText), 0.55f);
                if (i < preview.Count)
                {
                    TetrominoType type = preview[i];
                    float size = i == 0 ? 1f : 0.9f;
                    DrawPiecePreview(ui, type, x + 12f, y + 22f, 108f, 40f, 1f, false, size);
                    ui.Text(TetrominoInfo.Name(type), x + w - 16f, y + 25f, Col(ResolvePieceColor((int)type)), i == 0 ? 0.88f : 0.74f, UiTextAlign.Right);
                }
                else ui.Text("-", x + 12f, y + 24f, Col(p.MutedText), 0.7f);
            }

            float dividerY = 102f + count * 78f + 4f;
            dividerY = Math.Min(dividerY, 506f);
            ui.Rect(x, dividerY, w, 1f, Col(p.Border, 150));
            float cy = dividerY + 14f;
            ui.Text("CONTROLS", x, cy, Col(p.AccentSoft), 0.7f);
            cy += 26f;
            TetrisSettings s = _config.Settings;
            bool upAlias = UpArrowAvailableForClockwise();
            string[,] rows =
            {
                { "MOVE", KeyLabel(s.GetKey(TetrisAction.Left)) + " / " + KeyLabel(s.GetKey(TetrisAction.Right)) },
                { "SOFT DROP", KeyLabel(s.GetKey(TetrisAction.SoftDrop)) },
                { "ROTATE CW / CCW", KeyLabel(s.GetKey(TetrisAction.RotateClockwise)) + " / " + KeyLabel(s.GetKey(TetrisAction.RotateCounterClockwise)) + (upAlias && s.GetKey(TetrisAction.RotateClockwise) != ConsoleKey.UpArrow ? " / UP" : string.Empty) },
                { "HARD DROP", KeyLabel(s.GetKey(TetrisAction.HardDrop)) },
                { "HOLD", KeyLabel(s.GetKey(TetrisAction.Hold)) },
                { "PAUSE", KeyLabel(s.GetKey(TetrisAction.Pause)) }
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                ui.Text(rows[i, 0], x, cy, Col(p.MutedText), 0.58f);
                ui.Text(rows[i, 1], x + w, cy, Col(p.Text), 0.6f, UiTextAlign.Right);
                cy += 23f;
            }
            ui.Text("PAUSED: R RESTART  •  M MENU", x, 672f, Col(p.MutedText), 0.55f);
        }

        /// <summary>
        /// Draws the footer using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawFooter(UiBatch ui)
        {
            ui.Text("F11 FULLSCREEN  •  PAUSE FREEZES ALL TIMERS  •  ALIS ARCADE SERIES", DesignW * 0.5f, 699f, Col(Palette.MutedText), 0.58f, UiTextAlign.Center);
        }

        // ------------------------------------------------------------------
        //  Overlays
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the pause overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseOverlay(UiBatch ui)
        {
            ThemePalette p = Palette;
            UiWidgets.ModalScrim(ui, DesignW, DesignH, 178, new Color(0, 0, 0, 255));
            float x = 392f, y = 52f, w = 496f, h = 612f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            ui.Text("PAUSED", x + 28f, y + 18f, Col(p.Accent), 1.28f);
            ui.Text(TetrominoInfo.ModeName(_game.Options.Mode) + "  •  Level " + _game.Level + "  •  Score " + _game.Score.ToString("N0", Inv), x + 28f, y + 60f, Col(p.MutedText), 0.66f);
            ui.Rect(x + 28f, y + 84f, w - 56f, 1f, Col(p.Border, 170));
            float by = y + 98f;
            if (Button(ui, x + 28f, by, w - 56f, 40f, "RESUME", true, true, 0.84f, true)) { ResumeGame(); return; }
            by += 48f;
            if (Button(ui, x + 28f, by, w - 56f, 36f, "RESTART RUN", false, true, 0.76f, true)) { RestartCurrent(); return; }
            by += 44f;
            if (Button(ui, x + 28f, by, w - 56f, 36f, "MAIN MENU", false, true, 0.76f, true)) { LeaveGameToMenu(); return; }
            by += 48f;
            ui.Rect(x + 28f, by, w - 56f, 1f, Col(p.Border, 170));
            by += 12f;
            ui.Text("QUICK SETTINGS", x + 28f, by, Col(p.AccentSoft), 0.68f);
            by += 26f;
            TetrisSettings s = _config.Settings;
            ToggleRow(ui, x + 28f, by, 208f, 32f, "Ghost piece", s.GhostEnabled, () => ToggleQuickSetting("ghost"), true);
            ToggleRow(ui, x + 260f, by, 208f, 32f, "Grid lines", s.ShowGrid, () => ToggleQuickSetting("grid"), true);
            by += 38f;
            ToggleRow(ui, x + 28f, by, 208f, 32f, "Music", s.MusicEnabled, () => ToggleQuickSetting("music"), true);
            ToggleRow(ui, x + 260f, by, 208f, 32f, "Sound FX", s.SfxEnabled, () => ToggleQuickSetting("sfx"), true);
            by += 42f;
            if (Button(ui, x + 28f, by, w - 56f, 32f, "THEME: " + TetrominoInfo.ThemeName(s.Theme), false, true, 0.68f, true)) CycleTheme();
            by += 44f;
            ui.Rect(x + 28f, by, w - 56f, 1f, Col(p.Border, 170));
            by += 12f;
            ui.Text("CONTROLS", x + 28f, by, Col(p.AccentSoft), 0.68f);
            string[] lines =
            {
                "Pause freezes gravity, lock delay, DAS / ARR and every timer.",
                "R: restart run    M: main menu    ESC / Pause key: resume",
                KeyLabel(s.GetKey(TetrisAction.Left)) + " / " + KeyLabel(s.GetKey(TetrisAction.Right)) + ": move    " + KeyLabel(s.GetKey(TetrisAction.SoftDrop)) + ": soft drop    " + KeyLabel(s.GetKey(TetrisAction.HardDrop)) + ": hard drop",
                KeyLabel(s.GetKey(TetrisAction.RotateClockwise)) + " / " + KeyLabel(s.GetKey(TetrisAction.RotateCounterClockwise)) + ": rotate    " + KeyLabel(s.GetKey(TetrisAction.Hold)) + ": HOLD    F11: fullscreen",
                "Full settings live in the main menu Settings screen."
            };
            for (int i = 0; i < lines.Length; i++) ui.Text(lines[i], x + 28f, by + 26f + i * 24f, Col(i == 4 ? p.MutedText : p.Text), 0.6f);
        }

        /// <summary>
        /// Gets the result title using the specified r
        /// </summary>
        /// <param name="r">The </param>
        /// <param name="title">The title</param>
        /// <param name="color">The color</param>
        private void GetResultTitle(TetrisRunResult r, out string title, out Rgba color)
        {
            if (r == null) { title = "GAME OVER"; color = Palette.Negative; return; }
            if (r.ChallengeFailed) { title = "CHALLENGE FAILED"; color = Palette.Negative; return; }
            if (r.ChallengeWon) { title = "CHALLENGE COMPLETE!"; color = Palette.Positive; return; }
            if (r.Mode == GameMode.Challenge) { title = "CHALLENGE FAILED"; color = Palette.Negative; return; }
            if (r.TimeExpired) { title = "TIME UP!"; color = Palette.Accent; return; }
            if (r.Completed) { title = r.Mode == GameMode.Sprint40 ? "SPRINT COMPLETE!" : "GOAL COMPLETE!"; color = Palette.Positive; return; }
            title = "GAME OVER";
            color = Palette.Negative;
        }

        /// <summary>
        /// Draws the result metric using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="valueColor">The value color</param>
        /// <param name="accentLabel">The accent label</param>
        private void DrawResultMetric(UiBatch ui, string label, string value, float x, float y, float w, Color valueColor, bool accentLabel = false)
        {
            ui.Text(label, x, y, Col(Palette.MutedText), 0.61f);
            ui.Text(value, x + w, y, valueColor, 0.68f, UiTextAlign.Right);
            if (accentLabel) ui.Rect(x, y + 21f, w, 1f, Col(Palette.Border, 80));
        }

        /// <summary>
        /// Draws the result overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawResultOverlay(UiBatch ui)
        {
            ThemePalette p = Palette;
            TetrisRunResult r = _lastResult ?? (_game != null ? _game.CreateResult() : null);
            if (r == null) return;
            int scrimAlpha = (int)(182 + 40 * Math.Max(0f, Math.Min(1f, _resultReveal)));
            UiWidgets.ModalScrim(ui, DesignW, DesignH, scrimAlpha, new Color(0, 0, 0, 255));
            float x = 328f, y = 44f, w = 624f, h = 632f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            GetResultTitle(r, out string title, out Rgba titleColor);
            ui.Text(title, x + 28f, y + 18f, Col(titleColor), 1.24f);
            string modeLine = TetrominoInfo.ModeName(r.Mode) + "  •  " + ModeShortName(r.Mode) + " rules";
            if (!string.IsNullOrEmpty(r.ChallengeName)) modeLine = "Challenge  •  " + r.ChallengeName;
            ui.Text(modeLine, x + 28f, y + 58f, Col(p.AccentSoft), 0.7f);

            string summary;
            if (!string.IsNullOrEmpty(r.ChallengeId))
            {
                TetrisChallengeDefinition def = TetrisChallengeCatalog.Find(r.ChallengeId);
                summary = def != null ? def.ObjectiveText() + "  —  " + def.Description : "Challenge run";
            }
            else if (r.Mode == GameMode.Sprint40) summary = r.Completed ? "Forty lines cleared in " + FormatTime(r.DurationSeconds) + ". Pure speed and efficiency." : "Sprint ended before forty lines. Keep the stack low and the pieces moving.";
            else if (r.Mode == GameMode.Ultra) summary = r.TimeExpired ? "The clock reached zero. Ultra rewards safe, relentless scoring." : "The stack topped out before the clock ran out.";
            else if (r.Mode == GameMode.Survival) summary = "High-gravity survival run. Level rises every five lines.";
            else if (r.Mode == GameMode.Master) summary = "Master rules: faster gravity, tighter lock delay and accelerated level pacing.";
            else if (r.Mode == GameMode.Custom) summary = "Custom ruleset run. Score, level, lines and time are saved like every other mode.";
            else summary = "Classic Marathon ended at the top of the well. Every stat is saved per mode.";
            DrawWrapped(ui, summary, x + 28f, y + 84f, w - 56f, Col(p.MutedText), 0.63f, 2);

            ui.Rect(x + 24f, y + 122f, w - 48f, 1f, Col(p.Border, 150));
            ui.Text("FINAL SCORE", x + 28f, y + 132f, Col(p.MutedText), 0.62f);
            ui.Text(r.Score.ToString("N0", Inv), x + 28f, y + 148f, Col(p.Accent), 1.74f);
            if (_lastNewHighScore)
            {
                UiWidgets.Chip(ui, x + 326f, y + 142f, 232f, 30f, "NEW MODE HIGH SCORE!", Theme, Col(p.Positive), 0.64f);
                ui.Text("Beats every previous " + ModeShortName(r.Mode) + " result on this profile.", x + 330f, y + 180f, Col(p.MutedText), 0.58f);
            }
            else
            {
                ui.Text("MODE BEST", x + 558f, y + 140f, Col(p.MutedText), 0.6f, UiTextAlign.Right);
                ui.Text(_config.GetModeHighScore(r.Mode).ToString("N0", Inv), x + 558f, y + 160f, Col(p.Text), 0.88f, UiTextAlign.Right);
                ui.Text("Keep pushing for a new record.", x + 558f, y + 190f, Col(p.MutedText), 0.58f, UiTextAlign.Right);
            }

            float px = x + 22f, py = y + 214f, pw = w - 44f, ph = 250f;
            UiWidgets.Panel(ui, px, py, pw, ph, Theme, false, true);
            float cx = px + 18f, cy = py + 14f, cw = pw - 36f, colW = (cw - 28f) * 0.5f;
            float rx = cx + colW + 28f;
            float row = 28f;
            string clearBreakdown = r.SingleLines + " / " + r.DoubleLines + " / " + r.TripleLines + " / " + r.QuadLines;
            string goalText = r.GoalLines > 0 ? r.LinesCleared + " / " + r.GoalLines : r.TimeExpired ? "Time up" : r.Completed ? "Completed" : "Endless";
            string[] leftLabels = { "LEVEL REACHED", "LINES CLEARED", "TETRISES", "T-SPINS", "PERFECT CLEARS", "BEST COMBO", "BEST BACK-TO-BACK", "PIECES USED" };
            string[] leftValues = { r.LevelReached.ToString(Inv), r.LinesCleared.ToString("N0", Inv), r.Tetrises.ToString("N0", Inv), r.TSpins + "  (" + r.TSpinMinis + "m / " + r.TSpinFulls + "f)", r.PerfectClears.ToString(Inv), "x" + r.MaxCombo.ToString(Inv), "x" + r.MaxBackToBack.ToString(Inv), r.PiecesUsed.ToString("N0", Inv) };
            string[] rightLabels = { "RUN TIME", "LINES / MIN", "PIECES / MIN", "CLEAR BREAKDOWN", "GOAL / STATUS", "HOLD USES", "SOFT / HARD CELLS", "TETRIS CHAIN" };
            string[] rightValues = { FormatTime(r.DurationSeconds), r.LinesPerMinute.ToString("0.0", Inv), r.PiecesPerMinute.ToString("0.0", Inv), clearBreakdown, goalText, r.HoldUses.ToString("N0", Inv), r.SoftDropCells + " / " + r.HardDropCells, "x" + r.MaxConsecutiveTetrises.ToString(Inv) };
            for (int i = 0; i < leftLabels.Length; i++)
            {
                DrawResultMetric(ui, leftLabels[i], leftValues[i], cx, cy + i * row, colW, Col(i == 0 || i == 1 ? p.Accent : p.Text));
                DrawResultMetric(ui, rightLabels[i], rightValues[i], rx, cy + i * row, colW, Col(i == 4 && r.Completed ? p.Positive : p.Text));
            }

            float ay = y + 476f;
            if (_newAchievementsThisRun.Count > 0)
            {
                ui.Text("ACHIEVEMENT UNLOCKED", x + 28f, ay, Col(p.AccentSoft), 0.66f);
                string names = string.Empty;
                int shown = 0;
                foreach (string id in _newAchievementsThisRun)
                {
                    TetrisAchievementDefinition def = TetrisAchievementCatalog.Find(id);
                    if (def == null) continue;
                    if (shown >= 3) { names += "  +" + (_newAchievementsThisRun.Count - 3) + " more"; break; }
                    if (shown > 0) names += "  •  ";
                    names += def.Name;
                    shown++;
                }
                ui.Text(names, x + 28f, ay + 22f, Col(p.Positive), 0.68f);
            }
            else
            {
                ui.Text("RUN SAVED", x + 28f, ay, Col(p.AccentSoft), 0.66f);
                ui.Text("Scores, statistics, history and challenge progress were written to the local profile.", x + 28f, ay + 22f, Col(p.MutedText), 0.62f);
            }

            float by = y + 528f;
            if (Button(ui, x + 24f, by, 274f, 44f, "PLAY AGAIN", true, true, 0.84f, true)) { RestartCurrent(); return; }
            if (Button(ui, x + 326f, by, 274f, 44f, "MAIN MENU", false, true, 0.78f, true)) { GoToScreen(TetrisScreen.MainMenu); return; }
            ui.Text("ENTER / SPACE  play again    ESC  main menu", x + w * 0.5f, by + 58f, Col(p.MutedText), 0.62f, UiTextAlign.Center);
        }

        // ------------------------------------------------------------------
        //  Piece previews and themed demo scenes
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the piece preview using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="type">The type</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="alpha">The alpha</param>
        /// <param name="ghost">The ghost</param>
        /// <param name="scale">The scale</param>
        private void DrawPiecePreview(UiBatch ui, TetrominoType type, float x, float y, float w, float h, float alpha = 1f, bool ghost = false, float scale = 1f)
        {
            BlockOffset[] blocks = Tetromino.GetBlocks(type, RotationState.Spawn);
            int minX = 4, maxX = -1, minY = 4, maxY = -1;
            for (int i = 0; i < 4; i++)
            {
                minX = Math.Min(minX, blocks[i].X); maxX = Math.Max(maxX, blocks[i].X);
                minY = Math.Min(minY, blocks[i].Y); maxY = Math.Max(maxY, blocks[i].Y);
            }
            int cols = maxX - minX + 1, rows = maxY - minY + 1;
            float tile = Math.Min(w / (cols + 0.5f), h / (rows + 0.5f)) * scale;
            tile = Math.Max(6f, Math.Min(tile, 30f));
            float originX = x + (w - cols * tile) * 0.5f - minX * tile;
            float originY = y + (h - rows * tile) * 0.5f - minY * tile;
            Rgba color = ResolvePieceColor((int)type);
            for (int i = 0; i < 4; i++)
                DrawBlock(ui, originX + blocks[i].X * tile, originY + blocks[i].Y * tile, tile, color, alpha, ghost, false, _config.Settings.BlockStyle);
        }

        /// <summary>
        /// Demoes the cell using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        /// <param name="col">The col</param>
        /// <returns>The int</returns>
        private static int DemoCell(int row, int col)
        {
            if (row < 0 || row >= DemoRows.Length || col < 0 || col >= 10) return -1;
            string line = DemoRows[row];
            if (col >= line.Length) return -1;
            switch (line[col])
            {
                case 'I': return (int)TetrominoType.I;
                case 'O': return (int)TetrominoType.O;
                case 'T': return (int)TetrominoType.T;
                case 'S': return (int)TetrominoType.S;
                case 'Z': return (int)TetrominoType.Z;
                case 'J': return (int)TetrominoType.J;
                case 'L': return (int)TetrominoType.L;
                default: return -1;
            }
        }

        /// <summary>
        /// Demoes the fits using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="rotation">The rotation</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private static bool DemoFits(TetrominoType type, RotationState rotation, int x, int y)
        {
            BlockOffset[] blocks = Tetromino.GetBlocks(type, rotation);
            for (int i = 0; i < 4; i++)
            {
                int bx = x + blocks[i].X;
                int by = y + blocks[i].Y;
                if (bx < 0 || bx >= 10 || by >= 20) return false;
                if (by >= 0 && DemoCell(by, bx) >= 0) return false;
            }
            return true;
        }

        /// <summary>Draws the decorative 10x20 stack scene used by the main menu and custom preview (mode 0 = animated, 1 = static).</summary>
        private void DrawDemoBoard(UiBatch ui, float x, float y, float tile, int mode)
        {
            DrawDemoScene(ui, x, y, tile, 0, mode == 0);
        }

        /// <summary>
        /// Draws the theme preview using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="tile">The tile</param>
        private void DrawThemePreview(UiBatch ui, float x, float y, float tile)
        {
            DrawDemoScene(ui, x, y, tile, 6, false);
        }

        /// <summary>
        /// Draws the demo scene using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="tile">The tile</param>
        /// <param name="visibleStartRow">The visible start row</param>
        /// <param name="animated">The animated</param>
        private void DrawDemoScene(UiBatch ui, float x, float y, float tile, int visibleStartRow, bool animated)
        {
            ThemePalette p = Palette;
            int rowsVisible = 20 - visibleStartRow;
            float w = 10 * tile, h = rowsVisible * tile;
            ui.Rect(x - 10f, y - 10f, w + 20f, h + 20f, new Color(0, 0, 0, 130));
            ui.Panel(x - 7f, y - 7f, w + 14f, h + 14f, Col(p.BoardBg), Col(p.BoardFrame), 2.5f);
            ui.Rect(x, y, w, h, Col(p.BoardBg));
            ui.Rect(x, y, w, h * 0.12f, ColA(p.BoardGrid, 0.17f));

            // Static stack.
            for (int vr = 0; vr < rowsVisible; vr++)
            {
                int absRow = visibleStartRow + vr;
                for (int col = 0; col < 10; col++)
                {
                    int type = DemoCell(absRow, col);
                    if (type < 0) continue;
                    DrawBlock(ui, x + col * tile, y + vr * tile, tile, ResolvePieceColor(type), 1f, false, false, _config.Settings.BlockStyle);
                }
            }

            // Active and ghost piece.
            TetrominoType pieceType;
            RotationState rotation = RotationState.Spawn;
            int px, py;
            if (animated)
            {
                TetrominoType[] order = { TetrominoType.T, TetrominoType.L, TetrominoType.I, TetrominoType.O, TetrominoType.S, TetrominoType.Z, TetrominoType.J };
                pieceType = order[((int)(_time / 2.6f)) % order.Length];
                px = 3 + (int)Math.Round(Math.Sin(_time * 0.9) * 2.0);
                py = 1 + (int)((_time * 0.7) % 5.0);
                px = Math.Max(0, Math.Min(10 - 4, px));
            }
            else
            {
                pieceType = TetrominoType.T;
                px = 3;
                py = visibleStartRow + 2;
            }
            if (!DemoFits(pieceType, rotation, px, py))
            {
                py = Math.Max(0, visibleStartRow - 1);
                px = 3;
            }
            int ghostY = py;
            while (DemoFits(pieceType, rotation, px, ghostY + 1) && ghostY < 20) ghostY++;
            BlockOffset[] baseBlocks = Tetromino.GetBlocks(pieceType, rotation);
            if (_config.Settings.GhostEnabled)
            {
                float ga = (float)Math.Max(0.10, Math.Min(0.85, _config.Settings.GhostOpacity));
                for (int i = 0; i < 4; i++)
                {
                    int absRow = ghostY + baseBlocks[i].Y;
                    if (absRow < visibleStartRow || absRow >= 20) continue;
                    DrawBlock(ui, x + (px + baseBlocks[i].X) * tile, y + (absRow - visibleStartRow) * tile, tile, ResolvePieceColor((int)pieceType), ga, true, false, _config.Settings.BlockStyle);
                }
            }
            for (int i = 0; i < 4; i++)
            {
                int absRow = py + baseBlocks[i].Y;
                if (absRow < visibleStartRow || absRow >= 20) continue;
                DrawBlock(ui, x + (px + baseBlocks[i].X) * tile, y + (absRow - visibleStartRow) * tile, tile, ResolvePieceColor((int)pieceType), 1f, false, _config.Settings.BlockStyle == BlockStyle.Glow, _config.Settings.BlockStyle);
            }

            if (_config.Settings.ShowGrid)
            {
                for (int c = 1; c < 10; c++) ui.Line(x + c * tile, y, x + c * tile, y + h, 1f, ColA(p.BoardGrid, 0.30f));
                for (int r = 1; r < rowsVisible; r++) ui.Line(x, y + r * tile, x + w, y + r * tile, 1f, ColA(p.BoardGrid, 0.30f));
            }
            ui.Line(x - 7f, y - 7f, x - 7f, y - 7f + 12f, 2.5f, Col(p.Accent));
            ui.Line(x - 7f, y - 7f, x - 7f + 12f, y - 7f, 2.5f, Col(p.Accent));
            ui.Line(x + w + 7f, y + h + 7f, x + w + 7f, y + h + 7f - 12f, 2.5f, Col(p.Accent));
            ui.Line(x + w + 7f, y + h + 7f, x + w + 7f - 12f, y + h + 7f, 2.5f, Col(p.Accent));
        }
    }
}
