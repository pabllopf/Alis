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
        public const float MenuWidth = 232f;

        /// <summary>Menu item height.</summary>
        public const float MenuItemHeight = 26f;

        /// <summary>Menu item spacing.</summary>
        public const float MenuSpacing = 5f;

        /// <summary>Menu title height.</summary>
        public const float MenuTitleHeight = 32f;

        /// <summary>Options panel.</summary>
        public static readonly RopeUiRect OptionsPanel = new RopeUiRect(152f, 62f, 336f, 236f);

        /// <summary>Options back button.</summary>
        public static readonly RopeUiRect OptionsBackButton = new RopeUiRect(200f, 252f, 240f, 26f);

        /// <summary>Victory menu top/panel.</summary>
        public static readonly RopeUiRect VictoryPanel = new RopeUiRect(190f, 196f, 260f, 154f);

        /// <summary>Pause panel.</summary>
        public static readonly RopeUiRect PausePanel = new RopeUiRect(200f, 68f, 240f, 184f);

        /// <summary>Level select card grid origin.</summary>
        public static readonly RopeUiRect LevelGrid = new RopeUiRect(48f, 78f, 544f, 232f);

        /// <summary>Lab parameter panel.</summary>
        public static readonly RopeUiRect LabParamPanel = new RopeUiRect(468f, 42f, 160f, 214f);

        /// <summary>Lab pause button.</summary>
        public static readonly RopeUiRect LabPauseButton = new RopeUiRect(468f, 262f, 48f, 22f);

        /// <summary>Lab step button.</summary>
        public static readonly RopeUiRect LabStepButton = new RopeUiRect(520f, 262f, 48f, 22f);

        /// <summary>Lab reset button.</summary>
        public static readonly RopeUiRect LabResetButton = new RopeUiRect(572f, 262f, 56f, 22f);

        /// <summary>Debug toggles panel origin.</summary>
        public static readonly RopeUiRect DebugTogglePanel = new RopeUiRect(6f, 170f, 172f, 158f);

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
                case RopeScreen.MainMenu: return 122f;
                case RopeScreen.Paused: return 74f;
                case RopeScreen.Victory: return 196f;
                default: return 122f;
            }
        }

        /// <summary>Hit-tests a UiMenu for the active screen.</summary>
        public static int HitTestMenu(UiMenu menu, float x, float y, RopeScreen screen)
        {
            if (menu == null)
            {
                return -1;
            }

            float itemHeight = screen == RopeScreen.Victory ? 22f : MenuItemHeight;
            float spacing = screen == RopeScreen.Victory ? 4f : MenuSpacing;
            float titleHeight = screen == RopeScreen.Victory ? 28f : MenuTitleHeight;
            return menu.HitTest(x, y, MenuCenterX(screen), MenuTopY(screen), MenuWidth, itemHeight, spacing,
                titleHeight);
        }

        /// <summary>Gets level select card rectangle.</summary>
        public static RopeUiRect LevelCard(int index)
        {
            int col = index % 4;
            int row = index / 4;
            return new RopeUiRect(52f + col * 132f, 82f + row * 116f, 120f, 108f);
        }

        /// <summary>Gets lab tool button rectangle.</summary>
        public static RopeUiRect LabToolButton(int toolIndex)
        {
            return new RopeUiRect(8f + toolIndex * 78f, 8f, 74f, 24f);
        }

        /// <summary>Gets lab parameter row rectangle.</summary>
        public static RopeUiRect LabParamRow(int row)
        {
            return new RopeUiRect(474f, 52f + row * 24f, 148f, 22f);
        }

        /// <summary>Gets lab parameter minus button.</summary>
        public static RopeUiRect LabParamMinus(int row)
        {
            return new RopeUiRect(560f, 55f + row * 24f, 18f, 16f);
        }

        /// <summary>Gets lab parameter plus button.</summary>
        public static RopeUiRect LabParamPlus(int row)
        {
            return new RopeUiRect(610f, 55f + row * 24f, 18f, 16f);
        }

        /// <summary>Gets debug toggle row rectangle.</summary>
        public static RopeUiRect DebugToggleRow(int row)
        {
            return new RopeUiRect(10f, 188f + row * 11f, 164f, 10f);
        }

        /// <summary>Gets options row rectangle.</summary>
        public static RopeUiRect OptionRow(int row)
        {
            return new RopeUiRect(172f, 112f + row * 30f, 296f, 26f);
        }

        /// <summary>Gets options minus button.</summary>
        public static RopeUiRect OptionMinus(int row)
        {
            return new RopeUiRect(407f, 116f + row * 30f, 18f, 18f);
        }

        /// <summary>Gets options plus button.</summary>
        public static RopeUiRect OptionPlus(int row)
        {
            return new RopeUiRect(457f, 116f + row * 30f, 18f, 18f);
        }
    }
}
