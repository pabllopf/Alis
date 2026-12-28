using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>A bone in a 2D skeleton hierarchy.</summary>
    public sealed class SceneBone
    {
        /// <summary>Gets or sets the stable bone identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the display name.</summary>
        public string Name { get; set; } = "Bone";

        /// <summary>Gets or sets the parent bone identifier, or zero for a root bone.</summary>
        public int ParentId { get; set; }

        /// <summary>Gets or sets the local position relative to the parent.</summary>
        public Vector2F LocalPosition { get; set; }

        /// <summary>Gets or sets the local rotation in degrees.</summary>
        public float LocalRotation { get; set; }

        /// <summary>Gets or sets the local scale.</summary>
        public Vector2F LocalScale { get; set; } = new Vector2F(1f, 1f);

        /// <summary>Gets or sets the bone length along local +X.</summary>
        public float Length { get; set; } = 20f;

        /// <summary>Creates a deep copy of the bone.</summary>
        public SceneBone Clone() => new SceneBone
        {
            Id = Id, Name = Name, ParentId = ParentId, LocalPosition = LocalPosition,
            LocalRotation = LocalRotation, LocalScale = LocalScale, Length = Length
        };
    }

    /// <summary>World-space pose of one bone.</summary>
    public struct SceneBonePose
    {
        /// <summary>Initializes a world pose.</summary>
        public SceneBonePose(Vector2F position, float rotation, Vector2F scale)
        {
            Position = position;
            Rotation = rotation;
            Scale = scale;
        }

        /// <summary>Gets or sets the world position.</summary>
        public Vector2F Position { get; set; }

        /// <summary>Gets or sets the world rotation in degrees.</summary>
        public float Rotation { get; set; }

        /// <summary>Gets or sets the world scale.</summary>
        public Vector2F Scale { get; set; }

        /// <summary>Returns the tip position along local +X at the given length.</summary>
        public Vector2F GetTip(float length)
        {
            Vector2F direction = SceneGeometry.RotateVector(new Vector2F(length, 0f), Rotation);
            return new Vector2F(Position.X + direction.X * Scale.X, Position.Y + direction.Y * Scale.Y);
        }
    }

    /// <summary>Mutable world pose map for a skeleton, evaluated from local FK transforms.</summary>
    public sealed class SceneSkeletonPose
    {
        /// <summary>
        /// The scene bone pose
        /// </summary>
        private readonly Dictionary<int, SceneBonePose> _poses = new Dictionary<int, SceneBonePose>();

        /// <summary>Gets the number of posed bones.</summary>
        public int Count => _poses.Count;

        /// <summary>Gets or sets the world pose of a bone.</summary>
        public SceneBonePose this[int boneId]
        {
            get => _poses[boneId];
            set => _poses[boneId] = value;
        }

        /// <summary>Tries to get a bone world pose.</summary>
        public bool TryGetPose(int boneId, out SceneBonePose pose) => _poses.TryGetValue(boneId, out pose);

        /// <summary>Returns whether the pose contains a bone.</summary>
        public bool Contains(int boneId) => _poses.ContainsKey(boneId);

        /// <summary>Sets a bone world pose.</summary>
        public void Set(int boneId, Vector2F position, float rotation, Vector2F scale) =>
            _poses[boneId] = new SceneBonePose(position, rotation, scale);

        /// <summary>Evaluates forward kinematics from all bone local transforms.</summary>
        public static SceneSkeletonPose EvaluateFk(SceneSkeleton skeleton)
        {
            if (skeleton == null)
            {
                throw new ArgumentNullException(nameof(skeleton));
            }

            SceneSkeletonPose pose = new SceneSkeletonPose();
            HashSet<int> visiting = new HashSet<int>();
            HashSet<int> done = new HashSet<int>();
            for (int i = 0; i < skeleton.Bones.Count; i++)
            {
                EvaluateBone(skeleton, skeleton.Bones[i].Id, pose, visiting, done);
            }

            return pose;
        }

        /// <summary>
        /// Evaluates the bone using the specified skeleton
        /// </summary>
        /// <param name="skeleton">The skeleton</param>
        /// <param name="boneId">The bone id</param>
        /// <param name="pose">The pose</param>
        /// <param name="visiting">The visiting</param>
        /// <param name="done">The done</param>
        /// <returns>The result</returns>
        private static SceneBonePose EvaluateBone(SceneSkeleton skeleton, int boneId, SceneSkeletonPose pose,
            HashSet<int> visiting, HashSet<int> done)
        {
            if (pose.TryGetPose(boneId, out SceneBonePose existing) && done.Contains(boneId))
            {
                return existing;
            }

            SceneBone bone = skeleton.FindBone(boneId);
            if (bone == null)
            {
                return default;
            }

            if (!visiting.Add(boneId))
            {
                // Cycle guard: return identity pose without recursing forever.
                return new SceneBonePose(default, 0f, new Vector2F(1f, 1f));
            }

            SceneBonePose result;
            if (bone.ParentId == 0 || skeleton.FindBone(bone.ParentId) == null)
            {
                result = new SceneBonePose(bone.LocalPosition, bone.LocalRotation, bone.LocalScale);
            }
            else
            {
                SceneBonePose parent = EvaluateBone(skeleton, bone.ParentId, pose, visiting, done);
                Vector2F scaled = new Vector2F(bone.LocalPosition.X * parent.Scale.X, bone.LocalPosition.Y * parent.Scale.Y);
                Vector2F rotated = SceneGeometry.RotateVector(scaled, parent.Rotation);
                result = new SceneBonePose(
                    new Vector2F(parent.Position.X + rotated.X, parent.Position.Y + rotated.Y),
                    parent.Rotation + bone.LocalRotation,
                    new Vector2F(parent.Scale.X * bone.LocalScale.X, parent.Scale.Y * bone.LocalScale.Y));
            }

            visiting.Remove(boneId);
            done.Add(boneId);
            pose[boneId] = result;
            return result;
        }
    }

    /// <summary>A skeleton asset with hierarchy validation, bind pose and cutout slot metadata.</summary>
    public sealed class SceneSkeleton
    {
        /// <summary>
        /// The scene bone
        /// </summary>
        private readonly Dictionary<int, SceneBone> _byId = new Dictionary<int, SceneBone>();
        /// <summary>
        /// The scene bone
        /// </summary>
        private readonly Dictionary<int, SceneBone> _bindLocalPose = new Dictionary<int, SceneBone>();

        /// <summary>Gets or sets the skeleton name.</summary>
        public string Name { get; set; } = "Skeleton";

        /// <summary>Gets the bones in declaration order.</summary>
        public List<SceneBone> Bones { get; } = new List<SceneBone>();

        /// <summary>Gets the cutout slots in draw order.</summary>
        public List<SceneSkeletonSlot> Slots { get; } = new List<SceneSkeletonSlot>();

        /// <summary>Gets whether a bind pose was captured.</summary>
        public bool HasBindPose => _bindLocalPose.Count > 0;

        /// <summary>Gets a copy of a captured bind-pose bone, or false when none exists.</summary>
        public bool TryGetBindPoseBone(int boneId, out SceneBone bone)
        {
            if (_bindLocalPose.TryGetValue(boneId, out SceneBone bind))
            {
                bone = bind.Clone();
                return true;
            }

            bone = null;
            return false;
        }

        /// <summary>Adds a bone if its id is unique and parent exists without cycles.</summary>
        public bool TryAddBone(SceneBone bone, out string error)
        {
            error = string.Empty;
            if (bone == null || bone.Id <= 0)
            {
                error = "Bone requires a positive id.";
                return false;
            }

            if (_byId.ContainsKey(bone.Id))
            {
                error = "Duplicate bone id " + bone.Id + ".";
                return false;
            }

            if (bone.ParentId == bone.Id)
            {
                error = "Bone " + bone.Id + " cannot parent itself.";
                return false;
            }

            if (bone.ParentId != 0 && !_byId.ContainsKey(bone.ParentId))
            {
                error = "Parent bone " + bone.ParentId + " does not exist for bone " + bone.Id + ".";
                return false;
            }

            if (bone.LocalScale.X == 0f || bone.LocalScale.Y == 0f || float.IsNaN(bone.LocalScale.X) ||
                float.IsNaN(bone.LocalScale.Y))
            {
                error = "Bone " + bone.Id + " has invalid scale.";
                return false;
            }

            if (float.IsNaN(bone.LocalRotation) || float.IsNaN(bone.LocalPosition.X) ||
                float.IsNaN(bone.LocalPosition.Y))
            {
                error = "Bone " + bone.Id + " has invalid local transform.";
                return false;
            }

            SceneBone copy = bone.Clone();
            Bones.Add(copy);
            _byId[copy.Id] = copy;
            return true;
        }

        /// <summary>Reparents a bone while rejecting cycles.</summary>
        public bool TrySetParent(int boneId, int parentId, out string error)
        {
            error = string.Empty;
            if (!_byId.TryGetValue(boneId, out SceneBone bone))
            {
                error = "Bone not found: " + boneId;
                return false;
            }

            if (parentId == boneId)
            {
                error = "Bone cannot parent itself.";
                return false;
            }

            if (parentId != 0)
            {
                if (!_byId.ContainsKey(parentId))
                {
                    error = "Parent bone not found: " + parentId;
                    return false;
                }

                int cursor = parentId;
                int guard = 0;
                while (cursor != 0 && guard++ < Bones.Count + 1)
                {
                    if (cursor == boneId)
                    {
                        error = "Parenting bone " + boneId + " to " + parentId + " would create a cycle.";
                        return false;
                    }

                    cursor = _byId.TryGetValue(cursor, out SceneBone parent) ? parent.ParentId : 0;
                }
            }

            bone.ParentId = parentId;
            return true;
        }

        /// <summary>Finds a bone by id or null.</summary>
        public SceneBone FindBone(int id) => _byId.TryGetValue(id, out SceneBone bone) ? bone : null;

        /// <summary>Removes a bone and clears references; reports orphaned children.</summary>
        public bool RemoveBone(int id, List<string> diagnostics = null)
        {
            if (!_byId.TryGetValue(id, out SceneBone bone))
            {
                return false;
            }

            for (int i = 0; i < Bones.Count; i++)
            {
                if (Bones[i].ParentId == id)
                {
                    Bones[i].ParentId = 0;
                    diagnostics?.Add("Bone " + Bones[i].Id + " reparented to root after removing parent " + id + ".");
                }
            }

            Bones.Remove(bone);
            _byId.Remove(id);
            _bindLocalPose.Remove(id);
            return true;
        }

        /// <summary>Captures the current local transforms as the bind/rest pose.</summary>
        public void CaptureBindPose()
        {
            _bindLocalPose.Clear();
            for (int i = 0; i < Bones.Count; i++)
            {
                _bindLocalPose[Bones[i].Id] = Bones[i].Clone();
            }
        }

        /// <summary>Restores every bone's local transform from the captured bind pose.</summary>
        public void ApplyBindPose()
        {
            for (int i = 0; i < Bones.Count; i++)
            {
                if (_bindLocalPose.TryGetValue(Bones[i].Id, out SceneBone bind))
                {
                    Bones[i].LocalPosition = bind.LocalPosition;
                    Bones[i].LocalRotation = bind.LocalRotation;
                    Bones[i].LocalScale = bind.LocalScale;
                }
            }
        }

        /// <summary>Creates a deep copy including bind pose and slots.</summary>
        public SceneSkeleton Clone()
        {
            SceneSkeleton clone = new SceneSkeleton { Name = Name };
            for (int i = 0; i < Bones.Count; i++)
            {
                clone.TryAddBone(Bones[i], out _);
            }

            if (HasBindPose)
            {
                for (int i = 0; i < clone.Bones.Count; i++)
                {
                    SceneBone bind = _bindLocalPose[clone.Bones[i].Id];
                    clone._bindLocalPose[clone.Bones[i].Id] = bind.Clone();
                }
            }

            for (int i = 0; i < Slots.Count; i++)
            {
                clone.Slots.Add(Slots[i].Clone());
            }

            return clone;
        }
    }

    /// <summary>A cutout slot/attachment entry ordered for rendering.</summary>
    public sealed class SceneSkeletonSlot
    {
        /// <summary>Gets or sets the stable slot name.</summary>
        public string Name { get; set; } = "Slot";

        /// <summary>Gets or sets the current attachment name.</summary>
        public string Attachment { get; set; } = string.Empty;

        /// <summary>Gets or sets the draw order (higher draws later).</summary>
        public int Order { get; set; }

        /// <summary>Gets or sets whether the slot is visible.</summary>
        public bool Visible { get; set; } = true;

        /// <summary>Creates a copy of the slot.</summary>
        public SceneSkeletonSlot Clone() => new SceneSkeletonSlot
        {
            Name = Name, Attachment = Attachment, Order = Order, Visible = Visible
        };
    }

    /// <summary>Result of a bounded two-bone IK solve.</summary>
    public sealed class SceneTwoBoneIkResult
    {
        /// <summary>Gets whether the target was reachable without clamping.</summary>
        public bool Reached { get; internal set; }

        /// <summary>Gets whether the target distance exceeded the chain limits.</summary>
        public bool Clamped { get; internal set; }

        /// <summary>Gets the final end-effector world position.</summary>
        public Vector2F EndPosition { get; internal set; }

        /// <summary>Gets the upper bone world rotation in degrees.</summary>
        public float UpperWorldRotation { get; internal set; }

        /// <summary>Gets the lower bone world rotation in degrees.</summary>
        public float LowerWorldRotation { get; internal set; }

        /// <summary>Gets the remaining distance from the end effector to the target.</summary>
        public float Error { get; internal set; }

        /// <summary>Gets whether all outputs are finite.</summary>
        public bool IsFinite =>
            !float.IsNaN(EndPosition.X) && !float.IsNaN(EndPosition.Y) &&
            !float.IsNaN(UpperWorldRotation) && !float.IsNaN(LowerWorldRotation) && !float.IsNaN(Error) &&
            !float.IsInfinity(EndPosition.X) && !float.IsInfinity(EndPosition.Y) &&
            !float.IsInfinity(UpperWorldRotation) && !float.IsInfinity(LowerWorldRotation) && !float.IsInfinity(Error);
    }

    /// <summary>Deterministic FK/IK solver operating on skeleton poses.</summary>
    public static class SceneSkeletonSolver
    {
        /// <summary>
        ///     Solves a two-bone chain using law-of-cosines, clamping unreachable targets and optionally writing the
        ///     solved world rotations/positions back to the pose.
        /// </summary>
        public static SceneTwoBoneIkResult SolveTwoBoneIk(SceneSkeleton skeleton, SceneSkeletonPose pose,
            int upperBoneId, int lowerBoneId, Vector2F target, float bendSign = 1f, bool applyToPose = false)
        {
            SceneTwoBoneIkResult result = new SceneTwoBoneIkResult();
            if (skeleton == null || pose == null ||
                !pose.TryGetPose(upperBoneId, out SceneBonePose upperPose) ||
                !pose.TryGetPose(lowerBoneId, out SceneBonePose lowerPose))
            {
                result.Error = float.NaN;
                return result;
            }

            SceneBone upperBone = skeleton.FindBone(upperBoneId);
            SceneBone lowerBone = skeleton.FindBone(lowerBoneId);
            if (upperBone == null || lowerBone == null)
            {
                result.Error = float.NaN;
                return result;
            }

            Vector2F root = upperPose.Position;
            float l1 = EngineMathF.Abs(upperBone.Length * upperPose.Scale.X);
            float l2 = EngineMathF.Abs(lowerBone.Length * lowerPose.Scale.X);
            if (l1 <= 0.0001f || l2 <= 0.0001f)
            {
                result.EndPosition = pose[lowerBoneId].Position;
                result.Error = Distance(result.EndPosition, target);
                return result;
            }

            float dx = target.X - root.X;
            float dy = target.Y - root.Y;
            float requestedDistance = EngineMathF.Sqrt(dx * dx + dy * dy);
            float minDistance = EngineMathF.Abs(l1 - l2) + 0.0001f;
            float maxDistance = l1 + l2 - 0.0001f;
            float distance = requestedDistance;
            if (distance < minDistance)
            {
                distance = minDistance;
                result.Clamped = true;
            }
            else if (distance > maxDistance)
            {
                distance = maxDistance;
                result.Clamped = true;
            }

            if (distance <= 0.0001f)
            {
                distance = minDistance;
                result.Clamped = true;
            }

            float baseAngle = requestedDistance > 0.0001f
                ? EngineMathF.Atan2(dy, dx) * (180f / EngineMathF.PI)
                : 0f;
            float cosine = (l1 * l1 + distance * distance - l2 * l2) / (2f * l1 * distance);
            cosine = EngineMath.Clamp(cosine, -1f, 1f);
            float angleOffset = EngineMathF.Acos(cosine) * (180f / EngineMathF.PI);
            float sign = bendSign < 0f ? -1f : 1f;
            float upperRotation = baseAngle + sign * angleOffset;
            Vector2F upperDirection = SceneGeometry.RotateVector(new Vector2F(l1, 0f), upperRotation);
            Vector2F mid = new Vector2F(root.X + upperDirection.X, root.Y + upperDirection.Y);
            float lowerRotation = requestedDistance > 0.0001f
                ? EngineMathF.Atan2(dy - upperDirection.Y, dx - upperDirection.X) * (180f / EngineMathF.PI)
                : upperRotation;
            Vector2F lowerDirection = SceneGeometry.RotateVector(new Vector2F(l2, 0f), lowerRotation);
            Vector2F end = new Vector2F(mid.X + lowerDirection.X, mid.Y + lowerDirection.Y);

            result.EndPosition = end;
            result.UpperWorldRotation = upperRotation;
            result.LowerWorldRotation = lowerRotation;
            result.Error = Distance(end, target);
            result.Reached = !result.Clamped;

            if (applyToPose)
            {
                pose.Set(upperBoneId, root, upperRotation, upperPose.Scale);
                pose.Set(lowerBoneId, mid, lowerRotation, lowerPose.Scale);
            }

            return result;
        }

        /// <summary>
        /// Distances the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        private static float Distance(Vector2F a, Vector2F b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return EngineMathF.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>A bone influence on a skin vertex.</summary>
    public readonly struct SceneSkinWeight
    {
        /// <summary>Initializes a weight entry.</summary>
        public SceneSkinWeight(int boneId, float weight)
        {
            BoneId = boneId;
            Weight = weight;
        }

        /// <summary>Gets the bone identifier.</summary>
        public int BoneId { get; }

        /// <summary>Gets the unnormalized weight.</summary>
        public float Weight { get; }
    }

    /// <summary>A bind-pose vertex with bone weights.</summary>
    public sealed class SceneSkinVertex
    {
        /// <summary>Gets or sets the vertex position in bind pose.</summary>
        public Vector2F BindPosition { get; set; }

        /// <summary>Gets the bone weights.</summary>
        public List<SceneSkinWeight> Weights { get; } = new List<SceneSkinWeight>();

        /// <summary>Creates a copy of the vertex.</summary>
        public SceneSkinVertex Clone()
        {
            SceneSkinVertex clone = new SceneSkinVertex { BindPosition = BindPosition };
            clone.Weights.AddRange(Weights);
            return clone;
        }
    }

    /// <summary>CPU linear-blend skinning mesh with weight normalization, limits and diagnostics.</summary>
    public sealed class SceneSkinMesh
    {
        /// <summary>
        /// The skeleton
        /// </summary>
        private readonly SceneSkeleton _skeleton;
        /// <summary>
        /// The bind pose
        /// </summary>
        private readonly SceneSkeletonPose _bindPose;

        /// <summary>Initializes a skin mesh bound to the skeleton's captured bind pose.</summary>
        public SceneSkinMesh(SceneSkeleton skeleton)
        {
            _skeleton = skeleton ?? throw new ArgumentNullException(nameof(skeleton));
            if (!skeleton.HasBindPose)
            {
                skeleton.CaptureBindPose();
            }

            _bindPose = SceneSkeletonPose.EvaluateFk(skeleton);
        }

        /// <summary>Gets the skeleton binding.</summary>
        public SceneSkeleton Skeleton => _skeleton;

        /// <summary>Gets the skinned vertices.</summary>
        public List<SceneSkinVertex> Vertices { get; } = new List<SceneSkinVertex>();

        /// <summary>Gets or sets the maximum influences considered during skinning.</summary>
        public int MaxInfluences { get; set; } = 4;

        /// <summary>Deforms vertices from bind pose into the supplied pose using normalized linear blend skinning.</summary>
        public List<Vector2F> Skin(SceneSkeletonPose pose, List<string> diagnostics = null)
        {
            if (pose == null)
            {
                throw new ArgumentNullException(nameof(pose));
            }

            int maxInfluences = EngineMath.Max(1, MaxInfluences);
            List<Vector2F> deformed = new List<Vector2F>(Vertices.Count);
            for (int v = 0; v < Vertices.Count; v++)
            {
                SceneSkinVertex vertex = Vertices[v];
                List<SceneSkinWeight> valid = new List<SceneSkinWeight>();
                for (int w = 0; w < vertex.Weights.Count; w++)
                {
                    SceneSkinWeight weight = vertex.Weights[w];
                    if (!IsFinite(weight.Weight) || weight.Weight <= 0.000001f)
                    {
                        continue;
                    }

                    if (!pose.Contains(weight.BoneId) || !_bindPose.Contains(weight.BoneId))
                    {
                        diagnostics?.Add("Skin vertex " + v + " references missing bone " + weight.BoneId + "; weight ignored.");
                        continue;
                    }

                    valid.Add(weight);
                }

                if (valid.Count == 0)
                {
                    diagnostics?.Add("Skin vertex " + v + " has no valid weights; bind pose fallback used.");
                    deformed.Add(vertex.BindPosition);
                    continue;
                }

                valid.Sort((a, b) => b.Weight.CompareTo(a.Weight));
                if (valid.Count > maxInfluences)
                {
                    valid.RemoveRange(maxInfluences, valid.Count - maxInfluences);
                }

                float total = 0f;
                for (int w = 0; w < valid.Count; w++)
                {
                    total += valid[w].Weight;
                }

                float x = 0f;
                float y = 0f;
                for (int w = 0; w < valid.Count; w++)
                {
                    SceneSkinWeight weight = valid[w];
                    float normalized = weight.Weight / total;
                    SceneBonePose bind = _bindPose[weight.BoneId];
                    SceneBonePose current = pose[weight.BoneId];
                    Vector2F relative = new Vector2F(
                        vertex.BindPosition.X - bind.Position.X,
                        vertex.BindPosition.Y - bind.Position.Y);
                    Vector2F local = SceneGeometry.RotateVector(relative, -bind.Rotation);
                    float scaleX = EngineMathF.Abs(bind.Scale.X) < 0.0001f ? 1f : bind.Scale.X;
                    float scaleY = EngineMathF.Abs(bind.Scale.Y) < 0.0001f ? 1f : bind.Scale.Y;
                    local = new Vector2F(local.X / scaleX * current.Scale.X, local.Y / scaleY * current.Scale.Y);
                    Vector2F transformed = SceneGeometry.RotateVector(local, current.Rotation);
                    x += (current.Position.X + transformed.X) * normalized;
                    y += (current.Position.Y + transformed.Y) * normalized;
                }

                deformed.Add(new Vector2F(x, y));
            }

            return deformed;
        }

        /// <summary>
        /// Ises the finite using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The bool</returns>
        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
