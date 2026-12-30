using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Alis.Sample.CircuitMaster.Tests
{
    /// <summary>
    /// The simulation tests class
    /// </summary>
    public sealed class SimulationTests
    {
        /// <summary>
        /// Adds the p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="kind">The kind</param>
        /// <param name="key">The key</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="props">The props</param>
        /// <param name="label">The label</param>
        /// <returns>The </returns>
        private static CircuitComponent Add(CircuitProject p, ComponentKind kind, string key, float x, float y, Dictionary<string, string> props = null, string label = null)
        {
            CircuitComponent c = p.AddComponent(kind, x, y, key, props);
            if (label != null) c.Label = label;
            return c;
        }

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
            TerminalDefinition ta = a.FindTerminal(ap), tb = b.FindTerminal(bp);
            Assert.NotNull(ta); Assert.NotNull(tb);
            var r = p.Connect(ta.Id, tb.Id);
            Assert.True(r.Success, r.Message);
        }

        /// <summary>
        /// Makes the chip using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="key">The key</param>
        /// <param name="inputPins">The input pins</param>
        /// <param name="props">The props</param>
        /// <returns>A circuit project project and dictionary of string and circuit component inputs and circuit component chip and circuit simulation sim</returns>
        private static (CircuitProject project, Dictionary<string, CircuitComponent> inputs, CircuitComponent chip, CircuitSimulation sim) MakeChip(
            ComponentKind kind, string key, string[] inputPins, Dictionary<string, string> props = null)
        {
            CircuitProject p = new CircuitProject();
            Dictionary<string, CircuitComponent> inputs = new Dictionary<string, CircuitComponent>();
            float y = 40;
            foreach (string pin in inputPins)
            {
                CircuitComponent sw = Add(p, ComponentKind.Switch, "switch", 40, y, null, pin);
                inputs[pin] = sw;
                y += 50;
            }
            CircuitComponent chip = Add(p, kind, key, 260, 180, props, kind.ToString());
            foreach (string pin in inputPins) Wire(p, inputs[pin], "Q", chip, pin);
            return (p, inputs, chip, new CircuitSimulation(p));
        }

        /// <summary>
        /// Outs the bit using the specified sim
        /// </summary>
        /// <param name="sim">The sim</param>
        /// <param name="chip">The chip</param>
        /// <param name="pin">The pin</param>
        /// <returns>The bool</returns>
        private static bool OutBit(CircuitSimulation sim, CircuitComponent chip, string pin)
        {
            int? bit = SignalMath.AsBit(sim.GetTerminalSignal(chip.Id + "." + pin));
            Assert.True(bit.HasValue, "Output " + pin + " is unknown/high-Z");
            return bit.Value == 1;
        }

        /// <summary>
        /// Tests that two input gates exhaustive truth tables
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="mode">The mode</param>
        [Theory]
        [InlineData(ComponentKind.And, 0)]
        [InlineData(ComponentKind.Or, 1)]
        [InlineData(ComponentKind.Nand, 2)]
        [InlineData(ComponentKind.Nor, 3)]
        [InlineData(ComponentKind.Xor, 4)]
        [InlineData(ComponentKind.Xnor, 5)]
        public void TwoInputGates_ExhaustiveTruthTables(ComponentKind kind, int mode)
        {
            string key = kind.ToString().ToLowerInvariant();
            var c = MakeChip(kind, key, new[] { "A", "B" });
            for (int a = 0; a <= 1; a++)
            for (int b = 0; b <= 1; b++)
            {
                c.sim.SetInput(c.inputs["A"].Id, a == 1);
                c.sim.SetInput(c.inputs["B"].Id, b == 1);
                bool expected;
                switch (mode)
                {
                    case 0: expected = (a & b) == 1; break;
                    case 1: expected = (a | b) == 1; break;
                    case 2: expected = (a & b) == 0; break;
                    case 3: expected = (a | b) == 0; break;
                    case 4: expected = (a ^ b) == 1; break;
                    default: expected = (a ^ b) == 0; break;
                }
                Assert.Equal(expected, OutBit(c.sim, c.chip, "Y"));
            }
        }

        /// <summary>
        /// Tests that not buffer and multi input gates should work
        /// </summary>
        [Fact]
        public void NotBufferAndMultiInputGates_ShouldWork()
        {
            var not = MakeChip(ComponentKind.Not, "not", new[] { "A" });
            not.sim.SetInput(not.inputs["A"].Id, true);
            Assert.False(OutBit(not.sim, not.chip, "Y"));
            var buf = MakeChip(ComponentKind.Buffer, "buffer", new[] { "A" });
            buf.sim.SetInput(buf.inputs["A"].Id, true);
            Assert.True(OutBit(buf.sim, buf.chip, "Y"));
            var and3 = MakeChip(ComponentKind.And, "and", new[] { "A", "B", "C" }, new Dictionary<string, string> { ["Inputs"] = "3" });
            for (int mask = 0; mask < 8; mask++)
            {
                and3.sim.SetInput(and3.inputs["A"].Id, (mask & 1) != 0);
                and3.sim.SetInput(and3.inputs["B"].Id, (mask & 2) != 0);
                and3.sim.SetInput(and3.inputs["C"].Id, (mask & 4) != 0);
                Assert.Equal(mask == 7, OutBit(and3.sim, and3.chip, "Y"));
            }
            var or4 = MakeChip(ComponentKind.Or, "or", new[] { "A", "B", "C", "D" }, new Dictionary<string, string> { ["Inputs"] = "4" });
            or4.sim.SetInput(or4.inputs["A"].Id, false);
            or4.sim.SetInput(or4.inputs["B"].Id, false);
            or4.sim.SetInput(or4.inputs["C"].Id, false);
            or4.sim.SetInput(or4.inputs["D"].Id, true);
            Assert.True(OutBit(or4.sim, or4.chip, "Y"));
        }

        /// <summary>
        /// Tests that floating inputs should produce unknown and diagnostics
        /// </summary>
        [Fact]
        public void FloatingInputs_ShouldProduceUnknownAndDiagnostics()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent gate = Add(p, ComponentKind.And, "and", 200, 100);
            CircuitComponent led = Add(p, ComponentKind.Led, "led", 420, 100);
            Wire(p, gate, "Y", led, "A");
            CircuitSimulation sim = new CircuitSimulation(p);
            Assert.Equal(LogicState.Unknown, sim.GetTerminalSignal(gate.Id + ".Y").State);
            List<CircuitDiagnostic> diags = ErrorDetector.Diagnose(p, sim);
            Assert.Contains(diags, d => d.Code == "FLOATING_INPUT" && d.TerminalId == gate.Id + ".A");
            Assert.Contains(diags, d => d.Code == "FLOATING_INPUT" && d.TerminalId == gate.Id + ".B");
        }

        /// <summary>
        /// Tests that tri state buffer should support high z and bus conflict detection
        /// </summary>
        [Fact]
        public void TriStateBuffer_ShouldSupportHighZAndBusConflictDetection()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent d1 = Add(p, ComponentKind.Switch, "switch", 40, 60, null, "D1");
            CircuitComponent d2 = Add(p, ComponentKind.Switch, "switch", 40, 160, null, "D2");
            CircuitComponent e1 = Add(p, ComponentKind.Switch, "switch", 40, 260, null, "E1");
            CircuitComponent e2 = Add(p, ComponentKind.Switch, "switch", 40, 360, null, "E2");
            CircuitComponent b1 = Add(p, ComponentKind.TriStateBuffer, "tristate", 220, 80, null, "B1");
            CircuitComponent b2 = Add(p, ComponentKind.TriStateBuffer, "tristate", 220, 220, null, "B2");
            CircuitComponent led = Add(p, ComponentKind.Led, "led", 440, 140);
            Wire(p, d1, "Q", b1, "A"); Wire(p, e1, "Q", b1, "EN");
            Wire(p, d2, "Q", b2, "A"); Wire(p, e2, "Q", b2, "EN");
            // Both outputs connect to the same input net -> shared tri-state bus.
            Assert.True(p.Connect(b1.FindTerminal("Y").Id, led.FindTerminal("A").Id).Success);
            Assert.True(p.Connect(b2.FindTerminal("Y").Id, led.FindTerminal("A").Id).Success);
            CircuitSimulation sim = new CircuitSimulation(p);
            sim.SetInput(d1.Id, false); sim.SetInput(d2.Id, true); sim.SetInput(e1.Id, false); sim.SetInput(e2.Id, false);
            Assert.Equal(LogicState.HighZ, sim.GetTerminalSignal(led.Id + ".A").State);
            sim.SetInput(e1.Id, true);
            Assert.Equal(LogicState.Low, sim.GetTerminalSignal(led.Id + ".A").State);
            sim.SetInput(e1.Id, false); sim.SetInput(d2.Id, true); sim.SetInput(e2.Id, true);
            Assert.Equal(LogicState.High, sim.GetTerminalSignal(led.Id + ".A").State);
            sim.SetInput(d2.Id, false);
            sim.SetInput(d1.Id, true); sim.SetInput(e1.Id, true);
            Assert.Equal(LogicState.Unknown, sim.GetTerminalSignal(led.Id + ".A").State);
            Assert.Contains(ErrorDetector.Diagnose(p, sim), d => d.Code == "OUTPUT_CONFLICT" && d.Severity == DiagnosticSeverity.Error);
            sim.SetInput(e1.Id, false);
            Assert.Equal(LogicState.Low, sim.GetTerminalSignal(led.Id + ".A").State);
            Assert.DoesNotContain(ErrorDetector.Diagnose(p, sim), d => d.Code == "OUTPUT_CONFLICT");
        }

        /// <summary>
        /// Tests that multiplexer demultiplexer encoder decoder comparator should work
        /// </summary>
        [Fact]
        public void MultiplexerDemultiplexerEncoderDecoderComparator_ShouldWork()
        {
            var mux = MakeChip(ComponentKind.Mux, "mux", new[] { "D0", "D1", "D2", "D3", "S0", "S1" });
            mux.sim.SetInput(mux.inputs["D0"].Id, false); mux.sim.SetInput(mux.inputs["D1"].Id, true);
            mux.sim.SetInput(mux.inputs["D2"].Id, false); mux.sim.SetInput(mux.inputs["D3"].Id, true);
            for (int s = 0; s < 4; s++)
            {
                mux.sim.SetInput(mux.inputs["S0"].Id, (s & 1) != 0);
                mux.sim.SetInput(mux.inputs["S1"].Id, (s & 2) != 0);
                Assert.Equal((s & 1) == 1, OutBit(mux.sim, mux.chip, "Y"));
            }

            CircuitProject dp = new CircuitProject();
            CircuitComponent dmD = Add(dp, ComponentKind.Switch, "switch", 40, 40, null, "D");
            CircuitComponent dmS0 = Add(dp, ComponentKind.Switch, "switch", 40, 100, null, "S0");
            CircuitComponent dmS1 = Add(dp, ComponentKind.Switch, "switch", 40, 160, null, "S1");
            CircuitComponent demux = Add(dp, ComponentKind.Demux, "demux", 250, 120);
            Wire(dp, dmD, "Q", demux, "D"); Wire(dp, dmS0, "Q", demux, "S0"); Wire(dp, dmS1, "Q", demux, "S1");
            CircuitSimulation dsim = new CircuitSimulation(dp);
            dsim.SetInput(dmD.Id, true);
            for (int s = 0; s < 4; s++)
            {
                dsim.SetInput(dmS0.Id, (s & 1) != 0); dsim.SetInput(dmS1.Id, (s & 2) != 0);
                for (int o = 0; o < 4; o++)
                    Assert.Equal(o == s, OutBit(dsim, demux, "Y" + o));
            }

            var enc = MakeChip(ComponentKind.Encoder, "encoder", new[] { "I0", "I1", "I2", "I3" });
            enc.sim.SetInput(enc.inputs["I0"].Id, false); enc.sim.SetInput(enc.inputs["I1"].Id, false);
            enc.sim.SetInput(enc.inputs["I2"].Id, true); enc.sim.SetInput(enc.inputs["I3"].Id, false);
            Assert.True(OutBit(enc.sim, enc.chip, "VALID"));
            Assert.False(OutBit(enc.sim, enc.chip, "Y0"));
            Assert.True(OutBit(enc.sim, enc.chip, "Y1"));

            var dec = MakeChip(ComponentKind.Decoder, "decoder", new[] { "A0", "A1", "EN" });
            dec.sim.SetInput(dec.inputs["EN"].Id, false); dec.sim.SetInput(dec.inputs["A0"].Id, true);
            for (int o = 0; o < 4; o++) Assert.False(OutBit(dec.sim, dec.chip, "Y" + o));
            dec.sim.SetInput(dec.inputs["EN"].Id, true); dec.sim.SetInput(dec.inputs["A0"].Id, true); dec.sim.SetInput(dec.inputs["A1"].Id, false);
            Assert.True(OutBit(dec.sim, dec.chip, "Y1"));
            Assert.False(OutBit(dec.sim, dec.chip, "Y0"));

            var cmp = MakeChip(ComponentKind.Comparator, "comparator", new[] { "A", "B" });
            cmp.sim.SetInput(cmp.inputs["A"].Id, false); cmp.sim.SetInput(cmp.inputs["B"].Id, true);
            Assert.True(OutBit(cmp.sim, cmp.chip, "LT"));
            Assert.False(OutBit(cmp.sim, cmp.chip, "EQ"));
            cmp.sim.SetInput(cmp.inputs["A"].Id, true); cmp.sim.SetInput(cmp.inputs["B"].Id, true);
            Assert.True(OutBit(cmp.sim, cmp.chip, "EQ"));
            cmp.sim.SetInput(cmp.inputs["B"].Id, false);
            Assert.True(OutBit(cmp.sim, cmp.chip, "GT"));
        }

        /// <summary>
        /// Tests that adders subtractor and alu should compute correct results
        /// </summary>
        [Fact]
        public void AddersSubtractorAndAlu_ShouldComputeCorrectResults()
        {
            var ha = MakeChip(ComponentKind.HalfAdder, "half_adder", new[] { "A", "B" });
            ha.sim.SetInput(ha.inputs["A"].Id, true); ha.sim.SetInput(ha.inputs["B"].Id, true);
            Assert.False(OutBit(ha.sim, ha.chip, "SUM")); Assert.True(OutBit(ha.sim, ha.chip, "CARRY"));
            var fa = MakeChip(ComponentKind.FullAdder, "full_adder", new[] { "A", "B", "CIN" });
            for (int m = 0; m < 8; m++)
            {
                fa.sim.SetInput(fa.inputs["A"].Id, (m & 1) != 0); fa.sim.SetInput(fa.inputs["B"].Id, (m & 2) != 0); fa.sim.SetInput(fa.inputs["CIN"].Id, (m & 4) != 0);
                int sum = ((m & 1) != 0 ? 1 : 0) + ((m & 2) != 0 ? 1 : 0) + ((m & 4) != 0 ? 1 : 0);
                Assert.Equal((sum & 1) == 1, OutBit(fa.sim, fa.chip, "SUM"));
                Assert.Equal(sum >= 2, OutBit(fa.sim, fa.chip, "COUT"));
            }

            CircuitProject p = new CircuitProject();
            CircuitComponent a = Add(p, ComponentKind.DipSwitch, "dip", 30, 50, new Dictionary<string, string> { ["Bits"] = "4", ["Value"] = "9" });
            CircuitComponent b = Add(p, ComponentKind.DipSwitch, "dip", 30, 180, new Dictionary<string, string> { ["Bits"] = "4", ["Value"] = "6" });
            CircuitComponent ma = Add(p, ComponentKind.BusMerger, "bus_merger", 170, 50, new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent mb = Add(p, ComponentKind.BusMerger, "bus_merger", 170, 180, new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent adder = Add(p, ComponentKind.Adder, "adder", 340, 80, new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent sub = Add(p, ComponentKind.Subtractor, "subtractor", 340, 260, new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent alu = Add(p, ComponentKind.Alu, "alu", 520, 160, new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent op0 = Add(p, ComponentKind.Switch, "switch", 30, 320, null, "OP0");
            CircuitComponent op1 = Add(p, ComponentKind.Switch, "switch", 30, 380, null, "OP1");
            CircuitComponent cin = Add(p, ComponentKind.Switch, "switch", 30, 440, null, "CIN");
            CircuitComponent bin = Add(p, ComponentKind.Switch, "switch", 30, 500, null, "BIN");
            for (int i = 0; i < 4; i++)
            {
                Wire(p, a, "Q" + i, ma, "B" + i); Wire(p, b, "Q" + i, mb, "B" + i);
            }
            Wire(p, ma, "D", adder, "A"); Wire(p, mb, "D", adder, "B"); Wire(p, cin, "Q", adder, "CIN");
            Wire(p, ma, "D", sub, "A"); Wire(p, mb, "D", sub, "B"); Wire(p, bin, "Q", sub, "BIN");
            Wire(p, ma, "D", alu, "A"); Wire(p, mb, "D", alu, "B");
            Wire(p, op0, "Q", alu, "OP0"); Wire(p, op1, "Q", alu, "OP1");
            CircuitSimulation sim = new CircuitSimulation(p);
            Assert.Equal(15, SignalMath.AsValue(sim.GetTerminalSignal(adder.Id + ".SUM"), 4));
            Assert.Equal(0, SignalMath.AsBit(sim.GetTerminalSignal(adder.Id + ".COUT")));
            Assert.Equal(3, SignalMath.AsValue(sim.GetTerminalSignal(sub.Id + ".DIFF"), 4));
            Assert.Equal(0, SignalMath.AsBit(sim.GetTerminalSignal(sub.Id + ".BOUT")));
            (int op, int expected)[] cases = { (0, 15), (1, 3), (2, 9 & 6), (3, 9 | 6) };
            foreach (var c in cases)
            {
                sim.SetInput(op0.Id, (c.op & 1) != 0);
                sim.SetInput(op1.Id, (c.op & 2) != 0);
                Assert.Equal(c.expected, SignalMath.AsValue(sim.GetTerminalSignal(alu.Id + ".Y"), 4));
                Assert.Equal(c.expected == 0 ? 1 : 0, SignalMath.AsBit(sim.GetTerminalSignal(alu.Id + ".ZERO")));
            }
            sim.SetInputValue(a.Id, 3); sim.SetInputValue(b.Id, 9);
            sim.SetInput(op0.Id, false); sim.SetInput(op1.Id, false);
            Assert.Equal(12, SignalMath.AsValue(sim.GetTerminalSignal(alu.Id + ".Y"), 4));
            Assert.Equal(0, SignalMath.AsBit(sim.GetTerminalSignal(alu.Id + ".CARRY")));
        }

        /// <summary>
        /// Tests that buses should split merge pass and detect width mismatch
        /// </summary>
        [Fact]
        public void Buses_ShouldSplitMergePassAndDetectWidthMismatch()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent sel = Add(p, ComponentKind.Selector, "selector", 40, 80, new Dictionary<string, string> { ["Width"] = "4", ["Value"] = "10" });
            CircuitComponent bus = Add(p, ComponentKind.BusCustom, "bus_custom", 220, 80, new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent split = Add(p, ComponentKind.BusSplitter, "bus_splitter", 400, 80, new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent merge = Add(p, ComponentKind.BusMerger, "bus_merger", 580, 80, new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent split2 = Add(p, ComponentKind.BusSplitter, "bus_splitter", 760, 80, new Dictionary<string, string> { ["Width"] = "4" });
            Wire(p, sel, "Q", bus, "A"); Wire(p, bus, "Y", split, "D");
            for (int i = 0; i < 4; i++) Wire(p, split, "B" + i, merge, "B" + i);
            Wire(p, merge, "D", split2, "D");
            CircuitSimulation sim = new CircuitSimulation(p);
            Assert.Equal(10, SignalMath.AsValue(sim.GetTerminalSignal(split2.Id + ".D"), 4));
            Assert.True(SignalMath.AsBit(sim.GetTerminalSignal(split2.Id + ".B1")) == 1);
            Assert.True(SignalMath.AsBit(sim.GetTerminalSignal(split2.Id + ".B3")) == 1);
            Assert.True(SignalMath.AsBit(sim.GetTerminalSignal(split2.Id + ".B2")) == 0);

            CircuitComponent bus8 = Add(p, ComponentKind.Bus8, "bus8", 220, 300);
            CircuitComponent sel2 = Add(p, ComponentKind.Selector, "selector", 40, 300, new Dictionary<string, string> { ["Width"] = "4", ["Value"] = "1" });
            var bad = p.Connect(sel2.FindTerminal("Q").Id, bus8.FindTerminal("A").Id);
            Assert.False(bad.Success);
            Assert.Contains("width", bad.Message, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Tests that propagation delay should delay output by configured ticks
        /// </summary>
        [Fact]
        public void PropagationDelay_ShouldDelayOutputByConfiguredTicks()
        {
            var c = MakeChip(ComponentKind.And, "and", new[] { "A", "B" }, new Dictionary<string, string> { ["DelayTicks"] = "2" });
            c.sim.SetInput(c.inputs["A"].Id, true);
            c.sim.SetInput(c.inputs["B"].Id, true);
            // SetInput propagates with the configured delay pending.
            Assert.Equal(LogicState.Low, c.sim.GetTerminalSignal(c.chip.Id + ".Y").State);
            c.sim.StepTick();
            Assert.Equal(LogicState.Low, c.sim.GetTerminalSignal(c.chip.Id + ".Y").State);
            c.sim.StepTick();
            Assert.Equal(LogicState.High, c.sim.GetTerminalSignal(c.chip.Id + ".Y").State);
        }

        /// <summary>
        /// Tests that combinational cycle and oscillation should be detected without hanging
        /// </summary>
        [Fact]
        public void CombinationalCycleAndOscillation_ShouldBeDetectedWithoutHanging()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent n1 = Add(p, ComponentKind.Not, "not", 100, 100);
            CircuitComponent n2 = Add(p, ComponentKind.Not, "not", 300, 100);
            Assert.True(p.Connect(n1.FindTerminal("Y").Id, n2.FindTerminal("A").Id).Success);
            Assert.True(p.Connect(n2.FindTerminal("Y").Id, n1.FindTerminal("A").Id).Success);
            CircuitSimulation sim = new CircuitSimulation(p);
            sim.Stabilize();
            List<CircuitDiagnostic> diags = ErrorDetector.Diagnose(p, sim);
            Assert.Contains(diags, d => d.Code == "COMBINATIONAL_LOOP");

            // D latch + NOT feedback produces a runtime oscillation.
            CircuitProject op = new CircuitProject();
            CircuitComponent dl = Add(op, ComponentKind.DLatch, "d_latch", 200, 100);
            CircuitComponent not = Add(op, ComponentKind.Not, "not", 420, 100);
            CircuitComponent en = Add(op, ComponentKind.Switch, "switch", 60, 220, null, "EN");
            Wire(op, en, "Q", dl, "EN");
            Wire(op, dl, "Q", not, "A");
            Wire(op, not, "Y", dl, "D");
            CircuitSimulation osim = new CircuitSimulation(op);
            osim.SetInput(en.Id, true);
            osim.Stabilize();
            Assert.True(osim.HadOscillation || ErrorDetector.Diagnose(op, osim).Any(d => d.Code == "OSCILLATION"));
            Assert.True(osim.TickCount < 100);
        }

        /// <summary>
        /// Tests that large circuit should only reevaluate affected branch
        /// </summary>
        [Fact]
        public void LargeCircuit_ShouldOnlyReevaluateAffectedBranch()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent source = Add(p, ComponentKind.Switch, "switch", 0, 0, null, "SRC");
            CircuitComponent prev = source;
            string prevPin = "Q";
            for (int i = 0; i < 60; i++)
            {
                CircuitComponent buf = Add(p, ComponentKind.Buffer, "buffer", 80 + i * 70, 0);
                Wire(p, prev, prevPin, buf, "A");
                prev = buf; prevPin = "Y";
            }
            for (int i = 0; i < 60; i++)
            {
                CircuitComponent sw = Add(p, ComponentKind.Switch, "switch", 80 + i * 70, 240);
                CircuitComponent sw2 = Add(p, ComponentKind.Switch, "switch", 80 + i * 70, 300);
                CircuitComponent and = Add(p, ComponentKind.And, "and", 80 + i * 70, 380);
                Wire(p, sw, "Q", and, "A"); Wire(p, sw2, "Q", and, "B");
            }
            CircuitSimulation sim = new CircuitSimulation(p);
            sim.SetInput(source.Id, true);
            Assert.True(sim.LastTickEvaluations < sim.NodeList.Count / 2, "Evaluated " + sim.LastTickEvaluations + " of " + sim.NodeList.Count);
            Assert.Equal(LogicState.High, sim.GetTerminalSignal(prev.Id + ".Y").State);
        }
    }
}
