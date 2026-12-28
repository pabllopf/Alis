// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SpaceGame.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Space.Simulator
{
    /// <summary>
    ///     Identifies which screen the Space Simulator sample is showing.
    /// </summary>
    public enum SpaceScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Active flight.</summary>
        Playing,

        /// <summary>Paused flight.</summary>
        Paused,

        /// <summary>Failed mission.</summary>
        GameOver,

        /// <summary>Completed deliveries.</summary>
        Victory
    }

    /// <summary>
    ///     Identifies a simulation event used for feedback and sound.
    /// </summary>
    public enum SpaceEvent
    {
        /// <summary>No event.</summary>
        None,

        /// <summary>Thrust was applied.</summary>
        Thrust,

        /// <summary>A crystal was collected.</summary>
        Pickup,

        /// <summary>Cargo was delivered at the station.</summary>
        Dock,

        /// <summary>The ship took asteroid damage.</summary>
        Damage,

        /// <summary>The mission target was reached.</summary>
        Victory
    }

    /// <summary>
    ///     One drifting asteroid in the space simulator.
    /// </summary>
    public sealed class SpaceAsteroid
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets horizontal velocity.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets vertical velocity.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets diameter.</summary>
        public float Size { get; set; }

        /// <summary>Gets or sets rotation in degrees.</summary>
        public float Rotation { get; set; }

        /// <summary>Gets or sets angular velocity.</summary>
        public float RotationSpeed { get; set; }
    }

    /// <summary>
    ///     One collectible energy crystal.
    /// </summary>
    public sealed class SpaceCrystal
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets rotation in degrees.</summary>
        public float Rotation { get; set; }
    }

    /// <summary>
    ///     Deterministic zero-gravity space simulator: fly with rotation and thrust, collect
    ///     energy crystals, dock at the station to deliver cargo and refuel, avoid asteroids,
    ///     and complete the delivery objective before shields fail.
    /// </summary>
    public sealed class SpaceGame
    {
        /// <summary>Logical design width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical design height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Ship radius.</summary>
        public const float ShipRadius = 22f;

        /// <summary>Rotation speed in degrees per second.</summary>
        public const float TurnSpeed = 200f;

        /// <summary>Thrust acceleration in pixels per second squared.</summary>
        public const float ThrustAcceleration = 380f;

        /// <summary>Maximum ship speed.</summary>
        public const float MaxSpeed = 430f;

        /// <summary>Maximum cargo capacity.</summary>
        public const int MaxCargo = 4;

        /// <summary>Deliveries required to win.</summary>
        public const int TargetDeliveries = 5;

        /// <summary>Station center X.</summary>
        public const float StationX = 1060f;

        /// <summary>Station center Y.</summary>
        public const float StationY = 180f;

        /// <summary>Station docking radius.</summary>
        public const float StationRadius = 78f;

        /// <summary>
        /// The space asteroid
        /// </summary>
        private readonly List<SpaceAsteroid> _asteroids = new List<SpaceAsteroid>();
        /// <summary>
        /// The space crystal
        /// </summary>
        private readonly List<SpaceCrystal> _crystals = new List<SpaceCrystal>();
        /// <summary>
        /// The invulnerable
        /// </summary>
        private float _invulnerable;
        /// <summary>
        /// The elapsed
        /// </summary>
        private float _elapsed;
        /// <summary>
        /// The random state
        /// </summary>
        private uint _randomState = 0x5FACE026u;
        /// <summary>
        /// The holding cargo
        /// </summary>
        private bool _holdingCargo;

        /// <summary>Initializes the simulator in the main menu.</summary>
        public SpaceGame()
        {
            MainMenu = new UiMenu(new[] { "Start Mission", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Try Again", "Main Menu" });
            VictoryMenu = new UiMenu(new[] { "Fly Again", "Main Menu" });
            Screen = SpaceScreen.Menu;
            ShipX = 360f;
            ShipY = 500f;
            ShipRotation = -35f;
        }

        /// <summary>Gets the current screen.</summary>
        public SpaceScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets the victory menu.</summary>
        public UiMenu VictoryMenu { get; }

        /// <summary>Gets ship center X.</summary>
        public float ShipX { get; private set; }

        /// <summary>Gets ship center Y.</summary>
        public float ShipY { get; private set; }

        /// <summary>Gets ship velocity X.</summary>
        public float ShipVx { get; private set; }

        /// <summary>Gets ship velocity Y.</summary>
        public float ShipVy { get; private set; }

        /// <summary>Gets ship rotation in degrees.</summary>
        public float ShipRotation { get; private set; }

        /// <summary>Gets shield points (0..3).</summary>
        public int Shields { get; private set; } = 3;

        /// <summary>Gets remaining fuel (0..100).</summary>
        public float Fuel { get; private set; } = 100f;

        /// <summary>Gets current carried crystal count.</summary>
        public int Cargo { get; private set; }

        /// <summary>Gets completed deliveries.</summary>
        public int Deliveries { get; private set; }

        /// <summary>Gets total score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets best score this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets elapsed seconds.</summary>
        public float Elapsed => _elapsed;

        /// <summary>Gets remaining invulnerability seconds.</summary>
        public float InvulnerableSeconds => _invulnerable;

        /// <summary>Gets active asteroids.</summary>
        public IReadOnlyList<SpaceAsteroid> Asteroids => _asteroids;

        /// <summary>Gets active crystals.</summary>
        public IReadOnlyList<SpaceCrystal> Crystals => _crystals;

        /// <summary>Gets the latest event.</summary>
        public SpaceEvent LastEvent { get; private set; }

        /// <summary>Starts a fresh mission.</summary>
        public void StartGame()
        {
            _asteroids.Clear();
            _crystals.Clear();
            _elapsed = 0f;
            _invulnerable = 1.2f;
            _holdingCargo = false;
            ShipX = 360f;
            ShipY = 500f;
            ShipVx = 0f;
            ShipVy = 0f;
            ShipRotation = -35f;
            Shields = 3;
            Fuel = 100f;
            Cargo = 0;
            Deliveries = 0;
            Score = 0;
            LastEvent = SpaceEvent.None;
            for (int i = 0; i < 5; i++)
            {
                SpawnCrystal();
            }

            for (int i = 0; i < 7; i++)
            {
                SpawnAsteroid();
            }

            Screen = SpaceScreen.Playing;
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = SpaceScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses an active mission.</summary>
        public void Pause()
        {
            if (Screen == SpaceScreen.Playing)
            {
                Screen = SpaceScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused mission.</summary>
        public void Resume()
        {
            if (Screen == SpaceScreen.Paused)
            {
                Screen = SpaceScreen.Playing;
            }
        }

        /// <summary>Advances the simulation.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="turnLeft">True to rotate left.</param>
        /// <param name="turnRight">True to rotate right.</param>
        /// <param name="thrust">True to apply thrust.</param>
        public void Update(float deltaTime, bool turnLeft, bool turnRight, bool thrust)
        {
            if (Screen != SpaceScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            _elapsed += deltaTime;
            LastEvent = SpaceEvent.None;
            if (_invulnerable > 0f)
            {
                _invulnerable -= deltaTime;
            }

            float turn = (turnRight ? 1f : 0f) - (turnLeft ? 1f : 0f);
            ShipRotation = Wrap(ShipRotation + turn * TurnSpeed * deltaTime, 0f, 360f);
            if (thrust && Fuel > 0f)
            {
                float radians = ShipRotation * (float) Math.PI / 180f;
                ShipVx += (float) Math.Cos(radians) * ThrustAcceleration * deltaTime;
                ShipVy += (float) Math.Sin(radians) * ThrustAcceleration * deltaTime;
                Fuel = Math.Max(0f, Fuel - 9f * deltaTime);
                LastEvent = SpaceEvent.Thrust;
            }

            float drag = Math.Max(0f, 1f - 0.06f * deltaTime);
            ShipVx *= drag;
            ShipVy *= drag;
            float speed = (float) Math.Sqrt(ShipVx * ShipVx + ShipVy * ShipVy);
            if (speed > MaxSpeed)
            {
                float scale = MaxSpeed / speed;
                ShipVx *= scale;
                ShipVy *= scale;
            }

            ShipX = Wrap(ShipX + ShipVx * deltaTime, 0f, DesignWidth);
            ShipY = Wrap(ShipY + ShipVy * deltaTime, 0f, DesignHeight);

            for (int i = 0; i < _asteroids.Count; i++)
            {
                SpaceAsteroid asteroid = _asteroids[i];
                asteroid.X = Wrap(asteroid.X + asteroid.Vx * deltaTime, 0f, DesignWidth);
                asteroid.Y = Wrap(asteroid.Y + asteroid.Vy * deltaTime, 0f, DesignHeight);
                asteroid.Rotation = Wrap(asteroid.Rotation + asteroid.RotationSpeed * deltaTime, 0f, 360f);
            }

            for (int i = _crystals.Count - 1; i >= 0; i--)
            {
                SpaceCrystal crystal = _crystals[i];
                crystal.Rotation = Wrap(crystal.Rotation + 55f * deltaTime, 0f, 360f);
                float dx = crystal.X - ShipX;
                float dy = crystal.Y - ShipY;
                if (dx * dx + dy * dy <= 44f * 44f && Cargo < MaxCargo)
                {
                    _crystals.RemoveAt(i);
                    Cargo++;
                    Score += 25;
                    LastEvent = SpaceEvent.Pickup;
                }
            }

            ResolveStationDocking();
            if (Screen != SpaceScreen.Playing)
            {
                return;
            }

            ResolveAsteroidDamage();
            while (_crystals.Count < MaxCargo + 1 && Screen == SpaceScreen.Playing)
            {
                SpawnCrystal();
            }
        }

        /// <summary>Adds a deterministic asteroid for tests.</summary>
        /// <param name="x">Center X.</param>
        /// <param name="y">Center Y.</param>
        /// <param name="size">Diameter.</param>
        internal void AddAsteroid(float x, float y, float size)
        {
            _asteroids.Add(new SpaceAsteroid
            {
                X = x,
                Y = y,
                Size = size,
                Rotation = NextRandom() % 360,
                RotationSpeed = -45f + NextRandom() % 90
            });
        }

        /// <summary>Adds a deterministic crystal for tests.</summary>
        /// <param name="x">Center X.</param>
        /// <param name="y">Center Y.</param>
        internal void AddCrystal(float x, float y)
        {
            _crystals.Add(new SpaceCrystal { X = x, Y = y });
        }

        /// <summary>Sets ship state for deterministic tests.</summary>
        /// <param name="x">Center X.</param>
        /// <param name="y">Center Y.</param>
        /// <param name="rotation">Rotation in degrees.</param>
        internal void SetShipForTest(float x, float y, float rotation)
        {
            ShipX = x;
            ShipY = y;
            ShipRotation = rotation;
            ShipVx = 0f;
            ShipVy = 0f;
            _invulnerable = 0f;
        }

        /// <summary>Clears asteroids and crystals for deterministic tests.</summary>
        internal void ClearFieldForTest()
        {
            _asteroids.Clear();
            _crystals.Clear();
        }

        /// <summary>
        /// Resolves the station docking
        /// </summary>
        private void ResolveStationDocking()
        {
            float dx = ShipX - StationX;
            float dy = ShipY - StationY;
            bool insideStation = dx * dx + dy * dy <= StationRadius * StationRadius;
            if (insideStation && Cargo > 0 && !_holdingCargo)
            {
                Deliveries += Cargo;
                Score += Cargo * 100;
                Cargo = 0;
                Fuel = 100f;
                Shields = Math.Min(3, Shields + 1);
                LastEvent = SpaceEvent.Dock;
                _holdingCargo = true;
                if (Deliveries >= TargetDeliveries)
                {
                    if (Score > BestScore)
                    {
                        BestScore = Score;
                    }

                    Screen = SpaceScreen.Victory;
                    VictoryMenu.Select(0);
                }

                return;
            }

            if (insideStation)
            {
                Fuel = 100f;
                return;
            }

            _holdingCargo = false;
        }

        /// <summary>
        /// Resolves the asteroid damage
        /// </summary>
        private void ResolveAsteroidDamage()
        {
            if (_invulnerable > 0f)
            {
                return;
            }

            for (int i = 0; i < _asteroids.Count; i++)
            {
                SpaceAsteroid asteroid = _asteroids[i];
                float dx = asteroid.X - ShipX;
                float dy = asteroid.Y - ShipY;
                float reach = ShipRadius + asteroid.Size * 0.36f;
                if (dx * dx + dy * dy > reach * reach)
                {
                    continue;
                }

                Shields--;
                _invulnerable = 2f;
                ShipX = 360f;
                ShipY = 500f;
                ShipVx = 0f;
                ShipVy = 0f;
                LastEvent = SpaceEvent.Damage;
                if (Shields <= 0)
                {
                    Shields = 0;
                    if (Score > BestScore)
                    {
                        BestScore = Score;
                    }

                    Screen = SpaceScreen.GameOver;
                    GameOverMenu.Select(0);
                }

                return;
            }
        }

        /// <summary>
        /// Spawns the crystal
        /// </summary>
        private void SpawnCrystal()
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                float x = 80f + (float) (NextRandom() % 10000) / 10000f * (DesignWidth - 160f);
                float y = 100f + (float) (NextRandom() % 10000) / 10000f * (DesignHeight - 200f);
                float dx = x - StationX;
                float dy = y - StationY;
                if (dx * dx + dy * dy < 150f * 150f)
                {
                    continue;
                }

                dx = x - ShipX;
                dy = y - ShipY;
                if (dx * dx + dy * dy < 110f * 110f)
                {
                    continue;
                }

                _crystals.Add(new SpaceCrystal { X = x, Y = y, Rotation = NextRandom() % 360 });
                return;
            }
        }

        /// <summary>
        /// Spawns the asteroid
        /// </summary>
        private void SpawnAsteroid()
        {
            float x = NextRandom() % 1280;
            float y = NextRandom() % 720;
            float dx = x - StationX;
            float dy = y - StationY;
            if (dx * dx + dy * dy < 180f * 180f)
            {
                x = 200f;
                y = 360f;
            }

            float angle = (float) (NextRandom() % 360) * (float) Math.PI / 180f;
            float speed = 40f + NextRandom() % 65;
            _asteroids.Add(new SpaceAsteroid
            {
                X = x,
                Y = y,
                Vx = (float) Math.Cos(angle) * speed,
                Vy = (float) Math.Sin(angle) * speed,
                Size = 46f + NextRandom() % 42,
                Rotation = NextRandom() % 360,
                RotationSpeed = -55f + NextRandom() % 110
            });
        }

        /// <summary>
        /// Nexts the random
        /// </summary>
        /// <returns>The random state</returns>
        private uint NextRandom()
        {
            _randomState = _randomState * 1664525u + 1013904223u;
            return _randomState;
        }

        /// <summary>
        /// Wraps the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The value</returns>
        private static float Wrap(float value, float min, float max)
        {
            float span = max - min;
            while (value < min)
            {
                value += span;
            }

            while (value >= max)
            {
                value -= span;
            }

            return value;
        }
    }
}
