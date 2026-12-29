using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Windows;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;
using Xunit;

namespace Alis.App.Engine.Test.Windows
{
    /// <summary>
    ///     Verifies the Rider-style Notifications tool window: timeline entries, unread state,
    ///     clear-all behavior, sidebar bell and menu-action integration, plus native ImGui rendering.
    /// </summary>
    public class NotificationsWindowTests
    {
        /// <summary>
        ///     Notification center keeps newest entries first, bounds the timeline and tracks unread state.
        /// </summary>
        [Fact]
        public void NotificationCenter_TracksUnreadAndBoundsTimeline()
        {
            NotificationCenter center = new NotificationCenter {MaxItems = 2};
            DateTimeOffset time = new DateTimeOffset(2026, 12, 29, 11, 7, 6, TimeSpan.Zero);
            EditorNotification first = center.Add(NotificationSeverity.Error, "Build failed at 11:07:06", "Build",
                NotificationTarget.Export, time);
            EditorNotification second = center.Add(NotificationSeverity.Success, "Build completed at 11:09:00", "Build",
                NotificationTarget.Export, time.AddMinutes(2));
            Assert.NotNull(first);
            Assert.NotNull(second);
            Assert.Equal(2, center.Count);
            Assert.Equal(2, center.UnreadCount);

            List<EditorNotification> snapshot = new List<EditorNotification>(center.Snapshot());
            Assert.Equal("Build completed at 11:09:00", snapshot[0].Message);
            Assert.Equal(NotificationSeverity.Error, snapshot[1].Severity);
            Assert.Equal(NotificationTarget.Export, snapshot[1].Target);

            Assert.True(center.MarkRead(second.Id));
            Assert.Equal(1, center.UnreadCount);
            Assert.Equal(1, center.MarkAllRead());
            Assert.Equal(0, center.UnreadCount);

            center.Add(NotificationSeverity.Warning, "Third", "Scripts", NotificationTarget.ScriptEditor, time);
            Assert.Equal(2, center.Count);
            Assert.True(center.ClearAll());
            Assert.Equal(0, center.Count);
            Assert.Equal(0, center.UnreadCount);
        }

        /// <summary>
        ///     The notifications window renders empty and populated timelines without errors.
        /// </summary>
        [NativeImGuiFact]
        public void NotificationsWindow_RendersEmptyAndPopulatedTimeline()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            NotificationsWindow window = new NotificationsWindow(spaceWork);
            ImDrawData emptyData = session.RenderWindow(window.Render);
            Assert.True(emptyData.Valid != 0);
            Assert.True(emptyData.TotalVtxCount > 0);

            DateTimeOffset time = new DateTimeOffset(2026, 12, 29, 11, 7, 6, TimeSpan.Zero);
            spaceWork.Notifications.Add(NotificationSeverity.Error, "Build failed at 11:07:06", "Build",
                NotificationTarget.Export, time);
            ImDrawData populatedData = session.RenderWindow(window.Render);
            Assert.True(populatedData.Valid != 0);
            Assert.True(populatedData.TotalVtxCount > 0);
            Assert.Equal(1, spaceWork.Notifications.UnreadCount);
        }

        /// <summary>
        ///     The Notifications menu action, sidebar icon, build notifications and tool-window routing work.
        /// </summary>
        [NativeImGuiFact]
        public void NotificationsWindow_IntegratesWithMenuSidebarAndBuildNotifications()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            TopMenuAction.SetSpaceWork(spaceWork);
            Assert.Equal(EditorToolWindowId.Notifications,
                spaceWork.ToolWindows.GetSidebarItems(EditorToolWindowSidebar.Right)[0]);
            Assert.Equal(FontAwesome5.Bell, Engine.GetSidebarIcon(EditorToolWindowId.Notifications));
            Assert.Contains("Notifications", Engine.GetSidebarTooltipKey(EditorToolWindowId.Notifications));

            spaceWork.ToolWindows.Hide(EditorToolWindowId.Notifications);
            TopMenuAction.ExecuteMenuAction("Notifications");
            Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Notifications));

            ExportWindow export = new ExportWindow(spaceWork);
            export.NotifyBuildResult(false);
            export.NotifyBuildResult(true);
            IReadOnlyList<EditorNotification> snapshot = spaceWork.Notifications.Snapshot();
            Assert.Equal(2, snapshot.Count);
            Assert.Equal(NotificationSeverity.Success, snapshot[0].Severity);
            Assert.Equal(NotificationSeverity.Error, snapshot[1].Severity);
            Assert.StartsWith("Build failed at ", snapshot[1].Message);
            Assert.Equal(NotificationTarget.Export, snapshot[1].Target);

            ImDrawData drawData = session.RenderWindow(spaceWork.NotificationsWindow.Render);
            Assert.True(drawData.Valid != 0);
            ImDrawData sidebar = session.RenderWindow(spaceWork.NotificationsWindow.Render);
            Assert.True(sidebar.Valid != 0);
            TopMenuAction.SetSpaceWork(null);
        }
    }
}
