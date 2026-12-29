using System;
using System.Collections.Generic;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Shared render-order and sprite UV helpers used by editor, runtime GL and software renderers.
    /// </summary>
    public static class SceneRenderUtility
    {
        /// <summary>Reusable thread-local comparer that caches sorting-layer orders per sort pass.</summary>
        [ThreadStatic]
        private static SortComparer _sortComparer;

        /// <summary>Returns scene objects in deterministic layer, order and id draw order.</summary>
        public static List<SceneObject> SortForRendering(SceneDocument scene)
        {
            List<SceneObject> ordered = new List<SceneObject>(scene.Objects.Count);
            FillSortedForRendering(scene, ordered);
            return ordered;
        }

        /// <summary>
        ///     Fills an existing list with scene objects in deterministic layer, order and id
        ///     draw order, enabling zero-allocation reuse across rendered frames.
        /// </summary>
        public static void FillSortedForRendering(SceneDocument scene, List<SceneObject> destination)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            destination.Clear();
            if (scene == null)
            {
                return;
            }

            List<SceneObject> source = scene.Objects;
            for (int i = 0; i < source.Count; i++)
            {
                destination.Add(source[i]);
            }

            SortComparer comparer = _sortComparer ?? (_sortComparer = new SortComparer());
            comparer.Prepare(scene);
            destination.Sort(comparer.Comparison);
        }

        /// <summary>
        ///     Allocation-free comparison over prepared sorting-layer orders. Both the comparer and
        ///     its order dictionary are reused across frames on the current thread.
        /// </summary>
        private sealed class SortComparer : IComparer<SceneObject>
        {
            /// <summary>Cached comparison delegate so List.Sort does not allocate an adapter per frame.</summary>
            public readonly Comparison<SceneObject> Comparison;
            /// <summary>Sorting-layer orders captured at the start of one sort pass.</summary>
            private readonly Dictionary<int, int> _layerOrders = new Dictionary<int, int>();

            /// <summary>Initializes the cached comparison delegate.</summary>
            public SortComparer()
            {
                Comparison = Compare;
            }
            /// <summary>Fallback order for the default sorting layer.</summary>
            private int _defaultOrder;

            /// <summary>Captures sorting-layer orders once per sort call to avoid per-comparison scans.</summary>
            public void Prepare(SceneDocument scene)
            {
                _layerOrders.Clear();
                _defaultOrder = 0;
                List<SceneSortingLayer> layers = scene?.SortingLayers;
                if (layers == null)
                {
                    return;
                }

                bool hasDefault = false;
                for (int i = 0; i < layers.Count; i++)
                {
                    SceneSortingLayer layer = layers[i];
                    if (layer == null)
                    {
                        continue;
                    }

                    if (!_layerOrders.ContainsKey(layer.Id))
                    {
                        _layerOrders[layer.Id] = layer.Order;
                    }

                    if (!hasDefault && layer.Id == SceneSortingLayer.DefaultId)
                    {
                        _defaultOrder = layer.Order;
                        hasDefault = true;
                    }
                }
            }

            /// <summary>Compares two objects by resolved layer order, layer id, layer, order and id.</summary>
            public int Compare(SceneObject a, SceneObject b)
            {
                if (ReferenceEquals(a, b))
                {
                    return 0;
                }

                if (a == null)
                {
                    return -1;
                }

                if (b == null)
                {
                    return 1;
                }

                int orderA = ResolveOrder(a.SortingLayerId);
                int orderB = ResolveOrder(b.SortingLayerId);
                int sortingLayerOrder = orderA.CompareTo(orderB);
                if (sortingLayerOrder != 0)
                {
                    return sortingLayerOrder;
                }

                int sortingLayerId = a.SortingLayerId.CompareTo(b.SortingLayerId);
                if (sortingLayerId != 0)
                {
                    return sortingLayerId;
                }

                int layer = a.Layer.CompareTo(b.Layer);
                if (layer != 0)
                {
                    return layer;
                }

                int order = a.Order.CompareTo(b.Order);
                if (order != 0)
                {
                    return order;
                }

                return a.Id.CompareTo(b.Id);
            }

            /// <summary>Resolves a layer id to its captured order or the default layer order.</summary>
            private int ResolveOrder(int layerId)
            {
                return _layerOrders.TryGetValue(layerId, out int order) ? order : _defaultOrder;
            }
        }

        /// <summary>
        ///     Computes sprite-sheet UV corners. u0/v0 map to the quad top-left corner, honoring flips.
        /// </summary>
        public static void GetSpriteUV(SceneObject sceneObject, out float u0, out float v0, out float u1, out float v1)
        {
            int columns = EngineMath.Max(1, sceneObject.SpriteColumns);
            int rows = EngineMath.Max(1, sceneObject.SpriteRows);
            int total = columns * rows;
            int frame = EngineMath.Clamp(sceneObject.SpriteFrame, 0, EngineMath.Max(0, total - 1));
            int column = frame % columns;
            int row = frame / columns;
            u0 = column / (float) columns;
            u1 = (column + 1) / (float) columns;
            v0 = row / (float) rows;
            v1 = (row + 1) / (float) rows;
            if (sceneObject.FlipX)
            {
                float swap = u0;
                u0 = u1;
                u1 = swap;
            }

            if (sceneObject.FlipY)
            {
                float swap = v0;
                v0 = v1;
                v1 = swap;
            }
        }
    }
}
