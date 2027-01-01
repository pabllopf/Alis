// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AlisBannerTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Builder.Core.Ecs.System;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Fluent.Components;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Configuration.General;
using Alis.Core.Ecs.Systems.Configuration.Graphic;
using Alis.Core.Ecs.Systems.Manager;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>
    ///     Tests for the Alis startup splash, its configurable timing/colors, centered logo and
    ///     anti-aliased wordmark, and the pre-game presentation order.
    /// </summary>
    public class AlisBannerTests
    {
        /// <summary>
        ///     Verifies that the splash opacity fades in, holds and fades out within its window.
        /// </summary>
        [Fact]
        public void ResolveOpacity_ShouldFadeInAndOutWithinDuration()
        {
            Assert.Equal(0f, AlisBanner.ResolveOpacity(0f));
            Assert.Equal(0f, AlisBanner.ResolveOpacity(-1f));
            Assert.Equal(0f, AlisBanner.ResolveOpacity(AlisBanner.DefaultDuration));
            Assert.Equal(0f, AlisBanner.ResolveOpacity(AlisBanner.DefaultDuration + 1f));
            Assert.True(AlisBanner.ResolveOpacity(AlisBanner.FadeInDuration * 0.5f) > 0f);
            Assert.Equal(1f, AlisBanner.ResolveOpacity(AlisBanner.DefaultDuration * 0.5f));
            Assert.True(AlisBanner.ResolveOpacity(AlisBanner.DefaultDuration - AlisBanner.FadeOutDuration * 0.5f) < 1f);
        }

        /// <summary>
        ///     Verifies that a custom splash duration controls the visible window boundaries.
        /// </summary>
        [Fact]
        public void ResolveOpacity_WithCustomDuration_ShouldUseConfiguredWindow()
        {
            Assert.Equal(0f, AlisBanner.ResolveOpacity(0f, 2f));
            Assert.Equal(0f, AlisBanner.ResolveOpacity(2f, 2f));
            Assert.True(AlisBanner.ResolveOpacity(0.5f, 2f) > 0f);
            Assert.Equal(1f, AlisBanner.ResolveOpacity(1f, 2f));
            Assert.True(AlisBanner.ResolveOpacity(1.9f, 2f) < 1f);
            Assert.Equal(0f, AlisBanner.ResolveOpacity(1f, 0f));
        }

        /// <summary>
        ///     Verifies that rendering uses a full-screen black background and centered white
        ///     smooth logo and wordmark images by default.
        /// </summary>
        [Fact]
        public void Render_WithDefaults_ShouldFillBackgroundAndCenterWhiteLogoAndWordmark()
        {
            UiBatch ui = new UiBatch();

            AlisBanner.Render(ui, 1280, 720, 1f);

            UiRect background = Assert.Single(ui.Rects);
            Assert.Equal(0f, background.X);
            Assert.Equal(0f, background.Y);
            Assert.Equal(1280f, background.Width);
            Assert.Equal(720f, background.Height);
            Assert.Equal(Color.Black, background.Color);

            Assert.Equal(2, ui.Images.Count);
            UiImage logo = ui.Images[0];
            UiImage wordmark = ui.Images[1];
            Assert.Equal(Color.White, logo.Tint);
            Assert.Equal(Color.White, wordmark.Tint);
            Assert.True(logo.Smooth);
            Assert.True(wordmark.Smooth);
            Assert.Equal(logo.Width, logo.Height);
            Assert.True(wordmark.Height < logo.Height);
            Assert.Equal(AlisBannerWordmark.Width / (float) AlisBannerWordmark.Height, wordmark.Width / wordmark.Height, 3);
            float gap = wordmark.X - (logo.X + logo.Width);
            Assert.InRange(gap, -0.01f, 0.01f);

            float logoInset = logo.Width * (12f / 160f);
            float wordmarkInset = wordmark.Width * (3f / 320f);
            float visualLeft = logo.X + logoInset;
            float visualRight = wordmark.X + wordmark.Width - wordmarkInset;
            Assert.InRange(visualLeft, (1280f - visualRight) - 0.5f, (1280f - visualRight) + 0.5f);
            Assert.InRange(logo.Y + logo.Height * (81.5f / 160f), 359.5f, 360.5f);
            Assert.InRange(wordmark.Y + wordmark.Height * 0.5f, 359.5f, 360.5f);
            Assert.Equal(0, ui.Texts.Count);
        }

        /// <summary>
        ///     Verifies that custom background and foreground colors are applied to both images.
        /// </summary>
        [Fact]
        public void Render_WithCustomColors_ShouldApplyBackgroundAndForeground()
        {
            UiBatch ui = new UiBatch();
            Color background = new Color(10, 20, 30, 255);
            Color foreground = new Color(200, 150, 100, 255);

            AlisBanner.Render(ui, 1280, 720, 1f, background, foreground);

            Assert.Equal(background, Assert.Single(ui.Rects).Color);
            Assert.Equal(foreground, ui.Images[0].Tint);
            Assert.Equal(foreground, ui.Images[1].Tint);
        }

        /// <summary>
        ///     Verifies that custom duration controls when the splash queues commands.
        /// </summary>
        [Fact]
        public void Render_WithCustomDuration_ShouldRespectVisibleWindow()
        {
            UiBatch ui = new UiBatch();

            AlisBanner.Render(ui, 1280, 720, 1f, 2f, Color.Black, Color.White);
            Assert.True(ui.Count > 0);

            ui.Clear();
            AlisBanner.Render(ui, 1280, 720, 2f, 2f, Color.Black, Color.White);
            Assert.Equal(0, ui.Count);
        }

        /// <summary>
        ///     Verifies that rendering outside the visible window or with invalid inputs queues nothing.
        /// </summary>
        [Fact]
        public void Render_WhenOutsideWindowOrInvalid_ShouldNotQueueCommands()
        {
            UiBatch ui = new UiBatch();

            AlisBanner.Render(ui, 1280, 720, 0f);
            AlisBanner.Render(ui, 1280, 720, AlisBanner.DefaultDuration);
            AlisBanner.Render(ui, 0, 720, 1f);
            AlisBanner.Render(ui, 1280, 0, 1f);
            AlisBanner.Render(null, 1280, 720, 1f);

            Assert.Equal(0, ui.Count);
        }

        /// <summary>
        ///     Verifies that the graphic manager builds the default splash with configured colors.
        /// </summary>
        [Fact]
        public void QueueSplashFrame_WhenEnabled_ShouldUseDefaultColors()
        {
            Context context = new Context(new Setting());
            GraphicManager manager = new GraphicManager(context);

            manager.QueueSplashFrame(1280, 720, 1f, AlisBanner.DefaultDuration);

            Assert.Equal(Color.Black, Assert.Single(manager.AlisBannerBatch.Rects).Color);
            Assert.Equal(2, manager.AlisBannerBatch.Images.Count);
            Assert.Equal(Color.White, manager.AlisBannerBatch.Images[0].Tint);
            Assert.Equal(Color.White, manager.AlisBannerBatch.Images[1].Tint);
        }

        /// <summary>
        ///     Verifies that the graphic manager forwards configured splash colors and duration.
        /// </summary>
        [Fact]
        public void QueueSplashFrame_WithConfiguredOptions_ShouldUseSettingColorsAndDuration()
        {
            Color background = new Color(30, 40, 50, 255);
            Color foreground = new Color(240, 230, 220, 255);
            Context context = new Context(new Setting
            {
                General = new GeneralSetting
                {
                    AlisBannerBackgroundColor = background,
                    AlisBannerForegroundColor = foreground,
                    AlisBannerDuration = 2f
                }
            });
            GraphicManager manager = new GraphicManager(context);

            manager.QueueSplashFrame(1280, 720, 1f, 2f);

            Assert.Equal(background, Assert.Single(manager.AlisBannerBatch.Rects).Color);
            Assert.Equal(foreground, manager.AlisBannerBatch.Images[0].Tint);
            Assert.Equal(foreground, manager.AlisBannerBatch.Images[1].Tint);

            manager.QueueSplashFrame(1280, 720, 1.95f, 2f);
            Assert.InRange(Assert.Single(manager.AlisBannerBatch.Rects).Color.A, (byte) 1, (byte) 120);
        }

        /// <summary>
        ///     Verifies that no splash is queued when disabled or when duration is non-positive.
        /// </summary>
        [Fact]
        public void QueueSplashFrame_WhenDisabledOrZeroDuration_ShouldNotQueueCommands()
        {
            Context disabledContext = new Context(new Setting
            {
                General = new GeneralSetting { ShowAlisBanner = false }
            });
            GraphicManager disabledManager = new GraphicManager(disabledContext);
            disabledManager.QueueSplashFrame(1280, 720, 1f, 3f);
            Assert.Equal(0, disabledManager.AlisBannerBatch.Count);

            Context zeroDurationContext = new Context(new Setting());
            GraphicManager zeroDurationManager = new GraphicManager(zeroDurationContext);
            zeroDurationManager.QueueSplashFrame(1280, 720, 1f, 0f);
            Assert.Equal(0, zeroDurationManager.AlisBannerBatch.Count);
        }

        /// <summary>
        ///     Verifies that the embedded logo and wordmark masks decode to white smooth images.
        /// </summary>
        [Fact]
        public void EmbeddedMasks_ShouldDecodeWhiteImagesWithVisibleCoverage()
        {
            Assert.Equal(160, AlisBannerLogo.Width);
            Assert.Equal(160, AlisBannerLogo.Height);
            Assert.Equal(320, AlisBannerWordmark.Width);
            Assert.Equal(140, AlisBannerWordmark.Height);

            AssertWhiteCoverage(AlisBannerLogo.Texture);
            AssertWhiteCoverage(AlisBannerWordmark.Texture);
        }

        /// <summary>
        ///     Verifies that the smooth flag is preserved when the UI batch is scaled.
        /// </summary>
        [Fact]
        public void UiBatch_WithSmoothImage_ShouldPreserveFlagThroughScale()
        {
            Alis.Core.Graphic.Image image = Alis.Core.Graphic.Image.FromRgba(1, 1,
                new byte[] { 255, 255, 255, 255 });
            UiBatch ui = new UiBatch();

            ui.Image(image, 0f, 0f, 10f, 10f, Color.White, 0f, true);
            ui.Scale(2f);

            UiImage command = Assert.Single(ui.Images);
            Assert.True(command.Smooth);
            Assert.Equal(20f, command.Width);
        }

        /// <summary>
        ///     Verifies that the runtime shows the splash before initializing scenes or game
        ///     components and then starts the game normally.
        /// </summary>
        [Fact]
        public void Run_ShouldPresentSplashBeforeStartingSceneComponents()
        {
            ContextHandler handler = CreateSplashRunHandler(out SplashSpyGraphicManager spyManager,
                out StartupSpyComponent spyComponent, true, 3f);

            handler.Run();

            Assert.True(spyManager.SplashFrameCount > 0);
            Assert.True(spyManager.SawGameStartAfterSplash);
            Assert.True(spyComponent.Started);
            Assert.False(spyManager.StartedBeforeSplash);
        }

        /// <summary>
        ///     Verifies that disabling the splash skips splash presentation and starts the game immediately.
        /// </summary>
        [Fact]
        public void Run_WhenSplashDisabled_ShouldStartGameWithoutSplashFrames()
        {
            ContextHandler handler = CreateSplashRunHandler(out SplashSpyGraphicManager spyManager,
                out StartupSpyComponent spyComponent, false, 3f);

            handler.Run();

            Assert.Equal(0, spyManager.SplashFrameCount);
            Assert.True(spyComponent.Started);
        }

        /// <summary>
        ///     Verifies that the fluent settings builder can configure the splash duration.
        /// </summary>
        [Fact]
        public void VideoGameBuilder_Settings_ShouldAllowConfiguringSplash()
        {
            Color background = new Color(1, 2, 3, 255);
            Color foreground = new Color(4, 5, 6, 255);
            VideoGameBuilder builder = new VideoGameBuilder();

            builder.Settings(settings => settings.General(general => general
                .ShowAlisBanner(false)
                .AlisBannerBackgroundColor(background)
                .AlisBannerForegroundColor(foreground)
                .AlisBannerDuration(1.75f)));

            GeneralSetting general = builder.Build().Context.Setting.General;
            Assert.False(general.ShowAlisBanner);
            Assert.Equal(background, general.AlisBannerBackgroundColor);
            Assert.Equal(foreground, general.AlisBannerForegroundColor);
            Assert.Equal(1.75f, general.AlisBannerDuration);
        }

        /// <summary>
        ///     Asserts that an embedded mask image contains white RGB pixels and visible alpha coverage.
        /// </summary>
        /// <param name="image">Decoded mask image.</param>
        private static void AssertWhiteCoverage(Alis.Core.Graphic.Image image)
        {
            int opaquePixels = 0;
            for (int i = 0; i < image.Data.Length; i += 4)
            {
                Assert.Equal((byte) 255, image.Data[i]);
                Assert.Equal((byte) 255, image.Data[i + 1]);
                Assert.Equal((byte) 255, image.Data[i + 2]);
                if (image.Data[i + 3] > 0)
                {
                    opaquePixels++;
                }
            }

            Assert.True(opaquePixels > 0);
        }

        /// <summary>
        ///     Creates a context handler with a fake graphic manager that presents two splash
        ///     frames and exits after the first gameplay frame.
        /// </summary>
        /// <param name="manager">Fake graphic manager installed in the context.</param>
        /// <param name="component">Scene component used to observe the start callback.</param>
        /// <param name="showSplash">Whether the splash option is enabled.</param>
        /// <param name="duration">Configured splash duration.</param>
        /// <returns>The prepared context handler.</returns>
        private static ContextHandler CreateSplashRunHandler(out SplashSpyGraphicManager manager,
            out StartupSpyComponent component, bool showSplash, float duration)
        {
            Setting setting = new Setting
            {
                General = new GeneralSetting
                {
                    ShowAlisBanner = showSplash,
                    AlisBannerDuration = duration
                },
                Graphic = new GraphicSetting { TargetFrames = 0.0, PreviewMode = false }
            };
            Context context = new Context(setting);
            component = new StartupSpyComponent();
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene();
            scene.Create(in component);
            context.SceneManager.AddScene(scene);
            context.SceneManager.CurrentWorld = scene;
            manager = new SplashSpyGraphicManager(context, component);
            int index = context.InternalRuntime.runtimes.FindIndex(item => item is GraphicManager);
            context.InternalRuntime.runtimes[index] = manager;
            context.InternalRuntime._cachedItems[typeof(GraphicManager)] = manager;
            return new ContextHandler(context);
        }

        /// <summary>
        ///     Scene component that records whether its OnStart callback has been invoked.
        /// </summary>
        internal sealed class StartupSpyComponent : IOnStart
        {
            /// <summary>Gets whether OnStart has been invoked.</summary>
            public bool Started { get; private set; }

            /// <summary>Records the OnStart callback.</summary>
            /// <param name="self">Owner entity.</param>
            public void OnStart(IGameObject self) => Started = true;
        }

        /// <summary>
        ///     Fake graphic manager that simulates splash frames and exits after the first gameplay draw.
        /// </summary>
        internal sealed class SplashSpyGraphicManager : GraphicManager
        {
            /// <summary>Scene component observing game startup.</summary>
            private readonly StartupSpyComponent _component;

            /// <summary>Initializes the fake manager.</summary>
            /// <param name="context">Owning context.</param>
            /// <param name="component">Scene component observing startup.</param>
            public SplashSpyGraphicManager(Context context, StartupSpyComponent component) : base(context)
            {
                _component = component;
            }

            /// <summary>Gets the number of splash frames presented.</summary>
            public int SplashFrameCount { get; private set; }

            /// <summary>Gets whether the game component had already started during splash presentation.</summary>
            public bool StartedBeforeSplash { get; private set; }

            /// <summary>Gets whether the first gameplay draw happened after the component started.</summary>
            public bool SawGameStartAfterSplash { get; private set; }

            /// <summary>Allows splash presentation in the fake manager.</summary>
            internal override bool CanPresentSplash => true;

            /// <summary>Counts native initialization calls.</summary>
            public override void OnInit()
            {
            }

            /// <summary>Simulates two splash frames before completing.</summary>
            /// <param name="elapsedSeconds">Elapsed splash seconds.</param>
            /// <param name="durationSeconds">Configured duration.</param>
            /// <returns>True while another splash frame is required.</returns>
            internal override bool PresentSplashFrame(float elapsedSeconds, float durationSeconds)
            {
                SplashFrameCount++;
                if (_component.Started)
                {
                    StartedBeforeSplash = true;
                }

                return SplashFrameCount < 2;
            }

            /// <summary>Exits after verifying the first gameplay frame starts the component.</summary>
            public override void OnDraw()
            {
                SawGameStartAfterSplash = _component.Started;
                Context.Exit();
            }
        }
    }
}