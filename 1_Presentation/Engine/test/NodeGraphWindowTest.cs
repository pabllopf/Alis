using System;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Tests for the visual node graph tool window, its tool-window registration and console commands.
    /// </summary>
    public class NodeGraphWindowTest
    {
        /// <summary>
        /// Tests that node graph window registers as tool window and exposes dedicated title
        /// </summary>
        [Fact]
        public void NodeGraphWindow_RegistersAsToolWindowAndExposesDedicatedTitle()
        {
            Assert.Contains("Node Graph", NodeGraphWindow.WindowName);
            EditorToolWindowManager manager = new EditorToolWindowManager();
            Assert.True(manager.IsVisible(EditorToolWindowId.NodeGraph));
            manager.Hide(EditorToolWindowId.NodeGraph);
            Assert.False(manager.IsVisible(EditorToolWindowId.NodeGraph));
            manager.Toggle(EditorToolWindowId.NodeGraph);
            Assert.True(manager.IsVisible(EditorToolWindowId.NodeGraph));
        }

        /// <summary>
        /// Nodes the graph window renders free graph and sample blueprint
        /// </summary>
        [NativeImGuiFact(true)]
        public void NodeGraphWindow_RendersFreeGraphAndSampleBlueprint()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            TestEditorScenes.LoadSampleScene(spaceWork.Editor);
            NodeGraphWindow window = new NodeGraphWindow(spaceWork);
            try
            {
                ImDrawData noSelection = session.RenderWindow(window.Render);
                Assert.True(noSelection.Valid != 0);
                Assert.True(noSelection.TotalVtxCount > 0);

                spaceWork.Editor.SelectObject(16);
                Assert.Null(spaceWork.Editor.GetSelectedObject().NodeGraph);
                ImDrawData noGraph = session.RenderWindow(window.Render);
                Assert.True(noGraph.Valid != 0);
                Assert.True(noGraph.TotalVtxCount > 0);

                spaceWork.Editor.SelectObject(15);
                Assert.NotNull(spaceWork.Editor.GetSelectedObject().NodeGraph);
                ImDrawData sample = session.RenderWindow(window.Render);
                Assert.True(sample.Valid != 0);
                Assert.True(sample.TotalVtxCount > 0);
                ImDrawData sampleSecondFrame = session.RenderWindow(window.Render);
                Assert.True(sampleSecondFrame.Valid != 0);
                Assert.True(sampleSecondFrame.TotalVtxCount > 0);
                Assert.True(spaceWork.Editor.GetSelectedObject().NodeGraph.Validate(out string error), error);
                Vector2F nodeSize = Alis.Extension.Graphic.Ui.Extras.Node.ImNodes.GetNodeDimensions(1);
                Assert.True(nodeSize.X >= 140f, $"node width was {nodeSize.X}");
                Assert.True(nodeSize.Y > 30f, $"node height was {nodeSize.Y}");

                spaceWork.Editor.Play();
                ImDrawData playing = session.RenderWindow(window.Render);
                Assert.True(playing.Valid != 0);
                Assert.True(playing.TotalVtxCount > 0);
                spaceWork.Editor.Stop();
            }
            finally
            {
                window.Dispose();
            }
        }

        /// <summary>
        /// Nodes the graph window drag moves nodes at configured speed and undo restores position
        /// </summary>
        [NativeImGuiFact(true)]
        public void NodeGraphWindow_DragMovesNodesAtConfiguredSpeedAndUndoRestoresPosition()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            TestEditorScenes.LoadSampleScene(spaceWork.Editor);
            spaceWork.Editor.SelectObject(15);
            SceneObject owner = spaceWork.Editor.GetSelectedObject();
            SceneGraphNode node = owner.NodeGraph.Nodes[0];
            NodeGraphWindow window = new NodeGraphWindow(spaceWork);
            try
            {
                session.RenderWindow(window.Render);
                session.RenderWindow(window.Render);
                Vector2F nodeScreen = Alis.Extension.Graphic.Ui.Extras.Node.ImNodes.GetNodeScreenSpacePos(node.Id);
                Vector2F panningBefore = Alis.Extension.Graphic.Ui.Extras.Node.ImNodes.EditorContextGetPanning();
                Vector2F before = node.Position;
                float x = nodeScreen.X + 15f;
                float y = nodeScreen.Y + 12f;
                ImGui.GetIo().AddMousePosEvent(x, y);
                session.RenderWindow(window.Render);
                ImGui.GetIo().AddMouseButtonEvent(0, true);
                session.RenderWindow(window.Render);
                ImGui.GetIo().AddMousePosEvent(x + 10f, y + 5f);
                session.RenderWindow(window.Render);
                // Holding the mouse still must not let the node snap or drift on the next frame.
                session.RenderWindow(window.Render);
                Assert.Equal(before.X + 3.5f, node.Position.X, 2);
                Assert.Equal(before.Y + 1.75f, node.Position.Y, 2);
                Vector2F panningDuring = Alis.Extension.Graphic.Ui.Extras.Node.ImNodes.EditorContextGetPanning();
                Assert.Equal(panningBefore.X, panningDuring.X, 2);
                Assert.Equal(panningBefore.Y, panningDuring.Y, 2);

                ImGui.GetIo().AddMouseButtonEvent(0, false);
                session.RenderWindow(window.Render);

                Assert.Equal(node.Id, window.SelectedNodeId);
                Assert.Equal(before.X + 3.5f, node.Position.X, 2);
                Assert.Equal(before.Y + 1.75f, node.Position.Y, 2);
                Assert.True(spaceWork.Editor.Undo());
                SceneGraphNode restored = spaceWork.Editor.GetSelectedObject()?.NodeGraph?.Nodes[0];
                Assert.NotNull(restored);
                Assert.Equal(before.X, restored.Position.X, 2);
                Assert.Equal(before.Y, restored.Position.Y, 2);
            }
            finally
            {
                window.Dispose();
            }
        }

        /// <summary>
        /// Nodes the graph window dragging node outside canvas keeps canvas anchored
        /// </summary>
        [NativeImGuiFact(true)]
        public void NodeGraphWindow_DraggingNodeOutsideCanvasKeepsCanvasAnchored()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            TestEditorScenes.LoadSampleScene(spaceWork.Editor);
            spaceWork.Editor.SelectObject(15);
            SceneObject owner = spaceWork.Editor.GetSelectedObject();
            SceneGraphNode node = owner.NodeGraph.Nodes[0];
            NodeGraphWindow window = new NodeGraphWindow(spaceWork);
            try
            {
                session.RenderWindow(window.Render);
                session.RenderWindow(window.Render);
                Vector2F nodeScreen = Alis.Extension.Graphic.Ui.Extras.Node.ImNodes.GetNodeScreenSpacePos(node.Id);
                Vector2F nodeSize = Alis.Extension.Graphic.Ui.Extras.Node.ImNodes.GetNodeDimensions(node.Id);
                Vector2F panningBefore = Alis.Extension.Graphic.Ui.Extras.Node.ImNodes.EditorContextGetPanning();
                Vector2F nodeBefore = node.Position;
                float x = nodeScreen.X + nodeSize.X * 0.5f;
                float y = nodeScreen.Y + 34f;
                ImGui.GetIo().AddMousePosEvent(x, y);
                session.RenderWindow(window.Render);
                ImGui.GetIo().AddMouseButtonEvent(0, true);
                session.RenderWindow(window.Render);
                ImGui.GetIo().AddMousePosEvent(x + 25f, y + 15f);
                session.RenderWindow(window.Render);
                session.RenderWindow(window.Render);
                ImGui.GetIo().AddMousePosEvent(x + 60f, y + 40f);
                session.RenderWindow(window.Render);
                // Dragging past the canvas/window edge used to trigger ImNodes auto-panning.
                ImGui.GetIo().AddMousePosEvent(1500f, 650f);
                session.RenderWindow(window.Render);
                session.RenderWindow(window.Render);
                session.RenderWindow(window.Render);
                ImGui.GetIo().AddMouseButtonEvent(0, false);
                session.RenderWindow(window.Render);

                Vector2F panningAfter = Alis.Extension.Graphic.Ui.Extras.Node.ImNodes.EditorContextGetPanning();
                Assert.Equal(panningBefore.X, panningAfter.X, 2);
                Assert.Equal(panningBefore.Y, panningAfter.Y, 2);
                Assert.True(node.Position.X > nodeBefore.X + 10f);
                Assert.True(node.Position.Y > nodeBefore.Y + 5f);
            }
            finally
            {
                window.Dispose();
            }
        }

        /// <summary>
        /// Texts the unformatted contributes layout width for node content
        /// </summary>
        [NativeImGuiFact]
        public void TextUnformatted_ContributesLayoutWidthForNodeContent()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            Vector2F itemSize = default;
            session.RenderWindow(() =>
            {
                ImGui.Begin("TextLayoutProbe");
                ImGui.TextUnformatted("Hello visual scripting nodes");
                itemSize = ImGui.GetItemRectSize();
                ImGui.End();
            });

            Assert.True(itemSize.X > 20f, $"TextUnformatted item width was {itemSize.X}");
        }

        /// <summary>
        /// Tests that console window node commands create wire inspect remove and report errors
        /// </summary>
        [Fact]
        public void ConsoleWindow_NodeCommandsCreateWireInspectRemoveAndReportErrors()
        {
            SpaceWork spaceWork = new SpaceWork();
            TestEditorScenes.LoadSampleScene(spaceWork.Editor);
            TextWriter originalOut = Console.Out;
            ConsoleWindow window = new ConsoleWindow(spaceWork);
            try
            {
                spaceWork.Editor.SelectObject(16);
                window.ExecuteCommand("nodes");
                Assert.True(window.Metrics.Info >= 1);

                window.ExecuteCommand("node new");
                SceneObject owner = spaceWork.Editor.GetSelectedObject();
                Assert.NotNull(owner.NodeGraph);
                Assert.Equal(2, owner.NodeGraph.Nodes.Count);

                window.ClearOutput();
                window.ExecuteCommand("node add branch");
                Assert.Equal(3, owner.NodeGraph.Nodes.Count);
                SceneGraphNode branch = owner.NodeGraph.Nodes[2];
                Assert.Equal(SceneNodeKind.Branch, branch.Kind);

                window.ExecuteCommand($"node link 2 {branch.Id}");
                Assert.Equal(2, owner.NodeGraph.Links.Count);

                int warningsBefore = window.Metrics.Warnings;
                window.ExecuteCommand($"node link {branch.Id} 2");
                Assert.Equal(warningsBefore + 1, window.Metrics.Warnings);
                Assert.Equal(2, owner.NodeGraph.Links.Count);

                window.ExecuteCommand("node info");
                Assert.True(window.Metrics.Info >= 3);

                window.ExecuteCommand($"node remove {branch.Id}");
                Assert.Equal(2, owner.NodeGraph.Nodes.Count);
                Assert.Single(owner.NodeGraph.Links);

                window.ExecuteCommand("node delete");
                Assert.Null(owner.NodeGraph);

                warningsBefore = window.Metrics.Warnings;
                window.ExecuteCommand("node add log");
                Assert.Equal(warningsBefore + 1, window.Metrics.Warnings);

                window.ExecuteCommand("help");
                Assert.True(window.Metrics.Info > 0);
            }
            finally
            {
                window.Dispose();
                Console.SetOut(originalOut);
            }
        }
    }
}
