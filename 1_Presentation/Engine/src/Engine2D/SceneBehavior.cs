using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Built-in gameplay behavior components.
    /// </summary>
    public enum SceneBehaviorKind
    {
        /// <summary>
        /// The player controller scene behavior kind
        /// </summary>
        PlayerController,
        /// <summary>
        /// The patrol scene behavior kind
        /// </summary>
        Patrol,
        /// <summary>
        /// The rotator scene behavior kind
        /// </summary>
        Rotator,
        /// <summary>
        /// The follow target scene behavior kind
        /// </summary>
        FollowTarget,
        /// <summary>
        /// The oscillator scene behavior kind
        /// </summary>
        Oscillator,
        /// <summary>
        /// The trigger actions scene behavior kind
        /// </summary>
        TriggerActions
    }

    /// <summary>
    ///     Built-in actions executed by behaviors and trigger scripts.
    /// </summary>
    public enum SceneActionKind
    {
        /// <summary>
        /// The play audio scene action kind
        /// </summary>
        PlayAudio,
        /// <summary>
        /// The play animation scene action kind
        /// </summary>
        PlayAnimation,
        /// <summary>
        /// The set velocity scene action kind
        /// </summary>
        SetVelocity,
        /// <summary>
        /// The apply impulse scene action kind
        /// </summary>
        ApplyImpulse,
        /// <summary>
        /// The set active scene action kind
        /// </summary>
        SetActive,
        /// <summary>
        /// The destroy scene action kind
        /// </summary>
        Destroy
    }

    /// <summary>
    ///     A serializable built-in action.
    /// </summary>
    public sealed class SceneAction
    {
        /// <summary>Gets or sets the action kind.</summary>
        public SceneActionKind Kind { get; set; } = SceneActionKind.PlayAudio;

        /// <summary>Gets or sets the action target object identifier. Zero targets the behavior owner.</summary>
        public int TargetObjectId { get; set; }

        /// <summary>Gets or sets the animation or audio clip identifier used by clip actions.</summary>
        public int ClipId { get; set; }

        /// <summary>Gets or sets the vector value used by velocity and impulse actions.</summary>
        public Vector2F Value { get; set; }

        /// <summary>Gets or sets the boolean value used by set-active actions.</summary>
        public bool BoolValue { get; set; } = true;

        /// <summary>Creates a deep copy of the action.</summary>
        public SceneAction Clone() => new SceneAction
        {
            Kind = Kind,
            TargetObjectId = TargetObjectId,
            ClipId = ClipId,
            Value = Value,
            BoolValue = BoolValue
        };
    }

    /// <summary>
    ///     A serializable built-in gameplay behavior attached to a scene object.
    /// </summary>
    public sealed class SceneBehavior
    {
        /// <summary>Gets or sets the display name.</summary>
        public string Name { get; set; } = "Behavior";

        /// <summary>Gets or sets the behavior kind.</summary>
        public SceneBehaviorKind Kind { get; set; } = SceneBehaviorKind.PlayerController;

        /// <summary>Gets or sets whether the behavior is enabled.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Gets or sets the movement or rotation speed.</summary>
        public float Speed { get; set; } = 150f;

        /// <summary>Gets or sets the jump speed for player controllers.</summary>
        public float JumpSpeed { get; set; } = 420f;

        /// <summary>Gets or sets the patrol/oscillator range in world units.</summary>
        public float Range { get; set; } = 100f;

        /// <summary>Gets or sets the oscillator frequency in hertz.</summary>
        public float Frequency { get; set; } = 1f;

        /// <summary>Gets or sets the follow/trigger target object identifier.</summary>
        public int TargetObjectId { get; set; }

        /// <summary>Gets or sets the actions executed by this behavior.</summary>
        public List<SceneAction> Actions { get; set; } = new List<SceneAction>();

        /// <summary>Creates a deep copy of the behavior.</summary>
        public SceneBehavior Clone()
        {
            SceneBehavior clone = new SceneBehavior
            {
                Name = Name,
                Kind = Kind,
                Enabled = Enabled,
                Speed = Speed,
                JumpSpeed = JumpSpeed,
                Range = Range,
                Frequency = Frequency,
                TargetObjectId = TargetObjectId,
                Actions = new List<SceneAction>(Actions != null ? Actions.Count : 0)
            };
            if (Actions != null)
            {
                for (int i = 0; i < Actions.Count; i++)
                {
                    clone.Actions.Add(Actions[i].Clone());
                }
            }

            return clone;
        }
    }
}
