// --------------------------------------------------------------------------
//  File: GameTypes.cs
//  Alis: INFERNAL PROTOCOL - shared enums, vectors and lightweight data types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The game screen enum
    /// </summary>
    public enum GameScreen { /// <summary>
/// The main menu game screen
/// </summary>
MainMenu, /// <summary>
/// The level select game screen
/// </summary>
LevelSelect, /// <summary>
/// The options game screen
/// </summary>
Options, /// <summary>
/// The controls game screen
/// </summary>
Controls, /// <summary>
/// The playing game screen
/// </summary>
Playing, /// <summary>
/// The paused game screen
/// </summary>
Paused, /// <summary>
/// The results game screen
/// </summary>
Results }
    /// <summary>
    /// The difficulty enum
    /// </summary>
    public enum Difficulty { /// <summary>
/// The easy difficulty
/// </summary>
Easy, /// <summary>
/// The normal difficulty
/// </summary>
Normal, /// <summary>
/// The hard difficulty
/// </summary>
Hard, /// <summary>
/// The ultra nightmare difficulty
/// </summary>
UltraNightmare }
    /// <summary>
    /// The weapon id enum
    /// </summary>
    public enum WeaponId { /// <summary>
/// The combat shotgun weapon id
/// </summary>
CombatShotgun, /// <summary>
/// The heavy assault rifle weapon id
/// </summary>
HeavyAssaultRifle, /// <summary>
/// The plasma rifle weapon id
/// </summary>
PlasmaRifle, /// <summary>
/// The rocket launcher weapon id
/// </summary>
RocketLauncher, /// <summary>
/// The super shotgun weapon id
/// </summary>
SuperShotgun, /// <summary>
/// The ballista weapon id
/// </summary>
Ballista, /// <summary>
/// The chaingun weapon id
/// </summary>
Chaingun, /// <summary>
/// The abyssal cannon weapon id
/// </summary>
AbyssalCannon }
    /// <summary>
    /// The weapon anim state enum
    /// </summary>
    public enum WeaponAnimState { /// <summary>
/// The idle weapon anim state
/// </summary>
Idle, /// <summary>
/// The firing weapon anim state
/// </summary>
Firing, /// <summary>
/// The recoil weapon anim state
/// </summary>
Recoil, /// <summary>
/// The reloading weapon anim state
/// </summary>
Reloading, /// <summary>
/// The equipping weapon anim state
/// </summary>
Equipping, /// <summary>
/// The unequipping weapon anim state
/// </summary>
Unequipping, /// <summary>
/// The alt fire weapon anim state
/// </summary>
AltFire, /// <summary>
/// The special weapon anim state
/// </summary>
Special }
    /// <summary>
    /// The enemy kind enum
    /// </summary>
    public enum EnemyKind { /// <summary>
/// The hell walker enemy kind
/// </summary>
HellWalker, /// <summary>
/// The imp enemy kind
/// </summary>
Imp, /// <summary>
/// The armored brute enemy kind
/// </summary>
ArmoredBrute, /// <summary>
/// The hell knight enemy kind
/// </summary>
HellKnight, /// <summary>
/// The cacodemon enemy kind
/// </summary>
Cacodemon, /// <summary>
/// The arachnoid enemy kind
/// </summary>
Arachnoid, /// <summary>
/// The summoner enemy kind
/// </summary>
Summoner, /// <summary>
/// The dread lord enemy kind
/// </summary>
DreadLord }
    /// <summary>
    /// The boss kind enum
    /// </summary>
    public enum BossKind { /// <summary>
/// The none boss kind
/// </summary>
None, /// <summary>
/// The abyssal titan boss kind
/// </summary>
AbyssalTitan, /// <summary>
/// The iron devourer boss kind
/// </summary>
IronDevourer, /// <summary>
/// The void sovereign boss kind
/// </summary>
VoidSovereign }
    /// <summary>
    /// The enemy orientation enum
    /// </summary>
    public enum EnemyOrientation { /// <summary>
/// The front enemy orientation
/// </summary>
Front, /// <summary>
/// The front left enemy orientation
/// </summary>
FrontLeft, /// <summary>
/// The front right enemy orientation
/// </summary>
FrontRight, /// <summary>
/// The side left enemy orientation
/// </summary>
SideLeft, /// <summary>
/// The side right enemy orientation
/// </summary>
SideRight, /// <summary>
/// The back left enemy orientation
/// </summary>
BackLeft, /// <summary>
/// The back right enemy orientation
/// </summary>
BackRight, /// <summary>
/// The back enemy orientation
/// </summary>
Back }
    /// <summary>
    /// The enemy ai state enum
    /// </summary>
    public enum EnemyAIState { /// <summary>
/// The idle enemy ai state
/// </summary>
Idle, /// <summary>
/// The patrol enemy ai state
/// </summary>
Patrol, /// <summary>
/// The chase enemy ai state
/// </summary>
Chase, /// <summary>
/// The approach enemy ai state
/// </summary>
Approach, /// <summary>
/// The attack enemy ai state
/// </summary>
Attack, /// <summary>
/// The ranged attack enemy ai state
/// </summary>
RangedAttack, /// <summary>
/// The dodge enemy ai state
/// </summary>
Dodge, /// <summary>
/// The staggered enemy ai state
/// </summary>
Staggered, /// <summary>
/// The stunned enemy ai state
/// </summary>
Stunned, /// <summary>
/// The damaged enemy ai state
/// </summary>
Damaged, /// <summary>
/// The dying enemy ai state
/// </summary>
Dying, /// <summary>
/// The dead enemy ai state
/// </summary>
Dead }
    /// <summary>
    /// The enemy anim state enum
    /// </summary>
    public enum EnemyAnimState { /// <summary>
/// The idle enemy anim state
/// </summary>
Idle, /// <summary>
/// The walk enemy anim state
/// </summary>
Walk, /// <summary>
/// The run enemy anim state
/// </summary>
Run, /// <summary>
/// The attack enemy anim state
/// </summary>
Attack, /// <summary>
/// The ranged attack enemy anim state
/// </summary>
RangedAttack, /// <summary>
/// The melee attack enemy anim state
/// </summary>
MeleeAttack, /// <summary>
/// The hit enemy anim state
/// </summary>
Hit, /// <summary>
/// The staggered enemy anim state
/// </summary>
Staggered, /// <summary>
/// The stunned enemy anim state
/// </summary>
Stunned, /// <summary>
/// The burning enemy anim state
/// </summary>
Burning, /// <summary>
/// The dying enemy anim state
/// </summary>
Dying, /// <summary>
/// The dead enemy anim state
/// </summary>
Dead }
    /// <summary>
    /// The projectile kind enum
    /// </summary>
    public enum ProjectileKind { /// <summary>
/// The plasma projectile kind
/// </summary>
Plasma, /// <summary>
/// The rocket projectile kind
/// </summary>
Rocket, /// <summary>
/// The micro missile projectile kind
/// </summary>
MicroMissile, /// <summary>
/// The ballista projectile kind
/// </summary>
Ballista, /// <summary>
/// The abyssal cannon projectile kind
/// </summary>
AbyssalCannon, /// <summary>
/// The grenade projectile kind
/// </summary>
Grenade, /// <summary>
/// The fireball projectile kind
/// </summary>
Fireball, /// <summary>
/// The enemy fire projectile kind
/// </summary>
EnemyFire, /// <summary>
/// The flame projectile kind
/// </summary>
Flame }
    /// <summary>
    /// The projectile owner enum
    /// </summary>
    public enum ProjectileOwner { /// <summary>
/// The player projectile owner
/// </summary>
Player, /// <summary>
/// The enemy projectile owner
/// </summary>
Enemy }
    /// <summary>
    /// The damage type enum
    /// </summary>
    public enum DamageType { /// <summary>
/// The bullet damage type
/// </summary>
Bullet, /// <summary>
/// The pellet damage type
/// </summary>
Pellet, /// <summary>
/// The plasma damage type
/// </summary>
Plasma, /// <summary>
/// The explosive damage type
/// </summary>
Explosive, /// <summary>
/// The ballista damage type
/// </summary>
Ballista, /// <summary>
/// The energy damage type
/// </summary>
Energy, /// <summary>
/// The fire damage type
/// </summary>
Fire, /// <summary>
/// The chainsaw damage type
/// </summary>
Chainsaw, /// <summary>
/// The melee damage type
/// </summary>
Melee, /// <summary>
/// The glory damage type
/// </summary>
Glory }
    /// <summary>
    /// The pickup kind enum
    /// </summary>
    public enum PickupKind { /// <summary>
/// The health pickup kind
/// </summary>
Health, /// <summary>
/// The armor pickup kind
/// </summary>
Armor, /// <summary>
/// The ammo pickup kind
/// </summary>
Ammo, /// <summary>
/// The fuel pickup kind
/// </summary>
Fuel }
    /// <summary>
    /// The world feature kind enum
    /// </summary>
    public enum WorldFeatureKind { /// <summary>
/// The jump pad world feature kind
/// </summary>
JumpPad, /// <summary>
/// The grapple point world feature kind
/// </summary>
GrapplePoint, /// <summary>
/// The swing bar world feature kind
/// </summary>
SwingBar, /// <summary>
/// The secret world feature kind
/// </summary>
Secret, /// <summary>
/// The exit portal world feature kind
/// </summary>
ExitPortal, /// <summary>
/// The prop world feature kind
/// </summary>
Prop, /// <summary>
/// The platform world feature kind
/// </summary>
Platform }
    /// <summary>
    /// The player action enum
    /// </summary>
    public enum PlayerAction { /// <summary>
/// The move forward player action
/// </summary>
MoveForward, /// <summary>
/// The move backward player action
/// </summary>
MoveBackward, /// <summary>
/// The strafe left player action
/// </summary>
StrafeLeft, /// <summary>
/// The strafe right player action
/// </summary>
StrafeRight, /// <summary>
/// The fire player action
/// </summary>
Fire, /// <summary>
/// The alt fire player action
/// </summary>
AltFire, /// <summary>
/// The reload player action
/// </summary>
Reload, /// <summary>
/// The interact player action
/// </summary>
Interact, /// <summary>
/// The chainsaw player action
/// </summary>
Chainsaw, /// <summary>
/// The flamethrower player action
/// </summary>
Flamethrower, /// <summary>
/// The previous weapon player action
/// </summary>
PreviousWeapon, /// <summary>
/// The sprint player action
/// </summary>
Sprint, /// <summary>
/// The dash player action
/// </summary>
Dash, /// <summary>
/// The jump player action
/// </summary>
Jump, /// <summary>
/// The special player action
/// </summary>
Special, /// <summary>
/// The pause player action
/// </summary>
Pause }
    /// <summary>
    /// The weapon mod enum
    /// </summary>
    public enum WeaponMod { /// <summary>
/// The mod weapon mod
/// </summary>
Mod0, /// <summary>
/// The mod weapon mod
/// </summary>
Mod1 }
    /// <summary>
    /// The notification severity enum
    /// </summary>
    public enum NotificationSeverity { /// <summary>
/// The info notification severity
/// </summary>
Info, /// <summary>
/// The positive notification severity
/// </summary>
Positive, /// <summary>
/// The warning notification severity
/// </summary>
Warning, /// <summary>
/// The danger notification severity
/// </summary>
Danger }

    /// <summary>Mutable 2D vector used by simulation systems.</summary>
    public struct Vec2 : IEquatable<Vec2>
    {
        /// <summary>
        /// The 
        /// </summary>
        public float X;
        /// <summary>
        /// The 
        /// </summary>
        public float Y;
        /// <summary>
        /// Initializes a new instance of the <see cref="Vec2"/> class
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public Vec2(float x, float y) { X = x; Y = y; }
        /// <summary>
        /// Gets the value of the zero
        /// </summary>
        public static Vec2 Zero => new Vec2(0f, 0f);
        /// <summary>
        /// Gets the value of the unit x
        /// </summary>
        public static Vec2 UnitX => new Vec2(1f, 0f);
        /// <summary>
        /// Gets the value of the unit y
        /// </summary>
        public static Vec2 UnitY => new Vec2(0f, 1f);
        /// <summary>
        /// Gets the value of the length squared
        /// </summary>
        public float LengthSquared => X * X + Y * Y;
        /// <summary>
        /// Gets the value of the length
        /// </summary>
        public float Length => (float)Math.Sqrt(X * X + Y * Y);
        /// <summary>
        /// Gets the value of the normalized
        /// </summary>
        public Vec2 Normalized
        {
            get { float len = Length; return len > 0.00001f ? new Vec2(X / len, Y / len) : Zero; }
        }
        /// <summary>
        /// Creates the angle using the specified radians
        /// </summary>
        /// <param name="radians">The radians</param>
        /// <returns>The vec</returns>
        public static Vec2 FromAngle(float radians) => new Vec2((float)Math.Cos(radians), (float)Math.Sin(radians));
        /// <summary>
        /// Dots the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        public static float Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Y * b.Y;
        /// <summary>
        /// Crosses the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        public static float Cross(Vec2 a, Vec2 b) => a.X * b.Y - a.Y * b.X;
        /// <summary>
        /// Distances the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;
        /// <summary>
        /// Lerps the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="t">The </param>
        /// <returns>The vec</returns>
        public static Vec2 Lerp(Vec2 a, Vec2 b, float t) => new Vec2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        /// <summary>
        /// Rotates the v
        /// </summary>
        /// <param name="v">The </param>
        /// <param name="radians">The radians</param>
        /// <returns>The vec</returns>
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
        /// <summary>
        /// Equalses the other
        /// </summary>
        /// <param name="other">The other</param>
        /// <returns>The bool</returns>
        public bool Equals(Vec2 other) => Math.Abs(X - other.X) < 0.0001f && Math.Abs(Y - other.Y) < 0.0001f;
        /// <summary>
        /// Equalses the obj
        /// </summary>
        /// <param name="obj">The obj</param>
        /// <returns>The bool</returns>
        public override bool Equals(object obj) => obj is Vec2 other && Equals(other);
        /// <summary>
        /// Gets the hash code
        /// </summary>
        /// <returns>The int</returns>
        public override int GetHashCode() => X.GetHashCode() * 397 ^ Y.GetHashCode();
        /// <summary>
        /// Returns the string
        /// </summary>
        /// <returns>The string</returns>
        public override string ToString() => "(" + X.ToString("0.00") + "," + Y.ToString("0.00") + ")";
        public static bool operator ==(Vec2 a, Vec2 b) => a.Equals(b);
        public static bool operator !=(Vec2 a, Vec2 b) => !a.Equals(b);
    }

    /// <summary>
    /// The grid pos
    /// </summary>
    public readonly struct GridPos : IEquatable<GridPos>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="GridPos"/> class
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public GridPos(int x, int y) { X = x; Y = y; }
        /// <summary>
        /// Gets the value of the x
        /// </summary>
        public int X { get; }
        /// <summary>
        /// Gets the value of the y
        /// </summary>
        public int Y { get; }
        /// <summary>
        /// Equalses the other
        /// </summary>
        /// <param name="other">The other</param>
        /// <returns>The bool</returns>
        public bool Equals(GridPos other) => X == other.X && Y == other.Y;
        /// <summary>
        /// Equalses the obj
        /// </summary>
        /// <param name="obj">The obj</param>
        /// <returns>The bool</returns>
        public override bool Equals(object obj) => obj is GridPos other && Equals(other);
        /// <summary>
        /// Gets the hash code
        /// </summary>
        /// <returns>The int</returns>
        public override int GetHashCode() => X * 73856093 ^ Y * 19349663;
        public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);
        public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);
        /// <summary>
        /// Returns the string
        /// </summary>
        /// <returns>The string</returns>
        public override string ToString() => "(" + X + "," + Y + ")";
    }

    /// <summary>
    /// The game notification class
    /// </summary>
    public sealed class GameNotification
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
        /// <summary>
        /// The info
        /// </summary>
        public NotificationSeverity Severity = NotificationSeverity.Info;
        /// <summary>
        /// The remaining seconds
        /// </summary>
        public float RemainingSeconds;
        /// <summary>
        /// The duration seconds
        /// </summary>
        public float DurationSeconds;
    }

    /// <summary>
    /// The damage info class
    /// </summary>
    public sealed class DamageInfo
    {
        /// <summary>
        /// The amount
        /// </summary>
        public float Amount;
        /// <summary>
        /// The bullet
        /// </summary>
        public DamageType Type = DamageType.Bullet;
        /// <summary>
        /// The origin
        /// </summary>
        public Vec2 Origin;
        /// <summary>
        /// The direction
        /// </summary>
        public Vec2 Direction;
        /// <summary>
        /// The is weak point
        /// </summary>
        public bool IsWeakPoint;
        /// <summary>
        /// The is explosive
        /// </summary>
        public bool IsExplosive;
        /// <summary>
        /// The from player
        /// </summary>
        public bool FromPlayer = true;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius;
        /// <summary>
        /// The source id
        /// </summary>
        public int SourceId;
    }

    /// <summary>
    /// The damage result class
    /// </summary>
    public sealed class DamageResult
    {
        /// <summary>
        /// The applied
        /// </summary>
        public float Applied;
        /// <summary>
        /// The killed
        /// </summary>
        public bool Killed;
        /// <summary>
        /// The staggered
        /// </summary>
        public bool Staggered;
        /// <summary>
        /// The weak point hit
        /// </summary>
        public bool WeakPointHit;
        /// <summary>
        /// The shield blocked
        /// </summary>
        public bool ShieldBlocked;
        /// <summary>
        /// The armor reduced
        /// </summary>
        public bool ArmorReduced;
    }
}
