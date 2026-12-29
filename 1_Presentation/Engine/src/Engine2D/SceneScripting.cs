using System;
using System.Collections.Generic;
using System.Globalization;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Typed field kinds exposed by a precompiled C# script component.</summary>
    public enum SceneScriptFieldKind
    {
        /// <summary>
        /// The string scene script field kind
        /// </summary>
        String,
        /// <summary>
        /// The int scene script field kind
        /// </summary>
        Int,
        /// <summary>
        /// The float scene script field kind
        /// </summary>
        Float,
        /// <summary>
        /// The bool scene script field kind
        /// </summary>
        Bool
    }

    /// <summary>Declarative field schema entry with stable name and optional numeric range.</summary>
    public sealed class SceneScriptFieldDefinition
    {
        /// <summary>Gets or sets the stable field name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the field kind.</summary>
        public SceneScriptFieldKind Kind { get; set; }

        /// <summary>Gets or sets the string default; also used as the canonical default for other kinds.</summary>
        public string DefaultValue { get; set; } = string.Empty;

        /// <summary>Gets or sets the minimum value for numeric fields.</summary>
        public float Min { get; set; } = float.NegativeInfinity;

        /// <summary>Gets or sets the maximum value for numeric fields.</summary>
        public float Max { get; set; } = float.PositiveInfinity;

        /// <summary>Creates a string field definition.</summary>
        public static SceneScriptFieldDefinition String(string name, string defaultValue = "") =>
            new SceneScriptFieldDefinition
            {
                Name = name,
                Kind = SceneScriptFieldKind.String,
                DefaultValue = defaultValue ?? string.Empty
            };

        /// <summary>Creates an integer field definition.</summary>
        public static SceneScriptFieldDefinition Int(string name, int defaultValue, int min = int.MinValue,
            int max = int.MaxValue) =>
            new SceneScriptFieldDefinition
            {
                Name = name,
                Kind = SceneScriptFieldKind.Int,
                DefaultValue = defaultValue.ToString(CultureInfo.InvariantCulture),
                Min = min,
                Max = max
            };

        /// <summary>Creates a float field definition.</summary>
        public static SceneScriptFieldDefinition Float(string name, float defaultValue,
            float min = float.NegativeInfinity, float max = float.PositiveInfinity) =>
            new SceneScriptFieldDefinition
            {
                Name = name,
                Kind = SceneScriptFieldKind.Float,
                DefaultValue = defaultValue.ToString("R", CultureInfo.InvariantCulture),
                Min = min,
                Max = max
            };

        /// <summary>Creates a boolean field definition.</summary>
        public static SceneScriptFieldDefinition Bool(string name, bool defaultValue) =>
            new SceneScriptFieldDefinition
            {
                Name = name,
                Kind = SceneScriptFieldKind.Bool,
                DefaultValue = defaultValue ? "true" : "false"
            };

        /// <summary>Creates a copy of the field definition.</summary>
        public SceneScriptFieldDefinition Clone() => new SceneScriptFieldDefinition
        {
            Name = Name, Kind = Kind, DefaultValue = DefaultValue, Min = Min, Max = Max
        };
    }

    /// <summary>A precompiled script type registered statically with a factory and field schema.</summary>
    public sealed class SceneScriptTypeDefinition
    {
        /// <summary>Gets or sets the stable script type id.</summary>
        public string TypeId { get; set; } = string.Empty;

        /// <summary>Gets or sets the schema version of the script type.</summary>
        public int Version { get; set; } = 1;

        /// <summary>Gets or sets the display name.</summary>
        public string DisplayName { get; set; } = "Script";

        /// <summary>Gets or sets the factory creating an isolated behaviour instance per attachment.</summary>
        public Func<SceneScriptBehaviour> Factory { get; set; }

        /// <summary>Gets the declared fields in registration order.</summary>
        public List<SceneScriptFieldDefinition> Fields { get; } = new List<SceneScriptFieldDefinition>();

        /// <summary>Adds a field definition fluently.</summary>
        public SceneScriptTypeDefinition AddField(SceneScriptFieldDefinition field)
        {
            Fields.Add(field ?? throw new ArgumentNullException(nameof(field)));
            return this;
        }

        /// <summary>Finds a field by name.</summary>
        public SceneScriptFieldDefinition FindField(string name)
        {
            for (int i = 0; i < Fields.Count; i++)
            {
                if (string.Equals(Fields[i].Name, name, StringComparison.Ordinal))
                {
                    return Fields[i];
                }
            }

            return null;
        }
    }

    /// <summary>Serializable script attachment stored on a scene object.</summary>
    public sealed class SceneScriptAttachment
    {
        /// <summary>Gets or sets the local stable attachment identifier inside the owning object.</summary>
        public int LocalId { get; set; }

        /// <summary>Gets or sets the registered script type id.</summary>
        public string TypeId { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the attachment is enabled.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Gets or sets typed field values keyed by stable field name.</summary>
        public Dictionary<string, SceneSaveValue> Fields { get; set; } =
            new Dictionary<string, SceneSaveValue>(StringComparer.Ordinal);

        /// <summary>Creates a deep copy of the attachment.</summary>
        public SceneScriptAttachment Clone()
        {
            SceneScriptAttachment clone = new SceneScriptAttachment
            {
                LocalId = LocalId,
                TypeId = TypeId,
                Enabled = Enabled,
                Fields = new Dictionary<string, SceneSaveValue>(StringComparer.Ordinal)
            };
            foreach (KeyValuePair<string, SceneSaveValue> pair in Fields)
            {
                clone.Fields[pair.Key] = pair.Value;
            }

            return clone;
        }
    }

    /// <summary>Static AOT-friendly registry of precompiled C# script components.</summary>
    public sealed class SceneScriptRegistry
    {
        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly Dictionary<string, SceneScriptTypeDefinition> _types =
            new Dictionary<string, SceneScriptTypeDefinition>(StringComparer.Ordinal);

        /// <summary>Gets the process-wide default registry used by runtimes without an explicit registry.</summary>
        public static SceneScriptRegistry Shared { get; } = new SceneScriptRegistry();

        /// <summary>Gets registered type ids sorted for stable diagnostics.</summary>
        public List<string> TypeIds
        {
            get
            {
                List<string> ids = new List<string>(_types.Keys);
                ids.Sort(StringComparer.Ordinal);
                return ids;
            }
        }

        /// <summary>Registers a script type definition; duplicate type ids fail unless replaced by unregistering first.</summary>
        public bool Register(SceneScriptTypeDefinition definition, out string error)
        {
            error = string.Empty;
            if (definition == null || string.IsNullOrWhiteSpace(definition.TypeId) || definition.Factory == null)
            {
                error = "Script type requires a non-empty TypeId and a factory.";
                return false;
            }

            if (definition.Version <= 0)
            {
                error = "Script type version must be positive.";
                return false;
            }

            if (_types.ContainsKey(definition.TypeId))
            {
                error = "Script type already registered: " + definition.TypeId;
                return false;
            }

            HashSet<string> fieldNames = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < definition.Fields.Count; i++)
            {
                SceneScriptFieldDefinition field = definition.Fields[i];
                if (field == null || string.IsNullOrWhiteSpace(field.Name))
                {
                    error = "Script field requires a non-empty name in " + definition.TypeId + ".";
                    return false;
                }

                if (!fieldNames.Add(field.Name))
                {
                    error = "Duplicate script field '" + field.Name + "' in " + definition.TypeId + ".";
                    return false;
                }

                if (!IsDefaultValid(field))
                {
                    error = "Invalid default value for field '" + field.Name + "' in " + definition.TypeId + ".";
                    return false;
                }
            }

            _types[definition.TypeId] = definition;
            return true;
        }

        /// <summary>Removes a registered script type.</summary>
        public bool Unregister(string typeId) => !string.IsNullOrEmpty(typeId) && _types.Remove(typeId);

        /// <summary>Finds a script type definition or null.</summary>
        public SceneScriptTypeDefinition Find(string typeId) =>
            !string.IsNullOrEmpty(typeId) && _types.TryGetValue(typeId, out SceneScriptTypeDefinition definition)
                ? definition
                : null;

        /// <summary>Creates a new behaviour instance using the registered factory.</summary>
        public SceneScriptBehaviour Create(string typeId, out SceneScriptTypeDefinition definition)
        {
            definition = Find(typeId);
            return definition?.Factory();
        }

        /// <summary>Attaches a script to a scene object with field defaults and a stable local id.</summary>
        public bool TryAttach(SceneObject owner, string typeId, out SceneScriptAttachment attachment, out string error)
        {
            attachment = null;
            error = string.Empty;
            if (owner == null)
            {
                error = "Script owner is null.";
                return false;
            }

            SceneScriptTypeDefinition definition = Find(typeId);
            if (definition == null)
            {
                error = "Unknown script type: " + typeId;
                return false;
            }

            int nextLocalId = 1;
            for (int i = 0; i < owner.Scripts.Count; i++)
            {
                if (owner.Scripts[i] != null && owner.Scripts[i].LocalId >= nextLocalId)
                {
                    nextLocalId = owner.Scripts[i].LocalId + 1;
                }
            }

            attachment = new SceneScriptAttachment
            {
                LocalId = nextLocalId,
                TypeId = definition.TypeId,
                Enabled = true
            };
            ApplyDefaults(definition, attachment);
            owner.Scripts.Add(attachment);
            return true;
        }

        /// <summary>Removes a script attachment from an object.</summary>
        public bool Remove(SceneObject owner, int localId)
        {
            if (owner == null)
            {
                return false;
            }

            for (int i = 0; i < owner.Scripts.Count; i++)
            {
                if (owner.Scripts[i] != null && owner.Scripts[i].LocalId == localId)
                {
                    owner.Scripts.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Validates that an attachment references a known type and has valid typed field values.</summary>
        public bool TryValidateAttachment(SceneScriptAttachment attachment, out string error)
        {
            error = string.Empty;
            if (attachment == null)
            {
                error = "Attachment is null.";
                return false;
            }

            SceneScriptTypeDefinition definition = Find(attachment.TypeId);
            if (definition == null)
            {
                error = "Unknown script type: " + attachment.TypeId;
                return false;
            }

            foreach (SceneScriptFieldDefinition field in definition.Fields)
            {
                if (!attachment.Fields.TryGetValue(field.Name, out SceneSaveValue value))
                {
                    error = "Missing field '" + field.Name + "' for script " + attachment.TypeId + ".";
                    return false;
                }

                if (!ValidateValue(field, value, out error))
                {
                    return false;
                }
            }

            foreach (string key in attachment.Fields.Keys)
            {
                if (definition.FindField(key) == null)
                {
                    error = "Unknown field '" + key + "' for script " + attachment.TypeId + ".";
                    return false;
                }
            }

            return true;
        }

        /// <summary>Validates and assigns a typed field value with range checks.</summary>
        public bool TrySetField(SceneScriptAttachment attachment, string fieldName, SceneSaveValue value,
            out string error)
        {
            error = string.Empty;
            if (attachment == null)
            {
                error = "Attachment is null.";
                return false;
            }

            SceneScriptTypeDefinition definition = Find(attachment.TypeId);
            if (definition == null)
            {
                error = "Unknown script type: " + attachment.TypeId;
                return false;
            }

            SceneScriptFieldDefinition field = definition.FindField(fieldName);
            if (field == null)
            {
                error = "Unknown field '" + fieldName + "' for script " + attachment.TypeId + ".";
                return false;
            }

            if (!ValidateValue(field, value, out error))
            {
                return false;
            }

            attachment.Fields[field.Name] = value;
            return true;
        }

        /// <summary>
        /// Applies the defaults using the specified definition
        /// </summary>
        /// <param name="definition">The definition</param>
        /// <param name="attachment">The attachment</param>
        private static void ApplyDefaults(SceneScriptTypeDefinition definition, SceneScriptAttachment attachment)
        {
            for (int i = 0; i < definition.Fields.Count; i++)
            {
                SceneScriptFieldDefinition field = definition.Fields[i];
                attachment.Fields[field.Name] = field.Kind switch
                {
                    SceneScriptFieldKind.Int => SceneSaveValue.Int(
                        int.Parse(field.DefaultValue, CultureInfo.InvariantCulture)),
                    SceneScriptFieldKind.Float => SceneSaveValue.Float(
                        float.Parse(field.DefaultValue, NumberStyles.Float, CultureInfo.InvariantCulture)),
                    SceneScriptFieldKind.Bool => SceneSaveValue.Bool(bool.Parse(field.DefaultValue)),
                    _ => SceneSaveValue.String(field.DefaultValue)
                };
            }
        }

        /// <summary>
        /// Ises the default valid using the specified field
        /// </summary>
        /// <param name="field">The field</param>
        /// <returns>The bool</returns>
        private static bool IsDefaultValid(SceneScriptFieldDefinition field)
        {
            SceneSaveValue value = field.Kind switch
            {
                SceneScriptFieldKind.Int => int.TryParse(field.DefaultValue, NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out int i) ? SceneSaveValue.Int(i) : default,
                SceneScriptFieldKind.Float => float.TryParse(field.DefaultValue, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out float f) ? SceneSaveValue.Float(f) : default,
                SceneScriptFieldKind.Bool => bool.TryParse(field.DefaultValue, out bool b)
                    ? SceneSaveValue.Bool(b)
                    : default,
                _ => SceneSaveValue.String(field.DefaultValue ?? string.Empty)
            };
            return ValidateValue(field, value, out _);
        }

        /// <summary>
        /// Validates the value using the specified field
        /// </summary>
        /// <param name="field">The field</param>
        /// <param name="value">The value</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool ValidateValue(SceneScriptFieldDefinition field, SceneSaveValue value, out string error)
        {
            error = string.Empty;
            if (field.Kind == SceneScriptFieldKind.String)
            {
                if (value.Kind != SceneSaveValueKind.String)
                {
                    error = "Field '" + field.Name + "' expects a string value.";
                    return false;
                }

                return true;
            }

            if (field.Kind == SceneScriptFieldKind.Int)
            {
                if (value.Kind != SceneSaveValueKind.Int ||
                    !int.TryParse(value.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intValue))
                {
                    error = "Field '" + field.Name + "' expects an integer value.";
                    return false;
                }

                if (intValue < field.Min || intValue > field.Max)
                {
                    error = "Field '" + field.Name + "' value " + intValue + " is outside [" + field.Min + ", " +
                            field.Max + "].";
                    return false;
                }

                return true;
            }

            if (field.Kind == SceneScriptFieldKind.Float)
            {
                if (value.Kind != SceneSaveValueKind.Float ||
                    !float.TryParse(value.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out float floatValue) ||
                    float.IsNaN(floatValue) || float.IsInfinity(floatValue))
                {
                    error = "Field '" + field.Name + "' expects a finite float value.";
                    return false;
                }

                if (floatValue < field.Min || floatValue > field.Max)
                {
                    error = "Field '" + field.Name + "' value " + floatValue + " is outside [" + field.Min + ", " +
                            field.Max + "].";
                    return false;
                }

                return true;
            }

            if (value.Kind != SceneSaveValueKind.Bool ||
                !bool.TryParse(value.Text, out _))
            {
                error = "Field '" + field.Name + "' expects a boolean value.";
                return false;
            }

            return true;
        }
    }

    /// <summary>Execution context passed to a precompiled C# script behaviour.</summary>
    public sealed class SceneScriptContext
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SceneScriptContext"/> class
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="owner">The owner</param>
        /// <param name="attachment">The attachment</param>
        internal SceneScriptContext(SceneRuntime runtime, SceneObject owner, SceneScriptAttachment attachment)
        {
            Runtime = runtime;
            Owner = owner;
            Attachment = attachment;
        }

        /// <summary>Gets the owning runtime.</summary>
        public SceneRuntime Runtime { get; }

        /// <summary>Gets the owning scene object.</summary>
        public SceneObject Owner { get; }

        /// <summary>Gets the persistent script attachment.</summary>
        public SceneScriptAttachment Attachment { get; }

        /// <summary>Gets the runtime typed event bus.</summary>
        public SceneEventBus Events => Runtime.Events;

        /// <summary>Gets the runtime scheduler for deferred callbacks.</summary>
        public SceneScriptScheduler Scheduler => Runtime.Scheduler;

        /// <summary>Gets the current callback phase name.</summary>
        public string Phase { get; internal set; } = string.Empty;

        /// <summary>Gets the delta time supplied to the current update callback.</summary>
        public float DeltaTime { get; internal set; }

        /// <summary>Finds an object by id or returns null when destroyed/missing.</summary>
        public SceneObject FindObject(int id) => Runtime.Scene.FindObject(id);

        /// <summary>Requests deferred destruction of an object at the step barrier.</summary>
        public void RequestDestroy(int objectId = 0) =>
            Runtime.CSharpScripts.RequestDestroy(objectId <= 0 ? Owner.Id : objectId);

        /// <summary>Requests deferred destruction of this behaviour's owner.</summary>
        public void DestroyOwner() => RequestDestroy(Owner.Id);

        /// <summary>Requests toggling an object's active state immediately (a structural-safe field).</summary>
        public bool SetActive(int objectId, bool active)
        {
            SceneObject target = Runtime.Scene.FindObject(objectId);
            if (target == null)
            {
                return false;
            }

            target.Active = active;
            return true;
        }

        /// <summary>Reads a script field as integer.</summary>
        public int GetInt(string field, int fallback = 0) =>
            Attachment.Fields.TryGetValue(field, out SceneSaveValue value) ? value.AsInt(fallback) : fallback;

        /// <summary>Writes a script field as integer through registry validation.</summary>
        public bool SetInt(string field, int value) =>
            TrySetField(field, SceneSaveValue.Int(value));

        /// <summary>Reads a script field as float.</summary>
        public float GetFloat(string field, float fallback = 0f) =>
            Attachment.Fields.TryGetValue(field, out SceneSaveValue value) ? value.AsFloat(fallback) : fallback;

        /// <summary>Writes a script field as float through registry validation.</summary>
        public bool SetFloat(string field, float value) =>
            TrySetField(field, SceneSaveValue.Float(value));

        /// <summary>Reads a script field as boolean.</summary>
        public bool GetBool(string field, bool fallback = false) =>
            Attachment.Fields.TryGetValue(field, out SceneSaveValue value) ? value.AsBool(fallback) : fallback;

        /// <summary>Writes a script field as boolean through registry validation.</summary>
        public bool SetBool(string field, bool value) =>
            TrySetField(field, SceneSaveValue.Bool(value));

        /// <summary>Reads a script field as string.</summary>
        public string GetString(string field, string fallback = "") =>
            Attachment.Fields.TryGetValue(field, out SceneSaveValue value) ? value.AsString(fallback) : fallback;

        /// <summary>Writes a script field as string through registry validation.</summary>
        public bool SetString(string field, string value) =>
            TrySetField(field, SceneSaveValue.String(value));

        /// <summary>
        /// Tries the set field using the specified field
        /// </summary>
        /// <param name="field">The field</param>
        /// <param name="value">The value</param>
        /// <returns>The bool</returns>
        private bool TrySetField(string field, SceneSaveValue value) =>
            Runtime.CSharpScripts.Registry.TrySetField(Attachment, field, value, out _);
    }

    /// <summary>Base class for precompiled C# gameplay script components.</summary>
    public abstract class SceneScriptBehaviour
    {
        /// <summary>Gets the execution context assigned when the script instance is created.</summary>
        public SceneScriptContext Context { get; internal set; }

        /// <summary>Gets the owning scene object.</summary>
        protected SceneObject Owner => Context.Owner;

        /// <summary>Gets the runtime.</summary>
        protected SceneRuntime Runtime => Context.Runtime;

        /// <summary>Called once when the instance is created.</summary>
        public virtual void OnCreate()
        {
        }

        /// <summary>Called whenever the attachment becomes active.</summary>
        public virtual void OnEnable()
        {
        }

        /// <summary>Called once per activation cycle before the first fixed/update callback.</summary>
        public virtual void OnStart()
        {
        }

        /// <summary>Called once per simulation step before variable updates.</summary>
        public virtual void OnFixedUpdate(float deltaTime)
        {
        }

        /// <summary>Called once per simulation step.</summary>
        public virtual void OnUpdate(float deltaTime)
        {
        }

        /// <summary>Called once per simulation step after update callbacks.</summary>
        public virtual void OnLateUpdate(float deltaTime)
        {
        }

        /// <summary>Called when the attachment/owner becomes inactive or is removed.</summary>
        public virtual void OnDisable()
        {
        }

        /// <summary>Called once when the instance is destroyed.</summary>
        public virtual void OnDestroy()
        {
        }

        /// <summary>Subscribes a typed event handler scoped to the owning object's lifetime.</summary>
        protected IDisposable Subscribe<T>(Action<T> handler) =>
            Context.Events.Subscribe(Owner.Id, handler);
    }

    /// <summary>A recorded runtime error from a script callback.</summary>
    public sealed class SceneScriptError
    {
        /// <summary>Gets or sets the entity identifier.</summary>
        public int ObjectId { get; set; }

        /// <summary>Gets or sets the script type id.</summary>
        public string TypeId { get; set; } = string.Empty;

        /// <summary>Gets or sets the callback phase.</summary>
        public string Phase { get; set; } = string.Empty;

        /// <summary>Gets or sets the exception message.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Gets or sets the exception type name.</summary>
        public string ExceptionType { get; set; } = string.Empty;

        /// <summary>Gets or sets the captured stack trace, when available.</summary>
        public string StackTrace { get; set; } = string.Empty;
    }

    /// <summary>Policy applied when a script callback throws an exception.</summary>
    public enum SceneScriptErrorPolicy
    {
        /// <summary>
        /// The log and continue scene script error policy
        /// </summary>
        LogAndContinue,
        /// <summary>
        /// The disable script scene script error policy
        /// </summary>
        DisableScript,
        /// <summary>
        /// The stop runtime scene script error policy
        /// </summary>
        StopRuntime
    }

    /// <summary>Executes precompiled C# script behaviours with ordered lifecycle, error isolation and deferred destruction.</summary>
    public sealed class SceneScriptSystem : IDisposable
    {
        /// <summary>
        /// The script instance class
        /// </summary>
        private sealed class ScriptInstance
        {
            /// <summary>
            /// The behaviour
            /// </summary>
            public SceneScriptBehaviour Behaviour;
            /// <summary>
            /// The owner
            /// </summary>
            public SceneObject Owner;
            /// <summary>
            /// The attachment
            /// </summary>
            public SceneScriptAttachment Attachment;
            /// <summary>
            /// The enabled
            /// </summary>
            public bool Enabled;
            /// <summary>
            /// The started
            /// </summary>
            public bool Started;
            /// <summary>
            /// The disposed
            /// </summary>
            public bool Disposed;
        }

        /// <summary>
        /// The script instance
        /// </summary>
        private readonly Dictionary<(int ObjectId, int LocalId), ScriptInstance> _instances =
            new Dictionary<(int, int), ScriptInstance>();
        /// <summary>
        /// The hash set
        /// </summary>
        private readonly HashSet<int> _pendingDestroy = new HashSet<int>();
        /// <summary>
        /// The scene script error
        /// </summary>
        private readonly List<SceneScriptError> _errors = new List<SceneScriptError>();
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>Initializes the script system with a registry.</summary>
        public SceneScriptSystem(SceneScriptRegistry registry)
        {
            Registry = registry ?? SceneScriptRegistry.Shared;
            Scheduler = new SceneScriptScheduler();
        }

        /// <summary>Gets the registry used to create behaviours.</summary>
        public SceneScriptRegistry Registry { get; }

        /// <summary>Gets the frame/tick scheduler owned by this script system.</summary>
        public SceneScriptScheduler Scheduler { get; }

        /// <summary>Gets or sets the exception handling policy.</summary>
        public SceneScriptErrorPolicy ErrorPolicy { get; set; } = SceneScriptErrorPolicy.DisableScript;

        /// <summary>Gets whether execution stopped due to an error under <see cref="SceneScriptErrorPolicy.StopRuntime" />.</summary>
        public bool Stopped { get; private set; }

        /// <summary>Gets all recorded script errors in order.</summary>
        public IReadOnlyList<SceneScriptError> Errors => _errors;

        /// <summary>Gets the most recent script error or null.</summary>
        public SceneScriptError LastError => _errors.Count > 0 ? _errors[_errors.Count - 1] : null;

        /// <summary>Gets the number of live script instances.</summary>
        public int InstanceCount => _instances.Count;

        /// <summary>Gets the number of update callbacks executed during the last step.</summary>
        public int LastUpdatedScripts { get; private set; }

        /// <summary>Requests deferred destruction of a scene object at the next safe barrier.</summary>
        public void RequestDestroy(int objectId)
        {
            if (objectId > 0)
            {
                _pendingDestroy.Add(objectId);
            }
        }

        /// <summary>Runs lifecycle, fixed/update/late callbacks, destruction barrier, scheduler and events for one step.</summary>
        public void Step(SceneRuntime runtime, float deltaTime)
        {
            LastUpdatedScripts = 0;
            if (_disposed || runtime == null || runtime.Scene == null || Stopped)
            {
                return;
            }

            float dt = EngineMathF.Max(0f, deltaTime);
            SyncLifecycle(runtime, dt);
            if (Stopped)
            {
                return;
            }

            List<ScriptInstance> snapshot = new List<ScriptInstance>(_instances.Values);
            snapshot.Sort((a, b) =>
            {
                int owner = a.Owner.Id.CompareTo(b.Owner.Id);
                return owner != 0 ? owner : a.Attachment.LocalId.CompareTo(b.Attachment.LocalId);
            });

            for (int i = 0; i < snapshot.Count && !Stopped; i++)
            {
                ScriptInstance instance = snapshot[i];
                if (!instance.Enabled || instance.Disposed || _pendingDestroy.Contains(instance.Owner.Id))
                {
                    continue;
                }

                Invoke(instance, "FixedUpdate", dt, () => instance.Behaviour.OnFixedUpdate(dt));
            }

            for (int i = 0; i < snapshot.Count && !Stopped; i++)
            {
                ScriptInstance instance = snapshot[i];
                if (!instance.Enabled || instance.Disposed || _pendingDestroy.Contains(instance.Owner.Id))
                {
                    continue;
                }

                Invoke(instance, "Update", dt, () => instance.Behaviour.OnUpdate(dt));
                LastUpdatedScripts++;
            }

            for (int i = 0; i < snapshot.Count && !Stopped; i++)
            {
                ScriptInstance instance = snapshot[i];
                if (!instance.Enabled || instance.Disposed || _pendingDestroy.Contains(instance.Owner.Id))
                {
                    continue;
                }

                Invoke(instance, "LateUpdate", dt, () => instance.Behaviour.OnLateUpdate(dt));
            }

            ProcessDestructionBarrier(runtime);
            Scheduler.Step(dt);
            ProcessDestructionBarrier(runtime);
            runtime.Events.FlushDeferred();
        }

        /// <summary>Disables and destroys every live script instance and clears runtime state.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            List<ScriptInstance> instances = new List<ScriptInstance>(_instances.Values);
            _instances.Clear();
            for (int i = 0; i < instances.Count; i++)
            {
                ScriptInstance instance = instances[i];
                if (instance.Disposed)
                {
                    continue;
                }

                if (instance.Enabled)
                {
                    SafeInvokeNoContext(instance, "Disable", instance.Behaviour.OnDisable);
                    instance.Enabled = false;
                }

                SafeInvokeNoContext(instance, "Destroy", instance.Behaviour.OnDestroy);
                instance.Disposed = true;
            }

            Scheduler.Clear();
            _pendingDestroy.Clear();
            _disposed = true;
        }

        /// <summary>
        /// Syncs the lifecycle using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="dt">The dt</param>
        private void SyncLifecycle(SceneRuntime runtime, float dt)
        {
            HashSet<(int, int)> aliveKeys = new HashSet<(int, int)>();
            for (int o = 0; o < runtime.Scene.Objects.Count; o++)
            {
                SceneObject owner = runtime.Scene.Objects[o];
                if (owner == null)
                {
                    continue;
                }

                for (int s = 0; s < owner.Scripts.Count; s++)
                {
                    SceneScriptAttachment attachment = owner.Scripts[s];
                    if (attachment == null)
                    {
                        continue;
                    }

                    (int, int) key = (owner.Id, attachment.LocalId);
                    aliveKeys.Add(key);
                    if (!_instances.TryGetValue(key, out ScriptInstance instance))
                    {
                        SceneScriptTypeDefinition definition = Registry.Find(attachment.TypeId);
                        if (definition == null)
                        {
                            _errors.Add(new SceneScriptError
                            {
                                ObjectId = owner.Id,
                                TypeId = attachment.TypeId,
                                Phase = "Create",
                                Message = "Script type not registered; attachment preserved read-only.",
                                ExceptionType = "UnknownScriptType"
                            });
                            attachment.Enabled = false;
                            continue;
                        }

                        SceneScriptBehaviour behaviour = definition.Factory();
                        if (behaviour == null)
                        {
                            continue;
                        }

                        instance = new ScriptInstance
                        {
                            Behaviour = behaviour,
                            Owner = owner,
                            Attachment = attachment
                        };
                        behaviour.Context = new SceneScriptContext(runtime, owner, attachment);
                        _instances[key] = instance;
                        Invoke(instance, "Create", dt, behaviour.OnCreate);
                        if (Stopped)
                        {
                            return;
                        }
                    }

                    bool shouldBeEnabled = attachment.Enabled &&
                                           SceneHierarchy.IsActiveInHierarchy(runtime.Scene, owner) &&
                                           !_pendingDestroy.Contains(owner.Id);
                    if (shouldBeEnabled && !instance.Enabled)
                    {
                        instance.Enabled = true;
                        Invoke(instance, "Enable", dt, instance.Behaviour.OnEnable);
                        if (Stopped)
                        {
                            return;
                        }
                    }
                    else if (!shouldBeEnabled && instance.Enabled)
                    {
                        instance.Enabled = false;
                        Invoke(instance, "Disable", dt, instance.Behaviour.OnDisable);
                        if (Stopped)
                        {
                            return;
                        }
                    }

                    if (instance.Enabled && !instance.Started)
                    {
                        instance.Started = true;
                        Invoke(instance, "Start", dt, instance.Behaviour.OnStart);
                        if (Stopped)
                        {
                            return;
                        }
                    }
                }
            }

            List<(int ObjectId, int LocalId)> removeKeys = new List<(int, int)>();
            foreach (KeyValuePair<(int ObjectId, int LocalId), ScriptInstance> pair in _instances)
            {
                if (!aliveKeys.Contains(pair.Key))
                {
                    removeKeys.Add(pair.Key);
                }
            }

            for (int i = 0; i < removeKeys.Count; i++)
            {
                ScriptInstance instance = _instances[removeKeys[i]];
                DestroyInstance(instance, dt);
                _instances.Remove(removeKeys[i]);
            }
        }

        /// <summary>
        /// Processes the destruction barrier using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        private void ProcessDestructionBarrier(SceneRuntime runtime)
        {
            if (_pendingDestroy.Count == 0)
            {
                return;
            }

            List<int> objectIds = new List<int>(_pendingDestroy);
            objectIds.Sort();
            _pendingDestroy.Clear();
            for (int i = 0; i < objectIds.Count; i++)
            {
                int objectId = objectIds[i];
                SceneObject target = runtime.Scene.FindObject(objectId);
                List<(int, int)> keys = new List<(int, int)>();
                foreach (KeyValuePair<(int ObjectId, int LocalId), ScriptInstance> pair in _instances)
                {
                    if (pair.Key.ObjectId == objectId)
                    {
                        keys.Add(pair.Key);
                    }
                }

                for (int k = 0; k < keys.Count; k++)
                {
                    ScriptInstance instance = _instances[keys[k]];
                    DestroyInstance(instance, 0f);
                    _instances.Remove(keys[k]);
                }

                runtime.Scheduler.CancelOwner(objectId);
                runtime.Events.DisposeOwner(objectId);
                if (target != null)
                {
                    runtime.Scene.Objects.Remove(target);
                }
            }
        }

        /// <summary>
        /// Destroys the instance using the specified instance
        /// </summary>
        /// <param name="instance">The instance</param>
        /// <param name="dt">The dt</param>
        private void DestroyInstance(ScriptInstance instance, float dt)
        {
            if (instance.Disposed)
            {
                return;
            }

            if (instance.Enabled)
            {
                instance.Enabled = false;
                Invoke(instance, "Disable", dt, instance.Behaviour.OnDisable);
            }

            Invoke(instance, "Destroy", dt, instance.Behaviour.OnDestroy);
            instance.Disposed = true;
        }

        /// <summary>
        /// Invokes the instance
        /// </summary>
        /// <param name="instance">The instance</param>
        /// <param name="phase">The phase</param>
        /// <param name="dt">The dt</param>
        /// <param name="callback">The callback</param>
        private void Invoke(ScriptInstance instance, string phase, float dt, Action callback)
        {
            if (Stopped || instance.Disposed)
            {
                return;
            }

            instance.Behaviour.Context.Phase = phase;
            instance.Behaviour.Context.DeltaTime = dt;
            try
            {
                callback();
            }
            catch (Exception exception)
            {
                RecordError(instance, phase, exception);
                if (ErrorPolicy == SceneScriptErrorPolicy.DisableScript)
                {
                    instance.Attachment.Enabled = false;
                    if (instance.Enabled)
                    {
                        instance.Enabled = false;
                        SafeInvokeNoContext(instance, "Disable", instance.Behaviour.OnDisable);
                    }
                }
                else if (ErrorPolicy == SceneScriptErrorPolicy.StopRuntime)
                {
                    Stopped = true;
                }
            }
        }

        /// <summary>
        /// Safes the invoke no context using the specified instance
        /// </summary>
        /// <param name="instance">The instance</param>
        /// <param name="phase">The phase</param>
        /// <param name="callback">The callback</param>
        private void SafeInvokeNoContext(ScriptInstance instance, string phase, Action callback)
        {
            try
            {
                if (instance.Behaviour.Context != null)
                {
                    instance.Behaviour.Context.Phase = phase;
                }

                callback();
            }
            catch (Exception exception)
            {
                RecordError(instance, phase, exception);
            }
        }

        /// <summary>
        /// Records the error using the specified instance
        /// </summary>
        /// <param name="instance">The instance</param>
        /// <param name="phase">The phase</param>
        /// <param name="exception">The exception</param>
        private void RecordError(ScriptInstance instance, string phase, Exception exception)
        {
            SceneScriptError error = new SceneScriptError
            {
                ObjectId = instance.Owner != null ? instance.Owner.Id : 0,
                TypeId = instance.Attachment != null ? instance.Attachment.TypeId : string.Empty,
                Phase = phase,
                Message = exception.Message,
                ExceptionType = EngineExceptionNames.GetTypeName(exception),
                StackTrace = exception.StackTrace ?? string.Empty
            };
            _errors.Add(error);
            EngineDiagnostics.Error("Scripting", "SCRIPT_CALLBACK_ERROR", error.Message, exception,
                "object=" + error.ObjectId + " type=" + error.TypeId + " phase=" + phase);
        }
    }

    /// <summary>A cancellable scheduler task scoped to an owner entity.</summary>
    public sealed class SceneScriptTask : IDisposable
    {
        /// <summary>
        /// The scheduler
        /// </summary>
        private readonly SceneScriptScheduler _scheduler;

        /// <summary>
        /// Initializes a new instance of the <see cref="SceneScriptTask"/> class
        /// </summary>
        /// <param name="scheduler">The scheduler</param>
        /// <param name="ownerId">The owner id</param>
        /// <param name="ticks">The ticks</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="callback">The callback</param>
        internal SceneScriptTask(SceneScriptScheduler scheduler, int ownerId, int ticks, float seconds,
            Action callback)
        {
            _scheduler = scheduler;
            OwnerId = ownerId;
            RemainingTicks = ticks;
            RemainingSeconds = seconds;
            Callback = callback;
        }

        /// <summary>Gets the owning entity identifier.</summary>
        public int OwnerId { get; }

        /// <summary>Gets the remaining tick count.</summary>
        public int RemainingTicks { get; internal set; }

        /// <summary>Gets the remaining seconds.</summary>
        public float RemainingSeconds { get; internal set; }

        /// <summary>Gets whether the task was cancelled.</summary>
        public bool Cancelled { get; private set; }

        /// <summary>Gets whether the task completed.</summary>
        public bool Completed { get; internal set; }

        /// <summary>Gets the callback to execute on completion.</summary>
        public Action Callback { get; }

        /// <summary>Cancels the task if still pending.</summary>
        public void Cancel()
        {
            if (Completed || Cancelled)
            {
                return;
            }

            Cancelled = true;
            _scheduler.Remove(this);
        }

        /// <summary>Disposes the task, cancelling it when pending.</summary>
        public void Dispose() => Cancel();
    }

    /// <summary>Owner-scoped wait-tick and wait-seconds scheduler driven by runtime steps.</summary>
    public sealed class SceneScriptScheduler
    {
        /// <summary>
        /// The scene script task
        /// </summary>
        private readonly List<SceneScriptTask> _tasks = new List<SceneScriptTask>();

        /// <summary>Gets the number of pending tasks.</summary>
        public int PendingCount => _tasks.Count;

        /// <summary>Schedules a callback after the given number of step ticks.</summary>
        public SceneScriptTask AfterTicks(int ownerId, int ticks, Action callback)
        {
            SceneScriptTask task = new SceneScriptTask(this, ownerId, EngineMath.Max(1, ticks), float.PositiveInfinity,
                callback);
            if (ticks <= 0)
            {
                task.Completed = true;
                Execute(task);
                return task;
            }

            _tasks.Add(task);
            return task;
        }

        /// <summary>Schedules a callback after the given scaled simulation seconds.</summary>
        public SceneScriptTask AfterSeconds(int ownerId, float seconds, Action callback)
        {
            SceneScriptTask task = new SceneScriptTask(this, ownerId, int.MaxValue, EngineMathF.Max(0f, seconds), callback);
            if (seconds <= 0f)
            {
                task.RemainingTicks = 0;
                task.Completed = true;
                Execute(task);
                return task;
            }

            task.RemainingTicks = 0;
            _tasks.Add(task);
            return task;
        }

        /// <summary>Cancels and removes all tasks owned by an entity.</summary>
        public int CancelOwner(int ownerId)
        {
            int count = 0;
            List<SceneScriptTask> snapshot = new List<SceneScriptTask>(_tasks);
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (snapshot[i].OwnerId == ownerId)
                {
                    snapshot[i].Cancel();
                    count++;
                }
            }

            return count;
        }

        /// <summary>Advances pending tasks and executes callbacks that became due.</summary>
        public void Step(float deltaTime)
        {
            if (_tasks.Count == 0)
            {
                return;
            }

            List<SceneScriptTask> due = new List<SceneScriptTask>();
            List<SceneScriptTask> snapshot = new List<SceneScriptTask>(_tasks);
            for (int i = 0; i < snapshot.Count; i++)
            {
                SceneScriptTask task = snapshot[i];
                if (task.Cancelled || task.Completed)
                {
                    continue;
                }

                if (task.RemainingTicks > 0 && task.RemainingTicks < int.MaxValue)
                {
                    task.RemainingTicks--;
                    if (task.RemainingTicks <= 0)
                    {
                        task.Completed = true;
                        due.Add(task);
                    }
                }
                else if (!float.IsPositiveInfinity(task.RemainingSeconds))
                {
                    task.RemainingSeconds -= EngineMathF.Max(0f, deltaTime);
                    if (task.RemainingSeconds <= 0.0001f)
                    {
                        task.Completed = true;
                        due.Add(task);
                    }
                }
            }

            for (int i = 0; i < due.Count; i++)
            {
                _tasks.Remove(due[i]);
            }

            for (int i = 0; i < due.Count; i++)
            {
                if (!due[i].Cancelled)
                {
                    Execute(due[i]);
                }
            }
        }

        /// <summary>Cancels all pending tasks.</summary>
        public void Clear()
        {
            List<SceneScriptTask> snapshot = new List<SceneScriptTask>(_tasks);
            for (int i = 0; i < snapshot.Count; i++)
            {
                snapshot[i].Cancel();
            }

            _tasks.Clear();
        }

        /// <summary>
        /// Removes the task
        /// </summary>
        /// <param name="task">The task</param>
        internal void Remove(SceneScriptTask task)
        {
            _tasks.Remove(task);
        }

        /// <summary>
        /// Executes the task
        /// </summary>
        /// <param name="task">The task</param>
        private static void Execute(SceneScriptTask task)
        {
            try
            {
                task.Callback?.Invoke();
            }
            catch (Exception exception)
            {
                EngineDiagnostics.Error("Scheduling", "SCHEDULER_CALLBACK_FAILED",
                    "Scheduled callback failed for owner #" + task.OwnerId + ".", exception,
                    "owner=" + task.OwnerId);
            }
        }
    }

    /// <summary>Typed synchronous/deferred event channel subscription bound to an optional owner id.</summary>
    public sealed class SceneEventSubscription : IDisposable
    {
        /// <summary>
        /// The dispose
        /// </summary>
        private Action _dispose;

        /// <summary>
        /// Initializes a new instance of the <see cref="SceneEventSubscription"/> class
        /// </summary>
        /// <param name="dispose">The dispose</param>
        internal SceneEventSubscription(Action dispose)
        {
            _dispose = dispose;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Action dispose = _dispose;
            _dispose = null;
            dispose?.Invoke();
        }
    }

    /// <summary>Typed owner-scoped synchronous and deferred event bus using explicit generic channels.</summary>
    public sealed class SceneEventBus
    {
        /// <summary>
        /// The channel class
        /// </summary>
        private sealed class Channel<T>
        {
            /// <summary>
            /// The entry
            /// </summary>
            public readonly List<Entry> Entries = new List<Entry>();
        }

        /// <summary>
        /// The entry class
        /// </summary>
        private sealed class Entry
        {
            /// <summary>
            /// The owner id
            /// </summary>
            public int OwnerId;
            /// <summary>
            /// The handler
            /// </summary>
            public Action<object> Handler;
        }

        /// <summary>
        /// The type
        /// </summary>
        private readonly Dictionary<Type, object> _channels = new Dictionary<Type, object>();
        /// <summary>
        /// The action
        /// </summary>
        private readonly Dictionary<int, List<Action>> _ownerCleanup = new Dictionary<int, List<Action>>();
        /// <summary>
        /// The action
        /// </summary>
        private readonly List<Action> _deferred = new List<Action>();
        /// <summary>
        /// The flushing
        /// </summary>
        private bool _flushing;

        /// <summary>Gets the number of pending deferred emissions.</summary>
        public int PendingDeferredCount => _deferred.Count;

        /// <summary>Subscribes a typed handler optionally scoped to an owner entity.</summary>
        public SceneEventSubscription Subscribe<T>(int ownerId, Action<T> handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            Channel<T> channel = GetChannel<T>();
            Entry entry = new Entry
            {
                OwnerId = ownerId,
                Handler = value => handler((T)value)
            };
            channel.Entries.Add(entry);
            Action remove = () => channel.Entries.Remove(entry);
            if (ownerId != 0)
            {
                if (!_ownerCleanup.TryGetValue(ownerId, out List<Action> cleanup))
                {
                    cleanup = new List<Action>();
                    _ownerCleanup[ownerId] = cleanup;
                }

                cleanup.Add(remove);
            }

            return new SceneEventSubscription(remove);
        }

        /// <summary>Emits a typed event synchronously in insertion order.</summary>
        public int Emit<T>(T value)
        {
            if (!_channels.TryGetValue(typeof(T), out object raw) || raw is not Channel<T> channel)
            {
                return 0;
            }

            List<Entry> snapshot = new List<Entry>(channel.Entries);
            int invoked = 0;
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (!channel.Entries.Contains(snapshot[i]))
                {
                    continue;
                }

                try
                {
                    snapshot[i].Handler(value);
                    invoked++;
                }
                catch (Exception exception)
                {
                    EngineDiagnostics.Error("Events", "EVENT_HANDLER_FAILED",
                        "Event handler failed and was isolated.", exception,
                        "owner=" + snapshot[i].OwnerId);
                }
            }

            return invoked;
        }

        /// <summary>Queues a typed event for deferred emission during runtime flush.</summary>
        public void EmitDeferred<T>(T value)
        {
            _deferred.Add(() => Emit(value));
        }

        /// <summary>Flushes deferred events in FIFO order; reentrant flushes are ignored.</summary>
        public int FlushDeferred()
        {
            if (_flushing)
            {
                return 0;
            }

            _flushing = true;
            int processed = 0;
            try
            {
                while (_deferred.Count > 0)
                {
                    Action action = _deferred[0];
                    _deferred.RemoveAt(0);
                    try
                    {
                        action();
                        processed++;
                    }
                    catch (Exception exception)
                    {
                        EngineDiagnostics.Error("Events", "DEFERRED_EVENT_FAILED",
                            "Deferred event action failed and was isolated.", exception);
                    }
                }
            }
            finally
            {
                _flushing = false;
            }

            return processed;
        }

        /// <summary>Removes every subscription owned by an entity.</summary>
        public int DisposeOwner(int ownerId)
        {
            if (!_ownerCleanup.TryGetValue(ownerId, out List<Action> cleanup))
            {
                return 0;
            }

            _ownerCleanup.Remove(ownerId);
            int removed = 0;
            for (int i = cleanup.Count - 1; i >= 0; i--)
            {
                cleanup[i]();
                removed++;
            }

            return removed;
        }

        /// <summary>Clears all channels, owner cleanup lists and pending deferred events.</summary>
        public void Clear()
        {
            _channels.Clear();
            _ownerCleanup.Clear();
            _deferred.Clear();
        }

        /// <summary>
        /// Gets the channel
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <returns>A channel of t</returns>
        private Channel<T> GetChannel<T>()
        {
            if (!_channels.TryGetValue(typeof(T), out object raw))
            {
                Channel<T> channel = new Channel<T>();
                _channels[typeof(T)] = channel;
                return channel;
            }

            return (Channel<T>)raw;
        }
    }

    /// <summary>Scoped runtime service registry with singleton semantics per runtime.</summary>
    public sealed class SceneServiceRegistry
    {
        /// <summary>
        /// The type
        /// </summary>
        private readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        /// <summary>Registers a service singleton; returns false when an instance is already registered unless replacing.</summary>
        public bool Register<T>(T service, bool replace = false) where T : class
        {
            if (service == null)
            {
                throw new ArgumentNullException(nameof(service));
            }

            if (_services.ContainsKey(typeof(T)) && !replace)
            {
                return false;
            }

            _services[typeof(T)] = service;
            return true;
        }

        /// <summary>Gets a required service or throws an actionable error.</summary>
        public T Get<T>() where T : class
        {
            if (_services.TryGetValue(typeof(T), out object service))
            {
                return (T)service;
            }

            throw new InvalidOperationException("Service not registered.");
        }

        /// <summary>Tries to get an optional service.</summary>
        public bool TryGet<T>(out T service) where T : class
        {
            if (_services.TryGetValue(typeof(T), out object raw))
            {
                service = (T)raw;
                return true;
            }

            service = null;
            return false;
        }

        /// <summary>Removes a service.</summary>
        public bool Unregister<T>() where T : class => _services.Remove(typeof(T));

        /// <summary>Clears all services.</summary>
        public void Clear() => _services.Clear();
    }
}
