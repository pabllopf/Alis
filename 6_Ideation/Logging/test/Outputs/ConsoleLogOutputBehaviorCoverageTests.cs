using System;
using System.IO;
using System.Text;
using Alis.Core.Aspect.Logging.Abstractions;
using Alis.Core.Aspect.Logging.Core;
using Alis.Core.Aspect.Logging.Outputs;
using Xunit;

namespace Alis.Core.Aspect.Logging.Test.Outputs
{
    /// <summary>
    ///     Covers console output formatting, color mapping and output restoration across all
    ///     log levels and repeated lifecycle calls.
    /// </summary>
    public class ConsoleLogOutputBehaviorCoverageTests
    {
        private sealed class PrefixFormatter : ILogFormatter
        {
            public string Name => "Prefix";

            public string Format(ILogEntry entry) => entry.Level + "|" + entry.Message;
        }

        /// <summary>
        ///     Verifies all levels and the unknown fallback write formatted lines and restore color.
        /// </summary>
        [Fact]
        public void Write_AllLevelsAndUnknown_RestoresConsoleColorAndWritesLines()
        {
            TextWriter originalOut = Console.Out;
            ConsoleColor originalColor = Console.ForegroundColor;
            using StringWriter writer = new StringWriter(new StringBuilder());
            Console.SetOut(writer);
            try
            {
                ConsoleColor before = Console.ForegroundColor;
                ConsoleLogOutput output = new ConsoleLogOutput(new PrefixFormatter());
                LogLevel[] levels =
                {
                    LogLevel.Trace, LogLevel.Debug, LogLevel.Info,
                    LogLevel.Warning, LogLevel.Error, LogLevel.Critical, (LogLevel) 99
                };

                foreach (LogLevel level in levels)
                {
                    output.Write(new LogEntry(level, "message-" + level, "Logger"));
                }

                output.Flush();
                output.Write(null);
                output.Dispose();
                output.Dispose();
                output.Write(new LogEntry(LogLevel.Info, "ignored-after-dispose", "Logger"));

                Assert.Equal(before, Console.ForegroundColor);
                string[] lines = writer.ToString().Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
                Assert.Equal(levels.Length, lines.Length);
                Assert.StartsWith("Trace|message-Trace", lines[0]);
                Assert.StartsWith("Critical|message-Critical", lines[5]);
                Assert.StartsWith("99|message-99", lines[6]);
            }
            finally
            {
                Console.SetOut(originalOut);
                Console.ForegroundColor = originalColor;
            }
        }

        /// <summary>
        ///     Verifies a null formatter result still writes an empty line without throwing.
        /// </summary>
        [Fact]
        public void Write_FormatterReturningNull_DoesNotThrow()
        {
            TextWriter originalOut = Console.Out;
            using StringWriter writer = new StringWriter(new StringBuilder());
            Console.SetOut(writer);
            try
            {
                ConsoleLogOutput output = new ConsoleLogOutput(new EmptyFormatter());
                Exception exception = Record.Exception(() =>
                    output.Write(new LogEntry(LogLevel.Info, "message", "Logger")));

                Assert.Null(exception);
            }
            finally
            {
                Console.SetOut(originalOut);
            }
        }

        private sealed class EmptyFormatter : ILogFormatter
        {
            public string Name => "Empty";

            public string Format(ILogEntry entry) => null;
        }
    }
}
