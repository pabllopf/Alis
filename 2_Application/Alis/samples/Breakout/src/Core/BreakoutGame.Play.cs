// --------------------------------------------------------------------------
//  File:BreakoutGame.Play.cs
//  Alis: BREAKOUT ULTIMATE ARCADE EDITION - ball substeps, collisions, blocks, drops and lasers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.Breakout
{
    /// <summary>
    /// The breakout game class
    /// </summary>
    public sealed partial class BreakoutGame
    {
        /// <summary>
        /// The color rgba
        /// </summary>
        private static readonly ColorRgba[] MulticolorPalette =
        {
            new ColorRgba(255, 82, 148), new ColorRgba(255, 190, 64), new ColorRgba(112, 240, 156),
            new ColorRgba(78, 214, 255), new ColorRgba(154, 124, 255), new ColorRgba(255, 110, 72)
        };

        /// <summary>
        /// Blocks the color using the specified block
        /// </summary>
        /// <param name="block">The block</param>
        /// <returns>The color rgba</returns>
        public ColorRgba BlockColor(Block block)
        {
            if (block == null) return CurrentLevel.PrimaryColor;
            switch (block.Type)
            {
                case BlockType.Resistant: return CurrentLevel.AccentColor;
                case BlockType.Armored: return new ColorRgba(188, 206, 228);
                case BlockType.Explosive: return new ColorRgba(255, 128, 48);
                case BlockType.Indestructible: return new ColorRgba(106, 118, 138);
                case BlockType.Bonus: return new ColorRgba(255, 214, 88);
                case BlockType.PowerUp: return new ColorRgba(255, 88, 196);
                case BlockType.Regenerative: return new ColorRgba(104, 232, 156);
                case BlockType.Electric: return new ColorRgba(255, 232, 84);
                case BlockType.Multicolor: return MulticolorPalette[Math.Abs(block.ColorPhase) % MulticolorPalette.Length];
                default: return CurrentLevel.PrimaryColor;
            }
        }

        /// <summary>
        /// Updates the balls using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateBalls(float dt)
        {
            if (Balls.Count == 0) { LoseLife(); return; }
            List<Ball> balls = Balls.ToList();
            bool anyLost = false;
            foreach (Ball ball in balls)
            {
                if (!Balls.Contains(ball)) continue;
                if (ball.State == BallState.Stuck) continue;
                if (ball.State == BallState.Lost) { Balls.Remove(ball); anyLost = true; continue; }
                if (ball.PortalCooldown > 0f) ball.PortalCooldown = Math.Max(0f, ball.PortalCooldown - dt);
                if (ball.LastHitTimer > 0f) ball.LastHitTimer = Math.Max(0f, ball.LastHitTimer - dt);
                ball.GlowPhase += dt * 6f;
                float speed = ball.Speed;
                float distance = speed * dt;
                int substeps = Math.Max(1, Math.Min(24, (int)Math.Ceiling(distance / Math.Max(2f, ball.Radius * 0.55f))));
                float subDt = dt / substeps;
                for (int s = 0; s < substeps; s++)
                {
                    if (ball.State != BallState.Active) break;
                    ball.X += ball.VX * subDt;
                    ball.Y += ball.VY * subDt;
                    ResolveBallCollisions(ball);
                    if (ball.State == BallState.Lost || Screen != BreakoutScreen.Playing) break;
                }
                if (ball.State == BallState.Active)
                {
                    BallPhysics.ClampSpeed(ref ball.VX, ref ball.VY, MinBallSpeed, MaxBallSpeed);
                    BallPhysics.EnforceVertical(ref ball.VX, ref ball.VY, MinVerticalRatio, ball.Speed);
                    EffectsSystem.AddTrail(ball, Settings.ShowTrails);
                }
                if (ball.State == BallState.Lost)
                {
                    Balls.Remove(ball);
                    anyLost = true;
                }
            }
            if (anyLost && Balls.Count == 0 && Screen == BreakoutScreen.Playing)
            {
                LoseLife();
            }
        }

        /// <summary>
        /// Resolves the ball collisions using the specified ball
        /// </summary>
        /// <param name="ball">The ball</param>
        private void ResolveBallCollisions(Ball ball)
        {
            float r = ball.Radius;
            if (ball.X - r < 0f)
            {
                ball.X = r;
                if (ball.VX < 0f) BallPhysics.Reflect(ref ball.VX, ref ball.VY, 1f, 0f);
                WallImpact(ball.X, ball.Y);
            }
            if (ball.X + r > FieldWidth)
            {
                ball.X = FieldWidth - r;
                if (ball.VX > 0f) BallPhysics.Reflect(ref ball.VX, ref ball.VY, -1f, 0f);
                WallImpact(ball.X, ball.Y);
            }
            if (ball.Y - r < 0f)
            {
                ball.Y = r;
                if (ball.VY < 0f) BallPhysics.Reflect(ref ball.VX, ref ball.VY, 0f, 1f);
                WallImpact(ball.X, ball.Y);
            }

            // Shield barrier at the bottom.
            if (HasEffect(PowerUpType.Shield) && ball.VY > 0f && ball.Y + r >= ShieldY)
            {
                ball.Y = ShieldY - r - 0.5f;
                ball.VY = -Math.Abs(ball.VY);
                _shieldFlash = 1f;
                Paddle.HitFlash = 0.35f;
                PlayCue("sfx_shield.wav");
                EffectsSystem.SpawnSparkBurst(Particles, ball.X, ShieldY, new ColorRgba(78, 214, 255), Settings.ParticlesEnabled, Rng, 10);
                return;
            }
            if (ball.Y - r > FieldHeight + 12f)
            {
                ball.State = BallState.Lost;
                return;
            }

            // Paddle bounce depends on impact position.
            if (ball.VY > 0f)
            {
                CollisionInfo padHit = BallPhysics.CircleRect(ball.X, ball.Y, r, Paddle.Left, Paddle.Top, Paddle.Width, Paddle.Height);
                if (padHit.Hit)
                {
                    ball.Y = Paddle.Top - r - 0.5f;
                    float hit = (ball.X - Paddle.X) / Math.Max(1f, Paddle.Width * 0.5f);
                    hit = Math.Max(-1f, Math.Min(1f, hit));
                    float angle = hit * MaxBounceAngleDegrees * (float)Math.PI / 180f;
                    float speed = _desiredBallSpeed;
                    ball.VX = (float)Math.Sin(angle) * speed;
                    ball.VY = -(float)Math.Cos(angle) * speed;
                    BallPhysics.EnforceVertical(ref ball.VX, ref ball.VY, 0.5f, speed);
                    BallPhysics.ClampSpeed(ref ball.VX, ref ball.VY, MinBallSpeed, MaxBallSpeed);
                    Paddle.HitFlash = 1f;
                    Paddle.ImpactPulse = 1f;
                    PlayCue("sfx_bounce_paddle.wav");
                    EffectsSystem.SpawnSparkBurst(Particles, ball.X, Paddle.Top, new ColorRgba(94, 224, 255), Settings.ParticlesEnabled, Rng, 8);
                    if (HasEffect(PowerUpType.Magnet))
                    {
                        ball.State = BallState.Stuck;
                        float half = Paddle.Width * 0.5f - r * 0.5f;
                        ball.StuckOffset = Math.Max(-half, Math.Min(half, ball.X - Paddle.X));
                        ball.VX = 0f; ball.VY = 0f;
                        ball.ClearTrail();
                        PlayCue("sfx_toggle.wav");
                    }
                    return;
                }
            }

            if (ResolveBallBlocks(ball)) return;
            if (ResolveBallObstacles(ball)) return;
        }

        /// <summary>
        /// Walls the impact using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void WallImpact(float x, float y)
        {
            PlayCue("sfx_bounce_wall.wav");
            EffectsSystem.SpawnSparkBurst(Particles, x, y, new ColorRgba(180, 230, 255), Settings.ParticlesEnabled, Rng, 4);
        }

        /// <summary>
        /// Resolves the ball blocks using the specified ball
        /// </summary>
        /// <param name="ball">The ball</param>
        /// <returns>The bool</returns>
        private bool ResolveBallBlocks(Ball ball)
        {
            float r = ball.Radius;
            Block hitBlock = null;
            CollisionInfo best = new CollisionInfo();
            float bestScore = float.MaxValue;
            for (int i = 0; i < Blocks.Count; i++)
            {
                Block b = Blocks[i];
                if (!b.Alive || b.SpawnDelay > 0f) continue;
                if (ball.X + r < b.X || ball.X - r > b.Right || ball.Y + r < b.Y || ball.Y - r > b.Bottom) continue;
                CollisionInfo info = BallPhysics.CircleRect(ball.X, ball.Y, r, b.X, b.Y, b.Width, b.Height);
                if (!info.Hit) continue;
                float dx = ball.X - b.CenterX, dy = ball.Y - b.CenterY;
                float d = dx * dx + dy * dy;
                if (d < bestScore) { bestScore = d; best = info; hitBlock = b; }
            }
            if (hitBlock == null) return false;
            bool indestructible = hitBlock.Type == BlockType.Indestructible;
            if (HasEffect(PowerUpType.Fireball) && !indestructible)
            {
                bool destroyed = DamageBlock(hitBlock, 2, false, 1);
                if (destroyed)
                {
                    EffectsSystem.SpawnSparkBurst(Particles, ball.X, ball.Y, new ColorRgba(255, 128, 48), Settings.ParticlesEnabled, Rng, 8);
                    return true;
                }
            }
            ball.X += best.NormalX * (best.Penetration + 0.15f);
            ball.Y += best.NormalY * (best.Penetration + 0.15f);
            BallPhysics.Reflect(ref ball.VX, ref ball.VY, best.NormalX, best.NormalY);
            if (!indestructible)
            {
                if (HasEffect(PowerUpType.Fireball)) DamageBlock(hitBlock, 1, false, 1);
                else DamageBlock(hitBlock, 1, false, 1);
            }
            else
            {
                hitBlock.HitFlash = 0.35f;
                PlayCue("sfx_block_hit.wav");
                EffectsSystem.SpawnSparkBurst(Particles, ball.X, ball.Y, new ColorRgba(160, 180, 208), Settings.ParticlesEnabled, Rng, 5);
            }
            return true;
        }

        /// <summary>
        /// Resolves the ball obstacles using the specified ball
        /// </summary>
        /// <param name="ball">The ball</param>
        /// <returns>The bool</returns>
        private bool ResolveBallObstacles(Ball ball)
        {
            float r = ball.Radius;
            int insideZone = -1;
            for (int i = 0; i < Obstacles.Count; i++)
            {
                Obstacle ob = Obstacles[i];
                if (ob.Type == ObstacleType.Portal)
                {
                    if (ball.PortalCooldown > 0f) continue;
                    float pcx = ob.CenterX, pcy = ob.CenterY;
                    float pr = Math.Min(ob.Width, ob.Height) * 0.5f;
                    float dx = ball.X - pcx, dy = ball.Y - pcy;
                    if (dx * dx + dy * dy <= (pr + r) * (pr + r))
                    {
                        Obstacle linked = null;
                        foreach (Obstacle other in Obstacles) if (other.Id == ob.LinkedObstacleId) { linked = other; break; }
                        if (linked != null)
                        {
                            EffectsSystem.SpawnSparkBurst(Particles, ob.CenterX, ob.CenterY, new ColorRgba(176, 132, 255), Settings.ParticlesEnabled, Rng, 10);
                            ball.X = linked.CenterX;
                            ball.Y = linked.CenterY;
                            ball.PortalCooldown = 0.65f;
                            EffectsSystem.SpawnSparkBurst(Particles, linked.CenterX, linked.CenterY, new ColorRgba(176, 132, 255), Settings.ParticlesEnabled, Rng, 10);
                            PlayCue("sfx_shield.wav");
                            return true;
                        }
                    }
                    continue;
                }
                if (ob.Type == ObstacleType.BounceField)
                {
                    float bcx = ob.CenterX, bcy = ob.CenterY;
                    float br = Math.Min(ob.Width, ob.Height) * 0.5f;
                    float dx = ball.X - bcx, dy = ball.Y - bcy;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist < br + r)
                    {
                        float nx, ny;
                        if (dist < 0.001f) { nx = 0f; ny = -1f; } else { nx = dx / dist; ny = dy / dist; }
                        ball.X = bcx + nx * (br + r + 0.5f);
                        ball.Y = bcy + ny * (br + r + 0.5f);
                        BallPhysics.Reflect(ref ball.VX, ref ball.VY, nx, ny);
                        ball.VX *= ob.Strength; ball.VY *= ob.Strength;
                        BallPhysics.ClampSpeed(ref ball.VX, ref ball.VY, MinBallSpeed, MaxBallSpeed);
                        PlayCue("sfx_bounce_wall.wav");
                        EffectsSystem.SpawnSparkBurst(Particles, ball.X, ball.Y, new ColorRgba(255, 176, 78), Settings.ParticlesEnabled, Rng, 10);
                        return true;
                    }
                    continue;
                }
                if (ob.Type == ObstacleType.SpeedZone)
                {
                    if (ball.X >= ob.X && ball.X <= ob.X + ob.Width && ball.Y >= ob.Y && ball.Y <= ob.Y + ob.Height)
                    {
                        insideZone = ob.Id;
                        if (ball.LastZoneId != ob.Id)
                        {
                            ball.VX *= ob.Strength; ball.VY *= ob.Strength;
                            BallPhysics.ClampSpeed(ref ball.VX, ref ball.VY, MinBallSpeed, MaxBallSpeed);
                            EffectsSystem.SpawnSparkBurst(Particles, ball.X, ball.Y, new ColorRgba(112, 240, 188), Settings.ParticlesEnabled, Rng, 8);
                            PlayCue("sfx_bounce_wall.wav");
                        }
                    }
                    continue;
                }
                if (!ob.IsSolid) continue;
                CollisionInfo info;
                bool rotating = ob.Type == ObstacleType.RotatingBarrier;
                float cos = 1f, sin = 0f;
                if (rotating)
                {
                    cos = (float)Math.Cos(ob.Angle); sin = (float)Math.Sin(ob.Angle);
                    float dx = ball.X - ob.CenterX, dy = ball.Y - ob.CenterY;
                    float lx = dx * cos + dy * sin;
                    float ly = -dx * sin + dy * cos;
                    CollisionInfo local = BallPhysics.CircleRect(lx, ly, r, -ob.Width * 0.5f, -ob.Height * 0.5f, ob.Width, ob.Height);
                    if (!local.Hit) continue;
                    float nlx = lx + local.NormalX * (local.Penetration + 0.15f);
                    float nly = ly + local.NormalY * (local.Penetration + 0.15f);
                    ball.X = ob.CenterX + nlx * cos - nly * sin;
                    ball.Y = ob.CenterY + nlx * sin + nly * cos;
                    float wnx = local.NormalX * cos - local.NormalY * sin;
                    float wny = local.NormalX * sin + local.NormalY * cos;
                    BallPhysics.Reflect(ref ball.VX, ref ball.VY, wnx, wny);
                    PlayCue("sfx_bounce_wall.wav");
                    EffectsSystem.SpawnSparkBurst(Particles, ball.X, ball.Y, new ColorRgba(255, 150, 210), Settings.ParticlesEnabled, Rng, 6);
                    return true;
                }
                info = BallPhysics.CircleRect(ball.X, ball.Y, r, ob.X, ob.Y, ob.Width, ob.Height);
                if (!info.Hit) continue;
                ball.X += info.NormalX * (info.Penetration + 0.15f);
                ball.Y += info.NormalY * (info.Penetration + 0.15f);
                BallPhysics.Reflect(ref ball.VX, ref ball.VY, info.NormalX, info.NormalY);
                PlayCue("sfx_bounce_wall.wav");
                EffectsSystem.SpawnSparkBurst(Particles, ball.X, ball.Y, new ColorRgba(255, 150, 210), Settings.ParticlesEnabled, Rng, 6);
                if (ob.Type == ObstacleType.RotatingBarrier)
                {
                    // Unreachable fallback, kept for defensive compatibility.
                }
                if (ob.Type == ObstacleType.SlidingBlock)
                {
                    // Sliding blocks are solid but not destructible.
                }
                return true;
            }
            ball.LastZoneId = insideZone;
            return false;
        }

        /// <summary>
        /// Damages the block using the specified block
        /// </summary>
        /// <param name="block">The block</param>
        /// <param name="damage">The damage</param>
        /// <param name="chain">The chain</param>
        /// <param name="chainDepth">The chain depth</param>
        /// <returns>The bool</returns>
        public bool DamageBlock(Block block, int damage, bool chain = false, int chainDepth = 0)
        {
            if (block == null || !block.Alive || block.Type == BlockType.Indestructible || damage <= 0) return false;
            block.Hp -= damage;
            block.HitFlash = 1f;
            block.ShakeTimer = 0.22f;
            if (block.Hp > 0)
            {
                if (block.Type == BlockType.Regenerative) block.RegenTimer = 0f;
                PlayCue("sfx_block_hit.wav");
                EffectsSystem.SpawnSparkBurst(Particles, block.CenterX, block.CenterY, BlockColor(block), Settings.ParticlesEnabled, Rng, 5);
                if (!chain) ShakeAmount = Math.Min(1f, ShakeAmount + 0.08f);
                return false;
            }
            DestroyBlock(block, chain, chainDepth);
            return true;
        }

        /// <summary>
        /// Destroys the block using the specified block
        /// </summary>
        /// <param name="block">The block</param>
        /// <param name="chain">The chain</param>
        /// <param name="chainDepth">The chain depth</param>
        private void DestroyBlock(Block block, bool chain, int chainDepth)
        {
            if (block == null || !block.Alive) return;
            block.Alive = false;
            block.Hp = 0;
            block.DestroyAnim = 0.32f;
            BlocksDestroyed++;
            LevelBlocksDestroyed++;
            Combo++;
            if (Combo > MaxCombo) MaxCombo = Combo;
            int points = AddScore(block.BaseScore);
            ColorRgba color = BlockColor(block);
            EffectsSystem.SpawnBlockBurst(Particles, block, color, Settings.ParticlesEnabled, Rng, block.Type == BlockType.Armored ? 28 : 18);
            FloatingTexts.Add(new FloatingText
            {
                X = block.CenterX, Y = block.CenterY, Life = 0.85f, MaxLife = 0.85f, Text = "+" + points,
                Color = color, Scale = 0.95f + Math.Min(0.35f, Combo * 0.03f)
            });
            if (Settings.ScreenShake) ShakeAmount = Math.Min(1.2f, ShakeAmount + (block.Type == BlockType.Explosive ? 0.5f : 0.16f));
            if (block.Type == BlockType.Explosive)
            {
                PlayCue("sfx_explosion.wav");
                EffectsSystem.SpawnExplosion(Particles, block.CenterX, block.CenterY, Settings.ParticlesEnabled, Rng);
                if (chainDepth < 6)
                {
                    List<Block> snapshot = Blocks.ToList();
                    foreach (Block other in snapshot)
                    {
                        if (!other.Alive || other == block || other.Type == BlockType.Indestructible) continue;
                        float dx = other.CenterX - block.CenterX, dy = other.CenterY - block.CenterY;
                        if (dx * dx + dy * dy <= 135f * 135f)
                        {
                            DamageBlock(other, 2, true, chainDepth + 1);
                        }
                    }
                }
            }
            else
            {
                PlayCue("sfx_block_break.wav");
            }
            if (block.Type == BlockType.Electric && chainDepth < 6)
            {
                int shocked = 0;
                List<Block> snapshot = Blocks.ToList();
                foreach (Block other in snapshot)
                {
                    if (!other.Alive || other == block || other.Type == BlockType.Indestructible) continue;
                    float dx = other.CenterX - block.CenterX, dy = other.CenterY - block.CenterY;
                    if (dx * dx + dy * dy <= 190f * 190f && shocked < 4)
                    {
                        shocked++;
                        EffectsSystem.SpawnSparkBurst(Particles, other.CenterX, other.CenterY, new ColorRgba(255, 232, 84), Settings.ParticlesEnabled, Rng, 8);
                        DamageBlock(other, 1, true, chainDepth + 1);
                    }
                }
                FloatingTexts.Add(new FloatingText
                {
                    X = block.CenterX, Y = block.CenterY - 18f, Life = 0.8f, MaxLife = 0.8f, Text = "ZAP!",
                    Color = new ColorRgba(255, 232, 84), Scale = 1f
                });
            }
            if (block.Type == BlockType.PowerUp)
            {
                PowerUpType drop = ChooseDropType(block);
                SpawnDrop(block.CenterX, block.CenterY, drop);
            }
            if (block.Type == BlockType.Bonus)
            {
                FloatingTexts.Add(new FloatingText
                {
                    X = block.CenterX, Y = block.CenterY - 16f, Life = 0.9f, MaxLife = 0.9f, Text = "BONUS!",
                    Color = new ColorRgba(255, 220, 112), Scale = 1f
                });
            }
        }

        /// <summary>
        /// Updates the drops using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateDrops(float dt)
        {
            for (int i = Drops.Count - 1; i >= 0; i--)
            {
                PowerUpDrop drop = Drops[i];
                if (!drop.Active) { Drops.RemoveAt(i); continue; }
                drop.Y += drop.VY * dt;
                drop.Spin += dt * 2.8f;
                drop.Life -= dt;
                if (drop.Life <= 0f || drop.Y - drop.Radius > FieldHeight + 20f)
                {
                    Drops.RemoveAt(i);
                    continue;
                }
                bool caught = drop.X + drop.Radius >= Paddle.Left && drop.X - drop.Radius <= Paddle.Right &&
                              drop.Y + drop.Radius >= Paddle.Top && drop.Y - drop.Radius <= Paddle.Bottom;
                if (caught)
                {
                    PowerUpType type = drop.Type;
                    Drops.RemoveAt(i);
                    CollectPowerUp(type);
                    if (Screen != BreakoutScreen.Playing) return;
                }
            }
        }

        /// <summary>
        /// Updates the lasers using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateLasers(float dt)
        {
            for (int i = Lasers.Count - 1; i >= 0; i--)
            {
                LaserShot shot = Lasers[i];
                if (!shot.Active) { Lasers.RemoveAt(i); continue; }
                shot.Y += shot.VY * dt;
                if (shot.Y < -20f) { Lasers.RemoveAt(i); continue; }
                bool hit = false;
                for (int b = 0; b < Blocks.Count; b++)
                {
                    Block block = Blocks[b];
                    if (!block.Alive || block.SpawnDelay > 0f) continue;
                    CollisionInfo info = BallPhysics.CircleRect(shot.X, shot.Y, shot.Radius, block.X, block.Y, block.Width, block.Height);
                    if (!info.Hit) continue;
                    shot.Active = false;
                    hit = true;
                    DamageBlock(block, 1, false, 1);
                    EffectsSystem.SpawnSparkBurst(Particles, shot.X, shot.Y, new ColorRgba(255, 72, 108), Settings.ParticlesEnabled, Rng, 8);
                    break;
                }
                if (hit || !shot.Active) Lasers.RemoveAt(i);
            }
        }
    }
}
