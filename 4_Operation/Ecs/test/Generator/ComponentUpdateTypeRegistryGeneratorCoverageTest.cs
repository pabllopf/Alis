// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ComponentUpdateTypeRegistryGeneratorCoverageTest.cs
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
using Alis.Core.Ecs.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace Alis.Core.Ecs.Test.Generator
{
    /// <summary>
    ///     Driver level coverage tests for the ECS component registry generator and analyzer.
    /// </summary>
    public class ComponentUpdateTypeRegistryGeneratorCoverageTest
    {
        /// <summary>
        ///     Base source defining the component interfaces and registration stubs.
        /// </summary>
        private const string BaseSource = @"
using System;
namespace Alis.Core.Aspect.Fluent.Components
{
    public interface IComponentBase { }
    public interface IOnInit : IComponentBase { }
    public interface IOnDestroy : IComponentBase { }
    public interface IOnUpdate : IComponentBase { }
    public interface IOnUpdate<T1> : IComponentBase { }
    public interface IOnUpdate<T1, T2> : IComponentBase { }
}
namespace Alis.Core.Ecs.Updating
{
    public class UpdateTypeAttribute : Attribute { }
    public static class GenerationServices
    {
        public static void RegisterType(Type type, object factory) { }
        public static void RegisterUpdateMethodAttribute(Type attributeType, Type componentType) { }
        public static void RegisterInit<T>() { }
        public static void RegisterDestroy<T>() { }
    }
}
namespace Alis.Core.Ecs.Updating.Runners
{
    public class UpdateRunnerFactory<T> { }
    public class UpdateRunnerFactory<T, T1> { }
    public class UpdateRunnerFactory<T, T1, T2> { }
    public class NoneUpdateRunnerFactory<T> { }
}
";

        /// <summary>
        ///     Verifies registration output for all interface categories and attributes.
        /// </summary>
        [Fact]
        public void Generate_WithComponents_ShouldEmitRegistryAndSelfInitFiles()
        {
            const string source = BaseSource + @"
namespace Sample
{
    public partial class UpdateComponent : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
    public partial class InitComponent : Alis.Core.Aspect.Fluent.Components.IOnInit { }
    public partial class DestroyComponent : Alis.Core.Aspect.Fluent.Components.IOnDestroy { }
    public partial class BothLifecycleComponent : Alis.Core.Aspect.Fluent.Components.IOnInit, Alis.Core.Aspect.Fluent.Components.IOnDestroy { }
    public partial class NoneUpdateComponent : Alis.Core.Aspect.Fluent.Components.IComponentBase { }
    public partial class ArgComponent : Alis.Core.Aspect.Fluent.Components.IOnUpdate<ArgType> { }
    public partial class Arg2Component : Alis.Core.Aspect.Fluent.Components.IOnUpdate<ArgType, string> { }
    public class ArgType { }
    public class CustomUpdateAttribute : Alis.Core.Ecs.Updating.UpdateTypeAttribute { }
    public class NonUpdateAttribute : Attribute { }
    public partial class AttributeComponent : Alis.Core.Aspect.Fluent.Components.IOnUpdate
    {
        [CustomUpdate]
        [NonUpdate]
        public void OnUpdate() { }
        [CustomUpdate]
        public void Other() { }
    }
    public partial struct StructComponent : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
    public partial record class RecordComponent : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
    public partial record struct RecordStructComponent : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
    public partial struct GenericComponent<T> : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
    public partial class Outer
    {
        private partial struct InnerComponent : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
        public partial struct ExposedNested : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
    }
    public class Unrelated { }
    public interface INotComponent { }
}";

            GeneratorDriverRunResult result = RunGenerator(source);

            Assert.Empty(result.Diagnostics.Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning));
            string registry = GetGeneratedText(result, "AlisComponentRegistry.g.cs");
            Assert.Contains("internal static class AlisComponentRegistry", registry);
            Assert.Contains("internal static void RegisterAll()", registry);
            Assert.Contains("file sealed class ModuleInitializerAttribute", registry);
            Assert.Contains("GenerationServices.RegisterType(typeof(global::Sample.UpdateComponent), new UpdateRunnerFactory<global::Sample.UpdateComponent>());", registry);
            Assert.Contains("GenerationServices.RegisterType(typeof(global::Sample.InitComponent), new NoneUpdateRunnerFactory<global::Sample.InitComponent>());", registry);
            Assert.Contains("GenerationServices.RegisterInit<global::Sample.InitComponent>();", registry);
            Assert.Contains("GenerationServices.RegisterDestroy<global::Sample.DestroyComponent>();", registry);
            Assert.Contains("GenerationServices.RegisterInit<global::Sample.BothLifecycleComponent>();", registry);
            Assert.Contains("GenerationServices.RegisterDestroy<global::Sample.BothLifecycleComponent>();", registry);
            Assert.Contains("GenerationServices.RegisterType(typeof(global::Sample.NoneUpdateComponent), new NoneUpdateRunnerFactory<global::Sample.NoneUpdateComponent>());", registry);
            Assert.Contains("UpdateRunnerFactory<global::Sample.ArgComponent, Sample.ArgType>", registry);
            Assert.Contains("UpdateRunnerFactory<global::Sample.Arg2Component, Sample.ArgType", registry);
            Assert.Contains("GenerationServices.RegisterUpdateMethodAttribute(typeof(global::Sample.CustomUpdateAttribute), typeof(global::Sample.AttributeComponent));", registry);
            Assert.DoesNotContain("NonUpdateAttribute", registry);
            Assert.Contains("RecordComponent", registry);
            Assert.Contains("RecordStructComponent", registry);
            Assert.Contains("StructComponent", registry);
            Assert.Contains("ExposedNested", registry);
            Assert.DoesNotContain("GenericComponent", registry);
            Assert.DoesNotContain("InnerComponent", registry);
            Assert.Contains("partial struct GenericComponent<T>", Assert.Single(result.Results[0].GeneratedSources, generated => generated.HintName == "Sample.GenericComponent_T_.g.cs").SourceText.ToString());
            string innerFile = GetGeneratedText(result, "Sample.Outer.InnerComponent.g.cs");
            Assert.Contains("partial class Outer", innerFile);
            Assert.Contains("partial struct InnerComponent", innerFile);
            Assert.Contains("static InnerComponent()", innerFile);
            Assert.DoesNotContain("UpdateTypeAttribute", GetGeneratedText(result, "Sample.GenericComponent_T_.g.cs"));
        }

        /// <summary>
        ///     Verifies that records and generic records use record modifiers in self-init output.
        /// </summary>
        [Fact]
        public void Generate_WithGenericRecord_ShouldEmitRecordModifiers()
        {
            const string source = BaseSource + @"
namespace Sample
{
    public partial record struct GenericRecord<T> : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
    public partial record class GenericRecordClass<T> : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
}";

            GeneratorDriverRunResult result = RunGenerator(source);

            string structFile = GetGeneratedText(result, "Sample.GenericRecord_T_.g.cs");
            string classFile = GetGeneratedText(result, "Sample.GenericRecordClass_T_.g.cs");
            Assert.Contains("partial record struct GenericRecord<T>", structFile);
            Assert.Contains("partial record class GenericRecordClass<T>", classFile);
        }

        /// <summary>
        ///     Verifies that multiple update method attributes are registered.
        /// </summary>
        [Fact]
        public void Generate_WithMultipleUpdateAttributes_ShouldRegisterAll()
        {
            const string source = BaseSource + @"
namespace Sample
{
    public class FirstAttribute : Alis.Core.Ecs.Updating.UpdateTypeAttribute { }
    public class SecondAttribute : Alis.Core.Ecs.Updating.UpdateTypeAttribute { }
    public partial class MultiAttributeComponent : Alis.Core.Aspect.Fluent.Components.IOnUpdate
    {
        [First]
        [Second]
        public void OnUpdate() { }
    }
}";

            GeneratorDriverRunResult result = RunGenerator(source);

            string registry = GetGeneratedText(result, "AlisComponentRegistry.g.cs");
            Assert.Contains("RegisterUpdateMethodAttribute(typeof(global::Sample.FirstAttribute)", registry);
            Assert.Contains("RegisterUpdateMethodAttribute(typeof(global::Sample.SecondAttribute)", registry);
        }

        /// <summary>
        ///     Verifies that no output is generated without component implementations.
        /// </summary>
        [Fact]
        public void Generate_WithoutComponents_ShouldEmitNoSources()
        {
            GeneratorDriverRunResult result = RunGenerator(BaseSource + "namespace Sample { public class Plain { } }");

            Assert.Empty(result.Results[0].GeneratedSources);
        }

        /// <summary>
        ///     Verifies deterministic generation across repeated runs.
        /// </summary>
        [Fact]
        public void Generate_Twice_ShouldProduceIdenticalSources()
        {
            const string source = BaseSource + @"
namespace Sample
{
    public partial class First : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
    public partial class Second : Alis.Core.Aspect.Fluent.Components.IOnInit { }
}";

            GeneratorDriverRunResult first = RunGenerator(source);
            GeneratorDriverRunResult second = RunGenerator(source);

            string[] firstSources = first.Results[0].GeneratedSources.Where(s => s.HintName != null).OrderBy(s => s.HintName, StringComparer.Ordinal).Select(s => s.HintName + ":" + s.SourceText).ToArray();
            string[] secondSources = second.Results[0].GeneratedSources.Where(s => s.HintName != null).OrderBy(s => s.HintName, StringComparer.Ordinal).Select(s => s.HintName + ":" + s.SourceText).ToArray();
            Assert.Equal(firstSources, secondSources);
        }

        /// <summary>
        ///     Verifies the analyzer reports FR0000 for non-partial generic components.
        /// </summary>
        [Fact]
        public void Analyzer_WithNonPartialGenericComponent_ShouldReportFR0000()
        {
            const string source = @"
namespace Alis.Core.Aspect.Fluent.Components
{
    public interface IComponentBase { }
    public interface IOnUpdate : IComponentBase { }
}
namespace Sample
{
    public struct GenericComponent<T> : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
}";

            Diagnostic[] diagnostic = RunAnalyzer(source, "FR0000");

            Diagnostic found = Assert.Single(diagnostic);
            Assert.Equal("FR0000", found.Id);
            Assert.Equal(DiagnosticSeverity.Error, found.Severity);
        }

        /// <summary>
        ///     Verifies the analyzer reports FR0001 and FR0002 for non-partial inaccessible nested components.
        /// </summary>
        [Fact]
        public void Analyzer_WithNonPartialInaccessibleNestedComponent_ShouldReportFR0001AndFR0002()
        {
            const string source = @"
namespace Alis.Core.Aspect.Fluent.Components
{
    public interface IComponentBase { }
    public interface IOnUpdate : IComponentBase { }
}
namespace Sample
{
    public class Outer
    {
        private struct Inner : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
    }
}";

            Diagnostic[] diagnostics = RunAnalyzer(source, "FR0001", "FR0002");

            Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "FR0001");
            Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "FR0002");
        }

        /// <summary>
        ///     Verifies partial outer types avoid the FR0001 diagnostic.
        /// </summary>
        [Fact]
        public void Analyzer_WithPartialOuterAndNonPartialPrivateNested_ShouldReportOnlyFR0002()
        {
            const string source = @"
namespace Alis.Core.Aspect.Fluent.Components
{
    public interface IComponentBase { }
    public interface IOnUpdate : IComponentBase { }
}
namespace Sample
{
    public partial class Outer
    {
        private struct Inner : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
    }
}";

            Diagnostic[] diagnostics = RunAnalyzer(source, "FR0001", "FR0002");

            Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id == "FR0001");
            Assert.Single(diagnostics, diagnostic => diagnostic.Id == "FR0002");
        }

        /// <summary>
        ///     Verifies the analyzer reports FR0003 when multiple update interfaces are implemented.
        /// </summary>
        [Fact]
        public void Analyzer_WithMultipleUpdateInterfaces_ShouldReportFR0003()
        {
            const string source = @"
namespace Alis.Core.Aspect.Fluent.Components
{
    public interface IComponentBase { }
    public interface IOnUpdate : IComponentBase { }
    public interface IOnUpdate<T> : IComponentBase { }
}
namespace Sample
{
    public partial struct Multi : Alis.Core.Aspect.Fluent.Components.IOnUpdate, Alis.Core.Aspect.Fluent.Components.IOnUpdate<int> { }
}";

            Diagnostic[] diagnostics = RunAnalyzer(source, "FR0003");

            Diagnostic found = Assert.Single(diagnostics);
            Assert.Equal("FR0003", found.Id);
            Assert.Equal(DiagnosticSeverity.Warning, found.Severity);
        }

        /// <summary>
        ///     Verifies that valid partial components produce no analyzer diagnostics.
        /// </summary>
        [Fact]
        public void Analyzer_WithValidComponent_ShouldNotReportDiagnostics()
        {
            const string source = @"
namespace Alis.Core.Aspect.Fluent.Components
{
    public interface IComponentBase { }
    public interface IOnUpdate : IComponentBase { }
}
namespace Sample
{
    public partial class Valid : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
    public partial struct Generic<T> : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
    public interface INotComponent { }
    public class Unrelated : INotComponent { }
}";

            Diagnostic[] diagnostics = RunAnalyzer(source, "FR0000", "FR0001", "FR0002", "FR0003");

            Assert.Empty(diagnostics);
        }

        /// <summary>
        ///     Verifies the analyzer supported diagnostics contain the four expected rules.
        /// </summary>
        [Fact]
        public void Analyzer_SupportedDiagnostics_ShouldContainFourRules()
        {
            DiagnosticAnalyzer analyzer = CreateAnalyzer();

            Assert.Equal(4, analyzer.SupportedDiagnostics.Length);
            Assert.Equal(new[] {"FR0000", "FR0001", "FR0002", "FR0003"}, analyzer.SupportedDiagnostics.Select(descriptor => descriptor.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray());
        }

        /// <summary>
        ///     Creates the internal generator analyzer using reflection.
        /// </summary>
        /// <returns>The analyzer instance.</returns>
        private static DiagnosticAnalyzer CreateAnalyzer()
        {
            Type analyzerType = typeof(ComponentUpdateTypeRegistryGenerator).Assembly.GetType("Alis.Core.Ecs.Generator.GeneratorAnalyzer");
            Assert.NotNull(analyzerType);
            return (DiagnosticAnalyzer) Activator.CreateInstance(analyzerType, true);
        }

        /// <summary>
        ///     Runs the analyzer over the supplied source and returns matching diagnostics.
        /// </summary>
        /// <param name="source">The source code.</param>
        /// <param name="ids">The diagnostic IDs to include.</param>
        /// <returns>The matching diagnostics.</returns>
        private static Diagnostic[] RunAnalyzer(string source, params string[] ids)
        {
            CSharpCompilation compilation = CreateCompilation(source);
            DiagnosticAnalyzer analyzer = CreateAnalyzer();
            CompilationWithAnalyzers withAnalyzers = compilation.WithAnalyzers(System.Collections.Immutable.ImmutableArray.Create(analyzer));
            return withAnalyzers.GetAnalyzerDiagnosticsAsync().GetAwaiter().GetResult()
                .Where(diagnostic => ids.Contains(diagnostic.Id))
                .ToArray();
        }

        /// <summary>
        ///     Creates a compilation for the supplied source.
        /// </summary>
        /// <param name="source">The source code.</param>
        /// <returns>The compilation.</returns>
        private static CSharpCompilation CreateCompilation(string source)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest));
            MetadataReference[] references = AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                .Where(assembly => !assembly.GetName().Name.StartsWith("Alis", StringComparison.Ordinal))
                .Select(assembly => (MetadataReference) MetadataReference.CreateFromFile(assembly.Location))
                .ToArray();
            return CSharpCompilation.Create(
                "EcsGeneratorTestAssembly",
                new[] {tree},
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        }

        /// <summary>
        ///     Runs the component registry generator over the supplied source.
        /// </summary>
        /// <param name="source">The source code.</param>
        /// <returns>The generator run result.</returns>
        private static GeneratorDriverRunResult RunGenerator(string source)
        {
            CSharpCompilation compilation = CreateCompilation(source);
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new ComponentUpdateTypeRegistryGenerator().AsSourceGenerator());
            driver = driver.RunGenerators(compilation);
            return driver.GetRunResult();
        }

        /// <summary>
        ///     Gets the generated source text by hint name.
        /// </summary>
        /// <param name="result">The generator run result.</param>
        /// <param name="hintName">The hint name.</param>
        /// <returns>The generated source text.</returns>
        private static string GetGeneratedText(GeneratorDriverRunResult result, string hintName)
        {
            GeneratedSourceResult source = Assert.Single(result.Results[0].GeneratedSources, generated => generated.HintName == hintName);
            return source.SourceText.ToString();
        }
    }
}
