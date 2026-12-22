//  --------------------------------------------------------------------------
//  File:ScreenLayoutTests.cs
//  Alis Sample RTS - resolution-independent layout and pointer mapping tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Tests logical viewport fitting, letterboxing, UI scale and pointer round-trips.</summary>
    public class ScreenLayoutTests
    {
        /// <summary>16:9 resolutions fill the window and keep a 1280x720 logical viewport at UI scale 1.</summary>
        [Theory]
        [InlineData(1280, 720, 1f)]
        [InlineData(1600, 900, 1.25f)]
        [InlineData(1920, 1080, 1.5f)]
        [InlineData(3840, 2160, 3f)]
        public void GameplayShouldFillSixteenByNineWindows(int width, int height, float expectedScale)
        {
            ScreenLayout layout = ScreenLayoutCalculator.Gameplay(width, height, 1f);

            Assert.Equal(1280, layout.LogicalWidth);
            Assert.Equal(720, layout.LogicalHeight);
            Assert.Equal(expectedScale, layout.Scale, 3);
            Assert.Equal(0f, layout.OffsetX, 3);
            Assert.Equal(0f, layout.OffsetY, 3);
            Assert.False(layout.Letterboxed);
        }

        /// <summary>Non-16:9 windows still use the whole screen and keep a readable logical HUD area.</summary>
        [Theory]
        [InlineData(1024, 768)]
        [InlineData(800, 600)]
        [InlineData(3440, 1440)]
        public void GameplayShouldKeepWholeWindowAndReadableLogicalArea(int width, int height)
        {
            ScreenLayout layout = ScreenLayoutCalculator.Gameplay(width, height, 1f);

            Assert.Equal(0f, layout.OffsetX, 3);
            Assert.Equal(0f, layout.OffsetY, 3);
            Assert.True(layout.LogicalWidth >= 1000);
            Assert.True(layout.LogicalHeight >= 620);
            Assert.True(layout.Scale > 0f);
            Assert.InRange(layout.LogicalWidth * layout.Scale, width - 1.01f, width + 1.01f);
            Assert.InRange(layout.LogicalHeight * layout.Scale, height - 1.01f, height + 1.01f);
        }

        /// <summary>The accessibility UI scale enlarges the interface while respecting minimum logical dimensions.</summary>
        [Fact]
        public void GameplayUiScaleShouldEnlargeHudAndRespectMinimumArea()
        {
            ScreenLayout normal = ScreenLayoutCalculator.Gameplay(1280, 720, 1f);
            ScreenLayout large = ScreenLayoutCalculator.Gameplay(1280, 720, 1.3f);

            Assert.True(large.Scale > normal.Scale);
            Assert.True(large.LogicalWidth < normal.LogicalWidth || large.LogicalHeight < normal.LogicalHeight);
            Assert.True(large.LogicalWidth >= 1000);
            Assert.True(large.LogicalHeight >= 620);
        }

        /// <summary>Front-end screens keep the 1280x720 design canvas centered with letterbox offsets.</summary>
        [Fact]
        public void FrontEndShouldLetterboxNonSixteenByNineWindows()
        {
            ScreenLayout layout = ScreenLayoutCalculator.FrontEnd(1024, 768);

            Assert.Equal(0.8f, layout.Scale, 3);
            Assert.Equal(0f, layout.OffsetX, 3);
            Assert.Equal(96f, layout.OffsetY, 3);
            Assert.Equal(1280, layout.LogicalWidth);
            Assert.Equal(720, layout.LogicalHeight);
            Assert.True(layout.Letterboxed);

            ScreenLayout wide = ScreenLayoutCalculator.FrontEnd(3440, 1440);
            Assert.Equal(2f, wide.Scale, 3);
            Assert.Equal(440f, wide.OffsetX, 3);
            Assert.Equal(0f, wide.OffsetY, 3);
            Assert.True(wide.Letterboxed);
        }

        /// <summary>Pointer conversion round-trips between window and logical coordinates for both layouts.</summary>
        [Theory]
        [InlineData(1024, 768, 0f, 96f)]
        [InlineData(3440, 1440, 440f, 0f)]
        public void PointerConversionShouldRoundTrip(int width, int height, float expectedOffsetX, float expectedOffsetY)
        {
            ScreenLayout layout = ScreenLayoutCalculator.FrontEnd(width, height);
            Assert.Equal(expectedOffsetX, layout.OffsetX, 3);
            Assert.Equal(expectedOffsetY, layout.OffsetY, 3);
            Vector2 windowPoint = layout.ToWindow(500f, 300f);
            Vector2 logical = layout.ToLogical(windowPoint.X, windowPoint.Y);
            Vector2 back = layout.ToWindow(logical.X, logical.Y);

            Assert.Equal(500f, logical.X, 2);
            Assert.Equal(300f, logical.Y, 2);
            Assert.Equal(windowPoint.X, back.X, 2);
            Assert.Equal(windowPoint.Y, back.Y, 2);
        }

        /// <summary>Every selectable resolution produces a stable rectangular layout and pointer round-trip.</summary>
        [Theory]
        [InlineData("1024x768")]
        [InlineData("1280x720")]
        [InlineData("1366x768")]
        [InlineData("1600x900")]
        [InlineData("1920x1080")]
        [InlineData("2560x1440")]
        public void EverySupportedResolutionShouldProduceUsableFrontEndAndGameplayLayouts(string label)
        {
            Assert.True(ScreenLayoutCalculator.TryParseResolution(label, out int width, out int height));
            ScreenLayout frontEnd = ScreenLayoutCalculator.FrontEnd(width, height);
            Assert.True(frontEnd.Scale > 0f);
            Assert.Equal(1280, frontEnd.LogicalWidth);
            Assert.Equal(720, frontEnd.LogicalHeight);
            Assert.True(frontEnd.OffsetX >= -0.01f && frontEnd.OffsetY >= -0.01f);
            Assert.InRange(1280 * frontEnd.Scale + frontEnd.OffsetX * 2f, width - 1.01f, width + 1.01f);
            Assert.InRange(720 * frontEnd.Scale + frontEnd.OffsetY * 2f, height - 1.01f, height + 1.01f);
            Vector2 window = frontEnd.ToWindow(640f, 360f);
            Vector2 logical = frontEnd.ToLogical(window.X, window.Y);
            Assert.Equal(640f, logical.X, 2f);
            Assert.Equal(360f, logical.Y, 2f);

            foreach (float uiScale in new[] { 0.8f, 1f, 1.3f })
            {
                ScreenLayout gameplay = ScreenLayoutCalculator.Gameplay(width, height, uiScale);
                Assert.True(gameplay.Scale > 0f);
                Assert.Equal(0f, gameplay.OffsetX, 3f);
                Assert.Equal(0f, gameplay.OffsetY, 3f);
                Assert.True(gameplay.LogicalWidth >= 1000);
                Assert.True(gameplay.LogicalHeight >= 620);
                Assert.InRange(gameplay.LogicalWidth * gameplay.Scale, width - 1.01f, width + 1.01f);
                Assert.InRange(gameplay.LogicalHeight * gameplay.Scale, height - 1.01f, height + 1.01f);
                Vector2 pointer = gameplay.ToWindow(gameplay.LogicalWidth * 0.5f, gameplay.LogicalHeight * 0.5f);
                Vector2 mapped = gameplay.ToLogical(pointer.X, pointer.Y);
                Assert.Equal(gameplay.LogicalWidth * 0.5f, mapped.X, 1.5f);
                Assert.Equal(gameplay.LogicalHeight * 0.5f, mapped.Y, 1.5f);
            }
        }

        /// <summary>Ultra-wide and small window metrics used by the live renderer also stay readable.</summary>
        [Theory]
        [InlineData(1920, 938, 1f)]
        [InlineData(2560, 938, 1f)]
        [InlineData(800, 600, 1f)]
        [InlineData(640, 360, 1f)]
        public void IrregularWindowMetricsShouldKeepReadableHudCanvas(int width, int height, float uiScale)
        {
            ScreenLayout layout = ScreenLayoutCalculator.Gameplay(width, height, uiScale);
            Assert.True(layout.Scale > 0f);
            Assert.True(layout.LogicalWidth >= 1000);
            Assert.True(layout.LogicalHeight >= 620);
        }

        /// <summary>Resolution labels parse only sensible WxH values.</summary>
        [Theory]
        [InlineData("1280x720", true, 1280, 720)]
        [InlineData("1920X1080", true, 1920, 1080)]
        [InlineData("1024x768", true, 1024, 768)]
        [InlineData("", false, 0, 0)]
        [InlineData("1280", false, 0, 0)]
        [InlineData("abcx720", false, 0, 0)]
        [InlineData("100x100", false, 0, 0)]
        public void ShouldParseOnlyValidResolutionLabels(string label, bool expected, int width, int height)
        {
            bool parsed = ScreenLayoutCalculator.TryParseResolution(label, out int actualWidth, out int actualHeight);
            Assert.Equal(expected, parsed);
            if (expected)
            {
                Assert.Equal(width, actualWidth);
                Assert.Equal(height, actualHeight);
            }
        }
    }
}
