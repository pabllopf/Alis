// --------------------------------------------------------------------------
//  File:GhostChallengeCatalog.cs
//  Alis: PAC-MAN THE MAZE MASTER - Ghost Challenge objectives and rules
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.PacMan
{
    public sealed class GhostChallengeDefinition
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public int GhostsEatenTarget;
        public int MaxChainTarget;
        public double SurviveSeconds;
        public double TimeLimitSeconds;
        public int LevelsToClear;
        public bool FailOnDeath;
        public int Lives = 3;
        public int ActiveGhostMask = 15;

        public bool IsSurvival => SurviveSeconds > 0.0;
        public string ObjectiveText()
        {
            if (GhostsEatenTarget > 0) return "Eat " + GhostsEatenTarget + " ghosts before losing all lives";
            if (MaxChainTarget > 0) return "Eat " + MaxChainTarget + " ghosts during one power pellet";
            if (SurviveSeconds > 0.0) return "Survive " + ((int)SurviveSeconds) + " seconds" + (FailOnDeath ? " without losing a life" : "");
            if (LevelsToClear > 0) return "Clear " + LevelsToClear + " maze" + (LevelsToClear == 1 ? "" : "s") + (TimeLimitSeconds > 0.0 ? " within " + ((int)TimeLimitSeconds) + " seconds" : "");
            return Description;
        }

        public GhostChallengeDefinition Clone() => new GhostChallengeDefinition
        {
            Id = Id, Name = Name, Description = Description, GhostsEatenTarget = GhostsEatenTarget,
            MaxChainTarget = MaxChainTarget, SurviveSeconds = SurviveSeconds, TimeLimitSeconds = TimeLimitSeconds,
            LevelsToClear = LevelsToClear, FailOnDeath = FailOnDeath, Lives = Lives, ActiveGhostMask = ActiveGhostMask
        };
    }

    public static class GhostChallengeCatalog
    {
        private static readonly List<GhostChallengeDefinition> Challenges = new List<GhostChallengeDefinition>
        {
            new GhostChallengeDefinition
            {
                Id = "first_feast", Name = "First Feast", GhostsEatenTarget = 4, Lives = 3, ActiveGhostMask = 15,
                Description = "Use power pellets to eat four ghosts before the ghosts end the run."
            },
            new GhostChallengeDefinition
            {
                Id = "double_trouble", Name = "Double Trouble", MaxChainTarget = 2, Lives = 3, ActiveGhostMask = 15,
                Description = "Eat two ghosts during a single power pellet activation. Lure them together before striking."
            },
            new GhostChallengeDefinition
            {
                Id = "blinky_gauntlet", Name = "Blinky's Gauntlet", SurviveSeconds = 45.0, FailOnDeath = true, Lives = 1, ActiveGhostMask = 1,
                Description = "Blinky alone hunts you for 45 seconds. One touch ends the challenge."
            },
            new GhostChallengeDefinition
            {
                Id = "maze_sweep", Name = "Maze Sweep", LevelsToClear = 1, TimeLimitSeconds = 90.0, Lives = 3, ActiveGhostMask = 15,
                Description = "Clear the classic maze within 90 seconds. Every pellet counts."
            },
            new GhostChallengeDefinition
            {
                Id = "power_play", Name = "Power Play", GhostsEatenTarget = 6, MaxChainTarget = 0, Lives = 2, TimeLimitSeconds = 120.0, ActiveGhostMask = 15,
                Description = "Eat six ghosts within 120 seconds while surviving the full ghost team."
            }
        };

        public static IReadOnlyList<GhostChallengeDefinition> All => Challenges;

        public static GhostChallengeDefinition Get(string id)
        {
            for (int i = 0; i < Challenges.Count; i++) if (Challenges[i].Id == id) return Challenges[i];
            return Challenges[0];
        }
    }
}
