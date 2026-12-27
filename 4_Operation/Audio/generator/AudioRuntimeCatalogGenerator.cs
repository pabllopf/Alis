// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioRuntimeCatalogGenerator.cs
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
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Alis.Core.Audio.Generator
{
    /// <summary>
    ///     Generates a compile-time catalog of audio player implementations and audio bus metadata.
    ///     The catalog removes the need for reflection when tooling, tests or engines enumerate audio types.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class AudioRuntimeCatalogGenerator : IIncrementalGenerator
    {
        /// <summary>
        ///     The name of the generated source file.
        /// </summary>
        private const string GeneratedFileName = "AudioRuntimeCatalog.g.cs";

        /// <summary>
        ///     The metadata name of the audio bus enum.
        /// </summary>
        private const string AudioBusMetadataName = "Alis.Core.Audio.AudioBus";

        /// <summary>
        ///     The namespace that contains the audio player interface.
        /// </summary>
        private const string PlayerInterfaceNamespace = "Alis.Core.Audio.Interfaces";

        /// <summary>
        ///     The name of the audio player interface.
        /// </summary>
        private const string PlayerInterfaceName = "IPlayer";

        /// <summary>
        ///     The diagnostic identifier reported when the audio bus metadata is missing.
        /// </summary>
        private const string MissingMetadataId = "ALIS0015";

        /// <summary>
        ///     The source generation diagnostic category.
        /// </summary>
        private const string Category = "Source Generation";

        /// <summary>
        ///     The diagnostic descriptor reported when the audio bus enum is not present.
        /// </summary>
        private static readonly DiagnosticDescriptor MissingMetadataDescriptor = new DiagnosticDescriptor(
            MissingMetadataId,
            "Audio module metadata not found",
            "The expected module type '{0}' was not found in this compilation; the generated audio catalog contains no metadata for it.",
            Category,
            DiagnosticSeverity.Info,
            true);

        /// <summary>
        ///     Initializes the incremental source generator.
        /// </summary>
        /// <param name="context">The generator initialization context.</param>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValuesProvider<string> playerProvider = context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, _) => node is TypeDeclarationSyntax typeDeclaration && typeDeclaration.BaseList != null,
                    static (syntaxContext, cancellationToken) => FindInterfaceImplementation(syntaxContext, cancellationToken))
                .Where(static name => name != null);

            IncrementalValueProvider<(Compilation Compilation, ImmutableArray<string> PlayerNames)> combined = context.CompilationProvider.Combine(playerProvider.Collect());
            context.RegisterSourceOutput(combined, static (productionContext, item) => Execute(productionContext, item.Compilation, item.PlayerNames));
        }

        /// <summary>
        ///     Executes the generation for the supplied compilation and discovered player names.
        /// </summary>
        /// <param name="context">The source production context.</param>
        /// <param name="compilation">The compilation being analyzed.</param>
        /// <param name="playerNames">The player implementation names found in source.</param>
        private static void Execute(SourceProductionContext context, Compilation compilation, ImmutableArray<string> playerNames)
        {
            string[] audioBusNames;
            int[] audioBusValues;
            if (!TryReadEnum(compilation, AudioBusMetadataName, out audioBusNames, out audioBusValues))
            {
                audioBusNames = Array.Empty<string>();
                audioBusValues = Array.Empty<int>();
                context.ReportDiagnostic(Diagnostic.Create(MissingMetadataDescriptor, Location.None, AudioBusMetadataName));
            }

            List<string> sortedPlayers = new List<string>(playerNames.Length);
            for (int i = 0; i < playerNames.Length; i++)
            {
                if (playerNames[i] != null)
                {
                    sortedPlayers.Add(playerNames[i]);
                }
            }

            sortedPlayers.Sort(StringComparer.Ordinal);
            context.AddSource(GeneratedFileName, SourceText.From(GenerateSource(sortedPlayers, audioBusNames, audioBusValues), Encoding.UTF8));
        }

        /// <summary>
        ///     Finds a concrete type that implements the audio player interface.
        /// </summary>
        /// <param name="context">The syntax generator context.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The full type name, or null when the type is not a matching implementation.</returns>
        private static string FindInterfaceImplementation(GeneratorSyntaxContext context, System.Threading.CancellationToken cancellationToken)
        {
            if (context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken) is not INamedTypeSymbol symbol)
            {
                return null;
            }

            if (symbol.IsAbstract || (symbol.TypeKind != TypeKind.Class && symbol.TypeKind != TypeKind.Struct))
            {
                return null;
            }

            foreach (INamedTypeSymbol implementedInterface in symbol.AllInterfaces)
            {
                INamedTypeSymbol definition = implementedInterface.OriginalDefinition;
                if (string.Equals(definition.Name, PlayerInterfaceName, StringComparison.Ordinal) &&
                    definition.ContainingNamespace != null &&
                    string.Equals(definition.ContainingNamespace.ToDisplayString(), PlayerInterfaceNamespace, StringComparison.Ordinal))
                {
                    return symbol.ToDisplayString();
                }
            }

            return null;
        }

        /// <summary>
        ///     Reads the names and numeric values of an enum symbol.
        /// </summary>
        /// <param name="compilation">The compilation to inspect.</param>
        /// <param name="metadataName">The enum metadata name.</param>
        /// <param name="names">The enum member names sorted by value.</param>
        /// <param name="values">The enum member values sorted by value.</param>
        /// <returns>True when the enum was found; otherwise false.</returns>
        private static bool TryReadEnum(Compilation compilation, string metadataName, out string[] names, out int[] values)
        {
            INamedTypeSymbol enumSymbol = compilation.GetTypeByMetadataName(metadataName);
            if (enumSymbol == null || enumSymbol.TypeKind != TypeKind.Enum)
            {
                names = Array.Empty<string>();
                values = Array.Empty<int>();
                return false;
            }

            List<EnumMember> members = new List<EnumMember>();
            foreach (ISymbol member in enumSymbol.GetMembers())
            {
                if (member is IFieldSymbol field && field.HasConstantValue && field.IsStatic)
                {
                    int numericValue;
                    try
                    {
                        numericValue = Convert.ToInt32(field.ConstantValue, CultureInfo.InvariantCulture);
                    }
                    catch (Exception)
                    {
                        continue;
                    }

                    members.Add(new EnumMember(field.Name, numericValue));
                }
            }

            members.Sort(static (left, right) =>
            {
                int comparison = left.Value.CompareTo(right.Value);
                return comparison != 0 ? comparison : string.CompareOrdinal(left.Name, right.Name);
            });

            names = new string[members.Count];
            values = new int[members.Count];
            for (int i = 0; i < members.Count; i++)
            {
                names[i] = members[i].Name;
                values[i] = members[i].Value;
            }

            return true;
        }

        /// <summary>
        ///     Generates the catalog source code.
        /// </summary>
        /// <param name="playerNames">The discovered player implementation names.</param>
        /// <param name="audioBusNames">The audio bus names.</param>
        /// <param name="audioBusValues">The audio bus values.</param>
        /// <returns>The generated source code.</returns>
        private static string GenerateSource(List<string> playerNames, string[] audioBusNames, int[] audioBusValues)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("namespace Alis.Core.Audio.Generator");
            builder.AppendLine("{");
            builder.AppendLine("    /// <summary>");
            builder.AppendLine("    ///     Provides compile-time audio module metadata without runtime reflection.");
            builder.AppendLine("    /// </summary>");
            builder.AppendLine("    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"Alis.Core.Audio.Generator\", \"1.0.0.0\")]");
            builder.AppendLine("    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]");
            builder.AppendLine("    internal static class AudioRuntimeCatalog");
            builder.AppendLine("    {");
            AppendStringArray(builder, "        ", "PlayerTypeNames", "The audio player implementation type names discovered in this compilation.", playerNames);
            builder.AppendLine();
            AppendStringArray(builder, "        ", "AudioBusNames", "The names of the audio buses ordered by numeric value.", audioBusNames);
            builder.AppendLine();
            AppendIntArray(builder, "        ", "AudioBusValues", "The numeric values of the audio buses ordered by numeric value.", audioBusValues);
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
        ///     Appends a documented integer array field to the generated source.
        /// </summary>
        /// <param name="builder">The target builder.</param>
        /// <param name="indent">The indentation prefix.</param>
        /// <param name="fieldName">The generated field name.</param>
        /// <param name="summary">The XML summary text.</param>
        /// <param name="values">The array values.</param>
        private static void AppendIntArray(StringBuilder builder, string indent, string fieldName, string summary, IReadOnlyList<int> values)
        {
            builder.Append(indent).AppendLine("/// <summary>");
            builder.Append(indent).Append("///     ").AppendLine(summary);
            builder.Append(indent).AppendLine("/// </summary>");
            builder.Append(indent).Append("internal static readonly int[] ").Append(fieldName).AppendLine(" = new int[]");
            builder.Append(indent).AppendLine("{");
            for (int i = 0; i < values.Count; i++)
            {
                builder.Append(indent).Append("    ").Append(values[i].ToString(CultureInfo.InvariantCulture)).AppendLine(",");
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
        ///     Describes one enum member while sorting catalog metadata.
        /// </summary>
        private readonly struct EnumMember
        {
            /// <summary>
            ///     Initializes a new instance of the <see cref="EnumMember" /> struct.
            /// </summary>
            /// <param name="name">The enum member name.</param>
            /// <param name="value">The enum member numeric value.</param>
            internal EnumMember(string name, int value)
            {
                Name = name;
                Value = value;
            }

            /// <summary>
            ///     Gets the enum member name.
            /// </summary>
            internal string Name { get; }

            /// <summary>
            ///     Gets the enum member numeric value.
            /// </summary>
            internal int Value { get; }
        }
    }
}
