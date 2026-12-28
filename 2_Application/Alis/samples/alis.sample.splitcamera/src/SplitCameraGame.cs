// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SplitCameraGame.cs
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

namespace Alis.Sample.SplitCamera
{
    /// <summary>
    ///     Identifies which screen the Split Camera sample is showing.
    /// </summary>
    public enum SplitCameraScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Active duel.</summary>
        Playing,

        /// <summary>Paused duel.</summary>
        Paused,

        /// <summary>Finished duel.</summary>
        GameOver
    }

    /// <summary>
    ///     One player in the split-screen duel.
    /// </summary>
    public sealed class SplitPlayer
    {
        /// <summary>Gets or sets center X in world coordinates.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y in world coordinates.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets velocity X.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets velocity Y.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets collected stars.</summary>
        public int Score { get; set; }

        /// <summary>Gets or sets dash cooldown remaining.</summary>
        public float DashCooldown { get; set; }

        /// <summary>Gets or sets dash boost remaining.</summary>
        public float DashTime { get; set; }

        /// <summary>Gets the player camera left X.</summary>
        public float CameraX { get; set; }

        /// <summary>Gets the player camera top Y.</summary>
        public float CameraY { get; set; }
    }

    /// <summary>
    ///     One collectible star in the shared duel arena.
    /// </summary>
    public sealed class SplitStar
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }
    }

    /// <summary>
    ///     Deterministic local split-screen duel: two players move and dash through a shared
    ///     world, collect stars, and race to the target score with independent cameras.
    /// </summary>
    public sealed class SplitCameraGame
    {
        /// <summary>Logical viewport width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical viewport height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>World width.</summary>
        public const float WorldWidth = 1800f;

        /// <summary>World height.</summary>
        public const float WorldHeight = 1000f;

        /// <summary>Player collision radius.</summary>
        public const float PlayerRadius = 24f;

        /// <summary>Movement speed.</summary>
        public const float MoveSpeed = 310f;

        /// <summary>Dash speed multiplier.</summary>
        public const float DashMultiplier = 2.25f;

        /// <summary>Dash duration in seconds.</summary>
        public const float DashDuration = 0.18f;

        /// <summary>Dash cooldown in seconds.</summary>
        public const float DashCooldown = 1.15f;

        /// <summary>Stars needed to win.</summary>
        public const int TargetScore = 5;

        /// <summary>
        /// The split star
        /// </summary>
        private readonly List<SplitStar> _stars = new List<SplitStar>();
        /// <summary>
        /// The random state
        /// </summary>
        private uint _randomState = 0x5F117C26u;

        /// <summary>Initializes the duel in the main menu.</summary>
        public SplitCameraGame()
        {
            MainMenu = new UiMenu(new[] { "Start Duel", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Rematch", "Main Menu" });
            Screen = SplitCameraScreen.Menu;
            PlayerOne = new SplitPlayer { X = 320f, Y = 500f, CameraX = 0f, CameraY = 140f };
            PlayerTwo = new SplitPlayer { X = 1480f, Y = 500f, CameraX = WorldWidth - 640f, CameraY = 140f };
        }

        /// <summary>Gets the current screen.</summary>
        public SplitCameraScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets player one state.</summary>
        public SplitPlayer PlayerOne { get; }

        /// <summary>Gets player two state.</summary>
        public SplitPlayer PlayerTwo { get; }

        /// <summary>Gets active stars.</summary>
        public IReadOnlyList<SplitStar> Stars => _stars;

        /// <summary>Gets the winner's display text when the duel ends.</summary>
        public string WinnerText { get; private set; } = string.Empty;

        /// <summary>Gets elapsed seconds in the current duel.</summary>
        public float Elapsed { get; private set; }

        /// <summary>Starts a fresh duel.</summary>
        public void StartGame()
        {
            PlayerOne.X = 320f;
            PlayerOne.Y = 500f;
            PlayerOne.Vx = 0f;
            PlayerOne.Vy = 0f;
            PlayerOne.Score = 0;
            PlayerOne.DashCooldown = 0f;
            PlayerOne.DashTime = 0f;
            PlayerTwo.X = 1480f;
            PlayerTwo.Y = 500f;
            PlayerTwo.Vx = 0f;
            PlayerTwo.Vy = 0f;
            PlayerTwo.Score = 0;
            PlayerTwo.DashCooldown = 0f;
            PlayerTwo.DashTime = 0f;
            Elapsed = 0f;
            WinnerText = string.Empty;
            _stars.Clear();
            for (int i = 0; i < 3; i++)
            {
                SpawnStar();
            }

            UpdateCameras();
            Screen = SplitCameraScreen.Playing;
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = SplitCameraScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses the active duel.</summary>
        public void Pause()
        {
            if (Screen == SplitCameraScreen.Playing)
            {
                Screen = SplitCameraScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused duel.</summary>
        public void Resume()
        {
            if (Screen == SplitCameraScreen.Paused)
            {
                Screen = SplitCameraScreen.Playing;
            }
        }

        /// <summary>Starts a dash for the specified player when off cooldown.</summary>
        /// <param name="playerIndex">Zero for player one, one for player two.</param>
        /// <returns>True when the dash started.</returns>
        public bool TryDash(int playerIndex)
        {
            if (Screen != SplitCameraScreen.Playing)
            {
                return false;
            }

            SplitPlayer player = playerIndex == 0 ? PlayerOne : PlayerTwo;
            if (player.DashCooldown > 0f)
            {
                return false;
            }

            player.DashTime = DashDuration;
            player.DashCooldown = DashCooldown;
            return true;
        }

        /// <summary>Advances the duel by one frame.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="p1X">Player one horizontal input.</param>
        /// <param name="p1Y">Player one vertical input.</param>
        /// <param name="p2X">Player two horizontal input.</param>
        /// <param name="p2Y">Player two vertical input.</param>
        public void Update(float deltaTime, float p1X, float p1Y, float p2X, float p2Y)
        {
            if (Screen != SplitCameraScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            Elapsed += deltaTime;
            UpdatePlayer(PlayerOne, p1X, p1Y, deltaTime);
            UpdatePlayer(PlayerTwo, p2X, p2Y, deltaTime);
            ResolveStarPickups();
            UpdateCameras();
        }

        /// <summary>Sets player positions for deterministic tests.</summary>
        internal void SetPlayerPositions(float x1, float y1, float x2, float y2)
        {
            PlayerOne.X = x1;
            PlayerOne.Y = y1;
            PlayerTwo.X = x2;
            PlayerTwo.Y = y2;
            UpdateCameras();
        }

        /// <summary>Removes all stars for deterministic tests.</summary>
        internal void ClearStarsForTest()
        {
            _stars.Clear();
        }

        /// <summary>Adds a star for deterministic tests.</summary>
        internal void AddStar(float x, float y)
        {
            _stars.Add(new SplitStar { X = x, Y = y });
        }

        /// <summary>
        /// Updates the player using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="inputX">The input</param>
        /// <param name="inputY">The input</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdatePlayer(SplitPlayer player, float inputX, float inputY, float deltaTime)
        {
            if (player.DashCooldown > 0f)
            {
                player.DashCooldown -= deltaTime;
            }

            if (player.DashTime > 0f)
            {
                player.DashTime -= deltaTime;
            }

            float length = (float) Math.Sqrt(inputX * inputX + inputY * inputY);
            if (length > 0.001f)
            {
                inputX /= length;
                inputY /= length;
            }
            else
            {
                inputX = 0f;
                inputY = 0f;
            }

            float speed = MoveSpeed * (player.DashTime > 0f ? DashMultiplier : 1f);
            player.Vx = inputX * speed;
            player.Vy = inputY * speed;
            player.X = Clamp(player.X + player.Vx * deltaTime, PlayerRadius, WorldWidth - PlayerRadius);
            player.Y = Clamp(player.Y + player.Vy * deltaTime, PlayerRadius, WorldHeight - PlayerRadius);
        }

        /// <summary>
        /// Resolves the star pickups
        /// </summary>
        private void ResolveStarPickups()
        {
            for (int i = _stars.Count - 1; i >= 0; i--)
            {
                SplitStar star = _stars[i];
                if (TryCollect(PlayerOne, star, "Player 1"))
                {
                    _stars.RemoveAt(i);
                    continue;
                }

                if (TryCollect(PlayerTwo, star, "Player 2"))
                {
                    _stars.RemoveAt(i);
                }
            }

            if (Screen == SplitCameraScreen.Playing)
            {
                while (_stars.Count < 3)
                {
                    SpawnStar();
                }
            }
        }

        /// <summary>
        /// Tries the collect using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="star">The star</param>
        /// <param name="playerName">The player name</param>
        /// <returns>The bool</returns>
        private bool TryCollect(SplitPlayer player, SplitStar star, string playerName)
        {
            float dx = star.X - player.X;
            float dy = star.Y - player.Y;
            if (dx * dx + dy * dy > 48f * 48f)
            {
                return false;
            }

            player.Score++;
            if (player.Score >= TargetScore)
            {
                WinnerText = playerName + " wins!";
                Screen = SplitCameraScreen.GameOver;
                GameOverMenu.Select(0);
            }

            return true;
        }

        /// <summary>
        /// Updates the cameras
        /// </summary>
        private void UpdateCameras()
        {
            PlayerOne.CameraX = Clamp(PlayerOne.X - 320f, 0f, WorldWidth - 640f);
            PlayerOne.CameraY = Clamp(PlayerOne.Y - 360f, 0f, WorldHeight - 720f);
            PlayerTwo.CameraX = Clamp(PlayerTwo.X - 320f, 0f, WorldWidth - 640f);
            PlayerTwo.CameraY = Clamp(PlayerTwo.Y - 360f, 0f, WorldHeight - 720f);
        }

        /// <summary>
        /// Spawns the star
        /// </summary>
        private void SpawnStar()
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                float x = 90f + (float) (NextRandom() % 10000) / 10000f * (WorldWidth - 180f);
                float y = 90f + (float) (NextRandom() % 10000) / 10000f * (WorldHeight - 180f);
                float distanceOne = Math.Abs(x - PlayerOne.X) + Math.Abs(y - PlayerOne.Y);
                float distanceTwo = Math.Abs(x - PlayerTwo.X) + Math.Abs(y - PlayerTwo.Y);
                if (distanceOne < 160f || distanceTwo < 160f)
                {
                    continue;
                }

                _stars.Add(new SplitStar { X = x, Y = y });
                return;
            }

            _stars.Add(new SplitStar { X = WorldWidth * 0.5f, Y = WorldHeight * 0.5f });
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
    }
}
