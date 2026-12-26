using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Effects;

namespace Alis.Core.Engine2D
{
    /// <summary>Emission shape hint for CPU particle effects.</summary>
    public enum SceneVfxShape
    {
        Point,
        Circle,
        Box,
        Edge
    }

    /// <summary>Trigger that activates a nested sub-emitter effect.</summary>
    public enum SceneVfxSubEmitterTrigger
    {
        OnStart,
        OnDeath
    }

    /// <summary>A timed burst of particles.</summary>
    public sealed class SceneVfxBurst
    {
        /// <summary>Gets or sets the burst time within the emitter cycle.</summary>
        public float Time { get; set; }

        /// <summary>Gets or sets the particle count emitted at the burst.</summary>
        public int Count { get; set; } = 10;

        /// <summary>Creates a copy of the burst.</summary>
        public SceneVfxBurst Clone() => new SceneVfxBurst { Time = Time, Count = Count };
    }

    /// <summary>A sub-emitter activated at start or death with a depth guard.</summary>
    public sealed class SceneVfxSubEmitter
    {
        /// <summary>Gets or sets the trigger phase.</summary>
        public SceneVfxSubEmitterTrigger Trigger { get; set; } = SceneVfxSubEmitterTrigger.OnStart;

        /// <summary>Gets or sets the child emitter configuration.</summary>
        public SceneVfxEmitter Emitter { get; set; } = new SceneVfxEmitter();

        /// <summary>Gets or sets the position offset relative to the parent effect.</summary>
        public Vector2F Offset { get; set; }

        /// <summary>Creates a deep copy of the sub-emitter.</summary>
        public SceneVfxSubEmitter Clone() => new SceneVfxSubEmitter
        {
            Trigger = Trigger,
            Emitter = Emitter != null ? Emitter.Clone() : new SceneVfxEmitter(),
            Offset = Offset
        };
    }

    /// <summary>Serializable CPU particle emitter configuration with rate, bursts, loop, delay and budget.</summary>
    public sealed class SceneVfxEmitter
    {
        /// <summary>Gets or sets the display name.</summary>
        public string Name { get; set; } = "VFX";

        /// <summary>Gets or sets the maximum live particles for one instance.</summary>
        public int MaxParticles { get; set; } = 256;

        /// <summary>Gets or sets the emission duration in seconds.</summary>
        public float Duration { get; set; } = 1f;

        /// <summary>Gets or sets whether emission cycles repeat.</summary>
        public bool Loop { get; set; }

        /// <summary>Gets or sets the start delay in seconds.</summary>
        public float StartDelay { get; set; }

        /// <summary>Gets or sets whether the effect is prewarmed by one cycle at spawn.</summary>
        public bool Prewarm { get; set; }

        /// <summary>Gets or sets the continuous emission rate in particles per second.</summary>
        public float Rate { get; set; } = 10f;

        /// <summary>Gets the timed bursts.</summary>
        public List<SceneVfxBurst> Bursts { get; } = new List<SceneVfxBurst>();

        /// <summary>Gets or sets the emission shape hint.</summary>
        public SceneVfxShape Shape { get; set; } = SceneVfxShape.Point;

        /// <summary>Gets or sets the spawn radius for circle/edge/box shapes.</summary>
        public float SpawnRadius { get; set; }

        /// <summary>Gets or sets the base emission direction in degrees.</summary>
        public float DirectionDegrees { get; set; }

        /// <summary>Gets or sets the cone spread in degrees (360 = all directions).</summary>
        public float SpreadDegrees { get; set; } = 360f;

        /// <summary>Gets or sets the minimum initial speed.</summary>
        public float SpeedMin { get; set; }

        /// <summary>Gets or sets the maximum initial speed.</summary>
        public float SpeedMax { get; set; }

        /// <summary>Gets or sets the minimum particle lifetime.</summary>
        public float LifeMin { get; set; } = 0.5f;

        /// <summary>Gets or sets the maximum particle lifetime.</summary>
        public float LifeMax { get; set; } = 0.5f;

        /// <summary>Gets or sets the minimum starting size.</summary>
        public float SizeStartMin { get; set; } = 0.15f;

        /// <summary>Gets or sets the maximum starting size.</summary>
        public float SizeStartMax { get; set; } = 0.15f;

        /// <summary>Gets or sets the minimum ending size.</summary>
        public float SizeEndMin { get; set; } = 0.05f;

        /// <summary>Gets or sets the maximum ending size.</summary>
        public float SizeEndMax { get; set; } = 0.05f;

        /// <summary>Gets or sets the start RGBA color.</summary>
        public Vector4F StartColor { get; set; } = new Vector4F(1f, 1f, 1f, 1f);

        /// <summary>Gets or sets the end RGBA color.</summary>
        public Vector4F EndColor { get; set; } = new Vector4F(1f, 1f, 1f, 0f);

        /// <summary>Gets or sets constant acceleration in world units per second squared.</summary>
        public Vector2F Acceleration { get; set; }

        /// <summary>Gets or sets exponential drag per second.</summary>
        public float Drag { get; set; }

        /// <summary>Gets or sets the width stretch multiplier.</summary>
        public float Stretch { get; set; } = 1f;

        /// <summary>Gets or sets the sorting depth.</summary>
        public int Depth { get; set; }

        /// <summary>Gets or sets the deterministic seed (zero is replaced by the CPU system).</summary>
        public uint Seed { get; set; } = 1u;

        /// <summary>Gets the nested sub-emitters.</summary>
        public List<SceneVfxSubEmitter> SubEmitters { get; } = new List<SceneVfxSubEmitter>();

        /// <summary>Creates a deep copy of the emitter configuration.</summary>
        public SceneVfxEmitter Clone()
        {
            SceneVfxEmitter clone = new SceneVfxEmitter
            {
                Name = Name,
                MaxParticles = MaxParticles,
                Duration = Duration,
                Loop = Loop,
                StartDelay = StartDelay,
                Prewarm = Prewarm,
                Rate = Rate,
                Shape = Shape,
                SpawnRadius = SpawnRadius,
                DirectionDegrees = DirectionDegrees,
                SpreadDegrees = SpreadDegrees,
                SpeedMin = SpeedMin,
                SpeedMax = SpeedMax,
                LifeMin = LifeMin,
                LifeMax = LifeMax,
                SizeStartMin = SizeStartMin,
                SizeStartMax = SizeStartMax,
                SizeEndMin = SizeEndMin,
                SizeEndMax = SizeEndMax,
                StartColor = StartColor,
                EndColor = EndColor,
                Acceleration = Acceleration,
                Drag = Drag,
                Stretch = Stretch,
                Depth = Depth,
                Seed = Seed
            };
            for (int i = 0; i < Bursts.Count; i++)
            {
                clone.Bursts.Add(Bursts[i].Clone());
            }

            for (int i = 0; i < SubEmitters.Count; i++)
            {
                clone.SubEmitters.Add(SubEmitters[i].Clone());
            }

            return clone;
        }
    }

    /// <summary>Live runtime CPU particle effect instance owned by a <see cref="SceneVfxSystem" />.</summary>
    public sealed class SceneVfxEffect
    {
        internal readonly ParticleSystem Particles;
        internal readonly SceneVfxEmitter Config;
        internal float DelayRemaining;
        internal float RateAccumulator;
        internal float CycleTime;
        internal float ActiveElapsed;
        internal int CycleNumber;
        internal bool StartSubEmitted;
        internal bool DeathSubEmitted;

        internal SceneVfxEffect(int id, SceneVfxEmitter config, Vector2F position, uint seed, int depth, int rootId)
        {
            Id = id;
            Config = config;
            Position = position;
            Depth = depth;
            RootId = rootId;
            Particles = new ParticleSystem(EngineMath.Max(1, config.MaxParticles), seed);
            DelayRemaining = EngineMathF.Max(0f, config.StartDelay);
            Playing = true;
        }

        /// <summary>Gets the effect identifier.</summary>
        public int Id { get; }

        /// <summary>Gets the root effect identifier (self for top-level effects).</summary>
        public int RootId { get; }

        /// <summary>Gets the sub-emitter depth (zero for top-level effects).</summary>
        public int Depth { get; }

        /// <summary>Gets the emitter name.</summary>
        public string Name => Config.Name;

        /// <summary>Gets or sets the effect position in world space.</summary>
        public Vector2F Position { get; set; }

        /// <summary>Gets whether the effect is still emitting or cycling.</summary>
        public bool Playing { get; internal set; }

        /// <summary>Gets whether emission has finished (particles may still be alive).</summary>
        public bool EmissionFinished => !Playing;

        /// <summary>Gets the total active time since spawn (zero while start delay remains).</summary>
        public float Elapsed => DelayRemaining > 0f ? 0f : ActiveElapsed;

        /// <summary>Gets the number of live particles.</summary>
        public int ParticleCount => Particles.Count;

        /// <summary>Gets the live particle snapshots.</summary>
        public IReadOnlyList<Particle> LiveParticles => Particles.Particles;

        /// <summary>Gets the total emitted particles.</summary>
        public int EmittedCount => Particles.EmittedCount;

        /// <summary>Gets particles dropped by the local capacity.</summary>
        public int LocalDroppedCount => Particles.DroppedCount;

        /// <summary>Gets the current cycle index (increments on loop wraps).</summary>
        public int CycleIndex => CycleNumber;
    }

    /// <summary>
    ///     Managed CPU VFX runtime wrapping deterministic particle systems with rate accumulation, bursts,
    ///     duration/loop/start-delay/prewarm, global budget, sub-emitters and paint-to-framebuffer support.
    /// </summary>
    public sealed class SceneVfxSystem
    {
        private readonly List<SceneVfxEffect> _effects = new List<SceneVfxEffect>();
        private int _nextEffectId = 1;

        /// <summary>Gets or sets the global live-particle budget across all effects.</summary>
        public int GlobalParticleBudget { get; set; } = 2000;

        /// <summary>Gets or sets the maximum nested sub-emitter depth.</summary>
        public int MaxSubEmitterDepth { get; set; } = 2;

        /// <summary>Gets or sets whether emission is paused globally.</summary>
        public bool Paused { get; set; }

        /// <summary>Gets all tracked effects including finished ones not yet cleared.</summary>
        public IReadOnlyList<SceneVfxEffect> Effects => _effects;

        /// <summary>Gets the number of effects still emitting.</summary>
        public int ActiveEffectCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _effects.Count; i++)
                {
                    if (_effects[i].Playing)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Gets the number of live particles across all effects.</summary>
        public int ActiveParticleCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _effects.Count; i++)
                {
                    count += _effects[i].ParticleCount;
                }

                return count;
            }
        }

        /// <summary>Gets particles discarded because the global budget was exhausted.</summary>
        public int DiscardedByBudget { get; private set; }

        /// <summary>Gets particles discarded because a per-effect capacity was exhausted.</summary>
        public int DiscardedByCapacity { get; private set; }

        /// <summary>Gets particles dropped by per-emitter capacity.</summary>
        public int DroppedByCapacity
        {
            get
            {
                int count = DiscardedByCapacity;
                for (int i = 0; i < _effects.Count; i++)
                {
                    count += _effects[i].LocalDroppedCount;
                }

                return count;
            }
        }

        /// <summary>Gets the number of sub-emitter effects spawned since construction.</summary>
        public int SpawnedSubEmitterCount { get; private set; }

        /// <summary>Spawns a runtime effect from a cloned emitter configuration.</summary>
        public SceneVfxEffect Spawn(SceneVfxEmitter emitter, Vector2F position, uint? seedOverride = null)
        {
            if (emitter == null)
            {
                throw new ArgumentNullException(nameof(emitter));
            }

            SceneVfxEmitter config = emitter.Clone();
            config.MaxParticles = EngineMath.Max(1, config.MaxParticles);
            config.Duration = EngineMathF.Max(0.0001f, config.Duration);
            int id = _nextEffectId++;
            SceneVfxEffect effect = new SceneVfxEffect(id, config, position, seedOverride ?? config.Seed, 0, id);
            _effects.Add(effect);
            if (config.Prewarm)
            {
                Prewarm(effect);
            }

            if (!effect.StartSubEmitted)
            {
                effect.StartSubEmitted = true;
                EmitSubEmitters(effect, SceneVfxSubEmitterTrigger.OnStart);
            }

            return effect;
        }

        /// <summary>Removes all effects and resets diagnostics.</summary>
        public void Clear()
        {
            _effects.Clear();
            DiscardedByBudget = 0;
            DiscardedByCapacity = 0;
            SpawnedSubEmitterCount = 0;
            _nextEffectId = 1;
        }

        /// <summary>Pauses or resumes an individual effect.</summary>
        public bool SetPaused(SceneVfxEffect effect, bool paused)
        {
            if (effect == null)
            {
                return false;
            }

            effect.Playing = !paused && (effect.Config.Loop || effect.ActiveElapsed < effect.Config.Duration);
            return true;
        }

        /// <summary>Resets an effect to its initial state, seed and position.</summary>
        public bool Restart(SceneVfxEffect effect, Vector2F position)
        {
            if (effect == null)
            {
                return false;
            }

            effect.Position = position;
            effect.Particles.Clear();
            effect.DelayRemaining = EngineMathF.Max(0f, effect.Config.StartDelay);
            effect.RateAccumulator = 0f;
            effect.CycleTime = 0f;
            effect.ActiveElapsed = 0f;
            effect.CycleNumber = 0;
            effect.StartSubEmitted = false;
            effect.DeathSubEmitted = false;
            effect.Playing = true;
            if (effect.Config.Prewarm)
            {
                Prewarm(effect);
            }

            if (!effect.StartSubEmitted)
            {
                effect.StartSubEmitted = true;
                EmitSubEmitters(effect, SceneVfxSubEmitterTrigger.OnStart);
            }

            return true;
        }

        /// <summary>Advances all active effects, emission and existing particles.</summary>
        public void Update(float deltaTime)
        {
            if (Paused || float.IsNaN(deltaTime) || deltaTime <= 0f || float.IsInfinity(deltaTime))
            {
                if (!Paused && (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0f))
                {
                    EngineDiagnostics.Warning("Vfx", "VFX_INVALID_DELTA", "Invalid VFX delta ignored.");
                }

                return;
            }

            float dt = EngineMathF.Min(deltaTime, 1f);
            List<SceneVfxEffect> snapshot = new List<SceneVfxEffect>(_effects);
            for (int i = 0; i < snapshot.Count; i++)
            {
                SceneVfxEffect effect = snapshot[i];
                float remaining = dt;
                if (effect.DelayRemaining > 0f)
                {
                    float consumed = EngineMathF.Min(remaining, effect.DelayRemaining);
                    effect.DelayRemaining -= consumed;
                    remaining -= consumed;
                    if (effect.DelayRemaining > 0.00001f || remaining <= 0.00001f)
                    {
                        continue;
                    }
                }

                if (effect.Playing)
                {
                    AdvanceEmission(effect, remaining);
                }

                effect.Particles.Update(remaining);
            }
        }

        /// <summary>Draws particles as simple colored circles into a managed software framebuffer.</summary>
        public int DrawToSoftware(SoftwareFramebuffer framebuffer, Vector2F cameraCenter, float zoom)
        {
            if (framebuffer == null)
            {
                throw new ArgumentNullException(nameof(framebuffer));
            }

            int drawn = 0;
            float safeZoom = EngineMathF.Max(0.0001f, zoom);
            for (int e = 0; e < _effects.Count; e++)
            {
                SceneVfxEffect effect = _effects[e];
                for (int i = 0; i < effect.Particles.Particles.Count; i++)
                {
                    Particle particle = effect.Particles.Particles[i];
                    float screenX = framebuffer.Width * 0.5f + (particle.Position.X - cameraCenter.X) * safeZoom;
                    float screenY = framebuffer.Height * 0.5f + (particle.Position.Y - cameraCenter.Y) * safeZoom;
                    float radius = EngineMathF.Max(0.5f, particle.CurrentSize * safeZoom * 0.5f * EngineMathF.Max(0.05f, particle.Stretch));
                    Color color = particle.CurrentColor;
                    Vector4F normalized = new Vector4F(color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f);
                    framebuffer.FillCircle(screenX, screenY, radius, normalized);
                    drawn++;
                }
            }

            return drawn;
        }

        private void AdvanceEmission(SceneVfxEffect effect, float dt)
        {
            SceneVfxEmitter config = effect.Config;
            float duration = config.Duration;
            float remaining = dt;
            int guard = 0;
            while (remaining > 0.000001f && effect.Playing && guard++ < 64)
            {
                float step;
                if (config.Loop)
                {
                    step = EngineMathF.Min(remaining, EngineMathF.Max(0.000001f, duration - effect.CycleTime));
                }
                else
                {
                    step = EngineMathF.Min(remaining, EngineMathF.Max(0f, duration - effect.CycleTime));
                }

                float oldTime = effect.CycleTime;
                float newTime = oldTime + step;
                EmitInterval(effect, oldTime, newTime, effect.CycleNumber == 0 && oldTime <= 0.00001f);
                effect.CycleTime = newTime;
                effect.ActiveElapsed += step;
                remaining -= step;

                if (newTime >= duration - 0.00001f)
                {
                    if (config.Loop)
                    {
                        effect.CycleTime = 0f;
                        effect.CycleNumber++;
                    }
                    else
                    {
                        effect.Playing = false;
                        if (!effect.DeathSubEmitted)
                        {
                            effect.DeathSubEmitted = true;
                            EmitSubEmitters(effect, SceneVfxSubEmitterTrigger.OnDeath);
                        }

                        break;
                    }
                }

                if (step <= 0.000001f && !config.Loop)
                {
                    break;
                }
            }
        }

        private void EmitInterval(SceneVfxEffect effect, float oldTime, float newTime, bool firstCycle)
        {
            SceneVfxEmitter config = effect.Config;
            float span = newTime - oldTime;
            if (span <= 0f)
            {
                return;
            }

            if (config.Rate > 0f)
            {
                effect.RateAccumulator += config.Rate * span;
                int count = (int)EngineMathF.Floor(effect.RateAccumulator + 0.00001f);
                if (count > 0)
                {
                    effect.RateAccumulator -= count;
                    Emit(effect, count);
                }
            }

            for (int i = 0; i < config.Bursts.Count; i++)
            {
                SceneVfxBurst burst = config.Bursts[i];
                bool hit = firstCycle
                    ? burst.Time >= -0.00001f && burst.Time < newTime + 0.00001f
                    : burst.Time >= oldTime - 0.00001f && burst.Time < newTime - 0.00001f;
                if (burst.Time >= oldTime - 0.00001f && burst.Time <= newTime + 0.00001f &&
                    (burst.Time > oldTime + 0.00001f || firstCycle || oldTime <= 0.00001f))
                {
                    hit = true;
                }
                else if (!hit && burst.Time >= oldTime - 0.00001f && burst.Time < newTime - 0.00001f)
                {
                    hit = true;
                }

                if (hit && burst.Count > 0)
                {
                    Emit(effect, burst.Count);
                }
            }
        }

        private void Emit(SceneVfxEffect effect, int requested)
        {
            if (requested <= 0)
            {
                return;
            }

            SceneVfxEmitter config = effect.Config;
            int remainingBudget = EngineMath.Max(0, GlobalParticleBudget - ActiveParticleCount);
            int capacityRemaining = EngineMath.Max(0, config.MaxParticles - effect.ParticleCount);
            int capacityAllowed = EngineMath.Min(requested, capacityRemaining);
            if (capacityAllowed < requested)
            {
                DiscardedByCapacity += requested - capacityAllowed;
            }

            int allowed = EngineMath.Min(capacityAllowed, remainingBudget);
            if (allowed < capacityAllowed)
            {
                DiscardedByBudget += capacityAllowed - allowed;
            }

            if (allowed <= 0)
            {
                return;
            }

            ParticleEmitter emitter = new ParticleEmitter
            {
                Count = allowed,
                Position = effect.Position,
                SpawnRadius = config.Shape == SceneVfxShape.Point ? 0f : EngineMathF.Max(0f, config.SpawnRadius),
                DirectionDegrees = config.DirectionDegrees,
                SpreadDegrees = config.SpreadDegrees,
                SpeedMin = config.SpeedMin,
                SpeedMax = config.SpeedMax,
                LifeMin = config.LifeMin,
                LifeMax = config.LifeMax,
                SizeStartMin = config.SizeStartMin,
                SizeStartMax = config.SizeStartMax,
                SizeEndMin = config.SizeEndMin,
                SizeEndMax = config.SizeEndMax,
                StartColor = ToColor(config.StartColor),
                EndColor = ToColor(config.EndColor),
                Acceleration = config.Acceleration,
                Drag = config.Drag,
                Stretch = EngineMathF.Max(0.05f, config.Stretch),
                Shape = ParticleShape.Soft,
                Depth = config.Depth
            };
            effect.Particles.Emit(emitter);
        }

        private void Prewarm(SceneVfxEffect effect)
        {
            effect.DelayRemaining = 0f;
            float duration = effect.Config.Duration;
            int steps = EngineMath.Clamp((int)EngineMathF.Ceiling(duration * 30f), 1, 120);
            float dt = duration / steps;
            for (int i = 0; i < steps && effect.Playing; i++)
            {
                AdvanceEmission(effect, dt);
                effect.Particles.Update(dt);
            }
        }

        private void EmitSubEmitters(SceneVfxEffect parent, SceneVfxSubEmitterTrigger trigger)
        {
            if (parent.Depth >= EngineMath.Max(0, MaxSubEmitterDepth))
            {
                return;
            }

            for (int i = 0; i < parent.Config.SubEmitters.Count; i++)
            {
                SceneVfxSubEmitter sub = parent.Config.SubEmitters[i];
                if (sub == null || sub.Trigger != trigger || sub.Emitter == null)
                {
                    continue;
                }

                if (_effects.Count >= 256)
                {
                    return;
                }

                int depth = parent.Depth + 1;
                SceneVfxEmitter childConfig = sub.Emitter.Clone();
                childConfig.MaxParticles = EngineMath.Max(1, childConfig.MaxParticles);
                childConfig.Duration = EngineMathF.Max(0.0001f, childConfig.Duration);
                int id = _nextEffectId++;
                SceneVfxEffect child = new SceneVfxEffect(id, childConfig,
                    new Vector2F(parent.Position.X + sub.Offset.X, parent.Position.Y + sub.Offset.Y),
                    childConfig.Seed, depth, parent.RootId);
                _effects.Add(child);
                SpawnedSubEmitterCount++;
                if (!child.StartSubEmitted)
                {
                    child.StartSubEmitted = true;
                    EmitSubEmitters(child, SceneVfxSubEmitterTrigger.OnStart);
                }
            }
        }

        private static Color ToColor(Vector4F color)
        {
            return new Color(ToByte(color.X), ToByte(color.Y), ToByte(color.Z), ToByte(color.W));
        }

        private static byte ToByte(float value)
        {
            float clamped = float.IsNaN(value) ? 0f : EngineMath.Clamp(value, 0f, 1f);
            return (byte)EngineMath.Round(clamped * 255f);
        }
    }

    /// <summary>One sample in a trail history.</summary>
    public readonly struct SceneTrailPoint
    {
        /// <summary>Initializes a trail sample.</summary>
        public SceneTrailPoint(Vector2F position, float age)
        {
            Position = position;
            Age = age;
        }

        /// <summary>Gets the sampled world position.</summary>
        public Vector2F Position { get; }

        /// <summary>Gets the sample age in seconds.</summary>
        public float Age { get; }
    }

    /// <summary>CPU trail/ribbon history with distance or time sampling and teleport break.</summary>
    public sealed class SceneTrail
    {
        private readonly List<Vector2F> _positions = new List<Vector2F>();
        private readonly List<float> _ages = new List<float>();

        /// <summary>Gets or sets the maximum number of samples.</summary>
        public int MaxPoints { get; set; } = 32;

        /// <summary>Gets or sets the maximum sample lifetime in seconds.</summary>
        public float MaxAge { get; set; } = 0.5f;

        /// <summary>Gets or sets the minimum distance between samples.</summary>
        public float MinDistance { get; set; } = 0.5f;

        /// <summary>Gets or sets the distance that triggers a teleport/reset break.</summary>
        public float TeleportDistance { get; set; } = 250f;

        /// <summary>Gets or sets the ribbon width.</summary>
        public float Width { get; set; } = 8f;

        /// <summary>Gets or sets the start RGBA color.</summary>
        public Vector4F StartColor { get; set; } = new Vector4F(1f, 1f, 1f, 1f);

        /// <summary>Gets or sets the end RGBA color.</summary>
        public Vector4F EndColor { get; set; } = new Vector4F(1f, 1f, 1f, 0f);

        /// <summary>Gets the number of stored samples.</summary>
        public int Count => _positions.Count;

        /// <summary>Gets the number of times the trail was reset by teleport or explicit reset.</summary>
        public int ResetCount { get; private set; }

        /// <summary>Adds a world position sample; a teleport distance starts a fresh segment.</summary>
        public bool AddPoint(Vector2F position)
        {
            MaxPoints = EngineMath.Max(1, MaxPoints);
            if (_positions.Count > 0)
            {
                Vector2F last = _positions[_positions.Count - 1];
                float dx = position.X - last.X;
                float dy = position.Y - last.Y;
                float distance = EngineMathF.Sqrt(dx * dx + dy * dy);
                if (distance > EngineMathF.Max(0.0001f, TeleportDistance))
                {
                    Reset(true);
                    _positions.Add(position);
                    _ages.Add(0f);
                    return true;
                }

                if (distance < EngineMathF.Max(0f, MinDistance))
                {
                    return false;
                }
            }

            _positions.Add(position);
            _ages.Add(0f);
            while (_positions.Count > MaxPoints)
            {
                _positions.RemoveAt(0);
                _ages.RemoveAt(0);
            }

            return true;
        }

        /// <summary>Advances sample ages and removes expired points.</summary>
        public void Update(float deltaTime)
        {
            if (float.IsNaN(deltaTime) || deltaTime <= 0f)
            {
                return;
            }

            for (int i = 0; i < _ages.Count; i++)
            {
                _ages[i] += deltaTime;
            }

            while (_positions.Count > 0 && _ages[0] > EngineMathF.Max(0.0001f, MaxAge))
            {
                _positions.RemoveAt(0);
                _ages.RemoveAt(0);
            }
        }

        /// <summary>Clears the history so no segment connects across a teleport or pool recycle.</summary>
        public void Reset(bool countAsReset = true)
        {
            _positions.Clear();
            _ages.Clear();
            if (countAsReset)
            {
                ResetCount++;
            }
        }

        /// <summary>Gets the interpolation color for a normalized age in 0..1.</summary>
        public Vector4F GetColor(float normalizedAge)
        {
            float t = EngineMath.Clamp(normalizedAge, 0f, 1f);
            return new Vector4F(
                StartColor.X + (EndColor.X - StartColor.X) * t,
                StartColor.Y + (EndColor.Y - StartColor.Y) * t,
                StartColor.Z + (EndColor.Z - StartColor.Z) * t,
                StartColor.W + (EndColor.W - StartColor.W) * t);
        }

        /// <summary>Copies the current trail samples in oldest-to-newest order.</summary>
        public void CopyPoints(List<SceneTrailPoint> destination)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            destination.Clear();
            for (int i = 0; i < _positions.Count; i++)
            {
                destination.Add(new SceneTrailPoint(_positions[i], _ages[i]));
            }
        }
    }
}
