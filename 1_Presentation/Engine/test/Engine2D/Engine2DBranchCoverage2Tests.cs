using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Additional branch coverage for prefabs, scripting, UI, runtime and gameplay.</summary>
    public class Engine2DBranchCoverage2Tests
    {
        /// <summary>
        /// The empty script class
        /// </summary>
        /// <seealso cref="SceneScriptBehaviour"/>
        private sealed class EmptyScript : SceneScriptBehaviour
        {
        }

        /// <summary>
        /// The script registry factory class
        /// </summary>
        private sealed class ScriptRegistryFactory
        {
            /// <summary>
            /// Creates
            /// </summary>
            /// <returns>The registry</returns>
            public static SceneScriptRegistry Create()
            {
                SceneScriptRegistry registry = new SceneScriptRegistry();
                registry.Register(new SceneScriptTypeDefinition { TypeId = "empty", Factory = () => new EmptyScript() }, out _);
                return registry;
            }
        }

        /// <summary>
        /// Builds the target prefab using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="rootLocalId">The root local id</param>
        /// <returns>The scene prefab</returns>
        private static ScenePrefab BuildTargetPrefab(string id, int rootLocalId = 1)
        {
            SceneBehavior behavior = new SceneBehavior
            {
                Kind = SceneBehaviorKind.Patrol,
                TargetObjectId = 1,
                Actions = new List<SceneAction>
                {
                    new SceneAction { TargetObjectId = 1 },
                    new SceneAction { TargetObjectId = 99 },
                    new SceneAction { TargetObjectId = 0 }
                }
            };
            SceneBehavior zeroBehavior = new SceneBehavior
            {
                Kind = SceneBehaviorKind.Patrol, TargetObjectId = 0,
                Actions = new List<SceneAction> { new SceneAction() }
            };
            SceneBehavior missingBehavior = new SceneBehavior
            {
                Kind = SceneBehaviorKind.Patrol, TargetObjectId = 99, Actions = new List<SceneAction>()
            };
            SceneNodeGraph graph = new SceneNodeGraph();
            graph.Nodes.Add(new SceneGraphNode { Id = 1, Kind = SceneNodeKind.Action, TargetObjectId = 1 });
            graph.Nodes.Add(new SceneGraphNode { Id = 2, Kind = SceneNodeKind.Action, TargetObjectId = 99 });
            return new ScenePrefab
            {
                Id = id,
                RootLocalId = rootLocalId,
                Objects = new List<SceneObject>
                {
                    new SceneObject
                    {
                        Id = rootLocalId, Name = "Root", Position = new Vector2F(10f, 10f),
                        Behaviors = new List<SceneBehavior> { behavior, zeroBehavior, missingBehavior },
                        NodeGraph = graph
                    },
                    new SceneObject
                    {
                        Id = rootLocalId + 1, Name = "Other", NodeGraph = null,
                        Behaviors = new List<SceneBehavior>
                        {
                            new SceneBehavior
                            {
                                Kind = SceneBehaviorKind.Patrol,
                                TargetObjectId = rootLocalId + 1,
                                Actions = new List<SceneAction> { new SceneAction { TargetObjectId = rootLocalId + 1 } }
                            }
                        }
                    }
                }
            };
        }

        /// <summary>
        /// Tests that prefab branches nested reuse revert create and describe
        /// </summary>
        [Fact]
        public void PrefabBranches_NestedReuseRevertCreateAndDescribe()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            ScenePrefab basePrefab = BuildTargetPrefab("base");
            basePrefab.Objects[1].Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.Patrol, TargetObjectId = 99, Actions = { new SceneAction { TargetObjectId = 99 } }
            });
            basePrefab.Objects[1].Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.Patrol, TargetObjectId = 0, Actions = { new SceneAction() }
            });
            Assert.True(library.Register(basePrefab, out string error), error);
            ScenePrefab parent = new ScenePrefab
            {
                Id = "parent",
                RootLocalId = 1,
                Objects = new List<SceneObject> { new SceneObject { Id = 1, Name = "ParentRoot" } },
                NestedPrefabs =
                {
                    new PrefabNesting { PrefabId = "base", RootLocalId = 10, Offset = new Vector2F(5f, 5f) }
                }
            };
            Assert.True(library.Register(parent, out error), error);
            Assert.True(library.TryResolve("parent", out ResolvedPrefab parentResolved, out error), error);
            Assert.True(parentResolved.Objects.Count >= 3);

            SceneDocument scene = new SceneDocument { NextId = 1 };
            Assert.True(library.TryInstantiate("base", scene, new Vector2F(20f, 30f), out ScenePrefabInstance instance, out error), error);
            Assert.True(instance.Overrides.Count == 0);

            Assert.True(library.SetInstanceOverride(instance.InstanceId,
                PrefabOverride.SetString(1, "Name", "Changed"), scene, out error), error);
            instance.Overrides.Add(PrefabOverride.SetString(999, "Name", "Missing"));
            instance.Overrides.Add(PrefabOverride.Add(new SceneObject { Id = 50, Name = "Added" }));
            Assert.False(library.RevertInstanceOverride(instance.InstanceId, 999, "Name", scene));
            Assert.True(library.RevertInstanceOverride(instance.InstanceId, 1, "Name", scene));
            int mappedRoot = instance.LocalToSceneId[2];
            instance.LocalToSceneId.Remove(2);
            SceneObject mappedObject = scene.FindObject(mappedRoot);
            if (mappedObject != null)
            {
                scene.Objects.Remove(mappedObject);
            }

            Assert.True(library.ReapplyPrefab("base", scene) >= 0);
            Assert.True(instance.LocalToSceneId.ContainsKey(2));

            FieldInfo poolField = typeof(ScenePrefabLibrary).GetField("_pool",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Stack<int> pool = (Stack<int>) poolField.GetValue(library);
            pool.Push(999);
            pool.Push(instance.InstanceId);
            Assert.True(library.Spawn("base", scene, new Vector2F(1f, 2f), out ScenePrefabInstance spawned, out error), error);

            Assert.True(library.Despawn(instance.InstanceId, scene));
            FieldInfo prefabsField = typeof(ScenePrefabLibrary).GetField("_prefabs",
                BindingFlags.Instance | BindingFlags.NonPublic);
            IDictionary prefabs = (IDictionary) prefabsField.GetValue(library);
            SceneNodeGraph noRootGraph = new SceneNodeGraph();
            noRootGraph.Nodes.Add(new SceneGraphNode { Id = 1, Kind = SceneNodeKind.Action, TargetObjectId = 9 });
            noRootGraph.Nodes.Add(new SceneGraphNode { Id = 2, Kind = SceneNodeKind.Action, TargetObjectId = 99 });
            noRootGraph.Nodes.Add(new SceneGraphNode { Id = 3, Kind = SceneNodeKind.Action, TargetObjectId = 0 });
            ScenePrefab noRoot = new ScenePrefab
            {
                Id = "noroot",
                RootLocalId = 99,
                Objects =
                {
                    new SceneObject
                    {
                        Id = 9, Name = "Only",
                        NodeGraph = noRootGraph,
                        Behaviors =
                        {
                            new SceneBehavior
                            {
                                Kind = SceneBehaviorKind.Patrol,
                                TargetObjectId = 9,
                                Actions =
                                {
                                    new SceneAction { TargetObjectId = 9 },
                                    new SceneAction { TargetObjectId = 99 },
                                    new SceneAction { TargetObjectId = 0 }
                                }
                            },
                            new SceneBehavior { Kind = SceneBehaviorKind.Patrol, TargetObjectId = 0, Actions = { new SceneAction() } },
                            new SceneBehavior { Kind = SceneBehaviorKind.Patrol, TargetObjectId = 99, Actions = { new SceneAction() } }
                        }
                    }
                }
            };
            prefabs["noroot"] = noRoot;
            Assert.True(library.Spawn("noroot", scene, new Vector2F(3f, 4f), out ScenePrefabInstance noRootInstance, out error), error);
            Assert.Equal(0, noRootInstance.RootObjectId);

            MethodInfo remap = typeof(ScenePrefabLibrary).GetMethod("RemapReferences",
                BindingFlags.Static | BindingFlags.NonPublic);
            remap.Invoke(null, new object[] { null, new Dictionary<int, int>() });

            MethodInfo describeValue = typeof(PrefabFieldAccess).GetMethod("DescribeValue",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(describeValue);
            Assert.Equal(string.Empty, (string) describeValue.Invoke(null, new object[]
            {
                new PrefabOverride { Field = "Name", StringValue = null }
            }));
        }

        /// <summary>
        /// Tests that scripting branches defaults nullable fields errors sort and scheduler
        /// </summary>
        [Fact]
        public void ScriptingBranches_DefaultsNullableFieldsErrorsSortAndScheduler()
        {
            SceneScriptFieldDefinition nullDefault = SceneScriptFieldDefinition.String("S", null);
            Assert.Equal(string.Empty, nullDefault.DefaultValue);
            SceneScriptRegistry registry = new SceneScriptRegistry();
            Assert.False(registry.Register(new SceneScriptTypeDefinition { TypeId = "nullfield", Factory = () => new EmptyScript(), Fields = { null } }, out string error));
            Assert.False(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "badint", Factory = () => new EmptyScript(),
                Fields = { new SceneScriptFieldDefinition { Name = "I", Kind = SceneScriptFieldKind.Int, DefaultValue = "x" } }
            }, out error));
            Assert.False(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "badfloat", Factory = () => new EmptyScript(),
                Fields = { new SceneScriptFieldDefinition { Name = "F", Kind = SceneScriptFieldKind.Float, DefaultValue = "x" } }
            }, out error));
            Assert.False(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "badbool", Factory = () => new EmptyScript(),
                Fields = { new SceneScriptFieldDefinition { Name = "B", Kind = SceneScriptFieldKind.Bool, DefaultValue = "x" } }
            }, out error));
            Assert.False(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "lowint", Factory = () => new EmptyScript(),
                Fields = { SceneScriptFieldDefinition.Int("I", -1, 0, 5) }
            }, out error));
            Assert.False(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "highint", Factory = () => new EmptyScript(),
                Fields = { SceneScriptFieldDefinition.Int("I", 9, 0, 5) }
            }, out error));
            Assert.False(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "lowfloat", Factory = () => new EmptyScript(),
                Fields = { SceneScriptFieldDefinition.Float("F", -1f, 0f, 5f) }
            }, out error));
            Assert.False(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "highfloat", Factory = () => new EmptyScript(),
                Fields = { SceneScriptFieldDefinition.Float("F", 9f, 0f, 5f) }
            }, out error));
            Assert.True(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "valid", Factory = () => new EmptyScript(),
                Fields =
                {
                    SceneScriptFieldDefinition.Int("I", 1, 0, 5),
                    SceneScriptFieldDefinition.Float("F", 1f, 0f, 5f),
                    SceneScriptFieldDefinition.Bool("B", true),
                    new SceneScriptFieldDefinition { Name = "S", Kind = SceneScriptFieldKind.String, DefaultValue = null }
                }
            }, out error), error);
            Assert.False(registry.Register(new SceneScriptTypeDefinition { TypeId = "nullkok", Factory = () => new EmptyScript(), Fields = { new SceneScriptFieldDefinition { Name = "X", Kind = (SceneScriptFieldKind) 99, DefaultValue = null } } }, out error));

            SceneObject owner = new SceneObject { Id = 1, Name = "Owner" };
            owner.Scripts.Add(null);
            owner.Scripts.Add(new SceneScriptAttachment { LocalId = 2, TypeId = "valid", Fields = new Dictionary<string, SceneSaveValue>() });
            Assert.True(registry.TryAttach(owner, "valid", out _, out error), error);
            Assert.Equal(3, owner.Scripts[owner.Scripts.Count - 1].LocalId);
            Assert.False(registry.Remove(owner, 99));
            Assert.True(registry.Remove(owner, 2));

            Dictionary<string, SceneSaveValue> fields = new Dictionary<string, SceneSaveValue>
            {
                ["I"] = SceneSaveValue.Int(1),
                ["F"] = SceneSaveValue.Float(1f),
                ["B"] = SceneSaveValue.Bool(true),
                ["S"] = SceneSaveValue.String("s")
            };
            SceneScriptAttachment attachment = new SceneScriptAttachment { LocalId = 1, TypeId = "valid", Fields = fields };
            Assert.False(registry.TrySetField(attachment, "I", SceneSaveValue.Int(-1), out error));
            Assert.False(registry.TrySetField(attachment, "I", SceneSaveValue.Int(99), out error));
            Assert.False(registry.TrySetField(attachment, "F", SceneSaveValue.Float(-1f), out error));
            Assert.False(registry.TrySetField(attachment, "F", SceneSaveValue.Float(9f), out error));

            SceneDocument scene = new SceneDocument { Gravity = 0f };
            SceneObject sortedOwner = new SceneObject { Id = 1, Name = "Owner" };
            sortedOwner.Scripts.Add(new SceneScriptAttachment { LocalId = 2, TypeId = "empty" });
            sortedOwner.Scripts.Add(new SceneScriptAttachment { LocalId = 1, TypeId = "empty" });
            scene.Objects.Add(sortedOwner);
            using SceneRuntime runtime = new SceneRuntime(scene, null, ScriptRegistryFactory.Create());
            runtime.Step(0.016f);
            Assert.Equal(2, runtime.CSharpScripts.InstanceCount);

            SceneScriptScheduler scheduler = new SceneScriptScheduler();
            SceneScriptTask cancelled = scheduler.AfterTicks(1, 5, () => { });
            FieldInfo cancelledField = typeof(SceneScriptTask).GetField("<Cancelled>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            cancelledField.SetValue(cancelled, true);
            scheduler.AfterTicks(1, 1, null);
            scheduler.Step(0.016f);
            Assert.True(scheduler.PendingCount >= 1);

            SceneScriptSystem scriptSystem = new SceneScriptSystem(registry);
            Type instanceType = typeof(SceneScriptSystem).GetNestedType("ScriptInstance", BindingFlags.NonPublic);
            object scriptInstance = Activator.CreateInstance(instanceType);
            MethodInfo record = typeof(SceneScriptSystem).GetMethod("RecordError", BindingFlags.Instance | BindingFlags.NonPublic);
            record.Invoke(scriptSystem, new object[] { scriptInstance, "Phase", new Exception("no stack") });
            Assert.Single(scriptSystem.Errors);
            scriptSystem.Dispose();
        }

        /// <summary>
        /// Tests that skeleton branches add set parent finite skin scale and weights
        /// </summary>
        [Fact]
        public void SkeletonBranches_AddSetParentFiniteSkinScaleAndWeights()
        {
            SceneSkeleton skeleton = new SceneSkeleton();
            Assert.False(skeleton.TryAddBone(null, out string error));
            Assert.True(skeleton.TryAddBone(new SceneBone { Id = 1, Length = 0f }, out error), error);
            Assert.True(skeleton.TryAddBone(new SceneBone { Id = 2, ParentId = 1, Length = 0f }, out error), error);
            skeleton.FindBone(2).ParentId = 99;
            Assert.True(skeleton.TrySetParent(1, 2, out error));
            skeleton.FindBone(2).ParentId = 1;
            skeleton.FindBone(1).LocalScale = new Vector2F(0f, 0f);
            skeleton.CaptureBindPose();
            SceneSkeletonPose pose = SceneSkeletonPose.EvaluateFk(skeleton);
            SceneSkinMesh mesh = new SceneSkinMesh(skeleton);
            SceneSkinVertex vertex = new SceneSkinVertex { BindPosition = new Vector2F(1f, 1f) };
            vertex.Weights.Add(new SceneSkinWeight(1, float.NaN));
            vertex.Weights.Add(new SceneSkinWeight(1, float.PositiveInfinity));
            vertex.Weights.Add(new SceneSkinWeight(1, 0.0000001f));
            vertex.Weights.Add(new SceneSkinWeight(1, 0.5f));
            mesh.Vertices.Add(vertex);
            List<string> diagnostics = new List<string>();
            Assert.Single(mesh.Skin(pose, diagnostics));

            SceneTwoBoneIkResult result = new SceneTwoBoneIkResult();
            Assert.True(result.IsFinite);
            result.EndPosition = new Vector2F(float.NaN, 0f);
            Assert.False(result.IsFinite);
            result.EndPosition = new Vector2F(0f, float.NaN);
            Assert.False(result.IsFinite);
            result.EndPosition = new Vector2F(float.PositiveInfinity, 0f);
            Assert.False(result.IsFinite);
            result.EndPosition = new Vector2F(0f, float.NegativeInfinity);
            Assert.False(result.IsFinite);
            result.EndPosition = default;
            result.UpperWorldRotation = float.NaN;
            Assert.False(result.IsFinite);
            result.UpperWorldRotation = float.PositiveInfinity;
            Assert.False(result.IsFinite);
            result.UpperWorldRotation = 0f;
            result.LowerWorldRotation = float.NaN;
            Assert.False(result.IsFinite);
            result.LowerWorldRotation = float.NegativeInfinity;
            Assert.False(result.IsFinite);
            result.LowerWorldRotation = 0f;
            result.Error = float.NaN;
            Assert.False(result.IsFinite);
            result.Error = float.PositiveInfinity;
            Assert.False(result.IsFinite);
            result.Error = 0f;
            Assert.True(result.IsFinite);
        }

        /// <summary>
        /// Tests that scene runtime and node script guard branches
        /// </summary>
        [Fact]
        public void SceneRuntimeAndNodeScriptGuardBranches()
        {
            Assert.Throws<ArgumentNullException>(() => new SceneRuntime(null));
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            SceneObject objectWithAudioEvent = new SceneObject
            {
                Id = 1, AudioClipId = 1, AudioSpatial = false, Active = true
            };
            scene.Objects.Add(objectWithAudioEvent);
            scene.AudioClips.Add(new SceneAudioClip { Id = 1, Resource = "x.wav" });
            using (SceneRuntime runtime = new SceneRuntime(scene))
            {
#if DEBUG
                RuntimeStepViewport(runtime, new Vector2F(0f, 1f));
                RuntimeStepViewport(runtime, new Vector2F(1f, 0f));
                RuntimeStepViewport(runtime, new Vector2F(float.NaN, 1f));
                RuntimeStepViewport(runtime, new Vector2F(1f, float.NaN));
#endif
                runtime.ViewportSize = new Vector2F(800f, 600f);
                FieldInfo animationEvents = typeof(SceneAnimationPlayer).GetField("_events",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                IList events = (IList) animationEvents.GetValue(runtime.Animation);
                events.Add(new SceneAnimationEventInstance(9999, 1, "C", "E", 0, 1));
                MethodInfo dispatch = typeof(SceneRuntime).GetMethod("DispatchAnimationEvents",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                dispatch.Invoke(runtime, null);

#if DEBUG
                FieldInfo sceneField = typeof(SceneRuntime).GetField("<Scene>k__BackingField",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                sceneField.SetValue(runtime, null);
                Assert.Throws<EngineValidationException>(() => runtime.Step(0.016f));
#endif
                runtime.Dispose();
            }

            SceneDocument graphScene = new SceneDocument { Gravity = 0f };
            SceneNodeGraph graph = new SceneNodeGraph();
            SceneGraphNode delay = graph.AddNode(SceneNodeKind.Delay, default);
            delay.DelaySeconds = 1f;
            SceneGraphNode start = graph.AddNode(SceneNodeKind.EventStart, default);
            Assert.NotNull(graph.Connect(start.Id, 0, delay.Id, 0));
            graphScene.Objects.Add(new SceneObject { Id = 1, Name = "Graph", NodeGraph = graph });
            using SceneRuntime graphRuntime = new SceneRuntime(graphScene);
            graphRuntime.Scripts.Step(graphRuntime, 0.01f);
            graph.Nodes[0].Enabled = false;
            graphRuntime.Scripts.Step(graphRuntime, 5f);
            graph.Nodes[0].Enabled = true;
            graphRuntime.Scripts.Step(graphRuntime, 0.01f);
            graph.Nodes.RemoveAt(0);
            graphRuntime.Scripts.Step(graphRuntime, 5f);

            SceneDocument missingScene = new SceneDocument { Gravity = 0f };
            SceneNodeGraph missingGraph = new SceneNodeGraph();
            SceneGraphNode missingDelay = missingGraph.AddNode(SceneNodeKind.Delay, default);
            missingDelay.DelaySeconds = 1f;
            SceneGraphNode missingStart = missingGraph.AddNode(SceneNodeKind.EventStart, default);
            Assert.NotNull(missingGraph.Connect(missingStart.Id, 0, missingDelay.Id, 0));
            missingScene.Objects.Add(new SceneObject { Id = 1, Name = "MissingGraph", NodeGraph = missingGraph });
            using SceneRuntime missingRuntime = new SceneRuntime(missingScene);
            missingRuntime.Scripts.Step(missingRuntime, 0.01f);
            missingGraph.Nodes.Remove(missingDelay);
            missingGraph.Links.Clear();
            missingRuntime.Scripts.Step(missingRuntime, 5f);

            SceneDocument enabledScene = new SceneDocument { Gravity = 0f };
            SceneNodeGraph enabledGraph = new SceneNodeGraph();
            SceneGraphNode enabledDelay = enabledGraph.AddNode(SceneNodeKind.Delay, default);
            enabledDelay.DelaySeconds = 0.01f;
            SceneGraphNode enabledStart = enabledGraph.AddNode(SceneNodeKind.EventStart, default);
            Assert.NotNull(enabledGraph.Connect(enabledStart.Id, 0, enabledDelay.Id, 0));
            enabledScene.Objects.Add(new SceneObject { Id = 1, Name = "EnabledGraph", NodeGraph = enabledGraph });
            using SceneRuntime enabledRuntime = new SceneRuntime(enabledScene);
            enabledRuntime.Scripts.Step(enabledRuntime, 0.001f);
            enabledRuntime.Scripts.Step(enabledRuntime, 5f);
            Assert.True(enabledRuntime.Scripts.LastTimersCompleted >= 1);
        }

        /// <summary>
        /// Runtimes the step viewport using the specified runtime
        /// </summary>
        /// <param name="runtime">The runtime</param>
        /// <param name="viewport">The viewport</param>
        private static void RuntimeStepViewport(SceneRuntime runtime, Vector2F viewport)
        {
            runtime.ViewportSize = viewport;
            Assert.Throws<EngineValidationException>(() => runtime.Step(0.016f));
        }

        /// <summary>
        /// Tests that ui branches events bindings focus modal layout and hover
        /// </summary>
        [Fact]
        public void UiBranches_EventsBindingsFocusModalLayoutAndHover()
        {
            SceneUiNode node = new SceneUiNode(1, "Node");
            node.Options.Add("A");
            node.Options.Add("B");
            int selected = -1;
            node.SelectionChanged += (sender, index) => selected = index;
            node.SetSelectedIndex(1);
            Assert.Equal(1, selected);
            SceneUiNode noHandler = new SceneUiNode(2, "NoHandler");
            noHandler.Options.Add("A");
            noHandler.Options.Add("B");
            noHandler.SelectedIndex = 1;
            noHandler.SetSelectedIndex(0);

            SceneUiNode disposableNode = new SceneUiNode(3, "Disposable");
            disposableNode.AddDisposable(new NoopDisposable());
            FieldInfo bindingsField = typeof(SceneUiNode).GetField("_bindings",
                BindingFlags.Instance | BindingFlags.NonPublic);
            IList bindings = (IList) bindingsField.GetValue(disposableNode);
            bindings.Add(null);
            disposableNode.Dispose();

            SceneUiTheme theme = new SceneUiTheme();
            SceneUiNode styled = new SceneUiNode(4, "Styled");
            Assert.Equal(theme.FontSize, styled.ResolveFontSize(theme));
            styled.Style = new SceneUiStyleOverride { FontSize = 33f };
            Assert.Equal(33f, styled.ResolveFontSize(theme));
            SceneUiNode styledNull = new SceneUiNode(5, "StyledNull") { Style = new SceneUiStyleOverride() };
            Assert.Equal(theme.FontSize, styledNull.ResolveFontSize(theme));

            SceneUiObservable<string> observable = new SceneUiObservable<string>("start");
            SceneUiNode textNode = new SceneUiNode(6, "Text") { Widget = SceneUiWidgetKind.TextInput, Focusable = true };
            SceneUiTextBinding binding = new SceneUiTextBinding(textNode, observable, false);
            observable.Value = null;
            Assert.Equal(string.Empty, textNode.Text);
            binding.Dispose();

            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(200f, 200f));
            SceneUiNode focusTarget = new SceneUiNode(10, "Focus")
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(0f, 0f), Pivot = new Vector2F(0f, 0f),
                SizeDelta = new Vector2F(30f, 20f), Focusable = true, Widget = SceneUiWidgetKind.TextInput
            };
            SceneUiNode toggle = new SceneUiNode(11, "Toggle")
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(0f, 0f), Pivot = new Vector2F(0f, 0f),
                AnchoredPosition = new Vector2F(50f, 0f), SizeDelta = new Vector2F(30f, 20f),
                Widget = SceneUiWidgetKind.Toggle
            };
            canvas.Root.Add(focusTarget);
            canvas.Root.Add(toggle);
            canvas.Layout();
            canvas.PointerDown(new SceneUiPointerEvent { Position = new Vector2F(10f, 10f) });
            canvas.PointerDown(new SceneUiPointerEvent { Position = new Vector2F(10f, 10f) });
            canvas.TypeText("abc");
            focusTarget.TextChanged += null;
            focusTarget.Text = null;
            canvas.Backspace();
            focusTarget.Text = "z";
            canvas.Backspace();
            canvas.PointerDown(new SceneUiPointerEvent { Position = new Vector2F(60f, 10f) });
            canvas.PointerUp(new SceneUiPointerEvent { Position = new Vector2F(60f, 10f) });

            SceneUiCanvas modalCanvas = new SceneUiCanvas(new Vector2F(200f, 200f));
            SceneUiNode modal = new SceneUiNode(20, "Modal")
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(50f, 50f), Pivot = new Vector2F(0f, 0f),
                SizeDelta = new Vector2F(50f, 50f)
            };
            SceneUiNode outsideFocus = new SceneUiNode(21, "Outside")
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(0f, 0f), Pivot = new Vector2F(0f, 0f),
                AnchoredPosition = new Vector2F(100f, 100f), SizeDelta = new Vector2F(20f, 20f), Focusable = true
            };
            modalCanvas.Root.Add(modal);
            modalCanvas.Root.Add(outsideFocus);
            modalCanvas.Layout();
            Assert.True(modalCanvas.OpenModal(modal.Id));
            _ = modalCanvas.CollectFocusable();
            MethodInfo setFocus = typeof(SceneUiCanvas).GetMethod("SetFocusInternal",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.False((bool) setFocus.Invoke(modalCanvas, new object[] { outsideFocus.Id, false }));
            modalCanvas.Root.Remove(modal);
            modalCanvas.Layout(force: true);
            _ = modalCanvas.CollectFocusable();
            Assert.True((bool) setFocus.Invoke(modalCanvas, new object[] { outsideFocus.Id, false }));
            Assert.False((bool) setFocus.Invoke(modalCanvas, new object[] { outsideFocus.Id, false }));
            Assert.True((bool) setFocus.Invoke(modalCanvas, new object[] { outsideFocus.Id, true }));
            modalCanvas.CloseModal();

            SceneUiCanvas hoverCanvas = new SceneUiCanvas(new Vector2F(100f, 100f));
            hoverCanvas.Root.Interactable = true;
            hoverCanvas.Root.Focusable = true;
            SceneUiNode left = new SceneUiNode(30, "Left")
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(0f, 0f), Pivot = new Vector2F(0f, 0f),
                AnchoredPosition = new Vector2F(70f, 50f), SizeDelta = new Vector2F(20f, 20f), Focusable = true
            };
            SceneUiNode top = new SceneUiNode(31, "Top")
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(0f, 0f), Pivot = new Vector2F(0f, 0f),
                AnchoredPosition = new Vector2F(20f, 10f), SizeDelta = new Vector2F(20f, 20f), Focusable = true
            };
            SceneUiNode bottom = new SceneUiNode(32, "Bottom")
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(0f, 0f), Pivot = new Vector2F(0f, 0f),
                AnchoredPosition = new Vector2F(20f, 70f), SizeDelta = new Vector2F(20f, 20f), Focusable = true
            };
            hoverCanvas.Root.Add(left);
            hoverCanvas.Root.Add(top);
            hoverCanvas.Root.Add(bottom);
            hoverCanvas.Layout();
            hoverCanvas.PointerMove(new SceneUiPointerEvent { Position = new Vector2F(50f, 50f) });
            hoverCanvas.PointerMove(new SceneUiPointerEvent { Position = new Vector2F(80f, 60f) });
            hoverCanvas.PointerMove(new SceneUiPointerEvent { Position = new Vector2F(2f, 2f) });
            focusTarget = left;
            canvas.PointerMove(new SceneUiPointerEvent { Position = new Vector2F(10f, 10f) });
            hoverCanvas.PointerDown(new SceneUiPointerEvent { Position = new Vector2F(30f, 20f) });
            hoverCanvas.FocusDirectional(SceneUiFocusDirection.Up);
            hoverCanvas.PointerDown(new SceneUiPointerEvent { Position = new Vector2F(80f, 60f) });
            hoverCanvas.FocusDirectional(SceneUiFocusDirection.Left);
            hoverCanvas.FocusDirectional(SceneUiFocusDirection.Up);
            hoverCanvas.FocusDirectional(SceneUiFocusDirection.Down);

            SceneUiCanvas layoutCanvas = new SceneUiCanvas(new Vector2F(100f, 100f));
            SceneUiNode row = new SceneUiNode(40, "Row") { LayoutMode = SceneUiLayoutMode.Horizontal };
            row.AnchorMin = new Vector2F(0f, 0f);
            row.AnchorMax = new Vector2F(1f, 1f);
            SceneUiNode clipChild = new SceneUiNode(41, "Clip") { SizeDelta = Vector2F.Zero, ClipChildren = true };
            row.Add(clipChild);
            SceneUiNode zeroChild = new SceneUiNode(42, "Zero") { SizeDelta = Vector2F.Zero, MinSize = new Vector2F(5f, 0f) };
            row.Add(zeroChild);
            layoutCanvas.Root.Add(row);
            layoutCanvas.Layout(force: true);
            layoutCanvas.Root.ClipChildren = true;
            layoutCanvas.Layout(force: true);
            SceneUiCanvas unclippedLayout = new SceneUiCanvas(new Vector2F(100f, 100f));
            SceneUiNode unclippedRow = new SceneUiNode(45, "URow") { LayoutMode = SceneUiLayoutMode.Horizontal };
            unclippedRow.AnchorMax = Vector2F.One;
            unclippedRow.Add(new SceneUiNode(46, "UClip") { SizeDelta = Vector2F.Zero, ClipChildren = true });
            unclippedLayout.Root.Add(unclippedRow);
            unclippedLayout.Layout(force: true);
            SceneUiCanvas columnCanvas = new SceneUiCanvas(new Vector2F(100f, 100f));
            SceneUiNode column = new SceneUiNode(43, "Column") { LayoutMode = SceneUiLayoutMode.Vertical };
            column.AnchorMax = Vector2F.One;
            column.Add(new SceneUiNode(44, "ZeroV") { SizeDelta = Vector2F.Zero });
            columnCanvas.Root.Add(column);
            columnCanvas.Layout(force: true);

            MethodInfo enabled = typeof(SceneUiCanvas).GetMethod("IsEffectivelyEnabled",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.False((bool) enabled.Invoke(null, new object[] { null }));
            SceneUiNode disabledNode = new SceneUiNode(50, "Disabled") { Interactable = false };
            Assert.False((bool) enabled.Invoke(null, new object[] { disabledNode }));
            Assert.True((bool) enabled.Invoke(null, new object[] { new SceneUiNode(51) }));
        }

        /// <summary>
        /// The noop disposable class
        /// </summary>
        /// <seealso cref="IDisposable"/>
        private sealed class NoopDisposable : IDisposable
        {
            /// <summary>
            /// Disposes this instance
            /// </summary>
            public void Dispose()
            {
            }
        }

        /// <summary>
        /// Tests that scene input and animator branch edges
        /// </summary>
        [Fact]
        public void SceneInputAndAnimatorBranchEdges()
        {
            InputRawState raw = new InputRawState();
            raw.Set("key:A", 0f);
            Assert.False(raw.IsHeld("key:A"));
            SceneInputSystem input = new SceneInputSystem();
            input.SetRaw(raw);
            input.SetRaw(null);
            input.BeginStep();
            Assert.Equal(0f, input.MoveX);

            SceneAnimatorBlendSpace1D space = new SceneAnimatorBlendSpace1D();
            space.Add(0f, 10).Add(10f, 20).Add(20f, 30);
            List<SceneAnimatorBlendWeight> weights = space.Evaluate(15f);
            Assert.Equal(2, weights.Count);
            SceneAnimatorBlendSpace1D one = new SceneAnimatorBlendSpace1D();
            one.Add(5f, 7);
            Assert.Single(one.Evaluate(0f));

            SceneAnimatorStateMachine machine = new SceneAnimatorStateMachine();
            machine.AddParameter("B", SceneAnimatorParameterKind.Bool, boolDefault: true);
            machine.AddParameter("Speed", SceneAnimatorParameterKind.Float, floatDefault: 2f);
            machine.AddState("A", 1, isDefault: true);
            machine.AddState("B", 2);
            SceneAnimatorTransition transition = machine.AddTransition("A", "B", 0, 0f, -1f,
                SceneAnimatorCondition.Bool("B", true));
            transition.ConsumeTriggers = true;
            Assert.True(machine.Initialize(out string error), error);
            machine.Update(0.016f);
            Assert.Equal("B", machine.CurrentState);

            SceneAnimatorStateMachine anyMachine = new SceneAnimatorStateMachine();
            anyMachine.AddState("A", 1, isDefault: true);
            anyMachine.AddState("B", 2);
            anyMachine.AddTransition(SceneAnimatorTransition.AnyState, "B", 0, 0f, -1f);
            anyMachine.AddTransition("A", "B", 0, 0f, -1f);
            MethodInfo select = typeof(SceneAnimatorStateMachine).GetMethod("SelectTransition",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(select);
            Assert.NotNull(select.Invoke(anyMachine, new object[] { null }));
        }
    }
}
