// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:WebAssemblyPlatform.cs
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
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Runtime.CompilerServices;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Graphic.OpenGL;

namespace Alis.Core.Graphic.Platforms.Web
{
    /// <summary>
    ///     WebAssembly platform controller implementing INativePlatform interface
    ///     Provides full support for graphics, input handling, and window management
    ///     in WebAssembly environments for cross-platform game development.
    /// </summary>
    
    public class WebAssemblyPlatform : INativePlatform, ISpanNativePlatform, IModifierKeySource, ICursorVisibilityPlatform, IWindowModePlatform, IKeyTransitionSource, IMouseButtonTransitionSource
    {
        /// <summary>Most recently created platform used by unmanaged input callbacks.</summary>
        private static WebAssemblyPlatform s_current;

        /// <summary>
        /// The window width
        /// </summary>
        internal int _windowWidth;
        /// <summary>
        /// The window height
        /// </summary>
        internal int _windowHeight;

        /// <summary>
        /// The is window visible
        /// </summary>
        private bool _isWindowVisible;
        /// <summary>
        /// The window should close
        /// </summary>
        private bool _windowShouldClose;

        /// <summary>
        /// The zero
        /// </summary>
        private IntPtr _eglDisplay = IntPtr.Zero;
        /// <summary>
        /// The zero
        /// </summary>
        private IntPtr _eglContext = IntPtr.Zero;
        /// <summary>
        /// The zero
        /// </summary>
        private IntPtr _eglSurface = IntPtr.Zero;
        /// <summary>
        /// The zero
        /// </summary>
        /// <summary>
        /// The key states
        /// </summary>
        internal readonly Dictionary<ConsoleKey, bool> _keyStates;
        /// <summary>
        /// The key pressed queue
        /// </summary>
        internal readonly Queue<ConsoleKey> _keyPressedQueue;
        /// <summary>
        /// The key transitions
        /// </summary>
        private readonly Queue<KeyValuePair<ConsoleKey, bool>> _keyTransitions;
        /// <summary>
        /// The mouse button transitions
        /// </summary>
        private readonly Queue<KeyValuePair<int, bool>> _mouseButtonTransitions;
        /// <summary>
        /// The input character builder
        /// </summary>
        internal readonly StringBuilder _inputCharacterBuilder;
        /// <summary>
        /// The mouse
        /// </summary>
        internal int _mouseX;
        /// <summary>
        /// The mouse
        /// </summary>
        internal int _mouseY;
        /// <summary>
        /// The mouse buttons
        /// </summary>
        internal readonly bool[] _mouseButtons; // [left, right, middle, aux1, aux2]
        /// <summary>
        /// The mouse wheel delta
        /// </summary>
        internal float _mouseWheelDelta;
        /// <summary>
        /// Wheel delta saved when <see cref="PollEvents"/> runs so the frame can still consume it.
        /// </summary>
        private float _polledMouseWheelDelta;
        /// <summary>
        /// The gamepad states
        /// </summary>
        internal readonly Dictionary<int, GamepadState> _gamepadStates;
        /// <summary>
        /// The is initialized
        /// </summary>
        private bool _isInitialized;

        /// <summary>
        ///     Initializes a new instance of the WebAssemblyPlatform class
        /// </summary>
        public WebAssemblyPlatform()
        {
            _windowWidth = 800;
            _windowHeight = 600;
            _isWindowVisible = false;
            _windowShouldClose = false;
            _isInitialized = false;

            _keyStates = new Dictionary<ConsoleKey, bool>();
            _keyPressedQueue = new Queue<ConsoleKey>();
            _keyTransitions = new Queue<KeyValuePair<ConsoleKey, bool>>();
            _mouseButtonTransitions = new Queue<KeyValuePair<int, bool>>();
            _inputCharacterBuilder = new StringBuilder();
            _mouseButtons = new bool[5] { false, false, false, false, false };
            _mouseWheelDelta = 0.0f;
            _gamepadStates = new Dictionary<int, GamepadState>();

            InitializeDefaultKeyStates();
        }

        /// <summary>
        ///     Initializes default key states for all console keys
        /// </summary>
        internal void InitializeDefaultKeyStates()
        {
            _keyStates.Clear();
#if NET5_0_OR_GREATER
            foreach (ConsoleKey key in Enum.GetValues<ConsoleKey>())
            {
                _keyStates[key] = false;
            }
#else
            foreach (ConsoleKey key in Enum.GetValues(typeof(ConsoleKey)))
            {
                _keyStates[key] = false;
            }
#endif
        }

        /// <summary>
        ///     Initializes the window and EGL context with specified dimensions and title
        /// </summary>
        public bool Initialize(int width, int height, string title) => Initialize(width, height, title, null);

        /// <summary>
        ///     True when running inside a browser WebAssembly runtime.
        /// </summary>
        private static void SetCurrent(WebAssemblyPlatform platform) => s_current = platform;

        /// <summary>
        /// Ises the browser runtime
        /// </summary>
        /// <returns>The bool</returns>
        private static bool IsBrowserRuntime()
        {
#if NET5_0_OR_GREATER
            return OperatingSystem.IsBrowser();
#else
            return false;
#endif
        }

        /// <summary>
        ///     Initializes the window and EGL context with dimensions, title, and icon
        /// </summary>
        [ExcludeFromCodeCoverage]
        public bool Initialize(int width, int height, string title, string iconPath)
        {
            SetCurrent(this);
            if (_isInitialized)
            {
                return true;
            }

            if (IsBrowserRuntime())
            {
                EmscriptenWeb.InstallWebGLContextCallbacks();
                EmscriptenWeb.SyncCanvasToViewport();
                _windowWidth = Math.Max(1, EmscriptenWeb.GetViewportWidth());
                _windowHeight = Math.Max(1, EmscriptenWeb.GetViewportHeight());
            }
            else
            {
                _windowWidth = width;
                _windowHeight = height;
            }

            InitializeEglContext();
            RegisterInputEvents();
            _isInitialized = true;
            return true;
        }

        /// <summary>
        ///     Initializes the EGL rendering context for WebAssembly
        /// </summary>
        [ExcludeFromCodeCoverage]
        internal void InitializeEglContext()
        {
            _eglDisplay = EGL.GetDisplay(IntPtr.Zero);
            if (_eglDisplay == IntPtr.Zero)
            {
                throw new InvalidOperationException("Failed to get EGL display");
            }

            if (!EGL.Initialize(_eglDisplay, out _, out _))
            {
                throw new InvalidOperationException("Failed to initialize EGL");
            }

            if (!EGL.BindApi(EGL.EGL_OPENGL_ES_API))
            {
                throw new InvalidOperationException("Failed to bind OpenGL ES API");
            }

            int[] configAttributes = new int[]
            {
                EGL.EGL_RED_SIZE, 8,
                EGL.EGL_GREEN_SIZE, 8,
                EGL.EGL_BLUE_SIZE, 8,
                EGL.EGL_DEPTH_SIZE, 24,
                EGL.EGL_STENCIL_SIZE, 8,
                EGL.EGL_SURFACE_TYPE, EGL.EGL_WINDOW_BIT,
                EGL.EGL_RENDERABLE_TYPE, EGL.EGL_OPENGL_ES3_BIT,
                EGL.EGL_SAMPLES, 4,
                EGL.EGL_NONE
            };

            IntPtr config = IntPtr.Zero;
            IntPtr configSize = new IntPtr(1);
            IntPtr numConfig = IntPtr.Zero;

            if (!EGL.ChooseConfig(_eglDisplay, configAttributes, ref config, configSize, ref numConfig))
            {
                throw new InvalidOperationException("Failed to choose EGL config");
            }

            int[] contextAttributes = new int[]
            {
                EGL.EGL_CONTEXT_CLIENT_VERSION, 3,
                EGL.EGL_NONE
            };

            _eglContext = EGL.CreateContext(_eglDisplay, config, IntPtr.Zero, contextAttributes);
            if (_eglContext == IntPtr.Zero)
            {
                throw new InvalidOperationException("Failed to create EGL context");
            }

            _eglSurface = EGL.CreateWindowSurface(_eglDisplay, config, IntPtr.Zero, IntPtr.Zero);
            if (_eglSurface == IntPtr.Zero)
            {
                throw new InvalidOperationException("Failed to create EGL window surface");
            }

            if (!EGL.MakeCurrent(_eglDisplay, _eglSurface, _eglSurface, _eglContext))
            {
                throw new InvalidOperationException("Failed to make EGL context current");
            }

            Gl.WebGLMode = true;
        }

        /// <summary>
        ///     Registers input event handlers for keyboard, mouse, and gamepad
        /// </summary>
        [ExcludeFromCodeCoverage]
        internal void RegisterInputEvents()
        {
            RegisterKeyboardEvents();
            RegisterMouseEvents();
            RegisterGamepadEvents();
            RegisterWindowEvents();
        }

        /// <summary>
        ///     Registers keyboard event listeners via JavaScript interop
        /// </summary>
        [ExcludeFromCodeCoverage]
        [SuppressMessage("SonarAnalyzer.CSharp", "S6640", Justification = "Unmanaged function pointers are required for browser callback interop")]
#if NET5_0_OR_GREATER
        internal unsafe void RegisterKeyboardEvents()
        {
            EmscriptenWeb.RegisterKeyboardCallbacks(
                (IntPtr) (delegate* unmanaged[Cdecl]<int, int, void>) &OnKeyDownStatic,
                (IntPtr) (delegate* unmanaged[Cdecl]<int, int, void>) &OnKeyUpStatic,
                (IntPtr) (delegate* unmanaged[Cdecl]<uint, void>) &OnCharInputStatic
            );
        }

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void OnKeyDownStatic(int keyCode, int location) => s_current?.OnKeyDown(keyCode, location);

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void OnKeyUpStatic(int keyCode, int location) => s_current?.OnKeyUp(keyCode, location);

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void OnCharInputStatic(uint charCode) => s_current?.OnCharInput(charCode);
#else
        internal void RegisterKeyboardEvents()
        {
            EmscriptenWeb.RegisterKeyboardCallbacks(
                Marshal.GetFunctionPointerForDelegate((KeyEventDelegate) OnKeyDown),
                Marshal.GetFunctionPointerForDelegate((KeyEventDelegate) OnKeyUp),
                Marshal.GetFunctionPointerForDelegate((KeyCharDelegate) OnCharInput));
        }
#endif

        /// <summary>
        ///     Registers mouse event listeners via JavaScript interop
        /// </summary>
        [ExcludeFromCodeCoverage]
        [SuppressMessage("SonarAnalyzer.CSharp", "S6640", Justification = "Unmanaged function pointers are required for browser callback interop")]
#if NET5_0_OR_GREATER
        internal unsafe void RegisterMouseEvents()
        {
            EmscriptenWeb.RegisterMouseCallbacks(
                (IntPtr) (delegate* unmanaged[Cdecl]<int, int, int, int, void>) &OnMouseMoveStatic,
                (IntPtr) (delegate* unmanaged[Cdecl]<int, int, int, int, int, void>) &OnMouseDownStatic,
                (IntPtr) (delegate* unmanaged[Cdecl]<int, int, int, int, int, void>) &OnMouseUpStatic,
                (IntPtr) (delegate* unmanaged[Cdecl]<int, int, void>) &OnMouseWheelStatic
            );
        }

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void OnMouseMoveStatic(int x, int y, int clientX, int clientY) => s_current?.OnMouseMove(x, y, clientX, clientY);

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void OnMouseDownStatic(int button, int x, int y, int clientX, int clientY) => s_current?.OnMouseDown(button, x, y, clientX, clientY);

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void OnMouseUpStatic(int button, int x, int y, int clientX, int clientY) => s_current?.OnMouseUp(button, x, y, clientX, clientY);

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void OnMouseWheelStatic(int deltaX, int deltaY) => s_current?.OnMouseWheel(deltaX, deltaY);
#else
        internal void RegisterMouseEvents()
        {
            EmscriptenWeb.RegisterMouseCallbacks(
                Marshal.GetFunctionPointerForDelegate((MouseMoveDelegate) OnMouseMove),
                Marshal.GetFunctionPointerForDelegate((MouseButtonDelegate) OnMouseDown),
                Marshal.GetFunctionPointerForDelegate((MouseButtonDelegate) OnMouseUp),
                Marshal.GetFunctionPointerForDelegate((MouseWheelDelegate) OnMouseWheel));
        }
#endif

        /// <summary>
        ///     Registers gamepad event listeners via JavaScript interop
        /// </summary>
        [ExcludeFromCodeCoverage]
        [SuppressMessage("SonarAnalyzer.CSharp", "S6640", Justification = "Unmanaged function pointers are required for browser callback interop")]
#if NET5_0_OR_GREATER
        internal unsafe void RegisterGamepadEvents()
        {
            EmscriptenWeb.RegisterGamepadCallbacks(
                (IntPtr) (delegate* unmanaged[Cdecl]<int, void>) &OnGamepadConnectStatic,
                (IntPtr) (delegate* unmanaged[Cdecl]<int, void>) &OnGamepadDisconnectStatic
            );
        }

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void OnGamepadConnectStatic(int gamepadIndex) => s_current?.OnGamepadConnect(gamepadIndex);

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void OnGamepadDisconnectStatic(int gamepadIndex) => s_current?.OnGamepadDisconnect(gamepadIndex);
#else
        internal void RegisterGamepadEvents()
        {
            EmscriptenWeb.RegisterGamepadCallbacks(
                Marshal.GetFunctionPointerForDelegate((GamepadConnectDelegate) OnGamepadConnect),
                Marshal.GetFunctionPointerForDelegate((GamepadDisconnectDelegate) OnGamepadDisconnect));
        }
#endif

        /// <summary>
        ///     Registers window event listeners via JavaScript interop
        /// </summary>
        [ExcludeFromCodeCoverage]
        [SuppressMessage("SonarAnalyzer.CSharp", "S6640", Justification = "Unmanaged function pointers are required for browser callback interop")]
#if NET5_0_OR_GREATER
        internal unsafe void RegisterWindowEvents()
        {
            EmscriptenWeb.RegisterWindowCallbacks(
                (IntPtr) (delegate* unmanaged[Cdecl]<int, int, void>) &OnWindowResizeStatic,
                (IntPtr) (delegate* unmanaged[Cdecl]<void>) &OnWindowCloseStatic,
                (IntPtr) (delegate* unmanaged[Cdecl]<int, void>) &OnWindowFocusStatic
            );
        }

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void OnWindowResizeStatic(int width, int height) => s_current?.OnWindowResize(width, height);

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void OnWindowCloseStatic() => s_current?.OnWindowClose();

        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void OnWindowFocusStatic(int focused) => s_current?.OnWindowFocus(focused != 0);
#else
        internal void RegisterWindowEvents()
        {
            EmscriptenWeb.RegisterWindowCallbacks(
                Marshal.GetFunctionPointerForDelegate((WindowResizeDelegate) OnWindowResize),
                Marshal.GetFunctionPointerForDelegate((WindowCloseDelegate) OnWindowClose),
                Marshal.GetFunctionPointerForDelegate((WindowFocusDelegate) OnWindowFocus));
        }
#endif

        /// <summary>
        /// The max pending input transitions
        /// </summary>
        private const int MaxPendingInputTransitions = 512;

        /// <summary>
        /// Enqueues the key transition using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="down">The down</param>
        private void EnqueueKeyTransition(ConsoleKey key, bool down)
        {
            if (_keyTransitions.Count >= MaxPendingInputTransitions)
            {
                _keyTransitions.Dequeue();
            }

            _keyTransitions.Enqueue(new KeyValuePair<ConsoleKey, bool>(key, down));
        }

        /// <summary>
        /// Enqueues the mouse button transition using the specified button
        /// </summary>
        /// <param name="button">The button</param>
        /// <param name="down">The down</param>
        private void EnqueueMouseButtonTransition(int button, bool down)
        {
            if (_mouseButtonTransitions.Count >= MaxPendingInputTransitions)
            {
                _mouseButtonTransitions.Dequeue();
            }

            _mouseButtonTransitions.Enqueue(new KeyValuePair<int, bool>(button, down));
        }

        /// <summary>
        ///     Callback for keyboard key down events
        /// </summary>
        internal void OnKeyDown(int keyCode, int location)
        {
            ConsoleKey key = ConvertKeyCode(keyCode);
            if (!_keyStates.TryGetValue(key, out bool isDown) || !isDown)
            {
                _keyStates[key] = true;
                _keyPressedQueue.Enqueue(key);
                EnqueueKeyTransition(key, true);
            }
        }

        /// <summary>
        ///     Callback for keyboard key up events
        /// </summary>
        internal void OnKeyUp(int keyCode, int location)
        {
            ConsoleKey key = ConvertKeyCode(keyCode);
            if (_keyStates.TryGetValue(key, out bool wasDown) && wasDown)
            {
                _keyStates[key] = false;
                EnqueueKeyTransition(key, false);
            }
        }

        /// <summary>
        ///     Callback for character input events
        /// </summary>
        internal void OnCharInput(uint charCode)
        {
            _inputCharacterBuilder.Append(char.ConvertFromUtf32((int)charCode));
        }

        /// <summary>
        ///     Callback for mouse movement events
        /// </summary>
        internal void OnMouseMove(int x, int y, int clientX, int clientY)
        {
            _mouseX = clientX;
            _mouseY = clientY;
        }

        /// <summary>
        ///     Callback for mouse button down events
        /// </summary>
        internal void OnMouseDown(int button, int x, int y, int clientX, int clientY)
        {
            if ((button >= 0) && (button < _mouseButtons.Length) && !_mouseButtons[button])
            {
                _mouseButtons[button] = true;
                EnqueueMouseButtonTransition(button, true);
            }
            _mouseX = clientX;
            _mouseY = clientY;
        }

        /// <summary>
        ///     Callback for mouse button up events
        /// </summary>
        internal void OnMouseUp(int button, int x, int y, int clientX, int clientY)
        {
            if ((button >= 0) && (button < _mouseButtons.Length) && _mouseButtons[button])
            {
                _mouseButtons[button] = false;
                EnqueueMouseButtonTransition(button, false);
            }
            _mouseX = clientX;
            _mouseY = clientY;
        }

        /// <summary>
        ///     Callback for mouse wheel events
        /// </summary>
        internal void OnMouseWheel(int deltaX, int deltaY)
        {
            _mouseWheelDelta = deltaY;
        }

        /// <summary>
        ///     Callback for gamepad connection events
        /// </summary>
        internal void OnGamepadConnect(int gamepadIndex)
        {
            if (!_gamepadStates.ContainsKey(gamepadIndex))
            {
                _gamepadStates[gamepadIndex] = new GamepadState();
            }
            _gamepadStates[gamepadIndex].Connected = true;
        }

        /// <summary>
        ///     Callback for gamepad disconnection events
        /// </summary>
        internal void OnGamepadDisconnect(int gamepadIndex)
        {
            if (_gamepadStates.ContainsKey(gamepadIndex))
            {
                _gamepadStates[gamepadIndex].Connected = false;
            }
        }

        /// <summary>
        ///     Callback for window resize events
        /// </summary>
        internal void OnWindowResize(int width, int height)
        {
            if (IsBrowserRuntime())
            {
                EmscriptenWeb.SyncCanvasToViewport();
                _windowWidth = Math.Max(1, EmscriptenWeb.GetViewportWidth());
                _windowHeight = Math.Max(1, EmscriptenWeb.GetViewportHeight());
                return;
            }

            _windowWidth = width;
            _windowHeight = height;
        }

        /// <summary>
        ///     Callback for window close events
        /// </summary>
        internal void OnWindowClose()
        {
            _windowShouldClose = true;
        }

        /// <summary>
        ///     Callback for window focus change events
        /// </summary>
        internal void OnWindowFocus(bool focused)
        {
            _isWindowVisible = focused;
        }

        /// <summary>
        ///     Converts JavaScript key codes to ConsoleKey values
        /// </summary>
        private static ConsoleKey ConvertKeyCode(int keyCode)
        {
            return keyCode switch
            {
                65 => ConsoleKey.A, 66 => ConsoleKey.B, 67 => ConsoleKey.C, 68 => ConsoleKey.D,
                69 => ConsoleKey.E, 70 => ConsoleKey.F, 71 => ConsoleKey.G, 72 => ConsoleKey.H,
                73 => ConsoleKey.I, 74 => ConsoleKey.J, 75 => ConsoleKey.K, 76 => ConsoleKey.L,
                77 => ConsoleKey.M, 78 => ConsoleKey.N, 79 => ConsoleKey.O, 80 => ConsoleKey.P,
                81 => ConsoleKey.Q, 82 => ConsoleKey.R, 83 => ConsoleKey.S, 84 => ConsoleKey.T,
                85 => ConsoleKey.U, 86 => ConsoleKey.V, 87 => ConsoleKey.W, 88 => ConsoleKey.X,
                89 => ConsoleKey.Y, 90 => ConsoleKey.Z,

                48 => ConsoleKey.D0, 49 => ConsoleKey.D1, 50 => ConsoleKey.D2, 51 => ConsoleKey.D3,
                52 => ConsoleKey.D4, 53 => ConsoleKey.D5, 54 => ConsoleKey.D6, 55 => ConsoleKey.D7,
                56 => ConsoleKey.D8, 57 => ConsoleKey.D9,

                13 => ConsoleKey.Enter, 9 => ConsoleKey.Tab, 32 => ConsoleKey.Spacebar,
                8 => ConsoleKey.Backspace, 27 => ConsoleKey.Escape, 46 => ConsoleKey.Delete,

                37 => ConsoleKey.LeftArrow, 38 => ConsoleKey.UpArrow,
                39 => ConsoleKey.RightArrow, 40 => ConsoleKey.DownArrow,

                112 => ConsoleKey.F1, 113 => ConsoleKey.F2, 114 => ConsoleKey.F3, 115 => ConsoleKey.F4,
                116 => ConsoleKey.F5, 117 => ConsoleKey.F6, 118 => ConsoleKey.F7, 119 => ConsoleKey.F8,
                120 => ConsoleKey.F9, 121 => ConsoleKey.F10, 122 => ConsoleKey.F11, 123 => ConsoleKey.F12,

                16 => ConsoleKey.LeftArrow, 17 => ConsoleKey.Escape,

                36 => ConsoleKey.Home, 35 => ConsoleKey.End, 33 => ConsoleKey.PageUp, 34 => ConsoleKey.PageDown,
                45 => ConsoleKey.Insert, 19 => ConsoleKey.Pause,

                96 => ConsoleKey.NumPad0, 97 => ConsoleKey.NumPad1, 98 => ConsoleKey.NumPad2,
                99 => ConsoleKey.NumPad3, 100 => ConsoleKey.NumPad4, 101 => ConsoleKey.NumPad5,
                102 => ConsoleKey.NumPad6, 103 => ConsoleKey.NumPad7, 104 => ConsoleKey.NumPad8,
                105 => ConsoleKey.NumPad9, 106 => ConsoleKey.Multiply, 107 => ConsoleKey.Add,
                109 => ConsoleKey.Subtract, 110 => ConsoleKey.Decimal, 111 => ConsoleKey.Divide,

                61 => ConsoleKey.OemPlus, 173 => ConsoleKey.OemMinus,
                186 => ConsoleKey.Oem1, 187 => ConsoleKey.OemPlus, 188 => ConsoleKey.OemComma,
                189 => ConsoleKey.OemMinus, 190 => ConsoleKey.OemPeriod, 191 => ConsoleKey.Oem2,
                192 => ConsoleKey.Oem3, 219 => ConsoleKey.Oem4, 220 => ConsoleKey.Oem5,
                221 => ConsoleKey.Oem6, 222 => ConsoleKey.Oem7, 223 => ConsoleKey.Oem8,
                226 => ConsoleKey.Oem102,

                _ => ConsoleKey.NoName
            };
        }

        /// <summary>
        ///     Updates gamepad states from the browser
        /// </summary>
        [ExcludeFromCodeCoverage]
        internal void UpdateGamepadStates()
        {
            Span<int> gamepadIndices = stackalloc int[16];
            int count = EmscriptenWeb.GetConnectedGamepads(gamepadIndices);
            foreach (GamepadState state in _gamepadStates.Values)
            {
                state.Connected = false;
            }
            if (count == 0)
            {
                return;
            }

            if (count > gamepadIndices.Length)
            {
                int[] fallbackIndices = EmscriptenWeb.GetConnectedGamepads();
                for (int i = 0; i < fallbackIndices.Length; i++)
                {
                    UpdateSingleGamepadState(fallbackIndices[i]);
                }
                return;
            }

            for (int i = 0; i < count; i++)
            {
                UpdateSingleGamepadState(gamepadIndices[i]);
            }
        }

        /// <summary>
        /// Updates the single gamepad state using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        [ExcludeFromCodeCoverage]
        internal void UpdateSingleGamepadState(int index)
        {
            GamepadState state;
            if (!_gamepadStates.TryGetValue(index, out state))
            {
                state = new GamepadState();
                _gamepadStates[index] = state;
            }

            state.Connected = true;
            Span<float> axes = stackalloc float[16];
            Span<bool> buttons = stackalloc bool[32];
            int axisCount = EmscriptenWeb.GetGamepadAxes(index, axes);
            int buttonCount = EmscriptenWeb.GetGamepadButtons(index, buttons);

            if (axisCount > axes.Length)
            {
                axes = EmscriptenWeb.GetGamepadAxes(index);
            }

            if (buttonCount > buttons.Length)
            {
                buttons = EmscriptenWeb.GetGamepadButtons(index);
            }

            ApplyGamepadState(state, axes.Slice(0, axisCount), buttons.Slice(0, buttonCount));
        }

        /// <summary>
        /// Applies gamepad axis and button values to the supplied state.
        /// </summary>
        /// <param name="state">The gamepad state to update.</param>
        /// <param name="axes">The axis values.</param>
        /// <param name="buttons">The button values.</param>
        private static void ApplyGamepadState(GamepadState state, ReadOnlySpan<float> axes, ReadOnlySpan<bool> buttons)
        {
            if (axes.Length > 0)
            {
                state.LeftStickX = axes[0];
                state.LeftStickY = axes.Length > 1 ? axes[1] : 0.0f;
                state.RightStickX = axes.Length > 2 ? axes[2] : 0.0f;
                state.RightStickY = axes.Length > 3 ? axes[3] : 0.0f;
                state.LeftTrigger = axes.Length > 4 ? axes[4] : 0.0f;
                state.RightTrigger = axes.Length > 5 ? axes[5] : 0.0f;
            }

            if (buttons.Length > 0)
            {
                int buttonCount = Math.Min(buttons.Length, state.Buttons.Length);
                for (int i = 0; i < buttonCount; i++)
                {
                    state.Buttons[i] = buttons[i];
                }
            }
        }

        /// <summary>
        /// Shows the window
        /// </summary>
        [ExcludeFromCodeCoverage]
        public void ShowWindow()
        {
            _isWindowVisible = true;
            EmscriptenWeb.ShowCanvas();
        }

        /// <summary>
        /// Hides the window
        /// </summary>
        [ExcludeFromCodeCoverage]
        public void HideWindow()
        {
            _isWindowVisible = false;
            EmscriptenWeb.HideCanvas();
        }

        /// <summary>
        /// Sets the title using the specified title
        /// </summary>
        /// <param name="title">The title</param>
        [ExcludeFromCodeCoverage]
        public void SetTitle(string title)
        {
            EmscriptenWeb.SetWindowTitle(title);
        }

        /// <summary>Shows or hides the browser pointer over the game canvas.</summary>
        /// <param name="visible">True to show the default pointer, false to hide it for a custom cursor.</param>
        [ExcludeFromCodeCoverage]
        public void SetCursorVisible(bool visible)
        {
            EmscriptenWeb.SetCursorVisible(visible);
        }

        /// <summary>True while the browser document is in fullscreen mode.</summary>
        public bool IsFullscreen
        {
            get
            {
                if (!IsBrowserRuntime())
                {
                    return false;
                }

                try
                {
                    return EmscriptenWeb.IsFullscreenEnabled();
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        /// <summary>Requests browser fullscreen or exits it; browsers may require a user gesture for entry.</summary>
        /// <param name="fullscreen">True to request fullscreen, false to exit it.</param>
        [ExcludeFromCodeCoverage]
        public void SetFullscreen(bool fullscreen)
        {
            if (!IsBrowserRuntime())
            {
                return;
            }

            try
            {
                if (fullscreen)
                {
                    EmscriptenWeb.RequestFullscreen();
                }
                else
                {
                    EmscriptenWeb.ExitFullscreen();
                }
            }
            catch (Exception)
            {
                // Browsers reject automatic fullscreen requests without a user gesture.
            }
        }

        /// <summary>
        /// Sets the size using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        [ExcludeFromCodeCoverage]
        public void SetSize(int width, int height)
        {
            if (IsBrowserRuntime())
            {
                EmscriptenWeb.SyncCanvasToViewport();
                _windowWidth = Math.Max(1, EmscriptenWeb.GetViewportWidth());
                _windowHeight = Math.Max(1, EmscriptenWeb.GetViewportHeight());
                return;
            }

            _windowWidth = width;
            _windowHeight = height;
            EmscriptenWeb.SetCanvasSize(width, height);
        }

        /// <summary>
        /// Makes the context current
        /// </summary>
        [ExcludeFromCodeCoverage]
        public void MakeContextCurrent()
        {
            if ((_eglDisplay != IntPtr.Zero) && (_eglSurface != IntPtr.Zero) && (_eglContext != IntPtr.Zero))
            {
                EGL.MakeCurrent(_eglDisplay, _eglSurface, _eglSurface, _eglContext);
            }
        }

        /// <summary>
        /// Swaps the buffers
        /// </summary>
        [ExcludeFromCodeCoverage]
        public void SwapBuffers()
        {
            if ((_eglDisplay != IntPtr.Zero) && (_eglSurface != IntPtr.Zero))
            {
                EGL.SwapBuffers(_eglDisplay, _eglSurface);
            }
        }

        /// <summary>
        /// Ises the window visible
        /// </summary>
        /// <returns>The is window visible</returns>
        public bool IsWindowVisible() => _isWindowVisible;

        /// <summary>
        /// Polls the events
        /// </summary>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        public bool PollEvents()
        {
            UpdateGamepadStates();
            _polledMouseWheelDelta = _mouseWheelDelta;
            _mouseWheelDelta = 0.0f; // Reset raw wheel delta after it is latched for this frame
            return !_windowShouldClose;
        }

        /// <summary>
        ///     Consumes the wheel delta latched by the last <see cref="PollEvents"/> call (or the
        ///     latest pending delta when polling has not run yet).
        /// </summary>
        /// <returns>Wheel delta in normalized notches for this frame.</returns>
        public float ConsumeMouseWheel()
        {
            float value = _polledMouseWheelDelta != 0.0f ? _polledMouseWheelDelta : _mouseWheelDelta;
            _polledMouseWheelDelta = 0.0f;
            _mouseWheelDelta = 0.0f;
            return value;
        }

        /// <summary>
        ///     Gets the current keyboard modifier flags (Shift, Control, Alt).
        /// </summary>
        /// <returns>Active modifier flags.</returns>
        public KeyModifiers GetModifiers()
        {
            try
            {
                return (KeyModifiers) EmscriptenWeb.GetModifierFlags();
            }
            catch (Exception)
            {
                return KeyModifiers.None;
            }
        }

        /// <summary>Gets whether the browser WebGL context is currently lost.</summary>
        public static bool IsWebGLContextLost => IsBrowserRuntime() && EmscriptenWeb.IsWebGLContextLost();

        /// <summary>Gets a monotonic counter incremented after each browser WebGL context restoration.</summary>
        public static int WebGLContextRestoreSerial => IsBrowserRuntime() ? EmscriptenWeb.GetWebGLContextRestoreCount() : 0;

        /// <summary>
        /// Cleanups this instance
        /// </summary>
        [ExcludeFromCodeCoverage]
        public void Cleanup()
        {
            if (!_isInitialized)
            {
                return;
            }

            if (_eglDisplay != IntPtr.Zero)
            {
                if (_eglContext != IntPtr.Zero)
                {
                    EGL.DestroyContext(_eglDisplay, _eglContext);
                    _eglContext = IntPtr.Zero;
                }

                if (_eglSurface != IntPtr.Zero)
                {
                    EGL.DestroySurface(_eglDisplay, _eglSurface);
                    _eglSurface = IntPtr.Zero;
                }

                EGL.Terminate(_eglDisplay);
                _eglDisplay = IntPtr.Zero;
            }

            _isInitialized = false;
            EmscriptenWeb.SetCursorVisible(true);
            _keyStates.Clear();
            _keyPressedQueue.Clear();
            _keyTransitions.Clear();
            _mouseButtonTransitions.Clear();
            _inputCharacterBuilder.Clear();
            _gamepadStates.Clear();
            _mouseWheelDelta = 0.0f;
            _polledMouseWheelDelta = 0.0f;
            Gl.WebGLMode = false;
        }

        /// <summary>
        /// Gets the window width
        /// </summary>
        /// <returns>The window width</returns>
        public int GetWindowWidth() => _windowWidth;

        /// <summary>
        /// Gets the window height
        /// </summary>
        /// <returns>The window height</returns>
        public int GetWindowHeight() => _windowHeight;

        /// <summary>
        /// Gets the proc address using the specified proc name
        /// </summary>
        /// <param name="procName">The proc name</param>
        /// <returns>The int ptr</returns>
        public IntPtr GetProcAddress(string procName) => EGL.GetProcAddress(procName);

        /// <summary>
        /// Tries the get last key pressed using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The bool</returns>
        public bool TryGetLastKeyPressed(out ConsoleKey key)
        {
            if (_keyPressedQueue.Count > 0)
            {
                key = _keyPressedQueue.Dequeue();
                return true;
            }

            key = ConsoleKey.NoName;
            return false;
        }

        /// <inheritdoc />
        public bool TryDequeueKeyTransition(out ConsoleKey key, out bool down)
        {
            if (_keyTransitions.Count > 0)
            {
                KeyValuePair<ConsoleKey, bool> transition = _keyTransitions.Dequeue();
                key = transition.Key;
                down = transition.Value;
                return true;
            }

            key = default;
            down = false;
            return false;
        }

        /// <inheritdoc />
        public bool TryDequeueMouseButtonTransition(out int button, out bool down)
        {
            if (_mouseButtonTransitions.Count > 0)
            {
                KeyValuePair<int, bool> transition = _mouseButtonTransitions.Dequeue();
                button = transition.Key;
                down = transition.Value;
                return true;
            }

            button = -1;
            down = false;
            return false;
        }

        /// <summary>
        /// Ises the key down using the specified console key
        /// </summary>
        /// <param name="consoleKey">The console key</param>
        /// <returns>The bool</returns>
        public bool IsKeyDown(ConsoleKey consoleKey)
        {
            if (_keyStates.TryGetValue(consoleKey, out bool isDown))
            {
                return isDown;
            }

            return false;
        }

        /// <summary>
        /// Sets the window icon using the specified icon path
        /// </summary>
        /// <param name="iconPath">The icon path</param>
        [ExcludeFromCodeCoverage]
        public void SetWindowIcon(string iconPath)
        {
            EmscriptenWeb.SetWindowIcon(iconPath);
        }

        /// <summary>
        /// Gets the mouse state using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="buttons">The buttons</param>
        public void GetMouseState(out int x, out int y, out bool[] buttons)
        {
            buttons = new bool[_mouseButtons.Length];
            GetMouseState(out x, out y, buttons.AsSpan());
        }

        /// <summary>
        /// Gets the mouse state and copies the button states into the supplied span.
        /// </summary>
        /// <param name="x">The mouse x position output.</param>
        /// <param name="y">The mouse y position output.</param>
        /// <param name="buttons">The destination span for the button states.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public void GetMouseState(out int x, out int y, Span<bool> buttons)
        {
            x = _mouseX;
            y = _mouseY;
            int copyLength = Math.Min(buttons.Length, _mouseButtons.Length);
            _mouseButtons.AsSpan(0, copyLength).CopyTo(buttons);
        }

        /// <summary>
        /// Gets the mouse wheel
        /// </summary>
        /// <returns>The mouse wheel delta</returns>
        public float GetMouseWheel() => _mouseWheelDelta;

        /// <summary>
        /// Tries the get last input characters using the specified chars
        /// </summary>
        /// <param name="chars">The chars</param>
        /// <returns>The bool</returns>
        public bool TryGetLastInputCharacters(out string chars)
        {
            if (_inputCharacterBuilder.Length > 0)
            {
                chars = _inputCharacterBuilder.ToString();
                _inputCharacterBuilder.Clear();
                return true;
            }

            chars = string.Empty;
            return false;
        }

        /// <summary>
        /// Gets the window position x
        /// </summary>
        /// <returns>The int</returns>
        public int GetWindowPositionX() => EmscriptenWeb.GetWindowPositionX();

        /// <summary>
        /// Gets the window position y
        /// </summary>
        /// <returns>The int</returns>
        public int GetWindowPositionY() => EmscriptenWeb.GetWindowPositionY();

        /// <summary>
        /// Gets the window metrics using the specified win x
        /// </summary>
        /// <param name="winX">The win</param>
        /// <param name="winY">The win</param>
        /// <param name="winW">The win</param>
        /// <param name="winH">The win</param>
        /// <param name="fbW">The fb</param>
        /// <param name="fbH">The fb</param>
        [ExcludeFromCodeCoverage]
        public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
        {
            if (IsBrowserRuntime())
            {
                EmscriptenWeb.SyncCanvasToViewport();
                winX = EmscriptenWeb.GetWindowPositionX();
                winY = EmscriptenWeb.GetWindowPositionY();
                winW = Math.Max(1, EmscriptenWeb.GetViewportWidth());
                winH = Math.Max(1, EmscriptenWeb.GetViewportHeight());
                _windowWidth = winW;
                _windowHeight = winH;
                fbW = Math.Max(1, EmscriptenWeb.GetCanvasPixelWidth());
                fbH = Math.Max(1, EmscriptenWeb.GetCanvasPixelHeight());
                return;
            }

            winX = GetWindowPositionX();
            winY = GetWindowPositionY();
            winW = _windowWidth;
            winH = _windowHeight;
            float devicePixelRatio = EmscriptenWeb.GetDevicePixelRatio();
            fbW = (int)(_windowWidth * devicePixelRatio);
            fbH = (int)(_windowHeight * devicePixelRatio);
        }

        /// <summary>
        /// Gets the mouse position in view using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public void GetMousePositionInView(out float x, out float y)
        {
            x = _mouseX;
            y = _mouseY;
        }

        /// <summary>
        ///     Gets the gamepad state for a specific gamepad index
        /// </summary>
        public bool TryGetGamepadState(int gamepadIndex, out GamepadState state) => _gamepadStates.TryGetValue(gamepadIndex, out state);

        /// <summary>
        ///     Gets all connected gamepad indices
        /// </summary>
        public int[] GetConnectedGamepadIndices()
        {
            List<int> connectedIndices = new List<int>();
            foreach (KeyValuePair<int, GamepadState> kvp in _gamepadStates)
            {
                if (kvp.Value.Connected)
                {
                    connectedIndices.Add(kvp.Key);
                }
            }
            return connectedIndices.ToArray();
        }

        /// <summary>
        ///     Copies all connected gamepad indices into the supplied destination span.
        /// </summary>
        /// <param name="destination">The destination span for connected gamepad indices.</param>
        /// <returns>The total number of connected gamepad indices.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public int GetConnectedGamepadIndices(Span<int> destination)
        {
            int total = 0;
            foreach (KeyValuePair<int, GamepadState> kvp in _gamepadStates)
            {
                if (!kvp.Value.Connected)
                {
                    continue;
                }

                if (total < destination.Length)
                {
                    destination[total] = kvp.Key;
                }
                total++;
            }
            return total;
        }

        /// <summary>
        /// The key event delegate
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void KeyEventDelegate(int keyCode, int location);

        /// <summary>
        /// The key char delegate
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void KeyCharDelegate(uint charCode);

        /// <summary>
        /// The mouse move delegate
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void MouseMoveDelegate(int x, int y, int clientX, int clientY);

        /// <summary>
        /// The mouse button delegate
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void MouseButtonDelegate(int button, int x, int y, int clientX, int clientY);

        /// <summary>
        /// The mouse wheel delegate
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void MouseWheelDelegate(int deltaX, int deltaY);

        /// <summary>
        /// The gamepad connect delegate
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void GamepadConnectDelegate(int gamepadIndex);

        /// <summary>
        /// The gamepad disconnect delegate
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void GamepadDisconnectDelegate(int gamepadIndex);

        /// <summary>
        /// The window resize delegate
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void WindowResizeDelegate(int width, int height);

        /// <summary>
        /// The window close delegate
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void WindowCloseDelegate();

        /// <summary>
        /// The window focus delegate
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void WindowFocusDelegate(bool focused);
    }

    /// <summary>
    ///     Represents the state of a connected gamepad (Xbox controller, PlayStation controller, etc.)
    /// </summary>
    public class GamepadState
    {
        /// <summary>
        ///     Whether this gamepad is currently connected
        /// </summary>
        public bool Connected { get; set; }

        /// <summary>
        ///     Left analog stick X axis (-1.0 to 1.0)
        /// </summary>
        public float LeftStickX { get; set; }

        /// <summary>
        ///     Left analog stick Y axis (-1.0 to 1.0)
        /// </summary>
        public float LeftStickY { get; set; }

        /// <summary>
        ///     Right analog stick X axis (-1.0 to 1.0)
        /// </summary>
        public float RightStickX { get; set; }

        /// <summary>
        ///     Right analog stick Y axis (-1.0 to 1.0)
        /// </summary>
        public float RightStickY { get; set; }

        /// <summary>
        ///     Left trigger pressure (0.0 to 1.0)
        /// </summary>
        public float LeftTrigger { get; set; }

        /// <summary>
        ///     Right trigger pressure (0.0 to 1.0)
        /// </summary>
        public float RightTrigger { get; set; }

        /// <summary>
        ///     Button states array
        ///     [0] = A/Cross
        ///     [1] = B/Circle
        ///     [2] = X/Square
        ///     [3] = Y/Triangle
        ///     [4] = LB/L1
        ///     [5] = RB/R1
        ///     [6] = LT (digital)
        ///     [7] = RT (digital)
        ///     [8] = Back/Select
        ///     [9] = Start
        ///     [10] = Left Stick Click
        ///     [11] = Right Stick Click
        ///     [12] = Guide/Home
        /// </summary>
        public bool[] Buttons { get; private set; } = new bool[13];

        /// <summary>
        ///     Gets a read-only span over the gamepad button states.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public ReadOnlySpan<bool> ButtonsSpan => Buttons;

        /// <summary>
        ///     Gets the button state by index
        /// </summary>
        public bool GetButton(int index)
        {
            if ((index >= 0) && (index < Buttons.Length))
            {
                return Buttons[index];
            }
            return false;
        }

        /// <summary>
        ///     Gets the A/Cross button state
        /// </summary>
        public bool ButtonA => Buttons[0];

        /// <summary>
        ///     Gets the B/Circle button state
        /// </summary>
        public bool ButtonB => Buttons[1];

        /// <summary>
        ///     Gets the X/Square button state
        /// </summary>
        public bool ButtonX => Buttons[2];

        /// <summary>
        ///     Gets the Y/Triangle button state
        /// </summary>
        public bool ButtonY => Buttons[3];

        /// <summary>
        ///     Gets the LB/L1 shoulder button state
        /// </summary>
        public bool ButtonLb => Buttons[4];

        /// <summary>
        ///     Gets the RB/R1 shoulder button state
        /// </summary>
        public bool ButtonRb => Buttons[5];

        /// <summary>
        ///     Gets the left stick click (left thumb stick press) button state
        /// </summary>
        public bool ButtonLeftStickClick => Buttons[10];

        /// <summary>
        ///     Gets the right stick click (right thumb stick press) button state
        /// </summary>
        public bool ButtonRightStickClick => Buttons[11];

        /// <summary>
        ///     Gets the Start button state
        /// </summary>
        public bool ButtonStart => Buttons[9];

        /// <summary>
        ///     Gets the Back/Select button state
        /// </summary>
        public bool ButtonBack => Buttons[8];

        /// <summary>
        ///     Gets the Guide/Home button state
        /// </summary>
        public bool ButtonGuide => Buttons[12];
    }
}

