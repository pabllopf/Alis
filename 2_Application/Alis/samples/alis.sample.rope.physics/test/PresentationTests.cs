// --------------------------------------------------------------------------
//  File:PresentationTests.cs
//  Alis: ROPEBOUND - Physics Adventure - audio, effects, camera, debug, UI/assets tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.RopePhysics.Test
{
    /// <summary>Presentation-layer tests: audio, effects, camera, debug, renderer, UI and embedded assets.</summary>
    public class PresentationTests
    {
        /// <summary>
        /// The image resources
        /// </summary>
        private static readonly string[] ImageResources =
        {
            "Backdrops/forest.bmp", "Backdrops/cave.bmp", "Backdrops/ruins.bmp", "Backdrops/cliff.bmp",
            "Backdrops/temple.bmp", "Backdrops/machine.bmp", "Backdrops/factory.bmp", "Backdrops/final.bmp",
            "Environment/tile_stone.bmp", "Environment/tile_wood.bmp", "Environment/tile_metal.bmp",
            "Environment/tile_cliff.bmp", "Environment/tile_temple.bmp", "Environment/tile_cave.bmp",
            "Environment/hazard.bmp", "Environment/plate_off.bmp", "Environment/plate_on.bmp",
            "Environment/gate.bmp", "Environment/breakable.bmp", "Environment/checkpoint_off.bmp",
            "Environment/checkpoint_on.bmp", "Environment/goal_exit.bmp",
            "Objects/crate.bmp", "Objects/barrel.bmp", "Objects/rock.bmp", "Objects/weight.bmp",
            "Objects/block.bmp", "Objects/pendulum_bob.bmp", "Objects/platform.bmp", "Objects/gate_body.bmp",
            "Objects/plank.bmp", "Objects/pulley_wheel.bmp",
            "Rope/anchor_static.bmp", "Rope/anchor_interactive.bmp", "Rope/anchor_broken.bmp",
            "Rope/grip_marker.bmp",
            "Characters/rope_idle.bmp", "Characters/rope_walk.bmp", "Characters/rope_run.bmp",
            "Characters/rope_jump.bmp", "Characters/rope_fall.bmp", "Characters/rope_grab.bmp",
            "Characters/rope_swing.bmp", "Characters/rope_climb.bmp", "Characters/rope_release.bmp",
            "Characters/rope_land.bmp", "Characters/rope_push.bmp", "Characters/rope_pull.bmp",
            "Characters/rope_hurt.bmp", "Characters/rope_dead.bmp",
            "UI/app.bmp", "UI/bg_title.bmp", "UI/icon_lock.bmp", "UI/icon_check.bmp",
            "Effects/spark.bmp", "Effects/dust.bmp"
        };

        /// <summary>
        /// The audio ids
        /// </summary>
        private static readonly string[] AudioIds =
        {
            "music_menu", "music_adventure", "music_lab", "rope_grab", "rope_release", "rope_creak", "climb",
            "jump", "land", "step", "push", "impact", "break", "mechanism", "pulley", "checkpoint", "victory",
            "hurt", "death", "rope_snap", "ui_click", "ui_deny"
        };

        /// <summary>
        /// Steps the game using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="dt">The dt</param>
        private static void StepGame(RopeGame game, float seconds, float dt = RopeConfig.FixedDeltaTime)
        {
            int frames = Math.Max(1, (int) Math.Ceiling(seconds / dt));
            for (int i = 0; i < frames; i++)
            {
                game.Update(dt);
            }
        }

        /// <summary>
        /// Centers the rect
        /// </summary>
        /// <param name="rect">The rect</param>
        /// <returns>The vector</returns>
        private static Vector2F Center(RopeUiRect rect)
        {
            return new Vector2F(rect.CenterX, rect.CenterY);
        }

        /// <summary>
        /// Tests that audio should configure buses register clips and handle silent playback
        /// </summary>
        [Fact]
        public void Audio_ShouldConfigureBusesRegisterClipsAndHandleSilentPlayback()
        {
            RopeSettings settings = new RopeSettings();
            settings.SetMaster(0.5f);
            settings.SetMusic(0.4f);
            settings.SetSfx(0.25f);
            using RopeAudio audio = new RopeAudio(null, false);
            audio.ApplySettings(settings);
            Assert.Equal(0.5f, audio.Mixer.GetEffectiveVolume(AudioBus.Master), 3);
            Assert.Equal(0.2f, audio.Mixer.GetEffectiveVolume(AudioBus.Music), 3);
            Assert.Equal(0.075f, audio.Mixer.GetEffectiveVolume(AudioBus.Ambience), 3);
            Assert.Equal(0.125f, audio.Mixer.GetEffectiveVolume(AudioBus.Effects), 3);
            Assert.Equal(0.5f, audio.Mixer.GetEffectiveVolume(AudioBus.Voices), 3);

            settings.SetMaster(2f);
            settings.SetMusic(2f);
            settings.SetSfx(-1f);
            Assert.Equal(1f, settings.MasterVolume);
            Assert.Equal(1f, settings.MusicVolume);
            Assert.Equal(0f, settings.SfxVolume);
            Assert.Equal(0f, settings.GetVolume(-1));
            Assert.Equal(1f, settings.GetVolume(0));
            settings.SetMaster(float.NaN);
            settings.SetMusic(float.PositiveInfinity);
            settings.SetSfx(float.NaN);
            Assert.Equal(0f, settings.MasterVolume);
            Assert.Equal(0f, settings.MusicVolume);
            Assert.Equal(0f, settings.SfxVolume);
            settings.Adjust(9, 1f);
            Assert.Equal(0f, settings.GetVolume(9));
            settings.Adjust(0, 1f);
            settings.Adjust(1, 1f);
            settings.Adjust(2, 1f);
            Assert.Equal(1f, settings.MasterVolume);
            Assert.Equal(1f, settings.MusicVolume);
            Assert.Equal(1f, settings.SfxVolume);
            bool beforeShake = settings.ScreenShake;
            settings.Adjust(3, 1f);
            Assert.NotEqual(beforeShake, settings.ScreenShake);
            settings.Adjust(3, 0f);
            audio.ApplySettings(settings);
            Assert.Equal(1f, audio.Mixer.GetEffectiveVolume(AudioBus.Master), 3);
            Assert.Equal(1f, audio.Mixer.GetEffectiveVolume(AudioBus.Effects), 3);
            audio.ApplySettings(null);
            Assert.Equal(5, RopeSettings.OptionRowCount);

            // Catalog contents and metadata.
            AudioLibrary library = RopeAudioCatalog.BuildLibrary();
            Assert.Equal(22, library.Count);
            Assert.Equal(library.Count, audio.Library.Count);
            foreach (string id in AudioIds)
            {
                Assert.True(library.TryGet(id, out AudioClip clip), "Missing audio clip " + id);
                Assert.NotNull(clip);
                Assert.StartsWith("Audio/", clip.Resource);
                Assert.EndsWith(".wav", clip.Resource);
                if (id.StartsWith("music", StringComparison.Ordinal))
                {
                    Assert.Equal(AudioBus.Music, clip.Bus);
                    Assert.True(clip.Loop);
                    Assert.True(clip.BaseVolume > 0.3f);
                }
                else
                {
                    Assert.Equal(AudioBus.Effects, clip.Bus);
                    Assert.False(clip.Loop);
                    Assert.True(clip.CooldownSeconds > 0f);
                    Assert.True(clip.MaxInstances >= 1);
                }
            }

            Assert.False(library.TryGet(null, out _));
            Assert.False(library.TryGet("missing", out _));
            audio.SetMusic("music_menu");
            Assert.Equal("music_menu", audio.CurrentMusic);
            audio.SetMusic("music_adventure");
            Assert.Equal("music_adventure", audio.CurrentMusic);
            audio.SetMusic(null);
            audio.PlaySfx("rope_grab");
            audio.PlaySfx("missing");
            audio.PlaySfx(null);
            audio.Update(0.1f);
            audio.Dispose();
            audio.Dispose();
            audio.PlaySfx("ui_click");
            audio.Update(0.1f);
            Assert.Equal(string.Empty, audio.CurrentMusic);
        }

        /// <summary>
        /// Tests that effects should emit all particle families respect limits and expire texts
        /// </summary>
        [Fact]
        public void Effects_ShouldEmitAllParticleFamiliesRespectLimitsAndExpireTexts()
        {
            RopeEffects effects = new RopeEffects();
            Assert.Equal(0, effects.ParticleCount);
            Assert.Empty(effects.FloatingTexts);
            Assert.IsType<ParticleSystem>(effects.Particles);
            Color accent = new Color(160, 230, 190, 255);
            effects.LandingDust(100f, 100f, 1.2f);
            effects.BreakDebris(110f, 100f, false);
            effects.BreakDebris(120f, 100f, true);
            effects.SparkBurst(130f, 100f, accent, 10);
            effects.RopeTensionMote(140f, 100f, accent);
            effects.RopeSnap(150f, 100f);
            effects.ImpactBurst(160f, 100f, accent);
            effects.GoalBurst(170f, 100f);
            effects.AmbientMote(180f, 100f, accent);
            Assert.True(effects.ParticleCount > 30);
            effects.FloatingText(50f, 50f, "TEXT", accent, 0.6f, 1f);
            Assert.Single(effects.FloatingTexts);
            effects.FloatingText(50f, 50f, "", accent);
            effects.FloatingText(50f, 50f, null, accent);
            Assert.Single(effects.FloatingTexts);
            effects.Update(0.2f);
            Assert.Single(effects.FloatingTexts);
            effects.Update(2f);
            Assert.Empty(effects.FloatingTexts);
            effects.Update(0f);
            effects.Update(-1f);
            effects.Clear();
            Assert.Equal(0, effects.ParticleCount);
            Assert.Empty(effects.FloatingTexts);

            for (int i = 0; i < 200; i++)
            {
                effects.FloatingText(1f, 1f, i.ToString(), accent);
                effects.GoalBurst(100f, 100f);
                effects.BreakDebris(100f, 100f, i % 2 == 0);
                effects.LandingDust(100f, 100f, 2f);
                effects.SparkBurst(100f, 100f, accent, 20);
            }

            Assert.True(effects.FloatingTexts.Count <= RopeConfig.MaxFloatingTexts);
            Assert.True(effects.FloatingTexts.Count > 0);
            Assert.True(effects.ParticleCount <= RopeConfig.ParticleCapacity);
            Assert.True(effects.ParticleCount > 0);
        }

        /// <summary>
        /// Tests that camera should follow look ahead zoom clamp and round trip coordinates
        /// </summary>
        [Fact]
        public void Camera_ShouldFollowLookAheadZoomClampAndRoundTripCoordinates()
        {
            Camera2D camera = new Camera2D();
            Assert.Equal(RopeConfig.DefaultCameraZoom, camera.Zoom, 3);
            Assert.Equal(RopeConfig.DesignWidth, camera.ViewWidth, 2);
            Assert.Equal(RopeConfig.DesignHeight, camera.ViewHeight, 2);
            camera.Configure(1040f, 380f, new Vector2F(90f, 258f));
            Assert.Equal(1040f, camera.Bounds.MaxX, 2);
            Assert.Equal(380f, camera.Bounds.MaxY, 2);
            Assert.Equal(320f, camera.Position.X, 2);

            // Clamp to world bounds.
            camera.SnapTo(new Vector2F(-200f, -200f));
            Assert.Equal(320f, camera.Position.X, 2);
            Assert.Equal(180f, camera.Position.Y, 2);
            camera.SnapTo(new Vector2F(5000f, 5000f));
            Assert.Equal(1040f - 320f, camera.Position.X, 2);
            Assert.Equal(380f - 180f, camera.Position.Y, 2);

            // Zoom limits and viewport clamp.
            camera.Zoom = 5f;
            Assert.Equal(RopeConfig.MaxCameraZoom, camera.Zoom, 3);
            camera.Zoom = 0.1f;
            Assert.Equal(RopeConfig.MinCameraZoom, camera.Zoom, 3);
            camera.Zoom = 1.25f;
            Assert.Equal(640f / 1.25f, camera.VisibleWidth, 2);
            Assert.Equal(360f / 1.25f, camera.VisibleHeight, 2);
            camera.SnapTo(new Vector2F(5000f, 5000f));
            Assert.True(camera.Position.X <= camera.Bounds.MaxX - camera.VisibleWidth * 0.5f + 0.01f);
            Assert.True(camera.Position.Y <= camera.Bounds.MaxY - camera.VisibleHeight * 0.5f + 0.01f);

            // World <-> screen round trip.
            Vector2F world = new Vector2F(437.5f, 212.25f);
            Vector2F screen = camera.WorldToScreen(world);
            Vector2F back = camera.ScreenToWorld(screen);
            Assert.Equal(world.X, back.X, 2);
            Assert.Equal(world.Y, back.Y, 2);
            camera.SnapTo(world);
            Assert.True(camera.IsVisible(new Aabb(world.X - 5f, world.Y - 5f, world.X + 5f, world.Y + 5f)));
            Assert.False(camera.IsVisible(new Aabb(5000f, 5000f, 5010f, 5010f)));

            // Smooth follow with velocity look-ahead.
            camera.Zoom = 1f;
            camera.SnapTo(new Vector2F(320f, 180f));
            Vector2F before = camera.Position;
            camera.Follow(new Vector2F(320f, 180f), Vec.Zero, 0f);
            Assert.Equal(before, camera.Position);
            camera.Follow(new Vector2F(420f, 180f), new Vector2F(RopeConfig.RunSpeed, 0f), 1f / 60f);
            Assert.True(camera.Position.X > before.X);
            Assert.True(camera.Position.X <= 420f + camera.LookAhead);
            Vector2F afterFollow = camera.Position;
            for (int i = 0; i < 120; i++)
            {
                camera.Follow(new Vector2F(900f, 200f), new Vector2F(RopeConfig.RunSpeed, 0f), 1f / 60f);
            }

            Assert.True(camera.Position.X > afterFollow.X);
            Assert.True(camera.Position.X <= camera.Bounds.MaxX - 320f + 0.01f);
            Assert.True(camera.IsVisible(new Aabb(camera.Position.X - 1f, camera.Position.Y - 1f,
                camera.Position.X + 1f, camera.Position.Y + 1f)));

            // Small world centers in bounds.
            Camera2D small = new Camera2D();
            small.Configure(400f, 200f, new Vector2F(50f, 50f));
            Assert.Equal(RopeConfig.DesignWidth, small.Bounds.MaxX, 2);
            Assert.Equal(RopeConfig.DesignHeight, small.Bounds.MaxY, 2);
            Assert.Equal(320f, small.Position.X, 2);
            Assert.Equal(180f, small.Position.Y, 2);
            small.SnapTo(new Vector2F(1000f, 1000f));
            Assert.Equal(320f, small.Position.X, 2);
            Assert.Equal(180f, small.Position.Y, 2);
        }

        /// <summary>
        /// Tests that debug should toggle all twelve layers and draw every visualization
        /// </summary>
        [Fact]
        public void Debug_ShouldToggleAllTwelveLayersAndDrawEveryVisualization()
        {
            PhysicsDebug debug = new PhysicsDebug();
            Assert.False(debug.Enabled);
            Assert.Equal(12, PhysicsDebug.AllFlags.Length);
            Assert.Equal(12, PhysicsDebug.AllFlags.Distinct().Count());
            Assert.All(PhysicsDebug.AllFlags, f => Assert.True(debug.IsEnabled(f)));
            debug.Toggle(DebugFlag.Particles);
            Assert.False(debug.IsEnabled(DebugFlag.Particles));
            debug.Set(DebugFlag.Particles, true);
            Assert.True(debug.IsEnabled(DebugFlag.Particles));
            debug.Set(DebugFlag.Particles, false);
            Assert.False(debug.IsEnabled(DebugFlag.Particles));
            debug.ResetAllOff();
            Assert.All(PhysicsDebug.AllFlags, f => Assert.False(debug.IsEnabled(f)));
            debug.ResetAllOn();
            Assert.All(PhysicsDebug.AllFlags, f => Assert.True(debug.IsEnabled(f)));

            RopeGame game = new RopeGame();
            game.StartLevel(0);
            StepGame(game, 0.4f);
            UiBatch ui = new UiBatch();
            debug.Draw(ui, game.World, game.Ropes, game.Solver, game.Camera, 0.5f, new Vector2F(1f, 2f),
                game.CurrentLevel.Anchors, game.PlayerBody, game.Grab);
            Assert.Equal(0, ui.Count); // master disabled
            debug.Enabled = true;

            // Each layer individually produces geometry.
            foreach (DebugFlag flag in PhysicsDebug.AllFlags)
            {
                debug.ResetAllOff();
                debug.Set(flag, true);
                ui = new UiBatch();
                debug.Draw(ui, game.World, game.Ropes, game.Solver, game.Camera, 0.5f, Vec.Zero,
                    game.CurrentLevel.Anchors, game.PlayerBody, game.Grab);
                Assert.True(ui.Count > 0, "Debug layer drew nothing: " + flag);
            }

            debug.ResetAllOn();
            ui = new UiBatch();
            debug.Draw(ui, game.World, game.Ropes, game.Solver, game.Camera, 0f, Vec.Zero, game.CurrentLevel.Anchors,
                game.PlayerBody, game.Grab);
            Assert.True(ui.Count > 10);
            ui = new UiBatch();
            debug.Draw(ui, game.World, game.Ropes, game.Solver, game.Camera, 2f, Vec.Zero, game.CurrentLevel.Anchors,
                game.PlayerBody, game.Grab);
            Assert.True(ui.Count > 10);
            // Safe null handling.
            ui = new UiBatch();
            debug.Draw(ui, null, null, null, null, 0f, Vec.Zero, null, null, null);
            Assert.Equal(0, ui.Count);
            ConstraintDebug.Draw(null, game.Solver, game.Ropes, p => p, 0f, true, true, true);
            ConstraintDebug.Draw(new UiBatch(), null, game.Ropes, null, 0f, true, true, true);
            ConstraintDebug.Draw(new UiBatch(), game.Solver, game.Ropes, null, 0f, true, true, true);
            ui = new UiBatch();
            ConstraintDebug.Draw(ui, game.Solver, game.Ropes, p => p, 0.5f, true, true, true);
            Assert.True(ui.Count > 0);

            // Game wrappers toggle master and individual flags.
            RopeGame toggle = new RopeGame();
            Assert.False(toggle.DebugEnabled);
            toggle.ToggleDebug();
            Assert.True(toggle.DebugEnabled);
            toggle.SetDebug(false);
            Assert.False(toggle.DebugEnabled);
            bool flagState = toggle.IsDebugFlagEnabled(DebugFlag.Anchors);
            toggle.ToggleDebugFlag(DebugFlag.Anchors);
            Assert.NotEqual(flagState, toggle.IsDebugFlagEnabled(DebugFlag.Anchors));
            toggle.SetDebugFlag(DebugFlag.Anchors, true);
            Assert.True(toggle.IsDebugFlagEnabled(DebugFlag.Anchors));
            toggle.SetDebugFlag(DebugFlag.Anchors, false);
            Assert.False(toggle.IsDebugFlagEnabled(DebugFlag.Anchors));
        }

        /// <summary>
        /// Tests that rope renderer should draw geometry for all styles states and highlight
        /// </summary>
        [Fact]
        public void RopeRenderer_ShouldDrawGeometryForAllStylesStatesAndHighlight()
        {
            PhysicsWorld world = new PhysicsWorld();
            RopeManager ropes = new RopeManager(world, world.Constraints);
            AnchorPoint a = AnchorPoint.CreateStatic(new Vector2F(80f, 50f));
            AnchorPoint b = AnchorPoint.CreateStatic(new Vector2F(300f, 70f));
            Rope rope = ropes.CreateRope(RopeType.Fixed, a, b, 260f, 14, RopeVisualStyle.Rope, name: "ROPE");
            Rope chain = ropes.CreateRope(RopeType.Hanging, a, null, 150f, 12, RopeVisualStyle.Chain, name: "CHAIN");
            Rope cable = ropes.CreateRope(RopeType.Hanging, b, null, 150f, 12, RopeVisualStyle.Cable, name: "CABLE");
            Assert.NotNull(rope);
            Assert.NotNull(chain);
            Assert.NotNull(cable);
            for (int i = 0; i < 60; i++)
            {
                world.Step(RopeConfig.FixedDeltaTime);
            }

            Camera2D camera = new Camera2D();
            camera.Configure(640f, 360f, new Vector2F(320f, 180f));
            UiBatch ui = new UiBatch();
            RopeRenderer.DrawRopes(ui, ropes, camera, 0.5f, Vec.Zero, 1.2f, rope.Id);
            Assert.True(ui.Count > 30);
            ui = new UiBatch();
            RopeRenderer.DrawRope(ui, rope, camera, 0f, new Vector2F(2f, 3f), 0.5f, true);
            Assert.True(ui.Count > 5);
            ui = new UiBatch();
            RopeRenderer.DrawRope(ui, chain, camera, 1f, Vec.Zero, 0.2f);
            Assert.True(ui.Count > 5);
            ui = new UiBatch();
            RopeRenderer.DrawRope(ui, cable, camera, 0.5f, Vec.Zero, 0.2f);
            Assert.True(ui.Count > 5);

            ropes.BreakRope(rope.Id);
            ui = new UiBatch();
            RopeRenderer.DrawRope(ui, rope, camera, 0.5f, Vec.Zero, 0.2f);
            Assert.True(ui.Count > 3);
            ui = new UiBatch();
            RopeRenderer.DrawRopes(ui, null, camera, 0f, Vec.Zero, 0f);
            RopeRenderer.DrawRope(ui, null, camera, 0f, Vec.Zero, 0f);
            RopeRenderer.DrawRope(null, rope, camera, 0f, Vec.Zero, 0f);
            RopeRenderer.DrawRopes(new UiBatch(), ropes, null, 0f, Vec.Zero, 0f);
            Assert.Equal(0, ui.Count);
        }

        /// <summary>
        /// Tests that ui layout should provide consistent hitboxes for menus levels lab and debug
        /// </summary>
        [Fact]
        public void UiLayout_ShouldProvideConsistentHitboxesForMenusLevelsLabAndDebug()
        {
            UiMenu main = new UiMenu(new[] { "PLAY", "LEVEL SELECT", "PHYSICS LAB", "OPTIONS", "EXIT" });
            UiMenu pause = new UiMenu(new[] { "RESUME", "RESTART", "OPTIONS", "MAIN MENU" });
            UiMenu victory = new UiMenu(new[] { "NEXT LEVEL", "REPLAY", "LEVEL SELECT", "MAIN MENU" });
            foreach (RopeScreen screen in new[] { RopeScreen.MainMenu, RopeScreen.Paused, RopeScreen.Victory })
            {
                UiMenu menu = screen == RopeScreen.MainMenu ? main : screen == RopeScreen.Paused ? pause : victory;
                float itemHeight = screen == RopeScreen.Victory ? 22f : RopeUiLayout.MenuItemHeight;
                float spacing = screen == RopeScreen.Victory ? 4f : RopeUiLayout.MenuSpacing;
                float titleHeight = screen == RopeScreen.Victory ? 28f : RopeUiLayout.MenuTitleHeight;
                for (int i = 0; i < menu.Count; i++)
                {
                    UiRect rect = UiMenu.GetItemRect(i, RopeUiLayout.MenuCenterX(screen), RopeUiLayout.MenuTopY(screen),
                        RopeUiLayout.MenuWidth, itemHeight, spacing, titleHeight);
                    Assert.Equal(i, RopeUiLayout.HitTestMenu(menu, rect.X + rect.Width * 0.5f,
                        rect.Y + rect.Height * 0.5f, screen));
                }

                Assert.Equal(-1, RopeUiLayout.HitTestMenu(menu, 5f, 5f, screen));
                Assert.Equal(-1, RopeUiLayout.HitTestMenu(null, 5f, 5f, screen));
            }

            List<RopeUiRect> cards = new List<RopeUiRect>();
            for (int i = 0; i < RopeConfig.LevelCount; i++)
            {
                RopeUiRect card = RopeUiLayout.LevelCard(i);
                Assert.True(card.X >= RopeUiLayout.LevelGrid.X && card.Y >= RopeUiLayout.LevelGrid.Y);
                Assert.True(card.Right <= RopeUiLayout.LevelGrid.Right + 0.1f);
                Assert.True(card.Bottom <= RopeUiLayout.LevelGrid.Bottom + 0.1f);
                Assert.True(card.Contains(card.CenterX, card.CenterY));
                Assert.False(card.Contains(card.Right + 1f, card.CenterY));
                foreach (RopeUiRect other in cards)
                {
                    Assert.False(card.Contains(other.CenterX, other.CenterY));
                }

                cards.Add(card);
            }

            for (int i = 0; i < 7; i++)
            {
                RopeUiRect tool = RopeUiLayout.LabToolButton(i);
                Assert.True(tool.X >= 0f && tool.Right <= RopeConfig.DesignWidth);
                Assert.True(tool.Bottom <= 36f);
            }

            for (int row = 0; row < 8; row++)
            {
                RopeUiRect rect = RopeUiLayout.LabParamRow(row);
                Assert.True(rect.X >= RopeUiLayout.LabParamPanel.X);
                Assert.True(rect.Y >= RopeUiLayout.LabParamPanel.Y);
                Assert.True(rect.Bottom <= RopeUiLayout.LabParamPanel.Bottom);
                RopeUiRect minus = RopeUiLayout.LabParamMinus(row);
                RopeUiRect plus = RopeUiLayout.LabParamPlus(row);
                Assert.True(rect.Contains(minus.CenterX, minus.CenterY));
                Assert.True(rect.Contains(plus.CenterX, plus.CenterY));
                Assert.True(minus.Right < plus.X);
                RopeUiRect option = RopeUiLayout.OptionRow(row < 4 ? row : 4);
                Assert.True(RopeUiLayout.OptionsPanel.Contains(option.CenterX, option.CenterY));
                if (row < 4)
                {
                    RopeUiRect optionMinus = RopeUiLayout.OptionMinus(row);
                    RopeUiRect optionPlus = RopeUiLayout.OptionPlus(row);
                    Assert.True(option.Contains(optionMinus.CenterX, optionMinus.CenterY));
                    Assert.True(option.Contains(optionPlus.CenterX, optionPlus.CenterY));
                    Assert.True(optionMinus.Right < optionPlus.X);
                }
            }

            for (int row = 0; row < PhysicsDebug.AllFlags.Length; row++)
            {
                RopeUiRect rect = RopeUiLayout.DebugToggleRow(row);
                Assert.True(RopeUiLayout.DebugTogglePanel.Contains(rect.CenterX, rect.CenterY));
                Assert.True(rect.Bottom <= RopeUiLayout.DebugTogglePanel.Bottom);
            }

            Assert.True(RopeUiLayout.OptionsBackButton.Contains(Center(RopeUiLayout.OptionsBackButton).X,
                Center(RopeUiLayout.OptionsBackButton).Y));
            Assert.True(RopeUiLayout.VictoryPanel.Contains(320f, 220f));
            Assert.True(RopeUiLayout.PausePanel.Contains(320f, 100f));
            Assert.True(RopeUiLayout.LabPauseButton.Right <= RopeUiLayout.LabStepButton.X);
            Assert.True(RopeUiLayout.LabStepButton.Right <= RopeUiLayout.LabResetButton.X);
            Assert.False(RopeUiLayout.LabPauseButton.Contains(-1f, -1f));
        }

        /// <summary>
        /// Tests that director should render every screen level lab panel and debug overlay
        /// </summary>
        [Fact]
        public void Director_ShouldRenderEveryScreenLevelLabPanelAndDebugOverlay()
        {
            RopeDirector director = new RopeDirector();
            RopeGame game = director.Game;
            string tempSave = Path.Combine(Path.GetTempPath(), "alis-ropebound-render", Guid.NewGuid().ToString("N"),
                "progress.txt");
            game.SaveFilePath = tempSave;
            Assert.Same(game, director.Game);
            Assert.Equal(0, director.LabParamRow);
            director.SetLabParamRow(99);
            Assert.Equal(7, director.LabParamRow);
            director.SetLabParamRow(-5);
            Assert.Equal(0, director.LabParamRow);

            foreach (string resource in ImageResources)
            {
                Assert.True(director.HasImageForTest(resource), "Missing image " + resource);
            }

            Assert.False(director.HasImageForTest("missing/nope.bmp"));
            Assert.False(director.HasImageForTest(null));
            Assert.False(director.HasImageForTest(string.Empty));

            // Main menu and options.
            UiBatch ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 20);
            game.ShowNotice("SAVE LOADED", 2f);
            game.OpenOptions(RopeScreen.MainMenu);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 10);
            game.AdjustOption(0, 0.1f);
            game.AdjustOption(3, 1f);
            game.SelectOptionsRow(2);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 10);
            game.CloseOptions();

            // Level select locked and completed states.
            game.OpenLevelSelect();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 20);
            game.Progress.CompleteLevel(0, 42.5f, 3);
            game.Progress.CompleteLevel(1, 18.25f, 2);
            game.SelectLevelCard(1);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 20);
            game.CloseLevelSelect();

            // Every campaign level and theme.
            for (int i = 0; i < RopeConfig.LevelCount; i++)
            {
                game.StartLevel(i);
                StepGame(game, 0.25f);
                ui = new UiBatch();
                director.RenderForTest(ui);
                Assert.True(ui.Count > 20, "Level " + i + " rendered too little");
                if (i == 0 || i == 7)
                {
                    game.SetDebug(true);
                    ui = new UiBatch();
                    director.RenderForTest(ui);
                    Assert.True(ui.Count > 40);
                    game.SetDebug(false);
                }

                if (i == 0)
                {
                    game.Pause();
                    ui = new UiBatch();
                    director.RenderForTest(ui);
                    Assert.True(ui.Count > 15);
                    game.Resume();
                    game.CompleteLevel();
                    ui = new UiBatch();
                    director.RenderForTest(ui);
                    Assert.True(ui.Count > 20);
                    game.VictoryMenu.Select(1);
                    game.MenuActivate();
                }
            }

            // Final level victory screen text path.
            game.StartLevel(7);
            game.CompleteLevel();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 20);
            game.ReturnToMenu();

            // Physics Lab screens/tools/panels/paused/debug.
            game.StartLab();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 20);
            foreach (LabTool tool in Enum.GetValues(typeof(LabTool)))
            {
                game.SelectLabTool(tool);
                ui = new UiBatch();
                director.RenderForTest(ui);
                Assert.True(ui.Count > 15);
            }

            game.SelectLabTool(LabTool.Rope);
            game.LabClick(180f, 120f);
            game.LabClick(300f, 140f);
            game.SelectLabTool(LabTool.Pendulum);
            game.LabClick(380f, 90f);
            game.SelectLabTool(LabTool.Box);
            game.LabClick(240f, 250f);
            game.SelectLabTool(LabTool.Weight);
            game.LabClick(350f, 250f);
            game.SelectLabTool(LabTool.Pulley);
            game.LabClick(420f, 110f);
            game.SetDebug(true);
            StepGame(game, 0.2f);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 40);
            game.SetDebug(false);
            game.ToggleLabPause();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 20);
            game.ToggleLabPause();
            director.SetLabParamRow(3);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 20);

            // Lab pause overlay and return to main menu.
            game.Pause();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 15);
            game.ReturnToMenu();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 20);
            try
            {
                string dir = Path.GetDirectoryName(tempSave);
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Tests that director should route clicks for menus options level select lab gameplay and debug
        /// </summary>
        [Fact]
        public void Director_ShouldRouteClicksForMenusOptionsLevelSelectLabGameplayAndDebug()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "alis-ropebound-click", Guid.NewGuid().ToString("N"));
            try
            {
                RopeDirector director = new RopeDirector();
                RopeGame game = director.Game;
                game.SaveFilePath = Path.Combine(tempDir, "progress.txt");

                // Main menu click mapping for every item using layout rects.
                Func<int, UiRect> mainItem = i => UiMenu.GetItemRect(i, RopeUiLayout.MenuCenterX(RopeScreen.MainMenu),
                    RopeUiLayout.MenuTopY(RopeScreen.MainMenu), RopeUiLayout.MenuWidth, RopeUiLayout.MenuItemHeight,
                    RopeUiLayout.MenuSpacing, RopeUiLayout.MenuTitleHeight);

                // OPTIONS.
                UiRect optionsItem = mainItem(3);
                director.ClickForTest(optionsItem.X + optionsItem.Width * 0.5f, optionsItem.Y + optionsItem.Height * 0.5f);
                Assert.Equal(RopeScreen.Options, game.Screen);
                RopeUiRect plus = RopeUiLayout.OptionPlus(0);
                float master = game.Settings.MasterVolume;
                director.ClickForTest(plus.CenterX, plus.CenterY);
                Assert.True(game.Settings.MasterVolume > master);
                RopeUiRect minus = RopeUiLayout.OptionMinus(1);
                float music = game.Settings.MusicVolume;
                director.ClickForTest(minus.CenterX, minus.CenterY);
                Assert.True(game.Settings.MusicVolume < music);
                bool shake = game.Settings.ScreenShake;
                RopeUiRect shakePlus = RopeUiLayout.OptionPlus(3);
                director.ClickForTest(shakePlus.CenterX, shakePlus.CenterY);
                Assert.NotEqual(shake, game.Settings.ScreenShake);
                RopeUiRect shakeRow = RopeUiLayout.OptionRow(3);
                director.ClickForTest(shakeRow.X + 4f, shakeRow.Y + 4f);
                Assert.Equal(3, game.OptionsRowIndex);
                director.ClickForTest(RopeUiLayout.OptionsBackButton.CenterX, RopeUiLayout.OptionsBackButton.CenterY);
                Assert.Equal(RopeScreen.MainMenu, game.Screen);

                // LEVEL SELECT: locked click denied, unlocked card click starts level.
                UiRect levelItem = mainItem(1);
                director.ClickForTest(levelItem.X + levelItem.Width * 0.5f, levelItem.Y + levelItem.Height * 0.5f);
                Assert.Equal(RopeScreen.LevelSelect, game.Screen);
                RopeUiRect locked = RopeUiLayout.LevelCard(4);
                director.ClickForTest(locked.CenterX, locked.CenterY);
                Assert.Equal(RopeScreen.LevelSelect, game.Screen);
                Assert.True(game.NoticeText.Contains("LOCKED"));
                RopeUiRect unlocked = RopeUiLayout.LevelCard(0);
                director.ClickForTest(unlocked.CenterX, unlocked.CenterY);
                Assert.Equal(RopeScreen.Playing, game.Screen);
                Assert.Equal(0, game.CurrentLevelIndex);

                // Gameplay pause via Escape equivalent isn't available headlessly; use game API then click resume.
                game.Pause();
                Assert.Equal(RopeScreen.Paused, game.Screen);
                UiRect resume = UiMenu.GetItemRect(0, RopeUiLayout.MenuCenterX(RopeScreen.Paused),
                    RopeUiLayout.MenuTopY(RopeScreen.Paused), RopeUiLayout.MenuWidth, RopeUiLayout.MenuItemHeight,
                    RopeUiLayout.MenuSpacing, RopeUiLayout.MenuTitleHeight);
                director.ClickForTest(resume.X + resume.Width * 0.5f, resume.Y + resume.Height * 0.5f);
                Assert.Equal(RopeScreen.Playing, game.Screen);

                // Victory menu replay click.
                game.CompleteLevel();
                Assert.Equal(RopeScreen.Victory, game.Screen);
                UiRect replay = UiMenu.GetItemRect(1, RopeUiLayout.MenuCenterX(RopeScreen.Victory),
                    RopeUiLayout.MenuTopY(RopeScreen.Victory), 248f, 22f, 4f, 28f);
                director.ClickForTest(replay.X + replay.Width * 0.5f, replay.Y + replay.Height * 0.5f);
                Assert.Equal(RopeScreen.Playing, game.Screen);
                Assert.Equal(0, game.CurrentLevelIndex);
                game.ReturnToMenu();

                // PHYSICS LAB via main menu.
                UiRect labItem = mainItem(2);
                director.ClickForTest(labItem.X + labItem.Width * 0.5f, labItem.Y + labItem.Height * 0.5f);
                Assert.Equal(RopeScreen.PhysicsLab, game.Screen);
                Assert.True(game.IsLabMode);

                // Toolbar tool button.
                RopeUiRect boxButton = RopeUiLayout.LabToolButton((int) LabTool.Box);
                director.ClickForTest(boxButton.CenterX, boxButton.CenterY);
                Assert.Equal(LabTool.Box, game.Lab.SelectedTool);

                // Parameter +/- buttons and row selection.
                float gravity = game.Lab.Gravity;
                RopeUiRect gravPlus = RopeUiLayout.LabParamPlus(0);
                director.ClickForTest(gravPlus.CenterX, gravPlus.CenterY);
                Assert.Equal(gravity + 40f, game.Lab.Gravity, 2);
                Assert.Equal(0, director.LabParamRow);
                RopeUiRect massMinus = RopeUiLayout.LabParamMinus(1);
                float mass = game.Lab.Mass;
                director.ClickForTest(massMinus.CenterX, massMinus.CenterY);
                Assert.True(game.Lab.Mass < mass);
                Assert.Equal(1, director.LabParamRow);
                RopeUiRect row3 = RopeUiLayout.LabParamRow(3);
                director.ClickForTest(row3.X + 2f, row3.Y + 2f);
                Assert.Equal(3, director.LabParamRow);

                // Pause/step/reset buttons.
                director.ClickForTest(RopeUiLayout.LabPauseButton.CenterX, RopeUiLayout.LabPauseButton.CenterY);
                Assert.True(game.Lab.Paused);
                float time = game.World.Time;
                director.ClickForTest(RopeUiLayout.LabStepButton.CenterX, RopeUiLayout.LabStepButton.CenterY);
                Assert.Equal(time + RopeConfig.FixedDeltaTime, game.World.Time, 3);
                director.ClickForTest(RopeUiLayout.LabResetButton.CenterX, RopeUiLayout.LabResetButton.CenterY);
                Assert.False(game.Lab.Paused);
                Assert.Equal(0f, game.World.Time, 4);
                Assert.Equal(LabTool.Rope, game.Lab.SelectedTool);

                // Debug overlay toggle rows clickable on top of lab/gameplay.
                game.SetDebug(true);
                game.Debug.ResetAllOn();
                RopeUiRect debugRow = RopeUiLayout.DebugToggleRow(0);
                director.ClickForTest(debugRow.CenterX, debugRow.CenterY);
                Assert.False(game.IsDebugFlagEnabled(PhysicsDebug.AllFlags[0]));
                director.ClickForTest(debugRow.CenterX, debugRow.CenterY);
                Assert.True(game.IsDebugFlagEnabled(PhysicsDebug.AllFlags[0]));
                game.SetDebug(false);

                // Lab world click builds a rope via toolbar-picked rope tool and two world clicks.
                RopeUiRect ropeButton = RopeUiLayout.LabToolButton((int) LabTool.Rope);
                director.ClickForTest(ropeButton.CenterX, ropeButton.CenterY);
                Assert.Equal(LabTool.Rope, game.Lab.SelectedTool);
                director.ClickForTest(200f, 150f);
                Assert.True(game.Lab.HasPendingRopeStart);
                director.ClickForTest(320f, 150f);
                Assert.Single(game.Ropes.Ropes);
                Assert.True(game.Lab.Anchors.Count >= 2);

                // Main menu EXIT click.
                game.ReturnToMenu();
                UiRect exitItem = mainItem(4);
                director.ClickForTest(exitItem.X + exitItem.Width * 0.5f, exitItem.Y + exitItem.Height * 0.5f);
                Assert.True(game.ExitRequested);
            }
            finally
            {
                try
                {
                    if (Directory.Exists(tempDir))
                    {
                        Directory.Delete(tempDir, true);
                    }
                }
                catch (Exception)
                {
                }
            }
        }

        /// <summary>
        /// Tests that assets should contain all referenced bmp and wav files with valid headers
        /// </summary>
        [Fact]
        public void Assets_ShouldContainAllReferencedBmpAndWavFilesWithValidHeaders()
        {
            using Stream stream = typeof(RopeGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(stream);
            using ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read);
            Dictionary<string, ZipArchiveEntry> entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
            List<ZipArchiveEntry> files = new List<ZipArchiveEntry>();
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                string name = entry.FullName.Replace('\\', '/');
                entries[name] = entry;
                entries[entry.Name] = entry;
                if (!string.IsNullOrEmpty(entry.Name))
                {
                    files.Add(entry);
                }
            }

            Assert.Equal(78, files.Count);
            AudioLibrary library = RopeAudioCatalog.BuildLibrary();
            foreach (string image in ImageResources)
            {
                RequireAsset(entries, image);
                ZipArchiveEntry entry = entries[image];
                using Stream imageStream = entry.Open();
                using BinaryReader reader = new BinaryReader(imageStream);
                Assert.Equal((byte) 'B', reader.ReadByte());
                Assert.Equal((byte) 'M', reader.ReadByte());
                reader.ReadInt32();
                reader.ReadInt16();
                reader.ReadInt16();
                int offset = reader.ReadInt32();
                int dibSize = reader.ReadInt32();
                int width = reader.ReadInt32();
                int height = reader.ReadInt32();
                reader.ReadInt16();
                short bpp = reader.ReadInt16();
                Assert.Equal(54, offset);
                Assert.Equal(40, dibSize);
                Assert.True(width > 0 && height > 0, "Invalid BMP dimensions: " + image);
                Assert.Equal(32, bpp);
                Assert.Equal(54L + width * height * 4L, entry.Length);
                if (image.StartsWith("Characters/", StringComparison.Ordinal))
                {
                    Assert.Equal(96, width);
                    Assert.Equal(64, height);
                }
            }

            Assert.Equal(56, ImageResources.Length);
            Assert.Equal(56, ImageResources.Distinct().Count());
            foreach (string id in AudioIds)
            {
                Assert.True(library.TryGet(id, out AudioClip clip));
                RequireAsset(entries, clip.Resource);
                ZipArchiveEntry entry = entries[clip.Resource.Replace('\\', '/')];
                using Stream audioStream = entry.Open();
                using BinaryReader reader = new BinaryReader(audioStream);
                string riff = Encoding.ASCII.GetString(reader.ReadBytes(4));
                reader.ReadInt32();
                string wave = Encoding.ASCII.GetString(reader.ReadBytes(4));
                string fmt = Encoding.ASCII.GetString(reader.ReadBytes(4));
                int fmtSize = reader.ReadInt32();
                short format = reader.ReadInt16();
                short channels = reader.ReadInt16();
                int sampleRate = reader.ReadInt32();
                int byteRate = reader.ReadInt32();
                short blockAlign = reader.ReadInt16();
                short bits = reader.ReadInt16();
                Assert.Equal("RIFF", riff);
                Assert.Equal("WAVE", wave);
                Assert.Equal("fmt ", fmt);
                Assert.Equal(16, fmtSize);
                Assert.Equal(1, format);
                Assert.Equal(1, channels);
                Assert.Equal(22050, sampleRate);
                Assert.Equal(44100, byteRate);
                Assert.Equal(2, blockAlign);
                Assert.Equal(16, bits);
                Assert.True(entry.Length > 44, "WAV should contain samples: " + clip.Resource);
                Assert.Equal(0, (entry.Length - 44) % 2);
            }

            Assert.Equal(22, library.Count);
            Assert.Equal(22, AudioIds.Distinct().Count());
            Assert.All(files, e => Assert.True(e.Length > 0, "Zero-byte asset: " + e.FullName));
            Assert.All(files, e => Assert.True(
                e.Name.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase) ||
                e.Name.EndsWith(".wav", StringComparison.OrdinalIgnoreCase),
                "Unexpected asset type: " + e.FullName));
            int bmpCount = files.Count(e => e.Name.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase));
            int wavCount = files.Count(e => e.Name.EndsWith(".wav", StringComparison.OrdinalIgnoreCase));
            Assert.Equal(56, bmpCount);
            Assert.Equal(22, wavCount);
        }

        /// <summary>
        /// Requires the asset using the specified entries
        /// </summary>
        /// <param name="entries">The entries</param>
        /// <param name="resource">The resource</param>
        private static void RequireAsset(Dictionary<string, ZipArchiveEntry> entries, string resource)
        {
            Assert.False(string.IsNullOrWhiteSpace(resource));
            string normalized = resource.Replace('\\', '/');
            Assert.True(entries.ContainsKey(normalized), "Missing embedded asset: " + resource);
            Assert.True(entries[normalized].Length > 0, "Empty embedded asset: " + resource);
        }
    }
}
