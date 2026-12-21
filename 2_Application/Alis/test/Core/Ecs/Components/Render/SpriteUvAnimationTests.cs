// --------------------------------------------------------------------------
//  File:SpriteUvAnimationTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Ecs.Components.Render;
using Alis.Core.Ecs.Systems.Scope;
using Xunit;

namespace Alis.Test.Core.Ecs.Components.Render
{
    /// <summary>Tests the sprite-sheet UV region support used by frame animations.</summary>
    public class SpriteUvAnimationTests
    {
        /// <summary>New sprites use the full texture and explicit rectangles update the UVs.</summary>
        [Fact]
        public void DefaultSpriteUsesFullTextureAndAcceptsExplicitUvRects()
        {
            Sprite sprite = new Sprite(new Context(), "sheet.bmp", 0);
            Assert.Equal(0f, sprite.UvOffsetX);
            Assert.Equal(0f, sprite.UvOffsetY);
            Assert.Equal(1f, sprite.UvScaleX);
            Assert.Equal(1f, sprite.UvScaleY);

            sprite.SetUvRect(0.25f, 0.5f, 0.25f, 0.5f);
            Assert.Equal(0.25f, sprite.UvOffsetX, 4);
            Assert.Equal(0.5f, sprite.UvOffsetY, 4);
            Assert.Equal(0.25f, sprite.UvScaleX, 4);
            Assert.Equal(0.5f, sprite.UvScaleY, 4);

            sprite.ResetUvRect();
            Assert.Equal(0f, sprite.UvOffsetX);
            Assert.Equal(1f, sprite.UvScaleY);
        }

        /// <summary>Sheet frames are addressed top-to-bottom while OpenGL V coordinates grow upwards.</summary>
        [Fact]
        public void SetSheetFrameComputesTopDownCellUvs()
        {
            Sprite sprite = new Sprite(new Context(), "units.bmp", 0);
            sprite.SetSheetFrame(2, 0, 4, 3);
            Assert.Equal(0.5f, sprite.UvOffsetX, 4);
            Assert.Equal(2f / 3f, sprite.UvOffsetY, 4);
            Assert.Equal(0.25f, sprite.UvScaleX, 4);
            Assert.Equal(1f / 3f, sprite.UvScaleY, 4);

            sprite.SetSheetFrame(0, 2, 4, 3);
            Assert.Equal(0f, sprite.UvOffsetX, 4);
            Assert.Equal(0f, sprite.UvOffsetY, 4);
        }

        /// <summary>Out-of-range cells clamp and invalid grids throw.</summary>
        [Fact]
        public void SetSheetFrameClampsCellsAndValidatesGrid()
        {
            Sprite sprite = new Sprite(new Context(), "units.bmp", 0);
            sprite.SetSheetFrame(-3, 99, 4, 2);
            Assert.Equal(0f, sprite.UvOffsetX, 4);
            Assert.Equal(0f, sprite.UvOffsetY, 4);
            Assert.Equal(0.25f, sprite.UvScaleX, 4);
            Assert.Equal(0.5f, sprite.UvScaleY, 4);

            Assert.Throws<ArgumentOutOfRangeException>(() => sprite.SetSheetFrame(0, 0, 0, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => sprite.SetSheetFrame(0, 0, 2, 0));
        }

        /// <summary>Zero-sized rectangles degrade to the full texture instead of collapsing sprites.</summary>
        [Fact]
        public void SetUvRectGuardsZeroScales()
        {
            Sprite sprite = new Sprite(new Context(), "sprite.bmp", 0);
            sprite.SetUvRect(0.1f, 0.2f, 0f, 0f);
            Assert.Equal(1f, sprite.UvScaleX);
            Assert.Equal(1f, sprite.UvScaleY);
        }
        /// <summary>Sprites expose a multiplicative shader tint that can be set and reset.</summary>
        [Fact]
        public void ShouldSetAndResetTint()
        {
            Sprite sprite = new Sprite(new Context(), "unit.bmp", 0);
            Assert.Equal(1f, sprite.TintR);
            Assert.Equal(1f, sprite.TintA);
            sprite.SetTint(1f, 0.5f, 0.25f, 0.8f);
            Assert.Equal(1f, sprite.TintR);
            Assert.Equal(0.5f, sprite.TintG);
            Assert.Equal(0.25f, sprite.TintB);
            Assert.Equal(0.8f, sprite.TintA);
            sprite.ResetTint();
            Assert.Equal(1f, sprite.TintG);
            Assert.Equal(1f, sprite.TintA);
        }
    }
}
