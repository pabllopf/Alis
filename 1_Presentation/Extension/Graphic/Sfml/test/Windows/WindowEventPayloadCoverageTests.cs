using System;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Windows
{
    /// <summary>
    ///     Verifies event payload propagation from native event records to subscribed handlers on <see cref="Window" />.
    /// </summary>
    public class WindowEventPayloadCoverageTests
    {
        private sealed class TestWindow : Window
        {
            public TestWindow() : base(IntPtr.Zero, 0)
            {
            }
        }

        /// <summary>
        ///     Verifies lifecycle, text and key event payloads reach handlers with the window as sender.
        /// </summary>
        [Fact]
        public void ShouldForwardWindowTextAndKeyEventPayloads()
        {
            TestWindow window = new TestWindow();
            SizeEventArgs resized = null;
            TextEventArgs text = null;
            KeyEventArgs pressed = null;
            KeyEventArgs released = null;
            bool closed = false;
            bool lostFocus = false;
            bool gainedFocus = false;

            window.Closed += (sender, args) =>
            {
                Assert.Same(window, sender);
                closed = true;
            };
            window.Resized += (sender, args) => resized = args;
            window.LostFocus += (sender, args) => lostFocus = true;
            window.GainedFocus += (sender, args) => gainedFocus = true;
            window.TextEntered += (sender, args) => text = args;
            window.KeyPressed += (sender, args) => pressed = args;
            window.KeyReleased += (sender, args) => released = args;

            window.CallEventHandler(new Event {Type = EventType.Closed});
            window.CallEventHandler(new Event {Type = EventType.Resized, Size = new SizeEvent {Width = 640, Height = 480}});
            window.CallEventHandler(new Event {Type = EventType.LostFocus});
            window.CallEventHandler(new Event {Type = EventType.GainedFocus});
            window.CallEventHandler(new Event {Type = EventType.TextEntered, Text = new TextEvent {Unicode = 241}});
            window.CallEventHandler(new Event
            {
                Type = EventType.KeyPressed,
                Key = new KeyEvent {Code = Keyboard.Key.A, Alt = 1, Control = 0, Shift = 1, System = 0}
            });
            window.CallEventHandler(new Event
            {
                Type = EventType.KeyReleased,
                Key = new KeyEvent {Code = Keyboard.Key.Z, Alt = 0, Control = 1, Shift = 0, System = 1}
            });

            Assert.True(closed);
            Assert.True(lostFocus);
            Assert.True(gainedFocus);
            Assert.Equal(640u, resized.Width);
            Assert.Equal(480u, resized.Height);
            Assert.Equal("ñ", text.Unicode);
            Assert.Equal(Keyboard.Key.A, pressed.Code);
            Assert.True(pressed.Alt);
            Assert.False(pressed.Control);
            Assert.True(pressed.Shift);
            Assert.False(pressed.System);
            Assert.Equal(Keyboard.Key.Z, released.Code);
            Assert.False(released.Alt);
            Assert.True(released.Control);
            Assert.False(released.Shift);
            Assert.True(released.System);
        }

        /// <summary>
        ///     Verifies mouse event payloads reach handlers and retain their field values.
        /// </summary>
        [Fact]
        public void ShouldForwardMouseEventPayloads()
        {
            TestWindow window = new TestWindow();
            MouseWheelEventArgs wheel = null;
            MouseWheelScrollEventArgs scroll = null;
            MouseButtonEventArgs pressed = null;
            MouseButtonEventArgs released = null;
            MouseMoveEventArgs moved = null;
            bool entered = false;
            bool left = false;

            window.MouseWheelMoved += (sender, args) => wheel = args;
            window.MouseWheelScrolled += (sender, args) => scroll = args;
            window.MouseButtonPressed += (sender, args) => pressed = args;
            window.MouseButtonReleased += (sender, args) => released = args;
            window.MouseMoved += (sender, args) => moved = args;
            window.MouseEntered += (sender, args) => entered = true;
            window.MouseLeft += (sender, args) => left = true;

            window.CallEventHandler(new Event
            {
                Type = EventType.MouseWheelMoved,
                MouseWheel = new MouseWheelEvent {Delta = -3, X = 11, Y = 22}
            });
            window.CallEventHandler(new Event
            {
                Type = EventType.MouseWheelScrolled,
                MouseWheelScroll = new MouseWheelScrollEvent
                    {Wheel = Mouse.Wheel.HorizontalWheel, Delta = 1.5f, X = 33, Y = 44}
            });
            window.CallEventHandler(new Event
            {
                Type = EventType.MouseButtonPressed,
                MouseButton = new MouseButtonEvent {Button = Mouse.Button.Left, X = 55, Y = 66}
            });
            window.CallEventHandler(new Event
            {
                Type = EventType.MouseButtonReleased,
                MouseButton = new MouseButtonEvent {Button = Mouse.Button.Right, X = 77, Y = 88}
            });
            window.CallEventHandler(new Event
            {
                Type = EventType.MouseMoved,
                MouseMove = new MouseMoveEvent {X = 99, Y = 111}
            });
            window.CallEventHandler(new Event {Type = EventType.MouseEntered});
            window.CallEventHandler(new Event {Type = EventType.MouseLeft});

            Assert.Equal(-3, wheel.Delta);
            Assert.Equal(11, wheel.X);
            Assert.Equal(22, wheel.Y);
            Assert.Equal(Mouse.Wheel.HorizontalWheel, scroll.Wheel);
            Assert.Equal(1.5f, scroll.Delta);
            Assert.Equal(33, scroll.X);
            Assert.Equal(44, scroll.Y);
            Assert.Equal(Mouse.Button.Left, pressed.Button);
            Assert.Equal(55, pressed.X);
            Assert.Equal(66, pressed.Y);
            Assert.Equal(Mouse.Button.Right, released.Button);
            Assert.Equal(77, released.X);
            Assert.Equal(88, released.Y);
            Assert.Equal(99, moved.X);
            Assert.Equal(111, moved.Y);
            Assert.True(entered);
            Assert.True(left);
        }

        /// <summary>
        ///     Verifies joystick, touch and sensor payloads reach handlers and retain their field values.
        /// </summary>
        [Fact]
        public void ShouldForwardJoystickTouchAndSensorPayloads()
        {
            TestWindow window = new TestWindow();
            JoystickButtonEventArgs buttonPressed = null;
            JoystickButtonEventArgs buttonReleased = null;
            JoystickMoveEventArgs moved = null;
            JoystickConnectEventArgs connected = null;
            JoystickConnectEventArgs disconnected = null;
            TouchEventArgs began = null;
            TouchEventArgs movedTouch = null;
            TouchEventArgs ended = null;
            SensorEventArgs sensor = null;

            window.JoystickButtonPressed += (sender, args) => buttonPressed = args;
            window.JoystickButtonReleased += (sender, args) => buttonReleased = args;
            window.JoystickMoved += (sender, args) => moved = args;
            window.JoystickConnected += (sender, args) => connected = args;
            window.JoystickDisconnected += (sender, args) => disconnected = args;
            window.TouchBegan += (sender, args) => began = args;
            window.TouchMoved += (sender, args) => movedTouch = args;
            window.TouchEnded += (sender, args) => ended = args;
            window.SensorChanged += (sender, args) => sensor = args;

            window.CallEventHandler(new Event
            {
                Type = EventType.JoystickButtonPressed,
                JoystickButton = new JoystickButtonEvent {JoystickId = 1, Button = 2}
            });
            window.CallEventHandler(new Event
            {
                Type = EventType.JoystickButtonReleased,
                JoystickButton = new JoystickButtonEvent {JoystickId = 3, Button = 4}
            });
            window.CallEventHandler(new Event
            {
                Type = EventType.JoystickMoved,
                JoystickMove = new JoystickMoveEvent {JoystickId = 5, Axis = Joystick.Axis.Y, Position = 0.75f}
            });
            window.CallEventHandler(new Event
            {
                Type = EventType.JoystickConnected,
                JoystickConnect = new JoystickConnectEvent {JoystickId = 6}
            });
            window.CallEventHandler(new Event
            {
                Type = EventType.JoystickDisconnected,
                JoystickConnect = new JoystickConnectEvent {JoystickId = 7}
            });
            window.CallEventHandler(new Event
            {
                Type = EventType.TouchBegan,
                Touch = new TouchEvent {Finger = 8, X = 10, Y = 20}
            });
            window.CallEventHandler(new Event
            {
                Type = EventType.TouchMoved,
                Touch = new TouchEvent {Finger = 9, X = 30, Y = 40}
            });
            window.CallEventHandler(new Event
            {
                Type = EventType.TouchEnded,
                Touch = new TouchEvent {Finger = 10, X = 50, Y = 60}
            });
            window.CallEventHandler(new Event
            {
                Type = EventType.SensorChanged,
                Sensor = new SensorEvent {Type = Sensor.Type.Accelerometer, X = 1.25f, Y = 2.5f, Z = 3.75f}
            });

            Assert.Equal(1u, buttonPressed.JoystickId);
            Assert.Equal(2u, buttonPressed.Button);
            Assert.Equal(3u, buttonReleased.JoystickId);
            Assert.Equal(4u, buttonReleased.Button);
            Assert.Equal(5u, moved.JoystickId);
            Assert.Equal(Joystick.Axis.Y, moved.Axis);
            Assert.Equal(0.75f, moved.Position);
            Assert.Equal(6u, connected.JoystickId);
            Assert.Equal(7u, disconnected.JoystickId);
            Assert.Equal(8u, began.Finger);
            Assert.Equal(10, began.X);
            Assert.Equal(20, began.Y);
            Assert.Equal(9u, movedTouch.Finger);
            Assert.Equal(30, movedTouch.X);
            Assert.Equal(40, movedTouch.Y);
            Assert.Equal(10u, ended.Finger);
            Assert.Equal(50, ended.X);
            Assert.Equal(60, ended.Y);
            Assert.Equal(Sensor.Type.Accelerometer, sensor.Type);
            Assert.Equal(1.25f, sensor.X);
            Assert.Equal(2.5f, sensor.Y);
            Assert.Equal(3.75f, sensor.Z);
        }
    }
}
