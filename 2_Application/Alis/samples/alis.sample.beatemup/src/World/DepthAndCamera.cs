// --------------------------------------------------------------------------
//  File:DepthAndCamera.cs
//  Alis: NEON RAMPAGE - depth sorting entries and side-scrolling camera controller
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>Drawable entry used by the depth sorter.</summary>
    public sealed class DepthEntry
    {
        /// <summary>Gets or sets the referenced entity.</summary>
        public object Target { get; set; }

        /// <summary>Gets or sets the feet Y coordinate used as depth key.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets a tie-break layer.</summary>
        public int Layer { get; set; }

        /// <summary>Gets or sets a stable tie-break id.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    ///     Sorts gameplay entities by depth so actors lower on the screen are drawn in front.
    /// </summary>
    public static class DepthSorter
    {
        /// <summary>
        /// The compare
        /// </summary>
        private static readonly System.Comparison<DepthEntry> Comparison = Compare;

        /// <summary>Sorts entries in place by ascending Y, then layer, then id.</summary>
        /// <param name="entries">Entries to sort.</param>
        public static void Sort(List<DepthEntry> entries)
        {
            if (entries == null || entries.Count < 2)
            {
                return;
            }

            entries.Sort(Comparison);
        }

        /// <summary>
        /// Compares the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The int</returns>
        private static int Compare(DepthEntry a, DepthEntry b)
        {
            if (a == null && b == null)
            {
                return 0;
            }

            if (a == null)
            {
                return -1;
            }

            if (b == null)
            {
                return 1;
            }

            int byY = a.Y.CompareTo(b.Y);
            if (byY != 0)
            {
                return byY;
            }

            int byLayer = a.Layer.CompareTo(b.Layer);
            return byLayer != 0 ? byLayer : a.Id.CompareTo(b.Id);
        }
    }

    /// <summary>
    ///     Side-scrolling camera with a horizontal deadzone, limited vertical follow, smooth
    ///     interpolation, stage/arena clamping and decaying screen shake.
    /// </summary>
    public sealed class CameraController
    {
        /// <summary>
        /// The rng state
        /// </summary>
        private uint _rngState = 0x51A7C0DEu;

        /// <summary>Gets camera left X in world space.</summary>
        public float X { get; private set; }

        /// <summary>Gets limited vertical offset applied to world rendering.</summary>
        public float Y { get; private set; }

        /// <summary>Gets current shake X offset.</summary>
        public float ShakeX { get; private set; }

        /// <summary>Gets current shake Y offset.</summary>
        public float ShakeY { get; private set; }

        /// <summary>Gets active shake intensity.</summary>
        public float ShakeIntensity { get; private set; }

        /// <summary>Gets remaining shake duration.</summary>
        public float ShakeTimer { get; private set; }

        /// <summary>Gets minimum allowed camera X.</summary>
        public float MinX { get; set; }

        /// <summary>Gets or sets maximum allowed camera X.</summary>
        public float MaxX { get; set; } = 3000f;

        /// <summary>Gets or sets the horizontal deadzone half-width.</summary>
        public float DeadzoneWidth { get; set; } = 170f;

        /// <summary>Gets or sets the smooth follow rate.</summary>
        public float Smoothing { get; set; } = 5.5f;

        /// <summary>Gets or sets limited vertical follow strength.</summary>
        public float VerticalFollow { get; set; } = 0.08f;

        /// <summary>Resets the camera to a world position.</summary>
        /// <param name="x">Camera X.</param>
        /// <param name="maxX">Maximum X.</param>
        public void Reset(float x, float maxX)
        {
            MinX = 0f;
            MaxX = maxX < 0f ? 0f : maxX;
            X = BeatGeometry.Clamp(x, MinX, MaxX);
            Y = 0f;
            ShakeIntensity = 0f;
            ShakeTimer = 0f;
            ShakeX = 0f;
            ShakeY = 0f;
        }

        /// <summary>Adds a screen shake impulse, keeping the strongest active one.</summary>
        /// <param name="intensity">Pixel amplitude.</param>
        /// <param name="duration">Duration in seconds.</param>
        public void Shake(float intensity, float duration)
        {
            if (intensity <= 0f || duration <= 0f)
            {
                return;
            }

            if (intensity >= ShakeIntensity || ShakeTimer <= 0f)
            {
                ShakeIntensity = intensity;
                ShakeTimer = duration;
            }
        }

        /// <summary>Updates smooth follow, deadzone, clamping and shake.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="targetX">Player X.</param>
        /// <param name="targetY">Player depth Y.</param>
        public void Update(float deltaTime, float targetX, float targetY)
        {
            float center = X + BeatConfig.DesignWidth * 0.5f;
            float desiredX = X;
            if (targetX > center + DeadzoneWidth)
            {
                desiredX = targetX - BeatConfig.DesignWidth * 0.5f - DeadzoneWidth;
            }
            else if (targetX < center - DeadzoneWidth)
            {
                desiredX = targetX - BeatConfig.DesignWidth * 0.5f + DeadzoneWidth;
            }

            desiredX = BeatGeometry.Clamp(desiredX, MinX, MaxX);
            float t = 1f - (float) System.Math.Exp(-Smoothing * System.Math.Max(0f, deltaTime));
            X = BeatGeometry.Lerp(X, desiredX, t);
            if (System.Math.Abs(X - desiredX) < 0.05f)
            {
                X = desiredX;
            }

            X = BeatGeometry.Clamp(X, MinX, MaxX);
            float desiredY = BeatGeometry.Clamp((targetY - BeatConfig.LaneCenter) * VerticalFollow, -12f, 12f);
            Y = BeatGeometry.Lerp(Y, desiredY, t);

            if (ShakeTimer > 0f)
            {
                ShakeTimer -= deltaTime;
                float factor = ShakeIntensity * (float) System.Math.Max(0.0, ShakeTimer / 0.25);
                ShakeX = (NextRandomFloat() * 2f - 1f) * factor;
                ShakeY = (NextRandomFloat() * 2f - 1f) * factor * 0.6f;
                if (ShakeTimer <= 0f)
                {
                    ShakeTimer = 0f;
                    ShakeIntensity = 0f;
                    ShakeX = 0f;
                    ShakeY = 0f;
                }
            }
            else
            {
                ShakeX = 0f;
                ShakeY = 0f;
            }
        }

        /// <summary>
        /// Nexts the random float
        /// </summary>
        /// <returns>The float</returns>
        private float NextRandomFloat()
        {
            _rngState = _rngState * 1664525u + 1013904223u;
            return (float) (_rngState & 0x00FFFFFFu) / 16777215f;
        }
    }
}
