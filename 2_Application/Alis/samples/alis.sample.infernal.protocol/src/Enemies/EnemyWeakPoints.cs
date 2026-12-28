// --------------------------------------------------------------------------
//  File: EnemyWeakPoints.cs
//  Alis: INFERNAL PROTOCOL - localized weak point detection and descriptions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.InfernalProtocol
{
    public enum WeakPointKind { None, Head, Back, Weapon, Eye, Core }

    public static class EnemyWeakPoints
    {
        public static WeakPointKind GetWeakPointKind(Enemy enemy)
        {
            if (enemy == null) return WeakPointKind.None;
            if (enemy.IsBoss) return WeakPointKind.Core;
            switch (enemy.Kind)
            {
                case EnemyKind.ArmoredBrute: return WeakPointKind.Back;
                case EnemyKind.Arachnoid: return WeakPointKind.Weapon;
                case EnemyKind.Cacodemon: return WeakPointKind.Eye;
                case EnemyKind.DreadLord: return WeakPointKind.Head;
                default: return WeakPointKind.Head;
            }
        }

        /// <summary>Checks whether a hitscan aim line meets the enemy weak point.</summary>
        public static bool IsWeakPointHit(Enemy enemy, Vec2 shotOrigin, float aimHeight, Vec2 shotDirection)
        {
            if (enemy == null || !enemy.IsAlive) return false;
            WeakPointKind kind = GetWeakPointKind(enemy);
            Vec2 toShooter = (shotOrigin - enemy.Position).Normalized;
            Vec2 facing = Vec2.FromAngle(enemy.Facing);
            float frontDot = Vec2.Dot(toShooter, facing);
            switch (kind)
            {
                case WeakPointKind.Back:
                    return frontDot < -0.15f;
                case WeakPointKind.Weapon:
                    return !enemy.WeaponDestroyed && aimHeight <= enemy.Z + enemy.Height * 0.72f && aimHeight >= enemy.Z + 0.08f;
                case WeakPointKind.Eye:
                    return aimHeight >= enemy.Z + enemy.Height * 0.42f;
                case WeakPointKind.Core:
                    return aimHeight >= enemy.Z + enemy.Height * 0.25f && aimHeight <= enemy.Z + enemy.Height * 0.85f;
                default:
                    return aimHeight >= enemy.Z + enemy.Height * enemy.Stats.WeakPointHeightRatio;
            }
        }

        public static string Label(Enemy enemy)
        {
            switch (GetWeakPointKind(enemy))
            {
                case WeakPointKind.Back: return "BACK ARMOR";
                case WeakPointKind.Weapon: return "ARMAMENT";
                case WeakPointKind.Eye: return "EYE";
                case WeakPointKind.Head: return "HEAD";
                case WeakPointKind.Core: return "CORE";
                default: return "BODY";
            }
        }
    }
}
