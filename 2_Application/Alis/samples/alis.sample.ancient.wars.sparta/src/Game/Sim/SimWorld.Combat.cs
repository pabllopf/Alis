//  --------------------------------------------------------------------------
//  File:SimWorld.Combat.cs
//  Alis Sample RTS - target acquisition, stances, attacks, hero XP and deaths
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>
    /// The sim world class
    /// </summary>
    public sealed partial class SimWorld
    {
        /// <summary>
        /// The hero xp thresholds
        /// </summary>
        private static readonly float[] HeroXpThresholds = { 0f, 100f, 250f, 450f, 700f, 1000f };
        /// <summary>
        /// The veteran xp thresholds
        /// </summary>
        private static readonly float[] VeteranXpThresholds = { 0f, 80f, 220f };

        /// <summary>Advances cooldowns, acquisition, attacks, buffs and death cleanup.</summary>
        private void UpdateCombat(float dt)
        {
            RefreshCombatCaches();
            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit.IsDead)
                {
                    continue;
                }

                unit.AttackCooldown = MathF.Max(0f, unit.AttackCooldown - dt);
                unit.AttackTimer = MathF.Max(0f, unit.AttackTimer - dt);
                unit.AbilityCooldownLeft = MathF.Max(0f, unit.AbilityCooldownLeft - dt);
                unit.RetaliateTimer = MathF.Max(0f, unit.RetaliateTimer - dt);
            }

            for (int i = 0; i < Units.Count; i++)
            {
                Unit unit = Units[i];
                if (unit.IsDead || !unit.Def.IsMilitary || !CanUnitAct(unit))
                {
                    continue;
                }

                // Blinded units cannot attack or acquire targets.
                if (HasStatus(unit, StatusKind.Blindness))
                {
                    continue;
                }

                // Units busy with a non-combat order never auto-engage.
                if (unit.Order == UnitOrder.Gather || unit.Order == UnitOrder.Build ||
                    unit.Order == UnitOrder.Salvage || unit.Order == UnitOrder.Work)
                {
                    continue;
                }

                if (unit.TargetId >= 0)
                {
                    UpdateEngagement(unit, dt);
                    continue;
                }

                if (unit.Order == UnitOrder.Attack)
                {
                    // Attack order without a valid target: forget it and fall back to idle behaviour.
                    unit.Order = UnitOrder.None;
                    unit.State = UnitState.Idle;
                }

                bool canAcquire = unit.Order == UnitOrder.None || (unit.Order == UnitOrder.AttackMove && unit.State == UnitState.Moving);
                if (!canAcquire)
                {
                    continue;
                }

                if (unit.AttackTimer > 0f)
                {
                    continue;
                }

                unit.AttackTimer = 0.2f;
                int targetId = FindAutoTarget(unit);
                if (targetId >= 0)
                {
                    Engage(unit, targetId, unit.Order == UnitOrder.AttackMove);
                }
            }

            UpdateTowers(dt);
        }

        /// <summary>Starts engaging a target: remembers it and begins chasing/attacking immediately.</summary>
        private void Engage(Unit unit, int targetId, bool fromAttackMove)
        {
            unit.TargetId = targetId;
            unit.AttackTimer = 0f;
            UpdateEngagement(unit, 0f);
        }

        /// <summary>Chases or attacks the current target according to weapon range, stance and order.</summary>
        private void UpdateEngagement(Unit unit, float dt)
        {
            int targetId = unit.TargetId;
            if (!TryGetEntity(targetId, out Vector2 targetPos, out float targetRadius, out int targetOwner, out bool targetIsBuilding) ||
                AreAllied(targetOwner, unit.OwnerId))
            {
                ReleaseTarget(unit);
                return;
            }

            float centerDistance = Vector2.Distance(unit.Pos, targetPos);
            float gap = MathF.Max(0f, centerDistance - targetRadius - SimConstants.UnitRadius * 0.5f);
            EquipmentDef weapon = PickWeapon(unit, gap);
            bool inRange = gap <= weapon.Range + SimConstants.RangeTolerance;

            // Stance leash for targets acquired automatically (no explicit attack order).
            bool explicitAttack = unit.Order == UnitOrder.Attack;
            if (!explicitAttack && unit.Stance == Stance.Defensive && unit.HasAnchor &&
                Vector2.Distance(unit.Pos, unit.Anchor) > SimConstants.DefensiveLeash)
            {
                ReleaseTarget(unit);
                unit.Order = UnitOrder.Move;
                unit.State = UnitState.Moving;
                RequestMoveTo(unit, unit.Anchor);
                return;
            }

            if (!inRange)
            {
                // Do not move: the unit either holds ground, is passive, or is in a formation move.
                bool canChase = explicitAttack || unit.Stance == Stance.Aggressive ||
                                (unit.Stance == Stance.Defensive && unit.HasAnchor &&
                                 Vector2.Distance(unit.Pos, unit.Anchor) <= SimConstants.DefensiveLeash);
                if (!canChase)
                {
                    if (!explicitAttack)
                    {
                        ReleaseTarget(unit);
                    }

                    return;
                }

                unit.State = UnitState.Moving;

                if (unit.AttackTimer <= 0f)
                {
                    unit.AttackTimer = 0.3f;
                    Vector2 direction = centerDistance > 0.001f ? (unit.Pos - targetPos) / centerDistance : new Vector2(1f, 0f);
                    float standOff = targetRadius + MathF.Max(weapon.Range * 0.75f, 0.35f);
                    Vector2 chasePoint = targetPos + direction * standOff;
                    RequestMoveTo(unit, chasePoint);
                }

                return;
            }

            // In range: stop moving and face the target.
            if (unit.State == UnitState.Moving)
            {
                unit.State = UnitState.Attacking;
                unit.HasPath = false;
                unit.Path = null;
                unit.DirectMove = false;
                unit.PathPending = false;
                Pathfinder.Cancel(unit.Id);
            }
            else if (unit.State == UnitState.Idle)
            {
                unit.State = UnitState.Attacking;
            }

            Vector2 toTarget = targetPos - unit.Pos;
            if (toTarget.LengthSquared() > 0.0001f)
            {
                unit.Facing = MathF.Atan2(toTarget.Y, toTarget.X);
            }

            if (unit.AttackCooldown > 0f || dt <= 0f)
            {
                return;
            }

            if (!targetIsBuilding && TryGetUnit(targetId, out Unit capturable) && !AreAllied(capturable.OwnerId, unit.OwnerId) &&
                CanBeCaptured(capturable) && (capturable.Def.NeedsCrew || unit.Def.IsWorker))
            {
                CaptureUnit(capturable, unit.OwnerId, unit);
                return;
            }

            ExecuteAttack(unit, weapon, targetId, targetIsBuilding, targetPos);
        }

        /// <summary>Forgets the current target and resumes the previous order when needed.</summary>
        private void ReleaseTarget(Unit unit)
        {
            unit.TargetId = -1;
            unit.AttackTimer = 0.2f;
            if (unit.Order == UnitOrder.Attack)
            {
                unit.Order = UnitOrder.None;
                unit.State = UnitState.Idle;
            }
            else if (unit.Order == UnitOrder.AttackMove)
            {
                unit.State = UnitState.Moving;
                RequestMoveTo(unit, unit.Destination);
            }
            else if (unit.State == UnitState.Attacking)
            {
                unit.State = UnitState.Idle;
            }
        }

        /// <summary>Resolves one attack: damage, events, experience, deaths and corpse creation.</summary>
        private void ExecuteAttack(Unit attacker, EquipmentDef weapon, int targetId, bool targetIsBuilding, Vector2 targetPos)
        {
            if (attacker.Def.WoodPerShot > 0)
            {
                PlayerState shooter = Player(attacker.OwnerId);
                if (shooter.Wood < attacker.Def.WoodPerShot)
                {
                    attacker.AttackCooldown = 0.5f;
                    return;
                }

                shooter.Wood = MathF.Max(0f, shooter.Wood - attacker.Def.WoodPerShot);
            }

            attacker.AttackCooldown = MathF.Max(0.2f, weapon.Cooldown * GetUnitLoadCooldownMultiplier(attacker));
            attacker.AttackWindup = 0.28f;

            if (targetIsBuilding)
            {
                if (!TryGetBuilding(targetId, out Building building))
                {
                    return;
                }

                float damage = ComputeDamageAgainstBuilding(attacker, weapon, building);
                building.Hp -= damage;
                IgniteBuilding(building, SimConstants.TorchBurnSeconds);
                bool destroyed = building.Hp <= 0f;
                if (!building.UnderAttackAlerted && building.OwnerId == HumanPlayerId)
                {
                    building.UnderAttackAlerted = true;
                    AlertAt(building.Center, "alert.building_under_attack", AlertKind.Danger, building.Def.Name);
                }

                Emit(new AttackEvent
                {
                    AttackerId = attacker.Id,
                    AttackerOwnerId = attacker.OwnerId,
                    From = attacker.Pos,
                    To = targetPos,
                    Ranged = weapon.Ranged,
                    Damage = damage,
                    Killed = destroyed,
                    TargetIsBuilding = true,
                    Torch = true,
                    TargetId = building.Id,
                    DamageType = weapon.DamageType
                });

                if (attacker.Def.IsHero)
                {
                    GrantHeroXp(attacker, damage * 0.4f);
                }

                if (attacker.Def.SplashDamage > 0f && attacker.Def.SplashRadius > 0f)
                {
                    ApplyAreaDamage(targetPos, attacker.Def.SplashRadius, attacker.Def.SplashDamage, attacker.OwnerId, attacker, affectAll: true, excludeUnitId: -1);
                }

                if (destroyed)
                {
                    DestroyBuilding(building, attacker);
                    ReleaseTarget(attacker);
                }

                return;
            }

            if (!TryGetUnit(targetId, out Unit target))
            {
                return;
            }

            if (attacker.Def.IsNaval && target.Def.IsNaval && TryBoardShip(attacker, target))
            {
                ReleaseTarget(attacker);
                return;
            }

            float dealt = ComputeDamageAgainstUnit(attacker, weapon, target);
            if (attacker.Def.ChargeDamage > 0f && attacker.ChargeTravel >= 1.0f)
            {
                float chargeLoad = 1f + 0.25f * attacker.PassengerLoadFraction;
                dealt += MathF.Max(1f, attacker.Def.ChargeDamage * GetUnitLoadDamageMultiplier(attacker) * chargeLoad *
                                       (1f - GetUnitArmor(target)));
                attacker.ChargeTravel = 0f;
            }

            target.Hp -= dealt;
            target.HitFlash = 0.18f;
            target.LastAttackerId = attacker.Id;
            target.RetaliateTimer = 8f;
            bool killed = target.Hp <= 0f;

            Emit(new AttackEvent
            {
                AttackerId = attacker.Id,
                AttackerOwnerId = attacker.OwnerId,
                From = attacker.Pos,
                To = target.Pos,
                Ranged = weapon.Ranged,
                Damage = dealt,
                Killed = killed,
                TargetIsBuilding = false,
                TargetIsHero = target.Def.IsHero,
                TargetId = target.Id,
                DamageType = weapon.DamageType
            });

            if (attacker.Def.IsHero)
            {
                GrantHeroXp(attacker, dealt * 0.6f + (killed ? 25f : 0f));
            }
            else if (IsVeteranCandidate(attacker.Def))
            {
                GrantVeterancyXp(attacker, dealt * 0.3f + (killed ? 12f : 0f));
            }

            if (attacker.Def.SplashDamage > 0f && attacker.Def.SplashRadius > 0f)
            {
                ApplyAreaDamage(target.Pos, attacker.Def.SplashRadius, attacker.Def.SplashDamage, attacker.OwnerId, attacker, affectAll: true, excludeUnitId: target.Id);
            }

            // A passive unit retaliates against whoever attacked it.
            if (target.IsCombatant && !target.IsRetraining && target.TargetId < 0 && target.Order == UnitOrder.None &&
                target.Stance == Stance.Passive && target.RetaliateTimer > 0f)
            {
                target.TargetId = attacker.Id;
                target.AttackTimer = 0f;
            }

            if (killed)
            {
                KillUnit(target, attacker);
                if (attacker.TargetId == targetId)
                {
                    ReleaseTarget(attacker);
                }
            }
        }

        /// <summary>Returns the hero skills that are available to choose right now.</summary>
        /// <param name="hero">Hero unit.</param>
        /// <returns>Available skill definitions (empty when no skill pick is pending).</returns>
        public List<HeroSkillDef> GetHeroSkillChoices(Unit hero)
        {
            List<HeroSkillDef> choices = new List<HeroSkillDef>();
            if (hero == null || hero.Def == null || !hero.Def.IsHero || hero.PendingSkillPicks <= 0)
            {
                return choices;
            }

            foreach (HeroSkillDef skill in hero.Def.HeroSkills)
            {
                if (skill.Level <= hero.Level && !hero.LearnedHeroSkills.Contains(skill.Id))
                {
                    choices.Add(skill);
                }
            }

            return choices;
        }

        /// <summary>Adds experience to a hero and applies level ups and pending skill picks.</summary>
        public void GrantHeroXp(Unit hero, float amount)
        {
            if (!hero.Def.IsHero || amount <= 0f)
            {
                return;
            }

            hero.Xp += amount;
            while (hero.Level < HeroXpThresholds.Length && hero.Xp >= HeroXpThresholds[hero.Level])
            {
                hero.Level++;
                hero.MaxHp += 30f;
                hero.Hp = MathF.Min(hero.MaxHp, hero.Hp + 60f);
                int availableSkills = 0;
                foreach (HeroSkillDef skill in hero.Def.HeroSkills ?? new List<HeroSkillDef>())
                {
                    if (skill.Level <= hero.Level && !hero.LearnedHeroSkills.Contains(skill.Id))
                    {
                        availableSkills++;
                    }
                }

                if (hero.PendingSkillPicks < availableSkills)
                {
                    hero.PendingSkillPicks++;
                }

                if (hero.OwnerId == HumanPlayerId)
                {
                    Alert("alert.hero_level_up", AlertKind.Success, hero.Def.Name, hero.Level);
                }
            }
        }

        /// <summary>True for ordinary warrior classes that can earn the three veterancy ranks.</summary>
        /// <param name="def">Unit definition.</param>
        /// <returns>True for light, medium and heavy warriors.</returns>
        public static bool IsVeteranCandidate(UnitDef def)
        {
            return def != null && (def.Class == "light" || def.Class == "medium" || def.Class == "heavy");
        }

        /// <summary>Adds experience to an ordinary warrior and applies up to three veteran ranks.</summary>
        /// <param name="unit">Warrior unit.</param>
        /// <param name="amount">Experience gained.</param>
        public void GrantVeterancyXp(Unit unit, float amount)
        {
            if (unit == null || unit.IsDead || unit.Def.IsHero || !IsVeteranCandidate(unit.Def) || amount <= 0f)
            {
                return;
            }

            unit.VeterancyXp += amount;
            while (unit.VeteranLevel < VeteranXpThresholds.Length && unit.VeterancyXp >= VeteranXpThresholds[unit.VeteranLevel])
            {
                unit.VeteranLevel++;
                float maxHpGain = unit.MaxHp * 0.08f;
                unit.MaxHp += maxHpGain;
                unit.Hp = MathF.Min(unit.MaxHp, unit.Hp + maxHpGain);
                if (unit.OwnerId == HumanPlayerId)
                {
                    Alert("alert.veteran_promoted", AlertKind.Success, unit.Def.Name, unit.VeteranLevel);
                }
            }
        }

        /// <summary>Finds the best auto-acquisition target for a unit within its sight.</summary>
        private int FindAutoTarget(Unit unit)
        {
            int targetId = -1;

            if (unit.Stance == Stance.Passive)
            {
                if (unit.RetaliateTimer > 0f && unit.LastAttackerId >= 0 &&
                    TryGetEntity(unit.LastAttackerId, out Vector2 attackerPos, out _, out int attackerOwner, out _) &&
                    !AreAllied(attackerOwner, unit.OwnerId) && Vector2.Distance(attackerPos, unit.Pos) <= 12f &&
                    IsPositionVisibleTo(attackerPos, unit.OwnerId))
                {
                    return unit.LastAttackerId;
                }

                return -1;
            }

            float sight = unit.Def.Sight;
            bool siege = unit.Def.Class == "siege";
            float bestDistanceSq = float.MaxValue;

            if (siege)
            {
                // Siege units prefer buildings.
                foreach (Building building in Buildings)
                {
                    if (building.IsDead || AreAllied(building.OwnerId, unit.OwnerId) || !IsBuildingVisibleTo(building, unit.OwnerId)) continue;
                    float distance = Vector2.Distance(building.Center, unit.Pos) - MathF.Max(building.Width, building.Height) * 0.5f;
                    if (distance <= sight && distance * distance < bestDistanceSq)
                    {
                        bestDistanceSq = distance * distance;
                        targetId = building.Id;
                    }
                }

                if (targetId >= 0)
                {
                    return targetId;
                }
            }

            if (Physics != null)
            {
                Physics.QueryUnits(unit.Pos, sight, _queryScratch);
                for (int k = 0; k < _queryScratch.Count; k++)
                {
                    if (!UnitsById.TryGetValue(_queryScratch[k], out Unit other) || other.IsDead || other.BoardedIn >= 0 ||
                        other.CrewOf >= 0 || other.GarrisonBuildingId >= 0 || AreAllied(other.OwnerId, unit.OwnerId) || !IsUnitVisibleTo(other, unit.OwnerId))
                    {
                        continue;
                    }

                    float distanceSq = Vector2.DistanceSquared(other.Pos, unit.Pos);
                    if (distanceSq <= sight * sight && (distanceSq < bestDistanceSq || (distanceSq == bestDistanceSq && targetId >= 0 && other.Id < targetId)))
                    {
                        bestDistanceSq = distanceSq;
                        targetId = other.Id;
                    }
                }
            }
            else
            {
                foreach (Unit other in Units)
                {
                    if (other.IsDead || other.BoardedIn >= 0 || other.CrewOf >= 0 || other.GarrisonBuildingId >= 0 || AreAllied(other.OwnerId, unit.OwnerId) ||
                        !IsUnitVisibleTo(other, unit.OwnerId)) continue;
                    float distanceSq = Vector2.DistanceSquared(other.Pos, unit.Pos);
                    if (distanceSq <= sight * sight && (distanceSq < bestDistanceSq || (distanceSq == bestDistanceSq && targetId >= 0 && other.Id < targetId)))
                    {
                        bestDistanceSq = distanceSq;
                        targetId = other.Id;
                    }
                }
            }

            if (targetId < 0)
            {
                foreach (Building building in Buildings)
                {
                    if (building.IsDead || AreAllied(building.OwnerId, unit.OwnerId) || !IsBuildingVisibleTo(building, unit.OwnerId)) continue;
                    float distance = Vector2.Distance(building.Center, unit.Pos) - MathF.Max(building.Width, building.Height) * 0.5f;
                    float effective = MathF.Max(0.1f, distance);
                    if (distance <= sight && effective * effective < bestDistanceSq)
                    {
                        bestDistanceSq = effective * effective;
                        targetId = building.Id;
                    }
                }
            }

            return targetId;
        }

        /// <summary>Kills a unit, drops its corpse and notifies listeners.</summary>
        private void KillUnit(Unit victim, Unit killer)
        {
            if (victim.IsDead)
            {
                return;
            }

            victim.IsDead = true;
            victim.Hp = 0f;
            victim.State = UnitState.Dead;
            victim.TargetId = -1;
            victim.IsRetraining = false;
            victim.RetrainRemaining = 0f;
            victim.RetrainTotal = 0f;
            victim.RetrainBuildingId = -1;
            victim.RetrainLoadout = new Loadout(string.Empty, string.Empty, string.Empty);
            Physics?.RemoveUnit(victim.Id);
            if (victim.BoardedIn >= 0)
            {
                if (TryGetUnit(victim.BoardedIn, out Unit carrying))
                {
                    carrying.Passengers.Remove(victim.Id);
                }

                victim.BoardedIn = -1;
            }

            if (victim.CrewOf >= 0)
            {
                if (TryGetUnit(victim.CrewOf, out Unit crewed))
                {
                    crewed.CrewUnitIds.Remove(victim.Id);
                }

                victim.CrewOf = -1;
            }

            if (victim.GarrisonBuildingId >= 0)
            {
                if (TryGetBuilding(victim.GarrisonBuildingId, out Building tower))
                {
                    tower.Garrison.Remove(victim.Id);
                }

                victim.GarrisonBuildingId = -1;
            }

            if (victim.Def.IsHero && victim.OwnerId >= 0 && victim.OwnerId < Players.Count && Players[victim.OwnerId] != null)
            {
                Players[victim.OwnerId].FallenHeroes.Add(victim.DefId);
            }

            string deathKey = victim.OwnerId + ":" + victim.DefId;
            UnitDeaths[deathKey] = UnitDeaths.TryGetValue(deathKey, out int deathCount) ? deathCount + 1 : 1;
            if (victim.WorkBuildingId >= 0 && TryGetBuilding(victim.WorkBuildingId, out Building work))
            {
                work.Workers.Remove(victim.Id);
            }

            Emit(new UnitDiedEvent
            {
                UnitId = victim.Id,
                DefId = victim.DefId,
                OwnerId = victim.OwnerId,
                Pos = victim.Pos,
                WasHero = victim.Def.IsHero
            });

            if (victim.Def.IsHero && victim.OwnerId == HumanPlayerId)
            {
                AlertAt(victim.Pos, "alert.hero_fallen", AlertKind.Danger, victim.Def.Name);
            }

            // Passengers and crew die with the transport or machine that carried them.
            if (victim.Passengers.Count > 0)
            {
                int[] passengerIds = victim.Passengers.ToArray();
                victim.Passengers.Clear();
                for (int i = 0; i < passengerIds.Length; i++)
                {
                    if (TryGetUnit(passengerIds[i], out Unit passenger))
                    {
                        passenger.BoardedIn = -1;
                        passenger.Pos = victim.Pos;
                        KillUnit(passenger, killer);
                    }
                }
            }

            if (victim.CrewUnitIds.Count > 0)
            {
                int[] crewIds = victim.CrewUnitIds.ToArray();
                victim.CrewUnitIds.Clear();
                for (int i = 0; i < crewIds.Length; i++)
                {
                    if (TryGetUnit(crewIds[i], out Unit operatorUnit))
                    {
                        operatorUnit.CrewOf = -1;
                        KillUnit(operatorUnit, killer);
                    }
                }
            }

            if (victim.Def.DeathSplashDamage > 0f && victim.Def.DeathSplashRadius > 0f)
            {
                ApplyAreaDamage(victim.Pos, victim.Def.DeathSplashRadius, victim.Def.DeathSplashDamage, victim.OwnerId, null, affectAll: true, excludeUnitId: victim.Id);
            }

            bool hasLoot = !victim.IsWorker && victim.Def.Class != "siege";
            if (hasLoot)
            {
                Corpse corpse = new Corpse
                {
                    Id = NextId(),
                    Pos = victim.Pos,
                    VictimOwnerId = victim.OwnerId,
                    Loadout = victim.Loadout,
                    TimeLeft = SimConstants.CorpseDecaySeconds
                };
                Corpses.Add(corpse);
                CorpsesById[corpse.Id] = corpse;
                Emit(new CorpseSpawnedEvent { CorpseId = corpse.Id, Pos = corpse.Pos });
            }
        }

        /// <summary>Destroys a building, frees its footprint and releases its workers.</summary>
        private void DestroyBuilding(Building building, Unit attacker)
        {
            if (building.IsDead)
            {
                return;
            }

            building.IsDead = true;
            building.Hp = 0f;
            Map.UnregisterBuilding(building.Col, building.Row, building.Width, building.Height);
            Physics?.RemoveBuilding(building.Id);
            if (building.Garrison.Count > 0)
            {
                ReleaseGarrison(building);
            }
            string destructionKey = building.OwnerId + ":" + building.DefId;
            BuildingDestructions[destructionKey] = BuildingDestructions.TryGetValue(destructionKey, out int destroyedCount) ? destroyedCount + 1 : 1;

            if (building.Def.RequiresGoldNode && building.GoldNodeId >= 0 && NodesById.TryGetValue(building.GoldNodeId, out ResourceNode node))
            {
                node.Covered = false;
                Map.SetNode(node.Col, node.Row, node.Id);
                Physics?.AddNode(node);
            }

            foreach (int workerId in building.Workers)
            {
                if (TryGetUnit(workerId, out Unit worker))
                {
                    worker.WorkBuildingId = -1;
                    worker.Order = UnitOrder.None;
                    worker.TargetId = -1;
                    worker.State = UnitState.Idle;
                }
            }

            building.Workers.Clear();
            building.Queue.Clear();

            Emit(new BuildingDestroyedEvent
            {
                BuildingId = building.Id,
                DefId = building.DefId,
                OwnerId = building.OwnerId,
                Center = building.Center,
                Width = building.Width,
                Height = building.Height
            });

            if (building.OwnerId == HumanPlayerId)
            {
                AlertAt(building.Center, "alert.building_destroyed", AlertKind.Danger, building.Def.Name);
            }
            else if (attacker != null && attacker.OwnerId == HumanPlayerId)
            {
                AlertAt(building.Center, "alert.enemy_building_destroyed", AlertKind.Success, building.Def.Name);
            }
        }

        /// <summary>Removes dead units, destroyed buildings, expired corpses and depleted nodes.</summary>
        private void CleanupDead()
        {
            for (int i = Units.Count - 1; i >= 0; i--)
            {
                Unit unit = Units[i];
                if (!unit.IsDead)
                {
                    continue;
                }

                Units.RemoveAt(i);
                UnitsById.Remove(unit.Id);
                Pathfinder.Cancel(unit.Id);
            }

            for (int i = Buildings.Count - 1; i >= 0; i--)
            {
                Building building = Buildings[i];
                if (!building.IsDead)
                {
                    continue;
                }

                Buildings.RemoveAt(i);
                BuildingsById.Remove(building.Id);
            }

            float dt = Delta;
            for (int i = Corpses.Count - 1; i >= 0; i--)
            {
                Corpse corpse = Corpses[i];
                if (corpse.Removed)
                {
                    Corpses.RemoveAt(i);
                    CorpsesById.Remove(corpse.Id);
                    continue;
                }

                // Decay only advances on ticks where cleanup runs once; Step passes the tick delta.
                corpse.TimeLeft -= dt;
                if (corpse.TimeLeft <= 0f)
                {
                    corpse.Removed = true;
                    Corpses.RemoveAt(i);
                    CorpsesById.Remove(corpse.Id);
                }
            }

            for (int i = Nodes.Count - 1; i >= 0; i--)
            {
                ResourceNode node = Nodes[i];
                if (node.Depleted)
                {
                    Nodes.RemoveAt(i);
                    NodesById.Remove(node.Id);
                }
            }
        }
    }
}
