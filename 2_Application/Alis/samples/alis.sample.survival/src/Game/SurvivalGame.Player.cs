// --------------------------------------------------------------------------
//  File:SurvivalGame.Player.cs
//  Alis: WILDERNESS - The Last Survivor - movement, collisions, vitals and actions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.Survival
{
    /// <summary>
    /// The survival game class
    /// </summary>
    public sealed partial class SurvivalGame
    {
        /// <summary>
        /// The hash set
        /// </summary>
        private readonly HashSet<int> _dynamicBlockedTiles = new HashSet<int>();
        /// <summary>
        /// The input move
        /// </summary>
        private float _inputMoveX;
        /// <summary>
        /// The input move
        /// </summary>
        private float _inputMoveY;
        /// <summary>
        /// The input run
        /// </summary>
        private bool _inputRun;
        /// <summary>
        /// The interact key down
        /// </summary>
        private bool _interactKeyDown;

        /// <summary>Sets movement axis input in [-1, 1].</summary>
        /// <param name="x">Horizontal axis.</param>
        /// <param name="y">Vertical axis.</param>
        public void SetMoveInput(float x, float y)
        {
            _inputMoveX = Math.Max(-1f, Math.Min(1f, x));
            _inputMoveY = Math.Max(-1f, Math.Min(1f, y));
        }

        /// <summary>Sets whether run is held.</summary>
        /// <param name="run">Run flag.</param>
        public void SetRunHeld(bool run)
        {
            _inputRun = run;
        }

        /// <summary>Sets interact key held state, handling press edge interactions.</summary>
        /// <param name="down">Whether E is held.</param>
        public void SetInteractHeld(bool down)
        {
            if (down && !_interactKeyDown)
            {
                _interactKeyDown = true;
                PressInteract();
            }
            else if (!down && _interactKeyDown)
            {
                _interactKeyDown = false;
                ReleaseInteract();
            }
        }

        /// <summary>Convenience update overload for tests.</summary>
        /// <param name="deltaTime">Delta seconds.</param>
        /// <param name="moveX">Move X.</param>
        /// <param name="moveY">Move Y.</param>
        /// <param name="run">Run held.</param>
        /// <param name="interact">Interact held.</param>
        public void Update(float deltaTime, float moveX, float moveY, bool run, bool interact)
        {
            SetMoveInput(moveX, moveY);
            SetRunHeld(run);
            SetInteractHeld(interact);
            Update(deltaTime);
        }

        /// <summary>Selects a hotbar slot (inventory slot 0..7).</summary>
        /// <param name="index">Hotbar slot.</param>
        public void SelectHotbar(int index)
        {
            _player.SelectedHotbar = Math.Max(0, Math.Min(SurvivalConfig.HotbarSlots - 1, index));
            _selectedInventorySlot = _player.SelectedHotbar;
            QueueSound("ui_click");
        }

        /// <summary>Attempts a melee attack in the facing direction.</summary>
        /// <returns>True when an attack started.</returns>
        public bool TryAttack()
        {
            if (!CanActInWorld() || _player.AttackCooldown > 0f || _player.ActionTimer > 0f || _player.DodgeTimer > 0f)
            {
                return false;
            }

            ItemDef weapon = _player.SelectedItemDef;
            bool usingItem = weapon != null && weapon.IsToolOrWeapon;
            float damage = usingItem && weapon.AttackDamage > 0f ? weapon.AttackDamage : 4f;
            float range = usingItem && weapon.AttackRange > 0f ? weapon.AttackRange : 20f;
            float cooldown = usingItem && weapon.AttackCooldown > 0f ? weapon.AttackCooldown : 0.45f;
            if (usingItem && weapon.ToolKind == ToolKind.Hammer || usingItem && weapon.ToolKind == ToolKind.Axe ||
                usingItem && weapon.ToolKind == ToolKind.Pickaxe)
            {
                damage = Math.Max(damage, weapon.AttackDamage);
            }

            _player.AttackCooldown = cooldown;
            _player.AttackTimer = 0.26f;
            _player.AttackHitDone = false;
            _player.AnimState = PlayerAnimState.Attack;
            _player.Energy = Math.Max(0f, _player.Energy - SurvivalConfig.AttackEnergyCost);
            ReleaseInteractionForAction();
            QueueSound("attack");
            float fx = FacingVectorX(_player.Facing);
            float fy = FacingVectorY(_player.Facing);

            bool hitSomething = false;
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                EnemyEntity enemy = _enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                if (InAttackArc(_player.X, _player.Y, enemy.X, enemy.Y, fx, fy, range + enemy.Def.Radius))
                {
                    ApplyDamageToEnemy(enemy, damage, fx, fy, true);
                    hitSomething = true;
                }
            }

            for (int i = _activeAnimals.Count - 1; i >= 0; i--)
            {
                AnimalEntity animal = _activeAnimals[i];
                if (!animal.IsAlive)
                {
                    continue;
                }

                if (InAttackArc(_player.X, _player.Y, animal.X, animal.Y, fx, fy, range + animal.Def.Radius))
                {
                    ApplyDamageToAnimal(animal, damage, fx, fy);
                    hitSomething = true;
                }
            }

            // Attack also cracks harvestable resource nodes in front (convenience, weaker than E).
            if (usingItem)
            {
                int slot = _player.SelectedHotbar;
                if (_player.Inventory.WearDurability(slot, 1f))
                {
                    ShowNotice("TOOL BROKE!", 1.6f);
                }
            }

            if (hitSomething)
            {
                QueueSound("hit");
                Shake(1.6f, 0.1f);
                _player.AttackTimer = 0.26f;
            }

            return true;
        }

        /// <summary>Attempts a dodge roll consuming energy and granting brief invulnerability.</summary>
        /// <returns>True when dodge started.</returns>
        public bool TryDodge()
        {
            if (!CanActInWorld() || _player.DodgeTimer > 0f || _player.Energy < SurvivalConfig.DodgeEnergyCost ||
                _player.Energy <= 12f)
            {
                return false;
            }

            float dx = _inputMoveX;
            float dy = _inputMoveY;
            float len = (float) Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.01f)
            {
                dx = FacingVectorX(_player.Facing);
                dy = FacingVectorY(_player.Facing);
                len = 1f;
            }

            _player.DodgeDirX = dx / len;
            _player.DodgeDirY = dy / len;
            _player.DodgeTimer = SurvivalConfig.DodgeDuration;
            _player.InvulnerableTimer = Math.Max(_player.InvulnerableTimer, SurvivalConfig.DodgeInvulnerableEnd);
            _player.Energy = Math.Max(0f, _player.Energy - SurvivalConfig.DodgeEnergyCost);
            _player.AnimState = PlayerAnimState.Dodge;
            _player.AttackTimer = 0f;
            _player.ActionTimer = 0f;
            ReleaseInteractionForAction();
            FacingFromVector(_player.DodgeDirX, _player.DodgeDirY);
            _effects.GroundDust(_player.X, _player.Y, new Color(204, 198, 178, 170), 4);
            QueueSound("ui_click");
            return true;
        }

        /// <summary>
        /// Cans the act in world
        /// </summary>
        /// <returns>The bool</returns>
        private bool CanActInWorld()
        {
            return _screen == SurvivalScreen.Playing && _panel == SurvivalPanel.None && !_placementKind.HasValue &&
                   !_player.Dead && !_player.Sleeping;
        }

        /// <summary>
        /// Updates the player using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePlayer(float deltaTime)
        {
            SurvivalPlayer p = _player;
            if (p.AttackCooldown > 0f)
            {
                p.AttackCooldown = Math.Max(0f, p.AttackCooldown - deltaTime);
            }

            if (p.InvulnerableTimer > 0f)
            {
                p.InvulnerableTimer = Math.Max(0f, p.InvulnerableTimer - deltaTime);
            }

            if (p.AttackTimer > 0f)
            {
                p.AttackTimer = Math.Max(0f, p.AttackTimer - deltaTime);
                if (p.AttackTimer <= 0f && p.AnimState == PlayerAnimState.Attack)
                {
                    p.AnimState = PlayerAnimState.Idle;
                }
            }

            if (p.ActionTimer > 0f)
            {
                p.ActionTimer = Math.Max(0f, p.ActionTimer - deltaTime);
                if (p.ActionTimer <= 0f && (p.AnimState == PlayerAnimState.Build ||
                                            p.AnimState == PlayerAnimState.PickUp ||
                                            p.AnimState == PlayerAnimState.Hurt))
                {
                    p.AnimState = PlayerAnimState.Idle;
                }
            }

            if (p.HurtTimer > 0f)
            {
                p.HurtTimer = Math.Max(0f, p.HurtTimer - deltaTime);
                p.AnimState = PlayerAnimState.Hurt;
                if (p.HurtTimer <= 0f)
                {
                    p.AnimState = PlayerAnimState.Idle;
                }
            }

            UpdatePlayerVitals(deltaTime);
            if (p.Dead)
            {
                UpdateCamera(deltaTime);
                return;
            }

            if (p.DodgeTimer > 0f)
            {
                p.DodgeTimer -= deltaTime;
                float dodgeSpeed = SurvivalConfig.DodgeSpeed;
                float nx = p.X;
                float ny = p.Y;
                TryMoveCircle(ref nx, ref ny, p.DodgeDirX * dodgeSpeed * deltaTime, p.DodgeDirY * dodgeSpeed * deltaTime,
                    SurvivalConfig.PlayerRadius, false);
                p.X = nx;
                p.Y = ny;
                p.AnimState = PlayerAnimState.Dodge;
                if (p.DodgeTimer <= 0f)
                {
                    p.DodgeTimer = 0f;
                    p.AnimState = PlayerAnimState.Idle;
                    _effects.GroundDust(p.X, p.Y, new Color(204, 198, 178, 170), 3);
                }

                UpdateCamera(deltaTime);
                return;
            }

            if (p.HurtTimer > 0f)
            {
                UpdateCamera(deltaTime);
                return;
            }

            if (p.ActionTimer > 0f)
            {
                UpdateCamera(deltaTime);
                return;
            }

            float moveX = _inputMoveX;
            float moveY = _inputMoveY;
            float len = (float) Math.Sqrt(moveX * moveX + moveY * moveY);
            bool moving = len > 0.05f;
            if (moving)
            {
                moveX /= len;
                moveY /= len;
                FacingFromVector(moveX, moveY);
                if (_interactHeld || _fishingActive)
                {
                    ReleaseInteract();
                }
            }

            bool running = moving && _inputRun && p.Energy > 1f && p.Status != PlayerStatus.Exhausted;
            float speed = running ? SurvivalConfig.RunSpeed : SurvivalConfig.WalkSpeed;
            TileType tile = _map.GetTileAtWorld(p.X, p.Y);
            speed *= SurvivalWorldMap.GetTileSpeedFactor(tile);
            if (moving)
            {
                float nx = p.X;
                float ny = p.Y;
                TryMoveCircle(ref nx, ref ny, moveX * speed * deltaTime, moveY * speed * deltaTime,
                    SurvivalConfig.PlayerRadius, false);
                float movedDist = Math.Abs(nx - p.X) + Math.Abs(ny - p.Y);
                p.X = nx;
                p.Y = ny;
                if (p.AnimState != PlayerAnimState.Attack && p.AnimState != PlayerAnimState.Build &&
                    p.AnimState != PlayerAnimState.PickUp)
                {
                    p.AnimState = running && movedDist > 0.001f ? PlayerAnimState.Run : PlayerAnimState.Walk;
                }

                if (running)
                {
                    p.Energy = Math.Max(0f, p.Energy - SurvivalConfig.RunEnergyDrainPerSecond * deltaTime);
                }
                else
                {
                    p.Energy = Math.Min(SurvivalConfig.MaxEnergy, p.Energy + 0.8f * deltaTime);
                }

                UpdateFootsteps(deltaTime, moving, running, tile);
            }
            else
            {
                if (p.AnimState == PlayerAnimState.Idle || p.AnimState == PlayerAnimState.Walk ||
                    p.AnimState == PlayerAnimState.Run)
                {
                    p.AnimState = PlayerAnimState.Idle;
                }

                if (p.Status != PlayerStatus.Exhausted || p.Energy > 12f)
                {
                    p.Energy = Math.Min(SurvivalConfig.MaxEnergy, p.Energy + SurvivalConfig.EnergyRegenPerSecond * deltaTime);
                }

                p.FootstepTimer = 0f;
            }

            UpdateCamera(deltaTime);
        }

        /// <summary>
        /// Updates the player vitals using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePlayerVitals(float deltaTime)
        {
            SurvivalPlayer p = _player;
            p.Hunger = Math.Max(0f, p.Hunger - SurvivalConfig.HungerDrainPerSecond * deltaTime);
            p.Thirst = Math.Max(0f, p.Thirst - SurvivalConfig.ThirstDrainPerSecond * deltaTime);
            p.Energy = Math.Max(0f, Math.Min(SurvivalConfig.MaxEnergy, p.Energy));
            p.Hunger = Math.Min(SurvivalConfig.MaxHunger, p.Hunger);
            p.Thirst = Math.Min(SurvivalConfig.MaxThirst, p.Thirst);

            float targetTemp = SurvivalConfig.NeutralTemperature;
            if (_clock.IsNight)
            {
                targetTemp -= 10f;
            }

            if (_weather.IsRaining)
            {
                targetTemp -= 8f;
            }

            if (IsNearLitFire(p.X, p.Y, 74f))
            {
                targetTemp += 16f;
            }

            p.Temperature += (targetTemp - p.Temperature) * Math.Min(1f, deltaTime * 0.35f);
            p.Temperature = Math.Max(18f, Math.Min(72f, p.Temperature));

            if (p.PoisonTimer > 0f)
            {
                p.PoisonTimer = Math.Max(0f, p.PoisonTimer - deltaTime);
                p.SetHealth(p.Health - 0.8f * deltaTime);
            }

            if (p.Hunger <= 0f)
            {
                p.SetHealth(p.Health - 1.8f * deltaTime);
            }

            if (p.Thirst <= 0f)
            {
                p.SetHealth(p.Health - 2.2f * deltaTime);
            }

            if (p.Hunger > 45f && p.Thirst > 45f && p.PoisonTimer <= 0f && p.Health < SurvivalConfig.MaxHealth)
            {
                p.SetHealth(p.Health + 0.55f * deltaTime);
            }

            if (p.Temperature < 26f && p.Health > 5f)
            {
                p.SetHealth(p.Health - 0.25f * deltaTime);
            }

            if (p.Health <= 0f)
            {
                KillPlayer();
            }
        }

        /// <summary>
        /// Ises the near lit fire using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="radius">The radius</param>
        /// <returns>The bool</returns>
        private bool IsNearLitFire(float x, float y, float radius)
        {
            float r2 = radius * radius;
            for (int i = 0; i < _structures.Count; i++)
            {
                StructureEntity structure = _structures[i];
                if (!structure.IsLitLight)
                {
                    continue;
                }

                float dx = structure.X - x;
                float dy = structure.Y - y;
                if (dx * dx + dy * dy <= r2)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Updates the footsteps using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        /// <param name="moving">The moving</param>
        /// <param name="running">The running</param>
        /// <param name="tile">The tile</param>
        private void UpdateFootsteps(float deltaTime, bool moving, bool running, TileType tile)
        {
            if (!moving)
            {
                return;
            }

            _player.FootstepTimer -= deltaTime;
            if (_player.FootstepTimer > 0f)
            {
                return;
            }

            _player.FootstepTimer = running ? 0.24f : 0.34f;
            string cue;
            Color dustColor;
            switch (tile)
            {
                case TileType.Sand:
                    cue = "step_sand";
                    dustColor = new Color(226, 208, 152, 165);
                    break;
                case TileType.Rock:
                case TileType.Snow:
                    cue = "step_stone";
                    dustColor = new Color(196, 198, 204, 150);
                    break;
                case TileType.Mud:
                    cue = "step_grass";
                    dustColor = new Color(112, 88, 62, 170);
                    break;
                case TileType.ShallowWater:
                    cue = "water_splash";
                    dustColor = new Color(196, 236, 250, 185);
                    _effects.WaterSplash(_player.X, _player.Y + 3f);
                    break;
                default:
                    cue = "step_grass";
                    dustColor = new Color(186, 202, 154, 140);
                    break;
            }

            QueueSound(cue);
            if (tile != TileType.ShallowWater)
            {
                _effects.GroundDust(_player.X, _player.Y, dustColor, running ? 3 : 2);
            }
        }

        /// <summary>
        /// Updates the camera using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateCamera(float deltaTime)
        {
            float halfW = SurvivalConfig.DesignWidth * 0.5f;
            float halfH = SurvivalConfig.DesignHeight * 0.5f;
            float targetX = _player.X;
            float targetY = _player.Y - 4f;
            float blend = 1f - (float) Math.Exp(-7f * deltaTime);
            _cameraX += (targetX - _cameraX) * blend;
            _cameraY += (targetY - _cameraY) * blend;
            _cameraX = Math.Max(halfW, Math.Min(_map.PixelWidth - halfW, _cameraX));
            _cameraY = Math.Max(halfH, Math.Min(_map.PixelHeight - halfH, _cameraY));
        }

        /// <summary>Moves a circle through the world with tile and solid collision sliding.</summary>
        /// <param name="x">X updated.</param>
        /// <param name="y">Y updated.</param>
        /// <param name="dx">Delta X.</param>
        /// <param name="dy">Delta Y.</param>
        /// <param name="radius">Circle radius.</param>
        /// <param name="aquatic">True for fish swimming only in water tiles.</param>
        /// <returns>True when position changed.</returns>
        internal bool TryMoveCircle(ref float x, ref float y, float dx, float dy, float radius, bool aquatic = false)
        {
            float maxStep = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (maxStep <= 0.0001f)
            {
                return false;
            }

            int steps = Math.Max(1, (int) Math.Ceiling(maxStep / 3.5f));
            float sx = dx / steps;
            float sy = dy / steps;
            bool moved = false;
            for (int i = 0; i < steps; i++)
            {
                if (sx != 0f)
                {
                    float nx = x + sx;
                    if (!IsCircleBlocked(nx, y, radius, aquatic))
                    {
                        x = nx;
                        moved = true;
                    }
                }

                if (sy != 0f)
                {
                    float ny = y + sy;
                    if (!IsCircleBlocked(x, ny, radius, aquatic))
                    {
                        y = ny;
                        moved = true;
                    }
                }
            }

            return moved;
        }

        /// <summary>Checks whether a circle at a position is blocked for movement.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="radius">Radius.</param>
        /// <param name="aquatic">Whether the entity only swims in water.</param>
        /// <returns>True when blocked.</returns>
        internal bool IsCircleBlocked(float x, float y, float radius, bool aquatic = false)
        {
            if (x < radius || y < radius || x > _map.PixelWidth - radius || y > _map.PixelHeight - radius)
            {
                return true;
            }

            TileType tile = _map.GetTileAtWorld(x, y);
            if (aquatic)
            {
                return tile != TileType.Water && tile != TileType.ShallowWater;
            }

            if (!SurvivalWorldMap.IsWalkableTile(tile))
            {
                return true;
            }

            for (int i = 0; i < _structures.Count; i++)
            {
                StructureEntity structure = _structures[i];
                if (!structure.IsSolidNow)
                {
                    continue;
                }

                float dx = structure.X - x;
                float dy = structure.Y - y;
                float min = radius + 7f;
                if (dx * dx + dy * dy < min * min)
                {
                    return true;
                }
            }

            for (int i = 0; i < _activeResources.Count; i++)
            {
                ResourceNode node = _activeResources[i];
                if (!node.IsSolidNow)
                {
                    continue;
                }

                float dx = node.X - x;
                float dy = node.Y - y;
                float min = radius + node.Def.CollisionRadius;
                if (dx * dx + dy * dy < min * min)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Returns whether a point is inside any dynamic solid resource/structure expanded by clearance.</summary>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        /// <param name="clearance">Extra clearance.</param>
        /// <returns>True when solid.</returns>
        internal bool IsSolidAtPoint(float x, float y, float clearance)
        {
            for (int i = 0; i < _structures.Count; i++)
            {
                StructureEntity structure = _structures[i];
                if (!structure.IsSolidNow)
                {
                    continue;
                }

                float dx = structure.X - x;
                float dy = structure.Y - y;
                float min = clearance + 7f;
                if (dx * dx + dy * dy < min * min)
                {
                    return true;
                }
            }

            for (int i = 0; i < _activeResources.Count; i++)
            {
                ResourceNode node = _activeResources[i];
                if (!node.IsSolidNow)
                {
                    continue;
                }

                float dx = node.X - x;
                float dy = node.Y - y;
                float min = clearance + node.Def.CollisionRadius;
                if (dx * dx + dy * dy < min * min)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Checks O(1) whether a tile is blocked by a dynamic solid resource/structure.</summary>
        /// <param name="tx">Tile X.</param>
        /// <param name="ty">Tile Y.</param>
        /// <returns>True when blocked.</returns>
        internal bool IsTileBlockedDynamic(int tx, int ty)
        {
            return _dynamicBlockedTiles.Contains(ty * _map.WidthTiles + tx);
        }

        /// <summary>Rebuilds the dynamic tile blocker cache after resources/structures change.</summary>
        internal void RefreshDynamicBlockedTiles()
        {
            _dynamicBlockedTiles.Clear();
            for (int i = 0; i < _activeResources.Count; i++)
            {
                ResourceNode node = _activeResources[i];
                if (!node.IsSolidNow)
                {
                    continue;
                }

                _map.WorldToTile(node.X, node.Y, out int tx, out int ty);
                _dynamicBlockedTiles.Add(ty * _map.WidthTiles + tx);
            }

            for (int i = 0; i < _structures.Count; i++)
            {
                StructureEntity structure = _structures[i];
                if (!structure.IsSolidNow)
                {
                    continue;
                }

                _map.WorldToTile(structure.X, structure.Y, out int tx, out int ty);
                _dynamicBlockedTiles.Add(ty * _map.WidthTiles + tx);
            }
        }

        /// <summary>Returns true when a point lies inside a melee attack arc.</summary>
        /// <param name="ox">Origin X.</param>
        /// <param name="oy">Origin Y.</param>
        /// <param name="tx">Target X.</param>
        /// <param name="ty">Target Y.</param>
        /// <param name="fx">Facing X.</param>
        /// <param name="fy">Facing Y.</param>
        /// <param name="range">Attack reach.</param>
        /// <returns>True when inside the 120 degree arc and range.</returns>
        internal static bool InAttackArc(float ox, float oy, float tx, float ty, float fx, float fy, float range)
        {
            float dx = tx - ox;
            float dy = ty - oy;
            float distSq = dx * dx + dy * dy;
            if (distSq > range * range)
            {
                return false;
            }

            if (distSq <= 8f * 8f)
            {
                return true;
            }

            float dist = (float) Math.Sqrt(distSq);
            float flen = (float) Math.Sqrt(fx * fx + fy * fy);
            if (flen < 0.001f)
            {
                return true;
            }

            float dot = (dx * fx + dy * fy) / (dist * flen);
            dot = Math.Max(-1f, Math.Min(1f, dot));
            return dot >= 0.35f;
        }

        /// <summary>
        /// Facings the vector x using the specified facing
        /// </summary>
        /// <param name="facing">The facing</param>
        /// <returns>The float</returns>
        internal static float FacingVectorX(FacingDirection facing)
        {
            switch (facing)
            {
                case FacingDirection.Left:
                    return -1f;
                case FacingDirection.Right:
                    return 1f;
                default:
                    return 0f;
            }
        }

        /// <summary>
        /// Facings the vector y using the specified facing
        /// </summary>
        /// <param name="facing">The facing</param>
        /// <returns>The float</returns>
        internal static float FacingVectorY(FacingDirection facing)
        {
            switch (facing)
            {
                case FacingDirection.Up:
                    return -1f;
                case FacingDirection.Down:
                    return 1f;
                default:
                    return 0f;
            }
        }

        /// <summary>
        /// Facings the from vector using the specified dx
        /// </summary>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        internal void FacingFromVector(float dx, float dy)
        {
            if (Math.Abs(dx) > Math.Abs(dy))
            {
                _player.Facing = dx < 0f ? FacingDirection.Left : FacingDirection.Right;
            }
            else
            {
                _player.Facing = dy < 0f ? FacingDirection.Up : FacingDirection.Down;
            }
        }

        /// <summary>
        /// Facings the from delta using the specified dx
        /// </summary>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The facing direction</returns>
        internal static FacingDirection FacingFromDelta(float dx, float dy, FacingDirection fallback)
        {
            if (Math.Abs(dx) < 0.001f && Math.Abs(dy) < 0.001f)
            {
                return fallback;
            }

            if (Math.Abs(dx) > Math.Abs(dy))
            {
                return dx < 0f ? FacingDirection.Left : FacingDirection.Right;
            }

            return dy < 0f ? FacingDirection.Up : FacingDirection.Down;
        }

        /// <summary>
        /// Kills the player
        /// </summary>
        private void KillPlayer()
        {
            if (_player.Dead)
            {
                return;
            }

            _player.Dead = true;
            _player.Health = 0f;
            _player.AnimState = PlayerAnimState.Death;
            _player.Sleeping = false;
            _daysSurvived = Math.Max(_daysSurvived, _clock.DayNumber - 1);
            _screen = SurvivalScreen.Death;
            _panel = SurvivalPanel.None;
            _placementKind = null;
            _openStructure = null;
            ReleaseInteractionForAction();
            DeathMenu.Select(0);
            QueueSound("death");
            Shake(4f, 0.35f);
        }

        /// <summary>Attempts to respawn at the last bed respawn point.</summary>
        /// <returns>True when respawned.</returns>
        public bool RespawnAtBed()
        {
            if (!_player.HasRespawnBed)
            {
                return false;
            }

            _player.Dead = false;
            _player.EndSleep();
            _player.X = _player.RespawnX;
            _player.Y = _player.RespawnY;
            _player.SetHealth(60f);
            _player.Hunger = Math.Max(_player.Hunger, 45f);
            _player.Thirst = Math.Max(_player.Thirst, 45f);
            _player.Energy = 60f;
            _player.PoisonTimer = 0f;
            _player.InvulnerableTimer = 2.5f;
            _player.AnimState = PlayerAnimState.Idle;
            _enemies.Clear();
            _drops.Clear();
            _cameraX = _player.X;
            _cameraY = _player.Y;
            _screen = SurvivalScreen.Playing;
            _panel = SurvivalPanel.None;
            _placementKind = null;
            ShowBanner("RESPAWNED AT BED", 2f);
            QueueSound("pickup");
            return true;
        }
    }
}
