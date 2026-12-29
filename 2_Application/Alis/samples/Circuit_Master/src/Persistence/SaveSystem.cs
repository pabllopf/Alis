// --------------------------------------------------------------------------
//  File:SaveSystem.cs
//  Alis: CIRCUIT MASTER - project serialization, save slots, progress and validation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Alis.Sample.CircuitMaster
{
    public sealed class ProjectSlotInfo
    {
        public int Slot;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public int ComponentCount;
        public int WireCount;
        public int SubcircuitCount;
        public DateTime Modified;
        public bool Valid;
        public string Error = string.Empty;
    }

    public sealed class CircuitUserSettings
    {
        public float MasterVolume = 55f;
        public bool SoundEnabled = true;
        public float SimulationSpeed = 1f;
        public int GridSize = 24;
        public bool ShowGrid = true;
        public bool ShowSignals = true;
        public bool ShowLabels = true;
        public bool ShowDiagnostics = true;
        public string LastProject = string.Empty;
    }

    public sealed class CircuitProgressData
    {
        public Dictionary<string, int> ChallengeScores = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> CompletedTutorials = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> UnlockedComponents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public CircuitUserSettings Settings = new CircuitUserSettings();

        public CircuitProgressData()
        {
            foreach (ComponentCatalogEntry entry in ComponentCatalog.All) UnlockedComponents.Add(entry.Key);
        }

        public bool IsChallengeCompleted(string id) => ChallengeScores.ContainsKey(id ?? string.Empty);
        public bool IsTutorialCompleted(string id) => CompletedTutorials.Contains(id ?? string.Empty);
        public int GetChallengeScore(string id) => ChallengeScores.TryGetValue(id ?? string.Empty, out int score) ? score : 0;
    }

    public static class ProjectSerializer
    {
        public const string Header = "CIRCUIT_MASTER_PROJECT_V1";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Serialize(CircuitProject project)
        {
            if (project == null) return string.Empty;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Header);
            sb.AppendLine("PROJ|" + Esc(project.Name) + "|" + Esc(project.Description) + "|" +
                          project.NextComponentNumber.ToString(Inv) + "|" + project.NextWireNumber.ToString(Inv) + "|" +
                          project.NextSubcircuitNumber.ToString(Inv));
            WriteComponents(sb, "COMP", null, project.Components);
            WriteWires(sb, "WIRE", null, project.Wires);
            foreach (SubcircuitDefinition def in project.Subcircuits)
            {
                sb.AppendLine("SUB|" + Esc(def.Id) + "|" + Esc(def.Name) + "|" + Esc(def.Description));
                foreach (SubcircuitPort port in def.Ports)
                {
                    sb.AppendLine("SUBPORT|" + Esc(def.Id) + "|" + Esc(port.Name) + "|" + ((int)port.Direction).ToString(Inv) + "|" +
                                  port.Width.ToString(Inv) + "|" + Esc(port.TerminalId));
                }
                WriteComponents(sb, "SUBCOMP", def.Id, def.Components);
                WriteWires(sb, "SUBWIRE", def.Id, def.Wires);
            }
            sb.AppendLine("END");
            return sb.ToString();
        }

        private static void WriteComponents(StringBuilder sb, string tag, string subId, List<CircuitComponent> components)
        {
            foreach (CircuitComponent c in components)
            {
                StringBuilder props = new StringBuilder();
                List<string> keys = new List<string>(c.Properties.Keys);
                keys.Sort(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < keys.Count; i++)
                {
                    if (i > 0) props.Append(';');
                    props.Append(Esc(keys[i])).Append('=').Append(Esc(c.Properties[keys[i]]));
                }
                string prefix = subId == null ? tag + "|" + Esc(c.Id) : tag + "|" + Esc(subId) + "|" + Esc(c.Id);
                sb.AppendLine(prefix + "|" + ((int)c.Kind).ToString(Inv) + "|" + Esc(c.Label) + "|" + Esc(c.GroupId) + "|" +
                              c.X.ToString("R", Inv) + "|" + c.Y.ToString("R", Inv) + "|" + c.Rotation.ToString(Inv) + "|" +
                              c.Width.ToString("R", Inv) + "|" + c.Height.ToString("R", Inv) + "|" +
                              (props.Length == 0 ? "-" : props.ToString()));
            }
        }

        private static void WriteWires(StringBuilder sb, string tag, string subId, List<CircuitWire> wires)
        {
            foreach (CircuitWire w in wires)
            {
                StringBuilder wps = new StringBuilder();
                for (int i = 0; i < w.Waypoints.Count; i++)
                {
                    if (i > 0) wps.Append(';');
                    wps.Append(w.Waypoints[i].X.ToString("R", Inv)).Append(',').Append(w.Waypoints[i].Y.ToString("R", Inv));
                }
                string prefix = subId == null ? tag + "|" + Esc(w.Id) : tag + "|" + Esc(subId) + "|" + Esc(w.Id);
                sb.AppendLine(prefix + "|" + Esc(w.FromTerminalId) + "|" + Esc(w.ToTerminalId) + "|" + Esc(w.Color) + "|" +
                              (wps.Length == 0 ? "-" : wps.ToString()));
            }
        }

        public static CircuitProject Deserialize(string text, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(text))
            {
                error = "Empty project file.";
                return null;
            }
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            if (lines.Length == 0 || lines[0].Trim() != Header)
            {
                error = "Unsupported or corrupted project file header.";
                return null;
            }
            CircuitProject project = new CircuitProject();
            Dictionary<string, SubcircuitDefinition> defs = new Dictionary<string, SubcircuitDefinition>(StringComparer.OrdinalIgnoreCase);
            bool sawEnd = false;
            try
            {
                for (int lineIndex = 1; lineIndex < lines.Length; lineIndex++)
                {
                    string line = lines[lineIndex].Trim();
                    if (line.Length == 0) continue;
                    string[] p = line.Split('|');
                    switch (p[0])
                    {
                        case "END":
                            sawEnd = true;
                            break;
                        case "PROJ":
                            if (p.Length < 6) throw new InvalidDataException("Malformed PROJ line.");
                            project.Name = Unesc(p[1]);
                            project.Description = Unesc(p[2]);
                            project.NextComponentNumber = int.Parse(p[3], Inv);
                            project.NextWireNumber = int.Parse(p[4], Inv);
                            project.NextSubcircuitNumber = int.Parse(p[5], Inv);
                            break;
                        case "COMP":
                            if (p.Length < 11) throw new InvalidDataException("Malformed COMP line.");
                            project.Components.Add(ParseComponent(p, 1));
                            break;
                        case "WIRE":
                            if (p.Length < 6) throw new InvalidDataException("Malformed WIRE line.");
                            project.Wires.Add(ParseWire(p, 1));
                            break;
                        case "SUB":
                            if (p.Length < 4) throw new InvalidDataException("Malformed SUB line.");
                            {
                                SubcircuitDefinition def = new SubcircuitDefinition { Id = Unesc(p[1]), Name = Unesc(p[2]), Description = Unesc(p[3]) };
                                if (defs.ContainsKey(def.Id)) throw new InvalidDataException("Duplicate subcircuit id: " + def.Id);
                                defs[def.Id] = def;
                                project.Subcircuits.Add(def);
                            }
                            break;
                        case "SUBPORT":
                            if (p.Length < 6) throw new InvalidDataException("Malformed SUBPORT line.");
                            {
                                string subId = Unesc(p[1]);
                                if (!defs.TryGetValue(subId, out SubcircuitDefinition def)) throw new InvalidDataException("Port references unknown subcircuit.");
                                int dir = int.Parse(p[3], Inv);
                                if (dir < 0 || dir > 2 || !Enum.IsDefined(typeof(TerminalDirection), dir)) throw new InvalidDataException("Invalid port direction.");
                                int width = int.Parse(p[4], Inv);
                                if (width < 1 || width > 16) throw new InvalidDataException("Invalid port width.");
                                def.Ports.Add(new SubcircuitPort
                                {
                                    Name = Unesc(p[2]), Direction = (TerminalDirection)dir, Width = width, TerminalId = Unesc(p[5])
                                });
                            }
                            break;
                        case "SUBCOMP":
                            if (p.Length < 12) throw new InvalidDataException("Malformed SUBCOMP line.");
                            {
                                string subId = Unesc(p[1]);
                                if (!defs.TryGetValue(subId, out SubcircuitDefinition def)) throw new InvalidDataException("Component references unknown subcircuit.");
                                CircuitComponent c = ParseComponent(p, 2);
                                def.Components.Add(c);
                            }
                            break;
                        case "SUBWIRE":
                            if (p.Length < 7) throw new InvalidDataException("Malformed SUBWIRE line.");
                            {
                                string subId = Unesc(p[1]);
                                if (!defs.TryGetValue(subId, out SubcircuitDefinition def)) throw new InvalidDataException("Wire references unknown subcircuit.");
                                def.Wires.Add(ParseWire(p, 2));
                            }
                            break;
                        default:
                            throw new InvalidDataException("Unknown record: " + p[0]);
                    }
                }
                if (!sawEnd) throw new InvalidDataException("Project file is truncated (missing END).");
                if (project.NextComponentNumber < 1) project.NextComponentNumber = 1;
                if (project.NextWireNumber < 1) project.NextWireNumber = 1;
                if (project.NextSubcircuitNumber < 1) project.NextSubcircuitNumber = 1;
                ValidateIds(project);
                project.RebuildAllTerminals();
                foreach (CircuitWire wire in project.Wires)
                {
                    if (!project.TryFindTerminal(wire.FromTerminalId, out _, out TerminalDefinition a) ||
                        !project.TryFindTerminal(wire.ToTerminalId, out _, out TerminalDefinition b))
                        throw new InvalidDataException("Wire " + wire.Id + " references a missing terminal.");
                    if (a.Width != b.Width) throw new InvalidDataException("Wire " + wire.Id + " has mismatched signal width.");
                }
                foreach (SubcircuitDefinition def in project.Subcircuits)
                {
                    foreach (CircuitWire wire in def.Wires)
                    {
                        if (CircuitGraph.TerminalComponentId(wire.FromTerminalId) == string.Empty) throw new InvalidDataException("Invalid subcircuit wire.");
                    }
                }
                return project;
            }
            catch (Exception ex)
            {
                error = "Invalid project data: " + ex.Message;
                return null;
            }
        }

        private static CircuitComponent ParseComponent(string[] p, int offset)
        {
            string id = Unesc(p[offset]);
            int kindInt = int.Parse(p[offset + 1], Inv);
            if (!Enum.IsDefined(typeof(ComponentKind), kindInt)) throw new InvalidDataException("Unknown component kind: " + kindInt);
            float x = float.Parse(p[offset + 4], Inv);
            float y = float.Parse(p[offset + 5], Inv);
            if (float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(y) || float.IsInfinity(y)) throw new InvalidDataException("Invalid component position.");
            int rotation = int.Parse(p[offset + 6], Inv);
            if (rotation < 0 || rotation > 3) rotation = ((rotation % 4) + 4) % 4;
            float width = float.Parse(p[offset + 7], Inv);
            float height = float.Parse(p[offset + 8], Inv);
            if (width <= 0 || width > 400 || height <= 0 || height > 400) throw new InvalidDataException("Invalid component size.");
            CircuitComponent c = new CircuitComponent
            {
                Id = id, Kind = (ComponentKind)kindInt, Label = Unesc(p[offset + 2]), GroupId = Unesc(p[offset + 3]),
                X = x, Y = y, Rotation = rotation, Width = width, Height = height
            };
            string propsRaw = p[offset + 9];
            if (!string.IsNullOrEmpty(propsRaw) && propsRaw != "-")
            {
                string[] parts = propsRaw.Split(';');
                foreach (string part in parts)
                {
                    int eq = part.IndexOf('=');
                    if (eq <= 0) continue;
                    c.Properties[Unesc(part.Substring(0, eq))] = Unesc(part.Substring(eq + 1));
                }
            }
            return c;
        }

        private static CircuitWire ParseWire(string[] p, int offset)
        {
            CircuitWire w = new CircuitWire
            {
                Id = Unesc(p[offset]), FromTerminalId = Unesc(p[offset + 1]), ToTerminalId = Unesc(p[offset + 2]),
                Color = Unesc(p[offset + 3])
            };
            string raw = p[offset + 4];
            if (!string.IsNullOrEmpty(raw) && raw != "-")
            {
                foreach (string item in raw.Split(';'))
                {
                    string[] xy = item.Split(',');
                    if (xy.Length != 2) throw new InvalidDataException("Malformed wire waypoint.");
                    float x = float.Parse(xy[0], Inv);
                    float y = float.Parse(xy[1], Inv);
                    if (float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(y) || float.IsInfinity(y)) throw new InvalidDataException("Invalid wire waypoint.");
                    w.Waypoints.Add(new WirePoint(x, y));
                }
            }
            return w;
        }

        private static void ValidateIds(CircuitProject project)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CircuitComponent c in project.Components)
            {
                if (string.IsNullOrEmpty(c.Id) || !ids.Add(c.Id)) throw new InvalidDataException("Duplicate or empty component id: " + c.Id);
            }
            HashSet<string> wireIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CircuitWire w in project.Wires)
            {
                if (string.IsNullOrEmpty(w.Id) || !wireIds.Add(w.Id)) throw new InvalidDataException("Duplicate or empty wire id: " + w.Id);
            }
        }

        private static string Esc(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Replace("\\", "\\\\").Replace("|", "\\p").Replace(";", "\\s").Replace("=", "\\e")
                .Replace("\r", "\\r").Replace("\n", "\\n");
        }

        private static string Unesc(string value)
        {
            if (string.IsNullOrEmpty(value) || value.IndexOf('\\') < 0) return value ?? string.Empty;
            StringBuilder sb = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '\\' && i + 1 < value.Length)
                {
                    char n = value[++i];
                    switch (n)
                    {
                        case 'p': sb.Append('|'); break;
                        case 's': sb.Append(';'); break;
                        case 'e': sb.Append('='); break;
                        case 'r': sb.Append('\r'); break;
                        case 'n': sb.Append('\n'); break;
                        case '\\': sb.Append('\\'); break;
                        default: sb.Append(n); break;
                    }
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }
    }

    public static class SaveManager
    {
        public static string GetDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Path.GetTempPath();
            return Path.Combine(root, "CircuitMaster", "Projects");
        }

        public static string ProjectPath(string directory, int slot)
        {
            if (string.IsNullOrWhiteSpace(directory)) directory = GetDefaultDirectory();
            return Path.Combine(directory, "project_slot" + Math.Max(1, slot) + ".cmp");
        }

        public static bool SaveProject(string directory, int slot, CircuitProject project, out string error)
        {
            error = string.Empty;
            try
            {
                if (project == null) { error = "No project to save."; return false; }
                string path = ProjectPath(directory, slot);
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, ProjectSerializer.Serialize(project), Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                error = "Save failed: " + ex.Message;
                return false;
            }
        }

        public static CircuitProject LoadProject(string directory, int slot, out string error)
        {
            error = string.Empty;
            string path = ProjectPath(directory, slot);
            if (!File.Exists(path))
            {
                error = "Save slot is empty.";
                return null;
            }
            try
            {
                return ProjectSerializer.Deserialize(File.ReadAllText(path, Encoding.UTF8), out error);
            }
            catch (Exception ex)
            {
                error = "Load failed: " + ex.Message;
                return null;
            }
        }

        public static bool HasProject(string directory, int slot) => File.Exists(ProjectPath(directory, slot));

        public static List<ProjectSlotInfo> ListSlots(string directory, int count = 3)
        {
            List<ProjectSlotInfo> list = new List<ProjectSlotInfo>();
            for (int slot = 1; slot <= count; slot++)
            {
                string path = ProjectPath(directory, slot);
                ProjectSlotInfo info = new ProjectSlotInfo { Slot = slot };
                if (!File.Exists(path)) { info.Valid = false; info.Error = "Empty"; list.Add(info); continue; }
                try
                {
                    info.Modified = File.GetLastWriteTime(path);
                    CircuitProject p = ProjectSerializer.Deserialize(File.ReadAllText(path, Encoding.UTF8), out string error);
                    if (p == null) { info.Valid = false; info.Error = error; }
                    else
                    {
                        info.Valid = true; info.Name = p.Name; info.Description = p.Description;
                        info.ComponentCount = p.Components.Count; info.WireCount = p.Wires.Count; info.SubcircuitCount = p.Subcircuits.Count;
                    }
                }
                catch (Exception ex)
                {
                    info.Valid = false; info.Error = ex.Message;
                }
                list.Add(info);
            }
            return list;
        }

        public static string ProgressPath(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) directory = GetDefaultDirectory();
            return Path.Combine(directory, "progress.sav");
        }

        public static bool SaveProgress(string directory, CircuitProgressData progress, out string error)
        {
            error = string.Empty;
            try
            {
                if (progress == null) { error = "No progress to save."; return false; }
                string path = ProgressPath(directory);
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("CIRCUIT_MASTER_PROGRESS_V1");
                CircuitUserSettings st = progress.Settings;
                sb.AppendLine("SETTINGS|" + st.MasterVolume.ToString("R", CultureInfo.InvariantCulture) + "|" + (st.SoundEnabled ? "1" : "0") + "|" +
                              st.SimulationSpeed.ToString("R", CultureInfo.InvariantCulture) + "|" + st.GridSize + "|" +
                              (st.ShowGrid ? "1" : "0") + "|" + (st.ShowSignals ? "1" : "0") + "|" + (st.ShowLabels ? "1" : "0") + "|" +
                              (st.ShowDiagnostics ? "1" : "0") + "|" + Convert.ToBase64String(Encoding.UTF8.GetBytes(st.LastProject ?? string.Empty)));
                foreach (KeyValuePair<string, int> pair in progress.ChallengeScores)
                    sb.AppendLine("CHALLENGE|" + Convert.ToBase64String(Encoding.UTF8.GetBytes(pair.Key)) + "|" + pair.Value);
                foreach (string id in progress.CompletedTutorials)
                    sb.AppendLine("TUTORIAL|" + Convert.ToBase64String(Encoding.UTF8.GetBytes(id)));
                foreach (string id in progress.UnlockedComponents)
                    sb.AppendLine("UNLOCK|" + Convert.ToBase64String(Encoding.UTF8.GetBytes(id)));
                sb.AppendLine("END");
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                error = "Progress save failed: " + ex.Message;
                return false;
            }
        }

        public static CircuitProgressData LoadProgress(string directory, out string error)
        {
            error = string.Empty;
            CircuitProgressData data = new CircuitProgressData();
            string path = ProgressPath(directory);
            if (!File.Exists(path)) return data;
            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length == 0 || lines[0].Trim() != "CIRCUIT_MASTER_PROGRESS_V1")
                {
                    error = "Unsupported progress file header.";
                    return data;
                }
                for (int i = 1; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0) continue;
                    string[] p = line.Split('|');
                    switch (p[0])
                    {
                        case "SETTINGS":
                            if (p.Length >= 10)
                            {
                                data.Settings.MasterVolume = float.Parse(p[1], CultureInfo.InvariantCulture);
                                data.Settings.SoundEnabled = p[2] == "1";
                                data.Settings.SimulationSpeed = float.Parse(p[3], CultureInfo.InvariantCulture);
                                data.Settings.GridSize = Math.Max(8, Math.Min(64, int.Parse(p[4], CultureInfo.InvariantCulture)));
                                data.Settings.ShowGrid = p[5] == "1";
                                data.Settings.ShowSignals = p[6] == "1";
                                data.Settings.ShowLabels = p[7] == "1";
                                data.Settings.ShowDiagnostics = p[8] == "1";
                                data.Settings.LastProject = Encoding.UTF8.GetString(Convert.FromBase64String(p[9]));
                            }
                            break;
                        case "CHALLENGE":
                            if (p.Length >= 3)
                            {
                                string id = Encoding.UTF8.GetString(Convert.FromBase64String(p[1]));
                                data.ChallengeScores[id] = int.Parse(p[2], CultureInfo.InvariantCulture);
                            }
                            break;
                        case "TUTORIAL":
                            if (p.Length >= 2) data.CompletedTutorials.Add(Encoding.UTF8.GetString(Convert.FromBase64String(p[1])));
                            break;
                        case "UNLOCK":
                            if (p.Length >= 2) data.UnlockedComponents.Add(Encoding.UTF8.GetString(Convert.FromBase64String(p[1])));
                            break;
                    }
                }
                return data;
            }
            catch (Exception ex)
            {
                error = "Progress load failed: " + ex.Message;
                return new CircuitProgressData();
            }
        }
    }
}
