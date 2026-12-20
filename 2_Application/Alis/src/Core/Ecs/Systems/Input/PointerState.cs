//  --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:PointerState.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

namespace Alis.Core.Ecs.Systems.Input
{
    /// <summary>
    ///     Identifies a mouse button tracked by <see cref="PointerState" />.
    /// </summary>
    public enum PointerButton
    {
        /// <summary>The primary (left) mouse button.</summary>
        Left,

        /// <summary>The secondary (right) mouse button.</summary>
        Right,

        /// <summary>The middle (wheel click) mouse button.</summary>
        Middle
    }

    /// <summary>
    ///     Holds the pointer (mouse) state for the current frame using window coordinates
    ///     with the origin at the top-left corner and the Y axis pointing down.
    ///     The graphic manager refreshes this state once per frame before the scene is rendered.
    /// </summary>
    public sealed class PointerState
    {
        /// <summary>
        ///     Gets the pointer X position in window units.
        /// </summary>
        public float X { get; private set; }

        /// <summary>
        ///     Gets the pointer Y position in window units, measured from the top edge.
        /// </summary>
        public float Y { get; private set; }

        /// <summary>
        ///     Gets the X movement since the previous frame.
        /// </summary>
        public float DeltaX { get; private set; }

        /// <summary>
        ///     Gets the Y movement since the previous frame.
        /// </summary>
        public float DeltaY { get; private set; }

        /// <summary>
        ///     Gets the X position normalized to the [0, 1] range for the current viewport.
        /// </summary>
        public float NormalizedX => ViewportWidth > 0 ? X / ViewportWidth : 0f;

        /// <summary>
        ///     Gets the Y position normalized to the [0, 1] range for the current viewport.
        /// </summary>
        public float NormalizedY => ViewportHeight > 0 ? Y / ViewportHeight : 0f;

        /// <summary>Gets whether the left button is currently held down.</summary>
        public bool Left { get; private set; }

        /// <summary>Gets whether the right button is currently held down.</summary>
        public bool Right { get; private set; }

        /// <summary>Gets whether the middle button is currently held down.</summary>
        public bool Middle { get; private set; }

        /// <summary>Gets whether the left button was pressed during this frame.</summary>
        public bool LeftPressed { get; private set; }

        /// <summary>Gets whether the left button was released during this frame.</summary>
        public bool LeftReleased { get; private set; }

        /// <summary>Gets whether the right button was pressed during this frame.</summary>
        public bool RightPressed { get; private set; }

        /// <summary>Gets whether the right button was released during this frame.</summary>
        public bool RightReleased { get; private set; }

        /// <summary>Gets whether the middle button was pressed during this frame.</summary>
        public bool MiddlePressed { get; private set; }

        /// <summary>Gets whether the middle button was released during this frame.</summary>
        public bool MiddleReleased { get; private set; }

        /// <summary>
        ///     Gets the wheel movement accumulated during this frame. Positive values mean the wheel was rolled up/away.
        /// </summary>
        public float Wheel { get; private set; }

        /// <summary>Gets the logical viewport width in window units.</summary>
        public int ViewportWidth { get; private set; }

        /// <summary>Gets the logical viewport height in window units.</summary>
        public int ViewportHeight { get; private set; }

        /// <summary>
        ///     Gets whether at least one update has been applied to this instance.
        /// </summary>
        public bool HasData { get; private set; }

        /// <summary>
        ///     Refreshes the pointer snapshot and computes edge flags and deltas against the previous snapshot.
        /// </summary>
        /// <param name="x">Pointer X position in window units (top-left origin).</param>
        /// <param name="y">Pointer Y position in window units (top-left origin).</param>
        /// <param name="left">Whether the left button is held.</param>
        /// <param name="right">Whether the right button is held.</param>
        /// <param name="middle">Whether the middle button is held.</param>
        /// <param name="wheel">Wheel movement accumulated since the previous frame.</param>
        /// <param name="viewportWidth">Logical viewport width.</param>
        /// <param name="viewportHeight">Logical viewport height.</param>
        public void Update(float x, float y, bool left, bool right, bool middle, float wheel, int viewportWidth, int viewportHeight)
        {
            bool hadData = HasData;
            float previousX = X;
            float previousY = Y;

            X = x;
            Y = y;
            DeltaX = hadData ? x - previousX : 0f;
            DeltaY = hadData ? y - previousY : 0f;

            LeftPressed = left && !Left;
            LeftReleased = !left && Left;
            RightPressed = right && !Right;
            RightReleased = !right && Right;
            MiddlePressed = middle && !Middle;
            MiddleReleased = !middle && Middle;

            Left = left;
            Right = right;
            Middle = middle;
            Wheel = wheel;
            ViewportWidth = viewportWidth;
            ViewportHeight = viewportHeight;
            HasData = true;
        }

        /// <summary>
        ///     Determines whether the specified button is currently held.
        /// </summary>
        /// <param name="button">The button to query.</param>
        /// <returns>True when the button is held.</returns>
        public bool IsDown(PointerButton button) => button switch
        {
            PointerButton.Left => Left,
            PointerButton.Right => Right,
            PointerButton.Middle => Middle,
            _ => false
        };

        /// <summary>
        ///     Determines whether the specified button went down during the current frame.
        /// </summary>
        /// <param name="button">The button to query.</param>
        /// <returns>True when the button was pressed this frame.</returns>
        public bool WasPressed(PointerButton button) => button switch
        {
            PointerButton.Left => LeftPressed,
            PointerButton.Right => RightPressed,
            PointerButton.Middle => MiddlePressed,
            _ => false
        };

        /// <summary>
        ///     Determines whether the specified button went up during the current frame.
        /// </summary>
        /// <param name="button">The button to query.</param>
        /// <returns>True when the button was released this frame.</returns>
        public bool WasReleased(PointerButton button) => button switch
        {
            PointerButton.Left => LeftReleased,
            PointerButton.Right => RightReleased,
            PointerButton.Middle => MiddleReleased,
            _ => false
        };

        /// <summary>
        ///     Clears the snapshot, including edge flags and accumulated movement.
        /// </summary>
        public void Reset()
        {
            X = 0f;
            Y = 0f;
            DeltaX = 0f;
            DeltaY = 0f;
            Left = false;
            Right = false;
            Middle = false;
            LeftPressed = false;
            LeftReleased = false;
            RightPressed = false;
            RightReleased = false;
            MiddlePressed = false;
            MiddleReleased = false;
            Wheel = 0f;
            ViewportWidth = 0;
            ViewportHeight = 0;
            HasData = false;
        }
    }
}
