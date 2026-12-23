//  --------------------------------------------------------------------------
//  File:GameAudio.cs
//  Alis: Guerras del Egeo — game audio facade over the reusable Alis.Core.Audio engine
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Audio
{
    /// <summary>
    ///     Game-level audio facade: owns the reusable <see cref="AudioEngine" />, the adaptive
    ///     <see cref="MusicDirector" /> and the ambience loop. It translates profile options,
    ///     UI actions, simulation events and command acknowledgements into clip requests.
    /// </summary>
    public sealed class GameAudio : IDisposable
    {
        /// <summary>Underlying reusable engine.</summary>
        private readonly AudioEngine _engine;

        /// <summary>Adaptive music state machine.</summary>
        private readonly MusicDirector _music;

        /// <summary>True when audio output is active (disabled by ALIS_RTS_NO_AUDIO).</summary>
        private readonly bool _enabled;

        /// <summary>Handle of the current ambience loop, or 0.</summary>
        private long _ambienceHandle;

        /// <summary>Clip id of the current ambience loop.</summary>
        private string _ambienceId = string.Empty;

        /// <summary>Deterministic rotation counter for acknowledgement variants.</summary>
        private int _ackCounter;

        /// <summary>Minimum seconds between two per-unit selection vocalisations.</summary>
        public const float UnitSelectVoiceGap = 2.4f;

        /// <summary>Elapsed real time feeding unit selection voice throttling.</summary>
        private float _audioTime;

        /// <summary>Audio time of the last per-unit selection vocalisation.</summary>
        private float _lastUnitSelectTime = -100f;

        /// <summary>Active cinematic narration handle, or 0.</summary>
        private long _narrationHandle;

        /// <summary>True after disposal.</summary>
        private bool _disposed;

        /// <summary>
        ///     Creates the game audio facade with the catalogue of the sample.
        /// </summary>
        /// <param name="profile">Profile supplying persisted volumes and mute flags.</param>
        /// <param name="playerFactory">Optional player factory for tests.</param>
        /// <param name="enabled">False to keep the facade silent (automation/screenshots).</param>
        public GameAudio(PlayerProfile profile, Func<IPlayer> playerFactory = null, bool enabled = true)
        {
            _enabled = enabled;
            Library = AudioCatalog.BuildLibrary();
            Mixer = new AudioMixer();
            _engine = new AudioEngine(Library, Mixer, playerFactory, 28);
            _music = new MusicDirector(_engine, 0.8f);
            AudioCatalog.MapMusic(_music);
            ApplyProfile(profile);
        }

        /// <summary>Catalog backing this facade.</summary>
        public AudioLibrary Library { get; }

        /// <summary>Mixer applying profile volumes and mutes.</summary>
        public AudioMixer Mixer { get; }

        /// <summary>Underlying reusable engine (inspected by tests and diagnostics).</summary>
        public AudioEngine Engine => _engine;

        /// <summary>Adaptive music director.</summary>
        public MusicDirector Music => _music;

        /// <summary>True when audio requests actually reach the engine.</summary>
        public bool Enabled => _enabled;

        /// <summary>Current adaptive music state, or empty when none is active.</summary>
        public string CurrentMusicState => _music.CurrentState;

        /// <summary>Current ambience clip id, or empty.</summary>
        public string CurrentAmbience => _ambienceId;

        /// <summary>Applies persisted volumes and mute flags and refreshes looping gains.</summary>
        /// <param name="profile">Profile to apply.</param>
        public void ApplyProfile(PlayerProfile profile)
        {
            if (profile == null)
            {
                return;
            }

            Mixer.Configure(
                profile.MasterVolume,
                profile.MusicVolume,
                profile.AmbienceVolume,
                profile.SfxVolume,
                profile.VoicesVolume,
                profile.Muted,
                profile.MusicMuted,
                profile.AmbienceMuted,
                profile.SfxMuted,
                profile.VoicesMuted);
            if (_enabled && !_disposed)
            {
                _engine.RefreshLoopVolumes();
            }
        }

        /// <summary>Advances engine time, releases finished voices and resolves music overlap.</summary>
        /// <param name="deltaTime">Real delta time in seconds.</param>
        public void Update(float deltaTime)
        {
            if (!_enabled || _disposed)
            {
                return;
            }

            _audioTime += MathF.Max(0f, deltaTime);
            _engine.Update(deltaTime);
            _music.Update(deltaTime);
        }

        /// <summary>Switches the adaptive music state (ignored while disabled or disposed).</summary>
        /// <param name="state">State constant from <see cref="AudioCatalog" />.</param>
        public void SetMusic(string state)
        {
            if (!_enabled || _disposed)
            {
                return;
            }

            _music.SetState(state);
        }

        /// <summary>Starts (or keeps) the looping ambience clip, or stops it when null/empty.</summary>
        /// <param name="clipId">Ambience clip id.</param>
        public void SetAmbience(string clipId)
        {
            if (!_enabled || _disposed)
            {
                return;
            }

            if (string.IsNullOrEmpty(clipId))
            {
                StopAmbience();
                return;
            }

            if (string.Equals(_ambienceId, clipId, StringComparison.OrdinalIgnoreCase) && _engine.IsHandleActive(_ambienceHandle))
            {
                return;
            }

            StopAmbience();
            _ambienceHandle = _engine.StartLoop(clipId, 0.9f);
            if (_ambienceHandle > 0)
            {
                _ambienceId = clipId;
            }
        }

        /// <summary>Stops the current ambience loop.</summary>
        public void StopAmbience()
        {
            if (_ambienceHandle > 0)
            {
                _engine.StopHandle(_ambienceHandle);
                _ambienceHandle = 0;
            }

            _ambienceId = string.Empty;
        }

        /// <summary>True while a cinematic narration clip is still playing.</summary>
        public bool IsNarrationPlaying => _narrationHandle > 0 && _engine.IsHandleActive(_narrationHandle);

        /// <summary>Starts a non-positional cinematic narration clip, stopping the previous line.</summary>
        /// <param name="clipId">Localized cinematic voice clip id.</param>
        /// <param name="gain">Additional gain scale.</param>
        public void PlayNarration(string clipId, float gain = 0.95f)
        {
            if (!_enabled || _disposed || string.IsNullOrWhiteSpace(clipId))
            {
                return;
            }

            StopNarration();
            _narrationHandle = _engine.Play(clipId, gain);
        }

        /// <summary>Stops the active cinematic narration clip, if any.</summary>
        public void StopNarration()
        {
            if (_narrationHandle > 0)
            {
                if (_engine.IsHandleActive(_narrationHandle))
                {
                    _engine.StopHandle(_narrationHandle);
                }

                _narrationHandle = 0;
            }
        }

        /// <summary>Plays a non-positional interface clip.</summary>
        /// <param name="clipId">Clip identifier.</param>
        /// <param name="gain">Additional gain scale.</param>
        public void PlayUi(string clipId, float gain = 1f)
        {
            if (!_enabled || _disposed)
            {
                return;
            }

            _engine.Play(clipId, gain);
        }

        /// <summary>
        ///     Plays a positional one-shot attenuated relative to the listener (normally the camera
        ///     centre). Clips outside <paramref name="maxDistance" /> are not started.
        /// </summary>
        /// <param name="clipId">Clip identifier.</param>
        /// <param name="x">Source X in simulation tiles.</param>
        /// <param name="y">Source Y in simulation tiles.</param>
        /// <param name="listenerX">Listener X in simulation tiles.</param>
        /// <param name="listenerY">Listener Y in simulation tiles.</param>
        /// <param name="maxDistance">Audible radius in tiles.</param>
        /// <param name="gain">Additional gained scale.</param>
        public void PlayAt(string clipId, float x, float y, float listenerX, float listenerY, float maxDistance = 18f, float gain = 1f)
        {
            if (!_enabled || _disposed)
            {
                return;
            }

            _engine.PlayAt(clipId, x, y, listenerX, listenerY, maxDistance, gain);
        }

        /// <summary>
        ///     Plays a unit acknowledgement for a faction: worker/hero variants and rotating
        ///     acknowledgement clips with a deterministic counter.
        /// </summary>
        /// <param name="factionIndex">0 Spartans, 1 Persians, 2 Egyptians.</param>
        /// <param name="hero">True when the selected unit is a hero.</param>
        /// <param name="worker">True when a worker is selected.</param>
        /// <param name="x">Source X in simulation tiles.</param>
        /// <param name="y">Source Y in simulation tiles.</param>
        /// <param name="listenerX">Listener X in simulation tiles.</param>
        /// <param name="listenerY">Listener Y in simulation tiles.</param>
        public void PlayAck(int factionIndex, bool hero, bool worker, float x, float y, float listenerX, float listenerY)
        {
            if (!_enabled || _disposed)
            {
                return;
            }

            string suffix = AudioCatalog.VoiceSuffix(factionIndex);
            string clip;
            if (hero)
            {
                clip = "voice.hero." + suffix;
            }
            else if (worker && _ackCounter++ % 3 == 2 && Library.TryGet("voice." + suffix + ".build", out _))
            {
                clip = "voice." + suffix + ".build";
            }
            else
            {
                clip = "voice." + suffix + (_ackCounter++ % 2 == 0 ? ".ack1" : ".ack2");
            }

            _engine.PlayAt(clip, x, y, listenerX, listenerY, 24f, 0.9f);
        }

        /// <summary>Plays a selection vocalisation for a faction unit.</summary>
        /// <param name="factionIndex">0 Spartans, 1 Persians, 2 Egyptians.</param>
        /// <param name="x">Source X in simulation tiles.</param>
        /// <param name="y">Source Y in simulation tiles.</param>
        /// <param name="listenerX">Listener X in simulation tiles.</param>
        /// <param name="listenerY">Listener Y in simulation tiles.</param>
        public void PlaySelectVoice(int factionIndex, float x, float y, float listenerX, float listenerY)
        {
            if (!_enabled || _disposed)
            {
                return;
            }

            string suffix = AudioCatalog.VoiceSuffix(factionIndex);
            _engine.PlayAt("voice." + suffix + ".select", x, y, listenerX, listenerY, 20f, 0.8f);
        }

        /// <summary>
        ///     Plays the short custom selection voice of a unit definition, throttled globally so rapid
        ///     selections never pile up or overwhelm the mix. Falls back to the faction cue if missing.
        /// </summary>
        /// <param name="unitDefId">Unit definition id such as <c>hoplite</c>.</param>
        /// <param name="factionIndex">0 Spartans, 1 Persians, 2 Egyptians.</param>
        /// <param name="x">Source X in simulation tiles.</param>
        /// <param name="y">Source Y in simulation tiles.</param>
        /// <param name="listenerX">Listener X in simulation tiles.</param>
        /// <param name="listenerY">Listener Y in simulation tiles.</param>
        public void PlayUnitSelectVoice(string unitDefId, int factionIndex, float x, float y, float listenerX, float listenerY)
        {
            if (!_enabled || _disposed || string.IsNullOrWhiteSpace(unitDefId) || IsNarrationPlaying)
            {
                return;
            }

            if (_audioTime - _lastUnitSelectTime < UnitSelectVoiceGap)
            {
                return;
            }

            string clipId = AudioCatalog.UnitVoiceId(unitDefId);
            if (!Library.TryGet(clipId, out _))
            {
                PlaySelectVoice(factionIndex, x, y, listenerX, listenerY);
                return;
            }

            _lastUnitSelectTime = _audioTime;
            _engine.PlayAt(clipId, x, y, listenerX, listenerY, 20f, 0.9f);
        }

        /// <summary>Plays an attack vocalisation for a faction unit.</summary>
        /// <param name="factionIndex">0 Spartans, 1 Persians, 2 Egyptians.</param>
        /// <param name="x">Source X in simulation tiles.</param>
        /// <param name="y">Source Y in simulation tiles.</param>
        /// <param name="listenerX">Listener X in simulation tiles.</param>
        /// <param name="listenerY">Listener Y in simulation tiles.</param>
        public void PlayAttackVoice(int factionIndex, float x, float y, float listenerX, float listenerY)
        {
            if (!_enabled || _disposed)
            {
                return;
            }

            string suffix = AudioCatalog.VoiceSuffix(factionIndex);
            _engine.PlayAt("voice." + suffix + ".attack", x, y, listenerX, listenerY, 22f, 0.9f);
        }

        /// <summary>Stops every voice, music loop and ambience and releases resources.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_enabled)
            {
                _music.Dispose();
                _engine.Dispose();
            }

            _narrationHandle = 0;
            _ambienceHandle = 0;
            _ambienceId = string.Empty;
        }
    }
}
