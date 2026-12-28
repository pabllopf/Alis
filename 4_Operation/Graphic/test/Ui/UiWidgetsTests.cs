// --------------------------------------------------------------------------
//  File:UiWidgetsTests.cs
//  Alis: tests for themed sample UI widgets
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>Tests the reusable themed panel, button, slider, toggle and bar widgets.</summary>
    public class UiWidgetsTests
    {
        /// <summary>Every widget silhouette should queue visible framing geometry.</summary>
        [Theory]
        [InlineData(UiWidgetShape.Sharp)]
        [InlineData(UiWidgetShape.CutCorner)]
        [InlineData(UiWidgetShape.Beveled)]
        [InlineData(UiWidgetShape.Pixel)]
        [InlineData(UiWidgetShape.Ornate)]
        public void Panel_AllShapes_ShouldQueueOpaqueGeometry(UiWidgetShape shape)
        {
            UiBatch batch = new UiBatch();
            UiWidgetTheme theme = new UiWidgetTheme { Shape = shape };
            UiWidgets.Panel(batch, 10f, 20f, 300f, 180f, theme, selected: true, modal: true);
            Assert.True(batch.Rects.Count >= 3);
            Assert.True(batch.Lines.Count + batch.Rects.Count >= 8);
            Assert.Contains(batch.Rects, rect => rect.X == 10f && rect.Y == 20f && rect.Width == 300f &&
                                                 rect.Height == 180f && rect.Color.A == 255);
        }

        /// <summary>Buttons should show labels at a readable minimum scale and queue both states.</summary>
        [Fact]
        public void Button_ShouldQueueLabelAndClampTinyTextScale()
        {
            UiBatch batch = new UiBatch();
            UiWidgetTheme theme = new UiWidgetTheme { Shape = UiWidgetShape.Beveled };
            UiWidgets.Button(batch, 40f, 50f, 240f, 52f, "START", selected: true, hovered: false, theme, 0.2f);
            UiWidgets.Button(batch, 40f, 120f, 240f, 52f, "QUIT", selected: false, hovered: true, theme, 1.8f);

            UiText start = Assert.Single(batch.Texts, text => text.Text == "START");
            UiText quit = Assert.Single(batch.Texts, text => text.Text == "QUIT");
            Assert.True(start.Scale >= 0.65f);
            Assert.Equal(1.8f, quit.Scale, 3);
            Assert.True(batch.Rects.Count > 10);
        }

        /// <summary>Sliders should draw labels, ticks, fill and a bounded knob.</summary>
        [Fact]
        public void Slider_ShouldDrawLabelValueTicksAndKnob()
        {
            UiBatch batch = new UiBatch();
            UiWidgetTheme theme = new UiWidgetTheme { Shape = UiWidgetShape.CutCorner };
            UiWidgets.Slider(batch, 100f, 80f, 320f, "VOLUME", 0.75f, "75%", theme, focused: true, 0.3f);

            UiText label = Assert.Single(batch.Texts, text => text.Text == "VOLUME");
            UiText value = Assert.Single(batch.Texts, text => text.Text == "75%");
            Assert.True(label.Scale >= 0.65f);
            Assert.Equal(UiTextAlign.Right, value.Align);
            Assert.Contains(batch.Rects, rect => rect.Width == 320f && rect.Height == 10f);
            Assert.Contains(batch.Rects, rect => Math.Abs(rect.Width - 240f) < 0.01f && rect.Color.R == theme.Accent.R &&
                                                 rect.Color.G == theme.Accent.G && rect.Color.B == theme.Accent.B);
            Assert.True(batch.Rects.Count(rect => rect.Width == 1f && rect.Height == 14f) >= 3);
        }

        /// <summary>Toggle and progress widgets should reflect their state through geometry.</summary>
        [Fact]
        public void ToggleProgressAndChip_ShouldQueueVisibleControls()
        {
            UiBatch batch = new UiBatch();
            UiWidgetTheme theme = new UiWidgetTheme { Shape = UiWidgetShape.Pixel };
            UiWidgets.Toggle(batch, 20f, 20f, 300f, 34f, "FULLSCREEN", true, true, theme, 0.2f);
            UiWidgets.ProgressBar(batch, 20f, 70f, 200f, 14f, 0.5f, theme.Positive, theme, 3);
            UiWidgets.Chip(batch, 20f, 100f, 120f, 24f, "NIGHT", theme, theme.AccentSoft, 0.2f);

            Assert.Contains(batch.Texts, text => text.Text == "FULLSCREEN" && text.Scale >= 0.65f);
            Assert.Contains(batch.Texts, text => text.Text == "NIGHT" && text.Scale >= 0.65f);
            Assert.Contains(batch.Rects, rect => rect.X == 20f && rect.Y == 70f && Math.Abs(rect.Width - 100f) < 0.01f &&
                                                 rect.Height == 14f && rect.Color.G == theme.Positive.G);
        }

        /// <summary>Modal scrims should cover the logical canvas with the requested alpha.</summary>
        [Fact]
        public void ModalScrim_ShouldQueueFullCanvasCover()
        {
            UiBatch batch = new UiBatch();
            UiWidgets.ModalScrim(batch, 640f, 360f, 220, new Color(8, 12, 20, 255));
            UiRect rect = Assert.Single(batch.Rects);
            Assert.Equal(0f, rect.X);
            Assert.Equal(0f, rect.Y);
            Assert.Equal(640f, rect.Width);
            Assert.Equal(360f, rect.Height);
            Assert.Equal(220, rect.Color.A);
        }
    }
}
