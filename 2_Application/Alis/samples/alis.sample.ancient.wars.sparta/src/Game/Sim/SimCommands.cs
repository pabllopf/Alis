//  --------------------------------------------------------------------------
//  File:SimCommands.cs
//  Alis Sample RTS - player and AI commands applied at the start of a tick
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Base class of every command accepted by the simulation.</summary>
    public abstract class SimCommand
    {
        /// <summary>Player issuing the command.</summary>
        public int PlayerId { get; set; }
    }

    /// <summary>Orders units to move or attack-move to a position using a formation.</summary>
    public sealed class MoveCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the destination
        /// </summary>
        public Vector2 Destination { get; set; }
        /// <summary>
        /// Gets or sets the value of the attack move
        /// </summary>
        public bool AttackMove { get; set; }
        /// <summary>
        /// Gets or sets the value of the formation
        /// </summary>
        public Formation Formation { get; set; } = Formation.Line;
        /// <summary>True to append this destination after the current move instead of replacing it.</summary>
        public bool Queue { get; set; }
    }

    /// <summary>Orders units to patrol back and forth between their current position and a destination.</summary>
    public sealed class PatrolCommand : SimCommand
    {
        /// <summary>Unit ids.</summary>
        public int[] UnitIds { get; set; }
        /// <summary>Destination of the patrol leg.</summary>
        public Vector2 Destination { get; set; }
    }

    /// <summary>Orders units to attack a specific entity (unit or building).</summary>
    public sealed class AttackCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the target id
        /// </summary>
        public int TargetId { get; set; }
    }

    /// <summary>Orders units to stop and forget their current order.</summary>
    public sealed class StopCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
    }

    /// <summary>Orders workers to chop a wood node.</summary>
    public sealed class GatherCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the node id
        /// </summary>
        public int NodeId { get; set; }
    }

    /// <summary>Orders workers to help construct (or repair) a building.</summary>
    public sealed class BuildCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
    }

    /// <summary>Orders workers to repair a damaged building with wood.</summary>
    public sealed class RepairCommand : SimCommand
    {
        /// <summary>Worker unit ids.</summary>
        public int[] UnitIds { get; set; }
        /// <summary>Damaged building id.</summary>
        public int BuildingId { get; set; }
    }

    /// <summary>Orders workers to hunt an animal node for food.</summary>
    public sealed class HuntCommand : SimCommand
    {
        /// <summary>Worker unit ids.</summary>
        public int[] UnitIds { get; set; }
        /// <summary>Hunt node id.</summary>
        public int NodeId { get; set; }
    }

    /// <summary>Orders workers to recover equipment from a corpse.</summary>
    public sealed class SalvageCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the corpse id
        /// </summary>
        public int CorpseId { get; set; }
    }

    /// <summary>Assigns workers to the slots of a farm or gold mine.</summary>
    public sealed class AssignWorkerCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
    }

    /// <summary>Places a new building on the grid, deducting its cost.</summary>
    public sealed class PlaceBuildingCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; }
        /// <summary>
        /// Gets or sets the value of the col
        /// </summary>
        public int Col { get; set; }
        /// <summary>
        /// Gets or sets the value of the row
        /// </summary>
        public int Row { get; set; }
    }

    /// <summary>Queues a unit in a production building.</summary>
    public sealed class TrainUnitCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the unit def id
        /// </summary>
        public string UnitDefId { get; set; }

        /// <summary>Optional explicit loadout chosen in the unit designer; null uses the building's default.</summary>
        public Loadout? Loadout { get; set; }
    }

    /// <summary>Queues a technology in a research building.</summary>
    public sealed class ResearchCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the tech id
        /// </summary>
        public string TechId { get; set; }
    }

    /// <summary>Queues the one-time crafting of a piece of equipment.</summary>
    public sealed class CraftCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the equipment id
        /// </summary>
        public string EquipmentId { get; set; }
    }

    /// <summary>Changes an equipment slot (primary, secondary, shield) of the given units.</summary>
    public sealed class EquipCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the slot
        /// </summary>
        public string Slot { get; set; }
        /// <summary>
        /// Gets or sets the value of the equipment id
        /// </summary>
        public string EquipmentId { get; set; }
    }

    /// <summary>Uses the active support ability of a unit (heal, area damage, statuses or summon).</summary>
    public sealed class UseAbilityCommand : SimCommand
    {
        /// <summary>Caster unit id.</summary>
        public int UnitId { get; set; }
    }

    /// <summary>Revives a fallen hero at the player's main building for a cost.</summary>
    public sealed class ReviveHeroCommand : SimCommand
    {
        /// <summary>Hero unit definition id.</summary>
        public string UnitDefId { get; set; } = string.Empty;
    }

    /// <summary>Sells recovered loot stock (single piece or batch) for half its value.</summary>
    public sealed class SellLootCommand : SimCommand
    {
        /// <summary>Equipment id to sell.</summary>
        public string EquipmentId { get; set; } = string.Empty;
        /// <summary>Number of copies to sell (for example 1 or 5).</summary>
        public int Amount { get; set; } = 1;
    }

    /// <summary>Starts the upgrade of a completed building to its improved definition.</summary>
    public sealed class UpgradeBuildingCommand : SimCommand
    {
        /// <summary>Building id to upgrade.</summary>
        public int BuildingId { get; set; }
    }

    /// <summary>Cancels one entry of a production/research/crafting queue and refunds its cost.</summary>
    public sealed class CancelQueueCommand : SimCommand
    {
        /// <summary>Building that owns the queue.</summary>
        public int BuildingId { get; set; }
        /// <summary>Zero-based queue index.</summary>
        public int QueueIndex { get; set; }
    }

    /// <summary>Chooses one of the pending hero skills after leveling up.</summary>
    public sealed class ChooseHeroSkillCommand : SimCommand
    {
        /// <summary>Hero unit id.</summary>
        public int UnitId { get; set; }
        /// <summary>Chosen hero skill id.</summary>
        public string SkillId { get; set; } = string.Empty;
    }

    /// <summary>Cycles the manual weapon preference (auto, primary, secondary) of the given units.</summary>
    public sealed class ToggleWeaponCommand : SimCommand
    {
        /// <summary>Units whose weapon preference is cycled.</summary>
        public int[] UnitIds { get; set; }
    }

    /// <summary>Changes the combat stance of the given units.</summary>
    public sealed class StanceCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the stance
        /// </summary>
        public Stance Stance { get; set; }
    }

    /// <summary>Changes the formation used for subsequent group moves.</summary>
    public sealed class FormationCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit ids
        /// </summary>
        public int[] UnitIds { get; set; }
        /// <summary>
        /// Gets or sets the value of the formation
        /// </summary>
        public Formation Formation { get; set; }
    }

    /// <summary>Triggers the active ability of a hero.</summary>
    public sealed class HeroAbilityCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the unit id
        /// </summary>
        public int UnitId { get; set; }
    }

    /// <summary>Sets the rally point of a production building.</summary>
    public sealed class RallyCommand : SimCommand
    {
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the destination
        /// </summary>
        public Vector2 Destination { get; set; }
    }
}
