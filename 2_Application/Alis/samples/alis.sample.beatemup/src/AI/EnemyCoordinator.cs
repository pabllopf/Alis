// --------------------------------------------------------------------------
//  File:EnemyCoordinator.cs
//  Alis: NEON RAMPAGE - attack tokens, target selection and anti-clumping separation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Coordinates simultaneous enemies: limits how many can attack at once (attack tokens),
    ///     finds targets, keeps personal space between enemies and pushes bodies apart so they do
    ///     not stack on the same pixel.
    /// </summary>
    public sealed class EnemyCoordinator
    {
        /// <summary>
        /// The game
        /// </summary>
        private readonly BeatGame _game;

        /// <summary>Initializes the coordinator.</summary>
        /// <param name="game">Owning simulation.</param>
        public EnemyCoordinator(BeatGame game)
        {
            _game = game;
            MaxAttackers = BeatConfig.MaxEnemyAttackers;
        }

        /// <summary>Gets or sets the maximum number of enemies allowed to attack simultaneously.</summary>
        public int MaxAttackers { get; set; }

        /// <summary>Gets the current number of attack tokens held.</summary>
        public int ActiveAttackTokens
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _game.Enemies.Count; i++)
                {
                    Enemy enemy = _game.Enemies[i];
                    if (enemy.IsAlive && enemy.HasAttackToken)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Finds the nearest living enemy to a point.</summary>
        /// <param name="x">Reference X.</param>
        /// <param name="y">Reference Y.</param>
        /// <param name="maxDistance">Maximum distance; negative means unlimited.</param>
        /// <returns>Nearest enemy or null.</returns>
        public Enemy FindNearestEnemy(float x, float y, float maxDistance)
        {
            Enemy best = null;
            float bestDistance = maxDistance > 0f ? maxDistance * maxDistance : float.MaxValue;
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                Enemy enemy = _game.Enemies[i];
                if (!enemy.IsAlive || enemy.State == FighterState.Dead)
                {
                    continue;
                }

                float dx = enemy.X - x;
                float dy = (enemy.Y - y) * 1.35f;
                float distance = dx * dx + dy * dy;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = enemy;
                }
            }

            return best;
        }

        /// <summary>Attempts to give an enemy permission to start a telegraphed attack.</summary>
        /// <param name="enemy">Enemy requesting a token.</param>
        /// <returns>True when the enemy may attack.</returns>
        public bool RequestAttackToken(Enemy enemy)
        {
            if (enemy == null || !enemy.IsAlive)
            {
                return false;
            }

            if (enemy.HasAttackToken)
            {
                return true;
            }

            if (ActiveAttackTokens >= Math.Max(1, MaxAttackers))
            {
                return false;
            }

            enemy.HasAttackToken = true;
            return true;
        }

        /// <summary>Releases an enemy's attack token.</summary>
        /// <param name="enemy">Enemy releasing the token.</param>
        public void ReleaseAttackToken(Enemy enemy)
        {
            if (enemy != null)
            {
                enemy.HasAttackToken = false;
                enemy.IsTelegraphing = false;
            }
        }

        /// <summary>Releases all tokens (wave reset, respawn, level change).</summary>
        public void ResetTokens()
        {
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                _game.Enemies[i].HasAttackToken = false;
                _game.Enemies[i].IsTelegraphing = false;
            }
        }

        /// <summary>Releases tokens held by dead, hurt or idle enemies.</summary>
        public void UpdateTokens()
        {
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                Enemy enemy = _game.Enemies[i];
                if (!enemy.HasAttackToken)
                {
                    continue;
                }

                bool stillUsing = enemy.IsAlive && (enemy.State == FighterState.Attacking || enemy.IsTelegraphing ||
                                                   enemy.AiState == EnemyAiState.Attack || enemy.IsGrabbing);
                if (!stillUsing)
                {
                    ReleaseAttackToken(enemy);
                }
            }
        }

        /// <summary>
        ///     Pushes overlapping enemies apart and keeps enemies from standing inside the player.
        ///     Large brutes and the boss resist being moved by smaller enemies.
        /// </summary>
        /// <param name="deltaTime">Frame seconds (reserved for future soft push tuning).</param>
        public void UpdateSeparation(float deltaTime)
        {
            if (_game.Enemies.Count < 1)
            {
                return;
            }

            _game.GetWorldBounds(out float minX, out float maxX);
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                Enemy a = _game.Enemies[i];
                if (!a.IsAlive || a.IsGrabbing || a.State == FighterState.Knockback || a.State == FighterState.Airborne)
                {
                    continue;
                }

                for (int j = i + 1; j < _game.Enemies.Count; j++)
                {
                    Enemy b = _game.Enemies[j];
                    if (!b.IsAlive || b.IsGrabbing || b.State == FighterState.Knockback || b.State == FighterState.Airborne)
                    {
                        continue;
                    }

                    if (a.State == FighterState.Attacking && b.State == FighterState.Attacking)
                    {
                        continue;
                    }

                    float dx = b.X - a.X;
                    float dy = (b.Y - a.Y) * 1.15f;
                    float distance = (float) Math.Sqrt(dx * dx + dy * dy);
                    float minDistance = (a.BodyRadius + b.BodyRadius) * 0.95f;
                    if (distance >= minDistance)
                    {
                        continue;
                    }

                    float nx;
                    float ny;
                    if (distance < 0.001f)
                    {
                        nx = (a.Id % 2 == 0) ? 1f : -1f;
                        ny = 0.2f;
                    }
                    else
                    {
                        nx = dx / distance;
                        ny = dy / distance;
                    }

                    float overlap = (minDistance - distance) * 0.5f;
                    float weightA = 1f / Math.Max(0.35f, a.BodyRadius);
                    float weightB = 1f / Math.Max(0.35f, b.BodyRadius);
                    float total = weightA + weightB;
                    float pushA = overlap * (weightB / total);
                    float pushB = overlap * (weightA / total);
                    a.X -= nx * pushA;
                    a.Y -= ny * pushA;
                    b.X += nx * pushB;
                    b.Y += ny * pushB;
                }

                if (_game.Player.IsAlive && _game.Player.State != FighterState.Grabbed)
                {
                    float dx = a.X - _game.Player.X;
                    float dy = (a.Y - _game.Player.Y) * 1.1f;
                    float distance = (float) Math.Sqrt(dx * dx + dy * dy);
                    float minDistance = (a.BodyRadius + _game.Player.BodyRadius) * 0.86f;
                    if (distance < minDistance && distance > 0.001f)
                    {
                        float push = minDistance - distance;
                        a.X += dx / distance * push * 0.65f;
                        a.Y += dy / distance * push * 0.45f;
                    }
                }

                a.X = BeatGeometry.Clamp(a.X, minX, maxX);
                a.Y = BeatGeometry.Clamp(a.Y, BeatConfig.LaneTop, BeatConfig.LaneBottom);
            }
        }
    }
}
