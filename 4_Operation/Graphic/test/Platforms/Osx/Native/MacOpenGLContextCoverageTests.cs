// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MacOpenGLContextCoverageTests.cs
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

#if osxarm64 || osxarm || osxx64 || osx
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.Platforms.Osx.Native;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Osx.Native
{
    /// <summary>
    ///     Tests <see cref="MacOpenGLContext" /> without touching AppKit. The native calls are routed
    ///     through replaceable delegates so the class can be exercised on headless CI runners where
    ///     creating a real NSOpenGLView would abort the test host.
    /// </summary>
    public sealed class MacOpenGLContextCoverageTests : IDisposable
    {
        private readonly Func<string, IntPtr> _originalClassLookup = MacOpenGLContext.ClassLookup;
        private readonly Func<string, IntPtr> _originalSelectorLookup = MacOpenGLContext.SelectorLookup;
        private readonly Func<IntPtr, IntPtr, IntPtr> _originalSendMessage = MacOpenGLContext.SendMessage;
        private readonly Func<IntPtr, IntPtr, IntPtr, IntPtr> _originalSendMessageWithPointer = MacOpenGLContext.SendMessageWithPointer;
        private readonly Func<IntPtr, IntPtr, double, double, double, double, IntPtr, IntPtr> _originalSendMessageWithRectAndPointer = MacOpenGLContext.SendMessageWithRectAndPointer;
        private readonly Action<IntPtr, IntPtr, bool> _originalSendMessageWithBoolean = MacOpenGLContext.SendMessageWithBoolean;
        private readonly Action<IntPtr, IntPtr, IntPtr> _originalSendMessageWithPointerNoReturn = MacOpenGLContext.SendMessageWithPointerNoReturn;
        private readonly Action<IntPtr, IntPtr> _originalSendMessageNoReturn = MacOpenGLContext.SendMessageNoReturn;

        /// <summary>
        ///     The fake Objective-C runtime used by every test.
        /// </summary>
        private readonly FakeObjectiveCApi _api = new FakeObjectiveCApi();

        /// <summary>
        ///     The window passed to the context constructor.
        /// </summary>
        private readonly MacWindow _window = CreateWindow(320, 200, new IntPtr(0x1234));

        /// <summary>
        ///     Replaces the native Objective-C delegates with the fake runtime.
        /// </summary>
        public MacOpenGLContextCoverageTests()
        {
            MacOpenGLContext.ClassLookup = _api.Class;
            MacOpenGLContext.SelectorLookup = _api.Selector;
            MacOpenGLContext.SendMessage = _api.SendMessage;
            MacOpenGLContext.SendMessageWithPointer = _api.SendMessageWithPointer;
            MacOpenGLContext.SendMessageWithRectAndPointer = _api.SendMessageWithRectAndPointer;
            MacOpenGLContext.SendMessageWithBoolean = _api.SendMessageWithBoolean;
            MacOpenGLContext.SendMessageWithPointerNoReturn = _api.SendMessageWithPointerNoReturn;
            MacOpenGLContext.SendMessageNoReturn = _api.SendMessageNoReturn;
        }

        /// <summary>
        ///     Restores the native Objective-C delegates.
        /// </summary>
        public void Dispose()
        {
            MacOpenGLContext.ClassLookup = _originalClassLookup;
            MacOpenGLContext.SelectorLookup = _originalSelectorLookup;
            MacOpenGLContext.SendMessage = _originalSendMessage;
            MacOpenGLContext.SendMessageWithPointer = _originalSendMessageWithPointer;
            MacOpenGLContext.SendMessageWithRectAndPointer = _originalSendMessageWithRectAndPointer;
            MacOpenGLContext.SendMessageWithBoolean = _originalSendMessageWithBoolean;
            MacOpenGLContext.SendMessageWithPointerNoReturn = _originalSendMessageWithPointerNoReturn;
            MacOpenGLContext.SendMessageNoReturn = _originalSendMessageNoReturn;
        }

        /// <summary>
        ///     The constructor creates the pixel format, view and context through the Objective-C runtime.
        /// </summary>
        [Fact]
        public void Constructor_CreatesPixelFormatViewAndContext()
        {
            MacOpenGLContext context = new MacOpenGLContext(_window);

            Assert.NotEqual(IntPtr.Zero, context.PixelFormat);
            Assert.NotEqual(IntPtr.Zero, context.View);
            Assert.NotEqual(IntPtr.Zero, context.Context);
            Assert.Contains(_api.Calls, call => call.Contains("sel:alloc"));
            Assert.Contains(_api.Calls, call => call.Contains("sel:initWithAttributes:"));
            Assert.Contains(_api.Calls, call => call.Contains("sel:initWithFrame:pixelFormat:"));
            Assert.Contains(_api.Calls, call => call.Contains("sel:setWantsBestResolutionOpenGLSurface:"));
            Assert.Contains(_api.Calls, call => call.Contains("sel:setContentView:"));
            Assert.Contains(_api.Calls, call => call.Contains("sel:openGLContext"));
        }

        /// <summary>
        ///     MakeCurrent sends makeCurrentContext to the created context handle.
        /// </summary>
        [Fact]
        public void MakeCurrent_SendsMakeCurrentContextToContext()
        {
            MacOpenGLContext context = new MacOpenGLContext(_window);

            context.MakeCurrent();

            Assert.Contains(_api.Calls, call => call.Contains("sel:makeCurrentContext"));
        }

        /// <summary>
        ///     SwapBuffers sends flushBuffer to the created context handle.
        /// </summary>
        [Fact]
        public void SwapBuffers_SendsFlushBufferToContext()
        {
            MacOpenGLContext context = new MacOpenGLContext(_window);

            context.SwapBuffers();

            Assert.Contains(_api.Calls, call => call.Contains("sel:flushBuffer"));
        }

        /// <summary>
        ///     SetSwapInterval forwards the interval value through a native int pointer and
        ///     releases the temporary unmanaged buffer.
        /// </summary>
        [Fact]
        public void SetSwapInterval_SendsIntervalValueAndSwapParameter()
        {
            Action<IntPtr, IntPtr, IntPtr, long> original = MacOpenGLContext.SendMessageWithPointerAndLong;
            IntPtr capturedContext = IntPtr.Zero;
            IntPtr capturedSelector = IntPtr.Zero;
            int capturedInterval = -1;
            long capturedParameter = -1;
            try
            {
                MacOpenGLContext.SendMessageWithPointerAndLong = (contextHandle, selector, valuePointer, parameter) =>
                {
                    capturedContext = contextHandle;
                    capturedSelector = selector;
                    capturedInterval = Marshal.ReadInt32(valuePointer);
                    capturedParameter = parameter;
                };

                MacOpenGLContext context = new MacOpenGLContext(_window);
                context.SetSwapInterval(1);

                Assert.NotEqual(IntPtr.Zero, capturedContext);
                Assert.NotEqual(IntPtr.Zero, capturedSelector);
                Assert.Equal(1, capturedInterval);
                Assert.Equal(MacConstants.NsOpenGlContextParameterSwapInterval, capturedParameter);
            }
            finally
            {
                MacOpenGLContext.SendMessageWithPointerAndLong = original;
            }
        }

        /// <summary>
        ///     Creates a <see cref="MacWindow" /> without running the native constructor.
        /// </summary>
        /// <param name="width">The window width.</param>
        /// <param name="height">The window height.</param>
        /// <param name="handle">The native window handle.</param>
        /// <returns>The window.</returns>
        private static MacWindow CreateWindow(int width, int height, IntPtr handle)
        {
            MacWindow window = (MacWindow) RuntimeHelpers.GetUninitializedObject(typeof(MacWindow));
            SetBackingField(window, "<Width>k__BackingField", width);
            SetBackingField(window, "<Height>k__BackingField", height);
            SetBackingField(window, "<Title>k__BackingField", "coverage");
            SetBackingField(window, "<Handle>k__BackingField", handle);
            return window;
        }

        /// <summary>
        ///     Sets an auto-property backing field through reflection.
        /// </summary>
        /// <param name="target">The target object.</param>
        /// <param name="name">The backing field name.</param>
        /// <param name="value">The new value.</param>
        private static void SetBackingField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(target, value);
        }

        /// <summary>
        ///     Records the Objective-C messages sent by <see cref="MacOpenGLContext" />.
        /// </summary>
        private sealed class FakeObjectiveCApi
        {
            /// <summary>
            ///     The recorded calls.
            /// </summary>
            internal readonly List<string> Calls = new List<string>();

            /// <summary>
            ///     Names of the handles created by the fake runtime.
            /// </summary>
            private readonly Dictionary<IntPtr, string> _names = new Dictionary<IntPtr, string>();

            /// <summary>
            ///     The next handle value.
            /// </summary>
            private int _nextHandle = 0x100;

            /// <summary>
            ///     Resolves an Objective-C class.
            /// </summary>
            /// <param name="name">The class name.</param>
            /// <returns>The fake class handle.</returns>
            internal IntPtr Class(string name) => Handle("class:" + name);

            /// <summary>
            ///     Resolves an Objective-C selector.
            /// </summary>
            /// <param name="name">The selector name.</param>
            /// <returns>The fake selector handle.</returns>
            internal IntPtr Selector(string name) => Handle("sel:" + name);

            /// <summary>
            ///     Sends a message without arguments.
            /// </summary>
            internal IntPtr SendMessage(IntPtr receiver, IntPtr selector)
            {
                Record(receiver, selector);
                return Handle("result");
            }

            /// <summary>
            ///     Sends a message with one pointer argument.
            /// </summary>
            internal IntPtr SendMessageWithPointer(IntPtr receiver, IntPtr selector, IntPtr argument)
            {
                Record(receiver, selector, argument);
                return Handle("result");
            }

            /// <summary>
            ///     Sends initWithFrame:pixelFormat:.
            /// </summary>
            internal IntPtr SendMessageWithRectAndPointer(IntPtr receiver, IntPtr selector, double x, double y, double width, double height, IntPtr argument)
            {
                Record(receiver, selector, argument);
                return Handle("view");
            }

            /// <summary>
            ///     Sends a message with a Boolean argument.
            /// </summary>
            internal void SendMessageWithBoolean(IntPtr receiver, IntPtr selector, bool value) => Record(receiver, selector);

            /// <summary>
            ///     Sends a message with one pointer argument and no return value.
            /// </summary>
            internal void SendMessageWithPointerNoReturn(IntPtr receiver, IntPtr selector, IntPtr argument) => Record(receiver, selector, argument);

            /// <summary>
            ///     Sends a message without arguments and without a return value.
            /// </summary>
            internal void SendMessageNoReturn(IntPtr receiver, IntPtr selector) => Record(receiver, selector);

            /// <summary>
            ///     Creates and names a fake handle.
            /// </summary>
            /// <param name="name">The handle name.</param>
            /// <returns>The fake handle.</returns>
            private IntPtr Handle(string name)
            {
                IntPtr handle = new IntPtr(_nextHandle++);
                _names[handle] = name;
                return handle;
            }

            /// <summary>
            ///     Records a message call.
            /// </summary>
            private void Record(IntPtr receiver, IntPtr selector, params IntPtr[] arguments)
            {
                string call = Name(receiver) + "->" + Name(selector);
                if (arguments.Length > 0)
                {
                    call += "(" + Name(arguments[0]) + ")";
                }

                Calls.Add(call);
            }

            /// <summary>
            ///     Resolves the name of a handle.
            /// </summary>
            private string Name(IntPtr handle) => _names.TryGetValue(handle, out string name) ? name : handle.ToString("X");
        }
    }
}
#endif
