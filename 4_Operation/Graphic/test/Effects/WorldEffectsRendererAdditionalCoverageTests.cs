using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;
using Xunit;

namespace Alis.Core.Graphic.Test.Effects
{
    /// <summary>Additional early-return and vertex-count coverage for WorldEffectsRenderer.</summary>
    public class WorldEffectsRendererAdditionalCoverageTests
    {
        /// <summary>Verifies shadow vertex building returns empty data for null, empty or invalid camera inputs.</summary>
        [Fact]
        public void BuildShadowVertexData_InvalidInputs_ReturnEmpty()
        {
            Vector2F camera = new Vector2F(1f, 2f);
            Vector2F resolution = new Vector2F(640f, 360f);
            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(null, camera, resolution, 32f));
            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(new ShadowEffect[0], camera, resolution, 32f));
            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(new[] { new ShadowEffect() }, camera, new Vector2F(0f, 360f), 32f));
            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(new[] { new ShadowEffect() }, camera, new Vector2F(float.NaN, 360f), 32f));
            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(new[] { new ShadowEffect() }, camera, resolution, 0f));
            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(new[] { new ShadowEffect() }, camera, resolution, -1f));
            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(new[] { new ShadowEffect() }, camera, resolution, float.NaN));
        }

        /// <summary>Verifies particle vertex building returns empty data for null, empty or invalid camera inputs.</summary>
        [Fact]
        public void BuildParticleVertexData_InvalidInputs_ReturnEmpty()
        {
            Vector2F camera = new Vector2F(1f, 2f);
            Vector2F resolution = new Vector2F(640f, 360f);
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(null, camera, resolution, 32f));
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(new ParticleEffect[0], camera, resolution, 32f));
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(new[] { new ParticleEffect() }, camera, new Vector2F(640f, 0f), 32f));
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(new[] { new ParticleEffect() }, camera, new Vector2F(float.PositiveInfinity, 360f), 32f));
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(new[] { new ParticleEffect() }, camera, resolution, 0f));
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(new[] { new ParticleEffect() }, camera, resolution, -5f));
        }

        /// <summary>Verifies render methods early-return for null, empty and invalid viewport batches, and contrast is configurable.</summary>
        [Fact]
        public void RenderMethods_InvalidState_EarlyReturnAndContrastRoundTrips()
        {
            WorldEffectsBatch batch = new WorldEffectsBatch();
            WorldEffectsRenderer.RenderShadows(null, default, new Vector2F(640f, 360f), 32f);
            WorldEffectsRenderer.RenderShadows(batch, default, new Vector2F(640f, 360f), 32f);
            WorldEffectsRenderer.RenderShadows(batch, default, new Vector2F(0f, 360f), 32f);
            WorldEffectsRenderer.RenderParticles(null, default, new Vector2F(640f, 360f), 32f);
            WorldEffectsRenderer.RenderParticles(batch, default, new Vector2F(640f, 360f), 32f);
            WorldEffectsRenderer.RenderParticles(batch, default, new Vector2F(640f, 360f), 0f);

            float previous = WorldEffectsRenderer.GlobalContrast;
            try
            {
                WorldEffectsRenderer.GlobalContrast = 1.75f;
                Assert.Equal(1.75f, WorldEffectsRenderer.GlobalContrast);
                Assert.Equal(9, WorldEffectsRenderer.ShadowFloatsPerVertex);
                Assert.Equal(10, WorldEffectsRenderer.ParticleFloatsPerVertex);
            }
            finally
            {
                WorldEffectsRenderer.GlobalContrast = previous;
            }
        }
    }
}
