using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Kinds of devices that can provide input controls.</summary>
    public enum InputDeviceKind
    {
        /// <summary>
        /// The keyboard input device kind
        /// </summary>
        Keyboard,
        /// <summary>
        /// The mouse input device kind
        /// </summary>
        Mouse,
        /// <summary>
        /// The gamepad input device kind
        /// </summary>
        Gamepad
    }

    /// <summary>Semantic kind of an input action.</summary>
    public enum InputActionKind
    {
        /// <summary>
        /// The digital input action kind
        /// </summary>
        Digital,
        /// <summary>
        /// The axis input action kind
        /// </summary>
        Axis1D,
        /// <summary>
        /// The axis input action kind
        /// </summary>
        Axis2D
    }

    /// <summary>Kinds of modifier conditions attached to a binding.</summary>
    public enum InputModifierKind
    {
        /// <summary>
        /// The held input modifier kind
        /// </summary>
        Held,
        /// <summary>
        /// The not held input modifier kind
        /// </summary>
        NotHeld
    }

    /// <summary>A keyboard, mouse or gamepad control identified by a stable portable token.</summary>
    public readonly struct InputControl : IEquatable<InputControl>
    {
        /// <summary>Initializes a control token.</summary>
        public InputControl(InputDeviceKind device, int deviceId, string code, int axisDirection = 0)
        {
            Device = device;
            DeviceId = EngineMath.Max(0, deviceId);
            Code = string.IsNullOrWhiteSpace(code) ? string.Empty : code.Trim();
            AxisDirection = axisDirection < 0 ? -1 : axisDirection > 0 ? 1 : 0;
        }

        /// <summary>Gets the device family.</summary>
        public InputDeviceKind Device { get; }

        /// <summary>Gets the zero-based local device identifier (keyboard/mouse are always zero).</summary>
        public int DeviceId { get; }

        /// <summary>Gets the logical key, button or axis name.</summary>
        public string Code { get; }

        /// <summary>Gets the axis direction (-1, 0 or +1) for one-dimensional controls.</summary>
        public int AxisDirection { get; }

        /// <summary>Creates a keyboard control.</summary>
        public static InputControl Key(string key) => new InputControl(InputDeviceKind.Keyboard, 0, key);

        /// <summary>Creates a mouse button control.</summary>
        public static InputControl MouseButton(int button) =>
            new InputControl(InputDeviceKind.Mouse, 0, button.ToString(CultureInfo.InvariantCulture));

        /// <summary>Creates a gamepad button control.</summary>
        public static InputControl GamepadButton(int deviceId, int button) =>
            new InputControl(InputDeviceKind.Gamepad, deviceId, "button:" + button.ToString(CultureInfo.InvariantCulture));

        /// <summary>Creates a half-axis gamepad control.</summary>
        public static InputControl GamepadAxis(int deviceId, int axis, int direction) =>
            new InputControl(InputDeviceKind.Gamepad, deviceId,
                "axis:" + axis.ToString(CultureInfo.InvariantCulture),
                direction);

        /// <summary>Returns the stable token used for serialization and binding lookup.</summary>
        public string ToToken()
        {
            string family = Device switch
            {
                InputDeviceKind.Keyboard => "key",
                InputDeviceKind.Mouse => "mouse",
                _ => "pad:" + DeviceId.ToString(CultureInfo.InvariantCulture)
            };
            string suffix = Device == InputDeviceKind.Keyboard ? Code : Code;
            if (Device == InputDeviceKind.Gamepad && AxisDirection != 0)
            {
                suffix += AxisDirection > 0 ? ":+" : ":-";
            }

            return family + ":" + suffix;
        }

        /// <summary>Parses a token produced by <see cref="ToToken" />.</summary>
        public static bool TryParse(string token, out InputControl control)
        {
            control = default;
            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

            string[] parts = token.Trim().Split(':');
            if (parts.Length < 2)
            {
                return false;
            }

            if (string.Equals(parts[0], "key", StringComparison.OrdinalIgnoreCase))
            {
                control = Key(parts[1]);
                return control.Code.Length > 0;
            }

            if (string.Equals(parts[0], "mouse", StringComparison.OrdinalIgnoreCase))
            {
                control = new InputControl(InputDeviceKind.Mouse, 0, parts[1]);
                return control.Code.Length > 0;
            }

            if (string.Equals(parts[0], "pad", StringComparison.OrdinalIgnoreCase) && parts.Length >= 4)
            {
                if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int deviceId))
                {
                    return false;
                }

                if (string.Equals(parts[2], "button", StringComparison.OrdinalIgnoreCase))
                {
                    control = GamepadButton(deviceId, int.TryParse(parts[3], out int button) ? button : -1);
                    return control.Code != "button:-1";
                }

                if (string.Equals(parts[2], "axis", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int axis))
                {
                    int direction = parts.Length >= 5 && parts[4] == "-" ? -1 : 1;
                    control = GamepadAxis(deviceId, axis, direction);
                    return true;
                }
            }

            return false;
        }

        /// <inheritdoc />
        public bool Equals(InputControl other) =>
            Device == other.Device && DeviceId == other.DeviceId && AxisDirection == other.AxisDirection &&
            string.Equals(Code, other.Code, StringComparison.OrdinalIgnoreCase);

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is InputControl other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => HashCode.Combine(Device, DeviceId, AxisDirection,
            StringComparer.OrdinalIgnoreCase.GetHashCode(Code ?? string.Empty));

        /// <summary>Compares two controls for equality.</summary>
        public static bool operator ==(InputControl left, InputControl right) => left.Equals(right);

        /// <summary>Compares two controls for inequality.</summary>
        public static bool operator !=(InputControl left, InputControl right) => !left.Equals(right);

        /// <inheritdoc />
        public override string ToString() => ToToken();
    }

    /// <summary>A required or forbidden control while a binding is evaluated.</summary>
    public sealed class InputModifier
    {
        /// <summary>Gets or sets the modifier control token.</summary>
        public string Control { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the control must be held or released.</summary>
        public InputModifierKind Kind { get; set; } = InputModifierKind.Held;

        /// <summary>Creates the default modifier instance.</summary>
        public InputModifier Clone() => new InputModifier { Control = Control, Kind = Kind };
    }

    /// <summary>One binding between a control and a named action inside a context.</summary>
    public sealed class InputBinding
    {
        /// <summary>Gets or sets the control token.</summary>
        public string Control { get; set; } = string.Empty;

        /// <summary>Gets or sets the action name.</summary>
        public string Action { get; set; } = "Jump";

        /// <summary>Gets or sets the context name.</summary>
        public string Context { get; set; } = InputContext.DefaultName;

        /// <summary>Gets or sets the scalar multiplier applied to this binding.</summary>
        public float Scale { get; set; } = 1f;

        /// <summary>Gets or sets the optional device filter (-1 means any device of the control family).</summary>
        public int DeviceId { get; set; } = -1;

        /// <summary>Gets or sets the modifier requirements.</summary>
        public List<InputModifier> Modifiers { get; set; } = new List<InputModifier>();

        /// <summary>Creates a deep copy of the binding.</summary>
        public InputBinding Clone()
        {
            InputBinding clone = new InputBinding
            {
                Control = Control,
                Action = Action,
                Context = Context,
                Scale = Scale,
                DeviceId = DeviceId,
                Modifiers = new List<InputModifier>(Modifiers.Count)
            };
            for (int i = 0; i < Modifiers.Count; i++)
            {
                clone.Modifiers.Add(Modifiers[i].Clone());
            }

            return clone;
        }
    }

    /// <summary>An input context with a priority; only enabled contexts contribute bindings.</summary>
    public sealed class InputContext
    {
        /// <summary>The default gameplay context name.</summary>
        public const string DefaultName = "Gameplay";

        /// <summary>Gets or sets the persistent context name.</summary>
        public string Name { get; set; } = DefaultName;

        /// <summary>Gets or sets the priority; higher values win when contexts overlap.</summary>
        public int Priority { get; set; }

        /// <summary>Gets or sets whether the context is enabled.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Creates a copy of the context.</summary>
        public InputContext Clone() => new InputContext { Name = Name, Priority = Priority, Enabled = Enabled };
    }

    /// <summary>Axis processing settings for a vector action.</summary>
    public sealed class InputAxisSettings
    {
        /// <summary>Gets or sets the radial deadzone in 0..1.</summary>
        public float Deadzone { get; set; } = 0.2f;

        /// <summary>Gets or sets the per-axis deadzone in 0..1.</summary>
        public float AxialDeadzone { get; set; } = 0.15f;

        /// <summary>Gets or sets the sensitivity multiplier.</summary>
        public float Sensitivity { get; set; } = 1f;

        /// <summary>Gets or sets whether horizontal input is inverted.</summary>
        public bool InvertX { get; set; }

        /// <summary>Gets or sets whether vertical input is inverted.</summary>
        public bool InvertY { get; set; }

        /// <summary>Creates a copy of the settings.</summary>
        public InputAxisSettings Clone() => new InputAxisSettings
        {
            Deadzone = Deadzone,
            AxialDeadzone = AxialDeadzone,
            Sensitivity = Sensitivity,
            InvertX = InvertX,
            InvertY = InvertY
        };
    }

    /// <summary>Editable action map with contexts, priorities, bindings, rebinding and persistence.</summary>
    public sealed class InputActionMap
    {
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, InputActionKind> _actions =
            new Dictionary<string, InputActionKind>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, InputAxisSettings> _settings =
            new Dictionary<string, InputAxisSettings>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Gets or sets the map name.</summary>
        public string Name { get; set; } = "Default";

        /// <summary>Gets the action definitions by name.</summary>
        public IReadOnlyDictionary<string, InputActionKind> Actions => _actions;

        /// <summary>Gets the contexts by name.</summary>
        public Dictionary<string, InputContext> Contexts { get; private set; } =
            new Dictionary<string, InputContext>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Gets the bindings in insertion order.</summary>
        public List<InputBinding> Bindings { get; private set; } = new List<InputBinding>();

        /// <summary>Creates an empty action map.</summary>
        public InputActionMap()
        {
            Contexts[InputContext.DefaultName] = new InputContext();
        }

        /// <summary>Adds or updates an action definition.</summary>
        public InputActionMap DefineAction(string name, InputActionKind kind)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Action name is required.", nameof(name));
            }

            _actions[name] = kind;
            if (!_settings.ContainsKey(name))
            {
                _settings[name] = new InputAxisSettings();
            }

            return this;
        }

        /// <summary>Gets the settings for an action, creating defaults when missing.</summary>
        public InputAxisSettings Settings(string action)
        {
            if (!_settings.TryGetValue(action, out InputAxisSettings settings))
            {
                settings = new InputAxisSettings();
                _settings[action] = settings;
            }

            return settings;
        }

        /// <summary>Adds or updates a context.</summary>
        public InputContext AddContext(string name, int priority = 0, bool enabled = true)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Context name is required.", nameof(name));
            }

            if (!Contexts.TryGetValue(name, out InputContext context))
            {
                context = new InputContext { Name = name };
                Contexts[name] = context;
            }

            context.Priority = priority;
            context.Enabled = enabled;
            return context;
        }

        /// <summary>Enables or disables a context.</summary>
        public bool SetContextEnabled(string name, bool enabled)
        {
            if (string.IsNullOrWhiteSpace(name) || !Contexts.TryGetValue(name, out InputContext context))
            {
                return false;
            }

            context.Enabled = enabled;
            return true;
        }

        /// <summary>Adds a binding from a control token and returns it.</summary>
        public InputBinding AddBinding(string action, string controlToken, string context = InputContext.DefaultName,
            float scale = 1f, int deviceId = -1)
        {
            if (!_actions.ContainsKey(action))
            {
                throw new ArgumentException("Unknown action: " + action, nameof(action));
            }

            InputBinding binding = new InputBinding
            {
                Action = action,
                Control = controlToken,
                Context = string.IsNullOrWhiteSpace(context) ? InputContext.DefaultName : context,
                Scale = scale,
                DeviceId = deviceId
            };
            AddContext(binding.Context);
            Bindings.Add(binding);
            return binding;
        }

        /// <summary>Adds a modifier requirement to a binding.</summary>
        public InputBinding WithModifier(InputBinding binding, InputControl control, InputModifierKind kind = InputModifierKind.Held)
        {
            if (binding == null)
            {
                throw new ArgumentNullException(nameof(binding));
            }

            binding.Modifiers.Add(new InputModifier { Control = control.ToToken(), Kind = kind });
            return binding;
        }

        /// <summary>Creates the default gameplay and UI action map.</summary>
        public static InputActionMap CreateDefault()
        {
            InputActionMap map = new InputActionMap { Name = "Default" };
            map.DefineAction("Move", InputActionKind.Axis2D);
            map.DefineAction("Jump", InputActionKind.Digital);
            map.DefineAction("Action", InputActionKind.Digital);
            map.DefineAction("Fire", InputActionKind.Digital);
            map.DefineAction("Submit", InputActionKind.Digital);
            map.DefineAction("Cancel", InputActionKind.Digital);
            map.DefineAction("Horizontal", InputActionKind.Axis1D);
            map.DefineAction("Vertical", InputActionKind.Axis1D);
            map.AddContext(InputContext.DefaultName, 0, true);
            map.AddContext("UI", 10, false);
            map.AddContext("Modal", 20, false);

            map.AddBinding("Move", InputControl.Key("A").ToToken(), InputContext.DefaultName, -1f);
            map.AddBinding("Move", InputControl.Key("D").ToToken(), InputContext.DefaultName);
            map.AddBinding("Move", InputControl.Key("W").ToToken(), InputContext.DefaultName, -1f);
            map.AddBinding("Move", InputControl.Key("S").ToToken(), InputContext.DefaultName, -1f);
            map.AddBinding("Move", InputControl.Key("Left").ToToken(), InputContext.DefaultName, -1f);
            map.AddBinding("Move", InputControl.Key("Right").ToToken(), InputContext.DefaultName);
            map.AddBinding("Move", InputControl.Key("Up").ToToken(), InputContext.DefaultName, -1f);
            map.AddBinding("Move", InputControl.Key("Down").ToToken(), InputContext.DefaultName, -1f);
            map.AddBinding("Move", InputControl.GamepadAxis(0, 0, -1).ToToken(), InputContext.DefaultName, -1f);
            map.AddBinding("Move", InputControl.GamepadAxis(0, 0, 1).ToToken(), InputContext.DefaultName);
            map.AddBinding("Move", InputControl.GamepadAxis(0, 1, -1).ToToken(), InputContext.DefaultName);
            map.AddBinding("Move", InputControl.GamepadAxis(0, 1, 1).ToToken(), InputContext.DefaultName, -1f);
            map.AddBinding("Horizontal", InputControl.Key("A").ToToken(), InputContext.DefaultName, -1f);
            map.AddBinding("Horizontal", InputControl.Key("D").ToToken(), InputContext.DefaultName);
            map.AddBinding("Vertical", InputControl.Key("W").ToToken(), InputContext.DefaultName, -1f);
            map.AddBinding("Vertical", InputControl.Key("S").ToToken(), InputContext.DefaultName);
            map.AddBinding("Jump", InputControl.Key("Space").ToToken());
            map.AddBinding("Jump", InputControl.GamepadButton(0, 0).ToToken());
            map.AddBinding("Action", InputControl.Key("E").ToToken());
            map.AddBinding("Action", InputControl.GamepadButton(0, 2).ToToken());
            map.AddBinding("Fire", InputControl.MouseButton(0).ToToken());
            map.AddBinding("Fire", InputControl.GamepadAxis(0, 4, 1).ToToken());
            map.AddBinding("Submit", InputControl.Key("Enter").ToToken(), "UI");
            map.AddBinding("Submit", InputControl.GamepadButton(0, 0).ToToken(), "UI");
            map.AddBinding("Cancel", InputControl.Key("Escape").ToToken(), "UI");
            map.AddBinding("Cancel", InputControl.GamepadButton(0, 1).ToToken(), "UI");
            map.AddBinding("Submit", InputControl.Key("Enter").ToToken(), "Modal");
            map.AddBinding("Cancel", InputControl.Key("Escape").ToToken(), "Modal");
            return map;
        }

        /// <summary>Creates a deep copy of the map, preserving action/context/binding order.</summary>
        public InputActionMap Clone()
        {
            InputActionMap clone = new InputActionMap { Name = Name };
            clone._actions.Clear();
            clone._settings.Clear();
            clone.Contexts.Clear();
            clone.Bindings = new List<InputBinding>(Bindings.Count);
            foreach (KeyValuePair<string, InputActionKind> pair in _actions)
            {
                clone._actions[pair.Key] = pair.Value;
            }

            foreach (KeyValuePair<string, InputAxisSettings> pair in _settings)
            {
                clone._settings[pair.Key] = pair.Value.Clone();
            }

            foreach (KeyValuePair<string, InputContext> pair in Contexts)
            {
                clone.Contexts[pair.Key] = pair.Value.Clone();
            }

            for (int i = 0; i < Bindings.Count; i++)
            {
                clone.Bindings.Add(Bindings[i].Clone());
            }

            return clone;
        }

        /// <summary>Finds bindings that already use the given control token in a context.</summary>
        public List<InputBinding> FindConflicts(string action, int bindingIndex, string controlToken,
            string context = InputContext.DefaultName)
        {
            List<InputBinding> conflicts = new List<InputBinding>();
            for (int i = 0; i < Bindings.Count; i++)
            {
                InputBinding binding = Bindings[i];
                if (i == bindingIndex)
                {
                    continue;
                }

                if (!string.Equals(binding.Context, context, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(binding.Control, controlToken, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                conflicts.Add(binding);
            }

            return conflicts;
        }

        /// <summary>Rebinds a binding, excluding reserved controls, returning conflict diagnostics.</summary>
        public InputRebindResult Rebind(string action, int bindingIndex, string controlToken,
            InputRebindMode mode = InputRebindMode.ReplaceConflicts)
        {
            if (bindingIndex < 0 || bindingIndex >= Bindings.Count)
            {
                return InputRebindResult.Failed("Binding index out of range.");
            }

            InputBinding binding = Bindings[bindingIndex];
            if (!string.Equals(binding.Action, action, StringComparison.OrdinalIgnoreCase))
            {
                return InputRebindResult.Failed("Binding does not belong to action " + action + ".");
            }

            if (string.IsNullOrWhiteSpace(controlToken) || !InputControl.TryParse(controlToken, out InputControl parsed))
            {
                return InputRebindResult.Failed("Unsupported control token: " + controlToken);
            }

            if (string.Equals(parsed.Code, "Escape", StringComparison.OrdinalIgnoreCase))
            {
                return InputRebindResult.Failed("Escape is reserved for cancellation and cannot be rebound.");
            }

            List<InputBinding> conflicts = FindConflicts(action, bindingIndex, parsed.ToToken(), binding.Context);
            if (conflicts.Count > 0 && mode == InputRebindMode.KeepExisting)
            {
                return new InputRebindResult
                {
                    Succeeded = false,
                    Message = "Control already bound in context " + binding.Context + ".",
                    Conflicts = conflicts
                };
            }

            if (mode == InputRebindMode.ReplaceConflicts)
            {
                for (int i = Bindings.Count - 1; i >= 0; i--)
                {
                    if (i != bindingIndex && Bindings[i].Context == binding.Context &&
                        string.Equals(Bindings[i].Control, parsed.ToToken(), StringComparison.OrdinalIgnoreCase))
                    {
                        Bindings.RemoveAt(i);
                        if (i < bindingIndex)
                        {
                            bindingIndex--;
                        }
                    }
                }

                binding = Bindings[bindingIndex];
            }

            binding.Control = parsed.ToToken();
            return new InputRebindResult
            {
                Succeeded = true,
                Message = "Bound " + action + " to " + parsed.ToToken() + ".",
                Conflicts = conflicts
            };
        }

        /// <summary>Serializes the complete binding table in deterministic form.</summary>
        public string SerializeOverrides(InputActionMap defaults)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append('{');
            for (int i = 0; i < Bindings.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                InputBinding binding = Bindings[i];
                AppendQuoted(builder, i.ToString(CultureInfo.InvariantCulture));
                builder.Append(':');
                builder.Append('{');
                AppendField(builder, "action", binding.Action);
                builder.Append(',');
                AppendField(builder, "control", binding.Control);
                builder.Append(',');
                AppendField(builder, "context", binding.Context);
                builder.Append(',');
                builder.Append("\"scale\":");
                builder.Append(binding.Scale.ToString("R", CultureInfo.InvariantCulture));
                builder.Append('}');
            }

            builder.Append('}');
            return builder.ToString();
        }

        /// <summary>Applies binding overrides serialized by <see cref="SerializeOverrides" />.</summary>
        public bool ApplyOverrides(InputActionMap defaults, string json, out string error)
        {
            error = string.Empty;
            if (defaults == null)
            {
                throw new ArgumentNullException(nameof(defaults));
            }

            try
            {
                Contexts.Clear();
                foreach (KeyValuePair<string, InputContext> pair in defaults.Contexts)
                {
                    Contexts[pair.Key] = pair.Value.Clone();
                }

                Bindings = new List<InputBinding>(defaults.Bindings.Count);
                for (int i = 0; i < defaults.Bindings.Count; i++)
                {
                    Bindings.Add(defaults.Bindings[i].Clone());
                }

                if (string.IsNullOrWhiteSpace(json))
                {
                    return true;
                }

                Dictionary<string, string> parsed = JsonSimple.ParseObject(json);
                if (parsed.Count == 0)
                {
                    return true;
                }

                List<KeyValuePair<int, Dictionary<string, string>>> entries =
                    new List<KeyValuePair<int, Dictionary<string, string>>>();
                foreach (KeyValuePair<string, string> pair in parsed)
                {
                    if (!int.TryParse(pair.Key, NumberStyles.Integer, CultureInfo.InvariantCulture, out int order))
                    {
                        error = "Override key is not an ordinal: " + pair.Key;
                        return false;
                    }

                    entries.Add(new KeyValuePair<int, Dictionary<string, string>>(order,
                        JsonSimple.ParseObject(pair.Value)));
                }

                entries.Sort((a, b) => a.Key.CompareTo(b.Key));
                List<InputBinding> loaded = new List<InputBinding>(entries.Count);
                for (int i = 0; i < entries.Count; i++)
                {
                    Dictionary<string, string> entry = entries[i].Value;
                    string action = entry.TryGetValue("action", out string a) ? a : string.Empty;
                    string control = entry.TryGetValue("control", out string c) ? c : string.Empty;
                    string context = entry.TryGetValue("context", out string ctx) ? ctx : InputContext.DefaultName;
                    if (!_actions.ContainsKey(action))
                    {
                        error = "Unknown override action: " + action;
                        return false;
                    }

                    if (!InputControl.TryParse(control, out InputControl parsedControl))
                    {
                        error = "Invalid control token for " + action + ": " + control;
                        return false;
                    }

                    if (!Contexts.ContainsKey(context))
                    {
                        error = "Unknown override context: " + context;
                        return false;
                    }

                    float scale = 1f;
                    if (entry.TryGetValue("scale", out string scaleText))
                    {
                        if (!float.TryParse(scaleText, NumberStyles.Float, CultureInfo.InvariantCulture, out scale))
                        {
                            error = "Invalid scale for " + action + ".";
                            return false;
                        }
                    }

                    InputBinding binding = new InputBinding
                    {
                        Action = action,
                        Control = parsedControl.ToToken(),
                        Context = context,
                        Scale = scale
                    };
                    loaded.Add(binding);
                }

                Bindings = loaded;
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Appends the field using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendField(StringBuilder builder, string name, string value)
        {
            AppendQuoted(builder, name);
            builder.Append(':');
            AppendQuoted(builder, value);
        }

        /// <summary>
        /// Appends the quoted using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="value">The value</param>
        private static void AppendQuoted(StringBuilder builder, string value)
        {
            builder.Append('"');
            string safe = value ?? string.Empty;
            for (int i = 0; i < safe.Length; i++)
            {
                char c = safe[i];
                if (c == '"' || c == '\\')
                {
                    builder.Append('\\');
                }

                builder.Append(c);
            }

            builder.Append('"');
        }
    }

    /// <summary>Conflict handling strategy for rebinding.</summary>
    public enum InputRebindMode
    {
        /// <summary>
        /// The keep existing input rebind mode
        /// </summary>
        KeepExisting,
        /// <summary>
        /// The replace conflicts input rebind mode
        /// </summary>
        ReplaceConflicts
    }

    /// <summary>Outcome of a rebinding request.</summary>
    public sealed class InputRebindResult
    {
        /// <summary>Gets or sets whether the binding changed.</summary>
        public bool Succeeded { get; set; }

        /// <summary>Gets or sets the human-readable diagnostic.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Gets the bindings that conflicted.</summary>
        public List<InputBinding> Conflicts { get; set; } = new List<InputBinding>();

        /// <summary>Creates a failed result.</summary>
        public static InputRebindResult Failed(string message) => new InputRebindResult { Succeeded = false, Message = message };
    }

    /// <summary>Raw device state captured by the host before action mapping.</summary>
    public sealed class InputRawState
    {
        /// <summary>Gets or sets whether the window or canvas currently has focus.</summary>
        public bool HasFocus { get; set; } = true;

        /// <summary>Gets or sets held control tokens mapped to scalar values.</summary>
        public Dictionary<string, float> Controls { get; private set; } =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Gets or sets the connected gamepad device identifiers.</summary>
        public HashSet<int> ConnectedGamepads { get; private set; } = new HashSet<int>();

        /// <summary>Gets or sets typed text captured separately from gameplay actions.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the pointer position in pixels.</summary>
        public Vector2F PointerPixel { get; set; }

        /// <summary>Gets or sets the pointer relative delta for this frame.</summary>
        public Vector2F PointerDelta { get; set; }

        /// <summary>Gets or sets the mouse wheel delta for this frame.</summary>
        public float WheelDelta { get; set; }

        /// <summary>Sets a control's scalar value; values at or below zero release the control.</summary>
        public void Set(string token, float value)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return;
            }

            if (value <= 0.0001f)
            {
                Controls.Remove(token);
            }
            else
            {
                Controls[token] = EngineMath.Clamp(value, 0f, 1f);
            }
        }

        /// <summary>Sets a digital control held state.</summary>
        public void SetHeld(string token, bool held) => Set(token, held ? 1f : 0f);

        /// <summary>Returns whether a control is held.</summary>
        public bool IsHeld(string token) =>
            !string.IsNullOrWhiteSpace(token) && Controls.TryGetValue(token, out float value) && value > 0.0001f;

        /// <summary>Gets the scalar strength of a control.</summary>
        public float Strength(string token) =>
            !string.IsNullOrWhiteSpace(token) && Controls.TryGetValue(token, out float value) ? value : 0f;

        /// <summary>Marks a gamepad as connected.</summary>
        public void ConnectGamepad(int deviceId)
        {
            if (deviceId >= 0)
            {
                ConnectedGamepads.Add(deviceId);
            }
        }

        /// <summary>Disconnects a gamepad and releases all controls belonging to it.</summary>
        public void DisconnectGamepad(int deviceId)
        {
            ConnectedGamepads.Remove(deviceId);
            string prefix = "pad:" + deviceId.ToString(CultureInfo.InvariantCulture) + ":";
            List<string> remove = new List<string>();
            foreach (string token in Controls.Keys)
            {
                if (token.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    remove.Add(token);
                }
            }

            for (int i = 0; i < remove.Count; i++)
            {
                Controls.Remove(remove[i]);
            }
        }

        /// <summary>Clears held controls when focus is lost while preserving typed text buffer semantics.</summary>
        public void LoseFocus()
        {
            HasFocus = false;
            Controls.Clear();
            PointerDelta = default;
            WheelDelta = 0f;
        }

        /// <summary>Creates a deep copy of the raw state.</summary>
        public InputRawState Clone()
        {
            InputRawState clone = new InputRawState
            {
                HasFocus = HasFocus,
                Text = Text,
                PointerPixel = PointerPixel,
                PointerDelta = PointerDelta,
                WheelDelta = WheelDelta
            };
            foreach (KeyValuePair<string, float> pair in Controls)
            {
                clone.Controls[pair.Key] = pair.Value;
            }

            foreach (int device in ConnectedGamepads)
            {
                clone.ConnectedGamepads.Add(device);
            }

            return clone;
        }
    }

    /// <summary>Action state observed during the current simulation tick.</summary>
    public sealed class InputTickState
    {
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        internal readonly HashSet<string> Held = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        internal readonly HashSet<string> Pressed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        internal readonly HashSet<string> Released = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        internal readonly Dictionary<string, float> Strength = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        internal readonly Dictionary<string, Vector2F> Vectors = new Dictionary<string, Vector2F>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Gets the tick number since reset.</summary>
        public int Tick { get; internal set; }

        /// <summary>Returns whether the action is currently held.</summary>
        public bool IsHeld(string action) => !string.IsNullOrEmpty(action) && Held.Contains(action);

        /// <summary>Returns whether the action was pressed during the current tick.</summary>
        public bool WasPressed(string action) => !string.IsNullOrEmpty(action) && Pressed.Contains(action);

        /// <summary>Returns whether the action was released during the current tick.</summary>
        public bool WasReleased(string action) => !string.IsNullOrEmpty(action) && Released.Contains(action);

        /// <summary>Returns the scalar action strength in 0..1.</summary>
        public float GetStrength(string action) =>
            !string.IsNullOrEmpty(action) && Strength.TryGetValue(action, out float value) ? value : 0f;

        /// <summary>Returns the vector action value.</summary>
        public Vector2F GetVector(string action) =>
            !string.IsNullOrEmpty(action) && Vectors.TryGetValue(action, out Vector2F value) ? value : default;
    }

    /// <summary>Evaluates an <see cref="InputActionMap" /> and buffers edge events between simulation ticks.</summary>
    public sealed class SceneInputActions
    {
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly HashSet<string> _pendingPressedControls =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly HashSet<string> _pendingReleasedControls =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The input raw state
        /// </summary>
        private InputRawState _raw = new InputRawState();
        /// <summary>
        /// The input raw state
        /// </summary>
        private InputRawState _lastApplied = new InputRawState();
        /// <summary>
        /// The input tick state
        /// </summary>
        private readonly InputTickState _tick = new InputTickState();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, InputActionKind> _kinds = new Dictionary<string, InputActionKind>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Initializes the runtime with an action map.</summary>
        public SceneInputActions(InputActionMap map = null)
        {
            Map = map ?? InputActionMap.CreateDefault();
            RebuildKinds();
        }

        /// <summary>Gets the active action map.</summary>
        public InputActionMap Map { get; private set; }

        /// <summary>Gets the current action state for the active tick.</summary>
        public InputTickState Current => _tick;

        /// <summary>Gets the number of ticks started since the last reset.</summary>
        public int Tick => _tick.Tick;

        /// <summary>Gets the current raw snapshot.</summary>
        public InputRawState Raw => _raw;

        /// <summary>Replaces the action map definition.</summary>
        public void SetActionMap(InputActionMap map)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            RebuildKinds();
        }

        /// <summary>Applies a new raw frame snapshot, buffering press/release edges until the next tick.</summary>
        public void ApplySnapshot(InputRawState raw)
        {
            InputRawState next = raw ?? new InputRawState();
            if (!next.HasFocus)
            {
                next = next.Clone();
                next.Controls.Clear();
            }

            foreach (KeyValuePair<string, float> pair in _lastApplied.Controls)
            {
                bool wasHeld = pair.Value > 0.0001f;
                bool isHeld = next.IsHeld(pair.Key);
                if (wasHeld && !isHeld)
                {
                    _pendingReleasedControls.Add(pair.Key);
                }
            }

            foreach (KeyValuePair<string, float> pair in next.Controls)
            {
                bool isHeld = pair.Value > 0.0001f;
                bool wasHeld = _lastApplied.IsHeld(pair.Key);
                if (isHeld && !wasHeld)
                {
                    _pendingPressedControls.Add(pair.Key);
                }
            }

            _raw = next.Clone();
            _lastApplied = next.Clone();
        }

        /// <summary>Starts a simulation tick and evaluates all active contexts.</summary>
        public void BeginTick()
        {
            _tick.Tick++;
            _tick.Held.Clear();
            _tick.Pressed.Clear();
            _tick.Released.Clear();
            _tick.Strength.Clear();
            _tick.Vectors.Clear();

            Dictionary<string, Vector2F> accumulators =
                new Dictionary<string, Vector2F>(StringComparer.OrdinalIgnoreCase);
            int[] contextPriority = new int[Map.Contexts.Count];
            Dictionary<string, int> contextRank = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int rank = 0;
            // Priority is selected per action: highest-priority enabled context that defines the action.
            foreach (KeyValuePair<string, InputContext> pair in Map.Contexts)
            {
                contextRank[pair.Key] = pair.Value.Priority;
                if (pair.Value.Enabled)
                {
                    rank = EngineMath.Max(rank, pair.Value.Priority);
                }
            }

            for (int i = 0; i < Map.Bindings.Count; i++)
            {
                InputBinding binding = Map.Bindings[i];
                if (!Map.Contexts.TryGetValue(binding.Context, out InputContext context) || !context.Enabled)
                {
                    continue;
                }

                int bestPriority = int.MinValue;
                for (int j = 0; j < Map.Bindings.Count; j++)
                {
                    InputBinding candidate = Map.Bindings[j];
                    if (!string.Equals(candidate.Action, binding.Action, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (Map.Contexts.TryGetValue(candidate.Context, out InputContext candidateContext) &&
                        candidateContext.Enabled && candidateContext.Priority > bestPriority)
                    {
                        bestPriority = candidateContext.Priority;
                    }
                }

                if (context.Priority < bestPriority)
                {
                    continue;
                }

                if (!ModifiersSatisfied(binding))
                {
                    continue;
                }

                EvaluateBinding(binding, accumulators);
            }

            foreach (KeyValuePair<string, InputActionKind> pair in _kinds)
            {
                string action = pair.Key;
                InputActionKind kind = pair.Value;
                if (kind == InputActionKind.Digital)
                {
                    float value = accumulators.TryGetValue(action, out Vector2F vector) ? vector.X : 0f;
                    if (value > 0.0001f)
                    {
                        _tick.Held.Add(action);
                        _tick.Strength[action] = 1f;
                    }

                    bool pressedFromEdge = HasPendingBindingEdge(action, _pendingPressedControls);
                    if (pressedFromEdge && !_tick.Held.Contains(action))
                    {
                        _tick.Pressed.Add(action);
                    }
                    else if (pressedFromEdge && _tick.Held.Contains(action))
                    {
                        _tick.Pressed.Add(action);
                    }

                    if (HasPendingBindingEdge(action, _pendingReleasedControls))
                    {
                        _tick.Released.Add(action);
                    }
                }
                else if (kind == InputActionKind.Axis1D)
                {
                    float value = accumulators.TryGetValue(action, out Vector2F vector) ? vector.X : 0f;
                    InputAxisSettings settings = Map.Settings(action);
                    value = ApplyAxialDeadzone(value, settings.AxialDeadzone) * settings.Sensitivity;
                    value = EngineMath.Clamp(value, -1f, 1f);
                    if (EngineMathF.Abs(value) > 0.0001f)
                    {
                        _tick.Held.Add(action);
                    }

                    _tick.Strength[action] = EngineMathF.Abs(value);
                    _tick.Vectors[action] = new Vector2F(value, 0f);
                }
                else
                {
                    InputAxisSettings settings = Map.Settings(action);
                    Vector2F value = accumulators.TryGetValue(action, out Vector2F vector) ? vector : default;
                    if (settings.Deadzone > 0f)
                    {
                        value = ApplyRadialDeadzone(value, settings.Deadzone);
                    }
                    else if (settings.AxialDeadzone > 0f)
                    {
                        value = new Vector2F(
                            ApplyAxialDeadzone(value.X, settings.AxialDeadzone),
                            ApplyAxialDeadzone(value.Y, settings.AxialDeadzone));
                    }

                    value = new Vector2F(
                        value.X * settings.Sensitivity * (settings.InvertX ? -1f : 1f),
                        value.Y * settings.Sensitivity * (settings.InvertY ? -1f : 1f));
                    float magnitude = EngineMathF.Sqrt(value.X * value.X + value.Y * value.Y);
                    if (magnitude > 1f)
                    {
                        value = new Vector2F(value.X / magnitude, value.Y / magnitude);
                        magnitude = 1f;
                    }

                    _tick.Vectors[action] = value;
                    _tick.Strength[action] = magnitude;
                    if (magnitude > 0.0001f)
                    {
                        _tick.Held.Add(action);
                    }
                }
            }

            _pendingPressedControls.Clear();
            _pendingReleasedControls.Clear();
        }

        /// <summary>Consumes a pressed edge so it is not observed again in this tick.</summary>
        public bool ConsumePressed(string action)
        {
            if (string.IsNullOrEmpty(action) || !_tick.Pressed.Contains(action))
            {
                return false;
            }

            _tick.Pressed.Remove(action);
            return true;
        }

        /// <summary>Consumes a released edge so it is not observed again in this tick.</summary>
        public bool ConsumeReleased(string action)
        {
            if (string.IsNullOrEmpty(action) || !_tick.Released.Contains(action))
            {
                return false;
            }

            _tick.Released.Remove(action);
            return true;
        }

        /// <summary>Clears all raw state, edge buffers and tick state.</summary>
        public void Reset()
        {
            _raw = new InputRawState();
            _lastApplied = new InputRawState();
            _pendingPressedControls.Clear();
            _pendingReleasedControls.Clear();
            _tick.Held.Clear();
            _tick.Pressed.Clear();
            _tick.Released.Clear();
            _tick.Strength.Clear();
            _tick.Vectors.Clear();
            _tick.Tick = 0;
        }

        /// <summary>Projects an action runtime into the legacy gameplay input snapshot.</summary>
        public SceneInputState ToSceneInputState()
        {
            Vector2F move = Current.GetVector("Move");
            return new SceneInputState
            {
                MoveLeft = move.X < -0.01f,
                MoveRight = move.X > 0.01f,
                MoveUp = move.Y < -0.01f,
                MoveDown = move.Y > 0.01f,
                Jump = Current.IsHeld("Jump"),
                Action = Current.IsHeld("Action"),
                Fire = Current.IsHeld("Fire")
            };
        }

        /// <summary>Applies radial deadzone and remaps the remaining magnitude to 0..1.</summary>
        public static Vector2F ApplyRadialDeadzone(Vector2F value, float deadzone)
        {
            float magnitude = EngineMathF.Sqrt(value.X * value.X + value.Y * value.Y);
            float threshold = EngineMath.Clamp(deadzone, 0f, 0.99f);
            if (magnitude <= threshold || magnitude < 0.0001f)
            {
                return default;
            }

            float remapped = EngineMath.Clamp((magnitude - threshold) / (1f - threshold), 0f, 1f);
            return new Vector2F(value.X / magnitude * remapped, value.Y / magnitude * remapped);
        }

        /// <summary>Applies a per-axis deadzone and remaps the remaining magnitude to 0..1.</summary>
        public static float ApplyAxialDeadzone(float value, float deadzone)
        {
            float threshold = EngineMath.Clamp(deadzone, 0f, 0.99f);
            float magnitude = EngineMathF.Abs(value);
            if (magnitude <= threshold)
            {
                return 0f;
            }

            float sign = value < 0f ? -1f : 1f;
            return sign * EngineMath.Clamp((magnitude - threshold) / (1f - threshold), 0f, 1f);
        }

        /// <summary>
        /// Rebuilds the kinds
        /// </summary>
        private void RebuildKinds()
        {
            _kinds.Clear();
            foreach (KeyValuePair<string, InputActionKind> pair in Map.Actions)
            {
                _kinds[pair.Key] = pair.Value;
            }
        }

        /// <summary>
        /// Modifierses the satisfied using the specified binding
        /// </summary>
        /// <param name="binding">The binding</param>
        /// <returns>The bool</returns>
        private bool ModifiersSatisfied(InputBinding binding)
        {
            if (binding.Modifiers == null)
            {
                return true;
            }

            for (int i = 0; i < binding.Modifiers.Count; i++)
            {
                InputModifier modifier = binding.Modifiers[i];
                bool held = _raw.IsHeld(modifier.Control);
                if (modifier.Kind == InputModifierKind.Held && !held)
                {
                    return false;
                }

                if (modifier.Kind == InputModifierKind.NotHeld && held)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Evaluates the binding using the specified binding
        /// </summary>
        /// <param name="binding">The binding</param>
        /// <param name="accumulators">The accumulators</param>
        private void EvaluateBinding(InputBinding binding, Dictionary<string, Vector2F> accumulators)
        {
            if (!InputControl.TryParse(binding.Control, out InputControl control))
            {
                return;
            }

            float value = _raw.Strength(binding.Control);
            if (value <= 0.0001f)
            {
                return;
            }

            if (!accumulators.TryGetValue(binding.Action, out Vector2F current))
            {
                current = default;
            }

            if (!_kinds.TryGetValue(binding.Action, out InputActionKind kind))
            {
                return;
            }

            if (kind == InputActionKind.Digital)
            {
                current = new Vector2F(EngineMathF.Max(current.X, 1f), current.Y);
            }
            else if (kind == InputActionKind.Axis1D)
            {
                current = new Vector2F(EngineMath.Clamp(current.X + value * binding.Scale, -1f, 1f), current.Y);
            }
            else
            {
                float axisX = 0f;
                float axisY = 0f;
                if (control.Device == InputDeviceKind.Gamepad &&
                    control.Code.StartsWith("axis:", StringComparison.OrdinalIgnoreCase))
                {
                    int axis = ParseTrailingInt(control.Code);
                    if (axis == 0)
                    {
                        axisX = value * control.AxisDirection * binding.Scale;
                    }
                    else if (axis == 1)
                    {
                        axisY = value * control.AxisDirection * binding.Scale;
                    }
                }
                else
                {
                    float sign = binding.Scale;
                    if (EngineMathF.Abs(sign) < 0.0001f)
                    {
                        sign = 1f;
                    }

                    bool horizontal = control.Code.Equals("A", StringComparison.OrdinalIgnoreCase) ||
                                      control.Code.Equals("D", StringComparison.OrdinalIgnoreCase) ||
                                      control.Code.Equals("Left", StringComparison.OrdinalIgnoreCase) ||
                                      control.Code.Equals("Right", StringComparison.OrdinalIgnoreCase);
                    if (horizontal)
                    {
                        axisX = value * sign;
                    }
                    else
                    {
                        axisY = value * (sign < 0f ? -1f : 1f);
                    }
                }

                current = new Vector2F(
                    EngineMath.Clamp(current.X + axisX, -1f, 1f),
                    EngineMath.Clamp(current.Y + axisY, -1f, 1f));
            }

            accumulators[binding.Action] = current;
        }

        /// <summary>
        /// Hases the pending binding edge using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        /// <param name="controls">The controls</param>
        /// <returns>The bool</returns>
        private bool HasPendingBindingEdge(string action, HashSet<string> controls)
        {
            if (controls.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < Map.Bindings.Count; i++)
            {
                InputBinding binding = Map.Bindings[i];
                if (!string.Equals(binding.Action, action, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!Map.Contexts.TryGetValue(binding.Context, out InputContext context) || !context.Enabled)
                {
                    continue;
                }

                if (controls.Contains(binding.Control))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Parses the trailing int using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The int</returns>
        private static int ParseTrailingInt(string text)
        {
            int separator = text.LastIndexOf(':');
            if (separator < 0 || separator + 1 >= text.Length)
            {
                return -1;
            }

            return int.TryParse(text.Substring(separator + 1), NumberStyles.Integer, CultureInfo.InvariantCulture,
                out int value)
                ? value
                : -1;
        }
    }

    /// <summary>Maps device pixels, logical coordinates and world coordinates with letterbox clipping.</summary>
    public sealed class InputViewportMapping
    {
        /// <summary>Gets or sets the scale factor from device pixels to logical pixels.</summary>
        public float DpiScale { get; set; } = 1f;

        /// <summary>Gets or sets the logical destination rectangle origin inside the output surface.</summary>
        public Vector2F ViewportOrigin { get; set; }

        /// <summary>Gets or sets the logical destination rectangle size.</summary>
        public Vector2F ViewportSize { get; set; } = new Vector2F(1280f, 720f);

        /// <summary>Gets or sets the world rectangle shown inside the viewport.</summary>
        public Vector2F WorldOrigin { get; set; }

        /// <summary>Gets or sets the visible world size.</summary>
        public Vector2F WorldSize { get; set; } = new Vector2F(1280f, 720f);

        /// <summary>Gets or sets whether the cursor is hidden during relative capture.</summary>
        public bool CursorHidden { get; set; }

        /// <summary>Converts a device pixel position to logical output coordinates.</summary>
        public Vector2F PixelToLogical(Vector2F pixel)
        {
            float scale = DpiScale <= 0.0001f ? 1f : DpiScale;
            return new Vector2F(pixel.X / scale, pixel.Y / scale);
        }

        /// <summary>Converts a logical point to world space; returns false for letterbox clicks.</summary>
        public bool TryLogicalToWorld(Vector2F logical, out Vector2F world)
        {
            world = default;
            if (logical.X < ViewportOrigin.X || logical.Y < ViewportOrigin.Y ||
                logical.X > ViewportOrigin.X + ViewportSize.X ||
                logical.Y > ViewportOrigin.Y + ViewportSize.Y)
            {
                return false;
            }

            float nx = (logical.X - ViewportOrigin.X) / EngineMathF.Max(1f, ViewportSize.X);
            float ny = (logical.Y - ViewportOrigin.Y) / EngineMathF.Max(1f, ViewportSize.Y);
            world = new Vector2F(WorldOrigin.X + nx * WorldSize.X, WorldOrigin.Y + ny * WorldSize.Y);
            return true;
        }

        /// <summary>Converts a device pixel to world space, returning false outside the game viewport.</summary>
        public bool TryPixelToWorld(Vector2F pixel, out Vector2F world) => TryLogicalToWorld(PixelToLogical(pixel), out world);

        /// <summary>Converts a world point to logical viewport coordinates.</summary>
        public Vector2F WorldToLogical(Vector2F world)
        {
            float nx = (world.X - WorldOrigin.X) / EngineMathF.Max(0.0001f, WorldSize.X);
            float ny = (world.Y - WorldOrigin.Y) / EngineMathF.Max(0.0001f, WorldSize.Y);
            return new Vector2F(
                ViewportOrigin.X + nx * ViewportSize.X,
                ViewportOrigin.Y + ny * ViewportSize.Y);
        }
    }

    /// <summary>Minimal deterministic JSON helper for input override persistence.</summary>
    internal static class JsonSimple
    {
        /// <summary>
        /// Parses the object using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <exception cref="FormatException">Unexpected end of JSON object.</exception>
        /// <exception cref="FormatException">Unexpected end of JSON object.</exception>
        /// <exception cref="FormatException">Unterminated JSON object.</exception>
        /// <returns>A dictionary of string and string</returns>
        public static Dictionary<string, string> ParseObject(string json)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int index = 0;
            SkipWhitespace(json, ref index);
            Expect(json, '{', ref index);
            SkipWhitespace(json, ref index);
            if (index < json.Length && json[index] == '}')
            {
                index++;
                return result;
            }

            while (index < json.Length)
            {
                string key = ReadString(json, ref index);
                SkipWhitespace(json, ref index);
                Expect(json, ':', ref index);
                SkipWhitespace(json, ref index);
                if (index >= json.Length)
                {
                    throw new FormatException("Unexpected end of JSON object.");
                }

                string value;
                if (json[index] == '{' || json[index] == '[')
                {
                    int start = index;
                    SkipNested(json, ref index);
                    value = json.Substring(start, index - start);
                }
                else if (json[index] == '"')
                {
                    value = ReadString(json, ref index);
                }
                else
                {
                    int start = index;
                    while (index < json.Length && json[index] != ',' && json[index] != '}')
                    {
                        index++;
                    }

                    value = json.Substring(start, index - start).Trim();
                }

                result[key] = value;
                SkipWhitespace(json, ref index);
                if (index < json.Length && json[index] == ',')
                {
                    index++;
                    SkipWhitespace(json, ref index);
                    if (index >= json.Length)
                    {
                        throw new FormatException("Unexpected end of JSON object.");
                    }

                    continue;
                }

                Expect(json, '}', ref index);
                return result;
            }

            throw new FormatException("Unterminated JSON object.");
        }

        /// <summary>
        /// Skips the nested using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        private static void SkipNested(string json, ref int index)
        {
            int depth = 0;
            bool inString = false;
            bool escaped = false;
            while (index < json.Length)
            {
                char c = json[index++];
                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (c == '\\')
                    {
                        escaped = true;
                    }
                    else if (c == '"')
                    {
                        inString = false;
                    }

                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                    continue;
                }

                if (c == '{' || c == '[')
                {
                    depth++;
                }
                else if (c == '}' || c == ']')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// Reads the string using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        /// <exception cref="FormatException">Unterminated JSON string.</exception>
        /// <returns>The string</returns>
        private static string ReadString(string json, ref int index)
        {
            Expect(json, '"', ref index);
            StringBuilder builder = new StringBuilder();
            while (index < json.Length)
            {
                char c = json[index++];
                if (c == '"')
                {
                    return builder.ToString();
                }

                if (c == '\\' && index < json.Length)
                {
                    char escaped = json[index++];
                    if (escaped == 'u' && index + 4 <= json.Length &&
                        int.TryParse(json.Substring(index, 4), NumberStyles.HexNumber,
                            CultureInfo.InvariantCulture, out int codePoint))
                    {
                        builder.Append((char)codePoint);
                        index += 4;
                    }
                    else
                    {
                        builder.Append(escaped switch
                        {
                            'n' => '\n',
                            'r' => '\r',
                            't' => '\t',
                            'b' => '\b',
                            'f' => '\f',
                            _ => escaped
                        });
                    }
                }
                else
                {
                    builder.Append(c);
                }
            }

            throw new FormatException("Unterminated JSON string.");
        }

        /// <summary>
        /// Skips the whitespace using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        private static void SkipWhitespace(string json, ref int index)
        {
            while (index < json.Length && char.IsWhiteSpace(json[index]))
            {
                index++;
            }
        }

        /// <summary>
        /// Expects the json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="expected">The expected</param>
        /// <param name="index">The index</param>
        /// <exception cref="FormatException"></exception>
        private static void Expect(string json, char expected, ref int index)
        {
            if (index >= json.Length || json[index] != expected)
            {
                throw new FormatException("Expected '" + expected + "' at position " + index + ".");
            }

            index++;
        }
    }
}
