// --------------------------------------------------------------------------
//  File:QuickConfig.cs
//  Alis benchmark suite - short deterministic configuration for fast perf passes
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.IO;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Exporters.Csv;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Environments;

namespace Alis.Benchmark
{
    /// <summary>
    ///     Short-run configuration used for fast before/after performance investigations.
    ///     Three warmups and three measured iterations keep the whole pass short while still
    ///     exposing stable per-operation timings and allocations.
    /// </summary>
    internal sealed class QuickConfig : ManualConfig
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="QuickConfig"/> class
        /// </summary>
        public QuickConfig()
        {
            Options |= ConfigOptions.DisableLogFile;

            string label = Environment.GetEnvironmentVariable("ALIS_BENCH_LABEL") ?? "quick";
            string output = Environment.GetEnvironmentVariable("ALIS_BENCH_OUT");
            if (string.IsNullOrWhiteSpace(output))
            {
                output = Path.Combine("Results", label);
            }

            ArtifactsPath = output;
            AddLogger(ConsoleLogger.Default);
            AddExporter(MarkdownExporter.GitHub);
            AddExporter(CsvExporter.Default);
            AddColumnProvider(DefaultColumnProviders.Instance);
            AddDiagnoser(MemoryDiagnoser.Default);

            AddJob(Job.InProcess
                .WithId("Short")
                .WithRuntime(CoreRuntime.Core80)
                .WithWarmupCount(3)
                .WithIterationCount(3)
                .WithLaunchCount(1)
                .WithGcForce(true)
                .WithGcServer(true));
        }
    }
}
