using System;
using System.Diagnostics;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Series available from the runtime metrics history for plotting.</summary>
    public enum RuntimeMetricSeries
    {
        FrameMs,
        SimulationMs,
        Fps,
        CpuPercent,
        ManagedMb,
        WorkingSetMb,
        AllocatedKb,
        Objects,
        ActiveObjects,
        PhysicsBodies,
        PhysicsContacts,
        EcsEntities,
        AudioVoices,
        VfxParticles,
        CulledObjects,
        DrawCalls,
        NodeExecutions,
        PrivateMb,
        AllocatedBytesPerSecondKb,
        RendererObjects,
        RendererCulled,
        RendererVertices,
        CullingVisible,
        PhysicsJoints,
        PhysicsTriggers,
        PhysicsFixtures,
        EcsRenderables,
        AudioClips,
        AudioLoops,
        VfxEffects,
        NodeGraphs,
        NodeEventFirings,
        NodeTimersCompleted,
        ScriptInstances,
        ScriptsUpdated,
        ScheduledTasks,
        DeferredEvents
    }

    /// <summary>One frame of runtime performance and resource-usage telemetry.</summary>
    public struct RuntimeMetricSample
    {
        public long Frame;
        public double Time;
        public double FrameMs;
        public double Fps;
        public double SimulationMs;
        public double CpuPercent;
        public double AllocatedBytes;
        public double AllocatedBytesPerSecond;
        public long ManagedBytes;
        public long WorkingSetBytes;
        public long PrivateBytes;
        public int Gen0Collections;
        public int Gen1Collections;
        public int Gen2Collections;
        public int Objects;
        public int ActiveObjects;
        public int PhysicsBodies;
        public int PhysicsFixtures;
        public int PhysicsJoints;
        public int PhysicsContacts;
        public int PhysicsTriggers;
        public int EcsEntities;
        public int EcsRenderables;
        public int AudioClips;
        public int AudioActiveVoices;
        public int AudioLoops;
        public int VfxEffects;
        public int VfxParticles;
        public int AnimationEvents;
        public int CullingVisible;
        public int CullingCulled;
        public int RendererObjects;
        public int RendererCulled;
        public int DrawCalls;
        public int RendererVertices;
        public int NodeGraphs;
        public int NodeExecuted;
        public int NodeEventFirings;
        public int NodeTimersCompleted;
        public int ScriptInstances;
        public int ScriptsUpdated;
        public int ScheduledTasks;
        public int DeferredEvents;
    }

    /// <summary>Bounded ring history of runtime metric samples.</summary>
    public sealed class RuntimeMetricsHistory
    {
        /// <summary>Default number of frames retained for live plots.</summary>
        public const int DefaultCapacity = 600;

        private readonly RuntimeMetricSample[] _samples;
        private int _next;
        private int _count;

        /// <summary>Creates a history with the supplied ring-buffer capacity.</summary>
        public RuntimeMetricsHistory(int capacity = DefaultCapacity)
        {
            _samples = new RuntimeMetricSample[Math.Max(2, capacity)];
        }

        /// <summary>Gets the maximum number of retained samples.</summary>
        public int Capacity => _samples.Length;

        /// <summary>Gets the number of retained samples.</summary>
        public int Count => _count;

        /// <summary>Gets the most recent sample, or a default value when empty.</summary>
        public RuntimeMetricSample Latest => _count == 0
            ? default
            : _samples[(_next - 1 + _samples.Length) % _samples.Length];

        /// <summary>Gets a sample ordered from oldest (0) to newest (Count - 1).</summary>
        public RuntimeMetricSample this[int index]
        {
            get
            {
                if (index < 0 || index >= _count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }

                int start = (_next - _count + _samples.Length) % _samples.Length;
                return _samples[(start + index) % _samples.Length];
            }
        }

        /// <summary>Appends a sample, overwriting the oldest entry when full.</summary>
        public void Add(RuntimeMetricSample sample)
        {
            _samples[_next] = sample;
            _next = (_next + 1) % _samples.Length;
            if (_count < _samples.Length)
            {
                _count++;
            }
        }

        /// <summary>Removes all retained samples.</summary>
        public void Clear()
        {
            _next = 0;
            _count = 0;
        }

        /// <summary>
        ///     Copies the requested series into a caller-owned buffer (oldest to newest).
        ///     Returns the number of values written.
        /// </summary>
        public int CopySeries(RuntimeMetricSeries series, double[] destination)
        {
            if (destination == null || destination.Length == 0 || _count == 0)
            {
                return 0;
            }

            int copyCount = Math.Min(_count, destination.Length);
            int startIndex = _count - copyCount;
            for (int i = 0; i < copyCount; i++)
            {
                destination[i] = Select(this[startIndex + i], series);
            }

            return copyCount;
        }

        /// <summary>Fills the destination with the selected series without resizing it.</summary>
        public int CopySeries(string seriesName, double[] destination)
        {
            if (string.IsNullOrEmpty(seriesName) || !Enum.TryParse(seriesName, true, out RuntimeMetricSeries series))
            {
                return 0;
            }

            return CopySeries(series, destination);
        }

        /// <summary>Returns the value of one series for a sample.</summary>
        public static double Select(RuntimeMetricSample sample, RuntimeMetricSeries series)
        {
            switch (series)
            {
                case RuntimeMetricSeries.FrameMs: return sample.FrameMs;
                case RuntimeMetricSeries.SimulationMs: return sample.SimulationMs;
                case RuntimeMetricSeries.Fps: return sample.Fps;
                case RuntimeMetricSeries.CpuPercent: return sample.CpuPercent;
                case RuntimeMetricSeries.ManagedMb: return sample.ManagedBytes / (1024.0 * 1024.0);
                case RuntimeMetricSeries.WorkingSetMb: return sample.WorkingSetBytes / (1024.0 * 1024.0);
                case RuntimeMetricSeries.AllocatedKb: return sample.AllocatedBytes / 1024.0;
                case RuntimeMetricSeries.Objects: return sample.Objects;
                case RuntimeMetricSeries.ActiveObjects: return sample.ActiveObjects;
                case RuntimeMetricSeries.PhysicsBodies: return sample.PhysicsBodies;
                case RuntimeMetricSeries.PhysicsContacts: return sample.PhysicsContacts;
                case RuntimeMetricSeries.EcsEntities: return sample.EcsEntities;
                case RuntimeMetricSeries.AudioVoices: return sample.AudioActiveVoices;
                case RuntimeMetricSeries.VfxParticles: return sample.VfxParticles;
                case RuntimeMetricSeries.CulledObjects: return sample.CullingCulled;
                case RuntimeMetricSeries.DrawCalls: return sample.DrawCalls;
                case RuntimeMetricSeries.NodeExecutions: return sample.NodeExecuted;
                case RuntimeMetricSeries.PrivateMb: return sample.PrivateBytes / (1024.0 * 1024.0);
                case RuntimeMetricSeries.AllocatedBytesPerSecondKb: return sample.AllocatedBytesPerSecond / 1024.0;
                case RuntimeMetricSeries.RendererObjects: return sample.RendererObjects;
                case RuntimeMetricSeries.RendererCulled: return sample.RendererCulled;
                case RuntimeMetricSeries.RendererVertices: return sample.RendererVertices;
                case RuntimeMetricSeries.CullingVisible: return sample.CullingVisible;
                case RuntimeMetricSeries.PhysicsJoints: return sample.PhysicsJoints;
                case RuntimeMetricSeries.PhysicsTriggers: return sample.PhysicsTriggers;
                case RuntimeMetricSeries.PhysicsFixtures: return sample.PhysicsFixtures;
                case RuntimeMetricSeries.EcsRenderables: return sample.EcsRenderables;
                case RuntimeMetricSeries.AudioClips: return sample.AudioClips;
                case RuntimeMetricSeries.AudioLoops: return sample.AudioLoops;
                case RuntimeMetricSeries.VfxEffects: return sample.VfxEffects;
                case RuntimeMetricSeries.NodeGraphs: return sample.NodeGraphs;
                case RuntimeMetricSeries.NodeEventFirings: return sample.NodeEventFirings;
                case RuntimeMetricSeries.NodeTimersCompleted: return sample.NodeTimersCompleted;
                case RuntimeMetricSeries.ScriptInstances: return sample.ScriptInstances;
                case RuntimeMetricSeries.ScriptsUpdated: return sample.ScriptsUpdated;
                case RuntimeMetricSeries.ScheduledTasks: return sample.ScheduledTasks;
                case RuntimeMetricSeries.DeferredEvents: return sample.DeferredEvents;
                default: return 0.0;
            }
        }
    }

    /// <summary>
    ///     Aggregated session statistics calculated from <see cref="RuntimeMetricsHistory" /> for the
    ///     ImPlot dashboard summary cards. Recalculate reuses the caller-owned scratch array.
    /// </summary>
    public sealed class RuntimeMetricsSummary
    {
        /// <summary>Gets the number of samples in the summarized session.</summary>
        public int SampleCount { get; private set; }

        /// <summary>Gets the session duration in seconds.</summary>
        public double DurationSeconds { get; private set; }

        /// <summary>Gets the latest sample used for current values.</summary>
        public RuntimeMetricSample Latest { get; private set; }

        /// <summary>Gets the mean FPS over the session.</summary>
        public double AverageFps { get; private set; }

        /// <summary>Gets the lowest recorded FPS.</summary>
        public double MinFps { get; private set; }

        /// <summary>Gets the highest recorded FPS.</summary>
        public double MaxFps { get; private set; }

        /// <summary>Gets the 1% low FPS derived from the 99th percentile frame time.</summary>
        public double OnePercentLowFps { get; private set; }

        /// <summary>Gets the latest frame time in milliseconds.</summary>
        public double LatestFrameMs { get; private set; }

        /// <summary>Gets the mean frame time in milliseconds.</summary>
        public double AverageFrameMs { get; private set; }

        /// <summary>Gets the minimum frame time in milliseconds.</summary>
        public double MinFrameMs { get; private set; }

        /// <summary>Gets the maximum frame time in milliseconds.</summary>
        public double MaxFrameMs { get; private set; }

        /// <summary>Gets the 95th percentile frame time in milliseconds.</summary>
        public double P95FrameMs { get; private set; }

        /// <summary>Gets the 99th percentile frame time in milliseconds.</summary>
        public double P99FrameMs { get; private set; }

        /// <summary>Gets the mean simulation step time in milliseconds.</summary>
        public double AverageSimulationMs { get; private set; }

        /// <summary>Gets the maximum simulation step time in milliseconds.</summary>
        public double MaxSimulationMs { get; private set; }

        /// <summary>Gets the latest CPU usage percentage.</summary>
        public double LatestCpuPercent { get; private set; }

        /// <summary>Gets the mean CPU usage percentage.</summary>
        public double AverageCpuPercent { get; private set; }

        /// <summary>Gets the peak CPU usage percentage.</summary>
        public double PeakCpuPercent { get; private set; }

        /// <summary>Gets the latest managed heap size in bytes.</summary>
        public long LatestManagedBytes { get; private set; }

        /// <summary>Gets the peak managed heap size in bytes.</summary>
        public long PeakManagedBytes { get; private set; }

        /// <summary>Gets the latest working set in bytes.</summary>
        public long LatestWorkingSetBytes { get; private set; }

        /// <summary>Gets the peak working set in bytes.</summary>
        public long PeakWorkingSetBytes { get; private set; }

        /// <summary>Gets the latest private memory size in bytes.</summary>
        public long LatestPrivateBytes { get; private set; }

        /// <summary>Gets the peak private memory size in bytes.</summary>
        public long PeakPrivateBytes { get; private set; }

        /// <summary>Gets the total bytes allocated during the session.</summary>
        public double TotalAllocatedBytes { get; private set; }

        /// <summary>Gets the mean bytes allocated per recorded frame.</summary>
        public double AverageAllocatedBytesPerFrame { get; private set; }

        /// <summary>Gets the latest allocation rate in bytes per second.</summary>
        public double LatestAllocatedBytesPerSecond { get; private set; }

        /// <summary>Gets the latest total GC collection count.</summary>
        public int TotalGcCollections => Latest.Gen0Collections + Latest.Gen1Collections + Latest.Gen2Collections;

        /// <summary>
        ///     Recomputes session statistics from the history in a single pass plus a percentile sort.
        /// </summary>
        public void Recalculate(RuntimeMetricsHistory history, double[] scratch)
        {
            SampleCount = 0;
            DurationSeconds = 0.0;
            Latest = default;
            AverageFps = MinFps = MaxFps = OnePercentLowFps = 0.0;
            LatestFrameMs = AverageFrameMs = MinFrameMs = MaxFrameMs = P95FrameMs = P99FrameMs = 0.0;
            AverageSimulationMs = MaxSimulationMs = 0.0;
            LatestCpuPercent = AverageCpuPercent = PeakCpuPercent = 0.0;
            LatestManagedBytes = PeakManagedBytes = 0L;
            LatestWorkingSetBytes = PeakWorkingSetBytes = 0L;
            LatestPrivateBytes = PeakPrivateBytes = 0L;
            TotalAllocatedBytes = AverageAllocatedBytesPerFrame = LatestAllocatedBytesPerSecond = 0.0;

            if (history == null || history.Count <= 0)
            {
                return;
            }

            int count = history.Count;
            SampleCount = count;
            Latest = history.Latest;
            double[] frameTimes = scratch != null && scratch.Length >= count ? scratch : new double[count];
            double fpsSum = 0.0;
            double frameSum = 0.0;
            double simulationSum = 0.0;
            double cpuSum = 0.0;
            double minFps = double.MaxValue;
            double maxFps = 0.0;
            double minFrame = double.MaxValue;
            double maxFrame = 0.0;
            for (int i = 0; i < count; i++)
            {
                RuntimeMetricSample sample = history[i];
                double frameMs = Math.Max(0.0, sample.FrameMs);
                double fps = Math.Max(0.0, sample.Fps);
                frameTimes[i] = frameMs;
                frameSum += frameMs;
                fpsSum += fps;
                if (fps < minFps) minFps = fps;
                if (fps > maxFps) maxFps = fps;
                if (frameMs < minFrame) minFrame = frameMs;
                if (frameMs > maxFrame) maxFrame = frameMs;
                double simulationMs = Math.Max(0.0, sample.SimulationMs);
                simulationSum += simulationMs;
                if (simulationMs > MaxSimulationMs) MaxSimulationMs = simulationMs;
                double cpu = Math.Clamp(sample.CpuPercent, 0.0, 100.0);
                cpuSum += cpu;
                if (cpu > PeakCpuPercent) PeakCpuPercent = cpu;
                if (sample.ManagedBytes > PeakManagedBytes) PeakManagedBytes = sample.ManagedBytes;
                if (sample.WorkingSetBytes > PeakWorkingSetBytes) PeakWorkingSetBytes = sample.WorkingSetBytes;
                if (sample.PrivateBytes > PeakPrivateBytes) PeakPrivateBytes = sample.PrivateBytes;
                TotalAllocatedBytes += Math.Max(0.0, sample.AllocatedBytes);
            }

            DurationSeconds = Latest.Time > 0.0
                ? Latest.Time
                : count > 1 ? Math.Max(0.0, (count - 1) * AverageSafeFrameSeconds(frameSum, count)) : 0.0;
            AverageFps = fpsSum / count;
            MinFps = minFps == double.MaxValue ? 0.0 : minFps;
            MaxFps = maxFps;
            AverageFrameMs = frameSum / count;
            MinFrameMs = minFrame == double.MaxValue ? 0.0 : minFrame;
            MaxFrameMs = maxFrame;
            SortSamples(frameTimes, count);
            P95FrameMs = Percentile(frameTimes, count, 0.95);
            P99FrameMs = Percentile(frameTimes, count, 0.99);
            OnePercentLowFps = P99FrameMs > 0.0001 ? 1000.0 / P99FrameMs : 0.0;
            LatestFrameMs = Math.Max(0.0, Latest.FrameMs);
            AverageSimulationMs = simulationSum / count;
            AverageCpuPercent = cpuSum / count;
            LatestCpuPercent = Math.Clamp(Latest.CpuPercent, 0.0, 100.0);
            LatestManagedBytes = Math.Max(0L, Latest.ManagedBytes);
            LatestWorkingSetBytes = Math.Max(0L, Latest.WorkingSetBytes);
            LatestPrivateBytes = Math.Max(0L, Latest.PrivateBytes);
            AverageAllocatedBytesPerFrame = TotalAllocatedBytes / count;
            LatestAllocatedBytesPerSecond = Math.Max(0.0, Latest.AllocatedBytesPerSecond);
        }

        private static double AverageSafeFrameSeconds(double frameSum, int count) =>
            count <= 0 ? 0.0 : frameSum / count / 1000.0;

        private static void SortSamples(double[] values, int count) => Array.Sort(values, 0, count);

        private static double Percentile(double[] sorted, int count, double percentile)
        {
            if (count <= 0)
            {
                return 0.0;
            }

            int index = (int) Math.Ceiling(count * percentile) - 1;
            return sorted[Math.Clamp(index, 0, count - 1)];
        }
    }

    /// <summary>
    ///     Collects per-frame runtime performance and process/GC resource metrics while Play mode is active.
    /// </summary>
    public sealed class RuntimeMetricsTracker
    {
        private readonly RuntimeMetricsHistory _history = new RuntimeMetricsHistory();
        private Process _process;
        private long _frameIndex;
        private long _lastTimestamp;
        private long _lastAllocatedBytes;
        private TimeSpan _lastCpuTime;
        private bool _hasBaseline;

        /// <summary>Gets the retained history for plots and summaries.</summary>
        public RuntimeMetricsHistory History => _history;

        /// <summary>Gets whether a Play session is currently being recorded.</summary>
        public bool IsRecording { get; private set; }

        /// <summary>Starts a fresh metrics session, clearing previous samples.</summary>
        public void BeginSession()
        {
            EndSession();
            _history.Clear();
            _frameIndex = 0;
            _hasBaseline = false;
            _lastTimestamp = 0;
            _lastAllocatedBytes = 0;
            _lastCpuTime = default;
            _process = TryCreateProcess();
            IsRecording = true;
        }

        /// <summary>Stops recording while keeping the last session history available for inspection.</summary>
        public void EndSession()
        {
            IsRecording = false;
            _hasBaseline = false;
            if (_process != null)
            {
                try
                {
                    _process.Dispose();
                }
                catch
                {
                    // Best-effort disposal.
                }

                _process = null;
            }
        }

        /// <summary>Clears retained samples without resetting the current session baseline.</summary>
        public void ClearHistory()
        {
            _history.Clear();
        }

        /// <summary>
        ///     Captures one frame sample for the supplied runtime. Returns the generated sample.
        /// </summary>
        public RuntimeMetricSample Capture(SceneRuntime runtime, double frameDeltaSeconds, double simulationMs)
        {
            if (!IsRecording)
            {
                BeginSession();
            }

            _frameIndex++;
            RuntimeMetricSample sample = new RuntimeMetricSample
            {
                Frame = _frameIndex,
                Time = runtime != null ? runtime.Time : 0.0
            };

            double delta = frameDeltaSeconds > 0.0 && !double.IsNaN(frameDeltaSeconds) &&
                           !double.IsInfinity(frameDeltaSeconds)
                ? frameDeltaSeconds
                : 0.0;
            sample.FrameMs = delta * 1000.0;
            sample.Fps = delta > 0.0 ? 1.0 / delta : 0.0;
            sample.SimulationMs = !double.IsNaN(simulationMs) && simulationMs > 0.0 ? simulationMs : 0.0;

            long nowTimestamp = Stopwatch.GetTimestamp();
            long allocatedBytes = ReadAllocatedBytes();
            TimeSpan cpuNow = default;
            bool hasCpu = TryReadCpuTime(out cpuNow);
            if (_hasBaseline)
            {
                sample.AllocatedBytes = Math.Max(0L, allocatedBytes - _lastAllocatedBytes);
                double wallSeconds = _lastTimestamp > 0 && nowTimestamp > _lastTimestamp
                    ? (nowTimestamp - _lastTimestamp) / (double) Stopwatch.Frequency
                    : 0.0;
                if (wallSeconds > 0.000001)
                {
                    sample.AllocatedBytesPerSecond = sample.AllocatedBytes / wallSeconds;
                }

                if (hasCpu && wallSeconds > 0.000001)
                {
                    double cpuSeconds = Math.Max(0.0, (cpuNow - _lastCpuTime).TotalSeconds);
                    double cores = Math.Max(1, Environment.ProcessorCount);
                    sample.CpuPercent = Math.Clamp(cpuSeconds / wallSeconds * 100.0 / cores, 0.0, 100.0);
                }
            }

            _lastTimestamp = nowTimestamp;
            _lastAllocatedBytes = allocatedBytes;
            if (hasCpu)
            {
                _lastCpuTime = cpuNow;
            }

            _hasBaseline = true;

            try
            {
                sample.ManagedBytes = Math.Max(0L, GC.GetTotalMemory(false));
                sample.Gen0Collections = GC.CollectionCount(0);
                sample.Gen1Collections = GC.CollectionCount(1);
                sample.Gen2Collections = GC.CollectionCount(2);
            }
            catch
            {
                // GC counters are best-effort diagnostics.
            }

            ReadProcessMemory(out long workingSet, out long privateBytes);
            if (workingSet <= 0)
            {
                try
                {
                    workingSet = Math.Max(0L, Environment.WorkingSet);
                }
                catch
                {
                    workingSet = 0;
                }
            }

            sample.WorkingSetBytes = workingSet;
            sample.PrivateBytes = privateBytes;

            CaptureRuntime(runtime, ref sample);
            _history.Add(sample);
            return sample;
        }

        private void CaptureRuntime(SceneRuntime runtime, ref RuntimeMetricSample sample)
        {
            if (runtime == null)
            {
                return;
            }

            int objects = runtime.Scene.Objects.Count;
            int active = 0;
            for (int i = 0; i < runtime.Scene.Objects.Count; i++)
            {
                SceneObject sceneObject = runtime.Scene.Objects[i];
                if (sceneObject != null && sceneObject.Active)
                {
                    active++;
                }
            }

            sample.Objects = objects;
            sample.ActiveObjects = active;

            try
            {
                EngineModuleSnapshot modules = runtime.ModuleStatus();
                sample.PhysicsBodies = modules.PhysicsBodies;
                sample.PhysicsFixtures = modules.PhysicsFixtures;
                sample.PhysicsJoints = modules.PhysicsJoints;
                sample.PhysicsContacts = modules.PhysicsContacts;
                sample.EcsEntities = modules.EcsEntities;
                sample.EcsRenderables = modules.EcsRenderables;
                sample.AudioClips = modules.AudioClips;
                sample.AudioActiveVoices = modules.AudioActiveVoices;
                sample.AudioLoops = modules.AudioLoops;
                sample.VfxEffects = modules.VfxEffects;
                sample.VfxParticles = modules.VfxParticles;
            }
            catch
            {
                // Module diagnostics should never break the game loop.
            }

            if (runtime.Physics != null)
            {
                sample.PhysicsTriggers = runtime.Physics.ActiveTriggerCount;
            }

            if (runtime.Animation != null)
            {
                sample.AnimationEvents = runtime.Animation.Events.Count;
            }

            if (runtime.Culling != null)
            {
                sample.CullingVisible = runtime.Culling.LastVisible;
                sample.CullingCulled = runtime.Culling.LastCulled;
            }

            if (runtime.Scripts != null)
            {
                sample.NodeGraphs = runtime.Scripts.ActiveGraphCount;
                sample.NodeExecuted = runtime.Scripts.LastExecutedNodes;
                sample.NodeEventFirings = runtime.Scripts.LastEventFirings;
                sample.NodeTimersCompleted = runtime.Scripts.LastTimersCompleted;
            }

            if (runtime.CSharpScripts != null)
            {
                sample.ScriptInstances = runtime.CSharpScripts.InstanceCount;
                sample.ScriptsUpdated = runtime.CSharpScripts.LastUpdatedScripts;
            }

            if (runtime.Scheduler != null)
            {
                sample.ScheduledTasks = runtime.Scheduler.PendingCount;
            }

            if (runtime.Events != null)
            {
                sample.DeferredEvents = runtime.Events.PendingDeferredCount;
            }

            if (SceneGlRenderer.IsAvailable)
            {
                sample.RendererObjects = SceneGlRenderer.LastObjects;
                sample.RendererCulled = SceneGlRenderer.LastCulledObjects;
                sample.DrawCalls = SceneGlRenderer.LastDrawCalls;
                sample.RendererVertices = SceneGlRenderer.LastVertices;
            }
            else
            {
                sample.RendererObjects = SoftwareSceneRenderer.LastObjectsDrawn;
                sample.RendererCulled = SoftwareSceneRenderer.LastCulledObjects;
                sample.DrawCalls = SoftwareSceneRenderer.LastSpritesDrawn;
            }
        }

        private static Process TryCreateProcess()
        {
            try
            {
                if (OperatingSystem.IsBrowser())
                {
                    return null;
                }

                Process process = Process.GetCurrentProcess();
                process.Refresh();
                return process;
            }
            catch
            {
                return null;
            }
        }

        private bool TryReadCpuTime(out TimeSpan cpuTime)
        {
            cpuTime = default;
            if (_process == null)
            {
                return false;
            }

            try
            {
                _process.Refresh();
                cpuTime = _process.TotalProcessorTime;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void ReadProcessMemory(out long workingSet, out long privateBytes)
        {
            workingSet = 0;
            privateBytes = 0;
            if (_process == null)
            {
                return;
            }

            try
            {
                _process.Refresh();
                workingSet = Math.Max(0L, _process.WorkingSet64);
                privateBytes = Math.Max(0L, _process.PrivateMemorySize64);
            }
            catch
            {
                workingSet = 0;
                privateBytes = 0;
            }
        }

        private static long ReadAllocatedBytes()
        {
            try
            {
                return Math.Max(0L, GC.GetTotalAllocatedBytes(false));
            }
            catch
            {
                return 0;
            }
        }
    }
}
