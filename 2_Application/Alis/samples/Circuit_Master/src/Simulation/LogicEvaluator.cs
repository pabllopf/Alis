// --------------------------------------------------------------------------
//  File:LogicEvaluator.cs
//  Alis: CIRCUIT MASTER - digital component behavior, truth tables and sequential logic
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The logic evaluator class
    /// </summary>
    internal static class LogicEvaluator
    {
        /// <summary>
        /// Initializes the node state using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        public static void InitializeNodeState(SimNode node)
        {
            switch (node.Kind)
            {
                case ComponentKind.SrLatch:
                case ComponentKind.SrFlipFlop:
                case ComponentKind.JkFlipFlop:
                case ComponentKind.TFlipFlop:
                case ComponentKind.MemoryBit:
                    node.State = node.GetInt("Initial", 0) != 0 ? LogicState.High : LogicState.Low;
                    break;
                case ComponentKind.DFlipFlop:
                    node.State = node.GetInt("Initial", 0) != 0 ? LogicState.High : LogicState.Low;
                    break;
                case ComponentKind.DLatch:
                    node.State = node.GetInt("Initial", 0) != 0 ? LogicState.High : LogicState.Low;
                    break;
                case ComponentKind.Register:
                    node.Value = (uint)node.GetInt("Initial", 0) & SignalMath.Mask(OutputWidth(node, "Q", 4));
                    node.State = LogicState.High;
                    break;
                case ComponentKind.BinaryCounter:
                    node.Value = (uint)node.GetInt("Initial", 0) & SignalMath.Mask(OutputWidth(node, "Q", 4));
                    break;
                case ComponentKind.DecadeCounter:
                    node.Value = (uint)Math.Abs(node.GetInt("Initial", 0)) % 10u;
                    break;
                case ComponentKind.ShiftRegister:
                    node.Value = (uint)node.GetInt("Initial", 0) & SignalMath.Mask(OutputWidth(node, "Q", 4));
                    node.State = LogicState.High;
                    break;
                case ComponentKind.StateController:
                    node.SeqIndex = Math.Abs(node.GetInt("Initial", 0)) % 4;
                    break;
                case ComponentKind.SequenceGenerator:
                    node.SeqIndex = 0;
                    break;
                case ComponentKind.RegisterFile:
                {
                    int count = Math.Max(2, Math.Min(16, node.GetInt("Count", 4)));
                    node.Memory = new uint[count];
                    break;
                }
                case ComponentKind.Ram:
                {
                    int ab = Math.Max(1, Math.Min(8, node.GetInt("AddrBits", 3)));
                    node.Memory = new uint[1 << ab];
                    break;
                }
                case ComponentKind.Rom:
                    break;
            }
        }

        /// <summary>
        /// Inputs the width using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        private static int InputWidth(SimNode node, string name, int fallback)
        {
            SimTerminal t = node.Terminal(name);
            return t != null ? t.Width : fallback;
        }

        /// <summary>
        /// Outputs the width using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        private static int OutputWidth(SimNode node, string name, int fallback)
        {
            SimTerminal t = node.Terminal(name);
            return t != null ? t.Width : fallback;
        }

        /// <summary>
        /// Bits the node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        /// <returns>The bool</returns>
        private static bool Bit(SimNode node, string name, out bool value)
        {
            int? b = node.InputBit(name);
            if (!b.HasValue) { value = false; return false; }
            value = b.Value != 0;
            return true;
        }

        /// <summary>
        /// Outs the bit using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="name">The name</param>
        /// <param name="bit">The bit</param>
        /// <returns>The bool</returns>
        private static bool OutBit(SimNode node, string name, int? bit)
        {
            return node.SetOutput(name, SignalMath.MakeBit(bit));
        }

        /// <summary>
        /// Outs the bus using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        /// <param name="width">The width</param>
        /// <returns>The bool</returns>
        private static bool OutBus(SimNode node, string name, int? value, int width)
        {
            return node.SetOutput(name, SignalMath.MakeBus(value, width));
        }

        /// <summary>
        /// Stores the sink using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="signal">The signal</param>
        private static void StoreSink(SimNode node, LogicSignal signal)
        {
            node.State = signal.State;
            node.Value = signal.State == LogicState.Low ? 0u : signal.State == LogicState.High ? signal.Value : 0u;
        }

        /// <summary>
        /// Sinks the node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="input">The input</param>
        /// <param name="signal">The signal</param>
        /// <returns>The bool</returns>
        private static bool Sink(SimNode node, string input, LogicSignal signal)
        {
            LogicState oldState = node.State;
            uint oldValue = node.Value;
            StoreSink(node, signal);
            return oldState != node.State || oldValue != node.Value;
        }

        /// <summary>
        /// Logics the op using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="values">The values</param>
        /// <returns>The int</returns>
        private static int? LogicOp(ComponentKind kind, List<int?> values)
        {
            for (int i = 0; i < values.Count; i++) if (!values[i].HasValue) return null;
            switch (kind)
            {
                case ComponentKind.And:
                case ComponentKind.Nand:
                {
                    bool r = true;
                    for (int i = 0; i < values.Count; i++) r &= values[i].Value != 0;
                    if (kind == ComponentKind.Nand) r = !r;
                    return r ? 1 : 0;
                }
                case ComponentKind.Or:
                case ComponentKind.Nor:
                case ComponentKind.Buffer:
                {
                    bool r = false;
                    for (int i = 0; i < values.Count; i++) r |= values[i].Value != 0;
                    if (kind == ComponentKind.Nor) r = !r;
                    return r ? 1 : 0;
                }
                case ComponentKind.Xor:
                case ComponentKind.Xnor:
                {
                    int parity = 0;
                    for (int i = 0; i < values.Count; i++) parity ^= values[i].Value != 0 ? 1 : 0;
                    if (kind == ComponentKind.Xnor) parity ^= 1;
                    return parity;
                }
                case ComponentKind.Not:
                    return values.Count > 0 && values[0].HasValue ? (values[0].Value == 0 ? 1 : 0) : (int?)null;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Evaluates the combinational using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <returns>The changed</returns>
        public static bool EvaluateCombinational(SimNode node)
        {
            bool changed = false;
            switch (node.Kind)
            {
                case ComponentKind.And:
                case ComponentKind.Or:
                case ComponentKind.Not:
                case ComponentKind.Nand:
                case ComponentKind.Nor:
                case ComponentKind.Xor:
                case ComponentKind.Xnor:
                case ComponentKind.Buffer:
                {
                    int count = 0;
                    for (int i = 0; i < node.Inputs.Count; i++)
                    {
                        if (node.Inputs[i].Name == "Y") continue;
                        count++;
                    }
                    List<int?> values = new List<int?>();
                    char[] names = { 'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H' };
                    if (node.Kind == ComponentKind.Not || node.Kind == ComponentKind.Buffer)
                    {
                        values.Add(node.InputBit("A"));
                    }
                    else
                    {
                        int inputs = Math.Max(2, Math.Min(8, node.GetInt("Inputs", 2)));
                        for (int i = 0; i < inputs; i++) values.Add(node.InputBit(names[i].ToString()));
                    }
                    int? result = LogicOp(node.Kind, values);
                    changed |= OutBit(node, "Y", result);
                    break;
                }
                case ComponentKind.TriStateBuffer:
                {
                    int? en = node.InputBit("EN");
                    if (en.HasValue && en.Value == 0)
                    {
                        changed |= node.SetOutput("Y", LogicSignal.HighZ);
                    }
                    else if (en.HasValue && en.Value == 1)
                    {
                        changed |= OutBit(node, "Y", node.InputBit("A"));
                    }
                    else
                    {
                        changed |= node.SetOutput("Y", LogicSignal.Unknown);
                    }
                    break;
                }
                case ComponentKind.Switch:
                case ComponentKind.PushButton:
                case ComponentKind.DigitalInput:
                case ComponentKind.PresenceSensor:
                {
                    bool value = node.GetBool("Value", false);
                    changed |= node.SetOutput("Q", SignalMath.MakeBit(value ? 1 : 0));
                    break;
                }
                case ComponentKind.DipSwitch:
                {
                    int bits = Math.Max(1, Math.Min(16, node.GetInt("Bits", 4)));
                    uint value = (uint)node.GetInt("Value", 0);
                    for (int i = 0; i < bits; i++)
                    {
                        int? bit = ((value >> i) & 1u) != 0 ? 1 : 0;
                        changed |= OutBit(node, "Q" + i, bit);
                    }
                    break;
                }
                case ComponentKind.Selector:
                {
                    int width = OutputWidth(node, "Q", 4);
                    int value = Math.Abs(node.GetInt("Value", 0));
                    changed |= OutBus(node, "Q", value, width);
                    break;
                }
                case ComponentKind.TemperatureSensor:
                {
                    float temp = node.GetFloat("Temperature", 22f);
                    float threshold = node.GetFloat("Threshold", 30f);
                    bool hot = temp >= threshold;
                    changed |= OutBit(node, "Q", hot ? 1 : 0);
                    changed |= OutBit(node, "QN", hot ? 0 : 1);
                    break;
                }
                case ComponentKind.Led:
                case ComponentKind.Lamp:
                case ComponentKind.Buzzer:
                    changed |= Sink(node, "A", node.InputSignal("A"));
                    break;
                case ComponentKind.LedRgb:
                {
                    int? r = node.InputBit("R"), g = node.InputBit("G"), b = node.InputBit("B");
                    uint val = (uint)((r == 1 ? 1 : 0) | (g == 1 ? 2 : 0) | (b == 1 ? 4 : 0));
                    LogicState st = !r.HasValue || !g.HasValue || !b.HasValue ? LogicState.Unknown : (val == 0 ? LogicState.Low : LogicState.High);
                    bool ch = node.State != st || node.Value != val;
                    node.State = st; node.Value = val; changed |= ch;
                    break;
                }
                case ComponentKind.SevenSegment:
                {
                    LogicSignal s = node.InputSignal("D");
                    int? v = SignalMath.AsValue(s, 4);
                    LogicState st = v.HasValue ? LogicState.High : (s.State == LogicState.HighZ ? LogicState.HighZ : LogicState.Unknown);
                    bool ch = node.State != st || node.Value != (uint)(v ?? 0);
                    node.State = st; node.Value = (uint)(v ?? 0); changed |= ch;
                    break;
                }
                case ComponentKind.LedMatrix:
                {
                    LogicSignal s = node.InputSignal("D");
                    int? v = SignalMath.AsValue(s, 16);
                    LogicState st = v.HasValue ? LogicState.High : (s.State == LogicState.HighZ ? LogicState.HighZ : LogicState.Unknown);
                    bool ch = node.State != st || node.Value != (uint)(v ?? 0);
                    node.State = st; node.Value = (uint)(v ?? 0); changed |= ch;
                    break;
                }
                case ComponentKind.HexDisplay:
                case ComponentKind.BinaryIndicator:
                {
                    int w = InputWidth(node, "D", 8);
                    LogicSignal s = node.InputSignal("D");
                    int? v = SignalMath.AsValue(s, w);
                    LogicState st = v.HasValue ? LogicState.High : (s.State == LogicState.HighZ ? LogicState.HighZ : LogicState.Unknown);
                    bool ch = node.State != st || node.Value != (uint)(v ?? 0);
                    node.State = st; node.Value = (uint)(v ?? 0); changed |= ch;
                    break;
                }
                case ComponentKind.DigitalOutput:
                {
                    int w = InputWidth(node, "D", 1);
                    LogicSignal s = node.InputSignal("D");
                    int? v = SignalMath.AsValue(s, w);
                    LogicState st = v.HasValue ? (w == 1 ? (v.Value != 0 ? LogicState.High : LogicState.Low) : LogicState.High) : s.State;
                    bool ch = node.State != st || node.Value != (uint)(v ?? 0);
                    node.State = st; node.Value = (uint)(v ?? 0); changed |= ch;
                    break;
                }
                case ComponentKind.Mux:
                {
                    int sel = Math.Max(1, Math.Min(3, node.GetInt("SelectBits", 2)));
                    int? select = ReadSelect(node, "S", sel);
                    if (!select.HasValue) changed |= OutBit(node, "Y", null);
                    else
                    {
                        int idx = select.Value & ((1 << sel) - 1);
                        changed |= OutBit(node, "Y", node.InputBit("D" + idx));
                    }
                    break;
                }
                case ComponentKind.Demux:
                {
                    int sel = Math.Max(1, Math.Min(3, node.GetInt("SelectBits", 2)));
                    int outputs = 1 << sel;
                    int? select = ReadSelect(node, "S", sel);
                    int? data = node.InputBit("D");
                    for (int i = 0; i < outputs; i++)
                    {
                        int? value = !select.HasValue ? (int?)null : (select.Value == i ? data : 0);
                        changed |= OutBit(node, "Y" + i, value);
                    }
                    break;
                }
                case ComponentKind.Encoder:
                {
                    int inputs = node.GetInt("Inputs", 4) <= 4 ? 4 : 8;
                    int bits = inputs == 4 ? 2 : 3;
                    bool anyHigh = false, anyUnknown = false;
                    int index = 0;
                    for (int i = 0; i < inputs; i++)
                    {
                        int? bit = node.InputBit("I" + i);
                        if (!bit.HasValue) anyUnknown = true;
                        else if (bit.Value == 1) { anyHigh = true; index = i; }
                    }
                    if (anyHigh)
                    {
                        for (int b = 0; b < bits; b++) changed |= OutBit(node, "Y" + b, ((index >> b) & 1) != 0 ? 1 : 0);
                        changed |= OutBit(node, "VALID", 1);
                    }
                    else if (anyUnknown)
                    {
                        for (int b = 0; b < bits; b++) changed |= OutBit(node, "Y" + b, null);
                        changed |= OutBit(node, "VALID", null);
                    }
                    else
                    {
                        for (int b = 0; b < bits; b++) changed |= OutBit(node, "Y" + b, 0);
                        changed |= OutBit(node, "VALID", 0);
                    }
                    break;
                }
                case ComponentKind.Decoder:
                {
                    int sel = Math.Max(1, Math.Min(3, node.GetInt("SelectBits", 2)));
                    int outputs = 1 << sel;
                    int? en = node.InputBit("EN");
                    int? select = ReadSelect(node, "A", sel);
                    if (en.HasValue && en.Value == 0)
                    {
                        for (int i = 0; i < outputs; i++) changed |= OutBit(node, "Y" + i, 0);
                    }
                    else if (en.HasValue && en.Value == 1 && select.HasValue)
                    {
                        int idx = select.Value & (outputs - 1);
                        for (int i = 0; i < outputs; i++) changed |= OutBit(node, "Y" + i, i == idx ? 1 : 0);
                    }
                    else
                    {
                        for (int i = 0; i < outputs; i++) changed |= OutBit(node, "Y" + i, null);
                    }
                    break;
                }
                case ComponentKind.Comparator:
                {
                    int? a = node.InputBit("A"), b = node.InputBit("B");
                    if (!a.HasValue || !b.HasValue)
                    {
                        changed |= OutBit(node, "GT", null);
                        changed |= OutBit(node, "EQ", null);
                        changed |= OutBit(node, "LT", null);
                    }
                    else
                    {
                        changed |= OutBit(node, "GT", a.Value > b.Value ? 1 : 0);
                        changed |= OutBit(node, "EQ", a.Value == b.Value ? 1 : 0);
                        changed |= OutBit(node, "LT", a.Value < b.Value ? 1 : 0);
                    }
                    break;
                }
                case ComponentKind.HalfAdder:
                {
                    int? a = node.InputBit("A"), b = node.InputBit("B");
                    if (!a.HasValue || !b.HasValue)
                    {
                        changed |= OutBit(node, "SUM", null); changed |= OutBit(node, "CARRY", null);
                    }
                    else
                    {
                        changed |= OutBit(node, "SUM", (a.Value ^ b.Value) != 0 ? 1 : 0);
                        changed |= OutBit(node, "CARRY", (a.Value & b.Value) != 0 ? 1 : 0);
                    }
                    break;
                }
                case ComponentKind.FullAdder:
                {
                    int? a = node.InputBit("A"), b = node.InputBit("B"), c = node.InputBit("CIN");
                    if (!a.HasValue || !b.HasValue || !c.HasValue)
                    {
                        changed |= OutBit(node, "SUM", null); changed |= OutBit(node, "COUT", null);
                    }
                    else
                    {
                        int sum = a.Value + b.Value + c.Value;
                        changed |= OutBit(node, "SUM", (sum & 1) != 0 ? 1 : 0);
                        changed |= OutBit(node, "COUT", (sum >> 1) & 1);
                    }
                    break;
                }
                case ComponentKind.Adder:
                {
                    int w = OutputWidth(node, "SUM", 4);
                    int? a = node.InputValue("A", w), b = node.InputValue("B", w), c = node.InputBit("CIN");
                    if (!a.HasValue || !b.HasValue || !c.HasValue)
                    {
                        changed |= OutBus(node, "SUM", null, w); changed |= OutBit(node, "COUT", null);
                    }
                    else
                    {
                        int sum = a.Value + b.Value + c.Value;
                        changed |= OutBus(node, "SUM", sum & (int)SignalMath.Mask(w), w);
                        changed |= OutBit(node, "COUT", (sum >> w) & 1);
                    }
                    break;
                }
                case ComponentKind.Subtractor:
                {
                    int w = OutputWidth(node, "DIFF", 4);
                    int? a = node.InputValue("A", w), b = node.InputValue("B", w), bin = node.InputBit("BIN");
                    if (!a.HasValue || !b.HasValue || !bin.HasValue)
                    {
                        changed |= OutBus(node, "DIFF", null, w); changed |= OutBit(node, "BOUT", null);
                    }
                    else
                    {
                        int diff = a.Value - b.Value - bin.Value;
                        changed |= OutBus(node, "DIFF", diff & (int)SignalMath.Mask(w), w);
                        changed |= OutBit(node, "BOUT", diff < 0 ? 1 : 0);
                    }
                    break;
                }
                case ComponentKind.Alu:
                {
                    int w = OutputWidth(node, "Y", 4);
                    int? a = node.InputValue("A", w), b = node.InputValue("B", w);
                    int? op0 = node.InputBit("OP0"), op1 = node.InputBit("OP1");
                    if (!a.HasValue || !b.HasValue || !op0.HasValue || !op1.HasValue)
                    {
                        changed |= OutBus(node, "Y", null, w);
                        changed |= OutBit(node, "ZERO", null);
                        changed |= OutBit(node, "CARRY", null);
                    }
                    else
                    {
                        int mask = (int)SignalMath.Mask(w);
                        int op = (op0.Value & 1) | ((op1.Value & 1) << 1);
                        int result;
                        int carry = 0;
                        switch (op)
                        {
                            case 0: { int full = a.Value + b.Value; result = full & mask; carry = (full >> w) & 1; break; }
                            case 1: { int full = a.Value - b.Value; result = full & mask; carry = full < 0 ? 1 : 0; break; }
                            case 2: result = a.Value & b.Value; break;
                            default: result = a.Value | b.Value; break;
                        }
                        changed |= OutBus(node, "Y", result, w);
                        changed |= OutBit(node, "ZERO", result == 0 ? 1 : 0);
                        changed |= OutBit(node, "CARRY", carry);
                    }
                    break;
                }
                case ComponentKind.SrLatch:
                {
                    int? s = node.InputBit("S"), r = node.InputBit("R");
                    if (s.HasValue && r.HasValue)
                    {
                        if (s.Value == 1 && r.Value == 1) node.State = LogicState.Unknown;
                        else if (s.Value == 1) node.State = LogicState.High;
                        else if (r.Value == 1) node.State = LogicState.Low;
                    }
                    else node.State = LogicState.Unknown;
                    changed |= OutputLatch(node);
                    break;
                }
                case ComponentKind.DLatch:
                {
                    int? en = node.InputBit("EN"), d = node.InputBit("D");
                    if (en.HasValue && en.Value == 1)
                    {
                        if (!d.HasValue) node.State = LogicState.Unknown;
                        else node.State = d.Value != 0 ? LogicState.High : LogicState.Low;
                    }
                    changed |= OutputLatch(node);
                    break;
                }
                case ComponentKind.MemoryBit:
                {
                    int? we = node.InputBit("WE"), d = node.InputBit("D");
                    if (we.HasValue && we.Value == 1)
                    {
                        if (!d.HasValue) node.State = LogicState.Unknown;
                        else node.State = d.Value != 0 ? LogicState.High : LogicState.Low;
                    }
                    changed |= OutBit(node, "Q", StateToBit(node.State));
                    break;
                }
                case ComponentKind.Bus4:
                case ComponentKind.Bus8:
                case ComponentKind.Bus16:
                case ComponentKind.BusCustom:
                {
                    int w = OutputWidth(node, "Y", 4);
                    LogicSignal input = node.InputSignal("A");
                    int? v = SignalMath.AsValue(input, w);
                    changed |= node.SetOutput("Y", v.HasValue ? SignalMath.MakeBus(v, w) :
                        input.State == LogicState.HighZ ? LogicSignal.HighZWidth(w) : LogicSignal.UnknownWidth(w));
                    break;
                }
                case ComponentKind.BusSplitter:
                {
                    int w = InputWidth(node, "D", 4);
                    LogicSignal input = node.InputSignal("D");
                    int? v = SignalMath.AsValue(input, w);
                    for (int i = 0; i < w; i++)
                        changed |= OutBit(node, "B" + i, v.HasValue ? ((v.Value >> i) & 1) : (int?)null);
                    break;
                }
                case ComponentKind.BusMerger:
                {
                    int w = OutputWidth(node, "D", 4);
                    int value = 0;
                    bool valid = true;
                    for (int i = 0; i < w; i++)
                    {
                        int? bit = node.InputBit("B" + i);
                        if (!bit.HasValue) { valid = false; break; }
                        if (bit.Value != 0) value |= 1 << i;
                    }
                    changed |= node.SetOutput("D", valid ? SignalMath.MakeBus(value, w) :
                        node.InputSignal("B0").State == LogicState.HighZ ? LogicSignal.HighZWidth(w) : LogicSignal.UnknownWidth(w));
                    break;
                }
                case ComponentKind.LogicRelay:
                {
                    int? a = node.InputBit("A");
                    changed |= OutBit(node, "NO", a);
                    changed |= OutBit(node, "NC", a.HasValue ? (a.Value == 0 ? 1 : 0) : (int?)null);
                    break;
                }
                case ComponentKind.Motor:
                {
                    int? en = node.InputBit("EN");
                    int? dir = node.InputBit("DIR");
                    changed |= OutBit(node, "RUN", en.HasValue ? (en.Value == 1 ? 1 : 0) : (int?)null);
                    int dirVal = dir.HasValue && dir.Value == 1 ? 1 : 0;
                    if (!node.HasClockState) { node.HasClockState = true; node.Value = (uint)dirVal; }
                    else node.Value = (uint)dirVal;
                    break;
                }
                case ComponentKind.RegisterFile:
                case ComponentKind.Ram:
                    changed |= RefreshMemoryRead(node);
                    break;
                case ComponentKind.Rom:
                    changed |= RefreshRomRead(node);
                    break;
                default:
                    break;
            }
            return changed;
        }

        /// <summary>
        /// Reads the select using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="prefix">The prefix</param>
        /// <param name="bits">The bits</param>
        /// <returns>The value</returns>
        private static int? ReadSelect(SimNode node, string prefix, int bits)
        {
            int value = 0;
            for (int i = 0; i < bits; i++)
            {
                int? b = node.InputBit(prefix + i);
                if (!b.HasValue) return null;
                if (b.Value != 0) value |= 1 << i;
            }
            return value;
        }

        /// <summary>
        /// States the to bit using the specified state
        /// </summary>
        /// <param name="state">The state</param>
        /// <returns>The int</returns>
        public static int? StateToBit(LogicState state)
        {
            if (state == LogicState.Low) return 0;
            if (state == LogicState.High) return 1;
            return null;
        }

        /// <summary>
        /// Outputs the latch using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <returns>The changed</returns>
        private static bool OutputLatch(SimNode node)
        {
            bool changed = OutBit(node, "Q", StateToBit(node.State));
            int? qn = StateToBit(node.State);
            changed |= OutBit(node, "QN", qn.HasValue ? (qn.Value == 0 ? 1 : 0) : (int?)null);
            return changed;
        }

        /// <summary>
        /// Refreshes the memory read using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <returns>The bool</returns>
        private static bool RefreshMemoryRead(SimNode node)
        {
            int width = OutputWidth(node, "Q", 4);
            SimTerminal addrTerm = node.Terminal("ADDR");
            int addrBits = addrTerm != null ? addrTerm.Width : 3;
            LogicSignal addrSig = node.InputSignal("ADDR");
            int? addr = SignalMath.AsValue(addrSig, addrBits);
            if (!addr.HasValue || node.Memory == null || addr.Value < 0 || addr.Value >= node.Memory.Length)
            {
                return node.SetOutput("Q", addrSig.State == LogicState.HighZ ? LogicSignal.HighZWidth(width) : LogicSignal.UnknownWidth(width));
            }
            uint value = node.Memory[addr.Value] & SignalMath.Mask(width);
            node.Value = value;
            return node.SetOutput("Q", SignalMath.MakeBus((int)value, width));
        }

        /// <summary>
        /// Refreshes the rom read using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <returns>The bool</returns>
        private static bool RefreshRomRead(SimNode node)
        {
            int width = OutputWidth(node, "Q", 4);
            SimTerminal addrTerm = node.Terminal("ADDR");
            int addrBits = addrTerm != null ? addrTerm.Width : 3;
            LogicSignal addrSig = node.InputSignal("ADDR");
            int? addr = SignalMath.AsValue(addrSig, addrBits);
            if (!addr.HasValue || addr.Value < 0)
            {
                return node.SetOutput("Q", addrSig.State == LogicState.HighZ ? LogicSignal.HighZWidth(width) : LogicSignal.UnknownWidth(width));
            }
            string data = node.Get("Data", "0123456789ABCDEF");
            int nibbles = Math.Max(1, (width + 3) / 4);
            int start = addr.Value * nibbles;
            if (start >= data.Length)
            {
                return node.SetOutput("Q", SignalMath.MakeBus(0, width));
            }
            uint value = 0;
            for (int i = 0; i < nibbles; i++)
            {
                int idx = start + i;
                int digit = idx < data.Length ? HexValue(data[idx]) : 0;
                value = (value << 4) | (uint)(digit & 0xF);
            }
            node.Value = value & SignalMath.Mask(width);
            return node.SetOutput("Q", SignalMath.MakeBus((int)node.Value, width));
        }

        /// <summary>
        /// Hexes the value using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The int</returns>
        private static int HexValue(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return 0;
        }

        /// <summary>
        /// Updates the time node using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="tickMs">The tick ms</param>
        /// <param name="simTimeMs">The sim time ms</param>
        /// <returns>The changed</returns>
        public static bool UpdateTimeNode(SimNode node, float tickMs, float simTimeMs)
        {
            bool changed = false;
            switch (node.Kind)
            {
                case ComponentKind.Clock:
                case ComponentKind.Oscillator:
                case ComponentKind.PulseGenerator:
                case ComponentKind.SignalGenerator:
                {
                    float freq = Math.Max(0.01f, Math.Min(1000f, node.GetFloat("Frequency", 1f)));
                    float duty = Math.Max(0.02f, Math.Min(0.98f, node.GetFloat("Duty", 0.5f)));
                    bool enabled = node.GetBool("Enabled", true);
                    bool initialHigh = node.GetBool("InitialHigh", false);
                    float period = 1f / freq;
                    float phase = (simTimeMs / 1000f) / period;
                    phase -= (float)Math.Floor(phase);
                    node.Phase = phase;
                    bool high;
                    if (!enabled) high = false;
                    else if (initialHigh) high = phase < duty;
                    else high = phase >= (1f - duty);
                    changed |= OutBit(node, "Q", high ? 1 : 0);
                    if (node.Kind == ComponentKind.SignalGenerator) changed |= OutBit(node, "QN", high ? 0 : 1);
                    break;
                }
                case ComponentKind.Timer:
                {
                    int? en = node.InputBit("EN"), rst = node.InputBit("RST");
                    float duration = Math.Max(1f, node.GetFloat("DurationMs", 1000f));
                    if (rst.HasValue && rst.Value == 1)
                    {
                        node.ElapsedMs = 0f;
                        changed |= OutBit(node, "Q", 0);
                    }
                    else if (en.HasValue && en.Value == 1)
                    {
                        node.ElapsedMs += tickMs;
                        changed |= OutBit(node, "Q", node.ElapsedMs >= duration ? 1 : 0);
                    }
                    else
                    {
                        node.ElapsedMs = 0f;
                        changed |= OutBit(node, "Q", 0);
                    }
                    if (duration > 0f) node.Value = (uint)Math.Min(1000d, node.ElapsedMs / duration * 1000d);
                    break;
                }
                case ComponentKind.TimeComparator:
                {
                    int? en = node.InputBit("EN"), rst = node.InputBit("RST");
                    float duration = Math.Max(1f, node.GetFloat("DurationMs", 1000f));
                    if (rst.HasValue && rst.Value == 1)
                    {
                        node.ElapsedMs = 0f;
                    }
                    else if (en.HasValue && en.Value == 1)
                    {
                        node.ElapsedMs += tickMs;
                    }
                    else
                    {
                        node.ElapsedMs = 0f;
                    }
                    int cmp = node.ElapsedMs < duration ? -1 : Math.Abs(node.ElapsedMs - duration) < 0.0001f ? 0 : 1;
                    changed |= OutBit(node, "LT", cmp < 0 ? 1 : 0);
                    changed |= OutBit(node, "EQ", cmp == 0 ? 1 : 0);
                    changed |= OutBit(node, "GT", cmp > 0 ? 1 : 0);
                    if (duration > 0f) node.Value = (uint)Math.Min(1000d, node.ElapsedMs / duration * 1000d);
                    break;
                }
                case ComponentKind.AutomationModule:
                {
                    int? en = node.InputBit("EN"), rst = node.InputBit("RST");
                    float step = Math.Max(1f, node.GetFloat("StepMs", 500f));
                    if (rst.HasValue && rst.Value == 1)
                    {
                        node.SeqIndex = 0; node.ElapsedMs = 0f;
                    }
                    else if (en.HasValue && en.Value == 1)
                    {
                        node.ElapsedMs += tickMs;
                        while (node.ElapsedMs >= step)
                        {
                            node.ElapsedMs -= step;
                            node.SeqIndex = (node.SeqIndex + 1) % 3;
                        }
                    }
                    for (int i = 0; i < 3; i++) changed |= OutBit(node, "Q" + i, node.SeqIndex == i ? 1 : 0);
                    node.Value = (uint)Math.Min(1000d, node.ElapsedMs / step * 1000d);
                    break;
                }
                case ComponentKind.Motor:
                {
                    int? en = node.InputBit("EN");
                    if (en.HasValue && en.Value == 1)
                    {
                        int? dir = node.InputBit("DIR");
                        float speed = dir.HasValue && dir.Value == 1 ? -220f : 220f;
                        node.Phase += speed * tickMs / 1000f;
                        while (node.Phase >= 360f) node.Phase -= 360f;
                        while (node.Phase < 0f) node.Phase += 360f;
                    }
                    break;
                }
            }
            return changed;
        }

        /// <summary>
        /// Evaluates the sequential edge using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <returns>The changed</returns>
        public static bool EvaluateSequentialEdge(SimNode node)
        {
            bool changed = false;
            LogicSignal clock = node.InputSignal("CLK");
            bool rising = false;
            if (!node.HasClockState)
            {
                node.HasClockState = true;
                node.PrevClock = clock.State;
            }
            else
            {
                rising = node.PrevClock == LogicState.Low && clock.State == LogicState.High;
                node.PrevClock = clock.State;
            }
            int? rst = node.Terminal("RST") != null ? node.InputBit("RST") : (int?)0;
            bool reset = rst.HasValue && rst.Value == 1;
            switch (node.Kind)
            {
                case ComponentKind.SrFlipFlop:
                    if (rising)
                    {
                        int? s = node.InputBit("S"), r = node.InputBit("R");
                        if (s.HasValue && r.HasValue)
                        {
                            if (s.Value == 1 && r.Value == 1) node.State = LogicState.Unknown;
                            else if (s.Value == 1) node.State = LogicState.High;
                            else if (r.Value == 1) node.State = LogicState.Low;
                        }
                        else node.State = LogicState.Unknown;
                    }
                    changed |= OutputLatch(node);
                    break;
                case ComponentKind.DFlipFlop:
                    if (rising)
                    {
                        int? d = node.InputBit("D");
                        node.State = d.HasValue ? (d.Value != 0 ? LogicState.High : LogicState.Low) : LogicState.Unknown;
                    }
                    changed |= OutputLatch(node);
                    break;
                case ComponentKind.JkFlipFlop:
                    if (rising)
                    {
                        int? j = node.InputBit("J"), k = node.InputBit("K");
                        if (!j.HasValue || !k.HasValue) node.State = LogicState.Unknown;
                        else if (j.Value == 0 && k.Value == 0) { }
                        else if (j.Value == 0 && k.Value == 1) node.State = LogicState.Low;
                        else if (j.Value == 1 && k.Value == 0) node.State = LogicState.High;
                        else node.State = node.State == LogicState.High ? LogicState.Low : node.State == LogicState.Low ? LogicState.High : LogicState.Unknown;
                    }
                    changed |= OutputLatch(node);
                    break;
                case ComponentKind.TFlipFlop:
                    if (rising)
                    {
                        int? t = node.InputBit("T");
                        if (!t.HasValue) node.State = LogicState.Unknown;
                        else if (t.Value == 1) node.State = node.State == LogicState.High ? LogicState.Low : node.State == LogicState.Low ? LogicState.High : LogicState.Unknown;
                    }
                    changed |= OutputLatch(node);
                    break;
                case ComponentKind.Register:
                {
                    int w = OutputWidth(node, "Q", 4);
                    if (reset)
                    {
                        node.Value = 0; node.State = LogicState.High;
                    }
                    else if (rising)
                    {
                        int? en = node.InputBit("EN");
                        if (en.HasValue && en.Value == 1)
                        {
                            int? d = node.InputValue("D", w);
                            if (d.HasValue) { node.Value = (uint)d.Value & SignalMath.Mask(w); node.State = LogicState.High; }
                            else node.State = LogicState.Unknown;
                        }
                    }
                    changed |= node.SetOutput("Q", node.State == LogicState.Unknown ? LogicSignal.UnknownWidth(w) : SignalMath.MakeBus((int)node.Value, w));
                    break;
                }
                case ComponentKind.BinaryCounter:
                {
                    int w = OutputWidth(node, "Q", 4);
                    uint max = SignalMath.Mask(w);
                    if (reset)
                    {
                        node.Value = 0; node.CarryFlag = false;
                    }
                    else if (rising)
                    {
                        int? en = node.InputBit("EN");
                        if (en.HasValue && en.Value == 1)
                        {
                            if (node.Value >= max) { node.Value = 0; node.CarryFlag = true; }
                            else { node.Value++; node.CarryFlag = false; }
                        }
                        else node.CarryFlag = false;
                    }
                    changed |= node.SetOutput("Q", SignalMath.MakeBus((int)(node.Value & max), w));
                    changed |= OutBit(node, "CO", node.CarryFlag ? 1 : 0);
                    break;
                }
                case ComponentKind.DecadeCounter:
                {
                    if (reset) { node.Value = 0; node.CarryFlag = false; }
                    else if (rising)
                    {
                        int? en = node.InputBit("EN");
                        if (en.HasValue && en.Value == 1)
                        {
                            if (node.Value >= 9) { node.Value = 0; node.CarryFlag = true; }
                            else { node.Value++; node.CarryFlag = false; }
                        }
                        else node.CarryFlag = false;
                    }
                    changed |= node.SetOutput("Q", SignalMath.MakeBus((int)node.Value % 10, 4));
                    changed |= OutBit(node, "CO", node.CarryFlag ? 1 : 0);
                    break;
                }
                case ComponentKind.ShiftRegister:
                {
                    int w = OutputWidth(node, "Q", 4);
                    if (reset)
                    {
                        node.Value = 0; node.State = LogicState.High;
                    }
                    else if (rising)
                    {
                        int? d = node.InputBit("D");
                        if (!d.HasValue) node.State = LogicState.Unknown;
                        else
                        {
                            int? dir = node.InputBit("DIR");
                            int shiftRight = dir.HasValue && dir.Value == 1 ? 1 : 0;
                            if (shiftRight != 0)
                                node.Value = (node.Value >> 1) | ((uint)d.Value << (w - 1));
                            else
                                node.Value = ((node.Value << 1) | (uint)d.Value) & SignalMath.Mask(w);
                            node.Value &= SignalMath.Mask(w);
                            node.State = LogicState.High;
                        }
                    }
                    changed |= node.SetOutput("Q", node.State == LogicState.Unknown ? LogicSignal.UnknownWidth(w) : SignalMath.MakeBus((int)node.Value, w));
                    break;
                }
                case ComponentKind.StateController:
                {
                    if (reset) node.SeqIndex = 0;
                    else if (rising)
                    {
                        int? input = node.InputBit("IN");
                        if (input.HasValue && input.Value == 1) node.SeqIndex = (node.SeqIndex + 1) % 4;
                    }
                    node.Value = (uint)node.SeqIndex;
                    changed |= OutBit(node, "S0", (node.SeqIndex & 1) != 0 ? 1 : 0);
                    changed |= OutBit(node, "S1", (node.SeqIndex & 2) != 0 ? 1 : 0);
                    for (int i = 0; i < 4; i++) changed |= OutBit(node, "Q" + i, node.SeqIndex == i ? 1 : 0);
                    break;
                }
                case ComponentKind.SequenceGenerator:
                {
                    int steps = Math.Max(2, Math.Min(8, node.GetInt("Steps", 4)));
                    if (reset) node.SeqIndex = 0;
                    else if (rising)
                    {
                        int? en = node.InputBit("EN");
                        if (en.HasValue && en.Value == 1) node.SeqIndex = (node.SeqIndex + 1) % steps;
                    }
                    node.Value = (uint)node.SeqIndex;
                    for (int i = 0; i < steps; i++) changed |= OutBit(node, "Q" + i, node.SeqIndex == i ? 1 : 0);
                    break;
                }
                case ComponentKind.ProgrammableCounter:
                {
                    int w = OutputWidth(node, "Q", 4);
                    int target = Math.Max(1, node.GetInt("Target", 3));
                    if (reset) node.Value = 0;
                    else if (rising)
                    {
                        int? en = node.InputBit("EN");
                        if (en.HasValue && en.Value == 1 && node.Value < target) node.Value++;
                    }
                    changed |= node.SetOutput("Q", SignalMath.MakeBus((int)(node.Value & SignalMath.Mask(w)), w));
                    changed |= OutBit(node, "DONE", node.Value >= target ? 1 : 0);
                    break;
                }
                case ComponentKind.RegisterFile:
                case ComponentKind.Ram:
                {
                    if (rising)
                    {
                        int? we = node.InputBit("WE");
                        if (we.HasValue && we.Value == 1)
                        {
                            SimTerminal addrTerm = node.Terminal("ADDR");
                            int addrBits = addrTerm != null ? addrTerm.Width : 3;
                            int? addr = SignalMath.AsValue(node.InputSignal("ADDR"), addrBits);
                            int w = InputWidth(node, "D", 4);
                            int? d = SignalMath.AsValue(node.InputSignal("D"), w);
                            if (addr.HasValue && d.HasValue && node.Memory != null && addr.Value >= 0 && addr.Value < node.Memory.Length)
                            {
                                node.Memory[addr.Value] = (uint)d.Value & SignalMath.Mask(w);
                            }
                        }
                    }
                    changed |= RefreshMemoryRead(node);
                    break;
                }
                default:
                    break;
            }
            return changed;
        }

        /// <summary>
        /// Evaluates the reset outputs on tick using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <returns>The bool</returns>
        public static bool EvaluateResetOutputsOnTick(SimNode node)
        {
            // Ensures combinational outputs of clocked components stay in sync after async reset.
            return EvaluateSequentialEdge(node);
        }
    }
}
