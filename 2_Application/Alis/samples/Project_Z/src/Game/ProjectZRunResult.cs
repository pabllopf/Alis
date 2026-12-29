// --------------------------------------------------------------------------
//  File:ProjectZRunResult.cs
//  Alis: PROJECT Z - end-of-run summary and survival rating
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    public sealed class ProjectZRunResult
    {
        public string CharacterName = string.Empty;
        public ProfessionType Profession;
        public List<TraitType> Traits = new List<TraitType>();
        public string WorldName = string.Empty;
        public ulong Seed;
        public GameMode Mode;
        public bool Permadeath;
        public bool Dead;
        public DeathCause DeathCause;
        public double SurvivalHours;
        public int DaysSurvived;
        public int CharacterGeneration;
        public int ZombiesKilled;
        public int ItemsLooted;
        public int ItemsCrafted;
        public int StructuresBuilt;
        public float DistanceWalkedTiles;
        public int BuildingsDiscovered;
        public int SurvivorsMet;
        public int SurvivorsRecruited;
        public int SkillsTotal;
        public int SurvivalScore;
        public DateTime FinishedUtc;
    }
}
