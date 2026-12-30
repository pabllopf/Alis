// --------------------------------------------------------------------------
//  File:PoolPhysics.cs
//  Alis: POOL LEGENDS - independent fixed-step billiards physics: balls, spin, friction, ball/cushion collisions and pockets
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The pocket def class
    /// </summary>
    public sealed class PocketDef
    {
        /// <summary>
        /// The index
        /// </summary>
        public int Index;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The capture radius
        /// </summary>
        public float CaptureRadius;
        /// <summary>
        /// The mouth radius
        /// </summary>
        public float MouthRadius;
        /// <summary>
        /// The is corner
        /// </summary>
        public bool IsCorner;
        /// <summary>
        /// The is side
        /// </summary>
        public bool IsSide;
    }

    /// <summary>
    /// The pool table class
    /// </summary>
    public sealed class PoolTable
    {
        /// <summary>
        /// The table width
        /// </summary>
        public float Width = PoolConstants.TableWidth;
        /// <summary>
        /// The table height
        /// </summary>
        public float Height = PoolConstants.TableHeight;
        /// <summary>
        /// The ball radius
        /// </summary>
        public float BallRadius = PoolConstants.BallRadius;
        /// <summary>
        /// The pockets
        /// </summary>
        public PocketDef[] Pockets;

        /// <summary>
        /// Initializes a new instance of the <see cref="PoolTable"/> class
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="ballRadius">The ball radius</param>
        public PoolTable(float width = PoolConstants.TableWidth, float height = PoolConstants.TableHeight, float ballRadius = PoolConstants.BallRadius)
        {
            Width = Math.Max(1.0f, width);
            Height = Math.Max(0.7f, height);
            BallRadius = Math.Max(0.012f, ballRadius);
            float cornerCapture = BallRadius * 2.24f;
            float sideCapture = BallRadius * 2.30f;
            float cornerMouth = BallRadius * 3.65f;
            float sideMouth = BallRadius * 4.05f;
            Pockets = new[]
            {
                new PocketDef { Index = 0, X = 0f, Y = 0f, CaptureRadius = cornerCapture, MouthRadius = cornerMouth, IsCorner = true },
                new PocketDef { Index = 1, X = Width * 0.5f, Y = 0f, CaptureRadius = sideCapture, MouthRadius = sideMouth, IsSide = true },
                new PocketDef { Index = 2, X = Width, Y = 0f, CaptureRadius = cornerCapture, MouthRadius = cornerMouth, IsCorner = true },
                new PocketDef { Index = 3, X = 0f, Y = Height, CaptureRadius = cornerCapture, MouthRadius = cornerMouth, IsCorner = true },
                new PocketDef { Index = 4, X = Width * 0.5f, Y = Height, CaptureRadius = sideCapture, MouthRadius = sideMouth, IsSide = true },
                new PocketDef { Index = 5, X = Width, Y = Height, CaptureRadius = cornerCapture, MouthRadius = cornerMouth, IsCorner = true }
            };
        }

        /// <summary>
        /// Gets the value of the foot spot x
        /// </summary>
        public float FootSpotX => Width * 0.75f;
        /// <summary>
        /// Gets the value of the head spot x
        /// </summary>
        public float HeadSpotX => Width * 0.25f;
        /// <summary>
        /// Gets the value of the center y
        /// </summary>
        public float CenterY => Height * 0.5f;
        /// <summary>
        /// Gets the value of the play area
        /// </summary>
        public float PlayArea => Width * Height;
    }

    /// <summary>
    /// The pool ball class
    /// </summary>
    public sealed class PoolBall
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The kind
        /// </summary>
        public BallKind Kind;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active;
        /// <summary>
        /// The pocketed
        /// </summary>
        public bool Pocketed;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The vy
        /// </summary>
        public float VX, VY;
        /// <summary>
        /// The ball radius
        /// </summary>
        public float Radius = PoolConstants.BallRadius;
        /// <summary>
        /// The ball mass
        /// </summary>
        public float Mass = PoolConstants.BallMass;
        /// <summary>
        /// The ball restitution
        /// </summary>
        public float Restitution = PoolConstants.BallRestitution;
        /// <summary>
        /// The rolling friction
        /// </summary>
        public float Friction = PoolConstants.RollingFriction;
        /// <summary>
        /// The stationary
        /// </summary>
        public BallMotionState State = BallMotionState.Stationary;
        /// <summary>
        /// The side spin
        /// </summary>
        public float SideSpin;
        /// <summary>
        /// The top spin
        /// </summary>
        public float TopSpin;
        /// <summary>
        /// The spin time
        /// </summary>
        public float SpinTime;
        /// <summary>
        /// The masse
        /// </summary>
        public float Masse;
        /// <summary>
        /// The rotation
        /// </summary>
        public float Rotation;
        /// <summary>
        /// The angular velocity
        /// </summary>
        public float AngularVelocity;
        /// <summary>
        /// The capture progress
        /// </summary>
        public float CaptureProgress;
        /// <summary>
        /// The pocket
        /// </summary>
        public float PocketX, PocketY;
        /// <summary>
        /// The pocket from
        /// </summary>
        public float PocketFromX, PocketFromY;
        /// <summary>
        /// The pocket index
        /// </summary>
        public int PocketIndex = -1;
        /// <summary>
        /// The last impact speed
        /// </summary>
        public float LastImpactSpeed;

        /// <summary>
        /// Gets the value of the is moving
        /// </summary>
        public bool IsMoving => Active && (State == BallMotionState.Sliding || State == BallMotionState.Rolling) && (Math.Abs(VX) > 0.0001f || Math.Abs(VY) > 0.0001f);
        /// <summary>
        /// Gets the value of the speed
        /// </summary>
        public float Speed => (float)Math.Sqrt(VX * VX + VY * VY);
        /// <summary>
        /// Gets the value of the spin magnitude
        /// </summary>
        public float SpinMagnitude => Math.Abs(SideSpin) + Math.Abs(TopSpin) + Math.Abs(Masse) * 0.45f;

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The pool ball</returns>
        public PoolBall Clone() => (PoolBall)MemberwiseClone();
    }

    /// <summary>
    /// The pool physics class
    /// </summary>
    public sealed class PoolPhysics
    {
        /// <summary>
        /// The table
        /// </summary>
        public PoolTable Table;
        /// <summary>
        /// The pool ball
        /// </summary>
        public List<PoolBall> Balls = new List<PoolBall>();
        /// <summary>
        /// The pool event
        /// </summary>
        public List<PoolEvent> Events = new List<PoolEvent>();
        /// <summary>
        /// The sub steps
        /// </summary>
        public int SubSteps = 4;
        /// <summary>
        /// Gets or sets the value of the last step collision count
        /// </summary>
        public int LastStepCollisionCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total simulated time
        /// </summary>
        public float TotalSimulatedTime { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="PoolPhysics"/> class
        /// </summary>
        /// <param name="table">The table</param>
        public PoolPhysics(PoolTable table = null)
        {
            Table = table ?? new PoolTable();
            for (int i = 0; i <= 15; i++)
            {
                PoolBall b = new PoolBall { Id = i, Kind = KindForId(i), Radius = Table.BallRadius, Active = false, Pocketed = false };
                Balls.Add(b);
            }
        }

        /// <summary>
        /// Kinds the for id using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The ball kind</returns>
        public static BallKind KindForId(int id)
        {
            if (id == 0) return BallKind.Cue;
            if (id == 8) return BallKind.Eight;
            if (id >= 1 && id <= 7) return BallKind.Solid;
            if (id >= 9 && id <= 15) return BallKind.Stripe;
            return BallKind.Special;
        }

        /// <summary>
        /// Gets the ball using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The pool ball</returns>
        public PoolBall GetBall(int id)
        {
            for (int i = 0; i < Balls.Count; i++) if (Balls[i].Id == id) return Balls[i];
            return null;
        }

        /// <summary>
        /// Gets the value of the cue ball
        /// </summary>
        public PoolBall CueBall => GetBall(0);

        /// <summary>
        /// Clears the all
        /// </summary>
        public void ClearAll()
        {
            for (int i = 0; i < Balls.Count; i++)
            {
                PoolBall b = Balls[i];
                b.Active = false; b.Pocketed = false; b.State = BallMotionState.Stationary; b.VX = b.VY = 0f; b.SpinTime = 0f; b.SideSpin = b.TopSpin = b.Masse = 0f;
                b.CaptureProgress = 0f; b.PocketIndex = -1; b.AngularVelocity = 0f;
            }
            Events.Clear();
        }

        /// <summary>
        /// Activates the ball using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public void ActivateBall(int id, float x, float y)
        {
            PoolBall b = GetBall(id);
            if (b == null) return;
            b.Active = true; b.Pocketed = false; b.X = x; b.Y = y; b.VX = b.VY = 0f; b.State = BallMotionState.Stationary;
            b.SideSpin = b.TopSpin = b.Masse = 0f; b.SpinTime = 0f; b.AngularVelocity = 0f; b.CaptureProgress = 0f; b.PocketIndex = -1;
        }

        /// <summary>
        /// Removes the permanently using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        public void RemovePermanently(int id)
        {
            PoolBall b = GetBall(id);
            if (b == null) return;
            b.Active = false; b.Pocketed = false; b.State = BallMotionState.Stationary; b.VX = b.VY = 0f; b.CaptureProgress = 0f; b.PocketIndex = -1;
        }

        /// <summary>
        /// Respots the ball using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public void RespotBall(int id, float x, float y)
        {
            ActivateBall(id, x, y);
        }

        /// <summary>
        /// Alls the stopped
        /// </summary>
        /// <returns>The bool</returns>
        public bool AllStopped()
        {
            for (int i = 0; i < Balls.Count; i++)
            {
                PoolBall b = Balls[i];
                if (!b.Active) continue;
                if (b.State != BallMotionState.Stationary || Math.Abs(b.VX) > 0.0001f || Math.Abs(b.VY) > 0.0001f) return false;
            }
            return true;
        }

        /// <summary>
        /// Drains the events
        /// </summary>
        /// <returns>The copy</returns>
        public List<PoolEvent> DrainEvents()
        {
            List<PoolEvent> copy = new List<PoolEvent>(Events);
            Events.Clear();
            return copy;
        }

        /// <summary>
        /// Strikes the cue using the specified angle radians
        /// </summary>
        /// <param name="angleRadians">The angle radians</param>
        /// <param name="power01">The power 01</param>
        /// <param name="sideSpin">The side spin</param>
        /// <param name="topSpin">The top spin</param>
        /// <param name="masse">The masse</param>
        /// <returns>The bool</returns>
        public bool StrikeCue(float angleRadians, float power01, float sideSpin = 0f, float topSpin = 0f, float masse = 0f)
        {
            PoolBall cue = CueBall;
            if (cue == null || !cue.Active || cue.Pocketed) return false;
            float power = PoolMath.Clamp(power01, 0f, 1f);
            if (power < 0.015f) return false;
            if (!AllStopped()) return false;
            sideSpin = PoolMath.Clamp(sideSpin, -1f, 1f);
            topSpin = PoolMath.Clamp(topSpin, -1f, 1f);
            masse = PoolMath.Clamp(masse, -1f, 1f);
            float speed = power * PoolConstants.MaxShotSpeed;
            // Elevated cue (masse) and extreme english trade a little forward speed for control/curve.
            speed *= Math.Max(0.55f, 1f - 0.045f * Math.Abs(topSpin) - 0.03f * Math.Abs(sideSpin) - 0.08f * Math.Abs(masse));
            float dx = (float)Math.Cos(angleRadians), dy = (float)Math.Sin(angleRadians);
            PoolMath.Normalize(ref dx, ref dy);
            cue.VX = dx * speed; cue.VY = dy * speed;
            cue.SideSpin = sideSpin; cue.TopSpin = topSpin; cue.Masse = masse;
            float spinAmount = Math.Abs(sideSpin) + Math.Abs(topSpin) + Math.Abs(masse) * 0.7f;
            cue.SpinTime = spinAmount > 0.025f ? 0.95f + spinAmount * 0.55f : 0f;
            cue.State = spinAmount > 0.025f ? BallMotionState.Sliding : BallMotionState.Rolling;
            cue.AngularVelocity = speed / Math.Max(0.001f, cue.Radius);
            cue.LastImpactSpeed = speed;
            Events.Add(new PoolEvent { Type = PoolEventType.CueStrike, Text = "Cue strike", X = cue.X, Y = cue.Y, Value = speed, BallA = 0 });
            return true;
        }

        /// <summary>
        /// Steps the dt
        /// </summary>
        /// <param name="dt">The dt</param>
        public void Step(float dt)
        {
            if (dt <= 0f) return;
            float frame = Math.Min(0.05f, dt);
            TotalSimulatedTime += frame;
            LastStepCollisionCount = 0;
            int sub = Math.Max(1, SubSteps);
            float h = frame / sub;
            for (int s = 0; s < sub; s++) StepSub(h);
            for (int i = 0; i < Balls.Count; i++)
            {
                PoolBall b = Balls[i];
                if (b.Pocketed && b.CaptureProgress < 1f) b.CaptureProgress = Math.Min(1f, b.CaptureProgress + frame / 0.42f);
            }
        }

        /// <summary>
        /// Steps the until settled using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="maxSeconds">The max seconds</param>
        /// <param name="maxSteps">The max steps</param>
        public void StepUntilSettled(float dt = 1f / 120f, float maxSeconds = 20f, int maxSteps = 4000)
        {
            int steps = 0;
            while (!AllStopped() && steps * dt < maxSeconds && steps < maxSteps)
            {
                Step(dt);
                steps++;
            }
        }

        /// <summary>
        /// Steps the sub using the specified h
        /// </summary>
        /// <param name="h">The </param>
        private void StepSub(float h)
        {
            // 1. Integrate motion, spin and friction.
            for (int i = 0; i < Balls.Count; i++)
            {
                PoolBall b = Balls[i];
                if (!b.Active || b.State == BallMotionState.Stationary) continue;
                float speed = b.Speed;
                if (speed <= 0.00001f) { StopBall(b); continue; }

                // Elevated cue / masse curve: a lateral acceleration perpendicular to travel.
                if (b.SpinTime > 0f && Math.Abs(b.Masse) > 0.001f)
                {
                    float nx = -b.VY / speed, ny = b.VX / speed;
                    float curve = b.Masse * PoolConstants.MasseCurveStrength * Math.Min(1f, speed / 2.2f);
                    b.VX += nx * curve * h;
                    b.VY += ny * curve * h;
                    speed = b.Speed;
                }

                if (b.SpinTime > 0f)
                {
                    b.SpinTime = Math.Max(0f, b.SpinTime - h);
                    float spinFade = Math.Max(0f, 1f - h * 0.22f);
                    b.SideSpin *= spinFade; b.TopSpin *= spinFade; b.Masse *= spinFade;
                    if (b.SpinTime <= 0f) { b.SideSpin *= 0.25f; b.TopSpin *= 0.25f; b.Masse = 0f; b.State = BallMotionState.Rolling; }
                    else if (speed < 0.55f) b.State = BallMotionState.Rolling;
                }

                float friction = b.State == BallMotionState.Sliding ? PoolConstants.SlidingFriction : PoolConstants.RollingFriction;
                friction *= Math.Max(0.25f, b.Friction / PoolConstants.RollingFriction);
                float newSpeed = Math.Max(0f, speed - friction * h);
                if (newSpeed <= PoolConstants.StopSpeed)
                {
                    StopBall(b);
                    continue;
                }
                float scale = newSpeed / speed;
                b.VX *= scale; b.VY *= scale;
                float targetAngular = newSpeed / Math.Max(0.001f, b.Radius);
                float angularBlend = Math.Min(1f, h * 16f);
                b.AngularVelocity += (targetAngular - b.AngularVelocity) * angularBlend;
                b.Rotation += b.AngularVelocity * h;
                if (b.Rotation > (float)(Math.PI * 2.0)) b.Rotation -= (float)(Math.PI * 2.0);
                b.X += b.VX * h;
                b.Y += b.VY * h;
            }

            // 2. Pocket detection and capture.
            for (int i = 0; i < Balls.Count; i++)
            {
                PoolBall b = Balls[i];
                if (!b.Active) continue;
                CheckPockets(b);
            }

            // 3. Cushion collisions.
            for (int i = 0; i < Balls.Count; i++)
            {
                PoolBall b = Balls[i];
                if (!b.Active) continue;
                ResolveCushionsFixed(b);
            }

            // 4. Ball-ball collisions with iterative positional correction and impulses.
            for (int iteration = 0; iteration < 2; iteration++)
            {
                for (int i = 0; i < Balls.Count; i++)
                {
                    PoolBall a = Balls[i];
                    if (!a.Active) continue;
                    for (int j = i + 1; j < Balls.Count; j++)
                    {
                        PoolBall b = Balls[j];
                        if (!b.Active) continue;
                        ResolveBallPair(a, b, iteration == 0);
                    }
                }
            }

            // 5. Final hard safety: only intervene if a ball has truly escaped the outer table bounds.
            // Balls inside the cushion margin are normally handled by ResolveCushionsFixed, and balls in a
            // pocket mouth are allowed to travel into the capture zone before CheckPockets marks them captured.
            for (int i = 0; i < Balls.Count; i++)
            {
                PoolBall b = Balls[i];
                if (!b.Active) continue;
                float r = b.Radius;
                float margin = r * 0.08f;
                if (b.X < -margin || b.X > Table.Width + margin || b.Y < -margin || b.Y > Table.Height + margin)
                {
                    if (!CheckPockets(b))
                    {
                        b.X = PoolMath.Clamp(b.X, r, Table.Width - r);
                        b.Y = PoolMath.Clamp(b.Y, r, Table.Height - r);
                        b.VX *= -0.25f; b.VY *= -0.25f;
                    }
                }
            }
        }

        /// <summary>
        /// Stops the ball using the specified b
        /// </summary>
        /// <param name="b">The </param>
        private static void StopBall(PoolBall b)
        {
            b.VX = 0f; b.VY = 0f; b.State = BallMotionState.Stationary; b.AngularVelocity = 0f;
            b.SideSpin = 0f; b.TopSpin = 0f; b.Masse = 0f; b.SpinTime = 0f;
        }

        /// <summary>
        /// Resolves the ball pair using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="emitEvent">The emit event</param>
        private void ResolveBallPair(PoolBall a, PoolBall b, bool emitEvent)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float minDist = a.Radius + b.Radius;
            float dist2 = dx * dx + dy * dy;
            if (dist2 >= minDist * minDist) return;
            float dist = (float)Math.Sqrt(dist2);
            float nx, ny;
            if (dist < 1e-6f) { nx = 1f; ny = 0f; dist = 0.00001f; } else { nx = dx / dist; ny = dy / dist; }
            float invA = 1f / Math.Max(0.001f, a.Mass), invB = 1f / Math.Max(0.001f, b.Mass);
            float invTotal = invA + invB;
            float overlap = minDist - dist;
            float correction = Math.Max(0f, overlap - 0.00015f) / invTotal * 0.82f;
            a.X -= nx * correction * invA; a.Y -= ny * correction * invA;
            b.X += nx * correction * invB; b.Y += ny * correction * invB;

            float rvx = b.VX - a.VX, rvy = b.VY - a.VY;
            float vn = rvx * nx + rvy * ny;
            if (vn >= 0f) return;
            float impactSpeed = -vn;
            float e = Math.Min(a.Restitution, b.Restitution);
            float impulse = -(1f + e) * vn / invTotal;
            a.VX -= impulse * nx * invA; a.VY -= impulse * ny * invA;
            b.VX += impulse * nx * invB; b.VY += impulse * ny * invB;

            // Vertical spin (top/back) transfers into forward/backward motion of the spinning ball.
            ApplyVerticalSpinKick(a, nx, ny, impactSpeed);
            ApplyVerticalSpinKick(b, -nx, -ny, impactSpeed);

            // Side spin produces a small tangential throw on the object ball.
            if (Math.Abs(a.SideSpin) > 0.001f)
            {
                float tx = -ny, ty = nx;
                float throwSpeed = a.SideSpin * impactSpeed * 0.055f;
                b.VX += tx * throwSpeed; b.VY += ty * throwSpeed;
            }
            if (Math.Abs(b.SideSpin) > 0.001f)
            {
                float tx = -ny, ty = nx;
                float throwSpeed = -b.SideSpin * impactSpeed * 0.055f;
                a.VX += tx * throwSpeed; a.VY += ty * throwSpeed;
            }
            a.SideSpin *= 0.86f; b.SideSpin *= 0.86f;
            a.LastImpactSpeed = impactSpeed; b.LastImpactSpeed = impactSpeed;
            if (a.Speed > 0.03f && a.State == BallMotionState.Stationary) a.State = a.SpinTime > 0f ? BallMotionState.Sliding : BallMotionState.Rolling;
            if (b.Speed > 0.03f && b.State == BallMotionState.Stationary) b.State = b.SpinTime > 0f ? BallMotionState.Sliding : BallMotionState.Rolling;
            CapSpeed(a); CapSpeed(b);
            if (emitEvent)
            {
                LastStepCollisionCount++;
                Events.Add(new PoolEvent { Type = PoolEventType.BallHit, Text = "Ball hit", X = a.X + nx * a.Radius, Y = a.Y + ny * a.Radius, Value = impactSpeed, BallA = a.Id, BallB = b.Id });
            }
        }

        /// <summary>
        /// Applies the vertical spin kick using the specified b
        /// </summary>
        /// <param name="b">The </param>
        /// <param name="nx">The nx</param>
        /// <param name="ny">The ny</param>
        /// <param name="impactSpeed">The impact speed</param>
        private static void ApplyVerticalSpinKick(PoolBall b, float nx, float ny, float impactSpeed)
        {
            if (b.SpinTime <= 0f || Math.Abs(b.TopSpin) <= 0.01f) return;
            float gain = b.TopSpin * impactSpeed * 0.52f;
            // topSpin > 0 keeps the ball rolling forward after contact, backspin < 0 pulls it back.
            b.VX += nx * gain; b.VY += ny * gain;
            b.TopSpin *= 0.55f;
            b.SpinTime = Math.Max(0f, b.SpinTime - 0.22f);
            if (b.Speed > 0.03f && b.State == BallMotionState.Stationary) b.State = BallMotionState.Rolling;
            CapSpeed(b);
        }

        /// <summary>
        /// Caps the speed using the specified b
        /// </summary>
        /// <param name="b">The </param>
        private static void CapSpeed(PoolBall b)
        {
            float max = PoolConstants.MaxShotSpeed * 1.22f;
            float s = b.Speed;
            if (s > max) { float k = max / s; b.VX *= k; b.VY *= k; }
        }

        /// <summary>
        /// Ises the near pocket mouth for ball using the specified b
        /// </summary>
        /// <param name="b">The </param>
        /// <param name="rail">The rail</param>
        /// <param name="horizontalRail">The horizontal rail</param>
        /// <returns>The bool</returns>
        private bool IsNearPocketMouthForBall(PoolBall b, float rail, bool horizontalRail)
        {
            for (int i = 0; i < Table.Pockets.Length; i++)
            {
                PocketDef p = Table.Pockets[i];
                if (horizontalRail)
                {
                    if (Math.Abs(p.Y - rail) > 0.001f) continue;
                    if (Math.Abs(p.X - b.X) <= p.MouthRadius) return true;
                }
                else
                {
                    if (Math.Abs(p.X - rail) > 0.001f) continue;
                    if (Math.Abs(p.Y - b.Y) <= p.MouthRadius) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Adds the cushion event using the specified b
        /// </summary>
        /// <param name="b">The </param>
        /// <param name="before">The before</param>
        /// <param name="sideSign">The side sign</param>
        /// <param name="horizontal">The horizontal</param>
        private void AddCushionEvent(PoolBall b, float before, float sideSign, bool horizontal)
        {
            if (before <= 0.08f) return;
            if (horizontal) b.VX += sideSign * b.SideSpin * before * 0.26f;
            else b.VY += sideSign * b.SideSpin * before * 0.26f;
            b.TopSpin *= 0.72f; b.SideSpin *= 0.55f;
            b.State = b.Speed > 0.02f ? (b.SpinTime > 0f ? BallMotionState.Sliding : BallMotionState.Rolling) : BallMotionState.Stationary;
            CapSpeed(b);
            Events.Add(new PoolEvent { Type = PoolEventType.Cushion, Text = "Cushion", X = b.X, Y = b.Y, Value = before, BallA = b.Id });
        }

        /// <summary>
        /// Checks the pockets using the specified b
        /// </summary>
        /// <param name="b">The </param>
        /// <returns>The bool</returns>
        private bool CheckPockets(PoolBall b)
        {
            for (int i = 0; i < Table.Pockets.Length; i++)
            {
                PocketDef p = Table.Pockets[i];
                float dx = b.X - p.X, dy = b.Y - p.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                bool outside = b.X < -b.Radius * 0.12f || b.X > Table.Width + b.Radius * 0.12f || b.Y < -b.Radius * 0.12f || b.Y > Table.Height + b.Radius * 0.12f;
                if (d <= p.CaptureRadius || (outside && d <= p.MouthRadius + b.Radius * 1.35f))
                {
                    CaptureBall(b, p);
                    return true;
                }
            }
            float r = b.Radius;
            if (b.X < -r || b.X > Table.Width + r || b.Y < -r || b.Y > Table.Height + r)
            {
                b.X = PoolMath.Clamp(b.X, r, Table.Width - r);
                b.Y = PoolMath.Clamp(b.Y, r, Table.Height - r);
                b.VX *= -0.3f; b.VY *= -0.3f;
            }
            return false;
        }

        /// <summary>
        /// Captures the ball using the specified b
        /// </summary>
        /// <param name="b">The </param>
        /// <param name="p">The </param>
        private void CaptureBall(PoolBall b, PocketDef p)
        {
            b.PocketFromX = b.X; b.PocketFromY = b.Y;
            b.PocketX = p.X; b.PocketY = p.Y; b.PocketIndex = p.Index;
            b.CaptureProgress = 0f;
            b.Active = false; b.Pocketed = true; b.State = BallMotionState.Pocketed;
            b.VX = b.VY = 0f; b.AngularVelocity = 0f; b.SideSpin = b.TopSpin = b.Masse = 0f; b.SpinTime = 0f;
            Events.Add(new PoolEvent { Type = PoolEventType.Pocket, Text = "Pocket " + b.Id, X = p.X, Y = p.Y, Value = p.Index, BallA = b.Id, PocketIndex = p.Index });
        }

        // The actual cushion resolver must query the ball's own Y for vertical rails.
        /// <summary>
        /// Resolves the cushions fixed using the specified b
        /// </summary>
        /// <param name="b">The </param>
        private void ResolveCushionsFixed(PoolBall b)
        {
            float r = b.Radius;
            if (b.Y < r || b.Y > Table.Height - r)
            {
                float railY = b.Y < r ? 0f : Table.Height;
                if (IsNearPocketMouthForBall(b, railY, true)) return;
                float before = Math.Abs(b.VY);
                if (b.Y < r) { b.Y = r; if (b.VY < 0f) b.VY = -b.VY * PoolConstants.CushionRestitution; }
                else { b.Y = Table.Height - r; if (b.VY > 0f) b.VY = -b.VY * PoolConstants.CushionRestitution; }
                AddCushionEvent(b, before, railY == 0f ? 1f : -1f, true);
            }
            if (b.X < r || b.X > Table.Width - r)
            {
                float railX = b.X < r ? 0f : Table.Width;
                if (IsNearPocketMouthForBall(b, railX, false)) return;
                float before = Math.Abs(b.VX);
                if (b.X < r) { b.X = r; if (b.VX < 0f) b.VX = -b.VX * PoolConstants.CushionRestitution; }
                else { b.X = Table.Width - r; if (b.VX > 0f) b.VX = -b.VX * PoolConstants.CushionRestitution; }
                AddCushionEvent(b, before, railX == 0f ? -1f : 1f, false);
            }
        }

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The clone</returns>
        public PoolPhysics Clone()
        {
            PoolTable table = new PoolTable(Table.Width, Table.Height, Table.BallRadius);
            PoolPhysics clone = new PoolPhysics(table) { SubSteps = SubSteps };
            for (int i = 0; i < Balls.Count; i++) clone.Balls[i] = Balls[i].Clone();
            return clone;
        }

        /// <summary>
        /// Balls the travel distance estimate using the specified ball id
        /// </summary>
        /// <param name="ballId">The ball id</param>
        /// <returns>The float</returns>
        public float BallTravelDistanceEstimate(int ballId)
        {
            PoolBall b = GetBall(ballId);
            if (b == null) return 0f;
            return b.Speed * b.Speed / (2f * PoolConstants.RollingFriction);
        }
    }
}
