using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Covers custom GameObject icons and project-wide custom tags and layers used by the
    ///     Inspector identity header.
    /// </summary>
    public class GameObjectAppearanceTests
    {
        /// <summary>Custom tags and layers are added, deduplicated and numbered from the first custom slot.</summary>
        [Fact]
        public void TagLayerSettings_AddsCustomTagsAndLayers()
        {
            ProjectTagLayerSettings settings = ProjectTagLayerSettings.CreateDefault();

            Assert.Contains("Player", settings.GetAllTags());
            Assert.True(settings.TryAddTag("Enemy", out string tag, out string error), error);
            Assert.Equal("Enemy", tag);
            Assert.Contains("Enemy", settings.GetAllTags());
            Assert.Equal(1, settings.Tags.Count);

            Assert.True(settings.TryAddTag("  enemy  ", out string duplicateTag, out error), error);
            Assert.Equal("Enemy", duplicateTag);
            Assert.Equal(1, settings.Tags.Count);

            Assert.True(settings.TryAddLayer("Actors", out int firstLayer, out error), error);
            Assert.Equal(ProjectTagLayerSettings.FirstCustomLayerIndex, firstLayer);
            Assert.Equal("Actors", settings.GetLayerName(firstLayer));
            Assert.Equal("Default", settings.GetLayerName(0));
            Assert.Equal("Water", settings.GetLayerName(4));

            Assert.True(settings.TryAddLayer("actors", out int duplicateLayer, out error), error);
            Assert.Equal(firstLayer, duplicateLayer);
            Assert.Equal(1, settings.Layers.Count);

            Assert.True(settings.TryAddLayer("Enemies", out int secondLayer, out error), error);
            Assert.Equal(ProjectTagLayerSettings.FirstCustomLayerIndex + 1, secondLayer);
            Assert.Equal("Enemies", settings.GetLayerName(secondLayer));
        }

        /// <summary>Invalid and duplicate names are handled and all 32 layer slots are enforced.</summary>
        [Fact]
        public void TagLayerSettings_ValidatesNamesAndLayerLimit()
        {
            ProjectTagLayerSettings settings = ProjectTagLayerSettings.CreateDefault();

            Assert.False(settings.TryAddTag("   ", out _, out string tagError));
            Assert.Equal("Tag name is required.", tagError);
            Assert.False(settings.TryAddTag(new string('a', 40), out _, out tagError));
            Assert.Equal("Tag name is too long.", tagError);
            Assert.False(settings.TryAddLayer("   ", out _, out string layerError));
            Assert.Equal("Layer name is required.", layerError);
            Assert.False(settings.TryAddLayer(new string('b', 40), out _, out layerError));
            Assert.Equal("Layer name is too long.", layerError);

            int added = 0;
            while (settings.TryAddLayer("Custom" + added, out _, out _))
            {
                added++;
            }

            Assert.Equal(27, added);
            Assert.False(settings.TryAddLayer("Overflow", out _, out layerError));
            Assert.Equal("All 32 layers are already defined.", layerError);
            Assert.Equal("Custom0", settings.GetLayerName(6));
            Assert.Equal("Custom26", settings.GetLayerName(3));
        }

        /// <summary>The project settings codec round-trips custom tags/layers and normalizes malformed data.</summary>
        [Fact]
        public void TagLayerSettings_CodecRoundTripsAndNormalizes()
        {
            ProjectTagLayerSettings settings = ProjectTagLayerSettings.CreateDefault();
            Assert.True(settings.TryAddTag("Boss", out _, out _));
            Assert.True(settings.TryAddLayer("Gameplay", out int layer, out _));
            settings.Tags.Add("boss");
            settings.Tags.Add("  ");
            settings.Layers.Add(new ProjectLayerEntry { Index = 0, Name = "BuiltInOverride" });
            settings.Layers.Add(new ProjectLayerEntry { Index = layer, Name = "DuplicateIndex" });

            string json = ProjectTagLayerCodec.Serialize(settings);
            Assert.True(ProjectTagLayerCodec.TryDeserialize(json, out ProjectTagLayerSettings restored, out string error), error);
            Assert.Equal(new[] { "Boss" }, restored.Tags);
            Assert.Single(restored.Layers);
            Assert.Equal("Gameplay", restored.GetLayerName(layer));

            Assert.False(ProjectTagLayerCodec.TryDeserialize(string.Empty, out _, out _));
            Assert.False(ProjectTagLayerCodec.TryDeserialize("[]", out _, out _));
            Assert.False(ProjectTagLayerCodec.TryDeserialize("{bad", out _, out _));
            Assert.False(ProjectTagLayerCodec.TryDeserialize("{\"schemaVersion\": 9}", out _, out _));
        }

        /// <summary>The project store persists tags/layers and SpaceWork reloads them for the active project.</summary>
        [Fact]
        public void ProjectTagLayerStore_AndSpaceWork_PersistPerProject()
        {
            string root = CreateTempProjectRoot();
            try
            {
                SpaceWork spaceWork = new SpaceWork();
                TestEditorScenes.LoadSampleScene(spaceWork.Editor);
                spaceWork.Project = new Project("Tags Project", root, "Local", "now", "0.8.6");

                Assert.True(spaceWork.TryAddTag("Collectible", out string tag, out string error), error);
                Assert.Equal("Collectible", tag);
                Assert.True(spaceWork.TryAddLayer("Pickups", out int layer, out error), error);
                Assert.Equal(6, layer);
                Assert.True(File.Exists(ProjectTagLayerStore.GetSettingsPath(root)));

                spaceWork.ReloadTagLayerSettings();
                Assert.Contains("Collectible", spaceWork.TagLayerSettings.GetAllTags());
                Assert.Equal("Pickups", spaceWork.TagLayerSettings.GetLayerName(6));

                SceneObject selected = spaceWork.Editor.Scene.Objects[0];
                selected.Tag = tag;
                selected.Layer = layer;
                string sceneJson = SceneDocumentCodec.Serialize(spaceWork.Editor.Scene);
                Assert.True(SceneDocumentCodec.TryDeserialize(sceneJson, out SceneDocument restored));
                Assert.Equal("Collectible", restored.FindObject(selected.Id).Tag);
                Assert.Equal(6, restored.FindObject(selected.Id).Layer);

                ProjectTagLayerSettings direct = ProjectTagLayerStore.Load(root);
                Assert.Equal("Pickups", direct.GetLayerName(6));
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>The GameObject icon survives cloning, scene serialization and prefab field overrides.</summary>
        [Fact]
        public void SceneObject_Icon_RoundTripsThroughCloneCodecAndPrefabs()
        {
            SceneObject source = new SceneObject
            {
                Id = 7,
                Name = "Boss",
                Icon = SceneObjectIcon.Enemy,
                IconColor = "#F75464"
            };
            SceneObject clone = source.Clone();
            Assert.Equal(SceneObjectIcon.Enemy, clone.Icon);
            Assert.Equal("#F75464", clone.IconColor);

            SceneDocument scene = new SceneDocument();
            scene.Objects.Add(source);
            string json = SceneDocumentCodec.Serialize(scene);
            Assert.Contains("\"Icon\":\"Enemy\"", json);
            Assert.Contains("\"IconColor\":\"#F75464\"", json);
            Assert.True(SceneDocumentCodec.TryDeserialize(json, out SceneDocument restored));
            Assert.Equal(SceneObjectIcon.Enemy, restored.Objects[0].Icon);
            Assert.Equal("#F75464", restored.Objects[0].IconColor);

            string legacy = SceneDocumentCodec.SerializeObjectJson(new SceneObject { Id = 8, Name = "Legacy" })
                .Replace(",\"Icon\":\"Auto\"", string.Empty);
            Assert.True(SceneDocumentCodec.TryDeserializeObjectJson(legacy, out SceneObject legacyObject));
            Assert.Equal(SceneObjectIcon.Auto, legacyObject.Icon);

            string unknownIcon = SceneDocumentCodec.SerializeObjectJson(source)
                .Replace("\"Icon\":\"Enemy\"", "\"Icon\":\"NotAnIcon\"");
            Assert.True(SceneDocumentCodec.TryDeserializeObjectJson(unknownIcon, out SceneObject fallback));
            Assert.Equal(SceneObjectIcon.Auto, fallback.Icon);

            SceneObject target = new SceneObject();
            Assert.True(PrefabFieldAccess.TryCopyField(source, target, "Icon"));
            Assert.Equal(SceneObjectIcon.Enemy, target.Icon);
            Assert.Equal("Enemy", PrefabFieldAccess.Describe(source, "Icon"));
            Assert.True(PrefabFieldAccess.TryCopyField(source, target, "IconColor"));
            Assert.Equal("#F75464", target.IconColor);
            Assert.Equal("#F75464", PrefabFieldAccess.Describe(source, "IconColor"));

            source.Icon = SceneObjectIcon.Star;
            string starJson = SceneDocumentCodec.SerializeObjectJson(source);
            Assert.True(SceneDocumentCodec.TryDeserializeObjectJson(starJson, out SceneObject star));
            Assert.Equal(SceneObjectIcon.Star, star.Icon);
            Assert.NotEmpty(GameObjectIcons.GetGlyph(SceneObjectIcon.Star));
            Assert.Contains(SceneObjectIcon.Camera, GameObjectIcons.Options);
            Assert.Contains(SceneObjectIcon.Palette, GameObjectIcons.Options);
            Assert.Contains(SceneObjectIcon.Rocket, GameObjectIcons.Options);
            Assert.Contains(SceneObjectIcon.Crosshairs, GameObjectIcons.Options);
            Assert.True(GameObjectIcons.Options.Length >= 48);
            Assert.True(GameObjectIcons.IsValidHexColor("#4CB8C4"));
            Assert.False(GameObjectIcons.IsValidHexColor("bad"));
            Vector4F resolved = GameObjectIcons.ResolveColor(SceneObjectIcon.Light, "#4CB8C4");
            Vector4F cyan = Alis.App.Engine.Editor.EditorTheme.FromHex("#4CB8C4", default);
            Assert.Equal(cyan.X, resolved.X, 3);
            Assert.Equal(cyan.Y, resolved.Y, 3);
            Assert.Equal(cyan.Z, resolved.Z, 3);
            Assert.True(GameObjectIcons.ResolveColor(SceneObjectIcon.Audio, string.Empty).Y > 0.5f);
        }

        /// <summary>The Inspector and Hierarchy render custom icon/tag/layer data without errors.</summary>
        [NativeImGuiFact]
        public void InspectorAndHierarchy_RenderWithCustomIconTagAndLayer()
        {
            string root = CreateTempProjectRoot();
            try
            {
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                TestEditorScenes.LoadSampleScene(spaceWork.Editor);
                spaceWork.Project = new Project("Appearance Project", root, "Local", "now", "0.8.6");
                Assert.True(spaceWork.TryAddTag("Boss", out string tag, out string error), error);
                Assert.True(spaceWork.TryAddLayer("Actors", out int layer, out error), error);

                SceneObject selected = spaceWork.Editor.Scene.Objects[0];
                selected.Tag = tag;
                selected.Layer = layer;
                selected.Icon = SceneObjectIcon.Palette;
                selected.IconColor = "#4CB8C4";
                spaceWork.Editor.SelectObject(selected.Id);

                spaceWork.InspectorWindow.RequestIconPickerForTests();
                ImDrawData inspectorData = session.RenderWindow(spaceWork.InspectorWindow.Render);
                Assert.True(inspectorData.Valid != 0);
                Assert.True(inspectorData.TotalVtxCount > 0);

                ImDrawData hierarchyData = session.RenderWindow(spaceWork.SolutionWindow.Render);
                Assert.True(hierarchyData.Valid != 0);
                Assert.True(hierarchyData.TotalVtxCount > 0);
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Creates the temp project root
        /// </summary>
        /// <returns>The root</returns>
        private static string CreateTempProjectRoot()
        {
            string root = Path.Combine(Path.GetTempPath(), "AlisGameObjectAppearanceTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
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
