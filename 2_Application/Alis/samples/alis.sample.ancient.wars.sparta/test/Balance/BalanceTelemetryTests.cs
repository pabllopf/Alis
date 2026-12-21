//  --------------------------------------------------------------------------
//  File:BalanceTelemetryTests.cs
//  F5-03 headless balance telemetry across campaigns and faction mirror matches
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Balance;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Balance
{
    /// <summary>Runs headless telemetry to keep balance measurement reproducible.</summary>
    public class BalanceTelemetryTests
    {
        /// <summary>A catalog mission runs headless and produces CSV metrics.</summary>
        [Fact]
        public void ShouldProduceTelemetryForCampaignMission()
        {
            BalanceReport report = BalanceTelemetry.RunMission(TestWorld.Database(), "thermopylae", 25f, 99UL);
            Assert.Equal("thermopylae", report.Scenario);
            Assert.InRange(report.SimulatedSeconds, 0.1f, 25.1f);
            Assert.True(report.Collected.ContainsKey(0));
            string csv = report.ToCsv();
            Assert.StartsWith("thermopylae,", csv);
            Assert.Equal(10, csv.Split(',').Length);
        }

        /// <summary>Mirror matches for all three factions run economically and deterministically.</summary>
        [Theory]
        [InlineData("lacedaemonians")]
        [InlineData("persians")]
        [InlineData("egyptians")]
        public void ShouldRunAiMirrorMatchForEachFaction(string faction)
        {
            BalanceReport first = BalanceTelemetry.RunMirror(TestWorld.Database(), "persia_plain", faction, "normal", 50f, 1234UL);
            BalanceReport second = BalanceTelemetry.RunMirror(TestWorld.Database(), "persia_plain", faction, "normal", 50f, 1234UL);
            Assert.Equal(first.ToCsv(), second.ToCsv());
            Assert.Equal(first.SimulatedSeconds, second.SimulatedSeconds, 3);
            Assert.True(first.UnitsAlive.ContainsKey(0));
            Assert.True(first.UnitsAlive.ContainsKey(1));
            Assert.Equal(BalanceTelemetry.CsvHeader.Split(',').Length, first.ToCsv().Split(',').Length);
        }
    }
}
