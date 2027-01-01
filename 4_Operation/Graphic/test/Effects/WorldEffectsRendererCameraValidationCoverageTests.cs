using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;
using Xunit;

namespace Alis.Core.Graphic.Test.Effects
{
    /// <summary>
    ///     Covers non-finite and negative camera validation boundaries in <see cref="WorldEffectsRenderer" />.
    /// </summary>
    public class WorldEffectsRendererCameraValidationCoverageTests
    {
        /// <summary>
        ///     Verifies both vertex builders reject non-finite or non-positive camera dimensions and scale.
        /// </summary>
        [Fact]
        public void BuildVertexData_NonFiniteOrNegativeCameraValues_ReturnEmpty()
        {
            ShadowEffect[] shadows = { new ShadowEffect() };
            ParticleEffect[] particles = { new ParticleEffect() };
            Vector2F validResolution = new Vector2F(640f, 360f);
            Vector2F validCamera = new Vector2F(1f, 2f);

            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(shadows, validCamera, new Vector2F(640f, -1f), 32f));
            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(shadows, validCamera, new Vector2F(640f, float.PositiveInfinity), 32f));
            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(shadows, validCamera, validResolution, float.PositiveInfinity));
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(particles, validCamera, new Vector2F(-1f, 360f), 32f));
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(particles, validCamera, new Vector2F(640f, float.NaN), 32f));
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(particles, validCamera, new Vector2F(640f, float.PositiveInfinity), 32f));
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(particles, validCamera, validResolution, float.PositiveInfinity));
        }

        /// <summary>
        ///     Verifies valid single-effect inputs allocate the documented interleaved vertex sizes.
        /// </summary>
        [Fact]
        public void BuildVertexData_SingleEffect_AllocatesDocumentedVertexSize()
        {
            Vector2F camera = new Vector2F(0f, 0f);
            Vector2F resolution = new Vector2F(640f, 360f);

            float[] shadowData = WorldEffectsRenderer.BuildShadowVertexData(new[] { new ShadowEffect() }, camera, resolution, 32f);
            float[] particleData = WorldEffectsRenderer.BuildParticleVertexData(new[] { new ParticleEffect() }, camera, resolution, 32f);

            Assert.Equal(6 * WorldEffectsRenderer.ShadowFloatsPerVertex, shadowData.Length);
            Assert.Equal(6 * WorldEffectsRenderer.ParticleFloatsPerVertex, particleData.Length);
            Assert.All(shadowData, value => Assert.True(float.IsFinite(value)));
            Assert.All(particleData, value => Assert.True(float.IsFinite(value)));
        }
    }
}
