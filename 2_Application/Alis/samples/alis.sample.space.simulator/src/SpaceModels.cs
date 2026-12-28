// --------------------------------------------------------------------------
//  File:SpaceModels.cs
//  Alis: Planetary System Simulator - models, properties and events
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Definition;

namespace Alis.Sample.Space.Simulator
{
    /// <summary>Identifies the active screen of the planetary system simulator.</summary>
    public enum SpaceScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Interactive planetary system view.</summary>
        Simulator,

        /// <summary>Paused simulator overlay.</summary>
        Paused
    }

    /// <summary>Kind of body in the simulated planetary system.</summary>
    public enum SpaceBodyKind
    {
        /// <summary>Central star.</summary>
        Star,

        /// <summary>Orbiting planet.</summary>
        Planet
    }

    /// <summary>Editable properties exposed by the inspector.</summary>
    public enum SpacePropertyId
    {
        /// <summary>Solar mass.</summary>
        StarMass,

        /// <summary>Solar radius.</summary>
        StarRadius,

        /// <summary>Effective stellar temperature.</summary>
        StarTemperature,

        /// <summary>Orbital semi-major axis in AU.</summary>
        Distance,

        /// <summary>Orbital eccentricity.</summary>
        Eccentricity,

        /// <summary>Orbital period in Earth days.</summary>
        OrbitalPeriod,

        /// <summary>Planet mass in Earth masses.</summary>
        Mass,

        /// <summary>Planet radius in Earth radii.</summary>
        Radius,

        /// <summary>Axial tilt in degrees.</summary>
        AxialTilt,

        /// <summary>Perihelion orientation in degrees.</summary>
        OrbitRotation,

        /// <summary>Initial mean anomaly / phase in degrees.</summary>
        Phase,

        /// <summary>Sprite tint index.</summary>
        Tint,

        /// <summary>Earth-Moon distance in kilometres.</summary>
        MoonDistance,

        /// <summary>Moon orbital period in Earth days.</summary>
        MoonPeriod,

        /// <summary>Moon radius in Earth radii.</summary>
        MoonRadius,

        /// <summary>Whether Earth's Moon is shown.</summary>
        ShowMoon,

        /// <summary>Simulation speed in simulated days per real second.</summary>
        TimeSpeed,

        /// <summary>Whether Kepler's third law couples distance and period.</summary>
        KeplerLaw,

        /// <summary>Whether orbit distances use compressed or true linear spacing.</summary>
        CompressedScale,

        /// <summary>Whether orbit ellipses are drawn.</summary>
        ShowOrbits,

        /// <summary>Whether orbital motion trails are drawn.</summary>
        ShowTrails,

        /// <summary>Whether body labels are drawn.</summary>
        ShowLabels,

        /// <summary>Whether the asteroid belt is drawn.</summary>
        ShowAsteroidBelt
    }

    /// <summary>Actions that produce UI feedback and optional audio cues.</summary>
    public enum SpaceEvent
    {
        /// <summary>No pending event.</summary>
        None,

        /// <summary>Selected body or inspector row changed.</summary>
        Select,

        /// <summary>A property value was adjusted.</summary>
        Adjust,

        /// <summary>The system was reset to Earth's real baseline.</summary>
        Reset,

        /// <summary>A new planet was added.</summary>
        AddPlanet,

        /// <summary>A planet was removed.</summary>
        RemovePlanet,

        /// <summary>A boolean/system toggle was flipped.</summary>
        Toggle,

        /// <summary>Simulation running state changed.</summary>
        RunState
    }

    /// <summary>One planet or the central star in the simulator.</summary>
    public sealed class SpaceBody
    {
        /// <summary>Gets or sets unique runtime id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets body kind.</summary>
        public SpaceBodyKind Kind { get; set; } = SpaceBodyKind.Planet;

        /// <summary>Gets or sets embedded sprite resource.</summary>
        public string SpriteResource { get; set; } = "planet_generic.bmp";

        /// <summary>Gets whether this body is the central star.</summary>
        public bool IsStar => Kind == SpaceBodyKind.Star;

        /// <summary>Gets or sets semi-major axis in AU (planets).</summary>
        public float SemiMajorAxisAu { get; set; } = 1f;

        /// <summary>Gets or sets orbital eccentricity.</summary>
        public float Eccentricity { get; set; }

        /// <summary>Gets or sets perihelion orientation in degrees.</summary>
        public float OrbitRotationDegrees { get; set; }

        /// <summary>Gets or sets initial mean anomaly in degrees.</summary>
        public float InitialPhaseDegrees { get; set; }

        /// <summary>Gets or sets orbital period in Earth days.</summary>
        public float OrbitalPeriodDays { get; set; } = 365.256f;

        /// <summary>Gets or sets mass in Earth masses.</summary>
        public float MassEarths { get; set; } = 1f;

        /// <summary>Gets or sets radius in Earth radii.</summary>
        public float RadiusEarths { get; set; } = 1f;

        /// <summary>Gets or sets axial tilt in degrees.</summary>
        public float AxialTiltDegrees { get; set; } = 23.44f;

        /// <summary>Gets or sets effective stellar temperature in kelvin.</summary>
        public float TemperatureKelvin { get; set; } = 5778f;

        /// <summary>Gets or sets tint palette index.</summary>
        public int TintIndex { get; set; }

        /// <summary>Gets or sets Earth-Moon distance in kilometres.</summary>
        public float MoonDistanceKm { get; set; } = 384400f;

        /// <summary>Gets or sets Moon orbital period in Earth days.</summary>
        public float MoonPeriodDays { get; set; } = 27.322f;

        /// <summary>Gets or sets Moon radius in Earth radii.</summary>
        public float MoonRadiusEarths { get; set; } = 0.2727f;

        /// <summary>Gets or sets whether this body can display a moon.</summary>
        public bool HasMoon { get; set; }

        /// <summary>Gets or sets whether the moon is visible.</summary>
        public bool ShowMoon { get; set; }

        /// <summary>Gets current heliocentric distance in AU.</summary>
        public float CurrentDistanceAu { get; internal set; }

        /// <summary>Gets current heliocentric X in AU.</summary>
        public float CurrentXAu { get; internal set; }

        /// <summary>Gets current heliocentric Y in AU.</summary>
        public float CurrentYAu { get; internal set; }

        /// <summary>Gets current true anomaly in degrees.</summary>
        public float CurrentTrueAnomalyDegrees { get; internal set; }

        /// <summary>Gets current orbital angle in degrees.</summary>
        public float CurrentAngleDegrees { get; internal set; }
    }

    /// <summary>One editable row in the system inspector.</summary>
    public sealed class SpaceInspectorRow
    {
        /// <summary>Gets or sets property id.</summary>
        public SpacePropertyId Id { get; set; }

        /// <summary>Gets or sets display label.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets formatted value.</summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the row belongs to global system settings.</summary>
        public bool IsGlobal { get; set; }
    }

    /// <summary>One derived readout shown in the system data panel.</summary>
    public sealed class SpaceInfoRow
    {
        /// <summary>Gets or sets label.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets formatted value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>Sprite tint palette cycled through the inspector.</summary>
    public static class SpaceTints
    {
        /// <summary>Available multiplicative sprite tints.</summary>
        public static readonly Color[] Palette =
        {
            new Color(255, 255, 255, 255),
            new Color(255, 218, 166, 255),
            new Color(255, 170, 190, 255),
            new Color(176, 255, 208, 255),
            new Color(166, 226, 255, 255),
            new Color(208, 184, 255, 255),
            new Color(255, 150, 140, 255),
            new Color(210, 236, 255, 255)
        };

        /// <summary>Gets a tint by wrapped index.</summary>
        /// <param name="index">Palette index.</param>
        /// <returns>Sprite tint color.</returns>
        public static Color Get(int index)
        {
            int wrapped = ((index % Palette.Length) + Palette.Length) % Palette.Length;
            return Palette[wrapped];
        }
    }
}
