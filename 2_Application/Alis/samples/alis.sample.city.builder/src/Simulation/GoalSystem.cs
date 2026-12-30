// --------------------------------------------------------------------------
//  File: GoalSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - progressive city objectives and rewards
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.CityBuilder
{
    /// <summary>One tracked objective.</summary>
    public sealed class CityGoal
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the kind
        /// </summary>
        public GoalKind Kind { get; set; }
        /// <summary>
        /// Gets or sets the value of the description
        /// </summary>
        public string Description { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the target value
        /// </summary>
        public float TargetValue { get; set; }
        /// <summary>
        /// Gets or sets the value of the reward money
        /// </summary>
        public int RewardMoney { get; set; }
        /// <summary>
        /// Gets or sets the value of the completed
        /// </summary>
        public bool Completed { get; set; }
        /// <summary>
        /// Gets or sets the value of the progress
        /// </summary>
        public float Progress { get; set; }
    }

    /// <summary>Evaluates progressive goals, awards money and raises notifications.</summary>
    public sealed class GoalSystem
    {
        /// <summary>
        /// The city goal
        /// </summary>
        private readonly List<CityGoal> _goals = new List<CityGoal>();

        /// <summary>
        /// Initializes a new instance of the <see cref="GoalSystem"/> class
        /// </summary>
        public GoalSystem()
        {
            Reset();
        }

        /// <summary>
        /// Gets the value of the goals
        /// </summary>
        public IReadOnlyList<CityGoal> Goals => _goals;
        /// <summary>
        /// Gets the value of the completed count
        /// </summary>
        public int CompletedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _goals.Count; i++)
                {
                    if (_goals[i].Completed) count++;
                }

                return count;
            }
        }

        /// <summary>
        /// Gets the value of the current goal
        /// </summary>
        public CityGoal CurrentGoal
        {
            get
            {
                for (int i = 0; i < _goals.Count; i++)
                {
                    if (!_goals[i].Completed)
                    {
                        return _goals[i];
                    }
                }

                return null;
            }
        }

        /// <summary>
        /// Gets the value of the total goals
        /// </summary>
        public int TotalGoals => _goals.Count;
        /// <summary>
        /// Gets the value of the all completed
        /// </summary>
        public bool AllCompleted => CompletedCount >= _goals.Count;

        /// <summary>Rebuilds the default goal list.</summary>
        public void Reset()
        {
            _goals.Clear();
            _goals.Add(new CityGoal { Id = "population_100", Kind = GoalKind.Population100, Description = "Reach 100 citizens", TargetValue = 100f, RewardMoney = 5000 });
            _goals.Add(new CityGoal { Id = "positive_income", Kind = GoalKind.PositiveIncome, Description = "Achieve positive hourly income", TargetValue = 1f, RewardMoney = 6000 });
            _goals.Add(new CityGoal { Id = "build_hospital", Kind = GoalKind.BuildHospital, Description = "Build an operational hospital", TargetValue = 1f, RewardMoney = 8000 });
            _goals.Add(new CityGoal { Id = "happiness_80", Kind = GoalKind.Happiness80, Description = "Reach 80% city happiness", TargetValue = 80f, RewardMoney = 10000 });
            _goals.Add(new CityGoal { Id = "full_power", Kind = GoalKind.FullPower, Description = "Power every building requiring electricity", TargetValue = 1f, RewardMoney = 8000 });
            _goals.Add(new CityGoal { Id = "build_university", Kind = GoalKind.BuildUniversity, Description = "Build a university", TargetValue = 1f, RewardMoney = 15000 });
            _goals.Add(new CityGoal { Id = "population_1000", Kind = GoalKind.Population1000, Description = "Reach 1,000 citizens", TargetValue = 1000f, RewardMoney = 25000 });
            _goals.Add(new CityGoal { Id = "clean_city", Kind = GoalKind.CleanPollution, Description = "Eliminate critical pollution", TargetValue = 1f, RewardMoney = 12000 });
        }

        /// <summary>Restores completed flags without re-awarding rewards.</summary>
        public void RestoreCompleted(int index, bool completed)
        {
            if (index >= 0 && index < _goals.Count)
            {
                _goals[index].Completed = completed;
                _goals[index].Progress = completed ? _goals[index].TargetValue : 0f;
            }
        }

        /// <summary>Evaluates all goals and awards newly completed rewards.</summary>
        public int Evaluate(CityGame game)
        {
            if (game == null)
            {
                return 0;
            }

            int completedNow = 0;
            for (int i = 0; i < _goals.Count; i++)
            {
                CityGoal goal = _goals[i];
                bool wasCompleted = goal.Completed;
                UpdateProgress(goal, game);
                if (goal.Completed && !wasCompleted)
                {
                    completedNow++;
                    if (game.Economy != null)
                    {
                        game.Economy.AddMoney(goal.RewardMoney);
                    }

                    game.ShowNotification("GOAL COMPLETE: " + goal.Description + "  +$" + goal.RewardMoney,
                        NotificationType.Positive, 4f);
                    game.QueueSound("goal");
                    if (game.Effects != null && game.Camera != null)
                    {
                        game.Effects.Celebration(game.Camera.Position);
                    }
                }
            }

            return completedNow;
        }

        /// <summary>
        /// Updates the progress using the specified goal
        /// </summary>
        /// <param name="goal">The goal</param>
        /// <param name="game">The game</param>
        private static void UpdateProgress(CityGoal goal, CityGame game)
        {
            switch (goal.Kind)
            {
                case GoalKind.Population100:
                    goal.Progress = game.Population != null ? game.Population.Population : 0;
                    goal.Completed = goal.Progress >= 100f;
                    break;
                case GoalKind.Population1000:
                    goal.Progress = game.Population != null ? game.Population.Population : 0;
                    goal.Completed = goal.Progress >= 1000f;
                    break;
                case GoalKind.PositiveIncome:
                    goal.Progress = game.Economy != null && game.Economy.BudgetPeriods > 0 &&
                                    game.Economy.LastBalance > 0f ? 1f : 0f;
                    goal.Completed = goal.Progress >= 1f;
                    break;
                case GoalKind.BuildHospital:
                    goal.Progress = game.Buildings != null &&
                                    (game.Buildings.FindFirstOperational("HOSPITAL") != null ||
                                     HasBuilding(game, "HOSPITAL")) ? 1f : 0f;
                    goal.Completed = goal.Progress >= 1f;
                    break;
                case GoalKind.BuildUniversity:
                    goal.Progress = game.Buildings != null &&
                                    (game.Buildings.FindFirstOperational("UNIVERSITY") != null ||
                                     HasBuilding(game, "UNIVERSITY")) ? 1f : 0f;
                    goal.Completed = goal.Progress >= 1f;
                    break;
                case GoalKind.Happiness80:
                    goal.Progress = game.Happiness != null ? game.Happiness.AverageHappiness : 0f;
                    goal.Completed = goal.Progress >= 80f && game.Population != null && game.Population.Population > 0;
                    break;
                case GoalKind.FullPower:
                    bool any = false;
                    bool allPowered = true;
                    if (game.Buildings != null)
                    {
                        for (int i = 0; i < game.Buildings.Count; i++)
                        {
                            Building b = game.Buildings.Buildings[i];
                            if (!b.IsOperational || !b.Definition.RequiresPower)
                            {
                                continue;
                            }

                            any = true;
                            if (b.PowerState != PowerState.Powered)
                            {
                                allPowered = false;
                                break;
                            }
                        }
                    }

                    goal.Progress = any && allPowered ? 1f : 0f;
                    goal.Completed = any && allPowered;
                    break;
                case GoalKind.CleanPollution:
                    bool hasCity = game.Population != null && game.Population.Population >= 50;
                    bool noCritical = game.Pollution != null && game.Pollution.CriticalCellCount == 0;
                    goal.Progress = !hasCity ? 0f : !noCritical ? 0f : 1f;
                    goal.Completed = hasCity && noCritical;
                    break;
            }
        }

        /// <summary>
        /// Hases the building using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        private static bool HasBuilding(CityGame game, string id)
        {
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (string.Equals(b.DefinitionId, id, StringComparison.OrdinalIgnoreCase) &&
                    b.State != BuildingState.Destroyed)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
