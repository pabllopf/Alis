// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:LoggingComponentCatalogGeneratorCoverageTest.cs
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
using Alis.Core.Aspect.Logging.Abstractions;
using Alis.Core.Aspect.Logging.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Alis.Core.Aspect.Logging.Test.Generator
{
    /// <summary>
    ///     Coverage tests for the generated logging catalog and generator behavior.
    /// </summary>
    public class LoggingComponentCatalogGeneratorCoverageTest
    {
        /// <summary>
        ///     Source declaring the logging abstractions and fixtures.
        /// </summary>
        private const string Source = @"
namespace Alis.Core.Aspect.Logging.Abstractions
{
    public enum LogLevel : long
    {
        Negative = -1,
        Trace = 0,
        Info = 2,
        Aliased = 3,
        AnotherAliased = 3,
        Huge = 4294967296
    }
    public interface ILogger { }
    public interface ILogFormatter { }
    public interface ILogFilter { }
    public interface ILogOutput { }
    public interface ICustomLogger : ILogger { }
}
namespace Other.Abstractions
{
    public interface ILogger { }
}
namespace Sample
{
    public class ZLogger : Alis.Core.Aspect.Logging.Abstractions.ILogger { }
    public struct AFormatter : Alis.Core.Aspect.Logging.Abstractions.ILogFormatter { }
    public class BFilter : Alis.Core.Aspect.Logging.Abstractions.ILogFilter { }
    public class COutput : Alis.Core.Aspect.Logging.Abstractions.ILogOutput { }
    public class MultiComponent : Alis.Core.Aspect.Logging.Abstractions.ILogger, Alis.Core.Aspect.Logging.Abstractions.ILogFilter { }
    public class InheritedLogger : Alis.Core.Aspect.Logging.Abstractions.ICustomLogger { }
    public abstract class AbstractLogger : Alis.Core.Aspect.Logging.Abstractions.ILogger { }
    public class WrongNamespaceLogger : Other.Abstractions.ILogger { }
    public class Unrelated { }
}
";

        /// <summary>
        ///     Verifies compile-time arrays are populated, aligned and sorted.
        /// </summary>
        [Fact]
        public void LoggingComponentCatalog_ShouldExposeSortedArrays()
        {
            AssertSorted(LoggingComponentCatalog.LoggerTypeNames);
            AssertSorted(LoggingComponentCatalog.FormatterTypeNames);
            AssertSorted(LoggingComponentCatalog.FilterTypeNames);
            AssertSorted(LoggingComponentCatalog.OutputTypeNames);
            Assert.NotNull(LoggingComponentCatalog.LogLevelNames);
            Assert.NotNull(LoggingComponentCatalog.LogLevelValues);
            Assert.Equal(LoggingComponentCatalog.LogLevelNames.Length, LoggingComponentCatalog.LogLevelValues.Length);
            for (int i = 1; i < LoggingComponentCatalog.LogLevelNames.Length; i++)
            {
                Assert.True(LoggingComponentCatalog.LogLevelValues[i - 1] < LoggingComponentCatalog.LogLevelValues[i]);
            }
        }

        /// <summary>
        ///     Verifies that all log level enum members match their numeric values.
        /// </summary>
        [Fact]
        public void LoggingComponentCatalog_ShouldMatchLogLevelEnum()
        {
            Assert.Equal(Enum.GetNames(typeof(LogLevel)).Length, LoggingComponentCatalog.LogLevelNames.Length);
            foreach (string name in Enum.GetNames(typeof(LogLevel)))
            {
                int index = Array.IndexOf(LoggingComponentCatalog.LogLevelNames, name);
                Assert.True(index >= 0);
                Assert.Equal((int) Enum.Parse<LogLevel>(name), LoggingComponentCatalog.LogLevelValues[index]);
            }
        }

        /// <summary>
        ///     Verifies discovery, multi-interface classification and enum overflow filtering.
        /// </summary>
        [Fact]
        public void Generate_WithImplementations_ShouldClassifyComponents()
        {
            GeneratorDriverRunResult result = Run(Source);

            Assert.Empty(result.Diagnostics);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            int loggerSection = text.IndexOf("LoggerTypeNames", StringComparison.Ordinal);
            Assert.Contains("Sample.InheritedLogger", text);
            Assert.Contains("Sample.MultiComponent", text);
            Assert.Contains("Sample.ZLogger", text);
            Assert.Contains("Sample.AFormatter", text);
            Assert.Contains("Sample.BFilter", text);
            Assert.Contains("Sample.COutput", text);
            Assert.DoesNotContain("AbstractLogger", text);
            Assert.DoesNotContain("WrongNamespaceLogger", text);
            Assert.DoesNotContain("Unrelated", text);
            Assert.DoesNotContain("Huge", text);
            Assert.True(text.IndexOf("Sample.InheritedLogger", loggerSection, StringComparison.Ordinal) < text.IndexOf("Sample.MultiComponent", loggerSection, StringComparison.Ordinal));
            int filterSection = text.IndexOf("FilterTypeNames", StringComparison.Ordinal);
            Assert.Contains("Sample.MultiComponent", text.Substring(filterSection));
            Assert.True(text.IndexOf("\"Negative\"", text.IndexOf("LogLevelNames", StringComparison.Ordinal), StringComparison.Ordinal) < text.IndexOf("\"Trace\"", text.IndexOf("LogLevelNames", StringComparison.Ordinal), StringComparison.Ordinal));
            Assert.True(text.IndexOf("\"Aliased\"", text.IndexOf("LogLevelNames", StringComparison.Ordinal), StringComparison.Ordinal) < text.IndexOf("\"AnotherAliased\"", text.IndexOf("LogLevelNames", StringComparison.Ordinal), StringComparison.Ordinal));
        }

        /// <summary>
        ///     Verifies that a missing LogLevel enum reports ALIS0018.
        /// </summary>
        [Fact]
        public void Generate_WithoutLogLevelEnum_ShouldReportALIS0018()
        {
            GeneratorDriverRunResult result = Run("namespace Sample { public class Plain { } }");

            Diagnostic diagnostic = Assert.Single(result.Diagnostics);
            Assert.Equal("ALIS0018", diagnostic.Id);
        }

        /// <summary>
        ///     Verifies that a non-enum type named LogLevel reports ALIS0018.
        /// </summary>
        [Fact]
        public void Generate_WithNonEnumLogLevel_ShouldReportALIS0018()
        {
            GeneratorDriverRunResult result = Run("namespace Alis.Core.Aspect.Logging.Abstractions { public class LogLevel { } }");

            Diagnostic diagnostic = Assert.Single(result.Diagnostics);
            Assert.Equal("ALIS0018", diagnostic.Id);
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
        ///     Asserts that the supplied array is sorted ordinally.
        /// </summary>
        /// <param name="values">The array to inspect.</param>
        private static void AssertSorted(string[] values)
        {
            Assert.NotNull(values);
            for (int i = 1; i < values.Length; i++)
            {
                Assert.True(string.CompareOrdinal(values[i - 1], values[i]) <= 0);
            }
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
                "LoggingGeneratorTestAssembly",
                new[] {tree},
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new LoggingComponentCatalogGenerator().AsSourceGenerator());
            driver = driver.RunGenerators(compilation);
            return driver.GetRunResult();
        }
    }
}
