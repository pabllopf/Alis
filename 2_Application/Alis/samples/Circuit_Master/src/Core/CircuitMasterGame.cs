// --------------------------------------------------------------------------
//  File:CircuitMasterGame.cs
//  Alis: CIRCUIT MASTER - game state, editor commands, simulation control and progress
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.CircuitMaster
{
    public sealed class CircuitMasterGame
    {
        public const float DesignWidth = 1280f;
        public const float DesignHeight = 720f;

        public GameScreen Screen { get; set; } = GameScreen.MainMenu;
        public CircuitProject Project { get; private set; } = new CircuitProject();
        public string EditingSubcircuitId { get; private set; } = string.Empty;
        public CircuitSimulation Simulation { get; private set; }
        public UndoRedoSystem UndoRedo { get; } = new UndoRedoSystem();
        public CircuitClipboard Clipboard { get; private set; } = new CircuitClipboard();
        public CircuitProgressData Progress { get; private set; } = new CircuitProgressData();
        public CircuitUserSettings Settings => Progress.Settings;
        public string SaveDirectory { get; set; } = SaveManager.GetDefaultDirectory();
        public EditorTool Tool { get; set; } = EditorTool.Select;
        public HashSet<string> SelectedComponents { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> SelectedWires { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public string ProbeTerminalId { get; set; } = string.Empty;
        public string SelectedCatalogKey { get; set; } = string.Empty;
        public bool SubcircuitReadOnly => !string.IsNullOrEmpty(EditingSubcircuitId);
        public List<string> ConsoleLog { get; } = new List<string>();
        public List<CircuitDiagnostic> Diagnostics { get; private set; } = new List<CircuitDiagnostic>();
        public ChallengeDefinition ActiveChallenge { get; private set; }
        public ChallengeEvaluation LastEvaluation { get; private set; }
        public float ChallengeTime { get; private set; }
        public TutorialDefinition ActiveTutorial { get; private set; }
        public int TutorialStep { get; private set; }
        public Oscilloscope Oscilloscope { get; } = new Oscilloscope();
        public HashSet<string> Favorites { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public string StatusMessage { get; private set; } = string.Empty;
        public float StatusTimer { get; private set; }
        public int LastSavedSlot { get; private set; }
        public string SearchText { get; set; } = string.Empty;

        public IList<CircuitComponent> CurrentComponents
        {
            get
            {
                SubcircuitDefinition def = CurrentSubcircuit;
                return def != null ? (IList<CircuitComponent>)def.Components : Project.Components;
            }
        }

        public IList<CircuitWire> CurrentWires
        {
            get
            {
                SubcircuitDefinition def = CurrentSubcircuit;
                return def != null ? (IList<CircuitWire>)def.Wires : Project.Wires;
            }
        }

        public SubcircuitDefinition CurrentSubcircuit => Project.FindSubcircuit(EditingSubcircuitId);

        public CircuitMasterGame()
        {
            Simulation = new CircuitSimulation(Project, BuildSimulationSettings());
            LoadProgress();
            AddLog("CIRCUIT MASTER ready. Build, simulate and measure digital circuits.");
        }

        private SimulationSettings BuildSimulationSettings()
        {
            SimulationSettings s = new SimulationSettings
            {
                Speed = Math.Max(0.1f, Settings.SimulationSpeed),
                GridSize = Math.Max(8, Settings.GridSize),
                ShowGrid = Settings.ShowGrid,
                ShowSignals = Settings.ShowSignals,
                ShowLabels = Settings.ShowLabels,
                ShowDiagnostics = Settings.ShowDiagnostics,
                CaptureHistory = true,
                Paused = false
            };
            return s;
        }

        public void ApplyUserSettings()
        {
            if (Simulation == null) return;
            Simulation.Settings.Speed = Math.Max(0.1f, Settings.SimulationSpeed);
            Simulation.Settings.GridSize = Math.Max(8, Settings.GridSize);
            Simulation.Settings.ShowGrid = Settings.ShowGrid;
            Simulation.Settings.ShowSignals = Settings.ShowSignals;
            Simulation.Settings.ShowLabels = Settings.ShowLabels;
            Simulation.Settings.ShowDiagnostics = Settings.ShowDiagnostics;
        }

        public void LoadProgress()
        {
            CircuitProgressData data = SaveManager.LoadProgress(SaveDirectory, out _);
            if (data != null) Progress = data;
            ApplyUserSettings();
        }

        public bool SaveProgress()
        {
            return SaveManager.SaveProgress(SaveDirectory, Progress, out _);
        }

        public void ShowStatus(string message)
        {
            StatusMessage = message ?? string.Empty;
            StatusTimer = 3.2f;
            if (!string.IsNullOrEmpty(message)) AddLog(message);
        }

        public void AddLog(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            ConsoleLog.Add(message);
            while (ConsoleLog.Count > 120) ConsoleLog.RemoveAt(0);
        }

        public void NewProject(string name = "New Project")
        {
            Project = new CircuitProject { Name = string.IsNullOrWhiteSpace(name) ? "New Project" : name.Trim() };
            EditingSubcircuitId = string.Empty;
            ClearSelection();
            ProbeTerminalId = string.Empty;
            Clipboard = new CircuitClipboard();
            UndoRedo.Clear();
            ActiveChallenge = null;
            LastEvaluation = null;
            ActiveTutorial = null;
            Simulation = new CircuitSimulation(Project, BuildSimulationSettings());
            Simulation.ReapplySettings(BuildSimulationSettings());
            Screen = GameScreen.Editor;
            Tool = EditorTool.Select;
            RefreshDiagnostics();
            AddLog("New project created: " + Project.Name);
        }

        public void LoadProject(CircuitProject project, bool clearUndo = true)
        {
            if (project == null) return;
            Project = project;
            Project.RebuildAllTerminals();
            EditingSubcircuitId = string.Empty;
            ClearSelection();
            ProbeTerminalId = string.Empty;
            if (clearUndo) UndoRedo.Clear();
            ActiveChallenge = null;
            LastEvaluation = null;
            ActiveTutorial = null;
            Simulation = new CircuitSimulation(Project, BuildSimulationSettings());
            Simulation.ReapplySettings(BuildSimulationSettings());
            Screen = GameScreen.Editor;
            Tool = EditorTool.Select;
            RefreshDiagnostics();
            AddLog("Loaded project: " + Project.Name);
        }

        public void LoadExample(string exampleId)
        {
            CircuitProject project = ExampleCircuits.Create(exampleId);
            LoadProject(project);
        }

        public bool SaveToSlot(int slot, out string error)
        {
            bool ok = SaveManager.SaveProject(SaveDirectory, slot, Project, out error);
            if (ok)
            {
                LastSavedSlot = Math.Max(1, slot);
                Settings.LastProject = Project.Name;
                SaveProgress();
                ShowStatus("Project saved to slot " + Math.Max(1, slot) + ".");
            }
            else ShowStatus(error);
            return ok;
        }

        public bool LoadFromSlot(int slot, out string error)
        {
            CircuitProject project = SaveManager.LoadProject(SaveDirectory, slot, out error);
            if (project == null)
            {
                ShowStatus(error);
                return false;
            }
            LoadProject(project);
            Settings.LastProject = Project.Name;
            LastSavedSlot = Math.Max(1, slot);
            SaveProgress();
            ShowStatus("Loaded slot " + slot + ": " + Project.Name);
            return true;
        }

        public bool HasAnySavedProject()
        {
            return SaveManager.HasProject(SaveDirectory, 1) || SaveManager.HasProject(SaveDirectory, 2) || SaveManager.HasProject(SaveDirectory, 3);
        }

        public void EnterSubcircuit(string subcircuitId)
        {
            if (Project.FindSubcircuit(subcircuitId) == null) return;
            EditingSubcircuitId = subcircuitId;
            ClearSelection();
            ProbeTerminalId = string.Empty;
            Tool = EditorTool.Select;
            ShowStatus("Viewing subcircuit " + CurrentSubcircuit.Name + " (read-only hierarchy view).");
        }

        public void LeaveSubcircuit()
        {
            EditingSubcircuitId = string.Empty;
            ClearSelection();
            ProbeTerminalId = string.Empty;
            ShowStatus("Returned to project root.");
        }

        public void ClearSelection()
        {
            SelectedComponents.Clear();
            SelectedWires.Clear();
        }

        public void SelectComponent(string componentId, bool add = false)
        {
            if (!add) ClearSelection();
            if (!string.IsNullOrEmpty(componentId) && FindActiveComponent(componentId) != null) SelectedComponents.Add(componentId);
        }

        public void SelectWire(string wireId, bool add = false)
        {
            if (!add) ClearSelection();
            if (!string.IsNullOrEmpty(wireId)) SelectedWires.Add(wireId);
        }

        public void SelectGroup(string componentId)
        {
            CircuitComponent clicked = FindActiveComponent(componentId);
            if (clicked == null) return;
            ClearSelection();
            if (string.IsNullOrEmpty(clicked.GroupId)) { SelectedComponents.Add(clicked.Id); return; }
            foreach (CircuitComponent c in CurrentComponents)
                if (string.Equals(c.GroupId, clicked.GroupId, StringComparison.OrdinalIgnoreCase)) SelectedComponents.Add(c.Id);
        }

        public CircuitComponent FindActiveComponent(string componentId)
        {
            if (string.IsNullOrEmpty(componentId)) return null;
            for (int i = 0; i < CurrentComponents.Count; i++) if (CurrentComponents[i].Id == componentId) return CurrentComponents[i];
            return null;
        }

        public CircuitWire FindActiveWire(string wireId)
        {
            if (string.IsNullOrEmpty(wireId)) return null;
            for (int i = 0; i < CurrentWires.Count; i++) if (CurrentWires[i].Id == wireId) return CurrentWires[i];
            return null;
        }

        public bool TryFindActiveTerminal(string terminalId, out CircuitComponent component, out TerminalDefinition terminal)
        {
            component = null;
            terminal = null;
            if (string.IsNullOrEmpty(terminalId)) return false;
            string compId = CircuitGraph.TerminalComponentId(terminalId);
            component = FindActiveComponent(compId);
            if (component == null) return false;
            return CircuitGraph.TryFindTerminal(component, terminalId, out terminal);
        }

        public void PushUndo(string description)
        {
            UndoRedo.Push(Project, EditingSubcircuitId, description);
        }

        public bool Undo()
        {
            UndoSnapshot snap = UndoRedo.Undo(Project, EditingSubcircuitId);
            if (snap == null) return false;
            ApplySnapshot(snap);
            ShowStatus("Undo: " + snap.Description);
            return true;
        }

        public bool Redo()
        {
            UndoSnapshot snap = UndoRedo.Redo(Project, EditingSubcircuitId);
            if (snap == null) return false;
            ApplySnapshot(snap);
            ShowStatus("Redo: " + snap.Description);
            return true;
        }

        private void ApplySnapshot(UndoSnapshot snap)
        {
            Project.CopyFrom(snap.Project);
            EditingSubcircuitId = Project.FindSubcircuit(snap.EditingSubcircuitId) != null ? snap.EditingSubcircuitId : string.Empty;
            ClearSelection();
            ProbeTerminalId = string.Empty;
            if (string.IsNullOrEmpty(EditingSubcircuitId)) Project.PruneInvalidWires();
            Simulation.Settings = BuildSimulationSettingsPreservePause();
            Simulation.Rebuild(Project);
            RefreshDiagnostics();
            RefreshTutorial();
        }

        private SimulationSettings BuildSimulationSettingsPreservePause()
        {
            bool paused = Simulation != null && Simulation.Settings != null && Simulation.Settings.Paused;
            SimulationSettings s = BuildSimulationSettings();
            s.Paused = paused;
            return s;
        }

        public void NotifyEditorChanged()
        {
            if (SubcircuitReadOnly) return;
            Simulation.Rebuild(Project);
            RefreshDiagnostics();
            RefreshTutorial();
        }

        public void RefreshDiagnostics()
        {
            if (Project == null || Simulation == null) return;
            Diagnostics = ErrorDetector.Diagnose(Project, Simulation);
        }

        public void RefreshTutorial()
        {
            if (ActiveTutorial == null) return;
            if (SubcircuitReadOnly) return;
            bool advancedAny = false;
            while (TutorialStep < ActiveTutorial.Steps.Count && TutorialSystem.CheckStep(this, ActiveTutorial, TutorialStep))
            {
                TutorialStep++;
                advancedAny = true;
                if (TutorialStep < ActiveTutorial.Steps.Count)
                    AddLog("Tutorial step complete. Next: " + ActiveTutorial.Steps[TutorialStep].Title);
            }
            if (TutorialStep >= ActiveTutorial.Steps.Count)
            {
                if (Progress.CompletedTutorials.Add(ActiveTutorial.Id))
                {
                    AddLog("Tutorial completed: " + ActiveTutorial.Title);
                    SaveProgress();
                }
                if (advancedAny) ShowStatus("Tutorial completed: " + ActiveTutorial.Title);
            }
            else if (advancedAny) ShowStatus("Tutorial step complete. Next: " + ActiveTutorial.Steps[TutorialStep].Title);
        }

        public bool IsTutorialComplete => ActiveTutorial != null && TutorialStep >= ActiveTutorial.Steps.Count;

        public void StartChallenge(ChallengeDefinition definition)
        {
            if (definition == null) return;
            Project = new CircuitProject { Name = definition.Title };
            EditingSubcircuitId = string.Empty;
            ClearSelection();
            ProbeTerminalId = string.Empty;
            Clipboard = new CircuitClipboard();
            UndoRedo.Clear();
            ActiveChallenge = definition;
            LastEvaluation = null;
            ChallengeTime = 0f;
            ActiveTutorial = null;
            Simulation = new CircuitSimulation(Project, BuildSimulationSettings());
            Screen = GameScreen.Editor;
            Tool = EditorTool.Select;
            RefreshDiagnostics();
            AddLog("Challenge started: " + definition.Title);
        }

        public ChallengeEvaluation EvaluateActiveChallenge()
        {
            if (ActiveChallenge == null) return null;
            LastEvaluation = ChallengeSystem.Evaluate(ActiveChallenge, Project, ChallengeTime);
            if (LastEvaluation.Passed)
            {
                int best = Progress.GetChallengeScore(ActiveChallenge.Id);
                if (LastEvaluation.Score > best) Progress.ChallengeScores[ActiveChallenge.Id] = LastEvaluation.Score;
                SaveProgress();
            }
            ShowStatus(LastEvaluation.Passed ? "Challenge passed! Score " + LastEvaluation.Score : "Challenge failed: " + LastEvaluation.Feedback);
            return LastEvaluation;
        }

        public void StartTutorial(TutorialDefinition definition)
        {
            if (definition == null) return;
            Project = new CircuitProject { Name = definition.Title };
            EditingSubcircuitId = string.Empty;
            ClearSelection();
            ProbeTerminalId = string.Empty;
            Clipboard = new CircuitClipboard();
            UndoRedo.Clear();
            ActiveTutorial = definition;
            TutorialStep = 0;
            ActiveChallenge = null;
            LastEvaluation = null;
            Simulation = new CircuitSimulation(Project, BuildSimulationSettings());
            Screen = GameScreen.Editor;
            Tool = EditorTool.Select;
            RefreshDiagnostics();
            AddLog("Tutorial started: " + definition.Title);
        }

        public bool RenameProject(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || SubcircuitReadOnly) return false;
            PushUndo("Rename project");
            Project.Name = name.Trim();
            ShowStatus("Project renamed to " + Project.Name + ".");
            return true;
        }

        public void DismissEvaluation()
        {
            LastEvaluation = null;
        }

        public bool ToggleFavorite(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (!Favorites.Add(key)) Favorites.Remove(key);
            return Favorites.Contains(key);
        }

        public void CycleTool()
        {
            Tool = Tool == EditorTool.Select ? EditorTool.Wire : Tool == EditorTool.Wire ? EditorTool.Delete : EditorTool.Select;
            ShowStatus("Tool: " + Tool);
        }

        public bool PlaceComponent(ComponentKind kind, float x, float y, string catalogKey = null, Dictionary<string, string> properties = null)
        {
            if (SubcircuitReadOnly) { ShowStatus("Subcircuit view is read-only."); return false; }
            PushUndo("Place " + (ComponentCatalog.Get(kind)?.Name ?? kind.ToString()));
            CircuitComponent c = AddComponentToActive(kind, x, y, catalogKey, properties);
            ClearSelection();
            SelectedComponents.Add(c.Id);
            ShowStatus("Placed " + c.Label + ".");
            NotifyEditorChanged();
            return true;
        }

        public CircuitComponent PlaceCustomSubcircuit(string subcircuitId, float x, float y)
        {
            if (SubcircuitReadOnly) { ShowStatus("Subcircuit view is read-only."); return null; }
            SubcircuitDefinition def = Project.FindSubcircuit(subcircuitId);
            if (def == null) { ShowStatus("Subcircuit not found."); return null; }
            PushUndo("Place " + def.Name);
            Dictionary<string, string> props = new Dictionary<string, string> { ["SubcircuitId"] = subcircuitId };
            CircuitComponent c = ComponentFactory.Create(ComponentKind.CustomSubcircuit, Project.NextComponentId(), x, y, Project, null, props);
            c.Label = def.Name;
            Project.Components.Add(c);
            ClearSelection();
            SelectedComponents.Add(c.Id);
            ShowStatus("Placed custom component " + def.Name + ".");
            NotifyEditorChanged();
            return c;
        }

        private CircuitComponent AddComponentToActive(ComponentKind kind, float x, float y, string catalogKey, Dictionary<string, string> properties)
        {
            CircuitComponent c = ComponentFactory.Create(kind, Project.NextComponentId(), x, y, Project, catalogKey, properties);
            CurrentComponents.Add(c);
            return c;
        }

        public bool DeleteSelected()
        {
            if (SubcircuitReadOnly) { ShowStatus("Subcircuit view is read-only."); return false; }
            if (SelectedComponents.Count == 0 && SelectedWires.Count == 0) return false;
            PushUndo("Delete selection");
            foreach (string wireId in new List<string>(SelectedWires)) RemoveWireInternal(wireId);
            foreach (string compId in new List<string>(SelectedComponents)) RemoveComponentInternal(compId);
            ClearSelection();
            ShowStatus("Deleted selection.");
            NotifyEditorChanged();
            return true;
        }

        private void RemoveComponentInternal(string componentId)
        {
            CircuitComponent c = FindActiveComponent(componentId);
            if (c == null) return;
            string prefix = componentId + ".";
            for (int i = CurrentWires.Count - 1; i >= 0; i--)
            {
                CircuitWire w = CurrentWires[i];
                if (w.FromTerminalId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                    w.ToTerminalId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    CurrentWires.RemoveAt(i);
            }
            CurrentComponents.Remove(c);
        }

        private void RemoveWireInternal(string wireId)
        {
            for (int i = CurrentWires.Count - 1; i >= 0; i--)
                if (CurrentWires[i].Id == wireId) CurrentWires.RemoveAt(i);
        }

        public bool RotateSelected()
        {
            if (SubcircuitReadOnly) { ShowStatus("Subcircuit view is read-only."); return false; }
            if (SelectedComponents.Count == 0) return false;
            PushUndo("Rotate selection");
            foreach (string id in SelectedComponents)
            {
                CircuitComponent c = FindActiveComponent(id);
                if (c != null) c.Rotation = (c.Rotation + 1) % 4;
            }
            ShowStatus("Rotated selection.");
            NotifyEditorChanged();
            return true;
        }

        public bool CopySelection()
        {
            if (SelectedComponents.Count == 0) return false;
            Clipboard = CircuitGraph.CopyContainer(CurrentComponents.ToList(), CurrentWires.ToList(), SelectedComponents);
            ShowStatus("Copied " + Clipboard.Components.Count + " component(s).");
            return true;
        }

        public bool PasteClipboard(float dx = 40f, float dy = 40f)
        {
            if (SubcircuitReadOnly) return false;
            if (Clipboard == null || !Clipboard.HasData) return false;
            PushUndo("Paste");
            List<string> added = PasteIntoActive(Clipboard, dx, dy);
            ClearSelection();
            foreach (string id in added) SelectedComponents.Add(id);
            ShowStatus("Pasted " + added.Count + " component(s).");
            NotifyEditorChanged();
            return true;
        }

        public bool DuplicateSelected(float dx = 48f, float dy = 48f)
        {
            if (SelectedComponents.Count == 0 || SubcircuitReadOnly) return false;
            CircuitClipboard clip = CircuitGraph.CopyContainer(CurrentComponents.ToList(), CurrentWires.ToList(), SelectedComponents);
            PushUndo("Duplicate selection");
            List<string> added = PasteIntoActive(clip, dx, dy);
            ClearSelection();
            foreach (string id in added) SelectedComponents.Add(id);
            ShowStatus("Duplicated selection.");
            NotifyEditorChanged();
            return true;
        }

        private List<string> PasteIntoActive(CircuitClipboard clip, float dx, float dy)
        {
            List<string> added = new List<string>();
            if (clip == null || !clip.HasData) return added;
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (CircuitComponent src in clip.Components)
            {
                string newId = Project.NextComponentId();
                map[src.Id] = newId;
                CircuitComponent copy = new CircuitComponent
                {
                    Id = newId, Kind = src.Kind, X = src.X + dx, Y = src.Y + dy, Rotation = src.Rotation,
                    Width = src.Width, Height = src.Height, Label = src.Label, GroupId = src.GroupId
                };
                foreach (KeyValuePair<string, string> pair in src.Properties) copy.Properties[pair.Key] = pair.Value;
                ComponentFactory.RebuildTerminals(copy, Project);
                CurrentComponents.Add(copy);
                added.Add(newId);
            }
            foreach (CircuitWire src in clip.Wires)
            {
                int dotA = src.FromTerminalId.IndexOf('.');
                int dotB = src.ToTerminalId.IndexOf('.');
                if (dotA <= 0 || dotB <= 0) continue;
                string compA = src.FromTerminalId.Substring(0, dotA);
                string compB = src.ToTerminalId.Substring(0, dotB);
                if (!map.TryGetValue(compA, out string newA) || !map.TryGetValue(compB, out string newB)) continue;
                CircuitWire copy = new CircuitWire
                {
                    Id = Project.NextWireId(), FromTerminalId = newA + src.FromTerminalId.Substring(dotA),
                    ToTerminalId = newB + src.ToTerminalId.Substring(dotB), Color = src.Color
                };
                foreach (WirePoint wp in src.Waypoints) copy.Waypoints.Add(new WirePoint(wp.X + dx, wp.Y + dy));
                CurrentWires.Add(copy);
            }
            return added;
        }

        public bool GroupSelected()
        {
            if (SelectedComponents.Count == 0 || SubcircuitReadOnly) return false;
            PushUndo("Group selection");
            string groupId = "grp" + Guid.NewGuid().ToString("N").Substring(0, 6);
            foreach (string id in SelectedComponents)
            {
                CircuitComponent c = FindActiveComponent(id);
                if (c != null) c.GroupId = groupId;
            }
            ShowStatus("Grouped " + SelectedComponents.Count + " component(s).");
            return true;
        }

        public bool UngroupSelected()
        {
            if (SelectedComponents.Count == 0 || SubcircuitReadOnly) return false;
            PushUndo("Ungroup selection");
            foreach (string id in SelectedComponents)
            {
                CircuitComponent c = FindActiveComponent(id);
                if (c != null) c.GroupId = string.Empty;
            }
            ShowStatus("Ungrouped selection.");
            return true;
        }

        public ConnectionResult ConnectTerminals(string fromTerminalId, string toTerminalId, string color = null, List<WirePoint> waypoints = null)
        {
            if (SubcircuitReadOnly) return ConnectionResult.Fail("Subcircuit view is read-only.");
            ConnectionResult validation = Project.ValidateConnection(fromTerminalId, toTerminalId);
            if (!validation.Success)
            {
                ShowStatus(validation.Message);
                return validation;
            }
            PushUndo("Connect terminals");
            ConnectionResult result = Project.Connect(fromTerminalId, toTerminalId, color ?? "#ffb347", waypoints);
            if (result.Success)
            {
                ShowStatus("Connected " + TerminalDisplay(fromTerminalId) + " -> " + TerminalDisplay(toTerminalId) + ".");
                NotifyEditorChanged();
            }
            else ShowStatus(result.Message);
            return result;
        }

        public string TerminalDisplay(string terminalId)
        {
            if (!TryFindActiveTerminal(terminalId, out CircuitComponent c, out TerminalDefinition t)) return terminalId;
            return c.Label + "." + t.Name;
        }

        public bool DisconnectWire(string wireId)
        {
            if (SubcircuitReadOnly) return false;
            CircuitWire wire = FindActiveWire(wireId);
            if (wire == null) return false;
            PushUndo("Delete wire");
            RemoveWireInternal(wireId);
            ShowStatus("Wire deleted.");
            NotifyEditorChanged();
            return true;
        }

        public bool SetComponentProperty(string componentId, string key, string value)
        {
            if (SubcircuitReadOnly) { ShowStatus("Subcircuit view is read-only."); return false; }
            CircuitComponent c = FindActiveComponent(componentId);
            if (c == null) return false;
            PushUndo("Change " + key);
            c.SetProperty(key, value);
            if (AffectsTerminals(key))
            {
                ComponentFactory.RebuildTerminals(c, Project);
                int removed = Project.PruneInvalidWires();
                if (removed > 0) AddLog("Removed " + removed + " incompatible wire(s) after changing " + key + ".");
            }
            NotifyEditorChanged();
            return true;
        }

        private static bool AffectsTerminals(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            switch (key.ToLowerInvariant())
            {
                case "inputs":
                case "width":
                case "bits":
                case "selectbits":
                case "steps":
                case "count":
                case "addrbits":
                    return true;
                default:
                    return false;
            }
        }

        public bool SetComponentLabel(string componentId, string label)
        {
            if (SubcircuitReadOnly) return false;
            CircuitComponent c = FindActiveComponent(componentId);
            if (c == null) return false;
            PushUndo("Rename component");
            c.Label = string.IsNullOrWhiteSpace(label) ? (ComponentCatalog.Get(c.Kind)?.Name ?? c.Kind.ToString()) : label.Trim();
            NotifyEditorChanged();
            return true;
        }

        public bool SetWireColor(string wireId, string color)
        {
            if (SubcircuitReadOnly) return false;
            CircuitWire wire = FindActiveWire(wireId);
            if (wire == null) return false;
            PushUndo("Wire color");
            wire.Color = string.IsNullOrEmpty(color) ? "#ffb347" : color;
            return true;
        }

        public CircuitComponent CreateSubcircuitFromSelection(string name)
        {
            if (SubcircuitReadOnly)
            {
                ShowStatus("Return to project root to create a subcircuit.");
                return null;
            }
            if (SelectedComponents.Count == 0)
            {
                ShowStatus("Select components to create a subcircuit.");
                return null;
            }
            PushUndo("Create subcircuit");
            ConnectionResult result = Project.CreateSubcircuitFromSelection(SelectedComponents.ToList(), name, out string customId);
            if (!result.Success)
            {
                ShowStatus(result.Message);
                UndoSnapshot snap = UndoRedo.Undo(Project, EditingSubcircuitId);
                if (snap != null) ApplySnapshot(snap);
                return null;
            }
            ClearSelection();
            SelectedComponents.Add(customId);
            CircuitComponent custom = Project.FindComponent(customId);
            ShowStatus("Created custom component: " + (custom != null ? custom.Label : customId));
            NotifyEditorChanged();
            return custom;
        }

        public void MoveSelected(float dx, float dy, bool commit = true)
        {
            if (SubcircuitReadOnly) return;
            foreach (string id in SelectedComponents)
            {
                CircuitComponent c = FindActiveComponent(id);
                if (c != null) { c.X += dx; c.Y += dy; }
            }
            if (commit) NotifyEditorChanged();
        }

        public void TogglePause()
        {
            Simulation.Settings.Paused = !Simulation.Settings.Paused;
            ShowStatus(Simulation.Settings.Paused ? "Simulation paused." : "Simulation running.");
        }

        public void RunSimulation()
        {
            Simulation.Settings.Paused = false;
            ShowStatus("Simulation running.");
        }

        public void PauseSimulation()
        {
            Simulation.Settings.Paused = true;
            ShowStatus("Simulation paused.");
        }

        public void StepSimulation()
        {
            Simulation.Settings.Paused = true;
            Simulation.StepTick();
            RefreshDiagnostics();
            RefreshTutorial();
            ShowStatus("Stepped to tick " + Simulation.TickCount + ".");
        }

        public void ResetSimulation()
        {
            Simulation.ResetSimulation();
            RefreshDiagnostics();
            ShowStatus("Simulation reset.");
        }

        public void SetInput(string componentId, bool value)
        {
            Simulation.SetInput(componentId, value);
            RefreshTutorial();
        }

        public void SetInputValue(string componentId, uint value)
        {
            Simulation.SetInputValue(componentId, value);
            RefreshTutorial();
        }

        public void SetTemperature(string componentId, float value)
        {
            Simulation.SetTemperature(componentId, value);
            RefreshTutorial();
        }

        public void SetSimulationSpeed(float speed)
        {
            Settings.SimulationSpeed = Math.Max(0.1f, Math.Min(8f, speed));
            Simulation.Settings.Speed = Settings.SimulationSpeed;
        }

        public void SetGlobalClockFrequency(float hz)
        {
            Simulation.SetGlobalClockFrequency(hz);
            ShowStatus("Global clock set to " + Simulation.Settings.GlobalClockFrequency.ToString("0.##") + " Hz.");
        }

        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            if (StatusTimer > 0f) StatusTimer = Math.Max(0f, StatusTimer - deltaTime);
            if (Screen != GameScreen.Editor) return;
            if (ActiveChallenge != null && LastEvaluation == null) ChallengeTime += deltaTime;
            if (!Simulation.Settings.Paused) Simulation.Advance(deltaTime);
            if (ActiveTutorial != null) RefreshTutorial();
        }

        public MultimeterReading MeasureProbe()
        {
            return Multimeter.Measure(Simulation, ProbeTerminalId);
        }

        public SignalAnalysis AnalyzeProbe()
        {
            return LogicAnalyzer.Analyze(Simulation, ProbeTerminalId, Simulation.Settings.TickMs);
        }

        public void CaptureOscilloscope(string secondaryTerminal = null)
        {
            Oscilloscope.Capture(Simulation, ProbeTerminalId, secondaryTerminal ?? string.Empty);
        }
    }
}
