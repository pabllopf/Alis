using System;
using System.Globalization;
using System.Text;
using Alis.Core.Graphic.Platforms;

namespace Alis.Core.Graphic.Backends
{
    /// <summary>Named graphics quality presets. Custom keeps user-edited values.</summary>
    public enum GraphicsQualityPreset
    {
        /// <summary>User-defined values.</summary>
        Custom,

        /// <summary>Fastest preset for integrated GPUs and software fallbacks.</summary>
        Low,

        /// <summary>Balanced preset for modest hardware.</summary>
        Medium,

        /// <summary>Default high quality preset.</summary>
        High,

        /// <summary>Maximum quality: supersampling and expanded culling margin.</summary>
        Ultra
    }

    /// <summary>Supersampling anti-aliasing factor applied to the scene render target.</summary>
    public enum GraphicsAntiAliasing
    {
        /// <summary>No supersampling.</summary>
        None,

        /// <summary>Render at 2x resolution per axis and downsample.</summary>
        Ssaa2x,

        /// <summary>Render at 4x resolution per axis and downsample.</summary>
        Ssaa4x
    }

    /// <summary>Requested native window mode.</summary>
    public enum GraphicsWindowMode
    {
        /// <summary>Resizable window at the configured resolution.</summary>
        Windowed,

        /// <summary>Fullscreen desktop/borderless presentation.</summary>
        BorderlessFullscreen,

        /// <summary>Exclusive fullscreen presentation when the platform supports it.</summary>
        ExclusiveFullscreen
    }

    /// <summary>
    ///     User-configurable 2D render options shared by the GL, software and editor renderers.
    ///     Invalid values are normalized instead of throwing so corrupted preferences never break startup.
    /// </summary>
    public sealed class GraphicsRenderOptions
    {
        /// <summary>Minimum supported render scale.</summary>
        public const float MinRenderScale = 0.25f;

        /// <summary>Maximum supported render scale.</summary>
        public const float MaxRenderScale = 2f;

        /// <summary>Minimum supported window width.</summary>
        public const int MinResolutionWidth = 320;

        /// <summary>Maximum supported window width.</summary>
        public const int MaxResolutionWidth = 7680;

        /// <summary>Minimum supported window height.</summary>
        public const int MinResolutionHeight = 240;

        /// <summary>Maximum supported window height.</summary>
        public const int MaxResolutionHeight = 4320;

        /// <summary>Gets or sets the selected quality preset.</summary>
        public GraphicsQualityPreset Quality { get; set; } = GraphicsQualityPreset.High;

        /// <summary>Gets or sets the internal render resolution scale (0.25..2.0).</summary>
        public float RenderScale { get; set; } = 1f;

        /// <summary>Gets or sets the anti-aliasing mode.</summary>
        public GraphicsAntiAliasing AntiAliasing { get; set; } = GraphicsAntiAliasing.None;

        /// <summary>Gets or sets the frame rate cap. Zero means uncapped.</summary>
        public int TargetFps { get; set; } = 60;

        /// <summary>Gets or sets whether vertical synchronization is requested.</summary>
        public bool VSync { get; set; } = true;

        /// <summary>Gets or sets the requested window mode.</summary>
        public GraphicsWindowMode WindowMode { get; set; } = GraphicsWindowMode.Windowed;

        /// <summary>Gets or sets the requested window width in logical pixels.</summary>
        public int ResolutionWidth { get; set; } = 1920;

        /// <summary>Gets or sets the requested window height in logical pixels.</summary>
        public int ResolutionHeight { get; set; } = 1080;

        /// <summary>Gets whether fullscreen is requested by the current window mode.</summary>
        public bool Fullscreen
        {
            get => WindowMode != GraphicsWindowMode.Windowed;
            set
            {
                if (value)
                {
                    if (WindowMode == GraphicsWindowMode.Windowed)
                    {
                        WindowMode = GraphicsWindowMode.BorderlessFullscreen;
                    }
                }
                else
                {
                    WindowMode = GraphicsWindowMode.Windowed;
                }
            }
        }

        /// <summary>Gets or sets the texture sampling filter used for newly uploaded textures.</summary>
        public GraphicsTextureFilter TextureFilter { get; set; } = GraphicsTextureFilter.Linear;

        /// <summary>Gets or sets whether objects outside the view bounds are culled.</summary>
        public bool FrustumCulling { get; set; } = true;

        /// <summary>Gets or sets the extra culling margin in pixels around the viewport.</summary>
        public int CullMarginPixels { get; set; } = 64;

        /// <summary>Gets or sets whether consecutive primitives sharing a texture are batched.</summary>
        public bool BatchDrawCalls { get; set; } = true;

        /// <summary>Gets or sets whether object positions are snapped to whole screen pixels.</summary>
        public bool PixelPerfect { get; set; }

        /// <summary>Gets or sets the linear brightness multiplier (0.25..2).</summary>
        public float Brightness { get; set; } = 1f;

        /// <summary>Gets or sets the contrast multiplier (0.25..2).</summary>
        public float Contrast { get; set; } = 1f;

        /// <summary>Gets or sets the saturation multiplier (0..2).</summary>
        public float Saturation { get; set; } = 1f;

        /// <summary>Gets or sets the gamma correction (0.25..2.5); 1 leaves colors unchanged.</summary>
        public float Gamma { get; set; } = 1f;

        /// <summary>Gets or sets the vignette strength (0..1).</summary>
        public float Vignette { get; set; }

        /// <summary>Gets whether any color-grading/post-processing option differs from identity.</summary>
        public bool HasPostProcessing =>
            Math.Abs(Brightness - 1f) > 0.0001f || Math.Abs(Contrast - 1f) > 0.0001f ||
            Math.Abs(Saturation - 1f) > 0.0001f || Math.Abs(Gamma - 1f) > 0.0001f || Vignette > 0.0001f;

        /// <summary>Gets the supersampling multiplier for the selected anti-aliasing mode.</summary>
        public int AntiAliasingFactor
        {
            get
            {
                switch (AntiAliasing)
                {
                    case GraphicsAntiAliasing.Ssaa2x:
                        return 2;
                    case GraphicsAntiAliasing.Ssaa4x:
                        return 4;
                    default:
                        return 1;
                }
            }
        }

        /// <summary>Creates options matching a named preset.</summary>
        public static GraphicsRenderOptions FromPreset(GraphicsQualityPreset preset)
        {
            GraphicsRenderOptions options = new GraphicsRenderOptions();
            options.ApplyPreset(preset);
            return options;
        }

        /// <summary>Applies a named quality preset while preserving display/frame-rate settings.</summary>
        public void ApplyPreset(GraphicsQualityPreset preset)
        {
            switch (preset)
            {
                case GraphicsQualityPreset.Low:
                    Quality = GraphicsQualityPreset.Low;
                    RenderScale = 0.75f;
                    AntiAliasing = GraphicsAntiAliasing.None;
                    TextureFilter = GraphicsTextureFilter.Nearest;
                    FrustumCulling = true;
                    CullMarginPixels = 32;
                    BatchDrawCalls = true;
                    PixelPerfect = false;
                    ResetColorGrading();
                    break;
                case GraphicsQualityPreset.Medium:
                    Quality = GraphicsQualityPreset.Medium;
                    RenderScale = 1f;
                    AntiAliasing = GraphicsAntiAliasing.None;
                    TextureFilter = GraphicsTextureFilter.Linear;
                    FrustumCulling = true;
                    CullMarginPixels = 48;
                    BatchDrawCalls = true;
                    PixelPerfect = false;
                    ResetColorGrading();
                    break;
                case GraphicsQualityPreset.Ultra:
                    Quality = GraphicsQualityPreset.Ultra;
                    RenderScale = 1f;
                    AntiAliasing = GraphicsAntiAliasing.Ssaa2x;
                    TextureFilter = GraphicsTextureFilter.Linear;
                    FrustumCulling = true;
                    CullMarginPixels = 96;
                    BatchDrawCalls = true;
                    PixelPerfect = false;
                    ResetColorGrading();
                    break;
                default:
                    Quality = preset == GraphicsQualityPreset.Custom
                        ? GraphicsQualityPreset.Custom
                        : GraphicsQualityPreset.High;
                    RenderScale = 1f;
                    AntiAliasing = GraphicsAntiAliasing.None;
                    TextureFilter = GraphicsTextureFilter.Linear;
                    FrustumCulling = true;
                    CullMarginPixels = 64;
                    BatchDrawCalls = true;
                    PixelPerfect = false;
                    ResetColorGrading();
                    break;
            }
        }

        /// <summary>Resets color grading/posts-processing to neutral identity values.</summary>
        public void ResetColorGrading()
        {
            Brightness = 1f;
            Contrast = 1f;
            Saturation = 1f;
            Gamma = 1f;
            Vignette = 0f;
        }

        /// <summary>Returns a deep copy of the options.</summary>
        public GraphicsRenderOptions Clone()
        {
            GraphicsRenderOptions copy = new GraphicsRenderOptions();
            copy.CopyFrom(this);
            return copy;
        }

        /// <summary>Copies every option from another instance into this one without allocating.</summary>
        public void CopyFrom(GraphicsRenderOptions source)
        {
            if (source == null)
            {
                return;
            }

            Quality = source.Quality;
            RenderScale = source.RenderScale;
            AntiAliasing = source.AntiAliasing;
            TargetFps = source.TargetFps;
            VSync = source.VSync;
            WindowMode = source.WindowMode;
            ResolutionWidth = source.ResolutionWidth;
            ResolutionHeight = source.ResolutionHeight;
            TextureFilter = source.TextureFilter;
            FrustumCulling = source.FrustumCulling;
            CullMarginPixels = source.CullMarginPixels;
            BatchDrawCalls = source.BatchDrawCalls;
            PixelPerfect = source.PixelPerfect;
            Brightness = source.Brightness;
            Contrast = source.Contrast;
            Saturation = source.Saturation;
            Gamma = source.Gamma;
            Vignette = source.Vignette;
        }

        /// <summary>Normalizes invalid/out-of-range values and returns true when anything changed.</summary>
        public bool Normalize()
        {
            bool changed = NormalizeEnumSettings();
            if (NormalizeFloatSetting(RenderScale, MinRenderScale, MaxRenderScale, 1f, out float renderScale))
            {
                RenderScale = renderScale;
                changed = true;
            }

            if (NormalizeFloatSetting(Brightness, 0.25f, 2f, 1f, out float brightness))
            {
                Brightness = brightness;
                changed = true;
            }

            if (NormalizeFloatSetting(Contrast, 0.25f, 2f, 1f, out float contrast))
            {
                Contrast = contrast;
                changed = true;
            }

            if (NormalizeFloatSetting(Saturation, 0f, 2f, 1f, out float saturation))
            {
                Saturation = saturation;
                changed = true;
            }

            if (NormalizeFloatSetting(Gamma, 0.25f, 2.5f, 1f, out float gamma))
            {
                Gamma = gamma;
                changed = true;
            }

            if (NormalizeFloatSetting(Vignette, 0f, 1f, 0f, out float vignette))
            {
                Vignette = vignette;
                changed = true;
            }

            if (NormalizeIntSetting(TargetFps, 0, 1000, out int targetFps))
            {
                TargetFps = targetFps;
                changed = true;
            }

            if (NormalizeIntSetting(ResolutionWidth, MinResolutionWidth, MaxResolutionWidth, out int width))
            {
                ResolutionWidth = width;
                changed = true;
            }

            if (NormalizeIntSetting(ResolutionHeight, MinResolutionHeight, MaxResolutionHeight, out int height))
            {
                ResolutionHeight = height;
                changed = true;
            }

            if (NormalizeIntSetting(CullMarginPixels, 0, 512, out int margin))
            {
                CullMarginPixels = margin;
                changed = true;
            }

            return changed;
        }

        /// <summary>Normalizes enum settings and returns whether any value changed.</summary>
        private bool NormalizeEnumSettings()
        {
            bool changed = false;
            if (!IsDefined(Quality))
            {
                Quality = GraphicsQualityPreset.High;
                changed = true;
            }

            if (!IsDefined(AntiAliasing))
            {
                AntiAliasing = GraphicsAntiAliasing.None;
                changed = true;
            }

            if (!IsDefined(WindowMode))
            {
                WindowMode = GraphicsWindowMode.Windowed;
                changed = true;
            }

            if (!IsDefined(TextureFilter))
            {
                TextureFilter = GraphicsTextureFilter.Linear;
                changed = true;
            }

            return changed;
        }

        /// <summary>Normalizes a float setting and reports whether assignment is required.</summary>
        private static bool NormalizeFloatSetting(float value, float min, float max, float fallback, out float normalized)
        {
            normalized = ClampFloatValue(value, min, max, fallback);
            return float.IsNaN(value) || float.IsInfinity(value) || normalized != value;
        }

        /// <summary>Normalizes an integer setting and reports whether assignment is required.</summary>
        private static bool NormalizeIntSetting(int value, int min, int max, out int normalized)
        {
            normalized = ClampIntValue(value, min, max);
            return normalized != value;
        }

        /// <summary>
        ///     Resolves the internal render target dimensions from the output size, render scale
        ///     and supersampling factor. Dimensions are clamped to the safe 1..4096 range.
        /// </summary>
        public void ResolveRenderSize(int width, int height, out int renderWidth, out int renderHeight)
        {
            float scale = ClampFloatValue(RenderScale, MinRenderScale, MaxRenderScale, 1f) * AntiAliasingFactor;
            int safeWidth = Math.Max(1, width);
            int safeHeight = Math.Max(1, height);
            renderWidth = ClampIntValue((int)Math.Round(safeWidth * scale), 1, 4096);
            renderHeight = ClampIntValue((int)Math.Round(safeHeight * scale), 1, 4096);
        }

        /// <summary>Returns a compact diagnostic summary of the active options.</summary>
        public string Describe()
        {
            StringBuilder builder = new StringBuilder(160);
            builder.Append(Quality)
                .Append(" scale=").Append(RenderScale.ToString("0.##", CultureInfo.InvariantCulture))
                .Append(" aa=").Append(AntiAliasing)
                .Append(" fps=").Append(TargetFps)
                .Append(" vsync=").Append(VSync ? "on" : "off")
                .Append(" window=").Append(WindowMode)
                .Append(" res=").Append(ResolutionWidth).Append('x').Append(ResolutionHeight)
                .Append(" filter=").Append(TextureFilter)
                .Append(" cull=").Append(FrustumCulling ? "on" : "off")
                .Append(" batch=").Append(BatchDrawCalls ? "on" : "off")
                .Append(" pixelPerfect=").Append(PixelPerfect ? "on" : "off")
                .Append(" post=").Append(HasPostProcessing ? "on" : "off");
            return builder.ToString();
        }

        /// <summary>
        /// Clamps the float value using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float ClampFloatValue(float value, float min, float max, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                value = fallback;
            }

            if (value < min)
            {
                return min;
            }

            if (value > max)
            {
                return max;
            }

            return value;
        }

        /// <summary>
        /// Clamps the int value using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The int</returns>
        private static int ClampIntValue(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }

        /// <summary>
        /// Ises the defined using the specified value
        /// </summary>
        /// <typeparam name="TEnum">The enum</typeparam>
        /// <param name="value">The value</param>
        /// <returns>The bool</returns>
        private static bool IsDefined<TEnum>(TEnum value) where TEnum : struct, Enum
        {
#if NET5_0_OR_GREATER
            return Enum.IsDefined(value);
#else
            return Enum.IsDefined(typeof(TEnum), value);
#endif
        }
    }

    /// <summary>Process-wide active graphics options with thread-safe snapshots.</summary>
    public static class GraphicsRenderConfiguration
    {
        /// <summary>
        /// The gate
        /// </summary>
        private static readonly object Gate = new object();
        /// <summary>
        /// The graphics render options
        /// </summary>
        private static GraphicsRenderOptions _current = new GraphicsRenderOptions();

        /// <summary>Raised after the active options change.</summary>
        public static event Action<GraphicsRenderOptions> Changed;

        /// <summary>Gets a normalized snapshot of the active options.</summary>
        public static GraphicsRenderOptions Current
        {
            get
            {
                lock (Gate)
                {
                    return _current.Clone();
                }
            }
        }

        /// <summary>Copies the active options into a caller-owned instance without allocating.</summary>
        public static void CopyCurrentTo(GraphicsRenderOptions destination)
        {
            if (destination == null)
            {
                return;
            }

            lock (Gate)
            {
                destination.CopyFrom(_current);
            }
        }

        /// <summary>Applies a normalized snapshot and updates the texture library filter when needed.</summary>
        public static void Apply(GraphicsRenderOptions options)
        {
            GraphicsRenderOptions next = (options ?? new GraphicsRenderOptions()).Clone();
            next.Normalize();
            lock (Gate)
            {
                _current = next;
            }

            TextureLibrary.SetFilter(next.TextureFilter);
            Changed?.Invoke(next.Clone());
        }

        /// <summary>Restores default high-quality options.</summary>
        public static void Reset() => Apply(new GraphicsRenderOptions());
    }

    /// <summary>Applies display-related graphics options to an initialized native platform safely.</summary>
    public static class GraphicsDisplaySettings
    {
        /// <summary>
        ///     Applies VSync, window mode and optionally resolution to a native platform.
        ///     Platform failures are reported through <paramref name="message" /> instead of throwing.
        /// </summary>
        public static bool Apply(INativePlatform platform, GraphicsRenderOptions options, bool applyWindowSize,
            out string message)
        {
            GraphicsRenderOptions effective = (options ?? new GraphicsRenderOptions()).Clone();
            effective.Normalize();
            message = string.Empty;
            if (platform == null)
            {
                message = "No active native platform.";
                return false;
            }

            try
            {
                StringBuilder applied = new StringBuilder();
                if (platform is ISwapIntervalPlatform swapInterval)
                {
                    swapInterval.SetSwapInterval(effective.VSync ? 1 : 0);
                    applied.Append("vsync=").Append(effective.VSync ? "on" : "off");
                }

                if (platform is IWindowModePlatform windowMode)
                {
                    windowMode.SetFullscreen(effective.Fullscreen);
                    if (applied.Length > 0)
                    {
                        applied.Append(", ");
                    }

                    applied.Append("window=").Append(effective.WindowMode);
                }

                if (applyWindowSize && !effective.Fullscreen)
                {
                    platform.SetSize(effective.ResolutionWidth, effective.ResolutionHeight);
                    if (applied.Length > 0)
                    {
                        applied.Append(", ");
                    }

                    applied.Append("size=").Append(effective.ResolutionWidth).Append('x').Append(effective.ResolutionHeight);
                }

                message = applied.Length > 0 ? applied.ToString() : "Platform did not expose optional display controls.";
                return true;
            }
            catch (Exception exception)
            {
                message = "Display settings could not be applied: " + exception.Message;
                return false;
            }
        }
    }
}
