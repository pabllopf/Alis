//  --------------------------------------------------------------------------
//  File:ViewSyncEventsTests.cs
//  Alis Sample RTS - tests for one-shot visual effects, casts and deaths
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Numerics;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Exercises transient ViewSync APIs without requiring an OpenGL context.</summary>
    public class ViewSyncEventsTests
    {
        /// <summary>Effects, projectiles, casts, statuses, deaths and rubble update views and clear cleanly.</summary>
        [Fact]
        public void ViewSync_ShouldHandleEffectsProjectilesCastsStatusesAndDeaths()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            SimWorld world = TestWorld.Create(mission);
            Unit hero = TestWorld.AddUnit(world, "leonidas", 0, 6.5f, 8.5f);
            Unit ship = TestWorld.AddUnit(world, "trireme", 0, 10.5f, 10.5f);
            Unit elephant = TestWorld.AddUnit(world, "war_elephant", 0, 12.5f, 10.5f);
            world.UpdateVisibility();
            Context context = new Context();
            Scene scene = new Scene();
            ViewSync views = new ViewSync(context, scene, world.Db);

            views.AddEffect("dust", new Vector2(5.5f, 5.5f));
            views.AddProjectile(new Vector2(1f, 1f), new Vector2(5f, 5f));
            views.AddTorchProjectile(new Vector2(2f, 2f), new Vector2(6f, 6f));
            views.AddRubble(new Vector2(5.5f, 5.5f), 2, 2);
            views.AddStatusEffect(new Vector2(5.5f, 5.5f), StatusKind.Poison);
            views.AddUnitDeath("hoplite", new Vector2(5.5f, 5.5f));
            Assert.Equal(0, views.TransientEffectCount);
            Assert.Equal(0, views.UnitViewCount);

            views.Bind(world, mission.Map.Height);
            views.Sync(0.016f);
            Assert.True(views.UnitViewCount >= 3);
            Assert.True(views.BuildingViewCount >= 1);

            views.AddEffect("dust", new Vector2(5.5f, 5.5f), 1.2f, 30f, 0.5f, true);
            views.AddEffect("unknown_effect", new Vector2(5.5f, 5.5f));
            Assert.Equal(2, views.TransientEffectCount);

            views.AddProjectile(new Vector2(4f, 4f), new Vector2(4.1f, 4.1f));
            views.AddProjectile(new Vector2(4f, 4f), new Vector2(20f, 20f));
            views.AddTorchProjectile(new Vector2(4f, 4f), new Vector2(4.5f, 4.5f));
            for (int i = 0; i < 160; i++)
            {
                views.AddProjectile(new Vector2(1f, 1f), new Vector2(25f, 20f));
            }

            views.NotifyCast(hero.Id);
            views.NotifyCast(99999);
            Assert.True(views.TransientEffectCount >= 4);
            views.Sync(0.6f);
            Assert.True(views.ParticleCount > 0);

            views.AddStatusEffect(new Vector2(6.5f, 8.5f), StatusKind.Poison);
            views.AddStatusEffect(new Vector2(6.5f, 8.5f), StatusKind.Burn);
            views.AddStatusEffect(new Vector2(6.5f, 8.5f), StatusKind.Blindness);
            views.AddStatusEffect(new Vector2(6.5f, 8.5f), StatusKind.ArmorBreak);
            views.AddStatusEffect(new Vector2(6.5f, 8.5f), StatusKind.DamageBuff);
            views.AddStatusEffect(new Vector2(6.5f, 8.5f), StatusKind.Regen);
            views.AddStatusEffect(new Vector2(6.5f, 8.5f), StatusKind.Slow);
            Assert.True(views.ParticleCount > 0);

            views.AddUnitDeath("hoplite", new Vector2(7.5f, 8.5f));
            views.AddUnitDeath("war_elephant", new Vector2(8.5f, 8.5f));
            views.AddUnitDeath("trireme", new Vector2(9.5f, 8.5f));
            views.AddUnitDeath("missing_unit", new Vector2(10.5f, 8.5f));
            views.AddUnitDeath(null, new Vector2(10.5f, 8.5f));
            Assert.InRange(views.TransientEffectCount, 1, 72);

            for (int i = 0; i < 80; i++)
            {
                views.AddEffect("impact", new Vector2(5.5f, 5.5f), 1f, 0f, 0.1f);
            }

            Assert.InRange(views.TransientEffectCount, 1, 72);
            views.Sync(0.05f);
            views.RefreshSpriteTextures();
            views.ParticlesEnabled = false;
            views.FootprintsEnabled = false;
            views.ShadowsQuality = "medium";
            views.WaterReflections = false;
            views.WaterRefraction = false;
            views.Sync(0.05f);

            views.ClearAll();
            Assert.Equal(0, views.TransientEffectCount);
            Assert.Equal(0, views.UnitViewCount);
            Assert.Equal(0, views.BuildingViewCount);
            Assert.Equal(0, views.WaterViewCount);
            Assert.Equal(0, views.ParticleCount);
            Assert.Equal(0, context.WorldEffects.Count);
            Assert.False(views.FirstWaterOverlayVisible);

            views.Bind(null, 0f);
            views.Sync(0.1f);
            views.AddUnitDeath("hoplite", new Vector2(1f, 1f));
            Assert.Equal(0, views.TransientEffectCount);
        }

        /// <summary>Carrier animation speed, visual scale and shadow load change as riders mount.</summary>
        [Fact]
        public void ViewSync_ShouldScaleCarrierAnimationAndVisualsWithOccupancy()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
            Unit horse = TestWorld.AddUnit(world, "horse", 0, 9.5f, 8.5f);
            Unit rider = TestWorld.AddUnit(world, "hoplite", 0, 10.0f, 8.5f);
            float emptyAnimation = ViewSync.UnitAnimationSpeedFor(horse);
            float emptyScale = ViewSync.UnitVisualScaleFor(horse);
            Assert.Equal(1.25f, emptyAnimation, 3);
            Assert.Equal(ViewSync.UnitBaseVisualScale(horse.Def), emptyScale, 3);
            Assert.True(emptyScale > 1f, "Mounts should render larger than line infantry.");

            world.Enqueue(new MountCommand { PlayerId = 0, UnitIds = new[] { rider.Id }, TargetId = horse.Id });
            world.Step();
            Assert.Equal(1, horse.OccupiedSlots);
            Assert.Equal(1, horse.SlotCapacity);
            Assert.True(ViewSync.UnitAnimationSpeedFor(horse) < emptyAnimation);
            Assert.True(ViewSync.UnitVisualScaleFor(horse) > emptyScale);
            Assert.Equal(1f, ViewSync.UnitAnimationSpeedFor(rider), 3);
            Assert.Equal(1f, ViewSync.UnitVisualScaleFor(rider), 3);

            ViewSync views = new ViewSync(new Context(), new Scene(), world.Db);
            views.Bind(world, 14f);
            views.Sync(0.05f);
            Assert.True(views.LastShadowCount > 0);
            views.ClearAll();
        }
    }
}
