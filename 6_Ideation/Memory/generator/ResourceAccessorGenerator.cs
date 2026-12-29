// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ResourceAccessorGenerator.cs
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
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Alis.Core.Aspect.Memory.Generator
{
    /// <summary>
    ///     The resource accessor generator class
    /// </summary>
    /// <seealso cref="IIncrementalGenerator" />
    [Generator]
    public class ResourceAccessorGenerator : IIncrementalGenerator
    {
        /// <summary>
        ///     The logical name used for the embedded assets zip resource.
        /// </summary>
        internal const string EmbeddedAssetsResourceName = "Alis.Assets.assets.zip";

        /// <summary>
        ///     The registry namespace
        /// </summary>
        private const string RegistryNamespace = "Alis.Core.Aspect.Memory.AssetRegistry";

        /// <summary>
        ///     The AOT resources category
        /// </summary>
        private const string CategoryAotResources = "AOT Resources";

        /// <summary>
        ///     Initializes the context
        /// </summary>
        /// <param name="context">The context</param>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValueProvider<(string AssemblyName, OutputKind OutputKind, string TargetFramework, string OutputType, string AndroidApplication)> provider =
                context.CompilationProvider.Combine(context.AnalyzerConfigOptionsProvider).Select(
                    static (pair, _) =>
                    {
                        string targetFramework = null;
                        string outputType = null;
                        string androidApplication = null;
                        pair.Right.GlobalOptions.TryGetValue("build_property.TargetFramework", out targetFramework);
                        pair.Right.GlobalOptions.TryGetValue("build_property.OutputType", out outputType);
                        pair.Right.GlobalOptions.TryGetValue("build_property.AndroidApplication", out androidApplication);
                        return (
                            pair.Left.AssemblyName ?? "DefaultAssembly",
                            pair.Left.Options.OutputKind,
                            targetFramework,
                            outputType,
                            androidApplication);
                    });

            context.RegisterSourceOutput(provider, static (spc, data) =>
            {
                if (!IsExecutableProject(data.OutputKind, data.TargetFramework, data.OutputType, data.AndroidApplication))
                {
                    DiagnosticDescriptor descInfo = new DiagnosticDescriptor(
                        "ALIS0013",
                        "Non-executable project",
                        "The generator does not run for projects of kind {0}",
                        CategoryAotResources,
                        DiagnosticSeverity.Info,
                        true);
                    spc.ReportDiagnostic(Diagnostic.Create(descInfo, Location.None, data.OutputKind.ToString()));
                    return;
                }

                string generated = GenerateRegistrationLoader(data.AssemblyName);
                spc.AddSource("AssemblyLoader.g.cs", SourceText.From(generated, Encoding.UTF8));
            });
        }

        /// <summary>
        ///     Determines whether the compilation belongs to an executable project.
        ///     Desktop executables use ConsoleApplication/WindowsApplication output kinds.
        ///     Mobile SDKs compile executable app assemblies as DynamicallyLinkedLibrary, so
        ///     mobile targets also accept a Roslyn library output when MSBuild OutputType is Exe.
        /// </summary>
        private static bool IsExecutableProject(OutputKind outputKind, string targetFramework, string outputType, string androidApplication)
        {
            if ((outputKind == OutputKind.ConsoleApplication) || (outputKind == OutputKind.WindowsApplication))
            {
                return true;
            }

            if (outputKind != OutputKind.DynamicallyLinkedLibrary)
            {
                return false;
            }

            bool isMobileTarget = (targetFramework != null) &&
                (targetFramework.IndexOf("-android", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 targetFramework.IndexOf("-ios", StringComparison.OrdinalIgnoreCase) >= 0);
            bool isExecutableOutputType = string.Equals(outputType, "Exe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(outputType, "WinExe", StringComparison.OrdinalIgnoreCase);
            bool isAndroidApplication = string.Equals(androidApplication, "true", StringComparison.OrdinalIgnoreCase);

            return isMobileTarget && (isExecutableOutputType || isAndroidApplication);
        }

        /// <summary>
        ///     Generates the registration loader using the specified assembly name.
        ///     The actual assets archive is embedded as a manifest resource, so this
        ///     generated source only contains a small accessor and does not inline
        ///     the asset bytes into C#.
        /// </summary>
        /// <param name="assemblyName">The assembly name</param>
        /// <returns>The string</returns>
        private static string GenerateRegistrationLoader(string assemblyName)
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("// <auto-generated/>");
            sb.AppendLine("#pragma warning disable ALIS001");
            sb.AppendLine("using System;");
            sb.AppendLine("using System.IO;");
            sb.AppendLine("using System.Runtime.CompilerServices;");
            sb.AppendLine();
            sb.AppendLine("namespace Alis.Core.Aspect.Memory.Generator");
            sb.AppendLine("{");
            sb.AppendLine("    internal static class ResourceAnchor");
            sb.AppendLine("    {");
            sb.Append("        private const string ResourceName = \"");
            sb.Append(EmbeddedAssetsResourceName);
            sb.AppendLine("\";");
            sb.AppendLine();
            sb.AppendLine("        public static Stream LoadAsset()");
            sb.AppendLine("        {");
            sb.AppendLine("            Stream resourceStream = typeof(ResourceAnchor).Assembly.GetManifestResourceStream(ResourceName);");
            sb.AppendLine("            if (resourceStream != null)");
            sb.AppendLine("            {");
            sb.AppendLine("                return resourceStream;");
            sb.AppendLine("            }");
            sb.AppendLine();
            sb.AppendLine("            return null;");
            sb.AppendLine("        }");
            sb.AppendLine();
            sb.AppendLine("        public static Stream LoadResource(string fileName)");
            sb.AppendLine("        {");
            sb.AppendLine("            if (string.IsNullOrEmpty(fileName))");
            sb.AppendLine("            {");
            sb.AppendLine("                return null;");
            sb.AppendLine("            }");
            sb.AppendLine();
            sb.AppendLine("            string suffix = \".\" + fileName;");
            sb.AppendLine("            string[] names = typeof(ResourceAnchor).Assembly.GetManifestResourceNames();");
            sb.AppendLine("            for (int i = 0; i < names.Length; i++)");
            sb.AppendLine("            {");
            sb.AppendLine("                string candidate = names[i];");
            sb.AppendLine("                if (!string.Equals(candidate, fileName, StringComparison.OrdinalIgnoreCase) &&");
            sb.AppendLine("                    !candidate.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))");
            sb.AppendLine("                {");
            sb.AppendLine("                    continue;");
            sb.AppendLine("                }");
            sb.AppendLine();
            sb.AppendLine("                Stream stream = typeof(ResourceAnchor).Assembly.GetManifestResourceStream(candidate);");
            sb.AppendLine("                if (stream != null)");
            sb.AppendLine("                {");
            sb.AppendLine("                    return stream;");
            sb.AppendLine("                }");
            sb.AppendLine("            }");
            sb.AppendLine();
            sb.AppendLine("            return null;");
            sb.AppendLine("        }");
            sb.AppendLine();
            sb.AppendLine("        public static string ReadText(string fileName)");
            sb.AppendLine("        {");
            sb.AppendLine("            using (Stream stream = LoadResource(fileName))");
            sb.AppendLine("            {");
            sb.AppendLine("                if (stream == null)");
            sb.AppendLine("                {");
            sb.AppendLine("                    return null;");
            sb.AppendLine("                }");
            sb.AppendLine();
            sb.AppendLine("                using (StreamReader reader = new StreamReader(stream))");
            sb.AppendLine("                {");
            sb.AppendLine("                    return reader.ReadToEnd();");
            sb.AppendLine("                }");
            sb.AppendLine("            }");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine();
            sb.AppendLine("    public static class AssemblyLoader");
            sb.AppendLine("    {");
            sb.AppendLine("        [ModuleInitializer]");
            sb.AppendLine("        public static void EnsureLoaded()");
            sb.AppendLine("        {");
            sb.AppendLine("            Func<Stream> assetLoader = ResourceAnchor.LoadAsset;");
            sb.Append("            ");
            sb.Append(RegistryNamespace);
            sb.AppendLine(".RegisterAssembly(\"" + assemblyName + "\", assetLoader);");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine("}");

            return sb.ToString();
        }
    }
}
