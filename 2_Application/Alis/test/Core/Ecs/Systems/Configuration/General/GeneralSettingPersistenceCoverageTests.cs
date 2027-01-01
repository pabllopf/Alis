// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GeneralSettingPersistenceCoverageTests.cs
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
using System.IO;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Ecs.Systems.Configuration.General;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Configuration.General
{
    /// <summary>
    ///     Covers persistence of <see cref="GeneralSetting" /> through its internal save and load helpers.
    /// </summary>
    public class GeneralSettingPersistenceCoverageTests
    {
        /// <summary>
        ///     Verifies save and load round-trip the configured general settings in an isolated directory.
        /// </summary>
        [Fact]
        public void SaveAndLoad_RoundTripsGeneralSetting()
        {
            string previousDirectory = Environment.CurrentDirectory;
            string directory = Path.Combine(Path.GetTempPath(), "alis-general-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                Environment.CurrentDirectory = directory;
                GeneralSetting original = new GeneralSetting
                {
                    Debug = true,
                    Name = "Custom Game",
                    Description = "Custom description",
                    Version = "2.3.4",
                    Author = "Author",
                    License = "MIT",
                    Icon = "icon.bmp",
                    ShowAlisBanner = false,
                    AlisBannerBackgroundColor = new Color(1, 2, 3, 4),
                    AlisBannerForegroundColor = new Color(5, 6, 7, 8),
                    AlisBannerDuration = 1.5f
                };

                original.OnSave();
                Assert.True(File.Exists(Path.Combine(directory, "Data", "GeneralSetting.json")));

                GeneralSetting loaded = GeneralSetting.OnLoad();

                Assert.True(loaded.Debug);
                Assert.Equal("Custom Game", loaded.Name);
                Assert.Equal("2.3.4", loaded.Version);
                Assert.Equal("icon.bmp", loaded.Icon);
                Assert.False(loaded.ShowAlisBanner);
                Assert.Equal(new Color(1, 2, 3, 4), loaded.AlisBannerBackgroundColor);
                Assert.Equal(new Color(5, 6, 7, 8), loaded.AlisBannerForegroundColor);
                Assert.Equal(1.5f, loaded.AlisBannerDuration);
            }
            finally
            {
                Environment.CurrentDirectory = previousDirectory;
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }
    }
}
