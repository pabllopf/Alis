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
    ///     Tests for dragging assets from the Assets window and placing them into the scene.
    /// </summary>
    public class AssetPlacementTests
    {
        /// <summary>
        /// Tests that place asset with sprite sheet creates textured sprite object
        /// </summary>
        [Fact]
        public void PlaceAsset_WithSpriteSheet_CreatesTexturedSpriteObject()
        {
            string engineRoot = FindEngineRoot();
            EditorState editor = new EditorState { SnapEnabled = false };
            int before = editor.Scene.Objects.Count;

            SceneObject placed = editor.PlaceAsset("Sprites\\Engine_hero_sheet.png", new Vector2F(123f, 456f), engineRoot);

            Assert.NotNull(placed);
            Assert.Equal(before + 1, editor.Scene.Objects.Count);
            Assert.Equal(SceneShapeKind.Rectangle, placed.Shape);
            Assert.Equal("Engine_hero_sheet", placed.Name);
            Assert.Equal("Sprites/Engine_hero_sheet.png", placed.TexturePath);
            Assert.Equal(new Vector2F(123f, 456f), placed.Position);
            Assert.Equal(4, placed.SpriteColumns);
            Assert.Equal(1, placed.SpriteRows);
            Assert.Equal(0, placed.SpriteFrame);
            Assert.Equal(32f, placed.Size.X, 3);
            Assert.Equal(32f, placed.Size.Y, 3);
            Assert.Equal(placed.Id, editor.SelectedObjectId);
            Assert.True(placed.HasComponent(SceneComponentKind.Renderer));
            Assert.Contains("Sprites/Engine_hero_sheet.png", editor.StatusMessage);
            Assert.True(editor.CanUndo);
        }

        /// <summary>
        /// Tests that place asset with square sheet detects four by four grid
        /// </summary>
        [Fact]
        public void PlaceAsset_WithSquareSheet_DetectsFourByFourGrid()
        {
            string root = CreateTempProject();
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "Assets", "Sprites"));
                File.WriteAllBytes(Path.Combine(root, "Assets", "Sprites", "hero_sheet.bmp"), CreateBmp24(64, 64));
                EditorState editor = new EditorState { SnapEnabled = false };

                SceneObject placed = editor.PlaceAsset("Sprites/hero_sheet.bmp", new Vector2F(5f, 7f), root);

                Assert.NotNull(placed);
                Assert.Equal(4, placed.SpriteColumns);
                Assert.Equal(4, placed.SpriteRows);
                Assert.Equal(16f, placed.Size.X, 3);
                Assert.Equal(16f, placed.Size.Y, 3);
                Assert.True(placed.HasComponent(SceneComponentKind.Renderer));
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Tests that place asset with audio creates audio clip and source object
        /// </summary>
        [Fact]
        public void PlaceAsset_WithAudio_CreatesAudioClipAndSourceObject()
        {
            EditorState editor = new EditorState { SnapEnabled = false };
            int clipCount = editor.Scene.AudioClips.Count;

            SceneObject placed = editor.PlaceAsset("Audio\\Engine_jump.wav", new Vector2F(40f, 80f));

            Assert.NotNull(placed);
            Assert.Equal(SceneShapeKind.Empty, placed.Shape);
            Assert.Equal("Engine_jump", placed.Name);
            Assert.True(placed.AudioEnabled);
            Assert.True(placed.AudioSpatial);
            Assert.True(placed.AudioPlayOnStart);
            Assert.True(placed.AudioClipId > 0);
            Assert.Equal(clipCount + 1, editor.Scene.AudioClips.Count);
            SceneAudioClip clip = editor.Scene.FindAudioClip(placed.AudioClipId);
            Assert.NotNull(clip);
            Assert.Equal("Engine_jump", clip.Name);
            Assert.Equal("Audio/Engine_jump.wav", clip.Resource);
            Assert.Contains("Audio/Engine_jump.wav", editor.StatusMessage);
            Assert.Equal(placed.Id, editor.SelectedObjectId);
            Assert.True(placed.HasComponent(SceneComponentKind.AudioSource));
        }

        /// <summary>
        /// Tests that place asset with text file creates text object with asset source component
        /// </summary>
        [Fact]
        public void PlaceAsset_WithTextFile_CreatesTextObjectWithAssetSourceComponent()
        {
            string root = CreateTempProject();
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "Assets", "Notes"));
                File.WriteAllText(Path.Combine(root, "Assets", "Notes", "hello.txt"), "Hello from ALIS");
                EditorState editor = new EditorState { SnapEnabled = false };

                SceneObject placed = editor.PlaceAsset("Notes\\hello.txt", new Vector2F(10f, 20f), root);

                Assert.NotNull(placed);
                Assert.Equal(SceneShapeKind.Text, placed.Shape);
                Assert.Equal("hello", placed.Name);
                Assert.Equal("Hello from ALIS", placed.Text);
                Assert.Equal(24f, placed.FontSize, 3);
                Assert.Equal(new Vector2F(10f, 20f), placed.Position);
                Assert.True(placed.HasComponent(SceneComponentKind.Renderer));
                SceneCustomComponent source = placed.FindCustomComponent("Asset Source");
                Assert.NotNull(source);
                Assert.Equal("Notes/hello.txt", source.GetProperty("Path"));
                Assert.Equal("Text", source.GetProperty("Type"));
                Assert.Contains("Notes/hello.txt", editor.StatusMessage);
                Assert.True(editor.CanUndo);
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Tests that place asset with fallbacks and generic media metadata uses fallbacks and guards
        /// </summary>
        [Fact]
        public void PlaceAsset_WithFallbacksAndGenericMediaMetadata_UsesFallbacksAndGuards()
        {
            EditorState editor = new EditorState { SnapEnabled = true };

            SceneObject missingImage = editor.PlaceAsset("./Sprites/missing.png", new Vector2F(0f, 0f), null);
            Assert.NotNull(missingImage);
            Assert.Equal(SceneShapeKind.Rectangle, missingImage.Shape);
            Assert.Equal("Sprites/missing.png", missingImage.TexturePath);
            Assert.Equal(1, missingImage.SpriteColumns);
            Assert.Equal(1, missingImage.SpriteRows);
            Assert.Equal(128f, missingImage.Size.X);

            SceneObject marker = editor.PlaceAsset("Config/Engine_default_config.ini", new Vector2F(33f, 47f));
            Assert.NotNull(marker);
            Assert.Equal(SceneShapeKind.Empty, marker.Shape);
            Assert.Equal(new Vector2F(32f, 48f), marker.Position);
            Assert.Equal("Engine_default_config", marker.Name);
            Assert.Contains("Config/Engine_default_config.ini", editor.StatusMessage);
            SceneCustomComponent configSource = marker.FindCustomComponent("Asset Source");
            Assert.NotNull(configSource);
            Assert.Equal("Config/Engine_default_config.ini", configSource.GetProperty("Path"));
            Assert.Equal("Config", configSource.GetProperty("Type"));

            SceneObject video = editor.PlaceAsset("Video/Engine_trailer.mp4", new Vector2F(0f, 0f));
            Assert.NotNull(video);
            Assert.Equal(SceneShapeKind.Empty, video.Shape);
            SceneCustomComponent videoSource = video.FindCustomComponent("Asset Source");
            Assert.NotNull(videoSource);
            Assert.Equal("Video", videoSource.GetProperty("Type"));

            SceneObject textFallback = editor.PlaceAsset("Notes/readme.txt", new Vector2F(0f, 0f));
            Assert.NotNull(textFallback);
            Assert.Equal(SceneShapeKind.Text, textFallback.Shape);
            Assert.Equal("readme", textFallback.Text);

            Assert.Null(editor.PlaceAsset("   ", new Vector2F(0f, 0f)));
            Assert.Null(editor.PlaceAsset(null, new Vector2F(0f, 0f)));

            string statusBeforePlay = editor.StatusMessage;
            editor.Play();
            try
            {
                Assert.Null(editor.PlaceAsset("Sprites/Engine_hero_sheet.png", new Vector2F(0f, 0f)));
                Assert.NotEqual(statusBeforePlay, editor.StatusMessage);
                Assert.False(string.IsNullOrWhiteSpace(editor.StatusMessage));
            }
            finally
            {
                editor.Stop();
            }
        }

        /// <summary>
        /// Tests that editor icons detect sprite sheet grid handles strips grids and single images
        /// </summary>
        [Fact]
        public void EditorIcons_DetectSpriteSheetGrid_HandlesStripsGridsAndSingleImages()
        {
            EditorIcons.DetectSpriteSheetGrid("Sprites/Engine_hero_sheet.png", 128, 32, out int columns, out int rows);
            Assert.Equal(4, columns);
            Assert.Equal(1, rows);

            EditorIcons.DetectSpriteSheetGrid("Sprites/hero_sheet.png", 64, 64, out columns, out rows);
            Assert.Equal(4, columns);
            Assert.Equal(4, rows);

            EditorIcons.DetectSpriteSheetGrid("Sprites/tileset.png", 32, 96, out columns, out rows);
            Assert.Equal(1, columns);
            Assert.Equal(3, rows);

            EditorIcons.DetectSpriteSheetGrid("Photos/photo.jpg", 384, 384, out columns, out rows);
            Assert.Equal(1, columns);
            Assert.Equal(1, rows);

            EditorIcons.DetectSpriteSheetGrid("Sprites/empty.png", 0, 0, out columns, out rows);
            Assert.Equal(1, columns);
            Assert.Equal(1, rows);
        }

        /// <summary>
        /// Tests that asset drag drop payload round trips and normalizes paths
        /// </summary>
        [Fact]
        public void AssetDragDrop_PayloadRoundTripsAndNormalizesPaths()
        {
            Assert.Equal("Sprites/Hero.png", AssetDragDrop.NormalizePath(" ./Sprites\\Hero.png "));
            Assert.Equal(string.Empty, AssetDragDrop.DecodePayload(null));
            Assert.Equal(string.Empty, AssetDragDrop.DecodePayload(Array.Empty<byte>()));
            Assert.Empty(AssetDragDrop.EncodePayload(string.Empty));

            byte[] payload = AssetDragDrop.EncodePayload("Sprites/Sword_ü.png");
            Assert.NotEmpty(payload);
            Assert.Equal("Sprites/Sword_ü.png", AssetDragDrop.DecodePayload(payload));
        }

        /// <summary>
        /// Assetses the to scene real drag and drop places sprite and audio
        /// </summary>
        [NativeImGuiFact]
        public void AssetsToScene_RealDragAndDrop_PlacesSpriteAndAudio()
        {
            string root = CreateTempProject();
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "Assets", "Sprites"));
                Directory.CreateDirectory(Path.Combine(root, "Assets", "Audio"));
                File.WriteAllBytes(Path.Combine(root, "Assets", "Sprites", "hero.bmp"), CreateBmp24(32, 32));
                File.Copy(Path.Combine(FindEngineRoot(), "Assets", "Audio", "Engine_jump.wav"),
                    Path.Combine(root, "Assets", "Audio", "jump.wav"));

                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Probe", root, "CONNECTED", "now", "1.0.0");
                AssetsWindow assets = new AssetsWindow(spaceWork);
                SceneWindow scene = new SceneWindow(spaceWork);
                ImGuiIoPtr io = ImGui.GetIo();
                Vector2F source = default;

                void Frame()
                {
                    session.BeginFrame();
                    ImGui.SetNextWindowPos(new Vector2F(20f, 20f));
                    ImGui.SetNextWindowSize(new Vector2F(500f, 500f));
                    assets.Render();
                    source = assets.LastAssetTileCenter;
                    ImGui.SetNextWindowPos(new Vector2F(540f, 20f));
                    ImGui.SetNextWindowSize(new Vector2F(600f, 500f));
                    scene.Render();
                    session.RenderFrame();
                }

                Frame();
                Vector2F target = new Vector2F(840f, 300f);

                assets.currentPath = "/Assets/Sprites";
                Frame();
                Frame();
                int beforeSprite = spaceWork.Editor.Scene.Objects.Count;
                Vector2F spriteSource = new Vector2F(source.X, source.Y + 38f);
                DragAsset(session, io, Frame, spriteSource, target, () =>
                    Assert.Equal(beforeSprite, spaceWork.Editor.Scene.Objects.Count));
                Assert.Equal(beforeSprite + 1, spaceWork.Editor.Scene.Objects.Count);
                SceneObject placedSprite = spaceWork.Editor.Scene.Objects[spaceWork.Editor.Scene.Objects.Count - 1];
                Assert.Equal("Sprites/hero.bmp", placedSprite.TexturePath);
                Assert.True(placedSprite.HasComponent(SceneComponentKind.Renderer));

                assets.currentPath = "/Assets/Audio";
                Frame();
                Frame();
                int beforeAudioObjects = spaceWork.Editor.Scene.Objects.Count;
                int beforeAudioClips = spaceWork.Editor.Scene.AudioClips.Count;
                DragAsset(session, io, Frame, new Vector2F(source.X, source.Y + 38f), target, () =>
                    Assert.Equal(beforeAudioObjects, spaceWork.Editor.Scene.Objects.Count));
                Assert.Equal(beforeAudioObjects + 1, spaceWork.Editor.Scene.Objects.Count);
                Assert.Equal(beforeAudioClips + 1, spaceWork.Editor.Scene.AudioClips.Count);
                SceneObject placedAudio = spaceWork.Editor.Scene.Objects[spaceWork.Editor.Scene.Objects.Count - 1];
                Assert.True(placedAudio.HasComponent(SceneComponentKind.AudioSource));
                SceneAudioClip clip = spaceWork.Editor.Scene.FindAudioClip(placedAudio.AudioClipId);
                Assert.NotNull(clip);
                Assert.Equal("Audio/jump.wav", clip.Resource);
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Drags the asset using the specified session
        /// </summary>
        /// <param name="session">The session</param>
        /// <param name="io">The io</param>
        /// <param name="frame">The frame</param>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        /// <param name="beforeRelease">The before release</param>
        private static void DragAsset(NativeImGuiSession session, ImGuiIoPtr io, Action frame, Vector2F from,
            Vector2F to, Action beforeRelease)
        {
            io.AddMousePosEvent(from.X, from.Y);
            frame();
            frame();
            io.AddMouseButtonEvent(0, true);
            frame();
            io.AddMousePosEvent(from.X + 10f, from.Y + 5f);
            frame();
            frame();
            io.AddMousePosEvent(to.X, to.Y);
            frame();
            frame();
            beforeRelease();
            io.AddMouseButtonEvent(0, false);
            frame();
            frame();
        }

        /// <summary>
        /// Creates the temp project
        /// </summary>
        /// <returns>The root</returns>
        private static string CreateTempProject()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-asset-placement-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "Assets"));
            return root;
        }

        /// <summary>
        /// Deletes the temp project using the specified root
        /// </summary>
        /// <param name="root">The root</param>
        private static void DeleteTempProject(string root)
        {
            if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Creates the bmp 24 using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The data</returns>
        private static byte[] CreateBmp24(int width, int height)
        {
            int rowSize = ((width * 3 + 3) / 4) * 4;
            int imageSize = rowSize * height;
            byte[] data = new byte[54 + imageSize];
            data[0] = (byte) 'B';
            data[1] = (byte) 'M';
            BitConverter.GetBytes(data.Length).CopyTo(data, 2);
            BitConverter.GetBytes(54).CopyTo(data, 10);
            BitConverter.GetBytes(40).CopyTo(data, 14);
            BitConverter.GetBytes(width).CopyTo(data, 18);
            BitConverter.GetBytes(height).CopyTo(data, 22);
            BitConverter.GetBytes((short) 1).CopyTo(data, 26);
            BitConverter.GetBytes((short) 24).CopyTo(data, 28);
            BitConverter.GetBytes(imageSize).CopyTo(data, 34);
            for (int i = 54; i < data.Length; i++)
            {
                data[i] = 255;
            }

            return data;
        }

        /// <summary>
        /// Finds the engine root
        /// </summary>
        /// <returns>The string</returns>
        private static string FindEngineRoot() => Path.Combine(FindRoot(), "1_Presentation", "Engine", "src");

        /// <summary>
        /// Finds the root
        /// </summary>
        /// <returns>The directory</returns>
        private static string FindRoot()
        {
            string directory = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(directory) && !File.Exists(Path.Combine(directory, "alis.slnx")))
            {
                directory = Directory.GetParent(directory)?.FullName;
            }

            Assert.False(string.IsNullOrEmpty(directory));
            return directory;
        }
    }
}
