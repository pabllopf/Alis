using System;
using System.Runtime.CompilerServices;
using Alis.Extension.Graphic.Sfml.Systems;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Windows
{
    /// <summary>
    ///     Covers the finalizer failure path of <see cref="Context" /> when native destruction is unavailable.
    /// </summary>
    public class ContextFinalizerFailureCoverageTests
    {
        /// <summary>
        ///     Creates an unrooted context without invoking its native constructor.
        /// </summary>
        /// <returns>The weak reference to the context.</returns>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference CreateUninitializedContext()
        {
            Context context = NativeUnavailableScope.CreateWithoutConstructor<Context>();
            return new WeakReference(context);
        }

        /// <summary>
        ///     Verifies the finalizer swallows native destruction failures while the window library is unavailable.
        /// </summary>
        [Fact]
        public void ShouldSwallowNativeDestructionFailureDuringFinalization()
        {
            WeakReference reference = CreateUninitializedContext();

            using (NativeUnavailableScope.BlockAllThreads(Csfml.Window))
            {
                for (int i = 0; i < 3 && reference.IsAlive; i++)
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                }

                Assert.False(reference.IsAlive);
            }
        }
    }
}
