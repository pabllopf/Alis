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
        private readonly Dictionary<PlayerAction, ConsoleKey> _bindings = new Dictionary<PlayerAction, ConsoleKey>();
        public const int OptionRowCount = 9;

        public float MasterVolume { get; private set; } = 0.85f;
        public float MusicVolume { get; private set; } = 0.65f;
        public float SfxVolume { get; private set; } = 0.85f;
        public float MouseSensitivity { get; private set; } = GameConfig.DefaultMouseSensitivity;
        public Difficulty Difficulty { get; private set; } = Difficulty.Normal;
        public int ResolutionIndex { get; private set; }
        public bool Fullscreen { get; private set; }
        public bool ShiftDashMode { get; private set; }
        public bool ScreenShakeEnabled { get; private set; } = true;

        public static readonly (int Width, int Height, string Label)[] Resolutions =
        {
            (1280, 720, "1280x720"), (1600, 900, "1600x900"), (1920, 1080, "1920x1080")
        };

        public GameSettings()
        {
            ResetBindings();
        }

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

        public ConsoleKey GetKey(PlayerAction action)
        {
            return _bindings.TryGetValue(action, out ConsoleKey key) ? key : ConsoleKey.None;
        }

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

        public void ResetAction(PlayerAction action)
        {
            GameSettings defaults = new GameSettings();
            if (defaults._bindings.TryGetValue(action, out ConsoleKey key)) _bindings[action] = key;
        }

        public void SetMaster(float value) => MasterVolume = Clamp01(value);
        public void SetMusic(float value) => MusicVolume = Clamp01(value);
        public void SetSfx(float value) => SfxVolume = Clamp01(value);
        public void SetMouseSensitivity(float value) => MouseSensitivity = GameConfig.Clamp(value, 0.0004f, 0.008f);
        public void SetResolutionIndex(int index) => ResolutionIndex = GameConfig.ClampInt(index, 0, Resolutions.Length - 1);
        public void SetFullscreen(bool value) => Fullscreen = value;
        public void SetDifficulty(Difficulty value) => Difficulty = value;
        public void SetShiftDash(bool value) => ShiftDashMode = value;
        public void SetScreenShake(bool value) => ScreenShakeEnabled = value;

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

        private static float Clamp01(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : Math.Max(0f, Math.Min(1f, value));
        }
    }
}
