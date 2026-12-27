// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:PhysicTypeCatalogGenerator.cs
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

namespace Alis.Core.Physic.Generator
{
    /// <summary>
    ///     Generates a compile-time catalog of physics shapes, joints, controllers and core enum metadata.
    ///     The catalog supports reflection-free serialization and editor discovery in AOT scenarios.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class PhysicTypeCatalogGenerator : IIncrementalGenerator
    {
        /// <summary>
        ///     The name of the generated source file.
        /// </summary>
        private const string GeneratedFileName = "PhysicTypeCatalog.g.cs";

        /// <summary>
        ///     The metadata name of the shape base class.
        /// </summary>
        private const string ShapeBaseName = "Alis.Core.Physic.Collisions.Shapes.Shape";

        /// <summary>
        ///     The metadata name of the joint base class.
        /// </summary>
        private const string JointBaseName = "Alis.Core.Physic.Dynamics.Joints.Joint";

        /// <summary>
        ///     The metadata name of the controller base class.
        /// </summary>
        private const string ControllerBaseName = "Alis.Core.Physic.Controllers.Controller";

        /// <summary>
        ///     The metadata name of the shape kind enum.
        /// </summary>
        private const string ShapeTypeMetadataName = "Alis.Core.Physic.Collisions.Shapes.ShapeType";

        /// <summary>
        ///     The metadata name of the joint kind enum.
        /// </summary>
        private const string JointTypeMetadataName = "Alis.Core.Physic.Dynamics.Joints.JointType";

        /// <summary>
        ///     The metadata name of the body kind enum.
        /// </summary>
        private const string BodyTypeMetadataName = "Alis.Core.Physic.Dynamics.BodyType";

        /// <summary>
        ///     The diagnostic identifier reported when module metadata is missing.
        /// </summary>
        private const string MissingMetadataId = "ALIS0017";

        /// <summary>
        ///     The source generation diagnostic category.
        /// </summary>
        private const string Category = "Source Generation";

        /// <summary>
        ///     The diagnostic descriptor reported when a required physics enum is not present.
        /// </summary>
        private static readonly DiagnosticDescriptor MissingMetadataDescriptor = new DiagnosticDescriptor(
            MissingMetadataId,
            "Physics module metadata not found",
            "The expected module type '{0}' was not found in this compilation; the generated physics catalog contains no metadata for it.",
            Category,
            DiagnosticSeverity.Info,
            true);

        /// <summary>
        ///     Initializes the incremental source generator.
        /// </summary>
        /// <param name="context">The generator initialization context.</param>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValuesProvider<PhysicTypeEntry> entryProvider = context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, _) => node is TypeDeclarationSyntax typeDeclaration && typeDeclaration.BaseList != null,
                    static (syntaxContext, cancellationToken) => FindPhysicType(syntaxContext, cancellationToken))
                .Where(static entry => entry.Name != null);

            IncrementalValueProvider<(Compilation Compilation, ImmutableArray<PhysicTypeEntry> Entries)> combined = context.CompilationProvider.Combine(entryProvider.Collect());
            context.RegisterSourceOutput(combined, static (productionContext, item) => Execute(productionContext, item.Compilation, item.Entries));
        }

        /// <summary>
        ///     Executes the generation for the supplied compilation and discovered type entries.
        /// </summary>
        /// <param name="context">The source production context.</param>
        /// <param name="compilation">The compilation being analyzed.</param>
        /// <param name="entries">The discovered physics type entries.</param>
        private static void Execute(SourceProductionContext context, Compilation compilation, ImmutableArray<PhysicTypeEntry> entries)
        {
            List<string> shapeNames = new List<string>();
            List<string> jointNames = new List<string>();
            List<string> controllerNames = new List<string>();

            for (int i = 0; i < entries.Length; i++)
            {
                PhysicTypeEntry entry = entries[i];
                if ((entry.Kind & 1) != 0)
                {
                    shapeNames.Add(entry.Name);
                }

                if ((entry.Kind & 2) != 0)
                {
                    jointNames.Add(entry.Name);
                }

                if ((entry.Kind & 4) != 0)
                {
                    controllerNames.Add(entry.Name);
                }
            }

            shapeNames.Sort(StringComparer.Ordinal);
            jointNames.Sort(StringComparer.Ordinal);
            controllerNames.Sort(StringComparer.Ordinal);

            EnumMetadata shapeTypes = ReadEnumMetadata(context, compilation, ShapeTypeMetadataName);
            EnumMetadata jointTypes = ReadEnumMetadata(context, compilation, JointTypeMetadataName);
            EnumMetadata bodyTypes = ReadEnumMetadata(context, compilation, BodyTypeMetadataName);

            string source = GenerateSource(shapeNames, jointNames, controllerNames, shapeTypes, jointTypes, bodyTypes);
            context.AddSource(GeneratedFileName, SourceText.From(source, Encoding.UTF8));
        }

        /// <summary>
        ///     Finds a concrete physics type and classifies it by base type.
        /// </summary>
        /// <param name="context">The syntax generator context.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The catalog entry, or the default value when the type does not match.</returns>
        private static PhysicTypeEntry FindPhysicType(GeneratorSyntaxContext context, CancellationToken cancellationToken)
        {
            if (context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken) is not INamedTypeSymbol symbol)
            {
                return default;
            }

            if (symbol.IsAbstract || symbol.TypeKind != TypeKind.Class)
            {
                return default;
            }

            int kind = 0;
            if (InheritsFrom(symbol, ShapeBaseName))
            {
                kind |= 1;
            }

            if (InheritsFrom(symbol, JointBaseName))
            {
                kind |= 2;
            }

            if (InheritsFrom(symbol, ControllerBaseName))
            {
                kind |= 4;
            }

            if (kind == 0)
            {
                return default;
            }

            return new PhysicTypeEntry(symbol.ToDisplayString(), kind);
        }

        /// <summary>
        ///     Determines whether the symbol derives from the specified base type.
        /// </summary>
        /// <param name="symbol">The symbol to inspect.</param>
        /// <param name="baseTypeName">The full base type name.</param>
        /// <returns>True when the type derives from the base type.</returns>
        private static bool InheritsFrom(INamedTypeSymbol symbol, string baseTypeName)
        {
            INamedTypeSymbol current = symbol.BaseType;
            while (current != null)
            {
                if (string.Equals(current.ToDisplayString(), baseTypeName, StringComparison.Ordinal))
                {
                    return true;
                }

                current = current.BaseType;
            }

            return false;
        }

        /// <summary>
        ///     Reads enum metadata and reports a deterministic diagnostic when the enum is missing.
        /// </summary>
        /// <param name="context">The source production context.</param>
        /// <param name="compilation">The compilation to inspect.</param>
        /// <param name="metadataName">The enum metadata name.</param>
        /// <returns>The enum metadata.</returns>
        private static EnumMetadata ReadEnumMetadata(SourceProductionContext context, Compilation compilation, string metadataName)
        {
            INamedTypeSymbol enumSymbol = compilation.GetTypeByMetadataName(metadataName);
            if (enumSymbol == null || enumSymbol.TypeKind != TypeKind.Enum)
            {
                context.ReportDiagnostic(Diagnostic.Create(MissingMetadataDescriptor, Location.None, metadataName));
                return EnumMetadata.Missing;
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

            string[] names = new string[members.Count];
            int[] values = new int[members.Count];
            for (int i = 0; i < members.Count; i++)
            {
                names[i] = members[i].Name;
                values[i] = members[i].Value;
            }

            return new EnumMetadata(names, values);
        }

        /// <summary>
        ///     Generates the physics catalog source code.
        /// </summary>
        /// <param name="shapeNames">The discovered shape type names.</param>
        /// <param name="jointNames">The discovered joint type names.</param>
        /// <param name="controllerNames">The discovered controller type names.</param>
        /// <param name="shapeTypes">The shape kind enum metadata.</param>
        /// <param name="jointTypes">The joint kind enum metadata.</param>
        /// <param name="bodyTypes">The body kind enum metadata.</param>
        /// <returns>The generated source code.</returns>
        private static string GenerateSource(List<string> shapeNames, List<string> jointNames, List<string> controllerNames, EnumMetadata shapeTypes, EnumMetadata jointTypes, EnumMetadata bodyTypes)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("namespace Alis.Core.Physic.Generator");
            builder.AppendLine("{");
            builder.AppendLine("    /// <summary>");
            builder.AppendLine("    ///     Provides compile-time physics module metadata without runtime reflection.");
            builder.AppendLine("    /// </summary>");
            builder.AppendLine("    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"Alis.Core.Physic.Generator\", \"1.0.0.0\")]");
            builder.AppendLine("    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]");
            builder.AppendLine("    internal static class PhysicTypeCatalog");
            builder.AppendLine("    {");
            AppendStringArray(builder, "        ", "ShapeTypeNames", "The concrete shape type names discovered in this compilation.", shapeNames);
            builder.AppendLine();
            AppendStringArray(builder, "        ", "JointTypeNames", "The concrete joint type names discovered in this compilation.", jointNames);
            builder.AppendLine();
            AppendStringArray(builder, "        ", "ControllerTypeNames", "The concrete controller type names discovered in this compilation.", controllerNames);
            builder.AppendLine();
            AppendStringArray(builder, "        ", "ShapeKindNames", "The names of the shape kinds ordered by numeric value.", shapeTypes.Names);
            builder.AppendLine();
            AppendIntArray(builder, "        ", "ShapeKindValues", "The numeric values of the shape kinds ordered by numeric value.", shapeTypes.Values);
            builder.AppendLine();
            AppendStringArray(builder, "        ", "JointKindNames", "The names of the joint kinds ordered by numeric value.", jointTypes.Names);
            builder.AppendLine();
            AppendIntArray(builder, "        ", "JointKindValues", "The numeric values of the joint kinds ordered by numeric value.", jointTypes.Values);
            builder.AppendLine();
            AppendStringArray(builder, "        ", "BodyKindNames", "The names of the body kinds ordered by numeric value.", bodyTypes.Names);
            builder.AppendLine();
            AppendIntArray(builder, "        ", "BodyKindValues", "The numeric values of the body kinds ordered by numeric value.", bodyTypes.Values);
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
        ///     Holds the names and values of an enum discovered at compile time.
        /// </summary>
        private readonly struct EnumMetadata
        {
            /// <summary>
            ///     An empty enum metadata instance.
            /// </summary>
            internal static readonly EnumMetadata Missing = new EnumMetadata(Array.Empty<string>(), Array.Empty<int>());

            /// <summary>
            ///     Initializes a new instance of the <see cref="EnumMetadata" /> struct.
            /// </summary>
            /// <param name="names">The enum member names.</param>
            /// <param name="values">The enum member values.</param>
            internal EnumMetadata(string[] names, int[] values)
            {
                Names = names;
                Values = values;
            }

            /// <summary>
            ///     Gets the enum member names.
            /// </summary>
            internal string[] Names { get; }

            /// <summary>
            ///     Gets the enum member values.
            /// </summary>
            internal int[] Values { get; }
        }

        /// <summary>
        ///     Describes one discovered physics type and its base type category flags.
        /// </summary>
        private readonly struct PhysicTypeEntry : IEquatable<PhysicTypeEntry>
        {
            /// <summary>
            ///     Initializes a new instance of the <see cref="PhysicTypeEntry" /> struct.
            /// </summary>
            /// <param name="name">The full type name.</param>
            /// <param name="kind">The category flags bitmask.</param>
            internal PhysicTypeEntry(string name, int kind)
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
            public bool Equals(PhysicTypeEntry other)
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
                return obj is PhysicTypeEntry other && Equals(other);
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
