// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImmediateModeGame.cs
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
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Fluent.Components;
using Alis.Core.Aspect.Fluent.Words;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Core.Ecs.Components.Ui
{
    /// <summary>
    ///     Reusable base component for games and tools rendered with the immediate-mode
    ///     <see cref="UiBatch" />. It centralizes viewport fitting, per-frame delta time,
    ///     input routing and safe asset-pack image loading.
    /// </summary>
    public abstract class ImmediateModeGame : IOnStart, IOnUpdate, IOnPressKey, IOnHoldKey, IOnReleaseKey, IOnExit, IHasContext<Context>
    {
        /// <summary>Maximum delta time accepted by the base class to avoid huge simulation jumps.</summary>
        public const float MaxDeltaTime = 0.1f;

        /// <summary>Gets or sets the context injected by the scene manager.</summary>
        public Context Context { get; set; }

        /// <summary>Gets the latest fitted viewport transform.</summary>
        protected UiViewport Viewport { get; private set; } = UiViewport.Fit(1280, 720);

        /// <summary>Gets the latest clamped frame delta time in seconds.</summary>
        protected float DeltaTime { get; private set; }

        /// <summary>Gets the logical design width used for viewport fitting.</summary>
        protected virtual float DesignWidth => UiViewport.DefaultLogicalWidth;

        /// <summary>Gets the logical design height used for viewport fitting.</summary>
        protected virtual float DesignHeight => UiViewport.DefaultLogicalHeight;

        /// <summary>Called once when the game component starts.</summary>
        /// <param name="self">Owner entity.</param>
        void IOnStart.OnStart(IGameObject self)
        {
            Viewport = ResolveViewport();
            OnGameStart();
        }

        /// <summary>Runs one frame of game logic and drawing.</summary>
        /// <param name="self">Owner entity.</param>
        void IOnUpdate.OnUpdate(IGameObject self)
        {
            Viewport = ResolveViewport();
            float delta = Context != null ? Context.TimeManager.DeltaTime : 0f;
            if (delta < 0f)
            {
                delta = 0f;
            }
            else if (delta > MaxDeltaTime)
            {
                delta = MaxDeltaTime;
            }

            DeltaTime = delta;
            UpdateGame(delta);
            if (Context != null)
            {
                DrawGame(Context.Ui, Viewport);
                Viewport.Apply(Context.Ui);
            }
        }

        /// <summary>Forwards a key press to the game.</summary>
        /// <param name="info">Key event information.</param>
        void IOnPressKey.OnPressKey(KeyEventInfo info) => OnGameKeyPressed(info.Key);

        /// <summary>Forwards a held key to the game.</summary>
        /// <param name="info">Key event information.</param>
        void IOnHoldKey.OnHoldKey(KeyEventInfo info) => OnGameKeyHeld(info.Key);

        /// <summary>Forwards a key release to the game.</summary>
        /// <param name="info">Key event information.</param>
        void IOnReleaseKey.OnReleaseKey(KeyEventInfo info) => OnGameKeyReleased(info.Key);

        /// <summary>Called when the game component exits.</summary>
        /// <param name="self">Owner entity.</param>
        void IOnExit.OnExit(IGameObject self) => OnGameExit();

        /// <summary>Resolves the viewport from the graphic manager or design dimensions.</summary>
        /// <returns>The fitted viewport.</returns>
        protected UiViewport ResolveViewport()
        {
            int width = Context?.GraphicManager?.WindowWidth ?? (int) DesignWidth;
            int height = Context?.GraphicManager?.WindowHeight ?? (int) DesignHeight;
            if (width <= 0)
            {
                width = (int) DesignWidth;
            }

            if (height <= 0)
            {
                height = (int) DesignHeight;
            }

            return UiViewport.Fit(width, height, DesignWidth, DesignHeight);
        }

        /// <summary>Creates an audio source bound to the active game context.</summary>
        /// <param name="fileName">Audio resource file name.</param>
        /// <param name="loop">Whether the clip should loop.</param>
        /// <param name="volume">Playback volume in the 0..100 range.</param>
        /// <returns>The configured audio source.</returns>
        protected AudioSource CreateAudioSource(string fileName, bool loop = false, float volume = 100f)
        {
            return new AudioSource(Context, fileName, volume, false, false, loop);
        }

        /// <summary>Plays a short sound effect from the active asset pack, ignoring audio failures.</summary>
        /// <param name="fileName">Audio resource file name.</param>
        /// <param name="volume">Playback volume in the 0..100 range.</param>
        protected void PlaySound(string fileName, float volume = 100f)
        {
            if (Context == null || string.IsNullOrWhiteSpace(fileName))
            {
                return;
            }

            try
            {
                AudioSource source = new AudioSource(Context, fileName, volume);
                source.Play();
            }
            catch (Exception)
            {
                // Audio devices and external players are optional in headless environments.
            }
        }

        /// <summary>Loads an image from the active asset pack, returning null when unavailable.</summary>
        /// <param name="resourceName">Resource file name.</param>
        /// <returns>The image, or null when missing or invalid.</returns>
        protected static Image TryLoadImage(string resourceName)
        {
            if (string.IsNullOrWhiteSpace(resourceName))
            {
                return null;
            }

            try
            {
                return Image.LoadImageFromResources(resourceName);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Initializes game state and assets once.</summary>
        protected abstract void OnGameStart();

        /// <summary>Updates the simulation for one frame.</summary>
        /// <param name="deltaTime">Clamped frame delta time in seconds.</param>
        protected abstract void UpdateGame(float deltaTime);

        /// <summary>Draws the game in logical design coordinates.</summary>
        /// <param name="ui">Immediate-mode UI batch.</param>
        /// <param name="viewport">Fitted viewport transform.</param>
        protected abstract void DrawGame(UiBatch ui, UiViewport viewport);

        /// <summary>Handles a keyboard press.</summary>
        /// <param name="key">Pressed key.</param>
        protected virtual void OnGameKeyPressed(ConsoleKey key)
        {
        }

        /// <summary>Handles a held keyboard key.</summary>
        /// <param name="key">Held key.</param>
        protected virtual void OnGameKeyHeld(ConsoleKey key)
        {
        }

        /// <summary>Handles a keyboard release.</summary>
        /// <param name="key">Released key.</param>
        protected virtual void OnGameKeyReleased(ConsoleKey key)
        {
        }

        /// <summary>Cleans up game resources when exiting.</summary>
        protected virtual void OnGameExit()
        {
        }
    }
}
