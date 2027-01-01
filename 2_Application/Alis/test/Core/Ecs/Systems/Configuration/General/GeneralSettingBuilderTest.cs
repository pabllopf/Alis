// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GeneralSettingBuilderTest.cs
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

using Alis.Builder.Core.Ecs.System.ConfigurationBuilders.General;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Ecs.Systems.Configuration.General;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Configuration.General
{
    /// <summary>
    /// The general setting builder test class
    /// </summary>
    public class GeneralSettingBuilderTest
    {
        /// <summary>
        /// Tests that constructor no args creates builder
        /// </summary>
        [Fact]
        public void Constructor_NoArgs_CreatesBuilder()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();
            Assert.NotNull(builder);
        }

        /// <summary>
        /// Tests that build returns general setting instance
        /// </summary>
        [Fact]
        public void Build_ReturnsGeneralSettingInstance()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();
            GeneralSetting result = builder.Build();
        }

        /// <summary>
        /// Tests that name sets name returns builder
        /// </summary>
        [Fact]
        public void Name_SetsName_ReturnsBuilder()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();
            GeneralSettingBuilder result = builder.Name("TestApp");
            Assert.Same(builder, result);
        }

        /// <summary>
        /// Tests that version sets version returns builder
        /// </summary>
        [Fact]
        public void Version_SetsVersion_ReturnsBuilder()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();
            GeneralSettingBuilder result = builder.Version("1.0.0");
            Assert.Same(builder, result);
        }

        /// <summary>
        /// Tests that author sets author returns builder
        /// </summary>
        [Fact]
        public void Author_SetsAuthor_ReturnsBuilder()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();
            GeneralSettingBuilder result = builder.Author("Pablo");
            Assert.Same(builder, result);
        }

        /// <summary>
        /// Tests that description sets description returns builder
        /// </summary>
        [Fact]
        public void Description_SetsDescription_ReturnsBuilder()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();
            GeneralSettingBuilder result = builder.Description("A test app");
            Assert.Same(builder, result);
        }

        /// <summary>
        /// Tests that license sets license returns builder
        /// </summary>
        [Fact]
        public void License_SetsLicense_ReturnsBuilder()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();
            GeneralSettingBuilder result = builder.License("MIT");
            Assert.Same(builder, result);
        }

        /// <summary>
        /// Tests that icon sets icon returns builder
        /// </summary>
        [Fact]
        public void Icon_SetsIcon_ReturnsBuilder()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();
            GeneralSettingBuilder result = builder.Icon("icon.png");
            Assert.Same(builder, result);
        }

        /// <summary>
        /// Tests that debug sets debug returns builder
        /// </summary>
        [Fact]
        public void Debug_SetsDebug_ReturnsBuilder()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();
            GeneralSettingBuilder result = builder.Debug(true);
            Assert.Same(builder, result);
        }

        /// <summary>
        /// Tests that ShowAlisBanner sets the option and returns the builder
        /// </summary>
        [Fact]
        public void ShowAlisBanner_SetsOption_ReturnsBuilder()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();

            GeneralSettingBuilder result = builder.ShowAlisBanner(false);
            GeneralSetting setting = builder.Build();

            Assert.Same(builder, result);
            Assert.False(setting.ShowAlisBanner);
        }

        /// <summary>
        /// Tests that AlisBannerBackgroundColor sets the background color and returns the builder
        /// </summary>
        [Fact]
        public void AlisBannerBackgroundColor_SetsColor_ReturnsBuilder()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();
            Color color = new Color(12, 34, 56, 255);

            GeneralSettingBuilder result = builder.AlisBannerBackgroundColor(color);
            GeneralSetting setting = builder.Build();

            Assert.Same(builder, result);
            Assert.Equal(color, setting.AlisBannerBackgroundColor);
        }

        /// <summary>
        /// Tests that AlisBannerForegroundColor sets the logo and text color and returns the builder
        /// </summary>
        [Fact]
        public void AlisBannerForegroundColor_SetsColor_ReturnsBuilder()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();
            Color color = new Color(200, 150, 100, 255);

            GeneralSettingBuilder result = builder.AlisBannerForegroundColor(color);
            GeneralSetting setting = builder.Build();

            Assert.Same(builder, result);
            Assert.Equal(color, setting.AlisBannerForegroundColor);
        }

        /// <summary>
        /// Tests that AlisBannerDuration sets the duration and returns the builder
        /// </summary>
        [Fact]
        public void AlisBannerDuration_SetsDuration_ReturnsBuilder()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();

            GeneralSettingBuilder result = builder.AlisBannerDuration(2.25f);
            GeneralSetting setting = builder.Build();

            Assert.Same(builder, result);
            Assert.Equal(2.25f, setting.AlisBannerDuration);
        }

        /// <summary>
        /// Tests that chaining all properties creates general setting
        /// </summary>
        [Fact]
        public void ChainingAllProperties_CreatesGeneralSetting()
        {
            GeneralSettingBuilder builder = new GeneralSettingBuilder();
            GeneralSetting result = builder
                .Name("App")
                .Version("1.0")
                .Author("Test")
                .Description("Desc")
                .License("MIT")
                .Icon("icon.png")
                .Debug(true)
                .ShowAlisBanner(false)
                .AlisBannerBackgroundColor(Color.Red)
                .AlisBannerForegroundColor(Color.White)
                .AlisBannerDuration(4.5f)
                .Build();
            Assert.False(result.ShowAlisBanner);
            Assert.Equal(Color.Red, result.AlisBannerBackgroundColor);
            Assert.Equal(Color.White, result.AlisBannerForegroundColor);
            Assert.Equal(4.5f, result.AlisBannerDuration);
        }
    }
}
