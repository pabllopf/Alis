using Alis.Core.Audio;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     A serializable audio clip definition registered with <see cref="Alis.Core.Audio.AudioEngine" />.
    /// </summary>
    public sealed class SceneAudioClip
    {
        /// <summary>
        ///     Gets or sets the unique clip identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        ///     Gets or sets the display name.
        /// </summary>
        public string Name { get; set; } = "Audio Clip";

        /// <summary>
        ///     Gets or sets the resource path inside the project or embedded asset archive.
        /// </summary>
        public string Resource { get; set; } = "Audio/Engine_jump.wav";

        /// <summary>
        ///     Gets or sets the mixer bus.
        /// </summary>
        public AudioBus Bus { get; set; } = AudioBus.Effects;

        /// <summary>
        ///     Gets or sets whether the clip loops.
        /// </summary>
        public bool Loop { get; set; }

        /// <summary>
        ///     Gets or sets the base clip volume in the 0..1 range.
        /// </summary>
        public float BaseVolume { get; set; } = 1f;

        /// <summary>
        ///     Gets or sets the minimum delay between one-shot triggers.
        /// </summary>
        public float CooldownSeconds { get; set; }

        /// <summary>
        ///     Gets or sets the maximum simultaneous voices for this clip.
        /// </summary>
        public int MaxInstances { get; set; } = 4;

        /// <summary>
        ///     Gets or sets the voice stealing priority.
        /// </summary>
        public int Priority { get; set; }

        /// <summary>
        ///     Creates a deep copy of the clip definition.
        /// </summary>
        public SceneAudioClip Clone() => new SceneAudioClip
        {
            Id = Id,
            Name = Name,
            Resource = Resource,
            Bus = Bus,
            Loop = Loop,
            BaseVolume = BaseVolume,
            CooldownSeconds = CooldownSeconds,
            MaxInstances = MaxInstances,
            Priority = Priority
        };
    }
}
