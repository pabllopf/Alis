#if browserwasm
using System.Runtime.InteropServices;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Calls the browser media bridge implemented in web/native/alis_web.c.
    /// </summary>
    internal static class WebMediaBridge
    {
        private const string Library = "emscripten";

        [DllImport(Library, EntryPoint = "alisMediaVideoOpen", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int VideoOpen(byte[] data, int length, [MarshalAs(UnmanagedType.LPUTF8Str)] string mime);

        [DllImport(Library, EntryPoint = "alisMediaVideoPoll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int VideoPoll();

        [DllImport(Library, EntryPoint = "alisMediaVideoSetFrameBuffer", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void VideoSetFrameBuffer(IntPtr buffer, int capacity);

        [DllImport(Library, EntryPoint = "alisMediaVideoWidth", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int VideoWidth();

        [DllImport(Library, EntryPoint = "alisMediaVideoHeight", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int VideoHeight();

        [DllImport(Library, EntryPoint = "alisMediaVideoPlay", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int VideoPlay();

        [DllImport(Library, EntryPoint = "alisMediaVideoPause", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int VideoPause();

        [DllImport(Library, EntryPoint = "alisMediaVideoStop", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int VideoStop();

        [DllImport(Library, EntryPoint = "alisMediaVideoSeek", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int VideoSeek(double milliseconds);

        [DllImport(Library, EntryPoint = "alisMediaVideoSetLoop", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void VideoSetLoop(int loop);

        [DllImport(Library, EntryPoint = "alisMediaVideoSetVolume", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void VideoSetVolume(double volume);

        [DllImport(Library, EntryPoint = "alisMediaVideoSetMuted", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void VideoSetMuted(int muted);

        [DllImport(Library, EntryPoint = "alisMediaVideoClose", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void VideoClose();

        [DllImport(Library, EntryPoint = "alisMediaVideoIsPlaying", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int VideoIsPlaying();

        [DllImport(Library, EntryPoint = "alisMediaVideoIsEnded", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int VideoIsEnded();

        [DllImport(Library, EntryPoint = "alisMediaVideoHasError", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int VideoHasError();

        [DllImport(Library, EntryPoint = "alisMediaVideoDurationMs", CallingConvention = CallingConvention.Cdecl)]
        internal static extern double VideoDurationMs();

        [DllImport(Library, EntryPoint = "alisMediaVideoPositionMs", CallingConvention = CallingConvention.Cdecl)]
        internal static extern double VideoPositionMs();

        [DllImport(Library, EntryPoint = "alisMediaAudioOpen", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int AudioOpen(byte[] data, int length, [MarshalAs(UnmanagedType.LPUTF8Str)] string mime);

        [DllImport(Library, EntryPoint = "alisMediaAudioPlay", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int AudioPlay();

        [DllImport(Library, EntryPoint = "alisMediaAudioPause", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int AudioPause();

        [DllImport(Library, EntryPoint = "alisMediaAudioStop", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int AudioStop();

        [DllImport(Library, EntryPoint = "alisMediaAudioSeek", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int AudioSeek(double milliseconds);

        [DllImport(Library, EntryPoint = "alisMediaAudioSetLoop", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void AudioSetLoop(int loop);

        [DllImport(Library, EntryPoint = "alisMediaAudioSetVolume", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void AudioSetVolume(double volume);

        [DllImport(Library, EntryPoint = "alisMediaAudioSetMuted", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void AudioSetMuted(int muted);

        [DllImport(Library, EntryPoint = "alisMediaAudioClose", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void AudioClose();

        [DllImport(Library, EntryPoint = "alisMediaAudioIsPlaying", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int AudioIsPlaying();

        [DllImport(Library, EntryPoint = "alisMediaAudioIsEnded", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int AudioIsEnded();

        [DllImport(Library, EntryPoint = "alisMediaAudioHasError", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int AudioHasError();

        [DllImport(Library, EntryPoint = "alisMediaAudioDurationMs", CallingConvention = CallingConvention.Cdecl)]
        internal static extern double AudioDurationMs();

        [DllImport(Library, EntryPoint = "alisMediaAudioPositionMs", CallingConvention = CallingConvention.Cdecl)]
        internal static extern double AudioPositionMs();
    }
}
#endif
