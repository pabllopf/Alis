// --------------------------------------------------------------------------
//  File:AnimationClip.cs
//  Alis: NEON RAMPAGE - frame-based animation clips with synchronized events
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     One animation clip. Frames are stored horizontally in an embedded sprite sheet; the
    ///     sheet contains two rows (top row facing right, bottom row mirrored facing left).
    /// </summary>
    public sealed class AnimationClip
    {
        /// <summary>Gets or sets the clip identifier.</summary>
        public AnimationId Id { get; set; }

        /// <summary>Gets or sets the resource file name of the sheet.</summary>
        public string SheetResource { get; set; } = string.Empty;

        /// <summary>Gets or sets the width of one frame in pixels.</summary>
        public int FrameWidth { get; set; } = 48;

        /// <summary>Gets or sets the height of one frame in pixels.</summary>
        public int FrameHeight { get; set; } = 72;

        /// <summary>Gets or sets the number of frames.</summary>
        public int FrameCount { get; set; } = 1;

        /// <summary>Gets or sets playback speed in frames per second.</summary>
        public float Fps { get; set; } = 10f;

        /// <summary>Gets or sets whether the clip loops.</summary>
        public bool Loop { get; set; }

        /// <summary>Gets or sets the interruption priority.</summary>
        public int Priority { get; set; } = 10;

        /// <summary>Gets or sets events keyed by zero-based frame index.</summary>
        public Dictionary<int, string[]> Events { get; set; } = new Dictionary<int, string[]>();

        /// <summary>Gets the total clip duration in seconds.</summary>
        public float Duration => FrameCount / Fps;

        /// <summary>Returns the events registered on a frame.</summary>
        /// <param name="frame">Zero-based frame index.</param>
        /// <returns>Event names, or null when none.</returns>
        public string[] EventsAt(int frame)
        {
            return Events.TryGetValue(frame, out string[] events) ? events : null;
        }
    }
}
