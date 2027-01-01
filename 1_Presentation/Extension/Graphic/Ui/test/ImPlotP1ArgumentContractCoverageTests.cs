// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImPlotP1ArgumentContractCoverageTests.cs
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
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Verifies the managed argument validation contract of the ImPlotP1 label-marshaling wrappers.
    /// </summary>
    public class ImPlotP1ArgumentContractCoverageTests
    {
        /// <summary>
        ///     Verifies string label wrappers reject null labels with a parameterized argument exception.
        /// </summary>
        /// <param name="kind">The wrapper selector.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public void ShouldReportArgumentExceptionWhenLabelIsNull(int kind)
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() =>
            {
                switch (kind)
                {
                    case 0:
                        _ = ImPlot.BeginPlot(null);
                        break;
                    case 1:
                        _ = ImPlot.BeginAlignedPlots(null);
                        break;
                    case 2:
                        _ = ImPlot.ColormapButton(null);
                        break;
                    case 3:
                        ImPlot.ColormapScale(null, 0.0, 1.0);
                        break;
                    case 4:
                        float t = 0f;
                        _ = ImPlot.ColormapSlider(null, ref t);
                        break;
                    default:
                        ImPlot.BustColorCache((string) null);
                        break;
                }
            });

            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }

        /// <summary>
        ///     Verifies AddColormap rejects a null colormap name before touching native state.
        /// </summary>
        [Fact]
        public void AddColormap_WithNullName_ReportsArgumentException()
        {
            Vector4F colors = default;

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => ImPlot.AddColormap(null, ref colors, 2));

            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }
    }
}
