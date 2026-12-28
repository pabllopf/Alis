using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for CPU VFX bursts, fractional rates, looping, prewarm, budgets, trails, subemitters and software drawing.</summary>
    public class SceneVfxTests
    {
        /// <summary>
        /// Tests that burst respects max count and deterministic seed
        /// </summary>
        [Fact]
        public void Burst_RespectsMaxCountAndDeterministicSeed()
        {
            SceneVfxEmitter emitter = new SceneVfxEmitter
            {
                MaxParticles = 50,
                Duration = 1f,
                Rate = 0f,
                LifeMin = 0.5f,
                LifeMax = 0.5f,
                Seed = 42
            };
            emitter.Bursts.Add(new SceneVfxBurst { Time = 0f, Count = 50 });
            SceneVfxSystem system = new SceneVfxSystem();
            SceneVfxEffect effect = system.Spawn(emitter, new Vector2F(10f, 20f));
            Assert.Equal(0, effect.ParticleCount);
            system.Update(0.01f);
            Assert.Equal(50, effect.ParticleCount);
            Assert.Equal(50, effect.EmittedCount);
            Assert.Equal(1, system.ActiveEffectCount);

            // Same seed with identical updates yields identical first particle positions.
            SceneVfxSystem twin = new SceneVfxSystem();
            SceneVfxEffect twinEffect = twin.Spawn(emitter, new Vector2F(10f, 20f));
            system.Update(0.1f);
            twin.Update(0.01f);
            twin.Update(0.1f); // same total time but split; emission timing at burst 0 yields same particle count and state
            Assert.Equal(effect.ParticleCount, twinEffect.ParticleCount);
            if (effect.ParticleCount > 0)
            {
                Assert.Equal(effect.LiveParticles[0].Position, twinEffect.LiveParticles[0].Position);
            }

            // Capacity clamp reports dropped counts and never exceeds MaxParticles.
            SceneVfxEmitter small = emitter.Clone();
            small.MaxParticles = 20;
            SceneVfxEffect limited = new SceneVfxSystem().Spawn(small, new Vector2F(0f, 0f));
            SceneVfxSystem system2 = new SceneVfxSystem();
            SceneVfxEffect limited2 = system2.Spawn(small, new Vector2F(0f, 0f));
            system2.Update(0.01f);
            Assert.Equal(20, limited2.ParticleCount);
            Assert.True(system2.DroppedByCapacity >= 30);
            _ = limited;
        }

        /// <summary>
        /// Tests that fractional rate delay loop pause and prewarm
        /// </summary>
        [Fact]
        public void FractionalRateDelayLoopPauseAndPrewarm()
        {
            SceneVfxEmitter emitter = new SceneVfxEmitter
            {
                MaxParticles = 100,
                Duration = 1f,
                Rate = 2.5f,
                LifeMin = 10f,
                LifeMax = 10f,
                StartDelay = 0f,
                Loop = false
            };
            SceneVfxSystem system = new SceneVfxSystem();
            SceneVfxEffect effect = system.Spawn(emitter, default);
            for (int i = 0; i < 3; i++)
            {
                system.Update(0.1f);
            }

            Assert.Equal(0, effect.EmittedCount);
            system.Update(0.1f);
            Assert.Equal(1, effect.EmittedCount);
            for (int i = 0; i < 5; i++)
            {
                system.Update(0.1f);
            }

            Assert.Equal(2, effect.EmittedCount);
            Assert.False(effect.EmissionFinished);
            system.Update(1f); // once duration finishes, emission stops but particles remain alive
            Assert.True(effect.EmissionFinished);
            int emitted = effect.EmittedCount;
            system.Update(0.5f);
            Assert.Equal(emitted, effect.EmittedCount);
            Assert.True(effect.ParticleCount > 0);

            // Start delay and looping cycles.
            SceneVfxEmitter delayed = new SceneVfxEmitter
            {
                MaxParticles = 200,
                Duration = 0.5f,
                Loop = true,
                StartDelay = 0.2f,
                Rate = 10f,
                LifeMin = 10f,
                LifeMax = 10f
            };
            SceneVfxSystem delaySystem = new SceneVfxSystem();
            SceneVfxEffect delayedEffect = delaySystem.Spawn(delayed, default);
            delaySystem.Update(0.15f);
            Assert.Equal(0, delayedEffect.ParticleCount);
            delaySystem.Update(0.05f);
            Assert.Equal(0, delayedEffect.ParticleCount);
            delaySystem.Update(0.1f);
            Assert.Equal(1, delayedEffect.EmittedCount);
            delaySystem.Update(0.45f); // crosses the 0.5s cycle boundary
            Assert.True(delayedEffect.CycleIndex >= 1);
            Assert.True(delayedEffect.ParticleCount > 1);
            Assert.True(delayedEffect.Playing);

            // Pause stops all progression.
            system.Paused = true;
            int countBefore = effect.ParticleCount;
            system.Update(0.5f);
            Assert.Equal(countBefore, effect.ParticleCount);
            system.Paused = false;

            // Prewarm emits a cycle at spawn.
            SceneVfxEmitter prewarm = new SceneVfxEmitter
            {
                MaxParticles = 200,
                Duration = 0.5f,
                Rate = 10f,
                LifeMin = 10f,
                LifeMax = 10f,
                Prewarm = true
            };
            SceneVfxEffect warmed = new SceneVfxSystem().Spawn(prewarm, default);
            Assert.True(warmed.ParticleCount >= 4);
            Assert.True(warmed.EmittedCount >= 4);
        }

        /// <summary>
        /// Tests that global budget and sub emitter depth are bounded
        /// </summary>
        [Fact]
        public void GlobalBudgetAndSubEmitterDepth_AreBounded()
        {
            SceneVfxEmitter emitter = new SceneVfxEmitter { MaxParticles = 100, Duration = 1f, Rate = 0f, LifeMin = 10f, LifeMax = 10f };
            emitter.Bursts.Add(new SceneVfxBurst { Time = 0f, Count = 15 });
            SceneVfxSystem system = new SceneVfxSystem { GlobalParticleBudget = 20 };
            system.Spawn(emitter, default);
            system.Spawn(emitter, default);
            system.Update(0.01f);
            Assert.Equal(20, system.ActiveParticleCount);
            Assert.Equal(10, system.DiscardedByBudget);
            Assert.Equal(20, system.ActiveParticleCount); // never exceed global budget

            // Sub-emitter chain stops at MaxSubEmitterDepth (2) and never recurses infinitely.
            SceneVfxEmitter leaf = new SceneVfxEmitter { MaxParticles = 10, Duration = 0.1f, Rate = 10f, LifeMin = 10f, LifeMax = 10f };
            SceneVfxEmitter middle = new SceneVfxEmitter { MaxParticles = 10, Duration = 0.1f, Rate = 10f, LifeMin = 10f, LifeMax = 10f };
            middle.SubEmitters.Add(new SceneVfxSubEmitter
            {
                Trigger = SceneVfxSubEmitterTrigger.OnStart, Emitter = leaf, Offset = new Vector2F(5f, 0f)
            });
            SceneVfxEmitter chain = new SceneVfxEmitter { MaxParticles = 10, Duration = 0.1f, Rate = 10f, LifeMin = 10f, LifeMax = 10f };
            chain.SubEmitters.Add(new SceneVfxSubEmitter
            {
                Trigger = SceneVfxSubEmitterTrigger.OnStart, Emitter = middle, Offset = new Vector2F(5f, 0f)
            });
            SceneVfxSystem chainSystem = new SceneVfxSystem { MaxSubEmitterDepth = 2 };
            chainSystem.Spawn(chain, default);
            Assert.Equal(2, chainSystem.SpawnedSubEmitterCount);
            Assert.Equal(3, chainSystem.Effects.Count);

            // OnDeath sub-emitter fires once after duration ends.
            SceneVfxEmitter parent = new SceneVfxEmitter { MaxParticles = 10, Duration = 0.1f, Rate = 0f, LifeMin = 0.1f, LifeMax = 0.1f };
            SceneVfxEmitter child = new SceneVfxEmitter { MaxParticles = 10, Duration = 1f, Rate = 5f, LifeMin = 1f, LifeMax = 1f };
            parent.SubEmitters.Add(new SceneVfxSubEmitter { Trigger = SceneVfxSubEmitterTrigger.OnDeath, Emitter = child });
            SceneVfxSystem deathSystem = new SceneVfxSystem();
            SceneVfxEffect parentEffect = deathSystem.Spawn(parent, default);
            deathSystem.Update(0.2f);
            Assert.False(parentEffect.Playing);
            Assert.Equal(1, deathSystem.SpawnedSubEmitterCount);
            deathSystem.Update(0.2f);
            Assert.Equal(1, deathSystem.SpawnedSubEmitterCount);
            Assert.True(deathSystem.Effects[1].ParticleCount > 0);
        }

        /// <summary>
        /// Tests that trail resets on teleport ages and paints to software framebuffer
        /// </summary>
        [Fact]
        public void Trail_ResetsOnTeleportAgesAndPaintsToSoftwareFramebuffer()
        {
            SceneTrail trail = new SceneTrail { MaxPoints = 4, MaxAge = 0.5f, MinDistance = 1f, TeleportDistance = 50f };
            Assert.True(trail.AddPoint(new Vector2F(0f, 0f)));
            Assert.False(trail.AddPoint(new Vector2F(0.5f, 0f)));
            Assert.True(trail.AddPoint(new Vector2F(2f, 0f)));
            Assert.True(trail.AddPoint(new Vector2F(4f, 0f)));
            Assert.True(trail.AddPoint(new Vector2F(6f, 0f)));
            Assert.True(trail.AddPoint(new Vector2F(8f, 0f)));
            Assert.Equal(4, trail.Count);

            // Teleport breaks the ribbon rather than connecting across the jump.
            Assert.True(trail.AddPoint(new Vector2F(500f, 500f)));
            Assert.Equal(1, trail.Count);
            Assert.Equal(1, trail.ResetCount);
            Assert.Equal(1, trail.EvaluateResetForTest());
            List<SceneTrailPoint> points = new List<SceneTrailPoint>();
            trail.CopyPoints(points);
            Assert.Single(points);
            Assert.Equal(0f, points[0].Age);
            trail.Update(0.6f);
            Assert.Equal(0, trail.Count);

            // Width and color gradient.
            Vector4F middle = trail.GetColor(0.5f);
            Assert.Equal(0.5f, middle.W, 3);
            Assert.Equal(1f, trail.GetColor(-1f).W, 3);
            Assert.Equal(0f, trail.GetColor(5f).W, 3);
            Assert.Throws<System.ArgumentNullException>(() => trail.CopyPoints(null));

            // Software rendering of live particles.
            SceneVfxEmitter emitter = new SceneVfxEmitter
            {
                MaxParticles = 8, Duration = 1f, Rate = 0f, LifeMin = 10f, LifeMax = 10f,
                SizeStartMin = 6f, SizeStartMax = 6f, SizeEndMin = 6f, SizeEndMax = 6f,
                StartColor = new Vector4F(1f, 0f, 0f, 1f), EndColor = new Vector4F(1f, 0f, 0f, 1f),
                SpeedMin = 0f, SpeedMax = 0f, SpreadDegrees = 0f
            };
            emitter.Bursts.Add(new SceneVfxBurst { Time = 0f, Count = 1 });
            SceneVfxSystem system = new SceneVfxSystem();
            system.Spawn(emitter, new Vector2F(0f, 0f));
            system.Update(0.01f);
            SoftwareFramebuffer buffer = new SoftwareFramebuffer(32, 32);
            buffer.Clear(new Vector4F(0f, 0f, 0f, 1f));
            int drawn = system.DrawToSoftware(buffer, new Vector2F(0f, 0f), 1f);
            Assert.Equal(1, drawn);
            Rgba32 center = buffer.GetPixel(16, 16);
            Assert.True(center.R > 200);
            Assert.Equal(255, center.A);
            Assert.Throws<System.ArgumentNullException>(() => system.DrawToSoftware(null, default, 1f));

            // Clear and restart release state without leaks.
            SceneVfxEffect effect = system.Spawn(emitter, new Vector2F(5f, 5f));
            system.Update(0.01f);
            Assert.True(effect.ParticleCount > 0);
            Assert.True(system.Restart(effect, new Vector2F(1f, 2f)));
            Assert.True(effect.Playing);
            Assert.Equal(0, effect.ParticleCount);
            system.Clear();
            Assert.Empty(system.Effects);
            Assert.Equal(0, system.ActiveParticleCount);
        }
    }

    /// <summary>
    /// The scene trail test extensions class
    /// </summary>
    internal static class SceneTrailTestExtensions
    {
        /// <summary>
        /// Evaluates the reset for test using the specified trail
        /// </summary>
        /// <param name="trail">The trail</param>
        /// <returns>The int</returns>
        public static int EvaluateResetForTest(this SceneTrail trail) => trail.ResetCount;
    }
}
