using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Alis.Core.Audio.Players;

namespace Alis.Core.Audio.Test.Players
{
    /// <summary>
    ///     Loads the deterministic test-only OpenAL shim and exercises BrowserPlayer's native
    ///     failure branches before any test has resolved OpenAL entry points.
    /// </summary>
    internal static class OpenAlShimBootstrap
    {
        [DllImport("openal32", EntryPoint = "alis_openal_shim_set_mode", CallingConvention = CallingConvention.Cdecl)]
        private static extern void SetShimMode(int mode);

        internal static IntPtr ShimHandle { get; private set; }

        internal static bool IsBlocking { get; private set; }

        internal static bool DeviceFailureObserved { get; private set; }

        internal static bool ContextFailureObserved { get; private set; }

        internal static bool MakeCurrentFailureObserved { get; private set; }

        internal static bool PauseCatchObserved { get; private set; }

        internal static bool StopCatchObserved { get; private set; }

        internal static bool SetVolumeCatchObserved { get; private set; }

        internal static void InitializeShim()
        {
            string shimPath = GetShimPath();
            if (File.Exists(shimPath))
            {
                ShimHandle = NativeLibrary.Load(shimPath);
            }
        }

        internal static void RunFailureScenarios()
        {
            if (ShimHandle == IntPtr.Zero)
            {
                return;
            }

            SetShimMode(1);
            DeviceFailureObserved = ThrowsOpenAlException(() => { _ = new BrowserPlayer(); }, "open the OpenAL device");

            SetShimMode(2);
            ContextFailureObserved = ThrowsOpenAlException(() => { _ = new BrowserPlayer(); }, "create the OpenAL context");

            SetShimMode(3);
            MakeCurrentFailureObserved = ThrowsOpenAlException(() => { _ = new BrowserPlayer(); }, "activate the OpenAL context");

            SetShimMode(0);
            IsBlocking = true;
            try
            {
                BrowserPlayer pausePlayer = CreateUninitializedPlayer();
                pausePlayer._source = 41;
                Task pauseTask = pausePlayer.Pause();
                PauseCatchObserved = pauseTask.IsCompleted && pausePlayer.Paused && !pausePlayer.Playing;

                BrowserPlayer stopPlayer = CreateUninitializedPlayer();
                stopPlayer._source = 42;
                stopPlayer._buffer = 43;
                Task stopTask = stopPlayer.Stop();
                StopCatchObserved = stopTask.IsCompleted &&
                                    stopPlayer._source == 0 &&
                                    stopPlayer._buffer == 0 &&
                                    !stopPlayer.Playing &&
                                    !stopPlayer.Paused;

                BrowserPlayer volumePlayer = CreateUninitializedPlayer();
                volumePlayer._source = 44;
                Task volumeTask = volumePlayer.SetVolume(255);
                SetVolumeCatchObserved = volumeTask.IsCompleted && volumeTask.Status == TaskStatus.RanToCompletion;
            }
            finally
            {
                IsBlocking = false;
                SetShimMode(0);
            }
        }

        private static BrowserPlayer CreateUninitializedPlayer()
            => (BrowserPlayer) RuntimeHelpers.GetUninitializedObject(typeof(BrowserPlayer));

        private static bool ThrowsOpenAlException(Action action, string expectedMessage)
        {
            try
            {
                action();
                return false;
            }
            catch (InvalidOperationException exception)
            {
                return exception.Message.Contains("OpenAL", StringComparison.Ordinal) &&
                       exception.Message.Contains(expectedMessage, StringComparison.Ordinal);
            }
        }

        private static string GetShimPath()
        {
            string directory = Path.GetDirectoryName(typeof(OpenAlShimBootstrap).Assembly.Location) ?? string.Empty;
            if (OperatingSystem.IsMacOS())
            {
                return Path.Combine(directory, "libalis_openal_shim.dylib");
            }

            if (OperatingSystem.IsLinux())
            {
                return Path.Combine(directory, "libalis_openal_shim.so");
            }

            return Path.Combine(directory, "alis_openal_shim.dll");
        }
    }
}
