using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Tests for the Rider-style sidebar tool manager, bottom status bar, console workflow and project helpers.
    /// </summary>
    public class EditorUiWorkflowTests
    {
        /// <summary>
        ///     Sidebar buttons start in the expected left/right groups and can move between them.
        /// </summary>
        [Fact]
        public void EditorToolWindowManager_MovesSidebarButtonsBetweenSides()
        {
            EditorToolWindowManager manager = new EditorToolWindowManager();

            IReadOnlyList<EditorToolWindowId> left = manager.GetSidebarItems(EditorToolWindowSidebar.Left);
            IReadOnlyList<EditorToolWindowId> right = manager.GetSidebarItems(EditorToolWindowSidebar.Right);

            Assert.Equal(11, left.Count);
            Assert.Equal(9, right.Count);
            Assert.Equal(EditorToolWindowId.Hierarchy, left[0]);
            Assert.Equal(EditorToolWindowId.Export, left[left.Count - 1]);
            Assert.Equal(EditorToolWindowId.Notifications, right[0]);
            Assert.Equal(EditorToolWindowId.Settings, right[1]);
            Assert.Equal(EditorToolWindowId.Extensions, right[2]);
            Assert.Equal(EditorToolWindowId.Agents, right[3]);
            Assert.Equal(EditorToolWindowId.Inspector, right[5]);
            Assert.Equal(EditorToolWindowId.Scene, right[right.Count - 1]);
            Assert.Equal(EditorToolWindowSidebar.Left, manager.GetSidebar(EditorToolWindowId.Hierarchy));
            Assert.Equal(EditorToolWindowSidebar.Right, manager.GetSidebar(EditorToolWindowId.Inspector));
            Assert.Equal(EditorToolWindowSidebar.Right, manager.GetSidebar(EditorToolWindowId.Game));

            manager.MoveToolWindow(EditorToolWindowId.Inspector, EditorToolWindowSidebar.Right, 2);
            Assert.Equal(EditorToolWindowSidebar.Right, manager.GetSidebar(EditorToolWindowId.Inspector));
            Assert.DoesNotContain(EditorToolWindowId.Inspector, manager.GetSidebarItems(EditorToolWindowSidebar.Left));
            IReadOnlyList<EditorToolWindowId> movedRight = manager.GetSidebarItems(EditorToolWindowSidebar.Right);
            Assert.Equal(EditorToolWindowId.Inspector, movedRight[2]);

            manager.MoveToolWindow(EditorToolWindowId.Game, EditorToolWindowSidebar.Left, -5);
            IReadOnlyList<EditorToolWindowId> movedLeft = manager.GetSidebarItems(EditorToolWindowSidebar.Left);
            Assert.Equal(EditorToolWindowId.Game, movedLeft[0]);

            manager.MoveToolWindow(EditorToolWindowId.Inspector, EditorToolWindowSidebar.Left, 999);
            IReadOnlyList<EditorToolWindowId> appendedLeft = manager.GetSidebarItems(EditorToolWindowSidebar.Left);
            Assert.Equal(EditorToolWindowId.Inspector, appendedLeft[appendedLeft.Count - 1]);

            IReadOnlyList<EditorToolWindowId> snapshot = manager.GetSidebarItems(EditorToolWindowSidebar.Left);
            Assert.NotSame(snapshot, manager.GetSidebarItems(EditorToolWindowSidebar.Left));
        }

        /// <summary>
        ///     Sidebar buttons can move between the top and bottom Rider-style sidebar sections.
        /// </summary>
        [Fact]
        public void EditorToolWindowManager_MovesSidebarButtonsBetweenTopAndBottomSections()
        {
            EditorToolWindowManager manager = new EditorToolWindowManager();

            Assert.Equal(EditorToolWindowSection.Top, manager.GetSidebarSection(EditorToolWindowId.Hierarchy));
            Assert.Equal(EditorToolWindowSection.Top, manager.GetSidebarSection(EditorToolWindowId.Settings));
            Assert.Equal(EditorToolWindowSection.Bottom, manager.GetSidebarSection(EditorToolWindowId.Console));
            Assert.Equal(EditorToolWindowSection.Bottom, manager.GetSidebarSection(EditorToolWindowId.Game));
            Assert.Equal(7, manager.GetSidebarItems(EditorToolWindowSidebar.Left, EditorToolWindowSection.Top).Count);
            Assert.Equal(4, manager.GetSidebarItems(EditorToolWindowSidebar.Left, EditorToolWindowSection.Bottom).Count);
            Assert.Equal(6, manager.GetSidebarItems(EditorToolWindowSidebar.Right, EditorToolWindowSection.Top).Count);
            Assert.Equal(3, manager.GetSidebarItems(EditorToolWindowSidebar.Right, EditorToolWindowSection.Bottom).Count);

            manager.MoveToolWindowToSection(EditorToolWindowId.Hierarchy, EditorToolWindowSidebar.Left,
                EditorToolWindowSection.Bottom);
            Assert.Equal(EditorToolWindowSection.Bottom,
                manager.GetSidebarSection(EditorToolWindowId.Hierarchy));
            IReadOnlyList<EditorToolWindowId> left = manager.GetSidebarItems(EditorToolWindowSidebar.Left);
            Assert.Equal(EditorToolWindowId.Hierarchy, left[left.Count - 1]);
            Assert.DoesNotContain(EditorToolWindowId.Hierarchy,
                manager.GetSidebarItems(EditorToolWindowSidebar.Left, EditorToolWindowSection.Top));

            manager.MoveToolWindowRelative(EditorToolWindowId.Settings, EditorToolWindowSidebar.Right,
                EditorToolWindowId.Game, true);
            Assert.Equal(EditorToolWindowSection.Bottom,
                manager.GetSidebarSection(EditorToolWindowId.Settings));
            IReadOnlyList<EditorToolWindowId> rightBottom =
                manager.GetSidebarItems(EditorToolWindowSidebar.Right, EditorToolWindowSection.Bottom);
            Assert.Equal(EditorToolWindowId.Settings, rightBottom[1]);

            manager.MoveToolWindowToSection(EditorToolWindowId.Extensions, EditorToolWindowSidebar.Right,
                EditorToolWindowSection.Bottom, true);
            rightBottom = manager.GetSidebarItems(EditorToolWindowSidebar.Right, EditorToolWindowSection.Bottom);
            Assert.Equal(EditorToolWindowId.Extensions, rightBottom[0]);

            manager.MoveToolWindow(EditorToolWindowId.Inspector, EditorToolWindowSidebar.Right, 0);
            Assert.Equal(EditorToolWindowSection.Top,
                manager.GetSidebarSection(EditorToolWindowId.Inspector));
            Assert.Equal(EditorToolWindowId.Inspector,
                manager.GetSidebarItems(EditorToolWindowSidebar.Right)[0]);

            manager.ResetSidebarOrder();
            Assert.Equal(EditorToolWindowSection.Top, manager.GetSidebarSection(EditorToolWindowId.Hierarchy));
            Assert.Equal(EditorToolWindowSection.Top, manager.GetSidebarSection(EditorToolWindowId.Settings));
            Assert.Equal(EditorToolWindowSection.Bottom, manager.GetSidebarSection(EditorToolWindowId.Console));
            Assert.Equal(EditorToolWindowSection.Bottom, manager.GetSidebarSection(EditorToolWindowId.Game));
        }

        /// <summary>
        ///     Relative sidebar moves place buttons before or after a target in the same or opposite sidebar.
        /// </summary>
        [Fact]
        public void EditorToolWindowManager_MovesSidebarButtonsRelativeToTarget()
        {
            EditorToolWindowManager manager = new EditorToolWindowManager();

            manager.MoveToolWindowRelative(EditorToolWindowId.Hierarchy, EditorToolWindowSidebar.Left, EditorToolWindowId.VideoPlayer, true);
            IReadOnlyList<EditorToolWindowId> left = manager.GetSidebarItems(EditorToolWindowSidebar.Left);
            Assert.Equal(EditorToolWindowId.VideoPlayer, left[5]);
            Assert.Equal(EditorToolWindowId.Hierarchy, left[6]);

            manager.MoveToolWindowRelative(EditorToolWindowId.Export, EditorToolWindowSidebar.Left, EditorToolWindowId.Project, false);
            left = manager.GetSidebarItems(EditorToolWindowSidebar.Left);
            Assert.Equal(EditorToolWindowId.Export, left[0]);

            manager.MoveToolWindowRelative(EditorToolWindowId.Project, EditorToolWindowSidebar.Left, EditorToolWindowId.Project, true);
            left = manager.GetSidebarItems(EditorToolWindowSidebar.Left);
            Assert.Equal(EditorToolWindowId.Export, left[0]);
            Assert.Equal(EditorToolWindowId.Project, left[1]);

            manager.MoveToolWindowRelative(EditorToolWindowId.Metrics, EditorToolWindowSidebar.Left, EditorToolWindowId.Project, true);
            left = manager.GetSidebarItems(EditorToolWindowSidebar.Left);
            Assert.Equal(EditorToolWindowId.Metrics, left[2]);

            manager.MoveToolWindowRelative(EditorToolWindowId.AudioPlayer, EditorToolWindowSidebar.Left, (EditorToolWindowId) 999, false);
            left = manager.GetSidebarItems(EditorToolWindowSidebar.Left);
            Assert.Equal(EditorToolWindowId.AudioPlayer, left[left.Count - 1]);
        }

        /// <summary>
        ///     Resetting the layout restores sidebar order and side assignments.
        /// </summary>
        [Fact]
        public void EditorToolWindowManager_ResetLayoutRestoresSidebarOrder()
        {
            EditorToolWindowManager manager = new EditorToolWindowManager();
            manager.MoveToolWindow(EditorToolWindowId.Scene, EditorToolWindowSidebar.Left, 0);
            manager.Toggle(EditorToolWindowId.NodeGraph);
            Assert.False(manager.IsVisible(EditorToolWindowId.NodeGraph));
            manager.Toggle(EditorToolWindowId.NodeGraph);
            Assert.True(manager.IsVisible(EditorToolWindowId.NodeGraph));

            manager.ResetSidebarOrder();
            Assert.Equal(EditorToolWindowId.Hierarchy, manager.GetSidebarItems(EditorToolWindowSidebar.Left)[0]);
            Assert.Equal(EditorToolWindowSidebar.Right, manager.GetSidebar(EditorToolWindowId.Scene));

            manager.MoveToolWindow(EditorToolWindowId.Hierarchy, EditorToolWindowSidebar.Right, 0);
            manager.RequestResetLayout();
            Assert.True(manager.ConsumeResetLayoutRequest());
            Assert.Equal(EditorToolWindowId.Hierarchy, manager.GetSidebarItems(EditorToolWindowSidebar.Left)[0]);
            Assert.Equal(EditorToolWindowSidebar.Left, manager.GetSidebar(EditorToolWindowId.Hierarchy));
        }

        /// <summary>
        ///     Every tool window maps to its icon and localized tooltip key, with safe fallbacks.
        /// </summary>
        [Fact]
        public void EditorToolWindowManager_MapsSidebarIconsAndTooltipKeys()
        {
            foreach (EditorToolWindowId id in Enum.GetValues(typeof(EditorToolWindowId)))
            {
                Assert.False(string.IsNullOrEmpty(Engine.GetSidebarIcon(id)));
                Assert.False(string.IsNullOrEmpty(Engine.GetSidebarTooltipKey(id)));
            }

            EditorToolWindowId invalid = (EditorToolWindowId) 999;
            Assert.Equal(FontAwesome5.InfoCircle, Engine.GetSidebarIcon(invalid));
            Assert.Equal("Inspector (Shift+click to hide)", Engine.GetSidebarTooltipKey(invalid));
        }

        /// <summary>
        ///     Tool window visibility must toggle, show and reset deterministically.
        /// </summary>
        [Fact]
        public void EditorToolWindowManager_TogglesVisibilityAndResetsLayout()
        {
            EditorToolWindowManager manager = new EditorToolWindowManager();

            Assert.True(manager.IsVisible(EditorToolWindowId.Inspector));
            manager.Hide(EditorToolWindowId.Inspector);
            Assert.False(manager.IsVisible(EditorToolWindowId.Inspector));
            manager.Toggle(EditorToolWindowId.Inspector);
            Assert.True(manager.IsVisible(EditorToolWindowId.Inspector));

            manager.Hide(EditorToolWindowId.Console);
            manager.Hide(EditorToolWindowId.Project);
            manager.ShowAll();
            Assert.True(manager.IsVisible(EditorToolWindowId.Console));
            Assert.True(manager.IsVisible(EditorToolWindowId.Project));

            manager.Hide(EditorToolWindowId.Assets);
            manager.RequestResetLayout();
            Assert.True(manager.ConsumeResetLayoutRequest());
            Assert.True(manager.IsVisible(EditorToolWindowId.Assets));
            Assert.False(manager.ConsumeResetLayoutRequest());
        }

        /// <summary>
        ///     Preparing a hidden tool window must skip rendering; showing it must restore and focus within an ImGui frame.
        /// </summary>
        [NativeImGuiFact]
        public void EditorToolWindowManager_PrepareRender_AppliesDockAndFocus()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            EditorToolWindowManager manager = new EditorToolWindowManager();
            manager.RegisterWindow(EditorToolWindowId.Console, ConsoleWindow.NameWindow);
            manager.RegisterDock(EditorToolWindowId.Console, 7);

            manager.Hide(EditorToolWindowId.Console);
            ImDrawData drawData = session.RenderWindow(() =>
            {
                Assert.False(manager.PrepareRender(EditorToolWindowId.Console));
                manager.ShowAndFocus(EditorToolWindowId.Console);
                Assert.True(manager.PrepareRender(EditorToolWindowId.Console));
            });

            Assert.True(manager.IsVisible(EditorToolWindowId.Console));
            Assert.True(drawData.TotalVtxCount >= 0);
        }

        /// <summary>
        ///     Starting play or resetting the scene must show and focus the Game window; Reset
        ///     stops play mode and leaves the editor ready for a fresh Play.
        /// </summary>
        [Fact]
        public void SpaceWork_PlayAndFocusGame_ShowsGameWindowOnStartAndReset()
        {
            SpaceWork spaceWork = new SpaceWork();
            spaceWork.ToolWindows.Hide(EditorToolWindowId.Game);
            Assert.False(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Game));

            spaceWork.PlayAndFocusGame();

            Assert.True(spaceWork.Editor.IsPlaying);
            Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Game));

            spaceWork.Editor.Tick(0.1f);
            Assert.True(spaceWork.Editor.RuntimeTime > 0f);
            spaceWork.ToolWindows.Hide(EditorToolWindowId.Game);

            spaceWork.ResetPlayAndFocusGame();

            Assert.False(spaceWork.Editor.IsPlaying);
            Assert.False(spaceWork.Editor.IsPaused);
            Assert.Equal(0f, spaceWork.Editor.RuntimeTime);
            Assert.Null(spaceWork.Editor.RuntimeScene);
            Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Game));

            spaceWork.PlayAndFocusGame();
            Assert.True(spaceWork.Editor.IsPlaying);
            Assert.Equal(0f, spaceWork.Editor.RuntimeTime);
            spaceWork.Editor.Stop();
        }

        /// <summary>
        /// Tests that asset preview windows are dedicated tool windows
        /// </summary>
        [Fact]
        public void AssetPreviewWindows_AreDedicatedToolWindows()
        {
            Assert.Contains("Preview", PreviewWindow.WindowName);
            Assert.Contains("Video Player", VideoPlayerWindow.WindowName);
            Assert.Contains("Audio Player", AudioPlayerWindow.WindowName);

            EditorToolWindowManager manager = new EditorToolWindowManager();
            Assert.True(manager.IsVisible(EditorToolWindowId.Preview));
            Assert.True(manager.IsVisible(EditorToolWindowId.VideoPlayer));
            manager.Hide(EditorToolWindowId.Preview);
            manager.ShowAndFocus(EditorToolWindowId.VideoPlayer);
            Assert.False(manager.IsVisible(EditorToolWindowId.Preview));
            Assert.True(manager.IsVisible(EditorToolWindowId.VideoPlayer));
        }

        /// <summary>
        ///     The dedicated preview and video windows render their placeholders inside a framed ImGui context.
        /// </summary>
        [NativeImGuiFact]
        public void PreviewAndVideoPlayerWindows_Render_WithFramedContext()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            PreviewWindow previewWindow = new PreviewWindow(spaceWork);
            ImDrawData previewData = session.RenderWindow(previewWindow.Render);
            Assert.True(previewData.Valid != 0);
            Assert.True(previewData.TotalVtxCount > 0);

            VideoPlayerWindow videoWindow = new VideoPlayerWindow(spaceWork);
            ImDrawData videoData = session.RenderWindow(videoWindow.Render);
            Assert.True(videoData.Valid != 0);
            Assert.True(videoData.TotalVtxCount > 0);
        }

        /// <summary>
        ///     Preview textures must map the image top row to the top vertex (v=0) so macOS and
        ///     other OpenGL hosts do not render images or video frames upside down.
        /// </summary>
        [NativeImGuiFact]
        public void PreviewTexture_UsesUprightUvs()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            Vector2F pMin = default;
            Vector2F pMax = default;
            ImDrawData drawData = session.RenderWindow(() =>
            {
                ImGui.Begin("PreviewUvTest");
                Vector2F origin = ImGui.GetWindowPos();
                pMin = new Vector2F(origin.X + 20f, origin.Y + 50f);
                pMax = new Vector2F(pMin.X + 120f, pMin.Y + 80f);
                AssetPreviewView.DrawPreviewTexture(ImGui.GetWindowDrawList(), new IntPtr(12345), pMin, pMax);
                ImGui.Dummy(new Vector2F(200f, 160f));
                ImGui.End();
            });

            bool foundTopLeft = false;
            bool foundBottomRight = false;
            for (int listIndex = 0; listIndex < drawData.CmdListsCount; listIndex++)
            {
                ImDrawListPtr list = drawData.CmdListsRange[listIndex];
                ImVectorG<ImDrawVert> vertices = list.VtxBuffer;
                for (int i = 0; i < vertices.Size; i++)
                {
                    ImDrawVert vertex = vertices[i];
                    if (MathF.Abs(vertex.Pos.X - pMin.X) < 0.01f && MathF.Abs(vertex.Pos.Y - pMin.Y) < 0.01f)
                    {
                        Assert.Equal(0f, vertex.Uv.X, 3);
                        Assert.Equal(0f, vertex.Uv.Y, 3);
                        foundTopLeft = true;
                    }
                    else if (MathF.Abs(vertex.Pos.X - pMax.X) < 0.01f && MathF.Abs(vertex.Pos.Y - pMax.Y) < 0.01f)
                    {
                        Assert.Equal(1f, vertex.Uv.X, 3);
                        Assert.Equal(1f, vertex.Uv.Y, 3);
                        foundBottomRight = true;
                    }
                }
            }

            Assert.True(foundTopLeft);
            Assert.True(foundBottomRight);
        }

        /// <summary>
        ///     Git branch resolution must read .git/HEAD, support detached commits and fall back safely.
        /// </summary>
        [Fact]
        public void EditorProjectInfo_ResolvesGitBranchAndFallsBack()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-branch-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(root, ".git"));
                File.WriteAllText(Path.Combine(root, ".git", "HEAD"), "ref: refs/heads/feature/ui\n");
                Assert.Equal("feature/ui", EditorProjectInfo.ResolveGitBranch(root));

                File.WriteAllText(Path.Combine(root, ".git", "HEAD"), "abcdef1234567890\n");
                Assert.Equal("abcdef1", EditorProjectInfo.ResolveGitBranch(root));

                string emptyRoot = Path.Combine(Path.GetTempPath(), "alis-nogit-" + Guid.NewGuid().ToString("N"));
                try
                {
                    Directory.CreateDirectory(emptyRoot);
                    Assert.Equal("No Git", EditorProjectInfo.ResolveGitBranch(emptyRoot));
                }
                finally
                {
                    if (Directory.Exists(emptyRoot))
                    {
                        Directory.Delete(emptyRoot, true);
                    }
                }

                Assert.Equal("No Git", EditorProjectInfo.ResolveGitBranch(string.Empty));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        ///     Console metrics, filtering and built-in editor commands must operate on the real editor state.
        /// </summary>
        [NativeImGuiFact]
        public void ConsoleWindow_MetricsFiltersAndCommands_Work()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            TextWriter originalOut = Console.Out;
            ConsoleWindow window = new ConsoleWindow(spaceWork);
            try
            {
                Console.WriteLine("Info: started");
                Console.WriteLine("Warning: caution");
                Console.WriteLine("Error: failed");
                Console.WriteLine("Exception: thrown");
                Console.WriteLine("plain line");

                ConsoleMetrics metrics = window.Metrics;
                Assert.Equal(5, metrics.Total);
                Assert.Equal(2, metrics.Errors);
                Assert.Equal(1, metrics.Warnings);
                Assert.Equal(1, metrics.Info);

                window.SetFilter(ConsoleFilter.Errors);
                Assert.Equal(ConsoleFilter.Errors, window.Filter);

                int objectCount = spaceWork.Editor.Scene.Objects.Count;
                window.ExecuteCommand("spawn circle");
                Assert.Equal(objectCount + 1, spaceWork.Editor.Scene.Objects.Count);
                window.ExecuteCommand("help");
                window.ExecuteCommand("unknown-command");
                Assert.True(window.Metrics.Total >= 7);

                window.ExecuteCommand("clear");
                Assert.Equal(0, window.Metrics.Total);

                ImDrawData drawData = session.RenderWindow(window.Render);
                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);
            }
            finally
            {
                window.Dispose();
                Console.SetOut(originalOut);
            }
        }

        /// <summary>
        ///     Saved scene deletion must remove stored scene files and report missing scenes.
        /// </summary>
        [NativeImGuiFact]
        public void EditorIcons_MapsAssetTypesAndMediaControls()
        {
            Assert.Equal(EditorIconKind.Folder, EditorIcons.ForPath("Assets/Sprites", true));
            Assert.Equal(EditorIconKind.SpriteSheet, EditorIcons.ForPath("Sprites/Engine_hero_sheet.png"));
            Assert.Equal(EditorIconKind.Photo, EditorIcons.ForPath("Photos/Engine_photo.jpg"));
            Assert.Equal(EditorIconKind.Audio, EditorIcons.ForPath("Audio/Engine_jump.wav"));
            Assert.Equal(EditorIconKind.Video, EditorIcons.ForPath("Video/Engine_trailer.mp4"));
            Assert.Equal(EditorIconKind.Code, EditorIcons.ForPath("Scripts/Player.cs"));
            Assert.Equal(EditorIconKind.Config, EditorIcons.ForPath("Config/engine.ini"));
            Assert.Equal(EditorIconKind.Font, EditorIcons.ForPath("Fonts/Mono.ttf"));
            Assert.True(EditorIcons.IsImagePath("photo.jpeg"));
            Assert.True(EditorIcons.IsAudioPath("music.ogg"));
            Assert.True(EditorIcons.IsVideoPath("clip.webm"));

            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImDrawData drawData = session.RenderWindow(() =>
            {
                ImGui.Begin("IconSuite");
                foreach (EditorIconKind kind in Enum.GetValues(typeof(EditorIconKind)))
                {
                    EditorIcons.Draw(ImGui.GetWindowDrawList(), kind, new Vector2F(0f, 0f), new Vector2F(24f, 24f));
                }

                bool clicked = EditorIcons.Button("iconSuiteButton", EditorIconKind.Play, "Play");
                Assert.False(clicked);
                ImGui.End();
            });

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 200);
        }

        /// <summary>
        ///     Concave folder polygons triangulate without overlapping fills or covering the notch
        ///     area outside the folder shoulder.
        /// </summary>
        [Fact]
        public void EditorIcons_TriangulatesConcaveFolderPolygonCleanly()
        {
            Vector2F[] closedFolder =
            {
                new Vector2F(2.5f, 6f), new Vector2F(2.5f, 19f), new Vector2F(21.5f, 19f),
                new Vector2F(21.5f, 8.5f), new Vector2F(11.5f, 8.5f), new Vector2F(9.5f, 6f)
            };
            int[] triangles = EditorIcons.TriangulatePolygon(closedFolder, out int triangleCount);
            Assert.Equal(4, triangleCount);

            float polygonArea = 0f;
            for (int i = 0; i < closedFolder.Length; i++)
            {
                Vector2F a = closedFolder[i];
                Vector2F b = closedFolder[(i + 1) % closedFolder.Length];
                polygonArea += (a.X * b.Y) - (b.X * a.Y);
            }

            polygonArea = MathF.Abs(polygonArea) * 0.5f;
            float triangleArea = 0f;
            Vector2F outsideNotch = new Vector2F(15f, 8.3f);
            for (int i = 0; i < triangleCount; i++)
            {
                Vector2F a = closedFolder[triangles[i * 3]];
                Vector2F b = closedFolder[triangles[(i * 3) + 1]];
                Vector2F c = closedFolder[triangles[(i * 3) + 2]];
                triangleArea += MathF.Abs(((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X))) * 0.5f;
                Assert.False(PointInTriangle(outsideNotch, a, b, c));
            }

            Assert.Equal(polygonArea, triangleArea, 3);
        }

        /// <summary>
        /// Points the in triangle using the specified point
        /// </summary>
        /// <param name="point">The point</param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="c">The </param>
        /// <returns>The bool</returns>
        private static bool PointInTriangle(Vector2F point, Vector2F a, Vector2F b, Vector2F c)
        {
            float d1 = ((point.X - b.X) * (a.Y - b.Y)) - ((a.X - b.X) * (point.Y - b.Y));
            float d2 = ((point.X - c.X) * (b.Y - c.Y)) - ((b.X - c.X) * (point.Y - c.Y));
            float d3 = ((point.X - a.X) * (c.Y - a.Y)) - ((c.X - a.X) * (point.Y - a.Y));
            bool hasNegative = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPositive = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNegative && hasPositive);
        }

        /// <summary>
        /// Tests that asset preview controller parses wav metadata
        /// </summary>
        [Fact]
        public void AssetPreviewController_ParsesWavMetadata()
        {
            byte[] wav = new byte[44 + 8820];
            wav[0] = (byte) 'R';
            wav[1] = (byte) 'I';
            wav[2] = (byte) 'F';
            wav[3] = (byte) 'F';
            wav[8] = (byte) 'W';
            wav[9] = (byte) 'A';
            wav[10] = (byte) 'V';
            wav[11] = (byte) 'E';
            wav[12] = (byte) 'f';
            wav[13] = (byte) 'm';
            wav[14] = (byte) 't';
            wav[15] = (byte) ' ';
            BitConverter.GetBytes(16).CopyTo(wav, 16);
            BitConverter.GetBytes((short) 1).CopyTo(wav, 20);
            BitConverter.GetBytes((short) 1).CopyTo(wav, 22);
            BitConverter.GetBytes(44100).CopyTo(wav, 24);
            BitConverter.GetBytes(44100 * 2).CopyTo(wav, 28);
            BitConverter.GetBytes((short) 2).CopyTo(wav, 32);
            BitConverter.GetBytes((short) 16).CopyTo(wav, 34);
            wav[36] = (byte) 'd';
            wav[37] = (byte) 'a';
            wav[38] = (byte) 't';
            wav[39] = (byte) 'a';
            BitConverter.GetBytes(8820).CopyTo(wav, 40);

            Assert.True(AssetPreviewController.TryParseWavMetadata(wav, out double duration, out string format));
            Assert.Equal(0.1, duration, 3);
            Assert.Contains("44100", format);
            Assert.Contains("16 bit", format);
            Assert.False(AssetPreviewController.TryParseWavMetadata(new byte[4], out _, out _));
        }

        /// <summary>
        /// Tests that scene storage delete removes saved scene
        /// </summary>
        [Fact]
        public void SceneStorage_Delete_RemovesSavedScene()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-scene-delete-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.True(SceneStorage.Save(root, "Delete Me", "{}", out _));
                Assert.Contains("Delete Me", SceneStorage.ListScenes(root));
                Assert.True(SceneStorage.Delete(root, "Delete Me"));
                Assert.DoesNotContain("Delete Me", SceneStorage.ListScenes(root));
                Assert.False(SceneStorage.Delete(root, "Delete Me"));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }
    }
}
