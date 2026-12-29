// --------------------------------------------------------------------------
//  File:CircuitTypes.cs
//  Alis: CIRCUIT MASTER - core enums, circuit model and result types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CircuitMaster
{
    public enum GameScreen
    {
        MainMenu, Editor, Challenges, Tutorials, CircuitLibrary, Options, SaveSlots, Credits
    }

    public enum EditorTool
    {
        Select, Wire, Delete, Pan
    }

    public enum LogicState
    {
        Low, High, Unknown, HighZ
    }

    public enum TerminalDirection
    {
        Input, Output, Bidirectional
    }

    public enum TerminalKind
    {
        Digital, Bus
    }

    public enum ComponentCategory
    {
        Gates, Inputs, Outputs, Combinational, Sequential, Memory, Control, Buses, Automation, Custom
    }

    public enum ComponentKind
    {
        And, Or, Not, Nand, Nor, Xor, Xnor, Buffer, TriStateBuffer,
        Switch, PushButton, DipSwitch, Selector, DigitalInput, PulseGenerator, Clock, Oscillator, SignalGenerator,
        Led, LedRgb, Lamp, Buzzer, SevenSegment, LedMatrix, HexDisplay, BinaryIndicator, DigitalOutput,
        Mux, Demux, Encoder, Decoder, Comparator, HalfAdder, FullAdder, Adder, Subtractor, Alu,
        SrLatch, SrFlipFlop, DFlipFlop, JkFlipFlop, TFlipFlop, DLatch, Register, BinaryCounter, DecadeCounter, ShiftRegister,
        MemoryBit, RegisterFile, Ram, Rom, Bus4, Bus8, Bus16, BusCustom, BusSplitter, BusMerger,
        Timer, ProgrammableCounter, TimeComparator, SequenceGenerator, StateController, LogicRelay, AutomationModule,
        PresenceSensor, TemperatureSensor, Motor,
        CustomSubcircuit
    }

    public enum ChallengeLevel
    {
        Fundamentals = 1, Combinational = 2, Sequential = 3, Complex = 4, Automation = 5
    }

    public enum DiagnosticSeverity
    {
        Info, Warning, Error
    }

    public readonly struct ConnectionResult
    {
        public bool Success { get; }
        public string Message { get; }
        public ConnectionResult(bool success, string message)
        {
            Success = success;
            Message = message ?? string.Empty;
        }
        public static ConnectionResult Ok(string message = "") => new ConnectionResult(true, message);
        public static ConnectionResult Fail(string message) => new ConnectionResult(false, message);
    }

    public sealed class TerminalDefinition
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public TerminalDirection Direction;
        public TerminalKind Kind;
        public int Width = 1;
        public float OffsetX;
        public float OffsetY;
        public string OwnerComponentId = string.Empty;
    }

    public sealed class CircuitComponent
    {
        public string Id = string.Empty;
        public ComponentKind Kind;
        public float X;
        public float Y;
        public int Rotation;
        public float Width = 96f;
        public float Height = 64f;
        public string Label = string.Empty;
        public string GroupId = string.Empty;
        public List<TerminalDefinition> Terminals = new List<TerminalDefinition>();
        public Dictionary<string, string> Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string GetProperty(string key, string fallback = "")
        {
            return Properties.TryGetValue(key ?? string.Empty, out string value) ? value : fallback;
        }

        public void SetProperty(string key, string value)
        {
            if (string.IsNullOrEmpty(key)) return;
            Properties[key] = value ?? string.Empty;
        }

        public int GetInt(string key, int fallback)
        {
            return int.TryParse(GetProperty(key), out int value) ? value : fallback;
        }

        public float GetFloat(string key, float fallback)
        {
            return float.TryParse(GetProperty(key), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float value) ? value : fallback;
        }

        public bool GetBool(string key, bool fallback = false)
        {
            string raw = GetProperty(key);
            if (string.IsNullOrEmpty(raw)) return fallback;
            return raw == "1" || raw.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        public void SetBool(string key, bool value) => SetProperty(key, value ? "1" : "0");
        public void SetInt(string key, int value) => SetProperty(key, value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        public void SetFloat(string key, float value) => SetProperty(key, value.ToString("R", System.Globalization.CultureInfo.InvariantCulture));

        public TerminalDefinition FindTerminal(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < Terminals.Count; i++)
            {
                if (string.Equals(Terminals[i].Name, name, StringComparison.OrdinalIgnoreCase)) return Terminals[i];
            }
            return null;
        }

        public List<string> InputNames()
        {
            List<string> list = new List<string>();
            for (int i = 0; i < Terminals.Count; i++) if (Terminals[i].Direction == TerminalDirection.Input) list.Add(Terminals[i].Name);
            return list;
        }

        public List<string> OutputNames()
        {
            List<string> list = new List<string>();
            for (int i = 0; i < Terminals.Count; i++) if (Terminals[i].Direction == TerminalDirection.Output) list.Add(Terminals[i].Name);
            return list;
        }
    }

    public sealed class WirePoint
    {
        public float X;
        public float Y;
        public WirePoint() { }
        public WirePoint(float x, float y) { X = x; Y = y; }
    }

    public sealed class CircuitWire
    {
        public string Id = string.Empty;
        public string FromTerminalId = string.Empty;
        public string ToTerminalId = string.Empty;
        public string Color = "#ffb347";
        public List<WirePoint> Waypoints = new List<WirePoint>();
    }

    public sealed class SubcircuitPort
    {
        public string Name = string.Empty;
        public TerminalDirection Direction;
        public int Width = 1;
        public string TerminalId = string.Empty;
        public TerminalKind Kind => Width > 1 ? TerminalKind.Bus : TerminalKind.Digital;
    }

    public sealed class SubcircuitDefinition
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public List<CircuitComponent> Components = new List<CircuitComponent>();
        public List<CircuitWire> Wires = new List<CircuitWire>();
        public List<SubcircuitPort> Ports = new List<SubcircuitPort>();

        public CircuitComponent FindComponent(string id)
        {
            for (int i = 0; i < Components.Count; i++) if (Components[i].Id == id) return Components[i];
            return null;
        }
    }

    public sealed class CircuitProject
    {
        public string Name = "Untitled Project";
        public string Description = string.Empty;
        public List<CircuitComponent> Components = new List<CircuitComponent>();
        public List<CircuitWire> Wires = new List<CircuitWire>();
        public List<SubcircuitDefinition> Subcircuits = new List<SubcircuitDefinition>();
        public int NextComponentNumber = 1;
        public int NextWireNumber = 1;
        public int NextSubcircuitNumber = 1;
    }

    public sealed class CircuitDiagnostic
    {
        public DiagnosticSeverity Severity;
        public string Code = string.Empty;
        public string Message = string.Empty;
        public string ComponentId = string.Empty;
        public string TerminalId = string.Empty;
        public string WireId = string.Empty;
    }

    public readonly struct LogicSignal
    {
        public LogicState State { get; }
        public uint Value { get; }
        public int Width { get; }

        public LogicSignal(LogicState state, uint value, int width = 1)
        {
            State = state;
            Value = value;
            Width = width <= 0 ? 1 : width;
        }

        public static LogicSignal Low => new LogicSignal(LogicState.Low, 0u, 1);
        public static LogicSignal High => new LogicSignal(LogicState.High, 1u, 1);
        public static LogicSignal Unknown => new LogicSignal(LogicState.Unknown, 0u, 1);
        public static LogicSignal HighZ => new LogicSignal(LogicState.HighZ, 0u, 1);
        public static LogicSignal Bit(bool value) => value ? High : Low;
        public static LogicSignal UnknownWidth(int width) => new LogicSignal(LogicState.Unknown, 0u, width);
        public static LogicSignal HighZWidth(int width) => new LogicSignal(LogicState.HighZ, 0u, width);
        public static LogicSignal Bus(uint value, int width) => new LogicSignal(LogicState.High, value, width);

        public bool IsKnown => State == LogicState.Low || State == LogicState.High;
        public int? BitValue
        {
            get
            {
                if (State == LogicState.Low) return 0;
                if (State == LogicState.High) return (int)(Value & 1u);
                return null;
            }
        }

        public bool EqualsSignal(LogicSignal other)
        {
            return State == other.State && (State != LogicState.High || Value == other.Value);
        }

        public override string ToString()
        {
            switch (State)
            {
                case LogicState.Low: return Width > 1 ? "0x0" : "LOW";
                case LogicState.High: return Width > 1 ? "0x" + Value.ToString("X") : "HIGH";
                case LogicState.Unknown: return "UNKNOWN";
                default: return "HIGH-Z";
            }
        }
    }

    public static class SignalMath
    {
        public static uint Mask(int width)
        {
            if (width <= 0) return 0u;
            if (width >= 32) return uint.MaxValue;
            return (1u << width) - 1u;
        }

        public static int? AsBit(LogicSignal signal)
        {
            if (signal.State == LogicState.Low) return 0;
            if (signal.State == LogicState.High) return (int)(signal.Value & 1u);
            return null;
        }

        public static int? AsValue(LogicSignal signal, int width)
        {
            if (signal.State == LogicState.Low) return 0;
            if (signal.State == LogicState.High) return (int)(signal.Value & Mask(width));
            return null;
        }

        public static LogicSignal MakeBit(int? bit)
        {
            if (!bit.HasValue) return LogicSignal.Unknown;
            return bit.Value != 0 ? LogicSignal.High : LogicSignal.Low;
        }

        public static LogicSignal MakeBus(int? value, int width)
        {
            if (!value.HasValue) return LogicSignal.UnknownWidth(width);
            return LogicSignal.Bus((uint)value.Value & Mask(width), width);
        }

        public static LogicSignal Invert(LogicSignal signal)
        {
            int? bit = AsBit(signal);
            if (!bit.HasValue) return LogicSignal.Unknown;
            return MakeBit(bit.Value == 0 ? 1 : 0);
        }
    }
}
