// --------------------------------------------------------------------------
//  File:SpaceGame.cs
//  Alis: Planetary System Simulator - orbital simulation, editable bodies and derived data
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Space.Simulator
{
    /// <summary>
    ///     Deterministic interactive simulator of Earth's planetary system. The Sun and eight
    ///     planets orbit under Keplerian mechanics, every orbital/body property is editable,
    ///     planets can be added or removed, and Earth's Moon can be configured independently.
    /// </summary>
    public sealed class SpaceGame
    {
        /// <summary>Logical design width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical design height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Earth masses in one solar mass.</summary>
        public const float EarthsPerSolarMass = 332946.0487f;

        /// <summary>Earth radii in one solar radius.</summary>
        public const float EarthsPerSolarRadius = 109.2f;

        /// <summary>Julian year length in days.</summary>
        public const float DaysPerJulianYear = 365.256f;

        /// <summary>Default simulation speed in simulated days per real second.</summary>
        public const float DefaultTimeScale = 20f;

        /// <summary>Maximum number of editable planets.</summary>
        public const int MaxPlanets = 12;

        /// <summary>
        /// The space body
        /// </summary>
        private readonly List<SpaceBody> _planets = new List<SpaceBody>();
        /// <summary>
        /// The sun
        /// </summary>
        private SpaceBody _sun;
        /// <summary>
        /// The selected body
        /// </summary>
        private SpaceBody _selectedBody;
        /// <summary>
        /// The last event
        /// </summary>
        private SpaceEvent _lastEvent;
        /// <summary>
        /// The next planet number
        /// </summary>
        private int _nextPlanetNumber = 9;
        /// <summary>
        /// The next body id
        /// </summary>
        private int _nextBodyId = 1;

        /// <summary>Initializes the simulator menu and the real Earth-system baseline.</summary>
        public SpaceGame()
        {
            MainMenu = new UiMenu(new[] { "Start Simulation", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Reset System", "Main Menu" });
            Screen = SpaceScreen.Menu;
            BuildBaselineSystem();
        }

        /// <summary>Gets the current screen.</summary>
        public SpaceScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the central star.</summary>
        public SpaceBody Sun => _sun;

        /// <summary>Gets all orbiting planets in order.</summary>
        public IReadOnlyList<SpaceBody> Planets => _planets;

        /// <summary>Gets the selected body (Sun or a planet).</summary>
        public SpaceBody SelectedBody => _selectedBody;

        /// <summary>Gets the Earth body, or null when Earth has been removed.</summary>
        public SpaceBody Earth
        {
            get
            {
                for (int i = 0; i < _planets.Count; i++)
                {
                    if (string.Equals(_planets[i].Name, "Earth", StringComparison.OrdinalIgnoreCase))
                    {
                        return _planets[i];
                    }
                }

                return null;
            }
        }

        /// <summary>Gets the selected inspector row index.</summary>
        public int SelectedRowIndex { get; private set; }

        /// <summary>Gets simulated elapsed time in Earth days.</summary>
        public double SimulatedDays { get; private set; }

        /// <summary>Gets simulated elapsed Earth years.</summary>
        public double SimulatedYears => SimulatedDays / DaysPerJulianYear;

        /// <summary>Gets simulation speed in simulated days per real second.</summary>
        public float TimeScaleDaysPerSecond { get; private set; } = DefaultTimeScale;

        /// <summary>Gets whether the simulation clock is currently advancing.</summary>
        public bool IsRunning { get; private set; } = true;

        /// <summary>Gets whether distance and period are coupled through Kepler's third law.</summary>
        public bool KeplerLawEnabled { get; private set; } = true;

        /// <summary>Gets whether orbital distances use compressed or true linear spacing.</summary>
        public bool CompressedScale { get; private set; } = true;

        /// <summary>Gets whether orbit ellipses are drawn.</summary>
        public bool ShowOrbits { get; private set; } = true;

        /// <summary>Gets whether fading orbital trails are drawn.</summary>
        public bool ShowTrails { get; private set; } = true;

        /// <summary>Gets whether labels are drawn beside bodies.</summary>
        public bool ShowLabels { get; private set; } = true;

        /// <summary>Gets whether the asteroid belt is drawn.</summary>
        public bool ShowAsteroidBelt { get; private set; } = true;

        /// <summary>Gets stellar mass in solar masses.</summary>
        public float StarMassSolar => _sun != null ? _sun.MassEarths / EarthsPerSolarMass : 1f;

        /// <summary>Gets stellar radius in solar radii.</summary>
        public float StarRadiusSolar => _sun != null ? _sun.RadiusEarths / EarthsPerSolarRadius : 1f;

        /// <summary>Gets stellar luminosity in solar luminosities.</summary>
        public float StarLuminositySolar
        {
            get
            {
                if (_sun == null)
                {
                    return 1f;
                }

                double r = Math.Max(0.01, StarRadiusSolar);
                double t = Math.Max(1000.0, _sun.TemperatureKelvin) / 5778.0;
                return (float) (r * r * Math.Pow(t, 4.0));
            }
        }

        /// <summary>Gets the inner edge of the circumstellar habitable zone in AU.</summary>
        public float HabitableZoneInnerAu => (float) Math.Sqrt(StarLuminositySolar / 1.1f);

        /// <summary>Gets the outer edge of the circumstellar habitable zone in AU.</summary>
        public float HabitableZoneOuterAu => (float) Math.Sqrt(StarLuminositySolar / 0.53f);

        /// <summary>Gets Earth's current Moon orbital angle in degrees.</summary>
        public float MoonAngleDegrees
        {
            get
            {
                SpaceBody earth = Earth;
                if (earth == null || !earth.ShowMoon || earth.MoonPeriodDays <= 0.001f)
                {
                    return 0f;
                }

                return (float) WrapDegrees(SimulatedDays / earth.MoonPeriodDays * 360.0);
            }
        }

        /// <summary>Starts a fresh simulation with Earth's real baseline.</summary>
        public void StartSimulation()
        {
            BuildBaselineSystem();
            Screen = SpaceScreen.Simulator;
            IsRunning = true;
            _lastEvent = SpaceEvent.None;
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = SpaceScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Opens the pause overlay.</summary>
        public void Pause()
        {
            if (Screen == SpaceScreen.Simulator)
            {
                Screen = SpaceScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Closes the pause overlay.</summary>
        public void Resume()
        {
            if (Screen == SpaceScreen.Paused)
            {
                Screen = SpaceScreen.Simulator;
            }
        }

        /// <summary>Resets the whole system to the real Earth-system baseline.</summary>
        public void ResetSystem()
        {
            BuildBaselineSystem();
            IsRunning = true;
            _lastEvent = SpaceEvent.Reset;
        }

        /// <summary>Toggles the simulation clock.</summary>
        /// <returns>The new running state.</returns>
        public bool ToggleRunning()
        {
            if (Screen != SpaceScreen.Simulator)
            {
                return IsRunning;
            }

            IsRunning = !IsRunning;
            _lastEvent = SpaceEvent.RunState;
            return IsRunning;
        }

        /// <summary>Advances the orbital simulation by a real-time delta.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        public void Update(float deltaTime)
        {
            if (Screen != SpaceScreen.Simulator || !IsRunning || deltaTime <= 0f)
            {
                return;
            }

            SimulatedDays += deltaTime * TimeScaleDaysPerSecond;
            UpdateOrbitalPositions();
        }

        /// <summary>Consumes the latest UI event.</summary>
        /// <returns>The pending event or <see cref="SpaceEvent.None" />.</returns>
        public SpaceEvent ConsumeEvent()
        {
            SpaceEvent value = _lastEvent;
            _lastEvent = SpaceEvent.None;
            return value;
        }

        /// <summary>Selects the Sun.</summary>
        /// <returns>True when selection changed.</returns>
        public bool SelectSun()
        {
            return SelectBodyInternal(_sun);
        }

        /// <summary>Selects a planet by zero-based index in <see cref="Planets" />.</summary>
        /// <param name="index">Planet index.</param>
        /// <returns>True when the index is valid and selection changed.</returns>
        public bool SelectPlanet(int index)
        {
            if (index < 0 || index >= _planets.Count)
            {
                return false;
            }

            return SelectBodyInternal(_planets[index]);
        }

        /// <summary>Selects a body by display name (case-insensitive).</summary>
        /// <param name="name">Body name, including "Sun".</param>
        /// <returns>True when found and selected.</returns>
        public bool SelectBodyByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            if (string.Equals(name, "Sun", StringComparison.OrdinalIgnoreCase))
            {
                return SelectBodyInternal(_sun);
            }

            for (int i = 0; i < _planets.Count; i++)
            {
                if (string.Equals(_planets[i].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return SelectBodyInternal(_planets[i]);
                }
            }

            return false;
        }

        /// <summary>Cycles selection through the Sun and planets.</summary>
        /// <param name="direction">+1 for next, -1 for previous.</param>
        /// <returns>The newly selected body.</returns>
        public SpaceBody CycleSelection(int direction)
        {
            int count = _planets.Count + 1;
            int current = 0;
            if (_selectedBody != null && !_selectedBody.IsStar)
            {
                for (int i = 0; i < _planets.Count; i++)
                {
                    if (ReferenceEquals(_planets[i], _selectedBody))
                    {
                        current = i + 1;
                        break;
                    }
                }
            }

            int next = ((current + (direction >= 0 ? 1 : -1)) % count + count) % count;
            SpaceBody target = next == 0 ? _sun : _planets[next - 1];
            SelectBodyInternal(target);
            return target;
        }

        /// <summary>Finds a planet by name.</summary>
        /// <param name="name">Planet name.</param>
        /// <returns>The planet or null.</returns>
        public SpaceBody FindPlanet(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            for (int i = 0; i < _planets.Count; i++)
            {
                if (string.Equals(_planets[i].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return _planets[i];
                }
            }

            return null;
        }

        /// <summary>Moves the inspector selection by row delta with wrapping.</summary>
        /// <param name="delta">Row delta.</param>
        /// <returns>The newly selected row index.</returns>
        public int MoveSelectedRow(int delta)
        {
            List<SpaceInspectorRow> rows = GetInspectorRows();
            if (rows.Count == 0)
            {
                SelectedRowIndex = 0;
                return 0;
            }

            SelectedRowIndex = ((SelectedRowIndex + delta) % rows.Count + rows.Count) % rows.Count;
            _lastEvent = SpaceEvent.Select;
            return SelectedRowIndex;
        }

        /// <summary>Selects an inspector row directly.</summary>
        /// <param name="index">Zero-based row index.</param>
        /// <returns>True when the row exists.</returns>
        public bool SelectRow(int index)
        {
            int count = GetInspectorRows().Count;
            if (index < 0 || index >= count)
            {
                return false;
            }

            if (SelectedRowIndex != index)
            {
                SelectedRowIndex = index;
                _lastEvent = SpaceEvent.Select;
            }

            return true;
        }

        /// <summary>Gets the currently selected inspector row.</summary>
        /// <returns>Selected row or null.</returns>
        public SpaceInspectorRow GetSelectedRow()
        {
            List<SpaceInspectorRow> rows = GetInspectorRows();
            if (rows.Count == 0)
            {
                return null;
            }

            int index = Math.Max(0, Math.Min(rows.Count - 1, SelectedRowIndex));
            return rows[index];
        }

        /// <summary>Builds the editable inspector rows for the selected body and global settings.</summary>
        /// <returns>Inspector rows in display order.</returns>
        public List<SpaceInspectorRow> GetInspectorRows()
        {
            List<SpaceInspectorRow> rows = new List<SpaceInspectorRow>();
            if (_selectedBody == null)
            {
                return rows;
            }

            if (_selectedBody.IsStar)
            {
                AddRow(rows, SpacePropertyId.StarMass, "Star Mass", F(StarMassSolar, "0.00") + " Msun", false);
                AddRow(rows, SpacePropertyId.StarRadius, "Star Radius", F(StarRadiusSolar, "0.00") + " Rsun", false);
                AddRow(rows, SpacePropertyId.StarTemperature, "Temperature",
                    F(_selectedBody.TemperatureKelvin, "0") + " K", false);
            }
            else
            {
                SpaceBody body = _selectedBody;
                AddRow(rows, SpacePropertyId.Distance, "Distance", F(body.SemiMajorAxisAu, "0.000") + " AU", false);
                AddRow(rows, SpacePropertyId.Eccentricity, "Eccentricity", F(body.Eccentricity, "0.000"), false);
                AddRow(rows, SpacePropertyId.OrbitalPeriod, "Orbital Period",
                    F(body.OrbitalPeriodDays, "0.0") + " d", false);
                AddRow(rows, SpacePropertyId.Mass, "Mass", F(body.MassEarths, "0.###") + " ME", false);
                AddRow(rows, SpacePropertyId.Radius, "Radius", F(body.RadiusEarths, "0.###") + " RE", false);
                AddRow(rows, SpacePropertyId.AxialTilt, "Axial Tilt", F(body.AxialTiltDegrees, "0.0") + " deg", false);
                AddRow(rows, SpacePropertyId.OrbitRotation, "Orbit Rotation",
                    F(body.OrbitRotationDegrees, "0") + " deg", false);
                AddRow(rows, SpacePropertyId.Phase, "Phase", F(body.InitialPhaseDegrees, "0") + " deg", false);
                AddRow(rows, SpacePropertyId.Tint, "Surface Tint",
                    "Tint " + (body.TintIndex + 1) + "/" + SpaceTints.Palette.Length, false);
                if (body.HasMoon)
                {
                    AddRow(rows, SpacePropertyId.MoonDistance, "Moon Distance",
                        F(body.MoonDistanceKm, "0") + " km", false);
                    AddRow(rows, SpacePropertyId.MoonPeriod, "Moon Period",
                        F(body.MoonPeriodDays, "0.00") + " d", false);
                    AddRow(rows, SpacePropertyId.MoonRadius, "Moon Radius",
                        F(body.MoonRadiusEarths, "0.00") + " RE", false);
                    AddRow(rows, SpacePropertyId.ShowMoon, "Show Moon", body.ShowMoon ? "ON" : "OFF", false);
                }
            }

            AddRow(rows, SpacePropertyId.TimeSpeed, "Time Speed",
                F(TimeScaleDaysPerSecond, "0.0") + " d/s", true);
            AddRow(rows, SpacePropertyId.KeplerLaw, "Kepler Coupling", KeplerLawEnabled ? "ON" : "OFF", true);
            AddRow(rows, SpacePropertyId.CompressedScale, "Compressed Orbits",
                CompressedScale ? "ON" : "OFF", true);
            AddRow(rows, SpacePropertyId.ShowOrbits, "Show Orbits", ShowOrbits ? "ON" : "OFF", true);
            AddRow(rows, SpacePropertyId.ShowTrails, "Show Trails", ShowTrails ? "ON" : "OFF", true);
            AddRow(rows, SpacePropertyId.ShowLabels, "Show Labels", ShowLabels ? "ON" : "OFF", true);
            AddRow(rows, SpacePropertyId.ShowAsteroidBelt, "Asteroid Belt", ShowAsteroidBelt ? "ON" : "OFF", true);
            return rows;
        }

        /// <summary>Adjusts the currently selected inspector row.</summary>
        /// <param name="direction">-1 to decrease, +1 to increase/toggle.</param>
        /// <returns>True when a property changed.</returns>
        public bool AdjustSelectedProperty(int direction)
        {
            if (direction == 0)
            {
                return false;
            }

            SpaceInspectorRow row = GetSelectedRow();
            return row != null && AdjustProperty(row.Id, direction);
        }

        /// <summary>Adjusts a specific property of the selected body or global system.</summary>
        /// <param name="id">Property identifier.</param>
        /// <param name="direction">-1 to decrease, +1 to increase/toggle.</param>
        /// <returns>True when a property changed.</returns>
        public bool AdjustProperty(SpacePropertyId id, int direction)
        {
            if (direction == 0 || _selectedBody == null)
            {
                return false;
            }

            switch (id)
            {
                case SpacePropertyId.StarMass:
                {
                    if (!_selectedBody.IsStar)
                    {
                        return false;
                    }

                    float solar = Clamp(StarMassSolar + direction * 0.05f, 0.2f, 3f);
                    _sun.MassEarths = solar * EarthsPerSolarMass;
                    ApplyKeplerLawIfEnabled();
                    UpdateOrbitalPositions();
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.StarRadius:
                {
                    if (!_selectedBody.IsStar)
                    {
                        return false;
                    }

                    float solar = Clamp(StarRadiusSolar + direction * 0.05f, 0.2f, 3f);
                    _sun.RadiusEarths = solar * EarthsPerSolarRadius;
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.StarTemperature:
                {
                    if (!_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _sun.TemperatureKelvin = Clamp(_sun.TemperatureKelvin + direction * 250f, 2500f, 12000f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.Distance:
                {
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    float value = ScaleValue(_selectedBody.SemiMajorAxisAu, direction, 1.05f, 0.05f, 100f);
                    _selectedBody.SemiMajorAxisAu = value;
                    ApplyKeplerLawIfEnabled();
                    UpdateOrbitalPositions();
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.Eccentricity:
                {
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _selectedBody.Eccentricity = Clamp(_selectedBody.Eccentricity + direction * 0.01f, 0f, 0.85f);
                    UpdateOrbitalPositions();
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.OrbitalPeriod:
                {
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    float period = ScaleValue(_selectedBody.OrbitalPeriodDays, direction, 1.05f, 0.5f, 1000000f);
                    if (KeplerLawEnabled)
                    {
                        float axis = ComputeSemiMajorAxisAu(period, StarMassSolar);
                        axis = Clamp(axis, 0.05f, 100f);
                        _selectedBody.SemiMajorAxisAu = axis;
                        _selectedBody.OrbitalPeriodDays = ComputeOrbitalPeriodDays(axis, StarMassSolar);
                    }
                    else
                    {
                        _selectedBody.OrbitalPeriodDays = period;
                    }

                    UpdateOrbitalPositions();
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.Mass:
                {
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _selectedBody.MassEarths = ScaleValue(_selectedBody.MassEarths, direction, 1.1f, 0.001f, 100000f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.Radius:
                {
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _selectedBody.RadiusEarths = ScaleValue(_selectedBody.RadiusEarths, direction, 1.05f, 0.05f, 40f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.AxialTilt:
                {
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _selectedBody.AxialTiltDegrees = Clamp(_selectedBody.AxialTiltDegrees + direction * 2f, 0f, 180f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.OrbitRotation:
                {
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _selectedBody.OrbitRotationDegrees = WrapDegrees(_selectedBody.OrbitRotationDegrees + direction * 15f);
                    UpdateOrbitalPositions();
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.Phase:
                {
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _selectedBody.InitialPhaseDegrees = WrapDegrees(_selectedBody.InitialPhaseDegrees + direction * 15f);
                    UpdateOrbitalPositions();
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.Tint:
                {
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    int count = SpaceTints.Palette.Length;
                    _selectedBody.TintIndex = ((_selectedBody.TintIndex + direction) % count + count) % count;
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.MoonDistance:
                {
                    if (_selectedBody.IsStar || !_selectedBody.HasMoon)
                    {
                        return false;
                    }

                    _selectedBody.MoonDistanceKm = ScaleValue(_selectedBody.MoonDistanceKm, direction, 1.05f,
                        10000f, 5000000f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.MoonPeriod:
                {
                    if (_selectedBody.IsStar || !_selectedBody.HasMoon)
                    {
                        return false;
                    }

                    _selectedBody.MoonPeriodDays = ScaleValue(_selectedBody.MoonPeriodDays, direction, 1.05f, 1f, 500f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.MoonRadius:
                {
                    if (_selectedBody.IsStar || !_selectedBody.HasMoon)
                    {
                        return false;
                    }

                    _selectedBody.MoonRadiusEarths = ScaleValue(_selectedBody.MoonRadiusEarths, direction, 1.05f,
                        0.05f, 2f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.ShowMoon:
                {
                    if (_selectedBody.IsStar || !_selectedBody.HasMoon)
                    {
                        return false;
                    }

                    _selectedBody.ShowMoon = !_selectedBody.ShowMoon;
                    _lastEvent = SpaceEvent.Toggle;
                    return true;
                }
                case SpacePropertyId.TimeSpeed:
                {
                    TimeScaleDaysPerSecond = ScaleValue(TimeScaleDaysPerSecond, direction, 1.25f, 0.05f, 5000f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.KeplerLaw:
                {
                    KeplerLawEnabled = !KeplerLawEnabled;
                    ApplyKeplerLawIfEnabled();
                    UpdateOrbitalPositions();
                    _lastEvent = SpaceEvent.Toggle;
                    return true;
                }
                case SpacePropertyId.CompressedScale:
                {
                    CompressedScale = !CompressedScale;
                    _lastEvent = SpaceEvent.Toggle;
                    return true;
                }
                case SpacePropertyId.ShowOrbits:
                {
                    ShowOrbits = !ShowOrbits;
                    _lastEvent = SpaceEvent.Toggle;
                    return true;
                }
                case SpacePropertyId.ShowTrails:
                {
                    ShowTrails = !ShowTrails;
                    _lastEvent = SpaceEvent.Toggle;
                    return true;
                }
                case SpacePropertyId.ShowLabels:
                {
                    ShowLabels = !ShowLabels;
                    _lastEvent = SpaceEvent.Toggle;
                    return true;
                }
                case SpacePropertyId.ShowAsteroidBelt:
                {
                    ShowAsteroidBelt = !ShowAsteroidBelt;
                    _lastEvent = SpaceEvent.Toggle;
                    return true;
                }
                default:
                    return false;
            }
        }

        /// <summary>Returns true when the property is a boolean toggle.</summary>
        /// <param name="id">Property identifier.</param>
        /// <returns>True for boolean properties.</returns>
        public static bool IsToggleProperty(SpacePropertyId id)
        {
            switch (id)
            {
                case SpacePropertyId.ShowMoon:
                case SpacePropertyId.KeplerLaw:
                case SpacePropertyId.CompressedScale:
                case SpacePropertyId.ShowOrbits:
                case SpacePropertyId.ShowTrails:
                case SpacePropertyId.ShowLabels:
                case SpacePropertyId.ShowAsteroidBelt:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Gets the normalized 0..1 value of a property for slider and toggle widgets.</summary>
        /// <param name="id">Property identifier.</param>
        /// <returns>Normalized value, or 0 when the property is unavailable for the selection.</returns>
        public float GetPropertyFraction(SpacePropertyId id)
        {
            if (_selectedBody == null)
            {
                return 0f;
            }

            switch (id)
            {
                case SpacePropertyId.StarMass:
                    return _selectedBody.IsStar ? LinearFraction(StarMassSolar, 0.2f, 3f) : 0f;
                case SpacePropertyId.StarRadius:
                    return _selectedBody.IsStar ? LinearFraction(StarRadiusSolar, 0.2f, 3f) : 0f;
                case SpacePropertyId.StarTemperature:
                    return _selectedBody.IsStar ? LinearFraction(_sun.TemperatureKelvin, 2500f, 12000f) : 0f;
                case SpacePropertyId.Distance:
                    return _selectedBody.IsStar ? 0f : LogFraction(_selectedBody.SemiMajorAxisAu, 0.05f, 100f);
                case SpacePropertyId.Eccentricity:
                    return _selectedBody.IsStar ? 0f : LinearFraction(_selectedBody.Eccentricity, 0f, 0.85f);
                case SpacePropertyId.OrbitalPeriod:
                    return _selectedBody.IsStar ? 0f : LogFraction(_selectedBody.OrbitalPeriodDays, 0.5f, 1000000f);
                case SpacePropertyId.Mass:
                    return _selectedBody.IsStar ? 0f : LogFraction(_selectedBody.MassEarths, 0.001f, 100000f);
                case SpacePropertyId.Radius:
                    return _selectedBody.IsStar ? 0f : LogFraction(_selectedBody.RadiusEarths, 0.05f, 40f);
                case SpacePropertyId.AxialTilt:
                    return _selectedBody.IsStar ? 0f : LinearFraction(_selectedBody.AxialTiltDegrees, 0f, 180f);
                case SpacePropertyId.OrbitRotation:
                    return _selectedBody.IsStar ? 0f : WrapDegrees(_selectedBody.OrbitRotationDegrees) / 360f;
                case SpacePropertyId.Phase:
                    return _selectedBody.IsStar ? 0f : WrapDegrees(_selectedBody.InitialPhaseDegrees) / 360f;
                case SpacePropertyId.Tint:
                {
                    if (_selectedBody.IsStar)
                    {
                        return 0f;
                    }

                    int count = SpaceTints.Palette.Length;
                    return count <= 1 ? 0f : Clamp((_selectedBody.TintIndex % count + count) % count, 0, count - 1) / (float)(count - 1);
                }
                case SpacePropertyId.MoonDistance:
                    return _selectedBody.IsStar || !_selectedBody.HasMoon ? 0f : LogFraction(_selectedBody.MoonDistanceKm, 10000f, 5000000f);
                case SpacePropertyId.MoonPeriod:
                    return _selectedBody.IsStar || !_selectedBody.HasMoon ? 0f : LogFraction(_selectedBody.MoonPeriodDays, 1f, 500f);
                case SpacePropertyId.MoonRadius:
                    return _selectedBody.IsStar || !_selectedBody.HasMoon ? 0f : LogFraction(_selectedBody.MoonRadiusEarths, 0.05f, 2f);
                case SpacePropertyId.ShowMoon:
                    return _selectedBody.IsStar || !_selectedBody.HasMoon ? 0f : _selectedBody.ShowMoon ? 1f : 0f;
                case SpacePropertyId.TimeSpeed:
                    return LogFraction(TimeScaleDaysPerSecond, 0.05f, 5000f);
                case SpacePropertyId.KeplerLaw:
                    return KeplerLawEnabled ? 1f : 0f;
                case SpacePropertyId.CompressedScale:
                    return CompressedScale ? 1f : 0f;
                case SpacePropertyId.ShowOrbits:
                    return ShowOrbits ? 1f : 0f;
                case SpacePropertyId.ShowTrails:
                    return ShowTrails ? 1f : 0f;
                case SpacePropertyId.ShowLabels:
                    return ShowLabels ? 1f : 0f;
                case SpacePropertyId.ShowAsteroidBelt:
                    return ShowAsteroidBelt ? 1f : 0f;
                default:
                    return 0f;
            }
        }

        /// <summary>Gets the normalized value of the currently selected inspector row.</summary>
        /// <returns>Normalized value in 0..1.</returns>
        public float GetSelectedPropertyFraction()
        {
            SpaceInspectorRow row = GetSelectedRow();
            return row != null ? GetPropertyFraction(row.Id) : 0f;
        }

        /// <summary>Sets the currently selected property from a normalized 0..1 slider value.</summary>
        /// <param name="fraction">Normalized value in 0..1.</param>
        /// <returns>True when the property changed.</returns>
        public bool SetSelectedPropertyFraction(float fraction)
        {
            SpaceInspectorRow row = GetSelectedRow();
            return row != null && SetPropertyFraction(row.Id, fraction);
        }

        /// <summary>Sets a property from a normalized 0..1 value using the same limits as keyboard adjustment.</summary>
        /// <param name="id">Property identifier.</param>
        /// <param name="fraction">Normalized value in 0..1.</param>
        /// <returns>True when the property changed.</returns>
        public bool SetPropertyFraction(SpacePropertyId id, float fraction)
        {
            if (_selectedBody == null || float.IsNaN(fraction) || float.IsInfinity(fraction))
            {
                return false;
            }

            float t = Clamp(fraction, 0f, 1f);
            if (IsToggleProperty(id))
            {
                bool desired = t >= 0.5f;
                float current = GetPropertyFraction(id);
                if ((current >= 0.5f) != desired)
                {
                    return AdjustProperty(id, 1);
                }

                return false;
            }

            switch (id)
            {
                case SpacePropertyId.StarMass:
                    if (!_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _sun.MassEarths = (0.2f + t * 2.8f) * EarthsPerSolarMass;
                    ApplyKeplerLawIfEnabled();
                    UpdateOrbitalPositions();
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                case SpacePropertyId.StarRadius:
                    if (!_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _sun.RadiusEarths = (0.2f + t * 2.8f) * EarthsPerSolarRadius;
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                case SpacePropertyId.StarTemperature:
                    if (!_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _sun.TemperatureKelvin = 2500f + t * 9500f;
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                case SpacePropertyId.Distance:
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _selectedBody.SemiMajorAxisAu = FromLogFraction(t, 0.05f, 100f);
                    ApplyKeplerLawIfEnabled();
                    UpdateOrbitalPositions();
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                case SpacePropertyId.Eccentricity:
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _selectedBody.Eccentricity = t * 0.85f;
                    UpdateOrbitalPositions();
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                case SpacePropertyId.OrbitalPeriod:
                {
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    float period = FromLogFraction(t, 0.5f, 1000000f);
                    if (KeplerLawEnabled)
                    {
                        float axis = Clamp(ComputeSemiMajorAxisAu(period, StarMassSolar), 0.05f, 100f);
                        _selectedBody.SemiMajorAxisAu = axis;
                        _selectedBody.OrbitalPeriodDays = ComputeOrbitalPeriodDays(axis, StarMassSolar);
                    }
                    else
                    {
                        _selectedBody.OrbitalPeriodDays = period;
                    }

                    UpdateOrbitalPositions();
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.Mass:
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _selectedBody.MassEarths = FromLogFraction(t, 0.001f, 100000f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                case SpacePropertyId.Radius:
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _selectedBody.RadiusEarths = FromLogFraction(t, 0.05f, 40f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                case SpacePropertyId.AxialTilt:
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _selectedBody.AxialTiltDegrees = t * 180f;
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                case SpacePropertyId.OrbitRotation:
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _selectedBody.OrbitRotationDegrees = WrapDegrees(t * 360f);
                    UpdateOrbitalPositions();
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                case SpacePropertyId.Phase:
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    _selectedBody.InitialPhaseDegrees = WrapDegrees(t * 360f);
                    UpdateOrbitalPositions();
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                case SpacePropertyId.Tint:
                {
                    if (_selectedBody.IsStar)
                    {
                        return false;
                    }

                    int count = SpaceTints.Palette.Length;
                    _selectedBody.TintIndex = (int)Math.Round(t * (count - 1));
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                }
                case SpacePropertyId.MoonDistance:
                    if (_selectedBody.IsStar || !_selectedBody.HasMoon)
                    {
                        return false;
                    }

                    _selectedBody.MoonDistanceKm = FromLogFraction(t, 10000f, 5000000f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                case SpacePropertyId.MoonPeriod:
                    if (_selectedBody.IsStar || !_selectedBody.HasMoon)
                    {
                        return false;
                    }

                    _selectedBody.MoonPeriodDays = FromLogFraction(t, 1f, 500f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                case SpacePropertyId.MoonRadius:
                    if (_selectedBody.IsStar || !_selectedBody.HasMoon)
                    {
                        return false;
                    }

                    _selectedBody.MoonRadiusEarths = FromLogFraction(t, 0.05f, 2f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                case SpacePropertyId.TimeSpeed:
                    TimeScaleDaysPerSecond = FromLogFraction(t, 0.05f, 5000f);
                    _lastEvent = SpaceEvent.Adjust;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Linears the fraction using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        private static float LinearFraction(float value, float min, float max)
        {
            return max <= min ? 0f : Clamp((value - min) / (max - min), 0f, 1f);
        }

        /// <summary>
        /// Logs the fraction using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        private static float LogFraction(float value, float min, float max)
        {
            if (max <= min || value <= 0f || min <= 0f)
            {
                return 0f;
            }

            double low = Math.Log(min);
            double high = Math.Log(max);
            return high <= low ? 0f : Clamp((float)((Math.Log(Math.Max(value, min)) - low) / (high - low)), 0f, 1f);
        }

        /// <summary>
        /// Creates the log fraction using the specified fraction
        /// </summary>
        /// <param name="fraction">The fraction</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        private static float FromLogFraction(float fraction, float min, float max)
        {
            float t = Clamp(fraction, 0f, 1f);
            return min * (float)Math.Pow(max / min, t);
        }

        /// <summary>Adds a new editable planet just outside the current outermost orbit.</summary>
        /// <returns>The new planet, or null when the planet limit is reached.</returns>
        public SpaceBody AddPlanet()
        {
            if (_planets.Count >= MaxPlanets)
            {
                return null;
            }

            float outermost = 1.5f;
            for (int i = 0; i < _planets.Count; i++)
            {
                SpaceBody planet = _planets[i];
                outermost = Math.Max(outermost, planet.SemiMajorAxisAu * (1f + planet.Eccentricity));
            }

            float axis = Clamp(outermost * 1.22f, 0.4f, 95f);
            SpaceBody added = new SpaceBody
            {
                Id = _nextBodyId++,
                Name = "Planet " + _nextPlanetNumber++,
                Kind = SpaceBodyKind.Planet,
                SpriteResource = "planet_generic.bmp",
                SemiMajorAxisAu = axis,
                Eccentricity = 0.05f,
                OrbitRotationDegrees = (_planets.Count * 37f) % 360f,
                InitialPhaseDegrees = (_planets.Count * 53f) % 360f,
                OrbitalPeriodDays = ComputeOrbitalPeriodDays(axis, StarMassSolar),
                MassEarths = 1f,
                RadiusEarths = 1f,
                AxialTiltDegrees = 15f,
                TemperatureKelvin = 0f,
                TintIndex = 1 + (_planets.Count % (SpaceTints.Palette.Length - 1)),
                HasMoon = false,
                ShowMoon = false
            };
            _planets.Add(added);
            SelectBodyInternal(added);
            UpdateOrbitalPositions();
            _lastEvent = SpaceEvent.AddPlanet;
            return added;
        }

        /// <summary>Removes the selected planet (the Sun cannot be removed).</summary>
        /// <returns>True when a planet was removed.</returns>
        public bool RemoveSelectedPlanet()
        {
            if (_selectedBody == null || _selectedBody.IsStar)
            {
                return false;
            }

            int index = _planets.IndexOf(_selectedBody);
            if (index < 0)
            {
                return false;
            }

            _planets.RemoveAt(index);
            SpaceBody next = _planets.Count > 0
                ? _planets[Math.Min(index, _planets.Count - 1)]
                : _sun;
            SelectBodyInternal(next);
            UpdateOrbitalPositions();
            _lastEvent = SpaceEvent.RemovePlanet;
            return true;
        }

        /// <summary>Applies Kepler's third law to every planet when coupling is enabled.</summary>
        private void ApplyKeplerLawIfEnabled()
        {
            if (!KeplerLawEnabled)
            {
                return;
            }

            for (int i = 0; i < _planets.Count; i++)
            {
                _planets[i].OrbitalPeriodDays = ComputeOrbitalPeriodDays(
                    _planets[i].SemiMajorAxisAu, StarMassSolar);
            }
        }

        /// <summary>
        /// Builds the baseline system
        /// </summary>
        private void BuildBaselineSystem()
        {
            _planets.Clear();
            _nextPlanetNumber = 9;
            _nextBodyId = 1;
            SimulatedDays = 0.0;
            TimeScaleDaysPerSecond = DefaultTimeScale;
            KeplerLawEnabled = true;
            CompressedScale = true;
            ShowOrbits = true;
            ShowTrails = true;
            ShowLabels = true;
            ShowAsteroidBelt = true;
            SelectedRowIndex = 0;

            _sun = new SpaceBody
            {
                Id = _nextBodyId++,
                Name = "Sun",
                Kind = SpaceBodyKind.Star,
                SpriteResource = "sun.bmp",
                MassEarths = EarthsPerSolarMass,
                RadiusEarths = EarthsPerSolarRadius,
                AxialTiltDegrees = 7.25f,
                TemperatureKelvin = 5778f
            };

            AddBaselinePlanet("Mercury", "planet_mercury.bmp", 0.387098f, 0.20563f,
                0.0553f, 0.383f, 0.034f, 77.46f, 252.25f, 87.969f);
            AddBaselinePlanet("Venus", "planet_venus.bmp", 0.723332f, 0.00677f,
                0.815f, 0.949f, 177.36f, 131.6f, 181.98f, 224.701f);
            SpaceBody earth = AddBaselinePlanet("Earth", "planet_earth.bmp", 1.0f, 0.0167f,
                1.0f, 1.0f, 23.44f, 102.94f, 100.46f, 365.256f);
            earth.HasMoon = true;
            earth.ShowMoon = true;
            earth.MoonDistanceKm = 384400f;
            earth.MoonPeriodDays = 27.322f;
            earth.MoonRadiusEarths = 0.2727f;
            AddBaselinePlanet("Mars", "planet_mars.bmp", 1.523679f, 0.0934f,
                0.107f, 0.532f, 25.19f, 336.04f, 355.45f, 686.98f);
            AddBaselinePlanet("Jupiter", "planet_jupiter.bmp", 5.2026f, 0.0489f,
                317.8f, 11.209f, 3.13f, 14.75f, 34.4f, 4332.59f);
            AddBaselinePlanet("Saturn", "planet_saturn.bmp", 9.5549f, 0.0565f,
                95.16f, 9.449f, 26.73f, 92.43f, 49.94f, 10759.22f);
            AddBaselinePlanet("Uranus", "planet_uranus.bmp", 19.2184f, 0.0457f,
                14.54f, 4.007f, 97.77f, 170.96f, 313.23f, 30688.5f);
            AddBaselinePlanet("Neptune", "planet_neptune.bmp", 30.11f, 0.0113f,
                17.15f, 3.883f, 28.32f, 44.97f, 304.88f, 60182f);

            ApplyKeplerLawIfEnabled();
            UpdateOrbitalPositions();
            SetSelectedBody(earth ?? _sun);
        }

        /// <summary>
        /// Adds the baseline planet using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <param name="sprite">The sprite</param>
        /// <param name="axisAu">The axis au</param>
        /// <param name="eccentricity">The eccentricity</param>
        /// <param name="massEarths">The mass earths</param>
        /// <param name="radiusEarths">The radius earths</param>
        /// <param name="axialTilt">The axial tilt</param>
        /// <param name="orbitRotation">The orbit rotation</param>
        /// <param name="phase">The phase</param>
        /// <param name="periodDays">The period days</param>
        /// <returns>The body</returns>
        private SpaceBody AddBaselinePlanet(string name, string sprite, float axisAu, float eccentricity,
            float massEarths, float radiusEarths, float axialTilt, float orbitRotation, float phase,
            float periodDays)
        {
            SpaceBody body = new SpaceBody
            {
                Id = _nextBodyId++,
                Name = name,
                Kind = SpaceBodyKind.Planet,
                SpriteResource = sprite,
                SemiMajorAxisAu = axisAu,
                Eccentricity = eccentricity,
                MassEarths = massEarths,
                RadiusEarths = radiusEarths,
                AxialTiltDegrees = axialTilt,
                OrbitRotationDegrees = orbitRotation,
                InitialPhaseDegrees = phase,
                OrbitalPeriodDays = periodDays,
                TintIndex = 0
            };
            _planets.Add(body);
            return body;
        }

        /// <summary>
        /// Selects the body internal using the specified body
        /// </summary>
        /// <param name="body">The body</param>
        /// <returns>The changed</returns>
        private bool SelectBodyInternal(SpaceBody body)
        {
            if (body == null)
            {
                return false;
            }

            bool changed = !ReferenceEquals(_selectedBody, body);
            SetSelectedBody(body);
            if (changed)
            {
                _lastEvent = SpaceEvent.Select;
            }

            return changed;
        }

        /// <summary>
        /// Sets the selected body using the specified body
        /// </summary>
        /// <param name="body">The body</param>
        private void SetSelectedBody(SpaceBody body)
        {
            _selectedBody = body;
            SelectedRowIndex = 0;
        }

        /// <summary>Recomputes the current position of every planet at <see cref="SimulatedDays" />.</summary>
        private void UpdateOrbitalPositions()
        {
            if (_sun != null)
            {
                _sun.CurrentDistanceAu = 0f;
                _sun.CurrentXAu = 0f;
                _sun.CurrentYAu = 0f;
                _sun.CurrentTrueAnomalyDegrees = 0f;
                _sun.CurrentAngleDegrees = 0f;
            }

            for (int i = 0; i < _planets.Count; i++)
            {
                SpaceBody planet = _planets[i];
                if (KeplerLawEnabled)
                {
                    planet.OrbitalPeriodDays = ComputeOrbitalPeriodDays(planet.SemiMajorAxisAu, StarMassSolar);
                }

                (float x, float y, float distance, float trueAnomaly, float angle) =
                    ComputeOrbitalPosition(planet, SimulatedDays, StarMassSolar);
                planet.CurrentXAu = x;
                planet.CurrentYAu = y;
                planet.CurrentDistanceAu = distance;
                planet.CurrentTrueAnomalyDegrees = trueAnomaly;
                planet.CurrentAngleDegrees = angle;
            }
        }

        /// <summary>Computes the Keplerian orbital period in Earth days.</summary>
        /// <param name="semiMajorAxisAu">Semi-major axis in AU.</param>
        /// <param name="starMassSolar">Stellar mass in solar masses.</param>
        /// <returns>Orbital period in days.</returns>
        public static float ComputeOrbitalPeriodDays(float semiMajorAxisAu, float starMassSolar)
        {
            double a = Math.Max(0.0001, semiMajorAxisAu);
            double mass = Math.Max(0.0001, starMassSolar);
            return (float) (DaysPerJulianYear * Math.Sqrt(a * a * a / mass));
        }

        /// <summary>Computes semi-major axis from period using Kepler's third law.</summary>
        /// <param name="periodDays">Orbital period in Earth days.</param>
        /// <param name="starMassSolar">Stellar mass in solar masses.</param>
        /// <returns>Semi-major axis in AU.</returns>
        public static float ComputeSemiMajorAxisAu(float periodDays, float starMassSolar)
        {
            double years = Math.Max(1e-6, periodDays) / DaysPerJulianYear;
            double cube = years * years * Math.Max(0.0001, starMassSolar);
            return (float) Math.Cbrt(Math.Max(1e-9, cube));
        }

        /// <summary>Computes a body's Keplerian state at the supplied simulated time.</summary>
        /// <param name="body">Planet body.</param>
        /// <param name="days">Simulated days from baseline epoch.</param>
        /// <param name="starMassSolar">Stellar mass in solar masses.</param>
        /// <returns>X/Y in AU, heliocentric distance, true anomaly and orbital angle.</returns>
        public static (float XAu, float YAu, float DistanceAu, float TrueAnomalyDegrees, float AngleDegrees)
            ComputeOrbitalPosition(SpaceBody body, double days, float starMassSolar)
        {
            if (body == null || body.IsStar)
            {
                return (0f, 0f, 0f, 0f, 0f);
            }

            double period = body.OrbitalPeriodDays > 0.0001
                ? body.OrbitalPeriodDays
                : ComputeOrbitalPeriodDays(body.SemiMajorAxisAu, starMassSolar);
            double meanDegrees = WrapDegrees(body.InitialPhaseDegrees + 360.0 * (days / period));
            double meanRadians = meanDegrees * Math.PI / 180.0;
            double eccentricity = Math.Max(0.0, Math.Min(0.9, body.Eccentricity));
            double eccentricAnomaly = meanRadians;
            for (int i = 0; i < 8; i++)
            {
                double f = eccentricAnomaly - eccentricity * Math.Sin(eccentricAnomaly) - meanRadians;
                double derivative = 1.0 - eccentricity * Math.Cos(eccentricAnomaly);
                eccentricAnomaly -= f / derivative;
            }

            double cosE = Math.Cos(eccentricAnomaly);
            double sinE = Math.Sin(eccentricAnomaly);
            double trueAnomaly = Math.Atan2(Math.Sqrt(Math.Max(0.0, 1.0 - eccentricity * eccentricity)) * sinE,
                cosE - eccentricity);
            double distance = Math.Max(0.0001, body.SemiMajorAxisAu * (1.0 - eccentricity * cosE));
            double orbitalAngle = body.OrbitRotationDegrees * Math.PI / 180.0 + trueAnomaly;
            float x = (float) (distance * Math.Cos(orbitalAngle));
            float y = (float) (distance * Math.Sin(orbitalAngle));
            float trueDegrees = (float) WrapDegrees(trueAnomaly * 180.0 / Math.PI);
            float angleDegrees = (float) WrapDegrees(body.OrbitRotationDegrees + trueDegrees);
            return (x, y, (float) distance, trueDegrees, angleDegrees);
        }

        /// <summary>Computes current orbital speed with the vis-viva equation.</summary>
        /// <param name="body">Planet body.</param>
        /// <returns>Speed in km/s.</returns>
        public float GetOrbitalSpeedKmPerSecond(SpaceBody body)
        {
            if (body == null || body.IsStar)
            {
                return 0f;
            }

            double a = Math.Max(0.0001, body.SemiMajorAxisAu);
            double r = Math.Max(0.0001, body.CurrentDistanceAu);
            double term = 2.0 / r - 1.0 / a;
            if (term <= 0.0)
            {
                term = 1.0 / a;
            }

            return (float) (29.7847 * Math.Sqrt(StarMassSolar * term));
        }

        /// <summary>Computes surface gravity relative to Earth gravity.</summary>
        /// <param name="body">Planet or star.</param>
        /// <returns>Surface gravity in g.</returns>
        public static float GetSurfaceGravityG(SpaceBody body)
        {
            if (body == null)
            {
                return 0f;
            }

            double radius = Math.Max(0.01, body.RadiusEarths);
            return (float) (body.MassEarths / (radius * radius));
        }

        /// <summary>Computes escape velocity in km/s.</summary>
        /// <param name="body">Planet or star.</param>
        /// <returns>Escape velocity.</returns>
        public static float GetEscapeVelocityKmPerSecond(SpaceBody body)
        {
            if (body == null)
            {
                return 0f;
            }

            double radius = Math.Max(0.01, body.RadiusEarths);
            return (float) (11.186 * Math.Sqrt(Math.Max(0.0, body.MassEarths) / radius));
        }

        /// <summary>Computes equilibrium temperature in kelvin from stellar luminosity and distance.</summary>
        /// <param name="body">Planet body.</param>
        /// <returns>Estimated equilibrium temperature.</returns>
        public float GetEquilibriumTemperatureK(SpaceBody body)
        {
            if (body == null || body.IsStar)
            {
                return 0f;
            }

            double distance = Math.Max(0.01, body.CurrentDistanceAu);
            double luminance = Math.Max(0.0001, StarLuminositySolar);
            return (float) (255.0 * Math.Pow(luminance, 0.25) / Math.Sqrt(distance));
        }

        /// <summary>Returns whether the planet is inside the circumstellar habitable zone.</summary>
        /// <param name="body">Planet body.</param>
        /// <returns>True when inside the habitable zone.</returns>
        public bool IsInHabitableZone(SpaceBody body)
        {
            if (body == null || body.IsStar)
            {
                return false;
            }

            return body.CurrentDistanceAu >= HabitableZoneInnerAu &&
                   body.CurrentDistanceAu <= HabitableZoneOuterAu;
        }

        /// <summary>Gets a qualitative spectral class for the central star.</summary>
        /// <returns>Spectral class label.</returns>
        public string GetSpectralClass()
        {
            float temperature = _sun != null ? _sun.TemperatureKelvin : 5778f;
            if (temperature >= 7500f)
            {
                return "A-type";
            }

            if (temperature >= 6000f)
            {
                return "F-type";
            }

            if (temperature >= 5200f)
            {
                return "G-type";
            }

            if (temperature >= 3700f)
            {
                return "K-type";
            }

            return "M-type";
        }

        /// <summary>Builds derived readouts for the selected body.</summary>
        /// <returns>Info rows for the system data panel.</returns>
        public List<SpaceInfoRow> GetInfoRows()
        {
            List<SpaceInfoRow> rows = new List<SpaceInfoRow>();
            if (_selectedBody == null)
            {
                return rows;
            }

            if (_selectedBody.IsStar)
            {
                double totalSolar = _sun.MassEarths;
                for (int i = 0; i < _planets.Count; i++)
                {
                    totalSolar += _planets[i].MassEarths;
                }

                AddInfo(rows, "CLASS", GetSpectralClass());
                AddInfo(rows, "MASS", F(StarMassSolar, "0.00") + " Msun");
                AddInfo(rows, "RADIUS", F(StarRadiusSolar, "0.00") + " Rsun");
                AddInfo(rows, "TEMPERATURE", F(_sun.TemperatureKelvin, "0") + " K");
                AddInfo(rows, "LUMINOSITY", F(StarLuminositySolar, "0.00") + " Lsun");
                AddInfo(rows, "PLANETS", _planets.Count.ToString(CultureInfo.InvariantCulture));
                AddInfo(rows, "SYSTEM MASS", F((float) (totalSolar / EarthsPerSolarMass), "0.000") + " Msun");
                AddInfo(rows, "HABITABLE ZONE",
                    F(HabitableZoneInnerAu, "0.00") + " - " + F(HabitableZoneOuterAu, "0.00") + " AU");
                AddInfo(rows, "ASTEROID BELT", ShowAsteroidBelt ? "ON" : "OFF");
                return rows;
            }

            SpaceBody body = _selectedBody;
            float period = body.OrbitalPeriodDays;
            AddInfo(rows, "TYPE", "PLANET");
            AddInfo(rows, "DISTANCE NOW", F(body.CurrentDistanceAu, "0.000") + " AU");
            AddInfo(rows, "POSITION", F(body.CurrentXAu, "0.00") + ", " + F(body.CurrentYAu, "0.00") + " AU");
            AddInfo(rows, "ORBIT SPEED", F(GetOrbitalSpeedKmPerSecond(body), "0.00") + " km/s");
            AddInfo(rows, "PERIOD", F(period, "0.0") + " d");
            AddInfo(rows, "PERIOD (YR)", F(period / DaysPerJulianYear, "0.000") + " yr");
            AddInfo(rows, "PERIHELION", F(body.SemiMajorAxisAu * (1f - body.Eccentricity), "0.000") + " AU");
            AddInfo(rows, "APHELION", F(body.SemiMajorAxisAu * (1f + body.Eccentricity), "0.000") + " AU");
            AddInfo(rows, "MASS", F(body.MassEarths, "0.###") + " ME");
            AddInfo(rows, "RADIUS", F(body.RadiusEarths, "0.###") + " RE");
            AddInfo(rows, "GRAVITY", F(GetSurfaceGravityG(body), "0.00") + " g");
            AddInfo(rows, "ESCAPE VEL.", F(GetEscapeVelocityKmPerSecond(body), "0.00") + " km/s");
            AddInfo(rows, "EQ. TEMP", F(GetEquilibriumTemperatureK(body), "0.0") + " K");
            AddInfo(rows, "AXIAL TILT", F(body.AxialTiltDegrees, "0.0") + " deg");
            AddInfo(rows, "HABITABLE", IsInHabitableZone(body) ? "YES" : "NO");
            if (body.HasMoon)
            {
                AddInfo(rows, "MOON ORBIT", body.ShowMoon ? F(body.MoonDistanceKm, "0") + " km" : "HIDDEN");
                AddInfo(rows, "MOON PERIOD", body.ShowMoon ? F(body.MoonPeriodDays, "0.00") + " d" : "HIDDEN");
                AddInfo(rows, "MOON RADIUS", body.ShowMoon ? F(body.MoonRadiusEarths, "0.00") + " RE" : "HIDDEN");
            }

            return rows;
        }

        /// <summary>
        /// Adds the row using the specified rows
        /// </summary>
        /// <param name="rows">The rows</param>
        /// <param name="id">The id</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="global">The global</param>
        private static void AddRow(List<SpaceInspectorRow> rows, SpacePropertyId id, string label, string value,
            bool global)
        {
            rows.Add(new SpaceInspectorRow { Id = id, Label = label, Value = value, IsGlobal = global });
        }

        /// <summary>
        /// Adds the info using the specified rows
        /// </summary>
        /// <param name="rows">The rows</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        private static void AddInfo(List<SpaceInfoRow> rows, string label, string value)
        {
            rows.Add(new SpaceInfoRow { Label = label, Value = value });
        }

        /// <summary>
        /// Fs the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="format">The format</param>
        /// <returns>The string</returns>
        private static string F(float value, string format)
        {
            return value.ToString(format, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Clamps the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        private static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }

        /// <summary>
        /// Scales the value using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="direction">The direction</param>
        /// <param name="factor">The factor</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The float</returns>
        private static float ScaleValue(float value, int direction, float factor, float min, float max)
        {
            float scaled = direction > 0 ? value * factor : value / factor;
            return Clamp(scaled, min, max);
        }

        /// <summary>
        /// Wraps the degrees using the specified degrees
        /// </summary>
        /// <param name="degrees">The degrees</param>
        /// <returns>The float</returns>
        private static float WrapDegrees(float degrees)
        {
            float wrapped = degrees % 360f;
            return wrapped < 0f ? wrapped + 360f : wrapped;
        }

        /// <summary>
        /// Wraps the degrees using the specified degrees
        /// </summary>
        /// <param name="degrees">The degrees</param>
        /// <returns>The double</returns>
        private static double WrapDegrees(double degrees)
        {
            double wrapped = degrees % 360.0;
            return wrapped < 0.0 ? wrapped + 360.0 : wrapped;
        }
    }
}
