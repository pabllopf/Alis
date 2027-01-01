// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ComponentUpdateTypeRegistryGenerator.cs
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
using System.Reflection;
using System.Threading;
using Alis.Core.Ecs.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Alis.Core.Ecs.Generator
{
    /// <summary>
    ///     The component update type registry generator class
    /// </summary>
    /// <seealso cref="IIncrementalGenerator" />
    [Generator(LanguageNames.CSharp)]
    public class ComponentUpdateTypeRegistryGenerator : IIncrementalGenerator
    {
        /// <summary>
        /// The global namespace prefix
        /// </summary>
        private const string GlobalNamespacePrefix = "global::";

        /// <summary>
        ///     The symbol display format
        /// </summary>
        private static SymbolDisplayFormat _symbolDisplayFormat;

        /// <summary>
        ///     Gets the value of the fully qualified type name format
        /// </summary>
        private static SymbolDisplayFormat FullyQualifiedTypeNameFormat => _symbolDisplayFormat ??= new(
            genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
            typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces
        );

        /// <summary>
        ///     Initializes the context
        /// </summary>
        /// <param name="context">The context</param>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValuesProvider<ComponentUpdateItemModel> models = context.SyntaxProvider.CreateSyntaxProvider(
                static (n, _) => n is TypeDeclarationSyntax {BaseList: not null},
                GenerateComponentUpdateModel);

            IncrementalValueProvider<ImmutableArray<ComponentUpdateItemModel>> allModels = models.Where(m => !m.IsDefault).Collect();

            IncrementalValueProvider<bool> needsModuleInitializerPolyfill = context.CompilationProvider.Select(
                static (compilation, _) => compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.ModuleInitializerAttribute") is null);

            IncrementalValueProvider<SourceOutput> mainRegistrationFile = allModels.Combine(needsModuleInitializerPolyfill).Select((pair, ct) =>
                GenerateMonolithicRegistrationFile(
                    pair.Left.Where(c => !c.HasFlag(UpdateModelFlags.IsSelfInit)).ToImmutableArray(),
                    pair.Right,
                    ct)
            );

            context.RegisterImplementationSourceOutput(mainRegistrationFile, RegisterSource);

            IncrementalValuesProvider<SourceOutput> genericComponentFiles = models
                .Where(c => c.HasFlag(UpdateModelFlags.IsSelfInit))
                .Select(GenerateRegisterGenericType);

            context.RegisterImplementationSourceOutput(genericComponentFiles, RegisterSource);

            static void RegisterSource(SourceProductionContext context, SourceOutput output)
            {
                if (output.Name is not null)
                {
                    context.AddSource(output.Name, output.Source);
                }
            }
        }

        /// <summary>
        ///     Generates the component update model using the specified gsc
        /// </summary>
        /// <param name="gsc">The gsc</param>
        /// <param name="ct">The ct</param>
        /// <returns>The component update item model</returns>
        private static ComponentUpdateItemModel GenerateComponentUpdateModel(GeneratorSyntaxContext gsc, CancellationToken ct)
        {
            if (gsc.SemanticModel.GetDeclaredSymbol(gsc.Node, ct) is not INamedTypeSymbol componentTypeSymbol)
            {
                return ComponentUpdateItemModel.Default;
            }

            if (componentTypeSymbol.TypeKind is not (TypeKind.Class or TypeKind.Struct))
            {
                return ComponentUpdateItemModel.Default;
            }

          UpdateModelFlags flags = UpdateModelFlags.None;
            INamedTypeSymbol @interface = null;

            string[] genericArguments = Array.Empty<string>();
            bool needsRegistering = false;

            (needsRegistering, @interface, genericArguments, flags) = InspectComponentInterfaces(componentTypeSymbol, flags, ct);

            if (!needsRegistering || @interface is null)
            {
                return ComponentUpdateItemModel.Default;
            }

            //only components here

            System.Collections.Generic.Stack<string> attributes = new System.Collections.Generic.Stack<string>(1);
            PushUpdateTypeAttributes(ref attributes, gsc.Node, gsc.SemanticModel);

            AddMiscFlags(componentTypeSymbol, ref flags);

string @namespace = null;

            if (!componentTypeSymbol.ContainingNamespace.IsGlobalNamespace)
            {
                @namespace = componentTypeSymbol.ContainingNamespace.ToString();
            }

            TypeDeclarationModel[] nestTypes = GetContainingTypes(componentTypeSymbol);

            bool isAcc =
                componentTypeSymbol.DeclaredAccessibility == Accessibility.Public ||
                componentTypeSymbol.DeclaredAccessibility == Accessibility.Internal;

            bool requiresSelfInit = (nestTypes.Length != 0 && !isAcc) || flags.HasFlag(UpdateModelFlags.IsGeneric);
            if (requiresSelfInit)
            {
                flags |= UpdateModelFlags.IsSelfInit;
            }

            return new ComponentUpdateItemModel(
                flags,
                componentTypeSymbol.ToString(),
                @namespace,
                @interface.Name,
                componentTypeSymbol.Name,
                componentTypeSymbol.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                new EquatableArray<TypeDeclarationModel>(nestTypes),
                new EquatableArray<string>(genericArguments!),
                new EquatableArray<string>(attributes.ToArray())
            );
        }

        /// <summary>
        /// Adds the misc flags using the specified component type symbol
        /// </summary>
        /// <param name="componentTypeSymbol">The component type symbol</param>
        /// <param name="flags">The flags</param>
        private static void AddMiscFlags(INamedTypeSymbol componentTypeSymbol, ref UpdateModelFlags flags)
        {
            if (componentTypeSymbol.IsGenericType)
            {
                flags |= UpdateModelFlags.IsGeneric;
            }

            if (componentTypeSymbol.TypeKind == TypeKind.Class)
            {
                flags |= UpdateModelFlags.IsClass;
            }
            else if (componentTypeSymbol.TypeKind == TypeKind.Struct)
            {
                flags |= UpdateModelFlags.IsStruct;
            }

            if (componentTypeSymbol.IsRecord)
            {
                flags |= UpdateModelFlags.IsRecord;
            }
        }

        /// <summary>
        /// Gets the containing types using the specified component type symbol
        /// </summary>
        /// <param name="componentTypeSymbol">The component type symbol</param>
        /// <returns>The nested type symbols</returns>
        private static TypeDeclarationModel[] GetContainingTypes(INamedTypeSymbol componentTypeSymbol)
        {
            int nestedTypeCount = 0;
            INamedTypeSymbol current = componentTypeSymbol;
            while (current.ContainingType is not null)
            {
                current = current.ContainingType;
                nestedTypeCount++;
            }

            TypeDeclarationModel[] nestedTypeSymbols = new TypeDeclarationModel[nestedTypeCount];
            current = componentTypeSymbol;
            int index = 0;
            while (current.ContainingType is not null)
            {
                current = current.ContainingType;
                nestedTypeSymbols[index++] = new TypeDeclarationModel(
                    current.IsRecord,
                    current.TypeKind,
                    current.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
                );
            }

            nestedTypeSymbols.AsSpan().Reverse();
            return nestedTypeSymbols;
        }

        /// <summary>
        ///     Inspects the component interfaces using the specified symbol
        /// </summary>
        /// <param name="componentTypeSymbol">The component type symbol</param>
        /// <param name="flags">The flags</param>
        /// <param name="ct">The ct</param>
        /// <returns>The inspection results</returns>
        private static (bool needsRegistering, INamedTypeSymbol @interface, string[] genericArguments, UpdateModelFlags flags) InspectComponentInterfaces(INamedTypeSymbol componentTypeSymbol, UpdateModelFlags flags, CancellationToken ct)
        {
            INamedTypeSymbol @interface = null;
            string[] genericArguments = Array.Empty<string>();
            bool needsRegistering = false;

            foreach (INamedTypeSymbol potentialInterface in componentTypeSymbol.AllInterfaces)
            {
                ct.ThrowIfCancellationRequested();

                InspectSingleInterface(potentialInterface, ref @interface, ref genericArguments, ref needsRegistering, ref flags);
            }

            return (needsRegistering, @interface, genericArguments, flags);
        }

        /// <summary>
        /// Inspects the single interface using the specified potential interface
        /// </summary>
        /// <param name="potentialInterface">The potential interface</param>
        /// <param name="@interface">The interface</param>
        /// <param name="genericArguments">The generic arguments</param>
        /// <param name="needsRegistering">The needs registering</param>
        /// <param name="flags">The flags</param>
        private static void InspectSingleInterface(INamedTypeSymbol potentialInterface, ref INamedTypeSymbol @interface, ref string[] genericArguments, ref bool needsRegistering, ref UpdateModelFlags flags)
        {
            if (!potentialInterface.IsOrExtendsIComponentBase())
            {
                return;
            }

            needsRegistering = true;

            if (potentialInterface.IsSpecialComponentInterface())
            {
                ProcessSpecialComponentInterface(potentialInterface, ref @interface, ref flags);
            }
            else if (potentialInterface.IsAlisComponentInterface())
            {
                ProcessAlisComponentInterface(potentialInterface, ref @interface, ref genericArguments);
            }
        }

        /// <summary>
        /// Processes the special component interface using the specified potential interface
        /// </summary>
        /// <param name="potentialInterface">The potential interface</param>
        /// <param name="@interface">The interface</param>
        /// <param name="flags">The flags</param>
        private static void ProcessSpecialComponentInterface(INamedTypeSymbol potentialInterface, ref INamedTypeSymbol @interface, ref UpdateModelFlags flags)
        {
            string name = potentialInterface.ToString();

            if (name != RegistryHelpers.FullyQualifiedTargetInterfaceName)
            {
                flags |= name switch
                {
                    RegistryHelpers.FullyQualifiedInitableInterfaceName => UpdateModelFlags.Initable,
                    RegistryHelpers.FullyQualifiedDestroyableInterfaceName => UpdateModelFlags.Destroyable,
                    _ => UpdateModelFlags.None
                };
            }
            else
            {
                @interface ??= potentialInterface;
            }
        }

        /// <summary>
        /// Processes the alis component interface using the specified potential interface
        /// </summary>
        /// <param name="potentialInterface">The potential interface</param>
        /// <param name="@interface">The interface</param>
        /// <param name="genericArguments">The generic arguments</param>
        private static void ProcessAlisComponentInterface(INamedTypeSymbol potentialInterface, ref INamedTypeSymbol @interface, ref string[] genericArguments)
        {
            @interface = potentialInterface;

            if (@interface.TypeArguments.Length != 0)
            {
                genericArguments = new string[@interface.TypeArguments.Length];

                for (int i = 0; i < @interface.TypeArguments.Length; i++)
                {
                    ITypeSymbol namedTypeSymbol = @interface.TypeArguments[i];
                    genericArguments[i] = namedTypeSymbol.ToDisplayString(FullyQualifiedTypeNameFormat);
                }
            }
        }

        /// <summary>
        ///     Pushes the update type attributes using the specified attributes
        /// </summary>
        /// <param name="attributes">The attributes</param>
        /// <param name="node">The node</param>
        /// <param name="semanticModel">The semantic model</param>
        private static void PushUpdateTypeAttributes(ref System.Collections.Generic.Stack<string> attributes, SyntaxNode node, SemanticModel semanticModel)
        {
            TypeDeclarationSyntax typeDeclaration = (TypeDeclarationSyntax) node;
            IEnumerable<AttributeSyntax> attributeSyntaxes =
                from method in typeDeclaration.Members.OfType<MethodDeclarationSyntax>()
                where method.AttributeLists.Count != 0 && method.Identifier.ToString() == RegistryHelpers.UpdateMethodName
                from attrList in method.AttributeLists
                from attr in attrList.Attributes
                select attr;

            foreach (AttributeSyntax attr in attributeSyntaxes)
            {
                if (semanticModel.GetSymbolInfo(attr).Symbol is IMethodSymbol attrCtor && InheritsFromBase(attrCtor.ContainingType, RegistryHelpers.UpdateTypeAttributeName))
                {
                    attributes.Push(attrCtor.ContainingType.ToString());
                }
            }
        }

        /// <summary>
        ///     Generates the monolithic registration file using the specified models
        /// </summary>
        /// <param name="models">The models</param>
        /// <param name="includeModuleInitializerPolyfill">Whether the compilation lacks the framework module initializer attribute and needs a file-local polyfill</param>
        /// <param name="ct">The ct</param>
        /// <returns>The source output</returns>
        private static SourceOutput GenerateMonolithicRegistrationFile(ImmutableArray<ComponentUpdateItemModel> models, bool includeModuleInitializerPolyfill, CancellationToken ct)
        {
            if (models.Length == 0)
            {
                return new(default(string), string.Empty);
            }

            CodeBuilder cb = CodeBuilder.ThreadShared;

            string version = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";

            cb
                .AppendLine("")
                .AppendLine("// This file was auto generated using Alis's source generator")
                .AppendLine("using global::Alis.Core.Ecs.Updating;")
                .AppendLine("using global::Alis.Core.Ecs.Updating.Runners;")
                .AppendLine("using global::System.Runtime.CompilerServices;")
                .AppendLine()
                .AppendLine("namespace Alis.Core.Ecs.Generator")
                .Scope()
                .AppendLine()
                .Append("[global::System.CodeDom.Compiler.GeneratedCode(\"Alis.Core.Ecs.Generator\", \"").Append(version).AppendLine("\")]")
                .AppendLine("[global::System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]")
                .AppendLine("internal static class AlisComponentRegistry")
                .Scope()
#if UNITY
                .AppendLine("[global::UnityEngine.RuntimeInitializeOnLoadMethod]")
#else
                .AppendLine("[global::System.Runtime.CompilerServices.ModuleInitializer]")
#endif
                .AppendLine("[global::System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]")
                .AppendLine("internal static void RegisterAll()")
                .Scope()
                .Foreach(models.AsSpan(), static (in ComponentUpdateItemModel model, CodeBuilder builder, CancellationToken ct) =>
                {
                    AppendInitalizationMethodBody(builder, in model);
                    ct.ThrowIfCancellationRequested();
                }, ct)
                .Unscope()
                .Unscope()
                .Unscope();

            if (includeModuleInitializerPolyfill)
            {
                cb
                    .AppendLine()
                    .AppendLine("namespace System.Runtime.CompilerServices")
                    .AppendLine("{")
                    .AppendLine("    /// <summary>")
                    .AppendLine("    ///     File-local module initializer attribute used when the target framework does not provide one.")
                    .AppendLine("    /// </summary>")
                    .AppendLine("    [global::System.AttributeUsage(global::System.AttributeTargets.Method, Inherited = false)]")
                    .AppendLine("    file sealed class ModuleInitializerAttribute : global::System.Attribute")
                    .AppendLine("    {")
                    .AppendLine("    }")
                    .AppendLine("}");
            }

            string source = cb.ToString();
            cb.Clear();

            return new("AlisComponentRegistry.g.cs", source);
        }

        /// <summary>
        ///     Appends the initalization method body using the specified cb
        /// </summary>
        /// <param name="cb">The cb</param>
        /// <param name="model">The model</param>
        private static void AppendInitalizationMethodBody(CodeBuilder cb, in ComponentUpdateItemModel model)
        {
            cb
                .Append("GenerationServices.RegisterType(typeof(")
                .Append(GlobalNamespacePrefix).Append(model.FullName)
                .Append("), new ");

            (model.ImplInterface == RegistryHelpers.TargetInterfaceName ? cb.Append("NoneUpdate") : cb.Append("Update"))
                .Append("RunnerFactory")
                .Append('<')
                .Append(GlobalNamespacePrefix).Append(model.FullName);

            foreach (string item in model.GenericArguments)
            {
                cb.Append(", ").Append(item);
            }

            cb.AppendLine(">());");
            foreach (string attrType in model.Attributes)
            {
                cb.Append("GenerationServices.RegisterUpdateMethodAttribute(")
                    .Append("typeof(")
                    .Append(GlobalNamespacePrefix).Append(attrType)
                    .Append("), typeof(")
                    .Append(GlobalNamespacePrefix).Append(model.FullName)
                    .AppendLine("));");
            }

            if (model.HasFlag(UpdateModelFlags.Initable))
            {
                cb.Append("GenerationServices.RegisterInit<")
                    .Append(GlobalNamespacePrefix).Append(model.FullName)
                    .AppendLine(">();");
            }

            if (model.HasFlag(UpdateModelFlags.Destroyable))
            {
                cb.Append("GenerationServices.RegisterDestroy<")
                    .Append(GlobalNamespacePrefix).Append(model.FullName)
                    .AppendLine(">();");
            }

            cb.AppendLine();
        }

        /// <summary>
        ///     Generates the register generic type using the specified model
        /// </summary>
        /// <param name="model">The model</param>
        /// <param name="ct">The ct</param>
        /// <exception cref="NotImplementedException"></exception>
        /// <returns>The source output</returns>
        private static SourceOutput GenerateRegisterGenericType(ComponentUpdateItemModel model, CancellationToken ct)
        {
            //this needs to support older lang versions because unity

            CodeBuilder cb = CodeBuilder.ThreadShared;

            string @namespace = model.Namespace;

            cb
                .AppendLine("")
                .AppendLine("// This file was auto generated using Alis's source generator")
                .AppendLine("using global::Alis.Core.Ecs.Updating;")
                .AppendLine("using global::Alis.Core.Ecs.Updating.Runners;")
                .AppendLine("using global::System.Runtime.CompilerServices;")
                .AppendLine()
                .If(@namespace is not null, @namespace, (ns, c) => c.Append("namespace ").AppendLine(ns).Scope())
                .Foreach(model.NestedTypes,
                    (in TypeDeclarationModel typeInfo, CodeBuilder cb, CancellationToken _) =>
                        cb.Append("partial ").If(typeInfo.IsRecord, c => c.Append("record")).Append(typeInfo.TypeKind switch
                        {
                            TypeKind.Struct => "struct ",
                            TypeKind.Class => "class ",
                            TypeKind.Interface => "interface ",
                            _ => throw new NotImplementedException()
                        }).AppendLine(typeInfo.Name).Scope(), ct)
                .Append("partial ").If(model.IsRecord, c => c.Append("record ")).Append(model.IsStruct ? "struct " : "class ").Append(model.MinimallyQualifiedName).AppendLine()
                .Scope()
                .Append("static ").Append(model.HintName).AppendLine("()")
                .Scope()
                .Execute(in model, (in ComponentUpdateItemModel model, CodeBuilder builder, CancellationToken ct) => AppendInitalizationMethodBody(cb, in model), ct)
                .Unscope()
                .Unscope()
                .Foreach(model.NestedTypes, (in TypeDeclarationModel s, CodeBuilder cb, CancellationToken _) => cb.Unscope(), ct)
                .If(@namespace is not null, c => c.Unscope());

            return new(SanitizeNameForFile(model.FullName), cb.ToString());

            static string SanitizeNameForFile(string name)
            {
                const string FileEnd = ".g.cs";
                Span<char> newName = stackalloc char[name.Length + FileEnd.Length];
                for (int i = 0; i < name.Length; i++)
                {
                    newName[i] = name[i] switch
                    {
                        '<' or '>' => '_',
                        _ => name[i]
                    };
                }

                FileEnd.AsSpan().CopyTo(newName.Slice(name.Length));
                string res = newName.ToString();
                return res;
            }
        }

        /// <summary>
        ///     Inheritses the from base using the specified type symbol
        /// </summary>
        /// <param name="typeSymbol">The type symbol</param>
        /// <param name="baseTypeName">The base type name</param>
        /// <returns>The bool</returns>
        private static bool InheritsFromBase(INamedTypeSymbol typeSymbol, string baseTypeName)
        {
            while (typeSymbol != null)
            {
                if (typeSymbol.ToDisplayString() == baseTypeName)
                {
                    return true;
                }

                typeSymbol = typeSymbol.BaseType;
            }

            return false;
        }
    }
}