// --------------------------------------------------------------------------
//  File: CityUiLayout.cs
//  Alis: METROPOLIS - CITY ARCHITECT - logical 960x540 UI layout and hitboxes
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Logical UI rectangle with containment helpers.</summary>
    public readonly struct CityUiRect
    {
        public CityUiRect(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float X { get; }
        public float Y { get; }
        public float Width { get; }
        public float Height { get; }
        public float Right => X + Width;
        public float Bottom => Y + Height;
        public float CenterX => X + Width * 0.5f;
        public float CenterY => Y + Height * 0.5f;
        public bool Contains(float x, float y) => x >= X && x <= Right && y >= Y && y <= Bottom;
    }

    /// <summary>Shared rects and hit testing for HUD, build bar, panels, menus, options and debug overlay.</summary>
    public static class CityUiLayout
    {
        public const int CategoryCount = 6;
        public const int HudButtonCount = 7;
        public const int BuildItemColumns = 13;
        public const int BuildItemRows = 2;
        public const int VisibleBuildItems = BuildItemColumns * BuildItemRows;

        public static readonly CityUiRect HudBar = new CityUiRect(0f, 0f, 960f, 38f);
        public static readonly CityUiRect BuildBar = new CityUiRect(0f, 424f, 960f, 116f);
        public static readonly CityUiRect ModalPanel = new CityUiRect(170f, 56f, 620f, 344f);
        public static readonly CityUiRect ModalCloseButton = new CityUiRect(738f, 64f, 42f, 24f);
        public static readonly CityUiRect BuildingPanel = new CityUiRect(736f, 48f, 216f, 286f);
        public static readonly CityUiRect OptionsPanel = new CityUiRect(250f, 108f, 460f, 300f);
        public static readonly CityUiRect OptionsBackButton = new CityUiRect(360f, 366f, 240f, 28f);
        public static readonly CityUiRect LoadPanel = new CityUiRect(280f, 112f, 400f, 290f);
        public static readonly CityUiRect LoadBackButton = new CityUiRect(360f, 416f, 240f, 28f);
        public static readonly CityUiRect DebugPanel = new CityUiRect(4f, 42f, 224f, 229f);
        public static readonly CityUiRect BrushMinusButton = new CityUiRect(648f, 510f, 24f, 22f);
        public static readonly CityUiRect BrushPlusButton = new CityUiRect(706f, 510f, 24f, 22f);

        private static readonly string[] CategoryLabels =
        {
            "ROADS", "RESIDENTIAL", "COMMERCIAL", "INDUSTRIAL", "SERVICES", "DECORATION"
        };

        private static readonly string[] HudButtonLabels =
        {
            "ECONOMY", "POP", "STATS", "GOALS", "LAYERS", "SPEED", "MENU"
        };

        private static readonly float[] HudButtonWidths = { 60f, 54f, 54f, 50f, 56f, 58f, 56f };

        public static string CategoryLabel(int index)
        {
            return index >= 0 && index < CategoryLabels.Length ? CategoryLabels[index] : string.Empty;
        }

        public static string HudButtonLabel(int index)
        {
            return index >= 0 && index < HudButtonLabels.Length ? HudButtonLabels[index] : string.Empty;
        }

        /// <summary>Gets category tab rectangle.</summary>
        public static CityUiRect CategoryTab(int index)
        {
            return new CityUiRect(8f + index * 102f, 507f, 98f, 27f);
        }

        /// <summary>Gets build item button rectangle.</summary>
        public static CityUiRect BuildItemButton(int index)
        {
            int col = index % BuildItemColumns;
            int row = index / BuildItemColumns;
            return new CityUiRect(8f + col * 72f, 430f + row * 37f, 68f, 34f);
        }

        /// <summary>Gets top HUD button rectangle.</summary>
        public static CityUiRect HudButtonRect(int index)
        {
            float x = 540f;
            for (int i = 0; i < index && i < HudButtonWidths.Length; i++)
            {
                x += HudButtonWidths[i] + 4f;
            }

            return new CityUiRect(x, 5f, index >= 0 && index < HudButtonWidths.Length ? HudButtonWidths[index] : 50f, 28f);
        }

        /// <summary>Gets selected building action button rectangle (Upgrade, Toggle, Repair, Demolish, Stats).</summary>
        public static CityUiRect BuildingActionButton(int index)
        {
            int col = index % 2;
            int row = index / 2;
            return new CityUiRect(744f + col * 104f, 266f + row * 22f, 98f, 19f);
        }

        /// <summary>Gets tax row minus button in the economy panel.</summary>
        public static CityUiRect TaxMinusButton(int row)
        {
            return new CityUiRect(520f, 160f + row * 38f, 24f, 22f);
        }

        /// <summary>Gets tax row plus button in the economy panel.</summary>
        public static CityUiRect TaxPlusButton(int row)
        {
            return new CityUiRect(614f, 160f + row * 38f, 24f, 22f);
        }

        /// <summary>Gets tax row body rectangle.</summary>
        public static CityUiRect TaxRow(int row)
        {
            return new CityUiRect(190f, 156f + row * 38f, 460f, 30f);
        }

        /// <summary>Gets information layer button (0..8).</summary>
        public static CityUiRect InfoLayerButton(int index)
        {
            int col = index % 3;
            int row = index / 3;
            return new CityUiRect(200f + col * 190f, 130f + row * 64f, 176f, 52f);
        }

        /// <summary>Gets load-game slot row (0..3).</summary>
        public static CityUiRect LoadSlotRow(int index)
        {
            return new CityUiRect(300f, 142f + index * 54f, 360f, 46f);
        }

        /// <summary>Gets options minus button row (0..2 master/music/sfx).</summary>
        public static CityUiRect OptionMinusButton(int row)
        {
            return new CityUiRect(466f, 172f + row * 44f, 24f, 24f);
        }

        /// <summary>Gets options plus button row.</summary>
        public static CityUiRect OptionPlusButton(int row)
        {
            return new CityUiRect(580f, 172f + row * 44f, 24f, 24f);
        }

        /// <summary>Gets options row rectangle.</summary>
        public static CityUiRect OptionRow(int row)
        {
            return new CityUiRect(276f, 166f + row * 44f, 344f, 32f);
        }

        /// <summary>Gets debug flag toggle row.</summary>
        public static CityUiRect DebugFlagRow(int index)
        {
            return new CityUiRect(8f, 152f + index * 17f, 180f, 15f);
        }

        // Menu constants (used both for drawing and click hit testing).
        public const float MainMenuCenterX = 740f;
        public const float MainMenuTopY = 160f;
        public const float MainMenuWidth = 300f;
        public const float MainMenuItemHeight = 40f;
        public const float MainMenuSpacing = 8f;
        public const float MainMenuTitleHeight = 44f;

        public const float PauseMenuCenterX = 480f;
        public const float PauseMenuTopY = 150f;
        public const float PauseMenuWidth = 320f;
        public const float PauseMenuItemHeight = 38f;
        public const float PauseMenuSpacing = 8f;
        public const float PauseMenuTitleHeight = 44f;

        /// <summary>Hit-tests main or pause menu.</summary>
        public static int HitTestMenu(UiMenu menu, float x, float y, bool mainMenu)
        {
            if (menu == null)
            {
                return -1;
            }

            return menu.HitTest(x, y, mainMenu ? MainMenuCenterX : PauseMenuCenterX,
                mainMenu ? MainMenuTopY : PauseMenuTopY, mainMenu ? MainMenuWidth : PauseMenuWidth,
                mainMenu ? MainMenuItemHeight : PauseMenuItemHeight,
                mainMenu ? MainMenuSpacing : PauseMenuSpacing,
                mainMenu ? MainMenuTitleHeight : PauseMenuTitleHeight);
        }

        /// <summary>Gets panel item index for clicks on the build bar.</summary>
        public static int HitTestBuildItem(float x, float y, int itemCount)
        {
            for (int i = 0; i < itemCount && i < VisibleBuildItems; i++)
            {
                if (BuildItemButton(i).Contains(x, y))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Gets category index for a click point or -1.</summary>
        public static int HitTestCategory(float x, float y)
        {
            for (int i = 0; i < CategoryCount; i++)
            {
                if (CategoryTab(i).Contains(x, y)) return i;
            }

            return -1;
        }

        /// <summary>Gets HUD button index for a click point or -1.</summary>
        public static int HitTestHudButton(float x, float y)
        {
            for (int i = 0; i < HudButtonCount; i++)
            {
                if (HudButtonRect(i).Contains(x, y)) return i;
            }

            return -1;
        }

        /// <summary>Gets building action index for a click point or -1.</summary>
        public static int HitTestBuildingAction(float x, float y)
        {
            for (int i = 0; i < 5; i++)
            {
                if (BuildingActionButton(i).Contains(x, y)) return i;
            }

            return -1;
        }

        /// <summary>Gets information layer button index or -1.</summary>
        public static int HitTestInfoLayer(float x, float y)
        {
            for (int i = 0; i < 9; i++)
            {
                if (InfoLayerButton(i).Contains(x, y)) return i;
            }

            return -1;
        }
    }
}
