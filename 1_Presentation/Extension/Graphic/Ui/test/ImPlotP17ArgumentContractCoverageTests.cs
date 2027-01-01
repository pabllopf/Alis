// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImPlotP17ArgumentContractCoverageTests.cs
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
    ///     Verifies the managed argument validation contract of the ImPlotP17 bars and digital wrappers.
    /// </summary>
    public class ImPlotP17ArgumentContractCoverageTests
    {
        /// <summary>
        ///     Verifies bars and digital wrappers reject null labels with a parameterized argument exception.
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
                        long x = 0;
                        long y = 0;
                        ImPlot.PlotBars(null, ref x, ref y, 1, 0.5, ImPlotBarsFlags.None, 0, 1);
                        break;
                    }

                    case 1:
                    {
                        ulong x = 0;
                        ulong y = 0;
                        ImPlot.PlotBars(null, ref x, ref y, 1, 0.5, ImPlotBarsFlags.None, 0);
                        break;
                    }

                    case 2:
                        ImPlot.PlotBarsG(null, IntPtr.Zero, IntPtr.Zero, 1, 0.5, ImPlotBarsFlags.None);
                        break;

                    case 3:
                    {
                        float x = 0;
                        float y = 0;
                        ImPlot.PlotDigital(null, ref x, ref y, 1);
                        break;
                    }

                    case 4:
                    {
                        double x = 0;
                        double y = 0;
                        ImPlot.PlotDigital(null, ref x, ref y, 1, ImPlotDigitalFlags.None, 0);
                        break;
                    }

                    case 5:
                    {
                        sbyte x = 0;
                        sbyte y = 0;
                        ImPlot.PlotDigital(null, ref x, ref y, 1, ImPlotDigitalFlags.None, 0, 1);
                        break;
                    }

                    case 6:
                    {
                        byte x = 0;
                        byte y = 0;
                        ImPlot.PlotDigital(null, ref x, ref y, 1, ImPlotDigitalFlags.None);
                        break;
                    }

                    default:
                    {
                        short x = 0;
                        short y = 0;
                        ImPlot.PlotDigital(null, ref x, ref y, 1, ImPlotDigitalFlags.None, 0, 1);
                        break;
                    }
                }
            });

            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }
    }
}
