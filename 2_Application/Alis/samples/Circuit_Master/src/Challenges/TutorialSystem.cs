// --------------------------------------------------------------------------
//  File:TutorialSystem.cs
//  Alis: CIRCUIT MASTER - interactive guided tutorials with circuit checks
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The tutorial step class
    /// </summary>
    public sealed class TutorialStep
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Title = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Instruction = string.Empty;
    }

    /// <summary>
    /// The tutorial definition class
    /// </summary>
    public sealed class TutorialDefinition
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
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The tutorial step
        /// </summary>
        public List<TutorialStep> Steps = new List<TutorialStep>();
    }

    /// <summary>
    /// The tutorial system class
    /// </summary>
    public static class TutorialSystem
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly List<TutorialDefinition> Tutorials = Build();
        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<TutorialDefinition> All => Tutorials;

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The tutorial definition</returns>
        public static TutorialDefinition Get(string id)
        {
            for (int i = 0; i < Tutorials.Count; i++) if (Tutorials[i].Id == id) return Tutorials[i];
            return null;
        }

        /// <summary>
        /// Steps the title
        /// </summary>
        /// <param name="title">The title</param>
        /// <param name="instruction">The instruction</param>
        /// <returns>The tutorial step</returns>
        private static TutorialStep Step(string title, string instruction)
        {
            return new TutorialStep { Title = title, Instruction = instruction };
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>A list of tutorial definition</returns>
        private static List<TutorialDefinition> Build()
        {
            return new List<TutorialDefinition>
            {
                new TutorialDefinition
                {
                    Id = "and_tutorial", Title = "AND Gate Lab",
                    Description = "Build and test your first complete logic circuit step by step.",
                    Steps = new List<TutorialStep>
                    {
                        Step("Place the input switches", "Choose Inputs in the library and place two Switches (A and B) on the grid."),
                        Step("Place the AND gate", "Place an AND Gate from Logic Gates."),
                        Step("Place the LED", "Place an LED from Outputs."),
                        Step("Wire inputs to the AND gate", "Use the Wire tool (or drag from a terminal) to connect Switch A to AND input A and Switch B to AND input B."),
                        Step("Wire AND output to the LED", "Connect the AND output Y to LED input A."),
                        Step("Test HIGH + HIGH", "Click the two switches during simulation so both are HIGH. The LED must light."),
                        Step("Test an OFF input", "Click one switch LOW. The LED must turn OFF and the tutorial completes.")
                    }
                },
                new TutorialDefinition
                {
                    Id = "xor_tutorial", Title = "XOR Gate Lab",
                    Description = "Build an exclusive-OR circuit and verify that different inputs turn the LED ON.",
                    Steps = new List<TutorialStep>
                    {
                        Step("Place two switches", "Place two Switches in the workbench."),
                        Step("Place the XOR gate", "Place an XOR Gate from Logic Gates."),
                        Step("Place the LED", "Place an LED from Outputs."),
                        Step("Connect the inputs", "Wire both switches to the XOR inputs A and B."),
                        Step("Connect the output", "Wire XOR output Y to LED input A."),
                        Step("Different inputs -> ON", "Set exactly one switch HIGH; the LED should be ON."),
                        Step("Equal inputs -> OFF", "Set both switches HIGH; the LED should turn OFF and complete the tutorial.")
                    }
                },
                new TutorialDefinition
                {
                    Id = "counter_tutorial", Title = "Clock & Counter Lab",
                    Description = "Drive a binary counter with a clock and observe bus signals split into bits.",
                    Steps = new List<TutorialStep>
                    {
                        Step("Place a clock", "Place a Clock from Inputs & Clocks."),
                        Step("Place a counter", "Place a Binary Counter (Width 4) from Sequential."),
                        Step("Place a bus splitter", "Place a Bus Splitter (Width 4) from Buses to inspect the counter bus."),
                        Step("Place four LEDs", "Place four LEDs as Q0..Q3 indicators."),
                        Step("Clock and enable", "Wire Clock Q to Counter CLK, and add two Switches: one labelled EN set HIGH wired to EN, one labelled RST set LOW wired to RST."),
                        Step("Wire the data bus", "Connect Counter Q bus to Bus Splitter D."),
                        Step("Wire the bit outputs", "Connect Splitter B0..B3 to the four LEDs."),
                        Step("Run the simulation", "Click RUN or STEP and watch the counter value advance. The tutorial completes once the count changes.")
                    }
                }
            };
        }

        /// <summary>
        /// Checks the step using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="def">The def</param>
        /// <param name="stepIndex">The step index</param>
        /// <returns>The bool</returns>
        public static bool CheckStep(CircuitMasterGame game, TutorialDefinition def, int stepIndex)
        {
            if (game == null || def == null || game.Project == null || game.Simulation == null) return false;
            CircuitProject p = game.Project;
            CircuitSimulation sim = game.Simulation;
            List<CircuitComponent> switches = p.Components.Where(c => c.Kind == ComponentKind.Switch || c.Kind == ComponentKind.DigitalInput).ToList();
            List<CircuitComponent> leds = p.Components.Where(c => c.Kind == ComponentKind.Led || c.Kind == ComponentKind.Lamp).ToList();
            switch (def.Id)
            {
                case "and_tutorial":
                {
                    CircuitComponent gate = p.Components.FirstOrDefault(c => c.Kind == ComponentKind.And);
                    CircuitComponent led = leds.FirstOrDefault();
                    switch (stepIndex)
                    {
                        case 0: return switches.Count >= 2;
                        case 1: return gate != null;
                        case 2: return led != null;
                        case 3: return gate != null && switches.Count >= 2 && InputDrivenBySource(p, sim, gate.Id, "A") && InputDrivenBySource(p, sim, gate.Id, "B");
                        case 4: return gate != null && led != null && IsWireBetween(p, gate.Id, "Y", led.Id, "A");
                        case 5: return gate != null && led != null && switches.Count >= 2 && switches.Count(sw => sw.GetBool("Value")) >= 2 &&
                                        sim.GetSinkState(led.Id) == LogicState.High;
                        case 6: return gate != null && led != null && switches.Count >= 2 && switches.Any(sw => !sw.GetBool("Value")) &&
                                        sim.GetSinkState(led.Id) == LogicState.Low;
                    }
                    return false;
                }
                case "xor_tutorial":
                {
                    CircuitComponent gate = p.Components.FirstOrDefault(c => c.Kind == ComponentKind.Xor);
                    CircuitComponent led = leds.FirstOrDefault();
                    switch (stepIndex)
                    {
                        case 0: return switches.Count >= 2;
                        case 1: return gate != null;
                        case 2: return led != null;
                        case 3: return gate != null && switches.Count >= 2 && InputDrivenBySource(p, sim, gate.Id, "A") && InputDrivenBySource(p, sim, gate.Id, "B");
                        case 4: return gate != null && led != null && IsWireBetween(p, gate.Id, "Y", led.Id, "A");
                        case 5: return gate != null && led != null && switches.Count >= 2 &&
                                        switches.Count(sw => sw.GetBool("Value")) == 1 && sim.GetSinkState(led.Id) == LogicState.High;
                        case 6: return gate != null && led != null && switches.Count >= 2 &&
                                        switches.Count(sw => sw.GetBool("Value")) == 2 && sim.GetSinkState(led.Id) == LogicState.Low;
                    }
                    return false;
                }
                case "counter_tutorial":
                {
                    CircuitComponent clock = p.Components.FirstOrDefault(c => c.Kind == ComponentKind.Clock);
                    CircuitComponent counter = p.Components.FirstOrDefault(c => c.Kind == ComponentKind.BinaryCounter);
                    CircuitComponent splitter = p.Components.FirstOrDefault(c => c.Kind == ComponentKind.BusSplitter);
                    switch (stepIndex)
                    {
                        case 0: return clock != null;
                        case 1: return counter != null;
                        case 2: return splitter != null;
                        case 3: return leds.Count >= 4;
                        case 4:
                            if (clock == null || counter == null) return false;
                            bool clockOk = IsWireBetween(p, clock.Id, "Q", counter.Id, "CLK");
                            bool enOk = InputDrivenBySource(p, sim, counter.Id, "EN") && IsInputHigh(sim, counter.Id, "EN");
                            bool rstOk = InputDrivenBySource(p, sim, counter.Id, "RST") && IsInputHigh(sim, counter.Id, "RST") == false;
                            return clockOk && enOk && rstOk;
                        case 5: return counter != null && splitter != null && IsWireBetween(p, counter.Id, "Q", splitter.Id, "D");
                        case 6:
                            if (splitter == null || leds.Count < 4) return false;
                            return IsWireBetween(p, splitter.Id, "B0", leds[0].Id, "A") &&
                                   IsWireBetween(p, splitter.Id, "B1", leds[1].Id, "A") &&
                                   IsWireBetween(p, splitter.Id, "B2", leds[2].Id, "A") &&
                                   IsWireBetween(p, splitter.Id, "B3", leds[3].Id, "A");
                        case 7:
                            return counter != null && sim.TickCount > 0 && sim.GetComponentValue(counter.Id) > 0u;
                    }
                    return false;
                }
            }
            return false;
        }

        /// <summary>
        /// Ises the wire between using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="compA">The comp</param>
        /// <param name="pinA">The pin</param>
        /// <param name="compB">The comp</param>
        /// <param name="pinB">The pin</param>
        /// <returns>The bool</returns>
        private static bool IsWireBetween(CircuitProject p, string compA, string pinA, string compB, string pinB)
        {
            string a = compA + "." + pinA;
            string b = compB + "." + pinB;
            foreach (CircuitWire w in p.Wires)
            {
                if ((string.Equals(w.FromTerminalId, a, StringComparison.OrdinalIgnoreCase) && string.Equals(w.ToTerminalId, b, StringComparison.OrdinalIgnoreCase)) ||
                    (string.Equals(w.FromTerminalId, b, StringComparison.OrdinalIgnoreCase) && string.Equals(w.ToTerminalId, a, StringComparison.OrdinalIgnoreCase))) return true;
            }
            return false;
        }

        /// <summary>
        /// Inputs the driven by source using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="sim">The sim</param>
        /// <param name="compId">The comp id</param>
        /// <param name="pin">The pin</param>
        /// <returns>The bool</returns>
        private static bool InputDrivenBySource(CircuitProject p, CircuitSimulation sim, string compId, string pin)
        {
            string termId = compId + "." + pin;
            if (!sim.TerminalMap.ContainsKey(termId)) return false;
            List<string> ids = sim.GetNetTerminalIds(termId);
            foreach (string id in ids)
            {
                string cid = CircuitGraph.TerminalComponentId(id);
                if (cid == compId) continue;
                CircuitComponent c = p.FindComponent(cid);
                if (c != null && (c.Kind == ComponentKind.Switch || c.Kind == ComponentKind.DigitalInput || c.Kind == ComponentKind.DipSwitch ||
                                  c.Kind == ComponentKind.Selector || c.Kind == ComponentKind.PresenceSensor || c.Kind == ComponentKind.Clock || c.Kind == ComponentKind.SignalGenerator))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Ises the input high using the specified sim
        /// </summary>
        /// <param name="sim">The sim</param>
        /// <param name="compId">The comp id</param>
        /// <param name="pin">The pin</param>
        /// <returns>The bool</returns>
        private static bool IsInputHigh(CircuitSimulation sim, string compId, string pin)
        {
            int? bit = SignalMath.AsBit(sim.GetTerminalSignal(compId + "." + pin));
            return bit.HasValue && bit.Value == 1;
        }
    }
}
