// --------------------------------------------------------------------------
//  File:TowerUiLayout.cs
//  Alis: Tower Defense - Last Bastion - shared UI hitboxes and menu geometry
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Graphic.Ui;

namespace Alis.Sample.TowerDefense
{
    /// <summary>Simple logical rectangle used for clickable UI regions.</summary>
    public readonly struct TowerUiRect
    {
        /// <summary>Initializes a rectangle.</summary>
        /// <param name="x">Left.</param>
        /// <param name="y">Top.</param>
        /// <param name="width">Width.</param>
        /// <param name="height">Height.</param>
        public TowerUiRect(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        /// <summary>Gets left coordinate.</summary>
        public float X { get; }

        /// <summary>Gets top coordinate.</summary>
        public float Y { get; }

        /// <summary>Gets width.</summary>
        public float Width { get; }

        /// <summary>Gets height.</summary>
        public float Height { get; }

        /// <summary>Gets right coordinate.</summary>
        public float Right => X + Width;

        /// <summary>Gets bottom coordinate.</summary>
        public float Bottom => Y + Height;

        /// <summary>Gets center X.</summary>
        public float CenterX => X + Width * 0.5f;

        /// <summary>Gets center Y.</summary>
        public float CenterY => Y + Height * 0.5f;

        /// <summary>Returns true when a logical point is inside the rectangle.</summary>
        /// <param name="x">Point X.</param>
        /// <param name="y">Point Y.</param>
        /// <returns>Containment.</returns>
        public bool Contains(float x, float y)
        {
            return x >= X && x <= Right && y >= Y && y <= Bottom;
        }
    }

    /// <summary>Shared layout constants and hitbox helpers for drawing and pointer input.</summary>
    public static class TowerUiLayout
    {
        /// <summary>Menu panel width.</summary>
        public const float MenuWidth = 250f;

        /// <summary>Menu item height.</summary>
        public const float MenuItemHeight = 30f;

        /// <summary>Menu item spacing.</summary>
        public const float MenuSpacing = 6f;

        /// <summary>Menu title area height.</summary>
        public const float MenuTitleHeight = 40f;

        /// <summary>Start wave button in top HUD.</summary>
        public static readonly TowerUiRect StartWaveButton = new TowerUiRect(480f, 5f, 78f, 24f);

        /// <summary>Game speed button in top HUD.</summary>
        public static readonly TowerUiRect SpeedButton = new TowerUiRect(562f, 5f, 38f, 24f);

        /// <summary>Pause button in top HUD.</summary>
        public static readonly TowerUiRect PauseButton = new TowerUiRect(604f, 5f, 32f, 24f);

        /// <summary>Selected tower panel on the bottom bar.</summary>
        public static readonly TowerUiRect TowerPanel = new TowerUiRect(380f, 297f, 256f, 58f);

        /// <summary>Upgrade button in selected tower panel.</summary>
        public static readonly TowerUiRect UpgradeButton = new TowerUiRect(384f, 327f, 94f, 24f);

        /// <summary>Sell button in selected tower panel.</summary>
        public static readonly TowerUiRect SellButton = new TowerUiRect(482f, 327f, 68f, 24f);

        /// <summary>Target priority button in selected tower panel.</summary>
        public static readonly TowerUiRect TargetButton = new TowerUiRect(554f, 327f, 78f, 24f);

        /// <summary>Options panel rectangle.</summary>
        public static readonly TowerUiRect OptionsPanel = new TowerUiRect(150f, 68f, 340f, 224f);

        /// <summary>Back row rectangle in options.</summary>
        public static readonly TowerUiRect OptionsBackButton = new TowerUiRect(230f, 238f, 180f, 28f);

        /// <summary>Back button in how-to-play panel.</summary>
        public static readonly TowerUiRect HowToPlayBackButton = new TowerUiRect(250f, 322f, 140f, 24f);

        /// <summary>Gets a bottom build-bar button rectangle.</summary>
        /// <param name="index">Tower slot 0..4.</param>
        /// <returns>Button rectangle.</returns>
        public static TowerUiRect BuildButton(int index)
        {
            return new TowerUiRect(4f + index * 75f, 297f, 72f, 58f);
        }

        /// <summary>Gets an options row rectangle.</summary>
        /// <param name="row">Row index 0..3.</param>
        /// <returns>Row rectangle.</returns>
        public static TowerUiRect OptionRow(int row)
        {
            return new TowerUiRect(170f, 132f + row * 36f, 300f, 30f);
        }

        /// <summary>Gets a minus button rectangle for a volume row.</summary>
        /// <param name="row">Row index 0..2.</param>
        /// <returns>Rectangle.</returns>
        public static TowerUiRect OptionMinus(int row)
        {
            return new TowerUiRect(406f, 136f + row * 36f, 18f, 22f);
        }

        /// <summary>Gets a plus button rectangle for a volume row.</summary>
        /// <param name="row">Row index 0..2.</param>
        /// <returns>Rectangle.</returns>
        public static TowerUiRect OptionPlus(int row)
        {
            return new TowerUiRect(450f, 136f + row * 36f, 18f, 22f);
        }

        /// <summary>Gets the menu center X for a screen using a menu.</summary>
        /// <param name="screen">Screen.</param>
        /// <returns>Center X.</returns>
        public static float MenuCenterX(TowerScreen screen)
        {
            return screen == TowerScreen.MainMenu ? 150f : 320f;
        }

        /// <summary>Gets the menu top Y for a screen using a menu.</summary>
        /// <param name="screen">Screen.</param>
        /// <returns>Top Y.</returns>
        public static float MenuTopY(TowerScreen screen)
        {
            switch (screen)
            {
                case TowerScreen.MainMenu:
                    return 124f;
                case TowerScreen.Paused:
                    return 96f;
                default:
                    return 224f;
            }
        }

        /// <summary>Returns the clicked menu item index, or -1.</summary>
        /// <param name="menu">Menu to test.</param>
        /// <param name="pointX">Logical pointer X.</param>
        /// <param name="pointY">Logical pointer Y.</param>
        /// <param name="screen">Current screen.</param>
        /// <returns>Item index or -1.</returns>
        public static int HitTestMenu(UiMenu menu, float pointX, float pointY, TowerScreen screen)
        {
            if (menu == null)
            {
                return -1;
            }

            return menu.HitTest(pointX, pointY, MenuCenterX(screen), MenuTopY(screen), MenuWidth, MenuItemHeight,
                MenuSpacing, MenuTitleHeight);
        }

        /// <summary>Returns the clicked tile index if a point is inside the map viewport.</summary>
        /// <param name="worldX">World X.</param>
        /// <param name="worldY">World Y.</param>
        /// <returns>Tower slot 0..4, or -1.</returns>
        public static int HitTestBuildButton(float worldX, float worldY)
        {
            for (int i = 0; i < TowerCatalog.Count; i++)
            {
                if (BuildButton(i).Contains(worldX, worldY))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
