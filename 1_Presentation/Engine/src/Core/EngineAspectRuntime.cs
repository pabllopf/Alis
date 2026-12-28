using System;
using System.Globalization;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Logging.Abstractions;
using Alis.Core.Aspect.Logging.Filters;
using Alis.Core.Aspect.Logging.Outputs;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Aspect.Memory;
using Alis.Core.Aspect.Time;
using Alis.Core.Graphic.Backends;

namespace Alis.App.Engine.Core
{
    /// <summary>
    ///     Fluent builder for <see cref="ScenePreferences" /> implemented with the
    ///     <see cref="IBuild{TOut}" /> contract from Alis.Core.Aspect.Fluent.
    /// </summary>
    public sealed class EnginePreferencesBuilder : IBuild<ScenePreferences>
    {
        /// <summary>
        /// The scene preferences
        /// </summary>
        private readonly ScenePreferences _preferences = new ScenePreferences();

        /// <summary>Sets the interface language code.</summary>
        /// <param name="languageCode">Language code such as en, es or fr.</param>
        /// <returns>This builder for fluent chaining.</returns>
        public EnginePreferencesBuilder WithLanguage(string languageCode)
        {
            _preferences.LanguageCode = string.IsNullOrWhiteSpace(languageCode)
                ? "en"
                : Loc.NormalizeLanguage(languageCode);
            return this;
        }

        /// <summary>Sets the graphics quality preset.</summary>
        /// <param name="quality">Quality preset name.</param>
        /// <returns>This builder for fluent chaining.</returns>
        public EnginePreferencesBuilder WithGraphicsQuality(GraphicsQualityPreset quality)
        {
            _preferences.GraphicsQuality = quality.ToString();
            return this;
        }

        /// <summary>Sets the window resolution.</summary>
        /// <param name="width">Width in pixels.</param>
        /// <param name="height">Height in pixels.</param>
        /// <returns>This builder for fluent chaining.</returns>
        public EnginePreferencesBuilder WithResolution(int width, int height)
        {
            _preferences.ResolutionWidth = width;
            _preferences.ResolutionHeight = height;
            return this;
        }

        /// <summary>Sets the target frame rate cap.</summary>
        /// <param name="fps">Target frames per second.</param>
        /// <returns>This builder for fluent chaining.</returns>
        public EnginePreferencesBuilder WithTargetFps(int fps)
        {
            _preferences.TargetFps = fps;
            return this;
        }

        /// <summary>Enables or disables vertical sync.</summary>
        /// <param name="enabled">True to enable VSync.</param>
        /// <returns>This builder for fluent chaining.</returns>
        public EnginePreferencesBuilder WithVSync(bool enabled)
        {
            _preferences.VSync = enabled;
            return this;
        }

        /// <summary>Sets the master audio volume.</summary>
        /// <param name="volume">Volume in [0, 1].</param>
        /// <returns>This builder for fluent chaining.</returns>
        public EnginePreferencesBuilder WithMasterVolume(float volume)
        {
            _preferences.MasterVolume = volume;
            return this;
        }

        /// <summary>Enables or disables spatial audio and voice limits.</summary>
        /// <param name="enabled">True to enable spatial audio.</param>
        /// <param name="maxVoices">Maximum simultaneous voices.</param>
        /// <returns>This builder for fluent chaining.</returns>
        public EnginePreferencesBuilder WithAudioMode(bool enabled, int maxVoices)
        {
            _preferences.SpatialAudioEnabled = enabled;
            _preferences.MaxAudioVoices = maxVoices;
            return this;
        }

        /// <summary>Builds a normalized preferences snapshot.</summary>
        /// <returns>Normalized <see cref="ScenePreferences" />.</returns>
        public ScenePreferences Build()
        {
            _preferences.Normalize();
            return _preferences;
        }
    }

    /// <summary>
    ///     Aggregates the Alis.Core.Aspect.* modules used by the Engine host: Time (Clock),
    ///     Logging (LoggerFactory/ILogger/MemoryLogOutput), Memory (AssetRegistry), Data
    ///     (Localization), Math (vectors), Fluent (IBuild builder) and the IAspectCore marker.
    /// </summary>
    public sealed class EngineAspectRuntime : IAspectCore, IDisposable
    {
        /// <summary>
        /// The logger factory
        /// </summary>
        private readonly LoggerFactory _loggerFactory;
        /// <summary>
        /// The memory logs
        /// </summary>
        private readonly MemoryLogOutput _memoryLogs;
        /// <summary>
        /// The design resolution
        /// </summary>
        private readonly Vector2F _designResolution;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>Initializes the Aspect runtime services used by the Engine host.</summary>
        public EngineAspectRuntime()
        {
            _memoryLogs = new MemoryLogOutput(256);
            _loggerFactory = new LoggerFactory();
            _loggerFactory.SetMinimumLevel(LogLevel.Info);
            _loggerFactory.AddFilter(new LogLevelFilter(LogLevel.Info));
            _loggerFactory.AddOutput(_memoryLogs);
            Logger = _loggerFactory.CreateLogger("Alis.App.Engine");
            SessionClock = Clock.Create();
            _designResolution = new Vector2F(1920f, 1080f);
        }

        /// <summary>Gets the running session clock from Alis.Core.Aspect.Time.</summary>
        public Clock SessionClock { get; }

        /// <summary>Gets the structured logger created by Alis.Core.Aspect.Logging.</summary>
        public ILogger Logger { get; }

        /// <summary>Gets the number of log entries retained in memory.</summary>
        public int MemoryLogCount => _memoryLogs.Count;

        /// <summary>Gets the elapsed session time in seconds from the Aspect clock.</summary>
        public double SessionSeconds => SessionClock.Elapsed.TotalSeconds;

        /// <summary>Gets the active interface language from Alis.Core.Aspect.Data.Localization.</summary>
        public string Language => Loc.CurrentLanguage;

        /// <summary>Gets the design resolution used to compute UI scaling.</summary>
        public Vector2F DesignResolution => _designResolution;

        /// <summary>Gets the number of embedded assets reported by Alis.Core.Aspect.Memory.</summary>
        public int EmbeddedAssetCount
        {
            get
            {
                try
                {
                    return AssetRegistry.GetResourceNames().Length;
                }
                catch
                {
                    return 0;
                }
            }
        }

        /// <summary>Builds a normalized default preferences snapshot through the Fluent builder.</summary>
        /// <returns>Default preferences.</returns>
        public ScenePreferences CreateDefaultPreferences()
        {
            return new EnginePreferencesBuilder()
                .WithLanguage("en")
                .WithGraphicsQuality(GraphicsQualityPreset.High)
                .WithResolution(1280, 720)
                .WithTargetFps(60)
                .WithVSync(true)
                .WithMasterVolume(1f)
                .WithAudioMode(true, 24)
                .Build();
        }

        /// <summary>Writes a message through the Alis.Core.Aspect.Logging logger.</summary>
        /// <param name="message">Message to record.</param>
        /// <param name="level">Severity level.</param>
        public void Record(string message, LogLevel level = LogLevel.Info)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            Logger.Log(level, message);
        }

        /// <summary>Describes the active Aspect module stack and its live counters.</summary>
        /// <returns>Single-line Aspect module summary.</returns>
        public string Describe()
        {
            return "aspect=[core,data,fluent,logging,math,memory,time]" +
                   " time=" + SessionSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s" +
                   " logs=" + MemoryLogCount +
                   " lang=" + Language +
                   " assets=" + EmbeddedAssetCount +
                   " design=" + _designResolution.X.ToString("0", CultureInfo.InvariantCulture) + "x" +
                   _designResolution.Y.ToString("0", CultureInfo.InvariantCulture) +
                   " preferences=fluent";
        }

        /// <summary>Disposes logger outputs owned by the Aspect runtime.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            SessionClock.Stop();
            _loggerFactory.Dispose();
        }
    }
}
