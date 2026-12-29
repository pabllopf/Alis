using System;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for advanced graphics/audio options, persistence, runtime application and software rendering.</summary>
    public class GraphicsAudioConfigurationTests
    {
        /// <summary>
        ///     Desktop startup preferences normalize fullscreen modes to windowed while mobile/browser hosts are untouched.
        /// </summary>
        [Fact]
        public void NormalizeDesktopStartupWindowMode_ForcesWindowedOnDesktopOnly()
        {
            ScenePreferences desktop = new ScenePreferences
            {
                WindowMode = "BorderlessFullscreen",
                Fullscreen = true,
                ResolutionWidth = 1920,
                ResolutionHeight = 1080
            };
            Assert.True(EngineRuntimeSettings.NormalizeDesktopStartupWindowMode(desktop, true));
            Assert.False(desktop.Fullscreen);
            Assert.Equal("Windowed", desktop.WindowMode);
            Assert.Equal(1920, desktop.ResolutionWidth);
            Assert.False(EngineRuntimeSettings.NormalizeDesktopStartupWindowMode(desktop, true));

            ScenePreferences nonDesktop = new ScenePreferences
            {
                WindowMode = "BorderlessFullscreen",
                Fullscreen = true
            };
            Assert.False(EngineRuntimeSettings.NormalizeDesktopStartupWindowMode(nonDesktop, false));
            Assert.True(nonDesktop.Fullscreen);
            Assert.Equal("BorderlessFullscreen", nonDesktop.WindowMode);
            Assert.False(EngineRuntimeSettings.NormalizeDesktopStartupWindowMode(null, true));
        }

        /// <summary>
        /// Tests that graphics options normalize presets render size and summary
        /// </summary>
        [Fact]
        public void GraphicsOptions_NormalizePresetsRenderSizeAndSummary()
        {
            GraphicsRenderOptions options = new GraphicsRenderOptions
            {
                Quality = (GraphicsQualityPreset) 99,
                AntiAliasing = (GraphicsAntiAliasing) 77,
                WindowMode = (GraphicsWindowMode) 66,
                TextureFilter = (GraphicsTextureFilter) 55,
                RenderScale = float.NaN,
                TargetFps = -10,
                ResolutionWidth = 1,
                ResolutionHeight = 99999,
                CullMarginPixels = 9999,
                Brightness = float.NaN,
                Contrast = 9f,
                Saturation = -3f,
                Gamma = 0f,
                Vignette = 5f
            };
            Assert.True(options.Normalize());
            Assert.Equal(GraphicsQualityPreset.High, options.Quality);
            Assert.Equal(GraphicsAntiAliasing.None, options.AntiAliasing);
            Assert.Equal(GraphicsWindowMode.Windowed, options.WindowMode);
            Assert.Equal(GraphicsTextureFilter.Linear, options.TextureFilter);
            Assert.Equal(1f, options.RenderScale);
            Assert.Equal(0, options.TargetFps);
            Assert.Equal(320, options.ResolutionWidth);
            Assert.Equal(4320, options.ResolutionHeight);
            Assert.Equal(512, options.CullMarginPixels);
            Assert.Equal(1f, options.Brightness);
            Assert.Equal(2f, options.Contrast);
            Assert.Equal(0f, options.Saturation);
            Assert.Equal(0.25f, options.Gamma);
            Assert.Equal(1f, options.Vignette);
            Assert.True(options.HasPostProcessing);
            Assert.False(options.Normalize());

            options.Brightness = 1.2f;
            Assert.True(options.HasPostProcessing);
            options.ResetColorGrading();
            Assert.False(options.HasPostProcessing);

            GraphicsRenderOptions low = GraphicsRenderOptions.FromPreset(GraphicsQualityPreset.Low);
            Assert.Equal(GraphicsQualityPreset.Low, low.Quality);
            Assert.Equal(0.75f, low.RenderScale);
            Assert.Equal(GraphicsTextureFilter.Nearest, low.TextureFilter);
            Assert.Equal(32, low.CullMarginPixels);
            GraphicsRenderOptions ultra = GraphicsRenderOptions.FromPreset(GraphicsQualityPreset.Ultra);
            Assert.Equal(GraphicsAntiAliasing.Ssaa2x, ultra.AntiAliasing);
            Assert.Equal(2, ultra.AntiAliasingFactor);
            Assert.Equal(96, ultra.CullMarginPixels);

            options.TargetFps = 144;
            options.WindowMode = GraphicsWindowMode.ExclusiveFullscreen;
            options.ResolutionWidth = 2560;
            options.ApplyPreset(GraphicsQualityPreset.Low);
            Assert.Equal(144, options.TargetFps);
            Assert.Equal(GraphicsWindowMode.ExclusiveFullscreen, options.WindowMode);
            Assert.Equal(2560, options.ResolutionWidth);
            Assert.True(options.Fullscreen);
            options.Fullscreen = false;
            Assert.Equal(GraphicsWindowMode.Windowed, options.WindowMode);
            options.Fullscreen = true;
            Assert.Equal(GraphicsWindowMode.BorderlessFullscreen, options.WindowMode);

            GraphicsRenderOptions sizing = new GraphicsRenderOptions();
            sizing.ResolveRenderSize(640, 360, out int rw, out int rh);
            Assert.Equal(640, rw);
            Assert.Equal(360, rh);
            sizing.RenderScale = 0.5f;
            sizing.ResolveRenderSize(640, 360, out rw, out rh);
            Assert.Equal(320, rw);
            Assert.Equal(180, rh);
            sizing.RenderScale = 1f;
            sizing.AntiAliasing = GraphicsAntiAliasing.Ssaa2x;
            sizing.ResolveRenderSize(640, 360, out rw, out rh);
            Assert.Equal(1280, rw);
            Assert.Equal(720, rh);
            sizing.AntiAliasing = GraphicsAntiAliasing.Ssaa4x;
            sizing.ResolveRenderSize(7000, 4000, out rw, out rh);
            Assert.Equal(4096, rw);
            Assert.Equal(4096, rh);

            string summary = sizing.Describe();
            Assert.Contains("High", summary);
            Assert.Contains("cull=", summary);
            Assert.Contains("pixelPerfect=", summary);
            Assert.Contains("post=", summary);
            GraphicsRenderOptions clone = sizing.Clone();
            clone.TargetFps = 17;
            Assert.NotEqual(sizing.TargetFps, clone.TargetFps);
        }

        /// <summary>
        /// Tests that graphics configuration applies normalized snapshots and notifies
        /// </summary>
        [Fact]
        public void GraphicsConfiguration_AppliesNormalizedSnapshotsAndNotifies()
        {
            GraphicsRenderOptions previous = GraphicsRenderConfiguration.Current;
            int notifications = 0;
            Action<GraphicsRenderOptions> handler = _ => notifications++;
            GraphicsRenderConfiguration.Changed += handler;
            try
            {
                GraphicsRenderOptions options = new GraphicsRenderOptions
                {
                    RenderScale = 4f,
                    TextureFilter = GraphicsTextureFilter.Nearest,
                    TargetFps = 144
                };
                GraphicsRenderConfiguration.Apply(options);
                options.TargetFps = 10;
                Assert.Equal(144, GraphicsRenderConfiguration.Current.TargetFps);
                GraphicsRenderOptions snapshot = GraphicsRenderConfiguration.Current;
                snapshot.TargetFps = 33;
                Assert.Equal(144, GraphicsRenderConfiguration.Current.TargetFps);
                Assert.Equal(GraphicsRenderOptions.MaxRenderScale, GraphicsRenderConfiguration.Current.RenderScale);
                Assert.Equal(GraphicsTextureFilter.Nearest, GraphicsRenderConfiguration.Current.TextureFilter);
                Assert.True(notifications >= 1);

                GraphicsRenderOptions destination = new GraphicsRenderOptions();
                GraphicsRenderConfiguration.CopyCurrentTo(destination);
                Assert.Equal(144, destination.TargetFps);
                Assert.Equal(GraphicsTextureFilter.Nearest, destination.TextureFilter);
                GraphicsRenderConfiguration.CopyCurrentTo(null);
                destination.CopyFrom(null);
                Assert.Equal(144, destination.TargetFps);
                destination.CopyFrom(options);
                Assert.Equal(10, destination.TargetFps);

                GraphicsRenderConfiguration.Apply(null);
                Assert.Equal(60, GraphicsRenderConfiguration.Current.TargetFps);
                Assert.Equal(GraphicsTextureFilter.Linear, GraphicsRenderConfiguration.Current.TextureFilter);
            }
            finally
            {
                GraphicsRenderConfiguration.Changed -= handler;
                GraphicsRenderConfiguration.Apply(previous);
            }
        }

        /// <summary>
        /// Tests that preferences round trip graphics and audio settings and preserve migration
        /// </summary>
        [Fact]
        public void Preferences_RoundTripGraphicsAndAudioSettingsAndPreserveMigration()
        {
            EngineRuntimeSettings.ResetAll();
            try
            {
                ScenePreferences preferences = new ScenePreferences
                {
                    MasterVolume = 0.7f,
                    MusicVolume = 0.6f,
                    AmbienceVolume = 0.5f,
                    SfxVolume = 0.4f,
                    VoicesVolume = 0.3f,
                    MasterMuted = true,
                    MusicMuted = true,
                    AmbienceMuted = true,
                    EffectsMuted = true,
                    VoicesMuted = true,
                    MaxAudioVoices = 32,
                    SpatialAudioEnabled = false,
                    GraphicsQuality = "Custom",
                    RenderScale = 0.75f,
                    AntiAliasing = "Ssaa2x",
                    TargetFps = 120,
                    WindowMode = "ExclusiveFullscreen",
                    Fullscreen = true,
                    ResolutionWidth = 2560,
                    ResolutionHeight = 1440,
                    TextureFilter = "Nearest",
                    FrustumCulling = false,
                    CullMargin = 48,
                    BatchDrawCalls = false,
                    PixelPerfect = true,
                    Brightness = 1.1f,
                    Contrast = 1.2f,
                    Saturation = 0.9f,
                    Gamma = 1.05f,
                    Vignette = 0.25f
                };
                Assert.False(preferences.Normalize());
                string json = ScenePreferencesCodec.Serialize(preferences);
                Assert.True(ScenePreferencesCodec.TryDeserialize(json, out ScenePreferences loaded, out string error), error);
                Assert.Equal(ScenePreferencesCodec.Serialize(preferences), ScenePreferencesCodec.Serialize(loaded));
                Assert.Equal(0.7f, loaded.MasterVolume);
                Assert.Equal(0.5f, loaded.AmbienceVolume);
                Assert.Equal(0.3f, loaded.VoicesVolume);
                Assert.True(loaded.MasterMuted && loaded.MusicMuted && loaded.AmbienceMuted && loaded.EffectsMuted && loaded.VoicesMuted);
                Assert.Equal(32, loaded.MaxAudioVoices);
                Assert.False(loaded.SpatialAudioEnabled);
                Assert.Equal("Custom", loaded.GraphicsQuality);
                Assert.Equal("Ssaa2x", loaded.AntiAliasing);
                Assert.Equal(120, loaded.TargetFps);
                Assert.Equal("ExclusiveFullscreen", loaded.WindowMode);
                Assert.True(loaded.Fullscreen);
                Assert.Equal(2560, loaded.ResolutionWidth);
                Assert.Equal(1440, loaded.ResolutionHeight);
                Assert.Equal("Nearest", loaded.TextureFilter);
                Assert.False(loaded.FrustumCulling);
                Assert.Equal(48, loaded.CullMargin);
                Assert.False(loaded.BatchDrawCalls);
                Assert.True(loaded.PixelPerfect);
                Assert.Equal(1.1f, loaded.Brightness);
                Assert.Equal(0.25f, loaded.Vignette);

                EngineRuntimeSettings.Apply(loaded);
                GraphicsRenderOptions graphics = EngineRuntimeSettings.Graphics;
                Assert.Equal(GraphicsQualityPreset.Custom, graphics.Quality);
                Assert.Equal(GraphicsAntiAliasing.Ssaa2x, graphics.AntiAliasing);
                Assert.Equal(GraphicsWindowMode.ExclusiveFullscreen, graphics.WindowMode);
                Assert.Equal(GraphicsTextureFilter.Nearest, graphics.TextureFilter);
                Assert.Equal(0.75f, graphics.RenderScale);
                Assert.Equal(120, graphics.TargetFps);
                Assert.Equal(1.0 / 120.0, EngineRuntimeSettings.TargetFrameTime, 6);
                Assert.False(graphics.FrustumCulling);
                Assert.False(graphics.BatchDrawCalls);
                Assert.True(graphics.PixelPerfect);
                AudioSettings audio = EngineRuntimeSettings.Audio;
                Assert.Equal(0.5f, audio.AmbienceVolume);
                Assert.Equal(0.4f, audio.EffectsVolume);
                Assert.Equal(0.3f, audio.VoicesVolume);
                Assert.True(audio.MasterMuted);
                Assert.Equal(32, audio.MaxVoicesCount);
                Assert.False(audio.SpatialAudioEnabled);

                ScenePreferences captured = new ScenePreferences();
                EngineRuntimeSettings.Capture(captured);
                Assert.Equal(0.5f, captured.AmbienceVolume);
                Assert.Equal(0.4f, captured.SfxVolume);
                Assert.Equal(0.3f, captured.VoicesVolume);
                Assert.True(captured.MasterMuted && captured.VoicesMuted);
                Assert.Equal(GraphicsAntiAliasing.Ssaa2x.ToString(), captured.AntiAliasing);
                Assert.Equal("ExclusiveFullscreen", captured.WindowMode);
                Assert.Equal(0.25f, captured.Vignette);

                EngineRuntimeSettings.ApplyGraphicsPreset(captured, GraphicsQualityPreset.Medium);
                Assert.Equal("Medium", captured.GraphicsQuality);
                Assert.Equal(48, captured.CullMargin);
                Assert.Equal(120, captured.TargetFps);
                Assert.Equal(2560, captured.ResolutionWidth);
                Assert.Equal("ExclusiveFullscreen", captured.WindowMode);

                captured.ResetAudio();
                Assert.Equal(1f, captured.MasterVolume);
                Assert.Equal(0.8f, captured.AmbienceVolume);
                Assert.False(captured.MasterMuted);
                Assert.Equal(24, captured.MaxAudioVoices);
                Assert.True(captured.SpatialAudioEnabled);
                captured.ResetVideo();
                Assert.Equal("High", captured.GraphicsQuality);
                Assert.Equal("Windowed", captured.WindowMode);
                Assert.Equal(1920, captured.ResolutionWidth);
                Assert.Equal(60, captured.TargetFps);

                // Legacy preference files with only Fullscreen map cleanly to the new window mode.
                Assert.True(ScenePreferencesCodec.TryDeserialize(
                    "{\"SchemaVersion\":1,\"Fullscreen\":true,\"GraphicsQuality\":\"Low\"}", out ScenePreferences legacy,
                    out error), error);
                Assert.Equal("BorderlessFullscreen", legacy.WindowMode);
                Assert.True(legacy.Fullscreen);
                Assert.Equal("Low", legacy.GraphicsQuality);
                Assert.Equal(1920, legacy.ResolutionWidth);
                Assert.Equal(60, legacy.TargetFps);
            }
            finally
            {
                EngineRuntimeSettings.ResetAll();
            }
        }

        /// <summary>
        /// Tests that software renderer respects culling anti aliasing and color grading
        /// </summary>
        [Fact]
        public void SoftwareRenderer_RespectsCullingAntiAliasingAndColorGrading()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Options",
                WorldSize = new Vector2F(100f, 100f),
                BackgroundColor = new Vector4F(1f, 1f, 1f, 1f)
            };
            scene.Objects.Add(new SceneObject
            {
                Id = 1, Name = "Near", Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(50f, 50f), Size = new Vector2F(40f, 40f),
                Color = new Vector4F(1f, 0f, 0f, 1f)
            });
            scene.Objects.Add(new SceneObject
            {
                Id = 2, Name = "Far", Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(400f, 400f), Size = new Vector2F(10f, 10f),
                Color = new Vector4F(0f, 0f, 1f, 1f)
            });
            SceneView view = new SceneView
            {
                Origin = new Vector2F(0f, 0f), Size = new Vector2F(100f, 100f),
                Center = new Vector2F(50f, 50f), Zoom = 1f
            };

            GraphicsRenderOptions culled = new GraphicsRenderOptions();
            SoftwareFramebuffer normal = SoftwareSceneRenderer.Render(scene, view, 100, 100, null, culled);
            Assert.Equal(1, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(1, SoftwareSceneRenderer.LastCulledObjects);
            Assert.Equal(1, SoftwareSceneRenderer.LastAntiAliasingFactor);
            Assert.Equal(new Rgba32(255, 0, 0, 255), normal.GetPixel(50, 50));

            GraphicsRenderOptions noCull = culled.Clone();
            noCull.FrustumCulling = false;
            SoftwareSceneRenderer.Render(scene, view, 100, 100, null, noCull);
            Assert.Equal(2, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(0, SoftwareSceneRenderer.LastCulledObjects);

            GraphicsRenderOptions bright = culled.Clone();
            bright.Brightness = 0.5f;
            SoftwareFramebuffer darkened = SoftwareSceneRenderer.Render(scene, view, 100, 100, null, bright);
            Rgba32 red = darkened.GetPixel(50, 50);
            Assert.InRange(red.R, 126, 129);
            Assert.Equal(0, red.G);
            Assert.Equal(255, red.A);

            GraphicsRenderOptions ssaa = culled.Clone();
            ssaa.AntiAliasing = GraphicsAntiAliasing.Ssaa2x;
            SoftwareFramebuffer smooth = SoftwareSceneRenderer.Render(scene, view, 100, 100, null, ssaa);
            Assert.Equal(2, SoftwareSceneRenderer.LastAntiAliasingFactor);
            Assert.Equal(100, smooth.Width);
            Assert.Equal(100, smooth.Height);
            Assert.Equal(new Rgba32(255, 0, 0, 255), smooth.GetPixel(50, 50));

            ssaa.AntiAliasing = GraphicsAntiAliasing.Ssaa4x;
            SoftwareSceneRenderer.Render(scene, view, 100, 100, null, ssaa);
            Assert.Equal(4, SoftwareSceneRenderer.LastAntiAliasingFactor);

            // Pixel-perfect snapping changes the rasterized bounds of a fractional position deterministically.
            SceneDocument single = new SceneDocument
            {
                WorldSize = new Vector2F(20f, 20f), BackgroundColor = new Vector4F(0f, 0f, 0f, 1f)
            };
            single.Objects.Add(new SceneObject
            {
                Id = 1, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(10.4f, 10.4f),
                Size = new Vector2F(2f, 2f), Color = new Vector4F(1f, 1f, 1f, 1f)
            });
            SceneView singleView = new SceneView
            {
                Origin = new Vector2F(0f, 0f), Size = new Vector2F(20f, 20f),
                Center = new Vector2F(10f, 10f), Zoom = 1f
            };
            GraphicsRenderOptions pixelPerfect = new GraphicsRenderOptions { PixelPerfect = true };
            SoftwareFramebuffer snapped = SoftwareSceneRenderer.Render(single, singleView, 20, 20, null, pixelPerfect);
            Assert.Equal(new Rgba32(255, 255, 255, 255), snapped.GetPixel(10, 10));
        }

        /// <summary>
        /// Tests that software framebuffer color grading and bilinear filtering
        /// </summary>
        [Fact]
        public void SoftwareFramebuffer_ColorGradingAndBilinearFiltering()
        {
            SoftwareFramebuffer buffer = new SoftwareFramebuffer(5, 5);
            buffer.Clear(new Vector4F(1f, 1f, 1f, 1f));
            buffer.ApplyColorGrading(1f, 1f, 1f, 1f, 1f);
            Assert.Equal(new Rgba32(255, 255, 255, 255), buffer.GetPixel(2, 2));
            Assert.Equal(new Rgba32(0, 0, 0, 255), buffer.GetPixel(0, 0));

            SoftwareFramebuffer red = new SoftwareFramebuffer(1, 1);
            red.Clear(new Vector4F(1f, 0f, 0f, 1f));
            red.ApplyColorGrading(1f, 1f, 0f, 1f, 0f);
            Rgba32 gray = red.GetPixel(0, 0);
            Assert.InRange(gray.R, 53, 55);
            Assert.Equal(gray.R, gray.G);
            Assert.Equal(gray.R, gray.B);

            // 2x2 checker: left column red, right column blue.
            byte[] pixels =
            {
                255, 0, 0, 255, 0, 0, 255, 255,
                255, 0, 0, 255, 0, 0, 255, 255
            };
            SoftwareTexture texture = new SoftwareTexture(2, 2, pixels);
            SoftwareFramebuffer nearest = new SoftwareFramebuffer(8, 8);
            nearest.DrawSprite(texture, new Vector2F(4f, 4f), new Vector2F(4f, 4f), 0f,
                new Vector4F(1f, 1f, 1f, 1f), false, false, GraphicsTextureFilter.Nearest);
            SoftwareFramebuffer linear = new SoftwareFramebuffer(8, 8);
            linear.DrawSprite(texture, new Vector2F(4f, 4f), new Vector2F(4f, 4f), 0f,
                new Vector4F(1f, 1f, 1f, 1f), false, false, GraphicsTextureFilter.Linear);
            Rgba32 nearestPixel = nearest.GetPixel(3, 3);
            Rgba32 linearPixel = linear.GetPixel(3, 3);
            Assert.Equal(new Rgba32(255, 0, 0, 255), nearestPixel);
            Assert.InRange(linearPixel.R, 180, 200);
            Assert.InRange(linearPixel.B, 55, 75);
        }

        /// <summary>
        /// Tests that audio settings normalize apply capture and configuration
        /// </summary>
        [Fact]
        public void AudioSettings_NormalizeApplyCaptureAndConfiguration()
        {
            AudioConfiguration.Reset();
            int changes = 0;
            Action<AudioSettings> handler = _ => changes++;
            AudioConfiguration.Changed += handler;
            try
            {
                AudioSettings settings = new AudioSettings
                {
                    MasterVolume = float.NaN,
                    MusicVolume = 2f,
                    AmbienceVolume = -1f,
                    EffectsVolume = 0.35f,
                    VoicesVolume = 0.45f,
                    MasterMuted = true,
                    MusicMuted = false,
                    AmbienceMuted = true,
                    EffectsMuted = false,
                    VoicesMuted = true,
                    MaxVoicesCount = 0,
                    SpatialAudioEnabled = false
                };
                Assert.True(settings.Normalize());
                Assert.Equal(1f, settings.MasterVolume);
                Assert.Equal(1f, settings.MusicVolume);
                Assert.Equal(0f, settings.AmbienceVolume);
                Assert.Equal(0.35f, settings.EffectsVolume);
                Assert.Equal(0.45f, settings.VoicesVolume);
                Assert.Equal(AudioSettings.MinVoices, settings.MaxVoicesCount);
                Assert.False(settings.SpatialAudioEnabled);
                Assert.False(settings.Normalize());

                AudioMixer mixer = new AudioMixer();
                settings.ApplyTo(mixer);
                Assert.Equal(1f, mixer.GetVolume(AudioBus.Master), 3);
                Assert.Equal(1f, mixer.GetVolume(AudioBus.Music), 3);
                Assert.Equal(0f, mixer.GetVolume(AudioBus.Ambience), 3);
                Assert.Equal(0.35f, mixer.GetVolume(AudioBus.Effects), 3);
                Assert.Equal(0.45f, mixer.GetVolume(AudioBus.Voices), 3);
                Assert.True(mixer.IsMuted(AudioBus.Master));
                Assert.True(mixer.IsMuted(AudioBus.Ambience));
                Assert.True(mixer.IsMuted(AudioBus.Voices));
                Assert.False(mixer.IsMuted(AudioBus.Music));
                Assert.False(mixer.IsMuted(AudioBus.Effects));
                Assert.Equal(0f, mixer.GetEffectiveVolume(AudioBus.Effects), 3);

                settings.MasterMuted = false;
                settings.ApplyTo(mixer);
                Assert.Equal(0.35f, mixer.GetEffectiveVolume(AudioBus.Effects), 3);
                Assert.Equal(0f, mixer.GetEffectiveVolume(AudioBus.Voices), 3);
                Assert.Equal(0f, mixer.GetEffectiveVolume(AudioBus.Ambience), 3);
                Assert.Equal(1f, mixer.GetEffectiveVolume(AudioBus.Music), 3);

                AudioSettings captured = new AudioSettings { MaxVoicesCount = 7, SpatialAudioEnabled = false };
                captured.CaptureFrom(mixer);
                Assert.Equal(1f, captured.MasterVolume);
                Assert.Equal(0.35f, captured.EffectsVolume);
                Assert.True(captured.AmbienceMuted);
                Assert.True(captured.VoicesMuted);
                Assert.False(captured.MasterMuted);
                Assert.Equal(7, captured.MaxVoicesCount);
                Assert.False(captured.SpatialAudioEnabled);
                Assert.Throws<ArgumentNullException>(() => settings.ApplyTo(null));
                Assert.Throws<ArgumentNullException>(() => settings.CaptureFrom(null));

                AudioConfiguration.Apply(settings);
                settings.MusicVolume = 0f;
                Assert.Equal(1f, AudioConfiguration.Current.MusicVolume, 3);
                Assert.True(changes >= 1);
                AudioConfiguration.Apply(null);
                Assert.Equal(1f, AudioConfiguration.Current.MasterVolume, 3);
                Assert.Equal(24, AudioConfiguration.Current.MaxVoicesCount);
                Assert.True(AudioConfiguration.Current.SpatialAudioEnabled);
            }
            finally
            {
                AudioConfiguration.Changed -= handler;
                AudioConfiguration.Reset();
            }
        }

        /// <summary>
        /// Tests that scene audio system applies settings to mixer engine and live changes
        /// </summary>
        [Fact]
        public void SceneAudioSystem_AppliesSettingsToMixerEngineAndLiveChanges()
        {
            SceneDocument scene = new SceneDocument { Name = "AudioOptions" };
            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 1, Name = "Theme", Resource = "Audio/Music/theme.wav", Bus = AudioBus.Music, Loop = true
            });
            AudioSettings settings = new AudioSettings
            {
                MasterVolume = 0.8f,
                MusicVolume = 0.5f,
                MusicMuted = true,
                MaxVoicesCount = 7,
                SpatialAudioEnabled = false
            };
            using (SceneAudioSystem audio = new SceneAudioSystem(scene, null, settings))
            {
                Assert.Equal(7, audio.Engine.MaxVoices);
                Assert.False(audio.SpatialAudioEnabled);
                Assert.Equal(0.8f, audio.Mixer.GetVolume(AudioBus.Master), 3);
                Assert.Equal(0.5f, audio.Mixer.GetVolume(AudioBus.Music), 3);
                Assert.True(audio.Mixer.IsMuted(AudioBus.Music));
                Assert.Equal(0f, audio.Mixer.GetEffectiveVolume(AudioBus.Music), 3);
                Assert.False(audio.Settings.SpatialAudioEnabled);

                audio.ApplySettings(new AudioSettings
                {
                    MasterVolume = 1f,
                    MusicVolume = 0.25f,
                    MaxVoicesCount = 99,
                    SpatialAudioEnabled = true
                });
                Assert.Equal(0.25f, audio.Mixer.GetVolume(AudioBus.Music), 3);
                Assert.False(audio.Mixer.IsMuted(AudioBus.Music));
                Assert.True(audio.SpatialAudioEnabled);
                Assert.Equal(7, audio.Engine.MaxVoices);
                audio.ApplySettings(null);
                Assert.Equal(0.25f, audio.Mixer.GetVolume(AudioBus.Music), 3);
            }
        }
        /// <summary>
        /// Tests that graphics display settings applies vsync mode resolution and handles failures
        /// </summary>
        [Fact]
        public void GraphicsDisplaySettings_AppliesVsyncModeResolutionAndHandlesFailures()
        {
            FakeDisplayPlatform platform = new FakeDisplayPlatform();
            GraphicsRenderOptions options = new GraphicsRenderOptions
            {
                VSync = false,
                WindowMode = GraphicsWindowMode.Windowed,
                ResolutionWidth = 1600,
                ResolutionHeight = 900
            };
            Assert.True(GraphicsDisplaySettings.Apply(platform, options, true, out string message));
            Assert.Equal(0, platform.SwapInterval);
            Assert.False(platform.IsFullscreen);
            Assert.Equal(1600, platform.Width);
            Assert.Equal(900, platform.Height);
            Assert.Contains("vsync=off", message);
            Assert.Contains("size=1600x900", message);

            options.VSync = true;
            options.WindowMode = GraphicsWindowMode.ExclusiveFullscreen;
            Assert.True(GraphicsDisplaySettings.Apply(platform, options, true, out message));
            Assert.Equal(1, platform.SwapInterval);
            Assert.True(platform.IsFullscreen);
            Assert.Equal(1600, platform.Width); // size is not applied while fullscreen
            Assert.Contains("window=ExclusiveFullscreen", message);

            Assert.False(GraphicsDisplaySettings.Apply(null, options, false, out message));
            Assert.Contains("No active native platform", message);
            FakeDisplayPlatform failing = new FakeDisplayPlatform { ThrowOnApply = true };
            Assert.False(GraphicsDisplaySettings.Apply(failing, options, false, out message));
            Assert.Contains("could not be applied", message);

            GraphicsBackendRegistry.Clear();
            GraphicsBackendRegistry.Register(new FakeBackend("fake", GraphicsBackendKind.Software, true, 10, null));
            IGraphicsBackend backend = GraphicsBackendRegistry.Find("fake");
            GraphicsRuntime.SetActive(backend, null, platform);
            Assert.Same(platform, GraphicsRuntime.Platform);
            Assert.Same(backend, GraphicsRuntime.Backend);
            GraphicsRuntime.Clear();
            Assert.Null(GraphicsRuntime.Platform);
            GraphicsBackendRegistry.Clear();
        }

        /// <summary>
        /// The fake backend class
        /// </summary>
        /// <seealso cref="IGraphicsBackend"/>
        private sealed class FakeBackend : IGraphicsBackend
        {
            /// <summary>
            /// The session
            /// </summary>
            private readonly IGraphicsSession _session;

            /// <summary>
            /// Initializes a new instance of the <see cref="FakeBackend"/> class
            /// </summary>
            /// <param name="id">The id</param>
            /// <param name="kind">The kind</param>
            /// <param name="available">The available</param>
            /// <param name="priority">The priority</param>
            /// <param name="session">The session</param>
            public FakeBackend(string id, GraphicsBackendKind kind, bool available, int priority, IGraphicsSession session)
            {
                Id = id;
                Kind = kind;
                IsAvailable = available;
                Priority = priority;
                _session = session;
            }

            /// <summary>
            /// Gets the value of the id
            /// </summary>
            public string Id { get; }
            /// <summary>
            /// Gets the value of the display name
            /// </summary>
            public string DisplayName => Id;
            /// <summary>
            /// Gets the value of the kind
            /// </summary>
            public GraphicsBackendKind Kind { get; }
            /// <summary>
            /// Gets the value of the description
            /// </summary>
            public string Description => "fake";
            /// <summary>
            /// Gets the value of the is available
            /// </summary>
            public bool IsAvailable { get; }
            /// <summary>
            /// Gets the value of the status message
            /// </summary>
            public string StatusMessage => string.Empty;
            /// <summary>
            /// Gets the value of the priority
            /// </summary>
            public int Priority { get; }
            /// <summary>
            /// Creates the session
            /// </summary>
            /// <returns>The graphics session</returns>
            public IGraphicsSession CreateSession() => _session;
        }

        /// <summary>
        /// The fake display platform class
        /// </summary>
        /// <seealso cref="INativePlatform"/>
        /// <seealso cref="ISwapIntervalPlatform"/>
        /// <seealso cref="IWindowModePlatform"/>
        private sealed class FakeDisplayPlatform : INativePlatform, ISwapIntervalPlatform, IWindowModePlatform
        {
            /// <summary>
            /// The throw on apply
            /// </summary>
            public bool ThrowOnApply;
            /// <summary>
            /// The swap interval
            /// </summary>
            public int SwapInterval;
            /// <summary>
            /// The width
            /// </summary>
            public int Width;
            /// <summary>
            /// The height
            /// </summary>
            public int Height;
            /// <summary>
            /// Gets or sets the value of the is fullscreen
            /// </summary>
            public bool IsFullscreen { get; private set; }

            /// <summary>
            /// Initializes the width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            /// <param name="title">The title</param>
            /// <returns>The bool</returns>
            public bool Initialize(int width, int height, string title) => true;
            /// <summary>
            /// Initializes the width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            /// <param name="title">The title</param>
            /// <param name="iconPath">The icon path</param>
            /// <returns>The bool</returns>
            public bool Initialize(int width, int height, string title, string iconPath) => true;
            /// <summary>
            /// Shows the window
            /// </summary>
            public void ShowWindow() { }
            /// <summary>
            /// Hides the window
            /// </summary>
            public void HideWindow() { }
            /// <summary>
            /// Sets the title using the specified title
            /// </summary>
            /// <param name="title">The title</param>
            public void SetTitle(string title) { }
            /// <summary>
            /// Sets the size using the specified width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            /// <exception cref="InvalidOperationException">platform failure</exception>
            public void SetSize(int width, int height)
            {
                if (ThrowOnApply)
                {
                    throw new InvalidOperationException("platform failure");
                }

                Width = width;
                Height = height;
            }

            /// <summary>
            /// Makes the context current
            /// </summary>
            public void MakeContextCurrent() { }
            /// <summary>
            /// Swaps the buffers
            /// </summary>
            public void SwapBuffers() { }
            /// <summary>
            /// Ises the window visible
            /// </summary>
            /// <returns>The bool</returns>
            public bool IsWindowVisible() => true;
            /// <summary>
            /// Polls the events
            /// </summary>
            /// <returns>The bool</returns>
            public bool PollEvents() => true;
            /// <summary>
            /// Cleanups this instance
            /// </summary>
            public void Cleanup() { }
            /// <summary>
            /// Gets the window width
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowWidth() => Width;
            /// <summary>
            /// Gets the window height
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowHeight() => Height;
            /// <summary>
            /// Gets the proc address using the specified proc name
            /// </summary>
            /// <param name="procName">The proc name</param>
            /// <returns>The int ptr</returns>
            public IntPtr GetProcAddress(string procName) => IntPtr.Zero;
            /// <summary>
            /// Tries the get last key pressed using the specified key
            /// </summary>
            /// <param name="key">The key</param>
            /// <returns>The bool</returns>
            public bool TryGetLastKeyPressed(out ConsoleKey key)
            {
                key = default;
                return false;
            }

            /// <summary>
            /// Ises the key down using the specified console key
            /// </summary>
            /// <param name="consoleKey">The console key</param>
            /// <returns>The bool</returns>
            public bool IsKeyDown(ConsoleKey consoleKey) => false;
            /// <summary>
            /// Sets the window icon using the specified icon path
            /// </summary>
            /// <param name="iconPath">The icon path</param>
            public void SetWindowIcon(string iconPath) { }
            /// <summary>
            /// Gets the mouse state using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <param name="buttons">The buttons</param>
            public void GetMouseState(out int x, out int y, out bool[] buttons)
            {
                x = 0;
                y = 0;
                buttons = new bool[5];
            }

            /// <summary>
            /// Gets the mouse wheel
            /// </summary>
            /// <returns>The float</returns>
            public float GetMouseWheel() => 0f;
            /// <summary>
            /// Tries the get last input characters using the specified chars
            /// </summary>
            /// <param name="chars">The chars</param>
            /// <returns>The bool</returns>
            public bool TryGetLastInputCharacters(out string chars)
            {
                chars = null;
                return false;
            }

            /// <summary>
            /// Gets the window position x
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowPositionX() => 0;
            /// <summary>
            /// Gets the window position y
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowPositionY() => 0;
            /// <summary>
            /// Gets the window metrics using the specified win x
            /// </summary>
            /// <param name="winX">The win</param>
            /// <param name="winY">The win</param>
            /// <param name="winW">The win</param>
            /// <param name="winH">The win</param>
            /// <param name="fbW">The fb</param>
            /// <param name="fbH">The fb</param>
            public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
            {
                winX = 0;
                winY = 0;
                winW = Width;
                winH = Height;
                fbW = Width;
                fbH = Height;
            }

            /// <summary>
            /// Gets the mouse position in view using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            public void GetMousePositionInView(out float x, out float y)
            {
                x = 0f;
                y = 0f;
            }

            /// <summary>
            /// Sets the swap interval using the specified interval
            /// </summary>
            /// <param name="interval">The interval</param>
            /// <exception cref="InvalidOperationException">platform failure</exception>
            public void SetSwapInterval(int interval)
            {
                if (ThrowOnApply)
                {
                    throw new InvalidOperationException("platform failure");
                }

                SwapInterval = interval;
            }

            /// <summary>
            /// Sets the fullscreen using the specified fullscreen
            /// </summary>
            /// <param name="fullscreen">The fullscreen</param>
            /// <exception cref="InvalidOperationException">platform failure</exception>
            public void SetFullscreen(bool fullscreen)
            {
                if (ThrowOnApply)
                {
                    throw new InvalidOperationException("platform failure");
                }

                IsFullscreen = fullscreen;
            }
        }
    }
}
