// --------------------------------------------------------------------------
//  File: GameTypes.cs
//  Alis: INFERNAL PROTOCOL - shared enums, vectors and lightweight data types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    public enum GameScreen { MainMenu, LevelSelect, Options, Controls, Playing, Paused, Results }
    public enum Difficulty { Easy, Normal, Hard, UltraNightmare }
    public enum WeaponId { CombatShotgun, HeavyAssaultRifle, PlasmaRifle, RocketLauncher, SuperShotgun, Ballista, Chaingun, AbyssalCannon }
    public enum WeaponAnimState { Idle, Firing, Recoil, Reloading, Equipping, Unequipping, AltFire, Special }
    public enum EnemyKind { HellWalker, Imp, ArmoredBrute, HellKnight, Cacodemon, Arachnoid, Summoner, DreadLord }
    public enum BossKind { None, AbyssalTitan, IronDevourer, VoidSovereign }
    public enum EnemyOrientation { Front, FrontLeft, FrontRight, SideLeft, SideRight, BackLeft, BackRight, Back }
    public enum EnemyAIState { Idle, Patrol, Chase, Approach, Attack, RangedAttack, Dodge, Staggered, Stunned, Damaged, Dying, Dead }
    public enum EnemyAnimState { Idle, Walk, Run, Attack, RangedAttack, MeleeAttack, Hit, Staggered, Stunned, Burning, Dying, Dead }
    public enum ProjectileKind { Plasma, Rocket, MicroMissile, Ballista, AbyssalCannon, Grenade, Fireball, EnemyFire, Flame }
    public enum ProjectileOwner { Player, Enemy }
    public enum DamageType { Bullet, Pellet, Plasma, Explosive, Ballista, Energy, Fire, Chainsaw, Melee, Glory }
    public enum PickupKind { Health, Armor, Ammo, Fuel }
    public enum WorldFeatureKind { JumpPad, GrapplePoint, SwingBar, Secret, ExitPortal, Prop, Platform }
    public enum PlayerAction { MoveForward, MoveBackward, StrafeLeft, StrafeRight, Fire, AltFire, Reload, Interact, Chainsaw, Flamethrower, PreviousWeapon, Sprint, Dash, Jump, Special, Pause }
    public enum WeaponMod { Mod0, Mod1 }
    public enum NotificationSeverity { Info, Positive, Warning, Danger }

    /// <summary>Mutable 2D vector used by simulation systems.</summary>
    public struct Vec2 : IEquatable<Vec2>
    {
        public float X;
        public float Y;
        public Vec2(float x, float y) { X = x; Y = y; }
        public static Vec2 Zero => new Vec2(0f, 0f);
        public static Vec2 UnitX => new Vec2(1f, 0f);
        public static Vec2 UnitY => new Vec2(0f, 1f);
        public float LengthSquared => X * X + Y * Y;
        public float Length => (float)Math.Sqrt(X * X + Y * Y);
        public Vec2 Normalized
        {
            get { float len = Length; return len > 0.00001f ? new Vec2(X / len, Y / len) : Zero; }
        }
        public static Vec2 FromAngle(float radians) => new Vec2((float)Math.Cos(radians), (float)Math.Sin(radians));
        public static float Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Y * b.Y;
        public static float Cross(Vec2 a, Vec2 b) => a.X * b.Y - a.Y * b.X;
        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;
        public static Vec2 Lerp(Vec2 a, Vec2 b, float t) => new Vec2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        public static Vec2 Rotate(Vec2 v, float radians)
        {
            float c = (float)Math.Cos(radians); float s = (float)Math.Sin(radians);
            return new Vec2(v.X * c - v.Y * s, v.X * s + v.Y * c);
        }
        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator -(Vec2 a) => new Vec2(-a.X, -a.Y);
        public static Vec2 operator *(Vec2 a, float s) => new Vec2(a.X * s, a.Y * s);
        public static Vec2 operator *(float s, Vec2 a) => new Vec2(a.X * s, a.Y * s);
        public static Vec2 operator /(Vec2 a, float s) => new Vec2(a.X / s, a.Y / s);
        public bool Equals(Vec2 other) => Math.Abs(X - other.X) < 0.0001f && Math.Abs(Y - other.Y) < 0.0001f;
        public override bool Equals(object obj) => obj is Vec2 other && Equals(other);
        public override int GetHashCode() => X.GetHashCode() * 397 ^ Y.GetHashCode();
        public override string ToString() => "(" + X.ToString("0.00") + "," + Y.ToString("0.00") + ")";
        public static bool operator ==(Vec2 a, Vec2 b) => a.Equals(b);
        public static bool operator !=(Vec2 a, Vec2 b) => !a.Equals(b);
    }

    public readonly struct GridPos : IEquatable<GridPos>
    {
        public GridPos(int x, int y) { X = x; Y = y; }
        public int X { get; }
        public int Y { get; }
        public bool Equals(GridPos other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridPos other && Equals(other);
        public override int GetHashCode() => X * 73856093 ^ Y * 19349663;
        public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);
        public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);
        public override string ToString() => "(" + X + "," + Y + ")";
    }

    public sealed class GameNotification
    {
        public string Text = string.Empty;
        public NotificationSeverity Severity = NotificationSeverity.Info;
        public float RemainingSeconds;
        public float DurationSeconds;
    }

    public sealed class DamageInfo
    {
        public float Amount;
        public DamageType Type = DamageType.Bullet;
        public Vec2 Origin;
        public Vec2 Direction;
        public bool IsWeakPoint;
        public bool IsExplosive;
        public bool FromPlayer = true;
        public float Radius;
        public int SourceId;
    }

    public sealed class DamageResult
    {
        public float Applied;
        public bool Killed;
        public bool Staggered;
        public bool WeakPointHit;
        public bool ShieldBlocked;
        public bool ArmorReduced;
    }
}
