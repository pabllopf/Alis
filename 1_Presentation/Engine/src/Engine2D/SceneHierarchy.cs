// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SceneHierarchy.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Resolved world-space transform and inherited state of a scene object.
    /// </summary>
    public readonly struct SceneWorldTransform
    {
        /// <summary>
        ///     Initializes a resolved world transform.
        /// </summary>
        public SceneWorldTransform(Vector2F position, float rotation, Vector2F scale, bool active, bool visible)
        {
            Position = position;
            Rotation = rotation;
            Scale = scale;
            Active = active;
            Visible = visible;
        }

        /// <summary>Gets the world position.</summary>
        public Vector2F Position { get; }

        /// <summary>Gets the world rotation in degrees.</summary>
        public float Rotation { get; }

        /// <summary>Gets the composed world scale.</summary>
        public Vector2F Scale { get; }

        /// <summary>Gets whether this object and every ancestor are active.</summary>
        public bool Active { get; }

        /// <summary>Gets whether this object and every ancestor are visible.</summary>
        public bool Visible { get; }

        /// <summary>Gets the identity world transform.</summary>
        public static SceneWorldTransform Identity =>
            new SceneWorldTransform(Vector2F.Zero, 0f, new Vector2F(1f, 1f), true, true);

        /// <summary>Transforms a local point into world space using this transform.</summary>
        public Vector2F TransformPoint(Vector2F local)
        {
            Vector2F scaled = new Vector2F(local.X * Scale.X, local.Y * Scale.Y);
            Vector2F rotated = SceneGeometry.RotateVector(scaled, Rotation);
            return new Vector2F(Position.X + rotated.X, Position.Y + rotated.Y);
        }

        /// <summary>Transforms a world point into local space using the inverse of this transform.</summary>
        public Vector2F InverseTransformPoint(Vector2F world)
        {
            Vector2F delta = new Vector2F(world.X - Position.X, world.Y - Position.Y);
            Vector2F unrotated = SceneGeometry.RotateVector(delta, -Rotation);
            float scaleX = MathF.Abs(Scale.X) < 0.0001f ? 0.0001f : Scale.X;
            float scaleY = MathF.Abs(Scale.Y) < 0.0001f ? 0.0001f : Scale.Y;
            return new Vector2F(unrotated.X / scaleX, unrotated.Y / scaleY);
        }
    }

    /// <summary>
    ///     Unity-style parent/child hierarchy helpers for scene objects. SceneObject Position,
    ///     Rotation and Scale hold local transforms; world transforms compose through the parent chain.
    /// </summary>
    public static class SceneHierarchy
    {
        /// <summary>Maximum ancestor depth traversed to guard against corrupt cyclic data.</summary>
        private const int MaxDepth = 128;

        /// <summary>Gets the parent object of the supplied object, or null when it is a root.</summary>
        public static SceneObject GetParent(SceneDocument scene, SceneObject sceneObject)
        {
            if (scene == null || sceneObject == null || sceneObject.ParentId <= 0)
            {
                return null;
            }

            SceneObject parent = scene.FindObject(sceneObject.ParentId);
            return parent == null || parent.Id == sceneObject.Id ? null : parent;
        }

        /// <summary>Resolves local transforms, active and visible states through the parent chain.</summary>
        public static SceneWorldTransform Resolve(SceneDocument scene, SceneObject sceneObject)
        {
            if (sceneObject == null)
            {
                return new SceneWorldTransform(Vector2F.Zero, 0f, new Vector2F(1f, 1f), false, false);
            }

            if (scene == null || sceneObject.ParentId <= 0)
            {
                return LocalTransform(sceneObject);
            }

            HashSet<int> visiting = new HashSet<int>();
            return ResolveInternal(scene, sceneObject, visiting, 0);
        }

        /// <summary>Gets the resolved world position.</summary>
        public static Vector2F GetWorldPosition(SceneDocument scene, SceneObject sceneObject) =>
            Resolve(scene, sceneObject).Position;

        /// <summary>Gets the resolved world rotation in degrees.</summary>
        public static float GetWorldRotation(SceneDocument scene, SceneObject sceneObject) =>
            Resolve(scene, sceneObject).Rotation;

        /// <summary>Gets the resolved world scale.</summary>
        public static Vector2F GetWorldScale(SceneDocument scene, SceneObject sceneObject) =>
            Resolve(scene, sceneObject).Scale;

        /// <summary>Returns whether the object and every ancestor are active.</summary>
        public static bool IsActiveInHierarchy(SceneDocument scene, SceneObject sceneObject) =>
            sceneObject != null && Resolve(scene, sceneObject).Active;

        /// <summary>Returns whether the object and every ancestor are visible.</summary>
        public static bool IsVisibleInHierarchy(SceneDocument scene, SceneObject sceneObject) =>
            sceneObject != null && Resolve(scene, sceneObject).Visible;

        /// <summary>Returns whether the candidate has the supplied ancestor somewhere above it.</summary>
        public static bool HasAncestor(SceneDocument scene, SceneObject candidate, int ancestorId)
        {
            if (scene == null || candidate == null || ancestorId <= 0)
            {
                return false;
            }

            HashSet<int> visited = new HashSet<int>();
            int currentId = candidate.ParentId;
            while (currentId > 0 && visited.Add(currentId))
            {
                if (currentId == ancestorId)
                {
                    return true;
                }

                SceneObject parent = scene.FindObject(currentId);
                if (parent == null)
                {
                    break;
                }

                currentId = parent.ParentId;
            }

            return false;
        }

        /// <summary>Returns whether the child can be parented under the supplied parent without cycles.</summary>
        public static bool CanSetParent(SceneDocument scene, SceneObject child, SceneObject parent)
        {
            if (scene == null || child == null || scene.FindObject(child.Id) == null)
            {
                return false;
            }

            if (parent == null)
            {
                return true;
            }

            if (parent.Id == child.Id || scene.FindObject(parent.Id) == null)
            {
                return false;
            }

            return !HasAncestor(scene, parent, child.Id);
        }

        /// <summary>Returns root objects in deterministic Order/Id order.</summary>
        public static List<SceneObject> GetRoots(SceneDocument scene)
        {
            List<SceneObject> result = new List<SceneObject>();
            if (scene == null)
            {
                return result;
            }

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                SceneObject candidate = scene.Objects[i];
                if (candidate != null && GetParent(scene, candidate) == null)
                {
                    result.Add(candidate);
                }
            }

            SortHierarchyOrder(result);
            return result;
        }

        /// <summary>Returns direct children of the supplied parent identifier in Order/Id order.</summary>
        public static List<SceneObject> GetChildren(SceneDocument scene, int parentId)
        {
            List<SceneObject> result = new List<SceneObject>();
            if (scene == null || parentId <= 0)
            {
                return result;
            }

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                SceneObject candidate = scene.Objects[i];
                if (candidate != null && candidate.ParentId == parentId && candidate.Id != parentId)
                {
                    result.Add(candidate);
                }
            }

            SortHierarchyOrder(result);
            return result;
        }

        /// <summary>Collects the root object and every descendant in hierarchy order.</summary>
        public static List<SceneObject> CollectSubtree(SceneDocument scene, SceneObject root, bool includeRoot)
        {
            List<SceneObject> result = new List<SceneObject>();
            if (scene == null || root == null)
            {
                return result;
            }

            HashSet<int> visited = new HashSet<int>();
            CollectSubtreeInternal(scene, root, includeRoot, visited, result);
            return result;
        }

        /// <summary>Collects every descendant of the supplied root object.</summary>
        public static List<SceneObject> GetDescendants(SceneDocument scene, SceneObject root) =>
            CollectSubtree(scene, root, false);

        /// <summary>Gets the local point transformed into world space for the supplied object.</summary>
        public static Vector2F LocalToWorld(SceneDocument scene, SceneObject sceneObject, Vector2F local) =>
            Resolve(scene, sceneObject).TransformPoint(local);

        /// <summary>Gets the world point transformed into local space for the supplied object.</summary>
        public static Vector2F WorldToLocal(SceneDocument scene, SceneObject sceneObject, Vector2F world) =>
            Resolve(scene, sceneObject).InverseTransformPoint(world);

        /// <summary>Converts a world-space delta into the local delta for the supplied object.</summary>
        public static Vector2F WorldDeltaToLocalDelta(SceneDocument scene, SceneObject sceneObject, Vector2F delta)
        {
            if (scene == null || sceneObject == null || sceneObject.ParentId <= 0)
            {
                return delta;
            }

            SceneObject parent = GetParent(scene, sceneObject);
            if (parent == null)
            {
                return delta;
            }

            SceneWorldTransform parentTransform = Resolve(scene, parent);
            Vector2F unrotated = SceneGeometry.RotateVector(delta, -parentTransform.Rotation);
            float scaleX = MathF.Abs(parentTransform.Scale.X) < 0.0001f ? 0.0001f : parentTransform.Scale.X;
            float scaleY = MathF.Abs(parentTransform.Scale.Y) < 0.0001f ? 0.0001f : parentTransform.Scale.Y;
            return new Vector2F(unrotated.X / scaleX, unrotated.Y / scaleY);
        }

        /// <summary>Sets the local transform from a target world transform, preserving hierarchy composition.</summary>
        public static void SetWorldTransform(SceneDocument scene, SceneObject sceneObject, Vector2F worldPosition,
            float worldRotation, Vector2F worldScale)
        {
            if (sceneObject == null)
            {
                return;
            }

            SceneObject parent = GetParent(scene, sceneObject);
            if (parent == null)
            {
                sceneObject.Position = worldPosition;
                sceneObject.Rotation = worldRotation;
                sceneObject.Scale = worldScale;
                return;
            }

            SceneWorldTransform parentTransform = Resolve(scene, parent);
            sceneObject.Position = parentTransform.InverseTransformPoint(worldPosition);
            sceneObject.Rotation = worldRotation - parentTransform.Rotation;
            float scaleX = MathF.Abs(parentTransform.Scale.X) < 0.0001f ? 0.0001f : parentTransform.Scale.X;
            float scaleY = MathF.Abs(parentTransform.Scale.Y) < 0.0001f ? 0.0001f : parentTransform.Scale.Y;
            sceneObject.Scale = new Vector2F(worldScale.X / scaleX, worldScale.Y / scaleY);
        }

        /// <summary>Reparents an object while optionally preserving its world transform.</summary>
        public static bool SetParent(SceneDocument scene, SceneObject child, SceneObject parent, bool keepWorldTransform)
        {
            if (!CanSetParent(scene, child, parent))
            {
                return false;
            }

            int nextParentId = parent != null ? parent.Id : 0;
            if (child.ParentId == nextParentId)
            {
                return false;
            }

            SceneWorldTransform world = keepWorldTransform ? Resolve(scene, child) : default;
            child.ParentId = nextParentId;
            if (keepWorldTransform)
            {
                if (parent == null)
                {
                    child.Position = world.Position;
                    child.Rotation = world.Rotation;
                    child.Scale = world.Scale;
                }
                else
                {
                    SceneWorldTransform parentTransform = Resolve(scene, parent);
                    child.Position = parentTransform.InverseTransformPoint(world.Position);
                    child.Rotation = world.Rotation - parentTransform.Rotation;
                    child.Scale = new Vector2F(
                        MathF.Abs(parentTransform.Scale.X) < 0.0001f
                            ? world.Scale.X
                            : world.Scale.X / parentTransform.Scale.X,
                        MathF.Abs(parentTransform.Scale.Y) < 0.0001f
                            ? world.Scale.Y
                            : world.Scale.Y / parentTransform.Scale.Y);
                }
            }

            return true;
        }

        /// <summary>Clears missing, self-referencing and cyclic parent links.</summary>
        public static void NormalizeParents(SceneDocument scene)
        {
            if (scene == null)
            {
                return;
            }

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                SceneObject candidate = scene.Objects[i];
                if (candidate == null)
                {
                    continue;
                }

                if (candidate.ParentId <= 0)
                {
                    candidate.ParentId = 0;
                    continue;
                }

                SceneObject parent = scene.FindObject(candidate.ParentId);
                if (parent == null || parent.Id == candidate.Id || FormsCycle(scene, candidate))
                {
                    candidate.ParentId = 0;
                }
            }
        }

        /// <summary>Resolves local transforms into world space with a cycle guard.</summary>
        private static SceneWorldTransform ResolveInternal(SceneDocument scene, SceneObject sceneObject,
            HashSet<int> visiting, int depth)
        {
            if (sceneObject == null || depth > MaxDepth)
            {
                return SceneWorldTransform.Identity;
            }

            if (scene == null || sceneObject.ParentId <= 0)
            {
                return LocalTransform(sceneObject);
            }

            if (!visiting.Add(sceneObject.Id))
            {
                return LocalTransform(sceneObject);
            }

            SceneObject parent = scene.FindObject(sceneObject.ParentId);
            if (parent == null || parent.Id == sceneObject.Id)
            {
                visiting.Remove(sceneObject.Id);
                return LocalTransform(sceneObject);
            }

            SceneWorldTransform parentWorld = ResolveInternal(scene, parent, visiting, depth + 1);
            visiting.Remove(sceneObject.Id);

            Vector2F scaled = new Vector2F(
                sceneObject.Position.X * parentWorld.Scale.X,
                sceneObject.Position.Y * parentWorld.Scale.Y);
            Vector2F rotated = SceneGeometry.RotateVector(scaled, parentWorld.Rotation);
            return new SceneWorldTransform(
                new Vector2F(parentWorld.Position.X + rotated.X, parentWorld.Position.Y + rotated.Y),
                parentWorld.Rotation + sceneObject.Rotation,
                new Vector2F(parentWorld.Scale.X * sceneObject.Scale.X, parentWorld.Scale.Y * sceneObject.Scale.Y),
                parentWorld.Active && sceneObject.Active,
                parentWorld.Visible && sceneObject.Visible);
        }

        /// <summary>Returns the local transform as a world transform for roots.</summary>
        private static SceneWorldTransform LocalTransform(SceneObject sceneObject)
        {
            return new SceneWorldTransform(sceneObject.Position, sceneObject.Rotation, sceneObject.Scale,
                sceneObject.Active, sceneObject.Visible);
        }

        /// <summary>Sorts hierarchy entries by Order then Id.</summary>
        private static void SortHierarchyOrder(List<SceneObject> items)
        {
            items.Sort((a, b) =>
            {
                int order = a.Order.CompareTo(b.Order);
                return order != 0 ? order : a.Id.CompareTo(b.Id);
            });
        }

        /// <summary>Recursive subtree collector using hierarchy order.</summary>
        private static void CollectSubtreeInternal(SceneDocument scene, SceneObject root, bool includeRoot,
            HashSet<int> visited, List<SceneObject> result)
        {
            if (root == null || !visited.Add(root.Id))
            {
                return;
            }

            if (includeRoot)
            {
                result.Add(root);
            }

            List<SceneObject> children = GetChildren(scene, root.Id);
            for (int i = 0; i < children.Count; i++)
            {
                CollectSubtreeInternal(scene, children[i], true, visited, result);
            }
        }

        /// <summary>Returns whether following parent links from the candidate reaches the candidate itself.</summary>
        private static bool FormsCycle(SceneDocument scene, SceneObject candidate)
        {
            HashSet<int> visited = new HashSet<int>();
            visited.Add(candidate.Id);
            int currentId = candidate.ParentId;
            while (currentId > 0)
            {
                if (!visited.Add(currentId))
                {
                    return true;
                }

                SceneObject parent = scene.FindObject(currentId);
                if (parent == null)
                {
                    return false;
                }

                currentId = parent.ParentId;
            }

            return false;
        }
    }
}
