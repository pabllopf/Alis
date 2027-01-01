using Alis.Core.Ecs.Components.Render;
using Alis.Core.Ecs.Systems.Scope;
using Xunit;

namespace Alis.Test.Core.Ecs.Components.Render
{
    /// <summary>
    ///     Covers upper-column and negative-row clamping boundaries in <see cref="Sprite.SetSheetFrame" />.
    /// </summary>
    public class SpriteSheetFrameClampBoundaryCoverageTests
    {
        /// <summary>
        ///     Verifies out-of-range columns and negative rows clamp to their nearest valid sheet cells.
        /// </summary>
        [Fact]
        public void SetSheetFrame_UpperColumnAndNegativeRow_ClampToEdges()
        {
            Sprite sprite = new Sprite(new Context(), "sheet.bmp", 0);

            sprite.SetSheetFrame(99, -4, 4, 2);

            Assert.Equal(0.75f, sprite.UvOffsetX, 4);
            Assert.Equal(0f, sprite.UvOffsetY, 4);
            Assert.Equal(0.25f, sprite.UvScaleX, 4);
            Assert.Equal(0.5f, sprite.UvScaleY, 4);
        }
    }
}
