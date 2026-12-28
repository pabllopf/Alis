// --------------------------------------------------------------------------
//  File: EnemyDatabase.cs
//  Alis: INFERNAL PROTOCOL - eight enemy archetypes, three bosses and combat stats
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    public sealed class EnemyStats
    {
        public EnemyKind Kind;
        public string Name = string.Empty;
        public string Sheet = string.Empty;
        public float Health = 60f;
        public float Speed = 2.4f;
        public float Damage = 10f;
        public float AttackRange = 1.7f;
        public float PreferredRange = 1.5f;
        public float Radius = 0.4f;
        public float Width = 0.95f;
        public float Height = 1.7f;
        public float ProjectileSpeed = 9f;
        public bool Flying;
        public bool ArmoredFront;
        public bool HasWeapon;
        public bool Ranged;
        public bool Summoner;
        public float WeakPointHeightRatio = 0.86f;
        public float StaggerThreshold = GameConfig.GloryStaggerHealthRatio;
        public float AttackCooldown = 1.4f;
        public float AttackWindup = 0.35f;
        public int Score = 100;
        public string Growl = "growl";
    }

    public sealed class BossStats
    {
        public BossKind Kind;
        public string Name = string.Empty;
        public string Sheet = string.Empty;
        public float Health = 1800f;
        public float Speed = 1.7f;
        public float Damage = 24f;
        public float Radius = 1.15f;
        public float Width = 3.0f;
        public float Height = 3.5f;
        public float PreferredRange = 6f;
        public float AttackCooldown = 1.8f;
        public float ProjectileSpeed = 10f;
        public int Score = 5000;
        public string WeakPoint = "CORE";
    }

    public static class EnemyDatabase
    {
        private static readonly Dictionary<EnemyKind, EnemyStats> Enemies = BuildEnemies();
        private static readonly Dictionary<BossKind, BossStats> Bosses = BuildBosses();

        public static IReadOnlyCollection<EnemyKind> AllKinds => Enemies.Keys;
        public static IReadOnlyCollection<BossKind> BossKinds => Bosses.Keys;

        public static EnemyStats Get(EnemyKind kind)
        {
            return Enemies.TryGetValue(kind, out EnemyStats stats) ? stats : Enemies[EnemyKind.HellWalker];
        }

        public static BossStats GetBoss(BossKind kind)
        {
            return Bosses.TryGetValue(kind, out BossStats stats) ? stats : Bosses[BossKind.AbyssalTitan];
        }

        private static Dictionary<EnemyKind, EnemyStats> BuildEnemies()
        {
            Dictionary<EnemyKind, EnemyStats> d = new Dictionary<EnemyKind, EnemyStats>();
            d[EnemyKind.HellWalker] = new EnemyStats
            {
                Kind = EnemyKind.HellWalker, Name = "HELL WALKER", Sheet = "Enemies/hell_walker.bmp", Health = 50f, Speed = 2.8f,
                Damage = 9f, AttackRange = 1.65f, PreferredRange = 1.3f, Radius = 0.38f, Width = 0.95f, Height = 1.65f,
                AttackCooldown = 1.15f, AttackWindup = 0.32f, WeakPointHeightRatio = 0.93f, Score = 100
            };
            d[EnemyKind.Imp] = new EnemyStats
            {
                Kind = EnemyKind.Imp, Name = "IMP", Sheet = "Enemies/imp.bmp", Health = 70f, Speed = 3.7f, Damage = 12f,
                AttackRange = 1.7f, PreferredRange = 6.3f, Radius = 0.36f, Width = 0.9f, Height = 1.55f,
                Ranged = true, ProjectileSpeed = 10.5f, AttackCooldown = 1.65f, AttackWindup = 0.42f,
                WeakPointHeightRatio = 0.91f, Score = 150
            };
            d[EnemyKind.ArmoredBrute] = new EnemyStats
            {
                Kind = EnemyKind.ArmoredBrute, Name = "ARMORED BRUTE", Sheet = "Enemies/armored_brute.bmp", Health = 180f, Speed = 1.65f,
                Damage = 26f, AttackRange = 2.05f, PreferredRange = 1.6f, Radius = 0.55f, Width = 1.25f, Height = 2.0f,
                ArmoredFront = true, AttackCooldown = 1.9f, AttackWindup = 0.55f, WeakPointHeightRatio = 0.81f, Score = 250
            };
            d[EnemyKind.HellKnight] = new EnemyStats
            {
                Kind = EnemyKind.HellKnight, Name = "HELL KNIGHT", Sheet = "Enemies/hell_knight.bmp", Health = 150f, Speed = 4.8f,
                Damage = 20f, AttackRange = 1.85f, PreferredRange = 1.4f, Radius = 0.42f, Width = 1.05f, Height = 1.85f,
                ArmoredFront = true, AttackCooldown = 1.25f, AttackWindup = 0.36f, WeakPointHeightRatio = 0.84f, Score = 280
            };
            d[EnemyKind.Cacodemon] = new EnemyStats
            {
                Kind = EnemyKind.Cacodemon, Name = "CACODEMON", Sheet = "Enemies/cacodemon.bmp", Health = 130f, Speed = 2.5f,
                Damage = 16f, AttackRange = 1.8f, PreferredRange = 7.0f, Radius = 0.55f, Width = 1.65f, Height = 1.45f,
                Ranged = true, Flying = true, ProjectileSpeed = 8.5f, AttackCooldown = 1.9f, AttackWindup = 0.5f,
                WeakPointHeightRatio = 0.55f, Score = 300
            };
            d[EnemyKind.Arachnoid] = new EnemyStats
            {
                Kind = EnemyKind.Arachnoid, Name = "ARACHNOID", Sheet = "Enemies/arachnoid.bmp", Health = 160f, Speed = 1.15f,
                Damage = 18f, AttackRange = 2.0f, PreferredRange = 8.5f, Radius = 0.58f, Width = 1.85f, Height = 1.35f,
                Ranged = true, HasWeapon = true, ProjectileSpeed = 13.5f, AttackCooldown = 1.7f, AttackWindup = 0.4f,
                WeakPointHeightRatio = 0.62f, Score = 320
            };
            d[EnemyKind.Summoner] = new EnemyStats
            {
                Kind = EnemyKind.Summoner, Name = "SUMMONER", Sheet = "Enemies/summoner.bmp", Health = 120f, Speed = 2.3f,
                Damage = 10f, AttackRange = 1.9f, PreferredRange = 9.5f, Radius = 0.38f, Width = 0.95f, Height = 1.7f,
                Ranged = true, Summoner = true, ProjectileSpeed = 9f, AttackCooldown = 2.6f, AttackWindup = 0.65f,
                WeakPointHeightRatio = 0.9f, Score = 420
            };
            d[EnemyKind.DreadLord] = new EnemyStats
            {
                Kind = EnemyKind.DreadLord, Name = "DREAD LORD", Sheet = "Enemies/dread_lord.bmp", Health = 340f, Speed = 2.4f,
                Damage = 28f, AttackRange = 2.1f, PreferredRange = 5.5f, Radius = 0.56f, Width = 1.3f, Height = 2.05f,
                Ranged = true, ArmoredFront = true, ProjectileSpeed = 12f, AttackCooldown = 1.55f, AttackWindup = 0.48f,
                WeakPointHeightRatio = 0.82f, Score = 650
            };
            return d;
        }

        private static Dictionary<BossKind, BossStats> BuildBosses()
        {
            Dictionary<BossKind, BossStats> d = new Dictionary<BossKind, BossStats>();
            d[BossKind.AbyssalTitan] = new BossStats
            {
                Kind = BossKind.AbyssalTitan, Name = "THE ABYSSAL TITAN", Sheet = "Bosses/abyssal_titan.bmp", Health = 1500f,
                Speed = 1.65f, Damage = 26f, Radius = 1.05f, Width = 3.1f, Height = 3.6f, PreferredRange = 5.0f,
                AttackCooldown = 1.7f, ProjectileSpeed = 10.5f, Score = 5000, WeakPoint = "INFERNAL HEART"
            };
            d[BossKind.IronDevourer] = new BossStats
            {
                Kind = BossKind.IronDevourer, Name = "THE IRON DEVOURER", Sheet = "Bosses/iron_devourer.bmp", Health = 1900f,
                Speed = 2.0f, Damage = 30f, Radius = 1.1f, Width = 3.3f, Height = 3.7f, PreferredRange = 5.5f,
                AttackCooldown = 1.55f, ProjectileSpeed = 11.5f, Score = 6500, WeakPoint = "FURNACE CORE"
            };
            d[BossKind.VoidSovereign] = new BossStats
            {
                Kind = BossKind.VoidSovereign, Name = "THE VOID SOVEREIGN", Sheet = "Bosses/void_sovereign.bmp", Health = 2400f,
                Speed = 2.25f, Damage = 34f, Radius = 1.0f, Width = 3.0f, Height = 3.7f, PreferredRange = 6.0f,
                AttackCooldown = 1.35f, ProjectileSpeed = 12.5f, Score = 8000, WeakPoint = "VOID HALO"
            };
            return d;
        }
    }
}
