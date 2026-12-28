// --------------------------------------------------------------------------
//  File:SurvivalUiLayout.cs
//  Alis: WILDERNESS - The Last Survivor - shared UI layout and hitboxes
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Survival
{
    /// <summary>Logical UI rectangle.</summary>
    public readonly struct SurvivalUiRect
    {
        /// <summary>Initializes a rectangle.</summary>
        /// <param name="x">Left.</param>
        /// <param name="y">Top.</param>
        /// <param name="width">Width.</param>
        /// <param name="height">Height.</param>
        public SurvivalUiRect(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        /// <summary>Gets left.</summary>
        public float X { get; }

        /// <summary>Gets top.</summary>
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

        /// <summary>Checks whether a point is inside.</summary>
        /// <param name="x">Point X.</param>
        /// <param name="y">Point Y.</param>
        /// <returns>Containment.</returns>
        public bool Contains(float x, float y)
        {
            return x >= X && x <= Right && y >= Y && y <= Bottom;
        }
    }

    /// <summary>Shared UI geometry and hitbox helpers.</summary>
    public static class SurvivalUiLayout
    {
        /// <summary>Menu panel width.</summary>
        public const float MenuWidth = 250f;

        /// <summary>Menu item height.</summary>
        public const float MenuItemHeight = 28f;

        /// <summary>Menu spacing.</summary>
        public const float MenuSpacing = 5f;

        /// <summary>Menu title height.</summary>
        public const float MenuTitleHeight = 36f;

        /// <summary>Hotbar slot size.</summary>
        public const float HotbarSlotSize = 30f;

        /// <summary>Hotbar gap.</summary>
        public const float HotbarGap = 3f;

        /// <summary>Inventory panel.</summary>
        public static readonly SurvivalUiRect InventoryPanel = new SurvivalUiRect(66f, 24f, 508f, 312f);

        /// <summary>Crafting panel.</summary>
        public static readonly SurvivalUiRect CraftingPanel = new SurvivalUiRect(40f, 18f, 560f, 326f);

        /// <summary>Build panel.</summary>
        public static readonly SurvivalUiRect BuildPanel = new SurvivalUiRect(40f, 18f, 560f, 326f);

        /// <summary>Map panel.</summary>
        public static readonly SurvivalUiRect MapPanel = new SurvivalUiRect(30f, 12f, 580f, 336f);

        /// <summary>Storage panel.</summary>
        public static readonly SurvivalUiRect StoragePanel = new SurvivalUiRect(60f, 20f, 520f, 320f);

        /// <summary>Station panel.</summary>
        public static readonly SurvivalUiRect StationPanel = new SurvivalUiRect(130f, 40f, 380f, 274f);

        /// <summary>Options panel.</summary>
        public static readonly SurvivalUiRect OptionsPanel = new SurvivalUiRect(116f, 32f, 408f, 294f);

        /// <summary>Armor equipment slot.</summary>
        public static readonly SurvivalUiRect ArmorSlotRect = new SurvivalUiRect(476f, 84f, 42f, 42f);

        /// <summary>Inventory use button.</summary>
        public static readonly SurvivalUiRect InventoryUseButton = new SurvivalUiRect(476f, 138f, 74f, 24f);

        /// <summary>Inventory drop button.</summary>
        public static readonly SurvivalUiRect InventoryDropButton = new SurvivalUiRect(476f, 166f, 74f, 24f);

        /// <summary>Inventory repair button.</summary>
        public static readonly SurvivalUiRect InventoryRepairButton = new SurvivalUiRect(476f, 194f, 74f, 24f);

        /// <summary>Inventory armor unequip button.</summary>
        public static readonly SurvivalUiRect InventoryUnequipButton = new SurvivalUiRect(476f, 222f, 74f, 24f);

        /// <summary>Crafting panel craft button.</summary>
        public static readonly SurvivalUiRect CraftButton = new SurvivalUiRect(438f, 300f, 124f, 26f);

        /// <summary>Build panel place button.</summary>
        public static readonly SurvivalUiRect BuildPlaceButton = new SurvivalUiRect(438f, 300f, 124f, 26f);

        /// <summary>Station panel start button.</summary>
        public static readonly SurvivalUiRect StationStartButton = new SurvivalUiRect(250f, 262f, 140f, 26f);

        /// <summary>Options back row.</summary>
        public static readonly SurvivalUiRect OptionsBackButton = new SurvivalUiRect(200f, 256f, 240f, 28f);

        /// <summary>Gets a hotbar slot rectangle.</summary>
        /// <param name="index">Slot index 0..7.</param>
        /// <returns>Rectangle.</returns>
        public static SurvivalUiRect HotbarSlot(int index)
        {
            float total = SurvivalConfig.HotbarSlots * HotbarSlotSize + (SurvivalConfig.HotbarSlots - 1) * HotbarGap;
            float startX = (SurvivalConfig.DesignWidth - total) * 0.5f;
            return new SurvivalUiRect(startX + index * (HotbarSlotSize + HotbarGap), 325f, HotbarSlotSize,
                HotbarSlotSize);
        }

        /// <summary>Gets inventory grid slot rectangle.</summary>
        /// <param name="index">Slot index 0..23.</param>
        /// <returns>Rectangle.</returns>
        public static SurvivalUiRect InventorySlot(int index)
        {
            int col = index % 8;
            int row = index / 8;
            return new SurvivalUiRect(94f + col * 46f, 80f + row * 46f, 42f, 42f);
        }

        /// <summary>Gets crafting category tab rectangle.</summary>
        /// <param name="index">Tab index 0..2.</param>
        /// <returns>Rectangle.</returns>
        public static SurvivalUiRect CraftCategoryTab(int index)
        {
            return new SurvivalUiRect(56f + index * 82f, 56f, 78f, 24f);
        }

        /// <summary>Gets a visible crafting recipe row rectangle.</summary>
        /// <param name="row">Visible row 0..8.</param>
        /// <returns>Rectangle.</returns>
        public static SurvivalUiRect CraftRecipeRow(int row)
        {
            return new SurvivalUiRect(56f, 88f + row * 24f, 244f, 21f);
        }

        /// <summary>Gets a build structure row rectangle.</summary>
        /// <param name="row">Row 0..9.</param>
        /// <returns>Rectangle.</returns>
        public static SurvivalUiRect BuildRow(int row)
        {
            return new SurvivalUiRect(56f, 58f + row * 24f, 244f, 21f);
        }

        /// <summary>Gets a chest storage slot rectangle.</summary>
        /// <param name="index">Slot 0..15.</param>
        /// <returns>Rectangle.</returns>
        public static SurvivalUiRect ChestSlot(int index)
        {
            int col = index % 4;
            int row = index / 4;
            return new SurvivalUiRect(82f + col * 39f, 76f + row * 39f, 36f, 36f);
        }

        /// <summary>Gets a player inventory slot rectangle inside the storage panel.</summary>
        /// <param name="index">Slot 0..23.</param>
        /// <returns>Rectangle.</returns>
        public static SurvivalUiRect StorageInventorySlot(int index)
        {
            int col = index % 8;
            int row = index / 8;
            return new SurvivalUiRect(258f + col * 32f, 76f + row * 32f, 29f, 29f);
        }

        /// <summary>Gets a station recipe row rectangle.</summary>
        /// <param name="row">Row 0..3.</param>
        /// <returns>Rectangle.</returns>
        public static SurvivalUiRect StationRecipeRow(int row)
        {
            return new SurvivalUiRect(146f, 96f + row * 30f, 348f, 26f);
        }

        /// <summary>Gets an options row rectangle.</summary>
        /// <param name="row">Row 0..4.</param>
        /// <returns>Rectangle.</returns>
        public static SurvivalUiRect OptionRow(int row)
        {
            return row == 4
                ? new SurvivalUiRect(132f, 256f, 376f, 28f)
                : new SurvivalUiRect(132f, 86f + row * 42f, 376f, 36f);
        }

        /// <summary>Gets options minus button rectangle.</summary>
        /// <param name="row">Row.</param>
        /// <returns>Rectangle.</returns>
        public static SurvivalUiRect OptionMinus(int row)
        {
            return new SurvivalUiRect(140f, 92f + row * 42f, 22f, 24f);
        }

        /// <summary>Gets options plus button rectangle.</summary>
        /// <param name="row">Row.</param>
        /// <returns>Rectangle.</returns>
        public static SurvivalUiRect OptionPlus(int row)
        {
            return new SurvivalUiRect(470f, 92f + row * 42f, 22f, 24f);
        }

        /// <summary>Gets panel close button rectangle.</summary>
        /// <param name="panel">Panel bounds.</param>
        /// <returns>Rectangle.</returns>
        public static SurvivalUiRect CloseButton(SurvivalUiRect panel)
        {
            return new SurvivalUiRect(panel.Right - 30f, panel.Y + 6f, 24f, 20f);
        }

        /// <summary>Gets menu center X for a screen.</summary>
        /// <param name="screen">Screen.</param>
        /// <returns>Center X.</returns>
        public static float MenuCenterX(SurvivalScreen screen)
        {
            return screen == SurvivalScreen.MainMenu ? 486f : 320f;
        }

        /// <summary>Gets menu top Y for a screen.</summary>
        /// <param name="screen">Screen.</param>
        /// <returns>Top Y.</returns>
        public static float MenuTopY(SurvivalScreen screen)
        {
            switch (screen)
            {
                case SurvivalScreen.MainMenu:
                    return 122f;
                case SurvivalScreen.Paused:
                    return 52f;
                case SurvivalScreen.Death:
                    return 174f;
                default:
                    return 184f;
            }
        }

        /// <summary>Hit-tests active menu.</summary>
        /// <param name="menu">Menu.</param>
        /// <param name="x">Logical X.</param>
        /// <param name="y">Logical Y.</param>
        /// <param name="screen">Screen.</param>
        /// <returns>Index or -1.</returns>
        public static int HitTestMenu(UiMenu menu, float x, float y, SurvivalScreen screen)
        {
            if (menu == null)
            {
                return -1;
            }

            return menu.HitTest(x, y, MenuCenterX(screen), MenuTopY(screen), MenuWidth, MenuItemHeight,
                MenuSpacing, MenuTitleHeight);
        }
    }
}
