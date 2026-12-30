// --------------------------------------------------------------------------
//  File: InfernalUiLayout.cs
//  Alis: INFERNAL PROTOCOL - 1280x720 logical HUD, menu, panel and hitbox layout
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The infernal rect
    /// </summary>
    public readonly struct InfernalRect
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="InfernalRect"/> class
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        public InfernalRect(float x, float y, float width, float height) { X = x; Y = y; Width = width; Height = height; }
        /// <summary>
        /// Gets the value of the x
        /// </summary>
        public float X { get; }
        /// <summary>
        /// Gets the value of the y
        /// </summary>
        public float Y { get; }
        /// <summary>
        /// Gets the value of the width
        /// </summary>
        public float Width { get; }
        /// <summary>
        /// Gets the value of the height
        /// </summary>
        public float Height { get; }
        /// <summary>
        /// Gets the value of the right
        /// </summary>
        public float Right => X + Width;
        /// <summary>
        /// Gets the value of the bottom
        /// </summary>
        public float Bottom => Y + Height;
        /// <summary>
        /// Gets the value of the center x
        /// </summary>
        public float CenterX => X + Width * 0.5f;
        /// <summary>
        /// Gets the value of the center y
        /// </summary>
        public float CenterY => Y + Height * 0.5f;
        /// <summary>
        /// Containses the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool Contains(float x, float y) => x >= X && x <= Right && y >= Y && y <= Bottom;
    }

    /// <summary>
    /// The infernal ui layout class
    /// </summary>
    public static class InfernalUiLayout
    {
        /// <summary>
        /// The design width
        /// </summary>
        public const float Width = GameConfig.DesignWidth;
        /// <summary>
        /// The design height
        /// </summary>
        public const float Height = GameConfig.DesignHeight;
        /// <summary>
        /// The main menu item count
        /// </summary>
        public const int MainMenuItemCount = 5;
        /// <summary>
        /// The pause menu item count
        /// </summary>
        public const int PauseMenuItemCount = 5;
        /// <summary>
        /// The results menu item count
        /// </summary>
        public const int ResultsMenuItemCount = 3;

        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect HealthPanel = new InfernalRect(28f, 590f, 318f, 104f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect WeaponPanel = new InfernalRect(430f, 612f, 420f, 82f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect EquipmentPanel = new InfernalRect(934f, 590f, 318f, 104f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect ObjectivePanel = new InfernalRect(24f, 22f, 460f, 58f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect CombatStatsPanel = new InfernalRect(970f, 22f, 286f, 58f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect BossBar = new InfernalRect(320f, 108f, 640f, 26f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect MainMenuPanel = new InfernalRect(700f, 136f, 500f, 416f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect SettingsPanel = new InfernalRect(250f, 70f, 780f, 580f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect ControlsPanel = new InfernalRect(230f, 60f, 820f, 600f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect LoadPanel = new InfernalRect(310f, 118f, 660f, 480f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect PausePanel = new InfernalRect(450f, 146f, 380f, 360f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect ResultsPanel = new InfernalRect(340f, 120f, 600f, 500f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect LevelSelectPanel = new InfernalRect(120f, 80f, 1040f, 580f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect SettingsBackButton = new InfernalRect(470f, 584f, 340f, 44f);
        /// <summary>
        /// The infernal rect
        /// </summary>
        public static readonly InfernalRect ControlsBackButton = new InfernalRect(470f, 590f, 340f, 44f);

        /// <summary>
        /// The main menu center
        /// </summary>
        public const float MainMenuCenterX = 950f;
        /// <summary>
        /// The main menu top
        /// </summary>
        public const float MainMenuTopY = 184f;
        /// <summary>
        /// The main menu width
        /// </summary>
        public const float MainMenuWidth = 440f;
        /// <summary>
        /// The main menu item height
        /// </summary>
        public const float MainMenuItemHeight = 50f;
        /// <summary>
        /// The main menu spacing
        /// </summary>
        public const float MainMenuSpacing = 10f;
        /// <summary>
        /// The main menu title height
        /// </summary>
        public const float MainMenuTitleHeight = 54f;

        /// <summary>
        /// The pause menu center
        /// </summary>
        public const float PauseMenuCenterX = 640f;
        /// <summary>
        /// The pause menu top
        /// </summary>
        public const float PauseMenuTopY = 182f;
        /// <summary>
        /// The pause menu width
        /// </summary>
        public const float PauseMenuWidth = 300f;
        /// <summary>
        /// The pause menu item height
        /// </summary>
        public const float PauseMenuItemHeight = 44f;
        /// <summary>
        /// The pause menu spacing
        /// </summary>
        public const float PauseMenuSpacing = 8f;
        /// <summary>
        /// The pause menu title height
        /// </summary>
        public const float PauseMenuTitleHeight = 54f;

        /// <summary>
        /// The results menu center
        /// </summary>
        public const float ResultsMenuCenterX = 640f;
        /// <summary>
        /// The results menu top
        /// </summary>
        public const float ResultsMenuTopY = 420f;
        /// <summary>
        /// The results menu width
        /// </summary>
        public const float ResultsMenuWidth = 360f;
        /// <summary>
        /// The results menu item height
        /// </summary>
        public const float ResultsMenuItemHeight = 42f;
        /// <summary>
        /// The results menu spacing
        /// </summary>
        public const float ResultsMenuSpacing = 10f;
        /// <summary>
        /// The results menu title height
        /// </summary>
        public const float ResultsMenuTitleHeight = 0f;

        /// <summary>
        /// Settingses the row using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The infernal rect</returns>
        public static InfernalRect SettingsRow(int index)
        {
            return new InfernalRect(290f, 138f + index * 46f, 700f, 38f);
        }

        /// <summary>
        /// Settingses the minus button using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The infernal rect</returns>
        public static InfernalRect SettingsMinusButton(int index)
        {
            return new InfernalRect(844f, 143f + index * 46f, 42f, 28f);
        }

        /// <summary>
        /// Settingses the plus button using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The infernal rect</returns>
        public static InfernalRect SettingsPlusButton(int index)
        {
            return new InfernalRect(944f, 143f + index * 46f, 42f, 28f);
        }

        /// <summary>
        /// Controlses the row using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The infernal rect</returns>
        public static InfernalRect ControlsRow(int index)
        {
            int col = index % 2;
            int row = index / 2;
            return new InfernalRect(266f + col * 382f, 132f + row * 46f, 364f, 38f);
        }

        /// <summary>
        /// Levels the card using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The infernal rect</returns>
        public static InfernalRect LevelCard(int index)
        {
            int col = index % 4;
            int row = index / 4;
            return new InfernalRect(160f + col * 248f, 166f + row * 214f, 216f, 140f);
        }

        /// <summary>
        /// Resultses the row using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The infernal rect</returns>
        public static InfernalRect ResultsRow(int index)
        {
            return new InfernalRect(640f - 180f, ResultsMenuTopY + index * 52f, 360f, 42f);
        }

        /// <summary>
        /// Hits the test settings row using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The int</returns>
        public static int HitTestSettingsRow(float x, float y)
        {
            for (int i = 0; i < GameSettings.OptionRowCount; i++) if (SettingsRow(i).Contains(x, y)) return i;
            return -1;
        }

        /// <summary>
        /// Hits the test controls row using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The int</returns>
        public static int HitTestControlsRow(float x, float y)
        {
            int count = System.Enum.GetValues(typeof(PlayerAction)).Length;
            for (int i = 0; i < count; i++) if (ControlsRow(i).Contains(x, y)) return i;
            return -1;
        }

        /// <summary>
        /// Hits the test level card using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The int</returns>
        public static int HitTestLevelCard(float x, float y)
        {
            for (int i = 0; i < GameConfig.LevelCount; i++) if (LevelCard(i).Contains(x, y)) return i;
            return -1;
        }

        /// <summary>
        /// Hits the test results row using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The int</returns>
        public static int HitTestResultsRow(float x, float y)
        {
            for (int i = 0; i < ResultsMenuItemCount; i++) if (ResultsRow(i).Contains(x, y)) return i;
            return -1;
        }
    }

    /// <summary>Simple logical menu model used by renderer and tests.</summary>
    public sealed class GameMenu
    {
        /// <summary>
        /// The items
        /// </summary>
        private readonly string[] _items;
        /// <summary>
        /// Initializes a new instance of the <see cref="GameMenu"/> class
        /// </summary>
        /// <param name="items">The items</param>
        public GameMenu(params string[] items) { _items = items; SelectedIndex = 0; }
        /// <summary>
        /// Gets the value of the count
        /// </summary>
        public int Count => _items.Length;
        /// <summary>
        /// The index
        /// </summary>
        public string this[int index] => _items[index];
        /// <summary>
        /// Gets or sets the value of the selected index
        /// </summary>
        public int SelectedIndex { get; private set; }
        /// <summary>
        /// Gets the value of the selected item
        /// </summary>
        public string SelectedItem => SelectedIndex >= 0 && SelectedIndex < Count ? _items[SelectedIndex] : string.Empty;
        /// <summary>
        /// Selects the index
        /// </summary>
        /// <param name="index">The index</param>
        public void Select(int index)
        {
            if (Count == 0) { SelectedIndex = -1; return; }
            int wrapped = index % Count;
            if (wrapped < 0) wrapped += Count;
            SelectedIndex = wrapped;
        }
        /// <summary>
        /// Moves the selection using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        public void MoveSelection(int delta) => Select((SelectedIndex < 0 ? 0 : SelectedIndex) + delta);
    }
}
