namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Reason why a building cannot be placed on the map grid.</summary>
    public enum PlacementError
    {
        /// <summary>The area can be built on.</summary>
        None,

        /// <summary>The footprint leaves the map.</summary>
        OutOfBounds,

        /// <summary>Some cell is water or rock.</summary>
        BlockedTerrain,

        /// <summary>Some cell already belongs to another building.</summary>
        Occupied,

        /// <summary>Some cell holds a wood tree or a non-allowed gold deposit.</summary>
        ResourcesOnTerrain
    }
}