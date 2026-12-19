// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImPlotP18NullLabelCoverageTests.cs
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
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     The im plot p 18 null label coverage tests class
    /// </summary>
    public class ImPlotP18NullLabelCoverageTests
    {
        /// <summary>
        ///     Tests that plot histogram 2d byte null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Byte_4_NullLabel_ThrowsArgumentNullException()
        {
            byte xs = 0;
            byte ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect()));
        }

        /// <summary>
        ///     Tests that plot histogram 2d byte null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Byte_5_NullLabel_ThrowsArgumentNullException()
        {
            byte xs = 0;
            byte ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect(), ImPlotHistogramFlags.None));
        }

        /// <summary>
        ///     Tests that plot histogram 2d short null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Short_0_NullLabel_ThrowsArgumentNullException()
        {
            short xs = 0;
            short ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0));
        }

        /// <summary>
        ///     Tests that plot histogram 2d short null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Short_1_NullLabel_ThrowsArgumentNullException()
        {
            short xs = 0;
            short ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1));
        }

        /// <summary>
        ///     Tests that plot histogram 2d short null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Short_2_NullLabel_ThrowsArgumentNullException()
        {
            short xs = 0;
            short ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1));
        }

        /// <summary>
        ///     Tests that plot histogram 2d short null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Short_3_NullLabel_ThrowsArgumentNullException()
        {
            short xs = 0;
            short ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect()));
        }

        /// <summary>
        ///     Tests that plot histogram 2d short null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Short_4_NullLabel_ThrowsArgumentNullException()
        {
            short xs = 0;
            short ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect(), ImPlotHistogramFlags.None));
        }

        /// <summary>
        ///     Tests that plot histogram 2d ushort null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_UShort_0_NullLabel_ThrowsArgumentNullException()
        {
            ushort xs = 0;
            ushort ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0));
        }

        /// <summary>
        ///     Tests that plot histogram 2d ushort null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_UShort_1_NullLabel_ThrowsArgumentNullException()
        {
            ushort xs = 0;
            ushort ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1));
        }

        /// <summary>
        ///     Tests that plot histogram 2d ushort null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_UShort_2_NullLabel_ThrowsArgumentNullException()
        {
            ushort xs = 0;
            ushort ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1));
        }

        /// <summary>
        ///     Tests that plot histogram 2d ushort null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_UShort_3_NullLabel_ThrowsArgumentNullException()
        {
            ushort xs = 0;
            ushort ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect()));
        }

        /// <summary>
        ///     Tests that plot histogram 2d ushort null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_UShort_4_NullLabel_ThrowsArgumentNullException()
        {
            ushort xs = 0;
            ushort ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect(), ImPlotHistogramFlags.None));
        }

        /// <summary>
        ///     Tests that plot histogram 2d int null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Int_0_NullLabel_ThrowsArgumentNullException()
        {
            int xs = 0;
            int ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0));
        }

        /// <summary>
        ///     Tests that plot histogram 2d int null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Int_1_NullLabel_ThrowsArgumentNullException()
        {
            int xs = 0;
            int ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1));
        }

        /// <summary>
        ///     Tests that plot histogram 2d int null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Int_2_NullLabel_ThrowsArgumentNullException()
        {
            int xs = 0;
            int ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1));
        }

        /// <summary>
        ///     Tests that plot histogram 2d int null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Int_3_NullLabel_ThrowsArgumentNullException()
        {
            int xs = 0;
            int ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect()));
        }

        /// <summary>
        ///     Tests that plot histogram 2d int null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Int_4_NullLabel_ThrowsArgumentNullException()
        {
            int xs = 0;
            int ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect(), ImPlotHistogramFlags.None));
        }

        /// <summary>
        ///     Tests that plot histogram 2d uint null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_UInt_0_NullLabel_ThrowsArgumentNullException()
        {
            uint xs = 0;
            uint ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0));
        }

        /// <summary>
        ///     Tests that plot histogram 2d uint null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_UInt_1_NullLabel_ThrowsArgumentNullException()
        {
            uint xs = 0;
            uint ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1));
        }

        /// <summary>
        ///     Tests that plot histogram 2d uint null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_UInt_2_NullLabel_ThrowsArgumentNullException()
        {
            uint xs = 0;
            uint ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1));
        }

        /// <summary>
        ///     Tests that plot histogram 2d uint null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_UInt_3_NullLabel_ThrowsArgumentNullException()
        {
            uint xs = 0;
            uint ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect()));
        }

        /// <summary>
        ///     Tests that plot histogram 2d uint null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_UInt_4_NullLabel_ThrowsArgumentNullException()
        {
            uint xs = 0;
            uint ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect(), ImPlotHistogramFlags.None));
        }

        /// <summary>
        ///     Tests that plot histogram 2d long null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Long_0_NullLabel_ThrowsArgumentNullException()
        {
            long xs = 0;
            long ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0));
        }

        /// <summary>
        ///     Tests that plot histogram 2d long null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Long_1_NullLabel_ThrowsArgumentNullException()
        {
            long xs = 0;
            long ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1));
        }

        /// <summary>
        ///     Tests that plot histogram 2d long null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Long_2_NullLabel_ThrowsArgumentNullException()
        {
            long xs = 0;
            long ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1));
        }

        /// <summary>
        ///     Tests that plot histogram 2d long null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Long_3_NullLabel_ThrowsArgumentNullException()
        {
            long xs = 0;
            long ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect()));
        }

        /// <summary>
        ///     Tests that plot histogram 2d long null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_Long_4_NullLabel_ThrowsArgumentNullException()
        {
            long xs = 0;
            long ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect(), ImPlotHistogramFlags.None));
        }

        /// <summary>
        ///     Tests that plot histogram 2d ulong null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_ULong_0_NullLabel_ThrowsArgumentNullException()
        {
            ulong xs = 0;
            ulong ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0));
        }

        /// <summary>
        ///     Tests that plot histogram 2d ulong null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_ULong_1_NullLabel_ThrowsArgumentNullException()
        {
            ulong xs = 0;
            ulong ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1));
        }

        /// <summary>
        ///     Tests that plot histogram 2d ulong null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_ULong_2_NullLabel_ThrowsArgumentNullException()
        {
            ulong xs = 0;
            ulong ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1));
        }

        /// <summary>
        ///     Tests that plot histogram 2d ulong null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_ULong_3_NullLabel_ThrowsArgumentNullException()
        {
            ulong xs = 0;
            ulong ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect()));
        }

        /// <summary>
        ///     Tests that plot histogram 2d ulong null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotHistogram2D_ULong_4_NullLabel_ThrowsArgumentNullException()
        {
            ulong xs = 0;
            ulong ys = 0;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram2D((string) null, ref xs, ref ys, 0, 1, 1, new ImPlotRect(), ImPlotHistogramFlags.None));
        }

        /// <summary>
        ///     Tests that plot image null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotImage_0_NullLabel_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotImage((string) null, IntPtr.Zero, new ImPlotPoint(), new ImPlotPoint()));
        }

        /// <summary>
        ///     Tests that plot image null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotImage_1_NullLabel_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotImage((string) null, IntPtr.Zero, new ImPlotPoint(), new ImPlotPoint(), new Vector2F(0, 0)));
        }

        /// <summary>
        ///     Tests that plot image null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotImage_2_NullLabel_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotImage((string) null, IntPtr.Zero, new ImPlotPoint(), new ImPlotPoint(), new Vector2F(0, 0), new Vector2F(1, 1)));
        }

        /// <summary>
        ///     Tests that plot image null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotImage_3_NullLabel_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotImage((string) null, IntPtr.Zero, new ImPlotPoint(), new ImPlotPoint(), new Vector2F(0, 0), new Vector2F(1, 1), new Vector4F(1, 1, 1, 1)));
        }

        /// <summary>
        ///     Tests that plot image null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotImage_4_NullLabel_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotImage((string) null, IntPtr.Zero, new ImPlotPoint(), new ImPlotPoint(), new Vector2F(0, 0), new Vector2F(1, 1), new Vector4F(1, 1, 1, 1), ImPlotImageFlags.None));
        }

        /// <summary>
        ///     Tests that plot inf lines float null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_Float_0_NullLabel_ThrowsArgumentNullException()
        {
            float[] values = { 1.0f };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length));
        }

        /// <summary>
        ///     Tests that plot inf lines float null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_Float_1_NullLabel_ThrowsArgumentNullException()
        {
            float[] values = { 1.0f };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length, ImPlotInfLinesFlags.None));
        }

        /// <summary>
        ///     Tests that plot inf lines float null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_Float_2_NullLabel_ThrowsArgumentNullException()
        {
            float[] values = { 1.0f };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length, ImPlotInfLinesFlags.None, 0));
        }

        /// <summary>
        ///     Tests that plot inf lines float null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_Float_3_NullLabel_ThrowsArgumentNullException()
        {
            float[] values = { 1.0f };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length, ImPlotInfLinesFlags.None, 0, sizeof(float)));
        }

        /// <summary>
        ///     Tests that plot inf lines double null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_Double_0_NullLabel_ThrowsArgumentNullException()
        {
            double[] values = { 1.0 };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length));
        }

        /// <summary>
        ///     Tests that plot inf lines double null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_Double_1_NullLabel_ThrowsArgumentNullException()
        {
            double[] values = { 1.0 };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length, ImPlotInfLinesFlags.None));
        }

        /// <summary>
        ///     Tests that plot inf lines double null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_Double_2_NullLabel_ThrowsArgumentNullException()
        {
            double[] values = { 1.0 };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length, ImPlotInfLinesFlags.None, 0));
        }

        /// <summary>
        ///     Tests that plot inf lines double null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_Double_3_NullLabel_ThrowsArgumentNullException()
        {
            double[] values = { 1.0 };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length, ImPlotInfLinesFlags.None, 0, sizeof(double)));
        }

        /// <summary>
        ///     Tests that plot inf lines sbyte null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_SByte_0_NullLabel_ThrowsArgumentNullException()
        {
            sbyte[] values = { 1 };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length));
        }

        /// <summary>
        ///     Tests that plot inf lines sbyte null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_SByte_1_NullLabel_ThrowsArgumentNullException()
        {
            sbyte[] values = { 1 };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length, ImPlotInfLinesFlags.None));
        }

        /// <summary>
        ///     Tests that plot inf lines sbyte null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_SByte_2_NullLabel_ThrowsArgumentNullException()
        {
            sbyte[] values = { 1 };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length, ImPlotInfLinesFlags.None, 0));
        }

        /// <summary>
        ///     Tests that plot inf lines sbyte null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_SByte_3_NullLabel_ThrowsArgumentNullException()
        {
            sbyte[] values = { 1 };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length, ImPlotInfLinesFlags.None, 0, sizeof(sbyte)));
        }

        /// <summary>
        ///     Tests that plot inf lines byte null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_Byte_0_NullLabel_ThrowsArgumentNullException()
        {
            byte[] values = { 1 };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length));
        }

        /// <summary>
        ///     Tests that plot inf lines byte null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_Byte_1_NullLabel_ThrowsArgumentNullException()
        {
            byte[] values = { 1 };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length, ImPlotInfLinesFlags.None));
        }

        /// <summary>
        ///     Tests that plot inf lines byte null label throws argument null exception
        /// </summary>
        [Fact]
        public void PlotInfLines_Byte_2_NullLabel_ThrowsArgumentNullException()
        {
            byte[] values = { 1 };
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotInfLines((string) null, values, values.Length, ImPlotInfLinesFlags.None, 0));
        }
    }
}
