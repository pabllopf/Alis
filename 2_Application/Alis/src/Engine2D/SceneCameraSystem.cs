using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Core.Engine2D
{
    /// <summary>
    ///     Runtime camera system that drives the scene camera follow, smoothing, clamping and ECS camera component.
    /// </summary>
    public sealed class SceneCameraSystem
    {
        private Vector2F _currentCenter;
        private bool _initialized;

        /// <summary>Gets the current smoothed camera center.</summary>
        public Vector2F CurrentCenter => _currentCenter;

        /// <summary>Gets whether the camera system has initialized its internal center.</summary>
        public bool IsInitialized => _initialized;

        /// <summary>
        ///     Resets the camera smoothing state so the next step starts from the scene camera position.
        /// </summary>
        public void Reset()
        {
            _initialized = false;
            _currentCenter = default;
        }

        /// <summary>
        ///     Updates the camera position, follow target, clamping and ECS camera component.
        /// </summary>
        public void Step(SceneRuntime runtime, float deltaTime)
        {
            if (runtime == null || runtime.Scene == null)
            {
                return;
            }

            SceneCamera2D camera = runtime.Scene.Camera;
            if (camera == null)
            {
                return;
            }

            if (!_initialized)
            {
                _currentCenter = camera.Position;
                _initialized = true;
            }

            SceneObject follow = camera.FollowObjectId > 0 && camera.FollowObjectId != 0
                ? runtime.Scene.FindObject(camera.FollowObjectId)
                : null;
            Vector2F target = follow != null
                ? new Vector2F(follow.Position.X + camera.FollowOffset.X, follow.Position.Y + camera.FollowOffset.Y)
                : camera.Position;

            if (follow != null)
            {
                float smoothing = EngineMathF.Max(0f, float.IsNaN(camera.Smoothing) ? 0f : camera.Smoothing);
                if (smoothing <= 0f)
                {
                    _currentCenter = target;
                }
                else
                {
                    float blend = 1f - EngineMathF.Exp(-smoothing * EngineMathF.Max(0f, deltaTime));
                    _currentCenter = new Vector2F(
                        _currentCenter.X + (target.X - _currentCenter.X) * blend,
                        _currentCenter.Y + (target.Y - _currentCenter.Y) * blend);
                }
            }
            else
            {
                _currentCenter = target;
            }

            if (camera.ClampToWorld)
            {
                ClampToWorld(runtime, camera, ref _currentCenter);
            }

            camera.Position = _currentCenter;

            GameObjectQueryEnumerator.QueryEnumerable cameraEntities =
                runtime.Ecs.EcsScene.Query<With<SceneEcsCameraTag>>().EnumerateWithEntities();
            foreach (GameObject entity in cameraEntities)
            {
                ref SceneEcsCamera ecsCamera = ref entity.Get<SceneEcsCamera>();
                ecsCamera.Enabled = camera.Enabled;
                ecsCamera.Position = camera.Position;
                ecsCamera.Zoom = camera.Zoom;
                ecsCamera.FollowObjectId = camera.FollowObjectId;
                ecsCamera.Smoothing = camera.Smoothing;
                ecsCamera.ClampToWorld = camera.ClampToWorld;
            }
        }

        private static void ClampToWorld(SceneRuntime runtime, SceneCamera2D camera, ref Vector2F center)
        {
            float zoom = EngineMathF.Max(0.001f, camera.Zoom);
            Vector2F viewport = runtime.ViewportSize;
            float viewWidth = EngineMathF.Max(1f, viewport.X) / zoom;
            float viewHeight = EngineMathF.Max(1f, viewport.Y) / zoom;
            float worldWidth = EngineMathF.Max(1f, runtime.Scene.WorldSize.X);
            float worldHeight = EngineMathF.Max(1f, runtime.Scene.WorldSize.Y);
            float halfWidth = viewWidth * 0.5f;
            float halfHeight = viewHeight * 0.5f;

            float minX = worldWidth > viewWidth ? halfWidth : worldWidth * 0.5f;
            float maxX = worldWidth > viewWidth ? worldWidth - halfWidth : worldWidth * 0.5f;
            float minY = worldHeight > viewHeight ? halfHeight : worldHeight * 0.5f;
            float maxY = worldHeight > viewHeight ? worldHeight - halfHeight : worldHeight * 0.5f;

            center = new Vector2F(
                EngineMath.Clamp(center.X, minX, maxX),
                EngineMath.Clamp(center.Y, minY, maxY));
        }
    }
}
