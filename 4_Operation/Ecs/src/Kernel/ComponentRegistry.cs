// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ComponentRegistry.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Fluent.Components;
using Alis.Core.Ecs.Collections;
using Alis.Core.Ecs.Kernel.Archetypes;
using Alis.Core.Ecs.Updating;
using Alis.Core.Ecs.Updating.Runners;

namespace Alis.Core.Ecs.Kernel
{
    /// <summary>
    ///     Class for registering components
    /// </summary>
    public static class Component
    {
        /// <summary>
        ///     The create
        /// </summary>
        internal static FastestStack<ComponentData> ComponentTable = FastestStack<ComponentData>.Create(16);

        /// <summary>
        ///     The none component runner table
        /// </summary>
        internal static Dictionary<Type, IComponentStorageBaseFactory> NoneComponentRunnerTable = [];

        /// <summary>
        ///     AOT-safe factories used to recreate <see cref="NoneComponentRunnerTable" /> after a test reset
        ///     without <see cref="Type.MakeGenericType" /> or <see cref="Activator.CreateInstance(Type)" />.
        /// </summary>
        internal static Dictionary<Type, Func<IComponentStorageBaseFactory>> NoneComponentRunnerFactories = [];

        /// <summary>
        ///     The existing component ds
        /// </summary>
        private static readonly Dictionary<Type, ComponentId> _existingComponentIDs = [];

        /// <summary>
        ///     Gets or sets the next component id. Test-only seam for the 65535-id
        ///     exhaustion guard: allocating that many distinct component types in a
        ///     unit test is not feasible.
        /// </summary>
        internal static int NextComponentIdForTests { get; set; } = -1;

        //initalize default(ComponentID) to point to void
        /// <summary>
        ///     Initializes a new instance of the <see cref="Component" /> class
        /// </summary>
        static Component()
        {
            GetComponentId(typeof(void));
        }

        /// <summary>
        ///     Gets the component factory from type using the specified t
        /// </summary>
        /// <param name="t">The </param>
        /// <returns>The component storage base factory</returns>
        internal static IComponentStorageBaseFactory GetComponentFactoryFromType(Type t)
        {
            if (t == null || t == typeof(void))
            {
                throw CreateComponentTypeNotInit(t);
            }

            if (GenerationServices.UserGeneratedTypeMap.TryGetValue(t,
                    out (IComponentStorageBaseFactory Factory, int UpdateOrder) type))
            {
                return type.Factory;
            }

            if (NoneComponentRunnerTable.TryGetValue(t, out IComponentStorageBaseFactory t1))
            {
                return t1;
            }

            throw CreateComponentTypeNotInit(t);
        }

        /// <summary>
        ///     Register components with this method to be able to use them programmically. Note that components that implement an
        ///     IComponent interface do not need to be registered
        /// </summary>
        /// <typeparam name="T">The type of component to implement</typeparam>
        public static void RegisterComponent<T>()
        {
            if (!GenerationServices.UserGeneratedTypeMap.ContainsKey(typeof(T)))
            {
                Func<IComponentStorageBaseFactory> factory = () => new NoneUpdateRunnerFactory<T>();
                NoneComponentRunnerFactories[typeof(T)] = factory;
                NoneComponentRunnerTable[typeof(T)] = factory();
            }
        }

        /// <summary>
        ///     Gets the existing or setup new component
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <exception cref="InvalidOperationException">Exceeded maximum unique component type count of 65535</exception>
        /// <returns>
        ///     A component id component id and id table of t stack and component delegates t init delegate initer and
        ///     component delegates t destroy delegate destroyer
        /// </returns>
        internal static (ComponentId ComponentID, IdTable<T> Stack, ComponentDelegates<T>.InitDelegate Initer,
            ComponentDelegates<T>.DestroyDelegate Destroyer) GetExistingOrSetupNewComponent<T>()
        {
            lock (GlobalWorldTables.BufferChangeLock)
            {
                Type type = typeof(T);
                if (_existingComponentIDs.TryGetValue(type, out ComponentId value))
                {
                    return (value, (IdTable<T>) ComponentTable[value.RawIndex].Storage,
                        (ComponentDelegates<T>.InitDelegate) ComponentTable[value.RawIndex].Initer,
                        (ComponentDelegates<T>.DestroyDelegate) ComponentTable[value.RawIndex].Destroyer);
                }

                int nextIdInt = ++NextComponentIdForTests;

                if (nextIdInt == ushort.MaxValue)
                {
                    throw new InvalidOperationException("Exceeded maximum unique component type count of 65535");
                }

                ComponentId id = new ComponentId((ushort) nextIdInt);
                _existingComponentIDs[type] = id;

                GlobalWorldTables.GrowComponentTagTableIfNeeded(id.RawIndex);

                ComponentDelegates<T>.InitDelegate initDelegate =
                    (ComponentDelegates<T>.InitDelegate) (GenerationServices.TypeIniters.TryGetValue(type, out Delegate v)
                        ? v
                        : null);
                ComponentDelegates<T>.DestroyDelegate destroyDelegate =
                    (ComponentDelegates<T>.DestroyDelegate) (GenerationServices.TypeDestroyers.TryGetValue(type,
                        out Delegate v2)
                        ? v2
                        : null);

                IdTable<T> stack = new IdTable<T>();
                ComponentTable.Push(new ComponentData(type, stack,
                    GenerationServices.TypeIniters.TryGetValue(type, out Delegate _) ? initDelegate : null,
                    GenerationServices.TypeDestroyers.TryGetValue(type, out Delegate _) ? destroyDelegate : null));

                return (id, stack, initDelegate, destroyDelegate);
            }
        }

        /// <summary>
        ///     Attempts to resolve an already known component type without registering it.
        /// </summary>
        /// <param name="t">The component type to look up.</param>
        /// <param name="id">The resolved component identifier when found.</param>
        /// <returns>True when the component type has already been registered or used.</returns>
        internal static bool TryGetComponentId(Type t, out ComponentId id)
        {
            lock (GlobalWorldTables.BufferChangeLock)
            {
                if (t != null && _existingComponentIDs.TryGetValue(t, out id))
                {
                    return true;
                }

                id = default;
                return false;
            }
        }

        /// <summary>
        ///     Gets the component ID of a type
        /// </summary>
        /// <param name="t">The type to get the component ID of</param>
        /// <returns>The component ID</returns>
        public static ComponentId GetComponentId(Type t)
        {
            lock (GlobalWorldTables.BufferChangeLock)
            {
                if (_existingComponentIDs.TryGetValue(t, out ComponentId value))
                {
                    return value;
                }

                if (NextComponentIdForTests + 1 == ushort.MaxValue)
                {
                    throw new InvalidOperationException("Exceeded maximum unique component type count of 65535");
                }

                IdTable stack = GetComponentTable(t);

                int nextIdInt = ++NextComponentIdForTests;

                ComponentId id = new ComponentId((ushort) nextIdInt);
                _existingComponentIDs[t] = id;

                GlobalWorldTables.GrowComponentTagTableIfNeeded(id.RawIndex);

                ComponentTable.Push(new ComponentData(t, stack,
                    GenerationServices.TypeIniters.TryGetValue(t, out Delegate v) ? v : null,
                    GenerationServices.TypeDestroyers.TryGetValue(t, out Delegate d) ? d : null));

                return id;
            }
        }

        /// <summary>
        ///     Gets the component table using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The id table</returns>
        private static IdTable GetComponentTable(Type type)
        {
            if (NoneComponentRunnerTable.TryGetValue(type, out IComponentStorageBaseFactory fac))
            {
                return fac.CreateStack();
            }

            if (GenerationServices.UserGeneratedTypeMap.TryGetValue(type,
                    out (IComponentStorageBaseFactory Factory, int UpdateOrder) data))
            {
                return data.Factory.CreateStack();
            }

            if (type == typeof(void))
            {
                return null!;
            }

            throw CreateComponentTypeNotInit(type);
        }


        /// <summary>
        ///     Creates the exception describing an uninitialized component type
        /// </summary>
        /// <param name="t">The component type</param>
        /// <returns>The exception to throw</returns>
        private static InvalidOperationException CreateComponentTypeNotInit(Type t)
        {
            if (t == null)
            {
                return new InvalidOperationException("Component type is null or void. (Did you initalize T with Component.RegisterComponent<T>()?)");
            }

            if (typeof(IComponentBase).IsAssignableFrom(t))
            {
                return new InvalidOperationException($"{t.FullName} is not initalized. (Is the source generator working?)");
            }

            return new InvalidOperationException(
                $"{t.FullName} is not initalized. (Did you initalize T with Component.RegisterComponent<T>()?)");
        }

        /// <summary>
        ///     Resets the for tests
        /// </summary>
        internal static void ResetForTests()
        {
            lock (GlobalWorldTables.BufferChangeLock)
            {
                NoneComponentRunnerTable.Clear();

                foreach (KeyValuePair<Type, ComponentId> entry in _existingComponentIDs)
                {
                    Type type = entry.Key;
                    if (type == typeof(void))
                    {
                        continue;
                    }

                    if (!GenerationServices.UserGeneratedTypeMap.ContainsKey(type) &&
                        NoneComponentRunnerFactories.TryGetValue(type, out Func<IComponentStorageBaseFactory> createFactory))
                    {
                        NoneComponentRunnerTable[type] = createFactory();
                    }
                }
            }
        }
    }
}
