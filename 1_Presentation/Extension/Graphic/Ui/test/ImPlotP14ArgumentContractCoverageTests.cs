// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImPlotP14ArgumentContractCoverageTests.cs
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
    ///     Verifies the managed argument validation contract of the ImPlotP14 stem-plot wrappers.
    /// </summary>
    public class ImPlotP14ArgumentContractCoverageTests
    {
        /// <summary>
        ///     Verifies stem plotting wrappers reject null labels with a parameterized argument exception.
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
                        ImPlot.PlotStems(null, new byte[] { 1 }, 1, 0.0, 1.0, 0.0, ImPlotStemsFlags.None, 0, 1);
                        break;
                    case 1:
                        ImPlot.PlotStems(null, new short[] { 1 }, 1);
                        break;
                    case 2:
                        ImPlot.PlotStems(null, new ushort[] { 1 }, 1, 0.0, 1.0, 0.0, ImPlotStemsFlags.None, 0, 1);
                        break;
                    case 3:
                        ImPlot.PlotStems(null, new int[] { 1 }, 1, 0.0, 1.0, 0.0, ImPlotStemsFlags.None, 0, 1);
                        break;
                    case 4:
                    {
                        long[] values = { 1 };
                        ImPlot.PlotStems(null, values, 1);
                        break;
                    }

                    case 5:
                    {
                        float x = 0;
                        float y = 0;
                        ImPlot.PlotStems(null, ref x, ref y, 1, 0.0);
                        break;
                    }

                    case 6:
                    {
                        double x = 0;
                        double y = 0;
                        ImPlot.PlotStems(null, ref x, ref y, 1, 0.0, ImPlotStemsFlags.None);
                        break;
                    }

                    default:
                    {
                        sbyte x = 0;
                        sbyte y = 0;
                        ImPlot.PlotStems(null, ref x, ref y, 1, 0.0, ImPlotStemsFlags.None, 0);
                        break;
                    }
                }
            });

            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }
    }
}
