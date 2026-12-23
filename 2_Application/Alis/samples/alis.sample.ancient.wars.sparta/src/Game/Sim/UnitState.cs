namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>High level state of a unit in the simulation.</summary>
    public enum UnitState
    {
        /// <summary>
        /// The idle unit state
        /// </summary>
        Idle,
        /// <summary>
        /// The moving unit state
        /// </summary>
        Moving,
        /// <summary>
        /// The attacking unit state
        /// </summary>
        Attacking,
        /// <summary>
        /// The gathering unit state
        /// </summary>
        Gathering,
        /// <summary>
        /// The returning unit state
        /// </summary>
        Returning,
        /// <summary>
        /// The building unit state
        /// </summary>
        Building,
        /// <summary>
        /// The working unit state
        /// </summary>
        Working,
        /// <summary>
        /// The salvaging unit state
        /// </summary>
        Salvaging,
        /// <summary>
        /// The dead unit state
        /// </summary>
        Dead,
        /// <summary>
        /// The unit is being retrained and cannot act while remaining attackable
        /// </summary>
        Retraining
    }
}