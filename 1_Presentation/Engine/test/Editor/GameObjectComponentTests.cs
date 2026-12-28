using System;
using System.Collections.Generic;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Tests for optional GameObject components: attachment, removal, serialization and defaults.
    /// </summary>
    public class GameObjectComponentTests
    {
        /// <summary>
        /// Tests that add and remove component updates object state and supports undo
        /// </summary>
        [Fact]
        public void AddAndRemoveComponent_UpdatesObjectStateAndSupportsUndo()
        {
            EditorState editor = new EditorState();
            SceneObject empty = editor.CreateObject(SceneShapeKind.Empty);
            Assert.NotNull(empty);
            Assert.Empty(empty.Components);
            Assert.False(empty.HasComponent(SceneComponentKind.Renderer));

            Assert.True(editor.AddComponent(empty, SceneComponentKind.Renderer));
            Assert.False(editor.AddComponent(empty, SceneComponentKind.Renderer));
            Assert.True(empty.HasComponent(SceneComponentKind.Renderer));
            Assert.Equal(SceneShapeKind.Rectangle, empty.Shape);
            Assert.True(empty.Visible);
            Assert.True(editor.RemoveComponent(empty, SceneComponentKind.Renderer));
            Assert.False(editor.RemoveComponent(empty, SceneComponentKind.Renderer));
            Assert.False(empty.HasComponent(SceneComponentKind.Renderer));
            Assert.Equal(SceneShapeKind.Empty, empty.Shape);
            Assert.True(editor.Undo());
            SceneObject undone = editor.Scene.FindObject(empty.Id);
            Assert.True(undone.HasComponent(SceneComponentKind.Renderer));
            Assert.Equal(SceneShapeKind.Rectangle, undone.Shape);

            SceneObject target = undone;
            Assert.True(editor.AddComponent(target, SceneComponentKind.Physics2D));
            Assert.True(target.PhysicsEnabled);
            Assert.True(editor.RemoveComponent(target, SceneComponentKind.Physics2D));
            Assert.False(target.PhysicsEnabled);

            Assert.True(editor.AddComponent(target, SceneComponentKind.Animator));
            Assert.True(target.AnimationAutoPlay);
            target.AnimationClipId = 7;
            Assert.True(editor.RemoveComponent(target, SceneComponentKind.Animator));
            Assert.Equal(0, target.AnimationClipId);
            Assert.False(target.AnimationAutoPlay);

            Assert.True(editor.AddComponent(target, SceneComponentKind.AudioSource));
            Assert.True(target.AudioEnabled);
            target.AudioClipId = 5;
            target.AudioPlayOnStart = true;
            Assert.True(editor.RemoveComponent(target, SceneComponentKind.AudioSource));
            Assert.Equal(0, target.AudioClipId);
            Assert.False(target.AudioEnabled);
            Assert.False(target.AudioPlayOnStart);

            Assert.True(editor.AddComponent(target, SceneComponentKind.GameplayBehavior));
            Assert.NotNull(target.Behaviors);
            Assert.True(editor.AddComponent(target, SceneComponentKind.NodeScript));
            Assert.NotNull(target.NodeGraph);
            Assert.True(target.HasComponent(SceneComponentKind.NodeScript));
            Assert.True(editor.DeleteNodeGraph(target));
            Assert.Null(target.NodeGraph);
            Assert.False(target.HasComponent(SceneComponentKind.NodeScript));
        }

        /// <summary>
        /// Tests that sample scene only attaches relevant components and blocks while playing
        /// </summary>
        [Fact]
        public void SampleScene_OnlyAttachesRelevantComponentsAndBlocksWhilePlaying()
        {
            SceneDocument scene = SceneDocument.CreateSampleScene();
            SceneObject ground = scene.FindObject(1);
            Assert.NotNull(ground);
            Assert.True(ground.HasComponent(SceneComponentKind.Renderer));
            Assert.True(ground.HasComponent(SceneComponentKind.Physics2D));
            Assert.False(ground.HasComponent(SceneComponentKind.Animator));
            Assert.False(ground.HasComponent(SceneComponentKind.AudioSource));
            Assert.False(ground.HasComponent(SceneComponentKind.NodeScript));

            SceneObject hero = scene.FindObject(7);
            Assert.NotNull(hero);
            Assert.True(hero.HasComponent(SceneComponentKind.Renderer));
            Assert.True(hero.HasComponent(SceneComponentKind.Physics2D));
            Assert.True(hero.HasComponent(SceneComponentKind.Animator));
            Assert.True(hero.HasComponent(SceneComponentKind.AudioSource));

            SceneObject trigger = scene.FindObject(15);
            Assert.NotNull(trigger);
            Assert.True(trigger.HasComponent(SceneComponentKind.NodeScript));

            EditorState editor = new EditorState();
            SceneObject target = editor.Scene.FindObject(1);
            editor.Play();
            try
            {
                Assert.False(editor.AddComponent(target, SceneComponentKind.Animator));
                Assert.False(editor.RemoveComponent(target, SceneComponentKind.Renderer));
            }
            finally
            {
                editor.Stop();
            }
        }

        /// <summary>
        /// Tests that programmatic feature helpers attach their component kinds
        /// </summary>
        [Fact]
        public void ProgrammaticFeatureHelpers_AttachTheirComponentKinds()
        {
            EditorState editor = new EditorState();
            SceneObject target = editor.CreateObject(SceneShapeKind.Rectangle);
            Assert.True(editor.AddAnimationClip(target) != null);
            Assert.True(target.HasComponent(SceneComponentKind.Animator));
            Assert.True(editor.AddAudioClip(target) != null);
            Assert.True(target.HasComponent(SceneComponentKind.AudioSource));
            Assert.True(editor.AddBehavior(target, SceneBehaviorKind.Patrol) != null);
            Assert.True(target.HasComponent(SceneComponentKind.GameplayBehavior));
            Assert.True(editor.EnsureNodeGraph(target) != null);
            Assert.True(target.HasComponent(SceneComponentKind.NodeScript));
            Assert.NotNull(target.Components);
            Assert.NotNull(target.Behaviors);
            Assert.NotNull(target.Scripts);
        }

        /// <summary>
        /// Tests that component serialization round trips and infers legacy documents
        /// </summary>
        [Fact]
        public void ComponentSerialization_RoundTripsAndInfersLegacyDocuments()
        {
            SceneDocument document = new SceneDocument { Name = "Components" };
            SceneObject explicitEmpty = new SceneObject
            {
                Id = 1,
                Name = "EmptyComponents",
                Shape = SceneShapeKind.Rectangle,
                Components = new List<SceneComponentKind>()
            };
            SceneObject selected = new SceneObject
            {
                Id = 2,
                Name = "SelectedComponents",
                Shape = SceneShapeKind.Rectangle,
                Components = new List<SceneComponentKind>
                {
                    SceneComponentKind.Renderer,
                    SceneComponentKind.Animator,
                    SceneComponentKind.NodeScript
                }
            };
            document.Objects.Add(explicitEmpty);
            document.Objects.Add(selected);

            string json = SceneDocumentCodec.Serialize(document);
            Assert.True(SceneDocumentCodec.TryDeserialize(json, out SceneDocument roundTrip), json);
            Assert.Empty(roundTrip.Objects[0].Components);
            Assert.Equal(3, roundTrip.Objects[1].Components.Count);
            Assert.True(roundTrip.Objects[1].HasComponent(SceneComponentKind.Renderer));
            Assert.True(roundTrip.Objects[1].HasComponent(SceneComponentKind.Animator));
            Assert.True(roundTrip.Objects[1].HasComponent(SceneComponentKind.NodeScript));

            SceneDocument legacy = new SceneDocument { Name = "Legacy" };
            SceneObject legacyObject = new SceneObject
            {
                Id = 3,
                Name = "LegacyObject",
                Shape = SceneShapeKind.Circle,
                PhysicsEnabled = true,
                AnimationClipId = 8,
                AudioClipId = 9,
                Behaviors = new List<SceneBehavior> { new SceneBehavior { Name = "LegacyPlayer" } },
                NodeGraph = SceneNodeGraph.CreateStarterGraph()
            };
            legacyObject.RefreshDefaultComponents();
            legacy.Objects.Add(legacyObject);
            string legacyJson = SceneDocumentCodec.Serialize(legacy);
            string stripped = legacyJson.Replace(",\"Components\":\"Renderer,Physics2D,Animator,AudioSource,GameplayBehavior,NodeScript\"", string.Empty);
            Assert.NotEqual(legacyJson, stripped);
            Assert.True(SceneDocumentCodec.TryDeserialize(stripped, out SceneDocument inferred), stripped);
            SceneObject restoredLegacy = inferred.Objects[0];
            Assert.True(restoredLegacy.HasComponent(SceneComponentKind.Renderer));
            Assert.True(restoredLegacy.HasComponent(SceneComponentKind.Physics2D));
            Assert.True(restoredLegacy.HasComponent(SceneComponentKind.Animator));
            Assert.True(restoredLegacy.HasComponent(SceneComponentKind.AudioSource));
            Assert.True(restoredLegacy.HasComponent(SceneComponentKind.GameplayBehavior));
            Assert.True(restoredLegacy.HasComponent(SceneComponentKind.NodeScript));

            SceneObject clone = selected.Clone();
            clone.RemoveComponent(SceneComponentKind.Renderer);
            Assert.True(selected.HasComponent(SceneComponentKind.Renderer));
            Assert.False(clone.HasComponent(SceneComponentKind.Renderer));
        }

        /// <summary>
        /// Tests that custom components add remove rename properties and undo
        /// </summary>
        [Fact]
        public void CustomComponents_AddRemoveRenamePropertiesAndUndo()
        {
            EditorState editor = new EditorState();
            SceneObject target = editor.CreateObject(SceneShapeKind.Empty);
            Assert.NotNull(target);
            Assert.Empty(target.CustomComponents);

            SceneCustomComponent health = editor.AddCustomComponent(target, "  Health  ");
            Assert.NotNull(health);
            Assert.Equal("Health", health.Name);
            Assert.Equal(1, health.LocalId);
            Assert.True(health.Enabled);
            Assert.True(target.HasCustomComponent("health"));
            Assert.Same(health, target.FindCustomComponent("HEALTH"));
            Assert.Null(editor.AddCustomComponent(target, "health"));
            Assert.Contains("already exists", editor.StatusMessage, StringComparison.OrdinalIgnoreCase);
            Assert.Null(editor.AddCustomComponent(target, "   "));
            Assert.Contains("required", editor.StatusMessage, StringComparison.OrdinalIgnoreCase);

            Assert.True(editor.AddCustomComponentProperty(target, health, " Max HP ", "100"));
            Assert.False(editor.AddCustomComponentProperty(target, health, "max hp", "1"));
            Assert.True(health.HasProperty("MAX HP"));
            Assert.Equal("100", health.GetProperty("max hp"));
            Assert.True(editor.SetCustomComponentProperty(target, health, "Max HP", "150"));
            Assert.False(editor.SetCustomComponentProperty(target, health, "Max HP", "150"));
            Assert.Equal("150", target.FindCustomComponent("Health").GetProperty("Max HP"));

            Assert.True(editor.RenameCustomComponent(target, health, "Vitality"));
            Assert.Equal("Vitality", target.FindCustomComponent("Vitality").Name);
            Assert.False(editor.RenameCustomComponent(target, health, "   "));
            Assert.True(editor.AddCustomComponent(target, "Inventory") != null);
            Assert.False(editor.RenameCustomComponent(target, target.FindCustomComponent("Inventory"), "vitality"));

            Assert.True(editor.RemoveCustomComponentProperty(target, health, "Max HP"));
            Assert.False(health.HasProperty("Max HP"));
            Assert.True(editor.AddCustomComponentProperty(target, health, "Current", "75"));

            Assert.True(editor.RemoveCustomComponent(target, target.FindCustomComponent("Inventory")));
            Assert.False(target.HasCustomComponent("Inventory"));
            Assert.True(editor.Undo());
            SceneObject restoredInventory = editor.Scene.FindObject(target.Id);
            Assert.True(restoredInventory.HasCustomComponent("Inventory"));

            SceneObject current = restoredInventory;
            SceneCustomComponent currentHealth = current.FindCustomComponent("Vitality");
            Assert.NotNull(currentHealth);
            Assert.True(editor.RemoveCustomComponent(current, currentHealth));
            SceneObject afterRemove = editor.Scene.FindObject(target.Id);
            Assert.False(afterRemove.HasCustomComponent("Vitality"));
            Assert.True(editor.Undo());
            SceneObject undone = editor.Scene.FindObject(target.Id);
            SceneCustomComponent restored = undone.FindCustomComponent("Vitality");
            Assert.NotNull(restored);
            Assert.Equal("75", restored.GetProperty("Current"));

            editor.Play();
            try
            {
                Assert.Null(editor.AddCustomComponent(undone, "Blocked"));
                Assert.False(editor.RemoveCustomComponent(undone, restored));
                Assert.False(editor.AddCustomComponentProperty(undone, restored, "Blocked", "x"));
            }
            finally
            {
                editor.Stop();
            }
        }

        /// <summary>
        /// Tests that custom components round trip clone and handle corrupt arrays
        /// </summary>
        [Fact]
        public void CustomComponents_RoundTripCloneAndHandleCorruptArrays()
        {
            SceneDocument document = new SceneDocument {Name = "Custom Components"};
            SceneObject target = new SceneObject
            {
                Id = 1,
                Name = "Hero",
                Shape = SceneShapeKind.Rectangle
            };
            SceneCustomComponent health = target.AddCustomComponent("Health");
            health.Enabled = false;
            health.SetProperty("Max", "100");
            health.SetProperty("Note", "line\n\"quoted\"");
            SceneCustomComponent inventory = target.AddCustomComponent("Inventory");
            inventory.SetProperty("Slots", "8");
            document.Objects.Add(target);

            string json = SceneDocumentCodec.Serialize(document);
            Assert.Contains("\"CustomComponents\"", json);
            Assert.Contains("\"Health\"", json);
            Assert.True(SceneDocumentCodec.TryDeserialize(json, out SceneDocument restored), json);
            SceneObject restoredTarget = restored.Objects[0];
            Assert.Equal(2, restoredTarget.CustomComponents.Count);
            SceneCustomComponent restoredHealth = restoredTarget.FindCustomComponent("Health");
            Assert.NotNull(restoredHealth);
            Assert.False(restoredHealth.Enabled);
            Assert.Equal(1, restoredHealth.LocalId);
            Assert.Equal("100", restoredHealth.GetProperty("Max"));
            Assert.Equal("line\n\"quoted\"", restoredHealth.GetProperty("Note"));
            SceneCustomComponent restoredInventory = restoredTarget.FindCustomComponent("Inventory");
            Assert.NotNull(restoredInventory);
            Assert.Equal("8", restoredInventory.GetProperty("Slots"));

            SceneObject clone = target.Clone();
            clone.FindCustomComponent("Health").SetProperty("Max", "999");
            clone.RemoveCustomComponent("Inventory");
            Assert.Equal("100", target.FindCustomComponent("Health").GetProperty("Max"));
            Assert.True(target.HasCustomComponent("Inventory"));
            Assert.False(clone.HasCustomComponent("Inventory"));

            // Empty names and duplicate case-insensitive component names are skipped.
            string duplicate = "{\"Objects\":[{\"CustomComponents\":[{\"Name\":\"\"},{\"Name\":\"Health\",\"LocalId\":1},{\"Name\":\"health\",\"LocalId\":1}],\"Id\":1,\"Name\":\"Corrupt\",\"Components\":\"\"}]}";
            Assert.True(SceneDocumentCodec.TryDeserialize(duplicate, out SceneDocument sanitized));
            Assert.Single(sanitized.Objects[0].CustomComponents);
            Assert.Equal("Health", sanitized.Objects[0].CustomComponents[0].Name);
        }
    }
}
