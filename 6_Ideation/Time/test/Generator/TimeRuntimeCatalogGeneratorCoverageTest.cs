// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:TimeRuntimeCatalogGeneratorCoverageTest.cs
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
using System.Linq;
using System.Reflection;
using Alis.Core.Aspect.Time.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Alis.Core.Aspect.Time.Test
{
    /// <summary>
    ///     Coverage tests for the generated time runtime catalog, clock extensions and generator behavior.
    /// </summary>
    public class TimeRuntimeCatalogGeneratorCoverageTest
    {
        /// <summary>
        ///     Verifies the generated constants match system time units.
        /// </summary>
        [Fact]
        public void TimeRuntimeCatalog_ShouldExposeConstants()
        {
            Assert.Equal(TimeSpan.TicksPerMillisecond, TimeRuntimeCatalog.TicksPerMillisecond);
            Assert.Equal(TimeSpan.TicksPerSecond, TimeRuntimeCatalog.TicksPerSecond);
            Assert.Equal(TimeSpan.TicksPerMinute, TimeRuntimeCatalog.TicksPerMinute);
            Assert.Equal(TimeSpan.TicksPerHour, TimeRuntimeCatalog.TicksPerHour);
            Assert.Equal(TimeSpan.TicksPerDay, TimeRuntimeCatalog.TicksPerDay);
            Assert.Equal(1000, TimeRuntimeCatalog.MillisecondsPerSecond);
            Assert.Equal(60, TimeRuntimeCatalog.SecondsPerMinute);
            Assert.Equal(60, TimeRuntimeCatalog.MinutesPerHour);
            Assert.Equal(24, TimeRuntimeCatalog.HoursPerDay);
        }

        /// <summary>
        ///     Verifies every time unit maps to the expected tick count.
        /// </summary>
        [Theory]
        [InlineData(0, 1L)]
        [InlineData(1, TimeSpan.TicksPerMillisecond)]
        [InlineData(2, TimeSpan.TicksPerSecond)]
        [InlineData(3, TimeSpan.TicksPerMinute)]
        [InlineData(4, TimeSpan.TicksPerHour)]
        [InlineData(5, TimeSpan.TicksPerDay)]
        public void TimeRuntimeCatalog_TicksPerUnit_ShouldReturnExpectedValue(int unit, long expected)
        {
            Assert.Equal(expected, TimeRuntimeCatalog.TicksPerUnit((TimeUnit) unit));
        }

        /// <summary>
        ///     Verifies that an unknown time unit throws.
        /// </summary>
        [Fact]
        public void TimeRuntimeCatalog_TicksPerUnit_ShouldThrowForUnknownUnit()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TimeRuntimeCatalog.TicksPerUnit((TimeUnit) 99));
        }

        /// <summary>
        ///     Verifies conversions across source and target units.
        /// </summary>
        [Theory]
        [InlineData(0.0, 2, 1, 0.0)]
        [InlineData(1.0, 2, 1, 1000.0)]
        [InlineData(1500.0, 1, 2, 1.5)]
        [InlineData(-2.0, 3, 2, -120.0)]
        [InlineData(24.0, 4, 5, 1.0)]
        [InlineData(5.0, 5, 4, 120.0)]
        [InlineData(7.0, 2, 2, 7.0)]
        public void TimeRuntimeCatalog_Convert_ShouldConvertUnits(double value, int from, int to, double expected)
        {
            Assert.Equal(expected, TimeRuntimeCatalog.Convert(value, (TimeUnit) from, (TimeUnit) to), 9);
        }

        /// <summary>
        ///     Verifies ToTimeSpan rounds fractional ticks and handles boundaries.
        /// </summary>
        [Theory]
        [InlineData(0.0, 0, 0L)]
        [InlineData(1.0, 1, 10000L)]
        [InlineData(1.5, 2, 15000000L)]
        [InlineData(-1.5, 2, -15000000L)]
        [InlineData(1.5, 0, 2L)]
        [InlineData(2.5, 0, 2L)]
        [InlineData(3.5, 0, 4L)]
        public void TimeRuntimeCatalog_ToTimeSpan_ShouldRoundTicks(double value, int unit, long expectedTicks)
        {
            Assert.Equal(expectedTicks, TimeRuntimeCatalog.ToTimeSpan(value, (TimeUnit) unit).Ticks);
        }

        /// <summary>
        ///     Verifies ToTimeSpan rejects unknown units.
        /// </summary>
        [Fact]
        public void TimeRuntimeCatalog_ToTimeSpan_ShouldThrowForUnknownUnit()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TimeRuntimeCatalog.ToTimeSpan(1.0, (TimeUnit) 99));
        }

        /// <summary>
        ///     Verifies ClockExtensions.ElapsedIn converts elapsed ticks for all units.
        /// </summary>
        [Theory]
        [InlineData(0, 123456789.0)]
        [InlineData(1, 12345.6789)]
        [InlineData(2, 12.3456789)]
        [InlineData(3, 0.205761315)]
        [InlineData(4, 0.00342935525)]
        [InlineData(5, 0.000142889802083333)]
        public void ClockExtensions_ElapsedIn_ShouldConvertElapsedTicks(int unit, double expected)
        {
            Clock clock = new Clock();
            typeof(Clock).GetField("_elapsed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(clock, TimeSpan.FromTicks(123456789L));

            double actual = clock.ElapsedIn((TimeUnit) unit);

            Assert.Equal(expected, actual, 9);
        }

        /// <summary>
        ///     Verifies ClockExtensions.ElapsedIn rejects null clocks.
        /// </summary>
        [Fact]
        public void ClockExtensions_ElapsedIn_ShouldThrowForNullClock()
        {
            Clock clock = null;

            Assert.Throws<ArgumentNullException>(() => clock.ElapsedIn(TimeUnit.Seconds));
        }

        /// <summary>
        ///     Verifies that the generator emits clock extensions when Clock exists.
        /// </summary>
        [Fact]
        public void Generate_WithClock_ShouldEmitClockExtensions()
        {
            GeneratorDriverRunResult result = Run("namespace Alis.Core.Aspect.Time { public class Clock { } }");

            Assert.Empty(result.Diagnostics);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            Assert.Contains("internal static class ClockExtensions", text);
            Assert.Contains("ElapsedIn", text);
        }

        /// <summary>
        ///     Verifies that a missing Clock type reports ALIS0020 and omits clock extensions.
        /// </summary>
        [Fact]
        public void Generate_WithoutClock_ShouldReportALIS0020()
        {
            GeneratorDriverRunResult result = Run("namespace Sample { public class Plain { } }");

            Diagnostic diagnostic = Assert.Single(result.Diagnostics);
            Assert.Equal("ALIS0020", diagnostic.Id);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            Assert.DoesNotContain("ClockExtensions", text);
            Assert.Contains("internal enum TimeUnit", text);
        }

        /// <summary>
        ///     Verifies deterministic output across repeated runs.
        /// </summary>
        [Fact]
        public void Generate_Twice_ShouldProduceIdenticalSource()
        {
            const string source = "namespace Alis.Core.Aspect.Time { public class Clock { } }";
            string first = Run(source).Results[0].GeneratedSources[0].SourceText.ToString();
            string second = Run(source).Results[0].GeneratedSources[0].SourceText.ToString();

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
                "TimeGeneratorTestAssembly",
                new[] {tree},
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new TimeRuntimeCatalogGenerator().AsSourceGenerator());
            driver = driver.RunGenerators(compilation);
            return driver.GetRunResult();
        }
    }
}
