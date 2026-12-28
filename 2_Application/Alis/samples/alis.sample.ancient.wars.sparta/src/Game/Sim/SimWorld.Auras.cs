//  --------------------------------------------------------------------------
//  File:SimWorld.Auras.cs
//  Alis Sample RTS - building auras: sanctuary boosts/healing and obelisk slow
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>
    /// The sim world class
    /// </summary>
    public sealed partial class SimWorld
    {
        /// <summary>Heals allied units inside completed buildings with a healing aura.</summary>
        /// <param name="dt">Tick duration in seconds.</param>
        private void UpdateBuildingAuras(float dt)
        {
            for (int i = 0; i < Buildings.Count; i++)
            {
                Building building = Buildings[i];
                if (building.IsDead || !building.Complete || building.Def == null || building.Def.AuraHealPerSecond <= 0f || building.Def.AuraRadius <= 0f)
                {
                    continue;
                }

                float radiusSq = building.Def.AuraRadius * building.Def.AuraRadius;
                float amount = building.Def.AuraHealPerSecond * dt;
                for (int j = 0; j < Units.Count; j++)
                {
                    Unit unit = Units[j];
                    if (unit.IsDead || !AreAllied(unit.OwnerId, building.OwnerId) || unit.Hp >= unit.MaxHp)
                    {
                        continue;
                    }

                    if (Vector2.DistanceSquared(unit.Pos, building.Center) <= radiusSq)
                    {
                        unit.Hp = MathF.Min(unit.MaxHp, unit.Hp + amount);
                    }
                }
            }
        }

        /// <summary>Heals allied units inside deployed field healing camps and expires finished camps.</summary>
        /// <param name="dt">Tick duration in seconds.</param>
        private void UpdateHealingZones(float dt)
        {
            for (int i = HealingZones.Count - 1; i >= 0; i--)
            {
                HealingZone zone = HealingZones[i];
                zone.TimeLeft -= dt;
                if (zone.TimeLeft <= 0f)
                {
                    HealingZones.RemoveAt(i);
                    continue;
                }

                float radiusSq = zone.Radius * zone.Radius;
                float amount = zone.HealPerSecond * dt;
                for (int j = 0; j < Units.Count; j++)
                {
                    Unit unit = Units[j];
                    if (unit.IsDead || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0 || !AreAllied(unit.OwnerId, zone.OwnerId) ||
                        unit.Hp >= unit.MaxHp)
                    {
                        continue;
                    }

                    if (Vector2.DistanceSquared(unit.Pos, zone.Pos) <= radiusSq)
                    {
                        unit.Hp = MathF.Min(unit.MaxHp, unit.Hp + amount);
                    }
                }
            }
        }

        /// <summary>Strongest slowing aura on a unit from completed enemy buildings such as the obelisk.</summary>
        /// <param name="unit">Moving unit.</param>
        /// <returns>Slow fraction in [0, 0.75].</returns>
        public float GetEnemyBuildingSlow(Unit unit)
        {
            if (unit == null || unit.IsDead)
            {
                return 0f;
            }

            float slow = 0f;
            for (int i = 0; i < Buildings.Count; i++)
            {
                Building building = Buildings[i];
                if (building.IsDead || !building.Complete || AreAllied(building.OwnerId, unit.OwnerId) || building.Def == null ||
                    building.Def.AuraEnemySlow <= 0f || building.Def.AuraRadius <= 0f)
                {
                    continue;
                }

                if (Vector2.DistanceSquared(unit.Pos, building.Center) <= building.Def.AuraRadius * building.Def.AuraRadius &&
                    building.Def.AuraEnemySlow > slow)
                {
                    slow = building.Def.AuraEnemySlow;
                }
            }

            return SimMath.Clamp(slow, 0f, 0.75f);
        }
    }
}
