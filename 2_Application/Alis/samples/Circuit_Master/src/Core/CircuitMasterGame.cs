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
    /// <summary>
    /// The circuit master game class
    /// </summary>
    public sealed class CircuitMasterGame
    {
        /// <summary>
        /// The design width
        /// </summary>
        public const float DesignWidth = 1280f;
        /// <summary>
        /// The design height
        /// </summary>
        public const float DesignHeight = 720f;

        /// <summary>
        /// Gets or sets the value of the screen
        /// </summary>
        public GameScreen Screen { get; set; } = GameScreen.MainMenu;
        /// <summary>
        /// Gets or sets the value of the project
        /// </summary>
        public CircuitProject Project { get; private set; } = new CircuitProject();
        /// <summary>
        /// Gets or sets the value of the editing subcircuit id
        /// </summary>
        public string EditingSubcircuitId { get; private set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the simulation
        /// </summary>
        public CircuitSimulation Simulation { get; private set; }
        /// <summary>
        /// Gets the value of the undo redo
        /// </summary>
        public UndoRedoSystem UndoRedo { get; } = new UndoRedoSystem();
        /// <summary>
        /// Gets or sets the value of the clipboard
        /// </summary>
        public CircuitClipboard Clipboard { get; private set; } = new CircuitClipboard();
        /// <summary>
        /// Gets or sets the value of the progress
        /// </summary>
        public CircuitProgressData Progress { get; private set; } = new CircuitProgressData();
        /// <summary>
        /// Gets the value of the settings
        /// </summary>
        public CircuitUserSettings Settings => Progress.Settings;
        /// <summary>
        /// Gets or sets the value of the save directory
        /// </summary>
        public string SaveDirectory { get; set; } = SaveManager.GetDefaultDirectory();
        /// <summary>
        /// Gets or sets the value of the tool
        /// </summary>
        public EditorTool Tool { get; set; } = EditorTool.Select;
        /// <summary>
        /// Gets the value of the selected components
        /// </summary>
        public HashSet<string> SelectedComponents { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// Gets the value of the selected wires
        /// </summary>
        public HashSet<string> SelectedWires { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// Gets or sets the value of the probe terminal id
        /// </summary>
        public string ProbeTerminalId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the selected catalog key
        /// </summary>
        public string SelectedCatalogKey { get; set; } = string.Empty;
        /// <summary>
        /// Gets the value of the subcircuit read only
        /// </summary>
        public bool SubcircuitReadOnly => !string.IsNullOrEmpty(EditingSubcircuitId);
        /// <summary>
        /// Gets the value of the console log
        /// </summary>
        public List<string> ConsoleLog { get; } = new List<string>();
        /// <summary>
        /// Gets or sets the value of the diagnostics
        /// </summary>
        public List<CircuitDiagnostic> Diagnostics { get; private set; } = new List<CircuitDiagnostic>();
        /// <summary>
        /// Gets or sets the value of the active challenge
        /// </summary>
        public ChallengeDefinition ActiveChallenge { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last evaluation
        /// </summary>
        public ChallengeEvaluation LastEvaluation { get; private set; }
        /// <summary>
        /// Gets or sets the value of the challenge time
        /// </summary>
        public float ChallengeTime { get; private set; }
        /// <summary>
        /// Gets or sets the value of the active tutorial
        /// </summary>
        public TutorialDefinition ActiveTutorial { get; private set; }
        /// <summary>
        /// Gets or sets the value of the tutorial step
        /// </summary>
        public int TutorialStep { get; private set; }
        /// <summary>
        /// Gets the value of the oscilloscope
        /// </summary>
        public Oscilloscope Oscilloscope { get; } = new Oscilloscope();
        /// <summary>
        /// Gets the value of the favorites
        /// </summary>
        public HashSet<string> Favorites { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// Gets or sets the value of the status message
        /// </summary>
        public string StatusMessage { get; private set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the status timer
        /// </summary>
        public float StatusTimer { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last saved slot
        /// </summary>
        public int LastSavedSlot { get; private set; }
        /// <summary>
        /// Gets or sets the value of the search text
        /// </summary>
        public string SearchText { get; set; } = string.Empty;

        /// <summary>
        /// Gets the value of the current components
        /// </summary>
        public IList<CircuitComponent> CurrentComponents
        {
            get
            {
                SubcircuitDefinition def = CurrentSubcircuit;
                return def != null ? (IList<CircuitComponent>)def.Components : Project.Components;
            }
        }

        /// <summary>
        /// Gets the value of the current wires
        /// </summary>
        public IList<CircuitWire> CurrentWires
        {
            get
            {
                SubcircuitDefinition def = CurrentSubcircuit;
                return def != null ? (IList<CircuitWire>)def.Wires : Project.Wires;
            }
        }

        /// <summary>
        /// Gets the value of the current subcircuit
        /// </summary>
        public SubcircuitDefinition CurrentSubcircuit => Project.FindSubcircuit(EditingSubcircuitId);

        /// <summary>
        /// Initializes a new instance of the <see cref="CircuitMasterGame"/> class
        /// </summary>
        public CircuitMasterGame()
        {
            Simulation = new CircuitSimulation(Project, BuildSimulationSettings());
            LoadProgress();
            AddLog("CIRCUIT MASTER ready. Build, simulate and measure digital circuits.");
        }

        /// <summary>
        /// Builds the simulation settings
        /// </summary>
        /// <returns>The </returns>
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

        /// <summary>
        /// Applies the user settings
        /// </summary>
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

        /// <summary>
        /// Loads the progress
        /// </summary>
        public void LoadProgress()
        {
            CircuitProgressData data = SaveManager.LoadProgress(SaveDirectory, out _);
            if (data != null) Progress = data;
            ApplyUserSettings();
        }

        /// <summary>
        /// Saves the progress
        /// </summary>
        /// <returns>The bool</returns>
        public bool SaveProgress()
        {
            return SaveManager.SaveProgress(SaveDirectory, Progress, out _);
        }

        /// <summary>
        /// Shows the status using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        public void ShowStatus(string message)
        {
            StatusMessage = message ?? string.Empty;
            StatusTimer = 3.2f;
            if (!string.IsNullOrEmpty(message)) AddLog(message);
        }

        /// <summary>
        /// Adds the log using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        public void AddLog(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            ConsoleLog.Add(message);
            while (ConsoleLog.Count > 120) ConsoleLog.RemoveAt(0);
        }

        /// <summary>
        /// News the project using the specified name
        /// </summary>
        /// <param name="name">The name</param>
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

        /// <summary>
        /// Loads the project using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="clearUndo">The clear undo</param>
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

        /// <summary>
        /// Loads the example using the specified example id
        /// </summary>
        /// <param name="exampleId">The example id</param>
        public void LoadExample(string exampleId)
        {
            CircuitProject project = ExampleCircuits.Create(exampleId);
            LoadProject(project);
        }

        /// <summary>
        /// Saves the to slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <param name="error">The error</param>
        /// <returns>The ok</returns>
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

        /// <summary>
        /// Loads the from slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Hases the any saved project
        /// </summary>
        /// <returns>The bool</returns>
        public bool HasAnySavedProject()
        {
            return SaveManager.HasProject(SaveDirectory, 1) || SaveManager.HasProject(SaveDirectory, 2) || SaveManager.HasProject(SaveDirectory, 3);
        }

        /// <summary>
        /// Enters the subcircuit using the specified subcircuit id
        /// </summary>
        /// <param name="subcircuitId">The subcircuit id</param>
        public void EnterSubcircuit(string subcircuitId)
        {
            if (Project.FindSubcircuit(subcircuitId) == null) return;
            EditingSubcircuitId = subcircuitId;
            ClearSelection();
            ProbeTerminalId = string.Empty;
            Tool = EditorTool.Select;
            ShowStatus("Viewing subcircuit " + CurrentSubcircuit.Name + " (read-only hierarchy view).");
        }

        /// <summary>
        /// Leaves the subcircuit
        /// </summary>
        public void LeaveSubcircuit()
        {
            EditingSubcircuitId = string.Empty;
            ClearSelection();
            ProbeTerminalId = string.Empty;
            ShowStatus("Returned to project root.");
        }

        /// <summary>
        /// Clears the selection
        /// </summary>
        public void ClearSelection()
        {
            SelectedComponents.Clear();
            SelectedWires.Clear();
        }

        /// <summary>
        /// Selects the component using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <param name="add">The add</param>
        public void SelectComponent(string componentId, bool add = false)
        {
            if (!add) ClearSelection();
            if (!string.IsNullOrEmpty(componentId) && FindActiveComponent(componentId) != null) SelectedComponents.Add(componentId);
        }

        /// <summary>
        /// Selects the wire using the specified wire id
        /// </summary>
        /// <param name="wireId">The wire id</param>
        /// <param name="add">The add</param>
        public void SelectWire(string wireId, bool add = false)
        {
            if (!add) ClearSelection();
            if (!string.IsNullOrEmpty(wireId)) SelectedWires.Add(wireId);
        }

        /// <summary>
        /// Selects the group using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        public void SelectGroup(string componentId)
        {
            CircuitComponent clicked = FindActiveComponent(componentId);
            if (clicked == null) return;
            ClearSelection();
            if (string.IsNullOrEmpty(clicked.GroupId)) { SelectedComponents.Add(clicked.Id); return; }
            foreach (CircuitComponent c in CurrentComponents)
                if (string.Equals(c.GroupId, clicked.GroupId, StringComparison.OrdinalIgnoreCase)) SelectedComponents.Add(c.Id);
        }

        /// <summary>
        /// Finds the active component using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <returns>The circuit component</returns>
        public CircuitComponent FindActiveComponent(string componentId)
        {
            if (string.IsNullOrEmpty(componentId)) return null;
            for (int i = 0; i < CurrentComponents.Count; i++) if (CurrentComponents[i].Id == componentId) return CurrentComponents[i];
            return null;
        }

        /// <summary>
        /// Finds the active wire using the specified wire id
        /// </summary>
        /// <param name="wireId">The wire id</param>
        /// <returns>The circuit wire</returns>
        public CircuitWire FindActiveWire(string wireId)
        {
            if (string.IsNullOrEmpty(wireId)) return null;
            for (int i = 0; i < CurrentWires.Count; i++) if (CurrentWires[i].Id == wireId) return CurrentWires[i];
            return null;
        }

        /// <summary>
        /// Tries the find active terminal using the specified terminal id
        /// </summary>
        /// <param name="terminalId">The terminal id</param>
        /// <param name="component">The component</param>
        /// <param name="terminal">The terminal</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Pushes the undo using the specified description
        /// </summary>
        /// <param name="description">The description</param>
        public void PushUndo(string description)
        {
            UndoRedo.Push(Project, EditingSubcircuitId, description);
        }

        /// <summary>
        /// Undoes this instance
        /// </summary>
        /// <returns>The bool</returns>
        public bool Undo()
        {
            UndoSnapshot snap = UndoRedo.Undo(Project, EditingSubcircuitId);
            if (snap == null) return false;
            ApplySnapshot(snap);
            ShowStatus("Undo: " + snap.Description);
            return true;
        }

        /// <summary>
        /// Redoes this instance
        /// </summary>
        /// <returns>The bool</returns>
        public bool Redo()
        {
            UndoSnapshot snap = UndoRedo.Redo(Project, EditingSubcircuitId);
            if (snap == null) return false;
            ApplySnapshot(snap);
            ShowStatus("Redo: " + snap.Description);
            return true;
        }

        /// <summary>
        /// Applies the snapshot using the specified snap
        /// </summary>
        /// <param name="snap">The snap</param>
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

        /// <summary>
        /// Builds the simulation settings preserve pause
        /// </summary>
        /// <returns>The </returns>
        private SimulationSettings BuildSimulationSettingsPreservePause()
        {
            bool paused = Simulation != null && Simulation.Settings != null && Simulation.Settings.Paused;
            SimulationSettings s = BuildSimulationSettings();
            s.Paused = paused;
            return s;
        }

        /// <summary>
        /// Notifies the editor changed
        /// </summary>
        public void NotifyEditorChanged()
        {
            if (SubcircuitReadOnly) return;
            Simulation.Rebuild(Project);
            RefreshDiagnostics();
            RefreshTutorial();
        }

        /// <summary>
        /// Refreshes the diagnostics
        /// </summary>
        public void RefreshDiagnostics()
        {
            if (Project == null || Simulation == null) return;
            Diagnostics = ErrorDetector.Diagnose(Project, Simulation);
        }

        /// <summary>
        /// Refreshes the tutorial
        /// </summary>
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

        /// <summary>
        /// Gets the value of the is tutorial complete
        /// </summary>
        public bool IsTutorialComplete => ActiveTutorial != null && TutorialStep >= ActiveTutorial.Steps.Count;

        /// <summary>
        /// Starts the challenge using the specified definition
        /// </summary>
        /// <param name="definition">The definition</param>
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

        /// <summary>
        /// Evaluates the active challenge
        /// </summary>
        /// <returns>The last evaluation</returns>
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

        /// <summary>
        /// Starts the tutorial using the specified definition
        /// </summary>
        /// <param name="definition">The definition</param>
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

        /// <summary>
        /// Renames the project using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The bool</returns>
        public bool RenameProject(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || SubcircuitReadOnly) return false;
            PushUndo("Rename project");
            Project.Name = name.Trim();
            ShowStatus("Project renamed to " + Project.Name + ".");
            return true;
        }

        /// <summary>
        /// Dismisses the evaluation
        /// </summary>
        public void DismissEvaluation()
        {
            LastEvaluation = null;
        }

        /// <summary>
        /// Toggles the favorite using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The bool</returns>
        public bool ToggleFavorite(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (!Favorites.Add(key)) Favorites.Remove(key);
            return Favorites.Contains(key);
        }

        /// <summary>
        /// Cycles the tool
        /// </summary>
        public void CycleTool()
        {
            Tool = Tool == EditorTool.Select ? EditorTool.Wire : Tool == EditorTool.Wire ? EditorTool.Delete : EditorTool.Select;
            ShowStatus("Tool: " + Tool);
        }

        /// <summary>
        /// Places the component using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="catalogKey">The catalog key</param>
        /// <param name="properties">The properties</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Places the custom subcircuit using the specified subcircuit id
        /// </summary>
        /// <param name="subcircuitId">The subcircuit id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The </returns>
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

        /// <summary>
        /// Adds the component to active using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="catalogKey">The catalog key</param>
        /// <param name="properties">The properties</param>
        /// <returns>The </returns>
        private CircuitComponent AddComponentToActive(ComponentKind kind, float x, float y, string catalogKey, Dictionary<string, string> properties)
        {
            CircuitComponent c = ComponentFactory.Create(kind, Project.NextComponentId(), x, y, Project, catalogKey, properties);
            CurrentComponents.Add(c);
            return c;
        }

        /// <summary>
        /// Deletes the selected
        /// </summary>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Removes the component internal using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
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

        /// <summary>
        /// Removes the wire internal using the specified wire id
        /// </summary>
        /// <param name="wireId">The wire id</param>
        private void RemoveWireInternal(string wireId)
        {
            for (int i = CurrentWires.Count - 1; i >= 0; i--)
                if (CurrentWires[i].Id == wireId) CurrentWires.RemoveAt(i);
        }

        /// <summary>
        /// Rotates the selected
        /// </summary>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Copies the selection
        /// </summary>
        /// <returns>The bool</returns>
        public bool CopySelection()
        {
            if (SelectedComponents.Count == 0) return false;
            Clipboard = CircuitGraph.CopyContainer(CurrentComponents.ToList(), CurrentWires.ToList(), SelectedComponents);
            ShowStatus("Copied " + Clipboard.Components.Count + " component(s).");
            return true;
        }

        /// <summary>
        /// Pastes the clipboard using the specified dx
        /// </summary>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Duplicates the selected using the specified dx
        /// </summary>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Pastes the into active using the specified clip
        /// </summary>
        /// <param name="clip">The clip</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <returns>The added</returns>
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

        /// <summary>
        /// Groups the selected
        /// </summary>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Ungroups the selected
        /// </summary>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Connects the terminals using the specified from terminal id
        /// </summary>
        /// <param name="fromTerminalId">The from terminal id</param>
        /// <param name="toTerminalId">The to terminal id</param>
        /// <param name="color">The color</param>
        /// <param name="waypoints">The waypoints</param>
        /// <returns>The result</returns>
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

        /// <summary>
        /// Terminals the display using the specified terminal id
        /// </summary>
        /// <param name="terminalId">The terminal id</param>
        /// <returns>The string</returns>
        public string TerminalDisplay(string terminalId)
        {
            if (!TryFindActiveTerminal(terminalId, out CircuitComponent c, out TerminalDefinition t)) return terminalId;
            return c.Label + "." + t.Name;
        }

        /// <summary>
        /// Disconnects the wire using the specified wire id
        /// </summary>
        /// <param name="wireId">The wire id</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Sets the component property using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <param name="key">The key</param>
        /// <param name="value">The value</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Affectses the terminals using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Sets the component label using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <param name="label">The label</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Sets the wire color using the specified wire id
        /// </summary>
        /// <param name="wireId">The wire id</param>
        /// <param name="color">The color</param>
        /// <returns>The bool</returns>
        public bool SetWireColor(string wireId, string color)
        {
            if (SubcircuitReadOnly) return false;
            CircuitWire wire = FindActiveWire(wireId);
            if (wire == null) return false;
            PushUndo("Wire color");
            wire.Color = string.IsNullOrEmpty(color) ? "#ffb347" : color;
            return true;
        }

        /// <summary>
        /// Creates the subcircuit from selection using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The custom</returns>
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

        /// <summary>
        /// Moves the selected using the specified dx
        /// </summary>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="commit">The commit</param>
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

        /// <summary>
        /// Toggles the pause
        /// </summary>
        public void TogglePause()
        {
            Simulation.Settings.Paused = !Simulation.Settings.Paused;
            ShowStatus(Simulation.Settings.Paused ? "Simulation paused." : "Simulation running.");
        }

        /// <summary>
        /// Runs the simulation
        /// </summary>
        public void RunSimulation()
        {
            Simulation.Settings.Paused = false;
            ShowStatus("Simulation running.");
        }

        /// <summary>
        /// Pauses the simulation
        /// </summary>
        public void PauseSimulation()
        {
            Simulation.Settings.Paused = true;
            ShowStatus("Simulation paused.");
        }

        /// <summary>
        /// Steps the simulation
        /// </summary>
        public void StepSimulation()
        {
            Simulation.Settings.Paused = true;
            Simulation.StepTick();
            RefreshDiagnostics();
            RefreshTutorial();
            ShowStatus("Stepped to tick " + Simulation.TickCount + ".");
        }

        /// <summary>
        /// Resets the simulation
        /// </summary>
        public void ResetSimulation()
        {
            Simulation.ResetSimulation();
            RefreshDiagnostics();
            ShowStatus("Simulation reset.");
        }

        /// <summary>
        /// Sets the input using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <param name="value">The value</param>
        public void SetInput(string componentId, bool value)
        {
            Simulation.SetInput(componentId, value);
            RefreshTutorial();
        }

        /// <summary>
        /// Sets the input value using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <param name="value">The value</param>
        public void SetInputValue(string componentId, uint value)
        {
            Simulation.SetInputValue(componentId, value);
            RefreshTutorial();
        }

        /// <summary>
        /// Sets the temperature using the specified component id
        /// </summary>
        /// <param name="componentId">The component id</param>
        /// <param name="value">The value</param>
        public void SetTemperature(string componentId, float value)
        {
            Simulation.SetTemperature(componentId, value);
            RefreshTutorial();
        }

        /// <summary>
        /// Sets the simulation speed using the specified speed
        /// </summary>
        /// <param name="speed">The speed</param>
        public void SetSimulationSpeed(float speed)
        {
            Settings.SimulationSpeed = Math.Max(0.1f, Math.Min(8f, speed));
            Simulation.Settings.Speed = Settings.SimulationSpeed;
        }

        /// <summary>
        /// Sets the global clock frequency using the specified hz
        /// </summary>
        /// <param name="hz">The hz</param>
        public void SetGlobalClockFrequency(float hz)
        {
            Simulation.SetGlobalClockFrequency(hz);
            ShowStatus("Global clock set to " + Simulation.Settings.GlobalClockFrequency.ToString("0.##") + " Hz.");
        }

        /// <summary>
        /// Updates the delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            if (StatusTimer > 0f) StatusTimer = Math.Max(0f, StatusTimer - deltaTime);
            if (Screen != GameScreen.Editor) return;
            if (ActiveChallenge != null && LastEvaluation == null) ChallengeTime += deltaTime;
            if (!Simulation.Settings.Paused) Simulation.Advance(deltaTime);
            if (ActiveTutorial != null) RefreshTutorial();
        }

        /// <summary>
        /// Measures the probe
        /// </summary>
        /// <returns>The multimeter reading</returns>
        public MultimeterReading MeasureProbe()
        {
            return Multimeter.Measure(Simulation, ProbeTerminalId);
        }

        /// <summary>
        /// Analyzes the probe
        /// </summary>
        /// <returns>The signal analysis</returns>
        public SignalAnalysis AnalyzeProbe()
        {
            return LogicAnalyzer.Analyze(Simulation, ProbeTerminalId, Simulation.Settings.TickMs);
        }

        /// <summary>
        /// Captures the oscilloscope using the specified secondary terminal
        /// </summary>
        /// <param name="secondaryTerminal">The secondary terminal</param>
        public void CaptureOscilloscope(string secondaryTerminal = null)
        {
            Oscilloscope.Capture(Simulation, ProbeTerminalId, secondaryTerminal ?? string.Empty);
        }
    }
}
