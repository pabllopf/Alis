using System;
using System.Collections.Generic;
using System.Text;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Graphic.OpenGL;

namespace Alis.Core.Graphic.Platforms.Mobile
{
    /// <summary>Identifies one on-screen touch control drawn over mobile games.</summary>
    public enum MobileTouchButtonId
    {
        /// <summary>Virtual directional pad left.</summary>
        DpadLeft,
        /// <summary>Virtual directional pad right.</summary>
        DpadRight,
        /// <summary>Virtual directional pad up.</summary>
        DpadUp,
        /// <summary>Virtual directional pad down.</summary>
        DpadDown,
        /// <summary>Primary action button (jump/confirm/fire).</summary>
        Action,
        /// <summary>Secondary interact/use button.</summary>
        Interact,
        /// <summary>Pause/menu button.</summary>
        Pause
    }

    /// <summary>Describes an on-screen touch control in viewport pixels.</summary>
    public readonly struct MobileTouchButton
    {
        /// <summary>Initializes a touch control button.</summary>
        public MobileTouchButton(MobileTouchButtonId id, string label, float x, float y, float width, float height, bool active)
        {
            Id = id;
            Label = label;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Active = active;
        }

        /// <summary>Gets the stable button identifier.</summary>
        public MobileTouchButtonId Id { get; }
        /// <summary>Gets the visible button label.</summary>
        public string Label { get; }
        /// <summary>Gets the left coordinate in pixels.</summary>
        public float X { get; }
        /// <summary>Gets the top coordinate in pixels.</summary>
        public float Y { get; }
        /// <summary>Gets the width in pixels.</summary>
        public float Width { get; }
        /// <summary>Gets the height in pixels.</summary>
        public float Height { get; }
        /// <summary>Gets whether the button is currently pressed by a touch.</summary>
        public bool Active { get; }
        /// <summary>Gets whether the point is inside the button.</summary>
        public bool Contains(float x, float y) => x >= X && x <= X + Width && y >= Y && y <= Y + Height;
    }

    /// <summary>Optional contract implemented by touch-first native platforms.</summary>
    public interface ITouchControlsPlatform
    {
        /// <summary>Gets the current touch control layout and active states.</summary>
        IReadOnlyList<MobileTouchButton> GetTouchButtons();
    }

    /// <summary>Shared layout used by mobile platforms and the engine overlay renderer.</summary>
    public static class MobileTouchControls
    {
        /// <summary>Returns the controls for the given viewport size.</summary>
        public static MobileTouchButton[] CreateLayout(int width, int height, Func<MobileTouchButtonId, bool> isActive)
        {
            int w = Math.Max(1, width);
            int h = Math.Max(1, height);
            float unit = Math.Max(48f, Math.Min(w, h) * 0.105f);
            float pad = unit * 0.35f;
            float left = pad;
            float bottom = h - pad;
            float dpadY = bottom - unit * 2f;

            MobileTouchButton[] buttons = new MobileTouchButton[7];
            buttons[0] = new MobileTouchButton(MobileTouchButtonId.DpadLeft, "<", left, dpadY, unit, unit, isActive(MobileTouchButtonId.DpadLeft));
            buttons[1] = new MobileTouchButton(MobileTouchButtonId.DpadUp, "^", left + unit, dpadY - unit, unit, unit, isActive(MobileTouchButtonId.DpadUp));
            buttons[2] = new MobileTouchButton(MobileTouchButtonId.DpadDown, "v", left + unit, dpadY + unit, unit, unit, isActive(MobileTouchButtonId.DpadDown));
            buttons[3] = new MobileTouchButton(MobileTouchButtonId.DpadRight, ">", left + unit * 2f, dpadY, unit, unit, isActive(MobileTouchButtonId.DpadRight));

            float action = unit * 1.45f;
            buttons[4] = new MobileTouchButton(MobileTouchButtonId.Action, "A", w - pad - action, bottom - action, action, action, isActive(MobileTouchButtonId.Action));
            float use = unit * 1.05f;
            buttons[5] = new MobileTouchButton(MobileTouchButtonId.Interact, "E", w - pad - action - use - unit * 0.25f, bottom - use, use, use, isActive(MobileTouchButtonId.Interact));
            float pause = unit * 0.8f;
            buttons[6] = new MobileTouchButton(MobileTouchButtonId.Pause, "II", pad, pad, pause, pause, isActive(MobileTouchButtonId.Pause));
            return buttons;
        }

        /// <summary>Returns the keyboard keys emitted by a touch button.</summary>
        public static ConsoleKey[] KeysFor(MobileTouchButtonId id)
        {
            switch (id)
            {
                case MobileTouchButtonId.DpadLeft: return new[] { ConsoleKey.A, ConsoleKey.LeftArrow };
                case MobileTouchButtonId.DpadRight: return new[] { ConsoleKey.D, ConsoleKey.RightArrow };
                case MobileTouchButtonId.DpadUp: return new[] { ConsoleKey.W, ConsoleKey.UpArrow };
                case MobileTouchButtonId.DpadDown: return new[] { ConsoleKey.S, ConsoleKey.DownArrow };
                case MobileTouchButtonId.Action: return new[] { ConsoleKey.Spacebar, ConsoleKey.Enter };
                case MobileTouchButtonId.Interact: return new[] { ConsoleKey.E, ConsoleKey.F };
                case MobileTouchButtonId.Pause: return new[] { ConsoleKey.Escape };
                default: return Array.Empty<ConsoleKey>();
            }
        }
    }

    /// <summary>
    ///     Shared native platform behavior for Android and iOS: host-window bookkeeping,
    ///     event queues, keyboard state and touch-to-pointer/touch-controls translation.
    /// </summary>
    public abstract class MobileNativePlatformBase : INativePlatform, ISpanNativePlatform, IModifierKeySource,
        ICursorVisibilityPlatform, IWindowModePlatform, ISwapIntervalPlatform, IKeyTransitionSource,
        IMouseButtonTransitionSource, ITouchControlsPlatform
    {
        /// <summary>Maximum number of queued input transitions.</summary>
        private const int MaxPendingInputTransitions = 512;

        /// <summary>
        /// The gate
        /// </summary>
        private readonly object _gate = new object();
        /// <summary>
        /// The console key
        /// </summary>
        private readonly Dictionary<ConsoleKey, bool> _keyStates = new Dictionary<ConsoleKey, bool>();
        /// <summary>
        /// The console key
        /// </summary>
        private readonly Queue<ConsoleKey> _keyPressedQueue = new Queue<ConsoleKey>();
        /// <summary>
        /// The console key
        /// </summary>
        private readonly Queue<KeyValuePair<ConsoleKey, bool>> _keyTransitions = new Queue<KeyValuePair<ConsoleKey, bool>>();
        /// <summary>
        /// The key value pair
        /// </summary>
        private readonly Queue<KeyValuePair<int, bool>> _mouseButtonTransitions = new Queue<KeyValuePair<int, bool>>();
        /// <summary>
        /// The touch event
        /// </summary>
        private readonly Queue<TouchEvent> _touchEvents = new Queue<TouchEvent>();
        /// <summary>
        /// The touch assignment
        /// </summary>
        private readonly Dictionary<int, TouchAssignment> _touches = new Dictionary<int, TouchAssignment>();
        /// <summary>
        /// The mobile touch button id
        /// </summary>
        private readonly HashSet<MobileTouchButtonId> _activeButtons = new HashSet<MobileTouchButtonId>();
        /// <summary>
        /// The mouse buttons
        /// </summary>
        private readonly bool[] _mouseButtons = new bool[5];
        /// <summary>
        /// The string builder
        /// </summary>
        private readonly StringBuilder _inputCharacters = new StringBuilder();

        /// <summary>
        /// The width
        /// </summary>
        private int _width = 1280;
        /// <summary>
        /// The height
        /// </summary>
        private int _height = 720;
        /// <summary>
        /// The mouse
        /// </summary>
        private int _mouseX;
        /// <summary>
        /// The mouse
        /// </summary>
        private int _mouseY;
        /// <summary>
        /// The mouse wheel
        /// </summary>
        private float _mouseWheel;
        /// <summary>
        /// The polled mouse wheel
        /// </summary>
        private float _polledMouseWheel;
        /// <summary>
        /// The visible
        /// </summary>
        private bool _visible;
        /// <summary>
        /// The running
        /// </summary>
        private bool _running = true;
        /// <summary>
        /// The fullscreen
        /// </summary>
        private bool _fullscreen = true;
        /// <summary>
        /// The direct pointer id
        /// </summary>
        private int _directPointerId = -1;

        /// <summary>
        /// The touch event
        /// </summary>
        private struct TouchEvent
        {
            /// <summary>
            /// The id
            /// </summary>
            public int Id;
            /// <summary>
            /// The action
            /// </summary>
            public int Action;
            /// <summary>
            /// The 
            /// </summary>
            public float X;
            /// <summary>
            /// The 
            /// </summary>
            public float Y;
        }

        /// <summary>
        /// The touch assignment
        /// </summary>
        private struct TouchAssignment
        {
            /// <summary>
            /// The is pointer
            /// </summary>
            public bool IsPointer;
            /// <summary>
            /// The button
            /// </summary>
            public MobileTouchButtonId Button;
        }

        /// <summary>Initializes default key state entries.</summary>
        protected MobileNativePlatformBase()
        {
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

        /// <summary>Updates the current drawable size. Called by the native host.</summary>
        public void UpdateSize(int width, int height)
        {
            lock (_gate)
            {
                _width = Math.Max(1, width);
                _height = Math.Max(1, height);
            }
        }

        /// <summary>Queues a native touch event. Action: 0 down, 1 move, 2 up, 3 cancel.</summary>
        public void HandleTouch(int id, int action, float x, float y)
        {
            lock (_gate)
            {
                _touchEvents.Enqueue(new TouchEvent { Id = id, Action = action, X = x, Y = y });
            }
        }

        /// <summary>Queues a hardware key down event.</summary>
        public void HandleKeyDown(ConsoleKey key)
        {
            lock (_gate)
            {
                SetKeyStateLocked(key, true, true);
            }
        }

        /// <summary>Queues a hardware key up event.</summary>
        public void HandleKeyUp(ConsoleKey key)
        {
            lock (_gate)
            {
                SetKeyStateLocked(key, false, true);
            }
        }

        /// <summary>Requests the native host to close the game.</summary>
        public void RequestClose()
        {
            lock (_gate)
            {
                _running = false;
            }
        }

        /// <summary>Marks the platform initialized and sets the initial viewport size.</summary>
        public virtual bool Initialize(int width, int height, string title)
        {
            InitializeSize(width, height);
            _visible = true;
            Gl.WebGLMode = true;
            return true;
        }

        /// <summary>Initializes the platform with an icon path (ignored on mobile).</summary>
        public bool Initialize(int width, int height, string title, string iconPath) => Initialize(width, height, title);

        /// <summary>Gets the initial size from the native host (overridable).</summary>
        public virtual void InitializeSize(int width, int height)
        {
            if (width > 0 && height > 0)
            {
                UpdateSize(width, height);
            }
        }

        /// <summary>Shows the game surface.</summary>
        public void ShowWindow() => _visible = true;
        /// <summary>Hides the game surface.</summary>
        public void HideWindow() => _visible = false;
        /// <summary>Title updates are ignored on mobile.</summary>
        public void SetTitle(string title) { }
        /// <summary>Updates logical size.</summary>
        public void SetSize(int width, int height) => UpdateSize(width, height);
        /// <summary>Makes the host-created GL context current.</summary>
        public virtual void MakeContextCurrent() { }
        /// <summary>Presents the current frame (the native view presents after draw).</summary>
        public virtual void SwapBuffers() { }
        /// <summary>Returns whether the surface is visible.</summary>
        public bool IsWindowVisible() => _visible;

        /// <summary>Processes queued touch events and returns false when the app should close.</summary>
        public virtual bool PollEvents()
        {
            lock (_gate)
            {
                while (_touchEvents.Count > 0)
                {
                    ProcessTouchEventLocked(_touchEvents.Dequeue());
                }

                _polledMouseWheel = _mouseWheel;
                _mouseWheel = 0f;
                return _running;
            }
        }

        /// <summary>Cleans up platform state.</summary>
        public virtual void Cleanup()
        {
            _visible = false;
            lock (_gate)
            {
                _keyStates.Clear();
                _keyPressedQueue.Clear();
                _keyTransitions.Clear();
                _mouseButtonTransitions.Clear();
                _touchEvents.Clear();
                _touches.Clear();
                _activeButtons.Clear();
                _inputCharacters.Clear();
            }

            Gl.WebGLMode = false;
        }

        /// <summary>Gets the current width.</summary>
        public int GetWindowWidth() => _width;
        /// <summary>Gets the current height.</summary>
        public int GetWindowHeight() => _height;

        /// <summary>Resolves a GL function through the platform implementation.</summary>
        public abstract IntPtr GetProcAddress(string procName);

        /// <summary>Dequeues the last pressed key.</summary>
        public bool TryGetLastKeyPressed(out ConsoleKey key)
        {
            lock (_gate)
            {
                if (_keyPressedQueue.Count > 0)
                {
                    key = _keyPressedQueue.Dequeue();
                    return true;
                }
            }

            key = ConsoleKey.NoName;
            return false;
        }

        /// <summary>Returns whether a key is currently down.</summary>
        public bool IsKeyDown(ConsoleKey consoleKey)
        {
            lock (_gate)
            {
                return _keyStates.TryGetValue(consoleKey, out bool down) && down;
            }
        }

        /// <summary>Window icon changes are ignored on mobile.</summary>
        public void SetWindowIcon(string iconPath) { }

        /// <summary>Gets the current pointer state.</summary>
        public void GetMouseState(out int x, out int y, out bool[] buttons)
        {
            buttons = new bool[_mouseButtons.Length];
            GetMouseState(out x, out y, buttons.AsSpan());
        }

        /// <summary>Gets the current pointer state into a span.</summary>
        public void GetMouseState(out int x, out int y, Span<bool> buttons)
        {
            lock (_gate)
            {
                x = _mouseX;
                y = _mouseY;
                int copy = Math.Min(buttons.Length, _mouseButtons.Length);
                for (int i = 0; i < copy; i++)
                {
                    buttons[i] = _mouseButtons[i];
                }
            }
        }

        /// <summary>Gets the vertical wheel delta.</summary>
        public float GetMouseWheel() => _polledMouseWheel != 0f ? _polledMouseWheel : _mouseWheel;

        /// <summary>Gets pending text input characters.</summary>
        public bool TryGetLastInputCharacters(out string chars)
        {
            lock (_gate)
            {
                if (_inputCharacters.Length > 0)
                {
                    chars = _inputCharacters.ToString();
                    _inputCharacters.Clear();
                    return true;
                }
            }

            chars = string.Empty;
            return false;
        }

        /// <summary>Window position is always (0,0) on mobile.</summary>
        public int GetWindowPositionX() => 0;
        /// <summary>Window position is always (0,0) on mobile.</summary>
        public int GetWindowPositionY() => 0;

        /// <summary>Gets window and framebuffer metrics.</summary>
        public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
        {
            lock (_gate)
            {
                winX = 0;
                winY = 0;
                winW = _width;
                winH = _height;
                fbW = _width;
                fbH = _height;
            }
        }

        /// <summary>Gets the normalized pointer coordinates.</summary>
        public void GetMousePositionInView(out float x, out float y)
        {
            lock (_gate)
            {
                x = _width > 0 ? (float) _mouseX / _width : 0f;
                y = _height > 0 ? (float) _mouseY / _height : 0f;
            }
        }

        /// <summary>Gets the active modifier keys (none on touch).</summary>
        public KeyModifiers GetModifiers() => KeyModifiers.None;

        /// <summary>Cursor visibility is controlled by the OS on mobile.</summary>
        public void SetCursorVisible(bool visible) { }

        /// <summary>Gets whether the app is fullscreen.</summary>
        public bool IsFullscreen => _fullscreen;

        /// <summary>Requests fullscreen/windowed state; mobile apps remain fullscreen.</summary>
        public void SetFullscreen(bool fullscreen) => _fullscreen = fullscreen;

        /// <summary>VSync interval is controlled by the native view.</summary>
        public void SetSwapInterval(int interval) { }

        /// <summary>Dequeues a key transition.</summary>
        public bool TryDequeueKeyTransition(out ConsoleKey key, out bool down)
        {
            lock (_gate)
            {
                if (_keyTransitions.Count > 0)
                {
                    KeyValuePair<ConsoleKey, bool> transition = _keyTransitions.Dequeue();
                    key = transition.Key;
                    down = transition.Value;
                    return true;
                }
            }

            key = default;
            down = false;
            return false;
        }

        /// <summary>Dequeues a mouse button transition.</summary>
        public bool TryDequeueMouseButtonTransition(out int button, out bool down)
        {
            lock (_gate)
            {
                if (_mouseButtonTransitions.Count > 0)
                {
                    KeyValuePair<int, bool> transition = _mouseButtonTransitions.Dequeue();
                    button = transition.Key;
                    down = transition.Value;
                    return true;
                }
            }

            button = -1;
            down = false;
            return false;
        }

        /// <summary>Gets the on-screen control layout with active states.</summary>
        public IReadOnlyList<MobileTouchButton> GetTouchButtons()
        {
            lock (_gate)
            {
                return MobileTouchControls.CreateLayout(_width, _height, id => _activeButtons.Contains(id));
            }
        }

        /// <summary>
        /// Processes the touch event locked using the specified touch
        /// </summary>
        /// <param name="touch">The touch</param>
        private void ProcessTouchEventLocked(TouchEvent touch)
        {
            if (touch.Action == 0)
            {
                ProcessTouchDownLocked(touch);
                return;
            }

            if (!_touches.TryGetValue(touch.Id, out TouchAssignment assignment))
            {
                return;
            }

            if (touch.Action == 1)
            {
                UpdatePointerPositionLocked(touch, assignment);
                return;
            }

            ProcessTouchReleaseLocked(touch, assignment);
        }

        /// <summary>Processes a touch-down event against virtual buttons or the pointer.</summary>
        private void ProcessTouchDownLocked(TouchEvent touch)
        {
            MobileTouchButtonId? hit = HitTestButtonLocked(touch.X, touch.Y);
            if (hit.HasValue)
            {
                _touches[touch.Id] = new TouchAssignment { IsPointer = false, Button = hit.Value };
                _activeButtons.Add(hit.Value);
                RefreshTouchKeysLocked();
                return;
            }

            if (_directPointerId >= 0)
            {
                return;
            }

            _directPointerId = touch.Id;
            _touches[touch.Id] = new TouchAssignment { IsPointer = true };
            _mouseX = (int) touch.X;
            _mouseY = (int) touch.Y;
            if (!_mouseButtons[0])
            {
                _mouseButtons[0] = true;
                EnqueueMouseButtonTransitionLocked(0, true);
            }
        }

        /// <summary>Updates the virtual pointer position for a move event.</summary>
        private void UpdatePointerPositionLocked(TouchEvent touch, TouchAssignment assignment)
        {
            if (!assignment.IsPointer)
            {
                return;
            }

            _mouseX = (int) touch.X;
            _mouseY = (int) touch.Y;
        }

        /// <summary>Releases a virtual button or pointer assignment on touch up or cancel.</summary>
        private void ProcessTouchReleaseLocked(TouchEvent touch, TouchAssignment assignment)
        {
            _touches.Remove(touch.Id);
            if (!assignment.IsPointer)
            {
                _activeButtons.Remove(assignment.Button);
                RefreshTouchKeysLocked();
                return;
            }

            if (_directPointerId == touch.Id)
            {
                _directPointerId = -1;
            }

            if (_mouseButtons[0] && _directPointerId < 0)
            {
                _mouseButtons[0] = false;
                EnqueueMouseButtonTransitionLocked(0, false);
            }
        }

        /// <summary>
        /// Hits the test button locked using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The mobile touch button id</returns>
        private MobileTouchButtonId? HitTestButtonLocked(float x, float y)
        {
            MobileTouchButton[] buttons = MobileTouchControls.CreateLayout(_width, _height, id => _activeButtons.Contains(id));
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].Contains(x, y))
                {
                    return buttons[i].Id;
                }
            }

            return null;
        }

        /// <summary>
        /// Refreshes the touch keys locked
        /// </summary>
        private void RefreshTouchKeysLocked()
        {
            HashSet<ConsoleKey> desired = new HashSet<ConsoleKey>();
            foreach (TouchAssignment assignment in _touches.Values)
            {
                if (assignment.IsPointer)
                {
                    continue;
                }

                ConsoleKey[] keys = MobileTouchControls.KeysFor(assignment.Button);
                for (int i = 0; i < keys.Length; i++)
                {
                    desired.Add(keys[i]);
                }
            }

            // Recompute states for all virtual keys. Hardware keys keep their own state.
            ConsoleKey[] allVirtual =
            {
                ConsoleKey.A, ConsoleKey.D, ConsoleKey.W, ConsoleKey.S,
                ConsoleKey.LeftArrow, ConsoleKey.RightArrow, ConsoleKey.UpArrow, ConsoleKey.DownArrow,
                ConsoleKey.Spacebar, ConsoleKey.Enter, ConsoleKey.E, ConsoleKey.F, ConsoleKey.Escape
            };
            for (int i = 0; i < allVirtual.Length; i++)
            {
                ConsoleKey key = allVirtual[i];
                bool down = desired.Contains(key);
                SetKeyStateLocked(key, down, true);
            }
        }

        /// <summary>
        /// Sets the key state locked using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="down">The down</param>
        /// <param name="recordTransition">The record transition</param>
        private void SetKeyStateLocked(ConsoleKey key, bool down, bool recordTransition)
        {
            _keyStates.TryGetValue(key, out bool wasDown);
            if (wasDown == down)
            {
                return;
            }

            _keyStates[key] = down;
            if (down)
            {
                _keyPressedQueue.Enqueue(key);
            }

            if (recordTransition)
            {
                if (_keyTransitions.Count >= MaxPendingInputTransitions)
                {
                    _keyTransitions.Dequeue();
                }

                _keyTransitions.Enqueue(new KeyValuePair<ConsoleKey, bool>(key, down));
            }
        }

        /// <summary>
        /// Enqueues the mouse button transition locked using the specified button
        /// </summary>
        /// <param name="button">The button</param>
        /// <param name="down">The down</param>
        private void EnqueueMouseButtonTransitionLocked(int button, bool down)
        {
            if (_mouseButtonTransitions.Count >= MaxPendingInputTransitions)
            {
                _mouseButtonTransitions.Dequeue();
            }

            _mouseButtonTransitions.Enqueue(new KeyValuePair<int, bool>(button, down));
        }
    }
}
