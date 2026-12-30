// --------------------------------------------------------------------------
//  File:ComponentCatalog.cs
//  Alis: CIRCUIT MASTER - component definitions, categories and technical cards
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The component catalog entry class
    /// </summary>
    public sealed class ComponentCatalogEntry
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Key = string.Empty;
        /// <summary>
        /// The kind
        /// </summary>
        public ComponentKind Kind;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The category
        /// </summary>
        public ComponentCategory Category;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Function = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string TruthTable = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Example = string.Empty;
        /// <summary>
        /// The default width
        /// </summary>
        public int DefaultWidth = 1;
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        public Dictionary<string, string> DefaultProperties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The component catalog class
    /// </summary>
    public static class ComponentCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly List<ComponentCatalogEntry> Entries = Build();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly Dictionary<string, ComponentCatalogEntry> ByKey =
            new Dictionary<string, ComponentCatalogEntry>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The component catalog entry
        /// </summary>
        private static readonly Dictionary<ComponentKind, ComponentCatalogEntry> ByKind =
            new Dictionary<ComponentKind, ComponentCatalogEntry>();

        /// <summary>
        /// Initializes a new instance of the <see cref="ComponentCatalog"/> class
        /// </summary>
        static ComponentCatalog()
        {
            foreach (ComponentCatalogEntry entry in Entries)
            {
                ByKey[entry.Key] = entry;
                if (!ByKind.ContainsKey(entry.Kind)) ByKind[entry.Kind] = entry;
            }
        }

        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<ComponentCatalogEntry> All => Entries;
        /// <summary>
        /// Fors the category using the specified category
        /// </summary>
        /// <param name="category">The category</param>
        /// <returns>The list</returns>
        public static IReadOnlyList<ComponentCatalogEntry> ForCategory(ComponentCategory category)
        {
            List<ComponentCatalogEntry> list = new List<ComponentCatalogEntry>();
            foreach (ComponentCatalogEntry entry in Entries) if (entry.Category == category) list.Add(entry);
            return list;
        }

        /// <summary>
        /// Gets the key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The component catalog entry</returns>
        public static ComponentCatalogEntry Get(string key)
        {
            return ByKey.TryGetValue(key ?? string.Empty, out ComponentCatalogEntry entry) ? entry : null;
        }

        /// <summary>
        /// Gets the kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The component catalog entry</returns>
        public static ComponentCatalogEntry Get(ComponentKind kind)
        {
            return ByKind.TryGetValue(kind, out ComponentCatalogEntry entry) ? entry : null;
        }

        /// <summary>
        /// Categories the name using the specified category
        /// </summary>
        /// <param name="category">The category</param>
        /// <returns>The string</returns>
        public static string CategoryName(ComponentCategory category)
        {
            switch (category)
            {
                case ComponentCategory.Gates: return "Logic Gates";
                case ComponentCategory.Inputs: return "Inputs & Clocks";
                case ComponentCategory.Outputs: return "Outputs & Displays";
                case ComponentCategory.Combinational: return "Combinational";
                case ComponentCategory.Sequential: return "Sequential";
                case ComponentCategory.Memory: return "Memory & Buses";
                case ComponentCategory.Control: return "Control & Timing";
                case ComponentCategory.Buses: return "Buses";
                case ComponentCategory.Automation: return "Automation";
                default: return "Custom";
            }
        }

        /// <summary>
        /// Adds the list
        /// </summary>
        /// <param name="list">The list</param>
        /// <param name="key">The key</param>
        /// <param name="kind">The kind</param>
        /// <param name="name">The name</param>
        /// <param name="category">The category</param>
        /// <param name="desc">The desc</param>
        /// <param name="function">The function</param>
        /// <param name="table">The table</param>
        /// <param name="example">The example</param>
        /// <param name="defaultWidth">The default width</param>
        /// <param name="props">The props</param>
        private static void Add(List<ComponentCatalogEntry> list, string key, ComponentKind kind, string name,
            ComponentCategory category, string desc, string function, string table = "", string example = "",
            int defaultWidth = 1, params (string key, string value)[] props)
        {
            ComponentCatalogEntry e = new ComponentCatalogEntry
            {
                Key = key, Kind = kind, Name = name, Category = category, Description = desc,
                Function = function, TruthTable = table, Example = example, DefaultWidth = defaultWidth
            };
            foreach ((string k, string v) in props) e.DefaultProperties[k] = v;
            list.Add(e);
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The list</returns>
        private static List<ComponentCatalogEntry> Build()
        {
            List<ComponentCatalogEntry> list = new List<ComponentCatalogEntry>();
            Add(list, "and", ComponentKind.And, "AND Gate", ComponentCategory.Gates,
                "Outputs HIGH only when every input is HIGH.", "Logical conjunction of all inputs.",
                "A B | Y\n0 0 | 0\n0 1 | 0\n1 0 | 0\n1 1 | 1", "Switch A + Switch B -> AND -> LED.",
                props: new[] { ("Inputs", "2"), ("DelayTicks", "0") });
            Add(list, "or", ComponentKind.Or, "OR Gate", ComponentCategory.Gates,
                "Outputs HIGH when at least one input is HIGH.", "Logical disjunction of all inputs.",
                "A B | Y\n0 0 | 0\n0 1 | 1\n1 0 | 1\n1 1 | 1", "Two alarm sensors -> OR -> buzzer.",
                props: new[] { ("Inputs", "2"), ("DelayTicks", "0") });
            Add(list, "not", ComponentKind.Not, "NOT Gate", ComponentCategory.Gates,
                "Inverts the input signal.", "Logical negation / inverter.",
                "A | Y\n0 | 1\n1 | 0", "Switch -> NOT -> LED.", props: new[] { ("DelayTicks", "0") });
            Add(list, "nand", ComponentKind.Nand, "NAND Gate", ComponentCategory.Gates,
                "Inverted AND output; universal gate.", "Negated conjunction.",
                "A B | Y\n0 0 | 1\n0 1 | 1\n1 0 | 1\n1 1 | 0", "NAND + NOT to build AND.",
                props: new[] { ("Inputs", "2"), ("DelayTicks", "0") });
            Add(list, "nor", ComponentKind.Nor, "NOR Gate", ComponentCategory.Gates,
                "Inverted OR output; universal gate.", "Negated disjunction.",
                "A B | Y\n0 0 | 1\n0 1 | 0\n1 0 | 0\n1 1 | 0", "NOR latch for an SR memory cell.",
                props: new[] { ("Inputs", "2"), ("DelayTicks", "0") });
            Add(list, "xor", ComponentKind.Xor, "XOR Gate", ComponentCategory.Gates,
                "Outputs HIGH when an odd number of inputs are HIGH.", "Exclusive OR / odd parity detector.",
                "A B | Y\n0 0 | 0\n0 1 | 1\n1 0 | 1\n1 1 | 0", "Switch A + Switch B -> XOR -> LED.",
                props: new[] { ("Inputs", "2"), ("DelayTicks", "0") });
            Add(list, "xnor", ComponentKind.Xnor, "XNOR Gate", ComponentCategory.Gates,
                "Outputs HIGH when inputs are equal.", "Equivalence / even parity detector.",
                "A B | Y\n0 0 | 1\n0 1 | 0\n1 0 | 0\n1 1 | 1", "1-bit equality comparator.",
                props: new[] { ("Inputs", "2"), ("DelayTicks", "0") });
            Add(list, "buffer", ComponentKind.Buffer, "Buffer", ComponentCategory.Gates,
                "Copies the input to the output and strengthens drive.", "Non-inverting digital buffer.",
                "A | Y\n0 | 0\n1 | 1", "Signal isolation between stages.", props: new[] { ("DelayTicks", "0") });
            Add(list, "tristate", ComponentKind.TriStateBuffer, "Tri-state Buffer", ComponentCategory.Gates,
                "Drives the output only when EN is HIGH; otherwise HIGH-Z.", "Three-state bus driver.",
                "EN A | Y\n0 X | Z\n1 0 | 0\n1 1 | 1", "Connect several outputs to a shared data bus.",
                props: new[] { ("DelayTicks", "0") });

            Add(list, "switch", ComponentKind.Switch, "Switch", ComponentCategory.Inputs,
                "Interactive single-bit digital input.", "Stable toggle source (LOW/HIGH).",
                "Value 0 -> LOW, 1 -> HIGH", "Switch A controls an LED or gate input.",
                props: new[] { ("Value", "0") });
            Add(list, "button", ComponentKind.PushButton, "Push Button", ComponentCategory.Inputs,
                "Momentary push button input.", "Produces a HIGH while pressed.",
                "Pressed -> HIGH, released -> LOW", "Manual clock pulse or doorbell.",
                props: new[] { ("Value", "0") });
            Add(list, "dip", ComponentKind.DipSwitch, "DIP Switch", ComponentCategory.Inputs,
                "Multi-bit switch bank with individual outputs.", "Configurable binary input value.",
                "Bits -> Q0..Qn", "Set a 4-bit code for an adder or comparator.",
                props: new[] { ("Bits", "4"), ("Value", "0") });
            Add(list, "selector", ComponentKind.Selector, "Selector", ComponentCategory.Inputs,
                "Selectable multi-bit value source.", "Outputs the selected value on a bus.",
                "Value -> Q (bus)", "Choose an ALU operand or operating code.",
                props: new[] { ("Width", "4"), ("Value", "0") });
            Add(list, "digital_input", ComponentKind.DigitalInput, "Digital Input", ComponentCategory.Inputs,
                "Controlled single-bit input pin.", "External binary signal source.",
                "Value 0 -> LOW, 1 -> HIGH", "Simulate a limit switch or external alarm.",
                props: new[] { ("Value", "0") });
            Add(list, "pulse", ComponentKind.PulseGenerator, "Pulse Generator", ComponentCategory.Inputs,
                "Repeating configurable pulses.", "Square pulse train with frequency and duty.",
                "Period = 1 / Frequency", "Trigger a counter with short pulses.",
                props: new[] { ("Frequency", "2"), ("Duty", "0.2"), ("InitialHigh", "0"), ("Enabled", "1") });
            Add(list, "clock", ComponentKind.Clock, "Clock", ComponentCategory.Inputs,
                "System clock source for sequential circuits.", "Square wave driving flip-flops and counters.",
                "Rising edge at start of HIGH phase", "Clock -> Binary Counter -> LEDs.",
                props: new[] { ("Frequency", "1"), ("Duty", "0.5"), ("InitialHigh", "0"), ("Enabled", "1") });
            Add(list, "oscillator", ComponentKind.Oscillator, "Oscillator", ComponentCategory.Inputs,
                "Free-running high-speed oscillator.", "Stable square wave generator.",
                "Period = 1 / Frequency", "Timebase for automation and timers.",
                props: new[] { ("Frequency", "10"), ("Duty", "0.5"), ("InitialHigh", "0"), ("Enabled", "1") });
            Add(list, "signal_generator", ComponentKind.SignalGenerator, "Signal Generator", ComponentCategory.Inputs,
                "Laboratory signal source with Q and inverted output.", "Configurable square signal for experiments.",
                "Q = signal, QN = inverted", "Inject a test clock into a shift register.",
                props: new[] { ("Frequency", "5"), ("Duty", "0.5"), ("InitialHigh", "0"), ("Enabled", "1") });

            Add(list, "led", ComponentKind.Led, "LED", ComponentCategory.Outputs,
                "Single digital indicator lamp.", "Lights when input is HIGH; amber on UNKNOWN.",
                "A 0 -> off, 1 -> on", "Monitor a gate output.",
                props: new[] { ("Color", "red") });
            Add(list, "led_rgb", ComponentKind.LedRgb, "RGB LED", ComponentCategory.Outputs,
                "Three-channel color indicator.", "Mixes R, G and B digital channels.",
                "R G B -> color", "Status display for a state machine.",
                props: new[] { ("Color", "red") });
            Add(list, "lamp", ComponentKind.Lamp, "Lamp", ComponentCategory.Outputs,
                "Panel indicator lamp for industrial systems.", "Lights with HIGH input.",
                "A 0 -> off, 1 -> on", "Traffic light or machine status lamp.",
                props: new[] { ("Color", "yellow") });
            Add(list, "buzzer", ComponentKind.Buzzer, "Buzzer", ComponentCategory.Outputs,
                "Audible alarm output.", "Sounds when input is HIGH.",
                "A 0 -> silent, 1 -> buzz", "Over-temperature alarm.",
                props: new[] { ("Color", "orange") });
            Add(list, "seven_segment", ComponentKind.SevenSegment, "7-Segment Display", ComponentCategory.Outputs,
                "Hexadecimal seven-segment display driven by a 4-bit bus.", "Decodes bus nibble to 0-F glyph.",
                "D 0..15 -> 0..F", "Counter -> 7-Segment display.",
                props: new[] { ("Color", "red") });
            Add(list, "led_matrix", ComponentKind.LedMatrix, "LED Matrix 4x4", ComponentCategory.Outputs,
                "16-LED matrix driven by a 16-bit bus.", "Bit pattern visualisation.",
                "D bit n -> LED row/column", "Display a 16-bit register or pattern.",
                props: new[] { ("Color", "green") });
            Add(list, "hex_display", ComponentKind.HexDisplay, "Hex Display", ComponentCategory.Outputs,
                "Multi-digit hexadecimal bus readout.", "Displays a configurable width bus in hexadecimal.",
                "D -> HEX digits", "Read an ALU result live.",
                props: new[] { ("Width", "8"), ("Color", "cyan") });
            Add(list, "binary_indicator", ComponentKind.BinaryIndicator, "Binary Indicator", ComponentCategory.Outputs,
                "Row of binary LEDs driven by a bus.", "Shows every bit of a bus value.",
                "D bit n -> LED n", "Inspect a register or counter.",
                props: new[] { ("Width", "8") });
            Add(list, "digital_output", ComponentKind.DigitalOutput, "Digital Output", ComponentCategory.Outputs,
                "External controlled output channel.", "Accepts a digital signal for a machine or probe.",
                "D 0 -> LOW, 1 -> HIGH", "Actuator output for an automation controller.",
                props: new[] { ("Width", "1") });

            Add(list, "mux", ComponentKind.Mux, "Multiplexer", ComponentCategory.Combinational,
                "Selects one of several data inputs.", "N-to-1 data selector.",
                "Y = D[S]", "Route one of four signals to a shared line.",
                props: new[] { ("SelectBits", "2") });
            Add(list, "demux", ComponentKind.Demux, "Demultiplexer", ComponentCategory.Combinational,
                "Routes one input to one of several outputs.", "1-to-N data distributor.",
                "Y[S] = D", "Distribute a clock or data signal.",
                props: new[] { ("SelectBits", "2") });
            Add(list, "encoder", ComponentKind.Encoder, "Encoder", ComponentCategory.Combinational,
                "Converts one-hot inputs into a binary index.", "Priority binary encoder.",
                "I3..I0 -> Y1 Y0 + VALID", "Encode keypad or sensor lines.",
                props: new[] { ("Inputs", "4") });
            Add(list, "decoder", ComponentKind.Decoder, "Decoder", ComponentCategory.Combinational,
                "Decodes a binary index into one-hot outputs.", "Binary to one-hot decoder with enable.",
                "Y[A] = EN", "Select memory banks or 7-segment digits.",
                props: new[] { ("SelectBits", "2") });
            Add(list, "comparator", ComponentKind.Comparator, "Comparator", ComponentCategory.Combinational,
                "Compares two digital bits (GT, EQ, LT).", "Digital magnitude comparator.",
                "A>B -> GT, A=B -> EQ, A<B -> LT", "Temperature or code comparator.",
                props: new[] { ("Width", "1") });
            Add(list, "half_adder", ComponentKind.HalfAdder, "Half Adder", ComponentCategory.Combinational,
                "Adds two bits producing Sum and Carry.", "1-bit half adder.",
                "0+0=00, 0+1=01, 1+0=01, 1+1=10", "Basic binary arithmetic block.",
                props: new[] { ("DelayTicks", "0") });
            Add(list, "full_adder", ComponentKind.FullAdder, "Full Adder", ComponentCategory.Combinational,
                "Adds three bits with carry in.", "1-bit full adder.",
                "A+B+Cin -> Sum, Cout", "Cascade full adders into a 4-bit adder.",
                props: new[] { ("DelayTicks", "0") });
            Add(list, "adder", ComponentKind.Adder, "Bus Adder", ComponentCategory.Combinational,
                "Adds two buses with carry in/out.", "Configurable width binary adder.",
                "Sum = A + B + Cin", "4-bit adder with DIP switches and LEDs.",
                props: new[] { ("Width", "4") });
            Add(list, "subtractor", ComponentKind.Subtractor, "Subtractor", ComponentCategory.Combinational,
                "Subtracts two buses with borrow in/out.", "Configurable width binary subtractor.",
                "Diff = A - B - Bin", "Arithmetic unit for a calculator.",
                props: new[] { ("Width", "4") });
            Add(list, "alu", ComponentKind.Alu, "Basic ALU", ComponentCategory.Combinational,
                "Performs ADD, SUB, AND, OR on two buses.", "4-operation arithmetic logic unit.",
                "OP 00 ADD, 01 SUB, 10 AND, 11 OR", "Binary calculator with op selector.",
                props: new[] { ("Width", "4") });

            Add(list, "sr_latch", ComponentKind.SrLatch, "SR Latch", ComponentCategory.Sequential,
                "Level-sensitive set/reset memory element.", "SR latch with active HIGH set/reset.",
                "S R | Q\n0 0 | hold\n0 1 | 0\n1 0 | 1\n1 1 | invalid", "Basic 1-bit storage.",
                props: new[] { ("Initial", "0") });
            Add(list, "sr_ff", ComponentKind.SrFlipFlop, "SR Flip-Flop", ComponentCategory.Sequential,
                "Clocked set/reset flip-flop.", "Captures S/R on rising clock edge.",
                "CLK^ S R -> Q", "Build state machines.",
                props: new[] { ("Initial", "0") });
            Add(list, "d_ff", ComponentKind.DFlipFlop, "D Flip-Flop", ComponentCategory.Sequential,
                "Captures the D input on the rising clock edge.", "1-bit edge-triggered register.",
                "CLK^ D -> Q", "Register bit or frequency divider.",
                props: new[] { ("Initial", "0") });
            Add(list, "jk_ff", ComponentKind.JkFlipFlop, "JK Flip-Flop", ComponentCategory.Sequential,
                "Universal flip-flop with hold, reset, set and toggle.", "Edge-triggered JK memory element.",
                "JK=00 hold, 01 reset, 10 set, 11 toggle", "Toggle circuits and counters.",
                props: new[] { ("Initial", "0") });
            Add(list, "t_ff", ComponentKind.TFlipFlop, "T Flip-Flop", ComponentCategory.Sequential,
                "Toggles output on every rising clock edge while T is HIGH.", "Toggle flip-flop / divide by 2.",
                "T=1 -> Q toggles on CLK^", "Frequency divider.",
                props: new[] { ("Initial", "0") });
            Add(list, "d_latch", ComponentKind.DLatch, "D Latch", ComponentCategory.Sequential,
                "Transparent latch: Q follows D while EN is HIGH.", "Level-sensitive D storage.",
                "EN=1 -> Q=D, EN=0 -> hold", "Temporary data holding.",
                props: new[] { ("Initial", "0") });
            Add(list, "register", ComponentKind.Register, "Register", ComponentCategory.Sequential,
                "Configurable width parallel register.", "Loads bus D on rising clock when EN is HIGH.",
                "RST=1 -> 0; CLK^ & EN -> Q=D", "Store an ALU result.",
                props: new[] { ("Width", "4") });
            Add(list, "binary_counter", ComponentKind.BinaryCounter, "Binary Counter", ComponentCategory.Sequential,
                "Configurable width binary up counter.", "Increments Q on each rising clock while EN is HIGH.",
                "CLK^ -> Q = Q + 1", "4-bit counter with binary LEDs.",
                props: new[] { ("Width", "4"), ("Initial", "0") });
            Add(list, "decade_counter", ComponentKind.DecadeCounter, "Decade Counter", ComponentCategory.Sequential,
                "BCD decimal counter 0-9 with carry.", "Counts decimal digits.",
                "9 -> 0 with carry pulse", "Drive a 7-segment display.",
                props: new[] { ("Initial", "0") });
            Add(list, "shift_register", ComponentKind.ShiftRegister, "Shift Register", ComponentCategory.Sequential,
                "Serial-in parallel-out shift register.", "Shifts D into the register on each clock edge.",
                "DIR=0 left shift, DIR=1 right shift", "Serial data to parallel bus.",
                props: new[] { ("Width", "4"), ("Initial", "0") });

            Add(list, "memory_bit", ComponentKind.MemoryBit, "Memory Bit", ComponentCategory.Memory,
                "Single bit memory cell with write enable.", "Transparent write while WE is HIGH.",
                "WE=1 -> Q=D; WE=0 -> hold", "Storage cell for small registers.",
                props: new[] { ("Initial", "0") });
            Add(list, "register_file", ComponentKind.RegisterFile, "Register Bank", ComponentCategory.Memory,
                "Small bank of addressable registers.", "Read/write register file.",
                "Q=Reg[ADDR]; CLK^&WE -> Reg[ADDR]=D", "CPU register bank.",
                props: new[] { ("Width", "4"), ("Count", "4") });
            Add(list, "ram", ComponentKind.Ram, "RAM", ComponentCategory.Memory,
                "Simplified random access memory.", "Addressable read/write memory.",
                "Q=RAM[ADDR]; CLK^&WE -> write", "Workspace memory for a processor.",
                props: new[] { ("Width", "4"), ("AddrBits", "3") });
            Add(list, "rom", ComponentKind.Rom, "ROM", ComponentCategory.Memory,
                "Read-only memory with hexadecimal data pattern.", "Lookup table memory.",
                "Q=Data[ADDR]", "Character generator or microcode table.",
                props: new[] { ("Width", "4"), ("AddrBits", "3"), ("Data", "0123456789ABCDEF") });
            Add(list, "bus4", ComponentKind.Bus4, "Bus 4-bit", ComponentCategory.Buses,
                "Four-bit data bus connector.", "Passes a 4-bit bus through.",
                "Y = A", "Route 4-bit data between modules.", defaultWidth: 4,
                props: new[] { ("Width", "4") });
            Add(list, "bus8", ComponentKind.Bus8, "Bus 8-bit", ComponentCategory.Buses,
                "Eight-bit data bus connector.", "Passes an 8-bit bus through.",
                "Y = A", "Connect 8-bit modules.", defaultWidth: 8,
                props: new[] { ("Width", "8") });
            Add(list, "bus16", ComponentKind.Bus16, "Bus 16-bit", ComponentCategory.Buses,
                "Sixteen-bit data bus connector.", "Passes a 16-bit bus through.",
                "Y = A", "Connect 16-bit modules.", defaultWidth: 16,
                props: new[] { ("Width", "16") });
            Add(list, "bus_custom", ComponentKind.BusCustom, "Bus Configurable", ComponentCategory.Buses,
                "Configurable width data bus from 1 to 16 bits.", "Passes a bus of chosen width.",
                "Y = A", "Custom board interconnects.", defaultWidth: 4,
                props: new[] { ("Width", "4") });
            Add(list, "bus_splitter", ComponentKind.BusSplitter, "Bus Splitter", ComponentCategory.Buses,
                "Breaks a bus into individual bit lines.", "Bus demultiplexer to bits.",
                "B0..Bn = D bits", "Connect a bus to LEDs or gates.", defaultWidth: 4,
                props: new[] { ("Width", "4") });
            Add(list, "bus_merger", ComponentKind.BusMerger, "Bus Merger", ComponentCategory.Buses,
                "Combines individual bits into a bus.", "Bit lines to bus multiplexer.",
                "D = {B(n-1)..B0}", "Connect DIP switches to an adder.", defaultWidth: 4,
                props: new[] { ("Width", "4") });

            Add(list, "timer", ComponentKind.Timer, "Timer", ComponentCategory.Control,
                "On-delay timer producing Q after a delay.", "Timer relay with enable and reset.",
                "EN high for Duration -> Q=1", "Automatic door dwell or motor start delay.",
                props: new[] { ("DurationMs", "1000") });
            Add(list, "prog_counter", ComponentKind.ProgrammableCounter, "Programmable Counter", ComponentCategory.Control,
                "Counts clock pulses up to a target and asserts Done.", "Presettable event counter.",
                "CLK^ & EN -> count; count==Target -> Done", "Count objects in a sorting machine.",
                props: new[] { ("Target", "3"), ("Width", "4") });
            Add(list, "time_comparator", ComponentKind.TimeComparator, "Time Comparator", ComponentCategory.Control,
                "Compares elapsed enable time to a target.", "Outputs LT, EQ and GT time states.",
                "elapsed < = > DurationMs", "Temperature hysteresis or process timing.",
                props: new[] { ("DurationMs", "1000") });
            Add(list, "sequence", ComponentKind.SequenceGenerator, "Sequence Generator", ComponentCategory.Control,
                "Generates a one-hot stepping sequence.", "Ring sequencer driven by clock.",
                "CLK^ -> next Qn HIGH", "Traffic light and machine cycle.",
                props: new[] { ("Steps", "4") });
            Add(list, "state_controller", ComponentKind.StateController, "State Controller", ComponentCategory.Control,
                "Small four-state Moore controller.", "Advances state on rising clock when IN is HIGH.",
                "CLK^ & IN -> next state; RST -> S0", "Access control or door state machine.",
                props: new[] { ("Initial", "0") });
            Add(list, "relay", ComponentKind.LogicRelay, "Logic Relay", ComponentCategory.Control,
                "Isolated normally open and normally closed contacts.", "Coil drives NO and NC relay outputs.",
                "NO=A, NC=NOT A", "Drive motors from logic signals.",
                props: new[] { ("Color", "blue") });
            Add(list, "automation_module", ComponentKind.AutomationModule, "Automation Module", ComponentCategory.Control,
                "Three-step time sequencer for automated machines.", "Cycles Q0-Q2 one-hot while enabled.",
                "EN high -> sequence every StepMs", "Traffic light, conveyor or sorting cycle.",
                props: new[] { ("StepMs", "500"), ("Mode", "TrafficLight") });

            Add(list, "presence_sensor", ComponentKind.PresenceSensor, "Presence Sensor", ComponentCategory.Automation,
                "Digital presence detector with toggleable trigger.", "Outputs HIGH when an object is detected.",
                "Detected -> Q=HIGH", "Automatic door or object detector.",
                props: new[] { ("Value", "0") });
            Add(list, "temperature_sensor", ComponentKind.TemperatureSensor, "Temperature Sensor", ComponentCategory.Automation,
                "Configurable temperature sensor with threshold output.", "Compares temperature to a setpoint.",
                "Temp >= Threshold -> Q=HIGH", "Heating and cooling control.",
                props: new[] { ("Temperature", "22"), ("Threshold", "30") });
            Add(list, "motor", ComponentKind.Motor, "Motor", ComponentCategory.Automation,
                "Animated DC motor / actuator load.", "Runs while EN is HIGH; DIR selects direction.",
                "EN=1 -> RUN=1; DIR -> direction", "Door opener, conveyor or elevator motor.",
                props: new[] { ("Color", "steel") });
            return list;
        }
    }
}
