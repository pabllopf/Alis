using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Playback looping behavior for timelines, flipbooks and state clips.</summary>
    public enum SceneAnimationLoopMode
    {
        /// <summary>
        /// The once scene animation loop mode
        /// </summary>
        Once,
        /// <summary>
        /// The loop scene animation loop mode
        /// </summary>
        Loop,
        /// <summary>
        /// The ping pong scene animation loop mode
        /// </summary>
        PingPong
    }

    /// <summary>Interpolation applied between two animation keys.</summary>
    public enum SceneAnimationInterpolation
    {
        /// <summary>
        /// The step scene animation interpolation
        /// </summary>
        Step,
        /// <summary>
        /// The linear scene animation interpolation
        /// </summary>
        Linear,
        /// <summary>
        /// The cubic scene animation interpolation
        /// </summary>
        Cubic
    }

    /// <summary>Typed scene property animated by a timeline track.</summary>
    public enum SceneAnimationPropertyKind
    {
        /// <summary>
        /// The position scene animation property kind
        /// </summary>
        Position,
        /// <summary>
        /// The rotation scene animation property kind
        /// </summary>
        Rotation,
        /// <summary>
        /// The scale scene animation property kind
        /// </summary>
        Scale,
        /// <summary>
        /// The color scene animation property kind
        /// </summary>
        Color,
        /// <summary>
        /// The sprite frame scene animation property kind
        /// </summary>
        SpriteFrame,
        /// <summary>
        /// The flip scene animation property kind
        /// </summary>
        FlipX,
        /// <summary>
        /// The flip scene animation property kind
        /// </summary>
        FlipY,
        /// <summary>
        /// The active scene animation property kind
        /// </summary>
        Active
    }

    /// <summary>A typed keyframe with scalar/vector payload and optional cubic tangents.</summary>
    public sealed class SceneAnimationKey
    {
        /// <summary>Gets or sets the key time in seconds.</summary>
        public float Time { get; set; }

        /// <summary>Gets or sets the vector payload used by position and scale tracks.</summary>
        public Vector2F VectorValue { get; set; }

        /// <summary>Gets or sets the RGBA payload used by color tracks.</summary>
        public Vector4F ColorValue { get; set; }

        /// <summary>Gets or sets the float payload used by rotation tracks.</summary>
        public float FloatValue { get; set; }

        /// <summary>Gets or sets the integer payload used by sprite frame tracks.</summary>
        public int IntValue { get; set; }

        /// <summary>Gets or sets the boolean payload used by flip/active tracks.</summary>
        public bool BoolValue { get; set; }

        /// <summary>Gets or sets the interpolation from this key to the next key.</summary>
        public SceneAnimationInterpolation Interpolation { get; set; } = SceneAnimationInterpolation.Linear;

        /// <summary>Gets or sets the incoming cubic tangent slope (value units per second).</summary>
        public float TangentIn { get; set; }

        /// <summary>Gets or sets the outgoing cubic tangent slope (value units per second).</summary>
        public float TangentOut { get; set; }

        /// <summary>Creates a copy of the key.</summary>
        public SceneAnimationKey Clone() => new SceneAnimationKey
        {
            Time = Time,
            VectorValue = VectorValue,
            ColorValue = ColorValue,
            FloatValue = FloatValue,
            IntValue = IntValue,
            BoolValue = BoolValue,
            Interpolation = Interpolation,
            TangentIn = TangentIn,
            TangentOut = TangentOut
        };
    }

    /// <summary>A property track with stable target object ID and sorted keys.</summary>
    public sealed class SceneAnimationTrack
    {
        /// <summary>Gets or sets the target scene object identifier.</summary>
        public int ObjectId { get; set; }

        /// <summary>Gets or sets the animated property.</summary>
        public SceneAnimationPropertyKind Property { get; set; }

        /// <summary>Gets the keyframes in time order.</summary>
        public List<SceneAnimationKey> Keys { get; } = new List<SceneAnimationKey>();

        /// <summary>Adds or replaces a key at the same time and keeps keys sorted.</summary>
        public void SetKey(SceneAnimationKey key)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            for (int i = 0; i < Keys.Count; i++)
            {
                if (EngineMathF.Abs(Keys[i].Time - key.Time) < 0.00001f)
                {
                    Keys[i] = key.Clone();
                    return;
                }
            }

            Keys.Add(key.Clone());
            SortKeys();
        }

        /// <summary>Sorts keys by time deterministically.</summary>
        public void SortKeys() => Keys.Sort((a, b) => a.Time.CompareTo(b.Time));

        /// <summary>Evaluates the track at a local timeline time using the declared interpolation mode.</summary>
        public SceneAnimationKey Evaluate(float time)
        {
            if (Keys.Count == 0)
            {
                return null;
            }

            if (time <= Keys[0].Time || Keys.Count == 1)
            {
                return Keys[0].Clone();
            }

            if (time >= Keys[Keys.Count - 1].Time)
            {
                return Keys[Keys.Count - 1].Clone();
            }

            int index = 0;
            for (int i = 0; i < Keys.Count - 1; i++)
            {
                if (time >= Keys[i].Time && time <= Keys[i + 1].Time)
                {
                    index = i;
                    break;
                }
            }

            SceneAnimationKey left = Keys[index];
            SceneAnimationKey right = Keys[index + 1];
            float span = right.Time - left.Time;
            if (span <= 0.000001f)
            {
                return right.Clone();
            }

            float t = EngineMath.Clamp((time - left.Time) / span, 0f, 1f);
            SceneAnimationKey result = left.Clone();
            result.Time = time;
            if (left.Interpolation == SceneAnimationInterpolation.Step ||
                IsDiscrete(Property))
            {
                return result;
            }

            if (left.Interpolation == SceneAnimationInterpolation.Linear)
            {
                result.VectorValue = Lerp(left.VectorValue, right.VectorValue, t);
                result.ColorValue = Lerp(left.ColorValue, right.ColorValue, t);
                result.FloatValue = left.FloatValue + (right.FloatValue - left.FloatValue) * t;
                result.IntValue = t >= 0.5f ? right.IntValue : left.IntValue;
                result.BoolValue = left.BoolValue;
                return result;
            }

            float t2 = t * t;
            float t3 = t2 * t;
            float h00 = 2f * t3 - 3f * t2 + 1f;
            float h10 = t3 - 2f * t2 + t;
            float h01 = -2f * t3 + 3f * t2;
            float h11 = t3 - t2;
            result.VectorValue = new Vector2F(
                Hermite(left.VectorValue.X, right.VectorValue.X, left.TangentOut, right.TangentIn, span, h00, h10, h01, h11),
                Hermite(left.VectorValue.Y, right.VectorValue.Y, left.TangentOut, right.TangentIn, span, h00, h10, h01, h11));
            result.ColorValue = new Vector4F(
                Hermite(left.ColorValue.X, right.ColorValue.X, left.TangentOut, right.TangentIn, span, h00, h10, h01, h11),
                Hermite(left.ColorValue.Y, right.ColorValue.Y, left.TangentOut, right.TangentIn, span, h00, h10, h01, h11),
                Hermite(left.ColorValue.Z, right.ColorValue.Z, left.TangentOut, right.TangentIn, span, h00, h10, h01, h11),
                Hermite(left.ColorValue.W, right.ColorValue.W, left.TangentOut, right.TangentIn, span, h00, h10, h01, h11));
            result.FloatValue = Hermite(left.FloatValue, right.FloatValue, left.TangentOut, right.TangentIn, span,
                h00, h10, h01, h11);
            return result;
        }

        /// <summary>
        /// Ises the discrete using the specified property
        /// </summary>
        /// <param name="property">The property</param>
        /// <returns>The bool</returns>
        private static bool IsDiscrete(SceneAnimationPropertyKind property) =>
            property == SceneAnimationPropertyKind.SpriteFrame || property == SceneAnimationPropertyKind.FlipX ||
            property == SceneAnimationPropertyKind.FlipY || property == SceneAnimationPropertyKind.Active;

        /// <summary>
        /// Lerps the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="t">The </param>
        /// <returns>The vector</returns>
        private static Vector2F Lerp(Vector2F a, Vector2F b, float t) =>
            new Vector2F(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

        /// <summary>
        /// Lerps the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="t">The </param>
        /// <returns>The vector</returns>
        private static Vector4F Lerp(Vector4F a, Vector4F b, float t) =>
            new Vector4F(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t,
                a.W + (b.W - a.W) * t);

        /// <summary>
        /// Hermites the p 0
        /// </summary>
        /// <param name="p0">The </param>
        /// <param name="p1">The </param>
        /// <param name="m0">The </param>
        /// <param name="m1">The </param>
        /// <param name="span">The span</param>
        /// <param name="h00">The 00</param>
        /// <param name="h10">The 10</param>
        /// <param name="h01">The 01</param>
        /// <param name="h11">The 11</param>
        /// <returns>The float</returns>
        private static float Hermite(float p0, float p1, float m0, float m1, float span,
            float h00, float h10, float h01, float h11) =>
            h00 * p0 + h10 * span * m0 + h01 * p1 + h11 * span * m1;
    }

    /// <summary>A typed timeline marker/event payload.</summary>
    public sealed class SceneAnimationTimelineEvent
    {
        /// <summary>Gets or sets the event time in seconds.</summary>
        public float Time { get; set; }

        /// <summary>Gets or sets the stable event name.</summary>
        public string Name { get; set; } = "Event";

        /// <summary>Gets or sets an optional string argument.</summary>
        public string StringParameter { get; set; } = string.Empty;

        /// <summary>Gets or sets an optional float argument.</summary>
        public float FloatParameter { get; set; }

        /// <summary>Gets or sets an optional audio clip identifier.</summary>
        public int AudioClipId { get; set; }

        /// <summary>Creates a copy of the event.</summary>
        public SceneAnimationTimelineEvent Clone() => new SceneAnimationTimelineEvent
        {
            Time = Time,
            Name = Name,
            StringParameter = StringParameter,
            FloatParameter = FloatParameter,
            AudioClipId = AudioClipId
        };
    }

    /// <summary>A property-animated timeline asset with typed tracks, events and loop mode.</summary>
    public sealed class SceneAnimationTimeline
    {
        /// <summary>Gets or sets the timeline identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the display name.</summary>
        public string Name { get; set; } = "Timeline";

        /// <summary>Gets or sets the explicit duration in seconds; zero derives the duration from keys/events.</summary>
        public float Duration { get; set; }

        /// <summary>Gets or sets the looping behavior.</summary>
        public SceneAnimationLoopMode LoopMode { get; set; } = SceneAnimationLoopMode.Once;

        /// <summary>Gets or sets the playback speed multiplier.</summary>
        public float Speed { get; set; } = 1f;

        /// <summary>Gets the property tracks.</summary>
        public List<SceneAnimationTrack> Tracks { get; } = new List<SceneAnimationTrack>();

        /// <summary>Gets the timeline events.</summary>
        public List<SceneAnimationTimelineEvent> Events { get; } = new List<SceneAnimationTimelineEvent>();

        /// <summary>Finds or creates the track for a target object and property.</summary>
        public SceneAnimationTrack GetOrCreateTrack(int objectId, SceneAnimationPropertyKind property)
        {
            for (int i = 0; i < Tracks.Count; i++)
            {
                if (Tracks[i].ObjectId == objectId && Tracks[i].Property == property)
                {
                    return Tracks[i];
                }
            }

            SceneAnimationTrack track = new SceneAnimationTrack { ObjectId = objectId, Property = property };
            Tracks.Add(track);
            return track;
        }

        /// <summary>Gets the effective duration derived from explicit duration or content.</summary>
        public float EffectiveDuration
        {
            get
            {
                if (Duration > 0f && !float.IsNaN(Duration) && !float.IsInfinity(Duration))
                {
                    return EngineMathF.Max(0.001f, Duration);
                }

                float max = 0f;
                for (int i = 0; i < Tracks.Count; i++)
                {
                    SceneAnimationTrack track = Tracks[i];
                    if (track == null || track.Keys == null)
                    {
                        continue;
                    }

                    for (int k = 0; k < track.Keys.Count; k++)
                    {
                        SceneAnimationKey key = track.Keys[k];
                        if (key != null && !float.IsNaN(key.Time) && !float.IsInfinity(key.Time))
                        {
                            max = EngineMathF.Max(max, key.Time);
                        }
                    }
                }

                for (int i = 0; i < Events.Count; i++)
                {
                    SceneAnimationTimelineEvent timelineEvent = Events[i];
                    if (timelineEvent != null && !float.IsNaN(timelineEvent.Time) &&
                        !float.IsInfinity(timelineEvent.Time))
                    {
                        max = EngineMathF.Max(max, timelineEvent.Time);
                    }
                }

                return EngineMathF.Max(0.001f, max);
            }
        }

        /// <summary>Validates sorted unique keys and non-negative event times.</summary>
        public bool Validate(out string error)
        {
            error = string.Empty;
            if (float.IsNaN(Duration) || float.IsInfinity(Duration) || Duration < 0f)
            {
                error = "Timeline duration must be finite and non-negative.";
                return false;
            }

            bool hasContent = Duration > 0f || Events.Count > 0;
            for (int i = 0; i < Tracks.Count && !hasContent; i++)
            {
                SceneAnimationTrack track = Tracks[i];
                if (track != null && track.Keys != null)
                {
                    for (int k = 0; k < track.Keys.Count; k++)
                    {
                        if (track.Keys[k] != null)
                        {
                            hasContent = true;
                            break;
                        }
                    }
                }
            }

            if (!hasContent)
            {
                error = "Timeline duration must be positive or contain keys/events.";
                return false;
            }

            float duration = EffectiveDuration;
            for (int i = 0; i < Tracks.Count; i++)
            {
                SceneAnimationTrack track = Tracks[i];
                if (track == null || track.Keys == null || track.Keys.Count == 0)
                {
                    error = "Timeline track at index " + i + " has no keys.";
                    return false;
                }

                for (int k = 0; k < track.Keys.Count; k++)
                {
                    SceneAnimationKey key = track.Keys[k];
                    if (key == null || float.IsNaN(key.Time) || float.IsInfinity(key.Time))
                    {
                        error = "Timeline track key at index " + k + " has an invalid time.";
                        return false;
                    }

                    if (key.Time < -0.0001f || key.Time > duration + 0.001f)
                    {
                        error = "Track key time " + key.Time + " is outside timeline duration.";
                        return false;
                    }

                    if (k > 0 && key.Time < track.Keys[k - 1].Time - 0.0001f)
                    {
                        error = "Track keys must be sorted by time.";
                        return false;
                    }
                }
            }

            for (int i = 0; i < Events.Count; i++)
            {
                SceneAnimationTimelineEvent timelineEvent = Events[i];
                if (timelineEvent == null || float.IsNaN(timelineEvent.Time) ||
                    float.IsInfinity(timelineEvent.Time) || timelineEvent.Time < -0.0001f ||
                    timelineEvent.Time > duration + 0.001f)
                {
                    error = "Timeline event time is outside timeline duration.";
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>Utility blending helpers for explicit pose mixing.</summary>
    public static class SceneAnimationMixer
    {
        /// <summary>Blends two vectors by weight in 0..1.</summary>
        public static Vector2F Blend(Vector2F from, Vector2F to, float weight)
        {
            float t = EngineMath.Clamp(weight, 0f, 1f);
            return new Vector2F(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t);
        }

        /// <summary>Blends two colors by weight in 0..1.</summary>
        public static Vector4F Blend(Vector4F from, Vector4F to, float weight)
        {
            float t = EngineMath.Clamp(weight, 0f, 1f);
            return new Vector4F(
                from.X + (to.X - from.X) * t,
                from.Y + (to.Y - from.Y) * t,
                from.Z + (to.Z - from.Z) * t,
                from.W + (to.W - from.W) * t);
        }

        /// <summary>Blends two scalar values by weight in 0..1.</summary>
        public static float Blend(float from, float to, float weight)
        {
            float t = EngineMath.Clamp(weight, 0f, 1f);
            return from + (to - from) * t;
        }

        /// <summary>Blends two property tracks at a local time with an explicit weight.</summary>
        public static SceneAnimationKey Blend(SceneAnimationTrack from, SceneAnimationTrack to, float time, float weight)
        {
            if (from == null && to == null)
            {
                return null;
            }

            if (from == null)
            {
                return to.Evaluate(time);
            }

            if (to == null)
            {
                return from.Evaluate(time);
            }

            SceneAnimationKey a = from.Evaluate(time);
            SceneAnimationKey b = to.Evaluate(time);
            float t = EngineMath.Clamp(weight, 0f, 1f);
            SceneAnimationKey result = new SceneAnimationKey
            {
                Time = time,
                VectorValue = Blend(a.VectorValue, b.VectorValue, t),
                ColorValue = Blend(a.ColorValue, b.ColorValue, t),
                FloatValue = Blend(a.FloatValue, b.FloatValue, t),
                IntValue = t >= 0.5f ? b.IntValue : a.IntValue,
                BoolValue = t >= 0.5f ? b.BoolValue : a.BoolValue
            };
            return result;
        }
    }

    /// <summary>One timeline event instance emitted during a playback step.</summary>
    public readonly struct SceneAnimationTimelineEventInstance
    {
        /// <summary>Initializes an event instance.</summary>
        public SceneAnimationTimelineEventInstance(int timelineId, SceneAnimationTimelineEvent source)
        {
            TimelineId = timelineId;
            Event = source;
        }

        /// <summary>Gets the timeline identifier.</summary>
        public int TimelineId { get; }

        /// <summary>Gets the source event payload.</summary>
        public SceneAnimationTimelineEvent Event { get; }

        /// <summary>Gets the event name.</summary>
        public string Name => Event != null ? Event.Name : string.Empty;

        /// <summary>Gets the event time.</summary>
        public float Time => Event != null ? Event.Time : 0f;
    }

    /// <summary>
    ///     Runtime timeline player with multiple weighted layers, retarget maps, loop/ping-pong playback,
    ///     reverse direction, physics-safe transform overrides and interval event emission.
    /// </summary>
    public sealed class SceneAnimationTimelinePlayer
    {
        /// <summary>
        /// The timeline layer class
        /// </summary>
        private sealed class TimelineLayer
        {
            /// <summary>
            /// The layer id
            /// </summary>
            public int LayerId;
            /// <summary>
            /// The timeline
            /// </summary>
            public SceneAnimationTimeline Timeline;
            /// <summary>
            /// The weight
            /// </summary>
            public float Weight = 1f;
            /// <summary>
            /// The reverse
            /// </summary>
            public bool Reverse;
            /// <summary>
            /// The playing
            /// </summary>
            public bool Playing = true;
            /// <summary>
            /// The raw time
            /// </summary>
            public float RawTime;
            /// <summary>
            /// The first step
            /// </summary>
            public bool FirstStep = true;
            /// <summary>
            /// The retarget map
            /// </summary>
            public Dictionary<int, int> RetargetMap;
        }

        /// <summary>
        /// The scene animation timeline
        /// </summary>
        private readonly Dictionary<int, SceneAnimationTimeline> _timelines =
            new Dictionary<int, SceneAnimationTimeline>();
        /// <summary>
        /// The timeline layer
        /// </summary>
        private readonly List<TimelineLayer> _layers = new List<TimelineLayer>();
        /// <summary>
        /// The scene animation timeline event instance
        /// </summary>
        private readonly List<SceneAnimationTimelineEventInstance> _events = new List<SceneAnimationTimelineEventInstance>();
        /// <summary>
        /// The next layer id
        /// </summary>
        private int _nextLayerId = 1;

        /// <summary>Initializes a player optionally bound to a scene.</summary>
        public SceneAnimationTimelinePlayer(SceneDocument scene = null)
        {
            Scene = scene;
        }

        /// <summary>Gets the scene used when <see cref="Step(float)" /> is called without an explicit scene.</summary>
        public SceneDocument Scene { get; set; }

        /// <summary>Gets whether transform tracks may override objects simulated by physics.</summary>
        public bool AllowPhysicsTransformOverride { get; set; }

        /// <summary>Gets the events fired during the last step.</summary>
        public IReadOnlyList<SceneAnimationTimelineEventInstance> Events => _events;

        /// <summary>Gets the number of active layers.</summary>
        public int ActiveLayerCount => _layers.Count;

        /// <summary>Gets the number of tracks evaluated in the last step.</summary>
        public int LastEvaluatedTracks { get; private set; }

        /// <summary>Gets the number of tracks skipped because their target object was missing.</summary>
        public int LastMissingTargets { get; private set; }

        /// <summary>Registers or replaces a timeline asset.</summary>
        public bool Register(SceneAnimationTimeline timeline, out string error)
        {
            error = string.Empty;
            if (timeline == null || timeline.Id <= 0)
            {
                error = "Timeline requires a positive Id.";
                return false;
            }

            if (!timeline.Validate(out error))
            {
                return false;
            }

            _timelines[timeline.Id] = timeline;
            return true;
        }

        /// <summary>Starts a registered timeline layer with a normalized weight.</summary>
        public int Play(int timelineId, float weight = 1f, bool reverse = false,
            IDictionary<int, int> retargetMap = null, float startTime = 0f)
        {
            if (!_timelines.TryGetValue(timelineId, out SceneAnimationTimeline timeline))
            {
                return 0;
            }

            float duration = timeline.EffectiveDuration;
            float start = EngineMath.Clamp(startTime, 0f, duration);
            if (reverse && start <= 0.0001f)
            {
                start = duration;
            }

            TimelineLayer layer = new TimelineLayer
            {
                LayerId = _nextLayerId++,
                Timeline = timeline,
                Weight = EngineMath.Clamp(float.IsNaN(weight) ? 0f : weight, 0f, 1f),
                Reverse = reverse,
                RawTime = start,
                FirstStep = true,
                RetargetMap = retargetMap != null ? new Dictionary<int, int>(retargetMap) : null
            };
            _layers.Add(layer);
            return layer.LayerId;
        }

        /// <summary>Stops a specific layer.</summary>
        public bool StopLayer(int layerId)
        {
            for (int i = 0; i < _layers.Count; i++)
            {
                if (_layers[i].LayerId == layerId)
                {
                    _layers.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Stops all layers associated with a timeline.</summary>
        public int Stop(int timelineId)
        {
            int removed = 0;
            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                if (_layers[i].Timeline.Id == timelineId)
                {
                    _layers.RemoveAt(i);
                    removed++;
                }
            }

            return removed;
        }

        /// <summary>Stops every layer and clears debounced events.</summary>
        public void Clear()
        {
            _layers.Clear();
            _events.Clear();
        }

        /// <summary>Advances all layers using the bound scene.</summary>
        public void Step(float deltaTime) => Step(deltaTime, Scene);

        /// <summary>Advances all layers, applies weighted tracks, skips physics transforms and emits interval events.</summary>
        public void Step(float deltaTime, SceneDocument scene)
        {
            _events.Clear();
            LastEvaluatedTracks = 0;
            LastMissingTargets = 0;
            if (scene == null || float.IsNaN(deltaTime) || deltaTime <= 0f || _layers.Count == 0)
            {
                return;
            }

            float totalWeight = 0f;
            for (int i = 0; i < _layers.Count; i++)
            {
                if (_layers[i].Playing)
                {
                    totalWeight += _layers[i].Weight;
                }
            }

            if (totalWeight <= 0.0001f)
            {
                return;
            }

            Dictionary<(int ObjectId, SceneAnimationPropertyKind Property), PropertyAccumulator> accumulators =
                new Dictionary<(int, SceneAnimationPropertyKind), PropertyAccumulator>();
            for (int l = 0; l < _layers.Count; l++)
            {
                TimelineLayer layer = _layers[l];
                if (!layer.Playing || layer.Weight <= 0.0001f)
                {
                    continue;
                }

                SceneAnimationTimeline timeline = layer.Timeline;
                float duration = timeline.EffectiveDuration;
                float speed = timeline.Speed;
                if (float.IsNaN(speed) || float.IsInfinity(speed))
                {
                    speed = 1f;
                }

                float delta = deltaTime * speed * (layer.Reverse ? -1f : 1f);
                float oldRaw = layer.RawTime;
                float newRaw = oldRaw + delta;
                if (timeline.LoopMode == SceneAnimationLoopMode.Once)
                {
                    newRaw = EngineMath.Clamp(newRaw, 0f, duration);
                }

                EmitEvents(layer, oldRaw, newRaw, timeline.EffectiveDuration);
                layer.RawTime = newRaw;

                float time = MapTime(newRaw, timeline);
                float normalizedWeight = layer.Weight / totalWeight;
                for (int t = 0; t < timeline.Tracks.Count; t++)
                {
                    SceneAnimationTrack track = timeline.Tracks[t];
                    int targetId = track.ObjectId;
                    if (layer.RetargetMap != null && layer.RetargetMap.TryGetValue(track.ObjectId, out int mapped))
                    {
                        targetId = mapped;
                    }

                    SceneObject target = scene.FindObject(targetId);
                    if (target == null)
                    {
                        LastMissingTargets++;
                        continue;
                    }

                    if (!AllowPhysicsTransformOverride && target.PhysicsEnabled &&
                        (track.Property == SceneAnimationPropertyKind.Position ||
                         track.Property == SceneAnimationPropertyKind.Rotation))
                    {
                        continue;
                    }

                    SceneAnimationKey sample = track.Evaluate(time);
                    if (sample == null)
                    {
                        continue;
                    }

                    (int, SceneAnimationPropertyKind) key = (target.Id, track.Property);
                    if (!accumulators.TryGetValue(key, out PropertyAccumulator accumulator))
                    {
                        accumulator = new PropertyAccumulator { Target = target, Property = track.Property };
                        accumulators[key] = accumulator;
                    }

                    accumulator.Add(sample, normalizedWeight);
                    LastEvaluatedTracks++;
                }

                layer.FirstStep = false;
            }

            foreach (PropertyAccumulator accumulator in accumulators.Values)
            {
                accumulator.Apply();
            }
        }

        /// <summary>
        /// The property accumulator class
        /// </summary>
        private sealed class PropertyAccumulator
        {
            /// <summary>
            /// The target
            /// </summary>
            public SceneObject Target;
            /// <summary>
            /// The property
            /// </summary>
            public SceneAnimationPropertyKind Property;
            /// <summary>
            /// The total weight
            /// </summary>
            public float TotalWeight;
            /// <summary>
            /// The vector sum
            /// </summary>
            public Vector2F VectorSum;
            /// <summary>
            /// The color sum
            /// </summary>
            public Vector4F ColorSum;
            /// <summary>
            /// The float sum
            /// </summary>
            public float FloatSum;
            /// <summary>
            /// The int value
            /// </summary>
            public int IntValue;
            /// <summary>
            /// The bool value
            /// </summary>
            public bool BoolValue;
            /// <summary>
            /// The best discrete weight
            /// </summary>
            public float BestDiscreteWeight = -1f;

            /// <summary>
            /// Adds the sample
            /// </summary>
            /// <param name="sample">The sample</param>
            /// <param name="weight">The weight</param>
            public void Add(SceneAnimationKey sample, float weight)
            {
                TotalWeight += weight;
                VectorSum = new Vector2F(VectorSum.X + sample.VectorValue.X * weight,
                    VectorSum.Y + sample.VectorValue.Y * weight);
                ColorSum = new Vector4F(ColorSum.X + sample.ColorValue.X * weight,
                    ColorSum.Y + sample.ColorValue.Y * weight, ColorSum.Z + sample.ColorValue.Z * weight,
                    ColorSum.W + sample.ColorValue.W * weight);
                FloatSum += sample.FloatValue * weight;
                if (weight >= BestDiscreteWeight)
                {
                    BestDiscreteWeight = weight;
                    IntValue = sample.IntValue;
                    BoolValue = sample.BoolValue;
                }
            }

            /// <summary>
            /// Applies this instance
            /// </summary>
            public void Apply()
            {
                if (TotalWeight <= 0.00001f || Target == null)
                {
                    return;
                }

                float inverse = 1f / TotalWeight;
                switch (Property)
                {
                    case SceneAnimationPropertyKind.Position:
                        Target.Position = new Vector2F(VectorSum.X * inverse, VectorSum.Y * inverse);
                        break;
                    case SceneAnimationPropertyKind.Rotation:
                        Target.Rotation = FloatSum * inverse;
                        break;
                    case SceneAnimationPropertyKind.Scale:
                        Target.Scale = new Vector2F(VectorSum.X * inverse, VectorSum.Y * inverse);
                        break;
                    case SceneAnimationPropertyKind.Color:
                        Target.Color = new Vector4F(ColorSum.X * inverse, ColorSum.Y * inverse, ColorSum.Z * inverse,
                            ColorSum.W * inverse);
                        break;
                    case SceneAnimationPropertyKind.SpriteFrame:
                        Target.SpriteFrame = IntValue;
                        break;
                    case SceneAnimationPropertyKind.FlipX:
                        Target.FlipX = BoolValue;
                        break;
                    case SceneAnimationPropertyKind.FlipY:
                        Target.FlipY = BoolValue;
                        break;
                    case SceneAnimationPropertyKind.Active:
                        Target.Active = BoolValue;
                        break;
                }
            }
        }

        /// <summary>
        /// Maps the time using the specified raw time
        /// </summary>
        /// <param name="rawTime">The raw time</param>
        /// <param name="timeline">The timeline</param>
        /// <returns>The float</returns>
        private static float MapTime(float rawTime, SceneAnimationTimeline timeline)
        {
            float duration = timeline.EffectiveDuration;
            switch (timeline.LoopMode)
            {
                case SceneAnimationLoopMode.Loop:
                {
                    float phase = rawTime % duration;
                    if (phase < 0f)
                    {
                        phase += duration;
                    }

                    return phase;
                }
                case SceneAnimationLoopMode.PingPong:
                {
                    float period = duration * 2f;
                    float phase = rawTime % period;
                    if (phase < 0f)
                    {
                        phase += period;
                    }

                    return phase <= duration ? phase : period - phase;
                }
                default:
                    return EngineMath.Clamp(rawTime, 0f, duration);
            }
        }

        /// <summary>
        /// Emits the events using the specified layer
        /// </summary>
        /// <param name="layer">The layer</param>
        /// <param name="oldRaw">The old raw</param>
        /// <param name="newRaw">The new raw</param>
        /// <param name="duration">The duration</param>
        private void EmitEvents(TimelineLayer layer, float oldRaw, float newRaw, float duration)
        {
            SceneAnimationTimeline timeline = layer.Timeline;
            if (timeline.Events.Count == 0 || EngineMathF.Abs(newRaw - oldRaw) < 0.0000001f)
            {
                return;
            }

            SceneAnimationLoopMode mode = timeline.LoopMode;
            if (mode == SceneAnimationLoopMode.Once)
            {
                FireForSegment(layer, oldRaw, newRaw, duration, layer.FirstStep);
                return;
            }

            float step = EngineMathF.Sign(newRaw - oldRaw);
            float position = oldRaw;
            int guard = 0;
            while (guard++ < 256)
            {
                float remaining = newRaw - position;
                if (EngineMathF.Abs(remaining) < 0.000001f)
                {
                    break;
                }

                // Distance to the next loop/ping-pong boundary multiple of duration.
                float nextBoundary;
                if (step > 0f)
                {
                    float multiple = EngineMathF.Floor(position / duration) + 1f;
                    nextBoundary = multiple * duration;
                }
                else
                {
                    float multiple = EngineMathF.Ceiling(position / duration) - 1f;
                    nextBoundary = multiple * duration;
                }

                float segmentEnd = step > 0f
                    ? EngineMathF.Min(newRaw, nextBoundary)
                    : EngineMathF.Max(newRaw, nextBoundary);
                FireForSegment(layer, position, segmentEnd, duration, layer.FirstStep);
                position = segmentEnd;
            }
        }

        /// <summary>
        /// Maps the segment time using the specified raw
        /// </summary>
        /// <param name="raw">The raw</param>
        /// <param name="isStart">The is start</param>
        /// <param name="rawForward">The raw forward</param>
        /// <param name="timeline">The timeline</param>
        /// <returns>The float</returns>
        private static float MapSegmentTime(float raw, bool isStart, bool rawForward,
            SceneAnimationTimeline timeline)
        {
            if (timeline.LoopMode == SceneAnimationLoopMode.Loop && timeline.EffectiveDuration > 0.0001f)
            {
                float duration = timeline.EffectiveDuration;
                float remainder = raw % duration;
                bool atBoundary = EngineMathF.Abs(remainder) < 0.00001f || EngineMathF.Abs(EngineMathF.Abs(remainder) - duration) < 0.00001f;
                if (atBoundary)
                {
                    if (rawForward && !isStart)
                    {
                        return duration;
                    }

                    if (!rawForward && isStart)
                    {
                        return duration;
                    }
                }
            }

            return MapTime(raw, timeline);
        }

        /// <summary>
        /// Fires the for segment using the specified layer
        /// </summary>
        /// <param name="layer">The layer</param>
        /// <param name="rawStart">The raw start</param>
        /// <param name="rawEnd">The raw end</param>
        /// <param name="duration">The duration</param>
        /// <param name="firstStep">The first step</param>
        private void FireForSegment(TimelineLayer layer, float rawStart, float rawEnd, float duration,
            bool firstStep)
        {
            float startTime = MapSegmentTime(rawStart, true, rawEnd > rawStart, layer.Timeline);
            float endTime = MapSegmentTime(rawEnd, false, rawEnd > rawStart, layer.Timeline);
            bool forward = endTime >= startTime;
            List<SceneAnimationTimelineEvent> ordered = new List<SceneAnimationTimelineEvent>(layer.Timeline.Events);
            ordered.Sort((a, b) =>
            {
                int byTime = a.Time.CompareTo(b.Time);
                return forward ? byTime : -byTime;
            });

            for (int i = 0; i < ordered.Count; i++)
            {
                SceneAnimationTimelineEvent evt = ordered[i];
                float t = evt.Time;
                bool hit;
                if (forward)
                {
                    hit = (t > startTime + 0.00001f && t <= endTime + 0.00001f) ||
                          (firstStep && EngineMathF.Abs(startTime) <= 0.0001f && t <= 0.0001f);
                }
                else
                {
                    hit = (t < startTime - 0.00001f && t >= endTime - 0.00001f) ||
                          (firstStep && EngineMathF.Abs(startTime - duration) <= 0.0001f &&
                           EngineMathF.Abs(t - duration) <= 0.0001f);
                }

                if (hit)
                {
                    _events.Add(new SceneAnimationTimelineEventInstance(layer.Timeline.Id, evt.Clone()));
                }
            }
        }
    }

    /// <summary>One variable-duration frame in a flipbook sequence.</summary>
    public readonly struct SceneFlipbookFrame
    {
        /// <summary>Initializes a flipbook frame.</summary>
        public SceneFlipbookFrame(int spriteFrame, float duration)
        {
            SpriteFrame = spriteFrame;
            Duration = duration;
        }

        /// <summary>Gets the sprite sheet frame index.</summary>
        public int SpriteFrame { get; }

        /// <summary>Gets the frame duration in seconds.</summary>
        public float Duration { get; }
    }

    /// <summary>Flipbook evaluator supporting variable frame durations, ping-pong, loop and reverse.</summary>
    public sealed class SceneFlipbook
    {
        /// <summary>Gets the ordered frames.</summary>
        public List<SceneFlipbookFrame> Frames { get; } = new List<SceneFlipbookFrame>();

        /// <summary>Gets or sets the loop mode.</summary>
        public SceneAnimationLoopMode LoopMode { get; set; } = SceneAnimationLoopMode.Loop;

        /// <summary>Gets or sets whether playback is reversed.</summary>
        public bool Reverse { get; set; }

        /// <summary>Gets the total sequence duration.</summary>
        public float Duration
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < Frames.Count; i++)
                {
                    total += EngineMathF.Max(0.0001f, Frames[i].Duration);
                }

                return total;
            }
        }

        /// <summary>Evaluates the sprite frame at a timeline time.</summary>
        public int Evaluate(float time)
        {
            if (Frames.Count == 0)
            {
                return 0;
            }

            float total = Duration;
            float mapped = time;
            if (Reverse)
            {
                mapped = total - mapped;
            }

            if (LoopMode == SceneAnimationLoopMode.Loop)
            {
                mapped %= total;
                if (mapped < 0f)
                {
                    mapped += total;
                }
            }
            else if (LoopMode == SceneAnimationLoopMode.PingPong)
            {
                float period = total * 2f;
                mapped %= period;
                if (mapped < 0f)
                {
                    mapped += period;
                }

                if (mapped > total)
                {
                    mapped = period - mapped;
                }
            }
            else
            {
                mapped = EngineMath.Clamp(mapped, 0f, total);
                if (mapped >= total)
                {
                    mapped = total - 0.00001f;
                }
            }

            float cursor = 0f;
            for (int i = 0; i < Frames.Count - 1; i++)
            {
                cursor += EngineMathF.Max(0.0001f, Frames[i].Duration);
                if (mapped < cursor)
                {
                    return Frames[i].SpriteFrame;
                }
            }

            return Frames[Frames.Count - 1].SpriteFrame;
        }
    }
}
