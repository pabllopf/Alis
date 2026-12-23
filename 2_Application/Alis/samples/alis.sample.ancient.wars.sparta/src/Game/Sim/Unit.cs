using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>A unit instance living in the simulation.</summary>
    public sealed class Unit
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The owner id
        /// </summary>
        public int OwnerId;
        /// <summary>
        /// The empty
        /// </summary>
        public string DefId = string.Empty;
        /// <summary>
        /// The def
        /// </summary>
        public UnitDef Def;

        /// <summary>Current position in simulation coordinates (X right, Y down, 1 unit = 1 tile).</summary>
        public Vector2 Pos;

        /// <summary>Position at the previous tick, used for render interpolation and facing.</summary>
        public Vector2 PrevPos;

        /// <summary>Facing angle in radians (0 = +X / right).</summary>
        public float Facing;
        /// <summary>Forward angle chosen for the current oriented formation move.</summary>
        public float FormationFacing;
        /// <summary>True while an oriented formation move should turn the unit on arrival.</summary>
        public bool HasFormationFacing;

        /// <summary>
        /// The hp
        /// </summary>
        public float Hp;
        /// <summary>
        /// The max hp
        /// </summary>
        public float MaxHp;
        /// <summary>
        /// The idle
        /// </summary>
        public UnitState State = UnitState.Idle;
        /// <summary>
        /// The none
        /// </summary>
        public UnitOrder Order = UnitOrder.None;
        /// <summary>
        /// The destination
        /// </summary>
        public Vector2 Destination;
        /// <summary>
        /// The target id
        /// </summary>
        public int TargetId = -1;

        // Path-following
        /// <summary>
        /// The path
        /// </summary>
        public List<int> Path;
        /// <summary>
        /// The path index
        /// </summary>
        public int PathIndex;
        /// <summary>
        /// The has path
        /// </summary>
        public bool HasPath;
        /// <summary>
        /// The direct move
        /// </summary>
        public bool DirectMove;
        /// <summary>
        /// The path pending
        /// </summary>
        public bool PathPending;
        /// <summary>
        /// The path target
        /// </summary>
        public Vector2 PathTarget;

        /// <summary>Formation preference used for the next group move.</summary>
        public Formation Formation = Formation.Line;

        // Combat
        /// <summary>
        /// The attack cooldown
        /// </summary>
        public float AttackCooldown;
        /// <summary>
        /// The attack timer
        /// </summary>
        public float AttackTimer;
        /// <summary>
        /// The attack windup
        /// </summary>
        public float AttackWindup; // > 0 briefly after an attack, used for presentation only
        /// <summary>
        /// The acquisition timer
        /// </summary>
        public float AcquisitionTimer;
        /// <summary>
        /// The retaliate timer
        /// </summary>
        public float RetaliateTimer;
        /// <summary>
        /// The last attacker id
        /// </summary>
        public int LastAttackerId = -1;

        // Gathering / building
        /// <summary>
        /// The carry amount
        /// </summary>
        public float CarryAmount;
        /// <summary>
        /// The carry node id
        /// </summary>
        public int CarryNodeId = -1;
        /// <summary>
        /// The return node id
        /// </summary>
        public int ReturnNodeId = -1;
        /// <summary>
        /// The returning cargo
        /// </summary>
        public bool ReturningCargo;
        /// <summary>
        /// The work building id
        /// </summary>
        public int WorkBuildingId = -1;
        /// <summary>
        /// The gather timer
        /// </summary>
        public float GatherTimer;
        /// <summary>
        /// The build timer
        /// </summary>
        public float BuildTimer;

        // Equipment and stances
        /// <summary>
        /// The loadout
        /// </summary>
        public Loadout Loadout;
        /// <summary>True while the unit is undergoing retraining under a new loadout.</summary>
        public bool IsRetraining;
        /// <summary>Seconds left until the active retraining order finishes.</summary>
        public float RetrainRemaining;
        /// <summary>Total duration in seconds of the active retraining order.</summary>
        public float RetrainTotal;
        /// <summary>Loadout that becomes active when retraining completes.</summary>
        public Loadout RetrainLoadout;
        /// <summary>Building where the active retraining order started, or -1.</summary>
        public int RetrainBuildingId = -1;
        /// <summary>Manual weapon choice used in combat (Auto by default).</summary>
        public WeaponPreference WeaponPreference = WeaponPreference.Auto;
        /// <summary>Active timed statuses (poison, burn, blindness, buffs and debuffs).</summary>
        public List<StatusEffect> Statuses = new List<StatusEffect>();
        /// <summary>Destinations queued with Shift+right-click after the current move.</summary>
        public List<Vector2> QueuedMoves = new List<Vector2>();
        /// <summary>
        /// The defensive
        /// </summary>
        public Stance Stance = Stance.Defensive;
        /// <summary>
        /// The anchor
        /// </summary>
        public Vector2 Anchor;
        /// <summary>
        /// The has anchor
        /// </summary>
        public bool HasAnchor;

        // Buffs and abilities
        /// <summary>
        /// The buff damage multiplier
        /// </summary>
        public float BuffDamageMultiplier = 1f;
        /// <summary>
        /// The buff damage until
        /// </summary>
        public float BuffDamageUntil;
        /// <summary>
        /// The ability cooldown left
        /// </summary>
        public float AbilityCooldownLeft;
        /// <summary>
        /// The ability buff until
        /// </summary>
        public float AbilityBuffUntil;
        /// <summary>
        /// The ability buff multiplier
        /// </summary>
        public float AbilityBuffMultiplier = 1f;

        // Hero progression
        /// <summary>
        /// The xp
        /// </summary>
        public float Xp;
        /// <summary>
        /// The level
        /// </summary>
        public int Level = 1;
        /// <summary>Veterancy rank of ordinary warriors (1-3).</summary>
        public int VeteranLevel = 1;
        /// <summary>Accumulated veterancy experience for ordinary warriors.</summary>
        public float VeterancyXp;
        /// <summary>Number of hero skill picks earned by leveling up and not chosen yet.</summary>
        public int PendingSkillPicks;
        /// <summary>Hero skill ids already chosen by this hero.</summary>
        public List<string> LearnedHeroSkills = new List<string>();
        /// <summary>Permanent damage bonus fraction granted by chosen hero skills.</summary>
        public float SkillDamageBonus;
        /// <summary>Command aura damage bonus fraction granted to nearby allies.</summary>
        public float SkillAuraBonus;
        /// <summary>Radius in tiles of the command aura (0 when the hero has none).</summary>
        public float SkillAuraRadius;
        /// <summary>Extra armour fraction granted by learned hero skills.</summary>
        public float SkillArmorBonus;
        /// <summary>Extra tiles added to the hero ability radius by learned skills.</summary>
        public float SkillAbilityRadiusBonus;
        /// <summary>Fractional reduction of the hero ability cooldown granted by learned skills.</summary>
        public float SkillCooldownReduction;
        /// <summary>Extra ability multiplier granted by learned hero skills.</summary>
        public float SkillAbilityPowerBonus;

        // Presentation helpers kept by the simulation for determinism
        /// <summary>
        /// The anim phase
        /// </summary>
        public float AnimPhase;
        /// <summary>
        /// The hit flash
        /// </summary>
        public float HitFlash;
        /// <summary>
        /// The is dead
        /// </summary>
        public bool IsDead;

        /// <summary>Transport unit id carrying this unit, or -1 when on the map.</summary>
        public int BoardedIn = -1;
        /// <summary>Passengers or riders currently carried by this transport, mount or ship.</summary>
        public List<int> Passengers = new List<int>();
        /// <summary>Machine unit id this worker is crewing, or -1 when free.</summary>
        public int CrewOf = -1;
        /// <summary>Wall tower building id sheltering this unit, or -1 when on the map.</summary>
        public int GarrisonBuildingId = -1;
        /// <summary>Workers assigned as operators of this machine.</summary>
        public List<int> CrewUnitIds = new List<int>();
        /// <summary>Distance travelled since the last charge attack, used for charge damage.</summary>
        public float ChargeTravel;

        /// <summary>Number of workers currently operating this machine.</summary>
        public int CrewCount => CrewUnitIds != null ? CrewUnitIds.Count : 0;

        /// <summary>Total crew operators and passenger/animal slots configured for this unit.</summary>
        public int SlotCapacity => Def == null ? 0 : Def.CrewRequired + Def.TransportCapacity;

        /// <summary>Assigned units occupying crew or passenger slots, clamped to the capacity.</summary>
        public int OccupiedSlots => SlotCapacity <= 0
            ? 0
            : Math.Min(SlotCapacity, CrewCount + (Passengers != null ? Passengers.Count : 0));

        /// <summary>Remaining free crew or passenger slots.</summary>
        public int FreeSlots => Math.Max(0, SlotCapacity - OccupiedSlots);

        /// <summary>Occupied fraction of all crew and passenger slots in [0, 1].</summary>
        public float SlotLoadFraction => SlotCapacity > 0 ? OccupiedSlots / (float) SlotCapacity : 0f;

        /// <summary>Occupied fraction of transport/passenger seats only in [0, 1].</summary>
        public float PassengerLoadFraction => Def != null && Def.TransportCapacity > 0 && Passengers != null
            ? Math.Min(1f, Passengers.Count / (float) Def.TransportCapacity)
            : 0f;

        /// <summary>True when this unit displays crew and passenger slot pips.</summary>
        public bool HasSlotIndicator => SlotCapacity > 0;

        /// <summary>True when the unit has the operators or embarked passengers needed to operate.</summary>
        public bool IsCrewed
        {
            get
            {
                if (Def == null || !Def.NeedsCrew || CrewRequiredSatisfied)
                {
                    return true;
                }

                return false;
            }
        }

        /// <summary>Internal helper that counts embarked passengers as crew on ships.</summary>
        private bool CrewRequiredSatisfied
        {
            get
            {
                int crew = CrewCount + (Def.IsNaval && Passengers != null ? Passengers.Count : 0);
                return crew >= Def.CrewRequired;
            }
        }

        /// <summary>True when the unit is sheltered inside a wall tower rather than standing on the map.</summary>
        public bool IsGarrisoned => GarrisonBuildingId >= 0;

        /// <summary>True when the unit can receive orders, move, fight and be targeted.</summary>
        public bool IsActive => !IsDead && !IsRetraining && BoardedIn < 0 && CrewOf < 0 && GarrisonBuildingId < 0 && IsCrewed;

        /// <summary>Current health fraction in [0, 1].</summary>
        public float HealthFraction => MaxHp > 0 ? SimMath.Clamp(Hp / MaxHp, 0f, 1f) : 0f;

        /// <summary>True when the unit is a worker.</summary>
        public bool IsWorker => Def != null && Def.IsWorker;

        /// <summary>True when the unit can fight (anything except workers in MVP).</summary>
        public bool IsCombatant => Def != null && Def.IsMilitary;
    }
}