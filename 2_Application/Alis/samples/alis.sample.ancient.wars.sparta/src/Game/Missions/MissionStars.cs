//  --------------------------------------------------------------------------
//  File:MissionStars.cs
//  Alis Sample RTS - campaign star rating based on completed mission tasks
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>
    ///     Converts mission objectives into the 0-3 star rating. Victory always awards at least one
    ///     star, completing every task awards the maximum and partial completion awards fewer.
    /// </summary>
    public static class MissionStars
    {
        /// <summary>Maximum star rating of a campaign mission.</summary>
        public const int Max = 3;

        /// <summary>Returns true when a task counts as accomplished for the final rating.</summary>
        /// <param name="victory">True when the mission ended in victory.</param>
        /// <param name="objective">Objective runtime to inspect.</param>
        /// <returns>True for completed objectives and surviving protection tasks after victory.</returns>
        public static bool IsTaskCompleted(bool victory, ObjectiveRuntime objective)
        {
            if (objective == null || objective.Def == null)
            {
                return false;
            }

            if (objective.State == ObjectiveState.Completed)
            {
                return true;
            }

            // ProtectBuilding remains pending for the whole battle; keeping the building alive
            // until victory means the task was fulfilled.
            return victory && objective.State == ObjectiveState.Pending && objective.Def.Kind == "ProtectBuilding";
        }

        /// <summary>Counts how many tasks were completed by the end of the mission.</summary>
        /// <param name="victory">True when the mission ended in victory.</param>
        /// <param name="objectives">Runtime objectives in definition order.</param>
        /// <returns>Number of completed tasks.</returns>
        public static int CompletedTasks(bool victory, IReadOnlyList<ObjectiveRuntime> objectives)
        {
            if (objectives == null)
            {
                return 0;
            }

            int completed = 0;
            for (int i = 0; i < objectives.Count; i++)
            {
                if (IsTaskCompleted(victory, objectives[i]))
                {
                    completed++;
                }
            }

            return completed;
        }

        /// <summary>Calculates the star rating for a finished mission.</summary>
        /// <param name="victory">True when the mission ended in victory.</param>
        /// <param name="objectives">Runtime objectives in definition order.</param>
        /// <returns>0 on defeat, 1-2 on partial victory and 3 when every task is complete.</returns>
        public static int Evaluate(bool victory, IReadOnlyList<ObjectiveRuntime> objectives)
        {
            if (!victory)
            {
                return 0;
            }

            int total = objectives?.Count ?? 0;
            if (total <= 0)
            {
                return 1;
            }

            int completed = CompletedTasks(true, objectives);
            if (completed >= total)
            {
                return Max;
            }

            int proportional = completed * Max / total;
            return Math.Clamp(proportional, 1, Max - 1);
        }

        /// <summary>Formats a star rating with ASCII star markers for the bitmap UI font.</summary>
        /// <param name="stars">Star count in [0, 3].</param>
        /// <returns>Three characters using '*' for earned stars and '-' for missing ones.</returns>
        public static string Glyphs(int stars)
        {
            int clamped = Math.Clamp(stars, 0, Max);
            return new string('*', clamped) + new string('-', Max - clamped);
        }
    }
}
