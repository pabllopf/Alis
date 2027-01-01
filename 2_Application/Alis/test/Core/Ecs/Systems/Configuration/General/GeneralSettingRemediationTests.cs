using System.Collections.Generic;
using Alis.Core.Aspect.Data.Json;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Ecs.Systems.Configuration.General;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Configuration.General
{
    /// <summary>
    ///     Covers remaining color parsing branches of <see cref="GeneralSetting" />.
    /// </summary>
    public class GeneralSettingRemediationTests
    {
        /// <summary>
        ///     Verifies any malformed color component falls back to the default splash colors.
        /// </summary>
        /// <param name="value">Malformed color string.</param>
        [Theory]
        [InlineData("x,2,3,4")]
        [InlineData("1,x,3,4")]
        [InlineData("1,2,x,4")]
        [InlineData("1,2,3,x")]
        [InlineData("1,2,3,999")]
        [InlineData("-1,2,3,4")]
        public void CreateFromProperties_WithMalformedColorComponent_UsesFallbacks(string value)
        {
            Dictionary<string, string> properties = new Dictionary<string, string>
            {
                { "AlisBannerBackgroundColor", value },
                { "AlisBannerForegroundColor", value }
            };

            GeneralSetting result = ((IJsonDesSerializable<GeneralSetting>) new GeneralSetting())
                .CreateFromProperties(properties);

            Assert.Equal(Color.Black, result.AlisBannerBackgroundColor);
            Assert.Equal(Color.White, result.AlisBannerForegroundColor);
        }

        /// <summary>
        ///     Verifies padded color components are trimmed and parsed successfully.
        /// </summary>
        [Fact]
        public void CreateFromProperties_WithPaddedColorComponents_ParsesColor()
        {
            Dictionary<string, string> properties = new Dictionary<string, string>
            {
                { "AlisBannerBackgroundColor", " 1 , 2 , 3 , 4 " },
                { "AlisBannerForegroundColor", " 5 , 6 , 7 , 8 " }
            };

            GeneralSetting result = ((IJsonDesSerializable<GeneralSetting>) new GeneralSetting())
                .CreateFromProperties(properties);

            Assert.Equal(new Color(1, 2, 3, 4), result.AlisBannerBackgroundColor);
            Assert.Equal(new Color(5, 6, 7, 8), result.AlisBannerForegroundColor);
        }
    }
}
