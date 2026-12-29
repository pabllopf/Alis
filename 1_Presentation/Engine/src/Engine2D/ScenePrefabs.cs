using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Kinds of persistent overrides stored in a prefab variant or instance.</summary>
    public enum PrefabOverrideKind
    {
        /// <summary>
        /// The set field prefab override kind
        /// </summary>
        SetField,
        /// <summary>
        /// The remove entity prefab override kind
        /// </summary>
        RemoveEntity,
        /// <summary>
        /// The add entity prefab override kind
        /// </summary>
        AddEntity
    }

    /// <summary>Severity of a prefab resolution diagnostic.</summary>
    public enum PrefabDiagnosticSeverity
    {
        /// <summary>
        /// The info prefab diagnostic severity
        /// </summary>
        Info,
        /// <summary>
        /// The warning prefab diagnostic severity
        /// </summary>
        Warning,
        /// <summary>
        /// The error prefab diagnostic severity
        /// </summary>
        Error
    }

    /// <summary>Kinds of prefab resolution diagnostics.</summary>
    public enum PrefabDiagnosticKind
    {
        /// <summary>
        /// The orphan override prefab diagnostic kind
        /// </summary>
        OrphanOverride,
        /// <summary>
        /// The unknown field prefab diagnostic kind
        /// </summary>
        UnknownField,
        /// <summary>
        /// The invalid field value prefab diagnostic kind
        /// </summary>
        InvalidFieldValue,
        /// <summary>
        /// The removed root prefab diagnostic kind
        /// </summary>
        RemovedRoot,
        /// <summary>
        /// The duplicate entity prefab diagnostic kind
        /// </summary>
        DuplicateEntity,
        /// <summary>
        /// The missing base prefab prefab diagnostic kind
        /// </summary>
        MissingBasePrefab,
        /// <summary>
        /// The cycle detected prefab diagnostic kind
        /// </summary>
        CycleDetected,
        /// <summary>
        /// The invalid prefab prefab diagnostic kind
        /// </summary>
        InvalidPrefab,
        /// <summary>
        /// The missing instance entity prefab diagnostic kind
        /// </summary>
        MissingInstanceEntity
    }

    /// <summary>A single typed, stable-ID override applied when resolving prefabs.</summary>
    public sealed class PrefabOverride
    {
        /// <summary>Gets or sets the override operation kind.</summary>
        public PrefabOverrideKind Kind { get; set; } = PrefabOverrideKind.SetField;

        /// <summary>Gets or sets the target local entity identifier.</summary>
        public int EntityLocalId { get; set; }

        /// <summary>Gets or sets the canonical field name for <see cref="PrefabOverrideKind.SetField" />.</summary>
        public string Field { get; set; } = string.Empty;

        /// <summary>Gets or sets the string/enum payload.</summary>
        public string StringValue { get; set; } = string.Empty;

        /// <summary>Gets or sets the scalar payload.</summary>
        public float FloatValue { get; set; }

        /// <summary>Gets or sets the integer payload.</summary>
        public int IntValue { get; set; }

        /// <summary>Gets or sets the boolean payload.</summary>
        public bool BoolValue { get; set; }

        /// <summary>Gets or sets the two-dimensional vector payload.</summary>
        public Vector2F VectorValue { get; set; }

        /// <summary>Gets or sets the RGBA payload.</summary>
        public Vector4F ColorValue { get; set; }

        /// <summary>Gets or sets the entity payload for add operations.</summary>
        public SceneObject AddedEntity { get; set; }

        /// <summary>Creates a field override with a scalar value.</summary>
        public static PrefabOverride SetFloat(int entityLocalId, string field, float value) =>
            new PrefabOverride { EntityLocalId = entityLocalId, Field = field, FloatValue = value };

        /// <summary>Creates a field override with an integer value.</summary>
        public static PrefabOverride SetInt(int entityLocalId, string field, int value) =>
            new PrefabOverride { EntityLocalId = entityLocalId, Field = field, IntValue = value };

        /// <summary>Creates a field override with a boolean value.</summary>
        public static PrefabOverride SetBool(int entityLocalId, string field, bool value) =>
            new PrefabOverride { EntityLocalId = entityLocalId, Field = field, BoolValue = value };

        /// <summary>Creates a field override with a string or enum value.</summary>
        public static PrefabOverride SetString(int entityLocalId, string field, string value) =>
            new PrefabOverride { EntityLocalId = entityLocalId, Field = field, StringValue = value ?? string.Empty };

        /// <summary>Creates a field override with a vector2 value.</summary>
        public static PrefabOverride SetVector2(int entityLocalId, string field, Vector2F value) =>
            new PrefabOverride { EntityLocalId = entityLocalId, Field = field, VectorValue = value };

        /// <summary>Creates a field override with a color value.</summary>
        public static PrefabOverride SetColor(int entityLocalId, string field, Vector4F value) =>
            new PrefabOverride { EntityLocalId = entityLocalId, Field = field, ColorValue = value };

        /// <summary>Creates an entity removal override.</summary>
        public static PrefabOverride Remove(int entityLocalId) =>
            new PrefabOverride { EntityLocalId = entityLocalId, Kind = PrefabOverrideKind.RemoveEntity };

        /// <summary>Creates an entity addition override.</summary>
        public static PrefabOverride Add(SceneObject entity) =>
            new PrefabOverride
            {
                Kind = PrefabOverrideKind.AddEntity,
                EntityLocalId = entity != null ? entity.Id : 0,
                AddedEntity = entity != null ? entity.Clone() : null
            };

        /// <summary>Creates a deep copy of the override.</summary>
        public PrefabOverride Clone() => new PrefabOverride
        {
            Kind = Kind,
            EntityLocalId = EntityLocalId,
            Field = Field,
            StringValue = StringValue,
            FloatValue = FloatValue,
            IntValue = IntValue,
            BoolValue = BoolValue,
            VectorValue = VectorValue,
            ColorValue = ColorValue,
            AddedEntity = AddedEntity != null ? AddedEntity.Clone() : null
        };

        /// <summary>Returns a stable key used to decide whether an instance overrides a field.</summary>
        public string Key => Kind == PrefabOverrideKind.SetField
            ? EntityLocalId.ToString(CultureInfo.InvariantCulture) + ":" + Field
            : Kind + ":" + EntityLocalId.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>A diagnostic emitted while resolving or reapplying a prefab.</summary>
    public sealed class PrefabDiagnostic
    {
        /// <summary>Gets or sets the diagnostic severity.</summary>
        public PrefabDiagnosticSeverity Severity { get; set; } = PrefabDiagnosticSeverity.Warning;

        /// <summary>Gets or sets the diagnostic kind.</summary>
        public PrefabDiagnosticKind Kind { get; set; }

        /// <summary>Gets or sets the affected prefab or instance identifier.</summary>
        public string PrefabId { get; set; } = string.Empty;

        /// <summary>Gets or sets the affected local entity identifier, or zero.</summary>
        public int EntityLocalId { get; set; }

        /// <summary>Gets or sets the affected field, when applicable.</summary>
        public string Field { get; set; } = string.Empty;

        /// <summary>Gets or sets the human-readable message.</summary>
        public string Message { get; set; } = string.Empty;
    }

    /// <summary>A nested prefab reference with a scoped local root identifier.</summary>
    public sealed class PrefabNesting
    {
        /// <summary>Gets or sets the nested prefab identifier.</summary>
        public string PrefabId { get; set; } = string.Empty;

        /// <summary>Gets or sets the local identifier assigned to the nested root.</summary>
        public int RootLocalId { get; set; }

        /// <summary>Gets or sets the position offset applied to every nested entity.</summary>
        public Vector2F Offset { get; set; }

        /// <summary>Creates a copy of the nesting reference.</summary>
        public PrefabNesting Clone() => new PrefabNesting { PrefabId = PrefabId, RootLocalId = RootLocalId, Offset = Offset };
    }

    /// <summary>A reusable prefab asset or variant backed by a base prefab.</summary>
    public sealed class ScenePrefab
    {
        /// <summary>Gets or sets the stable prefab identifier.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the display name.</summary>
        public string Name { get; set; } = "Prefab";

        /// <summary>Gets or sets the base prefab identifier for variants, or empty for root prefabs.</summary>
        public string BasePrefabId { get; set; } = string.Empty;

        /// <summary>Gets or sets the local root entity identifier.</summary>
        public int RootLocalId { get; set; } = 1;

        /// <summary>Gets or sets the local template entities for a root prefab.</summary>
        public List<SceneObject> Objects { get; set; } = new List<SceneObject>();

        /// <summary>Gets or sets the variant or root overrides applied after base resolution.</summary>
        public List<PrefabOverride> Overrides { get; set; } = new List<PrefabOverride>();

        /// <summary>Gets or sets nested prefabs expanded into this prefab's local ID scope.</summary>
        public List<PrefabNesting> NestedPrefabs { get; set; } = new List<PrefabNesting>();

        /// <summary>Creates a deep copy of the prefab asset.</summary>
        public ScenePrefab Clone()
        {
            ScenePrefab clone = new ScenePrefab
            {
                Id = Id,
                Name = Name,
                BasePrefabId = BasePrefabId,
                RootLocalId = RootLocalId,
                Objects = new List<SceneObject>(Objects != null ? Objects.Count : 0),
                Overrides = new List<PrefabOverride>(Overrides != null ? Overrides.Count : 0),
                NestedPrefabs = new List<PrefabNesting>(NestedPrefabs != null ? NestedPrefabs.Count : 0)
            };
            if (Objects != null)
            {
                for (int i = 0; i < Objects.Count; i++)
                {
                    clone.Objects.Add(Objects[i].Clone());
                }
            }

            if (Overrides != null)
            {
                for (int i = 0; i < Overrides.Count; i++)
                {
                    clone.Overrides.Add(Overrides[i].Clone());
                }
            }

            if (NestedPrefabs != null)
            {
                for (int i = 0; i < NestedPrefabs.Count; i++)
                {
                    clone.NestedPrefabs.Add(NestedPrefabs[i].Clone());
                }
            }

            return clone;
        }
    }

    /// <summary>The immutable result of resolving a prefab base/variant chain and nested scopes.</summary>
    public sealed class ResolvedPrefab
    {
        /// <summary>Gets the resolved prefab identifier.</summary>
        public string PrefabId { get; internal set; } = string.Empty;

        /// <summary>Gets the local root entity identifier.</summary>
        public int RootLocalId { get; internal set; }

        /// <summary>Gets the resolved local entity templates in stable order.</summary>
        public List<SceneObject> Objects { get; } = new List<SceneObject>();

        /// <summary>Gets the base-to-variant resolution chain.</summary>
        public List<string> SourceChain { get; } = new List<string>();

        /// <summary>Gets all diagnostics emitted during resolution.</summary>
        public List<PrefabDiagnostic> Diagnostics { get; } = new List<PrefabDiagnostic>();

        /// <summary>Gets overrides whose target no longer exists, preserved without discarding data.</summary>
        public List<PrefabOverride> OrphanOverrides { get; } = new List<PrefabOverride>();

        /// <summary>Finds a resolved local entity by identifier.</summary>
        public SceneObject Find(int localId)
        {
            for (int i = 0; i < Objects.Count; i++)
            {
                if (Objects[i].Id == localId)
                {
                    return Objects[i];
                }
            }

            return null;
        }
    }

    /// <summary>A spawned prefab instance tracked in a scene for base updates and instance overrides.</summary>
    public sealed class ScenePrefabInstance
    {
        /// <summary>Gets or sets the stable instance identifier.</summary>
        public int InstanceId { get; set; }

        /// <summary>Gets or sets the source prefab identifier.</summary>
        public string PrefabId { get; set; } = string.Empty;

        /// <summary>Gets the mapping from prefab local IDs to scene object IDs.</summary>
        public Dictionary<int, int> LocalToSceneId { get; } = new Dictionary<int, int>();

        /// <summary>Gets or sets the scene root object identifier.</summary>
        public int RootObjectId { get; set; }

        /// <summary>Gets or sets the prefab local root identifier at spawn time.</summary>
        public int RootLocalId { get; set; }

        /// <summary>Gets the per-instance overrides that survive base updates.</summary>
        public List<PrefabOverride> Overrides { get; } = new List<PrefabOverride>();

        /// <summary>Gets or sets whether the instance is despawned and available for pooling.</summary>
        public bool Despawned { get; set; }
    }

    /// <summary>Registry, resolver, instancer and pool for prefabs using stable local IDs.</summary>
    public sealed class ScenePrefabLibrary
    {
        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly Dictionary<string, ScenePrefab> _prefabs =
            new Dictionary<string, ScenePrefab>(StringComparer.Ordinal);
        /// <summary>
        /// The scene prefab instance
        /// </summary>
        private readonly Dictionary<int, ScenePrefabInstance> _instances = new Dictionary<int, ScenePrefabInstance>();
        /// <summary>
        /// The stack
        /// </summary>
        private readonly Stack<int> _pool = new Stack<int>();
        /// <summary>
        /// The next instance id
        /// </summary>
        private int _nextInstanceId = 1;

        /// <summary>Gets the prefab identifiers in registration order.</summary>
        public List<string> PrefabIds
        {
            get
            {
                List<string> keys = new List<string>(_prefabs.Keys);
                keys.Sort(StringComparer.Ordinal);
                return keys;
            }
        }

        /// <summary>Gets all tracked instances.</summary>
        public IEnumerable<ScenePrefabInstance> Instances => _instances.Values;

        /// <summary>Gets the number of instances ready for reuse from the pool.</summary>
        public int PooledCount => _pool.Count;

        /// <summary>Registers or replaces a prefab after structural validation.</summary>
        public bool Register(ScenePrefab prefab, out string error)
        {
            error = string.Empty;
            if (prefab == null)
            {
                error = "Prefab is null.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(prefab.Id))
            {
                error = "Prefab id is required.";
                return false;
            }

            if (prefab.RootLocalId <= 0)
            {
                error = "Prefab root local id must be positive.";
                return false;
            }

            HashSet<int> ids = new HashSet<int>();
            if (prefab.Objects != null)
            {
                for (int i = 0; i < prefab.Objects.Count; i++)
                {
                    SceneObject entity = prefab.Objects[i];
                    if (entity == null || entity.Id <= 0)
                    {
                        error = "Prefab entities require a positive local id.";
                        return false;
                    }

                    if (!ids.Add(entity.Id))
                    {
                        error = "Duplicate local entity id " + entity.Id + " in prefab " + prefab.Id + ".";
                        return false;
                    }
                }
            }

            if (prefab.Objects != null && prefab.Objects.Count > 0 && !ids.Contains(prefab.RootLocalId))
            {
                error = "Prefab root local id " + prefab.RootLocalId + " does not exist in prefab " + prefab.Id + ".";
                return false;
            }

            _prefabs[prefab.Id] = prefab.Clone();
            return true;
        }

        /// <summary>Removes a prefab registration without touching already spawned scene objects.</summary>
        public bool Unregister(string prefabId)
        {
            return !string.IsNullOrEmpty(prefabId) && _prefabs.Remove(prefabId);
        }

        /// <summary>Gets a registered prefab copy.</summary>
        public ScenePrefab Get(string prefabId)
        {
            return !string.IsNullOrEmpty(prefabId) && _prefabs.TryGetValue(prefabId, out ScenePrefab prefab)
                ? prefab.Clone()
                : null;
        }

        /// <summary>Resolves a prefab chain and nested scopes into independent local templates.</summary>
        public bool TryResolve(string prefabId, out ResolvedPrefab resolved, out string error)
        {
            List<string> stack = new List<string>();
            List<PrefabDiagnostic> diagnostics = new List<PrefabDiagnostic>();
            bool success = TryResolveInternal(prefabId, stack, null, diagnostics, out resolved, out error, false);
            if (resolved != null)
            {
                for (int i = 0; i < diagnostics.Count; i++)
                {
                    resolved.Diagnostics.Add(diagnostics[i]);
                }
            }

            return success;
        }

        /// <summary>Applies a field override in a prefab's variant/root override list.</summary>
        public bool SetPrefabOverride(string prefabId, PrefabOverride prefabOverride, out string error)
        {
            error = string.Empty;
            if (!_prefabs.TryGetValue(prefabId, out ScenePrefab prefab))
            {
                error = "Prefab not found: " + prefabId;
                return false;
            }

            if (prefabOverride == null)
            {
                error = "Override is null.";
                return false;
            }

            for (int i = 0; i < prefab.Overrides.Count; i++)
            {
                if (string.Equals(prefab.Overrides[i].Key, prefabOverride.Key, StringComparison.Ordinal))
                {
                    prefab.Overrides[i] = prefabOverride.Clone();
                    return true;
                }
            }

            prefab.Overrides.Add(prefabOverride.Clone());
            return true;
        }

        /// <summary>Instantiates a prefab into a scene, remapping all internal references to fresh scene IDs.</summary>
        public bool TryInstantiate(string prefabId, SceneDocument scene, Vector2F position, out ScenePrefabInstance instance,
            out string error, string instanceName = null, string variantPrefabId = null)
        {
            instance = null;
            error = string.Empty;
            if (scene == null)
            {
                error = "Target scene is null.";
                return false;
            }

            if (!TryResolve(string.IsNullOrEmpty(variantPrefabId) ? prefabId : variantPrefabId,
                    out ResolvedPrefab resolved, out error))
            {
                return false;
            }

            SceneObject root = resolved.Find(resolved.RootLocalId);
            Vector2F delta = position;
            if (root != null)
            {
                delta = new Vector2F(position.X - root.Position.X, position.Y - root.Position.Y);
            }

            ScenePrefabInstance spawned = new ScenePrefabInstance
            {
                InstanceId = _nextInstanceId++,
                PrefabId = string.IsNullOrEmpty(variantPrefabId) ? prefabId : variantPrefabId,
                RootLocalId = resolved.RootLocalId,
                Despawned = false
            };

            for (int i = 0; i < resolved.Objects.Count; i++)
            {
                SceneObject template = resolved.Objects[i];
                SceneObject sceneObject = template.Clone();
                int sceneId = scene.NextId++;
                sceneObject.Id = sceneId;
                sceneObject.Position = new Vector2F(template.Position.X + delta.X, template.Position.Y + delta.Y);
                if (template.Id == resolved.RootLocalId && !string.IsNullOrEmpty(instanceName))
                {
                    sceneObject.Name = instanceName;
                }

                spawned.LocalToSceneId[template.Id] = sceneId;
                if (template.Id == resolved.RootLocalId)
                {
                    spawned.RootObjectId = sceneId;
                }

                scene.Objects.Add(sceneObject);
            }

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                SceneObject sceneObject = scene.Objects[i];
                if (!spawned.LocalToSceneId.ContainsValue(sceneObject.Id))
                {
                    continue;
                }

                RemapReferences(sceneObject, spawned.LocalToSceneId);
                for (int behaviorIndex = 0; behaviorIndex < sceneObject.Behaviors.Count; behaviorIndex++)
                {
                    SceneBehavior behavior = sceneObject.Behaviors[behaviorIndex];
                    if (behavior.TargetObjectId > 0 &&
                        spawned.LocalToSceneId.TryGetValue(behavior.TargetObjectId, out int target))
                    {
                        behavior.TargetObjectId = target;
                    }

                    for (int actionIndex = 0; actionIndex < behavior.Actions.Count; actionIndex++)
                    {
                        SceneAction action = behavior.Actions[actionIndex];
                        if (action.TargetObjectId > 0 &&
                            spawned.LocalToSceneId.TryGetValue(action.TargetObjectId, out int actionTarget))
                        {
                            action.TargetObjectId = actionTarget;
                        }
                    }
                }
            }

            _instances[spawned.InstanceId] = spawned;
            instance = spawned;
            return true;
        }

        /// <summary>Records and applies an instance-specific override that survives base changes.</summary>
        public bool SetInstanceOverride(int instanceId, PrefabOverride prefabOverride, SceneDocument scene, out string error)
        {
            error = string.Empty;
            if (!_instances.TryGetValue(instanceId, out ScenePrefabInstance instance))
            {
                error = "Instance not found: " + instanceId;
                return false;
            }

            if (scene == null || prefabOverride == null)
            {
                error = "Scene and override are required.";
                return false;
            }

            for (int i = 0; i < instance.Overrides.Count; i++)
            {
                if (string.Equals(instance.Overrides[i].Key, prefabOverride.Key, StringComparison.Ordinal))
                {
                    instance.Overrides[i] = prefabOverride.Clone();
                    return ApplyInstanceOverride(instance, prefabOverride, scene, out error);
                }
            }

            instance.Overrides.Add(prefabOverride.Clone());
            return ApplyInstanceOverride(instance, prefabOverride, scene, out error);
        }

        /// <summary>Reverts one instance field override to the current prefab value.</summary>
        public bool RevertInstanceOverride(int instanceId, int localId, string field, SceneDocument scene)
        {
            if (!_instances.TryGetValue(instanceId, out ScenePrefabInstance instance) || scene == null)
            {
                return false;
            }

            string key = localId.ToString(CultureInfo.InvariantCulture) + ":" + field;
            bool removed = false;
            for (int i = instance.Overrides.Count - 1; i >= 0; i--)
            {
                if (instance.Overrides[i].Kind == PrefabOverrideKind.SetField &&
                    string.Equals(instance.Overrides[i].Key, key, StringComparison.Ordinal))
                {
                    instance.Overrides.RemoveAt(i);
                    removed = true;
                }
            }

            if (!removed || !TryResolve(instance.PrefabId, out ResolvedPrefab resolved, out _))
            {
                return false;
            }

            SceneObject template = resolved.Find(localId);
            if (template == null || !instance.LocalToSceneId.TryGetValue(localId, out int sceneId))
            {
                return false;
            }

            SceneObject target = scene.FindObject(sceneId);
            return target != null && PrefabFieldAccess.TryCopyField(template, target, field);
        }

        /// <summary>Reapplies the current prefab definition to all matching instances, preserving instance overrides.</summary>
        public int ReapplyAll(SceneDocument scene, List<PrefabDiagnostic> diagnostics = null)
        {
            if (scene == null)
            {
                return 0;
            }

            int updated = 0;
            foreach (ScenePrefabInstance instance in _instances.Values)
            {
                if (instance.Despawned)
                {
                    continue;
                }

                if (TryResolve(instance.PrefabId, out ResolvedPrefab resolved, out string error))
                {
                    if (ReapplyInstance(instance, resolved, scene, diagnostics))
                    {
                        updated++;
                    }
                }
                else if (diagnostics != null)
                {
                    diagnostics.Add(new PrefabDiagnostic
                    {
                        Kind = PrefabDiagnosticKind.MissingBasePrefab,
                        PrefabId = instance.PrefabId,
                        Message = error
                    });
                }
            }

            return updated;
        }

        /// <summary>Reapplies one prefab to its spawned instances.</summary>
        public int ReapplyPrefab(string prefabId, SceneDocument scene, List<PrefabDiagnostic> diagnostics = null)
        {
            if (scene == null || string.IsNullOrEmpty(prefabId))
            {
                return 0;
            }

            int updated = 0;
            foreach (ScenePrefabInstance instance in _instances.Values)
            {
                if (instance.Despawned || !string.Equals(instance.PrefabId, prefabId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (TryResolve(instance.PrefabId, out ResolvedPrefab resolved, out string error))
                {
                    if (ReapplyInstance(instance, resolved, scene, diagnostics))
                    {
                        updated++;
                    }
                }
                else if (diagnostics != null)
                {
                    diagnostics.Add(new PrefabDiagnostic
                    {
                        Kind = PrefabDiagnosticKind.MissingBasePrefab,
                        PrefabId = instance.PrefabId,
                        Message = error
                    });
                }
            }

            return updated;
        }

        /// <summary>Unlinks an instance so scene objects remain independent and stop receiving base updates.</summary>
        public bool UnlinkInstance(int instanceId)
        {
            return _instances.Remove(instanceId);
        }

        /// <summary>Despawns an instance into the pool, removing its scene objects and clearing instance overrides.</summary>
        public bool Despawn(int instanceId, SceneDocument scene)
        {
            if (!_instances.TryGetValue(instanceId, out ScenePrefabInstance instance) || scene == null ||
                instance.Despawned)
            {
                return false;
            }

            foreach (int sceneId in instance.LocalToSceneId.Values)
            {
                SceneObject sceneObject = scene.FindObject(sceneId);
                if (sceneObject != null)
                {
                    scene.Objects.Remove(sceneObject);
                }
            }

            instance.Overrides.Clear();
            instance.Despawned = true;
            _pool.Push(instanceId);
            return true;
        }

        /// <summary>Spawns or reuses a pooled instance, resetting all state from the current prefab resolution.</summary>
        public bool Spawn(string prefabId, SceneDocument scene, Vector2F position, out ScenePrefabInstance instance,
            out string error)
        {
            instance = null;
            error = string.Empty;
            while (_pool.Count > 0)
            {
                int pooledId = _pool.Pop();
                if (_instances.TryGetValue(pooledId, out ScenePrefabInstance pooled) && pooled.Despawned)
                {
                    if (ReuseInstance(pooled, prefabId, scene, position, out error))
                    {
                        instance = pooled;
                        return true;
                    }

                    _instances.Remove(pooledId);
                }
            }

            return TryInstantiate(prefabId, scene, position, out instance, out error);
        }

        /// <summary>
        /// Reuses the instance using the specified instance
        /// </summary>
        /// <param name="instance">The instance</param>
        /// <param name="prefabId">The prefab id</param>
        /// <param name="scene">The scene</param>
        /// <param name="position">The position</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private bool ReuseInstance(ScenePrefabInstance instance, string prefabId, SceneDocument scene,
            Vector2F position, out string error)
        {
            error = string.Empty;
            if (scene == null)
            {
                error = "Target scene is null.";
                return false;
            }

            if (!TryResolve(prefabId, out ResolvedPrefab resolved, out error))
            {
                return false;
            }

            SceneObject root = resolved.Find(resolved.RootLocalId);
            Vector2F delta = root != null
                ? new Vector2F(position.X - root.Position.X, position.Y - root.Position.Y)
                : position;
            HashSet<int> keepLocalIds = new HashSet<int>();
            int maxSceneId = 0;
            for (int i = 0; i < resolved.Objects.Count; i++)
            {
                SceneObject template = resolved.Objects[i];
                keepLocalIds.Add(template.Id);
                if (!instance.LocalToSceneId.TryGetValue(template.Id, out int sceneId))
                {
                    sceneId = scene.NextId++;
                    instance.LocalToSceneId[template.Id] = sceneId;
                }

                maxSceneId = EngineMath.Max(maxSceneId, sceneId);
                SceneObject existing = scene.FindObject(sceneId);
                if (existing != null)
                {
                    scene.Objects.Remove(existing);
                }

                SceneObject spawned = template.Clone();
                spawned.Id = sceneId;
                spawned.Position = new Vector2F(template.Position.X + delta.X, template.Position.Y + delta.Y);
                scene.Objects.Add(spawned);
            }

            List<int> obsoleteLocalIds = new List<int>();
            foreach (KeyValuePair<int, int> pair in instance.LocalToSceneId)
            {
                if (!keepLocalIds.Contains(pair.Key))
                {
                    obsoleteLocalIds.Add(pair.Key);
                }
            }

            for (int i = 0; i < obsoleteLocalIds.Count; i++)
            {
                int sceneId = instance.LocalToSceneId[obsoleteLocalIds[i]];
                SceneObject obsolete = scene.FindObject(sceneId);
                if (obsolete != null)
                {
                    scene.Objects.Remove(obsolete);
                }

                instance.LocalToSceneId.Remove(obsoleteLocalIds[i]);
            }

            scene.NextId = EngineMath.Max(scene.NextId, maxSceneId + 1);
            instance.PrefabId = prefabId;
            instance.RootLocalId = resolved.RootLocalId;
            instance.RootObjectId = instance.LocalToSceneId.TryGetValue(resolved.RootLocalId, out int rootId)
                ? rootId
                : 0;
            instance.Despawned = false;
            instance.Overrides.Clear();
            for (int i = 0; i < resolved.Objects.Count; i++)
            {
                SceneObject spawned = scene.FindObject(instance.LocalToSceneId[resolved.Objects[i].Id]);
                RemapReferences(spawned, instance.LocalToSceneId);
                for (int b = 0; b < spawned.Behaviors.Count; b++)
                {
                    SceneBehavior behavior = spawned.Behaviors[b];
                    if (behavior.TargetObjectId > 0 &&
                        instance.LocalToSceneId.TryGetValue(behavior.TargetObjectId, out int target))
                    {
                        behavior.TargetObjectId = target;
                    }

                    for (int a = 0; a < behavior.Actions.Count; a++)
                    {
                        if (behavior.Actions[a].TargetObjectId > 0 &&
                            instance.LocalToSceneId.TryGetValue(behavior.Actions[a].TargetObjectId, out int actionTarget))
                        {
                            behavior.Actions[a].TargetObjectId = actionTarget;
                        }
                    }
                }
            }

            return true;
        }

        /// <summary>Compares two resolved prefabs field by field and returns stable human-readable differences.</summary>
        public static List<string> Diff(ResolvedPrefab left, ResolvedPrefab right)
        {
            List<string> diff = new List<string>();
            if (left == null || right == null)
            {
                if (!ReferenceEquals(left, right))
                {
                    diff.Add("Prefab missing on one side.");
                }

                return diff;
            }

            HashSet<int> ids = new HashSet<int>();
            for (int i = 0; i < left.Objects.Count; i++)
            {
                ids.Add(left.Objects[i].Id);
            }

            for (int i = 0; i < right.Objects.Count; i++)
            {
                ids.Add(right.Objects[i].Id);
            }

            List<int> ordered = new List<int>(ids);
            ordered.Sort();
            for (int i = 0; i < ordered.Count; i++)
            {
                int id = ordered[i];
                SceneObject a = left.Find(id);
                SceneObject b = right.Find(id);
                if (a == null || b == null)
                {
                    diff.Add("#" + id + ": " + (a == null ? "added" : "removed"));
                    continue;
                }

                foreach (string field in PrefabFieldAccess.FieldNames)
                {
                    string leftValue = PrefabFieldAccess.Describe(a, field);
                    string rightValue = PrefabFieldAccess.Describe(b, field);
                    if (!string.Equals(leftValue, rightValue, StringComparison.Ordinal))
                    {
                        diff.Add("#" + id + "." + field + ": " + leftValue + " -> " + rightValue);
                    }
                }
            }

            return diff;
        }

        /// <summary>
        /// Tries the resolve internal using the specified prefab id
        /// </summary>
        /// <param name="prefabId">The prefab id</param>
        /// <param name="stack">The stack</param>
        /// <param name="rootPrefabId">The root prefab id</param>
        /// <param name="diagnostics">The diagnostics</param>
        /// <param name="resolved">The resolved</param>
        /// <param name="error">The error</param>
        /// <param name="nested">The nested</param>
        /// <returns>The bool</returns>
        private bool TryResolveInternal(string prefabId, List<string> stack, string rootPrefabId,
            List<PrefabDiagnostic> diagnostics, out ResolvedPrefab resolved, out string error, bool nested)
        {
            resolved = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(prefabId))
            {
                error = "Prefab id is required.";
                return false;
            }

            if (stack.Contains(prefabId))
            {
                string chain = string.Join(" -> ", stack) + " -> " + prefabId;
                error = "Prefab cycle detected: " + chain;
                diagnostics.Add(new PrefabDiagnostic
                {
                    Severity = PrefabDiagnosticSeverity.Error,
                    Kind = PrefabDiagnosticKind.CycleDetected,
                    PrefabId = prefabId,
                    Message = error
                });
                return false;
            }

            if (!_prefabs.TryGetValue(prefabId, out ScenePrefab prefab))
            {
                error = "Prefab not found: " + prefabId;
                diagnostics.Add(new PrefabDiagnostic
                {
                    Severity = PrefabDiagnosticSeverity.Error,
                    Kind = PrefabDiagnosticKind.MissingBasePrefab,
                    PrefabId = prefabId,
                    Message = error
                });
                return false;
            }

            stack.Add(prefabId);
            ResolvedPrefab working;
            if (!string.IsNullOrWhiteSpace(prefab.BasePrefabId))
            {
                if (!TryResolveInternal(prefab.BasePrefabId, stack, rootPrefabId ?? prefabId, diagnostics,
                        out ResolvedPrefab baseResolved, out error, false))
                {
                    stack.RemoveAt(stack.Count - 1);
                    return false;
                }

                working = CloneResolved(baseResolved);
                working.PrefabId = prefab.Id;
                working.SourceChain.Add(prefab.Id);
            }
            else
            {
                working = new ResolvedPrefab
                {
                    PrefabId = prefab.Id,
                    RootLocalId = prefab.RootLocalId
                };
                working.SourceChain.Add(prefab.Id);
                if (prefab.Objects != null)
                {
                    for (int i = 0; i < prefab.Objects.Count; i++)
                    {
                        working.Objects.Add(prefab.Objects[i].Clone());
                    }
                }
            }

            for (int i = 0; i < prefab.Overrides.Count; i++)
            {
                ApplyOverrideToResolved(working, prefab.Overrides[i], prefab.Id, diagnostics);
            }

            for (int i = 0; i < prefab.NestedPrefabs.Count; i++)
            {
                PrefabNesting nesting = prefab.NestedPrefabs[i];
                if (!TryResolveInternal(nesting.PrefabId, stack, rootPrefabId ?? prefabId, diagnostics,
                        out ResolvedPrefab nestedResolved, out error, true))
                {
                    stack.RemoveAt(stack.Count - 1);
                    return false;
                }

                ExpandNested(working, nesting, nestedResolved, prefab.Id, diagnostics);
            }

            if (working.Objects.Count > 0 && working.Find(working.RootLocalId) == null)
            {
                diagnostics.Add(new PrefabDiagnostic
                {
                    Severity = PrefabDiagnosticSeverity.Error,
                    Kind = PrefabDiagnosticKind.RemovedRoot,
                    PrefabId = prefab.Id,
                    EntityLocalId = working.RootLocalId,
                    Message = "Root entity " + working.RootLocalId + " is missing after resolving " + prefab.Id + "."
                });
            }

            stack.RemoveAt(stack.Count - 1);
            resolved = working;
            return true;
        }

        /// <summary>
        /// Clones the resolved using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <returns>The clone</returns>
        private static ResolvedPrefab CloneResolved(ResolvedPrefab source)
        {
            ResolvedPrefab clone = new ResolvedPrefab
            {
                PrefabId = source.PrefabId,
                RootLocalId = source.RootLocalId
            };
            for (int i = 0; i < source.Objects.Count; i++)
            {
                clone.Objects.Add(source.Objects[i].Clone());
            }

            for (int i = 0; i < source.SourceChain.Count; i++)
            {
                clone.SourceChain.Add(source.SourceChain[i]);
            }

            for (int i = 0; i < source.OrphanOverrides.Count; i++)
            {
                clone.OrphanOverrides.Add(source.OrphanOverrides[i].Clone());
            }

            return clone;
        }

        /// <summary>
        /// Applies the override to resolved using the specified resolved
        /// </summary>
        /// <param name="resolved">The resolved</param>
        /// <param name="prefabOverride">The prefab override</param>
        /// <param name="prefabId">The prefab id</param>
        /// <param name="diagnostics">The diagnostics</param>
        private static void ApplyOverrideToResolved(ResolvedPrefab resolved, PrefabOverride prefabOverride,
            string prefabId, List<PrefabDiagnostic> diagnostics)
        {
            if (prefabOverride == null)
            {
                return;
            }

            if (prefabOverride.Kind == PrefabOverrideKind.RemoveEntity)
            {
                int index = resolved.Objects.FindIndex(o => o.Id == prefabOverride.EntityLocalId);
                if (index < 0)
                {
                    AddOrphan(resolved, prefabOverride, prefabId, diagnostics);
                    return;
                }

                if (prefabOverride.EntityLocalId == resolved.RootLocalId)
                {
                    diagnostics.Add(new PrefabDiagnostic
                    {
                        Severity = PrefabDiagnosticSeverity.Error,
                        Kind = PrefabDiagnosticKind.RemovedRoot,
                        PrefabId = prefabId,
                        EntityLocalId = prefabOverride.EntityLocalId,
                        Message = "Cannot remove prefab root entity " + prefabOverride.EntityLocalId + "."
                    });
                    return;
                }

                resolved.Objects.RemoveAt(index);
                return;
            }

            if (prefabOverride.Kind == PrefabOverrideKind.AddEntity)
            {
                if (prefabOverride.AddedEntity == null || prefabOverride.EntityLocalId <= 0)
                {
                    diagnostics.Add(new PrefabDiagnostic
                    {
                        Kind = PrefabDiagnosticKind.InvalidFieldValue,
                        PrefabId = prefabId,
                        EntityLocalId = prefabOverride.EntityLocalId,
                        Message = "Added entity requires a positive local id and payload."
                    });
                    return;
                }

                if (resolved.Find(prefabOverride.EntityLocalId) != null)
                {
                    diagnostics.Add(new PrefabDiagnostic
                    {
                        Kind = PrefabDiagnosticKind.DuplicateEntity,
                        PrefabId = prefabId,
                        EntityLocalId = prefabOverride.EntityLocalId,
                        Message = "Added entity local id already exists: " + prefabOverride.EntityLocalId
                    });
                    return;
                }

                SceneObject added = prefabOverride.AddedEntity.Clone();
                added.Id = prefabOverride.EntityLocalId;
                resolved.Objects.Add(added);
                return;
            }

            SceneObject target = resolved.Find(prefabOverride.EntityLocalId);
            if (target == null)
            {
                AddOrphan(resolved, prefabOverride, prefabId, diagnostics);
                return;
            }

            if (!PrefabFieldAccess.TrySet(target, prefabOverride, out string error))
            {
                diagnostics.Add(new PrefabDiagnostic
                {
                    Kind = string.Equals(error, "Unknown field.", StringComparison.Ordinal)
                        ? PrefabDiagnosticKind.UnknownField
                        : PrefabDiagnosticKind.InvalidFieldValue,
                    PrefabId = prefabId,
                    EntityLocalId = prefabOverride.EntityLocalId,
                    Field = prefabOverride.Field,
                    Message = error
                });
            }
        }

        /// <summary>
        /// Adds the orphan using the specified resolved
        /// </summary>
        /// <param name="resolved">The resolved</param>
        /// <param name="prefabOverride">The prefab override</param>
        /// <param name="prefabId">The prefab id</param>
        /// <param name="diagnostics">The diagnostics</param>
        private static void AddOrphan(ResolvedPrefab resolved, PrefabOverride prefabOverride, string prefabId,
            List<PrefabDiagnostic> diagnostics)
        {
            resolved.OrphanOverrides.Add(prefabOverride.Clone());
            diagnostics.Add(new PrefabDiagnostic
            {
                Kind = PrefabDiagnosticKind.OrphanOverride,
                PrefabId = prefabId,
                EntityLocalId = prefabOverride.EntityLocalId,
                Field = prefabOverride.Field,
                Message = "Override target #" + prefabOverride.EntityLocalId + "." + prefabOverride.Field +
                          " no longer exists; override preserved as orphan."
            });
        }

        /// <summary>
        /// Expands the nested using the specified working
        /// </summary>
        /// <param name="working">The working</param>
        /// <param name="nesting">The nesting</param>
        /// <param name="nestedResolved">The nested resolved</param>
        /// <param name="parentPrefabId">The parent prefab id</param>
        /// <param name="diagnostics">The diagnostics</param>
        private static void ExpandNested(ResolvedPrefab working, PrefabNesting nesting, ResolvedPrefab nestedResolved,
            string parentPrefabId, List<PrefabDiagnostic> diagnostics)
        {
            if (!nestedResolved.TryGetRootOrFirst(out SceneObject nestedRoot))
            {
                return;
            }

            if (working.Find(nesting.RootLocalId) != null)
            {
                diagnostics.Add(new PrefabDiagnostic
                {
                    Kind = PrefabDiagnosticKind.DuplicateEntity,
                    PrefabId = parentPrefabId,
                    EntityLocalId = nesting.RootLocalId,
                    Message = "Nested prefab root local id collides with existing entity: " + nesting.RootLocalId
                });
                return;
            }

            int nextLocalId = 1;
            for (int i = 0; i < working.Objects.Count; i++)
            {
                nextLocalId = EngineMath.Max(nextLocalId, working.Objects[i].Id + 1);
            }

            for (int i = 0; i < nestedResolved.Objects.Count; i++)
            {
                nextLocalId = EngineMath.Max(nextLocalId, nestedResolved.Objects[i].Id + 1);
            }

            Dictionary<int, int> map = new Dictionary<int, int>();
            for (int i = 0; i < nestedResolved.Objects.Count; i++)
            {
                SceneObject source = nestedResolved.Objects[i];
                int mappedId = source.Id == nestedResolved.RootLocalId ? nesting.RootLocalId : nextLocalId++;
                map[source.Id] = mappedId;
            }

            for (int i = 0; i < nestedResolved.Objects.Count; i++)
            {
                SceneObject source = nestedResolved.Objects[i];
                SceneObject copy = source.Clone();
                copy.Id = map[source.Id];
                copy.Position = new Vector2F(copy.Position.X + nesting.Offset.X, copy.Position.Y + nesting.Offset.Y);
                RemapReferences(copy, map);
                for (int b = 0; b < copy.Behaviors.Count; b++)
                {
                    SceneBehavior behavior = copy.Behaviors[b];
                    if (behavior.TargetObjectId > 0 && map.TryGetValue(behavior.TargetObjectId, out int targetId))
                    {
                        behavior.TargetObjectId = targetId;
                    }

                    for (int a = 0; a < behavior.Actions.Count; a++)
                    {
                        if (behavior.Actions[a].TargetObjectId > 0 &&
                            map.TryGetValue(behavior.Actions[a].TargetObjectId, out int actionTarget))
                        {
                            behavior.Actions[a].TargetObjectId = actionTarget;
                        }
                    }
                }

                working.Objects.Add(copy);
            }
        }

        /// <summary>
        /// Remaps the references using the specified scene object
        /// </summary>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="map">The map</param>
        private static void RemapReferences(SceneObject sceneObject, Dictionary<int, int> map)
        {
            if (sceneObject == null)
            {
                return;
            }

            if (sceneObject.ParentId > 0 &&
                map.TryGetValue(sceneObject.ParentId, out int mappedParent))
            {
                sceneObject.ParentId = mappedParent;
            }

            if (sceneObject.NodeGraph == null)
            {
                return;
            }

            SceneNodeGraph graph = sceneObject.NodeGraph;
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                SceneGraphNode node = graph.Nodes[i];
                if (node.TargetObjectId > 0 && map.TryGetValue(node.TargetObjectId, out int mapped))
                {
                    node.TargetObjectId = mapped;
                }
            }
        }

        /// <summary>
        /// Applies the instance override using the specified instance
        /// </summary>
        /// <param name="instance">The instance</param>
        /// <param name="prefabOverride">The prefab override</param>
        /// <param name="scene">The scene</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private bool ApplyInstanceOverride(ScenePrefabInstance instance, PrefabOverride prefabOverride,
            SceneDocument scene, out string error)
        {
            error = string.Empty;
            if (prefabOverride.Kind == PrefabOverrideKind.SetField)
            {
                if (!instance.LocalToSceneId.TryGetValue(prefabOverride.EntityLocalId, out int sceneId))
                {
                    error = "Instance entity mapping not found: " + prefabOverride.EntityLocalId;
                    return false;
                }

                SceneObject target = scene.FindObject(sceneId);
                if (target == null)
                {
                    error = "Scene object not found: " + sceneId;
                    return false;
                }

                if (!PrefabFieldAccess.TrySet(target, prefabOverride, out error))
                {
                    return false;
                }

                return true;
            }

            if (prefabOverride.Kind == PrefabOverrideKind.RemoveEntity)
            {
                if (prefabOverride.EntityLocalId == instance.RootLocalId)
                {
                    error = "Cannot remove the prefab instance root entity.";
                    return false;
                }

                if (!instance.LocalToSceneId.TryGetValue(prefabOverride.EntityLocalId, out int sceneId))
                {
                    error = "Instance entity mapping not found: " + prefabOverride.EntityLocalId;
                    return false;
                }

                SceneObject target = scene.FindObject(sceneId);
                if (target != null)
                {
                    scene.Objects.Remove(target);
                }

                return true;
            }

            if (prefabOverride.AddedEntity == null || prefabOverride.EntityLocalId <= 0)
            {
                error = "Added entity requires positive local id and payload.";
                return false;
            }

            SceneObject added = prefabOverride.AddedEntity.Clone();
            added.Id = scene.NextId++;
            instance.LocalToSceneId[prefabOverride.EntityLocalId] = added.Id;
            scene.Objects.Add(added);
            return true;
        }

        /// <summary>
        /// Reapplies the instance using the specified instance
        /// </summary>
        /// <param name="instance">The instance</param>
        /// <param name="resolved">The resolved</param>
        /// <param name="scene">The scene</param>
        /// <param name="diagnostics">The diagnostics</param>
        /// <returns>The changed</returns>
        private static bool ReapplyInstance(ScenePrefabInstance instance, ResolvedPrefab resolved, SceneDocument scene,
            List<PrefabDiagnostic> diagnostics)
        {
            Dictionary<int, string> overriddenFields = new Dictionary<int, string>();
            for (int i = 0; i < instance.Overrides.Count; i++)
            {
                PrefabOverride over = instance.Overrides[i];
                if (over.Kind == PrefabOverrideKind.SetField)
                {
                    overriddenFields[over.EntityLocalId] = (overriddenFields.TryGetValue(over.EntityLocalId, out string existing)
                        ? existing + ","
                        : string.Empty) + over.Field + ",";
                }
            }

            bool changed = false;
            HashSet<int> keepLocalIds = new HashSet<int>();
            for (int i = 0; i < resolved.Objects.Count; i++)
            {
                keepLocalIds.Add(resolved.Objects[i].Id);
            }

            for (int i = 0; i < instance.Overrides.Count; i++)
            {
                if (instance.Overrides[i].Kind == PrefabOverrideKind.AddEntity)
                {
                    keepLocalIds.Add(instance.Overrides[i].EntityLocalId);
                }
            }

            List<int> removedLocalIds = new List<int>();
            foreach (KeyValuePair<int, int> pair in instance.LocalToSceneId)
            {
                if (!keepLocalIds.Contains(pair.Key))
                {
                    removedLocalIds.Add(pair.Key);
                }
            }

            for (int i = 0; i < removedLocalIds.Count; i++)
            {
                int localId = removedLocalIds[i];
                if (instance.LocalToSceneId.TryGetValue(localId, out int sceneId))
                {
                    SceneObject obsolete = scene.FindObject(sceneId);
                    if (obsolete != null)
                    {
                        scene.Objects.Remove(obsolete);
                    }

                    instance.LocalToSceneId.Remove(localId);
                    changed = true;
                }
            }

            List<SceneObject> createdObjects = new List<SceneObject>();
            for (int i = 0; i < resolved.Objects.Count; i++)
            {
                SceneObject template = resolved.Objects[i];
                if (!instance.LocalToSceneId.TryGetValue(template.Id, out int sceneId))
                {
                    SceneObject created = template.Clone();
                    created.Id = scene.NextId++;
                    instance.LocalToSceneId[template.Id] = created.Id;
                    scene.Objects.Add(created);
                    createdObjects.Add(created);
                    if (template.Id == resolved.RootLocalId)
                    {
                        instance.RootObjectId = created.Id;
                    }

                    changed = true;
                    continue;
                }

                SceneObject target = scene.FindObject(sceneId);
                if (target == null)
                {
                    diagnostics?.Add(new PrefabDiagnostic
                    {
                        Kind = PrefabDiagnosticKind.MissingInstanceEntity,
                        PrefabId = instance.PrefabId,
                        EntityLocalId = template.Id,
                        Message = "Instance #" + instance.InstanceId + " scene entity " + sceneId + " is missing."
                    });
                    continue;
                }

                overriddenFields.TryGetValue(template.Id, out string fields);
                foreach (string field in PrefabFieldAccess.FieldNames)
                {
                    if (!string.IsNullOrEmpty(fields) &&
                        fields.IndexOf(field + ",", StringComparison.Ordinal) >= 0)
                    {
                        continue;
                    }

                    if (PrefabFieldAccess.TryCopyField(template, target, field))
                    {
                        changed = true;
                    }
                }
            }

            for (int i = 0; i < createdObjects.Count; i++)
            {
                SceneObject created = createdObjects[i];
                RemapReferences(created, instance.LocalToSceneId);
                for (int b = 0; b < created.Behaviors.Count; b++)
                {
                    SceneBehavior behavior = created.Behaviors[b];
                    if (behavior.TargetObjectId > 0 &&
                        instance.LocalToSceneId.TryGetValue(behavior.TargetObjectId, out int targetId))
                    {
                        behavior.TargetObjectId = targetId;
                    }

                    for (int a = 0; a < behavior.Actions.Count; a++)
                    {
                        if (behavior.Actions[a].TargetObjectId > 0 &&
                            instance.LocalToSceneId.TryGetValue(behavior.Actions[a].TargetObjectId, out int actionTarget))
                        {
                            behavior.Actions[a].TargetObjectId = actionTarget;
                        }
                    }
                }
            }

            return changed;
        }
    }

    /// <summary>Typed field access for prefab overrides using stable canonical field names.</summary>
    public static class PrefabFieldAccess
    {
        /// <summary>Gets the canonical supported field names.</summary>
        public static readonly string[] FieldNames =
        {
            "Name", "Active", "Visible", "Locked", "Layer", "SortingLayerId", "Order", "MaterialId", "Shape", "Position",
            "Rotation", "Scale", "Size", "Color", "CornerRadius", "PhysicsEnabled", "Static", "IsTrigger", "Density",
            "FixedRotation", "Velocity", "AngularVelocity", "GravityScale", "Restitution", "Friction", "Tag",
            "Icon", "IconColor", "TexturePath", "SpriteColumns", "SpriteRows", "SpriteFrame", "FlipX", "FlipY", "LineThickness",
            "PolygonSides", "Text", "FontSize", "AnimationClipId", "AnimationAutoPlay", "AnimationSpeed",
            "AudioClipId", "AudioEnabled", "AudioSpatial", "AudioPlayOnStart", "AudioVolume", "AudioMaxDistance"
        };

        /// <summary>Applies a typed override to a scene object, returning false for unknown or invalid fields.</summary>
        public static bool TrySet(SceneObject target, PrefabOverride value, out string error)
        {
            error = string.Empty;
            if (target == null || value == null)
            {
                error = "Target and override are required.";
                return false;
            }

            switch (value.Field)
            {
                case "Name":
                    target.Name = value.StringValue;
                    return true;
                case "Active":
                    target.Active = value.BoolValue;
                    return true;
                case "Visible":
                    target.Visible = value.BoolValue;
                    return true;
                case "Locked":
                    target.Locked = value.BoolValue;
                    return true;
                case "Layer":
                    target.Layer = value.IntValue;
                    return true;
                case "SortingLayerId":
                    target.SortingLayerId = value.IntValue;
                    return true;
                case "Order":
                    target.Order = value.IntValue;
                    return true;
                case "MaterialId":
                    target.MaterialId = value.IntValue;
                    return true;
                case "Shape":
                    if (!Enum.TryParse(value.StringValue, true, out SceneShapeKind shape))
                    {
                        error = "Invalid shape: " + value.StringValue;
                        return false;
                    }

                    target.Shape = shape;
                    return true;
                case "Position":
                    target.Position = value.VectorValue;
                    return true;
                case "Rotation":
                    target.Rotation = value.FloatValue;
                    return true;
                case "Scale":
                    target.Scale = value.VectorValue;
                    return true;
                case "Size":
                    target.Size = value.VectorValue;
                    return true;
                case "Color":
                    target.Color = value.ColorValue;
                    return true;
                case "CornerRadius":
                    target.CornerRadius = value.FloatValue;
                    return true;
                case "PhysicsEnabled":
                    target.PhysicsEnabled = value.BoolValue;
                    return true;
                case "Static":
                    target.Static = value.BoolValue;
                    return true;
                case "IsTrigger":
                    target.IsTrigger = value.BoolValue;
                    return true;
                case "Density":
                    target.Density = value.FloatValue;
                    return true;
                case "FixedRotation":
                    target.FixedRotation = value.BoolValue;
                    return true;
                case "Velocity":
                    target.Velocity = value.VectorValue;
                    return true;
                case "AngularVelocity":
                    target.AngularVelocity = value.FloatValue;
                    return true;
                case "GravityScale":
                    target.GravityScale = value.FloatValue;
                    return true;
                case "Restitution":
                    target.Restitution = value.FloatValue;
                    return true;
                case "Friction":
                    target.Friction = value.FloatValue;
                    return true;
                case "Tag":
                    target.Tag = value.StringValue;
                    return true;
                case "Icon":
                    if (!Enum.TryParse(value.StringValue, true, out SceneObjectIcon icon))
                    {
                        error = "Invalid icon: " + value.StringValue;
                        return false;
                    }

                    target.Icon = icon;
                    return true;
                case "IconColor":
                    target.IconColor = value.StringValue ?? string.Empty;
                    return true;
                case "TexturePath":
                    target.TexturePath = value.StringValue;
                    return true;
                case "SpriteColumns":
                    target.SpriteColumns = value.IntValue;
                    return true;
                case "SpriteRows":
                    target.SpriteRows = value.IntValue;
                    return true;
                case "SpriteFrame":
                    target.SpriteFrame = value.IntValue;
                    return true;
                case "FlipX":
                    target.FlipX = value.BoolValue;
                    return true;
                case "FlipY":
                    target.FlipY = value.BoolValue;
                    return true;
                case "LineThickness":
                    target.LineThickness = value.FloatValue;
                    return true;
                case "PolygonSides":
                    target.PolygonSides = value.IntValue;
                    return true;
                case "Text":
                    target.Text = value.StringValue;
                    return true;
                case "FontSize":
                    target.FontSize = value.FloatValue;
                    return true;
                case "AnimationClipId":
                    target.AnimationClipId = value.IntValue;
                    return true;
                case "AnimationAutoPlay":
                    target.AnimationAutoPlay = value.BoolValue;
                    return true;
                case "AnimationSpeed":
                    target.AnimationSpeed = value.FloatValue;
                    return true;
                case "AudioClipId":
                    target.AudioClipId = value.IntValue;
                    return true;
                case "AudioEnabled":
                    target.AudioEnabled = value.BoolValue;
                    return true;
                case "AudioSpatial":
                    target.AudioSpatial = value.BoolValue;
                    return true;
                case "AudioPlayOnStart":
                    target.AudioPlayOnStart = value.BoolValue;
                    return true;
                case "AudioVolume":
                    target.AudioVolume = value.FloatValue;
                    return true;
                case "AudioMaxDistance":
                    target.AudioMaxDistance = value.FloatValue;
                    return true;
                default:
                    error = "Unknown field.";
                    return false;
            }
        }

        /// <summary>Copies a field from source to target if both objects are valid.</summary>
        public static bool TryCopyField(SceneObject source, SceneObject target, string field)
        {
            PrefabOverride value = Capture(source, field);
            return value != null && TrySet(target, value, out _);
        }

        /// <summary>Captures the current value of a canonical field into an override payload.</summary>
        public static PrefabOverride Capture(SceneObject source, string field)
        {
            if (source == null)
            {
                return null;
            }

            switch (field)
            {
                case "Name": return PrefabOverride.SetString(source.Id, field, source.Name);
                case "Active": return PrefabOverride.SetBool(source.Id, field, source.Active);
                case "Visible": return PrefabOverride.SetBool(source.Id, field, source.Visible);
                case "Locked": return PrefabOverride.SetBool(source.Id, field, source.Locked);
                case "Layer": return PrefabOverride.SetInt(source.Id, field, source.Layer);
                case "SortingLayerId": return PrefabOverride.SetInt(source.Id, field, source.SortingLayerId);
                case "Order": return PrefabOverride.SetInt(source.Id, field, source.Order);
                case "MaterialId": return PrefabOverride.SetInt(source.Id, field, source.MaterialId);
                case "Shape": return PrefabOverride.SetString(source.Id, field, source.Shape.ToString());
                case "Position": return PrefabOverride.SetVector2(source.Id, field, source.Position);
                case "Rotation": return PrefabOverride.SetFloat(source.Id, field, source.Rotation);
                case "Scale": return PrefabOverride.SetVector2(source.Id, field, source.Scale);
                case "Size": return PrefabOverride.SetVector2(source.Id, field, source.Size);
                case "Color": return PrefabOverride.SetColor(source.Id, field, source.Color);
                case "CornerRadius": return PrefabOverride.SetFloat(source.Id, field, source.CornerRadius);
                case "PhysicsEnabled": return PrefabOverride.SetBool(source.Id, field, source.PhysicsEnabled);
                case "Static": return PrefabOverride.SetBool(source.Id, field, source.Static);
                case "IsTrigger": return PrefabOverride.SetBool(source.Id, field, source.IsTrigger);
                case "Density": return PrefabOverride.SetFloat(source.Id, field, source.Density);
                case "FixedRotation": return PrefabOverride.SetBool(source.Id, field, source.FixedRotation);
                case "Velocity": return PrefabOverride.SetVector2(source.Id, field, source.Velocity);
                case "AngularVelocity": return PrefabOverride.SetFloat(source.Id, field, source.AngularVelocity);
                case "GravityScale": return PrefabOverride.SetFloat(source.Id, field, source.GravityScale);
                case "Restitution": return PrefabOverride.SetFloat(source.Id, field, source.Restitution);
                case "Friction": return PrefabOverride.SetFloat(source.Id, field, source.Friction);
                case "Tag": return PrefabOverride.SetString(source.Id, field, source.Tag);
                case "Icon": return PrefabOverride.SetString(source.Id, field, source.Icon.ToString());
                case "IconColor": return PrefabOverride.SetString(source.Id, field, source.IconColor ?? string.Empty);
                case "TexturePath": return PrefabOverride.SetString(source.Id, field, source.TexturePath);
                case "SpriteColumns": return PrefabOverride.SetInt(source.Id, field, source.SpriteColumns);
                case "SpriteRows": return PrefabOverride.SetInt(source.Id, field, source.SpriteRows);
                case "SpriteFrame": return PrefabOverride.SetInt(source.Id, field, source.SpriteFrame);
                case "FlipX": return PrefabOverride.SetBool(source.Id, field, source.FlipX);
                case "FlipY": return PrefabOverride.SetBool(source.Id, field, source.FlipY);
                case "LineThickness": return PrefabOverride.SetFloat(source.Id, field, source.LineThickness);
                case "PolygonSides": return PrefabOverride.SetInt(source.Id, field, source.PolygonSides);
                case "Text": return PrefabOverride.SetString(source.Id, field, source.Text);
                case "FontSize": return PrefabOverride.SetFloat(source.Id, field, source.FontSize);
                case "AnimationClipId": return PrefabOverride.SetInt(source.Id, field, source.AnimationClipId);
                case "AnimationAutoPlay": return PrefabOverride.SetBool(source.Id, field, source.AnimationAutoPlay);
                case "AnimationSpeed": return PrefabOverride.SetFloat(source.Id, field, source.AnimationSpeed);
                case "AudioClipId": return PrefabOverride.SetInt(source.Id, field, source.AudioClipId);
                case "AudioEnabled": return PrefabOverride.SetBool(source.Id, field, source.AudioEnabled);
                case "AudioSpatial": return PrefabOverride.SetBool(source.Id, field, source.AudioSpatial);
                case "AudioPlayOnStart": return PrefabOverride.SetBool(source.Id, field, source.AudioPlayOnStart);
                case "AudioVolume": return PrefabOverride.SetFloat(source.Id, field, source.AudioVolume);
                case "AudioMaxDistance": return PrefabOverride.SetFloat(source.Id, field, source.AudioMaxDistance);
                default: return null;
            }
        }

        /// <summary>Returns a deterministic string description of a field value.</summary>
        public static string Describe(SceneObject source, string field)
        {
            PrefabOverride value = Capture(source, field);
            if (value == null)
            {
                return "<unknown>";
            }

            return field switch
            {
                "Color" => string.Format(CultureInfo.InvariantCulture, "{0:0.###},{1:0.###},{2:0.###},{3:0.###}",
                    value.ColorValue.X, value.ColorValue.Y, value.ColorValue.Z, value.ColorValue.W),
                "Position" or "Velocity" => string.Format(CultureInfo.InvariantCulture, "{0:0.###},{1:0.###}",
                    value.VectorValue.X, value.VectorValue.Y),
                "Scale" or "Size" => string.Format(CultureInfo.InvariantCulture, "{0:0.###},{1:0.###}",
                    value.VectorValue.X, value.VectorValue.Y),
                _ => DescribeValue(value)
            };
        }

        /// <summary>
        /// Describes the value using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string DescribeValue(PrefabOverride value)
        {
            if (value.Field == "Layer" || value.Field == "SortingLayerId" || value.Field == "Order" ||
                value.Field == "MaterialId" || value.Field == "SpriteColumns" ||
                value.Field == "SpriteRows" || value.Field == "SpriteFrame" || value.Field == "PolygonSides" ||
                value.Field == "AnimationClipId" || value.Field == "AudioClipId")
            {
                return value.IntValue.ToString(CultureInfo.InvariantCulture);
            }

            if (value.Field == "Active" || value.Field == "Visible" || value.Field == "Locked" ||
                value.Field == "PhysicsEnabled" || value.Field == "Static" || value.Field == "IsTrigger" ||
                value.Field == "FixedRotation" || value.Field == "FlipX" || value.Field == "FlipY" ||
                value.Field == "AnimationAutoPlay" || value.Field == "AudioEnabled" ||
                value.Field == "AudioSpatial" || value.Field == "AudioPlayOnStart")
            {
                return value.BoolValue.ToString();
            }

            if (value.Field == "Name" || value.Field == "Shape" || value.Field == "Tag" ||
                value.Field == "Icon" || value.Field == "IconColor" || value.Field == "TexturePath" ||
                value.Field == "Text")
            {
                return value.StringValue ?? string.Empty;
            }

            return value.FloatValue.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>
    /// The resolved prefab extensions class
    /// </summary>
    internal static class ResolvedPrefabExtensions
    {
        /// <summary>
        /// Tries the get root or first using the specified prefab
        /// </summary>
        /// <param name="prefab">The prefab</param>
        /// <param name="root">The root</param>
        /// <returns>The bool</returns>
        public static bool TryGetRootOrFirst(this ResolvedPrefab prefab, out SceneObject root)
        {
            root = prefab.Find(prefab.RootLocalId);
            if (root == null && prefab.Objects.Count > 0)
            {
                root = prefab.Objects[0];
            }

            return root != null;
        }
    }
}
