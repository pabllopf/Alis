using System;
using System.Collections.Generic;
using System.Linq;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Additional branch and edge-case coverage for scene prefabs and tilemaps.</summary>
    public class ScenePrefabsTilemapsCoverageTests
    {
        /// <summary>
        /// Creates the enemy prefab using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The scene prefab</returns>
        private static ScenePrefab CreateEnemyPrefab(string id = "enemy")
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
                Size = new Vector2F(10f, 10f)
            };
            weapon.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.TriggerActions,
                TargetObjectId = 1,
                Actions = { new SceneAction { Kind = SceneActionKind.SetActive, TargetObjectId = 1 } }
            });
            return new ScenePrefab
            {
                Id = id,
                Name = "Enemy",
                RootLocalId = 1,
                Objects = { root, weapon }
            };
        }

        /// <summary>
        /// Creates the collision tile set
        /// </summary>
        /// <returns>The set</returns>
        private static TileSet CreateCollisionTileSet()
        {
            TileSet set = new TileSet
            {
                Id = "collision",
                TileWidth = 32,
                TileHeight = 32,
                Columns = 4,
                Rows = 4
            };
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 1, Name = "Floor", Column = 0, Row = 0
            }, out string error), error);
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 2, Name = "Wall", Column = 1, Row = 0, Solid = true, Friction = 0.7f, Restitution = 0.2f
            }, out error), error);
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 3, Name = "Rock", Column = 2, Row = 0, Solid = true, Friction = 0.6f, Restitution = 0.1f
            }, out error), error);
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 4, Name = "OneWay", Column = 3, Row = 0, OneWay = true, Friction = 0.3f, Restitution = 0.4f
            }, out error), error);
            return set;
        }

        /// <summary>
        /// Tests that prefab overrides and nesting helpers cover factories clones and keys
        /// </summary>
        [Fact]
        public void PrefabOverridesAndNestingHelpers_CoverFactoriesClonesAndKeys()
        {
            PrefabOverride setFloat = PrefabOverride.SetFloat(2, "Rotation", 45f);
            Assert.Equal(PrefabOverrideKind.SetField, setFloat.Kind);
            Assert.Equal(2, setFloat.EntityLocalId);
            Assert.Equal("Rotation", setFloat.Field);
            Assert.Equal(45f, setFloat.FloatValue);
            Assert.Equal("2:Rotation", setFloat.Key);

            PrefabOverride setInt = PrefabOverride.SetInt(3, "Layer", 7);
            Assert.Equal(7, setInt.IntValue);
            Assert.Equal("3:Layer", setInt.Key);

            PrefabOverride setBool = PrefabOverride.SetBool(4, "Active", false);
            Assert.False(setBool.BoolValue);
            Assert.Equal("4:Active", setBool.Key);

            PrefabOverride setString = PrefabOverride.SetString(5, "Name", null);
            Assert.Equal(string.Empty, setString.StringValue);
            Assert.Equal(PrefabOverride.SetString(5, "Name", "Hero").Key, setString.Key);

            Vector2F vector = new Vector2F(3f, 4f);
            Assert.Equal(vector, PrefabOverride.SetVector2(6, "Position", vector).VectorValue);
            Vector4F color = new Vector4F(0.1f, 0.2f, 0.3f, 0.4f);
            Assert.Equal(color, PrefabOverride.SetColor(6, "Color", color).ColorValue);

            PrefabOverride remove = PrefabOverride.Remove(9);
            Assert.Equal(PrefabOverrideKind.RemoveEntity, remove.Kind);
            Assert.Equal("RemoveEntity:9", remove.Key);
            PrefabOverride removeClone = remove.Clone();
            Assert.Equal(PrefabOverrideKind.RemoveEntity, removeClone.Kind);
            Assert.Equal(9, removeClone.EntityLocalId);

            SceneObject source = new SceneObject { Id = 12, Name = "Original" };
            PrefabOverride add = PrefabOverride.Add(source);
            Assert.Equal(PrefabOverrideKind.AddEntity, add.Kind);
            Assert.Equal(12, add.EntityLocalId);
            Assert.Equal("AddEntity:12", add.Key);
            Assert.NotSame(source, add.AddedEntity);
            source.Name = "Mutated";
            Assert.Equal("Original", add.AddedEntity.Name);

            PrefabOverride addClone = add.Clone();
            Assert.NotSame(add.AddedEntity, addClone.AddedEntity);
            addClone.AddedEntity.Name = "CloneChanged";
            Assert.Equal("Original", add.AddedEntity.Name);

            PrefabOverride addNull = PrefabOverride.Add(null);
            Assert.Equal(0, addNull.EntityLocalId);
            Assert.Null(addNull.AddedEntity);
            Assert.Equal("AddEntity:0", addNull.Key);
            Assert.Null(addNull.Clone().AddedEntity);

            PrefabNesting nesting = new PrefabNesting
            {
                PrefabId = "child",
                RootLocalId = 8,
                Offset = new Vector2F(1f, 2f)
            };
            PrefabNesting nestingClone = nesting.Clone();
            Assert.Equal("child", nestingClone.PrefabId);
            Assert.Equal(8, nestingClone.RootLocalId);
            Assert.Equal(new Vector2F(1f, 2f), nestingClone.Offset);

            PrefabDiagnostic diagnostic = new PrefabDiagnostic();
            Assert.Equal(PrefabDiagnosticSeverity.Warning, diagnostic.Severity);
            Assert.Equal(PrefabDiagnosticKind.OrphanOverride, diagnostic.Kind);
            Assert.Equal(string.Empty, diagnostic.PrefabId);
            Assert.Equal(0, diagnostic.EntityLocalId);
            Assert.Equal(string.Empty, diagnostic.Field);
            Assert.Equal(string.Empty, diagnostic.Message);

            ScenePrefab nullLists = new ScenePrefab
            {
                Id = "null-lists",
                Objects = null,
                Overrides = null,
                NestedPrefabs = null
            };
            ScenePrefab nullClone = nullLists.Clone();
            Assert.NotNull(nullClone.Objects);
            Assert.NotNull(nullClone.Overrides);
            Assert.NotNull(nullClone.NestedPrefabs);
            Assert.Empty(nullClone.Objects);
            Assert.Empty(nullClone.Overrides);
            Assert.Empty(nullClone.NestedPrefabs);

            ScenePrefab populated = CreateEnemyPrefab("copy");
            populated.Overrides.Add(PrefabOverride.SetString(1, "Name", "Copied"));
            populated.NestedPrefabs.Add(new PrefabNesting { PrefabId = "other", RootLocalId = 20 });
            ScenePrefab populatedClone = populated.Clone();
            Assert.NotSame(populated.Objects[0], populatedClone.Objects[0]);
            Assert.NotSame(populated.Overrides[0], populatedClone.Overrides[0]);
            Assert.NotSame(populated.NestedPrefabs[0], populatedClone.NestedPrefabs[0]);
            Assert.Equal("Copied", populatedClone.Overrides[0].StringValue);
            Assert.Equal("other", populatedClone.NestedPrefabs[0].PrefabId);
        }

        /// <summary>
        /// Tests that prefab library register get unregister validates inputs and sorts ids
        /// </summary>
        [Fact]
        public void PrefabLibrary_RegisterGetUnregister_ValidatesInputsAndSortsIds()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            Assert.Empty(library.PrefabIds);
            Assert.Empty(library.Instances);
            Assert.Equal(0, library.PooledCount);

            Assert.False(library.Register(null, out string error));
            Assert.Equal("Prefab is null.", error);

            Assert.False(library.Register(new ScenePrefab { Id = "  ", RootLocalId = 1 }, out error));
            Assert.Equal("Prefab id is required.", error);

            Assert.False(library.Register(new ScenePrefab { Id = "zero", RootLocalId = 0 }, out error));
            Assert.Contains("positive", error);

            Assert.False(library.Register(new ScenePrefab
            {
                Id = "null-entity",
                RootLocalId = 1,
                Objects = { null }
            }, out error));
            Assert.Contains("positive local id", error);

            Assert.False(library.Register(new ScenePrefab
            {
                Id = "zero-entity",
                RootLocalId = 1,
                Objects = { new SceneObject { Id = 0 } }
            }, out error));
            Assert.Contains("positive local id", error);

            Assert.False(library.Register(new ScenePrefab
            {
                Id = "missing-root",
                RootLocalId = 5,
                Objects = { new SceneObject { Id = 1 } }
            }, out error));
            Assert.Contains("does not exist", error);

            // A prefab without entities is valid and resolves to an empty template.
            Assert.True(library.Register(new ScenePrefab { Id = "empty", Objects = null }, out error), error);
            Assert.Empty(library.Get("empty").Objects);
            Assert.True(library.TryResolve("empty", out ResolvedPrefab emptyResolved, out error), error);
            Assert.Empty(emptyResolved.Objects);
            Assert.Equal(1, emptyResolved.RootLocalId);
            Assert.Equal(new[] { "empty" }, emptyResolved.SourceChain);

            SceneDocument scene = new SceneDocument();
            Assert.True(library.TryInstantiate("empty", scene, new Vector2F(5f, 6f), out ScenePrefabInstance emptyInstance,
                out error), error);
            Assert.Equal(0, emptyInstance.RootObjectId);
            Assert.Empty(emptyInstance.LocalToSceneId);
            Assert.Empty(scene.Objects);

            Assert.True(library.Register(CreateEnemyPrefab("zeta"), out error), error);
            Assert.True(library.Register(CreateEnemyPrefab("alpha"), out error), error);
            Assert.Equal(new[] { "alpha", "empty", "zeta" }, library.PrefabIds);

            ScenePrefab fetched = library.Get("alpha");
            fetched.Objects[0].Name = "Mutated";
            fetched.Objects.Clear();
            Assert.Equal("Enemy", library.Get("alpha").Objects[0].Name);
            Assert.Equal(2, library.Get("alpha").Objects.Count);
            Assert.Null(library.Get(null));
            Assert.Null(library.Get(string.Empty));
            Assert.Null(library.Get("missing"));

            Assert.False(library.Unregister(null));
            Assert.False(library.Unregister(string.Empty));
            Assert.False(library.Unregister("missing"));
            Assert.True(library.Unregister("zeta"));
            Assert.Null(library.Get("zeta"));
            Assert.False(library.Unregister("zeta"));

            Assert.False(library.TryResolve("  ", out ResolvedPrefab resolved, out error));
            Assert.Equal("Prefab id is required.", error);
            Assert.Null(resolved);

            Assert.False(library.TryResolve("missing", out resolved, out error));
            Assert.Equal("Prefab not found: missing", error);

            ScenePrefab brokenVariant = new ScenePrefab
            {
                Id = "broken",
                BasePrefabId = "missing-base",
                RootLocalId = 1
            };
            Assert.True(library.Register(brokenVariant, out error), error);
            Assert.False(library.TryResolve("broken", out resolved, out error));
            Assert.Equal("Prefab not found: missing-base", error);
        }

        /// <summary>
        /// Tests that prefab resolution overrides emit diagnostics and preserve orphans
        /// </summary>
        [Fact]
        public void PrefabResolution_OverridesEmitDiagnosticsAndPreserveOrphans()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            Assert.True(library.Register(CreateEnemyPrefab(), out string error), error);
            Assert.True(library.Register(new ScenePrefab
            {
                Id = "variant",
                BasePrefabId = "enemy",
                RootLocalId = 1
            }, out error), error);

            Assert.False(library.SetPrefabOverride("missing", PrefabOverride.SetFloat(1, "Rotation", 1f),
                out error));
            Assert.Equal("Prefab not found: missing", error);
            Assert.False(library.SetPrefabOverride("variant", null, out error));
            Assert.Equal("Override is null.", error);

            Assert.True(library.SetPrefabOverride("variant", PrefabOverride.SetFloat(2, "Rotation", 15f), out error),
                error);
            Assert.True(library.SetPrefabOverride("variant", PrefabOverride.SetFloat(2, "Rotation", 30f), out error),
                error);
            Assert.Single(library.Get("variant").Overrides);
            Assert.True(library.SetPrefabOverride("variant", PrefabOverride.SetString(2, "Shape", "NotAShape"),
                out error), error);
            Assert.True(library.SetPrefabOverride("variant", PrefabOverride.SetFloat(2, "BogusField", 3f), out error),
                error);
            Assert.True(library.SetPrefabOverride("variant", PrefabOverride.SetFloat(404, "Rotation", 4f), out error),
                error);
            Assert.True(library.SetPrefabOverride("variant", PrefabOverride.Remove(999), out error), error);
            Assert.True(library.SetPrefabOverride("variant", PrefabOverride.Remove(1), out error), error);
            Assert.True(library.SetPrefabOverride("variant", PrefabOverride.Remove(2), out error), error);
            Assert.True(library.SetPrefabOverride("variant", PrefabOverride.Add(null), out error), error);
            Assert.True(library.SetPrefabOverride("variant", PrefabOverride.Add(new SceneObject { Id = 1 }),
                out error), error);
            Assert.True(library.SetPrefabOverride("variant", new PrefabOverride
            {
                Kind = PrefabOverrideKind.AddEntity,
                EntityLocalId = 7,
                AddedEntity = new SceneObject { Id = 99, Name = "Trap" }
            }, out error), error);

            Assert.Contains(library.Get("variant").Overrides, o =>
                o.EntityLocalId == 2 && o.Field == "Rotation" && o.FloatValue == 30f);
            Assert.True(library.TryResolve("variant", out ResolvedPrefab resolved, out error), error);
            Assert.Equal(new[] { "enemy", "variant" }, resolved.SourceChain);
            Assert.Null(resolved.Find(2));
            Assert.NotNull(resolved.Find(1));
            Assert.NotNull(resolved.Find(7));
            Assert.Equal(7, resolved.Find(7).Id);
            Assert.Equal("Trap", resolved.Find(7).Name);
            Assert.Null(resolved.Find(42));

            Assert.Contains(resolved.Diagnostics, d =>
                d.Kind == PrefabDiagnosticKind.InvalidFieldValue && d.Field == "Shape" &&
                d.PrefabId == "variant");
            Assert.Contains(resolved.Diagnostics, d =>
                d.Kind == PrefabDiagnosticKind.UnknownField && d.Field == "BogusField");
            Assert.Contains(resolved.Diagnostics, d =>
                d.Kind == PrefabDiagnosticKind.RemovedRoot && d.EntityLocalId == 1);
            Assert.Contains(resolved.Diagnostics, d =>
                d.Kind == PrefabDiagnosticKind.InvalidFieldValue && d.EntityLocalId == 0 &&
                d.Message.Contains("positive local id"));
            Assert.Contains(resolved.Diagnostics, d =>
                d.Kind == PrefabDiagnosticKind.DuplicateEntity && d.EntityLocalId == 1);
            Assert.Equal(2, resolved.OrphanOverrides.Count);
            Assert.Contains(resolved.OrphanOverrides, o => o.EntityLocalId == 404 && o.Field == "Rotation");
            Assert.Contains(resolved.OrphanOverrides, o => o.EntityLocalId == 999);
            Assert.Contains(resolved.Diagnostics, d => d.Kind == PrefabDiagnosticKind.OrphanOverride);

            // Multi-level variant chain inherits the parent resolution and can override added entities.
            ScenePrefab leaf = new ScenePrefab
            {
                Id = "leaf",
                BasePrefabId = "variant",
                RootLocalId = 1
            };
            Assert.True(library.Register(leaf, out error), error);
            Assert.True(library.SetPrefabOverride("leaf", PrefabOverride.SetString(7, "Name", "Trap Leaf"),
                out error), error);
            Assert.True(library.TryResolve("leaf", out ResolvedPrefab leafResolved, out error), error);
            Assert.Equal(new[] { "enemy", "variant", "leaf" }, leafResolved.SourceChain);
            Assert.Equal("Trap Leaf", leafResolved.Find(7).Name);
            Assert.NotNull(leafResolved.Find(1));
        }

        /// <summary>
        /// Tests that prefab nesting covers missing empty and colliding nested prefabs
        /// </summary>
        [Fact]
        public void PrefabNesting_CoversMissingEmptyAndCollidingNestedPrefabs()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            Assert.True(library.Register(CreateEnemyPrefab(), out string error), error);
            Assert.True(library.Register(new ScenePrefab { Id = "empty", Objects = null }, out error), error);

            ScenePrefab colliding = new ScenePrefab
            {
                Id = "colliding",
                RootLocalId = 1,
                Objects = { new SceneObject { Id = 1, Name = "Leader" } },
                NestedPrefabs = { new PrefabNesting { PrefabId = "enemy", RootLocalId = 1 } }
            };
            Assert.True(library.Register(colliding, out error), error);
            Assert.True(library.TryResolve("colliding", out ResolvedPrefab collisionResolved, out error), error);
            Assert.Single(collisionResolved.Objects);
            Assert.Contains(collisionResolved.Diagnostics, d =>
                d.Kind == PrefabDiagnosticKind.DuplicateEntity && d.EntityLocalId == 1 &&
                d.PrefabId == "colliding");

            ScenePrefab emptyNested = new ScenePrefab
            {
                Id = "with-empty-nested",
                RootLocalId = 1,
                Objects = { new SceneObject { Id = 1, Name = "Parent" } },
                NestedPrefabs = { new PrefabNesting { PrefabId = "empty", RootLocalId = 10 } }
            };
            Assert.True(library.Register(emptyNested, out error), error);
            Assert.True(library.TryResolve("with-empty-nested", out ResolvedPrefab emptyNestedResolved, out error),
                error);
            Assert.Single(emptyNestedResolved.Objects);
            Assert.DoesNotContain(emptyNestedResolved.Diagnostics,
                d => d.Kind == PrefabDiagnosticKind.DuplicateEntity);

            ScenePrefab missingNested = new ScenePrefab
            {
                Id = "with-missing-nested",
                RootLocalId = 1,
                Objects = { new SceneObject { Id = 1, Name = "Parent" } },
                NestedPrefabs = { new PrefabNesting { PrefabId = "missing-child", RootLocalId = 10 } }
            };
            Assert.True(library.Register(missingNested, out error), error);
            Assert.False(library.TryResolve("with-missing-nested", out _, out error));
            Assert.Equal("Prefab not found: missing-child", error);
        }

        /// <summary>
        /// Tests that prefab field access all canonical fields round trip and describe formats
        /// </summary>
        [Fact]
        public void PrefabFieldAccess_AllCanonicalFieldsRoundTripAndDescribeFormats()
        {
            SceneObject source = new SceneObject
            {
                Id = 5,
                Name = "Source",
                Active = false,
                Visible = false,
                Locked = true,
                Layer = 7,
                Order = 3,
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(10f, 20.5f),
                Rotation = 45.5f,
                Scale = new Vector2F(2f, 3f),
                Size = new Vector2F(40f, 50f),
                Color = new Vector4F(1f, 0.5f, 0.25f, 1f),
                CornerRadius = 6f,
                PhysicsEnabled = true,
                Static = true,
                IsTrigger = true,
                Density = 2f,
                FixedRotation = true,
                Velocity = new Vector2F(1f, -2f),
                AngularVelocity = 15f,
                GravityScale = 0.5f,
                Restitution = 0.2f,
                Friction = 0.8f,
                Tag = "Tagged",
                TexturePath = "a/b.png",
                SpriteColumns = 4,
                SpriteRows = 2,
                SpriteFrame = 1,
                FlipX = true,
                FlipY = true,
                LineThickness = 3f,
                PolygonSides = 6,
                Text = "Hello",
                FontSize = 18f,
                AnimationClipId = 2,
                AnimationAutoPlay = false,
                AnimationSpeed = 1.5f,
                AudioClipId = 3,
                AudioEnabled = false,
                AudioSpatial = true,
                AudioPlayOnStart = true,
                AudioVolume = 0.75f,
                AudioMaxDistance = 300f
            };

            foreach (string field in PrefabFieldAccess.FieldNames)
            {
                PrefabOverride captured = PrefabFieldAccess.Capture(source, field);
                Assert.NotNull(captured);
                Assert.Equal(5, captured.EntityLocalId);
                Assert.Equal(field, captured.Field);
                Assert.NotEqual("<unknown>", PrefabFieldAccess.Describe(source, field));

                SceneObject target = new SceneObject { Id = 9 };
                Assert.True(PrefabFieldAccess.TryCopyField(source, target, field), field);
                Assert.Equal(PrefabFieldAccess.Describe(source, field),
                    PrefabFieldAccess.Describe(target, field));
                Assert.True(PrefabFieldAccess.TrySet(target, captured, out string setError), setError);
            }

            Assert.Equal("1,0.5,0.25,1", PrefabFieldAccess.Describe(source, "Color"));
            Assert.Equal("10,20.5", PrefabFieldAccess.Describe(source, "Position"));
            Assert.Equal("1,-2", PrefabFieldAccess.Describe(source, "Velocity"));
            Assert.Equal("7", PrefabFieldAccess.Describe(source, "Layer"));
            Assert.Equal("False", PrefabFieldAccess.Describe(source, "Active"));
            Assert.Equal("Source", PrefabFieldAccess.Describe(source, "Name"));
            Assert.Equal("45.5", PrefabFieldAccess.Describe(source, "Rotation"));
            Assert.Equal("Circle", PrefabFieldAccess.Describe(source, "Shape"));

            Assert.Null(PrefabFieldAccess.Capture(null, "Name"));
            Assert.Null(PrefabFieldAccess.Capture(source, "Unknown"));
            Assert.Equal("<unknown>", PrefabFieldAccess.Describe(null, "Name"));
            Assert.Equal("<unknown>", PrefabFieldAccess.Describe(source, "Unknown"));
            Assert.False(PrefabFieldAccess.TryCopyField(source, new SceneObject(), "Unknown"));
            Assert.False(PrefabFieldAccess.TryCopyField(null, new SceneObject(), "Name"));
            Assert.False(PrefabFieldAccess.TryCopyField(source, null, "Name"));
            Assert.False(PrefabFieldAccess.TrySet(null, PrefabOverride.SetString(1, "Name", "x"), out string error));
            Assert.Equal("Target and override are required.", error);
            Assert.False(PrefabFieldAccess.TrySet(source, null, out error));
            Assert.Equal("Target and override are required.", error);
            Assert.False(PrefabFieldAccess.TrySet(source, PrefabOverride.SetString(1, "Shape", "Nope"), out error));
            Assert.Contains("Invalid shape: Nope", error);
            Assert.False(PrefabFieldAccess.TrySet(source, PrefabOverride.SetFloat(1, "Unknown", 1f), out error));
            Assert.Equal("Unknown field.", error);
        }

        /// <summary>
        /// Tests that prefab instance overrides and revert cover failure branches
        /// </summary>
        [Fact]
        public void PrefabInstanceOverrides_AndRevert_CoverFailureBranches()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            Assert.True(library.Register(CreateEnemyPrefab(), out string error), error);
            SceneDocument scene = new SceneDocument { NextId = 10 };

            Assert.False(library.TryInstantiate("enemy", null, new Vector2F(0f, 0f), out _,
                out error));
            Assert.Equal("Target scene is null.", error);
            Assert.False(library.TryInstantiate("missing", scene, new Vector2F(0f, 0f), out _,
                out error));
            Assert.Contains("Prefab not found: missing", error);

            // variantPrefabId takes precedence over the missing base id argument.
            Assert.True(library.TryInstantiate("missing", scene, new Vector2F(100f, 200f),
                out ScenePrefabInstance instance, out error, "Named", "enemy"), error);
            Assert.Equal("enemy", instance.PrefabId);
            Assert.Equal(1, instance.InstanceId);
            Assert.Equal("Named", scene.FindObject(instance.RootObjectId).Name);
            Assert.Equal(new Vector2F(100f, 200f), scene.FindObject(instance.RootObjectId).Position);
            Assert.Equal(new Vector2F(130f, 200f), scene.FindObject(instance.LocalToSceneId[2]).Position);

            Assert.False(library.SetInstanceOverride(999, PrefabOverride.SetFloat(1, "Rotation", 1f), scene,
                out error));
            Assert.Equal("Instance not found: 999", error);
            Assert.False(library.SetInstanceOverride(instance.InstanceId, null, scene, out error));
            Assert.Equal("Scene and override are required.", error);
            Assert.False(library.SetInstanceOverride(instance.InstanceId,
                PrefabOverride.SetFloat(1, "Rotation", 1f), null, out error));
            Assert.Equal("Scene and override are required.", error);
            Assert.False(library.SetInstanceOverride(instance.InstanceId,
                PrefabOverride.SetFloat(99, "Rotation", 1f), scene, out error));
            Assert.Equal("Instance entity mapping not found: 99", error);
            Assert.False(library.SetInstanceOverride(instance.InstanceId,
                PrefabOverride.SetFloat(1, "Bogus", 1f), scene, out error));
            Assert.Equal("Unknown field.", error);
            Assert.False(library.SetInstanceOverride(instance.InstanceId,
                PrefabOverride.SetString(1, "Shape", "NotAShape"), scene, out error));
            Assert.Contains("Invalid shape", error);

            Assert.True(library.SetInstanceOverride(instance.InstanceId,
                PrefabOverride.SetFloat(1, "Rotation", 45f), scene, out error), error);
            int overrideCount = instance.Overrides.Count;
            Assert.True(library.SetInstanceOverride(instance.InstanceId,
                PrefabOverride.SetFloat(1, "Rotation", 90f), scene, out error), error);
            Assert.Equal(overrideCount, instance.Overrides.Count);
            Assert.Equal(90f, scene.FindObject(instance.RootObjectId).Rotation);

            Assert.False(library.SetInstanceOverride(instance.InstanceId, PrefabOverride.Remove(1), scene,
                out error));
            Assert.Equal("Cannot remove the prefab instance root entity.", error);
            Assert.False(library.SetInstanceOverride(instance.InstanceId, PrefabOverride.Remove(88), scene,
                out error));
            Assert.Contains("mapping not found", error);

            int childSceneId = instance.LocalToSceneId[2];
            Assert.True(library.SetInstanceOverride(instance.InstanceId, PrefabOverride.Remove(2), scene,
                out error), error);
            Assert.Null(scene.FindObject(childSceneId));
            List<PrefabDiagnostic> diagnostics = new List<PrefabDiagnostic>();
            Assert.Equal(1, library.ReapplyAll(scene, diagnostics));
            Assert.Contains(diagnostics, d =>
                d.Kind == PrefabDiagnosticKind.MissingInstanceEntity && d.EntityLocalId == 2);

            Assert.False(library.SetInstanceOverride(instance.InstanceId, PrefabOverride.Add(null), scene,
                out error));
            Assert.Equal("Added entity requires positive local id and payload.", error);
            Assert.True(library.SetInstanceOverride(instance.InstanceId, new PrefabOverride
            {
                Kind = PrefabOverrideKind.AddEntity,
                EntityLocalId = 5,
                AddedEntity = new SceneObject { Id = 777, Name = "Turret" }
            }, scene, out error), error);
            Assert.True(instance.LocalToSceneId.TryGetValue(5, out int turretSceneId));
            Assert.NotEqual(777, turretSceneId);
            Assert.Equal("Turret", scene.FindObject(turretSceneId).Name);
            Assert.True(library.SetInstanceOverride(instance.InstanceId, PrefabOverride.Remove(5), scene,
                out error), error);
            Assert.Null(scene.FindObject(turretSceneId));

            SceneDocument revertScene = new SceneDocument();
            Assert.True(library.TryInstantiate("enemy", revertScene, new Vector2F(0f, 0f),
                out ScenePrefabInstance revertInstance, out error), error);
            Assert.True(library.SetInstanceOverride(revertInstance.InstanceId,
                PrefabOverride.SetString(1, "Name", "Custom"), revertScene, out error), error);
            Assert.Equal("Custom", revertScene.FindObject(revertInstance.RootObjectId).Name);
            Assert.False(library.RevertInstanceOverride(999, 1, "Name", revertScene));
            Assert.False(library.RevertInstanceOverride(revertInstance.InstanceId, 1, "Name", null));
            Assert.False(library.RevertInstanceOverride(revertInstance.InstanceId, 1, "Rotation", revertScene));
            Assert.True(library.RevertInstanceOverride(revertInstance.InstanceId, 1, "Name", revertScene));
            Assert.Equal("Enemy", revertScene.FindObject(revertInstance.RootObjectId).Name);

            Assert.True(library.SetInstanceOverride(revertInstance.InstanceId,
                PrefabOverride.SetFloat(1, "Rotation", 30f), revertScene, out error), error);
            revertScene.Objects.Remove(revertScene.FindObject(revertInstance.RootObjectId));
            Assert.False(library.RevertInstanceOverride(revertInstance.InstanceId, 1, "Rotation", revertScene));
            Assert.DoesNotContain(revertInstance.Overrides, o => o.Field == "Rotation");

            Assert.True(library.SetInstanceOverride(revertInstance.InstanceId,
                PrefabOverride.SetFloat(2, "Rotation", 20f), revertScene, out error), error);
            revertInstance.LocalToSceneId.Remove(2);
            Assert.False(library.RevertInstanceOverride(revertInstance.InstanceId, 2, "Rotation", revertScene));
            Assert.DoesNotContain(revertInstance.Overrides, o => o.Field == "Rotation");

            SceneDocument unlinkScene = new SceneDocument();
            Assert.True(library.TryInstantiate("enemy", unlinkScene, new Vector2F(0f, 0f),
                out ScenePrefabInstance unlinkedInstance, out error), error);
            Assert.True(library.SetInstanceOverride(unlinkedInstance.InstanceId,
                PrefabOverride.SetString(1, "Name", "Temporary"), unlinkScene, out error), error);
            Assert.True(library.Unregister("enemy"));
            Assert.False(library.RevertInstanceOverride(unlinkedInstance.InstanceId, 1, "Name", unlinkScene));
            Assert.DoesNotContain(unlinkedInstance.Overrides, o => o.Field == "Name");
        }

        /// <summary>
        /// Tests that prefab reapply unlink pooling and diff cover edge branches
        /// </summary>
        [Fact]
        public void PrefabReapplyUnlinkPoolingAndDiff_CoverEdgeBranches()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            Assert.Equal(0, library.ReapplyAll(null));
            Assert.Equal(0, library.ReapplyPrefab("enemy", null));
            Assert.False(library.Despawn(1, null));
            Assert.False(library.UnlinkInstance(99));

            Assert.True(library.Register(CreateEnemyPrefab("enemy"), out string error), error);
            Assert.Equal(0, library.ReapplyPrefab(null, new SceneDocument()));
            Assert.Equal(0, library.ReapplyPrefab(string.Empty, new SceneDocument()));
            Assert.Equal(0, library.ReapplyPrefab("missing", new SceneDocument()));

            SceneDocument scene = new SceneDocument();
            Assert.True(library.TryInstantiate("enemy", scene, new Vector2F(0f, 0f),
                out ScenePrefabInstance first, out error), error);
            Assert.True(library.Despawn(first.InstanceId, scene));
            Assert.False(library.Despawn(first.InstanceId, scene));
            Assert.False(library.Despawn(999, scene));
            Assert.Equal(1, library.PooledCount);
            Assert.True(library.Unregister("enemy"));
            Assert.True(library.UnlinkInstance(first.InstanceId));
            Assert.False(library.UnlinkInstance(first.InstanceId));
            Assert.Empty(library.Instances);

            // Spawn failure with a pooled instance clears the stale pooled mapping.
            ScenePrefabLibrary poolLibrary = new ScenePrefabLibrary();
            Assert.True(poolLibrary.Register(CreateEnemyPrefab("pooled"), out error), error);
            SceneDocument poolScene = new SceneDocument();
            Assert.True(poolLibrary.TryInstantiate("pooled", poolScene, new Vector2F(0f, 0f),
                out ScenePrefabInstance pooledInstance, out error), error);
            Assert.True(poolLibrary.Despawn(pooledInstance.InstanceId, poolScene));
            Assert.Equal(1, poolLibrary.PooledCount);
            Assert.False(poolLibrary.Spawn("pooled", null, new Vector2F(0f, 0f), out ScenePrefabInstance failed,
                out error));
            Assert.Null(failed);
            Assert.Equal("Target scene is null.", error);
            Assert.Equal(0, poolLibrary.PooledCount);
            Assert.Empty(poolLibrary.Instances);

            Assert.True(poolLibrary.TryInstantiate("pooled", poolScene, new Vector2F(0f, 0f),
                out pooledInstance, out error), error);
            Assert.True(poolLibrary.Despawn(pooledInstance.InstanceId, poolScene));
            Assert.Equal(1, poolLibrary.PooledCount);
            Assert.False(poolLibrary.Spawn("missing", poolScene, new Vector2F(0f, 0f), out failed, out error));
            Assert.Equal("Prefab not found: missing", error);
            Assert.Equal(0, poolLibrary.PooledCount);
            Assert.Empty(poolLibrary.Instances);

            // Reusing a pooled instance with a different structure removes obsolete mappings and remaps new ones.
            ScenePrefabLibrary reuseLibrary = new ScenePrefabLibrary();
            Assert.True(reuseLibrary.Register(CreateEnemyPrefab("p"), out error), error);
            SceneDocument reuseScene = new SceneDocument();
            Assert.True(reuseLibrary.TryInstantiate("p", reuseScene, new Vector2F(0f, 0f),
                out ScenePrefabInstance reused, out error), error);
            int originalInstanceId = reused.InstanceId;
            Assert.True(reuseLibrary.Despawn(reused.InstanceId, reuseScene));

            ScenePrefab q = new ScenePrefab
            {
                Id = "q",
                RootLocalId = 1,
                Objects =
                {
                    new SceneObject { Id = 1, Name = "QRoot", Position = new Vector2F(5f, 5f) },
                    new SceneObject
                    {
                        Id = 3,
                        Name = "QChild",
                        Position = new Vector2F(15f, 5f),
                        Behaviors =
                        {
                            new SceneBehavior
                            {
                                Kind = SceneBehaviorKind.TriggerActions,
                                TargetObjectId = 1,
                                Actions = { new SceneAction { TargetObjectId = 1 } }
                            }
                        }
                    }
                }
            };
            Assert.True(reuseLibrary.Register(q, out error), error);
            Assert.True(reuseLibrary.Spawn("q", reuseScene, new Vector2F(10f, 20f), out ScenePrefabInstance qInstance,
                out error), error);
            Assert.Equal(originalInstanceId, qInstance.InstanceId);
            Assert.Equal("q", qInstance.PrefabId);
            Assert.False(qInstance.Despawned);
            Assert.Equal(2, reuseScene.Objects.Count);
            Assert.True(qInstance.LocalToSceneId.ContainsKey(1));
            Assert.True(qInstance.LocalToSceneId.ContainsKey(3));
            Assert.False(qInstance.LocalToSceneId.ContainsKey(2));
            SceneObject qRoot = reuseScene.FindObject(qInstance.RootObjectId);
            Assert.Equal(new Vector2F(10f, 20f), qRoot.Position);
            SceneObject qChild = reuseScene.FindObject(qInstance.LocalToSceneId[3]);
            Assert.Equal(new Vector2F(20f, 20f), qChild.Position);
            Assert.Equal(qInstance.RootObjectId, qChild.Behaviors[0].TargetObjectId);
            Assert.Equal(qInstance.RootObjectId, qChild.Behaviors[0].Actions[0].TargetObjectId);

            // Reapply reports missing prefab diagnostics when registrations disappear.
            ScenePrefabLibrary diagLibrary = new ScenePrefabLibrary();
            Assert.True(diagLibrary.Register(CreateEnemyPrefab("gone"), out error), error);
            SceneDocument diagScene = new SceneDocument();
            Assert.True(diagLibrary.TryInstantiate("gone", diagScene, new Vector2F(0f, 0f), out _, out error),
                error);
            Assert.True(diagLibrary.Unregister("gone"));
            List<PrefabDiagnostic> diagnostics = new List<PrefabDiagnostic>();
            Assert.Equal(0, diagLibrary.ReapplyAll(diagScene, diagnostics));
            Assert.Contains(diagnostics, d =>
                d.Kind == PrefabDiagnosticKind.MissingBasePrefab && d.PrefabId == "gone");
            diagnostics.Clear();
            Assert.Equal(0, diagLibrary.ReapplyPrefab("gone", diagScene, diagnostics));
            Assert.Contains(diagnostics, d =>
                d.Kind == PrefabDiagnosticKind.MissingBasePrefab && d.PrefabId == "gone");
            Assert.Contains(diagnostics, d => !string.IsNullOrEmpty(d.Message));

            ScenePrefabLibrary diffLibrary = new ScenePrefabLibrary();
            Assert.True(diffLibrary.Register(CreateEnemyPrefab("diff"), out error), error);
            Assert.True(diffLibrary.TryResolve("diff", out ResolvedPrefab left, out error), error);
            Assert.Empty(ScenePrefabLibrary.Diff(null, null));
            Assert.Single(ScenePrefabLibrary.Diff(left, null));
            Assert.Single(ScenePrefabLibrary.Diff(null, left));
            Assert.Equal("Prefab missing on one side.", ScenePrefabLibrary.Diff(left, null)[0]);

            ResolvedPrefab right = new ResolvedPrefab();
            right.Objects.Add(new SceneObject { Id = 1, Name = "Changed" });
            right.Objects.Add(new SceneObject { Id = 5, Name = "Added" });
            List<string> diff = ScenePrefabLibrary.Diff(left, right);
            Assert.Contains(diff, line => line.Contains("#1.Name"));
            Assert.Contains(diff, line => line.Contains("#2: removed"));
            Assert.Contains(diff, line => line.Contains("#5: added"));
            List<string> reverse = ScenePrefabLibrary.Diff(right, left);
            Assert.Contains(reverse, line => line.Contains("#2: added"));
            Assert.Contains(reverse, line => line.Contains("#5: removed"));
        }

        /// <summary>
        /// Tests that tile set definitions clones rules and validation edge cases
        /// </summary>
        [Fact]
        public void TileSet_DefinitionsClonesRulesAndValidation_EdgeCases()
        {
            TileData data = new TileData
            {
                Cost = 3,
                Damage = 1.5f,
                Surface = "grass",
                SpawnId = "spawn",
                Interaction = "use",
                AudioClip = "step",
                Tags = { "a", "b" }
            };
            TileData dataClone = data.Clone();
            Assert.NotSame(data, dataClone);
            Assert.NotSame(data.Tags, dataClone.Tags);
            Assert.Equal(2, dataClone.Tags.Count);
            dataClone.Tags.Add("c");
            Assert.Equal(2, data.Tags.Count);
            Assert.Equal("spawn", dataClone.SpawnId);
            data.Tags = null;
            Assert.Empty(data.Clone().Tags);

            TileFrame frame = new TileFrame { TileId = 4, Duration = 0.2f };
            TileFrame frameClone = frame.Clone();
            Assert.NotSame(frame, frameClone);
            Assert.Equal(4, frameClone.TileId);
            Assert.Equal(0.2f, frameClone.Duration);
            TileVariant variant = new TileVariant { TileId = 8, Weight = 2f };
            TileVariant variantClone = variant.Clone();
            Assert.NotSame(variant, variantClone);
            Assert.Equal(8, variantClone.TileId);
            Assert.Equal(2f, variantClone.Weight);

            TileDefinition definition = new TileDefinition
            {
                Id = 1,
                Name = "Dirt",
                Column = 2,
                Row = 3,
                Tags = { "ground" },
                TerrainId = 4,
                Solid = true,
                OneWay = true,
                Friction = 0.9f,
                Restitution = 0.05f,
                Data = data,
                Weight = 3f,
                AnimationFrames = { new TileFrame { TileId = 2, Duration = 0.5f } },
                AnimateSynchronized = false,
                Variants = { new TileVariant { TileId = 3, Weight = 5f } }
            };
            TileDefinition definitionClone = definition.Clone();
            Assert.NotSame(definition, definitionClone);
            Assert.NotSame(definition.Data, definitionClone.Data);
            Assert.NotSame(definition.AnimationFrames, definitionClone.AnimationFrames);
            Assert.NotSame(definition.Variants, definitionClone.Variants);
            Assert.NotSame(definition.AnimationFrames[0], definitionClone.AnimationFrames[0]);
            Assert.NotSame(definition.Variants[0], definitionClone.Variants[0]);
            Assert.Equal("Dirt", definitionClone.Name);
            Assert.True(definitionClone.Solid);
            Assert.True(definitionClone.OneWay);
            Assert.Equal(4, definitionClone.TerrainId);
            Assert.False(definitionClone.AnimateSynchronized);
            Assert.Equal(2, definitionClone.AnimationFrames[0].TileId);
            Assert.Equal(3, definitionClone.Variants[0].TileId);

            definition.Tags = null;
            definition.Data = null;
            definition.AnimationFrames = null;
            definition.Variants = null;
            TileDefinition nullParts = definition.Clone();
            Assert.NotNull(nullParts.Tags);
            Assert.Empty(nullParts.Tags);
            Assert.NotNull(nullParts.Data);
            Assert.NotNull(nullParts.AnimationFrames);
            Assert.Empty(nullParts.AnimationFrames);
            Assert.NotNull(nullParts.Variants);
            Assert.Empty(nullParts.Variants);

            TileAutotileRule rule = new TileAutotileRule { TerrainId = 2 };
            rule.SetMask(17, 5);
            rule.SetMask(-1, 9);
            Assert.Equal(5, rule.MaskToTileIds[1]);
            Assert.Equal(9, rule.MaskToTileIds[15]);
            TileAutotileRule ruleClone = rule.Clone();
            Assert.NotSame(rule, ruleClone);
            Assert.Equal(2, ruleClone.TerrainId);
            Assert.Equal(5, ruleClone.MaskToTileIds[1]);
            ruleClone.MaskToTileIds[1] = 77;
            Assert.Equal(5, rule.MaskToTileIds[1]);

            TileSet set = new TileSet
            {
                Columns = 4,
                Rows = 4,
                TileWidth = 16,
                TileHeight = 24,
                Margin = 2,
                Spacing = 3
            };
            Assert.False(set.RegisterTile(null, out string error));
            Assert.Equal("Tile requires a positive id.", error);
            Assert.False(set.RegisterTile(new TileDefinition { Id = 0, Column = 0, Row = 0 }, out error));
            Assert.Contains("positive id", error);
            Assert.False(set.RegisterTile(new TileDefinition { Id = 1, Column = -1, Row = 0 }, out error));
            Assert.Contains("out of range", error);
            Assert.False(set.RegisterTile(new TileDefinition { Id = 1, Column = 4, Row = 0 }, out error));
            Assert.False(set.RegisterTile(new TileDefinition { Id = 1, Column = 0, Row = 4 }, out error));
            Assert.Null(set.Find(1));
            Assert.Null(set.GetDefinition(1));

            TileDefinition first = new TileDefinition { Id = 1, Name = "First", Column = 1, Row = 2 };
            Assert.True(set.RegisterTile(first, out error), error);
            first.Name = "MutatedInput";
            Assert.Equal("First", set.Find(1).Name);
            TileDefinition fetched = set.Find(1);
            fetched.Name = "MutatedFetch";
            Assert.Equal("First", set.Find(1).Name);
            Assert.Same(set.GetDefinition(1), set.GetDefinition(1));
            Assert.Equal("First", set.GetDefinition(1).Name);

            TileDefinition second = new TileDefinition { Id = 2, Name = "Second", Column = 0, Row = 0 };
            Assert.True(set.RegisterTile(second, out error), error);
            TileDefinition replacement = new TileDefinition { Id = 1, Name = "Replaced", Column = 3, Row = 3 };
            Assert.True(set.RegisterTile(replacement, out error), error);
            Assert.Equal(2, set.Tiles.Count);
            Assert.Equal(1, set.Tiles[0].Id);
            Assert.Equal("Replaced", set.Tiles[0].Name);
            Assert.Equal("Replaced", set.Find(1).Name);
            Assert.Equal(2, set.Tiles[1].Id);

            Assert.True(set.TryGetSourceRect(2, out TileSourceRect rect));
            Assert.Equal(2, rect.X);
            Assert.Equal(2, rect.Y);
            Assert.Equal(16, rect.Width);
            Assert.Equal(24, rect.Height);
            Assert.True(set.TryGetSourceRect(1, out rect));
            Assert.Equal(2 + 3 * (16 + 3), rect.X);
            Assert.Equal(2 + 3 * (24 + 3), rect.Y);
            Assert.False(set.TryGetSourceRect(99, out TileSourceRect missingRect));
            Assert.Equal(0, missingRect.X);
            Assert.Equal(0, missingRect.Width);

            set.ReplaceAtlas(null, 0, -5);
            Assert.Equal(string.Empty, set.TexturePath);
            Assert.Equal(1, set.Columns);
            Assert.Equal(1, set.Rows);
            Assert.NotNull(set.Find(2));

            set.RegisterTerrainRule(null);
            Assert.Empty(set.TerrainRules);
            set.ReplaceAtlas("atlas.png", 4, 4);
            TileAutotileRule terrainRule = new TileAutotileRule { TerrainId = 3 };
            terrainRule.SetMask(1, 10);
            set.RegisterTerrainRule(terrainRule);
            Assert.Single(set.TerrainRules);
            TileAutotileRule terrainReplacement = new TileAutotileRule { TerrainId = 3 };
            terrainReplacement.SetMask(1, 11);
            set.RegisterTerrainRule(terrainReplacement);
            Assert.Single(set.TerrainRules);
            Assert.Equal(11, set.GetTerrainRule(3).MaskToTileIds[1]);
            Assert.Null(set.GetTerrainRule(99));

            TileSet clone = set.Clone();
            Assert.Equal(set.Id, clone.Id);
            Assert.Equal(set.Name, clone.Name);
            Assert.Equal(set.TileWidth, clone.TileWidth);
            Assert.Equal(set.TileHeight, clone.TileHeight);
            Assert.Equal(2, clone.Tiles.Count);
            Assert.Equal("Replaced", clone.Find(1).Name);
            Assert.Single(clone.TerrainRules);
            Assert.Equal(11, clone.GetTerrainRule(3).MaskToTileIds[1]);
            Assert.NotSame(set.GetDefinition(1), clone.GetDefinition(1));
        }

        /// <summary>
        /// Tests that tile cells and tile map sparse queries cover bounds dirtiness and tags
        /// </summary>
        [Fact]
        public void TileCellsAndTileMapSparseQueries_CoverBoundsDirtinessAndTags()
        {
            TileCell empty = TileCell.Create(-5, rotation: 450);
            Assert.True(empty.IsEmpty);
            Assert.Equal(0, empty.TileId);
            Assert.Equal(90, empty.Rotation);
            Assert.Equal(TileCell.Empty, default(TileCell));
            Assert.True(TileCell.Empty == default(TileCell));
            Assert.False(TileCell.Empty != default(TileCell));

            TileCell cell = TileCell.Create(2, true, false, -90);
            Assert.Equal(270, cell.Rotation);
            Assert.True(cell.FlipX);
            Assert.False(cell.FlipY);
            Assert.Equal(180, TileCell.Create(2, rotation: 180).Rotation);
            TileCell other = TileCell.Create(2, true, false, 270);
            Assert.True(cell.Equals(other));
            Assert.True(cell.Equals((object)other));
            Assert.False(cell.Equals("not-a-cell"));
            Assert.Equal(cell.GetHashCode(), other.GetHashCode());
            Assert.False(cell.Equals(TileCell.Create(2, false, false, 270)));

            TileChunkPosition positionA = new TileChunkPosition(1, 2, 3);
            TileChunkPosition positionB = new TileChunkPosition(1, 2, 3);
            Assert.True(positionA.Equals(positionB));
            Assert.True(positionA.Equals((object)positionB));
            Assert.False(positionA.Equals("x"));
            Assert.Equal(positionA.GetHashCode(), positionB.GetHashCode());
            Assert.False(positionA.Equals(new TileChunkPosition(2, 2, 3)));

            Assert.Equal(-1, TileMap.FloorDiv(-4, 4));
            Assert.Equal(0, TileMap.PositiveMod(-4, 4));
            Assert.Equal(-2, TileMap.FloorDiv(-5, 4));
            Assert.Equal(3, TileMap.PositiveMod(-5, 4));
            Assert.Equal(2, TileMap.FloorDiv(9, 4));
            Assert.Equal(1, TileMap.PositiveMod(9, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => TileMap.FloorDiv(1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => TileMap.FloorDiv(1, -2));
            Assert.Throws<ArgumentOutOfRangeException>(() => TileMap.PositiveMod(1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => TileMap.PositiveMod(1, -1));

            TileMap defaults = new TileMap();
            Assert.Equal("TileMap", defaults.Name);
            Assert.NotNull(defaults.TileSet);
            Assert.Equal(TileMapOrientation.Orthogonal, defaults.Orientation);
            Assert.Equal(16, defaults.ChunkSize);
            Assert.Equal(1337, defaults.Seed);
            Assert.Equal(0, defaults.Revision);
            Assert.Empty(defaults.Layers);

            TileMap map = new TileMap { ChunkSize = 16 };
            Assert.Equal(16, map.EffectiveChunkSize);

            // Keep the real map setup explicit after the default checks above.
            map = new TileMap { ChunkSize = 0 };
            Assert.Equal(1, map.EffectiveChunkSize);
            map.ChunkSize = -10;
            Assert.Equal(1, map.EffectiveChunkSize);
            map.ChunkSize = 300;
            Assert.Equal(256, map.EffectiveChunkSize);
            map.ChunkSize = 4;
            Assert.Equal(4, map.EffectiveChunkSize);
            map.CellToChunk(-1, 17, out int cx, out int cy, out int lx, out int ly);
            Assert.Equal(-1, cx);
            Assert.Equal(4, cy);
            Assert.Equal(3, lx);
            Assert.Equal(1, ly);
            Assert.Null(map.GetLayer(-1));
            Assert.Null(map.GetLayer(0));
            Assert.Equal(0, map.GetLoadedChunkCount(0));
            Assert.False(map.RemoveLayer(-1));
            Assert.False(map.RemoveLayer(0));
            Assert.False(map.SetTile(0, 0, 0, 1));
            Assert.True(map.GetTile(0, 0, 0).IsEmpty);
            Assert.False(map.HasTile(0, 0, 0));
            Assert.False(map.EraseTile(0, 0, 0));
            Assert.Null(map.GetTileData(0, 0, 0));
            Assert.Null(map.GetTileDefinition(0, 0, 0));

            int layer = map.AddLayer("  ", 5, false, -2f);
            Assert.Equal(0, layer);
            Assert.Equal(1, map.Revision);
            TileLayer added = map.GetLayer(0);
            Assert.Equal("Layer", added.Name);
            Assert.Equal(5, added.Order);
            Assert.False(added.Visible);
            Assert.Equal(0f, added.Opacity);
            int clampedOpacityLayer = map.AddLayer("High", opacity: 3f);
            Assert.Equal(1f, map.GetLayer(clampedOpacityLayer).Opacity);
            Assert.Equal(2, map.Layers.Count);
            Assert.True(map.RemoveLayer(clampedOpacityLayer));
            Assert.Equal(1, map.Layers.Count);

            int revisionBefore = map.Revision;
            Assert.True(map.SetTile(0, 3, 0, 2, flipX: true, flipY: true, rotation: -90, applyAutotile: false));
            Assert.Equal(revisionBefore + 1, map.Revision);
            Assert.False(map.SetTile(0, 3, 0, TileCell.Create(2, true, true, 270), false));
            Assert.Equal(1, map.GetLoadedChunkCount(0));
            Assert.Contains(new TileChunkPosition(0, 0, 0), map.DirtyChunks);
            Assert.Contains(new TileChunkPosition(0, 1, 0), map.DirtyChunks);
            Assert.Contains(new TileChunkPosition(0, 0, -1), map.DirtyChunks);
            Assert.DoesNotContain(new TileChunkPosition(0, -1, 0), map.DirtyChunks);
            TileCell stored = map.GetTile(0, 3, 0);
            Assert.Equal(2, stored.TileId);
            Assert.True(stored.FlipX);
            Assert.True(stored.FlipY);
            Assert.Equal(270, stored.Rotation);

            Assert.True(map.EraseTile(0, 3, 0, false));
            Assert.Equal(0, map.GetLoadedChunkCount(0));
            Assert.False(map.EraseTile(0, 3, 0, false));

            List<TileChunkPosition> consumed = new List<TileChunkPosition>();
            map.ConsumeDirtyChunks(consumed);
            Assert.NotEmpty(consumed);
            Assert.Equal(0, map.DirtyChunkCount);
            map.ConsumeDirtyChunks(consumed);
            int consumedCount = consumed.Count;
            map.ConsumeDirtyChunks(consumed);
            Assert.Equal(consumedCount, consumed.Count);

            map.SetTile(0, 5, 5, 1, applyAutotile: false);
            int removedLayer = map.AddLayer("RemoveMe");
            map.SetTile(removedLayer, 0, 0, 2, applyAutotile: false);
            map.ConsumeDirtyChunks(null);
            Assert.True(map.RemoveLayer(removedLayer));
            Assert.Contains(new TileChunkPosition(removedLayer, 0, 0), map.DirtyChunks);
            Assert.Equal(1, map.Layers.Count);
            map.ConsumeDirtyChunks(null);
            Assert.Equal(0, map.DirtyChunkCount);
            map.SetTile(0, 5, 5, 1, applyAutotile: false);
            map.Clear();
            Assert.Equal(1, map.Layers.Count);
            Assert.Equal(0, map.GetLoadedChunkCount(0));
            Assert.Contains(new TileChunkPosition(0, 1, 1), map.DirtyChunks);

            // Data queries, tags, null tilesets and null definitions.
            TileSet dataSet = new TileSet { Columns = 4, Rows = 4 };
            Assert.True(dataSet.RegisterTile(new TileDefinition
            {
                Id = 1, Name = "Tagged", Column = 0, Row = 0,
                Tags = { "Wall", "Solid" },
                Data = new TileData { Cost = 9, Tags = { "t" } }
            }, out string error), error);
            Assert.True(dataSet.RegisterTile(new TileDefinition { Id = 2, Name = "Plain", Column = 1, Row = 0 },
                out error), error);
            TileMap dataMap = new TileMap { TileSet = dataSet, ChunkSize = 4 };
            dataMap.AddLayer("A");
            dataMap.AddLayer("B");
            dataMap.SetTile(0, 0, 0, 1, applyAutotile: false);
            dataMap.SetTile(1, 1, 0, 1, applyAutotile: false);
            dataMap.SetTile(0, 2, 0, 2, applyAutotile: false);
            dataMap.SetTile(0, 3, 0, 99, applyAutotile: false);

            Assert.Equal(9, dataMap.GetTileData(0, 0, 0).Cost);
            Assert.NotNull(dataMap.GetTileDefinition(0, 0, 0));
            Assert.Empty(dataMap.GetTileDefinition(0, 2, 0).Data.Tags);
            Assert.Null(dataMap.GetTileDefinition(0, 99, 99));
            Assert.Null(dataMap.GetTileData(0, 3, 0));
            dataSet.GetDefinition(1).Data = null;
            Assert.Null(dataMap.GetTileData(0, 0, 0));
            Assert.Null(dataMap.GetTileData(1, 100, 100));

            Assert.Empty(dataMap.FindTilesByTag(-1, " "));
            Assert.Empty(dataMap.FindTilesByTag(-1, "wall", 0));
            Assert.Empty(dataMap.FindTilesByTag(-1, "wall", -1));
            List<TileCellView> allWalls = dataMap.FindTilesByTag(-1, "wall");
            Assert.Equal(2, allWalls.Count);
            Assert.Single(dataMap.FindTilesByTag(0, "WALL"));
            Assert.Single(dataMap.FindTilesByTag(1, "SOLID"));
            Assert.Empty(dataMap.FindTilesByTag(5, "wall"));
            Assert.Single(dataMap.FindTilesByTag(-1, "wall", 1));
            Assert.Empty(dataMap.FindTilesByTag(-1, "none"));

            dataSet.GetDefinition(1).Tags = null;
            Assert.Empty(dataMap.FindTilesByTag(-1, "wall"));
            dataMap.TileSet = null;
            Assert.Empty(dataMap.FindTilesByTag(-1, "wall"));
            dataMap.SetTile(0, 0, 0, 1, applyAutotile: false);
            Assert.Null(dataMap.GetTileData(0, 0, 0));
            Assert.Null(dataMap.GetTileDefinition(0, 0, 0));
        }

        /// <summary>
        /// Tests that tile map visual resolution and orientations cover deterministic edge cases
        /// </summary>
        [Fact]
        public void TileMapVisualResolutionAndOrientations_CoverDeterministicEdgeCases()
        {
            TileSet set = new TileSet { Columns = 4, Rows = 4, TileWidth = 32, TileHeight = 32 };
            Assert.True(set.RegisterTile(new TileDefinition { Id = 1, Column = 0, Row = 0 }, out string e), e);
            Assert.True(set.RegisterTile(new TileDefinition { Id = 2, Column = 1, Row = 0 }, out e), e);
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 3, Column = 2, Row = 0,
                Variants = { new TileVariant { TileId = 1, Weight = 1f } }
            }, out e), e);
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 4, Column = 3, Row = 0,
                AnimateSynchronized = true,
                AnimationFrames =
                {
                    new TileFrame { TileId = 1, Duration = 0f },
                    new TileFrame { TileId = 2, Duration = 0f }
                }
            }, out e), e);
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 5, Column = 0, Row = 1,
                AnimateSynchronized = false,
                AnimationFrames =
                {
                    new TileFrame { TileId = 1, Duration = 0.25f },
                    new TileFrame { TileId = 2, Duration = 0.25f }
                }
            }, out e), e);
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 6, Column = 1, Row = 1,
                Variants = { new TileVariant { TileId = 999, Weight = 1f } }
            }, out e), e);
            Assert.True(set.RegisterTile(new TileDefinition
            {
                Id = 7, Column = 2, Row = 1,
                Variants = { new TileVariant { TileId = 1, Weight = -2f } }
            }, out e), e);

            TileMap map = new TileMap { TileSet = set, Seed = 42 };
            map.AddLayer("Ground");
            map.SetTile(0, 0, 0, 3, applyAutotile: false);
            map.SetTile(0, 1, 0, 4, applyAutotile: false);
            map.SetTile(0, 2, 0, 5, applyAutotile: false);
            map.SetTile(0, 3, 0, 6, applyAutotile: false);
            map.SetTile(0, 4, 0, 7, applyAutotile: false);
            map.SetTile(0, 5, 0, 99, applyAutotile: false);

            Assert.Equal(1, map.GetResolvedVisualTile(0, 0, 0, 0f).TileId);
            Assert.Equal(3, map.GetTile(0, 0, 0).TileId);

            Assert.Equal(1, map.GetResolvedVisualTile(0, 1, 0, 0f).TileId);
            Assert.Equal(2, map.GetResolvedVisualTile(0, 1, 0, 0.0015f).TileId);
            Assert.Equal(2, map.GetResolvedVisualTile(0, 1, 0, -0.0005f).TileId);

            TileCell unsyncA = map.GetResolvedVisualTile(0, 2, 0, 0.3f);
            TileCell unsyncB = map.GetResolvedVisualTile(0, 2, 0, 0.3f);
            Assert.Equal(unsyncA, unsyncB);
            Assert.Contains(unsyncA.TileId, new[] { 1, 2 });
            Assert.Contains(map.GetResolvedVisualTile(0, 2, 0, -5f).TileId, new[] { 1, 2 });
            Assert.Equal(5, map.GetTile(0, 2, 0).TileId);

            Assert.Equal(999, map.GetResolvedVisualTile(0, 3, 0).TileId);
            Assert.Equal(7, map.GetResolvedVisualTile(0, 4, 0).TileId);
            Assert.Equal(99, map.GetResolvedVisualTile(0, 5, 0).TileId);

            set.GetDefinition(2).Variants = null;
            set.GetDefinition(2).AnimationFrames = null;
            map.SetTile(0, 10, 0, 2, applyAutotile: false);
            Assert.Equal(2, map.GetResolvedVisualTile(0, 10, 0).TileId);

            TileMap nullSetMap = new TileMap { TileSet = null };
            nullSetMap.AddLayer("L");
            nullSetMap.SetTile(0, 0, 0, 1, applyAutotile: false);
            Assert.Equal(1, nullSetMap.GetResolvedVisualTile(0, 0, 0).TileId);
            Assert.True(map.GetResolvedVisualTile(-1, 0, 0).IsEmpty);

            TileMap orth = new TileMap
            {
                TileSet = new TileSet { TileWidth = 64, TileHeight = 32 },
                Origin = new Vector2F(10f, 20f)
            };
            Assert.Equal(new Vector2F(170f, 132f), orth.CellToWorldCenter(2, 3));
            Bounds2D orthBounds = orth.GetCellBounds(2, 3);
            Assert.Equal(new Vector2F(138f, 116f), orthBounds.Min);
            Assert.Equal(new Vector2F(202f, 148f), orthBounds.Max);
            orth.WorldToCell(new Vector2F(-1f, -1f), out int wx, out int wy);
            Assert.Equal((-1, -1), (wx, wy));
            orth.WorldToCell(new Vector2F(10f, 20f), out wx, out wy);
            Assert.Equal((0, 0), (wx, wy));

            TileMap iso = new TileMap
            {
                TileSet = orth.TileSet,
                Origin = orth.Origin,
                Orientation = TileMapOrientation.Isometric
            };
            Vector2F isoCenter = iso.CellToWorldCenter(2, 3);
            Assert.Equal(new Vector2F(-22f, 100f), isoCenter);
            Bounds2D isoBounds = iso.GetCellBounds(2, 3);
            Assert.Equal(new Vector2F(-54f, 84f), isoBounds.Min);
            Assert.Equal(new Vector2F(10f, 116f), isoBounds.Max);

            TileMap hex = new TileMap
            {
                TileSet = orth.TileSet,
                Origin = orth.Origin,
                Orientation = TileMapOrientation.Hex
            };
            Vector2F hexCenter = hex.CellToWorldCenter(2, 3);
            Assert.Equal(new Vector2F(234f, 92f), hexCenter);
            Bounds2D hexBounds = hex.GetCellBounds(2, 3);
            Assert.Equal(new Vector2F(202f, 76f), hexBounds.Min);
            Assert.Equal(new Vector2F(266f, 108f), hexBounds.Max);

            for (int x = -2; x <= 2; x++)
            {
                for (int y = -2; y <= 2; y++)
                {
                    Vector2F center = hex.CellToWorldCenter(x, y);
                    hex.WorldToCell(center, out int rx, out int ry);
                    Assert.Equal((x, y), (rx, ry));
                    Vector2F isoPoint = iso.CellToWorldCenter(x, y);
                    iso.WorldToCell(isoPoint, out rx, out ry);
                    Assert.Equal((x, y), (rx, ry));
                }
            }

            TileMap noTileSetOrth = new TileMap { TileSet = null };
            Assert.Equal(new Vector2F(16f, 16f), noTileSetOrth.CellToWorldCenter(0, 0));
            TileMap noTileSetIso = new TileMap { TileSet = null, Orientation = TileMapOrientation.Isometric };
            Assert.Equal(new Vector2F(0f, 0f), noTileSetIso.CellToWorldCenter(0, 0));
            TileMap noTileSetHex = new TileMap { TileSet = null, Orientation = TileMapOrientation.Hex };
            Assert.Equal(new Vector2F(0f, 0f), noTileSetHex.CellToWorldCenter(0, 0));
            Bounds2D fallbackBounds = noTileSetOrth.GetCellBounds(1, 2);
            Assert.Equal(new Vector2F(32f, 64f), fallbackBounds.Min);
            Assert.Equal(new Vector2F(64f, 96f), fallbackBounds.Max);

            TileMap queryMap = new TileMap { TileSet = set };
            queryMap.AddLayer("Visible");
            queryMap.SetTile(0, 0, 0, 3, applyAutotile: false);
            queryMap.SetTile(0, 5, 0, 3, applyAutotile: false);
            queryMap.SetTile(0, 0, 0, 4, applyAutotile: false);
            Bounds2D smallBounds = new Bounds2D(new Vector2F(0f, 0f), new Vector2F(32f, 32f));
            List<TileCellView> inBounds = queryMap.GetCellsInBounds(0, smallBounds, true, 0.0015f);
            Assert.Single(inBounds);
            Assert.Equal(2, inBounds[0].Cell.TileId);
            Assert.Empty(queryMap.GetCellsInBounds(-1, smallBounds));
            queryMap.GetLayer(0).Visible = false;
            Assert.Empty(queryMap.GetCellsInBounds(0, smallBounds, true));
            Assert.Single(queryMap.GetCellsInBounds(0, smallBounds, false));
        }

        /// <summary>
        /// Tests that tile map serialization covers malformed json escaping and defaults
        /// </summary>
        [Fact]
        public void TileMapSerialization_CoversMalformedJsonEscapingAndDefaults()
        {
            Assert.False(TileMap.TryDeserialize(null, new TileSet(), out TileMap map, out string error));
            Assert.Equal("Tile map JSON is empty.", error);
            Assert.Null(map);
            Assert.False(TileMap.TryDeserialize("   ", new TileSet(), out map, out error));
            Assert.Equal("Tile map JSON is empty.", error);
            Assert.False(TileMap.TryDeserialize("{", new TileSet(), out map, out error));
            Assert.False(string.IsNullOrEmpty(error));
            Assert.Null(map);

            Assert.True(TileMap.TryDeserialize("{}", null, out TileMap defaults, out error), error);
            Assert.Equal("TileMap", defaults.Name);
            Assert.Equal(TileMapOrientation.Orthogonal, defaults.Orientation);
            Assert.Equal(16, defaults.ChunkSize);
            Assert.Equal(1337, defaults.Seed);
            Assert.Equal(new Vector2F(0f, 0f), defaults.Origin);
            Assert.NotNull(defaults.TileSet);
            Assert.Equal(32, defaults.TileSet.TileWidth);
            Assert.Equal(32, defaults.TileSet.TileHeight);
            Assert.Empty(defaults.Layers);

            string coercions = "{\"Name\":\"Coerce\",\"Orientation\":2,\"ChunkSize\":999,\"Seed\":\"bad\"," +
                               "\"OriginX\":\"nope\",\"OriginY\":5.5,\"TileWidth\":0,\"TileHeight\":-4," +
                               "\"Layers\":\"not-an-array\"}";
            Assert.True(TileMap.TryDeserialize(coercions, null, out TileMap coerced, out error), error);
            Assert.Equal("Coerce", coerced.Name);
            Assert.Equal(TileMapOrientation.Hex, coerced.Orientation);
            Assert.Equal(256, coerced.ChunkSize);
            Assert.Equal(1337, coerced.Seed);
            Assert.Equal(0f, coerced.Origin.X);
            Assert.Equal(5.5f, coerced.Origin.Y);
            Assert.Equal(1, coerced.TileSet.TileWidth);
            Assert.Equal(1, coerced.TileSet.TileHeight);
            Assert.Empty(coerced.Layers);

            string zeroChunk = "{\"ChunkSize\":0,\"Layers\":[{\"Name\":\"L\",\"Visible\":false," +
                               "\"Opacity\":2,\"Order\":3}]}";
            Assert.True(TileMap.TryDeserialize(zeroChunk, null, out TileMap zeroLayer, out error), error);
            Assert.Equal(1, zeroLayer.ChunkSize);
            Assert.Single(zeroLayer.Layers);
            Assert.Equal("L", zeroLayer.Layers[0].Name);
            Assert.False(zeroLayer.Layers[0].Visible);
            Assert.Equal(1f, zeroLayer.Layers[0].Opacity);
            Assert.Equal(3, zeroLayer.Layers[0].Order);

            string missingCells = "{\"Layers\":[{\"Name\":\"L\",\"Chunks\":[{\"X\":0,\"Y\":0}]}," +
                                  "{\"Name\":\"M\",\"Chunks\":[{\"X\":0,\"Y\":0,\"Cells\":[]}]}]}";
            Assert.True(TileMap.TryDeserialize(missingCells, null, out TileMap skippedChunks, out error), error);
            Assert.Equal(2, skippedChunks.Layers.Count);
            Assert.Equal(0, skippedChunks.GetLoadedChunkCount(0));
            Assert.Equal(0, skippedChunks.GetLoadedChunkCount(1));

            string badKey = "{\"ChunkSize\":4,\"Layers\":[{\"Name\":\"L\",\"Chunks\":[{\"X\":0,\"Y\":0," +
                            "\"Cells\":[{\"Key\":16,\"TileId\":1}]}]}]}";
            Assert.False(TileMap.TryDeserialize(badKey, null, out map, out error));
            Assert.Contains("out of range: 16", error);
            Assert.Null(map);

            string negativeKey = "{\"ChunkSize\":4,\"Layers\":[{\"Name\":\"L\",\"Chunks\":[{\"X\":0,\"Y\":0," +
                                 "\"Cells\":[{\"Key\":-1,\"TileId\":1}]}]}]}";
            Assert.False(TileMap.TryDeserialize(negativeKey, null, out map, out error));
            Assert.Contains("out of range: -1", error);
            Assert.Null(map);

            string negativeChunk = "{\"ChunkSize\":4,\"Layers\":[{\"Name\":\"L\",\"Chunks\":[{\"X\":-1,\"Y\":0," +
                                   "\"Cells\":[{\"Key\":5,\"TileId\":2,\"FlipX\":true,\"FlipY\":true," +
                                   "\"Rotation\":450}]}]}]}";
            Assert.True(TileMap.TryDeserialize(negativeChunk, null, out TileMap negativeMap, out error), error);
            TileCell loadedCell = negativeMap.GetTile(0, -3, 1);
            Assert.Equal(2, loadedCell.TileId);
            Assert.True(loadedCell.FlipX);
            Assert.True(loadedCell.FlipY);
            Assert.Equal(90, loadedCell.Rotation);

            TileMap special = new TileMap { Name = "Map,{a}[\"b\"]\\c", TileSet = null, ChunkSize = 4 };
            string layerName = "Layer,{x}[\"q\"]\\z";
            special.AddLayer(layerName, 2, false, 0.5f);
            special.Origin = new Vector2F(1.5f, -2.25f);
            special.SetTile(0, -1, 3, 4, flipX: true, rotation: 180, applyAutotile: false);
            string serialized = special.Serialize();
            Assert.True(TileMap.TryDeserialize(serialized, null, out TileMap roundTrip, out error), error);
            Assert.Equal(special.Name, roundTrip.Name);
            Assert.Single(roundTrip.Layers);
            Assert.Equal(layerName, roundTrip.Layers[0].Name);
            Assert.False(roundTrip.Layers[0].Visible);
            Assert.Equal(0.5f, roundTrip.Layers[0].Opacity);
            Assert.Equal(2, roundTrip.Layers[0].Order);
            Assert.Equal(special.Origin, roundTrip.Origin);
            Assert.NotNull(roundTrip.TileSet);
            Assert.Equal(string.Empty, roundTrip.TileSet.TexturePath);
            TileCell specialCell = roundTrip.GetTile(0, -1, 3);
            Assert.Equal(4, specialCell.TileId);
            Assert.True(specialCell.FlipX);
            Assert.Equal(180, specialCell.Rotation);
            Assert.Equal(0, roundTrip.DirtyChunkCount);
        }

        /// <summary>
        /// Tests that tile cell transform clipboard and editor cover edge cases
        /// </summary>
        [Fact]
        public void TileCellTransformClipboardAndEditor_CoverEdgeCases()
        {
            TileCell empty = TileCell.Empty;
            Assert.Equal(empty, TileCellTransform.RotateClockwise(empty));
            Assert.Equal(90, TileCellTransform.RotateClockwise(TileCell.Create(1)).Rotation);
            TileCell from90 = TileCellTransform.RotateClockwise(TileCell.Create(1, true, true, 90));
            Assert.Equal(180, from90.Rotation);
            Assert.True(from90.FlipX);
            Assert.False(from90.FlipY);
            TileCell from180 = TileCellTransform.RotateClockwise(TileCell.Create(1, true, false, 180));
            Assert.Equal(270, from180.Rotation);
            Assert.True(from180.FlipX);
            Assert.False(from180.FlipY);
            TileCell from270 = TileCellTransform.RotateClockwise(TileCell.Create(1, false, true, 270));
            Assert.Equal(0, from270.Rotation);
            Assert.False(from270.FlipX);
            Assert.False(from270.FlipY);

            TileCell flipped = TileCellTransform.FlipHorizontal(TileCell.Create(1));
            Assert.True(flipped.FlipX);
            Assert.False(flipped.FlipY);
            flipped = TileCellTransform.FlipVertical(flipped);
            Assert.True(flipped.FlipY);
            Assert.False(TileCellTransform.FlipHorizontal(flipped).FlipX);

            TileClipboardCell clipboardCell = new TileClipboardCell(2, 3, TileCell.Create(1));
            Assert.Equal(2, clipboardCell.X);
            Assert.Equal(3, clipboardCell.Y);
            Assert.Equal(1, clipboardCell.Cell.TileId);

            Assert.Throws<ArgumentNullException>(() => new SceneTilemapEditor(null));
            TileMap map = new TileMap { ChunkSize = 4 };
            map.AddLayer("Ground");
            SceneTilemapEditor editor = new SceneTilemapEditor(map);
            Assert.Equal(0, editor.LayerIndex);
            Assert.Equal(1, editor.Brush.TileId);
            Assert.False(editor.CanUndo);
            Assert.False(editor.CanRedo);
            Assert.False(editor.Undo());
            Assert.False(editor.Redo());
            Assert.True(editor.Paint(0, 0));
            Assert.False(editor.Paint(0, 0));
            Assert.Equal(1, editor.UndoCount);
            Assert.True(editor.Undo());
            Assert.True(map.GetTile(0, 0, 0).IsEmpty);
            Assert.True(editor.Redo());
            Assert.Equal(1, map.GetTile(0, 0, 0).TileId);

            Assert.False(editor.PaintRectangle(0, 0, 10, 10, 10));
            Assert.False(editor.CanRedo);
            Assert.False(editor.Erase(50, 50));
            editor.Brush = TileCell.Create(2);
            Assert.True(editor.PaintLine(2, 0, 0, 2));
            Assert.Equal(2, map.GetTile(0, 2, 0).TileId);
            Assert.Equal(2, map.GetTile(0, 1, 1).TileId);
            Assert.Equal(2, map.GetTile(0, 0, 2).TileId);
            Assert.False(editor.PaintLine(2, 0, 0, 2));
            Assert.True(editor.PaintRectangle(5, 5, 4, 4));
            Assert.Equal(2, map.GetTile(0, 5, 5).TileId);
            Assert.False(editor.PaintRectangle(5, 5, 4, 4));

            Assert.False(editor.TryFloodFill(0, 0, TileCell.Create(3), 0, out string error));
            Assert.Contains("positive", error);
            Assert.False(editor.TryFloodFill(0, 0, TileCell.Create(3), -5, out error));
            Assert.Contains("positive", error);
            Assert.True(editor.TryFloodFill(0, 0, TileCell.Create(2), 1, out error));
            Assert.Equal(2, map.GetTile(0, 0, 0).TileId);

            editor.Brush = TileCell.Create(4);
            Assert.True(editor.PaintRectangle(10, 10, 11, 11));
            Assert.False(editor.TryFloodFill(10, 10, TileCell.Create(5), 3, out error));
            Assert.Contains("limit", error);
            Assert.Equal(4, map.GetTile(0, 10, 10).TileId);
            Assert.Equal(4, map.GetTile(0, 11, 11).TileId);
            Assert.True(editor.TryFloodFill(10, 10, TileCell.Create(5), 4, out error), error);
            Assert.Equal(5, map.GetTile(0, 10, 10).TileId);
            Assert.Equal(5, map.GetTile(0, 11, 10).TileId);
            Assert.Equal(5, map.GetTile(0, 10, 11).TileId);
            Assert.Equal(5, map.GetTile(0, 11, 11).TileId);
            int undoBeforeSame = editor.UndoCount;
            Assert.True(editor.TryFloodFill(10, 10, TileCell.Create(5), 1, out error));
            Assert.Equal(undoBeforeSame, editor.UndoCount);

            TileClipboard zeroRegion = editor.CopyRegion(0, 0, -2, -3);
            Assert.Equal(0, zeroRegion.Width);
            Assert.Equal(0, zeroRegion.Height);
            Assert.Empty(zeroRegion.Cells);
            Assert.False(editor.Paste(null, 0, 0));
            Assert.False(editor.Paste(new TileClipboard(), 0, 0));
            Assert.False(editor.Paste(zeroRegion, 0, 0));

            TileClipboard clipboard = new TileClipboard { Width = 2, Height = 2 };
            clipboard.Cells.Add(new TileClipboardCell(0, 0, TileCell.Create(1)));
            clipboard.Cells.Add(new TileClipboardCell(1, 0, TileCell.Create(2)));
            Assert.True(editor.Paste(clipboard, 20, 20, rotationSteps: 5, flipX: true, flipY: true));
            TileCell rotatedPasted = map.GetTile(0, 21, 21);
            Assert.Equal(1, rotatedPasted.TileId);
            Assert.Equal(90, rotatedPasted.Rotation);
            Assert.True(rotatedPasted.FlipX);
            Assert.True(rotatedPasted.FlipY);
            Assert.Equal(2, map.GetTile(0, 20, 21).TileId);
            Assert.False(editor.Paste(clipboard, 20, 20, rotationSteps: 5, flipX: true, flipY: true));

            TileClipboard negativeRotation = new TileClipboard { Width = 1, Height = 1 };
            negativeRotation.Cells.Add(new TileClipboardCell(0, 0, TileCell.Create(3)));
            Assert.True(editor.Paste(negativeRotation, 30, 30, rotationSteps: -1));
            Assert.Equal(270, map.GetTile(0, 30, 30).Rotation);
            Assert.Equal(3, editor.Pick(30, 30).TileId);
            editor.LayerIndex = 0;
            Assert.True(editor.Undo());
            Assert.True(editor.CanRedo);
            Assert.True(editor.Redo());
            Assert.False(editor.Redo());
        }

        /// <summary>
        /// Tests that tile collision adapter covers sync reconcile orientations and validation
        /// </summary>
        [Fact]
        public void TileCollisionAdapter_CoversSyncReconcileOrientationsAndValidation()
        {
            TileSet set = CreateCollisionTileSet();
            TileMap map = new TileMap { TileSet = set, ChunkSize = 4 };
            map.AddLayer("Ground");

            SceneDocument scene = new SceneDocument();
            TileCollisionAdapter adapter = new TileCollisionAdapter();
            Assert.Equal(0, adapter.SyncLayer(null, map, 0));
            Assert.Equal(0, adapter.SyncLayer(scene, null, 0));
            Assert.Equal(0, adapter.SyncLayer(scene, map, -1));
            Assert.Equal(0, adapter.SyncLayer(scene, map, 0));
            Assert.Equal(0, adapter.SyncChunk(null, map, 0, 0, 0));
            Assert.Equal(0, adapter.SyncChunk(scene, null, 0, 0, 0));
            Assert.Equal(0, adapter.SyncChunk(scene, map, -1, 0, 0));
            TileMap noLayerMap = new TileMap { TileSet = set };
            Assert.Equal(0, adapter.SyncChunk(scene, noLayerMap, 0, 0, 0));
            TileMap noTileSetMap = new TileMap { TileSet = null };
            noTileSetMap.AddLayer("L");
            Assert.Equal(0, adapter.SyncChunk(scene, noTileSetMap, 0, 0, 0));

            map.SetTile(0, 0, 0, 2);
            map.SetTile(0, 1, 0, 2);
            map.SetTile(0, 2, 0, 3);
            map.SetTile(0, 0, 1, 4);
            map.SetTile(0, 1, 1, 1);
            map.SetTile(0, 4, 0, 2);
            map.SetTile(0, 5, 0, 2);

            int total = adapter.SyncLayer(scene, map, 0);
            Assert.Equal(4, total);
            Assert.Equal(4, adapter.ColliderCount);
            Assert.Equal(4, scene.Objects.Count);
            Assert.Equal(2, scene.Objects.Count(o => o.Name == "TileCollider Wall"));
            Assert.Equal(1, scene.Objects.Count(o => o.Name == "TileCollider Rock"));
            Assert.Equal(1, scene.Objects.Count(o => o.Name == "TileCollider OneWay"));

            SceneObject mergedWall = scene.Objects.First(o =>
                o.Name == "TileCollider Wall" && o.Size.X == 64f && o.Position.X == 32f);
            Assert.Equal(new Vector2F(32f, 16f), mergedWall.Position);
            Assert.Equal(new Vector2F(64f, 32f), mergedWall.Size);
            Assert.Equal(SceneShapeKind.Rectangle, mergedWall.Shape);
            Assert.Equal(new Vector4F(0f, 0f, 0f, 0f), mergedWall.Color);
            Assert.True(mergedWall.PhysicsEnabled);
            Assert.True(mergedWall.Static);
            Assert.True(mergedWall.Locked);
            Assert.Equal("TileCollision", mergedWall.Tag);
            Assert.Equal(0, mergedWall.Layer);
            Assert.Equal(0.7f, mergedWall.Friction);
            Assert.Equal(0.2f, mergedWall.Restitution);

            SceneObject secondWall = scene.Objects.First(o => o.Name == "TileCollider Wall" && o.Position.X == 160f);
            Assert.Equal(new Vector2F(64f, 32f), secondWall.Size);
            SceneObject rock = scene.Objects.First(o => o.Name == "TileCollider Rock");
            Assert.Equal(new Vector2F(80f, 16f), rock.Position);
            Assert.Equal(new Vector2F(32f, 32f), rock.Size);
            SceneObject oneWay = scene.Objects.First(o => o.Name == "TileCollider OneWay");
            Assert.Equal(new Vector2F(16f, 48f), oneWay.Position);
            Assert.Equal("TileOneWay", oneWay.Tag);
            Assert.Equal(0.3f, oneWay.Friction);
            Assert.Equal(0.4f, oneWay.Restitution);

            map.EraseTile(0, 2, 0);
            int oldCount = scene.Objects.Count;
            Assert.Equal(2, adapter.SyncChunk(scene, map, 0, 0, 0));
            Assert.Equal(3, adapter.ColliderCount);
            Assert.Equal(3, scene.Objects.Count);
            Assert.True(scene.Objects.Count <= oldCount);
            Assert.DoesNotContain(scene.Objects, o => o.Name == "TileCollider Rock");

            map.EraseTile(0, 4, 0);
            map.EraseTile(0, 5, 0);
            Assert.Equal(0, adapter.SyncChunk(scene, map, 0, 1, 0));
            Assert.Equal(2, adapter.ColliderCount);
            Assert.Equal(0, adapter.SyncChunk(scene, map, 0, 1, 0));

            map.EraseTile(0, 0, 0);
            map.EraseTile(0, 1, 0);
            map.EraseTile(0, 0, 1);
            Assert.Equal(0, adapter.SyncChunk(scene, map, 0, 0, 0));
            Assert.Equal(0, adapter.ColliderCount);
            Assert.Empty(scene.Objects);
            Assert.Equal(0, adapter.SyncLayer(scene, map, 0));
            Assert.Equal(0, adapter.SyncLayer(null, null, 0));

            TileMap clearMap = new TileMap { TileSet = set, ChunkSize = 4 };
            clearMap.AddLayer("Ground");
            clearMap.SetTile(0, 0, 0, 2);
            SceneDocument clearScene = new SceneDocument();
            TileCollisionAdapter clearAdapter = new TileCollisionAdapter();
            Assert.Equal(1, clearAdapter.SyncChunk(clearScene, clearMap, 0, 0, 0));
            clearAdapter.Clear(null);
            Assert.Equal(1, clearAdapter.ColliderCount);
            clearAdapter.Clear(clearScene);
            Assert.Equal(0, clearAdapter.ColliderCount);
            Assert.Empty(clearScene.Objects);
            clearAdapter.Clear(clearScene);

            TileMap iso = new TileMap
            {
                TileSet = set,
                ChunkSize = 4,
                Orientation = TileMapOrientation.Isometric,
                Origin = new Vector2F(10f, 20f)
            };
            iso.AddLayer("L");
            iso.SetTile(0, 0, 0, 2);
            iso.SetTile(0, 1, 0, 2);
            iso.SetTile(0, 0, 1, 4);
            iso.SetTile(0, 2, 2, 1);
            iso.SetTile(0, 3, 3, 99);
            SceneDocument isoScene = new SceneDocument();
            TileCollisionAdapter isoAdapter = new TileCollisionAdapter();
            Assert.Equal(3, isoAdapter.SyncChunk(isoScene, iso, 0, 0, 0));
            Assert.Equal(3, isoAdapter.ColliderCount);
            Assert.Equal(2, isoScene.Objects.Count(o => o.Tag == "TileCollision"));
            Assert.Equal(1, isoScene.Objects.Count(o => o.Tag == "TileOneWay"));
            Vector2F iso00 = iso.CellToWorldCenter(0, 0);
            Vector2F iso10 = iso.CellToWorldCenter(1, 0);
            Vector2F iso01 = iso.CellToWorldCenter(0, 1);
            Assert.Contains(isoScene.Objects, o => o.Position.X == iso00.X && o.Position.Y == iso00.Y);
            Assert.Contains(isoScene.Objects, o => o.Position.X == iso10.X && o.Position.Y == iso10.Y);
            Assert.Contains(isoScene.Objects, o => o.Position.X == iso01.X && o.Position.Y == iso01.Y);
            Assert.All(isoScene.Objects, o => Assert.Equal(new Vector2F(32f, 32f), o.Size));

            TileMap hex = new TileMap
            {
                TileSet = set,
                ChunkSize = 4,
                Orientation = TileMapOrientation.Hex,
                Origin = new Vector2F(-5f, 7f)
            };
            hex.AddLayer("L");
            hex.SetTile(0, 1, 1, 2);
            hex.SetTile(0, 0, 0, 1);
            SceneDocument hexScene = new SceneDocument();
            TileCollisionAdapter hexAdapter = new TileCollisionAdapter();
            Assert.Equal(1, hexAdapter.SyncChunk(hexScene, hex, 0, 0, 0));
            Assert.Single(hexScene.Objects);
            Vector2F hexCenter = hex.CellToWorldCenter(1, 1);
            Assert.Equal(hexCenter.X, hexScene.Objects[0].Position.X);
            Assert.Equal(hexCenter.Y, hexScene.Objects[0].Position.Y);

            TileSet tiny = new TileSet { TileWidth = 0, TileHeight = 0, Columns = 2, Rows = 2 };
            Assert.True(tiny.RegisterTile(new TileDefinition
            {
                Id = 1, Name = "Tiny", Column = 0, Row = 0, Solid = true
            }, out string tinyError), tinyError);
            TileMap tinyMap = new TileMap { TileSet = tiny, ChunkSize = 4 };
            tinyMap.AddLayer("L");
            tinyMap.SetTile(0, 0, 0, 1);
            SceneDocument tinyScene = new SceneDocument();
            TileCollisionAdapter tinyAdapter = new TileCollisionAdapter();
            Assert.Equal(1, tinyAdapter.SyncChunk(tinyScene, tinyMap, 0, 0, 0));
            Assert.Equal(new Vector2F(1f, 1f), tinyScene.Objects[0].Size);

            TileMap solidMap = new TileMap { TileSet = set };
            solidMap.AddLayer("L");
            solidMap.SetTile(0, 0, 0, 2);
            solidMap.SetTile(0, 0, 1, 4);
            solidMap.SetTile(0, 1, 1, 1);
            solidMap.SetTile(0, 2, 2, 99);
            Assert.False(TileCollisionAdapter.IsSolidAtWorld(null, 0, new Vector2F(16f, 16f)));
            Assert.False(TileCollisionAdapter.IsSolidAtWorld(new TileMap { TileSet = null }, 0,
                new Vector2F(16f, 16f)));
            Assert.True(TileCollisionAdapter.IsSolidAtWorld(solidMap, 0, new Vector2F(16f, 16f)));
            Assert.True(TileCollisionAdapter.IsSolidAtWorld(solidMap, 0, new Vector2F(16f, 48f)));
            Assert.False(TileCollisionAdapter.IsSolidAtWorld(solidMap, 0, new Vector2F(16f, 48f),
                includeOneWay: false));
            Assert.False(TileCollisionAdapter.IsSolidAtWorld(solidMap, 0, new Vector2F(48f, 48f)));
            Assert.False(TileCollisionAdapter.IsSolidAtWorld(solidMap, 0, new Vector2F(80f, 80f)));
            Assert.False(TileCollisionAdapter.IsSolidAtWorld(solidMap, 0, new Vector2F(1000f, 1000f)));
        }
    }
}
