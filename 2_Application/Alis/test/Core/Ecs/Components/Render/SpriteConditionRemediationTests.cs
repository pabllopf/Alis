using System;
using System.Reflection;
using System.Runtime.InteropServices;
using Alis.Core.Ecs.Components.Render;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Xunit;

namespace Alis.Test.Core.Ecs.Components.Render
{
    /// <summary>
    ///     Covers remaining texture ownership and generation branches of <see cref="Sprite" />.
    /// </summary>
    public sealed class SpriteConditionRemediationTests : IDisposable
    {
        /// <summary>
        ///     The OpenGL resolver field saved for restoration.
        /// </summary>
        private static readonly FieldInfo GlField =
            typeof(Gl).GetField("_getProcAddress", BindingFlags.NonPublic | BindingFlags.Static);

        /// <summary>
        ///     The sprite texture backing field.
        /// </summary>
        private static readonly FieldInfo TextureField =
            typeof(Sprite).GetField("<Texture>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);

        /// <summary>
        ///     The sprite shared texture flag field.
        /// </summary>
        private static readonly FieldInfo TextureSharedField =
            typeof(Sprite).GetField("TextureShared", BindingFlags.NonPublic | BindingFlags.Instance);

        /// <summary>
        ///     The sprite texture generation field.
        /// </summary>
        private static readonly FieldInfo TextureGenerationField =
            typeof(Sprite).GetField("TextureGeneration", BindingFlags.NonPublic | BindingFlags.Instance);

        /// <summary>
        ///     The fake delete-textures delegate.
        /// </summary>
        private static readonly DeleteTextures FakeDeleteTextures = (count, textures) => DeleteCalls += count;

        /// <summary>
        ///     Counts the deleted texture handles.
        /// </summary>
        private static int DeleteCalls;

        /// <summary>
        ///     The resolver delegate field value saved before the test.
        /// </summary>
        private readonly object _savedGl;

        /// <summary>
        ///     Initializes a new instance of the <see cref="SpriteConditionRemediationTests" /> class.
        /// </summary>
        public SpriteConditionRemediationTests() => _savedGl = GlField?.GetValue(null);

        /// <summary>
        ///     Restores the OpenGL resolver after the test.
        /// </summary>
        public void Dispose() => GlField?.SetValue(null, _savedGl);

        /// <summary>
        ///     Verifies texture release decisions for shared, stale and current generation states.
        /// </summary>
        [Fact]
        public void OnExitAndInvalidateTexture_EvaluateOwnershipAndGenerationBranches()
        {
            DeleteCalls = 0;
            Gl.Initialize(ResolveDeleteTextures);
            DeleteTextures warmup = Gl.GlDeleteTextures;
            Assert.NotNull(warmup);
            int generation = Gl.ResolverGeneration;

            Sprite shared = CreateSprite(7u, true, -1);
            shared.OnExit(null);
            Assert.Equal(0, DeleteCalls);
            Assert.Equal(0u, GetTexture(shared));

            Sprite sharedInvalidated = CreateSprite(7u, true, generation);
            sharedInvalidated.InvalidateTexture();
            Assert.Equal(0, DeleteCalls);
            Assert.Equal(0u, GetTexture(sharedInvalidated));

            Sprite stale = CreateSprite(7u, false, generation + 100);
            stale.OnExit(null);
            Assert.Equal(0, DeleteCalls);
            Assert.Equal(0u, GetTexture(stale));

            Sprite staleInvalidated = CreateSprite(7u, false, generation + 100);
            staleInvalidated.InvalidateTexture();
            Assert.Equal(0, DeleteCalls);
            Assert.Equal(0u, GetTexture(staleInvalidated));

            Sprite current = CreateSprite(7u, false, generation);
            current.OnExit(null);
            Assert.Equal(1, DeleteCalls);
            Assert.Equal(0u, GetTexture(current));

            Sprite currentInvalidated = CreateSprite(7u, false, generation);
            currentInvalidated.InvalidateTexture();
            Assert.Equal(2, DeleteCalls);
            Assert.Equal(0u, GetTexture(currentInvalidated));

            Sprite unknownGeneration = CreateSprite(7u, false, -1);
            unknownGeneration.OnExit(null);
            Assert.Equal(3, DeleteCalls);
            Assert.Equal(0u, GetTexture(unknownGeneration));
        }

        /// <summary>
        ///     Resolves the delete-textures entry point for the fake OpenGL command table.
        /// </summary>
        /// <param name="name">Requested OpenGL function name.</param>
        /// <returns>The function pointer when recognized, otherwise zero.</returns>
        private static IntPtr ResolveDeleteTextures(string name)
        {
            if (name == "glDeleteTextures")
            {
                return Marshal.GetFunctionPointerForDelegate(FakeDeleteTextures);
            }

            return IntPtr.Zero;
        }

        /// <summary>
        ///     Creates a sprite with explicit private texture state.
        /// </summary>
        /// <param name="texture">Texture handle.</param>
        /// <param name="shared">Whether the texture is shared.</param>
        /// <param name="generation">Texture generation.</param>
        /// <returns>The configured sprite.</returns>
        private static Sprite CreateSprite(uint texture, bool shared, int generation)
        {
            Sprite sprite = new Sprite(new Context(), "test.bmp", 0);
            object boxed = sprite;
            TextureField?.SetValue(boxed, texture);
            TextureSharedField?.SetValue(boxed, shared);
            TextureGenerationField?.SetValue(boxed, generation);
            return (Sprite) boxed;
        }

        /// <summary>
        ///     Reads the private texture field from the supplied sprite.
        /// </summary>
        /// <param name="sprite">Sprite to inspect.</param>
        /// <returns>The current texture handle.</returns>
        private static uint GetTexture(Sprite sprite)
        {
            object boxed = sprite;
            return (uint) TextureField.GetValue(boxed);
        }
    }
}
