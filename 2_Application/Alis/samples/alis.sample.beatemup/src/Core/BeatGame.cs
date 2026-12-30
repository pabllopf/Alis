// --------------------------------------------------------------------------
//  File:BeatGame.cs
//  Alis: NEON RAMPAGE - core game flow, level loading, arena orchestration
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>One queued audio cue drained by the presentation layer.</summary>
    public struct SoundCue
    {
        /// <summary>Clip id.</summary>
        public string Id;

        /// <summary>Extra linear gain.</summary>
        public float Gain;
    }

    /// <summary>Pending delayed enemy spawn.</summary>
    public sealed class PendingSpawn
    {
        /// <summary>Enemy archetype.</summary>
        public EnemyKind Kind;

        /// <summary>World X.</summary>
        public float X;

        /// <summary>World Y.</summary>
        public float Y;

        /// <summary>Remaining delay.</summary>
        public float Delay;

        /// <summary>Spawn side (-1 left, +1 right).</summary>
        public int Side;
    }

    /// <summary>
    ///     Complete beat 'em up simulation. Split into partial files for flow, player controls,
    ///     AI, combat resolution, arena progression and menu logic.
    /// </summary>
    public sealed partial class BeatGame
    {
        /// <summary>
        /// The enemy
        /// </summary>
        private readonly List<Enemy> _enemies = new List<Enemy>();
        /// <summary>
        /// The prop
        /// </summary>
        private readonly List<Prop> _props = new List<Prop>();
        /// <summary>
        /// The pickup
        /// </summary>
        private readonly List<Pickup> _pickups = new List<Pickup>();
        /// <summary>
        /// The pending spawn
        /// </summary>
        private readonly List<PendingSpawn> _pendingSpawns = new List<PendingSpawn>();
        /// <summary>
        /// The sound cue
        /// </summary>
        private readonly List<SoundCue> _pendingSounds = new List<SoundCue>();
        /// <summary>
        /// The banner timer
        /// </summary>
        private float _bannerTimer;
        /// <summary>
        /// The empty
        /// </summary>
        private string _bannerText = string.Empty;
        /// <summary>
        /// The go prompt timer
        /// </summary>
        private float _goPromptTimer;
        /// <summary>
        /// The wave delay timer
        /// </summary>
        private float _waveDelayTimer;
        /// <summary>
        /// The ambient timer
        /// </summary>
        private float _ambientTimer;
        /// <summary>
        /// The ambient index
        /// </summary>
        private int _ambientIndex;
        /// <summary>
        /// The ai rng
        /// </summary>
        private uint _aiRng = 0xA1B2C3D4u;
        /// <summary>
        /// The pending game over
        /// </summary>
        private bool _pendingGameOver;
        /// <summary>
        /// The game over delay
        /// </summary>
        private float _gameOverDelay;
        /// <summary>
        /// The boss intro active
        /// </summary>
        private bool _bossIntroActive;
        /// <summary>
        /// The victory triggered
        /// </summary>
        private bool _victoryTriggered;

        /// <summary>Initializes menus, preferences, effects and the first zone preview.</summary>
        public BeatGame()
        {
            Settings = new BeatSettings();
            Player = new Player();
            Effects = new EffectsSystem(BeatConfig.MaxParticles);
            Camera = new CameraController();
            Combo = new ComboSystem();
            Hitstop = new HitstopSystem();
            Coordinator = new EnemyCoordinator(this);
            Screen = BeatScreen.Title;
            CurrentLevelIndex = 0;
            CurrentLevel = LevelCatalog.Get(0);
            BuildMenus();
            Player.ResetForRun();
            Player.PlaceAt(140f, BeatConfig.LaneCenter + 18f);
        }

        /// <summary>Gets audio and input settings.</summary>
        public BeatSettings Settings { get; }

        /// <summary>Gets the active screen.</summary>
        public BeatScreen Screen { get; private set; }

        /// <summary>Gets the controlled player.</summary>
        public Player Player { get; }

        /// <summary>Gets active enemies.</summary>
        public IReadOnlyList<Enemy> Enemies => _enemies;

        /// <summary>Gets level props.</summary>
        public IReadOnlyList<Prop> Props => _props;

        /// <summary>Gets collectible pickups.</summary>
        public IReadOnlyList<Pickup> Pickups => _pickups;

        /// <summary>Gets the particle and floating text system.</summary>
        public EffectsSystem Effects { get; }

        /// <summary>Gets the camera controller.</summary>
        public CameraController Camera { get; }

        /// <summary>Gets combo state.</summary>
        public ComboSystem Combo { get; }

        /// <summary>Gets hitstop state.</summary>
        public HitstopSystem Hitstop { get; }

        /// <summary>Gets enemy coordination helpers.</summary>
        public EnemyCoordinator Coordinator { get; }

        /// <summary>Gets or sets the current zone index (zero based).</summary>
        public int CurrentLevelIndex { get; private set; }

        /// <summary>Gets the current zone definition.</summary>
        public LevelDef CurrentLevel { get; private set; }

        /// <summary>Gets total score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets the best chain performed during this run.</summary>
        public int BestCombo => Combo.BestHits;

        /// <summary>Gets defeated enemy count.</summary>
        public int DefeatedEnemies { get; private set; }

        /// <summary>Gets elapsed gameplay seconds for this run.</summary>
        public float RunTime { get; private set; }

        /// <summary>Gets the number of collision/hit resolutions performed this frame.</summary>
        public int LastFrameHitCount { get; private set; }

        /// <summary>Gets total successful player hits during the run.</summary>
        public int TotalHits { get; private set; }

        /// <summary>Gets or sets whether the debug overlay is visible.</summary>
        public bool DebugEnabled { get; set; }

        /// <summary>Gets whether an arena is currently locking progression.</summary>
        public bool ArenaActive { get; private set; }

        /// <summary>Gets the active arena index (or -1 before the first).</summary>
        public int CurrentArenaIndex { get; private set; } = -1;

        /// <summary>Gets the active wave index within the arena.</summary>
        public int CurrentWaveIndex { get; private set; }

        /// <summary>Gets remaining enemies and pending spawns in the active arena.</summary>
        public int RemainingEnemies
        {
            get
            {
                int count = _pendingSpawns.Count;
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

        /// <summary>Gets active arena definition, if any.</summary>
        public ArenaDef ActiveArena
        {
            get
            {
                return ArenaActive && CurrentArenaIndex >= 0 && CurrentArenaIndex < CurrentLevel.Arenas.Count
                    ? CurrentLevel.Arenas[CurrentArenaIndex]
                    : null;
            }
        }

        /// <summary>Gets the active boss, if any.</summary>
        public Boss ActiveBoss
        {
            get
            {
                for (int i = 0; i < _enemies.Count; i++)
                {
                    if (_enemies[i] is Boss boss && boss.IsAlive)
                    {
                        return boss;
                    }
                }

                return null;
            }
        }

        /// <summary>Gets the current banner text.</summary>
        public string BannerText => _bannerText;

        /// <summary>Gets remaining banner seconds.</summary>
        public float BannerTimer => _bannerTimer;

        /// <summary>Gets remaining "GO" prompt seconds.</summary>
        public float GoPromptTimer => _goPromptTimer;

        /// <summary>Gets whether the boss intro banner is active.</summary>
        public bool BossIntroActive => _bossIntroActive;

        /// <summary>Gets whether the game requested application exit.</summary>
        public bool ExitRequested { get; private set; }

        /// <summary>Gets max camera X allowed by the current level width.</summary>
        public float MaxCameraX => Math.Max(0f, CurrentLevel.Width - BeatConfig.DesignWidth);

        /// <summary>Consumes queued sound cues for the presenter.</summary>
        /// <returns>Snapshot list of sound cues.</returns>
        public List<SoundCue> DrainSoundCues()
        {
            List<SoundCue> copy = new List<SoundCue>(_pendingSounds);
            _pendingSounds.Clear();
            return copy;
        }

        /// <summary>Advances the game by one frame when playing.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="input">Input snapshot.</param>
        public void Update(float deltaTime, PlayerInput input)
        {
            if (Screen != BeatScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            UpdatePlaying(deltaTime, input);
        }

        /// <summary>Toggles debug overlay visibility.</summary>
        public void ToggleDebug()
        {
            DebugEnabled = !DebugEnabled;
        }

        /// <summary>Pauses gameplay when currently playing.</summary>
        public void Pause()
        {
            if (Screen == BeatScreen.Playing)
            {
                Screen = BeatScreen.Paused;
                if (PauseMenu.Count > 0)
                {
                    PauseMenu.Select(0);
                }
            }
        }

        /// <summary>Resumes gameplay when paused.</summary>
        public void Resume()
        {
            if (Screen == BeatScreen.Paused)
            {
                Screen = BeatScreen.Playing;
            }
        }

        /// <summary>Starts a fresh run from zone 1.</summary>
        public void StartNewRun()
        {
            Score = 0;
            DefeatedEnemies = 0;
            RunTime = 0f;
            TotalHits = 0;
            LastFrameHitCount = 0;
            _pendingGameOver = false;
            _gameOverDelay = 0f;
            _victoryTriggered = false;
            Player.ResetForRun();
            Combo.ResetRun();
            Hitstop.Reset();
            Effects.Clear();
            CurrentLevelIndex = 0;
            LoadLevel(0, true);
            Screen = BeatScreen.Playing;
        }

        /// <summary>Restarts the current zone preserving score and lives.</summary>
        public void RestartCurrentLevel()
        {
            Player.Health = Player.MaxHealth;
            Player.Energy = Player.MaxEnergy;
            Player.AwaitingRespawn = false;
            Player.RespawnTimer = 0f;
            Player.State = FighterState.Neutral;
            _pendingGameOver = false;
            Hitstop.Reset();
            Effects.Clear();
            LoadLevel(CurrentLevelIndex, false);
            Screen = BeatScreen.Playing;
        }

        /// <summary>Advances from the level-complete screen to the next zone.</summary>
        public void AdvanceToNextLevel()
        {
            if (Screen != BeatScreen.LevelComplete)
            {
                return;
            }

            int next = CurrentLevelIndex + 1;
            if (next >= LevelCatalog.All.Count)
            {
                Screen = BeatScreen.Victory;
                return;
            }

            CurrentLevelIndex = next;
            LoadLevel(CurrentLevelIndex, false);
            Screen = BeatScreen.Playing;
        }

        /// <summary>Returns to the title screen.</summary>
        public void ReturnToTitle()
        {
            Screen = BeatScreen.Title;
            if (TitleMenu.Count > 0)
            {
                TitleMenu.Select(0);
            }

            ClearTransientState();
        }

        /// <summary>Sets whether exit has been requested by menu logic.</summary>
        internal void MarkExitRequested()
        {
            ExitRequested = true;
        }

        /// <summary>Gets active world X bounds for combatants.</summary>
        /// <param name="minX">Receives left bound.</param>
        /// <param name="maxX">Receives right bound.</param>
        public void GetWorldBounds(out float minX, out float maxX)
        {
            ArenaDef arena = ActiveArena;
            if (arena != null)
            {
                minX = arena.LockMinX;
                maxX = arena.LockMaxX;
            }
            else
            {
                minX = BeatConfig.StageLeft;
                maxX = Math.Max(BeatConfig.StageLeft + 100f, CurrentLevel.Width - BeatConfig.StageRightMargin);
            }
        }

        /// <summary>Clamps a point to the playable lane and current arena bounds.</summary>
        /// <param name="x">X coordinate.</param>
        /// <param name="y">Depth coordinate.</param>
        public void ClampToPlayable(ref float x, ref float y)
        {
            GetWorldBounds(out float minX, out float maxX);
            x = BeatGeometry.Clamp(x, minX, maxX);
            y = BeatGeometry.Clamp(y, BeatConfig.LaneTop, BeatConfig.LaneBottom);
        }

        /// <summary>Clamps a fighter to stage bounds.</summary>
        /// <param name="fighter">Fighter to clamp.</param>
        public void ClampFighter(Fighter fighter)
        {
            float x = fighter.X;
            float y = fighter.Y;
            ClampToPlayable(ref x, ref y);
            fighter.X = x;
            fighter.Y = y;
        }

        /// <summary>Enqueues a sound cue with optional gain.</summary>
        /// <param name="clipId">Clip identifier.</param>
        /// <param name="gain">Gain scale in 0..1.</param>
        internal void EnqueueSound(string clipId, float gain = 1f)
        {
            if (!string.IsNullOrEmpty(clipId))
            {
                _pendingSounds.Add(new SoundCue { Id = clipId, Gain = gain });
            }
        }

        /// <summary>
        /// Loads the level using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="newRun">The new run</param>
        private void LoadLevel(int index, bool newRun)
        {
            CurrentLevelIndex = Math.Max(0, Math.Min(LevelCatalog.All.Count - 1, index));
            CurrentLevel = LevelCatalog.Get(CurrentLevelIndex);
            _enemies.Clear();
            _props.Clear();
            _pickups.Clear();
            _pendingSpawns.Clear();
            CurrentArenaIndex = -1;
            ArenaActive = false;
            CurrentWaveIndex = 0;
            _waveDelayTimer = 0f;
            _waveWaiting = false;
            _goPromptTimer = 0f;
            _bossIntroActive = false;
            _gameOverDelay = 0f;
            _pendingGameOver = false;
            _victoryTriggered = false;
            _bannerText = CurrentLevel.IntroLine;
            _bannerTimer = 2.4f;
            _ambientTimer = 0f;
            _ambientIndex = 0;
            _pendingSounds.Clear();

            Camera.Reset(0f, MaxCameraX);
            Camera.MinX = 0f;
            Camera.MaxX = MaxCameraX;

            Player.HeldProp = null;
            Player.AwaitingRespawn = false;
            Player.RespawnTimer = 0f;
            Player.InvulnerableTimer = 1.1f;
            if (newRun)
            {
                Player.Health = Player.MaxHealth;
                Player.Energy = Player.MaxEnergy;
            }
            else
            {
                Player.Health = Math.Min(Player.MaxHealth, Player.Health + 30f);
                Player.Energy = Math.Min(Player.MaxEnergy, Player.Energy + 30f);
            }

            Player.PlaceAt(140f, BeatConfig.LaneCenter + 20f, 1);
            SpawnProps();
            Combo.Reset();
            Hitstop.Reset();
            Effects.Clear();
        }

        /// <summary>
        /// Spawns the props
        /// </summary>
        private void SpawnProps()
        {
            for (int i = 0; i < CurrentLevel.Props.Count; i++)
            {
                PropDef def = CurrentLevel.Props[i];
                Prop prop = new Prop(def.Type, def.X, def.Y)
                {
                    DropPickup = def.Drop,
                    ScoreValue = def.Type == PropType.Barrel ? 80 : 50
                };
                _props.Add(prop);
            }
        }

        /// <summary>
        /// Updates the playing using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        /// <param name="input">The input</param>
        private void UpdatePlaying(float deltaTime, PlayerInput input)
        {
            RunTime += deltaTime;
            LastFrameHitCount = 0;
            UpdateBannerTimers(deltaTime);
            Effects.Update(deltaTime);
            Combo.Update(deltaTime);
            Hitstop.Update(deltaTime);

            if (Hitstop.IsActive)
            {
                Camera.Update(deltaTime, Player.X, Player.Y);
                return;
            }

            if (_pendingGameOver)
            {
                UpdatePendingGameOver(deltaTime);
                return;
            }

            UpdatePlayer(deltaTime, input);
            if (Player.AwaitingRespawn)
            {
                UpdateRespawn(deltaTime);
                UpdateAmbient(deltaTime);
                Camera.Update(deltaTime, Player.X, Player.Y);
                return;
            }

            UpdateEnemies(deltaTime);
            UpdateProps(deltaTime);
            UpdatePickups(deltaTime);
            ResolveCombat(deltaTime);
            UpdateGrabState(deltaTime);
            UpdateArenaProgress(deltaTime);
            if (Screen != BeatScreen.Playing)
            {
                return;
            }

            if (Player.State == FighterState.Dead && !Player.AwaitingRespawn && !_pendingGameOver)
            {
                HandlePlayerDeath();
            }

            ClampFighter(Player);
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].IsAlive)
                {
                    ClampFighter(_enemies[i]);
                }
            }

            Coordinator.UpdateSeparation(deltaTime);
            UpdateAmbient(deltaTime);
            Camera.Update(deltaTime, Player.X, Player.Y);
        }

        /// <summary>
        /// Updates the banner timers using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateBannerTimers(float deltaTime)
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer = Math.Max(0f, _bannerTimer - deltaTime);
            }

            if (_goPromptTimer > 0f)
            {
                _goPromptTimer = Math.Max(0f, _goPromptTimer - deltaTime);
            }
        }

        /// <summary>
        /// Updates the ambient using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateAmbient(float deltaTime)
        {
            _ambientTimer -= deltaTime;
            if (_ambientTimer > 0f || CurrentLevel.Ambient.Count == 0)
            {
                return;
            }

            _ambientTimer = 0.18f;
            for (int i = 0; i < CurrentLevel.Ambient.Count; i++)
            {
                AmbientDef ambient = CurrentLevel.Ambient[(_ambientIndex + i) % CurrentLevel.Ambient.Count];
                if (ambient.X >= Camera.X - 40f && ambient.X <= Camera.X + BeatConfig.DesignWidth + 40f)
                {
                    Effects.EmitAmbient(ambient.X, ambient.Y, ambient.Color, ambient.Angle);
                    _ambientIndex = (_ambientIndex + i + 1) % CurrentLevel.Ambient.Count;
                    return;
                }
            }
        }

        /// <summary>
        /// Updates the pending game over using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePendingGameOver(float deltaTime)
        {
            _gameOverDelay -= deltaTime;
            Effects.Update(deltaTime);
            Camera.Update(deltaTime, Player.X, Player.Y);
            if (_gameOverDelay <= 0f)
            {
                _pendingGameOver = false;
                Screen = BeatScreen.GameOver;
                if (GameOverMenu.Count > 0)
                {
                    GameOverMenu.Select(0);
                }
            }
        }

        /// <summary>
        /// Handles the player death
        /// </summary>
        private void HandlePlayerDeath()
        {
            Player.Lives = Math.Max(0, Player.Lives - 1);
            EnqueueSound("sfx_death", 0.9f);
            Combo.Reset();
            if (Player.Lives > 0)
            {
                Player.AwaitingRespawn = true;
                Player.RespawnTimer = 1.6f;
                ReleaseHeldProp(false);
                return;
            }

            _pendingGameOver = true;
            _gameOverDelay = 1.5f;
        }

        /// <summary>
        /// Updates the respawn using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateRespawn(float deltaTime)
        {
            Player.RespawnTimer -= deltaTime;
            if (Player.RespawnTimer > 0f)
            {
                return;
            }

            Player.AwaitingRespawn = false;
            Player.Health = Player.MaxHealth;
            Player.Energy = Math.Min(Player.MaxEnergy, 40f);
            ArenaDef arena = ActiveArena;
            float respawnX = arena != null ? arena.LockMinX + 120f : Camera.X + 140f;
            Player.PlaceAt(respawnX, BeatConfig.LaneCenter + 10f, 1);
            Player.InvulnerableTimer = BeatConfig.RespawnInvulnerability;
            Player.HitFlashTimer = 0f;
            _bannerText = "RYAN IS BACK!";
            _bannerTimer = 1.4f;
        }

        /// <summary>
        /// Clears the transient state
        /// </summary>
        private void ClearTransientState()
        {
            _pendingGameOver = false;
            _pendingSpawns.Clear();
            _pendingSounds.Clear();
            _pendingGameOver = false;
            _bossIntroActive = false;
            Hitstop.Reset();
            Combo.Reset();
            Player.AwaitingRespawn = false;
            Player.RespawnTimer = 0f;
        }

        /// <summary>Gets arena progress label for HUD.</summary>
        /// <returns>Short zone/arena text.</returns>
        public string GetZoneLabel()
        {
            return "ZONE " + CurrentLevel.Number + "/" + LevelCatalog.All.Count + "  " + CurrentLevel.Name;
        }
    }
}
