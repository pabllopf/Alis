//  --------------------------------------------------------------------------
//  File:FormationLayouts.cs
//  Alis Sample RTS - computes destination slots for line, column and free moves
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Ai
{
    /// <summary>Logical battle ranks used to arrange mixed selections from front to rear.</summary>
    public enum FormationRole
    {
        /// <summary>Melee troops, beasts and mounted units hold the front rank.</summary>
        Front = 0,
        /// <summary>Archers and other ranged troops stand behind the melee line.</summary>
        Ranged = 1,
        /// <summary>Artillery and siege weapons form behind the ranged line.</summary>
        Siege = 2,
        /// <summary>Workers and helots remain at the rear of the formation.</summary>
        Worker = 3
    }

    /// <summary>Computes the destination slot for each unit of a group move.</summary>
    public static class FormationLayouts
    {
        /// <summary>Distance between adjacent soldiers in a formation.</summary>
        public const float Spacing = 0.85f;

        /// <summary>Maximum number of soldiers placed side by side in a line row.</summary>
        public const int MaxRowWidth = 8;

        /// <summary>Weapon range above which a non-siege soldier joins the ranged rank.</summary>
        public const float RangedRangeThreshold = 2f;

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
            return ComputeSlots(null, units, destination, formation, Vector2.Zero);
        }

        /// <summary>
        ///     Returns one destination per unit with an explicit forward direction and no world lookup.
        /// </summary>
        /// <param name="units">Units being moved.</param>
        /// <param name="destination">Target point of the group.</param>
        /// <param name="formation">Formation style.</param>
        /// <param name="facing">Forward direction for the formation; zero derives it from the movement.</param>
        /// <returns>Destination slot for each unit.</returns>
        public static List<Vector2> ComputeSlots(IReadOnlyList<Unit> units, Vector2 destination, Formation formation, Vector2 facing)
        {
            return ComputeSlots(null, units, destination, formation, facing);
        }

        /// <summary>
        ///     Returns one destination per unit, using the world database to classify custom loadouts.
        /// </summary>
        /// <param name="world">Simulation world used to read effective weapon ranges, or null.</param>
        /// <param name="units">Units being moved.</param>
        /// <param name="destination">Target point of the group.</param>
        /// <param name="formation">Formation style.</param>
        /// <returns>Destination slot for each unit.</returns>
        public static List<Vector2> ComputeSlots(SimWorld world, IReadOnlyList<Unit> units, Vector2 destination, Formation formation)
        {
            return ComputeSlots(world, units, destination, formation, Vector2.Zero);
        }

        /// <summary>
        ///     Returns one destination per unit, in the same order as the input list, with an optional
        ///     explicit forward direction. Mixed selections are arranged from front to rear by role:
        ///     melee and animals, ranged troops, siege weapons and finally workers.
        /// </summary>
        /// <param name="world">Simulation world used to read effective weapon ranges, or null.</param>
        /// <param name="units">Units being moved.</param>
        /// <param name="destination">Target point of the group.</param>
        /// <param name="formation">Formation style.</param>
        /// <param name="facing">Forward direction for the formation; zero derives it from the movement.</param>
        /// <returns>Destination slot for each unit.</returns>
        public static List<Vector2> ComputeSlots(SimWorld world, IReadOnlyList<Unit> units, Vector2 destination, Formation formation, Vector2 facing)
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

            Vector2 direction = ResolveDirection(world, units, destination, facing);
            Vector2 perpendicular = new Vector2(-direction.Y, direction.X);
            for (int i = 0; i < count; i++)
            {
                slots.Add(destination);
            }

            List<int> order = new List<int>(count);
            for (int i = 0; i < count; i++)
            {
                order.Add(i);
            }

            // Stable insertion sort keeps selection order inside each role and is deterministic.
            for (int i = 1; i < order.Count; i++)
            {
                int current = order[i];
                int rank = (int) RoleRank(units[current], world);
                int j = i - 1;
                while (j >= 0 && (int) RoleRank(units[order[j]], world) > rank)
                {
                    order[j + 1] = order[j];
                    j--;
                }

                order[j + 1] = current;
            }

            if (formation == Formation.Column)
            {
                // Front unit at the destination, the rest trailing behind along -direction.
                for (int position = 0; position < count; position++)
                {
                    slots[order[position]] = destination - direction * (position * Spacing);
                }

                return slots;
            }

            // Line formation: each role forms its own row band perpendicular to the advance
            // direction, wrapping into extra rows when the band exceeds the row capacity.
            int rowCursor = 0;
            int start = 0;
            while (start < count)
            {
                FormationRole role = RoleRank(units[order[start]], world);
                int end = start + 1;
                while (end < count && RoleRank(units[order[end]], world) == role)
                {
                    end++;
                }

                int groupCount = end - start;
                int rowCapacity = Math.Min(groupCount, MaxRowWidth);
                int rows = (groupCount + rowCapacity - 1) / rowCapacity;
                for (int local = 0; local < groupCount; local++)
                {
                    int localRow = local / rowCapacity;
                    int column = local % rowCapacity;
                    int unitsInRow = Math.Min(rowCapacity, groupCount - localRow * rowCapacity);
                    float lateral = (column - (unitsInRow - 1) * 0.5f) * Spacing;
                    slots[order[start + local]] =
                        destination + perpendicular * lateral - direction * ((rowCursor + localRow) * Spacing);
                }

                rowCursor += rows;
                start = end;
            }

            return slots;
        }

        /// <summary>
        ///     Resolves the forward direction of a formation from an explicit drag vector or the
        ///     group's movement towards the destination.
        /// </summary>
        /// <param name="world">Simulation world used only by callers that classify loadouts, or null.</param>
        /// <param name="units">Units being moved.</param>
        /// <param name="destination">Target point of the group.</param>
        /// <param name="facing">Explicit forward vector, or zero to derive the movement direction.</param>
        /// <returns>A normalized forward direction.</returns>
        public static Vector2 ResolveDirection(SimWorld world, IReadOnlyList<Unit> units, Vector2 destination, Vector2 facing)
        {
            if (facing.LengthSquared() > 0.0001f)
            {
                return Vector2.Normalize(facing);
            }

            int count = units?.Count ?? 0;
            Vector2 centroid = Vector2.Zero;
            for (int i = 0; i < count; i++)
            {
                centroid += units[i].Pos;
            }

            if (count > 0)
            {
                centroid /= count;
            }

            Vector2 direction = destination - centroid;
            if (direction.LengthSquared() < 0.0001f)
            {
                return new Vector2(1f, 0f);
            }

            return Vector2.Normalize(direction);
        }

        /// <summary>Classifies a unit into the battle rank used by line and column formations.</summary>
        /// <param name="unit">Unit to classify.</param>
        /// <param name="world">Simulation world used to read effective weapon ranges, or null.</param>
        /// <returns>The logical rank of the unit.</returns>
        public static FormationRole RoleRank(Unit unit, SimWorld world)
        {
            if (unit == null || unit.Def == null)
            {
                return FormationRole.Front;
            }

            if (unit.Def.IsWorker)
            {
                return FormationRole.Worker;
            }

            if (unit.Def.IsAnimal)
            {
                return FormationRole.Front;
            }

            if (unit.Def.Class == "siege")
            {
                return FormationRole.Siege;
            }

            float range = world != null ? world.GetMaxWeaponRange(unit) : DefaultWeaponRange(unit.Def);
            return range > RangedRangeThreshold ? FormationRole.Ranged : FormationRole.Front;
        }

        /// <summary>Fallback range classification when no simulation world is supplied.</summary>
        /// <param name="def">Unit definition.</param>
        /// <returns>Approximate maximum range of the default weapon.</returns>
        private static float DefaultWeaponRange(UnitDef def)
        {
            string weapon = def.DefaultPrimaryWeapon ?? string.Empty;
            if (weapon == "short_bow" || weapon == "long_bow")
            {
                return 5.5f;
            }

            if (weapon == "bolt_thrower" || weapon == "catapult_stone")
            {
                return 7f;
            }

            return 1f;
        }
    }
}
