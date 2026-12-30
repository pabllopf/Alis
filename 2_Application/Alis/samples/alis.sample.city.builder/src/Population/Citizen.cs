// --------------------------------------------------------------------------
//  File: Citizen.cs
//  Alis: METROPOLIS - CITY ARCHITECT - aggregate citizen records and visual agents
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Simulated citizen needs in [0, 1].</summary>
    public sealed class CitizenNeeds
    {
        /// <summary>
        /// Gets or sets the value of the housing
        /// </summary>
        public float Housing { get; set; } = 0.7f;
        /// <summary>
        /// Gets or sets the value of the food
        /// </summary>
        public float Food { get; set; } = 0.7f;
        /// <summary>
        /// Gets or sets the value of the utilities
        /// </summary>
        public float Utilities { get; set; } = 0.7f;
        /// <summary>
        /// Gets or sets the value of the services
        /// </summary>
        public float Services { get; set; } = 0.7f;
        /// <summary>
        /// Gets or sets the value of the leisure
        /// </summary>
        public float Leisure { get; set; } = 0.7f;
        /// <summary>
        /// Gets or sets the value of the safety
        /// </summary>
        public float Safety { get; set; } = 0.7f;

        /// <summary>Gets average need satisfaction.</summary>
        public float Average => (Housing + Food + Utilities + Services + Leisure + Safety) / 6f;

        /// <summary>Clamps every need value.</summary>
        public void Clamp()
        {
            Housing = CityConfig.Clamp(Housing, 0f, 1f);
            Food = CityConfig.Clamp(Food, 0f, 1f);
            Utilities = CityConfig.Clamp(Utilities, 0f, 1f);
            Services = CityConfig.Clamp(Services, 0f, 1f);
            Leisure = CityConfig.Clamp(Leisure, 0f, 1f);
            Safety = CityConfig.Clamp(Safety, 0f, 1f);
        }
    }

    /// <summary>Complete simulated resident record.</summary>
    public sealed class Citizen
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// Gets or sets the value of the age
        /// </summary>
        public int Age { get; set; }
        /// <summary>
        /// Gets or sets the value of the home building id
        /// </summary>
        public int HomeBuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the job building id
        /// </summary>
        public int JobBuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the income
        /// </summary>
        public float Income { get; set; }
        /// <summary>
        /// Gets or sets the value of the needs
        /// </summary>
        public CitizenNeeds Needs { get; set; } = new CitizenNeeds();
        /// <summary>
        /// Gets or sets the value of the satisfaction
        /// </summary>
        public float Satisfaction { get; set; } = 65f;
        /// <summary>
        /// Gets or sets the value of the health
        /// </summary>
        public float Health { get; set; } = 85f;
        /// <summary>
        /// Gets or sets the value of the education
        /// </summary>
        public float Education { get; set; } = 0.35f;
        /// <summary>
        /// Gets or sets the value of the happiness
        /// </summary>
        public float Happiness { get; set; } = 65f;
        /// <summary>
        /// Gets or sets the value of the is student
        /// </summary>
        public bool IsStudent { get; set; }
        /// <summary>
        /// Gets the value of the is employed
        /// </summary>
        public bool IsEmployed => JobBuildingId > 0;
        /// <summary>
        /// Gets the value of the is working age
        /// </summary>
        public bool IsWorkingAge => Age >= 18 && Age < 65;
        /// <summary>
        /// Gets the value of the is school age
        /// </summary>
        public bool IsSchoolAge => Age >= 6 && Age < 18;
        /// <summary>
        /// Gets the value of the is university age
        /// </summary>
        public bool IsUniversityAge => Age >= 18 && Age < 25;
    }

    /// <summary>Visual citizen agent walking along valid street/sidewalk paths near the camera.</summary>
    public sealed class CitizenAgent
    {
        /// <summary>
        /// Gets or sets the value of the id
        /// </summary>
        public int Id { get; set; }
        /// <summary>
        /// Gets or sets the value of the citizen id
        /// </summary>
        public int CitizenId { get; set; }
        /// <summary>
        /// Gets or sets the value of the home building id
        /// </summary>
        public int HomeBuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the destination building id
        /// </summary>
        public int DestinationBuildingId { get; set; }
        /// <summary>
        /// Gets or sets the value of the activity
        /// </summary>
        public CitizenActivity Activity { get; set; } = CitizenActivity.Home;
        /// <summary>
        /// Gets or sets the value of the path
        /// </summary>
        public List<GridPos> Path { get; set; } = new List<GridPos>();
        /// <summary>
        /// Gets or sets the value of the path index
        /// </summary>
        public int PathIndex { get; set; }
        /// <summary>
        /// Gets or sets the value of the segment progress
        /// </summary>
        public float SegmentProgress { get; set; }
        /// <summary>
        /// Gets or sets the value of the speed cells
        /// </summary>
        public float SpeedCells { get; set; } = 0.9f;
        /// <summary>
        /// Gets or sets the value of the wait seconds
        /// </summary>
        public float WaitSeconds { get; set; }
        /// <summary>
        /// Gets or sets the value of the active
        /// </summary>
        public bool Active { get; set; } = true;
        /// <summary>
        /// Gets or sets the value of the position
        /// </summary>
        public Vector2F Position { get; set; }
        /// <summary>
        /// Gets or sets the value of the color index
        /// </summary>
        public int ColorIndex { get; set; }

        /// <summary>Gets current grid cell along the path.</summary>
        public GridPos CurrentCell => Path.Count > 0 && PathIndex >= 0 && PathIndex < Path.Count
            ? Path[PathIndex]
            : GridPos.None;

        /// <summary>Gets next grid cell.</summary>
        public GridPos NextCell => PathIndex + 1 < Path.Count ? Path[PathIndex + 1] : CurrentCell;

        /// <summary>Converts travel activity to destination activity.</summary>
        public static CitizenActivity ArrivedActivity(CitizenActivity travel)
        {
            switch (travel)
            {
                case CitizenActivity.ToWork: return CitizenActivity.Working;
                case CitizenActivity.ToSchool: return CitizenActivity.School;
                case CitizenActivity.ToShop: return CitizenActivity.Shopping;
                case CitizenActivity.ToPark: return CitizenActivity.Park;
                case CitizenActivity.ToHome: return CitizenActivity.Home;
                default: return travel;
            }
        }

        /// <summary>Refreshes interpolated world position from path progress.</summary>
        public void RefreshWorldPosition()
        {
            if (Path.Count == 0)
            {
                Position = Vec.Zero;
                return;
            }

            GridPos index = Path[Math.Min(PathIndex, Path.Count - 1)];
            if (PathIndex + 1 >= Path.Count)
            {
                Position = IsoMath.GridToWorld(index.X, index.Y);
                return;
            }

            GridPos next = Path[PathIndex + 1];
            Position = Vec.Lerp(IsoMath.GridToWorld(index.X, index.Y), IsoMath.GridToWorld(next.X, next.Y),
                SegmentProgress);
        }
    }
}
