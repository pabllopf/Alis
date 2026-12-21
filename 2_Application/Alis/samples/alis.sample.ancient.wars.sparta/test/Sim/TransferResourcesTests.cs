//  --------------------------------------------------------------------------
//  File:TransferResourcesTests.cs
//  Alis Sample RTS - tests for diplomacy resource transfers
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests TransferCommand validation and resource movement.</summary>
    public class TransferResourcesTests
    {
        /// <summary>A valid transfer moves resources from sender to recipient.</summary>
        [Fact]
        public void ShouldTransferResourcesBetweenPlayers()
        {
            SimWorld world = TestWorld.Create();
            PlayerState human = world.Player(0);
            PlayerState enemy = world.Player(1);
            human.Gold = 500f;
            human.Wood = 400f;
            human.Food = 300f;
            enemy.Gold = 100f;
            enemy.Wood = 80f;
            enemy.Food = 60f;
            world.Enqueue(new TransferCommand { PlayerId = 0, TargetPlayerId = 1, Gold = 100, Wood = 40, Food = 30 });
            world.Step();

            Assert.Equal(400f, human.Gold, 3);
            Assert.Equal(360f, human.Wood, 3);
            Assert.Equal(270f, human.Food, 3);
            Assert.Equal(200f, enemy.Gold, 3);
            Assert.Equal(120f, enemy.Wood, 3);
            Assert.Equal(90f, enemy.Food, 3);
        }

        /// <summary>Invalid or unaffordable transfers leave both players unchanged.</summary>
        [Fact]
        public void ShouldIgnoreInvalidOrUnaffordableTransfers()
        {
            SimWorld world = TestWorld.Create();
            PlayerState human = world.Player(0);
            PlayerState enemy = world.Player(1);
            human.Gold = 50f;
            enemy.Gold = 20f;
            world.Enqueue(new TransferCommand { PlayerId = 0, TargetPlayerId = 1, Gold = 100 });
            world.Enqueue(new TransferCommand { PlayerId = 0, TargetPlayerId = 0, Gold = 5 });
            world.Enqueue(new TransferCommand { PlayerId = 0, TargetPlayerId = 99, Gold = 5 });
            world.Enqueue(new TransferCommand { PlayerId = 0, TargetPlayerId = 1, Gold = 0, Wood = 0, Food = 0 });
            world.Step();

            Assert.Equal(50f, human.Gold, 3);
            Assert.Equal(20f, enemy.Gold, 3);
        }
    }
}
