#if IOS
using System;
using System.IO;
using System.Threading.Tasks;
using Alis.Core.Aspect.Memory;
using Alis.Core.Audio.Interfaces;
using AVFoundation;
using Foundation;

namespace Alis.Core.Audio.Players
{
    /// <summary>iOS AVAudioPlayer implementation of the Alis audio player contract.</summary>
    internal sealed class IosPlayer : IPlayer, IDisposable
    {
        private AVAudioPlayer _player;
        private bool _playing;
        private bool _paused;
        private byte _volume = 100;
        private string _extractedFile;

        /// <inheritdoc />
        public bool Playing => _playing;
        /// <inheritdoc />
        public bool Paused => _paused;
        /// <inheritdoc />
        public event EventHandler PlaybackFinished;

        /// <inheritdoc />
        public Task Play(string fileName) => Start(fileName, false);
        /// <inheritdoc />
        public Task PlayLoop(string fileName, bool loop) => Start(fileName, loop);

        private Task Start(string fileName, bool loop)
        {
            StopInternal();
            string path = ResolveResource(fileName);
            NSUrl url = NSUrl.FromFilename(path);
            _player = AVAudioPlayer.FromUrl(url, out NSError error);
            if (_player == null || error != null)
            {
                throw new InvalidOperationException("Could not create iOS audio player: " + error?.LocalizedDescription);
            }

            _player.NumberOfLoops = loop ? -1 : 0;
            _player.Volume = _volume / 100f;
            _player.FinishedPlaying += (_, _) =>
            {
                _playing = false;
                PlaybackFinished?.Invoke(this, EventArgs.Empty);
            };
            _player.PrepareToPlay();
            _player.Play();
            _playing = true;
            _paused = false;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            StopInternal();
        }

        /// <inheritdoc />
        public Task Pause()
        {
            if (_player != null && _playing && !_paused)
            {
                _player.Pause();
                _paused = true;
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task Resume()
        {
            if (_player != null && _paused)
            {
                _player.Play();
                _paused = false;
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task Stop()
        {
            StopInternal();
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task SetVolume(byte percent)
        {
            _volume = percent;
            if (_player != null)
            {
                _player.Volume = percent / 100f;
            }

            return Task.CompletedTask;
        }

        private void StopInternal()
        {
            if (_player != null)
            {
                try
                {
                    _player.Stop();
                    _player.Dispose();
                }
                catch
                {
                    // Ignore stale AVAudioPlayer state.
                }
            }

            _player = null;
            _playing = false;
            _paused = false;
        }

        private string ResolveResource(string fileName)
        {
            if (!string.IsNullOrEmpty(fileName) && File.Exists(fileName))
            {
                return fileName;
            }

            if (!string.IsNullOrEmpty(_extractedFile) && File.Exists(_extractedFile) &&
                string.Equals(Path.GetFileName(_extractedFile), Path.GetFileName(fileName), StringComparison.OrdinalIgnoreCase))
            {
                return _extractedFile;
            }

            using MemoryStream stream = AssetRegistry.GetResourceMemoryStreamByName(fileName);
            string directory = Path.Combine(Path.GetTempPath(), "alis-audio");
            Directory.CreateDirectory(directory);
            string safe = Path.GetFileName(fileName ?? "audio.wav");
            string path = Path.Combine(directory, safe);
            using (FileStream output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read))
            {
                stream.CopyTo(output);
            }

            _extractedFile = path;
            return path;
        }
    }
}
#endif
