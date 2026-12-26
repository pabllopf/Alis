namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Gameplay input snapshot for one simulation frame.
    /// </summary>
    public struct SceneInputState
    {
        public bool MoveLeft;
        public bool MoveRight;
        public bool MoveUp;
        public bool MoveDown;
        public bool Jump;
        public bool Action;
        public bool Fire;

        /// <summary>Gets the horizontal move axis in -1..1.</summary>
        public float MoveX => (MoveRight ? 1f : 0f) - (MoveLeft ? 1f : 0f);

        /// <summary>Gets the vertical move axis in -1..1.</summary>
        public float MoveY => (MoveDown ? 1f : 0f) - (MoveUp ? 1f : 0f);
    }

    /// <summary>
    ///     Tracks current and previous gameplay input frames and pressed edges.
    /// </summary>
    public sealed class SceneInputSystem
    {
        private SceneInputState _pending;
        private bool _hasPending;
        private InputRawState _pendingRaw;

        /// <summary>Initializes a legacy input tracker with its own action map runtime.</summary>
        public SceneInputSystem()
        {
            Actions = new SceneInputActions();
        }

        /// <summary>Gets the action-map input runtime used when raw controls are supplied.</summary>
        public SceneInputActions Actions { get; }

        /// <summary>Gets the input state active for the current simulation step.</summary>
        public SceneInputState Current { get; private set; }

        /// <summary>Gets the input state used by the previous simulation step.</summary>
        public SceneInputState Previous { get; private set; }

        /// <summary>Gets the horizontal move axis in -1..1.</summary>
        public float MoveX => Current.MoveX;

        /// <summary>Gets the vertical move axis in -1..1.</summary>
        public float MoveY => Current.MoveY;

        /// <summary>Gets whether jump was pressed this frame.</summary>
        public bool JumpPressed => Current.Jump && !Previous.Jump;

        /// <summary>Gets whether the action button was pressed this frame.</summary>
        public bool ActionPressed => Current.Action && !Previous.Action;

        /// <summary>Gets whether fire was pressed this frame.</summary>
        public bool FirePressed => Current.Fire && !Previous.Fire;

        /// <summary>Queues a new input snapshot for the next simulation step.</summary>
        public void Set(SceneInputState state)
        {
            _pending = state;
            _hasPending = true;
        }

        /// <summary>Queues a raw device snapshot to be evaluated by the action map on the next step.</summary>
        public void SetRaw(InputRawState raw)
        {
            _pendingRaw = raw ?? new InputRawState();
            _pendingRaw = _pendingRaw.Clone();
        }

        /// <summary>Advances input state at the start of a simulation step.</summary>
        public void BeginStep()
        {
            Previous = Current;
            if (_pendingRaw != null)
            {
                Actions.ApplySnapshot(_pendingRaw);
                Actions.BeginTick();
                Current = Actions.ToSceneInputState();
                _pendingRaw = null;
                _hasPending = false;
                return;
            }

            if (_hasPending)
            {
                Current = _pending;
                _hasPending = false;
            }
        }

        /// <summary>Clears current, previous and pending input state.</summary>
        public void Reset()
        {
            Current = default;
            Previous = default;
            _pending = default;
            _hasPending = false;
            _pendingRaw = null;
            Actions.Reset();
        }
    }
}
