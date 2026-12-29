// --------------------------------------------------------------------------
//  File:CharacterState.cs
//  Alis: PROJECT Z - character, inventory, equipment, survival, health and skill state
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>One stack of items inside an inventory, container, trunk or ground pile.</summary>
    public sealed class ItemStack
    {
        public string ItemId = string.Empty;
        public int Quantity = 1;
        /// <summary>Durability/freshness style condition in 0..1 for tools, weapons and cooked food.</summary>
        public float Condition = 1f;
        /// <summary>Food freshness in 0..1; 1 is fresh and 0 is rotten. Non-food items keep 1.</summary>
        public float Freshness = 1f;
        /// <summary>Remaining hours before food becomes rotten, or -1 for non-perishables.</summary>
        public float SpoilHoursRemaining = -1f;
        public int AmmoInMag;

        public ItemStack() { }

        public ItemStack(string itemId, int quantity = 1, float condition = 1f)
        {
            ItemId = itemId;
            Quantity = Math.Max(1, quantity);
            Condition = Math.Max(0f, Math.Min(1f, condition));
            Freshness = 1f;
        }

        public ItemStack Clone()
        {
            return new ItemStack
            {
                ItemId = ItemId, Quantity = Quantity, Condition = Condition, Freshness = Freshness,
                SpoilHoursRemaining = SpoilHoursRemaining, AmmoInMag = AmmoInMag
            };
        }
    }

    public sealed class Inventory
    {
        public List<ItemStack> Items = new List<ItemStack>();
    }

    public sealed class Equipment
    {
        public ItemStack Weapon;
        public ItemStack Bag;
        public ItemStack Body;
        public ItemStack Feet;
        public ItemStack Head;
        public ItemStack Light;

        public IEnumerable<ItemStack> All()
        {
            if (Weapon != null) yield return Weapon;
            if (Bag != null) yield return Bag;
            if (Body != null) yield return Body;
            if (Feet != null) yield return Feet;
            if (Head != null) yield return Head;
            if (Light != null) yield return Light;
        }

        public ItemStack Get(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.Weapon: return Weapon;
                case EquipmentSlot.Bag: return Bag;
                case EquipmentSlot.Body: return Body;
                case EquipmentSlot.Feet: return Feet;
                case EquipmentSlot.Head: return Head;
                default: return Light;
            }
        }

        public void Set(EquipmentSlot slot, ItemStack stack)
        {
            switch (slot)
            {
                case EquipmentSlot.Weapon: Weapon = stack; break;
                case EquipmentSlot.Bag: Bag = stack; break;
                case EquipmentSlot.Body: Body = stack; break;
                case EquipmentSlot.Feet: Feet = stack; break;
                case EquipmentSlot.Head: Head = stack; break;
                default: Light = stack; break;
            }
        }
    }

    public sealed class Injury
    {
        public int Id;
        public InjuryType Type;
        public float Severity = 0.4f;
        public float BleedingRate;
        public bool Bandaged;
        public bool Disinfected;
        public bool Splinted;
        public bool Sutured;
        public float AgeHours;
        public float InfectionRisk;
        public bool WoundInfected;
        public float HealProgress;
        public bool Treated;
    }

    public sealed class BodyPartState
    {
        public BodyPart Part;
        public float Hp = 100f;
        public float MaxHp = 100f;
        public List<Injury> Injuries = new List<Injury>();

        public bool HasType(InjuryType type)
        {
            for (int i = 0; i < Injuries.Count; i++) if (Injuries[i].Type == type) return true;
            return false;
        }
    }

    public sealed class SurvivalState
    {
        public float Hunger;
        public float Thirst;
        public float Fatigue;
        public float Sleepiness;
        public float Stress;
        public float Fear;
        public float Pain;
        public float BodyTemperature = 36.8f;
        public float Hygiene;
        public float Fitness = 65f;
        public float MentalHealth = 80f;
        public float WeightKg = 76f;
        public float MuscleKg = 31f;
        public float BodyFatPercent = 19f;
        public float CaloriesConsumed;
        public float CaloriesBurned;
        public float CalorieBalance;
        public float Stamina = 100f;
        public float Wetness;
        public bool IsSleeping;
        public float Nausea;
        public float FoodPoisoningHours;
        public float PainkillerHours;
        public float AntibioticHours;
        public float LastMealHours;
        public float LastDrinkHours;
        public float LastSleepHours;
    }

    public sealed class SkillSet
    {
        public int[] Levels = new int[14];
        public float[] Xp = new float[14];

        public int Level(SkillType skill)
        {
            int idx = (int)skill;
            return idx >= 0 && idx < Levels.Length ? Levels[idx] : 0;
        }

        public float Experience(SkillType skill)
        {
            int idx = (int)skill;
            return idx >= 0 && idx < Xp.Length ? Xp[idx] : 0f;
        }
    }

    /// <summary>Complete mutable state shared by the player and autonomous survivors.</summary>
    public sealed class CharacterState
    {
        public string Name = "Survivor";
        public ProfessionType Profession = ProfessionType.Unemployed;
        public List<TraitType> Traits = new List<TraitType>();
        public float X;
        public float Y;
        public float FacingX;
        public float FacingY = 1f;
        public bool IsRunning;
        public bool IsSprinting;
        public bool IsSneaking;
        public bool IsInVehicle;
        public int VehicleId = -1;
        public Inventory Inventory = new Inventory();
        public Equipment Equipment = new Equipment();
        public SurvivalState Survival = new SurvivalState();
        public SkillSet Skills = new SkillSet();
        public List<BodyPartState> Body = new List<BodyPartState>();
        public bool IsDead;
        public DeathCause DeathCause = DeathCause.None;
        public bool IsInfected;
        public float InfectionTimeHours;
        public float InfectionTotalHours = 60f;
        public float InfectionIncubationRemaining;
        public float InfectionTerminalRemaining;
        public bool InfectionSymptomatic;
        public bool InfectionStageWarned;
        public float InfectionFever;
        public int NextInjuryId = 1;
        public float AttackCooldown;
        public float ActionCooldown;
        public float NoiseTimer;
        public float StepTimer;
        public float AnimTime;
        public string Animation = "idle";
        public float ExposureCooldown;
        public float LastVehicleDamageTime = -999f;
        public bool FlashlightOn;

        public bool HasTrait(TraitType trait)
        {
            return Traits != null && Traits.Contains(trait);
        }

        public int TileX => (int)Math.Floor(X / ProjectZConstants.TileSize);
        public int TileY => (int)Math.Floor(Y / ProjectZConstants.TileSize);

        public BodyPartState GetBodyPart(BodyPart part)
        {
            if (Body == null || Body.Count == 0) BuildBody();
            int idx = (int)part;
            return idx >= 0 && idx < Body.Count ? Body[idx] : Body[0];
        }

        public void BuildBody()
        {
            Body = new List<BodyPartState>();
            for (int i = 0; i < 11; i++)
            {
                BodyPart part = (BodyPart)i;
                BodyPartState state = new BodyPartState { Part = part };
                switch (part)
                {
                    case BodyPart.Head: state.MaxHp = 70f; break;
                    case BodyPart.Neck: state.MaxHp = 60f; break;
                    case BodyPart.Torso: state.MaxHp = 120f; break;
                    case BodyPart.LeftArm:
                    case BodyPart.RightArm: state.MaxHp = 80f; break;
                    case BodyPart.LeftHand:
                    case BodyPart.RightHand: state.MaxHp = 55f; break;
                    case BodyPart.LeftLeg:
                    case BodyPart.RightLeg: state.MaxHp = 90f; break;
                    default: state.MaxHp = 60f; break;
                }
                state.Hp = state.MaxHp;
                Body.Add(state);
            }
        }

        public void EnsureBody()
        {
            if (Body == null || Body.Count != 11) BuildBody();
        }
    }
}
