using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Render;
using Alis.Extension.Graphic.Sfml.Systems;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Covers the successful drawable and vertex dispatch paths of
    ///     <see cref="RenderTargetBase" /> with overridable test doubles.
    /// </summary>
    public class RenderTargetBaseAdditionalCoverageTests
    {
        private sealed class RecordingTarget : RenderTargetBase, IRenderTarget
        {
            public RecordingTarget() : base(new IntPtr(123))
            {
            }

            public int PrimitiveCalls { get; private set; }
            public IntPtr LastCPointer { get; private set; }
            public IntPtr LastVertexPointer { get; private set; }
            public uint LastCount { get; private set; }
            public PrimitiveType LastType { get; private set; }

            public override void Destroy(bool disposing)
            {
            }

            internal override void DrawPrimitives(IntPtr cPointer, IntPtr vertexPtr, uint count, PrimitiveType type,
                ref RenderStates.MarshalData states)
            {
                PrimitiveCalls++;
                LastCPointer = cPointer;
                LastVertexPointer = vertexPtr;
                LastCount = count;
                LastType = type;
            }

            public Vector2F Size => default;
            public View DefaultView => null;
            public View GetView() => null;
            public void SetView(View view)
            {
            }

            public IntRect GetViewport(View view) => default;
            public Vector2F MapPixelToCoords(Vector2F point) => point;
            public Vector2F MapPixelToCoords(Vector2F point, View view) => point;
            public Vector2F MapCoordsToPixel(Vector2F point) => point;
            public Vector2F MapCoordsToPixel(Vector2F point, View view) => point;
            public void Clear()
            {
            }

            public void Clear(Color color)
            {
            }

            public void PushGlStates()
            {
            }

            public void PopGlStates()
            {
            }

            public void ResetGlStates()
            {
            }
        }

        private sealed class RecordingDrawable : IDrawable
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
        ///     Verifies drawable overloads dispatch to the drawable with the target instance.
        /// </summary>
        [Fact]
        public void Draw_DrawableOverloads_WithRenderTarget_DispatchesToDrawable()
        {
            RecordingTarget target = new RecordingTarget();
            RecordingDrawable drawable = new RecordingDrawable();

            target.Draw(drawable);
            Assert.Equal(1, drawable.Calls);
            Assert.Same(target, drawable.Target);
            Assert.Equal(RenderStates.Default, drawable.States);

            RenderStates custom = RenderStates.Default;
            target.Draw(drawable, custom);
            Assert.Equal(2, drawable.Calls);
            Assert.Equal(custom, drawable.States);
        }

        /// <summary>
        ///     Verifies all vertex overloads forward offsets, counts and primitive types to the hook.
        /// </summary>
        [Fact]
        public void Draw_VertexOverloads_WithSupportedTarget_ForwardPrimitiveData()
        {
            RecordingTarget target = new RecordingTarget();
            Vertex[] vertices =
            {
                new Vertex(new Vector2F(1f, 2f)),
                new Vertex(new Vector2F(3f, 4f)),
                new Vertex(new Vector2F(5f, 6f))
            };

            target.Draw(vertices, PrimitiveType.Triangles);
            Assert.Equal(1, target.PrimitiveCalls);
            Assert.Equal(3u, target.LastCount);
            Assert.Equal(PrimitiveType.Triangles, target.LastType);
            Assert.Equal(new IntPtr(123), target.LastCPointer);
            Assert.NotEqual(IntPtr.Zero, target.LastVertexPointer);

            target.Draw(vertices, PrimitiveType.Lines, RenderStates.Default);
            Assert.Equal(2, target.PrimitiveCalls);

            target.Draw(vertices, 1, 2, PrimitiveType.Points);
            Assert.Equal(3, target.PrimitiveCalls);
            Assert.Equal(2u, target.LastCount);
            Assert.Equal(PrimitiveType.Points, target.LastType);

            target.Draw(vertices, 1, 2, PrimitiveType.TrianglesStrip, RenderStates.Default);
            Assert.Equal(4, target.PrimitiveCalls);
            Assert.Equal(PrimitiveType.TrianglesStrip, target.LastType);
        }
    }
}
