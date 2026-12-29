using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Runtime culling system that updates ECS renderable visibility flags and culling statistics.
    /// </summary>
    public sealed class SceneCullingSystem
    {
        /// <summary>Gets the number of renderable objects visible in the last culling pass.</summary>
        public int LastVisible { get; private set; }

        /// <summary>Gets the number of renderable objects culled in the last culling pass.</summary>
        public int LastCulled { get; private set; }

        /// <summary>Gets the expanded world bounds used by the last culling pass.</summary>
        public Bounds2D LastCullBounds { get; private set; }

        /// <summary>
        ///     Updates every ECS renderable entity against the camera view bounds.
        /// </summary>
        public void Step(SceneRuntime runtime, Bounds2D viewBounds, float zoom)
        {
            LastVisible = 0;
            LastCulled = 0;
            if (runtime == null)
            {
                return;
            }

            Bounds2D cullBounds = viewBounds.Expand(64f / EngineMathF.Max(0.0001f, zoom));
            LastCullBounds = cullBounds;
            GameObjectQueryEnumerator.QueryEnumerable entities =
                runtime.Ecs.EcsScene.Query<With<SceneEcsRenderableTag>>().EnumerateWithEntities();
            foreach (GameObject entity in entities)
            {
                ref SceneEcsLink link = ref entity.Get<SceneEcsLink>();
                ref SceneEcsRenderable renderable = ref entity.Get<SceneEcsRenderable>();
                SceneObject sceneObject = runtime.Scene.FindObject(link.ObjectId);
                SceneWorldTransform transform = sceneObject != null
                    ? SceneHierarchy.Resolve(runtime.Scene, sceneObject)
                    : SceneWorldTransform.Identity;
                if (sceneObject == null || !transform.Visible)
                {
                    renderable.Visible = false;
                    renderable.Culled = true;
                    LastCulled++;
                    continue;
                }

                renderable.Visible = true;
                bool culled = !SceneGeometry.GetBounds(sceneObject, transform).Intersects(cullBounds);
                renderable.Culled = culled;
                if (culled)
                {
                    LastCulled++;
                }
                else
                {
                    LastVisible++;
                }
            }
        }
    }
}
