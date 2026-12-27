// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:LoggingComponentCatalogGenerator.cs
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
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Alis.Core.Aspect.Logging.Generator
{
    /// <summary>
    ///     Generates a compile-time catalog of logging implementations and log level metadata.
    ///     The catalog allows log configuration and tooling to discover components without runtime reflection.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class LoggingComponentCatalogGenerator : IIncrementalGenerator
    {
        /// <summary>
        ///     The name of the generated source file.
        /// </summary>
        private const string GeneratedFileName = "LoggingComponentCatalog.g.cs";

        /// <summary>
        ///     The namespace that contains the logging abstractions.
        /// </summary>
        private const string AbstractionsNamespace = "Alis.Core.Aspect.Logging.Abstractions";

        /// <summary>
        ///     The metadata name of the log level enum.
        /// </summary>
        private const string LogLevelMetadataName = "Alis.Core.Aspect.Logging.Abstractions.LogLevel";

        /// <summary>
        ///     The diagnostic identifier reported when log level metadata is missing.
        /// </summary>
        private const string MissingMetadataId = "ALIS0018";

        /// <summary>
        ///     The source generation diagnostic category.
        /// </summary>
        private const string Category = "Source Generation";

        /// <summary>
        ///     The diagnostic descriptor reported when the log level enum is not present.
        /// </summary>
        private static readonly DiagnosticDescriptor MissingMetadataDescriptor = new DiagnosticDescriptor(
            MissingMetadataId,
            "Logging module metadata not found",
            "The expected module type '{0}' was not found in this compilation; the generated logging catalog contains no metadata for it.",
            Category,
            DiagnosticSeverity.Info,
            true);

        /// <summary>
        ///     Initializes the incremental source generator.
        /// </summary>
        /// <param name="context">The generator initialization context.</param>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValuesProvider<LoggingTypeEntry> entryProvider = context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, _) => node is TypeDeclarationSyntax typeDeclaration && typeDeclaration.BaseList != null,
                    static (syntaxContext, cancellationToken) => FindLoggingType(syntaxContext, cancellationToken))
                .Where(static entry => entry.Name != null);

            IncrementalValueProvider<(Compilation Compilation, ImmutableArray<LoggingTypeEntry> Entries)> combined = context.CompilationProvider.Combine(entryProvider.Collect());
            context.RegisterSourceOutput(combined, static (productionContext, item) => Execute(productionContext, item.Compilation, item.Entries));
        }

        /// <summary>
        ///     Executes the generation for the supplied compilation and discovered entries.
        /// </summary>
        /// <param name="context">The source production context.</param>
        /// <param name="compilation">The compilation being analyzed.</param>
        /// <param name="entries">The discovered logging component entries.</param>
        private static void Execute(SourceProductionContext context, Compilation compilation, ImmutableArray<LoggingTypeEntry> entries)
        {
            List<string> loggerNames = new List<string>();
            List<string> formatterNames = new List<string>();
            List<string> filterNames = new List<string>();
            List<string> outputNames = new List<string>();

            for (int i = 0; i < entries.Length; i++)
            {
                LoggingTypeEntry entry = entries[i];
                if ((entry.Kind & 1) != 0)
                {
                    loggerNames.Add(entry.Name);
                }

                if ((entry.Kind & 2) != 0)
                {
                    formatterNames.Add(entry.Name);
                }

                if ((entry.Kind & 4) != 0)
                {
                    filterNames.Add(entry.Name);
                }

                if ((entry.Kind & 8) != 0)
                {
                    outputNames.Add(entry.Name);
                }
            }

            loggerNames.Sort(StringComparer.Ordinal);
            formatterNames.Sort(StringComparer.Ordinal);
            filterNames.Sort(StringComparer.Ordinal);
            outputNames.Sort(StringComparer.Ordinal);

            string[] levelNames;
            int[] levelValues;
            if (!TryReadEnum(compilation, LogLevelMetadataName, out levelNames, out levelValues))
            {
                levelNames = Array.Empty<string>();
                levelValues = Array.Empty<int>();
                context.ReportDiagnostic(Diagnostic.Create(MissingMetadataDescriptor, Location.None, LogLevelMetadataName));
            }

            string source = GenerateSource(loggerNames, formatterNames, filterNames, outputNames, levelNames, levelValues);
            context.AddSource(GeneratedFileName, SourceText.From(source, Encoding.UTF8));
        }

        /// <summary>
        ///     Finds a concrete logging component type and classifies it by implemented abstraction.
        /// </summary>
        /// <param name="context">The syntax generator context.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The catalog entry, or the default value when the type does not match.</returns>
        private static LoggingTypeEntry FindLoggingType(GeneratorSyntaxContext context, CancellationToken cancellationToken)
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
                if (definition.ContainingNamespace == null ||
                    !string.Equals(definition.ContainingNamespace.ToDisplayString(), AbstractionsNamespace, StringComparison.Ordinal))
                {
                    continue;
                }

                if (string.Equals(definition.Name, "ILogger", StringComparison.Ordinal))
                {
                    kind |= 1;
                }
                else if (string.Equals(definition.Name, "ILogFormatter", StringComparison.Ordinal))
                {
                    kind |= 2;
                }
                else if (string.Equals(definition.Name, "ILogFilter", StringComparison.Ordinal))
                {
                    kind |= 4;
                }
                else if (string.Equals(definition.Name, "ILogOutput", StringComparison.Ordinal))
                {
                    kind |= 8;
                }
            }

            if (kind == 0)
            {
                return default;
            }

            return new LoggingTypeEntry(symbol.ToDisplayString(), kind);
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
        ///     Generates the logging catalog source code.
        /// </summary>
        /// <param name="loggerNames">The discovered logger type names.</param>
        /// <param name="formatterNames">The discovered formatter type names.</param>
        /// <param name="filterNames">The discovered filter type names.</param>
        /// <param name="outputNames">The discovered output type names.</param>
        /// <param name="levelNames">The log level names.</param>
        /// <param name="levelValues">The log level values.</param>
        /// <returns>The generated source code.</returns>
        private static string GenerateSource(List<string> loggerNames, List<string> formatterNames, List<string> filterNames, List<string> outputNames, string[] levelNames, int[] levelValues)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("namespace Alis.Core.Aspect.Logging.Generator");
            builder.AppendLine("{");
            builder.AppendLine("    /// <summary>");
            builder.AppendLine("    ///     Provides compile-time logging module metadata without runtime reflection.");
            builder.AppendLine("    /// </summary>");
            builder.AppendLine("    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"Alis.Core.Aspect.Logging.Generator\", \"1.0.0.0\")]");
            builder.AppendLine("    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]");
            builder.AppendLine("    internal static class LoggingComponentCatalog");
            builder.AppendLine("    {");
            AppendStringArray(builder, "        ", "LoggerTypeNames", "The concrete logger implementation type names discovered in this compilation.", loggerNames);
            builder.AppendLine();
            AppendStringArray(builder, "        ", "FormatterTypeNames", "The concrete formatter implementation type names discovered in this compilation.", formatterNames);
            builder.AppendLine();
            AppendStringArray(builder, "        ", "FilterTypeNames", "The concrete filter implementation type names discovered in this compilation.", filterNames);
            builder.AppendLine();
            AppendStringArray(builder, "        ", "OutputTypeNames", "The concrete output implementation type names discovered in this compilation.", outputNames);
            builder.AppendLine();
            AppendStringArray(builder, "        ", "LogLevelNames", "The names of the log levels ordered by numeric value.", levelNames);
            builder.AppendLine();
            AppendIntArray(builder, "        ", "LogLevelValues", "The numeric values of the log levels ordered by numeric value.", levelValues);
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

        /// <summary>
        ///     Describes one discovered logging component and its interface category flags.
        /// </summary>
        private readonly struct LoggingTypeEntry : IEquatable<LoggingTypeEntry>
        {
            /// <summary>
            ///     Initializes a new instance of the <see cref="LoggingTypeEntry" /> struct.
            /// </summary>
            /// <param name="name">The full type name.</param>
            /// <param name="kind">The category flags bitmask.</param>
            internal LoggingTypeEntry(string name, int kind)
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
            public bool Equals(LoggingTypeEntry other)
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
                return obj is LoggingTypeEntry other && Equals(other);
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
