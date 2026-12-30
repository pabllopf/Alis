// --------------------------------------------------------------------------
//  File:SimulationEngine.cs
//  Alis: CIRCUIT MASTER - event-driven digital simulation, netlist, buses and hierarchy
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The pending output update class
    /// </summary>
    public sealed class PendingOutputUpdate
    {
        /// <summary>
        /// The due tick
        /// </summary>
        public int DueTick;
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        public Dictionary<string, LogicSignal> Outputs = new Dictionary<string, LogicSignal>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The circuit simulation class
    /// </summary>
    public sealed class CircuitSimulation
    {
        /// <summary>
        /// The history capacity
        /// </summary>
        public const int HistoryCapacity = 240;
        /// <summary>
        /// Gets or sets the value of the settings
        /// </summary>
        public SimulationSettings Settings { get; set; } = new SimulationSettings();
        /// <summary>
        /// Gets or sets the value of the project
        /// </summary>
        public CircuitProject Project { get; private set; }
        /// <summary>
        /// Gets or sets the value of the sim time ms
        /// </summary>
        public float SimTimeMs { get; private set; }
        /// <summary>
        /// Gets or sets the value of the tick count
        /// </summary>
        public long TickCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last tick evaluations
        /// </summary>
        public int LastTickEvaluations { get; private set; }
        /// <summary>
        /// Gets or sets the value of the had oscillation
        /// </summary>
        public bool HadOscillation { get; private set; }
        /// <summary>
        /// Gets the value of the net conflict count
        /// </summary>
        public int NetConflictCount => _netConflicts.Count;

        /// <summary>
        /// The sim node
        /// </summary>
        internal List<SimNode> NodeList = new List<SimNode>();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        internal Dictionary<string, SimNode> Nodes = new Dictionary<string, SimNode>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        internal Dictionary<string, SimTerminal> TerminalMap = new Dictionary<string, SimTerminal>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        internal Dictionary<string, SimNode> TerminalOwners = new Dictionary<string, SimNode>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The sim terminal
        /// </summary>
        internal List<List<SimTerminal>> Nets = new List<List<SimTerminal>>();
        /// <summary>
        /// The sim node
        /// </summary>
        internal List<SimNode> SequentialNodeList = new List<SimNode>();
        /// <summary>
        /// The sim node
        /// </summary>
        internal List<SimNode> TimeNodeList = new List<SimNode>();
        /// <summary>
        /// The sim node
        /// </summary>
        internal List<SimNode> CombinationalNodeList = new List<SimNode>();
        /// <summary>
        /// Gets the value of the net conflicts
        /// </summary>
        internal Dictionary<int, List<string>> NetConflicts => _netConflicts;

        /// <summary>
        /// The sim node
        /// </summary>
        private readonly Queue<SimNode> _queue = new Queue<SimNode>();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly HashSet<string> _queuedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, PendingOutputUpdate> _pending = new Dictionary<string, PendingOutputUpdate>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly HashSet<string> _oscillating = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The list
        /// </summary>
        private readonly Dictionary<int, List<string>> _netConflicts = new Dictionary<int, List<string>>();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Queue<int>> _history = new Dictionary<string, Queue<int>>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The realtime accumulator
        /// </summary>
        private float _realtimeAccumulator;
        /// <summary>
        /// The initializing
        /// </summary>
        private bool _initializing;
        /// <summary>
        /// The evaluation total
        /// </summary>
        private int _evaluationTotal;

        /// <summary>
        /// Initializes a new instance of the <see cref="CircuitSimulation"/> class
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="settings">The settings</param>
        public CircuitSimulation(CircuitProject project = null, SimulationSettings settings = null)
        {
            if (settings != null) Settings = settings;
            if (project != null) Rebuild(project);
        }

        /// <summary>
        /// Sets the project using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        public void SetProject(CircuitProject project)
        {
            Rebuild(project);
        }

        /// <summary>
        /// Reapplies the settings using the specified settings
        /// </summary>
        /// <param name="settings">The settings</param>
        public void ReapplySettings(SimulationSettings settings)
        {
            if (settings != null) Settings = settings;
        }

        /// <summary>
        /// Rebuilds the project
        /// </summary>
        /// <param name="project">The project</param>
        public void Rebuild(CircuitProject project)
        {
            Dictionary<string, NodeStateSnapshot> oldStates = new Dictionary<string, NodeStateSnapshot>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, SimNode> pair in Nodes) oldStates[pair.Key] = pair.Value.CaptureState();

            Project = project;
            NodeList.Clear();
            Nodes.Clear();
            TerminalMap.Clear();
            TerminalOwners.Clear();
            Nets.Clear();
            SequentialNodeList.Clear();
            TimeNodeList.Clear();
            CombinationalNodeList.Clear();
            _queue.Clear();
            _queuedIds.Clear();
            _pending.Clear();
            _oscillating.Clear();
            _netConflicts.Clear();
            HadOscillation = false;

            if (project == null)
            {
                return;
            }

            List<CircuitWire> flatWires = new List<CircuitWire>();
            Dictionary<string, string> localMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            List<CircuitComponent> flatComponents = ExpandContainer(project, project.Components, project.Wires, string.Empty, 0, flatWires, localMap);

            foreach (CircuitComponent comp in flatComponents)
            {
                SimNode node = new SimNode { Id = comp.Id, Kind = comp.Kind, Source = comp };
                foreach (KeyValuePair<string, string> pair in comp.Properties) node.Props[pair.Key] = pair.Value;
                node.DelayTicks = Math.Max(0, Math.Min(32, node.GetInt("DelayTicks", 0)));
                foreach (TerminalDefinition td in comp.Terminals)
                {
                    SimTerminal st = new SimTerminal
                    {
                        Id = td.Id, Name = td.Name, ComponentId = node.Id, Direction = td.Direction,
                        Kind = td.Kind, Width = Math.Max(1, td.Width),
                        Driver = td.Direction == TerminalDirection.Output ? LogicSignal.HighZWidth(td.Width) : LogicSignal.HighZWidth(td.Width),
                        Signal = LogicSignal.HighZWidth(td.Width)
                    };
                    node.Terminals.Add(st);
                    node.ByName[st.Name] = st;
                    if (st.Direction == TerminalDirection.Output) node.Outputs.Add(st); else node.Inputs.Add(st);
                    TerminalMap[st.Id] = st;
                    TerminalOwners[st.Id] = node;
                }
                if (oldStates.TryGetValue(node.Id, out NodeStateSnapshot snap) && snap.Kind == node.Kind)
                {
                    node.RestoreState(snap);
                    if ((node.Kind == ComponentKind.RegisterFile || node.Kind == ComponentKind.Ram) && node.Memory == null)
                        LogicEvaluator.InitializeNodeState(node);
                }
                else
                {
                    LogicEvaluator.InitializeNodeState(node);
                }
                Nodes[node.Id] = node;
                NodeList.Add(node);
                if (IsSequentialEdgeKind(node.Kind)) SequentialNodeList.Add(node);
                else if (node.Kind == ComponentKind.Motor) { TimeNodeList.Add(node); CombinationalNodeList.Add(node); }
                else if (IsTimeOnlyKind(node.Kind)) TimeNodeList.Add(node);
                else CombinationalNodeList.Add(node);
            }

            BuildNets(flatWires);
            _initializing = true;
            MarkAllDirty();
            ResetOscillationFlags();
            PropagateInternal();
            InitializeSequentialAndTimeOutputs();
            PropagateInternal();
            _initializing = false;
            ResolveAllNets();
        }

        /// <summary>
        /// Resets the simulation
        /// </summary>
        public void ResetSimulation()
        {
            if (Project == null) return;
            SimTimeMs = 0f;
            TickCount = 0;
            _realtimeAccumulator = 0f;
            DeltaTicked = 0;
            LastTickEvaluations = 0;
            HadOscillation = false;
            _history.Clear();
            _pending.Clear();
            _oscillating.Clear();
            _netConflicts.Clear();
            // Rebuild with an empty state snapshot by clearing nodes first.
            Nodes.Clear();
            Rebuild(Project);
        }

        /// <summary>
        /// Gets or sets the value of the delta ticked
        /// </summary>
        public int DeltaTicked { get; private set; }

        /// <summary>
        /// Expands the container using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="comps">The comps</param>
        /// <param name="wires">The wires</param>
        /// <param name="prefix">The prefix</param>
        /// <param name="depth">The depth</param>
        /// <param name="allWires">The all wires</param>
        /// <param name="localMap">The local map</param>
        /// <returns>The result</returns>
        private List<CircuitComponent> ExpandContainer(CircuitProject project, IList<CircuitComponent> comps, IList<CircuitWire> wires,
            string prefix, int depth, List<CircuitWire> allWires, Dictionary<string, string> localMap)
        {
            List<CircuitComponent> result = new List<CircuitComponent>();
            foreach (CircuitComponent src in comps)
            {
                string fullId = prefix + src.Id;
                if (src.Kind == ComponentKind.CustomSubcircuit)
                {
                    SubcircuitDefinition def = project.FindSubcircuit(src.GetProperty("SubcircuitId"));
                    if (def != null && depth < 8)
                    {
                        string childPrefix = fullId + "/";
                        Dictionary<string, string> childMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        List<CircuitComponent> childComponents = ExpandContainer(project, def.Components, def.Wires, childPrefix, depth + 1, allWires, childMap);
                        result.AddRange(childComponents);
                        foreach (SubcircuitPort port in def.Ports)
                        {
                            if (childMap.TryGetValue(port.TerminalId, out string mapped))
                            {
                                localMap[src.Id + "." + port.Name] = mapped;
                            }
                        }
                    }
                    else
                    {
                        CircuitComponent fallback = CopyForSimulation(src, fullId, project);
                        result.Add(fallback);
                        foreach (TerminalDefinition td in fallback.Terminals)
                            localMap[src.Id + "." + td.Name] = fallback.Id + "." + td.Name;
                    }
                }
                else
                {
                    CircuitComponent copy = CopyForSimulation(src, fullId, project);
                    result.Add(copy);
                    foreach (TerminalDefinition td in copy.Terminals)
                        localMap[src.Id + "." + td.Name] = copy.Id + "." + td.Name;
                }
            }
            foreach (CircuitWire wire in wires)
            {
                if (localMap.TryGetValue(wire.FromTerminalId, out string from) && localMap.TryGetValue(wire.ToTerminalId, out string to))
                {
                    CircuitWire copy = new CircuitWire
                    {
                        Id = prefix + wire.Id, FromTerminalId = from, ToTerminalId = to, Color = wire.Color
                    };
                    foreach (WirePoint wp in wire.Waypoints) copy.Waypoints.Add(new WirePoint(wp.X, wp.Y));
                    allWires.Add(copy);
                }
            }
            return result;
        }

        /// <summary>
        /// Copies the for simulation using the specified src
        /// </summary>
        /// <param name="src">The src</param>
        /// <param name="fullId">The full id</param>
        /// <param name="project">The project</param>
        /// <returns>The copy</returns>
        private static CircuitComponent CopyForSimulation(CircuitComponent src, string fullId, CircuitProject project)
        {
            CircuitComponent copy = new CircuitComponent
            {
                Id = fullId, Kind = src.Kind, Label = src.Label, X = src.X, Y = src.Y, Rotation = src.Rotation,
                Width = src.Width, Height = src.Height, GroupId = src.GroupId
            };
            foreach (KeyValuePair<string, string> pair in src.Properties) copy.Properties[pair.Key] = pair.Value;
            ComponentFactory.RebuildTerminals(copy, project);
            return copy;
        }

        /// <summary>
        /// Builds the nets using the specified wires
        /// </summary>
        /// <param name="wires">The wires</param>
        private void BuildNets(List<CircuitWire> wires)
        {
            List<SimTerminal> allTerminals = new List<SimTerminal>();
            Dictionary<string, int> index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (SimTerminal t in TerminalMap.Values)
            {
                index[t.Id] = allTerminals.Count;
                allTerminals.Add(t);
            }
            int[] parent = new int[allTerminals.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            void Union(int a, int b) { int ra = Find(a), rb = Find(b); if (ra != rb) parent[rb] = ra; }
            foreach (CircuitWire wire in wires)
            {
                if (index.TryGetValue(wire.FromTerminalId, out int a) && index.TryGetValue(wire.ToTerminalId, out int b))
                    Union(a, b);
            }
            Dictionary<int, int> rootToNet = new Dictionary<int, int>();
            foreach (SimTerminal t in allTerminals)
            {
                int root = Find(index[t.Id]);
                if (!rootToNet.TryGetValue(root, out int netId))
                {
                    netId = Nets.Count;
                    rootToNet[root] = netId;
                    Nets.Add(new List<SimTerminal>());
                }
                t.NetId = netId;
                Nets[netId].Add(t);
            }
        }

        /// <summary>
        /// Ises the time only kind using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The bool</returns>
        internal static bool IsTimeOnlyKind(ComponentKind kind)
        {
            switch (kind)
            {
                case ComponentKind.Clock:
                case ComponentKind.Oscillator:
                case ComponentKind.PulseGenerator:
                case ComponentKind.SignalGenerator:
                case ComponentKind.Timer:
                case ComponentKind.TimeComparator:
                case ComponentKind.AutomationModule:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Ises the sequential edge kind using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The bool</returns>
        internal static bool IsSequentialEdgeKind(ComponentKind kind)
        {
            switch (kind)
            {
                case ComponentKind.SrFlipFlop:
                case ComponentKind.DFlipFlop:
                case ComponentKind.JkFlipFlop:
                case ComponentKind.TFlipFlop:
                case ComponentKind.Register:
                case ComponentKind.BinaryCounter:
                case ComponentKind.DecadeCounter:
                case ComponentKind.ShiftRegister:
                case ComponentKind.StateController:
                case ComponentKind.SequenceGenerator:
                case ComponentKind.ProgrammableCounter:
                case ComponentKind.RegisterFile:
                case ComponentKind.Ram:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Initializes the sequential and time outputs
        /// </summary>
        private void InitializeSequentialAndTimeOutputs()
        {
            foreach (SimNode node in SequentialNodeList)
            {
                ResolveInputs(node);
                if (LogicEvaluator.EvaluateSequentialEdge(node)) MarkOutputConsumers(node);
            }
            foreach (SimNode node in TimeNodeList)
            {
                ResolveInputs(node);
                if (LogicEvaluator.UpdateTimeNode(node, 0f, SimTimeMs)) MarkOutputConsumers(node);
            }
            PropagateInternal();
        }

        /// <summary>
        /// Marks the all dirty
        /// </summary>
        public void MarkAllDirty()
        {
            _queue.Clear();
            _queuedIds.Clear();
            foreach (SimNode node in NodeList) MarkDirty(node);
        }

        /// <summary>
        /// Marks the dirty using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        private void MarkDirty(SimNode node)
        {
            if (node == null) return;
            if (!_queuedIds.Add(node.Id)) return;
            _queue.Enqueue(node);
        }

        /// <summary>
        /// Resets the oscillation flags
        /// </summary>
        private void ResetOscillationFlags()
        {
            _oscillating.Clear();
            for (int i = 0; i < NodeList.Count; i++)
            {
                NodeList[i].Oscillating = false;
                NodeList[i].EvaluationsThisTick = 0;
            }
            _evaluationTotal = 0;
        }

        /// <summary>
        /// Propagates the internal
        /// </summary>
        private void PropagateInternal()
        {
            int safety = Math.Max(1000, Settings.MaxEvaluationsPerTick * Math.Max(8, NodeList.Count) * 2);
            int guard = 0;
            while (_queue.Count > 0)
            {
                if (guard++ > safety)
                {
                    HadOscillation = true;
                    break;
                }
                SimNode node = _queue.Dequeue();
                _queuedIds.Remove(node.Id);
                if (IsTimeOnlyKind(node.Kind)) continue;
                if (node.Oscillating) continue;
                ResolveInputs(node);
                node.EvaluationsThisTick++;
                _evaluationTotal++;
                if (node.EvaluationsThisTick > Settings.MaxEvaluationsPerTick)
                {
                    node.Oscillating = true;
                    _oscillating.Add(node.Id);
                    HadOscillation = true;
                    continue;
                }
                Dictionary<string, LogicSignal> before = node.DelayTicks > 0 ? CaptureOutputs(node) : null;
                bool changed = LogicEvaluator.EvaluateCombinational(node);
                if (changed)
                {
                    if (node.DelayTicks > 0 && !_initializing)
                    {
                        PendingOutputUpdate pending = new PendingOutputUpdate { DueTick = (int)TickCount + node.DelayTicks };
                        for (int i = 0; i < node.Outputs.Count; i++)
                        {
                            SimTerminal t = node.Outputs[i];
                            pending.Outputs[t.Name] = t.Driver;
                        }
                        _pending[node.Id] = pending;
                        RestoreOutputs(node, before);
                    }
                    else
                    {
                        MarkOutputConsumers(node);
                    }
                }
            }
            LastTickEvaluations = _evaluationTotal;
        }

        /// <summary>
        /// Captures the outputs using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <returns>The dict</returns>
        private static Dictionary<string, LogicSignal> CaptureOutputs(SimNode node)
        {
            Dictionary<string, LogicSignal> dict = new Dictionary<string, LogicSignal>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < node.Outputs.Count; i++) dict[node.Outputs[i].Name] = node.Outputs[i].Driver;
            return dict;
        }

        /// <summary>
        /// Restores the outputs using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="old">The old</param>
        private static void RestoreOutputs(SimNode node, Dictionary<string, LogicSignal> old)
        {
            if (old == null) return;
            foreach (KeyValuePair<string, LogicSignal> pair in old)
            {
                SimTerminal t = node.Terminal(pair.Key);
                if (t != null) t.Driver = pair.Value;
            }
        }

        /// <summary>
        /// Marks the output consumers using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        private void MarkOutputConsumers(SimNode node)
        {
            if (node == null) return;
            for (int i = 0; i < node.Outputs.Count; i++)
            {
                SimTerminal outTerm = node.Outputs[i];
                ResolveNet(outTerm.NetId);
                List<SimTerminal> members = Nets[outTerm.NetId];
                for (int j = 0; j < members.Count; j++)
                {
                    if (TerminalOwners.TryGetValue(members[j].Id, out SimNode owner))
                    {
                        if (IsTimeOnlyKind(owner.Kind)) continue;
                        if (owner.Id == node.Id)
                        {
                            bool feedback = false;
                            for (int k = 0; k < owner.Inputs.Count; k++)
                                if (owner.Inputs[k].NetId == outTerm.NetId) { feedback = true; break; }
                            if (!feedback) continue;
                        }
                        MarkDirty(owner);
                    }
                }
            }
        }

        /// <summary>
        /// Applies the pending updates
        /// </summary>
        private void ApplyPendingUpdates()
        {
            List<string> due = new List<string>();
            foreach (KeyValuePair<string, PendingOutputUpdate> pair in _pending)
            {
                if (pair.Value.DueTick <= TickCount) due.Add(pair.Key);
            }
            foreach (string id in due)
            {
                PendingOutputUpdate pending = _pending[id];
                _pending.Remove(id);
                if (!Nodes.TryGetValue(id, out SimNode node)) continue;
                bool changed = false;
                foreach (KeyValuePair<string, LogicSignal> pair in pending.Outputs)
                {
                    SimTerminal t = node.Terminal(pair.Key);
                    if (t != null && !t.Driver.EqualsSignal(pair.Value))
                    {
                        t.Driver = pair.Value;
                        changed = true;
                    }
                }
                if (changed)
                {
                    node.Oscillating = false;
                    _oscillating.Remove(node.Id);
                    MarkOutputConsumers(node);
                }
            }
        }

        /// <summary>
        /// Resolves the inputs using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        private void ResolveInputs(SimNode node)
        {
            for (int i = 0; i < node.Inputs.Count; i++) ResolveTerminal(node.Inputs[i]);
        }

        /// <summary>
        /// Resolves the terminal using the specified terminal
        /// </summary>
        /// <param name="terminal">The terminal</param>
        /// <returns>The logic signal</returns>
        internal LogicSignal ResolveTerminal(SimTerminal terminal)
        {
            if (terminal == null) return LogicSignal.HighZ;
            return ResolveNet(terminal.NetId);
        }

        /// <summary>
        /// Resolves the net using the specified net id
        /// </summary>
        /// <param name="netId">The net id</param>
        /// <returns>The resolved</returns>
        private LogicSignal ResolveNet(int netId)
        {
            if (netId < 0 || netId >= Nets.Count) return LogicSignal.HighZ;
            List<SimTerminal> members = Nets[netId];
            LogicSignal resolved = LogicSignal.HighZ;
            bool has = false;
            bool conflict = false;
            List<string> driverIds = null;
            for (int i = 0; i < members.Count; i++)
            {
                SimTerminal t = members[i];
                if (t.Direction != TerminalDirection.Output) continue;
                LogicSignal driver = t.Driver;
                if (driver.State == LogicState.HighZ) continue;
                if (!has)
                {
                    resolved = driver;
                    has = true;
                    driverIds = new List<string> { t.ComponentId + "." + t.Name };
                }
                else
                {
                    if (!resolved.EqualsSignal(driver) || resolved.State == LogicState.Unknown)
                    {
                        conflict = true;
                    }
                    if (driverIds != null) driverIds.Add(t.ComponentId + "." + t.Name);
                }
            }
            if (!has)
            {
                int width = members.Count > 0 ? members[0].Width : 1;
                resolved = LogicSignal.HighZWidth(width);
            }
            else if (conflict)
            {
                int width = members[0].Width;
                resolved = LogicSignal.UnknownWidth(width);
            }
            for (int i = 0; i < members.Count; i++) members[i].Signal = resolved;
            if (conflict) _netConflicts[netId] = driverIds;
            else _netConflicts.Remove(netId);
            return resolved;
        }

        /// <summary>
        /// Resolves the all nets
        /// </summary>
        internal void ResolveAllNets()
        {
            _netConflicts.Clear();
            for (int i = 0; i < Nets.Count; i++) ResolveNet(i);
        }

        /// <summary>
        /// Steps the tick
        /// </summary>
        public void StepTick()
        {
            if (Project == null) return;
            TickCount++;
            SimTimeMs += Settings.TickMs;
            ResetOscillationFlags();
            ApplyPendingUpdates();
            foreach (SimNode node in TimeNodeList)
            {
                ResolveInputs(node);
                if (LogicEvaluator.UpdateTimeNode(node, Settings.TickMs, SimTimeMs))
                {
                    MarkOutputConsumers(node);
                }
            }
            PropagateInternal();
            foreach (SimNode node in SequentialNodeList)
            {
                ResolveInputs(node);
                if (LogicEvaluator.EvaluateSequentialEdge(node))
                {
                    MarkOutputConsumers(node);
                }
            }
            PropagateInternal();
            ResolveAllNets();
            RecordHistory();
        }

        /// <summary>
        /// Steps this instance
        /// </summary>
        public void Step() => StepTick();

        /// <summary>
        /// Advances the real delta seconds
        /// </summary>
        /// <param name="realDeltaSeconds">The real delta seconds</param>
        public void Advance(float realDeltaSeconds)
        {
            if (Project == null || Settings.Paused || realDeltaSeconds <= 0f) return;
            float simDeltaMs = realDeltaSeconds * 1000f * Math.Max(0.05f, Settings.Speed);
            _realtimeAccumulator += simDeltaMs;
            int ticks = 0;
            float tickMs = Math.Max(1f, Settings.TickMs);
            while (_realtimeAccumulator >= tickMs && ticks < Settings.MaxTicksPerFrame)
            {
                StepTick();
                _realtimeAccumulator -= tickMs;
                ticks++;
            }
            if (ticks >= Settings.MaxTicksPerFrame) _realtimeAccumulator = Math.Min(_realtimeAccumulator, tickMs);
            DeltaTicked = ticks;
        }

        /// <summary>
        /// Advances the milliseconds using the specified ms
        /// </summary>
        /// <param name="ms">The ms</param>
        public void AdvanceMilliseconds(float ms)
        {
            if (ms <= 0f) return;
            int ticks = (int)Math.Round(ms / Math.Max(1f, Settings.TickMs));
            if (ticks <= 0) ticks = 1;
            for (int i = 0; i < ticks; i++) StepTick();
        }

        /// <summary>
        /// Stabilizes this instance
        /// </summary>
        public void Stabilize()
        {
            if (Project == null) return;
            ResetOscillationFlags();
            PropagateInternal();
            ResolveAllNets();
        }

        /// <summary>
        /// Sets the input using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <param name="value">The value</param>
        public void SetInput(string componentId, bool value)
        {
            SimNode node = FindNode(componentId);
            if (node == null) return;
            node.Set("Value", value ? "1" : "0");
            CircuitComponent src = Project?.FindComponent(componentId);
            if (src != null) src.SetBool("Value", value);
            node.HasClockState = false;
            MarkDirty(node);
            Stabilize();
        }

        /// <summary>
        /// Sets the input value using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <param name="value">The value</param>
        public void SetInputValue(string componentId, uint value)
        {
            SimNode node = FindNode(componentId);
            if (node == null) return;
            node.Set("Value", value.ToString(CultureInfo.InvariantCulture));
            CircuitComponent src = Project?.FindComponent(componentId);
            if (src != null) src.SetInt("Value", (int)value);
            MarkDirty(node);
            Stabilize();
        }

        /// <summary>
        /// Sets the temperature using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <param name="temperature">The temperature</param>
        public void SetTemperature(string componentId, float temperature)
        {
            SimNode node = FindNode(componentId);
            if (node == null) return;
            node.Set("Temperature", temperature.ToString("R", CultureInfo.InvariantCulture));
            CircuitComponent src = Project?.FindComponent(componentId);
            if (src != null) src.SetFloat("Temperature", temperature);
            MarkDirty(node);
            Stabilize();
        }

        /// <summary>
        /// Sets the property using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <param name="key">The key</param>
        /// <param name="value">The value</param>
        public void SetProperty(string componentId, string key, string value)
        {
            SimNode node = FindNode(componentId);
            if (node == null) return;
            node.Set(key, value);
            node.DelayTicks = Math.Max(0, Math.Min(32, node.GetInt("DelayTicks", 0)));
            CircuitComponent src = Project?.FindComponent(componentId);
            if (src != null) src.SetProperty(key, value);
            MarkDirty(node);
            Stabilize();
        }

        /// <summary>
        /// Sets the global clock frequency using the specified frequency
        /// </summary>
        /// <param name="frequency">The frequency</param>
        public void SetGlobalClockFrequency(float frequency)
        {
            Settings.GlobalClockFrequency = Math.Max(0.05f, Math.Min(1000f, frequency));
            foreach (SimNode node in NodeList)
            {
                if (node.Kind == ComponentKind.Clock)
                {
                    node.Set("Frequency", Settings.GlobalClockFrequency.ToString("R", CultureInfo.InvariantCulture));
                    CircuitComponent src = Project?.FindComponent(node.Id);
                    if (src != null) src.SetFloat("Frequency", Settings.GlobalClockFrequency);
                }
            }
            Stabilize();
        }

        /// <summary>
        /// Sets the all clocks enabled using the specified enabled
        /// </summary>
        /// <param name="enabled">The enabled</param>
        public void SetAllClocksEnabled(bool enabled)
        {
            foreach (SimNode node in NodeList)
            {
                if (node.Kind == ComponentKind.Clock || node.Kind == ComponentKind.Oscillator || node.Kind == ComponentKind.PulseGenerator || node.Kind == ComponentKind.SignalGenerator)
                {
                    node.Set("Enabled", enabled ? "1" : "0");
                    CircuitComponent src = Project?.FindComponent(node.Id);
                    if (src != null) src.SetBool("Enabled", enabled);
                }
            }
            Stabilize();
        }

        /// <summary>
        /// Finds the node using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <returns>The sim node</returns>
        internal SimNode FindNode(string componentId)
        {
            if (string.IsNullOrEmpty(componentId)) return null;
            return Nodes.TryGetValue(componentId, out SimNode node) ? node : null;
        }

        /// <summary>
        /// Gets the terminal signal using the specified terminal id
        /// </summary>
        /// <param name="terminalId">The terminal id</param>
        /// <returns>The logic signal</returns>
        public LogicSignal GetTerminalSignal(string terminalId)
        {
            if (string.IsNullOrEmpty(terminalId) || !TerminalMap.TryGetValue(terminalId, out SimTerminal terminal))
                return LogicSignal.HighZ;
            return ResolveTerminal(terminal);
        }

        /// <summary>
        /// Gets the sink state using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <returns>The logic state</returns>
        public LogicState GetSinkState(string componentId)
        {
            SimNode node = FindNode(componentId);
            return node != null ? node.State : LogicState.HighZ;
        }

        /// <summary>
        /// Gets the component value using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <returns>The uint</returns>
        public uint GetComponentValue(string componentId)
        {
            SimNode node = FindNode(componentId);
            if (node == null) return 0u;
            switch (node.Kind)
            {
                case ComponentKind.Led:
                case ComponentKind.Lamp:
                case ComponentKind.Buzzer:
                    if (node.State == LogicState.High) return 1u;
                    if (node.State == LogicState.Low) return 0u;
                    return node.State == LogicState.Unknown ? 2u : 3u;
                default:
                    return node.Value;
            }
        }

        /// <summary>
        /// Gets the component phase using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <returns>The float</returns>
        public float GetComponentPhase(string componentId)
        {
            SimNode node = FindNode(componentId);
            return node != null ? node.Phase : 0f;
        }

        /// <summary>
        /// Gets the component memory using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <returns>The uint array</returns>
        public uint[] GetComponentMemory(string componentId)
        {
            SimNode node = FindNode(componentId);
            return node?.Memory != null ? (uint[])node.Memory.Clone() : Array.Empty<uint>();
        }

        /// <summary>
        /// Writes the memory value using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <param name="address">The address</param>
        /// <param name="value">The value</param>
        /// <returns>The bool</returns>
        public bool WriteMemoryValue(string componentId, int address, uint value)
        {
            SimNode node = FindNode(componentId);
            if (node == null || node.Memory == null || address < 0 || address >= node.Memory.Length) return false;
            node.Memory[address] = value;
            MarkDirty(node);
            if (node.Kind == ComponentKind.RegisterFile || node.Kind == ComponentKind.Ram)
            {
                ResolveInputs(node);
                LogicEvaluator.EvaluateCombinational(node);
                MarkOutputConsumers(node);
            }
            Stabilize();
            return true;
        }

        /// <summary>
        /// Hases the oscillation using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <returns>The bool</returns>
        public bool HasOscillation(string componentId)
        {
            return _oscillating.Contains(componentId ?? string.Empty);
        }

        /// <summary>
        /// Gets the oscillating components
        /// </summary>
        /// <returns>A read only collection of string</returns>
        public IReadOnlyCollection<string> GetOscillatingComponents()
        {
            return new List<string>(_oscillating);
        }

        /// <summary>
        /// Ises the floating input using the specified terminal id
        /// </summary>
        /// <param name="terminalId">The terminal id</param>
        /// <returns>The bool</returns>
        public bool IsFloatingInput(string terminalId)
        {
            if (!TerminalMap.TryGetValue(terminalId, out SimTerminal t) || t.Direction != TerminalDirection.Input) return false;
            LogicSignal s = ResolveTerminal(t);
            return s.State == LogicState.HighZ;
        }

        /// <summary>
        /// Ises the terminal connected using the specified terminal id
        /// </summary>
        /// <param name="terminalId">The terminal id</param>
        /// <returns>The bool</returns>
        public bool IsTerminalConnected(string terminalId)
        {
            if (!TerminalMap.TryGetValue(terminalId, out SimTerminal t)) return false;
            List<SimTerminal> net = Nets[t.NetId];
            for (int i = 0; i < net.Count; i++) if (net[i].Id != terminalId) return true;
            return false;
        }

        /// <summary>
        /// Gets the net id using the specified terminal id
        /// </summary>
        /// <param name="terminalId">The terminal id</param>
        /// <returns>The int</returns>
        public int GetNetId(string terminalId)
        {
            return TerminalMap.TryGetValue(terminalId, out SimTerminal t) ? t.NetId : -1;
        }

        /// <summary>
        /// Gets the net terminal ids using the specified terminal id
        /// </summary>
        /// <param name="terminalId">The terminal id</param>
        /// <returns>The ids</returns>
        public List<string> GetNetTerminalIds(string terminalId)
        {
            List<string> ids = new List<string>();
            if (!TerminalMap.TryGetValue(terminalId, out SimTerminal t)) return ids;
            List<SimTerminal> net = Nets[t.NetId];
            for (int i = 0; i < net.Count; i++) ids.Add(net[i].Id);
            return ids;
        }

        /// <summary>
        /// Hases the driver on net using the specified terminal id
        /// </summary>
        /// <param name="terminalId">The terminal id</param>
        /// <returns>The bool</returns>
        public bool HasDriverOnNet(string terminalId)
        {
            if (!TerminalMap.TryGetValue(terminalId, out SimTerminal t)) return false;
            List<SimTerminal> net = Nets[t.NetId];
            for (int i = 0; i < net.Count; i++)
            {
                if (net[i].Direction == TerminalDirection.Output && net[i].Driver.State != LogicState.HighZ) return true;
            }
            return false;
        }

        /// <summary>
        /// Records the history
        /// </summary>
        private void RecordHistory()
        {
            if (!Settings.CaptureHistory) return;
            for (int i = 0; i < NodeList.Count; i++)
            {
                SimNode node = NodeList[i];
                for (int j = 0; j < node.Terminals.Count; j++)
                {
                    SimTerminal t = node.Terminals[j];
                    if (!_history.TryGetValue(t.Id, out Queue<int> q))
                    {
                        q = new Queue<int>();
                        _history[t.Id] = q;
                    }
                    LogicSignal sampleSignal = t.Direction == TerminalDirection.Output ? t.Driver : t.Signal;
                    q.Enqueue(SampleCode(sampleSignal));
                    while (q.Count > HistoryCapacity) q.Dequeue();
                }
            }
        }

        /// <summary>
        /// Samples the code using the specified s
        /// </summary>
        /// <param name="s">The </param>
        /// <returns>The int</returns>
        private static int SampleCode(LogicSignal s)
        {
            if (s.State == LogicState.Low) return 0;
            if (s.State == LogicState.High) return s.Width > 1 ? (int)(s.Value & 1u) : 1;
            return s.State == LogicState.Unknown ? 2 : 3;
        }

        /// <summary>
        /// Gets the history using the specified terminal id
        /// </summary>
        /// <param name="terminalId">The terminal id</param>
        /// <returns>The int array</returns>
        public int[] GetHistory(string terminalId)
        {
            if (string.IsNullOrEmpty(terminalId) || !_history.TryGetValue(terminalId, out Queue<int> q)) return Array.Empty<int>();
            return q.ToArray();
        }

        /// <summary>
        /// Gets the history count using the specified terminal id
        /// </summary>
        /// <param name="terminalId">The terminal id</param>
        /// <returns>The int</returns>
        public int GetHistoryCount(string terminalId)
        {
            return _history.TryGetValue(terminalId ?? string.Empty, out Queue<int> q) ? q.Count : 0;
        }

        /// <summary>
        /// Clears the history
        /// </summary>
        public void ClearHistory()
        {
            _history.Clear();
        }

        /// <summary>
        /// Hases the floating clock using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <returns>The bool</returns>
        public bool HasFloatingClock(string componentId)
        {
            SimNode node = FindNode(componentId);
            if (node == null) return false;
            SimTerminal clk = node.Terminal("CLK");
            if (clk == null) return false;
            LogicSignal s = ResolveTerminal(clk);
            return s.State == LogicState.HighZ || !HasDriverOnNet(clk.Id);
        }

        /// <summary>
        /// Gets the output count using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <returns>The int</returns>
        public int GetOutputCount(string componentId)
        {
            SimNode node = FindNode(componentId);
            return node != null ? node.Outputs.Count : 0;
        }

        /// <summary>
        /// Hases the any output connected using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <returns>The bool</returns>
        public bool HasAnyOutputConnected(string componentId)
        {
            SimNode node = FindNode(componentId);
            if (node == null) return false;
            for (int i = 0; i < node.Outputs.Count; i++)
            {
                if (IsTerminalConnected(node.Outputs[i].Id)) return true;
            }
            return false;
        }

        /// <summary>
        /// Gets the net driver count for terminal using the specified terminal id
        /// </summary>
        /// <param name="terminalId">The terminal id</param>
        /// <returns>The count</returns>
        public int GetNetDriverCountForTerminal(string terminalId)
        {
            if (!TerminalMap.TryGetValue(terminalId, out SimTerminal t)) return 0;
            int count = 0;
            List<SimTerminal> net = Nets[t.NetId];
            for (int i = 0; i < net.Count; i++)
            {
                if (net[i].Direction == TerminalDirection.Output && net[i].Driver.State != LogicState.HighZ) count++;
            }
            return count;
        }
    }
}
