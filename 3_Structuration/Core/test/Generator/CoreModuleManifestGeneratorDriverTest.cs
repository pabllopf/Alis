// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:CoreModuleManifestGeneratorDriverTest.cs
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
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Alis.Core.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Xunit;

namespace Alis.Core.Test.Generator
{
    /// <summary>
    ///     Driver level tests for the core module manifest generator.
    /// </summary>
    public class CoreModuleManifestGeneratorDriverTest
    {
        /// <summary>
        ///     Verifies that referenced Alis assemblies are emitted with their versions and sorted by name.
        /// </summary>
        [Fact]
        public void Generate_WithAlisReferences_ShouldEmitSortedModules()
        {
            MetadataReference[] references = CreateRuntimeReferences().Concat(new[]
            {
                CreateAssemblyReference("Alis", "1.0.0.0"),
                CreateAssemblyReference("Alis.Core", "2.3.4.5"),
                CreateAssemblyReference("Alis.Core.Aspect.Data", "3.0.0.0"),
                CreateAssemblyReference("Alisx", "4.0.0.0"),
                CreateAssemblyReference("Other.Alis", "5.0.0.0")
            }).ToArray();

            GeneratorDriverRunResult result = Run("[assembly: System.Reflection.AssemblyVersion(\"9.8.7.0\")] public class Test {}", references, "Alis.Sample");

            Assert.Empty(result.Diagnostics);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            Assert.Contains("internal const string AssemblyName = \"Alis.Sample\";", text);
            Assert.Contains("internal const string AssemblyVersion = \"9.8.7.0\";", text);
            Assert.Contains("new CoreModuleInfo(\"Alis\", \"1.0.0.0\")", text);
            Assert.Contains("new CoreModuleInfo(\"Alis.Core\", \"2.3.4.5\")", text);
            Assert.Contains("new CoreModuleInfo(\"Alis.Core.Aspect.Data\", \"3.0.0.0\")", text);
            Assert.DoesNotContain("Alisx", text);
            Assert.DoesNotContain("Other.Alis", text);
            int alisIndex = text.IndexOf("new CoreModuleInfo(\"Alis\",", StringComparison.Ordinal);
            int coreIndex = text.IndexOf("new CoreModuleInfo(\"Alis.Core\",", StringComparison.Ordinal);
            int dataIndex = text.IndexOf("new CoreModuleInfo(\"Alis.Core.Aspect.Data\",", StringComparison.Ordinal);
            Assert.True(alisIndex >= 0 && alisIndex < coreIndex && coreIndex < dataIndex);
        }

        /// <summary>
        ///     Verifies that a compilation without Alis references reports ALIS0014 and emits an empty manifest.
        /// </summary>
        [Fact]
        public void Generate_WithoutAlisReferences_ShouldReportALIS0014()
        {
            GeneratorDriverRunResult result = Run("public class Plain {}", CreateRuntimeReferences(), "Alis.Sample");

            Diagnostic diagnostic = Assert.Single(result.Diagnostics);
            Assert.Equal("ALIS0014", diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Info, diagnostic.Severity);
            string text = result.Results[0].GeneratedSources[0].SourceText.ToString();
            Assert.Contains("internal static readonly CoreModuleInfo[] Modules = new CoreModuleInfo[]", text);
            Assert.DoesNotContain("new CoreModuleInfo(", text);
        }

        /// <summary>
        ///     Verifies that deterministic generation produces identical source.
        /// </summary>
        [Fact]
        public void Generate_Twice_ShouldProduceIdenticalSource()
        {
            MetadataReference[] references = CreateRuntimeReferences().Concat(new[] {CreateAssemblyReference("Alis.Core", "1.0.0.0")}).ToArray();

            string first = Run("public class Test {}", references, "Alis.Sample").Results[0].GeneratedSources[0].SourceText.ToString();
            string second = Run("public class Test {}", references, "Alis.Sample").Results[0].GeneratedSources[0].SourceText.ToString();

            Assert.Equal(first, second);
        }

        /// <summary>
        ///     Creates runtime metadata references excluding Alis assemblies.
        /// </summary>
        /// <returns>The metadata references.</returns>
        private static IEnumerable<MetadataReference> CreateRuntimeReferences()
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                .Where(assembly => !assembly.GetName().Name.StartsWith("Alis", StringComparison.Ordinal))
                .Select(assembly => (MetadataReference) MetadataReference.CreateFromFile(assembly.Location));
        }

        /// <summary>
        ///     Creates an in-memory metadata reference for a fake assembly.
        /// </summary>
        /// <param name="assemblyName">The assembly name.</param>
        /// <param name="version">The assembly version.</param>
        /// <returns>The metadata reference.</returns>
        private static MetadataReference CreateAssemblyReference(string assemblyName, string version)
        {
            string source = $"[assembly: System.Reflection.AssemblyVersion(\"{version}\")] public class Marker {{ }}";
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source);
            CSharpCompilation compilation = CSharpCompilation.Create(
                assemblyName,
                new[] {tree},
                CreateRuntimeReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            using MemoryStream stream = new MemoryStream();
            EmitResult emitResult = compilation.Emit(stream);
            Assert.True(emitResult.Success, string.Join(Environment.NewLine, emitResult.Diagnostics));
            return MetadataReference.CreateFromImage(stream.ToArray());
        }

        /// <summary>
        ///     Runs the generator over the supplied source and references.
        /// </summary>
        /// <param name="source">The source code.</param>
        /// <param name="references">The metadata references.</param>
        /// <param name="assemblyName">The assembly name.</param>
        /// <returns>The generator run result.</returns>
        private static GeneratorDriverRunResult Run(string source, IEnumerable<MetadataReference> references, string assemblyName)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest));
            CSharpCompilation compilation = CSharpCompilation.Create(
                assemblyName,
                new[] {tree},
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new CoreModuleManifestGenerator().AsSourceGenerator());
            driver = driver.RunGenerators(compilation);
            return driver.GetRunResult();
        }
    }
}
