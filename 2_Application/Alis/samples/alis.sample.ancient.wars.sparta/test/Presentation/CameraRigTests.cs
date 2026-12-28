//  --------------------------------------------------------------------------
//  File:CameraRigTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Tests the RTS camera coordinate mapping, zoom anchoring and map clamping.</summary>
    public class CameraRigTests
    {
        /// <summary>
        /// News the camera
        /// </summary>
        /// <returns>The camera rig</returns>
        private static CameraRig NewCamera() => new CameraRig(1280, 720, 48, 40);

        /// <summary>Screen and simulation conversions are inverse of each other.</summary>
        [Fact]
        public void ShouldRoundTripBetweenScreenAndSimulationCoordinates()
        {
            CameraRig camera = NewCamera();
            camera.MoveTo(20f, 17f);

            Vector2 center = camera.ScreenToSim(640f, 360f);
            Vector2 offset = camera.ScreenToSim(760f, 280f);

            Assert.Equal(20f, center.X, 3);
            Assert.Equal(17f, center.Y, 3);
            Assert.Equal(23f, offset.X, 3);   // 120 px / (32 px * 1.25 zoom) = 3 tiles
            Assert.Equal(15f, offset.Y, 3);   // -80 px -> -2 tiles
            Vector2 back = camera.SimToScreen(offset);
            Assert.Equal(760f, back.X, 3);
            Assert.Equal(280f, back.Y, 3);
        }

        /// <summary>The camera never shows outside the map when zoomed in.</summary>
        [Theory]
        [InlineData(-100f, -100f, 16f, 9f)]
        [InlineData(1000f, 1000f, 32f, 31f)]
        [InlineData(24f, 20f, 24f, 20f)]
        public void ShouldClampCenterWhenZoomedIn(float requestedX, float requestedY, float expectedX, float expectedY)
        {
            CameraRig camera = NewCamera();

            camera.MoveTo(requestedX, requestedY);

            Assert.Equal(expectedX, camera.CenterX, 3);
            Assert.Equal(expectedY, camera.CenterY, 3);

            CameraRig hudSafe = NewCamera();
            hudSafe.SetScreenMargins(0f, 340f, 0f, 192f);
            hudSafe.MoveTo(-100f, -100f);
            Assert.True(hudSafe.SimToScreen(new Vector2(0f, 0f)).Y >= 339.9f,
                "Top map edge should be pannable below the top HUD safe inset.");
            hudSafe.MoveTo(1000f, 1000f);
            Assert.True(hudSafe.SimToScreen(new Vector2(0f, 40f)).Y <= 528.1f,
                "Bottom map edge should be pannable above the bottom HUD bar.");
        }

        /// <summary>When the visible area is larger than the map the camera stays centred.</summary>
        [Fact]
        public void ShouldCenterCameraWhenMapFitsOnScreen()
        {
            CameraRig camera = NewCamera();

            camera.SetZoom(CameraRig.MinZoom);
            camera.MoveTo(1f, 1f);

            Assert.Equal(24f, camera.CenterX, 3);
            Assert.True(camera.VisibleWidth > 48f);
            // 720 / (32 * 0.6) = 37.5 tiles visible < 40 -> vertical clamps near the top edge.
            Assert.Equal(37.5f * 0.5f, camera.CenterY, 3);
        }

        /// <summary>Zooming at the cursor keeps the world point under the pointer fixed.</summary>
        [Fact]
        public void ShouldKeepAnchorPointUnderCursorWhenZooming()
        {
            CameraRig camera = NewCamera();
            camera.MoveTo(20f, 17f);
            Vector2 anchorBefore = camera.ScreenToSim(760f, 320f);

            camera.ZoomAt(760f, 320f, 0.5f);

            Assert.Equal(1.75f, camera.Zoom, 3);
            Vector2 anchorAfter = camera.ScreenToSim(760f, 320f);
            Assert.Equal(anchorBefore.X, anchorAfter.X, 2);
            Assert.Equal(anchorBefore.Y, anchorAfter.Y, 2);
        }

        /// <summary>Zoom is clamped to the supported range.</summary>
        [Theory]
        [InlineData(99f, 2.6f)]
        [InlineData(-99f, 0.6f)]
        public void ShouldClampZoomWhenOutOfRange(float delta, float expectedZoom)
        {
            CameraRig camera = NewCamera();

            camera.ZoomAt(640f, 360f, delta);

            Assert.Equal(expectedZoom, camera.Zoom, 3);
        }

        /// <summary>Resizing a new mission recentres the camera and restores the default zoom.</summary>
        [Fact]
        public void ShouldResetViewWhenMissionIsResized()
        {
            CameraRig camera = NewCamera();
            camera.MoveTo(5f, 5f);
            camera.SetZoom(2.2f);

            camera.Resize(64, 50);

            Assert.Equal(32f, camera.CenterX, 3);
            Assert.Equal(25f, camera.CenterY, 3);
            Assert.Equal(CameraRig.DefaultZoom, camera.Zoom, 3);
            Assert.Equal(64, camera.MapWidth);
            Assert.Equal(50, camera.MapHeight);
        }

        /// <summary>Visible size shrinks as zoom grows.</summary>
        [Fact]
        public void ShouldShrinkVisibleAreaWhenZoomIncreases()
        {
            CameraRig camera = NewCamera();
            float before = camera.VisibleWidth;
            camera.SetZoom(2.5f);

            Assert.Equal(1280f / (32f * 2.5f), camera.VisibleWidth, 3);
            Assert.True(camera.VisibleWidth < before);
            Assert.Equal(32f * 2.5f, camera.PixelsPerTile, 3);
        }
    }
}
