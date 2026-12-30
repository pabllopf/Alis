// --------------------------------------------------------------------------
//  File:CircuitGraph.cs
//  Alis: CIRCUIT MASTER - circuit graph, connections, subcircuits and clipboard
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The circuit clipboard class
    /// </summary>
    public sealed class CircuitClipboard
    {
        /// <summary>
        /// The circuit component
        /// </summary>
        public List<CircuitComponent> Components = new List<CircuitComponent>();
        /// <summary>
        /// The circuit wire
        /// </summary>
        public List<CircuitWire> Wires = new List<CircuitWire>();
        /// <summary>
        /// Gets the value of the has data
        /// </summary>
        public bool HasData => Components.Count > 0;
    }

    /// <summary>
    /// The circuit graph class
    /// </summary>
    public static class CircuitGraph
    {
        /// <summary>
        /// Finds the component using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="id">The id</param>
        /// <returns>The circuit component</returns>
        public static CircuitComponent FindComponent(this CircuitProject project, string id)
        {
            if (project == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < project.Components.Count; i++) if (project.Components[i].Id == id) return project.Components[i];
            return null;
        }

        /// <summary>
        /// Finds the wire using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="id">The id</param>
        /// <returns>The circuit wire</returns>
        public static CircuitWire FindWire(this CircuitProject project, string id)
        {
            if (project == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < project.Wires.Count; i++) if (project.Wires[i].Id == id) return project.Wires[i];
            return null;
        }

        /// <summary>
        /// Finds the subcircuit using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="id">The id</param>
        /// <returns>The subcircuit definition</returns>
        public static SubcircuitDefinition FindSubcircuit(this CircuitProject project, string id)
        {
            if (project == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < project.Subcircuits.Count; i++) if (project.Subcircuits[i].Id == id) return project.Subcircuits[i];
            return null;
        }

        /// <summary>
        /// Tries the find terminal using the specified component
        /// </summary>
        /// <param name="component">The component</param>
        /// <param name="terminalId">The terminal id</param>
        /// <param name="terminal">The terminal</param>
        /// <returns>The bool</returns>
        public static bool TryFindTerminal(CircuitComponent component, string terminalId, out TerminalDefinition terminal)
        {
            terminal = null;
            if (component == null || string.IsNullOrEmpty(terminalId)) return false;
            string prefix = component.Id + ".";
            if (!terminalId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            string name = terminalId.Substring(prefix.Length);
            terminal = component.FindTerminal(name);
            return terminal != null;
        }

        /// <summary>
        /// Tries the find terminal using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="terminalId">The terminal id</param>
        /// <param name="component">The component</param>
        /// <param name="terminal">The terminal</param>
        /// <returns>The bool</returns>
        public static bool TryFindTerminal(this CircuitProject project, string terminalId, out CircuitComponent component, out TerminalDefinition terminal)
        {
            component = null;
            terminal = null;
            if (project == null || string.IsNullOrEmpty(terminalId)) return false;
            int dot = terminalId.IndexOf('.');
            if (dot <= 0) return false;
            string compId = terminalId.Substring(0, dot);
            component = project.FindComponent(compId);
            if (component == null) return false;
            return TryFindTerminal(component, terminalId, out terminal);
        }

        /// <summary>
        /// Nexts the component id using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="prefix">The prefix</param>
        /// <returns>The string</returns>
        public static string NextComponentId(this CircuitProject project, string prefix = "u")
        {
            return prefix + project.NextComponentNumber++;
        }

        /// <summary>
        /// Nexts the wire id using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <returns>The string</returns>
        public static string NextWireId(this CircuitProject project)
        {
            return "w" + project.NextWireNumber++;
        }

        /// <summary>
        /// Adds the component using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="catalogKey">The catalog key</param>
        /// <param name="properties">The properties</param>
        /// <returns>The </returns>
        public static CircuitComponent AddComponent(this CircuitProject project, ComponentKind kind, float x, float y,
            string catalogKey = null, Dictionary<string, string> properties = null)
        {
            CircuitComponent c = ComponentFactory.Create(kind, project.NextComponentId(), x, y, project, catalogKey, properties);
            project.Components.Add(c);
            return c;
        }

        /// <summary>
        /// Adds the custom subcircuit using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="subcircuitId">The subcircuit id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The </returns>
        public static CircuitComponent AddCustomSubcircuit(this CircuitProject project, string subcircuitId, float x, float y)
        {
            SubcircuitDefinition def = project.FindSubcircuit(subcircuitId);
            if (def == null) return null;
            Dictionary<string, string> props = new Dictionary<string, string> { ["SubcircuitId"] = subcircuitId };
            CircuitComponent c = ComponentFactory.Create(ComponentKind.CustomSubcircuit, project.NextComponentId(), x, y, project, null, props);
            c.Label = def.Name;
            project.Components.Add(c);
            return c;
        }

        /// <summary>
        /// Removes the component using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="componentId">The component id</param>
        public static void RemoveComponent(this CircuitProject project, string componentId)
        {
            CircuitComponent c = project.FindComponent(componentId);
            if (c == null) return;
            string prefix = componentId + ".";
            project.Components.Remove(c);
            project.Wires.RemoveAll(w => w.FromTerminalId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                                         w.ToTerminalId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Removes the wire using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="wireId">The wire id</param>
        public static void RemoveWire(this CircuitProject project, string wireId)
        {
            project.Wires.RemoveAll(w => w.Id == wireId);
        }

        /// <summary>
        /// Validates the connection using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="fromTerminalId">The from terminal id</param>
        /// <param name="toTerminalId">The to terminal id</param>
        /// <returns>The connection result</returns>
        public static ConnectionResult ValidateConnection(this CircuitProject project, string fromTerminalId, string toTerminalId)
        {
            if (!project.TryFindTerminal(fromTerminalId, out CircuitComponent a, out TerminalDefinition ta))
                return ConnectionResult.Fail("Source terminal does not exist.");
            if (!project.TryFindTerminal(toTerminalId, out CircuitComponent b, out TerminalDefinition tb))
                return ConnectionResult.Fail("Target terminal does not exist.");
            if (string.Equals(fromTerminalId, toTerminalId, StringComparison.OrdinalIgnoreCase))
                return ConnectionResult.Fail("A terminal cannot be connected to itself.");
            if (ta.Direction == TerminalDirection.Output && tb.Direction == TerminalDirection.Output)
                return ConnectionResult.Fail("Cannot connect two output terminals together.");
            if (ta.Direction == TerminalDirection.Input && tb.Direction == TerminalDirection.Input)
                return ConnectionResult.Fail("Cannot connect two input terminals together.");
            if (ta.Width != tb.Width)
                return ConnectionResult.Fail("Signal width mismatch: " + ta.Width + "-bit to " + tb.Width + "-bit.");
            for (int i = 0; i < project.Wires.Count; i++)
            {
                CircuitWire w = project.Wires[i];
                bool same = (string.Equals(w.FromTerminalId, fromTerminalId, StringComparison.OrdinalIgnoreCase) &&
                             string.Equals(w.ToTerminalId, toTerminalId, StringComparison.OrdinalIgnoreCase)) ||
                            (string.Equals(w.FromTerminalId, toTerminalId, StringComparison.OrdinalIgnoreCase) &&
                             string.Equals(w.ToTerminalId, fromTerminalId, StringComparison.OrdinalIgnoreCase));
                if (same) return ConnectionResult.Fail("A wire already connects these terminals.");
            }
            return ConnectionResult.Ok();
        }

        /// <summary>
        /// Connects the project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="fromTerminalId">The from terminal id</param>
        /// <param name="toTerminalId">The to terminal id</param>
        /// <param name="color">The color</param>
        /// <param name="waypoints">The waypoints</param>
        /// <returns>The connection result</returns>
        public static ConnectionResult Connect(this CircuitProject project, string fromTerminalId, string toTerminalId,
            string color = "#ffb347", List<WirePoint> waypoints = null)
        {
            ConnectionResult validation = project.ValidateConnection(fromTerminalId, toTerminalId);
            if (!validation.Success) return validation;
            if (!project.TryFindTerminal(fromTerminalId, out _, out TerminalDefinition ta)) return ConnectionResult.Fail("Source terminal missing.");
            if (!project.TryFindTerminal(toTerminalId, out _, out TerminalDefinition tb)) return ConnectionResult.Fail("Target terminal missing.");
            // Store wires from output -> input regardless of drag direction.
            string outputId = ta.Direction == TerminalDirection.Output ? fromTerminalId : toTerminalId;
            string inputId = ta.Direction == TerminalDirection.Output ? toTerminalId : fromTerminalId;
            CircuitWire wire = new CircuitWire
            {
                Id = project.NextWireId(), FromTerminalId = outputId, ToTerminalId = inputId,
                Color = string.IsNullOrEmpty(color) ? "#ffb347" : color
            };
            if (waypoints != null) foreach (WirePoint wp in waypoints) wire.Waypoints.Add(new WirePoint(wp.X, wp.Y));
            project.Wires.Add(wire);
            return ConnectionResult.Ok(wire.Id);
        }

        /// <summary>
        /// Disconnects the project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="wireId">The wire id</param>
        /// <returns>The bool</returns>
        public static bool Disconnect(this CircuitProject project, string wireId)
        {
            int before = project.Wires.Count;
            project.Wires.RemoveAll(w => w.Id == wireId);
            return project.Wires.Count != before;
        }

        /// <summary>
        /// Prunes the invalid wires using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <returns>The removed</returns>
        public static int PruneInvalidWires(this CircuitProject project)
        {
            int removed = 0;
            for (int i = project.Wires.Count - 1; i >= 0; i--)
            {
                CircuitWire w = project.Wires[i];
                if (!project.TryFindTerminal(w.FromTerminalId, out _, out _) || !project.TryFindTerminal(w.ToTerminalId, out _, out _) ||
                    w.FromTerminalId == w.ToTerminalId)
                {
                    project.Wires.RemoveAt(i);
                    removed++;
                }
            }
            return removed;
        }

        /// <summary>
        /// Rebuilds the component terminals using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="componentId">The component id</param>
        public static void RebuildComponentTerminals(this CircuitProject project, string componentId)
        {
            CircuitComponent c = project.FindComponent(componentId);
            if (c == null) return;
            ComponentFactory.RebuildTerminals(c, project);
            project.PruneInvalidWires();
        }

        /// <summary>
        /// Rebuilds the all terminals using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        public static void RebuildAllTerminals(this CircuitProject project)
        {
            for (int i = 0; i < project.Components.Count; i++) ComponentFactory.RebuildTerminals(project.Components[i], project);
            for (int s = 0; s < project.Subcircuits.Count; s++)
            {
                SubcircuitDefinition def = project.Subcircuits[s];
                for (int i = 0; i < def.Components.Count; i++) ComponentFactory.RebuildTerminals(def.Components[i], project);
            }
            project.PruneInvalidWires();
        }

        /// <summary>
        /// Groups the components using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="componentIds">The component ids</param>
        /// <param name="groupId">The group id</param>
        public static void GroupComponents(this CircuitProject project, IEnumerable<string> componentIds, string groupId)
        {
            HashSet<string> set = new HashSet<string>(componentIds ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            foreach (CircuitComponent c in project.Components)
            {
                if (set.Contains(c.Id)) c.GroupId = groupId ?? string.Empty;
            }
        }

        /// <summary>
        /// Clones the components using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <returns>The list</returns>
        public static List<CircuitComponent> CloneComponents(IEnumerable<CircuitComponent> source)
        {
            List<CircuitComponent> list = new List<CircuitComponent>();
            foreach (CircuitComponent c in source)
            {
                CircuitComponent copy = new CircuitComponent
                {
                    Id = c.Id, Kind = c.Kind, X = c.X, Y = c.Y, Rotation = c.Rotation, Width = c.Width, Height = c.Height,
                    Label = c.Label, GroupId = c.GroupId
                };
                foreach (KeyValuePair<string, string> pair in c.Properties) copy.Properties[pair.Key] = pair.Value;
                foreach (TerminalDefinition t in c.Terminals)
                {
                    copy.Terminals.Add(new TerminalDefinition
                    {
                        Id = t.Id, Name = t.Name, Direction = t.Direction, Kind = t.Kind, Width = t.Width,
                        OffsetX = t.OffsetX, OffsetY = t.OffsetY, OwnerComponentId = t.OwnerComponentId
                    });
                }
                list.Add(copy);
            }
            return list;
        }

        /// <summary>
        /// Clones the wires using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <returns>The list</returns>
        public static List<CircuitWire> CloneWires(IEnumerable<CircuitWire> source)
        {
            List<CircuitWire> list = new List<CircuitWire>();
            foreach (CircuitWire w in source)
            {
                CircuitWire copy = new CircuitWire { Id = w.Id, FromTerminalId = w.FromTerminalId, ToTerminalId = w.ToTerminalId, Color = w.Color };
                foreach (WirePoint p in w.Waypoints) copy.Waypoints.Add(new WirePoint(p.X, p.Y));
                list.Add(copy);
            }
            return list;
        }

        /// <summary>
        /// Clones the project
        /// </summary>
        /// <param name="project">The project</param>
        /// <returns>The copy</returns>
        public static CircuitProject Clone(this CircuitProject project)
        {
            CircuitProject copy = new CircuitProject
            {
                Name = project.Name, Description = project.Description,
                NextComponentNumber = project.NextComponentNumber, NextWireNumber = project.NextWireNumber,
                NextSubcircuitNumber = project.NextSubcircuitNumber
            };
            copy.Components = CloneComponents(project.Components);
            copy.Wires = CloneWires(project.Wires);
            foreach (SubcircuitDefinition def in project.Subcircuits)
            {
                SubcircuitDefinition d = new SubcircuitDefinition { Id = def.Id, Name = def.Name, Description = def.Description };
                d.Components = CloneComponents(def.Components);
                d.Wires = CloneWires(def.Wires);
                foreach (SubcircuitPort port in def.Ports)
                    d.Ports.Add(new SubcircuitPort { Name = port.Name, Direction = port.Direction, Width = port.Width, TerminalId = port.TerminalId });
                copy.Subcircuits.Add(d);
            }
            return copy;
        }

        /// <summary>
        /// Copies the from using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="source">The source</param>
        public static void CopyFrom(this CircuitProject target, CircuitProject source)
        {
            target.Name = source.Name;
            target.Description = source.Description;
            target.NextComponentNumber = source.NextComponentNumber;
            target.NextWireNumber = source.NextWireNumber;
            target.NextSubcircuitNumber = source.NextSubcircuitNumber;
            target.Components = CloneComponents(source.Components);
            target.Wires = CloneWires(source.Wires);
            target.Subcircuits.Clear();
            foreach (SubcircuitDefinition def in source.Subcircuits)
            {
                SubcircuitDefinition d = new SubcircuitDefinition { Id = def.Id, Name = def.Name, Description = def.Description };
                d.Components = CloneComponents(def.Components);
                d.Wires = CloneWires(def.Wires);
                foreach (SubcircuitPort port in def.Ports)
                    d.Ports.Add(new SubcircuitPort { Name = port.Name, Direction = port.Direction, Width = port.Width, TerminalId = port.TerminalId });
                target.Subcircuits.Add(d);
            }
        }

        /// <summary>
        /// Copies the selection using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="componentIds">The component ids</param>
        /// <returns>The clip</returns>
        public static CircuitClipboard CopySelection(this CircuitProject project, IEnumerable<string> componentIds)
        {
            CircuitClipboard clip = new CircuitClipboard();
            HashSet<string> ids = new HashSet<string>(componentIds ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            HashSet<string> terminalPrefixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string id in ids) terminalPrefixes.Add(id + ".");
            foreach (CircuitComponent c in project.Components) if (ids.Contains(c.Id)) clip.Components.AddRange(CloneComponents(new[] { c }));
            foreach (CircuitWire w in project.Wires)
            {
                bool a = false, b = false;
                foreach (string p in terminalPrefixes) { if (w.FromTerminalId.StartsWith(p, StringComparison.OrdinalIgnoreCase)) a = true; if (w.ToTerminalId.StartsWith(p, StringComparison.OrdinalIgnoreCase)) b = true; }
                if (a && b) clip.Wires.AddRange(CloneWires(new[] { w }));
            }
            return clip;
        }

        /// <summary>
        /// Copies the container using the specified components
        /// </summary>
        /// <param name="components">The components</param>
        /// <param name="wires">The wires</param>
        /// <param name="componentIds">The component ids</param>
        /// <returns>The circuit clipboard</returns>
        public static CircuitClipboard CopyContainer(IList<CircuitComponent> components, IList<CircuitWire> wires, IEnumerable<string> componentIds)
        {
            CircuitProject temp = new CircuitProject();
            if (components != null) temp.Components.AddRange(components);
            if (wires != null) temp.Wires.AddRange(wires);
            return temp.CopySelection(componentIds);
        }

        /// <summary>
        /// Pastes the clipboard using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="clipboard">The clipboard</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="definitionsSource">The definitions source</param>
        /// <returns>The added</returns>
        public static List<string> PasteClipboard(this CircuitProject project, CircuitClipboard clipboard, float dx, float dy,
            CircuitProject definitionsSource = null)
        {
            List<string> added = new List<string>();
            if (clipboard == null || !clipboard.HasData) return added;
            Dictionary<string, string> idMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            CircuitProject defs = definitionsSource ?? project;
            foreach (CircuitComponent src in clipboard.Components)
            {
                string newId = project.NextComponentId();
                idMap[src.Id] = newId;
                CircuitComponent copy = new CircuitComponent
                {
                    Id = newId, Kind = src.Kind, X = src.X + dx, Y = src.Y + dy, Rotation = src.Rotation,
                    Width = src.Width, Height = src.Height, Label = src.Label, GroupId = src.GroupId
                };
                foreach (KeyValuePair<string, string> pair in src.Properties) copy.Properties[pair.Key] = pair.Value;
                ComponentFactory.RebuildTerminals(copy, defs);
                project.Components.Add(copy);
                added.Add(newId);
            }
            foreach (CircuitWire src in clipboard.Wires)
            {
                string fromOld = src.FromTerminalId;
                string toOld = src.ToTerminalId;
                int dotFrom = fromOld.IndexOf('.');
                int dotTo = toOld.IndexOf('.');
                if (dotFrom <= 0 || dotTo <= 0) continue;
                string compFrom = fromOld.Substring(0, dotFrom);
                string compTo = toOld.Substring(0, dotTo);
                if (!idMap.TryGetValue(compFrom, out string newFromComp) || !idMap.TryGetValue(compTo, out string newToComp)) continue;
                project.Connect(newFromComp + fromOld.Substring(dotFrom), newToComp + toOld.Substring(dotTo), src.Color, src.Waypoints);
            }
            return added;
        }

        /// <summary>
        /// Duplicates the selection using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="componentIds">The component ids</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="definitionsSource">The definitions source</param>
        /// <returns>A list of string</returns>
        public static List<string> DuplicateSelection(this CircuitProject project, IEnumerable<string> componentIds, float dx, float dy,
            CircuitProject definitionsSource = null)
        {
            CircuitClipboard clip = project.CopySelection(componentIds);
            return project.PasteClipboard(clip, dx, dy, definitionsSource);
        }

        /// <summary>
        /// Creates the subcircuit from selection using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="componentIds">The component ids</param>
        /// <param name="name">The name</param>
        /// <param name="customComponentId">The custom component id</param>
        /// <returns>The connection result</returns>
        public static ConnectionResult CreateSubcircuitFromSelection(this CircuitProject project, IEnumerable<string> componentIds,
            string name, out string customComponentId)
        {
            customComponentId = string.Empty;
            HashSet<string> selected = new HashSet<string>(componentIds ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            List<CircuitComponent> selectedComponents = new List<CircuitComponent>();
            foreach (CircuitComponent c in project.Components) if (selected.Contains(c.Id)) selectedComponents.Add(c);
            if (selectedComponents.Count == 0) return ConnectionResult.Fail("Select at least one component to create a subcircuit.");

            string defId = "sub" + project.NextSubcircuitNumber++;
            string subName = string.IsNullOrWhiteSpace(name) ? "Subcircuit " + project.NextSubcircuitNumber : name.Trim();
            SubcircuitDefinition def = new SubcircuitDefinition { Id = defId, Name = subName };
            def.Components = CloneComponents(selectedComponents);

            List<CircuitWire> internalWires = new List<CircuitWire>();
            List<CircuitWire> crossingWires = new List<CircuitWire>();
            foreach (CircuitWire w in project.Wires)
            {
                bool fromInside = selected.Contains(TerminalComponentId(w.FromTerminalId));
                bool toInside = selected.Contains(TerminalComponentId(w.ToTerminalId));
                if (fromInside && toInside) internalWires.Add(w);
                else if (fromInside || toInside) crossingWires.Add(w);
            }
            def.Wires = CloneWires(internalWires);

            Dictionary<string, SubcircuitPort> portByTerminal = new Dictionary<string, SubcircuitPort>(StringComparer.OrdinalIgnoreCase);
            int inCount = 0, outCount = 0;
            foreach (CircuitWire w in crossingWires)
            {
                string insideTerminal = selected.Contains(TerminalComponentId(w.FromTerminalId)) ? w.FromTerminalId : w.ToTerminalId;
                if (portByTerminal.ContainsKey(insideTerminal)) continue;
                if (!project.TryFindTerminal(insideTerminal, out _, out TerminalDefinition t)) continue;
                string portName = t.Direction == TerminalDirection.Input ? "IN" + inCount++ : "OUT" + outCount++;
                SubcircuitPort port = new SubcircuitPort
                {
                    Name = portName, Direction = t.Direction, Width = t.Width, TerminalId = insideTerminal
                };
                def.Ports.Add(port);
                portByTerminal[insideTerminal] = port;
            }
            project.Subcircuits.Add(def);

            float avgX = 0f, avgY = 0f;
            foreach (CircuitComponent c in selectedComponents) { avgX += c.X; avgY += c.Y; }
            avgX /= selectedComponents.Count; avgY /= selectedComponents.Count;

            CircuitComponent custom = project.AddCustomSubcircuit(defId, avgX, avgY);
            if (custom == null) return ConnectionResult.Fail("Could not create custom component.");
            customComponentId = custom.Id;

            // Retarget crossing wires from internal terminals to the new custom component terminals.
            foreach (CircuitWire w in crossingWires)
            {
                string fromComp = TerminalComponentId(w.FromTerminalId);
                string toComp = TerminalComponentId(w.ToTerminalId);
                if (selected.Contains(fromComp) && portByTerminal.TryGetValue(w.FromTerminalId, out SubcircuitPort fp))
                    w.FromTerminalId = custom.Id + "." + fp.Name;
                if (selected.Contains(toComp) && portByTerminal.TryGetValue(w.ToTerminalId, out SubcircuitPort tp))
                    w.ToTerminalId = custom.Id + "." + tp.Name;
            }
            foreach (CircuitWire w in internalWires) project.Wires.Remove(w);
            foreach (CircuitComponent c in selectedComponents) project.Components.Remove(c);
            project.RebuildComponentTerminals(custom.Id);
            return ConnectionResult.Ok(custom.Id);
        }

        /// <summary>
        /// Terminals the component id using the specified terminal id
        /// </summary>
        /// <param name="terminalId">The terminal id</param>
        /// <returns>The string</returns>
        public static string TerminalComponentId(string terminalId)
        {
            if (string.IsNullOrEmpty(terminalId)) return string.Empty;
            int dot = terminalId.IndexOf('.');
            return dot <= 0 ? string.Empty : terminalId.Substring(0, dot);
        }

        /// <summary>
        /// Counts the components of kind using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="kind">The kind</param>
        /// <returns>The count</returns>
        public static int CountComponentsOfKind(this CircuitProject project, ComponentKind kind)
        {
            int count = 0;
            for (int i = 0; i < project.Components.Count; i++) if (project.Components[i].Kind == kind) count++;
            return count;
        }
    }
}
