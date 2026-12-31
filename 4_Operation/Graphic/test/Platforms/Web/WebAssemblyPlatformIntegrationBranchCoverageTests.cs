using System;
using Alis.Core.Graphic.Platforms;
using Alis.Core.Graphic.Platforms.Web;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Web
{
    /// <summary>
    ///     Covers the remaining reachable validation and factory branches of
    ///     <see cref="WebAssemblyPlatformIntegration" /> and <see cref="MultiplatformGameEngine" />.
    /// </summary>
    public class WebAssemblyPlatformIntegrationBranchCoverageTests
    {
        /// <summary>
        ///     Custom platform type distinct from <see cref="WebAssemblyPlatform" /> used to exercise
        ///     the JIT reflection factory registration path.
        /// </summary>
        public sealed class RegisteredCustomPlatform : WebAssemblyPlatform
        {
        }

        private sealed class NonManagedDisposeEngine : MultiplatformGameEngine
        {
            public NonManagedDisposeEngine(
                WebAssemblyGameContext gameContext,
                InputManager inputManager,
                DisplayManager displayManager)
                : base(gameContext, inputManager, displayManager)
            {
            }

            public void DisposeWithoutManagedResources() => Dispose(false);
        }

        /// <summary>
        ///     Verifies a null platform name is rejected with the documented exception.
        /// </summary>
        [Fact]
        public void GetPlatform_NullName_ThrowsPlatformNotSupportedException()
        {
            PlatformNotSupportedException exception =
                Assert.Throws<PlatformNotSupportedException>(() => WebAssemblyPlatformIntegration.GetPlatform(null));

            Assert.Contains("not supported", exception.Message, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     Verifies the type-based registration overload validates names and types before lookup.
        /// </summary>
        [Fact]
        public void RegisterPlatform_Type_RejectsBlankNameAndNullType()
        {
            Assert.Throws<ArgumentException>(() =>
                WebAssemblyPlatformIntegration.RegisterPlatform(" ", typeof(WebAssemblyPlatform)));
            Assert.Throws<ArgumentNullException>(() =>
                WebAssemblyPlatformIntegration.RegisterPlatform("CustomNullType", (Type)null));
        }

        /// <summary>
        ///     Verifies a custom INativePlatform type registers through the reflection factory and
        ///     yields a fresh instance for each lookup on JIT hosts.
        /// </summary>
        [Fact]
        public void RegisterPlatform_CustomPlatformType_ReflectionFactoryCreatesInstances()
        {
            WebAssemblyPlatformIntegration.RegisterPlatform(
                "CustomReflectionType",
                typeof(RegisteredCustomPlatform));

            INativePlatform first = WebAssemblyPlatformIntegration.GetPlatform("CustomReflectionType");
            INativePlatform second = WebAssemblyPlatformIntegration.GetPlatform("CustomReflectionType");

            Assert.IsType<RegisteredCustomPlatform>(first);
            Assert.IsType<RegisteredCustomPlatform>(second);
            Assert.NotSame(first, second);
        }

        /// <summary>
        ///     Verifies the span overload reports the total registry count even when the destination
        ///     cannot hold every name.
        /// </summary>
        [Fact]
        public void GetSupportedPlatforms_SmallDestination_TruncatesAndReturnsTotalCount()
        {
            string[] all = WebAssemblyPlatformIntegration.GetSupportedPlatforms();
            int total = WebAssemblyPlatformIntegration.GetSupportedPlatforms(all.AsSpan());
            string[] destination = new string[2];

            int copied = WebAssemblyPlatformIntegration.GetSupportedPlatforms(destination.AsSpan());

            Assert.Equal(total, copied);
            Assert.NotEmpty(destination[0]);
            Assert.NotEmpty(destination[1]);
            Assert.Equal(total, WebAssemblyPlatformIntegration.GetSupportedPlatforms(Span<string>.Empty));
        }

        /// <summary>
        ///     Verifies the disposal path without managed resources marks the engine disposed without
        ///     attempting to dispose a null game context.
        /// </summary>
        [Fact]
        public void MultiplatformGameEngine_DisposeWithoutManagedResources_Completes()
        {
            NonManagedDisposeEngine engine = new NonManagedDisposeEngine(null, null, null);

            engine.DisposeWithoutManagedResources();
            engine.Dispose();

            Assert.Null(engine.GameContext);
        }
    }
}
