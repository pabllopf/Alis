// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImPlotP12ParameterContractCoverageTests.cs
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
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Verifies the argument validation contract of the histogram wrappers in ImPlotP12.
    /// </summary>
    public class ImPlotP12ParameterContractCoverageTests
    {
        /// <summary>
        ///     Verifies a null histogram label reports a parameterized argument exception for each array kind.
        /// </summary>
        /// <param name="kind">The integer array kind selector.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void PlotHistogram_WithNullLabel_ReportsArgumentName(int kind)
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() =>
            {
                switch (kind)
                {
                    case 0:
                        _ = ImPlot.PlotHistogram(null, new byte[] { 1 }, 1, 1, 1.0, default(ImPlotRange));
                        break;
                    case 1:
                        _ = ImPlot.PlotHistogram(null, new short[] { 1 }, 1, 1, 1.0, default(ImPlotRange));
                        break;
                    case 2:
                        _ = ImPlot.PlotHistogram(null, new int[] { 1 }, 1, 1, 1.0, default(ImPlotRange));
                        break;
                    default:
                        _ = ImPlot.PlotHistogram(null, new long[] { 1 }, 1, 1, 1.0, default(ImPlotRange));
                        break;
                }
            });

            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }

        /// <summary>
        ///     Verifies a null two-dimensional histogram label reports a parameterized argument exception.
        /// </summary>
        [Fact]
        public void PlotHistogram2D_WithNullLabel_ReportsArgumentName()
        {
            double xs = 0;
            double ys = 0;

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => ImPlot.PlotHistogram2D(null, ref xs, ref ys, 1, 1, 1, default(ImPlotRect)));

            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }
    }
}
