using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Covers empty-menu state, selection wrapping, hit-test short-circuit branches and
    ///     rendering style/title branches of <see cref="UiMenu" />.
    /// </summary>
    public class UiMenuCoverageTests
    {
        /// <summary>
        ///     Verifies empty menus keep no selection and ignore movement and null items.
        /// </summary>
        [Fact]
        public void EmptyMenu_StateMovementAndNullInputs_AreSafe()
        {
            UiMenu menu = new UiMenu((IEnumerable<string>)null);

            Assert.Equal(-1, menu.SelectedIndex);
            Assert.Equal(string.Empty, menu.SelectedItem);
            Assert.Equal(0, menu.Count);
            Assert.Equal(72f + 16f, menu.GetPanelHeight(), 4);
            Assert.Equal(-1, menu.HitTest(0f, 0f, 0f, 0f));

            menu.Select(3);
            Assert.Equal(-1, menu.SelectedIndex);
            menu.MoveSelection(2);
            Assert.Equal(-1, menu.SelectedIndex);

            menu.AddItem(null);
            Assert.Equal(0, menu.Count);
            Assert.Equal(-1, menu.SelectedIndex);

            menu.AddItem("First");
            Assert.Equal(0, menu.SelectedIndex);
            Assert.Equal("First", menu.SelectedItem);
            menu.Clear();
            Assert.Equal(-1, menu.SelectedIndex);
            Assert.Empty(menu.Items);
        }

        /// <summary>
        ///     Verifies selection wraps in both directions and ignores null labels in constructors.
        /// </summary>
        [Fact]
        public void SelectionAndConstructor_HandleWrappingAndNullLabels()
        {
            UiMenu menu = new UiMenu(new[] { "A", null, "B", "C" });
            Assert.Equal(3, menu.Count);
            Assert.Equal("A", menu.SelectedItem);

            menu.Select(7);
            Assert.Equal(1, menu.SelectedIndex);
            Assert.Equal("B", menu.SelectedItem);

            menu.Select(-7);
            Assert.Equal(2, menu.SelectedIndex);
            Assert.Equal("C", menu.SelectedItem);
        }

        /// <summary>
        ///     Verifies hit testing rejects pointers outside each rectangle edge.
        /// </summary>
        [Fact]
        public void HitTest_PointersOutsideEachEdge_ReturnNoHit()
        {
            UiMenu menu = new UiMenu(new[] { "Only" });
            UiRect rect = UiMenu.GetItemRect(0, 100f, 20f, 200f, 40f, 10f, 50f);

            Assert.Equal(-1, menu.HitTest(rect.X - 1f, rect.Y + 1f, 100f, 20f, 200f, 40f, 10f, 50f));
            Assert.Equal(-1, menu.HitTest(rect.X + rect.Width + 1f, rect.Y + 1f, 100f, 20f, 200f, 40f, 10f, 50f));
            Assert.Equal(-1, menu.HitTest(rect.X + 1f, rect.Y - 1f, 100f, 20f, 200f, 40f, 10f, 50f));
            Assert.Equal(-1, menu.HitTest(rect.X + 1f, rect.Y + rect.Height + 1f, 100f, 20f, 200f, 40f, 10f, 50f));
            Assert.Equal(0, menu.HitTest(rect.X, rect.Y, 100f, 20f, 200f, 40f, 10f, 50f));
        }

        /// <summary>
        ///     Verifies draw handles null batches, empty menus without titles and custom styles.
        /// </summary>
        [Fact]
        public void Draw_NullBatchEmptyMenuAndCustomStyle_CoverBranches()
        {
            UiMenu menu = new UiMenu(new[] { "Selected", "Normal" });
            Assert.Null(Record.Exception(() => menu.Draw(null, 0f, 0f)));

            UiBatch emptyBatch = new UiBatch();
            new UiMenu().Draw(emptyBatch, 50f, 10f);
            Assert.NotEmpty(emptyBatch.Rects);
            Assert.Empty(emptyBatch.Texts);

            UiMenuStyle style = new UiMenuStyle(
                new Color(1, 1, 1, 255),
                new Color(2, 2, 2, 255),
                new Color(3, 3, 3, 255),
                new Color(4, 4, 4, 255),
                new Color(5, 5, 5, 255),
                new Color(6, 6, 6, 255),
                new Color(7, 7, 7, 255),
                new Color(8, 8, 8, 255),
                new Color(9, 9, 9, 255));
            UiBatch styled = new UiBatch();
            menu.Draw(styled, 100f, 20f, "Title", style);

            Assert.Contains(styled.Rects, rect => rect.Color.R == style.PanelFill.R &&
                                                  rect.Color.G == style.PanelFill.G &&
                                                  rect.Color.B == style.PanelFill.B);
            Assert.Contains(styled.Rects, rect => rect.Color.R == style.SelectedFill.R &&
                                                  rect.Color.G == style.SelectedFill.G &&
                                                  rect.Color.B == style.SelectedFill.B);
            Assert.Contains(styled.Rects, rect => rect.Color.R == style.ItemFill.R &&
                                                  rect.Color.G == style.ItemFill.G &&
                                                  rect.Color.B == style.ItemFill.B);
            Assert.Contains(styled.Texts, text => text.Text == "Title" && text.Color.R == style.TitleColor.R);
            Assert.Contains(styled.Texts, text => text.Text == "Selected" && text.Color.R == style.SelectedTextColor.R);
            Assert.Contains(styled.Texts, text => text.Text == "Normal" && text.Color.R == style.ItemTextColor.R);
        }
    }
}
