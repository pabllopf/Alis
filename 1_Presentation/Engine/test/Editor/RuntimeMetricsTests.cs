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

        [Fact]
        public void EditorState_PlaySessionRecordsRuntimeAndResourceMetrics()
        {
            EditorState editor = new EditorState();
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

        [Fact]
        public void RuntimeMetricsMenuEntryExists()
        {
            List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups();
            AppMenuGroup window = Assert.Single(groups, group => group.Title == "Window");
            Assert.Contains(window.Items, item => item.ActionId == "Runtime Metrics");
        }

        [NativeImGuiFact]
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
            ImDrawData playing = session.RenderWindow(window.Render);
            Assert.True(playing.Valid != 0);
            Assert.True(playing.TotalVtxCount > 0);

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
