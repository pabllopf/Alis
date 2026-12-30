using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Alis.Sample.CircuitMaster.Tests
{
    /// <summary>
    /// The editor persistence tests class
    /// </summary>
    public sealed class EditorPersistenceTests
    {
        /// <summary>
        /// Builds the gate project using the specified gate kind
        /// </summary>
        /// <param name="gateKind">The gate kind</param>
        /// <param name="gateKey">The gate key</param>
        /// <returns>The </returns>
        private static CircuitProject BuildGateProject(ComponentKind gateKind, string gateKey)
        {
            CircuitProject p = new CircuitProject { Name = "Gate Test" };
            CircuitComponent a = p.AddComponent(ComponentKind.Switch, 40, 80, "switch");
            CircuitComponent b = p.AddComponent(ComponentKind.Switch, 40, 200, "switch");
            CircuitComponent gate = p.AddComponent(gateKind, 260, 140, gateKey);
            CircuitComponent led = p.AddComponent(ComponentKind.Led, 480, 140, "led");
            a.Label = "A"; b.Label = "B"; led.Label = "Y";
            Assert.True(p.Connect(a.FindTerminal("Q").Id, gate.FindTerminal("A").Id).Success);
            Assert.True(p.Connect(b.FindTerminal("Q").Id, gate.FindTerminal("B").Id).Success);
            Assert.True(p.Connect(gate.FindTerminal("Y").Id, led.FindTerminal("A").Id).Success);
            return p;
        }

        /// <summary>
        /// Tests that connection validation should reject invalid wires
        /// </summary>
        [Fact]
        public void ConnectionValidation_ShouldRejectInvalidWires()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent s1 = p.AddComponent(ComponentKind.Switch, 0, 0, "switch");
            CircuitComponent s2 = p.AddComponent(ComponentKind.Switch, 0, 100, "switch");
            CircuitComponent led = p.AddComponent(ComponentKind.Led, 200, 0, "led");
            CircuitComponent led2 = p.AddComponent(ComponentKind.Led, 200, 100, "led");
            CircuitComponent sel = p.AddComponent(ComponentKind.Selector, 0, 200, "selector");
            Assert.False(p.Connect(s1.Id + ".Q", s1.Id + ".Q").Success);
            Assert.False(p.Connect(s1.Id + ".Q", s2.Id + ".Q").Success);
            Assert.False(p.Connect(led.Id + ".A", led2.Id + ".A").Success);
            Assert.False(p.Connect(sel.Id + ".Q", led.Id + ".A").Success); // width mismatch
            Assert.False(p.Connect(s1.Id + ".Q", "missing.A").Success);
            var ok = p.Connect(s1.Id + ".Q", led.Id + ".A", "#56b8e4", new List<WirePoint> { new WirePoint(100, 80) });
            Assert.True(ok.Success, ok.Message);
            Assert.False(p.Connect(s1.Id + ".Q", led.Id + ".A").Success); // duplicate
            Assert.Single(p.Wires);
            Assert.Single(p.Wires[0].Waypoints);
            Assert.True(p.Disconnect(p.Wires[0].Id));
            Assert.Empty(p.Wires);
        }

        /// <summary>
        /// Tests that editor commands should place connect move rotate duplicate group undo and paste
        /// </summary>
        [Fact]
        public void EditorCommands_ShouldPlaceConnectMoveRotateDuplicateGroupUndoAndPaste()
        {
            CircuitMasterGame game = new CircuitMasterGame();
            game.SaveDirectory = Path.Combine(Path.GetTempPath(), "CircuitMasterTests", Guid.NewGuid().ToString("N"));
            game.NewProject("Editor Commands");
            Assert.True(game.PlaceComponent(ComponentKind.Switch, 24, 48, "switch"));
            CircuitComponent sw = game.CurrentComponents[0];
            Assert.True(game.PlaceComponent(ComponentKind.Led, 240, 48, "led"));
            CircuitComponent led = game.CurrentComponents[1];
            ConnectionResult connection = game.ConnectTerminals(sw.Id + ".Q", led.Id + ".A");
            Assert.True(connection.Success, connection.Message);
            Assert.Single(game.CurrentWires);

            game.SelectComponent(sw.Id);
            Assert.True(game.RotateSelected());
            Assert.Equal(1, sw.Rotation);
            Assert.True(game.DuplicateSelected());
            Assert.Equal(3, game.CurrentComponents.Count);
            game.ClearSelection();
            game.SelectComponent(sw.Id);
            game.SelectedComponents.Add(led.Id);
            Assert.True(game.CopySelection());
            Assert.True(game.PasteClipboard());
            Assert.Equal(5, game.CurrentComponents.Count);
            game.ClearSelection();
            game.SelectComponent(sw.Id);
            game.SelectedComponents.Add(led.Id);
            Assert.True(game.GroupSelected());
            Assert.Equal(sw.GroupId, led.GroupId);
            Assert.True(game.UngroupSelected());
            Assert.Equal(string.Empty, sw.GroupId);

            Assert.True(game.Undo());
            Assert.False(string.IsNullOrEmpty(game.FindActiveComponent(sw.Id).GroupId));
            Assert.True(game.Redo());
            Assert.Equal(string.Empty, game.FindActiveComponent(sw.Id).GroupId);
            int beforeDelete = game.CurrentComponents.Count;
            game.ClearSelection();
            game.SelectComponent(sw.Id);
            Assert.True(game.DeleteSelected());
            Assert.Equal(beforeDelete - 1, game.CurrentComponents.Count);
            Assert.True(game.Undo());
            Assert.Equal(beforeDelete, game.CurrentComponents.Count);

            int beforeWireCount = game.CurrentWires.Count;
            Assert.True(game.DisconnectWire(game.CurrentWires[0].Id));
            Assert.Equal(beforeWireCount - 1, game.CurrentWires.Count);
            Assert.True(game.Undo());
            Assert.Equal(beforeWireCount, game.CurrentWires.Count);
        }

        /// <summary>
        /// Tests that subcircuits should retarget wires simulate reuse and persist
        /// </summary>
        [Fact]
        public void Subcircuits_ShouldRetargetWiresSimulateReuseAndPersist()
        {
            CircuitProject p = new CircuitProject { Name = "Subcircuit Test" };
            CircuitComponent a = p.AddComponent(ComponentKind.Switch, 20, 40, "switch"); a.Label = "A";
            CircuitComponent b = p.AddComponent(ComponentKind.Switch, 20, 140, "switch"); b.Label = "B";
            CircuitComponent c = p.AddComponent(ComponentKind.Switch, 20, 240, "switch"); c.Label = "C";
            CircuitComponent and = p.AddComponent(ComponentKind.And, 180, 80, "and");
            CircuitComponent or = p.AddComponent(ComponentKind.Or, 360, 160, "or");
            CircuitComponent led = p.AddComponent(ComponentKind.Led, 560, 160, "led");
            Assert.True(p.Connect(a.FindTerminal("Q").Id, and.FindTerminal("A").Id).Success);
            Assert.True(p.Connect(b.FindTerminal("Q").Id, and.FindTerminal("B").Id).Success);
            Assert.True(p.Connect(and.FindTerminal("Y").Id, or.FindTerminal("A").Id).Success);
            Assert.True(p.Connect(c.FindTerminal("Q").Id, or.FindTerminal("B").Id).Success);
            Assert.True(p.Connect(or.FindTerminal("Y").Id, led.FindTerminal("A").Id).Success);
            CircuitSimulation before = new CircuitSimulation(p);
            Func<int, int, int, bool> expected = (av, bv, cv) => ((av & bv) | cv) != 0;
            for (int m = 0; m < 8; m++)
            {
                before.SetInput(a.Id, (m & 1) != 0); before.SetInput(b.Id, (m & 2) != 0); before.SetInput(c.Id, (m & 4) != 0);
                Assert.Equal(expected(m & 1, (m >> 1) & 1, (m >> 2) & 1), before.GetSinkState(led.Id) == LogicState.High);
            }
            ConnectionResult result = p.CreateSubcircuitFromSelection(new[] { and.Id, or.Id }, "LOGIC UNIT", out string customId);
            Assert.True(result.Success, result.Message);
            Assert.False(string.IsNullOrEmpty(customId));
            Assert.Equal(1, p.Components.Count(x => x.Kind == ComponentKind.CustomSubcircuit));
            Assert.Single(p.Subcircuits);
            SubcircuitDefinition def = p.Subcircuits[0];
            Assert.Equal(3, def.Ports.Count(x => x.Direction == TerminalDirection.Input));
            Assert.Single(def.Ports.Where(x => x.Direction == TerminalDirection.Output));
            Assert.Equal(2, def.Components.Count);
            CircuitSimulation after = new CircuitSimulation(p);
            for (int m = 0; m < 8; m++)
            {
                after.SetInput(a.Id, (m & 1) != 0); after.SetInput(b.Id, (m & 2) != 0); after.SetInput(c.Id, (m & 4) != 0);
                Assert.Equal(expected(m & 1, (m >> 1) & 1, (m >> 2) & 1), after.GetSinkState(led.Id) == LogicState.High);
            }
            Assert.DoesNotContain(ErrorDetector.Diagnose(p, after), d => d.Severity == DiagnosticSeverity.Error);

            // Reuse the custom definition in a separate project.
            CircuitProject reuse = new CircuitProject { Name = "Reuse" };
            reuse.Subcircuits.Add(p.Subcircuits[0]);
            CircuitComponent ra = reuse.AddComponent(ComponentKind.Switch, 20, 40, "switch");
            CircuitComponent rb = reuse.AddComponent(ComponentKind.Switch, 20, 140, "switch");
            CircuitComponent rc = reuse.AddComponent(ComponentKind.Switch, 20, 240, "switch");
            CircuitComponent custom = reuse.AddCustomSubcircuit(def.Id, 260, 140);
            Assert.NotNull(custom);
            CircuitComponent rled = reuse.AddComponent(ComponentKind.Led, 480, 140, "led");
            var inputs = def.Ports.Where(x => x.Direction == TerminalDirection.Input).OrderBy(x => x.Name).ToList();
            SubcircuitPort outPort = def.Ports.First(x => x.Direction == TerminalDirection.Output);
            Assert.True(reuse.Connect(ra.Id + ".Q", custom.Id + "." + inputs[0].Name).Success);
            Assert.True(reuse.Connect(rb.Id + ".Q", custom.Id + "." + inputs[1].Name).Success);
            Assert.True(reuse.Connect(rc.Id + ".Q", custom.Id + "." + inputs[2].Name).Success);
            Assert.True(reuse.Connect(custom.Id + "." + outPort.Name, rled.Id + ".A").Success);
            CircuitSimulation reuseSim = new CircuitSimulation(reuse);
            reuseSim.SetInput(ra.Id, true); reuseSim.SetInput(rb.Id, true); reuseSim.SetInput(rc.Id, false);
            Assert.Equal(LogicState.High, reuseSim.GetSinkState(rled.Id));
            reuseSim.SetInput(rc.Id, true);
            Assert.Equal(LogicState.High, reuseSim.GetSinkState(rled.Id));
            reuseSim.SetInput(ra.Id, false); reuseSim.SetInput(rb.Id, false); reuseSim.SetInput(rc.Id, false);
            Assert.Equal(LogicState.Low, reuseSim.GetSinkState(rled.Id));

            string dir = Path.Combine(Path.GetTempPath(), "CircuitMasterTests", Guid.NewGuid().ToString("N"));
            try
            {
                Assert.True(SaveManager.SaveProject(dir, 1, p, out string error), error);
                CircuitProject loaded = SaveManager.LoadProject(dir, 1, out error);
                Assert.NotNull(loaded); Assert.Equal(string.Empty, error);
                Assert.Equal(p.Components.Count, loaded.Components.Count);
                Assert.Equal(p.Wires.Count, loaded.Wires.Count);
                Assert.Single(loaded.Subcircuits);
                Assert.Equal(def.Ports.Count, loaded.Subcircuits[0].Ports.Count);
                CircuitSimulation loadedSim = new CircuitSimulation(loaded);
                loadedSim.SetInput(a.Id, true); loadedSim.SetInput(b.Id, true); loadedSim.SetInput(c.Id, false);
                Assert.Equal(LogicState.High, loadedSim.GetSinkState(led.Id));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        /// <summary>
        /// Tests that project persistence should round trip and reject corrupt files
        /// </summary>
        [Fact]
        public void ProjectPersistence_ShouldRoundTripAndRejectCorruptFiles()
        {
            string dir = Path.Combine(Path.GetTempPath(), "CircuitMasterTests", Guid.NewGuid().ToString("N"));
            try
            {
                CircuitMasterGame game = new CircuitMasterGame { SaveDirectory = dir };
                game.NewProject("Persistence & Validation");
                Assert.True(game.PlaceComponent(ComponentKind.Clock, 24, 48, "clock"));
                CircuitComponent clk = game.CurrentComponents[0];
                clk.SetProperty("Frequency", "2.5");
                clk.SetProperty("Duty", "0.25");
                clk.Label = "Master Clock";
                Assert.True(game.PlaceComponent(ComponentKind.DigitalOutput, 240, 48, "digital_output"));
                CircuitComponent output = game.CurrentComponents[1];
                output.Label = "OUT 0";
                ConnectionResult conn = game.ConnectTerminals(clk.Id + ".Q", output.Id + ".D", "#70e89c", new List<WirePoint> { new WirePoint(120, 48), new WirePoint(120, 120) });
                Assert.True(conn.Success, conn.Message);
                game.SelectComponent(clk.Id);
                game.SelectedComponents.Add(output.Id);
                Assert.True(game.CopySelection());
                Assert.True(game.PasteClipboard(200, 120));
                Assert.True(game.SaveToSlot(2, out string saveError), saveError);
                Assert.True(game.HasAnySavedProject());
                List<ProjectSlotInfo> slots = SaveManager.ListSlots(dir, 3);
                Assert.True(slots[1].Valid);
                Assert.Equal("Persistence & Validation", slots[1].Name);
                Assert.Equal(4, slots[1].ComponentCount);

                game.NewProject("Other");
                Assert.True(game.LoadFromSlot(2, out string loadError), loadError);
                Assert.Equal("Persistence & Validation", game.Project.Name);
                Assert.Equal(4, game.Project.Components.Count);
                CircuitComponent loadedClk = game.Project.Components[0];
                Assert.Equal("Master Clock", loadedClk.Label);
                Assert.Equal(2.5f, loadedClk.GetFloat("Frequency", 0f), 3);
                Assert.Equal(0.25f, loadedClk.GetFloat("Duty", 0f), 3);
                Assert.Contains(game.Project.Wires, w => w.Color == "#70e89c" && w.Waypoints.Count == 2);
                Assert.False(game.LoadFromSlot(3, out _));

                string path1 = SaveManager.ProjectPath(dir, 3);
                Directory.CreateDirectory(dir);
                File.WriteAllText(path1, "BAD_HEADER\nPROJ|x");
                Assert.Null(ProjectSerializer.Deserialize(File.ReadAllText(path1), out string err1));
                Assert.Contains("header", err1, StringComparison.OrdinalIgnoreCase);
                string valid = ProjectSerializer.Serialize(game.Project);
                Assert.Null(ProjectSerializer.Deserialize(valid.Replace("\nEND", ""), out string err2));
                Assert.Contains("truncated", err2, StringComparison.OrdinalIgnoreCase);
                Assert.Null(ProjectSerializer.Deserialize(valid.Replace("COMP|", "COMP|X|"), out _));
                Assert.Null(ProjectSerializer.Deserialize("", out _));

                CircuitProgressData progress = new CircuitProgressData();
                progress.ChallengeScores["and_gate"] = 850;
                progress.CompletedTutorials.Add("and_tutorial");
                progress.Settings.MasterVolume = 35f;
                progress.Settings.GridSize = 32;
                progress.Settings.LastProject = "Persistence & Validation";
                Assert.True(SaveManager.SaveProgress(dir, progress, out string progressError), progressError);
                CircuitProgressData loadedProgress = SaveManager.LoadProgress(dir, out string progressLoadError);
                Assert.Equal(string.Empty, progressLoadError);
                Assert.Equal(850, loadedProgress.GetChallengeScore("and_gate"));
                Assert.True(loadedProgress.IsTutorialCompleted("and_tutorial"));
                Assert.Equal(35f, loadedProgress.Settings.MasterVolume);
                Assert.Equal(32, loadedProgress.Settings.GridSize);
                Assert.Equal("Persistence & Validation", loadedProgress.Settings.LastProject);
                File.WriteAllText(SaveManager.ProgressPath(dir), "not a progress file");
                CircuitProgressData fallback = SaveManager.LoadProgress(dir, out string badProgressError);
                Assert.False(string.IsNullOrEmpty(badProgressError));
                Assert.Equal(0, fallback.ChallengeScores.Count);
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        /// <summary>
        /// Tests that tutorials should progress interactively when user builds circuit
        /// </summary>
        [Fact]
        public void Tutorials_ShouldProgressInteractivelyWhenUserBuildsCircuit()
        {
            CircuitMasterGame game = new CircuitMasterGame { SaveDirectory = Path.Combine(Path.GetTempPath(), "CircuitMasterTests", Guid.NewGuid().ToString("N")) };
            TutorialDefinition tutorial = TutorialSystem.Get("and_tutorial");
            game.StartTutorial(tutorial);
            Assert.Equal(0, game.TutorialStep);
            game.PlaceComponent(ComponentKind.Switch, 40, 60, "switch");
            game.PlaceComponent(ComponentKind.Switch, 40, 180, "switch");
            CircuitComponent sw1 = game.CurrentComponents[0];
            CircuitComponent sw2 = game.CurrentComponents[1];
            game.PlaceComponent(ComponentKind.And, 240, 120, "and");
            CircuitComponent gate = game.CurrentComponents[2];
            game.PlaceComponent(ComponentKind.Led, 460, 120, "led");
            CircuitComponent led = game.CurrentComponents[3];
            game.ConnectTerminals(sw1.Id + ".Q", gate.Id + ".A");
            game.ConnectTerminals(sw2.Id + ".Q", gate.Id + ".B");
            game.ConnectTerminals(gate.Id + ".Y", led.Id + ".A");
            Assert.Equal(5, game.TutorialStep);
            game.SetInput(sw1.Id, true);
            game.SetInput(sw2.Id, true);
            Assert.Equal(LogicState.High, game.Simulation.GetSinkState(led.Id));
            Assert.Equal(6, game.TutorialStep);
            game.SetInput(sw1.Id, false);
            Assert.Equal(LogicState.Low, game.Simulation.GetSinkState(led.Id));
            Assert.True(game.IsTutorialComplete);
            Assert.True(game.Progress.IsTutorialCompleted("and_tutorial"));
        }
    }
}
