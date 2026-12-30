// --------------------------------------------------------------------------
//  File: LightingSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - night ambient lighting, lamps and windows
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Computes night darkness, illuminated windows and street lamp states compatible with UiBatch rendering.</summary>
    public sealed class LightingSystem
    {
        /// <summary>
        /// Gets or sets the value of the is night
        /// </summary>
        public bool IsNight { get; private set; }
        /// <summary>
        /// Gets or sets the value of the ambient alpha
        /// </summary>
        public float AmbientAlpha { get; private set; }
        /// <summary>
        /// Gets or sets the value of the daylight
        /// </summary>
        public float Daylight { get; private set; } = 1f;
        /// <summary>
        /// Gets or sets the value of the lit window count
        /// </summary>
        public int LitWindowCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the lit lamp count
        /// </summary>
        public int LitLampCount { get; private set; }

        /// <summary>Updates lighting state from time, day/night, weather and buildings.</summary>
        public void Update(CityGame game)
        {
            if (game == null || game.Time == null || game.DayNight == null)
            {
                return;
            }

            DayNightCycle cycle = game.DayNight;
            cycle.Update(game.Time);
            Daylight = cycle.Daylight;
            IsNight = cycle.IsNight || game.Time.Hour >= 19 || game.Time.Hour < 6;
            float weatherDarkness = game.Weather != null ? game.Weather.FogAlpha * 0.6f : 0f;
            AmbientAlpha = CityConfig.Clamp((1f - Daylight) * 0.62f + weatherDarkness, 0f, 0.82f);
            LitWindowCount = 0;
            LitLampCount = 0;
            if (game.Buildings == null)
            {
                return;
            }

            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.Enabled || b.State != BuildingState.Normal)
                {
                    continue;
                }

                if (IsLampLit(b))
                {
                    LitLampCount++;
                }

                if (IsWindowLit(b))
                {
                    LitWindowCount++;
                }
            }
        }

        /// <summary>Returns whether a street lamp building is lit.</summary>
        public bool IsLampLit(Building building)
        {
            if (!IsNight || building == null || !building.Enabled || building.State != BuildingState.Normal)
            {
                return false;
            }

            if (!string.Equals(building.DefinitionId, "LAMP", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return !building.Definition.RequiresPower || building.PowerState == PowerState.Powered ||
                   building.PowerState == PowerState.Overloaded;
        }

        /// <summary>Returns whether a building has lit windows at night.</summary>
        public bool IsWindowLit(Building building)
        {
            if (!IsNight || building == null || !building.Enabled || building.State != BuildingState.Normal ||
                building.Definition.IsWaterPipe || building.Definition.IsDecoration)
            {
                return false;
            }

            if (building.Definition.Category == BuildingCategory.Services &&
                (building.DefinitionId == "PARK" || building.DefinitionId == "PLAYGROUND" ||
                 building.DefinitionId == "LARGE_PARK" || building.DefinitionId == "BOTANICAL_GARDEN"))
            {
                return false;
            }

            return !building.Definition.RequiresPower || building.PowerState == PowerState.Powered ||
                   building.PowerState == PowerState.Overloaded;
        }

        /// <summary>Gets a night window/light intensity 0..1 for rendering.</summary>
        public float GetLightIntensity(Building building)
        {
            if (IsLampLit(building))
            {
                return 1f;
            }

            if (IsWindowLit(building))
            {
                return 0.65f + 0.25f * (float)Math.Sin(building.Id * 1.7f);
            }

            return 0f;
        }
    }
}
