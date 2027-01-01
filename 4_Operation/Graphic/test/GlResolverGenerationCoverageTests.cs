using System;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers resolver replacement cache invalidation and generation tracking in <see cref="Gl" />.
    /// </summary>
    public class GlResolverGenerationCoverageTests
    {
        private static readonly GenTextures GenTexturesA = FakeGenTexturesA;
        private static readonly GenTextures GenTexturesB = FakeGenTexturesB;

        private static void FakeGenTexturesA(int n, uint[] textures)
        {
            textures[0] = 111u;
        }

        private static void FakeGenTexturesB(int n, uint[] textures)
        {
            textures[0] = 222u;
        }

        private static IntPtr ResolveA(string name) =>
            name == "glGenTextures" ? Marshal.GetFunctionPointerForDelegate(GenTexturesA) : IntPtr.Zero;

        private static IntPtr ResolveB(string name) =>
            name == "glGenTextures" ? Marshal.GetFunctionPointerForDelegate(GenTexturesB) : IntPtr.Zero;

        /// <summary>
        ///     Verifies replacing the resolver increments generation and rebinds the cached command.
        /// </summary>
        [Fact]
        public void Initialize_WithNewResolver_IncrementsGenerationAndRebindsCommand()
        {
            Gl.Initialize(ResolveA);
            try
            {
                int before = Gl.ResolverGeneration;
                Assert.Equal(111u, Gl.GenTexture());

                Gl.Initialize(ResolveB);

                Assert.True(Gl.ResolverGeneration > before);
                Assert.Equal(222u, Gl.GenTexture());
            }
            finally
            {
                Gl.Initialize(null);
            }
        }
    }
}
