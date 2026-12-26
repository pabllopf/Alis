using System;
using System.IO;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Tests for dragging assets from the Assets window and placing them into the scene.
    /// </summary>
    public class AssetPlacementTests
    {
        [Fact]
        public void PlaceAsset_WithSpriteSheet_CreatesTexturedSpriteObject()
        {
            string root = FindRoot();
            string engineRoot = Path.Combine(root, "1_Presentation", "Engine", "src");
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

        [Fact]
        public void PlaceAsset_WithMissingImageGenericAndInvalidPaths_UsesFallbacksAndGuards()
        {
            EditorState editor = new EditorState { SnapEnabled = true };

            SceneObject missingImage = editor.PlaceAsset("./Sprites/missing.png", new Vector2F(0f, 0f), null);
            Assert.NotNull(missingImage);
            Assert.Equal(SceneShapeKind.Rectangle, missingImage.Shape);
            Assert.Equal("Sprites/missing.png", missingImage.TexturePath);
            Assert.Equal(1, missingImage.SpriteColumns);
            Assert.Equal(1, missingImage.SpriteRows);
            Assert.Equal(128f, missingImage.Size.X);

            SceneObject marker = editor.PlaceAsset("Notes/readme.txt", new Vector2F(33f, 47f));
            Assert.NotNull(marker);
            Assert.Equal(SceneShapeKind.Empty, marker.Shape);
            Assert.Equal(new Vector2F(32f, 48f), marker.Position);
            Assert.Equal("readme", marker.Name);
            Assert.Contains("Notes/readme.txt", editor.StatusMessage);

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

        [Fact]
        public void AssetDragDrop_PayloadRoundTripsAndNormalizesPaths()
        {
            Assert.Equal("Sprites/Hero.png", AssetDragDrop.NormalizePath(" ./Sprites\\Hero.png "));
            Assert.Equal(string.Empty, AssetDragDrop.DecodePayload(null));
            Assert.Equal(string.Empty, AssetDragDrop.DecodePayload(Array.Empty<byte>()));
            Assert.Empty(AssetDragDrop.EncodePayload(string.Empty));

            byte[] payload = AssetDragDrop.EncodePayload("Sprites/Espada_ñ.png");
            Assert.NotEmpty(payload);
            Assert.Equal("Sprites/Espada_ñ.png", AssetDragDrop.DecodePayload(payload));
        }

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
