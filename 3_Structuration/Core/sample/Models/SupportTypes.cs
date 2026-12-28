using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Alis.Core.Audio.Interfaces;
using Alis.Core.Graphic.Backends;

namespace Alis.Core.Sample.Models
{
    /// <summary>
    ///     Deterministic in-memory <see cref="IPlayer" /> used to validate audio engine logic
    ///     without touching the host audio device.
    /// </summary>
    internal sealed class FakeAudioPlayer : IPlayer
    {
        /// <summary>Gets the files passed to <see cref="Play" />.</summary>
        public List<string> PlayedFiles { get; } = new List<string>();

        /// <summary>Gets the files passed to <see cref="PlayLoop" />.</summary>
        public List<string> LoopedFiles { get; } = new List<string>();

        /// <summary>Gets the volume percentages applied to the player.</summary>
        public List<byte> Volumes { get; } = new List<byte>();

        /// <summary>Gets or sets the last looping state.</summary>
        public bool LoopRequested { get; private set; }

        /// <summary>Gets the number of stop requests.</summary>
        public int StopCount { get; private set; }

        /// <summary>Gets the number of pause requests.</summary>
        public int PauseCount { get; private set; }

        /// <summary>Gets the number of resume requests.</summary>
        public int ResumeCount { get; private set; }

        /// <inheritdoc />
        public bool Playing { get; private set; }

        /// <inheritdoc />
        public bool Paused { get; private set; }

        /// <inheritdoc />
        public event EventHandler PlaybackFinished;

        /// <inheritdoc />
        public Task Play(string fileName)
        {
            PlayedFiles.Add(fileName);
            LoopRequested = false;
            Playing = true;
            Paused = false;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task PlayLoop(string fileName, bool loop)
        {
            LoopedFiles.Add(fileName);
            LoopRequested = loop;
            Playing = true;
            Paused = false;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task Pause()
        {
            PauseCount++;
            Paused = true;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task Resume()
        {
            ResumeCount++;
            Paused = false;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task Stop()
        {
            StopCount++;
            bool wasPlaying = Playing;
            Playing = false;
            Paused = false;
            if (wasPlaying)
            {
                PlaybackFinished?.Invoke(this, EventArgs.Empty);
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task SetVolume(byte percent)
        {
            Volumes.Add(percent);
            return Task.CompletedTask;
        }

        /// <summary>
        ///     Simulates natural playback completion.
        /// </summary>
        public void Finish()
        {
            Playing = false;
            PlaybackFinished?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Minimal graphics backend implementation for validating registry and selection logic.
    /// </summary>
    internal sealed class FakeGraphicsBackend : IGraphicsBackend
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="FakeGraphicsBackend" /> class.
        /// </summary>
        public FakeGraphicsBackend(string id, bool available, int priority)
        {
            Id = id;
            IsAvailable = available;
            Priority = priority;
        }

        /// <inheritdoc />
        public string Id { get; }

        /// <inheritdoc />
        public string DisplayName => "Fake " + Id;

        /// <inheritdoc />
        public GraphicsBackendKind Kind => GraphicsBackendKind.Software;

        /// <inheritdoc />
        public string Description => "Validation backend";

        /// <inheritdoc />
        public bool IsAvailable { get; }

        /// <inheritdoc />
        public string StatusMessage => IsAvailable ? "Available" : "Unavailable";

        /// <inheritdoc />
        public int Priority { get; }

        /// <inheritdoc />
        public IGraphicsSession CreateSession() => null;
    }
}
