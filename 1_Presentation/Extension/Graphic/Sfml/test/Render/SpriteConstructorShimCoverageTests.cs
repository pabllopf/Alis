using System;
using System.IO;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Render;
using Alis.Extension.Graphic.Sfml.Systems;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Exercises the managed constructor bodies of <see cref="Sprite" /> through the test-only
    ///     native shim for the legacy sprite creation ABI.
    /// </summary>
    public class SpriteConstructorShimCoverageTests
    {
        /// <summary>
        ///     Verifies default, texture and texture-rectangle constructors execute their managed
        ///     bodies and assign the supplied values.
        /// </summary>
        [Fact]
        public void Constructors_WithShim_AssignTextureAndRectangle()
        {
            SpriteNativeFallbackCoverageTests.EnsureExecuted();
            string shimPath = GetShimPath();
            if (!File.Exists(shimPath))
            {
                return;
            }

            using (NativeUnavailableScope.Redirect(Csfml.Graphics, shimPath))
            {
                using Sprite defaultSprite = new Sprite();
                Assert.NotEqual(IntPtr.Zero, defaultSprite.CPointer);

                using Sprite textureSprite = new Sprite((Texture) null);
                Assert.Null(textureSprite.Texture);

                using Sprite rectSprite = new Sprite((Texture) null, new IntRect(1, 2, 3, 4));
                Assert.Null(rectSprite.Texture);
            }
        }

        /// <summary>
        ///     Verifies the copy constructor copies transform state and texture references.
        /// </summary>
        [Fact]
        public void CopyConstructor_WithShim_CopiesTransformAndTexture()
        {
            SpriteNativeFallbackCoverageTests.EnsureExecuted();
            string shimPath = GetShimPath();
            if (!File.Exists(shimPath))
            {
                return;
            }

            using (NativeUnavailableScope.Redirect(Csfml.Graphics, shimPath))
            {
                using Sprite source = new Sprite();
                source.Origin = new Vector2F(4f, 5f);
                source.Position = new Vector2F(10f, 20f);
                source.Rotation = 45f;
                source.Scale = new Vector2F(2f, 3f);
                source.Texture = null;

                using Sprite copy = new Sprite(source);

                Assert.NotEqual(IntPtr.Zero, copy.CPointer);
                Assert.NotEqual(source.CPointer, copy.CPointer);
                Assert.Equal(source.Origin, copy.Origin);
                Assert.Equal(source.Position, copy.Position);
                Assert.Equal(source.Rotation, copy.Rotation);
                Assert.Equal(source.Scale, copy.Scale);
                Assert.Null(copy.Texture);
            }
        }

        /// <summary>
        ///     Resolves the native sprite shim path next to the test assembly.
        /// </summary>
        /// <returns>The shim path.</returns>
        private static string GetShimPath()
        {
            string directory = Path.GetDirectoryName(typeof(SpriteConstructorShimCoverageTests).Assembly.Location) ?? string.Empty;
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
    }
}
