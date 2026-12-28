// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioEngine.cs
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
using System.Collections.Generic;
using System.Threading.Tasks;
using Alis.Core.Audio.Interfaces;

namespace Alis.Core.Audio
{
    /// <summary>
    ///     Reusable multi-voice audio engine on top of the platform <see cref="IPlayer" />
    ///     abstraction. It resolves clips from an <see cref="AudioLibrary" />, applies an
    ///     <see cref="AudioMixer" />, limits simultaneous voices, enforces per-clip cooldowns and
    ///     supports positional gain attenuation. The engine has no platform dependencies so games
    ///     can also drive it with a fake <see cref="IPlayer" /> in tests.
    /// </summary>
    public sealed class AudioEngine : IDisposable
    {
        /// <summary>Catalog of clip definitions.</summary>
        private readonly AudioLibrary _library;

        /// <summary>Mixer used to resolve bus gains.</summary>
        private readonly AudioMixer _mixer;

        /// <summary>Factory that creates a platform player per voice.</summary>
        private readonly Func<IPlayer> _playerFactory;

        /// <summary>Active voices in start order.</summary>
        private readonly List<Voice> _voices = new List<Voice>();

        /// <summary>Last one-shot start clock per clip id.</summary>
        private readonly Dictionary<string, float> _lastStarted = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Next voice handle.</summary>
        private long _nextHandle;

        /// <summary>Logical engine time advanced by <see cref="Update" />.</summary>
        private float _clock;

        /// <summary>True after disposal.</summary>
        private bool _disposed;

        /// <summary>
        ///     Creates an audio engine over a clip library and mixer.
        /// </summary>
        /// <param name="library">Clip catalog. Not disposed by the engine.</param>
        /// <param name="mixer">Mixer with bus volumes and mute flags. Not disposed by the engine.</param>
        /// <param name="playerFactory">
        ///     Platform player factory. When null the default <see cref="Player" /> is used.
        /// </param>
        /// <param name="maxVoices">Maximum simultaneous voices before low-priority voices are stolen.</param>
        public AudioEngine(AudioLibrary library, AudioMixer mixer, Func<IPlayer> playerFactory = null, int maxVoices = 24)
        {
            _library = library ?? throw new ArgumentNullException(nameof(library));
            _mixer = mixer ?? throw new ArgumentNullException(nameof(mixer));
            _playerFactory = playerFactory ?? CreateDefaultPlayer;
            MaxVoices = maxVoices < 1 ? 1 : maxVoices;
        }

        /// <summary>Clip catalog used by this engine.</summary>
        public AudioLibrary Library => _library;

        /// <summary>Mixer used by this engine.</summary>
        public AudioMixer Mixer => _mixer;

        /// <summary>Logical engine time in seconds.</summary>
        public float Clock => _clock;

        /// <summary>Maximum simultaneous voices.</summary>
        public int MaxVoices { get; }

        /// <summary>Number of voices currently tracked by the engine.</summary>
        public int ActiveVoices => _voices.Count;

        /// <summary>Starts a one-shot clip, returning its handle or 0 when it was not started.</summary>
        /// <param name="clipId">Clip identifier.</param>
        /// <param name="gain">Additional linear gain in 0..1 (for variation and ducking).</param>
        /// <returns>Non-zero voice handle when started.</returns>
        public long Play(string clipId, float gain = 1f)
        {
            return StartVoice(clipId, gain, false);
        }

        /// <summary>
        ///     Starts a one-shot clip with smooth positional attenuation relative to a listener.
        ///     Returns 0 when the source is outside the audible radius or could not start.
        /// </summary>
        /// <param name="clipId">Clip identifier.</param>
        /// <param name="x">Source X coordinate.</param>
        /// <param name="y">Source Y coordinate.</param>
        /// <param name="listenerX">Listener X coordinate.</param>
        /// <param name="listenerY">Listener Y coordinate.</param>
        /// <param name="maxDistance">Distance at which the source becomes inaudible.</param>
        /// <param name="gain">Additional linear gain before attenuation.</param>
        /// <returns>Non-zero voice handle when started.</returns>
        public long PlayAt(string clipId, float x, float y, float listenerX, float listenerY, float maxDistance, float gain = 1f)
        {
            float dx = x - listenerX;
            float dy = y - listenerY;
            float distance = (float) Math.Sqrt(dx * dx + dy * dy);
            float attenuation = Attenuation(distance, maxDistance);
            if (attenuation <= 0f)
            {
                return 0;
            }

            return StartVoice(clipId, clamp01(gain) * attenuation, false);
        }

        /// <summary>Starts a looping clip and returns its handle, or 0 when it could not start.</summary>
        /// <param name="clipId">Clip identifier (normally a clip created with loop=true).</param>
        /// <param name="gain">Additional linear gain in 0..1.</param>
        /// <returns>Non-zero voice handle when started.</returns>
        public long StartLoop(string clipId, float gain = 1f)
        {
            return StartVoice(clipId, gain, true);
        }

        /// <summary>Stops the voice identified by a handle.</summary>
        /// <param name="handle">Voice handle returned by Play/PlayAt/StartLoop.</param>
        /// <returns>True when an active voice was stopped.</returns>
        public bool StopHandle(long handle)
        {
            if (handle <= 0)
            {
                return false;
            }

            for (int i = 0; i < _voices.Count; i++)
            {
                if (_voices[i].Handle != handle)
                {
                    continue;
                }

                Voice voice = _voices[i];
                _voices.RemoveAt(i);
                StopPlayer(voice.Player);
                return true;
            }

            return false;
        }

        /// <summary>Stops every active voice of a clip.</summary>
        /// <param name="clipId">Clip identifier.</param>
        /// <returns>Number of stopped voices.</returns>
        public int Stop(string clipId)
        {
            if (string.IsNullOrWhiteSpace(clipId))
            {
                return 0;
            }

            int stopped = 0;
            for (int i = _voices.Count - 1; i >= 0; i--)
            {
                if (!string.Equals(_voices[i].Clip.Id, clipId, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                Voice voice = _voices[i];
                _voices.RemoveAt(i);
                StopPlayer(voice.Player);
                stopped++;
            }

            return stopped;
        }

        /// <summary>Stops every active voice assigned to a mixer bus.</summary>
        /// <param name="bus">Bus to silence.</param>
        /// <returns>Number of stopped voices.</returns>
        public int StopBus(AudioBus bus)
        {
            int stopped = 0;
            for (int i = _voices.Count - 1; i >= 0; i--)
            {
                if (_voices[i].Clip.Bus != bus)
                {
                    continue;
                }

                Voice voice = _voices[i];
                _voices.RemoveAt(i);
                StopPlayer(voice.Player);
                stopped++;
            }

            return stopped;
        }

        /// <summary>Stops every active voice.</summary>
        public void StopAll()
        {
            for (int i = _voices.Count - 1; i >= 0; i--)
            {
                StopPlayer(_voices[i].Player);
            }

            _voices.Clear();
        }

        /// <summary>Returns true when the given handle is still active.</summary>
        /// <param name="handle">Voice handle.</param>
        /// <returns>True when tracked and not finished.</returns>
        public bool IsHandleActive(long handle)
        {
            if (handle <= 0)
            {
                return false;
            }

            for (int i = 0; i < _voices.Count; i++)
            {
                if (_voices[i].Handle == handle)
                {
                    return !_voices[i].Finished;
                }
            }

            return false;
        }

        /// <summary>Returns true when at least one voice of the clip is active.</summary>
        /// <param name="clipId">Clip identifier.</param>
        /// <returns>True when playing.</returns>
        public bool IsPlaying(string clipId)
        {
            if (string.IsNullOrWhiteSpace(clipId))
            {
                return false;
            }

            for (int i = 0; i < _voices.Count; i++)
            {
                if (!_voices[i].Finished &&
                    string.Equals(_voices[i].Clip.Id, clipId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     Advances engine time and releases finished voices. Call once per frame with the
        ///     real delta time in seconds.
        /// </summary>
        /// <param name="deltaTime">Frame delta in seconds.</param>
        public void Update(float deltaTime)
        {
            if (float.IsNaN(deltaTime) || deltaTime < 0f)
            {
                deltaTime = 0f;
            }

            _clock += deltaTime;
            for (int i = _voices.Count - 1; i >= 0; i--)
            {
                Voice voice = _voices[i];
                if (!voice.Finished && !voice.Player.Playing)
                {
                    voice.Finished = true;
                }

                if (!voice.Finished)
                {
                    continue;
                }

                _voices.RemoveAt(i);
                StopPlayer(voice.Player);
            }
        }

        /// <summary>
        ///     Re-applies the mixer to every active loop voice. One-shot voices are left at the
        ///     gain they started with so changing a slider does not cut or restart a short effect.
        /// </summary>
        public void RefreshLoopVolumes()
        {
            for (int i = 0; i < _voices.Count; i++)
            {
                Voice voice = _voices[i];
                if (!voice.Loop || voice.Finished)
                {
                    continue;
                }

                byte percent = ComputePercent(voice.Clip, voice.Gain);
                if (percent == voice.Percent)
                {
                    continue;
                }

                voice.Percent = percent;
                _ = Observe(voice.Player.SetVolume(percent));
            }
        }

        /// <summary>
        ///     Computes a smooth positional attenuation curve from 1 at the listener to 0 at
        ///     <paramref name="maxDistance" />.
        /// </summary>
        /// <param name="distance">Source-listener distance.</param>
        /// <param name="maxDistance">Audible radius.</param>
        /// <returns>Attenuation factor in 0..1.</returns>
        public static float Attenuation(float distance, float maxDistance)
        {
            if (maxDistance <= 0f || distance >= maxDistance)
            {
                return 0f;
            }

            if (distance <= 0f)
            {
                return 1f;
            }

            float f = 1f - distance / maxDistance;
            return f * f * (3f - 2f * f);
        }

        /// <summary>Stops all voices and marks the engine as unusable.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            StopAll();
            _disposed = true;
        }

        /// <summary>Creates the engine voice and starts its platform player.</summary>
        private long StartVoice(string clipId, float gain, bool loop)
        {
            if (_disposed)
            {
                return 0;
            }

            if (!_library.TryGet(clipId, out AudioClip clip))
            {
                return 0;
            }

            float clampedGain = clamp01(gain);
            if (!loop && clip.CooldownSeconds > 0f && _lastStarted.TryGetValue(clip.Id, out float last) &&
                _clock - last < clip.CooldownSeconds)
            {
                return 0;
            }

            int activeForClip = CountActiveInstances(clip.Id);
            if (activeForClip >= clip.MaxInstances)
            {
                return 0;
            }

            float effective = _mixer.GetEffectiveVolume(clip.Bus) * clip.BaseVolume * clampedGain;
            if (!loop && effective <= 0.0001f)
            {
                return 0;
            }

            if (_voices.Count >= MaxVoices && !TryStealVoice(clip.Priority))
            {
                return 0;
            }

            IPlayer player = CreatePlayer();
            if (player == null)
            {
                return 0;
            }

            long handle = ++_nextHandle;
            Voice voice = new Voice
            {
                Handle = handle,
                Clip = clip,
                Player = player,
                Gain = clampedGain,
                Loop = loop,
                Percent = ComputePercent(clip, clampedGain)
            };
            player.PlaybackFinished += (sender, args) => voice.Finished = true;
            _voices.Add(voice);
            if (!loop)
            {
                _lastStarted[clip.Id] = _clock;
            }

            _ = Observe(player.SetVolume(voice.Percent));
            Task started = loop ? player.PlayLoop(clip.Resource, true) : player.Play(clip.Resource);
            _ = ObserveFinalizer(started, voice);
            return handle;
        }

        /// <summary>
        /// Counts the active instances using the specified clip id
        /// </summary>
        /// <param name="clipId">The clip id</param>
        /// <returns>The active</returns>
        private int CountActiveInstances(string clipId)
        {
            int active = 0;
            for (int i = 0; i < _voices.Count; i++)
            {
                if (!_voices[i].Finished &&
                    string.Equals(_voices[i].Clip.Id, clipId, StringComparison.OrdinalIgnoreCase))
                {
                    active++;
                }
            }

            return active;
        }

        /// <summary>
        /// Creates the player
        /// </summary>
        /// <returns>The player</returns>
        private IPlayer CreatePlayer()
        {
            try
            {
                return _playerFactory();
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Steals the lowest-priority voice when its priority is lower than the incoming clip.</summary>
        private bool TryStealVoice(int incomingPriority)
        {
            int candidateIndex = -1;
            int lowestPriority = incomingPriority;
            for (int i = 0; i < _voices.Count; i++)
            {
                if (_voices[i].Loop || _voices[i].Finished)
                {
                    continue;
                }

                if (_voices[i].Clip.Priority < lowestPriority)
                {
                    lowestPriority = _voices[i].Clip.Priority;
                    candidateIndex = i;
                }
            }

            if (candidateIndex < 0)
            {
                return false;
            }

            Voice candidate = _voices[candidateIndex];
            _voices.RemoveAt(candidateIndex);
            StopPlayer(candidate.Player);
            return true;
        }

        /// <summary>Converts clip mixer gain to the 0..100 percentage expected by players.</summary>
        private byte ComputePercent(AudioClip clip, float gain)
        {
            float effective = _mixer.GetEffectiveVolume(clip.Bus) * clip.BaseVolume * clamp01(gain);
            double scaled = Math.Round(effective * 100.0);
            if (scaled <= 0.0)
            {
                return 0;
            }

            return scaled >= 100.0 ? (byte) 100 : (byte) (int) scaled;
        }

        /// <summary>Marks a voice as finished when its playback task faults.</summary>
        private static async Task ObserveFinalizer(Task task, Voice voice)
        {
            try
            {
                await task;
            }
            catch (Exception)
            {
                voice.Finished = true;
            }
        }

        /// <summary>Observes fire-and-forget player tasks without leaking unobserved exceptions.</summary>
        private static async Task Observe(Task task)
        {
            try
            {
                await task;
            }
            catch (Exception)
            {
                // Playback tasks from platform players must never crash the game loop.
            }
        }

        /// <summary>Stops a player safely.</summary>
        private static void StopPlayer(IPlayer player)
        {
            try
            {
                _ = Observe(player.Stop());
            }
            catch (Exception)
            {
                // Ignore players that already exited.
            }
        }

        /// <summary>Clamps a value to 0..1.</summary>
        private static float clamp01(float value)
        {
            if (float.IsNaN(value) || value < 0f)
            {
                return 0f;
            }

            return value > 1f ? 1f : value;
        }

        /// <summary>Default platform player factory.</summary>
        private static IPlayer CreateDefaultPlayer()
        {
            return new Player();
        }

        /// <summary>One active playback slot.</summary>
        private sealed class Voice
        {
            /// <summary>Unique handle.</summary>
            public long Handle;
            /// <summary>Resolved clip.</summary>
            public AudioClip Clip;
            /// <summary>Platform player owning the process.</summary>
            public IPlayer Player;
            /// <summary>Additional gain scale requested at start.</summary>
            public float Gain;
            /// <summary>True for loop voices.</summary>
            public bool Loop;
            /// <summary>Last applied volume percentage.</summary>
            public byte Percent;
            /// <summary>Set by the playback-finished event or a failed start.</summary>
            public bool Finished;
        }
    }
}
