//  --------------------------------------------------------------------------
//  File:AnimalArtTests.cs
//  Alis Sample RTS - species sprites and four-frame animal animation sheets
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Core.Graphic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Checks that every huntable species owns distinct, well-scaled art assets.</summary>
    public class AnimalArtTests
    {
        /// <summary>All six species have unique 64x48 base sprites and matching 4x1 sheets.</summary>
        [Fact]
        public void EveryAnimalSpeciesShouldHaveDistinctRefinedSpriteAndSheet()
        {
            Assert.Equal(6, AnimalSpecies.All.Count);
            HashSet<string> speciesIds = new HashSet<string>();
            HashSet<int> spriteHashes = new HashSet<int>();
            HashSet<int> sheetHashes = new HashSet<int>();
            foreach (AnimalSpeciesDef species in AnimalSpecies.All)
            {
                Assert.True(speciesIds.Add(species.Id), species.Id + " species id");
                Assert.InRange(species.Scale, 0.85f, 1.1f);
                Assert.True(species.FleeSpeed > species.WalkSpeed, species.Id + " should flee faster than it wanders");
                Image sprite = Image.LoadImageFromResources(species.Sprite);
                Image sheet = Image.LoadImageFromResources(species.Sheet);
                Assert.NotNull(sprite);
                Assert.NotNull(sheet);
                Assert.Equal(64, sprite.Width);
                Assert.Equal(48, sprite.Height);
                Assert.Equal(64 * 4, sheet.Width);
                Assert.Equal(48, sheet.Height);
                Assert.True(CountOpaque(sprite) > 0, species.Id + " sprite should contain visible pixels");
                Assert.True(CountOpaque(sheet) > 0, species.Id + " sheet should contain visible pixels");
                Assert.True(spriteHashes.Add(HashImage(sprite)), species.Id + " sprite should be unique");
                Assert.True(sheetHashes.Add(HashImage(sheet)), species.Id + " sheet should be unique");
            }
        }

        /// <summary>
        /// Hashes the image using the specified image
        /// </summary>
        /// <param name="image">The image</param>
        /// <returns>The hash</returns>
        private static int HashImage(Image image)
        {
            int hash = 17;
            byte[] data = image.Data;
            for (int i = 0; i < data.Length; i++)
            {
                hash = unchecked(hash * 31 + data[i]);
            }

            return hash;
        }

        /// <summary>
        /// Counts the opaque using the specified image
        /// </summary>
        /// <param name="image">The image</param>
        /// <returns>The count</returns>
        private static int CountOpaque(Image image)
        {
            int count = 0;
            byte[] data = image.Data;
            for (int i = 3; i < data.Length; i += 4)
            {
                if (data[i] > 0)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
