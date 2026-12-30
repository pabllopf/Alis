using System;
using System.Threading;
using Alis.Core.Aspect.Time;
using Alis.Core.Sample.Validation;

namespace Alis.Core.Sample.Validators
{
    /// <summary>
    ///     Validates the high-resolution Clock time module.
    /// </summary>
    internal static class TimeValidator
    {
        /// <summary>Creates the Time validation module.</summary>
        internal static ValidationModule Create()
        {
            return new ValidationModule(
                "time",
                "Alis.Core.Aspect.Time",
                "Clock lifecycle, measurement and reset semantics",
                new ValidationCheck(
                    "time.lifecycle",
                    "Start, Stop, Restart and Reset transition the clock state correctly.",
                    ValidateLifecycle),
                new ValidationCheck(
                    "time.measurement",
                    "Running clocks accumulate real elapsed time and expose consistent units.",
                    ValidateMeasurement));
        }

        /// <summary>
        /// Validates the lifecycle
        /// </summary>
        private static void ValidateLifecycle()
        {
            Clock clock = new Clock();
            AssertEx.False(clock.IsRunning, "A new clock must be stopped.");
            AssertEx.Equal(0L, clock.ElapsedMilliseconds, "A new clock must have zero elapsed time.");
            AssertEx.Equal(0L, clock.ElapsedSeconds, "A new clock must have zero elapsed seconds.");

            clock.Start();
            AssertEx.True(clock.IsRunning, "Start must mark the clock as running.");
            clock.Stop();
            AssertEx.False(clock.IsRunning, "Stop must mark the clock as stopped.");
            TimeSpan stoppedElapsed = clock.Elapsed;
            clock.Stop();
            AssertEx.Equal(stoppedElapsed, clock.Elapsed, "Stop on a stopped clock must be a no-op.");
            clock.Start();
            clock.Stop();
            AssertEx.True(clock.Elapsed >= stoppedElapsed, "Resuming a clock must accumulate elapsed time.");

            clock.Restart();
            AssertEx.True(clock.IsRunning, "Restart must start the clock.");
            AssertEx.True(clock.ElapsedMilliseconds < 1000, "Restart must reset elapsed time to zero.");
            clock.Stop();

            clock.Reset();
            AssertEx.False(clock.IsRunning, "Reset must stop the clock.");
            AssertEx.Equal(TimeSpan.Zero, clock.Elapsed, "Reset must clear accumulated elapsed time.");
        }

        /// <summary>
        /// Validates the measurement
        /// </summary>
        private static void ValidateMeasurement()
        {
            Clock clock = Clock.Create();
            AssertEx.True(clock.IsRunning, "Clock.Create must return a running clock.");
            Thread.Sleep(25);
            clock.Stop();
            AssertEx.True(clock.IsRunning == false, "The measured clock must be stopped.");
            AssertEx.True(clock.ElapsedMilliseconds >= 15, "Elapsed milliseconds must reflect the measured delay.");
            AssertEx.True(clock.ElapsedTicks > 0, "Elapsed ticks must be positive.");
            AssertEx.Equal(clock.ElapsedMilliseconds / 1000, clock.ElapsedSeconds, "ElapsedSeconds must be derived from milliseconds.");
            AssertEx.NotNullOrEmpty(clock.ToString(), "Clock.ToString must return a readable duration.");
            long firstElapsed = clock.ElapsedMilliseconds;
            clock.Restart();
            Thread.Sleep(5);
            clock.Stop();
            AssertEx.True(clock.ElapsedMilliseconds >= 0 && clock.ElapsedMilliseconds < firstElapsed + 500,
                "Restart must measure a fresh shorter interval.");
        }
    }
}
