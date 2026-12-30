// --------------------------------------------------------------------------
//  File: PopulationManager.cs
//  Alis: METROPOLIS - CITY ARCHITECT - aggregate population growth, needs and visual agents
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.CityBuilder
{
    /// <summary>
    ///     Simulates aggregated citizens (housing, jobs, income, needs, health, education, happiness),
    ///     population growth/decline, R/C/I demand and a limited pool of visible citizen agents.
    /// </summary>
    public sealed class PopulationManager
    {
        /// <summary>
        /// The citizen
        /// </summary>
        private readonly List<Citizen> _citizens = new List<Citizen>();
        /// <summary>
        /// The citizen agent
        /// </summary>
        private readonly List<CitizenAgent> _agents = new List<CitizenAgent>();
        /// <summary>
        /// The city random
        /// </summary>
        private CityRandom _random = new CityRandom(3301);
        /// <summary>
        /// The next citizen id
        /// </summary>
        private int _nextCitizenId = 1;
        /// <summary>
        /// The next agent id
        /// </summary>
        private int _nextAgentId = 1;
        /// <summary>
        /// The spawn timer
        /// </summary>
        private float _spawnTimer;
        /// <summary>
        /// The last population
        /// </summary>
        private int _lastPopulation;
        /// <summary>
        /// The last age year
        /// </summary>
        private int _lastAgeYear = 1;

        /// <summary>
        /// Gets the value of the citizens
        /// </summary>
        public IReadOnlyList<Citizen> Citizens => _citizens;
        /// <summary>
        /// Gets the value of the agents
        /// </summary>
        public IReadOnlyList<CitizenAgent> Agents => _agents;
        /// <summary>
        /// Gets the value of the population
        /// </summary>
        public int Population => _citizens.Count;
        /// <summary>
        /// Gets or sets the value of the housing capacity
        /// </summary>
        public float HousingCapacity { get; private set; }
        /// <summary>
        /// Gets or sets the value of the housing occupied
        /// </summary>
        public int HousingOccupied { get; private set; }
        /// <summary>
        /// Gets the value of the vacant housing
        /// </summary>
        public float VacantHousing => Math.Max(0f, HousingCapacity - HousingOccupied);
        /// <summary>
        /// Gets or sets the value of the job capacity
        /// </summary>
        public int JobCapacity { get; private set; }
        /// <summary>
        /// Gets or sets the value of the jobs filled
        /// </summary>
        public int JobsFilled { get; private set; }
        /// <summary>
        /// Gets or sets the value of the workforce
        /// </summary>
        public int Workforce { get; private set; }
        /// <summary>
        /// Gets or sets the value of the employed count
        /// </summary>
        public int EmployedCount { get; private set; }
        /// <summary>
        /// Gets or sets the value of the unemployment rate
        /// </summary>
        public float UnemploymentRate { get; private set; }
        /// <summary>
        /// Gets or sets the value of the average happiness
        /// </summary>
        public float AverageHappiness { get; private set; } = 50f;
        /// <summary>
        /// Gets or sets the value of the average satisfaction
        /// </summary>
        public float AverageSatisfaction { get; private set; } = 50f;
        /// <summary>
        /// Gets or sets the value of the average health
        /// </summary>
        public float AverageHealth { get; private set; } = 75f;
        /// <summary>
        /// Gets or sets the value of the average education
        /// </summary>
        public float AverageEducation { get; private set; } = 0.35f;
        /// <summary>
        /// Gets or sets the value of the average income
        /// </summary>
        public float AverageIncome { get; private set; }
        /// <summary>
        /// Gets or sets the value of the residential demand
        /// </summary>
        public float ResidentialDemand { get; private set; } = 0.65f;
        /// <summary>
        /// Gets or sets the value of the commercial demand
        /// </summary>
        public float CommercialDemand { get; private set; } = 0.35f;
        /// <summary>
        /// Gets or sets the value of the industrial demand
        /// </summary>
        public float IndustrialDemand { get; private set; } = 0.35f;
        /// <summary>
        /// Gets or sets the value of the last growth
        /// </summary>
        public int LastGrowth { get; private set; }
        /// <summary>
        /// Gets or sets the value of the growth rate
        /// </summary>
        public float GrowthRate { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total moved in
        /// </summary>
        public int TotalMovedIn { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total moved out
        /// </summary>
        public int TotalMovedOut { get; private set; }
        /// <summary>
        /// Gets or sets the value of the births
        /// </summary>
        public int Births { get; private set; }
        /// <summary>
        /// Gets or sets the value of the school age population
        /// </summary>
        public int SchoolAgePopulation { get; private set; }
        /// <summary>
        /// Gets or sets the value of the university age population
        /// </summary>
        public int UniversityAgePopulation { get; private set; }
        /// <summary>
        /// Gets or sets the value of the working age population
        /// </summary>
        public int WorkingAgePopulation { get; private set; }
        /// <summary>
        /// Gets or sets the value of the max population reached
        /// </summary>
        public int MaxPopulationReached { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total agents spawned
        /// </summary>
        public int TotalAgentsSpawned { get; private set; }
        /// <summary>
        /// Gets the value of the active visual agents
        /// </summary>
        public int ActiveVisualAgents
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _agents.Count; i++)
                {
                    if (_agents[i].Active)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Resets population, agents, demands and RNG.</summary>
        public void Reset(int seed)
        {
            _citizens.Clear();
            _agents.Clear();
            _random = new CityRandom(seed ^ 0x45D9F3B);
            _nextCitizenId = 1;
            _nextAgentId = 1;
            _spawnTimer = 0f;
            _lastPopulation = 0;
            _lastAgeYear = 1;
            PopulationStatsReset();
        }

        /// <summary>Restores deterministic RNG state on load.</summary>
        public void RestoreRandomState(uint state)
        {
            _random.State = state;
        }

        /// <summary>Restores counters and id state after loading citizens.</summary>
        public void RestoreCounters(int nextCitizenId, int nextAgentId, int movedIn, int movedOut, int births,
            int maxPopulation, int agentsSpawned)
        {
            _nextCitizenId = Math.Max(1, nextCitizenId);
            _nextAgentId = Math.Max(1, nextAgentId);
            TotalMovedIn = Math.Max(0, movedIn);
            TotalMovedOut = Math.Max(0, movedOut);
            Births = Math.Max(0, births);
            MaxPopulationReached = Math.Max(0, maxPopulation);
            TotalAgentsSpawned = Math.Max(0, agentsSpawned);
        }

        /// <summary>Gets RNG state for save serialization.</summary>
        public uint RandomState => _random.State;
        /// <summary>
        /// Gets the value of the next citizen id
        /// </summary>
        public int NextCitizenId => _nextCitizenId;
        /// <summary>
        /// Gets the value of the next agent id
        /// </summary>
        public int NextAgentId => _nextAgentId;

        /// <summary>Clears aggregate stats without deleting records (used by load restore).</summary>
        public void PopulationStatsReset()
        {
            HousingCapacity = 0f;
            HousingOccupied = 0;
            JobCapacity = 0;
            JobsFilled = 0;
            Workforce = 0;
            EmployedCount = 0;
            UnemploymentRate = 0f;
            AverageHappiness = 50f;
            AverageSatisfaction = 50f;
            AverageHealth = 75f;
            AverageEducation = 0.35f;
            AverageIncome = 0f;
            ResidentialDemand = 0.65f;
            CommercialDemand = 0.35f;
            IndustrialDemand = 0.35f;
            LastGrowth = 0;
            GrowthRate = 0f;
            TotalMovedIn = 0;
            TotalMovedOut = 0;
            Births = 0;
            SchoolAgePopulation = 0;
            UniversityAgePopulation = 0;
            WorkingAgePopulation = 0;
            MaxPopulationReached = 0;
            TotalAgentsSpawned = 0;
        }

        /// <summary>Adds a restored citizen record without growth side effects.</summary>
        internal Citizen AddRestoredCitizen(int id, int age, int homeId, int jobId, float income, float education,
            float health, float happiness, float satisfaction)
        {
            Citizen c = new Citizen
            {
                Id = id,
                Age = age,
                HomeBuildingId = homeId,
                JobBuildingId = jobId,
                Income = income,
                Education = CityConfig.Clamp(education, 0f, 1f),
                Health = CityConfig.Clamp(health, 0f, 100f),
                Happiness = CityConfig.Clamp(happiness, 0f, 100f),
                Satisfaction = CityConfig.Clamp(satisfaction, 0f, 100f),
                IsStudent = age >= 6 && age < 18
            };
            _citizens.Add(c);
            _nextCitizenId = Math.Max(_nextCitizenId, id + 1);
            return c;
        }

        /// <summary>Refreshes housing, jobs, demand and happiness without advancing growth.</summary>
        public void RefreshDerived(CityGame game)
        {
            if (game == null || game.Buildings == null)
            {
                return;
            }

            CalculateHousing(game);
            game.Employment?.Update(game, _citizens);
            if (game.Employment != null)
            {
                JobsFilled = game.Employment.FilledJobs;
                EmployedCount = game.Employment.Employed;
                Workforce = game.Employment.Workforce;
                UnemploymentRate = game.Employment.UnemploymentRate;
                AverageIncome = game.Employment.AverageIncome;
                JobCapacity = game.Employment.TotalJobs;
                JobsFilled = game.Employment.FilledJobs;
            }

            RecalculateAgeCounts();
            if (game.Happiness != null)
            {
                AverageHappiness = game.Happiness.AverageHappiness;
                AverageSatisfaction = game.Happiness.AverageSatisfaction;
            }

            UpdateDemand(game);
            UpdateAverages();
        }

        /// <summary>Runs the hourly population, employment, growth/outflow and demand simulation.</summary>
        public void UpdateHourly(CityGame game)
        {
            if (game == null || game.Buildings == null)
            {
                return;
            }

            int previousPopulation = _citizens.Count;
            _lastPopulation = previousPopulation;
            if (game.Time != null && game.Time.Year > _lastAgeYear)
            {
                int years = game.Time.Year - _lastAgeYear;
                _lastAgeYear = game.Time.Year;
                for (int i = 0; i < _citizens.Count; i++)
                {
                    _citizens[i].Age = Math.Min(95, _citizens[i].Age + years);
                }
            }

            CalculateHousing(game);
            AssignHomes(game);
            game.Employment?.Update(game, _citizens);
            if (game.Employment != null)
            {
                JobsFilled = game.Employment.FilledJobs;
                JobCapacity = game.Employment.TotalJobs;
                Workforce = game.Employment.Workforce;
                EmployedCount = game.Employment.Employed;
                UnemploymentRate = game.Employment.UnemploymentRate;
                AverageIncome = game.Employment.AverageIncome;
            }

            // Apply local services/environment to individual citizen state.
            UpdateCitizenState(game);

            // Growth uses housing vacancies and city attractiveness; outflow reacts to poor conditions.
            float housingCapacity = HousingCapacity;
            int population = _citizens.Count;
            if (population > housingCapacity + 0.5f)
            {
                int excess = population - (int)Math.Floor(housingCapacity);
                RemoveCitizens(excess, true);
            }

            float happiness = AverageHappiness > 0f ? AverageHappiness : 50f;
            if (game.Happiness != null)
            {
                // Happiness from prior interval is already available; refresh after recent service changes.
                game.Happiness.Update(game);
                happiness = game.Happiness.AverageHappiness;
            }

            float attractiveness = CityConfig.Clamp(0.45f + (happiness - 50f) / 120f, 0.05f, 1.35f);
            if (UnemploymentRate > 0.3f)
            {
                attractiveness *= 0.62f;
            }

            if (game.Economy != null && game.Economy.Tax != null)
            {
                float resTax = game.Economy.Tax.ResidentialTax;
                attractiveness *= CityConfig.Clamp(1.08f - Math.Max(0f, resTax - 0.1f) * 1.3f, 0.45f, 1.12f);
            }

            if (game.Events != null)
            {
                attractiveness *= game.Events.AttractivenessMultiplier;
            }

            int available = (int)Math.Floor(HousingCapacity - _citizens.Count);
            if (available > 0 && happiness >= 24f && attractiveness > 0.15f && _citizens.Count < CityConfig.MaxCitizens)
            {
                int inflow = (int)Math.Floor(available * 0.25f * attractiveness + _random.NextFloat());
                if (inflow <= 0 && available > 0)
                {
                    inflow = 1;
                }

                inflow = Math.Min(inflow, Math.Min(available, 24));
                inflow = Math.Min(inflow, CityConfig.MaxCitizens - _citizens.Count);
                if (inflow > 0)
                {
                    AddNewCitizens(game, inflow);
                    TotalMovedIn += inflow;
                }
            }

            // Outflow when life quality is poor.
            if (_citizens.Count > 0)
            {
                float outRate = 0f;
                if (happiness < 45f)
                {
                    outRate += (45f - happiness) / 110f;
                }

                if (UnemploymentRate > 0.25f)
                {
                    outRate += (UnemploymentRate - 0.25f) * 0.16f;
                }

                if (game.Pollution != null)
                {
                    float pollution = (game.Pollution.AverageAir + game.Pollution.AverageNoise) * 0.5f;
                    if (pollution > 45f)
                    {
                        outRate += (pollution - 45f) / 420f;
                    }
                }

                if (game.Events != null && game.Events.IsActive(CityEventKind.EconomicCrisis))
                {
                    outRate += 0.03f;
                }

                if (game.Events != null && game.Events.IsActive(CityEventKind.Epidemic))
                {
                    outRate += 0.03f;
                }

                outRate = CityConfig.Clamp(outRate, 0f, 0.12f);
                int outflow = (int)Math.Ceiling(_citizens.Count * outRate);
                if (outflow > 0)
                {
                    RemoveCitizens(outflow, false);
                    TotalMovedOut += outflow;
                }
            }

            AssignHomes(game);
            game.Employment?.Update(game, _citizens);
            if (game.Employment != null)
            {
                JobsFilled = game.Employment.FilledJobs;
                JobCapacity = game.Employment.TotalJobs;
                Workforce = game.Employment.Workforce;
                EmployedCount = game.Employment.Employed;
                UnemploymentRate = game.Employment.UnemploymentRate;
                AverageIncome = game.Employment.AverageIncome;
            }

            RecalculateAgeCounts();
            UpdateDemand(game);
            UpdateAverages();
            LastGrowth = _citizens.Count - previousPopulation;
            GrowthRate = _lastPopulation > 0 ? LastGrowth / (float)_lastPopulation : (LastGrowth > 0 ? 1f : 0f);
            if (_citizens.Count > MaxPopulationReached)
            {
                MaxPopulationReached = _citizens.Count;
            }
        }

        /// <summary>Applies updated district happiness to individual citizens after HappinessSystem update.</summary>
        public void ApplyDistrictHappiness(CityGame game)
        {
            if (game == null || game.Happiness == null)
            {
                return;
            }

            AverageHappiness = game.Happiness.AverageHappiness;
            AverageSatisfaction = game.Happiness.AverageSatisfaction;
            for (int i = 0; i < _citizens.Count; i++)
            {
                Citizen c = _citizens[i];
                Building home = game.Buildings != null ? game.Buildings.Get(c.HomeBuildingId) : null;
                float district = home != null
                    ? game.Happiness.GetHappinessAt(home.CenterGridX, home.CenterGridY)
                    : AverageHappiness;
                c.Satisfaction = district;
                c.Happiness = CityConfig.Clamp(district * 0.8f + (c.IsEmployed ? 8f : -6f) +
                                               (1f - Math.Min(1f, c.Needs.Average)) * -8f, 0f, 100f);
            }

            UpdateAverages();
        }

        /// <summary>Updates visual citizen agents with valid street paths and schedules.</summary>
        public void UpdateVisualAgents(CityGame game, float simSeconds)
        {
            if (game == null || game.Roads == null || simSeconds <= 0f)
            {
                return;
            }

            _spawnTimer -= simSeconds;
            PruneAgents(game);
            if (_agents.Count < CityConfig.MaxCitizenAgents && _citizens.Count > 0 && _spawnTimer <= 0f)
            {
                _spawnTimer = 0.55f;
                SpawnAgent(game);
            }

            for (int i = _agents.Count - 1; i >= 0; i--)
            {
                CitizenAgent agent = _agents[i];
                if (!agent.Active)
                {
                    _agents.RemoveAt(i);
                    continue;
                }

                if (agent.Path.Count == 0 || agent.PathIndex >= agent.Path.Count)
                {
                    agent.Active = false;
                    _agents.RemoveAt(i);
                    continue;
                }

                if (agent.PathIndex >= agent.Path.Count - 1)
                {
                    agent.Activity = CitizenAgent.ArrivedActivity(agent.Activity);
                    float wait = agent.Activity == CitizenActivity.Home ? 1.4f :
                        agent.Activity == CitizenActivity.Working ? 2.6f : 1.8f;
                    agent.WaitSeconds = wait;
                    agent.SegmentProgress = 0f;
                    agent.RefreshWorldPosition();
                    if (agent.Activity == CitizenActivity.Home)
                    {
                        agent.Active = false;
                        _agents.RemoveAt(i);
                        continue;
                    }

                    if (!RerouteFromCurrent(game, agent))
                    {
                        agent.Active = false;
                        _agents.RemoveAt(i);
                        continue;
                    }

                    continue;
                }

                agent.SegmentProgress += agent.SpeedCells * simSeconds;
                if (agent.SegmentProgress >= 1f)
                {
                    agent.SegmentProgress = 0f;
                    agent.PathIndex++;
                }

                agent.RefreshWorldPosition();
            }
        }

        /// <summary>
        /// Reroutes the from current using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="agent">The agent</param>
        /// <returns>The bool</returns>
        private bool RerouteFromCurrent(CityGame game, CitizenAgent agent)
        {
            Citizen citizen = FindCitizen(agent.CitizenId);
            if (citizen == null)
            {
                return false;
            }

            if (!CitizenAI.ChooseActivity(game, citizen, _random, out CitizenActivity activity,
                    out Building destination))
            {
                return false;
            }

            GridPos start = agent.Path.Count > 0
                ? agent.Path[Math.Min(agent.PathIndex, agent.Path.Count - 1)]
                : GridPos.None;
            GridPos target = game.Roads.FindNearestWalkableCell(destination.OriginX, destination.OriginY,
                destination.Width, destination.Height);
            if (!start.IsValid || !target.IsValid)
            {
                return false;
            }

            return CitizenAI.AssignRoute(game, agent, start, target, activity, destination.Id);
        }

        /// <summary>
        /// Spawns the agent using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private void SpawnAgent(CityGame game)
        {
            if (_citizens.Count == 0 || game.Buildings.Count == 0)
            {
                return;
            }

            int offset = _random.Range(0, _citizens.Count);
            for (int attempt = 0; attempt < 12; attempt++)
            {
                Citizen citizen = _citizens[(offset + attempt) % _citizens.Count];
                if (AgentExists(citizen.Id))
                {
                    continue;
                }

                Building home = game.Buildings.Get(citizen.HomeBuildingId);
                if (home == null)
                {
                    continue;
                }

                if (game.Camera != null)
                {
                    Vector2F homeWorld = home.CenterWorld;
                    if (!game.Camera.IsPointVisible(homeWorld, 760f) && attempt < 11)
                    {
                        // Prefer citizens close to the viewport; fall back to any home after attempts.
                        continue;
                    }
                }

                if (!CitizenAI.ChooseActivity(game, citizen, _random, out CitizenActivity activity,
                        out Building destination))
                {
                    continue;
                }

                GridPos start = game.Roads.FindNearestWalkableCell(home.OriginX, home.OriginY, home.Width,
                    home.Height, 6);
                GridPos target = game.Roads.FindNearestWalkableCell(destination.OriginX, destination.OriginY,
                    destination.Width, destination.Height, 6);
                if (!start.IsValid || !target.IsValid)
                {
                    continue;
                }

                CitizenAgent agent = new CitizenAgent
                {
                    Id = _nextAgentId++,
                    CitizenId = citizen.Id,
                    HomeBuildingId = home.Id,
                    ColorIndex = citizen.Id % 5
                };
                if (CitizenAI.AssignRoute(game, agent, start, target, activity, destination.Id))
                {
                    _agents.Add(agent);
                    TotalAgentsSpawned++;
                    return;
                }
            }
        }

        /// <summary>
        /// Prunes the agents using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private void PruneAgents(CityGame game)
        {
            for (int i = _agents.Count - 1; i >= 0; i--)
            {
                CitizenAgent agent = _agents[i];
                Citizen citizen = FindCitizen(agent.CitizenId);
                if (citizen == null || game.Buildings.Get(agent.HomeBuildingId) == null)
                {
                    _agents.RemoveAt(i);
                    continue;
                }

                if (agent.Path.Count > 0 && agent.PathIndex < agent.Path.Count)
                {
                    GridPos cell = agent.Path[agent.PathIndex];
                    if (!game.Roads.IsWalkable(cell.X, cell.Y))
                    {
                        agent.Active = false;
                        _agents.RemoveAt(i);
                    }
                }
            }
        }

        /// <summary>
        /// Finds the citizen using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The citizen</returns>
        private Citizen FindCitizen(int id)
        {
            for (int i = 0; i < _citizens.Count; i++)
            {
                if (_citizens[i].Id == id)
                {
                    return _citizens[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Agents the exists using the specified citizen id
        /// </summary>
        /// <param name="citizenId">The citizen id</param>
        /// <returns>The bool</returns>
        private bool AgentExists(int citizenId)
        {
            for (int i = 0; i < _agents.Count; i++)
            {
                if (_agents[i].Active && _agents[i].CitizenId == citizenId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Calculates the housing using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private void CalculateHousing(CityGame game)
        {
            float capacity = 0f;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (b.IsOperational && b.Definition.ResidentCapacity > 0)
                {
                    capacity += b.ResidentCapacity;
                }
            }

            HousingCapacity = Math.Max(0f, capacity);
            if (game.Employment != null)
            {
                JobCapacity = game.Employment.TotalJobs;
            }
        }

        /// <summary>
        /// Assigns the homes using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private void AssignHomes(CityGame game)
        {
            List<Building> homes = new List<Building>();
            int[] remaining = new int[game.Buildings.Count];
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                b.Occupants = 0;
                if (!b.IsOperational || b.Definition.ResidentCapacity <= 0)
                {
                    continue;
                }

                int slots = (int)Math.Floor(b.ResidentCapacity + 0.001f);
                if (slots > 0)
                {
                    homes.Add(b);
                    remaining[homes.Count - 1] = slots;
                }
            }

            // Keep existing valid homes when possible.
            List<Citizen> homeless = new List<Citizen>();
            for (int i = 0; i < _citizens.Count; i++)
            {
                Citizen c = _citizens[i];
                bool assigned = false;
                if (c.HomeBuildingId > 0)
                {
                    for (int h = 0; h < homes.Count; h++)
                    {
                        if (homes[h].Id == c.HomeBuildingId && remaining[h] > 0)
                        {
                            remaining[h]--;
                            homes[h].Occupants++;
                            assigned = true;
                            break;
                        }
                    }
                }

                if (!assigned)
                {
                    homeless.Add(c);
                }
            }

            for (int i = 0; i < homeless.Count; i++)
            {
                Citizen c = homeless[i];
                bool assigned = false;
                for (int h = 0; h < homes.Count; h++)
                {
                    if (remaining[h] > 0)
                    {
                        remaining[h]--;
                        homes[h].Occupants++;
                        c.HomeBuildingId = homes[h].Id;
                        assigned = true;
                        break;
                    }
                }

                if (!assigned)
                {
                    c.HomeBuildingId = 0;
                }
            }

            int occupied = 0;
            for (int h = 0; h < homes.Count; h++)
            {
                occupied += homes[h].Occupants;
            }

            HousingOccupied = occupied;
        }

        /// <summary>
        /// Adds the new citizens using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="count">The count</param>
        private void AddNewCitizens(CityGame game, int count)
        {
            List<Building> homes = new List<Building>();
            int[] remaining = new int[game.Buildings.Count];
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (b.IsOperational && b.Definition.ResidentCapacity > 0)
                {
                    int slots = (int)Math.Floor(b.ResidentCapacity + 0.001f) - b.Occupants;
                    if (slots > 0)
                    {
                        homes.Add(b);
                        remaining[homes.Count - 1] = slots;
                    }
                }
            }

            int cursor = 0;
            for (int n = 0; n < count && cursor < homes.Count; n++)
            {
                while (cursor < homes.Count && remaining[cursor] <= 0)
                {
                    cursor++;
                }

                if (cursor >= homes.Count)
                {
                    break;
                }

                Building home = homes[cursor];
                remaining[cursor]--;
                home.Occupants++;
                int id = _nextCitizenId++;
                int ageRoll = _random.Range(0, 100);
                int age = ageRoll < 18 ? _random.Range(6, 18) :
                    ageRoll < 34 ? _random.Range(18, 25) :
                    ageRoll < 88 ? _random.Range(25, 65) : _random.Range(65, 82);
                Citizen citizen = new Citizen
                {
                    Id = id,
                    Age = age,
                    HomeBuildingId = home.Id,
                    Education = CityConfig.Clamp(_random.Range(0.15f, 0.55f), 0f, 1f),
                    Health = _random.Range(72f, 94f),
                    Happiness = AverageHappiness,
                    Satisfaction = AverageSatisfaction,
                    IsStudent = age >= 6 && age < 18
                };
                _citizens.Add(citizen);
            }
        }

        /// <summary>
        /// Removes the citizens using the specified count
        /// </summary>
        /// <param name="count">The count</param>
        /// <param name="housingOverflow">The housing overflow</param>
        private void RemoveCitizens(int count, bool housingOverflow)
        {
            for (int n = 0; n < count && _citizens.Count > 0; n++)
            {
                int index = _random.Range(0, _citizens.Count);
                Citizen removed = _citizens[index];
                Building home = null;
                _ = home;
                _citizens.RemoveAt(index);
            }
        }

        /// <summary>
        /// Updates the citizen state using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private void UpdateCitizenState(CityGame game)
        {
            float epidemic = game.Events != null && game.Events.IsActive(CityEventKind.Epidemic) ? 18f : 0f;
            for (int i = 0; i < _citizens.Count; i++)
            {
                Citizen c = _citizens[i];
                Building home = game.Buildings.Get(c.HomeBuildingId);
                float district = 50f;
                float eduCov = 0f;
                float healthCov = 0f;
                float parkCov = 0f;
                float securityCov = 0f;
                if (home != null)
                {
                    if (game.Happiness != null)
                    {
                        district = game.Happiness.GetHappinessAt(home.CenterGridX, home.CenterGridY);
                    }

                    eduCov = game.Education != null
                        ? game.Education.GetCoverageAt(game.Map, home.CenterGridX, home.CenterGridY)
                        : 0f;
                    healthCov = game.Healthcare != null
                        ? game.Healthcare.GetCoverageAt(game.Map, home.CenterGridX, home.CenterGridY)
                        : 0f;
                    parkCov = game.Parks != null
                        ? game.Parks.GetCoverageAt(game.Map, home.CenterGridX, home.CenterGridY)
                        : 0f;
                    securityCov = game.Police != null
                        ? game.Police.GetCoverageAt(game.Map, home.CenterGridX, home.CenterGridY)
                        : 0f;
                }

                float pollution = game.Pollution != null && home != null
                    ? game.Pollution.GetAverageAround(home.CenterGridX, home.CenterGridY, 2)
                    : 0f;
                bool powerOk = home == null || !home.Definition.RequiresPower ||
                               home.PowerState == PowerState.Powered ||
                               home.PowerState == PowerState.Overloaded;
                bool waterOk = home == null || !home.Definition.RequiresWater ||
                               home.WaterState == WaterState.Connected ||
                               home.WaterState == WaterState.LowSupply;
                float utility = (powerOk ? 0.5f : 0.1f) + (waterOk ? 0.5f : 0.1f);
                c.Needs.Housing = home != null ? 0.85f : 0.15f;
                c.Needs.Food = c.IsEmployed || c.Age < 18 ? 0.78f : 0.55f;
                c.Needs.Utilities = utility;
                c.Needs.Services = (healthCov * 0.5f + eduCov * 0.3f + securityCov * 0.2f);
                c.Needs.Leisure = parkCov;
                c.Needs.Safety = securityCov;
                c.Needs.Clamp();

                float healthTarget = 55f + healthCov * 28f + utility * 10f - pollution * 0.14f - epidemic;
                if (c.Age >= 65) healthTarget -= 10f;
                c.Health = CityConfig.Clamp(c.Health + (healthTarget - c.Health) * 0.18f, 0f, 100f);
                bool student = c.Age >= 6 && (c.Age < 22 || c.IsStudent);
                c.IsStudent = student;
                if (student && eduCov > 0.01f)
                {
                    c.Education = CityConfig.Clamp(c.Education + 0.035f * eduCov, 0f, 1f);
                }

                c.Satisfaction = district;
                float employmentContribution = c.IsWorkingAge ? (c.IsEmployed ? 9f : -10f) : 0f;
                c.Happiness = CityConfig.Clamp(district * 0.72f + c.Health * 0.12f + c.Education * 10f +
                                               employmentContribution + (c.Needs.Average - 0.55f) * 12f, 0f, 100f);
            }
        }

        /// <summary>
        /// Recalculates the age counts
        /// </summary>
        private void RecalculateAgeCounts()
        {
            SchoolAgePopulation = 0;
            UniversityAgePopulation = 0;
            WorkingAgePopulation = 0;
            for (int i = 0; i < _citizens.Count; i++)
            {
                Citizen c = _citizens[i];
                if (c.Age >= 6 && c.Age < 18) SchoolAgePopulation++;
                if (c.Age >= 18 && c.Age < 25) UniversityAgePopulation++;
                if (c.Age >= 18 && c.Age < 65) WorkingAgePopulation++;
            }
        }

        /// <summary>
        /// Updates the demand using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private void UpdateDemand(CityGame game)
        {
            int commercialJobs = 0;
            int industrialJobs = 0;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational)
                {
                    continue;
                }

                if (b.Definition.Category == BuildingCategory.Commercial) commercialJobs += (int)b.JobCapacity;
                if (b.Definition.Category == BuildingCategory.Industrial) industrialJobs += (int)b.JobCapacity;
            }

            float occupancy = HousingCapacity > 0f
                ? CityConfig.Clamp(Population / HousingCapacity, 0f, 1.2f)
                : 0f;
            float jobOpportunity = JobCapacity > 0
                ? CityConfig.Clamp((JobCapacity - EmployedCount) / (float)Math.Max(1, JobCapacity), 0f, 1f)
                : 0f;
            float happinessFactor = CityConfig.Clamp((AverageHappiness - 50f) / 100f, -0.6f, 0.6f);
            float resTax = game.Economy != null && game.Economy.Tax != null ? game.Economy.Tax.ResidentialTax : 0.1f;
            float comTax = game.Economy != null && game.Economy.Tax != null ? game.Economy.Tax.CommercialTax : 0.1f;
            float indTax = game.Economy != null && game.Economy.Tax != null ? game.Economy.Tax.IndustrialTax : 0.1f;
            float taxResPenalty = CityConfig.Clamp((resTax - 0.1f) / 0.35f, 0f, 1f) * 0.35f;
            float taxComPenalty = CityConfig.Clamp((comTax - 0.1f) / 0.35f, 0f, 1f) * 0.30f;
            float taxIndPenalty = CityConfig.Clamp((indTax - 0.1f) / 0.35f, 0f, 1f) * 0.30f;
            float eventRes = game.Events != null ? game.Events.ResidentialDemandBonus : 0f;
            float eventCom = game.Events != null ? game.Events.CommercialDemandBonus : 0f;
            float eventInd = game.Events != null ? game.Events.IndustrialDemandBonus : 0f;

            ResidentialDemand = CityConfig.Clamp(0.58f + jobOpportunity * 0.26f + happinessFactor * 0.22f -
                                                 occupancy * 0.48f - taxResPenalty + eventRes, 0.03f, 1f);
            float commercialGap = Population > 0
                ? (Population * 0.16f - commercialJobs) / Math.Max(25f, Population * 0.16f)
                : 0f;
            CommercialDemand = CityConfig.Clamp(0.22f + commercialGap * 0.58f - taxComPenalty + eventCom +
                                               (Population > 0 && commercialJobs == 0 ? 0.16f : 0f), 0.03f, 1f);
            float industrialGap = Population > 0
                ? (Population * 0.20f - industrialJobs) / Math.Max(25f, Population * 0.20f)
                : 0f;
            IndustrialDemand = CityConfig.Clamp(0.22f + industrialGap * 0.58f + UnemploymentRate * 0.22f -
                                               taxIndPenalty + eventInd, 0.03f, 1f);
        }

        /// <summary>
        /// Updates the averages
        /// </summary>
        private void UpdateAverages()
        {
            if (_citizens.Count == 0)
            {
                AverageHealth = 0f;
                AverageEducation = 0f;
                AverageIncome = 0f;
                AverageSatisfaction = AverageHappiness;
                return;
            }

            float health = 0f;
            float education = 0f;
            float income = 0f;
            float happiness = 0f;
            float satisfaction = 0f;
            for (int i = 0; i < _citizens.Count; i++)
            {
                Citizen c = _citizens[i];
                health += c.Health;
                education += c.Education;
                income += c.Income;
                happiness += c.Happiness;
                satisfaction += c.Satisfaction;
            }

            AverageHealth = health / _citizens.Count;
            AverageEducation = education / _citizens.Count;
            AverageIncome = income / _citizens.Count;
            AverageSatisfaction = satisfaction / _citizens.Count;
            if (AverageHappiness <= 0f)
            {
                AverageHappiness = happiness / _citizens.Count;
            }
        }
    }
}
