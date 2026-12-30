using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Logging.Abstractions;
using Alis.Core.Aspect.Logging.Outputs;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Kernel;
using Alis.Core.Ecs.Kernel.Events;
using Alis.Core.Ecs.Systems;
using Alis.Core.Sample.Models;
using Alis.Core.Sample.Validation;

namespace Alis.Core.Sample.Validators
{
    /// <summary>
    ///     Validates the ECS scene, entity CRUD, events, queries, chunks and command buffer.
    /// </summary>
    internal static class EcsValidator
    {
        /// <summary>Creates the Ecs validation module.</summary>
        internal static ValidationModule Create()
        {
            return new ValidationModule(
                "ecs",
                "Alis.Core.Ecs",
                "Scene, GameObject, component storage, queries, chunks, events, handles and CommandBuffer",
                new ValidationCheck(
                    "ecs.entity-crud-events",
                    "Entity creation, component access, deconstruction, runtime APIs, deletion and events work.",
                    ValidateEntityCrudAndEvents),
                new ValidationCheck(
                    "ecs.queries-rules",
                    "With/Not rules, delegate/inline queries, chunk enumeration and bulk deletion work.",
                    ValidateQueriesAndRules),
                new ValidationCheck(
                    "ecs.bulk-capacity",
                    "CreateMany, EnsureCapacity, CreateFromObjects and bulk mutation work.",
                    ValidateBulkAndCapacity),
                new ValidationCheck(
                    "ecs.command-buffer",
                    "CommandBuffer queues entity creation, add/remove/delete operations and clear.",
                    ValidateCommandBuffer),
                new ValidationCheck(
                    "ecs.handles-generic",
                    "ComponentHandle, generic component events, runtime enumeration and metadata work.",
                    ValidateHandlesAndGenericApis),
                new ValidationCheck(
                    "ecs.console-text",
                    "The original ConsoleText IOnUpdate<string> component updates through Scene.Update and logging.",
                    ValidateConsoleTextComponent));
        }

        /// <summary>
        /// Validates the entity crud and events
        /// </summary>
        private static void ValidateEntityCrudAndEvents()
        {
            using Scene scene = new Scene();
            int created = 0;
            int deleted = 0;
            int added = 0;
            int removed = 0;
            scene.EntityCreated += _ => created++;
            scene.EntityDeleted += _ => deleted++;
            scene.ComponentAdded += (_, _) => added++;
            scene.ComponentRemoved += (_, _) => removed++;

            GameObject entity = scene.Create(42, "initial");
            AssertEx.True(entity.IsAlive, "Created entity must be alive.");
            AssertEx.False(entity.IsNull, "Created entity must not be null.");
            AssertEx.True(entity != GameObject.Null, "Created entity must differ from GameObject.Null.");
            AssertEx.Equal(1, created, "EntityCreated event mismatch.");
            AssertEx.Equal(0, added, "Create<T1,T2> must only raise EntityCreated, not ComponentAdded.");
            AssertEx.Equal(1, scene.EntityCount, "EntityCount mismatch.");

            int entityAdded = 0;
            int entityRemoved = 0;
            int entityDeleted = 0;
            entity.OnComponentAdded += (_, _) => entityAdded++;
            entity.OnComponentRemoved += (_, _) => entityRemoved++;
            entity.OnDelete += _ => entityDeleted++;

            entity.Set(typeof(int), 99);
            AssertEx.Equal(99, entity.Get<int>(), "Set(Type, object) must update the component.");
            entity.Add(3.5f);
            AssertEx.Equal(1, entityAdded, "Per-entity OnComponentAdded must fire.");
            AssertEx.Equal(1, added, "Scene ComponentAdded must fire for runtime add.");
            AssertEx.True(entity.TryGet(out Ref<float> numeric), "TryGet<T> must locate the component.");
            AssertEx.Near(3.5f, numeric.Value, 0.001f, "TryGet<T> returned wrong value.");
            AssertEx.True(entity.TryGet(typeof(string), out object text), "TryGet(Type, out object) must locate the component.");
            AssertEx.Equal("initial", (string) text, "Runtime TryGet returned wrong string.");
            AssertEx.False(entity.TryGet(typeof(double), out _), "Missing runtime component must return false.");
            AssertEx.True(entity.Has(typeof(int)), "Has(Type) must find int.");
            AssertEx.False(entity.Has(typeof(double)), "Has(Type) must reject missing type.");

            entity.Remove<string>();
            AssertEx.Equal(1, entityRemoved, "Per-entity OnComponentRemoved must fire.");
            AssertEx.Equal(1, removed, "Scene ComponentRemoved must fire.");
            AssertEx.False(entity.Has<string>(), "Removed component must be absent.");

            entity.Deconstruct(out Ref<int> intRef, out Ref<float> floatRef);
            intRef.Value = 123;
            floatRef.Value = 7.25f;
            AssertEx.Equal(123, entity.Get<int>(), "Deconstruct must expose live component references.");
            AssertEx.Near(7.25f, entity.Get<float>(), 0.001f, "Deconstruct must expose live float reference.");

            entity.AddBoxed("boxed");
            AssertEx.Equal("boxed", entity.Get<string>(), "AddBoxed must add components.");
            Component.RegisterComponent<short>();
            entity.AddAs(typeof(short), (short) 7);
            AssertEx.Equal((short) 7, entity.Get<short>(), "AddAs must add components as a runtime type.");
            entity.Remove(typeof(short));
            AssertEx.False(entity.Has<short>(), "Remove(Type) must remove runtime-typed components.");

            SampleComponentObserver observer = new SampleComponentObserver();
            entity.EnumerateComponents(observer);
            AssertEx.Equal(3, observer.Count, "Runtime component enumeration count mismatch.");
            AssertEx.Equal(123, observer.Sum, "Runtime component enumeration sum mismatch.");
            AssertEx.True(entity.ComponentTypes.Length == 3, "ComponentTypes metadata length mismatch.");
            AssertEx.True(entity.Type.HasComponent(Component<int>.Id), "GameObjectType must report attached components.");
            AssertEx.True(entity.Type == entity.Type && entity.Type.GetHashCode() == entity.Type.GetHashCode(),
                "GameObjectType equality/hash mismatch.");

            GameObject createdFromObjects = scene.CreateFromObjects(new object[] { 5, "objects", 2.5f });
            AssertEx.Equal(5, createdFromObjects.Get<int>(), "CreateFromObjects int mismatch.");
            AssertEx.Equal("objects", createdFromObjects.Get<string>(), "CreateFromObjects string mismatch.");
            AssertEx.Near(2.5f, createdFromObjects.Get<float>(), 0.001f, "CreateFromObjects float mismatch.");
            createdFromObjects.Delete();

            entity.Delete();
            AssertEx.Equal(1, entityDeleted, "Per-entity OnDelete must fire.");
            AssertEx.Equal(2, deleted, "Scene EntityDeleted must fire for every deleted entity.");
            AssertEx.False(entity.IsAlive, "Deleted entity must not be alive.");
            entity.Delete();
            AssertEx.False(entity.IsAlive, "Deleting an already dead entity must stay dead.");
        }

        /// <summary>
        /// Validates the queries and rules
        /// </summary>
        private static void ValidateQueriesAndRules()
        {
            using Scene scene = new Scene();
            scene.Create(0, new SamplePosition { X = 0f, Y = 0f });
            scene.Create(1, new SamplePosition { X = 10f, Y = 1f }, true);
            scene.Create(2, new SamplePosition { X = 20f, Y = 2f });
            scene.Create(3, true);
            scene.Create(4);

            int intCount = 0;
            int intSum = 0;
            foreach (RefTuple<int> tuple in scene.Query<With<int>>().Enumerate<int>())
            {
                intCount++;
                intSum += tuple.Item1.Value;
            }

            AssertEx.Equal(5, intCount, "With<int> query count mismatch.");
            AssertEx.Equal(10, intSum, "With<int> query sum mismatch.");

            int movedCount = 0;
            scene.Query<With<int>, With<SamplePosition>>().Delegate((ref int value, ref SamplePosition position) =>
            {
                position.X += value;
                movedCount++;
            });
            AssertEx.Equal(3, movedCount, "Two-component delegate query count mismatch.");

            int notBoolCount = 0;
            foreach (RefTuple<int> tuple in scene.Query<With<int>, Not<bool>>().Enumerate<int>())
            {
                notBoolCount++;
            }

            AssertEx.Equal(3, notBoolCount, "With<int>, Not<bool> query count mismatch.");

            int positionWithoutBool = 0;
            foreach (RefTuple<int> tuple in scene.Query<With<int>, With<SamplePosition>, Not<bool>>().Enumerate<int>())
            {
                positionWithoutBool++;
            }

            AssertEx.Equal(2, positionWithoutBool, "Triple rule query count mismatch.");

            scene.Query<With<int>>().Inline<SampleIncrementAction, int>(new SampleIncrementAction { Delta = 10 });
            intSum = 0;
            foreach (RefTuple<int> tuple in scene.Query<With<int>>().Enumerate<int>())
            {
                intSum += tuple.Item1.Value;
            }

            AssertEx.Equal(60, intSum, "Inline action must mutate every matching component.");

            int withEntityCount = 0;
            foreach (Alis.Core.Ecs.Systems.GameObjectRefTuple<int> tuple in scene.Query<With<int>>().EnumerateWithEntities<int>())
            {
                AssertEx.True(tuple.GameObject.IsAlive, "EnumerateWithEntities must yield live entities.");
                withEntityCount++;
            }

            AssertEx.Equal(5, withEntityCount, "EnumerateWithEntities count mismatch.");

            int chunkCount = 0;
            foreach (ChunkTuple<SamplePosition> chunk in scene.Query<With<SamplePosition>>().EnumerateChunks<SamplePosition>())
            {
                for (int i = 0; i < chunk.Span.Length; i++)
                {
                    chunk.Span[i].X += 100f;
                    chunkCount++;
                }
            }

            AssertEx.Equal(3, chunkCount, "Chunk enumeration count mismatch.");
            foreach (RefTuple<SamplePosition> tuple in scene.Query<With<SamplePosition>>().Enumerate<SamplePosition>())
            {
                AssertEx.True(tuple.Item1.Value.X >= 100f, "Chunk mutation must persist into component storage.");
            }

            Query custom = scene.CustomQuery(Rule.HasComponent(Component<int>.Id), Rule.NotComponent(Component<bool>.Id));
            int customCount = 0;
            foreach (RefTuple<int> tuple in custom.Enumerate<int>())
            {
                customCount++;
            }

            AssertEx.Equal(3, customCount, "CustomQuery rule count mismatch.");

            foreach (Alis.Core.Ecs.Systems.GameObjectRefTuple<int> tuple in scene.Query<With<int>>().EnumerateWithEntities<int>())
            {
                if ((tuple.Item1.Value & 1) == 0)
                {
                    tuple.GameObject.Delete();
                }
            }

            int remaining = 0;
            foreach (RefTuple<int> tuple in scene.Query<With<int>>().Enumerate<int>())
            {
                remaining++;
            }

            AssertEx.Equal(2, remaining, "Bulk delete by query must remove even values.");
        }

        /// <summary>
        /// Validates the bulk and capacity
        /// </summary>
        private static void ValidateBulkAndCapacity()
        {
            using Scene scene = new Scene();
            ChunkTuple<int> batch = scene.CreateMany<int>(20);
            AssertEx.Equal(20, batch.Span.Length, "CreateMany span length mismatch.");
            for (int i = 0; i < batch.Span.Length; i++)
            {
                batch.Span[i] = i;
            }

            scene.Query<With<int>>().Delegate((ref int value) => value *= 3);
            int sum = 0;
            foreach (RefTuple<int> tuple in scene.Query<With<int>>().Enumerate<int>())
            {
                sum += tuple.Item1.Value;
            }

            AssertEx.Equal(570, sum, "Bulk creation/mutation sum mismatch.");

            GameObject seed = scene.Create(1.5f);
            scene.EnsureCapacity(seed.Type, 50);
            seed.Delete();
            for (int i = 0; i < 50; i++)
            {
                scene.Create((float) i);
            }

            int floatCount = 0;
            foreach (RefTuple<float> tuple in scene.Query<With<float>>().Enumerate<float>())
            {
                floatCount++;
            }

            AssertEx.Equal(50, floatCount, "EnsureCapacity followed by bulk create count mismatch.");

            GameObject fromObjects = scene.CreateFromObjects(new object[] { 7, "bulk", 1.25f });
            AssertEx.Equal(7, fromObjects.Get<int>(), "CreateFromObjects bulk int mismatch.");
            AssertEx.Equal("bulk", fromObjects.Get<string>(), "CreateFromObjects bulk string mismatch.");
            AssertEx.Near(1.25f, fromObjects.Get<float>(), 0.001f, "CreateFromObjects bulk float mismatch.");
            fromObjects.Delete();

            ChunkTuple<string> strings = scene.CreateMany<string>(3);
            for (int i = 0; i < strings.Span.Length; i++)
            {
                strings.Span[i] = "item-" + i;
            }

            int stringCount = 0;
            foreach (RefTuple<string> tuple in scene.Query<With<string>>().Enumerate<string>())
            {
                AssertEx.Contains(tuple.Item1.Value, "item-", "CreateMany string content mismatch.");
                stringCount++;
            }

            AssertEx.Equal(3, stringCount, "CreateMany<string> count mismatch.");
        }

        /// <summary>
        /// Validates the command buffer
        /// </summary>
        private static void ValidateCommandBuffer()
        {
            using Scene scene = new Scene();
            CommandBuffer buffer = new CommandBuffer(scene);
            AssertEx.False(buffer.HasBufferItems, "New CommandBuffer must be inactive.");
            GameObject queued = buffer.Entity().With(10).With("queued").End();
            AssertEx.True(buffer.HasBufferItems, "Queued commands must mark the buffer active.");
            AssertEx.False(queued.Has<int>(), "Queued components must not be attached before playback.");
            AssertEx.True(buffer.Playback(), "Playback must report applied changes.");
            AssertEx.True(queued.IsAlive, "Queued entity must be alive after playback.");
            AssertEx.Equal(10, queued.Get<int>(), "Queued int component mismatch.");
            AssertEx.Equal("queued", queued.Get<string>(), "Queued string component mismatch.");
            AssertEx.False(buffer.Playback(), "Playback on an empty buffer must return false.");

            GameObject target = scene.Create(5);
            GameObject doomed = scene.Create("doomed");
            CommandBuffer mutations = new CommandBuffer(scene);
            mutations.AddComponent(target, 7.5f);
            mutations.RemoveComponent<int>(target);
            mutations.DeleteEntity(doomed);
            AssertEx.True(mutations.Playback(), "Mutation playback must report changes.");
            AssertEx.True(target.Has<float>(), "Queued component add must apply.");
            AssertEx.Near(7.5f, target.Get<float>(), 0.001f, "Queued component add value mismatch.");
            AssertEx.False(target.Has<int>(), "Queued component removal must apply.");
            AssertEx.False(doomed.IsAlive, "Queued entity deletion must apply.");

            CommandBuffer cleared = new CommandBuffer(scene);
            GameObject pending = cleared.Entity().With(42).End();
            cleared.AddComponent(target, 9);
            cleared.Clear();
            AssertEx.False(cleared.HasBufferItems, "Clear must deactivate the command buffer.");
            AssertEx.False(cleared.Playback(), "Cleared buffer must have nothing to play back.");
            AssertEx.False(pending.IsAlive, "Clear must delete pending created entities.");
            AssertEx.False(target.Has<int>(), "Clear must drop queued component additions.");
        }

        /// <summary>
        /// Validates the handles and generic apis
        /// </summary>
        private static void ValidateHandlesAndGenericApis()
        {
            ComponentHandle handle = ComponentHandle.Create(123);
            ComponentHandle otherHandle = ComponentHandle.Create(99);
            AssertEx.Equal(typeof(int), handle.Type, "ComponentHandle.Type mismatch.");
            AssertEx.Equal(Component<int>.Id, handle.ComponentId, "ComponentHandle.ComponentId mismatch.");
            AssertEx.Equal(123, handle.Retrieve<int>(), "ComponentHandle.Retrieve<T> mismatch.");
            AssertEx.Equal(123, (int) handle.RetrieveBoxed(), "ComponentHandle.RetrieveBoxed mismatch.");
            AssertEx.True(handle != otherHandle, "Distinct handles must not compare equal.");
            AssertEx.Equal(handle.GetHashCode(), handle.GetHashCode(), "ComponentHandle hash must be stable.");
            handle.Dispose();
            otherHandle.Dispose();

            ComponentHandle boxed = ComponentHandle.CreateFromBoxed((object) "boxed-value");
            AssertEx.Equal("boxed-value", boxed.Retrieve<string>(), "CreateFromBoxed value mismatch.");
            boxed.Dispose();
            ComponentHandle typedBoxed = ComponentHandle.CreateFromBoxed(Component<double>.Id, 2.5d);
            AssertEx.Equal(2.5d, typedBoxed.Retrieve<double>(), "CreateFromBoxed(ComponentId, value) mismatch.");
            typedBoxed.Dispose();

            AssertEx.Equal(Component<int>.Id, Component.GetComponentId(typeof(int)), "Component id lookup mismatch.");
            Component.RegisterComponent<SamplePosition>();
            AssertEx.NotNull(Component<SamplePosition>.Id, "Manual component registration must succeed.");

            using Scene scene = new Scene();
            GameObject entity = scene.Create(5, "text", 2.5f);
            SampleComponentObserver observer = new SampleComponentObserver();
            entity.EnumerateComponents(observer);
            AssertEx.Equal(3, observer.Count, "EnumerateComponents count mismatch.");
            AssertEx.Equal(5, observer.Sum, "EnumerateComponents sum mismatch.");

            SampleGenericEventHandler addedHandler = new SampleGenericEventHandler();
            SampleGenericEventHandler removedHandler = new SampleGenericEventHandler();
            entity.OnComponentAddedGeneric += addedHandler;
            entity.OnComponentRemovedGeneric += removedHandler;
            entity.Add(7L);
            AssertEx.Equal(1, addedHandler.Calls, "OnComponentAddedGeneric must fire on add.");
            entity.Remove<long>();
            AssertEx.Equal(1, removedHandler.Calls, "OnComponentRemovedGeneric must fire on remove.");
            entity.OnComponentAddedGeneric -= addedHandler;
            entity.Add(8L);
            AssertEx.Equal(1, addedHandler.Calls, "Unsubscribed generic handler must not fire.");

            AssertEx.True(entity.Scene == scene, "Entity.Scene must return the owning scene.");
            AssertEx.Equal("text", entity.Get<string>(), "Entity component read mismatch.");
        }

        /// <summary>
        /// Validates the console text component
        /// </summary>
        private static void ValidateConsoleTextComponent()
        {
            using LoggerFactory factory = new LoggerFactory();
            MemoryLogOutput memory = new MemoryLogOutput();
            factory.AddOutput(memory);
            Logger.SetDefaultLogger(factory.CreateLogger("ConsoleText"));
            ConsoleColor previousColor = ConsoleColor.Gray;
            bool hasColor = true;
            try
            {
                previousColor = Console.ForegroundColor;
            }
            catch (PlatformNotSupportedException)
            {
                hasColor = false;
            }

            try
            {
                using Scene scene = new Scene();
                for (int i = 0; i < 3; i++)
                {
                    scene.Create("Hello, Scene!", new ConsoleText(ConsoleColor.Blue));
                }

                scene.Update();
                IReadOnlyList<ILogEntry> entries = memory.GetEntries();
                AssertEx.Equal(3, entries.Count, "ConsoleText must log once per entity update.");
                AssertEx.Equal("Hello, Scene!", entries[0].Message, "ConsoleText message mismatch.");
                AssertEx.Equal(LogLevel.Info, entries[0].Level, "ConsoleText must log at Info level.");
                AssertEx.Equal("ConsoleText", entries[0].LoggerName, "ConsoleText logger name mismatch.");
            }
            finally
            {
                Logger.SetDefaultLogger(null);
                if (hasColor)
                {
                    try
                    {
                        Console.ForegroundColor = previousColor;
                    }
                    catch (PlatformNotSupportedException)
                    {
                        // Ignore consoles without color support.
                    }
                }
            }
        }
    }
}
