// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:KingGame.cs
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

namespace Alis.Sample.King.Platform
{
    /// <summary>
    ///     Pure multi-level platformer simulation with running, jumping, moving platforms,
    ///     collectible coins, multiple enemy types, lives, checkpoints, goals and menu states.
    /// </summary>
    /// <summary>Gameplay events emitted for audio and particle presentation.</summary>
    public enum KingEvent
    {
        /// <summary>No event.</summary>
        None,
        /// <summary>The player jumped.</summary>
        Jump,
        /// <summary>The player landed on a platform.</summary>
        Land,
        /// <summary>A coin was collected.</summary>
        Coin,
        /// <summary>An enemy was stomped.</summary>
        Stomp,
        /// <summary>The player was hurt.</summary>
        Hurt,
        /// <summary>The current level was completed.</summary>
        LevelComplete,
        /// <summary>The final level was completed.</summary>
        Victory,
        /// <summary>The run ended.</summary>
        GameOver
    }

    /// <summary>
    /// The king game class
    /// </summary>
    public sealed class KingGame
    {
        /// <summary>Logical viewport width.</summary>
        public const float ViewWidth = 1280f;

        /// <summary>Logical viewport height.</summary>
        public const float ViewHeight = 720f;

        /// <summary>Default compatibility world width.</summary>
        public const float WorldWidth = 2500f;

        /// <summary>Player collision width.</summary>
        public const float PlayerWidth = 48f;

        /// <summary>Player collision height.</summary>
        public const float PlayerHeight = 64f;

        /// <summary>Player horizontal speed.</summary>
        public const float PlayerSpeed = 350f;

        /// <summary>Jump impulse velocity.</summary>
        public const float JumpVelocity = -900f;

        /// <summary>Gravity acceleration.</summary>
        public const float Gravity = 2350f;

        /// <summary>Initial lives.</summary>
        public const int InitialLives = 3;

        /// <summary>Enemy collision size.</summary>
        public const float EnemySize = 48f;

        /// <summary>Points awarded for one coin.</summary>
        public const int CoinPoints = 10;

        /// <summary>Number of playable levels.</summary>
        public const int LevelCount = 3;

        /// <summary>
        /// The king plat
        /// </summary>
        private readonly List<KingPlat> _platforms = new List<KingPlat>();
        /// <summary>
        /// The king coin
        /// </summary>
        private readonly List<KingCoin> _coins = new List<KingCoin>();
        /// <summary>
        /// The king enemy
        /// </summary>
        private readonly List<KingEnemy> _enemies = new List<KingEnemy>();
        /// <summary>
        /// The standing platform
        /// </summary>
        private KingPlat _standingPlatform;
        /// <summary>
        /// The invulnerable
        /// </summary>
        private float _invulnerable;
        /// <summary>
        /// The spawn
        /// </summary>
        private float _spawnX = 110f;
        /// <summary>
        /// The spawn
        /// </summary>
        private float _spawnY = 556f;
        /// <summary>
        /// The elapsed
        /// </summary>
        private float _elapsed;

        /// <summary>Initializes the platformer level and menus.</summary>
        public KingGame()
        {
            MainMenu = new UiMenu(new[] { "Play", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Try Again", "Main Menu" });
            LevelCompleteMenu = new UiMenu(new[] { "Next Level", "Main Menu" });
            VictoryMenu = new UiMenu(new[] { "Play Again", "Main Menu" });
            Screen = KingScreen.Menu;
            LoadLevel(0);
            ResetPlayer();
        }

        /// <summary>Gets the current screen.</summary>
        public KingScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets the level-complete menu.</summary>
        public UiMenu LevelCompleteMenu { get; }

        /// <summary>Gets the victory menu.</summary>
        public UiMenu VictoryMenu { get; }

        /// <summary>Gets the current zero-based level index.</summary>
        public int LevelIndex { get; private set; }

        /// <summary>Gets the current one-based level number.</summary>
        public int LevelNumber => LevelIndex + 1;

        /// <summary>Gets the display name of the current level.</summary>
        public string LevelName { get; private set; } = "Green Meadows";

        /// <summary>Gets the visual theme of the current level.</summary>
        public KingTheme Theme { get; private set; }

        /// <summary>Gets the current level width in world pixels.</summary>
        public float LevelWidth { get; private set; } = WorldWidth;

        /// <summary>Gets player left X.</summary>
        public float PlayerX { get; private set; }

        /// <summary>Gets player top Y.</summary>
        public float PlayerY { get; private set; }

        /// <summary>Gets player horizontal velocity.</summary>
        public float PlayerVx { get; private set; }

        /// <summary>Gets player vertical velocity.</summary>
        public float PlayerVy { get; private set; }

        /// <summary>Gets whether the player is standing on a platform.</summary>
        public bool IsGrounded { get; private set; }

        /// <summary>Gets remaining lives.</summary>
        public int Lives { get; private set; } = InitialLives;

        /// <summary>Gets current score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets best score this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets camera left X clamped to the level.</summary>
        public float CameraX { get; private set; }

        /// <summary>Gets platform rectangles.</summary>
        public IReadOnlyList<KingPlat> Platforms => _platforms;

        /// <summary>Gets collectible coins.</summary>
        public IReadOnlyList<KingCoin> Coins => _coins;

        /// <summary>Gets enemies.</summary>
        public IReadOnlyList<KingEnemy> Enemies => _enemies;

        /// <summary>Gets coins collected in the current level.</summary>
        public int CoinsCollected { get; private set; }

        /// <summary>Gets total coins available in the current level.</summary>
        public int TotalCoins => _coins.Count;

        /// <summary>Gets elapsed seconds in the current level.</summary>
        public float Elapsed => _elapsed;

        /// <summary>Gets or sets the goal rectangle left X.</summary>
        public float GoalX { get; private set; } = 2360f;

        /// <summary>Gets the most recent gameplay event.</summary>
        public KingEvent LastEvent { get; private set; }

        /// <summary>Gets the world X coordinate of the last event.</summary>
        public float LastEventX { get; private set; }

        /// <summary>Gets the world Y coordinate of the last event.</summary>
        public float LastEventY { get; private set; }

        /// <summary>Gets the point value associated with the last event.</summary>
        public int LastEventValue { get; private set; }

        /// <summary>Starts a fresh run at the first level.</summary>
        public void StartGame()
        {
            Score = 0;
            Lives = InitialLives;
            LastEvent = KingEvent.None;
            LastEventX = 0f;
            LastEventY = 0f;
            LastEventValue = 0;
            LoadLevel(0);
            ResetPlayer();
            Screen = KingScreen.Playing;
        }

        /// <summary>Advances to the next level after a completed level.</summary>
        /// <returns>True when a next level was loaded.</returns>
        public bool NextLevel()
        {
            if (Screen != KingScreen.LevelComplete || LevelIndex + 1 >= LevelCount)
            {
                return false;
            }

            LoadLevel(LevelIndex + 1);
            ResetPlayer();
            Screen = KingScreen.Playing;
            return true;
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = KingScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses an active run.</summary>
        public void Pause()
        {
            if (Screen == KingScreen.Playing)
            {
                Screen = KingScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused run.</summary>
        public void Resume()
        {
            if (Screen == KingScreen.Paused)
            {
                Screen = KingScreen.Playing;
            }
        }

        /// <summary>Advances the level by one frame.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="moveLeft">Left input.</param>
        /// <param name="moveRight">Right input.</param>
        /// <param name="jumpPressed">True on the frame jump is pressed.</param>
        public void Update(float deltaTime, bool moveLeft, bool moveRight, bool jumpPressed)
        {
            if (Screen != KingScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            _elapsed += deltaTime;
            LastEvent = KingEvent.None;
            LastEventValue = 0;
            if (_invulnerable > 0f)
            {
                _invulnerable -= deltaTime;
            }

            bool wasGrounded = IsGrounded;
            float direction = (moveRight ? 1f : 0f) - (moveLeft ? 1f : 0f);
            PlayerVx = direction * PlayerSpeed;
            if (jumpPressed && IsGrounded)
            {
                PlayerVy = JumpVelocity;
                IsGrounded = false;
                _standingPlatform = null;
                LastEvent = KingEvent.Jump;
                LastEventX = PlayerX + PlayerWidth * 0.5f;
                LastEventY = PlayerY + PlayerHeight;
            }

            bool carriedByPlatform = _standingPlatform != null && _standingPlatform.Motion != KingPlatformMotion.Static;
            UpdatePlatforms(deltaTime);
            if (carriedByPlatform)
            {
                PlayerX += _standingPlatform.DeltaX;
                PlayerY += _standingPlatform.DeltaY;
            }

            float previousBottom = PlayerY + PlayerHeight;
            PlayerX += PlayerVx * deltaTime;
            if (PlayerX < 0f)
            {
                PlayerX = 0f;
            }
            else if (PlayerX + PlayerWidth > LevelWidth)
            {
                PlayerX = LevelWidth - PlayerWidth;
            }

            PlayerVy = Math.Min(1400f, PlayerVy + Gravity * deltaTime);
            PlayerY += PlayerVy * deltaTime;
            IsGrounded = false;
            _standingPlatform = null;
            float newBottom = PlayerY + PlayerHeight;
            for (int i = 0; i < _platforms.Count; i++)
            {
                KingPlat platform = _platforms[i];
                bool horizontal = PlayerX + PlayerWidth > platform.X && PlayerX < platform.X + platform.Width;
                if (!horizontal)
                {
                    continue;
                }

                if (PlayerVy >= 0f && previousBottom <= platform.Y + 12f && newBottom >= platform.Y && PlayerY < platform.Y)
                {
                    PlayerY = platform.Y - PlayerHeight;
                    float impactVelocity = PlayerVy;
                    PlayerVy = 0f;
                    IsGrounded = true;
                    _standingPlatform = platform;
                    if (!wasGrounded && impactVelocity > 180f && LastEvent == KingEvent.None)
                    {
                        LastEvent = KingEvent.Land;
                        LastEventX = PlayerX + PlayerWidth * 0.5f;
                        LastEventY = platform.Y;
                    }
                    if (platform.Motion == KingPlatformMotion.Static)
                    {
                        _spawnX = PlayerX;
                        _spawnY = Math.Max(80f, PlayerY - 16f);
                    }

                    newBottom = PlayerY + PlayerHeight;
                }
            }

            UpdateEnemies(deltaTime);
            CollectCoins();
            CheckEnemyCollisions();
            if (Screen != KingScreen.Playing)
            {
                return;
            }

            if (PlayerY > ViewHeight + 180f)
            {
                DamagePlayer();
                if (Screen == KingScreen.Playing)
                {
                    ResetPlayer();
                }
            }

            if (PlayerX + PlayerWidth >= GoalX && PlayerY + PlayerHeight > 360f && PlayerY < 650f)
            {
                if (Score > BestScore)
                {
                    BestScore = Score;
                }

                LastEventX = PlayerX + PlayerWidth * 0.5f;
                LastEventY = PlayerY + PlayerHeight * 0.5f;
                if (LevelIndex + 1 >= LevelCount)
                {
                    Screen = KingScreen.Victory;
                    VictoryMenu.Select(0);
                    LastEvent = KingEvent.Victory;
                }
                else
                {
                    Screen = KingScreen.LevelComplete;
                    LevelCompleteMenu.Select(0);
                    LastEvent = KingEvent.LevelComplete;
                }

                return;
            }

            float targetCamera = PlayerX - ViewWidth * 0.4f;
            if (targetCamera < 0f)
            {
                targetCamera = 0f;
            }
            else if (targetCamera > LevelWidth - ViewWidth)
            {
                targetCamera = LevelWidth - ViewWidth;
            }

            CameraX = targetCamera;
        }

        /// <summary>Sets the player state for deterministic tests.</summary>
        /// <param name="x">Left X.</param>
        /// <param name="y">Top Y.</param>
        /// <param name="vx">Horizontal velocity.</param>
        /// <param name="vy">Vertical velocity.</param>
        internal void SetPlayerForTest(float x, float y, float vx = 0f, float vy = 0f)
        {
            PlayerX = x;
            PlayerY = y;
            PlayerVx = vx;
            PlayerVy = vy;
            IsGrounded = false;
            _standingPlatform = null;
            _invulnerable = 0f;
        }

        /// <summary>Loads a specific level for deterministic tests.</summary>
        /// <param name="index">Zero-based level index.</param>
        internal void LoadLevelForTest(int index)
        {
            LoadLevel(index);
            ResetPlayer();
        }

        /// <summary>
        /// Resets the player
        /// </summary>
        private void ResetPlayer()
        {
            PlayerX = _spawnX;
            PlayerY = _spawnY;
            PlayerVx = 0f;
            PlayerVy = 0f;
            IsGrounded = false;
            _standingPlatform = null;
        }

        /// <summary>
        /// Updates the platforms using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePlatforms(float deltaTime)
        {
            for (int i = 0; i < _platforms.Count; i++)
            {
                KingPlat platform = _platforms[i];
                platform.PrevX = platform.X;
                platform.PrevY = platform.Y;
                ApplyPlatformPosition(platform, _elapsed);
                platform.DeltaX = platform.X - platform.PrevX;
                platform.DeltaY = platform.Y - platform.PrevY;
            }
        }

        /// <summary>
        /// Applies the platform position using the specified platform
        /// </summary>
        /// <param name="platform">The platform</param>
        /// <param name="elapsed">The elapsed</param>
        private static void ApplyPlatformPosition(KingPlat platform, float elapsed)
        {
            if (platform.Motion == KingPlatformMotion.Static)
            {
                platform.X = platform.BaseX;
                platform.Y = platform.BaseY;
                return;
            }

            float offset = (float) Math.Sin(elapsed * platform.MoveSpeed + platform.Phase) * platform.MoveRange;
            platform.X = platform.BaseX + (platform.Motion == KingPlatformMotion.Horizontal ? offset : 0f);
            platform.Y = platform.BaseY + (platform.Motion == KingPlatformMotion.Vertical ? offset : 0f);
        }

        /// <summary>
        /// Updates the enemies using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEnemies(float deltaTime)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                KingEnemy enemy = _enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }

                enemy.X += enemy.Vx * deltaTime;
                if (enemy.X < enemy.MinX)
                {
                    enemy.X = enemy.MinX;
                    enemy.Vx = Math.Abs(enemy.Vx);
                }
                else if (enemy.X > enemy.MaxX)
                {
                    enemy.X = enemy.MaxX;
                    enemy.Vx = -Math.Abs(enemy.Vx);
                }

                if (enemy.Kind == KingEnemyKind.Flyer)
                {
                    enemy.Y = enemy.BaseY + (float) Math.Sin(_elapsed * 3.4f + enemy.BobPhase) * 22f;
                }
            }
        }

        /// <summary>
        /// Collects the coins
        /// </summary>
        private void CollectCoins()
        {
            for (int i = 0; i < _coins.Count; i++)
            {
                KingCoin coin = _coins[i];
                if (coin.Collected)
                {
                    continue;
                }

                float dx = Math.Abs(coin.X - (PlayerX + PlayerWidth * 0.5f));
                float dy = Math.Abs(coin.Y - (PlayerY + PlayerHeight * 0.5f));
                if (dx <= 38f && dy <= 48f)
                {
                    coin.Collected = true;
                    CoinsCollected++;
                    Score += CoinPoints;
                    LastEvent = KingEvent.Coin;
                    LastEventX = coin.X;
                    LastEventY = coin.Y;
                    LastEventValue = CoinPoints;
                    if (Score > BestScore)
                    {
                        BestScore = Score;
                    }
                }
            }
        }

        /// <summary>
        /// Checks the enemy collisions
        /// </summary>
        private void CheckEnemyCollisions()
        {
            if (_invulnerable > 0f)
            {
                return;
            }

            for (int i = 0; i < _enemies.Count; i++)
            {
                KingEnemy enemy = _enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }

                bool overlap = PlayerX + PlayerWidth > enemy.X &&
                               PlayerX < enemy.X + EnemySize &&
                               PlayerY + PlayerHeight > enemy.Y &&
                               PlayerY < enemy.Y + EnemySize;
                if (!overlap)
                {
                    continue;
                }

                bool stomp = PlayerVy > 0f && PlayerY + PlayerHeight - PlayerVy * 0.03f <= enemy.Y + 22f;
                if (stomp)
                {
                    enemy.Alive = false;
                    PlayerVy = JumpVelocity * (enemy.Kind == KingEnemyKind.Spiker ? 0.45f : 0.62f);
                    Score += enemy.Points;
                    LastEvent = KingEvent.Stomp;
                    LastEventX = enemy.X + EnemySize * 0.5f;
                    LastEventY = enemy.Y + EnemySize * 0.5f;
                    LastEventValue = enemy.Points;
                    if (Score > BestScore)
                    {
                        BestScore = Score;
                    }

                    return;
                }

                DamagePlayer();
                return;
            }
        }

        /// <summary>
        /// Damages the player
        /// </summary>
        private void DamagePlayer()
        {
            Lives--;
            _invulnerable = 1.6f;
            LastEventX = PlayerX + PlayerWidth * 0.5f;
            LastEventY = PlayerY + PlayerHeight * 0.5f;
            if (Lives <= 0)
            {
                Lives = 0;
                Screen = KingScreen.GameOver;
                GameOverMenu.Select(0);
                LastEvent = KingEvent.GameOver;
            }
            else
            {
                LastEvent = KingEvent.Hurt;
            }
        }

        /// <summary>
        /// Loads the level using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        private void LoadLevel(int index)
        {
            LevelIndex = index;
            _platforms.Clear();
            _coins.Clear();
            _enemies.Clear();
            _standingPlatform = null;
            _invulnerable = 0f;
            CoinsCollected = 0;
            _elapsed = 0f;
            CameraX = 0f;
            _spawnX = 110f;
            _spawnY = 620f - PlayerHeight;

            if (index == 0)
            {
                BuildLevelOne();
            }
            else if (index == 1)
            {
                BuildLevelTwo();
            }
            else
            {
                BuildLevelThree();
            }

            for (int i = 0; i < _platforms.Count; i++)
            {
                KingPlat platform = _platforms[i];
                ApplyPlatformPosition(platform, 0f);
                platform.PrevX = platform.X;
                platform.PrevY = platform.Y;
                platform.DeltaX = 0f;
                platform.DeltaY = 0f;
            }
        }

        /// <summary>
        /// Builds the level one
        /// </summary>
        private void BuildLevelOne()
        {
            LevelName = "Green Meadows";
            Theme = KingTheme.Grasslands;
            LevelWidth = 3200f;
            GoalX = 3030f;

            AddPlatform(0f, 620f, 600f, 100f);
            AddPlatform(740f, 620f, 560f, 100f);
            AddPlatform(1440f, 620f, 520f, 100f);
            AddPlatform(2100f, 620f, 520f, 100f);
            AddPlatform(2740f, 620f, 460f, 100f);

            AddPlatform(300f, 470f, 220f, 32f);
            AddPlatform(900f, 440f, 240f, 32f);
            AddPlatform(1540f, 430f, 220f, 32f);
            AddPlatform(2220f, 420f, 240f, 32f);
            AddMovingPlatform(1240f, 540f, 160f, 28f, KingPlatformMotion.Horizontal, 55f, 1.4f, 0f);

            AddCoinLine(335f, 412f, 3, 52f);
            AddCoinLine(590f, 470f, 3, 42f);
            AddCoinLine(950f, 382f, 3, 52f);
            AddCoinLine(1240f, 475f, 3, 42f);
            AddCoinLine(1585f, 372f, 3, 52f);
            AddCoinLine(2265f, 362f, 3, 52f);
            AddCoinLine(2800f, 558f, 4, 55f);

            AddEnemy(KingEnemyKind.Walker, 900f, 572f, 840f, 1160f, 100f, 0f);
            AddEnemy(KingEnemyKind.Flyer, 1260f, 420f, 1100f, 1400f, 140f, 0.5f);
            AddEnemy(KingEnemyKind.Spiker, 960f, 392f, 908f, 1090f, 82f, 0f);
            AddEnemy(KingEnemyKind.Walker, 1620f, 572f, 1500f, 1900f, -120f, 0f);
            AddEnemy(KingEnemyKind.Walker, 2300f, 572f, 2160f, 2560f, 130f, 0f);
            AddEnemy(KingEnemyKind.Flyer, 2820f, 380f, 2700f, 2960f, -150f, 1.8f);
        }

        /// <summary>
        /// Builds the level two
        /// </summary>
        private void BuildLevelTwo()
        {
            LevelName = "Sunset Ruins";
            Theme = KingTheme.SunsetRuins;
            LevelWidth = 3800f;
            GoalX = 3620f;

            AddPlatform(0f, 620f, 500f, 100f);
            AddPlatform(680f, 620f, 500f, 100f);
            AddPlatform(1360f, 620f, 440f, 100f);
            AddPlatform(1980f, 620f, 440f, 100f);
            AddPlatform(2600f, 620f, 460f, 100f);
            AddPlatform(3260f, 620f, 540f, 100f);

            AddPlatform(260f, 470f, 220f, 28f);
            AddPlatform(820f, 450f, 220f, 28f);
            AddPlatform(1480f, 425f, 220f, 28f);
            AddPlatform(2100f, 420f, 240f, 28f);
            AddPlatform(2700f, 430f, 220f, 28f);
            AddPlatform(3340f, 410f, 240f, 28f);
            AddMovingPlatform(1810f, 540f, 150f, 26f, KingPlatformMotion.Horizontal, 50f, 1.2f, 0.3f);
            AddMovingPlatform(3110f, 515f, 150f, 26f, KingPlatformMotion.Vertical, 80f, 1.4f, 0f);

            AddCoinLine(300f, 412f, 3, 52f);
            AddCoinLine(860f, 392f, 3, 52f);
            AddCoinLine(1400f, 548f, 3, 54f);
            AddCoinLine(1525f, 367f, 3, 52f);
            AddCoinLine(1790f, 470f, 3, 42f);
            AddCoinLine(2140f, 362f, 4, 52f);
            AddCoinLine(2740f, 372f, 3, 52f);
            AddCoinLine(3090f, 420f, 3, 42f);
            AddCoinLine(3380f, 352f, 4, 52f);
            AddCoinLine(3600f, 558f, 3, 54f);

            AddEnemy(KingEnemyKind.Walker, 820f, 572f, 760f, 1120f, 110f, 0f);
            AddEnemy(KingEnemyKind.Flyer, 1320f, 410f, 1220f, 1500f, 155f, 0.7f);
            AddEnemy(KingEnemyKind.Spiker, 1450f, 572f, 1390f, 1750f, 95f, 0f);
            AddEnemy(KingEnemyKind.Walker, 2050f, 572f, 2000f, 2360f, 130f, 0f);
            AddEnemy(KingEnemyKind.Flyer, 2120f, 350f, 2000f, 2400f, -160f, 2.0f);
            AddEnemy(KingEnemyKind.Spiker, 2650f, 572f, 2640f, 3000f, 100f, 0f);
            AddEnemy(KingEnemyKind.Flyer, 3000f, 360f, 2850f, 3150f, 170f, 1.1f);
            AddEnemy(KingEnemyKind.Walker, 3400f, 572f, 3300f, 3650f, 140f, 0f);
            AddEnemy(KingEnemyKind.Spiker, 3420f, 362f, 3350f, 3510f, 72f, 0f);
        }

        /// <summary>
        /// Builds the level three
        /// </summary>
        private void BuildLevelThree()
        {
            LevelName = "Castle Rooftops";
            Theme = KingTheme.NightCastle;
            LevelWidth = 4400f;
            GoalX = 4220f;

            AddPlatform(0f, 620f, 460f, 100f);
            AddPlatform(660f, 620f, 420f, 100f);
            AddPlatform(1280f, 620f, 420f, 100f);
            AddPlatform(1900f, 620f, 400f, 100f);
            AddPlatform(2500f, 620f, 440f, 100f);
            AddPlatform(3140f, 620f, 400f, 100f);
            AddPlatform(3740f, 620f, 660f, 100f);

            AddPlatform(240f, 470f, 200f, 28f);
            AddPlatform(780f, 450f, 220f, 28f);
            AddPlatform(1360f, 430f, 220f, 28f);
            AddPlatform(1980f, 420f, 220f, 28f);
            AddPlatform(2600f, 430f, 220f, 28f);
            AddPlatform(3360f, 400f, 220f, 28f);
            AddPlatform(3910f, 420f, 220f, 28f);
            AddMovingPlatform(460f, 550f, 150f, 26f, KingPlatformMotion.Horizontal, 55f, 1.5f, 0f);
            AddMovingPlatform(1740f, 520f, 150f, 26f, KingPlatformMotion.Vertical, 85f, 1.5f, 0.5f);
            AddMovingPlatform(2380f, 520f, 160f, 26f, KingPlatformMotion.Vertical, 90f, 1.6f, 1.2f);
            AddMovingPlatform(3580f, 540f, 160f, 26f, KingPlatformMotion.Horizontal, 60f, 1.7f, 0.2f);

            AddCoinLine(280f, 412f, 3, 50f);
            AddCoinLine(560f, 490f, 3, 44f);
            AddCoinLine(820f, 392f, 3, 52f);
            AddCoinLine(1400f, 372f, 3, 52f);
            AddCoinLine(1680f, 470f, 3, 42f);
            AddCoinLine(2020f, 362f, 4, 52f);
            AddCoinLine(2340f, 465f, 3, 42f);
            AddCoinLine(2640f, 372f, 3, 52f);
            AddCoinLine(3040f, 548f, 4, 54f);
            AddCoinLine(3400f, 342f, 4, 52f);
            AddCoinLine(3560f, 485f, 3, 42f);
            AddCoinLine(3950f, 362f, 5, 50f);
            AddCoinLine(4120f, 558f, 3, 54f);

            AddEnemy(KingEnemyKind.Walker, 760f, 572f, 700f, 1040f, 120f, 0f);
            AddEnemy(KingEnemyKind.Flyer, 900f, 350f, 760f, 1120f, 165f, 0.4f);
            AddEnemy(KingEnemyKind.Spiker, 1380f, 572f, 1320f, 1660f, 110f, 0f);
            AddEnemy(KingEnemyKind.Flyer, 1700f, 340f, 1560f, 1880f, -175f, 1.3f);
            AddEnemy(KingEnemyKind.Walker, 1960f, 572f, 1920f, 2260f, 135f, 0f);
            AddEnemy(KingEnemyKind.Spiker, 2040f, 372f, 1988f, 2150f, 88f, 0f);
            AddEnemy(KingEnemyKind.Flyer, 2420f, 345f, 2280f, 2600f, 180f, 2.2f);
            AddEnemy(KingEnemyKind.Walker, 2580f, 572f, 2520f, 2900f, 145f, 0f);
            AddEnemy(KingEnemyKind.Spiker, 2680f, 382f, 2610f, 2770f, 92f, 0f);
            AddEnemy(KingEnemyKind.Flyer, 3200f, 355f, 3080f, 3400f, -185f, 0.9f);
            AddEnemy(KingEnemyKind.Flyer, 3860f, 370f, 3700f, 4050f, 175f, 1.7f);
            AddEnemy(KingEnemyKind.Walker, 3950f, 572f, 3780f, 4160f, 150f, 0f);
            AddEnemy(KingEnemyKind.Spiker, 4000f, 372f, 3918f, 4080f, 96f, 0f);
        }

        /// <summary>
        /// Adds the platform using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        private void AddPlatform(float x, float y, float width, float height)
        {
            _platforms.Add(new KingPlat
            {
                X = x,
                Y = y,
                BaseX = x,
                BaseY = y,
                Width = width,
                Height = height,
                Motion = KingPlatformMotion.Static
            });
        }

        /// <summary>
        /// Adds the moving platform using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="motion">The motion</param>
        /// <param name="range">The range</param>
        /// <param name="speed">The speed</param>
        /// <param name="phase">The phase</param>
        private void AddMovingPlatform(float x, float y, float width, float height,
            KingPlatformMotion motion, float range, float speed, float phase)
        {
            _platforms.Add(new KingPlat
            {
                X = x,
                Y = y,
                BaseX = x,
                BaseY = y,
                Width = width,
                Height = height,
                Motion = motion,
                MoveRange = range,
                MoveSpeed = speed,
                Phase = phase
            });
        }

        /// <summary>
        /// Adds the coin using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void AddCoin(float x, float y)
        {
            _coins.Add(new KingCoin { X = x, Y = y });
        }

        /// <summary>
        /// Adds the coin line using the specified start x
        /// </summary>
        /// <param name="startX">The start</param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="spacing">The spacing</param>
        private void AddCoinLine(float startX, float y, int count, float spacing)
        {
            for (int i = 0; i < count; i++)
            {
                AddCoin(startX + i * spacing, y);
            }
        }

        /// <summary>
        /// Adds the enemy using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="minX">The min</param>
        /// <param name="maxX">The max</param>
        /// <param name="vx">The vx</param>
        /// <param name="phase">The phase</param>
        private void AddEnemy(KingEnemyKind kind, float x, float y, float minX, float maxX, float vx, float phase)
        {
            int points = kind == KingEnemyKind.Walker ? 25 : kind == KingEnemyKind.Flyer ? 35 : 50;
            _enemies.Add(new KingEnemy
            {
                Kind = kind,
                X = x,
                Y = y,
                BaseY = y,
                MinX = minX,
                MaxX = maxX,
                Vx = vx,
                BobPhase = phase,
                Points = points,
                Alive = true
            });
        }
    }
}
