using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>
    ///     Regression coverage for Engine2D correctness hardening: animation playback states,
    ///     asset path containment, UI lifetime/layout invalidation, tilemap codec bounds,
    ///     render graph disabled passes and defensive validation.
    /// </summary>
    public class EngineHardeningTests
    {
        /// <summary>
        ///     Explicitly playing a non-assigned clip advances frames and fires events, and removing
        ///     an animated object prunes its state so PlayingCount returns to zero.
        /// </summary>
        [Fact]
        public void AnimationPlayer_ExplicitClipAdvancesAndStaleStatesArePruned()
        {
            SceneDocument scene = new SceneDocument();
            SceneAnimationClip assigned = new SceneAnimationClip
            {
                Id = 1, Loop = true, FramesPerSecond = 10f, Frames = new List<int> {10, 11, 12},
                Events = new List<SceneAnimationEvent> {new SceneAnimationEvent {Frame = 1, Name = "Assigned"}}
            };
            SceneAnimationClip extra = new SceneAnimationClip
            {
                Id = 2, Loop = true, FramesPerSecond = 10f, Frames = new List<int> {20, 21},
                Events = new List<SceneAnimationEvent> {new SceneAnimationEvent {Frame = 1, Name = "Explicit"}}
            };
            scene.AnimationClips.Add(assigned);
            scene.AnimationClips.Add(extra);
            SceneObject animated = new SceneObject
            {
                Id = 7, AnimationClipId = 1, AnimationAutoPlay = false, SpriteFrame = 0
            };
            scene.Objects.Add(animated);

            SceneAnimationPlayer player = new SceneAnimationPlayer(scene);
            Assert.Equal(0, player.PlayingCount);
            Assert.True(player.Play(7, 2));
            Assert.Equal(1, player.PlayingCount);
            Assert.True(player.TryGetState(7, out int clipId, out _, out _, out bool playing));
            Assert.Equal(2, clipId);
            Assert.True(playing);

            player.Step(0.25f);
            Assert.True(player.TryGetState(7, out clipId, out float elapsed, out int frame, out playing));
            Assert.Equal(2, clipId);
            Assert.True(elapsed > 0f);
            Assert.True(frame >= 0);
            Assert.Contains(player.Events, e => e.ObjectId == 7 && e.EventName == "Explicit");

            scene.Objects.RemoveAt(0);
            player.Step(0.05f);
            Assert.Equal(0, player.PlayingCount);
            Assert.False(player.TryGetState(7, out _, out _, out _, out _));

            // Explicit playback also works when the object never had an assigned clip.
            SceneObject noClip = new SceneObject {Id = 8, AnimationClipId = 0, AnimationAutoPlay = false};
            scene.Objects.Add(noClip);
            Assert.True(player.Play(8, 2));
            player.Step(0.1f);
            Assert.True(player.TryGetState(8, out clipId, out _, out _, out _));
            Assert.Equal(2, clipId);
        }

        /// <summary>
        ///     Sprite texture loading rejects traversal/rooted paths while still loading nested
        ///     project assets, and the shared path helper enforces containment.
        /// </summary>
        [Fact]
        public void TexturePaths_RejectTraversalAndRootedPaths()
        {
            string parent = Path.Combine(Path.GetTempPath(), "alis_asset_safety_" + Guid.NewGuid().ToString("N"));
            string root = Path.Combine(parent, "Project");
            string assets = Path.Combine(root, "Assets");
            string nested = Path.Combine(assets, "Sprites");
            Directory.CreateDirectory(nested);
            string outside = Path.Combine(parent, "outside.bmp");
            WriteBmp(outside, 2, 2, 255, 0, 0);
            WriteBmp(Path.Combine(nested, "valid.bmp"), 2, 2, 0, 255, 0);
            try
            {
                Assert.True(AssetPathSafety.IsSafeRelativePath("Sprites/valid.bmp"));
                Assert.False(AssetPathSafety.IsSafeRelativePath("../outside.bmp"));
                Assert.False(AssetPathSafety.IsSafeRelativePath("Assets/../outside.bmp"));
                Assert.False(AssetPathSafety.IsSafeRelativePath("/absolute/outside.bmp"));
                Assert.False(AssetPathSafety.IsSafeRelativePath("C:\\outside.bmp"));
                Assert.False(AssetPathSafety.TryResolveUnderRoot(root, "../outside.bmp", out _));
                Assert.True(AssetPathSafety.TryResolveUnderRoot(root, "Assets/Sprites/valid.bmp", out string full));
                Assert.Equal(Path.GetFullPath(Path.Combine(nested, "valid.bmp")), full);

                SceneDocument scene = new SceneDocument
                {
                    WorldSize = new Vector2F(40f, 40f),
                    BackgroundColor = new Vector4F(0f, 0f, 0f, 1f)
                };
                SceneObject sprite = new SceneObject
                {
                    Id = 1, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(20f, 20f),
                    Size = new Vector2F(20f, 20f), Color = new Vector4F(1f, 1f, 1f, 1f),
                    TexturePath = "../outside.bmp"
                };
                scene.Objects.Add(sprite);
                SceneView view = new SceneView
                {
                    Origin = Vector2F.Zero, Size = new Vector2F(40f, 40f),
                    Center = new Vector2F(20f, 20f), Zoom = 1f
                };
                SoftwareSceneRenderer.Render(scene, view, 40, 40, root);
                Assert.Equal(0, SoftwareSceneRenderer.LastSpritesDrawn);

                sprite.TexturePath = outside;
                SoftwareSceneRenderer.Render(scene, view, 40, 40, root);
                Assert.Equal(0, SoftwareSceneRenderer.LastSpritesDrawn);

                sprite.TexturePath = "Sprites/valid.bmp";
                SoftwareSceneRenderer.Render(scene, view, 40, 40, root);
                Assert.Equal(1, SoftwareSceneRenderer.LastSpritesDrawn);
            }
            finally
            {
                if (Directory.Exists(parent))
                {
                    Directory.Delete(parent, true);
                }
            }
        }

        /// <summary>
        ///     UI removal disposes bindings, cycles are rejected, layout-affecting property edits
        ///     invalidate implicitly and nested modals restore the previous modal on close.
        /// </summary>
        [Fact]
        public void SceneUi_LifetimeCyclesLayoutInvalidationAndNestedModals()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(400f, 300f));
            SceneUiNode panel = new SceneUiNode(1, "Panel")
            {
                SizeDelta = new Vector2F(50f, 50f), AnchoredPosition = new Vector2F(10f, 10f)
            };
            SceneUiNode child = new SceneUiNode(2, "Child")
            {
                SizeDelta = new Vector2F(20f, 20f), AnchoredPosition = new Vector2F(5f, 5f)
            };
            panel.Add(child);
            canvas.Root.Add(panel);
            canvas.Layout();
            Assert.Equal(50f, panel.Bounds.Size.X, 3);
            Assert.Throws<InvalidOperationException>(() => panel.Add(panel));
            Assert.Throws<InvalidOperationException>(() => child.Add(panel));

            SceneUiObservable<string> observable = new SceneUiObservable<string>("one");
            SceneUiTextBinding binding = child.BindText(observable);
            Assert.Equal(1, observable.SubscriberCount);
            observable.Value = "two";
            Assert.Equal("two", child.Text);
            Assert.True(panel.Remove(child));
            Assert.Equal(0, observable.SubscriberCount);
            observable.Value = "three";
            Assert.Equal("two", child.Text);

            panel.SizeDelta = new Vector2F(80f, 60f);
            canvas.Layout();
            Assert.Equal(80f, panel.Bounds.Size.X, 3);
            int passes = canvas.LayoutPassCount;
            panel.Visible = false;
            canvas.Layout();
            Assert.True(canvas.LayoutPassCount > passes);

            SceneUiCanvas modalCanvas = new SceneUiCanvas(new Vector2F(400f, 300f));
            SceneUiNode openButton = SceneUiWidgets.Button(1, "Open", null, 100f, 30f);
            SceneUiNode modalOne = new SceneUiNode(2, "ModalOne") {SizeDelta = new Vector2F(200f, 150f)};
            modalOne.Add(SceneUiWidgets.Button(3, "First", null, 100f, 30f));
            SceneUiNode modalTwo = new SceneUiNode(4, "ModalTwo") {SizeDelta = new Vector2F(120f, 100f)};
            modalTwo.Add(SceneUiWidgets.Button(5, "Second", null, 100f, 30f));
            modalCanvas.Root.Add(openButton);
            modalCanvas.Root.Add(modalOne);
            modalCanvas.Root.Add(modalTwo);
            modalCanvas.Layout();
            Assert.True(modalCanvas.Focus(1));
            Assert.True(modalCanvas.OpenModal(2));
            Assert.Equal(2, modalCanvas.ModalNodeId);
            Assert.True(modalCanvas.OpenModal(4));
            Assert.Equal(4, modalCanvas.ModalNodeId);
            Assert.True(modalCanvas.CloseModal());
            Assert.Equal(2, modalCanvas.ModalNodeId);
            Assert.True(modalCanvas.CloseModal());
            Assert.Equal(0, modalCanvas.ModalNodeId);
            Assert.Equal(1, modalCanvas.FocusedNodeId);
        }

        /// <summary>
        ///     Tilemap JSON escapes special characters, splits escaped strings safely and rejects
        ///     overflowing coordinates, oversized layers and invalid editor layers.
        /// </summary>
        [Fact]
        public void TileMap_CodecEscapingBoundsAndEditorValidation()
        {
            TileMap map = new TileMap
            {
                Name = "Map \"quoted\" \\ slash\nline\ttab\rreturn",
                ChunkSize = 4
            };
            map.AddLayer("Layer,{x}[\"q\"]\\z\nnext");
            Assert.True(map.SetTile(0, -2, 3, 7, false, true, 90, false));
            string json = map.Serialize();
            Assert.Contains("\\n", json);
            Assert.Contains("\\t", json);
            Assert.True(TileMap.TryDeserialize(json, null, out TileMap restored, out string error), error);
            Assert.Equal(map.Name, restored.Name);
            Assert.Equal(map.Layers[0].Name, restored.Layers[0].Name);
            Assert.Equal(7, restored.GetTile(0, -2, 3).TileId);

            string overflowChunk = "{\"ChunkSize\":4,\"Layers\":[{\"Name\":\"L\",\"Chunks\":[{\"X\":2147483647,\"Y\":0,\"Cells\":[{\"Key\":0,\"TileId\":1}]}]}]}";
            Assert.False(TileMap.TryDeserialize(overflowChunk, null, out _, out error));
            Assert.Contains("overflow", error);

            string badKey = "{\"ChunkSize\":4,\"Layers\":[{\"Name\":\"L\",\"Chunks\":[{\"X\":0,\"Y\":0,\"Cells\":[{\"Key\":99,\"TileId\":1}]}]}]}";
            Assert.False(TileMap.TryDeserialize(badKey, null, out _, out error));

            TileMap editorMap = new TileMap {ChunkSize = 4};
            editorMap.AddLayer("Layer");
            SceneTilemapEditor editor = new SceneTilemapEditor(editorMap) {LayerIndex = 5};
            Assert.False(editor.Paint(0, 0));
            Assert.False(editor.PaintRectangle(0, 0, 1, 1));
            Assert.Equal(0, editor.UndoCount);
            editor.LayerIndex = 0;
            Assert.False(editor.PaintRectangle(int.MinValue, 0, int.MaxValue, 0, 16));
            Assert.True(editor.PaintRectangle(-1, -1, 1, 1));
            Assert.True(editor.Undo());
        }

        /// <summary>
        ///     Disabled render passes do not participate in hazard ordering, and material,
        ///     timeline and scene validation reject non-finite/invalid data without throwing.
        /// </summary>
        [Fact]
        public void RenderGraphDisabledPassesAndValidationHardenInvalidInputs()
        {
            SceneRenderGraph2D graph = new SceneRenderGraph2D {Width = 16, Height = 16};
            graph.AddResource("X");
            graph.AddResource("Y");
            graph.AddPass("A", SceneRenderPassKind2D.Scene, 100, null, new[] {"X"}, null);
            SceneRenderPass2D disabled = graph.AddPass("DisabledBridge", SceneRenderPassKind2D.Custom, 50,
                null, new[] {"X"}, new[] {"Y"});
            disabled.Enabled = false;
            graph.AddPass("C", SceneRenderPassKind2D.Present, 0, null, new[] {"Y"}, null);
            SceneRenderExecutionPlan2D plan = graph.BuildExecutionPlan();
            Assert.True(plan.IsValid, string.Join(" | ", plan.Diagnostics));
            Assert.Equal(new[] {"C", "A"}, plan.GetPassNames());

            SceneMaterial2D material = new SceneMaterial2D
            {
                Id = 1, Name = "Bad", Tint = new Vector4F(float.NaN, 0f, 0f, 1f)
            };
            Assert.False(material.Validate(out string materialError));
            Assert.Contains("finite", materialError);
            SceneMaterial2D badProperty = new SceneMaterial2D {Id = 1, Name = "BadProperty"};
            badProperty.FloatProperties["NaN"] = float.NaN;
            Assert.False(badProperty.Validate(out _));

            SceneAnimationTimeline timeline = new SceneAnimationTimeline {Id = 1, Duration = 1f};
            SceneAnimationTrack track = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position);
            track.Keys.Add(null);
            Assert.False(timeline.Validate(out _));
            SceneAnimationTimeline textTimeline = new SceneAnimationTimeline {Id = 2, Duration = float.NaN};
            Assert.False(textTimeline.Validate(out _));

            SceneDocument scene = new SceneDocument {WorldSize = new Vector2F(float.PositiveInfinity, 10f)};
            scene.Objects = null;
            scene.Joints = null;
            scene.AnimationClips = null;
            scene.AudioClips = null;
            SceneValidationResult validation = SceneValidator.Validate(scene);
            Assert.False(validation.IsValid);
            Assert.Contains(validation.Messages, m => m.Message.Contains("World size"));
            Assert.Contains(validation.Messages, m => m.Message.Contains("objects list"));
            Assert.Contains(validation.Messages, m => m.Message.Contains("joints list"));
            Assert.Contains(validation.Messages, m => m.Message.Contains("animation clip list"));
            Assert.Contains(validation.Messages, m => m.Message.Contains("audio clip list"));
        }

        /// <summary>
        /// Writes the bmp using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        private static void WriteBmp(string path, int width, int height, byte r, byte g, byte b)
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
                    writer.Write(b);
                    writer.Write(g);
                    writer.Write(r);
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
