using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Alis.Core.Aspect.Memory;
using Alis.Core.Audio;
using Alis.Core.Graphic;

using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Kind of preview currently hosted by the assets window.
    /// </summary>
    public enum AssetPreviewKind
    {
        /// <summary>
        /// The none asset preview kind
        /// </summary>
        None,
        /// <summary>
        /// The image asset preview kind
        /// </summary>
        Image,
        /// <summary>
        /// The audio asset preview kind
        /// </summary>
        Audio,
        /// <summary>
        /// The video asset preview kind
        /// </summary>
        Video
    }

    /// <summary>
    ///     Owns the decoded image, integrated audio player and frame-by-frame video player used by
    ///     the assets preview panel. Desktop video decoding uses the repository FFmpeg module;
    ///     browser builds stream through hidden native media elements into an OpenGL texture.
    /// </summary>
    public sealed class AssetPreviewController : IDisposable
    {
        /// <summary>
        /// The max web video width
        /// </summary>
        private const int MaxWebVideoWidth = 480;
        /// <summary>
        /// The max web video height
        /// </summary>
        private const int MaxWebVideoHeight = 270;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;
#if browserwasm
        private IntPtr _webFrameBuffer;
        private int _webFrameCapacity;
#endif

#if !browserwasm
        /// <summary>
        /// The native audio player
        /// </summary>
        private Player _nativeAudioPlayer;
        /// <summary>
        /// The stopwatch
        /// </summary>
        private readonly Stopwatch _nativeAudioClock = new Stopwatch();
        /// <summary>
        /// The native audio accumulated
        /// </summary>
        private double _nativeAudioAccumulated;
        /// <summary>
        /// The native audio playing
        /// </summary>
        private bool _nativeAudioPlaying;
        /// <summary>
        /// The native audio paused
        /// </summary>
        private bool _nativeAudioPaused;
        /// <summary>
        /// The native audio duration
        /// </summary>
        private double _nativeAudioDuration;
        /// <summary>
        /// The empty
        /// </summary>
        private string _nativeAudioPath = string.Empty;
        /// <summary>
        /// The native video source
        /// </summary>
        private NativeVideoSource _nativeVideoSource;
        /// <summary>
        /// The native video frame rgb
        /// </summary>
        private byte[] _nativeVideoFrameRgb;
        /// <summary>
        /// The native video frame width
        /// </summary>
        private int _nativeVideoFrameWidth;
        /// <summary>
        /// The native video frame height
        /// </summary>
        private int _nativeVideoFrameHeight;
        /// <summary>
        /// The native video player
        /// </summary>
        private Player _nativeVideoPlayer;
        /// <summary>
        /// The empty
        /// </summary>
        private string _nativeVideoPath = string.Empty;
        /// <summary>
        /// The native video fps
        /// </summary>
        private double _nativeVideoFps = 25.0;
        /// <summary>
        /// The native video clock
        /// </summary>
        private double _nativeVideoClock;
        /// <summary>
        /// The native video seek base
        /// </summary>
        private double _nativeVideoSeekBase;
        /// <summary>
        /// The next native frame time
        /// </summary>
        private double _nextNativeFrameTime;
        /// <summary>
        /// The native video frame number
        /// </summary>
        private int _nativeVideoFrameNumber;
        /// <summary>
        /// The native video playing
        /// </summary>
        private bool _nativeVideoPlaying;
        /// <summary>
        /// The native video paused
        /// </summary>
        private bool _nativeVideoPaused;
#endif

        /// <summary>Gets the current preview kind.</summary>
        public AssetPreviewKind Kind { get; private set; }

        /// <summary>Gets the stable key of the selected asset.</summary>
        public string Key { get; private set; } = string.Empty;

        /// <summary>Gets the project-relative asset path, if available.</summary>
        public string RelativePath { get; private set; } = string.Empty;

        /// <summary>Gets a user-facing error message when loading or playback failed.</summary>
        public string Error { get; private set; } = string.Empty;

        /// <summary>Gets the technical metadata line for the selected asset.</summary>
        public string Format { get; private set; } = string.Empty;

        /// <summary>Gets the decoded texture for image previews (cached by <see cref="TextureLibrary" />).</summary>
        public IntPtr ImageTexture { get; private set; }

        /// <summary>Gets the source image width in pixels.</summary>
        public int ImageWidth { get; private set; }

        /// <summary>Gets the source image height in pixels.</summary>
        public int ImageHeight { get; private set; }

        /// <summary>Gets whether the image looks like a sprite sheet.</summary>
        public bool IsSpriteSheet { get; private set; }

        /// <summary>Gets or sets the sprite sheet column count used by the preview overlay.</summary>
        public int SpriteColumns { get; set; } = 1;

        /// <summary>Gets or sets the sprite sheet row count used by the preview overlay.</summary>
        public int SpriteRows { get; set; } = 1;

        /// <summary>Gets or sets the highlighted sprite frame.</summary>
        public int SpriteFrame { get; set; }

        /// <summary>Gets the current video frame texture.</summary>
        public IntPtr VideoTexture { get; private set; }

        /// <summary>Gets the decoded video frame width.</summary>
        public int VideoWidth { get; private set; }

        /// <summary>Gets the decoded video frame height.</summary>
        public int VideoHeight { get; private set; }

        /// <summary>Gets the media duration in seconds, or zero when unknown.</summary>
        public double DurationSeconds { get; private set; }

        /// <summary>Gets the playback position in seconds.</summary>
        public double PositionSeconds { get; private set; }

        /// <summary>Gets whether media is currently playing.</summary>
        public bool IsPlaying { get; private set; }

        /// <summary>Gets whether media reached its end.</summary>
        public bool IsEnded { get; private set; }

        /// <summary>Gets whether the current backend supports arbitrary seeking.</summary>
        public bool CanSeek { get; private set; }

        /// <summary>Gets the current playback volume on a 0..1 scale.</summary>
        public float Volume { get; private set; } = 1f;

        /// <summary>Gets whether audio output is muted.</summary>
        public bool Muted { get; private set; }

        /// <summary>Gets whether playback loops.</summary>
        public bool Loop { get; private set; }

        /// <summary>Gets whether the current asset is a media preview with transport controls.</summary>
        public bool HasTransport => Kind == AssetPreviewKind.Audio || Kind == AssetPreviewKind.Video;

        /// <summary>
        ///     Opens an image or sprite sheet in the preview.
        /// </summary>
        public void OpenImage(string key, string relativePath, string projectRoot)
        {
            Close();
            Key = key ?? string.Empty;
            RelativePath = relativePath ?? string.Empty;
            Kind = AssetPreviewKind.Image;
            try
            {
                string normalized = FileDisplayPath(relativePath);
                ImageTexture = TextureLibrary.GetOrLoad(normalized, projectRoot);
                if (ImageTexture == IntPtr.Zero ||
                    !TextureLibrary.TryGetImageSize(normalized, projectRoot, out int width, out int height))
                {
                    Error = Loc.T("Could not decode the image (formats: PNG, BMP, JPEG).");
                    ImageTexture = IntPtr.Zero;
                    return;
                }

                ImageWidth = width;
                ImageHeight = height;
                string stem = Path.GetFileNameWithoutExtension(relativePath ?? string.Empty);
                bool namedSheet = EditorIcons.IsSpriteSheetName(stem);
                bool aspectSheet = height > 0 && width >= height * 2 && (width % height) == 0;
                IsSpriteSheet = namedSheet || aspectSheet;
                EditorIcons.DetectSpriteSheetGrid(relativePath, width, height,
                    out int columns, out int rows);
                SpriteColumns = columns;
                SpriteRows = rows;

                SpriteFrame = 0;
                Format = $"{width} x {height} px  ·  {Path.GetExtension(relativePath ?? string.Empty).TrimStart('.').ToUpperInvariant()}";
            }
            catch (Exception exception)
            {
                Error = exception.Message;
                ImageTexture = IntPtr.Zero;
            }
        }

        /// <summary>
        ///     Opens an audio asset and optionally starts playback immediately.
        /// </summary>
        public void OpenAudio(string key, string locator, string relativePath, bool embedded, bool autoPlay)
        {
            Close();
            Key = key ?? string.Empty;
            RelativePath = relativePath ?? string.Empty;
            Kind = AssetPreviewKind.Audio;
            try
            {
                string extension = Path.GetExtension(relativePath ?? string.Empty).ToLowerInvariant();
                if (extension == ".mid" || extension == ".midi")
                {
                    Error = Loc.T("MIDI files cannot be played directly in the preview.");
                    return;
                }

#if browserwasm
                byte[] bytes = ReadBytes(embedded, locator);
                if (bytes == null || bytes.Length == 0)
                {
                    Error = Loc.T("Could not read the audio file.");
                    return;
                }

                TryParseWavMetadata(bytes, out double wavDuration, out string wavFormat);
                DurationSeconds = wavDuration;
                Format = string.IsNullOrEmpty(wavFormat) ? extension.TrimStart('.').ToUpperInvariant() : wavFormat;
                bool opened;
                GCHandle audioHandle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
                try
                {
                    opened = WebMediaBridge.AudioOpen(audioHandle.AddrOfPinnedObject(), bytes.Length, MimeCodeForExtension(extension)) != 0;
                }
                finally
                {
                    audioHandle.Free();
                }

                if (!opened)
                {
                    Error = Loc.T("The browser could not open the audio.");
                    return;
                }

                CanSeek = true;
                ApplyAudioSettingsWeb();
                if (autoPlay)
                {
                    Play();
                }
#else
                string nativePath = ResolveNativePath(embedded, locator);
                if (string.IsNullOrEmpty(nativePath) || !File.Exists(nativePath))
                {
                    Error = Loc.T("Could not locate the audio file.");
                    return;
                }

                _nativeAudioPath = nativePath;
                _nativeAudioDuration = TryReadWavFileMetadata(nativePath, extension, out string format);
                DurationSeconds = _nativeAudioDuration;
                Format = string.IsNullOrEmpty(format) ? extension.TrimStart('.').ToUpperInvariant() : format;
                CanSeek = false;
                _nativeAudioPlayer = new Player();
                if (autoPlay)
                {
                    Play();
                }
#endif
            }
            catch (Exception exception)
            {
                Error = exception.Message;
            }
        }

        /// <summary>
        ///     Opens a video asset and optionally starts playback immediately.
        /// </summary>
        public void OpenVideo(string key, string locator, string relativePath, bool embedded, bool autoPlay)
        {
            Close();
            Key = key ?? string.Empty;
            RelativePath = relativePath ?? string.Empty;
            Kind = AssetPreviewKind.Video;
            try
            {
                string extension = Path.GetExtension(relativePath ?? string.Empty).ToLowerInvariant();
#if browserwasm
                byte[] bytes = ReadBytes(embedded, locator);
                if (bytes == null || bytes.Length == 0)
                {
                    Error = Loc.T("Could not read the video file.");
                    return;
                }

                if (_webFrameBuffer == IntPtr.Zero)
                {
                    _webFrameCapacity = MaxWebVideoWidth * MaxWebVideoHeight * 4;
                    _webFrameBuffer = Marshal.AllocHGlobal(_webFrameCapacity);
                }

                bool opened;
                GCHandle videoHandle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
                try
                {
                    opened = WebMediaBridge.VideoOpen(videoHandle.AddrOfPinnedObject(), bytes.Length, MimeCodeForExtension(extension)) != 0;
                }
                finally
                {
                    videoHandle.Free();
                }

                if (!opened)
                {
                    Error = Loc.T("The browser could not open the video.");
                    return;
                }

                WebMediaBridge.VideoSetFrameBuffer(_webFrameBuffer, _webFrameCapacity);
                CanSeek = true;
                Format = extension.TrimStart('.').ToUpperInvariant();
                ApplyVideoSettingsWeb();
                if (autoPlay)
                {
                    Play();
                }
#else
                string nativePath = ResolveNativePath(embedded, locator);
                if (string.IsNullOrEmpty(nativePath) || !File.Exists(nativePath))
                {
                    Error = Loc.T("Could not locate the video file.");
                    return;
                }

                _nativeVideoPath = nativePath;
                _nativeVideoSource = new NativeVideoSource();
                if (!_nativeVideoSource.Open(nativePath))
                {
                    throw new InvalidDataException(_nativeVideoSource.Error);
                }

                _nativeVideoFps = _nativeVideoSource.FrameRate > 0.1 ? _nativeVideoSource.FrameRate : 25.0;
                if (_nativeVideoFps > 60.0)
                {
                    _nativeVideoFps = 60.0;
                }

                DurationSeconds = _nativeVideoSource.Duration;
                CanSeek = false;
                Format = $"{(string.IsNullOrEmpty(_nativeVideoSource.Codec) ? extension.TrimStart('.').ToUpperInvariant() : _nativeVideoSource.Codec.ToUpperInvariant())}  ·  {_nativeVideoSource.Width} x {_nativeVideoSource.Height}";
                LoadNativeVideoAt(0.0);
                if (autoPlay)
                {
                    Play();
                }
#endif
            }
            catch (Exception exception)
            {
                Error = Loc.F("Could not open the video. {0}", exception.Message);
                CloseMediaPlayback();
            }
        }

        /// <summary>
        ///     Advances media playback and uploads newly decoded video frames to a texture.
        /// </summary>
        public void Update(float deltaTime)
        {
            if (_disposed || Kind == AssetPreviewKind.None || Kind == AssetPreviewKind.Image)
            {
                return;
            }

#if browserwasm
            if (Kind == AssetPreviewKind.Audio)
            {
                DurationSeconds = WebMediaBridge.AudioDurationMs() / 1000.0;
                PositionSeconds = WebMediaBridge.AudioPositionMs() / 1000.0;
                IsPlaying = WebMediaBridge.AudioIsPlaying() != 0;
                IsEnded = WebMediaBridge.AudioIsEnded() != 0;
                if (WebMediaBridge.AudioHasError() != 0 && string.IsNullOrEmpty(Error))
                {
                    Error = Loc.T("Could not play the audio (the browser may require pressing Play).");
                }

                return;
            }

            if (Kind == AssetPreviewKind.Video)
            {
                if (WebMediaBridge.VideoPoll() != 0)
                {
                    int width = WebMediaBridge.VideoWidth();
                    int height = WebMediaBridge.VideoHeight();
                    int length = width * height * 4;
                    if (width > 0 && height > 0 && length > 0 && length <= _webFrameCapacity)
                    {
                        byte[] pixels = new byte[length];
                        Marshal.Copy(_webFrameBuffer, pixels, 0, length);
                        Image image = Image.FromRgba(width, height, pixels);
                        IntPtr texture = TextureLibrary.Upload(image);
                        if (texture != IntPtr.Zero)
                        {
                            TextureLibrary.DeleteTexture(VideoTexture);
                            VideoTexture = texture;
                            VideoWidth = width;
                            VideoHeight = height;
                        }
                    }
                }

                DurationSeconds = WebMediaBridge.VideoDurationMs() / 1000.0;
                PositionSeconds = WebMediaBridge.VideoPositionMs() / 1000.0;
                IsPlaying = WebMediaBridge.VideoIsPlaying() != 0;
                IsEnded = WebMediaBridge.VideoIsEnded() != 0;
                if (WebMediaBridge.VideoHasError() != 0 && string.IsNullOrEmpty(Error))
                {
                    Error = Loc.T("Could not play the video (press Play to retry).");
                }
            }
#else
            if (Kind == AssetPreviewKind.Audio)
            {
                UpdateNativeAudio();
            }
            else if (Kind == AssetPreviewKind.Video)
            {
                UpdateNativeVideo(deltaTime);
            }
#endif
        }

        /// <summary>
        ///     Starts or resumes playback.
        /// </summary>
        public void Play()
        {
            if (Kind == AssetPreviewKind.Audio)
            {
                PlayAudio();
            }
            else if (Kind == AssetPreviewKind.Video)
            {
                PlayVideo();
            }
        }

        /// <summary>
        ///     Pauses playback without discarding the current position.
        /// </summary>
        public void Pause()
        {
            if (Kind == AssetPreviewKind.Audio)
            {
                PauseAudio();
            }
            else if (Kind == AssetPreviewKind.Video)
            {
                PauseVideo();
            }
        }

        /// <summary>
        ///     Toggles between playing and paused states.
        /// </summary>
        public void TogglePlayPause()
        {
            if (IsPlaying)
            {
                Pause();
            }
            else
            {
                Play();
            }
        }

        /// <summary>
        ///     Stops playback and rewinds to the beginning.
        /// </summary>
        public void Stop()
        {
            Error = string.Empty;
            IsEnded = false;
            if (Kind == AssetPreviewKind.Audio)
            {
#if browserwasm
                WebMediaBridge.AudioStop();
#else
                StopNativeAudioPlayer();
                _nativeAudioAccumulated = 0.0;
                _nativeAudioClock.Reset();
                _nativeAudioPlaying = false;
                _nativeAudioPaused = false;
#endif
                PositionSeconds = 0.0;
                IsPlaying = false;
            }
            else if (Kind == AssetPreviewKind.Video)
            {
#if browserwasm
                WebMediaBridge.VideoStop();
#else
                StopNativeVideoPlayback(true);
#endif
                PositionSeconds = 0.0;
                IsPlaying = false;
            }
        }

        /// <summary>
        ///     Seeks to a position in seconds when the backend supports seeking.
        /// </summary>
        public void Seek(double seconds)
        {
            if (!CanSeek || (!HasTransport))
            {
                return;
            }

            double target = Math.Max(0.0, DurationSeconds > 0.0 ? Math.Min(seconds, DurationSeconds) : seconds);
#if browserwasm
            if (Kind == AssetPreviewKind.Audio)
            {
                WebMediaBridge.AudioSeek((int) Math.Round(target * 1000.0));
            }
            else if (Kind == AssetPreviewKind.Video)
            {
                WebMediaBridge.VideoSeek((int) Math.Round(target * 1000.0));
            }
#else
            _ = seconds;
            _ = target;
#endif
            PositionSeconds = target;
            IsEnded = false;
        }

        /// <summary>
        ///     Sets the preview volume on a 0..1 scale.
        /// </summary>
        public void SetVolume(float volume)
        {
            Volume = Math.Clamp(float.IsNaN(volume) ? 1f : volume, 0f, 1f);
#if browserwasm
            if (Kind == AssetPreviewKind.Audio)
            {
                WebMediaBridge.AudioSetVolume((int) Math.Round(Volume * 100f));
            }
            else if (Kind == AssetPreviewKind.Video)
            {
                WebMediaBridge.VideoSetVolume((int) Math.Round(Volume * 100f));
            }
#else
            ApplyNativeVolume();
#endif
        }

        /// <summary>
        ///     Mutes or unmutes preview audio.
        /// </summary>
        public void SetMuted(bool muted)
        {
            Muted = muted;
#if browserwasm
            if (Kind == AssetPreviewKind.Audio)
            {
                WebMediaBridge.AudioSetMuted(Muted ? 1 : 0);
            }
            else if (Kind == AssetPreviewKind.Video)
            {
                WebMediaBridge.VideoSetMuted(Muted ? 1 : 0);
            }
#else
            ApplyNativeVolume();
#endif
        }

        /// <summary>
        ///     Enables or disables looping.
        /// </summary>
        public void SetLoop(bool loop)
        {
            Loop = loop;
#if browserwasm
            if (Kind == AssetPreviewKind.Audio)
            {
                WebMediaBridge.AudioSetLoop(loop ? 1 : 0);
            }
            else if (Kind == AssetPreviewKind.Video)
            {
                WebMediaBridge.VideoSetLoop(loop ? 1 : 0);
            }
#else
            if (Kind == AssetPreviewKind.Audio && _nativeAudioPlaying)
            {
                bool wasPlaying = _nativeAudioPlaying && !_nativeAudioPaused;
                double position = PositionSeconds;
                RestartNativeAudio(loop, wasPlaying);
                if (position > 0.0 && DurationSeconds > 0.0)
                {
                    _ = position;
                }
            }
            else if (Kind == AssetPreviewKind.Video && _nativeVideoPlaying)
            {
                StopNativeVideoSound();
                StartNativeVideoSound();
            }
#endif
        }

        /// <summary>
        ///     Releases the current preview and stops all playback.
        /// </summary>
        public void Close()
        {
            CloseMediaPlayback();
            Kind = AssetPreviewKind.None;
            Key = string.Empty;
            RelativePath = string.Empty;
            Error = string.Empty;
            Format = string.Empty;
            ImageTexture = IntPtr.Zero;
            ImageWidth = 0;
            ImageHeight = 0;
            IsSpriteSheet = false;
            SpriteColumns = 1;
            SpriteRows = 1;
            SpriteFrame = 0;
            VideoWidth = 0;
            VideoHeight = 0;
            DurationSeconds = 0.0;
            PositionSeconds = 0.0;
            IsPlaying = false;
            IsEnded = false;
            CanSeek = false;
        }

        /// <summary>
        ///     Releases unmanaged buffers and media backends.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            Close();
#if browserwasm
            if (_webFrameBuffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_webFrameBuffer);
                _webFrameBuffer = IntPtr.Zero;
                _webFrameCapacity = 0;
            }
#endif
        }

        /// <summary>
        /// Closes the media playback
        /// </summary>
        private void CloseMediaPlayback()
        {
#if browserwasm
            if (Kind == AssetPreviewKind.Audio)
            {
                WebMediaBridge.AudioClose();
            }
            else if (Kind == AssetPreviewKind.Video)
            {
                WebMediaBridge.VideoClose();
            }
#else
            StopNativeAudioPlayer();
            _nativeAudioPlayer = null;
            CloseNativeVideo();
#endif
            TextureLibrary.DeleteTexture(VideoTexture);
            VideoTexture = IntPtr.Zero;
            VideoWidth = 0;
            VideoHeight = 0;
            IsPlaying = false;
        }

#if browserwasm
        private void ApplyAudioSettingsWeb()
        {
            WebMediaBridge.AudioSetLoop(Loop ? 1 : 0);
            WebMediaBridge.AudioSetVolume((int) Math.Round(Volume * 100f));
            WebMediaBridge.AudioSetMuted(Muted ? 1 : 0);
        }

        private void ApplyVideoSettingsWeb()
        {
            WebMediaBridge.VideoSetLoop(Loop ? 1 : 0);
            WebMediaBridge.VideoSetVolume((int) Math.Round(Volume * 100f));
            WebMediaBridge.VideoSetMuted(Muted ? 1 : 0);
        }

        private void PlayAudio()
        {
            if (Kind != AssetPreviewKind.Audio)
            {
                return;
            }

            Error = string.Empty;
            if (IsEnded)
            {
                WebMediaBridge.AudioSeek(0);
                IsEnded = false;
            }

            WebMediaBridge.AudioPlay();
        }

        private void PauseAudio()
        {
            WebMediaBridge.AudioPause();
        }

        private void PlayVideo()
        {
            if (Kind != AssetPreviewKind.Video)
            {
                return;
            }

            Error = string.Empty;
            if (IsEnded)
            {
                WebMediaBridge.VideoSeek(0);
                IsEnded = false;
            }

            WebMediaBridge.VideoPlay();
        }

        private void PauseVideo()
        {
            WebMediaBridge.VideoPause();
        }
#else
        /// <summary>
        /// Plays the audio
        /// </summary>
        private void PlayAudio()
        {
            if (Kind != AssetPreviewKind.Audio || _nativeAudioPlayer == null)
            {
                return;
            }

            Error = string.Empty;
            try
            {
                if (_nativeAudioPaused)
                {
                    RunPlayerTask(_nativeAudioPlayer.Resume());
                    _nativeAudioClock.Start();
                    _nativeAudioPaused = false;
                    _nativeAudioPlaying = true;
                    IsPlaying = true;
                    return;
                }

                if (IsEnded || _nativeAudioAccumulated > 0.0)
                {
                    StopNativeAudioPlayer();
                    _nativeAudioAccumulated = 0.0;
                    _nativeAudioClock.Reset();
                }

                RunPlayerTask(Loop
                    ? _nativeAudioPlayer.PlayLoop(_nativeAudioPath, true)
                    : _nativeAudioPlayer.Play(_nativeAudioPath));
                _nativeAudioAccumulated = 0.0;
                _nativeAudioClock.Restart();
                _nativeAudioPlaying = true;
                _nativeAudioPaused = false;
                IsEnded = false;
                IsPlaying = true;
                if (_nativeAudioDuration <= 0.0)
                {
                    DurationSeconds = 0.0;
                }
            }
            catch (Exception exception)
            {
                Error = Loc.F("Could not play the audio: {0}", exception.Message);
                _nativeAudioPlaying = false;
                _nativeAudioPaused = false;
                IsPlaying = false;
            }
        }

        /// <summary>
        /// Pauses the audio
        /// </summary>
        private void PauseAudio()
        {
            if (_nativeAudioPlayer == null || !_nativeAudioPlaying || _nativeAudioPaused)
            {
                return;
            }

            try
            {
                RunPlayerTask(_nativeAudioPlayer.Pause());
            }
            catch
            {
                // Keep UI responsive if the native player has already exited.
            }

            _nativeAudioClock.Stop();
            _nativeAudioAccumulated += _nativeAudioClock.Elapsed.TotalSeconds;
            _nativeAudioClock.Reset();
            _nativeAudioPaused = true;
            IsPlaying = false;
        }

        /// <summary>
        /// Plays the video
        /// </summary>
        private void PlayVideo()
        {
            if (Kind != AssetPreviewKind.Video || _nativeVideoSource == null)
            {
                return;
            }

            Error = string.Empty;
            if (_nativeVideoPlaying && _nativeVideoPaused)
            {
                _nativeVideoPaused = false;
                ResumeNativeVideoSound();
                IsPlaying = true;
                return;
            }

            if (_nativeVideoPlaying)
            {
                return;
            }

            if (IsEnded || _nativeVideoClock >= DurationSeconds && DurationSeconds > 0.0)
            {
                LoadNativeVideoAt(0.0);
            }

            _nativeVideoPlaying = true;
            _nativeVideoPaused = false;
            IsEnded = false;
            IsPlaying = true;
            StartNativeVideoSound();
        }

        /// <summary>
        /// Pauses the video
        /// </summary>
        private void PauseVideo()
        {
            if (!_nativeVideoPlaying || _nativeVideoPaused)
            {
                return;
            }

            _nativeVideoPaused = true;
            IsPlaying = false;
            PauseNativeVideoSound();
        }

        /// <summary>
        /// Starts the native video sound
        /// </summary>
        private void StartNativeVideoSound()
        {
            if (string.IsNullOrEmpty(_nativeVideoPath))
            {
                return;
            }

            try
            {
                if (_nativeVideoPlayer == null)
                {
                    _nativeVideoPlayer = new Player();
                }

                RunPlayerTask(Loop
                    ? _nativeVideoPlayer.PlayLoop(_nativeVideoPath, true)
                    : _nativeVideoPlayer.Play(_nativeVideoPath));
                ApplyNativeVolume();
            }
            catch
            {
                // Video playback still works when only the audio device/tool is unavailable.
            }
        }

        /// <summary>
        /// Pauses the native video sound
        /// </summary>
        private void PauseNativeVideoSound()
        {
            if (_nativeVideoPlayer == null)
            {
                return;
            }

            try
            {
                RunPlayerTask(_nativeVideoPlayer.Pause());
            }
            catch
            {
                // Ignore audio transport failures.
            }
        }

        /// <summary>
        /// Resumes the native video sound
        /// </summary>
        private void ResumeNativeVideoSound()
        {
            if (_nativeVideoPlayer == null)
            {
                StartNativeVideoSound();
                return;
            }

            try
            {
                RunPlayerTask(_nativeVideoPlayer.Resume());
            }
            catch
            {
                StartNativeVideoSound();
            }
        }

        /// <summary>
        /// Stops the native video sound
        /// </summary>
        private void StopNativeVideoSound()
        {
            if (_nativeVideoPlayer == null)
            {
                return;
            }

            try
            {
                RunPlayerTask(_nativeVideoPlayer.Stop());
            }
            catch
            {
                // Ignore audio stop failures.
            }
        }

        /// <summary>
        /// Stops the native video playback using the specified reload first frame
        /// </summary>
        /// <param name="reloadFirstFrame">The reload first frame</param>
        private void StopNativeVideoPlayback(bool reloadFirstFrame)
        {
            StopNativeVideoSound();
            _nativeVideoPlaying = false;
            _nativeVideoPaused = false;
            _nativeVideoClock = 0.0;
            if (reloadFirstFrame && _nativeVideoSource != null)
            {
                try
                {
                    LoadNativeVideoAt(0.0);
                }
                catch
                {
                    // Keep the last decoded frame when reloading fails.
                }
            }
        }

        /// <summary>
        /// Loads the native video at using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        private void LoadNativeVideoAt(double seconds)
        {
            if (string.IsNullOrEmpty(_nativeVideoPath))
            {
                return;
            }

            if (_nativeVideoSource != null)
            {
                _nativeVideoSource.Dispose();
                _nativeVideoSource = null;
            }

            _nativeVideoSource = new NativeVideoSource();
            if (!_nativeVideoSource.Open(_nativeVideoPath))
            {
                Error = _nativeVideoSource.Error;
                return;
            }

            if (!_nativeVideoSource.Load(seconds))
            {
                Error = _nativeVideoSource.Error;
                return;
            }

            _nativeVideoSeekBase = seconds;
            _nativeVideoFrameNumber = 0;
            _nativeVideoClock = seconds;
            _nextNativeFrameTime = seconds + (1.0 / _nativeVideoFps);
            PositionSeconds = seconds;
            byte[] frame = _nativeVideoSource.ReadFrame();
            if (frame != null)
            {
                _nativeVideoFrameRgb = frame;
                _nativeVideoFrameWidth = _nativeVideoSource.Width;
                _nativeVideoFrameHeight = _nativeVideoSource.Height;
                UploadNativeVideoFrame();
            }
        }

        /// <summary>
        /// Updates the native video using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateNativeVideo(float deltaTime)
        {
            if (_nativeVideoSource == null)
            {
                return;
            }

            if (_nativeVideoPlaying && !_nativeVideoPaused)
            {
                _nativeVideoClock += Math.Clamp(deltaTime, 0f, 0.25f);
                int guard = 0;
                while (_nativeVideoClock >= _nextNativeFrameTime && guard++ < 4)
                {
                    byte[] frame = _nativeVideoSource.ReadFrame();
                    if (frame == null)
                    {
                        if (Loop)
                        {
                            LoadNativeVideoAt(0.0);
                            if (_nativeVideoPlayer == null)
                            {
                                StartNativeVideoSound();
                            }
                            continue;
                        }

                        _nativeVideoPlaying = false;
                        _nativeVideoPaused = false;
                        IsPlaying = false;
                        IsEnded = true;
                        PositionSeconds = DurationSeconds;
                        StopNativeVideoSound();
                        return;
                    }

                    _nativeVideoFrameNumber++;
                    _nextNativeFrameTime = _nativeVideoSeekBase + ((_nativeVideoFrameNumber + 1) / _nativeVideoFps);
                    _nativeVideoFrameRgb = frame;
                    _nativeVideoFrameWidth = _nativeVideoSource.Width;
                    _nativeVideoFrameHeight = _nativeVideoSource.Height;
                    UploadNativeVideoFrame();
                }

                PositionSeconds = _nativeVideoClock;
                if (DurationSeconds > 0.0 && PositionSeconds >= DurationSeconds + 0.05)
                {
                    PositionSeconds = DurationSeconds;
                }
            }

            IsPlaying = _nativeVideoPlaying && !_nativeVideoPaused;
        }

        /// <summary>
        /// Uploads the native video frame
        /// </summary>
        private void UploadNativeVideoFrame()
        {
            byte[] rgba = BuildVideoPreviewRgba(_nativeVideoFrameRgb, _nativeVideoFrameWidth,
                _nativeVideoFrameHeight, out int destWidth, out int destHeight);
            if (rgba == null)
            {
                return;
            }

            Image image = Image.FromRgba(destWidth, destHeight, rgba);
            IntPtr texture = TextureLibrary.Upload(image);
            if (texture == IntPtr.Zero)
            {
                return;
            }

            TextureLibrary.DeleteTexture(VideoTexture);
            VideoTexture = texture;
            VideoWidth = destWidth;
            VideoHeight = destHeight;
        }

        /// <summary>
        ///     Scales one top-down raw RGB24 video frame into a top-down RGBA preview frame.
        ///     Rows are copied top-to-bottom so the preview UV mapping stays upright on macOS.
        /// </summary>
        internal static byte[] BuildVideoPreviewRgba(byte[] source, int sourceWidth, int sourceHeight,
            out int destWidth, out int destHeight)
        {
            destWidth = 0;
            destHeight = 0;
            if (source == null || sourceWidth <= 0 || sourceHeight <= 0 ||
                source.Length < sourceWidth * sourceHeight * 3)
            {
                return null;
            }

            float scale = MathF.Min(1f, MathF.Min(480f / sourceWidth, 270f / sourceHeight));
            destWidth = Math.Max(1, (int) MathF.Round(sourceWidth * scale));
            destHeight = Math.Max(1, (int) MathF.Round(sourceHeight * scale));
            byte[] rgba = new byte[destWidth * destHeight * 4];
            for (int y = 0; y < destHeight; y++)
            {
                int sourceY = Math.Min(sourceHeight - 1, (int) ((y + 0.5f) * sourceHeight / destHeight));
                int sourceRow = sourceY * sourceWidth * 3;
                int destRow = y * destWidth * 4;
                for (int x = 0; x < destWidth; x++)
                {
                    int sourceX = Math.Min(sourceWidth - 1, (int) ((x + 0.5f) * sourceWidth / destWidth));
                    int s = sourceRow + (sourceX * 3);
                    int d = destRow + (x * 4);
                    rgba[d] = source[s];
                    rgba[d + 1] = source[s + 1];
                    rgba[d + 2] = source[s + 2];
                    rgba[d + 3] = 255;
                }
            }

            return rgba;
        }

        /// <summary>
        /// Updates the native audio
        /// </summary>
        private void UpdateNativeAudio()
        {
            if (_nativeAudioPlayer == null || !_nativeAudioPlaying)
            {
                IsPlaying = false;
                return;
            }

            if (_nativeAudioPaused)
            {
                IsPlaying = false;
                PositionSeconds = _nativeAudioAccumulated;
                return;
            }

            double elapsed = _nativeAudioClock.Elapsed.TotalSeconds;
            double position = _nativeAudioAccumulated + elapsed;
            if (_nativeAudioDuration > 0.0)
            {
                if (Loop)
                {
                    position %= _nativeAudioDuration;
                }
                else if (position >= _nativeAudioDuration)
                {
                    PositionSeconds = _nativeAudioDuration;
                    IsPlaying = false;
                    IsEnded = true;
                    _nativeAudioPlaying = false;
                    _nativeAudioPaused = false;
                    StopNativeAudioPlayer();
                    return;
                }
            }
            else if (_nativeAudioPlayer != null && !_nativeAudioPlayer.Playing && elapsed > 0.15)
            {
                IsPlaying = false;
                IsEnded = true;
                _nativeAudioPlaying = false;
                PositionSeconds = 0.0;
                StopNativeAudioPlayer();
                return;
            }

            PositionSeconds = position;
            IsPlaying = true;
        }

        /// <summary>
        /// Restarts the native audio using the specified loop
        /// </summary>
        /// <param name="loop">The loop</param>
        /// <param name="resumeIfPlaying">The resume if playing</param>
        private void RestartNativeAudio(bool loop, bool resumeIfPlaying)
        {
            if (_nativeAudioPlayer == null)
            {
                return;
            }

            StopNativeAudioPlayer();
            _nativeAudioAccumulated = 0.0;
            _nativeAudioClock.Reset();
            _nativeAudioPlaying = false;
            _nativeAudioPaused = false;
            if (resumeIfPlaying)
            {
                PlayAudio();
            }
        }

        /// <summary>
        /// Stops the native audio player
        /// </summary>
        private void StopNativeAudioPlayer()
        {
            if (_nativeAudioPlayer == null)
            {
                return;
            }

            try
            {
                RunPlayerTask(_nativeAudioPlayer.Stop());
            }
            catch
            {
                // Ignore native player errors on stop.
            }
        }

        /// <summary>
        /// Runs the player task using the specified task
        /// </summary>
        /// <param name="task">The task</param>
        private static void RunPlayerTask(Task task)
        {
            if (task == null)
            {
                return;
            }

            if (!task.IsCompleted)
            {
                task.GetAwaiter().GetResult();
            }
            else if (task.IsFaulted)
            {
                task.GetAwaiter().GetResult();
            }
        }

        /// <summary>
        /// Applies the native volume
        /// </summary>
        private void ApplyNativeVolume()
        {
            byte percent = (byte) Math.Clamp((int) MathF.Round((Muted ? 0f : Volume) * 100f), 0, 100);
            if (_nativeAudioPlayer != null)
            {
                try
                {
                    RunPlayerTask(_nativeAudioPlayer.SetVolume(percent));
                }
                catch
                {
                    // Ignore native volume failures.
                }
            }

            if (_nativeVideoPlayer != null)
            {
                try
                {
                    RunPlayerTask(_nativeVideoPlayer.SetVolume(percent));
                }
                catch
                {
                    // Ignore native volume failures.
                }
            }
        }

        /// <summary>
        /// Closes the native video
        /// </summary>
        private void CloseNativeVideo()
        {
            StopNativeVideoSound();
            _nativeVideoPlayer = null;
            _nativeVideoPlaying = false;
            _nativeVideoPaused = false;
            if (_nativeVideoSource != null)
            {
                try
                {
                    _nativeVideoSource.Dispose();
                }
                catch
                {
                    // Ignore reader cleanup errors.
                }

                _nativeVideoSource = null;
            }

            _nativeVideoFrameRgb = null;
            _nativeVideoFrameWidth = 0;
            _nativeVideoFrameHeight = 0;
            _nativeVideoPath = string.Empty;
        }
#endif

        /// <summary>
        /// Resolves the native path using the specified embedded
        /// </summary>
        /// <param name="embedded">The embedded</param>
        /// <param name="locator">The locator</param>
        /// <returns>The string</returns>
        private string ResolveNativePath(bool embedded, string locator)
        {
            if (!embedded)
            {
                return locator;
            }

            return AssetRegistry.GetResourcePathByName(locator);
        }

        /// <summary>
        /// Reads the bytes using the specified embedded
        /// </summary>
        /// <param name="embedded">The embedded</param>
        /// <param name="locator">The locator</param>
        /// <returns>The byte array</returns>
        private static byte[] ReadBytes(bool embedded, string locator)
        {
            if (embedded)
            {
                using MemoryStream stream = AssetRegistry.GetResourceMemoryStreamByName(locator);
                return stream.ToArray();
            }

#if browserwasm
            if (OperatingSystem.IsBrowser() &&
                Alis.App.Engine.Browser.BrowserLocalFileSystem.TryReadBytes(locator, out byte[] localBytes))
            {
                return localBytes;
            }
#endif
            return File.ReadAllBytes(locator);
        }

        /// <summary>
        /// Files the display path using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <returns>The string</returns>
        private static string FileDisplayPath(string relativePath)
        {
            return (relativePath ?? string.Empty).Replace('\\', '/').TrimStart('/');
        }

        /// <summary>
        /// Mimes the code for extension using the specified extension
        /// </summary>
        /// <param name="extension">The extension</param>
        /// <returns>The int</returns>
        private static int MimeCodeForExtension(string extension)
        {
            switch (extension)
            {
                case ".webm":
                    return 1;
                case ".mov":
                    return 2;
                case ".ogv":
                    return 3;
                case ".mkv":
                    return 4;
                case ".avi":
                    return 5;
                case ".wav":
                    return 10;
                case ".mp3":
                    return 11;
                case ".ogg":
                    return 12;
                case ".flac":
                    return 13;
                case ".m4a":
                    return 14;
                case ".aac":
                    return 15;
                case ".aiff":
                case ".aif":
                    return 16;
                default:
                    return extension == ".mp4" || extension == ".m4v" ? 0 : 20;
            }
        }

        /// <summary>
        ///     Reads duration and format metadata from a PCM WAV byte array.
        /// </summary>
        public static bool TryParseWavMetadata(byte[] data, out double durationSeconds, out string format)
        {
            durationSeconds = 0.0;
            format = string.Empty;
            if (data == null || data.Length < 12 || data[0] != 'R' || data[1] != 'I' || data[2] != 'F' || data[3] != 'F' ||
                data[8] != 'W' || data[9] != 'A' || data[10] != 'V' || data[11] != 'E')
            {
                return false;
            }

            int channels = 0;
            int sampleRate = 0;
            int bits = 0;
            int byteRate = 0;
            int dataSize = 0;
            int position = 12;
            while (position + 8 <= data.Length)
            {
                int size = BitConverter.ToInt32(data, position + 4);
                string id = System.Text.Encoding.ASCII.GetString(data, position, 4);
                int payload = position + 8;
                if (id == "fmt " && payload + 16 <= data.Length)
                {
                    int audioFormat = BitConverter.ToInt16(data, payload);
                    channels = BitConverter.ToInt16(data, payload + 2);
                    sampleRate = BitConverter.ToInt32(data, payload + 4);
                    byteRate = BitConverter.ToInt32(data, payload + 8);
                    bits = BitConverter.ToInt16(data, payload + 14);
                    if (audioFormat != 1 && audioFormat != 3)
                    {
                        format = "WAV";
                    }
                }
                else if (id == "data")
                {
                    dataSize = Math.Min(size, Math.Max(0, data.Length - payload));
                    break;
                }

                if (size < 0)
                {
                    break;
                }

                position = payload + size + (size & 1);
            }

            if (channels <= 0 || sampleRate <= 0 || bits <= 0)
            {
                return false;
            }

            int bytesPerSecond = byteRate > 0 ? byteRate : sampleRate * channels * (bits / 8);
            if (bytesPerSecond > 0 && dataSize > 0)
            {
                durationSeconds = dataSize / (double) bytesPerSecond;
            }

            format = $"WAV  ·  {channels} ch  ·  {sampleRate} Hz  ·  {bits} bit";
            return true;
        }

        /// <summary>
        /// Tries the read wav file metadata using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="extension">The extension</param>
        /// <param name="format">The format</param>
        /// <returns>The double</returns>
        private static double TryReadWavFileMetadata(string path, string extension, out string format)
        {
            format = string.Empty;
            if (extension != ".wav")
            {
                return 0.0;
            }

            try
            {
                FileInfo info = new FileInfo(path);
                if (info.Length > 32L * 1024L * 1024L)
                {
                    return 0.0;
                }

                byte[] bytes = File.ReadAllBytes(path);
                if (TryParseWavMetadata(bytes, out double duration, out format))
                {
                    return duration;
                }
            }
            catch
            {
                // Leave metadata unknown; playback can still proceed.
            }

            return 0.0;
        }
    }
}
