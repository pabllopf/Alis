// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ResourceAccessorGeneratorCoverageTest.cs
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
using Alis.Core.Aspect.Memory.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace Alis.Core.Aspect.Memory.Test.Generator
{
    /// <summary>
    ///     Coverage tests for the resource accessor generator and generated runtime helpers.
    /// </summary>
    public class ResourceAccessorGeneratorCoverageTest
    {
        /// <summary>
        ///     Verifies generated ResourceAnchor and AssemblyLoader behavior in the test assembly.
        /// </summary>
        [Fact]
        public void GeneratedResourceAnchor_ShouldHandleMissingResources()
        {
            Assert.Null(ResourceAnchor.LoadResource(null));
            Assert.Null(ResourceAnchor.LoadResource(string.Empty));
            Assert.Null(ResourceAnchor.LoadResource("missing.file"));
            Assert.Null(ResourceAnchor.ReadText(null));
            Assert.Null(ResourceAnchor.ReadText("missing.file"));
            Assert.Null(ResourceAnchor.LoadAsset());
        }

        /// <summary>
        ///     Verifies that calling the generated module initializer is safe.
        /// </summary>
        [Fact]
        public void GeneratedAssemblyLoader_EnsureLoaded_ShouldNotThrow()
        {
            Exception exception = Record.Exception(AssemblyLoader.EnsureLoaded);

            Assert.Null(exception);
        }

        /// <summary>
        ///     Verifies that a console executable generates the loader source.
        /// </summary>
        [Fact]
        public void Generate_ForConsoleApplication_ShouldEmitLoader()
        {
            GeneratorDriverRunResult result = Run(OutputKind.ConsoleApplication, "Resettable.Assembly", null, null, null);

            Assert.Empty(result.Diagnostics);
            GeneratedSourceResult generated = Assert.Single(result.Results[0].GeneratedSources);
            Assert.Equal("AssemblyLoader.g.cs", generated.HintName);
            string text = generated.SourceText.ToString();
            Assert.Contains("internal static class ResourceAnchor", text);
            Assert.Contains("private const string ResourceName = \"Alis.Assets.assets.zip\";", text);
            Assert.Contains("public static Stream LoadAsset()", text);
            Assert.Contains("public static Stream LoadResource(string fileName)", text);
            Assert.Contains("public static string ReadText(string fileName)", text);
            Assert.Contains("public static class AssemblyLoader", text);
            Assert.Contains("[ModuleInitializer]", text);
            Assert.Contains("public static void EnsureLoaded()", text);
            Assert.Contains("RegisterAssembly(\"Resettable.Assembly\", assetLoader);", text);
        }

        /// <summary>
        ///     Verifies that a Windows executable generates the loader source.
        /// </summary>
        [Fact]
        public void Generate_ForWindowsApplication_ShouldEmitLoader()
        {
            GeneratorDriverRunResult result = Run(OutputKind.WindowsApplication, "Windows.App", null, null, null);

            Assert.Empty(result.Diagnostics);
            Assert.Single(result.Results[0].GeneratedSources);
        }

        /// <summary>
        ///     Verifies that mobile library compilations with executable metadata generate the loader.
        /// </summary>
        /// <param name="targetFramework">The target framework.</param>
        /// <param name="outputType">The MSBuild output type.</param>
        /// <param name="androidApplication">The Android application flag.</param>
        [Theory]
        [InlineData("net10.0-android", "Exe", null)]
        [InlineData("net10.0-ios", "WinExe", null)]
        [InlineData("NET10.0-ANDROID", "exe", null)]
        [InlineData("net10.0-ios", null, "true")]
        [InlineData("net10.0-android", "Library", "TRUE")]
        public void Generate_ForMobileExecutableLibrary_ShouldEmitLoader(string targetFramework, string outputType, string androidApplication)
        {
            GeneratorDriverRunResult result = Run(OutputKind.DynamicallyLinkedLibrary, "Mobile.App", targetFramework, outputType, androidApplication);

            Assert.Empty(result.Diagnostics);
            Assert.Single(result.Results[0].GeneratedSources);
        }

        /// <summary>
        ///     Verifies that non-executable compilations report ALIS0013 and emit no source.
        /// </summary>
        /// <param name="outputKind">The compilation output kind.</param>
        /// <param name="targetFramework">The target framework.</param>
        /// <param name="outputType">The MSBuild output type.</param>
        /// <param name="androidApplication">The Android application flag.</param>
        [Theory]
        [InlineData(OutputKind.DynamicallyLinkedLibrary, null, null, null)]
        [InlineData(OutputKind.DynamicallyLinkedLibrary, "net10.0", "Exe", null)]
        [InlineData(OutputKind.DynamicallyLinkedLibrary, "net10.0-android", "Library", null)]
        [InlineData(OutputKind.DynamicallyLinkedLibrary, "net10.0-ios", null, "false")]
        [InlineData(OutputKind.NetModule, "net10.0-android", "Exe", "true")]
        [InlineData(OutputKind.WindowsRuntimeApplication, null, null, null)]
        public void Generate_ForNonExecutableProject_ShouldReportALIS0013(OutputKind outputKind, string targetFramework, string outputType, string androidApplication)
        {
            GeneratorDriverRunResult result = Run(outputKind, "Library.Assembly", targetFramework, outputType, androidApplication);

            Diagnostic diagnostic = Assert.Single(result.Diagnostics);
            Assert.Equal("ALIS0013", diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Info, diagnostic.Severity);
            Assert.Empty(result.Results[0].GeneratedSources);
        }

        /// <summary>
        ///     Runs the generator with the supplied project metadata.
        /// </summary>
        /// <param name="outputKind">The compilation output kind.</param>
        /// <param name="assemblyName">The assembly name.</param>
        /// <param name="targetFramework">The target framework property.</param>
        /// <param name="outputType">The output type property.</param>
        /// <param name="androidApplication">The Android application property.</param>
        /// <returns>The generator run result.</returns>
        private static GeneratorDriverRunResult Run(OutputKind outputKind, string assemblyName, string targetFramework, string outputType, string androidApplication)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText("public class Program { public static void Main() { } }");
            MetadataReference[] references = AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                .Select(assembly => (MetadataReference) MetadataReference.CreateFromFile(assembly.Location))
                .ToArray();
            CSharpCompilation compilation = CSharpCompilation.Create(
                assemblyName,
                new[] {tree},
                references,
                new CSharpCompilationOptions(outputKind));
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
            if (targetFramework != null)
            {
                values["build_property.TargetFramework"] = targetFramework;
            }

            if (outputType != null)
            {
                values["build_property.OutputType"] = outputType;
            }

            if (androidApplication != null)
            {
                values["build_property.AndroidApplication"] = androidApplication;
            }

            TestAnalyzerConfigOptionsProvider provider = new TestAnalyzerConfigOptionsProvider(values);
            GeneratorDriver driver = CSharpGeneratorDriver.Create(
                new[] {new ResourceAccessorGenerator().AsSourceGenerator()},
                parseOptions: CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest),
                optionsProvider: provider);
            driver = driver.RunGenerators(compilation);
            return driver.GetRunResult();
        }

        /// <summary>
        ///     Minimal analyzer configuration provider used to supply MSBuild properties.
        /// </summary>
        private sealed class TestAnalyzerConfigOptionsProvider : AnalyzerConfigOptionsProvider
        {
            /// <summary>
            ///     The global options.
            /// </summary>
            private readonly AnalyzerConfigOptions _globalOptions;

            /// <summary>
            ///     Initializes a new instance of the <see cref="TestAnalyzerConfigOptionsProvider" /> class.
            /// </summary>
            /// <param name="values">The global option values.</param>
            internal TestAnalyzerConfigOptionsProvider(IReadOnlyDictionary<string, string> values)
            {
                _globalOptions = new TestAnalyzerConfigOptions(values);
            }

            /// <summary>
            ///     Gets the global options.
            /// </summary>
            public override AnalyzerConfigOptions GlobalOptions => _globalOptions;

            /// <summary>
            ///     Gets options for a syntax tree.
            /// </summary>
            /// <param name="tree">The syntax tree.</param>
            /// <returns>The options.</returns>
            public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => new TestAnalyzerConfigOptions(new Dictionary<string, string>());

            /// <summary>
            ///     Gets options for an additional text file.
            /// </summary>
            /// <param name="text">The additional text.</param>
            /// <returns>The options.</returns>
            public override AnalyzerConfigOptions GetOptions(AdditionalText text) => new TestAnalyzerConfigOptions(new Dictionary<string, string>());
        }

        /// <summary>
        ///     Minimal analyzer configuration options backed by a dictionary.
        /// </summary>
        private sealed class TestAnalyzerConfigOptions : AnalyzerConfigOptions
        {
            /// <summary>
            ///     The option values.
            /// </summary>
            private readonly IReadOnlyDictionary<string, string> _values;

            /// <summary>
            ///     Initializes a new instance of the <see cref="TestAnalyzerConfigOptions" /> class.
            /// </summary>
            /// <param name="values">The option values.</param>
            internal TestAnalyzerConfigOptions(IReadOnlyDictionary<string, string> values)
            {
                _values = values;
            }

            /// <summary>
            ///     Tries to read an option value.
            /// </summary>
            /// <param name="key">The option key.</param>
            /// <param name="value">The option value.</param>
            /// <returns>True when the option exists.</returns>
            public override bool TryGetValue(string key, out string value) => _values.TryGetValue(key, out value);
        }
    }
}
