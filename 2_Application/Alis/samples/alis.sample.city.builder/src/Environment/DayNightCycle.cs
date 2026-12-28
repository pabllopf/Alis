// --------------------------------------------------------------------------
//  File: DayNightCycle.cs
//  Alis: METROPOLIS - CITY ARCHITECT - day/night daylight curve
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.CityBuilder
{
    /// <summary>Computes smooth daylight, dusk/dawn phases and night status from the clock hour.</summary>
    public sealed class DayNightCycle
    {
        /// <summary>Gets current daylight factor in [0, 1].</summary>
        public float Daylight { get; private set; } = 1f;

        /// <summary>Gets darkness factor in [0, 1].</summary>
        public float Darkness => 1f - Daylight;

        /// <summary>Gets whether the city is in night lighting mode.</summary>
        public bool IsNight { get; private set; }

        /// <summary>Gets current phase name.</summary>
        public string PhaseName { get; private set; } = "Day";

        /// <summary>Updates the curve from a time manager.</summary>
        public void Update(TimeManager time)
        {
            if (time == null)
            {
                return;
            }

            Update(time.HourFloat);
        }

        /// <summary>Updates the curve from a fractional hour.</summary>
        public void Update(float hour)
        {
            float h = hour % 24f;
            if (h < 0f)
            {
                h += 24f;
            }

            if (h >= 5f && h < 8f)
            {
                Daylight = (h - 5f) / 3f;
                PhaseName = "Dawn";
            }
            else if (h >= 8f && h < 18f)
            {
                Daylight = 1f;
                PhaseName = "Day";
            }
            else if (h >= 18f && h < 21f)
            {
                Daylight = 1f - (h - 18f) / 3f;
                PhaseName = "Dusk";
            }
            else
            {
                Daylight = 0f;
                PhaseName = "Night";
            }

            Daylight = CityConfig.Clamp(Daylight, 0f, 1f);
            IsNight = Daylight < 0.45f;
        }

        /// <summary>Computes daylight directly for an hour without mutating state.</summary>
        public static float ComputeDaylight(float hour)
        {
            float h = hour % 24f;
            if (h < 0f) h += 24f;
            if (h >= 5f && h < 8f) return (h - 5f) / 3f;
            if (h >= 8f && h < 18f) return 1f;
            if (h >= 18f && h < 21f) return 1f - (h - 18f) / 3f;
            return 0f;
        }
    }
}
