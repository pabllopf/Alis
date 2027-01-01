using System.Reflection;
using Alis.Extension.Graphic.Sfml.Systems;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Windows
{
    /// <summary>
    ///     Covers the finalizer exception-swallowing path of <see cref="Context" /> directly.
    /// </summary>
    public class ContextFinalizerDirectCoverageTests
    {
        /// <summary>
        ///     Verifies the finalizer swallows the native destruction failure when the window
        ///     library is blocked in the current asynchronous flow.
        /// </summary>
        [Fact]
        public void Finalize_WhenNativeWindowLibraryUnavailable_SwallowsFailure()
        {
            Context context = NativeUnavailableScope.CreateWithoutConstructor<Context>();
            MethodInfo finalizer = typeof(Context).GetMethod("Finalize",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(finalizer);

            using (NativeUnavailableScope.Block(Csfml.Window))
            {
                System.Exception exception = Record.Exception(() => finalizer.Invoke(context, null));
                Assert.Null(exception);
            }

            System.GC.SuppressFinalize(context);
        }
    }
}
