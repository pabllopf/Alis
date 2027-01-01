// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GraphicsBackendCatalogGeneratorCoverageTest.cs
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
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Alis.Core.Graphic.Test.Generator
{
    /// <summary>
    ///     Coverage tests for the generated graphics catalog and generator behavior.
    /// </summary>
    public class GraphicsBackendCatalogGeneratorCoverageTest
    {
        /// <summary>
        ///     Source declaring the expected graphics interfaces and fixtures.
        /// </summary>
        private const string Source = @"
namespace Alis.Core.Graphic.Backends
{
    public enum GraphicsBackendKind
    {
        Negative = -1,
        OpenGl = 0,
        Vulkan = 1,
        Aliased = 2,
        AnotherAliased = 2
    }
    public interface IGraphicsBackend { }
    public interface ICustomBackend : IGraphicsBackend { }
}
namespace Sample
{
    public class ZBackend : Alis.Core.Graphic.Backends.IGraphicsBackend { }
    public struct ABackend : Alis.Core.Graphic.Backends.IGraphicsBackend { }
    public abstract class AbstractBackend : Alis.Core.Graphic.Backends.IGraphicsBackend { }
    public class InheritedBackend : Alis.Core.Graphic.Backends.ICustomBackend { }
    public class Unrelated { }
}
";

        /// <summary>
        ///     Verifies compile-time arrays are populated, aligned and sorted.
        /// </summary>
        [Fact]
        public void GraphicsBackendCatalog_ShouldExposeSortedAlignedArrays()
        {
            Assert.NotNull(GraphicsBackendCatalog.BackendTypeNames);
            Assert.NotNull(GraphicsBackendCatalog.BackendKindNames);
            Assert.NotNull(GraphicsBackendCatalog.BackendKindValues);
            Assert.Equal(GraphicsBackendCatalog.BackendKindNames.Length, GraphicsBackendCatalog.BackendKindValues.Length);
            for (int i = 1; i < GraphicsBackendCatalog.BackendKindNames.Length; i++)
            {
                Assert.True(GraphicsBackendCatalog.BackendKindValues[i - 1] < GraphicsBackendCatalog.BackendKindValues[i]);
            }

            for (int i = 1; i < GraphicsBackendCatalog.BackendTypeNames.Length; i++)
            {
                Assert.True(string.CompareOrdinal(GraphicsBackendCatalog.BackendTypeNames[i - 1], GraphicsBackendCatalog.BackendTypeNames[i]) <= 0);
            }
        }

        /// <summary>
        ///     Verifies that all enum members match their numeric values.
        /// </summary>
        [Fact]
        public void GraphicsBackendCatalog_ShouldMatchBackendKindEnum()
        {
            Assert.Equal(Enum.GetNames(typeof(GraphicsBackendKind)).Length, GraphicsBackendCatalog.BackendKindNames.Length);
            foreach (string name in Enum.GetNames(typeof(GraphicsBackendKind)))
            {
                int index = Array.IndexOf(GraphicsBackendCatalog.BackendKindNames, name);
                Assert.True(index >= 0);
                Assert.Equal((int) Enum.Parse<GraphicsBackendKind>(name), GraphicsBackendCatalog.BackendKindValues[index]);
            }
        }

        /// <summary>
        ///     Verifies discovery and filtering in the driver with enum ordering.
        /// </summary>
        [Fact]
        public void Generate_WithImplementations_ShouldEmitSortedBackendsAndEnumMetadata()
        {
            GeneratorDriverRunResult result = Run(Source);

            Assert.Empty(result.Diagnostics);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            Assert.Contains("Sample.ABackend", text);
            Assert.Contains("Sample.InheritedBackend", text);
            Assert.Contains("Sample.ZBackend", text);
            Assert.DoesNotContain("AbstractBackend", text);
            Assert.DoesNotContain("Unrelated", text);
            int backendSection = text.IndexOf("BackendTypeNames", StringComparison.Ordinal);
            Assert.True(text.IndexOf("Sample.ABackend", backendSection, StringComparison.Ordinal) < text.IndexOf("Sample.InheritedBackend", backendSection, StringComparison.Ordinal));
            Assert.True(text.IndexOf("Sample.InheritedBackend", backendSection, StringComparison.Ordinal) < text.IndexOf("Sample.ZBackend", backendSection, StringComparison.Ordinal));
            int kindSection = text.IndexOf("BackendKindNames", StringComparison.Ordinal);
            Assert.True(text.IndexOf("\"Negative\"", kindSection, StringComparison.Ordinal) < text.IndexOf("\"OpenGl\"", kindSection, StringComparison.Ordinal));
            Assert.True(text.IndexOf("\"Vulkan\"", kindSection, StringComparison.Ordinal) < text.IndexOf("\"Aliased\"", kindSection, StringComparison.Ordinal));
            Assert.True(text.IndexOf("\"Aliased\"", kindSection, StringComparison.Ordinal) < text.IndexOf("\"AnotherAliased\"", kindSection, StringComparison.Ordinal));
        }

        /// <summary>
        ///     Verifies that a missing GraphicsBackendKind enum reports ALIS0016.
        /// </summary>
        [Fact]
        public void Generate_WithoutBackendKindEnum_ShouldReportALIS0016()
        {
            GeneratorDriverRunResult result = Run("namespace Sample { public class Plain { } }");

            Diagnostic diagnostic = Assert.Single(result.Diagnostics);
            Assert.Equal("ALIS0016", diagnostic.Id);
        }

        /// <summary>
        ///     Verifies that a non-enum type named GraphicsBackendKind reports ALIS0016.
        /// </summary>
        [Fact]
        public void Generate_WithNonEnumBackendKind_ShouldReportALIS0016()
        {
            GeneratorDriverRunResult result = Run("namespace Alis.Core.Graphic.Backends { public class GraphicsBackendKind { } }");

            Diagnostic diagnostic = Assert.Single(result.Diagnostics);
            Assert.Equal("ALIS0016", diagnostic.Id);
        }

        /// <summary>
        ///     Verifies that out-of-range enum values are skipped.
        /// </summary>
        [Fact]
        public void Generate_WithOverflowingEnumMember_ShouldSkipMember()
        {
            const string source = @"
namespace Alis.Core.Graphic.Backends
{
    public enum GraphicsBackendKind : long
    {
        Huge = 4294967296,
        Valid = 2
    }
}";

            GeneratorDriverRunResult result = Run(source);

            Assert.Empty(result.Diagnostics);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            Assert.DoesNotContain("Huge", text);
            Assert.Contains("Valid", text);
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
                "GraphicGeneratorTestAssembly",
                new[] {tree},
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new GraphicsBackendCatalogGenerator().AsSourceGenerator());
            driver = driver.RunGenerators(compilation);
            return driver.GetRunResult();
        }
    }
}
