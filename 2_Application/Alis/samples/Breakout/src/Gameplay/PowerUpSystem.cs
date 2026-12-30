// --------------------------------------------------------------------------
//  File:PowerUpSystem.cs
//  Alis: BREAKOUT ULTIMATE ARCADE EDITION - power-up catalog, durations and colors
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Breakout
{
    /// <summary>
    /// The power up system class
    /// </summary>
    public static class PowerUpSystem
    {
        /// <summary>
        /// The bonus
        /// </summary>
        public static readonly PowerUpType[] AllTypes =
        {
            PowerUpType.Expand, PowerUpType.Shrink, PowerUpType.Multiball, PowerUpType.SlowBall, PowerUpType.FastBall,
            PowerUpType.Fireball, PowerUpType.Laser, PowerUpType.ExtraLife, PowerUpType.Magnet, PowerUpType.Shield, PowerUpType.Bonus
        };

        /// <summary>
        /// Ises the temporary using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The bool</returns>
        public static bool IsTemporary(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Multiball:
                case PowerUpType.ExtraLife:
                case PowerUpType.Bonus:
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>
        /// Bases the duration using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The float</returns>
        public static float BaseDuration(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Expand: return 14f;
                case PowerUpType.Shrink: return 10f;
                case PowerUpType.SlowBall: return 10f;
                case PowerUpType.FastBall: return 10f;
                case PowerUpType.Fireball: return 9f;
                case PowerUpType.Laser: return 12f;
                case PowerUpType.Magnet: return 10f;
                case PowerUpType.Shield: return 8f;
                default: return 0f;
            }
        }

        /// <summary>
        /// Maxes the duration using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The float</returns>
        public static float MaxDuration(PowerUpType type) => BaseDuration(type) * 2f;

        /// <summary>
        /// Names the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
        public static string Name(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Expand: return "EXPAND";
                case PowerUpType.Shrink: return "SHRINK";
                case PowerUpType.Multiball: return "MULTIBALL";
                case PowerUpType.SlowBall: return "SLOW BALL";
                case PowerUpType.FastBall: return "FAST BALL";
                case PowerUpType.Fireball: return "FIREBALL";
                case PowerUpType.Laser: return "LASER";
                case PowerUpType.ExtraLife: return "EXTRA LIFE";
                case PowerUpType.Magnet: return "MAGNET";
                case PowerUpType.Shield: return "SHIELD";
                default: return "BONUS";
            }
        }

        /// <summary>
        /// Shorts the name using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
        public static string ShortName(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Expand: return "EXP";
                case PowerUpType.Shrink: return "SHR";
                case PowerUpType.Multiball: return "MUL";
                case PowerUpType.SlowBall: return "SLO";
                case PowerUpType.FastBall: return "FAS";
                case PowerUpType.Fireball: return "FIR";
                case PowerUpType.Laser: return "LAS";
                case PowerUpType.ExtraLife: return "1UP";
                case PowerUpType.Magnet: return "MAG";
                case PowerUpType.Shield: return "SHD";
                default: return "BON";
            }
        }

        /// <summary>
        /// Icons the key using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
        public static string IconKey(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Expand: return "powerup_expand";
                case PowerUpType.Shrink: return "powerup_shrink";
                case PowerUpType.Multiball: return "powerup_multiball";
                case PowerUpType.SlowBall: return "powerup_slow";
                case PowerUpType.FastBall: return "powerup_fast";
                case PowerUpType.Fireball: return "powerup_fireball";
                case PowerUpType.Laser: return "powerup_laser";
                case PowerUpType.ExtraLife: return "powerup_life";
                case PowerUpType.Magnet: return "powerup_magnet";
                case PowerUpType.Shield: return "powerup_shield";
                default: return "powerup_bonus";
            }
        }

        /// <summary>
        /// Colors the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The color rgba</returns>
        public static ColorRgba Color(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Expand: return new ColorRgba(84, 226, 255);
                case PowerUpType.Shrink: return new ColorRgba(255, 128, 96);
                case PowerUpType.Multiball: return new ColorRgba(255, 212, 82);
                case PowerUpType.SlowBall: return new ColorRgba(110, 156, 255);
                case PowerUpType.FastBall: return new ColorRgba(255, 86, 168);
                case PowerUpType.Fireball: return new ColorRgba(255, 106, 52);
                case PowerUpType.Laser: return new ColorRgba(255, 64, 96);
                case PowerUpType.ExtraLife: return new ColorRgba(112, 240, 156);
                case PowerUpType.Magnet: return new ColorRgba(196, 124, 255);
                case PowerUpType.Shield: return new ColorRgba(78, 214, 255);
                default: return new ColorRgba(255, 220, 112);
            }
        }

        /// <summary>
        /// Descriptions the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
        public static string Description(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Expand: return "Grows the paddle for a limited time.";
                case PowerUpType.Shrink: return "Shrinks the paddle temporarily.";
                case PowerUpType.Multiball: return "Splits active balls into extra balls.";
                case PowerUpType.SlowBall: return "Reduces ball speed temporarily.";
                case PowerUpType.FastBall: return "Increases ball speed for bigger risk and reward.";
                case PowerUpType.Fireball: return "Balls pierce destructible bricks without bouncing.";
                case PowerUpType.Laser: return "Press F or Up to fire laser shots from the paddle.";
                case PowerUpType.ExtraLife: return "Restores one life.";
                case PowerUpType.Magnet: return "Balls stick to the paddle until launched again.";
                case PowerUpType.Shield: return "Bottom shield bounces falling balls for a short time.";
                default: return "Awards an instant score bonus.";
            }
        }
    }
}
