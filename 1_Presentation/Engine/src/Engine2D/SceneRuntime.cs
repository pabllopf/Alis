using System;
using Alis.Core.Aspect.Logging.Abstractions;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio.Interfaces;
using Alis.Core.Physic.Dynamics;
using EcsWorld = Alis.Core.Ecs.Scene;
using RuntimeAudioEngine = Alis.Core.Audio.AudioEngine;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Composite runtime for play mode: ECS scene, 2D physics, gameplay, animation, audio, camera and culling.
    /// </summary>
    public sealed class SceneRuntime : IDisposable
    {
        /// <summary>
        /// The disposed
        /// </summary>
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
            Vfx = new SceneVfxSystem();
            DebugDraw = new SceneDebugDraw();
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

        /// <summary>Gets the runtime CPU VFX system backed by the Alis.Core.Graphic particle module.</summary>
        public SceneVfxSystem Vfx { get; }

        /// <summary>Gets the release-gated per-frame debug draw command buffer.</summary>
        public SceneDebugDraw DebugDraw { get; }

        /// <summary>Gets the underlying Alis.Core.Physic world used by the runtime physics.</summary>
        public WorldPhysic PhysicsWorld => Physics.World;

        /// <summary>Gets the underlying Alis.Core.Audio engine used by the runtime audio.</summary>
        public RuntimeAudioEngine AudioEngine => Audio.Engine;

        /// <summary>Gets the underlying Alis.Core.Ecs scene used by the runtime ECS.</summary>
        public EcsWorld EcsWorld => Ecs.EcsScene;

        /// <summary>Captures a snapshot of the live Alis physics, graphics, ECS and audio modules.</summary>
        /// <returns>Module counts and backend information for diagnostics and Engine UI.</returns>
        public EngineModuleSnapshot ModuleStatus() => EngineModuleStatus.Capture(this);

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
                float minZoom = float.IsNaN(camera.MinZoom) || camera.MinZoom <= 0f ? 0.02f : camera.MinZoom;
                float maxZoom = float.IsNaN(camera.MaxZoom) || camera.MaxZoom < minZoom ? EngineMathF.Max(minZoom, 16f) : camera.MaxZoom;
                zoom = EngineMath.Clamp(camera.Zoom, minZoom, maxZoom);
                center = new Vector2F(
                    camera.Position.X + Camera.CurrentShakeOffset.X,
                    camera.Position.Y + Camera.CurrentShakeOffset.Y);
                if (camera.PixelSnap && zoom > 0f)
                {
                    center = new Vector2F(
                        EngineMathF.Round(center.X * zoom) / zoom,
                        EngineMathF.Round(center.Y * zoom) / zoom);
                }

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
            if (float.IsNaN(viewportSize.X) || float.IsNaN(viewportSize.Y) || float.IsInfinity(viewportSize.X) ||
                float.IsInfinity(viewportSize.Y) || viewportSize.X <= 1f || viewportSize.Y <= 1f)
            {
                EngineDiagnostics.Warning("Runtime", "RUNTIME_VIEWPORT_REJECTED",
                    "Invalid viewport size ignored: " + viewportSize.X.ToString("R", System.Globalization.CultureInfo.InvariantCulture) +
                    "x" + viewportSize.Y.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + ".");
                return;
            }

            ViewportSize = viewportSize;
        }

        /// <summary>
        ///     Advances gameplay, physics, animation, audio, camera and culling for one frame.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (_disposed)
            {
                EngineDiagnostics.Trace("Runtime", "RUNTIME_STEP_DISPOSED", "Step ignored on a disposed runtime.");
                return;
            }

            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0f)
            {
                EngineDiagnostics.Warning("Runtime", "RUNTIME_INVALID_DELTA",
                    "Invalid simulation delta ignored: " + deltaTime.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + ".",
                    "scene=" + Scene.Name);
                return;
            }

            if (deltaTime == 0f)
            {
                EngineDiagnostics.Trace("Runtime", "RUNTIME_ZERO_DELTA", "Zero delta step skipped.", "scene=" + Scene.Name);
                return;
            }

            if (deltaTime > 0.05f)
            {
                EngineDiagnostics.Debug("Runtime", "RUNTIME_DELTA_CLAMPED",
                    "Large simulation delta clamped to 0.05s.", "requested=" + deltaTime.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            }

            EngineGuard.CheckDebug(Scene != null, "RUNTIME_SCENE_INVALID",
                "Runtime scene/object list is invalid before step.");
            EngineGuard.CheckDebug(!(ViewportSize.X <= 0f || ViewportSize.Y <= 0f ||
                float.IsNaN(ViewportSize.X) || float.IsNaN(ViewportSize.Y)), "RUNTIME_VIEWPORT_INVALID",
                "Runtime viewport size must be finite and positive.");
            float dt = EngineMathF.Min(deltaTime, 0.05f);
            if (EngineDiagnostics.IsEnabled(LogLevel.Trace))
            {
                EngineDiagnostics.Trace("Runtime", "RUNTIME_STEP_START",
                    "t=" + Time.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) +
                    " dt=" + dt.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture) +
                    " objects=" + Scene.Objects.Count, "scene=" + Scene.Name);
            }

            DebugDraw.BeginFrame();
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
            Vfx.Update(dt);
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

            SafeDispose(Audio.Dispose, "Audio");
            SafeDispose(Vfx.Clear, "Vfx");
            SafeDispose(Scripts.Reset, "NodeScripts");
            SafeDispose(CSharpScripts.Dispose, "Scripts");
            SafeDispose(DebugDraw.BeginFrame, "DebugDraw");
            SafeDispose(Events.Clear, "Events");
            SafeDispose(Services.Clear, "Services");
            SafeDispose(Ecs.Dispose, "Ecs");
            _disposed = true;
            EngineDiagnostics.Info("Runtime", "RUNTIME_DISPOSED", "Runtime disposed.", "scene=" + (Scene != null ? Scene.Name : string.Empty));
        }

        /// <summary>
        /// Safes the dispose using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        /// <param name="subsystem">The subsystem</param>
        private static void SafeDispose(Action action, string subsystem)
        {
            try
            {
                action?.Invoke();
            }
            catch (Exception exception)
            {
                EngineDiagnostics.Error("Runtime", "RUNTIME_DISPOSE_FAILED",
                    "Subsystem dispose failed: " + subsystem + ".", exception, "subsystem=" + subsystem);
            }
        }

        /// <summary>
        /// Updates the culling
        /// </summary>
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

        /// <summary>
        /// Dispatches the animation events
        /// </summary>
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
                    Audio.PlayClipAt(animationEvent.AudioClipId, SceneHierarchy.GetWorldPosition(Scene, sceneObject), 1f, sceneObject.AudioMaxDistance);
                }
                else
                {
                    Audio.PlayClip(animationEvent.AudioClipId, 1f);
                }
            }
        }
    }
}
