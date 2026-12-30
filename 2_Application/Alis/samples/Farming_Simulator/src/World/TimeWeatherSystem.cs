// --------------------------------------------------------------------------
//  File:TimeWeatherSystem.cs
//  Alis: FARMING SIMULATOR - deterministic clock, seasons, daily weather, forecasts and environmental effects
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The farm rng class
    /// </summary>
    public static class FarmRng
    {
        /// <summary>
        /// Nexts the state
        /// </summary>
        /// <param name="state">The state</param>
        /// <returns>The ulong</returns>
        public static ulong Next(ref ulong state)
        {
            state += 0x9E3779B97F4A7C15UL;
            ulong z = state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
        /// <summary>
        /// Nexts the double using the specified state
        /// </summary>
        /// <param name="state">The state</param>
        /// <returns>The double</returns>
        public static double NextDouble(ref ulong state) => (Next(ref state) >> 11) * (1.0 / 9007199254740992.0);
        /// <summary>
        /// Ranges the state
        /// </summary>
        /// <param name="state">The state</param>
        /// <param name="minInclusive">The min inclusive</param>
        /// <param name="maxExclusive">The max exclusive</param>
        /// <returns>The int</returns>
        public static int Range(ref ulong state, int minInclusive, int maxExclusive) => maxExclusive <= minInclusive ? minInclusive : minInclusive + (int)(Next(ref state) % (ulong)(maxExclusive - minInclusive));
        /// <summary>
        /// Ranges the state
        /// </summary>
        /// <param name="state">The state</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        public static float Range(ref ulong state, float min, float max) => min + (float)NextDouble(ref state) * (max - min);
        /// <summary>
        /// Nexts the double using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The </returns>
        public static double NextDouble(FarmWorld w) { ulong s = w.RngState; double v = NextDouble(ref s); w.RngState = s; return v; }
        /// <summary>
        /// Ranges the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The double</returns>
        public static double Range(FarmWorld w, double min, double max) => min + NextDouble(w) * (max - min);
    }

    /// <summary>
    /// The time weather system class
    /// </summary>
    public static class TimeWeatherSystem
    {
        /// <summary>
        /// The day names
        /// </summary>
        public static string[] DayNames = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
        /// <summary>
        /// The season names
        /// </summary>
        public static string[] SeasonNames = { "Spring", "Summer", "Autumn", "Winter" };
        /// <summary>
        /// The weather names
        /// </summary>
        public static string[] WeatherNames = { "Clear", "Cloudy", "Rain", "Storm", "Wind", "Fog", "Drought", "Frost", "Hail", "Snow" };

        /// <summary>
        /// Advances the hours using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="hours">The hours</param>
        /// <returns>The double</returns>
        public static double AdvanceHours(FarmWorld w, double hours)
        {
            if (hours <= 0) return 0;
            double before = w.Time.TotalMinutes;
            w.Time.TotalMinutes += hours * 60.0;
            return (w.Time.TotalMinutes - before) / 60.0;
        }

        /// <summary>
        /// Initializes the weather using the specified w
        /// </summary>
        /// <param name="w">The </param>
        public static void InitializeWeather(FarmWorld w)
        {
            w.Weather.Current = WeatherKind.Cloudy;
            w.Weather.TemperatureC = SeasonBaseTemp(w.Time.Season);
            w.Weather.LastUpdatedDay = w.Time.Day;
            w.Weather.Forecast.Clear();
            for (int i = 0; i < w.Weather.ForecastDays; i++) w.Weather.Forecast.Add(PickWeather(w, w.Time.Season, i));
        }

        /// <summary>
        /// Seasons the base temp using the specified s
        /// </summary>
        /// <param name="s">The </param>
        /// <returns>The float</returns>
        public static float SeasonBaseTemp(Season s)
        {
            switch (s)
            {
                case Season.Spring: return 14f;
                case Season.Summer: return 25f;
                case Season.Autumn: return 13f;
                default: return 2f;
            }
        }

        /// <summary>
        /// Picks the weather using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="season">The season</param>
        /// <param name="offsetDays">The offset days</param>
        /// <returns>The weather kind</returns>
        public static WeatherKind PickWeather(FarmWorld w, Season season, int offsetDays)
        {
            if (w.Mode == FarmMode.Challenge && w.Options.ChallengeId == "drought_year" && season == Season.Summer) return WeatherKind.Drought;
            double r = FarmRng.Range(w, 0.0, 1.0);
            if (season == Season.Winter)
            {
                if (r < 0.34) return WeatherKind.Snow;
                if (r < 0.48) return WeatherKind.Frost;
                if (r < 0.68) return WeatherKind.Cloudy;
                if (r < 0.80) return WeatherKind.Fog;
                return WeatherKind.Clear;
            }
            if (season == Season.Summer)
            {
                if (r < 0.40) return WeatherKind.Clear;
                if (r < 0.56) return WeatherKind.Cloudy;
                if (r < 0.66) return WeatherKind.Drought;
                if (r < 0.78) return WeatherKind.Rain;
                if (r < 0.86) return WeatherKind.Storm;
                if (r < 0.93) return WeatherKind.Hail;
                return WeatherKind.Wind;
            }
            if (r < 0.26) return WeatherKind.Clear;
            if (r < 0.42) return WeatherKind.Cloudy;
            if (r < 0.63) return WeatherKind.Rain;
            if (r < 0.73) return WeatherKind.Storm;
            if (r < 0.82) return WeatherKind.Wind;
            if (r < 0.91) return WeatherKind.Fog;
            return season == Season.Autumn ? WeatherKind.Frost : WeatherKind.Rain;
        }

        /// <summary>
        /// Updates the daily weather using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="day">The day</param>
        public static void UpdateDailyWeather(FarmWorld w, int day)
        {
            if (!w.Options.WeatherEnabled && w.Mode != FarmMode.Challenge)
            {
                w.Weather.Current = WeatherKind.Clear; w.Weather.TemperatureC = SeasonBaseTemp(w.Time.Season);
                w.Weather.Rain = 0; w.Weather.Wind = 1; w.Weather.HailDamage = 0; w.Weather.FrostRisk = 0; w.Weather.Drought = 0;
                w.Weather.LastUpdatedDay = day; return;
            }
            w.Weather.Current = PickWeather(w, w.Time.Season, 0);
            float baseTemp = SeasonBaseTemp(w.Time.Season);
            float tempOffset = (float)(FarmRng.Range(w, -4.0, 4.0));
            float severity = w.Mode == FarmMode.Realistic || w.Options.RealisticRules ? 1.25f : 1f;
            w.Weather.TemperatureC = baseTemp + tempOffset - (w.Weather.Current == WeatherKind.Rain || w.Weather.Current == WeatherKind.Snow ? 4f : 0f);
            w.Weather.Rain = w.Weather.Current == WeatherKind.Rain ? 14f * severity : w.Weather.Current == WeatherKind.Storm ? 26f * severity : w.Weather.Current == WeatherKind.Snow ? 8f : 0f;
            w.Weather.Wind = w.Weather.Current == WeatherKind.Wind ? 52f * severity : w.Weather.Current == WeatherKind.Storm ? 44f * severity : 8f;
            w.Weather.HailDamage = w.Weather.Current == WeatherKind.Hail ? 0.14f * severity : 0f;
            w.Weather.FrostRisk = w.Weather.Current == WeatherKind.Frost || w.Weather.TemperatureC < 0f ? 1f : 0f;
            w.Weather.Drought = w.Weather.Current == WeatherKind.Drought ? 1f : 0f;
            w.Weather.LastUpdatedDay = day;
            w.Weather.Forecast.Clear();
            for (int i = 0; i < w.Weather.ForecastDays; i++) w.Weather.Forecast.Add(PickWeather(w, w.Time.Season, i));
            if (w.Mode == FarmMode.Challenge && w.Options.ChallengeId == "drought_year" && w.Weather.Current == WeatherKind.Drought) w.Weather.Drought = 1f;
            w.Emit(FarmEventType.Weather, "Weather: " + WeatherNames[(int)w.Weather.Current] + ", " + Math.Round(w.Weather.TemperatureC) + " C");
        }

        /// <summary>
        /// Applies the hourly weather using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="hours">The hours</param>
        /// <param name="moistureDeltas">The moisture deltas</param>
        /// <param name="parcelCount">The parcel count</param>
        public static void ApplyHourlyWeather(FarmWorld w, double hours, float[] moistureDeltas, int parcelCount)
        {
            float perHourRain = w.Weather.Rain * 0.012f * (float)hours;
            float drought = w.Weather.Drought * 0.03f * (float)hours;
            float frost = w.Weather.FrostRisk;
            for (int i = 0; i < parcelCount && i < moistureDeltas.Length; i++)
            {
                float m = moistureDeltas[i] + perHourRain - drought - 0.006f * (float)hours;
                moistureDeltas[i] = FarmMath.Clamp01(m);
            }
        }

        /// <summary>
        /// Ises the field work blocked using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        /// <returns>The bool</returns>
        public static bool IsFieldWorkBlocked(FarmWorld w, Parcel p)
        {
            if (w.Weather.Current == WeatherKind.Storm && w.Mode == FarmMode.Realistic) return true;
            return p != null && p.ExcessWater > 0.65f;
        }

        /// <summary>
        /// Forecasts the text using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The </returns>
        public static string ForecastText(FarmWorld w)
        {
            string s = WeatherNames[(int)w.Weather.Current];
            if (w.Weather.Forecast != null && w.Weather.Forecast.Count > 1)
            {
                s += "  |  Next: ";
                for (int i = 1; i < w.Weather.Forecast.Count; i++) s += WeatherNames[(int)w.Weather.Forecast[i]] + (i + 1 < w.Weather.Forecast.Count ? ", " : "");
            }
            return s;
        }
    }
}
