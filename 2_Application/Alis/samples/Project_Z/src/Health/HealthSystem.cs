// --------------------------------------------------------------------------
//  File:HealthSystem.cs
//  Alis: PROJECT Z - body-part health, injuries, treatments, wound infection and zombie infection progression
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The health system class
    /// </summary>
    public static class HealthSystem
    {
        /// <summary>
        /// Overalls the health percent using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float OverallHealthPercent(CharacterState c)
        {
            if (c == null) return 0f;
            c.EnsureBody();
            float hp = 0f, max = 0f;
            for (int i = 0; i < c.Body.Count; i++) { hp += Math.Max(0f, c.Body[i].Hp); max += c.Body[i].MaxHp; }
            return max > 0f ? hp / max * 100f : 0f;
        }

        /// <summary>
        /// Overalls the health points using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The hp</returns>
        public static float OverallHealthPoints(CharacterState c)
        {
            float hp = 0f;
            for (int i = 0; i < c.Body.Count; i++) hp += Math.Max(0f, c.Body[i].Hp);
            return hp;
        }

        /// <summary>
        /// Adds the injury using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="part">The part</param>
        /// <param name="type">The type</param>
        /// <param name="severity">The severity</param>
        /// <param name="fromZombie">The from zombie</param>
        /// <returns>The inj</returns>
        public static Injury AddInjury(CharacterState c, BodyPart part, InjuryType type, float severity, bool fromZombie = false)
        {
            if (c == null) return null;
            c.EnsureBody();
            BodyPartState ps = c.GetBodyPart(part);
            severity = SurvivalSystem.Clamp(severity, 0.05f, 1f);
            Injury inj = new Injury
            {
                Id = c.NextInjuryId++, Type = type, Severity = severity, AgeHours = 0f, HealProgress = 0f
            };
            switch (type)
            {
                case InjuryType.Cut: inj.BleedingRate = 2.4f * severity; break;
                case InjuryType.Bite: inj.BleedingRate = 4.2f * severity; inj.InfectionRisk = 0.35f; break;
                case InjuryType.Scratch: inj.BleedingRate = 1.4f * severity; inj.InfectionRisk = 0.18f; break;
                case InjuryType.DeepWound: inj.BleedingRate = 5.0f * severity; inj.InfectionRisk = 0.28f; break;
                case InjuryType.Bleeding: inj.BleedingRate = 6.0f * severity; break;
                case InjuryType.Fracture: inj.InfectionRisk = 0.02f; break;
                case InjuryType.Infection: inj.WoundInfected = true; inj.InfectionRisk = 1f; break;
            }
            ps.Injuries.Add(inj);
            float hpLoss = ps.MaxHp * severity * (type == InjuryType.Bruise ? 0.05f : type == InjuryType.Bite ? 0.32f : type == InjuryType.DeepWound ? 0.28f : 0.16f);
            if (type == InjuryType.Fracture) hpLoss = ps.MaxHp * 0.22f * severity;
            ps.Hp = Math.Max(0f, ps.Hp - hpLoss);
            SurvivalSystem.RefreshPain(c);
            if (ps.Part == BodyPart.Torso || ps.Part == BodyPart.Head) { if (ps.Hp <= 0f) Kill(c, DeathCause.ZombieAttack); }
            return inj;
        }

        /// <summary>Rolls zombie-virus exposure for a dangerous wound. Bites are very dangerous; scratches and deep wounds carry lower risk.</summary>
        public static bool RollZombieInfection(WorldState world, CharacterState c, InjuryType type)
        {
            if (world == null || c == null || c.IsDead || c.IsInfected || !world.Rules.InfectionEnabled) return false;
            float chance = 0f;
            switch (type)
            {
                case InjuryType.Bite: chance = world.Rules.BiteInfectionChance; break;
                case InjuryType.Scratch: chance = world.Rules.ScratchInfectionChance; break;
                case InjuryType.DeepWound: chance = world.Rules.DeepWoundInfectionChance; break;
                case InjuryType.Cut: chance = 0.03f * world.Rules.BiteInfectionChance / 0.75f; break;
                default: chance = 0f; break;
            }
            if (chance <= 0f) return false;
            if (c.HasTrait(TraitType.Resilient)) chance *= 0.78f;
            if (world.Rng.Chance(chance))
            {
                Infect(world, c);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Infects the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        public static void Infect(WorldState world, CharacterState c)
        {
            if (c == null || c.IsDead || c.IsInfected) return;
            c.IsInfected = true;
            c.InfectionTimeHours = 0f;
            c.InfectionSymptomatic = false;
            c.InfectionStageWarned = false;
            float incubation = world != null ? world.Rules.IncubationHours + (world.Rng.NextFloat() * world.Rules.IncubationVarianceHours) : 24f;
            float terminal = world != null ? world.Rules.TerminalHours : 48f;
            c.InfectionIncubationRemaining = Math.Max(1f, incubation);
            c.InfectionTerminalRemaining = Math.Max(1f, terminal);
            c.InfectionTotalHours = c.InfectionIncubationRemaining + c.InfectionTerminalRemaining;
            c.InfectionFever = 0f;
            if (c.HasTrait(TraitType.Resilient)) { c.InfectionIncubationRemaining *= 1.15f; c.InfectionTerminalRemaining *= 1.1f; c.InfectionTotalHours = c.InfectionIncubationRemaining + c.InfectionTerminalRemaining; }
        }

        /// <summary>
        /// Develops the wound infection using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="part">The part</param>
        /// <param name="injury">The injury</param>
        public static void DevelopWoundInfection(CharacterState c, BodyPart part, Injury injury)
        {
            if (c == null || injury == null || injury.WoundInfected) return;
            injury.WoundInfected = true;
            BodyPartState ps = c.GetBodyPart(part);
            if (!ps.HasType(InjuryType.Infection))
            {
                ps.Injuries.Add(new Injury { Id = c.NextInjuryId++, Type = InjuryType.Infection, Severity = 0.35f, InfectionRisk = 1f, WoundInfected = true, AgeHours = 0f });
            }
            SurvivalSystem.AddStress(c, 5f);
            SurvivalSystem.RefreshPain(c);
        }

        /// <summary>
        /// Ticks the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="gameHours">The game hours</param>
        public static void Tick(WorldState world, CharacterState c, float gameHours)
        {
            if (world == null || c == null || c.IsDead || gameHours <= 0f) return;
            c.EnsureBody();
            float scale = Math.Max(0f, world.Rules.NeedRateScale);
            float hours = gameHours;
            bool resting = c.Survival.IsSleeping;
            for (int p = 0; p < c.Body.Count; p++)
            {
                BodyPartState part = c.Body[p];
                for (int i = part.Injuries.Count - 1; i >= 0; i--)
                {
                    Injury inj = part.Injuries[i];
                    inj.AgeHours += hours;
                    // Bleeding drains the limb and the whole body unless a bandage or suture has stopped it.
                    float bleed = inj.Bandaged || inj.Sutured ? 0f : inj.BleedingRate;
                    if (bleed > 0f)
                    {
                        part.Hp = Math.Max(0f, part.Hp - bleed * 0.55f * hours);
                        DamageSystemic(c, bleed * 0.34f * hours, DeathCause.Bleeding);
                    }
                    // Dirty open wounds can become infected; disinfection and antibiotics suppress this.
                    bool open = (inj.Type == InjuryType.Cut || inj.Type == InjuryType.Bite || inj.Type == InjuryType.Scratch || inj.Type == InjuryType.DeepWound || inj.Type == InjuryType.Burn);
                    if (open && !inj.Disinfected && !inj.WoundInfected && !inj.Bandaged)
                    {
                        float risk = 0.022f * hours * scale * (c.Survival.Hygiene > 60f ? 1.5f : 1f);
                        if (world.Rng.Chance(Math.Min(0.5f, risk))) DevelopWoundInfection(c, part.Part, inj);
                    }
                    if (inj.WoundInfected)
                    {
                        if (c.Survival.AntibioticHours > 0f)
                        {
                            inj.WoundInfected = false;
                            if (inj.Type == InjuryType.Infection) inj.HealProgress = Math.Max(inj.HealProgress, 0.35f);
                        }
                        else
                        {
                            part.Hp = Math.Max(0f, part.Hp - 0.45f * hours);
                            SurvivalSystem.AddStress(c, 0.3f * hours);
                        }
                    }
                    // Healing is slow and depends on treatment, rest, nutrition and First Aid skill.
                    float healRate = 0.012f;
                    float firstAid = c.Skills.Level(SkillType.FirstAid);
                    healRate += firstAid * 0.006f;
                    if (inj.Bandaged) healRate += 0.018f;
                    if (inj.Disinfected) healRate += 0.010f;
                    if (inj.Sutured) healRate += 0.025f;
                    if (inj.Splinted) healRate += 0.020f;
                    if (inj.Treated) healRate += 0.008f;
                    if (resting) healRate += 0.016f;
                    if (c.HasTrait(TraitType.Resilient)) healRate *= 1.2f;
                    if (inj.Type == InjuryType.Fracture && !inj.Splinted) healRate *= 0.25f;
                    if (inj.Type == InjuryType.DeepWound && !inj.Sutured) healRate *= 0.45f;
                    if (inj.Type == InjuryType.Bite) healRate *= 0.65f;
                    if (inj.Type == InjuryType.Infection) healRate *= inj.WoundInfected ? 0.15f : 0.55f;
                    if (inj.Type == InjuryType.Burn) healRate *= 0.75f;
                    if (c.Survival.Hunger > 80f || c.Survival.Thirst > 80f) healRate *= 0.55f;
                    if (c.Survival.Sleepiness > 85f) healRate *= 0.75f;
                    if (inj.AgeHours > 0.5f) inj.HealProgress += healRate * hours * scale;
                    if (inj.HealProgress >= 1f && !inj.WoundInfected)
                    {
                        part.Injuries.RemoveAt(i);
                        part.Hp = Math.Min(part.MaxHp, part.Hp + part.MaxHp * 0.10f);
                        continue;
                    }
                }
                // Natural tissue recovery when there is no active bleeding or severe infection.
                bool unstable = false;
                for (int i = 0; i < part.Injuries.Count; i++)
                {
                    Injury inj = part.Injuries[i];
                    if ((inj.BleedingRate > 0f && !inj.Bandaged && !inj.Sutured) || inj.WoundInfected || inj.Type == InjuryType.Fracture) { unstable = true; break; }
                }
                if (!unstable && part.Hp < part.MaxHp)
                {
                    float recovery = 0.45f * hours * (resting ? 1.6f : 1f) * (1f + firstAid(c) * 0.1f);
                    if (c.Survival.Hunger > 80f || c.Survival.Thirst > 80f) recovery *= 0.5f;
                    part.Hp = Math.Min(part.MaxHp, part.Hp + recovery);
                }
            }

            if (c.IsInfected)
            {
                c.InfectionTimeHours += hours;
                float incubationSpeed = c.HasTrait(TraitType.Resilient) ? 0.9f : 1f;
                if (!c.InfectionSymptomatic)
                {
                    c.InfectionIncubationRemaining -= hours * incubationSpeed;
                    if (c.InfectionIncubationRemaining <= 0f)
                    {
                        c.InfectionSymptomatic = true;
                        SurvivalSystem.AddStress(c, 18f);
                        SurvivalSystem.AddFear(c, 20f);
                    }
                }
                else
                {
                    c.InfectionTerminalRemaining -= hours;
                    c.InfectionFever = Math.Min(1f, c.InfectionFever + 0.12f * hours);
                    c.Survival.BodyTemperature = Math.Min(41.5f, c.Survival.BodyTemperature + 0.085f * hours);
                    c.Survival.Nausea = Math.Max(c.Survival.Nausea, 35f + c.InfectionFever * 35f);
                    c.Survival.Fatigue = Math.Min(100f, c.Survival.Fatigue + 0.9f * hours);
                    DamageSystemic(c, 1.1f * hours, DeathCause.Infection);
                    if (c.InfectionTerminalRemaining <= 0f) Kill(c, DeathCause.Infection);
                }
                if (c.InfectionTimeHours >= c.InfectionTotalHours && !c.IsDead) Kill(c, DeathCause.Infection);
            }
            SurvivalSystem.RefreshPain(c);
            CheckDeath(c, world);
        }

        /// <summary>
        /// Firsts the aid using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        private static float firstAid(CharacterState c) => c.Skills.Level(SkillType.FirstAid);

        /// <summary>
        /// Damages the systemic using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="points">The points</param>
        /// <param name="cause">The cause</param>
        public static void DamageSystemic(CharacterState c, float points, DeathCause cause)
        {
            if (c == null || c.IsDead || points <= 0f) return;
            c.EnsureBody();
            // Most systemic damage lands on torso and head; limbs absorb a smaller share.
            float torso = points * 0.55f, head = points * 0.20f, rest = points * 0.25f / 9f;
            for (int i = 0; i < c.Body.Count; i++)
            {
                BodyPartState part = c.Body[i];
                float dmg = part.Part == BodyPart.Torso ? torso : part.Part == BodyPart.Head ? head : rest;
                part.Hp = Math.Max(0f, part.Hp - dmg);
            }
            if ((c.GetBodyPart(BodyPart.Torso).Hp <= 0f || c.GetBodyPart(BodyPart.Head).Hp <= 0f || OverallHealthPercent(c) <= 1.5f) && !c.IsDead)
            {
                Kill(c, cause == DeathCause.None ? DeathCause.Other : cause);
            }
        }

        /// <summary>
        /// Checks the death using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="world">The world</param>
        public static void CheckDeath(CharacterState c, WorldState world)
        {
            if (c == null || c.IsDead) return;
            c.EnsureBody();
            BodyPartState torso = c.GetBodyPart(BodyPart.Torso);
            BodyPartState head = c.GetBodyPart(BodyPart.Head);
            if (torso.Hp > 0f && head.Hp > 0f && OverallHealthPercent(c) > 1.5f) return;
            DeathCause cause = DeathCause.Other;
            if (c.IsInfected && c.InfectionSymptomatic) cause = DeathCause.Infection;
            else
            {
                bool bleeding = false;
                for (int p = 0; p < c.Body.Count; p++)
                    for (int i = 0; i < c.Body[p].Injuries.Count; i++)
                        if ((c.Body[p].Injuries[i].BleedingRate > 0f && !c.Body[p].Injuries[i].Bandaged && !c.Body[p].Injuries[i].Sutured) || c.Body[p].Injuries[i].Type == InjuryType.Bite) bleeding = true;
                if (bleeding) cause = DeathCause.Bleeding;
                else if (c.Survival.Thirst >= 95f) cause = DeathCause.Dehydration;
                else if (c.Survival.Hunger >= 95f) cause = DeathCause.Starvation;
                else if (c.Survival.BodyTemperature < 35f || c.Survival.BodyTemperature > 39.5f) cause = DeathCause.Exposure;
                else if (torso.Hp <= 0f || head.Hp <= 0f) cause = DeathCause.ZombieAttack;
            }
            Kill(c, cause);
        }

        /// <summary>
        /// Kills the c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="cause">The cause</param>
        public static void Kill(CharacterState c, DeathCause cause)
        {
            if (c == null || c.IsDead) return;
            c.IsDead = true;
            c.DeathCause = cause;
            c.Animation = "death";
            c.IsRunning = false;
            c.IsSprinting = false;
        }

        /// <summary>
        /// Cans the treat with using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="injury">The injury</param>
        /// <param name="itemId">The item id</param>
        /// <returns>The bool</returns>
        public static bool CanTreatWith(CharacterState c, Injury injury, string itemId)
        {
            if (c == null || injury == null) return false;
            if (!InventorySystem.HasItem(c, itemId, 1)) return false;
            ItemDefinition def = ItemDatabase.Get(itemId);
            if (def == null) return false;
            switch (def.Medical)
            {
                case MedicalEffect.Bandage: return injury.BleedingRate > 0f || injury.Type == InjuryType.Cut || injury.Type == InjuryType.Bite || injury.Type == InjuryType.Scratch || injury.Type == InjuryType.DeepWound || injury.Type == InjuryType.Burn;
                case MedicalEffect.Disinfect: return !injury.Disinfected && (injury.Type == InjuryType.Cut || injury.Type == InjuryType.Bite || injury.Type == InjuryType.Scratch || injury.Type == InjuryType.DeepWound || injury.Type == InjuryType.Burn);
                case MedicalEffect.Splint: return (injury.Type == InjuryType.Fracture || injury.Type == InjuryType.Sprain) && !injury.Splinted;
                case MedicalEffect.Suture: return (injury.Type == InjuryType.DeepWound || injury.Type == InjuryType.Cut) && !injury.Sutured;
                case MedicalEffect.Heal: return true;
                case MedicalEffect.Painkiller:
                case MedicalEffect.Antibiotic:
                case MedicalEffect.Vitamins:
                case MedicalEffect.Calm: return true;
                default: return false;
            }
        }

        /// <summary>Consumes one medical item and applies its effect to the selected injury. Returns true when something changed.</summary>
        public static bool TreatInjury(WorldState world, CharacterState c, BodyPart part, Injury injury, string itemId)
        {
            if (world == null || c == null || injury == null || c.IsDead) return false;
            if (!CanTreatWith(c, injury, itemId)) return false;
            ItemDefinition def = ItemDatabase.Get(itemId);
            if (def == null) return false;
            bool changed = false;
            float skillBonus = c.Skills.Level(SkillType.FirstAid) * 0.025f;
            switch (def.Medical)
            {
                case MedicalEffect.Bandage:
                    injury.Bandaged = true;
                    injury.Treated = true;
                    injury.BleedingRate = 0f;
                    changed = true;
                    break;
                case MedicalEffect.Disinfect:
                    injury.Disinfected = true;
                    injury.Treated = true;
                    injury.InfectionRisk *= 0.25f;
                    if (injury.WoundInfected && c.Survival.AntibioticHours > 0f) injury.WoundInfected = false;
                    changed = true;
                    break;
                case MedicalEffect.Painkiller:
                    c.Survival.PainkillerHours = Math.Max(c.Survival.PainkillerHours, def.MedicalPower);
                    changed = true;
                    break;
                case MedicalEffect.Antibiotic:
                    c.Survival.AntibioticHours = Math.Max(c.Survival.AntibioticHours, 12f);
                    injury.WoundInfected = false;
                    if (injury.Type == InjuryType.Infection) injury.HealProgress = Math.Max(injury.HealProgress, 0.3f);
                    c.Survival.Stress = Math.Max(0f, c.Survival.Stress - 5f);
                    changed = true;
                    break;
                case MedicalEffect.Splint:
                    injury.Splinted = true;
                    injury.Treated = true;
                    changed = true;
                    break;
                case MedicalEffect.Suture:
                    injury.Sutured = true;
                    injury.Treated = true;
                    injury.BleedingRate = 0f;
                    injury.HealProgress += 0.08f + skillBonus * 0.5f;
                    changed = true;
                    break;
                case MedicalEffect.Heal:
                    injury.Bandaged = true; injury.Disinfected = true; injury.Treated = true;
                    if (injury.Type == InjuryType.Fracture || injury.Type == InjuryType.Sprain) injury.Splinted = true;
                    if (injury.Type == InjuryType.DeepWound || injury.Type == InjuryType.Cut) { injury.Sutured = true; injury.BleedingRate = 0f; }
                    BodyPartState ps = c.GetBodyPart(part);
                    ps.Hp = Math.Min(ps.MaxHp, ps.Hp + ps.MaxHp * 0.18f);
                    injury.HealProgress += 0.10f + skillBonus;
                    changed = true;
                    break;
                case MedicalEffect.Vitamins:
                    c.Survival.Fitness = Math.Min(100f, c.Survival.Fitness + def.MedicalPower * 4f);
                    c.Survival.MentalHealth = Math.Min(100f, c.Survival.MentalHealth + 2f);
                    c.Survival.Stamina = Math.Min(SurvivalSystem.MaxStamina(c), c.Survival.Stamina + 12f);
                    changed = true;
                    break;
                case MedicalEffect.Calm:
                    c.Survival.Stress = Math.Max(0f, c.Survival.Stress - 8f * def.MedicalPower);
                    c.Survival.Fear = Math.Max(0f, c.Survival.Fear - 8f * def.MedicalPower);
                    changed = true;
                    break;
            }
            if (!changed) return false;
            InventorySystem.ConsumeItem(c, itemId, 1);
            SkillSystem.GainXp(c, SkillType.FirstAid, 22f + injury.Severity * 18f);
            SurvivalSystem.RefreshPain(c);
            return true;
        }

        /// <summary>Uses a medical item from the inventory without requiring the player to pick an injury first (painkillers, antibiotics, first aid kit, vitamins).</summary>
        public static bool UseMedicalItem(WorldState world, CharacterState c, string itemId)
        {
            if (world == null || c == null || c.IsDead || !InventorySystem.HasItem(c, itemId, 1)) return false;
            ItemDefinition def = ItemDatabase.Get(itemId);
            if (def == null || def.Medical == MedicalEffect.None) return false;
            if (def.Medical == MedicalEffect.Antibiotic)
            {
                c.EnsureBody();
                for (int p = 0; p < c.Body.Count; p++)
                    for (int i = 0; i < c.Body[p].Injuries.Count; i++)
                    {
                        Injury wound = c.Body[p].Injuries[i];
                        if (wound.WoundInfected) { wound.WoundInfected = false; wound.Treated = true; }
                        if (wound.Type == InjuryType.Infection) wound.HealProgress = Math.Max(wound.HealProgress, 0.3f);
                    }
                c.Survival.AntibioticHours = Math.Max(c.Survival.AntibioticHours, 12f);
                c.Survival.Stress = Math.Max(0f, c.Survival.Stress - 5f);
                InventorySystem.ConsumeItem(c, itemId, 1);
                SkillSystem.GainXp(c, SkillType.FirstAid, 14f);
                SurvivalSystem.RefreshPain(c);
                return true;
            }
            if (def.Medical == MedicalEffect.Bandage || def.Medical == MedicalEffect.Disinfect || def.Medical == MedicalEffect.Splint || def.Medical == MedicalEffect.Suture || def.Medical == MedicalEffect.Heal)
            {
                // Pick the most urgent injury this item can treat.
                BodyPart bestPart = BodyPart.Torso;
                Injury bestInjury = null;
                float bestScore = -1f;
                for (int p = 0; p < c.Body.Count; p++)
                {
                    for (int i = 0; i < c.Body[p].Injuries.Count; i++)
                    {
                        Injury inj = c.Body[p].Injuries[i];
                        if (!CanTreatWith(c, inj, itemId)) continue;
                        float score = inj.Severity + (inj.BleedingRate > 0f && !inj.Bandaged ? 2f : 0f) + (inj.Type == InjuryType.Bite || inj.Type == InjuryType.DeepWound ? 0.7f : 0f) + (inj.WoundInfected ? 1f : 0f);
                        if (score > bestScore) { bestScore = score; bestInjury = inj; bestPart = c.Body[p].Part; }
                    }
                }
                if (bestInjury == null) return false;
                return TreatInjury(world, c, bestPart, bestInjury, itemId);
            }
            Injury dummy = new Injury { Type = InjuryType.Bruise, Severity = 0.1f };
            return TreatInjury(world, c, BodyPart.Torso, dummy, itemId);
        }

        /// <summary>
        /// Parts the condition text using the specified part
        /// </summary>
        /// <param name="part">The part</param>
        /// <returns>The text</returns>
        public static string PartConditionText(BodyPartState part)
        {
            float pct = part.MaxHp > 0f ? part.Hp / part.MaxHp : 0f;
            int bleeding = 0, fractures = 0, infected = 0;
            for (int i = 0; i < part.Injuries.Count; i++)
            {
                if (part.Injuries[i].BleedingRate > 0f && !part.Injuries[i].Bandaged && !part.Injuries[i].Sutured) bleeding++;
                if (part.Injuries[i].Type == InjuryType.Fracture) fractures++;
                if (part.Injuries[i].WoundInfected) infected++;
            }
            if (part.Injuries.Count == 0 && pct > 0.9f) return "Healthy";
            string text = pct > 0.75f ? "Bruised" : pct > 0.5f ? "Hurt" : pct > 0.25f ? "Wounded" : "Critical";
            if (bleeding > 0) text += " / Bleeding";
            if (fractures > 0) text += " / Fracture";
            if (infected > 0) text += " / Infected";
            return text;
        }
    }
}
