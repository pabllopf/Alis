// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RuinsGame.cs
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

namespace Alis.Sample.RuinsOfTartarus
{
    /// <summary>
    ///     Identifies which screen the Ruins of Tartarus sample is showing.
    /// </summary>
    public enum RuinsScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Active arena wave.</summary>
        Playing,

        /// <summary>Paused wave.</summary>
        Paused,

        /// <summary>Finished run.</summary>
        GameOver,

        /// <summary>All waves cleared.</summary>
        Victory
    }

    /// <summary>
    ///     One static ruin pillar in the arena.
    /// </summary>
    public sealed class RuinsObstacle
    {
        /// <summary>Gets or sets left X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets top Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets width.</summary>
        public float Width { get; set; } = 96f;

        /// <summary>Gets or sets height.</summary>
        public float Height { get; set; } = 96f;
    }

    /// <summary>
    ///     One enemy in the ruins arena.
    /// </summary>
    public sealed class RuinsEnemy
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets health.</summary>
        public int Health { get; set; } = 2;

        /// <summary>Gets or sets chase speed.</summary>
        public float Speed { get; set; } = 95f;
    }

    /// <summary>
    ///     One player bullet in the ruins arena.
    /// </summary>
    public sealed class RuinsShot
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets velocity X.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets velocity Y.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets remaining lifetime.</summary>
        public float Life { get; set; } = 1.25f;
    }

    /// <summary>
    ///     One collectible pickup in the ruins arena.
    /// </summary>
    public sealed class RuinsPickup
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets whether the pickup is a heart.</summary>
        public bool IsHeart { get; set; }
    }

    /// <summary>
    ///     Deterministic arena shooter: move through ruin pillars, shoot waves of enemies,
    ///     avoid contact damage, collect coins and hearts, and clear five waves.
    /// </summary>
    public sealed class RuinsGame
    {
        /// <summary>Logical width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Arena left boundary.</summary>
        public const float ArenaLeft = 74f;

        /// <summary>Arena right boundary.</summary>
        public const float ArenaRight = 1206f;

        /// <summary>Arena top boundary.</summary>
        public const float ArenaTop = 76f;

        /// <summary>Arena bottom boundary.</summary>
        public const float ArenaBottom = 646f;

        /// <summary>Player movement speed.</summary>
        public const float PlayerSpeed = 275f;

        /// <summary>Bullet speed.</summary>
        public const float ShotSpeed = 690f;

        /// <summary>Maximum health.</summary>
        public const int MaxHealth = 5;

        /// <summary>Final wave number.</summary>
        public const int FinalWave = 5;

        /// <summary>Player collision radius.</summary>
        public const float PlayerRadius = 22f;

        /// <summary>
        /// The ruins obstacle
        /// </summary>
        private readonly List<RuinsObstacle> _obstacles = new List<RuinsObstacle>();
        /// <summary>
        /// The ruins enemy
        /// </summary>
        private readonly List<RuinsEnemy> _enemies = new List<RuinsEnemy>();
        /// <summary>
        /// The ruins shot
        /// </summary>
        private readonly List<RuinsShot> _shots = new List<RuinsShot>();
        /// <summary>
        /// The ruins pickup
        /// </summary>
        private readonly List<RuinsPickup> _pickups = new List<RuinsPickup>();
        /// <summary>
        /// The shot cooldown
        /// </summary>
        private float _shotCooldown;
        /// <summary>
        /// The invulnerable
        /// </summary>
        private float _invulnerable;
        /// <summary>
        /// The wave delay
        /// </summary>
        private float _waveDelay;
        /// <summary>
        /// The facing
        /// </summary>
        private float _facingX = 1f;
        /// <summary>
        /// The facing
        /// </summary>
        private float _facingY;
        /// <summary>
        /// The random state
        /// </summary>
        private uint _randomState = 0x7A272025;

        /// <summary>Initializes the arena in the main menu.</summary>
        public RuinsGame()
        {
            MainMenu = new UiMenu(new[] { "Enter Ruins", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Try Again", "Main Menu" });
            VictoryMenu = new UiMenu(new[] { "Enter Again", "Main Menu" });
            Screen = RuinsScreen.Menu;
            PlayerX = DesignWidth * 0.5f;
            PlayerY = DesignHeight * 0.5f;
            BuildObstacles();
        }

        /// <summary>Gets the current screen.</summary>
        public RuinsScreen Screen { get; private set; }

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

        /// <summary>Gets facing X.</summary>
        public float FacingX => _facingX;

        /// <summary>Gets facing Y.</summary>
        public float FacingY => _facingY;

        /// <summary>Gets health.</summary>
        public int Health { get; private set; } = MaxHealth;

        /// <summary>Gets current score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets best score this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets current wave number.</summary>
        public int Wave { get; private set; } = 1;

        /// <summary>Gets elapsed seconds.</summary>
        public float Elapsed { get; private set; }

        /// <summary>Gets remaining invulnerability seconds.</summary>
        public float InvulnerableSeconds => _invulnerable;

        /// <summary>Gets arena pillars.</summary>
        public IReadOnlyList<RuinsObstacle> Obstacles => _obstacles;

        /// <summary>Gets active enemies.</summary>
        public IReadOnlyList<RuinsEnemy> Enemies => _enemies;

        /// <summary>Gets active shots.</summary>
        public IReadOnlyList<RuinsShot> Shots => _shots;

        /// <summary>Gets active pickups.</summary>
        public IReadOnlyList<RuinsPickup> Pickups => _pickups;

        /// <summary>Starts a fresh run.</summary>
        public void StartGame()
        {
            _enemies.Clear();
            _shots.Clear();
            _pickups.Clear();
            _shotCooldown = 0f;
            _invulnerable = 1.2f;
            _waveDelay = 0f;
            Health = MaxHealth;
            Score = 0;
            Wave = 1;
            Elapsed = 0f;
            PlayerX = DesignWidth * 0.5f;
            PlayerY = DesignHeight * 0.5f;
            _facingX = 1f;
            _facingY = 0f;
            Screen = RuinsScreen.Playing;
            SpawnWave(1);
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = RuinsScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses an active run.</summary>
        public void Pause()
        {
            if (Screen == RuinsScreen.Playing)
            {
                Screen = RuinsScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused run.</summary>
        public void Resume()
        {
            if (Screen == RuinsScreen.Paused)
            {
                Screen = RuinsScreen.Playing;
            }
        }

        /// <summary>Fires a bullet in the facing direction.</summary>
        /// <returns>True when a bullet was spawned.</returns>
        public bool TryShoot()
        {
            if (Screen != RuinsScreen.Playing || _shotCooldown > 0f)
            {
                return false;
            }

            _shots.Add(new RuinsShot
            {
                X = PlayerX + _facingX * 28f,
                Y = PlayerY + _facingY * 28f,
                Vx = _facingX * ShotSpeed,
                Vy = _facingY * ShotSpeed
            });
            _shotCooldown = 0.25f;
            return true;
        }

        /// <summary>Advances the arena by one frame.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="moveX">Horizontal input in [-1, 1].</param>
        /// <param name="moveY">Vertical input in [-1, 1].</param>
        public void Update(float deltaTime, float moveX, float moveY)
        {
            if (Screen != RuinsScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            Elapsed += deltaTime;
            if (_shotCooldown > 0f)
            {
                _shotCooldown -= deltaTime;
            }

            if (_invulnerable > 0f)
            {
                _invulnerable -= deltaTime;
            }

            float length = (float) Math.Sqrt(moveX * moveX + moveY * moveY);
            if (length > 0.001f)
            {
                moveX /= length;
                moveY /= length;
                _facingX = moveX;
                _facingY = moveY;
                MovePlayer(moveX * PlayerSpeed * deltaTime, 0f);
                MovePlayer(0f, moveY * PlayerSpeed * deltaTime);
            }

            UpdateShots(deltaTime);
            UpdateEnemies(deltaTime);
            if (Screen != RuinsScreen.Playing)
            {
                return;
            }

            UpdatePickups();
            if (_enemies.Count == 0)
            {
                if (_waveDelay <= 0f)
                {
                    _waveDelay = 1.2f;
                }
                else
                {
                    _waveDelay -= deltaTime;
                    if (_waveDelay <= 0f)
                    {
                        if (Wave >= FinalWave)
                        {
                            if (Score > BestScore)
                            {
                                BestScore = Score;
                            }

                            Screen = RuinsScreen.Victory;
                            VictoryMenu.Select(0);
                            return;
                        }

                        Wave++;
                        SpawnWave(Wave);
                    }
                }
            }
        }

        /// <summary>Adds an enemy for deterministic tests.</summary>
        internal void AddEnemy(float x, float y, int health = 2, float speed = 95f)
        {
            _enemies.Add(new RuinsEnemy { X = x, Y = y, Health = health, Speed = speed });
        }

        /// <summary>Removes all enemies for deterministic tests.</summary>
        internal void ClearEnemiesForTest()
        {
            _enemies.Clear();
        }

        /// <summary>Sets the wave counter for deterministic tests.</summary>
        /// <param name="wave">Wave number.</param>
        internal void SetWaveForTest(int wave)
        {
            Wave = wave;
        }

        /// <summary>Sets player state for deterministic tests.</summary>
        internal void SetPlayerForTest(float x, float y, float facingX = 1f, float facingY = 0f)
        {
            PlayerX = x;
            PlayerY = y;
            _facingX = facingX;
            _facingY = facingY;
            _shotCooldown = 0f;
            _invulnerable = 0f;
        }

        /// <summary>
        /// Moves the player using the specified dx
        /// </summary>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        private void MovePlayer(float dx, float dy)
        {
            float nextX = Clamp(PlayerX + dx, ArenaLeft + PlayerRadius, ArenaRight - PlayerRadius);
            float nextY = Clamp(PlayerY + dy, ArenaTop + PlayerRadius, ArenaBottom - PlayerRadius);
            if (!CollidesWithObstacle(nextX, PlayerY))
            {
                PlayerX = nextX;
            }

            if (!CollidesWithObstacle(PlayerX, nextY))
            {
                PlayerY = nextY;
            }
        }

        /// <summary>
        /// Collideses the with obstacle using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private bool CollidesWithObstacle(float x, float y)
        {
            for (int i = 0; i < _obstacles.Count; i++)
            {
                RuinsObstacle obstacle = _obstacles[i];
                if (x + PlayerRadius > obstacle.X &&
                    x - PlayerRadius < obstacle.X + obstacle.Width &&
                    y + PlayerRadius > obstacle.Y &&
                    y - PlayerRadius < obstacle.Y + obstacle.Height)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Updates the shots using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateShots(float deltaTime)
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                RuinsShot shot = _shots[i];
                shot.X += shot.Vx * deltaTime;
                shot.Y += shot.Vy * deltaTime;
                shot.Life -= deltaTime;
                bool blocked = shot.Life <= 0f ||
                               shot.X < ArenaLeft || shot.X > ArenaRight ||
                               shot.Y < ArenaTop || shot.Y > ArenaBottom;
                if (!blocked)
                {
                    for (int o = 0; o < _obstacles.Count; o++)
                    {
                        RuinsObstacle obstacle = _obstacles[o];
                        if (shot.X >= obstacle.X && shot.X <= obstacle.X + obstacle.Width &&
                            shot.Y >= obstacle.Y && shot.Y <= obstacle.Y + obstacle.Height)
                        {
                            blocked = true;
                            break;
                        }
                    }
                }

                if (blocked)
                {
                    _shots.RemoveAt(i);
                    continue;
                }

                for (int e = 0; e < _enemies.Count; e++)
                {
                    RuinsEnemy enemy = _enemies[e];
                    float dx = enemy.X - shot.X;
                    float dy = enemy.Y - shot.Y;
                    if (dx * dx + dy * dy > 38f * 38f)
                    {
                        continue;
                    }

                    enemy.Health--;
                    _shots.RemoveAt(i);
                    if (enemy.Health <= 0)
                    {
                        _enemies.RemoveAt(e);
                        Score += 15;
                        if (Score > BestScore)
                        {
                            BestScore = Score;
                        }

                        _pickups.Add(new RuinsPickup { X = enemy.X, Y = enemy.Y, IsHeart = false });
                        if (Health < MaxHealth && NextRandom() % 100 < 23)
                        {
                            _pickups.Add(new RuinsPickup { X = enemy.X + 18f, Y = enemy.Y, IsHeart = true });
                        }
                    }

                    break;
                }
            }
        }

        /// <summary>
        /// Updates the enemies using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEnemies(float deltaTime)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                RuinsEnemy enemy = _enemies[i];
                float dx = PlayerX - enemy.X;
                float dy = PlayerY - enemy.Y;
                float distance = (float) Math.Sqrt(dx * dx + dy * dy);
                if (distance > 0.01f)
                {
                    enemy.X += dx / distance * enemy.Speed * deltaTime;
                    enemy.Y += dy / distance * enemy.Speed * deltaTime;
                }

                enemy.X = Clamp(enemy.X, ArenaLeft + 22f, ArenaRight - 22f);
                enemy.Y = Clamp(enemy.Y, ArenaTop + 22f, ArenaBottom - 22f);
                if (_invulnerable <= 0f && distance <= PlayerRadius + 26f)
                {
                    Health--;
                    _invulnerable = 1.05f;
                    if (Health <= 0)
                    {
                        Health = 0;
                        if (Score > BestScore)
                        {
                            BestScore = Score;
                        }

                        Screen = RuinsScreen.GameOver;
                        GameOverMenu.Select(0);
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// Updates the pickups
        /// </summary>
        private void UpdatePickups()
        {
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                RuinsPickup pickup = _pickups[i];
                float dx = pickup.X - PlayerX;
                float dy = pickup.Y - PlayerY;
                if (dx * dx + dy * dy > 54f * 54f)
                {
                    continue;
                }

                if (pickup.IsHeart)
                {
                    Health = Math.Min(MaxHealth, Health + 1);
                }
                else
                {
                    Score += 10;
                    if (Score > BestScore)
                    {
                        BestScore = Score;
                    }
                }

                _pickups.RemoveAt(i);
            }
        }

        /// <summary>
        /// Builds the obstacles
        /// </summary>
        private void BuildObstacles()
        {
            _obstacles.Add(new RuinsObstacle { X = 270f, Y = 250f, Width = 96f, Height = 96f });
            _obstacles.Add(new RuinsObstacle { X = 914f, Y = 250f, Width = 96f, Height = 96f });
            _obstacles.Add(new RuinsObstacle { X = 270f, Y = 430f, Width = 96f, Height = 96f });
            _obstacles.Add(new RuinsObstacle { X = 914f, Y = 430f, Width = 96f, Height = 96f });
            _obstacles.Add(new RuinsObstacle { X = 592f, Y = 330f, Width = 96f, Height = 96f });
        }

        /// <summary>
        /// Spawns the wave using the specified wave
        /// </summary>
        /// <param name="wave">The wave</param>
        private void SpawnWave(int wave)
        {
            int count = 2 + wave * 2;
            for (int i = 0; i < count; i++)
            {
                int edge = (int) (NextRandom() % 4);
                float x;
                float y;
                if (edge == 0)
                {
                    x = ArenaLeft + 30f;
                    y = ArenaTop + 30f + NextRandom() % (int) (ArenaBottom - ArenaTop - 60f);
                }
                else if (edge == 1)
                {
                    x = ArenaRight - 30f;
                    y = ArenaTop + 30f + NextRandom() % (int) (ArenaBottom - ArenaTop - 60f);
                }
                else if (edge == 2)
                {
                    x = ArenaLeft + 30f + NextRandom() % (int) (ArenaRight - ArenaLeft - 60f);
                    y = ArenaTop + 30f;
                }
                else
                {
                    x = ArenaLeft + 30f + NextRandom() % (int) (ArenaRight - ArenaLeft - 60f);
                    y = ArenaBottom - 30f;
                }

                AddEnemy(x, y, wave >= 3 ? 3 : 2, 85f + wave * 9f);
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

        /// <summary>
        /// Clamps the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        private static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }
    }
}
