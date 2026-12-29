using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Runtime 2D and spatial audio system backed by <see cref="Alis.Core.Audio.AudioEngine" />.
    /// </summary>
    public sealed class SceneAudioSystem : IDisposable
    {
        /// <summary>
        /// The scene
        /// </summary>
        private readonly SceneDocument _scene;
        /// <summary>
        /// The library
        /// </summary>
        private readonly AudioLibrary _library;
        /// <summary>
        /// The mixer
        /// </summary>
        private readonly AudioMixer _mixer;
        /// <summary>
        /// The engine
        /// </summary>
        private readonly AudioEngine _engine;
        /// <summary>
        /// The dictionary
        /// </summary>
        private readonly Dictionary<int, long> _loopHandles = new Dictionary<int, long>();
        /// <summary>
        /// The listener position
        /// </summary>
        private Vector2F _listenerPosition;
        /// <summary>
        /// The settings
        /// </summary>
        private AudioSettings _settings;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>
        ///     Initializes the audio engine from the scene audio clip catalog and starts play-on-start sources.
        /// </summary>
        public SceneAudioSystem(SceneDocument scene, Func<IPlayer> playerFactory = null, AudioSettings settings = null)
        {
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
            _listenerPosition = scene.AudioListenerPosition;
            _mixer = new AudioMixer();
            _settings = settings != null ? settings.Clone() : AudioConfiguration.Current;
            _settings.Normalize();
            _settings.ApplyTo(_mixer);
            SpatialAudioEnabled = _settings.SpatialAudioEnabled;
            _library = new AudioLibrary();
            for (int i = 0; i < scene.AudioClips.Count; i++)
            {
                SceneAudioClip clip = scene.AudioClips[i];
                if (clip == null || string.IsNullOrWhiteSpace(clip.Resource))
                {
                    continue;
                }

                try
                {
                    _library.Register(new AudioClip(
                        ClipKey(clip.Id),
                        clip.Resource,
                        clip.Bus,
                        clip.Loop,
                        clip.BaseVolume,
                        clip.CooldownSeconds,
                        clip.MaxInstances,
                        clip.Priority));
                }
                catch
                {
                    // Ignore invalid or duplicate clip definitions.
                }
            }

            _engine = new AudioEngine(_library, _mixer, playerFactory, _settings.MaxVoicesCount);
            StartPlayOnStartSources();
        }

        /// <summary>Gets the underlying multi-voice audio engine.</summary>
        public AudioEngine Engine => _engine;

        /// <summary>Gets the mixer controlling bus volumes.</summary>
        public AudioMixer Mixer => _mixer;

        /// <summary>Gets or sets whether scene sources apply spatial attenuation.</summary>
        public bool SpatialAudioEnabled { get; set; }

        /// <summary>Gets a normalized snapshot of the active audio settings.</summary>
        public AudioSettings Settings => _settings.Clone();

        /// <summary>
        ///     Applies mixer volumes/mutes and spatial playback mode to this live system.
        ///     Voice-count changes take effect for the next runtime created.
        /// </summary>
        public void ApplySettings(AudioSettings settings)
        {
            if (settings == null)
            {
                return;
            }

            AudioSettings next = settings.Clone();
            next.Normalize();
            next.ApplyTo(_mixer);
            SpatialAudioEnabled = next.SpatialAudioEnabled;
            _settings = next;
        }

        /// <summary>Gets the registered audio clip library.</summary>
        public AudioLibrary Library => _library;

        /// <summary>Gets or sets the listener position used for spatial attenuation.</summary>
        public Vector2F ListenerPosition
        {
            get => _listenerPosition;
            set => _listenerPosition = value;
        }

        /// <summary>Gets the number of registered audio clips.</summary>
        public int ClipCount => _library.Count;

        /// <summary>Gets the number of currently active voices.</summary>
        public int ActiveVoices => _engine.ActiveVoices;

        /// <summary>Gets the number of active looping source handles.</summary>
        public int ActiveLoopCount
        {
            get
            {
                int count = 0;
                foreach (KeyValuePair<int, long> pair in _loopHandles)
                {
                    if (_engine.IsHandleActive(pair.Value))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>
        ///     Returns the logical audio engine clip id for a scene audio clip identifier.
        /// </summary>
        public static string ClipKey(int clipId) => "scene-audio-" + clipId.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        ///     Plays a one-shot clip non-spatially (2D).
        /// </summary>
        public bool PlayClip(int clipId, float gain = 1f)
        {
            if (_disposed || !_library.TryGet(ClipKey(clipId), out _))
            {
                return false;
            }

            return _engine.Play(ClipKey(clipId), gain) > 0;
        }

        /// <summary>
        ///     Plays a one-shot clip at a world position with listener attenuation.
        /// </summary>
        public bool PlayClipAt(int clipId, Vector2F position, float gain = 1f, float maxDistance = 600f)
        {
            if (_disposed || !_library.TryGet(ClipKey(clipId), out _))
            {
                return false;
            }

            if (!SpatialAudioEnabled)
            {
                return _engine.Play(ClipKey(clipId), gain) > 0;
            }

            float distanceLimit = EngineMathF.Max(0.001f, maxDistance);
            return _engine.PlayAt(
                ClipKey(clipId),
                position.X,
                position.Y,
                _listenerPosition.X,
                _listenerPosition.Y,
                distanceLimit,
                gain) > 0;
        }

        /// <summary>
        ///     Starts a looping preview of a registered clip and returns its voice handle, or 0.
        /// </summary>
        public long PlayLoopClip(int clipId, float gain = 1f)
        {
            if (_disposed || !_library.TryGet(ClipKey(clipId), out _))
            {
                return 0;
            }

            return _engine.StartLoop(ClipKey(clipId), gain);
        }

        /// <summary>
        ///     Stops all voices of a scene audio clip.
        /// </summary>
        public bool StopClip(int clipId)
        {
            if (_disposed)
            {
                return false;
            }

            return _engine.Stop(ClipKey(clipId)) > 0;
        }

        /// <summary>
        ///     Plays the audio source attached to a scene object, respecting 2D/spatial mode and loop flags.
        /// </summary>
        public bool PlayObject(int objectId)
        {
            SceneObject sceneObject = _scene.FindObject(objectId);
            return PlayObject(sceneObject);
        }

        /// <summary>
        ///     Plays the audio source attached to a scene object, respecting 2D/spatial mode and loop flags.
        /// </summary>
        public bool PlayObject(SceneObject sceneObject)
        {
            if (_disposed || sceneObject == null || !sceneObject.AudioEnabled || sceneObject.AudioClipId <= 0)
            {
                return false;
            }

            SceneAudioClip definition = _scene.FindAudioClip(sceneObject.AudioClipId);
            string key = ClipKey(sceneObject.AudioClipId);
            if (definition == null || !_library.TryGet(key, out _))
            {
                return false;
            }

            float volume = EngineMath.Clamp(float.IsNaN(sceneObject.AudioVolume) ? 0f : sceneObject.AudioVolume, 0f, 1f);
            float maxDistance = EngineMathF.Max(0.001f, float.IsNaN(sceneObject.AudioMaxDistance) ? 1f : sceneObject.AudioMaxDistance);
            Vector2F position = SceneHierarchy.GetWorldPosition(_scene, sceneObject);

            if (definition.Loop)
            {
                if (_loopHandles.TryGetValue(sceneObject.Id, out long oldHandle))
                {
                    _engine.StopHandle(oldHandle);
                    _loopHandles.Remove(sceneObject.Id);
                }

                float gain = volume;
                if (sceneObject.AudioSpatial && SpatialAudioEnabled)
                {
                    float attenuation = SpatialAttenuation(position, maxDistance);
                    if (attenuation <= 0f)
                    {
                        return false;
                    }

                    gain *= attenuation;
                }

                long handle = _engine.StartLoop(key, gain);
                if (handle <= 0)
                {
                    return false;
                }

                _loopHandles[sceneObject.Id] = handle;
                return true;
            }

            if (sceneObject.AudioSpatial && SpatialAudioEnabled)
            {
                return _engine.PlayAt(
                    key,
                    position.X,
                    position.Y,
                    _listenerPosition.X,
                    _listenerPosition.Y,
                    maxDistance,
                    volume) > 0;
            }

            return _engine.Play(key, volume) > 0;
        }

        /// <summary>
        ///     Stops looping or one-shot voices started for an object.
        /// </summary>
        public bool StopObject(int objectId)
        {
            if (_loopHandles.TryGetValue(objectId, out long handle))
            {
                _loopHandles.Remove(objectId);
                return _engine.StopHandle(handle);
            }

            SceneObject sceneObject = _scene.FindObject(objectId);
            if (sceneObject == null || sceneObject.AudioClipId <= 0)
            {
                return false;
            }

            return _engine.Stop(ClipKey(sceneObject.AudioClipId)) > 0;
        }

        /// <summary>
        ///     Stops every active voice and loop.
        /// </summary>
        public void StopAll()
        {
            _loopHandles.Clear();
            _engine.StopAll();
        }

        /// <summary>
        ///     Advances audio engine time and releases finished voices.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (_disposed)
            {
                EngineDiagnostics.Trace("Audio", "AUDIO_STEP_DISPOSED", "Audio step ignored on disposed system.");
                return;
            }

            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0f)
            {
                EngineDiagnostics.Warning("Audio", "AUDIO_INVALID_DELTA", "Invalid audio delta ignored.");
                return;
            }

            try
            {
                _engine.Update(deltaTime);
                PruneLoopHandles();
            }
            catch (Exception exception)
            {
                EngineDiagnostics.Error("Audio", "AUDIO_STEP_FAILED", "Audio update failed.", exception);
            }
        }

        /// <summary>
        ///     Stops every voice and disposes the audio engine.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _loopHandles.Clear();
            try
            {
                _engine.Dispose();
            }
            catch (Exception exception)
            {
                EngineDiagnostics.Error("Audio", "AUDIO_DISPOSE_FAILED", "Audio dispose failed.", exception);
            }

            _disposed = true;
        }

        /// <summary>
        /// Starts the play on start sources
        /// </summary>
        private void StartPlayOnStartSources()
        {
            for (int i = 0; i < _scene.Objects.Count; i++)
            {
                SceneObject sceneObject = _scene.Objects[i];
                if (sceneObject == null || !SceneHierarchy.IsActiveInHierarchy(_scene, sceneObject) ||
                    !sceneObject.AudioEnabled || !sceneObject.AudioPlayOnStart || sceneObject.AudioClipId <= 0)
                {
                    continue;
                }

                PlayObject(sceneObject);
            }
        }

        /// <summary>
        /// Spatials the attenuation using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="maxDistance">The max distance</param>
        /// <returns>The float</returns>
        private float SpatialAttenuation(Vector2F position, float maxDistance)
        {
            float dx = position.X - _listenerPosition.X;
            float dy = position.Y - _listenerPosition.Y;
            float distance = EngineMathF.Sqrt(dx * dx + dy * dy);
            return AudioEngine.Attenuation(distance, maxDistance);
        }

        /// <summary>
        /// Prunes the loop handles
        /// </summary>
        private void PruneLoopHandles()
        {
            if (_loopHandles.Count == 0)
            {
                return;
            }

            List<int> stale = null;
            foreach (KeyValuePair<int, long> pair in _loopHandles)
            {
                if (_engine.IsHandleActive(pair.Value))
                {
                    continue;
                }

                if (stale == null)
                {
                    stale = new List<int>();
                }

                stale.Add(pair.Key);
            }

            if (stale == null)
            {
                return;
            }

            for (int i = 0; i < stale.Count; i++)
            {
                _loopHandles.Remove(stale[i]);
            }
        }
    }
}
