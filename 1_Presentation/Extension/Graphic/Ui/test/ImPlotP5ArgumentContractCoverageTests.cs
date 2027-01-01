// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImPlotP5ArgumentContractCoverageTests.cs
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
    ///     Verifies the managed argument validation contract of the ImPlotP5 error-bar and heatmap wrappers.
    /// </summary>
    public class ImPlotP5ArgumentContractCoverageTests
    {
        /// <summary>
        ///     Verifies error-bar and heatmap wrappers reject null labels with a parameterized argument exception.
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
                        sbyte x = 0;
                        sbyte y = 0;
                        sbyte neg = 0;
                        sbyte pos = 0;
                        ImPlot.PlotErrorBars(null, ref x, ref y, ref neg, ref pos, 1, ImPlotErrorBarsFlags.None);
                        break;
                    }

                    case 1:
                    {
                        byte x = 0;
                        byte y = 0;
                        byte neg = 0;
                        byte pos = 0;
                        ImPlot.PlotErrorBars(null, ref x, ref y, ref neg, ref pos, 1);
                        break;
                    }

                    case 2:
                    {
                        short x = 0;
                        short y = 0;
                        short neg = 0;
                        short pos = 0;
                        ImPlot.PlotErrorBars(null, ref x, ref y, ref neg, ref pos, 1, ImPlotErrorBarsFlags.None, 0);
                        break;
                    }

                    case 3:
                    {
                        ushort x = 0;
                        ushort y = 0;
                        ushort neg = 0;
                        ushort pos = 0;
                        ImPlot.PlotErrorBars(null, ref x, ref y, ref neg, ref pos, 1);
                        break;
                    }

                    case 4:
                    {
                        int x = 0;
                        int y = 0;
                        int neg = 0;
                        int pos = 0;
                        ImPlot.PlotErrorBars(null, ref x, ref y, ref neg, ref pos, 1, ImPlotErrorBarsFlags.None, 0, 1);
                        break;
                    }

                    case 5:
                    {
                        uint x = 0;
                        uint y = 0;
                        uint neg = 0;
                        uint pos = 0;
                        ImPlot.PlotErrorBars(null, ref x, ref y, ref neg, ref pos, 1, ImPlotErrorBarsFlags.None);
                        break;
                    }

                    case 6:
                    {
                        long x = 0;
                        long y = 0;
                        long neg = 0;
                        long pos = 0;
                        ImPlot.PlotErrorBars(null, ref x, ref y, ref neg, ref pos, 1);
                        break;
                    }

                    default:
                        ImPlot.PlotHeatmap(null, new float[] { 1f }, 1, 1);
                        break;
                }
            });

            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }
    }
}
