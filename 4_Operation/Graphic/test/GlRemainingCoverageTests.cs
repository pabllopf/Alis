using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers shader adaptation without a trailing newline, command-name cache misses and
    ///     framebuffer generation in <see cref="Gl" />.
    /// </summary>
    public class GlRemainingCoverageTests
    {
        private static readonly GenTextures GenTexturesDelegate = FakeGenTextures;
        private static readonly Gl.GenFramebuffers GenFramebuffersDelegate = FakeGenFramebuffers;
        private static int _genTexturesCalls;
        private static int _genFramebuffersCalls;

        private static void FakeGenTextures(int n, uint[] textures)
        {
            _genTexturesCalls++;
            for (int i = 0; i < n && i < textures.Length; i++)
            {
                textures[i] = 123u;
            }
        }

        private static void FakeGenFramebuffers(int n, uint[] framebuffers)
        {
            _genFramebuffersCalls++;
            for (int i = 0; i < n && i < framebuffers.Length; i++)
            {
                framebuffers[i] = 42u;
            }
        }

        private static IntPtr Resolve(string name)
        {
            switch (name)
            {
                case "glGenTextures": return Marshal.GetFunctionPointerForDelegate(GenTexturesDelegate);
                case "glGenFramebuffers": return Marshal.GetFunctionPointerForDelegate(GenFramebuffersDelegate);
                default: return IntPtr.Zero;
            }
        }

        /// <summary>
        ///     Verifies a version directive without a newline is upgraded and receives precision lines.
        /// </summary>
        [Fact]
        public void AdaptShaderForWebGL_VersionWithoutNewline_AddsPrecision()
        {
            string adapted = Gl.AdaptShaderForWebGL("#version 330 core");

            Assert.Equal("#version 300 es\nprecision highp float;\nprecision highp int;\n", adapted);
        }

        /// <summary>
        ///     Verifies a missing command-name cache entry re-resolves the command and framebuffer
        ///     wrappers return generated handles.
        /// </summary>
        [Fact]
        public void CommandNameCacheMissAndGenFramebuffer_ResolveAndReturnHandles()
        {
            _genTexturesCalls = 0;
            _genFramebuffersCalls = 0;
            Gl.Initialize(Resolve);
            try
            {
                uint[] first = new uint[1];
                Gl.GlGenTextures(1, first);
                Assert.Equal(123u, first[0]);
                Assert.Equal(1, _genTexturesCalls);

                FieldInfo namesField = typeof(Gl).GetField("CommandNames",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Assert.NotNull(namesField);
                IDictionary names = (IDictionary) namesField.GetValue(null);
                List<object> keys = new List<object>();
                foreach (object key in names.Keys)
                {
                    keys.Add(key);
                }

                bool removed = false;
                for (int i = 0; i < keys.Count; i++)
                {
                    object value = names[keys[i]];
                    if (string.Equals(value as string, "glGenTextures", StringComparison.Ordinal))
                    {
                        names.Remove(keys[i]);
                        removed = true;
                        break;
                    }
                }

                Assert.True(removed);
                uint[] second = new uint[1];
                Gl.GlGenTextures(1, second);
                Assert.Equal(123u, second[0]);
                Assert.Equal(2, _genTexturesCalls);

                uint framebuffer = Gl.GenFramebuffer();
                Assert.Equal(42u, framebuffer);
                Assert.Equal(1, _genFramebuffersCalls);
            }
            finally
            {
                Gl.Initialize(null);
            }
        }
    }
}
