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
        /// <summary>
        /// The empty
        /// </summary>
        public string ItemId = string.Empty;
        /// <summary>
        /// The quantity
        /// </summary>
        public int Quantity = 1;
        /// <summary>Durability/freshness style condition in 0..1 for tools, weapons and cooked food.</summary>
        public float Condition = 1f;
        /// <summary>Food freshness in 0..1; 1 is fresh and 0 is rotten. Non-food items keep 1.</summary>
        public float Freshness = 1f;
        /// <summary>Remaining hours before food becomes rotten, or -1 for non-perishables.</summary>
        public float SpoilHoursRemaining = -1f;
        /// <summary>
        /// The ammo in mag
        /// </summary>
        public int AmmoInMag;

        /// <summary>
        /// Initializes a new instance of the <see cref="ItemStack"/> class
        /// </summary>
        public ItemStack() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="ItemStack"/> class
        /// </summary>
        /// <param name="itemId">The item id</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="condition">The condition</param>
        public ItemStack(string itemId, int quantity = 1, float condition = 1f)
        {
            ItemId = itemId;
            Quantity = Math.Max(1, quantity);
            Condition = Math.Max(0f, Math.Min(1f, condition));
            Freshness = 1f;
        }

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The item stack</returns>
        public ItemStack Clone()
        {
            return new ItemStack
            {
                ItemId = ItemId, Quantity = Quantity, Condition = Condition, Freshness = Freshness,
                SpoilHoursRemaining = SpoilHoursRemaining, AmmoInMag = AmmoInMag
            };
        }
    }

    /// <summary>
    /// The inventory class
    /// </summary>
    public sealed class Inventory
    {
        /// <summary>
        /// The item stack
        /// </summary>
        public List<ItemStack> Items = new List<ItemStack>();
    }

    /// <summary>
    /// The equipment class
    /// </summary>
    public sealed class Equipment
    {
        /// <summary>
        /// The weapon
        /// </summary>
        public ItemStack Weapon;
        /// <summary>
        /// The bag
        /// </summary>
        public ItemStack Bag;
        /// <summary>
        /// The body
        /// </summary>
        public ItemStack Body;
        /// <summary>
        /// The feet
        /// </summary>
        public ItemStack Feet;
        /// <summary>
        /// The head
        /// </summary>
        public ItemStack Head;
        /// <summary>
        /// The light
        /// </summary>
        public ItemStack Light;

        /// <summary>
        /// Alls this instance
        /// </summary>
        /// <returns>An enumerable of item stack</returns>
        public IEnumerable<ItemStack> All()
        {
            if (Weapon != null) yield return Weapon;
            if (Bag != null) yield return Bag;
            if (Body != null) yield return Body;
            if (Feet != null) yield return Feet;
            if (Head != null) yield return Head;
            if (Light != null) yield return Light;
        }

        /// <summary>
        /// Gets the slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The item stack</returns>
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

        /// <summary>
        /// Sets the slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <param name="stack">The stack</param>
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

    /// <summary>
    /// The injury class
    /// </summary>
    public sealed class Injury
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The type
        /// </summary>
        public InjuryType Type;
        /// <summary>
        /// The severity
        /// </summary>
        public float Severity = 0.4f;
        /// <summary>
        /// The bleeding rate
        /// </summary>
        public float BleedingRate;
        /// <summary>
        /// The bandaged
        /// </summary>
        public bool Bandaged;
        /// <summary>
        /// The disinfected
        /// </summary>
        public bool Disinfected;
        /// <summary>
        /// The splinted
        /// </summary>
        public bool Splinted;
        /// <summary>
        /// The sutured
        /// </summary>
        public bool Sutured;
        /// <summary>
        /// The age hours
        /// </summary>
        public float AgeHours;
        /// <summary>
        /// The infection risk
        /// </summary>
        public float InfectionRisk;
        /// <summary>
        /// The wound infected
        /// </summary>
        public bool WoundInfected;
        /// <summary>
        /// The heal progress
        /// </summary>
        public float HealProgress;
        /// <summary>
        /// The treated
        /// </summary>
        public bool Treated;
    }

    /// <summary>
    /// The body part state class
    /// </summary>
    public sealed class BodyPartState
    {
        /// <summary>
        /// The part
        /// </summary>
        public BodyPart Part;
        /// <summary>
        /// The hp
        /// </summary>
        public float Hp = 100f;
        /// <summary>
        /// The max hp
        /// </summary>
        public float MaxHp = 100f;
        /// <summary>
        /// The injury
        /// </summary>
        public List<Injury> Injuries = new List<Injury>();

        /// <summary>
        /// Hases the type using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The bool</returns>
        public bool HasType(InjuryType type)
        {
            for (int i = 0; i < Injuries.Count; i++) if (Injuries[i].Type == type) return true;
            return false;
        }
    }

    /// <summary>
    /// The survival state class
    /// </summary>
    public sealed class SurvivalState
    {
        /// <summary>
        /// The hunger
        /// </summary>
        public float Hunger;
        /// <summary>
        /// The thirst
        /// </summary>
        public float Thirst;
        /// <summary>
        /// The fatigue
        /// </summary>
        public float Fatigue;
        /// <summary>
        /// The sleepiness
        /// </summary>
        public float Sleepiness;
        /// <summary>
        /// The stress
        /// </summary>
        public float Stress;
        /// <summary>
        /// The fear
        /// </summary>
        public float Fear;
        /// <summary>
        /// The pain
        /// </summary>
        public float Pain;
        /// <summary>
        /// The body temperature
        /// </summary>
        public float BodyTemperature = 36.8f;
        /// <summary>
        /// The hygiene
        /// </summary>
        public float Hygiene;
        /// <summary>
        /// The fitness
        /// </summary>
        public float Fitness = 65f;
        /// <summary>
        /// The mental health
        /// </summary>
        public float MentalHealth = 80f;
        /// <summary>
        /// The weight kg
        /// </summary>
        public float WeightKg = 76f;
        /// <summary>
        /// The muscle kg
        /// </summary>
        public float MuscleKg = 31f;
        /// <summary>
        /// The body fat percent
        /// </summary>
        public float BodyFatPercent = 19f;
        /// <summary>
        /// The calories consumed
        /// </summary>
        public float CaloriesConsumed;
        /// <summary>
        /// The calories burned
        /// </summary>
        public float CaloriesBurned;
        /// <summary>
        /// The calorie balance
        /// </summary>
        public float CalorieBalance;
        /// <summary>
        /// The stamina
        /// </summary>
        public float Stamina = 100f;
        /// <summary>
        /// The wetness
        /// </summary>
        public float Wetness;
        /// <summary>
        /// The is sleeping
        /// </summary>
        public bool IsSleeping;
        /// <summary>
        /// The nausea
        /// </summary>
        public float Nausea;
        /// <summary>
        /// The food poisoning hours
        /// </summary>
        public float FoodPoisoningHours;
        /// <summary>
        /// The painkiller hours
        /// </summary>
        public float PainkillerHours;
        /// <summary>
        /// The antibiotic hours
        /// </summary>
        public float AntibioticHours;
        /// <summary>
        /// The last meal hours
        /// </summary>
        public float LastMealHours;
        /// <summary>
        /// The last drink hours
        /// </summary>
        public float LastDrinkHours;
        /// <summary>
        /// The last sleep hours
        /// </summary>
        public float LastSleepHours;
    }

    /// <summary>
    /// The skill set class
    /// </summary>
    public sealed class SkillSet
    {
        /// <summary>
        /// The levels
        /// </summary>
        public int[] Levels = new int[14];
        /// <summary>
        /// The xp
        /// </summary>
        public float[] Xp = new float[14];

        /// <summary>
        /// Levels the skill
        /// </summary>
        /// <param name="skill">The skill</param>
        /// <returns>The int</returns>
        public int Level(SkillType skill)
        {
            int idx = (int)skill;
            return idx >= 0 && idx < Levels.Length ? Levels[idx] : 0;
        }

        /// <summary>
        /// Experiences the skill
        /// </summary>
        /// <param name="skill">The skill</param>
        /// <returns>The float</returns>
        public float Experience(SkillType skill)
        {
            int idx = (int)skill;
            return idx >= 0 && idx < Xp.Length ? Xp[idx] : 0f;
        }
    }

    /// <summary>Complete mutable state shared by the player and autonomous survivors.</summary>
    public sealed class CharacterState
    {
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "Survivor";
        /// <summary>
        /// The unemployed
        /// </summary>
        public ProfessionType Profession = ProfessionType.Unemployed;
        /// <summary>
        /// The trait type
        /// </summary>
        public List<TraitType> Traits = new List<TraitType>();
        /// <summary>
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// The facing
        /// </summary>
        public float FacingX;
        /// <summary>
        /// The facing
        /// </summary>
        public float FacingY = 1f;
        /// <summary>
        /// The is running
        /// </summary>
        public bool IsRunning;
        /// <summary>
        /// The is sprinting
        /// </summary>
        public bool IsSprinting;
        /// <summary>
        /// The is sneaking
        /// </summary>
        public bool IsSneaking;
        /// <summary>
        /// The is in vehicle
        /// </summary>
        public bool IsInVehicle;
        /// <summary>
        /// The vehicle id
        /// </summary>
        public int VehicleId = -1;
        /// <summary>
        /// The inventory
        /// </summary>
        public Inventory Inventory = new Inventory();
        /// <summary>
        /// The equipment
        /// </summary>
        public Equipment Equipment = new Equipment();
        /// <summary>
        /// The survival state
        /// </summary>
        public SurvivalState Survival = new SurvivalState();
        /// <summary>
        /// The skill set
        /// </summary>
        public SkillSet Skills = new SkillSet();
        /// <summary>
        /// The body part state
        /// </summary>
        public List<BodyPartState> Body = new List<BodyPartState>();
        /// <summary>
        /// The is dead
        /// </summary>
        public bool IsDead;
        /// <summary>
        /// The none
        /// </summary>
        public DeathCause DeathCause = DeathCause.None;
        /// <summary>
        /// The is infected
        /// </summary>
        public bool IsInfected;
        /// <summary>
        /// The infection time hours
        /// </summary>
        public float InfectionTimeHours;
        /// <summary>
        /// The infection total hours
        /// </summary>
        public float InfectionTotalHours = 60f;
        /// <summary>
        /// The infection incubation remaining
        /// </summary>
        public float InfectionIncubationRemaining;
        /// <summary>
        /// The infection terminal remaining
        /// </summary>
        public float InfectionTerminalRemaining;
        /// <summary>
        /// The infection symptomatic
        /// </summary>
        public bool InfectionSymptomatic;
        /// <summary>
        /// The infection stage warned
        /// </summary>
        public bool InfectionStageWarned;
        /// <summary>
        /// The infection fever
        /// </summary>
        public float InfectionFever;
        /// <summary>
        /// The next injury id
        /// </summary>
        public int NextInjuryId = 1;
        /// <summary>
        /// The attack cooldown
        /// </summary>
        public float AttackCooldown;
        /// <summary>
        /// The action cooldown
        /// </summary>
        public float ActionCooldown;
        /// <summary>
        /// The noise timer
        /// </summary>
        public float NoiseTimer;
        /// <summary>
        /// The step timer
        /// </summary>
        public float StepTimer;
        /// <summary>
        /// The anim time
        /// </summary>
        public float AnimTime;
        /// <summary>
        /// The animation
        /// </summary>
        public string Animation = "idle";
        /// <summary>
        /// The exposure cooldown
        /// </summary>
        public float ExposureCooldown;
        /// <summary>
        /// The last vehicle damage time
        /// </summary>
        public float LastVehicleDamageTime = -999f;
        /// <summary>
        /// The flashlight on
        /// </summary>
        public bool FlashlightOn;

        /// <summary>
        /// Hases the trait using the specified trait
        /// </summary>
        /// <param name="trait">The trait</param>
        /// <returns>The bool</returns>
        public bool HasTrait(TraitType trait)
        {
            return Traits != null && Traits.Contains(trait);
        }

        /// <summary>
        /// Gets the value of the tile x
        /// </summary>
        public int TileX => (int)Math.Floor(X / ProjectZConstants.TileSize);
        /// <summary>
        /// Gets the value of the tile y
        /// </summary>
        public int TileY => (int)Math.Floor(Y / ProjectZConstants.TileSize);

        /// <summary>
        /// Gets the body part using the specified part
        /// </summary>
        /// <param name="part">The part</param>
        /// <returns>The body part state</returns>
        public BodyPartState GetBodyPart(BodyPart part)
        {
            if (Body == null || Body.Count == 0) BuildBody();
            int idx = (int)part;
            return idx >= 0 && idx < Body.Count ? Body[idx] : Body[0];
        }

        /// <summary>
        /// Builds the body
        /// </summary>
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

        /// <summary>
        /// Ensures the body
        /// </summary>
        public void EnsureBody()
        {
            if (Body == null || Body.Count != 11) BuildBody();
        }
    }
}
