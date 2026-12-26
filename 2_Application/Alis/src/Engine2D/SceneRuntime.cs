using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio.Interfaces;

namespace Alis.Core.Engine2D
{
    /// <summary>
    ///     Composite runtime for play mode: ECS scene, 2D physics, gameplay, animation, audio, camera and culling.
    /// </summary>
    public sealed class SceneRuntime : IDisposable
    {
        private bool _disposed;

        /// <summary>
        ///     Initializes the runtime systems for a runtime scene snapshot.
        /// </summary>
        public SceneRuntime(SceneDocument runtimeScene, Func<IPlayer> audioPlayerFactory = null,
            SceneScriptRegistry scriptRegistry = null)
        {
            Scene = runtimeScene ?? throw new ArgumentNullException(nameof(runtimeScene));
            Events = new SceneEventBus();
            Services = new SceneServiceRegistry();
            Ecs = new SceneEcsRuntime(Scene);
            Input = new SceneInputSystem();
            Physics = new ScenePhysicsWorld(Scene);
            Animation = new SceneAnimationPlayer(Scene);
            Timelines = new SceneAnimationTimelinePlayer(Scene);
            Audio = new SceneAudioSystem(Scene, audioPlayerFactory);
            Gameplay = new SceneGameplaySystem();
            Scripts = new SceneNodeScriptSystem();
            CSharpScripts = new SceneScriptSystem(scriptRegistry);
            Camera = new SceneCameraSystem();
            Culling = new SceneCullingSystem();
        }

        /// <summary>Gets the runtime scene.</summary>
        public SceneDocument Scene { get; }

        /// <summary>Gets the ECS runtime linked with the scene objects.</summary>
        public SceneEcsRuntime Ecs { get; }

        /// <summary>Gets the gameplay input system.</summary>
        public SceneInputSystem Input { get; }

        /// <summary>Gets the runtime physics world.</summary>
        public ScenePhysicsWorld Physics { get; }

        /// <summary>Gets the runtime animation player.</summary>
        public SceneAnimationPlayer Animation { get; }

        /// <summary>Gets the property timeline player.</summary>
        public SceneAnimationTimelinePlayer Timelines { get; }

        /// <summary>Gets the runtime audio system.</summary>
        public SceneAudioSystem Audio { get; }

        /// <summary>Gets the runtime gameplay behavior system.</summary>
        public SceneGameplaySystem Gameplay { get; }

        /// <summary>Gets the runtime visual node-script system.</summary>
        public SceneNodeScriptSystem Scripts { get; }

        /// <summary>Gets the runtime precompiled C# script system.</summary>
        public SceneScriptSystem CSharpScripts { get; }

        /// <summary>Gets the typed runtime event bus.</summary>
        public SceneEventBus Events { get; }

        /// <summary>Gets the owner-scoped task scheduler.</summary>
        public SceneScriptScheduler Scheduler => CSharpScripts.Scheduler;

        /// <summary>Gets the runtime service registry.</summary>
        public SceneServiceRegistry Services { get; }

        /// <summary>Gets the runtime camera system.</summary>
        public SceneCameraSystem Camera { get; }

        /// <summary>Gets the runtime culling system.</summary>
        public SceneCullingSystem Culling { get; }

        /// <summary>Gets the elapsed runtime time in seconds.</summary>
        public float Time { get; private set; }

        /// <summary>Gets or sets the gameplay viewport size in logical pixels.</summary>
        public Vector2F ViewportSize { get; set; } = new Vector2F(640f, 360f);

        /// <summary>
        ///     Gets the active camera center and zoom, falling back to a fitted view when the camera is disabled.
        /// </summary>
        public bool GetCameraView(out Vector2F center, out float zoom)
        {
            SceneCamera2D camera = Scene.Camera;
            if (camera != null && camera.Enabled && camera.Zoom > 0.0001f)
            {
                center = camera.Position;
                zoom = EngineMath.Clamp(camera.Zoom, 0.02f, 16f);
                return true;
            }

            float viewportWidth = EngineMathF.Max(1f, ViewportSize.X);
            float viewportHeight = EngineMathF.Max(1f, ViewportSize.Y);
            float worldWidth = EngineMathF.Max(1f, Scene.WorldSize.X);
            float worldHeight = EngineMathF.Max(1f, Scene.WorldSize.Y);
            center = new Vector2F(worldWidth * 0.5f, worldHeight * 0.5f);
            zoom = EngineMath.Clamp(
                EngineMathF.Min(
                    EngineMathF.Max(1f, viewportWidth - 16f) / worldWidth,
                    EngineMathF.Max(1f, viewportHeight - 16f) / worldHeight),
                0.02f,
                16f);
            return false;
        }

        /// <summary>
        ///     Updates the viewport used by the camera clamp and culling systems.
        /// </summary>
        public void UpdateViewport(Vector2F viewportSize)
        {
            if (viewportSize.X > 1f && viewportSize.Y > 1f)
            {
                ViewportSize = viewportSize;
            }
        }

        /// <summary>
        ///     Advances gameplay, physics, animation, audio, camera and culling for one frame.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (_disposed || float.IsNaN(deltaTime) || deltaTime <= 0f)
            {
                return;
            }

            float dt = EngineMathF.Min(deltaTime, 0.05f);
            Input.BeginStep();
            Ecs.SyncFromScene();
            Gameplay.Step(this, dt);
            Scripts.Step(this, dt);
            CSharpScripts.Step(this, dt);
            Physics.Step(dt);
            Gameplay.ProcessTriggerEvents(this);
            Scripts.ProcessTriggerEvents(this);
            Animation.Step(dt);
            Timelines.Step(dt);
            DispatchAnimationEvents();
            Audio.Step(dt);
            Ecs.SyncFromScene();
            Camera.Step(this, dt);
            UpdateCulling();
            Time += dt;
        }

        /// <summary>
        ///     Disposes runtime audio and ECS resources.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            Audio.Dispose();
            Scripts.Reset();
            CSharpScripts.Dispose();
            Events.Clear();
            Services.Clear();
            Ecs.Dispose();
            _disposed = true;
        }

        private void UpdateCulling()
        {
            GetCameraView(out Vector2F center, out float zoom);
            float halfWidth = EngineMathF.Max(1f, ViewportSize.X) / (2f * zoom);
            float halfHeight = EngineMathF.Max(1f, ViewportSize.Y) / (2f * zoom);
            Bounds2D viewBounds = new Bounds2D(
                new Vector2F(center.X - halfWidth, center.Y - halfHeight),
                new Vector2F(center.X + halfWidth, center.Y + halfHeight));
            Culling.Step(this, viewBounds, zoom);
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
