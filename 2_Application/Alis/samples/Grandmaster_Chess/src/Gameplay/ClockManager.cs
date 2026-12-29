// --------------------------------------------------------------------------
//  File:ClockManager.cs
//  Alis: GRANDMASTER CHESS - independent chess clocks driven by real elapsed time
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Globalization;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>Independent white/black clocks. Advancement uses real elapsed seconds, not frames.</summary>
    public sealed class ClockManager
    {
        public bool Enabled;
        public int InitialMilliseconds;
        public int IncrementMilliseconds;
        public double WhiteMilliseconds;
        public double BlackMilliseconds;

        public ClockManager() { }

        public ClockManager(TimeControl control)
        {
            Configure(control);
        }

        public void Configure(TimeControl control)
        {
            if (control == null || control.Kind == TimeControlKind.NoClock || control.InitialSeconds <= 0)
            {
                Enabled = false;
                InitialMilliseconds = 0;
                IncrementMilliseconds = 0;
                WhiteMilliseconds = 0;
                BlackMilliseconds = 0;
                return;
            }
            Enabled = true;
            InitialMilliseconds = control.InitialSeconds * 1000;
            IncrementMilliseconds = Math.Max(0, control.IncrementSeconds) * 1000;
            WhiteMilliseconds = InitialMilliseconds;
            BlackMilliseconds = InitialMilliseconds;
        }

        public void Reset()
        {
            WhiteMilliseconds = InitialMilliseconds;
            BlackMilliseconds = InitialMilliseconds;
        }

        /// <summary>Subtracts deltaSeconds from the side to move; returns the color that flagged or None.</summary>
        public PieceColor Tick(double deltaSeconds, PieceColor sideToMove)
        {
            if (!Enabled || deltaSeconds <= 0.0) return PieceColor.None;
            double ms = deltaSeconds * 1000.0;
            if (sideToMove == PieceColor.White)
            {
                WhiteMilliseconds = Math.Max(0.0, WhiteMilliseconds - ms);
                if (WhiteMilliseconds <= 0.0) return PieceColor.White;
            }
            else if (sideToMove == PieceColor.Black)
            {
                BlackMilliseconds = Math.Max(0.0, BlackMilliseconds - ms);
                if (BlackMilliseconds <= 0.0) return PieceColor.Black;
            }
            return PieceColor.None;
        }

        /// <summary>Adds Fischer increment to the player who just completed a move.</summary>
        public void AddIncrement(PieceColor mover)
        {
            if (!Enabled || mover == PieceColor.None) return;
            if (mover == PieceColor.White) WhiteMilliseconds += IncrementMilliseconds;
            else BlackMilliseconds += IncrementMilliseconds;
        }

        public double Remaining(PieceColor color) => color == PieceColor.White ? WhiteMilliseconds : BlackMilliseconds;

        public void SetRemaining(PieceColor color, double milliseconds)
        {
            double clamped = Math.Max(0.0, Math.Min(24.0 * 3600.0 * 1000.0, milliseconds));
            if (color == PieceColor.White) WhiteMilliseconds = clamped; else BlackMilliseconds = clamped;
        }

        public static string Format(double milliseconds)
        {
            if (double.IsNaN(milliseconds) || milliseconds < 0) milliseconds = 0;
            long totalSeconds = (long)Math.Floor(milliseconds / 1000.0);
            long minutes = totalSeconds / 60;
            long seconds = totalSeconds % 60;
            if (milliseconds < 20000.0)
            {
                long tenths = (long)Math.Floor((milliseconds % 1000.0) / 100.0);
                return minutes.ToString("00", CultureInfo.InvariantCulture) + ":" + seconds.ToString("00", CultureInfo.InvariantCulture) + "." + tenths;
            }
            return minutes.ToString("00", CultureInfo.InvariantCulture) + ":" + seconds.ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
