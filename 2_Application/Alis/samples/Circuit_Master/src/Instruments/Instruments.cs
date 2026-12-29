// --------------------------------------------------------------------------
//  File:Instruments.cs
//  Alis: CIRCUIT MASTER - multimeter, logic analyzer, oscilloscope and signal generator tools
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CircuitMaster
{
    public sealed class MultimeterReading
    {
        public string TerminalId = string.Empty;
        public LogicState State;
        public uint Value;
        public int Width = 1;
        public float Voltage;
        public bool Connected;
        public bool Continuous;
        public bool Open;
        public string Display = string.Empty;
    }

    public sealed class SignalAnalysis
    {
        public string TerminalId = string.Empty;
        public int[] Samples = Array.Empty<int>();
        public int RisingEdges;
        public int FallingEdges;
        public int EdgeCount => RisingEdges + FallingEdges;
        public float FrequencyHz;
        public float PeriodMs;
        public float HighMs;
        public float LowMs;
        public float TickMs;
        public bool HasSignal;
    }

    public sealed class OscilloscopeSettings
    {
        public bool Paused;
        public string ChannelA = string.Empty;
        public string ChannelB = string.Empty;
        public float TimeScale = 1f;
        public float VerticalScale = 1f;
    }

    public static class Multimeter
    {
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

    public static class LogicAnalyzer
    {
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

        public static float MeasureFrequency(CircuitSimulation simulation, string terminalId)
        {
            return Analyze(simulation, terminalId).FrequencyHz;
        }
    }

    public sealed class Oscilloscope
    {
        public OscilloscopeSettings Settings { get; } = new OscilloscopeSettings();
        public int[] ChannelASamples { get; private set; } = Array.Empty<int>();
        public int[] ChannelBSamples { get; private set; } = Array.Empty<int>();

        public void Capture(CircuitSimulation simulation, string channelA, string channelB = null)
        {
            Settings.ChannelA = channelA ?? string.Empty;
            Settings.ChannelB = channelB ?? string.Empty;
            if (Settings.Paused || simulation == null) return;
            ChannelASamples = simulation.GetHistory(Settings.ChannelA);
            ChannelBSamples = string.IsNullOrEmpty(Settings.ChannelB) ? Array.Empty<int>() : simulation.GetHistory(Settings.ChannelB);
        }

        public void Pause() => Settings.Paused = true;
        public void Resume() => Settings.Paused = false;
        public void SetTimeScale(float scale) => Settings.TimeScale = Math.Max(0.1f, Math.Min(16f, scale));
        public void SetVerticalScale(float scale) => Settings.VerticalScale = Math.Max(0.25f, Math.Min(4f, scale));
    }

    public static class SignalGeneratorController
    {
        public static CircuitComponent Create(CircuitProject project, float x, float y)
        {
            return project.AddComponent(ComponentKind.SignalGenerator, x, y, "signal_generator");
        }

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
