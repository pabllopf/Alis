//  --------------------------------------------------------------------------
//  File:StorageTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests race-specific storage capacities and resource-aware drop-offs.</summary>
    public class StorageTests
    {
        /// <summary>Lacedaemonian storehouse covers gold/wood and granary covers food separately.</summary>
        [Fact]
        public void ShouldSplitStorageBetweenStorehouseAndGranaryForLacedaemonians()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState player = world.Player(0);

            Assert.Equal(400f, world.GetStorageCap(player, ResourceKind.Gold));
            Assert.Equal(400f, world.GetStorageCap(player, ResourceKind.Wood));
            Assert.Equal(400f, world.GetStorageCap(player, ResourceKind.Food));

            world.SpawnBuilding("storehouse", 0, 10, 4, true);
            Assert.Equal(550f, world.GetStorageCap(player, ResourceKind.Gold));
            Assert.Equal(550f, world.GetStorageCap(player, ResourceKind.Wood));
            Assert.Equal(400f, world.GetStorageCap(player, ResourceKind.Food));

            world.SpawnBuilding("granary", 0, 14, 4, true);
            Assert.Equal(550f, world.GetStorageCap(player, ResourceKind.Gold));
            Assert.Equal(600f, world.GetStorageCap(player, ResourceKind.Food));

            player.Wood = 540f;
            world.AddResource(player, ResourceKind.Wood, 50f, false);
            Assert.Equal(550f, player.Wood, 2);
        }

        /// <summary>Persian and Egyptian gold capacity comes from the main building while wood and food use storehouses.</summary>
        [Fact]
        public void ShouldDependOnMainBuildingForGoldAndStorehousesForWoodAndFood()
        {
            MissionDef persianMission = TestWorld.FlatMission(40, 30);
            persianMission.InitialBuildings.Clear();
            SimWorld persian = TestWorld.Create(persianMission);
            PlayerState persianPlayer = persian.Player(1);
            persian.SpawnBuilding("tachara", 1, 20, 10, true);
            Assert.Equal(600f, persian.GetStorageCap(persianPlayer, ResourceKind.Gold));
            Assert.Equal(200f, persian.GetStorageCap(persianPlayer, ResourceKind.Wood));
            Assert.Equal(200f, persian.GetStorageCap(persianPlayer, ResourceKind.Food));

            persian.SpawnBuilding("persian_wood_storehouse", 1, 20, 15, true);
            persian.SpawnBuilding("persian_food_storehouse", 1, 24, 15, true);
            Assert.Equal(600f, persian.GetStorageCap(persianPlayer, ResourceKind.Gold));
            Assert.Equal(450f, persian.GetStorageCap(persianPlayer, ResourceKind.Wood));
            Assert.Equal(450f, persian.GetStorageCap(persianPlayer, ResourceKind.Food));

            MissionDef egyptianMission = TestWorld.FlatMission(40, 30);
            egyptianMission.InitialBuildings.Clear();
            SimWorld egyptian = TestWorld.Create(egyptianMission);
            PlayerState egyptianPlayer = egyptian.Player(0);
            egyptian.SpawnBuilding("palace_of_the_pharaoh", 0, 10, 8, true);
            egyptian.SpawnBuilding("wood_storage", 0, 10, 13, true);
            egyptian.SpawnBuilding("food_storage", 0, 14, 13, true);
            Assert.Equal(600f, egyptian.GetStorageCap(egyptianPlayer, ResourceKind.Gold));
            Assert.Equal(450f, egyptian.GetStorageCap(egyptianPlayer, ResourceKind.Wood));
            Assert.Equal(450f, egyptian.GetStorageCap(egyptianPlayer, ResourceKind.Food));
        }

        /// <summary>Drop-off lookup chooses a building that accepts the specific resource.</summary>
        [Fact]
        public void ShouldPickDropoffByResourceKind()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState player = world.Player(1);
            Building tachara = world.SpawnBuilding("tachara", 1, 20, 10, true);
            Building woodStore = world.SpawnBuilding("persian_wood_storehouse", 1, 25, 10, true);
            Building foodStore = world.SpawnBuilding("persian_food_storehouse", 1, 28, 10, true);

            Assert.Same(tachara, world.FindNearestDropoff(player, new Vector2(22f, 12f), ResourceKind.Gold));
            Assert.Same(woodStore, world.FindNearestDropoff(player, new Vector2(22f, 12f), ResourceKind.Wood));
            Assert.Same(foodStore, world.FindNearestDropoff(player, new Vector2(22f, 12f), ResourceKind.Food));
        }
    }
}
