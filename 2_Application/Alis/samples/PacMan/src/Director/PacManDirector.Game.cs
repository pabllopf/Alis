// --------------------------------------------------------------------------
//  File:PacManDirector.Game.cs
//  Alis: PAC-MAN THE MAZE MASTER - maze renderer, actors, HUD and game overlays
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.PacMan
{
    /// <summary>
    /// The pac man director class
    /// </summary>
    public sealed partial class PacManDirector
    {
        /// <summary>
        /// Draws the maze walls using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="maze">The maze</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="tile">The tile</param>
        private void DrawMazeWalls(UiBatch ui, MazeGrid maze, float x, float y, float tile)
        {
            for (int i = 0; i < maze.Cells.Length; i++)
            {
                MazeCell cell = maze.Cells[i];
                if (cell.Type != CellType.Wall) continue;
                float px = x + cell.X * tile, py = y + cell.Y * tile;
                ui.Rect(px, py, tile + 0.5f, tile + 0.5f, MazeFill);
                if (maze.TypeAt(cell.X, cell.Y - 1) != CellType.Wall) ui.Line(px, py, px + tile, py, Math.Max(1.5f, tile * 0.11f), BlueLine);
                if (maze.TypeAt(cell.X, cell.Y + 1) != CellType.Wall) ui.Line(px, py + tile, px + tile, py + tile, Math.Max(1.5f, tile * 0.11f), BlueLine);
                if (maze.TypeAt(cell.X - 1, cell.Y) != CellType.Wall) ui.Line(px, py, px, py + tile, Math.Max(1.5f, tile * 0.11f), BlueLine);
                if (maze.TypeAt(cell.X + 1, cell.Y) != CellType.Wall) ui.Line(px + tile, py, px + tile, py + tile, Math.Max(1.5f, tile * 0.11f), BlueLine);
            }
            // Ghost-house door: a bright pink bar between its two tiles.
            for (int i = 0; i < maze.Cells.Length; i++)
            {
                MazeCell cell = maze.Cells[i];
                if (cell.Type == CellType.GhostDoor)
                    ui.Line(pxOf(x, cell.X, tile), y + (cell.Y + 0.5f) * tile, pxOf(x, cell.X, tile) + tile, y + (cell.Y + 0.5f) * tile, Math.Max(2f, tile * 0.14f), new Color(255, 166, 224, 255));
            }
            DrawMazeFrame(ui, x, y, tile);
        }

        /// <summary>
        /// Draws the maze frame using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="tile">The tile</param>
        private void DrawMazeFrame(UiBatch ui, float x, float y, float tile)
        {
            float w = MazeGrid.Width * tile, h = MazeGrid.Height * tile;
            float topTunnel = y + 14f * tile, bottomTunnel = y + 15f * tile;
            ui.Line(x, y, x + w, y, 2f, BlueLine);
            ui.Line(x, y + h, x + w, y + h, 2f, BlueLine);
            ui.Line(x, y, x, topTunnel, 2f, BlueLine);
            ui.Line(x, bottomTunnel, x, y + h, 2f, BlueLine);
            ui.Line(x + w, y, x + w, topTunnel, 2f, BlueLine);
            ui.Line(x + w, bottomTunnel, x + w, y + h, 2f, BlueLine);
        }

        /// <summary>
        /// Pxes the of using the specified base x
        /// </summary>
        /// <param name="baseX">The base</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tile">The tile</param>
        /// <returns>The float</returns>
        private static float pxOf(float baseX, int tileX, float tile) => baseX + tileX * tile;

        /// <summary>
        /// Directions the key using the specified dir
        /// </summary>
        /// <param name="dir">The dir</param>
        /// <returns>The string</returns>
        private string DirectionKey(Direction dir)
        {
            switch (dir)
            {
                case Direction.Up: return "up";
                case Direction.Down: return "down";
                case Direction.Left: return "left";
                default: return "right";
            }
        }

        /// <summary>
        /// Draws the sprite centered using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="spriteName">The sprite name</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="size">The size</param>
        /// <param name="alpha">The alpha</param>
        private void DrawSpriteCentered(UiBatch ui, string spriteName, float centerX, float centerY, float size, int alpha = 255)
        {
            Image image = GetImage(spriteName);
            if (image != null) ui.Image(image, centerX - size * 0.5f, centerY - size * 0.5f, size, size, new Color(255, 255, 255, Math.Max(0, Math.Min(255, alpha))));
        }

        /// <summary>
        /// Draws the wrapped actor using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="spriteName">The sprite name</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="tile">The tile</param>
        /// <param name="size">The size</param>
        /// <param name="alpha">The alpha</param>
        private void DrawWrappedActor(UiBatch ui, string spriteName, float tileX, float tileY, float tile, float size, int alpha = 255)
        {
            float cx = MazeX + (tileX + 0.5f) * tile;
            float cy = MazeY + (tileY + 0.5f) * tile;
            DrawSpriteCentered(ui, spriteName, cx, cy, size, alpha);
            if (cx < MazeX + tile) DrawSpriteCentered(ui, spriteName, cx + MazeGrid.Width * tile, cy, size, alpha);
            else if (cx > MazeX + MazeGrid.Width * tile - tile) DrawSpriteCentered(ui, spriteName, cx - MazeGrid.Width * tile, cy, size, alpha);
        }

        /// <summary>
        /// Draws the maze using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMaze(UiBatch ui)
        {
            MazeGrid maze = _game.Maze;
            DrawMazeWalls(ui, maze, MazeX, MazeY, Tile);

            bool showPellets = _game.State != GameState.LevelTransition;
            for (int i = 0; i < maze.Cells.Length; i++)
            {
                MazeCell cell = maze.Cells[i];
                if (!cell.HasActivePellet || !showPellets) continue;
                float cx = MazeX + (cell.X + 0.5f) * Tile, cy = MazeY + (cell.Y + 0.5f) * Tile;
                if (cell.Type == CellType.PowerPellet)
                {
                    bool bright = ((int)(_time * 5.5f)) % 2 == 0;
                    float pulse = 0.82f + 0.12f * (float)Math.Sin(_time * 9.0f);
                    DrawSpriteCentered(ui, "Sprites/power_pellet.bmp", cx, cy, Tile * (bright ? 1.02f * pulse : 0.8f), bright ? 255 : 120);
                }
                else DrawSpriteCentered(ui, "Sprites/pellet.bmp", cx, cy, Tile * 0.62f, 235);
            }

            if (_game.FruitActive && _game.State != GameState.LevelTransition)
            {
                float fx = MazeX + (maze.FruitSpawn.X + 0.5f) * Tile, fy = MazeY + (maze.FruitSpawn.Y + 0.5f) * Tile;
                float pulse = 1f + 0.06f * (float)Math.Sin(_time * 8.0f);
                DrawSpriteCentered(ui, FruitCatalog.SpriteName(_game.ActiveFruit), fx, fy, Tile * 1.18f * pulse, 255);
            }

            if (_game.State != GameState.LevelTransition)
            {
                // Pac-Man.
                Direction pacDir = _game.PacMan.CurrentDir != Direction.None ? _game.PacMan.CurrentDir
                    : (_game.PacMan.DesiredDir != Direction.None ? _game.PacMan.DesiredDir : Direction.Right);
                if (_game.State == GameState.Dying)
                {
                    float progress = 1f - Math.Max(0f, Math.Min(1f, (float)(_game.StateTimer / PacManGame.DeathDuration)));
                    int frame = Math.Max(0, Math.Min(7, (int)(progress * 8f)));
                    DrawWrappedActor(ui, "Sprites/pac_death_" + frame + ".bmp", _game.PacMan.X, _game.PacMan.Y, Tile, Tile * 1.2f);
                }
                else
                {
                    int frame = _game.PacMan.IsMoving ? (int)(_game.PacMan.AnimationDistance * 4.4f) % 4 : 0;
                    DrawWrappedActor(ui, "Sprites/pac_" + DirectionKey(pacDir) + "_" + frame + ".bmp", _game.PacMan.X, _game.PacMan.Y, Tile, Tile * 1.14f);
                }

                // Ghosts.
                for (int i = 0; i < 4; i++)
                {
                    Ghost g = _game.Ghosts[i];
                    if (!g.Active) continue;
                    string color = i == 0 ? "blinky" : i == 1 ? "pinky" : i == 2 ? "inky" : "clyde";
                    Direction gdir = g.CurrentDir != Direction.None ? g.CurrentDir : Direction.Down;
                    string dirKey = DirectionKey(gdir);
                    float bob = (g.State == GhostState.Home || g.State == GhostState.Respawning) ? (float)Math.Sin(_time * 5f + i) * 1.2f : 0f;
                    string sprite;
                    if (g.State == GhostState.Eaten || g.State == GhostState.Respawning)
                        sprite = "Sprites/ghost_eyes_" + dirKey + ".bmp";
                    else if (g.State == GhostState.Frightened)
                    {
                        int frame = ((int)(_time * 6f) + i) & 1;
                        bool blink = _game.FrightenedTimer <= 2.0 && ((int)(_time * 8f) & 1) == 0;
                        sprite = blink ? "Sprites/ghost_frightened_blink_" + frame + ".bmp" : "Sprites/ghost_frightened_" + frame + ".bmp";
                    }
                    else
                    {
                        int frame = ((int)(_time * 6f) + i) & 1;
                        sprite = "Sprites/ghost_" + color + "_" + dirKey + "_" + frame + ".bmp";
                    }
                    DrawWrappedActor(ui, sprite, g.X, g.Y, Tile, Tile * 1.2f);
                }
            }

            // Particles and floating score text.
            for (int i = 0; i < _particles.Count; i++)
            {
                EffectParticle p = _particles[i];
                float alpha = Math.Max(0f, Math.Min(1f, p.Life / Math.Max(0.01f, p.MaxLife)));
                ui.Rect(p.X - p.Size * 0.5f, p.Y - p.Size * 0.5f, p.Size, p.Size, new Color(p.Color.R, p.Color.G, p.Color.B, (int)(255 * alpha)));
            }
            for (int i = 0; i < _floating.Count; i++)
            {
                FloatingText ft = _floating[i];
                float t = 1f - Math.Max(0f, Math.Min(1f, ft.Life / Math.Max(0.01f, ft.MaxLife)));
                float alpha = Math.Max(0f, Math.Min(1f, ft.Life * 2.2f));
                float fx = MazeX + (ft.TileX + 0.5f) * Tile, fy = MazeY + (ft.TileY + 0.5f) * Tile - t * 18f;
                ui.Text(ft.Text, fx, fy, new Color(ft.Color.R, ft.Color.G, ft.Color.B, (int)(255 * alpha)), 0.78f, UiTextAlign.Center);
            }

            if (_flash > 0f) ui.Rect(MazeX, MazeY, MazePixelWidth, MazePixelHeight, new Color(255, 255, 255, (int)(_flash * 95f)));

            if (_game.State == GameState.Ready)
            {
                float rx = MazeX + MazePixelWidth * 0.5f, ry = MazeY + 17.35f * Tile;
                ui.Rect(rx - 58f, ry - 4f, 116f, 24f, new Color(0, 0, 12, 200));
                ui.Text("READY!", rx, ry, new Color(255, 226, 42, 255), 0.98f, UiTextAlign.Center);
            }

            if (_game.State == GameState.LevelTransition)
            {
                float pw = 360f, ph = 166f, pxs = MazeX + (MazePixelWidth - pw) * 0.5f, pys = MazeY + 214f;
                UiWidgets.Panel(ui, pxs, pys, pw, ph, Theme, true, true);
                ui.Text("LEVEL " + _game.Level + " COMPLETE", pxs + pw * 0.5f, pys + 18f, new Color(255, 226, 42, 255), 0.98f, UiTextAlign.Center);
                ui.Text("LEVEL SCORE  +" + _game.LastLevelScore.ToString("N0", CultureInfo.InvariantCulture), pxs + pw * 0.5f, pys + 56f, Color.White, 0.78f, UiTextAlign.Center);
                ui.Text("NEXT: LEVEL " + (_game.Level + 1), pxs + pw * 0.5f, pys + 88f, new Color(86, 206, 255, 255), 0.78f, UiTextAlign.Center);
                if (_game.Options.Mode == GameMode.TimeAttack)
                    ui.Text("BONUS  +" + (int)PacManGame.TimeAttackLevelBonus + "s  •  +" + PacManGame.TimeAttackLevelBonusScore, pxs + pw * 0.5f, pys + 116f, new Color(102, 232, 158, 255), 0.7f, UiTextAlign.Center);
                float progress = 1f - Math.Max(0f, Math.Min(1f, (float)(_game.StateTimer / PacManGame.LevelTransitionDuration)));
                UiWidgets.ProgressBar(ui, pxs + 26f, pys + 142f, pw - 52f, 10f, progress, new Color(255, 226, 42, 255), Theme);
            }
        }

        /// <summary>
        /// Draws the game screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameScreen(UiBatch ui)
        {
            if (_game == null) { GoToScreen(PacManScreen.MainMenu); return; }
            DrawMaze(ui);
            DrawTopBar(ui);
            DrawLeftPanel(ui);
            DrawRightPanel(ui);
            DrawBottomStrip(ui);
        }

        /// <summary>
        /// Draws the top bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTopBar(UiBatch ui)
        {
            UiWidgets.Panel(ui, 0f, 0f, 1280f, 64f, Theme, false, false);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 12f, 7f, 48f, 48f);
            ui.Text("PAC-MAN", 68f, 10f, new Color(255, 226, 42, 255), 1.06f, UiTextAlign.Left, false);
            ui.Text("THE MAZE MASTER", 70f, 38f, new Color(86, 206, 255, 255), 0.55f, UiTextAlign.Left, false);
            ui.Text("SCORE", 322f, 10f, new Color(140, 154, 198, 255), 0.58f);
            ui.Text(_game.Score.ToString("000000", CultureInfo.InvariantCulture), 322f, 28f, Color.White, 1.02f);
            ui.Text("HI-SCORE", 520f, 10f, new Color(140, 154, 198, 255), 0.58f);
            ui.Text(Math.Max(_config.Stats.HighScore, _game.Score).ToString("000000", CultureInfo.InvariantCulture), 520f, 28f, new Color(255, 226, 42, 255), 1.02f);
            ui.Text("LEVEL", 724f, 10f, new Color(140, 154, 198, 255), 0.58f);
            ui.Text(_game.Level.ToString("00", CultureInfo.InvariantCulture), 724f, 28f, Color.White, 1.02f);
            UiWidgets.Chip(ui, 850f, 15f, 200f, 34f, FruitCatalog.ModeName(_game.Options.Mode), Theme, new Color(86, 206, 255, 255), 0.66f);
            if (Button(ui, 1132f, 15f, 120f, 34f, _paused ? "PAUSED" : "PAUSE", _paused, !_game.GameEnded, 0.68f)) TogglePause();
        }

        /// <summary>
        /// Draws the left panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLeftPanel(UiBatch ui)
        {
            UiWidgets.Panel(ui, LeftPanelX, SidePanelY, SidePanelWidth, SidePanelHeight, Theme, false, true);
            float x = LeftPanelX + 18f, right = LeftPanelX + SidePanelWidth - 18f;
            ui.Text("SCORE", x, SidePanelY + 12f, new Color(140, 154, 198, 255), 0.58f);
            ui.Text(_game.Score.ToString("N0", CultureInfo.InvariantCulture), x, SidePanelY + 30f, Color.White, 1.28f);
            ui.Text("HIGH SCORE", x, SidePanelY + 70f, new Color(140, 154, 198, 255), 0.58f);
            ui.Text(Math.Max(_config.Stats.HighScore, _game.Score).ToString("N0", CultureInfo.InvariantCulture), x, SidePanelY + 88f, new Color(255, 226, 42, 255), 1.02f);
            ui.Rect(x, SidePanelY + 122f, SidePanelWidth - 36f, 1f, new Color(54, 104, 255, 150));

            ui.Text("LIVES", x, SidePanelY + 136f, new Color(140, 154, 198, 255), 0.58f);
            int livesShown = Math.Min(5, _game.Lives);
            if (_game.Lives <= 0) ui.Text("0", right, SidePanelY + 132f, new Color(255, 82, 102, 255), 0.86f, UiTextAlign.Right);
            for (int i = 0; i < livesShown; i++)
            {
                Image pac = GetImage("Sprites/pac_right_2.bmp");
                if (pac != null) ui.Image(pac, x + 62f + i * 28f, SidePanelY + 130f, 26f, 26f);
            }
            if (_game.Lives > 5) ui.Text("x" + _game.Lives, right, SidePanelY + 134f, Color.White, 0.7f, UiTextAlign.Right);

            ui.Text("LEVEL " + _game.Level.ToString("00", CultureInfo.InvariantCulture) + "  •  " + FruitCatalog.ModeName(_game.Options.Mode).ToUpperInvariant(), x, SidePanelY + 172f, new Color(86, 206, 255, 255), 0.66f);
            if (_game.Options.Mode == GameMode.GhostChallenge && _game.Challenge != null)
            {
                DrawWrapped(ui, _game.Challenge.Name + ": " + _game.Challenge.ObjectiveText(), x, SidePanelY + 194f, SidePanelWidth - 36f, new Color(255, 226, 42, 255), 0.66f, 2);
            }
            else if (_game.Options.Mode == GameMode.TimeAttack)
                DrawWrapped(ui, "Countdown " + TimerText(_game.TimeRemaining) + "  •  clear bonus +15s, +1000", x, SidePanelY + 194f, SidePanelWidth - 36f, new Color(170, 186, 226, 255), 0.64f, 2);
            else if (_game.Options.Mode == GameMode.CustomMaze)
                DrawWrapped(ui, "Maze: " + FruitCatalog.VariantName(_game.Maze.Variant) + "  •  " + _game.Options.Difficulty + " preset", x, SidePanelY + 194f, SidePanelWidth - 36f, new Color(170, 186, 226, 255), 0.64f, 2);
            else
                DrawWrapped(ui, _game.LevelConfig.Fruit + " fruit this level  •  extra life at " + _game.LevelConfig.ExtraLifeAt.ToString("N0", CultureInfo.InvariantCulture), x, SidePanelY + 194f, SidePanelWidth - 36f, new Color(170, 186, 226, 255), 0.64f, 2);

            float y = SidePanelY + 238f;
            DrawHudRow(ui, "PELLETS LEFT", _game.PelletsRemaining.ToString(CultureInfo.InvariantCulture), x, y, right, new Color(255, 226, 42, 255));
            y += 34f;
            ui.Text("FRUIT", x, y, new Color(140, 154, 198, 255), 0.6f);
            Image fruit = GetImage(FruitCatalog.SpriteName(_game.LevelConfig.Fruit));
            if (fruit != null) ui.Image(fruit, x + 58f, y - 6f, 30f, 30f);
            ui.Text(FruitCatalog.Name(_game.LevelConfig.Fruit) + "  " + FruitCatalog.Value(_game.LevelConfig.Fruit).ToString("N0", CultureInfo.InvariantCulture) + " pts" + (_game.FruitActive ? "  (ON BOARD " + _game.FruitTimeRemaining.ToString("0.0", CultureInfo.InvariantCulture) + "s)" : string.Empty),
                x + 100f, y + 2f, _game.FruitActive ? new Color(255, 156, 220, 255) : new Color(206, 214, 240, 255), 0.62f);
            y += 40f;
            ui.Text("POWER MODE", x, y, new Color(140, 154, 198, 255), 0.6f);
            ui.Text(_game.FrightenedActive ? _game.FrightenedTimer.ToString("0.0", CultureInfo.InvariantCulture) + "s" : "OFF", right, y, _game.FrightenedActive ? new Color(86, 206, 255, 255) : new Color(140, 154, 198, 255), 0.68f, UiTextAlign.Right);
            float powerFraction = _game.FrightenedActive && _game.FrightenedDuration > 0.0 ? (float)(_game.FrightenedTimer / _game.FrightenedDuration) : 0f;
            UiWidgets.ProgressBar(ui, x, y + 20f, SidePanelWidth - 36f, 10f, powerFraction, new Color(86, 206, 255, 255), Theme);
            y += 44f;
            ui.Text("GHOST PHASE", x, y, new Color(140, 154, 198, 255), 0.6f);
            string phase = _game.FrightenedActive ? "PAUSED BY POWER" : (_game.CurrentPhaseIsScatter ? "SCATTER" : "CHASE");
            string timer = _game.FrightenedActive ? string.Empty : "  " + (double.IsInfinity(_game.PhaseTimer) ? "--" : _game.PhaseTimer.ToString("0.0", CultureInfo.InvariantCulture) + "s");
            ui.Text(phase + timer, right, y, _game.CurrentPhaseIsScatter ? new Color(86, 206, 255, 255) : new Color(255, 120, 132, 255), 0.68f, UiTextAlign.Right);
            y += 34f;
            ui.Rect(x, y - 6f, SidePanelWidth - 36f, 1f, new Color(54, 104, 255, 150));
            y += 6f;
            if (_game.Options.Mode == GameMode.GhostChallenge && _game.Challenge != null)
            {
                DrawWrapped(ui, "Ghosts eaten: " + _game.GhostsEatenTotal + (_game.Challenge.GhostsEatenTarget > 0 ? " / " + _game.Challenge.GhostsEatenTarget : string.Empty) +
                            "  •  Chain: " + _game.GhostChain + (_game.Challenge.MaxChainTarget > 0 ? " / " + _game.Challenge.MaxChainTarget : string.Empty) +
                            (_game.Challenge.SurviveSeconds > 0 ? "  •  Survival: " + _game.ElapsedTime.ToString("0.0", CultureInfo.InvariantCulture) + " / " + _game.Challenge.SurviveSeconds.ToString("0", CultureInfo.InvariantCulture) + "s" : string.Empty),
                    x, y, SidePanelWidth - 36f, new Color(170, 186, 226, 255), 0.62f, 3);
                y += 58f;
            }
            else
            {
                DrawHudRow(ui, "Ghosts eaten", _game.GhostsEatenTotal.ToString(CultureInfo.InvariantCulture), x, y, right, Color.White);
                y += 24f;
                DrawHudRow(ui, "Fruits collected", _game.FruitsCollectedTotal.ToString(CultureInfo.InvariantCulture), x, y, right, Color.White);
                y += 24f;
                DrawHudRow(ui, "Best chain", _game.MaxGhostChain.ToString(CultureInfo.InvariantCulture), x, y, right, Color.White);
                y += 24f;
                DrawHudRow(ui, "Run time", TimerText(_game.ElapsedTime), x, y, right, Color.White);
                y += 28f;
            }
            ui.Rect(x, SidePanelY + 510f, SidePanelWidth - 36f, 1f, new Color(54, 104, 255, 150));
            ui.Text("CONTROLS", x, SidePanelY + 522f, new Color(86, 206, 255, 255), 0.6f);
            ui.Text("Arrows / WASD  move Pac-Man", x, SidePanelY + 542f, new Color(176, 190, 228, 255), 0.62f);
            ui.Text("ESC pause  •  ENTER restart result", x, SidePanelY + 560f, new Color(176, 190, 228, 255), 0.62f);
            ui.Text("Power 50  •  Ghosts 200-1600", x, SidePanelY + 578f, new Color(176, 190, 228, 255), 0.62f);
        }

        /// <summary>
        /// Draws the hud row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="right">The right</param>
        /// <param name="valueColor">The value color</param>
        private void DrawHudRow(UiBatch ui, string label, string value, float x, float y, float right, Color valueColor)
        {
            ui.Text(label, x, y, new Color(140, 154, 198, 255), 0.62f);
            ui.Text(value, right, y, valueColor, 0.7f, UiTextAlign.Right);
        }

        /// <summary>
        /// Timers the text using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        private static string TimerText(double seconds)
        {
            if (double.IsNaN(seconds) || seconds < 0) seconds = 0;
            int total = (int)Math.Floor(seconds);
            return (total / 60).ToString("00", CultureInfo.InvariantCulture) + ":" + (total % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Ghosts the state label using the specified g
        /// </summary>
        /// <param name="g">The </param>
        /// <returns>The string</returns>
        private string GhostStateLabel(Ghost g)
        {
            switch (g.State)
            {
                case GhostState.Home: return "HOME";
                case GhostState.Exiting: return "EXITING";
                case GhostState.Scatter: return "SCATTER";
                case GhostState.Chase: return "CHASE";
                case GhostState.Frightened: return "FRIGHTENED";
                case GhostState.Eaten: return "EYES";
                default: return "RESPAWNING";
            }
        }

        /// <summary>
        /// Draws the right panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawRightPanel(UiBatch ui)
        {
            UiWidgets.Panel(ui, RightPanelX, SidePanelY, SidePanelWidth, SidePanelHeight, Theme, false, true);
            float x = RightPanelX + 18f, right = RightPanelX + SidePanelWidth - 18f;
            ui.Text("GHOST TEAM", x, SidePanelY + 12f, new Color(86, 206, 255, 255), 0.68f);
            if (_config.Settings.ShowGhostStates)
            {
                string[] colors = { "blinky", "pinky", "inky", "clyde" };
                string[] titles = { "Blinky", "Pinky", "Inky", "Clyde" };
                for (int i = 0; i < 4; i++)
                {
                    Ghost g = _game.Ghosts[i];
                    float y = SidePanelY + 42f + i * 54f;
                    if (!g.Active)
                    {
                        ui.Text(titles[i], x, y + 8f, new Color(110, 122, 160, 255), 0.7f);
                        ui.Text("INACTIVE", right, y + 8f, new Color(110, 122, 160, 255), 0.62f, UiTextAlign.Right);
                        continue;
                    }
                    Image icon = GetImage("Sprites/ghost_" + colors[i] + "_right_0.bmp");
                    if (icon != null) ui.Image(icon, x - 2f, y - 2f, 38f, 38f);
                    ui.Text(titles[i], x + 42f, y + 2f, Color.White, 0.72f);
                    Color stateColor = g.State == GhostState.Frightened ? new Color(86, 206, 255, 255) :
                        g.State == GhostState.Eaten || g.State == GhostState.Respawning || g.State == GhostState.Home ? new Color(150, 166, 210, 255) :
                        g.State == GhostState.Exiting ? new Color(255, 164, 54, 255) : new Color(255, 120, 132, 255);
                    string state = GhostStateLabel(g);
                    if (g.Id == GhostId.Blinky && (g.State == GhostState.Chase || g.State == GhostState.Scatter))
                    {
                        if (_game.PelletsRemaining <= _game.LevelConfig.Elroy2Dots) state += " • ELROY 2";
                        else if (_game.PelletsRemaining <= _game.LevelConfig.Elroy1Dots) state += " • ELROY";
                    }
                    ui.Text(state, right, y + 4f, stateColor, 0.62f, UiTextAlign.Right);
                    string trait = i == 0 ? "Direct chaser" : i == 1 ? "Four tiles ahead (Up quirk)" : i == 2 ? "Vector through Blinky" : "Chases far / retreats near";
                    ui.Text(trait, x + 42f, y + 24f, new Color(146, 160, 200, 255), 0.58f);
                }
            }
            else
            {
                DrawWrapped(ui, "Ghost state panel is hidden in Settings. The four ghosts still use their distinct classic personalities.", x, SidePanelY + 46f, SidePanelWidth - 36f, new Color(150, 166, 210, 255), 0.68f, 4);
            }
            float sy = SidePanelY + 270f;
            ui.Rect(x, sy - 6f, SidePanelWidth - 36f, 1f, new Color(54, 104, 255, 150));
            ui.Text("FRUIT PROGRESS", x, sy + 4f, new Color(86, 206, 255, 255), 0.68f);
            Image fruit = GetImage(FruitCatalog.SpriteName(_game.LevelConfig.Fruit));
            if (fruit != null) ui.Image(fruit, x, sy + 28f, 34f, 34f);
            ui.Text(FruitCatalog.Name(_game.LevelConfig.Fruit), x + 44f, sy + 30f, Color.White, 0.72f);
            ui.Text(FruitCatalog.Value(_game.LevelConfig.Fruit).ToString("N0", CultureInfo.InvariantCulture) + " pts", right, sy + 32f, new Color(255, 226, 42, 255), 0.7f, UiTextAlign.Right);
            ui.Text("Dots eaten  " + _game.Maze.DotsEaten + " / " + _game.Maze.TotalPellets, x, sy + 74f, new Color(176, 190, 228, 255), 0.64f);
            ui.Text("Spawns at " + _game.LevelConfig.FruitThresholds[0] + " and " + _game.LevelConfig.FruitThresholds[1] + " dots", x, sy + 96f, new Color(146, 160, 200, 255), 0.6f);
            UiWidgets.ProgressBar(ui, x, sy + 122f, SidePanelWidth - 36f, 10f, _game.Maze.TotalPellets > 0 ? (float)_game.Maze.DotsEaten / _game.Maze.TotalPellets : 0f, new Color(255, 156, 220, 255), Theme);

            float ty = SidePanelY + 432f;
            ui.Rect(x, ty - 6f, SidePanelWidth - 36f, 1f, new Color(54, 104, 255, 150));
            ui.Text("STATUS", x, ty + 4f, new Color(86, 206, 255, 255), 0.68f);
            string status = _game.State == GameState.Ready ? "READY" : _game.State == GameState.Playing ? (_game.FrightenedActive ? "FRIGHTENED GHOSTS" : "PLAYING") :
                _game.State == GameState.Dying ? "DYING" : _game.State == GameState.LevelTransition ? "LEVEL TRANSITION" :
                _game.State == GameState.ChallengeWon ? "CHALLENGE COMPLETE" : _game.ChallengeFailed ? "CHALLENGE FAILED" : "GAME OVER";
            ui.Text(status, x, ty + 28f, _game.GameEnded ? new Color(255, 120, 132, 255) : new Color(255, 226, 42, 255), 0.72f);
            if (_game.HasTimeLimit) ui.Text("Time left  " + TimerText(_game.TimeRemaining), x, ty + 54f, _game.TimeRemaining <= 15 ? new Color(255, 82, 102, 255) : Color.White, 0.68f);
            ui.Text("Eaten " + _game.GhostsEatenTotal + "  •  Chain " + _game.GhostChain + " / max " + _game.MaxGhostChain, x, ty + 80f, new Color(176, 190, 228, 255), 0.62f);
            ui.Text("Run time " + TimerText(_game.ElapsedTime), x, ty + 102f, new Color(146, 160, 200, 255), 0.62f);
        }

        /// <summary>
        /// Draws the bottom strip using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBottomStrip(UiBatch ui)
        {
            UiWidgets.Panel(ui, 24f, 682f, 1232f, 34f, Theme, false, false);
            ui.Text("ARROWS / " + (_config.Settings.AlternativeControls ? "WASD" : "ARROWS") + " move  •  ESC pause  •  ENTER restart result", 40f, 694f, new Color(160, 178, 224, 255), 0.62f);
            string tip = _game.State == GameState.Playing && _game.FrightenedActive
                ? "POWER MODE  •  eat ghosts for 200 / 400 / 800 / 1600"
                : "Eat every pellet  •  power pellets turn ghosts blue  •  fruit at 70 and 170 dots";
            ui.Text(tip, 1240f, 694f, new Color(255, 156, 220, 255), 0.62f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the pause overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseOverlay(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, 1280f, 720f, 172, new Color(0, 0, 0, 255));
            float x = 404f, y = 108f, w = 472f, h = 504f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            ui.Text("PAUSED", x + 28f, y + 20f, new Color(255, 226, 42, 255), 1.3f);
            ui.Text(FruitCatalog.ModeName(_game.Options.Mode) + "  •  Level " + _game.Level + "  •  Score " + _game.Score.ToString("N0", CultureInfo.InvariantCulture), x + 28f, y + 62f, new Color(176, 190, 228, 255), 0.66f);
            ui.Rect(x + 28f, y + 86f, w - 56f, 1f, new Color(54, 104, 255, 160));
            float by = y + 104f;
            if (Button(ui, x + 28f, by, w - 56f, 40f, "RESUME", true, true, 0.84f, true)) { ResumeGame(); return; }
            by += 50f;
            if (Button(ui, x + 28f, by, w - 56f, 38f, "RESTART", false, true, 0.78f, true)) { RestartCurrent(); return; }
            by += 48f;
            if (Button(ui, x + 28f, by, w - 56f, 38f, "MAIN MENU", false, true, 0.78f, true)) { LeaveGameToMenu(); return; }
            by += 52f;
            ui.Rect(x + 28f, by, w - 56f, 1f, new Color(54, 104, 255, 160));
            ui.Text("CONTROLS", x + 28f, by + 14f, new Color(86, 206, 255, 255), 0.68f);
            string[] controls =
            {
                "Arrow keys (and WASD if enabled): move Pac-Man",
                "ESC: resume    R: restart    M: main menu",
                "Enter / Space: restart after Game Over or challenge result",
                "F11: fullscreen    •    Pause freezes simulation and timers"
            };
            for (int i = 0; i < controls.Length; i++) ui.Text(controls[i], x + 28f, by + 42f + i * 28f, Color.White, 0.66f);
        }

        /// <summary>
        /// Draws the result overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawResultOverlay(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, 1280f, 720f, 176, new Color(0, 0, 0, 255));
            float x = 372f, y = 84f, w = 536f, h = 568f;
            UiWidgets.Panel(ui, x, y, w, h, Theme, true, true);
            bool challenge = _game.Options.Mode == GameMode.GhostChallenge;
            bool won = _game.State == GameState.ChallengeWon;
            bool challengeFailed = _game.ChallengeFailed;
            string title;
            Color titleColor;
            if (challenge && won) { title = "CHALLENGE COMPLETE!"; titleColor = new Color(102, 232, 158, 255); }
            else if (challenge) { title = "CHALLENGE FAILED"; titleColor = new Color(255, 90, 110, 255); }
            else if (_game.TimeExpired) { title = "TIME UP!"; titleColor = new Color(255, 90, 110, 255); }
            else { title = "GAME OVER"; titleColor = new Color(255, 90, 110, 255); }
            ui.Text(title, x + 28f, y + 20f, titleColor, 1.32f);
            ui.Text(FruitCatalog.ModeName(_game.Options.Mode) + (_game.Options.Mode == GameMode.GhostChallenge && _game.Challenge != null ? "  •  " + _game.Challenge.Name : string.Empty), x + 28f, y + 64f, new Color(86, 206, 255, 255), 0.72f);
            if (challenge && _game.Challenge != null)
                DrawWrapped(ui, _game.Challenge.ObjectiveText() + "  —  " + _game.Challenge.Description, x + 28f, y + 92f, w - 56f, new Color(176, 190, 228, 255), 0.66f, 2);
            float ly = y + (challenge ? 132f : 104f);
            UiWidgets.Panel(ui, x + 22f, ly, w - 44f, 238f, Theme, false, false);
            float lx = x + 36f, lw = w - 72f;
            DrawResultLine(ui, "Final score", _game.Score.ToString("N0", CultureInfo.InvariantCulture), lx, ly + 12f, lw, new Color(255, 226, 42, 255));
            DrawResultLine(ui, "High score", _config.Stats.HighScore.ToString("N0", CultureInfo.InvariantCulture), lx, ly + 42f, lw, Color.White);
            if (_lastNewHighScore) ui.Text("NEW HIGH SCORE!", x + 28f, ly + 70f, new Color(255, 156, 220, 255), 0.8f);
            DrawResultLine(ui, challenge ? "Result" : "Level reached", challenge ? (won ? "Objective complete" : challengeFailed ? "Failed" : "Ended") : _game.Level.ToString(CultureInfo.InvariantCulture), lx, ly + 100f, lw, Color.White);
            DrawResultLine(ui, "Levels cleared", _game.LevelsCleared.ToString(CultureInfo.InvariantCulture), lx, ly + 128f, lw, Color.White);
            DrawResultLine(ui, "Ghosts eaten / best chain", _game.GhostsEatenTotal + "  /  " + _game.MaxGhostChain, lx, ly + 156f, lw, Color.White);
            DrawResultLine(ui, "Fruits collected", _game.FruitsCollectedTotal.ToString(CultureInfo.InvariantCulture), lx, ly + 184f, lw, Color.White);
            DrawResultLine(ui, "Run time", TimerText(_game.ElapsedTime) + "  •  lives left " + _game.Lives, lx, ly + 212f, lw, Color.White);
            if (_lastResult == null) { _lastResult = _game.CreateResult(); }
            float by = y + 414f;
            if (Button(ui, x + 26f, by, 234f, 42f, "PLAY AGAIN", true, true, 0.86f, true)) { RestartCurrent(); return; }
            if (Button(ui, x + 276f, by, 234f, 42f, "MAIN MENU", false, true, 0.8f, true)) { GoToScreen(PacManScreen.MainMenu); return; }
            by += 54f;
            ui.Text("Scores, statistics and history were saved locally.", x + 28f, by, new Color(150, 166, 210, 255), 0.64f);
            ui.Text("ENTER / SPACE  restart     ESC  main menu", x + 28f, by + 26f, new Color(130, 146, 198, 255), 0.62f);
        }

        /// <summary>
        /// Draws the result line using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="valueColor">The value color</param>
        private void DrawResultLine(UiBatch ui, string label, string value, float x, float y, float width, Color valueColor)
        {
            ui.Text(label, x, y, new Color(150, 166, 210, 255), 0.66f);
            ui.Text(value, x + width, y, valueColor, 0.68f, UiTextAlign.Right);
        }
    }
}
