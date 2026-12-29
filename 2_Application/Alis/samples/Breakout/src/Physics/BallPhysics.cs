// --------------------------------------------------------------------------
//  File:BallPhysics.cs
//  Alis: BREAKOUT ULTIMATE ARCADE EDITION - circle/rectangle collision and reflection helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.Breakout
{
    public struct CollisionInfo
    {
        public bool Hit;
        public float NormalX;
        public float NormalY;
        public float Penetration;
    }

    public static class BallPhysics
    {
        public static CollisionInfo CircleRect(float cx, float cy, float radius, float rx, float ry, float rw, float rh)
        {
            CollisionInfo info = new CollisionInfo();
            float closestX = Math.Max(rx, Math.Min(cx, rx + rw));
            float closestY = Math.Max(ry, Math.Min(cy, ry + rh));
            float dx = cx - closestX;
            float dy = cy - closestY;
            float dist2 = dx * dx + dy * dy;
            if (dist2 > radius * radius) return info;
            if (dist2 > 0.000001f)
            {
                float dist = (float)Math.Sqrt(dist2);
                info.Hit = true;
                info.NormalX = dx / dist;
                info.NormalY = dy / dist;
                info.Penetration = radius - dist;
                return info;
            }
            // Center is inside the rectangle: push out along the closest edge.
            float left = cx - rx;
            float right = rx + rw - cx;
            float top = cy - ry;
            float bottom = ry + rh - cy;
            float min = left;
            info.NormalX = -1f; info.NormalY = 0f;
            if (right < min) { min = right; info.NormalX = 1f; info.NormalY = 0f; }
            if (top < min) { min = top; info.NormalX = 0f; info.NormalY = -1f; }
            if (bottom < min) { min = bottom; info.NormalX = 0f; info.NormalY = 1f; }
            info.Hit = true;
            info.Penetration = min + radius;
            return info;
        }

        public static bool Reflect(ref float vx, ref float vy, float nx, float ny)
        {
            float dot = vx * nx + vy * ny;
            if (dot >= 0f) return false;
            vx -= 2f * dot * nx;
            vy -= 2f * dot * ny;
            return true;
        }

        public static void EnforceVertical(ref float vx, ref float vy, float minRatio, float speed)
        {
            if (speed <= 0.001f) return;
            float minVertical = speed * minRatio;
            if (Math.Abs(vy) < minVertical)
            {
                float sign = vy < 0f ? -1f : 1f;
                vy = sign * minVertical;
                float vx2 = speed * speed - vy * vy;
                if (vx2 < 0f) vx2 = 0f;
                float signX = vx < 0f ? -1f : 1f;
                vx = signX * (float)Math.Sqrt(vx2);
            }
        }

        public static float ClampSpeed(ref float vx, ref float vy, float minSpeed, float maxSpeed)
        {
            float speed = (float)Math.Sqrt(vx * vx + vy * vy);
            if (speed < 0.0001f)
            {
                vx = 0f; vy = -minSpeed; return minSpeed;
            }
            float target = Math.Max(minSpeed, Math.Min(maxSpeed, speed));
            if (Math.Abs(target - speed) > 0.001f)
            {
                float scale = target / speed;
                vx *= scale; vy *= scale;
                speed = target;
            }
            return speed;
        }
    }
}
