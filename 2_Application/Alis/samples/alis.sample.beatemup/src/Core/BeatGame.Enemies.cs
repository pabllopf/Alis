// --------------------------------------------------------------------------
//  File:BeatGame.Enemies.cs
//  Alis: NEON RAMPAGE - enemy archetype AI, boss phases, animation event handling
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    /// The beat game class
    /// </summary>
    public sealed partial class BeatGame
    {
        /// <summary>
        /// Updates the enemies using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEnemies(float deltaTime)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                Enemy enemy = _enemies[i];
                if (enemy.State == FighterState.Dead)
                {
                    enemy.Animation.Update(deltaTime);
                    continue;
                }

                if (enemy.IsGrabbing)
                {
                    enemy.Animation.Update(deltaTime);
                    continue;
                }

                if (enemy.AttackCooldown > 0f)
                {
                    enemy.AttackCooldown = Math.Max(0f, enemy.AttackCooldown - deltaTime);
                }

                if (enemy.RetreatTimer > 0f)
                {
                    enemy.RetreatTimer = Math.Max(0f, enemy.RetreatTimer - deltaTime);
                }

                if (enemy.State == FighterState.Hurt || enemy.State == FighterState.Stunned ||
                    enemy.State == FighterState.Knockback || enemy.State == FighterState.Airborne ||
                    enemy.State == FighterState.Recovering ||
                    (enemy.State == FighterState.Falling && enemy.Z <= 0f))
                {
                    UpdateEnemyReaction(enemy, deltaTime);
                    continue;
                }

                if (enemy.State == FighterState.Blocking)
                {
                    enemy.Animation.Update(deltaTime);
                    DrainEnemyAnimationEvents(enemy);
                    enemy.UpdatePhysics(deltaTime);
                    if (enemy.StateTimer <= 0f || Player.State != FighterState.Attacking)
                    {
                        enemy.IsBlocking = false;
                        enemy.EnterNeutral();
                    }

                    continue;
                }

                if (enemy.State == FighterState.Attacking)
                {
                    UpdateEnemyAttack(enemy, deltaTime);
                    continue;
                }

                if (enemy.IsBoss && enemy is Boss boss)
                {
                    UpdateBossAI(boss, deltaTime);
                    continue;
                }

                UpdateRegularEnemyAI(enemy, deltaTime);
            }

            Coordinator.UpdateTokens();
        }

        /// <summary>
        /// Updates the enemy reaction using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEnemyReaction(Enemy enemy, float deltaTime)
        {
            enemy.SuperArmor = false;
            enemy.IsTelegraphing = false;
            enemy.IsCharging = false;
            Coordinator.ReleaseAttackToken(enemy);
            enemy.AiState = MapReactionToAiState(enemy.State);
            enemy.Animation.Update(deltaTime);
            DrainEnemyAnimationEvents(enemy);
            enemy.UpdatePhysics(deltaTime);
            if (enemy.JustLanded)
            {
                Effects.EmitDust(enemy.X, enemy.Y, 1.2f);
                EnqueueSound("sfx_fall", 0.55f);
            }

            if (enemy.State == FighterState.Falling && enemy.Z <= 0f)
            {
                enemy.EnterReaction(FighterState.Recovering, 0.32f, enemy.GetUpAnimation);
            }
            else if (enemy.State == FighterState.Neutral)
            {
                enemy.AiState = EnemyAiState.Chase;
                enemy.PlayAnimation(enemy.IdleAnimation, true);
            }
        }

        /// <summary>
        /// Maps the reaction to ai state using the specified state
        /// </summary>
        /// <param name="state">The state</param>
        /// <returns>The enemy ai state</returns>
        private static EnemyAiState MapReactionToAiState(FighterState state)
        {
            switch (state)
            {
                case FighterState.Hurt:
                    return EnemyAiState.Hurt;
                case FighterState.Stunned:
                    return EnemyAiState.Stunned;
                case FighterState.Knockback:
                    return EnemyAiState.Knockback;
                case FighterState.Airborne:
                case FighterState.Falling:
                    return EnemyAiState.Fall;
                case FighterState.Recovering:
                    return EnemyAiState.GetUp;
                default:
                    return EnemyAiState.Chase;
            }
        }

        /// <summary>
        /// Updates the enemy attack using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEnemyAttack(Enemy enemy, float deltaTime)
        {
            enemy.Animation.Update(deltaTime);
            DrainEnemyAnimationEvents(enemy);
            enemy.UpdatePhysics(deltaTime);

            if (enemy.IsCharging)
            {
                float speed = enemy is Boss boss ? 250f + (boss.Phase - 1) * 55f : 220f;
                enemy.X += enemy.Facing * speed * deltaTime;
                GetWorldBounds(out float minX, out float maxX);
                if (enemy.X <= minX || enemy.X >= maxX)
                {
                    enemy.X = BeatGeometry.Clamp(enemy.X, minX, maxX);
                    enemy.IsCharging = false;
                    enemy.IsTelegraphing = false;
                    enemy.CancelAttack();
                    enemy.SuperArmor = false;
                    enemy.EnterReaction(FighterState.Stunned, 0.55f, enemy.HurtAnimation);
                    Coordinator.ReleaseAttackToken(enemy);
                    Effects.EmitDust(enemy.X, enemy.Y, 2.2f);
                    EnqueueSound("sfx_hit_prop", 0.6f);
                    Camera.Shake(5f, 0.2f);
                    return;
                }
            }

            if (enemy.CurrentAttack != null && enemy.IsTelegraphing &&
                enemy.Animation.Frame >= enemy.CurrentAttack.ActiveStartFrame)
            {
                enemy.IsTelegraphing = false;
            }

            if (!enemy.Animation.Finished)
            {
                return;
            }

            FinishEnemyAttack(enemy);
        }

        /// <summary>
        /// Finishes the enemy attack using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        private void FinishEnemyAttack(Enemy enemy)
        {
            AttackId finished = enemy.SelectedAttack;
            enemy.CancelAttack();
            enemy.IsTelegraphing = false;
            enemy.IsCharging = false;
            enemy.SuperArmor = false;
            Coordinator.ReleaseAttackToken(enemy);
            enemy.State = FighterState.Neutral;
            enemy.PlayAnimation(enemy.IdleAnimation, true);

            float cooldown;
            if (enemy is Boss boss)
            {
                cooldown = boss.Phase >= 3 ? 0.42f : boss.Phase == 2 ? 0.68f : 0.95f;
                boss.PatternTimer = cooldown;
                boss.AiState = EnemyAiState.Approach;
                return;
            }

            switch (enemy.Kind)
            {
                case EnemyKind.Runner:
                    cooldown = 0.65f;
                    enemy.RetreatTimer = 0.6f;
                    enemy.FlankSide = -enemy.FlankSide;
                    break;
                case EnemyKind.Bruiser:
                    cooldown = 1.7f;
                    break;
                case EnemyKind.Grappler:
                    cooldown = 1.7f;
                    enemy.RetreatTimer = 0.65f;
                    break;
                default:
                    cooldown = 1.1f;
                    break;
            }

            cooldown *= 0.82f + NextAiFloat() * 0.4f;
            enemy.AttackCooldown = cooldown;
            enemy.AiState = EnemyAiState.Approach;
            if (finished == AttackId.EnemyGrab)
            {
                enemy.RetreatTimer = Math.Max(enemy.RetreatTimer, 0.7f);
            }
        }

        /// <summary>
        /// Updates the regular enemy ai using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateRegularEnemyAI(Enemy enemy, float deltaTime)
        {
            float dx = Player.X - enemy.X;
            float dy = Player.Y - enemy.Y;
            float absDx = Math.Abs(dx);
            float absDy = Math.Abs(dy);
            if (absDx > 2f)
            {
                enemy.Facing = dx >= 0f ? 1 : -1;
            }

            // Guard reaction: basic thugs occasionally raise block when the player swings nearby.
            if (enemy.Kind == EnemyKind.StreetThug && enemy.AttackCooldown <= 0f && absDx < 118f &&
                absDy < 44f && Player.State == FighterState.Attacking && NextAiFloat() < 0.045f)
            {
                enemy.AiState = EnemyAiState.Block;
                enemy.State = FighterState.Blocking;
                enemy.IsBlocking = true;
                enemy.StateTimer = 0.55f;
                enemy.PlayAnimation(AnimationId.EnemyBlock, true);
                enemy.Animation.Update(deltaTime);
                DrainEnemyAnimationEvents(enemy);
                return;
            }

            if (enemy.RetreatTimer > 0f)
            {
                enemy.AiState = EnemyAiState.Retreat;
                float awayX = enemy.X - Player.X;
                float awayDirection = Math.Abs(awayX) > 0.5f ? Math.Sign(awayX) : -enemy.Facing;
                float targetX = enemy.X + awayDirection * 54f;
                float targetY = BeatConfig.LaneCenter + (enemy.PreferredOffsetY < 0f ? 55f : -55f);
                MoveEnemyToward(enemy, targetX, targetY, 0.9f, deltaTime);
                enemy.PlayAnimation(AnimationId.EnemyWalk);
                enemy.Animation.Update(deltaTime);
                DrainEnemyAnimationEvents(enemy);
                enemy.UpdatePhysics(deltaTime);
                return;
            }

            float attackRangeX;
            float attackRangeY = 34f;
            switch (enemy.Kind)
            {
                case EnemyKind.Runner:
                    attackRangeX = 70f;
                    break;
                case EnemyKind.Bruiser:
                    attackRangeX = 92f;
                    attackRangeY = 38f;
                    break;
                case EnemyKind.Grappler:
                    attackRangeX = 52f;
                    attackRangeY = 30f;
                    break;
                default:
                    attackRangeX = 76f;
                    break;
            }

            bool aligned = absDx <= attackRangeX && absDy <= attackRangeY;
            if (aligned && enemy.CanAttackNow && Coordinator.RequestAttackToken(enemy))
            {
                AttackId attackId;
                if (enemy.Kind == EnemyKind.Runner)
                {
                    attackId = AttackId.EnemyLight;
                }
                else if (enemy.Kind == EnemyKind.Bruiser)
                {
                    attackId = AttackId.EnemyHeavy;
                }
                else if (enemy.Kind == EnemyKind.Grappler)
                {
                    attackId = AttackId.EnemyGrab;
                }
                else
                {
                    attackId = AttackId.EnemyLight;
                }

                BeginEnemyAttack(enemy, attackId);
                enemy.Animation.Update(deltaTime);
                DrainEnemyAnimationEvents(enemy);
                return;
            }

            if (enemy.HasAttackToken && !aligned)
            {
                // Holding a token while repositioning; release it if another enemy is waiting after a beat.
                if (NextAiFloat() < 0.004f)
                {
                    Coordinator.ReleaseAttackToken(enemy);
                }
            }

            float targetOffsetX = enemy.Kind == EnemyKind.Grappler ? 34f :
                enemy.Kind == EnemyKind.Bruiser ? 78f : enemy.Kind == EnemyKind.Runner ? 48f : 54f;
            float targetXPoint = Player.X + enemy.FlankSide * targetOffsetX;
            float targetYPoint = BeatGeometry.Clamp(Player.Y + enemy.PreferredOffsetY, BeatConfig.LaneTop + 10f,
                BeatConfig.LaneBottom - 10f);
            float speedFactor = enemy.Kind == EnemyKind.Runner ? 1.15f : enemy.Kind == EnemyKind.Bruiser ? 0.78f : 1f;
            float distanceToSlot = Math.Abs(targetXPoint - enemy.X) + Math.Abs(targetYPoint - enemy.Y);
            if (distanceToSlot > 12f)
            {
                enemy.AiState = absDx > attackRangeX ? EnemyAiState.Chase : EnemyAiState.Approach;
                MoveEnemyToward(enemy, targetXPoint, targetYPoint, speedFactor, deltaTime);
                enemy.PlayAnimation(AnimationId.EnemyWalk);
            }
            else
            {
                enemy.AiState = EnemyAiState.Approach;
                enemy.PlayAnimation(AnimationId.EnemyIdle);
            }

            enemy.Animation.Update(deltaTime);
            DrainEnemyAnimationEvents(enemy);
            enemy.UpdatePhysics(deltaTime);
        }

        /// <summary>
        /// Updates the boss ai using the specified boss
        /// </summary>
        /// <param name="boss">The boss</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateBossAI(Boss boss, float deltaTime)
        {
            if (boss.InIntro)
            {
                boss.IntroTimer = Math.Max(0f, boss.IntroTimer - deltaTime);
                boss.InvulnerableTimer = 0.12f;
                boss.Facing = Player.X >= boss.X ? 1 : -1;
                boss.PlayAnimation(AnimationId.BossIdle);
                boss.Animation.Update(deltaTime);
                boss.UpdatePhysics(deltaTime);
                if (boss.IntroTimer <= 0f)
                {
                    _bossIntroActive = false;
                    boss.AttackCooldown = 0.5f;
                    boss.PatternTimer = 0.5f;
                    EnqueueSound("sfx_boss_roar", 0.95f);
                    Effects.EmitShockwave(boss.X, boss.Y, 150f, new Color(255, 90, 80, 255));
                    Camera.Shake(8f, 0.4f);
                }

                return;
            }

            int desiredPhase = boss.HealthRatio > 0.66f ? 1 : boss.HealthRatio > 0.33f ? 2 : 3;
            if (desiredPhase > boss.Phase)
            {
                boss.Phase = desiredPhase;
                boss.AttackCooldown = 0.25f;
                boss.PatternTimer = 0.25f;
                if (boss.Phase == 2)
                {
                    _bannerText = "THE EXECUTIONER - PHASE 2";
                    _bannerTimer = 1.4f;
                    EnqueueSound("sfx_boss_roar", 0.8f);
                    Camera.Shake(5f, 0.3f);
                    Effects.EmitShockwave(boss.X, boss.Y, 130f, new Color(255, 120, 70, 255));
                }
                else if (boss.Phase == 3 && !boss.RageTriggered)
                {
                    boss.RageTriggered = true;
                    boss.RageFlashTimer = 1.2f;
                    _bannerText = "RAGE MODE";
                    _bannerTimer = 1.4f;
                    EnqueueSound("sfx_boss_roar", 1f);
                    Camera.Shake(10f, 0.5f);
                    if (Coordinator.RequestAttackToken(boss))
                    {
                        BeginEnemyAttack(boss, AttackId.BossRageShockwave);
                        boss.Animation.Update(deltaTime);
                        DrainEnemyAnimationEvents(boss);
                    }
                    else
                    {
                        boss.PatternTimer = 0.3f;
                    }

                    return;
                }
            }

            if (boss.RageFlashTimer > 0f)
            {
                boss.RageFlashTimer = Math.Max(0f, boss.RageFlashTimer - deltaTime);
            }

            float dx = Player.X - boss.X;
            float dy = Player.Y - boss.Y;
            float absDx = Math.Abs(dx);
            float absDy = Math.Abs(dy);
            if (absDx > 2f)
            {
                boss.Facing = dx >= 0f ? 1 : -1;
            }

            boss.PatternTimer -= deltaTime;
            if (boss.PatternTimer > 0f || boss.AttackCooldown > 0f)
            {
                float targetX = Player.X - boss.Facing * 110f;
                float targetY = Player.Y;
                if (absDx > 120f || absDy > 30f)
                {
                    float speed = boss.Phase == 3 ? 1.5f : boss.Phase == 2 ? 1.25f : 1f;
                    MoveEnemyToward(boss, targetX, targetY, speed, deltaTime);
                    boss.PlayAnimation(AnimationId.BossWalk);
                }
                else
                {
                    boss.PlayAnimation(AnimationId.BossIdle);
                }

                boss.Animation.Update(deltaTime);
                DrainEnemyAnimationEvents(boss);
                boss.UpdatePhysics(deltaTime);
                return;
            }

            if (!Coordinator.RequestAttackToken(boss))
            {
                boss.PatternTimer = 0.25f;
                return;
            }

            AttackId choice = ChooseBossAttack(boss, absDx, absDy);
            BeginEnemyAttack(boss, choice);
            boss.Animation.Update(deltaTime);
            DrainEnemyAnimationEvents(boss);
        }

        /// <summary>
        /// Chooses the boss attack using the specified boss
        /// </summary>
        /// <param name="boss">The boss</param>
        /// <param name="absDx">The abs dx</param>
        /// <param name="absDy">The abs dy</param>
        /// <returns>The pick</returns>
        private AttackId ChooseBossAttack(Boss boss, float absDx, float absDy)
        {
            if (boss.Phase >= 3 && boss.PatternIndex % 5 == 0)
            {
                boss.PatternIndex++;
                return AttackId.BossRageShockwave;
            }

            if (absDx > 250f)
            {
                boss.PatternIndex++;
                return AttackId.BossChargeAttack;
            }

            if (absDy > 46f && absDx > 120f && boss.Phase >= 2)
            {
                boss.PatternIndex++;
                return AttackId.BossChargeAttack;
            }

            if (boss.Phase == 1)
            {
                bool useSlam = boss.PatternIndex % 2 == 1 && absDx < 130f;
                boss.PatternIndex++;
                return useSlam ? AttackId.BossGroundSlam : AttackId.BossHeavyPunch;
            }

            if (boss.Phase == 2)
            {
                AttackId[] pattern2 = { AttackId.BossDoubleStrike, AttackId.BossHeavyPunch, AttackId.BossGroundSlam, AttackId.BossDoubleStrike };
                AttackId pick = pattern2[boss.PatternIndex % pattern2.Length];
                boss.PatternIndex++;
                if (pick == AttackId.BossGroundSlam && absDx > 160f)
                {
                    return AttackId.BossDoubleStrike;
                }

                return pick;
            }

            AttackId[] pattern3 = { AttackId.BossDoubleStrike, AttackId.BossGroundSlam, AttackId.BossChargeAttack, AttackId.BossHeavyPunch };
            AttackId pick3 = pattern3[boss.PatternIndex % pattern3.Length];
            boss.PatternIndex++;
            if (pick3 == AttackId.BossGroundSlam && absDx > 150f)
            {
                return AttackId.BossDoubleStrike;
            }

            return pick3;
        }

        /// <summary>
        /// Begins the enemy attack using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="attackId">The attack id</param>
        private void BeginEnemyAttack(Enemy enemy, AttackId attackId)
        {
            AttackDefinition attack = AttackCatalog.Get(attackId);
            enemy.SelectedAttack = attackId;
            enemy.AiState = EnemyAiState.Attack;
            enemy.Animation.ClearEvents();
            enemy.BeginAttack(attack);
            enemy.IsTelegraphing = attack.TelegraphTime > 0f;
            enemy.IsCharging = false;
            if (!enemy.IsBoss && enemy.Kind == EnemyKind.Bruiser && attackId == AttackId.EnemyHeavy)
            {
                enemy.SuperArmor = true;
            }

            if (enemy.IsBoss)
            {
                enemy.SuperArmor = false;
            }
        }

        /// <summary>
        /// Drains the enemy animation events using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        private void DrainEnemyAnimationEvents(Enemy enemy)
        {
            List<string> events = enemy.Animation.DrainEvents();
            for (int i = 0; i < events.Count; i++)
            {
                switch (events[i])
                {
                    case "HitboxOn":
                        enemy.SetHitboxActive(true);
                        enemy.IsTelegraphing = false;
                        break;
                    case "HitboxOff":
                        enemy.SetHitboxActive(false);
                        break;
                    case "Telegraph":
                        enemy.IsTelegraphing = true;
                        break;
                    case "Swing":
                        if (enemy.CurrentAttack != null)
                        {
                            EnqueueSound(enemy.IsBoss ? "sfx_dash" : "sfx_ui_move", enemy.IsBoss ? 0.5f : 0.25f);
                        }

                        break;
                    case "Shockwave":
                        Effects.EmitShockwave(enemy.X + enemy.Facing * 24f, enemy.Y, enemy is Boss boss ? 130f + boss.Phase * 16f : 110f,
                            new Color(255, 164, 84, 255));
                        Camera.Shake(enemy.IsBoss ? 6f : 3.5f, 0.22f);
                        EnqueueSound("sfx_hit_heavy", 0.55f);
                        break;
                    case "ChargeStart":
                        enemy.IsCharging = true;
                        EnqueueSound("sfx_dash", 0.7f);
                        break;
                    case "ChargeEnd":
                        enemy.IsCharging = false;
                        break;
                    case "Footstep":
                        Effects.EmitDust(enemy.X, enemy.Y, enemy.Kind == EnemyKind.Bruiser || enemy.IsBoss ? 0.8f : 0.45f);
                        break;
                }
            }
        }

        /// <summary>
        /// Moves the enemy toward using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="targetX">The target</param>
        /// <param name="targetY">The target</param>
        /// <param name="speedFactor">The speed factor</param>
        /// <param name="deltaTime">The delta time</param>
        private void MoveEnemyToward(Enemy enemy, float targetX, float targetY, float speedFactor, float deltaTime)
        {
            float dx = targetX - enemy.X;
            float dy = targetY - enemy.Y;
            float absDx = Math.Abs(dx);
            float absDy = Math.Abs(dy);
            if (absDx > 3f)
            {
                float step = enemy.Speed * speedFactor * deltaTime;
                if (step > absDx)
                {
                    step = absDx;
                }

                enemy.X += Math.Sign(dx) * step;
            }

            if (absDy > 2f)
            {
                float stepY = enemy.DepthSpeed * speedFactor * deltaTime;
                if (stepY > absDy)
                {
                    stepY = absDy;
                }

                enemy.Y += Math.Sign(dy) * stepY;
            }
        }

        /// <summary>
        /// Nexts the ai float
        /// </summary>
        /// <returns>The float</returns>
        private float NextAiFloat()
        {
            _aiRng = _aiRng * 1664525u + 1013904223u;
            return (float) (_aiRng & 0x00FFFFFFu) / 16777215f;
        }

        /// <summary>
        /// Spawns the enemy using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="spawnSide">The spawn side</param>
        /// <returns>The enemy</returns>
        private Enemy SpawnEnemy(EnemyKind kind, float x, float y, int spawnSide)
        {
            Enemy enemy = kind == EnemyKind.Boss ? new Boss() : new Enemy(kind);
            enemy.X = BeatGeometry.Clamp(x, BeatConfig.StageLeft, Math.Max(BeatConfig.StageLeft + 100f, CurrentLevel.Width));
            enemy.Y = BeatGeometry.Clamp(y, BeatConfig.LaneTop + 12f, BeatConfig.LaneBottom - 12f);
            enemy.Facing = Player.X >= enemy.X ? 1 : -1;
            enemy.FlankSide = spawnSide < 0 ? -1f : 1f;
            enemy.PreferredOffsetX = kind == EnemyKind.Grappler ? 34f : kind == EnemyKind.Bruiser ? 78f :
                kind == EnemyKind.Runner ? 48f : kind == EnemyKind.Boss ? 110f : 56f;
            enemy.PreferredOffsetY = ((Math.Abs(y - BeatConfig.LaneCenter) > 20f) ? Math.Sign(y - BeatConfig.LaneCenter) : 0) * 28f;
            enemy.AttackCooldown = 0.65f + NextAiFloat() * 0.55f;
            enemy.AiState = EnemyAiState.Chase;
            _enemies.Add(enemy);
            Effects.EmitDust(enemy.X, enemy.Y, enemy.IsBoss ? 1.8f : 0.9f);
            if (enemy is Boss boss)
            {
                boss.IntroTimer = 1.8f;
                boss.IntroStarted = true;
                _bossIntroActive = true;
                _bannerText = "THE EXECUTIONER";
                _bannerTimer = 2.1f;
                EnqueueSound("sfx_combat_start", 0.9f);
                Camera.Shake(4f, 0.35f);
            }

            return enemy;
        }
    }
}
