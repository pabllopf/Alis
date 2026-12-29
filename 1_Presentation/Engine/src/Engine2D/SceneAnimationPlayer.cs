using System;
using System.Collections.Generic;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     One animation event fired during a runtime step.
    /// </summary>
    public readonly struct SceneAnimationEventInstance
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="SceneAnimationEventInstance" /> struct.
        /// </summary>
        public SceneAnimationEventInstance(int objectId, int clipId, string clipName, string eventName, int frame, int audioClipId)
        {
            ObjectId = objectId;
            ClipId = clipId;
            ClipName = clipName;
            EventName = eventName;
            Frame = frame;
            AudioClipId = audioClipId;
        }

        /// <summary>Gets the animated object identifier.</summary>
        public int ObjectId { get; }

        /// <summary>Gets the animation clip identifier.</summary>
        public int ClipId { get; }

        /// <summary>Gets the animation clip name.</summary>
        public string ClipName { get; }

        /// <summary>Gets the event name.</summary>
        public string EventName { get; }

        /// <summary>Gets the clip frame position that triggered the event.</summary>
        public int Frame { get; }

        /// <summary>Gets the optional audio clip identifier.</summary>
        public int AudioClipId { get; }
    }

    /// <summary>
    ///     Runtime frame-by-frame animation player for scene sprites.
    /// </summary>
    public sealed class SceneAnimationPlayer
    {
        /// <summary>
        /// The scene
        /// </summary>
        private readonly SceneDocument _scene;
        /// <summary>
        /// The animation state
        /// </summary>
        private readonly Dictionary<int, AnimationState> _states = new Dictionary<int, AnimationState>();
        /// <summary>
        /// The scene animation event instance
        /// </summary>
        private readonly List<SceneAnimationEventInstance> _events = new List<SceneAnimationEventInstance>();
        /// <summary>
        /// Scratch list used to prune states whose objects were removed from the scene.
        /// </summary>
        private readonly List<int> _staleStates = new List<int>();

        /// <summary>
        /// The animation state class
        /// </summary>
        private sealed class AnimationState
        {
            /// <summary>
            /// The clip id
            /// </summary>
            public int ClipId;
            /// <summary>
            /// The elapsed
            /// </summary>
            public float Elapsed;
            /// <summary>
            /// The frame position
            /// </summary>
            public int FramePosition;
            /// <summary>
            /// The playing
            /// </summary>
            public bool Playing;
            /// <summary>
            /// The first step
            /// </summary>
            public bool FirstStep;
            /// <summary>
            /// Whether the clip was started explicitly through <see cref="Play(int, int)" /> instead
            /// of auto-playing the object's assigned clip.
            /// </summary>
            public bool ExplicitClip;
        }

        /// <summary>
        ///     Initializes the player and starts clips marked as auto-play.
        /// </summary>
        public SceneAnimationPlayer(SceneDocument scene)
        {
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
            for (int i = 0; i < _scene.Objects.Count; i++)
            {
                SceneObject sceneObject = _scene.Objects[i];
                if (sceneObject == null || !SceneHierarchy.IsActiveInHierarchy(_scene, sceneObject) ||
                    sceneObject.AnimationClipId <= 0 || !sceneObject.AnimationAutoPlay)
                {
                    continue;
                }

                SceneAnimationClip clip = _scene.FindAnimationClip(sceneObject.AnimationClipId);
                if (clip != null && clip.Frames != null && clip.Frames.Count > 0)
                {
                    StartInternal(sceneObject, clip, false);
                }
            }
        }

        /// <summary>
        ///     Gets the events fired during the last step.
        /// </summary>
        public IReadOnlyList<SceneAnimationEventInstance> Events => _events;

        /// <summary>
        ///     Gets the number of currently playing animations.
        /// </summary>
        public int PlayingCount
        {
            get
            {
                int count = 0;
                foreach (KeyValuePair<int, AnimationState> pair in _states)
                {
                    if (pair.Value.Playing && _scene.FindObject(pair.Key) != null)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>
        ///     Starts the clip assigned to an object.
        /// </summary>
        public bool Play(int objectId)
        {
            SceneObject sceneObject = _scene.FindObject(objectId);
            if (sceneObject == null)
            {
                return false;
            }

            return PlayInternal(sceneObject, sceneObject.AnimationClipId, false);
        }

        /// <summary>
        ///     Starts a clip on an object from the beginning. The explicitly started clip keeps
        ///     advancing even when it differs from the object's assigned animation clip.
        /// </summary>
        public bool Play(int objectId, int clipId)
        {
            SceneObject sceneObject = _scene.FindObject(objectId);
            return PlayInternal(sceneObject, clipId, true);
        }

        /// <summary>Starts an internal clip state with explicit or assigned-clip semantics.</summary>
        private bool PlayInternal(SceneObject sceneObject, int clipId, bool explicitClip)
        {
            SceneAnimationClip clip = _scene.FindAnimationClip(clipId);
            if (sceneObject == null || clip == null || clip.Frames == null || clip.Frames.Count == 0)
            {
                return false;
            }

            StartInternal(sceneObject, clip, explicitClip);
            return true;
        }

        /// <summary>
        ///     Stops the animation of an object.
        /// </summary>
        public bool Stop(int objectId)
        {
            if (!_states.TryGetValue(objectId, out AnimationState state))
            {
                return false;
            }

            state.Playing = false;
            return true;
        }

        /// <summary>
        ///     Returns true when the object's animation is currently playing.
        /// </summary>
        public bool IsPlaying(int objectId) => _states.TryGetValue(objectId, out AnimationState state) && state.Playing;

        /// <summary>
        ///     Tries to get the current runtime animation state of an object.
        /// </summary>
        public bool TryGetState(int objectId, out int clipId, out float elapsed, out int framePosition, out bool playing)
        {
            if (_states.TryGetValue(objectId, out AnimationState state))
            {
                clipId = state.ClipId;
                elapsed = state.Elapsed;
                framePosition = state.FramePosition;
                playing = state.Playing;
                return true;
            }

            clipId = 0;
            elapsed = 0f;
            framePosition = 0;
            playing = false;
            return false;
        }

        /// <summary>
        ///     Advances all playing animations and raises frame events.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (float.IsNaN(deltaTime) || deltaTime <= 0f)
            {
                return;
            }

            float dt = EngineMathF.Min(deltaTime, 1f);
            _events.Clear();
            for (int i = 0; i < _scene.Objects.Count; i++)
            {
                SceneObject sceneObject = _scene.Objects[i];
                if (sceneObject == null || !SceneHierarchy.IsActiveInHierarchy(_scene, sceneObject))
                {
                    continue;
                }

                SceneAnimationClip clip;
                if (_states.TryGetValue(sceneObject.Id, out AnimationState state))
                {
                    if (state.ExplicitClip)
                    {
                        clip = state.ClipId > 0 ? _scene.FindAnimationClip(state.ClipId) : null;
                    }
                    else if (sceneObject.AnimationClipId > 0)
                    {
                        if (state.ClipId != sceneObject.AnimationClipId)
                        {
                            if (!sceneObject.AnimationAutoPlay)
                            {
                                continue;
                            }

                            clip = _scene.FindAnimationClip(sceneObject.AnimationClipId);
                            if (clip == null || clip.Frames == null || clip.Frames.Count == 0)
                            {
                                continue;
                            }

                            StartInternal(sceneObject, clip, false);
                            state = _states[sceneObject.Id];
                        }
                        else
                        {
                            clip = _scene.FindAnimationClip(sceneObject.AnimationClipId);
                        }
                    }
                    else
                    {
                        continue;
                    }

                    if (clip == null || clip.Frames == null || clip.Frames.Count == 0)
                    {
                        continue;
                    }
                }
                else
                {
                    if (sceneObject.AnimationClipId <= 0 || !sceneObject.AnimationAutoPlay)
                    {
                        continue;
                    }

                    clip = _scene.FindAnimationClip(sceneObject.AnimationClipId);
                    if (clip == null || clip.Frames == null || clip.Frames.Count == 0)
                    {
                        continue;
                    }

                    StartInternal(sceneObject, clip, false);
                    state = _states[sceneObject.Id];
                }

                if (!state.Playing)
                {
                    continue;
                }

                StepState(sceneObject, clip, state, dt);
            }

            _staleStates.Clear();
            foreach (KeyValuePair<int, AnimationState> pair in _states)
            {
                if (_scene.FindObject(pair.Key) == null)
                {
                    _staleStates.Add(pair.Key);
                }
            }

            for (int i = 0; i < _staleStates.Count; i++)
            {
                _states.Remove(_staleStates[i]);
            }
        }

        /// <summary>
        /// Starts the internal using the specified scene object
        /// </summary>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="clip">The clip</param>
        /// <param name="explicitClip">Whether this state was explicitly started with a clip id</param>
        private void StartInternal(SceneObject sceneObject, SceneAnimationClip clip, bool explicitClip)
        {
            AnimationState state = new AnimationState
            {
                ClipId = clip.Id,
                Elapsed = 0f,
                FramePosition = 0,
                Playing = true,
                FirstStep = true,
                ExplicitClip = explicitClip
            };
            _states[sceneObject.Id] = state;
            sceneObject.SpriteFrame = clip.Frames[0];
        }

        /// <summary>
        /// Steps the state using the specified scene object
        /// </summary>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="clip">The clip</param>
        /// <param name="state">The state</param>
        /// <param name="deltaTime">The delta time</param>
        private void StepState(SceneObject sceneObject, SceneAnimationClip clip, AnimationState state, float deltaTime)
        {
            float speed = sceneObject.AnimationSpeed;
            if (float.IsNaN(speed) || float.IsInfinity(speed))
            {
                speed = 1f;
            }

            if (speed <= 0f)
            {
                return;
            }

            float fps = clip.FramesPerSecond > 0.001f ? clip.FramesPerSecond : 8f;
            int frameCount = clip.Frames.Count;
            float frameDuration = 1f / fps;
            float cycleDuration = frameCount * frameDuration;
            float oldElapsed = state.Elapsed;
            float newElapsed = oldElapsed + deltaTime * speed;
            bool reachedEnd = false;
            if (!clip.Loop && newElapsed >= cycleDuration)
            {
                newElapsed = cycleDuration;
                reachedEnd = true;
            }

            FireEvents(sceneObject.Id, clip, state, oldElapsed, newElapsed, fps, cycleDuration, frameCount);

            state.Elapsed = newElapsed;
            float frameValue = clip.Loop ? newElapsed % cycleDuration : newElapsed;
            int framePosition = (int) EngineMathF.Floor(frameValue * fps + 0.00001f);
            if (framePosition >= frameCount)
            {
                framePosition = frameCount - 1;
            }

            if (framePosition != state.FramePosition)
            {
                state.FramePosition = framePosition;
                sceneObject.SpriteFrame = clip.Frames[framePosition];
            }

            if (reachedEnd)
            {
                state.Playing = false;
            }

            state.FirstStep = false;
        }

        /// <summary>
        /// Fires the events using the specified object id
        /// </summary>
        /// <param name="objectId">The object id</param>
        /// <param name="clip">The clip</param>
        /// <param name="state">The state</param>
        /// <param name="oldElapsed">The old elapsed</param>
        /// <param name="newElapsed">The new elapsed</param>
        /// <param name="fps">The fps</param>
        /// <param name="cycleDuration">The cycle duration</param>
        /// <param name="frameCount">The frame count</param>
        private void FireEvents(int objectId, SceneAnimationClip clip, AnimationState state, float oldElapsed, float newElapsed, float fps, float cycleDuration, int frameCount)
        {
            if (clip.Events == null || clip.Events.Count == 0)
            {
                return;
            }

            for (int i = 0; i < clip.Events.Count; i++)
            {
                SceneAnimationEvent animationEvent = clip.Events[i];
                if (animationEvent == null)
                {
                    continue;
                }

                int frame = EngineMath.Clamp(animationEvent.Frame, 0, frameCount - 1);
                float eventTime = frame / fps;
                if (clip.Loop && cycleDuration > 0.0001f)
                {
                    FireLoopEvent(objectId, clip, state, animationEvent, frame, eventTime, oldElapsed, newElapsed, cycleDuration);
                }
                else if (eventTime >= oldElapsed - 0.0001f && eventTime <= newElapsed + 0.0001f)
                {
                    if (state.FirstStep || eventTime > oldElapsed + 0.00001f)
                    {
                        _events.Add(new SceneAnimationEventInstance(objectId, clip.Id, clip.Name, animationEvent.Name, frame, animationEvent.AudioClipId));
                    }
                }
            }
        }

        /// <summary>
        /// Fires the loop event using the specified object id
        /// </summary>
        /// <param name="objectId">The object id</param>
        /// <param name="clip">The clip</param>
        /// <param name="state">The state</param>
        /// <param name="animationEvent">The animation event</param>
        /// <param name="frame">The frame</param>
        /// <param name="eventTime">The event time</param>
        /// <param name="oldElapsed">The old elapsed</param>
        /// <param name="newElapsed">The new elapsed</param>
        /// <param name="cycleDuration">The cycle duration</param>
        private void FireLoopEvent(int objectId, SceneAnimationClip clip, AnimationState state, SceneAnimationEvent animationEvent, int frame, float eventTime, float oldElapsed, float newElapsed, float cycleDuration)
        {
            long firstOccurrence;
            if (state.FirstStep)
            {
                firstOccurrence = (long) EngineMathF.Floor((oldElapsed - eventTime) / cycleDuration);
                if (firstOccurrence < 0)
                {
                    firstOccurrence = 0;
                }
            }
            else
            {
                firstOccurrence = (long) EngineMathF.Floor((oldElapsed - eventTime) / cycleDuration) + 1;
            }

            for (int guard = 0; guard < 64; guard++)
            {
                double occurrence = eventTime + firstOccurrence * (double) cycleDuration;
                if (occurrence > newElapsed + 0.0001)
                {
                    break;
                }

                if (occurrence >= oldElapsed - 0.0001)
                {
                    _events.Add(new SceneAnimationEventInstance(objectId, clip.Id, clip.Name, animationEvent.Name, frame, animationEvent.AudioClipId));
                }

                firstOccurrence++;
            }
        }
    }
}
