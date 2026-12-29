using System;
using System.Collections.Generic;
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
    ///     Live runtime metrics and resource-usage dashboard rendered with ImPlot while the game is
    ///     running in Play mode, with session summaries and retained samples after Stop.
    /// </summary>
    internal sealed class MetricsWindow : IWindow
    {
        /// <summary>Gets the ImGui window name.</summary>
        public static string NameWindow => $"{FontAwesome5.ChartLine} {Loc.T("Runtime Metrics")}###RuntimeMetricsWindow";

        /// <summary>
        /// The tab overview
        /// </summary>
        private const int TabOverview = 0;
        /// <summary>
        /// The tab performance
        /// </summary>
        private const int TabPerformance = 1;
        /// <summary>
        /// The tab memory
        /// </summary>
        private const int TabMemory = 2;
        /// <summary>
        /// The tab rendering
        /// </summary>
        private const int TabRendering = 3;
        /// <summary>
        /// The tab systems
        /// </summary>
        private const int TabSystems = 4;

        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _frameMs = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _simulationMs = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _fps = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _cpu = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _managedMb = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _workingSetMb = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _privateMb = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _allocatedKb = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _allocRateKb = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _objects = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _activeObjects = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _physicsBodies = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _physicsContacts = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _physicsJoints = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _ecsEntities = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _audioVoices = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _audioClips = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _vfxParticles = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _vfxEffects = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _nodeExecutions = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _nodeEventFirings = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _nodeTimersCompleted = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _scriptInstances = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _scriptsUpdated = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _scheduledTasks = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _deferredEvents = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _drawCalls = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _rendererObjects = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _rendererCulled = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _rendererVertices = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _cullingVisible = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _gcGen0 = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _gcGen1 = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _gcGen2 = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The default capacity
        /// </summary>
        private readonly double[] _sortedScratch = new double[RuntimeMetricsHistory.DefaultCapacity];
        /// <summary>
        /// The resource bars
        /// </summary>
        private readonly double[] _resourceBars = new double[8];
        /// <summary>
        /// The resource ticks
        /// </summary>
        private readonly double[] _resourceTicks = {0, 1, 2, 3, 4, 5, 6, 7};
        /// <summary>
        /// The resource labels
        /// </summary>
        private readonly string[] _resourceLabels = new string[8];
        /// <summary>
        /// The runtime metrics summary
        /// </summary>
        private readonly RuntimeMetricsSummary _summary = new RuntimeMetricsSummary();
        /// <summary>
        /// The tab overview
        /// </summary>
        private int _activeTab = TabOverview;

        /// <summary>Initializes the metrics window for the given workspace.</summary>
        public MetricsWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Forces a tab selection for native rendering tests. -1 leaves normal interaction.</summary>
        internal int ForcedTabIndex { get; set; } = -1;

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
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.Metrics);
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
                ImGui.TextWrapped(editor.IsPlaying
                    ? Loc.T("Recording starts on the next simulation frame. Press Play in the Edit menu to begin.")
                    : Loc.T("Press Play to record FPS, frame time, CPU, memory, GC and resource usage."));
                ImGui.End();
                return;
            }

            _summary.Recalculate(history, _sortedScratch);
            RuntimeMetricSample latest = _summary.Latest;
            RenderSummaryCards(history, _summary, latest);
            RenderTabs(history, _summary, latest);
            ImGui.End();
        }

        /// <summary>
        /// Renders the toolbar using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="tracker">The tracker</param>
        /// <param name="history">The history</param>
        private void RenderToolbar(EditorState editor, RuntimeMetricsTracker tracker, RuntimeMetricsHistory history)
        {
            if (editor.IsPlaying)
            {
                if (editor.IsPaused)
                {
                    ImGui.TextColored(EditorTheme.Warning, Loc.T("Paused"));
                }
                else
                {
                    ImGui.TextColored(EditorTheme.Success, Loc.T("Recording"));
                }
            }
            else
            {
                ImGui.TextDisabled(Loc.T("Last session"));
            }

            ImGui.SameLine();
            RuntimeMetricSample latest = history.Latest;
            ImGui.TextDisabled(Loc.F("Frames: {0}  ·  {1:0.0}s", history.Count, latest.Time));

            if (!editor.IsPlaying)
            {
                if (ImGui.SmallButton(Loc.T("Play") + "##metricsPlay"))
                {
                    SpaceWork?.PlayAndFocusGame();
                }
            }
            else
            {
                if (ImGui.SmallButton((editor.IsPaused ? Loc.T("Resume") : Loc.T("Pause")) + "##metricsPauseResume"))
                {
                    editor.TogglePause();
                }

                ImGui.SameLine();
                if (ImGui.SmallButton(Loc.T("Stop") + "##metricsStop"))
                {
                    editor.Stop();
                }
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(Loc.T("Clear samples") + "##metricsClearSamples"))
            {
                tracker.ClearHistory();
            }

            ImGui.Separator();
        }

        /// <summary>
        /// Renders the summary cards using the specified history
        /// </summary>
        /// <param name="history">The history</param>
        /// <param name="summary">The summary</param>
        /// <param name="latest">The latest</param>
        private static void RenderSummaryCards(RuntimeMetricsHistory history, RuntimeMetricsSummary summary,
            RuntimeMetricSample latest)
        {
            if (!ImGui.BeginTable("##metricsSummaryCards", 2,
                    ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.SizingStretchSame))
            {
                return;
            }

            ImGui.TableNextRow();
            SummaryCell(Loc.T("FPS"),
                Loc.F("FPS: {0:0.0}  ·  avg {1:0.0}  ·  1% low {2:0.0}",
                    latest.Fps, summary.AverageFps, summary.OnePercentLowFps));
            SummaryCell(Loc.T("Frame time"),
                Loc.F("Frame: {0:0.00} ms  ·  p95 {1:0.00}  ·  p99 {2:0.00}",
                    latest.FrameMs, summary.P95FrameMs, summary.P99FrameMs));

            ImGui.TableNextRow();
            SummaryCell(Loc.T("CPU"),
                Loc.F("CPU: {0:0.0}%  ·  avg {1:0.0}%  ·  peak {2:0.0}%",
                    latest.CpuPercent, summary.AverageCpuPercent, summary.PeakCpuPercent));
            SummaryCell(Loc.T("Simulation"),
                Loc.F("Sim: {0:0.00} ms  ·  avg {1:0.00}  ·  max {2:0.00}",
                    latest.SimulationMs, summary.AverageSimulationMs, summary.MaxSimulationMs));

            ImGui.TableNextRow();
            SummaryCell(Loc.T("Managed heap"),
                Loc.F("{0:0.0} MB  ·  peak {1:0.0} MB",
                    summary.LatestManagedBytes / (1024.0 * 1024.0), summary.PeakManagedBytes / (1024.0 * 1024.0)));
            SummaryCell(Loc.T("Working set"),
                Loc.F("{0:0.0} MB  ·  peak {1:0.0} MB",
                    summary.LatestWorkingSetBytes / (1024.0 * 1024.0), summary.PeakWorkingSetBytes / (1024.0 * 1024.0)));

            ImGui.TableNextRow();
            SummaryCell(Loc.T("Private memory"),
                Loc.F("{0:0.0} MB  ·  peak {1:0.0} MB",
                    summary.LatestPrivateBytes / (1024.0 * 1024.0), summary.PeakPrivateBytes / (1024.0 * 1024.0)));
            SummaryCell(Loc.T("Allocations"),
                Loc.F("{0:0.0} KB/frame  ·  {1:0.0} KB/s",
                    summary.AverageAllocatedBytesPerFrame / 1024.0, summary.LatestAllocatedBytesPerSecond / 1024.0));

            ImGui.TableNextRow();
            SummaryCell(Loc.T("Session allocations"),
                Loc.F("{0:0.0} MB  ·  {1} frames",
                    summary.TotalAllocatedBytes / (1024.0 * 1024.0), summary.SampleCount));
            SummaryCell(Loc.T("GC collections"),
                Loc.F("gen0 {0}  ·  gen1 {1}  ·  gen2 {2}",
                    latest.Gen0Collections, latest.Gen1Collections, latest.Gen2Collections));

            ImGui.TableNextRow();
            SummaryCell(Loc.T("World"),
                Loc.F("objects {0}  ·  active {1}  ·  ECS {2}",
                    latest.Objects, latest.ActiveObjects, latest.EcsEntities));
            SummaryCell(Loc.T("Rendering"),
                Loc.F("{0} draw calls  ·  {1} objects  ·  {2} culled",
                    latest.DrawCalls, latest.RendererObjects, latest.RendererCulled));

            ImGui.EndTable();
            ImGui.Spacing();
        }

        /// <summary>
        /// Summaries the cell using the specified label
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        private static void SummaryCell(string label, string value)
        {
            ImGui.TableNextColumn();
            ImGui.TextDisabled(label);
            ImGui.TextWrapped(value);
        }

        /// <summary>
        /// Renders the tabs using the specified history
        /// </summary>
        /// <param name="history">The history</param>
        /// <param name="summary">The summary</param>
        /// <param name="latest">The latest</param>
        private void RenderTabs(RuntimeMetricsHistory history, RuntimeMetricsSummary summary, RuntimeMetricSample latest)
        {
            int activeTab = ForcedTabIndex >= 0 ? ForcedTabIndex : _activeTab;
            RenderTabButton(Loc.T("Overview"), TabOverview, activeTab);
            ImGui.SameLine();
            RenderTabButton(Loc.T("Performance"), TabPerformance, activeTab);
            ImGui.SameLine();
            RenderTabButton(Loc.T("Memory"), TabMemory, activeTab);
            ImGui.SameLine();
            RenderTabButton(Loc.T("Rendering"), TabRendering, activeTab);
            ImGui.SameLine();
            RenderTabButton(Loc.T("Systems"), TabSystems, activeTab);
            ImGui.Separator();
            switch (activeTab)
            {
                case TabPerformance:
                    RenderPerformanceTab(history);
                    break;
                case TabMemory:
                    RenderMemoryTab(history);
                    break;
                case TabRendering:
                    RenderRenderingTab(history);
                    break;
                case TabSystems:
                    RenderSystemsTab(history);
                    break;
                default:
                    RenderOverviewTab(history, latest);
                    break;
            }
        }

        /// <summary>
        /// Renders the tab button using the specified label
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="tab">The tab</param>
        /// <param name="activeTab">The active tab</param>
        private void RenderTabButton(string label, int tab, int activeTab)
        {
            bool active = activeTab == tab;
            if (active)
            {
                ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Selection);
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
            }

            if (ImGui.SmallButton(label + "##metricsTab" + tab))
            {
                _activeTab = tab;
            }

            if (active)
            {
                ImGui.PopStyleColor(2);
            }
        }

        /// <summary>
        /// Renders the overview tab using the specified history
        /// </summary>
        /// <param name="history">The history</param>
        /// <param name="latest">The latest</param>
        private void RenderOverviewTab(RuntimeMetricsHistory history, RuntimeMetricSample latest)
        {
            PrepareSeries(history, out int count);
            float plotWidth = MathF.Max(240f, ImGui.GetContentRegionAvail().X);
            RenderResourceSnapshot(plotWidth, latest);
            RenderFrameHistogram(plotWidth, count);
        }

        /// <summary>
        /// Renders the performance tab using the specified history
        /// </summary>
        /// <param name="history">The history</param>
        private void RenderPerformanceTab(RuntimeMetricsHistory history)
        {
            PrepareSeries(history, out int count);
            float plotWidth = MathF.Max(240f, ImGui.GetContentRegionAvail().X);
            float plotHeight = PlotHeight();

            double maxFrame = Math.Max(1.0, Math.Max(MaxOf(_frameMs, count), MaxOf(_simulationMs, count)));
            RenderLinePlot("Frame time (ms)", plotWidth, plotHeight, count, maxFrame * 1.15,
                ("Frame time", _frameMs), ("Simulation", _simulationMs));

            double maxFps = Math.Max(60.0, MaxOf(_fps, count));
            RenderLinePlot("FPS", plotWidth, plotHeight, count, maxFps * 1.15, ("FPS", _fps));

            RenderLinePlot("CPU (%)", plotWidth, plotHeight, count, 100.0, ("CPU", _cpu));
        }

        /// <summary>
        /// Renders the memory tab using the specified history
        /// </summary>
        /// <param name="history">The history</param>
        private void RenderMemoryTab(RuntimeMetricsHistory history)
        {
            PrepareSeries(history, out int count);
            float plotWidth = MathF.Max(240f, ImGui.GetContentRegionAvail().X);
            float plotHeight = PlotHeight();

            double maxMemory = Math.Max(1.0, Math.Max(MaxOf(_managedMb, count),
                Math.Max(MaxOf(_workingSetMb, count), MaxOf(_privateMb, count))));
            RenderLinePlot("Memory (MB)", plotWidth, plotHeight, count, maxMemory * 1.15,
                ("Managed heap", _managedMb), ("Working set", _workingSetMb), ("Private", _privateMb));

            double maxAlloc = Math.Max(1.0, MaxOf(_allocatedKb, count));
            RenderLinePlot("Allocations (KB / frame)", plotWidth, plotHeight, count, maxAlloc * 1.15,
                ("Allocated", _allocatedKb));

            double maxRate = Math.Max(1.0, MaxOf(_allocRateKb, count));
            RenderLinePlot("Allocation rate (KB / s)", plotWidth, plotHeight, count, maxRate * 1.15,
                ("Allocated / s", _allocRateKb));

            double maxGc = Math.Max(1.0, Math.Max(MaxOf(_gcGen0, count),
                Math.Max(MaxOf(_gcGen1, count), MaxOf(_gcGen2, count))));
            RenderLinePlot("GC collections", plotWidth, plotHeight, count, maxGc * 1.15,
                ("Gen 0", _gcGen0), ("Gen 1", _gcGen1), ("Gen 2", _gcGen2));
        }

        /// <summary>
        /// Renders the rendering tab using the specified history
        /// </summary>
        /// <param name="history">The history</param>
        private void RenderRenderingTab(RuntimeMetricsHistory history)
        {
            PrepareSeries(history, out int count);
            float plotWidth = MathF.Max(240f, ImGui.GetContentRegionAvail().X);
            float plotHeight = PlotHeight();

            double maxCalls = Math.Max(1.0, Math.Max(MaxOf(_drawCalls, count), MaxOf(_rendererObjects, count)));
            RenderLinePlot("Rendering workload", plotWidth, plotHeight, count, maxCalls * 1.15,
                ("Draw calls", _drawCalls), ("Renderer objects", _rendererObjects));

            double maxCulled = Math.Max(1.0, Math.Max(MaxOf(_rendererCulled, count), MaxOf(_cullingVisible, count)));
            RenderLinePlot("Visible / culled objects", plotWidth, plotHeight, count, maxCulled * 1.15,
                ("Renderer culled", _rendererCulled), ("Culling visible", _cullingVisible));

            double maxVertices = Math.Max(1.0, MaxOf(_rendererVertices, count));
            RenderLinePlot("Geometry (vertices)", plotWidth, plotHeight, count, maxVertices * 1.15,
                ("Vertices", _rendererVertices));
        }

        /// <summary>
        /// Renders the systems tab using the specified history
        /// </summary>
        /// <param name="history">The history</param>
        private void RenderSystemsTab(RuntimeMetricsHistory history)
        {
            PrepareSeries(history, out int count);
            float plotWidth = MathF.Max(240f, ImGui.GetContentRegionAvail().X);
            float plotHeight = PlotHeight();

            double maxWorld = Math.Max(1.0, Math.Max(MaxOf(_objects, count),
                Math.Max(MaxOf(_activeObjects, count), MaxOf(_ecsEntities, count))));
            RenderLinePlot("World systems", plotWidth, plotHeight, count, maxWorld * 1.15,
                ("Objects", _objects), ("Active", _activeObjects), ("ECS entities", _ecsEntities));

            double maxPhysics = Math.Max(1.0, Math.Max(MaxOf(_physicsBodies, count),
                Math.Max(MaxOf(_physicsContacts, count), MaxOf(_physicsJoints, count))));
            RenderLinePlot("Physics", plotWidth, plotHeight, count, maxPhysics * 1.15,
                ("Physics bodies", _physicsBodies), ("Contacts", _physicsContacts), ("Joints", _physicsJoints));

            double maxAudio = Math.Max(1.0, Math.Max(MaxOf(_audioVoices, count),
                Math.Max(MaxOf(_audioClips, count), MaxOf(_vfxParticles, count))));
            RenderLinePlot("Audio & VFX", plotWidth, plotHeight, count, maxAudio * 1.15,
                ("Audio voices", _audioVoices), ("Audio clips", _audioClips), ("VFX particles", _vfxParticles));

            double maxNodes = Math.Max(1.0, Math.Max(MaxOf(_nodeExecutions, count),
                Math.Max(MaxOf(_nodeEventFirings, count), MaxOf(_nodeTimersCompleted, count))));
            RenderLinePlot("Node graph execution", plotWidth, plotHeight, count, maxNodes * 1.15,
                ("Executed nodes", _nodeExecutions), ("Event firings", _nodeEventFirings),
                ("Timers completed", _nodeTimersCompleted));

            double maxScripts = Math.Max(1.0, Math.Max(MaxOf(_scriptInstances, count),
                Math.Max(MaxOf(_scriptsUpdated, count), Math.Max(MaxOf(_scheduledTasks, count),
                    MaxOf(_deferredEvents, count)))));
            RenderLinePlot("Scripts & scheduling", plotWidth, plotHeight, count, maxScripts * 1.15,
                ("Script instances", _scriptInstances), ("Updated scripts", _scriptsUpdated),
                ("Scheduled tasks", _scheduledTasks));
        }

        /// <summary>
        /// Prepares the series using the specified history
        /// </summary>
        /// <param name="history">The history</param>
        /// <param name="count">The count</param>
        private void PrepareSeries(RuntimeMetricsHistory history, out int count)
        {
            count = history.CopySeries(RuntimeMetricSeries.FrameMs, _frameMs);
            history.CopySeries(RuntimeMetricSeries.SimulationMs, _simulationMs);
            history.CopySeries(RuntimeMetricSeries.Fps, _fps);
            history.CopySeries(RuntimeMetricSeries.CpuPercent, _cpu);
            history.CopySeries(RuntimeMetricSeries.ManagedMb, _managedMb);
            history.CopySeries(RuntimeMetricSeries.WorkingSetMb, _workingSetMb);
            history.CopySeries(RuntimeMetricSeries.PrivateMb, _privateMb);
            history.CopySeries(RuntimeMetricSeries.AllocatedKb, _allocatedKb);
            history.CopySeries(RuntimeMetricSeries.AllocatedBytesPerSecondKb, _allocRateKb);
            history.CopySeries(RuntimeMetricSeries.Objects, _objects);
            history.CopySeries(RuntimeMetricSeries.ActiveObjects, _activeObjects);
            history.CopySeries(RuntimeMetricSeries.PhysicsBodies, _physicsBodies);
            history.CopySeries(RuntimeMetricSeries.PhysicsContacts, _physicsContacts);
            history.CopySeries(RuntimeMetricSeries.PhysicsJoints, _physicsJoints);
            history.CopySeries(RuntimeMetricSeries.EcsEntities, _ecsEntities);
            history.CopySeries(RuntimeMetricSeries.AudioVoices, _audioVoices);
            history.CopySeries(RuntimeMetricSeries.AudioClips, _audioClips);
            history.CopySeries(RuntimeMetricSeries.VfxParticles, _vfxParticles);
            history.CopySeries(RuntimeMetricSeries.VfxEffects, _vfxEffects);
            history.CopySeries(RuntimeMetricSeries.NodeExecutions, _nodeExecutions);
            history.CopySeries(RuntimeMetricSeries.NodeEventFirings, _nodeEventFirings);
            history.CopySeries(RuntimeMetricSeries.NodeTimersCompleted, _nodeTimersCompleted);
            history.CopySeries(RuntimeMetricSeries.ScriptInstances, _scriptInstances);
            history.CopySeries(RuntimeMetricSeries.ScriptsUpdated, _scriptsUpdated);
            history.CopySeries(RuntimeMetricSeries.ScheduledTasks, _scheduledTasks);
            history.CopySeries(RuntimeMetricSeries.DeferredEvents, _deferredEvents);
            history.CopySeries(RuntimeMetricSeries.DrawCalls, _drawCalls);
            history.CopySeries(RuntimeMetricSeries.RendererObjects, _rendererObjects);
            history.CopySeries(RuntimeMetricSeries.RendererCulled, _rendererCulled);
            history.CopySeries(RuntimeMetricSeries.RendererVertices, _rendererVertices);
            history.CopySeries(RuntimeMetricSeries.CullingVisible, _cullingVisible);
            for (int i = 0; i < count; i++)
            {
                RuntimeMetricSample sample = history[i];
                _gcGen0[i] = sample.Gen0Collections;
                _gcGen1[i] = sample.Gen1Collections;
                _gcGen2[i] = sample.Gen2Collections;
            }
        }

        /// <summary>
        /// Plots the height
        /// </summary>
        /// <returns>The float</returns>
        private float PlotHeight() => Math.Clamp(ImGui.GetContentRegionAvail().Y * 0.55f, 125f, 210f);

        /// <summary>
        /// Renders the line plot using the specified title
        /// </summary>
        /// <param name="title">The title</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="count">The count</param>
        /// <param name="yMax">The max</param>
        /// <param name="series">The series</param>
        private static void RenderLinePlot(string title, float width, float height, int count, double yMax,
            params (string Label, double[] Values)[] series)
        {
            ImPlot.SetNextAxesLimits(-0.5, Math.Max(0.5, count - 0.5), 0.0, Math.Max(1.0, yMax), ImPlotCond.Always);
            if (ImPlot.BeginPlot(title, new Vector2F(width, height)))
            {
                ImPlot.SetupAxes("Samples", string.Empty);
                ImPlot.SetupLegend(ImPlotLocation.NorthWest, ImPlotLegendFlags.Horizontal);
                if (count > 0 && series != null)
                {
                    for (int i = 0; i < series.Length; i++)
                    {
                        if (series[i].Values != null)
                        {
                            ImPlot.PlotLine(series[i].Label, series[i].Values, count);
                        }
                    }
                }

                ImPlot.EndPlot();
            }
        }

        /// <summary>
        /// Renders the frame histogram using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="count">The count</param>
        private void RenderFrameHistogram(float width, int count)
        {
            int frameCount = historyFrameCount(count);
            ImPlot.SetNextAxesLimits(-0.5, Math.Max(0.5, frameCount - 1), 0.0, 1.0, ImPlotCond.Always);
            if (!ImPlot.BeginPlot("Frame time histogram", new Vector2F(width, PlotHeight())))
            {
                return;
            }

            ImPlot.SetupAxes("Frame time (ms)", string.Empty);
            ImPlot.SetupLegend(ImPlotLocation.NorthWest);
            if (frameCount > 0)
            {
                double min = _frameMs[0];
                double max = _frameMs[0];
                for (int i = 1; i < frameCount; i++)
                {
                    double value = _frameMs[i];
                    if (value < min) min = value;
                    if (value > max) max = value;
                }

                ImPlotRange range = new ImPlotRange { Min = min, Max = max > min ? max : min + 1.0 };
                ImPlot.PlotHistogram("Frame time", _frameMs, frameCount, 24, 1.0, range);
            }

            ImPlot.EndPlot();
        }

        /// <summary>
        /// Histories the frame count using the specified count
        /// </summary>
        /// <param name="count">The count</param>
        /// <returns>The int</returns>
        private int historyFrameCount(int count) => Math.Min(count, _frameMs.Length);

        /// <summary>
        /// Renders the resource snapshot using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="latest">The latest</param>
        private void RenderResourceSnapshot(float width, RuntimeMetricSample latest)
        {
            _resourceBars[0] = latest.RendererObjects;
            _resourceBars[1] = latest.DrawCalls;
            _resourceBars[2] = latest.PhysicsBodies;
            _resourceBars[3] = latest.PhysicsContacts;
            _resourceBars[4] = latest.EcsEntities;
            _resourceBars[5] = latest.AudioActiveVoices;
            _resourceBars[6] = latest.VfxParticles;
            _resourceBars[7] = latest.NodeExecuted;
            _resourceLabels[0] = Loc.T("Render objects");
            _resourceLabels[1] = Loc.T("Draw calls");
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
            if (ImPlot.BeginPlot("Live resource snapshot", new Vector2F(width, PlotHeight())))
            {
                ImPlot.SetupAxes(string.Empty, string.Empty);
                ImPlot.SetupAxisTicks(ImAxis.X1, _resourceTicks, _resourceTicks.Length, _resourceLabels);
                ImPlot.SetupLegend(ImPlotLocation.NorthWest, ImPlotLegendFlags.Horizontal);
                ImPlot.PlotBars("Resource usage", _resourceBars, _resourceBars.Length, 0.65);
                ImPlot.EndPlot();
            }
        }

        /// <summary>
        /// Maxes the of using the specified values
        /// </summary>
        /// <param name="values">The values</param>
        /// <param name="count">The count</param>
        /// <returns>The max</returns>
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
