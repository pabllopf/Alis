// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AotReflectionAnalyzerCoverageTest.cs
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
using System.Linq;
using Alis.Core.Aspect.Fluent.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Moq;
using Xunit;

namespace Alis.Core.Aspect.Fluent.Test
{
    /// <summary>
    ///     Coverage tests for the additional AOT analyzer rules and integration behavior.
    /// </summary>
    public class AotReflectionAnalyzerCoverageTest
    {
        /// <summary>
        ///     Verifies IsSafeTypeProperty handles null properties.
        /// </summary>
        [Fact]
        public void IsSafeTypeProperty_WithNull_ShouldReturnFalse()
        {
            Assert.False(AotReflectionAnalyzer.IsSafeTypeProperty(null));
        }

        /// <summary>
        ///     Verifies all documented metadata-free Type properties are recognized as safe.
        /// </summary>
        /// <param name="propertyName">The property name.</param>
        [Theory]
        [InlineData("IsEnum")]
        [InlineData("IsValueType")]
        [InlineData("IsInterface")]
        [InlineData("IsArray")]
        [InlineData("IsGenericType")]
        [InlineData("IsGenericTypeDefinition")]
        [InlineData("IsGenericParameter")]
        [InlineData("IsClass")]
        [InlineData("IsAbstract")]
        [InlineData("IsSealed")]
        [InlineData("IsPrimitive")]
        [InlineData("IsByRef")]
        [InlineData("IsPointer")]
        public void IsSafeTypeProperty_WithSafeTypeProperty_ShouldReturnTrue(string propertyName)
        {
            Assert.True(AotReflectionAnalyzer.IsSafeTypeProperty(CreateProperty("System.Type", propertyName)));
        }

        /// <summary>
        ///     Verifies metadata-bearing Type properties are not considered safe.
        /// </summary>
        /// <param name="propertyName">The property name.</param>
        [Theory]
        [InlineData("Name")]
        [InlineData("FullName")]
        [InlineData("Assembly")]
        [InlineData("BaseType")]
        [InlineData("isvalueType")]
        [InlineData("")]
        public void IsSafeTypeProperty_WithUnsafeTypeProperty_ShouldReturnFalse(string propertyName)
        {
            Assert.False(AotReflectionAnalyzer.IsSafeTypeProperty(CreateProperty("System.Type", propertyName)));
        }

        /// <summary>
        ///     Verifies properties declared on other types are not considered safe.
        /// </summary>
        [Fact]
        public void IsSafeTypeProperty_WithNonTypeContainingType_ShouldReturnFalse()
        {
            Assert.False(AotReflectionAnalyzer.IsSafeTypeProperty(CreateProperty("System.String", "IsValueType")));
        }

        /// <summary>
        ///     Verifies a null property containing type is not considered safe.
        /// </summary>
        [Fact]
        public void IsSafeTypeProperty_WithNullContainingType_ShouldReturnFalse()
        {
            Assert.False(AotReflectionAnalyzer.IsSafeTypeProperty(CreateProperty(null, "IsEnum")));
        }

        /// <summary>
        ///     Verifies null metadata types are rejected.
        /// </summary>
        [Fact]
        public void IsSourceGeneratedJsonMetadataType_WithNull_ShouldReturnFalse()
        {
            Assert.False(AotReflectionAnalyzer.IsSourceGeneratedJsonMetadataType(null));
        }

        /// <summary>
        ///     Verifies JsonTypeInfo and generic JsonTypeInfo types are recognized.
        /// </summary>
        /// <param name="typeName">The type display name.</param>
        [Theory]
        [InlineData("System.Text.Json.Serialization.Metadata.JsonTypeInfo")]
        [InlineData("System.Text.Json.Serialization.Metadata.JsonTypeInfo<System.String>")]
        public void IsSourceGeneratedJsonMetadataType_WithJsonTypeInfo_ShouldReturnTrue(string typeName)
        {
            Assert.True(AotReflectionAnalyzer.IsSourceGeneratedJsonMetadataType(CreateType(typeName)));
        }

        /// <summary>
        ///     Verifies direct and derived JsonSerializerContext types are recognized.
        /// </summary>
        [Fact]
        public void IsSourceGeneratedJsonMetadataType_WithContextHierarchy_ShouldReturnTrue()
        {
            INamedTypeSymbol contextType = CreateNamedType("System.Text.Json.Serialization.JsonSerializerContext");
            INamedTypeSymbol derivedType = CreateNamedType("Sample.MyContext", contextType);
            INamedTypeSymbol deepDerivedType = CreateNamedType("Sample.DeepContext", derivedType);

            Assert.True(AotReflectionAnalyzer.IsSourceGeneratedJsonMetadataType(contextType));
            Assert.True(AotReflectionAnalyzer.IsSourceGeneratedJsonMetadataType(derivedType));
            Assert.True(AotReflectionAnalyzer.IsSourceGeneratedJsonMetadataType(deepDerivedType));
        }

        /// <summary>
        ///     Verifies unrelated types are not recognized as metadata contracts.
        /// </summary>
        [Fact]
        public void IsSourceGeneratedJsonMetadataType_WithUnrelatedType_ShouldReturnFalse()
        {
            ITypeSymbol type = CreateNamedType("Sample.Plain", CreateNamedType("System.Object"));

            Assert.False(AotReflectionAnalyzer.IsSourceGeneratedJsonMetadataType(type));
        }

        /// <summary>
        ///     Verifies null invocation operations are rejected.
        /// </summary>
        [Fact]
        public void IsSourceGeneratedSerializerInvocation_WithNull_ShouldReturnFalse()
        {
            Assert.False(AotReflectionAnalyzer.IsSourceGeneratedSerializerInvocation(null));
        }

        /// <summary>
        ///     Verifies invocations without metadata arguments are treated as reflection-based.
        /// </summary>
        [Fact]
        public void IsSourceGeneratedSerializerInvocation_WithoutMetadataArgument_ShouldReturnFalse()
        {
            IInvocationOperation invocation = CreateInvocation(CreateArgument(CreateType("System.String")));

            Assert.False(AotReflectionAnalyzer.IsSourceGeneratedSerializerInvocation(invocation));
        }

        /// <summary>
        ///     Verifies an invocation storing a JsonTypeInfo argument is treated as source-generated.
        /// </summary>
        [Fact]
        public void IsSourceGeneratedSerializerInvocation_WithJsonTypeInfoArgument_ShouldReturnTrue()
        {
            IInvocationOperation invocation = CreateInvocation(
                CreateArgument(CreateType("System.String")),
                CreateArgument(CreateType("System.Text.Json.Serialization.Metadata.JsonTypeInfo<Sample.Model>")));

            Assert.True(AotReflectionAnalyzer.IsSourceGeneratedSerializerInvocation(invocation));
        }

        /// <summary>
        ///     Verifies an invocation with a context argument is treated as source-generated.
        /// </summary>
        [Fact]
        public void IsSourceGeneratedSerializerInvocation_WithContextArgument_ShouldReturnTrue()
        {
            IInvocationOperation invocation = CreateInvocation(
                CreateArgument(CreateNamedType("Sample.Context", CreateNamedType("System.Text.Json.Serialization.JsonSerializerContext"))));

            Assert.True(AotReflectionAnalyzer.IsSourceGeneratedSerializerInvocation(invocation));
        }

        /// <summary>
        ///     Verifies invocations with null argument values are handled safely.
        /// </summary>
        [Fact]
        public void IsSourceGeneratedSerializerInvocation_WithNullArgumentValue_ShouldReturnFalse()
        {
            IInvocationOperation invocation = CreateInvocation(CreateNullValueArgument());

            Assert.False(AotReflectionAnalyzer.IsSourceGeneratedSerializerInvocation(invocation));
        }

        /// <summary>
        ///     Verifies invocations without arguments return false.
        /// </summary>
        [Fact]
        public void IsSourceGeneratedSerializerInvocation_WithoutArguments_ShouldReturnFalse()
        {
            Mock<IInvocationOperation> mock = new Mock<IInvocationOperation>();
            mock.SetupGet(operation => operation.Arguments).Returns(ImmutableArray<IArgumentOperation>.Empty);

            Assert.False(AotReflectionAnalyzer.IsSourceGeneratedSerializerInvocation(mock.Object));
        }

        /// <summary>
        ///     Verifies the analyzer reports ALIS006 for dynamic usage.
        /// </summary>
        [Fact]
        public void Analyze_DynamicUsage_ShouldReportALIS006()
        {
            const string code = @"
public class TestClass
{
    public int Invoke()
    {
        dynamic value = 1;
        return value;
    }
}";

            ImmutableArray<Diagnostic> diagnostics = RunAnalyzer(code);

            Assert.Contains(diagnostics, diagnostic => diagnostic.Id == AotReflectionAnalyzer.IdDynamic);
        }

        /// <summary>
        ///     Verifies the analyzer reports ALIS008 for Expression.Compile.
        /// </summary>
        [Fact]
        public void Analyze_ExpressionCompile_ShouldReportALIS008()
        {
            const string code = @"
namespace System.Linq.Expressions
{
    public class Expression
    {
        public void Compile() { }
    }
}
public class TestClass
{
    public void Build()
    {
        System.Linq.Expressions.Expression expression = new System.Linq.Expressions.Expression();
        expression.Compile();
    }
}";

            ImmutableArray<Diagnostic> diagnostics = RunAnalyzer(code, "Test.cs", true, true);

            Assert.Contains(diagnostics, diagnostic => diagnostic.Id == AotReflectionAnalyzer.IdExpressionCompile);
        }

        /// <summary>
        ///     Verifies the analyzer reports ALIS009 for RuntimeHelpers usage.
        /// </summary>
        [Fact]
        public void Analyze_RuntimeHelpers_ShouldReportALIS009()
        {
            const string code = @"
using System.Runtime.CompilerServices;
public class TestClass
{
    public void Prepare()
    {
        RuntimeHelpers.PrepareMethod(typeof(string).GetMethod(""ToString"").MethodHandle);
    }
}";

            ImmutableArray<Diagnostic> diagnostics = RunAnalyzer(code);

            Assert.Contains(diagnostics, diagnostic => diagnostic.Id == AotReflectionAnalyzer.IdRuntimeHelpers);
        }

        /// <summary>
        ///     Verifies safe Type metadata properties do not report reflection diagnostics.
        /// </summary>
        [Fact]
        public void Analyze_SafeTypeProperties_ShouldNotReportReflectionDiagnostic()
        {
            const string code = @"
public class TestClass
{
    public bool Check()
    {
        System.Type type = typeof(string);
        return type.IsValueType || type.IsEnum || type.IsArray;
    }
}";

            ImmutableArray<Diagnostic> diagnostics = RunAnalyzer(code);

            Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id == AotReflectionAnalyzer.IdReflectionApi);
        }

        /// <summary>
        ///     Verifies unsafe Type properties report ALIS001.
        /// </summary>
        [Fact]
        public void Analyze_UnsafeTypeProperty_ShouldReportALIS001()
        {
            const string code = @"
public class TestClass
{
    public string ReadName()
    {
        System.Type type = typeof(string);
        return type.FullName;
    }
}";

            ImmutableArray<Diagnostic> diagnostics = RunAnalyzer(code);

            Assert.Contains(diagnostics, diagnostic => diagnostic.Id == AotReflectionAnalyzer.IdReflectionApi);
        }

        /// <summary>
        ///     Verifies reflection usage inside generated code is ignored.
        /// </summary>
        [Fact]
        public void Analyze_GeneratedCode_ShouldBeIgnored()
        {
            const string code = @"
public class TestClass
{
    public object Create()
    {
        return System.Activator.CreateInstance(typeof(string));
    }
}";

            ImmutableArray<Diagnostic> diagnostics = RunAnalyzer(code, "Test.g.cs");

            Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id.StartsWith("ALIS", StringComparison.Ordinal));
        }

        /// <summary>
        ///     Verifies source-generated System.Text.Json metadata overloads are allowed.
        /// </summary>
        [Fact]
        public void Analyze_SerializerWithJsonTypeInfo_ShouldNotReportSerializationDiagnostic()
        {
            const string code = @"
namespace System.Text.Json.Serialization.Metadata
{
    public class JsonTypeInfo<T> { }
}
namespace System.Text.Json
{
    public static class JsonSerializer
    {
        public static string Serialize<T>(T value) { return string.Empty; }
        public static string Serialize<T>(T value, Serialization.Metadata.JsonTypeInfo<T> info) { return string.Empty; }
    }
}
public class TestClass
{
    public string Safe(object value, System.Text.Json.Serialization.Metadata.JsonTypeInfo<object> info)
    {
        return System.Text.Json.JsonSerializer.Serialize(value, info);
    }
    public string Unsafe(object value)
    {
        return System.Text.Json.JsonSerializer.Serialize(value);
    }
}";

            ImmutableArray<Diagnostic> diagnostics = RunAnalyzer(code, "Test.cs", true);

            Assert.Equal(1, diagnostics.Count(diagnostic => diagnostic.Id == AotReflectionAnalyzer.IdSerialization));
        }

        /// <summary>
        ///     Creates a mock property symbol.
        /// </summary>
        /// <param name="containingType">The containing type display name.</param>
        /// <param name="propertyName">The property name.</param>
        /// <returns>The property symbol.</returns>
        private static IPropertySymbol CreateProperty(string containingType, string propertyName)
        {
            Mock<IPropertySymbol> property = new Mock<IPropertySymbol>();
            property.SetupGet(symbol => symbol.Name).Returns(propertyName);
            if (containingType == null)
            {
                property.SetupGet(symbol => symbol.ContainingType).Returns((INamedTypeSymbol) null);
            }
            else
            {
                Mock<INamedTypeSymbol> type = new Mock<INamedTypeSymbol>();
                type.Setup(symbol => symbol.ToDisplayString(It.IsAny<SymbolDisplayFormat>())).Returns(containingType);
                property.SetupGet(symbol => symbol.ContainingType).Returns(type.Object);
            }

            return property.Object;
        }

        /// <summary>
        ///     Creates a mock type symbol with a display name.
        /// </summary>
        /// <param name="displayName">The display name.</param>
        /// <returns>The type symbol.</returns>
        private static ITypeSymbol CreateType(string displayName)
        {
            Mock<ITypeSymbol> type = new Mock<ITypeSymbol>();
            type.Setup(symbol => symbol.ToDisplayString(It.IsAny<SymbolDisplayFormat>())).Returns(displayName);
            type.SetupGet(symbol => symbol.BaseType).Returns((INamedTypeSymbol) null);
            return type.Object;
        }

        /// <summary>
        ///     Creates a mock named type symbol with an optional base type.
        /// </summary>
        /// <param name="displayName">The display name.</param>
        /// <param name="baseType">The optional base type.</param>
        /// <returns>The named type symbol.</returns>
        private static INamedTypeSymbol CreateNamedType(string displayName, INamedTypeSymbol baseType = null)
        {
            Mock<INamedTypeSymbol> type = new Mock<INamedTypeSymbol>();
            type.Setup(symbol => symbol.ToDisplayString(It.IsAny<SymbolDisplayFormat>())).Returns(displayName);
            type.SetupGet(symbol => symbol.BaseType).Returns(baseType);
            return type.Object;
        }

        /// <summary>
        ///     Creates a mock invocation operation with the supplied arguments.
        /// </summary>
        /// <param name="arguments">The arguments.</param>
        /// <returns>The invocation operation.</returns>
        private static IInvocationOperation CreateInvocation(params IArgumentOperation[] arguments)
        {
            Mock<IInvocationOperation> invocation = new Mock<IInvocationOperation>();
            invocation.SetupGet(operation => operation.Arguments).Returns(ImmutableArray.Create(arguments));
            return invocation.Object;
        }

        /// <summary>
        ///     Creates a mock argument operation with a typed value.
        /// </summary>
        /// <param name="type">The value type.</param>
        /// <returns>The argument operation.</returns>
        private static IArgumentOperation CreateArgument(ITypeSymbol type)
        {
            Mock<IOperation> value = new Mock<IOperation>();
            value.SetupGet(operation => operation.Type).Returns(type);
            Mock<IArgumentOperation> argument = new Mock<IArgumentOperation>();
            argument.SetupGet(operation => operation.Value).Returns(value.Object);
            return argument.Object;
        }

        /// <summary>
        ///     Creates a mock argument operation with a null value.
        /// </summary>
        /// <returns>The argument operation.</returns>
        private static IArgumentOperation CreateNullValueArgument()
        {
            Mock<IArgumentOperation> argument = new Mock<IArgumentOperation>();
            argument.SetupGet(operation => operation.Value).Returns((IOperation) null);
            return argument.Object;
        }

        /// <summary>
        ///     Runs the analyzer over the supplied source code.
        /// </summary>
        /// <param name="sourceCode">The source code.</param>
        /// <param name="path">The optional file path.</param>
        /// <param name="excludeSystemTextJson">Whether to exclude System.Text.Json metadata references.</param>
        /// <param name="excludeSystemLinqExpressions">Whether to exclude System.Linq.Expressions metadata references.</param>
        /// <returns>The analyzer diagnostics.</returns>
        private static ImmutableArray<Diagnostic> RunAnalyzer(string sourceCode, string path = "Test.cs", bool excludeSystemTextJson = false, bool excludeSystemLinqExpressions = false)
        {
            SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(sourceCode, path: path);
            IEnumerable<MetadataReference> references = AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                .Where(assembly => !excludeSystemTextJson || !assembly.GetName().Name.StartsWith("System.Text.Json", StringComparison.Ordinal))
                .Where(assembly => !excludeSystemLinqExpressions || !assembly.GetName().Name.StartsWith("System.Linq.Expressions", StringComparison.Ordinal))
                .Select(assembly => (MetadataReference) MetadataReference.CreateFromFile(assembly.Location));
            CSharpCompilation compilation = CSharpCompilation.Create(
                "AnalyzerTestAssembly",
                new[] {syntaxTree},
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            AotReflectionAnalyzer analyzer = new AotReflectionAnalyzer();
            CompilationWithAnalyzers compilationWithAnalyzers = compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(analyzer));
            return compilationWithAnalyzers.GetAllDiagnosticsAsync().GetAwaiter().GetResult();
        }
    }
}
