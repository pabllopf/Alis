// --------------------------------------------------------------------------
//  File:SimulationModels.cs
//  Alis: CIRCUIT MASTER - runtime nodes, terminals and simulation settings
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The simulation settings class
    /// </summary>
    public sealed class SimulationSettings
    {
        /// <summary>
        /// The paused
        /// </summary>
        public bool Paused;
        /// <summary>
        /// The speed
        /// </summary>
        public float Speed = 1f;
        /// <summary>
        /// The global clock frequency
        /// </summary>
        public float GlobalClockFrequency = 1f;
        /// <summary>
        /// The grid size
        /// </summary>
        public int GridSize = 24;
        /// <summary>
        /// The show grid
        /// </summary>
        public bool ShowGrid = true;
        /// <summary>
        /// The show signals
        /// </summary>
        public bool ShowSignals = true;
        /// <summary>
        /// The show labels
        /// </summary>
        public bool ShowLabels = true;
        /// <summary>
        /// The show diagnostics
        /// </summary>
        public bool ShowDiagnostics = true;
        /// <summary>
        /// The capture history
        /// </summary>
        public bool CaptureHistory = true;
        /// <summary>
        /// The tick ms
        /// </summary>
        public float TickMs = 10f;
        /// <summary>
        /// The max ticks per frame
        /// </summary>
        public int MaxTicksPerFrame = 500;
        /// <summary>
        /// The max evaluations per tick
        /// </summary>
        public int MaxEvaluationsPerTick = 120;
    }

    /// <summary>
    /// The sim terminal class
    /// </summary>
    internal sealed class SimTerminal
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ComponentId = string.Empty;
        /// <summary>
        /// The direction
        /// </summary>
        public TerminalDirection Direction;
        /// <summary>
        /// The kind
        /// </summary>
        public TerminalKind Kind;
        /// <summary>
        /// The width
        /// </summary>
        public int Width = 1;
        /// <summary>
        /// The net id
        /// </summary>
        public int NetId;
        /// <summary>
        /// The driver
        /// </summary>
        public LogicSignal Driver;
        /// <summary>
        /// The signal
        /// </summary>
        public LogicSignal Signal;

        /// <summary>
        /// Initializes a new instance of the <see cref="SimTerminal"/> class
        /// </summary>
        public SimTerminal()
        {
            Driver = LogicSignal.HighZ;
            Signal = LogicSignal.HighZ;
        }
    }

    /// <summary>
    /// The node state snapshot class
    /// </summary>
    internal sealed class NodeStateSnapshot
    {
        /// <summary>
        /// The kind
        /// </summary>
        public ComponentKind Kind;
        /// <summary>
        /// The state
        /// </summary>
        public LogicState State;
        /// <summary>
        /// The value
        /// </summary>
        public uint Value;
        /// <summary>
        /// The value
        /// </summary>
        public uint Value2;
        /// <summary>
        /// The memory
        /// </summary>
        public uint[] Memory;
        /// <summary>
        /// The seq index
        /// </summary>
        public int SeqIndex;
        /// <summary>
        /// The elapsed ms
        /// </summary>
        public float ElapsedMs;
        /// <summary>
        /// The phase
        /// </summary>
        public float Phase;
        /// <summary>
        /// The prev clock
        /// </summary>
        public LogicState PrevClock;
        /// <summary>
        /// The has clock state
        /// </summary>
        public bool HasClockState;
        /// <summary>
        /// The carry flag
        /// </summary>
        public bool CarryFlag;
    }

    /// <summary>
    /// The sim node class
    /// </summary>
    internal sealed class SimNode
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The kind
        /// </summary>
        public ComponentKind Kind;
        /// <summary>
        /// The source
        /// </summary>
        public CircuitComponent Source;
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        public Dictionary<string, string> Props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The sim terminal
        /// </summary>
        public List<SimTerminal> Terminals = new List<SimTerminal>();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        public Dictionary<string, SimTerminal> ByName = new Dictionary<string, SimTerminal>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The sim terminal
        /// </summary>
        public List<SimTerminal> Outputs = new List<SimTerminal>();
        /// <summary>
        /// The sim terminal
        /// </summary>
        public List<SimTerminal> Inputs = new List<SimTerminal>();

        /// <summary>
        /// The low
        /// </summary>
        public LogicState State = LogicState.Low;
        /// <summary>
        /// The value
        /// </summary>
        public uint Value;
        /// <summary>
        /// The value
        /// </summary>
        public uint Value2;
        /// <summary>
        /// The memory
        /// </summary>
        public uint[] Memory;
        /// <summary>
        /// The seq index
        /// </summary>
        public int SeqIndex;
        /// <summary>
        /// The elapsed ms
        /// </summary>
        public float ElapsedMs;
        /// <summary>
        /// The phase
        /// </summary>
        public float Phase;
        /// <summary>
        /// The low
        /// </summary>
        public LogicState PrevClock = LogicState.Low;
        /// <summary>
        /// The has clock state
        /// </summary>
        public bool HasClockState;
        /// <summary>
        /// The carry flag
        /// </summary>
        public bool CarryFlag;
        /// <summary>
        /// The oscillating
        /// </summary>
        public bool Oscillating;
        /// <summary>
        /// The delay ticks
        /// </summary>
        public int DelayTicks;
        /// <summary>
        /// The evaluations this tick
        /// </summary>
        public int EvaluationsThisTick;

        /// <summary>
        /// Gets the key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The string</returns>
        public string Get(string key, string fallback = "")
        {
            return Props.TryGetValue(key, out string value) ? value : fallback;
        }

        /// <summary>
        /// Gets the int using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        public int GetInt(string key, int fallback)
        {
            return int.TryParse(Get(key), out int value) ? value : fallback;
        }

        /// <summary>
        /// Gets the float using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        public float GetFloat(string key, float fallback)
        {
            return float.TryParse(Get(key), NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : fallback;
        }

        /// <summary>
        /// Gets the bool using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The bool</returns>
        public bool GetBool(string key, bool fallback = false)
        {
            string raw = Get(key);
            if (string.IsNullOrEmpty(raw)) return fallback;
            return raw == "1" || raw.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Sets the key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="value">The value</param>
        public void Set(string key, string value)
        {
            if (string.IsNullOrEmpty(key)) return;
            Props[key] = value ?? string.Empty;
        }

        /// <summary>
        /// Terminals the name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The sim terminal</returns>
        public SimTerminal Terminal(string name)
        {
            return ByName.TryGetValue(name ?? string.Empty, out SimTerminal terminal) ? terminal : null;
        }

        /// <summary>
        /// Inputs the signal using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The logic signal</returns>
        public LogicSignal InputSignal(string name)
        {
            SimTerminal t = Terminal(name);
            return t != null ? t.Signal : LogicSignal.HighZ;
        }

        /// <summary>
        /// Inputs the bit using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The int</returns>
        public int? InputBit(string name)
        {
            return SignalMath.AsBit(InputSignal(name));
        }

        /// <summary>
        /// Inputs the value using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <param name="width">The width</param>
        /// <returns>The int</returns>
        public int? InputValue(string name, int width)
        {
            return SignalMath.AsValue(InputSignal(name), width);
        }

        /// <summary>
        /// Sets the output using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <param name="signal">The signal</param>
        /// <returns>The bool</returns>
        public bool SetOutput(string name, LogicSignal signal)
        {
            SimTerminal t = Terminal(name);
            if (t == null) return false;
            LogicSignal normalized = new LogicSignal(signal.State, signal.Value & SignalMath.Mask(t.Width), t.Width);
            if (t.Driver.EqualsSignal(normalized) && t.Driver.Width == t.Width) return false;
            t.Driver = normalized;
            return true;
        }

        /// <summary>
        /// Forces the output using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <param name="signal">The signal</param>
        public void ForceOutput(string name, LogicSignal signal)
        {
            SimTerminal t = Terminal(name);
            if (t == null) return;
            t.Driver = new LogicSignal(signal.State, signal.Value & SignalMath.Mask(t.Width), t.Width);
        }

        /// <summary>
        /// Captures the state
        /// </summary>
        /// <returns>The node state snapshot</returns>
        public NodeStateSnapshot CaptureState()
        {
            return new NodeStateSnapshot
            {
                Kind = Kind, State = State, Value = Value, Value2 = Value2,
                Memory = Memory != null ? (uint[]) Memory.Clone() : null,
                SeqIndex = SeqIndex, ElapsedMs = ElapsedMs, Phase = Phase,
                PrevClock = PrevClock, HasClockState = HasClockState, CarryFlag = CarryFlag
            };
        }

        /// <summary>
        /// Restores the state using the specified snap
        /// </summary>
        /// <param name="snap">The snap</param>
        public void RestoreState(NodeStateSnapshot snap)
        {
            if (snap == null || snap.Kind != Kind) return;
            State = snap.State; Value = snap.Value; Value2 = snap.Value2;
            Memory = snap.Memory != null ? (uint[]) snap.Memory.Clone() : null;
            SeqIndex = snap.SeqIndex; ElapsedMs = snap.ElapsedMs; Phase = snap.Phase;
            PrevClock = snap.PrevClock; HasClockState = snap.HasClockState; CarryFlag = snap.CarryFlag;
        }
    }
}
