// --------------------------------------------------------------------------
//  File:GamepadInput.cs
//  Alis: NEON RAMPAGE - gamepad snapshot and injectable provider abstraction
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Immutable snapshot of a standard twin-stick gamepad. ALIS currently exposes native
    ///     keyboard/pointer input through its public platform contract and keeps browser gamepad
    ///     state inside the WebAssembly platform; this provider interface lets a host integration
    ///     or test inject real gamepad state without coupling the sample to a specific backend.
    /// </summary>
    public struct GamepadSnapshot
    {
        /// <summary>Gets or sets whether a gamepad is connected.</summary>
        public bool Connected;

        /// <summary>Gets or sets the left stick X axis in [-1, 1].</summary>
        public float LeftX;

        /// <summary>Gets or sets the left stick Y axis in [-1, 1].</summary>
        public float LeftY;

        /// <summary>Gets or sets whether the south/A/cross button is held.</summary>
        public bool South;

        /// <summary>Gets or sets whether the east/B/circle button is held.</summary>
        public bool East;

        /// <summary>Gets or sets whether the west/X/square button is held.</summary>
        public bool West;

        /// <summary>Gets or sets whether the north/Y/triangle button is held.</summary>
        public bool North;

        /// <summary>Gets or sets whether the left bumper/trigger is held (block).</summary>
        public bool LeftShoulder;

        /// <summary>Gets or sets whether the right bumper/trigger is held (pick up / throw).</summary>
        public bool RightShoulder;

        /// <summary>Gets or sets whether Start is held (pause).</summary>
        public bool Start;
    }

    /// <summary>Provider that returns the latest gamepad snapshot.</summary>
    public interface IGamepadSource
    {
        /// <summary>Polls the current gamepad state.</summary>
        /// <returns>Latest snapshot.</returns>
        GamepadSnapshot Poll();
    }
}
