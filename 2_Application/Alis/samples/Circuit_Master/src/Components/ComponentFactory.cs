// --------------------------------------------------------------------------
//  File:ComponentFactory.cs
//  Alis: CIRCUIT MASTER - component construction, terminal layout and geometry
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The component factory class
    /// </summary>
    public static class ComponentFactory
    {
        /// <summary>
        /// Creates the kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="id">The id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="project">The project</param>
        /// <param name="catalogKey">The catalog key</param>
        /// <param name="extraProperties">The extra properties</param>
        /// <returns>The </returns>
        public static CircuitComponent Create(ComponentKind kind, string id, float x, float y, CircuitProject project = null,
            string catalogKey = null, Dictionary<string, string> extraProperties = null)
        {
            CircuitComponent c = new CircuitComponent { Id = id, Kind = kind, X = x, Y = y };
            ComponentCatalogEntry entry = !string.IsNullOrEmpty(catalogKey) ? ComponentCatalog.Get(catalogKey) : ComponentCatalog.Get(kind);
            c.Label = entry != null ? entry.Name : kind.ToString();
            ApplyDefaults(c, entry);
            if (extraProperties != null)
            {
                foreach (KeyValuePair<string, string> pair in extraProperties) c.Properties[pair.Key] = pair.Value;
            }
            RebuildTerminals(c, project);
            return c;
        }

        /// <summary>
        /// Applies the defaults using the specified component
        /// </summary>
        /// <param name="component">The component</param>
        /// <param name="entry">The entry</param>
        public static void ApplyDefaults(CircuitComponent component, ComponentCatalogEntry entry = null)
        {
            if (entry == null) entry = ComponentCatalog.Get(component.Kind);
            if (entry == null) return;
            // Give loaded or created components deterministic defaults before applying their own properties.
            foreach (KeyValuePair<string, string> pair in entry.DefaultProperties)
            {
                if (!component.Properties.ContainsKey(pair.Key)) component.Properties[pair.Key] = pair.Value;
            }
        }

        /// <summary>
        /// Rebuilds the terminals using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="project">The project</param>
        public static void RebuildTerminals(CircuitComponent c, CircuitProject project = null)
        {
            ComponentCatalogEntry entry = ComponentCatalog.Get(c.Kind);
            ApplyDefaults(c, entry);
            List<TerminalDefinition> terms = new List<TerminalDefinition>();
            void T(string name, TerminalDirection dir, int width = 1)
            {
                terms.Add(new TerminalDefinition
                {
                    Id = c.Id + "." + name, Name = name, Direction = dir, Width = Math.Max(1, width),
                    Kind = width > 1 ? TerminalKind.Bus : TerminalKind.Digital, OwnerComponentId = c.Id
                });
            }
            void Gate(int inputs)
            {
                inputs = Math.Max(2, Math.Min(8, inputs));
                char[] names = { 'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H' };
                for (int i = 0; i < inputs; i++) T(names[i].ToString(), TerminalDirection.Input);
                T("Y", TerminalDirection.Output);
            }
            int WidthProp(string key, int fallback, int min = 1, int max = 16)
            {
                return Math.Max(min, Math.Min(max, c.GetInt(key, fallback)));
            }
            switch (c.Kind)
            {
                case ComponentKind.And:
                case ComponentKind.Or:
                case ComponentKind.Nand:
                case ComponentKind.Nor:
                case ComponentKind.Xor:
                case ComponentKind.Xnor:
                    Gate(c.GetInt("Inputs", 2));
                    break;
                case ComponentKind.Not:
                case ComponentKind.Buffer:
                    T("A", TerminalDirection.Input); T("Y", TerminalDirection.Output); break;
                case ComponentKind.TriStateBuffer:
                    T("A", TerminalDirection.Input); T("EN", TerminalDirection.Input); T("Y", TerminalDirection.Output); break;
                case ComponentKind.Switch:
                case ComponentKind.PushButton:
                case ComponentKind.DigitalInput:
                case ComponentKind.PresenceSensor:
                case ComponentKind.PulseGenerator:
                case ComponentKind.Clock:
                case ComponentKind.Oscillator:
                    T("Q", TerminalDirection.Output); break;
                case ComponentKind.SignalGenerator:
                    T("Q", TerminalDirection.Output); T("QN", TerminalDirection.Output); break;
                case ComponentKind.DipSwitch:
                {
                    int bits = WidthProp("Bits", 4, 1, 16);
                    for (int i = 0; i < bits; i++) T("Q" + i, TerminalDirection.Output);
                    break;
                }
                case ComponentKind.Selector:
                {
                    int w = WidthProp("Width", 4);
                    T("Q", TerminalDirection.Output, w); break;
                }
                case ComponentKind.TemperatureSensor:
                    T("Q", TerminalDirection.Output); T("QN", TerminalDirection.Output); break;
                case ComponentKind.Led:
                case ComponentKind.Lamp:
                case ComponentKind.Buzzer:
                    T("A", TerminalDirection.Input); break;
                case ComponentKind.LedRgb:
                    T("R", TerminalDirection.Input); T("G", TerminalDirection.Input); T("B", TerminalDirection.Input); break;
                case ComponentKind.SevenSegment:
                    T("D", TerminalDirection.Input, 4); break;
                case ComponentKind.LedMatrix:
                    T("D", TerminalDirection.Input, 16); break;
                case ComponentKind.HexDisplay:
                {
                    int w = WidthProp("Width", 8);
                    T("D", TerminalDirection.Input, w); break;
                }
                case ComponentKind.BinaryIndicator:
                {
                    int w = WidthProp("Width", 8);
                    T("D", TerminalDirection.Input, w); break;
                }
                case ComponentKind.DigitalOutput:
                {
                    int w = WidthProp("Width", 1);
                    T("D", TerminalDirection.Input, w); break;
                }
                case ComponentKind.Mux:
                {
                    int sel = Math.Max(1, Math.Min(3, c.GetInt("SelectBits", 2)));
                    int data = 1 << sel;
                    for (int i = 0; i < data; i++) T("D" + i, TerminalDirection.Input);
                    for (int i = 0; i < sel; i++) T("S" + i, TerminalDirection.Input);
                    T("Y", TerminalDirection.Output);
                    break;
                }
                case ComponentKind.Demux:
                {
                    int sel = Math.Max(1, Math.Min(3, c.GetInt("SelectBits", 2)));
                    int outputCount = 1 << sel;
                    T("D", TerminalDirection.Input);
                    for (int i = 0; i < sel; i++) T("S" + i, TerminalDirection.Input);
                    for (int i = 0; i < outputCount; i++) T("Y" + i, TerminalDirection.Output);
                    break;
                }
                case ComponentKind.Encoder:
                {
                    int inputCount = c.GetInt("Inputs", 4);
                    inputCount = inputCount <= 4 ? 4 : 8;
                    int bits = inputCount == 4 ? 2 : 3;
                    for (int i = 0; i < inputCount; i++) T("I" + i, TerminalDirection.Input);
                    for (int i = 0; i < bits; i++) T("Y" + i, TerminalDirection.Output);
                    T("VALID", TerminalDirection.Output);
                    break;
                }
                case ComponentKind.Decoder:
                {
                    int sel = Math.Max(1, Math.Min(3, c.GetInt("SelectBits", 2)));
                    int outputCount = 1 << sel;
                    for (int i = 0; i < sel; i++) T("A" + i, TerminalDirection.Input);
                    T("EN", TerminalDirection.Input);
                    for (int i = 0; i < outputCount; i++) T("Y" + i, TerminalDirection.Output);
                    break;
                }
                case ComponentKind.Comparator:
                    T("A", TerminalDirection.Input); T("B", TerminalDirection.Input);
                    T("GT", TerminalDirection.Output); T("EQ", TerminalDirection.Output); T("LT", TerminalDirection.Output); break;
                case ComponentKind.HalfAdder:
                    T("A", TerminalDirection.Input); T("B", TerminalDirection.Input);
                    T("SUM", TerminalDirection.Output); T("CARRY", TerminalDirection.Output); break;
                case ComponentKind.FullAdder:
                    T("A", TerminalDirection.Input); T("B", TerminalDirection.Input); T("CIN", TerminalDirection.Input);
                    T("SUM", TerminalDirection.Output); T("COUT", TerminalDirection.Output); break;
                case ComponentKind.Adder:
                {
                    int w = WidthProp("Width", 4);
                    T("A", TerminalDirection.Input, w); T("B", TerminalDirection.Input, w); T("CIN", TerminalDirection.Input);
                    T("SUM", TerminalDirection.Output, w); T("COUT", TerminalDirection.Output); break;
                }
                case ComponentKind.Subtractor:
                {
                    int w = WidthProp("Width", 4);
                    T("A", TerminalDirection.Input, w); T("B", TerminalDirection.Input, w); T("BIN", TerminalDirection.Input);
                    T("DIFF", TerminalDirection.Output, w); T("BOUT", TerminalDirection.Output); break;
                }
                case ComponentKind.Alu:
                {
                    int w = WidthProp("Width", 4);
                    T("A", TerminalDirection.Input, w); T("B", TerminalDirection.Input, w);
                    T("OP0", TerminalDirection.Input); T("OP1", TerminalDirection.Input);
                    T("Y", TerminalDirection.Output, w); T("ZERO", TerminalDirection.Output); T("CARRY", TerminalDirection.Output); break;
                }
                case ComponentKind.SrLatch:
                    T("S", TerminalDirection.Input); T("R", TerminalDirection.Input);
                    T("Q", TerminalDirection.Output); T("QN", TerminalDirection.Output); break;
                case ComponentKind.SrFlipFlop:
                    T("S", TerminalDirection.Input); T("R", TerminalDirection.Input); T("CLK", TerminalDirection.Input);
                    T("Q", TerminalDirection.Output); T("QN", TerminalDirection.Output); break;
                case ComponentKind.DFlipFlop:
                    T("D", TerminalDirection.Input); T("CLK", TerminalDirection.Input);
                    T("Q", TerminalDirection.Output); T("QN", TerminalDirection.Output); break;
                case ComponentKind.JkFlipFlop:
                    T("J", TerminalDirection.Input); T("K", TerminalDirection.Input); T("CLK", TerminalDirection.Input);
                    T("Q", TerminalDirection.Output); T("QN", TerminalDirection.Output); break;
                case ComponentKind.TFlipFlop:
                    T("T", TerminalDirection.Input); T("CLK", TerminalDirection.Input);
                    T("Q", TerminalDirection.Output); T("QN", TerminalDirection.Output); break;
                case ComponentKind.DLatch:
                    T("D", TerminalDirection.Input); T("EN", TerminalDirection.Input);
                    T("Q", TerminalDirection.Output); T("QN", TerminalDirection.Output); break;
                case ComponentKind.Register:
                {
                    int w = WidthProp("Width", 4);
                    T("D", TerminalDirection.Input, w); T("CLK", TerminalDirection.Input); T("EN", TerminalDirection.Input); T("RST", TerminalDirection.Input);
                    T("Q", TerminalDirection.Output, w); break;
                }
                case ComponentKind.BinaryCounter:
                {
                    int w = WidthProp("Width", 4);
                    T("CLK", TerminalDirection.Input); T("EN", TerminalDirection.Input); T("RST", TerminalDirection.Input);
                    T("Q", TerminalDirection.Output, w); T("CO", TerminalDirection.Output); break;
                }
                case ComponentKind.DecadeCounter:
                    T("CLK", TerminalDirection.Input); T("EN", TerminalDirection.Input); T("RST", TerminalDirection.Input);
                    T("Q", TerminalDirection.Output, 4); T("CO", TerminalDirection.Output); break;
                case ComponentKind.ShiftRegister:
                {
                    int w = WidthProp("Width", 4);
                    T("D", TerminalDirection.Input); T("CLK", TerminalDirection.Input); T("RST", TerminalDirection.Input); T("DIR", TerminalDirection.Input);
                    T("Q", TerminalDirection.Output, w); break;
                }
                case ComponentKind.MemoryBit:
                    T("D", TerminalDirection.Input); T("WE", TerminalDirection.Input); T("Q", TerminalDirection.Output); break;
                case ComponentKind.RegisterFile:
                {
                    int w = WidthProp("Width", 4);
                    int count = Math.Max(2, Math.Min(16, c.GetInt("Count", 4)));
                    int bits = 1;
                    while ((1 << bits) < count) bits++;
                    T("D", TerminalDirection.Input, w); T("ADDR", TerminalDirection.Input, bits); T("WE", TerminalDirection.Input); T("CLK", TerminalDirection.Input);
                    T("Q", TerminalDirection.Output, w); break;
                }
                case ComponentKind.Ram:
                {
                    int w = WidthProp("Width", 4);
                    int ab = Math.Max(1, Math.Min(8, c.GetInt("AddrBits", 3)));
                    T("ADDR", TerminalDirection.Input, ab); T("D", TerminalDirection.Input, w); T("WE", TerminalDirection.Input); T("CLK", TerminalDirection.Input);
                    T("Q", TerminalDirection.Output, w); break;
                }
                case ComponentKind.Rom:
                {
                    int w = WidthProp("Width", 4);
                    int ab = Math.Max(1, Math.Min(8, c.GetInt("AddrBits", 3)));
                    T("ADDR", TerminalDirection.Input, ab); T("Q", TerminalDirection.Output, w); break;
                }
                case ComponentKind.Bus4:
                case ComponentKind.Bus8:
                case ComponentKind.Bus16:
                case ComponentKind.BusCustom:
                {
                    int w = c.Kind == ComponentKind.Bus4 ? 4 : c.Kind == ComponentKind.Bus8 ? 8 : c.Kind == ComponentKind.Bus16 ? 16 : WidthProp("Width", 4);
                    T("A", TerminalDirection.Input, w); T("Y", TerminalDirection.Output, w); break;
                }
                case ComponentKind.BusSplitter:
                {
                    int w = WidthProp("Width", 4);
                    T("D", TerminalDirection.Input, w);
                    for (int i = 0; i < w; i++) T("B" + i, TerminalDirection.Output); break;
                }
                case ComponentKind.BusMerger:
                {
                    int w = WidthProp("Width", 4);
                    for (int i = 0; i < w; i++) T("B" + i, TerminalDirection.Input);
                    T("D", TerminalDirection.Output, w); break;
                }
                case ComponentKind.Timer:
                    T("EN", TerminalDirection.Input); T("RST", TerminalDirection.Input); T("Q", TerminalDirection.Output); break;
                case ComponentKind.ProgrammableCounter:
                {
                    int w = WidthProp("Width", 4);
                    T("CLK", TerminalDirection.Input); T("EN", TerminalDirection.Input); T("RST", TerminalDirection.Input);
                    T("Q", TerminalDirection.Output, w); T("DONE", TerminalDirection.Output); break;
                }
                case ComponentKind.TimeComparator:
                    T("EN", TerminalDirection.Input); T("RST", TerminalDirection.Input);
                    T("LT", TerminalDirection.Output); T("EQ", TerminalDirection.Output); T("GT", TerminalDirection.Output); break;
                case ComponentKind.SequenceGenerator:
                {
                    int steps = Math.Max(2, Math.Min(8, c.GetInt("Steps", 4)));
                    T("CLK", TerminalDirection.Input); T("EN", TerminalDirection.Input); T("RST", TerminalDirection.Input);
                    for (int i = 0; i < steps; i++) T("Q" + i, TerminalDirection.Output); break;
                }
                case ComponentKind.StateController:
                    T("CLK", TerminalDirection.Input); T("RST", TerminalDirection.Input); T("IN", TerminalDirection.Input);
                    T("S0", TerminalDirection.Output); T("S1", TerminalDirection.Output);
                    T("Q0", TerminalDirection.Output); T("Q1", TerminalDirection.Output); T("Q2", TerminalDirection.Output); T("Q3", TerminalDirection.Output); break;
                case ComponentKind.LogicRelay:
                    T("A", TerminalDirection.Input); T("NO", TerminalDirection.Output); T("NC", TerminalDirection.Output); break;
                case ComponentKind.AutomationModule:
                    T("EN", TerminalDirection.Input); T("RST", TerminalDirection.Input);
                    T("Q0", TerminalDirection.Output); T("Q1", TerminalDirection.Output); T("Q2", TerminalDirection.Output); break;
                case ComponentKind.Motor:
                    T("EN", TerminalDirection.Input); T("DIR", TerminalDirection.Input); T("RUN", TerminalDirection.Output); break;
                case ComponentKind.CustomSubcircuit:
                {
                    string defId = c.GetProperty("SubcircuitId");
                    SubcircuitDefinition def = project != null ? project.Subcircuits.Find(d => d.Id == defId) : null;
                    if (def != null)
                    {
                        if (string.IsNullOrEmpty(c.Label) || c.Label == "Custom Subcircuit") c.Label = def.Name;
                        c.Width = 130f;
                        c.Height = Math.Max(76f, Math.Max(def.Ports.Count, 1) * 18f + 18f);
                        for (int i = 0; i < def.Ports.Count; i++)
                        {
                            SubcircuitPort port = def.Ports[i];
                            T(port.Name, port.Direction, port.Width);
                        }
                    }
                    else
                    {
                        T("Y", TerminalDirection.Output);
                    }
                    break;
                }
            }
            int inputs = 0, outputs = 0;
            for (int i = 0; i < terms.Count; i++)
            {
                if (terms[i].Direction == TerminalDirection.Input) inputs++; else outputs++;
            }
            bool wideBus = false;
            for (int i = 0; i < terms.Count; i++) if (terms[i].Width > 4) wideBus = true;
            if (c.Kind != ComponentKind.CustomSubcircuit)
            {
                c.Width = wideBus ? 120f : 96f;
                c.Height = Math.Max(58f, Math.Max(inputs, outputs) * 16f + 18f);
            }
            float leftX = -c.Width * 0.5f;
            float rightX = c.Width * 0.5f;
            int inIndex = 0, outIndex = 0;
            for (int i = 0; i < terms.Count; i++)
            {
                TerminalDefinition t = terms[i];
                if (t.Direction == TerminalDirection.Input)
                {
                    t.OffsetX = leftX;
                    t.OffsetY = (inIndex - (inputs - 1) * 0.5f) * 16f;
                    inIndex++;
                }
                else
                {
                    t.OffsetX = rightX;
                    t.OffsetY = (outIndex - (outputs - 1) * 0.5f) * 16f;
                    outIndex++;
                }
            }
            c.Terminals = terms;
        }

        /// <summary>
        /// Builds the definition terminal list using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <returns>The terms</returns>
        public static List<TerminalDefinition> BuildDefinitionTerminalList(SubcircuitDefinition def)
        {
            List<TerminalDefinition> terms = new List<TerminalDefinition>();
            if (def == null) return terms;
            for (int i = 0; i < def.Ports.Count; i++)
            {
                SubcircuitPort port = def.Ports[i];
                terms.Add(new TerminalDefinition
                {
                    Id = "sub:" + def.Id + "." + port.Name, Name = port.Name, Direction = port.Direction,
                    Width = port.Width, Kind = port.Width > 1 ? TerminalKind.Bus : TerminalKind.Digital
                });
            }
            return terms;
        }
    }

    /// <summary>
    /// The circuit geometry class
    /// </summary>
    public static class CircuitGeometry
    {
        /// <summary>
        /// Rotates the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="rotation">The rotation</param>
        /// <param name="rx">The rx</param>
        /// <param name="ry">The ry</param>
        public static void Rotate(float x, float y, int rotation, out float rx, out float ry)
        {
            int r = ((rotation % 4) + 4) % 4;
            switch (r)
            {
                case 1: rx = -y; ry = x; break;
                case 2: rx = -x; ry = -y; break;
                case 3: rx = y; ry = -x; break;
                default: rx = x; ry = y; break;
            }
        }

        /// <summary>
        /// Terminals the world position using the specified component
        /// </summary>
        /// <param name="component">The component</param>
        /// <param name="terminal">The terminal</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public static void TerminalWorldPosition(CircuitComponent component, TerminalDefinition terminal, out float x, out float y)
        {
            Rotate(terminal.OffsetX, terminal.OffsetY, component.Rotation, out float ox, out float oy);
            x = component.X + ox;
            y = component.Y + oy;
        }

        /// <summary>
        /// Rotateds the width using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float RotatedWidth(CircuitComponent c)
        {
            int r = ((c.Rotation % 4) + 4) % 4;
            return r % 2 == 0 ? c.Width : c.Height;
        }

        /// <summary>
        /// Rotateds the height using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The float</returns>
        public static float RotatedHeight(CircuitComponent c)
        {
            int r = ((c.Rotation % 4) + 4) % 4;
            return r % 2 == 0 ? c.Height : c.Width;
        }

        /// <summary>
        /// Containses the point using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public static bool ContainsPoint(CircuitComponent c, float x, float y)
        {
            float halfW = RotatedWidth(c) * 0.5f + 4f;
            float halfH = RotatedHeight(c) * 0.5f + 4f;
            return x >= c.X - halfW && x <= c.X + halfW && y >= c.Y - halfH && y <= c.Y + halfH;
        }

        /// <summary>
        /// Builds the orthogonal route using the specified x 1
        /// </summary>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <param name="waypoints">The waypoints</param>
        /// <param name="x2">The </param>
        /// <param name="y2">The </param>
        /// <returns>The ortho</returns>
        public static List<WirePoint> BuildOrthogonalRoute(float x1, float y1, List<WirePoint> waypoints, float x2, float y2)
        {
            List<WirePoint> pts = new List<WirePoint> { new WirePoint(x1, y1) };
            if (waypoints != null) foreach (WirePoint wp in waypoints) pts.Add(new WirePoint(wp.X, wp.Y));
            pts.Add(new WirePoint(x2, y2));
            List<WirePoint> ortho = new List<WirePoint>();
            ortho.Add(pts[0]);
            for (int i = 1; i < pts.Count; i++)
            {
                WirePoint prev = ortho[ortho.Count - 1];
                WirePoint next = pts[i];
                if (Math.Abs(prev.X - next.X) > 0.5f && Math.Abs(prev.Y - next.Y) > 0.5f)
                {
                    if (i == pts.Count - 1 && waypoints != null && waypoints.Count > 0)
                    {
                        ortho.Add(new WirePoint(prev.X, next.Y));
                    }
                    else
                    {
                        ortho.Add(new WirePoint(next.X, prev.Y));
                    }
                }
                ortho.Add(next);
            }
            return ortho;
        }
    }
}
