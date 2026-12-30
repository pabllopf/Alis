// --------------------------------------------------------------------------
//  File:CircuitTypes.cs
//  Alis: CIRCUIT MASTER - core enums, circuit model and result types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The game screen enum
    /// </summary>
    public enum GameScreen
    {
        /// <summary>
        /// The main menu game screen
        /// </summary>
        MainMenu, /// <summary>
/// The editor game screen
/// </summary>
Editor, /// <summary>
/// The challenges game screen
/// </summary>
Challenges, /// <summary>
/// The tutorials game screen
/// </summary>
Tutorials, /// <summary>
/// The circuit library game screen
/// </summary>
CircuitLibrary, /// <summary>
/// The options game screen
/// </summary>
Options, /// <summary>
/// The save slots game screen
/// </summary>
SaveSlots, /// <summary>
/// The credits game screen
/// </summary>
Credits
    }

    /// <summary>
    /// The editor tool enum
    /// </summary>
    public enum EditorTool
    {
        /// <summary>
        /// The select editor tool
        /// </summary>
        Select, /// <summary>
/// The wire editor tool
/// </summary>
Wire, /// <summary>
/// The delete editor tool
/// </summary>
Delete, /// <summary>
/// The pan editor tool
/// </summary>
Pan
    }

    /// <summary>
    /// The logic state enum
    /// </summary>
    public enum LogicState
    {
        /// <summary>
        /// The low logic state
        /// </summary>
        Low, /// <summary>
/// The high logic state
/// </summary>
High, /// <summary>
/// The unknown logic state
/// </summary>
Unknown, /// <summary>
/// The high logic state
/// </summary>
HighZ
    }

    /// <summary>
    /// The terminal direction enum
    /// </summary>
    public enum TerminalDirection
    {
        /// <summary>
        /// The input terminal direction
        /// </summary>
        Input, /// <summary>
/// The output terminal direction
/// </summary>
Output, /// <summary>
/// The bidirectional terminal direction
/// </summary>
Bidirectional
    }

    /// <summary>
    /// The terminal kind enum
    /// </summary>
    public enum TerminalKind
    {
        /// <summary>
        /// The digital terminal kind
        /// </summary>
        Digital, /// <summary>
/// The bus terminal kind
/// </summary>
Bus
    }

    /// <summary>
    /// The component category enum
    /// </summary>
    public enum ComponentCategory
    {
        /// <summary>
        /// The gates component category
        /// </summary>
        Gates, /// <summary>
/// The inputs component category
/// </summary>
Inputs, /// <summary>
/// The outputs component category
/// </summary>
Outputs, /// <summary>
/// The combinational component category
/// </summary>
Combinational, /// <summary>
/// The sequential component category
/// </summary>
Sequential, /// <summary>
/// The memory component category
/// </summary>
Memory, /// <summary>
/// The control component category
/// </summary>
Control, /// <summary>
/// The buses component category
/// </summary>
Buses, /// <summary>
/// The automation component category
/// </summary>
Automation, /// <summary>
/// The custom component category
/// </summary>
Custom
    }

    /// <summary>
    /// The component kind enum
    /// </summary>
    public enum ComponentKind
    {
        /// <summary>
        /// The and component kind
        /// </summary>
        And, /// <summary>
/// The or component kind
/// </summary>
Or, /// <summary>
/// The not component kind
/// </summary>
Not, /// <summary>
/// The nand component kind
/// </summary>
Nand, /// <summary>
/// The nor component kind
/// </summary>
Nor, /// <summary>
/// The xor component kind
/// </summary>
Xor, /// <summary>
/// The xnor component kind
/// </summary>
Xnor, /// <summary>
/// The buffer component kind
/// </summary>
Buffer, /// <summary>
/// The tri state buffer component kind
/// </summary>
TriStateBuffer,
        /// <summary>
        /// The switch component kind
        /// </summary>
        Switch, /// <summary>
/// The push button component kind
/// </summary>
PushButton, /// <summary>
/// The dip switch component kind
/// </summary>
DipSwitch, /// <summary>
/// The selector component kind
/// </summary>
Selector, /// <summary>
/// The digital input component kind
/// </summary>
DigitalInput, /// <summary>
/// The pulse generator component kind
/// </summary>
PulseGenerator, /// <summary>
/// The clock component kind
/// </summary>
Clock, /// <summary>
/// The oscillator component kind
/// </summary>
Oscillator, /// <summary>
/// The signal generator component kind
/// </summary>
SignalGenerator,
        /// <summary>
        /// The led component kind
        /// </summary>
        Led, /// <summary>
/// The led rgb component kind
/// </summary>
LedRgb, /// <summary>
/// The lamp component kind
/// </summary>
Lamp, /// <summary>
/// The buzzer component kind
/// </summary>
Buzzer, /// <summary>
/// The seven segment component kind
/// </summary>
SevenSegment, /// <summary>
/// The led matrix component kind
/// </summary>
LedMatrix, /// <summary>
/// The hex display component kind
/// </summary>
HexDisplay, /// <summary>
/// The binary indicator component kind
/// </summary>
BinaryIndicator, /// <summary>
/// The digital output component kind
/// </summary>
DigitalOutput,
        /// <summary>
        /// The mux component kind
        /// </summary>
        Mux, /// <summary>
/// The demux component kind
/// </summary>
Demux, /// <summary>
/// The encoder component kind
/// </summary>
Encoder, /// <summary>
/// The decoder component kind
/// </summary>
Decoder, /// <summary>
/// The comparator component kind
/// </summary>
Comparator, /// <summary>
/// The half adder component kind
/// </summary>
HalfAdder, /// <summary>
/// The full adder component kind
/// </summary>
FullAdder, /// <summary>
/// The adder component kind
/// </summary>
Adder, /// <summary>
/// The subtractor component kind
/// </summary>
Subtractor, /// <summary>
/// The alu component kind
/// </summary>
Alu,
        /// <summary>
        /// The sr latch component kind
        /// </summary>
        SrLatch, /// <summary>
/// The sr flip flop component kind
/// </summary>
SrFlipFlop, /// <summary>
/// The flip flop component kind
/// </summary>
DFlipFlop, /// <summary>
/// The jk flip flop component kind
/// </summary>
JkFlipFlop, /// <summary>
/// The flip flop component kind
/// </summary>
TFlipFlop, /// <summary>
/// The latch component kind
/// </summary>
DLatch, /// <summary>
/// The register component kind
/// </summary>
Register, /// <summary>
/// The binary counter component kind
/// </summary>
BinaryCounter, /// <summary>
/// The decade counter component kind
/// </summary>
DecadeCounter, /// <summary>
/// The shift register component kind
/// </summary>
ShiftRegister,
        /// <summary>
        /// The memory bit component kind
        /// </summary>
        MemoryBit, /// <summary>
/// The register file component kind
/// </summary>
RegisterFile, /// <summary>
/// The ram component kind
/// </summary>
Ram, /// <summary>
/// The rom component kind
/// </summary>
Rom, /// <summary>
/// The bus component kind
/// </summary>
Bus4, /// <summary>
/// The bus component kind
/// </summary>
Bus8, /// <summary>
/// The bus 16 component kind
/// </summary>
Bus16, /// <summary>
/// The bus custom component kind
/// </summary>
BusCustom, /// <summary>
/// The bus splitter component kind
/// </summary>
BusSplitter, /// <summary>
/// The bus merger component kind
/// </summary>
BusMerger,
        /// <summary>
        /// The timer component kind
        /// </summary>
        Timer, /// <summary>
/// The programmable counter component kind
/// </summary>
ProgrammableCounter, /// <summary>
/// The time comparator component kind
/// </summary>
TimeComparator, /// <summary>
/// The sequence generator component kind
/// </summary>
SequenceGenerator, /// <summary>
/// The state controller component kind
/// </summary>
StateController, /// <summary>
/// The logic relay component kind
/// </summary>
LogicRelay, /// <summary>
/// The automation module component kind
/// </summary>
AutomationModule,
        /// <summary>
        /// The presence sensor component kind
        /// </summary>
        PresenceSensor, /// <summary>
/// The temperature sensor component kind
/// </summary>
TemperatureSensor, /// <summary>
/// The motor component kind
/// </summary>
Motor,
        /// <summary>
        /// The custom subcircuit component kind
        /// </summary>
        CustomSubcircuit
    }

    /// <summary>
    /// The challenge level enum
    /// </summary>
    public enum ChallengeLevel
    {
        /// <summary>
        /// The fundamentals challenge level
        /// </summary>
        Fundamentals = 1, /// <summary>
/// The combinational challenge level
/// </summary>
Combinational = 2, /// <summary>
/// The sequential challenge level
/// </summary>
Sequential = 3, /// <summary>
/// The complex challenge level
/// </summary>
Complex = 4, /// <summary>
/// The automation challenge level
/// </summary>
Automation = 5
    }

    /// <summary>
    /// The diagnostic severity enum
    /// </summary>
    public enum DiagnosticSeverity
    {
        /// <summary>
        /// The info diagnostic severity
        /// </summary>
        Info, /// <summary>
/// The warning diagnostic severity
/// </summary>
Warning, /// <summary>
/// The error diagnostic severity
/// </summary>
Error
    }

    /// <summary>
    /// The connection result
    /// </summary>
    public readonly struct ConnectionResult
    {
        /// <summary>
        /// Gets the value of the success
        /// </summary>
        public bool Success { get; }
        /// <summary>
        /// Gets the value of the message
        /// </summary>
        public string Message { get; }
        /// <summary>
        /// Initializes a new instance of the <see cref="ConnectionResult"/> class
        /// </summary>
        /// <param name="success">The success</param>
        /// <param name="message">The message</param>
        public ConnectionResult(bool success, string message)
        {
            Success = success;
            Message = message ?? string.Empty;
        }
        /// <summary>
        /// Oks the message
        /// </summary>
        /// <param name="message">The message</param>
        /// <returns>The connection result</returns>
        public static ConnectionResult Ok(string message = "") => new ConnectionResult(true, message);
        /// <summary>
        /// Fails the message
        /// </summary>
        /// <param name="message">The message</param>
        /// <returns>The connection result</returns>
        public static ConnectionResult Fail(string message) => new ConnectionResult(false, message);
    }

    /// <summary>
    /// The terminal definition class
    /// </summary>
    public sealed class TerminalDefinition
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
        /// The offset
        /// </summary>
        public float OffsetX;
        /// <summary>
        /// The offset
        /// </summary>
        public float OffsetY;
        /// <summary>
        /// The empty
        /// </summary>
        public string OwnerComponentId = string.Empty;
    }

    /// <summary>
    /// The circuit component class
    /// </summary>
    public sealed class CircuitComponent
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
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// The rotation
        /// </summary>
        public int Rotation;
        /// <summary>
        /// The width
        /// </summary>
        public float Width = 96f;
        /// <summary>
        /// The height
        /// </summary>
        public float Height = 64f;
        /// <summary>
        /// The empty
        /// </summary>
        public string Label = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string GroupId = string.Empty;
        /// <summary>
        /// The terminal definition
        /// </summary>
        public List<TerminalDefinition> Terminals = new List<TerminalDefinition>();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        public Dictionary<string, string> Properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets the property using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The string</returns>
        public string GetProperty(string key, string fallback = "")
        {
            return Properties.TryGetValue(key ?? string.Empty, out string value) ? value : fallback;
        }

        /// <summary>
        /// Sets the property using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="value">The value</param>
        public void SetProperty(string key, string value)
        {
            if (string.IsNullOrEmpty(key)) return;
            Properties[key] = value ?? string.Empty;
        }

        /// <summary>
        /// Gets the int using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        public int GetInt(string key, int fallback)
        {
            return int.TryParse(GetProperty(key), out int value) ? value : fallback;
        }

        /// <summary>
        /// Gets the float using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        public float GetFloat(string key, float fallback)
        {
            return float.TryParse(GetProperty(key), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float value) ? value : fallback;
        }

        /// <summary>
        /// Gets the bool using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The bool</returns>
        public bool GetBool(string key, bool fallback = false)
        {
            string raw = GetProperty(key);
            if (string.IsNullOrEmpty(raw)) return fallback;
            return raw == "1" || raw.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Sets the bool using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="value">The value</param>
        public void SetBool(string key, bool value) => SetProperty(key, value ? "1" : "0");
        /// <summary>
        /// Sets the int using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="value">The value</param>
        public void SetInt(string key, int value) => SetProperty(key, value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        /// <summary>
        /// Sets the float using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="value">The value</param>
        public void SetFloat(string key, float value) => SetProperty(key, value.ToString("R", System.Globalization.CultureInfo.InvariantCulture));

        /// <summary>
        /// Finds the terminal using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The terminal definition</returns>
        public TerminalDefinition FindTerminal(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < Terminals.Count; i++)
            {
                if (string.Equals(Terminals[i].Name, name, StringComparison.OrdinalIgnoreCase)) return Terminals[i];
            }
            return null;
        }

        /// <summary>
        /// Inputs the names
        /// </summary>
        /// <returns>The list</returns>
        public List<string> InputNames()
        {
            List<string> list = new List<string>();
            for (int i = 0; i < Terminals.Count; i++) if (Terminals[i].Direction == TerminalDirection.Input) list.Add(Terminals[i].Name);
            return list;
        }

        /// <summary>
        /// Outputs the names
        /// </summary>
        /// <returns>The list</returns>
        public List<string> OutputNames()
        {
            List<string> list = new List<string>();
            for (int i = 0; i < Terminals.Count; i++) if (Terminals[i].Direction == TerminalDirection.Output) list.Add(Terminals[i].Name);
            return list;
        }
    }

    /// <summary>
    /// The wire point class
    /// </summary>
    public sealed class WirePoint
    {
        /// <summary>
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// Initializes a new instance of the <see cref="WirePoint"/> class
        /// </summary>
        public WirePoint() { }
        /// <summary>
        /// Initializes a new instance of the <see cref="WirePoint"/> class
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public WirePoint(float x, float y) { X = x; Y = y; }
    }

    /// <summary>
    /// The circuit wire class
    /// </summary>
    public sealed class CircuitWire
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string FromTerminalId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ToTerminalId = string.Empty;
        /// <summary>
        /// The color
        /// </summary>
        public string Color = "#ffb347";
        /// <summary>
        /// The wire point
        /// </summary>
        public List<WirePoint> Waypoints = new List<WirePoint>();
    }

    /// <summary>
    /// The subcircuit port class
    /// </summary>
    public sealed class SubcircuitPort
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The direction
        /// </summary>
        public TerminalDirection Direction;
        /// <summary>
        /// The width
        /// </summary>
        public int Width = 1;
        /// <summary>
        /// The empty
        /// </summary>
        public string TerminalId = string.Empty;
        /// <summary>
        /// Gets the value of the kind
        /// </summary>
        public TerminalKind Kind => Width > 1 ? TerminalKind.Bus : TerminalKind.Digital;
    }

    /// <summary>
    /// The subcircuit definition class
    /// </summary>
    public sealed class SubcircuitDefinition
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
        public string Description = string.Empty;
        /// <summary>
        /// The circuit component
        /// </summary>
        public List<CircuitComponent> Components = new List<CircuitComponent>();
        /// <summary>
        /// The circuit wire
        /// </summary>
        public List<CircuitWire> Wires = new List<CircuitWire>();
        /// <summary>
        /// The subcircuit port
        /// </summary>
        public List<SubcircuitPort> Ports = new List<SubcircuitPort>();

        /// <summary>
        /// Finds the component using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The circuit component</returns>
        public CircuitComponent FindComponent(string id)
        {
            for (int i = 0; i < Components.Count; i++) if (Components[i].Id == id) return Components[i];
            return null;
        }
    }

    /// <summary>
    /// The circuit project class
    /// </summary>
    public sealed class CircuitProject
    {
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "Untitled Project";
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The circuit component
        /// </summary>
        public List<CircuitComponent> Components = new List<CircuitComponent>();
        /// <summary>
        /// The circuit wire
        /// </summary>
        public List<CircuitWire> Wires = new List<CircuitWire>();
        /// <summary>
        /// The subcircuit definition
        /// </summary>
        public List<SubcircuitDefinition> Subcircuits = new List<SubcircuitDefinition>();
        /// <summary>
        /// The next component number
        /// </summary>
        public int NextComponentNumber = 1;
        /// <summary>
        /// The next wire number
        /// </summary>
        public int NextWireNumber = 1;
        /// <summary>
        /// The next subcircuit number
        /// </summary>
        public int NextSubcircuitNumber = 1;
    }

    /// <summary>
    /// The circuit diagnostic class
    /// </summary>
    public sealed class CircuitDiagnostic
    {
        /// <summary>
        /// The severity
        /// </summary>
        public DiagnosticSeverity Severity;
        /// <summary>
        /// The empty
        /// </summary>
        public string Code = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Message = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ComponentId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string TerminalId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string WireId = string.Empty;
    }

    /// <summary>
    /// The logic signal
    /// </summary>
    public readonly struct LogicSignal
    {
        /// <summary>
        /// Gets the value of the state
        /// </summary>
        public LogicState State { get; }
        /// <summary>
        /// Gets the value of the value
        /// </summary>
        public uint Value { get; }
        /// <summary>
        /// Gets the value of the width
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="LogicSignal"/> class
        /// </summary>
        /// <param name="state">The state</param>
        /// <param name="value">The value</param>
        /// <param name="width">The width</param>
        public LogicSignal(LogicState state, uint value, int width = 1)
        {
            State = state;
            Value = value;
            Width = width <= 0 ? 1 : width;
        }

        /// <summary>
        /// Gets the value of the low
        /// </summary>
        public static LogicSignal Low => new LogicSignal(LogicState.Low, 0u, 1);
        /// <summary>
        /// Gets the value of the high
        /// </summary>
        public static LogicSignal High => new LogicSignal(LogicState.High, 1u, 1);
        /// <summary>
        /// Gets the value of the unknown
        /// </summary>
        public static LogicSignal Unknown => new LogicSignal(LogicState.Unknown, 0u, 1);
        /// <summary>
        /// Gets the value of the high z
        /// </summary>
        public static LogicSignal HighZ => new LogicSignal(LogicState.HighZ, 0u, 1);
        /// <summary>
        /// Bits the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The logic signal</returns>
        public static LogicSignal Bit(bool value) => value ? High : Low;
        /// <summary>
        /// Unknowns the width using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <returns>The logic signal</returns>
        public static LogicSignal UnknownWidth(int width) => new LogicSignal(LogicState.Unknown, 0u, width);
        /// <summary>
        /// Highs the z width using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <returns>The logic signal</returns>
        public static LogicSignal HighZWidth(int width) => new LogicSignal(LogicState.HighZ, 0u, width);
        /// <summary>
        /// Buses the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="width">The width</param>
        /// <returns>The logic signal</returns>
        public static LogicSignal Bus(uint value, int width) => new LogicSignal(LogicState.High, value, width);

        /// <summary>
        /// Gets the value of the is known
        /// </summary>
        public bool IsKnown => State == LogicState.Low || State == LogicState.High;
        /// <summary>
        /// Gets the value of the bit value
        /// </summary>
        public int? BitValue
        {
            get
            {
                if (State == LogicState.Low) return 0;
                if (State == LogicState.High) return (int)(Value & 1u);
                return null;
            }
        }

        /// <summary>
        /// Equalses the signal using the specified other
        /// </summary>
        /// <param name="other">The other</param>
        /// <returns>The bool</returns>
        public bool EqualsSignal(LogicSignal other)
        {
            return State == other.State && (State != LogicState.High || Value == other.Value);
        }

        /// <summary>
        /// Returns the string
        /// </summary>
        /// <returns>The string</returns>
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

    /// <summary>
    /// The signal math class
    /// </summary>
    public static class SignalMath
    {
        /// <summary>
        /// Masks the width
        /// </summary>
        /// <param name="width">The width</param>
        /// <returns>The uint</returns>
        public static uint Mask(int width)
        {
            if (width <= 0) return 0u;
            if (width >= 32) return uint.MaxValue;
            return (1u << width) - 1u;
        }

        /// <summary>
        /// Converts the bit using the specified signal
        /// </summary>
        /// <param name="signal">The signal</param>
        /// <returns>The int</returns>
        public static int? AsBit(LogicSignal signal)
        {
            if (signal.State == LogicState.Low) return 0;
            if (signal.State == LogicState.High) return (int)(signal.Value & 1u);
            return null;
        }

        /// <summary>
        /// Converts the value using the specified signal
        /// </summary>
        /// <param name="signal">The signal</param>
        /// <param name="width">The width</param>
        /// <returns>The int</returns>
        public static int? AsValue(LogicSignal signal, int width)
        {
            if (signal.State == LogicState.Low) return 0;
            if (signal.State == LogicState.High) return (int)(signal.Value & Mask(width));
            return null;
        }

        /// <summary>
        /// Makes the bit using the specified bit
        /// </summary>
        /// <param name="bit">The bit</param>
        /// <returns>The logic signal</returns>
        public static LogicSignal MakeBit(int? bit)
        {
            if (!bit.HasValue) return LogicSignal.Unknown;
            return bit.Value != 0 ? LogicSignal.High : LogicSignal.Low;
        }

        /// <summary>
        /// Makes the bus using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="width">The width</param>
        /// <returns>The logic signal</returns>
        public static LogicSignal MakeBus(int? value, int width)
        {
            if (!value.HasValue) return LogicSignal.UnknownWidth(width);
            return LogicSignal.Bus((uint)value.Value & Mask(width), width);
        }

        /// <summary>
        /// Inverts the signal
        /// </summary>
        /// <param name="signal">The signal</param>
        /// <returns>The logic signal</returns>
        public static LogicSignal Invert(LogicSignal signal)
        {
            int? bit = AsBit(signal);
            if (!bit.HasValue) return LogicSignal.Unknown;
            return MakeBit(bit.Value == 0 ? 1 : 0);
        }
    }
}
