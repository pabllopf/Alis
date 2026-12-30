using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Alis.Extension.Language.Translator;
using Xunit;

namespace Alis.Sample.CircuitMaster.Tests
{
    /// <summary>
    /// The challenge instrument asset tests class
    /// </summary>
    public sealed class ChallengeInstrumentAssetTests
    {
        /// <summary>
        /// Wires the p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="a">The </param>
        /// <param name="ap">The ap</param>
        /// <param name="b">The </param>
        /// <param name="bp">The bp</param>
        private static void Wire(CircuitProject p, CircuitComponent a, string ap, CircuitComponent b, string bp)
        {
            var r = p.Connect(a.FindTerminal(ap).Id, b.FindTerminal(bp).Id);
            Assert.True(r.Success, r.Message);
        }

        /// <summary>
        /// Builds the gate challenge using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="key">The key</param>
        /// <returns>The </returns>
        private static CircuitProject BuildGateChallenge(ComponentKind kind, string key)
        {
            CircuitProject p = new CircuitProject { Name = "Challenge Build" };
            CircuitComponent a = p.AddComponent(ComponentKind.Switch, 40, 80, "switch"); a.Label = "A";
            CircuitComponent b = p.AddComponent(ComponentKind.Switch, 40, 180, "switch"); b.Label = "B";
            CircuitComponent gate = p.AddComponent(kind, 240, 130, key); gate.Label = "GATE";
            CircuitComponent led = p.AddComponent(ComponentKind.Led, 460, 130, "led"); led.Label = "Y";
            Wire(p, a, "Q", gate, "A"); Wire(p, b, "Q", gate, "B"); Wire(p, gate, "Y", led, "A");
            return p;
        }

        /// <summary>
        /// Tests that challenges should provide all five levels and evaluate real behavior
        /// </summary>
        [Fact]
        public void Challenges_ShouldProvideAllFiveLevelsAndEvaluateRealBehavior()
        {
            Assert.Equal(5, Enum.GetValues(typeof(ChallengeLevel)).Length);
            Assert.Equal(26, ChallengeSystem.All.Count);
            Assert.All(Enum.GetValues(typeof(ChallengeLevel)).Cast<ChallengeLevel>(), level => Assert.NotEmpty(ChallengeSystem.ForLevel(level)));
            Assert.Equal(ChallengeSystem.All.Count, ChallengeSystem.All.Select(c => c.Id).Distinct().Count());

            ChallengeEvaluation pass = ChallengeSystem.Evaluate(ChallengeSystem.Get("and_gate"), BuildGateChallenge(ComponentKind.And, "and"));
            Assert.True(pass.Passed, pass.Feedback);
            Assert.True(pass.Score >= 100 && pass.Score <= 1000);
            Assert.True(pass.ChecksPassed >= 4);

            ChallengeEvaluation fail = ChallengeSystem.Evaluate(ChallengeSystem.Get("and_gate"), BuildGateChallenge(ComponentKind.Or, "or"));
            Assert.False(fail.Passed);
            Assert.Equal(0, fail.Score);
            Assert.False(string.IsNullOrEmpty(fail.Feedback));

            ChallengeEvaluation xor = ChallengeSystem.Evaluate(ChallengeSystem.Get("xor_gate"), BuildGateChallenge(ComponentKind.Xor, "xor"));
            Assert.True(xor.Passed, xor.Feedback);

            // Disallowed component is rejected.
            CircuitProject disallowed = BuildGateChallenge(ComponentKind.And, "and");
            disallowed.AddComponent(ComponentKind.Clock, 0, 0, "clock");
            Assert.False(ChallengeSystem.Evaluate(ChallengeSystem.Get("and_gate"), disallowed).Passed);

            ChallengeEvaluation counter = ChallengeSystem.Evaluate(ChallengeSystem.Get("binary_counter"), ExampleCircuits.Create("counter"));
            Assert.True(counter.Passed, counter.Feedback);
            ChallengeEvaluation traffic = ChallengeSystem.Evaluate(ChallengeSystem.Get("traffic_light"), ExampleCircuits.Create("traffic_light"));
            Assert.True(traffic.Passed, traffic.Feedback);

            // Smart door: sensor -> timer -> motor with reset switch.
            CircuitProject door = new CircuitProject();
            CircuitComponent sensor = door.AddComponent(ComponentKind.PresenceSensor, 40, 80, "presence_sensor");
            CircuitComponent timer = door.AddComponent(ComponentKind.Timer, 240, 80, "timer", new Dictionary<string, string> { ["DurationMs"] = "300" });
            CircuitComponent motor = door.AddComponent(ComponentKind.Motor, 460, 80, "motor");
            CircuitComponent rst = door.AddComponent(ComponentKind.Switch, 40, 200, "switch");
            CircuitComponent dir = door.AddComponent(ComponentKind.Switch, 460, 200, "switch");
            Wire(door, sensor, "Q", timer, "EN");
            Wire(door, rst, "Q", timer, "RST");
            Wire(door, timer, "Q", motor, "EN");
            Wire(door, dir, "Q", motor, "DIR");
            ChallengeEvaluation doorResult = ChallengeSystem.Evaluate(ChallengeSystem.Get("smart_door"), door);
            Assert.True(doorResult.Passed, doorResult.Feedback);

            // Temperature automation: sensor drives a cooler relay and warning lamp via comparator logic.
            CircuitProject temp = new CircuitProject();
            CircuitComponent ts = temp.AddComponent(ComponentKind.TemperatureSensor, 40, 100, "temperature_sensor", new Dictionary<string, string> { ["Temperature"] = "35", ["Threshold"] = "30" });
            CircuitComponent tc = temp.AddComponent(ComponentKind.Timer, 240, 100, "timer", new Dictionary<string, string> { ["DurationMs"] = "100" });
            CircuitComponent lamp = temp.AddComponent(ComponentKind.Lamp, 460, 100, "lamp");
            CircuitComponent trst = temp.AddComponent(ComponentKind.Switch, 240, 230, "switch");
            Wire(temp, ts, "Q", tc, "EN"); Wire(temp, trst, "Q", tc, "RST"); Wire(temp, tc, "Q", lamp, "A");
            CircuitSimulation tempSim = new CircuitSimulation(temp);
            Assert.Equal(LogicState.High, tempSim.GetTerminalSignal(ts.Id + ".Q").State);
            tempSim.AdvanceMilliseconds(200f);
            Assert.Equal(LogicState.High, tempSim.GetSinkState(lamp.Id));
        }

        /// <summary>
        /// Tests that every challenge should evaluate empty project without exceptions
        /// </summary>
        [Fact]
        public void EveryChallenge_ShouldEvaluateEmptyProjectWithoutExceptions()
        {
            foreach (ChallengeDefinition def in ChallengeSystem.All)
            {
                ChallengeEvaluation evaluation = ChallengeSystem.Evaluate(def, new CircuitProject { Name = def.Title });
                Assert.NotNull(evaluation);
                Assert.False(evaluation.Passed);
                Assert.False(string.IsNullOrEmpty(evaluation.Feedback));
            }
        }

        /// <summary>
        /// Tests that nested subcircuits should flatten and simulate correctly
        /// </summary>
        [Fact]
        public void NestedSubcircuits_ShouldFlattenAndSimulateCorrectly()
        {
            CircuitProject p = new CircuitProject { Name = "Nested" };
            CircuitComponent a = p.AddComponent(ComponentKind.Switch, 20, 40, "switch");
            CircuitComponent b = p.AddComponent(ComponentKind.Switch, 20, 140, "switch");
            CircuitComponent c = p.AddComponent(ComponentKind.Switch, 20, 240, "switch");
            CircuitComponent and1 = p.AddComponent(ComponentKind.And, 150, 80, "and");
            CircuitComponent or1 = p.AddComponent(ComponentKind.Or, 300, 160, "or");
            CircuitComponent xor1 = p.AddComponent(ComponentKind.Xor, 460, 200, "xor");
            CircuitComponent led = p.AddComponent(ComponentKind.Led, 640, 200, "led");
            Wire(p, a, "Q", and1, "A"); Wire(p, b, "Q", and1, "B");
            Wire(p, and1, "Y", or1, "A"); Wire(p, c, "Q", or1, "B");
            Wire(p, or1, "Y", xor1, "A"); Wire(p, c, "Q", xor1, "B");
            Wire(p, xor1, "Y", led, "A");
            Assert.True(p.CreateSubcircuitFromSelection(new[] { and1.Id, or1.Id }, "INNER", out string innerId).Success);
            Assert.True(p.CreateSubcircuitFromSelection(new[] { innerId, xor1.Id }, "OUTER", out string outerId).Success);
            Assert.Equal(2, p.Subcircuits.Count);
            Assert.Equal(1, p.Components.Count(x => x.Kind == ComponentKind.CustomSubcircuit));
            CircuitSimulation sim = new CircuitSimulation(p);
            for (int m = 0; m < 8; m++)
            {
                int av = m & 1, bv = (m >> 1) & 1, cv = (m >> 2) & 1;
                sim.SetInput(a.Id, av == 1); sim.SetInput(b.Id, bv == 1); sim.SetInput(c.Id, cv == 1);
                bool expected = (((av & bv) | cv) ^ cv) != 0;
                Assert.Equal(expected ? LogicState.High : LogicState.Low, sim.GetSinkState(led.Id));
            }
            string text = ProjectSerializer.Serialize(p);
            CircuitProject loaded = ProjectSerializer.Deserialize(text, out string error);
            Assert.NotNull(loaded); Assert.Equal(string.Empty, error);
            Assert.Equal(2, loaded.Subcircuits.Count);
            CircuitSimulation lsim = new CircuitSimulation(loaded);
            lsim.SetInput(a.Id, true); lsim.SetInput(b.Id, true); lsim.SetInput(c.Id, false);
            Assert.Equal(LogicState.High, lsim.GetSinkState(led.Id));
        }

        /// <summary>
        /// Tests that example circuits should all load simulate and stay error free
        /// </summary>
        [Fact]
        public void ExampleCircuits_ShouldAllLoadSimulateAndStayErrorFree()
        {
            Assert.Equal(10, ExampleCircuits.All.Count);
            Assert.Equal(10, ExampleCircuits.All.Select(e => e.Id).Distinct().Count());
            foreach (ExampleCircuitInfo info in ExampleCircuits.All)
            {
                CircuitProject p = ExampleCircuits.Create(info.Id);
                Assert.Equal(info.Name, p.Name);
                Assert.NotEmpty(p.Components);
                CircuitSimulation sim = new CircuitSimulation(p);
                sim.AdvanceMilliseconds(400f);
                List<CircuitDiagnostic> diags = ErrorDetector.Diagnose(p, sim);
                Assert.DoesNotContain(diags, d => d.Severity == DiagnosticSeverity.Error);
                Assert.DoesNotContain(diags, d => d.Code == "FLOATING_INPUT");
            }
            CircuitProject adder = ExampleCircuits.Create("adder4");
            CircuitSimulation asim = new CircuitSimulation(adder);
            CircuitComponent sumDisplay = adder.Components.First(c => c.Kind == ComponentKind.BusSplitter);
            int sum = 0;
            for (int i = 0; i < 4; i++) if (SignalMath.AsBit(asim.GetTerminalSignal(sumDisplay.Id + ".B" + i)) == 1) sum |= 1 << i;
            Assert.Equal(8, sum); // 5 + 3
            CircuitProject calc = ExampleCircuits.Create("calculator");
            CircuitSimulation csim = new CircuitSimulation(calc);
            CircuitComponent alu = calc.Components.First(c => c.Kind == ComponentKind.Alu);
            Assert.Equal(8, SignalMath.AsValue(csim.GetTerminalSignal(alu.Id + ".Y"), 4));
        }

        /// <summary>
        /// Tests that instruments should measure analyze oscilloscope and generate signals
        /// </summary>
        [Fact]
        public void Instruments_ShouldMeasureAnalyzeOscilloscopeAndGenerateSignals()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent sw = p.AddComponent(ComponentKind.Switch, 40, 80, "switch");
            CircuitComponent led = p.AddComponent(ComponentKind.Led, 260, 80, "led");
            CircuitComponent sel = p.AddComponent(ComponentKind.Selector, 40, 220, "selector", new Dictionary<string, string> { ["Width"] = "4", ["Value"] = "10" });
            CircuitComponent unconnected = p.AddComponent(ComponentKind.And, 40, 360, "and");
            Wire(p, sw, "Q", led, "A");
            CircuitSimulation sim = new CircuitSimulation(p);
            sim.SetInput(sw.Id, true);
            MultimeterReading high = Multimeter.Measure(sim, sw.Id + ".Q");
            Assert.Equal(LogicState.High, high.State);
            Assert.Equal(5f, high.Voltage);
            Assert.True(high.Continuous && !high.Open);
            sim.SetInput(sw.Id, false);
            MultimeterReading low = Multimeter.Measure(sim, led.Id + ".A");
            Assert.Equal(LogicState.Low, low.State);
            Assert.Equal(0f, low.Voltage);
            MultimeterReading open = Multimeter.Measure(sim, unconnected.Id + ".A");
            Assert.True(open.Open);
            Assert.Equal(LogicState.HighZ, open.State);
            MultimeterReading bus = Multimeter.Measure(sim, sel.Id + ".Q");
            Assert.Equal(10u, bus.Value);
            Assert.Equal(4, bus.Width);

            CircuitProject cp = new CircuitProject();
            CircuitComponent clock = cp.AddComponent(ComponentKind.Clock, 40, 80, "clock", new Dictionary<string, string> { ["Frequency"] = "5", ["Enabled"] = "1" });
            CircuitSimulation csim = new CircuitSimulation(cp);
            csim.SetProperty(clock.Id, "Frequency", "5");
            csim.SetProperty(clock.Id, "Enabled", "1");
            csim.ResetSimulation();
            csim.SetProperty(clock.Id, "Frequency", "5");
            csim.SetProperty(clock.Id, "Enabled", "1");
            csim.AdvanceMilliseconds(2000f);
            SignalAnalysis analysis = LogicAnalyzer.Analyze(csim, clock.Id + ".Q", 10f);
            Assert.True(analysis.RisingEdges >= 8);
            Assert.True(analysis.FallingEdges >= 8);
            Assert.InRange(analysis.FrequencyHz, 4.0f, 6.0f);

            Oscilloscope scope = new Oscilloscope();
            scope.Capture(csim, clock.Id + ".Q");
            Assert.NotEmpty(scope.ChannelASamples);
            scope.Pause();
            int[] paused = scope.ChannelASamples;
            csim.AdvanceMilliseconds(200f);
            scope.Capture(csim, clock.Id + ".Q");
            Assert.Equal(paused.Length, scope.ChannelASamples.Length);
            scope.Resume();
            scope.SetTimeScale(2f);
            scope.SetVerticalScale(0.5f);
            scope.Capture(csim, clock.Id + ".Q");
            Assert.NotEmpty(scope.ChannelASamples);

            CircuitProject gp = new CircuitProject();
            CircuitComponent gen = SignalGeneratorController.Create(gp, 40, 80);
            CircuitSimulation gsim = new CircuitSimulation(gp);
            SignalGeneratorController.Configure(gsim, gen.Id, 10f, 0.25f, false, true);
            gsim.ResetSimulation();
            SignalGeneratorController.Configure(gsim, gen.Id, 10f, 0.25f, false, true);
            gsim.AdvanceMilliseconds(70f);
            Assert.Equal(LogicState.Low, gsim.GetTerminalSignal(gen.Id + ".Q").State);
            gsim.AdvanceMilliseconds(20f);
            Assert.Equal(LogicState.High, gsim.GetTerminalSignal(gen.Id + ".Q").State);
            Assert.Equal(LogicState.Low, gsim.GetTerminalSignal(gen.Id + ".QN").State);
            gsim.AdvanceMilliseconds(30f);
            Assert.Equal(LogicState.Low, gsim.GetTerminalSignal(gen.Id + ".Q").State);
        }

        /// <summary>
        /// Tests that fixed tick simulation should be independent of frame rate
        /// </summary>
        [Fact]
        public void FixedTickSimulation_ShouldBeIndependentOfFrameRate()
        {
            CircuitProject Make()
            {
                CircuitProject p = new CircuitProject();
                CircuitComponent clk = p.AddComponent(ComponentKind.Clock, 40, 40, "clock", new Dictionary<string, string> { ["Frequency"] = "10", ["Enabled"] = "1" });
                CircuitComponent cnt = p.AddComponent(ComponentKind.BinaryCounter, 240, 120, "binary_counter", new Dictionary<string, string> { ["Width"] = "4" });
                CircuitComponent en = p.AddComponent(ComponentKind.Switch, 40, 220, "switch", new Dictionary<string, string> { ["Value"] = "1" });
                CircuitComponent rst = p.AddComponent(ComponentKind.Switch, 40, 300, "switch", new Dictionary<string, string> { ["Value"] = "0" });
                Wire(p, clk, "Q", cnt, "CLK"); Wire(p, en, "Q", cnt, "EN"); Wire(p, rst, "Q", cnt, "RST");
                return p;
            }
            CircuitProject pa = Make(), pb = Make();
            SimulationSettings sa = new SimulationSettings { Speed = 1f, TickMs = 10f, MaxTicksPerFrame = 500, Paused = false };
            SimulationSettings sb = new SimulationSettings { Speed = 1f, TickMs = 10f, MaxTicksPerFrame = 500, Paused = false };
            CircuitSimulation a = new CircuitSimulation(pa, sa);
            CircuitSimulation b = new CircuitSimulation(pb, sb);
            // 0.4 s in 80 small frames versus one large frame: both execute 40 fixed ticks.
            for (int i = 0; i < 80; i++) a.Advance(0.005f);
            b.Advance(0.4f);
            Assert.Equal(40, a.TickCount);
            Assert.Equal(40, b.TickCount);
            Assert.Equal(a.SimTimeMs, b.SimTimeMs);
            CircuitComponent ca = pa.Components.First(c => c.Kind == ComponentKind.BinaryCounter);
            CircuitComponent cb = pb.Components.First(c => c.Kind == ComponentKind.BinaryCounter);
            Assert.Equal(a.GetComponentValue(ca.Id), b.GetComponentValue(cb.Id));

            a.Settings.Paused = true;
            long tick = a.TickCount;
            a.Advance(1f);
            Assert.Equal(tick, a.TickCount);
            a.StepTick();
            Assert.Equal(tick + 1, a.TickCount);
        }

        /// <summary>
        /// Tests that localization and assets should be complete and loadable
        /// </summary>
        [Fact]
        public void LocalizationAndAssets_ShouldBeCompleteAndLoadable()
        {
            SampleLocalization.Initialize(typeof(CircuitDirector).Assembly);
            var en = SampleLocalization.Table("en");
            var es = SampleLocalization.Table("es");
            var fr = SampleLocalization.Table("fr");
            Assert.True(en.Count > 800);
            Assert.Equal(en.Keys.OrderBy(k => k, StringComparer.Ordinal), es.Keys.OrderBy(k => k, StringComparer.Ordinal));
            Assert.Equal(en.Keys.OrderBy(k => k, StringComparer.Ordinal), fr.Keys.OrderBy(k => k, StringComparer.Ordinal));
            string[] markers = { "COMPONENT LIBRARY", "CHALLENGES", "CIRCUIT LIBRARY", "TUTORIALS", "OBJECTIVE", "PROPERTIES / INFO", "MULTIMETER", "AND Gate", "Build an AND Gate" };
            foreach (string marker in markers)
            {
                Assert.True(en.ContainsKey(marker), marker);
                Assert.NotEmpty(es[marker]);
                Assert.NotEmpty(fr[marker]);
            }
            Assert.NotEqual(en["COMPONENT LIBRARY"], es["COMPONENT LIBRARY"]);
            Assert.NotEqual(en["CHALLENGES"], fr["CHALLENGES"]);
            string active = SampleLocalization.CurrentLanguage;
            Assert.Equal(en["CHALLENGES"], SampleLocalization.TranslateForLanguage("en", "CHALLENGES"));
            Assert.Equal(es["CHALLENGES"], SampleLocalization.TranslateForLanguage("es", "CHALLENGES"));
            Assert.Equal(active, SampleLocalization.CurrentLanguage);

            using Stream stream = typeof(CircuitMasterGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(stream);
            using ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read);
            Dictionary<string, ZipArchiveEntry> entries = zip.Entries.Where(e => !string.IsNullOrEmpty(e.Name))
                .ToDictionary(e => e.FullName.Replace('\\', '/'), e => e, StringComparer.OrdinalIgnoreCase);
            Assert.True(entries.Count >= 80);
            foreach (string key in new[] { "app.bmp", "Lab/workbench_bg.bmp", "Lab/menu_bg.bmp" })
            {
                Assert.True(entries.ContainsKey(key), key);
                AssertImage(entries[key]);
            }
            foreach (ComponentCatalogEntry entry in ComponentCatalog.All)
            {
                string key = "Components/" + entry.Key + ".bmp";
                Assert.True(entries.ContainsKey(key), key);
                AssertImage(entries[key]);
            }
            foreach (string audio in new[] { "Audio/ambience_lab.wav", "Audio/sfx_click.wav", "Audio/sfx_place.wav", "Audio/sfx_wire.wav", "Audio/sfx_connect.wav", "Audio/sfx_error.wav", "Audio/sfx_success.wav", "Audio/sfx_alarm.wav" })
            {
                Assert.True(entries.ContainsKey(audio), audio);
                using Stream s = entries[audio].Open();
                byte[] h = new byte[4];
                Assert.Equal(4, s.Read(h, 0, 4));
                Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(h));
                Assert.True(entries[audio].Length > 100);
            }
        }

        /// <summary>
        /// Asserts the image using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        private static void AssertImage(ZipArchiveEntry entry)
        {
            using Stream s = entry.Open();
            byte[] header = new byte[2];
            Assert.Equal(2, s.Read(header, 0, 2));
            Assert.Equal((byte)'B', header[0]);
            Assert.Equal((byte)'M', header[1]);
            Assert.True(entry.Length > 300);
        }
    }
}
