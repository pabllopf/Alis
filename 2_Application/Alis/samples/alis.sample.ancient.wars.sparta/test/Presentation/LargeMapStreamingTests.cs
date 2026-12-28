//  --------------------------------------------------------------------------
//  File:LargeMapStreamingTests.cs
//  Alis Sample RTS - large-map graphics streaming and logic preservation tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using System.Numerics;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>
    ///     Guards large-map support: only the chunks and world views near the camera are active
    ///     at the graphics layer, while the simulation, resources and orders of the whole map
    ///     remain alive.
    /// </summary>
    public class LargeMapStreamingTests
    {
        /// <summary>
        /// Larges the mission
        /// </summary>
        /// <returns>The mission</returns>
        private static MissionDef LargeMission()
        {
            MissionDef mission = TestWorld.FlatMission(160, 112);
            for (int row = 60; row <= 62; row++)
            {
                char[] tiles = mission.Map.Tiles[row].ToCharArray();
                for (int col = 110; col <= 126; col++)
                {
                    tiles[col] = '~';
                }

                mission.Map.Tiles[row] = new string(tiles);
            }

            mission.Nodes.Add(new NodeDef { Kind = "wood", Col = 4, Row = 12, Amount = 70 });
            mission.Nodes.Add(new NodeDef { Kind = "wood", Col = 140, Row = 90, Amount = 70 });
            return mission;
        }

        /// <summary>Large maps stream terrain, shoreline, nodes and units with the camera while logic stays active.</summary>
        [Fact]
        public void ViewSync_ShouldStreamLargeMapGraphicsAndKeepWholeSimulationActive()
        {
            SimWorld world = TestWorld.Create(LargeMission());
            Unit near = TestWorld.AddUnit(world, "hoplite", 0, 6.5f, 8.5f);
            Unit nearWorker = TestWorld.AddUnit(world, "helot", 0, 8.5f, 9.5f);
            Unit far = TestWorld.AddUnit(world, "hoplite", 0, 140.5f, 94.5f);
            world.VisibilityFor(0).Reveal(new Vector2(5f, 13f), 6f);
            world.VisibilityFor(0).Reveal(new Vector2(141f, 91f), 8f);

            Context context = new Context();
            Scene scene = new Scene();
            ViewSync views = new ViewSync(context, scene, world.Db);
            views.SetViewBounds(0f, 0f, 20f, 16f);
            views.Bind(world, world.Map.Height);
            views.Sync(0.016f);

            Assert.True(views.ViewStreamingEnabled);
            Assert.Equal(20 * 14, views.TotalTerrainChunkCount);
            Assert.InRange(views.ActiveTerrainChunkCount, 1, 24);
            Assert.True(views.ActiveTerrainChunkCount < views.TotalTerrainChunkCount);
            Assert.Equal(2, views.UnitViewCount);
            Assert.Equal(1, views.NodeViewCount);
            Assert.Equal(0, views.WaterViewCount);

            string hashBeforeOrders = SimHash.ComputeHex(world);
            world.Enqueue(new MoveCommand
            {
                PlayerId = 0,
                UnitIds = new[] { far.Id },
                Destination = new Vector2(134.5f, 94.5f)
            });
            TestWorld.Run(world, 1.5f);
            Assert.True(Vector2.Distance(far.Pos, new Vector2(140.5f, 94.5f)) > 1.0f,
                "Off-screen units must keep simulating while their graphics are culled.");
            Assert.NotEqual(hashBeforeOrders, SimHash.ComputeHex(world));
            Assert.Equal(2, views.UnitViewCount);
            int activationsBefore = views.TerrainChunkActivations;
            int deactivationsBefore = views.TerrainChunkDeactivations;

            views.SetViewBounds(118f, 76f, 152f, 98f);
            views.Sync(0.016f);

            Assert.True(views.TerrainChunkActivations > activationsBefore);
            Assert.True(views.TerrainChunkDeactivations >= deactivationsBefore);
            Assert.InRange(views.ActiveTerrainChunkCount, 1, 42);
            Assert.True(views.ActiveTerrainChunkCount < views.TotalTerrainChunkCount);
            Assert.InRange(views.UnitViewCount, 1, 3);
            Assert.Equal(1, views.NodeViewCount);
            Assert.Equal(3, world.Units.Count(u => !u.IsDead));
            Assert.Contains(world.Nodes, n => n.Col == 140 && n.Row == 90 && !n.Depleted);
            Assert.Contains(world.Nodes, n => n.Col == 4 && n.Row == 12 && !n.Depleted);
            Assert.True(!near.IsDead && !nearWorker.IsDead);
            Assert.Equal(world.MissionDef.Map.Width, world.Map.Width);

            views.SetViewBounds(106f, 56f, 130f, 68f);
            views.Sync(0.016f);
            Assert.True(views.WaterViewCount > 0, "Shoreline overlays should activate when the view reaches the lake.");
            Assert.True(views.NodeViewCount <= 1);

            views.ClearViewBounds();
            views.Sync(0.016f);
            Assert.Equal(views.TotalTerrainChunkCount, views.ActiveTerrainChunkCount);
            Assert.Equal(3, views.UnitViewCount);
            views.ClearAll();
            Assert.Equal(0, views.ActiveTerrainChunkCount);
            Assert.Equal(0, views.WaterViewCount);
        }

        /// <summary>Panning across a huge map keeps retired chunk textures bounded and releases old ones.</summary>
        [Fact]
        public void ViewSync_ShouldBoundInactiveTerrainTexturesWhilePanningLargeMaps()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(160, 112));
            Context context = new Context();
            Scene scene = new Scene();
            ViewSync views = new ViewSync(context, scene, world.Db)
            {
                MaxInactiveTerrainTextures = 4
            };
            views.SetViewBounds(0f, 0f, 16f, 16f);
            views.Bind(world, world.Map.Height);
            views.Sync(0.016f);

            for (int step = 0; step < 6; step++)
            {
                float x = step * 24f;
                views.SetViewBounds(x, step * 12f, x + 16f, step * 12f + 16f);
                views.Sync(0.016f);
                Assert.True(views.InactiveTerrainTextureCount <= 4);
            }

            Assert.True(views.TerrainChunkActivations > 0);
            Assert.True(views.TerrainChunkDeactivations > 0);
            Assert.True(views.TerrainTextureEvictions > 0);
            views.ClearAll();
        }
    }
}
