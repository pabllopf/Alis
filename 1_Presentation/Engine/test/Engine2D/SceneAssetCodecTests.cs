using System;
using System.Collections.Generic;
using System.Text;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>
    ///     Tests for standalone deterministic codecs covering prefabs, reusable timelines,
    ///     animator state machines and skeletons.
    /// </summary>
    public class SceneAssetCodecTests
    {
        /// <summary>
        /// Creates the prefab
        /// </summary>
        /// <returns>The prefab</returns>
        private static ScenePrefab CreatePrefab()
        {
            ScenePrefab prefab = new ScenePrefab
            {
                Id = "enemy",
                Name = "Enemy Prefab",
                RootLocalId = 1
            };
            prefab.Objects.Add(new SceneObject
            {
                Id = 1,
                Name = "Enemy",
                Position = new Vector2F(10f, 20f),
                Size = new Vector2F(40f, 40f),
                Color = new Vector4F(0.8f, 0.2f, 0.1f, 1f),
                PhysicsEnabled = true,
                Behaviors = new List<SceneBehavior>
                {
                    new SceneBehavior
                    {
                        Name = "Patrol",
                        Kind = SceneBehaviorKind.Patrol,
                        Range = 90f,
                        Speed = 55f,
                        Actions = new List<SceneAction>
                        {
                            new SceneAction {Kind = SceneActionKind.PlayAudio, ClipId = 2}
                        }
                    }
                }
            });
            prefab.Objects.Add(new SceneObject
            {
                Id = 2,
                Name = "Weapon",
                Position = new Vector2F(35f, 20f),
                Size = new Vector2F(12f, 8f)
            });
            return prefab;
        }

        /// <summary>
        /// Tests that prefab codec round trips objects overrides nesting and library
        /// </summary>
        [Fact]
        public void PrefabCodec_RoundTripsObjectsOverridesNestingAndLibrary()
        {
            ScenePrefab basePrefab = CreatePrefab();
            ScenePrefab variant = new ScenePrefab
            {
                Id = "elite-enemy",
                Name = "Elite Enemy",
                BasePrefabId = "enemy",
                RootLocalId = 1
            };
            variant.Overrides.Add(PrefabOverride.SetFloat(1, "Speed", 2.5f));
            variant.Overrides.Add(PrefabOverride.SetVector2(1, "Position", new Vector2F(7f, 8f)));
            variant.Overrides.Add(PrefabOverride.SetColor(2, "Color", new Vector4F(0.1f, 0.2f, 0.3f, 1f)));
            variant.Overrides.Add(PrefabOverride.SetString(1, "Name", "Elite"));
            variant.Overrides.Add(PrefabOverride.SetInt(1, "Layer", 3));
            variant.Overrides.Add(PrefabOverride.SetBool(1, "Visible", true));
            variant.Overrides.Add(PrefabOverride.Add(new SceneObject
            {
                Id = 3,
                Name = "Aura",
                Position = new Vector2F(20f, 20f),
                Size = new Vector2F(60f, 60f)
            }));
            variant.Overrides.Add(PrefabOverride.Remove(2));
            variant.NestedPrefabs.Add(new PrefabNesting
            {
                PrefabId = "enemy",
                RootLocalId = 4,
                Offset = new Vector2F(100f, 0f)
            });

            string singleJson = ScenePrefabCodec.Serialize(basePrefab);
            Assert.True(ScenePrefabCodec.TryDeserialize(singleJson, out ScenePrefab parsedBase, out string error), error);
            Assert.Equal("enemy", parsedBase.Id);
            Assert.Equal(2, parsedBase.Objects.Count);
            SceneObject root = parsedBase.Objects[0];
            Assert.Equal(10f, root.Position.X, 3);
            Assert.Equal(20f, root.Position.Y, 3);
            Assert.Single(root.Behaviors);
            Assert.Equal(SceneBehaviorKind.Patrol, root.Behaviors[0].Kind);
            Assert.Equal(SceneActionKind.PlayAudio, root.Behaviors[0].Actions[0].Kind);

            string variantJson = ScenePrefabCodec.Serialize(variant);
            Assert.True(ScenePrefabCodec.TryDeserialize(variantJson, out ScenePrefab parsedVariant, out error), error);
            Assert.Equal("enemy", parsedVariant.BasePrefabId);
            Assert.Equal(8, parsedVariant.Overrides.Count);
            Assert.Equal(2.5f, parsedVariant.Overrides[0].FloatValue, 3);
            Assert.Equal(new Vector2F(7f, 8f), parsedVariant.Overrides[1].VectorValue);
            Assert.Equal(new Vector4F(0.1f, 0.2f, 0.3f, 1f), parsedVariant.Overrides[2].ColorValue);
            Assert.Equal("Elite", parsedVariant.Overrides[3].StringValue);
            Assert.Equal(3, parsedVariant.Overrides[4].IntValue);
            Assert.True(parsedVariant.Overrides[5].BoolValue);
            Assert.NotNull(parsedVariant.Overrides[6].AddedEntity);
            Assert.Equal("Aura", parsedVariant.Overrides[6].AddedEntity.Name);
            Assert.Equal(PrefabOverrideKind.RemoveEntity, parsedVariant.Overrides[7].Kind);
            Assert.Single(parsedVariant.NestedPrefabs);
            Assert.Equal(100f, parsedVariant.NestedPrefabs[0].Offset.X, 3);

            ScenePrefabLibrary library = new ScenePrefabLibrary();
            Assert.True(library.Register(basePrefab, out error), error);
            Assert.True(library.Register(variant, out error), error);
            string libraryJson = ScenePrefabLibraryCodec.Serialize(library);
            Assert.True(ScenePrefabLibraryCodec.TryDeserialize(libraryJson, out ScenePrefabLibrary loaded, out error), error);
            Assert.Equal(new[] {"elite-enemy", "enemy"}, loaded.PrefabIds);
            Assert.True(loaded.TryResolve("elite-enemy", out ResolvedPrefab resolved, out error), error);
            Assert.Contains(resolved.Objects, item => item.Name == "Aura");
            Assert.Equal("Elite", resolved.Find(1).Name);

            Assert.False(ScenePrefabCodec.TryDeserialize("{\"SchemaVersion\":99,\"Id\":\"x\"}", out _, out _));
            Assert.False(ScenePrefabCodec.TryDeserialize("{bad", out _, out _));
            Assert.False(ScenePrefabCodec.TryDeserialize("{\"SchemaVersion\":1,\"RootLocalId\":1,\"Objects\":[]}", out _, out _));
            ScenePrefab broken = CreatePrefab();
            broken.Objects.Add(broken.Objects[0].Clone());
            Assert.False(ScenePrefabCodec.TryDeserialize(ScenePrefabCodec.Serialize(broken), out _, out _));
            Assert.False(ScenePrefabLibraryCodec.TryDeserialize(
                "{\"SchemaVersion\":1,\"Prefabs\":[" + ScenePrefabCodec.Serialize(basePrefab) + "," +
                ScenePrefabCodec.Serialize(basePrefab) + "]}", out _, out _));
        }

        /// <summary>
        /// Tests that timeline codec round trips tracks events interpolation and libraries
        /// </summary>
        [Fact]
        public void TimelineCodec_RoundTripsTracksEventsInterpolationAndLibraries()
        {
            SceneAnimationTimeline timeline = new SceneAnimationTimeline
            {
                Id = 4,
                Name = "Hero Run",
                Duration = 2f,
                LoopMode = SceneAnimationLoopMode.PingPong,
                Speed = 1.5f
            };
            SceneAnimationTrack position = timeline.GetOrCreateTrack(3, SceneAnimationPropertyKind.Position);
            position.SetKey(new SceneAnimationKey
            {
                Time = 0f,
                VectorValue = new Vector2F(0f, 0f),
                Interpolation = SceneAnimationInterpolation.Linear
            });
            position.SetKey(new SceneAnimationKey
            {
                Time = 1f,
                VectorValue = new Vector2F(10f, 20f),
                Interpolation = SceneAnimationInterpolation.Cubic,
                TangentIn = 2f,
                TangentOut = 3f
            });
            position.SetKey(new SceneAnimationKey
            {
                Time = 2f,
                VectorValue = new Vector2F(30f, 40f),
                Interpolation = SceneAnimationInterpolation.Step
            });
            SceneAnimationTrack rotation = timeline.GetOrCreateTrack(3, SceneAnimationPropertyKind.Rotation);
            rotation.SetKey(new SceneAnimationKey {Time = 0f, FloatValue = 0f});
            rotation.SetKey(new SceneAnimationKey {Time = 2f, FloatValue = 180f});
            SceneAnimationTrack color = timeline.GetOrCreateTrack(4, SceneAnimationPropertyKind.Color);
            color.SetKey(new SceneAnimationKey {Time = 0f, ColorValue = new Vector4F(1f, 0f, 0f, 1f)});
            color.SetKey(new SceneAnimationKey {Time = 2f, ColorValue = new Vector4F(0f, 0f, 1f, 0.5f)});
            SceneAnimationTrack frame = timeline.GetOrCreateTrack(5, SceneAnimationPropertyKind.SpriteFrame);
            frame.SetKey(new SceneAnimationKey {Time = 0f, IntValue = 0});
            frame.SetKey(new SceneAnimationKey {Time = 1f, IntValue = 4});
            SceneAnimationTrack flip = timeline.GetOrCreateTrack(5, SceneAnimationPropertyKind.FlipX);
            flip.SetKey(new SceneAnimationKey {Time = 0f, BoolValue = false});
            flip.SetKey(new SceneAnimationKey {Time = 1f, BoolValue = true});
            timeline.Events.Add(new SceneAnimationTimelineEvent
            {
                Time = 0.5f,
                Name = "Footstep",
                StringParameter = "left",
                FloatParameter = 0.25f,
                AudioClipId = 2
            });

            string json = SceneAnimationTimelineCodec.Serialize(timeline);
            Assert.True(SceneAnimationTimelineCodec.TryDeserialize(json, out SceneAnimationTimeline parsed, out string error), error);
            Assert.Equal(4, parsed.Id);
            Assert.Equal("Hero Run", parsed.Name);
            Assert.Equal(SceneAnimationLoopMode.PingPong, parsed.LoopMode);
            Assert.Equal(1.5f, parsed.Speed, 3);
            Assert.Equal(5, parsed.Tracks.Count);
            Assert.Equal(3, parsed.Tracks[0].Keys.Count);
            SceneAnimationKey cubic = parsed.Tracks[0].Evaluate(0.5f);
            Assert.Equal(5f, cubic.VectorValue.X, 2);
            Assert.Equal(10f, cubic.VectorValue.Y, 2);
            Assert.Single(parsed.Events);
            Assert.Equal("Footstep", parsed.Events[0].Name);
            Assert.Equal(2, parsed.Events[0].AudioClipId);
            Assert.Equal(4, parsed.Tracks[3].Evaluate(1.0f).IntValue);
            Assert.True(parsed.Tracks[4].Evaluate(1.0f).BoolValue);

            string libraryJson = SceneAnimationTimelineCodec.SerializeLibrary(new[]
            {
                timeline,
                new SceneAnimationTimeline {Id = 1, Name = "Idle", Duration = 1f}
            });
            Assert.True(SceneAnimationTimelineCodec.TryDeserializeLibrary(libraryJson, out List<SceneAnimationTimeline> library, out error), error);
            Assert.Equal(2, library.Count);
            Assert.Equal(1, library[0].Id);
            Assert.Equal(4, library[1].Id);

            Assert.False(SceneAnimationTimelineCodec.TryDeserialize("{\"SchemaVersion\":99}", out _, out _));
            Assert.False(SceneAnimationTimelineCodec.TryDeserialize("{bad", out _, out _));
            Assert.False(SceneAnimationTimelineCodec.TryDeserialize(
                SceneAnimationTimelineCodec.Serialize(new SceneAnimationTimeline {Id = 2}), out _, out _));
            Assert.False(SceneAnimationTimelineCodec.TryDeserializeLibrary(
                "{\"SchemaVersion\":1,\"Timelines\":[" + SceneAnimationTimelineCodec.Serialize(timeline) + "," +
                SceneAnimationTimelineCodec.Serialize(timeline) + "]}", out _, out _));
            Assert.False(SceneAnimationTimelineCodec.TryDeserializeLibrary("{bad", out _, out _));
        }

        /// <summary>
        /// Tests that animator codec round trips parameters states transitions and rejects invalid graphs
        /// </summary>
        [Fact]
        public void AnimatorCodec_RoundTripsParametersStatesTransitionsAndRejectsInvalidGraphs()
        {
            SceneAnimatorStateMachine machine = new SceneAnimatorStateMachine
            {
                Name = "Hero Controller",
                MaxTransitionsPerTick = 4
            };
            machine.AddParameter("grounded", SceneAnimatorParameterKind.Bool, true);
            machine.AddParameter("speed", SceneAnimatorParameterKind.Float, false, 0, 1.25f);
            machine.AddParameter("combo", SceneAnimatorParameterKind.Int, false, 2);
            machine.AddParameter("jump", SceneAnimatorParameterKind.Trigger);
            machine.AddState("Idle", 1, true, 1f, 1f);
            machine.AddState("Run", 2, false, 1.25f, 0.5f);
            machine.AddState("Jump", 3, false, 2f, 0.2f);
            SceneAnimatorTransition run = machine.AddTransition("Idle", "Run", 2, 0.15f, -1f,
                SceneAnimatorCondition.Compare("speed", SceneAnimatorConditionMode.Greater, 0.1f),
                SceneAnimatorCondition.Bool("grounded", true));
            run.ConsumeTriggers = false;
            run.AllowSelf = true;
            machine.AddTransition("Any", "Jump", 5, 0.05f, -1f, SceneAnimatorCondition.Trigger("jump"));

            string json = SceneAnimatorStateMachineCodec.Serialize(machine);
            Assert.True(SceneAnimatorStateMachineCodec.TryDeserialize(json, out SceneAnimatorStateMachine parsed, out string error), error);
            Assert.Equal("Hero Controller", parsed.Name);
            Assert.Equal(4, parsed.MaxTransitionsPerTick);
            Assert.Equal(3, parsed.States.Count);
            Assert.Equal(2, parsed.Transitions.Count);
            Assert.Equal("Idle", parsed.CurrentState);
            Assert.Equal(4, parsed.GetParameters().Count);
            Assert.True(parsed.TryGetParameter("grounded", out SceneAnimatorParameter grounded));
            Assert.True(grounded.BoolValue);
            Assert.True(parsed.TryGetParameter("speed", out SceneAnimatorParameter speed));
            Assert.Equal(1.25f, speed.FloatValue, 3);
            Assert.True(parsed.TryGetParameter("combo", out SceneAnimatorParameter combo));
            Assert.Equal(2, combo.IntValue);
            Assert.Equal(2, parsed.Transitions[0].Conditions.Count);
            Assert.Equal(SceneAnimatorConditionMode.Greater, parsed.Transitions[0].Conditions[0].Mode);
            Assert.False(parsed.Transitions[0].ConsumeTriggers);
            Assert.True(parsed.Transitions[0].AllowSelf);
            Assert.Equal(SceneAnimatorTransition.AnyState, parsed.Transitions[1].FromState);

            Assert.False(SceneAnimatorStateMachineCodec.TryDeserialize("{\"SchemaVersion\":99}", out _, out _));
            Assert.False(SceneAnimatorStateMachineCodec.TryDeserialize("{bad", out _, out _));
            Assert.False(SceneAnimatorStateMachineCodec.TryDeserialize(
                SceneAnimatorStateMachineCodec.Serialize(new SceneAnimatorStateMachine()), out _, out _));

            SceneAnimatorStateMachine invalidTransition = new SceneAnimatorStateMachine();
            invalidTransition.AddState("Idle", 0, true);
            invalidTransition.AddTransition("Idle", "Missing");
            Assert.False(SceneAnimatorStateMachineCodec.TryDeserialize(
                SceneAnimatorStateMachineCodec.Serialize(invalidTransition), out _, out error));
            Assert.Contains("Missing", error, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Tests that skeleton codec round trips hierarchy slots bind pose and rejects invalid data
        /// </summary>
        [Fact]
        public void SkeletonCodec_RoundTripsHierarchySlotsBindPoseAndRejectsInvalidData()
        {
            SceneSkeleton skeleton = new SceneSkeleton {Name = "Hero Rig" };
            Assert.True(skeleton.TryAddBone(new SceneBone
            {
                Id = 1, Name = "Root", ParentId = 0, LocalPosition = new Vector2F(1f, 2f), Length = 10f
            }, out string error), error);
            Assert.True(skeleton.TryAddBone(new SceneBone
            {
                Id = 2, Name = "Arm", ParentId = 1, LocalPosition = new Vector2F(5f, 0f), LocalRotation = 30f,
                LocalScale = new Vector2F(1.5f, 1.5f), Length = 25f
            }, out error), error);
            Assert.True(skeleton.TryAddBone(new SceneBone
            {
                Id = 3, Name = "Hand", ParentId = 2, LocalPosition = new Vector2F(25f, 0f), Length = 8f
            }, out error), error);
            skeleton.Slots.Add(new SceneSkeletonSlot {Name = "Body", Attachment = "torso", Order = 0});
            skeleton.Slots.Add(new SceneSkeletonSlot {Name = "Weapon", Attachment = "sword", Order = 2, Visible = false});
            skeleton.CaptureBindPose();
            skeleton.FindBone(2).LocalRotation = 75f;

            string json = SceneSkeletonCodec.Serialize(skeleton);
            Assert.True(SceneSkeletonCodec.TryDeserialize(json, out SceneSkeleton parsed, out error), error);
            Assert.Equal("Hero Rig", parsed.Name);
            Assert.Equal(3, parsed.Bones.Count);
            Assert.Equal(2, parsed.FindBone(3).ParentId);
            Assert.Equal(30f, parsed.FindBone(2).LocalRotation, 3);
            Assert.Equal(1.5f, parsed.FindBone(2).LocalScale.X, 3);
            Assert.Equal(2, parsed.Slots.Count);
            Assert.Equal("sword", parsed.Slots[1].Attachment);
            Assert.False(parsed.Slots[1].Visible);
            Assert.True(parsed.HasBindPose);
            Assert.True(parsed.TryGetBindPoseBone(2, out SceneBone bind));
            Assert.Equal(30f, bind.LocalRotation, 3);

            // Rebuild from child-first JSON to prove parent order is reconstructed.
            string childFirst = "{\"SchemaVersion\":1,\"Name\":\"Order\",\"Bones\":[" +
                                "{\"Id\":2,\"Name\":\"Child\",\"ParentId\":1,\"LocalX\":1,\"LocalY\":2,\"LocalRotation\":0,\"ScaleX\":1,\"ScaleY\":1,\"Length\":5}," +
                                "{\"Id\":1,\"Name\":\"Root\",\"ParentId\":0,\"LocalX\":0,\"LocalY\":0,\"LocalRotation\":0,\"ScaleX\":1,\"ScaleY\":1,\"Length\":5}" +
                                "],\"Slots\":[],\"BindPose\":[]}";
            Assert.True(SceneSkeletonCodec.TryDeserialize(childFirst, out SceneSkeleton reordered, out error), error);
            Assert.Equal(1, reordered.FindBone(2).ParentId);
            Assert.False(reordered.HasBindPose);

            string missingParent = childFirst.Replace("\"ParentId\":0", "\"ParentId\":99");
            Assert.False(SceneSkeletonCodec.TryDeserialize(missingParent, out _, out error));
            Assert.Contains("parent", error, StringComparison.OrdinalIgnoreCase);
            string cyclic = childFirst.Replace("\"Id\":1,\"Name\":\"Root\",\"ParentId\":0", "\"Id\":1,\"Name\":\"Root\",\"ParentId\":2");
            Assert.False(SceneSkeletonCodec.TryDeserialize(cyclic, out _, out error));
            Assert.False(SceneSkeletonCodec.TryDeserialize("{\"SchemaVersion\":99}", out _, out _));
            Assert.False(SceneSkeletonCodec.TryDeserialize("{bad", out _, out _));
            string badBind = json.Replace("\"BindPose\":[{\"Id\":1", "\"BindPose\":[{\"Id\":99");
            Assert.False(SceneSkeletonCodec.TryDeserialize(badBind, out _, out _));
        }

        /// <summary>
        /// Tests that scene document codec object json round trips complex object
        /// </summary>
        [Fact]
        public void SceneDocumentCodec_ObjectJsonRoundTripsComplexObject()
        {
            SceneObject sceneObject = new SceneObject
            {
                Id = 9,
                Name = "Complex",
                Position = new Vector2F(12f, 34f),
                Size = new Vector2F(80f, 40f),
                TexturePath = "Sprites/hero.png",
                PhysicsEnabled = true,
                Behaviors = new List<SceneBehavior>
                {
                    new SceneBehavior
                    {
                        Name = "Follow",
                        Kind = SceneBehaviorKind.FollowTarget,
                        TargetObjectId = 3,
                        Actions = new List<SceneAction>
                        {
                            new SceneAction {Kind = SceneActionKind.SetVelocity, Value = new Vector2F(5f, -2f)}
                        }
                    }
                },
                Scripts = new List<SceneScriptAttachment>
                {
                    new SceneScriptAttachment {LocalId = 1, TypeId = "demo.counter", Enabled = true}
                }
            };
            string json = SceneDocumentCodec.SerializeObjectJson(sceneObject);
            Assert.True(SceneDocumentCodec.TryDeserializeObjectJson(json, out SceneObject parsed));
            Assert.Equal(sceneObject.Id, parsed.Id);
            Assert.Equal(sceneObject.Name, parsed.Name);
            Assert.Equal(sceneObject.Position, parsed.Position);
            Assert.Equal(sceneObject.TexturePath, parsed.TexturePath);
            Assert.Single(parsed.Behaviors);
            Assert.Equal(SceneBehaviorKind.FollowTarget, parsed.Behaviors[0].Kind);
            Assert.Single(parsed.Scripts);
            Assert.Equal("demo.counter", parsed.Scripts[0].TypeId);
            Assert.False(SceneDocumentCodec.TryDeserializeObjectJson("{bad", out _));
            Assert.False(SceneDocumentCodec.TryDeserializeObjectJson("   ", out _));
        }
    }
}
