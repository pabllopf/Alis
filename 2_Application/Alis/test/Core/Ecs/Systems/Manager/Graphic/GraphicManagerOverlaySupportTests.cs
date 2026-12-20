//  --------------------------------------------------------------------------
//  File:GraphicManagerOverlaySupportTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Components;
using Alis.Core.Ecs.Components.Render;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>
    ///     Tests the pure helpers added to <see cref="GraphicManager" /> for the 2D overlay pass:
    ///     depth sorting of sprites and BMP frame capture.
    /// </summary>
    public class GraphicManagerOverlaySupportTests
    {
        /// <summary>Sprites are ordered by ascending depth while equal depths keep their original order.</summary>
        [Fact]
        public void ShouldOrderSpritesByDepthWhenKeepingTiesStable()
        {
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene();
            Context context = new Context();
            GameObject first = scene.Create<Transform, Sprite>(new Transform(), new Sprite(context, "first.bmp", 5));
            GameObject second = scene.Create<Transform, Sprite>(new Transform(), new Sprite(context, "second.bmp", -2));
            GameObject third = scene.Create<Transform, Sprite>(new Transform(), new Sprite(context, "third.bmp", 5));
            GameObject fourth = scene.Create<Transform, Sprite>(new Transform(), new Sprite(context, "fourth.bmp", 0));
            List<GameObject> sprites = new List<GameObject> { first, second, third, fourth };

            GraphicManager.SortSpritesByDepth(sprites);

            Assert.Equal(second, sprites[0]);
            Assert.Equal(fourth, sprites[1]);
            Assert.Equal(first, sprites[2]);
            Assert.Equal(third, sprites[3]);
            Assert.Equal(-2, sprites[0].Get<Sprite>().Depth);
            Assert.Equal(5, sprites[3].Get<Sprite>().Depth);
        }

        /// <summary>Sorting handles empty, single-element and null lists.</summary>
        [Fact]
        public void ShouldHandleEdgeCasesWhenSortingByDepth()
        {
            GraphicManager.SortSpritesByDepth(null);
            List<GameObject> empty = new List<GameObject>();
            GraphicManager.SortSpritesByDepth(empty);
            Assert.Empty(empty);

            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene();
            Context context = new Context();
            GameObject only = scene.Create<Transform, Sprite>(new Transform(), new Sprite(context, "only.bmp", 3));
            List<GameObject> single = new List<GameObject> { only };
            GraphicManager.SortSpritesByDepth(single);
            Assert.Equal(only, single[0]);
        }

        /// <summary>WriteBmp produces a valid bottom-up 32-bit BMP and swaps RGBA to BGRA.</summary>
        [Fact]
        public void ShouldWriteValidBmpFileWhenGivenRgbaPixels()
        {
            string path = Path.Combine(Path.GetTempPath(), "alis-rts-test-" + Guid.NewGuid().ToString("N") + ".bmp");
            try
            {
                byte[] rgba = { 10, 20, 30, 255, 40, 50, 60, 128, 70, 80, 90, 0, 100, 110, 120, 64 };

                GraphicManager.WriteBmp(path, 2, 2, rgba);

                byte[] file = File.ReadAllBytes(path);
                Assert.Equal(54 + 16, file.Length);
                Assert.Equal((byte) 'B', file[0]);
                Assert.Equal((byte) 'M', file[1]);
                Assert.Equal(70, file.Length);
                Assert.Equal(54, BitConverter.ToInt32(file, 10));
                Assert.Equal(40, BitConverter.ToInt32(file, 14));
                Assert.Equal(2, BitConverter.ToInt32(file, 18));
                Assert.Equal(2, BitConverter.ToInt32(file, 22));
                Assert.Equal(32, BitConverter.ToInt16(file, 28));
                // First pixel in the file (bottom-left) is the first RGBA sample written as BGRA.
                Assert.Equal(30, file[54]);
                Assert.Equal(20, file[55]);
                Assert.Equal(10, file[56]);
                Assert.Equal(255, file[57]);
                // Fourth pixel keeps its alpha and swaps red/blue.
                Assert.Equal(120, file[66]);
                Assert.Equal(110, file[67]);
                Assert.Equal(100, file[68]);
                Assert.Equal(64, file[69]);
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }
}
