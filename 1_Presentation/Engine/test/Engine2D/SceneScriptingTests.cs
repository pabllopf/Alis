using System;
using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for precompiled C# scripts, lifecycle, error policy, events, scheduler and service scope.</summary>
    public class SceneScriptingTests
    {
        /// <summary>
        /// The lifecycle script class
        /// </summary>
        /// <seealso cref="SceneScriptBehaviour"/>
        private sealed class LifecycleScript : SceneScriptBehaviour
        {
            /// <summary>
            /// Ons the create
            /// </summary>
            public override void OnCreate() => Context.SetInt("Creates", Context.GetInt("Creates") + 1);
            /// <summary>
            /// Ons the enable
            /// </summary>
            public override void OnEnable() => Context.SetInt("Enables", Context.GetInt("Enables") + 1);
            /// <summary>
            /// Ons the start
            /// </summary>
            public override void OnStart() => Context.SetInt("Starts", Context.GetInt("Starts") + 1);
            /// <summary>
            /// Ons the disable
            /// </summary>
            public override void OnDisable() => Context.SetInt("Disables", Context.GetInt("Disables") + 1);
            /// <summary>
            /// Ons the destroy
            /// </summary>
            public override void OnDestroy() => Context.SetInt("Destroys", Context.GetInt("Destroys") + 1);
            /// <summary>
            /// Ons the fixed update using the specified dt
            /// </summary>
            /// <param name="dt">The dt</param>
            public override void OnFixedUpdate(float dt) => Context.SetInt("Fixed", Context.GetInt("Fixed") + 1);
            /// <summary>
            /// Ons the update using the specified dt
            /// </summary>
            /// <param name="dt">The dt</param>
            public override void OnUpdate(float dt) => Context.SetInt("Updates", Context.GetInt("Updates") + 1);
            /// <summary>
            /// Ons the late update using the specified dt
            /// </summary>
            /// <param name="dt">The dt</param>
            public override void OnLateUpdate(float dt) => Context.SetInt("Late", Context.GetInt("Late") + 1);
        }

        /// <summary>
        /// The throw script class
        /// </summary>
        /// <seealso cref="SceneScriptBehaviour"/>
        private sealed class ThrowScript : SceneScriptBehaviour
        {
            /// <summary>
            /// Ons the update using the specified dt
            /// </summary>
            /// <param name="dt">The dt</param>
            /// <exception cref="InvalidOperationException">boom from script</exception>
            public override void OnUpdate(float dt)
            {
                Context.SetInt("Runs", Context.GetInt("Runs") + 1);
                throw new InvalidOperationException("boom from script");
            }
        }

        /// <summary>
        /// The destroy script class
        /// </summary>
        /// <seealso cref="SceneScriptBehaviour"/>
        private sealed class DestroyScript : SceneScriptBehaviour
        {
            /// <summary>
            /// Ons the update using the specified dt
            /// </summary>
            /// <param name="dt">The dt</param>
            public override void OnUpdate(float dt)
            {
                int runs = Context.GetInt("Runs") + 1;
                Context.SetInt("Runs", runs);
                if (runs == 1)
                {
                    Context.RequestDestroy();
                }
            }

            /// <summary>
            /// Ons the late update using the specified dt
            /// </summary>
            /// <param name="dt">The dt</param>
            public override void OnLateUpdate(float dt) => Context.SetInt("LateRuns", Context.GetInt("LateRuns") + 1);
            /// <summary>
            /// Ons the disable
            /// </summary>
            public override void OnDisable() => Context.SetInt("Disables", Context.GetInt("Disables") + 1);
            /// <summary>
            /// Ons the destroy
            /// </summary>
            public override void OnDestroy() => Context.SetInt("Destroys", Context.GetInt("Destroys") + 1);
        }

        /// <summary>
        /// Creates the registry
        /// </summary>
        /// <returns>The registry</returns>
        private static SceneScriptRegistry CreateRegistry()
        {
            SceneScriptRegistry registry = new SceneScriptRegistry();
            Assert.True(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "test.lifecycle",
                Factory = () => new LifecycleScript(),
                Fields =
                {
                    SceneScriptFieldDefinition.Int("Creates", 0, 0, 100),
                    SceneScriptFieldDefinition.Int("Enables", 0, 0, 100),
                    SceneScriptFieldDefinition.Int("Starts", 0, 0, 100),
                    SceneScriptFieldDefinition.Int("Disables", 0, 0, 100),
                    SceneScriptFieldDefinition.Int("Destroys", 0, 0, 100),
                    SceneScriptFieldDefinition.Int("Fixed", 0, 0, 1000),
                    SceneScriptFieldDefinition.Int("Updates", 0, 0, 1000),
                    SceneScriptFieldDefinition.Int("Late", 0, 0, 1000),
                    SceneScriptFieldDefinition.Int("Count", 5, 0, 10),
                    SceneScriptFieldDefinition.Float("Speed", 1.5f, 0f, 10f),
                    SceneScriptFieldDefinition.String("Label", "default"),
                    SceneScriptFieldDefinition.Bool("Flag", false)
                }
            }, out string error), error);
            Assert.True(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "test.throw",
                Factory = () => new ThrowScript(),
                Fields = { SceneScriptFieldDefinition.Int("Runs", 0, 0, 100) }
            }, out error), error);
            Assert.True(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "test.destroy",
                Factory = () => new DestroyScript(),
                Fields =
                {
                    SceneScriptFieldDefinition.Int("Runs", 0, 0, 100),
                    SceneScriptFieldDefinition.Int("LateRuns", 0, 0, 100),
                    SceneScriptFieldDefinition.Int("Disables", 0, 0, 100),
                    SceneScriptFieldDefinition.Int("Destroys", 0, 0, 100)
                }
            }, out error), error);
            return registry;
        }

        /// <summary>
        /// Adds the object using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <returns>The obj</returns>
        private static SceneObject AddObject(SceneDocument scene, int id, string name)
        {
            SceneObject obj = new SceneObject { Id = id, Name = name, Position = new Vector2F(id * 10f, 0f) };
            scene.Objects.Add(obj);
            scene.NextId = Math.Max(scene.NextId, id + 1);
            return obj;
        }

        /// <summary>
        /// Tests that registry defaults validation and duplicate registration
        /// </summary>
        [Fact]
        public void Registry_DefaultsValidationAndDuplicateRegistration()
        {
            SceneScriptRegistry registry = CreateRegistry();
            SceneObject owner = new SceneObject { Id = 1 };
            Assert.True(registry.TryAttach(owner, "test.lifecycle", out SceneScriptAttachment attachment, out string error), error);
            Assert.Equal(1, attachment.LocalId);
            Assert.Equal(5, attachment.Fields["Count"].AsInt());
            Assert.Equal(1.5f, attachment.Fields["Speed"].AsFloat());
            Assert.Equal("default", attachment.Fields["Label"].AsString());
            Assert.False(attachment.Fields["Flag"].AsBool());
            Assert.True(registry.TryValidateAttachment(attachment, out error), error);

            Assert.False(registry.TrySetField(attachment, "Count", SceneSaveValue.String("bad"), out error));
            Assert.Contains("integer", error);
            Assert.False(registry.TrySetField(attachment, "Count", SceneSaveValue.Int(11), out error));
            Assert.Contains("outside", error);
            Assert.False(registry.TrySetField(attachment, "Speed", SceneSaveValue.Float(float.NaN), out error));
            Assert.False(registry.TrySetField(attachment, "Missing", SceneSaveValue.Int(1), out error));
            Assert.True(registry.TrySetField(attachment, "Count", SceneSaveValue.Int(10), out error), error);
            Assert.Equal(10, attachment.Fields["Count"].AsInt());

            Assert.False(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "test.lifecycle", Factory = () => new LifecycleScript()
            }, out error));
            Assert.Contains("already registered", error);
            Assert.False(registry.TryAttach(owner, "missing.type", out _, out error));
            Assert.Contains("Unknown script type", error);

            Assert.True(registry.TryAttach(owner, "test.lifecycle", out SceneScriptAttachment second, out error), error);
            Assert.Equal(2, second.LocalId);
            Assert.True(registry.Remove(owner, 1));
            Assert.False(registry.Remove(owner, 99));
        }

        /// <summary>
        /// Tests that lifecycle create enable start update disable reenable destroy
        /// </summary>
        [Fact]
        public void Lifecycle_CreateEnableStartUpdateDisableReenableDestroy()
        {
            SceneScriptRegistry registry = CreateRegistry();
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            SceneObject obj = AddObject(scene, 1, "Actor");
            Assert.True(registry.TryAttach(obj, "test.lifecycle", out SceneScriptAttachment attachment, out _));
            using SceneRuntime runtime = new SceneRuntime(scene, null, registry);

            runtime.Step(0.016f);
            Assert.Equal(1, attachment.Fields["Creates"].AsInt());
            Assert.Equal(1, attachment.Fields["Enables"].AsInt());
            Assert.Equal(1, attachment.Fields["Starts"].AsInt());
            Assert.Equal(1, attachment.Fields["Fixed"].AsInt());
            Assert.Equal(1, attachment.Fields["Updates"].AsInt());
            Assert.Equal(1, attachment.Fields["Late"].AsInt());

            runtime.Step(0.016f);
            Assert.Equal(1, attachment.Fields["Starts"].AsInt());
            Assert.Equal(2, attachment.Fields["Updates"].AsInt());

            obj.Active = false;
            runtime.Step(0.016f);
            Assert.Equal(1, attachment.Fields["Disables"].AsInt());
            Assert.Equal(2, attachment.Fields["Updates"].AsInt());
            runtime.Step(0.016f);
            Assert.Equal(1, attachment.Fields["Disables"].AsInt());

            obj.Active = true;
            runtime.Step(0.016f);
            Assert.Equal(2, attachment.Fields["Enables"].AsInt());
            Assert.Equal(1, attachment.Fields["Starts"].AsInt());
            Assert.Equal(3, attachment.Fields["Updates"].AsInt());

            attachment.Enabled = false;
            runtime.Step(0.016f);
            Assert.Equal(2, attachment.Fields["Disables"].AsInt());
            Assert.Equal(3, attachment.Fields["Updates"].AsInt());
        }

        /// <summary>
        /// Tests that error policy attributes errors and disables or continues
        /// </summary>
        [Fact]
        public void ErrorPolicy_AttributesErrorsAndDisablesOrContinues()
        {
            SceneScriptRegistry registry = CreateRegistry();
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            SceneObject thrower = AddObject(scene, 1, "Thrower");
            SceneObject healthy = AddObject(scene, 2, "Healthy");
            Assert.True(registry.TryAttach(thrower, "test.throw", out SceneScriptAttachment throwAttach, out _));
            Assert.True(registry.TryAttach(healthy, "test.lifecycle", out SceneScriptAttachment healthyAttach, out _));
            using SceneRuntime runtime = new SceneRuntime(scene, null, registry);
            runtime.CSharpScripts.ErrorPolicy = SceneScriptErrorPolicy.DisableScript;

            runtime.Step(0.016f);
            Assert.Single(runtime.CSharpScripts.Errors);
            SceneScriptError error = runtime.CSharpScripts.LastError;
            Assert.Equal(1, error.ObjectId);
            Assert.Equal("test.throw", error.TypeId);
            Assert.Equal("Update", error.Phase);
            Assert.Contains("boom from script", error.Message);
            Assert.Equal("InvalidOperationException", error.ExceptionType);
            Assert.False(throwAttach.Enabled);
            Assert.Equal(1, throwAttach.Fields["Runs"].AsInt());
            Assert.Equal(1, healthyAttach.Fields["Updates"].AsInt());

            runtime.Step(0.016f);
            Assert.Single(runtime.CSharpScripts.Errors);
            Assert.Equal(1, throwAttach.Fields["Runs"].AsInt());
            Assert.Equal(2, healthyAttach.Fields["Updates"].AsInt());

            // LogAndContinue keeps running and records each failure.
            SceneScriptRegistry registry2 = CreateRegistry();
            SceneDocument scene2 = new SceneDocument { Gravity = 0f };
            SceneObject thrower2 = AddObject(scene2, 3, "Thrower2");
            Assert.True(registry2.TryAttach(thrower2, "test.throw", out SceneScriptAttachment attach2, out _));
            using SceneRuntime runtime2 = new SceneRuntime(scene2, null, registry2);
            runtime2.CSharpScripts.ErrorPolicy = SceneScriptErrorPolicy.LogAndContinue;
            runtime2.Step(0.016f);
            runtime2.Step(0.016f);
            Assert.Equal(2, runtime2.CSharpScripts.Errors.Count);
            Assert.Equal(2, attach2.Fields["Runs"].AsInt());
            Assert.True(attach2.Enabled);

            // StopRuntime halts further steps.
            SceneScriptRegistry registry3 = CreateRegistry();
            SceneDocument scene3 = new SceneDocument { Gravity = 0f };
            SceneObject thrower3 = AddObject(scene3, 4, "Thrower3");
            Assert.True(registry3.TryAttach(thrower3, "test.throw", out SceneScriptAttachment attach3, out _));
            using SceneRuntime runtime3 = new SceneRuntime(scene3, null, registry3);
            runtime3.CSharpScripts.ErrorPolicy = SceneScriptErrorPolicy.StopRuntime;
            runtime3.Step(0.016f);
            runtime3.Step(0.016f);
            Assert.True(runtime3.CSharpScripts.Stopped);
            Assert.Equal(1, attach3.Fields["Runs"].AsInt());
        }

        /// <summary>
        /// Tests that deferred destroy removes at barrier and runs disable destroy once
        /// </summary>
        [Fact]
        public void DeferredDestroy_RemovesAtBarrierAndRunsDisableDestroyOnce()
        {
            SceneScriptRegistry registry = CreateRegistry();
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            SceneObject doomed = AddObject(scene, 1, "Doomed");
            SceneObject survivor = AddObject(scene, 2, "Survivor");
            Assert.True(registry.TryAttach(doomed, "test.destroy", out SceneScriptAttachment attach, out _));
            Assert.True(registry.TryAttach(survivor, "test.lifecycle", out SceneScriptAttachment survivorAttach, out _));
            using SceneRuntime runtime = new SceneRuntime(scene, null, registry);

            runtime.Step(0.016f);
            Assert.Null(scene.FindObject(1));
            Assert.NotNull(scene.FindObject(2));
            Assert.Equal(1, attach.Fields["Runs"].AsInt());
            Assert.Equal(0, attach.Fields["LateRuns"].AsInt());
            Assert.Equal(1, attach.Fields["Disables"].AsInt());
            Assert.Equal(1, attach.Fields["Destroys"].AsInt());
            Assert.Equal(1, survivorAttach.Fields["Updates"].AsInt());

            runtime.Step(0.016f);
            Assert.Equal(1, attach.Fields["Runs"].AsInt());
            Assert.Equal(1, attach.Fields["Disables"].AsInt());
            Assert.Equal(2, survivorAttach.Fields["Updates"].AsInt());
        }

        /// <summary>
        /// Tests that event bus typed order deferred and owner cleanup
        /// </summary>
        [Fact]
        public void EventBus_TypedOrderDeferredAndOwnerCleanup()
        {
            SceneEventBus bus = new SceneEventBus();
            List<string> calls = new List<string>();
            SceneEventSubscription sub1 = bus.Subscribe<int>(1, value => calls.Add("a" + value));
            IDisposable sub2 = bus.Subscribe<int>(1, value => calls.Add("b" + value));
            bus.Subscribe<string>(2, value => calls.Add("s" + value));

            Assert.Equal(2, bus.Emit(5));
            Assert.Equal(new[] { "a5", "b5" }, calls);
            sub2.Dispose();
            calls.Clear();
            Assert.Equal(1, bus.Emit(6));
            Assert.Equal(new[] { "a6" }, calls);

            calls.Clear();
            bus.EmitDeferred(7);
            Assert.Empty(calls);
            Assert.Equal(1, bus.PendingDeferredCount);
            Assert.Equal(1, bus.FlushDeferred());
            Assert.Equal(new[] { "a7" }, calls);

            bus.DisposeOwner(1);
            calls.Clear();
            Assert.Equal(0, bus.Emit(8));
            Assert.Equal(1, bus.Emit("x"));
            Assert.Equal(new[] { "sx" }, calls);
            sub1.Dispose();
            bus.Clear();
            Assert.Equal(0, bus.Emit("y"));
            Assert.Equal(0, bus.PendingDeferredCount);
        }

        /// <summary>
        /// Tests that scheduler respects ticks seconds and cancellation
        /// </summary>
        [Fact]
        public void Scheduler_RespectsTicksSecondsAndCancellation()
        {
            SceneScriptRegistry registry = CreateRegistry();
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            SceneObject obj = AddObject(scene, 1, "Actor");
            using SceneRuntime runtime = new SceneRuntime(scene, null, registry);

            int ticks = 0;
            int seconds = 0;
            int cancelled = 0;
            runtime.Scheduler.AfterTicks(2, 2, () => ticks++);
            runtime.Scheduler.AfterSeconds(2, 0.1f, () => seconds++);
            SceneScriptTask task = runtime.Scheduler.AfterTicks(1, 1, () => cancelled++);
            task.Cancel();
            runtime.Scheduler.AfterTicks(1, 1, () => cancelled++);
            runtime.Scheduler.CancelOwner(1);

            runtime.Step(0.05f);
            Assert.Equal(0, ticks);
            Assert.Equal(0, seconds);
            Assert.Equal(0, cancelled);
            runtime.Step(0.05f);
            Assert.Equal(1, ticks);
            Assert.Equal(1, seconds);
            Assert.Equal(0, cancelled);
            runtime.Step(0.05f);
            Assert.Equal(1, ticks);
            Assert.Equal(1, seconds);
            Assert.Equal(0, runtime.Scheduler.PendingCount);
        }

        /// <summary>
        /// Tests that services are singleton per runtime
        /// </summary>
        [Fact]
        public void Services_AreSingletonPerRuntime()
        {
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            using SceneRuntime runtime = new SceneRuntime(scene);
            object service = new object();
            Assert.True(runtime.Services.Register(service));
            Assert.False(runtime.Services.Register(new object()));
            Assert.Same(service, runtime.Services.Get<object>());
            Assert.True(runtime.Services.TryGet(out object found));
            Assert.Same(service, found);
            Assert.Throws<InvalidOperationException>(() => runtime.Services.Get<string>());
            Assert.True(runtime.Services.Unregister<object>());
            Assert.False(runtime.Services.TryGet(out object _));
        }

        /// <summary>
        /// Tests that scripts round trip through scene document codec
        /// </summary>
        [Fact]
        public void Scripts_RoundTripThroughSceneDocumentCodec()
        {
            SceneScriptRegistry registry = CreateRegistry();
            SceneDocument scene = new SceneDocument { Name = "Script Scene", Gravity = 0f };
            SceneObject obj = AddObject(scene, 1, "Actor");
            Assert.True(registry.TryAttach(obj, "test.lifecycle", out SceneScriptAttachment attachment, out _));
            Assert.True(registry.TrySetField(attachment, "Count", SceneSaveValue.Int(9), out _));
            Assert.True(registry.TrySetField(attachment, "Speed", SceneSaveValue.Float(3.25f), out _));
            Assert.True(registry.TrySetField(attachment, "Label", SceneSaveValue.String("hero"), out _));
            Assert.True(registry.TrySetField(attachment, "Flag", SceneSaveValue.Bool(true), out _));

            string json = SceneDocumentCodec.Serialize(scene);
            Assert.True(SceneDocumentCodec.TryDeserialize(json, out SceneDocument loaded), "deserialize");
            SceneObject loadedObj = loaded.FindObject(1);
            Assert.Single(loadedObj.Scripts);
            SceneScriptAttachment loadedAttachment = loadedObj.Scripts[0];
            Assert.Equal("test.lifecycle", loadedAttachment.TypeId);
            Assert.Equal(1, loadedAttachment.LocalId);
            Assert.True(loadedAttachment.Enabled);
            Assert.Equal(9, loadedAttachment.Fields["Count"].AsInt());
            Assert.Equal(3.25f, loadedAttachment.Fields["Speed"].AsFloat());
            Assert.Equal("hero", loadedAttachment.Fields["Label"].AsString());
            Assert.True(loadedAttachment.Fields["Flag"].AsBool());

            using SceneRuntime runtime = new SceneRuntime(loaded, null, registry);
            runtime.Step(0.016f);
            Assert.Equal(1, loadedAttachment.Fields["Updates"].AsInt());
            Assert.Equal(9, loadedAttachment.Fields["Count"].AsInt());
        }
    }
}
