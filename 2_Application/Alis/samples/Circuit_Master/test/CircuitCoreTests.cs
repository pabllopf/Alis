using System;
using Xunit;
namespace Alis.Sample.CircuitMaster.Tests
{
    /// <summary>
    /// The circuit core tests class
    /// </summary>
    public sealed class CircuitCoreTests
    {
        /// <summary>
        /// Builds the gate using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The circuit project circuit component circuit component circuit component gate circuit component led circuit simulation sim</returns>
        private static (CircuitProject p, CircuitComponent a, CircuitComponent b, CircuitComponent gate, CircuitComponent led, CircuitSimulation sim) BuildGate(ComponentKind kind)
        {
            CircuitProject p = new CircuitProject();
            CircuitComponent a = p.AddComponent(ComponentKind.Switch, 0, 0, "switch");
            CircuitComponent b = p.AddComponent(ComponentKind.Switch, 0, 100, "switch");
            CircuitComponent gate = p.AddComponent(kind, 200, 50, kind.ToString().ToLowerInvariant());
            CircuitComponent led = p.AddComponent(ComponentKind.Led, 400, 50, "led");
            Assert.True(p.Connect(a.Terminals[0].Id, gate.Terminals[0].Id).Success);
            Assert.True(p.Connect(b.Terminals[0].Id, gate.Terminals[1].Id).Success);
            Assert.True(p.Connect(gate.Terminals[2].Id, led.Terminals[0].Id).Success);
            return (p, a, b, gate, led, new CircuitSimulation(p));
        }
        /// <summary>
        /// Tests that and gate truth table
        /// </summary>
        [Fact]
        public void AndGate_TruthTable()
        {
            var x = BuildGate(ComponentKind.And);
            foreach (int av in new[]{0,1}) foreach(int bv in new[]{0,1})
            {
                x.sim.SetInput(x.a.Id, av==1);
                x.sim.SetInput(x.b.Id, bv==1);
                x.sim.Stabilize();
                Assert.Equal((av & bv) == 1 ? 1u : 0u, x.sim.GetComponentValue(x.led.Id));
            }
        }
        /// <summary>
        /// Tests that xor gate truth table
        /// </summary>
        [Fact]
        public void XorGate_TruthTable()
        {
            var x = BuildGate(ComponentKind.Xor);
            foreach (int av in new[]{0,1}) foreach(int bv in new[]{0,1})
            {
                x.sim.SetInput(x.a.Id, av==1);
                x.sim.SetInput(x.b.Id, bv==1);
                x.sim.Stabilize();
                Assert.Equal((av ^ bv) == 1 ? 1u : 0u, x.sim.GetComponentValue(x.led.Id));
            }
        }
    }
}
