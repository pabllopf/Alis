// --------------------------------------------------------------------------
//  File:TestTiming.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Alis.Extension.Network.Test
{
    /// <summary>
    ///     Timer-based waiting helper for asynchronous integration tests.
    /// </summary>
    internal static class TestTiming
    {
        /// <summary>
        ///     Waits for the next timer tick using a dedicated <see cref="PeriodicTimer" />.
        /// </summary>
        /// <param name="milliseconds">The wait duration in milliseconds.</param>
        /// <param name="cancellationToken">An optional cancellation token.</param>
        public static async Task WaitAsync(int milliseconds, CancellationToken cancellationToken = default)
        {
            using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromMilliseconds(milliseconds));
            await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
