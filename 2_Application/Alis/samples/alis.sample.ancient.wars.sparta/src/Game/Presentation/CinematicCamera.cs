//  --------------------------------------------------------------------------
//  File:CinematicCamera.cs
//  Alis Sample RTS - semantic camera framing and movement for cinematic shots
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Globalization;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    ///     Resolves semantic anchors (player headquarters, hero, enemy gate, armies, map overview)
    ///     against the live simulation and turns a <see cref="CinematicShot" /> into pan, push-in,
    ///     pull-back, handheld drift and impact-shake camera motion.
    /// </summary>
    public static class CinematicCamera
    {
        /// <summary>Evaluates the shot's camera framing at a given elapsed time.</summary>
        /// <param name="shot">Shot data.</param>
        /// <param name="world">Simulation world being shown.</param>
        /// <param name="viewerId">Local viewer player id.</param>
        /// <param name="elapsed">Seconds elapsed in the shot.</param>
        /// <param name="realTime">Real playback clock for subtle handheld motion.</param>
        /// <param name="center">Receives the simulated camera centre.</param>
        /// <param name="zoom">Receives the camera zoom.</param>
        public static void Evaluate(CinematicShot shot, SimWorld world, int viewerId, float elapsed, float realTime,
            out Vector2 center, out float zoom)
        {
            if (shot == null)
            {
                center = world != null ? new Vector2(world.Map.Width * 0.5f, world.Map.Height * 0.5f) : Vector2.Zero;
                zoom = 1f;
                return;
            }

            float duration = MathF.Max(0.01f, shot.Duration);
            float t = Math.Clamp(elapsed / duration, 0f, 1f);
            float eased = Ease(t, shot.Easing);
            Vector2 from = ResolveAnchor(world, viewerId, shot.From);
            Vector2 to = ResolveAnchor(world, viewerId, shot.To);
            center = Vector2.Lerp(from, to, eased);
            zoom = shot.ZoomFrom + (shot.ZoomTo - shot.ZoomFrom) * eased;

            // Handheld breathing plus a decaying impact shake for battle, storm and march shots.
            float shake = ShakeFor(shot.Effect);
            float envelope = MathF.Sin(MathF.PI * t);
            center.X += MathF.Sin(realTime * 0.71f + 1.3f) * 0.035f + MathF.Sin(realTime * 7.3f) * shake * envelope;
            center.Y += MathF.Cos(realTime * 0.63f) * 0.028f + MathF.Cos(realTime * 8.1f) * shake * 0.85f * envelope;
            zoom *= 1f + MathF.Sin(realTime * 0.47f) * 0.010f + MathF.Sin(realTime * 5.9f) * shake * 0.10f * envelope;
            zoom = Math.Clamp(zoom, CameraRig.MinZoom, CameraRig.MaxZoom);
        }

        /// <summary>Applies the evaluated framing to a camera rig.</summary>
        /// <param name="camera">Camera to move.</param>
        /// <param name="shot">Shot data.</param>
        /// <param name="world">Simulation world being shown.</param>
        /// <param name="viewerId">Local viewer player id.</param>
        /// <param name="elapsed">Seconds elapsed in the shot.</param>
        /// <param name="realTime">Real playback clock.</param>
        public static void Apply(CameraRig camera, CinematicShot shot, SimWorld world, int viewerId, float elapsed, float realTime)
        {
            if (camera == null)
            {
                return;
            }

            Evaluate(shot, world, viewerId, elapsed, realTime, out Vector2 center, out float zoom);
            camera.SetZoom(zoom);
            camera.MoveTo(center.X, center.Y);
        }

        /// <summary>Resolves a semantic anchor string to simulation coordinates.</summary>
        /// <param name="world">Simulation world.</param>
        /// <param name="viewerId">Viewer player id used to distinguish allies and enemies.</param>
        /// <param name="anchor">Anchor name or <c>tile:x:y</c>.</param>
        /// <returns>Coordinates in simulation tiles.</returns>
        public static Vector2 ResolveAnchor(SimWorld world, int viewerId, string anchor)
        {
            if (world == null)
            {
                return Vector2.Zero;
            }

            Vector2 mapCenter = new Vector2(world.Map.Width * 0.5f, world.Map.Height * 0.5f);
            string key = string.IsNullOrEmpty(anchor) ? "map_overview" : anchor.Trim().ToLowerInvariant();
            if (key == "map_overview" || key == "map_center" || key == "center")
            {
                return mapCenter;
            }

            if (key == "map_north") return new Vector2(mapCenter.X, world.Map.Height * 0.25f);
            if (key == "map_south") return new Vector2(mapCenter.X, world.Map.Height * 0.75f);
            if (key == "map_west") return new Vector2(world.Map.Width * 0.25f, mapCenter.Y);
            if (key == "map_east") return new Vector2(world.Map.Width * 0.75f, mapCenter.Y);
            if (key.StartsWith("tile:", StringComparison.Ordinal))
            {
                string[] parts = key.Split(':');
                if (parts.Length == 3 &&
                    float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                    float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                {
                    return new Vector2(x, y);
                }

                return mapCenter;
            }

            bool enemy = key.StartsWith("enemy_", StringComparison.Ordinal) || key == "enemy";
            string subject = enemy ? key.Substring(Math.Min(key.Length, 6)) : key.StartsWith("player_", StringComparison.Ordinal) ? key.Substring(7) : key;
            if (subject == "base" || subject == "hq")
            {
                return FindBuildingAnchor(world, viewerId, enemy, building => building.Def != null && building.Def.PopCapBonus > 0)
                       ?? FindBuildingAnchor(world, viewerId, enemy, building => building.Def != null && !building.Def.IsWall && !building.Def.IsGate && !building.Def.IsTrap)
                       ?? (subject == "base" ? FindArmyAnchor(world, viewerId, enemy) : (Vector2?) null)
                       ?? mapCenter;
            }

            if (subject == "barracks")
            {
                return FindBuildingAnchor(world, viewerId, enemy, building => building.Def != null && building.Def.Trains.Count > 0 && !building.Def.IsDropoff)
                       ?? FindBuildingAnchor(world, viewerId, enemy, building => building.Def != null && building.Def.PopCapBonus > 0)
                       ?? mapCenter;
            }

            if (subject == "gate")
            {
                return FindBuildingAnchor(world, viewerId, enemy, building => building.Def != null && building.Def.IsGate)
                       ?? FindBuildingAnchor(world, viewerId, enemy, building => building.Def != null && building.Def.IsWall)
                       ?? FindBuildingAnchor(world, viewerId, enemy, building => building.Def != null && building.Def.PopCapBonus > 0)
                       ?? mapCenter;
            }

            if (subject == "wall")
            {
                return FindBuildingAnchor(world, viewerId, enemy, building => building.Def != null && building.Def.IsWall)
                       ?? FindBuildingAnchor(world, viewerId, enemy, building => building.Def != null && building.Def.IsGate)
                       ?? FindBuildingAnchor(world, viewerId, enemy, building => building.Def != null && building.Def.PopCapBonus > 0)
                       ?? mapCenter;
            }

            if (subject == "hero")
            {
                return FindHeroAnchor(world, viewerId, enemy)
                       ?? FindArmyAnchor(world, viewerId, enemy)
                       ?? FindBuildingAnchor(world, viewerId, enemy, building => building.Def != null && building.Def.PopCapBonus > 0)
                       ?? mapCenter;
            }

            if (subject == "army" || subject == "forces" || subject == "units")
            {
                return FindArmyAnchor(world, viewerId, enemy)
                       ?? FindBuildingAnchor(world, viewerId, enemy, building => building.Def != null && building.Def.PopCapBonus > 0)
                       ?? mapCenter;
            }

            return mapCenter;
        }

        /// <summary>
        /// Finds the matching building using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="viewerId">The viewer id</param>
        /// <param name="enemy">The enemy</param>
        /// <param name="predicate">The predicate</param>
        /// <returns>The best</returns>
        private static Building FindMatchingBuilding(SimWorld world, int viewerId, bool enemy, Func<Building, bool> predicate)
        {
            Building best = null;
            for (int i = 0; i < world.Buildings.Count; i++)
            {
                Building building = world.Buildings[i];
                if (building.IsDead || building.Def == null || !predicate(building))
                {
                    continue;
                }

                bool matchesSide = enemy
                    ? world.AreHostile(building.OwnerId, viewerId)
                    : viewerId < 0 || world.AreAllied(building.OwnerId, viewerId);
                if (!matchesSide)
                {
                    continue;
                }

                if (best == null || building.Id < best.Id)
                {
                    best = building;
                }
            }

            return best;
        }

        /// <summary>
        /// Finds the building anchor using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="viewerId">The viewer id</param>
        /// <param name="enemy">The enemy</param>
        /// <param name="predicate">The predicate</param>
        /// <returns>The vector</returns>
        private static Vector2? FindBuildingAnchor(SimWorld world, int viewerId, bool enemy, Func<Building, bool> predicate)
        {
            Building building = FindMatchingBuilding(world, viewerId, enemy, predicate);
            return building != null ? building.Center : (Vector2?) null;
        }

        /// <summary>
        /// Finds the hero anchor using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="viewerId">The viewer id</param>
        /// <param name="enemy">The enemy</param>
        /// <returns>The vector</returns>
        private static Vector2? FindHeroAnchor(SimWorld world, int viewerId, bool enemy)
        {
            for (int i = 0; i < world.Units.Count; i++)
            {
                Unit unit = world.Units[i];
                if (unit.IsDead || unit.Def == null || !unit.Def.IsHero || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0)
                {
                    continue;
                }

                bool matchesSide = enemy ? world.AreHostile(unit.OwnerId, viewerId) : viewerId < 0 || world.AreAllied(unit.OwnerId, viewerId);
                if (matchesSide)
                {
                    return unit.Pos;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds the army anchor using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="viewerId">The viewer id</param>
        /// <param name="enemy">The enemy</param>
        /// <returns>The vector</returns>
        private static Vector2? FindArmyAnchor(SimWorld world, int viewerId, bool enemy)
        {
            Vector2 sum = Vector2.Zero;
            int count = 0;
            for (int i = 0; i < world.Units.Count; i++)
            {
                Unit unit = world.Units[i];
                if (unit.IsDead || unit.Def == null || !unit.Def.IsMilitary || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0)
                {
                    continue;
                }

                bool matchesSide = enemy ? world.AreHostile(unit.OwnerId, viewerId) : viewerId < 0 || world.AreAllied(unit.OwnerId, viewerId);
                if (!matchesSide)
                {
                    continue;
                }

                sum += unit.Pos;
                count++;
            }

            return count > 0 ? sum / count : (Vector2?) null;
        }

        /// <summary>
        /// Shakes the for using the specified effect
        /// </summary>
        /// <param name="effect">The effect</param>
        /// <returns>The float</returns>
        private static float ShakeFor(string effect)
        {
            switch (effect)
            {
                case "battle": return 0.075f;
                case "storm": return 0.05f;
                case "march": return 0.03f;
                case "smoke": return 0.035f;
                case "sea": return 0.025f;
                default: return 0.015f;
            }
        }

        /// <summary>
        /// Eases the t
        /// </summary>
        /// <param name="t">The </param>
        /// <param name="easing">The easing</param>
        /// <returns>The float</returns>
        private static float Ease(float t, string easing)
        {
            switch (easing)
            {
                case "linear":
                    return t;
                case "easeIn":
                    return t * t;
                case "easeOut":
                    return 1f - (1f - t) * (1f - t);
                case "smooth":
                    return t * t * t * (t * (t * 6f - 15f) + 10f);
                default:
                    return t * t * (3f - 2f * t);
            }
        }
    }
}
