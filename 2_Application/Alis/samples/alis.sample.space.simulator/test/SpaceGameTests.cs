// --------------------------------------------------------------------------
//  File:SpaceGameTests.cs
//  Alis: Planetary System Simulator - deterministic simulation and rendering tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.Space.Simulator.Test
{
    /// <summary>
    ///     Verifies the Earth planetary system baseline, Keplerian orbital mechanics, editable
    ///     inspector properties, derived metrics, moon simulation, add/remove/reset flows,
    ///     rendering and the embedded asset pack.
    /// </summary>
    public class SpaceGameTests
    {
        /// <summary>
        /// Starteds
        /// </summary>
        /// <returns>The game</returns>
        private static SpaceGame Started()
        {
            SpaceGame game = new SpaceGame();
            game.StartSimulation();
            return game;
        }

        /// <summary>Verifies the default Earth system contains the Sun, eight planets and Moon.</summary>
        [Fact]
        public void StartSimulation_ShouldLoadRealEarthSystemBaseline()
        {
            SpaceGame game = new SpaceGame();
            Assert.Equal(SpaceScreen.Menu, game.Screen);
            Assert.Contains("Start Simulation", game.MainMenu.Items);
            Assert.Contains("Quit", game.MainMenu.Items);

            game.StartSimulation();

            Assert.Equal(SpaceScreen.Simulator, game.Screen);
            Assert.Equal("Sun", game.Sun.Name);
            Assert.True(game.Sun.IsStar);
            Assert.Equal(8, game.Planets.Count);
            string[] expected =
            {
                "Mercury", "Venus", "Earth", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune"
            };
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i], game.Planets[i].Name);
                Assert.False(game.Planets[i].IsStar);
                Assert.False(string.IsNullOrWhiteSpace(game.Planets[i].SpriteResource));
                Assert.True(game.Planets[i].SemiMajorAxisAu > 0f);
                Assert.True(game.Planets[i].OrbitalPeriodDays > 0f);
            }

            Assert.Equal("Earth", game.SelectedBody.Name);
            SpaceBody earth = game.Earth;
            Assert.NotNull(earth);
            Assert.Equal(1f, earth.SemiMajorAxisAu, 3);
            Assert.Equal(0.0167f, earth.Eccentricity, 3);
            Assert.Equal(365.256f, earth.OrbitalPeriodDays, 1);
            Assert.Equal(1f, earth.MassEarths, 3);
            Assert.Equal(1f, earth.RadiusEarths, 3);
            Assert.True(earth.HasMoon);
            Assert.True(earth.ShowMoon);
            Assert.Equal(384400f, earth.MoonDistanceKm, 1);
            Assert.Equal(27.322f, earth.MoonPeriodDays, 2);
            Assert.Equal(0.0, game.SimulatedDays, 6);
            Assert.Equal(20f, game.TimeScaleDaysPerSecond, 3);
            Assert.True(game.IsRunning);
            Assert.True(game.KeplerLawEnabled);
            Assert.True(game.CompressedScale);
            Assert.True(game.ShowOrbits);
            Assert.True(game.ShowTrails);
            Assert.True(game.ShowLabels);
            Assert.True(game.ShowAsteroidBelt);
        }

        /// <summary>Verifies Kepler's third law and period/distance coupling.</summary>
        [Fact]
        public void KeplerLaw_ShouldCoupleDistanceStarMassAndPeriod()
        {
            Assert.Equal(365.256f, SpaceGame.ComputeOrbitalPeriodDays(1f, 1f), 0.05f);
            Assert.Equal(87.969f, SpaceGame.ComputeOrbitalPeriodDays(0.387098f, 1f), 0.2f);
            Assert.Equal(2922.05f, SpaceGame.ComputeOrbitalPeriodDays(4f, 1f), 1.0f);
            Assert.Equal(182.628f, SpaceGame.ComputeOrbitalPeriodDays(1f, 4f), 0.05f);
            Assert.Equal(1f, SpaceGame.ComputeSemiMajorAxisAu(SpaceGame.DaysPerJulianYear, 1f), 4);

            SpaceGame game = Started();
            float earthPeriod = game.Earth.OrbitalPeriodDays;
            game.SelectSun();
            Assert.True(game.AdjustProperty(SpacePropertyId.StarMass, 1));
            Assert.True(game.StarMassSolar > 1f);
            Assert.True(game.Earth.OrbitalPeriodDays < earthPeriod);
            Assert.Equal(SpaceGame.ComputeOrbitalPeriodDays(1f, game.StarMassSolar),
                game.Earth.OrbitalPeriodDays, 3);

            game.SelectBodyByName("Earth");
            float axis = game.Earth.SemiMajorAxisAu;
            Assert.True(game.AdjustProperty(SpacePropertyId.Distance, 1));
            Assert.True(game.Earth.SemiMajorAxisAu > axis);
            Assert.Equal(SpaceGame.ComputeOrbitalPeriodDays(game.Earth.SemiMajorAxisAu, game.StarMassSolar),
                game.Earth.OrbitalPeriodDays, 2);

            float periodAfterDistance = game.Earth.OrbitalPeriodDays;
            Assert.True(game.AdjustProperty(SpacePropertyId.KeplerLaw, 1));
            Assert.False(game.KeplerLawEnabled);
            Assert.True(game.AdjustProperty(SpacePropertyId.Distance, 1));
            Assert.Equal(periodAfterDistance, game.Earth.OrbitalPeriodDays, 4);

            Assert.True(game.AdjustProperty(SpacePropertyId.KeplerLaw, 1));
            Assert.True(game.KeplerLawEnabled);
            Assert.Equal(SpaceGame.ComputeOrbitalPeriodDays(game.Earth.SemiMajorAxisAu, game.StarMassSolar),
                game.Earth.OrbitalPeriodDays, 2);

            float beforePeriod = game.Earth.OrbitalPeriodDays;
            Assert.True(game.AdjustProperty(SpacePropertyId.OrbitalPeriod, 1));
            Assert.True(game.Earth.OrbitalPeriodDays > beforePeriod);
            Assert.Equal(SpaceGame.ComputeOrbitalPeriodDays(game.Earth.SemiMajorAxisAu, game.StarMassSolar),
                game.Earth.OrbitalPeriodDays, 2);
        }

        /// <summary>Verifies elliptical orbital positions follow Kepler's equation and update with time.</summary>
        [Fact]
        public void OrbitalMechanics_ShouldTrackEllipseAndTime()
        {
            SpaceGame game = Started();
            SpaceBody earth = game.Earth;
            earth.SemiMajorAxisAu = 2f;
            earth.Eccentricity = 0.5f;
            earth.OrbitRotationDegrees = 0f;
            earth.InitialPhaseDegrees = 0f;
            var perihelion = SpaceGame.ComputeOrbitalPosition(earth, 0.0, game.StarMassSolar);
            Assert.Equal(1f, perihelion.DistanceAu, 3);
            Assert.Equal(1f, perihelion.XAu, 3);

            earth.InitialPhaseDegrees = 180f;
            var aphelion = SpaceGame.ComputeOrbitalPosition(earth, 0.0, game.StarMassSolar);
            Assert.Equal(3f, aphelion.DistanceAu, 3);
            Assert.Equal(-3f, aphelion.XAu, 3);

            earth.InitialPhaseDegrees = 0f;
            earth.Eccentricity = 0f;
            var circular = SpaceGame.ComputeOrbitalPosition(earth, 91.314, game.StarMassSolar);
            Assert.Equal(2f, circular.DistanceAu, 3);
            Assert.Equal(2f, (float) Math.Sqrt(circular.XAu * circular.XAu + circular.YAu * circular.YAu), 3);

            game.ResetSystem();
            game.SelectBodyByName("Earth");
            float x0 = game.Earth.CurrentXAu;
            float y0 = game.Earth.CurrentYAu;
            game.Update(1f);
            Assert.Equal(20.0, game.SimulatedDays, 6);
            Assert.True(Math.Abs(game.Earth.CurrentXAu - x0) > 0.001f ||
                        Math.Abs(game.Earth.CurrentYAu - y0) > 0.001f);
        }

        /// <summary>Verifies simulation determinism for the same baseline and time step.</summary>
        [Fact]
        public void Simulation_ShouldBeDeterministicAcrossRuns()
        {
            SpaceGame a = Started();
            SpaceGame b = Started();
            for (int i = 0; i < 60; i++)
            {
                a.Update(0.05f);
                b.Update(0.05f);
            }

            Assert.Equal(a.SimulatedDays, b.SimulatedDays, 6);
            for (int i = 0; i < a.Planets.Count; i++)
            {
                Assert.Equal(a.Planets[i].CurrentXAu, b.Planets[i].CurrentXAu, 5);
                Assert.Equal(a.Planets[i].CurrentYAu, b.Planets[i].CurrentYAu, 5);
                Assert.Equal(a.Planets[i].CurrentDistanceAu, b.Planets[i].CurrentDistanceAu, 5);
            }
        }

        /// <summary>Verifies time scale, play/pause state and reset behavior.</summary>
        [Fact]
        public void TimeControls_ShouldPauseAdvanceScaleAndReset()
        {
            SpaceGame game = Started();
            game.Update(1f);
            Assert.Equal(20.0, game.SimulatedDays, 5);
            Assert.False(game.ToggleRunning());
            double frozen = game.SimulatedDays;
            game.Update(2f);
            Assert.Equal(frozen, game.SimulatedDays, 6);
            Assert.True(game.ToggleRunning());

            Assert.True(game.AdjustProperty(SpacePropertyId.TimeSpeed, 1));
            Assert.Equal(25f, game.TimeScaleDaysPerSecond, 3);
            game.Update(2f);
            Assert.Equal(frozen + 50.0, game.SimulatedDays, 4);

            game.Pause();
            Assert.Equal(SpaceScreen.Paused, game.Screen);
            double pausedDays = game.SimulatedDays;
            game.Update(3f);
            Assert.Equal(pausedDays, game.SimulatedDays, 6);
            game.Resume();
            Assert.Equal(SpaceScreen.Simulator, game.Screen);

            game.ResetSystem();
            Assert.Equal(0.0, game.SimulatedDays, 6);
            Assert.Equal(20f, game.TimeScaleDaysPerSecond, 3);
            Assert.Equal("Earth", game.SelectedBody.Name);
            Assert.Equal(SpaceEvent.Reset, game.ConsumeEvent());
            Assert.Equal(SpaceEvent.None, game.ConsumeEvent());
        }

        /// <summary>Verifies the inspector exposes body and global rows and navigates rows.</summary>
        [Fact]
        public void Inspector_ShouldExposeRowsAndNavigateSelection()
        {
            SpaceGame game = Started();
            List<SpaceInspectorRow> rows = game.GetInspectorRows();
            Assert.Contains(rows, r => r.Id == SpacePropertyId.Distance);
            Assert.Contains(rows, r => r.Id == SpacePropertyId.Eccentricity);
            Assert.Contains(rows, r => r.Id == SpacePropertyId.OrbitalPeriod);
            Assert.Contains(rows, r => r.Id == SpacePropertyId.MoonDistance);
            Assert.Contains(rows, r => r.Id == SpacePropertyId.ShowMoon);
            Assert.Contains(rows, r => r.Id == SpacePropertyId.TimeSpeed && r.IsGlobal);
            Assert.Contains(rows, r => r.Id == SpacePropertyId.KeplerLaw && r.IsGlobal);
            Assert.Equal(0, game.SelectedRowIndex);
            Assert.Equal(SpacePropertyId.Distance, game.GetSelectedRow().Id);

            int next = game.MoveSelectedRow(1);
            Assert.Equal(1, next);
            Assert.Equal(SpacePropertyId.Eccentricity, game.GetSelectedRow().Id);
            int wrapped = game.MoveSelectedRow(-2);
            Assert.Equal(rows.Count - 1, wrapped);
            Assert.True(game.SelectRow(0));
            Assert.False(game.SelectRow(rows.Count + 10));

            game.SelectSun();
            rows = game.GetInspectorRows();
            Assert.Contains(rows, r => r.Id == SpacePropertyId.StarMass);
            Assert.Contains(rows, r => r.Id == SpacePropertyId.StarRadius);
            Assert.Contains(rows, r => r.Id == SpacePropertyId.StarTemperature);
            Assert.DoesNotContain(rows, r => r.Id == SpacePropertyId.Distance);
            Assert.Equal(3, rows.Count(r => !r.IsGlobal));
        }

        /// <summary>Verifies every editable body and system property changes and wraps/clamps correctly.</summary>
        [Fact]
        public void AdjustProperty_ShouldChangeEveryEditableAspect()
        {
            SpaceGame game = Started();
            SpaceBody earth = game.Earth;

            // Planet orbital and physical properties.
            Assert.True(game.AdjustSelectedProperty(1));
            Assert.True(earth.SemiMajorAxisAu > 1f);
            Assert.True(game.AdjustProperty(SpacePropertyId.Eccentricity, 1));
            Assert.True(earth.Eccentricity > 0.0167f);
            Assert.True(game.AdjustProperty(SpacePropertyId.OrbitalPeriod, 1));
            Assert.True(game.AdjustProperty(SpacePropertyId.Mass, 1));
            Assert.True(earth.MassEarths > 1f);
            Assert.True(game.AdjustProperty(SpacePropertyId.Radius, 1));
            Assert.True(earth.RadiusEarths > 1f);
            Assert.True(game.AdjustProperty(SpacePropertyId.AxialTilt, 1));
            Assert.True(earth.AxialTiltDegrees > 23.44f);
            Assert.True(game.AdjustProperty(SpacePropertyId.OrbitRotation, 1));
            Assert.True(earth.OrbitRotationDegrees > 102.94f);
            Assert.True(game.AdjustProperty(SpacePropertyId.Phase, 1));
            Assert.True(earth.InitialPhaseDegrees >= 100.46f);
            Assert.True(game.AdjustProperty(SpacePropertyId.Tint, 1));
            Assert.Equal(1, earth.TintIndex);
            Assert.True(game.AdjustProperty(SpacePropertyId.Tint, -1));
            Assert.Equal(0, earth.TintIndex);
            Assert.True(game.AdjustProperty(SpacePropertyId.Tint, -1));
            Assert.Equal(SpaceTints.Palette.Length - 1, earth.TintIndex);

            // Moon properties.
            Assert.True(game.AdjustProperty(SpacePropertyId.MoonDistance, 1));
            Assert.True(earth.MoonDistanceKm > 384400f);
            Assert.True(game.AdjustProperty(SpacePropertyId.MoonPeriod, 1));
            Assert.True(earth.MoonPeriodDays > 27.322f);
            Assert.True(game.AdjustProperty(SpacePropertyId.MoonRadius, 1));
            Assert.True(earth.MoonRadiusEarths > 0.2727f);
            Assert.True(game.AdjustProperty(SpacePropertyId.ShowMoon, 1));
            Assert.False(earth.ShowMoon);
            Assert.True(game.AdjustProperty(SpacePropertyId.ShowMoon, 1));
            Assert.True(earth.ShowMoon);

            // Global settings.
            Assert.True(game.AdjustProperty(SpacePropertyId.TimeSpeed, 1));
            Assert.True(game.TimeScaleDaysPerSecond > 20f);
            Assert.True(game.AdjustProperty(SpacePropertyId.CompressedScale, 1));
            Assert.False(game.CompressedScale);
            Assert.True(game.AdjustProperty(SpacePropertyId.ShowOrbits, 1));
            Assert.False(game.ShowOrbits);
            Assert.True(game.AdjustProperty(SpacePropertyId.ShowTrails, 1));
            Assert.False(game.ShowTrails);
            Assert.True(game.AdjustProperty(SpacePropertyId.ShowLabels, 1));
            Assert.False(game.ShowLabels);
            Assert.True(game.AdjustProperty(SpacePropertyId.ShowAsteroidBelt, 1));
            Assert.False(game.ShowAsteroidBelt);

            // Star properties.
            game.SelectSun();
            Assert.True(game.AdjustProperty(SpacePropertyId.StarMass, 1));
            Assert.True(game.StarMassSolar > 1f);
            Assert.True(game.AdjustProperty(SpacePropertyId.StarRadius, 1));
            Assert.True(game.StarRadiusSolar > 1f);
            Assert.True(game.AdjustProperty(SpacePropertyId.StarTemperature, 1));
            Assert.True(game.Sun.TemperatureKelvin > 5778f);

            // Invalid combinations are rejected.
            Assert.False(game.AdjustProperty(SpacePropertyId.Distance, 1));
            game.SelectBodyByName("Earth");
            Assert.False(game.AdjustProperty(SpacePropertyId.StarMass, 1));
            Assert.False(game.AdjustSelectedProperty(0));
        }

        /// <summary>Verifies editable values respect their physical/UI limits.</summary>
        [Fact]
        public void AdjustProperty_ShouldClampAtBounds()
        {
            SpaceGame game = Started();
            game.SelectSun();
            for (int i = 0; i < 100; i++)
            {
                game.AdjustProperty(SpacePropertyId.StarMass, 1);
                game.AdjustProperty(SpacePropertyId.StarRadius, 1);
                game.AdjustProperty(SpacePropertyId.StarTemperature, 1);
            }

            Assert.Equal(3f, game.StarMassSolar, 3);
            Assert.Equal(3f, game.StarRadiusSolar, 3);
            Assert.Equal(12000f, game.Sun.TemperatureKelvin, 0);
            for (int i = 0; i < 100; i++)
            {
                game.AdjustProperty(SpacePropertyId.StarMass, -1);
                game.AdjustProperty(SpacePropertyId.StarRadius, -1);
                game.AdjustProperty(SpacePropertyId.StarTemperature, -1);
            }

            Assert.Equal(0.2f, game.StarMassSolar, 3);
            Assert.Equal(0.2f, game.StarRadiusSolar, 3);
            Assert.Equal(2500f, game.Sun.TemperatureKelvin, 0);

            game.SelectBodyByName("Earth");
            for (int i = 0; i < 200; i++)
            {
                game.AdjustProperty(SpacePropertyId.Eccentricity, 1);
                game.AdjustProperty(SpacePropertyId.Radius, 1);
                game.AdjustProperty(SpacePropertyId.Mass, 1);
                game.AdjustProperty(SpacePropertyId.AxialTilt, 1);
            }

            Assert.Equal(0.85f, game.Earth.Eccentricity, 3);
            Assert.Equal(40f, game.Earth.RadiusEarths, 3);
            Assert.Equal(100000f, game.Earth.MassEarths, 2);
            Assert.Equal(180f, game.Earth.AxialTiltDegrees, 2);
            for (int i = 0; i < 200; i++)
            {
                game.AdjustProperty(SpacePropertyId.Eccentricity, -1);
                game.AdjustProperty(SpacePropertyId.Radius, -1);
                game.AdjustProperty(SpacePropertyId.Mass, -1);
                game.AdjustProperty(SpacePropertyId.AxialTilt, -1);
                game.AdjustProperty(SpacePropertyId.Distance, -1);
            }

            Assert.Equal(0f, game.Earth.Eccentricity, 3);
            Assert.Equal(0.05f, game.Earth.RadiusEarths, 3);
            Assert.Equal(0.001f, game.Earth.MassEarths, 4);
            Assert.Equal(0f, game.Earth.AxialTiltDegrees, 2);
            Assert.Equal(0.05f, game.Earth.SemiMajorAxisAu, 3);
        }

        /// <summary>Verifies derived Earth metrics, information rows and habitable zone readings.</summary>
        [Fact]
        public void DerivedData_ShouldComputeEarthMetricsAndInfoRows()
        {
            SpaceGame game = Started();
            SpaceBody earth = game.Earth;
            Assert.Equal(29.78f, game.GetOrbitalSpeedKmPerSecond(earth), 0.5f);
            Assert.Equal(1f, SpaceGame.GetSurfaceGravityG(earth), 2);
            Assert.Equal(11.186f, SpaceGame.GetEscapeVelocityKmPerSecond(earth), 0.1f);
            Assert.Equal(255f, game.GetEquilibriumTemperatureK(earth), 1f);
            Assert.True(game.IsInHabitableZone(earth));
            Assert.Equal(1f, game.StarLuminositySolar, 2);
            Assert.InRange(game.HabitableZoneInnerAu, 0.9f, 1.0f);
            Assert.InRange(game.HabitableZoneOuterAu, 1.3f, 1.4f);
            Assert.Equal("G-type", game.GetSpectralClass());

            List<SpaceInfoRow> earthInfo = game.GetInfoRows();
            Assert.Contains(earthInfo, r => r.Label == "ORBIT SPEED");
            Assert.Contains(earthInfo, r => r.Label == "GRAVITY");
            Assert.Contains(earthInfo, r => r.Label == "HABITABLE" && r.Value == "YES");
            Assert.Contains(earthInfo, r => r.Label == "MOON ORBIT" && r.Value.Contains("km"));
            Assert.Contains(earthInfo, r => r.Label == "MOON PERIOD");

            // Mass and radius edits change gravity and escape velocity.
            Assert.True(game.AdjustProperty(SpacePropertyId.Mass, 1));
            Assert.True(game.AdjustProperty(SpacePropertyId.Mass, 1));
            Assert.True(game.AdjustProperty(SpacePropertyId.Radius, 1));
            Assert.True(SpaceGame.GetSurfaceGravityG(earth) > 1f);
            Assert.True(SpaceGame.GetEscapeVelocityKmPerSecond(earth) > 11.186f);

            // Moving Earth outward cools it and leaves the habitable zone.
            earth.SemiMajorAxisAu = 10f;
            earth.OrbitRotationDegrees = 0f;
            earth.InitialPhaseDegrees = 0f;
            game.Update(0.001f);
            Assert.True(game.GetEquilibriumTemperatureK(earth) < 120f);
            Assert.False(game.IsInHabitableZone(earth));

            // Star edits change luminosity and habitable zone.
            game.SelectSun();
            float luminosity = game.StarLuminositySolar;
            game.AdjustProperty(SpacePropertyId.StarRadius, 1);
            Assert.True(game.StarLuminositySolar > luminosity);
            game.Sun.TemperatureKelvin = 3000f;
            Assert.Equal("M-type", game.GetSpectralClass());
            List<SpaceInfoRow> sunInfo = game.GetInfoRows();
            Assert.Contains(sunInfo, r => r.Label == "PLANETS" && r.Value == "8");
            Assert.Contains(sunInfo, r => r.Label == "HABITABLE ZONE");
            Assert.Contains(sunInfo, r => r.Label == "SYSTEM MASS");
        }

        /// <summary>Verifies vis-viva speed is faster at perihelion than at aphelion.</summary>
        [Fact]
        public void OrbitalSpeed_ShouldBeHigherAtPerihelion()
        {
            SpaceGame game = Started();
            SpaceBody earth = game.Earth;
            earth.SemiMajorAxisAu = 2f;
            earth.Eccentricity = 0.5f;
            earth.OrbitRotationDegrees = 0f;
            earth.InitialPhaseDegrees = 0f;
            game.Update(0.000001f);
            float perihelionSpeed = game.GetOrbitalSpeedKmPerSecond(earth);

            earth.InitialPhaseDegrees = 180f;
            game.Update(0.000001f);
            float aphelionSpeed = game.GetOrbitalSpeedKmPerSecond(earth);
            Assert.True(perihelionSpeed > aphelionSpeed);
        }

        /// <summary>Verifies Earth's Moon orbits according to its period and visibility settings.</summary>
        [Fact]
        public void Moon_ShouldOrbitAndRespectConfiguration()
        {
            SpaceGame game = Started();
            SpaceBody earth = game.Earth;
            Assert.Equal(0f, game.MoonAngleDegrees, 3);
            game.Update(1f); // 20 days.
            float expected = (float) (20.0 / 27.322 * 360.0 % 360.0);
            Assert.Equal(expected, game.MoonAngleDegrees, 1);
            Assert.True(game.AdjustProperty(SpacePropertyId.MoonPeriod, 1));
            Assert.True(earth.MoonPeriodDays > 27.322f);
            earth.ShowMoon = false;
            Assert.Equal(0f, game.MoonAngleDegrees, 3);
            earth.ShowMoon = true;
            Assert.True(game.MoonAngleDegrees > 0f);
            Assert.True(game.AdjustProperty(SpacePropertyId.MoonDistance, 1));
            Assert.True(game.AdjustProperty(SpacePropertyId.MoonRadius, 1));
            Assert.True(game.AdjustProperty(SpacePropertyId.ShowMoon, 1));
            Assert.False(earth.ShowMoon);
            List<SpaceInfoRow> rows = game.GetInfoRows();
            Assert.Contains(rows, r => r.Label == "MOON ORBIT" && r.Value == "HIDDEN");
        }

        /// <summary>Verifies adding, removing and reporting planets works within system limits.</summary>
        [Fact]
        public void AddRemovePlanet_ShouldRespectLimitsAndReset()
        {
            SpaceGame game = Started();
            SpaceBody added = game.AddPlanet();
            Assert.NotNull(added);
            Assert.Equal(9, game.Planets.Count);
            Assert.Equal("Planet 9", added.Name);
            Assert.Same(added, game.SelectedBody);
            Assert.True(added.SemiMajorAxisAu > game.FindPlanet("Neptune").SemiMajorAxisAu);
            Assert.Equal(SpaceEvent.AddPlanet, game.ConsumeEvent());

            Assert.True(game.RemoveSelectedPlanet());
            Assert.Equal(8, game.Planets.Count);
            Assert.Null(game.FindPlanet("Planet 9"));
            Assert.NotNull(game.SelectedBody);
            Assert.Equal(SpaceEvent.RemovePlanet, game.ConsumeEvent());

            game.SelectSun();
            Assert.False(game.RemoveSelectedPlanet());
            while (game.Planets.Count < SpaceGame.MaxPlanets)
            {
                Assert.NotNull(game.AddPlanet());
            }

            Assert.Null(game.AddPlanet());
            Assert.Equal(SpaceGame.MaxPlanets, game.Planets.Count);

            game.ResetSystem();
            Assert.Equal(8, game.Planets.Count);
            Assert.NotNull(game.Earth);
            Assert.True(game.Earth.ShowMoon);
            Assert.Equal("Earth", game.SelectedBody.Name);
        }

        /// <summary>Verifies selecting bodies, cycling, number shortcuts and event consumption.</summary>
        [Fact]
        public void SelectionAndEvents_ShouldWork()
        {
            SpaceGame game = Started();
            game.ConsumeEvent();
            Assert.True(game.SelectSun());
            Assert.Equal("Sun", game.SelectedBody.Name);
            Assert.Equal(SpaceEvent.Select, game.ConsumeEvent());
            Assert.False(game.SelectSun());
            Assert.Equal(SpaceEvent.None, game.ConsumeEvent());

            Assert.True(game.SelectBodyByName("mars"));
            Assert.Equal("Mars", game.SelectedBody.Name);
            Assert.False(game.SelectBodyByName("Planet X"));
            Assert.False(game.SelectPlanet(-1));
            Assert.False(game.SelectPlanet(99));
            Assert.True(game.SelectPlanet(7));
            Assert.Equal("Neptune", game.SelectedBody.Name);
            SpaceBody next = game.CycleSelection(1);
            Assert.Equal("Sun", next.Name);
            SpaceBody previous = game.CycleSelection(-1);
            Assert.Equal("Neptune", previous.Name);

            game.ConsumeEvent();
            Assert.True(game.AdjustSelectedProperty(1));
            Assert.Equal(SpaceEvent.Adjust, game.ConsumeEvent());
            Assert.True(game.AdjustProperty(SpacePropertyId.ShowLabels, 1));
            Assert.Equal(SpaceEvent.Toggle, game.ConsumeEvent());
            Assert.False(game.ToggleRunning());
            Assert.Equal(SpaceEvent.RunState, game.ConsumeEvent());
        }

        /// <summary>Verifies pause/resume and menu transitions.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            SpaceGame game = new SpaceGame();
            Assert.Equal(SpaceScreen.Menu, game.Screen);
            game.StartSimulation();
            Assert.Equal(SpaceScreen.Simulator, game.Screen);
            game.Pause();
            Assert.Equal(SpaceScreen.Paused, game.Screen);
            Assert.Contains("Resume", game.PauseMenu.Items);
            Assert.Contains("Reset System", game.PauseMenu.Items);
            Assert.Contains("Main Menu", game.PauseMenu.Items);
            game.Resume();
            Assert.Equal(SpaceScreen.Simulator, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(SpaceScreen.Menu, game.Screen);
            Assert.Equal(0, game.MainMenu.SelectedIndex);
        }

        /// <summary>Verifies the director renders menu, simulator, pause and help screens with loaded art.</summary>
        [Fact]
        public void Director_ShouldRenderEveryScreenAndHelpOverlay()
        {
            _ = typeof(SpaceGame).Assembly;
            SpaceDirector director = new SpaceDirector();
            director.StartForTest();
            UiBatch ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            Assert.Contains(ui.Texts, text => text.Text == "PLANETARY SYSTEM SIMULATOR");
            Assert.Contains(ui.Images, image => image.Image.Width == 64 && image.Image.Height == 64);

            director.Game.StartSimulation();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 100);
            Assert.Contains(ui.Texts, text => text.Text == "INSPECTOR");
            Assert.Contains(ui.Texts, text => text.Text == "SYSTEM DATA");
            Assert.Contains(ui.Texts, text => text.Text == "EARTH");
            Assert.All(ui.Images, image => Assert.NotNull(image.Image));

            director.Game.SelectSun();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.Contains(ui.Texts, text => text.Text == "SUN");

            director.Game.Pause();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.Contains(ui.Texts, text => text.Text == "SIMULATION PAUSED");

            director.HelpOverlay = true;
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.Contains(ui.Texts, text => text.Text.Contains("FIELD GUIDE"));
            Assert.Contains(ui.Texts, text => text.Text == "LIVE SYSTEM");
            director.HelpOverlay = false;
        }

        /// <summary>Verifies all new planetary sprites decode through AssetRegistry.</summary>
        [Fact]
        public void Assets_ShouldContainAndDecodePlanetarySpritesAndSounds()
        {
            _ = typeof(SpaceGame).Assembly;
            string[] images =
            {
                "app.bmp", "sun.bmp", "moon.bmp", "space_asteroid.bmp",
                "planet_mercury.bmp", "planet_venus.bmp", "planet_earth.bmp", "planet_mars.bmp",
                "planet_jupiter.bmp", "planet_saturn.bmp", "planet_uranus.bmp", "planet_neptune.bmp",
                "planet_generic.bmp", "font/mono.bmp"
            };
            foreach (string resource in images)
            {
                Image image = Image.LoadImageFromResources(resource);
                Assert.NotNull(image);
                Assert.True(image.Width > 0);
                Assert.True(image.Height > 0);
                Assert.Equal(image.Width * image.Height * 4, image.Data.Length);
            }

            Image earth = Image.LoadImageFromResources("planet_earth.bmp");
            Assert.Equal(64, earth.Width);
            Assert.Equal(64, earth.Height);
            Assert.True(earth.Data.Where((value, index) => index % 4 == 3).Any(alpha => alpha > 0));

            string[] sounds =
            {
                "soundtrack.wav", "ambient_space.wav", "sfx_select.wav", "sfx_adjust.wav", "sfx_confirm.wav",
                "sfx_reset.wav", "sfx_toggle.wav", "sfx_add.wav", "sfx_remove.wav", "sfx_run.wav"
            };
            using Stream archiveStream = typeof(SpaceGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(archiveStream);
            using ZipArchive archive = new ZipArchive(archiveStream, ZipArchiveMode.Read);
            HashSet<string> names = new HashSet<string>(
                archive.Entries.Where(e => !string.IsNullOrEmpty(e.Name)).Select(e => e.FullName.Replace('\\', '/')),
                StringComparer.Ordinal);
            Assert.Equal(images.Length + sounds.Length, names.Count);
            foreach (string resource in images)
            {
                Assert.Contains(resource, names);
            }

            foreach (string sound in sounds)
            {
                Assert.Contains(sound, names);
                ZipArchiveEntry entry = archive.GetEntry(sound);
                Assert.NotNull(entry);
                Assert.True(entry.Length > 1000);
            }

            Assert.DoesNotContain("space_ship.bmp", names);
            Assert.DoesNotContain("space_station.bmp", names);
            Assert.DoesNotContain("space_crystal.bmp", names);
        }
    }
}
