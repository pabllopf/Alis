// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:UnixPlayerBaseLoopBranchCoverageTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Alis.Core.Audio.Players;
using Alis.Core.Audio.Test.Players.Attributes;
using Xunit;

namespace Alis.Core.Audio.Test.Players
{
    /// <summary>
    ///     Covers the background loop branch conditions in <see cref="UnixPlayerBase.PlayLoop" />.
    /// </summary>
    public class UnixPlayerBaseLoopBranchCoverageTests
    {
        /// <summary>
        ///     The loop replays the file and then exits when playback stops before the loop
        ///     condition is evaluated again.
        /// </summary>
        [UnixOnly]
        public async Task PlayLoop_WhenPlayingStopsBetweenIterations_ExitsLoop()
        {
            HookedLoopPlayer player = new HookedLoopPlayer();
            string audioFile = Path.GetTempFileName();

            try
            {
                player.OnSecondCommand = () => SetBackingField(player, "<Playing>k__BackingField", false);

                await player.PlayLoop(audioFile, true);

                await WaitForAsync(() => player.CommandCount >= 2, TimeSpan.FromSeconds(5));

                Assert.False(player.Playing);
                Assert.Equal(2, player.CommandCount);
            }
            finally
            {
                await player.Stop();
                File.Delete(audioFile);
            }
        }

        /// <summary>
        ///     The loop exits when its token changes before the loop condition is evaluated again.
        /// </summary>
        [UnixOnly]
        public async Task PlayLoop_WhenLoopTokenChangesBetweenIterations_ExitsLoop()
        {
            HookedLoopPlayer player = new HookedLoopPlayer();
            string audioFile = Path.GetTempFileName();

            try
            {
                player.OnSecondCommand = () => SetBackingField(player, "<LoopToken>k__BackingField", new object());

                await player.PlayLoop(audioFile, true);

                await WaitForAsync(() => player.CommandCount >= 2, TimeSpan.FromSeconds(5));

                int commandCount = player.CommandCount;
                await TestTiming.WaitAsync(300);

                Assert.True(player.Playing);
                Assert.Equal(commandCount, player.CommandCount);
            }
            finally
            {
                await player.Stop();
                File.Delete(audioFile);
            }
        }

        /// <summary>
        ///     The loop exits when playback stops while the background loop is waiting between
        ///     iterations.
        /// </summary>
        [UnixOnly]
        public async Task PlayLoop_WhenPlayingStopsDuringDelay_BreaksLoop()
        {
            HookedLoopPlayer player = new HookedLoopPlayer { Duration = 0.4 };
            string audioFile = Path.GetTempFileName();

            try
            {
                await player.PlayLoop(audioFile, true);

                // Wait until the first iteration completed. The loop is now inside the delay
                // that precedes the state check, so the change is always observed by that check.
                await WaitForAsync(() => player.CommandCount >= 2, TimeSpan.FromSeconds(5));
                await TestTiming.WaitAsync(100);
                int commandCount = player.CommandCount;

                SetBackingField(player, "<Playing>k__BackingField", false);
                await TestTiming.WaitAsync(400);

                Assert.False(player.Playing);
                Assert.Equal(commandCount, player.CommandCount);
            }
            finally
            {
                await player.Stop();
                File.Delete(audioFile);
            }
        }

        /// <summary>
        ///     The loop exits when its token changes while the background loop is waiting between
        ///     iterations.
        /// </summary>
        [UnixOnly]
        public async Task PlayLoop_WhenLoopTokenChangesDuringDelay_BreaksLoop()
        {
            HookedLoopPlayer player = new HookedLoopPlayer { Duration = 0.4 };
            string audioFile = Path.GetTempFileName();

            try
            {
                await player.PlayLoop(audioFile, true);

                await WaitForAsync(() => player.CommandCount >= 2, TimeSpan.FromSeconds(5));
                await TestTiming.WaitAsync(100);
                int commandCount = player.CommandCount;

                SetBackingField(player, "<LoopToken>k__BackingField", new object());
                await TestTiming.WaitAsync(400);

                Assert.True(player.Playing);
                Assert.Equal(commandCount, player.CommandCount);
            }
            finally
            {
                await player.Stop();
                File.Delete(audioFile);
            }
        }

        /// <summary>
        ///     Waits until a condition becomes true or the timeout expires.
        /// </summary>
        /// <param name="condition">The condition to wait for.</param>
        /// <param name="timeout">The maximum wait time.</param>
        private static async Task WaitForAsync(Func<bool> condition, TimeSpan timeout)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            while (!condition())
            {
                Assert.True(stopwatch.Elapsed < timeout, "The expected playback state was not reached in time.");
                await TestTiming.WaitAsync(10);
            }
        }

        /// <summary>
        ///     Sets an auto-property backing field through reflection.
        /// </summary>
        /// <param name="target">The target object.</param>
        /// <param name="name">The backing field name.</param>
        /// <param name="value">The new value.</param>
        private static void SetBackingField(object target, string name, object value)
        {
            FieldInfo field = typeof(UnixPlayerBase).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(target, value);
        }

        /// <summary>
        ///     Player that invokes a hook when the background loop builds its second command.
        /// </summary>
        private sealed class HookedLoopPlayer : UnixPlayerBase
        {
            /// <summary>
            ///     The number of playback commands built so far.
            /// </summary>
            private int _commandCount;

            /// <summary>
            ///     Gets the number of playback commands built so far.
            /// </summary>
            internal int CommandCount => Volatile.Read(ref _commandCount);

            /// <summary>
            ///     Gets or sets the duration reported to the base loop. The base subtracts 0.1s,
            ///     so the effective delay is <see cref="Duration" /> - 0.1s.
            /// </summary>
            internal double Duration { get; set; } = 0.2;

            /// <summary>
            ///     Called when the background loop builds its second command.
            /// </summary>
            internal Action OnSecondCommand;

            /// <summary>
            ///     Sets the volume using the specified percent.
            /// </summary>
            /// <param name="percent">The percent.</param>
            public override Task SetVolume(byte percent) => Task.CompletedTask;

            /// <summary>
            ///     Gets the bash command using the specified file name.
            /// </summary>
            /// <param name="fileName">The file name.</param>
            /// <returns>The command.</returns>
            internal override string GetBashCommand(string fileName)
            {
                if (Interlocked.Increment(ref _commandCount) == 2)
                {
                    OnSecondCommand?.Invoke();
                }

                return "true";
            }

            /// <summary>
            ///     Gets the configured duration so the background loop wakes up quickly.
            /// </summary>
            /// <param name="fileName">The file name.</param>
            /// <returns>The duration.</returns>
            internal override double GetAudioDuration(string fileName) => Duration;
        }
    }
}
