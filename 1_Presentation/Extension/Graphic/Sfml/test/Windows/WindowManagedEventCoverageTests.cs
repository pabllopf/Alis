using System;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Windows
{
    /// <summary>
    ///     Covers the managed event dispatch and handler invocation paths of
    ///     <see cref="Window" /> without requiring the native CSFML library.
    /// </summary>
    public class WindowManagedEventCoverageTests
    {
        private sealed class TestWindow : Window
        {
            public TestWindow(IntPtr pointer) : base(pointer, 0)
            {
            }
        }

        /// <summary>
        ///     Verifies null handler invocation helpers are safe no-ops.
        /// </summary>
        [Fact]
        public void InvokeEventHandler_WithNullHandlers_DoesNotThrow()
        {
            TestWindow window = new TestWindow(IntPtr.Zero);

            Assert.Null(Record.Exception(() => window.InvokeEventHandler(null)));
            Assert.Null(Record.Exception(() => window.InvokeEventHandler<EventArgs>(null, EventArgs.Empty)));
        }

        /// <summary>
        ///     Verifies non-null handler helpers pass sender and arguments through.
        /// </summary>
        [Fact]
        public void InvokeEventHandler_WithHandlers_ForwardsSenderAndArguments()
        {
            TestWindow window = new TestWindow(IntPtr.Zero);
            bool plainCalled = false;
            bool genericCalled = false;
            EventArgs expected = new EventArgs();

            window.InvokeEventHandler((sender, args) =>
            {
                plainCalled = true;
                Assert.Same(window, sender);
                Assert.Same(EventArgs.Empty, args);
            });
            window.InvokeEventHandler<EventArgs>((sender, args) =>
            {
                genericCalled = true;
                Assert.Same(window, sender);
                Assert.Same(expected, args);
            }, expected);

            Assert.True(plainCalled);
            Assert.True(genericCalled);
        }

        /// <summary>
        ///     Verifies window lifecycle and keyboard events reach their registered handlers.
        /// </summary>
        [Fact]
        public void CallEventHandler_WindowAndKeyboardEvents_InvokeHandlers()
        {
            TestWindow window = new TestWindow(IntPtr.Zero);
            int calls = 0;
            window.Closed += (s, e) => calls++;
            window.Resized += (s, e) => { Assert.NotNull(e); calls++; };
            window.LostFocus += (s, e) => calls++;
            window.GainedFocus += (s, e) => calls++;
            window.TextEntered += (s, e) => { Assert.NotNull(e); calls++; };
            window.KeyPressed += (s, e) => { Assert.NotNull(e); calls++; };
            window.KeyReleased += (s, e) => { Assert.NotNull(e); calls++; };

            window.CallEventHandler(new Event { Type = EventType.Closed });
            window.CallEventHandler(new Event { Type = EventType.Resized });
            window.CallEventHandler(new Event { Type = EventType.LostFocus });
            window.CallEventHandler(new Event { Type = EventType.GainedFocus });
            window.CallEventHandler(new Event { Type = EventType.TextEntered });
            window.CallEventHandler(new Event { Type = EventType.KeyPressed });
            window.CallEventHandler(new Event { Type = EventType.KeyReleased });

            Assert.Equal(7, calls);
        }

        /// <summary>
        ///     Verifies mouse events reach their registered handlers.
        /// </summary>
        [Fact]
        public void CallEventHandler_MouseEvents_InvokeHandlers()
        {
            TestWindow window = new TestWindow(IntPtr.Zero);
            int calls = 0;
            window.MouseWheelMoved += (s, e) => { Assert.NotNull(e); calls++; };
            window.MouseWheelScrolled += (s, e) => { Assert.NotNull(e); calls++; };
            window.MouseButtonPressed += (s, e) => { Assert.NotNull(e); calls++; };
            window.MouseButtonReleased += (s, e) => { Assert.NotNull(e); calls++; };
            window.MouseMoved += (s, e) => { Assert.NotNull(e); calls++; };
            window.MouseEntered += (s, e) => calls++;
            window.MouseLeft += (s, e) => calls++;

            window.CallEventHandler(new Event { Type = EventType.MouseWheelMoved });
            window.CallEventHandler(new Event { Type = EventType.MouseWheelScrolled });
            window.CallEventHandler(new Event { Type = EventType.MouseButtonPressed });
            window.CallEventHandler(new Event { Type = EventType.MouseButtonReleased });
            window.CallEventHandler(new Event { Type = EventType.MouseMoved });
            window.CallEventHandler(new Event { Type = EventType.MouseEntered });
            window.CallEventHandler(new Event { Type = EventType.MouseLeft });

            Assert.Equal(7, calls);
        }

        /// <summary>
        ///     Verifies joystick, touch and sensor events reach their registered handlers.
        /// </summary>
        [Fact]
        public void CallEventHandler_JoystickTouchAndSensorEvents_InvokeHandlers()
        {
            TestWindow window = new TestWindow(IntPtr.Zero);
            int calls = 0;
            window.JoystickButtonPressed += (s, e) => { Assert.NotNull(e); calls++; };
            window.JoystickButtonReleased += (s, e) => { Assert.NotNull(e); calls++; };
            window.JoystickMoved += (s, e) => { Assert.NotNull(e); calls++; };
            window.JoystickConnected += (s, e) => { Assert.NotNull(e); calls++; };
            window.JoystickDisconnected += (s, e) => { Assert.NotNull(e); calls++; };
            window.TouchBegan += (s, e) => { Assert.NotNull(e); calls++; };
            window.TouchMoved += (s, e) => { Assert.NotNull(e); calls++; };
            window.TouchEnded += (s, e) => { Assert.NotNull(e); calls++; };
            window.SensorChanged += (s, e) => { Assert.NotNull(e); calls++; };

            window.CallEventHandler(new Event { Type = EventType.JoystickButtonPressed });
            window.CallEventHandler(new Event { Type = EventType.JoystickButtonReleased });
            window.CallEventHandler(new Event { Type = EventType.JoystickMoved });
            window.CallEventHandler(new Event { Type = EventType.JoystickConnected });
            window.CallEventHandler(new Event { Type = EventType.JoystickDisconnected });
            window.CallEventHandler(new Event { Type = EventType.TouchBegan });
            window.CallEventHandler(new Event { Type = EventType.TouchMoved });
            window.CallEventHandler(new Event { Type = EventType.TouchEnded });
            window.CallEventHandler(new Event { Type = EventType.SensorChanged });

            Assert.Equal(9, calls);
        }

        /// <summary>
        ///     Verifies events without handlers or unknown event types are ignored safely.
        /// </summary>
        [Fact]
        public void CallEventHandler_WithoutHandlersOrUnknownType_DoesNotThrow()
        {
            TestWindow window = new TestWindow(IntPtr.Zero);

            Assert.Null(Record.Exception(() => window.CallEventHandler(new Event { Type = EventType.Closed })));
            Assert.Null(Record.Exception(() => window.CallEventHandler(new Event { Type = EventType.KeyPressed })));
            Assert.Null(Record.Exception(() => window.CallEventHandler(new Event { Type = EventType.MouseMoved })));
            Assert.Null(Record.Exception(() => window.CallEventHandler(new Event { Type = EventType.JoystickMoved })));
            Assert.Null(Record.Exception(() => window.CallEventHandler(new Event { Type = EventType.TouchBegan })));
            Assert.Null(Record.Exception(() => window.CallEventHandler(new Event { Type = (EventType) 999 })));
        }
    }
}
