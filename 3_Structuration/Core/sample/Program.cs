using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Alis.Core.Generator;
using Alis.Core.Sample.Validation;

namespace Alis.Core.Sample
{
    /// <summary>
    ///     Entry point for the Core Systems Validation Lab sample.
    /// </summary>
    public static class Program
    {
        /// <summary>
        ///     Runs the validation suite and returns the process exit code.
        /// </summary>
        /// <param name="args">Command-line arguments.</param>
        /// <returns>0 when all selected checks pass; 1 when a check fails; 2 on usage errors.</returns>
        public static int Main(string[] args)
        {
            Options options;
            try
            {
                options = Options.Parse(args);
            }
            catch (ArgumentException exception)
            {
                Console.Error.WriteLine(exception.Message);
                Console.Error.WriteLine("Use --help for usage.");
                return 2;
            }

            if (options.ShowHelp)
            {
                PrintUsage();
                return 0;
            }

            ValidationModule[] allModules = CoreValidationSuite.CreateModules();
            if (options.ShowList)
            {
                PrintCatalog(allModules);
                return 0;
            }

            List<ValidationModule> selected = SelectModules(allModules, options.ModuleIds);
            if (selected.Count == 0)
            {
                Console.Error.WriteLine("No validation modules matched the requested selection.");
                return 2;
            }

            Console.WriteLine("Alis.Core.Sample - Core Systems Validation Lab");
            Console.WriteLine("Assembly : " + CoreModuleManifest.AssemblyName + " " + CoreModuleManifest.AssemblyVersion);
            Console.WriteLine("Runtime  : " + RuntimeInformation.FrameworkDescription + " (" + RuntimeInformation.ProcessArchitecture + ")");
            Console.WriteLine("Modules  : " + selected.Count + " | Checks: " + CountChecks(selected));
            Console.WriteLine(new string('-', 78));

            string activeModuleId = null;
            ValidationReport report = ValidationReport.Execute(selected, result =>
            {
                if (!options.Quiet && !string.Equals(activeModuleId, result.Module.Id, StringComparison.Ordinal))
                {
                    activeModuleId = result.Module.Id;
                    Console.WriteLine("[" + result.Module.Id + "] " + result.Module.Title + " - " + result.Module.Description);
                }

                PrintCheckResult(result, options);
            });
            PrintSummary(report, selected, options);

            if (!string.IsNullOrWhiteSpace(options.ExportPath))
            {
                try
                {
                    DashboardRenderer.Export(options.ExportPath, report, selected);
                    Console.WriteLine("Dashboard exported to: " + options.ExportPath);
                }
                catch (Exception exception)
                {
                    Console.Error.WriteLine("Dashboard export failed: " + exception.Message);
                    return 1;
                }
            }

            return report.Passed ? 0 : 1;
        }

        /// <summary>
        /// Selects the modules using the specified modules
        /// </summary>
        /// <param name="modules">The modules</param>
        /// <param name="ids">The ids</param>
        /// <returns>The selected</returns>
        private static List<ValidationModule> SelectModules(ValidationModule[] modules, HashSet<string> ids)
        {
            List<ValidationModule> selected = new List<ValidationModule>();
            if (ids == null || ids.Count == 0)
            {
                selected.AddRange(modules);
                return selected;
            }

            for (int i = 0; i < modules.Length; i++)
            {
                if (ids.Contains(modules[i].Id))
                {
                    selected.Add(modules[i]);
                }
            }

            return selected;
        }

        /// <summary>
        /// Counts the checks using the specified modules
        /// </summary>
        /// <param name="modules">The modules</param>
        /// <returns>The count</returns>
        private static int CountChecks(List<ValidationModule> modules)
        {
            int count = 0;
            for (int i = 0; i < modules.Count; i++)
            {
                count += modules[i].Checks.Count;
            }

            return count;
        }

        /// <summary>
        /// Prints the check result using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        /// <param name="options">The options</param>
        private static void PrintCheckResult(ValidationCheckResult result, Options options)
        {
            if (options.Quiet && result.Passed)
            {
                return;
            }

            if (options.Quiet)
            {
                Console.WriteLine("  FAIL " + result.Check.Name + " (" + result.Elapsed.TotalMilliseconds.ToString("0.0") + " ms)");
                Console.WriteLine("       " + FlattenMessage(result.Error));
                return;
            }

            Console.WriteLine("  " + (result.Passed ? "PASS" : "FAIL") + " " + result.Check.Name +
                              " (" + result.Elapsed.TotalMilliseconds.ToString("0.0") + " ms)");
            if (!result.Passed)
            {
                Console.WriteLine("       " + FlattenMessage(result.Error));
                if (options.Verbose && result.Error != null)
                {
                    Console.WriteLine(result.Error.StackTrace);
                }
            }
            else if (options.Verbose)
            {
                Console.WriteLine("       " + result.Check.Description);
            }
        }

        /// <summary>
        /// Flattens the message using the specified exception
        /// </summary>
        /// <param name="exception">The exception</param>
        /// <returns>The string</returns>
        private static string FlattenMessage(Exception exception)
        {
            if (exception == null)
            {
                return "Unknown failure.";
            }

            StringBuilder builder = new StringBuilder();
            builder.Append(ExceptionNames.Get(exception)).Append(": ").Append(exception.Message);
            Exception inner = exception.InnerException;
            while (inner != null)
            {
                builder.Append(" -> ").Append(ExceptionNames.Get(inner)).Append(": ").Append(inner.Message);
                inner = inner.InnerException;
            }

            return builder.ToString();
        }

        /// <summary>
        /// Prints the summary using the specified report
        /// </summary>
        /// <param name="report">The report</param>
        /// <param name="modules">The modules</param>
        /// <param name="options">The options</param>
        private static void PrintSummary(ValidationReport report, List<ValidationModule> modules, Options options)
        {
            int passedModules = 0;
            for (int i = 0; i < modules.Count; i++)
            {
                bool modulePassed = true;
                int total = 0;
                for (int r = 0; r < report.Results.Count; r++)
                {
                    if (!ReferenceEquals(report.Results[r].Module, modules[i]))
                    {
                        continue;
                    }

                    total++;
                    if (!report.Results[r].Passed)
                    {
                        modulePassed = false;
                    }
                }

                if (modulePassed && total > 0)
                {
                    passedModules++;
                }
            }

            Console.WriteLine(new string('=', 78));
            Console.WriteLine("Summary");
            Console.WriteLine("  Modules : " + passedModules + "/" + modules.Count + " passed");
            Console.WriteLine("  Checks  : " + report.PassedChecks + "/" + report.TotalChecks + " passed" +
                              (report.FailedChecks > 0 ? " (" + report.FailedChecks + " failed)" : string.Empty));
            Console.WriteLine("  Elapsed : " + report.TotalElapsed.TotalMilliseconds.ToString("0.0") + " ms");
            Console.WriteLine("  Result  : " + (report.Passed ? "ALL LOWER MODULES VALIDATED" : "VALIDATION FAILED"));
            Console.WriteLine(new string('=', 78));
            _ = options;
        }

        /// <summary>
        /// Prints the catalog using the specified modules
        /// </summary>
        /// <param name="modules">The modules</param>
        private static void PrintCatalog(ValidationModule[] modules)
        {
            Console.WriteLine("Available validation modules:");
            for (int i = 0; i < modules.Length; i++)
            {
                ValidationModule module = modules[i];
                Console.WriteLine("  " + module.Id.PadRight(8) + " " + module.Title + " (" + module.Checks.Count + " checks)");
                Console.WriteLine("           " + module.Description);
                for (int c = 0; c < module.Checks.Count; c++)
                {
                    Console.WriteLine("           - " + module.Checks[c].Name + ": " + module.Checks[c].Description);
                }
            }
        }

        /// <summary>
        /// Prints the usage
        /// </summary>
        private static void PrintUsage()
        {
            Console.WriteLine("Alis.Core.Sample - Core Systems Validation Lab");
            Console.WriteLine();
            Console.WriteLine("Usage: Alis.Core.Sample [options]");
            Console.WriteLine();
            Console.WriteLine("Options:");
            Console.WriteLine("  -h, --help             Show this help text.");
            Console.WriteLine("  --list                 List every module and validation check.");
            Console.WriteLine("  -m, --module <ids>     Run only the specified comma-separated module ids.");
            Console.WriteLine("  -q, --quiet            Print only failures and the final summary.");
            Console.WriteLine("  -v, --verbose          Print check descriptions and failure stack traces.");
            Console.WriteLine("  --export <file.bmp>    Render and save a software-framebuffer result dashboard.");
            Console.WriteLine();
            Console.WriteLine("Module ids: aspect, time, memory, logging, math, data, fluent, audio, ecs, graphic, physic");
            Console.WriteLine("Exit codes: 0 = all checks passed, 1 = check failure or export failure, 2 = usage error.");
        }

        /// <summary>
        /// The options class
        /// </summary>
        private sealed class Options
        {
            /// <summary>
            /// Gets or sets the value of the show help
            /// </summary>
            internal bool ShowHelp { get; private set; }
            /// <summary>
            /// Gets or sets the value of the show list
            /// </summary>
            internal bool ShowList { get; private set; }
            /// <summary>
            /// Gets or sets the value of the quiet
            /// </summary>
            internal bool Quiet { get; private set; }
            /// <summary>
            /// Gets or sets the value of the verbose
            /// </summary>
            internal bool Verbose { get; private set; }
            /// <summary>
            /// Gets or sets the value of the export path
            /// </summary>
            internal string ExportPath { get; private set; }
            /// <summary>
            /// Gets the value of the module ids
            /// </summary>
            internal HashSet<string> ModuleIds { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            /// <summary>
            /// Parses the args
            /// </summary>
            /// <param name="args">The args</param>
            /// <exception cref="ArgumentException"></exception>
            /// <exception cref="ArgumentException"></exception>
            /// <exception cref="ArgumentException">Missing path for --export.</exception>
            /// <returns>The options</returns>
            internal static Options Parse(string[] args)
            {
                Options options = new Options();
                if (args == null)
                {
                    return options;
                }

                for (int i = 0; i < args.Length; i++)
                {
                    string arg = args[i];
                    switch (arg)
                    {
                        case "-h":
                        case "--help":
                            options.ShowHelp = true;
                            break;
                        case "--list":
                            options.ShowList = true;
                            break;
                        case "-q":
                        case "--quiet":
                            options.Quiet = true;
                            break;
                        case "-v":
                        case "--verbose":
                            options.Verbose = true;
                            break;
                        case "-m":
                        case "--module":
                            if (i + 1 >= args.Length)
                            {
                                throw new ArgumentException("Missing value for " + arg + ".");
                            }

                            AddModuleIds(options, args[++i]);
                            break;
                        case "--export":
                            if (i + 1 >= args.Length)
                            {
                                throw new ArgumentException("Missing path for --export.");
                            }

                            options.ExportPath = args[++i];
                            break;
                        default:
                            if (arg.StartsWith("--module=", StringComparison.Ordinal))
                            {
                                AddModuleIds(options, arg.Substring("--module=".Length));
                            }
                            else if (arg.StartsWith("--export=", StringComparison.Ordinal))
                            {
                                options.ExportPath = arg.Substring("--export=".Length);
                            }
                            else
                            {
                                throw new ArgumentException("Unknown argument: " + arg);
                            }

                            break;
                    }
                }

                return options;
            }

            /// <summary>
            /// Adds the module ids using the specified options
            /// </summary>
            /// <param name="options">The options</param>
            /// <param name="raw">The raw</param>
            private static void AddModuleIds(Options options, string raw)
            {
                string[] parts = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                for (int i = 0; i < parts.Length; i++)
                {
                    options.ModuleIds.Add(parts[i]);
                }
            }
        }
    }
}
