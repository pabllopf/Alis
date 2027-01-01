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
    ///     Covers custom formatting and color restoration of <see cref="ConsoleLogOutput" />.
    /// </summary>
    public class ConsoleLogOutputFormatterBoundaryCoverageTests
    {
        private sealed class BracketFormatter : ILogFormatter
        {
            public string Name => "Bracket";

            public string Format(ILogEntry entry) => "[" + entry.Level + "] " + entry.Message;
        }

        /// <summary>
        ///     Verifies a custom formatter writes the formatted line and restores console color.
        /// </summary>
        [Fact]
        public void ShouldWriteCustomFormattedLineAndRestoreColor()
        {
            TextWriter originalOut = Console.Out;
            ConsoleColor originalColor = Console.ForegroundColor;
            using StringWriter writer = new StringWriter(new StringBuilder());
            Console.SetOut(writer);
            try
            {
                ConsoleLogOutput output = new ConsoleLogOutput(new BracketFormatter());
                output.Write(new LogEntry(LogLevel.Warning, "custom warning", "Logger"));

                Assert.Contains("[Warning] custom warning", writer.ToString());
                Assert.Equal(originalColor, Console.ForegroundColor);
            }
            finally
            {
                Console.SetOut(originalOut);
                Console.ForegroundColor = originalColor;
            }
        }
    }
}
