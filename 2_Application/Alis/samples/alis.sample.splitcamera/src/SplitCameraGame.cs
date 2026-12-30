// --------------------------------------------------------------------------
//  File:SplitCameraGame.cs
//  Alis: Split Camera - shared arena simulation, combat, waves and enemies
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.SplitCamera
{
    /// <summary>
    ///     Deterministic local split-screen shared arena: two players move, dash, slash and
    ///     shoot through a common garden, fight the same animated enemy waves including the
    ///     Garden Warden boss, collect stars and hearts, revive each other and share one
    ///     persistent world while each camera follows its own player.
    /// </summary>
    public sealed class SplitCameraGame
    {
        /// <summary>Logical viewport width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical viewport height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Width of one split view.</summary>
        public const float ViewWidth = 640f;

        /// <summary>World width in pixels.</summary>
        public const float WorldWidth = 1600f;

        /// <summary>World height in pixels.</summary>
        public const float WorldHeight = 1100f;

        /// <summary>Player collision radius.</summary>
        public const float PlayerRadius = 18f;

        /// <summary>Base player movement speed.</summary>
        public const float MoveSpeed = 270f;

        /// <summary>Dash speed multiplier.</summary>
        public const float DashMultiplier = 2.45f;

        /// <summary>Dash duration in seconds.</summary>
        public const float DashDuration = 0.18f;

        /// <summary>Dash cooldown in seconds.</summary>
        public const float DashCooldown = 1.1f;

        /// <summary>Sword animation duration in seconds.</summary>
        public const float AttackDuration = 0.22f;

        /// <summary>Sword cooldown in seconds.</summary>
        public const float AttackCooldown = 0.34f;

        /// <summary>Window to chain the three-hit sword combo.</summary>
        public const float ComboWindow = 0.55f;

        /// <summary>Player bolt speed in pixels per second.</summary>
        public const float ShootSpeed = 560f;

        /// <summary>Player bolt cooldown in seconds.</summary>
        public const float ShootCooldown = 0.42f;

        /// <summary>Maximum player hearts.</summary>
        public const int PlayerMaxHealth = 5;

        /// <summary>Shared survival wave count.</summary>
        public const int TotalWaves = 5;

        /// <summary>Cosmetic star target shown in the HUD.</summary>
        public const int TargetScore = 12;

        /// <summary>
        /// The split star
        /// </summary>
        private readonly List<SplitStar> _stars = new List<SplitStar>();
        /// <summary>
        /// The split heart
        /// </summary>
        private readonly List<SplitHeart> _hearts = new List<SplitHeart>();
        /// <summary>
        /// The split enemy
        /// </summary>
        private readonly List<SplitEnemy> _enemies = new List<SplitEnemy>();
        /// <summary>
        /// The split projectile
        /// </summary>
        private readonly List<SplitProjectile> _projectiles = new List<SplitProjectile>();
        /// <summary>
        /// The split particle
        /// </summary>
        private readonly List<SplitParticle> _particles = new List<SplitParticle>();
        /// <summary>
        /// The split floating text
        /// </summary>
        private readonly List<SplitFloatingText> _floatingTexts = new List<SplitFloatingText>();
        /// <summary>
        /// The split prop
        /// </summary>
        private readonly List<SplitProp> _props = new List<SplitProp>();
        /// <summary>
        /// The split event
        /// </summary>
        private readonly List<SplitEvent> _events = new List<SplitEvent>();
        /// <summary>
        /// The random state
        /// </summary>
        private uint _randomState = 0x5F117C26u;
        /// <summary>
        /// The next enemy id
        /// </summary>
        private int _nextEnemyId = 1;
        /// <summary>
        /// The wave
        /// </summary>
        private int _wave = 1;
        /// <summary>
        /// The wave active
        /// </summary>
        private bool _waveActive;
        /// <summary>
        /// The wave clear timer
        /// </summary>
        private float _waveClearTimer;
        /// <summary>
        /// The banner timer
        /// </summary>
        private float _bannerTimer;
        /// <summary>
        /// The empty
        /// </summary>
        private string _bannerText = string.Empty;
        /// <summary>
        /// The shake magnitude
        /// </summary>
        private float _shakeMagnitude;
        /// <summary>
        /// The shake time
        /// </summary>
        private float _shakeTime;
        /// <summary>
        /// The shake duration
        /// </summary>
        private float _shakeDuration;
        /// <summary>
        /// The boss defeated
        /// </summary>
        private bool _bossDefeated;
        /// <summary>
        /// The waves frozen
        /// </summary>
        private bool _wavesFrozen;

        /// <summary>Initializes the menu and shared arena baseline.</summary>
        public SplitCameraGame()
        {
            MainMenu = new UiMenu(new[] { "Start Adventure", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Rematch", "Main Menu" });
            Screen = SplitCameraScreen.Menu;
            PlayerOne = new SplitPlayer { Index = 0, Label = "P1", X = 680f, Y = 580f, Health = PlayerMaxHealth };
            PlayerTwo = new SplitPlayer { Index = 1, Label = "P2", X = 920f, Y = 580f, Health = PlayerMaxHealth };
            BuildProps();
            SpawnDummyMenuPickups();
            UpdateCameras();
        }

        /// <summary>Gets the current screen.</summary>
        public SplitCameraScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets player one state.</summary>
        public SplitPlayer PlayerOne { get; }

        /// <summary>Gets player two state.</summary>
        public SplitPlayer PlayerTwo { get; }

        /// <summary>Gets active stars in the shared world.</summary>
        public IReadOnlyList<SplitStar> Stars => _stars;

        /// <summary>Gets active healing hearts.</summary>
        public IReadOnlyList<SplitHeart> Hearts => _hearts;

        /// <summary>Gets shared enemies visible in both views.</summary>
        public IReadOnlyList<SplitEnemy> Enemies => _enemies;

        /// <summary>Gets active projectiles.</summary>
        public IReadOnlyList<SplitProjectile> Projectiles => _projectiles;

        /// <summary>Gets world props (trees, wells, carts, flowers).</summary>
        public IReadOnlyList<SplitProp> Props => _props;

        /// <summary>Gets visual particles.</summary>
        public IReadOnlyList<SplitParticle> Particles => _particles;

        /// <summary>Gets floating texts.</summary>
        public IReadOnlyList<SplitFloatingText> FloatingTexts => _floatingTexts;

        /// <summary>Gets the current wave (one-based).</summary>
        public int Wave => _wave;

        /// <summary>Gets remaining alive shared enemies.</summary>
        public int EnemiesRemaining
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _enemies.Count; i++)
                {
                    if (_enemies[i].IsAlive)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Gets the active boss, or null.</summary>
        public SplitEnemy Boss
        {
            get
            {
                for (int i = 0; i < _enemies.Count; i++)
                {
                    if (_enemies[i].IsBoss && _enemies[i].IsAlive)
                    {
                        return _enemies[i];
                    }
                }

                return null;
            }
        }

        /// <summary>Gets whether all waves have been cleared.</summary>
        public bool IsVictory { get; private set; }

        /// <summary>Gets the end-screen title/message.</summary>
        public string WinnerText { get; private set; } = string.Empty;

        /// <summary>Gets elapsed run seconds.</summary>
        public float Elapsed { get; private set; }

        /// <summary>Gets the current banner text.</summary>
        public string BannerText => _bannerText;

        /// <summary>Gets remaining banner seconds.</summary>
        public float BannerTimer => _bannerTimer;

        /// <summary>Gets remaining inter-wave delay seconds.</summary>
        public float WaveClearTimer => _waveClearTimer;

        /// <summary>Gets camera shake intensity.</summary>
        public float ShakeMagnitude => _shakeMagnitude;

        /// <summary>Gets current camera shake X offset.</summary>
        public float ShakeX { get; private set; }

        /// <summary>Gets current camera shake Y offset.</summary>
        public float ShakeY { get; private set; }

        /// <summary>Gets whether the final wave has started.</summary>
        public bool IsBossWave => _wave >= TotalWaves;

        /// <summary>Gets whether the boss was defeated.</summary>
        public bool BossDefeated => _bossDefeated;

        /// <summary>Starts a fresh shared arena run.</summary>
        public void StartGame()
        {
            _randomState = 0x5F117C26u;
            ResetPlayer(PlayerOne, 680f, 580f);
            ResetPlayer(PlayerTwo, 920f, 580f);
            _stars.Clear();
            _hearts.Clear();
            _enemies.Clear();
            _projectiles.Clear();
            _particles.Clear();
            _floatingTexts.Clear();
            _events.Clear();
            _nextEnemyId = 1;
            _wave = 1;
            _waveActive = false;
            _waveClearTimer = 0f;
            _bannerTimer = 0f;
            _bannerText = string.Empty;
            _shakeMagnitude = 0f;
            _shakeTime = 0f;
            _shakeDuration = 0f;
            ShakeX = 0f;
            ShakeY = 0f;
            _bossDefeated = false;
            _wavesFrozen = false;
            IsVictory = false;
            WinnerText = string.Empty;
            Elapsed = 0f;
            for (int i = 0; i < 4; i++)
            {
                SpawnStar();
            }

            Screen = SplitCameraScreen.Playing;
            UpdateCameras();
            StartWave(1);
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = SplitCameraScreen.Menu;
            MainMenu.Select(0);
            _events.Clear();
        }

        /// <summary>Pauses the active run.</summary>
        public void Pause()
        {
            if (Screen == SplitCameraScreen.Playing)
            {
                Screen = SplitCameraScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused run.</summary>
        public void Resume()
        {
            if (Screen == SplitCameraScreen.Paused)
            {
                Screen = SplitCameraScreen.Playing;
            }
        }

        /// <summary>Drains queued feedback events.</summary>
        /// <returns>Snapshotted events.</returns>
        public List<SplitEvent> DrainEvents()
        {
            List<SplitEvent> copy = new List<SplitEvent>(_events);
            _events.Clear();
            return copy;
        }

        /// <summary>Starts a dash for the specified player when off cooldown.</summary>
        /// <param name="playerIndex">Zero for player one, one for player two.</param>
        /// <returns>True when the dash started.</returns>
        public bool TryDash(int playerIndex)
        {
            if (Screen != SplitCameraScreen.Playing)
            {
                return false;
            }

            SplitPlayer player = playerIndex == 0 ? PlayerOne : PlayerTwo;
            if (!player.IsAlive || player.DashCooldown > 0f)
            {
                return false;
            }

            float dx = player.Vx;
            float dy = player.Vy;
            float length = (float) Math.Sqrt(dx * dx + dy * dy);
            if (length < 1f)
            {
                (dx, dy) = DirectionVector(player.Facing);
            }
            else
            {
                dx /= length;
                dy /= length;
            }

            player.DashDirX = dx;
            player.DashDirY = dy;
            player.DashTime = DashDuration;
            player.DashCooldown = DashCooldown;
            player.Invulnerable = Math.Max(player.Invulnerable, DashDuration + 0.06f);
            SpawnBurst(player.X, player.Y, new Color(150, 226, 255, 220), 8, 90f, 0.28f);
            QueueEvent(SplitEvent.Dash);
            return true;
        }

        /// <summary>Starts a sword swing for the specified player.</summary>
        /// <param name="playerIndex">Zero for player one, one for player two.</param>
        /// <returns>True when the swing started.</returns>
        public bool TryAttack(int playerIndex)
        {
            if (Screen != SplitCameraScreen.Playing)
            {
                return false;
            }

            SplitPlayer player = playerIndex == 0 ? PlayerOne : PlayerTwo;
            if (!player.IsAlive || player.AttackCooldown > 0f)
            {
                return false;
            }

            player.AttackCooldown = AttackCooldown;
            player.AttackTimer = AttackDuration;
            player.AttackCombo = player.ComboTimer > 0f ? (player.AttackCombo % 3) + 1 : 1;
            player.ComboTimer = ComboWindow;
            bool heavy = player.AttackCombo >= 3;
            player.AttackArc = heavy ? 155f : 115f;
            player.AttackRange = heavy ? 90f : 78f;
            player.AttackAngle = DirectionAngle(player.Facing);
            ResolveMeleeAttack(player, heavy);
            SpawnSlashParticles(player, heavy);
            if (heavy)
            {
                Shake(4f, 0.14f);
            }

            QueueEvent(SplitEvent.Attack);
            return true;
        }

        /// <summary>Fires an arcane bolt for the specified player.</summary>
        /// <param name="playerIndex">Zero for player one, one for player two.</param>
        /// <returns>True when a bolt was fired.</returns>
        public bool TryShoot(int playerIndex)
        {
            if (Screen != SplitCameraScreen.Playing)
            {
                return false;
            }

            SplitPlayer player = playerIndex == 0 ? PlayerOne : PlayerTwo;
            if (!player.IsAlive || player.ShootCooldown > 0f)
            {
                return false;
            }

            (float dx, float dy) = DirectionVector(player.Facing);
            player.ShootCooldown = ShootCooldown;
            _projectiles.Add(new SplitProjectile
            {
                X = player.X + dx * 20f,
                Y = player.Y + dy * 20f,
                Vx = dx * ShootSpeed,
                Vy = dy * ShootSpeed,
                Radius = 6f,
                Damage = 1,
                Hostile = false,
                Life = 1.5f,
                OwnerIndex = player.Index
            });
            SpawnBurst(player.X + dx * 22f, player.Y + dy * 22f, new Color(180, 236, 255, 220), 4, 40f, 0.2f);
            QueueEvent(SplitEvent.Shoot);
            return true;
        }

        /// <summary>Advances the shared arena simulation by one frame.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="p1X">Player one horizontal input.</param>
        /// <param name="p1Y">Player one vertical input.</param>
        /// <param name="p2X">Player two horizontal input.</param>
        /// <param name="p2Y">Player two vertical input.</param>
        public void Update(float deltaTime, float p1X, float p1Y, float p2X, float p2Y)
        {
            if (Screen != SplitCameraScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            Elapsed += deltaTime;
            UpdateBannerAndShake(deltaTime);
            UpdatePlayer(PlayerOne, p1X, p1Y, deltaTime);
            UpdatePlayer(PlayerTwo, p2X, p2Y, deltaTime);
            UpdateEnemies(deltaTime);
            ResolveEnemyPlayerContact();
            PruneDeadEnemies();
            UpdateProjectiles(deltaTime);
            UpdatePickups(deltaTime);
            UpdateEffects(deltaTime);
            if (Screen == SplitCameraScreen.Playing)
            {
                UpdateWaveFlow(deltaTime);
            }

            UpdateCameras();
        }

        /// <summary>Sets player positions for deterministic tests.</summary>
        /// <param name="x1">Player one X.</param>
        /// <param name="y1">Player one Y.</param>
        /// <param name="x2">Player two X.</param>
        /// <param name="y2">Player two Y.</param>
        internal void SetPlayerPositions(float x1, float y1, float x2, float y2)
        {
            PlayerOne.X = x1;
            PlayerOne.Y = y1;
            PlayerTwo.X = x2;
            PlayerTwo.Y = y2;
            UpdateCameras();
        }

        /// <summary>Removes all stars for deterministic tests.</summary>
        internal void ClearStarsForTest()
        {
            _stars.Clear();
        }

        /// <summary>Adds a star for deterministic tests.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        internal void AddStar(float x, float y)
        {
            _stars.Add(new SplitStar { X = x, Y = y });
        }

        /// <summary>Adds a heart for deterministic tests.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        internal void AddHeart(float x, float y)
        {
            _hearts.Add(new SplitHeart { X = x, Y = y });
        }

        /// <summary>Clears all enemies for deterministic tests.</summary>
        internal void ClearEnemiesForTest()
        {
            _enemies.Clear();
        }

        /// <summary>Stops automatic wave progression for deterministic tests.</summary>
        internal void FreezeWavesForTest()
        {
            _wavesFrozen = true;
            _waveActive = false;
            _waveClearTimer = 0f;
            _enemies.Clear();
        }

        /// <summary>Adds a specific enemy for deterministic tests.</summary>
        /// <param name="kind">Enemy archetype.</param>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="health">Optional override max health.</param>
        /// <returns>The spawned enemy.</returns>
        internal SplitEnemy AddEnemyForTest(SplitEnemyKind kind, float x, float y, int? health = null)
        {
            SplitEnemy enemy = SpawnEnemy(kind, x, y);
            enemy.State = SplitEnemyState.Chasing;
            enemy.SpawnTimer = 0f;
            enemy.AttackCooldown = 0.2f;
            if (health.HasValue)
            {
                enemy.MaxHealth = Math.Max(1, health.Value);
                enemy.Health = enemy.MaxHealth;
            }

            return enemy;
        }

        /// <summary>Starts a specific wave for deterministic tests.</summary>
        /// <param name="wave">One-based wave number.</param>
        internal void StartWaveForTest(int wave)
        {
            _enemies.Clear();
            _wave = Math.Max(1, Math.Min(TotalWaves, wave));
            StartWave(_wave);
        }

        /// <summary>Damages a player ignoring invulnerability for deterministic tests.</summary>
        /// <param name="playerIndex">Player index.</param>
        /// <param name="amount">Damage amount.</param>
        internal void DamagePlayerForTest(int playerIndex, int amount)
        {
            SplitPlayer player = playerIndex == 0 ? PlayerOne : PlayerTwo;
            player.Invulnerable = 0f;
            DamagePlayer(player, amount, player.X + 20f, player.Y);
        }

        /// <summary>Sets a player's health for deterministic tests.</summary>
        /// <param name="playerIndex">Player index.</param>
        /// <param name="health">Health value.</param>
        internal void SetPlayerHealthForTest(int playerIndex, int health)
        {
            SplitPlayer player = playerIndex == 0 ? PlayerOne : PlayerTwo;
            player.Health = Math.Max(0, Math.Min(PlayerMaxHealth, health));
            if (player.Health > 0)
            {
                player.IsDowned = false;
            }
        }

        /// <summary>Clears projectiles for deterministic tests.</summary>
        internal void ClearProjectilesForTest()
        {
            _projectiles.Clear();
        }

        /// <summary>Applies direct damage to an enemy for deterministic tests.</summary>
        /// <param name="enemy">Target enemy.</param>
        /// <param name="damage">Damage amount.</param>
        /// <param name="playerIndex">Attribution player index.</param>
        /// <returns>True when damage was applied.</returns>
        internal bool DamageEnemyForTest(SplitEnemy enemy, int damage, int playerIndex = 0)
        {
            return DamageEnemy(enemy, damage, 0f, playerIndex, false);
        }

        /// <summary>
        /// Resets the player using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void ResetPlayer(SplitPlayer player, float x, float y)
        {
            player.X = x;
            player.Y = y;
            player.Vx = 0f;
            player.Vy = 0f;
            player.KnockbackX = 0f;
            player.KnockbackY = 0f;
            player.Health = PlayerMaxHealth;
            player.Score = 0;
            player.Kills = 0;
            player.AttackCombo = 0;
            player.ComboTimer = 0f;
            player.AttackTimer = 0f;
            player.AttackCooldown = 0f;
            player.AttackAngle = 0f;
            player.AttackArc = 115f;
            player.AttackRange = 78f;
            player.DashCooldown = 0f;
            player.DashTime = 0f;
            player.DashDirX = 1f;
            player.DashDirY = 0f;
            player.ShootCooldown = 0f;
            player.Invulnerable = 0f;
            player.HitFlash = 0f;
            player.AnimationTime = 0f;
            player.Moving = false;
            player.Facing = SplitDirection.Down;
            player.IsDowned = false;
            player.RespawnTimer = 0f;
        }

        /// <summary>
        /// Builds the props
        /// </summary>
        private void BuildProps()
        {
            _props.Clear();
            AddProp(SplitPropKind.Tree, 140f, 170f, 24f, 92f, "tree-001.bmp", -8f);
            AddProp(SplitPropKind.Tree, 360f, 860f, 24f, 92f, "tree-001.bmp", -8f);
            AddProp(SplitPropKind.Tree, 1250f, 160f, 24f, 92f, "tree-001.bmp", -8f);
            AddProp(SplitPropKind.Tree, 1450f, 830f, 24f, 92f, "tree-001.bmp", -8f);
            AddProp(SplitPropKind.Tree, 530f, 190f, 22f, 84f, "tree-001.bmp", -8f);
            AddProp(SplitPropKind.Tree, 1090f, 900f, 22f, 84f, "tree-001.bmp", -8f);
            AddProp(SplitPropKind.Tree, 1520f, 520f, 22f, 84f, "tree-001.bmp", -8f);
            AddProp(SplitPropKind.Tree, 85f, 600f, 22f, 84f, "tree-001.bmp", -8f);
            AddProp(SplitPropKind.Well, 420f, 720f, 18f, 48f, "well-001.bmp", -4f);
            AddProp(SplitPropKind.Well, 1180f, 720f, 18f, 48f, "well-001.bmp", -4f);
            AddProp(SplitPropKind.Well, 300f, 340f, 18f, 48f, "well-001.bmp", -4f);
            AddProp(SplitPropKind.Well, 1290f, 350f, 18f, 48f, "well-001.bmp", -4f);
            AddProp(SplitPropKind.Train, 165f, 470f, 24f, 64f, "train-001.bmp", -2f);
            AddProp(SplitPropKind.Train, 1435f, 440f, 24f, 64f, "train-001.bmp", -2f);
            AddProp(SplitPropKind.Flower, 235f, 300f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 520f, 430f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 700f, 180f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 900f, 200f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 1120f, 380f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 1380f, 260f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 520f, 920f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 760f, 960f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 1060f, 980f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 1310f, 930f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 230f, 520f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 360f, 520f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 1180f, 520f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 610f, 300f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 1000f, 300f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 760f, 760f, 0f, 26f, "flower-005.bmp", 0f);
            AddProp(SplitPropKind.Flower, 900f, 780f, 0f, 26f, "flower-005.bmp", 0f);
        }

        /// <summary>
        /// Adds the prop using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="radius">The radius</param>
        /// <param name="drawSize">The draw size</param>
        /// <param name="sprite">The sprite</param>
        /// <param name="offsetY">The offset</param>
        private void AddProp(SplitPropKind kind, float x, float y, float radius, float drawSize,
            string sprite, float offsetY)
        {
            _props.Add(new SplitProp
            {
                Kind = kind,
                X = x,
                Y = y,
                Radius = radius,
                DrawSize = drawSize,
                SpriteResource = sprite,
                DrawOffsetY = offsetY
            });
        }

        /// <summary>
        /// Spawns the dummy menu pickups
        /// </summary>
        private void SpawnDummyMenuPickups()
        {
            _stars.Clear();
            _stars.Add(new SplitStar { X = 520f, Y = 430f, Phase = 0.4f });
            _stars.Add(new SplitStar { X = 820f, Y = 330f, Phase = 1.7f });
            _stars.Add(new SplitStar { X = 1080f, Y = 470f, Phase = 2.8f });
        }

        /// <summary>
        /// Starts the wave using the specified wave
        /// </summary>
        /// <param name="wave">The wave</param>
        private void StartWave(int wave)
        {
            _wavesFrozen = false;
            _wave = wave;
            _waveActive = true;
            _waveClearTimer = 0f;
            if (wave >= TotalWaves)
            {
                _bannerText = "FINAL WAVE - THE GARDEN WARDEN";
                _bannerTimer = 2.6f;
                QueueEvent(SplitEvent.WaveStart);
                SplitEnemy boss = SpawnEnemy(SplitEnemyKind.Brute, 800f, 480f);
                boss.StateTimer = 0f;
                QueueEvent(SplitEvent.BossSpawn);
                return;
            }

            _bannerText = "WAVE " + wave + " - SHARED GARDEN";
            _bannerTimer = 2.2f;
            QueueEvent(SplitEvent.WaveStart);
            if (wave == 1)
            {
                SpawnWaveEnemy(SplitEnemyKind.Slime);
                SpawnWaveEnemy(SplitEnemyKind.Slime);
                SpawnWaveEnemy(SplitEnemyKind.Slime);
            }
            else if (wave == 2)
            {
                SpawnWaveEnemy(SplitEnemyKind.Slime);
                SpawnWaveEnemy(SplitEnemyKind.Slime);
                SpawnWaveEnemy(SplitEnemyKind.Bat);
                SpawnWaveEnemy(SplitEnemyKind.Bat);
            }
            else if (wave == 3)
            {
                SpawnWaveEnemy(SplitEnemyKind.Bat);
                SpawnWaveEnemy(SplitEnemyKind.Bat);
                SpawnWaveEnemy(SplitEnemyKind.Eye);
                SpawnWaveEnemy(SplitEnemyKind.Eye);
                SpawnWaveEnemy(SplitEnemyKind.Slime);
            }
            else
            {
                SpawnWaveEnemy(SplitEnemyKind.Slime);
                SpawnWaveEnemy(SplitEnemyKind.Slime);
                SpawnWaveEnemy(SplitEnemyKind.Bat);
                SpawnWaveEnemy(SplitEnemyKind.Eye);
                SpawnWaveEnemy(SplitEnemyKind.Eye);
                SpawnWaveEnemy(SplitEnemyKind.Bat);
            }
        }

        /// <summary>
        /// Spawns the wave enemy using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        private void SpawnWaveEnemy(SplitEnemyKind kind)
        {
            FindSpawnPoint(out float x, out float y);
            SpawnEnemy(kind, x, y);
        }

        /// <summary>
        /// Spawns the enemy using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The enemy</returns>
        private SplitEnemy SpawnEnemy(SplitEnemyKind kind, float x, float y)
        {
            SplitEnemy enemy = new SplitEnemy
            {
                Id = _nextEnemyId++,
                Kind = kind,
                X = x,
                Y = y,
                State = SplitEnemyState.Spawning,
                SpawnTimer = kind == SplitEnemyKind.Brute ? 0.9f : 0.42f,
                AnimationTime = NextFloat() * 4f
            };
            switch (kind)
            {
                case SplitEnemyKind.Bat:
                    enemy.MaxHealth = 2;
                    enemy.Speed = 158f;
                    enemy.Radius = 12f;
                    enemy.ContactDamage = 1;
                    enemy.ScoreValue = 1;
                    break;
                case SplitEnemyKind.Eye:
                    enemy.MaxHealth = 3;
                    enemy.Speed = 66f;
                    enemy.Radius = 15f;
                    enemy.ContactDamage = 1;
                    enemy.ScoreValue = 1;
                    break;
                case SplitEnemyKind.Brute:
                    enemy.MaxHealth = 48;
                    enemy.Speed = 50f;
                    enemy.Radius = 32f;
                    enemy.ContactDamage = 1;
                    enemy.IsBoss = true;
                    enemy.BossPhase = 1;
                    enemy.ScoreValue = 10;
                    break;
                default:
                    enemy.MaxHealth = 3;
                    enemy.Speed = 74f;
                    enemy.Radius = 16f;
                    enemy.ContactDamage = 1;
                    enemy.ScoreValue = 1;
                    break;
            }

            enemy.Health = enemy.MaxHealth;
            _enemies.Add(enemy);
            SpawnBurst(x, y, GetEnemyColor(kind), kind == SplitEnemyKind.Brute ? 26 : 12,
                kind == SplitEnemyKind.Brute ? 160f : 90f, 0.55f);
            return enemy;
        }

        /// <summary>
        /// Finds the spawn point using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void FindSpawnPoint(out float x, out float y)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                float tx = 90f + NextFloat() * (WorldWidth - 180f);
                float ty = 90f + NextFloat() * (WorldHeight - 180f);
                if (!IsSpawnPointFree(tx, ty, 180f) || OverlapsBlockingProp(tx, ty, 32f))
                {
                    continue;
                }

                x = tx;
                y = ty;
                return;
            }

            x = 460f;
            y = 380f;
        }

        /// <summary>
        /// Ises the spawn point free using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="minPlayerDistance">The min player distance</param>
        /// <returns>The bool</returns>
        private bool IsSpawnPointFree(float x, float y, float minPlayerDistance)
        {
            float limit = minPlayerDistance * minPlayerDistance;
            float dx = x - PlayerOne.X;
            float dy = y - PlayerOne.Y;
            if (dx * dx + dy * dy < limit)
            {
                return false;
            }

            dx = x - PlayerTwo.X;
            dy = y - PlayerTwo.Y;
            return dx * dx + dy * dy >= limit;
        }

        /// <summary>
        /// Overlapses the blocking prop using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="radius">The radius</param>
        /// <returns>The bool</returns>
        private bool OverlapsBlockingProp(float x, float y, float radius)
        {
            for (int i = 0; i < _props.Count; i++)
            {
                SplitProp prop = _props[i];
                if (!prop.Blocking)
                {
                    continue;
                }

                float dx = x - prop.X;
                float dy = y - prop.Y;
                float min = radius + prop.Radius;
                if (dx * dx + dy * dy < min * min)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Updates the player using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="inputX">The input</param>
        /// <param name="inputY">The input</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePlayer(SplitPlayer player, float inputX, float inputY, float deltaTime)
        {
            player.AnimationTime += deltaTime;
            player.AttackCooldown = Math.Max(0f, player.AttackCooldown - deltaTime);
            player.AttackTimer = Math.Max(0f, player.AttackTimer - deltaTime);
            player.DashCooldown = Math.Max(0f, player.DashCooldown - deltaTime);
            player.DashTime = Math.Max(0f, player.DashTime - deltaTime);
            player.ShootCooldown = Math.Max(0f, player.ShootCooldown - deltaTime);
            player.Invulnerable = Math.Max(0f, player.Invulnerable - deltaTime);
            player.HitFlash = Math.Max(0f, player.HitFlash - deltaTime);
            if (player.ComboTimer > 0f)
            {
                player.ComboTimer = Math.Max(0f, player.ComboTimer - deltaTime);
                if (player.ComboTimer <= 0f)
                {
                    player.AttackCombo = 0;
                }
            }

            if (player.IsDowned)
            {
                player.Moving = false;
                player.Vx = 0f;
                player.Vy = 0f;
                player.RespawnTimer -= deltaTime;
                SplitPlayer other = ReferenceEquals(player, PlayerOne) ? PlayerTwo : PlayerOne;
                if (other.IsAlive)
                {
                    float dx = other.X - player.X;
                    float dy = other.Y - player.Y;
                    if (dx * dx + dy * dy <= 92f * 92f)
                    {
                        player.RespawnTimer -= deltaTime * 2.5f;
                        if (NextFloat() < 0.18f)
                        {
                            SpawnParticle(player.X, player.Y - 6f, NextFloat() * 60f - 30f, -50f,
                                new Color(160, 255, 200, 220), 5f, 0.35f);
                        }
                    }
                }

                if (player.RespawnTimer <= 0f)
                {
                    RevivePlayer(player);
                }

                return;
            }

            float length = (float) Math.Sqrt(inputX * inputX + inputY * inputY);
            if (length > 0.001f)
            {
                inputX /= length;
                inputY /= length;
                player.Moving = true;
                if (Math.Abs(inputX) > Math.Abs(inputY))
                {
                    player.Facing = inputX > 0f ? SplitDirection.Right : SplitDirection.Left;
                }
                else
                {
                    player.Facing = inputY > 0f ? SplitDirection.Down : SplitDirection.Up;
                }
            }
            else
            {
                inputX = 0f;
                inputY = 0f;
                player.Moving = false;
            }

            if (player.DashTime > 0f)
            {
                float dashSpeed = MoveSpeed * DashMultiplier;
                player.Vx = player.DashDirX * dashSpeed;
                player.Vy = player.DashDirY * dashSpeed;
                player.Invulnerable = Math.Max(player.Invulnerable, 0.06f);
                if (NextFloat() < 0.7f)
                {
                    SpawnParticle(player.X, player.Y + 12f, -player.DashDirX * 30f, -player.DashDirY * 30f,
                        new Color(140, 214, 255, 160), 6f, 0.28f);
                }
            }
            else
            {
                player.Vx = inputX * MoveSpeed;
                player.Vy = inputY * MoveSpeed;
            }

            player.KnockbackX *= Math.Max(0f, 1f - 9f * deltaTime);
            player.KnockbackY *= Math.Max(0f, 1f - 9f * deltaTime);
            float px = player.X;
            float py = player.Y;
            MoveCircle(ref px, ref py, player.Vx + player.KnockbackX, player.Vy + player.KnockbackY,
                PlayerRadius, deltaTime);
            player.X = px;
            player.Y = py;
        }

        /// <summary>
        /// Revives the player using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        private void RevivePlayer(SplitPlayer player)
        {
            player.IsDowned = false;
            player.Health = 2;
            player.RespawnTimer = 0f;
            player.Invulnerable = 1.5f;
            player.HitFlash = 0f;
            player.Vx = 0f;
            player.Vy = 0f;
            player.KnockbackX = 0f;
            player.KnockbackY = 0f;
            SpawnBurst(player.X, player.Y, new Color(160, 255, 190, 255), 18, 130f, 0.5f);
            FloatingText(player.X, player.Y - 44f, player.Label + " REVIVED", new Color(160, 255, 190, 255), 0.9f, 1f);
            QueueEvent(SplitEvent.Revive);
        }

        /// <summary>
        /// Moves the circle using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="radius">The radius</param>
        /// <param name="deltaTime">The delta time</param>
        private void MoveCircle(ref float x, ref float y, float dx, float dy, float radius, float deltaTime)
        {
            x = Clamp(x + dx * deltaTime, radius, WorldWidth - radius);
            ResolveProps(ref x, ref y, radius);
            y = Clamp(y + dy * deltaTime, radius, WorldHeight - radius);
            ResolveProps(ref x, ref y, radius);
            x = Clamp(x, radius, WorldWidth - radius);
            y = Clamp(y, radius, WorldHeight - radius);
        }

        /// <summary>
        /// Resolves the props using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="radius">The radius</param>
        private void ResolveProps(ref float x, ref float y, float radius)
        {
            for (int i = 0; i < _props.Count; i++)
            {
                SplitProp prop = _props[i];
                if (!prop.Blocking)
                {
                    continue;
                }

                float dx = x - prop.X;
                float dy = y - prop.Y;
                float min = radius + prop.Radius;
                float distanceSquared = dx * dx + dy * dy;
                if (distanceSquared >= min * min)
                {
                    continue;
                }

                float distance = (float) Math.Sqrt(distanceSquared);
                if (distance < 0.001f)
                {
                    x = prop.X + min;
                    continue;
                }

                float push = min - distance;
                x += dx / distance * push;
                y += dy / distance * push;
            }
        }

        /// <summary>
        /// Resolves the melee attack using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="heavy">The heavy</param>
        private void ResolveMeleeAttack(SplitPlayer player, bool heavy)
        {
            float halfArc = player.AttackArc * 0.5f;
            for (int i = 0; i < _enemies.Count; i++)
            {
                SplitEnemy enemy = _enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                float dx = enemy.X - player.X;
                float dy = enemy.Y - player.Y;
                float distance = (float) Math.Sqrt(dx * dx + dy * dy);
                if (distance > player.AttackRange + enemy.Radius)
                {
                    continue;
                }

                float angle = (float) (Math.Atan2(dy, dx) * 180.0 / Math.PI);
                if (Math.Abs(AngleDelta(angle, player.AttackAngle)) > halfArc)
                {
                    continue;
                }

                int damage = heavy ? 2 : 1;
                DamageEnemy(enemy, damage, angle, player.Index, heavy);
                if (enemy.IsAlive)
                {
                    float knock = heavy ? 230f : 150f;
                    enemy.Vx += (distance > 0.001f ? dx / distance : 1f) * knock;
                    enemy.Vy += (distance > 0.001f ? dy / distance : 0f) * knock;
                }
            }

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                SplitProjectile projectile = _projectiles[i];
                if (!projectile.Hostile)
                {
                    continue;
                }

                float dx = projectile.X - player.X;
                float dy = projectile.Y - player.Y;
                float distance = (float) Math.Sqrt(dx * dx + dy * dy);
                if (distance > player.AttackRange + 12f)
                {
                    continue;
                }

                float angle = (float) (Math.Atan2(dy, dx) * 180.0 / Math.PI);
                if (Math.Abs(AngleDelta(angle, player.AttackAngle)) <= halfArc)
                {
                    SpawnBurst(projectile.X, projectile.Y, new Color(255, 180, 200, 220), 8, 100f, 0.3f);
                    _projectiles.RemoveAt(i);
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
                SplitEnemy enemy = _enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                enemy.AnimationTime += deltaTime;
                enemy.HitFlash = Math.Max(0f, enemy.HitFlash - deltaTime);
                if (enemy.State == SplitEnemyState.Spawning)
                {
                    enemy.SpawnTimer -= deltaTime;
                    enemy.Vx = 0f;
                    enemy.Vy = 0f;
                    if (enemy.SpawnTimer <= 0f)
                    {
                        enemy.State = SplitEnemyState.Chasing;
                    }

                    continue;
                }

                SplitPlayer target = FindNearestLivingPlayer(enemy.X, enemy.Y, out float dx, out float dy,
                    out float distance);
                if (target != null && distance > 0.001f)
                {
                    enemy.FacingX = dx / distance;
                    enemy.FacingY = dy / distance;
                }

                if (enemy.Kind == SplitEnemyKind.Brute)
                {
                    UpdateBoss(enemy, target, dx, dy, distance, deltaTime);
                }
                else if (enemy.Kind == SplitEnemyKind.Slime)
                {
                    UpdateSlime(enemy, target, dx, dy, distance, deltaTime);
                }
                else if (enemy.Kind == SplitEnemyKind.Bat)
                {
                    UpdateBat(enemy, target, dx, dy, distance, deltaTime);
                }
                else
                {
                    UpdateEye(enemy, target, dx, dy, distance, deltaTime);
                }

                if (enemy.State != SplitEnemyState.Spawning)
                {
                    float ex = enemy.X;
                    float ey = enemy.Y;
                    MoveCircle(ref ex, ref ey, enemy.Vx, enemy.Vy, enemy.Radius, deltaTime);
                    enemy.X = ex;
                    enemy.Y = ey;
                }
            }

            SeparateEnemies();
        }

        /// <summary>
        /// Updates the slime using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="target">The target</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="distance">The distance</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateSlime(SplitEnemy enemy, SplitPlayer target, float dx, float dy, float distance,
            float deltaTime)
        {
            if (enemy.State == SplitEnemyState.Windup)
            {
                enemy.Vx = 0f;
                enemy.Vy = 0f;
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = SplitEnemyState.Attacking;
                    enemy.StateTimer = 0.28f;
                    enemy.Vx = enemy.FacingX * 310f;
                    enemy.Vy = enemy.FacingY * 310f;
                }

                return;
            }

            if (enemy.State == SplitEnemyState.Attacking)
            {
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = SplitEnemyState.Recover;
                    enemy.StateTimer = 0.32f;
                    enemy.Vx *= 0.15f;
                    enemy.Vy *= 0.15f;
                }

                return;
            }

            if (enemy.State == SplitEnemyState.Recover)
            {
                enemy.Vx = 0f;
                enemy.Vy = 0f;
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = SplitEnemyState.Chasing;
                }

                return;
            }

            enemy.AttackCooldown = Math.Max(0f, enemy.AttackCooldown - deltaTime);
            if (target != null && distance > 0.001f)
            {
                enemy.Vx = dx / distance * enemy.Speed;
                enemy.Vy = dy / distance * enemy.Speed;
                if (distance < 76f && enemy.AttackCooldown <= 0f)
                {
                    enemy.State = SplitEnemyState.Windup;
                    enemy.StateTimer = 0.28f;
                    enemy.AttackCooldown = 1.25f;
                    enemy.Vx = 0f;
                    enemy.Vy = 0f;
                }
            }
            else
            {
                enemy.Vx = 0f;
                enemy.Vy = 0f;
            }
        }

        /// <summary>
        /// Updates the bat using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="target">The target</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="distance">The distance</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateBat(SplitEnemy enemy, SplitPlayer target, float dx, float dy, float distance,
            float deltaTime)
        {
            if (enemy.State == SplitEnemyState.Windup)
            {
                enemy.Vx = 0f;
                enemy.Vy = 0f;
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = SplitEnemyState.Attacking;
                    enemy.StateTimer = 0.26f;
                    enemy.Vx = enemy.FacingX * 340f;
                    enemy.Vy = enemy.FacingY * 340f;
                }

                return;
            }

            if (enemy.State == SplitEnemyState.Attacking)
            {
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = SplitEnemyState.Recover;
                    enemy.StateTimer = 0.3f;
                    enemy.Vx *= 0.2f;
                    enemy.Vy *= 0.2f;
                }

                return;
            }

            if (enemy.State == SplitEnemyState.Recover)
            {
                enemy.Vx = 0f;
                enemy.Vy = 0f;
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = SplitEnemyState.Chasing;
                }

                return;
            }

            enemy.AttackCooldown = Math.Max(0f, enemy.AttackCooldown - deltaTime);
            if (target != null && distance > 0.001f)
            {
                float nx = dx / distance;
                float ny = dy / distance;
                float wobble = (float) Math.Sin(enemy.AnimationTime * 7f) * 0.65f;
                enemy.Vx = (nx - ny * wobble) * enemy.Speed;
                enemy.Vy = (ny + nx * wobble) * enemy.Speed;
                if (distance < 165f && enemy.AttackCooldown <= 0f)
                {
                    enemy.State = SplitEnemyState.Windup;
                    enemy.StateTimer = 0.2f;
                    enemy.AttackCooldown = 1.45f;
                    enemy.Vx = 0f;
                    enemy.Vy = 0f;
                }
            }
            else
            {
                enemy.Vx = 0f;
                enemy.Vy = 0f;
            }
        }

        /// <summary>
        /// Updates the eye using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="target">The target</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="distance">The distance</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEye(SplitEnemy enemy, SplitPlayer target, float dx, float dy, float distance,
            float deltaTime)
        {
            if (enemy.State == SplitEnemyState.Windup)
            {
                enemy.Vx = 0f;
                enemy.Vy = 0f;
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    FireHostileProjectile(enemy.X, enemy.Y, enemy.FacingX, enemy.FacingY, 265f, 1);
                    enemy.State = SplitEnemyState.Recover;
                    enemy.StateTimer = 0.22f;
                }

                return;
            }

            if (enemy.State == SplitEnemyState.Recover)
            {
                enemy.Vx = 0f;
                enemy.Vy = 0f;
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = SplitEnemyState.Chasing;
                }

                return;
            }

            enemy.AttackCooldown = Math.Max(0f, enemy.AttackCooldown - deltaTime);
            if (target != null && distance > 0.001f)
            {
                float nx = dx / distance;
                float ny = dy / distance;
                float radial = distance < 190f ? -1f : distance > 310f ? 1f : 0f;
                float strafe = (float) Math.Sin(enemy.AnimationTime * 1.4f + enemy.Id);
                enemy.Vx = (nx * radial - ny * strafe) * enemy.Speed;
                enemy.Vy = (ny * radial + nx * strafe) * enemy.Speed;
                if (distance < 540f && enemy.AttackCooldown <= 0f)
                {
                    enemy.State = SplitEnemyState.Windup;
                    enemy.StateTimer = 0.34f;
                    enemy.AttackCooldown = 1.85f;
                    enemy.Vx = 0f;
                    enemy.Vy = 0f;
                }
            }
            else
            {
                enemy.Vx = 0f;
                enemy.Vy = 0f;
            }
        }

        /// <summary>
        /// Updates the boss using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="target">The target</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="distance">The distance</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateBoss(SplitEnemy enemy, SplitPlayer target, float dx, float dy, float distance,
            float deltaTime)
        {
            float ratio = enemy.HealthRatio;
            int desiredPhase = ratio <= 0.33f ? 3 : ratio <= 0.66f ? 2 : 1;
            if (desiredPhase != enemy.BossPhase)
            {
                enemy.BossPhase = desiredPhase;
                FloatingText(enemy.X, enemy.Y - 54f, "PHASE " + desiredPhase,
                    new Color(255, 174, 120, 255), 0.95f, 1.2f);
                SpawnBurst(enemy.X, enemy.Y, new Color(255, 150, 90, 230), 24, 170f, 0.6f);
                Shake(8f, 0.35f);
            }

            if (enemy.State == SplitEnemyState.Windup)
            {
                enemy.Vx = 0f;
                enemy.Vy = 0f;
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer > 0f)
                {
                    return;
                }

                if (enemy.ActivePattern == 0)
                {
                    enemy.State = SplitEnemyState.Attacking;
                    enemy.StateTimer = 0.48f;
                    float speed = 320f + enemy.BossPhase * 42f;
                    enemy.Vx = enemy.FacingX * speed;
                    enemy.Vy = enemy.FacingY * speed;
                    Shake(4f, 0.18f);
                }
                else if (enemy.ActivePattern == 1)
                {
                    int count = 8 + enemy.BossPhase * 2;
                    for (int i = 0; i < count; i++)
                    {
                        float angle = (float) (i * Math.PI * 2.0 / count + enemy.AnimationTime * 0.3f);
                        FireHostileProjectile(enemy.X, enemy.Y, (float) Math.Cos(angle),
                            (float) Math.Sin(angle), 215f + enemy.BossPhase * 18f, 1);
                    }

                    SpawnBurst(enemy.X, enemy.Y, new Color(255, 120, 80, 240), 28, 190f, 0.55f);
                    Shake(8f, 0.3f);
                    enemy.State = SplitEnemyState.Recover;
                    enemy.StateTimer = 0.68f;
                    QueueEvent(SplitEvent.BossAttack);
                }
                else
                {
                    int adds = CountNonBossEnemies() < 6 ? 2 : 0;
                    for (int i = 0; i < adds; i++)
                    {
                        float angle = i * (float) Math.PI + enemy.PatternIndex;
                        SplitEnemyKind kind = enemy.BossPhase >= 2 && i % 2 == 0
                            ? SplitEnemyKind.Bat
                            : SplitEnemyKind.Slime;
                        SlimeSpawnAt(kind, enemy.X + (float) Math.Cos(angle) * 70f,
                            enemy.Y + (float) Math.Sin(angle) * 70f);
                    }

                    SpawnBurst(enemy.X, enemy.Y, new Color(190, 120, 255, 240), 20, 150f, 0.5f);
                    enemy.State = SplitEnemyState.Recover;
                    enemy.StateTimer = 0.58f;
                    QueueEvent(SplitEvent.BossAttack);
                }

                enemy.PatternIndex++;
                enemy.AttackCooldown = enemy.BossPhase >= 3 ? 1.0f : enemy.BossPhase == 2 ? 1.25f : 1.5f;
                return;
            }

            if (enemy.State == SplitEnemyState.Attacking)
            {
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = SplitEnemyState.Recover;
                    enemy.StateTimer = 0.42f;
                    enemy.Vx *= 0.15f;
                    enemy.Vy *= 0.15f;
                }

                return;
            }

            if (enemy.State == SplitEnemyState.Recover)
            {
                enemy.Vx = 0f;
                enemy.Vy = 0f;
                enemy.StateTimer -= deltaTime;
                if (enemy.StateTimer <= 0f)
                {
                    enemy.State = SplitEnemyState.Chasing;
                }

                return;
            }

            enemy.AttackCooldown = Math.Max(0f, enemy.AttackCooldown - deltaTime);
            if (target != null && distance > 0.001f)
            {
                float speed = enemy.Speed * (1f + (enemy.BossPhase - 1) * 0.18f);
                enemy.Vx = dx / distance * speed;
                enemy.Vy = dy / distance * speed;
                if (distance < 225f && enemy.AttackCooldown <= 0f)
                {
                    enemy.State = SplitEnemyState.Windup;
                    enemy.ActivePattern = enemy.PatternIndex % 3;
                    enemy.StateTimer = enemy.BossPhase >= 3 ? 0.45f : enemy.BossPhase == 2 ? 0.56f : 0.68f;
                    enemy.Vx = 0f;
                    enemy.Vy = 0f;
                }
            }
            else
            {
                enemy.Vx = 0f;
                enemy.Vy = 0f;
            }
        }

        /// <summary>
        /// Slimes the spawn at using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void SlimeSpawnAt(SplitEnemyKind kind, float x, float y)
        {
            if (OverlapsBlockingProp(x, y, 16f))
            {
                x += 50f;
                y += 30f;
            }

            SplitEnemy add = SpawnEnemy(kind, x, y);
            add.State = SplitEnemyState.Chasing;
            add.SpawnTimer = 0f;
            add.AttackCooldown = 0.8f;
        }

        /// <summary>
        /// Counts the non boss enemies
        /// </summary>
        /// <returns>The count</returns>
        private int CountNonBossEnemies()
        {
            int count = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].IsAlive && !_enemies[i].IsBoss)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Separates the enemies
        /// </summary>
        private void SeparateEnemies()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                SplitEnemy a = _enemies[i];
                if (!a.IsAlive || a.IsBoss)
                {
                    continue;
                }

                for (int j = i + 1; j < _enemies.Count; j++)
                {
                    SplitEnemy b = _enemies[j];
                    if (!b.IsAlive || b.IsBoss)
                    {
                        continue;
                    }

                    float dx = b.X - a.X;
                    float dy = b.Y - a.Y;
                    float min = a.Radius + b.Radius;
                    float d2 = dx * dx + dy * dy;
                    if (d2 >= min * min)
                    {
                        continue;
                    }

                    float d = (float) Math.Sqrt(d2);
                    if (d < 0.001f)
                    {
                        dx = 1f;
                        dy = 0f;
                        d = 1f;
                    }

                    float push = (min - d) * 0.35f;
                    a.X -= dx / d * push;
                    a.Y -= dy / d * push;
                    b.X += dx / d * push;
                    b.Y += dy / d * push;
                }
            }
        }

        /// <summary>
        /// Finds the nearest living player using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="distance">The distance</param>
        /// <returns>The best</returns>
        private SplitPlayer FindNearestLivingPlayer(float x, float y, out float dx, out float dy, out float distance)
        {
            SplitPlayer best = null;
            dx = 0f;
            dy = 0f;
            distance = float.MaxValue;
            if (PlayerOne.IsAlive)
            {
                best = PlayerOne;
                dx = PlayerOne.X - x;
                dy = PlayerOne.Y - y;
                distance = (float) Math.Sqrt(dx * dx + dy * dy);
            }

            if (PlayerTwo.IsAlive)
            {
                float tx = PlayerTwo.X - x;
                float ty = PlayerTwo.Y - y;
                float td = (float) Math.Sqrt(tx * tx + ty * ty);
                if (td < distance)
                {
                    best = PlayerTwo;
                    dx = tx;
                    dy = ty;
                    distance = td;
                }
            }

            return best;
        }

        /// <summary>
        /// Resolves the enemy player contact
        /// </summary>
        private void ResolveEnemyPlayerContact()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                SplitEnemy enemy = _enemies[i];
                if (!enemy.IsAlive || enemy.State == SplitEnemyState.Spawning)
                {
                    continue;
                }

                CheckEnemyContact(enemy, PlayerOne);
                CheckEnemyContact(enemy, PlayerTwo);
            }
        }

        /// <summary>
        /// Checks the enemy contact using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="player">The player</param>
        private void CheckEnemyContact(SplitEnemy enemy, SplitPlayer player)
        {
            if (!player.IsAlive || player.Invulnerable > 0f || player.DashTime > 0f)
            {
                return;
            }

            float dx = player.X - enemy.X;
            float dy = player.Y - enemy.Y;
            float reach = PlayerRadius + enemy.Radius;
            if (dx * dx + dy * dy > reach * reach)
            {
                return;
            }

            DamagePlayer(player, enemy.ContactDamage, enemy.X, enemy.Y);
        }

        /// <summary>
        /// Prunes the dead enemies
        /// </summary>
        private void PruneDeadEnemies()
        {
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                if (!_enemies[i].IsAlive)
                {
                    _enemies.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Updates the projectiles using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateProjectiles(float deltaTime)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                SplitProjectile projectile = _projectiles[i];
                projectile.AnimationTime += deltaTime;
                projectile.Life -= deltaTime;
                projectile.X += projectile.Vx * deltaTime;
                projectile.Y += projectile.Vy * deltaTime;
                if (!projectile.IsAlive || projectile.X < 0f || projectile.Y < 0f ||
                    projectile.X > WorldWidth || projectile.Y > WorldHeight)
                {
                    _projectiles.RemoveAt(i);
                    continue;
                }

                if (OverlapsBlockingProp(projectile.X, projectile.Y, projectile.Radius))
                {
                    SpawnBurst(projectile.X, projectile.Y,
                        projectile.Hostile ? new Color(255, 120, 140, 220) : new Color(130, 224, 255, 220),
                        5, 70f, 0.22f);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                if (projectile.Hostile)
                {
                    if (TryHitPlayer(PlayerOne, projectile) || TryHitPlayer(PlayerTwo, projectile))
                    {
                        _projectiles.RemoveAt(i);
                    }
                }
                else
                {
                    if (TryHitEnemyWithProjectile(projectile))
                    {
                        _projectiles.RemoveAt(i);
                    }
                }
            }
        }

        /// <summary>
        /// Tries the hit player using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="projectile">The projectile</param>
        /// <returns>The bool</returns>
        private bool TryHitPlayer(SplitPlayer player, SplitProjectile projectile)
        {
            if (!player.IsAlive)
            {
                return false;
            }

            float dx = projectile.X - player.X;
            float dy = projectile.Y - player.Y;
            float reach = projectile.Radius + PlayerRadius;
            if (dx * dx + dy * dy > reach * reach)
            {
                return false;
            }

            float angle = (float) (Math.Atan2(projectile.Vy, projectile.Vx) * 180.0 / Math.PI);
            SpawnHitSpark(player.X, player.Y, angle, new Color(255, 130, 150, 230));
            DamagePlayer(player, projectile.Damage, projectile.X - projectile.Vx * 0.02f,
                projectile.Y - projectile.Vy * 0.02f);
            return true;
        }

        /// <summary>
        /// Tries the hit enemy with projectile using the specified projectile
        /// </summary>
        /// <param name="projectile">The projectile</param>
        /// <returns>The bool</returns>
        private bool TryHitEnemyWithProjectile(SplitProjectile projectile)
        {
            float angle = (float) (Math.Atan2(projectile.Vy, projectile.Vx) * 180.0 / Math.PI);
            for (int i = 0; i < _enemies.Count; i++)
            {
                SplitEnemy enemy = _enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                float dx = projectile.X - enemy.X;
                float dy = projectile.Y - enemy.Y;
                float reach = projectile.Radius + enemy.Radius;
                if (dx * dx + dy * dy > reach * reach)
                {
                    continue;
                }

                SpawnHitSpark(projectile.X, projectile.Y, angle, new Color(150, 228, 255, 230));
                DamageEnemy(enemy, projectile.Damage, angle, projectile.OwnerIndex, false);
                if (enemy.IsAlive)
                {
                    enemy.Vx += projectile.Vx * 0.28f;
                    enemy.Vy += projectile.Vy * 0.28f;
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// Damages the enemy using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="damage">The damage</param>
        /// <param name="angleDegrees">The angle degrees</param>
        /// <param name="playerIndex">The player index</param>
        /// <param name="heavy">The heavy</param>
        /// <returns>The bool</returns>
        private bool DamageEnemy(SplitEnemy enemy, int damage, float angleDegrees, int playerIndex, bool heavy)
        {
            if (enemy == null || !enemy.IsAlive || damage <= 0)
            {
                return false;
            }

            enemy.Health = Math.Max(0, enemy.Health - damage);
            enemy.HitFlash = 0.13f;
            SpawnHitSpark(enemy.X, enemy.Y, angleDegrees, GetEnemyColor(enemy.Kind));
            FloatingText(enemy.X, enemy.Y - enemy.Radius - 8f,
                "-" + damage, new Color(255, 238, 170, 255), 0.78f, 0.55f);
            QueueEvent(SplitEvent.Hit);
            if (heavy)
            {
                Shake(3f, 0.12f);
            }

            if (!enemy.IsAlive)
            {
                KillEnemy(enemy, playerIndex);
            }

            return true;
        }

        /// <summary>
        /// Kills the enemy using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="playerIndex">The player index</param>
        private void KillEnemy(SplitEnemy enemy, int playerIndex)
        {
            enemy.Health = 0;
            enemy.State = SplitEnemyState.Dead;
            SplitPlayer player = playerIndex == 0 ? PlayerOne : playerIndex == 1 ? PlayerTwo : null;
            if (player != null)
            {
                player.Kills++;
            }

            Color color = GetEnemyColor(enemy.Kind);
            SpawnBurst(enemy.X, enemy.Y, color, enemy.IsBoss ? 46 : 16, enemy.IsBoss ? 220f : 120f,
                enemy.IsBoss ? 0.75f : 0.45f);
            FloatingText(enemy.X, enemy.Y - 18f, "+1 KILL", new Color(255, 230, 150, 255), 0.82f, 0.75f);
            QueueEvent(SplitEvent.EnemyDefeat);
            if (enemy.IsBoss)
            {
                _bossDefeated = true;
                _bannerText = "THE GARDEN WARDEN FALLS";
                _bannerTimer = 2.5f;
                Shake(14f, 0.6f);
                for (int i = 0; i < 5; i++)
                {
                    _stars.Add(new SplitStar
                    {
                        X = enemy.X + (float) Math.Cos(i * 1.256f) * 38f,
                        Y = enemy.Y + (float) Math.Sin(i * 1.256f) * 32f,
                        Phase = i
                    });
                }

                _hearts.Add(new SplitHeart { X = enemy.X - 24f, Y = enemy.Y + 14f });
                _hearts.Add(new SplitHeart { X = enemy.X + 24f, Y = enemy.Y + 14f });
            }
            else
            {
                _stars.Add(new SplitStar { X = enemy.X, Y = enemy.Y, Phase = NextFloat() * 6f });
                if (NextFloat() < 0.2f)
                {
                    _hearts.Add(new SplitHeart { X = enemy.X, Y = enemy.Y, Phase = NextFloat() * 6f });
                }

                Shake(1.8f, 0.1f);
            }
        }

        /// <summary>
        /// Damages the player using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="damage">The damage</param>
        /// <param name="sourceX">The source</param>
        /// <param name="sourceY">The source</param>
        private void DamagePlayer(SplitPlayer player, int damage, float sourceX, float sourceY)
        {
            if (Screen != SplitCameraScreen.Playing || player == null || !player.IsAlive ||
                player.Invulnerable > 0f || player.DashTime > 0f || damage <= 0)
            {
                return;
            }

            player.Health = Math.Max(0, player.Health - damage);
            player.Invulnerable = 1.05f;
            player.HitFlash = 0.2f;
            player.AttackTimer = 0f;
            float dx = player.X - sourceX;
            float dy = player.Y - sourceY;
            float length = (float) Math.Sqrt(dx * dx + dy * dy);
            if (length < 0.001f)
            {
                dx = 1f;
                dy = 0f;
                length = 1f;
            }

            player.KnockbackX = dx / length * 210f;
            player.KnockbackY = dy / length * 210f;
            SpawnBurst(player.X, player.Y, new Color(255, 120, 130, 240), 12, 120f, 0.4f);
            FloatingText(player.X, player.Y - 38f, "-" + damage, new Color(255, 126, 140, 255), 0.9f, 0.75f);
            Shake(6f, 0.2f);
            QueueEvent(SplitEvent.Hurt);
            if (player.Health <= 0)
            {
                player.IsDowned = true;
                player.RespawnTimer = 4.0f;
                player.Vx = 0f;
                player.Vy = 0f;
                player.Moving = false;
                FloatingText(player.X, player.Y - 50f, player.Label + " DOWN",
                    new Color(255, 190, 130, 255), 0.95f, 1.4f);
                SpawnBurst(player.X, player.Y, new Color(255, 190, 130, 230), 20, 150f, 0.6f);
                if (!PlayerOne.IsAlive && !PlayerTwo.IsAlive)
                {
                    EndGame(false, "BOTH HEROES FELL");
                }
            }
        }

        /// <summary>
        /// Fires the hostile projectile using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="speed">The speed</param>
        /// <param name="damage">The damage</param>
        private void FireHostileProjectile(float x, float y, float dx, float dy, float speed, int damage)
        {
            float length = (float) Math.Sqrt(dx * dx + dy * dy);
            if (length < 0.001f)
            {
                dx = 1f;
                dy = 0f;
                length = 1f;
            }

            dx /= length;
            dy /= length;
            _projectiles.Add(new SplitProjectile
            {
                X = x + dx * 18f,
                Y = y + dy * 18f,
                Vx = dx * speed,
                Vy = dy * speed,
                Radius = 7f,
                Damage = damage,
                Hostile = true,
                Life = 3.0f,
                OwnerIndex = -1
            });
            SpawnBurst(x + dx * 18f, y + dy * 18f, new Color(255, 110, 140, 220), 4, 50f, 0.2f);
        }

        /// <summary>
        /// Updates the pickups using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePickups(float deltaTime)
        {
            for (int i = _stars.Count - 1; i >= 0; i--)
            {
                SplitStar star = _stars[i];
                star.Age += deltaTime;
                star.Phase += deltaTime;
                if (TryCollectStar(PlayerOne, star) || TryCollectStar(PlayerTwo, star))
                {
                    _stars.RemoveAt(i);
                }
            }

            if (Screen == SplitCameraScreen.Playing)
            {
                while (_stars.Count < 3)
                {
                    SpawnStar();
                }
            }

            for (int i = _hearts.Count - 1; i >= 0; i--)
            {
                SplitHeart heart = _hearts[i];
                heart.Age += deltaTime;
                heart.Phase += deltaTime;
                if (heart.Age > 25f)
                {
                    _hearts.RemoveAt(i);
                    continue;
                }

                if (TryCollectHeart(PlayerOne, heart) || TryCollectHeart(PlayerTwo, heart))
                {
                    _hearts.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Tries the collect star using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="star">The star</param>
        /// <returns>The bool</returns>
        private bool TryCollectStar(SplitPlayer player, SplitStar star)
        {
            if (!player.IsAlive)
            {
                return false;
            }

            float dx = star.X - player.X;
            float dy = star.Y - player.Y;
            if (dx * dx + dy * dy > 36f * 36f)
            {
                return false;
            }

            player.Score++;
            SpawnBurst(star.X, star.Y, new Color(255, 224, 120, 230), 8, 70f, 0.3f);
            FloatingText(star.X, star.Y - 14f, "+1 STAR", new Color(255, 232, 150, 255), 0.78f, 0.65f);
            QueueEvent(SplitEvent.PickupStar);
            return true;
        }

        /// <summary>
        /// Tries the collect heart using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="heart">The heart</param>
        /// <returns>The bool</returns>
        private bool TryCollectHeart(SplitPlayer player, SplitHeart heart)
        {
            if (!player.IsAlive || player.Health >= PlayerMaxHealth)
            {
                return false;
            }

            float dx = heart.X - player.X;
            float dy = heart.Y - player.Y;
            if (dx * dx + dy * dy > 34f * 34f)
            {
                return false;
            }

            player.Health = Math.Min(PlayerMaxHealth, player.Health + 1);
            SpawnBurst(heart.X, heart.Y, new Color(255, 130, 150, 230), 8, 70f, 0.3f);
            FloatingText(heart.X, heart.Y - 14f, "+1 HP", new Color(170, 255, 190, 255), 0.84f, 0.7f);
            QueueEvent(SplitEvent.PickupHeart);
            return true;
        }

        /// <summary>
        /// Spawns the star
        /// </summary>
        private void SpawnStar()
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                float x = 80f + NextFloat() * (WorldWidth - 160f);
                float y = 80f + NextFloat() * (WorldHeight - 160f);
                if (!IsSpawnPointFree(x, y, 150f) || OverlapsBlockingProp(x, y, 26f))
                {
                    continue;
                }

                _stars.Add(new SplitStar { X = x, Y = y, Phase = NextFloat() * 6f });
                return;
            }

            _stars.Add(new SplitStar { X = WorldWidth * 0.5f, Y = WorldHeight * 0.5f });
        }

        /// <summary>
        /// Updates the wave flow using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateWaveFlow(float deltaTime)
        {
            if (_wavesFrozen)
            {
                return;
            }

            if (_waveActive)
            {
                if (EnemiesRemaining == 0)
                {
                    _waveActive = false;
                    _waveClearTimer = 1.8f;
                    _bannerText = _wave >= TotalWaves ? "THE GARDEN IS SAFE" : "WAVE " + _wave + " CLEARED";
                    _bannerTimer = 2f;
                    QueueEvent(SplitEvent.WaveClear);
                }

                return;
            }

            if (_waveClearTimer <= 0f)
            {
                return;
            }

            _waveClearTimer -= deltaTime;
            if (_waveClearTimer > 0f)
            {
                return;
            }

            if (_wave >= TotalWaves)
            {
                EndGame(true, _bossDefeated ? "THE GARDEN IS SAFE!" : "ARENA CLEARED!");
            }
            else
            {
                StartWave(_wave + 1);
            }
        }

        /// <summary>
        /// Ends the game using the specified victory
        /// </summary>
        /// <param name="victory">The victory</param>
        /// <param name="message">The message</param>
        private void EndGame(bool victory, string message)
        {
            if (Screen != SplitCameraScreen.Playing)
            {
                return;
            }

            IsVictory = victory;
            WinnerText = message;
            Screen = SplitCameraScreen.GameOver;
            GameOverMenu.Select(0);
            QueueEvent(victory ? SplitEvent.Victory : SplitEvent.Defeat);
        }

        /// <summary>
        /// Updates the banner and shake using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateBannerAndShake(float deltaTime)
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer = Math.Max(0f, _bannerTimer - deltaTime);
            }

            if (_shakeTime > 0f)
            {
                _shakeTime -= deltaTime;
                float factor = _shakeDuration > 0f ? Math.Max(0f, _shakeTime / _shakeDuration) : 0f;
                float amp = _shakeMagnitude * factor;
                ShakeX = (float) Math.Sin(Elapsed * 93f) * amp;
                ShakeY = (float) Math.Cos(Elapsed * 71f) * amp * 0.7f;
                if (_shakeTime <= 0f)
                {
                    _shakeMagnitude = 0f;
                    ShakeX = 0f;
                    ShakeY = 0f;
                }
            }
            else
            {
                ShakeX = 0f;
                ShakeY = 0f;
            }
        }

        /// <summary>
        /// Shakes the magnitude
        /// </summary>
        /// <param name="magnitude">The magnitude</param>
        /// <param name="duration">The duration</param>
        private void Shake(float magnitude, float duration)
        {
            if (magnitude <= 0f || duration <= 0f)
            {
                return;
            }

            if (magnitude >= _shakeMagnitude || _shakeTime <= 0f)
            {
                _shakeMagnitude = magnitude;
                _shakeTime = duration;
                _shakeDuration = duration;
            }
        }

        /// <summary>
        /// Updates the effects using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEffects(float deltaTime)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                SplitParticle particle = _particles[i];
                particle.Life -= deltaTime;
                if (particle.Life <= 0f)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                particle.X += particle.Vx * deltaTime;
                particle.Y += particle.Vy * deltaTime;
                float drag = Math.Max(0f, 1f - particle.Drag * deltaTime);
                particle.Vx *= drag;
                particle.Vy *= drag;
            }

            for (int i = _floatingTexts.Count - 1; i >= 0; i--)
            {
                SplitFloatingText text = _floatingTexts[i];
                text.Life -= deltaTime;
                text.Y -= 26f * deltaTime;
                if (text.Life <= 0f)
                {
                    _floatingTexts.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Spawns the particle using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="vx">The vx</param>
        /// <param name="vy">The vy</param>
        /// <param name="color">The color</param>
        /// <param name="size">The size</param>
        /// <param name="life">The life</param>
        private void SpawnParticle(float x, float y, float vx, float vy, Color color, float size, float life)
        {
            _particles.Add(new SplitParticle
            {
                X = x,
                Y = y,
                Vx = vx,
                Vy = vy,
                Color = color,
                Size = size,
                EndSize = Math.Max(1f, size * 0.35f),
                Life = life,
                MaxLife = life,
                Drag = 3.2f
            });
        }

        /// <summary>
        /// Spawns the burst using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="color">The color</param>
        /// <param name="count">The count</param>
        /// <param name="speed">The speed</param>
        /// <param name="life">The life</param>
        private void SpawnBurst(float x, float y, Color color, int count, float speed, float life)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = NextFloat() * (float) (Math.PI * 2.0);
                float magnitude = speed * (0.35f + NextFloat() * 0.75f);
                SpawnParticle(x, y, (float) Math.Cos(angle) * magnitude, (float) Math.Sin(angle) * magnitude,
                    color, 4f + NextFloat() * 4f, life * (0.7f + NextFloat() * 0.5f));
            }
        }

        /// <summary>
        /// Spawns the hit spark using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="angleDegrees">The angle degrees</param>
        /// <param name="color">The color</param>
        private void SpawnHitSpark(float x, float y, float angleDegrees, Color color)
        {
            float radians = angleDegrees * (float) Math.PI / 180f;
            for (int i = 0; i < 7; i++)
            {
                float spread = radians + (NextFloat() - 0.5f) * 1.8f;
                float speed = 70f + NextFloat() * 130f;
                SpawnParticle(x, y, (float) Math.Cos(spread) * speed, (float) Math.Sin(spread) * speed,
                    color, 4f + NextFloat() * 3f, 0.24f + NextFloat() * 0.16f);
            }
        }

        /// <summary>
        /// Spawns the slash particles using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="heavy">The heavy</param>
        private void SpawnSlashParticles(SplitPlayer player, bool heavy)
        {
            float halfArc = player.AttackArc * 0.5f;
            int count = heavy ? 10 : 7;
            Color color = player.Index == 0
                ? new Color(150, 226, 255, 220)
                : new Color(255, 190, 128, 220);
            for (int i = 0; i < count; i++)
            {
                float t = count <= 1 ? 0.5f : i / (float) (count - 1);
                float angle = (player.AttackAngle - halfArc + player.AttackArc * t) * (float) Math.PI / 180f;
                float radius = player.AttackRange * 0.8f;
                float x = player.X + (float) Math.Cos(angle) * radius;
                float y = player.Y + (float) Math.Sin(angle) * radius;
                SpawnParticle(x, y, (float) Math.Cos(angle) * 60f, (float) Math.Sin(angle) * 60f,
                    color, heavy ? 7f : 5f, 0.22f);
            }
        }

        /// <summary>
        /// Floatings the text using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        /// <param name="life">The life</param>
        private void FloatingText(float x, float y, string text, Color color, float scale, float life)
        {
            _floatingTexts.Add(new SplitFloatingText
            {
                X = x,
                Y = y,
                Text = text,
                Color = color,
                Scale = scale,
                Life = life,
                MaxLife = life
            });
        }

        /// <summary>
        /// Queues the event using the specified ev
        /// </summary>
        /// <param name="ev">The ev</param>
        private void QueueEvent(SplitEvent ev)
        {
            if (ev != SplitEvent.None)
            {
                _events.Add(ev);
            }
        }

        /// <summary>
        /// Updates the cameras
        /// </summary>
        private void UpdateCameras()
        {
            PlayerOne.CameraX = Clamp(PlayerOne.X - ViewWidth * 0.5f, 0f, WorldWidth - ViewWidth);
            PlayerOne.CameraY = Clamp(PlayerOne.Y - DesignHeight * 0.5f, 0f, WorldHeight - DesignHeight);
            PlayerTwo.CameraX = Clamp(PlayerTwo.X - ViewWidth * 0.5f, 0f, WorldWidth - ViewWidth);
            PlayerTwo.CameraY = Clamp(PlayerTwo.Y - DesignHeight * 0.5f, 0f, WorldHeight - DesignHeight);
        }

        /// <summary>
        /// Gets the enemy color using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The color</returns>
        private static Color GetEnemyColor(SplitEnemyKind kind)
        {
            switch (kind)
            {
                case SplitEnemyKind.Bat:
                    return new Color(182, 128, 255, 255);
                case SplitEnemyKind.Eye:
                    return new Color(255, 104, 148, 255);
                case SplitEnemyKind.Brute:
                    return new Color(255, 152, 86, 255);
                default:
                    return new Color(112, 236, 184, 255);
            }
        }

        /// <summary>
        /// Directions the vector using the specified direction
        /// </summary>
        /// <param name="direction">The direction</param>
        /// <returns>The float float</returns>
        private static (float X, float Y) DirectionVector(SplitDirection direction)
        {
            switch (direction)
            {
                case SplitDirection.Up:
                    return (0f, -1f);
                case SplitDirection.Left:
                    return (-1f, 0f);
                case SplitDirection.Right:
                    return (1f, 0f);
                default:
                    return (0f, 1f);
            }
        }

        /// <summary>
        /// Directions the angle using the specified direction
        /// </summary>
        /// <param name="direction">The direction</param>
        /// <returns>The float</returns>
        private static float DirectionAngle(SplitDirection direction)
        {
            switch (direction)
            {
                case SplitDirection.Up:
                    return -90f;
                case SplitDirection.Left:
                    return 180f;
                case SplitDirection.Right:
                    return 0f;
                default:
                    return 90f;
            }
        }

        /// <summary>
        /// Angles the delta using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The delta</returns>
        private static float AngleDelta(float a, float b)
        {
            float delta = (a - b + 540f) % 360f - 180f;
            return delta;
        }

        /// <summary>
        /// Nexts the float
        /// </summary>
        /// <returns>The float</returns>
        private float NextFloat()
        {
            return (NextRandom() >> 8) / 16777215f;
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
