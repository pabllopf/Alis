using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for prefab templates, variants, overrides, nesting, instantiation and pooling.</summary>
    public class ScenePrefabsTests
    {
        /// <summary>
        /// Creates the root prefab
        /// </summary>
        /// <returns>The scene prefab</returns>
        private static ScenePrefab CreateRootPrefab()
        {
            SceneObject root = new SceneObject
            {
                Id = 1,
                Name = "Enemy",
                Position = new Vector2F(10f, 20f),
                Size = new Vector2F(30f, 40f),
                Color = new Vector4F(1f, 0.2f, 0.2f, 1f),
                Tag = "Enemy"
            };
            root.NodeGraph = new SceneNodeGraph();
            root.NodeGraph.Nodes.Add(new SceneGraphNode
            {
                Id = 1,
                Kind = SceneNodeKind.Action,
                TargetObjectId = 2
            });
            SceneObject weapon = new SceneObject
            {
                Id = 2,
                Name = "Weapon",
                Position = new Vector2F(40f, 20f),
                Size = new Vector2F(10f, 10f),
                Color = new Vector4F(0.2f, 0.9f, 0.3f, 1f)
            };
            weapon.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.TriggerActions,
                TargetObjectId = 1,
                Actions = { new SceneAction { Kind = SceneActionKind.SetActive, TargetObjectId = 1 } }
            });
            return new ScenePrefab
            {
                Id = "enemy",
                Name = "Enemy",
                RootLocalId = 1,
                Objects = { root, weapon }
            };
        }

        /// <summary>
        /// Tests that instantiate remaps fresh ids and internal references independently
        /// </summary>
        [Fact]
        public void Instantiate_RemapsFreshIdsAndInternalReferences_Independently()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            Assert.True(library.Register(CreateRootPrefab(), out string error), error);
            SceneDocument scene = new SceneDocument { NextId = 10 };

            Assert.True(library.TryInstantiate("enemy", scene, new Vector2F(100f, 200f), out ScenePrefabInstance a,
                out error, "Enemy A"), error);
            Assert.True(library.TryInstantiate("enemy", scene, new Vector2F(300f, 400f), out ScenePrefabInstance b,
                out error, "Enemy B"), error);

            Assert.Equal(4, scene.Objects.Count);
            Assert.NotEqual(a.RootObjectId, b.RootObjectId);
            SceneObject rootA = scene.FindObject(a.RootObjectId);
            SceneObject weaponA = scene.FindObject(a.LocalToSceneId[2]);
            SceneObject rootB = scene.FindObject(b.RootObjectId);
            Assert.Equal("Enemy A", rootA.Name);
            Assert.Equal(new Vector2F(100f, 200f), rootA.Position);
            Assert.Equal(new Vector2F(130f, 200f), weaponA.Position);
            Assert.Equal(a.LocalToSceneId[1], weaponA.Behaviors[0].TargetObjectId);
            Assert.Equal(a.LocalToSceneId[1], weaponA.Behaviors[0].Actions[0].TargetObjectId);
            Assert.Equal(a.LocalToSceneId[2], rootA.NodeGraph.Nodes[0].TargetObjectId);
            Assert.Equal(b.LocalToSceneId[2], rootB.NodeGraph.Nodes[0].TargetObjectId);
            Assert.NotEqual(a.LocalToSceneId[1], b.LocalToSceneId[1]);

            rootA.Color = new Vector4F(0f, 0f, 1f, 1f);
            Assert.Equal(new Vector4F(1f, 0.2f, 0.2f, 1f), rootB.Color);
            Assert.Equal(new Vector4F(1f, 0.2f, 0.2f, 1f), library.Get("enemy").Objects[0].Color);
        }

        /// <summary>
        /// Tests that variant inherits base changes and preserves overrides
        /// </summary>
        [Fact]
        public void Variant_InheritsBaseChanges_AndPreservesOverrides()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            ScenePrefab root = CreateRootPrefab();
            Assert.True(library.Register(root, out _));
            ScenePrefab variant = new ScenePrefab
            {
                Id = "enemy.red",
                Name = "Red Enemy",
                BasePrefabId = "enemy",
                RootLocalId = 1
            };
            // Registering a variant with no own Objects is valid because base provides them.
            Assert.True(library.Register(variant, out string error), error);
            Assert.True(library.SetPrefabOverride("enemy.red", PrefabOverride.SetColor(1, "Color",
                new Vector4F(0.9f, 0.1f, 0.1f, 1f)), out _));
            Assert.True(library.SetPrefabOverride("enemy.red", PrefabOverride.SetString(1, "Name", "Boss"), out _));

            Assert.True(library.TryResolve("enemy.red", out ResolvedPrefab resolved, out error), error);
            Assert.Equal(new[] { "enemy", "enemy.red" }, resolved.SourceChain);
            Assert.Equal(new Vector4F(0.9f, 0.1f, 0.1f, 1f), resolved.Find(1).Color);
            Assert.Equal("Boss", resolved.Find(1).Name);

            ScenePrefab updated = CreateRootPrefab();
            updated.Objects[0].Size = new Vector2F(99f, 88f);
            Assert.True(library.Register(updated, out _));
            Assert.True(library.TryResolve("enemy.red", out resolved, out error), error);
            Assert.Equal(new Vector2F(99f, 88f), resolved.Find(1).Size);
            Assert.Equal(new Vector4F(0.9f, 0.1f, 0.1f, 1f), resolved.Find(1).Color);
            Assert.Equal("Boss", resolved.Find(1).Name);
        }

        /// <summary>
        /// Tests that orphan override is preserved and recovers when target returns
        /// </summary>
        [Fact]
        public void OrphanOverride_IsPreservedAndRecoversWhenTargetReturns()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            Assert.True(library.Register(CreateRootPrefab(), out _));
            ScenePrefab variant = new ScenePrefab { Id = "enemy.ghost", BasePrefabId = "enemy", RootLocalId = 1 };
            Assert.True(library.Register(variant, out _));
            Assert.True(library.SetPrefabOverride("enemy.ghost",
                PrefabOverride.SetFloat(2, "Rotation", 45f), out _));

            ScenePrefab reduced = CreateRootPrefab();
            reduced.Objects.RemoveAt(1); // Weapon child removed.
            Assert.True(library.Register(reduced, out _));
            Assert.True(library.TryResolve("enemy.ghost", out ResolvedPrefab resolved, out string error), error);
            Assert.Null(resolved.Find(2));
            Assert.Single(resolved.OrphanOverrides);
            Assert.Contains(resolved.Diagnostics, d => d.Kind == PrefabDiagnosticKind.OrphanOverride);
            Assert.Equal(2, resolved.OrphanOverrides[0].EntityLocalId);
            Assert.Equal("Rotation", resolved.OrphanOverrides[0].Field);

            Assert.True(library.Register(CreateRootPrefab(), out _));
            Assert.True(library.TryResolve("enemy.ghost", out resolved, out error), error);
            Assert.Empty(resolved.OrphanOverrides);
            Assert.Equal(45f, resolved.Find(2).Rotation);
        }

        /// <summary>
        /// Tests that nested prefabs remap scope and cycles are rejected with causal chain
        /// </summary>
        [Fact]
        public void NestedPrefabs_RemapScope_AndCyclesAreRejectedWithCausalChain()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            Assert.True(library.Register(CreateRootPrefab(), out _));
            ScenePrefab parent = new ScenePrefab
            {
                Id = "squad",
                Name = "Squad",
                RootLocalId = 1,
                Objects =
                {
                    new SceneObject { Id = 1, Name = "Leader", Position = new Vector2F(0f, 0f) }
                },
                NestedPrefabs =
                {
                    new PrefabNesting { PrefabId = "enemy", RootLocalId = 10, Offset = new Vector2F(50f, 0f) }
                }
            };
            Assert.True(library.Register(parent, out string error), error);
            Assert.True(library.TryResolve("squad", out ResolvedPrefab resolved, out error), error);
            Assert.Equal(3, resolved.Objects.Count);
            Assert.Equal(1, resolved.Find(1).Id);
            Assert.Equal(10, resolved.Find(10).Id);
            Assert.Equal(new Vector2F(60f, 20f), resolved.Find(10).Position);
            SceneObject nestedWeapon = resolved.Objects[2];
            Assert.Equal(50f + 40f, nestedWeapon.Position.X);
            Assert.Contains(resolved.Objects, o => o.Behaviors.Count > 0 &&
                                                   o.Behaviors[0].TargetObjectId == 10);

            ScenePrefab cycleA = new ScenePrefab { Id = "a", RootLocalId = 1, Objects = { new SceneObject { Id = 1 } } };
            ScenePrefab cycleB = new ScenePrefab { Id = "b", RootLocalId = 1, Objects = { new SceneObject { Id = 1 } } };
            cycleA.NestedPrefabs.Add(new PrefabNesting { PrefabId = "b", RootLocalId = 2 });
            cycleB.NestedPrefabs.Add(new PrefabNesting { PrefabId = "a", RootLocalId = 2 });
            Assert.True(library.Register(cycleA, out _));
            Assert.True(library.Register(cycleB, out _));
            Assert.False(library.TryResolve("a", out _, out error));
            Assert.Contains("a -> b -> a", error);
        }

        /// <summary>
        /// Tests that instance overrides survive base update and revert
        /// </summary>
        [Fact]
        public void InstanceOverridesSurviveBaseUpdate_AndRevert()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            Assert.True(library.Register(CreateRootPrefab(), out _));
            SceneDocument scene = new SceneDocument();
            Assert.True(library.TryInstantiate("enemy", scene, new Vector2F(0f, 0f), out ScenePrefabInstance instance,
                out _), "instantiate");
            int rootSceneId = instance.RootObjectId;
            Assert.True(library.SetInstanceOverride(instance.InstanceId,
                PrefabOverride.SetColor(1, "Color", new Vector4F(0f, 0.5f, 1f, 1f)), scene, out string error), error);
            Assert.Equal(new Vector4F(0f, 0.5f, 1f, 1f), scene.FindObject(rootSceneId).Color);

            ScenePrefab updated = CreateRootPrefab();
            updated.Objects[0].Color = new Vector4F(0.5f, 0.5f, 0f, 1f);
            updated.Objects[0].Size = new Vector2F(70f, 80f);
            Assert.True(library.Register(updated, out _));
            List<PrefabDiagnostic> diagnostics = new List<PrefabDiagnostic>();
            Assert.Equal(1, library.ReapplyAll(scene, diagnostics));
            SceneObject root = scene.FindObject(rootSceneId);
            Assert.Equal(new Vector4F(0f, 0.5f, 1f, 1f), root.Color);
            Assert.Equal(new Vector2F(70f, 80f), root.Size);
            Assert.Empty(diagnostics);

            Assert.True(library.RevertInstanceOverride(instance.InstanceId, 1, "Color", scene));
            Assert.Equal(new Vector4F(0.5f, 0.5f, 0f, 1f), root.Color);
        }

        /// <summary>
        /// Tests that reapply all adds and removes structurally remapped entities
        /// </summary>
        [Fact]
        public void ReapplyAll_AddsAndRemovesStructurallyRemappedEntities()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            Assert.True(library.Register(CreateRootPrefab(), out _));
            SceneDocument scene = new SceneDocument();
            Assert.True(library.TryInstantiate("enemy", scene, new Vector2F(0f, 0f), out ScenePrefabInstance instance,
                out _), "instantiate");
            int childSceneId = instance.LocalToSceneId[2];
            Assert.NotNull(scene.FindObject(childSceneId));

            ScenePrefab shrunk = CreateRootPrefab();
            shrunk.Objects.RemoveAt(1);
            Assert.True(library.Register(shrunk, out _));
            library.ReapplyAll(scene);
            Assert.Null(scene.FindObject(childSceneId));
            Assert.Single(scene.Objects);
            Assert.False(instance.LocalToSceneId.ContainsKey(2));

            ScenePrefab expanded = CreateRootPrefab();
            SceneObject extra = new SceneObject { Id = 3, Name = "Shield", Position = new Vector2F(20f, 20f) };
            extra.Behaviors.Add(new SceneBehavior { Kind = SceneBehaviorKind.FollowTarget, TargetObjectId = 1 });
            expanded.Objects.Add(extra);
            Assert.True(library.Register(expanded, out _));
            library.ReapplyAll(scene);
            Assert.Equal(3, scene.Objects.Count);
            SceneObject shield = scene.FindObject(instance.LocalToSceneId[3]);
            Assert.NotNull(shield);
            Assert.Equal(instance.RootObjectId, shield.Behaviors[0].TargetObjectId);
        }

        /// <summary>
        /// Tests that validation diff and pool diagnostics behave deterministically
        /// </summary>
        [Fact]
        public void Validation_DiffAndPoolDiagnostics_BehaveDeterministically()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            ScenePrefab invalid = new ScenePrefab
            {
                Id = "bad",
                RootLocalId = 3,
                Objects = { new SceneObject { Id = 1 }, new SceneObject { Id = 1 } }
            };
            Assert.False(library.Register(invalid, out string error));
            Assert.Contains("Duplicate", error);

            Assert.True(library.Register(CreateRootPrefab(), out _));
            ScenePrefab changed = CreateRootPrefab();
            changed.Objects[0].Color = new Vector4F(0f, 1f, 0f, 1f);
            changed.Objects[1].Name = "Shield";
            // Replace registration to diff.
            Assert.True(library.Register(changed, out _));
            Assert.True(library.TryResolve("enemy", out ResolvedPrefab changedResolved, out _));
            ScenePrefabLibrary otherLibrary = new ScenePrefabLibrary();
            Assert.True(otherLibrary.Register(CreateRootPrefab(), out _));
            Assert.True(otherLibrary.TryResolve("enemy", out ResolvedPrefab baseResolved, out _));
            List<string> diff = ScenePrefabLibrary.Diff(baseResolved, changedResolved);
            Assert.Contains(diff, line => line.Contains("#1.Color"));
            Assert.Contains(diff, line => line.Contains("#2.Name"));

            SceneDocument scene = new SceneDocument();
            Assert.True(library.TryInstantiate("enemy", scene, new Vector2F(0f, 0f), out ScenePrefabInstance instance,
                out _), "instantiate");
            Assert.True(library.SetInstanceOverride(instance.InstanceId,
                PrefabOverride.SetFloat(1, "Rotation", 30f), scene, out _));
            Assert.True(library.Despawn(instance.InstanceId, scene));
            Assert.Empty(scene.Objects);
            Assert.Equal(1, library.PooledCount);
            Assert.True(library.Spawn("enemy", scene, new Vector2F(5f, 6f), out ScenePrefabInstance reused,
                out string spawnError), spawnError);
            Assert.Equal(2, scene.Objects.Count);
            Assert.Equal(1, scene.FindObject(reused.RootObjectId).Id);
            Assert.Equal(0f, scene.FindObject(reused.RootObjectId).Rotation);
            Assert.Equal(0, library.PooledCount);
        }
    }
}
