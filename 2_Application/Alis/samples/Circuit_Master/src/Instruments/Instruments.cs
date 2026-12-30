// --------------------------------------------------------------------------
//  File:Instruments.cs
//  Alis: CIRCUIT MASTER - multimeter, logic analyzer, oscilloscope and signal generator tools
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The multimeter reading class
    /// </summary>
    public sealed class MultimeterReading
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string TerminalId = string.Empty;
        /// <summary>
        /// The state
        /// </summary>
        public LogicState State;
        /// <summary>
        /// The value
        /// </summary>
        public uint Value;
        /// <summary>
        /// The width
        /// </summary>
        public int Width = 1;
        /// <summary>
        /// The voltage
        /// </summary>
        public float Voltage;
        /// <summary>
        /// The connected
        /// </summary>
        public bool Connected;
        /// <summary>
        /// The continuous
        /// </summary>
        public bool Continuous;
        /// <summary>
        /// The open
        /// </summary>
        public bool Open;
        /// <summary>
        /// The empty
        /// </summary>
        public string Display = string.Empty;
    }

    /// <summary>
    /// The signal analysis class
    /// </summary>
    public sealed class SignalAnalysis
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string TerminalId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public int[] Samples = Array.Empty<int>();
        /// <summary>
        /// The rising edges
        /// </summary>
        public int RisingEdges;
        /// <summary>
        /// The falling edges
        /// </summary>
        public int FallingEdges;
        /// <summary>
        /// Gets the value of the edge count
        /// </summary>
        public int EdgeCount => RisingEdges + FallingEdges;
        /// <summary>
        /// The frequency hz
        /// </summary>
        public float FrequencyHz;
        /// <summary>
        /// The period ms
        /// </summary>
        public float PeriodMs;
        /// <summary>
        /// The high ms
        /// </summary>
        public float HighMs;
        /// <summary>
        /// The low ms
        /// </summary>
        public float LowMs;
        /// <summary>
        /// The tick ms
        /// </summary>
        public float TickMs;
        /// <summary>
        /// The has signal
        /// </summary>
        public bool HasSignal;
    }

    /// <summary>
    /// The oscilloscope settings class
    /// </summary>
    public sealed class OscilloscopeSettings
    {
        /// <summary>
        /// The paused
        /// </summary>
        public bool Paused;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChannelA = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChannelB = string.Empty;
        /// <summary>
        /// The time scale
        /// </summary>
        public float TimeScale = 1f;
        /// <summary>
        /// The vertical scale
        /// </summary>
        public float VerticalScale = 1f;
    }

    /// <summary>
    /// The multimeter class
    /// </summary>
    public static class Multimeter
    {
        /// <summary>
        /// Measures the simulation
        /// </summary>
        /// <param name="simulation">The simulation</param>
        /// <param name="terminalId">The terminal id</param>
        /// <returns>The reading</returns>
        public static MultimeterReading Measure(CircuitSimulation simulation, string terminalId)
        {
            MultimeterReading reading = new MultimeterReading { TerminalId = terminalId ?? string.Empty };
            if (simulation == null || string.IsNullOrEmpty(terminalId) || !simulation.TerminalMap.TryGetValue(terminalId, out SimTerminal terminal))
            {
                reading.State = LogicState.HighZ;
                reading.Open = true;
                reading.Display = "OPEN";
                return reading;
            }
            LogicSignal signal = simulation.GetTerminalSignal(terminalId);
            reading.State = signal.State;
            reading.Value = signal.Value;
            reading.Width = terminal.Width;
            reading.Connected = simulation.IsTerminalConnected(terminalId);
            reading.Continuous = simulation.HasDriverOnNet(terminalId) && signal.IsKnown;
            reading.Open = !reading.Connected || signal.State == LogicState.HighZ || !reading.Continuous;
            switch (signal.State)
            {
                case LogicState.Low: reading.Voltage = 0f; break;
                case LogicState.High: reading.Voltage = 5f; break;
                case LogicState.Unknown: reading.Voltage = 2.5f; break;
                default: reading.Voltage = 0f; break;
            }
            if (terminal.Width > 1 && signal.IsKnown)
                reading.Display = "0x" + signal.Value.ToString("X") + "  " + FormatBits(signal.Value, terminal.Width);
            else
                reading.Display = signal.State == LogicState.Low ? "LOW 0.0V" :
                    signal.State == LogicState.High ? "HIGH 5.0V" :
                    signal.State == LogicState.Unknown ? "UNKNOWN" : "HIGH-Z / OPEN";
            return reading;
        }

        /// <summary>
        /// Formats the bits using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="width">The width</param>
        /// <returns>The string</returns>
        public static string FormatBits(uint value, int width)
        {
            char[] chars = new char[Math.Max(1, width)];
            for (int i = 0; i < chars.Length; i++)
            {
                int bit = width - 1 - i;
                chars[i] = ((value >> Math.Max(0, bit)) & 1u) != 0 ? '1' : '0';
            }
            return new string(chars);
        }
    }

    /// <summary>
    /// The logic analyzer class
    /// </summary>
    public static class LogicAnalyzer
    {
        /// <summary>
        /// Analyzes the simulation
        /// </summary>
        /// <param name="simulation">The simulation</param>
        /// <param name="terminalId">The terminal id</param>
        /// <param name="tickMs">The tick ms</param>
        /// <returns>The analysis</returns>
        public static SignalAnalysis Analyze(CircuitSimulation simulation, string terminalId, float tickMs = 10f)
        {
            SignalAnalysis analysis = new SignalAnalysis { TerminalId = terminalId ?? string.Empty, TickMs = tickMs };
            if (simulation == null || string.IsNullOrEmpty(terminalId)) return analysis;
            int[] samples = simulation.GetHistory(terminalId);
            analysis.Samples = samples;
            if (samples.Length == 0) return analysis;
            int firstRise = -1, lastRise = -1, firstFall = -1, lastFall = -1;
            int highCount = 0, lowCount = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                if (samples[i] == 1) highCount++;
                else if (samples[i] == 0) lowCount++;
                if (i > 0)
                {
                    if (samples[i - 1] == 0 && samples[i] == 1)
                    {
                        analysis.RisingEdges++;
                        if (firstRise < 0) firstRise = i;
                        lastRise = i;
                    }
                    else if (samples[i - 1] == 1 && samples[i] == 0)
                    {
                        analysis.FallingEdges++;
                        if (firstFall < 0) firstFall = i;
                        lastFall = i;
                    }
                }
            }
            analysis.HasSignal = highCount + lowCount > 0;
            analysis.HighMs = highCount * tickMs;
            analysis.LowMs = lowCount * tickMs;
            if (analysis.RisingEdges >= 2 && lastRise > firstRise)
            {
                float seconds = (lastRise - firstRise) * tickMs / 1000f;
                analysis.PeriodMs = (lastRise - firstRise) * tickMs / Math.Max(1, analysis.RisingEdges - 1);
                analysis.FrequencyHz = seconds > 0f ? (analysis.RisingEdges - 1) / seconds : 0f;
            }
            else if (analysis.RisingEdges >= 1 && analysis.FallingEdges >= 1)
            {
                int rise = firstRise;
                int fall = -1;
                for (int i = rise + 1; i < samples.Length; i++) if (samples[i - 1] == 1 && samples[i] == 0) { fall = i; break; }
                if (fall > rise)
                {
                    analysis.PeriodMs = (fall - rise) * tickMs;
                    analysis.FrequencyHz = analysis.PeriodMs > 0f ? 1000f / analysis.PeriodMs : 0f;
                }
            }
            return analysis;
        }

        /// <summary>
        /// Measures the frequency using the specified simulation
        /// </summary>
        /// <param name="simulation">The simulation</param>
        /// <param name="terminalId">The terminal id</param>
        /// <returns>The float</returns>
        public static float MeasureFrequency(CircuitSimulation simulation, string terminalId)
        {
            return Analyze(simulation, terminalId).FrequencyHz;
        }
    }

    /// <summary>
    /// The oscilloscope class
    /// </summary>
    public sealed class Oscilloscope
    {
        /// <summary>
        /// Gets the value of the settings
        /// </summary>
        public OscilloscopeSettings Settings { get; } = new OscilloscopeSettings();
        /// <summary>
        /// Gets or sets the value of the channel a samples
        /// </summary>
        public int[] ChannelASamples { get; private set; } = Array.Empty<int>();
        /// <summary>
        /// Gets or sets the value of the channel b samples
        /// </summary>
        public int[] ChannelBSamples { get; private set; } = Array.Empty<int>();

        /// <summary>
        /// Captures the simulation
        /// </summary>
        /// <param name="simulation">The simulation</param>
        /// <param name="channelA">The channel</param>
        /// <param name="channelB">The channel</param>
        public void Capture(CircuitSimulation simulation, string channelA, string channelB = null)
        {
            Settings.ChannelA = channelA ?? string.Empty;
            Settings.ChannelB = channelB ?? string.Empty;
            if (Settings.Paused || simulation == null) return;
            ChannelASamples = simulation.GetHistory(Settings.ChannelA);
            ChannelBSamples = string.IsNullOrEmpty(Settings.ChannelB) ? Array.Empty<int>() : simulation.GetHistory(Settings.ChannelB);
        }

        /// <summary>
        /// Pauses this instance
        /// </summary>
        public void Pause() => Settings.Paused = true;
        /// <summary>
        /// Resumes this instance
        /// </summary>
        public void Resume() => Settings.Paused = false;
        /// <summary>
        /// Sets the time scale using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        public void SetTimeScale(float scale) => Settings.TimeScale = Math.Max(0.1f, Math.Min(16f, scale));
        /// <summary>
        /// Sets the vertical scale using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        public void SetVerticalScale(float scale) => Settings.VerticalScale = Math.Max(0.25f, Math.Min(4f, scale));
    }

    /// <summary>
    /// The signal generator controller class
    /// </summary>
    public static class SignalGeneratorController
    {
        /// <summary>
        /// Creates the project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The circuit component</returns>
        public static CircuitComponent Create(CircuitProject project, float x, float y)
        {
            return project.AddComponent(ComponentKind.SignalGenerator, x, y, "signal_generator");
        }

        /// <summary>
        /// Configures the simulation
        /// </summary>
        /// <param name="simulation">The simulation</param>
        /// <param name="componentId">The component id</param>
        /// <param name="frequency">The frequency</param>
        /// <param name="duty">The duty</param>
        /// <param name="initialHigh">The initial high</param>
        /// <param name="enabled">The enabled</param>
        public static void Configure(CircuitSimulation simulation, string componentId, float frequency, float duty,
            bool initialHigh, bool enabled)
        {
            if (simulation == null) return;
            simulation.SetProperty(componentId, "Frequency", frequency.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            simulation.SetProperty(componentId, "Duty", duty.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            simulation.SetProperty(componentId, "InitialHigh", initialHigh ? "1" : "0");
            simulation.SetProperty(componentId, "Enabled", enabled ? "1" : "0");
        }
    }
}
