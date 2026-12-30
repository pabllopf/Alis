using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Alis.Sample.CircuitMaster.Tests
{
    /// <summary>
    /// The sequential and memory tests class
    /// </summary>
    public sealed class SequentialAndMemoryTests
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
            var r = p.Connect(a.FindTerminal(ap).Id, b.FindTerminal(bp).Id);
            Assert.True(r.Success, r.Message);
        }

        /// <summary>
        /// Configures the clock using the specified sim
        /// </summary>
        /// <param name="sim">The sim</param>
        private static void ConfigureClock(CircuitSimulation sim)
        {
            foreach (CircuitComponent c in sim.Project.Components.Where(c => c.Kind == ComponentKind.Clock))
            {
                sim.SetProperty(c.Id, "Frequency", "10");
                sim.SetProperty(c.Id, "Duty", "0.5");
                sim.SetProperty(c.Id, "InitialHigh", "0");
                sim.SetProperty(c.Id, "Enabled", "1");
            }
        }

        /// <summary>
        /// Makes the clocked using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="key">The key</param>
        /// <param name="props">The props</param>
        /// <param name="inputPins">The input pins</param>
        /// <returns>A circuit project project and dictionary of string and circuit component inputs and circuit component chip and circuit simulation sim</returns>
        private static (CircuitProject project, Dictionary<string, CircuitComponent> inputs, CircuitComponent chip, CircuitSimulation sim) MakeClocked(
            ComponentKind kind, string key, Dictionary<string, string> props, params string[] inputPins)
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
            CircuitComponent clock = Add(p, ComponentKind.Clock, "clock", 40, y + 30, new Dictionary<string, string> { ["Frequency"] = "10", ["Enabled"] = "1" }, "CLK");
            CircuitComponent chip = Add(p, kind, key, 280, 180, props, kind.ToString());
            foreach (string pin in inputPins) Wire(p, inputs[pin], "Q", chip, pin);
            Wire(p, clock, "Q", chip, "CLK");
            return (p, inputs, chip, new CircuitSimulation(p));
        }

        /// <summary>
        /// Resets the clock using the specified sim
        /// </summary>
        /// <param name="sim">The sim</param>
        private static void ResetClock(CircuitSimulation sim)
        {
            sim.ResetSimulation();
            ConfigureClock(sim);
        }

        /// <summary>
        /// Pulses the sim
        /// </summary>
        /// <param name="sim">The sim</param>
        /// <param name="ms">The ms</param>
        private static void Pulse(CircuitSimulation sim, float ms = 100f) => sim.AdvanceMilliseconds(ms);

        /// <summary>
        /// Bits the sim
        /// </summary>
        /// <param name="sim">The sim</param>
        /// <param name="chip">The chip</param>
        /// <param name="pin">The pin</param>
        /// <returns>The int</returns>
        private static int? Bit(CircuitSimulation sim, CircuitComponent chip, string pin)
        {
            return SignalMath.AsBit(sim.GetTerminalSignal(chip.Id + "." + pin));
        }

        /// <summary>
        /// Tests that sr latch and d latch should remember state
        /// </summary>
        [Fact]
        public void SrLatchAndDLatch_ShouldRememberState()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent s = Add(p, ComponentKind.Switch, "switch", 40, 40, null, "S");
            CircuitComponent r = Add(p, ComponentKind.Switch, "switch", 40, 140, null, "R");
            CircuitComponent latch = Add(p, ComponentKind.SrLatch, "sr_latch", 260, 90);
            Wire(p, s, "Q", latch, "S"); Wire(p, r, "Q", latch, "R");
            CircuitSimulation sim = new CircuitSimulation(p);
            sim.SetInput(s.Id, true); sim.SetInput(r.Id, false);
            Assert.Equal(1, Bit(sim, latch, "Q"));
            sim.SetInput(s.Id, false);
            Assert.Equal(1, Bit(sim, latch, "Q")); // hold
            sim.SetInput(r.Id, true);
            Assert.Equal(0, Bit(sim, latch, "Q"));
            Assert.Equal(1, Bit(sim, latch, "QN"));
            sim.SetInput(s.Id, true);
            Assert.Equal(LogicState.Unknown, sim.GetTerminalSignal(latch.Id + ".Q").State);
            sim.SetInput(s.Id, false);
            Assert.Equal(0, Bit(sim, latch, "Q"));
            sim.SetInput(r.Id, false);
            Assert.Equal(0, Bit(sim, latch, "Q"));

            CircuitProject dp = new CircuitProject();
            CircuitComponent d = Add(dp, ComponentKind.Switch, "switch", 40, 40, null, "D");
            CircuitComponent en = Add(dp, ComponentKind.Switch, "switch", 40, 140, null, "EN");
            CircuitComponent dl = Add(dp, ComponentKind.DLatch, "d_latch", 260, 90);
            Wire(dp, d, "Q", dl, "D"); Wire(dp, en, "Q", dl, "EN");
            CircuitSimulation dsim = new CircuitSimulation(dp);
            dsim.SetInput(d.Id, true); dsim.SetInput(en.Id, true);
            Assert.Equal(1, Bit(dsim, dl, "Q"));
            dsim.SetInput(en.Id, false);
            dsim.SetInput(d.Id, false);
            Assert.Equal(1, Bit(dsim, dl, "Q")); // latched
            dsim.SetInput(en.Id, true);
            Assert.Equal(0, Bit(dsim, dl, "Q"));
        }

        /// <summary>
        /// Tests that d flip flop should capture only on rising edge and hold otherwise
        /// </summary>
        [Fact]
        public void DFlipFlop_ShouldCaptureOnlyOnRisingEdgeAndHoldOtherwise()
        {
            var f = MakeClocked(ComponentKind.DFlipFlop, "d_ff", null, "D");
            ResetClock(f.sim);
            f.sim.SetInput(f.inputs["D"].Id, true);
            Pulse(f.sim);
            Assert.Equal(1, Bit(f.sim, f.chip, "Q"));
            Assert.Equal(0, Bit(f.sim, f.chip, "QN"));
            f.sim.SetInput(f.inputs["D"].Id, false);
            Pulse(f.sim, 40f);
            Assert.Equal(1, Bit(f.sim, f.chip, "Q"));
            Pulse(f.sim, 60f);
            Assert.Equal(0, Bit(f.sim, f.chip, "Q"));
        }

        /// <summary>
        /// Tests that sr jk and t flip flops should implement their truth tables
        /// </summary>
        [Fact]
        public void SrJkAndTFlipFlops_ShouldImplementTheirTruthTables()
        {
            var sr = MakeClocked(ComponentKind.SrFlipFlop, "sr_ff", null, "S", "R");
            ResetClock(sr.sim);
            sr.sim.SetInput(sr.inputs["S"].Id, true); Pulse(sr.sim); Assert.Equal(1, Bit(sr.sim, sr.chip, "Q"));
            sr.sim.SetInput(sr.inputs["S"].Id, false); sr.sim.SetInput(sr.inputs["R"].Id, true); Pulse(sr.sim); Assert.Equal(0, Bit(sr.sim, sr.chip, "Q"));
            sr.sim.SetInput(sr.inputs["R"].Id, false); sr.sim.SetInput(sr.inputs["S"].Id, true); sr.sim.SetInput(sr.inputs["R"].Id, true); Pulse(sr.sim);
            Assert.Equal(LogicState.Unknown, sr.sim.GetTerminalSignal(sr.chip.Id + ".Q").State);

            var jk = MakeClocked(ComponentKind.JkFlipFlop, "jk_ff", null, "J", "K");
            ResetClock(jk.sim);
            jk.sim.SetInput(jk.inputs["J"].Id, true); jk.sim.SetInput(jk.inputs["K"].Id, false); Pulse(jk.sim); Assert.Equal(1, Bit(jk.sim, jk.chip, "Q"));
            jk.sim.SetInput(jk.inputs["J"].Id, false); jk.sim.SetInput(jk.inputs["K"].Id, true); Pulse(jk.sim); Assert.Equal(0, Bit(jk.sim, jk.chip, "Q"));
            jk.sim.SetInput(jk.inputs["J"].Id, true); jk.sim.SetInput(jk.inputs["K"].Id, true); Pulse(jk.sim); Assert.Equal(1, Bit(jk.sim, jk.chip, "Q"));
            Pulse(jk.sim); Assert.Equal(0, Bit(jk.sim, jk.chip, "Q"));
            jk.sim.SetInput(jk.inputs["J"].Id, false); jk.sim.SetInput(jk.inputs["K"].Id, false); Pulse(jk.sim); Assert.Equal(0, Bit(jk.sim, jk.chip, "Q"));

            var t = MakeClocked(ComponentKind.TFlipFlop, "t_ff", null, "T");
            ResetClock(t.sim);
            t.sim.SetInput(t.inputs["T"].Id, true);
            Pulse(t.sim); Assert.Equal(1, Bit(t.sim, t.chip, "Q"));
            Pulse(t.sim); Assert.Equal(0, Bit(t.sim, t.chip, "Q"));
            t.sim.SetInput(t.inputs["T"].Id, false);
            Pulse(t.sim); Assert.Equal(0, Bit(t.sim, t.chip, "Q"));
        }

        /// <summary>
        /// Tests that registers counters and shift register should store and sequence
        /// </summary>
        [Fact]
        public void RegistersCountersAndShiftRegister_ShouldStoreAndSequence()
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent clk = Add(p, ComponentKind.Clock, "clock", 40, 40, new Dictionary<string, string> { ["Frequency"] = "10", ["Enabled"] = "1" });
            CircuitComponent dip = Add(p, ComponentKind.DipSwitch, "dip", 40, 140, new Dictionary<string, string> { ["Bits"] = "4" });
            CircuitComponent merge = Add(p, ComponentKind.BusMerger, "bus_merger", 200, 140, new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent en = Add(p, ComponentKind.Switch, "switch", 40, 260, null, "EN");
            CircuitComponent rst = Add(p, ComponentKind.Switch, "switch", 40, 340, null, "RST");
            CircuitComponent reg = Add(p, ComponentKind.Register, "register", 380, 180, new Dictionary<string, string> { ["Width"] = "4" });
            for (int i = 0; i < 4; i++) Wire(p, dip, "Q" + i, merge, "B" + i);
            Wire(p, merge, "D", reg, "D"); Wire(p, clk, "Q", reg, "CLK"); Wire(p, en, "Q", reg, "EN"); Wire(p, rst, "Q", reg, "RST");
            CircuitSimulation sim = new CircuitSimulation(p);
            sim.ResetSimulation(); ConfigureClock(sim);
            sim.SetInputValue(dip.Id, 5); sim.SetInput(en.Id, true);
            Pulse(sim);
            Assert.Equal(5, SignalMath.AsValue(sim.GetTerminalSignal(reg.Id + ".Q"), 4));
            sim.SetInputValue(dip.Id, 9); sim.SetInput(en.Id, false); Pulse(sim);
            Assert.Equal(5, SignalMath.AsValue(sim.GetTerminalSignal(reg.Id + ".Q"), 4));
            sim.SetInput(en.Id, true); Pulse(sim);
            Assert.Equal(9, SignalMath.AsValue(sim.GetTerminalSignal(reg.Id + ".Q"), 4));
            sim.SetInput(rst.Id, true); sim.AdvanceMilliseconds(10f);
            Assert.Equal(0, SignalMath.AsValue(sim.GetTerminalSignal(reg.Id + ".Q"), 4));

            var counter = MakeClocked(ComponentKind.BinaryCounter, "binary_counter", new Dictionary<string, string> { ["Width"] = "3" }, "EN", "RST");
            ResetClock(counter.sim);
            counter.sim.SetInput(counter.inputs["EN"].Id, true);
            int[] expected = { 1, 2, 3, 4, 5, 6, 7, 0, 1 };
            for (int i = 0; i < expected.Length; i++)
            {
                Pulse(counter.sim);
                Assert.Equal((uint)expected[i], counter.sim.GetComponentValue(counter.chip.Id));
                if (i == 7) Assert.Equal(1, Bit(counter.sim, counter.chip, "CO"));
            }
            counter.sim.SetInput(counter.inputs["RST"].Id, true); counter.sim.AdvanceMilliseconds(10f);
            Assert.Equal(0u, counter.sim.GetComponentValue(counter.chip.Id));

            var decade = MakeClocked(ComponentKind.DecadeCounter, "decade_counter", null, "EN", "RST");
            ResetClock(decade.sim);
            decade.sim.SetInput(decade.inputs["EN"].Id, true);
            for (int i = 1; i <= 10; i++)
            {
                Pulse(decade.sim);
                Assert.Equal((uint)(i % 10), decade.sim.GetComponentValue(decade.chip.Id));
            }
            Assert.Equal(1, Bit(decade.sim, decade.chip, "CO"));

            var shift = MakeClocked(ComponentKind.ShiftRegister, "shift_register", new Dictionary<string, string> { ["Width"] = "4" }, "D", "DIR", "RST");
            ResetClock(shift.sim);
            shift.sim.SetInput(shift.inputs["D"].Id, true); shift.sim.SetInput(shift.inputs["DIR"].Id, false);
            Pulse(shift.sim);
            Assert.Equal(1u, shift.sim.GetComponentValue(shift.chip.Id));
            shift.sim.SetInput(shift.inputs["D"].Id, false);
            Pulse(shift.sim);
            Assert.Equal(2u, shift.sim.GetComponentValue(shift.chip.Id));
            shift.sim.SetInput(shift.inputs["D"].Id, true); shift.sim.SetInput(shift.inputs["DIR"].Id, true);
            Pulse(shift.sim);
            Assert.Equal(9u, shift.sim.GetComponentValue(shift.chip.Id));

            var prog = MakeClocked(ComponentKind.ProgrammableCounter, "prog_counter", new Dictionary<string, string> { ["Target"] = "3", ["Width"] = "4" }, "EN", "RST");
            ResetClock(prog.sim);
            prog.sim.SetInput(prog.inputs["EN"].Id, true);
            Pulse(prog.sim); Assert.Equal(1u, prog.sim.GetComponentValue(prog.chip.Id)); Assert.Equal(0, Bit(prog.sim, prog.chip, "DONE"));
            Pulse(prog.sim); Pulse(prog.sim);
            Assert.Equal(3u, prog.sim.GetComponentValue(prog.chip.Id)); Assert.Equal(1, Bit(prog.sim, prog.chip, "DONE"));
            Pulse(prog.sim);
            Assert.Equal(3u, prog.sim.GetComponentValue(prog.chip.Id));
        }

        /// <summary>
        /// Tests that memory bit register file ram and rom should read write memory
        /// </summary>
        [Fact]
        public void MemoryBitRegisterFileRamAndRom_ShouldReadWriteMemory()
        {
            CircuitProject bp = new CircuitProject();
            CircuitComponent d = Add(bp, ComponentKind.Switch, "switch", 40, 40, null, "D");
            CircuitComponent we = Add(bp, ComponentKind.Switch, "switch", 40, 140, null, "WE");
            CircuitComponent bit = Add(bp, ComponentKind.MemoryBit, "memory_bit", 260, 90);
            Wire(bp, d, "Q", bit, "D"); Wire(bp, we, "Q", bit, "WE");
            CircuitSimulation bsim = new CircuitSimulation(bp);
            bsim.SetInput(d.Id, true); bsim.SetInput(we.Id, true); Assert.Equal(1, Bit(bsim, bit, "Q"));
            bsim.SetInput(we.Id, false); bsim.SetInput(d.Id, false); Assert.Equal(1, Bit(bsim, bit, "Q"));
            bsim.SetInput(we.Id, true); Assert.Equal(0, Bit(bsim, bit, "Q"));

            CircuitProject p = new CircuitProject();
            CircuitComponent clk = Add(p, ComponentKind.Clock, "clock", 40, 30, new Dictionary<string, string> { ["Frequency"] = "10", ["Enabled"] = "1" });
            CircuitComponent dip = Add(p, ComponentKind.DipSwitch, "dip", 40, 120, new Dictionary<string, string> { ["Bits"] = "4", ["Value"] = "7" });
            CircuitComponent dmerge = Add(p, ComponentKind.BusMerger, "bus_merger", 190, 120, new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent addr = Add(p, ComponentKind.Selector, "selector", 40, 250, new Dictionary<string, string> { ["Width"] = "2", ["Value"] = "1" });
            CircuitComponent rfWe = Add(p, ComponentKind.Switch, "switch", 40, 350, null, "WE");
            CircuitComponent rf = Add(p, ComponentKind.RegisterFile, "register_file", 380, 180, new Dictionary<string, string> { ["Width"] = "4", ["Count"] = "4" });
            for (int i = 0; i < 4; i++) Wire(p, dip, "Q" + i, dmerge, "B" + i);
            Wire(p, dmerge, "D", rf, "D"); Wire(p, addr, "Q", rf, "ADDR"); Wire(p, clk, "Q", rf, "CLK"); Wire(p, rfWe, "Q", rf, "WE");
            CircuitSimulation sim = new CircuitSimulation(p);
            sim.ResetSimulation(); ConfigureClock(sim);
            sim.SetInput(rfWe.Id, true); Pulse(sim);
            Assert.Equal(7, SignalMath.AsValue(sim.GetTerminalSignal(rf.Id + ".Q"), 4));
            sim.SetInput(rfWe.Id, false); sim.SetInputValue(addr.Id, 2); sim.Stabilize();
            Assert.Equal(0, SignalMath.AsValue(sim.GetTerminalSignal(rf.Id + ".Q"), 4));
            sim.SetInputValue(addr.Id, 1); sim.SetInputValue(dip.Id, 12); sim.SetInput(rfWe.Id, true); Pulse(sim);
            Assert.Equal(12, SignalMath.AsValue(sim.GetTerminalSignal(rf.Id + ".Q"), 4));

            CircuitProject rp = new CircuitProject();
            CircuitComponent rclk = Add(rp, ComponentKind.Clock, "clock", 40, 20, new Dictionary<string, string> { ["Frequency"] = "10", ["Enabled"] = "1" });
            CircuitComponent rdip = Add(rp, ComponentKind.DipSwitch, "dip", 40, 110, new Dictionary<string, string> { ["Bits"] = "4", ["Value"] = "8" });
            CircuitComponent rmerge = Add(rp, ComponentKind.BusMerger, "bus_merger", 190, 110, new Dictionary<string, string> { ["Width"] = "4" });
            CircuitComponent raddr = Add(rp, ComponentKind.Selector, "selector", 40, 240, new Dictionary<string, string> { ["Width"] = "2", ["Value"] = "2" });
            CircuitComponent rwe = Add(rp, ComponentKind.Switch, "switch", 40, 340, null, "WE");
            CircuitComponent ram = Add(rp, ComponentKind.Ram, "ram", 380, 180, new Dictionary<string, string> { ["Width"] = "4", ["AddrBits"] = "2" });
            for (int i = 0; i < 4; i++) Wire(rp, rdip, "Q" + i, rmerge, "B" + i);
            Wire(rp, rmerge, "D", ram, "D"); Wire(rp, raddr, "Q", ram, "ADDR"); Wire(rp, rclk, "Q", ram, "CLK"); Wire(rp, rwe, "Q", ram, "WE");
            CircuitSimulation rsim = new CircuitSimulation(rp);
            rsim.ResetSimulation(); ConfigureClock(rsim);
            rsim.SetInput(rwe.Id, true); Pulse(rsim);
            Assert.Equal(8, SignalMath.AsValue(rsim.GetTerminalSignal(ram.Id + ".Q"), 4));
            rsim.SetInput(rwe.Id, false); rsim.SetInputValue(raddr.Id, 0); rsim.Stabilize();
            Assert.Equal(0, SignalMath.AsValue(rsim.GetTerminalSignal(ram.Id + ".Q"), 4));
            Assert.True(rsim.WriteMemoryValue(ram.Id, 0, 13));
            Assert.Equal(13, SignalMath.AsValue(rsim.GetTerminalSignal(ram.Id + ".Q"), 4));
            Assert.Equal(13u, rsim.GetComponentMemory(ram.Id)[0]);

            CircuitProject op = new CircuitProject();
            CircuitComponent oaddr = Add(op, ComponentKind.Selector, "selector", 40, 100, new Dictionary<string, string> { ["Width"] = "2", ["Value"] = "0" });
            CircuitComponent rom = Add(op, ComponentKind.Rom, "rom", 280, 100, new Dictionary<string, string> { ["Width"] = "4", ["AddrBits"] = "2", ["Data"] = "A5F0" });
            Wire(op, oaddr, "Q", rom, "ADDR");
            CircuitSimulation osim = new CircuitSimulation(op);
            string expected = "A5F0";
            for (int i = 0; i < 4; i++)
            {
                osim.SetInputValue(oaddr.Id, (uint)i);
                Assert.Equal(Convert.ToInt32(expected[i].ToString(), 16), SignalMath.AsValue(osim.GetTerminalSignal(rom.Id + ".Q"), 4));
            }
        }

        /// <summary>
        /// Tests that control timing and automation components should respond to clocks and time
        /// </summary>
        [Fact]
        public void ControlTimingAndAutomationComponents_ShouldRespondToClocksAndTime()
        {
            var seq = MakeClocked(ComponentKind.SequenceGenerator, "sequence", new Dictionary<string, string> { ["Steps"] = "3" }, "EN", "RST");
            ResetClock(seq.sim);
            seq.sim.SetInput(seq.inputs["EN"].Id, true);
            for (int step = 0; step < 3; step++)
            {
                Assert.Equal(step == 0 ? 1 : 0, Bit(seq.sim, seq.chip, "Q0"));
                Assert.Equal(step == 1 ? 1 : 0, Bit(seq.sim, seq.chip, "Q1"));
                Assert.Equal(step == 2 ? 1 : 0, Bit(seq.sim, seq.chip, "Q2"));
                Pulse(seq.sim);
            }
            Assert.Equal(1, Bit(seq.sim, seq.chip, "Q0"));

            var state = MakeClocked(ComponentKind.StateController, "state_controller", null, "IN");
            ResetClock(state.sim);
            state.sim.SetInput(state.inputs["IN"].Id, true);
            Pulse(state.sim);
            Assert.Equal(1, Bit(state.sim, state.chip, "S0"));
            Pulse(state.sim);
            Assert.Equal(0, Bit(state.sim, state.chip, "S0"));
            Assert.Equal(1, Bit(state.sim, state.chip, "S1"));
            Pulse(state.sim);
            Assert.Equal(1, Bit(state.sim, state.chip, "S0"));
            Assert.Equal(1, Bit(state.sim, state.chip, "S1"));

            CircuitProject p = new CircuitProject();
            CircuitComponent en = Add(p, ComponentKind.Switch, "switch", 40, 40, null, "EN");
            CircuitComponent rst = Add(p, ComponentKind.Switch, "switch", 40, 130, null, "RST");
            CircuitComponent timer = Add(p, ComponentKind.Timer, "timer", 240, 60, new Dictionary<string, string> { ["DurationMs"] = "500" });
            CircuitComponent tc = Add(p, ComponentKind.TimeComparator, "time_comparator", 240, 240, new Dictionary<string, string> { ["DurationMs"] = "100" });
            CircuitComponent auto = Add(p, ComponentKind.AutomationModule, "automation_module", 240, 420, new Dictionary<string, string> { ["StepMs"] = "200" });
            Wire(p, en, "Q", timer, "EN"); Wire(p, rst, "Q", timer, "RST");
            Wire(p, en, "Q", tc, "EN"); Wire(p, rst, "Q", tc, "RST");
            Wire(p, en, "Q", auto, "EN"); Wire(p, rst, "Q", auto, "RST");
            CircuitSimulation sim = new CircuitSimulation(p);
            sim.ResetSimulation();
            sim.SetInput(en.Id, true);
            sim.AdvanceMilliseconds(40f);
            Assert.Equal(0, Bit(sim, timer, "Q"));
            sim.AdvanceMilliseconds(500f);
            Assert.Equal(1, Bit(sim, timer, "Q"));
            sim.SetInput(en.Id, false);
            sim.AdvanceMilliseconds(10f);
            Assert.Equal(0, Bit(sim, timer, "Q"));
            sim.SetInput(en.Id, true);
            sim.AdvanceMilliseconds(50f);
            Assert.Equal(1, Bit(sim, tc, "LT"));
            sim.AdvanceMilliseconds(50f);
            Assert.Equal(1, Bit(sim, tc, "EQ"));
            sim.AdvanceMilliseconds(10f);
            Assert.Equal(1, Bit(sim, tc, "GT"));
            sim.ResetSimulation();
            sim.SetInput(en.Id, true);
            Assert.Equal(1, Bit(sim, auto, "Q0"));
            sim.AdvanceMilliseconds(200f);
            Assert.Equal(1, Bit(sim, auto, "Q1"));
            sim.AdvanceMilliseconds(200f);
            Assert.Equal(1, Bit(sim, auto, "Q2"));
            sim.AdvanceMilliseconds(200f);
            Assert.Equal(1, Bit(sim, auto, "Q0"));
        }
    }
}
