using System;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Severity filter for the editor console / run output.
    /// </summary>
    public enum ConsoleFilter
    {
        /// <summary>
        /// The all console filter
        /// </summary>
        All,
        /// <summary>
        /// The errors console filter
        /// </summary>
        Errors,
        /// <summary>
        /// The warnings console filter
        /// </summary>
        Warnings,
        /// <summary>
        /// The info console filter
        /// </summary>
        Info
    }

    /// <summary>
    ///     Line counts for the editor console output.
    /// </summary>
    public readonly struct ConsoleMetrics
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ConsoleMetrics"/> class
        /// </summary>
        /// <param name="total">The total</param>
        /// <param name="errors">The errors</param>
        /// <param name="warnings">The warnings</param>
        /// <param name="info">The info</param>
        public ConsoleMetrics(int total, int errors, int warnings, int info)
        {
            Total = total;
            Errors = errors;
            Warnings = warnings;
            Info = info;
        }

        /// <summary>
        /// Gets the value of the total
        /// </summary>
        public int Total { get; }
        /// <summary>
        /// Gets the value of the errors
        /// </summary>
        public int Errors { get; }
        /// <summary>
        /// Gets the value of the warnings
        /// </summary>
        public int Warnings { get; }
        /// <summary>
        /// Gets the value of the info
        /// </summary>
        public int Info { get; }
    }
}
