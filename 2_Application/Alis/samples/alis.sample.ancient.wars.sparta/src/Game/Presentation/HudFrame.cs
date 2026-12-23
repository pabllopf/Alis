//  --------------------------------------------------------------------------
//  File:HudFrame.cs
//  Alis Sample RTS - per-frame snapshot consumed by the HUD builder
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>Frame data passed from <see cref="RtsGame" /> to the HUD builder.</summary>
    public sealed class HudFrame
    {
        /// <summary>
        /// The viewport width
        /// </summary>
        public int ViewportWidth;
        /// <summary>
        /// The viewport height
        /// </summary>
        public int ViewportHeight;
        /// <summary>Left edge of the full physical window in logical HUD coordinates (negative when letterboxed).</summary>
        public float WindowLeft;
        /// <summary>Top edge of the full physical window in logical HUD coordinates.</summary>
        public float WindowTop;
        /// <summary>Width of the full physical window in logical HUD coordinates (covers letterbox bars).</summary>
        public float WindowWidth = 1280f;
        /// <summary>Height of the full physical window in logical HUD coordinates.</summary>
        public float WindowHeight = 720f;
        /// <summary>
        /// The pointer
        /// </summary>
        public float PointerX;
        /// <summary>
        /// The pointer
        /// </summary>
        public float PointerY;
        /// <summary>
        /// The has pointer
        /// </summary>
        public bool HasPointer;
        /// <summary>
        /// The pointer sim
        /// </summary>
        public Vector2 PointerSim;
        /// <summary>
        /// The paused
        /// </summary>
        public bool Paused;
        /// <summary>
        /// The speed
        /// </summary>
        public int Speed = 1;
        /// <summary>
        /// The placing def id
        /// </summary>
        public string PlacingDefId;
        /// <summary>
        /// The attack move armed
        /// </summary>
        public bool AttackMoveArmed;
        /// <summary>True while the next left click will issue a patrol order.</summary>
        public bool PatrolArmed;
        /// <summary>True while holding the right button on the ground to preview and orient a formation.</summary>
        public bool FormationPreviewActive;
        /// <summary>Formation anchor in simulation coordinates while the right-button drag preview is active.</summary>
        public Vector2 FormationPreviewDestination;
        /// <summary>Resolved forward direction of the formation preview.</summary>
        public Vector2 FormationPreviewFacing;
        /// <summary>Formation style shown by the active ground preview.</summary>
        public Formation FormationPreviewFormation;
        /// <summary>Destination slot for every selected movable unit, aligned with selection order.</summary>
        public Vector2[] FormationPreviewSlots;
        /// <summary>
        /// The help visible
        /// </summary>
        public bool HelpVisible;
        /// <summary>
        /// The debug visible
        /// </summary>
        public bool DebugVisible;

        /// <summary>True while Alt is held; shows health bars for every visible entity.</summary>
        public bool AltHeld;
        /// <summary>
        /// The empty
        /// </summary>
        public string DebugText = string.Empty;
        /// <summary>
        /// The box selecting
        /// </summary>
        public bool BoxSelecting;
        /// <summary>
        /// The box start
        /// </summary>
        public float BoxStartX;
        /// <summary>
        /// The box start
        /// </summary>
        public float BoxStartY;
        /// <summary>
        /// The box current
        /// </summary>
        public float BoxCurrentX;
        /// <summary>
        /// The box current
        /// </summary>
        public float BoxCurrentY;
        /// <summary>
        /// The real fps
        /// </summary>
        public float RealFps;
    }
}
