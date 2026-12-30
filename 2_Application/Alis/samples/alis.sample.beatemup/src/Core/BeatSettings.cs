// --------------------------------------------------------------------------
//  File:BeatSettings.cs
//  Alis: NEON RAMPAGE - audio settings and configurable key bindings
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Configurable key bindings for gameplay actions. Menu navigation, pause, debug and
    ///     fullscreen remain fixed for accessibility.
    /// </summary>
    public sealed class InputBindings
    {
        /// <summary>
        /// The console key
        /// </summary>
        private readonly Dictionary<BeatInputAction, ConsoleKey> _keys = new Dictionary<BeatInputAction, ConsoleKey>();

        /// <summary>Initializes the default bindings.</summary>
        public InputBindings()
        {
            ResetDefaults();
        }

        /// <summary>Gets the actions that can be rebound.</summary>
        public static readonly BeatInputAction[] AllActions =
        {
            BeatInputAction.MoveUp, BeatInputAction.MoveDown, BeatInputAction.MoveLeft, BeatInputAction.MoveRight,
            BeatInputAction.LightAttack, BeatInputAction.HeavyAttack, BeatInputAction.Dash,
            BeatInputAction.Jump, BeatInputAction.Block, BeatInputAction.Interact
        };

        /// <summary>Resets every action to its default key.</summary>
        public void ResetDefaults()
        {
            _keys[BeatInputAction.MoveUp] = ConsoleKey.W;
            _keys[BeatInputAction.MoveDown] = ConsoleKey.S;
            _keys[BeatInputAction.MoveLeft] = ConsoleKey.A;
            _keys[BeatInputAction.MoveRight] = ConsoleKey.D;
            _keys[BeatInputAction.LightAttack] = ConsoleKey.J;
            _keys[BeatInputAction.HeavyAttack] = ConsoleKey.K;
            _keys[BeatInputAction.Dash] = ConsoleKey.L;
            _keys[BeatInputAction.Jump] = ConsoleKey.Spacebar;
            _keys[BeatInputAction.Block] = ConsoleKey.I;
            _keys[BeatInputAction.Interact] = ConsoleKey.E;
        }

        /// <summary>Gets the key bound to an action.</summary>
        /// <param name="action">Action to query.</param>
        /// <returns>Bound key.</returns>
        public ConsoleKey GetKey(BeatInputAction action)
        {
            return _keys.TryGetValue(action, out ConsoleKey key) ? key : ConsoleKey.None;
        }

        /// <summary>
        ///     Rebinds an action. If the key is already used by another action, the two actions swap
        ///     keys so bindings never collide.
        /// </summary>
        /// <param name="action">Action to rebind.</param>
        /// <param name="key">New key.</param>
        /// <returns>True when the binding changed.</returns>
        public bool Rebind(BeatInputAction action, ConsoleKey key)
        {
            if (key == ConsoleKey.Escape || key == ConsoleKey.None)
            {
                return false;
            }

            ConsoleKey previous = GetKey(action);
            if (previous == key)
            {
                return false;
            }

            BeatInputAction? collision = null;
            foreach (KeyValuePair<BeatInputAction, ConsoleKey> pair in _keys)
            {
                if (pair.Key != action && pair.Value == key)
                {
                    collision = pair.Key;
                    break;
                }
            }

            _keys[action] = key;
            if (collision.HasValue)
            {
                _keys[collision.Value] = previous;
            }

            return true;
        }

        /// <summary>Gets a human-readable label for an action.</summary>
        /// <param name="action">Input action.</param>
        /// <returns>Display label.</returns>
        public static string ActionLabel(BeatInputAction action)
        {
            switch (action)
            {
                case BeatInputAction.MoveUp:
                    return "Move Up";
                case BeatInputAction.MoveDown:
                    return "Move Down";
                case BeatInputAction.MoveLeft:
                    return "Move Left";
                case BeatInputAction.MoveRight:
                    return "Move Right";
                case BeatInputAction.LightAttack:
                    return "Light Attack";
                case BeatInputAction.HeavyAttack:
                    return "Heavy Attack";
                case BeatInputAction.Dash:
                    return "Dash";
                case BeatInputAction.Jump:
                    return "Jump";
                case BeatInputAction.Block:
                    return "Block";
                case BeatInputAction.Interact:
                    return "Pick Up / Throw";
                default:
                    return action.ToString();
            }
        }

        /// <summary>Gets a display label for a key.</summary>
        /// <param name="key">Console key.</param>
        /// <returns>Short key name.</returns>
        public static string KeyLabel(ConsoleKey key)
        {
            switch (key)
            {
                case ConsoleKey.Spacebar:
                    return "SPACE";
                case ConsoleKey.UpArrow:
                    return "UP";
                case ConsoleKey.DownArrow:
                    return "DOWN";
                case ConsoleKey.LeftArrow:
                    return "LEFT";
                case ConsoleKey.RightArrow:
                    return "RIGHT";
                case ConsoleKey.Enter:
                    return "ENTER";
                default:
                    return key.ToString().ToUpperInvariant();
            }
        }
    }

    /// <summary>Player-facing game settings: menu, music and SFX volume plus bindings.</summary>
    public sealed class BeatSettings
    {
        /// <summary>Gets or sets master volume in [0, 1].</summary>
        public float MasterVolume { get; private set; } = 0.85f;

        /// <summary>Gets or sets music volume in [0, 1].</summary>
        public float MusicVolume { get; private set; } = 0.65f;

        /// <summary>Gets or sets sound-effect volume in [0, 1].</summary>
        public float SfxVolume { get; private set; } = 0.8f;

        /// <summary>Gets the configurable key bindings.</summary>
        public InputBindings Bindings { get; } = new InputBindings();

        /// <summary>Adjusts one volume setting by a delta in [-1, 1].</summary>
        /// <param name="optionIndex">0 master, 1 music, 2 SFX.</param>
        /// <param name="delta">Signed delta.</param>
        public void AdjustVolume(int optionIndex, float delta)
        {
            switch (optionIndex)
            {
                case 0:
                    MasterVolume = BeatGeometry.Clamp(MasterVolume + delta, 0f, 1f);
                    break;
                case 1:
                    MusicVolume = BeatGeometry.Clamp(MusicVolume + delta, 0f, 1f);
                    break;
                case 2:
                    SfxVolume = BeatGeometry.Clamp(SfxVolume + delta, 0f, 1f);
                    break;
            }
        }

        /// <summary>Sets one volume explicitly, clamped to [0, 1].</summary>
        /// <param name="optionIndex">0 master, 1 music, 2 SFX.</param>
        /// <param name="value">Requested value.</param>
        public void SetVolume(int optionIndex, float value)
        {
            float clamped = BeatGeometry.Clamp(value, 0f, 1f);
            switch (optionIndex)
            {
                case 0:
                    MasterVolume = clamped;
                    break;
                case 1:
                    MusicVolume = clamped;
                    break;
                case 2:
                    SfxVolume = clamped;
                    break;
            }
        }
    }
}
