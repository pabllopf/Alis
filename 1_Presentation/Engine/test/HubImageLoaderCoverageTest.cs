// --------------------------------------------------------------------------
//  File:ImageLoaderCoverageTest.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.IO;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Tests for the hub image loader cache surface.
    /// </summary>
    public class ImageLoaderCoverageTest
    {
        /// <summary>
        ///     Tests that loading an unknown resource propagates the missing-resource failure.
        /// </summary>
        [Fact]
        public void LoadTextureFromFile_WhenResourceMissing_ShouldThrow()
        {
            Assert.ThrowsAny<Exception>(() =>
                ImageLoader.LoadTextureFromFile("alis-missing-resource-" + Guid.NewGuid().ToString("N") + ".png"));
        }

        /// <summary>
        ///     Tests that releasing and clearing unknown cached textures is safe.
        /// </summary>
        [Fact]
        public void ReleaseAndClear_WithEmptyCache_ShouldNotThrow()
        {
            ImageLoader.ReleaseTexture("alis-missing-resource.png");

            Exception exception = Record.Exception(() => ImageLoader.ClearUnused(TimeSpan.Zero));

            Assert.Null(exception);
        }
    }
}
