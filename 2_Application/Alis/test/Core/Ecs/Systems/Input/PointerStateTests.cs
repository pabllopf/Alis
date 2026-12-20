//  --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:PointerStateTests.cs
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

using Alis.Core.Ecs.Systems.Input;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Input
{
    /// <summary>
    ///     Tests the pointer snapshot, edge detection and helper methods of <see cref="PointerState" />.
    /// </summary>
    public class PointerStateTests
    {
        /// <summary>
        ///     Verifies that the first update stores the raw values, reports no movement and no edge flags.
        /// </summary>
        [Fact]
        public void ShouldStoreRawValuesAndSkipDeltasWhenFirstUpdated()
        {
            PointerState pointer = new PointerState();

            pointer.Update(120.5f, 240.25f, true, false, false, 1.5f, 1280, 720);

            Assert.Equal(120.5f, pointer.X);
            Assert.Equal(240.25f, pointer.Y);
            Assert.Equal(0f, pointer.DeltaX);
            Assert.Equal(0f, pointer.DeltaY);
            Assert.True(pointer.Left);
            Assert.True(pointer.LeftPressed);
            Assert.False(pointer.LeftReleased);
            Assert.Equal(1.5f, pointer.Wheel);
            Assert.Equal(1280, pointer.ViewportWidth);
            Assert.Equal(720, pointer.ViewportHeight);
            Assert.True(pointer.HasData);
        }

        /// <summary>
        ///     Verifies that movement deltas are computed against the previous snapshot.
        /// </summary>
        [Fact]
        public void ShouldComputeDeltasWhenPointerMovesBetweenFrames()
        {
            PointerState pointer = new PointerState();
            pointer.Update(100f, 100f, false, false, false, 0f, 800, 600);

            pointer.Update(130f, 70f, false, false, false, 0f, 800, 600);

            Assert.Equal(30f, pointer.DeltaX);
            Assert.Equal(-30f, pointer.DeltaY);
            Assert.Equal(130f, pointer.X);
            Assert.Equal(70f, pointer.Y);
        }

        /// <summary>
        ///     Verifies that a button press is reported as an edge only during the frame it goes down.
        /// </summary>
        [Fact]
        public void ShouldReportPressedEdgeOnlyDuringThePressFrame()
        {
            PointerState pointer = new PointerState();
            pointer.Update(10f, 10f, false, false, false, 0f, 800, 600);

            pointer.Update(10f, 10f, true, false, false, 0f, 800, 600);

            Assert.True(pointer.LeftPressed);
            Assert.False(pointer.LeftReleased);
            Assert.True(pointer.WasPressed(PointerButton.Left));
            Assert.True(pointer.IsDown(PointerButton.Left));

            pointer.Update(10f, 10f, true, false, false, 0f, 800, 600);

            Assert.False(pointer.LeftPressed);
            Assert.True(pointer.Left);
        }

        /// <summary>
        ///     Verifies that a button release is reported as an edge only during the frame it goes up.
        /// </summary>
        [Fact]
        public void ShouldReportReleasedEdgeOnlyDuringTheReleaseFrame()
        {
            PointerState pointer = new PointerState();
            pointer.Update(10f, 10f, true, true, true, 0f, 800, 600);

            pointer.Update(10f, 10f, false, true, false, 0f, 800, 600);

            Assert.True(pointer.LeftReleased);
            Assert.True(pointer.MiddleReleased);
            Assert.False(pointer.RightReleased);
            Assert.True(pointer.WasReleased(PointerButton.Left));
            Assert.True(pointer.WasReleased(PointerButton.Middle));
            Assert.False(pointer.WasReleased(PointerButton.Right));
            Assert.True(pointer.RightPressed == false);
            Assert.True(pointer.Right);

            pointer.Update(10f, 10f, false, true, false, 0f, 800, 600);

            Assert.False(pointer.LeftReleased);
            Assert.False(pointer.MiddleReleased);
        }

        /// <summary>
        ///     Verifies that the wheel value is replaced on each update, including zero frames.
        /// </summary>
        [Theory]
        [InlineData(0f)]
        [InlineData(1f)]
        [InlineData(-3.5f)]
        [InlineData(12f)]
        public void ShouldOverwriteWheelValueWhenUpdated(float wheel)
        {
            PointerState pointer = new PointerState();
            pointer.Update(0f, 0f, false, false, false, 99f, 800, 600);

            pointer.Update(0f, 0f, false, false, false, wheel, 800, 600);

            Assert.Equal(wheel, pointer.Wheel);
        }

        /// <summary>
        ///     Verifies normalized coordinates and their zero-safe behaviour with an empty viewport.
        /// </summary>
        [Theory]
        [InlineData(640f, 360f, 1280, 720, 0.5f, 0.5f)]
        [InlineData(0f, 0f, 1280, 720, 0f, 0f)]
        [InlineData(320f, 180f, 0, 0, 0f, 0f)]
        public void ShouldNormalizeCoordinatesWhenUpdated(float x, float y, int width, int height, float expectedX, float expectedY)
        {
            PointerState pointer = new PointerState();

            pointer.Update(x, y, false, false, false, 0f, width, height);

            Assert.Equal(expectedX, pointer.NormalizedX);
            Assert.Equal(expectedY, pointer.NormalizedY);
        }

        /// <summary>
        ///     Verifies that button helpers are consistent across all three supported buttons.
        /// </summary>
        [Fact]
        public void ShouldAnswerButtonQueriesWhenButtonsArePressed()
        {
            PointerState pointer = new PointerState();

            pointer.Update(1f, 2f, true, true, true, 0f, 800, 600);

            Assert.True(pointer.IsDown(PointerButton.Left));
            Assert.True(pointer.IsDown(PointerButton.Right));
            Assert.True(pointer.IsDown(PointerButton.Middle));
            Assert.True(pointer.WasPressed(PointerButton.Left));
            Assert.True(pointer.WasPressed(PointerButton.Right));
            Assert.True(pointer.WasPressed(PointerButton.Middle));
            Assert.False(pointer.WasReleased(PointerButton.Left));
            Assert.False(pointer.WasReleased(PointerButton.Right));
            Assert.False(pointer.WasReleased(PointerButton.Middle));
            Assert.False(pointer.IsDown((PointerButton) 99));
            Assert.False(pointer.WasPressed((PointerButton) 99));
            Assert.False(pointer.WasReleased((PointerButton) 99));
        }

        /// <summary>
        ///     Verifies that reset clears every tracked value so the next update behaves as a first frame.
        /// </summary>
        [Fact]
        public void ShouldClearAllValuesWhenReset()
        {
            PointerState pointer = new PointerState();
            pointer.Update(50f, 60f, true, true, true, 2f, 1024, 768);
            pointer.Update(70f, 90f, false, false, false, -1f, 1024, 768);

            pointer.Reset();

            Assert.False(pointer.HasData);
            Assert.Equal(0f, pointer.X);
            Assert.Equal(0f, pointer.Y);
            Assert.Equal(0f, pointer.DeltaX);
            Assert.Equal(0f, pointer.DeltaY);
            Assert.Equal(0f, pointer.Wheel);
            Assert.Equal(0, pointer.ViewportWidth);
            Assert.Equal(0, pointer.ViewportHeight);
            Assert.False(pointer.Left);
            Assert.False(pointer.Right);
            Assert.False(pointer.Middle);
            Assert.False(pointer.LeftPressed);
            Assert.False(pointer.LeftReleased);
            Assert.False(pointer.RightPressed);
            Assert.False(pointer.RightReleased);
            Assert.False(pointer.MiddlePressed);
            Assert.False(pointer.MiddleReleased);

            pointer.Update(5f, 6f, false, false, false, 0f, 10, 10);

            Assert.Equal(0f, pointer.DeltaX);
            Assert.Equal(0f, pointer.DeltaY);
            Assert.True(pointer.HasData);
        }
    }
}
