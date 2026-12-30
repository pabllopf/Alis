using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Alis.Sample.Breakout.Tests
{
    /// <summary>
    /// The physics and blocks tests class
    /// </summary>
    public sealed class PhysicsAndBlocksTests
    {
        /// <summary>
        /// Temps the dir
        /// </summary>
        /// <returns>The string</returns>
        private static string TempDir() => Path.Combine(Path.GetTempPath(), "BreakoutTests", Guid.NewGuid().ToString("N"));

        /// <summary>
        /// Sandboxes the anchor
        /// </summary>
        /// <param name="anchor">The anchor</param>
        /// <returns>The </returns>
        private static BreakoutGame Sandbox(bool anchor = true)
        {
            BreakoutGame g = new BreakoutGame(TempDir());
            g.StartClassic();
            g.Blocks.Clear();
            g.Obstacles.Clear();
            g.PowerUpTimers.Clear();
            g.Drops.Clear();
            g.Lasers.Clear();
            g.Particles.Clear();
            g.FloatingTexts.Clear();
            if (anchor)
                g.Blocks.Add(new Block { Id = 9001, Type = BlockType.Basic, X = 880, Y = 30, Width = 40, Height = 26, Hp = 1, MaxHp = 1, Alive = true, BaseScore = 10 });
            return g;
        }

        /// <summary>
        /// Adds the ball using the specified g
        /// </summary>
        /// <param name="g">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="vx">The vx</param>
        /// <param name="vy">The vy</param>
        /// <returns>The </returns>
        private static Ball AddBall(BreakoutGame g, float x, float y, float vx, float vy)
        {
            Ball b = new Ball { X = x, Y = y, VX = vx, VY = vy, Radius = 8f, State = BallState.Active };
            g.Balls.Add(b);
            return b;
        }

        /// <summary>
        /// Adds the block using the specified g
        /// </summary>
        /// <param name="g">The </param>
        /// <param name="type">The type</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="hp">The hp</param>
        /// <param name="maxHp">The max hp</param>
        /// <param name="score">The score</param>
        /// <returns>The </returns>
        private static Block AddBlock(BreakoutGame g, BlockType type, float x, float y, int hp, int maxHp, int score)
        {
            Block b = new Block
            {
                Id = g.Blocks.Count + 100, Type = type, X = x, Y = y, Width = 64, Height = 26,
                Hp = hp, MaxHp = maxHp, Alive = true, BaseScore = score, RegenInterval = 5.5f
            };
            g.Blocks.Add(b);
            return b;
        }

        /// <summary>
        /// Steps the g
        /// </summary>
        /// <param name="g">The </param>
        /// <param name="steps">The steps</param>
        private static void Step(BreakoutGame g, int steps)
        {
            for (int i = 0; i < steps; i++) g.StepFixed(BreakoutGame.FixedStep);
        }

        /// <summary>
        /// Tests that paddle should move with keyboard and mouse and clamp
        /// </summary>
        [Fact]
        public void Paddle_ShouldMoveWithKeyboardAndMouseAndClamp()
        {
            BreakoutGame g = Sandbox();
            g.Paddle.X = 480f;
            g.SetPaddleControl(false, true);
            Step(g, 120);
            Assert.True(g.Paddle.X > 500f);
            Assert.True(g.Paddle.X <= BreakoutGame.FieldWidth - g.Paddle.Width * 0.5f + 0.01f);
            g.SetPaddleControl(false, false);
            Step(g, 120);
            Assert.InRange(g.Paddle.Velocity, -1f, 1f);

            g.SetPaddleMouse(150f, true);
            Step(g, 120);
            Assert.InRange(g.Paddle.X, 150f, 260f);
            g.SetPaddleMouse(-500f, true);
            Step(g, 600);
            Assert.Equal(g.Paddle.Width * 0.5f, g.Paddle.X, 3);
            g.SetPaddleControl(false, true);
            Step(g, 1200);
            Assert.Equal(BreakoutGame.FieldWidth - g.Paddle.Width * 0.5f, g.Paddle.X, 3);
        }

        /// <summary>
        /// Tests that launch and paddle bounce should depend on impact position
        /// </summary>
        [Fact]
        public void LaunchAndPaddleBounce_ShouldDependOnImpactPosition()
        {
            BreakoutGame g = Sandbox();
            Ball stuck = g.Balls[0];
            Assert.Equal(BallState.Stuck, stuck.State);
            g.LaunchBalls();
            Assert.Equal(BallState.Active, stuck.State);
            Assert.True(stuck.VY < 0f);
            Assert.Equal(1, g.Launches);

            for (int mode = -1; mode <= 1; mode++)
            {
                BreakoutGame p = Sandbox();
                p.Paddle.X = 480f;
                p.Balls.Clear();
                Ball b = AddBall(p, p.Paddle.X + mode * 42f, p.Paddle.Top - 34f, 0f, 300f);
                for (int i = 0; i < 40 && b.VY > 0f; i++) p.StepFixed(BreakoutGame.FixedStep);
                Assert.True(b.VY < 0f);
                if (mode < 0) Assert.True(b.VX < -20f, "left edge should angle left");
                else if (mode > 0) Assert.True(b.VX > 20f, "right edge should angle right");
                else Assert.InRange(b.VX, -40f, 40f);
                Assert.True(Math.Abs(b.VY) >= b.Speed * 0.45f, "bounce must keep a safe vertical component");
                Assert.True(b.Y <= p.Paddle.Top - b.Radius + 1f);
            }
        }

        /// <summary>
        /// Tests that walls top and shield should reflect ball
        /// </summary>
        [Fact]
        public void WallsTopAndShield_ShouldReflectBall()
        {
            BreakoutGame g = Sandbox();
            g.Balls.Clear();
            Ball b = AddBall(g, 12f, 200f, -240f, 60f);
            Step(g, 3);
            Assert.True(b.X >= b.Radius - 0.01f);
            Assert.True(b.VX > 0f);
            b.X = BreakoutGame.FieldWidth - 12f; b.Y = 200f; b.VX = 240f; b.VY = 40f;
            Step(g, 3);
            Assert.True(b.X <= BreakoutGame.FieldWidth - b.Radius + 0.01f);
            Assert.True(b.VX < 0f);
            b.X = 300f; b.Y = 12f; b.VX = 30f; b.VY = -260f;
            Step(g, 3);
            Assert.True(b.Y >= b.Radius - 0.01f);
            Assert.True(b.VY > 0f);

            g.CollectPowerUp(PowerUpType.Shield);
            Assert.True(g.HasEffect(PowerUpType.Shield));
            g.Balls.Clear();
            Ball falling = AddBall(g, 480f, BreakoutGame.FieldHeight - 30f, 0f, 500f);
            Step(g, 20);
            Assert.True(falling.State == BallState.Active);
            Assert.True(falling.VY < 0f);
            Assert.Equal(3, g.Lives);
        }

        /// <summary>
        /// Tests that high speed ball should not tunnel through blocks
        /// </summary>
        [Fact]
        public void HighSpeedBall_ShouldNotTunnelThroughBlocks()
        {
            BreakoutGame g = Sandbox();
            Block block = AddBlock(g, BlockType.Basic, 400, 200, 1, 1, 10);
            g.Balls.Clear();
            Ball ball = AddBall(g, 432, 245, 0, -2600f);
            g.StepFixed(BreakoutGame.FixedStep);
            Assert.False(block.Alive);
            Assert.True(g.BlocksDestroyed >= 1);
            Assert.True(ball.Y < 300f);
            Assert.True(ball.VY > 0f); // reflected from the destroyed block face, not passed through

            // Resistant block needs two hits and must remain solid after the first.
            BreakoutGame h = Sandbox();
            Block r = AddBlock(h, BlockType.Resistant, 400, 200, 2, 2, 20);
            h.Balls.Clear();
            Ball b2 = AddBall(h, 432, 240, 0, -900f);
            for (int i = 0; i < 6 && r.Alive && r.Hp == 2; i++) h.StepFixed(BreakoutGame.FixedStep);
            Assert.Equal(1, r.Hp);
            Assert.True(r.Alive);
            Assert.True(b2.VY > 0f);
        }

        /// <summary>
        /// Tests that ball movement should keep minimum vertical speed and resolve penetration
        /// </summary>
        [Fact]
        public void BallMovement_ShouldKeepMinimumVerticalSpeedAndResolvePenetration()
        {
            BreakoutGame g = Sandbox();
            g.Balls.Clear();
            Ball b = AddBall(g, 300, 200, 420f, 0.01f);
            g.StepFixed(BreakoutGame.FixedStep);
            Assert.True(Math.Abs(b.VY) >= b.Speed * 0.17f, "near-horizontal ball must be forced vertical");

            BreakoutGame p = Sandbox();
            Block armored = AddBlock(p, BlockType.Armored, 400, 200, 4, 4, 40);
            p.Balls.Clear();
            Ball inside = AddBall(p, armored.CenterX, armored.CenterY, 0f, 120f);
            p.StepFixed(BreakoutGame.FixedStep);
            Assert.True(armored.Hp < 4);
            Assert.True(inside.X < armored.X || inside.X > armored.Right || inside.Y < armored.Y || inside.Y > armored.Bottom,
                "ball must be pushed out of the block surface");
        }

        /// <summary>
        /// Tests that life loss and game over should reset ball and record loss
        /// </summary>
        [Fact]
        public void LifeLossAndGameOver_ShouldResetBallAndRecordLoss()
        {
            BreakoutGame g = Sandbox();
            g.Balls.Clear();
            Ball falling = AddBall(g, 480, BreakoutGame.FieldHeight - 12, 0, 600);
            Step(g, 10);
            Assert.Equal(2, g.Lives);
            Assert.Single(g.Balls);
            Assert.Equal(BallState.Stuck, g.Balls[0].State);
            Assert.True(g.Balls[0].Y < g.Paddle.Y);

            BreakoutGame h = new BreakoutGame(TempDir());
            h.StartMode(BreakoutMode.Hardcore);
            Assert.Equal(1, h.Lives);
            h.Balls.Clear();
            AddBall(h, 480, BreakoutGame.FieldHeight - 12, 0, 600);
            Step(h, 12);
            Assert.Equal(BreakoutScreen.GameOver, h.Screen);
            Assert.Equal(0, h.Lives);
            Assert.True(h.Records.GamesLost >= 1);
            Assert.False(h.HasContinue);
        }

        /// <summary>
        /// Tests that magnet and multiball should work with real state
        /// </summary>
        [Fact]
        public void MagnetAndMultiball_ShouldWorkWithRealState()
        {
            BreakoutGame g = Sandbox();
            g.Paddle.X = 480f;
            g.CollectPowerUp(PowerUpType.Magnet);
            g.Balls.Clear();
            Ball b = AddBall(g, 500, g.Paddle.Top - 40, 0, 280);
            for (int i = 0; i < 30 && b.State == BallState.Active; i++) g.StepFixed(BreakoutGame.FixedStep);
            Assert.Equal(BallState.Stuck, b.State);
            g.LaunchBalls();
            Assert.Equal(BallState.Active, b.State);

            BreakoutGame m = Sandbox();
            m.Balls.Clear();
            AddBall(m, 300, 200, 120, -260);
            m.CollectPowerUp(PowerUpType.Multiball);
            Assert.True(m.Balls.Count >= 3);
            for (int i = 0; i < 10; i++) m.CollectPowerUp(PowerUpType.Multiball);
            Assert.True(m.Balls.Count <= BreakoutGame.MaxBalls);
        }

        /// <summary>
        /// Tests that power ups should apply timers rules and gameplay effects
        /// </summary>
        [Fact]
        public void PowerUps_ShouldApplyTimersRulesAndGameplayEffects()
        {
            BreakoutGame g = Sandbox();
            g.CollectPowerUp(PowerUpType.ExtraLife);
            Assert.Equal(4, g.Lives);
            for (int i = 0; i < 20; i++) g.CollectPowerUp(PowerUpType.ExtraLife);
            Assert.True(g.Lives <= 9);

            BreakoutGame b = Sandbox();
            b.CollectPowerUp(PowerUpType.Bonus);
            Assert.Equal(250, b.Score);

            BreakoutGame e = Sandbox();
            e.CollectPowerUp(PowerUpType.Expand);
            float baseWidth = e.Paddle.Width;
            Step(e, 180);
            Assert.True(e.Paddle.Width > baseWidth + 40f);
            float duration = e.EffectRemaining(PowerUpType.Expand);
            e.CollectPowerUp(PowerUpType.Expand);
            Assert.True(e.EffectRemaining(PowerUpType.Expand) > duration);
            for (int i = 0; i < 5; i++) e.CollectPowerUp(PowerUpType.Expand);
            Assert.True(e.EffectRemaining(PowerUpType.Expand) <= PowerUpSystem.MaxDuration(PowerUpType.Expand) + 0.01f);
            e.CollectPowerUp(PowerUpType.Shrink);
            Assert.False(e.HasEffect(PowerUpType.Expand));
            Assert.True(e.HasEffect(PowerUpType.Shrink));
            Step(e, 180);
            Assert.True(e.Paddle.Width < baseWidth - 20f);

            BreakoutGame s = Sandbox();
            s.Balls.Clear();
            Ball ball = AddBall(s, 300, 200, 0, -300);
            float normalSpeed = ball.Speed;
            s.CollectPowerUp(PowerUpType.SlowBall);
            Assert.True(ball.Speed < normalSpeed);
            float slow = ball.Speed;
            s.CollectPowerUp(PowerUpType.FastBall);
            Assert.False(s.HasEffect(PowerUpType.SlowBall));
            Assert.True(ball.Speed > slow);

            BreakoutGame l = Sandbox();
            Assert.False(l.FireLaser());
            l.CollectPowerUp(PowerUpType.Laser);
            Assert.True(l.FireLaser());
            Assert.Equal(2, l.Lasers.Count);
            Assert.False(l.FireLaser());
            Block target = AddBlock(l, BlockType.Resistant, 300, 260, 2, 2, 20);
            l.Lasers[0].X = target.CenterX; l.Lasers[0].Y = target.Bottom + 4;
            l.Lasers[1].X = 800; l.Lasers[1].Y = 100;
            Step(l, 3);
            Assert.True(target.Hp < 2);

            BreakoutGame f = Sandbox();
            Block pierce = AddBlock(f, BlockType.Basic, 400, 200, 1, 1, 10);
            f.CollectPowerUp(PowerUpType.Fireball);
            f.Balls.Clear();
            Ball fire = AddBall(f, 432, 260, 0, -300);
            Step(f, 25);
            Assert.False(pierce.Alive);
            Assert.True(fire.VY < 0f, "fireball should pierce destructible blocks without bouncing");

            BreakoutGame expired = Sandbox();
            expired.CollectPowerUp(PowerUpType.Shield);
            Step(expired, 1100);
            Assert.False(expired.HasEffect(PowerUpType.Shield));

            BreakoutGame dropGame = Sandbox();
            int livesBefore = dropGame.Lives;
            dropGame.SpawnDrop(dropGame.Paddle.X, dropGame.Paddle.Top - 48f, PowerUpType.ExtraLife);
            Assert.Single(dropGame.Drops);
            Step(dropGame, 40);
            Assert.Empty(dropGame.Drops);
            Assert.Equal(livesBefore + 1, dropGame.Lives);
        }

        /// <summary>
        /// Tests that block types should implement damage scores chains and regeneration
        /// </summary>
        [Fact]
        public void BlockTypes_ShouldImplementDamageScoresChainsAndRegeneration()
        {
            BreakoutGame g = Sandbox();
            Block basic = AddBlock(g, BlockType.Basic, 100, 100, 1, 1, 10);
            Assert.True(g.DamageBlock(basic, 1));
            Assert.False(basic.Alive);
            Assert.Equal(10, g.Score);
            Assert.Equal(1, g.Combo);
            Assert.Equal(1, g.BlocksDestroyed);
            Assert.True(g.Particles.Count > 0);
            Assert.Contains("sfx_block_break.wav", g.SoundCues);

            BreakoutGame r = Sandbox();
            Block res = AddBlock(r, BlockType.Resistant, 100, 100, 2, 2, 20);
            Assert.False(r.DamageBlock(res, 1));
            Assert.Equal(1, res.Hp); Assert.True(res.Alive);
            Assert.True(res.HitFlash > 0f);
            Assert.True(r.DamageBlock(res, 1));
            Assert.Equal(20, r.Score);

            BreakoutGame a = Sandbox();
            Block arm = AddBlock(a, BlockType.Armored, 100, 100, 4, 4, 40);
            Assert.False(a.DamageBlock(arm, 1)); Assert.Equal(3, arm.Hp);
            Assert.False(a.DamageBlock(arm, 1)); Assert.Equal(2, arm.Hp);
            Assert.False(a.DamageBlock(arm, 1)); Assert.Equal(1, arm.Hp);
            Assert.True(a.DamageBlock(arm, 1));
            Assert.Equal(40, a.Score);

            BreakoutGame ind = Sandbox();
            Block solid = AddBlock(ind, BlockType.Indestructible, 100, 100, -1, -1, 0);
            Assert.False(ind.DamageBlock(solid, 10));
            Assert.True(solid.Alive);

            BreakoutGame x = Sandbox(false);
            Block boom = AddBlock(x, BlockType.Explosive, 300, 200, 1, 1, 30);
            Block near1 = AddBlock(x, BlockType.Basic, 340, 200, 1, 1, 10);
            Block near2 = AddBlock(x, BlockType.Resistant, 300, 236, 2, 2, 20);
            Block far = AddBlock(x, BlockType.Basic, 700, 200, 1, 1, 10);
            Block steel = AddBlock(x, BlockType.Indestructible, 380, 200, -1, -1, 0);
            Assert.True(x.DamageBlock(boom, 1));
            Assert.False(near1.Alive);
            Assert.False(near2.Alive);
            Assert.True(far.Alive);
            Assert.True(steel.Alive);
            Assert.Contains("sfx_explosion.wav", x.SoundCues);
            Assert.True(x.Particles.Count > 20);

            BreakoutGame bonus = Sandbox();
            Block bonusBlock = AddBlock(bonus, BlockType.Bonus, 100, 100, 1, 1, 100);
            bonus.DamageBlock(bonusBlock, 1);
            Assert.Equal(100, bonus.Score);

            BreakoutGame p = Sandbox();
            Block powerBlock = AddBlock(p, BlockType.PowerUp, 100, 100, 1, 1, 20);
            p.DamageBlock(powerBlock, 1);
            Assert.Single(p.Drops);
            Assert.Contains(p.Drops[0].Type, PowerUpSystem.AllTypes);

            BreakoutGame regen = Sandbox();
            Block reg = AddBlock(regen, BlockType.Regenerative, 100, 100, 2, 2, 35);
            regen.DamageBlock(reg, 1);
            Assert.Equal(1, reg.Hp);
            for (int i = 0; i < 700; i++) regen.StepFixed(BreakoutGame.FixedStep);
            Assert.Equal(2, reg.Hp);

            BreakoutGame el = Sandbox(false);
            Block electric = AddBlock(el, BlockType.Electric, 300, 200, 2, 2, 40);
            Block victim = AddBlock(el, BlockType.Basic, 360, 200, 1, 1, 10);
            Block victim2 = AddBlock(el, BlockType.Resistant, 300, 250, 2, 2, 20);
            Block far2 = AddBlock(el, BlockType.Basic, 760, 200, 1, 1, 10);
            Assert.True(el.DamageBlock(electric, 2));
            Assert.False(victim.Alive);
            Assert.Equal(1, victim2.Hp);
            Assert.True(far2.Alive);

            BreakoutGame mc = Sandbox();
            Block multi = AddBlock(mc, BlockType.Multicolor, 100, 100, 3, 3, 50);
            int phase = multi.ColorPhase;
            for (int i = 0; i < 130; i++) mc.StepFixed(BreakoutGame.FixedStep);
            Assert.NotEqual(phase, multi.ColorPhase);
            Assert.Equal(3, multi.MaxHp);
            Assert.True(mc.DamageBlock(multi, 1) == false);
            Assert.True(mc.DamageBlock(multi, 2));
            Assert.Equal(50.0, mc.Score);
        }

        /// <summary>
        /// Tests that combo multiplier should scale score and reset on life loss
        /// </summary>
        [Fact]
        public void ComboMultiplier_ShouldScaleScoreAndResetOnLifeLoss()
        {
            BreakoutGame g = Sandbox();
            for (int i = 0; i < 3; i++)
            {
                Block b = AddBlock(g, BlockType.Basic, 100 + i * 80, 120, 1, 1, 10);
                g.DamageBlock(b, 1);
            }
            Assert.Equal(3, g.Combo);
            Assert.Equal(2, g.ComboMultiplier);
            Assert.Equal(40.0, g.Score);
            Assert.Equal(3, g.MaxCombo);

            g.Balls.Clear();
            AddBall(g, 480, BreakoutGame.FieldHeight - 12, 0, 600);
            Step(g, 12);
            Assert.Equal(0, g.Combo);
            Assert.Equal(1, g.ComboMultiplier);
        }
    }
}
