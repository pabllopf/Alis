using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Alis.App.Engine.Core;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Windows;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Verifies that the Assets browser search scans every project asset folder, lists full
    ///     paths, and navigates to the folder and selected file on click.
    /// </summary>
    public class AssetsWindowSearchTests
    {
        /// <summary>Recursive search finds nested assets and folders from any current folder.</summary>
        [Fact]
        public void Search_FindsAssetsInAllFoldersFromAnyCurrentFolder()
        {
            string root = CreateTempProject();
            try
            {
                SpaceWork spaceWork = new SpaceWork();
                spaceWork.Project = new Project("Search Project", root, "Local", "now", EngineCli.Version);
                AssetsWindow window = new AssetsWindow(spaceWork);
                window.currentPath = Path.DirectorySeparatorChar + "Assets" + Path.DirectorySeparatorChar + "Sprites";

                List<string> coinResults = window.GetSearchResultPathsForTests("Engine coin", root);
                Assert.Contains("Audio/Engine_coin.wav", coinResults);

                List<string> deepResults = window.GetSearchResultPathsForTests("DeepAsset", root);
                Assert.Contains("Data/Nested/DeepAsset.txt", deepResults);

                List<string> folderResults = window.GetSearchResultPathsForTests("Nested", root);
                Assert.Contains("Data/Nested", folderResults);

                List<string> nestedResults = window.GetSearchResultPathsForTests("Nested DeepAsset", root);
                Assert.Contains("Data/Nested/DeepAsset.txt", nestedResults);

                Assert.Empty(window.GetSearchResultPathsForTests("does-not-exist-anywhere", root));
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>Clicking a file result navigates to its folder and selects the file.</summary>
        [Fact]
        public void SearchResultClick_NavigatesToFolderAndSelectsFile()
        {
            string root = CreateTempProject();
            try
            {
                SpaceWork spaceWork = new SpaceWork();
                spaceWork.Project = new Project("Search Project", root, "Local", "now", EngineCli.Version);
                AssetsWindow window = new AssetsWindow(spaceWork);
                window.currentPath = Path.DirectorySeparatorChar + "Assets";

                Assert.True(window.ActivateSearchResultForTests("DeepAsset", root, "Data/Nested/DeepAsset.txt"));
                Assert.Equal("Data/Nested", window.CurrentRelativeFolder);
                Assert.Equal("Data/Nested/DeepAsset.txt", window.SelectedAssetRelativePath);
                Assert.Equal(string.Empty, window.searchText);

                Assert.True(window.ActivateSearchResultForTests("Nested", root, "Data/Nested"));
                Assert.Equal("Data/Nested", window.CurrentRelativeFolder);
                Assert.Equal(string.Empty, window.SelectedAssetRelativePath);
                Assert.Equal(string.Empty, window.searchText);
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>Search results render in the Assets window with their path and navigation hint.</summary>
        [NativeImGuiFact]
        public void SearchResults_RenderInAssetsWindow()
        {
            string root = CreateTempProject();
            try
            {
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Search Project", root, "Local", "now", EngineCli.Version);
                AssetsWindow window = new AssetsWindow(spaceWork);
                window.searchText = "Engine";

                ImDrawData drawData = session.RenderWindow(window.Render);
                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Creates the temp project
        /// </summary>
        /// <returns>The root</returns>
        private static string CreateTempProject()
        {
            string root = Path.Combine(Path.GetTempPath(), "AlisAssetsSearchTests", Guid.NewGuid().ToString("N"));
            Write(root, "Assets/Audio/Engine_coin.wav", new byte[] {1, 2, 3});
            Write(root, "Assets/Sprites/Hero.png", new byte[] {1, 2, 3});
            Write(root, "Assets/Data/Nested/DeepAsset.txt", Encoding.UTF8.GetBytes("deep"));
            Write(root, "Assets/Data/Nested/ignored.meta", Encoding.UTF8.GetBytes("{}"));
            return root;
        }

        /// <summary>
        /// Writes the project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="relativePath">The relative path</param>
        /// <param name="bytes">The bytes</param>
        private static void Write(string projectRoot, string relativePath, byte[] bytes)
        {
            string full = Path.Combine(projectRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
            string directory = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(full, bytes);
        }

        /// <summary>
        /// Deletes the temp project using the specified root
        /// </summary>
        /// <param name="root">The root</param>
        private static void DeleteTempProject(string root)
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
    }
}
