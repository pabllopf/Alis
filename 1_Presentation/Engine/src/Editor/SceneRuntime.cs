using System;
using Alis.Core.Audio.Interfaces;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Composite runtime for play mode: 2D physics, sprite animation and 2D/spatial audio.
    /// </summary>
    public sealed class SceneRuntime : IDisposable
    {
        private bool _disposed;

        /// <summary>
        ///     Initializes physics, animation and audio systems for a runtime scene snapshot.
        /// </summary>
        public SceneRuntime(SceneDocument runtimeScene, Func<IPlayer> audioPlayerFactory = null)
        {
            Scene = runtimeScene ?? throw new ArgumentNullException(nameof(runtimeScene));
            Physics = new ScenePhysicsWorld(Scene);
            Animation = new SceneAnimationPlayer(Scene);
            Audio = new SceneAudioSystem(Scene, audioPlayerFactory);
        }

        /// <summary>Gets the runtime scene.</summary>
        public SceneDocument Scene { get; }

        /// <summary>Gets the runtime physics world.</summary>
        public ScenePhysicsWorld Physics { get; }

        /// <summary>Gets the runtime animation player.</summary>
        public SceneAnimationPlayer Animation { get; }

        /// <summary>Gets the runtime audio system.</summary>
        public SceneAudioSystem Audio { get; }

        /// <summary>Gets the elapsed runtime time in seconds.</summary>
        public float Time { get; private set; }

        /// <summary>
        ///     Advances physics, animation, animation-triggered audio and the audio engine.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (_disposed || float.IsNaN(deltaTime) || deltaTime <= 0f)
            {
                return;
            }

            float dt = MathF.Min(deltaTime, 0.05f);
            Physics.Step(dt);
            Animation.Step(dt);
            DispatchAnimationEvents();
            Audio.Step(dt);
            Time += dt;
        }

        /// <summary>
        ///     Disposes runtime audio resources.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            Audio.Dispose();
            _disposed = true;
        }

        private void DispatchAnimationEvents()
        {
            for (int i = 0; i < Animation.Events.Count; i++)
            {
                SceneAnimationEventInstance animationEvent = Animation.Events[i];
                if (animationEvent.AudioClipId <= 0)
                {
                    continue;
                }

                SceneObject sceneObject = Scene.FindObject(animationEvent.ObjectId);
                if (sceneObject != null && sceneObject.AudioSpatial)
                {
                    Audio.PlayClipAt(animationEvent.AudioClipId, sceneObject.Position, 1f, sceneObject.AudioMaxDistance);
                }
                else
                {
                    Audio.PlayClip(animationEvent.AudioClipId, 1f);
                }
            }
        }
    }
}
