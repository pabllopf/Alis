// --------------------------------------------------------------------------
//  File:RopeGame.Play.cs
//  Alis: ROPEBOUND - Physics Adventure - level flow, fixed physics and player interaction
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    /// The rope game class
    /// </summary>
    public sealed partial class RopeGame
    {
        /// <summary>
        /// The hash set
        /// </summary>
        private readonly HashSet<int> _reportedBrokenRopes = new HashSet<int>();
        /// <summary>
        /// The level
        /// </summary>
        private LevelRuntime _level;
        /// <summary>
        /// The player body
        /// </summary>
        private PhysicsBody _playerBody;
        /// <summary>
        /// The grab
        /// </summary>
        private GrabSystem _grab;
        /// <summary>
        /// The player
        /// </summary>
        private PlayerController _player;
        /// <summary>
        /// The level time
        /// </summary>
        private float _levelTime;
        /// <summary>
        /// The attempts
        /// </summary>
        private int _attempts;
        /// <summary>
        /// The rope grabs
        /// </summary>
        private int _ropeGrabs;
        /// <summary>
        /// The pushes
        /// </summary>
        private int _pushes;
        /// <summary>
        /// The deaths
        /// </summary>
        private int _deaths;
        /// <summary>
        /// The accumulator
        /// </summary>
        private float _accumulator;
        /// <summary>
        /// The interpolation alpha
        /// </summary>
        private float _interpolationAlpha;
        /// <summary>
        /// The respawn timer
        /// </summary>
        private float _respawnTimer;
        /// <summary>
        /// The death handled
        /// </summary>
        private bool _deathHandled;
        /// <summary>
        /// The puzzle banner shown
        /// </summary>
        private bool _puzzleBannerShown;
        /// <summary>
        /// The move
        /// </summary>
        private float _moveX;
        /// <summary>
        /// The move
        /// </summary>
        private float _moveY;
        /// <summary>
        /// The run held
        /// </summary>
        private bool _runHeld;
        /// <summary>
        /// The empty
        /// </summary>
        private string _interactionPrompt = string.Empty;
        /// <summary>
        /// The has grip candidate
        /// </summary>
        private bool _hasGripCandidate;
        /// <summary>
        /// The grip candidate point
        /// </summary>
        private Vector2F _gripCandidatePoint;
        /// <summary>
        /// The has push candidate
        /// </summary>
        private bool _hasPushCandidate;
        /// <summary>
        /// The push candidate
        /// </summary>
        private PhysicsBody _pushCandidate;
        /// <summary>
        /// The nearby anchor
        /// </summary>
        private AnchorPoint _nearbyAnchor;
        /// <summary>
        /// The rope creak cooldown
        /// </summary>
        private float _ropeCreakCooldown;
        /// <summary>
        /// The pulley sound cooldown
        /// </summary>
        private float _pulleySoundCooldown;
        /// <summary>
        /// The climb sound timer
        /// </summary>
        private float _climbSoundTimer;

        /// <summary>Gets current loaded level runtime, or null.</summary>
        public LevelRuntime CurrentLevel => _level;

        /// <summary>Gets current level index, or -1.</summary>
        public int CurrentLevelIndex => _level != null ? _level.Index : -1;

        /// <summary>Gets elapsed level time in seconds.</summary>
        public float LevelTime => _levelTime;

        /// <summary>Gets current attempt count.</summary>
        public int Attempts => _attempts;

        /// <summary>Gets successful rope grabs in current level.</summary>
        public int RopeGrabs => _ropeGrabs;

        /// <summary>Gets push interactions in current level.</summary>
        public int Pushes => _pushes;

        /// <summary>Gets deaths in current level.</summary>
        public int Deaths => _deaths;

        /// <summary>Gets whether current puzzle is marked solved.</summary>
        public bool PuzzleSolved => _level != null && _level.PuzzleSolved;

        /// <summary>Gets interpolation alpha for render positions.</summary>
        public float InterpolationAlpha => _interpolationAlpha;

        /// <summary>Gets player controller, or null in lab/menus.</summary>
        public PlayerController Player => _player;

        /// <summary>Gets player physics body, or null.</summary>
        public PhysicsBody PlayerBody => _playerBody;

        /// <summary>Gets grab system, or null.</summary>
        public GrabSystem Grab => _grab;

        /// <summary>Gets whether next campaign level exists.</summary>
        public bool HasNextLevel => _levelManager.HasNext;

        /// <summary>Gets interaction prompt shown by HUD.</summary>
        public string InteractionPrompt => _interactionPrompt;

        /// <summary>Gets whether a rope grip candidate is nearby.</summary>
        public bool HasGripCandidate => _hasGripCandidate;

        /// <summary>Gets grip candidate world point.</summary>
        public Vector2F GripCandidatePoint => _gripCandidatePoint;

        /// <summary>Gets whether a push candidate is nearby.</summary>
        public bool HasPushCandidate => _hasPushCandidate;

        /// <summary>Gets push candidate body, or null.</summary>
        public PhysicsBody PushCandidate => _pushCandidate;

        /// <summary>Gets nearby interactive anchor, or null.</summary>
        public AnchorPoint NearbyAnchor => _nearbyAnchor;

        /// <summary>Gets respawn countdown while dead.</summary>
        public float RespawnTimer => _respawnTimer;

        /// <summary>Sets movement input axes.</summary>
        public void SetMoveInput(float x, float y)
        {
            _moveX = Vec.Clamp(x, -1f, 1f);
            _moveY = Vec.Clamp(y, -1f, 1f);
        }

        /// <summary>Sets run held state.</summary>
        public void SetRunHeld(bool run)
        {
            _runHeld = run;
        }

        /// <summary>Queues a jump request.</summary>
        public void RequestJump()
        {
            if (_player != null && _screen == RopeScreen.Playing)
            {
                _player.RequestJump();
            }
        }

        /// <summary>Clears input/interaction state.</summary>
        private void ReleaseInputState()
        {
            _moveX = 0f;
            _moveY = 0f;
            _runHeld = false;
            _interactionPrompt = string.Empty;
            _hasGripCandidate = false;
            _hasPushCandidate = false;
            _pushCandidate = null;
            _nearbyAnchor = null;
            if (_player != null)
            {
                _player.JumpBufferTimer = 0f;
            }
        }

        /// <summary>Starts a campaign level from attempt one.</summary>
        public void StartLevel(int index)
        {
            StartLevelInternal(index, 1);
        }

        /// <summary>Restarts current level, counting a new attempt.</summary>
        public void RestartLevel()
        {
            if (_level == null)
            {
                return;
            }

            int nextAttempts = _attempts + 1;
            int index = _levelManager.CurrentIndex;
            StartLevelInternal(index, nextAttempts);
        }

        /// <summary>Starts the PHYSICS LAB sandbox.</summary>
        public void StartLab()
        {
            _level = null;
            _player = null;
            _playerBody = null;
            _grab = null;
            _puzzles.ClearEvents();
            _effects.Clear();
            _lab.Reset();
            _reportedBrokenRopes.Clear();
            _isLabMode = true;
            _screen = RopeScreen.PhysicsLab;
            _accumulator = 0f;
            _interpolationAlpha = 0f;
            _camera.ViewWidth = RopeConfig.DesignWidth;
            _camera.ViewHeight = RopeConfig.DesignHeight;
            _camera.Configure(RopeConfig.LabWidth, RopeConfig.LabHeight,
                new Vector2F(RopeConfig.LabWidth * 0.5f, RopeConfig.LabHeight * 0.5f));
            _camera.SnapTo(new Vector2F(RopeConfig.LabWidth * 0.5f, RopeConfig.LabHeight * 0.5f));
            ReleaseInputState();
            ShowBanner("PHYSICS LAB", 1.8f);
            ShowNotice("1-7 TOOLS   CLICK TO BUILD   SPACE PAUSE   N STEP   R RESET", 4.5f);
            QueueSound("ui_click");
        }

        /// <summary>Resets the Physics Lab sandbox scene.</summary>
        public void RestartLab()
        {
            _lab.Reset();
            _effects.Clear();
            _reportedBrokenRopes.Clear();
            _accumulator = 0f;
            _interpolationAlpha = 0f;
            _isLabMode = true;
            _screen = RopeScreen.PhysicsLab;
            _camera.SnapTo(new Vector2F(RopeConfig.LabWidth * 0.5f, RopeConfig.LabHeight * 0.5f));
            ShowBanner("PHYSICS LAB RESET", 1.2f);
            QueueSound("ui_click");
        }

        /// <summary>Completes current level and opens victory screen.</summary>
        public void CompleteLevel()
        {
            if (_screen != RopeScreen.Playing || _level == null || _level.Completed)
            {
                return;
            }

            _level.Completed = true;
            if (_grab != null)
            {
                _grab.Release();
            }

            _victoryNewBest = _progress.CompleteLevel(_level.Index, _levelTime, _attempts);
            SaveProgress();
            _screen = RopeScreen.Victory;
            VictoryMenu.Select(0);
            _effects.GoalBurst(_playerBody != null ? _playerBody.Position.X : _level.Spawn.X,
                _playerBody != null ? _playerBody.Position.Y - 8f : _level.Spawn.Y);
            QueueSound("victory");
        }

        /// <summary>Interacts with context: release/grab rope, toggle anchor, or push body.</summary>
        public bool TryInteract()
        {
            if (_screen != RopeScreen.Playing || _player == null || _player.IsDead || _player.HurtTimer > 0f)
            {
                return false;
            }

            // While holding a rope, interaction releases it without altering inertia.
            if (_grab.IsGrabbing)
            {
                _grab.Release();
                _player.BeginReleaseState();
                QueueSound("rope_release");
                UpdateInteractionPrompt();
                return true;
            }

            AnchorPoint anchor = FindNearbyInteractiveAnchor();
            if (anchor != null)
            {
                if (_puzzles.TryActivateInteractiveAnchor(_level, _ropes, anchor, out Rope created, out bool removed))
                {
                    Vector2F anchorPos = anchor.Position;
                    _effects.SparkBurst(anchorPos.X, anchorPos.Y, new Color(184, 144, 255, 255), 8);
                    Shake(0.8f, 0.12f);
                    if (created != null)
                    {
                        QueueSound("rope_grab");
                        ShowNotice("NEW ROPE CREATED", 1.4f);
                    }
                    else if (removed)
                    {
                        QueueSound("rope_snap");
                        ShowNotice("ROPE RELEASED", 1.4f);
                    }

                    UpdateInteractionPrompt();
                    return true;
                }
            }

            if (_grab.TryGrabNearest(new Vector2F(0f, -6f), RopeConfig.RopeGrabRange))
            {
                _ropeGrabs++;
                Vector2F grip = _grab.GetCurrentGripPoint();
                _effects.SparkBurst(grip.X, grip.Y, new Color(244, 224, 156, 255), 4);
                QueueSound("rope_grab");
                UpdateInteractionPrompt();
                return true;
            }

            PhysicsBody push = FindNearbyPushableBody();
            if (push != null)
            {
                Vector2F dir = Vec.Sub(push.Position, _playerBody.Position);
                dir.Y = Math.Min(dir.Y, -0.05f);
                if (Math.Abs(dir.X) < 1f)
                {
                    dir.X = _player.Facing;
                }

                dir = Vec.Normalize(dir);
                if (Math.Abs(dir.X) < 0.15f)
                {
                    dir.X = _player.Facing * 0.7f;
                    dir.Y = -0.4f;
                }

                _world.ApplyImpulse(push, new Vector2F(dir.X * RopeConfig.PushImpulse, dir.Y * RopeConfig.PushImpulse));
                _pushes++;
                _player.NotifyPush();
                QueueSound("push");
                _effects.LandingDust(push.Position.X, push.Position.Y + Math.Min(push.HalfHeight, push.Radius) + 2f, 0.9f);
                Shake(0.5f, 0.08f);
                UpdateInteractionPrompt();
                return true;
            }

            return false;
        }

        /// <summary>Returns nearest interactive anchor within range, or null.</summary>
        public AnchorPoint FindNearbyInteractiveAnchor()
        {
            if (_playerBody == null || _level == null)
            {
                return null;
            }

            AnchorPoint best = null;
            float bestDistSq = RopeConfig.InteractRange * RopeConfig.InteractRange;
            for (int i = 0; i < _level.Anchors.Count; i++)
            {
                AnchorPoint anchor = _level.Anchors[i];
                if (anchor == null || anchor.Kind != AnchorKind.Interactive || anchor.IsBroken)
                {
                    continue;
                }

                if (PuzzleManager.FindLink(_level, anchor) == null)
                {
                    continue;
                }

                float d = Vec.DistanceSquared(anchor.Position, _playerBody.Position);
                if (d <= bestDistSq)
                {
                    bestDistSq = d;
                    best = anchor;
                }
            }

            return best;
        }

        /// <summary>Returns nearest pushable dynamic body within range, or null.</summary>
        public PhysicsBody FindNearbyPushableBody()
        {
            if (_playerBody == null || _level == null)
            {
                return null;
            }

            PhysicsBody best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _world.Bodies.Count; i++)
            {
                PhysicsBody body = _world.Bodies[i];
                if (body == _playerBody || body.IsBroken || !body.Collidable || !body.Pushable ||
                    body.State != BodyState.Active)
                {
                    continue;
                }

                if (body.Kind == BodyKind.BridgePlank)
                {
                    continue;
                }

                float d = Vec.Distance(_playerBody.Position, body.Position);
                float reach = RopeConfig.PushRange + Math.Min(body.HalfWidth, body.HalfHeight);
                if (d <= reach && d < bestDistance)
                {
                    bestDistance = d;
                    best = body;
                }
            }

            return best;
        }

        /// <summary>
        /// Starts the level internal using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="attempts">The attempts</param>
        private void StartLevelInternal(int index, int attempts)
        {
            LevelDefinition check = LevelCatalog.Get(index);
            if (check == null)
            {
                return;
            }

            _lab.ClearTracking();
            _world.Clear();
            _effects.Clear();
            _puzzles.ClearEvents();
            _reportedBrokenRopes.Clear();
            _world.Gravity = new Vector2F(0f, RopeConfig.DefaultGravity);
            _world.SolverIterations = RopeConfig.DefaultSolverIterations;
            _isLabMode = false;
            _level = _levelManager.Load(index, _world, _ropes);
            if (_level == null)
            {
                return;
            }

            _playerBody = _world.CreateBody(BodyKind.Custom, BodyShape.Box, _level.Spawn,
                RopeConfig.PlayerWidth, RopeConfig.PlayerHeight, RopeConfig.PlayerMass);
            _playerBody.Name = "ROPE";
            _playerBody.Tag = "player";
            _playerBody.Friction = 0.02f;
            _playerBody.Restitution = 0f;
            _playerBody.LinearDamping = 0.05f;
            _playerBody.AngularDamping = 8f;
            _playerBody.GravityScale = RopeConfig.PlayerGravityScale;
            _playerBody.Pushable = false;
            _playerBody.Anchorable = false;
            _grab = new GrabSystem(_world, _ropes, _playerBody);
            _player = new PlayerController(_playerBody, _grab);
            _levelTime = 0f;
            _attempts = Math.Max(1, attempts);
            _ropeGrabs = 0;
            _pushes = 0;
            _deaths = 0;
            _accumulator = 0f;
            _interpolationAlpha = 0f;
            _respawnTimer = 0f;
            _deathHandled = false;
            _puzzleBannerShown = false;
            _ropeCreakCooldown = 0f;
            _pulleySoundCooldown = 0f;
            _climbSoundTimer = 0f;
            _victoryNewBest = false;
            _camReset(index, _level);
            ReleaseInputState();
            _screen = RopeScreen.Playing;
            UpdateInteractionPrompt();
            ShowBanner(_level.Name + "  -  " + _level.Subtitle, 2.4f);
            ShowNotice(_level.Hint, 4.2f);
            QueueSound("checkpoint");
        }

        /// <summary>
        /// Cams the reset using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="runtime">The runtime</param>
        private void _camReset(int index, LevelRuntime runtime)
        {
            _camera.ViewWidth = RopeConfig.DesignWidth;
            _camera.ViewHeight = RopeConfig.DesignHeight;
            _camera.Zoom = RopeConfig.DefaultCameraZoom;
            _camera.Configure(runtime.Width, runtime.Height, runtime.Spawn);
            _camera.SnapTo(runtime.Spawn);
            _ = index;
        }

        /// <summary>
        /// Updates the play frame using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdatePlayFrame(float dt)
        {
            if (_level == null || _player == null)
            {
                return;
            }

            _levelTime += dt;
            _accumulator += dt;
            int steps = 0;
            while (_accumulator >= RopeConfig.FixedDeltaTime && steps < RopeConfig.MaxSubSteps)
            {
                FixedStepGameplay(RopeConfig.FixedDeltaTime);
                _accumulator -= RopeConfig.FixedDeltaTime;
                steps++;
                if (_screen != RopeScreen.Playing)
                {
                    _accumulator = 0f;
                    break;
                }
            }

            if (steps == RopeConfig.MaxSubSteps && _accumulator > RopeConfig.FixedDeltaTime)
            {
                _accumulator = RopeConfig.FixedDeltaTime;
            }

            _interpolationAlpha = Vec.Clamp(_accumulator / RopeConfig.FixedDeltaTime, 0f, 1f);
            float simDt = _world.CurrentStepDt > 0f ? _world.CurrentStepDt : RopeConfig.FixedDeltaTime;
            if (_playerBody != null)
            {
                Vector2F velocity = _playerBody.GetVelocity(simDt);
                _camera.Follow(_playerBody.Position, velocity, dt);
            }

            _effects.Update(dt);
            UpdateInteractionPrompt();
        }

        /// <summary>
        /// Fixeds the step gameplay using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void FixedStepGameplay(float dt)
        {
            if (_level == null || _player == null)
            {
                return;
            }

            _player.BeforePhysics(_world, _moveX, _moveY, _runHeld, dt);
            _world.Step(dt);
            _player.AfterPhysics(_world, dt);
            PostPhysicsGameplay(dt);
        }

        /// <summary>
        /// Posts the physics gameplay using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void PostPhysicsGameplay(float dt)
        {
            // Player events: jumps, landings, footsteps, pushes, swings.
            List<RopeEvent> playerEvents = _player.DrainEvents();
            for (int i = 0; i < playerEvents.Count; i++)
            {
                RopeEvent evt = playerEvents[i];
                switch (evt)
                {
                    case RopeEvent.Jump:
                        QueueSound("jump");
                        break;
                    case RopeEvent.Land:
                        QueueSound("land");
                        _effects.LandingDust(_playerBody.Position.X,
                            _playerBody.Position.Y + RopeConfig.PlayerHeight * 0.5f,
                            Vec.Clamp(0.6f + _player.LastLandingImpactSpeed / 280f, 0.6f, 2.2f));
                        Shake(Vec.Clamp(0.6f + _player.LastLandingImpactSpeed * 0.003f, 0.5f, 2.0f), 0.12f);
                        break;
                    case RopeEvent.Step:
                        QueueSound("step");
                        break;
                    case RopeEvent.Push:
                        QueueSound("push");
                        break;
                    case RopeEvent.RopeRelease:
                        QueueSound("rope_release");
                        break;
                    case RopeEvent.Hurt:
                        QueueSound("hurt");
                        Shake(2.6f, 0.2f);
                        _effects.SparkBurst(_playerBody.Position.X, _playerBody.Position.Y,
                            new Color(255, 104, 104, 255), 8);
                        break;
                }
            }

            // Pendulum angle diagnostics.
            for (int i = 0; i < _level.Pendulums.Count; i++)
            {
                _level.Pendulums[i].Update(dt);
            }

            // Pulley sound/tension hints.
            if (_pulleySoundCooldown > 0f)
            {
                _pulleySoundCooldown -= dt;
            }

            for (int i = 0; i < _level.Pulleys.Count; i++)
            {
                Pulley pulley = _level.Pulleys[i];
                if (!pulley.IsActive || _pulleySoundCooldown > 0f)
                {
                    continue;
                }

                float maxSpeed = 0f;
                for (int k = 0; k < pulley.Points.Count; k++)
                {
                    Vector2F velocity = pulley.Points[k].GetVelocity(dt);
                    float speed = Vec.Length(velocity);
                    if (speed > maxSpeed)
                    {
                        maxSpeed = speed;
                    }
                }

                if (maxSpeed > 55f)
                {
                    QueueSound("pulley");
                    _pulleySoundCooldown = 0.55f;
                }
            }

            // Puzzle mechanics update.
            _puzzles.Update(_level, _world, _ropes, _playerBody, dt);
            IReadOnlyList<RopeEvent> puzzleEvents = _puzzles.Events;
            for (int i = 0; i < puzzleEvents.Count; i++)
            {
                RopeEvent evt = puzzleEvents[i];
                if (evt == RopeEvent.Mechanism)
                {
                    QueueSound("mechanism");
                }
                else if (evt == RopeEvent.Break)
                {
                    QueueSound("break");
                }
                else if (evt == RopeEvent.RopeRelease)
                {
                    QueueSound("rope_release");
                }
                else if (evt == RopeEvent.RopeGrab)
                {
                    QueueSound("rope_grab");
                }
            }

            IReadOnlyList<Vector2F> brokenPoints = _puzzles.BrokenPoints;
            for (int i = 0; i < brokenPoints.Count; i++)
            {
                Vector2F p = brokenPoints[i];
                _effects.BreakDebris(p.X, p.Y, false);
                Shake(2.4f, 0.18f);
                if (_level.PuzzleSolved)
                {
                    ShowBanner("BARRIER SMASHED!", 1.3f);
                }
            }

            _puzzles.ClearEvents();

            if (_level.PuzzleSolved && !_puzzleBannerShown)
            {
                _puzzleBannerShown = true;
                ShowBanner("PUZZLE SOLVED!", 1.6f);
                _effects.GoalBurst(_playerBody.Position.X, _playerBody.Position.Y - 8f);
                QueueSound("checkpoint");
            }

            // Broken rope / tension feedback.
            if (_ropeCreakCooldown > 0f)
            {
                _ropeCreakCooldown -= dt;
            }

            for (int i = 0; i < _ropes.Ropes.Count; i++)
            {
                Rope rope = _ropes.Ropes[i];
                if (rope.State == RopeState.Broken || rope.State == RopeState.Cut)
                {
                    if (rope.State == RopeState.Broken && _reportedBrokenRopes.Add(rope.Id))
                    {
                        Vector2F mid = rope.Particles.Count > 0
                            ? rope.Particles[rope.Particles.Count / 2].Position
                            : _playerBody.Position;
                        _effects.RopeSnap(mid.X, mid.Y);
                        QueueSound("rope_snap");
                        Shake(1.4f, 0.14f);
                        if (Vec.DistanceSquared(mid, _playerBody.Position) < 260f * 260f)
                        {
                            ShowNotice("ROPE BROKE!", 1.2f);
                        }
                    }

                    continue;
                }

                if (rope.Tension > 28f && _ropeCreakCooldown <= 0f)
                {
                    QueueSound("rope_creak");
                    _ropeCreakCooldown = 0.55f;
                    if (rope.Particles.Count > 1)
                    {
                        int midIndex = rope.Particles.Count / 2;
                        Vector2F p = rope.Particles[midIndex].Position;
                        _effects.RopeTensionMote(p.X, p.Y, new Color(255, 236, 160, 200));
                    }
                }
            }

            // Climb sound loop.
            if (_player.State == PlayerState.Climb)
            {
                _climbSoundTimer -= dt;
                if (_climbSoundTimer <= 0f)
                {
                    QueueSound("climb");
                    _climbSoundTimer = 0.24f;
                }
            }
            else
            {
                _climbSoundTimer = 0f;
            }

            // Death/respawn countdown.
            if (_player.IsDead)
            {
                StartDeathIfNeeded();
                _respawnTimer -= dt;
                if (_respawnTimer <= 0f)
                {
                    RespawnPlayer();
                }
            }
            else
            {
                _deathHandled = false;
            }

            // Checkpoints.
            if (!_player.IsDead)
            {
                for (int i = 0; i < _level.Checkpoints.Count; i++)
                {
                    Checkpoint cp = _level.Checkpoints[i];
                    if (!cp.Activated && cp.TryActivate(_playerBody.Position))
                    {
                        _level.ActiveCheckpointIndex = i;
                        _level.RespawnPosition = cp.RespawnPosition;
                        QueueSound("checkpoint");
                        _effects.SparkBurst(cp.RespawnPosition.X, cp.RespawnPosition.Y - 10f,
                            new Color(160, 244, 200, 255), 8);
                        ShowNotice("CHECKPOINT", 1.2f);
                    }
                }
            }

            // Hazards and fatal falls.
            if (!_player.IsDead)
            {
                bool lethal = _playerBody.Position.Y > _level.DeathY;
                if (!lethal)
                {
                    Aabb bodyBounds = _playerBody.Bounds;
                    for (int i = 0; i < _level.Hazards.Count; i++)
                    {
                        if (_level.Hazards[i].Intersects(bodyBounds))
                        {
                            lethal = true;
                            break;
                        }
                    }
                }

                if (lethal)
                {
                    KillPlayer();
                }
            }

            // High-speed dynamic body impacts can hurt the player.
            if (!_player.IsDead)
            {
                for (int i = 0; i < _world.LastContacts.Count; i++)
                {
                    PhysicsContact contact = _world.LastContacts[i];
                    PhysicsBody other = null;
                    if (contact.Body == _playerBody)
                    {
                        other = contact.OtherBody;
                    }
                    else if (contact.OtherBody == _playerBody)
                    {
                        other = contact.Body;
                    }

                    if (other == null || other.IsBroken || other.Tag == "bridge")
                    {
                        continue;
                    }

                    if (contact.ImpactSpeed > 245f && other.Mass >= 0.75f)
                    {
                        if (_player.TakeHit(_world, 1, contact.Point))
                        {
                            QueueSound("hurt");
                            Shake(2.4f, 0.18f);
                            _effects.ImpactBurst(contact.Point.X, contact.Point.Y, new Color(255, 116, 116, 255));
                            if (_player.IsDead)
                            {
                                StartDeathIfNeeded();
                            }
                        }
                    }
                }
            }

            if (_player.IsDead)
            {
                StartDeathIfNeeded();
            }

            // Goal reached.
            if (!_player.IsDead && _level.Goal != null && _level.Goal.Contains(_playerBody.Position))
            {
                CompleteLevel();
            }
        }

        /// <summary>
        /// Starts the death if needed
        /// </summary>
        private void StartDeathIfNeeded()
        {
            if (_player == null || !_player.IsDead || _deathHandled)
            {
                return;
            }

            _deathHandled = true;
            _deaths++;
            _respawnTimer = RopeConfig.RespawnDelay;
            if (_playerBody != null)
            {
                _playerBody.Collidable = false;
                _playerBody.State = BodyState.Frozen;
                _playerBody.Stop();
                _effects.ImpactBurst(_playerBody.Position.X, _playerBody.Position.Y,
                    new Color(255, 104, 104, 255));
            }

            Shake(4f, 0.35f);
            QueueSound("death");
        }

        /// <summary>
        /// Kills the player
        /// </summary>
        private void KillPlayer()
        {
            if (_player == null || _player.IsDead)
            {
                return;
            }

            _player.Kill(_world);
            StartDeathIfNeeded();
        }

        /// <summary>
        /// Respawns the player
        /// </summary>
        private void RespawnPlayer()
        {
            if (_player == null || _level == null)
            {
                return;
            }

            _attempts++;
            _player.RespawnAt(_world, _level.RespawnPosition);
            _playerBody.State = BodyState.Active;
            _playerBody.Collidable = true;
            _playerBody.Stop();
            _deathHandled = false;
            _respawnTimer = 0f;
            _accumulator = 0f;
            _camera.SnapTo(_level.RespawnPosition);
            _effects.SparkBurst(_level.RespawnPosition.X, _level.RespawnPosition.Y, new Color(150, 238, 190, 255),
                10);
            ShowNotice("RESPAWNED AT CHECKPOINT", 1.4f);
            QueueSound("checkpoint");
            UpdateInteractionPrompt();
        }

        /// <summary>Refreshes contextual interaction prompt candidates.</summary>
        public void UpdateInteractionPrompt()
        {
            _interactionPrompt = string.Empty;
            _hasGripCandidate = false;
            _hasPushCandidate = false;
            _pushCandidate = null;
            _nearbyAnchor = null;
            if (_screen != RopeScreen.Playing || _player == null || _level == null)
            {
                return;
            }

            if (_player.IsDead)
            {
                _interactionPrompt = "RESPAWNING...";
                return;
            }

            if (_grab.IsGrabbing)
            {
                _hasGripCandidate = true;
                _gripCandidatePoint = _grab.GetCurrentGripPoint();
                _interactionPrompt = _player.State == PlayerState.Climb
                    ? "[E] RELEASE   [W/S] CLIMB   [SPACE] JUMP"
                    : "[E] RELEASE   [A/D] SWING   [W/S] CLIMB   [SPACE] JUMP";
                return;
            }

            AnchorPoint anchor = FindNearbyInteractiveAnchor();
            if (anchor != null)
            {
                _nearbyAnchor = anchor;
                InteractiveRopeLink link = PuzzleManager.FindLink(_level, anchor);
                bool active = link != null && link.RopeId > 0;
                _interactionPrompt = active ? "[E] RELEASE ROPE / COUNTERWEIGHT" : "[E] CREATE ROPE ROUTE";
                return;
            }

            if (_grab.TryFindGrip(_playerBody.LocalToWorld(new Vector2F(0f, -6f)), RopeConfig.RopeGrabRange, 0,
                    out RopeGrip grip))
            {
                _hasGripCandidate = true;
                _gripCandidatePoint = grip.Point;
                _interactionPrompt = "[E] GRAB ROPE";
                return;
            }

            PhysicsBody push = FindNearbyPushableBody();
            if (push != null)
            {
                _hasPushCandidate = true;
                _pushCandidate = push;
                _interactionPrompt = "[E] PUSH " + (string.IsNullOrEmpty(push.Name) ? "OBJECT" : push.Name);
            }
        }
    }
}
