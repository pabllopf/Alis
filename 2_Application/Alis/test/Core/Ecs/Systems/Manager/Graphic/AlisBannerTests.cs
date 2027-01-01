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
using Alis.Builder.Core.Ecs.System;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Configuration.General;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>
    ///     Tests for the default "Made with Alis" launch banner and its opt-out option.
    /// </summary>
    public class AlisBannerTests
    {
        /// <summary>
        ///     Verifies that the banner opacity fades in, holds and fades out within its window.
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
        ///     Verifies that rendering inside the visible window queues panel geometry and the banner text.
        /// </summary>
        [Fact]
        public void Render_WhenVisible_ShouldQueueBannerTextAndGeometry()
        {
            Func<string, string> previousTranslator = UiBatch.TextTranslator;
            try
            {
                UiBatch.TextTranslator = null;
                UiBatch ui = new UiBatch();

                AlisBanner.Render(ui, 1280, 720, 1f);

                Assert.True(ui.Rects.Count >= 4);
                UiText bannerText = Assert.Single(ui.Texts);
                Assert.Equal(AlisBanner.DefaultText, bannerText.Text);
                Assert.Equal(UiTextAlign.Center, bannerText.Align);
            }
            finally
            {
                UiBatch.TextTranslator = previousTranslator;
            }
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
        ///     Verifies that the graphic manager queues the banner by default after frame time elapses.
        /// </summary>
        [Fact]
        public void UpdateAlisBanner_WhenEnabled_ShouldQueueBanner()
        {
            Func<string, string> previousTranslator = UiBatch.TextTranslator;
            try
            {
                UiBatch.TextTranslator = null;
                Context context = new Context(new Setting());
                context.TimeManager.UnscaledDeltaTime = 0.5f;
                GraphicManager manager = new GraphicManager(context);

                manager.UpdateAlisBanner(1280, 720);

                Assert.Equal(AlisBanner.DefaultText, Assert.Single(manager.AlisBannerBatch.Texts).Text);
                Assert.True(manager.AlisBannerBatch.Rects.Count >= 4);
                Assert.Equal(0, context.Ui.Count);
            }
            finally
            {
                UiBatch.TextTranslator = previousTranslator;
            }
        }

        /// <summary>
        ///     Verifies that no banner is queued on the initial zero-delta frame.
        /// </summary>
        [Fact]
        public void UpdateAlisBanner_WithZeroDelta_ShouldNotQueueBanner()
        {
            Context context = new Context(new Setting());
            GraphicManager manager = new GraphicManager(context);

            manager.UpdateAlisBanner(1280, 720);

            Assert.Equal(0, manager.AlisBannerBatch.Count);
            Assert.Equal(0, context.Ui.Count);
        }

        /// <summary>
        ///     Verifies that the banner is not queued when the option is disabled.
        /// </summary>
        [Fact]
        public void UpdateAlisBanner_WhenDisabled_ShouldNotQueueBanner()
        {
            Setting setting = new Setting
            {
                General = new GeneralSetting { ShowAlisBanner = false }
            };
            Context context = new Context(setting);
            context.TimeManager.UnscaledDeltaTime = 0.5f;
            GraphicManager manager = new GraphicManager(context);

            manager.UpdateAlisBanner(1280, 720);

            Assert.Equal(0, manager.AlisBannerBatch.Count);
            Assert.Equal(0, context.Ui.Count);
        }

        /// <summary>
        ///     Verifies that the banner stops being queued after its display duration.
        /// </summary>
        [Fact]
        public void UpdateAlisBanner_AfterDuration_ShouldStopQueueingBanner()
        {
            Context context = new Context(new Setting());
            context.TimeManager.UnscaledDeltaTime = AlisBanner.DefaultDuration + 1f;
            GraphicManager manager = new GraphicManager(context);

            manager.UpdateAlisBanner(1280, 720);

            Assert.Equal(0, manager.AlisBannerBatch.Count);
            Assert.Equal(0, context.Ui.Count);
        }

        /// <summary>
        ///     Verifies that the fluent settings builder can disable the launch banner.
        /// </summary>
        [Fact]
        public void VideoGameBuilder_Settings_ShouldAllowDisablingBanner()
        {
            VideoGameBuilder builder = new VideoGameBuilder();

            builder.Settings(settings => settings.General(general => general.ShowAlisBanner(false)));

            Assert.False(builder.Build().Context.Setting.General.ShowAlisBanner);
        }
    }
}