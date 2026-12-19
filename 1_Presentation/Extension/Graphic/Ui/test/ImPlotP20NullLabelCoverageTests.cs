// --------------------------------------------------------------------------
//
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
//
//  --------------------------------------------------------------------------
//  File:ImPlotP20NullLabelCoverageTests.cs
//
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
//
//  Copyright (c) 2021 GNU General Public License v3.0
//
//  --------------------------------------------------------------------------
using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     The im plot p 20 null label coverage tests class
    /// </summary>
    public class ImPlotP20NullLabelCoverageTests
    {
        /// <summary>
        ///     Tests that plot heatmap int null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_int_0_NullLabel_ThrowsArgumentNullException()
        {
            int[] values = Array.Empty<int>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f", default(ImPlotPoint), default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap int flags null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_int_1_NullLabel_ThrowsArgumentNullException()
        {
            int[] values = Array.Empty<int>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f", default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None)));
        }

        /// <summary>
        ///     Tests that plot heatmap uint null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_uint_0_NullLabel_ThrowsArgumentNullException()
        {
            uint[] values = Array.Empty<uint>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot heatmap uint scale min null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_uint_1_NullLabel_ThrowsArgumentNullException()
        {
            uint[] values = Array.Empty<uint>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot heatmap uint scale min max null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_uint_2_NullLabel_ThrowsArgumentNullException()
        {
            uint[] values = Array.Empty<uint>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot heatmap uint label fmt null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_uint_3_NullLabel_ThrowsArgumentNullException()
        {
            uint[] values = Array.Empty<uint>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f")));
        }

        /// <summary>
        ///     Tests that plot heatmap uint bounds min null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_uint_4_NullLabel_ThrowsArgumentNullException()
        {
            uint[] values = Array.Empty<uint>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f", default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap uint bounds min max null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_uint_5_NullLabel_ThrowsArgumentNullException()
        {
            uint[] values = Array.Empty<uint>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f", default(ImPlotPoint), default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap uint flags null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_uint_6_NullLabel_ThrowsArgumentNullException()
        {
            uint[] values = Array.Empty<uint>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f", default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None)));
        }

        /// <summary>
        ///     Tests that plot heatmap long null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_long_0_NullLabel_ThrowsArgumentNullException()
        {
            long[] values = Array.Empty<long>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot heatmap long scale min null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_long_1_NullLabel_ThrowsArgumentNullException()
        {
            long[] values = Array.Empty<long>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot heatmap long scale min max null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_long_2_NullLabel_ThrowsArgumentNullException()
        {
            long[] values = Array.Empty<long>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot heatmap long label fmt null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_long_3_NullLabel_ThrowsArgumentNullException()
        {
            long[] values = Array.Empty<long>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f")));
        }

        /// <summary>
        ///     Tests that plot heatmap long bounds min null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_long_4_NullLabel_ThrowsArgumentNullException()
        {
            long[] values = Array.Empty<long>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f", default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap long bounds min max null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_long_5_NullLabel_ThrowsArgumentNullException()
        {
            long[] values = Array.Empty<long>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f", default(ImPlotPoint), default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap long flags null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_long_6_NullLabel_ThrowsArgumentNullException()
        {
            long[] values = Array.Empty<long>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f", default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None)));
        }

        /// <summary>
        ///     Tests that plot heatmap ulong null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_ulong_0_NullLabel_ThrowsArgumentNullException()
        {
            ulong[] values = Array.Empty<ulong>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot heatmap ulong scale min null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_ulong_1_NullLabel_ThrowsArgumentNullException()
        {
            ulong[] values = Array.Empty<ulong>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot heatmap ulong scale min max null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_ulong_2_NullLabel_ThrowsArgumentNullException()
        {
            ulong[] values = Array.Empty<ulong>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot heatmap ulong label fmt null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_ulong_3_NullLabel_ThrowsArgumentNullException()
        {
            ulong[] values = Array.Empty<ulong>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f")));
        }

        /// <summary>
        ///     Tests that plot heatmap ulong bounds min null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_ulong_4_NullLabel_ThrowsArgumentNullException()
        {
            ulong[] values = Array.Empty<ulong>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f", default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap ulong bounds min max null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_ulong_5_NullLabel_ThrowsArgumentNullException()
        {
            ulong[] values = Array.Empty<ulong>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f", default(ImPlotPoint), default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap ulong flags null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_ulong_6_NullLabel_ThrowsArgumentNullException()
        {
            ulong[] values = Array.Empty<ulong>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap((string)null, values, 0, 0, 0, 0, "%.1f", default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None)));
        }

        /// <summary>
        ///     Tests that plot heatmap int null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_int_0_NullLabelFmt_ThrowsArgumentNullException()
        {
            int[] values = Array.Empty<int>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null, default(ImPlotPoint), default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap int flags null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_int_1_NullLabelFmt_ThrowsArgumentNullException()
        {
            int[] values = Array.Empty<int>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null, default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None)));
        }

        /// <summary>
        ///     Tests that plot heatmap uint label fmt null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_uint_3_NullLabelFmt_ThrowsArgumentNullException()
        {
            uint[] values = Array.Empty<uint>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null)));
        }

        /// <summary>
        ///     Tests that plot heatmap uint bounds min null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_uint_4_NullLabelFmt_ThrowsArgumentNullException()
        {
            uint[] values = Array.Empty<uint>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null, default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap uint bounds min max null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_uint_5_NullLabelFmt_ThrowsArgumentNullException()
        {
            uint[] values = Array.Empty<uint>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null, default(ImPlotPoint), default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap uint flags null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_uint_6_NullLabelFmt_ThrowsArgumentNullException()
        {
            uint[] values = Array.Empty<uint>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null, default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None)));
        }

        /// <summary>
        ///     Tests that plot heatmap long label fmt null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_long_3_NullLabelFmt_ThrowsArgumentNullException()
        {
            long[] values = Array.Empty<long>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null)));
        }

        /// <summary>
        ///     Tests that plot heatmap long bounds min null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_long_4_NullLabelFmt_ThrowsArgumentNullException()
        {
            long[] values = Array.Empty<long>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null, default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap long bounds min max null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_long_5_NullLabelFmt_ThrowsArgumentNullException()
        {
            long[] values = Array.Empty<long>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null, default(ImPlotPoint), default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap long flags null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_long_6_NullLabelFmt_ThrowsArgumentNullException()
        {
            long[] values = Array.Empty<long>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null, default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None)));
        }

        /// <summary>
        ///     Tests that plot heatmap ulong label fmt null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_ulong_3_NullLabelFmt_ThrowsArgumentNullException()
        {
            ulong[] values = Array.Empty<ulong>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null)));
        }

        /// <summary>
        ///     Tests that plot heatmap ulong bounds min null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_ulong_4_NullLabelFmt_ThrowsArgumentNullException()
        {
            ulong[] values = Array.Empty<ulong>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null, default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap ulong bounds min max null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_ulong_5_NullLabelFmt_ThrowsArgumentNullException()
        {
            ulong[] values = Array.Empty<ulong>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null, default(ImPlotPoint), default(ImPlotPoint))));
        }

        /// <summary>
        ///     Tests that plot heatmap ulong flags null label fmt throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHeatmap_ulong_6_NullLabelFmt_ThrowsArgumentNullException()
        {
            ulong[] values = Array.Empty<ulong>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHeatmap("heatmap", values, 0, 0, 0, 0, null, default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None)));
        }

        /// <summary>
        ///     Tests that plot histogram float null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_float_0_NullLabel_ThrowsArgumentNullException()
        {
            float[] values = Array.Empty<float>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0)));
        }

        /// <summary>
        ///     Tests that plot histogram float bins null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_float_1_NullLabel_ThrowsArgumentNullException()
        {
            float[] values = Array.Empty<float>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot histogram float bar scale null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_float_2_NullLabel_ThrowsArgumentNullException()
        {
            float[] values = Array.Empty<float>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot histogram float range null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_float_3_NullLabel_ThrowsArgumentNullException()
        {
            float[] values = Array.Empty<float>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0, 0, default(ImPlotRange))));
        }

        /// <summary>
        ///     Tests that plot histogram float flags null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_float_4_NullLabel_ThrowsArgumentNullException()
        {
            float[] values = Array.Empty<float>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0, 0, default(ImPlotRange), ImPlotHistogramFlags.None)));
        }

        /// <summary>
        ///     Tests that plot histogram double null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_double_0_NullLabel_ThrowsArgumentNullException()
        {
            double[] values = Array.Empty<double>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0)));
        }

        /// <summary>
        ///     Tests that plot histogram double bins null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_double_1_NullLabel_ThrowsArgumentNullException()
        {
            double[] values = Array.Empty<double>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot histogram double bar scale null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_double_2_NullLabel_ThrowsArgumentNullException()
        {
            double[] values = Array.Empty<double>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot histogram double range null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_double_3_NullLabel_ThrowsArgumentNullException()
        {
            double[] values = Array.Empty<double>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0, 0, default(ImPlotRange))));
        }

        /// <summary>
        ///     Tests that plot histogram double flags null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_double_4_NullLabel_ThrowsArgumentNullException()
        {
            double[] values = Array.Empty<double>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0, 0, default(ImPlotRange), ImPlotHistogramFlags.None)));
        }

        /// <summary>
        ///     Tests that plot histogram sbyte null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_sbyte_0_NullLabel_ThrowsArgumentNullException()
        {
            sbyte[] values = Array.Empty<sbyte>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0)));
        }

        /// <summary>
        ///     Tests that plot histogram sbyte bins null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_sbyte_1_NullLabel_ThrowsArgumentNullException()
        {
            sbyte[] values = Array.Empty<sbyte>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot histogram sbyte bar scale null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_sbyte_2_NullLabel_ThrowsArgumentNullException()
        {
            sbyte[] values = Array.Empty<sbyte>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot histogram sbyte range null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_sbyte_3_NullLabel_ThrowsArgumentNullException()
        {
            sbyte[] values = Array.Empty<sbyte>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0, 0, default(ImPlotRange))));
        }

        /// <summary>
        ///     Tests that plot histogram sbyte flags null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_sbyte_4_NullLabel_ThrowsArgumentNullException()
        {
            sbyte[] values = Array.Empty<sbyte>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0, 0, default(ImPlotRange), ImPlotHistogramFlags.None)));
        }

        /// <summary>
        ///     Tests that plot histogram byte null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_byte_0_NullLabel_ThrowsArgumentNullException()
        {
            byte[] values = Array.Empty<byte>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0)));
        }

        /// <summary>
        ///     Tests that plot histogram byte bins null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_byte_1_NullLabel_ThrowsArgumentNullException()
        {
            byte[] values = Array.Empty<byte>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0)));
        }

        /// <summary>
        ///     Tests that plot histogram byte bar scale null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram_byte_2_NullLabel_ThrowsArgumentNullException()
        {
            byte[] values = Array.Empty<byte>();
            Assert.Throws<ArgumentNullException>((Action)(() => ImPlot.PlotHistogram((string)null, values, 0, 0, 0)));
        }
    }
}
