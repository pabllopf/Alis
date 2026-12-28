// --------------------------------------------------------------------------
//  File: CitizenAI.cs
//  Alis: METROPOLIS - CITY ARCHITECT - schedules and destination selection for visual citizens
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Chooses daily activities and building destinations according to work/school/shop/leisure schedules.</summary>
    public static class CitizenAI
    {
        /// <summary>Chooses an activity and destination building for a citizen.</summary>
        public static bool ChooseActivity(CityGame game, Citizen citizen, CityRandom random,
            out CitizenActivity activity, out Building destination)
        {
            activity = CitizenActivity.ToHome;
            destination = null;
            if (game == null || citizen == null || game.Buildings == null || game.Time == null)
            {
                return false;
            }

            Building home = game.Buildings.Get(citizen.HomeBuildingId);
            if (home == null)
            {
                return false;
            }

            int hour = game.Time.Hour;
            bool workHours = game.Time.IsWorkHours;
            bool schoolHours = game.Time.IsSchoolHours;
            bool commercialHours = game.Time.IsCommercialHours;
            bool night = game.Time.IsNightActivity;

            if (citizen.IsSchoolAge && schoolHours)
            {
                Building school = FindNearestOperational(game, home, b => b.Definition.StudentCapacity > 0);
                if (school != null)
                {
                    activity = CitizenActivity.ToSchool;
                    destination = school;
                    return true;
                }
            }

            if (citizen.IsWorkingAge && citizen.IsEmployed && workHours)
            {
                Building job = game.Buildings.Get(citizen.JobBuildingId);
                if (job != null && job.IsOperational)
                {
                    activity = CitizenActivity.ToWork;
                    destination = job;
                    return true;
                }
            }

            if (!night && commercialHours && random != null && random.Chance(0.28f))
            {
                Building shop = FindNearestOperational(game, home, b =>
                    b.Definition.Category == BuildingCategory.Commercial && b.Definition.JobCapacity > 0);
                if (shop != null)
                {
                    activity = CitizenActivity.ToShop;
                    destination = shop;
                    return true;
                }
            }

            if (!night && hour >= 8 && hour < 21 && random != null && random.Chance(0.24f))
            {
                Building park = FindNearestOperational(game, home, b => b.Definition.ParkQuality > 0f);
                if (park != null)
                {
                    activity = CitizenActivity.ToPark;
                    destination = park;
                    return true;
                }
            }

            activity = CitizenActivity.ToHome;
            destination = home;
            return true;
        }

        /// <summary>Finds the nearest operational building matching a predicate from a home building.</summary>
        public static Building FindNearestOperational(CityGame game, Building origin, Func<Building, bool> predicate)
        {
            Building best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (!b.IsOperational || !predicate(b) || b == origin)
                {
                    continue;
                }

                float dx = b.CenterGridX - origin.CenterGridX;
                float dy = b.CenterGridY - origin.CenterGridY;
                float distance = dx * dx + dy * dy;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = b;
                }
            }

            return best;
        }

        /// <summary>Assigns a valid walkable path between two street cells to an agent.</summary>
        public static bool AssignRoute(CityGame game, CitizenAgent agent, GridPos start, GridPos target,
            CitizenActivity travelActivity, int destinationBuildingId)
        {
            if (game == null || game.Roads == null || agent == null || !start.IsValid || !target.IsValid)
            {
                return false;
            }

            List<GridPos> path = game.Roads.FindWalkPath(start.X, start.Y, target.X, target.Y);
            if (path.Count == 0)
            {
                return false;
            }

            agent.Path = path;
            agent.PathIndex = 0;
            agent.SegmentProgress = 0f;
            agent.Activity = travelActivity;
            agent.DestinationBuildingId = destinationBuildingId;
            agent.WaitSeconds = 0f;
            agent.Active = true;
            agent.RefreshWorldPosition();
            return true;
        }
    }
}
