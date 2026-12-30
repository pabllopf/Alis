// --------------------------------------------------------------------------
//  File:ProjectZRunResult.cs
//  Alis: PROJECT Z - end-of-run summary and survival rating
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The project run result class
    /// </summary>
    public sealed class ProjectZRunResult
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string CharacterName = string.Empty;
        /// <summary>
        /// The profession
        /// </summary>
        public ProfessionType Profession;
        /// <summary>
        /// The trait type
        /// </summary>
        public List<TraitType> Traits = new List<TraitType>();
        /// <summary>
        /// The empty
        /// </summary>
        public string WorldName = string.Empty;
        /// <summary>
        /// The seed
        /// </summary>
        public ulong Seed;
        /// <summary>
        /// The mode
        /// </summary>
        public GameMode Mode;
        /// <summary>
        /// The permadeath
        /// </summary>
        public bool Permadeath;
        /// <summary>
        /// The dead
        /// </summary>
        public bool Dead;
        /// <summary>
        /// The death cause
        /// </summary>
        public DeathCause DeathCause;
        /// <summary>
        /// The survival hours
        /// </summary>
        public double SurvivalHours;
        /// <summary>
        /// The days survived
        /// </summary>
        public int DaysSurvived;
        /// <summary>
        /// The character generation
        /// </summary>
        public int CharacterGeneration;
        /// <summary>
        /// The zombies killed
        /// </summary>
        public int ZombiesKilled;
        /// <summary>
        /// The items looted
        /// </summary>
        public int ItemsLooted;
        /// <summary>
        /// The items crafted
        /// </summary>
        public int ItemsCrafted;
        /// <summary>
        /// The structures built
        /// </summary>
        public int StructuresBuilt;
        /// <summary>
        /// The distance walked tiles
        /// </summary>
        public float DistanceWalkedTiles;
        /// <summary>
        /// The buildings discovered
        /// </summary>
        public int BuildingsDiscovered;
        /// <summary>
        /// The survivors met
        /// </summary>
        public int SurvivorsMet;
        /// <summary>
        /// The survivors recruited
        /// </summary>
        public int SurvivorsRecruited;
        /// <summary>
        /// The skills total
        /// </summary>
        public int SkillsTotal;
        /// <summary>
        /// The survival score
        /// </summary>
        public int SurvivalScore;
        /// <summary>
        /// The finished utc
        /// </summary>
        public DateTime FinishedUtc;
    }
}
