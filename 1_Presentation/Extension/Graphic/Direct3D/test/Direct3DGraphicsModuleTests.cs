using System;
using Alis.Core.Graphic.Backends;
using Alis.Extension.Graphic.Direct3D;
using Xunit;

namespace Alis.Extension.Graphic.Direct3D.Test
{
    /// <summary>Standalone validation tests for the Direct3D graphics extension module.</summary>
    public class Direct3DGraphicsModuleTests
    {
        /// <summary>
        /// Tests that backend registers with catalog metadata
        /// </summary>
        [Fact]
        public void Backend_RegistersWithCatalogMetadata()
        {
            Direct3DGraphicsBackend backend = Direct3DGraphicsBackend.EnsureRegistered();
            Assert.NotNull(backend);
            Assert.NotNull(GraphicsBackendRegistry.Find(Direct3DGraphicsBackend.BackendId));
            Assert.Equal("direct3d11", backend.Id);
            Assert.Equal(GraphicsBackendKind.Direct3D11, backend.Kind);
            Assert.False(string.IsNullOrWhiteSpace(backend.DisplayName));
            Assert.False(string.IsNullOrWhiteSpace(backend.Description));
            Assert.False(string.IsNullOrWhiteSpace(backend.StatusMessage));
            Assert.True(backend.Priority > 0);
        }

        /// <summary>
        /// Tests that backend availability and session match platform support
        /// </summary>
        [Fact]
        public void Backend_AvailabilityAndSessionMatchPlatformSupport()
        {
            Direct3DGraphicsBackend backend = Direct3DGraphicsBackend.EnsureRegistered();
            Assert.Equal(false, backend.IsAvailable);
            if (backend.IsAvailable)
            {
                using IGraphicsSession session = backend.CreateSession();
                Assert.NotNull(session);
                Assert.Same(backend, session.Backend);
                Assert.Null(session.Platform);
                Assert.Null(session.Device);
                session.Dispose();
            }
            else
            {
                NotSupportedException exception = Assert.Throws<NotSupportedException>(() => backend.CreateSession());
                Assert.Contains(backend.StatusMessage, exception.Message);
            }
        }

        /// <summary>
        /// Tests that sample contains triangle window entry point
        /// </summary>
        [Fact]
        public void Sample_ContainsTriangleWindowEntryPoint()
        {
            string samplePath = FindSampleProgram();
            string sampleText = System.IO.File.ReadAllText(samplePath);
            string trianglePath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(samplePath) ?? string.Empty, "TriangleSample.cs");
            string triangleText = System.IO.File.ReadAllText(trianglePath);
            Assert.Contains("Main", sampleText);
            Assert.Contains("TriangleSample.Run", sampleText);
            Assert.Contains("Triangles", triangleText);
            Assert.Contains("Alis Direct3D Triangle", triangleText);
            Assert.Contains("Window", triangleText);
        }

        /// <summary>
        /// Finds the sample program
        /// </summary>
        /// <exception cref="System.IO.FileNotFoundException">Could not locate sample Program.cs for Direct3D.</exception>
        /// <returns>The string</returns>
        private static string FindSampleProgram()
        {
            string directory = AppContext.BaseDirectory;
            for (int i = 0; i < 12 && !string.IsNullOrEmpty(directory); i++)
            {
                string candidate = System.IO.Path.Combine(directory, "1_Presentation", "Extension", "Graphic", "Direct3D", "sample", "Program.cs");
                if (System.IO.File.Exists(candidate))
                {
                    return candidate;
                }

                string direct = System.IO.Path.Combine(directory, "sample", "Program.cs");
                if (System.IO.File.Exists(direct) && directory.EndsWith("Direct3D", StringComparison.OrdinalIgnoreCase))
                {
                    return direct;
                }

                directory = System.IO.Path.GetDirectoryName(directory);
            }

            throw new System.IO.FileNotFoundException("Could not locate sample Program.cs for Direct3D.");
        }
    }
}
