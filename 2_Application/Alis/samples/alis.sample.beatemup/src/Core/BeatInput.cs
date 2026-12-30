// --------------------------------------------------------------------------
//  File:BeatInput.cs
//  Alis: NEON RAMPAGE - keyboard input collector with edge-triggered actions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Collects ALIS key press/hold/release callbacks and converts them into one-shot
    ///     action edges plus held movement axes. It never repeats an action while a key is held.
    /// </summary>
    public sealed class BeatInputCollector
    {
        /// <summary>
        /// The console key
        /// </summary>
        private readonly HashSet<ConsoleKey> _held = new HashSet<ConsoleKey>();
        /// <summary>
        /// The light
        /// </summary>
        private bool _light;
        /// <summary>
        /// The heavy
        /// </summary>
        private bool _heavy;
        /// <summary>
        /// The dash
        /// </summary>
        private bool _dash;
        /// <summary>
        /// The jump
        /// </summary>
        private bool _jump;
        /// <summary>
        /// The interact
        /// </summary>
        private bool _interact;
        /// <summary>
        /// The previous gamepad
        /// </summary>
        private GamepadSnapshot _previousGamepad;

        /// <summary>Gets whether a key is currently held.</summary>
        /// <param name="key">Key to query.</param>
        /// <returns>True when held.</returns>
        public bool IsHeld(ConsoleKey key)
        {
            return _held.Contains(key);
        }

        /// <summary>Records a pressed key and queues one-shot action edges.</summary>
        /// <param name="key">Pressed key.</param>
        /// <param name="bindings">Active bindings.</param>
        public void OnKeyPressed(ConsoleKey key, InputBindings bindings)
        {
            _held.Add(key);
            if (key == bindings.GetKey(BeatInputAction.LightAttack))
            {
                _light = true;
            }
            else if (key == bindings.GetKey(BeatInputAction.HeavyAttack))
            {
                _heavy = true;
            }
            else if (key == bindings.GetKey(BeatInputAction.Dash))
            {
                _dash = true;
            }
            else if (key == bindings.GetKey(BeatInputAction.Jump))
            {
                _jump = true;
            }
            else if (key == bindings.GetKey(BeatInputAction.Interact))
            {
                _interact = true;
            }
        }

        /// <summary>Records a held key.</summary>
        /// <param name="key">Held key.</param>
        public void OnKeyHeld(ConsoleKey key)
        {
            _held.Add(key);
        }

        /// <summary>Records a released key.</summary>
        /// <param name="key">Released key.</param>
        public void OnKeyReleased(ConsoleKey key)
        {
            _held.Remove(key);
        }

        /// <summary>Clears all held keys and queued edges (used on screen transitions).</summary>
        public void Clear()
        {
            _held.Clear();
            _previousGamepad = default;
            ClearEdges();
        }

        /// <summary>Clears queued one-shot action edges.</summary>
        public void ClearEdges()
        {
            _light = false;
            _heavy = false;
            _dash = false;
            _jump = false;
            _interact = false;
        }

        /// <summary>Builds the input snapshot for the current frame.</summary>
        /// <param name="bindings">Active bindings.</param>
        /// <returns>Frame input snapshot.</returns>
        public PlayerInput Build(InputBindings bindings)
        {
            float x = 0f;
            float y = 0f;
            if (IsHeld(bindings.GetKey(BeatInputAction.MoveLeft)) || IsHeld(ConsoleKey.LeftArrow))
            {
                x -= 1f;
            }

            if (IsHeld(bindings.GetKey(BeatInputAction.MoveRight)) || IsHeld(ConsoleKey.RightArrow))
            {
                x += 1f;
            }

            if (IsHeld(bindings.GetKey(BeatInputAction.MoveUp)) || IsHeld(ConsoleKey.UpArrow))
            {
                y -= 1f;
            }

            if (IsHeld(bindings.GetKey(BeatInputAction.MoveDown)) || IsHeld(ConsoleKey.DownArrow))
            {
                y += 1f;
            }

            PlayerInput input = new PlayerInput
            {
                MoveX = x,
                MoveY = y,
                BlockHeld = IsHeld(bindings.GetKey(BeatInputAction.Block)),
                RunHeld = IsHeld(ConsoleKey.R),
                LightPressed = _light,
                HeavyPressed = _heavy,
                DashPressed = _dash,
                JumpPressed = _jump,
                InteractPressed = _interact
            };
            ClearEdges();
            return input;
        }

        /// <summary>
        ///     Merges a gamepad snapshot into a frame input snapshot using standard twin-stick
        ///     mapping: left stick moves, X light, Y heavy, B dash, A jump, left shoulder block,
        ///     right shoulder pick up/throw and Start pause.
        /// </summary>
        /// <param name="snapshot">Latest gamepad state.</param>
        /// <param name="input">Input snapshot to augment in place.</param>
        public void ApplyGamepad(GamepadSnapshot snapshot, ref PlayerInput input)
        {
            if (!snapshot.Connected)
            {
                _previousGamepad = default;
                return;
            }

            float deadzone = 0.22f;
            float x = Math.Abs(snapshot.LeftX) > deadzone ? snapshot.LeftX : 0f;
            float y = Math.Abs(snapshot.LeftY) > deadzone ? snapshot.LeftY : 0f;
            if (Math.Abs(x) > Math.Abs(input.MoveX))
            {
                input.MoveX = x;
            }

            if (Math.Abs(y) > Math.Abs(input.MoveY))
            {
                input.MoveY = y;
            }

            input.LightPressed |= snapshot.West && !_previousGamepad.West;
            input.HeavyPressed |= snapshot.North && !_previousGamepad.North;
            input.DashPressed |= snapshot.East && !_previousGamepad.East;
            input.JumpPressed |= snapshot.South && !_previousGamepad.South;
            input.InteractPressed |= snapshot.RightShoulder && !_previousGamepad.RightShoulder;
            input.PausePressed |= snapshot.Start && !_previousGamepad.Start;
            input.BlockHeld |= snapshot.LeftShoulder;
            _previousGamepad = snapshot;
        }
    }
}
