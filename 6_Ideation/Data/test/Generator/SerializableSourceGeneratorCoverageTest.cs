// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SerializableSourceGeneratorCoverageTest.cs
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
using Alis.Core.Aspect.Data.Generator;
using Alis.Core.Aspect.Data.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Xunit;

namespace Alis.Core.Aspect.Data.Test.Generator
{
    /// <summary>
    ///     Driver level and helper coverage tests for the serializable source generator.
    /// </summary>
    public class SerializableSourceGeneratorCoverageTest
    {
        /// <summary>
        ///     Comprehensive model source used to exercise generated code branches.
        /// </summary>
        private const string ComprehensiveSource = @"
using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Data.Json;
namespace Models
{
    [Serializable]
    public partial class BaseModel
    {
        public string BaseText { get; set; }
    }
    [Serializable]
    public partial class SampleModel : BaseModel
    {
        public string Text { get; set; }
        [JsonNativePropertyName(""customAge"")]
        public int Age { get; set; }
        [JsonNativeIgnore]
        public string Ignored { get; set; }
        public bool Flag { get; set; }
        public char Letter { get; set; }
        public byte ByteValue { get; set; }
        public sbyte SByteValue { get; set; }
        public short ShortValue { get; set; }
        public ushort UShortValue { get; set; }
        public uint UIntValue { get; set; }
        public long LongValue { get; set; }
        public ulong ULongValue { get; set; }
        public float FloatValue { get; set; }
        public double DoubleValue { get; set; }
        public decimal DecimalValue { get; set; }
        public int[] Numbers { get; set; }
        public int[,] Grid { get; set; }
        public List<string> Tags { get; set; }
        public Dictionary<string, int> Map { get; set; }
        public DayOfWeek Day { get; set; }
        public DateTime When { get; set; }
        public DateTimeOffset Offset { get; set; }
        public TimeSpan Duration { get; set; }
        public Guid Identifier { get; set; }
        public Uri Link { get; set; }
        public Version Revision { get; set; }
        public ComplexValue Complex { get; set; }
        public ValueData Data { get; set; }
        public string ReadOnly => ""read"";
        private string PrivateValue { get; set; }
        public string this[int index] { get => string.Empty; set { } }
    }
    [Serializable]
    public partial class ComplexValue
    {
        public int Id { get; set; }
    }
    [Serializable]
    public partial struct ValueData
    {
        public int Count { get; set; }
    }
    [Serializable]
    public partial struct SampleStruct
    {
        public int X { get; set; }
        public string Name { get; set; }
    }
}";

        /// <summary>
        ///     Verifies the generator emits compiling code for all property kinds and attributes.
        /// </summary>
        [Fact]
        public void Generate_WithComprehensiveModel_ShouldEmitCompilingCodeForAllBranches()
        {
            (GeneratorDriverRunResult result, Compilation outputCompilation) = RunGenerator(ComprehensiveSource);

            Assert.Equal(5, result.Results[0].GeneratedSources.Length);
            Assert.Contains(result.Results[0].GeneratedSources, source => source.HintName == "SampleModel_Serialization.g.cs");
            Assert.Contains(result.Results[0].GeneratedSources, source => source.HintName == "SampleStruct_Serialization.g.cs");
            string text = GetGeneratedText(result, "SampleModel_Serialization.g.cs");
            Assert.Contains("namespace Models", text);
            Assert.Contains("public partial class SampleModel : IJsonSerializable, IJsonDesSerializable<SampleModel>", text);
            Assert.Contains("\"customAge\"", text);
            Assert.DoesNotContain("Ignored", text);
            Assert.DoesNotContain("PrivateValue", text);
            Assert.DoesNotContain("this[int index]", text);
            Assert.Contains("BaseText", text);
            Assert.Contains("SerializeArray", text);
            Assert.Contains("Serialize2DArray", text);
            Assert.Contains("SerializeCollection", text);
            Assert.Contains("SerializeDictionary", text);
            Assert.Contains("is IJsonSerializable ?", text);
            Assert.Contains("DeserializeArray<int>", text);
            Assert.Contains("Deserialize2DArray<int>", text);
            Assert.Contains("DeserializeList<string>", text);
            Assert.Contains("DeserializeDictionary<string, int>", text);
            Assert.Contains("Enum.TryParse<System.DayOfWeek>", text);
            Assert.Contains("bool.TryParse", text);
            Assert.Contains("char.TryParse", text);
            Assert.Contains("byte.TryParse", text);
            Assert.Contains("sbyte.TryParse", text);
            Assert.Contains("short.TryParse", text);
            Assert.Contains("ushort.TryParse", text);
            Assert.Contains("int.TryParse", text);
            Assert.Contains("uint.TryParse", text);
            Assert.Contains("long.TryParse", text);
            Assert.Contains("ulong.TryParse", text);
            Assert.Contains("float.TryParse", text);
            Assert.Contains("double.TryParse", text);
            Assert.Contains("decimal.TryParse", text);
            Assert.Contains("DateTime.TryParse", text);
            Assert.Contains("DateTimeOffset.TryParse", text);
            Assert.Contains("TimeSpan.TryParse", text);
            Assert.Contains("Guid.TryParse", text);
            Assert.Contains("Uri.TryCreate", text);
            Assert.Contains("new Version", text);
            Assert.Contains("JsonNativeAot.Deserialize<", text);
            Assert.Contains("yield break", text);
            Assert.Contains("public new string ToJson()", text);
            Assert.Contains("public new static SampleModel FromJson(string json)", text);
            Assert.DoesNotContain("result.ReadOnly", text);
            string baseText = GetGeneratedText(result, "BaseModel_Serialization.g.cs");
            Assert.Contains("public string ToJson()", baseText);
            Assert.Contains("public static BaseModel FromJson(string json)", baseText);
            string structText = GetGeneratedText(result, "SampleStruct_Serialization.g.cs");
            Assert.Contains("public partial struct SampleStruct", structText);
            ImmutableArray<Diagnostic> errors = outputCompilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToImmutableArray();
            Assert.True(errors.IsEmpty, string.Join(Environment.NewLine, errors));
            Assert.DoesNotContain(outputCompilation.GetDiagnostics(), diagnostic => diagnostic.Id == "CS0108");
            Assert.Empty(result.Diagnostics.Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning));
        }

        /// <summary>
        ///     Verifies that a base type from another assembly does not contribute properties.
        /// </summary>
        [Fact]
        public void Generate_WithExternalBaseType_ShouldNotIncludeExternalProperties()
        {
            MetadataReference externalReference = CreateExternalBaseReference();
            const string source = @"
using System;
[Serializable]
public partial class ExternalDerived : ExternalBase
{
    public int Own { get; set; }
}";

            (GeneratorDriverRunResult result, Compilation outputCompilation) = RunGenerator(source, externalReference);

            string text = GetGeneratedText(result, "ExternalDerived_Serialization.g.cs");
            Assert.Contains("Own", text);
            Assert.DoesNotContain("ExternalProperty", text);
            Assert.True(outputCompilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToImmutableArray().IsEmpty);
        }

        /// <summary>
        ///     Verifies syntax receiver matching for attribute spellings and documentation.
        /// </summary>
        [Fact]
        public void Generate_WithAttributeSpellings_ShouldOnlyGenerateForSerializableDeclarations()
        {
            const string source = @"
using System;
[Serializable] public partial class First { public int A { get; set; } }
[SerializableAttribute] public partial class Second { public int B { get; set; } }
[System.Serializable] public partial class Qualified { public int C { get; set; } }
[Obsolete] public partial class Other { public int D { get; set; } }
public partial class Plain { public int E { get; set; } }
[Serializable, Obsolete] public partial class Combined { public int F { get; set; } }
";

            (GeneratorDriverRunResult result, Compilation outputCompilation) = RunGenerator(source);

            string[] names = result.Results[0].GeneratedSources.Select(sourceResult => sourceResult.HintName).OrderBy(name => name, StringComparer.Ordinal).ToArray();
            Assert.Equal(new[] {"Combined_Serialization.g.cs", "First_Serialization.g.cs", "Second_Serialization.g.cs"}, names);
            Assert.True(outputCompilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToImmutableArray().IsEmpty);
        }

        /// <summary>
        ///     Verifies that a compilation without candidates produces no output.
        /// </summary>
        [Fact]
        public void Generate_WithoutCandidates_ShouldProduceNoSources()
        {
            (GeneratorDriverRunResult result, _) = RunGenerator("public class Plain { public int Value { get; set; } }");

            Assert.Empty(result.Results[0].GeneratedSources);
        }

        /// <summary>
        ///     Verifies that a null-argument property name attribute falls back to the property name.
        /// </summary>
        [Fact]
        public void SerializationCodeBuilder_WithNullJsonPropertyName_ShouldFallbackToPropertyName()
        {
            const string source = @"
using Alis.Core.Aspect.Data.Json;
public class NullNameModel
{
    [JsonNativePropertyName(null)]
    public int Value { get; set; }
}";
            Compilation compilation = CreateCompilation(source);
            INamedTypeSymbol symbol = compilation.GetTypeByMetadataName("NullNameModel");
            SerializationCodeBuilder builder = new SerializationCodeBuilder(symbol);

            string output = builder.Build();

            Assert.Contains("yield return (\"Value\",", output);
            Assert.Contains("result.Value =", output);
        }

        /// <summary>
        ///     Verifies individual builder methods append the expected documentation and declarations.
        /// </summary>
        [Fact]
        public void SerializationCodeBuilder_IndividualMethods_ShouldBuildSections()
        {
            Compilation compilation = CreateCompilation("namespace TestNs { public class Model { public int Value { get; set; } } }");
            INamedTypeSymbol symbol = compilation.GetTypeByMetadataName("TestNs.Model");
            SerializationCodeBuilder headerBuilder = new SerializationCodeBuilder(symbol);
            headerBuilder.AddFileHeader();
            Assert.Contains("#pragma warning disable CS1591", headerBuilder._stringBuilder.ToString());
            SerializationCodeBuilder namespaceBuilder = new SerializationCodeBuilder(symbol);
            namespaceBuilder.AddNamespaceBegin();
            Assert.Contains("namespace TestNs", namespaceBuilder._stringBuilder.ToString());
            SerializationCodeBuilder classBuilder = new SerializationCodeBuilder(symbol);
            classBuilder.AddClassDeclaration();
            Assert.Contains("public partial class Model", classBuilder._stringBuilder.ToString());
            SerializationCodeBuilder serializationBuilder = new SerializationCodeBuilder(symbol);
            serializationBuilder.AddGetSerializablePropertiesMethod();
            Assert.Contains("yield return (\"Value\",", serializationBuilder._stringBuilder.ToString());
            SerializationCodeBuilder deserializationBuilder = new SerializationCodeBuilder(symbol);
            deserializationBuilder.AddCreateFromPropertiesMethod();
            Assert.Contains("Model result = new Model();", deserializationBuilder._stringBuilder.ToString());
            SerializationCodeBuilder extensionBuilder = new SerializationCodeBuilder(symbol);
            extensionBuilder.AddExtensionMethods();
            Assert.Contains("public string ToJson()", extensionBuilder._stringBuilder.ToString());
            SerializationCodeBuilder helperBuilder = new SerializationCodeBuilder(symbol);
            helperBuilder.AddHelperMethods();
            Assert.Contains("SerializeDictionary", helperBuilder._stringBuilder.ToString());
            SerializationCodeBuilder endBuilder = new SerializationCodeBuilder(symbol);
            endBuilder.AddClassEnd();
            endBuilder.AddNamespaceEnd();
            endBuilder.AddFileFooter();
            Assert.Contains("#pragma warning restore CS1591", endBuilder._stringBuilder.ToString());
        }

        /// <summary>
        ///     Verifies deterministic builder output.
        /// </summary>
        [Fact]
        public void SerializationCodeBuilder_BuildTwice_ShouldBeDeterministic()
        {
            Compilation compilation = CreateCompilation(ComprehensiveSource);
            INamedTypeSymbol symbol = compilation.GetTypeByMetadataName("Models.SampleModel");

            string first = new SerializationCodeBuilder(symbol).Build();
            string second = new SerializationCodeBuilder(symbol).Build();

            Assert.Equal(first, second);
        }

        /// <summary>
        ///     Verifies helper method generation includes all helper methods and behavior.
        /// </summary>
        [Fact]
        public void HelperMethodsGenerator_ShouldGenerateAllHelperMethods()
        {
            string output = HelperMethodsGenerator.GenerateHelperMethods();

            Assert.Contains("private static string SerializeArray(System.Array array)", output);
            Assert.Contains("private static string Serialize2DArray<T>(T[,] array)", output);
            Assert.Contains("private static string SerializeCollection(System.Collections.IEnumerable collection)", output);
            Assert.Contains("private static string SerializeDictionary(System.Collections.IDictionary dictionary)", output);
            Assert.Contains("private static T[] DeserializeArray<T>(string json)", output);
            Assert.Contains("private static T[,] Deserialize2DArray<T>(string json)", output);
            Assert.Contains("private static System.Collections.Generic.List<T> DeserializeList<T>(string json)", output);
            Assert.Contains("private static System.Collections.Generic.Dictionary<TKey, TValue> DeserializeDictionary<TKey, TValue>(string json)", output);
            Assert.Contains("[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]", output);
            Assert.Contains("JsonNativeAot.Serialize", output);
            Assert.Contains("string.IsNullOrWhiteSpace", output);
            Assert.Contains("typeof(T) == typeof(decimal)", output);
        }

        /// <summary>
        ///     Verifies TypeConversionHelper methods across representative type symbols.
        /// </summary>
        [Fact]
        public void TypeConversionHelper_ShouldClassifyTypes()
        {
            const string source = @"
using System;
using System.Collections.Generic;
namespace Types
{
    public enum SampleEnum { A }
    public class SampleClass { }
    public struct SampleStruct { }
    public class Holder
    {
        public List<string> ListField;
        public IList<int> IListField;
        public ICollection<int> CollectionField;
        public IEnumerable<int> EnumerableField;
        public Dictionary<string, int> DictionaryField;
        public string StringField;
        public int IntField;
        public SampleEnum EnumField;
        public SampleClass ClassField;
        public int[] ArrayField;
        public int[,] Array2DField;
        public DateTime DateTimeField;
        public Guid GuidField;
    }
}";
            Compilation compilation = CreateCompilation(source);
            INamedTypeSymbol holder = compilation.GetTypeByMetadataName("Types.Holder");
            ITypeSymbol FieldType(string name) => ((IFieldSymbol) holder.GetMembers(name).Single()).Type;

            Assert.True(TypeConversionHelper.IsListOrCollection(FieldType("ListField")));
            Assert.True(TypeConversionHelper.IsListOrCollection(FieldType("IListField")));
            Assert.True(TypeConversionHelper.IsListOrCollection(FieldType("CollectionField")));
            Assert.True(TypeConversionHelper.IsListOrCollection(FieldType("EnumerableField")));
            Assert.False(TypeConversionHelper.IsListOrCollection(FieldType("DictionaryField")));
            Assert.False(TypeConversionHelper.IsListOrCollection(FieldType("StringField")));
            Assert.False(TypeConversionHelper.IsListOrCollection(null));
            Assert.True(TypeConversionHelper.IsDictionary(FieldType("DictionaryField")));
            Assert.False(TypeConversionHelper.IsDictionary(FieldType("StringField")));
            Assert.False(TypeConversionHelper.IsDictionary(null));
            Assert.False(TypeConversionHelper.IsComplexType(FieldType("IntField")));
            Assert.False(TypeConversionHelper.IsComplexType(FieldType("EnumField")));
            Assert.False(TypeConversionHelper.IsComplexType(FieldType("DateTimeField")));
            Assert.False(TypeConversionHelper.IsComplexType(FieldType("GuidField")));
            Assert.True(TypeConversionHelper.IsComplexType(FieldType("ClassField")));
            Assert.True(TypeConversionHelper.IsComplexType(FieldType("ListField")));
            Assert.False(TypeConversionHelper.IsComplexType(null));
            Assert.True(TypeConversionHelper.IsSpecialType("System.DateTime"));
            Assert.True(TypeConversionHelper.IsSpecialType("System.Version"));
            Assert.False(TypeConversionHelper.IsSpecialType("System.String"));
            Assert.False(TypeConversionHelper.IsSpecialType(null));
            Assert.True(TypeConversionHelper.IsArrayType(FieldType("ArrayField")));
            Assert.False(TypeConversionHelper.IsArrayType(FieldType("ArrayField"), 2));
            Assert.True(TypeConversionHelper.IsArrayType(FieldType("Array2DField"), 2));
            Assert.False(TypeConversionHelper.IsArrayType(FieldType("StringField")));
            Assert.False(TypeConversionHelper.IsArrayType(null));
            Assert.True(TypeConversionHelper.IsReferenceType(FieldType("StringField")));
            Assert.True(TypeConversionHelper.IsReferenceType(FieldType("ClassField")));
            Assert.False(TypeConversionHelper.IsReferenceType(FieldType("IntField")));
            Assert.False(TypeConversionHelper.IsReferenceType(null));
        }

        /// <summary>
        ///     Creates an in-memory assembly containing a public external base class.
        /// </summary>
        /// <returns>The metadata reference.</returns>
        private static MetadataReference CreateExternalBaseReference()
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText("public class ExternalBase { public string ExternalProperty { get; set; } }");
            CSharpCompilation compilation = CSharpCompilation.Create(
                "ExternalBaseAssembly",
                new[] {tree},
                GetRuntimeReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            using MemoryStream stream = new MemoryStream();
            EmitResult result = compilation.Emit(stream);
            Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
            return MetadataReference.CreateFromImage(stream.ToArray());
        }

        /// <summary>
        ///     Creates a compilation referencing the Data assembly.
        /// </summary>
        /// <param name="source">The source code.</param>
        /// <param name="additionalReferences">Optional additional references.</param>
        /// <returns>The compilation.</returns>
        private static CSharpCompilation CreateCompilation(string source, params MetadataReference[] additionalReferences)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest));
            IEnumerable<MetadataReference> references = GetRuntimeReferences()
                .Concat(new[] {(MetadataReference) MetadataReference.CreateFromFile(typeof(IJsonSerializable).Assembly.Location)})
                .Concat(additionalReferences);
            return CSharpCompilation.Create(
                "DataGeneratorTestAssembly",
                new[] {tree},
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        }

        /// <summary>
        ///     Gets runtime metadata references excluding Alis assemblies.
        /// </summary>
        /// <returns>The metadata references.</returns>
        private static IEnumerable<MetadataReference> GetRuntimeReferences()
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                .Where(assembly => !assembly.GetName().Name.StartsWith("Alis", StringComparison.Ordinal))
                .Select(assembly => (MetadataReference) MetadataReference.CreateFromFile(assembly.Location));
        }

        /// <summary>
        ///     Runs the serializable source generator and returns the result and output compilation.
        /// </summary>
        /// <param name="source">The source code.</param>
        /// <param name="additionalReferences">Optional additional references.</param>
        /// <returns>The generator result and output compilation.</returns>
        private static (GeneratorDriverRunResult Result, Compilation OutputCompilation) RunGenerator(string source, params MetadataReference[] additionalReferences)
        {
            CSharpCompilation compilation = CreateCompilation(source, additionalReferences);
            GeneratorDriver driver = CSharpGeneratorDriver.Create(
                new ISourceGenerator[] {new SerializableSourceGenerator()},
                parseOptions: CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest));
            driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> diagnostics);
            Assert.Empty(diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
            return (driver.GetRunResult(), outputCompilation);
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
