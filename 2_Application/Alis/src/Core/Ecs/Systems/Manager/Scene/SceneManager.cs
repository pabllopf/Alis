// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SceneManager.cs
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
using Alis.Core.Aspect.Fluent.Words;
using Alis.Core.Ecs.Components.Body;
using Alis.Core.Ecs.Kernel;
using Alis.Core.Ecs.Systems.Scope;

namespace Alis.Core.Ecs.Systems.Manager.Scene
{
/// <summary>
    ///     Manages game scenes and coordinates scene loading, unloading, and transitions
    ///     within the Alis ECS framework.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="SceneManager" /> derives from <see cref="AManager" /> and is responsible
    ///         for maintaining a list of loaded scenes (<see cref="LoadedScenes" />) and tracking
    ///         the currently active scene via <see cref="CurrentWorld" />.
    ///     </para>
    ///     <para>
    ///         During its lifecycle callbacks (OnInit, OnAwake, OnStart, etc.), the SceneManager
    ///         iterates over all entities in the current world and dispatches lifecycle events
    ///         to qualifying components (e.g., <c>IOnAwake</c>, <c>IOnStart</c>, <c>IOnUpdate</c>).
    ///     </para>
    ///     <para>
    ///         Scenes can be added via <see cref="AddScene" />, loaded/unloaded by index
    ///         via <see cref="LoadScene(int)" /> or by name via <see cref="LoadScene(string)" />,
    ///         and tracked using <see cref="ScenesMap" />.
    ///     </para>
    /// </remarks>
    /// <seealso cref="AManager" />
    public class SceneManager : AManager
    {
        /// <summary>
        ///     Gets the list of all currently loaded scenes.
        /// </summary>
        /// <remarks>
        ///     Scenes are added via <see cref="AddScene" /> and can be switched at runtime
        ///     using <see cref="LoadScene" />. This list persists across scene transitions.
        /// </remarks>
        private List<Ecs.Scene> loadedScenes = new List<Ecs.Scene>();

        /// <summary>
        ///     Gets the list of all currently loaded scenes.
        /// </summary>
        /// <remarks>
        ///     Scenes are added via <see cref="AddScene" /> and can be switched at runtime
        ///     using <see cref="LoadScene" />. This list persists across scene transitions.
        /// </remarks>
        public List<Ecs.Scene> LoadedScenes
        {
            get => loadedScenes;
            internal set => loadedScenes = value;
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="SceneManager" /> class with an empty scene list.
        /// </summary>
        /// <param name="context">The <see cref="Context" /> this manager belongs to.</param>
        /// <remarks>
        ///     Creates a new empty <see cref="Ecs.Scene" /> as <see cref="CurrentWorld" />.
        /// </remarks>
        public SceneManager(Context context) : base(context)
        {
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="SceneManager" /> class
        /// </summary>
        /// <param name="context">The context</param>
        /// <param name="scenes">The scenes</param>
        public SceneManager(Context context, params Ecs.Scene[] scenes) : base(context)
        {
            LoadedScenes = new List<Ecs.Scene>(scenes);
            CurrentWorld = LoadedScenes[0];
        }


        /// <summary>
        ///     Gets or sets the currently active scene.
        /// </summary>
        /// <remarks>
        ///     Setting <see cref="CurrentWorld" /> switches the active scene immediately.
        ///     For a managed transition with lifecycle callbacks, use <see cref="LoadScene" /> instead.
        /// </remarks>
        public Ecs.Scene CurrentWorld { get; set; }

        /// <summary>
        ///     Initializes all entities in the current scene by assigning the <see cref="Context" />
        ///     to any component implementing <see cref="IHasContext{Context}" />.
        /// </summary>
        public override void OnInit()
        {
            if (LoadedScenes.Count > 0)
            {
                CurrentWorld = LoadedScenes[0];
            }

            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();

            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IHasContext<Context>).IsAssignableFrom(componentType))
                    {
                        IHasContext<Context> onPressKey = (IHasContext<Context>) gameObject.Get(componentType);
                        onPressKey.Context = Context;
                    }
                }
            }
        }

        /// <summary>
        ///     Awakens all entities in the current scene by invoking <c>OnAwake</c> on
        ///     each qualifying component (those implementing <see cref="IOnAwake" />), excluding rigid bodies.
        /// </summary>
        public override void OnAwake()
        {
            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();
            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IOnAwake).IsAssignableFrom(componentType))
                    {
                        IOnAwake onPressKey = (IOnAwake) gameObject.Get(componentType);
                        onPressKey.OnAwake(gameObject);
                    }
                }
            }
        }

        /// <summary>
        ///     Starts all entities in the current scene by invoking <c>OnStart</c> on
        ///     each qualifying component (those implementing <see cref="IOnStart" />), excluding rigid bodies.
        /// </summary>
        public override void OnStart()
        {
            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();
            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IOnStart).IsAssignableFrom(componentType))
                    {
                        IOnStart onPressKey = (IOnStart) gameObject.Get(componentType);
                        onPressKey.OnStart(gameObject);
                    }
                }
            }
        }

        /// <summary>
        ///     Performs physics updates on all entities in the current scene by invoking <c>OnPhysicUpdate</c>
        ///     on each qualifying component (those implementing <see cref="IOnPhysicUpdate" />), excluding rigid bodies.
        /// </summary>
        public override void OnPhysicUpdate()
        {
            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();
            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IOnPhysicUpdate).IsAssignableFrom(componentType))
                    {
                        IOnPhysicUpdate onPressKey = (IOnPhysicUpdate) gameObject.Get(componentType);
                        onPressKey.OnPhysicUpdate(gameObject);
                    }
                }
            }
        }

        /// <summary>
        ///     Saves the current scene. Currently disabled (serialization logic is commented out).
        /// </summary>
        public override void OnSave()
        {
            // Intentionally empty: scene serialization is disabled until JSON persistence is re-enabled
        }

        /// <summary>
        ///     Updates all entities in the current scene before component updates, excluding rigid bodies.
        /// </summary>
        public override void OnBeforeUpdate()
        {
            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();
            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IOnBeforeUpdate).IsAssignableFrom(componentType))
                    {
                        IOnBeforeUpdate onPressKey = (IOnBeforeUpdate) gameObject.Get(componentType);
                        onPressKey.OnBeforeUpdate(gameObject);
                    }
                }
            }
        }

        /// <summary>
        ///     Updates the current scene, advancing game logic for all entities.
        /// </summary>
        public override void OnUpdate()
        {
            CurrentWorld?.Update();
        }

        /// <summary>
        ///     Updates all entities in the current scene after component updates, excluding rigid bodies.
        /// </summary>
        public override void OnAfterUpdate()
        {
            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();
            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IOnAfterUpdate).IsAssignableFrom(componentType))
                    {
                        IOnAfterUpdate onPressKey = (IOnAfterUpdate) gameObject.Get(componentType);
                        onPressKey.OnAfterUpdate(gameObject);
                    }
                }
            }
        }

        /// <summary>
        ///     Performs pre-fixed-update logic on all entities in the current scene, excluding rigid bodies.
        /// </summary>
        public override void OnBeforeFixedUpdate()
        {
            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();
            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IOnBeforeFixedUpdate).IsAssignableFrom(componentType))
                    {
                        IOnBeforeFixedUpdate onPressKey = (IOnBeforeFixedUpdate) gameObject.Get(componentType);
                        onPressKey.OnBeforeFixedUpdate(gameObject);
                    }
                }
            }
        }

        /// <summary>
        ///     Performs fixed-rate physics updates on all entities in the current scene, excluding rigid bodies.
        /// </summary>
        public override void OnFixedUpdate()
        {
            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();
            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IOnFixedUpdate).IsAssignableFrom(componentType))
                    {
                        IOnFixedUpdate onPressKey = (IOnFixedUpdate) gameObject.Get(componentType);
                        onPressKey.OnFixedUpdate(gameObject);
                    }
                }
            }
        }

        /// <summary>
        ///     Performs post-fixed-update logic on all entities in the current scene, excluding rigid bodies.
        /// </summary>
        public override void OnAfterFixedUpdate()
        {
            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();
            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IOnAfterFixedUpdate).IsAssignableFrom(componentType))
                    {
                        IOnAfterFixedUpdate onPressKey = (IOnAfterFixedUpdate) gameObject.Get(componentType);
                        onPressKey.OnAfterFixedUpdate(gameObject);
                    }
                }
            }
        }

        /// <summary>
        ///     Processes any pending structural changes (entity creation/destruction, component adds/removes)
        ///     on all entities in the current scene, excluding rigid bodies.
        /// </summary>
        public override void OnProcessPendingChanges()
        {
            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();
            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IOnProcessPendingChanges).IsAssignableFrom(componentType))
                    {
                        IOnProcessPendingChanges onPressKey = (IOnProcessPendingChanges) gameObject.Get(componentType);
                        onPressKey.OnProcessPendingChanges(gameObject);
                    }
                }
            }
        }

        /// <summary>
        ///     Ons the before draw
        /// </summary>
        public override void OnBeforeDraw()
        {
            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();
            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IOnBeforeDraw).IsAssignableFrom(componentType))
                    {
                        IOnBeforeDraw onPressKey = (IOnBeforeDraw) gameObject.Get(componentType);
                        onPressKey.OnBeforeDraw(gameObject);
                    }
                }
            }
        }

        /// <summary>
        ///     Ons the draw
        /// </summary>
        public override void OnDraw()
        {
            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();
            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IOnDraw).IsAssignableFrom(componentType))
                    {
                        IOnDraw onPressKey = (IOnDraw) gameObject.Get(componentType);
                        onPressKey.OnDraw(gameObject);
                    }
                }
            }
        }

        /// <summary>
        ///     Ons the after draw
        /// </summary>
        public override void OnAfterDraw()
        {
            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();
            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IOnAfterDraw).IsAssignableFrom(componentType))
                    {
                        IOnAfterDraw onPressKey = (IOnAfterDraw) gameObject.Get(componentType);
                        onPressKey.OnAfterDraw(gameObject);
                    }
                }
            }
        }


        /// <summary>
        ///     Ons the exit
        /// </summary>
        public override void OnExit()
        {
            GameObjectQueryEnumerator.QueryEnumerable result2 = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();
            foreach (GameObject gameObject in result2)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IOnExit).IsAssignableFrom(componentType))
                    {
                        IOnExit onPressKey = (IOnExit) gameObject.Get(componentType);
                        onPressKey.OnExit(gameObject);
                    }
                }
            }
        }


        /// <summary>
        ///     Loads a scene by numeric index or logical scene name. Numeric strings keep the
        ///     historical index behavior; otherwise the loaded scene list is searched
        ///     case-insensitively by <see cref="Ecs.Scene.Name" />.
        /// </summary>
        /// <param name="gameScene">The scene index or logical scene name.</param>
        public void LoadScene(string gameScene)
        {
            if (string.IsNullOrWhiteSpace(gameScene))
            {
                return;
            }

            if (int.TryParse(gameScene, out int id))
            {
                if (id >= 0 && id < LoadedScenes.Count)
                {
                    LoadScene(id);
                }

                return;
            }

            int sceneIndex = FindSceneIndex(gameScene);
            if (sceneIndex >= 0)
            {
                LoadScene(sceneIndex);
            }
        }

        /// <summary>
        ///     Finds a loaded scene by logical name using case-insensitive comparison.
        /// </summary>
        /// <param name="sceneName">The logical scene name.</param>
        /// <returns>The loaded scene, or null when no matching scene exists.</returns>
        public Ecs.Scene FindScene(string sceneName)
        {
            int index = FindSceneIndex(sceneName);
            return index >= 0 ? LoadedScenes[index] : null;
        }

        /// <summary>
        ///     Finds the index of a loaded scene by logical name.
        /// </summary>
        /// <param name="sceneName">The logical scene name.</param>
        /// <returns>The zero-based scene index, or -1 when missing.</returns>
        private int FindSceneIndex(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return -1;
            }

            for (int i = 0; i < LoadedScenes.Count; i++)
            {
                Ecs.Scene scene = LoadedScenes[i];
                if (scene != null && string.Equals(scene.Name, sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        ///     Loads the scene using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        public void LoadScene(int id)
        {
            OnExit();
            CurrentWorld = LoadedScenes[id];

            GameObjectQueryEnumerator.QueryEnumerable result = CurrentWorld.Query<Not<RigidBody>>().EnumerateWithEntities();

            foreach (GameObject gameObject in result)
            {
                foreach (ComponentId component in gameObject.ComponentTypes)
                {
                    Type componentType = component.Type;
                    if (typeof(IHasContext<Context>).IsAssignableFrom(componentType))
                    {
                        IHasContext<Context> onPressKey = (IHasContext<Context>) gameObject.Get(componentType);
                        onPressKey.Context = Context;
                    }
                }
            }

            OnStart();
        }

        /// <summary>
        ///     Adds the scene using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        public void AddScene(Ecs.Scene scene)
        {
            LoadedScenes.Add(scene);
        }
    }
}