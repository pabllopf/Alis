// --------------------------------------------------------------------------
//  File:RopeUiLayout.cs
//  Alis: ROPEBOUND - Physics Adventure - shared UI layout and hitboxes
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Graphic.Ui;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Logical UI rectangle with containment tests.</summary>
    public readonly struct RopeUiRect
    {
        /// <summary>Initializes a rectangle.</summary>
        public RopeUiRect(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        /// <summary>Gets left edge.</summary>
        public float X { get; }

        /// <summary>Gets top edge.</summary>
        public float Y { get; }

        /// <summary>Gets width.</summary>
        public float Width { get; }

        /// <summary>Gets height.</summary>
        public float Height { get; }

        /// <summary>Gets right edge.</summary>
        public float Right => X + Width;

        /// <summary>Gets bottom edge.</summary>
        public float Bottom => Y + Height;

        /// <summary>Gets center X.</summary>
        public float CenterX => X + Width * 0.5f;

        /// <summary>Gets center Y.</summary>
        public float CenterY => Y + Height * 0.5f;

        /// <summary>Returns whether a point is inside.</summary>
        public bool Contains(float x, float y)
        {
            return x >= X && x <= Right && y >= Y && y <= Bottom;
        }
    }

    /// <summary>Shared layout constants and hitboxes for menus, HUD, level select and Physics Lab.</summary>
    public static class RopeUiLayout
    {
        /// <summary>Main menu width.</summary>
        public const float MenuWidth = 276f;

        /// <summary>Menu item height.</summary>
        public const float MenuItemHeight = 30f;

        /// <summary>Menu item spacing.</summary>
        public const float MenuSpacing = 4f;

        /// <summary>Menu title height.</summary>
        public const float MenuTitleHeight = 38f;

        /// <summary>Options panel.</summary>
        public static readonly RopeUiRect OptionsPanel = new RopeUiRect(80f, 18f, 480f, 322f);

        /// <summary>Options back button.</summary>
        public static readonly RopeUiRect OptionsBackButton = new RopeUiRect(200f, 264f, 240f, 32f);

        /// <summary>Victory menu panel.</summary>
        public static readonly RopeUiRect VictoryPanel = new RopeUiRect(196f, 196f, 248f, 144f);

        /// <summary>Victory results panel.</summary>
        public static readonly RopeUiRect VictoryStatsPanel = new RopeUiRect(176f, 45f, 288f, 141f);

        /// <summary>Pause panel.</summary>
        public static readonly RopeUiRect PausePanel = new RopeUiRect(180f, 66f, 280f, 192f);

        /// <summary>Level select card grid origin.</summary>
        public static readonly RopeUiRect LevelGrid = new RopeUiRect(24f, 40f, 592f, 272f);

        /// <summary>Lab parameter panel.</summary>
        public static readonly RopeUiRect LabParamPanel = new RopeUiRect(376f, 34f, 260f, 302f);

        /// <summary>Lab toolbar panel.</summary>
        public static readonly RopeUiRect LabToolbarPanel = new RopeUiRect(2f, 2f, 636f, 32f);

        /// <summary>Lab bottom-left help panel.</summary>
        public static readonly RopeUiRect LabHelpPanel = new RopeUiRect(6f, 290f, 366f, 64f);

        /// <summary>Lab pause button.</summary>
        public static readonly RopeUiRect LabPauseButton = new RopeUiRect(382f, 286f, 76f, 28f);

        /// <summary>Lab step button.</summary>
        public static readonly RopeUiRect LabStepButton = new RopeUiRect(464f, 286f, 76f, 28f);

        /// <summary>Lab reset button.</summary>
        public static readonly RopeUiRect LabResetButton = new RopeUiRect(546f, 286f, 84f, 28f);

        /// <summary>Debug toggles panel origin.</summary>
        public static readonly RopeUiRect DebugTogglePanel = new RopeUiRect(6f, 72f, 184f, 206f);

        /// <summary>Gets menu center X for a screen.</summary>
        public static float MenuCenterX(RopeScreen screen)
        {
            return screen == RopeScreen.MainMenu ? 474f : 320f;
        }

        /// <summary>Gets menu top Y for a screen.</summary>
        public static float MenuTopY(RopeScreen screen)
        {
            switch (screen)
            {
                case RopeScreen.MainMenu: return 102f;
                case RopeScreen.Paused: return 70f;
                case RopeScreen.Victory: return 196f;
                default: return 102f;
            }
        }

        /// <summary>Hit-tests a UiMenu for the active screen.</summary>
        public static int HitTestMenu(UiMenu menu, float x, float y, RopeScreen screen)
        {
            if (menu == null)
            {
                return -1;
            }

            bool victory = screen == RopeScreen.Victory;
            float width = victory ? 248f : MenuWidth;
            float itemHeight = victory ? 22f : MenuItemHeight;
            float spacing = victory ? 4f : MenuSpacing;
            float titleHeight = victory ? 28f : MenuTitleHeight;
            return menu.HitTest(x, y, MenuCenterX(screen), MenuTopY(screen), width, itemHeight, spacing,
                titleHeight);
        }

        /// <summary>Gets level select card rectangle.</summary>
        public static RopeUiRect LevelCard(int index)
        {
            int col = index % 4;
            int row = index / 4;
            return new RopeUiRect(28f + col * 146f, 48f + row * 132f, 140f, 126f);
        }

        /// <summary>Gets lab tool button rectangle.</summary>
        public static RopeUiRect LabToolButton(int toolIndex)
        {
            return new RopeUiRect(8f + toolIndex * 90f, 4f, 86f, 28f);
        }

        /// <summary>Gets lab parameter row rectangle.</summary>
        public static RopeUiRect LabParamRow(int row)
        {
            return new RopeUiRect(382f, 56f + row * 28f, 248f, 26f);
        }

        /// <summary>Gets lab parameter minus button.</summary>
        public static RopeUiRect LabParamMinus(int row)
        {
            return new RopeUiRect(588f, 60f + row * 28f, 18f, 18f);
        }

        /// <summary>Gets lab parameter plus button.</summary>
        public static RopeUiRect LabParamPlus(int row)
        {
            return new RopeUiRect(612f, 60f + row * 28f, 18f, 18f);
        }

        /// <summary>Gets debug toggle row rectangle.</summary>
        public static RopeUiRect DebugToggleRow(int row)
        {
            return new RopeUiRect(12f, 98f + row * 14f, 172f, 13f);
        }

        /// <summary>Gets options row rectangle.</summary>
        public static RopeUiRect OptionRow(int row)
        {
            if (row >= 4)
            {
                return OptionsBackButton;
            }

            return new RopeUiRect(96f, 64f + row * 50f, 448f, 38f);
        }

        /// <summary>Gets options minus button.</summary>
        public static RopeUiRect OptionMinus(int row)
        {
            return new RopeUiRect(488f, 72f + row * 50f, 22f, 22f);
        }

        /// <summary>Gets options plus button.</summary>
        public static RopeUiRect OptionPlus(int row)
        {
            return new RopeUiRect(516f, 72f + row * 50f, 22f, 22f);
        }
    }
}
