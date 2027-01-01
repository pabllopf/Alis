// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImPlotP10ArgumentContractCoverageTests.cs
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
    ///     Verifies the managed argument validation contract of the ImPlotP10 scatter and shaded wrappers.
    /// </summary>
    public class ImPlotP10ArgumentContractCoverageTests
    {
        /// <summary>
        ///     Verifies scatter and shaded wrappers reject null labels with a parameterized argument exception.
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
                        short xs = 0;
                        short ys = 0;
                        ImPlot.PlotScatter(null, ref xs, ref ys, 1, ImPlotScatterFlags.None, 0, 0);
                        break;
                    }

                    case 1:
                    {
                        ushort xs = 0;
                        ushort ys = 0;
                        ImPlot.PlotScatter(null, ref xs, ref ys, 1, ImPlotScatterFlags.None, 0, 0);
                        break;
                    }

                    case 2:
                    {
                        int xs = 0;
                        int ys = 0;
                        ImPlot.PlotScatter(null, ref xs, ref ys, 1);
                        break;
                    }

                    case 3:
                    {
                        ulong xs = 0;
                        ulong ys = 0;
                        ImPlot.PlotScatter(null, ref xs, ref ys, 1, ImPlotScatterFlags.None);
                        break;
                    }

                    case 4:
                        ImPlot.PlotScatterG(null, IntPtr.Zero, IntPtr.Zero, 1);
                        break;

                    case 5:
                        ImPlot.PlotShaded(null, new float[] { 1f }, 1, 0.0, 1.0, 0.0, ImPlotShadedFlags.None, 0, 1);
                        break;

                    case 6:
                        ImPlot.PlotShaded(null, new double[] { 1.0 }, 1, 0.0, 1.0, 0.0, ImPlotShadedFlags.None, 0, 1);
                        break;

                    default:
                        ImPlot.PlotShaded(null, new byte[] { 1 }, 1, 0.0, 1.0, 0.0, ImPlotShadedFlags.None, 0, 1);
                        break;
                }
            });

            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }
    }
}
