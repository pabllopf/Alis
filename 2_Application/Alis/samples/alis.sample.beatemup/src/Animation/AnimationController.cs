// --------------------------------------------------------------------------
//  File:AnimationController.cs
//  Alis: NEON RAMPAGE - priority-based animation state machine and event queue
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Plays animation clips according to interruption priorities and queues frame events.
    ///     Death has absolute priority; hurt and knockback interrupt normal actions; attacks
    ///     are only replaced by higher-priority reactions; dash interrupts locomotion; idle and
    ///     walk are low-priority looping clips.
    /// </summary>
    public sealed class AnimationController
    {
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _pendingEvents = new List<string>();

        /// <summary>Gets the current clip.</summary>
        public AnimationClip Current { get; private set; }

        /// <summary>Gets elapsed time in the current clip.</summary>
        public float Time { get; private set; }

        /// <summary>Gets the current zero-based frame.</summary>
        public int Frame { get; private set; }

        /// <summary>Gets whether a non-looping clip reached its last frame.</summary>
        public bool Finished { get; private set; }

        /// <summary>Gets queued frame events drained by the simulation.</summary>
        public IReadOnlyList<string> PendingEvents => _pendingEvents;

        /// <summary>Gets the current clip identifier, if any.</summary>
        public AnimationId CurrentId => Current != null ? Current.Id : AnimationId.Idle;

        /// <summary>
        ///     Attempts to play a clip respecting its priority. Looping locomotion clips and
        ///     finished one-shots may always be replaced; otherwise the new clip must have at
        ///     least the current clip's priority or the call must be forced.
        /// </summary>
        /// <param name="clip">Clip to play.</param>
        /// <param name="force">True to bypass priority checks (state resets only).</param>
        /// <returns>True when the clip started or is already playing.</returns>
        public bool Play(AnimationClip clip, bool force = false)
        {
            if (clip == null)
            {
                return false;
            }

            if (!force && Current != null && !Current.Loop && !Finished && clip.Priority < Current.Priority)
            {
                return false;
            }

            if (!force && Current != null && Current.Id == clip.Id && Current.Loop)
            {
                return true;
            }

            if (!force && Current != null && Current.Id == clip.Id && !Finished)
            {
                return true;
            }

            Current = clip;
            Time = 0f;
            Frame = 0;
            Finished = false;
            _pendingEvents.Clear();
            QueueEvents(0);
            return true;
        }

        /// <summary>Advances playback and queues every crossed frame event.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        public void Update(float deltaTime)
        {
            if (Current == null || deltaTime <= 0f)
            {
                return;
            }

            if (Finished && !Current.Loop)
            {
                return;
            }

            int currentAbs = (int) (Time * Current.Fps);
            float newTime = Time + deltaTime;
            int targetAbs = (int) (newTime * Current.Fps);

            if (Current.Loop)
            {
                if (targetAbs > currentAbs)
                {
                    int count = targetAbs - currentAbs;
                    int capped = count > 64 ? 64 : count;
                    for (int i = 1; i <= capped; i++)
                    {
                        QueueEvents((currentAbs + i) % Current.FrameCount);
                    }
                }

                Time = newTime;
                Frame = targetAbs % Current.FrameCount;
                return;
            }

            int lastFrame = Current.FrameCount - 1;
            int targetFrame = targetAbs > lastFrame ? lastFrame : targetAbs;
            if (targetFrame > currentAbs)
            {
                for (int frame = currentAbs + 1; frame <= targetFrame; frame++)
                {
                    QueueEvents(frame);
                }
            }

            Time = newTime;
            Frame = targetFrame;
            if (targetAbs >= Current.FrameCount)
            {
                Finished = true;
            }
        }

        /// <summary>Drains and returns queued events in order.</summary>
        /// <returns>List of event names.</returns>
        public List<string> DrainEvents()
        {
            List<string> copy = new List<string>(_pendingEvents);
            _pendingEvents.Clear();
            return copy;
        }

        /// <summary>Clears queued events without changing playback.</summary>
        public void ClearEvents()
        {
            _pendingEvents.Clear();
        }

        /// <summary>Resets the controller to an empty state.</summary>
        public void Reset()
        {
            Current = null;
            Time = 0f;
            Frame = 0;
            Finished = false;
            _pendingEvents.Clear();
        }

        /// <summary>
        /// Queues the events using the specified frame
        /// </summary>
        /// <param name="frame">The frame</param>
        private void QueueEvents(int frame)
        {
            if (Current == null)
            {
                return;
            }

            string[] events = Current.EventsAt(frame);
            if (events == null)
            {
                return;
            }

            for (int i = 0; i < events.Length; i++)
            {
                _pendingEvents.Add(events[i]);
            }
        }
    }
}
