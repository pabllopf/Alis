using System;
using System.Collections.Generic;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Typed animator parameter kind.</summary>
    public enum SceneAnimatorParameterKind
    {
        /// <summary>
        /// The bool scene animator parameter kind
        /// </summary>
        Bool,
        /// <summary>
        /// The int scene animator parameter kind
        /// </summary>
        Int,
        /// <summary>
        /// The float scene animator parameter kind
        /// </summary>
        Float,
        /// <summary>
        /// The trigger scene animator parameter kind
        /// </summary>
        Trigger
    }

    /// <summary>Condition operator evaluated by animator transitions.</summary>
    public enum SceneAnimatorConditionMode
    {
        /// <summary>
        /// The if scene animator condition mode
        /// </summary>
        If,
        /// <summary>
        /// The if not scene animator condition mode
        /// </summary>
        IfNot,
        /// <summary>
        /// The greater scene animator condition mode
        /// </summary>
        Greater,
        /// <summary>
        /// The less scene animator condition mode
        /// </summary>
        Less,
        /// <summary>
        /// The equals scene animator condition mode
        /// </summary>
        Equals,
        /// <summary>
        /// The not equals scene animator condition mode
        /// </summary>
        NotEquals
    }

    /// <summary>A typed animator parameter with current runtime value.</summary>
    public sealed class SceneAnimatorParameter
    {
        /// <summary>Gets or sets the stable parameter name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the parameter kind.</summary>
        public SceneAnimatorParameterKind Kind { get; set; }

        /// <summary>Gets or sets the boolean value.</summary>
        public bool BoolValue { get; set; }

        /// <summary>Gets or sets the integer value.</summary>
        public int IntValue { get; set; }

        /// <summary>Gets or sets the float value.</summary>
        public float FloatValue { get; set; }

        /// <summary>Gets or sets whether a one-shot trigger is pending.</summary>
        public bool TriggerValue { get; set; }

        /// <summary>Creates a copy of the parameter.</summary>
        public SceneAnimatorParameter Clone() => new SceneAnimatorParameter
        {
            Name = Name,
            Kind = Kind,
            BoolValue = BoolValue,
            IntValue = IntValue,
            FloatValue = FloatValue,
            TriggerValue = TriggerValue
        };
    }

    /// <summary>A condition evaluated against an animator parameter.</summary>
    public sealed class SceneAnimatorCondition
    {
        /// <summary>Gets or sets the parameter name.</summary>
        public string Parameter { get; set; } = string.Empty;

        /// <summary>Gets or sets the comparison mode.</summary>
        public SceneAnimatorConditionMode Mode { get; set; } = SceneAnimatorConditionMode.If;

        /// <summary>Gets or sets the boolean expected by equality/inequality modes.</summary>
        public bool BoolValue { get; set; } = true;

        /// <summary>Gets or sets the numeric threshold.</summary>
        public float Threshold { get; set; }

        /// <summary>Creates a bool condition.</summary>
        public static SceneAnimatorCondition Bool(string parameter, bool expected) =>
            new SceneAnimatorCondition
            {
                Parameter = parameter,
                Mode = expected ? SceneAnimatorConditionMode.If : SceneAnimatorConditionMode.IfNot,
                BoolValue = expected
            };

        /// <summary>Creates a float/int threshold condition.</summary>
        public static SceneAnimatorCondition Compare(string parameter, SceneAnimatorConditionMode mode, float threshold) =>
            new SceneAnimatorCondition { Parameter = parameter, Mode = mode, Threshold = threshold };

        /// <summary>Creates a trigger condition.</summary>
        public static SceneAnimatorCondition Trigger(string parameter) =>
            new SceneAnimatorCondition { Parameter = parameter, Mode = SceneAnimatorConditionMode.If };

        /// <summary>Creates a copy of the condition.</summary>
        public SceneAnimatorCondition Clone() => new SceneAnimatorCondition
        {
            Parameter = Parameter, Mode = Mode, BoolValue = BoolValue, Threshold = Threshold
        };
    }

    /// <summary>An animator state referencing a timeline or clip.</summary>
    public sealed class SceneAnimatorState
    {
        /// <summary>Gets or sets the stable state name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the timeline identifier played by this state, or zero.</summary>
        public int TimelineId { get; set; }

        /// <summary>Gets or sets the playback speed multiplier.</summary>
        public float Speed { get; set; } = 1f;

        /// <summary>Gets or sets the nominal state length in seconds used for exit-time transitions.</summary>
        public float Length { get; set; } = 1f;

        /// <summary>Gets or sets whether this state is the default entry state.</summary>
        public bool IsDefault { get; set; }

        /// <summary>Creates a copy of the state.</summary>
        public SceneAnimatorState Clone() => new SceneAnimatorState
        {
            Name = Name, TimelineId = TimelineId, Speed = Speed, Length = Length, IsDefault = IsDefault
        };
    }

    /// <summary>A transition between states with conditions, exit time, duration, priority and trigger policy.</summary>
    public sealed class SceneAnimatorTransition
    {
        /// <summary>Special source state name matching any active state.</summary>
        public const string AnyState = "Any";

        /// <summary>Gets or sets the source state name, or <see cref="AnyState" />.</summary>
        public string FromState { get; set; } = string.Empty;

        /// <summary>Gets or sets the destination state name.</summary>
        public string ToState { get; set; } = string.Empty;

        /// <summary>Gets the conditions that must all be true.</summary>
        public List<SceneAnimatorCondition> Conditions { get; } = new List<SceneAnimatorCondition>();

        /// <summary>Gets or sets the normalized exit time in 0..1, or a negative value to ignore.</summary>
        public float ExitTime { get; set; } = -1f;

        /// <summary>Gets or sets the cross-fade duration in seconds.</summary>
        public float Duration { get; set; }

        /// <summary>Gets or sets the selection priority (higher wins; ties keep declaration order).</summary>
        public int Priority { get; set; }

        /// <summary>Gets or sets whether trigger conditions consumed by this transition are cleared.</summary>
        public bool ConsumeTriggers { get; set; } = true;

        /// <summary>Gets or sets whether a transition may re-enter the currently active state.</summary>
        public bool AllowSelf { get; set; }

        /// <summary>Creates a copy of the transition.</summary>
        public SceneAnimatorTransition Clone()
        {
            SceneAnimatorTransition clone = new SceneAnimatorTransition
            {
                FromState = FromState,
                ToState = ToState,
                ExitTime = ExitTime,
                Duration = Duration,
                Priority = Priority,
                ConsumeTriggers = ConsumeTriggers,
                AllowSelf = AllowSelf
            };
            for (int i = 0; i < Conditions.Count; i++)
            {
                clone.Conditions.Add(Conditions[i].Clone());
            }

            return clone;
        }
    }

    /// <summary>
    ///     Deterministic typed animator state machine with parameters, priorities, any-state transitions,
    ///     trigger consumption, exit time, cross-fade weight and bounded transitions per tick.
    /// </summary>
    public sealed class SceneAnimatorStateMachine
    {
        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly Dictionary<string, SceneAnimatorParameter> _parameters =
            new Dictionary<string, SceneAnimatorParameter>(StringComparer.Ordinal);

        /// <summary>Gets or sets the controller name.</summary>
        public string Name { get; set; } = "Animator";

        /// <summary>Gets the states by declaration order.</summary>
        public List<SceneAnimatorState> States { get; } = new List<SceneAnimatorState>();

        /// <summary>Gets the transitions by declaration order.</summary>
        public List<SceneAnimatorTransition> Transitions { get; } = new List<SceneAnimatorTransition>();

        /// <summary>Gets or sets the maximum transitions allowed in a single update tick.</summary>
        public int MaxTransitionsPerTick { get; set; } = 8;

        /// <summary>Gets the currently active state name, or empty before initialization.</summary>
        public string CurrentState { get; private set; } = string.Empty;

        /// <summary>Gets the previous state name during a blend, or empty.</summary>
        public string PreviousState { get; private set; } = string.Empty;

        /// <summary>Gets the time spent in the current state in seconds.</summary>
        public float StateTime { get; private set; }

        /// <summary>Gets the normalized progress within the current state length.</summary>
        public float NormalizedTime
        {
            get
            {
                SceneAnimatorState state = FindState(CurrentState);
                return state == null || state.Length <= 0.0001f ? 0f : StateTime / state.Length;
            }
        }

        /// <summary>Gets the last cross-fade duration in seconds.</summary>
        public float LastTransitionDuration { get; private set; }

        /// <summary>Gets the current blend weight from the previous state to the current state (0..1).</summary>
        public float LastBlendWeight { get; private set; } = 1f;

        /// <summary>Gets the number of transitions taken in the last update.</summary>
        public int LastTransitionsTaken { get; private set; }

        /// <summary>Gets the total transitions taken since construction.</summary>
        public int TotalTransitions { get; private set; }

        /// <summary>Gets diagnostics from the last update (for example transition guard limits).</summary>
        public List<string> Diagnostics { get; } = new List<string>();

        /// <summary>Registers a typed parameter.</summary>
        public SceneAnimatorStateMachine AddParameter(string name, SceneAnimatorParameterKind kind,
            bool boolDefault = false, int intDefault = 0, float floatDefault = 0f)
        {
            _parameters[name] = new SceneAnimatorParameter
            {
                Name = name,
                Kind = kind,
                BoolValue = boolDefault,
                IntValue = intDefault,
                FloatValue = floatDefault
            };
            return this;
        }

        /// <summary>Adds a state definition.</summary>
        public SceneAnimatorState AddState(string name, int timelineId = 0, bool isDefault = false, float speed = 1f,
            float length = 1f)
        {
            SceneAnimatorState state = new SceneAnimatorState
            {
                Name = name,
                TimelineId = timelineId,
                IsDefault = isDefault,
                Speed = speed,
                Length = EngineMathF.Max(0.0001f, length)
            };
            States.Add(state);
            return state;
        }

        /// <summary>Adds a configured transition.</summary>
        public SceneAnimatorTransition AddTransition(string fromState, string toState, int priority = 0,
            float duration = 0f, float exitTime = -1f, params SceneAnimatorCondition[] conditions)
        {
            SceneAnimatorTransition transition = new SceneAnimatorTransition
            {
                FromState = fromState,
                ToState = toState,
                Priority = priority,
                Duration = EngineMathF.Max(0f, duration),
                ExitTime = exitTime
            };
            if (conditions != null)
            {
                for (int i = 0; i < conditions.Length; i++)
                {
                    transition.Conditions.Add(conditions[i]);
                }
            }

            Transitions.Add(transition);
            return transition;
        }

        /// <summary>Finds a state by name.</summary>
        public SceneAnimatorState FindState(string name)
        {
            for (int i = 0; i < States.Count; i++)
            {
                if (string.Equals(States[i].Name, name, StringComparison.Ordinal))
                {
                    return States[i];
                }
            }

            return null;
        }

        /// <summary>Sets a bool parameter value.</summary>
        public bool SetBool(string name, bool value)
        {
            if (_parameters.TryGetValue(name, out SceneAnimatorParameter parameter) &&
                parameter.Kind == SceneAnimatorParameterKind.Bool)
            {
                parameter.BoolValue = value;
                return true;
            }

            return false;
        }

        /// <summary>Sets an integer parameter value.</summary>
        public bool SetInt(string name, int value)
        {
            if (_parameters.TryGetValue(name, out SceneAnimatorParameter parameter) &&
                parameter.Kind == SceneAnimatorParameterKind.Int)
            {
                parameter.IntValue = value;
                return true;
            }

            return false;
        }

        /// <summary>Sets a float parameter value.</summary>
        public bool SetFloat(string name, float value)
        {
            if (_parameters.TryGetValue(name, out SceneAnimatorParameter parameter) &&
                parameter.Kind == SceneAnimatorParameterKind.Float)
            {
                parameter.FloatValue = value;
                return true;
            }

            return false;
        }

        /// <summary>Arms a one-shot trigger parameter.</summary>
        public bool SetTrigger(string name)
        {
            if (_parameters.TryGetValue(name, out SceneAnimatorParameter parameter) &&
                parameter.Kind == SceneAnimatorParameterKind.Trigger)
            {
                parameter.TriggerValue = true;
                return true;
            }

            return false;
        }

        /// <summary>Gets the current trimmed value of a parameter.</summary>
        public bool TryGetParameter(string name, out SceneAnimatorParameter parameter) =>
            _parameters.TryGetValue(name ?? string.Empty, out parameter);

        /// <summary>Returns typed parameter definitions in deterministic name order.</summary>
        public List<SceneAnimatorParameter> GetParameters()
        {
            List<string> names = new List<string>(_parameters.Keys);
            names.Sort(StringComparer.Ordinal);
            List<SceneAnimatorParameter> result = new List<SceneAnimatorParameter>(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                result.Add(_parameters[names[i]].Clone());
            }

            return result;
        }

        /// <summary>Initializes to the default state (or first state), resetting runtime time.</summary>
        public bool Initialize(out string error)
        {
            error = string.Empty;
            if (States.Count == 0)
            {
                error = "Animator requires at least one state.";
                return false;
            }

            for (int i = 0; i < Transitions.Count; i++)
            {
                SceneAnimatorTransition transition = Transitions[i];
                if (FindState(transition.ToState) == null)
                {
                    error = "Transition target state not found: " + transition.ToState;
                    return false;
                }

                if (!string.Equals(transition.FromState, SceneAnimatorTransition.AnyState,
                        StringComparison.Ordinal) && FindState(transition.FromState) == null)
                {
                    error = "Transition source state not found: " + transition.FromState;
                    return false;
                }

                for (int c = 0; c < transition.Conditions.Count; c++)
                {
                    if (!_parameters.ContainsKey(transition.Conditions[c].Parameter))
                    {
                        error = "Transition condition references unknown parameter: " +
                                transition.Conditions[c].Parameter;
                        return false;
                    }
                }
            }

            SceneAnimatorState defaultState = States[0];
            for (int i = 0; i < States.Count; i++)
            {
                if (States[i].IsDefault)
                {
                    defaultState = States[i];
                    break;
                }
            }

            CurrentState = defaultState.Name;
            PreviousState = string.Empty;
            StateTime = 0f;
            LastTransitionDuration = 0f;
            LastBlendWeight = 1f;
            LastTransitionsTaken = 0;
            return true;
        }

        /// <summary>Forces a direct state change with optional cross-fade duration.</summary>
        public bool Play(string stateName, float crossFadeDuration = 0f, bool restartIfCurrent = true)
        {
            SceneAnimatorState state = FindState(stateName);
            if (state == null)
            {
                return false;
            }

            if (!restartIfCurrent && string.Equals(CurrentState, stateName, StringComparison.Ordinal))
            {
                return false;
            }

            PreviousState = string.IsNullOrEmpty(CurrentState) ? string.Empty : CurrentState;
            CurrentState = stateName;
            StateTime = 0f;
            LastTransitionDuration = EngineMathF.Max(0f, crossFadeDuration);
            LastBlendWeight = LastTransitionDuration <= 0.0001f ? 1f : 0f;
            TotalTransitions++;
            return true;
        }

        /// <summary>Advances time, evaluates transitions with deterministic priority and returns the eased blend weight.</summary>
        public float Update(float deltaTime)
        {
            Diagnostics.Clear();
            LastTransitionsTaken = 0;
            if (string.IsNullOrEmpty(CurrentState))
            {
                if (!Initialize(out string initError))
                {
                    Diagnostics.Add(initError);
                    return 1f;
                }
            }

            float dt = EngineMathF.Max(0f, deltaTime);
            SceneAnimatorState current = FindState(CurrentState);
            if (current != null)
            {
                StateTime += dt * (float.IsNaN(current.Speed) ? 1f : current.Speed);
            }

            int guard = 0;
            int maxTransitions = EngineMath.Max(1, MaxTransitionsPerTick);
            while (guard++ < maxTransitions)
            {
                SceneAnimatorTransition chosen = SelectTransition(current);
                if (chosen == null)
                {
                    break;
                }

                if (chosen.ConsumeTriggers)
                {
                    for (int i = 0; i < chosen.Conditions.Count; i++)
                    {
                        SceneAnimatorCondition condition = chosen.Conditions[i];
                        SceneAnimatorParameter parameter = _parameters[condition.Parameter];
                        if (parameter.Kind == SceneAnimatorParameterKind.Trigger)
                        {
                            parameter.TriggerValue = false;
                        }
                    }
                }

                PreviousState = CurrentState;
                CurrentState = chosen.ToState;
                StateTime = 0f;
                LastTransitionDuration = chosen.Duration;
                LastBlendWeight = chosen.Duration <= 0.0001f ? 1f : 0f;
                LastTransitionsTaken++;
                TotalTransitions++;
                current = FindState(CurrentState);
                if (guard >= maxTransitions)
                {
                    Diagnostics.Add("Transition guard limit reached (" + maxTransitions + ").");
                }
            }

            if (LastTransitionDuration > 0.0001f && LastBlendWeight < 1f)
            {
                LastBlendWeight = EngineMath.Clamp(StateTime / LastTransitionDuration, 0f, 1f);
            }
            else
            {
                LastBlendWeight = 1f;
            }

            return LastBlendWeight;
        }

        /// <summary>
        /// Selects the transition using the specified current
        /// </summary>
        /// <param name="current">The current</param>
        /// <returns>The best</returns>
        private SceneAnimatorTransition SelectTransition(SceneAnimatorState current)
        {
            SceneAnimatorTransition best = null;
            int bestPriority = int.MinValue;
            for (int i = 0; i < Transitions.Count; i++)
            {
                SceneAnimatorTransition transition = Transitions[i];
                bool matchesSource = string.Equals(transition.FromState, SceneAnimatorTransition.AnyState,
                                         StringComparison.Ordinal) ||
                                     (current != null &&
                                      string.Equals(transition.FromState, current.Name, StringComparison.Ordinal));
                if (!matchesSource)
                {
                    continue;
                }

                if (current != null &&
                    string.Equals(transition.ToState, current.Name, StringComparison.Ordinal) &&
                    !transition.AllowSelf)
                {
                    continue;
                }

                if (transition.ExitTime >= 0f)
                {
                    float normalized = current == null || current.Length <= 0.0001f ? 0f : StateTime / current.Length;
                    if (normalized < transition.ExitTime - 0.0001f)
                    {
                        continue;
                    }
                }

                bool conditionsOk = true;
                for (int c = 0; c < transition.Conditions.Count; c++)
                {
                    if (!EvaluateCondition(transition.Conditions[c]))
                    {
                        conditionsOk = false;
                        break;
                    }
                }

                if (!conditionsOk)
                {
                    continue;
                }

                if (transition.Priority > bestPriority)
                {
                    bestPriority = transition.Priority;
                    best = transition;
                }
            }

            return best;
        }

        /// <summary>
        /// Evaluates the condition using the specified condition
        /// </summary>
        /// <param name="condition">The condition</param>
        /// <returns>The bool</returns>
        private bool EvaluateCondition(SceneAnimatorCondition condition)
        {
            if (!_parameters.TryGetValue(condition.Parameter, out SceneAnimatorParameter parameter))
            {
                return false;
            }

            switch (condition.Mode)
            {
                case SceneAnimatorConditionMode.If:
                    if (parameter.Kind == SceneAnimatorParameterKind.Trigger)
                    {
                        return parameter.TriggerValue;
                    }

                    if (parameter.Kind == SceneAnimatorParameterKind.Bool)
                    {
                        return parameter.BoolValue;
                    }

                    if (parameter.Kind == SceneAnimatorParameterKind.Int)
                    {
                        return parameter.IntValue != 0;
                    }

                    return parameter.FloatValue > 0.0001f;
                case SceneAnimatorConditionMode.IfNot:
                    if (parameter.Kind == SceneAnimatorParameterKind.Trigger)
                    {
                        return !parameter.TriggerValue;
                    }

                    if (parameter.Kind == SceneAnimatorParameterKind.Bool)
                    {
                        return !parameter.BoolValue;
                    }

                    if (parameter.Kind == SceneAnimatorParameterKind.Int)
                    {
                        return parameter.IntValue == 0;
                    }

                    return parameter.FloatValue <= 0.0001f;
                case SceneAnimatorConditionMode.Greater:
                    return ReadNumeric(parameter) > condition.Threshold;
                case SceneAnimatorConditionMode.Less:
                    return ReadNumeric(parameter) < condition.Threshold;
                case SceneAnimatorConditionMode.Equals:
                    if (parameter.Kind == SceneAnimatorParameterKind.Bool)
                    {
                        return parameter.BoolValue == condition.BoolValue;
                    }

                    if (parameter.Kind == SceneAnimatorParameterKind.Trigger)
                    {
                        return parameter.TriggerValue == condition.BoolValue;
                    }

                    return EngineMathF.Abs(ReadNumeric(parameter) - condition.Threshold) < 0.0001f;
                case SceneAnimatorConditionMode.NotEquals:
                    return !EvaluateCondition(new SceneAnimatorCondition
                    {
                        Parameter = condition.Parameter, Mode = SceneAnimatorConditionMode.Equals,
                        BoolValue = condition.BoolValue, Threshold = condition.Threshold
                    });
                default:
                    return false;
            }
        }

        /// <summary>
        /// Reads the numeric using the specified parameter
        /// </summary>
        /// <param name="parameter">The parameter</param>
        /// <returns>The float</returns>
        private static float ReadNumeric(SceneAnimatorParameter parameter)
        {
            switch (parameter.Kind)
            {
                case SceneAnimatorParameterKind.Int: return parameter.IntValue;
                case SceneAnimatorParameterKind.Float: return parameter.FloatValue;
                case SceneAnimatorParameterKind.Bool: return parameter.BoolValue ? 1f : 0f;
                default: return parameter.TriggerValue ? 1f : 0f;
            }
        }
    }

    /// <summary>A sample point in an animator blend space.</summary>
    public sealed class SceneAnimatorBlendSample
    {
        /// <summary>Gets or sets the first axis coordinate.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets the second axis coordinate.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets the timeline/clip identifier.</summary>
        public int TimelineId { get; set; }

        /// <summary>Creates a copy of the sample.</summary>
        public SceneAnimatorBlendSample Clone() => new SceneAnimatorBlendSample { X = X, Y = Y, TimelineId = TimelineId };
    }

    /// <summary>A single weighted blend result returned by a blend space.</summary>
    public readonly struct SceneAnimatorBlendWeight
    {
        /// <summary>Initializes a weighted sample result.</summary>
        public SceneAnimatorBlendWeight(int timelineId, float weight)
        {
            TimelineId = timelineId;
            Weight = weight;
        }

        /// <summary>Gets the timeline identifier.</summary>
        public int TimelineId { get; }

        /// <summary>Gets the normalized weight.</summary>
        public float Weight { get; }
    }

    /// <summary>One-dimensional linear blend space between typed samples.</summary>
    public sealed class SceneAnimatorBlendSpace1D
    {
        /// <summary>Gets the ordered samples.</summary>
        public List<SceneAnimatorBlendSample> Samples { get; } = new List<SceneAnimatorBlendSample>();

        /// <summary>Adds a sample and keeps the list sorted by X.</summary>
        public SceneAnimatorBlendSpace1D Add(float x, int timelineId)
        {
            Samples.Add(new SceneAnimatorBlendSample { X = x, TimelineId = timelineId });
            Samples.Sort((a, b) => a.X.CompareTo(b.X));
            return this;
        }

        /// <summary>Evaluates a coordinate, returning at most two normalized weighted samples.</summary>
        public List<SceneAnimatorBlendWeight> Evaluate(float x)
        {
            List<SceneAnimatorBlendWeight> result = new List<SceneAnimatorBlendWeight>();
            if (Samples.Count == 0)
            {
                return result;
            }

            if (Samples.Count == 1 || x <= Samples[0].X)
            {
                result.Add(new SceneAnimatorBlendWeight(Samples[0].TimelineId, 1f));
                return result;
            }

            if (x >= Samples[Samples.Count - 1].X)
            {
                result.Add(new SceneAnimatorBlendWeight(Samples[Samples.Count - 1].TimelineId, 1f));
                return result;
            }

            for (int i = 0; i < Samples.Count - 1; i++)
            {
                SceneAnimatorBlendSample left = Samples[i];
                SceneAnimatorBlendSample right = Samples[i + 1];
                if (x <= right.X)
                {
                    float span = right.X - left.X;
                    float t = (x - left.X) / EngineMathF.Max(span, 0.00001f);
                    if (left.TimelineId == right.TimelineId)
                    {
                        result.Add(new SceneAnimatorBlendWeight(left.TimelineId, 1f));
                    }
                    else
                    {
                        result.Add(new SceneAnimatorBlendWeight(left.TimelineId, 1f - t));
                        result.Add(new SceneAnimatorBlendWeight(right.TimelineId, t));
                    }

                    break;
                }
            }

            return result;
        }
    }

    /// <summary>Two-dimensional inverse-distance blend space with deterministic normalized weights.</summary>
    public sealed class SceneAnimatorBlendSpace2D
    {
        /// <summary>Gets the sample points.</summary>
        public List<SceneAnimatorBlendSample> Samples { get; } = new List<SceneAnimatorBlendSample>();

        /// <summary>Adds a sample point.</summary>
        public SceneAnimatorBlendSpace2D Add(float x, float y, int timelineId)
        {
            Samples.Add(new SceneAnimatorBlendSample { X = x, Y = y, TimelineId = timelineId });
            return this;
        }

        /// <summary>Evaluates a point using inverse-distance weights; exact hits return weight 1.</summary>
        public List<SceneAnimatorBlendWeight> Evaluate(float x, float y)
        {
            List<SceneAnimatorBlendWeight> result = new List<SceneAnimatorBlendWeight>();
            if (Samples.Count == 0)
            {
                return result;
            }

            for (int i = 0; i < Samples.Count; i++)
            {
                if (EngineMathF.Abs(Samples[i].X - x) < 0.00001f && EngineMathF.Abs(Samples[i].Y - y) < 0.00001f)
                {
                    result.Add(new SceneAnimatorBlendWeight(Samples[i].TimelineId, 1f));
                    return result;
                }
            }

            float total = 0f;
            float[] rawWeights = new float[Samples.Count];
            for (int i = 0; i < Samples.Count; i++)
            {
                float dx = Samples[i].X - x;
                float dy = Samples[i].Y - y;
                float distanceSquared = dx * dx + dy * dy;
                float weight = 1f / EngineMathF.Max(0.0001f, distanceSquared);
                rawWeights[i] = weight;
                total += weight;
            }

            for (int i = 0; i < Samples.Count; i++)
            {
                float normalized = rawWeights[i] / total;
                if (normalized > 0.0001f)
                {
                    result.Add(new SceneAnimatorBlendWeight(Samples[i].TimelineId, normalized));
                }
            }

            return result;
        }
    }
}
