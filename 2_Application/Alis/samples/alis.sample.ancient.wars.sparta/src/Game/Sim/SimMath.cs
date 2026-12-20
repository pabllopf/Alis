using System;
using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>Geometry and numeric helpers shared by the simulation systems.</summary>
    public static class SimMath
    {
        /// <summary>Distance between two points.</summary>
        public static float Distance(Vector2 a, Vector2 b) => Vector2.Distance(a, b);

        /// <summary>Squared distance between two points.</summary>
        public static float DistanceSquared(Vector2 a, Vector2 b) => Vector2.DistanceSquared(a, b);

        /// <summary>Clamps a value to the [min, max] range.</summary>
        public static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;

        /// <summary>Clamps an integer to the [min, max] range.</summary>
        public static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;

        /// <summary>Moves a value towards a target by at most a delta.</summary>
        public static float MoveTowards(float current, float target, float delta)
        {
            if (MathF.Abs(target - current) <= delta) return target;
            return current + MathF.Sign(target - current) * delta;
        }

        /// <summary>Normalizes an angle to the [-PI, PI] range.</summary>
        public static float NormalizeAngle(float radians)
        {
            while (radians > MathF.PI) radians -= MathF.PI * 2f;
            while (radians < -MathF.PI) radians += MathF.PI * 2f;
            return radians;
        }

        /// <summary>Rotates the current angle towards the desired one by at most maxDelta radians.</summary>
        public static float RotateTowards(float current, float desired, float maxDelta)
        {
            float delta = NormalizeAngle(desired - current);
            if (MathF.Abs(delta) <= maxDelta) return desired;
            return NormalizeAngle(current + MathF.Sign(delta) * maxDelta);
        }

        /// <summary>Returns the damage multiplier of a damage type against an armour class.</summary>
        /// <param name="damageType">slash, pierce or blunt.</param>
        /// <param name="armorClass">light, medium or heavy.</param>
        public static float DamageTypeMultiplier(string damageType, string armorClass)
        {
            switch (damageType)
            {
                case "slash":
                    return armorClass == "light" ? 1.5f : armorClass == "medium" ? 1.0f : 0.75f;
                case "pierce":
                    return armorClass == "light" ? 0.75f : armorClass == "medium" ? 1.5f : 1.0f;
                case "blunt":
                    return armorClass == "light" ? 1.0f : armorClass == "medium" ? 0.75f : 1.5f;
                default:
                    return 1f;
            }
        }
    }
}