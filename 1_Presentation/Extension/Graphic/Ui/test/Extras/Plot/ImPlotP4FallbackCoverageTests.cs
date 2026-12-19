// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImPlotP4FallbackCoverageTests.cs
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
using System.IO;
using System.Runtime.InteropServices;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every managed <see cref="ImPlot.PlotHeatmap" /> overload even on hosts whose
    ///     cimgui binary does not export the ImPlot symbols. When ImPlot is available the existing
    ///     execution tests run against an active context; otherwise the fallback asserts that each
    ///     wrapper reaches the native boundary and reports the missing export/library.
    /// </summary>
    public class ImPlotP4FallbackCoverageTests
    {
        /// <summary>
        ///     Tests that every PlotHeatmap wrapper executes or fails at the native boundary.
        /// </summary>
        [Fact]
        public void PlotHeatmap_AllOverloads_ExecuteOrReportMissingNative()
        {
            if (IsImPlotAvailable())
            {
                ImPlotP4ExecutionTests executionTests = new ImPlotP4ExecutionTests();
                executionTests.PlotHeatmap_Double_Overloads_Execute();
                executionTests.PlotHeatmap_SbyteAndByte_Overloads_Execute();
                executionTests.PlotHeatmap_ShortAndUshort_Overloads_Execute();
                executionTests.PlotHeatmap_Int_Overloads_Execute();
                return;
            }

            ImPlotPoint boundsMin = new ImPlotPoint { X = 0.0, Y = 0.0 };
            ImPlotPoint boundsMax = new ImPlotPoint { X = 1.0, Y = 1.0 };

            ExpectMissingNative(() => ImPlot.PlotHeatmap("d1", new[] { 1.0 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("d2", new[] { 1.0 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin, boundsMax));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("d3", new[] { 1.0 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin, boundsMax, ImPlotHeatmapFlags.None));

            ExpectMissingNative(() => ImPlot.PlotHeatmap("s8a", new sbyte[] { 1 }, 1, 1));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s8b", new sbyte[] { 1 }, 1, 1, 0.0));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s8c", new sbyte[] { 1 }, 1, 1, 0.0, 1.0));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s8d", new sbyte[] { 1 }, 1, 1, 0.0, 1.0, "%.1f"));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s8e", new sbyte[] { 1 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s8f", new sbyte[] { 1 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin, boundsMax));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s8g", new sbyte[] { 1 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin, boundsMax, ImPlotHeatmapFlags.None));

            ExpectMissingNative(() => ImPlot.PlotHeatmap("u8a", new byte[] { 1 }, 1, 1));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("u8b", new byte[] { 1 }, 1, 1, 0.0));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("u8c", new byte[] { 1 }, 1, 1, 0.0, 1.0));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("u8d", new byte[] { 1 }, 1, 1, 0.0, 1.0, "%.1f"));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("u8e", new byte[] { 1 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("u8f", new byte[] { 1 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin, boundsMax));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("u8g", new byte[] { 1 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin, boundsMax, ImPlotHeatmapFlags.None));

            ExpectMissingNative(() => ImPlot.PlotHeatmap("s16a", new short[] { 1 }, 1, 1));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s16b", new short[] { 1 }, 1, 1, 0.0));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s16c", new short[] { 1 }, 1, 1, 0.0, 1.0));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s16d", new short[] { 1 }, 1, 1, 0.0, 1.0, "%.1f"));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s16e", new short[] { 1 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s16f", new short[] { 1 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin, boundsMax));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s16g", new short[] { 1 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin, boundsMax, ImPlotHeatmapFlags.None));

            ExpectMissingNative(() => ImPlot.PlotHeatmap("u16a", new ushort[] { 1 }, 1, 1));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("u16b", new ushort[] { 1 }, 1, 1, 0.0));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("u16c", new ushort[] { 1 }, 1, 1, 0.0, 1.0));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("u16d", new ushort[] { 1 }, 1, 1, 0.0, 1.0, "%.1f"));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("u16e", new ushort[] { 1 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("u16f", new ushort[] { 1 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin, boundsMax));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("u16g", new ushort[] { 1 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin, boundsMax, ImPlotHeatmapFlags.None));

            ExpectMissingNative(() => ImPlot.PlotHeatmap("s32a", new[] { 1 }, 1, 1));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s32b", new[] { 1 }, 1, 1, 0.0));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s32c", new[] { 1 }, 1, 1, 0.0, 1.0));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s32d", new[] { 1 }, 1, 1, 0.0, 1.0, "%.1f"));
            ExpectMissingNative(() => ImPlot.PlotHeatmap("s32e", new[] { 1 }, 1, 1, 0.0, 1.0, "%.1f", boundsMin));
        }

        /// <summary>
        ///     Asserts that the action reached the native boundary and failed only because the
        ///     ImPlot export or the cimgui library is unavailable on this host.
        /// </summary>
        /// <param name="action">The wrapper invocation.</param>
        private static void ExpectMissingNative(Action action)
        {
            Exception exception = Record.Exception(action);
            Assert.NotNull(exception);
            Assert.True(exception is DllNotFoundException || exception is EntryPointNotFoundException,
                "Expected a missing native dependency but got " + exception);
        }

        /// <summary>
        ///     Probes the cimgui library for the ImPlot context export without using reflection.
        /// </summary>
        /// <returns>True when ImPlot exports are available.</returns>
        private static bool IsImPlotAvailable()
        {
            if (NativeLibrary.TryLoad("cimgui", out IntPtr handle) &&
                NativeLibrary.TryGetExport(handle, "ImPlot_CreateContext", out _))
            {
                return true;
            }

            string assemblyDir = Path.GetDirectoryName(typeof(ImPlotP4FallbackCoverageTests).Assembly.Location);
            if (assemblyDir == null)
            {
                return false;
            }

            string[] candidates =
            {
                Path.Combine(assemblyDir, "cimgui"),
                Path.Combine(assemblyDir, "libcimgui"),
                Path.Combine(assemblyDir, "cimgui.dylib"),
                Path.Combine(assemblyDir, "libcimgui.dylib")
            };

            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate) &&
                    NativeLibrary.TryLoad(candidate, out handle) &&
                    NativeLibrary.TryGetExport(handle, "ImPlot_CreateContext", out _))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
