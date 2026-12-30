// --------------------------------------------------------------------------
//  File: BuildingDatabase.cs
//  Alis: METROPOLIS - CITY ARCHITECT - extensible building catalog
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Extensible catalogue of residential, commercial, industrial, service and decoration buildings.</summary>
    public static class BuildingDatabase
    {
        /// <summary>
        /// The building definition
        /// </summary>
        private static readonly List<BuildingDefinition> Definitions = new List<BuildingDefinition>();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly Dictionary<string, BuildingDefinition> ById =
            new Dictionary<string, BuildingDefinition>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of the <see cref="BuildingDatabase"/> class
        /// </summary>
        static BuildingDatabase()
        {
            ResetDefaults();
        }

        /// <summary>Gets all definitions in catalogue order.</summary>
        public static IReadOnlyList<BuildingDefinition> All => Definitions;

        /// <summary>Gets definition count.</summary>
        public static int Count => Definitions.Count;

        /// <summary>Registers a custom definition, replacing an existing id when requested.</summary>
        public static void Register(BuildingDefinition definition, bool replace = false)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.Id))
            {
                return;
            }

            if (string.IsNullOrEmpty(definition.SpriteResource))
            {
                definition.SpriteResource = "Buildings/" + definition.Id.ToLowerInvariant() + ".bmp";
            }

            if (ById.TryGetValue(definition.Id, out BuildingDefinition existing))
            {
                if (!replace)
                {
                    throw new InvalidOperationException("Building id already registered: " + definition.Id);
                }

                Definitions.Remove(existing);
            }

            ById[definition.Id] = definition;
            Definitions.Add(definition);
        }

        /// <summary>Finds a definition by id or null.</summary>
        public static BuildingDefinition Get(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            return ById.TryGetValue(id, out BuildingDefinition def) ? def : null;
        }

        /// <summary>Returns definitions of a category.</summary>
        public static List<BuildingDefinition> ByCategory(BuildingCategory category)
        {
            List<BuildingDefinition> result = new List<BuildingDefinition>();
            for (int i = 0; i < Definitions.Count; i++)
            {
                if (Definitions[i].Category == category)
                {
                    result.Add(Definitions[i]);
                }
            }

            return result;
        }

        /// <summary>Rebuilds the default balanced catalogue.</summary>
        public static void ResetDefaults()
        {
            Definitions.Clear();
            ById.Clear();
            // Residential
            Add("SMALL_HOUSE", "Small House", BuildingCategory.Residential, 500, 2, 2, 4, 0, 2, 2, 4, 2, "A modest starter home for four residents.");
            Add("FAMILY_HOUSE", "Family House", BuildingCategory.Residential, 1200, 2, 2, 8, 0, 4, 3, 8, 2, "A larger family home with a small garden.");
            Add("APARTMENT", "Apartment Building", BuildingCategory.Residential, 4000, 3, 3, 30, 2, 10, 10, 28, 2, "Medium-density apartments housing thirty citizens.");
            Add("LARGE_APARTMENT", "Large Apartment", BuildingCategory.Residential, 9000, 4, 4, 80, 4, 24, 24, 65, 3, "A dense residential block for eighty citizens.");
            Add("SKYSCRAPER", "Skyscraper", BuildingCategory.Residential, 35000, 4, 4, 250, 8, 70, 70, 240, 4, "A landmark residential tower housing 250 citizens.");

            // Commercial
            Add("SHOP", "Small Shop", BuildingCategory.Commercial, 1500, 2, 2, 0, 5, 3, 2, 10, 2, "A neighbourhood shop providing five jobs.", noise: 2);
            Add("SUPERMARKET", "Supermarket", BuildingCategory.Commercial, 5000, 3, 3, 0, 20, 8, 5, 35, 3, "A busy supermarket with twenty jobs.", noise: 4);
            Add("RESTAURANT", "Restaurant", BuildingCategory.Commercial, 2500, 2, 2, 0, 10, 4, 4, 18, 2, "A local restaurant offering ten jobs.", noise: 3);
            Add("SHOPPING_CENTER", "Shopping Center", BuildingCategory.Commercial, 20000, 4, 4, 0, 80, 25, 15, 140, 4, "A large retail destination with eighty jobs.", noise: 8);
            Add("OFFICE_BUILDING", "Office Building", BuildingCategory.Commercial, 12000, 3, 3, 0, 50, 18, 10, 90, 3, "Professional offices employing fifty workers.", noise: 2);
            Add("COMMERCIAL_TOWER", "Commercial Tower", BuildingCategory.Commercial, 30000, 4, 4, 0, 120, 35, 20, 210, 4, "A high-rise business tower with 120 jobs.", noise: 4, tourism: 4);

            // Industrial
            Add("SMALL_FACTORY", "Small Factory", BuildingCategory.Industrial, 4000, 3, 3, 0, 20, 10, 6, 28, 3, "Light manufacturing with moderate pollution.", air: 8, noise: 6, waterPollution: 3, goods: 10);
            Add("FACTORY", "Factory", BuildingCategory.Industrial, 12000, 4, 4, 0, 60, 30, 18, 85, 4, "Heavy industry providing sixty jobs and significant pollution.", air: 25, noise: 14, waterPollution: 10, goods: 30);
            Add("WAREHOUSE", "Warehouse", BuildingCategory.Industrial, 3500, 3, 3, 0, 10, 4, 2, 20, 2, "Logistics storage with ten jobs.", air: 2, noise: 3, goods: 5);
            Add("POWER_PLANT", "Coal Power Plant", BuildingCategory.Industrial, 15000, 4, 4, 0, 25, 0, 8, 140, 6, "Coal generation plant producing 100 MW with heavy emissions.", powerOutput: 100, air: 35, noise: 18, waterPollution: 8, requiresPower: false, requiresWater: false, powerGenerator: true);
            Add("RECYCLING_PLANT", "Recycling Plant", BuildingCategory.Industrial, 10000, 3, 3, 0, 20, 8, 6, 65, 3, "Recycles waste with low pollution and twenty jobs.", air: 4, noise: 4, goods: 15, requiresWater: true);

            // Services and utilities
            Add("POLICE_STATION", "Police Station", BuildingCategory.Services, 8000, 3, 3, 0, 15, 8, 5, 60, 9, "Reduces crime within its coverage radius.", security: 8);
            Add("FIRE_STATION", "Fire Station", BuildingCategory.Services, 8000, 3, 3, 0, 15, 7, 6, 60, 9, "Dispatches fire crews and suppresses building fires.", fire: 8);
            Add("HOSPITAL", "Hospital", BuildingCategory.Services, 18000, 4, 4, 0, 45, 18, 14, 170, 11, "Large medical centre with 300 patient capacity.", patients: 300);
            Add("CLINIC", "Clinic", BuildingCategory.Services, 6000, 2, 2, 0, 10, 5, 4, 45, 6, "Neighbourhood clinic with 80 patient capacity.", patients: 80);
            Add("MEDICAL_CENTER", "Medical Center", BuildingCategory.Services, 14000, 3, 3, 0, 30, 12, 9, 120, 9, "Specialised medical centre with 180 patient capacity.", patients: 180);
            Add("SCHOOL", "Primary School", BuildingCategory.Services, 5000, 3, 3, 0, 15, 6, 4, 55, 8, "Primary education campus for 180 students.", students: 180, education: 1);
            Add("HIGH_SCHOOL", "High School", BuildingCategory.Services, 9000, 3, 3, 0, 25, 9, 6, 80, 9, "Secondary education campus for 220 students.", students: 220, education: 2);
            Add("UNIVERSITY", "University", BuildingCategory.Services, 16000, 4, 4, 0, 45, 16, 10, 150, 11, "Higher education campus for 300 students.", students: 300, education: 3);
            Add("PARK", "Small Park", BuildingCategory.Services, 800, 2, 2, 0, 2, 0, 1, 12, 5, "Green public space", park: 3, requiresPower: false, requiresWater: false, requiresRoad: false, airAbsorb: 2, noiseAbsorb: 2);
            Add("PLAYGROUND", "Playground", BuildingCategory.Services, 1800, 2, 2, 0, 2, 0, 0, 20, 5, "Play area improving family life", park: 2, requiresPower: false, requiresWater: false, requiresRoad: false, airAbsorb: 1, noiseAbsorb: 1);
            Add("LARGE_PARK", "Large Park", BuildingCategory.Services, 3500, 3, 3, 0, 5, 0, 2, 35, 8, "Large park with trees and walking paths", park: 5, requiresRoad: false, airAbsorb: 5, noiseAbsorb: 4);
            Add("PLAZA", "Plaza", BuildingCategory.Services, 2500, 3, 3, 0, 4, 2, 2, 28, 6, "Civic plaza for events and leisure", park: 4, requiresRoad: false, airAbsorb: 1, noiseAbsorb: 1);
            Add("BOTANICAL_GARDEN", "Botanical Garden", BuildingCategory.Services, 6000, 4, 4, 0, 10, 0, 4, 60, 9, "Botanical garden with high air quality benefits", park: 7, requiresRoad: false, airAbsorb: 8, noiseAbsorb: 5, tourism: 5);
            Add("SPORTS_CENTER", "Sports Center", BuildingCategory.Services, 9000, 4, 4, 0, 20, 10, 8, 80, 8, "Recreation and sports complex", park: 5, requiresRoad: true, airAbsorb: 1, noiseAbsorb: 2, tourism: 2);
            Add("BUS_STATION", "Bus Station", BuildingCategory.Services, 7000, 3, 3, 0, 15, 5, 3, 55, 8, "Public bus terminal improving neighbourhood transport.", transport: 4, requiresRoad: true);
            Add("TRAIN_STATION", "Train Station", BuildingCategory.Services, 16000, 4, 4, 0, 30, 12, 6, 120, 12, "Regional rail station with wide transport coverage.", transport: 8, requiresRoad: true, tourism: 3);
            Add("WATER_TOWER", "Water Tower", BuildingCategory.Services, 4500, 2, 2, 0, 5, 3, 0, 30, 5, "Stores water and extends the distribution network.", waterStorage: 80, waterNode: true, requiresWater: false);
            Add("WATER_PUMP", "Water Pump", BuildingCategory.Services, 3500, 2, 2, 0, 6, 5, 0, 35, 4, "Pumps 60 units of water when placed near a water body.", waterOutput: 60, waterNode: true, needsWaterSource: true, requiresWater: false);
            Add("WATER_TREATMENT_PLANT", "Water Treatment Plant", BuildingCategory.Services, 12000, 4, 4, 0, 18, 10, 0, 90, 5, "Improves water quality and network supply efficiency.", waterNode: true, waterTreatment: 0.25f, requiresWater: false);
            Add("WATER_PIPE", "Water Pipe", BuildingCategory.Services, 80, 1, 1, 0, 0, 0, 0, 1, 0, "Connects water pumps, towers and treatment plants to buildings.", pipe: true, requiresPower: false, requiresWater: false, requiresRoad: false);
            Add("POWER_SUBSTATION", "Power Substation", BuildingCategory.Services, 3000, 2, 2, 0, 3, 1, 0, 25, 5, "Relays and distributes electricity through a local grid.", powerNode: true, requiresPower: false, requiresWater: false, requiresRoad: true);
            Add("SOLAR_PLANT", "Solar Plant", BuildingCategory.Services, 8000, 3, 3, 0, 10, 0, 0, 50, 4, "Clean solar generation producing up to 45 MW in daylight.", powerOutput: 45, powerGenerator: true, requiresPower: false, requiresWater: false, requiresRoad: true);
            Add("WIND_TURBINE", "Wind Turbine", BuildingCategory.Services, 6000, 2, 2, 0, 5, 0, 0, 35, 3, "Wind turbine producing up to 35 MW depending on weather.", powerOutput: 35, powerGenerator: true, requiresPower: false, requiresWater: false, requiresRoad: true, noise: 1);

            // Decoration
            Add("TREE", "Tree", BuildingCategory.Decoration, 100, 1, 1, 0, 0, 0, 0, 1, 2, "Tree improving air quality and neighbourhood appeal.", park: 1, airAbsorb: 2, noiseAbsorb: 1, requiresPower: false, requiresWater: false, requiresRoad: false, decoration: true);
            Add("BENCH", "Bench", BuildingCategory.Decoration, 60, 1, 1, 0, 0, 0, 0, 1, 1, "Small public bench.", park: 0.5f, requiresPower: false, requiresWater: false, requiresRoad: false, decoration: true);
            Add("LAMP", "Street Lamp", BuildingCategory.Decoration, 150, 1, 1, 0, 0, 1, 0, 1, 3, "Street lamp lighting the neighbourhood at night.", park: 0.5f, requiresWater: false, requiresRoad: false, decoration: true);
            Add("FOUNTAIN", "Fountain", BuildingCategory.Decoration, 600, 2, 2, 0, 0, 0, 1, 6, 3, "Decorative fountain and public gathering point.", park: 2, requiresPower: false, requiresRoad: false, decoration: true);
            Add("GARDEN", "Garden", BuildingCategory.Decoration, 400, 2, 2, 0, 0, 0, 2, 4, 2, "Flower garden improving air and leisure.", park: 1.5f, requiresPower: false, requiresRoad: false, decoration: true, airAbsorb: 1);
            Add("PATH", "Stone Path", BuildingCategory.Decoration, 15, 1, 1, 0, 0, 0, 0, 0, 1, "Decorative stone walkway.", requiresPower: false, requiresWater: false, requiresRoad: false, decoration: true);
        }

        /// <summary>
        /// Adds the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="category">The category</param>
        /// <param name="cost">The cost</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="residents">The residents</param>
        /// <param name="jobs">The jobs</param>
        /// <param name="power">The power</param>
        /// <param name="water">The water</param>
        /// <param name="maintenance">The maintenance</param>
        /// <param name="radius">The radius</param>
        /// <param name="description">The description</param>
        /// <param name="students">The students</param>
        /// <param name="patients">The patients</param>
        /// <param name="powerOutput">The power output</param>
        /// <param name="waterOutput">The water output</param>
        /// <param name="waterStorage">The water storage</param>
        /// <param name="air">The air</param>
        /// <param name="noise">The noise</param>
        /// <param name="waterPollution">The water pollution</param>
        /// <param name="park">The park</param>
        /// <param name="security">The security</param>
        /// <param name="fire">The fire</param>
        /// <param name="education">The education</param>
        /// <param name="transport">The transport</param>
        /// <param name="tourism">The tourism</param>
        /// <param name="goods">The goods</param>
        /// <param name="airAbsorb">The air absorb</param>
        /// <param name="noiseAbsorb">The noise absorb</param>
        /// <param name="waterTreatment">The water treatment</param>
        /// <param name="requiresPower">The requires power</param>
        /// <param name="requiresWater">The requires water</param>
        /// <param name="requiresRoad">The requires road</param>
        /// <param name="powerGenerator">The power generator</param>
        /// <param name="powerNode">The power node</param>
        /// <param name="waterNode">The water node</param>
        /// <param name="pipe">The pipe</param>
        /// <param name="needsWaterSource">The needs water source</param>
        /// <param name="decoration">The decoration</param>
        private static void Add(string id, string name, BuildingCategory category, int cost, int width, int height,
            int residents, int jobs, int power, int water, int maintenance, int radius, string description,
            int students = 0, int patients = 0, int powerOutput = 0, int waterOutput = 0, int waterStorage = 0,
            int air = 0, int noise = 0, int waterPollution = 0, float park = 0, int security = 0, int fire = 0,
            int education = 0, int transport = 0, int tourism = 0, int goods = 0, int airAbsorb = 0,
            int noiseAbsorb = 0, float waterTreatment = 0f, bool requiresPower = true, bool requiresWater = true,
            bool requiresRoad = true, bool powerGenerator = false, bool powerNode = false, bool waterNode = false,
            bool pipe = false, bool needsWaterSource = false, bool decoration = false)
        {
            BuildingDefinition def = new BuildingDefinition
            {
                Id = id,
                Name = name,
                Category = category,
                Cost = cost,
                Width = width,
                Height = height,
                ResidentCapacity = residents,
                JobCapacity = jobs,
                PowerConsumption = power,
                WaterConsumption = water,
                Maintenance = maintenance,
                InfluenceRadius = radius,
                Description = description,
                StudentCapacity = students,
                PatientCapacity = patients,
                PowerOutput = powerOutput,
                WaterOutput = waterOutput,
                WaterStorage = waterStorage,
                PollutionAir = air,
                PollutionNoise = noise,
                PollutionWater = waterPollution,
                ParkQuality = park,
                SecurityStrength = security,
                FireResponse = fire,
                EducationLevel = education,
                TransportQuality = transport,
                TourismValue = tourism,
                GoodsProduction = goods,
                AirAbsorption = airAbsorb,
                NoiseAbsorption = noiseAbsorb,
                WaterTreatmentBonus = waterTreatment,
                RequiresPower = requiresPower,
                RequiresWater = requiresWater,
                RequiresRoad = requiresRoad,
                IsPowerGenerator = powerGenerator,
                IsPowerNode = powerNode,
                IsWaterNode = waterNode,
                IsWaterPipe = pipe,
                NeedsWaterSource = needsWaterSource,
                IsPark = park > 0,
                IsDecoration = decoration,
                SpriteResource = "Buildings/" + id.ToLowerInvariant() + ".bmp",
                Animations = powerGenerator || category == BuildingCategory.Industrial ? 4 : 1
            };
            Register(def);
        }
    }
}
