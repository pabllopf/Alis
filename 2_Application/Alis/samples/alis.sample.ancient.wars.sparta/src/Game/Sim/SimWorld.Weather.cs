//  --------------------------------------------------------------------------
//  File:SimWorld.Weather.cs
//  Alis Sample RTS - light 2D weather modifiers and burning-building propagation (F4-82/F5-06)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>
    /// The sim world class
    /// </summary>
    public sealed partial class SimWorld
    {
        /// <summary>
        /// The fire spread timer
        /// </summary>
        private float _fireSpreadTimer;

        /// <summary>Active mission weather: clear, rain, snow or dust.</summary>
        public string Weather => MissionDef?.Weather ?? "clear";

        /// <summary>Normalized wind X used by fire spread and weather particles.</summary>
        public float WindX => MissionDef?.WindX ?? 0f;

        /// <summary>Normalized wind Y used by fire spread and weather particles.</summary>
        public float WindY => MissionDef?.WindY ?? 0f;

        /// <summary>Movement speed multiplier for the active weather.</summary>
        /// <param name="unit">Moving unit.</param>
        /// <returns>Multiplier applied to land speed.</returns>
        public float GetWeatherSpeedMultiplier(Unit unit)
        {
            if (unit != null && unit.Def != null && unit.Def.IsNaval)
            {
                return Weather == "rain" ? 0.95f : 1f;
            }

            switch (Weather)
            {
                case "snow": return 0.9f;
                case "rain": return 0.95f;
                case "dust": return 0.97f;
                default: return 1f;
            }
        }

        /// <summary>Starts or extends a fire on a building.</summary>
        /// <param name="building">Building to ignite.</param>
        /// <param name="seconds">Minimum burn duration.</param>
        public void IgniteBuilding(Building building, float seconds = 4f)
        {
            if (building == null || building.IsDead)
            {
                return;
            }

            building.BurnTime = MathF.Max(building.BurnTime, seconds);
        }

        /// <summary>Puts out an active fire on a building.</summary>
        /// <param name="building">Building to extinguish.</param>
        public void ExtinguishBuilding(Building building)
        {
            if (building != null)
            {
                building.BurnTime = 0f;
            }
        }

        /// <summary>Damages burning buildings over time and spreads fire downwind between wooden structures.</summary>
        /// <param name="dt">Tick duration in seconds.</param>
        private void UpdateFires(float dt)
        {
            _fireSpreadTimer += dt;
            bool spreadTick = _fireSpreadTimer >= 1f;
            if (spreadTick)
            {
                _fireSpreadTimer = 0f;
            }

            for (int i = 0; i < Buildings.Count; i++)
            {
                Building building = Buildings[i];
                if (building.IsDead || building.BurnTime <= 0f)
                {
                    continue;
                }

                building.BurnTime = MathF.Max(0f, building.BurnTime - dt);
                float damagePerSecond = SimConstants.BuildingFireDamagePerSecond;
                if (building.Def != null && building.Def.FireVulnerable)
                {
                    damagePerSecond *= SimConstants.FireVulnerableBurnMultiplier;
                }

                if (Weather == "rain")
                {
                    damagePerSecond *= 0.5f;
                }

                float damage = damagePerSecond * dt;
                building.Hp -= damage;
                if (!building.UnderAttackAlerted && building.OwnerId == HumanPlayerId)
                {
                    building.UnderAttackAlerted = true;
                    AlertAt(building.Center, "alert.building_under_attack", AlertKind.Danger, building.Def.Name);
                }

                if (building.Hp <= 0f)
                {
                    building.Hp = 0f;
                    DestroyBuilding(building, null);
                    continue;
                }

                if (spreadTick && building.Def.FireVulnerable)
                {
                    IgniteNeighbours(building);
                }
            }
        }

        /// <summary>
        /// Ignites the neighbours using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        private void IgniteNeighbours(Building source)
        {
            float windLength = MathF.Sqrt(WindX * WindX + WindY * WindY);
            for (int i = 0; i < Buildings.Count; i++)
            {
                Building other = Buildings[i];
                if (other == source || other.IsDead || other.BurnTime > 0f || !other.Def.FireVulnerable)
                {
                    continue;
                }

                Vector2 delta = other.Center - source.Center;
                float distance = delta.Length();
                if (distance > 1.9f)
                {
                    continue;
                }

                if (windLength > 0.01f && distance > 0.01f)
                {
                    float alignment = (delta.X * WindX + delta.Y * WindY) / (distance * windLength);
                    if (alignment < 0.15f)
                    {
                        continue;
                    }
                }

                other.BurnTime = 4f;
            }
        }
    }
}
