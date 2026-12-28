using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Verifies Rider-style drag and drop ordering of sidebar tool window buttons on a real ImGui context.
    /// </summary>
    public class SidebarDragDropTests
    {
        /// <summary>
        /// The sidebar probe positions class
        /// </summary>
        private sealed class SidebarProbePositions
        {
            /// <summary>
            /// The source center
            /// </summary>
            public Vector2F SourceCenter;
            /// <summary>
            /// The left target center
            /// </summary>
            public Vector2F LeftTargetCenter;
            /// <summary>
            /// The right target center
            /// </summary>
            public Vector2F RightTargetCenter;
            /// <summary>
            /// The right bottom target center
            /// </summary>
            public Vector2F RightBottomTargetCenter;
            /// <summary>
            /// The drop zone point
            /// </summary>
            public Vector2F DropZonePoint;
        }

        /// <summary>
        /// Prepares the engine using the specified session
        /// </summary>
        /// <param name="session">The session</param>
        /// <param name="engine">The engine</param>
        private static void PrepareEngine(NativeImGuiSession session, Engine engine)
        {
            SpaceWork scaffold = session.CreateSpaceWorkWithFonts();
            engine._spaceWork.Viewport = scaffold.Viewport;
            engine._spaceWork.FontLoaded16Solid = scaffold.FontLoaded16Solid;
        }

        /// <summary>
        /// Renders the sidebar probe using the specified engine
        /// </summary>
        /// <param name="engine">The engine</param>
        /// <param name="positions">The positions</param>
        private static void RenderSidebarProbe(Engine engine, SidebarProbePositions positions)
        {
            ImGui.SetNextWindowPos(new Vector2F(100f, 100f));
            ImGui.SetNextWindowSize(new Vector2F(220f, 420f));
            ImGui.Begin("SidebarDragProbe", ImGuiWindowFlags.NoTitleBar |
                                            ImGuiWindowFlags.NoResize |
                                            ImGuiWindowFlags.NoMove |
                                            ImGuiWindowFlags.NoScrollbar |
                                            ImGuiWindowFlags.NoScrollWithMouse);

            ImGui.SetCursorPos(new Vector2F(10f, 10f));
            Vector2F source = ImGui.GetCursorScreenPos();
            engine.DrawSidebarToolButton(EditorToolWindowId.Hierarchy, EditorToolWindowSidebar.Left, FontAwesome5.ProjectDiagram, "Hierarchy");

            ImGui.SetCursorPos(new Vector2F(10f, 80f));
            Vector2F leftTarget = ImGui.GetCursorScreenPos();
            engine.DrawSidebarToolButton(EditorToolWindowId.Project, EditorToolWindowSidebar.Left, FontAwesome5.Stream, "Project");

            ImGui.SetCursorPos(new Vector2F(10f, 150f));
            Vector2F rightTarget = ImGui.GetCursorScreenPos();
            engine.DrawSidebarToolButton(EditorToolWindowId.Settings, EditorToolWindowSidebar.Right, FontAwesome5.Wrench, "Settings");

            ImGui.SetCursorPos(new Vector2F(10f, 220f));
            Vector2F rightBottomTarget = ImGui.GetCursorScreenPos();
            engine.DrawSidebarToolButton(EditorToolWindowId.Game, EditorToolWindowSidebar.Right, FontAwesome5.Gamepad, "Game");

            ImGui.SetCursorPos(new Vector2F(10f, 300f));
            Vector2F zone = ImGui.GetCursorScreenPos();
            engine.DrawSidebarDropZone(EditorToolWindowSidebar.Left);
            ImGui.End();

            positions.SourceCenter = new Vector2F(source.X + 16f, source.Y + 16f);
            positions.LeftTargetCenter = new Vector2F(leftTarget.X + 16f, leftTarget.Y + 16f);
            positions.RightTargetCenter = new Vector2F(rightTarget.X + 16f, rightTarget.Y + 16f);
            positions.RightBottomTargetCenter = new Vector2F(rightBottomTarget.X + 16f, rightBottomTarget.Y + 16f);
            positions.DropZonePoint = new Vector2F(zone.X + 16f, zone.Y + 12f);
        }

        /// <summary>
        /// Drags the with mouse using the specified session
        /// </summary>
        /// <param name="session">The session</param>
        /// <param name="io">The io</param>
        /// <param name="draw">The draw</param>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        private static void DragWithMouse(NativeImGuiSession session, ImGuiIoPtr io, Action draw, Vector2F from, Vector2F to)
        {
            io.AddMousePosEvent(from.X, from.Y);
            session.RenderWindow(draw);
            session.RenderWindow(draw);

            io.AddMouseButtonEvent(0, true);
            session.RenderWindow(draw);

            io.AddMousePosEvent(from.X + 10f, from.Y + 5f);
            session.RenderWindow(draw);
            session.RenderWindow(draw);

            io.AddMousePosEvent(to.X, to.Y);
            session.RenderWindow(draw);
            session.RenderWindow(draw);

            io.AddMouseButtonEvent(0, false);
            session.RenderWindow(draw);
            session.RenderWindow(draw);
        }

        /// <summary>
        /// Sets the raw payload using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="value">The value</param>
        /// <param name="byteCount">The byte count</param>
        private static void SetRawPayload(string type, int value, int byteCount)
        {
            IntPtr data = Marshal.AllocHGlobal(byteCount);
            try
            {
                if (byteCount >= sizeof(int))
                {
                    Marshal.WriteInt32(data, value);
                }
                else
                {
                    Marshal.WriteByte(data, (byte) value);
                }

                ImGui.SetDragDropPayload(type, data, (uint) byteCount);
            }
            finally
            {
                Marshal.FreeHGlobal(data);
            }
        }

        /// <summary>
        /// Engines the draw sidebars renders draggable tool window buttons
        /// </summary>
        [NativeImGuiFact]
        public void Engine_DrawSidebars_RendersDraggableToolWindowButtons()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            Engine engine = new Engine();
            PrepareEngine(session, engine);

            ImDrawData left = session.RenderWindow(engine.DrawLeftSidebar);
            ImDrawData right = session.RenderWindow(engine.DrawRightSidebar);

            Assert.True(left.Valid != 0);
            Assert.True(left.TotalVtxCount > 0);
            Assert.True(right.Valid != 0);
            Assert.True(right.TotalVtxCount > 0);

            engine._spaceWork.ToolWindows.MoveToolWindow(EditorToolWindowId.Scene, EditorToolWindowSidebar.Left, 0);
            ImDrawData reorderedLeft = session.RenderWindow(engine.DrawLeftSidebar);
            Assert.True(reorderedLeft.TotalVtxCount > 0);
        }

        /// <summary>
        /// Engines the drag sidebar button moves it to opposite sidebar
        /// </summary>
        [NativeImGuiFact]
        public void Engine_DragSidebarButton_MovesItToOppositeSidebar()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            Engine engine = new Engine();
            PrepareEngine(session, engine);
            EditorToolWindowManager manager = engine._spaceWork.ToolWindows;
            SidebarProbePositions positions = new SidebarProbePositions();
            Action draw = () => RenderSidebarProbe(engine, positions);

            session.RenderWindow(draw);
            Vector2F targetAfterCenter = new Vector2F(positions.RightTargetCenter.X, positions.RightTargetCenter.Y + 10f);
            DragWithMouse(session, io, draw, positions.SourceCenter, targetAfterCenter);

            Assert.Equal(EditorToolWindowSidebar.Right, manager.GetSidebar(EditorToolWindowId.Hierarchy));
            Assert.DoesNotContain(EditorToolWindowId.Hierarchy, manager.GetSidebarItems(EditorToolWindowSidebar.Left));
            Assert.Equal(EditorToolWindowId.Hierarchy, manager.GetSidebarItems(EditorToolWindowSidebar.Right)[1]);
        }

        /// <summary>
        /// Engines the drag sidebar button reorders within sidebar before target
        /// </summary>
        [NativeImGuiFact]
        public void Engine_DragSidebarButton_ReordersWithinSidebarBeforeTarget()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            Engine engine = new Engine();
            PrepareEngine(session, engine);
            EditorToolWindowManager manager = engine._spaceWork.ToolWindows;
            SidebarProbePositions positions = new SidebarProbePositions();
            Action draw = () => RenderSidebarProbe(engine, positions);

            session.RenderWindow(draw);
            Vector2F targetBeforeCenter = new Vector2F(positions.SourceCenter.X, positions.SourceCenter.Y - 10f);
            DragWithMouse(session, io, draw, positions.LeftTargetCenter, targetBeforeCenter);

            IReadOnlyList<EditorToolWindowId> left = manager.GetSidebarItems(EditorToolWindowSidebar.Left);
            Assert.Equal(EditorToolWindowId.Project, left[0]);
            Assert.Equal(EditorToolWindowId.Hierarchy, left[1]);
        }

        /// <summary>
        /// Engines the drag sidebar button moves between top and bottom sections
        /// </summary>
        [NativeImGuiFact]
        public void Engine_DragSidebarButton_MovesBetweenTopAndBottomSections()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            Engine engine = new Engine();
            PrepareEngine(session, engine);
            EditorToolWindowManager manager = engine._spaceWork.ToolWindows;
            SidebarProbePositions positions = new SidebarProbePositions();
            Action draw = () => RenderSidebarProbe(engine, positions);

            session.RenderWindow(draw);
            Vector2F bottomAfter = new Vector2F(positions.RightBottomTargetCenter.X,
                positions.RightBottomTargetCenter.Y + 8f);
            DragWithMouse(session, io, draw, positions.SourceCenter, bottomAfter);

            Assert.Equal(EditorToolWindowSidebar.Right, manager.GetSidebar(EditorToolWindowId.Hierarchy));
            Assert.Equal(EditorToolWindowSection.Bottom,
                manager.GetSidebarSection(EditorToolWindowId.Hierarchy));
            IReadOnlyList<EditorToolWindowId> rightBottom =
                manager.GetSidebarItems(EditorToolWindowSidebar.Right, EditorToolWindowSection.Bottom);
            Assert.Equal(EditorToolWindowId.Hierarchy, rightBottom[1]);

            Vector2F topBefore = new Vector2F(positions.LeftTargetCenter.X,
                positions.LeftTargetCenter.Y - 10f);
            DragWithMouse(session, io, draw, positions.RightBottomTargetCenter, topBefore);
            Assert.Equal(EditorToolWindowSidebar.Left, manager.GetSidebar(EditorToolWindowId.Game));
            Assert.Equal(EditorToolWindowSection.Top,
                manager.GetSidebarSection(EditorToolWindowId.Game));
        }

        /// <summary>
        /// Engines the drop sidebar button on empty zone appends it to sidebar
        /// </summary>
        [NativeImGuiFact]
        public void Engine_DropSidebarButtonOnEmptyZone_AppendsItToSidebar()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            Engine engine = new Engine();
            PrepareEngine(session, engine);
            EditorToolWindowManager manager = engine._spaceWork.ToolWindows;
            SidebarProbePositions positions = new SidebarProbePositions();
            Action draw = () => RenderSidebarProbe(engine, positions);

            session.RenderWindow(draw);
            DragWithMouse(session, io, draw, positions.SourceCenter, positions.DropZonePoint);

            Assert.Equal(EditorToolWindowSidebar.Left, manager.GetSidebar(EditorToolWindowId.Hierarchy));
            Assert.Equal(EditorToolWindowSection.Bottom,
                manager.GetSidebarSection(EditorToolWindowId.Hierarchy));
            IReadOnlyList<EditorToolWindowId> left = manager.GetSidebarItems(EditorToolWindowSidebar.Left);
            Assert.Equal(EditorToolWindowId.Hierarchy, left[left.Count - 1]);
        }

        /// <summary>
        /// Engines the sidebar tooltip and reset button render hover feedback
        /// </summary>
        [NativeImGuiFact]
        public void Engine_SidebarTooltipAndResetButton_RenderHoverFeedback()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            Engine engine = new Engine();
            PrepareEngine(session, engine);

            session.RenderWindow(engine.DrawLeftSidebar);
            io.AddMousePosEvent(20f, 70f);
            session.RenderWindow(engine.DrawLeftSidebar);
            session.RenderWindow(engine.DrawRightSidebar);

            Assert.Equal(EditorToolWindowSidebar.Left, engine._spaceWork.ToolWindows.GetSidebar(EditorToolWindowId.Hierarchy));
        }

        /// <summary>
        /// Tools the window drag drop rejects foreign short and out of range payloads
        /// </summary>
        [NativeImGuiFact]
        public void ToolWindowDragDrop_RejectsForeignShortAndOutOfRangePayloads()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            Vector2F sourceCenter = default;
            Vector2F targetCenter = default;
            int payloadKind = 0;
            bool accepted = false;
            bool delivered = false;
            EditorToolWindowId acceptedId = default;

            void Draw()
            {
                ImGui.SetNextWindowPos(new Vector2F(100f, 100f));
                ImGui.SetNextWindowSize(new Vector2F(250f, 300f));
                ImGui.Begin("SidebarPayloadProbe", ImGuiWindowFlags.NoTitleBar |
                                                   ImGuiWindowFlags.NoResize |
                                                   ImGuiWindowFlags.NoMove |
                                                   ImGuiWindowFlags.NoScrollbar |
                                                   ImGuiWindowFlags.NoScrollWithMouse);

                ImGui.SetCursorPos(new Vector2F(10f, 10f));
                Vector2F source = ImGui.GetCursorScreenPos();
                ImGui.Button("payloadSource", new Vector2F(32f, 32f));
                if (payloadKind == 1 && ImGui.BeginDragDropSource())
                {
                    try
                    {
                        SetRawPayload("ALIS_ASSET", (int) EditorToolWindowId.Export, sizeof(int));
                    }
                    finally
                    {
                        ImGui.EndDragDropSource();
                    }
                }
                else if (payloadKind == 2 && ImGui.BeginDragDropSource())
                {
                    try
                    {
                        SetRawPayload(ToolWindowDragDrop.PayloadType, (int) EditorToolWindowId.Export, 1);
                    }
                    finally
                    {
                        ImGui.EndDragDropSource();
                    }
                }
                else if (payloadKind == 3 && ImGui.BeginDragDropSource())
                {
                    try
                    {
                        SetRawPayload(ToolWindowDragDrop.PayloadType, -1, sizeof(int));
                    }
                    finally
                    {
                        ImGui.EndDragDropSource();
                    }
                }
                else if (payloadKind == 4 && ImGui.BeginDragDropSource())
                {
                    try
                    {
                        SetRawPayload(ToolWindowDragDrop.PayloadType, 999, sizeof(int));
                    }
                    finally
                    {
                        ImGui.EndDragDropSource();
                    }
                }
                else if (payloadKind == 5)
                {
                    ToolWindowDragDrop.BeginSource(EditorToolWindowId.Export, string.Empty);
                }

                ImGui.SetCursorPos(new Vector2F(10f, 120f));
                Vector2F target = ImGui.GetCursorScreenPos();
                ImGui.InvisibleButton("payloadTarget", new Vector2F(32f, 32f));
                if (ToolWindowDragDrop.TryAcceptTarget(out EditorToolWindowId candidate, out bool isDelivery))
                {
                    accepted = true;
                    acceptedId = candidate;
                    delivered = isDelivery;
                }

                ImGui.End();
                sourceCenter = new Vector2F(source.X + 16f, source.Y + 16f);
                targetCenter = new Vector2F(target.X + 16f, target.Y + 16f);
            }

            session.RenderWindow(Draw);
            for (int kind = 1; kind <= 4; kind++)
            {
                payloadKind = kind;
                accepted = false;
                delivered = false;
                acceptedId = default;
                DragWithMouse(session, io, Draw, sourceCenter, targetCenter);
                Assert.False(accepted);
                Assert.False(delivered);
                Assert.Equal(default, acceptedId);
            }

            payloadKind = 5;
            accepted = false;
            delivered = false;
            acceptedId = default;
            DragWithMouse(session, io, Draw, sourceCenter, targetCenter);
            Assert.True(accepted);
            Assert.True(delivered);
            Assert.Equal(EditorToolWindowId.Export, acceptedId);
        }
    }
}
