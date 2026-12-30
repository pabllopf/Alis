// --------------------------------------------------------------------------
//  File: GameSettings.cs
//  Alis: INFERNAL PROTOCOL - audio, sensitivity, difficulty, resolution and key bindings
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>Session settings including remappable keyboard controls.</summary>
    public sealed class GameSettings
    {
        /// <summary>
        /// The console key
        /// </summary>
        private readonly Dictionary<PlayerAction, ConsoleKey> _bindings = new Dictionary<PlayerAction, ConsoleKey>();
        /// <summary>
        /// The option row count
        /// </summary>
        public const int OptionRowCount = 9;

        /// <summary>
        /// Gets or sets the value of the master volume
        /// </summary>
        public float MasterVolume { get; private set; } = 0.85f;
        /// <summary>
        /// Gets or sets the value of the music volume
        /// </summary>
        public float MusicVolume { get; private set; } = 0.65f;
        /// <summary>
        /// Gets or sets the value of the sfx volume
        /// </summary>
        public float SfxVolume { get; private set; } = 0.85f;
        /// <summary>
        /// Gets or sets the value of the mouse sensitivity
        /// </summary>
        public float MouseSensitivity { get; private set; } = GameConfig.DefaultMouseSensitivity;
        /// <summary>
        /// Gets or sets the value of the difficulty
        /// </summary>
        public Difficulty Difficulty { get; private set; } = Difficulty.Normal;
        /// <summary>
        /// Gets or sets the value of the resolution index
        /// </summary>
        public int ResolutionIndex { get; private set; }
        /// <summary>
        /// Gets or sets the value of the fullscreen
        /// </summary>
        public bool Fullscreen { get; private set; }
        /// <summary>
        /// Gets or sets the value of the shift dash mode
        /// </summary>
        public bool ShiftDashMode { get; private set; }
        /// <summary>
        /// Gets or sets the value of the screen shake enabled
        /// </summary>
        public bool ScreenShakeEnabled { get; private set; } = true;

        /// <summary>
        /// The resolutions
        /// </summary>
        public static readonly (int Width, int Height, string Label)[] Resolutions =
        {
            (1280, 720, "1280x720"), (1600, 900, "1600x900"), (1920, 1080, "1920x1080")
        };

        /// <summary>
        /// Initializes a new instance of the <see cref="GameSettings"/> class
        /// </summary>
        public GameSettings()
        {
            ResetBindings();
        }

        /// <summary>
        /// Resets the bindings
        /// </summary>
        public void ResetBindings()
        {
            _bindings[PlayerAction.MoveForward] = ConsoleKey.W;
            _bindings[PlayerAction.MoveBackward] = ConsoleKey.S;
            _bindings[PlayerAction.StrafeLeft] = ConsoleKey.A;
            _bindings[PlayerAction.StrafeRight] = ConsoleKey.D;
            _bindings[PlayerAction.Fire] = ConsoleKey.None;
            _bindings[PlayerAction.AltFire] = ConsoleKey.V;
            _bindings[PlayerAction.Reload] = ConsoleKey.R;
            _bindings[PlayerAction.Interact] = ConsoleKey.E;
            _bindings[PlayerAction.Chainsaw] = ConsoleKey.F;
            _bindings[PlayerAction.Flamethrower] = ConsoleKey.G;
            _bindings[PlayerAction.PreviousWeapon] = ConsoleKey.Q;
            _bindings[PlayerAction.Sprint] = ConsoleKey.Tab;
            _bindings[PlayerAction.Dash] = ConsoleKey.C;
            _bindings[PlayerAction.Jump] = ConsoleKey.Spacebar;
            _bindings[PlayerAction.Special] = ConsoleKey.X;
            _bindings[PlayerAction.Pause] = ConsoleKey.Escape;
        }

        /// <summary>
        /// Gets the key using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        /// <returns>The console key</returns>
        public ConsoleKey GetKey(PlayerAction action)
        {
            return _bindings.TryGetValue(action, out ConsoleKey key) ? key : ConsoleKey.None;
        }

        /// <summary>
        /// Gets the key label using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        /// <returns>The string</returns>
        public string GetKeyLabel(PlayerAction action)
        {
            ConsoleKey key = GetKey(action);
            if (key == ConsoleKey.Spacebar) return "SPACE";
            if (key == ConsoleKey.Tab) return "TAB";
            if (key == ConsoleKey.None) return "-";
            if (key == ConsoleKey.UpArrow) return "UP";
            if (key == ConsoleKey.DownArrow) return "DOWN";
            if (key == ConsoleKey.LeftArrow) return "LEFT";
            if (key == ConsoleKey.RightArrow) return "RIGHT";
            string text = key.ToString();
            return text.Length == 1 ? text.ToUpperInvariant() : text;
        }

        /// <summary>
        /// Rebinds the action
        /// </summary>
        /// <param name="action">The action</param>
        /// <param name="key">The key</param>
        /// <returns>The bool</returns>
        public bool Rebind(PlayerAction action, ConsoleKey key)
        {
            if (key == ConsoleKey.Escape || key == ConsoleKey.None) return false;
            foreach (PlayerAction existing in Enum.GetValues(typeof(PlayerAction)))
            {
                if (existing != action && _bindings.TryGetValue(existing, out ConsoleKey bound) && bound == key)
                {
                    _bindings[existing] = _bindings[action];
                }
            }

            _bindings[action] = key;
            return true;
        }

        /// <summary>
        /// Resets the action using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        public void ResetAction(PlayerAction action)
        {
            GameSettings defaults = new GameSettings();
            if (defaults._bindings.TryGetValue(action, out ConsoleKey key)) _bindings[action] = key;
        }

        /// <summary>
        /// Sets the master using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetMaster(float value) => MasterVolume = Clamp01(value);
        /// <summary>
        /// Sets the music using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetMusic(float value) => MusicVolume = Clamp01(value);
        /// <summary>
        /// Sets the sfx using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetSfx(float value) => SfxVolume = Clamp01(value);
        /// <summary>
        /// Sets the mouse sensitivity using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetMouseSensitivity(float value) => MouseSensitivity = GameConfig.Clamp(value, 0.0004f, 0.008f);
        /// <summary>
        /// Sets the resolution index using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        public void SetResolutionIndex(int index) => ResolutionIndex = GameConfig.ClampInt(index, 0, Resolutions.Length - 1);
        /// <summary>
        /// Sets the fullscreen using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetFullscreen(bool value) => Fullscreen = value;
        /// <summary>
        /// Sets the difficulty using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetDifficulty(Difficulty value) => Difficulty = value;
        /// <summary>
        /// Sets the shift dash using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetShiftDash(bool value) => ShiftDashMode = value;
        /// <summary>
        /// Sets the screen shake using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetScreenShake(bool value) => ScreenShakeEnabled = value;

        /// <summary>
        /// Gets the bar value using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        /// <returns>The float</returns>
        public float GetBarValue(int row)
        {
            switch (row)
            {
                case 0: return MasterVolume;
                case 1: return MusicVolume;
                case 2: return SfxVolume;
                case 3: return (MouseSensitivity - 0.0004f) / (0.008f - 0.0004f);
                default: return 1f;
            }
        }

        /// <summary>
        /// Gets the row label using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        /// <returns>The string</returns>
        public string GetRowLabel(int row)
        {
            switch (row)
            {
                case 0: return "MASTER VOLUME";
                case 1: return "MUSIC VOLUME";
                case 2: return "SFX VOLUME";
                case 3: return "MOUSE SENSITIVITY";
                case 4: return "DIFFICULTY";
                case 5: return "RESOLUTION";
                case 6: return "FULLSCREEN";
                case 7: return "SHIFT: SPRINT / DASH";
                case 8: return "CONTROLS";
                default: return "OPTION";
            }
        }

        /// <summary>
        /// Gets the row value using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        /// <returns>The string</returns>
        public string GetRowValue(int row)
        {
            switch (row)
            {
                case 0: return ((int)Math.Round(MasterVolume * 100f)) + "%";
                case 1: return ((int)Math.Round(MusicVolume * 100f)) + "%";
                case 2: return ((int)Math.Round(SfxVolume * 100f)) + "%";
                case 3: return (MouseSensitivity * 1000f).ToString("0.0");
                case 4: return Difficulty.ToString().ToUpperInvariant();
                case 5: return Resolutions[ResolutionIndex].Label;
                case 6: return Fullscreen ? "ON" : "OFF";
                case 7: return ShiftDashMode ? "DASH" : "SPRINT";
                case 8: return "OPEN";
                default: return string.Empty;
            }
        }

        /// <summary>
        /// Adjusts the row
        /// </summary>
        /// <param name="row">The row</param>
        /// <param name="delta">The delta</param>
        public void Adjust(int row, float delta)
        {
            switch (row)
            {
                case 0: SetMaster(MasterVolume + delta * 0.1f); break;
                case 1: SetMusic(MusicVolume + delta * 0.1f); break;
                case 2: SetSfx(SfxVolume + delta * 0.1f); break;
                case 3: SetMouseSensitivity(MouseSensitivity + delta * 0.0006f); break;
                case 4:
                    int diff = ((int)Difficulty + (delta >= 0f ? 1 : -1) + 4) % 4;
                    SetDifficulty((Difficulty)diff);
                    break;
                case 5: SetResolutionIndex((ResolutionIndex + (delta >= 0f ? 1 : -1) + Resolutions.Length) % Resolutions.Length); break;
                case 6: SetFullscreen(!Fullscreen); break;
                case 7: SetShiftDash(!ShiftDashMode); break;
            }
        }

        /// <summary>
        /// Difficulties the health multiplier using the specified difficulty
        /// </summary>
        /// <param name="difficulty">The difficulty</param>
        /// <returns>The float</returns>
        public static float DifficultyHealthMultiplier(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return 0.78f;
                case Difficulty.Hard: return 1.28f;
                case Difficulty.UltraNightmare: return 1.6f;
                default: return 1f;
            }
        }

        /// <summary>
        /// Difficulties the damage multiplier using the specified difficulty
        /// </summary>
        /// <param name="difficulty">The difficulty</param>
        /// <returns>The float</returns>
        public static float DifficultyDamageMultiplier(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return 0.72f;
                case Difficulty.Hard: return 1.25f;
                case Difficulty.UltraNightmare: return 1.55f;
                default: return 1f;
            }
        }

        /// <summary>
        /// Clamps the 01 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        private static float Clamp01(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : Math.Max(0f, Math.Min(1f, value));
        }
    }
}
