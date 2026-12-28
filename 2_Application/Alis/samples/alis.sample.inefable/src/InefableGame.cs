// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:InefableGame.cs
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

namespace Alis.Sample.Inefable
{
    /// <summary>
    ///     Identifies which screen the Inefable sample is showing.
    /// </summary>
    public enum InefableScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Active dungeon wave.</summary>
        Playing,

        /// <summary>Paused wave.</summary>
        Paused,

        /// <summary>Finished run.</summary>
        GameOver,

        /// <summary>All dungeon waves cleared.</summary>
        Victory
    }

    /// <summary>
    ///     Identifies a gameplay event used for audio feedback.
    /// </summary>
    public enum InefableEvent
    {
        /// <summary>No event.</summary>
        None,

        /// <summary>The player fired.</summary>
        Shoot,

        /// <summary>An enemy was hit.</summary>
        Hit,

        /// <summary>A pickup was collected.</summary>
        Pickup,

        /// <summary>The player took damage.</summary>
        Damage,

        /// <summary>A new wave started.</summary>
        Wave,

        /// <summary>The run was completed.</summary>
        Victory
    }

    /// <summary>
    ///     One chasing enemy in the Inefable dungeon arena.
    /// </summary>
    public sealed class InefableEnemy
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets health points.</summary>
        public int Health { get; set; } = 2;

        /// <summary>Gets or sets chase speed.</summary>
        public float Speed { get; set; } = 105f;

        /// <summary>Gets or sets the visual kind (0 Blob, 1 Skeleton, 2 Witch).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets whether the enemy is alive.</summary>
        public bool Alive { get; set; } = true;
    }

    /// <summary>
    ///     One player projectile.
    /// </summary>
    public sealed class InefableShot
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets velocity X.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets velocity Y.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets remaining life.</summary>
        public float Life { get; set; } = 1.5f;
    }

    /// <summary>
    ///     One collectible pickup dropped by an enemy.
    /// </summary>
    public sealed class InefablePickup
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets whether this is a heart.</summary>
        public bool IsHeart { get; set; }
    }

    /// <summary>
    ///     Deterministic top-down wave arena: move, aim by facing, fire projectiles, defeat
    ///     Blob/Skeleton/Witch waves, collect coins and hearts, survive five waves to win.
    /// </summary>
    public sealed class InefableGame
    {
        /// <summary>Logical design width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical design height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Arena minimum X.</summary>
        public const float ArenaLeft = 70f;

        /// <summary>Arena maximum X.</summary>
        public const float ArenaRight = 1210f;

        /// <summary>Arena minimum Y.</summary>
        public const float ArenaTop = 70f;

        /// <summary>Arena maximum Y.</summary>
        public const float ArenaBottom = 650f;

        /// <summary>Player movement speed.</summary>
        public const float PlayerSpeed = 285f;

        /// <summary>Projectile speed.</summary>
        public const float ShotSpeed = 660f;

        /// <summary>Maximum health.</summary>
        public const int MaxHealth = 5;

        /// <summary>Total waves required for victory.</summary>
        public const int TotalWaves = 5;

        /// <summary>Player collision radius.</summary>
        public const float PlayerRadius = 21f;

        /// <summary>
        /// The inefable enemy
        /// </summary>
        private readonly List<InefableEnemy> _enemies = new List<InefableEnemy>();
        /// <summary>
        /// The inefable shot
        /// </summary>
        private readonly List<InefableShot> _shots = new List<InefableShot>();
        /// <summary>
        /// The inefable pickup
        /// </summary>
        private readonly List<InefablePickup> _pickups = new List<InefablePickup>();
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
        private uint _randomState = 0x1EEFAB1E;

        /// <summary>Initializes the game in the main menu.</summary>
        public InefableGame()
        {
            MainMenu = new UiMenu(new[] { "Enter Dungeon", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Try Again", "Main Menu" });
            VictoryMenu = new UiMenu(new[] { "Delve Again", "Main Menu" });
            Screen = InefableScreen.Menu;
            PlayerX = DesignWidth * 0.5f;
            PlayerY = DesignHeight * 0.5f;
        }

        /// <summary>Gets the current screen.</summary>
        public InefableScreen Screen { get; private set; }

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
        public float FacingX => _facingX;

        /// <summary>Gets player facing Y.</summary>
        public float FacingY => _facingY;

        /// <summary>Gets remaining health.</summary>
        public int Health { get; private set; } = MaxHealth;

        /// <summary>Gets current score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets best score this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets the current wave number (1 based).</summary>
        public int Wave { get; private set; } = 1;

        /// <summary>Gets elapsed seconds in the current run.</summary>
        public float Elapsed { get; private set; }

        /// <summary>Gets remaining invulnerability seconds.</summary>
        public float InvulnerableSeconds => _invulnerable;

        /// <summary>Gets active enemies.</summary>
        public IReadOnlyList<InefableEnemy> Enemies => _enemies;

        /// <summary>Gets active shots.</summary>
        public IReadOnlyList<InefableShot> Shots => _shots;

        /// <summary>Gets active pickups.</summary>
        public IReadOnlyList<InefablePickup> Pickups => _pickups;

        /// <summary>Gets the latest gameplay event.</summary>
        public InefableEvent LastEvent { get; private set; }

        /// <summary>Starts a fresh dungeon run.</summary>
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
            LastEvent = InefableEvent.None;
            Screen = InefableScreen.Playing;
            SpawnWave(1);
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = InefableScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses an active run.</summary>
        public void Pause()
        {
            if (Screen == InefableScreen.Playing)
            {
                Screen = InefableScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused run.</summary>
        public void Resume()
        {
            if (Screen == InefableScreen.Paused)
            {
                Screen = InefableScreen.Playing;
            }
        }

        /// <summary>Attempts to fire a projectile in the facing direction.</summary>
        /// <returns>True when a shot was spawned.</returns>
        public bool TryShoot()
        {
            if (Screen != InefableScreen.Playing || _shotCooldown > 0f)
            {
                return false;
            }

            _shots.Add(new InefableShot
            {
                X = PlayerX + _facingX * 26f,
                Y = PlayerY + _facingY * 26f,
                Vx = _facingX * ShotSpeed,
                Vy = _facingY * ShotSpeed
            });
            _shotCooldown = 0.26f;
            LastEvent = InefableEvent.Shoot;
            return true;
        }

        /// <summary>Advances the run.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="moveX">Horizontal input in [-1, 1].</param>
        /// <param name="moveY">Vertical input in [-1, 1].</param>
        public void Update(float deltaTime, float moveX, float moveY)
        {
            if (Screen != InefableScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            Elapsed += deltaTime;
            LastEvent = InefableEvent.None;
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
                PlayerX += moveX * PlayerSpeed * deltaTime;
                PlayerY += moveY * PlayerSpeed * deltaTime;
                PlayerX = Clamp(PlayerX, ArenaLeft + PlayerRadius, ArenaRight - PlayerRadius);
                PlayerY = Clamp(PlayerY, ArenaTop + PlayerRadius, ArenaBottom - PlayerRadius);
            }

            UpdateShots(deltaTime);
            UpdateEnemies(deltaTime);
            if (Screen != InefableScreen.Playing)
            {
                return;
            }

            UpdatePickups(deltaTime);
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
                        if (Wave >= TotalWaves)
                        {
                            if (Score > BestScore)
                            {
                                BestScore = Score;
                            }

                            Screen = InefableScreen.Victory;
                            VictoryMenu.Select(0);
                            LastEvent = InefableEvent.Victory;
                            return;
                        }

                        Wave++;
                        SpawnWave(Wave);
                        LastEvent = InefableEvent.Wave;
                    }
                }
            }
        }

        /// <summary>Adds a deterministic enemy for tests.</summary>
        internal void AddEnemy(float x, float y, int health = 2, float speed = 105f, int kind = 0)
        {
            _enemies.Add(new InefableEnemy { X = x, Y = y, Health = health, Speed = speed, Kind = kind });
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

        /// <summary>Adds a pickup for deterministic tests.</summary>
        internal void AddPickup(float x, float y, bool isHeart)
        {
            _pickups.Add(new InefablePickup { X = x, Y = y, IsHeart = isHeart });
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
                float x;
                float y;
                int edge = (int) (NextRandom() % 4);
                if (edge == 0)
                {
                    x = ArenaLeft + 20f;
                    y = ArenaTop + 30f + NextRandom() % (int) (ArenaBottom - ArenaTop - 60f);
                }
                else if (edge == 1)
                {
                    x = ArenaRight - 20f;
                    y = ArenaTop + 30f + NextRandom() % (int) (ArenaBottom - ArenaTop - 60f);
                }
                else if (edge == 2)
                {
                    x = ArenaLeft + 30f + NextRandom() % (int) (ArenaRight - ArenaLeft - 60f);
                    y = ArenaTop + 20f;
                }
                else
                {
                    x = ArenaLeft + 30f + NextRandom() % (int) (ArenaRight - ArenaLeft - 60f);
                    y = ArenaBottom - 20f;
                }

                int kind = (i + wave) % 3;
                int health = kind == 2 ? 3 : kind == 1 ? 2 : 1;
                float speed = 88f + wave * 10f + (kind == 1 ? 18f : 0f);
                AddEnemy(x, y, health, speed, kind);
            }
        }

        /// <summary>
        /// Updates the shots using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateShots(float deltaTime)
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                InefableShot shot = _shots[i];
                shot.X += shot.Vx * deltaTime;
                shot.Y += shot.Vy * deltaTime;
                shot.Life -= deltaTime;
                if (shot.Life <= 0f || shot.X < ArenaLeft || shot.X > ArenaRight || shot.Y < ArenaTop || shot.Y > ArenaBottom)
                {
                    _shots.RemoveAt(i);
                    continue;
                }

                for (int e = 0; e < _enemies.Count; e++)
                {
                    InefableEnemy enemy = _enemies[e];
                    float dx = enemy.X - shot.X;
                    float dy = enemy.Y - shot.Y;
                    if (dx * dx + dy * dy > 34f * 34f)
                    {
                        continue;
                    }

                    enemy.Health--;
                    _shots.RemoveAt(i);
                    LastEvent = InefableEvent.Hit;
                    if (enemy.Health <= 0)
                    {
                        KillEnemy(enemy);
                    }

                    break;
                }
            }
        }

        /// <summary>
        /// Kills the enemy using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        private void KillEnemy(InefableEnemy enemy)
        {
            _enemies.Remove(enemy);
            Score += 15;
            if (Score > BestScore)
            {
                BestScore = Score;
            }

            _pickups.Add(new InefablePickup { X = enemy.X, Y = enemy.Y, IsHeart = false });
            if (Health < MaxHealth && NextRandom() % 100 < 26)
            {
                _pickups.Add(new InefablePickup { X = enemy.X + 20f, Y = enemy.Y, IsHeart = true });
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
                InefableEnemy enemy = _enemies[i];
                float dx = PlayerX - enemy.X;
                float dy = PlayerY - enemy.Y;
                float distance = (float) Math.Sqrt(dx * dx + dy * dy);
                if (distance > 0.01f)
                {
                    enemy.X += dx / distance * enemy.Speed * deltaTime;
                    enemy.Y += dy / distance * enemy.Speed * deltaTime;
                }

                enemy.X = Clamp(enemy.X, ArenaLeft + 20f, ArenaRight - 20f);
                enemy.Y = Clamp(enemy.Y, ArenaTop + 20f, ArenaBottom - 20f);
                if (_invulnerable <= 0f && distance <= PlayerRadius + 24f)
                {
                    Health--;
                    _invulnerable = 1.05f;
                    LastEvent = InefableEvent.Damage;
                    if (Health <= 0)
                    {
                        Health = 0;
                        if (Score > BestScore)
                        {
                            BestScore = Score;
                        }

                        Screen = InefableScreen.GameOver;
                        GameOverMenu.Select(0);
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// Updates the pickups using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePickups(float deltaTime)
        {
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                InefablePickup pickup = _pickups[i];
                float dx = pickup.X - PlayerX;
                float dy = pickup.Y - PlayerY;
                if (dx * dx + dy * dy <= 52f * 52f)
                {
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
                    LastEvent = InefableEvent.Pickup;
                }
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
