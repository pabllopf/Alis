using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.ProjectZ;
using Xunit;

namespace Alis.Sample.ProjectZ.Tests
{
    /// <summary>
    /// The project health tests class
    /// </summary>
    public sealed class ProjectZHealthTests
    {
        /// <summary>
        /// Tests that health localized wounds bleed cause pain and respond to bandages disinfectant and splints
        /// </summary>
        [Fact]
        public void Health_LocalizedWoundsBleedCausePainAndRespondToBandagesDisinfectantAndSplints()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            float baseSpeed = SurvivalSystem.GetMoveSpeedMultiplier(w, p);
            Injury cut = HealthSystem.AddInjury(p, BodyPart.LeftArm, InjuryType.Cut, 0.6f, true);
            Assert.NotNull(cut);
            Assert.True(cut.BleedingRate > 0f);
            Assert.True(p.GetBodyPart(BodyPart.LeftArm).Hp < p.GetBodyPart(BodyPart.LeftArm).MaxHp);
            Assert.True(p.Survival.Pain > 10f);
            float armHp = p.GetBodyPart(BodyPart.LeftArm).Hp;
            float overallBefore = HealthSystem.OverallHealthPercent(p);
            float staminaCapBefore = SurvivalSystem.MaxStamina(p);
            for (int i = 0; i < 4; i++) HealthSystem.Tick(w, p, 1f);
            Assert.True(p.GetBodyPart(BodyPart.LeftArm).Hp < armHp);
            Assert.True(HealthSystem.OverallHealthPercent(p) < overallBefore);
            Assert.True(TestSupport.CountBleedingInjuries(p) >= 1);
            Assert.True(SurvivalSystem.MaxStamina(p) <= staminaCapBefore);

            // Bandage stops bleeding, gains First Aid XP and reduces pain.
            TestSupport.Give(p, "bandage", 2);
            int bandagesBefore = InventorySystem.CountItem(p.Inventory, "bandage");
            float painBeforeBandage = p.Survival.Pain;
            Assert.True(HealthSystem.TreatInjury(w, p, BodyPart.LeftArm, cut, "bandage"));
            Assert.True(cut.Bandaged);
            Assert.Equal(0f, cut.BleedingRate);
            Assert.Equal(bandagesBefore - 1, InventorySystem.CountItem(p.Inventory, "bandage"));
            Assert.Equal(0, TestSupport.CountBleedingInjuries(p));
            Assert.True(p.Survival.Pain < painBeforeBandage);
            Assert.True(p.Skills.Experience(SkillType.FirstAid) > 0f);
            // Healing over game time restores the limb and removes the injury eventually.
            float progressBefore = cut.HealProgress;
            for (int i = 0; i < 20; i++)
            {
                HealthSystem.Tick(w, p, 1f);
                SurvivalSystem.Tick(w, p, 1f);
                p.Survival.Hunger = 20f; p.Survival.Thirst = 20f; p.Survival.Sleepiness = 20f; p.Survival.Fatigue = 20f;
            }
            Assert.True(p.GetBodyPart(BodyPart.LeftArm).Injuries.Count == 0 || p.GetBodyPart(BodyPart.LeftArm).Injuries[0].HealProgress > progressBefore + 0.2f);

            // A fracture slows movement; a splint reduces the penalty.
            Injury fracture = HealthSystem.AddInjury(p, BodyPart.RightLeg, InjuryType.Fracture, 0.8f, false);
            float speedFracture = SurvivalSystem.GetMoveSpeedMultiplier(w, p);
            Assert.True(speedFracture < baseSpeed);
            TestSupport.Give(p, "splint", 1);
            float beforeSplint = SurvivalSystem.LegPenalty(p);
            Assert.True(HealthSystem.TreatInjury(w, p, BodyPart.RightLeg, fracture, "splint"));
            Assert.True(fracture.Splinted);
            Assert.True(SurvivalSystem.LegPenalty(p) < beforeSplint);
            Assert.True(SurvivalSystem.GetMoveSpeedMultiplier(w, p) > speedFracture);

            // Disinfectant lowers infection risk; painkillers reduce pain; antibiotics treat a wound infection.
            Injury scratch = HealthSystem.AddInjury(p, BodyPart.LeftHand, InjuryType.Scratch, 0.5f, true);
            scratch.BleedingRate = 0f;
            float riskBefore = scratch.InfectionRisk;
            TestSupport.Give(p, "disinfectant", 1);
            Assert.True(HealthSystem.TreatInjury(w, p, BodyPart.LeftHand, scratch, "disinfectant"));
            Assert.True(scratch.Disinfected);
            Assert.True(scratch.InfectionRisk < riskBefore);
            p.Survival.Pain = 70f; p.Survival.PainkillerHours = 0f;
            TestSupport.Give(p, "painkillers", 1);
            Assert.True(HealthSystem.UseMedicalItem(w, p, "painkillers"));
            Assert.True(p.Survival.PainkillerHours > 1f);
            SurvivalSystem.RefreshPain(p);
            Assert.True(p.Survival.Pain < 40f);

            HealthSystem.DevelopWoundInfection(p, BodyPart.LeftHand, scratch);
            Assert.True(scratch.WoundInfected);
            Assert.True(p.GetBodyPart(BodyPart.LeftHand).HasType(InjuryType.Infection));
            TestSupport.Give(p, "antibiotics", 1);
            Assert.True(HealthSystem.UseMedicalItem(w, p, "antibiotics"));
            Assert.False(scratch.WoundInfected);
            Assert.True(p.Survival.AntibioticHours > 0f);

            // Suture kit closes a deep wound on the torso and stops the bleeding.
            Injury deep = HealthSystem.AddInjury(p, BodyPart.Torso, InjuryType.DeepWound, 0.7f, true);
            TestSupport.Give(p, "suture_kit", 1);
            float bleedBefore = deep.BleedingRate;
            Assert.True(HealthSystem.TreatInjury(w, p, BodyPart.Torso, deep, "suture_kit"));
            Assert.True(deep.Sutured);
            Assert.True(bleedBefore > 0f);
            Assert.Equal(0f, deep.BleedingRate);
            Assert.True(SurvivalSystem.MaxStamina(p) < 100f, "Severe wounds, pain and blood loss should lower the stamina ceiling.");
        }

        /// <summary>
        /// Tests that health fatal wounds head torso and systemic damage kill with correct cause
        /// </summary>
        [Fact]
        public void Health_FatalWoundsHeadTorsoAndSystemicDamageKillWithCorrectCause()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            BodyPartState head = p.GetBodyPart(BodyPart.Head);
            head.Hp = 1f;
            HealthSystem.AddInjury(p, BodyPart.Head, InjuryType.DeepWound, 1f, true);
            Assert.True(p.IsDead);
            Assert.Equal(DeathCause.ZombieAttack, p.DeathCause);

            WorldState w2 = TestSupport.FlatWorld();
            CharacterState p2 = w2.Player;
            HealthSystem.DamageSystemic(p2, 1000f, DeathCause.Infection);
            Assert.True(p2.IsDead);
            Assert.Equal(DeathCause.Infection, p2.DeathCause);

            WorldState w3 = TestSupport.FlatWorld();
            CharacterState p3 = w3.Player;
            BodyPartState torso = p3.GetBodyPart(BodyPart.Torso);
            float torsoBefore = torso.Hp;
            HealthSystem.DamageSystemic(p3, 30f, DeathCause.Fire);
            Assert.True(torso.Hp < torsoBefore);
            Assert.False(p3.IsDead);
            Assert.True(HealthSystem.OverallHealthPercent(p3) < 100f);
            // Vitamins and first aid kit can be consumed through the generic medical path.
            TestSupport.Give(p3, "vitamins", 1);
            float stamina = p3.Survival.Stamina = 20f;
            Assert.True(HealthSystem.UseMedicalItem(w3, p3, "vitamins"));
            Assert.True(p3.Survival.Stamina > stamina);
            Assert.Equal(0, InventorySystem.CountItem(p3.Inventory, "vitamins"));
        }

        /// <summary>
        /// Tests that infection zombie bite progresses through incubation symptoms and terminal death
        /// </summary>
        [Fact]
        public void Infection_ZombieBiteProgressesThroughIncubationSymptomsAndTerminalDeath()
        {
            WorldState w = TestSupport.FlatWorld();
            w.Rules.InfectionEnabled = true; w.Rules.BiteInfectionChance = 1f; w.Rules.IncubationHours = 10f; w.Rules.IncubationVarianceHours = 0f; w.Rules.TerminalHours = 6f;
            CharacterState p = w.Player;
            Injury bite = HealthSystem.AddInjury(p, BodyPart.Torso, InjuryType.Bite, 0.45f, true);
            bite.Bandaged = true; bite.BleedingRate = 0f; // isolate the viral progression from blood loss
            bool infected = HealthSystem.RollZombieInfection(w, p, InjuryType.Bite);
            Assert.True(infected);
            Assert.True(p.IsInfected);
            Assert.False(p.InfectionSymptomatic);
            Assert.Equal(10f, p.InfectionIncubationRemaining, 3);
            Assert.Equal(16f, p.InfectionTotalHours, 3);
            float healthyStaminaCap = SurvivalSystem.MaxStamina(p);
            HealthSystem.Tick(w, p, 4f);
            Assert.False(p.InfectionSymptomatic);
            Assert.Equal(4f, p.InfectionTimeHours, 3);
            Assert.False(p.IsDead);
            HealthSystem.Tick(w, p, 7f);
            Assert.True(p.InfectionSymptomatic, "Symptoms should begin after the incubation period.");
            Assert.True(p.InfectionTimeHours >= 10.5f);
            Assert.False(p.IsDead);
            Assert.True(SurvivalSystem.MaxStamina(p) < healthyStaminaCap);
            float tempBefore = p.Survival.BodyTemperature;
            HealthSystem.Tick(w, p, 2f);
            Assert.True(p.Survival.BodyTemperature > tempBefore);
            Assert.True(p.InfectionFever > 0f);
            HealthSystem.Tick(w, p, 5f);
            Assert.True(p.IsDead, "Untreated zombie infection must be terminal.");
            Assert.Equal(DeathCause.Infection, p.DeathCause);

            // Disabled infection rules and failed probability rolls never infect.
            WorldState w2 = TestSupport.FlatWorld();
            CharacterState p2 = w2.Player;
            w2.Rules.InfectionEnabled = false; w2.Rules.BiteInfectionChance = 1f;
            Assert.False(HealthSystem.RollZombieInfection(w2, p2, InjuryType.Bite));
            Assert.False(p2.IsInfected);
            WorldState w3 = TestSupport.FlatWorld();
            w3.Rules.BiteInfectionChance = 0f;
            Assert.False(HealthSystem.RollZombieInfection(w3, w3.Player, InjuryType.Bite));
            // Resilient characters incubate the virus longer.
            WorldState w4 = TestSupport.FlatWorld();
            w4.Rules.BiteInfectionChance = 1f; w4.Rules.IncubationHours = 10f; w4.Rules.IncubationVarianceHours = 0f; w4.Rules.TerminalHours = 6f;
            CharacterState resilient = CharacterFactory.Create("Res", ProfessionType.Unemployed, new List<TraitType> { TraitType.Resilient }, true);
            resilient.X = w4.Player.X; resilient.Y = w4.Player.Y; w4.Player = resilient;
            HealthSystem.RollZombieInfection(w4, resilient, InjuryType.Bite);
            Assert.True(resilient.IsInfected);
            Assert.True(resilient.InfectionTotalHours > 16.01f);
        }
    }
}
