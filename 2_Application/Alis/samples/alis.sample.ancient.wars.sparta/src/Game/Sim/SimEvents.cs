//  --------------------------------------------------------------------------
//  File:SimEvents.cs
//  Alis Sample RTS - simulation output events consumed by presentation and missions
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Base class of every event emitted by the simulation.</summary>
    public abstract class SimEvent
    {
    }

    /// <summary>A unit entered the world.</summary>
    public sealed class UnitSpawnedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the unit id
        /// </summary>
        public int UnitId { get; set; }
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the owner id
        /// </summary>
        public int OwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the pos
        /// </summary>
        public Vector2 Pos { get; set; }
        /// <summary>
        /// Gets or sets the value of the from queue
        /// </summary>
        public bool FromQueue { get; set; }
    }

    /// <summary>A unit died and left a corpse.</summary>
    public sealed class UnitDiedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the unit id
        /// </summary>
        public int UnitId { get; set; }
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the owner id
        /// </summary>
        public int OwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the pos
        /// </summary>
        public Vector2 Pos { get; set; }
        /// <summary>
        /// Gets or sets the value of the was hero
        /// </summary>
        public bool WasHero { get; set; }
    }

    /// <summary>A building was placed on the map (complete or under construction).</summary>
    public sealed class BuildingPlacedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the owner id
        /// </summary>
        public int OwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the col
        /// </summary>
        public int Col { get; set; }
        /// <summary>
        /// Gets or sets the value of the row
        /// </summary>
        public int Row { get; set; }
        /// <summary>
        /// Gets or sets the value of the complete
        /// </summary>
        public bool Complete { get; set; }
    }

    /// <summary>A construction site finished and became functional.</summary>
    public sealed class BuildingCompletedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the owner id
        /// </summary>
        public int OwnerId { get; set; }
    }

    /// <summary>A building was destroyed and removed from the map.</summary>
    public sealed class BuildingDestroyedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the building id
        /// </summary>
        public int BuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the def id
        /// </summary>
        public string DefId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the owner id
        /// </summary>
        public int OwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the center
        /// </summary>
        public Vector2 Center { get; set; }
        /// <summary>
        /// Gets or sets the value of the width
        /// </summary>
        public int Width { get; set; }
        /// <summary>
        /// Gets or sets the value of the height
        /// </summary>
        public int Height { get; set; }
    }

    /// <summary>An attack landed (or a projectile was launched) between two entities.</summary>
    public sealed class AttackEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the attacker id
        /// </summary>
        public int AttackerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the attacker owner id
        /// </summary>
        public int AttackerOwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the from
        /// </summary>
        public Vector2 From { get; set; }
        /// <summary>
        /// Gets or sets the value of the to
        /// </summary>
        public Vector2 To { get; set; }
        /// <summary>
        /// Gets or sets the value of the ranged
        /// </summary>
        public bool Ranged { get; set; }
        /// <summary>
        /// Gets or sets the value of the damage
        /// </summary>
        public float Damage { get; set; }
        /// <summary>
        /// Gets or sets the value of the killed
        /// </summary>
        public bool Killed { get; set; }
        /// <summary>
        /// Gets or sets the value of the target is building
        /// </summary>
        public bool TargetIsBuilding { get; set; }
        /// <summary>
        /// Gets or sets the value of the target is hero
        /// </summary>
        public bool TargetIsHero { get; set; }
        /// <summary>
        /// Gets or sets the value of the target id
        /// </summary>
        public int TargetId { get; set; }
        /// <summary>
        /// Gets or sets the value of the damage type
        /// </summary>
        public string DamageType { get; set; } = string.Empty;
    }

    /// <summary>A corpse appeared on the battlefield with recoverable equipment.</summary>
    public sealed class CorpseSpawnedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the corpse id
        /// </summary>
        public int CorpseId { get; set; }
        /// <summary>
        /// Gets or sets the value of the pos
        /// </summary>
        public Vector2 Pos { get; set; }
    }

    /// <summary>A corpse disappeared (decayed or was salvaged).</summary>
    public sealed class CorpseRemovedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the corpse id
        /// </summary>
        public int CorpseId { get; set; }
        /// <summary>
        /// Gets or sets the value of the salvaged
        /// </summary>
        public bool Salvaged { get; set; }
        /// <summary>
        /// Gets or sets the value of the by player id
        /// </summary>
        public int ByPlayerId { get; set; }
    }

    /// <summary>Equipment became available for a player.</summary>
    public sealed class EquipmentUnlockedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the player id
        /// </summary>
        public int PlayerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the equipment id
        /// </summary>
        public string EquipmentId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the source
        /// </summary>
        public string Source { get; set; } = string.Empty; // crafted | salvaged | initial
    }

    /// <summary>A technology finished researching.</summary>
    public sealed class TechResearchedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the player id
        /// </summary>
        public int PlayerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the tech id
        /// </summary>
        public string TechId { get; set; } = string.Empty;
    }

    /// <summary>A short message for the HUD alert feed.</summary>
    public sealed class AlertEvent : SimEvent
    {
        /// <summary>Localization key of the message.</summary>
        public string Key { get; set; } = string.Empty;
        /// <summary>Optional format arguments (localized data values and numbers).</summary>
        public object[] Args { get; set; } = System.Array.Empty<object>();
        /// <summary>Resolved message in the active language at read time.</summary>
        public string Text => Alis.Sample.Ancient.Wars.Sparta.Game.Localization.Loc.T(Key, Args);
        /// <summary>
        /// Gets or sets the value of the kind
        /// </summary>
        public AlertKind Kind { get; set; } = AlertKind.Info;
        /// <summary>
        /// Gets or sets the value of the has world position
        /// </summary>
        public bool HasWorldPosition { get; set; }
        /// <summary>
        /// Gets or sets the value of the world position
        /// </summary>
        public Vector2 WorldPosition { get; set; }
    }

    /// <summary>A timed status was applied to a unit by an ability or attack.</summary>
    public sealed class StatusAppliedEvent : SimEvent
    {
        /// <summary>Affected unit id.</summary>
        public int UnitId { get; set; }
        /// <summary>Status kind applied.</summary>
        public StatusKind Kind { get; set; }
        /// <summary>Duration in seconds.</summary>
        public float Duration { get; set; }
        /// <summary>Magnitude of the status.</summary>
        public float Magnitude { get; set; }
        /// <summary>Owner of the source unit.</summary>
        public int SourceOwnerId { get; set; }
    }

    /// <summary>An area damage or support ability resolved around a centre.</summary>
    public sealed class AreaDamageEvent : SimEvent
    {
        /// <summary>Caster unit id.</summary>
        public int CasterId { get; set; }
        /// <summary>Centre of the effect in simulation coordinates.</summary>
        public Vector2 Center { get; set; }
        /// <summary>Effect radius in tiles.</summary>
        public float Radius { get; set; }
        /// <summary>Raw damage or magnitude of the effect.</summary>
        public float Damage { get; set; }
        /// <summary>Number of targets affected.</summary>
        public int AffectedCount { get; set; }
    }

    /// <summary>The enemy AI launched an attack wave.</summary>
    public sealed class WaveEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the size
        /// </summary>
        public int Size { get; set; }
        /// <summary>
        /// Gets or sets the value of the wave number
        /// </summary>
        public int WaveNumber { get; set; }
    }

    /// <summary>An objective changed state.</summary>
    public sealed class ObjectiveEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the objective id
        /// </summary>
        public string ObjectiveId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the state
        /// </summary>
        public ObjectiveState State { get; set; }
        /// <summary>
        /// Gets or sets the value of the text
        /// </summary>
        public string Text { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the primary
        /// </summary>
        public bool Primary { get; set; }
    }

    /// <summary>The mission ended with victory or defeat.</summary>
    public sealed class MissionEndedEvent : SimEvent
    {
        /// <summary>
        /// Gets or sets the value of the victory
        /// </summary>
        public bool Victory { get; set; }

        /// <summary>Localization key describing the reason.</summary>
        public string ReasonKey { get; set; } = string.Empty;

        /// <summary>Resolved reason in the active language.</summary>
        public string Reason => Alis.Sample.Ancient.Wars.Sparta.Game.Localization.Loc.T(ReasonKey);
    }
}
