// --------------------------------------------------------------------------
//  File:SurvivalSystem.cs
//  Alis: PROJECT Z - hunger, thirst, fatigue, sleep, stress, fear, pain, temperature, hygiene, fitness, weight and stamina
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The survival system class
    /// </summary>
    public static class SurvivalSystem
    {
        /// <summary>
        /// Initializes the c
        /// </summary>
        /// <param name="c">The </param>
        public static void Initialize(CharacterState c)
        {
            if (c == null) return;
            c.EnsureBody();
            c.Survival = c.Survival ?? new SurvivalState();
            SurvivalState s = c.Survival;
            if (c.HasTrait(TraitType.Insomniac)) s.Sleepiness = 16f;
            if (c.HasTrait(TraitType.Smoker)) s.Stress = 18f;
            if (c.HasTrait(TraitType.Anxious)) { s.Stress = Math.Max(s.Stress, 12f); s.Fear = 8f; }
            if (c.HasTrait(TraitType.Resilient)) s.Fitness += 6f;
            if (c.HasTrait(TraitType.Weak)) { s.MuscleKg -= 4f; s.Fitness -= 8f; }
            if (c.HasTrait(TraitType.Strong)) s.MuscleKg += 4f;
            if (c.HasTrait(TraitType.Agile)) s.Fitness += 3f;
            s.Stamina = MaxStamina(c);
            RefreshPain(c);
        }

        /// <summary>
        /// Clamps the 01 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        public static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));
        /// <summary>
        /// Clamps the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        public static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));

        /// <summary>
        /// Maxes the stamina using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float MaxStamina(CharacterState c)
        {
            if (c == null) return 100f;
            SurvivalState s = c.Survival;
            float max = 100f;
            max += c.Skills.Level(SkillType.Endurance) * 6f;
            if (c.HasTrait(TraitType.Resilient)) max += 15f;
            if (c.HasTrait(TraitType.Smoker)) max -= 8f;
            max += (s.Fitness - 65f) * 0.4f;
            float factor = 1f;
            factor -= Math.Max(0f, s.Hunger - 45f) / 55f * 0.24f;
            factor -= Math.Max(0f, s.Thirst - 45f) / 55f * 0.30f;
            factor -= Math.Max(0f, s.Sleepiness - 55f) / 45f * 0.20f;
            factor -= Math.Max(0f, s.Fatigue - 55f) / 45f * 0.18f;
            factor -= Clamp01(s.Pain / 100f) * 0.22f;
            factor -= InventorySystem.CarryPenalty(c) * 0.35f;
            if (s.BodyTemperature < 35.5f) factor -= 0.18f;
            else if (s.BodyTemperature > 39f) factor -= 0.18f;
            if (c.InfectionSymptomatic) factor -= 0.25f;
            if (c.IsInfected) factor -= 0.08f;
            if (s.Nausea > 40f) factor -= 0.10f;
            return Math.Max(20f, max * Math.Max(0.25f, factor));
        }

        /// <summary>
        /// Staminas the recovery per hour using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float StaminaRecoveryPerHour(CharacterState c)
        {
            SurvivalState s = c.Survival;
            float rate = 12f + c.Skills.Level(SkillType.Endurance) * 1.1f + (s.Fitness - 65f) * 0.06f;
            rate *= 1f - Clamp01(s.Hunger / 130f);
            rate *= 1f - Clamp01(s.Thirst / 115f);
            rate *= 1f - Clamp01(s.Sleepiness / 170f);
            rate *= 1f - Clamp01(s.Pain / 180f);
            if (c.HasTrait(TraitType.Resilient)) rate *= 1.15f;
            if (c.HasTrait(TraitType.Smoker)) rate *= 0.85f;
            rate *= 1f - InventorySystem.CarryPenalty(c) * 0.5f;
            if (c.InfectionSymptomatic) rate *= 0.65f;
            if (s.IsSleeping) rate *= 1.6f;
            if (s.FoodPoisoningHours > 0f) rate *= 0.7f;
            return Math.Max(0.5f, rate);
        }

        /// <summary>
        /// Drains the stamina using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="amount">The amount</param>
        public static void DrainStamina(CharacterState c, float amount)
        {
            if (c == null || amount <= 0f) return;
            c.Survival.Stamina = Clamp(c.Survival.Stamina - amount, 0f, MaxStamina(c));
        }

        /// <summary>
        /// Records the exertion using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="staminaCost">The stamina cost</param>
        /// <param name="calories">The calories</param>
        public static void RecordExertion(CharacterState c, float staminaCost, float calories)
        {
            if (c == null) return;
            DrainStamina(c, staminaCost);
            if (calories > 0f)
            {
                SurvivalState s = c.Survival;
                s.CaloriesBurned += calories;
                s.CalorieBalance -= calories;
            }
        }

        /// <summary>
        /// Adds the fear using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="amount">The amount</param>
        public static void AddFear(CharacterState c, float amount)
        {
            if (c == null) return;
            if (c.HasTrait(TraitType.Anxious)) amount *= 1.35f;
            if (c.HasTrait(TraitType.Resilient)) amount *= 0.85f;
            c.Survival.Fear = Clamp(c.Survival.Fear + amount, 0f, 100f);
            if (c.Survival.Fear > 70f) c.Survival.Stress = Clamp(c.Survival.Stress + amount * 0.18f, 0f, 100f);
        }

        /// <summary>
        /// Adds the stress using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="amount">The amount</param>
        public static void AddStress(CharacterState c, float amount)
        {
            if (c == null) return;
            if (c.HasTrait(TraitType.GoodMemory)) amount *= 0.88f;
            if (c.HasTrait(TraitType.Anxious)) amount *= 1.25f;
            if (c.HasTrait(TraitType.Smoker)) amount *= 1.10f;
            c.Survival.Stress = Clamp(c.Survival.Stress + amount, 0f, 100f);
        }

        /// <summary>
        /// Refreshes the pain using the specified c
        /// </summary>
        /// <param name="c">The </param>
        public static void RefreshPain(CharacterState c)
        {
            if (c == null) return;
            c.EnsureBody();
            float pain = 0f;
            for (int p = 0; p < c.Body.Count; p++)
            {
                BodyPartState part = c.Body[p];
                float loss = 1f - Clamp01(part.Hp / Math.Max(1f, part.MaxHp));
                pain += loss * 28f;
                for (int i = 0; i < part.Injuries.Count; i++)
                {
                    Injury inj = part.Injuries[i];
                    float woundPain = inj.Severity * 22f;
                    if (inj.Type == InjuryType.Fracture) woundPain += 22f;
                    else if (inj.Type == InjuryType.Burn || inj.Type == InjuryType.DeepWound || inj.Type == InjuryType.Bite) woundPain += 12f;
                    else if (inj.Type == InjuryType.Sprain) woundPain += 8f;
                    if (inj.Bandaged) woundPain *= 0.82f;
                    if (inj.Treated) woundPain *= 0.9f;
                    pain += woundPain;
                }
            }
            if (c.Survival.PainkillerHours > 0f) pain *= 0.35f;
            if (c.HasTrait(TraitType.Resilient)) pain *= 0.9f;
            c.Survival.Pain = Clamp(pain, 0f, 100f);
            float cap = MaxStamina(c);
            if (c.Survival.Stamina > cap) c.Survival.Stamina = cap;
        }

        /// <summary>
        /// Gets the clothing insulation using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The insulation</returns>
        public static float GetClothingInsulation(CharacterState c)
        {
            float insulation = 0f;
            if (c.Equipment == null) return 0f;
            ItemStack body = c.Equipment.Body;
            ItemStack feet = c.Equipment.Feet;
            ItemStack head = c.Equipment.Head;
            ItemDefinition d = body == null ? null : ItemDatabase.Get(body.ItemId);
            if (d != null) insulation += d.Insulation;
            d = feet == null ? null : ItemDatabase.Get(feet.ItemId);
            if (d != null) insulation += d.Insulation;
            d = head == null ? null : ItemDatabase.Get(head.ItemId);
            if (d != null) insulation += d.Insulation;
            return insulation;
        }

        /// <summary>
        /// Gets the clothing waterproof using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float GetClothingWaterproof(CharacterState c)
        {
            float wp = 0f;
            if (c.Equipment == null) return 0f;
            ItemDefinition d = c.Equipment.Body == null ? null : ItemDatabase.Get(c.Equipment.Body.ItemId);
            if (d != null) wp += d.Waterproof;
            d = c.Equipment.Feet == null ? null : ItemDatabase.Get(c.Equipment.Feet.ItemId);
            if (d != null) wp += d.Waterproof * 0.6f;
            d = c.Equipment.Head == null ? null : ItemDatabase.Get(c.Equipment.Head.ItemId);
            if (d != null) wp += d.Waterproof * 0.4f;
            return Clamp(wp, 0f, 1.2f);
        }

        /// <summary>
        /// Ises the sheltered using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <returns>The bool</returns>
        public static bool IsSheltered(WorldState world, CharacterState c)
        {
            if (world == null || c == null) return false;
            if (c.IsInVehicle) return true;
            Tile tile = world.TileAt(c.TileX, c.TileY);
            if (tile == null) return false;
            return tile.IsIndoor() && tile.BuildingId >= 0;
        }

        /// <summary>
        /// Gets the effective insulation using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The effective</returns>
        public static float GetEffectiveInsulation(CharacterState c)
        {
            float insulation = GetClothingInsulation(c);
            float wet = Clamp01(c.Survival.Wetness / 100f);
            float effective = insulation * (1f - wet * 0.65f);
            if (c.InfectionSymptomatic && c.Survival.BodyTemperature > 37.6f) effective *= 0.6f;
            return effective;
        }

        /// <summary>
        /// Gets the temperature target using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float GetTemperatureTarget(WorldState world, CharacterState c)
        {
            float ambient = world != null && world.Weather != null ? world.Weather.TemperatureC : 20f;
            bool sheltered = IsSheltered(world, c);
            float exposure = sheltered ? 0.035f : 0.16f;
            exposure *= Math.Max(0.14f, 1f - GetEffectiveInsulation(c) * 0.56f);
            if (!sheltered && world != null && world.Weather != null)
            {
                exposure += world.Weather.WetnessFactorForExposure() * Clamp01(c.Survival.Wetness / 100f) * 0.10f;
                if (world.Weather.Current == WeatherKind.Heatwave) exposure *= 0.7f;
            }
            return Clamp(36.8f + (ambient - 21f) * exposure, 28f, 43f);
        }

        /// <summary>
        /// Gets the move speed multiplier using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float GetMoveSpeedMultiplier(WorldState world, CharacterState c)
        {
            if (c == null) return 1f;
            SurvivalState s = c.Survival;
            float m = 1f;
            m -= Clamp01(s.Hunger / 100f) * 0.18f;
            m -= Clamp01(s.Thirst / 100f) * 0.22f;
            m -= Clamp01(s.Fatigue / 100f) * 0.15f;
            m -= Clamp01(s.Sleepiness / 100f) * 0.10f;
            m -= Clamp01(s.Pain / 100f) * 0.18f;
            m -= InventorySystem.CarryPenalty(c) * 0.45f;
            if (s.BodyTemperature < 35.5f) m -= Math.Min(0.28f, (35.5f - s.BodyTemperature) * 0.08f);
            if (s.BodyTemperature > 38.5f) m -= Math.Min(0.20f, (s.BodyTemperature - 38.5f) * 0.06f);
            if (c.InfectionSymptomatic) m -= 0.10f + Clamp01(c.InfectionTimeHours / Math.Max(1f, c.InfectionTotalHours)) * 0.15f;
            if (c.IsInfected && c.InfectionTimeHours > 0f) m -= 0.03f;
            m -= LegPenalty(c);
            if (s.Stamina <= 0.5f) m -= 0.12f;
            if (c.HasTrait(TraitType.Agile)) m += 0.08f;
            if (c.HasTrait(TraitType.Clumsy)) m -= 0.03f;
            m *= 1f + (s.Fitness - 65f) * 0.0018f;
            if (world != null) m *= WeatherSystem.GetMovementMultiplier(world);
            return Clamp(m, 0.25f, 1.32f);
        }

        /// <summary>
        /// Legs the penalty using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float LegPenalty(CharacterState c)
        {
            if (c?.Body == null) return 0f;
            float penalty = 0f;
            for (int i = 0; i < c.Body.Count; i++)
            {
                BodyPartState part = c.Body[i];
                bool isLeg = part.Part == BodyPart.LeftLeg || part.Part == BodyPart.RightLeg;
                bool isFoot = part.Part == BodyPart.LeftFoot || part.Part == BodyPart.RightFoot;
                if (!isLeg && !isFoot) continue;
                float basePenalty = isLeg ? 0.14f : 0.07f;
                for (int j = 0; j < part.Injuries.Count; j++)
                {
                    Injury inj = part.Injuries[j];
                    if (inj.Type == InjuryType.Fracture) penalty += isLeg ? 0.20f : 0.12f;
                    else if (inj.Type == InjuryType.Sprain) penalty += isLeg ? 0.10f : 0.06f;
                    else if (inj.Type == InjuryType.DeepWound || inj.Type == InjuryType.Cut || inj.Type == InjuryType.Bite) penalty += 0.04f;
                    if (inj.Splinted) penalty *= 0.65f;
                }
                if (part.Hp < part.MaxHp * 0.35f) penalty += basePenalty;
            }
            return Math.Min(0.55f, penalty);
        }

        /// <summary>
        /// Gets the limb combat penalty using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float GetLimbCombatPenalty(CharacterState c)
        {
            float penalty = 0f;
            if (c?.Body == null) return 0f;
            for (int i = 0; i < c.Body.Count; i++)
            {
                BodyPartState part = c.Body[i];
                bool arm = part.Part == BodyPart.LeftArm || part.Part == BodyPart.RightArm;
                bool hand = part.Part == BodyPart.LeftHand || part.Part == BodyPart.RightHand;
                if (!arm && !hand) continue;
                for (int j = 0; j < part.Injuries.Count; j++)
                {
                    Injury inj = part.Injuries[j];
                    if (inj.Type == InjuryType.Fracture) penalty += 0.20f;
                    else if (inj.Type == InjuryType.DeepWound || inj.Type == InjuryType.Bite) penalty += 0.10f;
                    else if (inj.Type == InjuryType.Sprain || inj.Type == InjuryType.Cut) penalty += 0.05f;
                }
                if (part.Hp < part.MaxHp * 0.4f) penalty += 0.07f;
            }
            return Math.Min(0.6f, penalty);
        }

        /// <summary>
        /// Gets the accuracy modifier using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float GetAccuracyModifier(CharacterState c)
        {
            if (c == null) return 1f;
            SurvivalState s = c.Survival;
            float m = 1f;
            m -= Clamp01(s.Fatigue / 100f) * 0.18f;
            m -= Clamp01(s.Sleepiness / 100f) * 0.12f;
            m -= Clamp01(s.Pain / 100f) * 0.20f;
            m -= Clamp01(s.Fear / 100f) * 0.10f;
            m -= GetLimbCombatPenalty(c) * 0.5f;
            if (c.HasTrait(TraitType.Anxious) && s.Fear > 40f) m -= 0.10f;
            if (c.HasTrait(TraitType.Clumsy)) m -= 0.10f;
            if (c.HasTrait(TraitType.Agile)) m += 0.05f;
            return Clamp(m, 0.35f, 1.15f);
        }

        /// <summary>
        /// Gets the noise multiplier using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float GetNoiseMultiplier(CharacterState c)
        {
            if (c == null) return 1f;
            float m = 1f;
            if (c.IsSneaking) m *= 0.45f;
            else if (c.IsSprinting) m *= 2.6f;
            else if (c.IsRunning) m *= 1.7f;
            m *= 1f - c.Skills.Level(SkillType.Stealth) * 0.035f;
            if (c.HasTrait(TraitType.Agile)) m *= 0.9f;
            if (c.HasTrait(TraitType.Clumsy)) m *= 1.2f;
            m *= 1f + InventorySystem.CarryPenalty(c) * 0.5f;
            if (c.Equipment.Feet != null && c.Equipment.Feet.ItemId == "sneakers") m *= 0.92f;
            if (c.Equipment.Feet != null && c.Equipment.Feet.ItemId == "boots") m *= 1.04f;
            return Math.Max(0.2f, m);
        }

        /// <summary>
        /// Gets the stealth visibility multiplier using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The </returns>
        public static float GetStealthVisibilityMultiplier(CharacterState c)
        {
            if (c == null) return 1f;
            float m = 1f;
            if (c.IsSneaking) m *= 0.62f;
            else if (c.IsSprinting) m *= 1.25f;
            else if (c.IsRunning) m *= 1.12f;
            m += InventorySystem.CarryPenalty(c) * 0.2f;
            if (c.HealthLightOn()) m *= 1.25f;
            return m;
        }

        /// <summary>
        /// Healths the light on using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The bool</returns>
        public static bool HealthLightOn(this CharacterState c) => c != null && c.FlashlightOn;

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
            SurvivalState s = c.Survival;
            float scale = Math.Max(0f, world.Rules.NeedRateScale);
            float rate = gameHours * scale;
            bool sleeping = s.IsSleeping;

            float hungerRate = 3.25f * (sleeping ? 0.65f : 1f) * (c.HasTrait(TraitType.Insomniac) ? 1.05f : 1f);
            float thirstRate = 4.10f * (sleeping ? 0.70f : 1f);
            float sleepRate = sleeping ? -8.5f : 3.10f;
            if (c.HasTrait(TraitType.Insomniac)) sleepRate *= sleeping ? 0.72f : 1.35f;
            float fatigueBase = sleeping ? -7.0f : 0.55f;
            float stressRate = sleeping ? -1.6f : 1.0f;
            if (c.HasTrait(TraitType.Smoker)) stressRate += sleeping ? 0.2f : 0.65f;
            if (c.HasTrait(TraitType.Anxious)) stressRate += sleeping ? 0.1f : 0.45f;
            if (c.HasTrait(TraitType.GoodMemory)) stressRate -= 0.15f;

            s.Hunger = Clamp(s.Hunger + hungerRate * rate, 0f, 100f);
            s.Thirst = Clamp(s.Thirst + thirstRate * rate, 0f, 100f);
            s.Sleepiness = Clamp(s.Sleepiness + sleepRate * rate, 0f, 100f);
            s.Fatigue = Clamp(s.Fatigue + fatigueBase * rate, 0f, 100f);
            s.LastMealHours = s.LastMealHours + gameHours;
            s.LastDrinkHours = s.LastDrinkHours + gameHours;
            s.LastSleepHours = sleeping ? 0f : s.LastSleepHours + gameHours;

            // Interacting needs: pain, fear, hunger, thirst and sleep drive stress; stress erodes mental health.
            float stressBuild = stressRate;
            if (s.Hunger > 60f) stressBuild += (s.Hunger - 60f) / 40f * 0.5f;
            if (s.Thirst > 60f) stressBuild += (s.Thirst - 60f) / 40f * 0.6f;
            if (s.Pain > 25f) stressBuild += s.Pain / 100f * 0.8f;
            if (c.IsInfected && c.InfectionSymptomatic) stressBuild += 0.7f;
            if (s.Hygiene > 65f) stressBuild += 0.18f;
            s.Stress = Clamp(s.Stress + stressBuild * rate, 0f, 100f);
            s.Fear = Clamp(s.Fear - (sleeping ? 3f : 6.5f) * gameHours, 0f, 100f);
            float mentalDelta = 0f;
            if (s.Stress > 55f) mentalDelta -= (s.Stress - 55f) / 45f * 1.2f;
            if (s.Hunger > 80f) mentalDelta -= 0.35f;
            if (sleeping) mentalDelta += 1.5f;
            if (s.MentalHealth < 35f && !sleeping && s.Stress > 40f) stressBuild += 0.3f;
            s.MentalHealth = Clamp(s.MentalHealth + mentalDelta * rate, 0f, 100f);

            // Hygiene slowly worsens; sleeping in a bed/filth makes it worse.
            s.Hygiene = Clamp(s.Hygiene + (sleeping ? 0.5f : 1.05f) * gameHours, 0f, 100f);

            // Body temperature and wetness.
            float ambient = world.Weather != null ? world.Weather.TemperatureC : 20f;
            bool sheltered = IsSheltered(world, c);
            float precipitation = world.Rules.WeatherEnabled && world.Weather != null ? world.Weather.Precipitation : 0f;
            float waterproof = GetClothingWaterproof(c);
            if (!sheltered && precipitation > 0f && world.Weather != null && world.Weather.Current != WeatherKind.Snow)
                s.Wetness = Clamp(s.Wetness + precipitation * 34f * gameHours * (1f - Math.Min(1f, waterproof * 0.85f)), 0f, 100f);
            else
                s.Wetness = Clamp(s.Wetness - (sheltered ? 16f : 7f) * gameHours, 0f, 100f);
            float targetTemp = GetTemperatureTarget(world, c);
            if (sleeping && c.IsInfected && c.InfectionSymptomatic) targetTemp += 1.2f;
            s.BodyTemperature = MoveTowards(s.BodyTemperature, targetTemp, 0.48f * gameHours + 0.02f);

            // Food poisoning and medication timers.
            if (s.FoodPoisoningHours > 0f)
            {
                s.FoodPoisoningHours = Math.Max(0f, s.FoodPoisoningHours - gameHours);
                s.Nausea = Clamp(Math.Max(s.Nausea, 45f) + 6f * gameHours, 0f, 100f);
                s.Thirst = Clamp(s.Thirst + 1.6f * gameHours, 0f, 100f);
                HealthSystem.DamageSystemic(c, 1.0f * gameHours, DeathCause.Other);
            }
            else s.Nausea = Clamp(s.Nausea - 8f * gameHours, 0f, 100f);
            if (s.PainkillerHours > 0f) s.PainkillerHours = Math.Max(0f, s.PainkillerHours - gameHours);
            if (s.AntibioticHours > 0f) s.AntibioticHours = Math.Max(0f, s.AntibioticHours - gameHours);

            // Calorie balance, weight, muscle and fat.
            float burnPerHour = 78f + (c.IsSprinting ? 130f : c.IsRunning ? 65f : 0f) + InventorySystem.CarryPenalty(c) * 35f;
            float burned = burnPerHour * gameHours;
            s.CaloriesBurned += burned;
            s.CalorieBalance -= burned;
            ApplyWeightBalance(c);

            // Fitness drifts with consistency and hardship.
            if (s.Hunger < 35f && s.Thirst < 35f && s.Sleepiness < 50f) s.Fitness = Clamp(s.Fitness + 0.03f * gameHours, 0f, 100f);
            if (s.Hunger > 85f || s.Thirst > 85f || s.Sleepiness > 90f) s.Fitness = Clamp(s.Fitness - 0.07f * gameHours, 0f, 100f);

            // Stamina recovery or exertion baseline.
            if (!c.IsRunning && !c.IsSprinting)
            {
                s.Stamina = Clamp(s.Stamina + StaminaRecoveryPerHour(c) * gameHours, 0f, MaxStamina(c));
            }
            s.Stamina = Math.Min(s.Stamina, MaxStamina(c));

            // Extreme deprivation causes real systemic damage.
            if (s.Hunger >= 100f) HealthSystem.DamageSystemic(c, 2.6f * gameHours, DeathCause.Starvation);
            if (s.Thirst >= 100f) HealthSystem.DamageSystemic(c, 4.2f * gameHours, DeathCause.Dehydration);
            if (s.Sleepiness >= 100f) HealthSystem.DamageSystemic(c, 0.8f * gameHours, DeathCause.Exhaustion);
            if (s.BodyTemperature < 35f) HealthSystem.DamageSystemic(c, Math.Min(3f, (35f - s.BodyTemperature) * 0.9f) * gameHours, DeathCause.Exposure);
            if (s.BodyTemperature > 39.5f) HealthSystem.DamageSystemic(c, Math.Min(3f, (s.BodyTemperature - 39.5f) * 0.9f) * gameHours, DeathCause.Exposure);
            RefreshPain(c);
            HealthSystem.CheckDeath(c, world);
        }

        /// <summary>
        /// Applies the weight balance using the specified c
        /// </summary>
        /// <param name="c">The </param>
        private static void ApplyWeightBalance(CharacterState c)
        {
            SurvivalState s = c.Survival;
            // 7,700 kcal is roughly one kilogram of body mass. Convert in small steps so tests and long simulations stay stable.
            if (s.CalorieBalance > 7700f)
            {
                float steps = Math.Min(4f, (float)Math.Floor(s.CalorieBalance / 7700f));
                s.CalorieBalance -= steps * 7700f;
                s.WeightKg = Clamp(s.WeightKg + steps, 38f, 190f);
                s.BodyFatPercent = Clamp(s.BodyFatPercent + steps * 0.55f, 4f, 55f);
                s.MuscleKg = Clamp(s.MuscleKg + steps * 0.10f, 18f, 60f);
            }
            else if (s.CalorieBalance < -7700f)
            {
                float steps = Math.Min(4f, (float)Math.Floor(-s.CalorieBalance / 7700f));
                s.CalorieBalance += steps * 7700f;
                s.WeightKg = Clamp(s.WeightKg - steps, 38f, 190f);
                s.BodyFatPercent = Clamp(s.BodyFatPercent - steps * 0.55f, 4f, 55f);
                s.MuscleKg = Clamp(s.MuscleKg - steps * 0.14f, 18f, 60f);
            }
        }

        /// <summary>
        /// Moves the towards using the specified current
        /// </summary>
        /// <param name="current">The current</param>
        /// <param name="target">The target</param>
        /// <param name="maxDelta">The max delta</param>
        /// <returns>The float</returns>
        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }

        /// <summary>
        /// Gets the vision radius tiles using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float GetVisionRadiusTiles(WorldState world, CharacterState c)
        {
            float baseRadius = 11.5f;
            float light = TimeSystem.GetAmbientLight(world);
            baseRadius *= 0.42f + 0.58f * light;
            ItemStack lightItem = InventorySystem.GetEquippedLight(c);
            if (c.FlashlightOn && lightItem != null)
            {
                ItemDefinition def = ItemDatabase.Get(lightItem.ItemId);
                if (def != null) baseRadius += def.LightRadius;
            }
            baseRadius *= WeatherSystem.GetVisibilityMultiplier(world);
            if (c.IsSneaking) baseRadius *= 0.95f;
            return Math.Max(2.5f, baseRadius);
        }

        /// <summary>
        /// Gets the hearing multiplier using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float GetHearingMultiplier(WorldState world, CharacterState c) => WeatherSystem.GetHearingMultiplier(world);

        /// <summary>Helper used by the HUD and tests to describe overall condition.</summary>
        public static string ConditionLabel(CharacterState c)
        {
            if (c == null || c.IsDead) return "Dead";
            float pain = c.Survival.Pain;
            if (c.InfectionSymptomatic) return "Critical - infected";
            if (c.Survival.BodyTemperature < 35f || c.Survival.BodyTemperature > 39.5f) return "Critical - exposure";
            if (c.Survival.Hunger > 85f || c.Survival.Thirst > 85f) return "Critical - deprivation";
            if (pain > 50f) return "Serious wounds";
            if (c.Survival.Hunger > 60f || c.Survival.Thirst > 60f || c.Survival.Fatigue > 65f || c.Survival.Sleepiness > 70f) return "Strained";
            if (c.Survival.Stress > 65f || c.Survival.MentalHealth < 35f) return "Distressed";
            return "Stable";
        }
    }

    /// <summary>
    /// The weather exposure extensions class
    /// </summary>
    internal static class WeatherExposureExtensions
    {
        /// <summary>
        /// Wetnesses the factor for exposure using the specified weather
        /// </summary>
        /// <param name="weather">The weather</param>
        /// <returns>The float</returns>
        public static float WetnessFactorForExposure(this WeatherState weather)
        {
            if (weather == null) return 0f;
            return Math.Max(weather.Precipitation, weather.Wetness * 0.5f);
        }
    }
}
