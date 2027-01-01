// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioRuntimeCatalogGeneratorCoverageTest.cs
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
using System.Collections.Immutable;
using System.Linq;
using Alis.Core.Audio.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Alis.Core.Audio.Test.Generator
{
    /// <summary>
    ///     Coverage tests for the generated audio runtime catalog and generator behavior.
    /// </summary>
    public class AudioRuntimeCatalogGeneratorCoverageTest
    {
        /// <summary>
        ///     Source declaring the expected audio interfaces and fixtures.
        /// </summary>
        private const string Source = @"
namespace Alis.Core.Audio
{
    public enum AudioBus
    {
        Negative = -5,
        Master = 0,
        Music = 1,
        Aliased = 2,
        AnotherAliased = 2
    }
}
namespace Alis.Core.Audio.Interfaces
{
    public interface IPlayer { }
    public interface ICustomPlayer : IPlayer { }
}
namespace Sample
{
    public class ZPlayer : Alis.Core.Audio.Interfaces.IPlayer { }
    public struct APlayer : Alis.Core.Audio.Interfaces.IPlayer { }
    public abstract class AbstractPlayer : Alis.Core.Audio.Interfaces.IPlayer { }
    public class InheritedPlayer : Alis.Core.Audio.Interfaces.ICustomPlayer { }
    public class Unrelated { }
}
";

        /// <summary>
        ///     Verifies compile-time arrays are populated, aligned and sorted.
        /// </summary>
        [Fact]
        public void AudioRuntimeCatalog_ShouldExposeSortedAlignedArrays()
        {
            Assert.NotNull(AudioRuntimeCatalog.PlayerTypeNames);
            Assert.NotNull(AudioRuntimeCatalog.AudioBusNames);
            Assert.NotNull(AudioRuntimeCatalog.AudioBusValues);
            Assert.Equal(AudioRuntimeCatalog.AudioBusNames.Length, AudioRuntimeCatalog.AudioBusValues.Length);
            for (int i = 1; i < AudioRuntimeCatalog.AudioBusNames.Length; i++)
            {
                Assert.True(AudioRuntimeCatalog.AudioBusValues[i - 1] < AudioRuntimeCatalog.AudioBusValues[i]);
            }

            for (int i = 1; i < AudioRuntimeCatalog.PlayerTypeNames.Length; i++)
            {
                Assert.True(string.CompareOrdinal(AudioRuntimeCatalog.PlayerTypeNames[i - 1], AudioRuntimeCatalog.PlayerTypeNames[i]) <= 0);
            }
        }

        /// <summary>
        ///     Verifies that all bus enum members match their numeric values.
        /// </summary>
        [Fact]
        public void AudioRuntimeCatalog_ShouldMatchAudioBusEnum()
        {
            Assert.Equal(Enum.GetNames(typeof(AudioBus)).Length, AudioRuntimeCatalog.AudioBusNames.Length);
            foreach (string name in Enum.GetNames(typeof(AudioBus)))
            {
                int index = Array.IndexOf(AudioRuntimeCatalog.AudioBusNames, name);
                Assert.True(index >= 0);
                Assert.Equal((int) Enum.Parse<AudioBus>(name), AudioRuntimeCatalog.AudioBusValues[index]);
            }
        }

        /// <summary>
        ///     Verifies discovery and filtering in the driver with enum ordering.
        /// </summary>
        [Fact]
        public void Generate_WithImplementations_ShouldEmitSortedPlayersAndEnumMetadata()
        {
            GeneratorDriverRunResult result = Run(Source);

            Assert.Empty(result.Diagnostics);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            Assert.Contains("Sample.APlayer", text);
            Assert.Contains("Sample.InheritedPlayer", text);
            Assert.Contains("Sample.ZPlayer", text);
            Assert.DoesNotContain("AbstractPlayer", text);
            Assert.DoesNotContain("Unrelated", text);
            int playerSection = text.IndexOf("PlayerTypeNames", StringComparison.Ordinal);
            Assert.True(text.IndexOf("Sample.APlayer", playerSection, StringComparison.Ordinal) < text.IndexOf("Sample.InheritedPlayer", playerSection, StringComparison.Ordinal));
            Assert.True(text.IndexOf("Sample.InheritedPlayer", playerSection, StringComparison.Ordinal) < text.IndexOf("Sample.ZPlayer", playerSection, StringComparison.Ordinal));
            int busSection = text.IndexOf("AudioBusNames", StringComparison.Ordinal);
            Assert.True(text.IndexOf("\"Negative\"", busSection, StringComparison.Ordinal) < text.IndexOf("\"Master\"", busSection, StringComparison.Ordinal));
            Assert.True(text.IndexOf("\"Music\"", busSection, StringComparison.Ordinal) < text.IndexOf("\"Aliased\"", busSection, StringComparison.Ordinal));
            Assert.True(text.IndexOf("\"Aliased\"", busSection, StringComparison.Ordinal) < text.IndexOf("\"AnotherAliased\"", busSection, StringComparison.Ordinal));
        }

        /// <summary>
        ///     Verifies that a missing AudioBus type reports ALIS0015 and emits empty metadata.
        /// </summary>
        [Fact]
        public void Generate_WithoutAudioBusEnum_ShouldReportALIS0015()
        {
            GeneratorDriverRunResult result = Run("namespace Sample { public class Plain { } }");

            Diagnostic diagnostic = Assert.Single(result.Diagnostics);
            Assert.Equal("ALIS0015", diagnostic.Id);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            Assert.Contains("internal static readonly string[] AudioBusNames", text);
            Assert.Contains("internal static readonly int[] AudioBusValues", text);
        }

        /// <summary>
        ///     Verifies that a non-enum type named AudioBus reports ALIS0015.
        /// </summary>
        [Fact]
        public void Generate_WithNonEnumAudioBus_ShouldReportALIS0015()
        {
            GeneratorDriverRunResult result = Run("namespace Alis.Core.Audio { public class AudioBus { } }");

            Diagnostic diagnostic = Assert.Single(result.Diagnostics);
            Assert.Equal("ALIS0015", diagnostic.Id);
        }

        /// <summary>
        ///     Verifies that out-of-range enum values are skipped while valid values are emitted.
        /// </summary>
        [Fact]
        public void Generate_WithOverflowingEnumMember_ShouldSkipMember()
        {
            const string source = @"
namespace Alis.Core.Audio
{
    public enum AudioBus : long
    {
        Huge = 4294967296,
        Valid = 3
    }
}";

            GeneratorDriverRunResult result = Run(source);

            Assert.Empty(result.Diagnostics);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            Assert.DoesNotContain("Huge", text);
            Assert.Contains("Valid", text);
            Assert.Contains("3", text);
        }

        /// <summary>
        ///     Verifies deterministic output across repeated runs.
        /// </summary>
        [Fact]
        public void Generate_Twice_ShouldProduceIdenticalSource()
        {
            string first = Run(Source).Results[0].GeneratedSources[0].SourceText.ToString();
            string second = Run(Source).Results[0].GeneratedSources[0].SourceText.ToString();

            Assert.Equal(first, second);
        }

        /// <summary>
        ///     Runs the generator over the supplied source.
        /// </summary>
        /// <param name="source">The source code.</param>
        /// <returns>The generator run result.</returns>
        private static GeneratorDriverRunResult Run(string source)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest));
            MetadataReference[] references = AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                .Where(assembly => !assembly.GetName().Name.StartsWith("Alis", StringComparison.Ordinal))
                .Select(assembly => (MetadataReference) MetadataReference.CreateFromFile(assembly.Location))
                .ToArray();
            CSharpCompilation compilation = CSharpCompilation.Create(
                "AudioGeneratorTestAssembly",
                new[] {tree},
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new AudioRuntimeCatalogGenerator().AsSourceGenerator());
            driver = driver.RunGenerators(compilation);
            return driver.GetRunResult();
        }
    }
}
