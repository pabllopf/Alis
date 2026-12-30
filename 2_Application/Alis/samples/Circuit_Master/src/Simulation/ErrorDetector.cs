// --------------------------------------------------------------------------
//  File:ErrorDetector.cs
//  Alis: CIRCUIT MASTER - topology validation, floating signals, conflicts and cycle diagnostics
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The error detector class
    /// </summary>
    public static class ErrorDetector
    {
        /// <summary>
        /// Diagnoses the project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="simulation">The simulation</param>
        /// <returns>The list</returns>
        public static List<CircuitDiagnostic> Diagnose(CircuitProject project, CircuitSimulation simulation)
        {
            List<CircuitDiagnostic> list = new List<CircuitDiagnostic>();
            if (project == null) return list;
            if (simulation == null) simulation = new CircuitSimulation(project);
            else if (!ReferenceEquals(simulation.Project, project)) simulation.Rebuild(project);

            ValidateProjectStructure(project, list);

            foreach (SimNode node in simulation.NodeList)
            {
                ValidateNodeConfig(node, list);
            }

            // Floating inputs and unknown signals.
            foreach (SimNode node in simulation.NodeList)
            {
                bool allInputsFloating = node.Inputs.Count > 0;
                for (int i = 0; i < node.Inputs.Count; i++)
                {
                    SimTerminal term = node.Inputs[i];
                    LogicSignal signal = simulation.ResolveTerminal(term);
                    if (signal.State == LogicState.HighZ)
                    {
                        list.Add(new CircuitDiagnostic
                        {
                            Severity = DiagnosticSeverity.Warning, Code = "FLOATING_INPUT",
                            Message = "Floating input: " + node.Source.Label + "." + term.Name + " is not driven.",
                            ComponentId = node.Id, TerminalId = term.Id
                        });
                    }
                    else
                    {
                        allInputsFloating = false;
                        if (signal.State == LogicState.Unknown && !simulation.NetConflicts.ContainsKey(term.NetId))
                        {
                            list.Add(new CircuitDiagnostic
                            {
                                Severity = DiagnosticSeverity.Warning, Code = "UNKNOWN_SIGNAL",
                                Message = "Unknown signal at " + node.Source.Label + "." + term.Name + ".",
                                ComponentId = node.Id, TerminalId = term.Id
                            });
                        }
                    }
                }
                if (allInputsFloating && node.Inputs.Count > 0)
                {
                    list.Add(new CircuitDiagnostic
                    {
                        Severity = DiagnosticSeverity.Info, Code = "UNPOWERED",
                        Message = node.Source.Label + " has no powered inputs.",
                        ComponentId = node.Id
                    });
                }

                // Floating clocks on sequential components.
                SimTerminal clk = node.Terminal("CLK");
                if (clk != null)
                {
                    LogicSignal clkSignal = simulation.ResolveTerminal(clk);
                    if (clkSignal.State == LogicState.HighZ)
                    {
                        list.Add(new CircuitDiagnostic
                        {
                            Severity = DiagnosticSeverity.Warning, Code = "CLOCK_FLOATING",
                            Message = "Clock input is floating on " + node.Source.Label + ".",
                            ComponentId = node.Id, TerminalId = clk.Id
                        });
                    }
                }

                // Unconnected outputs and components without output connections.
                for (int i = 0; i < node.Outputs.Count; i++)
                {
                    SimTerminal output = node.Outputs[i];
                    if (!simulation.IsTerminalConnected(output.Id))
                    {
                        list.Add(new CircuitDiagnostic
                        {
                            Severity = DiagnosticSeverity.Info, Code = "OUTPUT_UNCONNECTED",
                            Message = "Output " + node.Source.Label + "." + output.Name + " is not connected.",
                            ComponentId = node.Id, TerminalId = output.Id
                        });
                    }
                }
                if (node.Outputs.Count > 0 && !simulation.HasAnyOutputConnected(node.Id))
                {
                    list.Add(new CircuitDiagnostic
                    {
                        Severity = DiagnosticSeverity.Warning, Code = "NO_OUTPUT_PATH",
                        Message = node.Source.Label + " has no connected outputs.",
                        ComponentId = node.Id
                    });
                }
            }

            // Output conflicts.
            foreach (KeyValuePair<int, List<string>> pair in simulation.NetConflicts)
            {
                string first = pair.Value.Count > 0 ? pair.Value[0] : string.Empty;
                string compId = CircuitGraph.TerminalComponentId(first);
                list.Add(new CircuitDiagnostic
                {
                    Severity = DiagnosticSeverity.Error, Code = "OUTPUT_CONFLICT",
                    Message = "Output conflict: multiple drivers on the same net (" + string.Join(", ", pair.Value) + ").",
                    ComponentId = compId, TerminalId = first
                });
            }

            // Runtime oscillations.
            foreach (string compId in simulation.GetOscillatingComponents())
            {
                list.Add(new CircuitDiagnostic
                {
                    Severity = DiagnosticSeverity.Error, Code = "OSCILLATION",
                    Message = "Oscillation detected near component " + compId + ".",
                    ComponentId = compId
                });
            }

            // Combinational cycles.
            foreach (List<string> cycle in FindCombinationalCycles(simulation))
            {
                list.Add(new CircuitDiagnostic
                {
                    Severity = DiagnosticSeverity.Error, Code = "COMBINATIONAL_LOOP",
                    Message = "Combinational loop detected: " + string.Join(" -> ", cycle),
                    ComponentId = cycle.Count > 0 ? cycle[0] : string.Empty
                });
            }

            list.Sort((a, b) =>
            {
                int sev = b.Severity.CompareTo(a.Severity);
                if (sev != 0) return sev;
                return string.Compare(a.Code, b.Code, StringComparison.Ordinal);
            });
            return list;
        }

        /// <summary>
        /// Validates the project structure using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="list">The list</param>
        private static void ValidateProjectStructure(CircuitProject project, List<CircuitDiagnostic> list)
        {
            foreach (CircuitWire wire in project.Wires)
            {
                if (!project.TryFindTerminal(wire.FromTerminalId, out CircuitComponent ca, out TerminalDefinition ta) ||
                    !project.TryFindTerminal(wire.ToTerminalId, out CircuitComponent cb, out TerminalDefinition tb))
                {
                    list.Add(new CircuitDiagnostic
                    {
                        Severity = DiagnosticSeverity.Error, Code = "INVALID_WIRE",
                        Message = "Wire " + wire.Id + " references a missing terminal.", WireId = wire.Id
                    });
                }
                else if (ta.Width != tb.Width)
                {
                    list.Add(new CircuitDiagnostic
                    {
                        Severity = DiagnosticSeverity.Error, Code = "WIDTH_MISMATCH",
                        Message = "Wire " + wire.Id + " connects mismatched signal widths.", WireId = wire.Id,
                        ComponentId = ca.Id, TerminalId = ta.Id
                    });
                }
                else if (ta.Direction == tb.Direction)
                {
                    list.Add(new CircuitDiagnostic
                    {
                        Severity = DiagnosticSeverity.Error, Code = "INVALID_DIRECTION",
                        Message = "Wire " + wire.Id + " connects two " + ta.Direction.ToString().ToLowerInvariant() + " terminals.",
                        WireId = wire.Id, ComponentId = ca.Id, TerminalId = ta.Id
                    });
                }
            }
            foreach (CircuitComponent component in project.Components)
            {
                if (component.Kind == ComponentKind.CustomSubcircuit && project.FindSubcircuit(component.GetProperty("SubcircuitId")) == null)
                {
                    list.Add(new CircuitDiagnostic
                    {
                        Severity = DiagnosticSeverity.Error, Code = "MISSING_SUBCIRCUIT",
                        Message = "Custom component " + component.Label + " has no subcircuit definition.",
                        ComponentId = component.Id
                    });
                }
            }
        }

        /// <summary>
        /// Validates the node config using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="list">The list</param>
        private static void ValidateNodeConfig(SimNode node, List<CircuitDiagnostic> list)
        {
            void Err(string code, string message)
            {
                list.Add(new CircuitDiagnostic
                {
                    Severity = DiagnosticSeverity.Error, Code = code, Message = message, ComponentId = node.Id
                });
            }
            int delay = node.GetInt("DelayTicks", 0);
            if (delay < 0 || delay > 32) Err("CONFIG_DELAY", node.Source.Label + ": propagation delay must be between 0 and 32 ticks.");
            switch (node.Kind)
            {
                case ComponentKind.And:
                case ComponentKind.Or:
                case ComponentKind.Nand:
                case ComponentKind.Nor:
                case ComponentKind.Xor:
                case ComponentKind.Xnor:
                {
                    int inputs = node.GetInt("Inputs", 2);
                    if (inputs < 2 || inputs > 8) Err("CONFIG_INPUTS", node.Source.Label + ": input count must be between 2 and 8.");
                    break;
                }
                case ComponentKind.Mux:
                case ComponentKind.Demux:
                case ComponentKind.Decoder:
                {
                    int bits = node.GetInt("SelectBits", 2);
                    if (bits < 1 || bits > 3) Err("CONFIG_SELECT", node.Source.Label + ": select bits must be between 1 and 3.");
                    break;
                }
                case ComponentKind.DipSwitch:
                {
                    int bits = node.GetInt("Bits", 4);
                    if (bits < 1 || bits > 16) Err("CONFIG_WIDTH", node.Source.Label + ": bit count must be between 1 and 16.");
                    break;
                }
                case ComponentKind.Register:
                case ComponentKind.BinaryCounter:
                case ComponentKind.ShiftRegister:
                case ComponentKind.Adder:
                case ComponentKind.Subtractor:
                case ComponentKind.Alu:
                case ComponentKind.BusCustom:
                case ComponentKind.BusSplitter:
                case ComponentKind.BusMerger:
                {
                    int w = node.GetInt("Width", 4);
                    if (w < 1 || w > 16) Err("CONFIG_WIDTH", node.Source.Label + ": bus width must be between 1 and 16.");
                    break;
                }
                case ComponentKind.Clock:
                case ComponentKind.Oscillator:
                case ComponentKind.PulseGenerator:
                case ComponentKind.SignalGenerator:
                {
                    float freq = node.GetFloat("Frequency", 1f);
                    float duty = node.GetFloat("Duty", 0.5f);
                    if (freq <= 0f || freq > 1000f) Err("CONFIG_FREQUENCY", node.Source.Label + ": frequency must be between 0.01 and 1000 Hz.");
                    if (duty <= 0f || duty >= 1f) Err("CONFIG_DUTY", node.Source.Label + ": duty cycle must be between 0 and 1.");
                    break;
                }
                case ComponentKind.Timer:
                case ComponentKind.TimeComparator:
                    if (node.GetFloat("DurationMs", 1000f) <= 0f) Err("CONFIG_TIMER", node.Source.Label + ": duration must be positive.");
                    break;
                case ComponentKind.AutomationModule:
                    if (node.GetFloat("StepMs", 500f) <= 0f) Err("CONFIG_TIMER", node.Source.Label + ": step duration must be positive.");
                    break;
                case ComponentKind.ProgrammableCounter:
                    if (node.GetInt("Target", 3) <= 0) Err("CONFIG_TARGET", node.Source.Label + ": target count must be positive.");
                    break;
                case ComponentKind.SequenceGenerator:
                {
                    int steps = node.GetInt("Steps", 4);
                    if (steps < 2 || steps > 8) Err("CONFIG_STEPS", node.Source.Label + ": sequence steps must be between 2 and 8.");
                    break;
                }
                case ComponentKind.Ram:
                case ComponentKind.Rom:
                {
                    int ab = node.GetInt("AddrBits", 3);
                    if (ab < 1 || ab > 8) Err("CONFIG_ADDRESS", node.Source.Label + ": address bits must be between 1 and 8.");
                    break;
                }
            }
        }

        /// <summary>
        /// Breakses the combinational loop using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <returns>The bool</returns>
        private static bool BreaksCombinationalLoop(SimNode node)
        {
            return CircuitSimulation.IsSequentialEdgeKind(node.Kind) || CircuitSimulation.IsTimeOnlyKind(node.Kind) ||
                   node.Kind == ComponentKind.SrLatch || node.Kind == ComponentKind.DLatch || node.Kind == ComponentKind.MemoryBit ||
                   node.Kind == ComponentKind.Switch || node.Kind == ComponentKind.PushButton || node.Kind == ComponentKind.DipSwitch ||
                   node.Kind == ComponentKind.Selector || node.Kind == ComponentKind.DigitalInput || node.Kind == ComponentKind.PresenceSensor ||
                   node.Kind == ComponentKind.TemperatureSensor;
        }

        /// <summary>
        /// Finds the combinational cycles using the specified simulation
        /// </summary>
        /// <param name="simulation">The simulation</param>
        /// <returns>The cycles</returns>
        internal static List<List<string>> FindCombinationalCycles(CircuitSimulation simulation)
        {
            List<List<string>> cycles = new List<List<string>>();
            Dictionary<string, List<string>> adj = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (SimNode node in simulation.NodeList)
            {
                if (BreaksCombinationalLoop(node)) continue;
                adj[node.Id] = new List<string>();
                foreach (SimTerminal input in node.Inputs)
                {
                    List<SimTerminal> net = simulation.Nets[input.NetId];
                    foreach (SimTerminal peer in net)
                    {
                        if (peer.Direction != TerminalDirection.Output) continue;
                        if (!simulation.TerminalOwners.TryGetValue(peer.Id, out SimNode driver)) continue;
                        if (driver.Id == node.Id || BreaksCombinationalLoop(driver)) continue;
                        if (!adj[node.Id].Contains(driver.Id)) adj[node.Id].Add(driver.Id);
                    }
                }
            }
            Dictionary<string, int> color = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            List<string> stack = new List<string>();
            HashSet<string> seenCycles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Dfs(string id)
            {
                color[id] = 1;
                stack.Add(id);
                List<string> neighbours = adj[id];
                foreach (string next in neighbours)
                {
                    if (!adj.ContainsKey(next)) continue;
                    if (!color.TryGetValue(next, out int c)) c = 0;
                    if (c == 0) Dfs(next);
                    else if (c == 1)
                    {
                        int start = stack.IndexOf(next);
                        if (start >= 0)
                        {
                            List<string> cycle = stack.GetRange(start, stack.Count - start);
                            string key = string.Join(">", cycle);
                            if (seenCycles.Add(key)) cycles.Add(cycle);
                        }
                    }
                }
                stack.RemoveAt(stack.Count - 1);
                color[id] = 2;
            }
            foreach (string id in new List<string>(adj.Keys))
            {
                if (!color.TryGetValue(id, out int c) || c == 0) Dfs(id);
            }
            return cycles;
        }
    }
}
