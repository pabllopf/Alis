using System;
using System.Collections.Generic;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Named 2D render sorting layer. Layers with larger order values render on top of layers
    ///     with smaller values; objects with the default layer retain their legacy layer/order/id
    ///     ordering behavior.
    /// </summary>
    public sealed class SceneSortingLayer
    {
        /// <summary>Identifier of the mandatory default sorting layer.</summary>
        public const int DefaultId = 0;

        /// <summary>Gets or sets the stable sorting layer identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the display name.</summary>
        public string Name { get; set; } = "Default";

        /// <summary>Gets or sets the global order of this sorting layer.</summary>
        public int Order { get; set; }

        /// <summary>Creates a deep copy of this sorting layer.</summary>
        public SceneSortingLayer Clone() => new SceneSortingLayer
        {
            Id = Id,
            Name = Name,
            Order = Order
        };

        /// <summary>Creates the default sorting layer list containing only the Default layer.</summary>
        public static List<SceneSortingLayer> CreateDefaultList()
        {
            return new List<SceneSortingLayer>
            {
                new SceneSortingLayer
                {
                    Id = DefaultId,
                    Name = "Default",
                    Order = 0
                }
            };
        }
    }

    /// <summary>Sorting layer helpers used by scene documents, codecs and renderers.</summary>
    public static class SceneSortingLayerUtility
    {
        /// <summary>Ensures the default layer exists, removes duplicates and sorts deterministically.</summary>
        public static void Normalize(List<SceneSortingLayer> layers)
        {
            if (layers == null)
            {
                return;
            }

            bool hasDefault = false;
            HashSet<int> ids = new HashSet<int>();
            for (int i = layers.Count - 1; i >= 0; i--)
            {
                SceneSortingLayer layer = layers[i];
                if (layer == null)
                {
                    layers.RemoveAt(i);
                    continue;
                }

                if (layer.Id == SceneSortingLayer.DefaultId)
                {
                    hasDefault = true;
                    layer.Name = string.IsNullOrWhiteSpace(layer.Name) ? "Default" : layer.Name;
                }
                else if (layer.Id < 0)
                {
                    layer.Id = NextId(layers);
                }
                else if (string.IsNullOrWhiteSpace(layer.Name))
                {
                    layer.Name = "Layer" + layer.Id;
                }

                if (!ids.Add(layer.Id))
                {
                    layers.RemoveAt(i);
                }
            }

            if (!hasDefault)
            {
                layers.Insert(0, new SceneSortingLayer
                {
                    Id = SceneSortingLayer.DefaultId,
                    Name = "Default",
                    Order = 0
                });
            }

            layers.Sort(CompareSortingLayers);
        }

        /// <summary>Compares sorting layers by order, then id.</summary>
        public static int CompareSortingLayers(SceneSortingLayer left, SceneSortingLayer right)
        {
            if (ReferenceEquals(left, right))
            {
                return 0;
            }

            if (left == null)
            {
                return -1;
            }

            if (right == null)
            {
                return 1;
            }

            int order = left.Order.CompareTo(right.Order);
            return order != 0 ? order : left.Id.CompareTo(right.Id);
        }

        /// <summary>Returns the next free positive sorting layer identifier.</summary>
        public static int NextId(List<SceneSortingLayer> layers)
        {
            int max = 0;
            if (layers != null)
            {
                for (int i = 0; i < layers.Count; i++)
                {
                    if (layers[i] != null && layers[i].Id > max)
                    {
                        max = layers[i].Id;
                    }
                }
            }

            return max + 1;
        }
    }
}
