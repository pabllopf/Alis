// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:TimeRuntimeCatalogGenerator.cs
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

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Alis.Core.Aspect.Time.Generator
{
    /// <summary>
    ///     Generates compile-time time unit constants, conversion helpers and clock extensions.
    ///     The generated helpers keep time calculations deterministic and AOT-safe.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class TimeRuntimeCatalogGenerator : IIncrementalGenerator
    {
        /// <summary>
        ///     The name of the generated source file.
        /// </summary>
        private const string GeneratedFileName = "TimeRuntimeCatalog.g.cs";

        /// <summary>
        ///     The metadata name of the clock type.
        /// </summary>
        private const string ClockMetadataName = "Alis.Core.Aspect.Time.Clock";

        /// <summary>
        ///     The diagnostic identifier reported when the clock type is missing.
        /// </summary>
        private const string MissingMetadataId = "ALIS0020";

        /// <summary>
        ///     The source generation diagnostic category.
        /// </summary>
        private const string Category = "Source Generation";

        /// <summary>
        ///     The diagnostic descriptor reported when the clock type is not present.
        /// </summary>
        private static readonly DiagnosticDescriptor MissingMetadataDescriptor = new DiagnosticDescriptor(
            MissingMetadataId,
            "Time module metadata not found",
            "The expected module type '{0}' was not found in this compilation; the generated time catalog omits clock extensions.",
            Category,
            DiagnosticSeverity.Info,
            true);

        /// <summary>
        ///     Initializes the incremental source generator.
        /// </summary>
        /// <param name="context">The generator initialization context.</param>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            IncrementalValueProvider<TimeCatalogResult> provider = context.CompilationProvider.Select(
                static (compilation, _) => BuildCatalog(compilation));

            context.RegisterSourceOutput(provider, static (productionContext, result) =>
            {
                if (!result.HasClock)
                {
                    productionContext.ReportDiagnostic(Diagnostic.Create(MissingMetadataDescriptor, Location.None, ClockMetadataName));
                }

                productionContext.AddSource(GeneratedFileName, SourceText.From(result.Source, Encoding.UTF8));
            });
        }

        /// <summary>
        ///     Builds the generated catalog source for the specified compilation.
        /// </summary>
        /// <param name="compilation">The compilation to inspect.</param>
        /// <returns>The generated source and metadata.</returns>
        private static TimeCatalogResult BuildCatalog(Compilation compilation)
        {
            bool hasClock = compilation.GetTypeByMetadataName(ClockMetadataName) != null;
            return new TimeCatalogResult(GenerateSource(hasClock), hasClock);
        }

        /// <summary>
        ///     Generates the time catalog source code.
        /// </summary>
        /// <param name="includeClockExtensions">Whether the clock extensions class should be generated.</param>
        /// <returns>The generated source code.</returns>
        private static string GenerateSource(bool includeClockExtensions)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("namespace Alis.Core.Aspect.Time.Generator");
            builder.AppendLine("{");
            builder.AppendLine("    /// <summary>");
            builder.AppendLine("    ///     Identifies the time units supported by the generated time helpers.");
            builder.AppendLine("    /// </summary>");
            builder.AppendLine("    internal enum TimeUnit");
            builder.AppendLine("    {");
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Time measured in 100-nanosecond ticks.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        Ticks = 0,");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Time measured in milliseconds.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        Milliseconds = 1,");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Time measured in seconds.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        Seconds = 2,");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Time measured in minutes.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        Minutes = 3,");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Time measured in hours.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        Hours = 4,");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Time measured in days.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        Days = 5");
            builder.AppendLine("    }");
            builder.AppendLine();
            builder.AppendLine("    /// <summary>");
            builder.AppendLine("    ///     Provides compile-time time constants and conversion helpers for the time module.");
            builder.AppendLine("    /// </summary>");
            builder.AppendLine("    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"Alis.Core.Aspect.Time.Generator\", \"1.0.0.0\")]");
            builder.AppendLine("    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]");
            builder.AppendLine("    internal static class TimeRuntimeCatalog");
            builder.AppendLine("    {");
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     The number of ticks in one millisecond.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal const long TicksPerMillisecond = 10000L;");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     The number of ticks in one second.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal const long TicksPerSecond = 10000000L;");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     The number of ticks in one minute.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal const long TicksPerMinute = 600000000L;");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     The number of ticks in one hour.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal const long TicksPerHour = 36000000000L;");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     The number of ticks in one day.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal const long TicksPerDay = 864000000000L;");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     The number of milliseconds in one second.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal const int MillisecondsPerSecond = 1000;");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     The number of seconds in one minute.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal const int SecondsPerMinute = 60;");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     The number of minutes in one hour.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal const int MinutesPerHour = 60;");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     The number of hours in one day.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        internal const int HoursPerDay = 24;");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Returns the number of ticks represented by the specified time unit.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        /// <param name=\"unit\">The requested time unit.</param>");
            builder.AppendLine("        /// <returns>The number of ticks in the time unit.</returns>");
            builder.AppendLine("        internal static long TicksPerUnit(TimeUnit unit)");
            builder.AppendLine("        {");
            builder.AppendLine("            switch (unit)");
            builder.AppendLine("            {");
            builder.AppendLine("                case TimeUnit.Ticks:");
            builder.AppendLine("                    return 1L;");
            builder.AppendLine("                case TimeUnit.Milliseconds:");
            builder.AppendLine("                    return TicksPerMillisecond;");
            builder.AppendLine("                case TimeUnit.Seconds:");
            builder.AppendLine("                    return TicksPerSecond;");
            builder.AppendLine("                case TimeUnit.Minutes:");
            builder.AppendLine("                    return TicksPerMinute;");
            builder.AppendLine("                case TimeUnit.Hours:");
            builder.AppendLine("                    return TicksPerHour;");
            builder.AppendLine("                case TimeUnit.Days:");
            builder.AppendLine("                    return TicksPerDay;");
            builder.AppendLine("                default:");
            builder.AppendLine("                    throw new global::System.ArgumentOutOfRangeException(nameof(unit));");
            builder.AppendLine("            }");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Converts a value from one time unit to another.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        /// <param name=\"value\">The value to convert.</param>");
            builder.AppendLine("        /// <param name=\"from\">The source time unit.</param>");
            builder.AppendLine("        /// <param name=\"to\">The target time unit.</param>");
            builder.AppendLine("        /// <returns>The converted value.</returns>");
            builder.AppendLine("        internal static double Convert(double value, TimeUnit from, TimeUnit to)");
            builder.AppendLine("        {");
            builder.AppendLine("            return (value * TicksPerUnit(from)) / TicksPerUnit(to);");
            builder.AppendLine("        }");
            builder.AppendLine();
            builder.AppendLine("        /// <summary>");
            builder.AppendLine("        ///     Creates a time span from a value expressed in the specified time unit.");
            builder.AppendLine("        /// </summary>");
            builder.AppendLine("        /// <param name=\"value\">The value to convert.</param>");
            builder.AppendLine("        /// <param name=\"unit\">The source time unit.</param>");
            builder.AppendLine("        /// <returns>The equivalent time span.</returns>");
            builder.AppendLine("        internal static global::System.TimeSpan ToTimeSpan(double value, TimeUnit unit)");
            builder.AppendLine("        {");
            builder.AppendLine("            return global::System.TimeSpan.FromTicks((long) global::System.Math.Round(value * TicksPerUnit(unit)));");
            builder.AppendLine("        }");
            builder.AppendLine("    }");

            if (includeClockExtensions)
            {
                builder.AppendLine();
                builder.AppendLine("    /// <summary>");
                builder.AppendLine("    ///     Provides generated convenience extensions for the time Clock type.");
                builder.AppendLine("    /// </summary>");
                builder.AppendLine("    [global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"Alis.Core.Aspect.Time.Generator\", \"1.0.0.0\")]");
                builder.AppendLine("    [global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute]");
                builder.AppendLine("    internal static class ClockExtensions");
                builder.AppendLine("    {");
                builder.AppendLine("        /// <summary>");
                builder.AppendLine("        ///     Returns the elapsed time of a clock expressed in the requested time unit.");
                builder.AppendLine("        /// </summary>");
                builder.AppendLine("        /// <param name=\"clock\">The clock to inspect.</param>");
                builder.AppendLine("        /// <param name=\"unit\">The requested time unit.</param>");
                builder.AppendLine("        /// <returns>The elapsed time in the requested time unit.</returns>");
                builder.AppendLine("        internal static double ElapsedIn(this global::Alis.Core.Aspect.Time.Clock clock, TimeUnit unit)");
                builder.AppendLine("        {");
                builder.AppendLine("            if (clock == null)");
                builder.AppendLine("            {");
                builder.AppendLine("                throw new global::System.ArgumentNullException(nameof(clock));");
                builder.AppendLine("            }");
                builder.AppendLine();
                builder.AppendLine("            return TimeRuntimeCatalog.Convert(clock.ElapsedTicks, TimeUnit.Ticks, unit);");
                builder.AppendLine("        }");
                builder.AppendLine("    }");
            }

            builder.AppendLine("}");
            return builder.ToString();
        }

        /// <summary>
        ///     Holds the generated time catalog source and metadata.
        /// </summary>
        private readonly struct TimeCatalogResult
        {
            /// <summary>
            ///     Initializes a new instance of the <see cref="TimeCatalogResult" /> struct.
            /// </summary>
            /// <param name="source">The generated source code.</param>
            /// <param name="hasClock">Whether the clock type was found.</param>
            internal TimeCatalogResult(string source, bool hasClock)
            {
                Source = source;
                HasClock = hasClock;
            }

            /// <summary>
            ///     Gets the generated source code.
            /// </summary>
            internal string Source { get; }

            /// <summary>
            ///     Gets a value indicating whether the clock type was found.
            /// </summary>
            internal bool HasClock { get; }
        }
    }
}
