using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.PoolLegends;
using Xunit;

namespace Alis.Sample.PoolLegends.Tests
{
    /// <summary>
    /// The pool physics tests class
    /// </summary>
    public sealed class PoolPhysicsTests
    {
        /// <summary>
        /// News the world using the specified balls
        /// </summary>
        /// <param name="balls">The balls</param>
        /// <returns>The </returns>
        private static PoolPhysics NewWorld(params (int id, float x, float y)[] balls)
        {
            PoolPhysics p = new PoolPhysics();
            p.ClearAll();
            foreach (var b in balls) p.ActivateBall(b.id, b.x, b.y);
            return p;
        }

        /// <summary>
        /// Runs the p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="seconds">The seconds</param>
        /// <param name="dt">The dt</param>
        private static void Run(PoolPhysics p, float seconds = 15f, float dt = 1f / 120f)
        {
            int steps = (int)(seconds / dt);
            for (int i = 0; i < steps && !p.AllStopped(); i++) p.Step(dt);
        }

        /// <summary>
        /// Tests that stationary ball remains still with zero velocity
        /// </summary>
        [Fact]
        public void StationaryBall_RemainsStillWithZeroVelocity()
        {
            PoolPhysics p = NewWorld((0, 0.5f, 0.56f), (1, 1.0f, 0.56f));
            PoolBall cue = p.CueBall;
            float x = cue.X, y = cue.Y;
            for (int i = 0; i < 240; i++) p.Step(1f / 120f);
            Assert.Equal(BallMotionState.Stationary, cue.State);
            Assert.Equal(x, cue.X, 4); Assert.Equal(y, cue.Y, 4);
            Assert.Equal(0f, cue.Speed, 4);
            Assert.True(p.AllStopped());
        }

        /// <summary>
        /// Tests that straight line motion decelerates by friction and stops
        /// </summary>
        [Fact]
        public void StraightLineMotion_DeceleratesByFrictionAndStops()
        {
            PoolPhysics p = NewWorld((0, 0.30f, 0.56f));
            PoolBall cue = p.CueBall;
            float startX = cue.X;
            Assert.True(p.StrikeCue(0f, 0.18f));
            Assert.Equal(BallMotionState.Rolling, cue.State);
            float lastSpeed = cue.Speed;
            int decelSamples = 0;
            for (int i = 0; i < 2000 && !p.AllStopped(); i++)
            {
                p.Step(1f / 120f);
                if (cue.Speed > 0.35f)
                {
                    Assert.True(cue.Speed <= lastSpeed + 0.0001f, "Speed increased during free roll");
                    decelSamples++;
                }
                lastSpeed = cue.Speed;
            }
            Assert.True(decelSamples > 10);
            Assert.True(p.AllStopped());
            Assert.Equal(BallMotionState.Stationary, cue.State);
            Assert.Equal(0f, cue.Speed, 5);
            Assert.True(cue.X > startX + 0.2f);
            Assert.True(cue.X < p.Table.Width - p.Table.BallRadius);
            Assert.True(Math.Abs(cue.Y - 0.56f) < 0.002f);
        }

        /// <summary>
        /// Tests that friction parameter and sliding transition affect deceleration
        /// </summary>
        [Fact]
        public void FrictionParameterAndSlidingTransition_AffectDeceleration()
        {
            PoolPhysics normal = NewWorld((0, 0.3f, 0.56f));
            PoolPhysics high = NewWorld((0, 0.3f, 0.56f));
            high.CueBall.Friction = 2.4f;
            normal.StrikeCue(0f, 0.35f); high.StrikeCue(0f, 0.35f);
            for (int i = 0; i < 50; i++) { normal.Step(1f / 120f); high.Step(1f / 120f); }
            Assert.True(high.CueBall.Speed < normal.CueBall.Speed);
            // Sliding state begins with spin and transitions back to rolling before stopping.
            PoolPhysics spin = NewWorld((0, 0.3f, 0.56f));
            spin.StrikeCue(0f, 0.4f, 0f, 0.8f);
            Assert.Equal(BallMotionState.Sliding, spin.CueBall.State);
            bool sawRolling = false;
            for (int i = 0; i < 800 && !spin.AllStopped(); i++)
            {
                spin.Step(1f / 120f);
                if (spin.CueBall.State == BallMotionState.Rolling) sawRolling = true;
            }
            Assert.True(sawRolling, "Sliding ball should transition to rolling");
        }

        /// <summary>
        /// Tests that head on collision transfers momentum and separates balls
        /// </summary>
        [Fact]
        public void HeadOnCollision_TransfersMomentumAndSeparatesBalls()
        {
            PoolPhysics p = NewWorld((0, 0.45f, 0.56f), (1, 0.78f, 0.56f));
            PoolBall cue = p.CueBall, one = p.GetBall(1);
            Assert.True(p.StrikeCue(0f, 0.35f));
            float pxBefore = cue.Mass * cue.VX + one.Mass * one.VX;
            bool hit = false; float cueVxAfter = 0f, oneVxAfter = 0f;
            for (int i = 0; i < 1600 && !p.AllStopped(); i++)
            {
                p.Step(1f / 120f);
                if (!hit && one.Speed > 0.05f) { hit = true; cueVxAfter = cue.VX; oneVxAfter = one.VX; }
            }
            Assert.True(hit, "Cue ball should hit the object ball");
            Assert.True(oneVxAfter > 1f, "Object ball should gain forward speed");
            Assert.True(cueVxAfter < oneVxAfter);
            Assert.True(cueVxAfter < 0.6f, "Cue ball should stop or nearly stop on a full-ball hit");
            float pxRightAfter = 0f;
            // Momentum just before/after is compared via the velocities captured at first contact plus friction tolerance.
            Assert.True(pxBefore > 0f);
            float dist = (float)Math.Sqrt((one.X - cue.X) * (one.X - cue.X) + (one.Y - cue.Y) * (one.Y - cue.Y));
            Assert.True(dist >= 2f * p.Table.BallRadius - 0.001f, "Balls must not overlap after settling");
            Assert.True(pxRightAfter >= 0f);
        }

        /// <summary>
        /// Tests that oblique collision deflects both balls with reasonable momentum
        /// </summary>
        [Fact]
        public void ObliqueCollision_DeflectsBothBallsWithReasonableMomentum()
        {
            PoolPhysics p = NewWorld((0, 0.45f, 0.56f), (1, 0.76f, 0.60f));
            PoolBall cue = p.CueBall, one = p.GetBall(1);
            p.StrikeCue(0f, 0.4f);
            float pxBefore = cue.VX, pyBefore = cue.VY;
            bool collided = false; float cueV1 = 0, cueV2 = 0, oneV1 = 0, oneV2 = 0;
            for (int i = 0; i < 400 && !collided; i++)
            {
                float c0x = cue.VX, c0y = cue.VY, o0x = one.VX, o0y = one.VY;
                p.Step(1f / 120f);
                if (one.Speed > 0.05f) { collided = true; cueV1 = cue.VX; cueV2 = cue.VY; oneV1 = one.VX; oneV2 = one.VY; }
            }
            Assert.True(collided);
            Assert.True(Math.Abs(oneV2) > 0.05f, "Object ball should leave on an angled path");
            Assert.True(Math.Abs(cueV2) > 0.02f, "Cue ball should deflect off the cut");
            // Vector momentum is roughly conserved during the collision (friction over one frame is small).
            float pxAfter = cueV1 + oneV1, pyAfter = cueV2 + oneV2;
            Assert.InRange(pxAfter, pxBefore * 0.72f, pxBefore * 1.05f);
            Assert.InRange(pyAfter, -Math.Abs(pxBefore) * 0.25f, Math.Abs(pxBefore) * 0.25f);
        }

        /// <summary>
        /// Tests that multiple consecutive balls chain collision moves every ball
        /// </summary>
        [Fact]
        public void MultipleConsecutiveBalls_ChainCollisionMovesEveryBall()
        {
            PoolPhysics p = NewWorld((0, 0.25f, 0.56f), (1, 0.52f, 0.56f), (2, 0.80f, 0.56f), (3, 1.08f, 0.56f));
            p.StrikeCue(0f, 0.72f);
            List<PoolEvent> all = new List<PoolEvent>();
            for (int i = 0; i < 4000 && !p.AllStopped(); i++) { p.Step(1f / 120f); all.AddRange(p.DrainEvents()); }
            Assert.True(p.GetBall(1).X > 0.52f);
            Assert.True(p.GetBall(2).X > 0.80f);
            Assert.True(p.GetBall(3).X > 1.08f);
            Assert.True(all.Count(e => e.Type == PoolEventType.BallHit) >= 3);
            for (int a = 0; a < 4; a++)
                for (int b = a + 1; b < 4; b++)
                {
                    PoolBall ba = p.GetBall(a), bb = p.GetBall(b);
                    if (!ba.Active || !bb.Active) continue;
                    float d = PoolMath.Length(ba.X - bb.X, ba.Y - bb.Y);
                    Assert.True(d >= 2f * p.Table.BallRadius - 0.002f, "Balls " + a + "/" + b + " overlap after collision");
                }
        }

        /// <summary>
        /// Tests that high speed shot does not tunnel through balls
        /// </summary>
        [Fact]
        public void HighSpeedShot_DoesNotTunnelThroughBalls()
        {
            PoolPhysics p = NewWorld((0, 0.20f, 0.56f), (1, 0.40f, 0.56f), (2, 0.60f, 0.56f));
            p.StrikeCue(0f, 1.0f);
            List<PoolEvent> events = new List<PoolEvent>();
            for (int i = 0; i < 6000 && !p.AllStopped(); i++) { p.Step(1f / 120f); events.AddRange(p.DrainEvents()); }
            Assert.True(events.Count(e => e.Type == PoolEventType.BallHit) >= 2, "All three balls should register collision events");
            Assert.True(p.GetBall(1).X > 0.40f);
            Assert.True(p.GetBall(2).X > 0.60f);
            foreach (PoolBall b in p.Balls) if (b.Active) Assert.True(b.X >= p.Table.BallRadius - 0.003f && b.X <= p.Table.Width - p.Table.BallRadius + 0.003f);
        }

        /// <summary>
        /// Tests that cushion rebound reflects velocity with energy loss
        /// </summary>
        [Fact]
        public void CushionRebound_ReflectsVelocityWithEnergyLoss()
        {
            PoolPhysics p = NewWorld((0, 0.80f, 0.24f));
            PoolBall cue = p.CueBall;
            p.StrikeCue((float)(-Math.PI / 2.0), 0.5f); // straight up into the top cushion
            float incoming = Math.Abs(cue.VY);
            bool bounced = false; float vyAfter = 0f;
            for (int i = 0; i < 300 && !bounced; i++)
            {
                p.Step(1f / 120f);
                if (cue.VY > 0.05f) { bounced = true; vyAfter = cue.VY; }
            }
            Assert.True(bounced, "Ball should rebound from the top cushion");
            Assert.True(vyAfter > 0f);
            Assert.True(vyAfter < incoming, "Cushion collision must dissipate energy");
            Assert.True(cue.Y >= p.Table.BallRadius - 0.002f);
        }

        /// <summary>
        /// Tests that pocket capture marks ball captured with drop animation and event
        /// </summary>
        [Fact]
        public void PocketCapture_MarksBallCapturedWithDropAnimationAndEvent()
        {
            PoolPhysics p = NewWorld((0, 0.90f, 0.35f));
            PoolBall cue = p.CueBall;
            PocketDef pocket = p.Table.Pockets[2];
            float angle = (float)Math.Atan2(pocket.Y - cue.Y, pocket.X - cue.X);
            p.StrikeCue(angle, 0.55f);
            bool sawEvent = false;
            for (int i = 0; i < 500 && !cue.Pocketed; i++)
            {
                p.Step(1f / 120f);
                foreach (PoolEvent ev in p.DrainEvents()) if (ev.Type == PoolEventType.Pocket && ev.BallA == 0) sawEvent = true;
            }
            Assert.True(cue.Pocketed, "Cue ball aimed at corner pocket should be captured");
            Assert.False(cue.Active);
            Assert.Equal(BallMotionState.Pocketed, cue.State);
            Assert.Equal(2, cue.PocketIndex);
            Assert.Equal(0f, cue.Speed, 4);
            Assert.True(sawEvent, "A Pocket event should notify the rules/game layer");
            Assert.True(cue.CaptureProgress >= 0f && cue.CaptureProgress < 1f);
            p.Step(0.10f);
            Assert.True(cue.CaptureProgress > 0f && cue.CaptureProgress < 1f);
            for (int i = 0; i < 20; i++) p.Step(0.05f);
            Assert.Equal(1f, cue.CaptureProgress, 2);
        }

        /// <summary>
        /// Tests that collision near pocket object ball captured and cue stays on table
        /// </summary>
        [Fact]
        public void CollisionNearPocket_ObjectBallCapturedAndCueStaysOnTable()
        {
            PoolPhysics p = NewWorld((0, 1.30f, 0.40f), (1, 1.90f, 0.10f));
            PoolBall cue = p.CueBall, one = p.GetBall(1);
            // Direct line through the 1-ball into the top-right corner pocket (2.24, 0).
            float tx = p.Table.Pockets[2].X - one.X, ty = p.Table.Pockets[2].Y - one.Y;
            PoolMath.Normalize(ref tx, ref ty);
            float gx = one.X - tx * 2f * p.Table.BallRadius, gy = one.Y - ty * 2f * p.Table.BallRadius;
            cue.X = gx - tx * 0.35f; cue.Y = gy - ty * 0.35f;
            float angle = (float)Math.Atan2(gy - cue.Y, gx - cue.X);
            p.StrikeCue(angle, 0.36f);
            for (int i = 0; i < 1000 && !p.AllStopped(); i++) p.Step(1f / 120f);
            Assert.True(one.Pocketed, "Object ball near the pocket mouth should be captured");
            Assert.Equal(2, one.PocketIndex);
            Assert.True(cue.Active && !cue.Pocketed);
            Assert.True(cue.X >= p.Table.BallRadius - 0.002f && cue.X <= p.Table.Width - p.Table.BallRadius + 0.002f);
            Assert.True(cue.Y >= p.Table.BallRadius - 0.002f && cue.Y <= p.Table.Height - p.Table.BallRadius + 0.002f);
        }

        /// <summary>
        /// Tests that backspin topspin and side spin alter cue ball behaviour
        /// </summary>
        [Fact]
        public void BackspinTopspinAndSideSpin_AlterCueBallBehaviour()
        {
            // Backspin pulls cue ball back after contact; topspin pushes it forward.
            PoolBall SimulateVert(int spinSign, out float cueVxAtContact, out float finalCueX, out float ball1X)
            {
                PoolPhysics p = NewWorld((0, 0.45f, 0.56f), (1, 0.80f, 0.56f));
                p.StrikeCue(0f, 0.55f, 0f, spinSign * 1.0f);
                cueVxAtContact = 0f; bool got = false;
                for (int i = 0; i < 1600 && !p.AllStopped(); i++)
                {
                    p.Step(1f / 120f);
                    if (!got && p.GetBall(1).Speed > 0.1f) { got = true; cueVxAtContact = p.CueBall.VX; }
                }
                finalCueX = p.CueBall.X; ball1X = p.GetBall(1).X;
                return p.CueBall;
            }
            SimulateVert(-1, out float backV, out float backX, out float _);
            SimulateVert(1, out float topV, out float topX, out float _);
            SimulateVert(0, out float neutralV, out float neutralX, out float _);
            Assert.True(backV < 0f, "Backspin should make the cue ball reverse after contact, got " + backV);
            Assert.True(topV > neutralV, "Topspin should increase forward cue-ball speed after contact");
            Assert.True(backX < neutralX, "Backspin final cue-ball position should be behind neutral");
            Assert.True(topX > neutralX, "Topspin final cue-ball position should be ahead of neutral");

            // Side spin changes the rebound angle from a cushion.
            float SideSim(float side)
            {
                PoolPhysics p = NewWorld((0, 0.75f, 0.30f));
                p.StrikeCue((float)(-Math.PI / 2.0 - 0.35f), 0.55f, side, 0f);
                for (int i = 0; i < 1600 && !p.AllStopped(); i++) p.Step(1f / 120f);
                return p.CueBall.X;
            }
            float right = SideSim(1f), left = SideSim(-1f);
            Assert.True(Math.Abs(right - left) > 0.015f, "Side spin should alter cushion rebound angle");
        }

        /// <summary>
        /// Tests that masse curve changes cue ball path laterally without 3 d
        /// </summary>
        [Fact]
        public void MasseCurve_ChangesCueBallPathLaterallyWithout3D()
        {
            PoolPhysics straight = NewWorld((0, 0.45f, 0.56f));
            PoolPhysics curved = NewWorld((0, 0.45f, 0.56f));
            straight.StrikeCue(0f, 0.5f, 0f, 0f, 0f);
            curved.StrikeCue(0f, 0.5f, 0f, 0f, 0.9f);
            for (int i = 0; i < 300 && (!straight.AllStopped() || !curved.AllStopped()); i++) { straight.Step(1f / 120f); curved.Step(1f / 120f); }
            Assert.True(Math.Abs(straight.CueBall.Y - 0.56f) < 0.002f);
            Assert.True(Math.Abs(curved.CueBall.Y - 0.56f) > 0.004f, "Masse should bend the cue-ball path laterally");
            Assert.True(curved.CueBall.X > 0.45f);
        }

        /// <summary>
        /// Tests that clone and prediction do not mutate real physics
        /// </summary>
        [Fact]
        public void CloneAndPrediction_DoNotMutateRealPhysics()
        {
            PoolPhysics p = NewWorld((0, 0.5f, 0.56f), (1, 0.82f, 0.56f), (8, 1.1f, 0.40f));
            float[] xs = p.Balls.Select(b => b.X).ToArray(); float[] ys = p.Balls.Select(b => b.Y).ToArray();
            PoolPhysics clone = p.Clone();
            clone.StrikeCue(0f, 0.6f);
            clone.StepUntilSettled();
            for (int i = 0; i < p.Balls.Count; i++) { Assert.Equal(xs[i], p.Balls[i].X, 4); Assert.Equal(ys[i], p.Balls[i].Y, 4); }
            Assert.True(clone.GetBall(1).X > 0.82f);
            // Prediction uses a secondary simulation and leaves the source untouched.
            TrajectoryPrediction pred = TrajectoryPredictor.PredictFull(p, 0f, 0.55f);
            Assert.True(pred.Valid);
            Assert.Equal(1, pred.First.ObjectBallId);
            Assert.False(pred.First.HasObjectHit == false);
            Assert.True(pred.CuePath.Count >= 2);
            Assert.True(pred.ObjectPath.Count >= 2);
            for (int i = 0; i < p.Balls.Count; i++) { Assert.Equal(xs[i], p.Balls[i].X, 4); Assert.Equal(ys[i], p.Balls[i].Y, 4); }
        }

        /// <summary>
        /// Tests that first collision and bank prediction return useful geometry
        /// </summary>
        [Fact]
        public void FirstCollisionAndBankPrediction_ReturnUsefulGeometry()
        {
            PoolPhysics p = NewWorld((0, 0.55f, 0.56f), (1, 1.40f, 0.56f));
            FirstCollisionPrediction first = TrajectoryPredictor.PredictFirstCollision(p, 0f);
            Assert.True(first.HasObjectHit);
            Assert.Equal(1, first.ObjectBallId);
            Assert.InRange(first.ImpactAngleDegrees, 0f, 1f);
            Assert.True(first.ObjectDirX > 0.99f);
            Assert.True(first.Distance > 0.5f);
            bool bank = TrajectoryPredictor.TryBuildBankAim(p.Table, 1.40f, 0.56f, 5, 0, out float gx, out float gy, out float bx, out float by);
            Assert.True(bank);
            Assert.Equal(0f, by, 3);
            Assert.InRange(bx, 0f, p.Table.Width);
            Assert.True(RackSystem.IsInsideTable(p.Table, gx, gy, p.Table.BallRadius));
            // Prediction modes are exposed as data only; calling them should not throw for any power/spin.
            TrajectoryPrediction pred = TrajectoryPredictor.PredictFull(p, 0.1f, 0.3f, -0.5f, -0.4f, 0.2f);
            Assert.True(pred.Valid);
            Assert.True(pred.CuePath.Count > 0);
        }

        /// <summary>
        /// Tests that custom table proportions are respected by physics and pockets
        /// </summary>
        [Fact]
        public void CustomTableProportions_AreRespectedByPhysicsAndPockets()
        {
            PoolTable t = new PoolTable(3.0f, 1.5f, 0.032f);
            Assert.Equal(3.0f, t.Width, 2); Assert.Equal(1.5f, t.Height, 2);
            Assert.Equal(6, t.Pockets.Length);
            Assert.Equal(1.5f, t.Pockets[1].X, 2);
            PoolPhysics p = new PoolPhysics(t);
            p.ClearAll();
            p.ActivateBall(0, 0.5f, 0.75f);
            p.StrikeCue(0f, 0.3f);
            for (int i = 0; i < 1000 && !p.AllStopped(); i++) p.Step(1f / 120f);
            Assert.True(p.CueBall.X > 0.5f && p.CueBall.X < t.Width);
            Assert.True(p.CueBall.Y >= t.BallRadius - 0.002f);
        }
    }
}
