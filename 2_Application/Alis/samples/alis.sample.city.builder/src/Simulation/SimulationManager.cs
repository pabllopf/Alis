// --------------------------------------------------------------------------
//  File: SimulationManager.cs
//  Alis: METROPOLIS - CITY ARCHITECT - multi-rate city simulation scheduler
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>
    ///     Schedules infrastructure, services, population, economy, traffic, pollution, events, goals
    ///     and statistics at separate simulation intervals so nothing expensive runs every frame.
    /// </summary>
    public sealed class SimulationManager
    {
        /// <summary>
        /// The game
        /// </summary>
        private readonly CityGame _game;
        /// <summary>
        /// The power timer
        /// </summary>
        private float _powerTimer;
        /// <summary>
        /// The service timer
        /// </summary>
        private float _serviceTimer;
        /// <summary>
        /// The traffic timer
        /// </summary>
        private float _trafficTimer;
        /// <summary>
        /// The pollution timer
        /// </summary>
        private float _pollutionTimer;
        /// <summary>
        /// The population timer
        /// </summary>
        private float _populationTimer;
        /// <summary>
        /// The happiness timer
        /// </summary>
        private float _happinessTimer;
        /// <summary>
        /// The economy timer
        /// </summary>
        private float _economyTimer;
        /// <summary>
        /// The goal timer
        /// </summary>
        private float _goalTimer;
        /// <summary>
        /// The stats timer
        /// </summary>
        private float _statsTimer;
        /// <summary>
        /// The growth timer
        /// </summary>
        private float _growthTimer;

        /// <summary>
        /// Initializes a new instance of the <see cref="SimulationManager"/> class
        /// </summary>
        /// <param name="game">The game</param>
        /// <exception cref="ArgumentNullException"></exception>
        public SimulationManager(CityGame game)
        {
            _game = game ?? throw new ArgumentNullException(nameof(game));
        }

        /// <summary>
        /// Gets or sets the value of the total chunks
        /// </summary>
        public long TotalChunks { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total simulated seconds
        /// </summary>
        public double TotalSimulatedSeconds { get; private set; }
        /// <summary>
        /// Gets or sets the value of the power updates
        /// </summary>
        public int PowerUpdates { get; private set; }
        /// <summary>
        /// Gets or sets the value of the service updates
        /// </summary>
        public int ServiceUpdates { get; private set; }
        /// <summary>
        /// Gets or sets the value of the traffic updates
        /// </summary>
        public int TrafficUpdates { get; private set; }
        /// <summary>
        /// Gets or sets the value of the pollution updates
        /// </summary>
        public int PollutionUpdates { get; private set; }
        /// <summary>
        /// Gets or sets the value of the population updates
        /// </summary>
        public int PopulationUpdates { get; private set; }
        /// <summary>
        /// Gets or sets the value of the economy updates
        /// </summary>
        public int EconomyUpdates { get; private set; }
        /// <summary>
        /// Gets or sets the value of the happiness updates
        /// </summary>
        public int HappinessUpdates { get; private set; }
        /// <summary>
        /// Gets or sets the value of the goal updates
        /// </summary>
        public int GoalUpdates { get; private set; }
        /// <summary>
        /// Gets or sets the value of the statistics updates
        /// </summary>
        public int StatisticsUpdates { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last step milliseconds
        /// </summary>
        public float LastStepMilliseconds { get; private set; }

        /// <summary>Resets all interval timers and counters.</summary>
        public void Reset()
        {
            _powerTimer = 0f;
            _serviceTimer = 0f;
            _trafficTimer = 0f;
            _pollutionTimer = 0f;
            _populationTimer = 0f;
            _happinessTimer = 0f;
            _economyTimer = 0f;
            _goalTimer = 0f;
            _statsTimer = 0f;
            _growthTimer = 0f;
            TotalChunks = 0;
            TotalSimulatedSeconds = 0;
            PowerUpdates = 0;
            ServiceUpdates = 0;
            TrafficUpdates = 0;
            PollutionUpdates = 0;
            PopulationUpdates = 0;
            EconomyUpdates = 0;
            HappinessUpdates = 0;
            GoalUpdates = 0;
            StatisticsUpdates = 0;
            LastStepMilliseconds = 0f;
        }

        /// <summary>Runs one rendered frame of simulation scaled by game speed.</summary>
        public void Update(float realDeltaSeconds)
        {
            if (_game == null || _game.Time == null || realDeltaSeconds <= 0f)
            {
                return;
            }

            if (_game.Screen != CityScreen.Playing || _game.Time.Speed == GameSpeed.Paused)
            {
                return;
            }

            float simSeconds = realDeltaSeconds * _game.Time.SpeedMultiplier;
            AdvanceSimSeconds(simSeconds);
        }

        /// <summary>Advances simulation seconds directly (respects multi-rate intervals and traffic motion).</summary>
        public void AdvanceSimSeconds(float simSeconds)
        {
            if (simSeconds <= 0f || float.IsNaN(simSeconds) || float.IsInfinity(simSeconds))
            {
                return;
            }

            float remainingSeconds = simSeconds;
            while (remainingSeconds > 0.00001f)
            {
                float chunkSeconds = Math.Min(remainingSeconds, CityConfig.MaxChunkGameMinutes /
                                                                  CityConfig.GameMinutesPerRealSecond);
                float gameMinutes = chunkSeconds * CityConfig.GameMinutesPerRealSecond;
                StepChunk(gameMinutes, chunkSeconds);
                remainingSeconds -= chunkSeconds;
            }
        }

        /// <summary>Advances game minutes deterministically, running appropriate interval systems.</summary>
        public void AdvanceGameMinutes(float gameMinutes)
        {
            if (gameMinutes <= 0f || float.IsNaN(gameMinutes) || float.IsInfinity(gameMinutes))
            {
                return;
            }

            float remaining = gameMinutes;
            while (remaining > 0.0001f)
            {
                float chunkMinutes = Math.Min(remaining, CityConfig.MaxChunkGameMinutes);
                float simSeconds = chunkMinutes / CityConfig.GameMinutesPerRealSecond;
                StepChunk(chunkMinutes, simSeconds);
                remaining -= chunkMinutes;
            }
        }

        /// <summary>Refreshes power, water, services, population derived stats, happiness and lighting after edits.</summary>
        public void RefreshInfrastructureAndServices()
        {
            if (_game == null || _game.Map == null || _game.Buildings == null)
            {
                return;
            }

            _game.DayNight.Update(_game.Time);
            for (int i = 0; i < _game.Buildings.Count; i++)
            {
                Building b = _game.Buildings.Buildings[i];
                b.HasRoadAccess = !b.Definition.RequiresRoad ||
                                  _game.Roads.HasRoadAccess(b.OriginX, b.OriginY, b.Width, b.Height);
            }

            // Refresh population age brackets and jobs before service systems query them.
            _game.Population.RefreshDerived(_game);
            _game.Electricity.Update(_game);
            _game.Water.Update(_game);
            _game.PublicTransport.Update(_game);
            _game.Parks.Update(_game);
            _game.Education.Update(_game);
            _game.Healthcare.Update(_game);
            _game.Police.Update(_game);
            _game.Fire.Update(_game, 0f);
            for (int i = 0; i < _game.Buildings.Count; i++)
            {
                _game.Buildings.Buildings[i].RecalculateOperationalEfficiency(true);
            }

            _game.Population.RefreshDerived(_game);
            _game.Happiness.Update(_game);
            _game.Population.ApplyDistrictHappiness(_game);
            _game.Lighting.Update(_game);
        }

        /// <summary>Runs every derived system immediately (used after construction, load and tests).</summary>
        public void ForceUpdateAll(bool updatePollution = true)
        {
            if (_game == null || _game.Map == null)
            {
                return;
            }

            _game.Traffic.RecalculateCongestion(_game.Map);
            RefreshInfrastructureAndServices();
            if (updatePollution)
            {
                _game.Pollution.Update(_game, 0f);
            }

            _game.Happiness.Update(_game);
            _game.Population.ApplyDistrictHappiness(_game);
            _game.Goals.Evaluate(_game);
            _game.Lighting.Update(_game);
        }

        /// <summary>
        /// Steps the chunk using the specified game minutes
        /// </summary>
        /// <param name="gameMinutes">The game minutes</param>
        /// <param name="simSeconds">The sim seconds</param>
        private void StepChunk(float gameMinutes, float simSeconds)
        {
            long start = Environment.TickCount64;
            _game.Time.AdvanceGameMinutes(gameMinutes);
            _game.DayNight.Update(_game.Time);
            _game.Weather.Update(gameMinutes);
            _game.Events.Update(_game, gameMinutes);
            _game.Fire.Update(_game, gameMinutes);
            AdvanceUpgrades(gameMinutes / 60f);
            _game.Traffic.UpdateContinuous(_game, simSeconds);
            _game.Population.UpdateVisualAgents(_game, simSeconds);

            _powerTimer += gameMinutes;
            _serviceTimer += gameMinutes;
            _trafficTimer += gameMinutes;
            _pollutionTimer += gameMinutes;
            _populationTimer += gameMinutes;
            _happinessTimer += gameMinutes;
            _economyTimer += gameMinutes;
            _goalTimer += gameMinutes;
            _statsTimer += gameMinutes;
            _growthTimer += gameMinutes;

            if (_powerTimer >= CityConfig.InfrastructureIntervalMinutes)
            {
                _powerTimer -= CityConfig.InfrastructureIntervalMinutes;
                for (int i = 0; i < _game.Buildings.Count; i++)
                {
                    Building b = _game.Buildings.Buildings[i];
                    b.HasRoadAccess = !b.Definition.RequiresRoad ||
                                      _game.Roads.HasRoadAccess(b.OriginX, b.OriginY, b.Width, b.Height);
                }

                _game.Electricity.Update(_game);
                _game.Water.Update(_game);
                _game.Lighting.Update(_game);
                PowerUpdates++;
            }

            if (_serviceTimer >= CityConfig.ServiceIntervalMinutes)
            {
                _serviceTimer -= CityConfig.ServiceIntervalMinutes;
                _game.PublicTransport.Update(_game);
                _game.Parks.Update(_game);
                _game.Education.Update(_game);
                _game.Healthcare.Update(_game);
                _game.Police.Update(_game);
                for (int i = 0; i < _game.Buildings.Count; i++)
                {
                    _game.Buildings.Buildings[i].RecalculateOperationalEfficiency(true);
                }

                _game.Fire.Update(_game, 0f);
                ServiceUpdates++;
            }

            if (_trafficTimer >= CityConfig.TrafficIntervalMinutes)
            {
                _trafficTimer -= CityConfig.TrafficIntervalMinutes;
                _game.Traffic.UpdateInterval(_game);
                TrafficUpdates++;
            }

            if (_pollutionTimer >= CityConfig.PollutionIntervalMinutes)
            {
                _pollutionTimer -= CityConfig.PollutionIntervalMinutes;
                _game.Pollution.Update(_game, gameMinutes);
                PollutionUpdates++;
            }

            if (_populationTimer >= CityConfig.PopulationIntervalMinutes)
            {
                _populationTimer -= CityConfig.PopulationIntervalMinutes;
                _game.Population.UpdateHourly(_game);
                PopulationUpdates++;
            }

            if (_happinessTimer >= CityConfig.HappinessIntervalMinutes)
            {
                _happinessTimer -= CityConfig.HappinessIntervalMinutes;
                _game.Happiness.Update(_game);
                _game.Population.ApplyDistrictHappiness(_game);
                _game.Lighting.Update(_game);
                HappinessUpdates++;
            }

            if (_growthTimer >= CityConfig.ServiceIntervalMinutes)
            {
                _growthTimer -= CityConfig.ServiceIntervalMinutes;
                List<Building> grown = _game.Placement.TryAutoGrow(_game, 2,
                    (int)(_game.Time.TotalMinutes * 7 + _game.Buildings.Count * 13));
                if (grown.Count > 0)
                {
                    _game.QueueSound("build");
                    _game.ShowNotification("Private development built " + grown.Count + " new building" +
                                           (grown.Count == 1 ? string.Empty : "s") + " in zoned districts",
                        NotificationType.Info, 2.6f);
                    RefreshInfrastructureAndServices();
                    _game.Traffic.RecalculateCongestion(_game.Map);
                }
            }

            if (_economyTimer >= CityConfig.EconomyIntervalMinutes)
            {
                _economyTimer -= CityConfig.EconomyIntervalMinutes;
                _game.Economy.UpdateHourly(_game);
                EconomyUpdates++;
            }

            if (_goalTimer >= CityConfig.GoalIntervalMinutes)
            {
                _goalTimer -= CityConfig.GoalIntervalMinutes;
                _game.Goals.Evaluate(_game);
                GoalUpdates++;
            }

            if (_statsTimer >= CityConfig.StatisticsIntervalMinutes)
            {
                _statsTimer -= CityConfig.StatisticsIntervalMinutes;
                _game.Statistics.Capture(_game);
                StatisticsUpdates++;
            }

            TotalChunks++;
            TotalSimulatedSeconds += simSeconds;
            LastStepMilliseconds = (float)Math.Max(0, Environment.TickCount64 - start);
            _game.MaybeAutosave();
        }

        /// <summary>
        /// Advances the upgrades using the specified game hours
        /// </summary>
        /// <param name="gameHours">The game hours</param>
        private void AdvanceUpgrades(float gameHours)
        {
            if (gameHours <= 0f)
            {
                return;
            }

            for (int i = 0; i < _game.Buildings.Count; i++)
            {
                Building b = _game.Buildings.Buildings[i];
                if (!b.IsUpgrading)
                {
                    continue;
                }

                if (b.AdvanceUpgrade(gameHours))
                {
                    _game.ShowNotification("Upgrade complete: " + b.Definition.Name + " Lv." + b.Level,
                        NotificationType.Positive, 3f);
                    _game.QueueSound("upgrade");
                    _game.Effects?.ConstructionDust(b.CenterWorld.X, b.CenterWorld.Y, 1.1f);
                }
            }
        }
    }
}
