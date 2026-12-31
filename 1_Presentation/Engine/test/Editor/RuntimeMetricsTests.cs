using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Tests for runtime performance/resource metrics, history and the ImPlot dashboard.
    /// </summary>
    public class RuntimeMetricsTests
    {
        /// <summary>
        /// Tests that history ring buffer copy series and validation work
        /// </summary>
        [Fact]
        public void History_RingBufferCopySeriesAndValidation_Work()
        {
            RuntimeMetricsHistory history = new RuntimeMetricsHistory(3);
            Assert.Equal(3, history.Capacity);
            Assert.Equal(0, history.Count);
            Assert.Equal(default, history.Latest);

            history.Add(new RuntimeMetricSample { Frame = 1, FrameMs = 10.0, Fps = 100.0, Objects = 2 });
            history.Add(new RuntimeMetricSample { Frame = 2, FrameMs = 20.0, Fps = 50.0, Objects = 4 });
            history.Add(new RuntimeMetricSample { Frame = 3, FrameMs = 30.0, Fps = 33.0, Objects = 6 });
            Assert.Equal(3, history.Count);
            Assert.Equal(1, history[0].Frame);
            Assert.Equal(3, history.Latest.Frame);

            history.Add(new RuntimeMetricSample { Frame = 4, FrameMs = 40.0, Fps = 25.0, Objects = 8 });
            Assert.Equal(3, history.Count);
            Assert.Equal(2, history[0].Frame);
            Assert.Equal(4, history.Latest.Frame);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = history[-1]);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = history[3]);

            double[] frameMs = new double[3];
            Assert.Equal(3, history.CopySeries(RuntimeMetricSeries.FrameMs, frameMs));
            Assert.Equal(20.0, frameMs[0], 3);
            Assert.Equal(40.0, frameMs[2], 3);
            Assert.Equal(3, history.CopySeries("fps", frameMs));
            Assert.Equal(50.0, frameMs[0], 3);
            Assert.Equal(0, history.CopySeries("unknown-series", frameMs));
            Assert.Equal(0, history.CopySeries(RuntimeMetricSeries.FrameMs, null));
            Assert.Equal(0, history.CopySeries(RuntimeMetricSeries.FrameMs, Array.Empty<double>()));
            Assert.Equal(0.0, RuntimeMetricsHistory.Select(default, (RuntimeMetricSeries) 999));

            double[] shortBuffer = new double[2];
            Assert.Equal(2, history.CopySeries(RuntimeMetricSeries.Objects, shortBuffer));
            Assert.Equal(6.0, shortBuffer[0], 3);
            Assert.Equal(8.0, shortBuffer[1], 3);

            history.Clear();
            Assert.Equal(0, history.Count);
        }

        /// <summary>
        /// Tests that editor state play session records runtime and resource metrics
        /// </summary>
        [Fact]
        public void EditorState_PlaySessionRecordsRuntimeAndResourceMetrics()
        {
            EditorState editor = TestEditorScenes.CreateWithSampleScene();
            Assert.False(editor.Metrics.IsRecording);
            Assert.Equal(0, editor.Metrics.History.Count);

            editor.Play();
            Assert.True(editor.Metrics.IsRecording);
            editor.Tick(1f / 60f);
            editor.Tick(1f / 60f);
            editor.Tick(1f / 60f);

            RuntimeMetricsHistory history = editor.Metrics.History;
            Assert.Equal(3, history.Count);
            RuntimeMetricSample latest = history.Latest;
            Assert.True(latest.Frame >= 3);
            Assert.InRange(latest.FrameMs, 16.0, 17.0);
            Assert.InRange(latest.Fps, 59.9, 63.0);
            Assert.True(latest.SimulationMs >= 0.0);
            Assert.True(latest.ManagedBytes >= 0);
            Assert.True(latest.WorkingSetBytes >= 0);
            Assert.True(latest.AllocatedBytes >= 0);
            Assert.True(latest.AllocatedBytesPerSecond >= 0.0);
            Assert.InRange(latest.CpuPercent, 0.0, 100.0);
            Assert.True(latest.Objects > 0);
            Assert.True(latest.ActiveObjects > 0);
            Assert.True(latest.PhysicsBodies > 0);
            Assert.True(latest.EcsEntities > 0);
            Assert.True(editor.RuntimeModules.Available);

            editor.Stop();
            Assert.False(editor.Metrics.IsRecording);
            Assert.Equal(3, editor.Metrics.History.Count);

            editor.Play();
            Assert.True(editor.Metrics.IsRecording);
            Assert.Equal(0, editor.Metrics.History.Count);
            editor.Tick(1f / 30f);
            Assert.Equal(1, editor.Metrics.History.Count);
            Assert.InRange(editor.Metrics.History.Latest.FrameMs, 33.0, 34.0);
            editor.Stop();
        }

        /// <summary>
        /// Tests that runtime metrics summary computes session percentiles and resource peaks
        /// </summary>
        [Fact]
        public void RuntimeMetricsSummary_ComputesSessionPercentilesAndResourcePeaks()
        {
            RuntimeMetricsHistory history = new RuntimeMetricsHistory(8);
            history.Add(new RuntimeMetricSample
            {
                FrameMs = 10.0, Fps = 100.0, SimulationMs = 1.0, CpuPercent = 20.0, Time = 0.5,
                ManagedBytes = 100L * 1024 * 1024, WorkingSetBytes = 200L * 1024 * 1024,
                PrivateBytes = 150L * 1024 * 1024, AllocatedBytes = 1000.0,
                AllocatedBytesPerSecond = 10000.0, Gen0Collections = 1
            });
            history.Add(new RuntimeMetricSample
            {
                FrameMs = 20.0, Fps = 50.0, SimulationMs = 3.0, CpuPercent = 40.0, Time = 1.5,
                ManagedBytes = 120L * 1024 * 1024, WorkingSetBytes = 220L * 1024 * 1024,
                PrivateBytes = 170L * 1024 * 1024, AllocatedBytes = 2000.0,
                AllocatedBytesPerSecond = 20000.0, Gen0Collections = 2, Gen1Collections = 1
            });
            history.Add(new RuntimeMetricSample
            {
                FrameMs = 30.0, Fps = 100.0 / 3.0, SimulationMs = 5.0, CpuPercent = 60.0, Time = 2.5,
                ManagedBytes = 110L * 1024 * 1024, WorkingSetBytes = 210L * 1024 * 1024,
                PrivateBytes = 180L * 1024 * 1024, AllocatedBytes = 3000.0,
                AllocatedBytesPerSecond = 30000.0, Gen0Collections = 3, Gen1Collections = 1
            });

            RuntimeMetricsSummary summary = new RuntimeMetricsSummary();
            summary.Recalculate(history, new double[3]);
            Assert.Equal(3, summary.SampleCount);
            Assert.Equal(2.5, summary.DurationSeconds, 3);
            Assert.InRange(summary.AverageFps, 61.1, 61.12);
            Assert.InRange(summary.MinFps, 33.3, 33.34);
            Assert.Equal(100.0, summary.MaxFps, 3);
            Assert.Equal(20.0, summary.AverageFrameMs, 3);
            Assert.Equal(10.0, summary.MinFrameMs, 3);
            Assert.Equal(30.0, summary.MaxFrameMs, 3);
            Assert.Equal(30.0, summary.P95FrameMs, 3);
            Assert.Equal(30.0, summary.P99FrameMs, 3);
            Assert.InRange(summary.OnePercentLowFps, 33.3, 33.34);
            Assert.Equal(3.0, summary.AverageSimulationMs, 3);
            Assert.Equal(5.0, summary.MaxSimulationMs, 3);
            Assert.Equal(40.0, summary.AverageCpuPercent, 3);
            Assert.Equal(60.0, summary.PeakCpuPercent, 3);
            Assert.Equal(110L * 1024 * 1024, summary.LatestManagedBytes);
            Assert.Equal(120L * 1024 * 1024, summary.PeakManagedBytes);
            Assert.Equal(210L * 1024 * 1024, summary.LatestWorkingSetBytes);
            Assert.Equal(220L * 1024 * 1024, summary.PeakWorkingSetBytes);
            Assert.Equal(180L * 1024 * 1024, summary.LatestPrivateBytes);
            Assert.Equal(180L * 1024 * 1024, summary.PeakPrivateBytes);
            Assert.Equal(6000.0, summary.TotalAllocatedBytes, 3);
            Assert.Equal(2000.0, summary.AverageAllocatedBytesPerFrame, 3);
            Assert.Equal(30000.0, summary.LatestAllocatedBytesPerSecond, 3);
            Assert.Equal(4, summary.TotalGcCollections);

            summary.Recalculate(new RuntimeMetricsHistory(2), new double[2]);
            Assert.Equal(0, summary.SampleCount);
            Assert.Equal(0.0, summary.AverageFps, 3);
        }

        /// <summary>
        /// Tests that runtime metrics history copies extended resource series
        /// </summary>
        [Fact]
        public void RuntimeMetricsHistory_CopiesExtendedResourceSeries()
        {
            RuntimeMetricsHistory history = new RuntimeMetricsHistory(2);
            history.Add(new RuntimeMetricSample
            {
                AllocatedBytesPerSecond = 1024.0 * 300.0,
                PrivateBytes = 64L * 1024 * 1024,
                RendererObjects = 12, RendererCulled = 3, RendererVertices = 4000,
                CullingVisible = 9, PhysicsJoints = 2, PhysicsTriggers = 1, PhysicsFixtures = 5,
                EcsRenderables = 6, AudioClips = 4, AudioLoops = 2, VfxEffects = 3,
                NodeGraphs = 2, NodeEventFirings = 7, NodeTimersCompleted = 1,
                ScriptInstances = 5, ScriptsUpdated = 4, ScheduledTasks = 6, DeferredEvents = 8
            });
            double[] values = new double[1];
            Assert.Equal(1, history.CopySeries(RuntimeMetricSeries.AllocatedBytesPerSecondKb, values));
            Assert.Equal(300.0, values[0], 3);
            Assert.Equal(1, history.CopySeries(RuntimeMetricSeries.PrivateMb, values));
            Assert.Equal(64.0, values[0], 3);
            Assert.Equal(1, history.CopySeries(RuntimeMetricSeries.RendererObjects, values));
            Assert.Equal(12.0, values[0], 3);
            Assert.Equal(1, history.CopySeries(RuntimeMetricSeries.RendererVertices, values));
            Assert.Equal(4000.0, values[0], 3);
            Assert.Equal(1, history.CopySeries(RuntimeMetricSeries.PhysicsJoints, values));
            Assert.Equal(2.0, values[0], 3);
            Assert.Equal(1, history.CopySeries(RuntimeMetricSeries.ScriptInstances, values));
            Assert.Equal(5.0, values[0], 3);
            Assert.Equal(1, history.CopySeries(RuntimeMetricSeries.ScheduledTasks, values));
            Assert.Equal(6.0, values[0], 3);
            Assert.Equal(1, history.CopySeries(RuntimeMetricSeries.DeferredEvents, values));
            Assert.Equal(8.0, values[0], 3);
        }

        /// <summary>
        /// Tests that runtime metrics menu entry exists
        /// </summary>
        [Fact]
        public void RuntimeMetricsMenuEntryExists()
        {
            List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups();
            AppMenuGroup window = Assert.Single(groups, group => group.Title == "Window");
            Assert.Contains(window.Items, item => item.ActionId == "Runtime Metrics");
        }

        /// <summary>
        /// Metricses the window renders im plot dashboard while playing and after stop
        /// </summary>
        [NativeImGuiFact(true)]
        public void MetricsWindow_RendersImPlotDashboardWhilePlayingAndAfterStop()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            MetricsWindow window = new MetricsWindow(spaceWork);
            EditorState editor = spaceWork.Editor;

            ImDrawData empty = session.RenderWindow(window.Render);
            Assert.True(empty.Valid != 0);
            Assert.True(empty.TotalVtxCount > 0);

            editor.Play();
            editor.Tick(1f / 60f);
            editor.Tick(1f / 60f);
            for (int tab = 0; tab < 5; tab++)
            {
                window.ForcedTabIndex = tab;
                ImDrawData playing = session.RenderWindow(window.Render);
                Assert.True(playing.Valid != 0);
                Assert.True(playing.TotalVtxCount > 0);
            }

            window.ForcedTabIndex = -1;
            editor.Stop();
            ImDrawData stopped = session.RenderWindow(window.Render);
            Assert.True(stopped.Valid != 0);
            Assert.True(stopped.TotalVtxCount > 0);

            editor.Metrics.ClearHistory();
            ImDrawData cleared = session.RenderWindow(window.Render);
            Assert.True(cleared.Valid != 0);
            Assert.True(cleared.TotalVtxCount > 0);
        }
    }
}
