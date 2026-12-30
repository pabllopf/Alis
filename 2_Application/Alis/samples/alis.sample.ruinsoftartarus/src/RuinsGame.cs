// --------------------------------------------------------------------------
//  File:RuinsGame.cs
//  Alis: Ruins of Tartarus - dungeon enter core flow, dungeon state and physics helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.RuinsOfTartarus
{
    /// <summary>
    ///     Dungeon-enter action roguelike: explore procedural ruins, survive room-locked enemy
    ///     rounds, fight melee/ranged archetypes and a three-phase boss, then find the portal to
    ///     descend into the next dungeon. Split across partial files for flow, player, enemies and
    ///     combat resolution.
    /// </summary>
    public sealed partial class RuinsGame
    {
        /// <summary>Logical design width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical design height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Grid width in cells.</summary>
        public const int GridWidth = 22;

        /// <summary>Grid height in cells.</summary>
        public const int GridHeight = 12;

        /// <summary>Tile size in pixels.</summary>
        public const float TileSize = 48f;

        /// <summary>Board left offset.</summary>
        public const float BoardX = 56f;

        /// <summary>Board top offset.</summary>
        public const float BoardY = 78f;

        /// <summary>Board right boundary (compatibility constant).</summary>
        public const float ArenaLeft = BoardX;

        /// <summary>Board right boundary (compatibility constant).</summary>
        public const float ArenaRight = BoardX + GridWidth * TileSize;

        /// <summary>Board top boundary (compatibility constant).</summary>
        public const float ArenaTop = BoardY;

        /// <summary>Board bottom boundary (compatibility constant).</summary>
        public const float ArenaBottom = BoardY + GridHeight * TileSize;

        /// <summary>Sidebar left offset.</summary>
        public const float SidebarX = 1124f;

        /// <summary>Player movement speed.</summary>
        public const float PlayerSpeed = 235f;

        /// <summary>Arcane bolt speed.</summary>
        public const float ShotSpeed = 690f;

        /// <summary>Maximum health points (hearts).</summary>
        public const int MaxHealth = 5;

        /// <summary>Maximum energy for abilities.</summary>
        public const int MaxEnergy = 100;

        /// <summary>Rounds in the final dungeon (compatibility constant).</summary>
        public const int FinalWave = 3;

        /// <summary>Player collision radius.</summary>
        public const float PlayerRadius = 16f;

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
        /// The ruins pending spawn
        /// </summary>
        private readonly List<RuinsPendingSpawn> _pendingSpawns = new List<RuinsPendingSpawn>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _soundEvents = new List<string>();
        /// <summary>
        /// The ruins effects
        /// </summary>
        private readonly RuinsEffects _effects = new RuinsEffects();
        /// <summary>
        /// The map
        /// </summary>
        private RuinsDungeonMap _map;
        /// <summary>
        /// The dungeon def
        /// </summary>
        private RuinsDungeonDef _dungeonDef;
        /// <summary>
        /// The random
        /// </summary>
        private RuinsRandom _random;
        /// <summary>
        /// The dungeon index
        /// </summary>
        private int _dungeonIndex;
        /// <summary>
        /// The next enemy id
        /// </summary>
        private int _nextEnemyId = 1;
        /// <summary>
        /// The cleared rounds
        /// </summary>
        private int _clearedRounds;
        /// <summary>
        /// The round active
        /// </summary>
        private bool _roundActive;
        /// <summary>
        /// The active room
        /// </summary>
        private RuinsRoom _activeRoom;
        /// <summary>
        /// The exit open
        /// </summary>
        private bool _exitOpen;
        /// <summary>
        /// The exit notice timer
        /// </summary>
        private float _exitNoticeTimer;
        /// <summary>
        /// The empty
        /// </summary>
        private string _bannerText = string.Empty;
        /// <summary>
        /// The banner timer
        /// </summary>
        private float _bannerTimer;
        /// <summary>
        /// The hitstop
        /// </summary>
        private float _hitstop;
        /// <summary>
        /// The shake intensity
        /// </summary>
        private float _shakeIntensity;
        /// <summary>
        /// The shake time
        /// </summary>
        private float _shakeTime;
        /// <summary>
        /// The shake duration
        /// </summary>
        private float _shakeDuration;
        /// <summary>
        /// The shake
        /// </summary>
        private float _shakeX;
        /// <summary>
        /// The shake
        /// </summary>
        private float _shakeY;
        /// <summary>
        /// The ambient timer
        /// </summary>
        private float _ambientTimer;
        /// <summary>
        /// The shake state
        /// </summary>
        private uint _shakeState = 0x13579BDFu;
        /// <summary>
        /// The last clear bonus
        /// </summary>
        private int _lastClearBonus;

        /// <summary>Initializes menus and a preview dungeon map.</summary>
        public RuinsGame()
        {
            MainMenu = new UiMenu(new[] { "Enter Dungeon", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            DungeonClearMenu = new UiMenu(new[] { "Descend Deeper", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Try Again", "Main Menu" });
            VictoryMenu = new UiMenu(new[] { "Enter Again", "Main Menu" });
            Screen = RuinsScreen.Menu;
            _dungeonIndex = 0;
            _dungeonDef = RuinsDungeonCatalog.Get(0);
            _map = RuinsDungeonGenerator.Generate(_dungeonDef, GridWidth, GridHeight, TileSize, BoardX, BoardY);
            PlayerX = _map.StartWorldX;
            PlayerY = _map.StartWorldY;
            Health = MaxHealth;
            Energy = MaxEnergy;
            Potions = 1;
        }

        /// <summary>Gets the current screen.</summary>
        public RuinsScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the dungeon-clear menu.</summary>
        public UiMenu DungeonClearMenu { get; }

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

        /// <summary>Gets current energy.</summary>
        public float Energy { get; private set; } = MaxEnergy;

        /// <summary>Gets potion count.</summary>
        public int Potions { get; private set; } = 1;

        /// <summary>Gets current score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets best score this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets current round number (one-based).</summary>
        public int Wave { get; private set; } = 1;

        /// <summary>Gets total rounds in the current dungeon.</summary>
        public int TotalRounds => Math.Max(1, _dungeonDef.Rounds);

        /// <summary>Gets cleared rounds in the current dungeon.</summary>
        public int ClearedRounds => _clearedRounds;

        /// <summary>Gets zero-based dungeon index.</summary>
        public int DungeonIndex => _dungeonIndex;

        /// <summary>Gets one-based dungeon number.</summary>
        public int DungeonNumber => _dungeonIndex + 1;

        /// <summary>Gets the number of dungeons.</summary>
        public int DungeonCount => RuinsDungeonCatalog.Count;

        /// <summary>Gets the current dungeon definition.</summary>
        public RuinsDungeonDef Dungeon => _dungeonDef;

        /// <summary>Gets the generated map.</summary>
        public RuinsDungeonMap Map => _map;

        /// <summary>Gets whether an enemy round is currently locking a room.</summary>
        public bool RoundActive => _roundActive;

        /// <summary>Gets the locked active room, or null.</summary>
        public RuinsRoom ActiveRoom => _activeRoom;

        /// <summary>Gets whether the exit portal is open.</summary>
        public bool ExitOpen => _exitOpen;

        /// <summary>Gets exit portal world X.</summary>
        public float ExitX => _map.ExitWorldX;

        /// <summary>Gets exit portal world Y.</summary>
        public float ExitY => _map.ExitWorldY;

        /// <summary>Gets elapsed seconds.</summary>
        public float Elapsed { get; private set; }

        /// <summary>Gets remaining invulnerability seconds.</summary>
        public float InvulnerableSeconds => _invulnerable;

        /// <summary>Gets arena pillars for the current dungeon.</summary>
        public IReadOnlyList<RuinsObstacle> Obstacles => _map.Obstacles;

        /// <summary>Gets active enemies.</summary>
        public IReadOnlyList<RuinsEnemy> Enemies => _enemies;

        /// <summary>Gets active shots.</summary>
        public IReadOnlyList<RuinsShot> Shots => _shots;

        /// <summary>Gets active pickups.</summary>
        public IReadOnlyList<RuinsPickup> Pickups => _pickups;

        /// <summary>Gets destructible barrels and vases.</summary>
        public IReadOnlyList<RuinsBreakable> Breakables => _map.Breakables;

        /// <summary>Gets decorative sprites.</summary>
        public IReadOnlyList<RuinsDecor> Decorations => _map.Decorations;

        /// <summary>Gets pending portal spawns.</summary>
        public IReadOnlyList<RuinsPendingSpawn> PendingSpawns => _pendingSpawns;

        /// <summary>Gets the active boss, or null.</summary>
        public RuinsEnemy Boss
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

        /// <summary>Gets the effects layer.</summary>
        public RuinsEffects Effects => _effects;

        /// <summary>Gets the current banner text.</summary>
        public string BannerText => _bannerText;

        /// <summary>Gets remaining banner seconds.</summary>
        public float BannerTimer => _bannerTimer;

        /// <summary>Gets the last dungeon-clear score bonus.</summary>
        public int LastClearBonus => _lastClearBonus;

        /// <summary>Gets remaining hitstop seconds.</summary>
        public float HitstopRemaining => _hitstop;

        /// <summary>Gets current camera shake X offset.</summary>
        public float ShakeX => _shakeX;

        /// <summary>Gets current camera shake Y offset.</summary>
        public float ShakeY => _shakeY;

        /// <summary>Gets active screen-shake intensity.</summary>
        public float ShakeIntensity => _shakeIntensity;

        /// <summary>Gets pending sound cue names.</summary>
        public IReadOnlyList<string> SoundEvents => _soundEvents;

        /// <summary>Drains pending sound cues for the presenter.</summary>
        /// <returns>Snapshotted sound cue names.</returns>
        public List<string> DrainSoundEvents()
        {
            List<string> copy = new List<string>(_soundEvents);
            _soundEvents.Clear();
            return copy;
        }

        /// <summary>Starts a fresh run at dungeon one.</summary>
        public void StartGame()
        {
            Score = 0;
            Elapsed = 0f;
            _clearedRounds = 0;
            _lastClearBonus = 0;
            _dungeonIndex = 0;
            Health = MaxHealth;
            Potions = 1;
            Energy = MaxEnergy;
            StartDungeon(0, true);
            Screen = RuinsScreen.Playing;
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = RuinsScreen.Menu;
            MainMenu.Select(0);
            _effects.Clear();
            _enemies.Clear();
            _shots.Clear();
            _pickups.Clear();
            _pendingSpawns.Clear();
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

        /// <summary>Advances from the dungeon-clear screen into the next dungeon.</summary>
        public void AdvanceDungeon()
        {
            if (Screen != RuinsScreen.DungeonClear)
            {
                return;
            }

            int next = _dungeonIndex + 1;
            if (next >= RuinsDungeonCatalog.Count)
            {
                Screen = RuinsScreen.Victory;
                return;
            }

            Health = Math.Min(MaxHealth, Health + 1);
            StartDungeon(next, false);
            Screen = RuinsScreen.Playing;
            QueueSound("Accept-001");
        }

        /// <summary>Advances the simulation by one frame using the compatibility input signature.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="moveX">Horizontal input in [-1, 1].</param>
        /// <param name="moveY">Vertical input in [-1, 1].</param>
        public void Update(float deltaTime, float moveX, float moveY)
        {
            Update(deltaTime, new RuinsInput { MoveX = moveX, MoveY = moveY });
        }

        /// <summary>Advances the simulation by one frame.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="input">Frame input snapshot.</param>
        public void Update(float deltaTime, RuinsInput input)
        {
            if (Screen != RuinsScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            Elapsed += deltaTime;
            UpdateUiTimers(deltaTime);
            _effects.Update(deltaTime);
            if (_hitstop > 0f)
            {
                _hitstop = Math.Max(0f, _hitstop - deltaTime);
                return;
            }

            UpdatePendingSpawns(deltaTime);
            UpdatePlayer(deltaTime, input);
            if (Screen != RuinsScreen.Playing)
            {
                return;
            }

            UpdateEnemies(deltaTime);
            if (Screen != RuinsScreen.Playing)
            {
                return;
            }

            UpdateShots(deltaTime);
            if (Screen != RuinsScreen.Playing)
            {
                return;
            }

            UpdatePickups(deltaTime);
            UpdateBreakables(deltaTime);
            UpdateRoundFlow(deltaTime);
            UpdateAmbient(deltaTime);
        }

        /// <summary>Sets player state for deterministic tests.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="facingX">Facing X.</param>
        /// <param name="facingY">Facing Y.</param>
        internal void SetPlayerForTest(float x, float y, float facingX = 1f, float facingY = 0f)
        {
            PlayerX = x;
            PlayerY = y;
            _facingX = facingX;
            _facingY = facingY;
            _shotCooldown = 0f;
            _invulnerable = 0f;
            _velocityX = 0f;
            _velocityY = 0f;
        }

        /// <summary>Sets the wave/round counter for deterministic tests.</summary>
        /// <param name="wave">Wave number.</param>
        internal void SetWaveForTest(int wave)
        {
            Wave = Math.Max(1, wave);
            _clearedRounds = Wave - 1;
        }

        /// <summary>Forces the exit portal open for deterministic tests.</summary>
        internal void OpenExitForTest()
        {
            _exitOpen = true;
        }

        /// <summary>Loads a dungeon directly for deterministic tests.</summary>
        /// <param name="index">Zero-based dungeon index.</param>
        internal void LoadDungeonForTest(int index)
        {
            StartDungeon(index, true);
            Screen = RuinsScreen.Playing;
        }

        /// <summary>Starts a specific encounter directly for deterministic tests.</summary>
        /// <param name="roundIndex">Zero-based round index.</param>
        internal void StartRoundForTest(int roundIndex)
        {
            _clearedRounds = Math.Max(0, roundIndex);
            if (_clearedRounds >= TotalRounds)
            {
                _clearedRounds = TotalRounds - 1;
            }

            StartEncounter();
        }

        /// <summary>Clears enemies and pending spawns for deterministic tests.</summary>
        internal void ClearEnemiesForTest()
        {
            _enemies.Clear();
            _pendingSpawns.Clear();
        }

        /// <summary>Clears shots for deterministic tests.</summary>
        internal void ClearShotsForTest()
        {
            _shots.Clear();
        }

        /// <summary>Clears pickups for deterministic tests.</summary>
        internal void ClearPickupsForTest()
        {
            _pickups.Clear();
        }

        /// <summary>
        /// Starts the dungeon using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="newRun">The new run</param>
        private void StartDungeon(int index, bool newRun)
        {
            _dungeonIndex = Math.Max(0, Math.Min(RuinsDungeonCatalog.Count - 1, index));
            _dungeonDef = RuinsDungeonCatalog.Get(_dungeonIndex);
            _map = RuinsDungeonGenerator.Generate(_dungeonDef, GridWidth, GridHeight, TileSize, BoardX, BoardY);
            _enemies.Clear();
            _shots.Clear();
            _pickups.Clear();
            _pendingSpawns.Clear();
            _effects.Clear();
            _random = new RuinsRandom(_dungeonDef.Seed ^ 0xC0FFEE01u);
            _nextEnemyId = 1;
            _clearedRounds = 0;
            _roundActive = false;
            _activeRoom = null;
            _exitOpen = false;
            _exitNoticeTimer = 0f;
            _hitstop = 0f;
            _shakeTime = 0f;
            _shakeIntensity = 0f;
            _shakeX = 0f;
            _shakeY = 0f;
            _bannerText = _dungeonDef.IntroText;
            _bannerTimer = 2.4f;
            Wave = 1;
            PlayerX = _map.StartWorldX;
            PlayerY = _map.StartWorldY;
            _velocityX = 0f;
            _velocityY = 0f;
            _facingX = 1f;
            _facingY = 0f;
            _invulnerable = 1.1f;
            ResetPlayerCombatState();
            if (newRun)
            {
                Health = MaxHealth;
                Energy = MaxEnergy;
                Potions = 1;
            }
            else
            {
                Energy = MaxEnergy;
            }

            QueueSound("Portal-001");
        }

        /// <summary>
        /// Updates the ui timers using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateUiTimers(float deltaTime)
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer = Math.Max(0f, _bannerTimer - deltaTime);
            }

            if (_exitNoticeTimer > 0f)
            {
                _exitNoticeTimer = Math.Max(0f, _exitNoticeTimer - deltaTime);
            }

            if (_shakeTime > 0f)
            {
                _shakeTime -= deltaTime;
                float factor = _shakeDuration > 0f ? Math.Max(0f, _shakeTime / _shakeDuration) : 0f;
                float amp = _shakeIntensity * factor;
                _shakeState = _shakeState * 1664525u + 1013904223u;
                float rx = ((_shakeState & 0xFFFFu) / 65535f) * 2f - 1f;
                _shakeState = _shakeState * 1664525u + 1013904223u;
                float ry = ((_shakeState & 0xFFFFu) / 65535f) * 2f - 1f;
                _shakeX = rx * amp;
                _shakeY = ry * amp * 0.65f;
                if (_shakeTime <= 0f)
                {
                    _shakeIntensity = 0f;
                    _shakeX = 0f;
                    _shakeY = 0f;
                }
            }
            else
            {
                _shakeX = 0f;
                _shakeY = 0f;
            }
        }

        /// <summary>
        /// Updates the ambient using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateAmbient(float deltaTime)
        {
            _ambientTimer -= deltaTime;
            if (_ambientTimer > 0f)
            {
                return;
            }

            _ambientTimer = 0.14f;
            float x = BoardX + NextRandomFloat() * (GridWidth * TileSize);
            float y = BoardY + NextRandomFloat() * (GridHeight * TileSize);
            if (_map.IsFloorWorld(x, y))
            {
                _effects.AmbientMote(x, y, _dungeonDef.Accent);
            }

            if (_exitOpen)
            {
                _effects.PortalSparkle(_map.ExitWorldX, _map.ExitWorldY, new Color(255, 228, 146, 255), 0.35f);
            }
        }

        /// <summary>
        /// Updates the round flow using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateRoundFlow(float deltaTime)
        {
            if (_roundActive)
            {
                if (_pendingSpawns.Count == 0 && CountAliveEnemies() == 0)
                {
                    ClearEncounter();
                }

                return;
            }

            if (_clearedRounds < TotalRounds && _clearedRounds < _map.EncounterRooms.Count)
            {
                RuinsRoom nextRoom = _map.EncounterRooms[_clearedRounds];
                if (nextRoom.Contains(PlayerX, PlayerY))
                {
                    StartEncounter();
                    return;
                }
            }

            float dx = PlayerX - _map.ExitWorldX;
            float dy = PlayerY - _map.ExitWorldY;
            bool touchingExit = dx * dx + dy * dy <= 34f * 34f;
            if (!touchingExit)
            {
                return;
            }

            if (_exitOpen)
            {
                CompleteDungeon();
                return;
            }

            if (_exitNoticeTimer <= 0f)
            {
                _exitNoticeTimer = 2.0f;
                _bannerText = "THE PORTAL IS SEALED - CLEAR ROUNDS " + _clearedRounds + "/" + TotalRounds;
                _bannerTimer = 1.6f;
                QueueSound("Cancel-001");
            }
        }

        /// <summary>
        /// Counts the alive enemies
        /// </summary>
        /// <returns>The count</returns>
        private int CountAliveEnemies()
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

        /// <summary>
        /// Completes the dungeon
        /// </summary>
        private void CompleteDungeon()
        {
            int bonus = 150 + _dungeonDef.Number * 60;
            _lastClearBonus = bonus;
            Score += bonus;
            if (Score > BestScore)
            {
                BestScore = Score;
            }

            _effects.Shockwave(_map.ExitWorldX, _map.ExitWorldY, 90f, _dungeonDef.Accent);
            _effects.PortalSparkle(_map.ExitWorldX, _map.ExitWorldY, new Color(255, 232, 156, 255), 2.5f);
            QueueSound("Portal-001");
            if (_dungeonIndex >= RuinsDungeonCatalog.Count - 1)
            {
                Screen = RuinsScreen.Victory;
                VictoryMenu.Select(0);
            }
            else
            {
                Screen = RuinsScreen.DungeonClear;
                DungeonClearMenu.Select(0);
            }
        }

        /// <summary>
        /// Queues the sound using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        private void QueueSound(string name)
        {
            if (!string.IsNullOrEmpty(name))
            {
                _soundEvents.Add(name);
            }
        }

        /// <summary>
        /// Nexts the random float
        /// </summary>
        /// <returns>The float</returns>
        private float NextRandomFloat()
        {
            _random = new RuinsRandom(_random.Next() ^ 0x9E3779B9u);
            return (_random.Next() & 0x00FFFFFFu) / 16777215f;
        }

        /// <summary>
        /// Nexts the random u int
        /// </summary>
        /// <returns>The uint</returns>
        private uint NextRandomUInt()
        {
            return _random.Next();
        }

        /// <summary>
        /// Adds the score using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        private void AddScore(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Score += amount;
            if (Score > BestScore)
            {
                BestScore = Score;
            }
        }

        /// <summary>
        /// Shakes the intensity
        /// </summary>
        /// <param name="intensity">The intensity</param>
        /// <param name="duration">The duration</param>
        private void Shake(float intensity, float duration)
        {
            if (intensity <= 0f || duration <= 0f)
            {
                return;
            }

            if (intensity >= _shakeIntensity || _shakeTime <= 0f)
            {
                _shakeIntensity = intensity;
                _shakeTime = duration;
                _shakeDuration = duration;
            }
        }

        /// <summary>
        /// Triggers the hitstop using the specified duration
        /// </summary>
        /// <param name="duration">The duration</param>
        private void TriggerHitstop(float duration)
        {
            if (duration > _hitstop)
            {
                _hitstop = duration;
            }
        }

        /// <summary>Tests whether a circle at a position collides with walls/obstacles.</summary>
        /// <param name="x">Center X.</param>
        /// <param name="y">Center Y.</param>
        /// <param name="radius">Circle radius.</param>
        /// <param name="includeObstacles">Whether ruin pillars block.</param>
        /// <returns>True when colliding.</returns>
        public bool IsColliding(float x, float y, float radius, bool includeObstacles = true)
        {
            float minX = x - radius;
            float maxX = x + radius;
            float minY = y - radius;
            float maxY = y + radius;
            int cellMinX = (int) Math.Floor((minX - BoardX) / TileSize);
            int cellMaxX = (int) Math.Floor((maxX - BoardX) / TileSize);
            int cellMinY = (int) Math.Floor((minY - BoardY) / TileSize);
            int cellMaxY = (int) Math.Floor((maxY - BoardY) / TileSize);
            for (int cy = cellMinY; cy <= cellMaxY; cy++)
            {
                for (int cx = cellMinX; cx <= cellMaxX; cx++)
                {
                    if (!_map.IsWall(cx, cy))
                    {
                        continue;
                    }

                    float rx = BoardX + cx * TileSize;
                    float ry = BoardY + cy * TileSize;
                    if (CircleIntersectsRect(x, y, radius, rx, ry, TileSize, TileSize))
                    {
                        return true;
                    }
                }
            }

            if (includeObstacles)
            {
                for (int i = 0; i < _map.Obstacles.Count; i++)
                {
                    RuinsObstacle obstacle = _map.Obstacles[i];
                    if (CircleIntersectsRect(x, y, radius, obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Moves a circle with wall sliding, sub-stepping and optional room lock.</summary>
        /// <param name="x">Position X (updated).</param>
        /// <param name="y">Position Y (updated).</param>
        /// <param name="dx">Delta X.</param>
        /// <param name="dy">Delta Y.</param>
        /// <param name="radius">Circle radius.</param>
        /// <param name="includeObstacles">Whether obstacles block.</param>
        /// <param name="clampRoom">Optional room lock.</param>
        public void MoveCircle(ref float x, ref float y, float dx, float dy, float radius, bool includeObstacles,
            RuinsRoom clampRoom)
        {
            float maxStep = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (maxStep <= 0.0001f)
            {
                return;
            }

            int steps = Math.Max(1, (int) Math.Ceiling(maxStep / 7f));
            float stepX = dx / steps;
            float stepY = dy / steps;
            for (int i = 0; i < steps; i++)
            {
                float nx = x + stepX;
                float ny = y + stepY;
                if (clampRoom != null)
                {
                    nx = BeatClamp(nx, clampRoom.WorldX + radius + 2f, clampRoom.WorldRight - radius - 2f);
                    ny = BeatClamp(ny, clampRoom.WorldY + radius + 2f, clampRoom.WorldBottom - radius - 2f);
                }

                if (stepX != 0f && !IsColliding(nx, y, radius, includeObstacles))
                {
                    x = nx;
                }

                if (stepY != 0f && !IsColliding(x, ny, radius, includeObstacles))
                {
                    y = ny;
                }
            }
        }

        /// <summary>
        /// Circles the intersects rect using the specified cx
        /// </summary>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <param name="rx">The rx</param>
        /// <param name="ry">The ry</param>
        /// <param name="rw">The rw</param>
        /// <param name="rh">The rh</param>
        /// <returns>The bool</returns>
        private static bool CircleIntersectsRect(float cx, float cy, float radius, float rx, float ry, float rw, float rh)
        {
            float nearestX = Math.Max(rx, Math.Min(cx, rx + rw));
            float nearestY = Math.Max(ry, Math.Min(cy, ry + rh));
            float dx = cx - nearestX;
            float dy = cy - nearestY;
            return dx * dx + dy * dy < radius * radius;
        }

        /// <summary>
        /// Beats the clamp using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        private static float BeatClamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }
    }
}
