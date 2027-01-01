// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImPlotP18ArgumentContractCoverageTests.cs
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
    ///     Verifies the managed argument validation contract of the ImPlotP18 histogram and image wrappers.
    /// </summary>
    public class ImPlotP18ArgumentContractCoverageTests
    {
        /// <summary>
        ///     Verifies histogram and image wrappers reject null labels with a parameterized argument exception.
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
                        byte x = 0;
                        byte y = 0;
                        _ = ImPlot.PlotHistogram2D(null, ref x, ref y, 1, 1, 1, default(ImPlotRect));
                        break;
                    }

                    case 1:
                    {
                        sbyte x = 0;
                        sbyte y = 0;
                        _ = ImPlot.PlotHistogram2D(null, ref x, ref y, 1);
                        break;
                    }

                    case 2:
                    {
                        short x = 0;
                        short y = 0;
                        _ = ImPlot.PlotHistogram2D(null, ref x, ref y, 1, 1);
                        break;
                    }

                    case 3:
                    {
                        ushort x = 0;
                        ushort y = 0;
                        _ = ImPlot.PlotHistogram2D(null, ref x, ref y, 1, 1, 1, default(ImPlotRect), ImPlotHistogramFlags.None);
                        break;
                    }

                    case 4:
                    {
                        int x = 0;
                        int y = 0;
                        _ = ImPlot.PlotHistogram2D(null, ref x, ref y, 1);
                        break;
                    }

                    case 5:
                    {
                        uint x = 0;
                        uint y = 0;
                        _ = ImPlot.PlotHistogram2D(null, ref x, ref y, 1, 1, 1);
                        break;
                    }

                    case 6:
                    {
                        long x = 0;
                        long y = 0;
                        _ = ImPlot.PlotHistogram2D(null, ref x, ref y, 1, 1, 1, default(ImPlotRect));
                        break;
                    }

                    default:
                    {
                        ulong x = 0;
                        ulong y = 0;
                        _ = ImPlot.PlotHistogram2D(null, ref x, ref y, 1);
                        break;
                    }
                }
            });

            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }

        /// <summary>
        ///     Verifies the image wrapper rejects a null label before native dispatch.
        /// </summary>
        [Fact]
        public void PlotImage_WithNullLabel_ReportsArgumentException()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => ImPlot.PlotImage(null, IntPtr.Zero, default(ImPlotPoint), default(ImPlotPoint)));

            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }
    }
}
