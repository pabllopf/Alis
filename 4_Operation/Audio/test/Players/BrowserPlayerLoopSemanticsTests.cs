// --------------------------------------------------------------------------
//  File:BrowserPlayerLoopSemanticsTests.cs
//  Lifecycle checks for the browser OpenAL player resource cleanup
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using Alis.Core.Audio.Players;
using Xunit;

namespace Alis.Core.Audio.Test.Players
{
    /// <summary>
    ///     Ensures <see cref="BrowserPlayer" /> releases its source and buffer handles on stop
    ///     even when the native OpenAL library is unavailable.
    /// </summary>
    public class BrowserPlayerLoopSemanticsTests
    {
        /// <summary>Stopping an uninitialized player clears source/buffer handles and flags.</summary>
        [Fact]
        public void Stop_ClearsSourceAndBufferHandles()
        {
            BrowserPlayer player = (BrowserPlayer)FormatterServices.GetUninitializedObject(typeof(BrowserPlayer));
            player._source = 123;
            player._buffer = 456;

            Task task = player.Stop();

            Assert.Same(Task.CompletedTask, task);
            Assert.Equal(0u, player._source);
            Assert.Equal(0u, player._buffer);
            Assert.False(player.Playing);
            Assert.False(player.Paused);
        }

        /// <summary>Pausing before resources exist keeps the flags consistent.</summary>
        [Fact]
        public void Pause_WithoutSource_SetsPausedFlag()
        {
            BrowserPlayer player = (BrowserPlayer)FormatterServices.GetUninitializedObject(typeof(BrowserPlayer));
            player._source = 0;

            Task task = player.Pause();

            Assert.True(task.IsCompleted);
            Assert.True(player.Paused);
            Assert.False(player.Playing);
        }
    }
}
