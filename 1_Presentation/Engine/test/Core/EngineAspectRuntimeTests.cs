using System;
using System.IO;
using System.Reflection;
using Alis.App.Engine.Core;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Logging.Abstractions;
using Alis.Core.Graphic.Backends;
using Xunit;

namespace Alis.App.Engine.Test.Core
{
    /// <summary>Verifies the Engine host uses every Alis.Core.Aspect module.</summary>
    public class EngineAspectRuntimeTests
    {
        /// <summary>
        /// Tests that aspect runtime should use all alis aspect modules
        /// </summary>
        [Fact]
        public void AspectRuntime_ShouldUseAllAlisAspectModules()
        {
            using EngineAspectRuntime aspect = new EngineAspectRuntime();
            Assert.IsAssignableFrom<IAspectCore>(aspect);
            Assert.True(aspect.SessionClock.IsRunning);
            Assert.NotNull(aspect.Logger);
            Assert.Equal("en", aspect.Language);
            Assert.Equal(1920f, aspect.DesignResolution.X, 3);
            Assert.Equal(1080f, aspect.DesignResolution.Y, 3);
            Assert.True(aspect.EmbeddedAssetCount >= 0);

            ScenePreferences defaults = aspect.CreateDefaultPreferences();
            Assert.Equal("en", defaults.LanguageCode);
            Assert.Equal("High", defaults.GraphicsQuality);
            Assert.Equal(1280, defaults.ResolutionWidth);
            Assert.Equal(720, defaults.ResolutionHeight);
            Assert.Equal(60, defaults.TargetFps);
            Assert.True(defaults.VSync);
            Assert.Equal(1f, defaults.MasterVolume, 3);
            Assert.True(defaults.SpatialAudioEnabled);
            Assert.Equal(24, defaults.MaxAudioVoices);

            aspect.Record("aspect runtime test");
            Assert.True(aspect.MemoryLogCount > 0);
            string summary = aspect.Describe();
            Assert.Contains("aspect=[core,data,fluent,logging,math,memory,time]", summary);
            Assert.Contains("logs=", summary);
            Assert.Contains("lang=en", summary);
            Assert.Contains("assets=", summary);
            Assert.Contains("design=1920x1080", summary);
            Assert.Contains("preferences=fluent", summary);
        }

        /// <summary>
        /// Tests that fluent preferences builder should implement i build contract
        /// </summary>
        [Fact]
        public void FluentPreferencesBuilder_ShouldImplementIBuildContract()
        {
            IBuild<ScenePreferences> builder = new EnginePreferencesBuilder()
                .WithLanguage("es")
                .WithGraphicsQuality(GraphicsQualityPreset.Medium)
                .WithResolution(1600, 900)
                .WithTargetFps(120)
                .WithVSync(false)
                .WithMasterVolume(0.4f)
                .WithAudioMode(false, 8);
            ScenePreferences preferences = builder.Build();
            Assert.Equal("es", preferences.LanguageCode);
            Assert.Equal("Medium", preferences.GraphicsQuality);
            Assert.Equal(1600, preferences.ResolutionWidth);
            Assert.Equal(900, preferences.ResolutionHeight);
            Assert.Equal(120, preferences.TargetFps);
            Assert.False(preferences.VSync);
            Assert.Equal(0.4f, preferences.MasterVolume, 3);
            Assert.False(preferences.SpatialAudioEnabled);
            Assert.Equal(8, preferences.MaxAudioVoices);
        }

        /// <summary>
        /// Consoles the aspect command should report all aspect modules
        /// </summary>
        [NativeImGuiFact]
        public void ConsoleAspectCommand_ShouldReportAllAspectModules()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            TextWriter originalOut = Console.Out;
            ConsoleWindow window = new ConsoleWindow(spaceWork);
            try
            {
                window.ExecuteCommand("aspect");
                FieldInfo writerField = typeof(ConsoleWindow).GetField("stringWriter",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                StringWriter writer = (StringWriter)writerField?.GetValue(window);
                string output = writer != null ? writer.ToString() : string.Empty;
                Assert.Contains("aspect=[core,data,fluent,logging,math,memory,time]", output);
                Assert.Contains("time=", output);
                Assert.Contains("logs=", output);
                Assert.Contains("lang=", output);
                Assert.Contains("assets=", output);
                Assert.Contains("preferences=fluent", output);
            }
            finally
            {
                window.Dispose();
                Console.SetOut(originalOut);
            }
        }
    }
}
