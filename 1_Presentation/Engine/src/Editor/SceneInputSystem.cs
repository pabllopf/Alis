namespace Alis.App.Engine.Editor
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

        /// <summary>Advances input state at the start of a simulation step.</summary>
        public void BeginStep()
        {
            Previous = Current;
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
        }
    }
}
