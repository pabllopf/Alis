// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GeneratorCoreHelpersCoverageTest.cs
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
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Alis.Core.Ecs.Generator;
using Alis.Core.Ecs.Generator.Models;
using Alis.Core.Ecs.Generator.Structures;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Alis.Core.Ecs.Test.Generator
{
    /// <summary>
    ///     Coverage tests for shared ECS generator helpers and models.
    /// </summary>
    public class GeneratorCoreHelpersCoverageTest
    {
        /// <summary>
        ///     Verifies EquatableArray constructor, equality, hashing and enumeration behavior.
        /// </summary>
        [Fact]
        public void EquatableArray_ShouldSupportConstructionEqualityHashingAndEnumeration()
        {
            int[] source = {1, 2, 3};
            EquatableArray<int> first = new EquatableArray<int>(source);
            source[0] = 99;
            EquatableArray<int> second = new EquatableArray<int>(new[] {1, 2, 3});
            EquatableArray<int> sameLengthDifferent = new EquatableArray<int>(new[] {1, 2, 4});
            EquatableArray<int> differentLength = new EquatableArray<int>(new[] {1, 2});
            EquatableArray<int> empty = new EquatableArray<int>(0);
            EquatableArray<int> defaultArray = default;

            Assert.Equal(3, first.Length);
            Assert.Equal(1, first.Items[0]);
            Assert.True(first == second);
            Assert.False(first != second);
            Assert.False(first.Equals(sameLengthDifferent));
            Assert.False(first.Equals(differentLength));
            Assert.True(first.Equals((object) second));
            Assert.False(first.Equals(null));
            Assert.False(first.Equals("not an array"));
            Assert.True(defaultArray.Equals(defaultArray));
            Assert.False(defaultArray.Equals(first));
            Assert.False(first.Equals(defaultArray));
            Assert.Equal(first.GetHashCode(), second.GetHashCode());
            Assert.Equal(0, empty.Length);
            Assert.Empty(Enumerable.Empty<int>().ToArray());
            int[] enumerated = first.ToArray();
            Assert.Equal(new[] {1, 2, 3}, enumerated);
            IEnumerator<int> genericEnumerator = ((IEnumerable<int>) first).GetEnumerator();
            Assert.True(genericEnumerator.MoveNext());
            Assert.Equal(1, genericEnumerator.Current);
            genericEnumerator.Reset();
            Assert.True(genericEnumerator.MoveNext());
            Assert.Equal(1, genericEnumerator.Current);
            genericEnumerator.Dispose();
            IEnumerator nonGenericEnumerator = ((IEnumerable) first).GetEnumerator();
            Assert.True(nonGenericEnumerator.MoveNext());
            Assert.Equal(1, nonGenericEnumerator.Current);
            nonGenericEnumerator.Reset();
            ReadOnlySpan<int> span = first;
            Assert.Equal(3, span.Length);
            Assert.Throws<ArgumentNullException>(() => new EquatableArray<int>((int[]) null));
        }

        /// <summary>
        ///     Verifies CustomHashCode combine overloads, accumulation and rotation helpers.
        /// </summary>
        [Fact]
        public void CustomHashCode_ShouldComputeDeterministicHashes()
        {
            Assert.Equal(CustomHashCode.Combine(1), CustomHashCode.Combine(1));
            Assert.Equal(CustomHashCode.Combine(1, 2), CustomHashCode.Combine(1, 2));
            Assert.Equal(CustomHashCode.Combine(1, 2, 3), CustomHashCode.Combine(1, 2, 3));
            Assert.Equal(CustomHashCode.Combine(1, 2, 3, 4), CustomHashCode.Combine(1, 2, 3, 4));
            Assert.Equal(CustomHashCode.Combine(1, 2, 3, 4, 5), CustomHashCode.Combine(1, 2, 3, 4, 5));
            Assert.Equal(CustomHashCode.Combine(1, 2, 3, 4, 5, 6), CustomHashCode.Combine(1, 2, 3, 4, 5, 6));
            Assert.Equal(CustomHashCode.Combine(1, 2, 3, 4, 5, 6, 7), CustomHashCode.Combine(1, 2, 3, 4, 5, 6, 7));
            Assert.Equal(CustomHashCode.Combine(1, 2, 3, 4, 5, 6, 7, 8), CustomHashCode.Combine(1, 2, 3, 4, 5, 6, 7, 8));
            Assert.Equal(CustomHashCode.Combine<string>(null), CustomHashCode.Combine<string>(null));
            Assert.NotEqual(CustomHashCode.Combine(1, 2), CustomHashCode.Combine(2, 1));
            Assert.Equal(1u, CustomHashCode.RotateLeft(1u, 0));
            Assert.Equal(2u, CustomHashCode.RotateLeft(1u, 1));
            Assert.Equal(0x80000000u, CustomHashCode.RotateLeft(1u, 31));

            CustomHashCode hash = new CustomHashCode();
            Assert.Equal(hash.ToHashCode(), hash.ToHashCode());
            hash.Add("value");
            hash.Add<string>(null);
            hash.Add(1);
            hash.Add(2);
            hash.Add(3);
            hash.Add(4);
            hash.Add(5);
            hash.Add(6);
            hash.Add(7);
            hash.Add(8);
            int computed = hash.ToHashCode();
            CustomHashCode same = new CustomHashCode();
            same.Add("value");
            same.Add<string>(null);
            same.Add(1);
            same.Add(2);
            same.Add(3);
            same.Add(4);
            same.Add(5);
            same.Add(6);
            same.Add(7);
            same.Add(8);
            Assert.Equal(computed, same.ToHashCode());

            for (int length = 0; length <= 7; length++)
            {
                CustomHashCode instance = new CustomHashCode();
                for (int i = 0; i < length; i++)
                {
                    instance.Add(i + 1);
                }

                Assert.Equal(instance.ToHashCode(), instance.ToHashCode());
            }
        }

        /// <summary>
        ///     Verifies CodeBuilder fluent operations and indentation behavior.
        /// </summary>
        [Fact]
        public void CodeBuilder_ShouldAppendIndentAndResetSharedInstance()
        {
            CodeBuilder builder = new CodeBuilder();
            builder.Append("a").Append("bcd", 1, 2);
            Assert.Equal("acd", builder.ToString());
            builder.Append("def".AsSpan());
            Assert.Equal("acddef", builder.ToString());
            builder.AppendLine("x").AppendLine();
            Assert.Contains("x", builder.ToString());

            CodeBuilder indented = new CodeBuilder();
            indented.Scope().AppendLine("inside").Unscope();
            Assert.Equal("{\n    inside\n}\n", indented.ToString().Replace("\r\n", "\n"));
            Assert.Throws<InvalidOperationException>(() => new CodeBuilder().Outdent());

            int calls = 0;
            CodeBuilder foreachBuilder = new CodeBuilder();
            foreachBuilder.Foreach(new[] {1, 2, 3}.AsSpan(), (in int item, CodeBuilder codeBuilder, CancellationToken token) =>
            {
                calls += item;
                codeBuilder.Append(item);
            }, CancellationToken.None);
            Assert.Equal(6, calls);
            Assert.Equal("123", foreachBuilder.ToString());
            CodeBuilder conditional = new CodeBuilder();
            conditional.If(true, code => code.Append("yes"));
            conditional.If(false, code => code.Append("no"));
            conditional.If(true, "uniform", (value, code) => code.Append(value));
            conditional.If(false, "skipped", (value, code) => code.Append(value));
            conditional.Execute("exec", (in string value, CodeBuilder code, CancellationToken token) => code.Append(value), CancellationToken.None);
            Assert.Equal("yesuniformexec", conditional.ToString());
            Assert.Equal("abc.", new CodeBuilder().AppendWithDot("abc").ToString());
            Assert.Equal(string.Empty, new CodeBuilder().AppendWithDot(null).ToString());
            Assert.Equal(string.Empty, new CodeBuilder().AppendWithDot(string.Empty).ToString());
            CodeBuilder cleared = new CodeBuilder();
            cleared.Append("value").Clear();
            Assert.Equal(string.Empty, cleared.ToString());
            Assert.Equal(4, CodeBuilder.TabsPerIndent);

            CodeBuilder shared = CodeBuilder.ThreadShared;
            shared.Append("data").Scope();
            CodeBuilder sharedAgain = CodeBuilder.ThreadShared;
            Assert.Same(shared, sharedAgain);
            Assert.Equal(string.Empty, sharedAgain.ToString());
            Assert.Equal(0, sharedAgain.Indents);
        }

        /// <summary>
        ///     Verifies Stack push growth and exact array materialization.
        /// </summary>
        [Fact]
        public void Stack_ShouldGrowAndReturnExactArray()
        {
            Alis.Core.Ecs.Generator.Structures.Stack<int> empty = new Alis.Core.Ecs.Generator.Structures.Stack<int>(0);
            Assert.Empty(empty.ToArray());
            Alis.Core.Ecs.Generator.Structures.Stack<int> stack = new Alis.Core.Ecs.Generator.Structures.Stack<int>(0);
            stack.Push(1);
            stack.Push(2);
            stack.Push(3);
            stack._index = 2;
            Assert.Equal(new[] {1, 2}, stack.ToArray());
            stack._index = 3;
            int[] exact = stack.ToArray();
            Assert.Equal(new[] {1, 2, 3}, exact);
        }

        /// <summary>
        ///     Verifies RegistryHelpers namespace and full type name extension methods.
        /// </summary>
        [Fact]
        public void RegistryHelpers_ShouldAppendNamespaceAndFullTypeName()
        {
            StringBuilder builder = new StringBuilder();
            Assert.Same(builder, builder.AppendNamespace(string.Empty));
            Assert.Equal(string.Empty, builder.ToString());
            builder.AppendNamespace("Sample");
            Assert.Equal("Sample.", builder.ToString());
            builder.AppendFullTypeName("Type");
            Assert.Equal("Sample.Type", builder.ToString());
            Assert.Equal("Type", new StringBuilder().AppendFullTypeName("Type").ToString());
        }

        /// <summary>
        ///     Verifies RegistryHelpers symbol predicates against real Roslyn symbols.
        /// </summary>
        [Fact]
        public void RegistryHelpers_ShouldClassifyComponentSymbols()
        {
            const string source = @"
namespace Alis.Core.Aspect.Fluent.Components
{
    public interface IComponentBase { }
    public interface IOnInit : IComponentBase { }
    public interface IOnUpdate : IComponentBase { }
    public interface ICustomUpdate : IOnUpdate { }
}
namespace Other
{
    public interface IComponentBase { }
    public interface IOnUpdate { }
}
public partial class PartialComponent : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
public class NonPartialComponent : Alis.Core.Aspect.Fluent.Components.IOnUpdate { }
public class OtherComponent : Other.IOnUpdate { }";
            Compilation compilation = CreateCompilation(source);

            INamedTypeSymbol componentBase = GetType(compilation, "Alis.Core.Aspect.Fluent.Components.IComponentBase");
            INamedTypeSymbol init = GetType(compilation, "Alis.Core.Aspect.Fluent.Components.IOnInit");
            INamedTypeSymbol update = GetType(compilation, "Alis.Core.Aspect.Fluent.Components.IOnUpdate");
            INamedTypeSymbol customUpdate = GetType(compilation, "Alis.Core.Aspect.Fluent.Components.ICustomUpdate");
            INamedTypeSymbol otherComponentBase = GetType(compilation, "Other.IComponentBase");
            INamedTypeSymbol otherUpdate = GetType(compilation, "Other.IOnUpdate");
            INamedTypeSymbol partial = GetType(compilation, "PartialComponent");
            INamedTypeSymbol nonPartial = GetType(compilation, "NonPartialComponent");
            INamedTypeSymbol otherComponent = GetType(compilation, "OtherComponent");

            Assert.True(componentBase.IsIComponentBase());
            Assert.False(update.IsIComponentBase());
            Assert.True(update.IsOrExtendsIComponentBase());
            Assert.True(customUpdate.IsOrExtendsIComponentBase());
            Assert.True(partial.IsOrExtendsIComponentBase());
            Assert.False(otherComponentBase.IsIComponentBase());
            Assert.False(otherComponent.IsOrExtendsIComponentBase());
            Assert.True(componentBase.IsSpecialComponentInterface());
            Assert.True(init.IsSpecialComponentInterface());
            Assert.False(update.IsSpecialComponentInterface());
            Assert.True(update.IsAlisComponentInterface());
            Assert.True(customUpdate.IsAlisComponentInterface());
            Assert.False(otherUpdate.IsAlisComponentInterface());
            Assert.True(partial.IsPartial());
            Assert.False(nonPartial.IsPartial());
            Assert.False(update.IsPartial());
            Assert.Null(update.ContainingType);
        }

        /// <summary>
        ///     Verifies generator model flags and computed properties.
        /// </summary>
        [Fact]
        public void Models_ShouldExposeFlagsAndDefaults()
        {
            ComponentUpdateItemModel defaultModel = ComponentUpdateItemModel.Default;
            Assert.True(defaultModel.IsDefault);
            Assert.False(defaultModel.IsRecord);
            Assert.False(defaultModel.IsStruct);
            Assert.False(defaultModel.IsGeneric);
            Assert.Equal(string.Empty, defaultModel.FullName);
            Assert.Equal(string.Empty, defaultModel.Namespace);
            Assert.Equal(string.Empty, defaultModel.ImplInterface);
            Assert.Equal(string.Empty, defaultModel.HintName);
            Assert.Equal(string.Empty, defaultModel.MinimallyQualifiedName);
            Assert.True(defaultModel.NestedTypes.Equals(default(EquatableArray<TypeDeclarationModel>)));
            Assert.True(defaultModel.GenericArguments.Equals(default(EquatableArray<string>)));
            Assert.True(defaultModel.Attributes.Equals(default(EquatableArray<string>)));
            Assert.False(defaultModel.HasFlag(UpdateModelFlags.IsClass));

            ComponentUpdateItemModel model = new ComponentUpdateItemModel(
                UpdateModelFlags.IsClass | UpdateModelFlags.IsRecord | UpdateModelFlags.IsGeneric,
                "Sample.Model",
                "Sample",
                "IOnUpdate",
                "Model",
                "Model",
                new EquatableArray<TypeDeclarationModel>(new[] {new TypeDeclarationModel(true, TypeKind.Class, "Outer")}),
                new EquatableArray<string>(new[] {"Arg"}),
                new EquatableArray<string>(new[] {"Attr"}));
            Assert.False(model.IsDefault);
            Assert.True(model.IsRecord);
            Assert.False(model.IsStruct);
            Assert.True(model.IsGeneric);
            Assert.True(model.HasFlag(UpdateModelFlags.IsClass));
            Assert.Equal("Model", model.Name.ToString());

            ComponentUpdateItemModel globalModel = model with {Namespace = null, FullName = "GlobalModel"};
            Assert.Equal("GlobalModel", globalModel.Name.ToString());
            SourceOutput output = new SourceOutput("name", "source");
            Assert.Equal("name", output.Name);
            Assert.Equal("source", output.Source);
            TypeDeclarationModel declaration = new TypeDeclarationModel(true, TypeKind.Struct, "Inner");
            Assert.True(declaration.IsRecord);
            Assert.Equal(TypeKind.Struct, declaration.TypeKind);
            Assert.Equal("Inner", declaration.Name);
            Assert.Equal(1, (int) UpdateModelFlags.IsClass);
            Assert.Equal(2, (int) UpdateModelFlags.IsStruct);
            Assert.Equal(4, (int) UpdateModelFlags.IsGeneric);
            Assert.Equal(8, (int) UpdateModelFlags.Initable);
            Assert.Equal(16, (int) UpdateModelFlags.Destroyable);
            Assert.Equal(32, (int) UpdateModelFlags.IsRecord);
            Assert.Equal(64, (int) UpdateModelFlags.IsSelfInit);
        }

        /// <summary>
        ///     Compiles source code and returns the compilation.
        /// </summary>
        /// <param name="source">The source code.</param>
        /// <returns>The compilation.</returns>
        private static Compilation CreateCompilation(string source)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest));
            MetadataReference[] references = AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                .Where(assembly => !assembly.GetName().Name.StartsWith("Alis", StringComparison.Ordinal))
                .Select(assembly => (MetadataReference) MetadataReference.CreateFromFile(assembly.Location))
                .ToArray();
            return CSharpCompilation.Create(
                "RegistryHelpersTestAssembly",
                new[] {tree},
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        }

        /// <summary>
        ///     Gets a named type symbol by metadata name.
        /// </summary>
        /// <param name="compilation">The compilation.</param>
        /// <param name="metadataName">The metadata name.</param>
        /// <returns>The named type symbol.</returns>
        private static INamedTypeSymbol GetType(Compilation compilation, string metadataName)
        {
            INamedTypeSymbol symbol = compilation.GetTypeByMetadataName(metadataName);
            Assert.NotNull(symbol);
            return symbol;
        }
    }
}
