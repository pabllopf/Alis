// --------------------------------------------------------------------------
//  File:ExampleCircuits.cs
//  Alis: CIRCUIT MASTER - ten preloaded sandbox example projects
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The example circuit info class
    /// </summary>
    public sealed class ExampleCircuitInfo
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
        /// The empty
        /// </summary>
        public string Difficulty = string.Empty;
        /// <summary>
        /// The build
        /// </summary>
        public Func<CircuitProject> Build;
    }

    /// <summary>
    /// The example circuits class
    /// </summary>
    public static class ExampleCircuits
    {
        /// <summary>
        /// The build list
        /// </summary>
        private static readonly List<ExampleCircuitInfo> Examples = BuildList();
        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<ExampleCircuitInfo> All => Examples;

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The example circuit info</returns>
        public static ExampleCircuitInfo Get(string id)
        {
            for (int i = 0; i < Examples.Count; i++) if (Examples[i].Id == id) return Examples[i];
            return null;
        }

        /// <summary>
        /// Creates the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The </returns>
        public static CircuitProject Create(string id)
        {
            ExampleCircuitInfo info = Get(id);
            if (info == null) return new CircuitProject { Name = "New Project" };
            CircuitProject p = info.Build();
            p.Name = info.Name;
            p.Description = info.Description;
            return p;
        }

        /// <summary>
        /// Builds the list
        /// </summary>
        /// <returns>A list of example circuit info</returns>
        private static List<ExampleCircuitInfo> BuildList()
        {
            return new List<ExampleCircuitInfo>
            {
                new ExampleCircuitInfo { Id = "and_gate", Name = "AND Gate", Difficulty = "Basic", Description = "Two switches driving an AND gate and an LED.", Build = BuildAnd },
                new ExampleCircuitInfo { Id = "xor_gate", Name = "XOR Gate", Difficulty = "Basic", Description = "Exclusive-OR gate with interactive switches and LED.", Build = BuildXor },
                new ExampleCircuitInfo { Id = "half_adder", Name = "1-bit Adder", Difficulty = "Basic", Description = "Half adder showing SUM and CARRY outputs.", Build = BuildHalfAdder },
                new ExampleCircuitInfo { Id = "adder4", Name = "4-bit Adder", Difficulty = "Intermediate", Description = "4-bit bus adder using DIP switches, bus mergers, splitter and LEDs.", Build = BuildAdder4 },
                new ExampleCircuitInfo { Id = "counter", Name = "Binary Counter", Difficulty = "Intermediate", Description = "Clock-driven 4-bit binary counter with binary LED output.", Build = BuildCounter },
                new ExampleCircuitInfo { Id = "digital_clock", Name = "Digital Clock", Difficulty = "Intermediate", Description = "Decade counter driven by a clock and shown on a 7-segment display.", Build = BuildDigitalClock },
                new ExampleCircuitInfo { Id = "traffic_light", Name = "Traffic Light", Difficulty = "Intermediate", Description = "Three-step one-hot sequencer driving red, amber and green lamps.", Build = BuildTrafficLight },
                new ExampleCircuitInfo { Id = "calculator", Name = "Binary Calculator", Difficulty = "Advanced", Description = "2-operand 4-bit ALU with opcode switches, hex display and flags.", Build = BuildCalculator },
                new ExampleCircuitInfo { Id = "shift_register", Name = "Shift Register", Difficulty = "Advanced", Description = "Serial-in parallel-out 4-bit shift register with clock and direction control.", Build = BuildShiftRegister },
                new ExampleCircuitInfo { Id = "access_control", Name = "Access Controller", Difficulty = "Advanced", Description = "4-bit XNOR code comparator with AND unlock tree.", Build = BuildAccessControl }
            };
        }

        /// <summary>
        /// Adds the p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="kind">The kind</param>
        /// <param name="key">The key</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="label">The label</param>
        /// <param name="props">The props</param>
        /// <returns>The </returns>
        private static CircuitComponent Add(CircuitProject p, ComponentKind kind, string key, float x, float y, string label,
            Dictionary<string, string> props = null)
        {
            CircuitComponent c = p.AddComponent(kind, x, y, key, props);
            c.Label = label;
            return c;
        }

        /// <summary>
        /// Wires the p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="from">The from</param>
        /// <param name="fromPin">The from pin</param>
        /// <param name="to">The to</param>
        /// <param name="toPin">The to pin</param>
        /// <param name="color">The color</param>
        /// <exception cref="InvalidOperationException"></exception>
        private static void Wire(CircuitProject p, CircuitComponent from, string fromPin, CircuitComponent to, string toPin, string color = "#ffb347")
        {
            TerminalDefinition a = from.FindTerminal(fromPin);
            TerminalDefinition b = to.FindTerminal(toPin);
            if (a == null || b == null) throw new InvalidOperationException("Missing terminal in example: " + from.Label + "." + fromPin + " -> " + to.Label + "." + toPin);
            p.Connect(a.Id, b.Id, color);
        }

        /// <summary>
        /// Connects the bits using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="from">The from</param>
        /// <param name="prefix">The prefix</param>
        /// <param name="to">The to</param>
        /// <param name="toPrefix">The to prefix</param>
        /// <param name="count">The count</param>
        /// <param name="color">The color</param>
        private static void ConnectBits(CircuitProject p, CircuitComponent from, string prefix, CircuitComponent to, string toPrefix, int count, string color = "#56b8e4")
        {
            for (int i = 0; i < count; i++) Wire(p, from, prefix + i, to, toPrefix + i, color);
        }

        /// <summary>
        /// Builds the and
        /// </summary>
        /// <returns>The </returns>
        private static CircuitProject BuildAnd()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent a = Add(p, ComponentKind.Switch, "switch", 100, 140, "A");
            CircuitComponent b = Add(p, ComponentKind.Switch, "switch", 100, 260, "B");
            CircuitComponent g = Add(p, ComponentKind.And, "and", 300, 200, "AND");
            CircuitComponent led = Add(p, ComponentKind.Led, "led", 480, 200, "Y");
            Wire(p, a, "Q", g, "A"); Wire(p, b, "Q", g, "B"); Wire(p, g, "Y", led, "A", "#70e89c");
            return p;
        }

        /// <summary>
        /// Builds the xor
        /// </summary>
        /// <returns>The </returns>
        private static CircuitProject BuildXor()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent a = Add(p, ComponentKind.Switch, "switch", 100, 140, "A");
            CircuitComponent b = Add(p, ComponentKind.Switch, "switch", 100, 260, "B");
            CircuitComponent g = Add(p, ComponentKind.Xor, "xor", 300, 200, "XOR");
            CircuitComponent led = Add(p, ComponentKind.Led, "led", 480, 200, "Y");
            Wire(p, a, "Q", g, "A"); Wire(p, b, "Q", g, "B"); Wire(p, g, "Y", led, "A", "#70e89c");
            return p;
        }

        /// <summary>
        /// Builds the half adder
        /// </summary>
        /// <returns>The </returns>
        private static CircuitProject BuildHalfAdder()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent a = Add(p, ComponentKind.Switch, "switch", 100, 140, "A");
            CircuitComponent b = Add(p, ComponentKind.Switch, "switch", 100, 260, "B");
            CircuitComponent h = Add(p, ComponentKind.HalfAdder, "half_adder", 300, 200, "HALF ADDER");
            CircuitComponent sum = Add(p, ComponentKind.Led, "led", 500, 160, "SUM");
            CircuitComponent carry = Add(p, ComponentKind.Led, "led", 500, 260, "CARRY");
            carry.SetProperty("Color", "amber");
            Wire(p, a, "Q", h, "A"); Wire(p, b, "Q", h, "B");
            Wire(p, h, "SUM", sum, "A", "#70e89c"); Wire(p, h, "CARRY", carry, "A", "#ffb347");
            return p;
        }

        /// <summary>
        /// Builds the adder 4
        /// </summary>
        /// <returns>The </returns>
        private static CircuitProject BuildAdder4()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent a = Add(p, ComponentKind.DipSwitch, "dip", 80, 140, "A", new Dictionary<string, string> { ["Bits"] = "4", ["Value"] = "5" });
            CircuitComponent b = Add(p, ComponentKind.DipSwitch, "dip", 80, 280, "B", new Dictionary<string, string> { ["Bits"] = "4", ["Value"] = "3" });
            CircuitComponent ma = Add(p, ComponentKind.BusMerger, "bus_merger", 240, 140, "A BUS", new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent mb = Add(p, ComponentKind.BusMerger, "bus_merger", 240, 280, "B BUS", new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent adder = Add(p, ComponentKind.Adder, "adder", 430, 200, "ADDER 4", new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent cin = Add(p, ComponentKind.Switch, "switch", 430, 330, "CIN");
            CircuitComponent split = Add(p, ComponentKind.BusSplitter, "bus_splitter", 640, 180, "SUM BUS", new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent carry = Add(p, ComponentKind.Led, "led", 640, 330, "COUT");
            ConnectBits(p, a, "Q", ma, "B", 4); ConnectBits(p, b, "Q", mb, "B", 4);
            Wire(p, ma, "D", adder, "A", "#56b8e4"); Wire(p, mb, "D", adder, "B", "#b58cff");
            Wire(p, cin, "Q", adder, "CIN"); Wire(p, adder, "SUM", split, "D", "#56b8e4");
            Wire(p, adder, "COUT", carry, "A", "#ffb347");
            for (int i = 0; i < 4; i++)
            {
                CircuitComponent led = Add(p, ComponentKind.Led, "led", 800, 120 + i * 70, "S" + i);
                Wire(p, split, "B" + i, led, "A", "#70e89c");
            }
            return p;
        }

        /// <summary>
        /// Builds the counter
        /// </summary>
        /// <returns>The </returns>
        private static CircuitProject BuildCounter()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent clk = Add(p, ComponentKind.Clock, "clock", 90, 180, "CLK", new Dictionary<string, string> { ["Frequency"] = "2", ["Enabled"] = "1" });
            CircuitComponent counter = Add(p, ComponentKind.BinaryCounter, "binary_counter", 290, 200, "COUNTER 4", new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent en = Add(p, ComponentKind.Switch, "switch", 100, 330, "EN", new Dictionary<string, string> { ["Value"] = "1" });
            CircuitComponent rst = Add(p, ComponentKind.Switch, "switch", 100, 420, "RST", new Dictionary<string, string> { ["Value"] = "0" });
            CircuitComponent split = Add(p, ComponentKind.BusSplitter, "bus_splitter", 500, 190, "Q BITS", new Dictionary<string, string> { ["Width"] = "4" });
            Wire(p, clk, "Q", counter, "CLK", "#56b8e4"); Wire(p, en, "Q", counter, "EN"); Wire(p, rst, "Q", counter, "RST");
            Wire(p, counter, "Q", split, "D", "#56b8e4");
            for (int i = 0; i < 4; i++)
            {
                CircuitComponent led = Add(p, ComponentKind.Led, "led", 700, 120 + i * 70, "Q" + i);
                Wire(p, split, "B" + i, led, "A", "#70e89c");
            }
            return p;
        }

        /// <summary>
        /// Builds the digital clock
        /// </summary>
        /// <returns>The </returns>
        private static CircuitProject BuildDigitalClock()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent clk = Add(p, ComponentKind.Clock, "clock", 90, 180, "1 Hz", new Dictionary<string, string> { ["Frequency"] = "1", ["Enabled"] = "1" });
            CircuitComponent counter = Add(p, ComponentKind.DecadeCounter, "decade_counter", 310, 200, "SECONDS");
            CircuitComponent en = Add(p, ComponentKind.Switch, "switch", 100, 330, "EN", new Dictionary<string, string> { ["Value"] = "1" });
            CircuitComponent rst = Add(p, ComponentKind.Switch, "switch", 100, 420, "RST", new Dictionary<string, string> { ["Value"] = "0" });
            CircuitComponent display = Add(p, ComponentKind.SevenSegment, "seven_segment", 560, 200, "0-9 DISPLAY");
            Wire(p, clk, "Q", counter, "CLK", "#56b8e4"); Wire(p, en, "Q", counter, "EN"); Wire(p, rst, "Q", counter, "RST");
            Wire(p, counter, "Q", display, "D", "#56b8e4");
            return p;
        }

        /// <summary>
        /// Builds the traffic light
        /// </summary>
        /// <returns>The </returns>
        private static CircuitProject BuildTrafficLight()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent clk = Add(p, ComponentKind.Clock, "clock", 80, 200, "CLK", new Dictionary<string, string> { ["Frequency"] = "0.5", ["Enabled"] = "1" });
            CircuitComponent seq = Add(p, ComponentKind.SequenceGenerator, "sequence", 280, 200, "LIGHT SEQUENCER", new Dictionary<string, string> { ["Steps"] = "3" });
            CircuitComponent en = Add(p, ComponentKind.Switch, "switch", 80, 330, "EN", new Dictionary<string, string> { ["Value"] = "1" });
            CircuitComponent rst = Add(p, ComponentKind.Switch, "switch", 80, 420, "RST", new Dictionary<string, string> { ["Value"] = "0" });
            Wire(p, clk, "Q", seq, "CLK", "#56b8e4"); Wire(p, en, "Q", seq, "EN"); Wire(p, rst, "Q", seq, "RST");
            string[] names = { "RED", "AMBER", "GREEN" };
            string[] colors = { "red", "amber", "green" };
            for (int i = 0; i < 3; i++)
            {
                CircuitComponent lamp = Add(p, ComponentKind.Lamp, "lamp", 540, 120 + i * 90, names[i], new Dictionary<string, string> { ["Color"] = colors[i] });
                Wire(p, seq, "Q" + i, lamp, "A", i == 0 ? "#ff6a6a" : i == 1 ? "#ffb347" : "#70e89c");
            }
            return p;
        }

        /// <summary>
        /// Builds the calculator
        /// </summary>
        /// <returns>The </returns>
        private static CircuitProject BuildCalculator()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent a = Add(p, ComponentKind.DipSwitch, "dip", 70, 110, "A", new Dictionary<string, string> { ["Bits"] = "4", ["Value"] = "5" });
            CircuitComponent b = Add(p, ComponentKind.DipSwitch, "dip", 70, 330, "B", new Dictionary<string, string> { ["Bits"] = "4", ["Value"] = "3" });
            CircuitComponent ma = Add(p, ComponentKind.BusMerger, "bus_merger", 220, 130, "A BUS", new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent mb = Add(p, ComponentKind.BusMerger, "bus_merger", 220, 330, "B BUS", new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent alu = Add(p, ComponentKind.Alu, "alu", 420, 220, "ALU 4", new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent op0 = Add(p, ComponentKind.Switch, "switch", 300, 470, "OP0", new Dictionary<string, string> { ["Value"] = "0" });
            CircuitComponent op1 = Add(p, ComponentKind.Switch, "switch", 430, 470, "OP1", new Dictionary<string, string> { ["Value"] = "0" });
            CircuitComponent hex = Add(p, ComponentKind.HexDisplay, "hex_display", 660, 150, "RESULT", new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent zero = Add(p, ComponentKind.Led, "led", 660, 300, "ZERO");
            CircuitComponent carry = Add(p, ComponentKind.Led, "led", 660, 390, "CARRY");
            ConnectBits(p, a, "Q", ma, "B", 4); ConnectBits(p, b, "Q", mb, "B", 4);
            Wire(p, ma, "D", alu, "A", "#56b8e4"); Wire(p, mb, "D", alu, "B", "#b58cff");
            Wire(p, op0, "Q", alu, "OP0"); Wire(p, op1, "Q", alu, "OP1");
            Wire(p, alu, "Y", hex, "D", "#56b8e4"); Wire(p, alu, "ZERO", zero, "A"); Wire(p, alu, "CARRY", carry, "A", "#ffb347");
            return p;
        }

        /// <summary>
        /// Builds the shift register
        /// </summary>
        /// <returns>The </returns>
        private static CircuitProject BuildShiftRegister()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent clk = Add(p, ComponentKind.Clock, "clock", 80, 160, "CLK", new Dictionary<string, string> { ["Frequency"] = "2", ["Enabled"] = "1" });
            CircuitComponent d = Add(p, ComponentKind.Switch, "switch", 80, 280, "DATA");
            CircuitComponent rst = Add(p, ComponentKind.Switch, "switch", 80, 380, "RST", new Dictionary<string, string> { ["Value"] = "0" });
            CircuitComponent dir = Add(p, ComponentKind.Switch, "switch", 80, 460, "DIR", new Dictionary<string, string> { ["Value"] = "0" });
            CircuitComponent shift = Add(p, ComponentKind.ShiftRegister, "shift_register", 310, 240, "SHIFT 4", new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent split = Add(p, ComponentKind.BusSplitter, "bus_splitter", 530, 230, "Q BITS", new Dictionary<string, string> { ["Width"] = "4" });
            Wire(p, clk, "Q", shift, "CLK", "#56b8e4"); Wire(p, d, "Q", shift, "D"); Wire(p, rst, "Q", shift, "RST"); Wire(p, dir, "Q", shift, "DIR");
            Wire(p, shift, "Q", split, "D", "#56b8e4");
            for (int i = 0; i < 4; i++)
            {
                CircuitComponent led = Add(p, ComponentKind.Led, "led", 740, 110 + i * 70, "Q" + i);
                Wire(p, split, "B" + i, led, "A", "#70e89c");
            }
            return p;
        }

        /// <summary>
        /// Builds the access control
        /// </summary>
        /// <returns>The </returns>
        private static CircuitProject BuildAccessControl()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent code = Add(p, ComponentKind.DipSwitch, "dip", 70, 150, "CODE", new Dictionary<string, string> { ["Bits"] = "4", ["Value"] = "7" });
            CircuitComponent key = Add(p, ComponentKind.DipSwitch, "dip", 70, 380, "KEY", new Dictionary<string, string> { ["Bits"] = "4", ["Value"] = "7" });
            CircuitComponent[] xnor = new CircuitComponent[4];
            for (int i = 0; i < 4; i++)
            {
                xnor[i] = Add(p, ComponentKind.Xnor, "xnor", 270, 100 + i * 85, "BIT " + i);
                Wire(p, code, "Q" + i, xnor[i], "A", "#56b8e4");
                Wire(p, key, "Q" + i, xnor[i], "B", "#b58cff");
            }
            CircuitComponent and1 = Add(p, ComponentKind.And, "and", 450, 140, "AND 01");
            CircuitComponent and2 = Add(p, ComponentKind.And, "and", 450, 310, "AND 23");
            CircuitComponent and3 = Add(p, ComponentKind.And, "and", 620, 225, "UNLOCK LOGIC");
            CircuitComponent led = Add(p, ComponentKind.Led, "led", 800, 225, "UNLOCK");
            led.SetProperty("Color", "green");
            Wire(p, xnor[0], "Y", and1, "A"); Wire(p, xnor[1], "Y", and1, "B");
            Wire(p, xnor[2], "Y", and2, "A"); Wire(p, xnor[3], "Y", and2, "B");
            Wire(p, and1, "Y", and3, "A"); Wire(p, and2, "Y", and3, "B");
            Wire(p, and3, "Y", led, "A", "#70e89c");
            return p;
        }
    }
}
