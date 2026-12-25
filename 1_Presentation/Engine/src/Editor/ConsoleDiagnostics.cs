using System;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Severity filter for the editor console / run output.
    /// </summary>
    public enum ConsoleFilter
    {
        All,
        Errors,
        Warnings,
        Info
    }

    /// <summary>
    ///     Line counts for the editor console output.
    /// </summary>
    public readonly struct ConsoleMetrics
    {
        public ConsoleMetrics(int total, int errors, int warnings, int info)
        {
            Total = total;
            Errors = errors;
            Warnings = warnings;
            Info = info;
        }

        public int Total { get; }
        public int Errors { get; }
        public int Warnings { get; }
        public int Info { get; }
    }
}
