// --------------------------------------------------------------------------
//  File: TimeManager.cs
//  Alis: METROPOLIS - CITY ARCHITECT - clock, calendar and speed control
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Tracks minute, hour, day, week, month and year with configurable simulation speed.</summary>
    public sealed class TimeManager
    {
        /// <summary>
        /// The total minutes
        /// </summary>
        private double _totalMinutes = 8.0 * 60.0;

        /// <summary>Gets or sets current simulation speed.</summary>
        public GameSpeed Speed { get; set; } = GameSpeed.Normal;

        /// <summary>Gets whether time is paused.</summary>
        public bool IsPaused => Speed == GameSpeed.Paused;

        /// <summary>Gets simulation speed multiplier.</summary>
        public float SpeedMultiplier => CityConfig.SpeedMultiplier(Speed);

        /// <summary>Gets total minutes elapsed since year 1 month 1 day 1 00:00.</summary>
        public double TotalMinutes => _totalMinutes;

        /// <summary>Gets current year (starting at 1).</summary>
        public int Year
        {
            get
            {
                int days = (int)Math.Floor(_totalMinutes / 1440.0);
                return days / 360 + 1;
            }
        }

        /// <summary>Gets current month (1..12).</summary>
        public int Month
        {
            get
            {
                int days = (int)Math.Floor(_totalMinutes / 1440.0);
                return (days / 30) % 12 + 1;
            }
        }

        /// <summary>Gets current week of the year (1..52).</summary>
        public int Week
        {
            get
            {
                int days = (int)Math.Floor(_totalMinutes / 1440.0);
                return (days % 360) / 7 + 1;
            }
        }

        /// <summary>Gets current day of the month (1..30).</summary>
        public int Day
        {
            get
            {
                int days = (int)Math.Floor(_totalMinutes / 1440.0);
                return days % 30 + 1;
            }
        }

        /// <summary>Gets current hour (0..23).</summary>
        public int Hour => (int)Math.Floor((_totalMinutes % 1440.0) / 60.0) % 24;

        /// <summary>Gets current minute (0..59).</summary>
        public int Minute => (int)Math.Floor(_totalMinutes % 60.0);

        /// <summary>Gets fractional hour for schedules and lighting.</summary>
        public float HourFloat => (float)((_totalMinutes % 1440.0) / 60.0);

        /// <summary>Gets total days elapsed since start (0-based).</summary>
        public int TotalDaysElapsed => (int)Math.Floor(_totalMinutes / 1440.0);

        /// <summary>Gets whether it is a weekday work schedule window.</summary>
        public bool IsWorkHours => Hour >= 7 && Hour < 18;

        /// <summary>Gets whether schools are in session.</summary>
        public bool IsSchoolHours => Hour >= 7 && Hour < 15;

        /// <summary>Gets whether shops are active.</summary>
        public bool IsCommercialHours => Hour >= 8 && Hour < 20;

        /// <summary>Gets whether night leisure activity applies.</summary>
        public bool IsNightActivity => Hour >= 20 || Hour < 6;

        /// <summary>Gets readable date/time label.</summary>
        public string FormattedTime => "Y" + Year + " M" + Month.ToString("00") + " D" + Day.ToString("00") + " " +
                                       Hour.ToString("00") + ":" + Minute.ToString("00");

        /// <summary>Gets short date label.</summary>
        public string DateString => "Y" + Year + " M" + Month.ToString("00") + " D" + Day.ToString("00") +
                                    " W" + Week.ToString("00");

        /// <summary>Gets 24-hour time string.</summary>
        public string TimeString => Hour.ToString("00") + ":" + Minute.ToString("00");

        /// <summary>Resets to the default Year 1 Month 1 Day 1 08:00 at Normal speed.</summary>
        public void Reset()
        {
            _totalMinutes = 8.0 * 60.0;
            Speed = GameSpeed.Normal;
        }

        /// <summary>Advances game minutes, rolling over calendar units automatically.</summary>
        public void AdvanceGameMinutes(float minutes)
        {
            if (float.IsNaN(minutes) || float.IsInfinity(minutes) || minutes <= 0f)
            {
                return;
            }

            _totalMinutes += minutes;
        }

        /// <summary>Restores total minutes from persistence.</summary>
        public void RestoreTotalMinutes(double totalMinutes)
        {
            if (double.IsNaN(totalMinutes) || double.IsInfinity(totalMinutes) || totalMinutes < 0)
            {
                _totalMinutes = 8.0 * 60.0;
                return;
            }

            _totalMinutes = totalMinutes;
        }

        /// <summary>Sets an explicit date and time for tests and save restores.</summary>
        public void SetDateTime(int year, int month, int day, int hour, int minute)
        {
            int safeYear = Math.Max(1, year);
            int safeMonth = CityConfig.ClampInt(month, 1, 12);
            int safeDay = CityConfig.ClampInt(day, 1, 30);
            int safeHour = CityConfig.ClampInt(hour, 0, 23);
            int safeMinute = CityConfig.ClampInt(minute, 0, 59);
            int days = (safeYear - 1) * 360 + (safeMonth - 1) * 30 + (safeDay - 1);
            _totalMinutes = days * 1440.0 + safeHour * 60.0 + safeMinute;
        }

        /// <summary>Sets speed directly.</summary>
        public void SetSpeed(GameSpeed speed)
        {
            Speed = speed;
        }

        /// <summary>Toggles between paused and previous non-paused speed.</summary>
        public void TogglePause()
        {
            if (Speed == GameSpeed.Paused)
            {
                Speed = GameSpeed.Normal;
            }
            else
            {
                Speed = GameSpeed.Paused;
            }
        }
    }
}
