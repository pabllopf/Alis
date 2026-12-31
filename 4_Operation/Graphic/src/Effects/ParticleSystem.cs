//  --------------------------------------------------------------------------
//  File:ParticleSystem.cs
//  Alis.Core.Graphic - deterministic 2D particle simulation for world effects
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Math;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Core.Graphic.Effects
{
    /// <summary>Procedural particle silhouette evaluated by the effects shader.</summary>
    public enum ParticleShape : byte
    {
        /// <summary>Soft round glow used for dust, blood and magic motes.</summary>
        Soft = 0,

        /// <summary>Bright elongated spark with a hot core.</summary>
        Spark = 1,

        /// <summary>Wobbling smoke or fog puff.</summary>
        Smoke = 2,

        /// <summary>Hard shaded shard used for wood, stone and debris.</summary>
        Debris = 3,

        /// <summary>Hollow expanding ring used for shockwaves and auras.</summary>
        Ring = 4
    }

    /// <summary>
    ///     One live particle simulated by <see cref="ParticleSystem" />. Positions and sizes use
    ///     the same world units as the effect batch (one tile in the sample RTS).
    /// </summary>
    public struct Particle
    {
        /// <summary>World position.</summary>
        public Vector2F Position { get; set; }

        /// <summary>Linear velocity in world units per second.</summary>
        public Vector2F Velocity { get; set; }

        /// <summary>Constant acceleration in world units per second squared.</summary>
        public Vector2F Acceleration { get; set; }

        /// <summary>Exponential velocity drag per second (0 disables drag).</summary>
        public float Drag { get; set; }

        /// <summary>Current rotation in degrees.</summary>
        public float Rotation { get; set; }

        /// <summary>Angular velocity in degrees per second.</summary>
        public float AngularVelocity { get; set; }

        /// <summary>Starting diameter in world units.</summary>
        public float SizeStart { get; set; }

        /// <summary>Ending diameter in world units.</summary>
        public float SizeEnd { get; set; }

        /// <summary>Width multiplier along the particle local X axis.</summary>
        public float Stretch { get; set; }

        /// <summary>Remaining lifetime in seconds.</summary>
        public float Life { get; set; }

        /// <summary>Initial lifetime in seconds.</summary>
        public float MaxLife { get; set; }

        /// <summary>Color at spawn.</summary>
        public Color StartColor { get; set; }

        /// <summary>Color at the end of life.</summary>
        public Color EndColor { get; set; }

        /// <summary>Procedural silhouette.</summary>
        public ParticleShape Shape { get; set; }

        /// <summary>Deterministic per-particle random seed in [0, 1] used for shape variation.</summary>
        public float Seed { get; set; }

        /// <summary>Optional caller sorting depth (diagnostics and ordering).</summary>
        public int Depth { get; set; }

        /// <summary>Normalized age in [0, 1] (0 at spawn, 1 at the end of life).</summary>
        public float NormalizedAge => MaxLife <= 0f ? 1f : CustomMathF.Clamp(1f - Life / MaxLife, 0f, 1f);

        /// <summary>Interpolated diameter in world units.</summary>
        public float CurrentSize => SizeStart + (SizeEnd - SizeStart) * NormalizedAge;

        /// <summary>Interpolated RGBA color.</summary>
        public Color CurrentColor => ParticleSystem.LerpColor(StartColor, EndColor, NormalizedAge);
    }

    /// <summary>
    ///     Reusable description of a deterministic particle emission. Min/max pairs are sampled
    ///     uniformly using the owning <see cref="ParticleSystem" /> RNG.
    /// </summary>
    public sealed class ParticleEmitter
    {
        /// <summary>Number of particles emitted per <see cref="ParticleSystem.Emit" /> call.</summary>
        public int Count { get; set; } = 1;

        /// <summary>Emission centre in world units.</summary>
        public Vector2F Position { get; set; }

        /// <summary>Radius of the disc around <see cref="Position" /> where particles spawn.</summary>
        public float SpawnRadius { get; set; }

        /// <summary>Base emission direction in degrees (0 = +X, 90 = +Y).</summary>
        public float DirectionDegrees { get; set; }

        /// <summary>Total cone spread in degrees; 360 emits in every direction.</summary>
        public float SpreadDegrees { get; set; } = 360f;

        /// <summary>Minimum initial speed in world units per second.</summary>
        public float SpeedMin { get; set; }

        /// <summary>Maximum initial speed in world units per second.</summary>
        public float SpeedMax { get; set; }

        /// <summary>Constant acceleration applied to each particle.</summary>
        public Vector2F Acceleration { get; set; }

        /// <summary>Exponential velocity drag per second.</summary>
        public float Drag { get; set; }

        /// <summary>Minimum starting diameter in world units.</summary>
        public float SizeStartMin { get; set; } = 0.15f;

        /// <summary>Maximum starting diameter in world units.</summary>
        public float SizeStartMax { get; set; } = 0.15f;

        /// <summary>Minimum ending diameter in world units.</summary>
        public float SizeEndMin { get; set; } = 0.05f;

        /// <summary>Maximum ending diameter in world units.</summary>
        public float SizeEndMax { get; set; } = 0.05f;

        /// <summary>Width multiplier along the particle local X axis.</summary>
        public float Stretch { get; set; } = 1f;

        /// <summary>Minimum lifetime in seconds.</summary>
        public float LifeMin { get; set; } = 0.5f;

        /// <summary>Maximum lifetime in seconds.</summary>
        public float LifeMax { get; set; } = 0.5f;

        /// <summary>Minimum initial rotation in degrees.</summary>
        public float RotationMin { get; set; }

        /// <summary>Maximum initial rotation in degrees.</summary>
        public float RotationMax { get; set; }

        /// <summary>Minimum angular velocity in degrees per second.</summary>
        public float AngularVelocityMin { get; set; }

        /// <summary>Maximum angular velocity in degrees per second.</summary>
        public float AngularVelocityMax { get; set; }

        /// <summary>Color at spawn.</summary>
        public Color StartColor { get; set; } = new Color(255, 255, 255, 255);

        /// <summary>Color at the end of life.</summary>
        public Color EndColor { get; set; } = new Color(255, 255, 255, 0);

        /// <summary>Procedural silhouette.</summary>
        public ParticleShape Shape { get; set; } = ParticleShape.Soft;

        /// <summary>Optional caller sorting depth.</summary>
        public int Depth { get; set; }
    }

    /// <summary>
    ///     Fixed-capacity deterministic particle simulation. All randomness comes from a local
    ///     xorshift generator so replays and tests produce identical particles without touching the
    ///     simulation state.
    /// </summary>
    public sealed class ParticleSystem
    {
        /// <summary>Default maximum number of live particles.</summary>
        public const int DefaultCapacity = 2048;

        /// <summary>
        /// The particles
        /// </summary>
        private readonly List<Particle> particles;
        /// <summary>
        /// The initial state
        /// </summary>
        private readonly uint initialState;
        /// <summary>
        /// The state
        /// </summary>
        private uint state;

        /// <summary>
        /// The density
        /// </summary>
        private float density = 1f;
        /// <summary>
        /// The size scale
        /// </summary>
        private float sizeScale = 1f;
        /// <summary>
        /// The life scale
        /// </summary>
        private float lifeScale = 1f;
        /// <summary>
        /// The speed scale
        /// </summary>
        private float speedScale = 1f;
        /// <summary>
        /// The opacity scale
        /// </summary>
        private float opacityScale = 1f;

        /// <summary>Creates a particle system with a fixed capacity and deterministic seed.</summary>
        /// <param name="capacity">Maximum number of live particles.</param>
        /// <param name="seed">Non-zero xorshift seed; zero is replaced by the default seed.</param>
        public ParticleSystem(int capacity = DefaultCapacity, uint seed = 0x9E3779B9u)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");
            }

            Capacity = capacity;
            ActiveLimit = capacity;
            Seed = seed == 0u ? 0x9E3779B9u : seed;
            initialState = Seed;
            state = Seed;
            particles = new List<Particle>(Math.Min(capacity, 256));
        }

        /// <summary>Maximum number of live particles.</summary>
        public int Capacity { get; }

        /// <summary>
        ///     Active particle budget in [0, Capacity]. Values are capped by <see cref="Capacity" />;
        ///     zero stops emission without clearing particles already alive.
        /// </summary>
        public int ActiveLimit { get; set; }

        /// <summary>
        ///     Emission multiplier applied to <see cref="ParticleEmitter.Count" />. A value of 1 keeps
        ///     the deterministic stream unchanged; fractional values round stochastically with the
        ///     local RNG so long-run counts follow the requested density.
        /// </summary>
        public float Density
        {
            get => density;
            set => density = NormalizeNonNegative(value, 1f);
        }

        /// <summary>Diameter multiplier applied to every spawned particle (1 = authored size).</summary>
        public float SizeScale
        {
            get => sizeScale;
            set => sizeScale = NormalizeNonNegative(value, 1f);
        }

        /// <summary>Lifetime multiplier applied to every spawned particle (1 = authored lifetime).</summary>
        public float LifeScale
        {
            get => lifeScale;
            set => lifeScale = NormalizeNonNegative(value, 1f);
        }

        /// <summary>Initial velocity multiplier applied to every spawned particle (1 = authored speed).</summary>
        public float SpeedScale
        {
            get => speedScale;
            set => speedScale = NormalizeNonNegative(value, 1f);
        }

        /// <summary>Alpha multiplier applied to start and end particle colors (1 = authored opacity).</summary>
        public float OpacityScale
        {
            get => opacityScale;
            set => opacityScale = NormalizeNonNegative(value, 1f);
        }

        /// <summary>Normalized seed used by the RNG.</summary>
        public uint Seed { get; }

        /// <summary>Current number of live particles.</summary>
        public int Count => particles.Count;

        /// <summary>Live particles in emission order.</summary>
        public IReadOnlyList<Particle> Particles => particles;

        /// <summary>Total particles spawned since construction or the last <see cref="Clear" />.</summary>
        public int EmittedCount { get; private set; }

        /// <summary>Particles discarded because the capacity was full since the last clear.</summary>
        public int DroppedCount { get; private set; }

        /// <summary>Emits one burst using an emitter template.</summary>
        /// <param name="emitter">Emission parameters; <see cref="ParticleEmitter.Count" /> particles are created.</param>
        /// <returns>True when at least one particle was spawned.</returns>
        public bool Emit(ParticleEmitter emitter)
        {
            if (emitter == null)
            {
                throw new ArgumentNullException(nameof(emitter));
            }

            int sourceCount = Math.Max(0, emitter.Count);
            if (sourceCount == 0)
            {
                return false;
            }

            int requested = ResolveRequestedCount(sourceCount);
            if (requested <= 0)
            {
                return false;
            }

            int limit = ResolveActiveLimit();

            bool emitted = false;
            bool fullSpread = emitter.SpreadDegrees >= 359.999f;
            float halfSpread = fullSpread ? 0f : CustomMathF.Max(0f, emitter.SpreadDegrees) * 0.5f;
            float directionDegrees = emitter.DirectionDegrees;
            float minSpeed = emitter.SpeedMin;
            float maxSpeed = emitter.SpeedMax;
            float spawnRadius = CustomMathF.Max(0f, emitter.SpawnRadius);
            Vector2F emitterPosition = emitter.Position;
            Vector2F acceleration = emitter.Acceleration;
            float drag = CustomMathF.Max(0f, emitter.Drag);
            float rotationMin = emitter.RotationMin;
            float rotationMax = emitter.RotationMax;
            float angularVelocityMin = emitter.AngularVelocityMin;
            float angularVelocityMax = emitter.AngularVelocityMax;
            float sizeStartMin = emitter.SizeStartMin;
            float sizeStartMax = emitter.SizeStartMax;
            float sizeEndMin = emitter.SizeEndMin;
            float sizeEndMax = emitter.SizeEndMax;
            float stretch = CustomMathF.Max(0.05f, emitter.Stretch);
            float lifeMin = emitter.LifeMin;
            float lifeMax = emitter.LifeMax;
            Color startColor = ScaleAlpha(emitter.StartColor, opacityScale);
            Color endColor = ScaleAlpha(emitter.EndColor, opacityScale);
            ParticleShape shape = emitter.Shape;
            int depth = emitter.Depth;

            int emitCount;
#if NET8_0_OR_GREATER
            int startCount = particles.Count;
            emitCount = Math.Min(requested, Math.Max(0, limit - startCount));
            if (emitCount <= 0)
            {
                DroppedCount += requested;
                return false;
            }

            particles.EnsureCapacity(startCount + emitCount);
            CollectionsMarshal.SetCount(particles, startCount + emitCount);
            Span<Particle> destination = CollectionsMarshal.AsSpan(particles).Slice(startCount, emitCount);
            if (emitCount < requested)
            {
                DroppedCount += requested - emitCount;
            }
#else
            emitCount = requested;
#endif

            for (int i = 0; i < emitCount; i++)
            {
#if !NET8_0_OR_GREATER
                if (particles.Count >= limit)
                {
                    DroppedCount += requested - i;
                    break;
                }
#endif
                float angleDegrees;
                if (fullSpread)
                {
                    angleDegrees = NextFloat() * 360f;
                }
                else
                {
                    angleDegrees = directionDegrees + (NextFloat() * 2f - 1f) * halfSpread;
                }

                float angle = angleDegrees * (CustomMathF.Pi / 180f);
                float speed = Range(minSpeed, maxSpeed) * speedScale;
                Vector2F velocity = new Vector2F(CustomMathF.Cos(angle) * speed, CustomMathF.Sin(angle) * speed);

                Vector2F position = emitterPosition;
                if (spawnRadius > 0f)
                {
                    float spawnAngle = NextFloat() * CustomMathF.Pi * 2f;
                    float radius = CustomMathF.Sqrt(NextFloat()) * spawnRadius;
                    position += new Vector2F(CustomMathF.Cos(spawnAngle) * radius, CustomMathF.Sin(spawnAngle) * radius);
                }

                float life = CustomMathF.Max(0.0001f, Range(lifeMin, lifeMax) * lifeScale);
                Particle particle = new Particle
                {
                    Position = position,
                    Velocity = velocity,
                    Acceleration = acceleration,
                    Drag = drag,
                    Rotation = Range(rotationMin, rotationMax),
                    AngularVelocity = Range(angularVelocityMin, angularVelocityMax),
                    SizeStart = CustomMathF.Max(0f, Range(sizeStartMin, sizeStartMax) * sizeScale),
                    SizeEnd = CustomMathF.Max(0f, Range(sizeEndMin, sizeEndMax) * sizeScale),
                    Stretch = stretch,
                    Life = life,
                    MaxLife = life,
                    StartColor = startColor,
                    EndColor = endColor,
                    Shape = shape,
                    Seed = NextFloat(),
                    Depth = depth
                };
#if NET8_0_OR_GREATER
                destination[i] = particle;
#else
                particles.Add(particle);
#endif
                EmittedCount++;
                emitted = true;
            }

            return emitted;
        }

        /// <summary>Applies the configured density to a source burst count.</summary>
        private int ResolveRequestedCount(int sourceCount)
        {
            if (density <= 0f)
            {
                return 0;
            }

            if (density == 1f)
            {
                return sourceCount;
            }

            return (int) (sourceCount * density + NextFloat());
        }

        /// <summary>Resolves the active particle capacity limit.</summary>
        private int ResolveActiveLimit()
        {
            int limit = Capacity;
            if (ActiveLimit >= 0 && ActiveLimit < limit)
            {
                limit = ActiveLimit;
            }

            return limit;
        }

        /// <summary>Advances every live particle and removes expired ones.</summary>
        /// <param name="dt">Elapsed time in seconds; non-positive or non-finite values are ignored.</param>
        public void Update(float dt)
        {
            if (dt <= 0f || !IsFinite(dt))
            {
                return;
            }

            int write = 0;
#if NET8_0_OR_GREATER
            Span<Particle> live = CollectionsMarshal.AsSpan(particles);
            int count = live.Length;
            for (int i = 0; i < count; i++)
            {
                ref Particle particle = ref live[i];
                particle.Life -= dt;
                if (particle.Life <= 0f)
                {
                    continue;
                }

                Vector2F velocity = particle.Velocity + particle.Acceleration * dt;
                if (particle.Drag > 0f)
                {
                    velocity = velocity * CustomMathF.Exp(-particle.Drag * dt);
                }

                particle.Velocity = velocity;
                particle.Position = particle.Position + velocity * dt;
                particle.Rotation += particle.AngularVelocity * dt;
                if (write != i)
                {
                    live[write] = particle;
                }

                write++;
            }

            if (write < count)
            {
                particles.RemoveRange(write, count - write);
            }
#else
            for (int i = 0; i < particles.Count; i++)
            {
                Particle particle = particles[i];
                particle.Life -= dt;
                if (particle.Life <= 0f)
                {
                    continue;
                }

                Vector2F velocity = particle.Velocity + particle.Acceleration * dt;
                if (particle.Drag > 0f)
                {
                    velocity = velocity * CustomMathF.Exp(-particle.Drag * dt);
                }

                particle.Velocity = velocity;
                particle.Position = particle.Position + velocity * dt;
                particle.Rotation += particle.AngularVelocity * dt;
                particles[write++] = particle;
            }

            if (write < particles.Count)
            {
                particles.RemoveRange(write, particles.Count - write);
            }
#endif
        }

        /// <summary>
        /// Ises the finite using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <returns>The bool</returns>
        private static bool IsFinite(float dt)
        {
            return !float.IsNaN(dt) && !float.IsInfinity(dt);
        }

        /// <summary>
        /// Normalizes the non negative using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The value</returns>
        private static float NormalizeNonNegative(float value, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
            {
                return fallback;
            }

            return value;
        }

        /// <summary>
        /// Scales the alpha using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        /// <returns>The color</returns>
        private static Color ScaleAlpha(Color color, float scale)
        {
            if (scale == 1f)
            {
                return color;
            }

            int alpha = (int) CustomMathF.Clamp(color.A * scale, 0f, 255f);
            return new Color(color.R, color.G, color.B, alpha);
        }

        /// <summary>Removes every particle and resets the RNG stream to the initial seed.</summary>
        public void Clear()
        {
            particles.Clear();
            state = initialState;
            EmittedCount = 0;
            DroppedCount = 0;
        }

        /// <summary>Interpolates two RGBA colors component-wise.</summary>
        /// <param name="from">Start color.</param>
        /// <param name="to">End color.</param>
        /// <param name="amount">Interpolation factor in [0, 1].</param>
        /// <returns>Interpolated color.</returns>
        internal static Color LerpColor(Color from, Color to, float amount)
        {
            float t = CustomMathF.Clamp(amount, 0f, 1f);
            return new Color(
                CustomMathF.Round(from.R + (to.R - from.R) * t),
                CustomMathF.Round(from.G + (to.G - from.G) * t),
                CustomMathF.Round(from.B + (to.B - from.B) * t),
                CustomMathF.Round(from.A + (to.A - from.A) * t));
        }

        /// <summary>
        /// Ranges the min
        /// </summary>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        private float Range(float min, float max)
        {
            if (max < min)
            {
                (min, max) = (max, min);
            }

            return min + (max - min) * NextFloat();
        }

        /// <summary>
        /// Nexts the float
        /// </summary>
        /// <returns>The float</returns>
        private float NextFloat()
        {
            uint value = state;
            value ^= value << 13;
            value ^= value >> 17;
            value ^= value << 5;
            state = value;
            return (value & 0x00FFFFFFu) / 16777216f;
        }
    }
}
