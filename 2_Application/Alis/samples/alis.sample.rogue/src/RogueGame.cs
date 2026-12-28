// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RogueGame.cs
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
using System.Collections.Generic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Rogue
{
    /// <summary>
    ///     Identifies which screen the Rogue sample is showing.
    /// </summary>
    public enum RogueScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Active dungeon floor.</summary>
        Playing,

        /// <summary>Paused floor.</summary>
        Paused,

        /// <summary>Finished run.</summary>
        GameOver,

        /// <summary>Dungeon cleared.</summary>
        Victory
    }

    /// <summary>
    ///     One treasure token on the current dungeon floor.
    /// </summary>
    public sealed class RogueTreasure
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets whether the treasure was collected.</summary>
        public bool Collected { get; set; }
    }

    /// <summary>
    ///     One dungeon enemy.
    /// </summary>
    public sealed class RogueEnemy
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets remaining health.</summary>
        public int Health { get; set; } = 2;

        /// <summary>Gets or sets whether the enemy is alive.</summary>
        public bool Alive { get; set; } = true;

        /// <summary>Gets or sets patrol direction X.</summary>
        public float PatrolX { get; set; } = 1f;

        /// <summary>Gets or sets the visual tile row index.</summary>
        public int Kind { get; set; }
    }

    /// <summary>
    ///     Deterministic top-down dungeon crawler: grid collision, treasure collection,
    ///     spawning exit portal, enemy pursuit, melee attack, health, levels and menus.
    /// </summary>
    public sealed class RogueGame
    {
        /// <summary>Logical design width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical design height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Grid width in tiles.</summary>
        public const int GridWidth = 22;

        /// <summary>Grid height in tiles.</summary>
        public const int GridHeight = 12;

        /// <summary>Tile size in logical pixels.</summary>
        public const float TileSize = 48f;

        /// <summary>Board left offset.</summary>
        public const float BoardX = 64f;

        /// <summary>Board top offset.</summary>
        public const float BoardY = 72f;

        /// <summary>Final floor that completes the run.</summary>
        public const int FinalLevel = 3;

        /// <summary>Player collision radius.</summary>
        public const float PlayerRadius = 17f;

        /// <summary>Player movement speed.</summary>
        public const float PlayerSpeed = 255f;

        /// <summary>
        /// The grid height
        /// </summary>
        private readonly bool[,] _walls = new bool[GridWidth, GridHeight];
        /// <summary>
        /// The rogue treasure
        /// </summary>
        private readonly List<RogueTreasure> _treasures = new List<RogueTreasure>();
        /// <summary>
        /// The rogue enemy
        /// </summary>
        private readonly List<RogueEnemy> _enemies = new List<RogueEnemy>();
        /// <summary>
        /// The attack timer
        /// </summary>
        private float _attackTimer;
        /// <summary>
        /// The attack cooldown
        /// </summary>
        private float _attackCooldown;
        /// <summary>
        /// The damage cooldown
        /// </summary>
        private float _damageCooldown;
        /// <summary>
        /// The elapsed
        /// </summary>
        private float _elapsed;
        /// <summary>
        /// The exit
        /// </summary>
        private float _exitX;
        /// <summary>
        /// The exit
        /// </summary>
        private float _exitY;
        /// <summary>
        /// The random state
        /// </summary>
        private uint _randomState = 0x20C0E026u;

        /// <summary>Initializes the game in the main menu.</summary>
        public RogueGame()
        {
            MainMenu = new UiMenu(new[] { "Enter Dungeon", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Try Again", "Main Menu" });
            VictoryMenu = new UiMenu(new[] { "Descend Again", "Main Menu" });
            Screen = RogueScreen.Menu;
            BuildFloor(1);
        }

        /// <summary>Gets the current screen.</summary>
        public RogueScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets the victory menu.</summary>
        public UiMenu VictoryMenu { get; }

        /// <summary>Gets player center X.</summary>
        public float PlayerX { get; private set; }

        /// <summary>Gets player center Y.</summary>
        public float PlayerY { get; private set; }

        /// <summary>Gets player facing X.</summary>
        public float FacingX { get; private set; } = 1f;

        /// <summary>Gets player facing Y.</summary>
        public float FacingY { get; private set; }

        /// <summary>Gets current floor number.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>Gets remaining health.</summary>
        public int Health { get; private set; } = 4;

        /// <summary>Gets maximum health.</summary>
        public int MaxHealth { get; private set; } = 4;

        /// <summary>Gets current score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets best score this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets elapsed seconds on the current floor.</summary>
        public float Elapsed => _elapsed;

        /// <summary>Gets remaining attack swing seconds.</summary>
        public float AttackSwing => _attackTimer;

        /// <summary>Gets treasures on the floor.</summary>
        public IReadOnlyList<RogueTreasure> Treasures => _treasures;

        /// <summary>Gets enemies on the floor.</summary>
        public IReadOnlyList<RogueEnemy> Enemies => _enemies;

        /// <summary>Gets whether the exit portal is active.</summary>
        public bool ExitOpen { get; private set; }

        /// <summary>Gets exit portal center X.</summary>
        public float ExitX => _exitX;

        /// <summary>Gets exit portal center Y.</summary>
        public float ExitY => _exitY;

        /// <summary>Gets the number of collected treasures on the current floor.</summary>
        public int CollectedTreasures { get; private set; }

        /// <summary>Gets the total treasure count on the current floor.</summary>
        public int TotalTreasures => _treasures.Count;

        /// <summary>Tests whether a grid cell blocks movement.</summary>
        /// <param name="x">Column.</param>
        /// <param name="y">Row.</param>
        /// <returns>True when blocked or out of bounds.</returns>
        public bool IsWall(int x, int y)
        {
            return x < 0 || y < 0 || x >= GridWidth || y >= GridHeight || _walls[x, y];
        }

        /// <summary>Starts a fresh run from floor 1.</summary>
        public void StartGame()
        {
            Score = 0;
            Health = MaxHealth;
            _damageCooldown = 0f;
            _attackTimer = 0f;
            _attackCooldown = 0f;
            Screen = RogueScreen.Playing;
            BuildFloor(1);
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = RogueScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses the active floor.</summary>
        public void Pause()
        {
            if (Screen == RogueScreen.Playing)
            {
                Screen = RogueScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused floor.</summary>
        public void Resume()
        {
            if (Screen == RogueScreen.Paused)
            {
                Screen = RogueScreen.Playing;
            }
        }

        /// <summary>Triggers a melee attack swing.</summary>
        /// <returns>True when the swing started.</returns>
        public bool Attack()
        {
            if (Screen != RogueScreen.Playing || _attackCooldown > 0f)
            {
                return false;
            }

            _attackTimer = 0.2f;
            _attackCooldown = 0.38f;
            for (int i = 0; i < _enemies.Count; i++)
            {
                RogueEnemy enemy = _enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }

                float dx = enemy.X - PlayerX;
                float dy = enemy.Y - PlayerY;
                if (dx * dx + dy * dy <= 92f * 92f)
                {
                    enemy.Health--;
                    if (enemy.Health <= 0)
                    {
                        enemy.Alive = false;
                        Score += 35;
                    }

                    if (Score > BestScore)
                    {
                        BestScore = Score;
                    }
                }
            }

            return true;
        }

        /// <summary>Advances the simulation.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="moveX">Horizontal input in [-1, 1].</param>
        /// <param name="moveY">Vertical input in [-1, 1].</param>
        public void Update(float deltaTime, float moveX, float moveY)
        {
            if (Screen != RogueScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            _elapsed += deltaTime;
            if (_attackTimer > 0f)
            {
                _attackTimer -= deltaTime;
            }

            if (_attackCooldown > 0f)
            {
                _attackCooldown -= deltaTime;
            }

            if (_damageCooldown > 0f)
            {
                _damageCooldown -= deltaTime;
            }

            float length = (float) Math.Sqrt(moveX * moveX + moveY * moveY);
            if (length > 0.001f)
            {
                moveX /= length;
                moveY /= length;
                FacingX = moveX;
                FacingY = moveY;
                float speed = PlayerSpeed * deltaTime;
                MovePlayer(moveX * speed, 0f);
                MovePlayer(0f, moveY * speed);
            }

            for (int i = 0; i < _treasures.Count; i++)
            {
                RogueTreasure treasure = _treasures[i];
                if (treasure.Collected)
                {
                    continue;
                }

                float dx = treasure.X - PlayerX;
                float dy = treasure.Y - PlayerY;
                if (dx * dx + dy * dy <= 42f * 42f)
                {
                    treasure.Collected = true;
                    CollectedTreasures++;
                    Score += 50;
                    if (Score > BestScore)
                    {
                        BestScore = Score;
                    }
                }
            }

            ExitOpen = CollectedTreasures >= _treasures.Count && _treasures.Count > 0;
            UpdateEnemies(deltaTime);
            if (Screen != RogueScreen.Playing)
            {
                return;
            }

            if (ExitOpen)
            {
                float dx = _exitX - PlayerX;
                float dy = _exitY - PlayerY;
                if (dx * dx + dy * dy <= 48f * 48f)
                {
                    if (Level >= FinalLevel)
                    {
                        if (Score > BestScore)
                        {
                            BestScore = Score;
                        }

                        Screen = RogueScreen.Victory;
                        VictoryMenu.Select(0);
                        return;
                    }

                    Level++;
                    Health = Math.Min(MaxHealth, Health + 1);
                    BuildFloor(Level);
                }
            }
        }

        /// <summary>Sets player position for deterministic tests.</summary>
        /// <param name="x">Center X.</param>
        /// <param name="y">Center Y.</param>
        internal void SetPlayerForTest(float x, float y)
        {
            PlayerX = x;
            PlayerY = y;
            _damageCooldown = 0f;
        }

        /// <summary>Adds a deterministic enemy for tests.</summary>
        /// <param name="x">Center X.</param>
        /// <param name="y">Center Y.</param>
        /// <param name="kind">Visual kind.</param>
        internal void AddEnemyForTest(float x, float y, int kind = 0)
        {
            _enemies.Add(new RogueEnemy { X = x, Y = y, Kind = kind, PatrolX = 1f });
        }

        /// <summary>Removes all enemies for deterministic tests.</summary>
        internal void ClearEnemiesForTest()
        {
            _enemies.Clear();
        }

        /// <summary>Rebuilds the specified floor for deterministic tests.</summary>
        /// <param name="level">Floor number.</param>
        internal void SetLevelForTest(int level)
        {
            BuildFloor(level);
        }

        /// <summary>
        /// Moves the player using the specified dx
        /// </summary>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        private void MovePlayer(float dx, float dy)
        {
            float nextX = PlayerX + dx;
            float nextY = PlayerY + dy;
            if (!CollidesWithWall(nextX, PlayerY))
            {
                PlayerX = nextX;
            }

            if (!CollidesWithWall(PlayerX, nextY))
            {
                PlayerY = nextY;
            }
        }

        /// <summary>
        /// Collideses the with wall using the specified center x
        /// </summary>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <returns>The bool</returns>
        private bool CollidesWithWall(float centerX, float centerY)
        {
            float minX = centerX - PlayerRadius;
            float maxX = centerX + PlayerRadius;
            float minY = centerY - PlayerRadius;
            float maxY = centerY + PlayerRadius;
            int cellMinX = (int) Math.Floor((minX - BoardX) / TileSize);
            int cellMaxX = (int) Math.Floor((maxX - BoardX) / TileSize);
            int cellMinY = (int) Math.Floor((minY - BoardY) / TileSize);
            int cellMaxY = (int) Math.Floor((maxY - BoardY) / TileSize);
            for (int y = cellMinY; y <= cellMaxY; y++)
            {
                for (int x = cellMinX; x <= cellMaxX; x++)
                {
                    if (IsWall(x, y))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Updates the enemies using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEnemies(float deltaTime)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                RogueEnemy enemy = _enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }

                float dx = PlayerX - enemy.X;
                float dy = PlayerY - enemy.Y;
                float distance = (float) Math.Sqrt(dx * dx + dy * dy);
                if (distance < 330f && distance > 0.01f)
                {
                    float speed = 92f * deltaTime;
                    TryMoveEnemy(enemy, dx / distance * speed, dy / distance * speed);
                }
                else
                {
                    float speed = 46f * deltaTime;
                    float nextX = enemy.X + enemy.PatrolX * speed;
                    if (CollidesWithWall(nextX, enemy.Y))
                    {
                        enemy.PatrolX = -enemy.PatrolX;
                    }
                    else
                    {
                        enemy.X = nextX;
                    }
                }

                if (_damageCooldown <= 0f && distance <= 38f)
                {
                    Health--;
                    _damageCooldown = 1.1f;
                    if (Health <= 0)
                    {
                        Health = 0;
                        if (Score > BestScore)
                        {
                            BestScore = Score;
                        }

                        Screen = RogueScreen.GameOver;
                        GameOverMenu.Select(0);
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// Tries the move enemy using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        private static void TryMoveEnemy(RogueEnemy enemy, float dx, float dy)
        {
            enemy.X += dx;
            enemy.Y += dy;
        }

        /// <summary>
        /// Builds the floor using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        private void BuildFloor(int level)
        {
            Level = level;
            _elapsed = 0f;
            CollectedTreasures = 0;
            ExitOpen = false;
            _treasures.Clear();
            _enemies.Clear();
            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    bool border = x == 0 || y == 0 || x == GridWidth - 1 || y == GridHeight - 1;
                    bool block = !border && ((x + y + level) % 7 == 0) && x > 2 && y > 1 && x < GridWidth - 3 && y < GridHeight - 2;
                    _walls[x, y] = border || block;
                }
            }

            _walls[1, 1] = false;
            _walls[1, 2] = false;
            _walls[2, 1] = false;
            _exitX = BoardX + (GridWidth - 2) * TileSize + TileSize * 0.5f;
            _exitY = BoardY + (GridHeight - 2) * TileSize + TileSize * 0.5f;
            PlayerX = BoardX + TileSize * 1.5f;
            PlayerY = BoardY + TileSize * 1.5f;
            FacingX = 1f;
            FacingY = 0f;
            _randomState = 0x20C0E026u + (uint) level * 977u;
            int treasureCount = 3 + level;
            for (int i = 0; i < treasureCount; i++)
            {
                SpawnAtFreeCell((worldX, worldY) =>
                {
                    _treasures.Add(new RogueTreasure { X = worldX, Y = worldY });
                });
            }

            int enemyCount = 2 + level * 2;
            for (int i = 0; i < enemyCount; i++)
            {
                int enemyKind = i % 4;
                float patrol = i % 2 == 0 ? 1f : -1f;
                SpawnAtFreeCell((worldX, worldY) =>
                {
                    _enemies.Add(new RogueEnemy { X = worldX, Y = worldY, Kind = enemyKind, PatrolX = patrol });
                });
            }
        }

        /// <summary>
        /// Spawns the at free cell using the specified assign
        /// </summary>
        /// <param name="assign">The assign</param>
        private void SpawnAtFreeCell(Action<float, float> assign)
        {
            for (int attempt = 0; attempt < 80; attempt++)
            {
                int x = 1 + (int) (NextRandom() % (GridWidth - 2));
                int y = 1 + (int) (NextRandom() % (GridHeight - 2));
                if (_walls[x, y])
                {
                    continue;
                }

                float worldX = BoardX + x * TileSize + TileSize * 0.5f;
                float worldY = BoardY + y * TileSize + TileSize * 0.5f;
                if (Math.Abs(worldX - _exitX) < 60f && Math.Abs(worldY - _exitY) < 60f)
                {
                    continue;
                }

                if (Math.Abs(worldX - PlayerX) < 130f && Math.Abs(worldY - PlayerY) < 130f)
                {
                    continue;
                }

                assign(worldX, worldY);
                return;
            }
        }

        /// <summary>
        /// Nexts the random
        /// </summary>
        /// <returns>The random state</returns>
        private uint NextRandom()
        {
            _randomState = _randomState * 1664525u + 1013904223u;
            return _randomState;
        }
    }
}
