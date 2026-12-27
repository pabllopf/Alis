// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ApplicationCatalogGenerator.cs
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
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Alis.Generator
{
    /// <summary>
    ///     Generates a compile-time catalog of application builders and game implementations.
    ///     The catalog supports reflection-free application bootstrapping and tooling in AOT builds.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class ApplicationCatalogGenerator : IIncrementalGenerator
    {
        /// <summary>
        ///     The name of the generated source file.
        /// </summary>
        private const string GeneratedFileName = "ApplicationCatalog.g.cs";

        /// <summary>
        ///     The namespace that contains the builder interface.
        /// </summary>
        private const string BuilderNamespace = "Alis.Core.Aspect.Fluent";

        /// <summary>
        ///     The name of the builder interface.
        /// </summary>
        private const string BuilderInterfaceName = "IBuild";

        /// <summary>
        ///     The namespace that contains the game interface.
        /// </summary>
        private const string GameNamespace = "Alis.Core.Ecs.Systems";

        /// <summary>
        ///     The name of the game interface.
        /// </summary>
        private const string GameInterfaceName = "IGame";

        /// <summary>
        ///     The metadata name of the generic builder interface.
        /// </summary>
        private const string BuilderMetadataName = "Alis.Core.Aspect.Fluent.IBuild`1";

        /// <summary>
        ///     The metadata name of the game interface.
        /// </summary>
        private const string GameMetadataName = "Alis.Core.Ecs.Systems.IGame";

        /// <summary>
        ///     The diagnostic identifier reported when application metadata is missing.
        /// </summary>
        private const string MissingMetadataId = "ALIS0021";

        /// <summary>
        ///     The source generation diagnostic category.
        /// </summary>
        private const string Category = "Source Generation";

        /// <summary>
        ///     The diagnostic descriptor reported when both application interfaces are missing.
        /// </summary>
        private static readonly DiagnosticDescriptor MissingMetadataDescriptor = new DiagnosticDescriptor(
            MissingMetadataId,
            "Application module metadata not found",
            "The expected module types '{0}' and '{1}' were not found in this compilation; the generated application catalog is empty.",
            Category,
            DiagnosticSeverity.Info,
            true);

        /// <summary>
        ///     Initializes the incremental source generator.
        /// </summary>
        /// <param name="context">The generator initialization context.</param>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValuesProvider<ApplicationTypeEntry> entryProvider = context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, _) => node is TypeDeclarationSyntax typeDeclaration && typeDeclaration.BaseList != null,
                    static (syntaxContext, cancellationToken) => FindApplicationType(syntaxContext, cancellationToken))
                .Where(static entry => entry.Name != null);

            IncrementalValueProvider<(Compilation Compilation, ImmutableArray<ApplicationTypeEntry> Entries)> combined = context.CompilationProvider.Combine(entryProvider.Collect());
            context.RegisterSourceOutput(combined, static (productionContext, item) => Execute(productionContext, item.Compilation, item.Entries));
        }

        /// <summary>
        ///     Executes the generation for the supplied compilation and discovered entries.
        /// </summary>
        /// <param name="context">The source production context.</param>
        /// <param name="compilation">The compilation being analyzed.</param>
        /// <param name="entries">The discovered application type entries.</param>
        private static void Execute(SourceProductionContext context, Compilation compilation, ImmutableArray<ApplicationTypeEntry> entries)
        {
            bool hasBuilderSymbol = compilation.GetTypeByMetadataName(BuilderMetadataName) != null;
            bool hasGameSymbol = compilation.GetTypeByMetadataName(GameMetadataName) != null;
            if (!hasBuilderSymbol && !hasGameSymbol)
            {
                context.ReportDiagnostic(Diagnostic.Create(MissingMetadataDescriptor, Location.None, BuilderMetadataName, GameMetadataName));
            }

            List<string> builderNames = new List<string>();
            List<string> gameNames = new List<string>();

            for (int i = 0; i < entries.Length; i++)
            {
                ApplicationTypeEntry entry = entries[i];
                if ((entry.Kind & 1) != 0)
                {
                    builderNames.Add(entry.Name);
                }

                if ((entry.Kind & 2) != 0)
                {
                    gameNames.Add(entry.Name);
                }
            }

            builderNames.Sort(StringComparer.Ordinal);
            gameNames.Sort(StringComparer.Ordinal);
            context.AddSource(GeneratedFileName, SourceText.From(GenerateSource(builderNames, gameNames), Encoding.UTF8));
        }

        /// <summary>
        ///     Finds an application builder or game implementation.
        /// </summary>
        /// <param name="context">The syntax generator context.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The catalog entry, or the default value when the type does not match.</returns>
        private static ApplicationTypeEntry FindApplicationType(GeneratorSyntaxContext context, CancellationToken cancellationToken)
        {
            if (context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken) is not INamedTypeSymbol symbol)
            {
                return default;
            }

            if (symbol.IsAbstract || (symbol.TypeKind != TypeKind.Class && symbol.TypeKind != TypeKind.Struct))
            {
                return default;
            }

            int kind = 0;
            foreach (INamedTypeSymbol implementedInterface in symbol.AllInterfaces)
            {
                INamedTypeSymbol definition = implementedInterface.OriginalDefinition;
                if (definition.ContainingNamespace == null)
                {
                    continue;
                }

                string namespaceName = definition.ContainingNamespace.ToDisplayString();
                if (string.Equals(namespaceName, BuilderNamespace, StringComparison.Ordinal) &&
                    string.Equals(definition.Name, BuilderInterfaceName, StringComparison.Ordinal))
                {
                    kind |= 1;
                }
                else if (string.Equals(namespaceName, GameNamespace, StringComparison.Ordinal) &&
                         string.Equals(definition.Name, GameInterfaceName, StringComparison.Ordinal))
                {
                    kind |= 2;
                }
            }

            if (kind == 0)
            {
                return default;
            }

            return new ApplicationTypeEntry(symbol.ToDisplayString(), kind);
        }

        /// <summary>
        ///     Generates the application catalog source code.
        /// </summary>
        /// <param name="builderNames">The discovered builder type names.</param>
        /// <param name="gameNames">The discovered game type names.</param>
        /// <returns>The generated source code.</returns>
        private static string GenerateSource(List<string> builderNames, List<string> gameNames)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("namespace Alis.Generator");
            builder.AppendLine("{");
            builder.AppendLine("    /// <summary>");
            builder.AppendLine("    ///     Provides compile-time application metadata without runtime reflection.");
            builder.AppendLine("    /// </summary>");
            builder.AppendLine("    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"Alis.Generator\", \"1.0.0.0\")]");
            builder.AppendLine("    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]");
            builder.AppendLine("    internal static class ApplicationCatalog");
            builder.AppendLine("    {");
            AppendStringArray(builder, "        ", "BuilderTypeNames", "The builder implementation type names discovered in this compilation.", builderNames);
            builder.AppendLine();
            AppendStringArray(builder, "        ", "GameTypeNames", "The game implementation type names discovered in this compilation.", gameNames);
            builder.AppendLine("    }");
            builder.AppendLine("}");
            return builder.ToString();
        }

        /// <summary>
        ///     Appends a documented string array field to the generated source.
        /// </summary>
        /// <param name="builder">The target builder.</param>
        /// <param name="indent">The indentation prefix.</param>
        /// <param name="fieldName">The generated field name.</param>
        /// <param name="summary">The XML summary text.</param>
        /// <param name="values">The array values.</param>
        private static void AppendStringArray(StringBuilder builder, string indent, string fieldName, string summary, IReadOnlyList<string> values)
        {
            builder.Append(indent).AppendLine("/// <summary>");
            builder.Append(indent).Append("///     ").AppendLine(summary);
            builder.Append(indent).AppendLine("/// </summary>");
            builder.Append(indent).Append("internal static readonly string[] ").Append(fieldName).AppendLine(" = new string[]");
            builder.Append(indent).AppendLine("{");
            for (int i = 0; i < values.Count; i++)
            {
                builder.Append(indent).Append("    \"").Append(Escape(values[i])).AppendLine("\",");
            }

            builder.Append(indent).AppendLine("};");
        }

        /// <summary>
        ///     Escapes a value for use inside a C# string literal.
        /// </summary>
        /// <param name="value">The value to escape.</param>
        /// <returns>The escaped value.</returns>
        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        /// <summary>
        ///     Describes one discovered application type and its category flags.
        /// </summary>
        private readonly struct ApplicationTypeEntry : IEquatable<ApplicationTypeEntry>
        {
            /// <summary>
            ///     Initializes a new instance of the <see cref="ApplicationTypeEntry" /> struct.
            /// </summary>
            /// <param name="name">The full type name.</param>
            /// <param name="kind">The category flags bitmask.</param>
            internal ApplicationTypeEntry(string name, int kind)
            {
                Name = name;
                Kind = kind;
            }

            /// <summary>
            ///     Gets the full type name.
            /// </summary>
            internal string Name { get; }

            /// <summary>
            ///     Gets the category flags bitmask.
            /// </summary>
            internal int Kind { get; }

            /// <summary>
            ///     Determines whether two entries are equal.
            /// </summary>
            /// <param name="other">The other entry.</param>
            /// <returns>True when both entries describe the same type.</returns>
            public bool Equals(ApplicationTypeEntry other)
            {
                return Kind == other.Kind && string.Equals(Name, other.Name, StringComparison.Ordinal);
            }

            /// <summary>
            ///     Determines whether two objects are equal.
            /// </summary>
            /// <param name="obj">The object to compare.</param>
            /// <returns>True when the object is an equal entry.</returns>
            public override bool Equals(object obj)
            {
                return obj is ApplicationTypeEntry other && Equals(other);
            }

            /// <summary>
            ///     Gets a hash code for the entry.
            /// </summary>
            /// <returns>The hash code.</returns>
            public override int GetHashCode()
            {
                unchecked
                {
                    return (Kind * 397) ^ (Name != null ? StringComparer.Ordinal.GetHashCode(Name) : 0);
                }
            }
        }
    }
}
