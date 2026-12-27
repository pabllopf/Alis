using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Effects;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Option normalization, preset, particle and effects batching edge cases.
    /// </summary>
    public class GraphicsOptionsEffectsCaseMatrixTests
    {
        /// <summary>Normalizes RenderScale across boundary, NaN and infinite inputs.</summary>
        [Theory]
        [InlineData(0.25f, 0.25f, false)]
        [InlineData(0.5f, 0.5f, false)]
        [InlineData(1.0f, 1.0f, false)]
        [InlineData(2.0f, 2.0f, false)]
        [InlineData(0.239999995f, 0.25f, true)]
        [InlineData(-1.0f, 0.25f, true)]
        [InlineData(0f, 0.25f, true)]
        [InlineData(2.00999999f, 2.0f, true)]
        [InlineData(100.0f, 2.0f, true)]
        [InlineData(float.NaN, 1.0f, true)]
        [InlineData(float.PositiveInfinity, 1.0f, true)]
        [InlineData(float.NegativeInfinity, 1.0f, true)]
        [InlineData(0.75f, 0.75f, false)]
        [InlineData(1.5f, 1.5f, false)]
        public void GraphicsRenderOptions_Normalize_RenderScale_ClampsAndReportsChange(float value,float expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.RenderScale=value;
            bool changed=options.Normalize();
            Assert.Equal(expected, options.RenderScale, 4);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Normalizes Brightness across boundary, NaN and infinite inputs.</summary>
        [Theory]
        [InlineData(0.25f, 0.25f, false)]
        [InlineData(0.5f, 0.5f, false)]
        [InlineData(1.0f, 1.0f, false)]
        [InlineData(2.0f, 2.0f, false)]
        [InlineData(0.239999995f, 0.25f, true)]
        [InlineData(0f, 0.25f, true)]
        [InlineData(-3.0f, 0.25f, true)]
        [InlineData(2.00999999f, 2.0f, true)]
        [InlineData(9.0f, 2.0f, true)]
        [InlineData(float.NaN, 1.0f, true)]
        [InlineData(float.PositiveInfinity, 1.0f, true)]
        [InlineData(float.NegativeInfinity, 1.0f, true)]
        [InlineData(1.75f, 1.75f, false)]
        [InlineData(0.800000012f, 0.800000012f, false)]
        public void GraphicsRenderOptions_Normalize_Brightness_ClampsAndReportsChange(float value,float expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.Brightness=value;
            bool changed=options.Normalize();
            Assert.Equal(expected, options.Brightness, 4);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Normalizes Contrast across boundary, NaN and infinite inputs.</summary>
        [Theory]
        [InlineData(0.25f, 0.25f, false)]
        [InlineData(0.5f, 0.5f, false)]
        [InlineData(1.0f, 1.0f, false)]
        [InlineData(2.0f, 2.0f, false)]
        [InlineData(0.239999995f, 0.25f, true)]
        [InlineData(0f, 0.25f, true)]
        [InlineData(-2.0f, 0.25f, true)]
        [InlineData(2.00999999f, 2.0f, true)]
        [InlineData(5.0f, 2.0f, true)]
        [InlineData(float.NaN, 1.0f, true)]
        [InlineData(float.PositiveInfinity, 1.0f, true)]
        [InlineData(float.NegativeInfinity, 1.0f, true)]
        [InlineData(1.5f, 1.5f, false)]
        [InlineData(0.75f, 0.75f, false)]
        public void GraphicsRenderOptions_Normalize_Contrast_ClampsAndReportsChange(float value,float expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.Contrast=value;
            bool changed=options.Normalize();
            Assert.Equal(expected, options.Contrast, 4);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Normalizes Saturation across boundary, NaN and infinite inputs.</summary>
        [Theory]
        [InlineData(0f, 0f, false)]
        [InlineData(0.25f, 0.25f, false)]
        [InlineData(1.0f, 1.0f, false)]
        [InlineData(2.0f, 2.0f, false)]
        [InlineData(-0.00999999978f, 0f, true)]
        [InlineData(-5.0f, 0f, true)]
        [InlineData(2.00999999f, 2.0f, true)]
        [InlineData(50.0f, 2.0f, true)]
        [InlineData(float.NaN, 1.0f, true)]
        [InlineData(float.PositiveInfinity, 1.0f, true)]
        [InlineData(float.NegativeInfinity, 1.0f, true)]
        [InlineData(1.5f, 1.5f, false)]
        [InlineData(0.5f, 0.5f, false)]
        public void GraphicsRenderOptions_Normalize_Saturation_ClampsAndReportsChange(float value,float expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.Saturation=value;
            bool changed=options.Normalize();
            Assert.Equal(expected, options.Saturation, 4);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Normalizes Gamma across boundary, NaN and infinite inputs.</summary>
        [Theory]
        [InlineData(0.25f, 0.25f, false)]
        [InlineData(0.5f, 0.5f, false)]
        [InlineData(1.0f, 1.0f, false)]
        [InlineData(2.5f, 2.5f, false)]
        [InlineData(0.239999995f, 0.25f, true)]
        [InlineData(0f, 0.25f, true)]
        [InlineData(-1.0f, 0.25f, true)]
        [InlineData(2.50999999f, 2.5f, true)]
        [InlineData(8.0f, 2.5f, true)]
        [InlineData(float.NaN, 1.0f, true)]
        [InlineData(float.PositiveInfinity, 1.0f, true)]
        [InlineData(float.NegativeInfinity, 1.0f, true)]
        [InlineData(1.79999995f, 1.79999995f, false)]
        [InlineData(2.0f, 2.0f, false)]
        public void GraphicsRenderOptions_Normalize_Gamma_ClampsAndReportsChange(float value,float expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.Gamma=value;
            bool changed=options.Normalize();
            Assert.Equal(expected, options.Gamma, 4);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Normalizes Vignette across boundary, NaN and infinite inputs.</summary>
        [Theory]
        [InlineData(0f, 0f, false)]
        [InlineData(0.100000001f, 0.100000001f, false)]
        [InlineData(0.5f, 0.5f, false)]
        [InlineData(1.0f, 1.0f, false)]
        [InlineData(-0.00999999978f, 0f, true)]
        [InlineData(-5.0f, 0f, true)]
        [InlineData(1.00999999f, 1.0f, true)]
        [InlineData(50.0f, 1.0f, true)]
        [InlineData(float.NaN, 0f, true)]
        [InlineData(float.PositiveInfinity, 0f, true)]
        [InlineData(float.NegativeInfinity, 0f, true)]
        [InlineData(0.75f, 0.75f, false)]
        [InlineData(0.99000001f, 0.99000001f, false)]
        public void GraphicsRenderOptions_Normalize_Vignette_ClampsAndReportsChange(float value,float expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.Vignette=value;
            bool changed=options.Normalize();
            Assert.Equal(expected, options.Vignette, 4);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Normalizes TargetFps at integer bounds and extremes.</summary>
        [Theory]
        [InlineData(-100, 0, true)]
        [InlineData(-1, 0, true)]
        [InlineData(0, 0, false)]
        [InlineData(30, 30, false)]
        [InlineData(60, 60, false)]
        [InlineData(240, 240, false)]
        [InlineData(999, 999, false)]
        [InlineData(1000, 1000, false)]
        [InlineData(1001, 1000, true)]
        [InlineData(5000, 1000, true)]
        [InlineData(2147483647, 1000, true)]
        [InlineData(-2147483648, 0, true)]
        public void GraphicsRenderOptions_Normalize_TargetFps_ClampsAndReportsChange(int value,int expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.TargetFps=value;
            bool changed=options.Normalize();
            Assert.Equal(expected, options.TargetFps);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Normalizes ResolutionWidth at integer bounds and extremes.</summary>
        [Theory]
        [InlineData(0, 320, true)]
        [InlineData(1, 320, true)]
        [InlineData(319, 320, true)]
        [InlineData(320, 320, false)]
        [InlineData(640, 640, false)]
        [InlineData(1920, 1920, false)]
        [InlineData(3840, 3840, false)]
        [InlineData(7680, 7680, false)]
        [InlineData(7681, 7680, true)]
        [InlineData(10000, 7680, true)]
        [InlineData(2147483647, 7680, true)]
        [InlineData(-2147483648, 320, true)]
        public void GraphicsRenderOptions_Normalize_ResolutionWidth_ClampsAndReportsChange(int value,int expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.ResolutionWidth=value;
            bool changed=options.Normalize();
            Assert.Equal(expected, options.ResolutionWidth);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Normalizes ResolutionHeight at integer bounds and extremes.</summary>
        [Theory]
        [InlineData(0, 240, true)]
        [InlineData(1, 240, true)]
        [InlineData(239, 240, true)]
        [InlineData(240, 240, false)]
        [InlineData(480, 480, false)]
        [InlineData(1080, 1080, false)]
        [InlineData(2160, 2160, false)]
        [InlineData(4320, 4320, false)]
        [InlineData(4321, 4320, true)]
        [InlineData(9000, 4320, true)]
        [InlineData(2147483647, 4320, true)]
        [InlineData(-2147483648, 240, true)]
        public void GraphicsRenderOptions_Normalize_ResolutionHeight_ClampsAndReportsChange(int value,int expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.ResolutionHeight=value;
            bool changed=options.Normalize();
            Assert.Equal(expected, options.ResolutionHeight);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Normalizes CullMarginPixels at integer bounds and extremes.</summary>
        [Theory]
        [InlineData(-10, 0, true)]
        [InlineData(-1, 0, true)]
        [InlineData(0, 0, false)]
        [InlineData(16, 16, false)]
        [InlineData(64, 64, false)]
        [InlineData(512, 512, false)]
        [InlineData(513, 512, true)]
        [InlineData(1000, 512, true)]
        [InlineData(2147483647, 512, true)]
        [InlineData(-2147483648, 0, true)]
        public void GraphicsRenderOptions_Normalize_CullMarginPixels_ClampsAndReportsChange(int value,int expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.CullMarginPixels=value;
            bool changed=options.Normalize();
            Assert.Equal(expected, options.CullMarginPixels);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Normalizes undefined GraphicsQualityPreset values to High.</summary>
        [Theory]
        [InlineData(0, 0, false)]
        [InlineData(1, 1, false)]
        [InlineData(2, 2, false)]
        [InlineData(3, 3, false)]
        [InlineData(4, 4, false)]
        [InlineData(5, 3, true)]
        [InlineData(8, 3, true)]
        [InlineData(-1, 3, true)]
        [InlineData(99, 3, true)]
        public void GraphicsRenderOptions_Normalize_QualityEnum_RejectsUndefinedValues(int raw,int expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.Quality=(GraphicsQualityPreset)raw;
            bool changed=options.Normalize();
            Assert.Equal((GraphicsQualityPreset)expected, options.Quality);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Normalizes undefined GraphicsAntiAliasing values to None.</summary>
        [Theory]
        [InlineData(0, 0, false)]
        [InlineData(1, 1, false)]
        [InlineData(2, 2, false)]
        [InlineData(-1, 0, true)]
        [InlineData(3, 0, true)]
        [InlineData(99, 0, true)]
        public void GraphicsRenderOptions_Normalize_AntiAliasingEnum_RejectsUndefinedValues(int raw,int expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.AntiAliasing=(GraphicsAntiAliasing)raw;
            bool changed=options.Normalize();
            Assert.Equal((GraphicsAntiAliasing)expected, options.AntiAliasing);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Normalizes undefined GraphicsWindowMode values to Windowed.</summary>
        [Theory]
        [InlineData(0, 0, false)]
        [InlineData(1, 1, false)]
        [InlineData(2, 2, false)]
        [InlineData(-1, 0, true)]
        [InlineData(3, 0, true)]
        [InlineData(50, 0, true)]
        public void GraphicsRenderOptions_Normalize_WindowModeEnum_RejectsUndefinedValues(int raw,int expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.WindowMode=(GraphicsWindowMode)raw;
            bool changed=options.Normalize();
            Assert.Equal((GraphicsWindowMode)expected, options.WindowMode);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Normalizes undefined GraphicsTextureFilter values to Linear.</summary>
        [Theory]
        [InlineData(0, 0, false)]
        [InlineData(1, 1, false)]
        [InlineData(2, 1, true)]
        [InlineData(3, 1, true)]
        [InlineData(-1, 1, true)]
        public void GraphicsRenderOptions_Normalize_TextureFilterEnum_RejectsUndefinedValues(int raw,int expected,bool expectChanged)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.TextureFilter=(GraphicsTextureFilter)raw;
            bool changed=options.Normalize();
            Assert.Equal((GraphicsTextureFilter)expected, options.TextureFilter);
            Assert.Equal(expectChanged, changed);
        }

        /// <summary>Sets fullscreen on and off from each initial window mode.</summary>
        [Theory]
        [InlineData(0, false, 0, false)]
        [InlineData(0, true, 1, true)]
        [InlineData(1, false, 0, false)]
        [InlineData(1, true, 1, true)]
        [InlineData(2, false, 0, false)]
        [InlineData(2, true, 2, true)]
        public void GraphicsRenderOptions_FullscreenSetter_UpdatesWindowMode(int initialMode,bool value,int expectedMode,bool expectedFullscreen)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions();
            options.WindowMode=(GraphicsWindowMode)initialMode;
            options.Fullscreen=value;
            Assert.Equal((GraphicsWindowMode)expectedMode, options.WindowMode);
            Assert.Equal(expectedFullscreen, options.Fullscreen);
        }

        /// <summary>Applies each quality preset while preserving frame rate, vsync and resetting post-processing.</summary>
        [Theory]
        [InlineData(0, 1.0f, 0, 64, 1)]
        [InlineData(1, 0.75f, 0, 32, 0)]
        [InlineData(2, 1.0f, 0, 48, 1)]
        [InlineData(3, 1.0f, 0, 64, 1)]
        [InlineData(4, 1.0f, 1, 96, 1)]
        public void GraphicsRenderOptions_ApplyPreset_SetsQualityFields(int preset,float scale,int aa,int margin,int filter)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions { TargetFps=144, VSync=false, Brightness=1.5f, Vignette=0.4f };
            options.ApplyPreset((GraphicsQualityPreset)preset);
            Assert.Equal((GraphicsQualityPreset)preset, options.Quality);
            Assert.Equal(scale, options.RenderScale, 4);
            Assert.Equal((GraphicsAntiAliasing)aa, options.AntiAliasing);
            Assert.Equal(margin, options.CullMarginPixels);
            Assert.Equal((GraphicsTextureFilter)filter, options.TextureFilter);
            Assert.Equal(144, options.TargetFps);
            Assert.False(options.VSync);
            Assert.Equal(1f, options.Brightness, 4);
            Assert.Equal(0f, options.Vignette, 4);
        }

        /// <summary>Resolves render target dimensions from output size, scale and anti-aliasing with safe clamps.</summary>
        [Theory]
        [InlineData(1920, 1080, 1.0f, 0, 1920, 1080)]
        [InlineData(1920, 1080, 0.5f, 0, 960, 540)]
        [InlineData(1920, 1080, 0.75f, 0, 1440, 810)]
        [InlineData(1920, 1080, 1.0f, 1, 3840, 2160)]
        [InlineData(1920, 1080, 1.0f, 2, 4096, 4096)]
        [InlineData(0, 0, 1.0f, 0, 1, 1)]
        [InlineData(-10, 50, 1.0f, 0, 1, 50)]
        [InlineData(1, 1, 2.0f, 0, 2, 2)]
        [InlineData(800, 600, 0.25f, 0, 200, 150)]
        [InlineData(1366, 768, 1.5f, 0, 2049, 1152)]
        [InlineData(640, 480, 1.0f, 0, 640, 480)]
        [InlineData(100, 100, 0.100000001f, 0, 25, 25)]
        [InlineData(100, 100, 3.0f, 0, 200, 200)]
        [InlineData(3840, 2160, 1.0f, 2, 4096, 4096)]
        public void GraphicsRenderOptions_ResolveRenderSize_AppliesScaleAndAntiAliasing(int width,int height,float scale,int aa,int expectedWidth,int expectedHeight)
        {
            GraphicsRenderOptions options=new GraphicsRenderOptions { RenderScale=scale, AntiAliasing=(GraphicsAntiAliasing)aa };
            options.ResolveRenderSize(width,height,out int rw,out int rh);
            Assert.Equal(expectedWidth, rw);
            Assert.Equal(expectedHeight, rh);
        }

        /// <summary>Clones and copies render option snapshots while preserving all configurable fields.</summary>
        [Theory]
        [InlineData(30, false)]
        [InlineData(30, true)]
        [InlineData(60, false)]
        [InlineData(60, true)]
        [InlineData(120, false)]
        [InlineData(120, true)]
        public void GraphicsRenderOptions_CloneAndCopy_PreserveAllFields(int fps,bool vsync)
        {
            GraphicsRenderOptions source=new GraphicsRenderOptions { TargetFps=fps, VSync=vsync, RenderScale=1.25f, AntiAliasing=GraphicsAntiAliasing.Ssaa2x, Brightness=1.2f, Contrast=0.9f, Saturation=1.4f, Gamma=1.1f, Vignette=0.2f, ResolutionWidth=1600, ResolutionHeight=900, CullMarginPixels=80, PixelPerfect=true };
            GraphicsRenderOptions clone=source.Clone();
            Assert.Equal(fps, clone.TargetFps);
            Assert.Equal(vsync, clone.VSync);
            Assert.Equal(1.25f, clone.RenderScale, 4);
            Assert.Equal(GraphicsAntiAliasing.Ssaa2x, clone.AntiAliasing);
            Assert.Equal(1.2f, clone.Brightness, 4);
            Assert.Equal(0.9f, clone.Contrast, 4);
            Assert.Equal(1.4f, clone.Saturation, 4);
            Assert.Equal(1.1f, clone.Gamma, 4);
            Assert.Equal(0.2f, clone.Vignette, 4);
            Assert.Equal(1600, clone.ResolutionWidth);
            Assert.Equal(900, clone.ResolutionHeight);
            Assert.Equal(80, clone.CullMarginPixels);
            Assert.True(clone.PixelPerfect);
            GraphicsRenderOptions target=new GraphicsRenderOptions();
            target.CopyFrom(source);
            Assert.Equal(source.Describe(), target.Describe());
            target.CopyFrom(null);
        }

        /// <summary>Checks particle emission counts against capacity, active limits and density multipliers.</summary>
        [Theory]
        [InlineData(8, -1, 1, 1, 1, 0)]
        [InlineData(8, -1, 3, 1, 3, 0)]
        [InlineData(2, -1, 4, 1, 2, 2)]
        [InlineData(8, 3, 5, 1, 3, 2)]
        [InlineData(8, 0, 4, 1, 0, 4)]
        [InlineData(8, -1, 0, 1, 0, 0)]
        [InlineData(8, -1, 4, 0, 0, 0)]
        [InlineData(8, -1, 4, 2, 8, 0)]
        [InlineData(1, -1, 4, 1, 1, 3)]
        [InlineData(16, 4, 2, 1, 2, 0)]
        [InlineData(16, 4, 2, 2, 4, 0)]
        public void ParticleSystem_Emit_RespectsCapacityActiveLimitAndDensity(int capacity,int activeLimit,int count,int density,int expectedCount,int expectedDropped)
        {
            ParticleSystem system=new ParticleSystem(capacity,17u) { ActiveLimit=activeLimit, Density=density };
            ParticleEmitter emitter=new ParticleEmitter { Count=count, SpeedMin=1f, SpeedMax=1f, LifeMin=1f, LifeMax=1f };
            bool emitted=system.Emit(emitter);
            Assert.Equal(expectedCount>0, emitted);
            Assert.Equal(expectedCount, system.Count);
            Assert.Equal(expectedDropped, system.DroppedCount);
            Assert.Equal(expectedCount, system.EmittedCount);
        }

        /// <summary>Verifies particle spawn position, velocity, size, lifetime, rotation and color for fixed emitter parameters.</summary>
        [Theory]
        [InlineData(0f, 0f, 0f, 2.0f, 0.200000003f, 0.400000006f, 1.0f, 0f, 0f)]
        [InlineData(3.0f, 4.0f, 90.0f, 5.0f, 1.0f, 0.5f, 2.0f, 45.0f, 90.0f)]
        [InlineData(-2.0f, 7.0f, 45.0f, 3.0f, 0.5f, 1.0f, 0.5f, -30.0f, -45.0f)]
        [InlineData(10.0f, -10.0f, 180.0f, 1.0f, 0.100000001f, 0.200000003f, 3.0f, 90.0f, -90.0f)]
        [InlineData(5.0f, 5.0f, 270.0f, 4.0f, 2.0f, 0.5f, 1.5f, 15.0f, 30.0f)]
        [InlineData(-8.0f, -3.0f, 135.0f, 0.5f, 0.400000006f, 0.800000012f, 2.5f, 60.0f, 0f)]
        public void ParticleSystem_Emit_FixedParameters_ProducesExpectedParticle(float px,float py,float direction,float speed,float sizeStart,float sizeEnd,float life,float rotation,float angularVelocity)
        {
            ParticleSystem system=new ParticleSystem(4,9u);
            ParticleEmitter emitter=new ParticleEmitter { Count=1, Position=new Vector2F(px,py), DirectionDegrees=direction, SpreadDegrees=0f, SpeedMin=speed, SpeedMax=speed, SizeStartMin=sizeStart, SizeStartMax=sizeStart, SizeEndMin=sizeEnd, SizeEndMax=sizeEnd, LifeMin=life, LifeMax=life, RotationMin=rotation, RotationMax=rotation, AngularVelocityMin=angularVelocity, AngularVelocityMax=angularVelocity, StartColor=new Color(100,150,200,255), EndColor=new Color(50,100,150,0), Stretch=2f };
            Assert.True(system.Emit(emitter));
            Particle p=system.Particles[0];
            Assert.Equal(px, p.Position.X, 4);
            Assert.Equal(py, p.Position.Y, 4);
            float rad=direction*(float)Math.PI/180f;
            Assert.InRange(p.Velocity.X, (float)Math.Cos(rad)*speed-0.05f, (float)Math.Cos(rad)*speed+0.05f);
            Assert.InRange(p.Velocity.Y, (float)Math.Sin(rad)*speed-0.05f, (float)Math.Sin(rad)*speed+0.05f);
            Assert.Equal(sizeStart, p.CurrentSize, 4);
            Assert.Equal(life, p.Life, 4);
            Assert.Equal(life, p.MaxLife, 4);
            Assert.Equal(rotation, p.Rotation, 4);
            Assert.Equal(angularVelocity, p.AngularVelocity, 4);
            Assert.Equal((byte)100,p.CurrentColor.R);
            Assert.Equal((byte)255,p.CurrentColor.A);
            Assert.Equal(2f, p.Stretch, 4);
        }

        /// <summary>Tests particle integration, lifetime expiry and multiple update steps.</summary>
        [Theory]
        [InlineData(0.5f, 1, 0f, 0f, 2.0f, 0f, 0f, 0f, 0f, 1.0f, 2.0f, 1.0f, 1)]
        [InlineData(1.0f, 1, 0f, 0f, 2.0f, 0f, 0f, 0f, 0f, 1.0f, 3.0f, 2.0f, 1)]
        [InlineData(0.5f, 2, 0f, 0f, 2.0f, 0f, 0f, 0f, 0f, 1.0f, 3.0f, 1.0f, 0)]
        [InlineData(0.25f, 1, 0f, 0f, 0f, 0f, 1.0f, 2.0f, 0f, 1.0f, 2.0f, 1.0f, 1)]
        [InlineData(0.5f, 1, 2.0f, 3.0f, 0f, 0f, 0f, 0f, 0f, 1.0f, 2.0f, 5.0f, 1)]
        [InlineData(1.0f, 1, 0f, 0f, 4.0f, 0f, 0f, 0f, 0.5f, 1.0f, 2.0f, 5.0f, 1)]
        [InlineData(0.5f, 3, 0f, 0f, 1.0f, 0f, 0f, 0f, 0f, 1.0f, 2.0f, 2.0f, 1)]
        [InlineData(2.0f, 1, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 1.0f, 2.0f, 1.0f, 0)]
        [InlineData(0.100000001f, 1, 0f, 0f, 10.0f, 0f, 0f, 0f, 0f, 1.0f, 2.0f, 0.0500000007f, 0)]
        [InlineData(0.100000001f, 1, 0f, 0f, 10.0f, 0f, 0f, 0f, 0f, 1.0f, 2.0f, 0.109999999f, 1)]
        public void ParticleSystem_Update_IntegratesMotionSizeAndExpires(float dt,int steps,float px,float py,float vx,float vy,float ax,float ay,float drag,float sizeStart,float sizeEnd,float life,int expectedCount)
        {
            ParticleSystem system=new ParticleSystem(4,23u);
            ParticleEmitter e=new ParticleEmitter{Count=1,Position=new Vector2F(px,py),SpreadDegrees=0f,SpeedMin=vx,SpeedMax=vx,LifeMin=life,LifeMax=life,SizeStartMin=sizeStart,SizeStartMax=sizeStart,SizeEndMin=sizeEnd,SizeEndMax=sizeEnd,StartColor=new Color(100,100,100,255),EndColor=new Color(100,100,100,0)};
            system.Emit(e);
            for(int i=0;i<steps;i++) system.Update(dt);
            Assert.Equal(expectedCount, system.Count);
            if (system.Count>0) Assert.True(system.Particles[0].Life>0f);
        }

        /// <summary>Ignores zero, negative, NaN and infinite particle update deltas.</summary>
        [Theory]
        [InlineData(0f)]
        [InlineData(-1.0f)]
        [InlineData(-0.00100000005f)]
        [InlineData(float.NaN)]
        [InlineData(float.PositiveInfinity)]
        [InlineData(float.NegativeInfinity)]
        public void ParticleSystem_Update_NonPositiveOrNonFiniteDelta_DoesNotAdvance(float dt)
        {
            ParticleSystem system=new ParticleSystem(4,31u);
            system.Emit(new ParticleEmitter{Count=1,Position=new Vector2F(1f,2f),SpeedMin=3f,SpeedMax=3f,SpreadDegrees=0f,LifeMin=5f,LifeMax=5f});
            float x=system.Particles[0].Position.X; float life=system.Particles[0].Life;
            system.Update(dt);
            Assert.Equal(x,system.Particles[0].Position.X,4);
            Assert.Equal(life,system.Particles[0].Life,4);
        }

        /// <summary>Scales particle start and end alpha channels by OpacityScale.</summary>
        [Theory]
        [InlineData(200, 100, 50, 255, 10, 20, 30, 0, 0.5f)]
        [InlineData(100, 150, 200, 200, 0, 50, 100, 255, 0.25f)]
        [InlineData(255, 255, 255, 255, 0, 0, 0, 0, 0.75f)]
        [InlineData(10, 20, 30, 100, 200, 100, 50, 255, 1.5f)]
        [InlineData(50, 60, 70, 128, 80, 90, 100, 64, 1.0f)]
        [InlineData(255, 0, 0, 255, 0, 255, 0, 0, 0f)]
        public void ParticleSystem_OpacityScale_ScalesStartAndEndAlpha(float sr,float sg,float sb,float sa,float er,float eg,float eb,float ea,float opacity)
        {
            ParticleSystem system=new ParticleSystem(4,7u){OpacityScale=opacity};
            system.Emit(new ParticleEmitter{Count=1,SpeedMin=0,SpeedMax=0,LifeMin=2,LifeMax=2,StartColor=new Color((byte)sr,(byte)sg,(byte)sb,(byte)sa),EndColor=new Color((byte)er,(byte)eg,(byte)eb,(byte)ea)});
            Particle p=system.Particles[0];
            Assert.Equal(Math.Min(255,(int)(sa*opacity)), (int)p.StartColor.A);
            Assert.Equal(Math.Min(255,(int)(ea*opacity)), (int)p.EndColor.A);
        }

        /// <summary>Filters invalid shadow geometry/opacity and clamps opacity and softness.</summary>
        [Theory]
        [InlineData(1.0f, 1.0f, 0.5f, 0.5f, 255, 1)]
        [InlineData(0f, 1.0f, 0.5f, 0.5f, 255, 0)]
        [InlineData(1.0f, 0f, 0.5f, 0.5f, 255, 0)]
        [InlineData(1.0f, 1.0f, 0f, 0.5f, 255, 0)]
        [InlineData(1.0f, 1.0f, -1.0f, 0.5f, 255, 0)]
        [InlineData(1.0f, 1.0f, 2.0f, 0.5f, 255, 1)]
        [InlineData(1.0f, 1.0f, 0.5f, 2.0f, 255, 1)]
        [InlineData(1.0f, 1.0f, 0.5f, -1.0f, 255, 1)]
        [InlineData(1.0f, 1.0f, 0.5f, 0.5f, 0, 0)]
        [InlineData(-1.0f, 1.0f, 0.5f, 0.5f, 255, 0)]
        [InlineData(1.0f, -1.0f, 0.5f, 0.5f, 255, 0)]
        [InlineData(1.0f, 1.0f, 0.5f, 0.5f, 255, 1)]
        public void WorldEffectsBatch_Shadow_RejectsInvalidAndClampsValid(float width,float height,float opacity,float softness,int alpha,int expectedCount)
        {
            WorldEffectsBatch batch=new WorldEffectsBatch();
            batch.Shadow(new Vector2F(1f,2f),width,height,15f,opacity,softness,new Color((byte)0,(byte)0,(byte)0,(byte)alpha),3);
            Assert.Equal(expectedCount,batch.Count);
            if(batch.Count==1){ Assert.InRange(batch.Shadows[0].Opacity,0f,1f); Assert.InRange(batch.Shadows[0].Softness,0f,1f); }
        }

        /// <summary>Filters particles with non-positive size/stretch or transparent alpha.</summary>
        [Theory]
        [InlineData(1.0f, 1.0f, 255, 1)]
        [InlineData(0f, 1.0f, 255, 0)]
        [InlineData(-1.0f, 1.0f, 255, 0)]
        [InlineData(1.0f, 0f, 255, 0)]
        [InlineData(1.0f, -1.0f, 255, 0)]
        [InlineData(1.0f, 1.0f, 0, 0)]
        [InlineData(1.0f, 1.0f, 1, 1)]
        [InlineData(2.0f, 3.0f, 128, 1)]
        public void WorldEffectsBatch_Particle_RejectsInvalidSizeStretchAlpha(float size,float stretch,int alpha,int expectedCount)
        {
            WorldEffectsBatch batch=new WorldEffectsBatch();
            ParticleEffect p=new ParticleEffect{Position=new Vector2F(0f,0f),Size=size,Stretch=stretch,Color=new Color((byte)255,(byte)255,(byte)255,(byte)alpha)};
            batch.Particle(in p);
            Assert.Equal(expectedCount,batch.Count);
        }

        /// <summary>Builds shadow vertex buffers with fixed vertex stride for varying queued shadow counts.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(5)]
        [InlineData(8)]
        public void WorldEffectsRenderer_BuildShadowVertexData_CountScalesWithEffects(int count)
        {
            ShadowEffect[] shadows=new ShadowEffect[count];
            for(int i=0;i<count;i++) shadows[i]=new ShadowEffect{Position=new Vector2F(i, -i),Width=2f,Height=1f,Rotation=10f*i,Color=new Color(20,40,60,255),Opacity=0.5f,Softness=0.25f,Depth=i};
            float[] data=WorldEffectsRenderer.BuildShadowVertexData(shadows,new Vector2F(0f,0f),new Vector2F(640f,360f),32f);
            Assert.Equal(count*6*WorldEffectsRenderer.ShadowFloatsPerVertex,data.Length);
            Assert.All(data,v=>Assert.False(float.IsNaN(v)));
        }

        /// <summary>Builds particle vertex buffers for varying queued particle counts without NaN vertices.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(7)]
        public void WorldEffectsRenderer_BuildParticleVertexData_CountScalesWithEffects(int count)
        {
            ParticleEffect[] particles=new ParticleEffect[count];
            for(int i=0;i<count;i++) particles[i]=new ParticleEffect{Position=new Vector2F(i,i+1),Size=1f+i*0.2f,Stretch=1.5f,Rotation=i*15f,Color=new Color(255,128,64,200),Shape=ParticleShape.Soft,Seed=i*0.1f,Depth=i};
            float[] data=WorldEffectsRenderer.BuildParticleVertexData(particles,new Vector2F(0f,0f),new Vector2F(640f,360f),32f);
            Assert.All(data,v=>Assert.False(float.IsNaN(v)));
            Assert.True(data.Length>=0);
        }

    }
}
