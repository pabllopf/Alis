// --------------------------------------------------------------------------
//  File:PacManDirector.Render.cs
//  Alis: PAC-MAN THE MAZE MASTER - main menu, modes, challenges, custom maze, scores, instructions and settings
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
        private void Label(UiBatch ui, string text, float x, float y, Color color, float scale = 0.72f, UiTextAlign align = UiTextAlign.Left, bool shadow = true)
        {
            ui.Text(text ?? string.Empty, x, y, color, Math.Max(0.62f, scale), align, shadow);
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
            float lineHeight = 15.5f * Math.Max(0.7f, scale) / 0.72f;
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
        /// <param name="force">The force</param>
        /// <returns>The bool</returns>
        private bool Button(UiBatch ui, float x, float y, float w, float h, string label, bool selected = false, bool enabled = true,
            float scale = 0.74f, bool force = false)
        {
            bool clickable = force || !_blockUiInput;
            bool hover = clickable && Hover(x, y, w, h);
            UiWidgets.Button(ui, x, y, w, h, label, selected, hover && enabled, Theme, Math.Max(0.65f, scale), enabled && clickable);
            if (enabled && hover && _leftPressed && clickable)
            {
                _leftPressed = false;
                Sfx("Audio/sfx_button.wav", 0.55f, true);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Cards the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="selected">The selected</param>
        /// <returns>The bool</returns>
        private bool Card(UiBatch ui, float x, float y, float w, float h, bool selected)
        {
            bool hover = !_blockUiInput && Hover(x, y, w, h);
            UiWidgets.Panel(ui, x, y, w, h, Theme, selected || hover, false);
            if (hover && _leftPressed)
            {
                _leftPressed = false;
                Sfx("Audio/sfx_button.wav", 0.5f, true);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Draws the game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="viewport">The viewport</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            bool overlay = _screen == PacManScreen.Game && _game != null && (_paused || _game.GameEnded);
            _blockUiInput = overlay;
            ui.Rect(0f, 0f, 1280f, 720f, new Color(0, 0, 2, 255));
            Image bg = GetImage("Backgrounds/bg_arcade.bmp");
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, 1280f, 720f);
            ui.Rect(0f, 0f, 1280f, 720f, new Color(0, 0, 4, _screen == PacManScreen.Game ? 115 : 70));
            switch (_screen)
            {
                case PacManScreen.MainMenu: DrawMainMenu(ui); break;
                case PacManScreen.GameModes: DrawGameModes(ui); break;
                case PacManScreen.GhostChallenges: DrawGhostChallenges(ui); break;
                case PacManScreen.CustomMaze: DrawCustomMaze(ui); break;
                case PacManScreen.HighScores: DrawHighScores(ui); break;
                case PacManScreen.Instructions: DrawInstructions(ui); break;
                case PacManScreen.Settings: DrawSettings(ui); break;
                case PacManScreen.Game: DrawGameScreen(ui); break;
            }
            if (_screenFade > 0f) ui.Rect(0f, 0f, 1280f, 720f, new Color(0, 0, 0, (int)(235f * _screenFade * _screenFade)));
            if (overlay)
            {
                if (_paused) DrawPauseOverlay(ui);
                else if (_game != null && _game.GameEnded) DrawResultOverlay(ui);
            }
            if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText)) DrawToast(ui);
        }

        /// <summary>
        /// Draws the toast using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawToast(UiBatch ui)
        {
            float w = Math.Min(760f, 70f + BitmapFont.MeasureWidth(_toastText, 0.72f));
            float x = 640f - w * 0.5f;
            UiWidgets.Panel(ui, x, 692f, w, 30f, Theme, true, true);
            ui.Text(_toastText, 640f, 700f, new Color(255, 240, 150, 255), 0.72f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the menu header using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="title">The title</param>
        /// <param name="subtitle">The subtitle</param>
        private void DrawMenuHeader(UiBatch ui, string title, string subtitle)
        {
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 28f, 12f, 54f, 54f);
            DrawArcadeTitle(ui, title, 94f, 16f, 1.28f);
            ui.Text(subtitle, 96f, 52f, new Color(170, 190, 240, 255), 0.66f);
            ui.Rect(0f, 70f, 1280f, 2f, BlueLine);
            ui.Text("HI-SCORE  " + _config.Stats.HighScore.ToString("N0", CultureInfo.InvariantCulture), 1240f, 28f, new Color(255, 226, 42, 255), 0.78f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the arcade title using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="text">The text</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="scale">The scale</param>
        private void DrawArcadeTitle(UiBatch ui, string text, float x, float y, float scale)
        {
            // Layered offset shadow gives the classic marquee feel.
            ui.Text(text, x + 2f, y + 3f, new Color(0, 0, 64, 220), scale, UiTextAlign.Left, false);
            ui.Text(text, x + 4f, y + 5f, new Color(200, 46, 46, 200), scale, UiTextAlign.Left, false);
            ui.Text(text, x, y, new Color(255, 226, 42, 255), scale, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the demo maze using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="maze">The maze</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="tile">The tile</param>
        private void DrawDemoMaze(UiBatch ui, MazeGrid maze, float x, float y, float tile)
        {
            DrawMazeWalls(ui, maze, x, y, tile);
            for (int i = 0; i < maze.Cells.Length; i++)
            {
                MazeCell cell = maze.Cells[i];
                if (!cell.HasActivePellet) continue;
                Image pellet = GetImage(cell.Type == CellType.PowerPellet ? "Sprites/power_pellet.bmp" : "Sprites/pellet.bmp");
                float size = cell.Type == CellType.PowerPellet ? tile * 0.95f : tile * 0.56f;
                float cx = x + (cell.X + 0.5f) * tile - size * 0.5f;
                float cy = y + (cell.Y + 0.5f) * tile - size * 0.5f;
                if (pellet != null) ui.Image(pellet, cx, cy, size, size, new Color(255, 255, 255, cell.Type == CellType.PowerPellet ? 235 : 190));
            }
            Image pacImg = GetImage("Sprites/pac_right_2.bmp");
            if (pacImg != null) ui.Image(pacImg, x + (maze.PacStart.X - 0.05f) * tile, y + (maze.PacStart.Y - 0.05f) * tile, tile * 1.12f, tile * 1.12f);
            string[] ghostNames = { "blinky", "pinky", "inky", "clyde" };
            string[] dirs = { "left", "up", "down", "right" };
            for (int i = 0; i < 4; i++)
            {
                Image ghost = GetImage("Sprites/ghost_" + ghostNames[i] + "_" + dirs[i] + "_0.bmp");
                TilePoint start = maze.GhostStarts[i];
                if (ghost != null) ui.Image(ghost, x + (start.X - 0.08f) * tile, y + (start.Y - 0.08f) * tile, tile * 1.16f, tile * 1.16f);
            }
            Image fruit = GetImage("Sprites/fruit_cherry.bmp");
            if (fruit != null) ui.Image(fruit, x + (maze.FruitSpawn.X - 0.04f) * tile, y + (maze.FruitSpawn.Y - 0.04f) * tile, tile * 1.1f, tile * 1.1f);
            DrawMazeFrame(ui, x, y, tile);
        }

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 36f, 22f, 92f, 92f);
            DrawArcadeTitle(ui, "PAC-MAN", 136f, 24f, 2.05f);
            ui.Text("THE MAZE MASTER", 140f, 90f, new Color(86, 206, 255, 255), 1.02f);
            ui.Text("EAT  •  CHASE  •  SURVIVE", 590f, 44f, new Color(180, 194, 236, 255), 0.7f);

            UiWidgets.Panel(ui, 36f, 142f, 380f, 520f, Theme, false, true);
            string[] items = { "PLAY", "GAME MODES", "HIGH SCORES", "INSTRUCTIONS", "SETTINGS", "EXIT" };
            for (int i = 0; i < items.Length; i++)
            {
                bool primary = i == 0;
                if (Button(ui, 58f, 166f + i * 72f, 336f, 48f, items[i], primary, true, primary ? 0.98f : 0.82f))
                {
                    switch (i)
                    {
                        case 0: StartMode(GameMode.ClassicArcade); break;
                        case 1: GoToScreen(PacManScreen.GameModes); break;
                        case 2: GoToScreen(PacManScreen.HighScores); break;
                        case 3: GoToScreen(PacManScreen.Instructions); break;
                        case 4: GoToScreen(PacManScreen.Settings); break;
                        default: Context?.Exit(); break;
                    }
                }
            }
            ui.Text("ARCADE EDITION", 226f, 616f, new Color(255, 156, 220, 255), 0.66f, UiTextAlign.Center);

            DrawDemoMaze(ui, _demoMaze, 540f, 120f, 16f);

            UiWidgets.Panel(ui, 1022f, 120f, 220f, 480f, Theme, false, true);
            ui.Text("HIGH SCORE", 1040f, 136f, new Color(140, 154, 198, 255), 0.66f);
            ui.Text(_config.Stats.HighScore.ToString("N0", CultureInfo.InvariantCulture), 1040f, 158f, new Color(255, 226, 42, 255), 1.22f);
            ui.Rect(1040f, 196f, 184f, 1f, new Color(54, 104, 255, 160));
            ui.Text("PROFILE", 1040f, 210f, new Color(86, 206, 255, 255), 0.66f);
            ui.Text("Games  " + _config.Stats.GamesPlayed, 1040f, 236f, Color.White, 0.68f);
            ui.Text("Completed  " + _config.Stats.GamesCompleted, 1040f, 260f, Color.White, 0.68f);
            ui.Text("Levels cleared  " + _config.Stats.TotalLevelsCleared, 1040f, 284f, Color.White, 0.68f);
            ui.Text("Ghosts eaten  " + _config.Stats.GhostsEaten, 1040f, 308f, Color.White, 0.68f);
            ui.Text("Fruits  " + _config.Stats.FruitsCollected, 1040f, 332f, Color.White, 0.68f);
            ui.Text("Best chain  " + _config.Stats.MaxGhostChain, 1040f, 356f, Color.White, 0.68f);
            ui.Rect(1040f, 386f, 184f, 1f, new Color(54, 104, 255, 160));
            ui.Text("HOW TO PLAY", 1040f, 400f, new Color(86, 206, 255, 255), 0.66f);
            DrawWrapped(ui, "Eat every dot. Power pellets turn ghosts blue and edible. Chain ghosts for 200, 400, 800 and 1600 points.", 1040f, 426f, 184f, new Color(206, 214, 240, 255), 0.68f, 5);
            DrawWrapped(ui, "Arrow keys move. WASD also works when enabled in Settings. ESC pauses.", 1040f, 512f, 184f, new Color(150, 166, 210, 255), 0.64f, 4);
            ui.Text("F11 FULLSCREEN", 640f, 690f, new Color(130, 146, 198, 255), 0.66f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the game modes using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameModes(UiBatch ui)
        {
            DrawMenuHeader(ui, "GAME MODES", "Choose an arcade ruleset. Classic Arcade stays faithful to the original timings and scoring.");
            GameMode[] modes = { GameMode.ClassicArcade, GameMode.Endless, GameMode.TimeAttack, GameMode.CustomMaze, GameMode.GhostChallenge };
            for (int i = 0; i < modes.Length; i++)
            {
                GameMode mode = modes[i];
                float x = 44f + (i % 2) * 608f;
                float y = 96f + (i / 2) * 188f;
                UiWidgets.Panel(ui, x, y, 588f, 172f, Theme, false, true);
                ui.Text(FruitCatalog.ModeName(mode).ToUpperInvariant(), x + 20f, y + 12f, new Color(255, 226, 42, 255), 0.92f);
                DrawWrapped(ui, FruitCatalog.ModeDescription(mode), x + 20f, y + 42f, 548f, new Color(222, 228, 248, 255), 0.68f, 3);
                string detail;
                if (mode == GameMode.GhostChallenge) detail = GhostChallengeCatalog.All.Count + " focused challenges: feasts, chains, survival and maze clears";
                else if (mode == GameMode.TimeAttack) detail = "120-second countdown  •  +15s and +1000 when a maze is cleared";
                else if (mode == GameMode.CustomMaze) detail = "Maze openings  •  Easy / Normal / Hard / Expert  •  lives  •  starting level";
                else detail = "3 lives  •  extra life at 10,000  •  classic scatter/chase schedule";
                ui.Text(detail, x + 20f, y + 106f, new Color(150, 170, 218, 255), 0.64f);
                string label = mode == GameMode.GhostChallenge ? "OPEN CHALLENGES" : mode == GameMode.CustomMaze ? "CONFIGURE MAZE" : "START " + FruitCatalog.ModeName(mode).ToUpperInvariant();
                if (Button(ui, x + 20f, y + 126f, 280f, 34f, label, true, true, 0.68f))
                {
                    if (mode == GameMode.GhostChallenge) GoToScreen(PacManScreen.GhostChallenges);
                    else if (mode == GameMode.CustomMaze) GoToScreen(PacManScreen.CustomMaze);
                    else StartMode(mode);
                }
            }
            if (Button(ui, 44f, 656f, 200f, 38f, "BACK", false, true, 0.78f)) GoToScreen(PacManScreen.MainMenu);
            ui.Text("Classic Arcade and Endless share classic mechanics; Endless grants an extra life every five cleared levels.", 740f, 668f, new Color(130, 146, 198, 255), 0.62f);
        }

        /// <summary>
        /// Draws the ghost challenges using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGhostChallenges(UiBatch ui)
        {
            DrawMenuHeader(ui, "GHOST CHALLENGES", "Five objective-based trials built around ghost patterns, power pellets and survival.");
            IReadOnlyList<GhostChallengeDefinition> all = GhostChallengeCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                GhostChallengeDefinition def = all[i];
                float x = 44f + (i % 2) * 608f;
                float y = 96f + (i / 2) * 186f;
                UiWidgets.Panel(ui, x, y, 588f, 170f, Theme, false, true);
                ui.Text(def.Name.ToUpperInvariant(), x + 20f, y + 12f, new Color(86, 206, 255, 255), 0.9f);
                ui.Text("OBJECTIVE: " + def.ObjectiveText(), x + 20f, y + 42f, new Color(255, 226, 42, 255), 0.66f);
                DrawWrapped(ui, def.Description, x + 20f, y + 68f, 548f, new Color(222, 228, 248, 255), 0.68f, 2);
                string info = "Lives: " + def.Lives + "  •  " + (def.TimeLimitSeconds > 0 ? "Time limit: " + (int)def.TimeLimitSeconds + "s" : "No time limit") + "  •  " + (def.FailOnDeath ? "Any death fails" : "Lives decide defeat");
                ui.Text(info, x + 20f, y + 112f, new Color(150, 170, 218, 255), 0.64f);
                if (Button(ui, x + 20f, y + 132f, 220f, 30f, "START CHALLENGE", true, true, 0.66f)) StartChallenge(def);
            }
            if (Button(ui, 44f, 664f, 200f, 36f, "BACK", false, true, 0.78f)) GoToScreen(PacManScreen.GameModes);
        }

        /// <summary>
        /// Draws the custom maze using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCustomMaze(UiBatch ui)
        {
            DrawMenuHeader(ui, "CUSTOM MAZE", "Configure maze openings, speed/frightened preset, starting lives and starting level.");
            UiWidgets.Panel(ui, 44f, 100f, 600f, 580f, Theme, false, true);
            ui.Text("MAZE VARIANT", 66f, 116f, new Color(86, 206, 255, 255), 0.66f);
            if (Button(ui, 66f, 142f, 44f, 36f, "<", false, true, 0.82f)) _customVariant = (MazeVariant)(((int)_customVariant + 2) % 3);
            ui.Text(FruitCatalog.VariantName(_customVariant), 126f, 152f, new Color(255, 226, 42, 255), 0.86f);
            if (Button(ui, 556f, 142f, 44f, 36f, ">", false, true, 0.82f)) _customVariant = (MazeVariant)(((int)_customVariant + 1) % 3);
            DrawWrapped(ui, VariantDescription(_customVariant), 66f, 188f, 536f, new Color(150, 170, 218, 255), 0.66f, 2);

            ui.Text("DIFFICULTY PRESET", 66f, 242f, new Color(86, 206, 255, 255), 0.66f);
            if (Button(ui, 66f, 268f, 44f, 36f, "<", false, true, 0.82f)) _customDifficulty = (DifficultyPreset)(((int)_customDifficulty + 3) % 4);
            ui.Text(_customDifficulty.ToString().ToUpperInvariant(), 126f, 278f, new Color(255, 226, 42, 255), 0.86f);
            if (Button(ui, 556f, 268f, 44f, 36f, ">", false, true, 0.82f)) _customDifficulty = (DifficultyPreset)(((int)_customDifficulty + 1) % 4);
            LevelConfig preview = LevelConfig.ForLevel(_customStartingLevel, _customDifficulty, null);
            ui.Text("Speed x" + preview.SpeedMultiplier.ToString("0.00", CultureInfo.InvariantCulture) + "  •  Frightened x" + preview.FrightenedDurationMultiplier.ToString("0.00", CultureInfo.InvariantCulture) +
                    "  •  L" + preview.Level + " Pac " + preview.PacSpeed.ToString("0.0") + " / Ghost " + preview.GhostSpeed.ToString("0.0"), 66f, 316f, Color.White, 0.68f);

            ui.Text("STARTING LIVES", 66f, 360f, new Color(86, 206, 255, 255), 0.66f);
            if (Button(ui, 66f, 386f, 38f, 34f, "-", false, _customLives > 1, 0.82f)) _customLives = Math.Max(1, _customLives - 1);
            ui.Text(_customLives.ToString(CultureInfo.InvariantCulture), 126f, 394f, new Color(255, 226, 42, 255), 0.82f, UiTextAlign.Center);
            if (Button(ui, 174f, 386f, 38f, 34f, "+", false, _customLives < 5, 0.82f)) _customLives = Math.Min(5, _customLives + 1);
            ui.Text("STARTING LEVEL", 280f, 360f, new Color(86, 206, 255, 255), 0.66f);
            if (Button(ui, 280f, 386f, 38f, 34f, "-", false, _customStartingLevel > 1, 0.82f)) _customStartingLevel = Math.Max(1, _customStartingLevel - 1);
            ui.Text(_customStartingLevel.ToString(CultureInfo.InvariantCulture), 340f, 394f, new Color(255, 226, 42, 255), 0.82f, UiTextAlign.Center);
            if (Button(ui, 388f, 386f, 38f, 34f, "+", false, _customStartingLevel < 10, 0.82f)) _customStartingLevel = Math.Min(10, _customStartingLevel + 1);
            ui.Text("Fruit for this level: " + FruitCatalog.Name(FruitCatalog.ForLevel(_customStartingLevel)) + " (" + FruitCatalog.Value(FruitCatalog.ForLevel(_customStartingLevel)) + " pts)", 454f, 394f, new Color(255, 156, 220, 255), 0.66f);

            DrawWrapped(ui, "Classic rules always apply: safe ghosts respect walls, eyes return home, power pellets trigger the level frightened timer, and fruit appears at 70 and 170 dots. Custom settings never alter Classic Arcade mode.", 66f, 454f, 536f, new Color(170, 184, 224, 255), 0.68f, 4);
            if (Button(ui, 66f, 584f, 300f, 44f, "START CUSTOM MAZE", true, true, 0.84f)) StartCustomGame();
            if (Button(ui, 384f, 584f, 200f, 44f, "BACK", false, true, 0.78f)) GoToScreen(PacManScreen.GameModes);

            UiWidgets.Panel(ui, 664f, 100f, 572f, 580f, Theme, false, true);
            ui.Text("LIVE MAZE PREVIEW", 686f, 116f, new Color(86, 206, 255, 255), 0.66f);
            MazeGrid previewMaze = new MazeGrid(_customVariant);
            DrawDemoMaze(ui, previewMaze, 740f, 150f, 15.5f);
            ui.Text(previewMaze.TotalPellets + " pellets  •  4 power pellets  •  " + previewMaze.PowerPelletTotal + " ghost house", 686f, 636f, Color.White, 0.66f);
        }

        /// <summary>
        /// Variants the description using the specified variant
        /// </summary>
        /// <param name="variant">The variant</param>
        /// <returns>The string</returns>
        private static string VariantDescription(MazeVariant variant)
        {
            if (variant == MazeVariant.OpenCore) return "Open Core creates extra vertical shortcuts through the upper side blocks while keeping the ghost house and all 246 pellets reachable.";
            if (variant == MazeVariant.TwinLanes) return "Twin Lanes adds the Open Core shortcuts plus two extra vertical lanes through the central block for more route choices.";
            return "Classic is the recognizable 28 x 30 arcade maze with 246 pellets, four power pellets, ghost house and wrapping side tunnels.";
        }

        /// <summary>
        /// Draws the high scores using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHighScores(UiBatch ui)
        {
            DrawMenuHeader(ui, "HIGH SCORES", "Local leaderboard, persistent statistics and recent run history.");
            UiWidgets.Panel(ui, 40f, 104f, 590f, 388f, Theme, false, true);
            ui.Text("PLAYER STATISTICS", 60f, 118f, new Color(86, 206, 255, 255), 0.7f);
            DrawStatRow(ui, "High score", _config.Stats.HighScore.ToString("N0", CultureInfo.InvariantCulture), 60f, 148f);
            DrawStatRow(ui, "Games played", _config.Stats.GamesPlayed.ToString(CultureInfo.InvariantCulture), 60f, 180f);
            DrawStatRow(ui, "Games completed", _config.Stats.GamesCompleted.ToString(CultureInfo.InvariantCulture), 60f, 212f);
            DrawStatRow(ui, "Highest level reached", _config.Stats.LevelsReached.ToString(CultureInfo.InvariantCulture), 60f, 244f);
            DrawStatRow(ui, "Levels cleared", _config.Stats.TotalLevelsCleared.ToString(CultureInfo.InvariantCulture), 60f, 276f);
            DrawStatRow(ui, "Ghosts eaten", _config.Stats.GhostsEaten.ToString(CultureInfo.InvariantCulture), 60f, 308f);
            DrawStatRow(ui, "Fruits collected", _config.Stats.FruitsCollected.ToString(CultureInfo.InvariantCulture), 60f, 340f);
            DrawStatRow(ui, "Pellets collected", _config.Stats.PelletsCollected.ToString("N0", CultureInfo.InvariantCulture), 60f, 372f);
            DrawStatRow(ui, "Longest ghost chain", _config.Stats.MaxGhostChain.ToString(CultureInfo.InvariantCulture), 60f, 404f);
            DrawStatRow(ui, "Total play time", FormatDuration(_config.Stats.TotalPlayTime), 60f, 436f);

            UiWidgets.Panel(ui, 650f, 104f, 590f, 388f, Theme, false, true);
            ui.Text("TOP 10 SCORES", 670f, 118f, new Color(255, 226, 42, 255), 0.7f);
            if (_config.Data.Leaderboard.Count == 0) ui.Text("No scores yet. Play a game to enter the leaderboard.", 670f, 158f, new Color(150, 170, 218, 255), 0.7f);
            for (int i = 0; i < _config.Data.Leaderboard.Count && i < 10; i++)
            {
                PacManScoreEntry entry = _config.Data.Leaderboard[i];
                float y = 146f + i * 32f;
                if ((i & 1) == 0) ui.Rect(662f, y - 3f, 566f, 30f, new Color(255, 255, 255, 10));
                ui.Text((i + 1).ToString("00", CultureInfo.InvariantCulture), 670f, y, new Color(255, 156, 220, 255), 0.72f);
                ui.Text(entry.Score.ToString("N0", CultureInfo.InvariantCulture), 716f, y, new Color(255, 226, 42, 255), 0.76f);
                ui.Text(FruitCatalog.ModeName(entry.Mode) + "  L" + entry.Level, 850f, y, Color.White, 0.66f);
                ui.Text("G" + entry.GhostsEaten + "  F" + entry.FruitsCollected + "  " + FormatDuration(entry.DurationSeconds), 1040f, y, new Color(170, 186, 226, 255), 0.62f);
            }

            UiWidgets.Panel(ui, 40f, 504f, 1200f, 160f, Theme, false, true);
            ui.Text("RECENT RUNS", 60f, 516f, new Color(86, 206, 255, 255), 0.68f);
            if (_config.Data.History.Count == 0) ui.Text("No runs recorded yet.", 60f, 552f, new Color(150, 170, 218, 255), 0.68f);
            int shown = 0;
            for (int i = _config.Data.History.Count - 1; i >= 0 && shown < 5; i--, shown++)
            {
                PacManHistoryEntry h = _config.Data.History[i];
                float y = 540f + shown * 23f;
                string outcome = h.ChallengeWon ? "WON" : h.ChallengeFailed ? "FAILED" : h.EndedByAbandon ? "ABANDONED" : h.TimeUp ? "TIME UP" : "ENDED";
                Color col = h.ChallengeWon ? new Color(102, 232, 158, 255) : new Color(255, 120, 132, 255);
                ui.Text(outcome, 60f, y, col, 0.62f);
                ui.Text(h.Score.ToString("N0", CultureInfo.InvariantCulture), 178f, y, new Color(255, 226, 42, 255), 0.66f);
                ui.Text(FruitCatalog.ModeName(h.Mode) + "  L" + h.Level + "  ghosts " + h.GhostsEaten + "  fruit " + h.FruitsCollected + "  chain " + h.MaxGhostChain + "  " + FormatDuration(h.DurationSeconds) + "  " + h.DateUtc.ToLocalTime().ToString("MM-dd HH:mm", CultureInfo.InvariantCulture), 268f, y, Color.White, 0.62f);
            }
            if (Button(ui, 44f, 678f, 180f, 34f, "BACK", false, true, 0.74f)) GoToScreen(PacManScreen.MainMenu);
        }

        /// <summary>
        /// Draws the stat row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void DrawStatRow(UiBatch ui, string label, string value, float x, float y)
        {
            ui.Rect(x, y + 24f, 520f, 1f, new Color(255, 255, 255, 18));
            ui.Text(label, x, y + 2f, new Color(160, 178, 224, 255), 0.68f);
            ui.Text(value, x + 520f, y + 2f, Color.White, 0.7f, UiTextAlign.Right);
        }

        /// <summary>
        /// Formats the duration using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        private static string FormatDuration(double seconds)
        {
            int total = (int)Math.Max(0, seconds);
            int h = total / 3600, m = (total % 3600) / 60, s = total % 60;
            return h > 0 ? h + "h " + m + "m" : m + "m " + s + "s";
        }

        /// <summary>
        /// Draws the instructions using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawInstructions(UiBatch ui)
        {
            DrawMenuHeader(ui, "INSTRUCTIONS", "Classic rules, controls, ghost personalities and scoring.");
            UiWidgets.Panel(ui, 40f, 100f, 590f, 562f, Theme, false, true);
            ui.Text("CONTROLS", 60f, 114f, new Color(86, 206, 255, 255), 0.72f);
            string[] controls =
            {
                "Arrow keys: move Pac-Man in the four directions.",
                "W A S D: alternative movement when enabled in Settings.",
                "ESC: pause or resume. Pause screen: R restart, M menu.",
                "ENTER / SPACE: restart from Game Over or Challenge result.",
                "Inputs are buffered before intersections for precise turns."
            };
            for (int i = 0; i < controls.Length; i++) ui.Text(controls[i], 60f, 144f + i * 26f, Color.White, 0.67f);
            ui.Text("SCORING", 60f, 292f, new Color(86, 206, 255, 255), 0.72f);
            string[] scores =
            {
                "Small pellet: 10 points. Power pellet: 50 points.",
                "Ghost chain during one power pellet: 200, 400, 800, 1600.",
                "Extra life at 10,000 points (once per run).",
                "Fruit: Cherry 100, Strawberry 300, Orange 500, Apple 700.",
                "Fruit: Melon 1000, Galaxian 2000, Bell 3000, Key 5000.",
                "Fruit appears at 70 and 170 pellets eaten and lasts about 9 seconds."
            };
            for (int i = 0; i < scores.Length; i++) ui.Text(scores[i], 60f, 322f + i * 25f, Color.White, 0.66f);
            ui.Text("PAC-MAN & GHOSTS", 60f, 492f, new Color(86, 206, 255, 255), 0.72f);
            string[] rules =
            {
                "First ghost contact costs a life; frightened ghosts are eaten instead.",
                "Eaten ghosts become eyes, return to the house and respawn.",
                "Power pellets empty ghosts' threat: they flee and can be chained.",
                "After the frightened timer ends, ghosts return to Scatter/Chase.",
                "Clearing every pellet completes the level and advances difficulty."
            };
            for (int i = 0; i < rules.Length; i++) ui.Text(rules[i], 60f, 520f + i * 25f, Color.White, 0.66f);

            UiWidgets.Panel(ui, 650f, 100f, 590f, 562f, Theme, false, true);
            ui.Text("GHOST PERSONALITIES", 670f, 114f, new Color(255, 226, 42, 255), 0.72f);
            string[,] ghosts =
            {
                { "BLINKY (red)", "Chases Pac-Man's current tile directly, and speeds up as few pellets remain." },
                { "PINKY (pink)", "Targets four tiles ahead of Pac-Man, with the classic Up-direction overflow quirk." },
                { "INKY (cyan)", "Doubles the vector from Blinky to two tiles ahead of Pac-Man for pincer attacks." },
                { "CLYDE (orange)", "Chases when more than eight tiles away; retreats to his corner when close." }
            };
            for (int i = 0; i < 4; i++)
            {
                float y = 146f + i * 58f;
                ui.Text(ghosts[i, 0], 670f, y, new Color(255, 190, 190, 255), 0.7f);
                DrawWrapped(ui, ghosts[i, 1], 810f, y, 404f, Color.White, 0.65f, 2);
            }
            ui.Rect(670f, 382f, 548f, 1f, new Color(54, 104, 255, 160));
            ui.Text("SCATTER / CHASE & MODES", 670f, 396f, new Color(255, 226, 42, 255), 0.72f);
            DrawWrapped(ui, "All four ghosts share one global Scatter/Chase schedule. Scatter sends each ghost to its assigned corner; Chase uses the individual target above. Mode changes reverse ghosts. Frightened ghosts flee away from Pac-Man and ignore the schedule timer until the power expires.", 670f, 428f, 548f, Color.White, 0.68f, 5);
            DrawWrapped(ui, "Classic Arcade: faithful rules. Endless: extra life every five cleared levels. Time Attack: 120 seconds, clearing adds +15s and +1000. Ghost Challenge: five objective trials. Custom Maze: variant, speed preset, lives and starting level.", 670f, 512f, 548f, new Color(176, 190, 228, 255), 0.66f, 5);
            ui.Text("Each ghost uses a different navigation goal. Ghost decisions occur only at tile centers, so reactions are deterministic.", 670f, 634f, new Color(130, 146, 198, 255), 0.6f);
            if (Button(ui, 44f, 676f, 180f, 34f, "BACK", false, true, 0.74f)) GoToScreen(PacManScreen.MainMenu);
        }

        /// <summary>
        /// Draws the settings using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSettings(UiBatch ui)
        {
            DrawMenuHeader(ui, "SETTINGS", "Audio, controls and HUD preferences are saved immediately when you leave this screen.");
            PacManSettings s = _config.Settings;
            UiWidgets.Panel(ui, 40f, 100f, 590f, 562f, Theme, false, true);
            ui.Text("AUDIO", 62f, 116f, new Color(86, 206, 255, 255), 0.72f);
            DrawToggle(ui, 62f, 146f, 544f, 34f, "Music enabled", s.MusicEnabled, () => s.MusicEnabled = !s.MusicEnabled);
            DrawVolumeSlider(ui, 62f, 196f, 470f, "Music volume", s.MusicVolume, 1);
            DrawToggle(ui, 62f, 254f, 544f, 34f, "Sound effects enabled", s.SfxEnabled, () => s.SfxEnabled = !s.SfxEnabled);
            DrawVolumeSlider(ui, 62f, 304f, 470f, "Effects volume", s.SfxVolume, 2);
            ui.Rect(62f, 368f, 544f, 1f, new Color(54, 104, 255, 150));
            ui.Text("CONTROLS", 62f, 382f, new Color(86, 206, 255, 255), 0.72f);
            DrawToggle(ui, 62f, 412f, 544f, 34f, "W A S D alternative movement", s.AlternativeControls, () => s.AlternativeControls = !s.AlternativeControls);
            DrawToggle(ui, 62f, 456f, 544f, 34f, "Show ghost states panel", s.ShowGhostStates, () => s.ShowGhostStates = !s.ShowGhostStates);
            DrawWrapped(ui, "Arrow keys always move Pac-Man. WASD can be disabled for players who prefer arrows only. Music and effects are independently controlled and persist between sessions.", 62f, 514f, 544f, new Color(170, 184, 224, 255), 0.68f, 4);
            if (Button(ui, 62f, 598f, 250f, 38f, "RESTORE DEFAULTS", false, true, 0.7f))
            {
                _config.Data.Settings = new PacManSettings();
                Toast("Default settings restored.");
            }
            if (Button(ui, 326f, 598f, 280f, 38f, "SAVE & BACK", true, true, 0.78f)) { _config.Save(); GoToScreen(PacManScreen.MainMenu); }

            UiWidgets.Panel(ui, 650f, 100f, 590f, 562f, Theme, false, true);
            ui.Text("HOW AUDIO WORKS", 672f, 116f, new Color(86, 206, 255, 255), 0.72f);
            DrawWrapped(ui, "The game uses original synthesized audio: two alternating dot-chomp sounds, power pellet, ghost eaten, fruit, death, extra life, level start, level complete, game over, UI clicks, plus separate menu and gameplay music loops.", 672f, 148f, 546f, Color.White, 0.7f, 5);
            ui.Text("CONTROLS SUMMARY", 672f, 250f, new Color(86, 206, 255, 255), 0.72f);
            string[] lines =
            {
                "Arrows or enabled WASD: movement and buffered turns",
                "ESC: pause / resume",
                "R (paused): restart run",
                "M (paused): return to main menu",
                "ENTER / SPACE: restart from Game Over or Challenge result",
                "F11: fullscreen"
            };
            for (int i = 0; i < lines.Length; i++) ui.Text(lines[i], 672f, 282f + i * 30f, Color.White, 0.7f);
            ui.Text("SAVED STATISTICS", 672f, 484f, new Color(86, 206, 255, 255), 0.72f);
            DrawWrapped(ui, "High score, games played and completed, highest level, levels cleared, ghosts eaten, fruit collected, pellets collected, total play time, longest ghost chain, top-10 leaderboard and recent runs are saved in a validated plain-text file.", 672f, 514f, 546f, new Color(176, 190, 228, 255), 0.68f, 4);
            if (Button(ui, 672f, 598f, 220f, 38f, "BACK", false, true, 0.76f)) { _config.Save(); GoToScreen(PacManScreen.MainMenu); }
        }

        /// <summary>
        /// Draws the volume slider using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="dragKind">The drag kind</param>
        private void DrawVolumeSlider(UiBatch ui, float x, float y, float w, string label, int value, int dragKind)
        {
            ui.Text(label, x, y, Color.White, 0.68f);
            ui.Text(value + "%", x + w, y, new Color(255, 226, 42, 255), 0.68f, UiTextAlign.Right);
            float trackY = y + 28f;
            ui.Rect(x, trackY, w, 12f, new Color(2, 3, 10, 255));
            float fraction = Math.Max(0f, Math.Min(1f, value / 100f));
            ui.Rect(x + 1f, trackY + 1f, Math.Max(3f, (w - 2f) * fraction), 10f, dragKind == 1 ? new Color(86, 206, 255, 255) : new Color(255, 226, 42, 255));
            ui.Rect(x + (w - 10f) * fraction, trackY - 3f, 10f, 18f, Color.White);
            if ((_leftPressed || _leftDown) && Hover(x, trackY - 8f, w, 28f))
            {
                _volumeDrag = dragKind;
                _volumeX = x; _volumeW = w;
                int v = (int)Math.Round(Math.Max(0f, Math.Min(1f, (_mouseX - x) / w)) * 100f);
                if (dragKind == 1) _config.Settings.MusicVolume = v; else _config.Settings.SfxVolume = v;
                _leftPressed = false;
            }
            if (Button(ui, x + w + 12f, y - 2f, 28f, 26f, "-", false, true, 0.72f))
            {
                if (dragKind == 1) _config.Settings.MusicVolume = Math.Max(0, _config.Settings.MusicVolume - 5);
                else _config.Settings.SfxVolume = Math.Max(0, _config.Settings.SfxVolume - 5);
            }
            if (Button(ui, x + w + 46f, y - 2f, 28f, 26f, "+", false, true, 0.72f))
            {
                if (dragKind == 1) _config.Settings.MusicVolume = Math.Min(100, _config.Settings.MusicVolume + 5);
                else _config.Settings.SfxVolume = Math.Min(100, _config.Settings.SfxVolume + 5);
            }
        }

        /// <summary>
        /// Draws the toggle using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="label">The label</param>
        /// <param name="on">The on</param>
        /// <param name="toggle">The toggle</param>
        private void DrawToggle(UiBatch ui, float x, float y, float w, float h, string label, bool on, Action toggle)
        {
            bool hover = !_blockUiInput && Hover(x, y, w, h);
            UiWidgets.Toggle(ui, x, y, w, h, label, on, hover, Theme, 0.66f);
            if (hover && _leftPressed)
            {
                _leftPressed = false;
                Sfx("Audio/sfx_button.wav", 0.5f, true);
                toggle?.Invoke();
            }
        }
    }
}
