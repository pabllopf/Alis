// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AsteroidGame.cs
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

namespace Alis.Sample.Asteroid
{
    /// <summary>
    ///     Identifies which screen the Asteroids sample is showing.
    /// </summary>
    public enum AsteroidScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Active run.</summary>
        Playing,

        /// <summary>Paused run.</summary>
        Paused,

        /// <summary>Finished run.</summary>
        GameOver
    }

    /// <summary>
    ///     Identifies a gameplay event emitted for presentation and audio feedback.
    /// </summary>
    public enum AsteroidEvent
    {
        /// <summary>No event.</summary>
        None,

        /// <summary>The ship fired.</summary>
        Fire,

        /// <summary>An asteroid was hit or destroyed.</summary>
        Hit,

        /// <summary>The ship was damaged.</summary>
        Damage,

        /// <summary>A new wave started.</summary>
        Wave
    }

    /// <summary>
    ///     One asteroid in the Asteroids simulation.
    /// </summary>
    public sealed class AsteroidEntity
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets horizontal velocity.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets vertical velocity.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets diameter in logical pixels.</summary>
        public float Size { get; set; }

        /// <summary>Gets or sets rotation in degrees.</summary>
        public float Rotation { get; set; }

        /// <summary>Gets or sets angular velocity in degrees per second.</summary>
        public float RotationSpeed { get; set; }

        /// <summary>Gets or sets the size tier (2 large, 1 medium, 0 small).</summary>
        public int Tier { get; set; }

        /// <summary>Gets or sets the visual variant index 0..3.</summary>
        public int Variant { get; set; }
    }

    /// <summary>
    ///     One player bullet in the Asteroids simulation.
    /// </summary>
    public sealed class AsteroidBullet
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets horizontal velocity.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets vertical velocity.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets remaining lifetime in seconds.</summary>
        public float Life { get; set; }
    }

    /// <summary>
    ///     Deterministic Asteroids simulation with ship rotation/thrust, wrapping space,
    ///     bullets, splitting asteroids, lives, waves and menu states.
    /// </summary>
    public sealed class AsteroidGame
    {
        /// <summary>Logical design width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical design height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Ship radius in logical pixels.</summary>
        public const float ShipRadius = 22f;

        /// <summary>Ship rotation speed in degrees per second.</summary>
        public const float ShipTurnSpeed = 185f;

        /// <summary>Ship thrust acceleration in logical pixels per second squared.</summary>
        public const float ShipThrust = 520f;

        /// <summary>Ship maximum speed.</summary>
        public const float ShipMaxSpeed = 540f;

        /// <summary>Bullet speed in logical pixels per second.</summary>
        public const float BulletSpeed = 760f;

        /// <summary>Initial lives.</summary>
        public const int InitialLives = 3;

        /// <summary>
        /// The asteroid entity
        /// </summary>
        private readonly List<AsteroidEntity> _asteroids = new List<AsteroidEntity>();
        /// <summary>
        /// The asteroid bullet
        /// </summary>
        private readonly List<AsteroidBullet> _bullets = new List<AsteroidBullet>();
        /// <summary>
        /// The fire cooldown
        /// </summary>
        private float _fireCooldown;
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
        private uint _randomState = 0xA57E201D;
        /// <summary>
        /// The wave
        /// </summary>
        private int _wave;

        /// <summary>Initializes the game in the main menu.</summary>
        public AsteroidGame()
        {
            MainMenu = new UiMenu(new[] { "Play", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Play Again", "Main Menu" });
            Screen = AsteroidScreen.Menu;
            ShipX = DesignWidth * 0.5f;
            ShipY = DesignHeight * 0.5f;
        }

        /// <summary>Gets the current screen.</summary>
        public AsteroidScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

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

        /// <summary>Gets remaining lives.</summary>
        public int Lives { get; private set; } = InitialLives;

        /// <summary>Gets current score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets best score this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets current wave number.</summary>
        public int Wave => _wave;

        /// <summary>Gets elapsed seconds.</summary>
        public float Elapsed => _elapsed;

        /// <summary>Gets remaining invulnerability seconds.</summary>
        public float InvulnerableSeconds => _invulnerable;

        /// <summary>Gets active asteroids.</summary>
        public IReadOnlyList<AsteroidEntity> Asteroids => _asteroids;

        /// <summary>Gets active bullets.</summary>
        public IReadOnlyList<AsteroidBullet> Bullets => _bullets;

        /// <summary>Gets the most recent gameplay event.</summary>
        public AsteroidEvent LastEvent { get; private set; }

        /// <summary>Gets the world X coordinate associated with the last event.</summary>
        public float LastEventX { get; private set; }

        /// <summary>Gets the world Y coordinate associated with the last event.</summary>
        public float LastEventY { get; private set; }

        /// <summary>Gets the visual size associated with the last event.</summary>
        public float LastEventSize { get; private set; }

        /// <summary>Starts a fresh run.</summary>
        public void StartGame()
        {
            _asteroids.Clear();
            _bullets.Clear();
            _wave = 0;
            _fireCooldown = 0f;
            _invulnerable = 1.5f;
            _elapsed = 0f;
            Lives = InitialLives;
            Score = 0;
            ShipX = DesignWidth * 0.5f;
            ShipY = DesignHeight * 0.5f;
            ShipVx = 0f;
            ShipVy = 0f;
            ShipRotation = -90f;
            LastEvent = AsteroidEvent.None;
            Screen = AsteroidScreen.Playing;
            StartNextWave();
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = AsteroidScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses the active run.</summary>
        public void Pause()
        {
            if (Screen == AsteroidScreen.Playing)
            {
                Screen = AsteroidScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused run.</summary>
        public void Resume()
        {
            if (Screen == AsteroidScreen.Paused)
            {
                Screen = AsteroidScreen.Playing;
            }
        }

        /// <summary>Attempts to fire a bullet.</summary>
        /// <returns>True when a bullet was spawned.</returns>
        public bool Fire()
        {
            if (Screen != AsteroidScreen.Playing || _fireCooldown > 0f)
            {
                return false;
            }

            float radians = ShipRotation * (float) Math.PI / 180f;
            float dirX = (float) Math.Cos(radians);
            float dirY = (float) Math.Sin(radians);
            float spawnX = ShipX + dirX * 34f;
            float spawnY = ShipY + dirY * 34f;
            _bullets.Add(new AsteroidBullet
            {
                X = spawnX,
                Y = spawnY,
                Vx = dirX * BulletSpeed + ShipVx * 0.5f,
                Vy = dirY * BulletSpeed + ShipVy * 0.5f,
                Life = 1.35f
            });
            _fireCooldown = 0.22f;
            LastEventX = spawnX;
            LastEventY = spawnY;
            LastEventSize = 28f;
            LastEvent = AsteroidEvent.Fire;
            return true;
        }

        /// <summary>Advances the simulation.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="turnLeft">True to rotate counter-clockwise.</param>
        /// <param name="turnRight">True to rotate clockwise.</param>
        /// <param name="thrust">True to apply forward thrust.</param>
        public void Update(float deltaTime, bool turnLeft, bool turnRight, bool thrust)
        {
            if (Screen != AsteroidScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            _elapsed += deltaTime;
            LastEvent = AsteroidEvent.None;
            if (_fireCooldown > 0f)
            {
                _fireCooldown -= deltaTime;
            }

            if (_invulnerable > 0f)
            {
                _invulnerable -= deltaTime;
            }

            float turn = (turnRight ? 1f : 0f) - (turnLeft ? 1f : 0f);
            ShipRotation = Wrap(ShipRotation + turn * ShipTurnSpeed * deltaTime, 0f, 360f);
            if (thrust)
            {
                float radians = ShipRotation * (float) Math.PI / 180f;
                ShipVx += (float) Math.Cos(radians) * ShipThrust * deltaTime;
                ShipVy += (float) Math.Sin(radians) * ShipThrust * deltaTime;
            }

            float drag = Math.Max(0f, 1f - 0.42f * deltaTime);
            ShipVx *= drag;
            ShipVy *= drag;
            float speed = (float) Math.Sqrt(ShipVx * ShipVx + ShipVy * ShipVy);
            if (speed > ShipMaxSpeed)
            {
                float scale = ShipMaxSpeed / speed;
                ShipVx *= scale;
                ShipVy *= scale;
            }

            ShipX = Wrap(ShipX + ShipVx * deltaTime, 0f, DesignWidth);
            ShipY = Wrap(ShipY + ShipVy * deltaTime, 0f, DesignHeight);

            for (int i = _bullets.Count - 1; i >= 0; i--)
            {
                AsteroidBullet bullet = _bullets[i];
                bullet.X = Wrap(bullet.X + bullet.Vx * deltaTime, 0f, DesignWidth);
                bullet.Y = Wrap(bullet.Y + bullet.Vy * deltaTime, 0f, DesignHeight);
                bullet.Life -= deltaTime;
                if (bullet.Life <= 0f)
                {
                    _bullets.RemoveAt(i);
                }
            }

            for (int i = _asteroids.Count - 1; i >= 0; i--)
            {
                AsteroidEntity asteroid = _asteroids[i];
                asteroid.X = Wrap(asteroid.X + asteroid.Vx * deltaTime, 0f, DesignWidth);
                asteroid.Y = Wrap(asteroid.Y + asteroid.Vy * deltaTime, 0f, DesignHeight);
                asteroid.Rotation = Wrap(asteroid.Rotation + asteroid.RotationSpeed * deltaTime, 0f, 360f);
            }

            ResolveBulletHits();
            if (Screen == AsteroidScreen.Playing)
            {
                ResolveShipCollisions();
            }

            if (Screen == AsteroidScreen.Playing && _asteroids.Count == 0)
            {
                StartNextWave();
            }
        }

        /// <summary>Adds a deterministic asteroid for tests or scripted waves.</summary>
        /// <param name="x">Center X.</param>
        /// <param name="y">Center Y.</param>
        /// <param name="vx">Velocity X.</param>
        /// <param name="vy">Velocity Y.</param>
        /// <param name="tier">Tier (2 large, 1 medium, 0 small).</param>
        internal void AddAsteroid(float x, float y, float vx, float vy, int tier)
        {
            _asteroids.Add(new AsteroidEntity
            {
                X = x,
                Y = y,
                Vx = vx,
                Vy = vy,
                Tier = tier,
                Size = tier == 2 ? 92f : tier == 1 ? 62f : 38f,
                Rotation = NextRandom() % 360,
                RotationSpeed = -60f + NextRandom() % 120,
                Variant = (int) (NextRandom() % 4)
            });
        }

        /// <summary>Sets the ship state for deterministic tests.</summary>
        /// <param name="x">Ship X.</param>
        /// <param name="y">Ship Y.</param>
        /// <param name="rotation">Ship rotation.</param>
        internal void SetShipForTest(float x, float y, float rotation)
        {
            ShipX = x;
            ShipY = y;
            ShipRotation = rotation;
            ShipVx = 0f;
            ShipVy = 0f;
            _invulnerable = 0f;
        }

        /// <summary>Removes all asteroids and bullets for deterministic tests.</summary>
        internal void ClearFieldForTest()
        {
            _asteroids.Clear();
            _bullets.Clear();
        }

        /// <summary>
        /// Resolves the bullet hits
        /// </summary>
        private void ResolveBulletHits()
        {
            for (int b = _bullets.Count - 1; b >= 0; b--)
            {
                AsteroidBullet bullet = _bullets[b];
                for (int a = _asteroids.Count - 1; a >= 0; a--)
                {
                    AsteroidEntity asteroid = _asteroids[a];
                    float radius = asteroid.Size * 0.44f;
                    float dx = bullet.X - asteroid.X;
                    float dy = bullet.Y - asteroid.Y;
                    if (dx * dx + dy * dy > radius * radius)
                    {
                        continue;
                    }

                    _bullets.RemoveAt(b);
                    _asteroids.RemoveAt(a);
                    LastEventX = asteroid.X;
                    LastEventY = asteroid.Y;
                    LastEventSize = asteroid.Size;
                    int points = asteroid.Tier == 2 ? 20 : asteroid.Tier == 1 ? 30 : 50;
                    Score += points;
                    if (Score > BestScore)
                    {
                        BestScore = Score;
                    }

                    if (asteroid.Tier > 0)
                    {
                        for (int split = 0; split < 2; split++)
                        {
                            float angle = (float) (NextRandom() % 360) * (float) Math.PI / 180f;
                            float childSpeed = 80f + NextRandom() % 90;
                            AddAsteroid(asteroid.X, asteroid.Y,
                                (float) Math.Cos(angle) * childSpeed,
                                (float) Math.Sin(angle) * childSpeed,
                                asteroid.Tier - 1);
                        }
                    }

                    LastEvent = AsteroidEvent.Hit;
                    break;
                }
            }
        }

        /// <summary>
        /// Resolves the ship collisions
        /// </summary>
        private void ResolveShipCollisions()
        {
            for (int a = _asteroids.Count - 1; a >= 0; a--)
            {
                AsteroidEntity asteroid = _asteroids[a];
                float dx = asteroid.X - ShipX;
                float dy = asteroid.Y - ShipY;
                float reach = ShipRadius * 0.8f + asteroid.Size * 0.42f;
                if (dx * dx + dy * dy > reach * reach)
                {
                    continue;
                }

                if (_invulnerable > 0f)
                {
                    continue;
                }

                Lives--;
                _invulnerable = 2.2f;
                LastEventX = ShipX;
                LastEventY = ShipY;
                LastEventSize = ShipRadius * 2.6f;
                ShipX = DesignWidth * 0.5f;
                ShipY = DesignHeight * 0.5f;
                ShipVx = 0f;
                ShipVy = 0f;
                ShipRotation = -90f;
                LastEvent = AsteroidEvent.Damage;
                if (Lives <= 0)
                {
                    Lives = 0;
                    Screen = AsteroidScreen.GameOver;
                    GameOverMenu.Select(0);
                }

                return;
            }
        }

        /// <summary>
        /// Starts the next wave
        /// </summary>
        private void StartNextWave()
        {
            _wave++;
            int count = 3 + Math.Min(5, _wave);
            for (int i = 0; i < count; i++)
            {
                float x;
                float y;
                int edge = (int) (NextRandom() % 4);
                if (edge == 0)
                {
                    x = 0f;
                    y = NextRandom() % (int) DesignHeight;
                }
                else if (edge == 1)
                {
                    x = DesignWidth;
                    y = NextRandom() % (int) DesignHeight;
                }
                else if (edge == 2)
                {
                    x = NextRandom() % (int) DesignWidth;
                    y = 0f;
                }
                else
                {
                    x = NextRandom() % (int) DesignWidth;
                    y = DesignHeight;
                }

                float speed = 70f + _wave * 9f + NextRandom() % 50;
                float angle = (float) (NextRandom() % 360) * (float) Math.PI / 180f;
                AddAsteroid(x, y, (float) Math.Cos(angle) * speed, (float) Math.Sin(angle) * speed,
                    (_wave + i) % 3 == 0 ? 1 : 2);
            }

            LastEventX = DesignWidth * 0.5f;
            LastEventY = DesignHeight * 0.5f;
            LastEventSize = 0f;
            LastEvent = AsteroidEvent.Wave;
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
