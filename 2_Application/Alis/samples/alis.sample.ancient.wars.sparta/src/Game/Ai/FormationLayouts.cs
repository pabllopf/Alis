//  --------------------------------------------------------------------------
//  File:FormationLayouts.cs
//  Alis Sample RTS - computes destination slots for line, column and free moves
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Ai
{
    /// <summary>Computes the destination slot for each unit of a group move.</summary>
    public static class FormationLayouts
    {
        /// <summary>Distance between adjacent soldiers in a formation.</summary>
        public const float Spacing = 0.85f;

        /// <summary>
        ///     Returns one destination per unit, in the same order as the input list.
        ///     Line and column formations are oriented along the movement direction; free
        ///     formation sends every unit to the same point and lets separation spread them.
        /// </summary>
        /// <param name="units">Units being moved.</param>
        /// <param name="destination">Target point of the group.</param>
        /// <param name="formation">Formation style.</param>
        /// <returns>Destination slot for each unit.</returns>
        public static List<Vector2> ComputeSlots(IReadOnlyList<Unit> units, Vector2 destination, Formation formation)
        {
            int count = units?.Count ?? 0;
            List<Vector2> slots = new List<Vector2>(count);
            if (count == 0)
            {
                return slots;
            }

            if (count == 1 || formation == Formation.Free)
            {
                for (int i = 0; i < count; i++)
                {
                    slots.Add(destination);
                }

                return slots;
            }

            Vector2 centroid = Vector2.Zero;
            for (int i = 0; i < count; i++)
            {
                centroid += units[i].Pos;
            }

            centroid /= count;
            Vector2 direction = destination - centroid;
            if (direction.LengthSquared() < 0.0001f)
            {
                direction = new Vector2(1f, 0f);
            }
            else
            {
                direction = Vector2.Normalize(direction);
            }

            Vector2 perpendicular = new Vector2(-direction.Y, direction.X);

            if (formation == Formation.Column)
            {
                // Front unit at the destination, the rest trailing behind along -direction.
                for (int i = 0; i < count; i++)
                {
                    slots.Add(destination - direction * (i * Spacing));
                }

                return slots;
            }

            // Line formation: a wide front row perpendicular to the advance direction,
            // wrapping into extra rows when the group is larger than the row capacity.
            int rowCapacity = Math.Min(count, 8);
            for (int i = 0; i < count; i++)
            {
                int row = i / rowCapacity;
                int column = i % rowCapacity;
                int unitsInRow = Math.Min(rowCapacity, count - row * rowCapacity);
                float lateral = (column - (unitsInRow - 1) * 0.5f) * Spacing;
                Vector2 slot = destination + perpendicular * lateral - direction * (row * Spacing);
                slots.Add(slot);
            }

            return slots;
        }
    }
}
