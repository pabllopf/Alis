// --------------------------------------------------------------------------
//  File:LevelSerializer.cs
//  Alis: SPHERICAL - JSON serialization for custom levels and editor clipboard
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Text.Json;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The level serializer class
    /// </summary>
    public static class LevelSerializer
    {
        /// <summary>
        /// Returns the json using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>The string</returns>
        public static string ToJson(SphericalLevelDef level)
        {
            return JsonSerializer.Serialize(level, SphericalJsonContext.Default.SphericalLevelDef);
        }

        /// <summary>
        /// Creates the json using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The </returns>
        public static SphericalLevelDef FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            SphericalLevelDef l = JsonSerializer.Deserialize(json, SphericalJsonContext.Default.SphericalLevelDef);
            if (l != null) Normalize(l);
            return l;
        }

        /// <summary>
        /// Clones the level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>The spherical level def</returns>
        public static SphericalLevelDef Clone(SphericalLevelDef level)
        {
            return level == null ? null : FromJson(ToJson(level));
        }

        /// <summary>
        /// Normalizes the l
        /// </summary>
        /// <param name="l">The </param>
        public static void Normalize(SphericalLevelDef l)
        {
            if (l.Platforms == null) l.Platforms = new System.Collections.Generic.List<PlatformDef>();
            if (l.Objects == null) l.Objects = new System.Collections.Generic.List<DynamicObjectDef>();
            if (l.Mechanisms == null) l.Mechanisms = new System.Collections.Generic.List<MechanismDef>();
            if (l.Hazards == null) l.Hazards = new System.Collections.Generic.List<HazardDef>();
            if (l.Pickups == null) l.Pickups = new System.Collections.Generic.List<PickupDef>();
            if (l.GravityZones == null) l.GravityZones = new System.Collections.Generic.List<GravityZoneDef>();
            if (l.Checkpoints == null) l.Checkpoints = new System.Collections.Generic.List<CheckpointDef>();
            if (l.Secrets == null) l.Secrets = new System.Collections.Generic.List<SecretDef>();
            if (l.Wires == null) l.Wires = new System.Collections.Generic.List<WireDef>();
            if (l.Ropes == null) l.Ropes = new System.Collections.Generic.List<RopeDef>();
            if (l.AllowedSpheres == null || l.AllowedSpheres.Count == 0) l.AllowedSpheres = new System.Collections.Generic.List<SphereType> { l.StartSphere };
            if (l.GoalRadius < 8f) l.GoalRadius = 26f;
            if (l.Width < 320f) l.Width = 1280f;
            if (l.Height < 240f) l.Height = 720f;
            if (l.ParTime <= 0f) l.ParTime = 45f;
            if (l.GoldTime <= 0f) l.GoldTime = l.ParTime * 0.7f;
            if (string.IsNullOrEmpty(l.Id)) l.Id = "custom_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            if (string.IsNullOrEmpty(l.Name)) l.Name = "Custom Level";
        }
    }
}
