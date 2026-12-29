// --------------------------------------------------------------------------
//  File:ChallengeCatalog.cs
//  Alis: SPHERICAL - challenge mode rules and curated challenge list
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    public enum ChallengeRestriction { None = 0, NoJump = 1, TimeLimit = 2, HeavyOnly = 3, NoLostObjects = 4, ForbidMaterial = 5, NoRestart = 6, EnergyOnly = 7 }

    public sealed class ChallengeDef
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public int LevelIndex = 1;
        public ChallengeRestriction Restriction = ChallengeRestriction.None;
        public float TimeLimit = 45f;
        public MaterialType ForbiddenMaterial = MaterialType.Ice;
        public SphereType? ForcedSphere;
        public int LevelRequired = 1;
    }

    public static class ChallengeCatalog
    {
        public static readonly ChallengeDef[] All =
        {
            new ChallengeDef { Id = "ch_no_jump", Name = "No Jump Valley", Description = "Complete First Roll without jumping once.", LevelIndex = 1, Restriction = ChallengeRestriction.NoJump, LevelRequired = 1 },
            new ChallengeDef { Id = "ch_speed_bridge", Name = "Bridge Blitz", Description = "Cross Bridge of Planks in under 22 seconds.", LevelIndex = 3, Restriction = ChallengeRestriction.TimeLimit, TimeLimit = 22f, LevelRequired = 1 },
            new ChallengeDef { Id = "ch_no_restart_pulley", Name = "One Shot Pulley", Description = "Finish Pulley Falls without restarting or respawning.", LevelIndex = 8, Restriction = ChallengeRestriction.NoRestart, LevelRequired = 1 },
            new ChallengeDef { Id = "ch_no_lost_cargo", Name = "No Lost Cargo", Description = "Complete Counterweight without letting any physical object leave the level.", LevelIndex = 12, Restriction = ChallengeRestriction.NoLostObjects, LevelRequired = 1 },
            new ChallengeDef { Id = "ch_heavy_duty", Name = "Heavy Duty", Description = "Complete Gearworks using only the Heavy Ball.", LevelIndex = 13, Restriction = ChallengeRestriction.HeavyOnly, ForcedSphere = SphereType.Heavy, LevelRequired = 1 },
            new ChallengeDef { Id = "ch_no_ice", Name = "Cold Feet", Description = "Reach the exit of Chill Reservoir without touching an ice surface.", LevelIndex = 27, Restriction = ChallengeRestriction.ForbidMaterial, ForbiddenMaterial = MaterialType.Ice, LevelRequired = 1 },
            new ChallengeDef { Id = "ch_energy_only", Name = "Energy Crisis", Description = "Complete Conductive Path using only the Energy Ball within 30 seconds.", LevelIndex = 35, Restriction = ChallengeRestriction.EnergyOnly, ForcedSphere = SphereType.Energy, TimeLimit = 30f, LevelRequired = 1 },
            new ChallengeDef { Id = "ch_zero_g_sprint", Name = "Zero-G Sprint", Description = "Drift through Zero-G Drift in under 32 seconds.", LevelIndex = 42, Restriction = ChallengeRestriction.TimeLimit, TimeLimit = 32f, LevelRequired = 1 },
            new ChallengeDef { Id = "ch_flip_master", Name = "Flip Master", Description = "Complete Flip Chamber without restarting or respawning.", LevelIndex = 46, Restriction = ChallengeRestriction.NoRestart, LevelRequired = 1 },
            new ChallengeDef { Id = "ch_heavy_singularity", Name = "Heavy Singularity", Description = "Finish The Singularity using only the Heavy Ball.", LevelIndex = 50, Restriction = ChallengeRestriction.HeavyOnly, ForcedSphere = SphereType.Heavy, LevelRequired = 1 }
        };

        public static ChallengeDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }
}
