namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>The current high level order of a unit.</summary>
    public enum UnitOrder
    {
        /// <summary>
        /// The none unit order
        /// </summary>
        None,
        /// <summary>
        /// The move unit order
        /// </summary>
        Move,
        /// <summary>
        /// The attack move unit order
        /// </summary>
        AttackMove,
        /// <summary>
        /// The attack unit order
        /// </summary>
        Attack,
        /// <summary>
        /// The gather unit order
        /// </summary>
        Gather,
        /// <summary>
        /// The build unit order
        /// </summary>
        Build,
        /// <summary>
        /// The salvage unit order
        /// </summary>
        Salvage,
        /// <summary>
        /// The work unit order
        /// </summary>
        Work,
        /// <summary>Worker repairs a damaged building.</summary>
        Repair,
        /// <summary>Worker hunts animals for food.</summary>
        Hunt,
        /// <summary>Unit patrols between its current position and a destination.</summary>
        Patrol,
        /// <summary>Worker walks to a siege machine to serve as its crew.</summary>
        Crew
    }
}