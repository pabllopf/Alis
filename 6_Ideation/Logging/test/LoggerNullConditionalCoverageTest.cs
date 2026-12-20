// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:LoggerNullConditionalCoverageTest.cs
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

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using Alis.Core.Aspect.Logging.Abstractions;
using Xunit;

namespace Alis.Core.Aspect.Logging.Test
{
    /// <summary>
    ///     Tests that the static Logger tolerates a default logger being reset to
    ///     null concurrently while log methods are in flight. The null-conditional
    ///     guards in <see cref="Logger"/> exist to absorb this transient, so every
    ///     static log method must complete without throwing when the default
    ///     logger disappears between initialization and use.
    /// </summary>
    [Collection("LoggerStaticCollection")]
    public class LoggerNullConditionalCoverageTest
    {
        /// <summary>
        ///     The concurrent reset message
        /// </summary>
        private const string ConcurrentResetMessage = "concurrent-reset-message";

        /// <summary>
        ///     Tests that trace tolerates a concurrent reset of the default logger
        /// </summary>
        [Fact]
        public void Trace_WhenDefaultLoggerIsResetConcurrently_SkipsCallWithoutThrowing()
        {
            AssertSkipsNullLoggerAcrossConcurrentReset(
                message => Logger.Trace(message),
                recorder => recorder.TraceCount,
                "Trace");
        }

        /// <summary>
        ///     Tests that info tolerates a concurrent reset of the default logger
        /// </summary>
        [Fact]
        public void Info_WhenDefaultLoggerIsResetConcurrently_SkipsCallWithoutThrowing()
        {
            AssertSkipsNullLoggerAcrossConcurrentReset(
                message => Logger.Info(message),
                recorder => recorder.InfoCount,
                "Info");
        }

        /// <summary>
        ///     Tests that warning tolerates a concurrent reset of the default logger
        /// </summary>
        [Fact]
        public void Warning_WhenDefaultLoggerIsResetConcurrently_SkipsCallWithoutThrowing()
        {
            AssertSkipsNullLoggerAcrossConcurrentReset(
                message => Logger.Warning(message),
                recorder => recorder.WarningCount,
                "Warning");
        }

        /// <summary>
        ///     Tests that error tolerates a concurrent reset of the default logger
        /// </summary>
        [Fact]
        public void Error_WhenDefaultLoggerIsResetConcurrently_SkipsCallWithoutThrowing()
        {
            AssertSkipsNullLoggerAcrossConcurrentReset(
                message => Logger.Error(message),
                recorder => recorder.ErrorCount,
                "Error");
        }

        /// <summary>
        ///     Tests that debug tolerates a concurrent reset of the default logger
        /// </summary>
        [Fact]
        public void Debug_WhenDefaultLoggerIsResetConcurrently_SkipsCallWithoutThrowing()
        {
            AssertSkipsNullLoggerAcrossConcurrentReset(
                message => Logger.Debug(message),
                recorder => recorder.DebugCount,
                "Debug");
        }

        /// <summary>
        ///     Tests that exception tolerates a concurrent reset of the default logger and still throws
        /// </summary>
        [Fact]
        public void Exception_WhenDefaultLoggerIsResetConcurrently_SkipsCriticalAndStillThrows()
        {
            AssertSkipsNullLoggerAcrossConcurrentReset(
                message =>
                {
                    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Logger.Exception(message));
                    Assert.Equal(message, exception.Message);
                },
                recorder => recorder.CriticalCount,
                "Exception");
        }

        /// <summary>
        ///     Runs a logging method and a resetter concurrently until at least one invocation
        ///     observes a null default logger after initialization, then verifies that the
        ///     invocation was skipped without throwing while forwarded calls still succeed.
        /// </summary>
        /// <param name="logMethod">The logging method under test</param>
        /// <param name="forwardedSelector">Selects the recorder call count for the logging method</param>
        /// <param name="methodName">The logging method name for diagnostics</param>
        private static void AssertSkipsNullLoggerAcrossConcurrentReset(
            Action<string> logMethod,
            Func<RecordingLogger, int> forwardedSelector,
            string methodName)
        {
            RecordingLogger recorder = new RecordingLogger();
            Logger.SetDefaultLogger(recorder);

            TextWriter originalOut = Console.Out;
            CountingTextWriter countingWriter = new CountingTextWriter();
            Console.SetOut(countingWriter);

            int stop = 0;
            long attempts = 0;
            Exception failure = null;

            Thread resetter = new Thread(() =>
            {
                try
                {
                    while (Volatile.Read(ref stop) == 0)
                    {
                        Logger.SetDefaultLogger(null);
                        Logger.SetDefaultLogger(recorder);
                    }
                }
                catch (Exception exception)
                {
                    failure = exception;
                    Volatile.Write(ref stop, 1);
                }
            })
            {
                IsBackground = true
            };

            Thread caller = new Thread(() =>
            {
                try
                {
                    while (Volatile.Read(ref stop) == 0)
                    {
                        logMethod(ConcurrentResetMessage);
                        Interlocked.Increment(ref attempts);

                        long forwardedCalls = forwardedSelector(recorder);
                        long skippedCalls = Interlocked.Read(ref attempts) - forwardedCalls - countingWriter.LineCount;
                        if (forwardedCalls > 0 && skippedCalls > 0)
                        {
                            Volatile.Write(ref stop, 1);
                        }
                    }
                }
                catch (Exception exception)
                {
                    failure = exception;
                    Volatile.Write(ref stop, 1);
                }
            })
            {
                IsBackground = true
            };

            try
            {
                resetter.Start();
                caller.Start();

                bool callerFinished = caller.Join(TimeSpan.FromSeconds(10));
                Volatile.Write(ref stop, 1);
                bool resetterFinished = resetter.Join(TimeSpan.FromSeconds(10));

                Assert.True(callerFinished, methodName + " caller did not complete within the timeout.");
                Assert.True(resetterFinished, methodName + " resetter did not complete within the timeout.");
            }
            finally
            {
                Volatile.Write(ref stop, 1);
                Console.SetOut(originalOut);
                Logger.SetDefaultLogger(null);
            }

            Assert.Null(failure);

            long forwardedCalls = forwardedSelector(recorder);
            long skippedCalls = Interlocked.Read(ref attempts) - forwardedCalls - countingWriter.LineCount;

            Assert.True(forwardedCalls > 0, methodName + " should forward calls while the default logger is available.");
            Assert.True(skippedCalls > 0, methodName + " should skip calls when the default logger is reset to null.");
        }

        /// <summary>
        ///     Counts the lines written by the default console logger without emitting output.
        /// </summary>
        private sealed class CountingTextWriter : TextWriter
        {
            /// <summary>
            ///     The line count
            /// </summary>
            private long _lineCount;

            /// <summary>
            ///     Gets the value of the encoding
            /// </summary>
            public override Encoding Encoding => System.Text.Encoding.UTF8;

            /// <summary>
            ///     Gets the value of the line count
            /// </summary>
            public long LineCount => Interlocked.Read(ref _lineCount);

            /// <summary>
            ///     Counts a written line
            /// </summary>
            /// <param name="value">The value</param>
            public override void WriteLine(string value) => Interlocked.Increment(ref _lineCount);
        }

        /// <summary>
        ///     AOT-safe recording fake that counts every forwarded call.
        /// </summary>
        private sealed class RecordingLogger : ILogger
        {
            /// <summary>
            ///     The count
            /// </summary>
            private int _count;

            /// <summary>
            ///     The trace count
            /// </summary>
            private int _traceCount;

            /// <summary>
            ///     The debug count
            /// </summary>
            private int _debugCount;

            /// <summary>
            ///     The info count
            /// </summary>
            private int _infoCount;

            /// <summary>
            ///     The warning count
            /// </summary>
            private int _warningCount;

            /// <summary>
            ///     The error count
            /// </summary>
            private int _errorCount;

            /// <summary>
            ///     The critical count
            /// </summary>
            private int _criticalCount;

            /// <summary>
            ///     Gets the value of the name
            /// </summary>
            public string Name => "RecordingLogger";

            /// <summary>
            ///     Gets the value of the count
            /// </summary>
            public int Count => _count;

            /// <summary>
            ///     Gets the value of the trace count
            /// </summary>
            public int TraceCount => Volatile.Read(ref _traceCount);

            /// <summary>
            ///     Gets the value of the debug count
            /// </summary>
            public int DebugCount => Volatile.Read(ref _debugCount);

            /// <summary>
            ///     Gets the value of the info count
            /// </summary>
            public int InfoCount => Volatile.Read(ref _infoCount);

            /// <summary>
            ///     Gets the value of the warning count
            /// </summary>
            public int WarningCount => Volatile.Read(ref _warningCount);

            /// <summary>
            ///     Gets the value of the error count
            /// </summary>
            public int ErrorCount => Volatile.Read(ref _errorCount);

            /// <summary>
            ///     Gets the value of the critical count
            /// </summary>
            public int CriticalCount => Volatile.Read(ref _criticalCount);

            /// <summary>
            ///     Logs the trace using the specified message
            /// </summary>
            /// <param name="message">The message</param>
            public void LogTrace(string message) => Record(ref _traceCount);

            /// <summary>
            ///     Logs the debug using the specified message
            /// </summary>
            /// <param name="message">The message</param>
            public void LogDebug(string message) => Record(ref _debugCount);

            /// <summary>
            ///     Logs the info using the specified message
            /// </summary>
            /// <param name="message">The message</param>
            public void LogInfo(string message) => Record(ref _infoCount);

            /// <summary>
            ///     Logs the warning using the specified message
            /// </summary>
            /// <param name="message">The message</param>
            public void LogWarning(string message) => Record(ref _warningCount);

            /// <summary>
            ///     Logs the error using the specified message
            /// </summary>
            /// <param name="message">The message</param>
            public void LogError(string message) => Record(ref _errorCount);

            /// <summary>
            ///     Logs the error using the specified message
            /// </summary>
            /// <param name="message">The message</param>
            /// <param name="exception">The exception</param>
            public void LogError(string message, Exception exception) => Record(ref _errorCount);

            /// <summary>
            ///     Logs the critical using the specified message
            /// </summary>
            /// <param name="message">The message</param>
            public void LogCritical(string message) => Record(ref _criticalCount);

            /// <summary>
            ///     Logs the critical using the specified message
            /// </summary>
            /// <param name="message">The message</param>
            /// <param name="exception">The exception</param>
            public void LogCritical(string message, Exception exception) => Record(ref _criticalCount);

            /// <summary>
            ///     Logs the level
            /// </summary>
            /// <param name="level">The level</param>
            /// <param name="message">The message</param>
            public void Log(LogLevel level, string message) => Record();

            /// <summary>
            ///     Logs the level
            /// </summary>
            /// <param name="level">The level</param>
            /// <param name="message">The message</param>
            /// <param name="exception">The exception</param>
            public void Log(LogLevel level, string message, Exception exception) => Record();

            /// <summary>
            ///     Logs the structured using the specified level
            /// </summary>
            /// <param name="level">The level</param>
            /// <param name="message">The message</param>
            /// <param name="properties">The properties</param>
            public void LogStructured(LogLevel level, string message, IReadOnlyDictionary<string, object> properties) => Record();

            /// <summary>
            ///     Sets the correlation id using the specified correlation id
            /// </summary>
            /// <param name="correlationId">The correlation id</param>
            public void SetCorrelationId(string correlationId)
            {
            }

            /// <summary>
            ///     Gets the correlation id
            /// </summary>
            /// <returns>The string</returns>
            public string GetCorrelationId() => null;

            /// <summary>
            ///     Begins the scope using the specified scope
            /// </summary>
            /// <param name="scope">The scope</param>
            /// <returns>The disposable</returns>
            public IDisposable BeginScope(object scope) => null;

            /// <summary>
            ///     Ises the enabled using the specified level
            /// </summary>
            /// <param name="level">The level</param>
            /// <returns>The bool</returns>
            public bool IsEnabled(LogLevel level) => true;

            /// <summary>
            ///     Records this instance
            /// </summary>
            private void Record() => Interlocked.Increment(ref _count);

            /// <summary>
            ///     Records this instance for a specific log method
            /// </summary>
            /// <param name="counter">The counter for the log method</param>
            private void Record(ref int counter)
            {
                Interlocked.Increment(ref _count);
                Interlocked.Increment(ref counter);
            }
        }
    }
}
