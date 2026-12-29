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
    public sealed class SimulationSettings
    {
        public bool Paused;
        public float Speed = 1f;
        public float GlobalClockFrequency = 1f;
        public int GridSize = 24;
        public bool ShowGrid = true;
        public bool ShowSignals = true;
        public bool ShowLabels = true;
        public bool ShowDiagnostics = true;
        public bool CaptureHistory = true;
        public float TickMs = 10f;
        public int MaxTicksPerFrame = 500;
        public int MaxEvaluationsPerTick = 120;
    }

    internal sealed class SimTerminal
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string ComponentId = string.Empty;
        public TerminalDirection Direction;
        public TerminalKind Kind;
        public int Width = 1;
        public int NetId;
        public LogicSignal Driver;
        public LogicSignal Signal;

        public SimTerminal()
        {
            Driver = LogicSignal.HighZ;
            Signal = LogicSignal.HighZ;
        }
    }

    internal sealed class NodeStateSnapshot
    {
        public ComponentKind Kind;
        public LogicState State;
        public uint Value;
        public uint Value2;
        public uint[] Memory;
        public int SeqIndex;
        public float ElapsedMs;
        public float Phase;
        public LogicState PrevClock;
        public bool HasClockState;
        public bool CarryFlag;
    }

    internal sealed class SimNode
    {
        public string Id = string.Empty;
        public ComponentKind Kind;
        public CircuitComponent Source;
        public Dictionary<string, string> Props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<SimTerminal> Terminals = new List<SimTerminal>();
        public Dictionary<string, SimTerminal> ByName = new Dictionary<string, SimTerminal>(StringComparer.OrdinalIgnoreCase);
        public List<SimTerminal> Outputs = new List<SimTerminal>();
        public List<SimTerminal> Inputs = new List<SimTerminal>();

        public LogicState State = LogicState.Low;
        public uint Value;
        public uint Value2;
        public uint[] Memory;
        public int SeqIndex;
        public float ElapsedMs;
        public float Phase;
        public LogicState PrevClock = LogicState.Low;
        public bool HasClockState;
        public bool CarryFlag;
        public bool Oscillating;
        public int DelayTicks;
        public int EvaluationsThisTick;

        public string Get(string key, string fallback = "")
        {
            return Props.TryGetValue(key, out string value) ? value : fallback;
        }

        public int GetInt(string key, int fallback)
        {
            return int.TryParse(Get(key), out int value) ? value : fallback;
        }

        public float GetFloat(string key, float fallback)
        {
            return float.TryParse(Get(key), NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : fallback;
        }

        public bool GetBool(string key, bool fallback = false)
        {
            string raw = Get(key);
            if (string.IsNullOrEmpty(raw)) return fallback;
            return raw == "1" || raw.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        public void Set(string key, string value)
        {
            if (string.IsNullOrEmpty(key)) return;
            Props[key] = value ?? string.Empty;
        }

        public SimTerminal Terminal(string name)
        {
            return ByName.TryGetValue(name ?? string.Empty, out SimTerminal terminal) ? terminal : null;
        }

        public LogicSignal InputSignal(string name)
        {
            SimTerminal t = Terminal(name);
            return t != null ? t.Signal : LogicSignal.HighZ;
        }

        public int? InputBit(string name)
        {
            return SignalMath.AsBit(InputSignal(name));
        }

        public int? InputValue(string name, int width)
        {
            return SignalMath.AsValue(InputSignal(name), width);
        }

        public bool SetOutput(string name, LogicSignal signal)
        {
            SimTerminal t = Terminal(name);
            if (t == null) return false;
            LogicSignal normalized = new LogicSignal(signal.State, signal.Value & SignalMath.Mask(t.Width), t.Width);
            if (t.Driver.EqualsSignal(normalized) && t.Driver.Width == t.Width) return false;
            t.Driver = normalized;
            return true;
        }

        public void ForceOutput(string name, LogicSignal signal)
        {
            SimTerminal t = Terminal(name);
            if (t == null) return;
            t.Driver = new LogicSignal(signal.State, signal.Value & SignalMath.Mask(t.Width), t.Width);
        }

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
