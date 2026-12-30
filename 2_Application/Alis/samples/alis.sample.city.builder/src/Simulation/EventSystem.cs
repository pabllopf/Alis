// --------------------------------------------------------------------------
//  File: EventSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - positive/negative city events and modifiers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Metadata and activation conditions for one event type.</summary>
    public sealed class CityEventDefinition
    {
        /// <summary>
        /// Gets or sets the value of the kind
        /// </summary>
        public CityEventKind Kind { get; set; }
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the is positive
        /// </summary>
        public bool IsPositive { get; set; }
        /// <summary>
        /// Gets or sets the value of the duration minutes
        /// </summary>
        public float DurationMinutes { get; set; } = 180f;
        /// <summary>
        /// Gets or sets the value of the probability weight
        /// </summary>
        public float ProbabilityWeight { get; set; } = 1f;
        /// <summary>
        /// Gets or sets the value of the condition description
        /// </summary>
        public string ConditionDescription { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the description
        /// </summary>
        public string Description { get; set; } = string.Empty;
    }

    /// <summary>Active event instance with remaining duration.</summary>
    public sealed class CityEventInstance
    {
        /// <summary>
        /// Gets or sets the value of the kind
        /// </summary>
        public CityEventKind Kind { get; set; }
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the is positive
        /// </summary>
        public bool IsPositive { get; set; }
        /// <summary>
        /// Gets or sets the value of the duration minutes
        /// </summary>
        public float DurationMinutes { get; set; }
        /// <summary>
        /// Gets or sets the value of the remaining minutes
        /// </summary>
        public float RemainingMinutes { get; set; }
        /// <summary>
        /// Gets or sets the value of the description
        /// </summary>
        public string Description { get; set; } = string.Empty;
    }

    /// <summary>Triggers, resolves and expires city events, exposing modifier properties used by simulation systems.</summary>
    public sealed class EventSystem
    {
        /// <summary>
        /// The city event instance
        /// </summary>
        private readonly List<CityEventInstance> _active = new List<CityEventInstance>();
        /// <summary>
        /// The city event definition
        /// </summary>
        private readonly Dictionary<CityEventKind, CityEventDefinition> _definitions =
            new Dictionary<CityEventKind, CityEventDefinition>();
        /// <summary>
        /// The city random
        /// </summary>
        private CityRandom _random = new CityRandom(9901);
        /// <summary>
        /// The roll timer
        /// </summary>
        private float _rollTimer;

        /// <summary>
        /// Initializes a new instance of the <see cref="EventSystem"/> class
        /// </summary>
        public EventSystem()
        {
            BuildDefinitions();
        }

        /// <summary>
        /// Gets the value of the active events
        /// </summary>
        public IReadOnlyList<CityEventInstance> ActiveEvents => _active;
        /// <summary>
        /// Gets the value of the definitions
        /// </summary>
        public IReadOnlyDictionary<CityEventKind, CityEventDefinition> Definitions => _definitions;
        /// <summary>
        /// Gets or sets the value of the auto events enabled
        /// </summary>
        public bool AutoEventsEnabled { get; set; } = true;
        /// <summary>
        /// Gets or sets the value of the random state
        /// </summary>
        public uint RandomState { get => _random.State; set => _random.State = value; }
        /// <summary>
        /// Gets or sets the value of the total triggered
        /// </summary>
        public int TotalTriggered { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last event kind
        /// </summary>
        public CityEventKind? LastEventKind { get; private set; }
        /// <summary>
        /// Gets the value of the roll timer
        /// </summary>
        public float RollTimer => _rollTimer;

        /// <summary>Restores event counters and roll timer loaded from a save.</summary>
        public void RestoreCounters(int totalTriggered, CityEventKind? lastEventKind, float rollTimer)
        {
            TotalTriggered = Math.Max(0, totalTriggered);
            LastEventKind = lastEventKind;
            _rollTimer = Math.Max(0f, rollTimer);
        }

        /// <summary>
        /// Gets the value of the income multiplier
        /// </summary>
        public float IncomeMultiplier =>
            IsActive(CityEventKind.EconomicGrowth) ? 1.2f :
            IsActive(CityEventKind.EconomicCrisis) ? 0.75f : 1f;

        /// <summary>
        /// Gets the value of the commercial income multiplier
        /// </summary>
        public float CommercialIncomeMultiplier =>
            IsActive(CityEventKind.CommercialFair) ? 1.25f :
            IsActive(CityEventKind.EconomicCrisis) ? 0.8f : 1f;

        /// <summary>
        /// Gets the value of the tourism multiplier
        /// </summary>
        public float TourismMultiplier =>
            IsActive(CityEventKind.TourismBoost) ? 1.65f :
            IsActive(CityEventKind.Festival) ? 1.3f :
            IsActive(CityEventKind.EconomicCrisis) ? 0.7f :
            IsActive(CityEventKind.Epidemic) ? 0.5f : 1f;

        /// <summary>
        /// Gets the value of the attractiveness multiplier
        /// </summary>
        public float AttractivenessMultiplier
        {
            get
            {
                float value = 1f;
                if (IsActive(CityEventKind.Festival)) value *= 1.2f;
                if (IsActive(CityEventKind.TourismBoost)) value *= 1.15f;
                if (IsActive(CityEventKind.EconomicGrowth)) value *= 1.1f;
                if (IsActive(CityEventKind.EconomicCrisis)) value *= 0.75f;
                if (IsActive(CityEventKind.Epidemic)) value *= 0.7f;
                if (IsActive(CityEventKind.Storm)) value *= 0.94f;
                if (IsActive(CityEventKind.Drought)) value *= 0.95f;
                return value;
            }
        }

        /// <summary>
        /// Gets the value of the happiness modifier
        /// </summary>
        public float HappinessModifier
        {
            get
            {
                float value = 0f;
                if (IsActive(CityEventKind.Festival)) value += 10f;
                if (IsActive(CityEventKind.CommercialFair)) value += 3f;
                if (IsActive(CityEventKind.TourismBoost)) value += 5f;
                if (IsActive(CityEventKind.NewInvestment)) value += 3f;
                if (IsActive(CityEventKind.EconomicGrowth)) value += 4f;
                if (IsActive(CityEventKind.EconomicCrisis)) value -= 12f;
                if (IsActive(CityEventKind.Blackout)) value -= 8f;
                if (IsActive(CityEventKind.Drought)) value -= 4f;
                if (IsActive(CityEventKind.TrafficAccident)) value -= 4f;
                if (IsActive(CityEventKind.Epidemic)) value -= 12f;
                if (IsActive(CityEventKind.Storm)) value -= 3f;
                if (IsActive(CityEventKind.Fire)) value -= 2f;
                return value;
            }
        }

        /// <summary>
        /// Gets the value of the residential demand bonus
        /// </summary>
        public float ResidentialDemandBonus
        {
            get
            {
                float value = 0f;
                if (IsActive(CityEventKind.NewInvestment)) value += 0.12f;
                if (IsActive(CityEventKind.EconomicGrowth)) value += 0.1f;
                if (IsActive(CityEventKind.EconomicCrisis)) value -= 0.18f;
                if (IsActive(CityEventKind.Epidemic)) value -= 0.1f;
                return value;
            }
        }

        /// <summary>
        /// Gets the value of the commercial demand bonus
        /// </summary>
        public float CommercialDemandBonus
        {
            get
            {
                float value = 0f;
                if (IsActive(CityEventKind.Festival)) value += 0.12f;
                if (IsActive(CityEventKind.CommercialFair)) value += 0.2f;
                if (IsActive(CityEventKind.TourismBoost)) value += 0.12f;
                if (IsActive(CityEventKind.EconomicCrisis)) value -= 0.18f;
                return value;
            }
        }

        /// <summary>
        /// Gets the value of the industrial demand bonus
        /// </summary>
        public float IndustrialDemandBonus
        {
            get
            {
                float value = 0f;
                if (IsActive(CityEventKind.NewInvestment)) value += 0.12f;
                if (IsActive(CityEventKind.EconomicGrowth)) value += 0.1f;
                if (IsActive(CityEventKind.EconomicCrisis)) value -= 0.2f;
                if (IsActive(CityEventKind.Drought)) value -= 0.05f;
                return value;
            }
        }

        /// <summary>Resets events and RNG.</summary>
        public void Reset(int seed)
        {
            _active.Clear();
            _random = new CityRandom(seed ^ 0x7A11C0DE);
            _rollTimer = 0f;
            TotalTriggered = 0;
            LastEventKind = null;
        }

        /// <summary>Restores an active event without reapplying immediate effects.</summary>
        public void RestoreActive(CityEventKind kind, float remaining, float duration)
        {
            if (!_definitions.TryGetValue(kind, out CityEventDefinition def))
            {
                return;
            }

            _active.Add(new CityEventInstance
            {
                Kind = kind,
                Id = def.Id,
                Name = def.Name,
                IsPositive = def.IsPositive,
                DurationMinutes = Math.Max(1f, duration),
                RemainingMinutes = Math.Max(0.1f, remaining),
                Description = def.Description
            });
        }

        /// <summary>Returns whether an event kind is active.</summary>
        public bool IsActive(CityEventKind kind)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i].Kind == kind && _active[i].RemainingMinutes > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Gets remaining minutes for an active event, or 0.</summary>
        public float GetRemaining(CityEventKind kind)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i].Kind == kind)
                {
                    return _active[i].RemainingMinutes;
                }
            }

            return 0f;
        }

        /// <summary>Triggers an event, applying immediate consequences and notification.</summary>
        public CityEventInstance TriggerEvent(CityGame game, CityEventKind kind, float durationScale = 1f, bool notify = true)
        {
            if (!_definitions.TryGetValue(kind, out CityEventDefinition def))
            {
                return null;
            }

            CityEventInstance existing = null;
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i].Kind == kind)
                {
                    existing = _active[i];
                    break;
                }
            }

            float duration = def.DurationMinutes * Math.Max(0.25f, durationScale);
            if (existing != null)
            {
                existing.RemainingMinutes = Math.Max(existing.RemainingMinutes, duration);
            }
            else
            {
                existing = new CityEventInstance
                {
                    Kind = kind,
                    Id = def.Id,
                    Name = def.Name,
                    IsPositive = def.IsPositive,
                    DurationMinutes = duration,
                    RemainingMinutes = duration,
                    Description = def.Description
                };
                _active.Add(existing);
            }

            TotalTriggered++;
            LastEventKind = kind;
            ApplyImmediate(game, kind);
            if (notify && game != null)
            {
                game.ShowNotification((def.IsPositive ? "+ " : "! ") + def.Name,
                    def.IsPositive ? NotificationType.Positive : NotificationType.Danger, 4f);
                game.QueueSound(def.IsPositive ? "event_positive" : "event_negative");
            }

            return existing;
        }

        /// <summary>Advances active durations and rolls random events when enabled.</summary>
        public void Update(CityGame game, float gameMinutes)
        {
            if (gameMinutes <= 0f)
            {
                return;
            }

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                _active[i].RemainingMinutes -= gameMinutes;
                if (_active[i].RemainingMinutes <= 0f)
                {
                    if (game != null)
                    {
                        game.ShowNotification(_active[i].Name + " ended", NotificationType.Info, 2.5f);
                    }

                    _active.RemoveAt(i);
                }
            }

            if (!AutoEventsEnabled || game == null)
            {
                return;
            }

            _rollTimer += gameMinutes;
            if (_rollTimer < CityConfig.EventRollIntervalMinutes)
            {
                return;
            }

            _rollTimer = 0f;
            RollRandomEvent(game);
        }

        /// <summary>
        /// Rolls the random event using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private void RollRandomEvent(CityGame game)
        {
            List<KeyValuePair<CityEventKind, float>> candidates = new List<KeyValuePair<CityEventKind, float>>();
            Add(candidates, CityEventKind.Festival, 1.1f, game.Population != null && game.Population.Population >= 30);
            Add(candidates, CityEventKind.CommercialFair, 0.9f,
                game.Buildings != null && game.Buildings.CountOperational(BuildingCategory.Commercial) > 0);
            Add(candidates, CityEventKind.TourismBoost, 0.8f,
                game.Happiness != null && game.Happiness.AverageHappiness >= 60f);
            Add(candidates, CityEventKind.NewInvestment, 0.8f, true);
            Add(candidates, CityEventKind.EconomicGrowth, 0.9f,
                game.Economy != null && game.Economy.Money >= 0f && !(game.Events != null && IsActive(CityEventKind.EconomicCrisis)));
            Add(candidates, CityEventKind.EconomicCrisis, 0.55f,
                game.Population != null && (game.Population.UnemploymentRate > 0.25f || game.Economy.Money < -1000f));
            Add(candidates, CityEventKind.Blackout, 0.6f,
                game.Electricity != null && game.Buildings != null && game.Buildings.Count > 8 &&
                (game.Electricity.IsOverloaded || game.Electricity.TotalDemand > game.Electricity.TotalProduction * 1.2f));
            Add(candidates, CityEventKind.Drought, 0.6f,
                game.Water != null && game.Water.TotalDemand > game.Water.TotalProduction * 0.9f);
            Add(candidates, CityEventKind.Fire, 0.8f,
                game.Buildings != null && game.Buildings.Count >= 4 && game.Weather != null &&
                game.Weather.FireRiskFactor > 0.6f);
            Add(candidates, CityEventKind.TrafficAccident, 0.7f,
                game.Traffic != null && game.Traffic.CityCongestion > 0.45f);
            Add(candidates, CityEventKind.Epidemic, 0.45f,
                game.Population != null && game.Population.Population >= 40 &&
                (game.Healthcare == null || game.Healthcare.Coverage < 0.5f));
            Add(candidates, CityEventKind.Storm, 0.7f, game.Time != null && game.Time.Day >= 1);
            if (candidates.Count == 0)
            {
                return;
            }

            float total = 0f;
            for (int i = 0; i < candidates.Count; i++) total += candidates[i].Value;
            float roll = _random.NextFloat() * total;
            CityEventKind chosen = candidates[candidates.Count - 1].Key;
            for (int i = 0; i < candidates.Count; i++)
            {
                roll -= candidates[i].Value;
                if (roll <= 0f)
                {
                    chosen = candidates[i].Key;
                    break;
                }
            }

            TriggerEvent(game, chosen);
        }

        /// <summary>
        /// Adds the list
        /// </summary>
        /// <param name="list">The list</param>
        /// <param name="kind">The kind</param>
        /// <param name="weight">The weight</param>
        /// <param name="condition">The condition</param>
        private static void Add(List<KeyValuePair<CityEventKind, float>> list, CityEventKind kind, float weight, bool condition)
        {
            if (condition)
            {
                list.Add(new KeyValuePair<CityEventKind, float>(kind, weight));
            }
        }

        /// <summary>
        /// Applies the immediate using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="kind">The kind</param>
        private void ApplyImmediate(CityGame game, CityEventKind kind)
        {
            if (game == null)
            {
                return;
            }

            switch (kind)
            {
                case CityEventKind.NewInvestment:
                    game.Economy?.AddMoney(7500f);
                    break;
                case CityEventKind.Fire:
                    game.Fire?.IgniteRandomBuilding(game);
                    break;
                case CityEventKind.Storm:
                    game.Weather?.SetWeather(WeatherType.Storm, 240f);
                    break;
                case CityEventKind.Drought:
                    game.Weather?.SetWeather(WeatherType.Sunny, 240f);
                    break;
                case CityEventKind.Festival:
                    game.Effects?.Celebration(
                        game.Camera != null && game.Map != null
                            ? IsoMath.GridToWorld(game.Map.Width / 2, game.Map.Height / 2)
                            : Vec.Zero);
                    break;
            }
        }

        /// <summary>
        /// Builds the definitions
        /// </summary>
        private void BuildDefinitions()
        {
            _definitions.Clear();
            AddDef(CityEventKind.Festival, "festival", "City Festival", true, 180f, 1.1f,
                "Population >= 30", "Festival raises happiness, tourism and commercial demand.");
            AddDef(CityEventKind.CommercialFair, "commercial_fair", "Commercial Fair", true, 150f, 0.9f,
                "Operational commercial building", "Commercial fair boosts business income and demand.");
            AddDef(CityEventKind.TourismBoost, "tourism_boost", "Tourism Boost", true, 180f, 0.8f,
                "Happiness >= 60", "Tourists flock to the city, increasing revenue.");
            AddDef(CityEventKind.NewInvestment, "new_investment", "New Investment", true, 120f, 0.8f,
                "Always available", "A private investor grants funds and raises demand.");
            AddDef(CityEventKind.EconomicGrowth, "economic_growth", "Economic Growth", true, 240f, 0.9f,
                "Treasury not in debt", "Economic expansion raises income, jobs and happiness.");
            AddDef(CityEventKind.EconomicCrisis, "economic_crisis", "Economic Crisis", false, 240f, 0.55f,
                "High unemployment or debt", "Crisis reduces income, demand and happiness.");
            AddDef(CityEventKind.Blackout, "blackout", "Blackout", false, 90f, 0.6f,
                "Overloaded or strained power grid", "Grid generation stops during the blackout.");
            AddDef(CityEventKind.Drought, "drought", "Drought", false, 240f, 0.6f,
                "Water demand pressing supply", "Pumps produce only 40% water during the drought.");
            AddDef(CityEventKind.Fire, "fire", "Building Fire", false, 120f, 0.8f,
                "City has buildings and dry weather", "A random building catches fire.");
            AddDef(CityEventKind.TrafficAccident, "traffic_accident", "Traffic Accident", false, 90f, 0.7f,
                "Heavy road congestion", "Congestion and delays spread around the accident.");
            AddDef(CityEventKind.Epidemic, "epidemic", "Epidemic", false, 180f, 0.45f,
                "Population >= 40 and low health coverage", "Healthcare demand surges and happiness falls.");
            AddDef(CityEventKind.Storm, "storm", "Storm", false, 180f, 0.7f,
                "Any day", "Storms cut solar/wind output, slow traffic and raise repairs.");
        }

        /// <summary>
        /// Adds the def using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="positive">The positive</param>
        /// <param name="duration">The duration</param>
        /// <param name="weight">The weight</param>
        /// <param name="condition">The condition</param>
        /// <param name="description">The description</param>
        private void AddDef(CityEventKind kind, string id, string name, bool positive, float duration, float weight,
            string condition, string description)
        {
            _definitions[kind] = new CityEventDefinition
            {
                Kind = kind,
                Id = id,
                Name = name,
                IsPositive = positive,
                DurationMinutes = duration,
                ProbabilityWeight = weight,
                ConditionDescription = condition,
                Description = description
            };
        }
    }
}
