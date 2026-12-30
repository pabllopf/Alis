using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Alis.Sample.Breakout.Tests
{
    /// <summary>
    /// The levels and modes tests class
    /// </summary>
    public sealed class LevelsAndModesTests
    {
        /// <summary>
        /// Temps the dir
        /// </summary>
        /// <returns>The string</returns>
        private static string TempDir() => Path.Combine(Path.GetTempPath(), "BreakoutTests", Guid.NewGuid().ToString("N"));

        /// <summary>
        /// Classics the game
        /// </summary>
        /// <returns>The </returns>
        private static BreakoutGame ClassicGame()
        {
            BreakoutGame g = new BreakoutGame(TempDir());
            g.StartClassic();
            return g;
        }

        /// <summary>
        /// Destroys the all destructible using the specified g
        /// </summary>
        /// <param name="g">The </param>
        private static void DestroyAllDestructible(BreakoutGame g)
        {
            foreach (Block b in g.Blocks.ToList())
            {
                if (b.Alive && b.Type != BlockType.Indestructible) g.DamageBlock(b, 99, false, 5);
            }
        }

        /// <summary>
        /// Tests that level catalog should have 30 distinct designed levels across 10 formations
        /// </summary>
        [Fact]
        public void LevelCatalog_ShouldHave30DistinctDesignedLevelsAcross10Formations()
        {
            Assert.Equal(30, LevelDefinitions.All.Count);
            Assert.Equal(30, LevelDefinitions.All.Select(l => l.Name).Distinct().Count());
            Assert.Equal(30, LevelDefinitions.All.Select(l => l.Id).Distinct().Count());
            string[] formations = { "Rectangular Wall", "Pyramid", "Staircase", "Diamond", "Cross", "Spiral", "Zigzag", "Armored Wall", "Symmetrical", "Irregular" };
            foreach (string f in formations) Assert.Equal(3, LevelDefinitions.All.Count(l => l.Formation == f));
            Assert.True(LevelDefinitions.All.Select(l => string.Join("/", l.Layout)).Distinct().Count() >= 25);
            Assert.True(LevelDefinitions.All.Select(l => l.PrimaryColor.R * 65536 + l.PrimaryColor.G * 256 + l.PrimaryColor.B).Distinct().Count() >= 25);
            Assert.True(LevelDefinitions.All.Select(l => l.BackgroundStyle).Distinct().Count() >= 5);
            for (int i = 0; i < LevelDefinitions.All.Count; i++)
            {
                LevelDefinition l = LevelDefinitions.All[i];
                Assert.True(l.Index == i);
                Assert.False(string.IsNullOrEmpty(l.Name));
                Assert.False(string.IsNullOrEmpty(l.Hint));
                Assert.True(l.InitialSpeed >= 330f);
                Assert.NotEmpty(l.AvailablePowerups);
                List<Block> blocks = LevelDefinitions.CreateBlocks(l);
                Assert.True(blocks.Count >= 8, l.Name + " has too few blocks");
                Assert.True(blocks.Any(b => b.Type != BlockType.Indestructible), l.Name + " needs destructible blocks");
                if (i > 0)
                {
                    Assert.True(l.InitialSpeed >= LevelDefinitions.All[i - 1].InitialSpeed);
                    Assert.True(l.Difficulty >= LevelDefinitions.All[i - 1].Difficulty);
                }
            }
            Assert.All(LevelDefinitions.All.Take(3), l => Assert.Empty(l.Obstacles));
            Assert.NotEmpty(LevelDefinitions.All[3].Obstacles);

            HashSet<BlockType> blockTypes = new HashSet<BlockType>();
            HashSet<ObstacleType> obstacleTypes = new HashSet<ObstacleType>();
            HashSet<PowerUpType> powerTypes = new HashSet<PowerUpType>();
            foreach (LevelDefinition l in LevelDefinitions.All)
            {
                foreach (Block b in LevelDefinitions.CreateBlocks(l)) blockTypes.Add(b.Type);
                foreach (ObstacleDefinition o in l.Obstacles) obstacleTypes.Add(o.Type);
                foreach (PowerUpType p in l.AvailablePowerups) powerTypes.Add(p);
            }
            foreach (BlockType t in Enum.GetValues(typeof(BlockType))) Assert.Contains(t, blockTypes);
            foreach (ObstacleType t in Enum.GetValues(typeof(ObstacleType))) Assert.Contains(t, obstacleTypes);
            foreach (PowerUpType t in Enum.GetValues(typeof(PowerUpType))) Assert.Contains(t, powerTypes);
            Assert.Equal(10, Enum.GetValues(typeof(BlockType)).Length);
            Assert.Equal(8, Enum.GetValues(typeof(ObstacleType)).Length);
            Assert.Equal(11, Enum.GetValues(typeof(PowerUpType)).Length);
        }

        /// <summary>
        /// Tests that generated waves should be deterministic and progressive
        /// </summary>
        [Fact]
        public void GeneratedWaves_ShouldBeDeterministicAndProgressive()
        {
            LevelDefinition a = LevelDefinitions.GenerateWave(3, 1234, false);
            LevelDefinition b = LevelDefinitions.GenerateWave(3, 1234, false);
            LevelDefinition c = LevelDefinitions.GenerateWave(4, 1234, false);
            Assert.Equal(string.Join("/", a.Layout), string.Join("/", b.Layout));
            Assert.NotEqual(string.Join("/", a.Layout), string.Join("/", c.Layout));
            Assert.True(c.InitialSpeed > a.InitialSpeed);
            Assert.NotEmpty(LevelDefinitions.CreateBlocks(a));
            Assert.NotEmpty(LevelDefinitions.CreateObstacles(LevelDefinitions.GenerateWave(2, 1234, true)));
            Assert.True(a.Generated && a.Index == 3);
        }

        /// <summary>
        /// Adds the obstacle using the specified g
        /// </summary>
        /// <param name="g">The </param>
        /// <param name="type">The type</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <returns>The ob</returns>
        private static Obstacle AddObstacle(BreakoutGame g, ObstacleType type, float x, float y, float w, float h)
        {
            Obstacle ob = new Obstacle { Id = 500 + g.Obstacles.Count, Type = type, BaseX = x, BaseY = y, X = x, Y = y, Width = w, Height = h, Strength = 1.4f };
            g.Obstacles.Add(ob);
            return ob;
        }

        /// <summary>
        /// Physicses the sandbox
        /// </summary>
        /// <returns>The </returns>
        private static BreakoutGame PhysicsSandbox()
        {
            BreakoutGame g = new BreakoutGame(TempDir());
            g.StartClassic();
            g.Blocks.Clear();
            g.Obstacles.Clear();
            g.PowerUpTimers.Clear();
            g.Blocks.Add(new Block { Id = 900, Type = BlockType.Basic, X = 890, Y = 20, Width = 30, Height = 20, Hp = 1, MaxHp = 1, Alive = true, BaseScore = 10 });
            // Keep the stuck ball on the paddle while the test ball moves independently.
            return g;
        }

        /// <summary>
        /// Adds the test ball using the specified g
        /// </summary>
        /// <param name="g">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="vx">The vx</param>
        /// <param name="vy">The vy</param>
        /// <returns>The </returns>
        private static Ball AddTestBall(BreakoutGame g, float x, float y, float vx, float vy)
        {
            Ball b = new Ball { X = x, Y = y, VX = vx, VY = vy, Radius = 8f, State = BallState.Active };
            g.Balls.Add(b);
            return b;
        }

        /// <summary>
        /// Tests that obstacles should move and collide predictably
        /// </summary>
        [Fact]
        public void Obstacles_ShouldMoveAndCollidePredictably()
        {
            BreakoutGame g = PhysicsSandbox();
            Obstacle wall = AddObstacle(g, ObstacleType.InternalWall, 400, 300, 20, 100);
            Ball b = AddTestBall(g, 450, 350, -300, 20);
            for (int i = 0; i < 40 && b.VX < 0; i++) g.StepFixed(BreakoutGame.FixedStep);
            Assert.True(b.VX > 0f);
            Assert.True(b.X >= wall.X + wall.Width + b.Radius - 1f);

            BreakoutGame moving = PhysicsSandbox();
            Obstacle mb = AddObstacle(moving, ObstacleType.MovingBarrier, 300, 500, 150, 12);
            mb.MoveAxisX = 1f; mb.MoveRange = 160f; mb.MoveSpeed = 130f;
            float start = mb.X;
            for (int i = 0; i < 60; i++) moving.StepFixed(BreakoutGame.FixedStep);
            Assert.NotEqual(start, mb.X);
            Assert.True(mb.X >= 8f && mb.X <= BreakoutGame.FieldWidth - mb.Width - 8f);

            BreakoutGame rotating = PhysicsSandbox();
            Obstacle rb = AddObstacle(rotating, ObstacleType.RotatingBarrier, 410, 294, 180, 14);
            rb.BaseX = 410; rb.BaseY = 294; rb.X = 410; rb.Y = 294;
            RotateSetup(rotating, rb);
            Ball rball = AddTestBall(rotating, 500, 350, 0, -320);
            for (int i = 0; i < 30 && rball.VY < 0; i++) rotating.StepFixed(BreakoutGame.FixedStep);
            Assert.True(rball.VY > 0f, "rotating arm should bounce the ball back downward");

            BreakoutGame slid = PhysicsSandbox();
            Obstacle sb = AddObstacle(slid, ObstacleType.SlidingBlock, 320, 470, 64, 24);
            sb.MoveAxisX = 1f; sb.MoveRange = 140; sb.MoveSpeed = 100f;
            float sx = sb.X;
            for (int i = 0; i < 40; i++) slid.StepFixed(BreakoutGame.FixedStep);
            Assert.NotEqual(sx, sb.X);
        }

        /// <summary>
        /// Rotates the setup using the specified g
        /// </summary>
        /// <param name="g">The </param>
        /// <param name="ob">The ob</param>
        private static void RotateSetup(BreakoutGame g, Obstacle ob)
        {
            ob.Angle = 0f; ob.AngleSpeed = 0f;
        }

        /// <summary>
        /// Tests that special obstacles should bounce boost teleport and toggle
        /// </summary>
        [Fact]
        public void SpecialObstacles_ShouldBounceBoostTeleportAndToggle()
        {
            BreakoutGame g = PhysicsSandbox();
            Obstacle bf = AddObstacle(g, ObstacleType.BounceField, 430, 350, 100, 100);
            Ball b = AddTestBall(g, 552, 400, -300, 20);
            float speed0 = b.Speed;
            for (int i = 0; i < 40 && b.VX < 0; i++) g.StepFixed(BreakoutGame.FixedStep);
            Assert.True(b.VX > 0f, "bounce field should reflect the ball");
            Assert.True(b.Speed > speed0 * 1.2f, "bounce field should amplify rebound speed");

            BreakoutGame p = PhysicsSandbox();
            Obstacle p1 = AddObstacle(p, ObstacleType.Portal, 120, 360, 46, 46);
            Obstacle p2 = AddObstacle(p, ObstacleType.Portal, 780, 360, 46, 46);
            p1.LinkedObstacleId = p2.Id; p2.LinkedObstacleId = p1.Id;
            Ball pb = AddTestBall(p, p1.CenterX, p1.CenterY, 120, 80);
            p.StepFixed(BreakoutGame.FixedStep);
            Assert.InRange(pb.X, p2.CenterX - 2f, p2.CenterX + 2f);
            Assert.InRange(pb.Y, p2.CenterY - 2f, p2.CenterY + 2f);
            Assert.True(pb.PortalCooldown > 0f);
            p.StepFixed(BreakoutGame.FixedStep);
            Assert.True(pb.X != p1.CenterX, "portal cooldown must prevent immediate re-teleport");

            BreakoutGame sz = PhysicsSandbox();
            Obstacle zone = AddObstacle(sz, ObstacleType.SpeedZone, 400, 300, 140, 80);
            Ball zb = AddTestBall(sz, 390, 340, 220, 60);
            float zspeed = zb.Speed;
            for (int i = 0; i < 30 && zb.LastZoneId != zone.Id; i++) sz.StepFixed(BreakoutGame.FixedStep);
            Assert.Equal(zone.Id, zb.LastZoneId);
            Assert.True(zb.Speed >= zspeed * 1.25f);

            BreakoutGame t = PhysicsSandbox();
            Obstacle temp = AddObstacle(t, ObstacleType.TemporaryBarrier, 350, 400, 220, 12);
            temp.Period = 4f; temp.OnFraction = 0.5f; temp.Phase = 0f;
            Assert.True(temp.IsSolid);
            for (int i = 0; i < 260; i++) t.StepFixed(BreakoutGame.FixedStep);
            Assert.False(temp.IsSolid);

            BreakoutGame t2 = PhysicsSandbox();
            Obstacle tempSolid = AddObstacle(t2, ObstacleType.TemporaryBarrier, 350, 400, 220, 12);
            tempSolid.Period = 4f; tempSolid.OnFraction = 0.5f; tempSolid.Phase = 0f;
            Ball tb = AddTestBall(t2, 420, 360, 0, 300);
            for (int i = 0; i < 30 && tb.VY > 0; i++) t2.StepFixed(BreakoutGame.FixedStep);
            Assert.True(tb.VY < 0f, "solid temporary barrier must bounce");

            BreakoutGame t3 = PhysicsSandbox();
            Obstacle tempOff = AddObstacle(t3, ObstacleType.TemporaryBarrier, 350, 400, 220, 12);
            tempOff.Period = 4f; tempOff.OnFraction = 0.5f; tempOff.Phase = 2.2f;
            Assert.False(tempOff.IsSolid);
            Ball pass = AddTestBall(t3, 420, 380, 0, 200);
            for (int i = 0; i < 20; i++) t3.StepFixed(BreakoutGame.FixedStep);
            Assert.True(pass.Y > 412f, "ball should pass through an inactive barrier");
        }

        /// <summary>
        /// Tests that classic flow should complete levels advance and win campaign
        /// </summary>
        [Fact]
        public void ClassicFlow_ShouldCompleteLevelsAdvanceAndWinCampaign()
        {
            BreakoutGame g = ClassicGame();
            Assert.Equal(BreakoutScreen.Playing, g.Screen);
            Assert.Equal(1, g.LevelNumber);
            Assert.Equal(3, g.Lives);
            Assert.NotEmpty(g.Blocks);
            DestroyAllDestructible(g);
            g.StepFixed(BreakoutGame.FixedStep);
            Assert.Equal(BreakoutScreen.Victory, g.Screen);
            Assert.True(g.LevelCleared);
            Assert.True(g.Score > 0);
            Assert.True(g.LastLevelBonus > 0);
            double score = g.Score;
            int lives = g.Lives;
            g.NextLevelAfterVictory();
            Assert.Equal(BreakoutScreen.Playing, g.Screen);
            Assert.Equal(2, g.LevelNumber);
            Assert.Equal(score, g.Score);
            Assert.Equal(lives, g.Lives);
            Assert.NotEmpty(g.Blocks);

            BreakoutGame final = new BreakoutGame(TempDir());
            final.StartLevel(30);
            DestroyAllDestructible(final);
            final.StepFixed(BreakoutGame.FixedStep);
            Assert.Equal(BreakoutScreen.Victory, final.Screen);
            Assert.True(final.CampaignCompleted);
            Assert.True(final.Records.GamesWon >= 1);
            final.NextLevelAfterVictory();
            Assert.Equal(BreakoutScreen.MainMenu, final.Screen);
        }

        /// <summary>
        /// Tests that modes should have distinct rules and flow
        /// </summary>
        [Fact]
        public void Modes_ShouldHaveDistinctRulesAndFlow()
        {
            BreakoutGame ta = new BreakoutGame(TempDir());
            ta.StartMode(BreakoutMode.TimeAttack);
            Assert.Equal(BreakoutMode.TimeAttack, ta.Mode);
            Assert.Equal(BreakoutGame.TimeAttackDuration, ta.TimeRemaining, 1);
            for (int i = 0; i < 120; i++) ta.StepFixed(BreakoutGame.FixedStep);
            Assert.True(ta.TimeRemaining < BreakoutGame.TimeAttackDuration);
            for (int i = 0; i < 15000 && ta.Screen == BreakoutScreen.Playing; i++) ta.StepFixed(BreakoutGame.FixedStep);
            Assert.Equal(BreakoutScreen.GameOver, ta.Screen);
            Assert.True(ta.TimeAttackComplete);
            Assert.True(ta.Records.GamesWon >= 1);

            BreakoutGame sv = new BreakoutGame(TempDir());
            sv.StartMode(BreakoutMode.Survival);
            Assert.Equal(BreakoutMode.Survival, sv.Mode);
            Assert.Equal(1, sv.LevelNumber);
            for (int i = 0; i < 1500 && sv.LevelNumber == 1; i++) sv.StepFixed(BreakoutGame.FixedStep);
            Assert.True(sv.LevelNumber >= 2, "survival should generate a new wave after the interval");
            Assert.True(sv.Blocks.Count > 0);
            Assert.Equal(3, sv.Lives);

            BreakoutGame en = new BreakoutGame(TempDir());
            en.StartMode(BreakoutMode.Endless);
            Assert.Equal(BreakoutMode.Endless, en.Mode);
            DestroyAllDestructible(en);
            en.StepFixed(BreakoutGame.FixedStep);
            Assert.Equal(BreakoutScreen.Playing, en.Screen);
            Assert.True(en.LevelNumber >= 2);
            Assert.NotEmpty(en.Blocks);
            Assert.True(en.Score > 0);

            BreakoutGame hc = new BreakoutGame(TempDir());
            hc.StartMode(BreakoutMode.Hardcore);
            Assert.Equal(1, hc.Lives);
            Assert.Equal(2f, hc.ModeScoreMultiplier);
            double before = hc.Score;
            int gained = hc.AddScore(10);
            Assert.Equal(20, gained);
            Assert.Equal(before + 20, hc.Score);
            Assert.True(hc.DesiredBallSpeed > hc.CurrentLevel.InitialSpeed * 1.15f);

            BreakoutGame cl = ClassicGame();
            Assert.Equal(1, cl.ComboMultiplier);
            Assert.Equal(1f, cl.ModeScoreMultiplier);
            Assert.Contains("WAVE", LevelDefinitions.GenerateWave(1, 99, false).Name.ToUpperInvariant());
        }

        /// <summary>
        /// Tests that challenges should evaluate conditions and persist completion
        /// </summary>
        [Fact]
        public void Challenges_ShouldEvaluateConditionsAndPersistCompletion()
        {
            Assert.Equal(10, ChallengeDefinitions.All.Count);
            Assert.Equal(10, ChallengeDefinitions.All.Select(c => c.Id).Distinct().Count());

            BreakoutGame miss = new BreakoutGame(TempDir());
            miss.StartChallenge("no_miss");
            Assert.Equal(BreakoutMode.Challenge, miss.Mode);
            Assert.True(miss.ActiveChallenge.NoLifeLoss);
            miss.Balls.Clear();
            miss.Balls.Add(new Ball { X = 480, Y = BreakoutGame.FieldHeight - 12, VX = 0, VY = 600, Radius = 8, State = BallState.Active });
            for (int i = 0; i < 20 && miss.Screen == BreakoutScreen.Playing; i++) miss.StepFixed(BreakoutGame.FixedStep);
            Assert.Equal(BreakoutScreen.GameOver, miss.Screen);
            Assert.True(miss.ChallengeFailed);
            Assert.False(miss.Records.CompletedChallenges.Contains("no_miss"));

            BreakoutGame pass = new BreakoutGame(TempDir());
            pass.StartChallenge("speed_clear");
            DestroyAllDestructible(pass);
            pass.StepFixed(BreakoutGame.FixedStep);
            Assert.Equal(BreakoutScreen.Victory, pass.Screen);
            Assert.True(pass.ChallengePassed);
            Assert.True(pass.Records.CompletedChallenges.Contains("speed_clear"));
            Assert.True(pass.Records.ChallengeScores["speed_clear"] > 0);

            BreakoutGame launches = new BreakoutGame(TempDir());
            launches.StartChallenge("limited_launches");
            for (int i = 0; i < 6 && launches.Screen == BreakoutScreen.Playing; i++)
            {
                foreach (Ball b in launches.Balls) { b.State = BallState.Stuck; b.StuckOffset = 0; }
                launches.LaunchBalls();
            }
            Assert.Equal(BreakoutScreen.GameOver, launches.Screen);
            Assert.True(launches.ChallengeFailed);

            BreakoutGame timeFail = new BreakoutGame(TempDir());
            timeFail.StartChallenge("speed_clear");
            for (int i = 0; i < 7600 && timeFail.Screen == BreakoutScreen.Playing; i++) timeFail.StepFixed(BreakoutGame.FixedStep);
            Assert.Equal(BreakoutScreen.GameOver, timeFail.Screen);
            Assert.True(timeFail.ChallengeFailed);

            BreakoutGame points = new BreakoutGame(TempDir());
            points.StartChallenge("point_rush");
            DestroyAllDestructible(points);
            points.StepFixed(BreakoutGame.FixedStep);
            Assert.Equal(BreakoutScreen.Victory, points.Screen);
            Assert.True(points.ChallengePassed);
            Assert.True(points.Score >= 500);
        }

        /// <summary>
        /// Tests that fixed step update should be independent of frame rate
        /// </summary>
        [Fact]
        public void FixedStepUpdate_ShouldBeIndependentOfFrameRate()
        {
            BreakoutGame a = ClassicGame();
            BreakoutGame b = ClassicGame();
            a.LaunchBalls(); b.LaunchBalls();
            for (int i = 0; i < 24; i++) a.Update(1f / 60f);
            for (int i = 0; i < 4; i++) b.Update(0.1f);
            Assert.InRange(Math.Abs(a.LevelTime - b.LevelTime), 0f, 0.02f);
            Assert.InRange(Math.Abs(a.Balls[0].X - b.Balls[0].X), 0f, 6f);
            Assert.InRange(Math.Abs(a.Balls[0].Y - b.Balls[0].Y), 0f, 6f);
            Assert.InRange(Math.Abs(a.Score - b.Score), 0, 50);
        }
    }
}
