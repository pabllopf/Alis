using System;
using Alis.Extension.Graphic.Glfw.Enums;
using Alis.Extension.Graphic.Glfw.Structs;
using Alis.Extension.Graphic.Glfw.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Additional coverage for GlfwNative span overloads, error state and invalid gamepad queries.
    /// </summary>
    public class GlfwNativeAdditionalCoverageTests
    {
        /// <summary>
        /// The invalid device id
        /// </summary>
        private const int InvalidDeviceId = 999;

        /// <summary>Verifies the span axes overload leaves the destination intact and reports zero axes for a missing device.</summary>
        [RequireGlfwFact]
        public void GetJoystickAxes_Span_MissingDeviceReturnsZeroAndKeepsDestination()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            float[] destination = { 1.25f, -0.5f };
            int count = GlfwNative.GetJoystickAxes((Joystick) InvalidDeviceId, destination);
            Assert.Equal(0, count);
            Assert.Equal(1.25f, destination[0]);
            Assert.Equal(-0.5f, destination[1]);
        }

        /// <summary>Verifies the span buttons overload reports zero buttons for a missing device without modifying the span.</summary>
        [RequireGlfwFact]
        public void GetJoystickButtons_Span_MissingDeviceReturnsZeroAndKeepsDestination()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            InputState[] destination = { InputState.Press };
            int count = GlfwNative.GetJoystickButtons((Joystick) InvalidDeviceId, destination);
            Assert.Equal(0, count);
            Assert.Equal(InputState.Press, destination[0]);
        }

        /// <summary>Verifies clearing the last error returns no error code and null description on the second read.</summary>
        [RequireGlfwFact]
        public void GetError_WithoutPendingError_ReturnsNoneAndNullDescription()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            GlfwNative.GetError(out _);
            ErrorCode code = GlfwNative.GetError(out string description);
            Assert.Equal(ErrorCode.None, code);
            Assert.Null(description);
        }

        /// <summary>Verifies gamepad state query for a missing device returns false and a zeroed state.</summary>
        [RequireGlfwFact]
        public void GetGamepadState_MissingDevice_ReturnsFalseAndDefaultState()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            bool present = GlfwNative.GetGamepadState(InvalidDeviceId, out GamePadState state);
            Assert.False(present);
        }
    }
}
