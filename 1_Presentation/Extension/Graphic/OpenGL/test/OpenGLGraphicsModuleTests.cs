using System;
using Alis.Core.Graphic.Backends;
using Alis.Extension.Graphic.OpenGL;
using Xunit;

namespace Alis.Extension.Graphic.OpenGL.Test
{
    /// <summary>Standalone validation tests for the OpenGL graphics extension module.</summary>
    public class OpenGLGraphicsModuleTests
    {
        [Fact]
        public void Backend_RegistersWithCatalogMetadata()
        {
            OpenGlGraphicsBackend backend = OpenGlGraphicsBackend.EnsureRegistered();
            Assert.NotNull(backend);
            Assert.NotNull(GraphicsBackendRegistry.Find(OpenGlGraphicsBackend.BackendId));
            Assert.Equal("opengl", backend.Id);
            Assert.Equal(GraphicsBackendKind.OpenGl, backend.Kind);
            Assert.False(string.IsNullOrWhiteSpace(backend.DisplayName));
            Assert.False(string.IsNullOrWhiteSpace(backend.Description));
            Assert.False(string.IsNullOrWhiteSpace(backend.StatusMessage));
            Assert.True(backend.Priority > 0);
        }

        [Fact]
        public void Backend_AvailabilityAndSessionMatchPlatformSupport()
        {
            OpenGlGraphicsBackend backend = OpenGlGraphicsBackend.EnsureRegistered();
            Assert.Equal(true, backend.IsAvailable);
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
            Assert.Contains("Alis OpenGL Triangle", triangleText);
            Assert.Contains("Window", triangleText);
        }

        private static string FindSampleProgram()
        {
            string directory = AppContext.BaseDirectory;
            for (int i = 0; i < 12 && !string.IsNullOrEmpty(directory); i++)
            {
                string candidate = System.IO.Path.Combine(directory, "1_Presentation", "Extension", "Graphic", "OpenGL", "sample", "Program.cs");
                if (System.IO.File.Exists(candidate))
                {
                    return candidate;
                }

                string direct = System.IO.Path.Combine(directory, "sample", "Program.cs");
                if (System.IO.File.Exists(direct) && directory.EndsWith("OpenGL", StringComparison.OrdinalIgnoreCase))
                {
                    return direct;
                }

                directory = System.IO.Path.GetDirectoryName(directory);
            }

            throw new System.IO.FileNotFoundException("Could not locate sample Program.cs for OpenGL.");
        }
    }
}
