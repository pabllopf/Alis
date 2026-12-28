using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace Alis.App.Engine.Export
{
    /// <summary>
    ///     Command-line surface for exporting the engine or a game project without opening the
    ///     editor UI: <c>--list-export-targets</c> and
    ///     <c>--export &lt;id[,id...]|all&gt;</c> (desktop, web, Android and iOS targets).
    /// </summary>
    public static class EngineExportCli
    {
        /// <summary>Executes export CLI arguments and returns a process exit code.</summary>
        public static int Run(string[] args, TextWriter output = null, TextWriter error = null)
        {
            output = output ?? Console.Out;
            error = error ?? Console.Error;
            if (args == null || args.Length == 0)
            {
                WriteUsage(error);
                return 2;
            }

            try
            {
                if (string.Equals(args[0], "--list-export-targets", StringComparison.OrdinalIgnoreCase))
                {
                    IReadOnlyList<EngineExportTarget> targets = EngineExportService.GetTargets();
                    for (int i = 0; i < targets.Count; i++)
                    {
                        EngineExportTarget target = targets[i];
                        output.WriteLine(target.Id + "\t" + target.Rid + "\t" + target.DisplayName + "\t" +
                                         (target.DefaultNativeAot ? "nativeaot" : "self-contained"));
                    }

                    return 0;
                }

                if (!string.Equals(args[0], "--export", StringComparison.OrdinalIgnoreCase))
                {
                    WriteUsage(error);
                    return 2;
                }

                if (args.Length < 2)
                {
                    error.WriteLine("usage: --export <target[,target...]|all> [--output <dir>] [--project <csproj>] [--project-root <dir>] [--configuration Release|Debug] [--self-contained|--no-self-contained] [--single-file] [--trim] [--verbosity <level>] [--no-archive] [--aot|--no-aot]");
                    return 2;
                }

                List<string> requested = new List<string>();
                string outputRoot = string.Empty;
                string projectFile = string.Empty;
                string projectRoot = string.Empty;
                bool createArchive = true;
                bool selfContained = true;
                bool singleFile = false;
                bool publishTrimmed = false;
                string configuration = "Release";
                string verbosity = "quiet";
                bool? aotOverride = null;
                string firstTargets = args[1];
                string[] parts = firstTargets.Split(new[] {','}, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < parts.Length; i++)
                {
                    requested.Add(parts[i].Trim());
                }

                for (int i = 2; i < args.Length; i++)
                {
                    string argument = args[i];
                    if (string.Equals(argument, "--no-archive", StringComparison.OrdinalIgnoreCase))
                    {
                        createArchive = false;
                        continue;
                    }

                    if (string.Equals(argument, "--self-contained", StringComparison.OrdinalIgnoreCase))
                    {
                        selfContained = true;
                        continue;
                    }

                    if (string.Equals(argument, "--no-self-contained", StringComparison.OrdinalIgnoreCase))
                    {
                        selfContained = false;
                        continue;
                    }

                    if (string.Equals(argument, "--single-file", StringComparison.OrdinalIgnoreCase))
                    {
                        singleFile = true;
                        continue;
                    }

                    if (string.Equals(argument, "--trim", StringComparison.OrdinalIgnoreCase))
                    {
                        publishTrimmed = true;
                        continue;
                    }

                    if (string.Equals(argument, "--aot", StringComparison.OrdinalIgnoreCase))
                    {
                        aotOverride = true;
                        continue;
                    }

                    if (string.Equals(argument, "--no-aot", StringComparison.OrdinalIgnoreCase))
                    {
                        aotOverride = false;
                        continue;
                    }

                    if (string.Equals(argument, "--output", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(argument, "--project", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(argument, "--project-root", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(argument, "--configuration", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(argument, "--verbosity", StringComparison.OrdinalIgnoreCase))
                    {
                        if (i + 1 >= args.Length)
                        {
                            error.WriteLine("error: " + argument + " requires a value.");
                            return 2;
                        }

                        string value = args[++i];
                        if (string.Equals(argument, "--output", StringComparison.OrdinalIgnoreCase))
                        {
                            outputRoot = value;
                        }
                        else if (string.Equals(argument, "--project", StringComparison.OrdinalIgnoreCase))
                        {
                            projectFile = value;
                        }
                        else if (string.Equals(argument, "--project-root", StringComparison.OrdinalIgnoreCase))
                        {
                            projectRoot = value;
                        }
                        else if (string.Equals(argument, "--configuration", StringComparison.OrdinalIgnoreCase))
                        {
                            configuration = EngineExportService.NormalizeConfiguration(value);
                        }
                        else
                        {
                            verbosity = EngineExportService.NormalizeVerbosity(value);
                        }

                        continue;
                    }

                    error.WriteLine("error: unknown argument '" + argument + "'.");
                    WriteUsage(error);
                    return 2;
                }

                List<EngineExportTarget> targetsToRun = new List<EngineExportTarget>();
                IReadOnlyList<EngineExportTarget> available = EngineExportService.GetTargets();
                for (int i = 0; i < requested.Count; i++)
                {
                    string token = requested[i];
                    if (string.Equals(token, "all", StringComparison.OrdinalIgnoreCase))
                    {
                        for (int t = 0; t < available.Count; t++)
                        {
                            if (!targetsToRun.Contains(available[t]))
                            {
                                targetsToRun.Add(available[t]);
                            }
                        }

                        continue;
                    }

                    EngineExportTarget target = EngineExportService.FindTarget(token);
                    if (target == null)
                    {
                        error.WriteLine("error: unknown export target '" + token + "'.");
                        return 2;
                    }

                    targetsToRun.Add(target);
                }

                if (targetsToRun.Count == 0)
                {
                    error.WriteLine("error: no export targets selected.");
                    return 2;
                }

                if (string.IsNullOrWhiteSpace(outputRoot))
                {
                    outputRoot = Path.Combine(Environment.CurrentDirectory, "Builds");
                }

                bool allSucceeded = true;
                for (int i = 0; i < targetsToRun.Count; i++)
                {
                    EngineExportTarget target = targetsToRun[i];
                    output.WriteLine("[export] starting " + target.DisplayName + " (" + target.Rid + ")");
                    EngineExportRequest request = new EngineExportRequest
                    {
                        TargetId = target.Id,
                        ProjectFile = projectFile,
                        ProjectRoot = projectRoot,
                        OutputRoot = outputRoot,
                        Configuration = configuration,
                        SelfContained = selfContained,
                        SingleFile = singleFile,
                        PublishTrimmed = publishTrimmed,
                        Verbosity = verbosity,
                        CreateArchive = createArchive,
                        NativeAotOverride = aotOverride,
                        OnLog = line => output.WriteLine(line)
                    };
                    EngineExportResult result = EngineExportService.Export(request);
                    if (result.Success)
                    {
                        output.WriteLine("[export] OK " + target.Id + " -> " + result.PublishDirectory);
                        if (!string.IsNullOrEmpty(result.ArchivePath))
                        {
                            output.WriteLine("[export] archive " + result.ArchivePath);
                        }
                    }
                    else
                    {
                        allSucceeded = false;
                        error.WriteLine("[export] FAILED " + target.Id + ": " + result.Message);
                        if (!string.IsNullOrEmpty(result.LogFilePath))
                        {
                            error.WriteLine("[export] log " + result.LogFilePath);
                        }
                    }
                }

                return allSucceeded ? 0 : 1;
            }
            catch (Exception exception)
            {
                error.WriteLine("error: " + exception.Message);
                return 1;
            }
        }

        /// <summary>
        /// Writes the usage using the specified error
        /// </summary>
        /// <param name="error">The error</param>
        private static void WriteUsage(TextWriter error)
        {
            error.WriteLine("usage: Alis.App.Engine --list-export-targets");
            error.WriteLine("       Alis.App.Engine --export <target[,target...]|all> [--output <dir>] [--project <csproj>] [--project-root <dir>] [--configuration Release|Debug] [--self-contained|--no-self-contained] [--single-file] [--trim] [--verbosity <level>] [--no-archive] [--aot|--no-aot]");
        }
    }
}
