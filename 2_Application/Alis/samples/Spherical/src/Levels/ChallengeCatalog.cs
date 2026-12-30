// --------------------------------------------------------------------------
//  File:ChallengeCatalog.cs
//  Alis: SPHERICAL - challenge mode rules and curated challenge list
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The challenge restriction enum
    /// </summary>
    public enum ChallengeRestriction { /// <summary>
/// The none challenge restriction
/// </summary>
None = 0, /// <summary>
/// The no jump challenge restriction
/// </summary>
NoJump = 1, /// <summary>
/// The time limit challenge restriction
/// </summary>
TimeLimit = 2, /// <summary>
/// The heavy only challenge restriction
/// </summary>
HeavyOnly = 3, /// <summary>
/// The no lost objects challenge restriction
/// </summary>
NoLostObjects = 4, /// <summary>
/// The forbid material challenge restriction
/// </summary>
ForbidMaterial = 5, /// <summary>
/// The no restart challenge restriction
/// </summary>
NoRestart = 6, /// <summary>
/// The energy only challenge restriction
/// </summary>
EnergyOnly = 7 }

    /// <summary>
    /// The challenge def class
    /// </summary>
    public sealed class ChallengeDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The level index
        /// </summary>
        public int LevelIndex = 1;
        /// <summary>
        /// The none
        /// </summary>
        public ChallengeRestriction Restriction = ChallengeRestriction.None;
        /// <summary>
        /// The time limit
        /// </summary>
        public float TimeLimit = 45f;
        /// <summary>
        /// The ice
        /// </summary>
        public MaterialType ForbiddenMaterial = MaterialType.Ice;
        /// <summary>
        /// The forced sphere
        /// </summary>
        public SphereType? ForcedSphere;
        /// <summary>
        /// The level required
        /// </summary>
        public int LevelRequired = 1;
    }

    /// <summary>
    /// The challenge catalog class
    /// </summary>
    public static class ChallengeCatalog
    {
        /// <summary>
        /// The level required
        /// </summary>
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

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The challenge def</returns>
        public static ChallengeDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }
}
