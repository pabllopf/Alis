// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MacNativePlatform.cs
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
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using Alis.Core.Aspect.Logging;
using Alis.Core.Graphic.Platforms.Osx.Native;

namespace Alis.Core.Graphic.Platforms.Osx
{
    /// <summary>
    ///     Native platform for macOS, coordinating the window and OpenGL context
    /// </summary>
    public class MacNativePlatform : INativePlatform, ISpanNativePlatform, IModifierKeySource, ICursorVisibilityPlatform, IWindowModePlatform, ISwapIntervalPlatform, IKeyTransitionSource, IMouseButtonTransitionSource
    {
        /// <summary>True while the native system pointer was hidden for the custom game cursor.</summary>
        private bool cursorHidden;
        /// <summary>True while waiting for AppKit to finish an asynchronous fullscreen transition.</summary>
        private bool fullscreenTransitionPending;
        /// <summary>Last fullscreen mode requested by the game.</summary>
        private bool fullscreenRequested;
        /// <summary>
        /// </summary>
        private static IntPtr _openGlHandle = IntPtr.Zero;

        /// <summary>Bit mask of the current NSEvent modifier flags for Shift.</summary>
        private const ulong NsEventModifierShift = 1UL << 17;

        /// <summary>Bit mask of the current NSEvent modifier flags for Control.</summary>
        private const ulong NsEventModifierControl = 1UL << 18;

        /// <summary>Bit mask of the current NSEvent modifier flags for Option/Alt.</summary>
        private const ulong NsEventModifierOption = 1UL << 19;

        /// <summary>Bit mask of the current NSEvent modifier flags for Command.</summary>
        private const ulong NsEventModifierCommand = 1UL << 20;

        /// <summary>Currently held keyboard modifiers.</summary>
        private Alis.Core.Aspect.Fluent.KeyModifiers modifiers = Alis.Core.Aspect.Fluent.KeyModifiers.None;

        /// <summary>
        ///     The mouse buttons
        /// </summary>
        internal readonly bool[] mouseButtons = new bool[5];

        /// <summary>
        ///     The pressed keys
        /// </summary>
        internal readonly HashSet<ConsoleKey> pressedKeys = new HashSet<ConsoleKey>();

        /// <summary>
        ///     Accumulated printable characters captured from native key-down events.
        /// </summary>
        internal readonly StringBuilder pendingInputCharacters = new StringBuilder();

        private readonly Queue<KeyValuePair<ConsoleKey, bool>> keyTransitions = new Queue<KeyValuePair<ConsoleKey, bool>>();
        private readonly Queue<KeyValuePair<int, bool>> mouseButtonTransitions = new Queue<KeyValuePair<int, bool>>();

        /// <summary>
        /// </summary>
        private MacOpenGLContext glContext;

        /// <summary>
        /// </summary>
        private ConsoleKey? lastKeyPressed;

        /// <summary>
        ///     The mouse wheel
        /// </summary>
        internal float mouseWheel;

        /// <summary>
        ///     The mouse x
        /// </summary>
        internal int mouseX;

        /// <summary>
        ///     The mouse y
        /// </summary>
        internal int mouseY;

        /// <summary>
        /// </summary>
        private IntPtr pool, app, distantPast, runLoopMode;

        /// <summary>
        /// </summary>
        private MacWindow window;

        /// <summary>
        /// </summary>
        /// <param name="w"></param>
        /// <param name="h"></param>
        /// <param name="t"></param>
        /// <returns></returns>
        [ExcludeFromCodeCoverage]
        public bool Initialize(int width, int height, string title)
        {
            pendingInputCharacters.Clear();
            pressedKeys.Clear();
            keyTransitions.Clear();
            mouseButtonTransitions.Clear();
            ObjectiveCInterop.NSApplicationLoad();
            pool = ObjectiveCInterop.objc_msgSend(ObjectiveCInterop.Class("NSAutoreleasePool"), ObjectiveCInterop.Sel("new"));
            app = ObjectiveCInterop.objc_msgSend(ObjectiveCInterop.Class("NSApplication"), ObjectiveCInterop.Sel("sharedApplication"));
            ObjectiveCInterop.objc_msgSend_void_Long(app, ObjectiveCInterop.Sel("setActivationPolicy:"), MacConstants.NsApplicationActivationPolicyRegular);
            ObjectiveCInterop.objc_msgSend_void_Bool(app, ObjectiveCInterop.Sel("activateIgnoringOtherApps:"), true);
            ObjectiveCInterop.objc_msgSend_void(app, ObjectiveCInterop.Sel("finishLaunching"));
            window = new MacWindow(width, height, title);
            glContext = new MacOpenGLContext(window);
            ObjectiveCInterop.objc_msgSend_void_IntPtr(window.Handle, ObjectiveCInterop.Sel("makeKeyAndOrderFront:"), IntPtr.Zero);
            distantPast = ObjectiveCInterop.objc_msgSend(ObjectiveCInterop.Class("NSDate"), ObjectiveCInterop.Sel("distantPast"));
            runLoopMode = ObjectiveCInterop.CFStringCreateWithCString(IntPtr.Zero, "kCFRunLoopDefaultMode", MacConstants.KCfStringEncodingUtf8);

            return true;
        }

        /// <summary>
        /// </summary>
        public void ShowWindow() => ShowNativeWindow(window);

        /// <summary>
        /// </summary>
        public void HideWindow() => HideNativeWindow(window);

        /// <summary>
        /// </summary>
        /// <param name="t"></param>
        public void SetTitle(string title) => SetNativeTitle(window, title);

        /// <summary>
        /// </summary>
        /// <param name="width"></param>
        /// <param name="height"></param>
        public void SetSize(int width, int height) => SetNativeSize(window, width, height);

        /// <summary>
        /// </summary>
        public void MakeContextCurrent() => MakeNativeContextCurrent(glContext);

        /// <summary>
        /// </summary>
        public void SwapBuffers() => SwapNativeBuffers(glContext);

        /// <summary>Disables driver vsync so the engine's FPS limiter can pace 30/60/120 Hz deterministically.</summary>
        /// <param name="interval">Swap interval (0 disables vsync).</param>
        public void SetSwapInterval(int interval) => SetNativeSwapInterval(glContext, interval);

        [ExcludeFromCodeCoverage]
        private static void SetNativeSwapInterval(MacOpenGLContext target, int interval) => target?.SetSwapInterval(interval);

        /// <summary>
        /// </summary>
        /// <returns></returns>
        public bool IsWindowVisible() => IsNativeWindowVisible(window);

        /// <summary>
        /// </summary>
        /// <returns></returns>
        public int GetWindowWidth()
        {
            window?.RefreshSize();
            return GetNativeWindowWidth(window);
        }

        /// <summary>
        /// </summary>
        /// <returns></returns>
        public int GetWindowHeight()
        {
            window?.RefreshSize();
            return GetNativeWindowHeight(window);
        }

        [ExcludeFromCodeCoverage]
        private static void ShowNativeWindow(MacWindow target) => target?.Show();

        [ExcludeFromCodeCoverage]
        private static void HideNativeWindow(MacWindow target) => target?.Hide();

        [ExcludeFromCodeCoverage]
        private static void SetNativeTitle(MacWindow target, string title) => target?.SetTitle(title);

        [ExcludeFromCodeCoverage]
        private static void SetNativeSize(MacWindow target, int width, int height) => target?.SetSize(width, height);

        [ExcludeFromCodeCoverage]
        private static void MakeNativeContextCurrent(MacOpenGLContext target) => target?.MakeCurrent();

        [ExcludeFromCodeCoverage]
        private static void SwapNativeBuffers(MacOpenGLContext target) => target?.SwapBuffers();

        [ExcludeFromCodeCoverage]
        private static bool IsNativeWindowVisible(MacWindow target) => target?.IsVisible() ?? false;

        [ExcludeFromCodeCoverage]
        private static int GetNativeWindowWidth(MacWindow target) => target?.Width ?? 0;

        [ExcludeFromCodeCoverage]
        private static int GetNativeWindowHeight(MacWindow target) => target?.Height ?? 0;

        /// <summary>
        ///     Shows or hides the macOS system pointer while the game draws its own cursor.
        /// </summary>
        /// <param name="visible">True to show the pointer, false to hide it.</param>
        public void SetCursorVisible(bool visible)
        {
            uint display = ObjectiveCInterop.CGMainDisplayID();
            if (visible && cursorHidden)
            {
                ObjectiveCInterop.NSCursorUnhide();
                if (display != 0)
                {
                    ObjectiveCInterop.CGDisplayShowCursor(display);
                }

                cursorHidden = false;
            }
            else if (!visible && !cursorHidden)
            {
                if (display != 0)
                {
                    ObjectiveCInterop.CGDisplayHideCursor(display);
                }

                ObjectiveCInterop.NSCursorHide();
                cursorHidden = true;
            }
        }

        /// <summary>True while AppKit reports the window in native fullscreen mode.</summary>
        public bool IsFullscreen
        {
            get
            {
                if (window == null || window.Handle == IntPtr.Zero)
                {
                    return false;
                }

                ulong styleMask = ObjectiveCInterop.objc_msgSend_UL(window.Handle, ObjectiveCInterop.Sel("styleMask"));
                return (styleMask & MacConstants.NsWindowStyleMaskFullScreen) != 0;
            }
        }

        /// <summary>Requests native macOS fullscreen or windowed mode using the standard title-bar transition.</summary>
        /// <param name="fullscreen">True for fullscreen, false for a resizable window.</param>
        public void SetFullscreen(bool fullscreen)
        {
            if (window == null || window.Handle == IntPtr.Zero)
            {
                return;
            }

            bool actual = IsFullscreen;
            if (actual == fullscreen)
            {
                fullscreenRequested = fullscreen;
                fullscreenTransitionPending = false;
                return;
            }

            if (fullscreenTransitionPending && fullscreenRequested == fullscreen)
            {
                return;
            }

            fullscreenRequested = fullscreen;
            fullscreenTransitionPending = true;
            ObjectiveCInterop.objc_msgSend_void_IntPtr(window.Handle, ObjectiveCInterop.Sel("toggleFullScreen:"), IntPtr.Zero);
        }

        /// <summary>Shows the system pointer and releases the native window resources.</summary>
        public void Cleanup()
        {
            if (cursorHidden)
            {
                SetCursorVisible(true);
            }

            pressedKeys.Clear();
            pendingInputCharacters.Clear();
            keyTransitions.Clear();
            mouseButtonTransitions.Clear();
            ReleaseNativePool(pool);
        }

        [ExcludeFromCodeCoverage]
        private static void ReleaseNativePool(IntPtr poolHandle)
        {
            if (poolHandle != IntPtr.Zero)
            {
                ObjectiveCInterop.objc_msgSend_void(poolHandle, ObjectiveCInterop.Sel("release"));
            }
        }

        /// <summary>
        /// </summary>
        /// <returns></returns>
        [ExcludeFromCodeCoverage]
        public bool PollEvents()
        {
            if (fullscreenTransitionPending && IsFullscreen == fullscreenRequested)
            {
                fullscreenTransitionPending = false;
            }

            // Drain pointer movement and wheel events in the same frame so cursor tracking never
            // falls behind, but stop after one button/key transition so press and release edges
            // are still observed separately by PointerState even when both happen quickly.
            const int maxEventsPerFrame = 256;
            for (int processed = 0; processed < maxEventsPerFrame; processed++)
            {
                IntPtr evt = ObjectiveCInterop.objc_msgSend_UL_IntPtr_IntPtr_Bool(app,
                    ObjectiveCInterop.Sel("nextEventMatchingMask:untilDate:inMode:dequeue:"),
                    ulong.MaxValue, distantPast, runLoopMode, true);
                if (evt == IntPtr.Zero)
                {
                    break;
                }

                IntPtr eventType = ObjectiveCInterop.objc_msgSend(evt, ObjectiveCInterop.Sel("type"));
                int type = eventType.ToInt32();
                if (!ProcessEvent(evt, type, out bool shouldContinue))
                {
                    return shouldContinue;
                }
            }

            return IsWindowVisible();
        }

        [ExcludeFromCodeCoverage]
        private bool ProcessEvent(IntPtr evt, int type, out bool shouldContinue)
        {
            shouldContinue = true;
            if (IsMouseEvent(type))
            {
                HandleMouseEvent(evt, type);
                if (!IsWindowVisible())
                {
                    shouldContinue = false;
                    return false;
                }

                if (IsPointerTransitionEvent(type))
                {
                    shouldContinue = false;
                    return true;
                }

                return true;
            }

            if (type == 10)
            {
                UpdateModifiersFromEvent(evt);
                HandleKeyDownEvent(evt);
                shouldContinue = IsWindowVisible();
                return false;
            }

            if (type == 11)
            {
                UpdateModifiersFromEvent(evt);
                HandleKeyUpEvent(evt);
                shouldContinue = IsWindowVisible();
                return false;
            }

            if (type == 12)
            {
                UpdateModifiersFromEvent(evt);
            }

            ObjectiveCInterop.objc_msgSend_void_IntPtr(app, ObjectiveCInterop.Sel("sendEvent:"), evt);
            ObjectiveCInterop.objc_msgSend_void(app, ObjectiveCInterop.Sel("updateWindows"));
            if (!IsWindowVisible())
            {
                shouldContinue = false;
                return false;
            }

            return true;
        }

        [ExcludeFromCodeCoverage]
        private static bool IsPointerTransitionEvent(int type) =>
            type == 1 || type == 2 || type == 3 || type == 4 || type == 25 || type == 26;

        /// <summary>
        ///     Determines whether the specified event type is a mouse event.
        /// </summary>
        /// <param name="type">The event type.</param>
        /// <returns>true if the event type is a mouse event; otherwise, false.</returns>
        [ExcludeFromCodeCoverage]
        private static bool IsMouseEvent(int type) => type == 1 || type == 2 || type == 3 || type == 4 || type == 5 ||
                                                      type == 6 || type == 7 || type == 22 || type == 25 || type == 26 || type == 27;

        /// <summary>
        ///     Handles a mouse event by updating the mouse position and button states.
        /// </summary>
        /// <param name="evt">The native event pointer.</param>
        /// <param name="type">The event type.</param>
        /// <returns>true if the window is still visible; otherwise, false.</returns>
        [ExcludeFromCodeCoverage]
        private bool HandleMouseEvent(IntPtr evt, int type)
        {
            UpdateMousePosition(evt);

            switch (type)
            {
                case 1:
                    SetMouseButtonState(0, true);
                    break;
                case 2:
                    SetMouseButtonState(0, false);
                    break;
                case 3:
                    SetMouseButtonState(1, true);
                    break;
                case 4:
                    SetMouseButtonState(1, false);
                    break;
                case 22:
                    double deltaY = ObjectiveCInterop.objc_msgSend_double(evt, ObjectiveCInterop.Sel("deltaY"));
                    mouseWheel += (float) deltaY;
                    break;
                case 25:
                    SetMouseButtonState(2, true);
                    break;
                case 26:
                    SetMouseButtonState(2, false);
                    break;
            }

            ObjectiveCInterop.objc_msgSend_void_IntPtr(app, ObjectiveCInterop.Sel("sendEvent:"), evt);
            ObjectiveCInterop.objc_msgSend_void(app, ObjectiveCInterop.Sel("updateWindows"));
            return IsWindowVisible();
        }

        /// <summary>
        ///     Updates the stored mouse position from the native event.
        /// </summary>
        /// <param name="evt">The native event pointer.</param>
        [ExcludeFromCodeCoverage]
        internal void UpdateMousePosition(IntPtr evt)
        {
            NsPoint location = ObjectiveCInterop.objc_msgSend_NSPoint(evt, ObjectiveCInterop.Sel("locationInWindow"));
            mouseX = (int) Math.Round(location.X);
            mouseY = (int) Math.Round(location.Y);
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

        /// <summary>Updates a mouse button state and queues its transition for ImGui input.</summary>
        private void SetMouseButtonState(int button, bool down)
        {
            if (button < 0 || button >= mouseButtons.Length || mouseButtons[button] == down)
            {
                return;
            }

            mouseButtons[button] = down;
            EnqueueMouseButtonTransition(button, down);
        }

        /// <summary>Returns the keyboard modifiers currently held.</summary>
        /// <returns>The held Shift, Control, Alt and Command keys.</returns>
        public Alis.Core.Aspect.Fluent.KeyModifiers GetModifiers() => modifiers;

        /// <summary>Maps native NSEvent modifier flags to engine key modifiers.</summary>
        /// <param name="flags">Raw NSEvent modifierFlags value.</param>
        /// <returns>The matching engine key modifiers.</returns>
        public static Alis.Core.Aspect.Fluent.KeyModifiers ModifiersFromFlags(ulong flags)
        {
            Alis.Core.Aspect.Fluent.KeyModifiers result = Alis.Core.Aspect.Fluent.KeyModifiers.None;
            if ((flags & NsEventModifierShift) != 0)
            {
                result |= Alis.Core.Aspect.Fluent.KeyModifiers.Shift;
            }

            if ((flags & NsEventModifierControl) != 0)
            {
                result |= Alis.Core.Aspect.Fluent.KeyModifiers.Control;
            }

            if ((flags & NsEventModifierOption) != 0)
            {
                result |= Alis.Core.Aspect.Fluent.KeyModifiers.Alt;
            }

            if ((flags & NsEventModifierCommand) != 0)
            {
                result |= Alis.Core.Aspect.Fluent.KeyModifiers.Super;
            }

            return result;
        }

        /// <summary>Refreshes the held modifier state from a native NSEvent.</summary>
        /// <param name="evt">The native event pointer.</param>
        private void UpdateModifiersFromEvent(IntPtr evt)
        {
            if (evt == IntPtr.Zero)
            {
                return;
            }

            ulong flags = ObjectiveCInterop.objc_msgSend_UL(evt, ObjectiveCInterop.Sel("modifierFlags"));
            modifiers = ModifiersFromFlags(flags);
        }

        /// <summary>
        ///     Handles a key down event by extracting the key and updating the pressed keys state.
        /// </summary>
        /// <param name="evt">The native event pointer.</param>
        internal void HandleKeyDownEvent(IntPtr evt)
        {
            int keyCode = ObjectiveCInterop.objc_msgSend_Int(evt, ObjectiveCInterop.Sel("keyCode"));
            string characters = ExtractCharactersFromEvent(evt);
            char c = string.IsNullOrEmpty(characters) ? '\0' : characters[0];

            if (!TryMapSpecialKey(keyCode, out ConsoleKey mappedKey))
            {
                MapCharacterKey(c, true);
                if (!IsControlOrCommandHeld(evt))
                {
                    AppendInputCharacters(characters);
                }

                return;
            }

            lastKeyPressed = mappedKey;
            if (pressedKeys.Add(mappedKey))
            {
                EnqueueKeyTransition(mappedKey, true);
            }
        }

        /// <summary>
        ///     Determines whether the event carries the Control or Command shortcut modifier.
        /// </summary>
        /// <param name="evt">The native NSEvent pointer.</param>
        /// <returns>True when text input should be suppressed for a shortcut.</returns>
        private static bool IsControlOrCommandHeld(IntPtr evt)
        {
            if (evt == IntPtr.Zero)
            {
                return false;
            }

            ulong flags = ObjectiveCInterop.objc_msgSend_UL(evt, ObjectiveCInterop.Sel("modifierFlags"));
            return (flags & (NsEventModifierControl | NsEventModifierCommand)) != 0;
        }

        /// <summary>
        ///     Appends printable characters to the pending UTF-8 text input buffer.
        /// </summary>
        /// <param name="characters">The characters produced by the key event.</param>
        internal void AppendInputCharacters(string characters)
        {
            if (string.IsNullOrEmpty(characters))
            {
                return;
            }

            for (int i = 0; i < characters.Length; i++)
            {
                char c = characters[i];
                if (!char.IsControl(c))
                {
                    pendingInputCharacters.Append(c);
                }
            }
        }

        /// <summary>
        ///     Handles a key up event by extracting the key and removing it from the pressed keys state.
        /// </summary>
        /// <param name="evt">The native event pointer.</param>
        internal void HandleKeyUpEvent(IntPtr evt)
        {
            int keyCode = ObjectiveCInterop.objc_msgSend_Int(evt, ObjectiveCInterop.Sel("keyCode"));
            string characters = ExtractCharactersFromEvent(evt);
            char c = string.IsNullOrEmpty(characters) ? '\0' : characters[0];

            if (!TryMapSpecialKey(keyCode, out ConsoleKey mappedKey))
            {
                MapCharacterKey(c, false);
                return;
            }

            if (pressedKeys.Remove(mappedKey))
            {
                EnqueueKeyTransition(mappedKey, false);
            }
        }

        /// <summary>
        ///     Extracts the characters from a native key event.
        /// </summary>
        /// <param name="evt">The native event pointer.</param>
        /// <returns>The characters, or an empty string if none.</returns>
        private static string ExtractCharactersFromEvent(IntPtr evt)
        {
            if (evt == IntPtr.Zero)
            {
                return string.Empty;
            }

            IntPtr nsString = ObjectiveCInterop.objc_msgSend(evt, ObjectiveCInterop.Sel("characters"));
            if (nsString == IntPtr.Zero)
            {
                return string.Empty;
            }

            IntPtr utf8Ptr = ObjectiveCInterop.objc_msgSend(nsString, ObjectiveCInterop.Sel("UTF8String"));
            if (utf8Ptr == IntPtr.Zero)
            {
                return string.Empty;
            }

            return ReadNullTerminatedUtf8(utf8Ptr);
        }

        private static string ReadNullTerminatedUtf8(IntPtr utf8Ptr)
        {
            if (utf8Ptr == IntPtr.Zero)
            {
                return string.Empty;
            }

            int length = 0;
            while (Marshal.ReadByte(utf8Ptr, length) != 0)
            {
                length++;
            }

            if (length == 0)
            {
                return string.Empty;
            }

            byte[] bytes = new byte[length];
            Marshal.Copy(utf8Ptr, bytes, 0, length);
            return Encoding.UTF8.GetString(bytes, 0, bytes.Length);
        }

        /// <summary>
        ///     The special key map
        /// </summary>
        private static readonly Dictionary<int, ConsoleKey> SpecialKeyMap = new Dictionary<int, ConsoleKey>
        {
            { 123, ConsoleKey.LeftArrow },
            { 124, ConsoleKey.RightArrow },
            { 125, ConsoleKey.DownArrow },
            { 126, ConsoleKey.UpArrow },
            { 115, ConsoleKey.Home },
            { 119, ConsoleKey.End },
            { 116, ConsoleKey.PageUp },
            { 121, ConsoleKey.PageDown },
            { 51, ConsoleKey.Backspace },
            { 117, ConsoleKey.Delete },
            { 36, ConsoleKey.Enter },
            { 48, ConsoleKey.Tab },
            { 53, ConsoleKey.Escape },
            { 122, ConsoleKey.F1 },
            { 120, ConsoleKey.F2 },
            { 99, ConsoleKey.F3 },
            { 118, ConsoleKey.F4 },
            { 96, ConsoleKey.F5 },
            { 97, ConsoleKey.F6 },
            { 98, ConsoleKey.F7 },
            { 100, ConsoleKey.F8 },
            { 101, ConsoleKey.F9 },
            { 109, ConsoleKey.F10 },
            { 103, ConsoleKey.F11 },
            { 111, ConsoleKey.F12 },
            { 54, ConsoleKey.RightWindows },
            { 55, ConsoleKey.LeftWindows }
        };

        /// <summary>
        ///     Maps a macOS virtual key code to a ConsoleKey value.
        /// </summary>
        /// <param name="keyCode">The macOS key code.</param>
        /// <param name="mappedKey">The mapped ConsoleKey.</param>
        /// <returns>true if the key was mapped; otherwise, false.</returns>
        private static bool TryMapSpecialKey(int keyCode, out ConsoleKey mappedKey) => SpecialKeyMap.TryGetValue(keyCode, out mappedKey);

        /// <summary>
        ///     Maps a character key event to a ConsoleKey and updates the pressed keys state.
        /// </summary>
        /// <param name="c">The character.</param>
        /// <param name="isKeyDown">Whether the key is being pressed down.</param>
        internal void MapCharacterKey(char c, bool isKeyDown)
        {
            ConsoleKey? mapped = null;

            if ((c >= '0') && (c <= '9'))
            {
                mapped = (ConsoleKey) ((int) ConsoleKey.D0 + (c - '0'));
            }
            else if ((c >= 'A') && (c <= 'Z'))
            {
                mapped = (ConsoleKey) ((int) ConsoleKey.A + (c - 'A'));
            }
            else if ((c >= 'a') && (c <= 'z'))
            {
                mapped = (ConsoleKey) ((int) ConsoleKey.A + (c - 'a'));
            }
            else
            {
                mapped = MapSymbolKey(c);
            }

            if (!mapped.HasValue)
            {
                return;
            }

            if (isKeyDown)
            {
                lastKeyPressed = mapped.Value;
                if (pressedKeys.Add(mapped.Value))
                {
                    EnqueueKeyTransition(mapped.Value, true);
                }
            }
            else if (pressedKeys.Remove(mapped.Value))
            {
                EnqueueKeyTransition(mapped.Value, false);
            }
        }

        /// <summary>
        ///     Maps a symbol character to a ConsoleKey value.
        /// </summary>
        /// <param name="c">The character.</param>
        /// <returns>The mapped ConsoleKey, or null if not mapped.</returns>
        private static ConsoleKey? MapSymbolKey(char c)
        {
            switch (c)
            {
                case ' ': return ConsoleKey.Spacebar;
                case '\n':
                case '\r': return ConsoleKey.Enter;
                case '\t': return ConsoleKey.Tab;
                case (char) 27: return ConsoleKey.Escape;
                case (char) 8: return ConsoleKey.Backspace;
                case (char) 127: return ConsoleKey.Delete;
                case '-': return ConsoleKey.OemMinus;
                case '+': return ConsoleKey.OemPlus;
                case ',': return ConsoleKey.OemComma;
                case '.': return ConsoleKey.OemPeriod;
                case '/': return ConsoleKey.Oem2;
                case ';': return ConsoleKey.Oem1;
                case '\\': return ConsoleKey.Oem5;
                case '[': return ConsoleKey.Oem4;
                case ']': return ConsoleKey.Oem6;
                case '`': return ConsoleKey.Oem3;
                default: return null;
            }
        }

        /// <summary>
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public bool TryGetLastKeyPressed(out ConsoleKey key)
        {
            if (lastKeyPressed.HasValue)
            {
                key = lastKeyPressed.Value;
                lastKeyPressed = null;
                return true;
            }

            key = default(ConsoleKey);
            return false;
        }

        /// <summary>
        ///     Gets the current mouse state (position and buttons)
        /// </summary>
        public void GetMouseState(out int x, out int y, out bool[] buttons)
        {
            buttons = new bool[mouseButtons.Length];
            GetMouseState(out x, out y, buttons.AsSpan());
        }

        /// <summary>
        ///     Gets the current mouse position and copies the button states into the supplied span.
        /// </summary>
        /// <param name="x">The mouse x position output.</param>
        /// <param name="y">The mouse y position output.</param>
        /// <param name="buttons">The destination span for the button states.</param>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public void GetMouseState(out int x, out int y, Span<bool> buttons)
        {
            int width = GetWindowWidth();
            int height = GetWindowHeight();

            // The stored coordinates come from locationInWindow (origin at the bottom-left corner)
            // and are converted to the engine convention: top-left origin with Y pointing down.
            int px = mouseX;
            int py = height - mouseY;
            if (width > 0 && px > width)
            {
                px = width;
            }

            if (px < 0)
            {
                px = 0;
            }

            if (height > 0 && py > height)
            {
                py = height;
            }

            if (py < 0)
            {
                py = 0;
            }

            x = px;
            y = py;
            int copyLength = Math.Min(buttons.Length, mouseButtons.Length);
            mouseButtons.AsSpan(0, copyLength).CopyTo(buttons);
        }


        /// <summary>
        ///     Gets the mouse wheel delta (vertical) and consumes it
        /// </summary>
        public float GetMouseWheel()
        {
            float v = mouseWheel;
            mouseWheel = 0.0f;
            return v;
        }

        /// <summary>
        ///     Gets the last input characters.
        /// </summary>
        /// <param name="chars">The last input characters.</param>
        /// <returns>true if characters were available; otherwise, false.</returns>
        public bool TryGetLastInputCharacters(out string chars)
        {
            if (pendingInputCharacters.Length > 0)
            {
                chars = pendingInputCharacters.ToString();
                pendingInputCharacters.Clear();
                return true;
            }

            chars = string.Empty;
            return false;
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
        ///     Gets the window position on the X axis.
        /// </summary>
        /// <returns>The X position of the window.</returns>
        [ExcludeFromCodeCoverage]
        public int GetWindowPositionX()
        {
            NsRect frame = window.GetFrame();
            return (int) frame.x;
        }

        /// <summary>
        ///     Gets the window position on the Y axis.
        /// </summary>
        /// <returns>The Y position of the window.</returns>
        [ExcludeFromCodeCoverage]
        public int GetWindowPositionY()
        {
            NsRect frame = window.GetFrame();
            return (int) frame.y;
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
        [ExcludeFromCodeCoverage]
        public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
        {
            NsRect frame = ObjectiveCInterop.GetWindowFrame(window.Handle);
            winX = (int) frame.x;
            winY = (int) frame.y;

            IntPtr contentView = ObjectiveCInterop.objc_msgSend(window.Handle, ObjectiveCInterop.Sel("contentView"));
            if (contentView != IntPtr.Zero)
            {
                NsRect viewFrame = ObjectiveCInterop.NSViewGetFrame(contentView);
                winW = (int) Math.Round(viewFrame.width);
                winH = (int) Math.Round(viewFrame.height);
                double backingScale = ObjectiveCInterop.objc_msgSend_double(
                    window.Handle,
                    ObjectiveCInterop.Sel("backingScaleFactor"));
                if (backingScale <= 0.0)
                {
                    backingScale = 1.0;
                }

                fbW = Math.Max(1, (int) Math.Round(viewFrame.width * backingScale));
                fbH = Math.Max(1, (int) Math.Round(viewFrame.height * backingScale));
            }
            else
            {
                winW = (int) frame.width;
                winH = (int) frame.height;
                fbW = winW;
                fbH = winH;
            }
        }

        /// <summary>
        ///     Gets the mouse position relative to the content view.
        /// </summary>
        /// <param name="x">The mouse X position.</param>
        /// <param name="y">The mouse Y position.</param>
        [ExcludeFromCodeCoverage]
        public void GetMousePositionInView(out float x, out float y)
        {
            x = 0;
            y = 0;

            if (window == null || window.Handle == IntPtr.Zero)
            {
                return;
            }

            IntPtr nsWindow = window.Handle;

            IntPtr nsView = ObjectiveCInterop.objc_msgSend(
                nsWindow,
                ObjectiveCInterop.Sel("contentView"));

            if (nsView == IntPtr.Zero)
            {
                return;
            }

            NsPoint mouseScreen =
                ObjectiveCInterop.objc_msgSend_NSPoint(nsWindow, ObjectiveCInterop.selMouseLocationOutside);

            NsPoint local =
                ObjectiveCInterop.objc_msgSend_NSPoint_NSPoint_IntPtr(
                    nsView,
                    ObjectiveCInterop.selConvertPointFromView,
                    mouseScreen,
                    IntPtr.Zero);

            x = (float) local.X;
            y = (float) local.Y;
        }


        /// <summary>
        ///     Determines whether the specified console key is pressed
        /// </summary>
        /// <param name="consoleKey">The console key</param>
        /// <returns>The <see cref="bool"/></returns>
        public bool IsKeyDown(ConsoleKey consoleKey) => pressedKeys.Contains(consoleKey);

        /// <summary>
        ///     Gets the proc address using the specified proc name
        /// </summary>
        /// <param name="procName">The proc name</param>
        /// <returns></returns>
#pragma warning disable S2696
        [ExcludeFromCodeCoverage]
        public IntPtr GetProcAddress(string procName)
        {
            const string OpenGLPath = "/System/Library/Frameworks/OpenGL.framework/OpenGL";
            const int RtldDefault = 0;
            if (_openGlHandle == IntPtr.Zero)
            {
                _openGlHandle = ObjectiveCInterop.Dlopen(OpenGLPath, RtldDefault);
                if (_openGlHandle == IntPtr.Zero)
                {
                    Logger.Info("❌ Could not open the OpenGL library");
                    return IntPtr.Zero;
                }
            }

            return ObjectiveCInterop.Dlsym(_openGlHandle, procName);
        }
#pragma warning restore S2696


        /// <summary>
        ///     Creates the window and sets the icon from the specified BMP file path (Cocoa, using objc_msgSend)
        /// </summary>
        [ExcludeFromCodeCoverage]
        public bool Initialize(int width, int height, string title, string iconPath)
        {
            bool result = Initialize(width, height, title);
            if (!result)
            {
                return false;
            }

            try
            {
                IntPtr nsImageClass = ObjectiveCInterop.objc_getClass("NSImage");
                IntPtr allocSel = ObjectiveCInterop.sel_registerName("alloc");
                IntPtr initWithContentsSel = ObjectiveCInterop.sel_registerName("initWithContentsOfFile:");
                IntPtr nsAppClass = ObjectiveCInterop.objc_getClass("NSApplication");
                IntPtr sharedAppSel = ObjectiveCInterop.sel_registerName("sharedApplication");
                IntPtr setIconSel = ObjectiveCInterop.sel_registerName("setApplicationIconImage:");

                IntPtr nsImageAlloc = ObjectiveCInterop.objc_msgSend(nsImageClass, allocSel);
                IntPtr nsImage = ObjectiveCInterop.objc_msgSend(nsImageAlloc, initWithContentsSel, Marshal.StringToHGlobalAuto(iconPath));
                IntPtr nsApp = ObjectiveCInterop.objc_msgSend(nsAppClass, sharedAppSel);
                ObjectiveCInterop.objc_msgSend(nsApp, setIconSel, nsImage);
            }
            catch (Exception ex)
            {
                Logger.Error($"❌ Error to set window icon: {ex.Message}");
                return false;
            }

            return true;
        }

        /// <summary>
        ///     Sets the window icon from the specified BMP file path (Cocoa, safe NSString handling)
        /// </summary>
        [ExcludeFromCodeCoverage]
        public void SetWindowIcon(string iconPath)
        {
            try
            {
                IntPtr nsImageClass = ObjectiveCInterop.objc_getClass("NSImage");
                IntPtr allocSel = ObjectiveCInterop.sel_registerName("alloc");
                IntPtr initWithContentsSel = ObjectiveCInterop.sel_registerName("initWithContentsOfFile:");
                IntPtr nsAppClass = ObjectiveCInterop.objc_getClass("NSApplication");
                IntPtr sharedAppSel = ObjectiveCInterop.sel_registerName("sharedApplication");
                IntPtr setIconSel = ObjectiveCInterop.sel_registerName("setApplicationIconImage:");
                IntPtr nsStringClass = ObjectiveCInterop.objc_getClass("NSString");
                IntPtr stringWithUTF8Sel = ObjectiveCInterop.sel_registerName("stringWithUTF8String:");

                IntPtr iconPathUtf8 = Marshal.StringToHGlobalAnsi(iconPath);
                IntPtr nsString = ObjectiveCInterop.objc_msgSend(nsStringClass, stringWithUTF8Sel, iconPathUtf8);
                Marshal.FreeHGlobal(iconPathUtf8);
                if (nsString == IntPtr.Zero)
                {
                    return;
                }

                IntPtr nsImageAlloc = ObjectiveCInterop.objc_msgSend(nsImageClass, allocSel);
                IntPtr nsImage = ObjectiveCInterop.objc_msgSend(nsImageAlloc, initWithContentsSel, nsString);
                if (nsImage == IntPtr.Zero)
                {
                    return;
                }

                IntPtr nsApp = ObjectiveCInterop.objc_msgSend(nsAppClass, sharedAppSel);
                ObjectiveCInterop.objc_msgSend(nsApp, setIconSel, nsImage);
            }
            catch (Exception ex)
            {
                Logger.Error($"❌ Error to set window icon: {ex.Message}");
            }
        }
    }
}
#endif