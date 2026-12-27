// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MathShapeCatalogGenerator.cs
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

namespace Alis.Core.Aspect.Math.Generator
{
    /// <summary>
    ///     Generates a compile-time catalog of types that implement the math shape marker interface.
    ///     The catalog supports reflection-free shape discovery in editors, serializers and AOT builds.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class MathShapeCatalogGenerator : IIncrementalGenerator
    {
        /// <summary>
        ///     The name of the generated source file.
        /// </summary>
        private const string GeneratedFileName = "MathShapeCatalog.g.cs";

        /// <summary>
        ///     The namespace that contains the shape marker interface.
        /// </summary>
        private const string ShapeInterfaceNamespace = "Alis.Core.Aspect.Math.Shapes";

        /// <summary>
        ///     The name of the shape marker interface.
        /// </summary>
        private const string ShapeInterfaceName = "IShape";

        /// <summary>
        ///     The metadata name of the shape marker interface.
        /// </summary>
        private const string ShapeInterfaceMetadataName = "Alis.Core.Aspect.Math.Shapes.IShape";

        /// <summary>
        ///     The diagnostic identifier reported when the shape interface metadata is missing.
        /// </summary>
        private const string MissingMetadataId = "ALIS0019";

        /// <summary>
        ///     The source generation diagnostic category.
        /// </summary>
        private const string Category = "Source Generation";

        /// <summary>
        ///     The diagnostic descriptor reported when the shape interface is not present.
        /// </summary>
        private static readonly DiagnosticDescriptor MissingMetadataDescriptor = new DiagnosticDescriptor(
            MissingMetadataId,
            "Math module metadata not found",
            "The expected module type '{0}' was not found in this compilation; the generated math catalog contains no shape metadata.",
            Category,
            DiagnosticSeverity.Info,
            true);

        /// <summary>
        ///     Initializes the incremental source generator.
        /// </summary>
        /// <param name="context">The generator initialization context.</param>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValuesProvider<string> shapeProvider = context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, _) => node is TypeDeclarationSyntax typeDeclaration && typeDeclaration.BaseList != null,
                    static (syntaxContext, cancellationToken) => FindShapeImplementation(syntaxContext, cancellationToken))
                .Where(static name => name != null);

            IncrementalValueProvider<(Compilation Compilation, ImmutableArray<string> ShapeNames)> combined = context.CompilationProvider.Combine(shapeProvider.Collect());
            context.RegisterSourceOutput(combined, static (productionContext, item) => Execute(productionContext, item.Compilation, item.ShapeNames));
        }

        /// <summary>
        ///     Executes the generation for the supplied compilation and discovered shape names.
        /// </summary>
        /// <param name="context">The source production context.</param>
        /// <param name="compilation">The compilation being analyzed.</param>
        /// <param name="shapeNames">The shape implementation names found in source.</param>
        private static void Execute(SourceProductionContext context, Compilation compilation, ImmutableArray<string> shapeNames)
        {
            if (compilation.GetTypeByMetadataName(ShapeInterfaceMetadataName) == null)
            {
                context.ReportDiagnostic(Diagnostic.Create(MissingMetadataDescriptor, Location.None, ShapeInterfaceMetadataName));
            }

            List<string> sortedShapes = new List<string>(shapeNames.Length);
            for (int i = 0; i < shapeNames.Length; i++)
            {
                if (shapeNames[i] != null)
                {
                    sortedShapes.Add(shapeNames[i]);
                }
            }

            sortedShapes.Sort(StringComparer.Ordinal);
            context.AddSource(GeneratedFileName, SourceText.From(GenerateSource(sortedShapes), Encoding.UTF8));
        }

        /// <summary>
        ///     Finds a concrete type that implements the shape marker interface.
        /// </summary>
        /// <param name="context">The syntax generator context.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The full type name, or null when the type is not a matching implementation.</returns>
        private static string FindShapeImplementation(GeneratorSyntaxContext context, CancellationToken cancellationToken)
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
                if (string.Equals(definition.Name, ShapeInterfaceName, StringComparison.Ordinal) &&
                    definition.ContainingNamespace != null &&
                    string.Equals(definition.ContainingNamespace.ToDisplayString(), ShapeInterfaceNamespace, StringComparison.Ordinal))
                {
                    return symbol.ToDisplayString();
                }
            }

            return null;
        }

        /// <summary>
        ///     Generates the shape catalog source code.
        /// </summary>
        /// <param name="shapeNames">The discovered shape implementation names.</param>
        /// <returns>The generated source code.</returns>
        private static string GenerateSource(List<string> shapeNames)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("namespace Alis.Core.Aspect.Math.Generator");
            builder.AppendLine("{");
            builder.AppendLine("    /// <summary>");
            builder.AppendLine("    ///     Provides compile-time math module metadata without runtime reflection.");
            builder.AppendLine("    /// </summary>");
            builder.AppendLine("    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"Alis.Core.Aspect.Math.Generator\", \"1.0.0.0\")]");
            builder.AppendLine("    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]");
            builder.AppendLine("    internal static class MathShapeCatalog");
            builder.AppendLine("    {");
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     The concrete shape implementation type names discovered in this compilation.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal static readonly string[] ShapeTypeNames = new string[]");
            builder.AppendLine("        {");

            for (int i = 0; i < shapeNames.Count; i++)
            {
                builder.Append("            \"").Append(Escape(shapeNames[i])).AppendLine("\",");
            }

            builder.AppendLine("        };");
            builder.AppendLine("    }");
            builder.AppendLine("}");
            return builder.ToString();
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
    }
}
