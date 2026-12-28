using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>
    ///     Tests for the 2D render graph foundation, named sorting layers, scene material library
    ///     and their integration with the deterministic software renderer and scene codecs.
    /// </summary>
    public class SceneRenderPipeline2DTests
    {
        /// <summary>
        /// Tests that render graph default pipeline validates and orders passes deterministically
        /// </summary>
        [Fact]
        public void RenderGraph_DefaultPipelineValidatesAndOrdersPassesDeterministically()
        {
            SceneRenderGraph2D graph = SceneRenderGraph2D.CreateDefaultPipeline(320, 180, true, true, true);
            SceneRenderGraphValidationResult validation = graph.Validate();
            Assert.True(validation.IsValid, validation.Describe());

            SceneRenderExecutionPlan2D plan = graph.BuildExecutionPlan();
            Assert.True(plan.IsValid, string.Join(" | ", plan.Diagnostics));
            Assert.Equal(new[] {"Background", "Scene", "Lighting", "PostProcess", "Ui", "Present"},
                plan.GetPassNames());
            Assert.Equal(2, plan.Resources.Count);
            Assert.True(graph.FindPass("PostProcess").Enabled);
            Assert.Equal(320, graph.Width);
            Assert.Equal(180, graph.Height);
        }

        /// <summary>
        /// Tests that render graph validates unknown resources and duplicates
        /// </summary>
        [Fact]
        public void RenderGraph_ValidatesUnknownResourcesAndDuplicates()
        {
            SceneRenderGraph2D graph = new SceneRenderGraph2D {Width = 64, Height = 64};
            graph.AddResource("Target");
            graph.AddResource("Target");
            graph.AddPass("Bad", SceneRenderPassKind2D.Custom, 0, null, new[] {"Missing"}, new[] {"Target"});
            graph.AddPass("Bad", SceneRenderPassKind2D.Custom);

            SceneRenderGraphValidationResult validation = graph.Validate();
            Assert.False(validation.IsValid);
            Assert.Contains(validation.Diagnostics, message => message.Contains("Duplicate render resource"));
            Assert.Contains(validation.Diagnostics, message => message.Contains("unknown resource"));
            Assert.Contains(validation.Diagnostics, message => message.Contains("Duplicate render pass"));

            SceneRenderExecutionPlan2D plan = graph.BuildExecutionPlan();
            Assert.False(plan.IsValid);
            Assert.NotEmpty(plan.Diagnostics);
        }

        /// <summary>
        /// Tests that render graph hazard dependencies override pass order hints
        /// </summary>
        [Fact]
        public void RenderGraph_HazardDependenciesOverridePassOrderHints()
        {
            SceneRenderGraph2D graph = new SceneRenderGraph2D {Width = 16, Height = 16};
            graph.AddResource("Color");
            graph.AddPass("Writer", SceneRenderPassKind2D.Scene, 100, null, new[] {"Color"}, new[] {"Color"});
            graph.AddPass("Reader", SceneRenderPassKind2D.Present, 0, null, new[] {"Color"}, null);
            graph.AddPass("Independent", SceneRenderPassKind2D.Custom, 50);

            SceneRenderExecutionPlan2D plan = graph.BuildExecutionPlan();
            Assert.True(plan.IsValid);
            string[] names = plan.GetPassNames();
            Assert.Equal(new[] {"Independent", "Writer", "Reader"}, names);
            Assert.True(System.Array.IndexOf(names, "Writer") < System.Array.IndexOf(names, "Reader"));
        }

        /// <summary>
        /// Tests that sorting layers order objects and persist with scene codec
        /// </summary>
        [Fact]
        public void SortingLayers_OrderObjectsAndPersistWithSceneCodec()
        {
            SceneDocument scene = new SceneDocument();
            int foreground = scene.AddSortingLayer("Foreground", 10);
            int background = scene.AddSortingLayer("Background", -10);
            SceneObject red = new SceneObject
            {
                Id = 1, Name = "Red", SortingLayerId = foreground, Order = -50,
                Color = new Vector4F(1f, 0f, 0f, 1f)
            };
            SceneObject blue = new SceneObject
            {
                Id = 2, Name = "Blue", SortingLayerId = background, Order = 50,
                Color = new Vector4F(0f, 0f, 1f, 1f)
            };
            SceneObject fallback = new SceneObject
            {
                Id = 3, Name = "Fallback", SortingLayerId = 999, Order = 0,
                Color = new Vector4F(0f, 1f, 0f, 1f)
            };
            scene.Objects.Add(red);
            scene.Objects.Add(blue);
            scene.Objects.Add(fallback);

            List<SceneObject> ordered = SceneRenderUtility.SortForRendering(scene);
            Assert.Equal(new[] {2, 3, 1}, new[] {ordered[0].Id, ordered[1].Id, ordered[2].Id});
            Assert.Equal(10, scene.GetSortingLayerOrder(foreground));
            Assert.Equal(0, scene.GetSortingLayerOrder(999));

            string json = SceneDocumentCodec.Serialize(scene);
            Assert.True(SceneDocumentCodec.TryDeserialize(json, out SceneDocument restored));
            Assert.Equal(scene.SortingLayers.Count, restored.SortingLayers.Count);
            Assert.Equal(foreground, restored.FindObject(1).SortingLayerId);
            Assert.Equal(background, restored.FindObject(2).SortingLayerId);
            Assert.Equal(999, restored.FindObject(3).SortingLayerId);
            Assert.Equal("Foreground", restored.FindSortingLayer(foreground).Name);

            SceneDocument clone = scene.Clone();
            Assert.NotSame(scene.SortingLayers, clone.SortingLayers);

            Assert.True(restored.RemoveSortingLayer(foreground));
            Assert.False(restored.RemoveSortingLayer(SceneSortingLayer.DefaultId));
            Assert.Equal(SceneSortingLayer.DefaultId, restored.FindObject(1).SortingLayerId);
        }

        /// <summary>
        /// Tests that material library defaults validation and codec round trip
        /// </summary>
        [Fact]
        public void MaterialLibrary_DefaultsValidationAndCodecRoundTrip()
        {
            SceneMaterialLibrary library = SceneMaterialLibrary.CreateDefault();
            Assert.Equal(4, library.Materials.Count);
            Assert.True(library.Validate(out string error), error);
            Assert.Equal("Additive", library.Find(3).Name);
            Assert.Equal(SceneMaterialBlendMode2D.Additive, library.Find(3).BlendMode);

            SceneMaterial2D custom = new SceneMaterial2D
            {
                Id = library.NextId(),
                Name = "Hot Outline",
                Shader = "outline",
                BlendMode = SceneMaterialBlendMode2D.Additive,
                Tint = new Vector4F(1f, 0.25f, 0.1f, 1f),
                Opacity = 0.75f,
                TexturePath = "Sprites\\glow.bmp"
            };
            custom.SetFloat("OutlineWidth", 3f);
            Assert.True(library.AddOrUpdate(custom, out error), error);
            Assert.Equal(3f, library.Find(custom.Id).GetFloat("OutlineWidth"));
            Assert.False(library.AddOrUpdate(new SceneMaterial2D {Id = 0, Name = "Bad"}, out error));
            Assert.Contains("id", error);

            string json = SceneMaterialLibraryCodec.Serialize(library);
            Assert.True(SceneMaterialLibraryCodec.TryDeserialize(json, out SceneMaterialLibrary loaded, out error), error);
            Assert.Equal(library.Materials.Count, loaded.Materials.Count);
            SceneMaterial2D loadedCustom = loaded.Find(custom.Id);
            Assert.NotNull(loadedCustom);
            Assert.Equal("Hot Outline", loadedCustom.Name);
            Assert.Equal(SceneMaterialBlendMode2D.Additive, loadedCustom.BlendMode);
            Assert.Equal(3f, loadedCustom.GetFloat("OutlineWidth"));
            Assert.Equal("Sprites/glow.bmp", loadedCustom.TexturePath);

            SceneDocument scene = new SceneDocument();
            scene.MaterialLibrary = library;
            scene.Objects.Add(new SceneObject {Id = 1, Name = "Glow", MaterialId = custom.Id});
            string sceneJson = SceneDocumentCodec.Serialize(scene);
            Assert.True(SceneDocumentCodec.TryDeserialize(sceneJson, out SceneDocument restored));
            Assert.NotNull(restored.FindMaterial(custom.Id));
            Assert.Equal(custom.Id, restored.FindObject(1).MaterialId);

            SceneMaterialLibrary invalid = new SceneMaterialLibrary();
            invalid.Materials.Add(new SceneMaterial2D {Id = 1, Name = "Same"});
            invalid.Materials.Add(new SceneMaterial2D {Id = 2, Name = "same"});
            Assert.False(invalid.Validate(out error));
            Assert.Contains("Duplicate", error);
        }

        /// <summary>
        /// Tests that software renderer applies material tint opacity and alpha cutoff
        /// </summary>
        [Fact]
        public void SoftwareRenderer_AppliesMaterialTintOpacityAndAlphaCutoff()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Material Render",
                WorldSize = new Vector2F(32f, 32f),
                BackgroundColor = new Vector4F(0f, 0f, 0f, 1f)
            };
            SceneMaterial2D redHalf = new SceneMaterial2D
            {
                Id = 10,
                Name = "Red Half",
                Tint = new Vector4F(1f, 0f, 0f, 1f),
                Opacity = 0.5f
            };
            scene.MaterialLibrary.AddOrUpdate(redHalf);
            scene.Objects.Add(new SceneObject
            {
                Id = 1,
                Name = "Cube",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(16f, 16f),
                Size = new Vector2F(16f, 16f),
                Color = new Vector4F(1f, 1f, 1f, 1f),
                MaterialId = 10
            });
            SceneView view = new SceneView
            {
                Origin = new Vector2F(0f, 0f),
                Size = new Vector2F(32f, 32f),
                Center = new Vector2F(16f, 16f),
                Zoom = 1f
            };
            SoftwareFramebuffer buffer = new SoftwareFramebuffer(32, 32);
            SoftwareSceneRenderer.RenderInto(buffer, scene, view, null, new GraphicsRenderOptions());
            Rgba32 center = buffer.GetPixel(16, 16);
            Assert.InRange(center.R, 126, 129);
            Assert.Equal(0, center.G);
            Assert.Equal(0, center.B);

            SceneObject cutout = scene.Objects[0];
            SceneMaterial2D blocked = redHalf.Clone();
            blocked.AlphaCutoff = 1.0f;
            blocked.Opacity = 0.5f;
            scene.MaterialLibrary.AddOrUpdate(blocked);
            SoftwareFramebuffer cutoutBuffer = new SoftwareFramebuffer(32, 32);
            SoftwareSceneRenderer.RenderInto(cutoutBuffer, scene, view, null, new GraphicsRenderOptions());
            Rgba32 skipped = cutoutBuffer.GetPixel(16, 16);
            Assert.Equal(0, skipped.R);
            Assert.Equal(0, skipped.G);
            Assert.Equal(0, skipped.B);
            Assert.NotNull(cutout);
        }

        /// <summary>
        /// Tests that software renderer exposes render graph execution plan
        /// </summary>
        [Fact]
        public void SoftwareRenderer_ExposesRenderGraphExecutionPlan()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Graph",
                WorldSize = new Vector2F(16f, 16f),
                BackgroundColor = new Vector4F(0f, 0f, 0f, 1f)
            };
            SceneView view = new SceneView
            {
                Origin = new Vector2F(0f, 0f),
                Size = new Vector2F(16f, 16f),
                Center = new Vector2F(8f, 8f),
                Zoom = 1f
            };
            SoftwareFramebuffer buffer = new SoftwareFramebuffer(16, 16);
            SoftwareSceneRenderer.RenderInto(buffer, scene, view, null,
                new GraphicsRenderOptions {Brightness = 1.1f});
            Assert.NotNull(SoftwareSceneRenderer.LastRenderGraph);
            Assert.NotNull(SoftwareSceneRenderer.LastExecutionPlan);
            Assert.True(SoftwareSceneRenderer.LastExecutionPlan.IsValid);
            Assert.Contains("PostProcess", SoftwareSceneRenderer.LastExecutionPlan.GetPassNames());
            Assert.Equal(16, SoftwareSceneRenderer.LastRenderGraph.Width);
        }
    }
}
