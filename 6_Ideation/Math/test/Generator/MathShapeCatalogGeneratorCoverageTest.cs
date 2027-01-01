// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MathShapeCatalogGeneratorCoverageTest.cs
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
using Alis.Core.Aspect.Math.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Alis.Core.Aspect.Math.Test.Generator
{
    /// <summary>
    ///     Coverage tests for the generated math shape catalog and generator behavior.
    /// </summary>
    public class MathShapeCatalogGeneratorCoverageTest
    {
        /// <summary>
        ///     Source declaring the shape marker interface and fixtures.
        /// </summary>
        private const string Source = @"
namespace Alis.Core.Aspect.Math.Shapes
{
    public interface IShape { }
}
namespace Other.Shapes
{
    public interface IShape { }
}
namespace Sample
{
    public class ZShape : Alis.Core.Aspect.Math.Shapes.IShape { }
    public struct AShape : Alis.Core.Aspect.Math.Shapes.IShape { }
    public class DerivedShape : ZShape { }
    public abstract class AbstractShape : Alis.Core.Aspect.Math.Shapes.IShape { }
    public class WrongNamespaceShape : Other.Shapes.IShape { }
    public class GenericShape<T> : Alis.Core.Aspect.Math.Shapes.IShape { }
    public class Unrelated { }
}
";

        /// <summary>
        ///     Verifies the generated compile-time catalog is sorted and populated.
        /// </summary>
        [Fact]
        public void MathShapeCatalog_ShouldExposeSortedShapeNames()
        {
            Assert.NotNull(MathShapeCatalog.ShapeTypeNames);
            Assert.NotEmpty(MathShapeCatalog.ShapeTypeNames);
            for (int i = 1; i < MathShapeCatalog.ShapeTypeNames.Length; i++)
            {
                Assert.True(string.CompareOrdinal(MathShapeCatalog.ShapeTypeNames[i - 1], MathShapeCatalog.ShapeTypeNames[i]) <= 0);
            }
        }

        /// <summary>
        ///     Verifies discovery and filtering of shape implementations.
        /// </summary>
        [Fact]
        public void Generate_WithImplementations_ShouldEmitSortedFilteredShapes()
        {
            GeneratorDriverRunResult result = Run(Source);

            Assert.Empty(result.Diagnostics);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            Assert.Contains("Sample.AShape", text);
            Assert.Contains("Sample.DerivedShape", text);
            Assert.Contains("Sample.GenericShape<T>", text);
            Assert.Contains("Sample.ZShape", text);
            Assert.DoesNotContain("AbstractShape", text);
            Assert.DoesNotContain("WrongNamespaceShape", text);
            Assert.DoesNotContain("Unrelated", text);
            int section = text.IndexOf("ShapeTypeNames", StringComparison.Ordinal);
            Assert.True(text.IndexOf("Sample.AShape", section, StringComparison.Ordinal) < text.IndexOf("Sample.DerivedShape", section, StringComparison.Ordinal));
            Assert.True(text.IndexOf("Sample.DerivedShape", section, StringComparison.Ordinal) < text.IndexOf("Sample.GenericShape<T>", section, StringComparison.Ordinal));
        }

        /// <summary>
        ///     Verifies that a missing shape interface reports ALIS0019.
        /// </summary>
        [Fact]
        public void Generate_WithoutShapeInterface_ShouldReportALIS0019()
        {
            GeneratorDriverRunResult result = Run("namespace Sample { public class Plain { } }");

            Diagnostic diagnostic = Assert.Single(result.Diagnostics);
            Assert.Equal("ALIS0019", diagnostic.Id);
        }

        /// <summary>
        ///     Verifies that a same-named interface in another namespace does not satisfy metadata and reports ALIS0019.
        /// </summary>
        [Fact]
        public void Generate_WithWrongNamespaceShapeInterface_ShouldReportALIS0019()
        {
            GeneratorDriverRunResult result = Run("namespace Other.Shapes { public interface IShape { } }");

            Diagnostic diagnostic = Assert.Single(result.Diagnostics);
            Assert.Equal("ALIS0019", diagnostic.Id);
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
                "MathGeneratorTestAssembly",
                new[] {tree},
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new MathShapeCatalogGenerator().AsSourceGenerator());
            driver = driver.RunGenerators(compilation);
            return driver.GetRunResult();
        }
    }
}
