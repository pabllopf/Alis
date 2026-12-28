//  --------------------------------------------------------------------------
//  File:EffectsOptionsTests.cs
//  Alis Sample RTS - particle, shadow and light option customization tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;
using Alis.Sample.Ancient.Wars.Sparta.Game;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Verifies the dedicated Effects tab and persistent particle/shadow/light customization.</summary>
    [Collection("SaveStoreEnvironment")]
    public class EffectsOptionsTests
    {
        /// <summary>
        /// Adds the game using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        private static void WithGame(Action<RtsGame> action)
        {
            string directory = Path.Combine(Path.GetTempPath(), "alis_rts_effects_" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "profile.json");
            string previousProfile = Environment.GetEnvironmentVariable("ALIS_RTS_PROFILE");
            string previousNoAudio = Environment.GetEnvironmentVariable("ALIS_RTS_NO_AUDIO");
            Language previousLanguage = Loc.Current;
            Environment.SetEnvironmentVariable("ALIS_RTS_PROFILE", path);
            Environment.SetEnvironmentVariable("ALIS_RTS_NO_AUDIO", "1");
            try
            {
                Loc.SetLanguage("en");
                RtsGame game = new RtsGame();
                HudController hud = new HudController(game);
                typeof(RtsGame).GetField("_hud", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(game, hud);
                try
                {
                    action(game);
                }
                finally
                {
                    game.GoToMainMenu();
                }
            }
            finally
            {
                Loc.SetLanguage(previousLanguage);
                Environment.SetEnvironmentVariable("ALIS_RTS_PROFILE", previousProfile);
                Environment.SetEnvironmentVariable("ALIS_RTS_NO_AUDIO", previousNoAudio);
                try { if (Directory.Exists(directory)) Directory.Delete(directory, true); } catch (Exception) { }
            }
        }

        /// <summary>Every particle, shadow and light slider clamps, persists, applies live and resets to authored defaults.</summary>
        [Fact]
        public void EffectsOptions_ShouldAdjustClampPersistAndReset()
        {
            WithGame(game =>
            {
                game.GoToMainMenu();
                game.OpenOptions();
                game.SetOptionsTab(5);
                Assert.Equal(5, game.OptionsTab);

                game.AdjustParticleDensity(0.5f);
                game.AdjustParticleSize(0.25f);
                game.AdjustParticleLifetime(0.25f);
                game.AdjustParticleSpeed(0.25f);
                game.AdjustParticleOpacity(0.25f);
                game.AdjustParticleBudget(500);
                game.AdjustParticleWind(0.5f);
                game.AdjustShadowOpacity(0.4f);
                game.AdjustShadowSoftness(0.4f);
                game.AdjustShadowSize(0.4f);
                game.AdjustShadowOffsetX(0.3f);
                game.AdjustShadowOffsetY(-0.3f);
                game.AdjustLightIntensity(0.5f);
                game.AdjustLightRadius(0.5f);
                game.AdjustLightFlicker(0.4f);
                game.AdjustNightDarkness(0.5f);

                Assert.Equal(1.5f, game.Profile.ParticleDensity, 3);
                Assert.Equal(1.25f, game.Profile.ParticleSize, 3);
                Assert.Equal(1.25f, game.Profile.ParticleLifetime, 3);
                Assert.Equal(1.25f, game.Profile.ParticleSpeed, 3);
                Assert.Equal(1.25f, game.Profile.ParticleOpacity, 3);
                Assert.Equal(2300, game.Profile.ParticleBudget);
                Assert.Equal(1.5f, game.Profile.ParticleWind, 3);
                Assert.Equal(1.4f, game.Profile.ShadowOpacity, 3);
                Assert.Equal(1.4f, game.Profile.ShadowSoftness, 3);
                Assert.Equal(1.4f, game.Profile.ShadowSize, 3);
                Assert.Equal(0.3f, game.Profile.ShadowOffsetX, 3);
                Assert.Equal(-0.3f, game.Profile.ShadowOffsetY, 3);
                Assert.Equal(1.5f, game.Profile.LightIntensity, 3);
                Assert.Equal(1.5f, game.Profile.LightRadius, 3);
                Assert.Equal(1.4f, game.Profile.LightFlicker, 3);
                Assert.Equal(1.5f, game.Profile.NightDarkness, 3);
                Assert.Equal("custom", game.Profile.Quality);

                PlayerProfile persisted = ProfileStore.Load();
                Assert.Equal(2300, persisted.ParticleBudget);
                Assert.Equal(1.4f, persisted.ShadowOpacity, 3);
                Assert.Equal(1.5f, persisted.LightIntensity, 3);

                game.AdjustParticleDensity(99f);
                game.AdjustParticleBudget(99999);
                game.AdjustShadowOffsetX(-99f);
                game.AdjustLightIntensity(99f);
                Assert.Equal(GraphicsOptions.ParticleDensityMax, game.Profile.ParticleDensity, 3);
                Assert.Equal(GraphicsOptions.ParticleBudgetMax, game.Profile.ParticleBudget);
                Assert.Equal(GraphicsOptions.ShadowOffsetMin, game.Profile.ShadowOffsetX, 3);
                Assert.Equal(GraphicsOptions.LightIntensityMax, game.Profile.LightIntensity, 3);

                game.ResetOptions();
                Assert.Equal(1f, game.Profile.ParticleDensity, 3);
                Assert.Equal(1f, game.Profile.ParticleSize, 3);
                Assert.Equal(1f, game.Profile.ParticleLifetime, 3);
                Assert.Equal(1f, game.Profile.ParticleSpeed, 3);
                Assert.Equal(1f, game.Profile.ParticleOpacity, 3);
                Assert.Equal(GraphicsOptions.DefaultParticleBudget, game.Profile.ParticleBudget);
                Assert.Equal(1f, game.Profile.ParticleWind, 3);
                Assert.Equal(1f, game.Profile.ShadowOpacity, 3);
                Assert.Equal(1f, game.Profile.ShadowSoftness, 3);
                Assert.Equal(1f, game.Profile.ShadowSize, 3);
                Assert.Equal(0f, game.Profile.ShadowOffsetX, 3);
                Assert.Equal(0f, game.Profile.ShadowOffsetY, 3);
                Assert.Equal(1f, game.Profile.LightIntensity, 3);
                Assert.Equal(1f, game.Profile.LightRadius, 3);
                Assert.Equal(1f, game.Profile.LightFlicker, 3);
                Assert.Equal(1f, game.Profile.NightDarkness, 3);
            });
        }

        /// <summary>The Effects tab renders every particle, shadow and light control with localized labels.</summary>
        [Fact]
        public void EffectsTab_ShouldRenderAllCustomizationControls()
        {
            WithGame(game =>
            {
                SimWorld world = SimWorld.Create(TestWorld.Database(), TestWorld.FlatMission(20, 14));
                typeof(RtsGame).GetProperty("World").GetSetMethod(true).Invoke(game, new object[] { world });
                typeof(RtsGame).GetProperty("Database").GetSetMethod(true).Invoke(game, new object[] { world.Db });
                typeof(RtsGame).GetProperty("Camera").GetSetMethod(true).Invoke(game, new object[] { new CameraRig(1280, 720, 20, 14) });
                game.GoToMainMenu();
                game.OpenOptions();
                game.SetOptionsTab(5);
                HudController hud = new HudController(game);
                UiBatch batch = new UiBatch();
                HudFrame frame = new HudFrame
                {
                    ViewportWidth = 1280, ViewportHeight = 720, WindowWidth = 1280, WindowHeight = 720
                };
                hud.Build(batch, frame);

                string[] labels =
                {
                    "options.effects", "options.section.particles", "options.section.shadows_lights",
                    "options.particle_density", "options.particle_size", "options.particle_lifetime",
                    "options.particle_speed", "options.particle_opacity", "options.particle_budget",
                    "options.particle_wind", "options.shadows", "options.shadow_opacity",
                    "options.shadow_softness", "options.shadow_size", "options.shadow_offset_x",
                    "options.shadow_offset_y", "options.lights", "options.light_intensity",
                    "options.light_radius", "options.light_flicker", "options.night_darkness"
                };
                foreach (string key in labels)
                {
                    Assert.True(Loc.HasKey(key), "Missing localization key: " + key);
                    Assert.Contains(batch.Texts, text => text.Text.Contains(UiTheme.FitText(Loc.T(key), 960f, 0.5f)));
                }

                Assert.True(Loc.HasKey("options.particles_note"));
                Assert.Contains(batch.Texts, text => Loc.T("options.particles_note").Contains(text.Text, StringComparison.Ordinal));
                Assert.True(batch.Rects.Count > 100);
            });
        }

        /// <summary>Custom particle and shadow style reaches ViewSync and changes emitted particles and shadows live.</summary>
        [Fact]
        public void ViewSync_ShouldApplyCustomParticleAndShadowStyles()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            SimWorld world = TestWorld.Create(mission);
            TestWorld.AddUnit(world, "hoplite", 0, 6.5f, 8.5f);
            world.UpdateVisibility();

            Context baselineContext = new Context();
            Context styledContext = new Context();
            ViewSync baseline = new ViewSync(baselineContext, new Scene(), world.Db);
            ViewSync styled = new ViewSync(styledContext, new Scene(), world.Db);
            baseline.Bind(world, mission.Map.Height);
            styled.Bind(world, mission.Map.Height);

            styled.ParticleDensity = 2f;
            styled.ParticleSize = 1.5f;
            styled.ParticleLifetime = 1.5f;
            styled.ParticleSpeed = 1.5f;
            styled.ParticleOpacity = 0.5f;
            styled.ParticleBudget = 200;
            styled.ParticleWind = 0f;
            styled.ShadowOpacity = 2f;
            styled.ShadowSize = 1.5f;
            styled.ShadowOffsetX = 0.5f;
            styled.ShadowSoftness = 0.5f;

            baseline.AddDustParticles(new System.Numerics.Vector2(6.5f, 8.5f), 4);
            styled.AddDustParticles(new System.Numerics.Vector2(6.5f, 8.5f), 500);
            baseline.Sync(0.016f);
            styled.Sync(0.016f);

            Assert.Equal(1f, baseline.ParticleDensity, 3);
            Assert.Equal(2f, styled.ParticleDensity, 3);
            Assert.Equal(200, styled.Particles.System.ActiveLimit);
            Assert.True(styled.Particles.ActiveCount <= 200);
            Assert.True(styled.Particles.ActiveCount > 0);
            Assert.Equal(1.5f, styled.Particles.System.SizeScale, 3);
            Assert.Equal(1.5f, styled.Particles.System.LifeScale, 3);
            Assert.Equal(1.5f, styled.Particles.System.SpeedScale, 3);
            Assert.Equal(0.5f, styled.Particles.System.OpacityScale, 3);
            Assert.True(styled.ParticleCount > 0);

            Assert.True(baselineContext.WorldEffects.Shadows.Count > 0);
            Assert.True(styledContext.WorldEffects.Shadows.Count > 0);
            ShadowEffect baselineShadow = baselineContext.WorldEffects.Shadows[0];
            ShadowEffect styledShadow = styledContext.WorldEffects.Shadows[0];
            Assert.True(styledShadow.Width > baselineShadow.Width);
            Assert.True(styledShadow.Height > baselineShadow.Height);
            Assert.True(styledShadow.Opacity > baselineShadow.Opacity);
            Assert.True(styledShadow.Softness < baselineShadow.Softness);
            Assert.True(styledShadow.Position.X > baselineShadow.Position.X);
        }
    }
}
