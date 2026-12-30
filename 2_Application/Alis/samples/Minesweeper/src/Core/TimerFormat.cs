// --------------------------------------------------------------------------
//  File:TimerFormat.cs
//  Alis: MINESWEEPER EVOLUTION - clock formatting helper
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Globalization;

namespace Alis.Sample.Minesweeper
{
    /// <summary>
    /// The timer format class
    /// </summary>
    public static class TimerFormat
    {
        /// <summary>
        /// Formats the seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        public static string Format(double seconds)
        {
            if (double.IsNaN(seconds) || seconds < 0) seconds = 0;
            if (seconds < 20.0)
            {
                long tenths = (long)Math.Floor(seconds * 10.0);
                long minutes = tenths / 600;
                long secs = (tenths % 600) / 10;
                long dec = tenths % 10;
                return minutes.ToString("00", CultureInfo.InvariantCulture) + ":" + secs.ToString("00", CultureInfo.InvariantCulture) + "." + dec.ToString(CultureInfo.InvariantCulture);
            }
            long total = (long)Math.Floor(seconds);
            long m = total / 60, s = total % 60;
            return m.ToString("00", CultureInfo.InvariantCulture) + ":" + s.ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
