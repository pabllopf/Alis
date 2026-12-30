// --------------------------------------------------------------------------
//  File:RuinsGame.Player.cs
//  Alis: Ruins of Tartarus - player movement, sword combo, whirlwind, dash, shot, potion
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.RuinsOfTartarus
{
    /// <summary>
    /// The ruins game class
    /// </summary>
    public sealed partial class RuinsGame
    {
        /// <summary>
        /// The facing
        /// </summary>
        private float _facingX = 1f;
        /// <summary>
        /// The facing
        /// </summary>
        private float _facingY;
        /// <summary>
        /// The velocity
        /// </summary>
        private float _velocityX;
        /// <summary>
        /// The velocity
        /// </summary>
        private float _velocityY;
        /// <summary>
        /// The invulnerable
        /// </summary>
        private float _invulnerable;
        /// <summary>
        /// The shot cooldown
        /// </summary>
        private float _shotCooldown;
        /// <summary>
        /// The attack timer
        /// </summary>
        private float _attackTimer;
        /// <summary>
        /// The attack duration
        /// </summary>
        private float _attackDuration;
        /// <summary>
        /// The attack step
        /// </summary>
        private int _attackStep;
        /// <summary>
        /// The last combo step
        /// </summary>
        private int _lastComboStep;
        /// <summary>
        /// The attack angle
        /// </summary>
        private float _attackAngle;
        /// <summary>
        /// The attack arc
        /// </summary>
        private float _attackArc;
        /// <summary>
        /// The attack range
        /// </summary>
        private float _attackRange;
        /// <summary>
        /// The attack buffered
        /// </summary>
        private bool _attackBuffered;
        /// <summary>
        /// The attack buffer timer
        /// </summary>
        private float _attackBufferTimer;
        /// <summary>
        /// The combo timer
        /// </summary>
        private float _comboTimer;
        /// <summary>
        /// The hash set
        /// </summary>
        private readonly HashSet<int> _attackHitEnemies = new HashSet<int>();
        /// <summary>
        /// The hash set
        /// </summary>
        private readonly HashSet<int> _attackHitBreakables = new HashSet<int>();
        /// <summary>
        /// The whirlwind timer
        /// </summary>
        private float _whirlwindTimer;
        /// <summary>
        /// The whirlwind cooldown
        /// </summary>
        private float _whirlwindCooldown;
        /// <summary>
        /// The hash set
        /// </summary>
        private readonly HashSet<int> _whirlwindHitEnemies = new HashSet<int>();
        /// <summary>
        /// The hash set
        /// </summary>
        private readonly HashSet<int> _whirlwindHitBreakables = new HashSet<int>();
        /// <summary>
        /// The dash timer
        /// </summary>
        private float _dashTimer;
        /// <summary>
        /// The dash cooldown
        /// </summary>
        private float _dashCooldown;
        /// <summary>
        /// The dash dir
        /// </summary>
        private float _dashDirX = 1f;
        /// <summary>
        /// The dash dir
        /// </summary>
        private float _dashDirY;
        /// <summary>
        /// The player animation time
        /// </summary>
        private float _playerAnimationTime;
        /// <summary>
        /// The player spin angle
        /// </summary>
        private float _playerSpinAngle;
        /// <summary>
        /// The hit combo timer
        /// </summary>
        private float _hitComboTimer;
        /// <summary>
        /// The hit combo hits
        /// </summary>
        private int _hitComboHits;
        /// <summary>
        /// The dash trail timer
        /// </summary>
        private float _dashTrailTimer;
        /// <summary>
        /// The shot variant
        /// </summary>
        private int _shotVariant;

        /// <summary>Gets whether the player is swinging the sword.</summary>
        public bool IsAttacking => _attackTimer > 0f;

        /// <summary>Gets whether the player is in the whirlwind spin.</summary>
        public bool WhirlwindActive => _whirlwindTimer > 0f;

        /// <summary>Gets whether the player is dashing.</summary>
        public bool DashActive => _dashTimer > 0f;

        /// <summary>Gets the current sword combo step (0..3).</summary>
        public int AttackStep => _attackStep;

        /// <summary>Gets normalized progress of the active sword swing (0..1).</summary>
        public float AttackProgress => _attackDuration > 0f ? 1f - Math.Max(0f, _attackTimer) / _attackDuration : 0f;

        /// <summary>Gets the active sword swing angle in degrees.</summary>
        public float AttackAngle => _attackAngle;

        /// <summary>Gets the active sword swing arc in degrees.</summary>
        public float AttackArc => _attackArc;

        /// <summary>Gets the active sword swing range in pixels.</summary>
        public float AttackRange => _attackRange;

        /// <summary>Gets the player's animated spin angle in degrees.</summary>
        public float PlayerSpinAngle => _playerSpinAngle;

        /// <summary>Gets the player's animation clock.</summary>
        public float PlayerAnimationTime => _playerAnimationTime;

        /// <summary>Gets whether the player is moving.</summary>
        public bool PlayerMoving { get; private set; }

        /// <summary>Gets remaining dash cooldown.</summary>
        public float DashCooldownRemaining => _dashCooldown;

        /// <summary>Gets remaining whirlwind cooldown.</summary>
        public float WhirlwindCooldownRemaining => _whirlwindCooldown;

        /// <summary>Gets hit combo count.</summary>
        public int ComboHits => _hitComboHits;

        /// <summary>Gets hit combo remaining window.</summary>
        public float ComboTimer => _hitComboTimer;

        /// <summary>Gets the sword combo input window.</summary>
        public float SwordComboWindow => _comboTimer;

        /// <summary>
        /// Resets the player combat state
        /// </summary>
        private void ResetPlayerCombatState()
        {
            _attackTimer = 0f;
            _attackDuration = 0f;
            _attackStep = 0;
            _lastComboStep = 0;
            _attackBuffered = false;
            _attackBufferTimer = 0f;
            _comboTimer = 0f;
            _attackHitEnemies.Clear();
            _attackHitBreakables.Clear();
            _whirlwindTimer = 0f;
            _whirlwindCooldown = 0f;
            _whirlwindHitEnemies.Clear();
            _whirlwindHitBreakables.Clear();
            _dashTimer = 0f;
            _dashCooldown = 0f;
            _shotCooldown = 0f;
            _hitComboHits = 0;
            _hitComboTimer = 0f;
            _playerSpinAngle = 0f;
            PlayerMoving = false;
            _shotVariant = 0;
        }

        /// <summary>Fires an arcane bolt in the facing direction.</summary>
        /// <returns>True when a bolt was spawned.</returns>
        public bool TryShoot()
        {
            if (Screen != RuinsScreen.Playing || _shotCooldown > 0f)
            {
                return false;
            }

            float fx = _facingX;
            float fy = _facingY;
            float len = (float) Math.Sqrt(fx * fx + fy * fy);
            if (len < 0.001f)
            {
                fx = 1f;
                fy = 0f;
            }
            else
            {
                fx /= len;
                fy /= len;
            }

            _shots.Add(new RuinsShot
            {
                X = PlayerX + fx * 22f,
                Y = PlayerY + fy * 22f,
                Vx = fx * ShotSpeed,
                Vy = fy * ShotSpeed,
                Life = 1.25f,
                Hostile = false,
                Damage = 1,
                Radius = 6f,
                SpriteIndex = 1 + (_shotVariant++ % 5)
            });
            _shotCooldown = 0.25f;
            QueueSound("Hit-001");
            _effects.PortalSparkle(PlayerX + fx * 24f, PlayerY + fy * 24f, new Color(255, 228, 130, 255), 0.4f);
            return true;
        }

        /// <summary>Drinks a potion to restore two hearts.</summary>
        /// <returns>True when a potion was consumed.</returns>
        public bool UsePotion()
        {
            if (Screen != RuinsScreen.Playing || Potions <= 0 || Health >= MaxHealth)
            {
                return false;
            }

            Potions--;
            Health = Math.Min(MaxHealth, Health + 2);
            _invulnerable = Math.Max(_invulnerable, 0.45f);
            _effects.PortalSparkle(PlayerX, PlayerY, new Color(255, 130, 160, 255), 1f);
            _effects.FloatingText(PlayerX, PlayerY - 34f, "+2 HP", new Color(150, 255, 180, 255), 1f, 0.8f);
            QueueSound("Take-001");
            return true;
        }

        /// <summary>
        /// Updates the player using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        /// <param name="input">The input</param>
        private void UpdatePlayer(float deltaTime, RuinsInput input)
        {
            _playerAnimationTime += deltaTime;
            if (_shotCooldown > 0f)
            {
                _shotCooldown = Math.Max(0f, _shotCooldown - deltaTime);
            }

            if (_invulnerable > 0f)
            {
                _invulnerable = Math.Max(0f, _invulnerable - deltaTime);
            }

            if (_hitComboTimer > 0f)
            {
                _hitComboTimer = Math.Max(0f, _hitComboTimer - deltaTime);
                if (_hitComboTimer <= 0f)
                {
                    _hitComboHits = 0;
                }
            }

            if (_hotTimer(ref _attackBufferTimer, deltaTime))
            {
                _attackBuffered = false;
            }

            if (_comboTimer > 0f)
            {
                _comboTimer = Math.Max(0f, _comboTimer - deltaTime);
                if (_comboTimer <= 0f && _attackTimer <= 0f)
                {
                    _lastComboStep = 0;
                }
            }

            if (_whirlwindCooldown > 0f)
            {
                _whirlwindCooldown = Math.Max(0f, _whirlwindCooldown - deltaTime);
            }

            if (_dashCooldown > 0f)
            {
                _dashCooldown = Math.Max(0f, _dashCooldown - deltaTime);
            }

            Energy = Math.Min(MaxEnergy, Energy + 12f * deltaTime);
            UpdateFacing(input);

            if (input.PotionPressed)
            {
                UsePotion();
            }

            if (input.DashPressed && TryStartDash(input))
            {
                return;
            }

            if (input.HeavyPressed && TryStartWhirlwind())
            {
                return;
            }

            if (input.ShootPressed)
            {
                TryShoot();
            }

            if (input.AttackPressed)
            {
                _attackBuffered = true;
                _attackBufferTimer = 0.3f;
            }

            if (_dashTimer > 0f)
            {
                UpdateDash(deltaTime);
                return;
            }

            if (_whirlwindTimer > 0f)
            {
                UpdateWhirlwind(deltaTime);
                return;
            }

            if (_attackTimer > 0f)
            {
                UpdateSwordAttack(deltaTime);
                return;
            }

            if (_attackBuffered && _attackTimer <= 0f && _whirlwindTimer <= 0f && _dashTimer <= 0f)
            {
                _attackBuffered = false;
                _attackBufferTimer = 0f;
                int nextStep = _comboTimer > 0f && _lastComboStep > 0 && _lastComboStep < 3
                    ? _lastComboStep + 1
                    : 1;
                StartSwordAttack(nextStep, input);
                return;
            }

            // Normal locomotion with acceleration and wall sliding.
            float len = (float) Math.Sqrt(input.MoveX * input.MoveX + input.MoveY * input.MoveY);
            float targetX = 0f;
            float targetY = 0f;
            PlayerMoving = len > 0.01f;
            if (PlayerMoving)
            {
                targetX = input.MoveX / len * PlayerSpeed;
                targetY = input.MoveY / len * PlayerSpeed;
            }

            float blend = 1f - (float) Math.Exp(-14f * deltaTime);
            _velocityX = _velocityX + (targetX - _velocityX) * blend;
            _velocityY = _velocityY + (targetY - _velocityY) * blend;

            float px = PlayerX;
            float py = PlayerY;
            MoveCircle(ref px, ref py, _velocityX * deltaTime, _velocityY * deltaTime, PlayerRadius, true,
                _roundActive ? _activeRoom : null);
            PlayerX = px;
            PlayerY = py;
        }

        /// <summary>
        /// Hots the timer using the specified timer
        /// </summary>
        /// <param name="timer">The timer</param>
        /// <param name="deltaTime">The delta time</param>
        /// <returns>The bool</returns>
        private bool _hotTimer(ref float timer, float deltaTime)
        {
            if (timer <= 0f)
            {
                return false;
            }

            timer -= deltaTime;
            return timer <= 0f;
        }

        /// <summary>
        /// Updates the facing using the specified input
        /// </summary>
        /// <param name="input">The input</param>
        private void UpdateFacing(RuinsInput input)
        {
            if (_attackTimer > 0f || _whirlwindTimer > 0f || _dashTimer > 0f)
            {
                return;
            }

            if (input.AimValid)
            {
                float ax = input.AimX - PlayerX;
                float ay = input.AimY - PlayerY;
                float alen = (float) Math.Sqrt(ax * ax + ay * ay);
                if (alen > 4f)
                {
                    _facingX = ax / alen;
                    _facingY = ay / alen;
                    return;
                }
            }

            float len = (float) Math.Sqrt(input.MoveX * input.MoveX + input.MoveY * input.MoveY);
            if (len > 0.05f)
            {
                _facingX = input.MoveX / len;
                _facingY = input.MoveY / len;
            }
        }

        /// <summary>
        /// Faces the nearest if needed using the specified input
        /// </summary>
        /// <param name="input">The input</param>
        private void FaceNearestIfNeeded(RuinsInput input)
        {
            if (input.AimValid)
            {
                return;
            }

            if (Math.Abs(input.MoveX) > 0.1f || Math.Abs(input.MoveY) > 0.1f)
            {
                return;
            }

            RuinsEnemy best = null;
            float bestDistance = 160f * 160f;
            for (int i = 0; i < _enemies.Count; i++)
            {
                RuinsEnemy enemy = _enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                float dx = enemy.X - PlayerX;
                float dy = enemy.Y - PlayerY;
                float d = dx * dx + dy * dy;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = enemy;
                }
            }

            if (best != null)
            {
                float bx = best.X - PlayerX;
                float by = best.Y - PlayerY;
                float len = (float) Math.Sqrt(bx * bx + by * by);
                if (len > 0.001f)
                {
                    _facingX = bx / len;
                    _facingY = by / len;
                }
            }
        }

        /// <summary>
        /// Tries the start dash using the specified input
        /// </summary>
        /// <param name="input">The input</param>
        /// <returns>The bool</returns>
        private bool TryStartDash(RuinsInput input)
        {
            if (_dashCooldown > 0f || _dashTimer > 0f || Energy < 18f || Screen != RuinsScreen.Playing)
            {
                return false;
            }

            float dx = input.MoveX;
            float dy = input.MoveY;
            float len = (float) Math.Sqrt(dx * dx + dy * dy);
            if (len > 0.01f)
            {
                dx /= len;
                dy /= len;
            }
            else
            {
                dx = _facingX;
                dy = _facingY;
                float flen = (float) Math.Sqrt(dx * dx + dy * dy);
                if (flen < 0.001f)
                {
                    dx = 1f;
                    dy = 0f;
                }
                else
                {
                    dx /= flen;
                    dy /= flen;
                }
            }

            Energy -= 18f;
            _dashCooldown = 0.72f;
            _dashTimer = 0.22f;
            _dashDirX = dx;
            _dashDirY = dy;
            _invulnerable = Math.Max(_invulnerable, 0.3f);
            _attackTimer = 0f;
            _whirlwindTimer = 0f;
            _attackBuffered = false;
            _facingX = dx;
            _facingY = dy;
            _velocityX = dx * 640f;
            _velocityY = dy * 640f;
            _dashTrailTimer = 0f;
            QueueSound("Dash-001");
            _effects.DashTrail(PlayerX, PlayerY, dx, dy, _dungeonDef.Accent);
            return true;
        }

        /// <summary>
        /// Updates the dash using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateDash(float deltaTime)
        {
            float t = _dashTimer / 0.22f;
            float speed = 640f * (0.35f + 0.65f * t);
            float px = PlayerX;
            float py = PlayerY;
            float beforeX = px;
            float beforeY = py;
            MoveCircle(ref px, ref py, _dashDirX * speed * deltaTime, _dashDirY * speed * deltaTime, PlayerRadius, true,
                _roundActive ? _activeRoom : null);
            PlayerX = px;
            PlayerY = py;
            if (Math.Abs(PlayerX - beforeX) < 0.01f && Math.Abs(PlayerY - beforeY) < 0.01f)
            {
                _dashTimer = Math.Min(_dashTimer, 0.05f);
            }

            _dashTimer -= deltaTime;
            _dashTrailTimer -= deltaTime;
            if (_dashTrailTimer <= 0f)
            {
                _dashTrailTimer = 0.035f;
                _effects.DashTrail(PlayerX, PlayerY, _dashDirX, _dashDirY, new Color(110, 232, 255, 255));
            }

            _velocityX = _dashDirX * speed * 0.4f;
            _velocityY = _dashDirY * speed * 0.4f;
            PlayerMoving = true;
            if (_dashTimer <= 0f)
            {
                _dashTimer = 0f;
                _effects.Dust(PlayerX, PlayerY, 0.8f);
            }
        }

        /// <summary>
        /// Tries the start whirlwind
        /// </summary>
        /// <returns>The bool</returns>
        private bool TryStartWhirlwind()
        {
            if (_whirlwindCooldown > 0f || _whirlwindTimer > 0f || Energy < 30f || _dashTimer > 0f)
            {
                return false;
            }

            Energy -= 30f;
            _whirlwindCooldown = 1.15f;
            _whirlwindTimer = 0.42f;
            _attackTimer = 0f;
            _attackBuffered = false;
            _whirlwindHitEnemies.Clear();
            _whirlwindHitBreakables.Clear();
            _comboTimer = 0f;
            _lastComboStep = 0;
            QueueSound("Sword-002");
            _effects.Shockwave(PlayerX, PlayerY, 52f, _dungeonDef.Accent);
            Shake(3.5f, 0.15f);
            return true;
        }

        /// <summary>
        /// Updates the whirlwind using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateWhirlwind(float deltaTime)
        {
            _whirlwindTimer -= deltaTime;
            float elapsed = 0.42f - Math.Max(0f, _whirlwindTimer);
            _playerSpinAngle = elapsed * 1080f;
            _velocityX = _velocityX * (1f - Math.Min(1f, 8f * deltaTime));
            _velocityY = _velocityY * (1f - Math.Min(1f, 8f * deltaTime));
            float px = PlayerX;
            float py = PlayerY;
            MoveCircle(ref px, ref py, _velocityX * deltaTime, _velocityY * deltaTime, PlayerRadius, true,
                _roundActive ? _activeRoom : null);
            PlayerX = px;
            PlayerY = py;

            if (elapsed >= 0.06f && elapsed <= 0.34f)
            {
                HitWhirlwindTargets();
            }

            if (_whirlwindTimer <= 0f)
            {
                _whirlwindTimer = 0f;
                _playerSpinAngle = 0f;
                _effects.Dust(PlayerX, PlayerY, 1f);
            }
        }

        /// <summary>
        /// Hits the whirlwind targets
        /// </summary>
        private void HitWhirlwindTargets()
        {
            float radius = 96f;
            bool anyHit = false;
            for (int i = 0; i < _enemies.Count; i++)
            {
                RuinsEnemy enemy = _enemies[i];
                if (!enemy.IsAlive || _whirlwindHitEnemies.Contains(enemy.Id))
                {
                    continue;
                }

                float dx = enemy.X - PlayerX;
                float dy = enemy.Y - PlayerY;
                float dist = (float) Math.Sqrt(dx * dx + dy * dy);
                if (dist > radius + enemy.Radius)
                {
                    continue;
                }

                _whirlwindHitEnemies.Add(enemy.Id);
                float angle = (float) (Math.Atan2(dy, dx) * 180.0 / Math.PI);
                bool hit = DamageEnemy(enemy, 3, 420f, angle, true, "WHIRL");
                anyHit |= hit;
            }

            for (int i = 0; i < _map.Breakables.Count; i++)
            {
                RuinsBreakable breakable = _map.Breakables[i];
                if (!breakable.Alive || _whirlwindHitBreakables.Contains(breakable.Id))
                {
                    continue;
                }

                float dx = breakable.X - PlayerX;
                float dy = breakable.Y - PlayerY;
                if (dx * dx + dy * dy <= (radius + breakable.Radius) * (radius + breakable.Radius))
                {
                    _whirlwindHitBreakables.Add(breakable.Id);
                    DamageBreakable(breakable, 3);
                }
            }

            if (anyHit)
            {
                Shake(6f, 0.2f);
                TriggerHitstop(0.045f);
            }
        }

        /// <summary>
        /// Updates the sword attack using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateSwordAttack(float deltaTime)
        {
            _attackTimer -= deltaTime;
            float progress = _attackDuration > 0f ? 1f - Math.Max(0f, _attackTimer) / _attackDuration : 1f;
            _velocityX = _velocityX * (1f - Math.Min(1f, 16f * deltaTime));
            _velocityY = _velocityY * (1f - Math.Min(1f, 16f * deltaTime));
            float px = PlayerX;
            float py = PlayerY;
            MoveCircle(ref px, ref py, _velocityX * deltaTime, _velocityY * deltaTime, PlayerRadius, true,
                _roundActive ? _activeRoom : null);
            PlayerX = px;
            PlayerY = py;

            if (progress >= 0.22f && progress <= 0.78f)
            {
                HitArcTargets();
            }

            if (_attackBuffered && _attackTimer <= _attackDuration * 0.42f && _attackStep < 3)
            {
                _attackBuffered = false;
                _attackBufferTimer = 0f;
                StartSwordAttack(_attackStep + 1, default);
                return;
            }

            if (_attackTimer <= 0f)
            {
                _attackTimer = 0f;
                _attackDuration = 0f;
                _comboTimer = 0.68f;
                _lastComboStep = _attackStep;
                _attackStep = 0;
                if (_attackBuffered)
                {
                    _attackBuffered = false;
                    _attackBufferTimer = 0f;
                    StartSwordAttack(_lastComboStep >= 3 ? 1 : _lastComboStep + 1, default);
                }
            }
        }

        /// <summary>
        /// Starts the sword attack using the specified step
        /// </summary>
        /// <param name="step">The step</param>
        /// <param name="input">The input</param>
        private void StartSwordAttack(int step, RuinsInput input)
        {
            step = Math.Max(1, Math.Min(3, step));
            FaceNearestIfNeeded(input);
            _attackStep = step;
            _lastComboStep = step;
            _attackDuration = step == 1 ? 0.24f : step == 2 ? 0.27f : 0.34f;
            _attackTimer = _attackDuration;
            _attackArc = step == 1 ? 118f : step == 2 ? 132f : 175f;
            _attackRange = step == 1 ? 72f : step == 2 ? 78f : 92f;
            _attackAngle = (float) (Math.Atan2(_facingY, _facingX) * 180.0 / Math.PI);
            _attackHitEnemies.Clear();
            _attackHitBreakables.Clear();
            _comboTimer = 0f;
            _attackBuffered = false;
            _attackBufferTimer = 0f;
            _whirlwindTimer = 0f;
            _playerSpinAngle = 0f;
            QueueSound(step >= 3 ? "Sword-002" : "Sword-001");
            _effects.SlashArc(PlayerX, PlayerY, _attackAngle, _attackArc, step >= 3
                ? new Color(255, 210, 120, 255)
                : new Color(180, 240, 255, 255));
            float lunge = step == 1 ? 8f : step == 2 ? 11f : 17f;
            float px = PlayerX;
            float py = PlayerY;
            MoveCircle(ref px, ref py, _facingX * lunge, _facingY * lunge, PlayerRadius, true,
                _roundActive ? _activeRoom : null);
            PlayerX = px;
            PlayerY = py;
            if (step >= 3)
            {
                Shake(2.2f, 0.1f);
            }
        }

        /// <summary>
        /// Hits the arc targets
        /// </summary>
        private void HitArcTargets()
        {
            bool anyHit = false;
            float halfArc = _attackArc * 0.5f;
            for (int i = 0; i < _enemies.Count; i++)
            {
                RuinsEnemy enemy = _enemies[i];
                if (!enemy.IsAlive || _attackHitEnemies.Contains(enemy.Id))
                {
                    continue;
                }

                float dx = enemy.X - PlayerX;
                float dy = enemy.Y - PlayerY;
                float dist = (float) Math.Sqrt(dx * dx + dy * dy);
                if (dist > _attackRange + enemy.Radius)
                {
                    continue;
                }

                if (!InAttackArc(dx, dy, dist, halfArc))
                {
                    continue;
                }

                _attackHitEnemies.Add(enemy.Id);
                float angle = (float) (Math.Atan2(dy, dx) * 180.0 / Math.PI);
                bool hit = DamageEnemy(enemy, _attackStep, 120f + _attackStep * 110f, angle, _attackStep >= 3,
                    _attackStep >= 3 ? "HEAVY" : null);
                anyHit |= hit;
            }

            for (int i = 0; i < _map.Breakables.Count; i++)
            {
                RuinsBreakable breakable = _map.Breakables[i];
                if (!breakable.Alive || _attackHitBreakables.Contains(breakable.Id))
                {
                    continue;
                }

                float dx = breakable.X - PlayerX;
                float dy = breakable.Y - PlayerY;
                float dist = (float) Math.Sqrt(dx * dx + dy * dy);
                if (dist > _attackRange + breakable.Radius || !InAttackArc(dx, dy, dist, halfArc))
                {
                    continue;
                }

                _attackHitBreakables.Add(breakable.Id);
                DamageBreakable(breakable, _attackStep);
            }

            if (anyHit && _attackStep >= 2)
            {
                TriggerHitstop(_attackStep >= 3 ? 0.055f : 0.03f);
            }
        }

        /// <summary>
        /// Ins the attack arc using the specified dx
        /// </summary>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="dist">The dist</param>
        /// <param name="halfArc">The half arc</param>
        /// <returns>The bool</returns>
        private bool InAttackArc(float dx, float dy, float dist, float halfArc)
        {
            if (dist <= 24f)
            {
                return true;
            }

            float dirX = _facingX;
            float dirY = _facingY;
            float flen = (float) Math.Sqrt(dirX * dirX + dirY * dirY);
            if (flen > 0.001f)
            {
                dirX /= flen;
                dirY /= flen;
            }

            float dot = (dx * dirX + dy * dirY) / Math.Max(0.001f, dist);
            dot = BeatClamp(dot, -1f, 1f);
            float angle = (float) (Math.Acos(dot) * 180.0 / Math.PI);
            return angle <= halfArc;
        }

        /// <summary>
        /// Damages the player using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        /// <param name="sourceX">The source</param>
        /// <param name="sourceY">The source</param>
        private void DamagePlayer(int amount, float sourceX, float sourceY)
        {
            if (Screen != RuinsScreen.Playing || _invulnerable > 0f || amount <= 0)
            {
                return;
            }

            Health = Math.Max(0, Health - amount);
            _invulnerable = 1.05f;
            _attackTimer = 0f;
            _whirlwindTimer = 0f;
            _dashTimer = 0f;
            _attackBuffered = false;
            _lastComboStep = 0;
            _comboTimer = 0f;
            _hitComboHits = 0;
            _hitComboTimer = 0f;
            float dx = PlayerX - sourceX;
            float dy = PlayerY - sourceY;
            float len = (float) Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.01f)
            {
                dx = -_facingX;
                dy = -_facingY;
            }
            else
            {
                dx /= len;
                dy /= len;
            }

            _velocityX = dx * 340f;
            _velocityY = dy * 340f;
            _effects.HitSpark(PlayerX, PlayerY, (float) (Math.Atan2(dy, dx) * 180.0 / Math.PI), 1.4f,
                new Color(255, 110, 110, 255));
            _effects.FloatingText(PlayerX, PlayerY - 28f, "-" + amount + " HP", new Color(255, 120, 120, 255), 1f, 0.7f);
            Shake(7f, 0.22f);
            TriggerHitstop(0.04f);
            QueueSound("Hit-002");
            if (Health <= 0)
            {
                Health = 0;
                if (Score > BestScore)
                {
                    BestScore = Score;
                }

                Screen = RuinsScreen.GameOver;
                GameOverMenu.Select(0);
                QueueSound("Cancel-001");
            }
        }

        /// <summary>
        /// Damages the player for test using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        internal void DamagePlayerForTest(int amount)
        {
            _invulnerable = 0f;
            DamagePlayer(amount, PlayerX - _facingX, PlayerY - _facingY);
        }
    }
}
