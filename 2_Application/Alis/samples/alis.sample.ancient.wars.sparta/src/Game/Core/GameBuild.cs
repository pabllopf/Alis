//  --------------------------------------------------------------------------
//  File:GameBuild.cs
//  Alis Sample RTS - compile-time build profile and debug-only diagnostics
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Alis.Core.Aspect.Logging;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Core
{
    /// <summary>
    ///     Compile-time separation between development builds (all campaigns and content unlocked,
    ///     verbose diagnostic traces) and public release builds (normal progression, no debug
    ///     tracing). Debug-only code is removed by the compiler or marked <see cref="ConditionalAttribute" />.
    /// </summary>
    public static class GameBuild
    {
        /// <summary>Public display title used by the window, metadata and credits.</summary>
        public const string GameTitle = "Ancient Wars: Sparta";

#if DEBUG
        /// <summary>True for Debug configuration builds used to test without progression locks.</summary>
        public const bool IsDebug = true;
        /// <summary>True when missions, technologies and equipment start unlocked for testing.</summary>
        public const bool UnlockAllContent = true;
#else
        /// <summary>False for public Release configuration builds.</summary>
        public const bool IsDebug = false;
        /// <summary>False in Release builds so campaign progression stays intact.</summary>
        public const bool UnlockAllContent = false;
#endif

        /// <summary>Maximum number of recent trace lines retained for the in-game debug overlay.</summary>
        public const int RecentTraceCapacity = 12;

#if DEBUG
        private static readonly Queue<string> RecentTraces = new Queue<string>();

        /// <summary>Short label for the active build configuration.</summary>
        public static string ModeLabel => "DEBUG";

        /// <summary>Writes a diagnostic trace to the engine log and the recent overlay buffer (Debug only).</summary>
        /// <param name="message">Trace message.</param>
        [Conditional("DEBUG")]
        public static void Trace(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            Logger.Info("[ALIS-DEBUG] " + message);
            PushRecent(message);
        }

        /// <summary>Writes a warning-level diagnostic trace (Debug only).</summary>
        /// <param name="message">Trace message.</param>
        [Conditional("DEBUG")]
        public static void TraceWarning(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            Logger.Warning("[ALIS-DEBUG] " + message);
            PushRecent("WARN " + message);
        }

        /// <summary>Returns the most recent diagnostic traces joined for the F3 overlay.</summary>
        /// <param name="maxLines">Maximum number of recent lines.</param>
        /// <returns>Joined recent traces, or an empty string when none exist.</returns>
        public static string RecentTraceText(int maxLines)
        {
            if (maxLines <= 0 || RecentTraces.Count == 0)
            {
                return string.Empty;
            }

            string[] items = RecentTraces.ToArray();
            int start = System.Math.Max(0, items.Length - maxLines);
            StringBuilder builder = new StringBuilder();
            for (int i = start; i < items.Length; i++)
            {
                if (builder.Length > 0)
                {
                    builder.Append(" | ");
                }

                builder.Append(items[i]);
            }

            return builder.ToString();
        }

        /// <summary>Clears the recent trace buffer (used by tests and startup).</summary>
        public static void ClearRecentTraces()
        {
            RecentTraces.Clear();
        }

        private static void PushRecent(string message)
        {
            if (RecentTraces.Count >= RecentTraceCapacity)
            {
                RecentTraces.Dequeue();
            }

            RecentTraces.Enqueue(message);
        }
#else
        /// <summary>Short label for the active build configuration.</summary>
        public static string ModeLabel => "RELEASE";

        /// <summary>No-op in Release builds; calls are removed by the compiler.</summary>
        /// <param name="message">Ignored.</param>
        [Conditional("DEBUG")]
        public static void Trace(string message)
        {
        }

        /// <summary>No-op in Release builds; calls are removed by the compiler.</summary>
        /// <param name="message">Ignored.</param>
        [Conditional("DEBUG")]
        public static void TraceWarning(string message)
        {
        }

        /// <summary>Always empty in Release builds.</summary>
        /// <param name="maxLines">Ignored.</param>
        /// <returns>Empty string.</returns>
        public static string RecentTraceText(int maxLines)
        {
            return string.Empty;
        }

        /// <summary>No-op in Release builds.</summary>
        public static void ClearRecentTraces()
        {
        }
#endif
    }
}
