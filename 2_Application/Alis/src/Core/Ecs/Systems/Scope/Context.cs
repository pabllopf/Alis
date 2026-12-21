// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:Context.cs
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

using Alis.Core.Aspect.Fluent;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Execution;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Ecs.Systems.Manager;
using Alis.Core.Ecs.Systems.Manager.Audio;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Manager.Input;
using Alis.Core.Ecs.Systems.Manager.Network;
using Alis.Core.Ecs.Systems.Manager.Physic;
using Alis.Core.Ecs.Systems.Manager.Scene;
using Alis.Core.Ecs.Systems.Manager.Time;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;

namespace Alis.Core.Ecs.Systems.Scope
{
    /// <summary>
    ///     The context class
    /// </summary>
    /// <seealso />
    public class Context : IContext
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="Context" /> class
        /// </summary>
        public Context()
        {
            IsRunning = true;
            Setting = new Setting();
            InternalRuntime = new InternalRuntime<AManager>(
                new AudioManager(this),
                new GraphicManager(this),
                new InputManager(this),
                new NetworkManager(this),
                new PhysicManager(this),
                new SceneManager(this),
                new TimeManager(this)
            );
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="Context" /> class
        /// </summary>
        /// <param name="setting">The settings</param>
        public Context(Setting setting)
        {
            IsRunning = true;
            Setting = setting;
            InternalRuntime = new InternalRuntime<AManager>(
                new AudioManager(this),
                new GraphicManager(this),
                new InputManager(this),
                new NetworkManager(this),
                new PhysicManager(this),
                new SceneManager(this),
                new TimeManager(this)
            );
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="Context" /> class
        /// </summary>
        /// <param name="setting">The settings</param>
        /// <param name="sceneManager">The scene manager</param>
        public Context(Setting setting, SceneManager sceneManager)
        {
            IsRunning = true;
            Setting = setting;
            InternalRuntime = new InternalRuntime<AManager>(
                new AudioManager(this),
                new GraphicManager(this),
                new InputManager(this),
                new NetworkManager(this),
                new PhysicManager(this),
                sceneManager,
                new TimeManager(this)
            );
        }

        /// <summary>
        ///     The runtime
        /// </summary>

        public InternalRuntime<AManager> InternalRuntime { get; }

        /// <summary>
        ///     Gets or sets the value of the is running
        /// </summary>
        public bool IsRunning { get; internal set; }

        /// <summary>
        ///     Gets the value of the audio manager
        /// </summary>

        public AudioManager AudioManager => InternalRuntime.Get<AudioManager>();

        /// <summary>
        ///     Gets the value of the graphic manager
        /// </summary>

        public GraphicManager GraphicManager => InternalRuntime.Get<GraphicManager>();

        /// <summary>
        ///     Gets the value of the input manager
        /// </summary>

        public InputManager InputManager => InternalRuntime.Get<InputManager>();

        /// <summary>
        ///     Gets the value of the network manager
        /// </summary>

        public NetworkManager NetworkManager => InternalRuntime.Get<NetworkManager>();

        /// <summary>
        ///     Gets the value of the physic manager
        /// </summary>

        public PhysicManager PhysicManager => InternalRuntime.Get<PhysicManager>();

        /// <summary>
        ///     Gets the value of the time manager
        /// </summary>

        public TimeManager TimeManager => InternalRuntime.Get<TimeManager>();

        /// <summary>
        ///     Gets the pointer (mouse) snapshot refreshed once per frame by the graphic manager.
        ///     Coordinates use window units with the origin at the top-left corner.
        /// </summary>
        public PointerState Pointer { get; } = new PointerState();

        /// <summary>
        ///     Gets the keyboard modifiers (Shift, Control, Alt) currently held, refreshed once per frame
        ///     by the graphic manager so click handlers can combine them with the pointer state.
        /// </summary>
        public KeyModifiers Modifiers { get; internal set; } = KeyModifiers.None;

        /// <summary>
        ///     Gets the immediate-mode UI command batch drawn on top of the scene every frame.
        ///     Commands added during the frame are rendered and cleared after the scene pass.
        /// </summary>
        public UiBatch Ui { get; } = new UiBatch();

        /// <summary>
        ///     Gets the per-frame world-space effects batch for procedural shadows and particles.
        ///     The graphic manager renders shadows between background sprites (negative depth) and
        ///     foreground sprites, draws particles after the sprites, and clears the batch.
        /// </summary>
        public WorldEffectsBatch WorldEffects { get; } = new WorldEffectsBatch();

        /// <summary>
        ///     The settings
        /// </summary>

        public Setting Setting { get; set; }

        /// <summary>
        ///     Gets the value of the scene manager
        /// </summary>

        public SceneManager SceneManager => InternalRuntime.Get<SceneManager>();

        /// <summary>
        ///     Exits this instance
        /// </summary>
        public void Exit() => IsRunning = false;
    }
}