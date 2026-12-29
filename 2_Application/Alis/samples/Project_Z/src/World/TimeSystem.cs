// --------------------------------------------------------------------------
//  File:TimeSystem.cs
//  Alis: PROJECT Z - calendar, clock, seasons, day/night phase and ambient light
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.ProjectZ
{
    public static class TimeSystem
    {
        public const int DaysPerSeason = 28;
        public const int MonthsPerYear = 12;
        public const int DaysPerMonth = 30;

        public static int Day(WorldState w) => (int)Math.Floor(w.Time.TotalHours / 24.0) + 1;
        public static int Hour(WorldState w)
        {
            double h = w.Time.TotalHours % 24.0;
            if (h < 0) h += 24.0;
            return (int)Math.Floor(h);
        }
        public static int Minute(WorldState w)
        {
            double h = w.Time.TotalHours % 1.0;
            if (h < 0) h += 1.0;
            return (int)Math.Floor(h * 60.0);
        }
        public static int Week(WorldState w) => (Day(w) - 1) / 7 + 1;
        public static int Month(WorldState w) => ((Day(w) - 1) / DaysPerMonth) % MonthsPerYear + 1;
        public static int Year(WorldState w) => (Day(w) - 1) / (DaysPerMonth * MonthsPerYear) + 1;
        public static int DayOfWeek(WorldState w) => (Day(w) - 1) % 7;
        public static int DayOfYear(WorldState w) => (Day(w) - 1) % (DaysPerSeason * 4);
        public static Season GetSeason(WorldState w) => (Season)(((Day(w) - 1) / DaysPerSeason) % 4);
        public static string MonthName(WorldState w)
        {
            string[] names = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
            return names[Math.Max(0, Math.Min(11, Month(w) - 1))];
        }

        public static string DayName(WorldState w)
        {
            string[] days = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
            return days[Math.Max(0, Math.Min(6, DayOfWeek(w)))];
        }

        public static float HourFloat(WorldState w)
        {
            double h = w.Time.TotalHours % 24.0;
            if (h < 0) h += 24.0;
            return (float)h;
        }

        public static TimeOfDayPhase GetPhase(WorldState w)
        {
            float h = HourFloat(w);
            if (h >= 5f && h < 8f) return TimeOfDayPhase.Dawn;
            if (h >= 8f && h < 18f) return TimeOfDayPhase.Day;
            if (h >= 18f && h < 21f) return TimeOfDayPhase.Dusk;
            return TimeOfDayPhase.Night;
        }

        /// <summary>0 is deep night, 1 is full daylight. Dawn and dusk use smooth interpolation.</summary>
        public static float GetAmbientLight(WorldState w)
        {
            if (w == null || !w.Rules.DayNightEnabled) return 1f;
            float h = HourFloat(w);
            float light;
            if (h >= 5f && h < 8f) light = 0.14f + (h - 5f) / 3f * 0.86f;
            else if (h >= 8f && h < 18f) light = 1f;
            else if (h >= 18f && h < 21f) light = 1f - (h - 18f) / 3f * 0.86f;
            else light = 0.14f;
            if (w.Weather != null)
            {
                float cloudBlock = w.Weather.Cloudiness * 0.35f + w.Weather.FogDensity * 0.25f + w.Weather.Precipitation * 0.12f;
                light = Math.Max(0.08f, light * (1f - Math.Min(0.55f, cloudBlock)));
            }
            return Math.Max(0f, Math.Min(1f, light));
        }

        public static bool IsNight(WorldState w) => GetAmbientLight(w) < 0.35f;

        public static void AdvanceMinutes(WorldState w, double minutes)
        {
            if (minutes <= 0 || double.IsNaN(minutes) || double.IsInfinity(minutes)) return;
            w.Time.TotalHours += minutes / 60.0;
        }

        public static void AdvanceHours(WorldState w, double hours) => AdvanceMinutes(w, hours * 60.0);

        public static string FormatClock(WorldState w)
        {
            return Hour(w).ToString("00") + ":" + Minute(w).ToString("00");
        }

        public static string FormatDate(WorldState w)
        {
            return DayName(w) + ", " + MonthName(w) + " " + Day(w) + " - Y" + Year(w) + " W" + Week(w);
        }
    }
}
