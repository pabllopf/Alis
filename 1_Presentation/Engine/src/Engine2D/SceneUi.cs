using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Layout strategy applied to a UI container node.</summary>
    public enum SceneUiLayoutMode
    {
        /// <summary>
        /// The none scene ui layout mode
        /// </summary>
        None,
        /// <summary>
        /// The horizontal scene ui layout mode
        /// </summary>
        Horizontal,
        /// <summary>
        /// The vertical scene ui layout mode
        /// </summary>
        Vertical,
        /// <summary>
        /// The grid scene ui layout mode
        /// </summary>
        Grid
    }

    /// <summary>Main-axis alignment for container layout.</summary>
    public enum SceneUiAlign
    {
        /// <summary>
        /// The start scene ui align
        /// </summary>
        Start,
        /// <summary>
        /// The center scene ui align
        /// </summary>
        Center,
        /// <summary>
        /// The end scene ui align
        /// </summary>
        End
    }

    /// <summary>Logical focus navigation direction.</summary>
    public enum SceneUiFocusDirection
    {
        /// <summary>
        /// The next scene ui focus direction
        /// </summary>
        Next,
        /// <summary>
        /// The previous scene ui focus direction
        /// </summary>
        Previous,
        /// <summary>
        /// The up scene ui focus direction
        /// </summary>
        Up,
        /// <summary>
        /// The down scene ui focus direction
        /// </summary>
        Down,
        /// <summary>
        /// The left scene ui focus direction
        /// </summary>
        Left,
        /// <summary>
        /// The right scene ui focus direction
        /// </summary>
        Right
    }

    /// <summary>Pointer event passed to UI handlers and dispatchers.</summary>
    public sealed class SceneUiPointerEvent
    {
        /// <summary>Gets or initializes the pointer position in logical canvas coordinates.</summary>
        public Vector2F Position { get; set; }

        /// <summary>Gets or initializes the pointer button index.</summary>
        public int Button { get; set; }

        /// <summary>Gets or sets whether the event was consumed.</summary>
        public bool Handled { get; set; }
    }

    /// <summary>Theme/palette shared by UI nodes with local override support.</summary>
    public sealed class SceneUiTheme
    {
        /// <summary>Gets or sets the default panel background.</summary>
        public Vector4F Background { get; set; } = new Vector4F(0.12f, 0.14f, 0.18f, 0.95f);

        /// <summary>Gets or sets the button/control background.</summary>
        public Vector4F Control { get; set; } = new Vector4F(0.22f, 0.26f, 0.34f, 1f);

        /// <summary>Gets or sets the accent/hover color.</summary>
        public Vector4F Accent { get; set; } = new Vector4F(0.25f, 0.65f, 0.95f, 1f);

        /// <summary>Gets or sets the text color.</summary>
        public Vector4F Text { get; set; } = new Vector4F(0.95f, 0.96f, 0.98f, 1f);

        /// <summary>Gets or sets the border color.</summary>
        public Vector4F Border { get; set; } = new Vector4F(0.32f, 0.36f, 0.44f, 1f);

        /// <summary>Gets or sets the default corner radius.</summary>
        public float CornerRadius { get; set; } = 6f;

        /// <summary>Gets or sets the default font size.</summary>
        public float FontSize { get; set; } = 16f;
    }

    /// <summary>Optional per-node style override that survives theme changes.</summary>
    public sealed class SceneUiStyleOverride
    {
        /// <summary>Gets or sets the background override.</summary>
        public Vector4F? Background { get; set; }

        /// <summary>Gets or sets the text color override.</summary>
        public Vector4F? TextColor { get; set; }

        /// <summary>Gets or sets the corner radius override.</summary>
        public float? CornerRadius { get; set; }

        /// <summary>Gets or sets the font size override.</summary>
        public float? FontSize { get; set; }
    }

    /// <summary>A UI tree node with anchored rect layout, styling, focus and pointer callbacks.</summary>
    public sealed class SceneUiNode
    {
        /// <summary>
        /// The scene ui node
        /// </summary>
        private readonly List<SceneUiNode> _children = new List<SceneUiNode>();
        /// <summary>
        /// The disposable
        /// </summary>
        private readonly List<IDisposable> _bindings = new List<IDisposable>();
        /// <summary>
        /// The scene ui focus direction
        /// </summary>
        private readonly Dictionary<SceneUiFocusDirection, int> _explicitFocus = new Dictionary<SceneUiFocusDirection, int>();

        /// <summary>Initializes a node.</summary>
        public SceneUiNode(int id, string name = "Node")
        {
            Id = id;
            Name = name ?? string.Empty;
        }

        /// <summary>Gets the stable node identifier.</summary>
        public int Id { get; }

        /// <summary>Gets or sets the display/debug name.</summary>
        public string Name { get; set; }

        /// <summary>Gets or sets the parent node.</summary>
        public SceneUiNode Parent { get; internal set; }

        /// <summary>Gets the ordered children (later children draw on top).</summary>
        public IReadOnlyList<SceneUiNode> Children => _children;

        /// <summary>Backing field for <see cref="Visible" />.</summary>
        private bool _visible = true;
        /// <summary>Backing field for <see cref="ClipChildren" />.</summary>
        private bool _clipChildren;
        /// <summary>Backing field for <see cref="AnchorMin" />.</summary>
        private Vector2F _anchorMin;
        /// <summary>Backing field for <see cref="AnchorMax" />.</summary>
        private Vector2F _anchorMax;
        /// <summary>Backing field for <see cref="Pivot" />.</summary>
        private Vector2F _pivot = new Vector2F(0.5f, 0.5f);
        /// <summary>Backing field for <see cref="AnchoredPosition" />.</summary>
        private Vector2F _anchoredPosition;
        /// <summary>Backing field for <see cref="SizeDelta" />.</summary>
        private Vector2F _sizeDelta = new Vector2F(100f, 30f);
        /// <summary>Backing field for <see cref="MinSize" />.</summary>
        private Vector2F _minSize;
        /// <summary>Backing field for <see cref="MaxSize" />.</summary>
        private Vector2F _maxSize = new Vector2F(float.MaxValue, float.MaxValue);
        /// <summary>Backing field for <see cref="LayoutMode" />.</summary>
        private SceneUiLayoutMode _layoutMode = SceneUiLayoutMode.None;
        /// <summary>Backing field for <see cref="Padding" />.</summary>
        private float _padding;
        /// <summary>Backing field for <see cref="Spacing" />.</summary>
        private float _spacing;
        /// <summary>Backing field for <see cref="GridColumns" />.</summary>
        private int _gridColumns = 2;
        /// <summary>Backing field for <see cref="MainAlignment" />.</summary>
        private SceneUiAlign _mainAlignment = SceneUiAlign.Start;
        /// <summary>Backing field for <see cref="RightToLeft" />.</summary>
        private bool _rightToLeft;
        /// <summary>Backing field for <see cref="ScrollOffset" />.</summary>
        private float _scrollOffset;

        /// <summary>Gets or sets whether the node is visible.</summary>
        public bool Visible
        {
            get => _visible;
            set => SetLayoutValue(ref _visible, value);
        }

        /// <summary>Gets or sets whether the node accepts pointer input.</summary>
        public bool Interactable { get; set; } = true;

        /// <summary>Gets or sets whether the node can receive keyboard/controller focus.</summary>
        public bool Focusable { get; set; }

        /// <summary>Gets or sets whether child content is clipped to this node's rect.</summary>
        public bool ClipChildren
        {
            get => _clipChildren;
            set => SetLayoutValue(ref _clipChildren, value);
        }

        /// <summary>Gets or sets the anchor minimum in normalized parent coordinates.</summary>
        public Vector2F AnchorMin
        {
            get => _anchorMin;
            set => SetLayoutValue(ref _anchorMin, value);
        }

        /// <summary>Gets or sets the anchor maximum in normalized parent coordinates.</summary>
        public Vector2F AnchorMax
        {
            get => _anchorMax;
            set => SetLayoutValue(ref _anchorMax, value);
        }

        /// <summary>Gets or sets the pivot for non-stretched axes.</summary>
        public Vector2F Pivot
        {
            get => _pivot;
            set => SetLayoutValue(ref _pivot, value);
        }

        /// <summary>Gets or sets the anchored position offset.</summary>
        public Vector2F AnchoredPosition
        {
            get => _anchoredPosition;
            set => SetLayoutValue(ref _anchoredPosition, value);
        }

        /// <summary>Gets or sets the size when anchors are not stretched (or the size delta when stretched).</summary>
        public Vector2F SizeDelta
        {
            get => _sizeDelta;
            set => SetLayoutValue(ref _sizeDelta, value);
        }

        /// <summary>Gets or sets minimum allowed size.</summary>
        public Vector2F MinSize
        {
            get => _minSize;
            set => SetLayoutValue(ref _minSize, value);
        }

        /// <summary>Gets or sets maximum allowed size.</summary>
        public Vector2F MaxSize
        {
            get => _maxSize;
            set => SetLayoutValue(ref _maxSize, value);
        }

        /// <summary>Gets or sets the child layout mode.</summary>
        public SceneUiLayoutMode LayoutMode
        {
            get => _layoutMode;
            set => SetLayoutValue(ref _layoutMode, value);
        }

        /// <summary>Gets or sets inner padding for child layout.</summary>
        public float Padding
        {
            get => _padding;
            set => SetLayoutValue(ref _padding, value);
        }

        /// <summary>Gets or sets spacing between arranged children.</summary>
        public float Spacing
        {
            get => _spacing;
            set => SetLayoutValue(ref _spacing, value);
        }

        /// <summary>Gets or sets column count for grid layout.</summary>
        public int GridColumns
        {
            get => _gridColumns;
            set => SetLayoutValue(ref _gridColumns, value);
        }

        /// <summary>Gets or sets main-axis alignment for horizontal/vertical layout.</summary>
        public SceneUiAlign MainAlignment
        {
            get => _mainAlignment;
            set => SetLayoutValue(ref _mainAlignment, value);
        }

        /// <summary>Gets or sets label/button text.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets optional style override.</summary>
        public SceneUiStyleOverride Style { get; set; }

        /// <summary>Gets the computed logical rect.</summary>
        public Bounds2D Bounds { get; internal set; }

        /// <summary>Gets the effective clip rect, or null when unclipped.</summary>
        public Bounds2D? ClipRect { get; internal set; }

        /// <summary>Gets or sets an optional click callback.</summary>
        public Action<SceneUiNode, SceneUiPointerEvent> Clicked { get; set; }

        /// <summary>Gets or sets a callback invoked when this node is the layout root and invalidated.</summary>
        public Action LayoutInvalidated { get; set; }

        /// <summary>Gets or sets the optional built-in widget kind rendered/behaved by this node.</summary>
        public SceneUiWidgetKind Widget { get; set; } = SceneUiWidgetKind.None;

        /// <summary>Gets or sets whether this container lays out horizontal children right-to-left.</summary>
        public bool RightToLeft
        {
            get => _rightToLeft;
            set => SetLayoutValue(ref _rightToLeft, value);
        }

        /// <summary>Gets or sets the checked state of toggle widgets.</summary>
        public bool IsChecked { get; set; }

        /// <summary>Gets or sets the current value of slider/progress widgets.</summary>
        public float Value { get; set; }

        /// <summary>Gets or sets the minimum value of slider/progress widgets.</summary>
        public float MinValue { get; set; }

        /// <summary>Gets or sets the maximum value of slider/progress widgets.</summary>
        public float MaxValue { get; set; } = 1f;

        /// <summary>Gets or sets the optional quantization step for slider values (zero disables snapping).</summary>
        public float Step { get; set; }

        /// <summary>Gets or sets the maximum length accepted by text input widgets.</summary>
        public int MaxTextLength { get; set; } = 64;

        /// <summary>Gets the option labels for dropdown widgets.</summary>
        public List<string> Options { get; } = new List<string>();

        /// <summary>Gets or sets the selected option index for dropdown widgets.</summary>
        public int SelectedIndex { get; set; }

        /// <summary>Gets or sets the vertical scroll offset for scroll-view widgets.</summary>
        public float ScrollOffset
        {
            get => _scrollOffset;
            set => SetLayoutValue(ref _scrollOffset, value);
        }

        /// <summary>Gets or sets the wheel/step scroll amount in logical pixels.</summary>
        public float ScrollStep { get; set; } = 32f;

        /// <summary>Gets the maximum vertical scroll offset computed by the last layout pass.</summary>
        public float ScrollMax { get; internal set; }

        /// <summary>Gets or sets a callback invoked when a toggle value changes.</summary>
        public Action<SceneUiNode, bool> Toggled { get; set; }

        /// <summary>Gets or sets a callback invoked when a slider value changes.</summary>
        public Action<SceneUiNode, float> ValueChanged { get; set; }

        /// <summary>Gets or sets a callback invoked when a dropdown selection changes.</summary>
        public Action<SceneUiNode, int> SelectionChanged { get; set; }

        /// <summary>Gets or sets a callback invoked when text input content changes.</summary>
        public Action<SceneUiNode, string> TextChanged { get; set; }

        /// <summary>Gets or sets a callback invoked when a scroll view scrolls.</summary>
        public Action<SceneUiNode, float> Scrolled { get; set; }

        /// <summary>Gets the normalized value in [0, 1] for slider/progress widgets.</summary>
        public float NormalizedValue => MaxValue > MinValue
            ? EngineMath.Clamp((Value - MinValue) / (MaxValue - MinValue), 0f, 1f)
            : 0f;

        /// <summary>Sets a clamped and optionally quantized value and raises <see cref="ValueChanged" />.</summary>
        public void SetValue(float value, bool notify = true)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return;
            }

            float max = MaxValue > MinValue ? MaxValue : MinValue;
            if (Step > 0f)
            {
                value = MinValue + EngineMathF.Round((value - MinValue) / Step) * Step;
            }

            float clamped = EngineMath.Clamp(value, MinValue, max);
            if (EngineMathF.Abs(Value - clamped) < 0.00001f)
            {
                return;
            }

            Value = clamped;
            if (notify)
            {
                ValueChanged?.Invoke(this, Value);
            }
        }

        /// <summary>Sets the selected dropdown index clamped to the available options.</summary>
        public void SetSelectedIndex(int index, bool notify = true)
        {
            if (Options.Count == 0)
            {
                return;
            }

            int clamped = EngineMath.Clamp(index, 0, Options.Count - 1);
            if (SelectedIndex == clamped)
            {
                return;
            }

            SelectedIndex = clamped;
            Text = Options[clamped];
            if (notify)
            {
                SelectionChanged?.Invoke(this, SelectedIndex);
            }
        }

        /// <summary>Gets whether the pointer is currently hovering this node.</summary>
        public bool IsHovered { get; internal set; }

        /// <summary>Gets whether the node has keyboard focus.</summary>
        public bool IsFocused { get; internal set; }

        /// <summary>Updates a layout-affecting field and invalidates the canvas layout when it changes.</summary>
        private void SetLayoutValue<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return;
            }

            field = value;
            InvalidateLayout();
        }

        /// <summary>Adds a child node and invalidates ancestors.</summary>
        public SceneUiNode Add(SceneUiNode child)
        {
            if (child == null)
            {
                throw new ArgumentNullException(nameof(child));
            }

            for (SceneUiNode ancestor = this; ancestor != null; ancestor = ancestor.Parent)
            {
                if (ReferenceEquals(ancestor, child))
                {
                    throw new InvalidOperationException("Adding this node would create a UI hierarchy cycle.");
                }
            }

            if (child.Parent != null)
            {
                child.Parent.Remove(child);
            }

            child.Parent = this;
            _children.Add(child);
            InvalidateLayout();
            return child;
        }

        /// <summary>Removes a child node and disposes its bindings.</summary>
        public bool Remove(SceneUiNode child)
        {
            if (child == null)
            {
                return false;
            }

            if (_children.Remove(child))
            {
                child.Parent = null;
                child.Dispose();
                InvalidateLayout();
                return true;
            }

            return false;
        }

        /// <summary>Finds a descendant by identifier (or this node).</summary>
        public SceneUiNode FindById(int id)
        {
            if (Id == id)
            {
                return this;
            }

            for (int i = 0; i < _children.Count; i++)
            {
                SceneUiNode found = _children[i].FindById(id);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        /// <summary>Binds a text control to an observable string; registers disposal with this node.</summary>
        public SceneUiTextBinding BindText(SceneUiObservable<string> source, bool twoWay = false)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            SceneUiTextBinding binding = new SceneUiTextBinding(this, source, twoWay);
            _bindings.Add(binding);
            return binding;
        }

        /// <summary>Registers an arbitrary disposable resource with the node lifetime.</summary>
        public void AddDisposable(IDisposable disposable)
        {
            if (disposable != null)
            {
                _bindings.Add(disposable);
            }
        }

        /// <summary>Disposes all bindings associated with this node subtree.</summary>
        public void Dispose()
        {
            for (int i = 0; i < _children.Count; i++)
            {
                _children[i].Dispose();
            }

            for (int i = 0; i < _bindings.Count; i++)
            {
                _bindings[i]?.Dispose();
            }

            _bindings.Clear();
        }

        /// <summary>Gets the explicit directional focus neighbor if configured.</summary>
        public bool TryGetExplicitFocus(SceneUiFocusDirection direction, out int targetId) =>
            _explicitFocus.TryGetValue(direction, out targetId);

        /// <summary>Sets an explicit directional focus target.</summary>
        public void SetExplicitFocus(SceneUiFocusDirection direction, int targetId) =>
            _explicitFocus[direction] = targetId;

        /// <summary>Invalidates layout up to the root.</summary>
        public void InvalidateLayout()
        {
            if (Parent != null)
            {
                Parent.InvalidateLayout();
            }
            else
            {
                LayoutInvalidated?.Invoke();
            }
        }

        /// <summary>Resolves the effective background color from theme plus local override.</summary>
        public Vector4F ResolveBackground(SceneUiTheme theme)
        {
            return Style?.Background ?? theme.Background;
        }

        /// <summary>Resolves the effective text color from theme plus local override.</summary>
        public Vector4F ResolveTextColor(SceneUiTheme theme)
        {
            return Style?.TextColor ?? theme.Text;
        }

        /// <summary>Resolves the effective corner radius from theme plus local override.</summary>
        public float ResolveCornerRadius(SceneUiTheme theme) => Style?.CornerRadius ?? theme.CornerRadius;

        /// <summary>Resolves the effective font size from theme plus local override.</summary>
        public float ResolveFontSize(SceneUiTheme theme) => Style?.FontSize ?? theme.FontSize;
    }

    /// <summary>Observable value used by typed UI bindings; ValueChanged fires only when the value changes.</summary>
    public sealed class SceneUiObservable<T>
    {
        /// <summary>
        /// The value
        /// </summary>
        private T _value;

        /// <summary>Initializes the observable with an initial value.</summary>
        public SceneUiObservable(T initialValue = default)
        {
            _value = initialValue;
        }

        /// <summary>Raised when the value changes.</summary>
        public event Action<T> ValueChanged;

        /// <summary>Gets the active subscriber count (diagnostics/lifetime tests).</summary>
        public int SubscriberCount { get; private set; }

        /// <summary>Gets or sets the current value.</summary>
        public T Value
        {
            get => _value;
            set
            {
                if (EqualityComparer<T>.Default.Equals(_value, value))
                {
                    return;
                }

                _value = value;
                ValueChanged?.Invoke(value);
            }
        }

        /// <summary>
        /// Registers the subscriber
        /// </summary>
        internal void RegisterSubscriber() => SubscriberCount++;

        /// <summary>
        /// Unregisters the subscriber
        /// </summary>
        internal void UnregisterSubscriber() => SubscriberCount = EngineMath.Max(0, SubscriberCount - 1);
    }

    /// <summary>Lifetime-managed text binding between a node and an observable string.</summary>
    public sealed class SceneUiTextBinding : IDisposable
    {
        /// <summary>
        /// The node
        /// </summary>
        private readonly SceneUiNode _node;
        /// <summary>
        /// The source
        /// </summary>
        private readonly SceneUiObservable<string> _source;
        /// <summary>
        /// The two way
        /// </summary>
        private readonly bool _twoWay;
        /// <summary>
        /// The handler
        /// </summary>
        private readonly Action<string> _handler;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="SceneUiTextBinding"/> class
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="source">The source</param>
        /// <param name="twoWay">The two way</param>
        internal SceneUiTextBinding(SceneUiNode node, SceneUiObservable<string> source, bool twoWay)
        {
            _node = node;
            _source = source;
            _twoWay = twoWay;
            _handler = value => _node.Text = value ?? string.Empty;
            source.ValueChanged += _handler;
            source.RegisterSubscriber();
            _node.Text = source.Value ?? string.Empty;
        }

        /// <summary>Gets whether the binding has been disposed.</summary>
        public bool IsDisposed => _disposed;

        /// <summary>Applies text typed by the user control; writes back when two-way.</summary>
        public void SetFromControl(string text)
        {
            if (_disposed)
            {
                return;
            }

            _node.Text = text ?? string.Empty;
            if (_twoWay)
            {
                _source.Value = _node.Text;
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _source.ValueChanged -= _handler;
            _source.UnregisterSubscriber();
        }
    }

    /// <summary>Result of dispatching one pointer/input event through the UI tree.</summary>
    public sealed class SceneUiDispatchResult
    {
        /// <summary>Gets or sets whether the UI consumed the event (game should not receive it).</summary>
        public bool Handled { get; set; }

        /// <summary>Gets or sets the target node identifier, or zero.</summary>
        public int TargetId { get; set; }

        /// <summary>Gets or sets whether an active modal blocked the event.</summary>
        public bool BlockedByModal { get; set; }

        /// <summary>Gets or sets the event/action name (Click, Focus, Submit, Cancel).</summary>
        public string EventName { get; set; } = string.Empty;
    }

    /// <summary>Canvas root with layout pass, hit testing, modal routing, focus navigation, bindings and themes.</summary>
    public sealed class SceneUiCanvas
    {
        /// <summary>
        /// The root
        /// </summary>
        private readonly SceneUiNode _root;
        /// <summary>
        /// The layout revision
        /// </summary>
        private int _layoutRevision = -1;
        /// <summary>
        /// The layout size
        /// </summary>
        private Vector2F _layoutSize;
        /// <summary>
        /// The focused node id
        /// </summary>
        private int _focusedNodeId;
        /// <summary>
        /// The modal node id
        /// </summary>
        private int _modalNodeId;
        /// <summary>
        /// The focus before modal
        /// </summary>
        private int _focusBeforeModal;
        /// <summary>
        /// Previously active modal identifiers used to restore nested modals.
        /// </summary>
        private readonly Stack<int> _modalStack = new Stack<int>();
        /// <summary>
        /// The pressed node
        /// </summary>
        private SceneUiNode _pressedNode;
        /// <summary>
        /// The drag node
        /// </summary>
        private SceneUiNode _dragNode;
        /// <summary>
        /// The stack
        /// </summary>
        private readonly Stack<int> _focusStack = new Stack<int>();

        /// <summary>Initializes a canvas with a root node whose id is zero.</summary>
        public SceneUiCanvas(Vector2F canvasSize)
        {
            CanvasSize = canvasSize;
            _root = new SceneUiNode(0, "CanvasRoot") { Interactable = false };
            _root.LayoutInvalidated = () => _layoutRevision = -1;
            Root = _root;
        }

        /// <summary>Gets the root node.</summary>
        public SceneUiNode Root { get; }

        /// <summary>Gets or sets the logical canvas size.</summary>
        public Vector2F CanvasSize { get; private set; }

        /// <summary>Gets or sets the active theme.</summary>
        public SceneUiTheme Theme { get; set; } = new SceneUiTheme();

        /// <summary>Gets the current focus node identifier or zero.</summary>
        public int FocusedNodeId => _focusedNodeId;

        /// <summary>Gets the active modal node identifier or zero.</summary>
        public int ModalNodeId => _modalNodeId;

        /// <summary>Gets the last event emitted by the canvas.</summary>
        public SceneUiDispatchResult LastDispatch { get; private set; } = new SceneUiDispatchResult();

        /// <summary>Raised when keyboard focus changes.</summary>
        public event Action<int, int> FocusChanged;

        /// <summary>Raised after layout computes with the number of nodes.</summary>
        public event Action<int> LayoutCompleted;

        /// <summary>Gets the number of completed layout passes.</summary>
        public int LayoutPassCount { get; private set; }

        /// <summary>Resizes the logical canvas and triggers a layout pass.</summary>
        public void SetCanvasSize(Vector2F size)
        {
            CanvasSize = size;
            InvalidateLayout();
        }

        /// <summary>Marks the layout dirty.</summary>
        public void InvalidateLayout()
        {
            _layoutRevision = -1;
        }

        /// <summary>Computes layout if canvas size or revision changed.</summary>
        public void Layout(bool force = false)
        {
            if (!force && _layoutRevision == 0 && EngineMathF.Abs(_layoutSize.X - CanvasSize.X) < 0.0001f &&
                EngineMathF.Abs(_layoutSize.Y - CanvasSize.Y) < 0.0001f)
            {
                return;
            }

            Bounds2D canvasBounds = new Bounds2D(new Vector2F(0f, 0f), CanvasSize);
            int count = 0;
            LayoutNode(_root, canvasBounds, true, null, ref count);
            _layoutSize = CanvasSize;
            _layoutRevision = 0;
            LayoutPassCount++;
            LayoutCompleted?.Invoke(count);
        }

        /// <summary>Hit-tests the topmost interactable node at a logical point. Outside clicks are blocked by modals.</summary>
        public SceneUiNode HitTest(Vector2F point, out bool blockedByModal)
        {
            Layout();
            blockedByModal = false;
            SceneUiNode modal = _modalNodeId != 0 ? _root.FindById(_modalNodeId) : null;
            if (modal != null)
            {
                if (!IsWithinClip(modal, point))
                {
                    blockedByModal = true;
                    return null;
                }

                SceneUiNode modalHit = HitTestNode(modal, point);
                if (modalHit == null)
                {
                    blockedByModal = true;
                }

                return modalHit;
            }

            return HitTestNode(_root, point);
        }

        /// <summary>Dispatches pointer down: focuses target, tracks pressed node and blocks clicks outside modal.</summary>
        public SceneUiDispatchResult PointerDown(SceneUiPointerEvent pointerEvent)
        {
            if (pointerEvent == null)
            {
                throw new ArgumentNullException(nameof(pointerEvent));
            }

            SceneUiNode target = HitTest(pointerEvent.Position, out bool blocked);
            SceneUiDispatchResult result = new SceneUiDispatchResult
            {
                TargetId = target != null ? target.Id : 0,
                BlockedByModal = blocked,
                Handled = blocked,
                EventName = "PointerDown"
            };
            _pressedNode = target;
            if (target != null)
            {
                result.Handled = true;
                if (target.Focusable && target.Id != _focusedNodeId)
                {
                    SetFocusInternal(target.Id, false);
                }

                if (target.Widget == SceneUiWidgetKind.Slider)
                {
                    _dragNode = target;
                    UpdateSliderFromPointer(target, pointerEvent.Position.X);
                    result.EventName = "Slider";
                }
            }
            else if (_modalNodeId != 0)
            {
                result.Handled = true;
                result.BlockedByModal = true;
                pointerEvent.Handled = true;
            }

            if (result.Handled)
            {
                pointerEvent.Handled = true;
            }

            LastDispatch = result;
            return result;
        }

        /// <summary>Dispatches pointer up and invokes Clicked when the same interactable target was pressed.</summary>
        public SceneUiDispatchResult PointerUp(SceneUiPointerEvent pointerEvent)
        {
            if (pointerEvent == null)
            {
                throw new ArgumentNullException(nameof(pointerEvent));
            }

            SceneUiNode target = HitTest(pointerEvent.Position, out bool blocked);
            SceneUiDispatchResult result = new SceneUiDispatchResult
            {
                TargetId = target != null ? target.Id : 0,
                BlockedByModal = blocked,
                Handled = blocked || _modalNodeId != 0,
                EventName = "PointerUp"
            };
            if (target != null && ReferenceEquals(target, _pressedNode))
            {
                result.Handled = true;
                result.EventName = "Click";
                ActivateNode(target, pointerEvent);
            }

            _pressedNode = null;
            _dragNode = null;
            if (result.Handled)
            {
                pointerEvent.Handled = true;
            }

            LastDispatch = result;
            return result;
        }

        /// <summary>Updates hover state and pointer move handling.</summary>
        public SceneUiDispatchResult PointerMove(SceneUiPointerEvent pointerEvent)
        {
            if (pointerEvent == null)
            {
                throw new ArgumentNullException(nameof(pointerEvent));
            }

            SceneUiNode target = HitTest(pointerEvent.Position, out bool blocked);
            UpdateHoverStates(_root, target);
            SceneUiDispatchResult result = new SceneUiDispatchResult
            {
                TargetId = target != null ? target.Id : 0,
                BlockedByModal = blocked,
                Handled = target != null || blocked || _modalNodeId != 0,
                EventName = "PointerMove"
            };
            if (_dragNode != null && _dragNode.Visible && _dragNode.Interactable)
            {
                UpdateSliderFromPointer(_dragNode, pointerEvent.Position.X);
                result.TargetId = _dragNode.Id;
                result.Handled = true;
                result.EventName = "Slider";
                pointerEvent.Handled = true;
            }

            if (result.Handled)
            {
                pointerEvent.Handled = true;
            }

            LastDispatch = result;
            return result;
        }

        /// <summary>Scrolls the topmost scroll-view ancestor under a canvas point.</summary>
        public SceneUiDispatchResult PointerWheel(Vector2F position, float delta)
        {
            SceneUiNode target = HitTest(position, out bool blocked);
            SceneUiNode scrollView = target;
            while (scrollView != null && scrollView.Widget != SceneUiWidgetKind.ScrollView)
            {
                scrollView = scrollView.Parent;
            }

            SceneUiDispatchResult result = new SceneUiDispatchResult
            {
                TargetId = scrollView != null ? scrollView.Id : target != null ? target.Id : 0,
                BlockedByModal = blocked,
                Handled = blocked,
                EventName = "Scroll"
            };
            if (scrollView != null && !blocked)
            {
                float next = EngineMath.Clamp(scrollView.ScrollOffset + delta * scrollView.ScrollStep, 0f, scrollView.ScrollMax);
                result.Handled = true;
                if (EngineMathF.Abs(next - scrollView.ScrollOffset) > 0.00001f)
                {
                    scrollView.ScrollOffset = next;
                    scrollView.InvalidateLayout();
                    scrollView.Scrolled?.Invoke(scrollView, next);
                }
            }

            LastDispatch = result;
            return result;
        }

        /// <summary>Types text into the focused text-input widget.</summary>
        public SceneUiDispatchResult TypeText(string text)
        {
            SceneUiNode target = _focusedNodeId != 0 ? _root.FindById(_focusedNodeId) : null;
            SceneUiDispatchResult result = new SceneUiDispatchResult { EventName = "TextInput" };
            if (target == null || target.Widget != SceneUiWidgetKind.TextInput || !IsEffectivelyEnabled(target) ||
                string.IsNullOrEmpty(text))
            {
                LastDispatch = result;
                return result;
            }

            int max = EngineMath.Max(0, target.MaxTextLength);
            string next = (target.Text ?? string.Empty) + text;
            if (next.Length > max)
            {
                next = next.Substring(0, max);
            }

            if (!string.Equals(next, target.Text, StringComparison.Ordinal))
            {
                target.Text = next;
                target.TextChanged?.Invoke(target, next);
            }

            result.TargetId = target.Id;
            result.Handled = true;
            LastDispatch = result;
            return result;
        }

        /// <summary>Deletes the last character from the focused text-input widget.</summary>
        public SceneUiDispatchResult Backspace()
        {
            SceneUiNode target = _focusedNodeId != 0 ? _root.FindById(_focusedNodeId) : null;
            SceneUiDispatchResult result = new SceneUiDispatchResult { EventName = "Backspace" };
            if (target == null || target.Widget != SceneUiWidgetKind.TextInput || !IsEffectivelyEnabled(target))
            {
                LastDispatch = result;
                return result;
            }

            string current = target.Text ?? string.Empty;
            result.TargetId = target.Id;
            result.Handled = true;
            if (current.Length > 0)
            {
                int remove = current.Length >= 2 && char.IsLowSurrogate(current[current.Length - 1]) &&
                             char.IsHighSurrogate(current[current.Length - 2])
                    ? 2
                    : 1;
                string next = current.Substring(0, current.Length - remove);
                target.Text = next;
                target.TextChanged?.Invoke(target, next);
            }

            LastDispatch = result;
            return result;
        }

        /// <summary>
        /// Activates the node using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="pointerEvent">The pointer event</param>
        private void ActivateNode(SceneUiNode target, SceneUiPointerEvent pointerEvent)
        {
            if (target.Widget == SceneUiWidgetKind.Toggle)
            {
                target.IsChecked = !target.IsChecked;
                target.Toggled?.Invoke(target, target.IsChecked);
            }
            else if (target.Widget == SceneUiWidgetKind.Dropdown && target.Options.Count > 0)
            {
                int next = (target.SelectedIndex + 1) % target.Options.Count;
                target.SetSelectedIndex(next);
            }
            else if (target.Widget == SceneUiWidgetKind.Slider && pointerEvent != null)
            {
                UpdateSliderFromPointer(target, pointerEvent.Position.X);
            }

            target.Clicked?.Invoke(target, pointerEvent);
        }

        /// <summary>
        /// Updates the slider from pointer using the specified slider
        /// </summary>
        /// <param name="slider">The slider</param>
        /// <param name="pointerX">The pointer</param>
        private static void UpdateSliderFromPointer(SceneUiNode slider, float pointerX)
        {
            float width = slider.Bounds.Size.X;
            if (width <= 0.0001f)
            {
                return;
            }

            float normalized = EngineMath.Clamp((pointerX - slider.Bounds.Min.X) / width, 0f, 1f);
            float value = slider.MinValue + (slider.MaxValue - slider.MinValue) * normalized;
            slider.SetValue(value);
        }

        /// <summary>Focuses a node directly if focusable, visible and enabled.</summary>
        public bool Focus(int nodeId)
        {
            return SetFocusInternal(nodeId, false);
        }

        /// <summary>Moves focus to the next or previous focusable node in visual order.</summary>
        public bool FocusNext(SceneUiFocusDirection direction)
        {
            List<SceneUiNode> focusables = CollectFocusable();
            if (focusables.Count == 0)
            {
                return false;
            }

            int current = focusables.FindIndex(n => n.Id == _focusedNodeId);
            SceneUiFocusDirection resolved = direction == SceneUiFocusDirection.Previous ||
                                             direction == SceneUiFocusDirection.Left ||
                                             direction == SceneUiFocusDirection.Up
                ? SceneUiFocusDirection.Previous
                : SceneUiFocusDirection.Next;
            if (resolved == SceneUiFocusDirection.Previous)
            {
                int previous = current <= 0 ? focusables.Count - 1 : current - 1;
                return SetFocusInternal(focusables[previous].Id, false);
            }

            int next = current < 0 || current >= focusables.Count - 1 ? 0 : current + 1;
            return SetFocusInternal(focusables[next].Id, false);
        }

        /// <summary>Moves focus to an explicit neighbor or geometric nearest node in a direction.</summary>
        public bool FocusDirectional(SceneUiFocusDirection direction)
        {
            Layout();
            SceneUiNode current = _root.FindById(_focusedNodeId);
            if (current != null && current.TryGetExplicitFocus(direction, out int explicitId))
            {
                return SetFocusInternal(explicitId, false);
            }

            List<SceneUiNode> focusables = CollectFocusable();
            if (focusables.Count == 0)
            {
                return false;
            }

            if (current == null)
            {
                return SetFocusInternal(focusables[0].Id, false);
            }

            Vector2F origin = current.Bounds.Center;
            float bestScore = float.MaxValue;
            SceneUiNode best = null;
            for (int i = 0; i < focusables.Count; i++)
            {
                SceneUiNode candidate = focusables[i];
                if (candidate.Id == current.Id)
                {
                    continue;
                }

                Vector2F delta = new Vector2F(candidate.Bounds.Center.X - origin.X, candidate.Bounds.Center.Y - origin.Y);
                bool inDirection = direction switch
                {
                    SceneUiFocusDirection.Right => delta.X > 0.01f && EngineMathF.Abs(delta.X) >= EngineMathF.Abs(delta.Y),
                    SceneUiFocusDirection.Left => delta.X < -0.01f && EngineMathF.Abs(delta.X) >= EngineMathF.Abs(delta.Y),
                    SceneUiFocusDirection.Down => delta.Y > 0.01f && EngineMathF.Abs(delta.Y) > EngineMathF.Abs(delta.X),
                    SceneUiFocusDirection.Up => delta.Y < -0.01f && EngineMathF.Abs(delta.Y) > EngineMathF.Abs(delta.X),
                    _ => true
                };
                if (!inDirection)
                {
                    continue;
                }

                float score = delta.X * delta.X + delta.Y * delta.Y;
                if (score < bestScore - 0.0001f)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best != null && SetFocusInternal(best.Id, false);
        }

        /// <summary>Activates the currently focused node or targets a specific node (Submit).</summary>
        public SceneUiDispatchResult Submit(int targetNodeId = 0)
        {
            SceneUiNode target = _root.FindById(targetNodeId != 0 ? targetNodeId : _focusedNodeId);
            SceneUiDispatchResult result = new SceneUiDispatchResult { EventName = "Submit" };
            if (target != null && IsEffectivelyEnabled(target))
            {
                result.TargetId = target.Id;
                result.Handled = true;
                SceneUiPointerEvent synthetic = new SceneUiPointerEvent
                {
                    Position = target.Bounds.Center, Button = 0, Handled = true
                };
                ActivateNode(target, synthetic);
            }

            LastDispatch = result;
            return result;
        }

        /// <summary>Opens a modal node, saving the current focus and moving focus into the modal.</summary>
        public bool OpenModal(int nodeId)
        {
            Layout();
            SceneUiNode modal = _root.FindById(nodeId);
            if (modal == null || !modal.Visible)
            {
                return false;
            }

            _focusBeforeModal = _focusedNodeId;
            _focusStack.Push(_focusedNodeId);
            _modalStack.Push(_modalNodeId);
            _modalNodeId = nodeId;
            SceneUiNode first = FindFirstFocusable(modal);
            if (first != null)
            {
                SetFocusInternal(first.Id, false);
            }
            else if (modal.Focusable)
            {
                SetFocusInternal(modal.Id, false);
            }
            else
            {
                SetFocusInternal(0, false);
            }

            return true;
        }

        /// <summary>Closes the active modal and restores the previous focus, including nested modal stack.</summary>
        public bool CloseModal()
        {
            if (_modalNodeId == 0)
            {
                return false;
            }

            _modalNodeId = _modalStack.Count > 0 ? _modalStack.Pop() : 0;
            int restore = _focusStack.Count > 0 ? _focusStack.Pop() : _focusBeforeModal;
            _focusBeforeModal = 0;
            if (restore != 0 && !SetFocusInternal(restore, false))
            {
                List<SceneUiNode> focusables = CollectFocusable();
                if (focusables.Count > 0)
                {
                    SetFocusInternal(focusables[0].Id, false);
                }
                else
                {
                    SetFocusInternal(0, false);
                }
            }
            else if (restore == 0)
            {
                SetFocusInternal(0, false);
            }

            return true;
        }

        /// <summary>Gets the currently focused node or null.</summary>
        public SceneUiNode GetFocusedNode()
        {
            Layout();
            return _focusedNodeId != 0 ? _root.FindById(_focusedNodeId) : null;
        }

        /// <summary>Collects focusable nodes in visual/tree order.</summary>
        public List<SceneUiNode> CollectFocusable()
        {
            Layout();
            List<SceneUiNode> result = new List<SceneUiNode>();
            CollectFocusableRecursive(_root, result);
            return result;
        }

        /// <summary>
        /// Collects the focusable recursive using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="result">The result</param>
        private void CollectFocusableRecursive(SceneUiNode node, List<SceneUiNode> result)
        {
            if (!node.Visible)
            {
                return;
            }

            if (node.Focusable && node.Interactable && node.Parent != null && _modalNodeId != 0)
            {
                SceneUiNode modal = _root.FindById(_modalNodeId);
                if (modal != null && !IsDescendantOrSelf(node, modal))
                {
                    return;
                }
            }

            if (node.Focusable && node.Interactable)
            {
                result.Add(node);
            }

            for (int i = 0; i < node.Children.Count; i++)
            {
                CollectFocusableRecursive(node.Children[i], result);
            }
        }

        /// <summary>
        /// Sets the focus internal using the specified node id
        /// </summary>
        /// <param name="nodeId">The node id</param>
        /// <param name="force">The force</param>
        /// <returns>The bool</returns>
        private bool SetFocusInternal(int nodeId, bool force)
        {
            if (nodeId != 0)
            {
                SceneUiNode target = _root.FindById(nodeId);
                if (target == null || !target.Visible || !target.Interactable || !target.Focusable)
                {
                    return false;
                }

                if (_modalNodeId != 0)
                {
                    SceneUiNode modal = _root.FindById(_modalNodeId);
                    if (modal != null && !IsDescendantOrSelf(target, modal))
                    {
                        return false;
                    }
                }
            }

            if (!force && nodeId == _focusedNodeId)
            {
                return false;
            }

            int previous = _focusedNodeId;
            SceneUiNode oldNode = previous != 0 ? _root.FindById(previous) : null;
            if (oldNode != null)
            {
                oldNode.IsFocused = false;
            }

            _focusedNodeId = nodeId;
            SceneUiNode newNode = nodeId != 0 ? _root.FindById(nodeId) : null;
            if (newNode != null)
            {
                newNode.IsFocused = true;
            }

            FocusChanged?.Invoke(previous, nodeId);
            LastDispatch = new SceneUiDispatchResult
            {
                Handled = true, TargetId = nodeId, EventName = "Focus", BlockedByModal = _modalNodeId != 0
            };
            return true;
        }

        /// <summary>
        /// Hits the test node using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="point">The point</param>
        /// <returns>The scene ui node</returns>
        private SceneUiNode HitTestNode(SceneUiNode node, Vector2F point)
        {
            if (!node.Visible || !IsWithinClip(node, point))
            {
                return null;
            }

            for (int i = node.Children.Count - 1; i >= 0; i--)
            {
                SceneUiNode hit = HitTestNode(node.Children[i], point);
                if (hit != null)
                {
                    return hit;
                }
            }

            if (node.Interactable && node.Parent != null && node.Bounds.Contains(point) &&
                (node.ClipRect == null || node.ClipRect.Value.Contains(point)))
            {
                return node;
            }

            return null;
        }

        /// <summary>
        /// Ises the within clip using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="point">The point</param>
        /// <returns>The bool</returns>
        private static bool IsWithinClip(SceneUiNode node, Vector2F point)
        {
            if (node.Bounds.Size.X <= 0f || node.Bounds.Size.Y <= 0f)
            {
                return false;
            }

            if (!node.Bounds.Contains(point))
            {
                return false;
            }

            return node.ClipRect == null || node.ClipRect.Value.Contains(point);
        }

        /// <summary>
        /// Updates the hover states using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="hovered">The hovered</param>
        private void UpdateHoverStates(SceneUiNode node, SceneUiNode hovered)
        {
            bool shouldHover = hovered != null && (node.Id == hovered.Id || IsDescendantOrSelf(hovered, node));
            node.IsHovered = shouldHover;
            for (int i = 0; i < node.Children.Count; i++)
            {
                UpdateHoverStates(node.Children[i], hovered);
            }
        }

        /// <summary>
        /// Layouts the node using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="parentBounds">The parent bounds</param>
        /// <param name="isRoot">The is root</param>
        /// <param name="parentClip">The parent clip</param>
        /// <param name="count">The count</param>
        private void LayoutNode(SceneUiNode node, Bounds2D parentBounds, bool isRoot, Bounds2D? parentClip,
            ref int count)
        {
            count++;
            Bounds2D bounds;
            if (isRoot)
            {
                bounds = parentBounds;
            }
            else
            {
                bounds = ComputeAnchorBounds(node, parentBounds);
            }

            node.Bounds = bounds;
            bool clip = parentClip.HasValue || node.ClipChildren;
            if (node.ClipChildren)
            {
                node.ClipRect = parentClip.HasValue ? Intersect(parentClip.Value, bounds) : bounds;
            }
            else
            {
                node.ClipRect = parentClip;
            }

            Bounds2D? childClip = node.ClipChildren ? node.ClipRect : parentClip;
            if (!node.Visible)
            {
                // Hidden nodes keep rect but children are hidden from hit testing via ancestor check only on own Visible.
            }

            if (node.LayoutMode != SceneUiLayoutMode.None)
            {
                LayoutContainerChildren(node, bounds, childClip, ref count);
            }
            else
            {
                for (int i = 0; i < node.Children.Count; i++)
                {
                    LayoutNode(node.Children[i], bounds, false, childClip, ref count);
                }
            }
        }

        /// <summary>
        /// Computes the anchor bounds using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="parent">The parent</param>
        /// <returns>The bounds</returns>
        private static Bounds2D ComputeAnchorBounds(SceneUiNode node, Bounds2D parent)
        {
            Vector2F parentSize = parent.Size;
            float width;
            float height;
            float minX;
            float minY;
            bool stretchX = EngineMathF.Abs(node.AnchorMax.X - node.AnchorMin.X) > 0.0001f;
            bool stretchY = EngineMathF.Abs(node.AnchorMax.Y - node.AnchorMin.Y) > 0.0001f;
            if (stretchX)
            {
                width = parentSize.X * (node.AnchorMax.X - node.AnchorMin.X) + node.SizeDelta.X;
                minX = parent.Min.X + parentSize.X * node.AnchorMin.X + node.AnchoredPosition.X;
            }
            else
            {
                width = node.SizeDelta.X;
                minX = parent.Min.X + parentSize.X * node.AnchorMin.X + node.AnchoredPosition.X -
                       width * node.Pivot.X;
            }

            if (stretchY)
            {
                height = parentSize.Y * (node.AnchorMax.Y - node.AnchorMin.Y) + node.SizeDelta.Y;
                minY = parent.Min.Y + parentSize.Y * node.AnchorMin.Y + node.AnchoredPosition.Y;
            }
            else
            {
                height = node.SizeDelta.Y;
                minY = parent.Min.Y + parentSize.Y * node.AnchorMin.Y + node.AnchoredPosition.Y -
                       height * node.Pivot.Y;
            }

            width = EngineMath.Max(node.MinSize.X, EngineMath.Min(node.MaxSize.X, width));
            height = EngineMath.Max(node.MinSize.Y, EngineMath.Min(node.MaxSize.Y, height));
            return new Bounds2D(new Vector2F(minX, minY), new Vector2F(minX + width, minY + height));
        }

        /// <summary>
        /// Layouts the container children using the specified parent
        /// </summary>
        /// <param name="parent">The parent</param>
        /// <param name="parentBounds">The parent bounds</param>
        /// <param name="clip">The clip</param>
        /// <param name="count">The count</param>
        private void LayoutContainerChildren(SceneUiNode parent, Bounds2D parentBounds, Bounds2D? clip, ref int count)
        {
            float innerMinX = parentBounds.Min.X + parent.Padding;
            float innerMinY = parentBounds.Min.Y + parent.Padding;
            float innerWidth = EngineMathF.Max(0f, parentBounds.Size.X - parent.Padding * 2f);
            float innerHeight = EngineMathF.Max(0f, parentBounds.Size.Y - parent.Padding * 2f);
            Bounds2D inner = new Bounds2D(new Vector2F(innerMinX, innerMinY),
                new Vector2F(innerMinX + innerWidth, innerMinY + innerHeight));

            List<SceneUiNode> visibleChildren = new List<SceneUiNode>();
            for (int i = 0; i < parent.Children.Count; i++)
            {
                if (parent.Children[i].Visible)
                {
                    visibleChildren.Add(parent.Children[i]);
                }
            }

            if (parent.LayoutMode == SceneUiLayoutMode.Horizontal ||
                parent.LayoutMode == SceneUiLayoutMode.Vertical)
            {
                bool horizontal = parent.LayoutMode == SceneUiLayoutMode.Horizontal;
                float total = 0f;
                for (int i = 0; i < visibleChildren.Count; i++)
                {
                    total += MainSize(visibleChildren[i], horizontal);
                }

                total += EngineMathF.Max(0, visibleChildren.Count - 1) * parent.Spacing;
                if (!horizontal && parent.Widget == SceneUiWidgetKind.ScrollView)
                {
                    parent.ScrollMax = EngineMathF.Max(0f, total - innerHeight);
                    parent.ScrollOffset = EngineMath.Clamp(parent.ScrollOffset, 0f, parent.ScrollMax);
                }

                float alignment = AlignmentOffset(parent.MainAlignment, horizontal ? innerWidth : innerHeight, total);
                if (horizontal && parent.RightToLeft)
                {
                    float cursor = innerMinX + innerWidth - alignment;
                    for (int i = 0; i < visibleChildren.Count; i++)
                    {
                        SceneUiNode child = visibleChildren[i];
                        float main = EngineMathF.Max(0f, MainSize(child, true));
                        cursor -= main;
                        Bounds2D childBounds = new Bounds2D(
                            new Vector2F(cursor, innerMinY),
                            new Vector2F(cursor + main, innerMinY + innerHeight));
                        LayoutChildAssigned(child, childBounds, clip, ref count);
                        cursor -= parent.Spacing;
                    }
                }
                else
                {
                    float cursor = horizontal
                        ? innerMinX + alignment
                        : innerMinY + alignment - (parent.Widget == SceneUiWidgetKind.ScrollView ? parent.ScrollOffset : 0f);
                    for (int i = 0; i < visibleChildren.Count; i++)
                    {
                        SceneUiNode child = visibleChildren[i];
                        float main = EngineMathF.Max(0f, MainSize(child, horizontal));
                        float cross = horizontal ? innerHeight : innerWidth;
                        Bounds2D childBounds = horizontal
                            ? new Bounds2D(new Vector2F(cursor, innerMinY), new Vector2F(cursor + main, innerMinY + cross))
                            : new Bounds2D(new Vector2F(innerMinX, cursor), new Vector2F(innerMinX + cross, cursor + main));
                        LayoutChildAssigned(child, childBounds, clip, ref count);
                        cursor += main + parent.Spacing;
                    }
                }
            }
            else if (parent.LayoutMode == SceneUiLayoutMode.Grid)
            {
                int columns = EngineMath.Max(1, parent.GridColumns);
                int rows = (visibleChildren.Count + columns - 1) / columns;
                float cellWidth = EngineMathF.Max(0f, (innerWidth - parent.Spacing * (columns - 1)) / columns);
                float cellHeight = rows > 0
                    ? EngineMathF.Max(0f, (innerHeight - parent.Spacing * (rows - 1)) / EngineMath.Max(1, rows))
                    : 0f;
                for (int i = 0; i < visibleChildren.Count; i++)
                {
                    int rawCol = i % columns;
                    int col = parent.RightToLeft ? columns - 1 - rawCol : rawCol;
                    int row = i / columns;
                    float x = innerMinX + col * (cellWidth + parent.Spacing);
                    float y = innerMinY + row * (cellHeight + parent.Spacing);
                    Bounds2D childBounds = new Bounds2D(new Vector2F(x, y),
                        new Vector2F(x + cellWidth, y + cellHeight));
                    LayoutChildAssigned(visibleChildren[i], childBounds, clip, ref count);
                }
            }

            for (int i = 0; i < parent.Children.Count; i++)
            {
                if (!parent.Children[i].Visible)
                {
                    count++;
                }
            }
        }

        /// <summary>
        /// Layouts the child assigned using the specified child
        /// </summary>
        /// <param name="child">The child</param>
        /// <param name="bounds">The bounds</param>
        /// <param name="clip">The clip</param>
        /// <param name="count">The count</param>
        private void LayoutChildAssigned(SceneUiNode child, Bounds2D bounds, Bounds2D? clip, ref int count)
        {
            child.Bounds = bounds;
            child.ClipRect = child.ClipChildren
                ? (clip.HasValue ? Intersect(clip.Value, bounds) : bounds)
                : clip;
            Bounds2D? childClip = child.ClipChildren ? child.ClipRect : clip;
            count++;
            if (child.LayoutMode != SceneUiLayoutMode.None)
            {
                LayoutContainerChildren(child, bounds, childClip, ref count);
            }
            else
            {
                for (int i = 0; i < child.Children.Count; i++)
                {
                    LayoutNode(child.Children[i], bounds, false, childClip, ref count);
                }
            }
        }

        /// <summary>
        /// Main the size using the specified child
        /// </summary>
        /// <param name="child">The child</param>
        /// <param name="horizontal">The horizontal</param>
        /// <returns>The float</returns>
        private static float MainSize(SceneUiNode child, bool horizontal)
        {
            float primary = horizontal ? child.SizeDelta.X : child.SizeDelta.Y;
            float minPrimary = horizontal ? child.MinSize.X : child.MinSize.Y;
            if (primary <= 0f)
            {
                primary = minPrimary > 0f ? minPrimary : horizontal ? 80f : 30f;
            }

            float maxPrimary = horizontal ? child.MaxSize.X : child.MaxSize.Y;
            return EngineMathF.Max(minPrimary, EngineMathF.Min(maxPrimary, primary));
        }

        /// <summary>
        /// Alignments the offset using the specified align
        /// </summary>
        /// <param name="align">The align</param>
        /// <param name="available">The available</param>
        /// <param name="total">The total</param>
        /// <returns>The float</returns>
        private static float AlignmentOffset(SceneUiAlign align, float available, float total)
        {
            float remaining = EngineMathF.Max(0f, available - total);
            return align == SceneUiAlign.Center ? remaining * 0.5f : align == SceneUiAlign.End ? remaining : 0f;
        }

        /// <summary>
        /// Ises the effectively enabled using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <returns>The bool</returns>
        private static bool IsEffectivelyEnabled(SceneUiNode node)
        {
            if (node == null || !node.Interactable)
            {
                return false;
            }

            SceneUiNode cursor = node;
            while (cursor != null)
            {
                if (!cursor.Visible)
                {
                    return false;
                }

                cursor = cursor.Parent;
            }

            return true;
        }

        /// <summary>
        /// Ises the descendant or self using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="ancestor">The ancestor</param>
        /// <returns>The bool</returns>
        private static bool IsDescendantOrSelf(SceneUiNode node, SceneUiNode ancestor)
        {
            SceneUiNode cursor = node;
            while (cursor != null)
            {
                if (ReferenceEquals(cursor, ancestor))
                {
                    return true;
                }

                cursor = cursor.Parent;
            }

            return false;
        }

        /// <summary>
        /// Finds the first focusable using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <returns>The scene ui node</returns>
        private static SceneUiNode FindFirstFocusable(SceneUiNode node)
        {
            if (!node.Visible)
            {
                return null;
            }

            if (node.Focusable && node.Interactable)
            {
                return node;
            }

            for (int i = 0; i < node.Children.Count; i++)
            {
                SceneUiNode found = FindFirstFocusable(node.Children[i]);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        /// <summary>
        /// Intersects the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The bounds</returns>
        private static Bounds2D Intersect(Bounds2D a, Bounds2D b)
        {
            return new Bounds2D(
                new Vector2F(EngineMathF.Max(a.Min.X, b.Min.X), EngineMathF.Max(a.Min.Y, b.Min.Y)),
                new Vector2F(EngineMathF.Min(a.Max.X, b.Max.X), EngineMathF.Min(a.Max.Y, b.Max.Y)));
        }
    }
}
