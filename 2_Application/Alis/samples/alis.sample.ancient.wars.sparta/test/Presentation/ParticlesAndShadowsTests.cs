//  --------------------------------------------------------------------------
//  File:ParticlesAndShadowsTests.cs
//  Alis Sample RTS - tests for particle effects and procedural shadows
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Numerics;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.Effects;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Tests the graphics module particle effects and world shadows used by the game.</summary>
    public class ParticlesAndShadowsTests
    {
        /// <summary>Every effect helper emits particles that can be queued and expire cleanly.</summary>
        [Fact]
        public void ParticleEffects_ShouldEmitQueueAndExpireParticles()
        {
            ParticleEffects effects = new ParticleEffects(512, 123u);
            effects.Bind(30f);
            effects.SetWind(0.4f, -0.2f);
            effects.Update(0.016f);

            Vector2 position = new Vector2(8.5f, 9.5f);
            effects.EmitFootstep(position, false, true);
            effects.EmitFootstep(position, true, false);
            effects.EmitDust(position, 4);
            effects.EmitGather(position, false, true);
            effects.EmitGather(position, true, false);
            effects.EmitMeleeImpact(position, "slash", false);
            effects.EmitMeleeImpact(position, "blunt", true, true);
            effects.EmitArrow(position, true);
            effects.EmitArrow(position, false);
            effects.EmitAreaImpact(position, 2f, true);
            effects.EmitBuildingCollapse(position, 3, 3);
            effects.EmitBuildingDamage(position, true);
            effects.EmitUnitDeath(position, false, true, false);
            effects.EmitUnitDeath(position, true, false, true);
            effects.EmitStatus(position, StatusKind.Poison);
            effects.EmitStatus(position, StatusKind.Burn);
            effects.EmitStatus(position, StatusKind.Regen);
            effects.EmitAbility(position, "heal");
            effects.EmitAbility(position, "areaDamage");
            effects.EmitAbility(position, "armorPoison");

            Assert.True(effects.EmittedCount > 80);
            Assert.True(effects.ActiveCount > 0);

            WorldEffectsBatch batch = new WorldEffectsBatch();
            int queued = effects.Queue(batch);
            Assert.Equal(effects.ActiveCount, queued);
            Assert.Equal(queued, batch.Particles.Count);
            Assert.All(batch.Particles, particle =>
            {
                Assert.True(particle.Size > 0f);
                Assert.True(particle.Stretch > 0f);
                Assert.True(particle.Color.A > 0);
            });

            effects.Update(30f);
            Assert.Equal(0, effects.ActiveCount);
            Assert.Equal(0, effects.System.Count);
            effects.Clear();
            Assert.Equal(0, effects.EmittedCount);
        }

        /// <summary>The same seed and sequence of calls produce identical particles.</summary>
        [Fact]
        public void ParticleEffects_ShouldBeDeterministicForSameSeed()
        {
            ParticleEffects first = new ParticleEffects(128, 77u);
            ParticleEffects second = new ParticleEffects(128, 77u);
            first.Bind(30f);
            second.Bind(30f);
            Vector2 position = new Vector2(4.5f, 6.5f);

            foreach (ParticleEffects effects in new[] { first, second })
            {
                effects.EmitDust(position, 5);
                effects.EmitMeleeImpact(position, "slash", false);
                effects.EmitBuildingCollapse(position, 2, 2);
            }

            Assert.Equal(first.ActiveCount, second.ActiveCount);
            for (int i = 0; i < first.ActiveCount; i++)
            {
                Assert.Equal(first.System.Particles[i].Position.X, second.System.Particles[i].Position.X, 5);
                Assert.Equal(first.System.Particles[i].Position.Y, second.System.Particles[i].Position.Y, 5);
                Assert.Equal(first.System.Particles[i].Velocity.X, second.System.Particles[i].Velocity.X, 5);
                Assert.Equal(first.System.Particles[i].Velocity.Y, second.System.Particles[i].Velocity.Y, 5);
                Assert.Equal(first.System.Particles[i].Seed, second.System.Particles[i].Seed, 5);
            }
        }

        /// <summary>ViewSync queues ground shadows for buildings and units and particle bursts for effects.</summary>
        [Fact]
        public void ViewSync_ShouldQueueShadowsAndParticlesForUnitsBuildingsAndEvents()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            SimWorld world = TestWorld.Create(mission);
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 6.5f, 8.5f);
            world.UpdateVisibility();
            Context context = new Context();
            Scene scene = new Scene();
            ViewSync views = new ViewSync(context, scene, world.Db);

            views.Bind(world, mission.Map.Height);
            views.Sync(0.016f);

            Assert.True(context.WorldEffects.Shadows.Count >= 2);
            Assert.Contains(context.WorldEffects.Shadows, shadow => shadow.Width > 3f && shadow.Height > 1f);
            Assert.All(context.WorldEffects.Shadows, shadow =>
            {
                Assert.True(shadow.Opacity > 0f);
                Assert.True(shadow.Softness > 0f);
            });

            views.AddDustParticles(new Vector2(6.5f, 8.5f), 5);
            views.AddAttackParticles(hoplite.Pos, "pierce", false);
            views.AddAreaParticles(new Vector2(6.5f, 8.5f), 2.1f, true);
            views.AddBuildingCollapse(new Vector2(4.5f, 4.5f), 4, 4);
            views.Sync(0.016f);

            Assert.True(context.WorldEffects.Particles.Count > 20);
            Assert.True(views.ParticleCount > 0);
            Assert.Equal(context.WorldEffects.Particles.Count, views.ParticleCount);

            views.ClearAll();
            Assert.Equal(0, views.ParticleCount);
            Assert.Equal(0, context.WorldEffects.Count);
        }

        /// <summary>Moving units emit footstep dust and ships emit wake particles.</summary>
        [Fact]
        public void ViewSync_ShouldEmitMovementParticlesWhenUnitsWalk()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            SimWorld world = TestWorld.Create(mission);
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 6.5f, 8.5f);
            Context context = new Context();
            Scene scene = new Scene();
            ViewSync views = new ViewSync(context, scene, world.Db);
            views.Bind(world, mission.Map.Height);

            world.Enqueue(new MoveCommand
            {
                PlayerId = 0,
                UnitIds = new[] { worker.Id },
                Destination = new Vector2(14.5f, 8.5f)
            });
            TestWorld.Run(world, 0.3f);
            views.Sync(0.2f);

            Assert.True(views.ParticleCount > 0);
            Assert.True(context.WorldEffects.Particles.Count > 0);
        }
        /// <summary>Disabling particles in the options removes queued particle work while shadows remain.</summary>
        [Fact]
        public void ViewSync_ShouldSkipParticlesWhenDisabledButKeepShadows()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            SimWorld world = TestWorld.Create(mission);
            TestWorld.AddUnit(world, "hoplite", 0, 6.5f, 8.5f);
            world.UpdateVisibility();
            Context context = new Context();
            Scene scene = new Scene();
            ViewSync views = new ViewSync(context, scene, world.Db);
            views.Bind(world, mission.Map.Height);
            views.ParticlesEnabled = false;
            views.AddDustParticles(new Vector2(6.5f, 8.5f), 5);
            views.Sync(0.016f);

            Assert.True(context.WorldEffects.Shadows.Count > 0);
            Assert.Empty(context.WorldEffects.Particles);
            Assert.Equal(0, views.ParticleCount);

            views.ParticlesEnabled = true;
            views.AddDustParticles(new Vector2(6.5f, 8.5f), 5);
            views.Sync(0.016f);
            Assert.NotEmpty(context.WorldEffects.Particles);
        }
        /// <summary>Shadow quality disables shadows on low and softens them on medium.</summary>
        [Fact]
        public void ViewSync_ShouldRespectShadowQualitySetting()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            SimWorld world = TestWorld.Create(mission);
            TestWorld.AddUnit(world, "hoplite", 0, 6.5f, 8.5f);
            world.UpdateVisibility();
            Context context = new Context();
            Scene scene = new Scene();
            ViewSync views = new ViewSync(context, scene, world.Db);
            views.Bind(world, mission.Map.Height);

            views.ShadowsQuality = "low";
            views.Sync(0.016f);
            Assert.Equal(0, context.WorldEffects.Shadows.Count);
            Assert.Equal(0, views.LastShadowCount);

            views.ShadowsQuality = "high";
            views.Sync(0.016f);
            Assert.True(context.WorldEffects.Shadows.Count > 0);
            float highOpacity = context.WorldEffects.Shadows[0].Opacity;

            views.ShadowsQuality = "medium";
            views.Sync(0.016f);
            Assert.True(context.WorldEffects.Shadows.Count > 0);
            Assert.True(context.WorldEffects.Shadows[0].Opacity < highOpacity);
        }

        /// <summary>Water reflections hide shoreline overlays and refraction adds a live sway.</summary>
        [Fact]
        public void ViewSync_ShouldToggleWaterReflectionsAndRefraction()
        {
            MissionDef mission = TestWorld.FlatMission(20, 14);
            mission.Map.Tiles[0] = "~" + new string('.', 19);
            SimWorld world = TestWorld.Create(mission);
            Context context = new Context();
            Scene scene = new Scene();
            ViewSync views = new ViewSync(context, scene, world.Db);
            views.Bind(world, mission.Map.Height);
            Assert.True(views.WaterViewCount > 0);

            views.WaterReflections = false;
            views.Sync(0.016f);
            Assert.False(views.FirstWaterOverlayVisible);

            views.WaterReflections = true;
            views.WaterRefraction = false;
            views.Sync(0.016f);
            Assert.True(views.FirstWaterOverlayVisible);
            Assert.Equal(0f, views.FirstWaterOverlayRotation, 3);

            TestWorld.Run(world, 0.5f);
            views.WaterRefraction = true;
            views.Sync(0.016f);
            Assert.True(views.FirstWaterOverlayVisible);
            Assert.NotEqual(0f, views.FirstWaterOverlayRotation);
        }
    }
}
