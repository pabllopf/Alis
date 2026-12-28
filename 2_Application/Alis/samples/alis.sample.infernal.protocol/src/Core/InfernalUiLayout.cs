// --------------------------------------------------------------------------
//  File: InfernalUiLayout.cs
//  Alis: INFERNAL PROTOCOL - 1280x720 logical HUD, menu, panel and hitbox layout
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.InfernalProtocol
{
    public readonly struct InfernalRect
    {
        public InfernalRect(float x, float y, float width, float height) { X = x; Y = y; Width = width; Height = height; }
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

    public static class InfernalUiLayout
    {
        public const float Width = GameConfig.DesignWidth;
        public const float Height = GameConfig.DesignHeight;
        public const int MainMenuItemCount = 5;
        public const int PauseMenuItemCount = 5;
        public const int ResultsMenuItemCount = 3;

        public static readonly InfernalRect HealthPanel = new InfernalRect(28f, 590f, 318f, 104f);
        public static readonly InfernalRect WeaponPanel = new InfernalRect(430f, 612f, 420f, 82f);
        public static readonly InfernalRect EquipmentPanel = new InfernalRect(934f, 590f, 318f, 104f);
        public static readonly InfernalRect ObjectivePanel = new InfernalRect(24f, 22f, 460f, 58f);
        public static readonly InfernalRect CombatStatsPanel = new InfernalRect(970f, 22f, 286f, 58f);
        public static readonly InfernalRect BossBar = new InfernalRect(320f, 108f, 640f, 26f);
        public static readonly InfernalRect MainMenuPanel = new InfernalRect(700f, 136f, 500f, 416f);
        public static readonly InfernalRect SettingsPanel = new InfernalRect(250f, 70f, 780f, 580f);
        public static readonly InfernalRect ControlsPanel = new InfernalRect(230f, 60f, 820f, 600f);
        public static readonly InfernalRect LoadPanel = new InfernalRect(310f, 118f, 660f, 480f);
        public static readonly InfernalRect PausePanel = new InfernalRect(450f, 146f, 380f, 360f);
        public static readonly InfernalRect ResultsPanel = new InfernalRect(340f, 120f, 600f, 500f);
        public static readonly InfernalRect LevelSelectPanel = new InfernalRect(120f, 80f, 1040f, 580f);
        public static readonly InfernalRect SettingsBackButton = new InfernalRect(470f, 584f, 340f, 44f);
        public static readonly InfernalRect ControlsBackButton = new InfernalRect(470f, 590f, 340f, 44f);

        public const float MainMenuCenterX = 950f;
        public const float MainMenuTopY = 184f;
        public const float MainMenuWidth = 440f;
        public const float MainMenuItemHeight = 50f;
        public const float MainMenuSpacing = 10f;
        public const float MainMenuTitleHeight = 54f;

        public const float PauseMenuCenterX = 640f;
        public const float PauseMenuTopY = 182f;
        public const float PauseMenuWidth = 300f;
        public const float PauseMenuItemHeight = 44f;
        public const float PauseMenuSpacing = 8f;
        public const float PauseMenuTitleHeight = 54f;

        public const float ResultsMenuCenterX = 640f;
        public const float ResultsMenuTopY = 420f;
        public const float ResultsMenuWidth = 360f;
        public const float ResultsMenuItemHeight = 42f;
        public const float ResultsMenuSpacing = 10f;
        public const float ResultsMenuTitleHeight = 0f;

        public static InfernalRect SettingsRow(int index)
        {
            return new InfernalRect(290f, 138f + index * 46f, 700f, 38f);
        }

        public static InfernalRect SettingsMinusButton(int index)
        {
            return new InfernalRect(844f, 143f + index * 46f, 42f, 28f);
        }

        public static InfernalRect SettingsPlusButton(int index)
        {
            return new InfernalRect(944f, 143f + index * 46f, 42f, 28f);
        }

        public static InfernalRect ControlsRow(int index)
        {
            int col = index % 2;
            int row = index / 2;
            return new InfernalRect(266f + col * 382f, 132f + row * 46f, 364f, 38f);
        }

        public static InfernalRect LevelCard(int index)
        {
            int col = index % 4;
            int row = index / 4;
            return new InfernalRect(160f + col * 248f, 166f + row * 214f, 216f, 140f);
        }

        public static InfernalRect ResultsRow(int index)
        {
            return new InfernalRect(640f - 180f, ResultsMenuTopY + index * 52f, 360f, 42f);
        }

        public static int HitTestSettingsRow(float x, float y)
        {
            for (int i = 0; i < GameSettings.OptionRowCount; i++) if (SettingsRow(i).Contains(x, y)) return i;
            return -1;
        }

        public static int HitTestControlsRow(float x, float y)
        {
            int count = System.Enum.GetValues(typeof(PlayerAction)).Length;
            for (int i = 0; i < count; i++) if (ControlsRow(i).Contains(x, y)) return i;
            return -1;
        }

        public static int HitTestLevelCard(float x, float y)
        {
            for (int i = 0; i < GameConfig.LevelCount; i++) if (LevelCard(i).Contains(x, y)) return i;
            return -1;
        }

        public static int HitTestResultsRow(float x, float y)
        {
            for (int i = 0; i < ResultsMenuItemCount; i++) if (ResultsRow(i).Contains(x, y)) return i;
            return -1;
        }
    }

    /// <summary>Simple logical menu model used by renderer and tests.</summary>
    public sealed class GameMenu
    {
        private readonly string[] _items;
        public GameMenu(params string[] items) { _items = items; SelectedIndex = 0; }
        public int Count => _items.Length;
        public string this[int index] => _items[index];
        public int SelectedIndex { get; private set; }
        public string SelectedItem => SelectedIndex >= 0 && SelectedIndex < Count ? _items[SelectedIndex] : string.Empty;
        public void Select(int index)
        {
            if (Count == 0) { SelectedIndex = -1; return; }
            int wrapped = index % Count;
            if (wrapped < 0) wrapped += Count;
            SelectedIndex = wrapped;
        }
        public void MoveSelection(int delta) => Select((SelectedIndex < 0 ? 0 : SelectedIndex) + delta);
    }
}
