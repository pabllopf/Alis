// --------------------------------------------------------------------------
//  File:BuilderBoundaryTheoryTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Builder.Core.Ecs.Components.Collider;
using Alis.Builder.Core.Ecs.Components.Render;
using Alis.Builder.Core.Ecs.Entity;
using Alis.Builder.Core.Ecs.System.ConfigurationBuilders.Graphic;
using Alis.Core.Ecs.Components.Render;
using Xunit;
using Context = Alis.Core.Ecs.Systems.Scope.Context;

namespace Alis.Test.Core.Ecs.Components
{
    /// <summary>
    ///     Boundary coverage for entity and component builders.
    /// </summary>
    public class BuilderBoundaryTheoryTests
    {
        /// <summary>
        ///     Exercises transform builder numeric setters with boundary values.
        /// </summary>
        [Theory]
        [InlineData(-1f, 1f)]
        [InlineData(0f, 0f)]
        [InlineData(1f, -1f)]
        public void TransformBuilder_NumericSetters_WithBoundaryValues_ShouldBuild(float x, float y)
        {
            TransformBuilder builder = new TransformBuilder()
                .Position(x, y)
                .Rotation(x)
                .Scale(y, x);

            Assert.NotNull(builder.Build());
        }

        /// <summary>
        ///     Exercises box collider numeric setters with boundary values.
        /// </summary>
        [Theory]
        [InlineData(-1f, 1f)]
        [InlineData(0f, 0f)]
        [InlineData(1f, -1f)]
        public void BoxColliderBuilder_NumericSetters_WithBoundaryValues_ShouldBuild(float x, float y)
        {
            Context context = new Context();
            BoxColliderBuilder builder = new BoxColliderBuilder(context)
                .AngularVelocity(x)
                .LinearVelocity(x, y)
                .Friction(y)
                .Mass(x)
                .RelativePosition(x, y)
                .Restitution(y)
                .Rotation(x)
                .Size(x, y);

            Assert.NotNull(builder.Build());
        }

        /// <summary>
        ///     Exercises animation and camera builders with boundary numeric values.
        /// </summary>
        [Theory]
        [InlineData(-1, 0f)]
        [InlineData(0, 1f)]
        [InlineData(1, -1f)]
        public void AnimationAndCameraBuilders_WithBoundaryValues_ShouldBuild(int order, float value)
        {
            Context context = new Context();

            Animation animation = new AnimationBuilder(context)
                .Order(order)
                .Speed(value)
                .Build();
            Camera camera = new CameraBuilder(context)
                .Resolution(order, order + 1)
                .Position(value, value)
                .Build();

            Assert.Equal(order, animation.Order);
            Assert.NotNull(camera);
        }

        /// <summary>
        ///     Exercises graphic setting builder numeric setters with boundary values.
        /// </summary>
        [Theory]
        [InlineData(0.0, 0, 0)]
        [InlineData(-1.0, -1, -1)]
        [InlineData(60.0, 1, 1)]
        public void GraphicSettingBuilder_NumericSetters_WithBoundaryValues_ShouldBuild(
            double frameRate,
            int width,
            int height)
        {
            GraphicSettingBuilder builder = new GraphicSettingBuilder()
                .FrameRate(frameRate)
                .Resolution(width, height);

            Assert.NotNull(builder.Build());
        }
    }
}
