// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImPlotP11PieChartLabelFmtCoverageTests.cs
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
    ///     Verifies PlotPieChart completes label encoding and rejects a null label format for every value type.
    /// </summary>
    public class ImPlotP11PieChartLabelFmtCoverageTests
    {
        /// <summary>
        ///     Verifies the label-format overloads reject a null format after encoding the label array.
        /// </summary>
        /// <param name="kind">The value array type selector.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void ShouldRejectNullLabelFormatAfterEncodingLabels(int kind)
        {
            string[] labels = { "A" };

            switch (kind)
            {
                case 0:
                {
                    ushort[] values = { 1 };
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null));
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null, 90));
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null, 90, ImPlotPieChartFlags.None));
                    break;
                }

                case 1:
                {
                    int[] values = { 1 };
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null));
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null, 90));
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null, 90, ImPlotPieChartFlags.None));
                    break;
                }

                case 2:
                {
                    uint[] values = { 1 };
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null));
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null, 90));
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null, 90, ImPlotPieChartFlags.None));
                    break;
                }

                case 3:
                {
                    long[] values = { 1 };
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null));
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null, 90));
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null, 90, ImPlotPieChartFlags.None));
                    break;
                }

                default:
                {
                    ulong[] values = { 1 };
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null));
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null, 90));
                    AssertNullFormat(() => ImPlot.PlotPieChart(labels, values, 1, 0, 0, 1, null, 90, ImPlotPieChartFlags.None));
                    break;
                }
            }
        }

        /// <summary>
        ///     Asserts the null label format surfaces a parameterized argument exception.
        /// </summary>
        /// <param name="action">The wrapper invocation.</param>
        private static void AssertNullFormat(Action action)
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(action);
            Assert.False(string.IsNullOrEmpty(exception.ParamName));
        }
    }
}
