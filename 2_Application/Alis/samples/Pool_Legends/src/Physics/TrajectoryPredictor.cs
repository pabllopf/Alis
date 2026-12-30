// --------------------------------------------------------------------------
//  File:TrajectoryPredictor.cs
//  Alis: POOL LEGENDS - aim line, first-collision, bank and full secondary-simulation trajectory prediction
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The first collision prediction class
    /// </summary>
    public sealed class FirstCollisionPrediction
    {
        /// <summary>
        /// The has object hit
        /// </summary>
        public bool HasObjectHit;
        /// <summary>
        /// The object ball id
        /// </summary>
        public int ObjectBallId = -1;
        /// <summary>
        /// The cue start
        /// </summary>
        public float CueStartX, CueStartY;
        /// <summary>
        /// The cue contact
        /// </summary>
        public float CueContactX, CueContactY;
        /// <summary>
        /// The object
        /// </summary>
        public float ObjectX, ObjectY;
        /// <summary>
        /// The object dir
        /// </summary>
        public float ObjectDirX, ObjectDirY;
        /// <summary>
        /// The cue deflect dir
        /// </summary>
        public float CueDeflectDirX, CueDeflectDirY;
        /// <summary>
        /// The impact angle degrees
        /// </summary>
        public float ImpactAngleDegrees;
        /// <summary>
        /// The distance
        /// </summary>
        public float Distance;
        /// <summary>
        /// The has cushion
        /// </summary>
        public bool HasCushion;
        /// <summary>
        /// The cushion
        /// </summary>
        public float CushionX, CushionY;
        /// <summary>
        /// The end
        /// </summary>
        public float EndX, EndY;
        /// <summary>
        /// The predicted object pocket
        /// </summary>
        public int PredictedObjectPocket = -1;
    }

    /// <summary>
    /// The trajectory prediction class
    /// </summary>
    public sealed class TrajectoryPrediction
    {
        /// <summary>
        /// The valid
        /// </summary>
        public bool Valid;
        /// <summary>
        /// The aim angle
        /// </summary>
        public float AimAngle;
        /// <summary>
        /// The power
        /// </summary>
        public float Power;
        /// <summary>
        /// The masse
        /// </summary>
        public float SideSpin, TopSpin, Masse;
        /// <summary>
        /// The first collision prediction
        /// </summary>
        public FirstCollisionPrediction First = new FirstCollisionPrediction();
        /// <summary>
        /// The 
        /// </summary>
        public List<(float x, float y)> CuePath = new List<(float x, float y)>();
        /// <summary>
        /// The 
        /// </summary>
        public List<(float x, float y)> ObjectPath = new List<(float x, float y)>();
        /// <summary>
        /// The 
        /// </summary>
        public List<(float x, float y)> BankPoints = new List<(float x, float y)>();
        /// <summary>
        /// The predicted cue pocket
        /// </summary>
        public int PredictedCuePocket = -1;
        /// <summary>
        /// The predicted object pocket
        /// </summary>
        public int PredictedObjectPocket = -1;
        /// <summary>
        /// The cue end
        /// </summary>
        public float CueEndX, CueEndY;
        /// <summary>
        /// The object end
        /// </summary>
        public float ObjectEndX, ObjectEndY;
        /// <summary>
        /// The cushion bounces
        /// </summary>
        public int CushionBounces;
        /// <summary>
        /// The ball contacts
        /// </summary>
        public int BallContacts;
        /// <summary>
        /// The simulation seconds
        /// </summary>
        public float SimulationSeconds;
    }

    /// <summary>
    /// The trajectory predictor class
    /// </summary>
    public static class TrajectoryPredictor
    {
        /// <summary>
        /// Predicts the first collision using the specified physics
        /// </summary>
        /// <param name="physics">The physics</param>
        /// <param name="aimAngle">The aim angle</param>
        /// <param name="cueBallId">The cue ball id</param>
        /// <returns>The result</returns>
        public static FirstCollisionPrediction PredictFirstCollision(PoolPhysics physics, float aimAngle, int cueBallId = 0)
        {
            FirstCollisionPrediction result = new FirstCollisionPrediction();
            if (physics == null) return result;
            PoolTable t = physics.Table;
            PoolBall cue = physics.GetBall(cueBallId);
            if (cue == null || !cue.Active) return result;
            float dx = (float)Math.Cos(aimAngle), dy = (float)Math.Sin(aimAngle);
            PoolMath.Normalize(ref dx, ref dy);
            result.CueStartX = cue.X; result.CueStartY = cue.Y;
            float r = t.BallRadius;
            float bestT = float.MaxValue; int bestId = -1;
            float minX = r, maxX = t.Width - r, minY = r, maxY = t.Height - r;
            float cx = cue.X, cy = cue.Y;
            foreach (PoolBall b in physics.Balls)
            {
                if (!b.Active || b.Id == cueBallId) continue;
                float ox = b.X - cx, oy = b.Y - cy;
                float along = ox * dx + oy * dy;
                if (along <= 0f) continue;
                float perp2 = ox * ox + oy * oy - along * along;
                float sumR = r + b.Radius;
                if (perp2 > sumR * sumR) continue;
                float back = (float)Math.Sqrt(Math.Max(0f, sumR * sumR - perp2));
                float hitT = along - back;
                if (hitT < 0f) hitT = 0f;
                // The cue must reach the ball before it leaves the table.
                if (hitT < bestT) { bestT = hitT; bestId = b.Id; }
            }
            // Distance to cushions.
            float tc = float.MaxValue; int cushion = -1;
            if (dx > 1e-6f) { float v = (maxX - cx) / dx; if (v >= 0 && v < tc) { tc = v; cushion = 2; } }
            if (dx < -1e-6f) { float v = (minX - cx) / dx; if (v >= 0 && v < tc) { tc = v; cushion = 3; } }
            if (dy > 1e-6f) { float v = (maxY - cy) / dy; if (v >= 0 && v < tc) { tc = v; cushion = 1; } }
            if (dy < -1e-6f) { float v = (minY - cy) / dy; if (v >= 0 && v < tc) { tc = v; cushion = 0; } }
            if (bestId >= 0 && bestT <= tc + 0.0001f)
            {
                PoolBall target = physics.GetBall(bestId);
                result.HasObjectHit = true; result.ObjectBallId = bestId; result.Distance = bestT;
                result.CueContactX = cx + dx * bestT; result.CueContactY = cy + dy * bestT;
                result.ObjectX = target.X; result.ObjectY = target.Y;
                float nx = target.X - result.CueContactX, ny = target.Y - result.CueContactY;
                PoolMath.Normalize(ref nx, ref ny);
                result.ObjectDirX = nx; result.ObjectDirY = ny;
                // Cue ball rolls along the tangent line after a natural-angle collision.
                float tangentX = dx - nx * (dx * nx + dy * ny);
                float tangentY = dy - ny * (dx * nx + dy * ny);
                PoolMath.Normalize(ref tangentX, ref tangentY);
                result.CueDeflectDirX = tangentX; result.CueDeflectDirY = tangentY;
                float dot = PoolMath.Clamp(dx * nx + dy * ny, -1f, 1f);
                result.ImpactAngleDegrees = (float)(Math.Acos(dot) * 180.0 / Math.PI);
                result.EndX = result.CueContactX; result.EndY = result.CueContactY;
                // Estimate a pocket the object ball may reach along its natural line.
                float bestPocketAlong = float.MaxValue;
                for (int i = 0; i < t.Pockets.Length; i++)
                {
                    PocketDef p = t.Pockets[i];
                    float px = p.X - target.X, py = p.Y - target.Y;
                    float along = px * nx + py * ny;
                    if (along <= 0f) continue;
                    float perp2 = px * px + py * py - along * along;
                    float reach = p.CaptureRadius + target.Radius * 0.45f;
                    if (perp2 <= reach * reach && along < bestPocketAlong) { bestPocketAlong = along; result.PredictedObjectPocket = i; }
                }
            }
            else
            {
                result.HasCushion = cushion >= 0;
                if (cushion >= 0)
                {
                    result.Distance = tc; result.CushionX = cx + dx * tc; result.CushionY = cy + dy * tc;
                    result.EndX = result.CushionX; result.EndY = result.CushionY;
                }
                else { result.Distance = 0f; result.EndX = cx; result.EndY = cy; }
            }
            return result;
        }

        /// <summary>
        /// Predicts the full using the specified physics
        /// </summary>
        /// <param name="physics">The physics</param>
        /// <param name="aimAngle">The aim angle</param>
        /// <param name="power01">The power 01</param>
        /// <param name="sideSpin">The side spin</param>
        /// <param name="topSpin">The top spin</param>
        /// <param name="masse">The masse</param>
        /// <param name="cueBallId">The cue ball id</param>
        /// <param name="maxSeconds">The max seconds</param>
        /// <returns>The pred</returns>
        public static TrajectoryPrediction PredictFull(PoolPhysics physics, float aimAngle, float power01, float sideSpin = 0f, float topSpin = 0f, float masse = 0f, int cueBallId = 0, float maxSeconds = 7f)
        {
            TrajectoryPrediction pred = new TrajectoryPrediction { AimAngle = aimAngle, Power = power01, SideSpin = sideSpin, TopSpin = topSpin, Masse = masse };
            if (physics == null) return pred;
            PoolBall cue = physics.GetBall(cueBallId);
            if (cue == null || !cue.Active) return pred;
            pred.First = PredictFirstCollision(physics, aimAngle, cueBallId);
            pred.PredictedObjectPocket = pred.First.PredictedObjectPocket;
            PoolPhysics clone = physics.Clone();
            clone.Events.Clear();
            if (!clone.StrikeCue(aimAngle, power01, sideSpin, topSpin, masse)) return pred;
            clone.Events.Clear();
            pred.Valid = true;
            PoolBall cc = clone.GetBall(cueBallId);
            pred.CuePath.Add((cc.X, cc.Y));
            float stepDt = 1f / 90f;
            int maxSteps = (int)(maxSeconds / stepDt);
            int firstId = -1;
            bool trackingObject = false;
            float lastCueX = cc.X, lastCueY = cc.Y;
            float lastObjX = 0f, lastObjY = 0f;
            bool objectTracked = false;
            int steps = 0;
            for (int step = 0; step < maxSteps; step++)
            {
                clone.Step(stepDt);
                steps++;
                List<PoolEvent> evs = clone.DrainEvents();
                foreach (PoolEvent ev in evs)
                {
                    if (ev.Type == PoolEventType.BallHit)
                    {
                        pred.BallContacts++;
                        if (firstId < 0 && (ev.BallA == cueBallId || ev.BallB == cueBallId))
                        {
                            firstId = ev.BallA == cueBallId ? ev.BallB : ev.BallA;
                            trackingObject = true;
                            PoolBall ob = clone.GetBall(firstId);
                            if (ob != null) { lastObjX = ob.X; lastObjY = ob.Y; pred.ObjectPath.Add((ob.X, ob.Y)); objectTracked = true; }
                        }
                    }
                    else if (ev.Type == PoolEventType.Cushion)
                    {
                        pred.CushionBounces++;
                        bool add = true;
                        for (int i = 0; i < pred.BankPoints.Count; i++)
                            if (Math.Abs(pred.BankPoints[i].x - ev.X) < 0.012f && Math.Abs(pred.BankPoints[i].y - ev.Y) < 0.012f) { add = false; break; }
                        if (add) pred.BankPoints.Add((ev.X, ev.Y));
                    }
                    else if (ev.Type == PoolEventType.Pocket)
                    {
                        if (ev.BallA == cueBallId) pred.PredictedCuePocket = ev.PocketIndex;
                        if (firstId >= 0 && ev.BallA == firstId) pred.PredictedObjectPocket = ev.PocketIndex;
                    }
                }
                if (cc.Active)
                {
                    float dl = PoolMath.Length(cc.X - lastCueX, cc.Y - lastCueY);
                    if (dl > 0.018f) { pred.CuePath.Add((cc.X, cc.Y)); lastCueX = cc.X; lastCueY = cc.Y; }
                }
                if (trackingObject && firstId >= 0)
                {
                    PoolBall ob = clone.GetBall(firstId);
                    if (ob != null)
                    {
                        if (ob.Pocketed && ob.CaptureProgress <= 0f) { }
                        if (ob.Active)
                        {
                            float dl = PoolMath.Length(ob.X - lastObjX, ob.Y - lastObjY);
                            if (dl > 0.018f) { pred.ObjectPath.Add((ob.X, ob.Y)); lastObjX = ob.X; lastObjY = ob.Y; }
                        }
                        else if (ob.Pocketed && objectTracked && (pred.ObjectPath.Count == 0 || Math.Abs(pred.ObjectPath[pred.ObjectPath.Count - 1].x - ob.PocketX) > 0.001f))
                        {
                            pred.ObjectPath.Add((ob.PocketX, ob.PocketY));
                        }
                    }
                }
                if (clone.AllStopped()) break;
            }
            pred.SimulationSeconds = steps * stepDt;
            cc = clone.GetBall(cueBallId);
            pred.CueEndX = cc.Active ? cc.X : cc.PocketX; pred.CueEndY = cc.Active ? cc.Y : cc.PocketY;
            if (pred.CuePath.Count == 0 || Math.Abs(pred.CuePath[pred.CuePath.Count - 1].x - pred.CueEndX) > 0.001f || Math.Abs(pred.CuePath[pred.CuePath.Count - 1].y - pred.CueEndY) > 0.001f)
                pred.CuePath.Add((pred.CueEndX, pred.CueEndY));
            if (firstId >= 0)
            {
                PoolBall ob = clone.GetBall(firstId);
                if (ob != null)
                {
                    pred.ObjectEndX = ob.Active ? ob.X : ob.PocketX; pred.ObjectEndY = ob.Active ? ob.Y : ob.PocketY;
                    if (pred.ObjectPath.Count == 0 || Math.Abs(pred.ObjectPath[pred.ObjectPath.Count - 1].x - pred.ObjectEndX) > 0.001f || Math.Abs(pred.ObjectPath[pred.ObjectPath.Count - 1].y - pred.ObjectEndY) > 0.001f)
                        pred.ObjectPath.Add((pred.ObjectEndX, pred.ObjectEndY));
                }
            }
            return pred;
        }

        /// <summary>
        /// Tries the build bank aim using the specified table
        /// </summary>
        /// <param name="table">The table</param>
        /// <param name="targetX">The target</param>
        /// <param name="targetY">The target</param>
        /// <param name="pocketIndex">The pocket index</param>
        /// <param name="railIndex">The rail index</param>
        /// <param name="ghostX">The ghost</param>
        /// <param name="ghostY">The ghost</param>
        /// <param name="bounceX">The bounce</param>
        /// <param name="bounceY">The bounce</param>
        /// <returns>The bool</returns>
        public static bool TryBuildBankAim(PoolTable table, float targetX, float targetY, int pocketIndex, int railIndex, out float ghostX, out float ghostY, out float bounceX, out float bounceY)
        {
            ghostX = ghostY = bounceX = bounceY = 0f;
            if (table == null || pocketIndex < 0 || pocketIndex >= table.Pockets.Length) return false;
            PocketDef p = table.Pockets[pocketIndex];
            float mx = p.X, my = p.Y;
            if (railIndex == 0) my = -p.Y;              // top rail y=0
            else if (railIndex == 1) my = 2f * table.Height - p.Y; // bottom
            else if (railIndex == 2) mx = -p.X;         // left
            else if (railIndex == 3) mx = 2f * table.Width - p.X; // right
            else return false;
            float vx = mx - targetX, vy = my - targetY;
            if (Math.Abs(vx) < 1e-6f && Math.Abs(vy) < 1e-6f) return false;
            float t = float.MaxValue;
            if (railIndex == 0 || railIndex == 1)
            {
                if (Math.Abs(vy) < 1e-6f) return false;
                float railY = railIndex == 0 ? 0f : table.Height;
                t = (railY - targetY) / vy;
                bounceX = targetX + vx * t; bounceY = railY;
                if (bounceX < table.BallRadius || bounceX > table.Width - table.BallRadius) return false;
            }
            else
            {
                if (Math.Abs(vx) < 1e-6f) return false;
                float railX = railIndex == 2 ? 0f : table.Width;
                t = (railX - targetX) / vx;
                bounceX = railX; bounceY = targetY + vy * t;
                if (bounceY < table.BallRadius || bounceY > table.Height - table.BallRadius) return false;
            }
            if (t <= 0f) return false;
            float dx = bounceX - targetX, dy = bounceY - targetY;
            PoolMath.Normalize(ref dx, ref dy);
            ghostX = targetX - dx * (2f * table.BallRadius);
            ghostY = targetY - dy * (2f * table.BallRadius);
            return RackSystem.IsInsideTable(table, ghostX, ghostY, table.BallRadius);
        }

        /// <summary>
        /// Paths the clear using the specified physics
        /// </summary>
        /// <param name="physics">The physics</param>
        /// <param name="fromX">The from</param>
        /// <param name="fromY">The from</param>
        /// <param name="toX">The to</param>
        /// <param name="toY">The to</param>
        /// <param name="clearanceRadius">The clearance radius</param>
        /// <param name="ignoreBallA">The ignore ball</param>
        /// <param name="ignoreBallB">The ignore ball</param>
        /// <returns>The bool</returns>
        public static bool PathClear(PoolPhysics physics, float fromX, float fromY, float toX, float toY, float clearanceRadius, int ignoreBallA = -1, int ignoreBallB = -1)
        {
            float dx = toX - fromX, dy = toY - fromY;
            float len2 = dx * dx + dy * dy;
            if (len2 < 1e-9f) return true;
            foreach (PoolBall b in physics.Balls)
            {
                if (!b.Active || b.Id == ignoreBallA || b.Id == ignoreBallB) continue;
                float t = ((b.X - fromX) * dx + (b.Y - fromY) * dy) / len2;
                if (t < 0f || t > 1f) continue;
                float px = fromX + dx * t, py = fromY + dy * t;
                float dist = PoolMath.Length(b.X - px, b.Y - py);
                if (dist < b.Radius + clearanceRadius) return false;
            }
            return true;
        }
    }
}
