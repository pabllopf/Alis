// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:PongGame.cs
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
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Pong
{
    /// <summary>
    ///     Identifies which screen the Pong sample is showing.
    /// </summary>
    public enum PongScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Active match.</summary>
        Playing,

        /// <summary>Paused match.</summary>
        Paused,

        /// <summary>Finished match.</summary>
        GameOver
    }

    /// <summary>
    ///     Pure deterministic Pong simulation including paddle movement, ball physics,
    ///     scoring and win detection. Rendering and input collection live in the director.
    /// </summary>
    /// <summary>Gameplay events emitted for audio and particle feedback.</summary>
    public enum PongEvent
    {
        /// <summary>No event.</summary>
        None,
        /// <summary>A paddle deflected the ball.</summary>
        PaddleHit,
        /// <summary>The ball bounced off a wall.</summary>
        WallBounce,
        /// <summary>A point was scored.</summary>
        Score,
        /// <summary>A player won the match.</summary>
        Win
    }

    /// <summary>
    /// The pong game class
    /// </summary>
    public sealed class PongGame
    {
        /// <summary>Logical playfield width.</summary>
        public const float FieldLeft = 60f;

        /// <summary>Logical playfield right edge.</summary>
        public const float FieldRight = 1220f;

        /// <summary>Logical playfield top edge.</summary>
        public const float FieldTop = 80f;

        /// <summary>Logical playfield bottom edge.</summary>
        public const float FieldBottom = 640f;

        /// <summary>Paddle width.</summary>
        public const float PaddleWidth = 18f;

        /// <summary>Paddle height.</summary>
        public const float PaddleHeight = 110f;

        /// <summary>Ball diameter.</summary>
        public const float BallSize = 18f;

        /// <summary>Score required to win a match.</summary>
        public const int WinningScore = 5;

        /// <summary>Paddle movement speed in logical pixels per second.</summary>
        public const float PaddleSpeed = 520f;

        /// <summary>Initial ball speed in logical pixels per second.</summary>
        public const float InitialBallSpeed = 430f;

        /// <summary>Maximum ball speed in logical pixels per second.</summary>
        public const float MaxBallSpeed = 900f;

        /// <summary>
        /// The ball vx
        /// </summary>
        private float _ballVx;
        /// <summary>
        /// The ball vy
        /// </summary>
        private float _ballVy;
        /// <summary>
        /// The initial ball speed
        /// </summary>
        private float _ballSpeed = InitialBallSpeed;
        /// <summary>
        /// The serve side
        /// </summary>
        private int _serveSide;

        /// <summary>Initializes a new Pong match in the main menu.</summary>
        public PongGame()
        {
            MainMenu = new UiMenu(new[] { "1 Player", "2 Players", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Play Again", "Main Menu" });
            Screen = PongScreen.Menu;
            ResetBall(true);
        }

        /// <summary>Gets the current screen.</summary>
        public PongScreen Screen { get; private set; }

        /// <summary>Gets the main menu model.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu model.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu model.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets whether two human players are active.</summary>
        public bool TwoPlayers { get; private set; }

        /// <summary>Gets the left player score.</summary>
        public int LeftScore { get; private set; }

        /// <summary>Gets the right player score.</summary>
        public int RightScore { get; private set; }

        /// <summary>Gets the winner label once the match ends.</summary>
        public string WinnerText { get; private set; } = string.Empty;

        /// <summary>Gets the left paddle center Y coordinate.</summary>
        public float LeftPaddleY { get; private set; } = 360f;

        /// <summary>Gets the right paddle center Y coordinate.</summary>
        public float RightPaddleY { get; private set; } = 360f;

        /// <summary>Gets the ball X coordinate.</summary>
        public float BallX { get; private set; }

        /// <summary>Gets the ball Y coordinate.</summary>
        public float BallY { get; private set; }

        /// <summary>Gets the ball horizontal velocity.</summary>
        public float BallVx => _ballVx;

        /// <summary>Gets the ball vertical velocity.</summary>
        public float BallVy => _ballVy;

        /// <summary>Gets the current ball speed magnitude.</summary>
        public float BallSpeed => _ballSpeed;

        /// <summary>Gets the most recent gameplay event.</summary>
        public PongEvent LastEvent { get; private set; }

        /// <summary>Gets the world X coordinate of the last event.</summary>
        public float LastEventX { get; private set; }

        /// <summary>Gets the world Y coordinate of the last event.</summary>
        public float LastEventY { get; private set; }

        /// <summary>Starts a fresh match.</summary>
        /// <param name="twoPlayers">True for two human players; false for CPU opponent.</param>
        public void StartMatch(bool twoPlayers)
        {
            TwoPlayers = twoPlayers;
            LeftScore = 0;
            RightScore = 0;
            WinnerText = string.Empty;
            LastEvent = PongEvent.None;
            LastEventX = BallX;
            LastEventY = BallY;
            LeftPaddleY = (FieldTop + FieldBottom) * 0.5f;
            RightPaddleY = (FieldTop + FieldBottom) * 0.5f;
            _ballSpeed = InitialBallSpeed;
            _serveSide = 0;
            ResetBall(true);
            Screen = PongScreen.Playing;
        }

        /// <summary>Moves back to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = PongScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses an active match.</summary>
        public void Pause()
        {
            if (Screen == PongScreen.Playing)
            {
                Screen = PongScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused match.</summary>
        public void Resume()
        {
            if (Screen == PongScreen.Paused)
            {
                Screen = PongScreen.Playing;
            }
        }

        /// <summary>Toggles between playing and paused screens.</summary>
        public void TogglePause()
        {
            if (Screen == PongScreen.Playing)
            {
                Pause();
            }
            else if (Screen == PongScreen.Paused)
            {
                Resume();
            }
        }

        /// <summary>Updates an active match by one time step.</summary>
        /// <param name="deltaTime">Elapsed seconds.</param>
        /// <param name="leftUp">True while left-player up input is held.</param>
        /// <param name="leftDown">True while left-player down input is held.</param>
        /// <param name="rightUp">True while right-player up input is held.</param>
        /// <param name="rightDown">True while right-player down input is held.</param>
        public void Update(float deltaTime, bool leftUp, bool leftDown, bool rightUp, bool rightDown)
        {
            if (Screen != PongScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            LastEvent = PongEvent.None;
            float leftDelta = (leftDown ? 1f : 0f) - (leftUp ? 1f : 0f);
            LeftPaddleY = ClampPaddle(LeftPaddleY + leftDelta * PaddleSpeed * deltaTime);

            if (TwoPlayers)
            {
                float rightDelta = (rightDown ? 1f : 0f) - (rightUp ? 1f : 0f);
                RightPaddleY = ClampPaddle(RightPaddleY + rightDelta * PaddleSpeed * deltaTime);
            }
            else
            {
                float target = BallY;
                float diff = target - RightPaddleY;
                float maxStep = PaddleSpeed * 0.82f * deltaTime;
                if (diff > maxStep)
                {
                    RightPaddleY += maxStep;
                }
                else if (diff < -maxStep)
                {
                    RightPaddleY -= maxStep;
                }
                else
                {
                    RightPaddleY += diff;
                }

                RightPaddleY = ClampPaddle(RightPaddleY);
            }

            BallX += _ballVx * deltaTime;
            BallY += _ballVy * deltaTime;

            if (BallY - BallSize * 0.5f <= FieldTop)
            {
                BallY = FieldTop + BallSize * 0.5f;
                _ballVy = Math.Abs(_ballVy);
                LastEvent = PongEvent.WallBounce;
                LastEventX = BallX;
                LastEventY = FieldTop;
            }
            else if (BallY + BallSize * 0.5f >= FieldBottom)
            {
                BallY = FieldBottom - BallSize * 0.5f;
                _ballVy = -Math.Abs(_ballVy);
                LastEvent = PongEvent.WallBounce;
                LastEventX = BallX;
                LastEventY = FieldBottom;
            }

            float leftPaddleX = FieldLeft + 30f;
            float rightPaddleX = FieldRight - 30f;
            if (_ballVx < 0f && BallX - BallSize * 0.5f <= leftPaddleX + PaddleWidth * 0.5f &&
                BallX + BallSize * 0.5f >= leftPaddleX - PaddleWidth * 0.5f &&
                Math.Abs(BallY - LeftPaddleY) <= PaddleHeight * 0.5f + BallSize * 0.5f)
            {
                BallX = leftPaddleX + PaddleWidth * 0.5f + BallSize * 0.5f;
                BounceFromPaddle(LeftPaddleY, 1f);
                LastEvent = PongEvent.PaddleHit;
                LastEventX = BallX;
                LastEventY = BallY;
            }
            else if (_ballVx > 0f && BallX + BallSize * 0.5f >= rightPaddleX - PaddleWidth * 0.5f &&
                     BallX - BallSize * 0.5f <= rightPaddleX + PaddleWidth * 0.5f &&
                     Math.Abs(BallY - RightPaddleY) <= PaddleHeight * 0.5f + BallSize * 0.5f)
            {
                BallX = rightPaddleX - PaddleWidth * 0.5f - BallSize * 0.5f;
                BounceFromPaddle(RightPaddleY, -1f);
                LastEvent = PongEvent.PaddleHit;
                LastEventX = BallX;
                LastEventY = BallY;
            }

            if (BallX < FieldLeft - 50f)
            {
                RightScore++;
                LastEventX = FieldLeft;
                LastEventY = BallY;
                HandlePoint(false);
            }
            else if (BallX > FieldRight + 50f)
            {
                LeftScore++;
                LastEventX = FieldRight;
                LastEventY = BallY;
                HandlePoint(true);
            }
        }

        /// <summary>
        /// Handles the point using the specified left scored
        /// </summary>
        /// <param name="leftScored">The left scored</param>
        private void HandlePoint(bool leftScored)
        {
            if (LeftScore >= WinningScore || RightScore >= WinningScore)
            {
                WinnerText = LeftScore >= WinningScore
                    ? (TwoPlayers ? "Player 1 wins!" : "Player wins!")
                    : (TwoPlayers ? "Player 2 wins!" : "CPU wins!");
                Screen = PongScreen.GameOver;
                GameOverMenu.Select(0);
                LastEvent = PongEvent.Win;
                return;
            }

            LastEvent = PongEvent.Score;
            _ballSpeed = Math.Min(MaxBallSpeed, _ballSpeed + 28f);
            ResetBall(leftScored);
        }

        /// <summary>
        /// Bounces the from paddle using the specified paddle y
        /// </summary>
        /// <param name="paddleY">The paddle</param>
        /// <param name="directionX">The direction</param>
        private void BounceFromPaddle(float paddleY, float directionX)
        {
            float offset = (BallY - paddleY) / (PaddleHeight * 0.5f);
            if (offset > 1f)
            {
                offset = 1f;
            }
            else if (offset < -1f)
            {
                offset = -1f;
            }

            _ballSpeed = Math.Min(MaxBallSpeed, _ballSpeed + 22f);
            _ballVx = directionX * _ballSpeed;
            _ballVy = offset * _ballSpeed * 0.78f;
        }

        /// <summary>Sets the ball state for deterministic tests.</summary>
        /// <param name="x">Ball X.</param>
        /// <param name="y">Ball Y.</param>
        /// <param name="vx">Ball horizontal velocity.</param>
        /// <param name="vy">Ball vertical velocity.</param>
        internal void SetBallForTest(float x, float y, float vx, float vy)
        {
            BallX = x;
            BallY = y;
            _ballVx = vx;
            _ballVy = vy;
        }

        /// <summary>
        /// Resets the ball using the specified left serves
        /// </summary>
        /// <param name="leftServes">The left serves</param>
        private void ResetBall(bool leftServes)
        {
            BallX = (FieldLeft + FieldRight) * 0.5f;
            BallY = (FieldTop + FieldBottom) * 0.5f;
            float direction = leftServes ? -1f : 1f;
            float vertical = (_serveSide % 2 == 0) ? 0.62f : -0.62f;
            _serveSide++;
            _ballVx = direction * _ballSpeed;
            _ballVy = vertical * _ballSpeed;
        }

        /// <summary>
        /// Clamps the paddle using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        private static float ClampPaddle(float value)
        {
            float min = FieldTop + PaddleHeight * 0.5f;
            float max = FieldBottom - PaddleHeight * 0.5f;
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }
    }
}
