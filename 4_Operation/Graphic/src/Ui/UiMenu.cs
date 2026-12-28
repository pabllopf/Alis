// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:UiMenu.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;

namespace Alis.Core.Graphic.Ui
{
    /// <summary>
    ///     Visual style used by <see cref="UiMenu" /> when rendered through <see cref="UiBatch" />.
    /// </summary>
    public readonly struct UiMenuStyle
    {
        /// <summary>Initializes a menu style with explicit colors.</summary>
        /// <param name="panelFill">Panel fill color.</param>
        /// <param name="panelBorder">Panel border color.</param>
        /// <param name="itemFill">Unselected item fill color.</param>
        /// <param name="itemBorder">Unselected item border color.</param>
        /// <param name="selectedFill">Selected item fill color.</param>
        /// <param name="selectedBorder">Selected item border color.</param>
        /// <param name="titleColor">Title text color.</param>
        /// <param name="itemTextColor">Unselected item text color.</param>
        /// <param name="selectedTextColor">Selected item text color.</param>
        public UiMenuStyle(Color panelFill, Color panelBorder, Color itemFill, Color itemBorder,
            Color selectedFill, Color selectedBorder, Color titleColor, Color itemTextColor, Color selectedTextColor)
        {
            PanelFill = panelFill;
            PanelBorder = panelBorder;
            ItemFill = itemFill;
            ItemBorder = itemBorder;
            SelectedFill = selectedFill;
            SelectedBorder = selectedBorder;
            TitleColor = titleColor;
            ItemTextColor = itemTextColor;
            SelectedTextColor = selectedTextColor;
        }

        /// <summary>Gets the panel fill color.</summary>
        public Color PanelFill { get; }

        /// <summary>Gets the panel border color.</summary>
        public Color PanelBorder { get; }

        /// <summary>Gets the unselected item fill color.</summary>
        public Color ItemFill { get; }

        /// <summary>Gets the unselected item border color.</summary>
        public Color ItemBorder { get; }

        /// <summary>Gets the selected item fill color.</summary>
        public Color SelectedFill { get; }

        /// <summary>Gets the selected item border color.</summary>
        public Color SelectedBorder { get; }

        /// <summary>Gets the title text color.</summary>
        public Color TitleColor { get; }

        /// <summary>Gets the unselected item text color.</summary>
        public Color ItemTextColor { get; }

        /// <summary>Gets the selected item text color.</summary>
        public Color SelectedTextColor { get; }

        /// <summary>Gets the default dark blue and gold menu style.</summary>
        public static UiMenuStyle Default => new UiMenuStyle(
            new Color(18, 22, 34, 235),
            new Color(86, 116, 168, 255),
            new Color(34, 42, 66, 230),
            new Color(70, 86, 122, 255),
            new Color(54, 96, 162, 255),
            new Color(244, 202, 94, 255),
            new Color(246, 224, 148, 255),
            new Color(232, 236, 244, 255),
            new Color(255, 255, 255, 255));
    }

    /// <summary>
    ///     Reusable immediate-mode vertical menu model. It owns selection and hit-testing logic
    ///     and draws a consistent panel through <see cref="UiBatch" /> so games share one menu UX.
    /// </summary>
    public sealed class UiMenu
    {
        /// <summary>Default menu panel width in logical pixels.</summary>
        public const float DefaultWidth = 420f;

        /// <summary>Default item height in logical pixels.</summary>
        public const float DefaultItemHeight = 48f;

        /// <summary>Default vertical gap between items in logical pixels.</summary>
        public const float DefaultSpacing = 10f;

        /// <summary>Default title area height in logical pixels.</summary>
        public const float DefaultTitleHeight = 72f;

        /// <summary>Default panel padding in logical pixels.</summary>
        public const float DefaultPadding = 16f;

        /// <summary>Scale applied to centered item labels.</summary>
        public const float ItemTextScale = 1.5f;

        /// <summary>Scale applied to the menu title.</summary>
        public const float TitleTextScale = 2f;

        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _items = new List<string>();

        /// <summary>Initializes an empty menu.</summary>
        public UiMenu()
        {
        }

        /// <summary>Initializes a menu with the supplied item labels.</summary>
        /// <param name="items">Item labels.</param>
        public UiMenu(IEnumerable<string> items)
        {
            if (items == null)
            {
                return;
            }

            foreach (string item in items)
            {
                AddItem(item);
            }
        }

        /// <summary>Gets the menu item labels.</summary>
        public IReadOnlyList<string> Items => _items;

        /// <summary>Gets the selected item index, or -1 when the menu is empty.</summary>
        public int SelectedIndex { get; private set; } = -1;

        /// <summary>Gets the selected label, or an empty string when the menu is empty.</summary>
        public string SelectedItem => SelectedIndex >= 0 && SelectedIndex < _items.Count ? _items[SelectedIndex] : string.Empty;

        /// <summary>Gets the number of menu items.</summary>
        public int Count => _items.Count;

        /// <summary>Adds an item label to the menu.</summary>
        /// <param name="label">Item label.</param>
        public void AddItem(string label)
        {
            if (label == null)
            {
                return;
            }

            _items.Add(label);
            if (SelectedIndex < 0)
            {
                SelectedIndex = 0;
            }
        }

        /// <summary>Removes every item and resets selection.</summary>
        public void Clear()
        {
            _items.Clear();
            SelectedIndex = -1;
        }

        /// <summary>Selects an item index with wrapping.</summary>
        /// <param name="index">Zero-based target index.</param>
        public void Select(int index)
        {
            if (_items.Count == 0)
            {
                SelectedIndex = -1;
                return;
            }

            int wrapped = index % _items.Count;
            if (wrapped < 0)
            {
                wrapped += _items.Count;
            }

            SelectedIndex = wrapped;
        }

        /// <summary>Moves the selection by the specified delta with wrapping.</summary>
        /// <param name="delta">Positive to move down, negative to move up.</param>
        public void MoveSelection(int delta)
        {
            if (_items.Count == 0)
            {
                SelectedIndex = -1;
                return;
            }

            int start = SelectedIndex < 0 ? 0 : SelectedIndex;
            Select(start + delta);
        }

        /// <summary>Returns the rectangle of one menu item in logical coordinates.</summary>
        /// <param name="index">Item index.</param>
        /// <param name="centerX">Menu center X coordinate.</param>
        /// <param name="topY">Menu top Y coordinate.</param>
        /// <param name="width">Menu panel width.</param>
        /// <param name="itemHeight">Item height.</param>
        /// <param name="spacing">Gap between items.</param>
        /// <param name="titleHeight">Title area height.</param>
        /// <returns>The item rectangle.</returns>
        public static UiRect GetItemRect(int index, float centerX, float topY, float width = DefaultWidth,
            float itemHeight = DefaultItemHeight, float spacing = DefaultSpacing, float titleHeight = DefaultTitleHeight)
        {
            float itemWidth = width - DefaultPadding * 2f;
            float x = centerX - itemWidth * 0.5f;
            float y = topY + titleHeight + index * (itemHeight + spacing);
            return new UiRect(x, y, itemWidth, itemHeight, new Color(0, 0, 0, 0));
        }

        /// <summary>Returns the total panel height for the current item count.</summary>
        /// <param name="itemHeight">Item height.</param>
        /// <param name="spacing">Gap between items.</param>
        /// <param name="titleHeight">Title area height.</param>
        /// <returns>The panel height in logical pixels.</returns>
        public float GetPanelHeight(float itemHeight = DefaultItemHeight, float spacing = DefaultSpacing, float titleHeight = DefaultTitleHeight)
        {
            float itemsHeight = _items.Count == 0 ? 0f : _items.Count * itemHeight + (_items.Count - 1) * spacing;
            return titleHeight + itemsHeight + DefaultPadding;
        }

        /// <summary>Finds the item under a logical pointer coordinate.</summary>
        /// <param name="pointerX">Logical pointer X coordinate.</param>
        /// <param name="pointerY">Logical pointer Y coordinate.</param>
        /// <param name="centerX">Menu center X coordinate.</param>
        /// <param name="topY">Menu top Y coordinate.</param>
        /// <param name="width">Menu panel width.</param>
        /// <param name="itemHeight">Item height.</param>
        /// <param name="spacing">Gap between items.</param>
        /// <param name="titleHeight">Title area height.</param>
        /// <returns>The hit item index, or -1 when no item contains the pointer.</returns>
        public int HitTest(float pointerX, float pointerY, float centerX, float topY, float width = DefaultWidth,
            float itemHeight = DefaultItemHeight, float spacing = DefaultSpacing, float titleHeight = DefaultTitleHeight)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                UiRect rect = GetItemRect(i, centerX, topY, width, itemHeight, spacing, titleHeight);
                if (pointerX >= rect.X && pointerX <= rect.X + rect.Width &&
                    pointerY >= rect.Y && pointerY <= rect.Y + rect.Height)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Draws the menu panel and items into the immediate-mode UI batch.</summary>
        /// <param name="batch">Target UI batch.</param>
        /// <param name="centerX">Menu center X coordinate in logical pixels.</param>
        /// <param name="topY">Menu top Y coordinate in logical pixels.</param>
        /// <param name="title">Optional menu title.</param>
        /// <param name="style">Optional visual style; defaults to <see cref="UiMenuStyle.Default" />.</param>
        /// <param name="width">Menu panel width.</param>
        /// <param name="itemHeight">Item height.</param>
        /// <param name="spacing">Gap between items.</param>
        /// <param name="titleHeight">Title area height.</param>
        public void Draw(UiBatch batch, float centerX, float topY, string title = null, UiMenuStyle? style = null,
            float width = DefaultWidth, float itemHeight = DefaultItemHeight, float spacing = DefaultSpacing,
            float titleHeight = DefaultTitleHeight)
        {
            if (batch == null)
            {
                return;
            }

            UiMenuStyle palette = style ?? UiMenuStyle.Default;
            float panelX = centerX - width * 0.5f;
            float panelHeight = GetPanelHeight(itemHeight, spacing, titleHeight);
            batch.Panel(panelX, topY, width, panelHeight, palette.PanelFill, palette.PanelBorder, 2f);
            if (!string.IsNullOrEmpty(title))
            {
                batch.Text(title, centerX, topY + (titleHeight - BitmapFont.LineHeight * TitleTextScale) * 0.5f + 2f,
                    palette.TitleColor, TitleTextScale, UiTextAlign.Center);
            }

            for (int i = 0; i < _items.Count; i++)
            {
                UiRect rect = GetItemRect(i, centerX, topY, width, itemHeight, spacing, titleHeight);
                bool selected = i == SelectedIndex;
                batch.Panel(rect.X, rect.Y, rect.Width, rect.Height,
                    selected ? palette.SelectedFill : palette.ItemFill,
                    selected ? palette.SelectedBorder : palette.ItemBorder, selected ? 2f : 1f);
                batch.Text(_items[i], centerX, rect.Y + (itemHeight - BitmapFont.LineHeight * ItemTextScale) * 0.5f,
                    selected ? palette.SelectedTextColor : palette.ItemTextColor, ItemTextScale, UiTextAlign.Center);
            }
        }
    }
}
