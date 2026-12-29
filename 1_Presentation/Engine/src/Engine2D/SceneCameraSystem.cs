using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Runtime camera system that drives the scene camera follow, smoothing, clamping and ECS camera component.
    /// </summary>
    public sealed class SceneCameraSystem
    {
        /// <summary>
        /// The current center
        /// </summary>
        private Vector2F _currentCenter;
        /// <summary>
        /// The initialized
        /// </summary>
        private bool _initialized;
        /// <summary>
        /// The current shake offset
        /// </summary>
        private Vector2F _currentShakeOffset;
        /// <summary>
        /// The shake clock
        /// </summary>
        private float _shakeClock;

        /// <summary>Gets the current smoothed camera center.</summary>
        public Vector2F CurrentCenter => _currentCenter;

        /// <summary>Gets the deterministic shake offset applied on top of the smoothed center.</summary>
        public Vector2F CurrentShakeOffset => _currentShakeOffset;

        /// <summary>Gets whether the camera system has initialized its internal center.</summary>
        public bool IsInitialized => _initialized;

        /// <summary>
        ///     Resets the camera smoothing state so the next step starts from the scene camera position.
        /// </summary>
        public void Reset()
        {
            _initialized = false;
            _currentCenter = default;
            _currentShakeOffset = default;
            _shakeClock = 0f;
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

            float minZoom = SanitizePositive(camera.MinZoom, 0.02f);
            float maxZoom = EngineMathF.Max(minZoom, SanitizePositive(camera.MaxZoom, 16f));
            camera.MinZoom = minZoom;
            camera.MaxZoom = maxZoom;
            camera.Zoom = EngineMath.Clamp(SanitizePositive(camera.Zoom, 0.5f), minZoom, maxZoom);

            SceneObject follow = camera.FollowObjectId > 0 && camera.FollowObjectId != 0
                ? runtime.Scene.FindObject(camera.FollowObjectId)
                : null;
            Vector2F followPosition = follow != null
                ? SceneHierarchy.GetWorldPosition(runtime.Scene, follow)
                : camera.Position;
            Vector2F target = follow != null
                ? new Vector2F(followPosition.X + camera.FollowOffset.X, followPosition.Y + camera.FollowOffset.Y)
                : camera.Position;

            if (follow != null)
            {
                target = ApplyLookAhead(camera, follow, target);
                Vector2F desired = ApplyDeadZone(camera, _currentCenter, target);
                float smoothing = EngineMathF.Max(0f, float.IsNaN(camera.Smoothing) ? 0f : camera.Smoothing);
                if (smoothing <= 0f)
                {
                    _currentCenter = desired;
                }
                else
                {
                    float blend = 1f - EngineMathF.Exp(-smoothing * EngineMathF.Max(0f, deltaTime));
                    _currentCenter = new Vector2F(
                        _currentCenter.X + (desired.X - _currentCenter.X) * blend,
                        _currentCenter.Y + (desired.Y - _currentCenter.Y) * blend);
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
            UpdateShake(camera, deltaTime);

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

        /// <summary>
        /// Sanitizes the positive using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float SanitizePositive(float value, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) || value <= 0f ? fallback : value;

        /// <summary>
        /// Applies the look ahead using the specified camera
        /// </summary>
        /// <param name="camera">The camera</param>
        /// <param name="follow">The follow</param>
        /// <param name="target">The target</param>
        /// <returns>The vector</returns>
        private static Vector2F ApplyLookAhead(SceneCamera2D camera, SceneObject follow, Vector2F target)
        {
            float lookAheadTime = camera.LookAheadTime;
            if (float.IsNaN(lookAheadTime) || float.IsInfinity(lookAheadTime) || lookAheadTime <= 0f)
            {
                return target;
            }

            float maxDistance = EngineMathF.Max(0f, float.IsNaN(camera.MaxLookAhead) ? 0f : camera.MaxLookAhead);
            if (maxDistance <= 0f)
            {
                return target;
            }

            Vector2F lead = new Vector2F(follow.Velocity.X * lookAheadTime, follow.Velocity.Y * lookAheadTime);
            float length = EngineMathF.Sqrt(lead.X * lead.X + lead.Y * lead.Y);
            if (length > maxDistance && length > 0.0001f)
            {
                float scale = maxDistance / length;
                lead = new Vector2F(lead.X * scale, lead.Y * scale);
            }

            return new Vector2F(target.X + lead.X, target.Y + lead.Y);
        }

        /// <summary>
        /// Applies the dead zone using the specified camera
        /// </summary>
        /// <param name="camera">The camera</param>
        /// <param name="current">The current</param>
        /// <param name="target">The target</param>
        /// <returns>The vector</returns>
        private static Vector2F ApplyDeadZone(SceneCamera2D camera, Vector2F current, Vector2F target)
        {
            float deadWidth = float.IsNaN(camera.DeadZoneSize.X) || camera.DeadZoneSize.X <= 0f ? 0f : camera.DeadZoneSize.X;
            float deadHeight = float.IsNaN(camera.DeadZoneSize.Y) || camera.DeadZoneSize.Y <= 0f ? 0f : camera.DeadZoneSize.Y;
            if (deadWidth <= 0f && deadHeight <= 0f)
            {
                return target;
            }

            float halfWidth = deadWidth * 0.5f;
            float halfHeight = deadHeight * 0.5f;
            float x = current.X;
            if (deadWidth > 0f)
            {
                if (target.X > current.X + halfWidth)
                {
                    x = target.X - halfWidth;
                }
                else if (target.X < current.X - halfWidth)
                {
                    x = target.X + halfWidth;
                }
            }
            else
            {
                x = target.X;
            }

            float y = current.Y;
            if (deadHeight > 0f)
            {
                if (target.Y > current.Y + halfHeight)
                {
                    y = target.Y - halfHeight;
                }
                else if (target.Y < current.Y - halfHeight)
                {
                    y = target.Y + halfHeight;
                }
            }
            else
            {
                y = target.Y;
            }

            return new Vector2F(x, y);
        }

        /// <summary>
        /// Updates the shake using the specified camera
        /// </summary>
        /// <param name="camera">The camera</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateShake(SceneCamera2D camera, float deltaTime)
        {
            float trauma = float.IsNaN(camera.Trauma) || float.IsInfinity(camera.Trauma)
                ? 0f
                : EngineMath.Clamp(camera.Trauma, 0f, 1f);
            if (trauma <= 0f)
            {
                _currentShakeOffset = default;
                _shakeClock = 0f;
                return;
            }

            _shakeClock += EngineMathF.Max(0f, deltaTime);
            float maxOffset = EngineMathF.Max(0f, float.IsNaN(camera.ShakeMaxOffset) ? 0f : camera.ShakeMaxOffset);
            float strength = trauma * trauma * maxOffset;
            float component = strength * 0.70710678f;
            _currentShakeOffset = new Vector2F(
                component * EngineMathF.Sin(_shakeClock * 37.7f + 1.3f),
                component * EngineMathF.Sin(_shakeClock * 41.3f + 4.1f));

            float decay = float.IsNaN(camera.ShakeDecay) || camera.ShakeDecay < 0f ? 0f : camera.ShakeDecay;
            camera.Trauma = EngineMathF.Max(0f, trauma - decay * EngineMathF.Max(0f, deltaTime));
        }

        /// <summary>
        /// Clamps the to world using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="camera">The camera</param>
        /// <param name="center">The center</param>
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
