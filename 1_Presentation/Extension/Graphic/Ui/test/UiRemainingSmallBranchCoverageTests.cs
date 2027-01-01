using System;
using System.Reflection;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Covers remaining style indexer and UTF-8 pointer conversion branches.
    /// </summary>
    public class UiRemainingSmallBranchCoverageTests
    {
        /// <summary>
        ///     Verifies every valid style color index maps to its matching color property for
        ///     both reads and writes.
        /// </summary>
        [Fact]
        public void ImGuiStyle_Indexer_AllValidIndices_RoundTripColors()
        {
            ImGuiStyle style = new ImGuiStyle();

            for (int index = 0; index < 55; index++)
            {
                Vector4F value = new Vector4F(index, index + 1, index + 2, index + 3);
                style[index] = value;
                Assert.Equal(value, style[index]);
            }
        }

        /// <summary>
        ///     Verifies the UTF-8 pointer helper returns an empty string for a null pointer.
        /// </summary>
        [Fact]
        public void ImGui_PtrToStringUtf8_WithNullPointer_ReturnsEmpty()
        {
            MethodInfo method = typeof(ImGui).GetMethod("PtrToStringUtf8",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(method);

            string result = (string) method.Invoke(null, new object[] { IntPtr.Zero });

            Assert.Equal(string.Empty, result);
        }
    }
}
