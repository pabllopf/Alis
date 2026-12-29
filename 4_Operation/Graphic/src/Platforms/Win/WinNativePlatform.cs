// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:WinNativePlatform.cs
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

#if winx64 || winx86 || winarm64 || winarm || win
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Logging;
using Alis.Core.Graphic.Platforms.Win.Native;

namespace Alis.Core.Graphic.Platforms.Win
{
    /// <summary>
    ///     Provides a Win32 implementation for native platform window and OpenGL context management.
    ///     Designed for scalability and maintainability.
    /// </summary>
    public class WinNativePlatform : INativePlatform, ISpanNativePlatform, IModifierKeySource, ICursorVisibilityPlatform, IWindowModePlatform, IWindowPlacementPlatform, IKeyTransitionSource, IMouseButtonTransitionSource
    {
        /// <summary>True while the Win32 system pointer was hidden for the custom game cursor.</summary>
        private bool cursorHidden;
        /// <summary>True while the window covers its monitor without a border.</summary>
        private bool isFullscreen;
        /// <summary>Window style saved before entering fullscreen.</summary>
        private int windowedStyle;
        /// <summary>Window rect saved before entering fullscreen.</summary>
        private Rect windowedRect;
        /// <summary>GWL_STYLE index for GetWindowLong/SetWindowLong.</summary>
        private const int GwlStyle = -16;
        /// <summary>SWP_FRAMECHANGED flag.</summary>
        private const uint SwpFrameChanged = 0x0020;
        /// <summary>SWP_SHOWWINDOW flag.</summary>
        private const uint SwpShowWindow = 0x0040;
        /// <summary>MONITOR_DEFAULTTONEAREST flag.</summary>
        private const uint MonitorDefaultToNearest = 0x00000002;
        /// <summary>
        /// </summary>
        private const string WindowClassName = "AlisWin32GLWindow";

        /// <summary>
        /// </summary>
        private const int CwUsedefault = unchecked((int) 0x80000000);

        /// <summary>
        /// </summary>
        private const uint SwpNomove = 0x0040;

        /// <summary>
        ///     The console key
        /// </summary>
        internal readonly HashSet<ConsoleKey> pressedKeys = new HashSet<ConsoleKey>();

        private readonly Queue<KeyValuePair<ConsoleKey, bool>> keyTransitions = new Queue<KeyValuePair<ConsoleKey, bool>>();
        private readonly Queue<KeyValuePair<int, bool>> mouseButtonTransitions = new Queue<KeyValuePair<int, bool>>();
        private readonly bool[] mouseButtonStates = new bool[5];

        /// <summary>The Win32 virtual keys of the modifiers currently held.</summary>
        private readonly HashSet<int> pressedModifierVirtualKeys = new HashSet<int>();

        /// <summary>The keyboard modifiers currently held.</summary>
        private KeyModifiers modifiers = KeyModifiers.None;

        /// <summary>
        /// </summary>
        private IntPtr hDc;

        /// <summary>
        /// </summary>
        internal int height;

        /// <summary>
        /// </summary>
        private IntPtr hGlrc;

        /// <summary>
        /// </summary>
        private IntPtr hInstance;

        /// <summary>
        /// </summary>
        private IntPtr hWnd;

        /// <summary>
        /// </summary>
        private ConsoleKey? lastKeyPressed;

        /// <summary>
        /// </summary>
        private bool running = true;

        /// <summary>
        /// </summary>
        internal string title;

        /// <summary>
        /// </summary>
        internal int width;

        /// <summary>
        /// </summary>
        private WndProc wndProcDelegate;

        /// <summary>
        /// </summary>
        private IntPtr wndProcPtr;

        /// <summary>
        ///     The input char buffer
        /// </summary>
        internal string inputCharBuffer = null;


        // ------------------------------------------------------------------

        /// <summary>
        /// </summary>
        /// <param name="w"></param>
        /// <param name="h"></param>
        /// <param name="t"></param>
        /// <returns></returns>
        public bool Initialize(int w, int h, string t)
        {
            keyTransitions.Clear();
            mouseButtonTransitions.Clear();
            Array.Clear(mouseButtonStates, 0, mouseButtonStates.Length);
            width = w;
            height = h;
            title = t;
            hInstance = GetModuleHandle(null);
            wndProcDelegate = WindowProc;
            wndProcPtr = Marshal.GetFunctionPointerForDelegate(wndProcDelegate);
            string className = WindowClassName + "_" + Guid.NewGuid().ToString("N");
            Wndclass wc = new Wndclass
            {
                style = (uint) ClassStyles.OwnDC,
                lpfnWndProc = wndProcPtr,
                cbClsExtra = 0,
                cbWndExtra = 0,
                hInstance = hInstance,
                hIcon = IntPtr.Zero,
                hCursor = IntPtr.Zero,
                hbrBackground = IntPtr.Zero,
                lpszMenuName = WindowClassName,
                lpszClassName = className
            };
            ushort regResult = User32.RegisterClass(ref wc);
            if (regResult == 0)
            {
                int win32Err = Marshal.GetLastWin32Error();
                string meaning = GetWin32ErrorMeaning(win32Err);
                Logger.Info($"Failed to register window class '{className}' (RegisterClass returned 0x0), Win32 error: {win32Err} - {meaning}");
                return false;
            }

            var styleCombos = new[]
            {
                WindowStyles.OverlappedWindow | WindowStyles.Visible
            };
            var exStyles = new[]
            {
                (int) WindowExStyles.AppWindow
                /*(int)WindowExStyles.Topmost,
                (int)WindowExStyles.ToolWindow,
                (int)WindowExStyles.WindowEdge,
                (int)WindowExStyles.ClientEdge,
                (int)WindowExStyles.ContextHelp,
                (int)WindowExStyles.Layered,
                (int)WindowExStyles.StaticEdge,
                (int)WindowExStyles.ControlParent,
                (int)WindowExStyles.Transparent,
                (int)WindowExStyles.AcceptFiles,
                (int)WindowExStyles.NoActivate,
                (int)WindowExStyles.Composited,
                (int)WindowExStyles.DlgModalFrame,
                (int)WindowExStyles.MdiChild,
                (int)WindowExStyles.NoParentNotify,*/
            };
            var sizes = new[]
            {
                (w, h)
            };
            hWnd = IntPtr.Zero;
            bool windowCreated = false;
            string lastErrorMsg = "";
            foreach (var exStyle in exStyles)
            {
                foreach (var style in styleCombos)
                {
                    if ((style & WindowStyles.Child) != 0 && exStyle == (int) WindowExStyles.AppWindow)
                    {
                        continue;
                    }

                    foreach (var sz in sizes)
                    {
                        hWnd = User32.CreateWindowEx(exStyle, className, title,
                            (int) style,
                            CwUsedefault, CwUsedefault, sz.Item1, sz.Item2,
                            IntPtr.Zero, IntPtr.Zero, hInstance, IntPtr.Zero);
                        if (hWnd != IntPtr.Zero)
                        {
                            Logger.Info($"Window created successfully with exStyle: 0x{exStyle:X}, style: 0x{(int) style:X}, size: {sz.Item1}x{sz.Item2}");
                            windowCreated = true;
                            break;
                        }

                        int win32Err = Marshal.GetLastWin32Error();
                        string meaning = GetWin32ErrorMeaning(win32Err);
                        lastErrorMsg = $"Failed to create window with exStyle: 0x{exStyle:X}, style: 0x{(int) style:X}, size: {sz.Item1}x{sz.Item2}, Win32 error: {win32Err} - {meaning}";
                        Logger.Info(lastErrorMsg);
                    }

                    if (windowCreated)
                    {
                        break;
                    }
                }

                if (windowCreated)
                {
                    break;
                }
            }

            if (!windowCreated)
            {
                Logger.Info($"Could not create Win32 window after several attempts. Last error: {lastErrorMsg}");
                return false;
            }

            hDc = User32.GetDC(hWnd);
            if (hDc == IntPtr.Zero)
            {
                Logger.Info("Could not get the window HDC (GetDC returned 0x0)");
                return false;
            }

            Pixelformatdescriptor[] configs = new[]
            {
                new Pixelformatdescriptor
                {
                    nSize = (ushort) Marshal.SizeOf<Pixelformatdescriptor>(),
                    nVersion = 1,
                    dwFlags = (uint) (PixelFormatFlags.DrawToWindow | PixelFormatFlags.SupportOpenGL | PixelFormatFlags.DoubleBuffer),
                    iPixelType = (byte) PixelType.RGBA,
                    cColorBits = 32,
                    cRedBits = 8,
                    cGreenBits = 8,
                    cBlueBits = 8,
                    cAlphaBits = 8,
                    cDepthBits = 24,
                    cStencilBits = 8,
                    iLayerType = (byte) LayerType.MainPlane
                },
                new Pixelformatdescriptor
                {
                    nSize = (ushort) Marshal.SizeOf<Pixelformatdescriptor>(),
                    nVersion = 1,
                    dwFlags = (uint) (PixelFormatFlags.DrawToWindow | PixelFormatFlags.SupportOpenGL),
                    iPixelType = (byte) PixelType.RGBA,
                    cColorBits = 24,
                    cRedBits = 8,
                    cGreenBits = 8,
                    cBlueBits = 8,
                    cAlphaBits = 0,
                    cDepthBits = 0,
                    cStencilBits = 0,
                    iLayerType = (byte) LayerType.MainPlane
                },
                new Pixelformatdescriptor
                {
                    nSize = (ushort) Marshal.SizeOf<Pixelformatdescriptor>(),
                    nVersion = 1,
                    dwFlags = (uint) (PixelFormatFlags.DrawToWindow | PixelFormatFlags.SupportOpenGL | PixelFormatFlags.DoubleBuffer),
                    iPixelType = (byte) PixelType.RGBA,
                    cColorBits = 16,
                    cRedBits = 5,
                    cGreenBits = 6,
                    cBlueBits = 5,
                    cAlphaBits = 0,
                    cDepthBits = 16,
                    cStencilBits = 0,
                    iLayerType = (byte) LayerType.MainPlane
                }
            };
            bool contextOk = false;
            for (int i = 0; i < configs.Length; i++)
            {
                var pfd = configs[i];
                int pixelFormat = Gdi32.ChoosePixelFormat(hDc, ref pfd);
                if (pixelFormat == 0)
                {
                    continue;
                }

                if (!Gdi32.SetPixelFormat(hDc, pixelFormat, ref pfd))
                {
                    continue;
                }

                IntPtr dummyContext = Opengl32.wglCreateContext(hDc);
                if (dummyContext == IntPtr.Zero)
                {
                    continue;
                }

                if (!Opengl32.wglMakeCurrent(hDc, dummyContext))
                {
                    Opengl32.wglDeleteContext(dummyContext);
                    continue;
                }

                IntPtr procAttribs = Opengl32.wglGetProcAddress("wglCreateContextAttribsARB");
                if (procAttribs != IntPtr.Zero)
                {
                    WglCreateContextAttribsARB wglCreateContextAttribsARB = Marshal.GetDelegateForFunctionPointer<WglCreateContextAttribsARB>(procAttribs);
                    int[] attribs = new[]
                    {
                        0x2091, 3, // WGL_CONTEXT_MAJOR_VERSION_ARB, 3
                        0x2092, 3, // WGL_CONTEXT_MINOR_VERSION_ARB, 3
                        0x9126, 0x00000001, // WGL_CONTEXT_PROFILE_MASK_ARB, WGL_CONTEXT_CORE_PROFILE_BIT_ARB
                        0 // End
                    };
                    IntPtr modernContext = wglCreateContextAttribsARB(hDc, IntPtr.Zero, attribs);
                    if (modernContext != IntPtr.Zero)
                    {
                        Opengl32.wglMakeCurrent(IntPtr.Zero, IntPtr.Zero);
                        Opengl32.wglDeleteContext(dummyContext);
                        hGlrc = modernContext;
                        if (Opengl32.wglMakeCurrent(hDc, hGlrc))
                        {
                            contextOk = true;
                            break;
                        }

                        Opengl32.wglDeleteContext(hGlrc);
                        hGlrc = IntPtr.Zero;
                    }
                }

                hGlrc = dummyContext;
                contextOk = true;
                break;
            }

            if (!contextOk)
            {
                Logger.Info("Could not create the OpenGL context with any configuration. Check drivers and OpenGL compatibility on your system.");
                return false;
            }

            SetTitle(WindowClassName);

            return true;
        }

        /// <summary>
        ///     Shows the window.
        /// </summary>
        public void ShowWindow()
        {
            if (hWnd != IntPtr.Zero)
            {
                User32.ShowWindow(hWnd, (int) ShowWindowCommand.Show);
                User32.UpdateWindow(hWnd);
            }
        }

        /// <summary>
        ///     Hides the window.
        /// </summary>
        public void HideWindow()
        {
            if (hWnd != IntPtr.Zero)
            {
                User32.ShowWindow(hWnd, (int) ShowWindowCommand.Hide);
            }
        }

        /// <summary>
        ///     Sets the window title.
        /// </summary>
        public void SetTitle(string t)
        {
            if (hWnd != IntPtr.Zero)
            {
                User32.SetWindowTextA(hWnd, t);
                title = t;
            }
        }

        /// <summary>
        ///     Sets the window size.
        /// </summary>
        public void SetSize(int w, int h)
        {
            if (hWnd != IntPtr.Zero)
            {
                User32.SetWindowPos(hWnd, IntPtr.Zero, 0, 0, w, h, SwpNomove); // SWP_NOMOVE
                width = w;
                height = h;
            }
        }

        /// <summary>
        ///     Makes the OpenGL context current.
        /// </summary>
        public void MakeContextCurrent()
        {
            if (hDc != IntPtr.Zero && hGlrc != IntPtr.Zero)
            {
                Opengl32.wglMakeCurrent(hDc, hGlrc);
            }
        }

        /// <summary>
        ///     Swaps the front and back buffers.
        /// </summary>
        public void SwapBuffers()
        {
            if (hDc != IntPtr.Zero)
            {
                Gdi32.SwapBuffers(hDc);
            }
        }

        /// <summary>
        ///     Returns whether the window is visible.
        /// </summary>
        public bool IsWindowVisible() => hWnd != IntPtr.Zero && User32.IsWindowVisible(hWnd);

        /// <summary>
        ///     Polls and processes window events.
        /// </summary>
        public bool PollEvents()
        {
            Msg msg;
            while (User32.PeekMessage(out msg, hWnd, 0, 0, 1))
            {
                if (msg.message == (uint) WindowMessage.KeyDown)
                {
                    UpdateModifierFromVirtualKey(msg.wParam.ToInt32(), true);
                    ApplyKeyState((ConsoleKey) msg.wParam.ToInt32(), true);
                }

                if (msg.message == (uint) WindowMessage.KeyUp)
                {
                    UpdateModifierFromVirtualKey(msg.wParam.ToInt32(), false);
                    ApplyKeyState((ConsoleKey) msg.wParam.ToInt32(), false);
                }

                if (msg.message == (uint) WindowMessage.Close)
                {
                    running = false;
                    User32.DestroyWindow(hWnd);
                    hWnd = IntPtr.Zero;
                }

                User32.TranslateMessage(ref msg);
                User32.DispatchMessage(ref msg);
            }

            return running && IsWindowVisible();
        }

        /// <summary>
        ///     Shows or hides the Win32 system pointer while the game draws its own cursor.
        /// </summary>
        /// <param name="visible">True to show the pointer, false to hide it.</param>
        public void SetCursorVisible(bool visible)
        {
            if (visible == !cursorHidden)
            {
                return;
            }

            if (visible)
            {
                while (ShowCursor(true) < 0)
                {
                }

                User32.SetCursor(User32.LoadCursor(IntPtr.Zero, new IntPtr(32512)));
                cursorHidden = false;
            }
            else
            {
                while (ShowCursor(false) >= 0)
                {
                }

                User32.SetCursor(IntPtr.Zero);
                cursorHidden = true;
            }
        }

        /// <summary>Maximizes the windowed frame to the monitor work area.</summary>
        public void FillWorkArea()
        {
            if (hWnd == IntPtr.Zero)
            {
                return;
            }

            if (isFullscreen)
            {
                SetFullscreen(false);
            }

            User32.ShowWindow(hWnd, (int) ShowWindowCommand.Maximize);
            User32.UpdateWindow(hWnd);
        }

        /// <summary>True while the Win32 window is borderless fullscreen.</summary>
        public bool IsFullscreen => isFullscreen;

        /// <summary>Switches between borderless fullscreen covering the current monitor and a resizable window.</summary>
        /// <param name="fullscreen">True for fullscreen, false for a resizable window.</param>
        public void SetFullscreen(bool fullscreen)
        {
            if (hWnd == IntPtr.Zero || isFullscreen == fullscreen)
            {
                return;
            }

            if (fullscreen)
            {
                windowedStyle = User32.GetWindowLong(hWnd, GwlStyle);
                if (User32.GetWindowRect(hWnd, out Rect rect) != 0)
                {
                    windowedRect = rect;
                }

                int monitorX = 0;
                int monitorY = 0;
                int monitorW = width;
                int monitorH = height;
                IntPtr monitor = User32.MonitorFromWindow(hWnd, MonitorDefaultToNearest);
                if (monitor != IntPtr.Zero)
                {
                    MonitorInfo info = new MonitorInfo { cbSize = (uint) Marshal.SizeOf<MonitorInfo>() };
                    if (User32.GetMonitorInfo(monitor, ref info))
                    {
                        monitorX = info.rcMonitor.Left;
                        monitorY = info.rcMonitor.Top;
                        monitorW = Math.Max(1, info.rcMonitor.Right - info.rcMonitor.Left);
                        monitorH = Math.Max(1, info.rcMonitor.Bottom - info.rcMonitor.Top);
                    }
                }

                int style = (windowedStyle & ~(int) WindowStyles.OverlappedWindow) | unchecked((int) (WindowStyles.Popup | WindowStyles.Visible));
                User32.SetWindowLong(hWnd, GwlStyle, style);
                User32.SetWindowPos(hWnd, IntPtr.Zero, monitorX, monitorY, monitorW, monitorH, SwpFrameChanged | SwpShowWindow);
                width = monitorW;
                height = monitorH;
                isFullscreen = true;
            }
            else
            {
                int style = windowedStyle != 0 ? windowedStyle : (int) (WindowStyles.OverlappedWindow | WindowStyles.Visible);
                User32.SetWindowLong(hWnd, GwlStyle, style);
                bool hasRect = windowedRect.Right > windowedRect.Left && windowedRect.Bottom > windowedRect.Top;
                int x = hasRect ? windowedRect.Left : 0;
                int y = hasRect ? windowedRect.Top : 0;
                int w = hasRect ? windowedRect.Right - windowedRect.Left : width;
                int h = hasRect ? windowedRect.Bottom - windowedRect.Top : height;
                User32.SetWindowPos(hWnd, IntPtr.Zero, x, y, w, h, SwpFrameChanged | SwpShowWindow);
                width = w;
                height = h;
                isFullscreen = false;
            }
        }

        /// <summary>
        ///     Cleans up resources and destroys the window and OpenGL context.
        /// </summary>
        public void Cleanup()
        {
            if (cursorHidden)
            {
                SetCursorVisible(true);
            }

            if (hGlrc != IntPtr.Zero)
            {
                Opengl32.wglMakeCurrent(IntPtr.Zero, IntPtr.Zero);
                Opengl32.wglDeleteContext(hGlrc);
                hGlrc = IntPtr.Zero;
            }

            if (hWnd != IntPtr.Zero)
            {
                User32.DestroyWindow(hWnd);
                hWnd = IntPtr.Zero;
            }

            if (hDc != IntPtr.Zero)
            {
                User32.ReleaseDC(hWnd, hDc);
                hDc = IntPtr.Zero;
            }

            keyTransitions.Clear();
            mouseButtonTransitions.Clear();
            Array.Clear(mouseButtonStates, 0, mouseButtonStates.Length);
        }

        /// <summary>
        ///     Gets the current window width.
        /// </summary>
        public int GetWindowWidth()
        {
            if (hWnd != IntPtr.Zero)
            {
                Rect clientRect;
                if (GetClientRect(hWnd, out clientRect))
                {
                    return clientRect.Right - clientRect.Left;
                }

                Rect rect;
                User32.GetWindowRect(hWnd, out rect);
                return rect.Right - rect.Left;
            }

            return width;
        }

        /// <summary>
        ///     Gets the current window height.
        /// </summary>
        public int GetWindowHeight()
        {
            if (hWnd != IntPtr.Zero)
            {
                Rect clientRect;
                if (GetClientRect(hWnd, out clientRect))
                {
                    return clientRect.Bottom - clientRect.Top;
                }

                Rect rect;
                User32.GetWindowRect(hWnd, out rect);
                return rect.Bottom - rect.Top;
            }

            return height;
        }

        /// <summary>
        ///     Gets the address of an OpenGL function.
        /// </summary>
        public IntPtr GetProcAddress(string name)
        {
            IntPtr addr = Opengl32.wglGetProcAddress(name);
            if (addr == IntPtr.Zero)
            {
                IntPtr module = Kernel32.LoadLibrary("opengl32.dll");
                addr = Kernel32.GetProcAddress(module, name);
            }

            return addr;
        }

        /// <summary>
        ///     Tries to get the last key pressed.
        /// </summary>
        public bool TryGetLastKeyPressed(out ConsoleKey key)
        {
            if (lastKeyPressed.HasValue)
            {
                key = lastKeyPressed.Value;
                lastKeyPressed = null;
                return true;
            }

            key = default;
            return false;
        }

        private const int MaxPendingInputTransitions = 512;

        private void EnqueueKeyTransition(ConsoleKey key, bool down)
        {
            if (keyTransitions.Count >= MaxPendingInputTransitions)
            {
                keyTransitions.Dequeue();
            }

            keyTransitions.Enqueue(new KeyValuePair<ConsoleKey, bool>(key, down));
        }

        private void EnqueueMouseButtonTransition(int button, bool down)
        {
            if (mouseButtonTransitions.Count >= MaxPendingInputTransitions)
            {
                mouseButtonTransitions.Dequeue();
            }

            mouseButtonTransitions.Enqueue(new KeyValuePair<int, bool>(button, down));
        }

        private void ApplyKeyState(ConsoleKey key, bool down)
        {
            if (down)
            {
                if (pressedKeys.Add(key))
                {
                    EnqueueKeyTransition(key, true);
                }

                lastKeyPressed = key;
            }
            else
            {
                if (pressedKeys.Remove(key))
                {
                    EnqueueKeyTransition(key, false);
                }

                lastKeyPressed = null;
            }
        }

        private void SetMouseButtonState(int button, bool down)
        {
            if (button < 0 || button >= mouseButtonStates.Length || mouseButtonStates[button] == down)
            {
                return;
            }

            mouseButtonStates[button] = down;
            EnqueueMouseButtonTransition(button, down);
        }

        /// <inheritdoc />
        public bool TryDequeueKeyTransition(out ConsoleKey key, out bool down)
        {
            if (keyTransitions.Count > 0)
            {
                KeyValuePair<ConsoleKey, bool> transition = keyTransitions.Dequeue();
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
            if (mouseButtonTransitions.Count > 0)
            {
                KeyValuePair<int, bool> transition = mouseButtonTransitions.Dequeue();
                button = transition.Key;
                down = transition.Value;
                return true;
            }

            button = -1;
            down = false;
            return false;
        }

        /// <summary>
        ///     Determines whether the specified console key is pressed
        /// </summary>
        /// <param name="consoleKey">The console key</param>
        /// <returns>The <see cref="bool"/></returns>
        public bool IsKeyDown(ConsoleKey consoleKey)
        {
            return pressedKeys.Contains(consoleKey);
        }

        /// <summary>Returns the keyboard modifiers currently held.</summary>
        /// <returns>The held Shift, Control and Alt keys.</returns>
        public KeyModifiers GetModifiers() => modifiers;

        /// <summary>Updates the held modifier state from a Win32 virtual key.</summary>
        /// <param name="virtualKey">The virtual key code.</param>
        /// <param name="isDown">Whether the key was pressed or released.</param>
        internal void UpdateModifierFromVirtualKey(int virtualKey, bool isDown)
        {
            int normalized = virtualKey;
            if (normalized == 0xA0 || normalized == 0xA1) normalized = 0x10;
            else if (normalized == 0xA2 || normalized == 0xA3) normalized = 0x11;
            else if (normalized == 0xA4 || normalized == 0xA5) normalized = 0x12;
            else if (normalized == 0x5B || normalized == 0x5C) normalized = 0x5B;
            if (normalized != 0x10 && normalized != 0x11 && normalized != 0x12 && normalized != 0x5B)
            {
                return;
            }

            if (isDown)
            {
                pressedModifierVirtualKeys.Add(normalized);
            }
            else
            {
                pressedModifierVirtualKeys.Remove(normalized);
            }

            KeyModifiers result = KeyModifiers.None;
            if (pressedModifierVirtualKeys.Contains(0x10)) result |= KeyModifiers.Shift;
            if (pressedModifierVirtualKeys.Contains(0x11)) result |= KeyModifiers.Control;
            if (pressedModifierVirtualKeys.Contains(0x12)) result |= KeyModifiers.Alt;
            if (pressedModifierVirtualKeys.Contains(0x5B)) result |= KeyModifiers.Super;
            modifiers = result;
        }

        /// <summary>
        ///     Gets current mouse position and button states (Win32)
        /// </summary>
        public void GetMouseState(out int x, out int y, out bool[] buttons)
        {
            buttons = new bool[5];
            GetMouseState(out x, out y, buttons.AsSpan());
        }

        /// <summary>
        ///     Gets current mouse position and button states (Win32) and copies the button states into the supplied span.
        /// </summary>
        /// <param name="x">The mouse x position output.</param>
        /// <param name="y">The mouse y position output.</param>
        /// <param name="buttons">The destination span for the button states.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public void GetMouseState(out int x, out int y, Span<bool> buttons)
        {
            POINT p;
            if (GetCursorPos(out p))
            {
                if (hWnd != IntPtr.Zero)
                {
                    POINT cp = p;
                    if (ScreenToClient(hWnd, ref cp))
                    {
                        x = cp.X;
                        y = cp.Y;
                    }
                    else
                    {
                        x = p.X;
                        y = p.Y;
                    }
                }
                else
                {
                    x = p.X;
                    y = p.Y;
                }
            }
            else
            {
                x = 0;
                y = 0;
            }

            buttons.Clear();
            if (buttons.Length > 0)
            {
                buttons[0] = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
            }
            if (buttons.Length > 1)
            {
                buttons[1] = (GetAsyncKeyState(VK_RBUTTON) & 0x8000) != 0;
            }
            if (buttons.Length > 2)
            {
                buttons[2] = (GetAsyncKeyState(VK_MBUTTON) & 0x8000) != 0;
            }
            if (buttons.Length > 3)
            {
                buttons[3] = (GetAsyncKeyState(VK_XBUTTON1) & 0x8000) != 0;
            }
            if (buttons.Length > 4)
            {
                buttons[4] = (GetAsyncKeyState(VK_XBUTTON2) & 0x8000) != 0;
            }
        }

        /// <summary>
        ///     Returns mouse wheel delta (not accumulated here)
        /// </summary>
        public float GetMouseWheel() => 0.0f;

        /// <summary>
        ///     Creates the window and assigns a BMP icon using the provided path (Win32 API)
        /// </summary>
        public bool Initialize(int width, int height, string title, string iconPath)
        {
            bool result = Initialize(width, height, title);
            if (!result)
            {
                return false;
            }

            try
            {
                const uint IMAGE_ICON = 1;
                const uint LR_LOADFROMFILE = 0x00000010;
                IntPtr hIcon = LoadImage(IntPtr.Zero, iconPath, IMAGE_ICON, 0, 0, LR_LOADFROMFILE);
                if (hIcon != IntPtr.Zero)
                {
                    const int WM_SETICON = 0x0080;
                    SendMessage(hWnd, WM_SETICON, new IntPtr(0), hIcon); // ICON_SMALL
                    SendMessage(hWnd, WM_SETICON, new IntPtr(1), hIcon); // ICON_BIG
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"Error asignando icono: {ex.Message}");
            }

            return true;
        }

        /// <summary>
        ///     Sets the window icon from the specified BMP file path (Win32 API)
        /// </summary>
        public void SetWindowIcon(string iconPath)
        {
            if (hWnd == IntPtr.Zero)
            {
                return;
            }

            const uint IMAGE_ICON = 1;
            const uint LR_LOADFROMFILE = 0x00000010;
            IntPtr hIcon = LoadImage(IntPtr.Zero, iconPath, IMAGE_ICON, 0, 0, LR_LOADFROMFILE);
            if (hIcon != IntPtr.Zero)
            {
                const int WM_SETICON = 0x0080;
                IntPtr oldSmallIcon = SendMessage(hWnd, WM_SETICON, new IntPtr(0), hIcon);
                IntPtr oldBigIcon = SendMessage(hWnd, WM_SETICON, new IntPtr(1), hIcon);
                if (oldSmallIcon != IntPtr.Zero)
                {
                    DestroyIcon(oldSmallIcon);
                }

                if (oldBigIcon != IntPtr.Zero)
                {
                    DestroyIcon(oldBigIcon);
                }
            }
        }

        /// <summary>
        /// </summary>
        /// <param name="lpModuleName"></param>
        /// <returns></returns>
        [ExcludeFromCodeCoverage]
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        /// <summary>
        ///     Sends the message using the specified h wnd
        /// </summary>
        /// <param name="hWnd">The wnd</param>
        /// <param name="Msg">The msg</param>
        /// <param name="wParam">The param</param>
        /// <param name="lParam">The param</param>
        /// <returns>The int ptr</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("user32.dll", SetLastError = true)]
        
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        /// <summary>
        ///     Loads the image using the specified h inst
        /// </summary>
        /// <param name="hInst">The inst</param>
        /// <param name="lpszName">The lpsz name</param>
        /// <param name="uType">The type</param>
        /// <param name="cxDesired">The cx desired</param>
        /// <param name="cyDesired">The cy desired</param>
        /// <param name="fuLoad">The fu load</param>
        /// <returns>The int ptr</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("user32.dll", SetLastError = true)]
        
        private static extern IntPtr LoadImage(IntPtr hInst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);

        /// <summary>
        ///     Shows or hides the Win32 cursor counter for the given mode.
        /// </summary>
        [ExcludeFromCodeCoverage]
        [DllImport("user32.dll")]
        private static extern int ShowCursor(bool bShow);

        /// <summary>
        ///     Gets the cursor position.
        /// </summary>
        /// <param name="lpPoint">The output point.</param>
        [ExcludeFromCodeCoverage]

        [DllImport("user32.dll")]
        
        private static extern bool GetCursorPos(out POINT lpPoint);

        [ExcludeFromCodeCoverage]

        [DllImport("user32.dll")]
        
        private static extern bool ScreenToClient(IntPtr hWnd, ref POINT lpPoint);

        [ExcludeFromCodeCoverage]

        [DllImport("user32.dll", SetLastError = true)]
        
        private static extern bool GetClientRect(IntPtr hWnd, out Rect lpRect);

        [ExcludeFromCodeCoverage]

        [DllImport("user32.dll")]
        
        private static extern short GetAsyncKeyState(int vKey);

        [ExcludeFromCodeCoverage]

        [DllImport("user32.dll")]
        
        private static extern bool GetMessage(out Msg lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint uRemoveMsg);

        [ExcludeFromCodeCoverage]

        [DllImport("user32.dll")]
        
        private static extern IntPtr DispatchMessage(ref Msg lpMsg);

        [ExcludeFromCodeCoverage]

        [DllImport("user32.dll")]
        
        private static extern bool TranslateMessage(ref Msg lpMsg);

        /// <summary>
        ///     The point structure
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct POINT
        {
            /// <summary>
            ///     The x
            /// </summary>
            public int X;

            /// <summary>
            ///     The y
            /// </summary>
            public int Y;
        }

        private const int VK_LBUTTON = 0x01;
        private const int VK_RBUTTON = 0x02;
        private const int VK_MBUTTON = 0x04;
        private const int VK_XBUTTON1 = 0x05;
        private const int VK_XBUTTON2 = 0x06;

        /// <summary>
        ///     Window procedure callback for handling window messages.
        /// </summary>
        private IntPtr WindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            switch ((WindowMessage) msg)
            {
                case WindowMessage.Close:
                    running = false;
                    User32.DestroyWindow(hWnd);
                    return IntPtr.Zero;
                case WindowMessage.KeyDown:
                    UpdateModifierFromVirtualKey(wParam.ToInt32(), true);
                    ApplyKeyState((ConsoleKey) wParam.ToInt32(), true);
                    break;
                case WindowMessage.KeyUp:
                    UpdateModifierFromVirtualKey(wParam.ToInt32(), false);
                    ApplyKeyState((ConsoleKey) wParam.ToInt32(), false);
                    break;
                case (WindowMessage) 0x0201: // WM_LBUTTONDOWN
                    SetMouseButtonState(0, true);
                    break;
                case (WindowMessage) 0x0202: // WM_LBUTTONUP
                    SetMouseButtonState(0, false);
                    break;
                case (WindowMessage) 0x0204: // WM_RBUTTONDOWN
                    SetMouseButtonState(1, true);
                    break;
                case (WindowMessage) 0x0205: // WM_RBUTTONUP
                    SetMouseButtonState(1, false);
                    break;
                case (WindowMessage) 0x0207: // WM_MBUTTONDOWN
                    SetMouseButtonState(2, true);
                    break;
                case (WindowMessage) 0x0208: // WM_MBUTTONUP
                    SetMouseButtonState(2, false);
                    break;
                case (WindowMessage) 0x020B: // WM_XBUTTONDOWN
                {
                    long highWord = wParam.ToInt64() >> 16;
                    SetMouseButtonState((highWord & 0xFFFF) == 2 ? 4 : 3, true);
                    break;
                }
                case (WindowMessage) 0x020C: // WM_XBUTTONUP
                {
                    long highWord = wParam.ToInt64() >> 16;
                    SetMouseButtonState((highWord & 0xFFFF) == 2 ? 4 : 3, false);
                    break;
                }
                case (WindowMessage) 0x0102: // WM_CHAR
                    char c = (char) wParam.ToInt32();
                    if (!char.IsControl(c))
                    {
                        if (inputCharBuffer == null) inputCharBuffer = string.Empty;
                        inputCharBuffer += c;
                    }

                    break;
                case WindowMessage.Size:
                    width = lParam.ToInt32() & 0xFFFF;
                    height = (lParam.ToInt32() >> 16) & 0xFFFF;
                    break;
                case WindowMessage.OnDestroy:
                    running = false;
                    break;
                case WindowMessage.SetCursor:
                    if (cursorHidden)
                    {
                        User32.SetCursor(IntPtr.Zero);
                        return new IntPtr(1);
                    }

                    break;
            }

            return User32.DefWindowProc(hWnd, msg, wParam, lParam);
        }

        /// <summary>
        ///     Gets the win 32 error meaning using the specified error code
        /// </summary>
        /// <param name="errorCode">The error code</param>
        /// <returns>The win 32 error meaning</returns>
        internal string GetWin32ErrorMeaning(int errorCode)
        {
            switch (errorCode)
            {
                case 1406: return "ERROR_CREATE_FAILED: Cannot create a top-level child window.";
                case 1407: return "ERROR_NO_WINDOW_CLASS: Cannot find window class.";
                case 2: return "ERROR_FILE_NOT_FOUND: The system cannot find the file specified.";
                case 5: return "ERROR_ACCESS_DENIED: Access is denied.";
                case 87: return "ERROR_INVALID_PARAMETER: The parameter is incorrect.";
                case 8: return "ERROR_NOT_ENOUGH_MEMORY: Not enough storage is available to process this command.";
                case 1816: return "ERROR_NOT_ENOUGH_QUOTA: Not enough quota is available to process this command.";
                default: return "Unknown error.";
            }
        }

        /// <summary>
        ///     Destroys the icon using the specified h icon
        /// </summary>
        /// <param name="hIcon">The icon</param>
        /// <returns>The bool</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("user32.dll", SetLastError = true)]
        
        private static extern bool DestroyIcon(IntPtr hIcon);

        /// <summary>
        ///     Delegate for window procedure callback.
        /// </summary>
        private delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        /// <summary>
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate IntPtr WglCreateContextAttribsARB(IntPtr hdc, IntPtr hShareContext, int[] attribs);

        /// <summary>
        ///     Tries to get the last input characters.
        /// </summary>
        public bool TryGetLastInputCharacters(out string chars)
        {
            if (!string.IsNullOrEmpty(inputCharBuffer))
            {
                chars = inputCharBuffer;
                inputCharBuffer = null;
                return true;
            }

            chars = null;
            return false;
        }

        /// <summary>
        ///     Gets the window position on the X axis.
        /// </summary>
        /// <returns>The X position of the window.</returns>
        public int GetWindowPositionX()
        {
            if (hWnd != IntPtr.Zero)
            {
                Rect rect;
                if (User32.GetWindowRect(hWnd, out rect) != 0)
                {
                    return rect.Left;
                }
            }

            return 0;
        }

        /// <summary>
        ///     Gets the window position on the Y axis.
        /// </summary>
        /// <returns>The Y position of the window.</returns>
        public int GetWindowPositionY()
        {
            if (hWnd != IntPtr.Zero)
            {
                Rect rect;
                if (User32.GetWindowRect(hWnd, out rect) != 0)
                {
                    return rect.Top;
                }
            }

            return 0;
        }

        /// <summary>
        ///     Gets the window metrics including position, size, and framebuffer size.
        /// </summary>
        /// <param name="winX">The window X position.</param>
        /// <param name="winY">The window Y position.</param>
        /// <param name="winW">The window width.</param>
        /// <param name="winH">The window height.</param>
        /// <param name="fbW">The framebuffer width.</param>
        /// <param name="fbH">The framebuffer height.</param>
        public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
        {
            winX = GetWindowPositionX();
            winY = GetWindowPositionY();
            winW = GetWindowWidth();
            winH = GetWindowHeight();
            fbW = winW; // In this case, assume the framebuffer has the same size as the window
            fbH = winH;
        }

        /// <summary>
        ///     Gets the mouse position relative to the view.
        /// </summary>
        /// <param name="x">The mouse X position.</param>
        /// <param name="y">The mouse Y position.</param>
        public void GetMousePositionInView(out float x, out float y)
        {
            GetMouseState(out int mouseX, out int mouseY, out bool[] buttons);
            int winW = GetWindowWidth();
            int winH = GetWindowHeight();
            x = (float) mouseX / winW;
            y = (float) mouseY / winH;
        }
    }
}

#endif