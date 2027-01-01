using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Covers extreme wrapping and single-item movement boundaries in <see cref="UiMenu" />.
    /// </summary>
    public class UiMenuExtremeWrappingCoverageTests
    {
        /// <summary>
        ///     Verifies extreme integer selections wrap into range and single-item movement stays selected.
        /// </summary>
        [Fact]
        public void SelectAndMoveSelection_ExtremeDeltasAndSingleItem_StayInRange()
        {
            UiMenu menu = new UiMenu(new[] { "A", "B", "C" });

            menu.Select(int.MinValue);
            Assert.Equal(1, menu.SelectedIndex);

            menu.MoveSelection(int.MinValue);
            Assert.InRange(menu.SelectedIndex, 0, menu.Count - 1);

            UiMenu single = new UiMenu(new[] { "Only" });
            single.MoveSelection(-1);
            Assert.Equal(0, single.SelectedIndex);
            Assert.Equal("Only", single.SelectedItem);
        }
    }
}
