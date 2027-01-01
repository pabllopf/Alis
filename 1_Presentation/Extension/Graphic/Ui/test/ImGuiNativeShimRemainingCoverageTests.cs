// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImGuiNativeShimRemainingCoverageTests.cs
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
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     The im gui native shim remaining coverage tests class
    /// </summary>
    public class ImGuiNativeShimRemainingCoverageTests
    {
        /// <summary>
        ///     Tests that remaining ImGui wrappers execute through the test native shim.
        /// </summary>
        [Fact]
        public void RemainingWrappers_ExecuteThroughShim()
        {
            using IDisposable shimScope = ImGuiTestNativeShim.RedirectToShim();
            if (shimScope == null)
            {
                return;
            }

            Vector4F value = new Vector4F(1f, 2f, 3f, 4f);
            Assert.False(ImGui.SliderFloat4("slider4", ref value, 0f, 5f, "%.2f", ImGuiSliderFlags.None));

            ImGui.DockBuilderSetNodeFlags(1u, ImGuiDockNodeFlags.None);
            ImGui.EndDragDropSource();
            ImGui.EndDragDropTarget();
            ImGui.EndTabItem();
        }
    }
}
