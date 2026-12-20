// --------------------------------------------------------------------------
//  File:RenderTargetBaseCoverageTest.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Extension.Graphic.Sfml.Render;
using Alis.Extension.Graphic.Sfml.Systems;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Tests for the shared RenderTargetBase draw overloads.
    /// </summary>
    public class RenderTargetBaseCoverageTest
    {
        /// <summary>
        ///     Concrete render target used to test base behavior.
        /// </summary>
        private sealed class TestRenderTarget : RenderTargetBase
        {
            public TestRenderTarget() : base(IntPtr.Zero)
            {
            }

            public override void Destroy(bool disposing)
            {
            }
        }

        /// <summary>
        ///     Drawable that records calls made through the base overloads.
        /// </summary>
        private sealed class TestDrawable : IDrawable
        {
            public int Calls { get; private set; }
            public IRenderTarget Target { get; private set; }
            public RenderStates States { get; private set; }

            public void Draw(IRenderTarget target, RenderStates states)
            {
                Calls++;
                Target = target;
                States = states;
            }
        }

        /// <summary>
        ///     Tests that drawable overloads reject targets that do not implement IRenderTarget.
        /// </summary>
        [Fact]
        public void Draw_DrawableOverloads_WithNonRenderTarget_ShouldThrowInvalidCastException()
        {
            RenderTargetBase target = new TestRenderTarget();
            TestDrawable drawable = new TestDrawable();

            Assert.Throws<InvalidCastException>(() => target.Draw(drawable));
            Assert.Throws<InvalidCastException>(() => target.Draw(drawable, RenderStates.Default));
        }

        /// <summary>
        ///     Tests that vertex overloads reach the primitive hook and throw when unsupported.
        /// </summary>
        [Fact]
        public void Draw_VertexOverloads_OnBaseImplementation_ShouldThrowNotSupportedException()
        {
            RenderTargetBase target = new TestRenderTarget();
            Vertex[] vertices = { new Vertex(new Alis.Core.Aspect.Math.Vector.Vector2F(1, 2)) };

            Assert.Throws<NotSupportedException>(() => target.Draw(vertices, PrimitiveType.Triangles));
            Assert.Throws<NotSupportedException>(() => target.Draw(vertices, PrimitiveType.Triangles, RenderStates.Default));
            Assert.Throws<NotSupportedException>(() => target.Draw(vertices, 0, 1, PrimitiveType.Triangles));
            Assert.Throws<NotSupportedException>(() => target.Draw(vertices, 0, 1, PrimitiveType.Triangles, RenderStates.Default));
        }
    }
}
