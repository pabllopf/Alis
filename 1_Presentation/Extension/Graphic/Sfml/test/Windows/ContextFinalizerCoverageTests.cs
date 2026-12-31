using System;
using System.Runtime.CompilerServices;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Windows
{
    /// <summary>
    ///     Covers the native-context finalizer using an unrooted weak reference so collection
    ///     does not depend on the caller's local lifetime.
    /// </summary>
    public class ContextFinalizerCoverageTests
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference CreateUnrootedContext()
        {
            Context context = new Context();
            context.SetActive(false);
            return new WeakReference(context);
        }

        /// <summary>
        ///     Verifies an unreachable context is finalized and releases its native handle.
        /// </summary>
        [Fact]
        public void Finalizer_WithUnrootedContext_DestroysNativeContext()
        {
            WeakReference reference = CreateUnrootedContext();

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
