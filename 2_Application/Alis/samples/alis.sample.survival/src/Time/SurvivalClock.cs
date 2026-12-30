// --------------------------------------------------------------------------
//  File:SurvivalClock.cs
//  Alis: WILDERNESS - The Last Survivor - day/night clock and weather simulation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Globalization;

namespace Alis.Sample.Survival
{
    /// <summary>Configurable day/sunset/night/dawn world clock.</summary>
    public sealed class WorldClock
    {
        /// <summary>
        /// The time in cycle
        /// </summary>
        private float _timeInCycle;
        /// <summary>
        /// The previous time in cycle
        /// </summary>
        private float _previousTimeInCycle;

        /// <summary>Initializes the clock at the start of day one.</summary>
        /// <param name="day">Starting day number.</param>
        public WorldClock(int day = 1)
        {
            DayNumber = Math.Max(1, day);
            DayDuration = SurvivalConfig.DayDurationSeconds;
            SunsetDuration = SurvivalConfig.SunsetDurationSeconds;
            NightDuration = SurvivalConfig.NightDurationSeconds;
            DawnDuration = SurvivalConfig.DawnDurationSeconds;
            _timeInCycle = 0f;
            _previousTimeInCycle = 0f;
        }

        /// <summary>Gets or sets day phase seconds.</summary>
        public float DayDuration { get; set; }

        /// <summary>Gets or sets sunset phase seconds.</summary>
        public float SunsetDuration { get; set; }

        /// <summary>Gets or sets night phase seconds.</summary>
        public float NightDuration { get; set; }

        /// <summary>Gets or sets dawn phase seconds.</summary>
        public float DawnDuration { get; set; }

        /// <summary>Gets total seconds per day cycle.</summary>
        public float CycleDuration => Math.Max(1f, DayDuration + SunsetDuration + NightDuration + DawnDuration);

        /// <summary>Gets current day number (one-based).</summary>
        public int DayNumber { get; private set; }

        /// <summary>Gets total elapsed simulation seconds.</summary>
        public float TotalElapsed { get; private set; }

        /// <summary>Gets current seconds within the cycle.</summary>
        public float TimeInCycle => _timeInCycle;

        /// <summary>Gets current phase.</summary>
        public TimePhase Phase
        {
            get
            {
                if (_timeInCycle < DayDuration)
                {
                    return TimePhase.Day;
                }

                if (_timeInCycle < DayDuration + SunsetDuration)
                {
                    return TimePhase.Sunset;
                }

                if (_timeInCycle < DayDuration + SunsetDuration + NightDuration)
                {
                    return TimePhase.Night;
                }

                return TimePhase.Dawn;
            }
        }

        /// <summary>Gets whether it is daytime.</summary>
        public bool IsDay => Phase == TimePhase.Day;

        /// <summary>Gets whether it is night.</summary>
        public bool IsNight => Phase == TimePhase.Night;

        /// <summary>Gets whether night creatures should be active (sunset/night).</summary>
        public bool IsDuskOrNight => Phase == TimePhase.Sunset || Phase == TimePhase.Night;

        /// <summary>Gets normalized time of day in [0, 1).</summary>
        public float NormalizedTime => _timeInCycle / CycleDuration;

        /// <summary>Gets hour of day in [0, 24).</summary>
        public float HourOfDay
        {
            get
            {
                float t = _timeInCycle;
                float day = Math.Max(1f, DayDuration);
                float sunset = Math.Max(1f, SunsetDuration);
                float night = Math.Max(1f, NightDuration);
                float dawn = Math.Max(1f, DawnDuration);
                if (t < day)
                {
                    return 6f + t / day * 12f;
                }

                if (t < day + sunset)
                {
                    return 18f + (t - day) / sunset * 2f;
                }

                if (t < day + sunset + night)
                {
                    float n = (t - day - sunset) / night;
                    float hour = 20f + n * 9f;
                    return hour >= 24f ? hour - 24f : hour;
                }

                float d = (t - day - sunset - night) / dawn;
                return 5f + d;
            }
        }

        /// <summary>Gets formatted 24h clock label HH:MM.</summary>
        public string TimeLabel
        {
            get
            {
                float hour = HourOfDay;
                int h = (int) Math.Floor(hour) % 24;
                int m = (int) Math.Floor((hour - (float) Math.Floor(hour)) * 60f);
                return h.ToString("00", CultureInfo.InvariantCulture) + ":" + m.ToString("00", CultureInfo.InvariantCulture);
            }
        }

        /// <summary>Gets darkness alpha in [0, 0.8] for ambient lighting.</summary>
        public float DarknessAlpha
        {
            get
            {
                float t = _timeInCycle;
                float day = Math.Max(1f, DayDuration);
                float sunset = Math.Max(1f, SunsetDuration);
                float night = Math.Max(1f, NightDuration);
                float dawn = Math.Max(1f, DawnDuration);
                if (t < day)
                {
                    return 0f;
                }

                if (t < day + sunset)
                {
                    float p = (t - day) / sunset;
                    return Smooth(p) * 0.72f;
                }

                if (t < day + sunset + night)
                {
                    return 0.76f;
                }

                float dp = (t - day - sunset - night) / dawn;
                return (1f - Smooth(dp)) * 0.76f;
            }
        }

        /// <summary>Gets normalized phase progress in [0, 1].</summary>
        public float PhaseProgress
        {
            get
            {
                float t = _timeInCycle;
                TimePhase phase = Phase;
                switch (phase)
                {
                    case TimePhase.Day:
                        return Clamp01(t / Math.Max(0.01f, DayDuration));
                    case TimePhase.Sunset:
                        return Clamp01((t - DayDuration) / Math.Max(0.01f, SunsetDuration));
                    case TimePhase.Night:
                        return Clamp01((t - DayDuration - SunsetDuration) / Math.Max(0.01f, NightDuration));
                    default:
                        return Clamp01((t - DayDuration - SunsetDuration - NightDuration) / Math.Max(0.01f, DawnDuration));
                }
            }
        }

        /// <summary>Advances the clock.</summary>
        /// <param name="deltaTime">Simulation seconds.</param>
        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            _previousTimeInCycle = _timeInCycle;
            TotalElapsed += deltaTime;
            _timeInCycle += deltaTime;
            while (_timeInCycle >= CycleDuration)
            {
                _timeInCycle -= CycleDuration;
                DayNumber++;
            }
        }

        /// <summary>Sets absolute clock state for loading saves/tests.</summary>
        /// <param name="day">Day number.</param>
        /// <param name="timeInCycle">Seconds within the cycle.</param>
        /// <param name="totalElapsed">Total elapsed seconds.</param>
        public void SetState(int day, float timeInCycle, float totalElapsed)
        {
            DayNumber = Math.Max(1, day);
            _timeInCycle = Math.Max(0f, timeInCycle);
            while (_timeInCycle >= CycleDuration)
            {
                _timeInCycle -= CycleDuration;
                DayNumber++;
            }

            TotalElapsed = Math.Max(0f, totalElapsed);
        }

        /// <summary>Sleeps until the start of the next morning, incrementing the day counter.</summary>
        public void SleepUntilMorning()
        {
            DayNumber++;
            _timeInCycle = 0.01f;
            _previousTimeInCycle = 0f;
        }

        /// <summary>Jumps to a specific phase for testing and gameplay shortcuts.</summary>
        /// <param name="phase">Target phase.</param>
        public void JumpToPhase(TimePhase phase)
        {
            switch (phase)
            {
                case TimePhase.Day:
                    _timeInCycle = 0.01f;
                    break;
                case TimePhase.Sunset:
                    _timeInCycle = DayDuration + 0.01f;
                    break;
                case TimePhase.Night:
                    _timeInCycle = DayDuration + SunsetDuration + 0.01f;
                    break;
                case TimePhase.Dawn:
                    _timeInCycle = DayDuration + SunsetDuration + NightDuration + 0.01f;
                    break;
            }
        }

        /// <summary>
        /// Smooths the t
        /// </summary>
        /// <param name="t">The </param>
        /// <returns>The float</returns>
        private static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// Clamps the 01 using the specified v
        /// </summary>
        /// <param name="v">The </param>
        /// <returns>The float</returns>
        private static float Clamp01(float v)
        {
            return Math.Max(0f, Math.Min(1f, v));
        }
    }

    /// <summary>Deterministic weather state machine with rain, fog, storm lightning and darkness bonus.</summary>
    public sealed class WeatherSystem
    {
        /// <summary>
        /// The random
        /// </summary>
        private SurvivalRandom _random;
        /// <summary>
        /// The lightning timer
        /// </summary>
        private float _lightningTimer;

        /// <summary>Initializes the weather system.</summary>
        /// <param name="seed">Deterministic seed.</param>
        public WeatherSystem(int seed)
        {
            _random = new SurvivalRandom((uint) seed ^ 0xA5A5F00Du);
            Weather = WeatherType.Sunny;
            TimeRemaining = 75f;
            _lightningTimer = 4f;
        }

        /// <summary>Gets current weather.</summary>
        public WeatherType Weather { get; private set; }

        /// <summary>Gets remaining seconds until next weather roll.</summary>
        public float TimeRemaining { get; private set; }

        /// <summary>Gets smoothed rain intensity in [0, 1].</summary>
        public float RainIntensity { get; private set; }

        /// <summary>Gets smoothed fog intensity in [0, 1].</summary>
        public float FogIntensity { get; private set; }

        /// <summary>Gets extra darkness alpha added by weather.</summary>
        public float DarknessBonus { get; private set; }

        /// <summary>Gets remaining lightning flash seconds.</summary>
        public float FlashTimer { get; private set; }

        /// <summary>Gets pending thunder flag for sound cues.</summary>
        public bool PendingThunder { get; private set; }

        /// <summary>Gets whether precipitation is active.</summary>
        public bool IsRaining => Weather == WeatherType.Rainy || Weather == WeatherType.Storm;

        /// <summary>Gets whether storm is active.</summary>
        public bool IsStorm => Weather == WeatherType.Storm;

        /// <summary>Gets display label for current weather.</summary>
        public string WeatherName
        {
            get
            {
                switch (Weather)
                {
                    case WeatherType.Sunny:
                        return "SUNNY";
                    case WeatherType.Cloudy:
                        return "CLOUDY";
                    case WeatherType.Rainy:
                        return "RAINY";
                    case WeatherType.Storm:
                        return "STORM";
                    default:
                        return "FOGGY";
                }
            }
        }

        /// <summary>Updates weather timers, transitions and lightning.</summary>
        /// <param name="deltaTime">Simulation seconds.</param>
        /// <param name="clock">World clock for phase-aware roll.</param>
        public void Update(float deltaTime, WorldClock clock)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            TimeRemaining -= deltaTime;
            if (TimeRemaining <= 0f)
            {
                ChooseNextWeather(clock);
            }

            float targetRain = Weather == WeatherType.Storm ? 1f : Weather == WeatherType.Rainy ? 0.72f : 0f;
            float targetFog = Weather == WeatherType.Foggy ? 0.9f : Weather == WeatherType.Rainy ? 0.16f :
                Weather == WeatherType.Storm ? 0.22f : Weather == WeatherType.Cloudy ? 0.12f : 0f;
            float targetDark = Weather == WeatherType.Storm ? 0.2f : Weather == WeatherType.Rainy ? 0.14f :
                Weather == WeatherType.Cloudy ? 0.08f : Weather == WeatherType.Foggy ? 0.12f : 0f;
            float blend = Math.Min(1f, deltaTime * 0.7f);
            RainIntensity += (targetRain - RainIntensity) * blend;
            FogIntensity += (targetFog - FogIntensity) * blend;
            DarknessBonus += (targetDark - DarknessBonus) * blend;

            if (FlashTimer > 0f)
            {
                FlashTimer = Math.Max(0f, FlashTimer - deltaTime);
            }

            if (Weather == WeatherType.Storm)
            {
                _lightningTimer -= deltaTime;
                if (_lightningTimer <= 0f)
                {
                    FlashTimer = 0.2f;
                    PendingThunder = true;
                    _lightningTimer = _random.Range(4.5f, 9.5f);
                }
            }
        }

        /// <summary>Sets weather immediately for tests or scripted events.</summary>
        /// <param name="weather">Weather type.</param>
        /// <param name="duration">Duration before next automatic roll.</param>
        public void SetWeather(WeatherType weather, float duration = 9999f)
        {
            Weather = weather;
            TimeRemaining = duration;
            float targetRain = weather == WeatherType.Storm ? 1f : weather == WeatherType.Rainy ? 0.72f : 0f;
            float targetFog = weather == WeatherType.Foggy ? 0.9f : weather == WeatherType.Rainy ? 0.16f :
                weather == WeatherType.Storm ? 0.22f : weather == WeatherType.Cloudy ? 0.12f : 0f;
            float targetDark = weather == WeatherType.Storm ? 0.2f : weather == WeatherType.Rainy ? 0.14f :
                weather == WeatherType.Cloudy ? 0.08f : weather == WeatherType.Foggy ? 0.12f : 0f;
            RainIntensity = targetRain;
            FogIntensity = targetFog;
            DarknessBonus = targetDark;
        }

        /// <summary>Consumes and returns whether thunder was triggered since last call.</summary>
        /// <returns>True when thunder should play.</returns>
        public bool ConsumeThunder()
        {
            bool value = PendingThunder;
            PendingThunder = false;
            return value;
        }

        /// <summary>Resets deterministic weather state for a world seed.</summary>
        /// <param name="seed">World seed.</param>
        /// <param name="weather">Starting weather.</param>
        /// <param name="timeRemaining">Initial duration.</param>
        public void ResetForSeed(int seed, WeatherType weather = WeatherType.Sunny, float timeRemaining = 75f)
        {
            _random = new SurvivalRandom((uint) seed ^ 0xA5A5F00Du);
            _lightningTimer = 4f;
            PendingThunder = false;
            FlashTimer = 0f;
            SetWeather(weather, timeRemaining);
        }

        /// <summary>Sets full weather state from a save.</summary>
        /// <param name="weather">Weather.</param>
        /// <param name="timeRemaining">Timer.</param>
        public void RestoreState(WeatherType weather, float timeRemaining)
        {
            SetWeather(weather, timeRemaining);
        }

        /// <summary>
        /// Chooses the next weather using the specified clock
        /// </summary>
        /// <param name="clock">The clock</param>
        private void ChooseNextWeather(WorldClock clock)
        {
            float r = _random.NextFloat();
            WeatherType next = WeatherType.Sunny;
            if (clock != null && clock.IsNight)
            {
                if (r < 0.28f) next = WeatherType.Cloudy;
                else if (r < 0.58f) next = WeatherType.Rainy;
                else if (r < 0.80f) next = WeatherType.Storm;
                else if (r < 0.94f) next = WeatherType.Foggy;
                else next = WeatherType.Sunny;
            }
            else
            {
                if (r < 0.44f) next = WeatherType.Sunny;
                else if (r < 0.64f) next = WeatherType.Cloudy;
                else if (r < 0.80f) next = WeatherType.Rainy;
                else if (r < 0.88f) next = WeatherType.Storm;
                else next = WeatherType.Foggy;
            }

            if (next == Weather)
            {
                next = (WeatherType) (((int) next + 1) % 5);
            }

            TimeRemaining = _random.Range(SurvivalConfig.WeatherChangeMinSeconds,
                SurvivalConfig.WeatherChangeMaxSeconds);
            Weather = next;
            if (next == WeatherType.Storm)
            {
                _lightningTimer = _random.Range(1.5f, 4f);
            }
        }
    }
}
