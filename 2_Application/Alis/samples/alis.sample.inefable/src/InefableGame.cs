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
    ///     Identifies a gameplay event used for audio and visual feedback.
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
        Victory,

        /// <summary>The player dashed.</summary>
        Dash,

        /// <summary>An overcharge pickup was collected.</summary>
        Powerup,

        /// <summary>An enemy fired a projectile.</summary>
        EnemyShot,

        /// <summary>The final wave boss entered the arena.</summary>
        Boss
    }

    /// <summary>
    ///     One chasing enemy in the Inefable dungeon arena.
    /// </summary>
    public sealed class InefableEnemy
    {
        /// <summary>Blob chaser kind.</summary>
        public const int BlobKind = 0;

        /// <summary>Skeleton flanker kind.</summary>
        public const int SkeletonKind = 1;

        /// <summary>Witch ranged caster kind.</summary>
        public const int WitchKind = 2;

        /// <summary>Final wave Warden boss kind.</summary>
        public const int WardenKind = 3;

        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets health points.</summary>
        public int Health { get; set; } = 2;

        /// <summary>Gets or sets maximum health points.</summary>
        public int MaxHealth { get; set; } = 2;

        /// <summary>Gets or sets chase speed.</summary>
        public float Speed { get; set; } = 105f;

        /// <summary>Gets or sets the visual kind (0 Blob, 1 Skeleton, 2 Witch, 3 Warden).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets collision and draw radius.</summary>
        public float Radius { get; set; } = 24f;

        /// <summary>Gets or sets remaining special attack cooldown seconds.</summary>
        public float ShotCooldown { get; set; }

        /// <summary>Gets or sets remaining hit flash seconds.</summary>
        public float HitFlash { get; set; }

        /// <summary>Gets or sets whether the enemy is alive.</summary>
        public bool Alive { get; set; } = true;

        /// <summary>Gets whether this enemy is the final wave boss.</summary>
        public bool IsBoss => Kind == WardenKind;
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
    ///     One enemy projectile aimed at the player.
    /// </summary>
    public sealed class InefableEnemyShot
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets velocity X.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets velocity Y.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets collision radius.</summary>
        public float Radius { get; set; } = 7f;

        /// <summary>Gets or sets remaining life.</summary>
        public float Life { get; set; } = 4.5f;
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

        /// <summary>Gets or sets whether this is an overcharge pickup.</summary>
        public bool IsPower { get; set; }
    }

    /// <summary>
    ///     One solid arena pillar or wall that blocks movement and projectiles.
    /// </summary>
    public sealed class InefableObstacle
    {
        /// <summary>Gets or sets left X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets top Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets width.</summary>
        public float Width { get; set; }

        /// <summary>Gets or sets height.</summary>
        public float Height { get; set; }

        /// <summary>Gets center X.</summary>
        public float CenterX => X + Width * 0.5f;

        /// <summary>Gets center Y.</summary>
        public float CenterY => Y + Height * 0.5f;
    }

    /// <summary>
    ///     Deterministic top-down wave arena: move, aim by facing, fire projectiles, dash through
    ///     danger, defeat Blob/Skeleton/Witch waves, survive the final Warden boss, collect coins,
    ///     hearts and overcharge pickups, and clear five waves to win.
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

        /// <summary>Dash distance in pixels.</summary>
        public const float DashDistance = 128f;

        /// <summary>Dash cooldown in seconds.</summary>
        public const float DashCooldownSeconds = 1.35f;

        /// <summary>Overcharge shot power duration in seconds.</summary>
        public const float PowerDuration = 8f;

        /// <summary>Combo window in seconds.</summary>
        public const float ComboDuration = 4f;

        /// <summary>
        /// The inefable enemy
        /// </summary>
        private readonly List<InefableEnemy> _enemies = new List<InefableEnemy>();
        /// <summary>
        /// The inefable shot
        /// </summary>
        private readonly List<InefableShot> _shots = new List<InefableShot>();
        /// <summary>
        /// The inefable enemy shot
        /// </summary>
        private readonly List<InefableEnemyShot> _enemyShots = new List<InefableEnemyShot>();
        /// <summary>
        /// The inefable pickup
        /// </summary>
        private readonly List<InefablePickup> _pickups = new List<InefablePickup>();
        /// <summary>
        /// The inefable obstacle
        /// </summary>
        private readonly List<InefableObstacle> _obstacles = new List<InefableObstacle>();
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
        /// The dash cooldown
        /// </summary>
        private float _dashCooldown;
        /// <summary>
        /// The power seconds
        /// </summary>
        private float _powerSeconds;
        /// <summary>
        /// The combo timer
        /// </summary>
        private float _comboTimer;
        /// <summary>
        /// The combo
        /// </summary>
        private int _combo = 1;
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
            BuildObstacles();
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

        /// <summary>Gets remaining dash cooldown seconds.</summary>
        public float DashCooldown => _dashCooldown;

        /// <summary>Gets remaining overcharge shot seconds.</summary>
        public float PowerSeconds => _powerSeconds;

        /// <summary>Gets whether overcharge triple shot is active.</summary>
        public bool IsPowerActive => _powerSeconds > 0f;

        /// <summary>Gets the current kill combo multiplier.</summary>
        public int Combo => _combo;

        /// <summary>Gets remaining combo window seconds.</summary>
        public float ComboSeconds => _comboTimer;

        /// <summary>Gets the number of defeated enemies in this run.</summary>
        public int Kills { get; private set; }

        /// <summary>Gets active enemies.</summary>
        public IReadOnlyList<InefableEnemy> Enemies => _enemies;

        /// <summary>Gets active player shots.</summary>
        public IReadOnlyList<InefableShot> Shots => _shots;

        /// <summary>Gets active enemy projectiles.</summary>
        public IReadOnlyList<InefableEnemyShot> EnemyShots => _enemyShots;

        /// <summary>Gets active pickups.</summary>
        public IReadOnlyList<InefablePickup> Pickups => _pickups;

        /// <summary>Gets arena obstacles.</summary>
        public IReadOnlyList<InefableObstacle> Obstacles => _obstacles;

        /// <summary>Gets the latest gameplay event.</summary>
        public InefableEvent LastEvent { get; private set; }

        /// <summary>Gets the world X coordinate associated with the last event.</summary>
        public float LastEventX { get; private set; }

        /// <summary>Gets the world Y coordinate associated with the last event.</summary>
        public float LastEventY { get; private set; }

        /// <summary>Gets whether the last Hit event killed its target.</summary>
        public bool LastEventKill { get; private set; }

        /// <summary>Starts a fresh dungeon run.</summary>
        public void StartGame()
        {
            _enemies.Clear();
            _shots.Clear();
            _enemyShots.Clear();
            _pickups.Clear();
            _shotCooldown = 0f;
            _invulnerable = 1.2f;
            _waveDelay = 0f;
            _dashCooldown = 0f;
            _powerSeconds = 0f;
            _combo = 1;
            _comboTimer = 0f;
            _randomState = 0x1EEFAB1E;
            Health = MaxHealth;
            Score = 0;
            Kills = 0;
            Wave = 1;
            Elapsed = 0f;
            PlayerX = DesignWidth * 0.5f;
            PlayerY = DesignHeight * 0.5f;
            _facingX = 1f;
            _facingY = 0f;
            LastEvent = InefableEvent.None;
            LastEventX = PlayerX;
            LastEventY = PlayerY;
            LastEventKill = false;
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

            bool powered = _powerSeconds > 0f;
            AddPlayerShot(_facingX, _facingY);
            if (powered)
            {
                AddPlayerShot(RotateX(_facingX, _facingY, -0.22f), RotateY(_facingX, _facingY, -0.22f));
                AddPlayerShot(RotateX(_facingX, _facingY, 0.22f), RotateY(_facingX, _facingY, 0.22f));
            }

            _shotCooldown = powered ? 0.12f : 0.24f;
            LastEvent = InefableEvent.Shoot;
            LastEventX = PlayerX + _facingX * 34f;
            LastEventY = PlayerY + _facingY * 34f;
            LastEventKill = false;
            return true;
        }

        /// <summary>Attempts to dash in the facing direction, crossing short gaps and dodging attacks.</summary>
        /// <returns>True when a dash was performed.</returns>
        public bool TryDash()
        {
            if (Screen != InefableScreen.Playing || _dashCooldown > 0f)
            {
                return false;
            }

            float length = (float) Math.Sqrt(_facingX * _facingX + _facingY * _facingY);
            float dx = length > 0.001f ? _facingX / length : 1f;
            float dy = length > 0.001f ? _facingY / length : 0f;
            int steps = 8;
            float stepDistance = DashDistance / steps;
            for (int i = 0; i < steps; i++)
            {
                float nextX = Clamp(PlayerX + dx * stepDistance, ArenaLeft + PlayerRadius, ArenaRight - PlayerRadius);
                float nextY = Clamp(PlayerY + dy * stepDistance, ArenaTop + PlayerRadius, ArenaBottom - PlayerRadius);
                bool moved = false;
                if (!IsBlocked(nextX, PlayerY, PlayerRadius))
                {
                    PlayerX = nextX;
                    moved = true;
                }

                if (!IsBlocked(PlayerX, nextY, PlayerRadius))
                {
                    PlayerY = nextY;
                    moved = true;
                }

                if (!moved)
                {
                    break;
                }
            }

            _dashCooldown = DashCooldownSeconds;
            _invulnerable = Math.Max(_invulnerable, 0.3f);
            LastEvent = InefableEvent.Dash;
            LastEventX = PlayerX;
            LastEventY = PlayerY;
            LastEventKill = false;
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
            LastEventKill = false;
            if (_shotCooldown > 0f)
            {
                _shotCooldown -= deltaTime;
            }

            if (_invulnerable > 0f)
            {
                _invulnerable -= deltaTime;
            }

            if (_dashCooldown > 0f)
            {
                _dashCooldown -= deltaTime;
            }

            if (_powerSeconds > 0f)
            {
                _powerSeconds -= deltaTime;
            }

            if (_comboTimer > 0f)
            {
                _comboTimer -= deltaTime;
                if (_comboTimer <= 0f)
                {
                    _combo = 1;
                }
            }

            float length = (float) Math.Sqrt(moveX * moveX + moveY * moveY);
            if (length > 0.001f)
            {
                moveX /= length;
                moveY /= length;
                _facingX = moveX;
                _facingY = moveY;
                MovePlayer(moveX * PlayerSpeed * deltaTime, moveY * PlayerSpeed * deltaTime);
            }

            UpdateShots(deltaTime);
            UpdateEnemyShots(deltaTime);
            if (Screen != InefableScreen.Playing)
            {
                return;
            }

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

                            _waveDelay = 0f;
                            _enemyShots.Clear();
                            Screen = InefableScreen.Victory;
                            VictoryMenu.Select(0);
                            LastEvent = InefableEvent.Victory;
                            LastEventX = DesignWidth * 0.5f;
                            LastEventY = DesignHeight * 0.5f;
                            return;
                        }

                        Wave++;
                        _waveDelay = 0f;
                        _enemyShots.Clear();
                        SpawnWave(Wave);
                        LastEvent = Wave == TotalWaves ? InefableEvent.Boss : InefableEvent.Wave;
                        LastEventX = DesignWidth * 0.5f;
                        LastEventY = DesignHeight * 0.32f;
                    }
                }
            }
            else
            {
                _waveDelay = 0f;
            }
        }

        /// <summary>Adds a deterministic enemy for tests.</summary>
        internal void AddEnemy(float x, float y, int health = 2, float speed = 105f, int kind = 0)
        {
            InefableEnemy enemy = new InefableEnemy
            {
                X = x,
                Y = y,
                Health = health,
                MaxHealth = health,
                Speed = speed,
                Kind = kind,
                Radius = kind == InefableEnemy.WardenKind ? 46f : 24f
            };
            if (kind == InefableEnemy.WitchKind)
            {
                enemy.ShotCooldown = 0.9f;
            }
            else if (kind == InefableEnemy.WardenKind)
            {
                enemy.ShotCooldown = 1.5f;
            }

            _enemies.Add(enemy);
        }

        /// <summary>Removes all enemies for deterministic tests.</summary>
        internal void ClearEnemiesForTest()
        {
            _enemies.Clear();
        }

        /// <summary>Removes all enemy projectiles for deterministic tests.</summary>
        internal void ClearEnemyShotsForTest()
        {
            _enemyShots.Clear();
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
            _dashCooldown = 0f;
        }

        /// <summary>Adds a pickup for deterministic tests.</summary>
        internal void AddPickup(float x, float y, bool isHeart)
        {
            AddPickup(x, y, isHeart, false);
        }

        /// <summary>Adds a pickup for deterministic tests, optionally overcharge.</summary>
        internal void AddPickup(float x, float y, bool isHeart, bool isPower)
        {
            _pickups.Add(new InefablePickup { X = x, Y = y, IsHeart = isHeart, IsPower = isPower });
        }

        /// <summary>Adds an enemy projectile for deterministic tests.</summary>
        internal void AddEnemyShot(float x, float y, float vx, float vy, float life = 4.5f)
        {
            _enemyShots.Add(new InefableEnemyShot { X = x, Y = y, Vx = vx, Vy = vy, Life = life });
        }

        /// <summary>Sets overcharge seconds for deterministic tests.</summary>
        internal void SetPowerForTest(float seconds)
        {
            _powerSeconds = seconds;
        }

        /// <summary>Builds the solid pillars and walls of the arena.</summary>
        private void BuildObstacles()
        {
            _obstacles.Add(new InefableObstacle { X = 348f, Y = 214f, Width = 62f, Height = 62f });
            _obstacles.Add(new InefableObstacle { X = 870f, Y = 214f, Width = 62f, Height = 62f });
            _obstacles.Add(new InefableObstacle { X = 348f, Y = 444f, Width = 62f, Height = 62f });
            _obstacles.Add(new InefableObstacle { X = 870f, Y = 444f, Width = 62f, Height = 62f });
            _obstacles.Add(new InefableObstacle { X = 590f, Y = 132f, Width = 100f, Height = 42f });
            _obstacles.Add(new InefableObstacle { X = 590f, Y = 586f, Width = 100f, Height = 42f });
        }

        /// <summary>Spawns the wave using the specified wave number.</summary>
        /// <param name="wave">The wave number.</param>
        private void SpawnWave(int wave)
        {
            if (wave >= TotalWaves)
            {
                AddEnemy(DesignWidth * 0.5f, ArenaTop + 84f, 24, 72f, InefableEnemy.WardenKind);
                for (int i = 0; i < 4; i++)
                {
                    SpawnRandomEnemy(wave, i, i % 2 == 0);
                }

                return;
            }

            int count = 2 + wave * 2;
            for (int i = 0; i < count; i++)
            {
                SpawnRandomEnemy(wave, i, true);
            }
        }

        /// <summary>Spawns one enemy at a deterministic arena edge position.</summary>
        private void SpawnRandomEnemy(int wave, int index, bool allowWitch)
        {
            float x;
            float y;
            int edge = (int) (NextRandom() % 4);
            if (edge == 0)
            {
                x = ArenaLeft + 24f;
                y = ArenaTop + 34f + NextRandom() % (int) (ArenaBottom - ArenaTop - 68f);
            }
            else if (edge == 1)
            {
                x = ArenaRight - 24f;
                y = ArenaTop + 34f + NextRandom() % (int) (ArenaBottom - ArenaTop - 68f);
            }
            else if (edge == 2)
            {
                x = ArenaLeft + 34f + NextRandom() % (int) (ArenaRight - ArenaLeft - 68f);
                y = ArenaTop + 24f;
            }
            else
            {
                x = ArenaLeft + 34f + NextRandom() % (int) (ArenaRight - ArenaLeft - 68f);
                y = ArenaBottom - 24f;
            }

            int kind = (index + wave) % 3;
            if (kind == InefableEnemy.WitchKind && !allowWitch)
            {
                kind = InefableEnemy.BlobKind;
            }

            int health = kind == InefableEnemy.WitchKind ? 3 : kind == InefableEnemy.SkeletonKind ? 2 : 1;
            float speed = 88f + wave * 10f + (kind == InefableEnemy.SkeletonKind ? 18f : 0f);
            AddEnemy(x, y, health, speed, kind);
        }

        /// <summary>Moves the player with sub-stepped, axis-separated obstacle collision.</summary>
        private void MovePlayer(float dx, float dy)
        {
            float distance = Math.Max(Math.Abs(dx), Math.Abs(dy));
            int steps = Math.Max(1, (int) Math.Ceiling(distance / 8f));
            float stepX = dx / steps;
            float stepY = dy / steps;
            for (int i = 0; i < steps; i++)
            {
                float nextX = Clamp(PlayerX + stepX, ArenaLeft + PlayerRadius, ArenaRight - PlayerRadius);
                if (!IsBlocked(nextX, PlayerY, PlayerRadius))
                {
                    PlayerX = nextX;
                }

                float nextY = Clamp(PlayerY + stepY, ArenaTop + PlayerRadius, ArenaBottom - PlayerRadius);
                if (!IsBlocked(PlayerX, nextY, PlayerRadius))
                {
                    PlayerY = nextY;
                }
            }
        }

        /// <summary>Moves an enemy with axis-separated obstacle collision.</summary>
        private void MoveEnemy(InefableEnemy enemy, float dx, float dy)
        {
            float nextX = Clamp(enemy.X + dx, ArenaLeft + enemy.Radius, ArenaRight - enemy.Radius);
            if (!IsBlocked(nextX, enemy.Y, enemy.Radius))
            {
                enemy.X = nextX;
            }

            float nextY = Clamp(enemy.Y + dy, ArenaTop + enemy.Radius, ArenaBottom - enemy.Radius);
            if (!IsBlocked(enemy.X, nextY, enemy.Radius))
            {
                enemy.Y = nextY;
            }
        }

        /// <summary>Returns whether a circle collides with any arena obstacle.</summary>
        private bool IsBlocked(float x, float y, float radius)
        {
            for (int i = 0; i < _obstacles.Count; i++)
            {
                InefableObstacle obstacle = _obstacles[i];
                if (x + radius > obstacle.X && x - radius < obstacle.X + obstacle.Width &&
                    y + radius > obstacle.Y && y - radius < obstacle.Y + obstacle.Height)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Adds one player projectile in the supplied normalized direction.</summary>
        private void AddPlayerShot(float dirX, float dirY)
        {
            float length = (float) Math.Sqrt(dirX * dirX + dirY * dirY);
            if (length > 0.001f)
            {
                dirX /= length;
                dirY /= length;
            }

            _shots.Add(new InefableShot
            {
                X = PlayerX + dirX * 26f,
                Y = PlayerY + dirY * 26f,
                Vx = dirX * ShotSpeed,
                Vy = dirY * ShotSpeed
            });
        }

        /// <summary>Rotates a direction X component by an angle in radians.</summary>
        private static float RotateX(float x, float y, float angle)
        {
            return (float) (x * Math.Cos(angle) - y * Math.Sin(angle));
        }

        /// <summary>Rotates a direction Y component by an angle in radians.</summary>
        private static float RotateY(float x, float y, float angle)
        {
            return (float) (x * Math.Sin(angle) + y * Math.Cos(angle));
        }

        /// <summary>Updates player shots, obstacles and enemy impacts.</summary>
        private void UpdateShots(float deltaTime)
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                InefableShot shot = _shots[i];
                shot.X += shot.Vx * deltaTime;
                shot.Y += shot.Vy * deltaTime;
                shot.Life -= deltaTime;
                if (shot.Life <= 0f || shot.X < ArenaLeft || shot.X > ArenaRight ||
                    shot.Y < ArenaTop || shot.Y > ArenaBottom || IsBlocked(shot.X, shot.Y, 4f))
                {
                    _shots.RemoveAt(i);
                    continue;
                }

                for (int e = 0; e < _enemies.Count; e++)
                {
                    InefableEnemy enemy = _enemies[e];
                    float dx = enemy.X - shot.X;
                    float dy = enemy.Y - shot.Y;
                    float hitRadius = enemy.Radius + 8f;
                    if (dx * dx + dy * dy > hitRadius * hitRadius)
                    {
                        continue;
                    }

                    _shots.RemoveAt(i);
                    LastEvent = InefableEvent.Hit;
                    LastEventX = enemy.X;
                    LastEventY = enemy.Y;
                    LastEventKill = enemy.Health <= 1;
                    DamageEnemy(enemy, 1);
                    break;
                }
            }
        }

        /// <summary>Applies damage to an enemy and kills it when health reaches zero.</summary>
        private void DamageEnemy(InefableEnemy enemy, int amount)
        {
            enemy.Health -= amount;
            enemy.HitFlash = 0.16f;
            if (enemy.Health <= 0)
            {
                KillEnemy(enemy);
            }
        }

        /// <summary>Removes an enemy, awards combo score and drops pickups.</summary>
        private void KillEnemy(InefableEnemy enemy)
        {
            _enemies.Remove(enemy);
            Kills++;
            int multiplier = Math.Max(1, _combo);
            Score += 15 * multiplier;
            if (Score > BestScore)
            {
                BestScore = Score;
            }

            _combo = Math.Min(8, multiplier + 1);
            _comboTimer = ComboDuration;
            _pickups.Add(new InefablePickup { X = enemy.X, Y = enemy.Y, IsHeart = false });
            if (Health < MaxHealth && NextRandom() % 100 < 26)
            {
                _pickups.Add(new InefablePickup { X = enemy.X + 20f, Y = enemy.Y, IsHeart = true });
            }

            if (NextRandom() % 100 < 15)
            {
                _pickups.Add(new InefablePickup { X = enemy.X - 20f, Y = enemy.Y, IsPower = true });
            }

            if (enemy.IsBoss)
            {
                _pickups.Add(new InefablePickup { X = enemy.X + 28f, Y = enemy.Y - 18f, IsHeart = true });
                _pickups.Add(new InefablePickup { X = enemy.X - 28f, Y = enemy.Y - 18f, IsPower = true });
                _pickups.Add(new InefablePickup { X = enemy.X, Y = enemy.Y + 30f, IsHeart = false });
            }
        }

        /// <summary>Updates enemy movement, special attacks and contact damage.</summary>
        private void UpdateEnemies(float deltaTime)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                InefableEnemy enemy = _enemies[i];
                if (enemy.HitFlash > 0f)
                {
                    enemy.HitFlash -= deltaTime;
                }

                if (enemy.ShotCooldown > 0f)
                {
                    enemy.ShotCooldown -= deltaTime;
                }

                float dx = PlayerX - enemy.X;
                float dy = PlayerY - enemy.Y;
                float distance = (float) Math.Sqrt(dx * dx + dy * dy);
                if (distance > 0.01f)
                {
                    float dirX = dx / distance;
                    float dirY = dy / distance;
                    float step = enemy.Speed * deltaTime;
                    float moveX = dirX * step;
                    float moveY = dirY * step;
                    if (enemy.Kind == InefableEnemy.WitchKind)
                    {
                        if (distance < 250f)
                        {
                            moveX = -dirX * step * 0.75f;
                            moveY = -dirY * step * 0.75f;
                        }
                        else if (distance < 360f)
                        {
                            moveX = 0f;
                            moveY = 0f;
                        }

                        float strafe = (float) Math.Sin(Elapsed * 2.1f + i * 1.3f) * step * 0.35f;
                        moveX += -dirY * strafe;
                        moveY += dirX * strafe;
                    }
                    else if (enemy.Kind == InefableEnemy.SkeletonKind)
                    {
                        float strafe = (float) Math.Sin(Elapsed * 3.2f + i * 1.7f) * step * 0.32f;
                        moveX += -dirY * strafe;
                        moveY += dirX * strafe;
                    }

                    MoveEnemy(enemy, moveX, moveY);
                }

                if (enemy.Kind == InefableEnemy.WitchKind && distance < 560f && enemy.ShotCooldown <= 0f)
                {
                    enemy.ShotCooldown = Math.Max(1.3f, 2.4f - Wave * 0.1f);
                    FireEnemyShotAt(enemy, PlayerX, PlayerY, 245f);
                    LastEvent = InefableEvent.EnemyShot;
                    LastEventX = enemy.X;
                    LastEventY = enemy.Y;
                }
                else if (enemy.Kind == InefableEnemy.WardenKind && enemy.ShotCooldown <= 0f)
                {
                    enemy.ShotCooldown = 2.4f;
                    int burst = 6;
                    for (int shot = 0; shot < burst; shot++)
                    {
                        float angle = shot * (float) Math.PI * 2f / burst + Elapsed * 0.5f;
                        AddEnemyShot(enemy.X, enemy.Y, (float) Math.Cos(angle) * 190f,
                            (float) Math.Sin(angle) * 190f);
                    }

                    LastEvent = InefableEvent.EnemyShot;
                    LastEventX = enemy.X;
                    LastEventY = enemy.Y;
                }

                float contactX = PlayerX - enemy.X;
                float contactY = PlayerY - enemy.Y;
                float contactDistance = (float) Math.Sqrt(contactX * contactX + contactY * contactY);
                if (_invulnerable <= 0f && contactDistance <= PlayerRadius + enemy.Radius)
                {
                    DamagePlayer(1);
                    if (Screen != InefableScreen.Playing)
                    {
                        return;
                    }
                }
            }
        }

        /// <summary>Fires one enemy projectile toward a target point.</summary>
        private void FireEnemyShotAt(InefableEnemy enemy, float targetX, float targetY, float speed)
        {
            float dx = targetX - enemy.X;
            float dy = targetY - enemy.Y;
            float length = (float) Math.Sqrt(dx * dx + dy * dy);
            if (length <= 0.01f)
            {
                return;
            }

            float dirX = dx / length;
            float dirY = dy / length;
            AddEnemyShot(enemy.X + dirX * enemy.Radius, enemy.Y + dirY * enemy.Radius,
                dirX * speed, dirY * speed);
        }

        /// <summary>Updates enemy projectiles and player collisions.</summary>
        private void UpdateEnemyShots(float deltaTime)
        {
            for (int i = _enemyShots.Count - 1; i >= 0; i--)
            {
                InefableEnemyShot shot = _enemyShots[i];
                shot.X += shot.Vx * deltaTime;
                shot.Y += shot.Vy * deltaTime;
                shot.Life -= deltaTime;
                if (shot.Life <= 0f || shot.X < ArenaLeft || shot.X > ArenaRight ||
                    shot.Y < ArenaTop || shot.Y > ArenaBottom || IsBlocked(shot.X, shot.Y, shot.Radius))
                {
                    _enemyShots.RemoveAt(i);
                    continue;
                }

                float dx = PlayerX - shot.X;
                float dy = PlayerY - shot.Y;
                float hitRadius = PlayerRadius + shot.Radius;
                if (_invulnerable <= 0f && dx * dx + dy * dy <= hitRadius * hitRadius)
                {
                    _enemyShots.RemoveAt(i);
                    DamagePlayer(1);
                    if (Screen != InefableScreen.Playing)
                    {
                        return;
                    }
                }
            }
        }

        /// <summary>Applies damage to the player, resetting the combo and ending the run at zero health.</summary>
        private void DamagePlayer(int amount)
        {
            Health -= amount;
            _invulnerable = 1.05f;
            _combo = 1;
            _comboTimer = 0f;
            LastEvent = InefableEvent.Damage;
            LastEventX = PlayerX;
            LastEventY = PlayerY;
            LastEventKill = false;
            if (Health <= 0)
            {
                Health = 0;
                if (Score > BestScore)
                {
                    BestScore = Score;
                }

                Screen = InefableScreen.GameOver;
                GameOverMenu.Select(0);
            }
        }

        /// <summary>Updates pickups, magnet movement and collection effects.</summary>
        private void UpdatePickups(float deltaTime)
        {
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                InefablePickup pickup = _pickups[i];
                float dx = PlayerX - pickup.X;
                float dy = PlayerY - pickup.Y;
                float distance = (float) Math.Sqrt(dx * dx + dy * dy);
                if (distance > 52f && distance < 150f && distance > 0.01f)
                {
                    float pull = 150f * deltaTime;
                    pickup.X += dx / distance * pull;
                    pickup.Y += dy / distance * pull;
                    dx = PlayerX - pickup.X;
                    dy = PlayerY - pickup.Y;
                    distance = (float) Math.Sqrt(dx * dx + dy * dy);
                }

                if (distance > 52f)
                {
                    continue;
                }

                if (pickup.IsPower)
                {
                    _powerSeconds = Math.Max(_powerSeconds, PowerDuration);
                }
                else if (pickup.IsHeart)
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
                LastEvent = pickup.IsPower ? InefableEvent.Powerup : InefableEvent.Pickup;
                LastEventX = pickup.X;
                LastEventY = pickup.Y;
                LastEventKill = false;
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
