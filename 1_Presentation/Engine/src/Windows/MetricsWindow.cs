using System;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Live runtime metrics dashboard rendered with ImPlot while the game is in Play mode.
    /// </summary>
    internal sealed class MetricsWindow : IWindow
    {
        /// <summary>Gets the ImGui window name.</summary>
        public static string NameWindow => $"{FontAwesome5.ChartLine} {Loc.T("Runtime Metrics")}###RuntimeMetricsWindow";

        private readonly double[] _frameMs = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _simulationMs = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _fps = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _cpu = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _managedMb = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _workingSetMb = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _allocatedKb = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _objects = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _activeObjects = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _physicsBodies = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _physicsContacts = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _ecsEntities = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _audioVoices = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _vfxParticles = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _nodeExecutions = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _sortedScratch = new double[RuntimeMetricsHistory.DefaultCapacity];
        private readonly double[] _resourceBars = new double[8];
        private readonly double[] _resourceTicks = {0, 1, 2, 3, 4, 5, 6, 7};
        private readonly string[] _resourceLabels = new string[8];

        /// <summary>Initializes the metrics window for the given workspace.</summary>
        public MetricsWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Initializes this instance.</summary>
        public void Initialize()
        {
        }

        /// <summary>Starts this instance.</summary>
        public void Start()
        {
        }

        /// <summary>Renders the runtime metrics dashboard.</summary>
        public void Render()
        {
            ImGui.Begin(NameWindow, ImGuiWindowFlags.NoCollapse);
            EditorState editor = SpaceWork?.Editor;
            if (editor == null)
            {
                ImGui.TextDisabled(Loc.T("No editor state available."));
                ImGui.End();
                return;
            }

            RuntimeMetricsTracker tracker = editor.Metrics;
            RuntimeMetricsHistory history = tracker.History;
            RenderToolbar(editor, tracker, history);

            if (history.Count == 0)
            {
                ImGui.Spacing();
                ImGui.TextDisabled(editor.IsPlaying
                    ? Loc.T("Press Play in the Edit menu to start recording runtime metrics.")
                    : Loc.T("Press Play to record FPS, frame time, CPU, memory and resource usage."));
                ImGui.End();
                return;
            }

            RenderSummary(history, history.Latest);
            RenderPlots(history, history.Latest);
            ImGui.End();
        }

        private static void RenderToolbar(EditorState editor, RuntimeMetricsTracker tracker, RuntimeMetricsHistory history)
        {
            if (editor.IsPlaying)
            {
                ImGui.TextColored(new Vector4F(0.38f, 0.86f, 0.58f, 1f), Loc.T("Recording"));
            }
            else
            {
                ImGui.TextDisabled(Loc.T("Last session"));
            }

            ImGui.SameLine();
            RuntimeMetricSample latest = history.Latest;
            ImGui.TextDisabled(Loc.F("Recorded frames: {0}  ·  {1:0.0}s", history.Count, latest.Time));
            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Clear samples")))
            {
                tracker.ClearHistory();
            }

            ImGui.Separator();
        }

        private void RenderSummary(RuntimeMetricsHistory history, RuntimeMetricSample latest)
        {
            int count = history.Count;
            double averageFps = 0.0;
            double p95FrameMs = 0.0;
            for (int i = 0; i < count; i++)
            {
                RuntimeMetricSample sample = history[i];
                averageFps += sample.Fps;
                _sortedScratch[i] = sample.FrameMs;
            }

            if (count > 0)
            {
                averageFps /= count;
                Array.Sort(_sortedScratch, 0, count);
                int index = Math.Clamp((int) Math.Ceiling(count * 0.95) - 1, 0, count - 1);
                p95FrameMs = _sortedScratch[index];
            }

            ImGui.TextUnformatted(Loc.F(
                "FPS: {0:0.0} (avg {1:0.0})  ·  Frame: {2:0.00} ms (p95 {3:0.00})  ·  Sim: {4:0.00} ms",
                latest.Fps, averageFps, latest.FrameMs, p95FrameMs, latest.SimulationMs));
            ImGui.TextDisabled(Loc.F(
                "CPU {0:0.0}%  ·  Heap {1:0.0} MB  ·  Working set {2:0.0} MB  ·  Alloc {3:0} KB/frame",
                latest.CpuPercent,
                latest.ManagedBytes / (1024.0 * 1024.0),
                latest.WorkingSetBytes / (1024.0 * 1024.0),
                latest.AllocatedBytes / 1024.0));
            ImGui.TextDisabled(Loc.F(
                "GC gen0 {0} · gen1 {1} · gen2 {2}  ·  Render {3} objects · {4} draw calls · {5} culled",
                latest.Gen0Collections, latest.Gen1Collections, latest.Gen2Collections,
                latest.RendererObjects, latest.DrawCalls, latest.CullingCulled));
            ImGui.Separator();
        }

        private void RenderPlots(RuntimeMetricsHistory history, RuntimeMetricSample latest)
        {
            int count = history.CopySeries(RuntimeMetricSeries.FrameMs, _frameMs);
            history.CopySeries(RuntimeMetricSeries.SimulationMs, _simulationMs);
            history.CopySeries(RuntimeMetricSeries.Fps, _fps);
            history.CopySeries(RuntimeMetricSeries.CpuPercent, _cpu);
            history.CopySeries(RuntimeMetricSeries.ManagedMb, _managedMb);
            history.CopySeries(RuntimeMetricSeries.WorkingSetMb, _workingSetMb);
            history.CopySeries(RuntimeMetricSeries.AllocatedKb, _allocatedKb);
            history.CopySeries(RuntimeMetricSeries.Objects, _objects);
            history.CopySeries(RuntimeMetricSeries.ActiveObjects, _activeObjects);
            history.CopySeries(RuntimeMetricSeries.PhysicsBodies, _physicsBodies);
            history.CopySeries(RuntimeMetricSeries.PhysicsContacts, _physicsContacts);
            history.CopySeries(RuntimeMetricSeries.EcsEntities, _ecsEntities);
            history.CopySeries(RuntimeMetricSeries.AudioVoices, _audioVoices);
            history.CopySeries(RuntimeMetricSeries.VfxParticles, _vfxParticles);
            history.CopySeries(RuntimeMetricSeries.NodeExecutions, _nodeExecutions);

            float plotWidth = MathF.Max(240f, ImGui.GetContentRegionAvail().X);

            double maxFrame = Math.Max(1.0, Math.Max(MaxOf(_frameMs, count), MaxOf(_simulationMs, count)));
            RenderLinePlot("Frame time (ms)", plotWidth, count, maxFrame * 1.15,
                "Frame time", _frameMs, "Simulation", _simulationMs);

            double maxFps = Math.Max(60.0, MaxOf(_fps, count));
            RenderLinePlot("FPS", plotWidth, count, maxFps * 1.15,
                "FPS", _fps, null, null);

            RenderLinePlot("CPU (%)", plotWidth, count, 100.0,
                "CPU", _cpu, null, null);

            double maxMemory = Math.Max(1.0, Math.Max(MaxOf(_managedMb, count), MaxOf(_workingSetMb, count)));
            RenderLinePlot("Memory (MB)", plotWidth, count, maxMemory * 1.15,
                "Managed heap", _managedMb, "Working set", _workingSetMb);

            double maxAlloc = Math.Max(1.0, MaxOf(_allocatedKb, count));
            RenderLinePlot("Allocations (KB / frame)", plotWidth, count, maxAlloc * 1.15,
                "Allocated", _allocatedKb, null, null);

            double maxWorld = Math.Max(1.0, Math.Max(
                Math.Max(MaxOf(_objects, count), MaxOf(_activeObjects, count)),
                Math.Max(MaxOf(_physicsBodies, count), Math.Max(MaxOf(_physicsContacts, count), MaxOf(_ecsEntities, count)))));
            RenderLinePlot("World systems", plotWidth, count, maxWorld * 1.15,
                "Objects", _objects, "Active", _activeObjects);
            RenderLinePlot("Physics & ECS", plotWidth, count, maxWorld * 1.15,
                "Physics bodies", _physicsBodies, "ECS entities", _ecsEntities);

            double maxAudioVfx = Math.Max(1.0, Math.Max(
                Math.Max(MaxOf(_audioVoices, count), MaxOf(_vfxParticles, count)), MaxOf(_nodeExecutions, count)));
            RenderLinePlot("Audio, VFX & scripts", plotWidth, count, maxAudioVfx * 1.15,
                "Audio voices", _audioVoices, "VFX particles", _vfxParticles);
            RenderLinePlot("Node execution", plotWidth, count, maxAudioVfx * 1.15,
                "Executed nodes", _nodeExecutions, null, null);

            RenderFrameHistogram(plotWidth, count);
            RenderResourceSnapshot(plotWidth, latest);
        }

        private void RenderLinePlot(string title, float width, int count, double yMax,
            string labelA, double[] valuesA, string labelB, double[] valuesB)
        {
            ImPlot.SetNextAxesLimits(-0.5, Math.Max(0.5, count - 0.5), 0.0, Math.Max(1.0, yMax), ImPlotCond.Always);
            if (ImPlot.BeginPlot(title, new Vector2F(width, 165f)))
            {
                ImPlot.SetupAxes(string.Empty, string.Empty);
                ImPlot.SetupLegend(ImPlotLocation.NorthWest, ImPlotLegendFlags.Horizontal);
                if (count > 0)
                {
                    ImPlot.PlotLine(labelA, valuesA, count);
                    if (valuesB != null && !string.IsNullOrEmpty(labelB))
                    {
                        ImPlot.PlotLine(labelB, valuesB, count);
                    }
                }

                ImPlot.EndPlot();
            }
        }

        private void RenderFrameHistogram(float width, int count)
        {
            ImPlot.SetNextAxesLimits(-0.5, Math.Max(0.5, count - 1), 0.0, 1.0, ImPlotCond.Always);
            if (ImPlot.BeginPlot("Frame time histogram", new Vector2F(width, 180f)))
            {
                ImPlot.SetupAxes("Frame time (ms)", string.Empty);
                ImPlot.SetupLegend(ImPlotLocation.NorthWest);
                if (count > 0)
                {
                    double min = _frameMs[0];
                    double max = _frameMs[0];
                    for (int i = 1; i < count; i++)
                    {
                        double value = _frameMs[i];
                        if (value < min)
                        {
                            min = value;
                        }

                        if (value > max)
                        {
                            max = value;
                        }
                    }

                    ImPlotRange range = new ImPlotRange { Min = min, Max = max > min ? max : min + 1.0 };
                    ImPlot.PlotHistogram("Frame time", _frameMs, count, 24, 1.0, range);
                }

                ImPlot.EndPlot();
            }
        }

        private void RenderResourceSnapshot(float width, RuntimeMetricSample latest)
        {
            _resourceBars[0] = latest.Objects;
            _resourceBars[1] = latest.ActiveObjects;
            _resourceBars[2] = latest.PhysicsBodies;
            _resourceBars[3] = latest.PhysicsContacts;
            _resourceBars[4] = latest.EcsEntities;
            _resourceBars[5] = latest.AudioActiveVoices;
            _resourceBars[6] = latest.VfxParticles;
            _resourceBars[7] = latest.NodeExecuted;
            _resourceLabels[0] = Loc.T("Objects");
            _resourceLabels[1] = Loc.T("Active");
            _resourceLabels[2] = Loc.T("Physics bodies");
            _resourceLabels[3] = Loc.T("Contacts");
            _resourceLabels[4] = Loc.T("ECS entities");
            _resourceLabels[5] = Loc.T("Audio voices");
            _resourceLabels[6] = Loc.T("VFX particles");
            _resourceLabels[7] = Loc.T("Executed nodes");

            double maxValue = 1.0;
            for (int i = 0; i < _resourceBars.Length; i++)
            {
                if (_resourceBars[i] > maxValue)
                {
                    maxValue = _resourceBars[i];
                }
            }

            ImPlot.SetNextAxesLimits(-0.5, _resourceBars.Length - 0.5, 0.0, maxValue * 1.2, ImPlotCond.Always);
            if (ImPlot.BeginPlot("Live resource snapshot", new Vector2F(width, 180f)))
            {
                ImPlot.SetupAxes(string.Empty, string.Empty);
                ImPlot.SetupAxisTicks(ImAxis.X1, _resourceTicks, _resourceTicks.Length, _resourceLabels);
                ImPlot.SetupLegend(ImPlotLocation.NorthWest, ImPlotLegendFlags.Horizontal);
                ImPlot.PlotBars("Resource counts", _resourceBars, _resourceBars.Length, 0.65);
                ImPlot.EndPlot();
            }
        }

        private static double MaxOf(double[] values, int count)
        {
            double max = 0.0;
            for (int i = 0; i < count && i < values.Length; i++)
            {
                if (values[i] > max)
                {
                    max = values[i];
                }
            }

            return max;
        }
    }
}
