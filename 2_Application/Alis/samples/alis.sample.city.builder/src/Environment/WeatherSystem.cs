// --------------------------------------------------------------------------
//  File: WeatherSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - deterministic weather and modifiers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Weather state with deterministic transitions and solar/wind/traffic/fire modifiers.</summary>
    public sealed class WeatherSystem
    {
        /// <summary>
        /// The city random
        /// </summary>
        private CityRandom _random = new CityRandom(4401);
        /// <summary>
        /// The remaining minutes
        /// </summary>
        private float _remainingMinutes = 240f;

        /// <summary>Gets current weather type.</summary>
        public WeatherType Current { get; private set; } = WeatherType.Sunny;

        /// <summary>Gets intensity in [0, 1].</summary>
        public float Intensity { get; private set; } = 0.35f;

        /// <summary>Gets remaining game minutes before next weather roll.</summary>
        public float RemainingGameMinutes => _remainingMinutes;

        /// <summary>Gets whether it is raining.</summary>
        public bool IsRaining => Current == WeatherType.Rainy || Current == WeatherType.Storm;

        /// <summary>Gets rain intensity (0 when dry).</summary>
        public float RainIntensity
        {
            get
            {
                if (Current == WeatherType.Storm) return Math.Max(0.55f, Intensity);
                if (Current == WeatherType.Rainy) return Math.Max(0.25f, Intensity * 0.75f);
                return 0f;
            }
        }

        /// <summary>Gets fog overlay alpha in [0, 0.45].</summary>
        public float FogAlpha => Current == WeatherType.Foggy ? 0.18f + Intensity * 0.25f : 0f;

        /// <summary>Gets solar generation multiplier from weather (without daylight).</summary>
        public float SolarFactor
        {
            get
            {
                switch (Current)
                {
                    case WeatherType.Cloudy: return 0.55f;
                    case WeatherType.Rainy: return 0.35f;
                    case WeatherType.Storm: return 0.18f;
                    case WeatherType.Foggy: return 0.4f;
                    default: return 1f;
                }
            }
        }

        /// <summary>Gets wind generation multiplier.</summary>
        public float WindFactor
        {
            get
            {
                switch (Current)
                {
                    case WeatherType.Cloudy: return 0.75f;
                    case WeatherType.Rainy: return 0.72f;
                    case WeatherType.Storm: return 1.05f;
                    case WeatherType.Foggy: return 0.35f;
                    default: return 0.6f;
                }
            }
        }

        /// <summary>Gets traffic speed multiplier.</summary>
        public float TrafficFactor
        {
            get
            {
                switch (Current)
                {
                    case WeatherType.Rainy: return 0.88f;
                    case WeatherType.Storm: return 0.7f;
                    case WeatherType.Foggy: return 0.8f;
                    case WeatherType.Cloudy: return 0.97f;
                    default: return 1f;
                }
            }
        }

        /// <summary>Gets fire ignition risk multiplier.</summary>
        public float FireRiskFactor
        {
            get
            {
                switch (Current)
                {
                    case WeatherType.Cloudy: return 0.9f;
                    case WeatherType.Rainy: return 0.4f;
                    case WeatherType.Storm: return 0.2f;
                    case WeatherType.Foggy: return 0.7f;
                    default: return 1.2f;
                }
            }
        }

        /// <summary>Gets readable weather label.</summary>
        public string Label
        {
            get
            {
                switch (Current)
                {
                    case WeatherType.Cloudy: return "Cloudy";
                    case WeatherType.Rainy: return "Rainy";
                    case WeatherType.Storm: return "Storm";
                    case WeatherType.Foggy: return "Foggy";
                    default: return "Sunny";
                }
            }
        }

        /// <summary>Gets deterministic RNG state for save round-trip.</summary>
        public uint RandomState
        {
            get => _random.State;
            set => _random.State = value;
        }

        /// <summary>Resets weather to sunny at a deterministic seed.</summary>
        public void Reset(int seed)
        {
            _random = new CityRandom(seed ^ 0x51ED270B);
            Current = WeatherType.Sunny;
            Intensity = 0.35f;
            _remainingMinutes = 240f;
        }

        /// <summary>Forces a weather type for a duration in game minutes.</summary>
        public void SetWeather(WeatherType type, float durationMinutes = 180f)
        {
            Current = type;
            switch (type)
            {
                case WeatherType.Sunny: Intensity = 0.35f; break;
                case WeatherType.Cloudy: Intensity = 0.5f; break;
                case WeatherType.Rainy: Intensity = 0.65f; break;
                case WeatherType.Storm: Intensity = 0.9f; break;
                default: Intensity = 0.75f; break;
            }

            _remainingMinutes = Math.Max(15f, durationMinutes);
        }

        /// <summary>Restores exact weather state from a save.</summary>
        public void Restore(WeatherType type, float intensity, float remaining, uint randomState)
        {
            Current = type;
            Intensity = CityConfig.Clamp(intensity, 0f, 1f);
            _remainingMinutes = Math.Max(15f, remaining);
            _random.State = randomState;
        }

        /// <summary>Advances weather timers and rolls deterministic transitions.</summary>
        public void Update(float gameMinutes)
        {
            if (gameMinutes <= 0f)
            {
                return;
            }

            _remainingMinutes -= gameMinutes;
            if (_remainingMinutes > 0f)
            {
                return;
            }

            _remainingMinutes = _random.Range(180f, 420f);
            float roll = _random.NextFloat();
            if (roll < 0.42f) Current = WeatherType.Sunny;
            else if (roll < 0.66f) Current = WeatherType.Cloudy;
            else if (roll < 0.82f) Current = WeatherType.Rainy;
            else if (roll < 0.92f) Current = WeatherType.Storm;
            else Current = WeatherType.Foggy;
            Intensity = _random.Range(0.25f, 0.9f);
        }
    }
}
