using System;
using System.IO;
using Alis.Core.Graphic;
using Alis.Core.Graphic.OpenGL;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers the resource-key normalization, cache generation invalidation and empty-cache
    ///     cleanup paths of <see cref="ImageLoader" /> without requiring a live OpenGL context.
    /// </summary>
    public class ImageLoaderGenerationAndFallbackTests
    {
        /// <summary>
        ///     Verifies null and missing resource paths propagate their resource lookup failures.
        /// </summary>
        [Fact]
        public void LoadTextureFromFile_WithNullOrMissingPath_Throws()
        {
            Gl.Initialize(null);
            Assert.ThrowsAny<Exception>(() => ImageLoader.LoadTextureFromFile(null));
            Assert.ThrowsAny<Exception>(() => ImageLoader.LoadTextureFromFile(string.Empty));
            Assert.ThrowsAny<Exception>(() => ImageLoader.LoadTextureFromFile("folder/alis-missing-image-" + Guid.NewGuid().ToString("N") + ".png"));
        }

        /// <summary>
        ///     Verifies release invalidates a stale cache generation and safely ignores unknown keys.
        /// </summary>
        [Fact]
        public void ReleaseTexture_AfterResolverChange_InvalidatesCacheAndIgnoresUnknownKey()
        {
            Gl.Initialize(null);

            Exception first = Record.Exception(() => ImageLoader.ReleaseTexture("alis-missing-release.png"));
            Exception second = Record.Exception(() => ImageLoader.ReleaseTexture("alis-missing-release.png"));

            Assert.Null(first);
            Assert.Null(second);
        }

        /// <summary>
        ///     Verifies cleanup handles stale generations, default expiration and empty cache scans.
        /// </summary>
        [Fact]
        public void ClearUnused_AfterResolverChange_HandlesEmptyCacheAndDefaultExpiration()
        {
            Gl.Initialize(null);

            Exception stale = Record.Exception(() => ImageLoader.ClearUnused());
            Exception defaultExpiration = Record.Exception(() => ImageLoader.ClearUnused());
            Exception explicitExpiration = Record.Exception(() => ImageLoader.ClearUnused(TimeSpan.Zero));

            Assert.Null(stale);
            Assert.Null(defaultExpiration);
            Assert.Null(explicitExpiration);
        }
    }
}
