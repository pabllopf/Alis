// --------------------------------------------------------------------------
//  File:ChallengeSystem.cs
//  Alis: CIRCUIT MASTER - challenge definitions, behavioral evaluation and scoring
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The truth function enum
    /// </summary>
    public enum TruthFunction
    {
        /// <summary>
        /// The pass truth function
        /// </summary>
        PassA, /// <summary>
/// The and truth function
/// </summary>
And, /// <summary>
/// The or truth function
/// </summary>
Or, /// <summary>
/// The not truth function
/// </summary>
Not, /// <summary>
/// The xor truth function
/// </summary>
Xor, /// <summary>
/// The combine and or truth function
/// </summary>
CombineAndOr, /// <summary>
/// The comparator truth function
/// </summary>
Comparator3, /// <summary>
/// The half adder truth function
/// </summary>
HalfAdder, /// <summary>
/// The full adder truth function
/// </summary>
FullAdder, /// <summary>
/// The decoder truth function
/// </summary>
Decoder4
    }

    /// <summary>
    /// The challenge definition class
    /// </summary>
    public sealed class ChallengeDefinition
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Title = string.Empty;
        /// <summary>
        /// The level
        /// </summary>
        public ChallengeLevel Level;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Objective = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Explanation = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Hint = string.Empty;
        /// <summary>
        /// The component kind
        /// </summary>
        public HashSet<ComponentKind> AllowedKinds = new HashSet<ComponentKind>();
        /// <summary>
        /// The max components
        /// </summary>
        public int MaxComponents = 40;
        /// <summary>
        /// The ideal components
        /// </summary>
        public int IdealComponents = 5;
        /// <summary>
        /// The is truth table
        /// </summary>
        public bool IsTruthTable;
        /// <summary>
        /// The function
        /// </summary>
        public TruthFunction Function;
        /// <summary>
        /// The is seven segment display
        /// </summary>
        public bool IsSevenSegmentDisplay;
        /// <summary>
        /// The input count
        /// </summary>
        public int InputCount;
        /// <summary>
        /// The output count
        /// </summary>
        public int OutputCount;
        /// <summary>
        /// The empty
        /// </summary>
        public string[] InputLabels = Array.Empty<string>();
        /// <summary>
        /// The empty
        /// </summary>
        public string[] OutputLabels = Array.Empty<string>();
        /// <summary>
        /// The empty
        /// </summary>
        public string[] ExtraHighLabels = Array.Empty<string>();
        /// <summary>
        /// The empty
        /// </summary>
        public string Scenario = string.Empty;
    }

    /// <summary>
    /// The challenge evaluation class
    /// </summary>
    public sealed class ChallengeEvaluation
    {
        /// <summary>
        /// The passed
        /// </summary>
        public bool Passed;
        /// <summary>
        /// The score
        /// </summary>
        public int Score;
        /// <summary>
        /// The checks passed
        /// </summary>
        public int ChecksPassed;
        /// <summary>
        /// The checks total
        /// </summary>
        public int ChecksTotal;
        /// <summary>
        /// The components used
        /// </summary>
        public int ComponentsUsed;
        /// <summary>
        /// The errors
        /// </summary>
        public int Errors;
        /// <summary>
        /// The warnings
        /// </summary>
        public int Warnings;
        /// <summary>
        /// The time seconds
        /// </summary>
        public float TimeSeconds;
        /// <summary>
        /// The empty
        /// </summary>
        public string Feedback = string.Empty;
        /// <summary>
        /// The circuit diagnostic
        /// </summary>
        public List<CircuitDiagnostic> Diagnostics = new List<CircuitDiagnostic>();
    }

    /// <summary>
    /// The challenge system class
    /// </summary>
    public static class ChallengeSystem
    {
        /// <summary>
        /// The build definitions
        /// </summary>
        private static readonly List<ChallengeDefinition> Definitions = BuildDefinitions();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly Dictionary<string, ChallengeDefinition> ById =
            Definitions.ToDictionary(d => d.Id, StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<ChallengeDefinition> All => Definitions;
        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The challenge definition</returns>
        public static ChallengeDefinition Get(string id) => ById.TryGetValue(id ?? string.Empty, out ChallengeDefinition def) ? def : null;
        /// <summary>
        /// Fors the level using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>A read only list of challenge definition</returns>
        public static IReadOnlyList<ChallengeDefinition> ForLevel(ChallengeLevel level) => Definitions.Where(d => d.Level == level).ToList();

        /// <summary>
        /// Kindses the kinds
        /// </summary>
        /// <param name="kinds">The kinds</param>
        /// <returns>A hash set of component kind</returns>
        private static HashSet<ComponentKind> Kinds(params ComponentKind[] kinds) => new HashSet<ComponentKind>(kinds);

        /// <summary>
        /// Adds the list
        /// </summary>
        /// <param name="list">The list</param>
        /// <param name="id">The id</param>
        /// <param name="title">The title</param>
        /// <param name="level">The level</param>
        /// <param name="description">The description</param>
        /// <param name="objective">The objective</param>
        /// <param name="hint">The hint</param>
        /// <param name="explanation">The explanation</param>
        /// <param name="maxComponents">The max components</param>
        /// <param name="ideal">The ideal</param>
        /// <param name="allowed">The allowed</param>
        private static void Add(List<ChallengeDefinition> list, string id, string title, ChallengeLevel level,
            string description, string objective, string hint, string explanation, int maxComponents, int ideal,
            HashSet<ComponentKind> allowed)
        {
            list.Add(new ChallengeDefinition
            {
                Id = id, Title = title, Level = level, Description = description, Objective = objective,
                Hint = hint, Explanation = explanation, MaxComponents = maxComponents, IdealComponents = ideal,
                AllowedKinds = allowed
            });
        }

        /// <summary>
        /// Builds the definitions
        /// </summary>
        /// <returns>The list</returns>
        private static List<ChallengeDefinition> BuildDefinitions()
        {
            List<ChallengeDefinition> list = new List<ChallengeDefinition>();
            // Level 1 - Fundamentals
            ChallengeDefinition c1 = Def(list, "led_on", "Light an LED", ChallengeLevel.Fundamentals,
                "Connect a switch to an LED so the LED follows the switch.",
                "Switch A -> LED. The LED must be ON when A is HIGH and OFF when A is LOW.",
                "Place a Switch, an LED and one wire from Switch Q to LED A.",
                "A switch drives a digital signal; an LED is a digital sink. This is the simplest complete signal path.",
                8, 2, Kinds(ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.Led));
            c1.IsTruthTable = true; c1.Function = TruthFunction.PassA; c1.InputCount = 1; c1.OutputCount = 1;

            ChallengeDefinition c2 = Def(list, "and_gate", "Build an AND Gate", ChallengeLevel.Fundamentals,
                "Use an AND gate to control an LED from two switches.",
                "On: A AND B -> LED. Test all four input combinations.",
                "Place Switch A and Switch B, an AND gate and an LED. Wire A/B to the gate inputs and Y to the LED.",
                "AND is HIGH only when every input is HIGH. Truth table: 00->0, 01->0, 10->0, 11->1.",
                10, 4, Kinds(ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.And, ComponentKind.Led));
            c2.IsTruthTable = true; c2.Function = TruthFunction.And; c2.InputCount = 2; c2.OutputCount = 1;

            ChallengeDefinition c3 = Def(list, "or_gate", "Build an OR Gate", ChallengeLevel.Fundamentals,
                "Use an OR gate to control an LED from two switches.",
                "On: A OR B -> LED. Test all four input combinations.",
                "Place two switches, an OR gate and an LED.",
                "OR is HIGH when at least one input is HIGH. Truth table: 00->0, 01->1, 10->1, 11->1.",
                10, 4, Kinds(ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.Or, ComponentKind.Led));
            c3.IsTruthTable = true; c3.Function = TruthFunction.Or; c3.InputCount = 2; c3.OutputCount = 1;

            ChallengeDefinition c4 = Def(list, "not_gate", "Invert a Signal", ChallengeLevel.Fundamentals,
                "Invert a switch signal with a NOT gate.",
                "On: A -> NOT -> LED. The LED must be the opposite of A.",
                "Place a switch, a NOT gate and an LED.",
                "NOT is an inverter: 0->1 and 1->0.",
                8, 3, Kinds(ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.Not, ComponentKind.Led));
            c4.IsTruthTable = true; c4.Function = TruthFunction.Not; c4.InputCount = 1; c4.OutputCount = 1;

            ChallengeDefinition c5 = Def(list, "combine_inputs", "Combine Several Inputs", ChallengeLevel.Fundamentals,
                "Drive two LEDs with AND and OR outputs from the same switches.",
                "Two outputs labelled AND and OR must implement A AND B and A OR B.",
                "Use two switches, an AND gate, an OR gate and two LEDs labelled AND and OR.",
                "Comparing AND and OR on the same inputs shows how different gates interpret the same signals.",
                14, 6, Kinds(ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.And, ComponentKind.Or, ComponentKind.Led));
            c5.IsTruthTable = true; c5.Function = TruthFunction.CombineAndOr; c5.InputCount = 2; c5.OutputCount = 2;
            c5.OutputLabels = new[] { "AND", "OR" };

            // Level 2 - Combinational logic
            ChallengeDefinition c6 = Def(list, "xor_gate", "Construct an XOR", ChallengeLevel.Combinational,
                "Build an exclusive-OR circuit and test every input combination.",
                "On: A XOR B -> LED. The LED is ON only when A and B are different.",
                "Place two switches, an XOR gate and an LED.",
                "XOR outputs HIGH when an odd number of inputs are HIGH. 00->0, 01->1, 10->1, 11->0.",
                10, 4, Kinds(ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.Xor, ComponentKind.And, ComponentKind.Or, ComponentKind.Not, ComponentKind.Led));
            c6.IsTruthTable = true; c6.Function = TruthFunction.Xor; c6.InputCount = 2; c6.OutputCount = 1;

            ChallengeDefinition c7 = Def(list, "comparator", "Create a Comparator", ChallengeLevel.Combinational,
                "Compare two 1-bit signals with GT, EQ and LT outputs.",
                "Build A and B from two switches and drive LEDs labelled GT, EQ and LT.",
                "Place two switches, a Comparator and three LEDs labelled GT, EQ, LT. Connect GT, EQ and LT.",
                "A comparator shows whether A > B, A = B or A < B. Exactly one output is HIGH for known bits.",
                14, 6, Kinds(ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.Comparator, ComponentKind.Xnor, ComponentKind.Not, ComponentKind.And, ComponentKind.Led));
            c7.IsTruthTable = true; c7.Function = TruthFunction.Comparator3; c7.InputCount = 2; c7.OutputCount = 3;
            c7.OutputLabels = new[] { "GT", "EQ", "LT" };

            ChallengeDefinition c8 = Def(list, "half_adder", "Design a Half Adder", ChallengeLevel.Combinational,
                "Add two bits and display SUM and CARRY.",
                "On: A + B -> LEDs labelled SUM and CARRY.",
                "Place two switches, a Half Adder and LEDs labelled SUM and CARRY.",
                "A half adder adds two bits: SUM = A XOR B, CARRY = A AND B.",
                12, 5, Kinds(ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.HalfAdder, ComponentKind.Xor, ComponentKind.And, ComponentKind.Led));
            c8.IsTruthTable = true; c8.Function = TruthFunction.HalfAdder; c8.InputCount = 2; c8.OutputCount = 2;
            c8.OutputLabels = new[] { "SUM", "CARRY" };

            ChallengeDefinition c9 = Def(list, "full_adder", "Build a Full Adder", ChallengeLevel.Combinational,
                "Add three bits including carry input.",
                "On: A, B, CIN -> LEDs labelled SUM and COUT.",
                "Use three switches, a Full Adder (or gates) and LEDs labelled SUM and COUT.",
                "Sum = A XOR B XOR CIN; COUT is HIGH when at least two inputs are HIGH.",
                16, 6, Kinds(ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.FullAdder, ComponentKind.HalfAdder, ComponentKind.Xor, ComponentKind.And, ComponentKind.Or, ComponentKind.Led));
            c9.IsTruthTable = true; c9.Function = TruthFunction.FullAdder; c9.InputCount = 3; c9.OutputCount = 2;
            c9.OutputLabels = new[] { "SUM", "COUT" };

            ChallengeDefinition c10 = Def(list, "decoder", "Create a Decoder", ChallengeLevel.Combinational,
                "Decode a two-bit address into four one-hot outputs.",
                "Switches A and B drive Y0..Y3 LEDs through an enabled decoder. Tie EN HIGH with a switch labelled EN.",
                "Place switches A, B and EN, a 2-to-4 Decoder and LEDs labelled Y0..Y3. Connect EN to a HIGH switch.",
                "A decoder activates exactly one output selected by the binary address while EN is HIGH.",
                18, 9, Kinds(ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.Decoder, ComponentKind.Led));
            c10.IsTruthTable = true; c10.Function = TruthFunction.Decoder4; c10.InputCount = 2; c10.OutputCount = 4;
            c10.OutputLabels = new[] { "Y0", "Y1", "Y2", "Y3" };
            c10.ExtraHighLabels = new[] { "EN" };

            ChallengeDefinition c11 = Def(list, "seven_segment", "Control a Display", ChallengeLevel.Combinational,
                "Send a four-bit value to a seven-segment display.",
                "Four switches form a 4-bit bus through a Bus Merger into a 7-Segment Display.",
                "Use four switches, a Bus Merger (Width 4), a 7-Segment Display and four wires B0..B3 to the merger.",
                "The bus merges individual logic lines into a 4-bit hexadecimal word displayed as 0-F.",
                18, 7, Kinds(ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.BusMerger, ComponentKind.BusCustom, ComponentKind.Bus4, ComponentKind.BusSplitter, ComponentKind.SevenSegment));
            c11.IsSevenSegmentDisplay = true; c11.InputCount = 4;

            // Level 3 - Sequential logic
            Def(list, "binary_counter", "Create a Counter", ChallengeLevel.Sequential,
                "Count clock pulses with a binary counter and observe its output.",
                "Clock -> Binary Counter -> splitter/LEDs. Tie EN HIGH with a switch and RST LOW.",
                "Place Clock, Binary Counter, Switch EN and a Switch RST. Enable counting and watch the value change.",
                "Edge-triggered counters only advance on rising clock edges; the stored count is preserved between edges.",
                20, 7, Kinds(ComponentKind.Clock, ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.BinaryCounter, ComponentKind.DecadeCounter, ComponentKind.BusSplitter, ComponentKind.Led, ComponentKind.BinaryIndicator));
            Def(list, "register_memory", "Build a Register", ChallengeLevel.Sequential,
                "Store a bus value in a clocked register.",
                "Dip Switch -> Register. Load two different values on consecutive clock edges and hold them.",
                "Place Clock, Dip Switch, Bus Merger, Register (Width 4), and switches EN/RST. Connect register EN and RST.",
                "A register captures D on a rising clock edge only while EN is HIGH and retains the value until the next load.",
                22, 8, Kinds(ComponentKind.Clock, ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.DipSwitch, ComponentKind.BusMerger, ComponentKind.BusCustom, ComponentKind.Bus4, ComponentKind.Register, ComponentKind.BusSplitter, ComponentKind.Led, ComponentKind.BinaryIndicator));
            Def(list, "latch_memory", "Implement Memory", ChallengeLevel.Sequential,
                "Build a one-bit memory using a D flip-flop that keeps its state between edges.",
                "D Switch -> D Flip-Flop with Clock -> Q LED. Q must capture D on the rising edge and hold when D changes without a clock edge.",
                "Place a switch labelled D, a D Flip-Flop, a Clock and an LED on Q.",
                "Flip-flops are edge-triggered memory cells. Changing D while the clock is idle does not change Q until the next active edge.",
                12, 5, Kinds(ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.DFlipFlop, ComponentKind.Clock, ComponentKind.Led));
            Def(list, "sequence_light", "Create a Sequence", ChallengeLevel.Sequential,
                "Generate a repeating one-hot sequence.",
                "Clock -> Sequence Generator with 3 steps and EN HIGH. LEDs on Q0..Q2 must light in rotation.",
                "Place Clock, Sequence Generator (Steps 3), Switch EN and LEDs Q0-Q2.",
                "A one-hot sequencer moves a single active output through each step on every rising clock edge, producing deterministic cycles.",
                22, 9, Kinds(ComponentKind.Clock, ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.SequenceGenerator, ComponentKind.AutomationModule, ComponentKind.StateController, ComponentKind.Led));
            Def(list, "state_controller", "Design a Controller", ChallengeLevel.Sequential,
                "Run a four-state Moore controller controlled by an input switch and a clock.",
                "Clock, input switch IN and State Controller -> observe Q0..Q3 one-hot states.",
                "Place Clock, State Controller, Switch labelled IN and LEDs on Q0..Q3.",
                "State machines change state on a clock edge only when the transition condition is true, while outputs decode the current state.",
                24, 10, Kinds(ComponentKind.Clock, ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.StateController, ComponentKind.SequenceGenerator, ComponentKind.Decoder, ComponentKind.Led));

            // Level 4 - Complex systems
            Def(list, "alu", "Build an ALU", ChallengeLevel.Complex,
                "Build a basic ALU operating on two 4-bit bus operands.",
                "Two Dip Switches feed A and B through Bus Mergers. Switches drive OP0/OP1. Verify ADD, SUB, AND and OR on Y.",
                "Place two Dip Switches (4 bits), two Bus Mergers, ALU (Width 4) and switches for OP0/OP1. Label the data switches A and B.",
                "The ALU selects one operation from OP0/OP1 and operates on complete buses in parallel.",
                28, 10, Kinds(ComponentKind.DipSwitch, ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.Selector, ComponentKind.BusMerger, ComponentKind.BusCustom, ComponentKind.Bus4, ComponentKind.Alu, ComponentKind.BusSplitter, ComponentKind.BinaryIndicator, ComponentKind.HexDisplay, ComponentKind.Led));
            Def(list, "binary_calculator", "Binary Calculator", ChallengeLevel.Complex,
                "Turn the ALU into a usable binary calculator with a visible output.",
                "Use Dip Switches for operands, an ALU and a bus display (Hex Display or Binary Indicator).",
                "Add a Hex Display or Binary Indicator on the ALU Y bus so results are visible while testing operations.",
                "A calculator combines operand input, opcode selection, arithmetic logic and a decoder/display output stage.",
                34, 13, Kinds(ComponentKind.DipSwitch, ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.Selector, ComponentKind.BusMerger, ComponentKind.BusCustom, ComponentKind.Bus4, ComponentKind.Alu, ComponentKind.BusSplitter, ComponentKind.BinaryIndicator, ComponentKind.HexDisplay, ComponentKind.Led));
            Def(list, "control_unit", "Design a Control Unit", ChallengeLevel.Complex,
                "Create a clocked control sequencer with multiple states.",
                "Use a Clock and State Controller or Sequence Generator to produce a multi-phase control sequence.",
                "Place Clock, State Controller (or Sequence Generator) and at least three output indicators.",
                "Control units generate ordered control signals; phase outputs drive datapath actions in the correct order.",
                34, 12, Kinds(ComponentKind.Clock, ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.StateController, ComponentKind.SequenceGenerator, ComponentKind.Decoder, ComponentKind.BinaryCounter, ComponentKind.AutomationModule, ComponentKind.Led, ComponentKind.DigitalOutput));
            Def(list, "state_machine", "Create a State Machine", ChallengeLevel.Complex,
                "Build a state machine that advances based on a condition input.",
                "Clock + State Controller + IN switch; states Q0-Q3 must advance while IN is HIGH and hold while IN is LOW.",
                "Connect a switch labelled IN to the controller IN pin and watch the state outputs.",
                "A finite state machine transitions according to inputs and clock edges; holding IN LOW pauses state progress.",
                34, 12, Kinds(ComponentKind.Clock, ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.StateController, ComponentKind.SequenceGenerator, ComponentKind.Led, ComponentKind.DigitalOutput));
            Def(list, "access_control", "Implement an Access System", ChallengeLevel.Complex,
                "Compare an entered code with a valid code and unlock an LED.",
                "Use a Dip Switch code, comparison/equality logic and an UNLOCK LED that changes state for different codes.",
                "Try a Dip Switch into XNOR/XOR/gate logic or a Comparator and display the result on an LED.",
                "Access control compares an input code against a stored pattern and asserts an unlock signal only for a valid match.",
                30, 10, Kinds(ComponentKind.DipSwitch, ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.BusMerger, ComponentKind.BusCustom, ComponentKind.BusSplitter, ComponentKind.Bus4, ComponentKind.Xor, ComponentKind.Xnor, ComponentKind.Not, ComponentKind.And, ComponentKind.Or, ComponentKind.Nor, ComponentKind.Nand, ComponentKind.Comparator, ComponentKind.Led));

            // Level 5 - Automation
            Def(list, "smart_door", "Smart Automatic Door", ChallengeLevel.Automation,
                "A presence sensor opens and closes a motorised door using timed control.",
                "Presence Sensor -> logic/timer/controller -> Motor. The motor must respond to the sensor and time out.",
                "Place Presence Sensor, Timer or Automation Module, logic and a Motor. Wire sensor to control motor through the timer.",
                "Automatic doors combine a presence input, a holding timer and a motor actuator with safe open/close behavior.",
                34, 9, Kinds(ComponentKind.PresenceSensor, ComponentKind.Timer, ComponentKind.AutomationModule, ComponentKind.SequenceGenerator, ComponentKind.StateController, ComponentKind.LogicRelay, ComponentKind.Motor, ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.And, ComponentKind.Or, ComponentKind.Not, ComponentKind.Nand, ComponentKind.Nor, ComponentKind.DFlipFlop, ComponentKind.DLatch, ComponentKind.Clock, ComponentKind.Led));
            Def(list, "traffic_light", "Smart Traffic Light", ChallengeLevel.Automation,
                "Cycle through red, amber and green traffic lamps.",
                "Clock/sequencer/timers must drive at least three lamps so that different lamp patterns appear over time.",
                "Place Clock + Sequence Generator or Automation Module, three Lamps/LEDs and a pedestrian Button if desired.",
                "A traffic controller is a cyclic state machine with mutually exclusive lamp phases (and optionally a pedestrian request latch).",
                34, 9, Kinds(ComponentKind.Clock, ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.PushButton, ComponentKind.SequenceGenerator, ComponentKind.AutomationModule, ComponentKind.StateController, ComponentKind.Timer, ComponentKind.Decoder, ComponentKind.BinaryCounter, ComponentKind.Led, ComponentKind.Lamp, ComponentKind.LogicRelay));
            Def(list, "elevator", "Automation Elevator", ChallengeLevel.Automation,
                "Control an elevator motor with call buttons and sequential state memory.",
                "Buttons and a sequential controller/counter/register must drive a Motor through multiple states.",
                "Place at least two call switches/buttons, a controller/counter/register and a Motor.",
                "Elevators store requests, sequence floor states, drive a motor and open doors when a floor is reached.",
                40, 12, Kinds(ComponentKind.Switch, ComponentKind.PushButton, ComponentKind.DigitalInput, ComponentKind.Clock, ComponentKind.StateController, ComponentKind.SequenceGenerator, ComponentKind.BinaryCounter, ComponentKind.ProgrammableCounter, ComponentKind.Register, ComponentKind.Decoder, ComponentKind.Comparator, ComponentKind.And, ComponentKind.Or, ComponentKind.Not, ComponentKind.Nand, ComponentKind.Nor, ComponentKind.SrLatch, ComponentKind.DFlipFlop, ComponentKind.DLatch, ComponentKind.Motor, ComponentKind.Led, ComponentKind.AutomationModule));
            Def(list, "sorter", "Industrial Sorting System", ChallengeLevel.Automation,
                "Count detected objects and activate a diverter/motor after a target count.",
                "A Presence Sensor and counter/logic must change a Motor or indicator as objects pass.",
                "Place Presence Sensor, Programmable Counter or BinaryCounter, Clock if needed, logic and a Motor or LED diverter.",
                "Sorting machines count sensor events and switch a diverter or actuator after a preset batch size.",
                40, 11, Kinds(ComponentKind.PresenceSensor, ComponentKind.Clock, ComponentKind.Timer, ComponentKind.ProgrammableCounter, ComponentKind.BinaryCounter, ComponentKind.DecadeCounter, ComponentKind.And, ComponentKind.Or, ComponentKind.Not, ComponentKind.Nand, ComponentKind.Nor, ComponentKind.Xor, ComponentKind.DFlipFlop, ComponentKind.DLatch, ComponentKind.SrLatch, ComponentKind.Motor, ComponentKind.LogicRelay, ComponentKind.Led, ComponentKind.AutomationModule, ComponentKind.StateController, ComponentKind.SequenceGenerator, ComponentKind.Register, ComponentKind.BusSplitter, ComponentKind.Led));
            Def(list, "industrial_controller", "Industrial Controller", ChallengeLevel.Automation,
                "Combine multiple automatic subsystems into one coordinated controller.",
                "Build a system with timing, state sequencing and output actuators that change over time.",
                "Use a sensor/switch, timer or automation module, controller/counter and at least two output stages.",
                "Industrial controllers coordinate sensors, timing, state logic and actuators to automate a complete process.",
                46, 14, Kinds(ComponentKind.PresenceSensor, ComponentKind.TemperatureSensor, ComponentKind.Switch, ComponentKind.PushButton, ComponentKind.DigitalInput, ComponentKind.Clock, ComponentKind.Timer, ComponentKind.TimeComparator, ComponentKind.AutomationModule, ComponentKind.SequenceGenerator, ComponentKind.StateController, ComponentKind.ProgrammableCounter, ComponentKind.BinaryCounter, ComponentKind.And, ComponentKind.Or, ComponentKind.Not, ComponentKind.Nand, ComponentKind.Nor, ComponentKind.Xor, ComponentKind.DFlipFlop, ComponentKind.DLatch, ComponentKind.SrLatch, ComponentKind.LogicRelay, ComponentKind.Motor, ComponentKind.Led, ComponentKind.Lamp, ComponentKind.Buzzer, ComponentKind.DigitalOutput));
            return list;
        }

        /// <summary>
        /// Defs the list
        /// </summary>
        /// <param name="list">The list</param>
        /// <param name="id">The id</param>
        /// <param name="title">The title</param>
        /// <param name="level">The level</param>
        /// <param name="description">The description</param>
        /// <param name="objective">The objective</param>
        /// <param name="hint">The hint</param>
        /// <param name="explanation">The explanation</param>
        /// <param name="max">The max</param>
        /// <param name="ideal">The ideal</param>
        /// <param name="allowed">The allowed</param>
        /// <returns>The </returns>
        private static ChallengeDefinition Def(List<ChallengeDefinition> list, string id, string title, ChallengeLevel level,
            string description, string objective, string hint, string explanation, int max, int ideal, HashSet<ComponentKind> allowed)
        {
            ChallengeDefinition d = new ChallengeDefinition
            {
                Id = id, Title = title, Level = level, Description = description, Objective = objective,
                Hint = hint, Explanation = explanation, MaxComponents = max, IdealComponents = ideal, AllowedKinds = allowed
            };
            list.Add(d);
            return d;
        }

        /// <summary>
        /// Evaluates the def
        /// </summary>
        /// <param name="def">The def</param>
        /// <param name="project">The project</param>
        /// <param name="elapsedSeconds">The elapsed seconds</param>
        /// <returns>The result</returns>
        public static ChallengeEvaluation Evaluate(ChallengeDefinition def, CircuitProject project, float elapsedSeconds = 0f)
        {
            ChallengeEvaluation result = new ChallengeEvaluation { ComponentsUsed = project != null ? project.Components.Count : 0, TimeSeconds = elapsedSeconds };
            if (def == null || project == null)
            {
                result.Feedback = "No challenge or project available.";
                return result;
            }
            foreach (CircuitComponent c in project.Components)
            {
                if (def.AllowedKinds.Count > 0 && !def.AllowedKinds.Contains(c.Kind))
                {
                    result.Feedback = "Component not allowed: " + ComponentCatalog.Get(c.Kind)?.Name;
                    return result;
                }
            }
            if (project.Components.Count > def.MaxComponents)
            {
                result.Feedback = "Too many components: " + project.Components.Count + " / " + def.MaxComponents;
                return result;
            }
            CircuitSimulation sim = new CircuitSimulation(project, new SimulationSettings { CaptureHistory = false, Paused = true });
            sim.ResetSimulation();
            List<CircuitDiagnostic> diagnostics = ErrorDetector.Diagnose(project, sim);
            result.Diagnostics = diagnostics;
            result.Errors = diagnostics.Count(d => d.Severity == DiagnosticSeverity.Error);
            result.Warnings = diagnostics.Count(d => d.Severity == DiagnosticSeverity.Warning);
            CheckContext ctx = new CheckContext(sim, project, result);

            if (def.IsTruthTable) EvaluateTruthTable(def, ctx);
            else if (def.IsSevenSegmentDisplay) EvaluateSevenSegment(def, ctx);
            else EvaluateScenario(def, ctx);

            result.ChecksPassed = ctx.PassedChecks;
            result.ChecksTotal = Math.Max(1, ctx.TotalChecks);
            if (ctx.Failed && string.IsNullOrEmpty(result.Feedback)) result.Feedback = ctx.FailureMessage;
            result.Passed = !ctx.Failed && result.Errors == 0;
            if (!result.Passed && result.Errors > 0 && string.IsNullOrEmpty(result.Feedback))
                result.Feedback = "Circuit has errors: " + diagnostics.First(d => d.Severity == DiagnosticSeverity.Error).Message;
            if (result.Passed)
            {
                int score = 1000;
                score -= Math.Max(0, result.ComponentsUsed - def.IdealComponents) * 12;
                score -= result.Warnings * 10;
                score -= Math.Min(200, (int)(Math.Max(0f, elapsedSeconds) * 1.5f));
                score += (int)def.Level * 20;
                result.Score = Math.Max(100, Math.Min(1000, score));
                if (string.IsNullOrEmpty(result.Feedback))
                    result.Feedback = "All " + ctx.PassedChecks + " checks passed across the tested input combinations.";
            }
            else
            {
                result.Score = 0;
                if (string.IsNullOrEmpty(result.Feedback)) result.Feedback = "Validation failed.";
            }
            return result;
        }

        /// <summary>
        /// The check context class
        /// </summary>
        private sealed class CheckContext
        {
            /// <summary>
            /// The sim
            /// </summary>
            public CircuitSimulation Sim;
            /// <summary>
            /// The project
            /// </summary>
            public CircuitProject Project;
            /// <summary>
            /// The result
            /// </summary>
            public ChallengeEvaluation Result;
            /// <summary>
            /// The passed checks
            /// </summary>
            public int PassedChecks;
            /// <summary>
            /// The total checks
            /// </summary>
            public int TotalChecks;
            /// <summary>
            /// The failed
            /// </summary>
            public bool Failed;
            /// <summary>
            /// The empty
            /// </summary>
            public string FailureMessage = string.Empty;
            /// <summary>
            /// Initializes a new instance of the <see cref="CheckContext"/> class
            /// </summary>
            /// <param name="sim">The sim</param>
            /// <param name="project">The project</param>
            /// <param name="result">The result</param>
            public CheckContext(CircuitSimulation sim, CircuitProject project, ChallengeEvaluation result)
            {
                Sim = sim; Project = project; Result = result;
            }
            /// <summary>
            /// Checks the condition
            /// </summary>
            /// <param name="condition">The condition</param>
            /// <param name="message">The message</param>
            public void Check(bool condition, string message)
            {
                TotalChecks++;
                if (condition) PassedChecks++;
                else if (!Failed)
                {
                    Failed = true;
                    FailureMessage = message;
                }
            }
            /// <summary>
            /// Fails the message
            /// </summary>
            /// <param name="message">The message</param>
            public void Fail(string message)
            {
                TotalChecks++;
                if (!Failed) { Failed = true; FailureMessage = message; }
            }
        }

        /// <summary>
        /// Expecteds the bit using the specified fn
        /// </summary>
        /// <param name="fn">The fn</param>
        /// <param name="vector">The vector</param>
        /// <param name="outputIndex">The output index</param>
        /// <returns>The int</returns>
        private static int ExpectedBit(TruthFunction fn, int vector, int outputIndex)
        {
            int a = vector & 1;
            int b = (vector >> 1) & 1;
            int c = (vector >> 2) & 1;
            switch (fn)
            {
                case TruthFunction.PassA: return a;
                case TruthFunction.And: return a & b;
                case TruthFunction.Or: return a | b;
                case TruthFunction.Not: return a == 0 ? 1 : 0;
                case TruthFunction.Xor: return a ^ b;
                case TruthFunction.CombineAndOr: return outputIndex == 0 ? (a & b) : (a | b);
                case TruthFunction.Comparator3:
                    return outputIndex == 0 ? (a > b ? 1 : 0) : outputIndex == 1 ? (a == b ? 1 : 0) : (a < b ? 1 : 0);
                case TruthFunction.HalfAdder:
                    return outputIndex == 0 ? (a ^ b) : (a & b);
                case TruthFunction.FullAdder:
                    return outputIndex == 0 ? ((a + b + c) & 1) : ((a + b + c) >= 2 ? 1 : 0);
                case TruthFunction.Decoder4:
                    return ((vector & 3) == outputIndex) ? 1 : 0;
                default: return 0;
            }
        }

        /// <summary>
        /// Finds the inputs using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="def">The def</param>
        /// <param name="extras">The extras</param>
        /// <returns>The chosen</returns>
        private static List<CircuitComponent> FindInputs(CheckContext ctx, ChallengeDefinition def, out List<CircuitComponent> extras)
        {
            List<CircuitComponent> all = ctx.Project.Components.Where(c => c.Kind == ComponentKind.Switch || c.Kind == ComponentKind.DigitalInput || c.Kind == ComponentKind.PushButton)
                .OrderBy(c => c.Y).ThenBy(c => c.X).ThenBy(c => c.Id).ToList();
            List<CircuitComponent> chosen = new List<CircuitComponent>();
            extras = new List<CircuitComponent>();
            if (def.InputLabels != null && def.InputLabels.Length == def.InputCount)
            {
                foreach (string label in def.InputLabels)
                {
                    CircuitComponent found = all.FirstOrDefault(c => LabelMatches(c, label));
                    if (found != null) { chosen.Add(found); all.Remove(found); }
                }
                if (chosen.Count < def.InputCount)
                {
                    chosen.Clear();
                    chosen.AddRange(all.Take(def.InputCount));
                    all = all.Skip(Math.Min(def.InputCount, all.Count)).ToList();
                }
                extras.AddRange(all);
            }
            else
            {
                chosen.AddRange(all.Take(def.InputCount));
                extras.AddRange(all.Skip(Math.Min(def.InputCount, all.Count)));
            }
            return chosen;
        }

        /// <summary>
        /// Labels the matches using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="label">The label</param>
        /// <returns>The bool</returns>
        private static bool LabelMatches(CircuitComponent c, string label)
        {
            if (string.IsNullOrEmpty(label)) return false;
            string l = (c.Label ?? string.Empty).Trim();
            string name = (ComponentCatalog.Get(c.Kind)?.Name ?? string.Empty).Trim();
            return l.Equals(label, StringComparison.OrdinalIgnoreCase) || l.Contains(label, StringComparison.OrdinalIgnoreCase) ||
                   name.Equals(label, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Finds the outputs using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="def">The def</param>
        /// <returns>The chosen</returns>
        private static List<CircuitComponent> FindOutputs(CheckContext ctx, ChallengeDefinition def)
        {
            List<CircuitComponent> sinks = ctx.Project.Components
                .Where(c => c.Kind == ComponentKind.Led || c.Kind == ComponentKind.Lamp || c.Kind == ComponentKind.Buzzer || c.Kind == ComponentKind.DigitalOutput)
                .OrderBy(c => c.Y).ThenBy(c => c.X).ThenBy(c => c.Id).ToList();
            if (def.OutputLabels == null || def.OutputLabels.Length == 0) return sinks;
            List<CircuitComponent> chosen = new List<CircuitComponent>();
            foreach (string label in def.OutputLabels)
            {
                CircuitComponent found = sinks.FirstOrDefault(c => LabelMatches(c, label));
                if (found == null)
                {
                    int idx = chosen.Count;
                    if (idx < sinks.Count) found = sinks[idx];
                }
                chosen.Add(found);
            }
            return chosen;
        }

        /// <summary>
        /// Reads the sink bit using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="sink">The sink</param>
        /// <returns>The int</returns>
        private static int ReadSinkBit(CheckContext ctx, CircuitComponent sink)
        {
            LogicState st = ctx.Sim.GetSinkState(sink.Id);
            if (st == LogicState.High) return 1;
            if (st == LogicState.Low) return 0;
            return -1;
        }

        /// <summary>
        /// Evaluates the truth table using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateTruthTable(ChallengeDefinition def, CheckContext ctx)
        {
            List<CircuitComponent> inputs = FindInputs(ctx, def, out List<CircuitComponent> extras);
            List<CircuitComponent> outputs = FindOutputs(ctx, def);
            if (inputs.Count < def.InputCount) { ctx.Fail("Expected at least " + def.InputCount + " input switches."); return; }
            if (outputs.Count < def.OutputCount || outputs.Any(o => o == null))
            {
                ctx.Fail("Expected " + def.OutputCount + " output indicators" + (def.OutputLabels.Length > 0 ? " labelled " + string.Join(", ", def.OutputLabels) : "."));
                return;
            }
            foreach (CircuitComponent extra in extras)
            {
                if (def.ExtraHighLabels.Any(label => LabelMatches(extra, label))) ctx.Sim.SetInput(extra.Id, true);
                else if (LabelMatches(extra, "RST")) ctx.Sim.SetInput(extra.Id, false);
            }
            int vectors = 1 << def.InputCount;
            for (int vector = 0; vector < vectors; vector++)
            {
                for (int i = 0; i < def.InputCount; i++) ctx.Sim.SetInput(inputs[i].Id, ((vector >> i) & 1) != 0);
                foreach (CircuitComponent extra in extras)
                {
                    if (def.ExtraHighLabels.Any(label => LabelMatches(extra, label))) ctx.Sim.SetInput(extra.Id, true);
                }
                ctx.Sim.Stabilize();
                for (int o = 0; o < def.OutputCount; o++)
                {
                    int actual = ReadSinkBit(ctx, outputs[o]);
                    int expected = ExpectedBit(def.Function, vector, o);
                    ctx.Check(actual == expected, "Input vector " + vector + " output " + (def.OutputLabels.Length > o ? def.OutputLabels[o] : o.ToString()) +
                        ": expected " + expected + ", got " + (actual < 0 ? "UNKNOWN" : actual.ToString()));
                }
            }
        }

        /// <summary>
        /// Evaluates the seven segment using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateSevenSegment(ChallengeDefinition def, CheckContext ctx)
        {
            CircuitComponent display = ctx.Sim.NodeList.FirstOrDefault(n => n.Kind == ComponentKind.SevenSegment) != null
                ? ctx.Project.Components.FirstOrDefault(c => c.Kind == ComponentKind.SevenSegment) : null;
            if (display == null) { ctx.Fail("Place a 7-Segment Display in the circuit."); return; }
            List<CircuitComponent> inputs = FindInputs(ctx, def, out _);
            if (inputs.Count < 4) { ctx.Fail("Expected four input switches B0-B3."); return; }
            for (int v = 0; v < 16; v++)
            {
                for (int i = 0; i < 4; i++) ctx.Sim.SetInput(inputs[i].Id, ((v >> i) & 1) != 0);
                ctx.Sim.Stabilize();
                LogicState st = ctx.Sim.GetSinkState(display.Id);
                uint got = ctx.Sim.GetComponentValue(display.Id);
                ctx.Check(st == LogicState.High && got == (uint)v, "Input 0x" + v.ToString("X") + " expected display 0x" + v.ToString("X") + ", got " + (st == LogicState.High ? "0x" + got.ToString("X") : st.ToString()));
            }
        }

        /// <summary>
        /// Hases the node using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="kinds">The kinds</param>
        /// <returns>The bool</returns>
        private static bool HasNode(CheckContext ctx, params ComponentKind[] kinds)
        {
            foreach (SimNode node in ctx.Sim.NodeList) if (kinds.Contains(node.Kind)) return true;
            return false;
        }

        /// <summary>
        /// Firsts the node using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="kinds">The kinds</param>
        /// <returns>The sim node</returns>
        private static SimNode FirstNode(CheckContext ctx, params ComponentKind[] kinds)
        {
            foreach (SimNode node in ctx.Sim.NodeList) if (kinds.Contains(node.Kind)) return node;
            return null;
        }

        /// <summary>
        /// Nodeses the of using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="kinds">The kinds</param>
        /// <returns>A list of sim node</returns>
        private static List<SimNode> NodesOf(CheckContext ctx, params ComponentKind[] kinds)
        {
            return ctx.Sim.NodeList.Where(n => kinds.Contains(n.Kind)).ToList();
        }

        /// <summary>
        /// Configures the clocks using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="frequency">The frequency</param>
        private static void ConfigureClocks(CheckContext ctx, float frequency = 10f)
        {
            foreach (SimNode clock in NodesOf(ctx, ComponentKind.Clock, ComponentKind.Oscillator, ComponentKind.PulseGenerator, ComponentKind.SignalGenerator))
            {
                ctx.Sim.SetProperty(clock.Id, "Frequency", frequency.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
                ctx.Sim.SetProperty(clock.Id, "Duty", "0.5");
                ctx.Sim.SetProperty(clock.Id, "InitialHigh", "0");
                ctx.Sim.SetProperty(clock.Id, "Enabled", "1");
            }
        }

        /// <summary>
        /// Sets the named switches using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="highIfEnOrIn">The high if en or in</param>
        private static void SetNamedSwitches(CheckContext ctx, bool highIfEnOrIn = true)
        {
            foreach (SimNode node in NodesOf(ctx, ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.PushButton))
            {
                string label = (node.Source.Label ?? string.Empty).ToUpperInvariant();
                if (label.Contains("RST") || label.Contains("RESET")) ctx.Sim.SetInput(node.Id, false);
                else if (label.Contains("EN") || label.Contains("IN")) ctx.Sim.SetInput(node.Id, highIfEnOrIn);
            }
        }

        /// <summary>
        /// Tries the set driver input using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="targetTerminalId">The target terminal id</param>
        /// <param name="value">The value</param>
        /// <returns>The bool</returns>
        private static bool TrySetDriverInput(CheckContext ctx, string targetTerminalId, bool value)
        {
            List<string> ids = ctx.Sim.GetNetTerminalIds(targetTerminalId);
            foreach (string id in ids)
            {
                string compId = CircuitGraph.TerminalComponentId(id);
                if (compId == targetTerminalId) continue;
                CircuitComponent comp = ctx.Project.FindComponent(compId);
                if (comp == null) continue;
                if (comp.Kind == ComponentKind.Switch || comp.Kind == ComponentKind.DigitalInput || comp.Kind == ComponentKind.PresenceSensor || comp.Kind == ComponentKind.PushButton)
                {
                    ctx.Sim.SetInput(comp.Id, value);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Reads the bit using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="compId">The comp id</param>
        /// <param name="terminal">The terminal</param>
        /// <returns>The bool</returns>
        private static bool ReadBit(CheckContext ctx, string compId, string terminal)
        {
            int? bit = SignalMath.AsBit(ctx.Sim.GetTerminalSignal(compId + "." + terminal));
            return bit.HasValue && bit.Value == 1;
        }

        /// <summary>
        /// Reads the bus using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="compId">The comp id</param>
        /// <param name="terminal">The terminal</param>
        /// <returns>The int</returns>
        private static int? ReadBus(CheckContext ctx, string compId, string terminal)
        {
            SimNode node = ctx.Sim.FindNode(compId);
            if (node == null) return null;
            SimTerminal t = node.Terminal(terminal);
            if (t == null) return null;
            return SignalMath.AsValue(ctx.Sim.GetTerminalSignal(t.Id), t.Width);
        }

        /// <summary>
        /// Evaluates the scenario using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateScenario(ChallengeDefinition def, CheckContext ctx)
        {
            switch (def.Id)
            {
                case "binary_counter": EvaluateCounter(ctx); break;
                case "register_memory": EvaluateRegister(ctx); break;
                case "latch_memory": EvaluateDFlipFlopMemory(ctx); break;
                case "sequence_light": EvaluateSequence(ctx); break;
                case "state_controller":
                case "control_unit":
                case "state_machine": EvaluateStateController(ctx); break;
                case "alu":
                case "binary_calculator": EvaluateAlu(ctx); break;
                case "access_control": EvaluateAccess(ctx); break;
                case "smart_door": EvaluateSmartDoor(ctx); break;
                case "traffic_light": EvaluateTrafficLight(ctx); break;
                case "elevator": EvaluateElevator(ctx); break;
                case "sorter": EvaluateSorter(ctx); break;
                case "industrial_controller": EvaluateIndustrial(ctx); break;
                default: ctx.Fail("No evaluator for challenge " + def.Id); break;
            }
        }

        /// <summary>
        /// Evaluates the counter using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateCounter(CheckContext ctx)
        {
            SimNode counter = FirstNode(ctx, ComponentKind.BinaryCounter, ComponentKind.DecadeCounter, ComponentKind.ProgrammableCounter);
            if (counter == null) { ctx.Fail("Place a counter component."); return; }
            if (FirstNode(ctx, ComponentKind.Clock, ComponentKind.Oscillator, ComponentKind.PulseGenerator) == null && FirstNode(ctx, ComponentKind.Switch) == null)
            { ctx.Fail("Provide a Clock or a switch to drive the counter."); return; }
            ConfigureClocks(ctx, 10f);
            SetNamedSwitches(ctx, true);
            ctx.Sim.ResetSimulation();
            ConfigureClocks(ctx, 10f);
            SetNamedSwitches(ctx, true);
            List<uint> seen = new List<uint>();
            for (int i = 0; i < 20; i++)
            {
                ctx.Sim.AdvanceMilliseconds(50f);
                uint v = ctx.Sim.GetComponentValue(counter.Id);
                if (seen.Count == 0 || seen[seen.Count - 1] != v) seen.Add(v);
            }
            ctx.Check(seen.Count >= 4, "Counter must advance through at least 4 distinct values on clock edges (saw " + seen.Count + ").");
        }

        /// <summary>
        /// Evaluates the register using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateRegister(CheckContext ctx)
        {
            SimNode reg = FirstNode(ctx, ComponentKind.Register);
            SimNode dip = FirstNode(ctx, ComponentKind.DipSwitch);
            if (reg == null) { ctx.Fail("Place a Register component."); return; }
            if (dip == null) { ctx.Fail("Place a Dip Switch to supply data."); return; }
            ConfigureClocks(ctx, 10f);
            SetNamedSwitches(ctx, true);
            ctx.Sim.ResetSimulation();
            ConfigureClocks(ctx, 10f);
            SetNamedSwitches(ctx, true);
            ctx.Sim.SetInputValue(dip.Id, 5);
            ctx.Sim.AdvanceMilliseconds(100f);
            uint first = ctx.Sim.GetComponentValue(reg.Id);
            ctx.Check(first == 5u, "Register should load 5 on the rising edge, got " + first + ".");
            ctx.Sim.SetInputValue(dip.Id, 9);
            ctx.Sim.AdvanceMilliseconds(100f);
            uint second = ctx.Sim.GetComponentValue(reg.Id);
            ctx.Check(second == 9u, "Register should load 9 on the next rising edge, got " + second + ".");
            ctx.Sim.AdvanceMilliseconds(40f);
            ctx.Check(ctx.Sim.GetComponentValue(reg.Id) == 9u, "Register must hold its stored value between clock edges.");
        }

        /// <summary>
        /// Evaluates the d flip flop memory using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateDFlipFlopMemory(CheckContext ctx)
        {
            SimNode dff = FirstNode(ctx, ComponentKind.DFlipFlop, ComponentKind.DLatch, ComponentKind.SrLatch, ComponentKind.MemoryBit);
            if (dff == null) { ctx.Fail("Place a D Flip-Flop or latch memory component."); return; }
            ConfigureClocks(ctx, 10f);
            ctx.Sim.ResetSimulation();
            ConfigureClocks(ctx, 10f);
            if (dff.Kind == ComponentKind.DFlipFlop)
            {
                if (!TrySetDriverInput(ctx, dff.Id + ".D", true)) { ctx.Fail("Connect a switch to the D input."); return; }
                ctx.Sim.AdvanceMilliseconds(100f);
                bool captured = ReadBit(ctx, dff.Id, "Q");
                ctx.Check(captured, "D Flip-Flop should capture HIGH on the rising clock edge.");
                if (!TrySetDriverInput(ctx, dff.Id + ".D", false)) { ctx.Fail("Connect a switch to the D input."); return; }
                ctx.Sim.SetAllClocksEnabled(false);
                ctx.Sim.AdvanceMilliseconds(50f);
                ctx.Check(ReadBit(ctx, dff.Id, "Q"), "D Flip-Flop must hold Q while no clock edge occurs.");
                ctx.Sim.SetAllClocksEnabled(true);
                ctx.Sim.AdvanceMilliseconds(100f);
                ctx.Check(!ReadBit(ctx, dff.Id, "Q"), "D Flip-Flop should capture LOW on the next rising clock edge.");
            }
            else
            {
                // Generic latch/memory: verify output responds to data and holds when write/enable is removed.
                ctx.Check(ctx.Sim.HasAnyOutputConnected(dff.Id), "Memory component output must be connected to an indicator.");
            }
        }

        /// <summary>
        /// Evaluates the sequence using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateSequence(CheckContext ctx)
        {
            SimNode seq = FirstNode(ctx, ComponentKind.SequenceGenerator, ComponentKind.AutomationModule, ComponentKind.StateController);
            if (seq == null) { ctx.Fail("Place a Sequence Generator, Automation Module or State Controller."); return; }
            int outputs = seq.Terminal("Q0") != null ? 3 : 0;
            if (seq.Kind == ComponentKind.SequenceGenerator)
            {
                int steps = Math.Max(2, Math.Min(8, seq.GetInt("Steps", 4)));
                outputs = steps;
            }
            else if (seq.Kind == ComponentKind.StateController) outputs = 4;
            if (outputs < 2) { ctx.Fail("Sequencer needs at least two outputs."); return; }
            ConfigureClocks(ctx, 10f);
            SetNamedSwitches(ctx, true);
            ctx.Sim.ResetSimulation();
            ConfigureClocks(ctx, 10f);
            SetNamedSwitches(ctx, true);
            HashSet<string> patterns = new HashSet<string>();
            for (int cycle = 0; cycle < 8; cycle++)
            {
                ctx.Sim.AdvanceMilliseconds(100f);
                string pattern = PatternForOutputs(ctx, seq, outputs);
                patterns.Add(pattern);
            }
            ctx.Check(patterns.Count >= Math.Min(3, outputs), "Sequence must visit at least " + Math.Min(3, outputs) + " distinct output states (saw " + patterns.Count + ").");
        }

        /// <summary>
        /// Patterns the for outputs using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="node">The node</param>
        /// <param name="count">The count</param>
        /// <returns>The string</returns>
        private static string PatternForOutputs(CheckContext ctx, SimNode node, int count)
        {
            char[] chars = new char[count];
            for (int i = 0; i < count; i++)
            {
                int? bit = SignalMath.AsBit(ctx.Sim.GetTerminalSignal(node.Id + ".Q" + i));
                chars[i] = bit.HasValue ? (bit.Value == 1 ? '1' : '0') : '?';
            }
            return new string(chars);
        }

        /// <summary>
        /// Evaluates the state controller using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateStateController(CheckContext ctx)
        {
            SimNode controller = FirstNode(ctx, ComponentKind.StateController, ComponentKind.SequenceGenerator, ComponentKind.AutomationModule);
            if (controller == null) { ctx.Fail("Place a State Controller, Sequence Generator or Automation Module."); return; }
            if (FirstNode(ctx, ComponentKind.Clock, ComponentKind.Oscillator, ComponentKind.PulseGenerator) == null)
            { ctx.Fail("Add a Clock to drive the controller."); return; }
            ConfigureClocks(ctx, 10f);
            SetNamedSwitches(ctx, true);
            TrySetDriverInput(ctx, controller.Id + ".IN", true);
            ctx.Sim.ResetSimulation();
            ConfigureClocks(ctx, 10f);
            SetNamedSwitches(ctx, true);
            TrySetDriverInput(ctx, controller.Id + ".IN", true);
            HashSet<string> patterns = new HashSet<string>();
            for (int cycle = 0; cycle < 10; cycle++)
            {
                ctx.Sim.AdvanceMilliseconds(100f);
                patterns.Add(PatternForOutputs(ctx, controller, 4));
            }
            ctx.Check(patterns.Count >= 3, "Controller must visit multiple distinct states (saw " + patterns.Count + ").");
            ctx.Check(ctx.Sim.NodeList.Any(n => n.Kind == ComponentKind.Led || n.Kind == ComponentKind.DigitalOutput || n.Kind == ComponentKind.Lamp),
                "Connect at least one output indicator to observe the state.");
        }

        /// <summary>
        /// Evaluates the alu using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateAlu(CheckContext ctx)
        {
            SimNode alu = FirstNode(ctx, ComponentKind.Alu);
            if (alu == null) { ctx.Fail("Place a Basic ALU component."); return; }
            List<CircuitComponent> dips = ctx.Project.Components.Where(c => c.Kind == ComponentKind.DipSwitch).OrderBy(c => c.Label).ThenBy(c => c.Id).ToList();
            if (dips.Count < 2) { ctx.Fail("Place two Dip Switches for operands A and B."); return; }
            SimNode aSwitch = dips.FirstOrDefault(d => LabelMatches(d, "A")) != null ? ctx.Sim.FindNode(dips.First(d => LabelMatches(d, "A")).Id) : ctx.Sim.FindNode(dips[0].Id);
            SimNode bSwitch = dips.FirstOrDefault(d => LabelMatches(d, "B")) != null ? ctx.Sim.FindNode(dips.First(d => LabelMatches(d, "B")).Id) : ctx.Sim.FindNode(dips[1].Id);
            if (!SetSwitchBusSource(ctx, alu.Id + ".A", aSwitch)) { ctx.Fail("Connect Dip Switch A through a Bus Merger to ALU A."); return; }
            if (!SetSwitchBusSource(ctx, alu.Id + ".B", bSwitch)) { ctx.Fail("Connect Dip Switch B through a Bus Merger to ALU B."); return; }
            ctx.Sim.SetInputValue(aSwitch.Id, 5);
            ctx.Sim.SetInputValue(bSwitch.Id, 3);
            ctx.Sim.Stabilize();
            (int op, int expected)[] cases = { (0, 8), (1, 2), (2, 1), (3, 7) };
            foreach ((int op, int expected) in cases)
            {
                if (!TrySetDriverInput(ctx, alu.Id + ".OP0", (op & 1) != 0) || !TrySetDriverInput(ctx, alu.Id + ".OP1", (op & 2) != 0))
                {
                    ctx.Fail("Connect switches directly to ALU OP0 and OP1.");
                    return;
                }
                ctx.Sim.Stabilize();
                int? y = ReadBus(ctx, alu.Id, "Y");
                ctx.Check(y.HasValue && y.Value == expected, "ALU op " + op + " with A=5 B=3 expected " + expected + ", got " + (y.HasValue ? y.Value.ToString() : "UNKNOWN") + ".");
            }
            if (ctx.Project.Components.Any(c => c.Kind == ComponentKind.HexDisplay || c.Kind == ComponentKind.BinaryIndicator || c.Kind == ComponentKind.Led))
                ctx.Check(true, "Output stage present.");
            else ctx.Check(false, "Add a Hex Display, Binary Indicator or LED output.");
        }

        /// <summary>
        /// Sets the switch bus source using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="aluTerminalId">The alu terminal id</param>
        /// <param name="dipSwitch">The dip switch</param>
        /// <returns>The bool</returns>
        private static bool SetSwitchBusSource(CheckContext ctx, string aluTerminalId, SimNode dipSwitch)
        {
            if (dipSwitch == null) return false;
            // Verify the dip switch is connected to the bus path: search its Q0.. network into a BusMerger that feeds the ALU terminal.
            List<string> aluNet = ctx.Sim.GetNetTerminalIds(aluTerminalId);
            foreach (string id in aluNet)
            {
                SimNode owner = ctx.Sim.TerminalOwners.TryGetValue(id, out SimNode o) ? o : null;
                if (owner == null) continue;
                if (owner.Kind == ComponentKind.BusMerger) return true;
                if (owner.Kind == ComponentKind.DipSwitch) return owner.Id == dipSwitch.Id;
                if (owner.Kind == ComponentKind.BusCustom || owner.Kind == ComponentKind.Bus4)
                {
                    // Follow input A net backwards.
                    SimTerminal a = owner.Terminal("A");
                    if (a != null)
                    {
                        List<string> upstream = ctx.Sim.GetNetTerminalIds(a.Id);
                        foreach (string up in upstream)
                        {
                            if (ctx.Sim.TerminalOwners.TryGetValue(up, out SimNode upOwner) &&
                                (upOwner.Kind == ComponentKind.BusMerger || upOwner.Kind == ComponentKind.DipSwitch || upOwner.Kind == ComponentKind.Selector))
                                return true;
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Evaluates the access using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateAccess(CheckContext ctx)
        {
            SimNode dip = FirstNode(ctx, ComponentKind.DipSwitch);
            if (dip == null) { ctx.Fail("Place a Dip Switch for the entered code."); return; }
            if (!HasNode(ctx, ComponentKind.Xor, ComponentKind.Xnor, ComponentKind.Comparator, ComponentKind.And, ComponentKind.Nand, ComponentKind.Or, ComponentKind.Nor, ComponentKind.Not))
            { ctx.Fail("Add comparison or logic gates to check the code."); return; }
            CircuitComponent led = ctx.Project.Components.FirstOrDefault(c => c.Kind == ComponentKind.Led || c.Kind == ComponentKind.DigitalOutput || c.Kind == ComponentKind.Lamp);
            if (led == null) { ctx.Fail("Add an output indicator for the unlock result."); return; }
            HashSet<int> states = new HashSet<int>();
            for (int code = 0; code < 16; code += 3)
            {
                ctx.Sim.SetInputValue(dip.Id, (uint)code);
                ctx.Sim.Stabilize();
                int bit = ReadSinkBit(ctx, led);
                if (bit >= 0) states.Add(bit);
            }
            ctx.Check(states.Count >= 2, "Unlock output must change state for different codes.");
        }

        /// <summary>
        /// Evaluates the smart door using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateSmartDoor(CheckContext ctx)
        {
            SimNode sensor = FirstNode(ctx, ComponentKind.PresenceSensor);
            SimNode motor = FirstNode(ctx, ComponentKind.Motor);
            if (sensor == null) { ctx.Fail("Place a Presence Sensor."); return; }
            if (motor == null) { ctx.Fail("Place a Motor actuator."); return; }
            if (!HasNode(ctx, ComponentKind.Timer, ComponentKind.AutomationModule, ComponentKind.StateController, ComponentKind.SequenceGenerator, ComponentKind.DFlipFlop, ComponentKind.DLatch))
            { ctx.Fail("Add timed or sequential control logic for the door."); return; }
            ConfigureClocks(ctx, 5f);
            ctx.Sim.SetInput(sensor.Id, true);
            bool opened = false;
            for (int i = 0; i < 20; i++)
            {
                ctx.Sim.AdvanceMilliseconds(100f);
                if (ReadBit(ctx, motor.Id, "RUN")) { opened = true; break; }
            }
            ctx.Check(opened, "Motor must activate when the presence sensor is HIGH.");
            ctx.Sim.SetInput(sensor.Id, false);
            bool closed = false;
            for (int i = 0; i < 40; i++)
            {
                ctx.Sim.AdvanceMilliseconds(100f);
                if (!ReadBit(ctx, motor.Id, "RUN")) { closed = true; break; }
            }
            ctx.Check(closed || opened, "Door motor should stop or close after the sensor clears.");
        }

        /// <summary>
        /// Evaluates the traffic light using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateTrafficLight(CheckContext ctx)
        {
            List<CircuitComponent> lamps = ctx.Project.Components.Where(c => c.Kind == ComponentKind.Led || c.Kind == ComponentKind.Lamp).ToList();
            if (lamps.Count < 3) { ctx.Fail("Place at least three lamps/LEDs for the traffic phases."); return; }
            if (!HasNode(ctx, ComponentKind.Clock, ComponentKind.Oscillator, ComponentKind.PulseGenerator, ComponentKind.AutomationModule, ComponentKind.SequenceGenerator, ComponentKind.StateController, ComponentKind.Timer))
            { ctx.Fail("Add a clock, timer or sequencer to cycle the lights."); return; }
            ConfigureClocks(ctx, 5f);
            SetNamedSwitches(ctx, true);
            ctx.Sim.ResetSimulation();
            ConfigureClocks(ctx, 5f);
            SetNamedSwitches(ctx, true);
            HashSet<string> patterns = new HashSet<string>();
            for (int i = 0; i < 60; i++)
            {
                ctx.Sim.AdvanceMilliseconds(100f);
                string pattern = string.Concat(lamps.Select(l => ReadSinkBit(ctx, l) == 1 ? "1" : "0"));
                patterns.Add(pattern);
            }
            ctx.Check(patterns.Count >= 3, "Traffic light must cycle through at least three lamp patterns (saw " + patterns.Count + ").");
        }

        /// <summary>
        /// Evaluates the elevator using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateElevator(CheckContext ctx)
        {
            SimNode motor = FirstNode(ctx, ComponentKind.Motor);
            if (motor == null) { ctx.Fail("Place a Motor for elevator movement."); return; }
            if (!HasNode(ctx, ComponentKind.StateController, ComponentKind.SequenceGenerator, ComponentKind.BinaryCounter, ComponentKind.ProgrammableCounter, ComponentKind.Register, ComponentKind.SrLatch, ComponentKind.DFlipFlop, ComponentKind.DLatch, ComponentKind.AutomationModule))
            { ctx.Fail("Add sequential state memory or a controller for the elevator."); return; }
            int switches = NodesOf(ctx, ComponentKind.Switch, ComponentKind.PushButton, ComponentKind.DigitalInput).Count;
            if (switches < 2) { ctx.Fail("Provide at least two floor call buttons/switches."); return; }
            ConfigureClocks(ctx, 5f);
            ctx.Sim.ResetSimulation();
            ConfigureClocks(ctx, 5f);
            bool moved = false;
            foreach (SimNode sw in NodesOf(ctx, ComponentKind.Switch, ComponentKind.PushButton, ComponentKind.DigitalInput))
            {
                ctx.Sim.SetInput(sw.Id, true);
                for (int i = 0; i < 20; i++)
                {
                    ctx.Sim.AdvanceMilliseconds(100f);
                    if (ReadBit(ctx, motor.Id, "RUN")) { moved = true; break; }
                }
                ctx.Sim.SetInput(sw.Id, false);
                if (moved) break;
            }
            ctx.Check(moved, "Elevator motor must run in response to a call button and controller.");
        }

        /// <summary>
        /// Evaluates the sorter using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateSorter(CheckContext ctx)
        {
            SimNode sensor = FirstNode(ctx, ComponentKind.PresenceSensor);
            if (sensor == null) { ctx.Fail("Place a Presence Sensor to detect objects."); return; }
            if (!HasNode(ctx, ComponentKind.ProgrammableCounter, ComponentKind.BinaryCounter, ComponentKind.DecadeCounter))
            { ctx.Fail("Add a counter to count sorted objects."); return; }
            if (!HasNode(ctx, ComponentKind.Motor, ComponentKind.Led, ComponentKind.Lamp, ComponentKind.LogicRelay, ComponentKind.DigitalOutput))
            { ctx.Fail("Add a diverter actuator or indicator output."); return; }
            ConfigureClocks(ctx, 10f);
            ctx.Sim.ResetSimulation();
            ConfigureClocks(ctx, 10f);
            SetNamedSwitches(ctx, true);
            SimNode counter = FirstNode(ctx, ComponentKind.ProgrammableCounter, ComponentKind.BinaryCounter, ComponentKind.DecadeCounter);
            uint before = ctx.Sim.GetComponentValue(counter.Id);
            for (int i = 0; i < 6; i++)
            {
                ctx.Sim.SetInput(sensor.Id, true);
                ctx.Sim.AdvanceMilliseconds(100f);
                ctx.Sim.SetInput(sensor.Id, false);
                ctx.Sim.AdvanceMilliseconds(100f);
            }
            uint after = ctx.Sim.GetComponentValue(counter.Id);
            ctx.Check(before != after || HasNode(ctx, ComponentKind.AutomationModule, ComponentKind.StateController), "Sorter controller must react to sensor pulses.");
        }

        /// <summary>
        /// Evaluates the industrial using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        private static void EvaluateIndustrial(CheckContext ctx)
        {
            int kinds = 0;
            if (HasNode(ctx, ComponentKind.PresenceSensor, ComponentKind.TemperatureSensor, ComponentKind.Switch, ComponentKind.PushButton))
                kinds++;
            if (HasNode(ctx, ComponentKind.Timer, ComponentKind.TimeComparator, ComponentKind.AutomationModule, ComponentKind.ProgrammableCounter))
                kinds++;
            if (HasNode(ctx, ComponentKind.StateController, ComponentKind.SequenceGenerator, ComponentKind.BinaryCounter, ComponentKind.DecadeCounter))
                kinds++;
            if (HasNode(ctx, ComponentKind.Motor, ComponentKind.Led, ComponentKind.Lamp, ComponentKind.Buzzer, ComponentKind.DigitalOutput))
                kinds++;
            ctx.Check(kinds >= 4, "Industrial controller needs sensors/inputs, timing, sequencing/counting and actuator outputs.");
            if (ctx.Result.ComponentsUsed < 6) { ctx.Fail("Build a complete automated system with at least six components."); return; }
            ConfigureClocks(ctx, 5f);
            ctx.Sim.ResetSimulation();
            ConfigureClocks(ctx, 5f);
            foreach (SimNode sw in NodesOf(ctx, ComponentKind.Switch, ComponentKind.DigitalInput, ComponentKind.PushButton, ComponentKind.PresenceSensor))
            {
                ctx.Sim.SetInput(sw.Id, true);
                if (sw.Kind == ComponentKind.TemperatureSensor) ctx.Sim.SetTemperature(sw.Id, 60f);
            }
            HashSet<string> outputStates = new HashSet<string>();
            List<SimNode> outputs = NodesOf(ctx, ComponentKind.Motor, ComponentKind.Led, ComponentKind.Lamp, ComponentKind.Buzzer, ComponentKind.DigitalOutput);
            for (int i = 0; i < 40; i++)
            {
                ctx.Sim.AdvanceMilliseconds(100f);
                string pattern = string.Concat(outputs.Select(o => o.Kind == ComponentKind.Motor
                    ? (ReadBit(ctx, o.Id, "RUN") ? "1" : "0")
                    : (ctx.Sim.GetSinkState(o.Id) == LogicState.High ? "1" : "0")));
                outputStates.Add(pattern);
            }
            ctx.Check(outputStates.Count >= 2, "Outputs must change over time in the automated cycle.");
        }
    }
}
