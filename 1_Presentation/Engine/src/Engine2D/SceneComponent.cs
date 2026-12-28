namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Optional components that can be attached to or removed from a scene object.
    /// </summary>
    public enum SceneComponentKind
    {
        /// <summary>
        /// The renderer scene component kind
        /// </summary>
        Renderer,
        /// <summary>
        /// The physics scene component kind
        /// </summary>
        Physics2D,
        /// <summary>
        /// The animator scene component kind
        /// </summary>
        Animator,
        /// <summary>
        /// The audio source scene component kind
        /// </summary>
        AudioSource,
        /// <summary>
        /// The gameplay behavior scene component kind
        /// </summary>
        GameplayBehavior,
        /// <summary>
        /// The node script scene component kind
        /// </summary>
        NodeScript
    }
}
