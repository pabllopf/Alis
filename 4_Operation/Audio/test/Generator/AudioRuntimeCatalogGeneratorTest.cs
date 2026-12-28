// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioRuntimeCatalogGeneratorTest.cs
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
using Alis.Core.Audio.Generator;
using Xunit;

namespace Alis.Core.Audio.Test.Generator
{
    /// <summary>
    ///     Verifies the audio catalog generated at compile time.
    /// </summary>
    public class AudioRuntimeCatalogGeneratorTest
    {
        /// <summary>
        ///     Tests that the generated catalog exposes the audio bus names and values.
        /// </summary>
        [Fact]
        public void AudioRuntimeCatalog_ShouldExposeAudioBuses()
        {
            Assert.Equal(new[] { "Master", "Music", "Ambience", "Effects", "Voices" }, AudioRuntimeCatalog.AudioBusNames);
            Assert.Equal(new[] { (int)AudioBus.Master, (int)AudioBus.Music, (int)AudioBus.Ambience, (int)AudioBus.Effects, (int)AudioBus.Voices }, AudioRuntimeCatalog.AudioBusValues);
        }

        /// <summary>
        ///     Tests that the generated catalog discovers audio player implementations.
        /// </summary>
        [Fact]
        public void AudioRuntimeCatalog_ShouldDiscoverPlayerImplementations()
        {
            Assert.Contains(AudioRuntimeCatalog.PlayerTypeNames, name => name.EndsWith("TestPlayer", StringComparison.Ordinal));
        }
    }
}
