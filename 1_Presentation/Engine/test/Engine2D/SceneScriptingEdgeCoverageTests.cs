using System;
using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Edge coverage for script definitions, registry validation, lifecycle, scheduler, event bus and services.</summary>
    public class SceneScriptingEdgeCoverageTests
    {
        /// <summary>
        /// The probe script class
        /// </summary>
        /// <seealso cref="SceneScriptBehaviour"/>
        private sealed class ProbeScript : SceneScriptBehaviour
        {
            /// <summary>
            /// The base calls
            /// </summary>
            public int BaseCalls;
            /// <summary>
            /// The throw on start
            /// </summary>
            public bool ThrowOnStart;
            /// <summary>
            /// The throw on disable
            /// </summary>
            public bool ThrowOnDisable;
            /// <summary>
            /// The throw on destroy
            /// </summary>
            public bool ThrowOnDestroy;
            /// <summary>
            /// The throw on late
            /// </summary>
            public bool ThrowOnLate;
            /// <summary>
            /// Ons the create
            /// </summary>
            public override void OnCreate()
            {
                base.OnCreate();
                Context.SetInt("CreateCalls", Context.GetInt("CreateCalls") + 1);
            }

            /// <summary>
            /// Ons the enable
            /// </summary>
            public override void OnEnable()
            {
                base.OnEnable();
                Context.SetInt("EnableCalls", Context.GetInt("EnableCalls") + 1);
            }

            /// <summary>
            /// Ons the start
            /// </summary>
            /// <exception cref="InvalidOperationException">start failure</exception>
            public override void OnStart()
            {
                base.OnStart();
                BaseCalls++;
                if (ThrowOnStart)
                {
                    throw new InvalidOperationException("start failure");
                }

                _ = Context.Events;
                _ = Context.Scheduler;
                _ = Context.FindObject(Context.Owner.Id);
                Assert.False(Context.SetActive(99999, true));
                Assert.True(Context.SetActive(Context.Owner.Id, true));
                Context.GetFloat("Speed");
                Context.GetBool("Flag");
                Context.GetString("Label");
                Context.SetFloat("Speed", 2f);
                Context.SetBool("Flag", true);
                Context.SetString("Label", "abc");
                _ = Owner;
                _ = Runtime;
                using IDisposable subscription = Subscribe<int>(_ => { });
            }

            /// <summary>
            /// Ons the fixed update using the specified delta time
            /// </summary>
            /// <param name="deltaTime">The delta time</param>
            public override void OnFixedUpdate(float deltaTime)
            {
                base.OnFixedUpdate(deltaTime);
                BaseCalls++;
            }

            /// <summary>
            /// Ons the update using the specified delta time
            /// </summary>
            /// <param name="deltaTime">The delta time</param>
            public override void OnUpdate(float deltaTime)
            {
                base.OnUpdate(deltaTime);
                BaseCalls++;
            }

            /// <summary>
            /// Ons the late update using the specified delta time
            /// </summary>
            /// <param name="deltaTime">The delta time</param>
            /// <exception cref="InvalidOperationException">late failure</exception>
            public override void OnLateUpdate(float deltaTime)
            {
                base.OnLateUpdate(deltaTime);
                BaseCalls++;
                if (ThrowOnLate)
                {
                    throw new InvalidOperationException("late failure");
                }
            }

            /// <summary>
            /// Ons the disable
            /// </summary>
            /// <exception cref="InvalidOperationException">disable failure</exception>
            public override void OnDisable()
            {
                base.OnDisable();
                if (ThrowOnDisable)
                {
                    throw new InvalidOperationException("disable failure");
                }
            }

            /// <summary>
            /// Ons the destroy
            /// </summary>
            /// <exception cref="InvalidOperationException">destroy failure</exception>
            public override void OnDestroy()
            {
                base.OnDestroy();
                if (ThrowOnDestroy)
                {
                    throw new InvalidOperationException("destroy failure");
                }
            }
        }

        /// <summary>
        /// The null factory script class
        /// </summary>
        /// <seealso cref="SceneScriptBehaviour"/>
        private sealed class NullFactoryScript : SceneScriptBehaviour
        {
        }

        /// <summary>
        /// Creates the registry using the specified throw on start
        /// </summary>
        /// <param name="throwOnStart">The throw on start</param>
        /// <returns>The registry</returns>
        private static SceneScriptRegistry CreateRegistry(bool throwOnStart = false)
        {
            SceneScriptRegistry registry = new SceneScriptRegistry();
            ProbeScript[] created = new ProbeScript[1];
            registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "probe", DisplayName = "Probe", Factory = () => new ProbeScript { ThrowOnStart = throwOnStart },
                Fields =
                {
                    SceneScriptFieldDefinition.Int("CreateCalls", 0, 0, 100),
                    SceneScriptFieldDefinition.Int("EnableCalls", 0, 0, 100),
                    SceneScriptFieldDefinition.Float("Speed", 1f, 0f, 5f),
                    SceneScriptFieldDefinition.String("Label", "d"),
                    SceneScriptFieldDefinition.Bool("Flag", false)
                }
            }, out _);
            registry.Register(new SceneScriptTypeDefinition { TypeId = "nullfactory", Factory = () => null }, out _);
            return registry;
        }

        /// <summary>
        /// Tests that definitions registry attachment validation and field types
        /// </summary>
        [Fact]
        public void Definitions_Registry_AttachmentValidationAndFieldTypes()
        {
            SceneScriptFieldDefinition field = SceneScriptFieldDefinition.Int("N", 1, 0, 5);
            SceneScriptFieldDefinition clone = field.Clone();
            Assert.Equal("N", clone.Name);
            Assert.Equal(SceneScriptFieldKind.Int, clone.Kind);
            SceneScriptTypeDefinition def = new SceneScriptTypeDefinition { TypeId = "t", Factory = () => new NullFactoryScript() };
            Assert.Same(def, def.AddField(field));
            Assert.Equal("N", def.FindField("N").Name);
            Assert.Null(def.FindField("missing"));
            Assert.Throws<ArgumentNullException>(() => def.AddField(null));

            SceneScriptRegistry registry = new SceneScriptRegistry();
            Assert.False(registry.Register(null, out string error));
            Assert.False(registry.Register(new SceneScriptTypeDefinition(), out error));
            Assert.False(registry.Register(new SceneScriptTypeDefinition { TypeId = "v0", Version = 0, Factory = () => new ProbeScript() }, out error));
            Assert.False(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "badfieldname", Factory = () => new ProbeScript(), Fields = { new SceneScriptFieldDefinition { Name = "" } }
            }, out error));
            Assert.False(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "dupfield", Factory = () => new ProbeScript(),
                Fields = { SceneScriptFieldDefinition.Int("N", 1), SceneScriptFieldDefinition.Int("N", 2) }
            }, out error));
            Assert.False(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "baddefault", Factory = () => new ProbeScript(),
                Fields = { SceneScriptFieldDefinition.Int("N", 9, 0, 5) }
            }, out error));
            Assert.True(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "full", Factory = () => new ProbeScript(),
                Fields =
                {
                    SceneScriptFieldDefinition.String("S", "s"),
                    SceneScriptFieldDefinition.Int("I", 1, 0, 2),
                    SceneScriptFieldDefinition.Float("F", 1f, 0f, 2f),
                    SceneScriptFieldDefinition.Bool("B", true)
                }
            }, out error), error);
            Assert.Contains("full", registry.TypeIds);
            Assert.NotNull(registry.Find("full"));
            Assert.Null(registry.Find("missing"));
            Assert.Null(registry.Create("missing", out _));
            Assert.NotNull(registry.Create("full", out _));
            registry.Register(new SceneScriptTypeDefinition { TypeId = "empty", Factory = () => new ProbeScript() }, out _);

            SceneObject owner = new SceneObject { Id = 1 };
            Assert.False(registry.TryAttach(null, "empty", out _, out error));
            Assert.False(registry.TryAttach(owner, "missing", out _, out error));
            Assert.True(registry.TryAttach(owner, "empty", out SceneScriptAttachment attachment, out error), error);
            SceneScriptAttachment copy = attachment.Clone();
            Assert.Equal(attachment.TypeId, copy.TypeId);
            Assert.True(registry.TryValidateAttachment(attachment, out error), error);
            Assert.False(registry.TryValidateAttachment(null, out error));
            SceneScriptAttachment unknown = new SceneScriptAttachment { TypeId = "unknown", LocalId = 2 };
            Assert.False(registry.TryValidateAttachment(unknown, out error));
            SceneScriptAttachment invalid = new SceneScriptAttachment { TypeId = "empty", LocalId = 2, Fields = new Dictionary<string, SceneSaveValue> { ["x"] = SceneSaveValue.Int(1) } };
            Assert.False(registry.TryValidateAttachment(invalid, out error));
            invalid.Fields.Clear();
            invalid.Fields["bad"] = SceneSaveValue.String("x");
            Assert.False(registry.TryValidateAttachment(invalid, out error));

            SceneScriptAttachment full = new SceneScriptAttachment { TypeId = "full", LocalId = 3, Fields = new Dictionary<string, SceneSaveValue>() };
            Assert.False(registry.TryValidateAttachment(full, out error)); // missing fields
            Assert.False(registry.TrySetField(null, "I", SceneSaveValue.Int(1), out error));
            Assert.False(registry.TrySetField(new SceneScriptAttachment { TypeId = "missing" }, "I", SceneSaveValue.Int(1), out error));
            Assert.True(registry.TrySetField(full, "S", SceneSaveValue.String("x"), out error), error);
            Assert.True(registry.TrySetField(full, "I", SceneSaveValue.Int(2), out error), error);
            Assert.True(registry.TrySetField(full, "F", SceneSaveValue.Float(1.5f), out error), error);
            Assert.True(registry.TrySetField(full, "B", SceneSaveValue.Bool(false), out error), error);
            Assert.False(registry.TrySetField(full, "S", SceneSaveValue.Int(1), out error));
            Assert.False(registry.TrySetField(full, "I", SceneSaveValue.String("bad"), out error));
            Assert.False(registry.TrySetField(full, "F", SceneSaveValue.Float(9f), out error));
            Assert.False(registry.TrySetField(full, "B", SceneSaveValue.Int(1), out error));
            Assert.False(registry.TrySetField(full, "Missing", SceneSaveValue.Int(1), out error));
            Assert.False(registry.TrySetField(full, "S", new SceneSaveValue(SceneSaveValueKind.String, "x") { }, out error) == false);
            SceneScriptAttachment extra = new SceneScriptAttachment { TypeId = "empty", LocalId = 4, Fields = new Dictionary<string, SceneSaveValue> { ["extra"] = SceneSaveValue.Int(1) } };
            Assert.False(registry.TryValidateAttachment(extra, out error));
            Assert.False(registry.Remove(owner, 99));
            Assert.True(registry.Unregister("full"));
            Assert.False(registry.Unregister("full"));
            Assert.False(registry.Unregister(""));
        }

        /// <summary>
        /// Tests that script system unknown types null factory lifecycle and stopped branches
        /// </summary>
        [Fact]
        public void ScriptSystem_UnknownTypesNullFactoryLifecycleAndStoppedBranches()
        {
            SceneScriptRegistry registry = CreateRegistry();
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            SceneObject owner = new SceneObject { Id = 1, Name = "Owner" };
            owner.Scripts.Add(new SceneScriptAttachment { LocalId = 1, TypeId = "missing" });
            owner.Scripts.Add(new SceneScriptAttachment { LocalId = 2, TypeId = "nullfactory" });
            registry.TryAttach(owner, "probe", out SceneScriptAttachment probeAttachment, out _);
            probeAttachment.LocalId = 3;
            scene.Objects.Add(owner);
            using (SceneRuntime runtime = new SceneRuntime(scene, null, registry))
            {
                Assert.Null(runtime.CSharpScripts.LastError);
                runtime.Step(0.016f);
                Assert.Equal(1, runtime.CSharpScripts.InstanceCount);
                Assert.Equal(1, runtime.CSharpScripts.LastUpdatedScripts);
                Assert.False(probeAttachment.Fields.ContainsKey("x"));
                Assert.Equal("abc", probeAttachment.Fields["Label"].AsString());
                Assert.Equal(2f, probeAttachment.Fields["Speed"].AsFloat(), 3);
                Assert.True(probeAttachment.Fields["Flag"].AsBool());
                runtime.Step(0.016f);
                owner.Active = false;
                runtime.Step(0.016f);
                owner.Active = true;
                runtime.Step(0.016f);
                probeAttachment.Enabled = false;
                runtime.Step(0.016f);
                probeAttachment.Enabled = true;
                scene.Objects.Remove(owner);
                runtime.Step(0.016f);
                Assert.Equal(0, runtime.CSharpScripts.InstanceCount);
                runtime.CSharpScripts.RequestDestroy(0);
                runtime.CSharpScripts.Step(null, 0.016f);
                runtime.CSharpScripts.Dispose();
                runtime.CSharpScripts.Dispose();
            }

            // StopRuntime during OnStart returns from lifecycle sync.
            SceneScriptRegistry stopRegistry = CreateRegistry(true);
            SceneDocument stopScene = new SceneDocument { Gravity = 0f };
            SceneObject stopOwner = new SceneObject { Id = 2, Name = "Stop" };
            stopRegistry.TryAttach(stopOwner, "probe", out _, out _);
            stopScene.Objects.Add(stopOwner);
            using SceneRuntime stopRuntime = new SceneRuntime(stopScene, null, stopRegistry);
            stopRuntime.CSharpScripts.ErrorPolicy = SceneScriptErrorPolicy.StopRuntime;
            stopRuntime.Step(0.016f);
            Assert.True(stopRuntime.CSharpScripts.Stopped);
            Assert.Single(stopRuntime.CSharpScripts.Errors);

            // Errors during OnLateUpdate / OnDisable / OnDestroy are captured safely.
            SceneScriptRegistry lateRegistry = new SceneScriptRegistry();
            lateRegistry.Register(new SceneScriptTypeDefinition { TypeId = "late", Factory = () => new ProbeScript { ThrowOnLate = true, ThrowOnDisable = true, ThrowOnDestroy = true } }, out _);
            SceneDocument lateScene = new SceneDocument { Gravity = 0f };
            SceneObject lateOwner = new SceneObject { Id = 3 };
            lateRegistry.TryAttach(lateOwner, "late", out SceneScriptAttachment lateAttachment, out _);
            lateScene.Objects.Add(lateOwner);
            using SceneRuntime lateRuntime = new SceneRuntime(lateScene, null, lateRegistry);
            lateRuntime.CSharpScripts.ErrorPolicy = SceneScriptErrorPolicy.LogAndContinue;
            lateRuntime.Step(0.016f);
            Assert.Contains(lateRuntime.CSharpScripts.Errors, e => e.Phase == "LateUpdate");
            lateAttachment.Enabled = false;
            lateRuntime.Step(0.016f);
            Assert.Contains(lateRuntime.CSharpScripts.Errors, e => e.Phase == "Disable");
            lateScene.Objects.Remove(lateOwner);
            lateRuntime.Step(0.016f);
            Assert.Contains(lateRuntime.CSharpScripts.Errors, e => e.Phase == "Destroy");
            lateRuntime.CSharpScripts.Dispose();
        }

        /// <summary>
        /// Tests that scheduler tasks cover immediate cancel exceptions clear and cancel owner
        /// </summary>
        /// <exception cref="InvalidOperationException">scheduler fail</exception>
        [Fact]
        public void SchedulerTasks_CoverImmediateCancelExceptionsClearAndCancelOwner()
        {
            SceneScriptScheduler scheduler = new SceneScriptScheduler();
            scheduler.Step(0.01f);
            int calls = 0;
            SceneScriptTask immediateTicks = scheduler.AfterTicks(1, 0, () => calls++);
            Assert.True(immediateTicks.Completed);
            Assert.Equal(1, calls);
            SceneScriptTask immediateSeconds = scheduler.AfterSeconds(1, 0f, () => calls++);
            Assert.True(immediateSeconds.Completed);
            Assert.Equal(2, calls);
            immediateTicks.Cancel();
            immediateTicks.Dispose();
            immediateTicks.Cancel();

            SceneScriptTask failing = scheduler.AfterTicks(2, 1, () => throw new InvalidOperationException("scheduler fail"));
            scheduler.AfterTicks(2, 1, () => { });
            SceneScriptTask cancelling = null;
            cancelling = scheduler.AfterTicks(3, 1, () => cancelling.Cancel());
            SceneScriptTask secondDue = null;
            scheduler.AfterTicks(4, 1, () => secondDue.Cancel());
            secondDue = scheduler.AfterTicks(4, 1, () => calls++);
            scheduler.Step(0.016f);
            Assert.Equal(3, calls);
            Assert.Equal(0, scheduler.PendingCount);

            SceneScriptTask pending = scheduler.AfterTicks(5, 5, () => { });
            Assert.Equal(1, scheduler.CancelOwner(5));
            Assert.Equal(0, scheduler.CancelOwner(5));
            pending.Cancel();
            scheduler.AfterTicks(6, 5, () => { });
            scheduler.Clear();
            Assert.Equal(0, scheduler.PendingCount);
            Assert.Equal(0, scheduler.CancelOwner(6));
            SceneScriptTask seconds = scheduler.AfterSeconds(7, 0.05f, () => calls++);
            scheduler.Step(0.01f);
            Assert.Equal(1, scheduler.PendingCount);
            scheduler.Step(0.1f);
            Assert.Equal(0, scheduler.PendingCount);
            Assert.Equal(4, calls);
            seconds.Cancel();
        }

        /// <summary>
        /// Tests that event bus and services cover errors deferred reentrancy owner cleanup
        /// </summary>
        /// <exception cref="InvalidOperationException">handler fail</exception>
        [Fact]
        public void EventBusAndServices_CoverErrorsDeferredReentrancyOwnerCleanup()
        {
            SceneEventBus bus = new SceneEventBus();
            Assert.Equal(0, bus.Emit(5));
            Assert.Throws<ArgumentNullException>(() => bus.Subscribe<int>(0, null));
            int count = 0;
            SceneEventSubscription sub = bus.Subscribe<int>(1, value => count += value);
            Assert.Equal(1, bus.Emit(2));
            Assert.Equal(2, count);
            sub.Dispose();
            sub.Dispose();
            Assert.Equal(0, bus.Emit(2));
            bus.Subscribe<int>(2, value => throw new InvalidOperationException("handler fail"));
            Assert.Equal(0, bus.Emit(3));
            bus.Subscribe<int>(3, value => bus.DisposeOwner(3));
            Assert.Equal(1, bus.Emit(4));
            int deferred = 0;
            bus.Subscribe<int>(4, value => { deferred += value; _ = bus.FlushDeferred(); });
            bus.EmitDeferred(5);
            Assert.Equal(1, bus.PendingDeferredCount);
            Assert.Equal(1, bus.FlushDeferred());
            Assert.Equal(5, deferred);
            Assert.Equal(0, bus.PendingDeferredCount);
            SceneEventSubscription ownerSub = bus.Subscribe<int>(99, _ => { });
            Assert.Equal(1, bus.DisposeOwner(99));
            Assert.Equal(0, bus.DisposeOwner(99));
            ownerSub.Dispose();
            SceneEventSubscription zeroOwner = bus.Subscribe<int>(0, _ => { });
            zeroOwner.Dispose();
            bus.Clear();
            Assert.Equal(0, bus.Emit(1));

            SceneServiceRegistry services = new SceneServiceRegistry();
            Assert.Throws<ArgumentNullException>(() => services.Register<string>(null));
            Assert.True(services.Register("one"));
            Assert.False(services.Register("two"));
            Assert.True(services.Register("three", true));
            Assert.Equal("three", services.Get<string>());
            Assert.True(services.TryGet(out string value));
            Assert.Equal("three", value);
            Assert.True(services.Unregister<string>());
            Assert.False(services.TryGet<string>(out _));
            Assert.False(services.Unregister<string>());
            Assert.Throws<InvalidOperationException>(() => services.Get<string>());
            services.Register("x");
            services.Clear();
            Assert.False(services.TryGet<string>(out _));
        }
    }
}
