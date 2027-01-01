// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImPlotP15ArgumentContractCoverageTests.cs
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
    ///     Verifies the managed argument validation contract of the ImPlotP15 bar wrappers.
    /// </summary>
    public class ImPlotP15ArgumentContractCoverageTests
    {
        /// <summary>
        ///     Verifies bar wrappers reject null labels with a parameterized argument exception.
        /// </summary>
        /// <param name="kind">The wrapper selector.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        public void ShouldReportArgumentExceptionWhenLabelIsNull(int kind)
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() =>
            {
                switch (kind)
                {
                    case 0:
                    {
                        float[] values = { 1f };
                        ImPlot.PlotBars(null, ref values, 1);
                        break;
                    }

                    case 1:
                        ImPlot.PlotBars(null, new double[] { 1.0 }, 1, 0.5);
                        break;
                    case 2:
                        ImPlot.PlotBars(null, new sbyte[] { 1 }, 1, 0.5, 0.0, ImPlotBarsFlags.None);
                        break;
                    case 3:
                        ImPlot.PlotBars(null, new byte[] { 1 }, 1);
                        break;
                    case 4:
                        ImPlot.PlotBars(null, new short[] { 1 }, 1, 0.5, 0.0);
                        break;
                    case 5:
                        ImPlot.PlotBars(null, new ushort[] { 1 }, 1, 0.5, 0.0, ImPlotBarsFlags.None, 0);
                        break;
                    case 6:
                        ImPlot.PlotBars(null, new int[] { 1 }, 1);
                        break;
                    default:
                        ImPlot.PlotBars(null, new uint[] { 1 }, 1, 0.5);
                        break;
                }
            });

            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }
    }
}
