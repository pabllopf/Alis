//  --------------------------------------------------------------------------
//  File:SimWorld.Statuses.cs
//  Alis Sample RTS - status effects, damage over time and vision pulses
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
        /// <summary>
        /// The visibility pulse
        /// </summary>
        private readonly List<VisibilityPulse> _visibilityPulses = new List<VisibilityPulse>();

        /// <summary>Applies or refreshes a timed status on a unit and emits a StatusAppliedEvent.</summary>
        /// <param name="target">Target unit.</param>
        /// <param name="kind">Status kind.</param>
        /// <param name="duration">Duration in seconds.</param>
        /// <param name="magnitude">Status magnitude.</param>
        /// <param name="sourceOwnerId">Owner of the source unit.</param>
        public void ApplyStatus(Unit target, StatusKind kind, float duration, float magnitude, int sourceOwnerId)
        {
            if (target == null || target.IsDead || duration <= 0f)
            {
                return;
            }

            StatusEffect existing = null;
            foreach (StatusEffect status in target.Statuses)
            {
                if (status.Kind == kind)
                {
                    existing = status;
                    break;
                }
            }

            if (existing != null)
            {
                existing.TimeLeft = MathF.Max(existing.TimeLeft, duration);
                existing.Magnitude = MathF.Max(existing.Magnitude, magnitude);
                existing.SourceOwnerId = sourceOwnerId;
            }
            else
            {
                target.Statuses.Add(new StatusEffect { Kind = kind, TimeLeft = duration, Magnitude = magnitude, SourceOwnerId = sourceOwnerId });
            }

            Emit(new StatusAppliedEvent { UnitId = target.Id, Kind = kind, Duration = duration, Magnitude = magnitude, SourceOwnerId = sourceOwnerId });
        }

        /// <summary>True when the unit currently has the given status.</summary>
        /// <param name="unit">Target unit.</param>
        /// <param name="kind">Status kind to check.</param>
        /// <returns>True when active.</returns>
        public bool HasStatus(Unit unit, StatusKind kind) => StatusQueries.Has(unit, kind);

        /// <summary>Gets the strongest active magnitude of a status kind on a unit.</summary>
        /// <param name="unit">Target unit.</param>
        /// <param name="kind">Status kind.</param>
        /// <param name="magnitude">Receives the magnitude.</param>
        /// <returns>True when the status is active.</returns>
        public bool TryGetStatusMagnitude(Unit unit, StatusKind kind, out float magnitude)
            => StatusQueries.TryGetMagnitude(unit, kind, out magnitude);

        /// <summary>Adds a temporary vision pulse for a player.</summary>
        /// <param name="ownerId">Player that sees the pulse area.</param>
        /// <param name="center">Centre in simulation coordinates.</param>
        /// <param name="radius">Vision radius in tiles.</param>
        /// <param name="duration">Duration in simulation seconds.</param>
        public void RevealPulse(int ownerId, Vector2 center, float radius, float duration)
        {
            if (ownerId < 0 || ownerId >= _visibility.Count || radius <= 0f || duration <= 0f)
            {
                return;
            }

            _visibilityPulses.Add(new VisibilityPulse { OwnerId = ownerId, Center = center, Radius = radius, ExpireTime = Time + duration });
        }

        /// <summary>Advances statuses: damage over time, regeneration and expiry.</summary>
        /// <param name="dt">Tick duration in seconds.</param>
        private void UpdateStatuses(float dt)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit.IsDead || unit.Statuses.Count == 0)
                {
                    continue;
                }

                float damage = 0f;
                float regen = 0f;
                for (int s = unit.Statuses.Count - 1; s >= 0; s--)
                {
                    StatusEffect status = unit.Statuses[s];
                    status.TimeLeft -= dt;
                    if (status.Kind == StatusKind.Poison || status.Kind == StatusKind.Burn)
                    {
                        damage += status.Magnitude * dt;
                    }
                    else if (status.Kind == StatusKind.Regen)
                    {
                        regen += status.Magnitude * dt;
                    }

                    if (status.TimeLeft <= 0f)
                    {
                        unit.Statuses.RemoveAt(s);
                    }
                }

                if (regen > 0f)
                {
                    unit.Hp = MathF.Min(unit.MaxHp, unit.Hp + regen);
                }

                if (damage > 0f)
                {
                    unit.Hp = MathF.Max(0f, unit.Hp - damage);
                    if (unit.Hp <= 0f)
                    {
                        KillUnit(unit, null);
                    }
                }
            }
        }
    }
}
