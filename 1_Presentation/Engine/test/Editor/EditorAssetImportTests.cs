using System;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Coverage for the editor asset import integration: automatic desktop project import,
    ///     metadata caching, settings preservation, generated-output exclusion and Assets window
    ///     status/metadata surfacing.
    /// </summary>
    public class EditorAssetImportTests
    {
        /// <summary>
        ///     ImportAll imports supported assets once, skips unsupported files and generated
        ///     outputs, reports cached imports, and preserves existing per-asset import settings.
        /// </summary>
        [Fact]
        public void ImportAll_ImportsCachesSkipsAndPreservesExistingSettings()
        {
            string root = CreateTempProject();
            try
            {
                string sprites = Path.Combine(root, "Assets", "Sprites");
                Directory.CreateDirectory(sprites);
                string hero = Path.Combine(sprites, "hero.bmp");
                WriteBmp(hero, 2, 2);
                File.WriteAllText(Path.Combine(root, "Assets", "notes.txt"), "hello");
                File.WriteAllText(Path.Combine(root, "Assets", "Script.cs"), "class Generated {}");
                Directory.CreateDirectory(Path.Combine(root, "Assets", "Generated"));
                File.WriteAllText(Path.Combine(root, "Assets", "Generated", "derived.json"), "{}");
                File.WriteAllText(Path.Combine(root, "Assets", "ignore.meta"), "{}");

                // Pre-seed metadata with custom sprite slicing settings; the editor scan must keep them.
                AssetImportPipeline pipeline = new AssetImportPipeline(root);
                AssetImportSettings custom = new AssetImportSettings();
                custom.SetInt("frameWidth", 1);
                custom.SetInt("frameHeight", 1);
                AssetImportRecord seeded = pipeline.ImportFile("Assets/Sprites/hero.bmp", custom);
                Assert.Equal(AssetImportStatus.Imported, seeded.Status);

                EditorAssetImportService service = new EditorAssetImportService(root);
                EditorAssetImportResult first = service.ImportAll();
                Assert.True(first.Available);
                Assert.True(first.Success, first.Message);
                Assert.Equal(1, first.ImportedCount); // notes.txt
                Assert.Equal(1, first.UpToDateCount); // hero.bmp preserved
                Assert.Equal(1, first.UnsupportedCount); // Script.cs
                Assert.Equal(0, first.FailedCount);
                Assert.True(File.Exists(Path.Combine(root, "Assets", "notes.txt.meta")));
                Assert.False(File.Exists(Path.Combine(root, "Assets", "Script.cs.meta")));
                Assert.False(File.Exists(Path.Combine(root, "Assets", "Generated", "derived.json.meta")));
                Assert.Contains("\\\"framewidth\\\":\\\"1\\\"",
                    File.ReadAllText(Path.Combine(root, "Assets", "Sprites", "hero.bmp.meta")));

                EditorAssetImportResult second = service.ImportAll();
                Assert.Equal(0, second.ImportedCount);
                Assert.Equal(2, second.UpToDateCount);
                Assert.Equal(1, second.UnsupportedCount);

                File.WriteAllText(Path.Combine(root, "Assets", "notes.txt"), "changed");
                EditorAssetImportResult changed = service.ImportAll();
                Assert.Equal(1, changed.ImportedCount);
                Assert.Equal(1, changed.UpToDateCount);
                Assert.True(changed.HasChanges);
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
        ///     The Assets window auto-imports once per project root, exposes metadata in its footer
        ///     path and responds to explicit reimport without per-frame import work.
        /// </summary>
        [NativeImGuiFact]
        public void AssetsWindow_AutoImportsOnceAndReimportReportsResults()
        {
            string root = CreateTempProject();
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "Assets"));
                WriteBmp(Path.Combine(root, "Assets", "dot.bmp"), 2, 2);
                File.WriteAllText(Path.Combine(root, "Assets", "note.txt"), "hello");
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Import UI", root, "Local", "now", "1.0.0");
                AssetsWindow window = new AssetsWindow(spaceWork);

                ImDrawData first = session.RenderWindow(window.Render);
                Assert.True(first.Valid != 0);
                Assert.True(window.LastAssetImport.Available);
                Assert.Equal(2, window.LastAssetImport.ImportedCount);
                Assert.True(File.Exists(Path.Combine(root, "Assets", "dot.bmp.meta")));
                Assert.True(File.Exists(Path.Combine(root, "Assets", "note.txt.meta")));

                ImDrawData second = session.RenderWindow(window.Render);
                Assert.True(second.Valid != 0);
                Assert.Equal(2, window.LastAssetImport.ImportedCount); // no per-frame reimport

                EditorAssetImportResult reimport = window.ReimportAssets();
                Assert.Equal(0, reimport.ImportedCount);
                Assert.Equal(2, reimport.UpToDateCount);
                ImDrawData third = session.RenderWindow(window.Render);
                Assert.True(third.Valid != 0);
                Assert.Contains("up to date", spaceWork.Editor.StatusMessage, StringComparison.OrdinalIgnoreCase);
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
        /// Creates the temp project
        /// </summary>
        /// <returns>The root</returns>
        private static string CreateTempProject()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis_editor_import_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        /// <summary>
        /// Writes the bmp using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        private static void WriteBmp(string path, int width, int height)
        {
            int rowSize = (width * 3 + 3) & ~3;
            int pixelBytes = rowSize * height;
            using MemoryStream stream = new MemoryStream();
            using BinaryWriter writer = new BinaryWriter(stream);
            writer.Write((byte)'B');
            writer.Write((byte)'M');
            writer.Write(54 + pixelBytes);
            writer.Write(0);
            writer.Write(54);
            writer.Write(40);
            writer.Write(width);
            writer.Write(height);
            writer.Write((short)1);
            writer.Write((short)24);
            writer.Write(0);
            writer.Write(pixelBytes);
            writer.Write(2835);
            writer.Write(2835);
            writer.Write(0);
            writer.Write(0);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    writer.Write((byte)0);
                    writer.Write((byte)0);
                    writer.Write((byte)255);
                }

                for (int pad = width * 3; pad < rowSize; pad++)
                {
                    writer.Write((byte)0);
                }
            }

            File.WriteAllBytes(path, stream.ToArray());
        }
    }
}
