//  --------------------------------------------------------------------------
//  File:VisibilityGrid.cs
//  Alis Sample RTS - per-player fog of war (unknown, explored, visible)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>
    ///     Per-player fog of war grid. The simulation uses it to gate target acquisition while the
    ///     presentation uses it to darken unexplored terrain and hide unseen enemies.
    /// </summary>
    public sealed class VisibilityGrid
    {
        /// <summary>Map width in cells.</summary>
        public int Width { get; }

        /// <summary>Map height in cells.</summary>
        public int Height { get; }

        /// <summary>
        /// The states
        /// </summary>
        private readonly byte[] _states;

        /// <summary>Creates an all-unknown grid for a map of the given size.</summary>
        /// <param name="width">Map width in cells.</param>
        /// <param name="height">Map height in cells.</param>
        public VisibilityGrid(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException("Visibility grid dimensions must be positive.");
            }

            Width = width;
            Height = height;
            _states = new byte[width * height];
        }

        /// <summary>Demotes every currently visible cell to explored; unknown cells stay unknown.</summary>
        public void ClearVisible()
        {
            for (int i = 0; i < _states.Length; i++)
            {
                if (_states[i] == (byte) VisibilityState.Visible)
                {
                    _states[i] = (byte) VisibilityState.Explored;
                }
            }
        }

        /// <summary>Marks every cell whose centre lies within the radius as visible.</summary>
        /// <param name="center">Centre in simulation tiles.</param>
        /// <param name="radius">Vision radius in tiles.</param>
        public void Reveal(Vector2 center, float radius)
        {
            if (radius <= 0f)
            {
                return;
            }

            float radiusSq = radius * radius;
            int minCol = Math.Max(0, (int) MathF.Floor(center.X - radius));
            int maxCol = Math.Min(Width - 1, (int) MathF.Ceiling(center.X + radius));
            int minRow = Math.Max(0, (int) MathF.Floor(center.Y - radius));
            int maxRow = Math.Min(Height - 1, (int) MathF.Ceiling(center.Y + radius));
            for (int row = minRow; row <= maxRow; row++)
            {
                float dy = row + 0.5f - center.Y;
                for (int col = minCol; col <= maxCol; col++)
                {
                    float dx = col + 0.5f - center.X;
                    if (dx * dx + dy * dy <= radiusSq)
                    {
                        _states[row * Width + col] = (byte) VisibilityState.Visible;
                    }
                }
            }
        }

        /// <summary>Captures the raw per-cell visibility bytes for saving.</summary>
        /// <returns>Copy of the state array.</returns>
        public byte[] CaptureStates()
        {
            byte[] copy = new byte[_states.Length];
            Array.Copy(_states, copy, _states.Length);
            return copy;
        }

        /// <summary>Restores raw per-cell visibility bytes from a save.</summary>
        /// <param name="states">State array of length width * height.</param>
        public void RestoreStates(byte[] states)
        {
            if (states == null || states.Length != _states.Length)
            {
                return;
            }

            Array.Copy(states, _states, _states.Length);
        }

        /// <summary>Checks whether a cell is inside the given bounds.</summary>
        /// <param name="col">Cell column.</param>
        /// <param name="row">Cell row.</param>
        /// <returns>True when the cell belongs to the map.</returns>
        public bool InBounds(int col, int row) => col >= 0 && row >= 0 && col < Width && row < Height;

        /// <summary>Returns the visibility state of a cell (out-of-bounds cells are unknown).</summary>
        /// <param name="col">Cell column.</param>
        /// <param name="row">Cell row.</param>
        /// <returns>The visibility state.</returns>
        public VisibilityState StateAt(int col, int row)
        {
            if (!InBounds(col, row))
            {
                return VisibilityState.Unknown;
            }

            return (VisibilityState) _states[row * Width + col];
        }

        /// <summary>True when the cell is currently visible.</summary>
        /// <param name="col">Cell column.</param>
        /// <param name="row">Cell row.</param>
        /// <returns>True when visible.</returns>
        public bool IsVisible(int col, int row) => StateAt(col, row) == VisibilityState.Visible;

        /// <summary>True when the cell is currently visible or was explored before.</summary>
        /// <param name="col">Cell column.</param>
        /// <param name="row">Cell row.</param>
        /// <returns>True when visible or explored.</returns>
        public bool IsExplored(int col, int row) => StateAt(col, row) != VisibilityState.Unknown;

        /// <summary>Checks visibility for a world position by converting it to its cell.</summary>
        /// <param name="position">Position in simulation tiles.</param>
        /// <returns>True when the containing cell is visible.</returns>
        public bool IsPositionVisible(Vector2 position)
        {
            int col = (int) MathF.Floor(position.X);
            int row = (int) MathF.Floor(position.Y);
            return IsVisible(col, row);
        }

        /// <summary>Checks explored state for a world position by converting it to its cell.</summary>
        /// <param name="position">Position in simulation tiles.</param>
        /// <returns>True when the containing cell is visible or explored.</returns>
        public bool IsPositionExplored(Vector2 position)
        {
            int col = (int) MathF.Floor(position.X);
            int row = (int) MathF.Floor(position.Y);
            return IsExplored(col, row);
        }
    }
}
