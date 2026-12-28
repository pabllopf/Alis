// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:UiViewportAndMenuTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Tests reusable immediate-mode UI viewport, menu and image-region features.
    /// </summary>
    public class UiViewportAndMenuTests
    {
        /// <summary>
        ///     Verifies viewport fitting for common aspect ratios.
        /// </summary>
        [Fact]
        public void UiViewport_Fit_ShouldScaleAndCenterLogicalCanvas()
        {
            UiViewport same = UiViewport.Fit(1280, 720, 1280f, 720f);
            Assert.Equal(1f, same.Scale, 4);
            Assert.Equal(0f, same.OffsetX, 4);
            Assert.False(same.Letterboxed);

            UiViewport larger = UiViewport.Fit(2560, 1440, 1280f, 720f);
            Assert.Equal(2f, larger.Scale, 4);

            UiViewport letterbox = UiViewport.Fit(1024, 768, 1280f, 720f);
            Assert.Equal(0.8f, letterbox.Scale, 4);
            Assert.Equal(96f, letterbox.OffsetY, 4);
            Assert.True(letterbox.Letterboxed);

            Vector2F logical = letterbox.ToLogical(0f, 96f);
            Assert.Equal(0f, logical.X, 4);
            Assert.Equal(0f, logical.Y, 4);
            Vector2F viewport = letterbox.ToViewport(640f, 360f);
            Assert.Equal(512f, viewport.X, 4);
            Assert.Equal(384f, viewport.Y, 4);
        }

        /// <summary>
        ///     Verifies viewport application transforms queued UI commands.
        /// </summary>
        [Fact]
        public void UiViewport_Apply_ShouldTransformBatchCommands()
        {
            UiBatch batch = new UiBatch();
            batch.Rect(0f, 0f, 100f, 50f, Color.White);
            UiViewport viewport = UiViewport.Fit(2560, 1440, 1280f, 720f);
            viewport.Apply(batch);
            UiRect rect = batch.Rects[0];
            Assert.Equal(200f, rect.Width, 4);
            Assert.Equal(100f, rect.Height, 4);
        }

        /// <summary>
        ///     Verifies menu selection wraps and hit testing resolves item rectangles.
        /// </summary>
        [Fact]
        public void UiMenu_SelectionAndHitTesting_ShouldWork()
        {
            UiMenu menu = new UiMenu(new[] { "Start", "Options", "Quit" });
            Assert.Equal(0, menu.SelectedIndex);
            Assert.Equal("Start", menu.SelectedItem);
            menu.MoveSelection(-1);
            Assert.Equal(2, menu.SelectedIndex);
            Assert.Equal("Quit", menu.SelectedItem);
            menu.MoveSelection(1);
            Assert.Equal(0, menu.SelectedIndex);

            UiRect rect = UiMenu.GetItemRect(1, 640f, 100f);
            int hit = menu.HitTest(rect.X + 4f, rect.Y + 4f, 640f, 100f);
            Assert.Equal(1, hit);
            menu.Select(hit);
            Assert.Equal("Options", menu.SelectedItem);
            Assert.Equal(-1, menu.HitTest(-1000f, -1000f, 640f, 100f));
        }

        /// <summary>
        ///     Verifies drawing a menu queues panel, items and text commands.
        /// </summary>
        [Fact]
        public void UiMenu_Draw_ShouldQueuePanelItemsAndText()
        {
            UiMenu menu = new UiMenu(new[] { "Start", "Quit" });
            UiBatch batch = new UiBatch();
            menu.Draw(batch, 640f, 120f, "Main Menu");
            Assert.True(batch.Rects.Count >= 4);
            Assert.Contains(batch.Texts, text => text.Text == "Main Menu");
            Assert.Contains(batch.Texts, text => text.Text == "Start");
            Assert.Contains(batch.Texts, text => text.Text == "Quit");
        }

        /// <summary>
        ///     Verifies top-down image data maps its top edge to texture V=0 and its bottom edge to V=1.
        /// </summary>
        [Fact]
        public void UiRenderer_BuildImageVertexData_ShouldMapTopDownRowsToAscendingV()
        {
            byte[] pixels = new byte[8 * 4 * 4];
            Image image = Image.FromRgba(8, 4, pixels);
            UiBatch batch = new UiBatch();
            batch.Image(image, 0f, 0f, 8f, 4f);
            UiRenderer.BuildImageVertexData(batch, out float[] vertices);
            Assert.Equal(48, vertices.Length);
            float topV = vertices[7];
            bool foundBottomV = false;
            for (int i = 0; i + 7 < vertices.Length; i += 8)
            {
                if (Math.Abs(vertices[i + 1] - 4f) < 0.001f)
                {
                    Assert.Equal(1f, vertices[i + 7], 4);
                    foundBottomV = true;
                }
            }

            Assert.Equal(0f, topV, 4);
            Assert.True(foundBottomV);
        }

        /// <summary>
        ///     Verifies source-rectangle image commands preserve region and rotation metadata.
        /// </summary>
        [Fact]
        public void UiBatch_ImageRegion_ShouldClampSourceRectAndStoreRotation()
        {
            byte[] pixels = new byte[16 * 16 * 4];
            Image image = Image.FromRgba(16, 16, pixels);
            UiBatch batch = new UiBatch();
            batch.ImageRegion(image, 10f, 20f, 32f, 32f, 4f, 4f, 8f, 8f, null, 45f);
            Assert.Single(batch.Images);
            UiImage command = batch.Images[0];
            Assert.Equal(4f, command.SourceX, 4);
            Assert.Equal(8f, command.SourceWidth, 4);
            Assert.Equal(45f, command.RotationDegrees, 4);

            batch.ImageRegion(image, 0f, 0f, 16f, 16f, -4f, -4f, 100f, 100f, null, 0f);
            UiImage clamped = batch.Images[1];
            Assert.Equal(0f, clamped.SourceX, 4);
            Assert.Equal(16f, clamped.SourceWidth, 4);
            Assert.Equal(16f, clamped.SourceHeight, 4);
        }

        /// <summary>
        ///     Verifies viewport scaling keeps source-rectangle and rotation metadata on image commands.
        /// </summary>
        [Fact]
        public void UiViewport_Apply_ShouldPreserveImageSourceRectAndRotation()
        {
            byte[] pixels = new byte[16 * 16 * 4];
            Image image = Image.FromRgba(16, 16, pixels);
            UiBatch batch = new UiBatch();
            batch.ImageRegion(image, 10f, 20f, 32f, 32f, 4f, 8f, 8f, 8f, null, 45f);
            UiViewport viewport = UiViewport.Fit(2560, 1440, 1280f, 720f);
            viewport.Apply(batch);
            UiImage command = batch.Images[0];
            Assert.Equal(4f, command.SourceX, 4);
            Assert.Equal(8f, command.SourceY, 4);
            Assert.Equal(8f, command.SourceWidth, 4);
            Assert.Equal(8f, command.SourceHeight, 4);
            Assert.Equal(45f, command.RotationDegrees, 4);
            Assert.Equal(20f, command.X, 4);
            Assert.Equal(40f, command.Y, 4);
        }
    }
}
