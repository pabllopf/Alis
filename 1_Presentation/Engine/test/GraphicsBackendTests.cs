using System;
using System.IO;
using Alis.App.Engine.Editor;
using Alis.Core.Graphic.Backends;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Tests for optional graphics backend registration and preference resolution.
    /// </summary>
    public class GraphicsBackendTests
    {
        /// <summary>
        ///     Registering built-in modules makes the optional OpenGL backend available.
        /// </summary>
        [Fact]
        public void RegisterBackends_RegistersAvailableOpenGlModule()
        {
            GraphicsBackendSettings.RegisterBackends();
            IGraphicsBackend openGl = GraphicsBackendRegistry.Find("opengl");

            Assert.NotNull(openGl);
            Assert.Equal(GraphicsBackendKind.OpenGl, openGl.Kind);
            Assert.True(openGl.IsAvailable);
            Assert.True(openGl.Priority > 0);
            Assert.NotEmpty(GraphicsBackendRegistry.GetBackends());
        }

        /// <summary>
        ///     Preference resolution must fall back safely when the selected module is unavailable or missing.
        /// </summary>
        [Fact]
        public void Resolve_PreferredBackend_FallsBackWhenUnavailableOrMissing()
        {
            GraphicsBackendSettings.RegisterBackends();
            string previous = GraphicsBackendSettings.GetPreferredBackendId();
            try
            {
                GraphicsBackendSettings.SetPreferredBackendId("vulkan");
                IGraphicsBackend resolved = GraphicsBackendRegistry.Resolve("vulkan", out string reason);
                Assert.NotNull(resolved);
                Assert.True(resolved.IsAvailable);
                Assert.Contains("fallback", reason, StringComparison.OrdinalIgnoreCase);

                IGraphicsBackend missing = GraphicsBackendRegistry.Resolve("missing-backend", out string missingReason);
                Assert.NotNull(missing);
                Assert.True(missing.IsAvailable);
                Assert.Contains("not installed", missingReason, StringComparison.OrdinalIgnoreCase);
            }
            finally
            {
                GraphicsBackendSettings.SetPreferredBackendId(previous);
            }
        }


        /// <summary>
        ///     The optional FFmpeg decoder adapter must decode a sample video frame when ffmpeg is installed.
        /// </summary>
        [Fact]
        public void NativeVideoSource_DecodesFrame_WhenFfmpegModuleAvailable()
        {
            if (!File.Exists("/opt/homebrew/bin/ffmpeg"))
            {
                return;
            }

            string directory = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(directory) && !File.Exists(Path.Combine(directory, "alis.slnx")))
            {
                directory = Directory.GetParent(directory)?.FullName;
            }

            if (string.IsNullOrEmpty(directory))
            {
                return;
            }

            string videoPath = Path.Combine(directory, "1_Presentation", "Engine", "src", "Assets", "Video", "Engine_trailer.mp4");
            if (!File.Exists(videoPath))
            {
                return;
            }

            using NativeVideoSource source = new NativeVideoSource();
            Assert.True(source.Open(videoPath), source.Error);
            Assert.True(source.Width > 0);
            Assert.True(source.Height > 0);
            Assert.True(source.Load(0.0), source.Error);
            byte[] frame = source.ReadFrame();
            Assert.NotNull(frame);
            Assert.Equal(source.Width * source.Height * 3, frame.Length);
        }

        /// <summary>
        ///     Optional modules can be disabled at build time; the registry must never throw for unknown ids.
        /// </summary>
        [Fact]
        public void Registry_FindUnknown_ReturnsNull()
        {
            Assert.Null(GraphicsBackendRegistry.Find("does-not-exist"));
            Assert.Null(GraphicsBackendRegistry.Find(string.Empty));
        }
    }
}
