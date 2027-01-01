// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:WindowEventIsolationCoverageTests.cs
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
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Windows
{
    /// <summary>
    ///     Verifies event dispatch on <see cref="Window" /> invokes only the matching handler family.
    /// </summary>
    public class WindowEventIsolationCoverageTests
    {
        /// <summary>
        ///     Test window binding an empty native pointer.
        /// </summary>
        private sealed class TestWindow : Window
        {
            /// <summary>
            ///     Initializes the test window with a zero pointer.
            /// </summary>
            public TestWindow() : base(IntPtr.Zero, 0)
            {
            }
        }

        /// <summary>
        ///     Verifies dispatching a window lifecycle event does not invoke keyboard, mouse, joystick or touch handlers.
        /// </summary>
        [Fact]
        public void ShouldInvokeOnlyWindowLifecycleHandlerWhenClosedEventIsDispatched()
        {
            TestWindow window = new TestWindow();
            int closedCalls = 0;
            int keyCalls = 0;
            int mouseCalls = 0;
            int joystickCalls = 0;
            int touchCalls = 0;
            int sensorCalls = 0;

            window.Closed += (sender, args) => closedCalls++;
            window.KeyPressed += (sender, args) => keyCalls++;
            window.MouseMoved += (sender, args) => mouseCalls++;
            window.JoystickMoved += (sender, args) => joystickCalls++;
            window.TouchBegan += (sender, args) => touchCalls++;
            window.SensorChanged += (sender, args) => sensorCalls++;

            window.CallEventHandler(new Event { Type = EventType.Closed });

            Assert.Equal(1, closedCalls);
            Assert.Equal(0, keyCalls);
            Assert.Equal(0, mouseCalls);
            Assert.Equal(0, joystickCalls);
            Assert.Equal(0, touchCalls);
            Assert.Equal(0, sensorCalls);
        }

        /// <summary>
        ///     Verifies dispatching a touch event invokes only the touch handler with the window as sender.
        /// </summary>
        [Fact]
        public void ShouldInvokeOnlyTouchHandlerWhenTouchEventIsDispatched()
        {
            TestWindow window = new TestWindow();
            int touchCalls = 0;
            int sensorCalls = 0;
            int mouseCalls = 0;
            object actualSender = null;

            window.TouchBegan += (sender, args) =>
            {
                actualSender = sender;
                touchCalls++;
            };
            window.SensorChanged += (sender, args) => sensorCalls++;
            window.MouseMoved += (sender, args) => mouseCalls++;

            window.CallEventHandler(new Event { Type = EventType.TouchBegan });

            Assert.Equal(1, touchCalls);
            Assert.Same(window, actualSender);
            Assert.Equal(0, sensorCalls);
            Assert.Equal(0, mouseCalls);
        }
    }
}
