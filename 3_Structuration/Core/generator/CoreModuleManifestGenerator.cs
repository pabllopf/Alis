// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:CoreModuleManifestGenerator.cs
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
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Alis.Core.Generator
{
    /// <summary>
    ///     Generates a compile-time manifest of the Alis assemblies referenced by the current assembly.
    ///     The manifest avoids runtime reflection so module inventories remain AOT-safe.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class CoreModuleManifestGenerator : IIncrementalGenerator
    {
        /// <summary>
        ///     The name of the generated source file.
        /// </summary>
        private const string GeneratedFileName = "CoreModuleManifest.g.cs";

        /// <summary>
        ///     The diagnostic identifier reported when no referenced Alis assemblies are available.
        /// </summary>
        private const string MissingReferencesId = "ALIS0014";

        /// <summary>
        ///     The source generation diagnostic category.
        /// </summary>
        private const string Category = "Source Generation";

        /// <summary>
        ///     The diagnostic descriptor reported when the compilation has no Alis references.
        /// </summary>
        private static readonly DiagnosticDescriptor MissingReferencesDescriptor = new DiagnosticDescriptor(
            MissingReferencesId,
            "No Alis references found",
            "No referenced Alis assemblies were found for '{0}'; the generated module manifest is empty.",
            Category,
            DiagnosticSeverity.Info,
            true);

        /// <summary>
        ///     Initializes the incremental source generator.
        /// </summary>
        /// <param name="context">The generator initialization context.</param>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValueProvider<ManifestResult> provider = context.CompilationProvider.Select(
                static (compilation, _) => BuildManifest(compilation));

            context.RegisterSourceOutput(provider, static (context, result) =>
            {
                if (!result.HasReferences)
                {
                    context.ReportDiagnostic(Diagnostic.Create(MissingReferencesDescriptor, Location.None, result.AssemblyName));
                }

                context.AddSource(GeneratedFileName, SourceText.From(result.Source, Encoding.UTF8));
            });
        }

        /// <summary>
        ///     Builds the manifest result for the specified compilation.
        /// </summary>
        /// <param name="compilation">The compilation to inspect.</param>
        /// <returns>The manifest source and metadata.</returns>
        private static ManifestResult BuildManifest(Compilation compilation)
        {
            string assemblyName = compilation.AssemblyName ?? "UnknownAssembly";
            string assemblyVersion = FormatVersion(compilation.Assembly?.Identity.Version);
            List<ModuleEntry> modules = new List<ModuleEntry>();

            foreach (AssemblyIdentity identity in compilation.ReferencedAssemblyNames)
            {
                if (IsAlisAssembly(identity.Name))
                {
                    modules.Add(new ModuleEntry(identity.Name, FormatVersion(identity.Version)));
                }
            }

            modules.Sort(static (left, right) => string.CompareOrdinal(left.Name, right.Name));
            string source = GenerateSource(assemblyName, assemblyVersion, modules);
            return new ManifestResult(source, modules.Count > 0, assemblyName);
        }

        /// <summary>
        ///     Determines whether the specified assembly name belongs to the Alis ecosystem.
        /// </summary>
        /// <param name="assemblyName">The assembly name to inspect.</param>
        /// <returns>True when the name belongs to an Alis assembly.</returns>
        private static bool IsAlisAssembly(string assemblyName)
        {
            if (string.IsNullOrEmpty(assemblyName))
            {
                return false;
            }

            return string.Equals(assemblyName, "Alis", StringComparison.Ordinal) ||
                   assemblyName.StartsWith("Alis.", StringComparison.Ordinal);
        }

        /// <summary>
        ///     Formats an assembly version for the generated manifest.
        /// </summary>
        /// <param name="version">The version to format.</param>
        /// <returns>The formatted version string.</returns>
        private static string FormatVersion(Version version) => version != null ? version.ToString() : "0.0.0.0";

        /// <summary>
        ///     Generates the manifest source code.
        /// </summary>
        /// <param name="assemblyName">The current assembly name.</param>
        /// <param name="assemblyVersion">The current assembly version.</param>
        /// <param name="modules">The referenced Alis modules.</param>
        /// <returns>The generated source code.</returns>
        private static string GenerateSource(string assemblyName, string assemblyVersion, List<ModuleEntry> modules)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("namespace Alis.Core.Generator");
            builder.AppendLine("{");
            builder.AppendLine("    /// <summary>");
            builder.AppendLine("    ///     Provides compile-time information about the Alis assemblies referenced by the current assembly.");
            builder.AppendLine("    /// </summary>");
            builder.AppendLine("    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"Alis.Core.Generator\", \"1.0.0.0\")]");
            builder.AppendLine("    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]");
            builder.AppendLine("    internal static class CoreModuleManifest");
            builder.AppendLine("    {");
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     The name of the assembly that owns this manifest.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal const string AssemblyName = \"" + Escape(assemblyName) + "\";");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     The version of the assembly that owns this manifest.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal const string AssemblyVersion = \"" + Escape(assemblyVersion) + "\";");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     The referenced Alis assemblies sorted by name.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal static readonly CoreModuleInfo[] Modules = new CoreModuleInfo[]");
            builder.AppendLine("        {");

            for (int i = 0; i < modules.Count; i++)
            {
                ModuleEntry module = modules[i];
                builder.Append("            new CoreModuleInfo(\"");
                builder.Append(Escape(module.Name));
                builder.Append("\", \"");
                builder.Append(Escape(module.Version));
                builder.AppendLine("\"),");
            }

            builder.AppendLine("        };");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Returns true when an Alis module with the specified name is referenced.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        /// <param name=\"moduleName\">The module assembly name to search for.</param>");
            builder.AppendLine("        /// <returns>True when the module is referenced; otherwise false.</returns>");
            builder.AppendLine("        internal static bool Contains(string moduleName)");
            builder.AppendLine("        {");
            builder.AppendLine("            if (moduleName == null)");
            builder.AppendLine("            {");
            builder.AppendLine("                return false;");
            builder.AppendLine("            }");
            builder.AppendLine();
            builder.AppendLine("            for (int i = 0; i < Modules.Length; i++)");
            builder.AppendLine("            {");
            builder.AppendLine("                if (string.Equals(Modules[i].Name, moduleName, global::System.StringComparison.Ordinal))");
            builder.AppendLine("                {");
            builder.AppendLine("                    return true;");
            builder.AppendLine("                }");
            builder.AppendLine("            }");
            builder.AppendLine();
            builder.AppendLine("            return false;");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Finds the version of a referenced Alis module, or null when the module is missing.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        /// <param name=\"moduleName\">The module assembly name to search for.</param>");
            builder.AppendLine("        /// <returns>The module version, or null when missing.</returns>");
            builder.AppendLine("        internal static string FindVersion(string moduleName)");
            builder.AppendLine("        {");
            builder.AppendLine("            if (moduleName == null)");
            builder.AppendLine("            {");
            builder.AppendLine("                return null;");
            builder.AppendLine("            }");
            builder.AppendLine();
            builder.AppendLine("            for (int i = 0; i < Modules.Length; i++)");
            builder.AppendLine("            {");
            builder.AppendLine("                if (string.Equals(Modules[i].Name, moduleName, global::System.StringComparison.Ordinal))");
            builder.AppendLine("                {");
            builder.AppendLine("                    return Modules[i].Version;");
            builder.AppendLine("                }");
            builder.AppendLine("            }");
            builder.AppendLine();
            builder.AppendLine("            return null;");
            builder.AppendLine("        }");
            builder.AppendLine("    }");
            builder.AppendLine();
            builder.AppendLine("    /// <summary>");
            builder.AppendLine("    ///     Describes one referenced Alis assembly.");
            builder.AppendLine("    /// </summary>");
            builder.AppendLine("    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"Alis.Core.Generator\", \"1.0.0.0\")]");
            builder.AppendLine("    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]");
            builder.AppendLine("    internal readonly struct CoreModuleInfo");
            builder.AppendLine("    {");
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Initializes a new instance of the <see cref=\"CoreModuleInfo\" /> struct.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        /// <param name=\"name\">The module assembly name.</param>");
            builder.AppendLine("        /// <param name=\"version\">The module assembly version.</param>");
            builder.AppendLine("        internal CoreModuleInfo(string name, string version)");
            builder.AppendLine("        {");
            builder.AppendLine("            Name = name;");
            builder.AppendLine("            Version = version;");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Gets the module assembly name.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal string Name { get; }");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Gets the module assembly version.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal string Version { get; }");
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

        /// <summary>
        ///     Describes one referenced Alis assembly during generation.
        /// </summary>
        private readonly struct ModuleEntry
        {
            /// <summary>
            ///     Initializes a new instance of the <see cref="ModuleEntry" /> struct.
            /// </summary>
            /// <param name="name">The module assembly name.</param>
            /// <param name="version">The module assembly version.</param>
            internal ModuleEntry(string name, string version)
            {
                Name = name;
                Version = version;
            }

            /// <summary>
            ///     Gets the module assembly name.
            /// </summary>
            internal string Name { get; }

            /// <summary>
            ///     Gets the module assembly version.
            /// </summary>
            internal string Version { get; }
        }

        /// <summary>
        ///     Holds the generated manifest source and metadata.
        /// </summary>
        private readonly struct ManifestResult
        {
            /// <summary>
            ///     Initializes a new instance of the <see cref="ManifestResult" /> struct.
            /// </summary>
            /// <param name="source">The generated source code.</param>
            /// <param name="hasReferences">Whether Alis references were found.</param>
            /// <param name="assemblyName">The current assembly name.</param>
            internal ManifestResult(string source, bool hasReferences, string assemblyName)
            {
                Source = source;
                HasReferences = hasReferences;
                AssemblyName = assemblyName;
            }

            /// <summary>
            ///     Gets the generated source code.
            /// </summary>
            internal string Source { get; }

            /// <summary>
            ///     Gets a value indicating whether Alis references were found.
            /// </summary>
            internal bool HasReferences { get; }

            /// <summary>
            ///     Gets the current assembly name.
            /// </summary>
            internal string AssemblyName { get; }
        }
    }
}
