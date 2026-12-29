using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Alis.Core.Aspect.Logging.Abstractions;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Criticality used by engine validation guards.</summary>
    public enum EngineIssueSeverity
    {
        /// <summary>
        /// The trace engine issue severity
        /// </summary>
        Trace,
        /// <summary>
        /// The debug engine issue severity
        /// </summary>
        Debug,
        /// <summary>
        /// The info engine issue severity
        /// </summary>
        Info,
        /// <summary>
        /// The warning engine issue severity
        /// </summary>
        Warning,
        /// <summary>
        /// The error engine issue severity
        /// </summary>
        Error,
        /// <summary>
        /// The critical engine issue severity
        /// </summary>
        Critical,
        /// <summary>
        /// The fatal engine issue severity
        /// </summary>
        Fatal
    }

    /// <summary>Build configuration compiled into this binary.</summary>
    public enum EngineBuildKind
    {
        /// <summary>
        /// The debug engine build kind
        /// </summary>
        Debug,
        /// <summary>
        /// The release engine build kind
        /// </summary>
        Release
    }

    /// <summary>Exception thrown when a validation guard rejects a critical invariant.</summary>
    public sealed class EngineValidationException : Exception
    {
        /// <summary>Initializes a validation exception.</summary>
        public EngineValidationException(string code, string message, EngineIssueSeverity severity = EngineIssueSeverity.Critical,
            string context = null, Exception innerException = null)
            : base(FormatMessage(code, message, severity, context), innerException)
        {
            Code = code ?? string.Empty;
            Severity = severity;
            Context = context ?? string.Empty;
        }

        /// <summary>Gets the stable diagnostic code.</summary>
        public string Code { get; }

        /// <summary>Gets the criticality that triggered the exception.</summary>
        public EngineIssueSeverity Severity { get; }

        /// <summary>Gets the optional context (system/entity/file).</summary>
        public string Context { get; }

        /// <summary>
        /// Formats the message using the specified code
        /// </summary>
        /// <param name="code">The code</param>
        /// <param name="message">The message</param>
        /// <param name="severity">The severity</param>
        /// <param name="context">The context</param>
        /// <returns>The string</returns>
        private static string FormatMessage(string code, string message, EngineIssueSeverity severity, string context)
        {
            string prefix = "{ERROR} {critical} [" + (code ?? string.Empty) + "]";
            if (!string.IsNullOrEmpty(context))
            {
                prefix += " (" + context + ")";
            }

            return prefix + ": " + (message ?? string.Empty);
        }
    }

    /// <summary>One structured engine diagnostic entry.</summary>
    public sealed class EngineLogEntry
    {
        /// <summary>Gets or sets the monotonic sequence number.</summary>
        public long Sequence { get; set; }

        /// <summary>Gets or sets the UTC timestamp.</summary>
        public DateTime TimestampUtc { get; set; }

        /// <summary>Gets or sets the log level.</summary>
        public LogLevel Level { get; set; }

        /// <summary>Gets or sets the subsystem/category.</summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable diagnostic code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the human-readable message.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Gets or sets optional context (entity/object/file/tick).</summary>
        public string Context { get; set; } = string.Empty;

        /// <summary>Gets or sets the associated exception, if any.</summary>
        public Exception Exception { get; set; }

        /// <summary>Gets or sets the managed thread id.</summary>
        public int ThreadId { get; set; }
    }

    /// <summary>Runtime options controlling trace filtering, validation and log sinks.</summary>
    public sealed class EngineDiagnosticsOptions
    {
        /// <summary>Gets or sets the minimum enabled log level.</summary>
        public LogLevel TraceLevel { get; set; } = LogLevel.Info;

        /// <summary>Gets or sets whether debug-only invariant checks execute in Debug builds.</summary>
        public bool EnableDebugValidation { get; set; } = true;

        /// <summary>Gets or sets whether Debug builds throw on Error severity validation failures.</summary>
        public bool StrictValidation { get; set; } = true;

        /// <summary>Gets or sets whether logs are written to the console.</summary>
        public bool WriteToConsole { get; set; } = true;

        /// <summary>Gets or sets whether logs are appended to a file on desktop hosts.</summary>
        public bool WriteToFile { get; set; }

        /// <summary>Gets or sets the optional log file path; empty selects the user data default.</summary>
        public string LogFilePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the in-memory ring buffer capacity.</summary>
        public int BufferCapacity { get; set; } = 1024;

        /// <summary>Gets or sets whether the debug watermark is drawn by desktop hosts.</summary>
        public bool ShowDebugWatermark { get; set; } = true;

        /// <summary>Gets or sets an optional custom console sink (tests/tooling).</summary>
        public Action<string> ConsoleSink { get; set; }

        /// <summary>Creates a deep copy of the options.</summary>
        public EngineDiagnosticsOptions Clone() => new EngineDiagnosticsOptions
        {
            TraceLevel = TraceLevel,
            EnableDebugValidation = EnableDebugValidation,
            StrictValidation = StrictValidation,
            WriteToConsole = WriteToConsole,
            WriteToFile = WriteToFile,
            LogFilePath = LogFilePath,
            BufferCapacity = BufferCapacity,
            ShowDebugWatermark = ShowDebugWatermark,
            ConsoleSink = ConsoleSink
        };

        /// <summary>Normalizes invalid values and returns true when changed.</summary>
        public bool Normalize()
        {
            bool changed = false;
            if (BufferCapacity < 1)
            {
                BufferCapacity = 1;
                changed = true;
            }
            else if (BufferCapacity > 65536)
            {
                BufferCapacity = 65536;
                changed = true;
            }

            if (LogFilePath == null)
            {
                LogFilePath = string.Empty;
                changed = true;
            }

            if (TraceLevel != LogLevel.None && (int)TraceLevel > (int)LogLevel.Critical)
            {
                TraceLevel = LogLevel.Info;
                changed = true;
            }

            return changed;
        }
    }

    /// <summary>Snapshot of diagnostic counters.</summary>
    public sealed class EngineDiagnosticsStatistics
    {
        /// <summary>Gets or sets total stored/logged entries.</summary>
        public long TotalLogged { get; set; }

        /// <summary>Gets or sets entries suppressed by trace level.</summary>
        public long Suppressed { get; set; }

        /// <summary>Gets or sets entries dropped because the ring buffer was full.</summary>
        public long Dropped { get; set; }

        /// <summary>Gets or sets failed console/file sink writes.</summary>
        public long SinkFailures { get; set; }

        /// <summary>Gets or sets warning count.</summary>
        public long Warnings { get; set; }

        /// <summary>Gets or sets error count.</summary>
        public long Errors { get; set; }

        /// <summary>Gets or sets critical/fatal count.</summary>
        public long Criticals { get; set; }
    }

    /// <summary>
    ///     Central thread-safe diagnostics, trace-level filtering, ring buffer and console/file sinks.
    ///     All operations are exception-safe: sink errors are recorded without recursive logging.
    /// </summary>
    public static class EngineDiagnostics
    {
        /// <summary>
        /// The gate
        /// </summary>
        private static readonly object Gate = new object();
        /// <summary>
        /// The engine log entry
        /// </summary>
        private static readonly List<EngineLogEntry> Entries = new List<EngineLogEntry>();
        /// <summary>
        /// The engine diagnostics statistics
        /// </summary>
        private static readonly EngineDiagnosticsStatistics Statistics = new EngineDiagnosticsStatistics();
        /// <summary>
        /// The engine diagnostics options
        /// </summary>
        private static EngineDiagnosticsOptions _options = new EngineDiagnosticsOptions();
        /// <summary>
        /// The sequence
        /// </summary>
        private static long _sequence;
        /// <summary>
        /// The file writer
        /// </summary>
        private static StreamWriter _fileWriter;
        /// <summary>
        /// The empty
        /// </summary>
        private static string _fileWriterPath = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private static string _lastSinkError = string.Empty;

        /// <summary>Gets the active options snapshot.</summary>
        public static EngineDiagnosticsOptions Options
        {
            get
            {
                lock (Gate)
                {
                    return _options.Clone();
                }
            }
        }

        /// <summary>Gets the last sink failure message, or empty.</summary>
        public static string LastSinkError
        {
            get
            {
                lock (Gate)
                {
                    return _lastSinkError;
                }
            }
        }

        /// <summary>Configures options and closes any previously opened log file when the target changes.</summary>
        public static void Configure(EngineDiagnosticsOptions options)
        {
            EngineDiagnosticsOptions next = (options ?? new EngineDiagnosticsOptions()).Clone();
            next.Normalize();
            lock (Gate)
            {
                _options = next;
                CloseFileWriter();
            }
        }

        /// <summary>Restores default options and clears all buffered entries/counters.</summary>
        public static void ResetForTests()
        {
            lock (Gate)
            {
                CloseFileWriter();
                Entries.Clear();
                _sequence = 0;
                Statistics.TotalLogged = 0;
                Statistics.Suppressed = 0;
                Statistics.Dropped = 0;
                Statistics.SinkFailures = 0;
                Statistics.Warnings = 0;
                Statistics.Errors = 0;
                Statistics.Criticals = 0;
                _lastSinkError = string.Empty;
                _options = new EngineDiagnosticsOptions();
            }
        }

        /// <summary>Clears buffered entries and counters without changing options.</summary>
        public static void Clear()
        {
            lock (Gate)
            {
                Entries.Clear();
                Statistics.TotalLogged = 0;
                Statistics.Suppressed = 0;
                Statistics.Dropped = 0;
                Statistics.SinkFailures = 0;
                Statistics.Warnings = 0;
                Statistics.Errors = 0;
                Statistics.Criticals = 0;
            }
        }

        /// <summary>Updates the minimum enabled trace level.</summary>
        public static void SetMinimumLevel(LogLevel level)
        {
            lock (Gate)
            {
                _options.TraceLevel = level;
            }
        }

        /// <summary>Maps a trace-level name to <see cref="LogLevel" /> (accepts Off/None).</summary>
        public static bool TryParseLevel(string value, out LogLevel level)
        {
            level = LogLevel.Info;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string text = value.Trim();
            if (string.Equals(text, "Off", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(text, "None", StringComparison.OrdinalIgnoreCase))
            {
                level = LogLevel.None;
                return true;
            }

            return Enum.TryParse(text, true, out level);
        }

        /// <summary>Gets a display name for a log level.</summary>
        public static string LevelName(LogLevel level)
        {
            return level == LogLevel.None ? "Off" : level.ToString();
        }

        /// <summary>Returns whether a level would be logged with current options.</summary>
        public static bool IsEnabled(LogLevel level)
        {
            lock (Gate)
            {
                return level != LogLevel.None && _options.TraceLevel != LogLevel.None &&
                       (int)level >= (int)_options.TraceLevel;
            }
        }

        /// <summary>Logs a structured entry, filtering by trace level and writing configured sinks.</summary>
        public static void Log(LogLevel level, string category, string code, string message, Exception exception = null,
            string context = null)
        {
            if (level == LogLevel.None)
            {
                return;
            }

            string formatted;
            lock (Gate)
            {
                if (_options.TraceLevel == LogLevel.None || (int)level < (int)_options.TraceLevel)
                {
                    Statistics.Suppressed++;
                    return;
                }

                EngineLogEntry entry = new EngineLogEntry
                {
                    Sequence = ++_sequence,
                    TimestampUtc = DateTime.UtcNow,
                    Level = level,
                    Category = category ?? string.Empty,
                    Code = code ?? string.Empty,
                    Message = message ?? string.Empty,
                    Context = context ?? string.Empty,
                    Exception = exception,
                    ThreadId = Environment.CurrentManagedThreadId
                };
                Statistics.TotalLogged++;
                if (level == LogLevel.Warning) Statistics.Warnings++;
                else if (level == LogLevel.Error) Statistics.Errors++;
                else if (level == LogLevel.Critical) Statistics.Criticals++;

                if (_options.BufferCapacity > 0)
                {
                    if (Entries.Count >= _options.BufferCapacity)
                    {
                        Entries.RemoveAt(0);
                        Statistics.Dropped++;
                    }

                    Entries.Add(entry);
                }

                formatted = Format(entry);
                WriteSinksLocked(formatted);
            }
        }

        /// <summary>Logs a trace entry.</summary>
        public static void Trace(string category, string code, string message, string context = null) =>
            Log(LogLevel.Trace, category, code, message, null, context);

        /// <summary>Logs a debug entry.</summary>
        public static void Debug(string category, string code, string message, string context = null) =>
            Log(LogLevel.Debug, category, code, message, null, context);

        /// <summary>Logs an info entry.</summary>
        public static void Info(string category, string code, string message, string context = null) =>
            Log(LogLevel.Info, category, code, message, null, context);

        /// <summary>Logs a warning entry.</summary>
        public static void Warning(string category, string code, string message, string context = null) =>
            Log(LogLevel.Warning, category, code, message, null, context);

        /// <summary>Logs an error entry.</summary>
        public static void Error(string category, string code, string message, Exception exception = null,
            string context = null) => Log(LogLevel.Error, category, code, message, exception, context);

        /// <summary>Logs a critical entry.</summary>
        public static void Critical(string category, string code, string message, Exception exception = null,
            string context = null) => Log(LogLevel.Critical, category, code, message, exception, context);

        /// <summary>Returns a snapshot of buffered entries, optionally filtered.</summary>
        public static List<EngineLogEntry> GetEntries(LogLevel minimumLevel = LogLevel.Trace, string category = null)
        {
            lock (Gate)
            {
                List<EngineLogEntry> result = new List<EngineLogEntry>();
                for (int i = 0; i < Entries.Count; i++)
                {
                    EngineLogEntry entry = Entries[i];
                    if ((int)entry.Level < (int)minimumLevel)
                    {
                        continue;
                    }

                    if (!string.IsNullOrEmpty(category) &&
                        !string.Equals(entry.Category, category, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    result.Add(entry);
                }

                return result;
            }
        }

        /// <summary>Gets a copy of current counters.</summary>
        public static EngineDiagnosticsStatistics GetStatistics()
        {
            lock (Gate)
            {
                return new EngineDiagnosticsStatistics
                {
                    TotalLogged = Statistics.TotalLogged,
                    Suppressed = Statistics.Suppressed,
                    Dropped = Statistics.Dropped,
                    SinkFailures = Statistics.SinkFailures,
                    Warnings = Statistics.Warnings,
                    Errors = Statistics.Errors,
                    Criticals = Statistics.Criticals
                };
            }
        }

        /// <summary>Exports buffered entries as plain text for reports/console.</summary>
        public static string ExportText()
        {
            lock (Gate)
            {
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < Entries.Count; i++)
                {
                    builder.AppendLine(Format(Entries[i]));
                }

                return builder.ToString();
            }
        }

        /// <summary>Applies options persisted in <see cref="ScenePreferences" />.</summary>
        public static void ApplyPreferences(ScenePreferences preferences)
        {
            if (preferences == null)
            {
                return;
            }

            EngineDiagnosticsOptions options = Options;
            LogLevel level;
            if (TryParseLevel(preferences.TraceLevel, out level))
            {
                options.TraceLevel = level;
            }

            options.EnableDebugValidation = preferences.EnableDebugValidation;
            options.StrictValidation = preferences.StrictValidation;
            options.WriteToConsole = preferences.WriteLogsToConsole;
            options.WriteToFile = preferences.WriteLogsToFile;
            options.LogFilePath = preferences.LogFilePath ?? string.Empty;
            options.ShowDebugWatermark = preferences.ShowDebugWatermark;
            options.BufferCapacity = preferences.LogBufferCapacity;
            Configure(options);
        }

        /// <summary>Writes active diagnostic options into <see cref="ScenePreferences" />.</summary>
        public static void CapturePreferences(ScenePreferences preferences)
        {
            if (preferences == null)
            {
                return;
            }

            EngineDiagnosticsOptions options = Options;
            preferences.TraceLevel = LevelName(options.TraceLevel);
            preferences.EnableDebugValidation = options.EnableDebugValidation;
            preferences.StrictValidation = options.StrictValidation;
            preferences.WriteLogsToConsole = options.WriteToConsole;
            preferences.WriteLogsToFile = options.WriteToFile;
            preferences.LogFilePath = options.LogFilePath;
            preferences.ShowDebugWatermark = options.ShowDebugWatermark;
            preferences.LogBufferCapacity = options.BufferCapacity;
        }

        /// <summary>
        /// Writes the sinks locked using the specified formatted
        /// </summary>
        /// <param name="formatted">The formatted</param>
        private static void WriteSinksLocked(string formatted)
        {
            if (_options.WriteToConsole)
            {
                try
                {
                    if (_options.ConsoleSink != null)
                    {
                        _options.ConsoleSink(formatted);
                    }
                    else
                    {
                        Console.WriteLine(formatted);
                    }
                }
                catch (Exception exception)
                {
                    Statistics.SinkFailures++;
                    _lastSinkError = "console: " + exception.Message;
                }
            }

            if (_options.WriteToFile)
            {
                WriteFileLocked(formatted);
            }
        }

        /// <summary>
        /// Writes the file locked using the specified formatted
        /// </summary>
        /// <param name="formatted">The formatted</param>
        private static void WriteFileLocked(string formatted)
        {
            if (Engine2DPlatform.IsBrowser())
            {
                return;
            }

            try
            {
                string path = ResolveLogFilePath();
                if (_fileWriter == null || !string.Equals(_fileWriterPath, path, StringComparison.Ordinal))
                {
                    CloseFileWriter();
                    string directory = Path.GetDirectoryName(Path.GetFullPath(path));
                    Directory.CreateDirectory(directory);

                    _fileWriter = new StreamWriter(
                        new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read),
                        new UTF8Encoding(false))
                    {
                        AutoFlush = true
                    };
                    _fileWriterPath = path;
                }

                _fileWriter.WriteLine(formatted);
            }
            catch (Exception exception)
            {
                Statistics.SinkFailures++;
                _lastSinkError = "file: " + exception.Message;
                CloseFileWriter();
            }
        }

        /// <summary>
        /// Resolves the log file path
        /// </summary>
        /// <returns>The string</returns>
        private static string ResolveLogFilePath()
        {
            if (!string.IsNullOrWhiteSpace(_options.LogFilePath))
            {
                return _options.LogFilePath;
            }

            string baseDir = Engine2DPlatform.GetLocalApplicationData();
            if (string.IsNullOrWhiteSpace(baseDir))
            {
                baseDir = Path.GetTempPath();
            }

            return Path.Combine(Path.Combine(Path.Combine(baseDir, "Alis"), "Logs"), "engine.log");
        }

        /// <summary>
        /// Closes the file writer
        /// </summary>
        private static void CloseFileWriter()
        {
            if (_fileWriter != null)
            {
                try
                {
                    _fileWriter.Flush();
                    _fileWriter.Dispose();
                }
                catch
                {
                    // Ignore flush failures during close.
                }

                _fileWriter = null;
                _fileWriterPath = string.Empty;
            }
        }

        /// <summary>
        /// Formats the entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <returns>The string</returns>
        private static string Format(EngineLogEntry entry)
        {
            StringBuilder builder = new StringBuilder(128);
            builder.Append(entry.TimestampUtc.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));
            builder.Append(" [").Append(LevelName(entry.Level)).Append("]");
            if (!string.IsNullOrEmpty(entry.Category))
            {
                builder.Append(" [").Append(entry.Category).Append(']');
            }

            if (!string.IsNullOrEmpty(entry.Code))
            {
                builder.Append(" [").Append(entry.Code).Append(']');
            }

            if (!string.IsNullOrEmpty(entry.Context))
            {
                builder.Append(" (").Append(entry.Context).Append(')');
            }

            builder.Append(": ").Append(entry.Message);
            if (entry.Exception != null)
            {
                builder.Append(" | ").Append(EngineExceptionNames.GetTypeName(entry.Exception)).Append(": ")
                    .Append(entry.Exception.Message);
#if DEBUG
                if (!string.IsNullOrEmpty(entry.Exception.StackTrace))
                {
                    builder.Append(" | ").Append(entry.Exception.StackTrace);
                }
#endif
            }

            return builder.ToString();
        }
    }

    /// <summary>Compile-time build identity, debug banner and publish policy.</summary>
    public static class EngineBuildInfo
    {
        /// <summary>Gets the compiled build kind.</summary>
        public static EngineBuildKind Kind
        {
            get
            {
#if DEBUG
                return EngineBuildKind.Debug;
#else
                return EngineBuildKind.Release;
#endif
            }
        }

        /// <summary>Gets whether this binary is a debug build.</summary>
        public static bool IsDebugBuild => Kind == EngineBuildKind.Debug;

        /// <summary>Gets whether this binary is an optimized release build.</summary>
        public static bool IsReleaseBuild => Kind == EngineBuildKind.Release;

        /// <summary>Gets whether publishing/distributing this build is allowed.</summary>
        public static bool IsPublishAllowed => IsReleaseBuild;

        /// <summary>Gets the configuration name.</summary>
#if DEBUG
        public static string ConfigurationName => "Debug";
#else
        public static string ConfigurationName => "Release";
#endif

        /// <summary>Gets a visible warning label for debug builds.</summary>
#if DEBUG
        public static string DistributionLabel => "DEBUG BUILD - NOT FOR DISTRIBUTION";
#else
        public static string DistributionLabel => "Release Build";
#endif

        /// <summary>Gets the suffix appended to native window titles in debug builds.</summary>
#if DEBUG
        public static string WindowTitleSuffix => " [DEBUG BUILD - NOT FOR DISTRIBUTION]";
#else
        public static string WindowTitleSuffix => string.Empty;
#endif

        /// <summary>Returns a pure description for a build kind (used by tests and tooling).</summary>
        public static string DescribeBuild(bool debug) =>
            debug ? "Debug (DO NOT DISTRIBUTE)" : "Release";

        /// <summary>Decorates a window title with the debug build marker when applicable.</summary>
        public static string DecorateTitle(string title, bool debug)
        {
            string baseTitle = title ?? string.Empty;
            return debug ? baseTitle + " [DEBUG BUILD - NOT FOR DISTRIBUTION]" : baseTitle;
        }

        /// <summary>Decorates a window title using the compiled build kind.</summary>
        public static string DecorateTitle(string title) => DecorateTitle(title, IsDebugBuild);

        /// <summary>Throws when attempting to publish/distribute a debug build.</summary>
        public static void EnsurePublishAllowed()
        {
#if DEBUG
            throw new EngineValidationException("BUILD_DEBUG_PUBLISH_BLOCKED",
                "Debug builds cannot be published or distributed; use Release configuration.",
                EngineIssueSeverity.Critical, "build");
#endif
        }

        /// <summary>Logs the build banner at startup.</summary>
        public static void LogBanner()
        {
#if DEBUG
            EngineDiagnostics.Warning("Build", "BUILD_DEBUG", "DEBUG BUILD - NOT FOR DISTRIBUTION. "
                + "Debug validations are enabled; do not publish this binary.");
#else
            EngineDiagnostics.Info("Build", "BUILD_RELEASE", "Release build initialized.");
#endif
        }
    }

    /// <summary>
    ///     Central validation guard: critical/fatal failures always throw; recoverable errors fail-fast
    ///     in strict Debug builds and degrade to logged results in Release. Debug-only checks are
    ///     skipped entirely in Release builds.
    /// </summary>
    public static class EngineGuard
    {
        /// <summary>Checks a condition with the active compiled build policy.</summary>
        public static bool Check(bool condition, string code, string message,
            EngineIssueSeverity severity = EngineIssueSeverity.Error, string context = null, Exception exception = null)
        {
            return CheckMode(EngineBuildInfo.IsDebugBuild, condition, code, message, severity, context, exception);
        }

        /// <summary>Checks a condition with an explicit debug/release policy (tests/tooling).</summary>
        public static bool CheckMode(bool isDebugBuild, bool condition, string code, string message,
            EngineIssueSeverity severity = EngineIssueSeverity.Error, string context = null, Exception exception = null)
        {
            if (condition)
            {
                return true;
            }

            LogIssue(severity, code, message, context, exception);
            if (ShouldThrow(isDebugBuild, severity))
            {
                throw new EngineValidationException(code, message, severity, context, exception);
            }

            return false;
        }

        /// <summary>Runs a debug-only invariant; skipped in Release or when debug validations are disabled.</summary>
        public static bool CheckDebug(bool condition, string code, string message, string context = null)
        {
#if DEBUG
            if (!EngineDiagnostics.Options.EnableDebugValidation)
            {
                return true;
            }

            return CheckMode(true, condition, code, message, EngineIssueSeverity.Error, context);
#else
            return true;
#endif
        }

        /// <summary>Reports a diagnostic without throwing (unless severity is critical/fatal? No: logs only).</summary>
        public static void Report(EngineIssueSeverity severity, string code, string message, string context = null,
            Exception exception = null)
        {
            LogIssue(severity, code, message, context, exception);
        }

        /// <summary>Checks that a reference is not null.</summary>
        public static bool CheckNotNull(object value, string code, string context = null,
            EngineIssueSeverity severity = EngineIssueSeverity.Error)
        {
            return Check(value != null, code, "Required reference is null.", severity, context);
        }

        /// <summary>Returns the value or throws/logs according to the guard policy.</summary>
        public static T EnsureNotNull<T>(T value, string code, string context = null,
            EngineIssueSeverity severity = EngineIssueSeverity.Error) where T : class
        {
            Check(value != null, code, "Required reference is null.", severity, context);
            return value;
        }

        /// <summary>Checks that a scalar is finite (not NaN/infinity).</summary>
        public static bool CheckFinite(float value, string code, string name = "value", string context = null,
            EngineIssueSeverity severity = EngineIssueSeverity.Error)
        {
            return Check(!float.IsNaN(value) && !float.IsInfinity(value), code,
                name + " must be finite, got " + value.ToString(CultureInfo.InvariantCulture) + ".", severity, context);
        }

        /// <summary>Checks that a 2D vector is finite.</summary>
        public static bool CheckFinite(Alis.Core.Aspect.Math.Vector.Vector2F value, string code, string name = "vector",
            string context = null, EngineIssueSeverity severity = EngineIssueSeverity.Error)
        {
            return Check(!float.IsNaN(value.X) && !float.IsNaN(value.Y) && !float.IsInfinity(value.X) &&
                         !float.IsInfinity(value.Y), code, name + " must be finite.", severity, context);
        }

        /// <summary>Checks that a 4D vector is finite.</summary>
        public static bool CheckFinite(Alis.Core.Aspect.Math.Vector.Vector4F value, string code, string name = "vector",
            string context = null, EngineIssueSeverity severity = EngineIssueSeverity.Error)
        {
            return Check(!float.IsNaN(value.X) && !float.IsNaN(value.Y) && !float.IsNaN(value.Z) &&
                         !float.IsNaN(value.W) && !float.IsInfinity(value.X) && !float.IsInfinity(value.Y) &&
                         !float.IsInfinity(value.Z) && !float.IsInfinity(value.W), code,
                name + " must be finite.", severity, context);
        }

        /// <summary>Checks that a scalar is strictly positive.</summary>
        public static bool CheckPositive(float value, string code, string name = "value", string context = null,
            EngineIssueSeverity severity = EngineIssueSeverity.Error)
        {
            return CheckFinite(value, code, name, context, severity) && Check(value > 0f, code,
                name + " must be positive, got " + value.ToString(CultureInfo.InvariantCulture) + ".", severity, context);
        }

        /// <summary>Checks that an integer is positive.</summary>
        public static bool CheckPositive(int value, string code, string name = "value", string context = null,
            EngineIssueSeverity severity = EngineIssueSeverity.Error)
        {
            return Check(value > 0, code,
                name + " must be positive, got " + value.ToString(CultureInfo.InvariantCulture) + ".", severity, context);
        }

        /// <summary>Checks a float range.</summary>
        public static bool CheckRange(float value, float min, float max, string code, string name = "value",
            string context = null, EngineIssueSeverity severity = EngineIssueSeverity.Error)
        {
            return CheckFinite(value, code, name, context, severity) &&
                   Check(value >= min && value <= max, code,
                       name + " must be in [" + min.ToString(CultureInfo.InvariantCulture) + ", " +
                       max.ToString(CultureInfo.InvariantCulture) + "], got " +
                       value.ToString(CultureInfo.InvariantCulture) + ".", severity, context);
        }

        /// <summary>Checks an integer range.</summary>
        public static bool CheckRange(int value, int min, int max, string code, string name = "value",
            string context = null, EngineIssueSeverity severity = EngineIssueSeverity.Error)
        {
            return Check(value >= min && value <= max, code,
                name + " must be in [" + min.ToString(CultureInfo.InvariantCulture) + ", " +
                max.ToString(CultureInfo.InvariantCulture) + "], got " +
                value.ToString(CultureInfo.InvariantCulture) + ".", severity, context);
        }

        /// <summary>Checks a collection index.</summary>
        public static bool CheckIndex(int index, int count, string code, string context = null,
            EngineIssueSeverity severity = EngineIssueSeverity.Error)
        {
            return Check(index >= 0 && index < count, code,
                "Index " + index.ToString(CultureInfo.InvariantCulture) + " is outside [0, " +
                count.ToString(CultureInfo.InvariantCulture) + ").", severity, context);
        }

        /// <summary>Gets whether a severity throws under the supplied build profile and current options.</summary>
        public static bool ShouldThrow(bool isDebugBuild, EngineIssueSeverity severity)
        {
            if (severity == EngineIssueSeverity.Critical || severity == EngineIssueSeverity.Fatal)
            {
                return true;
            }

            return isDebugBuild && severity == EngineIssueSeverity.Error && EngineDiagnostics.Options.StrictValidation;
        }

        /// <summary>
        /// Logs the issue using the specified severity
        /// </summary>
        /// <param name="severity">The severity</param>
        /// <param name="code">The code</param>
        /// <param name="message">The message</param>
        /// <param name="context">The context</param>
        /// <param name="exception">The exception</param>
        private static void LogIssue(EngineIssueSeverity severity, string code, string message, string context,
            Exception exception)
        {
            LogLevel level = severity switch
            {
                EngineIssueSeverity.Trace => LogLevel.Trace,
                EngineIssueSeverity.Debug => LogLevel.Debug,
                EngineIssueSeverity.Info => LogLevel.Info,
                EngineIssueSeverity.Warning => LogLevel.Warning,
                EngineIssueSeverity.Error => LogLevel.Error,
                _ => LogLevel.Critical
            };
            EngineDiagnostics.Log(level, "Validation", code, message, exception, context);
        }
    }

    /// <summary>
    ///     AOT-safe mapping of exception instances to stable diagnostic type names without
    ///     using <see cref="Exception.GetType" /> metadata.
    /// </summary>
    internal static class EngineExceptionNames
    {
        /// <summary>Returns a stable diagnostic name for an exception instance.</summary>
        public static string GetTypeName(Exception exception)
        {
            if (exception == null)
            {
                return string.Empty;
            }

            switch (exception)
            {
                case EngineValidationException:
                    return nameof(EngineValidationException);
                case ObjectDisposedException:
                    return nameof(ObjectDisposedException);
                case TaskCanceledException:
                    return nameof(TaskCanceledException);
                case InvalidOperationException:
                    return nameof(InvalidOperationException);
                case ArgumentNullException:
                    return nameof(ArgumentNullException);
                case ArgumentOutOfRangeException:
                    return nameof(ArgumentOutOfRangeException);
                case ArgumentException:
                    return nameof(ArgumentException);
                case FileNotFoundException:
                    return nameof(FileNotFoundException);
                case DirectoryNotFoundException:
                    return nameof(DirectoryNotFoundException);
                case EndOfStreamException:
                    return nameof(EndOfStreamException);
                case IOException:
                    return nameof(IOException);
                case NullReferenceException:
                    return nameof(NullReferenceException);
                case PlatformNotSupportedException:
                    return nameof(PlatformNotSupportedException);
                case NotSupportedException:
                    return nameof(NotSupportedException);
                case NotImplementedException:
                    return nameof(NotImplementedException);
                case TimeoutException:
                    return nameof(TimeoutException);
                case InvalidCastException:
                    return nameof(InvalidCastException);
                case OperationCanceledException:
                    return nameof(OperationCanceledException);
                case FormatException:
                    return nameof(FormatException);
                case DivideByZeroException:
                    return nameof(DivideByZeroException);
                case OverflowException:
                    return nameof(OverflowException);
                case ArithmeticException:
                    return nameof(ArithmeticException);
                case IndexOutOfRangeException:
                    return nameof(IndexOutOfRangeException);
                case KeyNotFoundException:
                    return nameof(KeyNotFoundException);
                case UnauthorizedAccessException:
                    return nameof(UnauthorizedAccessException);
                case AggregateException:
                    return nameof(AggregateException);
                case OutOfMemoryException:
                    return nameof(OutOfMemoryException);
                case ApplicationException:
                    return nameof(ApplicationException);
                case SystemException:
                    return nameof(SystemException);
                default:
                    return "Exception";
            }
        }
    }
}
