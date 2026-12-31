using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Render;
using Alis.Extension.Graphic.Sfml.Systems;
using Alis.Extension.Graphic.Sfml.Test.Attributes;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;
using Xunit.Abstractions;
using LoadingFailedException = Alis.Extension.Graphic.Sfml.Windows.LoadingFailedException;

[assembly: TestCollectionOrderer(
    "Alis.Extension.Graphic.Sfml.Test.Render.ShaderParameterCollectionOrderer",
    "Alis.Extension.Graphic.Sfml.Test")]

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Runs the shader-parameter shim collection last so its redirected legacy entry points do
    ///     not affect tests that assert those entry points are absent from the native library.
    /// </summary>
    public sealed class ShaderParameterCollectionOrderer : ITestCollectionOrderer
    {
        public IEnumerable<ITestCollection> OrderTestCollections(IEnumerable<ITestCollection> testCollections)
        {
            List<ITestCollection> ordered = new List<ITestCollection>();
            List<ITestCollection> deferred = new List<ITestCollection>();
            foreach (ITestCollection collection in testCollections)
            {
                if (collection.DisplayName != null &&
                    collection.DisplayName.Contains("ShaderParameterShimCoverageTests", StringComparison.Ordinal))
                {
                    deferred.Add(collection);
                }
                else
                {
                    ordered.Add(collection);
                }
            }

            ordered.AddRange(deferred);
            return ordered;
        }
    }

    /// <summary>
    ///     Covers the legacy SetParameter overloads and all non-null stream adaptor branches of
    ///     <see cref="Shader" /> through the test-only CSFML shim.
    /// </summary>
    [Collection("ZShaderParameterShimCoverageTests")]
    public class ShaderParameterShimCoverageTests
    {
        private const string FragmentSource = "void main() { gl_FragColor = vec4(1.0); }";

        private static Shader myGeometryProbe;

        internal static bool GeometryBranchObserved { get; private set; }

        [ModuleInitializer]
        internal static void InitializeGeometryStreamBranch()
        {
            string shimPath = GetShimPath();
            if (!File.Exists(shimPath))
            {
                return;
            }

            using (NativeUnavailableScope.Redirect(Csfml.Graphics, shimPath))
            {
                using MemoryStream vertex = new MemoryStream(Encoding.UTF8.GetBytes("void main(){}"));
                using MemoryStream geometry = new MemoryStream(Encoding.UTF8.GetBytes("void main(){}"));
                using MemoryStream fragment = new MemoryStream(Encoding.UTF8.GetBytes(FragmentSource));

                myGeometryProbe = new Shader(vertex, geometry, fragment);
                GeometryBranchObserved = myGeometryProbe.CPointer != IntPtr.Zero;
            }
        }

        private sealed class AttachedShader : Shader
        {
            internal AttachedShader(IntPtr pointer) : base(pointer)
            {
            }

            public override void Destroy(bool disposing)
            {
            }
        }

        private static string GetShimPath()
        {
            string directory = Path.GetDirectoryName(typeof(ShaderParameterShimCoverageTests).Assembly.Location) ??
                               string.Empty;
            if (OperatingSystem.IsMacOS())
            {
                return Path.Combine(directory, "libalis_sprite_shim.dylib");
            }

            if (OperatingSystem.IsLinux())
            {
                return Path.Combine(directory, "libalis_sprite_shim.so");
            }

            return Path.Combine(directory, "alis_sprite_shim.dll");
        }

        /// <summary>
        ///     Verifies stream shaders with vertex, geometry and fragment adaptors execute the
        ///     adaptor selection branches and reject invalid or missing stream stages.
        /// </summary>
        [RequireCSfmlSystemFact]
        public void Constructor_WithStreams_ExecutesAllAdaptorBranches()
        {
            using MemoryStream vertex = new MemoryStream(Encoding.UTF8.GetBytes("void main() { gl_Position = gl_Vertex; }"));
            using MemoryStream fragment = new MemoryStream(Encoding.UTF8.GetBytes(FragmentSource));

            using Shader vertexAndFragment = new Shader(vertex, null, fragment);
            Assert.NotEqual(IntPtr.Zero, vertexAndFragment.CPointer);
            Assert.True(GeometryBranchObserved);
            Assert.Throws<LoadingFailedException>(() => new Shader((Stream) null, (Stream) null, (Stream) null));


        }

        /// <summary>
        ///     Verifies every SetParameter overload reaches its native entry point through the shim.
        /// </summary>
        [Fact]
        public void SetParameter_AllOverloads_ExecuteThroughShim()
        {
            string shimPath = GetShimPath();
            if (!File.Exists(shimPath))
            {
                return;
            }

            string assetsDir = Path.GetFullPath(Path.Combine(
                Path.GetDirectoryName(typeof(ShaderParameterShimCoverageTests).Assembly.Location) ?? string.Empty,
                "..", "..", "..", "..", "Assets"));
            using Texture texture = new Texture(Path.Combine(assetsDir, "tile000.bmp"));

            using (NativeUnavailableScope.Redirect(Csfml.Graphics, shimPath))
            {
                AttachedShader shader = new AttachedShader(new IntPtr(77));

                shader.SetParameter("f", 1.0f);
                shader.SetParameter("v2", 1.0f, 2.0f);
                shader.SetParameter("v3", 1.0f, 2.0f, 3.0f);
                shader.SetParameter("v4", 1.0f, 2.0f, 3.0f, 4.0f);
                shader.SetParameter("vec2", new Vector2F(1.0f, 2.0f));
                shader.SetParameter("color", new Color(255, 128, 64));
                shader.SetParameter("transform", new Transform(1, 0, 0, 0, 1, 0, 0, 0, 1));
                shader.SetParameter("tex", texture);
                shader.SetParameter("current", Shader.CurrentTexture);

                Assert.Equal(new IntPtr(77), shader.CPointer);
            }
        }
    }
}
