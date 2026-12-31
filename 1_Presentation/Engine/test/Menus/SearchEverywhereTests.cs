using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Windows;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Menus
{
    /// <summary>
    ///     Covers enriched Search Everywhere results, safe media/binary previews and double-click
    ///     activation across Assets, Script Editor, Scene, Hierarchy, Inspector and media players.
    /// </summary>
    public class SearchEverywhereTests
    {
        /// <summary>Asset results reveal, select and play in the proper editor windows.</summary>
        [Fact]
        public void AssetResults_RevealInAssetsAndOpenMediaEditors()
        {
            string root = CreateTempRoot();
            try
            {
                string project = Path.Combine(root, "Project");
                WriteAsset(project, "Assets/Audio/Engine_coin.wav", CreateMinimalWav());
                WriteAsset(project, "Assets/Sprites/Hero.png", Convert.FromBase64String(
                    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAusB9Wl2nWQAAAAASUVORK5CYII="));
                WriteAsset(project, "Assets/Cinematics/Intro.mp4", new byte[] {0, 0, 0, 24, 102, 116, 121, 112});
                WriteAsset(project, "Assets/Data/OnlyAsset.txt", Encoding.UTF8.GetBytes("asset only"));
                WriteText(project, "RootOnly.txt", "root only");

                SpaceWork spaceWork = new SpaceWork();
                spaceWork.Project = new Project("Search Project", project, "Local", "now", EngineCli.Version);
                TopMenuAction.SetSpaceWork(spaceWork);
                spaceWork.ToolWindows.Hide(EditorToolWindowId.Assets);
                spaceWork.ToolWindows.Hide(EditorToolWindowId.AudioPlayer);
                spaceWork.ToolWindows.Hide(EditorToolWindowId.VideoPlayer);
                spaceWork.ToolWindows.Hide(EditorToolWindowId.Preview);

                SearchEverywherePopup.Open();
                SearchEverywherePopup.SetQueryForTests("Engine_coin.wav", 6);
                SearchEverywherePopup.PrepareForTests(spaceWork);
                Assert.Contains("Engine_coin.wav", SearchEverywherePopup.ResultTitlesForTests());
                Assert.Contains("Audio", SearchEverywherePopup.ResultBadgesForTests());
                Assert.True(SearchEverywherePopup.ActivateResultForTests(spaceWork, "Engine_coin.wav", 6,
                    "Engine_coin.wav"));
                Assert.Equal("Audio/Engine_coin.wav", spaceWork.AssetsWindow.SelectedAssetRelativePath);
                Assert.Equal("Audio", spaceWork.AssetsWindow.CurrentRelativeFolder);
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Assets));
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.AudioPlayer));
                Assert.Equal(AssetPreviewKind.Audio, spaceWork.AssetPreview.Kind);
                Assert.Contains("Playing audio", spaceWork.Editor.StatusMessage);

                SearchEverywherePopup.Open();
                Assert.True(SearchEverywherePopup.ActivateResultForTests(spaceWork, "Hero.png", 6, "Hero.png"));
                Assert.Equal("Sprites/Hero.png", spaceWork.AssetsWindow.SelectedAssetRelativePath);
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Preview));
                Assert.Equal(AssetPreviewKind.Image, spaceWork.AssetPreview.Kind);

                SearchEverywherePopup.Open();
                Assert.True(SearchEverywherePopup.ActivateResultForTests(spaceWork, "Intro.mp4", 6, "Intro.mp4"));
                Assert.Equal("Cinematics/Intro.mp4", spaceWork.AssetsWindow.SelectedAssetRelativePath);
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Assets));
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.VideoPlayer));

                SearchEverywherePopup.Open();
                SearchEverywherePopup.SetQueryForTests("Only", 6);
                SearchEverywherePopup.PrepareForTests(spaceWork);
                IReadOnlyList<string> assets = SearchEverywherePopup.ResultTitlesForTests();
                Assert.Contains("OnlyAsset.txt", assets);
                Assert.DoesNotContain("RootOnly.txt", assets);
                SearchEverywherePopup.SetQueryForTests("Only", 2);
                SearchEverywherePopup.PrepareForTests(spaceWork);
                IReadOnlyList<string> files = SearchEverywherePopup.ResultTitlesForTests();
                Assert.Contains("OnlyAsset.txt", files);
                Assert.Contains("RootOnly.txt", files);

                Assert.False(SearchEverywherePopup.IsPreviewTextFile(Path.Combine(project, "Assets/Audio/Engine_coin.wav")));
                Assert.False(SearchEverywherePopup.IsPreviewTextFile(Path.Combine(project, "Assets/Sprites/Hero.png")));
                Assert.True(SearchEverywherePopup.IsPreviewTextFile(Path.Combine(project, "Assets/Data/OnlyAsset.txt")));
                WriteAsset(project, "Assets/Data/Binary.txt", new byte[] {1, 0, 2, 0, 3});
                Assert.False(SearchEverywherePopup.IsPreviewTextFile(Path.Combine(project, "Assets/Data/Binary.txt")));
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
                DeleteTempRoot(root);
            }
        }

        /// <summary>Script and class results open in Script Editor and jump to the matching line.</summary>
        [Fact]
        public void ScriptAndClassResults_OpenScriptEditorAtLine()
        {
            string root = CreateTempRoot();
            try
            {
                string project = Path.Combine(root, "Project");
                string scriptText = "using System;\npublic class Player : SceneScriptBehaviour\n{\n    public int Speed = 10;\n}\n";
                WriteAsset(project, "Assets/Scripts/Player.cs", Encoding.UTF8.GetBytes(scriptText));

                SpaceWork spaceWork = new SpaceWork();
                spaceWork.Project = new Project("Script Project", project, "Local", "now", EngineCli.Version);
                TopMenuAction.SetSpaceWork(spaceWork);
                spaceWork.ToolWindows.Hide(EditorToolWindowId.ScriptEditor);

                SearchEverywherePopup.Open();
                SearchEverywherePopup.SetQueryForTests("Player.cs", 2);
                SearchEverywherePopup.PrepareForTests(spaceWork);
                Assert.Contains("Player.cs", SearchEverywherePopup.ResultTitlesForTests());
                Assert.Contains("Script", SearchEverywherePopup.ResultBadgesForTests());
                Assert.True(SearchEverywherePopup.ActivateResultForTests(spaceWork, "Player.cs", 2, "Player.cs"));
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.ScriptEditor));
                Assert.NotNull(spaceWork.ScriptEditorWindow.CurrentDocument);
                Assert.Equal("Assets/Scripts/Player.cs", spaceWork.ScriptEditorWindow.CurrentDocument.RelativePath);
                Assert.Equal("Scripts/Player.cs", spaceWork.AssetsWindow.SelectedAssetRelativePath);
                int openCount = spaceWork.ScriptEditorWindow.OpenDocumentCount;

                SearchEverywherePopup.Open();
                Assert.True(SearchEverywherePopup.ActivateResultForTests(spaceWork, "Player", 0, "Player"));
                Assert.Equal(openCount, spaceWork.ScriptEditorWindow.OpenDocumentCount);
                Assert.Equal("Assets/Scripts/Player.cs", spaceWork.ScriptEditorWindow.CurrentDocument.RelativePath);
                Assert.Equal(2, spaceWork.ScriptEditorWindow.CurrentDocument.CursorLine);

                SearchEverywherePopup.Open();
                SearchEverywherePopup.SetQueryForTests("Speed", 5);
                SearchEverywherePopup.PrepareForTests(spaceWork);
                Assert.Contains("public int Speed = 10;", SearchEverywherePopup.ResultTitlesForTests());
                Assert.True(SearchEverywherePopup.ActivateResultForTests(spaceWork, "Speed", 5,
                    "public int Speed = 10;"));
                Assert.Equal(4, spaceWork.ScriptEditorWindow.CurrentDocument.CursorLine);
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
                DeleteTempRoot(root);
            }
        }

        /// <summary>Scene object results select, frame and reveal Scene, Hierarchy and Inspector.</summary>
        [Fact]
        public void SceneObjectResults_RevealSceneHierarchyAndInspector()
        {
            SpaceWork spaceWork = new SpaceWork();
            TestEditorScenes.LoadSampleScene(spaceWork.Editor);
            try
            {
                TopMenuAction.SetSpaceWork(spaceWork);
                SceneObject target = spaceWork.Editor.Scene.Objects[spaceWork.Editor.Scene.Objects.Count - 1];
                spaceWork.ToolWindows.Hide(EditorToolWindowId.Scene);
                spaceWork.ToolWindows.Hide(EditorToolWindowId.Hierarchy);
                spaceWork.ToolWindows.Hide(EditorToolWindowId.Inspector);
                spaceWork.Editor.SelectObject(0);

                SearchEverywherePopup.Open();
                SearchEverywherePopup.SetQueryForTests(target.Name, 3);
                SearchEverywherePopup.PrepareForTests(spaceWork);
                Assert.Contains(target.Name, SearchEverywherePopup.ResultTitlesForTests());
                Assert.Contains("GameObject", SearchEverywherePopup.ResultBadgesForTests());
                Assert.True(SearchEverywherePopup.ActivateResultForTests(spaceWork, target.Name, 3, target.Name));
                Assert.Equal(target.Id, spaceWork.Editor.SelectedObjectId);
                Assert.True(spaceWork.Editor.FrameSelectedRequested);
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Scene));
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Hierarchy));
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Inspector));

                SearchEverywherePopup.Open();
                SearchEverywherePopup.SetQueryForTests(target.Name, 7);
                SearchEverywherePopup.PrepareForTests(spaceWork);
                Assert.Contains(target.Name, SearchEverywherePopup.ResultTitlesForTests());
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
            }
        }

        /// <summary>The new enriched tab layout and media preview render without binary text noise.</summary>
        [NativeImGuiFact]
        public void SearchEverywhere_RichRowsAndMediaPreviewRender()
        {
            string root = CreateTempRoot();
            try
            {
                string project = Path.Combine(root, "Project");
                WriteAsset(project, "Assets/Audio/Engine_coin.wav", CreateMinimalWav());
                WriteAsset(project, "Assets/Sprites/Hero.png", Convert.FromBase64String(
                    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAusB9Wl2nWQAAAAASUVORK5CYII="));
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Search Project", project, "Local", "now", EngineCli.Version);
                TopMenuAction.SetSpaceWork(spaceWork);

                SearchEverywherePopup.Open();
                SearchEverywherePopup.SetQueryForTests("Engine_coin.wav", 6);
                ImDrawData drawData = session.RenderWindow(() =>
                {
                    ImGui.Begin("SearchHost");
                    TopMenuAction.RenderModals();
                    ImGui.End();
                });
                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);

                SearchEverywherePopup.Open();
                SearchEverywherePopup.SetQueryForTests("Hero.png", 6);
                ImDrawData imageData = session.RenderWindow(() =>
                {
                    ImGui.Begin("SearchHost");
                    TopMenuAction.RenderModals();
                    ImGui.End();
                });
                Assert.True(imageData.Valid != 0);
                Assert.True(imageData.TotalVtxCount > 0);
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
                DeleteTempRoot(root);
            }
        }

        /// <summary>
        /// Creates the temp root
        /// </summary>
        /// <returns>The root</returns>
        private static string CreateTempRoot()
        {
            string root = Path.Combine(Path.GetTempPath(), "AlisSearchTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        /// <summary>
        /// Deletes the temp root using the specified root
        /// </summary>
        /// <param name="root">The root</param>
        private static void DeleteTempRoot(string root)
        {
            try
            {
                if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
            catch
            {
                // Best-effort cleanup.
            }
        }

        /// <summary>
        /// Writes the asset using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="relativePath">The relative path</param>
        /// <param name="bytes">The bytes</param>
        private static void WriteAsset(string project, string relativePath, byte[] bytes)
        {
            string full = Path.Combine(project, relativePath.Replace('/', Path.DirectorySeparatorChar));
            string directory = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(full, bytes);
        }

        /// <summary>
        /// Writes the text using the specified project
        /// </summary>
        /// <param name="project">The project</param>
        /// <param name="relativePath">The relative path</param>
        /// <param name="text">The text</param>
        private static void WriteText(string project, string relativePath, string text)
        {
            WriteAsset(project, relativePath, Encoding.UTF8.GetBytes(text));
        }

        /// <summary>
        /// Creates the minimal wav
        /// </summary>
        /// <returns>The byte array</returns>
        private static byte[] CreateMinimalWav()
        {
            const int sampleRate = 8000;
            const int sampleCount = 8;
            using MemoryStream stream = new MemoryStream();
            using BinaryWriter writer = new BinaryWriter(stream, Encoding.ASCII, true);
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + sampleCount);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short) 1);
            writer.Write((short) 1);
            writer.Write(sampleRate);
            writer.Write(sampleRate);
            writer.Write((short) 1);
            writer.Write((short) 8);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(sampleCount);
            for (int i = 0; i < sampleCount; i++)
            {
                writer.Write((byte) 128);
            }

            writer.Flush();
            return stream.ToArray();
        }
    }
}
