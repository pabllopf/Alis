using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Logging.Abstractions;
using Alis.Core.Aspect.Logging.Core;
using Alis.Core.Aspect.Logging.Filters;
using Alis.Core.Aspect.Logging.Formatters;
using Alis.Core.Aspect.Logging.Outputs;
using Alis.Core.Sample.Validation;

namespace Alis.Core.Sample.Validators
{
    /// <summary>
    ///     Validates logger factories, levels, filters, formatters, outputs and contextual logging.
    /// </summary>
    internal static class LoggingValidator
    {
        /// <summary>Creates the Logging validation module.</summary>
        internal static ValidationModule Create()
        {
            return new ValidationModule(
                "logging",
                "Alis.Core.Aspect.Logging",
                "LoggerFactory, levels, filters, formatters, outputs, scopes and structured context",
                new ValidationCheck(
                    "logging.factory-levels",
                    "LoggerFactory applies minimum levels, severities, exceptions and named loggers.",
                    ValidateFactoryAndLevels),
                new ValidationCheck(
                    "logging.filters",
                    "Level, name, conditional, sampling and composite filters gate entries correctly.",
                    ValidateFilters),
                new ValidationCheck(
                    "logging.formatters",
                    "Simple, compact and JSON formatters include the expected fields and escaping.",
                    ValidateFormatters),
                new ValidationCheck(
                    "logging.structured-context",
                    "Structured properties, correlation IDs and nested scopes attach to log entries.",
                    ValidateStructuredContext),
                new ValidationCheck(
                    "logging.outputs",
                    "Memory, async, file, console and debug outputs plus the static legacy facade work.",
                    ValidateOutputs));
        }

        /// <summary>
        /// Validates the factory and levels
        /// </summary>
        private static void ValidateFactoryAndLevels()
        {
            using LoggerFactory factory = new LoggerFactory();
            MemoryLogOutput memory = new MemoryLogOutput();
            factory.AddOutput(memory);
            factory.SetMinimumLevel(LogLevel.Info);
            ILogger logger = factory.CreateLogger("Core.Sample");
            AssertEx.Equal("Core.Sample", logger.Name, "Logger name mismatch.");
            AssertEx.True(logger.IsEnabled(LogLevel.Info), "Info must be enabled at Info minimum.");
            AssertEx.False(logger.IsEnabled(LogLevel.Debug), "Debug must be disabled at Info minimum.");
            AssertEx.False(logger.IsEnabled(LogLevel.None), "LogLevel.None must never be enabled.");

            logger.LogTrace("trace-hidden");
            logger.LogDebug("debug-hidden");
            logger.LogInfo("info-visible");
            logger.LogWarning("warning-visible");
            logger.LogError("error-visible");
            logger.LogCritical("critical-visible");
            IReadOnlyList<ILogEntry> entries = memory.GetEntries();
            AssertEx.Equal(4, entries.Count, "Only entries at or above Info must be captured.");
            AssertEx.Equal(LogLevel.Info, entries[0].Level, "First captured level mismatch.");
            AssertEx.Equal(LogLevel.Warning, entries[1].Level, "Second captured level mismatch.");
            AssertEx.Equal(LogLevel.Error, entries[2].Level, "Third captured level mismatch.");
            AssertEx.Equal(LogLevel.Critical, entries[3].Level, "Fourth captured level mismatch.");
            AssertEx.Equal("Core.Sample", entries[0].LoggerName, "Entry logger name mismatch.");
            AssertEx.Equal("info-visible", entries[0].Message, "Entry message mismatch.");
            AssertEx.True(entries[0].Timestamp != default, "Entry timestamp must be populated.");
            AssertEx.True(entries[0].ThreadId > 0, "Entry thread id must be populated.");

            InvalidOperationException exception = new InvalidOperationException("boom");
            logger.LogError("error-with-exception", exception);
            logger.LogCritical("critical-with-exception", exception);
            entries = memory.GetEntries();
            AssertEx.Equal(6, entries.Count, "Exception overloads must write entries.");
            AssertEx.True(ReferenceEquals(exception, entries[4].Exception), "LogError must retain the exception.");
            AssertEx.True(ReferenceEquals(exception, entries[5].Exception), "LogCritical must retain the exception.");

            using LoggerFactory bufferFactory = new LoggerFactory();
            MemoryLogOutput limited = new MemoryLogOutput(2);
            bufferFactory.AddOutput(limited);
            ILogger buffered = bufferFactory.CreateLogger("Buffer");
            buffered.LogInfo("one");
            buffered.LogInfo("two");
            buffered.LogInfo("three");
            AssertEx.Equal(2, limited.Count, "MemoryLogOutput must enforce max entries.");
            AssertEx.Equal("two", limited.GetEntries()[0].Message, "MemoryLogOutput must drop the oldest entry.");
            limited.Clear();
            AssertEx.Equal(0, limited.Count, "MemoryLogOutput.Clear must remove entries.");
        }

        /// <summary>
        /// Validates the filters
        /// </summary>
        private static void ValidateFilters()
        {
            using (LoggerFactory factory = new LoggerFactory())
            {
                MemoryLogOutput memory = new MemoryLogOutput();
                factory.AddOutput(memory);
                factory.AddFilter(new LogLevelFilter(LogLevel.Warning));
                ILogger logger = factory.CreateLogger("Level");
                logger.LogInfo("skip");
                logger.LogWarning("keep");
                AssertEx.Equal(1, memory.Count, "LogLevelFilter must drop entries below the threshold.");
                AssertEx.Equal("keep", memory.GetEntries()[0].Message, "LogLevelFilter retained wrong entry.");
            }

            using (LoggerFactory factory = new LoggerFactory())
            {
                MemoryLogOutput memory = new MemoryLogOutput();
                factory.AddOutput(memory);
                factory.AddFilter(new LoggerNameFilter(new[] { "Included" }));
                factory.CreateLogger("Included").LogInfo("in");
                factory.CreateLogger("Excluded").LogInfo("out");
                AssertEx.Equal(1, memory.Count, "LoggerNameFilter inclusive mode must keep only named loggers.");
                AssertEx.Equal("Included", memory.GetEntries()[0].LoggerName, "LoggerNameFilter kept wrong logger.");
            }

            using (LoggerFactory factory = new LoggerFactory())
            {
                MemoryLogOutput memory = new MemoryLogOutput();
                factory.AddOutput(memory);
                factory.AddFilter(new LoggerNameFilter(new[] { "Blocked" }, false));
                factory.CreateLogger("Allowed").LogInfo("allowed");
                factory.CreateLogger("Blocked").LogInfo("blocked");
                AssertEx.Equal(1, memory.Count, "LoggerNameFilter exclusive mode must drop named loggers.");
                AssertEx.Equal("Allowed", memory.GetEntries()[0].LoggerName, "LoggerNameFilter exclusive kept wrong logger.");
            }

            using (LoggerFactory factory = new LoggerFactory())
            {
                MemoryLogOutput memory = new MemoryLogOutput();
                factory.AddOutput(memory);
                factory.AddFilter(new ConditionalLogFilter(e => e.Message.StartsWith("keep"), "StartsWithKeep"));
                ILogger logger = factory.CreateLogger("Conditional");
                logger.LogInfo("keep-me");
                logger.LogInfo("drop-me");
                AssertEx.Equal(1, memory.Count, "ConditionalLogFilter must apply the predicate.");
                AssertEx.Equal("keep-me", memory.GetEntries()[0].Message, "ConditionalLogFilter kept wrong message.");
            }

            using (LoggerFactory factory = new LoggerFactory())
            {
                MemoryLogOutput memory = new MemoryLogOutput();
                factory.AddOutput(memory);
                factory.AddFilter(new SamplingLogFilter(2));
                ILogger logger = factory.CreateLogger("Sampling");
                for (int i = 0; i < 4; i++)
                {
                    logger.LogInfo("sample-" + i);
                }

                AssertEx.Equal(2, memory.Count, "SamplingLogFilter(2) must keep every second entry.");
                AssertEx.Equal("sample-1", memory.GetEntries()[0].Message, "Sampling kept wrong first entry.");
                AssertEx.Equal("sample-3", memory.GetEntries()[1].Message, "Sampling kept wrong second entry.");
                AssertEx.Throws<ArgumentException>(() => new SamplingLogFilter(0), "Sampling rate zero must throw.");
            }

            ILogEntry probe = new LogEntry(LogLevel.Info, "probe", "ProbeLogger");
            ILogFilter levelPass = new LogLevelFilter(LogLevel.Info);
            ILogFilter nameFail = new LoggerNameFilter(new[] { "Other" });
            CompositeLogFilter andFilter = new CompositeLogFilter(new[] { levelPass, nameFail }, true);
            CompositeLogFilter orFilter = new CompositeLogFilter(new[] { levelPass, nameFail }, false);
            AssertEx.False(andFilter.ShouldLog(probe), "Composite AND filter must require every filter.");
            AssertEx.True(orFilter.ShouldLog(probe), "Composite OR filter must require at least one filter.");
            AssertEx.Contains(andFilter.Name, "AND", "Composite AND filter name mismatch.");
            AssertEx.Contains(orFilter.Name, "OR", "Composite OR filter name mismatch.");
            AssertEx.False(new LogLevelFilter(LogLevel.Warning).ShouldLog(probe), "Level filter mismatch.");
            AssertEx.True(new LoggerNameFilter(Array.Empty<string>()).ShouldLog(probe), "Empty name filter must accept entries.");
        }

        /// <summary>
        /// Validates the formatters
        /// </summary>
        private static void ValidateFormatters()
        {
            using LoggerFactory factory = new LoggerFactory();
            MemoryLogOutput memory = new MemoryLogOutput();
            factory.AddOutput(memory);
            ILogger logger = factory.CreateLogger("Format.Logger");
            logger.SetCorrelationId("corr-7");
            using (logger.BeginScope("scopeA"))
            {
                Dictionary<string, object> properties = new Dictionary<string, object>
                {
                    ["Hero"] = "Astra",
                    ["Damage"] = 42,
                    ["Quote"] = "a\"b"
                };
                logger.LogStructured(LogLevel.Warning, "line-1\nline-2", properties);
            }

            logger.LogError("failed", new InvalidOperationException("bad \"state\""));
            IReadOnlyList<ILogEntry> entries = memory.GetEntries();
            AssertEx.Equal(2, entries.Count, "Two entries must be captured for formatter checks.");

            SimpleLogFormatter simple = new SimpleLogFormatter();
            string simpleText = simple.Format(entries[0]);
            AssertEx.Contains(simpleText, "[Warning]", "Simple formatter must include level.");
            AssertEx.Contains(simpleText, "[Format.Logger]", "Simple formatter must include logger name.");
            AssertEx.Contains(simpleText, "line-1", "Simple formatter must include message.");
            AssertEx.Contains(simpleText, "[CorrelationId: corr-7]", "Simple formatter must include correlation id.");
            AssertEx.Contains(simpleText, "scopeA", "Simple formatter must include scopes.");

            CompactLogFormatter compact = new CompactLogFormatter();
            AssertEx.Contains(compact.Format(entries[0]), "[W] line-1", "Compact formatter prefix mismatch.");
            AssertEx.Contains(compact.Format(entries[1]), "[EXC: bad", "Compact formatter must include exception.");
            AssertEx.Equal("CompactFormatter", compact.Name, "Compact formatter name mismatch.");

            JsonLogFormatter json = new JsonLogFormatter();
            string jsonText = json.Format(entries[0]);
            AssertEx.Contains(jsonText, "\"level\":\"Warning\"", "JSON formatter level mismatch.");
            AssertEx.Contains(jsonText, "\"logger\":\"Format.Logger\"", "JSON formatter logger mismatch.");
            AssertEx.Contains(jsonText, "\"correlationId\":\"corr-7\"", "JSON formatter correlation mismatch.");
            AssertEx.Contains(jsonText, "\"properties\":{\"Hero\":\"Astra\"", "JSON formatter properties mismatch.");
            AssertEx.Contains(jsonText, "\\\"b", "JSON formatter must escape quotes.");
            string jsonError = json.Format(entries[1]);
            AssertEx.Contains(jsonError, "\"exception\":{\"type\":\"InvalidOperationException\"", "JSON formatter exception type mismatch.");
            AssertEx.Contains(jsonError, "\"message\":\"bad", "JSON formatter exception message mismatch.");
        }

        /// <summary>
        /// Validates the structured context
        /// </summary>
        private static void ValidateStructuredContext()
        {
            using LoggerFactory factory = new LoggerFactory();
            MemoryLogOutput memory = new MemoryLogOutput();
            factory.AddOutput(memory);
            ILogger logger = factory.CreateLogger("Context");
            AssertEx.True(logger.GetCorrelationId() == null, "New logger correlation id must be null.");
            logger.SetCorrelationId("trace-99");
            AssertEx.Equal("trace-99", logger.GetCorrelationId(), "Correlation id roundtrip mismatch.");

            IDisposable outer = logger.BeginScope("outer");
            IDisposable inner = logger.BeginScope(123);
            Dictionary<string, object> properties = new Dictionary<string, object> { ["Depth"] = 2 };
            logger.LogStructured(LogLevel.Info, "structured", properties);
            inner.Dispose();
            inner.Dispose();
            logger.LogInfo("after-inner");
            outer.Dispose();
            logger.LogInfo("after-outer");

            IReadOnlyList<ILogEntry> entries = memory.GetEntries();
            AssertEx.Equal(3, entries.Count, "Expected three contextual entries.");
            AssertEx.Equal(1, entries[0].Properties.Count, "Structured properties must be captured.");
            AssertEx.Equal(2, entries[0].Properties["Depth"], "Structured property value mismatch.");
            AssertEx.Equal("trace-99", entries[0].CorrelationId, "Correlation id must attach to entries.");
            AssertEx.Equal(2, entries[0].Scopes.Count, "Both scopes must attach to the entry.");
            AssertEx.Equal(1, entries[1].Scopes.Count, "Disposing inner scope must leave the outer scope.");
            AssertEx.Equal(0, entries[2].Scopes.Count, "Disposing all scopes must clear context.");

            logger.LogStructured(LogLevel.Info, "null-properties", null);
            AssertEx.Equal(4, memory.Count, "Structured logging with null properties must still emit.");
            AssertEx.Equal(0, memory.GetEntries()[3].Properties.Count, "Null properties must yield empty dictionary.");
        }

        /// <summary>
        /// Validates the outputs
        /// </summary>
        /// <exception cref="InvalidOperationException">Static Logger.Exception must throw.</exception>
        private static void ValidateOutputs()
        {
            using (LoggerFactory factory = new LoggerFactory())
            {
                MemoryLogOutput inner = new MemoryLogOutput();
                AsyncLogOutput async = new AsyncLogOutput(inner);
                ILogger logger = factory.CreateLogger("Async");
                factory.AddOutput(async);
                logger.LogInfo("queued-1");
                logger.LogInfo("queued-2");
                AssertEx.Equal(0, inner.Count, "AsyncLogOutput must queue until flushed.");
                factory.Flush();
                AssertEx.Equal(2, inner.Count, "AsyncLogOutput.Flush must forward queued entries.");
                AssertEx.Contains(async.Name, "Async[", "Async output name mismatch.");
            }

            string tempDirectory = Path.Combine(Path.GetTempPath(), "alis-core-sample-log-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);
            try
            {
                string filePath = Path.Combine(tempDirectory, "core.log");
                using (LoggerFactory factory = new LoggerFactory())
                {
                    FileLogOutput file = new FileLogOutput(filePath, new CompactLogFormatter(), false);
                    factory.AddOutput(file);
                    factory.CreateLogger("File").LogWarning("file-entry");
                    factory.Flush();
                }

                string content = File.ReadAllText(filePath, Encoding.UTF8);
                AssertEx.Contains(content, "[W] file-entry", "FileLogOutput must write formatted entries.");
            }
            finally
            {
                if (Directory.Exists(tempDirectory))
                {
                    Directory.Delete(tempDirectory, true);
                }
            }

            TextWriter originalOut = Console.Out;
            StringWriter capture = new StringWriter();
            try
            {
                Console.SetOut(capture);
                using LoggerFactory factory = new LoggerFactory();
                factory.AddOutput(new ConsoleLogOutput(new CompactLogFormatter()));
                factory.CreateLogger("Console").LogError("console-entry");
                factory.Flush();
            }
            finally
            {
                Console.SetOut(originalOut);
            }

            AssertEx.Contains(capture.ToString(), "console-entry", "ConsoleLogOutput must write to Console.Out.");

            DebugLogOutput debug = new DebugLogOutput(new SimpleLogFormatter());
            AssertEx.NotNullOrEmpty(debug.Name, "DebugLogOutput name must not be empty.");
            debug.Write(new LogEntry(LogLevel.Debug, "debug-entry", "Debug"));
            debug.Flush();
            debug.Dispose();

            using LoggerFactory legacyFactory = new LoggerFactory();
            MemoryLogOutput legacyMemory = new MemoryLogOutput();
            legacyFactory.AddOutput(legacyMemory);
            Logger.SetDefaultLogger(legacyFactory.CreateLogger("Legacy"));
            try
            {
                Logger.Trace("legacy-trace");
                Logger.Debug("legacy-debug");
                Logger.Info("legacy-info");
                Logger.Log("legacy-log");
                Logger.Warning("legacy-warning");
                Logger.Error("legacy-error");
                AssertEx.Equal(6, legacyMemory.Count, "Static Logger facade must forward every severity.");
                Logger.Exception("legacy-throw");
                throw new InvalidOperationException("Static Logger.Exception must throw.");
            }
            catch (InvalidOperationException exception) when (exception.Message == "legacy-throw")
            {
                AssertEx.Equal(7, legacyMemory.Count, "Static Logger.Exception must log before throwing.");
            }
            finally
            {
                Logger.SetDefaultLogger(null);
            }
        }
    }
}
