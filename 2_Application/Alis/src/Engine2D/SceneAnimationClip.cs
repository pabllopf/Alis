using System;
using System.Collections.Generic;

namespace Alis.Core.Engine2D
{
    /// <summary>
    ///     An event triggered when an animation clip enters a specific clip frame.
    /// </summary>
    public sealed class SceneAnimationEvent
    {
        /// <summary>
        ///     Gets or sets the clip frame position that triggers the event.
        /// </summary>
        public int Frame { get; set; }

        /// <summary>
        ///     Gets or sets the event name.
        /// </summary>
        public string Name { get; set; } = "Event";

        /// <summary>
        ///     Gets or sets an optional audio clip identifier played when the event fires.
        /// </summary>
        public int AudioClipId { get; set; }

        /// <summary>
        ///     Creates a deep copy of the event.
        /// </summary>
        public SceneAnimationEvent Clone() => new SceneAnimationEvent
        {
            Frame = Frame,
            Name = Name,
            AudioClipId = AudioClipId
        };
    }

    /// <summary>
    ///     A frame-based sprite animation clip.
    /// </summary>
    public sealed class SceneAnimationClip
    {
        /// <summary>
        ///     Gets or sets the unique clip identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        ///     Gets or sets the display name.
        /// </summary>
        public string Name { get; set; } = "Animation";

        /// <summary>
        ///     Gets or sets the sprite-sheet frame indices played by this clip.
        /// </summary>
        public List<int> Frames { get; set; } = new List<int> { 0 };

        /// <summary>
        ///     Gets or sets the playback frame rate.
        /// </summary>
        public float FramesPerSecond { get; set; } = 8f;

        /// <summary>
        ///     Gets or sets whether the clip loops.
        /// </summary>
        public bool Loop { get; set; } = true;

        /// <summary>
        ///     Gets or sets the events fired by this clip.
        /// </summary>
        public List<SceneAnimationEvent> Events { get; set; } = new List<SceneAnimationEvent>();

        /// <summary>
        ///     Gets the effective clip duration in seconds.
        /// </summary>
        public float Duration
        {
            get
            {
                float fps = FramesPerSecond > 0.001f ? FramesPerSecond : 8f;
                int count = Frames != null ? Frames.Count : 0;
                return count > 0 ? count / fps : 0f;
            }
        }

        /// <summary>
        ///     Creates a deep copy of the clip.
        /// </summary>
        public SceneAnimationClip Clone()
        {
            SceneAnimationClip clone = new SceneAnimationClip
            {
                Id = Id,
                Name = Name,
                Frames = new List<int>(Frames != null ? Frames.Count : 0),
                FramesPerSecond = FramesPerSecond,
                Loop = Loop,
                Events = new List<SceneAnimationEvent>(Events != null ? Events.Count : 0)
            };
            if (Frames != null)
            {
                for (int i = 0; i < Frames.Count; i++)
                {
                    clone.Frames.Add(Frames[i]);
                }
            }

            if (Events != null)
            {
                for (int i = 0; i < Events.Count; i++)
                {
                    if (Events[i] != null)
                    {
                        clone.Events.Add(Events[i].Clone());
                    }
                }
            }

            return clone;
        }
    }
}
