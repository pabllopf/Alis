// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ApplicationCatalogGeneratorDriverTest.cs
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
using Alis.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Alis.Test.Generator
{
    /// <summary>
    ///     Driver level tests for the application catalog generator.
    /// </summary>
    public class ApplicationCatalogGeneratorDriverTest
    {
        /// <summary>
        ///     Source declaring the expected application interfaces and fixtures.
        /// </summary>
        private const string SourceWithInterfaces = @"
namespace Alis.Core.Aspect.Fluent
{
    public interface IBuild<T>
    {
        T Build();
    }
}
namespace Alis.Core.Ecs.Systems
{
    public interface IGame
    {
        void Run();
        void Exit();
    }
}
namespace Sample
{
    public class BBuilder : Alis.Core.Aspect.Fluent.IBuild<int>
    {
        public int Build() { return 0; }
    }
    public struct ABuilder : Alis.Core.Aspect.Fluent.IBuild<string>
    {
        public string Build() { return string.Empty; }
    }
    public abstract class AbstractBuilder : Alis.Core.Aspect.Fluent.IBuild<int>
    {
        public abstract int Build();
    }
    public class ZGame : Alis.Core.Ecs.Systems.IGame
    {
        public void Run() { }
        public void Exit() { }
    }
    public struct AGame : Alis.Core.Ecs.Systems.IGame
    {
        public void Run() { }
        public void Exit() { }
    }
    public class Dual : Alis.Core.Aspect.Fluent.IBuild<int>, Alis.Core.Ecs.Systems.IGame
    {
        public int Build() { return 0; }
        public void Run() { }
        public void Exit() { }
    }
    public class Unrelated { }
    public class Host
    {
        public class NestedGame : Alis.Core.Ecs.Systems.IGame
        {
            public void Run() { }
            public void Exit() { }
        }
    }
}";

        /// <summary>
        ///     Verifies discovery, filtering and ordering of generated entries.
        /// </summary>
        [Fact]
        public void Generate_WithImplementations_ShouldProduceSortedFilteredCatalog()
        {
            GeneratorDriverRunResult result = Run(SourceWithInterfaces);

            Assert.Single(result.Results);
            Assert.Empty(result.Diagnostics);
            GeneratedSourceResult generated = Assert.Single(result.Results[0].GeneratedSources);
            Assert.Equal("ApplicationCatalog.g.cs", generated.HintName);
            string text = generated.SourceText.ToString();
            Assert.Contains("Sample.ABuilder", text);
            Assert.Contains("Sample.BBuilder", text);
            Assert.Contains("Sample.Dual", text);
            Assert.Contains("Sample.AGame", text);
            Assert.Contains("Sample.ZGame", text);
            Assert.Contains("Sample.Host.NestedGame", text);
            Assert.DoesNotContain("AbstractBuilder", text);
            Assert.DoesNotContain("Unrelated", text);
            int gameSection = text.IndexOf("GameTypeNames", StringComparison.Ordinal);
            Assert.True(gameSection > 0);
            Assert.True(text.IndexOf("Sample.ABuilder", StringComparison.Ordinal) < text.IndexOf("Sample.BBuilder", StringComparison.Ordinal));
            Assert.True(text.IndexOf("Sample.BBuilder", StringComparison.Ordinal) < text.IndexOf("Sample.Dual", StringComparison.Ordinal));
            Assert.True(text.IndexOf("Sample.AGame", gameSection, StringComparison.Ordinal) < text.IndexOf("Sample.Dual", gameSection, StringComparison.Ordinal));
            Assert.True(text.IndexOf("Sample.Dual", gameSection, StringComparison.Ordinal) < text.IndexOf("Sample.ZGame", gameSection, StringComparison.Ordinal));
        }

        /// <summary>
        ///     Verifies that a compilation with only one interface present emits no missing metadata diagnostic.
        /// </summary>
        [Fact]
        public void Generate_WithOnlyBuilderInterface_ShouldNotReportMissingMetadata()
        {
            const string source = @"
namespace Alis.Core.Aspect.Fluent
{
    public interface IBuild<T> { T Build(); }
}
namespace Sample
{
    public class OnlyBuilder : Alis.Core.Aspect.Fluent.IBuild<int>
    {
        public int Build() { return 0; }
    }
}";

            GeneratorDriverRunResult result = Run(source);

            Assert.Empty(result.Diagnostics);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            Assert.Contains("Sample.OnlyBuilder", text);
        }

        /// <summary>
        ///     Verifies that a compilation with no interfaces reports ALIS0021.
        /// </summary>
        [Fact]
        public void Generate_WithMissingMetadata_ShouldReportALIS0021()
        {
            GeneratorDriverRunResult result = Run("namespace Sample { public class Plain { } }");

            Diagnostic diagnostic = Assert.Single(result.Diagnostics);
            Assert.Equal("ALIS0021", diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Info, diagnostic.Severity);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            Assert.DoesNotContain("Sample.Plain", text);
        }

        /// <summary>
        ///     Verifies that the generation is deterministic across runs.
        /// </summary>
        [Fact]
        public void Generate_Twice_ShouldProduceIdenticalSource()
        {
            string first = Run(SourceWithInterfaces).Results[0].GeneratedSources[0].SourceText.ToString();
            string second = Run(SourceWithInterfaces).Results[0].GeneratedSources[0].SourceText.ToString();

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
                "ApplicationCatalogGeneratorTestAssembly",
                new[] {tree},
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new ApplicationCatalogGenerator().AsSourceGenerator());
            driver = driver.RunGenerators(compilation);
            return driver.GetRunResult();
        }
    }
}
