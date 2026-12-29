using System;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Menus;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Verifies the background process tracker and the status bar process widget/popup.
    /// </summary>
    public class BackgroundProcessTests
    {
        /// <summary>The process center tracks progress, pause state callbacks and completion.</summary>
        [Fact]
        public void BackgroundProcessCenter_TracksProgressPauseAndCompletion()
        {
            BackgroundProcessCenter center = new BackgroundProcessCenter();
            bool? pauseObserved = null;
            BackgroundProcess process = center.Begin("Analyzing project", "Analyzing project...", "Assets/Scripts",
                true, true, paused => pauseObserved = paused);
            Assert.NotNull(process);
            Assert.Equal(1, center.ActiveCount);
            Assert.Same(process, center.CurrentActive);
            Assert.Equal(BackgroundProcessState.Running, process.State);

            center.Update(process.Id, 0.5f, "Halfway", "Assets/Scripts/Player.cs", false);
            Assert.Equal(0.5f, process.Progress);
            Assert.Equal("Halfway", process.Status);
            Assert.Equal("Assets/Scripts/Player.cs", process.Detail);
            Assert.False(process.Indeterminate);

            Assert.True(center.TogglePause(process.Id));
            Assert.True(process.IsPaused);
            Assert.Equal(BackgroundProcessState.Paused, process.State);
            Assert.True(pauseObserved);
            Assert.True(center.TogglePause(process.Id));
            Assert.False(pauseObserved);
            Assert.Equal(BackgroundProcessState.Running, process.State);

            center.Complete(process.Id, "Done");
            Assert.Equal(BackgroundProcessState.Completed, process.State);
            Assert.Equal(1f, process.Progress);
            Assert.Equal(0, center.ActiveCount);
            Assert.Null(center.CurrentActive);
            center.ClearFinished();
            Assert.Equal(0, center.Count);
        }

        /// <summary>The bottom bar renders the process indicator and the Processes popup only when requested.</summary>
        [NativeImGuiFact]
        public void BottomMenu_RendersProcessWidgetAndProcessesPopup()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            BackgroundProcess process = spaceWork.BackgroundProcesses.Begin("Analyzing project",
                "Analyzing project...", "Alis/2_Application/Alis/samples/alis.sample.egg/src/bin/Debug/net10.0/browser-wasm",
                true, true);
            BottomMenu menu = new BottomMenu(spaceWork);

            ImDrawData compact = session.RenderWindow(menu.RenderInline);
            Assert.True(compact.Valid != 0);
            Assert.True(compact.TotalVtxCount > 0);
            Assert.False(menu.IsProcessPopupOpen);
            Assert.True(menu.LastProcessWidgetMax.X > 0f);
            Assert.True(menu.LastProcessWidgetMax.X <= menu.LastErrorsButtonMinX,
                "Process widget must sit to the left of the error status button.");
            Assert.True(menu.LastErrorsButtonMinX - menu.LastProcessWidgetMax.X <= 24f,
                "Process widget must sit directly beside the error status button.");

            menu.SetProcessPopupOpenForTests(true);
            ImDrawData popup = session.RenderWindow(menu.RenderInline);
            Assert.True(popup.Valid != 0);
            Assert.True(popup.TotalVtxCount > 0);
            Assert.True(menu.IsProcessPopupOpen);

            Assert.True(spaceWork.BackgroundProcesses.TogglePause(process.Id));
            ImDrawData paused = session.RenderWindow(menu.RenderInline);
            Assert.True(paused.Valid != 0);
            Assert.True(process.IsPaused);

            spaceWork.BackgroundProcesses.Fail(process.Id, "Build failed");
            ImDrawData finished = session.RenderWindow(menu.RenderInline);
            Assert.True(finished.Valid != 0);
            Assert.False(menu.IsProcessPopupOpen);
        }
    }
}
