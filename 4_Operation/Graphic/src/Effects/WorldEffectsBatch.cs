//  --------------------------------------------------------------------------
//  File:WorldEffectsBatch.cs
//  Alis.Core.Graphic - per-frame world-space shadow and particle command batch
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Core.Graphic.Effects
{
    /// <summary>
    ///     A soft procedural ground shadow projected from an ellipse in world space. Width and
    ///     height are the full ellipse extents in world units.
    /// </summary>
    public struct ShadowEffect
    {
        /// <summary>Ellipse centre in world coordinates.</summary>
        public Vector2F Position { get; set; }

        /// <summary>Full ellipse width in world units.</summary>
        public float Width { get; set; }

        /// <summary>Full ellipse height in world units.</summary>
        public float Height { get; set; }

        /// <summary>Rotation in degrees around the centre.</summary>
        public float Rotation { get; set; }

        /// <summary>Base shadow color (alpha is multiplied by <see cref="Opacity" />).</summary>
        public Color Color { get; set; }

        /// <summary>Overall opacity in [0, 1].</summary>
        public float Opacity { get; set; }

        /// <summary>Soft edge width in [0, 1]; 1 fades from the center to the rim.</summary>
        public float Softness { get; set; }

        /// <summary>Optional caller sorting depth.</summary>
        public int Depth { get; set; }
    }

    /// <summary>Render-ready snapshot of one particle queued for the effects shader.</summary>
    public struct ParticleEffect
    {
        /// <summary>World position.</summary>
        public Vector2F Position { get; set; }

        /// <summary>Full particle diameter in world units.</summary>
        public float Size { get; set; }

        /// <summary>Width multiplier along the local X axis.</summary>
        public float Stretch { get; set; }

        /// <summary>Rotation in degrees around the centre.</summary>
        public float Rotation { get; set; }

        /// <summary>RGBA color including the current fade alpha.</summary>
        public Color Color { get; set; }

        /// <summary>Procedural silhouette.</summary>
        public ParticleShape Shape { get; set; }

        /// <summary>Per-particle shape variation seed in [0, 1].</summary>
        public float Seed { get; set; }

        /// <summary>Optional caller sorting depth.</summary>
        public int Depth { get; set; }
    }

    /// <summary>
    ///     Collects world-space shadows and particles to be drawn by
    ///     <see cref="WorldEffectsRenderer" /> during the scene pass. Commands are cleared by the
    ///     graphic manager after rendering, mirroring <see cref="Ui.UiBatch" /> for the UI layer.
    /// </summary>
    public sealed class WorldEffectsBatch
    {
        /// <summary>
        /// The shadow effect
        /// </summary>
        private readonly List<ShadowEffect> shadows = new List<ShadowEffect>();
        /// <summary>
        /// The particle effect
        /// </summary>
        private readonly List<ParticleEffect> particles = new List<ParticleEffect>();

        /// <summary>Queued ground shadows.</summary>
        public IReadOnlyList<ShadowEffect> Shadows => shadows;

        /// <summary>Queued particles.</summary>
        public IReadOnlyList<ParticleEffect> Particles => particles;

        /// <summary>Total number of queued commands.</summary>
        public int Count => shadows.Count + particles.Count;

        /// <summary>Queues a soft ground shadow.</summary>
        /// <param name="position">Centre in world coordinates.</param>
        /// <param name="width">Full width in world units.</param>
        /// <param name="height">Full height in world units.</param>
        /// <param name="rotation">Rotation in degrees.</param>
        /// <param name="opacity">Opacity in [0, 1].</param>
        /// <param name="softness">Edge softness in [0, 1].</param>
        /// <param name="color">Base color; black when omitted.</param>
        /// <param name="depth">Optional caller sorting depth.</param>
        public void Shadow(Vector2F position, float width, float height, float rotation = 0f, float opacity = 0.35f,
            float softness = 0.9f, Color? color = null, int depth = 0)
        {
            if (width <= 0f || height <= 0f || opacity <= 0f || float.IsNaN(width) || float.IsNaN(height) ||
                float.IsNaN(opacity) || float.IsNaN(rotation) || float.IsNaN(position.X) || float.IsNaN(position.Y))
            {
                return;
            }

            Color shadowColor = color ?? new Color(0, 0, 0, 255);
            if (shadowColor.A == 0)
            {
                return;
            }

            shadows.Add(new ShadowEffect
            {
                Position = position,
                Width = width,
                Height = height,
                Rotation = rotation,
                Color = shadowColor,
                Opacity = CustomMathF.Clamp(opacity, 0f, 1f),
                Softness = CustomMathF.Clamp(softness, 0f, 1f),
                Depth = depth
            });
        }

        /// <summary>Queues one render-ready particle.</summary>
        /// <param name="particle">Particle snapshot.</param>
        public void Particle(in ParticleEffect particle)
        {
            if (particle.Size <= 0f || particle.Stretch <= 0f || particle.Color.A == 0 ||
                float.IsNaN(particle.Position.X) || float.IsNaN(particle.Position.Y) || float.IsNaN(particle.Size) ||
                float.IsNaN(particle.Stretch) || float.IsNaN(particle.Rotation))
            {
                return;
            }

            particles.Add(particle);
        }

        /// <summary>Queues a snapshot of every live particle in a system.</summary>
        /// <param name="system">Particle system to snapshot.</param>
        /// <returns>Number of queued particles.</returns>
        public int AddParticles(ParticleSystem system)
        {
            if (system == null)
            {
                return 0;
            }

            int before = particles.Count;
            IReadOnlyList<Particle> live = system.Particles;
            for (int i = 0; i < live.Count; i++)
            {
                Particle particle = live[i];
                ParticleEffect effect = new ParticleEffect
                {
                    Position = particle.Position,
                    Size = particle.CurrentSize,
                    Stretch = particle.Stretch,
                    Rotation = particle.Rotation,
                    Color = particle.CurrentColor,
                    Shape = particle.Shape,
                    Seed = particle.Seed,
                    Depth = particle.Depth
                };
                Particle(in effect);
            }

            return particles.Count - before;
        }

        /// <summary>Removes every queued shadow and particle.</summary>
        public void Clear()
        {
            shadows.Clear();
            particles.Clear();
        }
    }
}
