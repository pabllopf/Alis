using System;
using System.Collections.Generic;
using System.Reflection;
using Alis.App.Engine.Engine2D;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Residual coverage for precompiled scripts, scheduler, destruction and event bus.</summary>
    public class Engine2DScriptingResidualCoverageTests
    {
        /// <summary>
        /// The flag script class
        /// </summary>
        /// <seealso cref="SceneScriptBehaviour"/>
        private sealed class FlagScript : SceneScriptBehaviour
        {
            /// <summary>
            /// The create
            /// </summary>
            public Action Create;
            /// <summary>
            /// The enable
            /// </summary>
            public Action Enable;
            /// <summary>
            /// The start
            /// </summary>
            public Action Start;
            /// <summary>
            /// The disable
            /// </summary>
            public Action Disable;
            /// <summary>
            /// The destroy
            /// </summary>
            public Action Destroy;
            /// <summary>
            /// Ons the create
            /// </summary>
            public override void OnCreate() => Create?.Invoke();
            /// <summary>
            /// Ons the enable
            /// </summary>
            public override void OnEnable() => Enable?.Invoke();
            /// <summary>
            /// Ons the start
            /// </summary>
            public override void OnStart() => Start?.Invoke();
            /// <summary>
            /// Ons the disable
            /// </summary>
            public override void OnDisable() => Disable?.Invoke();
            /// <summary>
            /// Ons the destroy
            /// </summary>
            public override void OnDestroy() => Destroy?.Invoke();
        }

        /// <summary>
        /// Registries the configure
        /// </summary>
        /// <param name="configure">The configure</param>
        /// <returns>The registry</returns>
        private static SceneScriptRegistry Registry(Action<FlagScript> configure)
        {
            SceneScriptRegistry registry = new SceneScriptRegistry();
            Assert.True(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "flag",
                DisplayName = "Flag",
                Factory = () =>
                {
                    FlagScript script = new FlagScript();
                    configure(script);
                    return script;
                }
            }, out string error), error);
            return registry;
        }

        /// <summary>
        /// Tests that attachment fields clone remove null and invalid value validation
        /// </summary>
        [Fact]
        public void AttachmentFieldsCloneRemoveNullAndInvalidValueValidation()
        {
            SceneScriptAttachment attachment = new SceneScriptAttachment
            {
                LocalId = 4,
                TypeId = "typed",
                Fields = new Dictionary<string, SceneSaveValue>
                {
                    ["N"] = SceneSaveValue.Int(1)
                }
            };
            SceneScriptAttachment clone = attachment.Clone();
            Assert.Equal(1, clone.Fields["N"].AsInt());

            SceneScriptRegistry registry = new SceneScriptRegistry();
            Assert.False(registry.Remove(null, 1));
            Assert.True(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "typed",
                Factory = () => new FlagScript(),
                Fields = { SceneScriptFieldDefinition.Int("N", 1, 0, 5) }
            }, out string error), error);
            SceneScriptAttachment invalid = new SceneScriptAttachment
            {
                LocalId = 1,
                TypeId = "typed",
                Fields = new Dictionary<string, SceneSaveValue> { ["N"] = SceneSaveValue.Int(99) }
            };
            Assert.False(registry.TryValidateAttachment(invalid, out error));
            Assert.Contains("N", error);
        }

        /// <summary>
        /// Tests that lifecycle skips null entries and stops after create enable disable errors
        /// </summary>
        /// <exception cref="InvalidOperationException">create</exception>
        /// <exception cref="InvalidOperationException">disable</exception>
        /// <exception cref="InvalidOperationException">enable</exception>
        [Fact]
        public void Lifecycle_SkipsNullEntriesAndStopsAfterCreateEnableDisableErrors()
        {
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            SceneObject owner = new SceneObject { Id = 1, Name = "Owner", Scripts = { null, new SceneScriptAttachment { LocalId = 1, TypeId = "flag" } } };
            scene.Objects.Add(null);
            scene.Objects.Add(owner);
            using (SceneRuntime runtime = new SceneRuntime(scene, null, Registry(_ => { })))
            {
                runtime.Step(0.016f);
                Assert.Equal(1, runtime.CSharpScripts.InstanceCount);
                runtime.CSharpScripts.Dispose();
                runtime.CSharpScripts.Dispose();
            }

            using (SceneRuntime createRuntime = new SceneRuntime(new SceneDocument
            {
                Gravity = 0f,
                Objects = { new SceneObject { Id = 1, Scripts = { new SceneScriptAttachment { LocalId = 1, TypeId = "flag" } } } }
            }, null, Registry(script => script.Create = () => throw new InvalidOperationException("create"))))
            {
                createRuntime.CSharpScripts.ErrorPolicy = SceneScriptErrorPolicy.StopRuntime;
                createRuntime.Step(0.016f);
                Assert.True(createRuntime.CSharpScripts.Stopped);
            }

            using (SceneRuntime enableRuntime = new SceneRuntime(new SceneDocument
            {
                Gravity = 0f,
                Objects = { new SceneObject { Id = 1, Scripts = { new SceneScriptAttachment { LocalId = 1, TypeId = "flag" } } } }
            }, null, Registry(script => script.Enable = () => throw new InvalidOperationException("enable"))))
            {
                enableRuntime.CSharpScripts.ErrorPolicy = SceneScriptErrorPolicy.StopRuntime;
                enableRuntime.Step(0.016f);
                Assert.True(enableRuntime.CSharpScripts.Stopped);
            }

            SceneDocument disableScene = new SceneDocument
            {
                Gravity = 0f,
                Objects = { new SceneObject { Id = 1, Scripts = { new SceneScriptAttachment { LocalId = 1, TypeId = "flag" } } } }
            };
            using (SceneRuntime disableRuntime = new SceneRuntime(disableScene, null,
                       Registry(script => script.Disable = () => throw new InvalidOperationException("disable"))))
            {
                disableRuntime.Step(0.016f);
                disableScene.Objects[0].Scripts[0].Enabled = false;
                disableRuntime.CSharpScripts.ErrorPolicy = SceneScriptErrorPolicy.StopRuntime;
                disableRuntime.Step(0.016f);
                Assert.True(disableRuntime.CSharpScripts.Stopped);
            }
        }

        /// <summary>
        /// Tests that destruction destroy owner stopped invoke dispose catch and disposed instance guard
        /// </summary>
        /// <exception cref="InvalidOperationException">disable on destroy</exception>
        /// <exception cref="InvalidOperationException">dispose disable</exception>
        [Fact]
        public void Destruction_DestroyOwnerStoppedInvokeDisposeCatchAndDisposedInstanceGuard()
        {
            SceneDocument ownedScene = new SceneDocument
            {
                Gravity = 0f,
                Objects = { new SceneObject { Id = 1, Name = "Owned", Scripts = { new SceneScriptAttachment { LocalId = 1, TypeId = "flag" } } } }
            };
            using (SceneRuntime runtime = new SceneRuntime(ownedScene, null, Registry(script => script.Start = () => script.Context.DestroyOwner())))
            {
                runtime.Step(0.016f);
                Assert.Empty(ownedScene.Objects);
                Assert.Equal(0, runtime.CSharpScripts.InstanceCount);
            }

            SceneDocument destroyScene = new SceneDocument
            {
                Gravity = 0f,
                Objects = { new SceneObject { Id = 1, Name = "DestroyStopped", Scripts = { new SceneScriptAttachment { LocalId = 1, TypeId = "flag" } } } }
            };
            using (SceneRuntime runtime = new SceneRuntime(destroyScene, null,
                       Registry(script => script.Disable = () => throw new InvalidOperationException("disable on destroy"))))
            {
                runtime.Step(0.016f);
                destroyScene.Objects.Clear();
                runtime.CSharpScripts.ErrorPolicy = SceneScriptErrorPolicy.StopRuntime;
                runtime.Step(0.016f);
                Assert.True(runtime.CSharpScripts.Stopped);
                Assert.Equal(0, runtime.CSharpScripts.InstanceCount);
            }

            SceneDocument disposeScene = new SceneDocument
            {
                Gravity = 0f,
                Objects = { new SceneObject { Id = 1, Name = "Dispose", Scripts = { new SceneScriptAttachment { LocalId = 1, TypeId = "flag" } } } }
            };
            using (SceneRuntime runtime = new SceneRuntime(disposeScene, null,
                       Registry(script => script.Disable = () => throw new InvalidOperationException("dispose disable"))))
            {
                runtime.Step(0.016f);
                runtime.CSharpScripts.Dispose();
                Assert.True(runtime.CSharpScripts.Errors.Count > 0);
            }
        }

        /// <summary>
        /// Tests that scheduler completed pending task and event bus removal and deferred failure
        /// </summary>
        /// <exception cref="InvalidOperationException">deferred failure</exception>
        [Fact]
        public void Scheduler_CompletedPendingTaskAndEventBusRemovalAndDeferredFailure()
        {
            SceneScriptScheduler scheduler = new SceneScriptScheduler();
            SceneScriptTask pending = scheduler.AfterTicks(1, 5, () => { });
            pending.Completed = true;
            scheduler.Step(0.016f);
            Assert.Equal(1, scheduler.PendingCount);
            scheduler.Clear();
            Assert.Equal(0, scheduler.PendingCount);

            SceneEventBus bus = new SceneEventBus();
            int invoked = 0;
            SceneEventSubscription second = null;
            SceneEventSubscription first = bus.Subscribe<int>(1, _ =>
            {
                invoked++;
                second.Dispose();
            });
            second = bus.Subscribe<int>(2, _ => invoked++);
            Assert.Equal(1, bus.Emit(10));
            Assert.Equal(1, invoked);
            first.Dispose();
            FieldInfo deferredField = typeof(SceneEventBus).GetField("_deferred", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(deferredField);
            List<Action> deferred = (List<Action>) deferredField.GetValue(bus);
            deferred.Add(() => throw new InvalidOperationException("deferred failure"));
            Assert.Equal(1, bus.PendingDeferredCount);
            Assert.Equal(0, bus.FlushDeferred());
            Assert.Equal(0, bus.PendingDeferredCount);
        }
    }
}
