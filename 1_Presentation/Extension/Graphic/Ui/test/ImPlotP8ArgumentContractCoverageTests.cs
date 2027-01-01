// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImPlotP8ArgumentContractCoverageTests.cs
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
    ///     Verifies the managed argument validation contract of the ImPlotP8 shaded and stairs wrappers.
    /// </summary>
    public class ImPlotP8ArgumentContractCoverageTests
    {
        /// <summary>
        ///     Verifies shaded and stairs wrappers reject null labels with a parameterized argument exception.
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
                        sbyte y1 = 0;
                        sbyte y2 = 0;
                        ImPlot.PlotShaded(null, ref x, ref y1, ref y2, 1, ImPlotShadedFlags.None, 0);
                        break;
                    }

                    case 1:
                    {
                        byte x = 0;
                        byte y1 = 0;
                        byte y2 = 0;
                        ImPlot.PlotShaded(null, ref x, ref y1, ref y2, 1);
                        break;
                    }

                    case 2:
                    {
                        short x = 0;
                        short y1 = 0;
                        short y2 = 0;
                        ImPlot.PlotShaded(null, ref x, ref y1, ref y2, 1, ImPlotShadedFlags.None);
                        break;
                    }

                    case 3:
                    {
                        ushort x = 0;
                        ushort y1 = 0;
                        ushort y2 = 0;
                        ImPlot.PlotShaded(null, ref x, ref y1, ref y2, 1, ImPlotShadedFlags.None, 0, 1);
                        break;
                    }

                    case 4:
                    {
                        int x = 0;
                        int y1 = 0;
                        int y2 = 0;
                        ImPlot.PlotShaded(null, ref x, ref y1, ref y2, 1);
                        break;
                    }

                    case 5:
                    {
                        uint x = 0;
                        uint y1 = 0;
                        uint y2 = 0;
                        ImPlot.PlotShaded(null, ref x, ref y1, ref y2, 1, ImPlotShadedFlags.None);
                        break;
                    }

                    case 6:
                        ImPlot.PlotShadedG(null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, ImPlotShadedFlags.None);
                        break;

                    default:
                        ImPlot.PlotStairs(null, new float[] { 1f }, 1, 1.0);
                        break;
                }
            });

            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }
    }
}
