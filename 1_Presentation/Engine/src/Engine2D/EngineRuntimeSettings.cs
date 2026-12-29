using System;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Shortcut;
using Alis.Core.Audio;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Platforms;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Bridges persisted <see cref="ScenePreferences" /> with the process-wide diagnostics,
    ///     graphics and audio configuration services. This keeps generic modules independent from
    ///     the editor UI while allowing every host (Engine, Hub, CLI and tests) to apply settings.
    /// </summary>
    public static class EngineRuntimeSettings
    {
        /// <summary>Gets the persisted interface scale applied to editor and Hub layout.</summary>
        public static float UiScale { get; private set; } = 1f;

        /// <summary>Gets a snapshot of the active graphics options.</summary>
        public static GraphicsRenderOptions Graphics => GraphicsRenderConfiguration.Current;

        /// <summary>Gets a snapshot of the active audio options.</summary>
        public static AudioSettings Audio => AudioConfiguration.Current;

        /// <summary>Gets the target frame duration in seconds, or zero when uncapped.</summary>
        public static double TargetFrameTime
        {
            get
            {
                int fps = GraphicsRenderConfiguration.Current.TargetFps;
                return fps <= 0 ? 0.0 : 1.0 / fps;
            }
        }

        /// <summary>Gets a human-readable summary of the active runtime graphics/audio options.</summary>
        public static string Describe()
        {
            GraphicsRenderOptions graphics = Graphics;
            AudioSettings audio = Audio;
            return graphics.Describe() + " | audio master=" +
                   audio.MasterVolume.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) +
                   " voices=" + audio.MaxVoicesCount + " spatial=" + (audio.SpatialAudioEnabled ? "on" : "off");
        }

        /// <summary>Applies diagnostics, graphics and audio preferences to the active runtime configuration.</summary>
        public static void Apply(ScenePreferences preferences)
        {
            if (preferences == null)
            {
                return;
            }

            preferences.Normalize();
            UiScale = preferences.UiScale;
            EngineDiagnostics.ApplyPreferences(preferences);
            GraphicsRenderConfiguration.Apply(ToGraphicsOptions(preferences));
            AudioConfiguration.Apply(ToAudioSettings(preferences));
            EditorTheme.ApplyPreferences(preferences);
            CodeEditorView.ApplyPreferences(preferences);
            ShortcutManager.LoadOverrides(preferences.ShortcutOverridesJson);
        }

        /// <summary>Captures the active runtime configuration back into a preferences object.</summary>
        public static void Capture(ScenePreferences preferences)
        {
            if (preferences == null)
            {
                return;
            }

            EngineDiagnostics.CapturePreferences(preferences);
            preferences.ShortcutOverridesJson = ShortcutManager.SerializeOverrides();
            preferences.UiScale = UiScale;
            GraphicsRenderOptions graphics = GraphicsRenderConfiguration.Current;
            preferences.GraphicsQuality = graphics.Quality.ToString();
            preferences.RenderScale = graphics.RenderScale;
            preferences.AntiAliasing = graphics.AntiAliasing.ToString();
            preferences.TargetFps = graphics.TargetFps;
            preferences.VSync = graphics.VSync;
            preferences.WindowMode = graphics.WindowMode.ToString();
            preferences.Fullscreen = graphics.Fullscreen;
            preferences.ResolutionWidth = graphics.ResolutionWidth;
            preferences.ResolutionHeight = graphics.ResolutionHeight;
            preferences.TextureFilter = graphics.TextureFilter.ToString();
            preferences.FrustumCulling = graphics.FrustumCulling;
            preferences.CullMargin = graphics.CullMarginPixels;
            preferences.BatchDrawCalls = graphics.BatchDrawCalls;
            preferences.PixelPerfect = graphics.PixelPerfect;
            preferences.Brightness = graphics.Brightness;
            preferences.Contrast = graphics.Contrast;
            preferences.Saturation = graphics.Saturation;
            preferences.Gamma = graphics.Gamma;
            preferences.Vignette = graphics.Vignette;

            AudioSettings audio = AudioConfiguration.Current;
            preferences.MasterVolume = audio.MasterVolume;
            preferences.MusicVolume = audio.MusicVolume;
            preferences.AmbienceVolume = audio.AmbienceVolume;
            preferences.SfxVolume = audio.EffectsVolume;
            preferences.VoicesVolume = audio.VoicesVolume;
            preferences.MasterMuted = audio.MasterMuted;
            preferences.MusicMuted = audio.MusicMuted;
            preferences.AmbienceMuted = audio.AmbienceMuted;
            preferences.EffectsMuted = audio.EffectsMuted;
            preferences.VoicesMuted = audio.VoicesMuted;
            preferences.MaxAudioVoices = audio.MaxVoicesCount;
            preferences.SpatialAudioEnabled = audio.SpatialAudioEnabled;
        }

        /// <summary>
        ///     Normalizes desktop startup preferences to windowed mode so the app opens in a
        ///     normal window filling the available work area instead of persisted fullscreen.
        ///     Returns true when the preference values changed.
        /// </summary>
        public static bool NormalizeDesktopStartupWindowMode(ScenePreferences preferences, bool desktopHost)
        {
            if (!desktopHost || preferences == null)
            {
                return false;
            }

            bool changed = preferences.Fullscreen ||
                !string.Equals(preferences.WindowMode, "Windowed", StringComparison.OrdinalIgnoreCase);
            if (!changed)
            {
                return false;
            }

            preferences.Fullscreen = false;
            preferences.WindowMode = "Windowed";
            preferences.Normalize();
            return true;
        }

        /// <summary>Converts persisted preferences into normalized graphics options.</summary>
        public static GraphicsRenderOptions ToGraphicsOptions(ScenePreferences preferences)
        {
            preferences = preferences ?? new ScenePreferences();
            preferences.Normalize();
            GraphicsRenderOptions options = new GraphicsRenderOptions
            {
                RenderScale = preferences.RenderScale,
                TargetFps = preferences.TargetFps,
                VSync = preferences.VSync,
                ResolutionWidth = preferences.ResolutionWidth,
                ResolutionHeight = preferences.ResolutionHeight,
                FrustumCulling = preferences.FrustumCulling,
                CullMarginPixels = preferences.CullMargin,
                BatchDrawCalls = preferences.BatchDrawCalls,
                PixelPerfect = preferences.PixelPerfect,
                Brightness = preferences.Brightness,
                Contrast = preferences.Contrast,
                Saturation = preferences.Saturation,
                Gamma = preferences.Gamma,
                Vignette = preferences.Vignette
            };

            options.Quality = ParseEnum(preferences.GraphicsQuality, GraphicsQualityPreset.High);
            options.AntiAliasing = ParseEnum(preferences.AntiAliasing, GraphicsAntiAliasing.None);
            options.WindowMode = ParseEnum(preferences.WindowMode,
                preferences.Fullscreen ? GraphicsWindowMode.BorderlessFullscreen : GraphicsWindowMode.Windowed);
            options.TextureFilter = ParseEnum(preferences.TextureFilter, GraphicsTextureFilter.Linear);
            options.Normalize();
            return options;
        }

        /// <summary>Converts persisted preferences into normalized audio settings.</summary>
        public static AudioSettings ToAudioSettings(ScenePreferences preferences)
        {
            preferences = preferences ?? new ScenePreferences();
            preferences.Normalize();
            AudioSettings settings = new AudioSettings
            {
                MasterVolume = preferences.MasterVolume,
                MusicVolume = preferences.MusicVolume,
                AmbienceVolume = preferences.AmbienceVolume,
                EffectsVolume = preferences.SfxVolume,
                VoicesVolume = preferences.VoicesVolume,
                MasterMuted = preferences.MasterMuted,
                MusicMuted = preferences.MusicMuted,
                AmbienceMuted = preferences.AmbienceMuted,
                EffectsMuted = preferences.EffectsMuted,
                VoicesMuted = preferences.VoicesMuted,
                MaxVoicesCount = preferences.MaxAudioVoices,
                SpatialAudioEnabled = preferences.SpatialAudioEnabled
            };
            settings.Normalize();
            return settings;
        }

        /// <summary>
        ///     Applies the active display options to the current platform stored in
        ///     <see cref="GraphicsRuntime" />. Safe to call when no platform is active.
        /// </summary>
        public static bool ApplyDisplay(out string message)
        {
            return GraphicsDisplaySettings.Apply(GraphicsRuntime.Platform, GraphicsRenderConfiguration.Current, true,
                out message);
        }

        /// <summary>Applies display options to a specific platform safely.</summary>
        public static bool ApplyDisplay(INativePlatform platform, bool applyWindowSize, out string message)
        {
            return GraphicsDisplaySettings.Apply(platform, GraphicsRenderConfiguration.Current, applyWindowSize,
                out message);
        }

        /// <summary>Copies graphics options into persisted preference fields without touching diagnostics or audio.</summary>
        public static void CopyGraphicsOptions(GraphicsRenderOptions options, ScenePreferences preferences)
        {
            if (options == null || preferences == null)
            {
                return;
            }

            GraphicsRenderOptions source = options.Clone();
            source.Normalize();
            preferences.GraphicsQuality = source.Quality.ToString();
            preferences.RenderScale = source.RenderScale;
            preferences.AntiAliasing = source.AntiAliasing.ToString();
            preferences.TargetFps = source.TargetFps;
            preferences.VSync = source.VSync;
            preferences.WindowMode = source.WindowMode.ToString();
            preferences.Fullscreen = source.Fullscreen;
            preferences.ResolutionWidth = source.ResolutionWidth;
            preferences.ResolutionHeight = source.ResolutionHeight;
            preferences.TextureFilter = source.TextureFilter.ToString();
            preferences.FrustumCulling = source.FrustumCulling;
            preferences.CullMargin = source.CullMarginPixels;
            preferences.BatchDrawCalls = source.BatchDrawCalls;
            preferences.PixelPerfect = source.PixelPerfect;
            preferences.Brightness = source.Brightness;
            preferences.Contrast = source.Contrast;
            preferences.Saturation = source.Saturation;
            preferences.Gamma = source.Gamma;
            preferences.Vignette = source.Vignette;
        }

        /// <summary>Applies a named quality preset to persisted graphics fields without touching display/fps settings.</summary>
        public static void ApplyGraphicsPreset(ScenePreferences preferences, GraphicsQualityPreset preset)
        {
            if (preferences == null)
            {
                return;
            }

            preferences.Normalize();
            GraphicsRenderOptions options = GraphicsRenderOptions.FromPreset(preset);
            preferences.GraphicsQuality = options.Quality.ToString();
            preferences.RenderScale = options.RenderScale;
            preferences.AntiAliasing = options.AntiAliasing.ToString();
            preferences.TextureFilter = options.TextureFilter.ToString();
            preferences.FrustumCulling = options.FrustumCulling;
            preferences.CullMargin = options.CullMarginPixels;
            preferences.BatchDrawCalls = options.BatchDrawCalls;
            preferences.PixelPerfect = options.PixelPerfect;
            preferences.Brightness = options.Brightness;
            preferences.Contrast = options.Contrast;
            preferences.Saturation = options.Saturation;
            preferences.Gamma = options.Gamma;
            preferences.Vignette = options.Vignette;
        }

        /// <summary>Updates the active display options and forwards them to any active scene audio system.</summary>
        public static void ApplyAll(ScenePreferences preferences, SceneRuntime runtime, out string displayMessage)
        {
            Apply(preferences);
            displayMessage = string.Empty;
            if (GraphicsRuntime.Platform != null)
            {
                ApplyDisplay(out displayMessage);
            }

            if (runtime?.Audio != null)
            {
                runtime.Audio.ApplySettings(AudioConfiguration.Current);
            }
        }

        /// <summary>Resets active diagnostics, graphics and audio configuration to defaults.</summary>
        public static void ResetAll()
        {
            EngineDiagnostics.ResetForTests();
            GraphicsRenderConfiguration.Reset();
            AudioConfiguration.Reset();
            UiScale = 1f;
        }

        /// <summary>
        /// Parses the enum using the specified value
        /// </summary>
        /// <typeparam name="TEnum">The enum</typeparam>
        /// <param name="value">The value</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static TEnum ParseEnum<TEnum>(string value, TEnum fallback) where TEnum : struct, Enum
        {
            TEnum parsed;
            if (!string.IsNullOrWhiteSpace(value) && Enum.TryParse(value.Trim(), true, out parsed) &&
                Enum.IsDefined(parsed))
            {
                return parsed;
            }

            return fallback;
        }
    }
}
