// --------------------------------------------------------------------------
//  File:WeatherSystem.cs
//  Alis: PROJECT Z - deterministic weather, seasons, temperature, fog, rain, snow and forecasts
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The weather system class
    /// </summary>
    public static class WeatherSystem
    {
        /// <summary>
        /// Initializes the world
        /// </summary>
        /// <param name="world">The world</param>
        public static void Initialize(WorldState world)
        {
            if (world == null) return;
            world.Weather = new WeatherState
            {
                Current = WeatherKind.Clear, Intensity = 0.25f, HoursUntilChange = 5.0f, ForecastDay = -1
            };
            Recalculate(world);
            BuildForecast(world);
        }

        /// <summary>
        /// Updates the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="gameHours">The game hours</param>
        public static void Update(WorldState world, float gameHours)
        {
            if (world == null || world.Weather == null || gameHours <= 0f) return;
            WeatherState w = world.Weather;
            if (!world.Rules.WeatherEnabled)
            {
                w.Current = WeatherKind.Clear; w.Intensity = 0.25f; w.Cloudiness = 0.1f; w.Precipitation = 0f; w.FogDensity = 0f;
                w.WindKph = 5f; w.TemperatureC = 20f; w.SnowCover = Math.Max(0f, w.SnowCover - 0.04f * gameHours);
                w.Forecast.Clear(); w.ForecastDay = TimeSystem.Day(world);
                return;
            }
            if (w.Forecast == null || w.Forecast.Count == 0 || w.ForecastDay < 0) BuildForecast(world);
            w.HoursUntilChange -= gameHours;
            int guard = 0;
            while (w.HoursUntilChange <= 0f && guard < 12)
            {
                ChooseNextWeather(world);
                w.HoursUntilChange = 2.5f + world.Rng.NextFloat() * 4.5f;
                guard++;
            }
            if (w.Current == WeatherKind.Snow)
                w.SnowCover = Math.Min(1f, w.SnowCover + ComputePrecipitation(w) * 0.16f * gameHours);
            else
            {
                float melt = w.TemperatureC > 1f ? 0.035f + (w.TemperatureC > 8f ? 0.03f : 0f) : 0.004f;
                if (w.Current == WeatherKind.Rain || w.Current == WeatherKind.Storm) melt += 0.025f;
                w.SnowCover = Math.Max(0f, w.SnowCover - melt * gameHours);
            }
            Recalculate(world);
            if (w.ForecastDay != TimeSystem.Day(world)) BuildForecast(world);
        }

        /// <summary>
        /// Recalculates the world
        /// </summary>
        /// <param name="world">The world</param>
        private static void Recalculate(WorldState world)
        {
            WeatherState w = world.Weather;
            w.Precipitation = ComputePrecipitation(w);
            w.Cloudiness = ComputeCloudiness(w.Current, w.Intensity);
            w.FogDensity = ComputeFog(w);
            w.WindKph = ComputeWind(world, w.Current, w.Intensity);
            w.TemperatureC = ComputeTemperature(world);
            w.Wetness = Math.Max(0f, Math.Min(1f, w.Precipitation));
        }

        /// <summary>Recomputes derived weather fields after tests or events directly change the current weather.</summary>
        public static void RecalculateForTests(WorldState world)
        {
            if (world == null || world.Weather == null) return;
            if (world.Weather.Forecast == null) world.Weather.Forecast = new List<WeatherForecastEntry>();
            if (world.Weather.Forecast.Count == 0) world.Weather.Forecast.Add(new WeatherForecastEntry { DayOffset = 0, Kind = world.Weather.Current, HighC = 20f, LowC = 10f });
            if (world.Weather.ForecastDay < 0) world.Weather.ForecastDay = TimeSystem.Day(world);
            Recalculate(world);
        }

        /// <summary>
        /// Computes the precipitation using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The float</returns>
        public static float ComputePrecipitation(WeatherState w)
        {
            switch (w.Current)
            {
                case WeatherKind.Rain: return 0.55f * w.Intensity;
                case WeatherKind.Storm: return 0.95f * w.Intensity;
                case WeatherKind.Snow: return 0.48f * w.Intensity;
                default: return 0f;
            }
        }

        /// <summary>
        /// Computes the cloudiness using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="intensity">The intensity</param>
        /// <returns>The float</returns>
        public static float ComputeCloudiness(WeatherKind kind, float intensity)
        {
            switch (kind)
            {
                case WeatherKind.Clear: return 0.10f;
                case WeatherKind.Cloudy: return 0.45f + 0.2f * intensity;
                case WeatherKind.Overcast: return 0.78f + 0.15f * intensity;
                case WeatherKind.Rain: return 0.88f;
                case WeatherKind.Storm: return 1f;
                case WeatherKind.Fog: return 0.65f;
                case WeatherKind.Snow: return 0.82f;
                case WeatherKind.Heatwave: return 0.12f;
                default: return 0.3f;
            }
        }

        /// <summary>
        /// Computes the fog using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The float</returns>
        public static float ComputeFog(WeatherState w)
        {
            switch (w.Current)
            {
                case WeatherKind.Fog: return 0.45f + 0.3f * w.Intensity;
                case WeatherKind.Storm: return 0.16f + 0.10f * w.Intensity;
                case WeatherKind.Rain: return 0.10f * w.Intensity;
                case WeatherKind.Snow: return 0.14f + 0.12f * w.Intensity;
                case WeatherKind.Overcast: return 0.04f;
                default: return 0f;
            }
        }

        /// <summary>
        /// Computes the wind using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="kind">The kind</param>
        /// <param name="intensity">The intensity</param>
        /// <returns>The float</returns>
        public static float ComputeWind(WorldState world, WeatherKind kind, float intensity)
        {
            float baseWind = kind == WeatherKind.Storm ? 38f : kind == WeatherKind.Rain ? 16f : kind == WeatherKind.Snow ? 18f : kind == WeatherKind.Fog ? 4f : 7f;
            return baseWind * (0.55f + intensity * 0.7f);
        }

        /// <summary>
        /// Gets the season base temperature using the specified season
        /// </summary>
        /// <param name="season">The season</param>
        /// <returns>The float</returns>
        public static float GetSeasonBaseTemperature(Season season)
        {
            switch (season)
            {
                case Season.Spring: return 16f;
                case Season.Summer: return 27f;
                case Season.Autumn: return 13f;
                default: return 3f;
            }
        }

        /// <summary>
        /// Computes the temperature using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The float</returns>
        public static float ComputeTemperature(WorldState world)
        {
            WeatherState w = world.Weather;
            float seasonBase = GetSeasonBaseTemperature(TimeSystem.GetSeason(world));
            float hour = TimeSystem.HourFloat(world);
            float diurnal = -5.2f * (float)Math.Cos((hour - 15.0) / 24.0 * Math.PI * 2.0);
            float offset;
            switch (w.Current)
            {
                case WeatherKind.Clear: offset = 2.5f; break;
                case WeatherKind.Cloudy: offset = 0f; break;
                case WeatherKind.Overcast: offset = -1.2f; break;
                case WeatherKind.Rain: offset = -3.5f - 2f * w.Intensity; break;
                case WeatherKind.Storm: offset = -4.5f - 2f * w.Intensity; break;
                case WeatherKind.Fog: offset = -1.5f; break;
                case WeatherKind.Snow: offset = -6f - 3f * w.Intensity; break;
                case WeatherKind.Heatwave: offset = 7f + 5f * w.Intensity; break;
                default: offset = -8f - 5f * w.Intensity; break;
            }
            return seasonBase + diurnal + offset;
        }

        /// <summary>
        /// Chooses the next weather using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        private static void ChooseNextWeather(WorldState world)
        {
            WeatherState w = world.Weather;
            Season season = TimeSystem.GetSeason(world);
            WeatherKind[] pool;
            switch (season)
            {
                case Season.Spring: pool = new[] { WeatherKind.Clear, WeatherKind.Cloudy, WeatherKind.Overcast, WeatherKind.Rain, WeatherKind.Rain, WeatherKind.Storm, WeatherKind.Fog }; break;
                case Season.Summer: pool = new[] { WeatherKind.Clear, WeatherKind.Clear, WeatherKind.Cloudy, WeatherKind.Heatwave, WeatherKind.Rain, WeatherKind.Storm, WeatherKind.Overcast }; break;
                case Season.Autumn: pool = new[] { WeatherKind.Cloudy, WeatherKind.Overcast, WeatherKind.Rain, WeatherKind.Rain, WeatherKind.Fog, WeatherKind.Clear, WeatherKind.Storm }; break;
                default: pool = new[] { WeatherKind.Cloudy, WeatherKind.Overcast, WeatherKind.Snow, WeatherKind.Snow, WeatherKind.ColdSnap, WeatherKind.Fog, WeatherKind.Clear }; break;
            }
            WeatherKind next = pool[world.Rng.NextInt(0, pool.Length)];
            if (next == w.Current) next = pool[world.Rng.NextInt(0, pool.Length)];
            w.Current = next;
            switch (next)
            {
                case WeatherKind.Clear: w.Intensity = 0.15f + world.Rng.NextFloat() * 0.25f; break;
                case WeatherKind.Cloudy: w.Intensity = 0.3f + world.Rng.NextFloat() * 0.4f; break;
                case WeatherKind.Overcast: w.Intensity = 0.45f + world.Rng.NextFloat() * 0.3f; break;
                case WeatherKind.Rain: w.Intensity = 0.35f + world.Rng.NextFloat() * 0.5f; break;
                case WeatherKind.Storm: w.Intensity = 0.55f + world.Rng.NextFloat() * 0.45f; break;
                case WeatherKind.Fog: w.Intensity = 0.45f + world.Rng.NextFloat() * 0.45f; break;
                case WeatherKind.Snow: w.Intensity = 0.35f + world.Rng.NextFloat() * 0.55f; break;
                case WeatherKind.Heatwave: w.Intensity = 0.5f + world.Rng.NextFloat() * 0.5f; break;
                default: w.Intensity = 0.5f + world.Rng.NextFloat() * 0.5f; break;
            }
        }

        /// <summary>
        /// Builds the forecast using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        public static void BuildForecast(WorldState world)
        {
            WeatherState w = world.Weather;
            w.Forecast = new List<WeatherForecastEntry>();
            int today = TimeSystem.Day(world);
            w.ForecastDay = today;
            for (int i = 0; i < 3; i++)
            {
                WeatherKind kind = ForecastKind(world.Rng, TimeSystem.GetSeason(world));
                float high = ComputeTemperature(world) + (kind == WeatherKind.Heatwave ? 8f : kind == WeatherKind.ColdSnap ? -9f : kind == WeatherKind.Snow ? -4f : 2f) - i * 0.4f;
                float low = high - (6f + world.Rng.NextFloat() * 5f);
                w.Forecast.Add(new WeatherForecastEntry { DayOffset = i, Kind = kind, HighC = high, LowC = low });
            }
        }

        /// <summary>
        /// Forecasts the kind using the specified rng
        /// </summary>
        /// <param name="rng">The rng</param>
        /// <param name="season">The season</param>
        /// <returns>The weather kind</returns>
        private static WeatherKind ForecastKind(Rng rng, Season season)
        {
            WeatherKind[] pool = season == Season.Winter
                ? new[] { WeatherKind.Cloudy, WeatherKind.Snow, WeatherKind.Overcast, WeatherKind.ColdSnap, WeatherKind.Clear }
                : season == Season.Summer
                    ? new[] { WeatherKind.Clear, WeatherKind.Heatwave, WeatherKind.Cloudy, WeatherKind.Storm, WeatherKind.Rain }
                    : new[] { WeatherKind.Clear, WeatherKind.Cloudy, WeatherKind.Rain, WeatherKind.Fog, WeatherKind.Overcast };
            return pool[rng.NextInt(0, pool.Length)];
        }

        /// <summary>
        /// Gets the forecast summary using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The string</returns>
        public static string GetForecastSummary(WorldState world)
        {
            if (world?.Weather?.Forecast == null || world.Weather.Forecast.Count == 0) return "No forecast available.";
            WeatherForecastEntry e = world.Weather.Forecast[0];
            return (e.DayOffset == 0 ? "Today" : "In " + e.DayOffset + " day(s)") + ": " + e.Kind + ", high " + e.HighC.ToString("0") + "C / low " + e.LowC.ToString("0") + "C";
        }

        /// <summary>
        /// Gets the visibility multiplier using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The float</returns>
        public static float GetVisibilityMultiplier(WorldState world)
        {
            if (world == null || world.Weather == null) return 1f;
            WeatherState w = world.Weather;
            float m = 1f;
            m -= w.FogDensity * 0.58f;
            m -= w.Precipitation * 0.22f;
            m -= w.SnowCover * 0.08f;
            return Math.Max(0.32f, Math.Min(1f, m));
        }

        /// <summary>Rain, storms and strong wind mask sounds and shorten how far a noise travels.</summary>
        public static float GetHearingMultiplier(WorldState world)
        {
            if (world == null || world.Weather == null) return 1f;
            WeatherState w = world.Weather;
            float m = 1f - w.Precipitation * 0.38f - Math.Min(0.12f, w.WindKph / 450f);
            if (w.Current == WeatherKind.Storm) m -= 0.12f;
            return Math.Max(0.42f, Math.Min(1f, m));
        }

        /// <summary>
        /// Gets the movement multiplier using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The float</returns>
        public static float GetMovementMultiplier(WorldState world)
        {
            if (world == null || world.Weather == null) return 1f;
            WeatherState w = world.Weather;
            float m = 1f;
            switch (w.Current)
            {
                case WeatherKind.Rain: m *= 0.96f; break;
                case WeatherKind.Storm: m *= 0.90f; break;
                case WeatherKind.Fog: m *= 0.97f; break;
                case WeatherKind.Snow: m *= 1f - 0.10f * w.Intensity - 0.08f * w.SnowCover; break;
                case WeatherKind.Heatwave: m *= 0.97f; break;
                case WeatherKind.ColdSnap: m *= 0.93f; break;
            }
            return Math.Max(0.72f, Math.Min(1f, m));
        }

        /// <summary>
        /// Gets the vehicle traction multiplier using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The float</returns>
        public static float GetVehicleTractionMultiplier(WorldState world)
        {
            if (world == null || world.Weather == null) return 1f;
            WeatherState w = world.Weather;
            float m = 1f;
            if (w.Current == WeatherKind.Rain) m -= 0.10f * w.Intensity;
            if (w.Current == WeatherKind.Storm) m -= 0.18f * w.Intensity;
            if (w.Current == WeatherKind.Snow) m -= 0.28f * w.Intensity + 0.12f * w.SnowCover;
            return Math.Max(0.55f, m);
        }

        /// <summary>
        /// Gets the food spoilage multiplier using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="refrigerated">The refrigerated</param>
        /// <returns>The multiplier</returns>
        public static float GetFoodSpoilageMultiplier(WorldState world, bool refrigerated)
        {
            float temp = world?.Weather?.TemperatureC ?? 20f;
            float multiplier;
            if (refrigerated) multiplier = 0.16f;
            else if (temp <= 4f) multiplier = 0.35f;
            else if (temp <= 12f) multiplier = 0.65f;
            else if (temp <= 22f) multiplier = 1f;
            else if (temp <= 30f) multiplier = 1.7f;
            else multiplier = 2.6f;
            return multiplier;
        }

        /// <summary>
        /// Ises the precipitating using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The bool</returns>
        public static bool IsPrecipitating(WorldState world)
        {
            return world?.Weather != null && world.Weather.Precipitation > 0.02f;
        }
    }
}
