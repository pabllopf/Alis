// --------------------------------------------------------------------------
//  File: InfernalGame.Combat.cs
//  Alis: INFERNAL PROTOCOL - weapon firing, projectiles, explosions, pickups and interactables
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The infernal game class
    /// </summary>
    public sealed partial class InfernalGame
    {
        /// <summary>
        /// The random
        /// </summary>
        private readonly Random _rng = new Random(0x1F3A11);
        /// <summary>
        /// Gets or sets the value of the meat hook active
        /// </summary>
        public bool MeatHookActive { get; private set; }
        /// <summary>
        /// Gets or sets the value of the meat hook enemy
        /// </summary>
        public Enemy MeatHookEnemy { get; private set; }
        /// <summary>
        /// Gets or sets the value of the meat hook feature
        /// </summary>
        public WorldFeature MeatHookFeature { get; private set; }
        /// <summary>
        /// Gets or sets the value of the meat hook timer
        /// </summary>
        public float MeatHookTimer { get; private set; }
        /// <summary>
        /// The primary previous
        /// </summary>
        private bool _primaryPrevious;
        /// <summary>
        /// The alt previous
        /// </summary>
        private bool _altPrevious;

        /// <summary>
        /// Cans the primary auto fire
        /// </summary>
        /// <returns>The bool</returns>
        public bool CanPrimaryAutoFire()
        {
            WeaponDefinition def = Weapons.Definition;
            if (def.AutoFire) return true;
            return def.Id == WeaponId.CombatShotgun && Resources.IsModUnlocked(def.Id, 1) && Resources.GetActiveMod(def.Id) == 1;
        }

        /// <summary>
        /// Handles the fire input
        /// </summary>
        private void HandleFireInput()
        {
            bool primary = PrimaryFireHeld;
            bool alt = AltFireHeld;
            bool primaryPressed = primary && !_primaryPrevious;
            bool altPressed = alt && !_altPrevious;
            _primaryPrevious = primary;
            _altPrevious = alt;
            if (Screen != GameScreen.Playing || Player.IsDead || Glory.Active || Chainsaw.Active ||
                Flamethrower.IsActive || Weapons.IsSwitching || Weapons.IsReloading) return;
            if (primary && (CanPrimaryAutoFire() || primaryPressed))
            {
                TryUseWeapon(false);
            }
            else if (alt && (altPressed || (Weapons.Current == WeaponId.Chaingun && Resources.GetActiveMod(WeaponId.Chaingun) == 1)))
            {
                TryUseWeapon(true);
            }
        }

        /// <summary>
        /// Tries the use weapon using the specified alt
        /// </summary>
        /// <param name="alt">The alt</param>
        /// <returns>The bool</returns>
        public bool TryUseWeapon(bool alt)
        {
            if (Screen != GameScreen.Playing || Player == null || Player.IsDead) return false;
            if (Glory.Active || Chainsaw.Active || Flamethrower.IsActive || Weapons.IsSwitching || Weapons.IsReloading) return false;
            WeaponDefinition def = Weapons.Definition;
            WeaponRuntime rt = Weapons.CurrentRuntime;
            int mod = Resources.GetActiveMod(def.Id);
            bool unlockedMod = Resources.IsModUnlocked(def.Id, mod);
            if (alt && !unlockedMod && Resources.IsModUnlocked(def.Id, 0)) mod = 0;
            if (def.Id == WeaponId.RocketLauncher && alt && mod == 0)
            {
                if (Projectiles.DetonateRemote(out Projectile remote))
                {
                    remote.Detonated = true;
                    HandleProjectileImpact(remote, false, null, remote.Position);
                    FinishWeaponShot(def, 0.24f, WeaponAnimState.AltFire, 0.18f, 0.15f, 0f, "ui_click", true);
                    return true;
                }

                return false;
            }

            if (rt.FireCooldown > 0f) return false;

            if (def.Id == WeaponId.CombatShotgun && alt && mod == 0)
            {
                if (!Grenades.TryThrow(this)) return false;
                FinishWeaponShot(def, 0.42f, WeaponAnimState.AltFire, 0.32f, 0.8f, 0f, "rocket", false);
                return true;
            }

            if (def.Id == WeaponId.PlasmaRifle && alt && mod == 1)
            {
                if (rt.MagazineAmmo < 2) { EmptyWeapon(); return false; }
                Weapons.ConsumeMagazine(2);
                Weapons.SetShield(3.0f);
                FinishWeaponShot(def, 0.55f, WeaponAnimState.AltFire, 0.24f, 0.25f, 0f, "plasma", true);
                ShowNotification("ENERGY SHIELD ONLINE", NotificationSeverity.Positive, 1.5f);
                return true;
            }

            if (def.Id == WeaponId.SuperShotgun && alt)
            {
                if (!TryFireMeatHook(mod == 1)) return false;
                FinishWeaponShot(def, 0.55f, WeaponAnimState.AltFire, 0.24f, 0.35f, 0f, "dash", true);
                return true;
            }

            if (def.Id == WeaponId.Chaingun && alt && mod == 0)
            {
                if (rt.MagazineAmmo < 2) { EmptyWeapon(); return false; }
                Weapons.ConsumeMagazine(2);
                Weapons.SetShield(2.8f);
                FinishWeaponShot(def, 0.72f, WeaponAnimState.AltFire, 0.24f, 0.15f, 0f, "plasma", true);
                ShowNotification("GUN SHIELD RAISED", NotificationSeverity.Positive, 1.4f);
                return true;
            }

            if (rt.MagazineAmmo <= 0)
            {
                EmptyWeapon();
                if (Resources.Ammo > 0.5f) Weapons.BeginReload(Resources);
                return false;
            }

            Vec2 forward = Player.Forward;
            float pitchTan = (float)Math.Tan(Player.EffectivePitch);
            switch (def.Id)
            {
                case WeaponId.CombatShotgun:
                    Weapons.ConsumeMagazine(1);
                    if (alt && mod == 1)
                    {
                        FireHitscan(def.Damage * 0.88f, 7, def.SpreadDegrees * 0.75f, def.Range, DamageType.Pellet);
                        FinishWeaponShot(def, 0.30f, WeaponAnimState.AltFire, 0.15f, 0.9f, 0.3f, def.FireSound, false);
                    }
                    else
                    {
                        bool autoMode = mod == 1 && Resources.IsModUnlocked(def.Id, 1);
                        FireHitscan(def.Damage * (autoMode ? 0.86f : 1f), def.Pellets, def.SpreadDegrees, def.Range, DamageType.Pellet);
                        FinishWeaponShot(def, autoMode ? 0.30f : def.FireInterval, WeaponAnimState.Firing, 0.17f, 1.0f, 0.2f, def.FireSound, false);
                    }

                    return true;
                case WeaponId.HeavyAssaultRifle:
                    Weapons.ConsumeMagazine(1);
                    if (alt && mod == 0)
                    {
                        FireHitscan(def.Damage * def.Mod0Damage, 1, 0.12f, 42f, DamageType.Bullet);
                        FinishWeaponShot(def, 0.88f, WeaponAnimState.AltFire, 0.28f, 1.3f, 0.6f, "ballista", false);
                    }
                    else if (alt && mod == 1)
                    {
                        for (int i = -1; i <= 1; i += 2)
                        {
                            Vec2 dir = Vec2.Rotate(forward, i * 0.035f);
                            SpawnPlayerProjectile(ProjectileKind.MicroMissile, dir, 24f, def.Damage * def.Mod1Damage * 3f, 30f, DamageType.Explosive, 0.13f, 1.45f, false, false, -1, false);
                        }

                        Statistics.RecordShot(false);
                        FinishWeaponShot(def, 0.46f, WeaponAnimState.AltFire, 0.2f, 0.7f, 0.2f, "rocket", false);
                    }
                    else
                    {
                        FireHitscan(def.Damage, 1, def.SpreadDegrees, def.Range, DamageType.Bullet);
                        FinishWeaponShot(def, def.FireInterval, WeaponAnimState.Firing, 0.075f, 0.8f, 0.2f, def.FireSound, false);
                    }

                    return true;
                case WeaponId.PlasmaRifle:
                    if (alt && mod == 0)
                    {
                        if (rt.MagazineAmmo < 4) { EmptyWeapon(); return false; }
                        Weapons.ConsumeMagazine(4);
                        Vec2 blast = Player.Position + forward * 2.3f;
                        HandleExplosion(blast, Player.EyeZ - 0.1f, 3.3f, 58f, DamageType.Plasma, true, new Color32(90, 220, 255));
                        FinishWeaponShot(def, 0.78f, WeaponAnimState.AltFire, 0.36f, 1.15f, 0.8f, "plasma", false);
                        return true;
                    }

                    Weapons.ConsumeMagazine(1);
                    SpawnPlayerProjectile(ProjectileKind.Plasma, forward, def.ProjectileSpeed, def.Damage, def.Range, DamageType.Plasma, 0.14f, 0f, false, false, -1, false);
                    Statistics.RecordShot(false);
                    FinishWeaponShot(def, def.FireInterval, WeaponAnimState.Firing, 0.07f, 0.65f, 0.15f, def.FireSound, false);
                    return true;
                case WeaponId.RocketLauncher:
                    Weapons.ConsumeMagazine(1);
                    if (alt && mod == 1)
                    {
                        Enemy target = FindLockOnTarget(26f);
                        Projectile homing = SpawnPlayerProjectile(ProjectileKind.Rocket, forward, def.ProjectileSpeed * 1.1f, def.Damage * 1.08f,
                            def.Range, DamageType.Explosive, 0.2f, def.ExplosiveRadius, false, target != null, target != null ? target.RuntimeId : -1, false);
                        Statistics.RecordShot(false);
                        FinishWeaponShot(def, 0.78f, WeaponAnimState.AltFire, 0.24f, 1.0f, 0.3f, "rocket", false);
                        if (target != null) ShowNotification("LOCK-ON // " + target.Name, NotificationSeverity.Info, 1.4f);
                        return true;
                    }

                    bool remote = mod == 0 && Resources.IsModUnlocked(def.Id, 0);
                    SpawnPlayerProjectile(ProjectileKind.Rocket, forward, def.ProjectileSpeed, def.Damage, def.Range, DamageType.Explosive, 0.2f, def.ExplosiveRadius, false, false, -1, remote);
                    Statistics.RecordShot(false);
                    FinishWeaponShot(def, def.FireInterval, WeaponAnimState.Firing, 0.22f, 1.0f, 0.35f, "rocket", false);
                    return true;
                case WeaponId.SuperShotgun:
                    Weapons.ConsumeMagazine(1);
                    FireHitscan(def.Damage, def.Pellets, def.SpreadDegrees, def.Range, DamageType.Pellet);
                    FinishWeaponShot(def, def.FireInterval, WeaponAnimState.Firing, 0.23f, 1.45f, 0.3f, def.FireSound, false);
                    return true;
                case WeaponId.Ballista:
                    Weapons.ConsumeMagazine(1);
                    if (alt && mod == 0)
                    {
                        SpawnPlayerProjectile(ProjectileKind.Ballista, forward, def.ProjectileSpeed * 0.88f, def.Damage * def.Mod0Damage, def.Range,
                            DamageType.Ballista, 0.34f, 0f, true, false, -1, false);
                        Statistics.RecordShot(false);
                        FinishWeaponShot(def, 1.16f, WeaponAnimState.AltFire, 0.32f, 1.2f, 0.4f, "ballista", false);
                    }
                    else if (alt && mod == 1)
                    {
                        SpawnPlayerProjectile(ProjectileKind.Ballista, forward, def.ProjectileSpeed * 1.15f, def.Damage * def.Mod1Damage, 46f,
                            DamageType.Ballista, 0.24f, 0f, true, false, -1, false);
                        Statistics.RecordShot(false);
                        FinishWeaponShot(def, 0.98f, WeaponAnimState.AltFire, 0.26f, 1.1f, 0.3f, "ballista", false);
                    }
                    else
                    {
                        SpawnPlayerProjectile(ProjectileKind.Ballista, forward, def.ProjectileSpeed, def.Damage, def.Range, DamageType.Ballista, 0.16f, 0f, false, false, -1, false);
                        Statistics.RecordShot(false);
                        FinishWeaponShot(def, def.FireInterval, WeaponAnimState.Firing, 0.22f, 1.15f, 0.35f, "ballista", false);
                    }

                    return true;
                case WeaponId.Chaingun:
                    Weapons.ConsumeMagazine(1);
                    if (alt && mod == 1)
                    {
                        FireHitscan(def.Damage * def.Mod1Damage, 1, def.SpreadDegrees * 0.55f, 30f, DamageType.Bullet);
                        FinishWeaponShot(def, 0.047f, WeaponAnimState.AltFire, 0.06f, 0.8f, 0.15f, def.FireSound, false);
                    }
                    else
                    {
                        FireHitscan(def.Damage, 1, def.SpreadDegrees, def.Range, DamageType.Bullet);
                        FinishWeaponShot(def, def.FireInterval, WeaponAnimState.Firing, 0.06f, 0.85f, 0.18f, def.FireSound, false);
                    }

                    return true;
                case WeaponId.AbyssalCannon:
                    Weapons.ConsumeMagazine(1);
                    if (alt)
                    {
                        float mult = mod == 1 ? def.Mod1Damage : def.Mod0Damage;
                        SpawnPlayerProjectile(ProjectileKind.AbyssalCannon, forward, def.ProjectileSpeed, def.Damage * mult, def.Range,
                            DamageType.Explosive, 0.4f, def.ExplosiveRadius * (mod == 1 ? 1.22f : 1.1f), false, false, -1, false);
                        Statistics.RecordShot(false);
                        FinishWeaponShot(def, 1.75f, mod == 1 ? WeaponAnimState.Special : WeaponAnimState.AltFire, 0.5f, 1.9f, 0.5f, "cannon", false);
                        Effects.Lighting.AddLight(Player.Position + forward * 1.4f, Player.EyeZ, 8.5f, 1f, 0.35f, 0.8f, 1.6f, 0.55f);
                        Effects.Screen.TriggerGloryFlash();
                    }
                    else
                    {
                        SpawnPlayerProjectile(ProjectileKind.AbyssalCannon, forward, def.ProjectileSpeed, def.Damage, def.Range,
                            DamageType.Explosive, 0.38f, def.ExplosiveRadius, false, false, -1, false);
                        Statistics.RecordShot(false);
                        FinishWeaponShot(def, def.FireInterval, WeaponAnimState.Firing, 0.42f, 1.6f, 0.45f, "cannon", false);
                        Effects.Lighting.AddLight(Player.Position + forward * 1.2f, Player.EyeZ, 7.5f, 1f, 0.4f, 0.85f, 1.3f, 0.45f);
                    }

                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Empties the weapon
        /// </summary>
        private void EmptyWeapon()
        {
            QueueSound("empty");
            Weapons.BeginFireAnimation(WeaponAnimState.Recoil, 0.1f);
            Weapons.SetFireCooldown(0.18f);
        }

        /// <summary>
        /// Finishes the weapon shot using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <param name="cooldown">The cooldown</param>
        /// <param name="state">The state</param>
        /// <param name="animationTime">The animation time</param>
        /// <param name="recoilScale">The recoil scale</param>
        /// <param name="shakeBonus">The shake bonus</param>
        /// <param name="sound">The sound</param>
        /// <param name="preserveShotStats">The preserve shot stats</param>
        private void FinishWeaponShot(WeaponDefinition def, float cooldown, WeaponAnimState state, float animationTime,
            float recoilScale, float shakeBonus, string sound, bool preserveShotStats)
        {
            Weapons.SetFireCooldown(cooldown);
            Weapons.BeginFireAnimation(state, animationTime);
            Weapons.CurrentRuntime.LastFireAge = 0f;
            Player.AddRecoil(def.RecoilUp * recoilScale, (float)(_rng.NextDouble() * 2.0 - 1.0) * def.RecoilSide * (1f + recoilScale),
                def.Shake * (0.7f + shakeBonus));
            Effects.Screen.TriggerMuzzle();
            Effects.MuzzleFlash(Player.Position + Player.Forward * 0.45f, Player.EyeZ - 0.16f, true);
            Effects.Lighting.AddLight(Player.Position + Player.Forward * 1.15f, Player.EyeZ, 6.0f, 1f, 0.72f, 0.38f, 0.85f, 0.11f);
            QueueSound(sound);
            _ = preserveShotStats;
        }

        /// <summary>
        /// Fires the hitscan using the specified damage
        /// </summary>
        /// <param name="damage">The damage</param>
        /// <param name="pellets">The pellets</param>
        /// <param name="spreadDegrees">The spread degrees</param>
        /// <param name="range">The range</param>
        /// <param name="type">The type</param>
        /// <returns>The any hit</returns>
        public bool FireHitscan(float damage, int pellets, float spreadDegrees, float range, DamageType type)
        {
            if (Player == null || Map == null) return false;
            bool anyHit = false;
            bool anyKill = false;
            float spreadRadians = spreadDegrees * (float)Math.PI / 180f;
            float pitchTan = (float)Math.Tan(Player.EffectivePitch);
            for (int pellet = 0; pellet < pellets; pellet++)
            {
                float offset = pellets > 1 ? (float)(_rng.NextDouble() * 2.0 - 1.0) * spreadRadians * 0.5f :
                    (float)(_rng.NextDouble() * 2.0 - 1.0) * spreadRadians * 0.5f;
                Vec2 dir = Vec2.Rotate(Player.Forward, offset);
                RayTraceHit wall = Map.TraceRay(Player.Position, dir, range);
                float maxDist = wall.Hit ? wall.Distance : range;
                Enemy hitEnemy = null;
                float hitT = maxDist;
                for (int i = 0; i < Enemies.Enemies.Count; i++)
                {
                    Enemy e = Enemies.Enemies[i];
                    if (!e.IsAlive) continue;
                    Vec2 rel = e.Position - Player.Position;
                    float t = Vec2.Dot(rel, dir);
                    if (t <= 0.05f || t > maxDist) continue;
                    Vec2 closest = Player.Position + dir * t;
                    float perp = Vec2.Distance(closest, e.Position);
                    if (perp > e.Radius + 0.06f) continue;
                    float aimHeight = Player.EyeZ + pitchTan * t;
                    if (aimHeight < e.Z - 0.2f || aimHeight > e.Z + e.Height + 0.25f) continue;
                    if (t < hitT) { hitT = t; hitEnemy = e; }
                }

                if (hitEnemy != null)
                {
                    float aimHeight = Player.EyeZ + pitchTan * hitT;
                    bool weak = EnemyWeakPoints.IsWeakPointHit(hitEnemy, Player.Position, aimHeight, dir);
                    DamageResult result = DamageSystem.DamageEnemy(this, hitEnemy, new DamageInfo
                    {
                        Amount = damage, Type = type, Origin = Player.Position, Direction = dir, IsWeakPoint = weak, FromPlayer = true
                    });
                    if (result.Applied > 0f) { anyHit = true; Statistics.RecordProjectileHit(); }
                    if (result.Killed) anyKill = true;
                }
                else if (wall.Hit)
                {
                    float hz = Player.EyeZ + pitchTan * wall.Distance;
                    Effects.ImpactSpark(wall.Point, hz, new Color32(200, 215, 255));
                    Effects.Lighting.AddLight(wall.Point, hz, 1.8f, 0.75f, 0.85f, 1f, 0.5f, 0.12f);
                }
            }

            Statistics.RecordShot(anyHit);
            if (anyHit) Effects.Screen.TriggerHitMarker(anyKill);
            return anyHit;
        }

        /// <summary>
        /// Spawns the player projectile using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="direction">The direction</param>
        /// <param name="speed">The speed</param>
        /// <param name="damage">The damage</param>
        /// <param name="range">The range</param>
        /// <param name="type">The type</param>
        /// <param name="radius">The radius</param>
        /// <param name="explosiveRadius">The explosive radius</param>
        /// <param name="piercing">The piercing</param>
        /// <param name="homing">The homing</param>
        /// <param name="homingTargetId">The homing target id</param>
        /// <param name="remote">The remote</param>
        /// <returns>The </returns>
        private Projectile SpawnPlayerProjectile(ProjectileKind kind, Vec2 direction, float speed, float damage, float range,
            DamageType type, float radius, float explosiveRadius, bool piercing, bool homing, int homingTargetId, bool remote)
        {
            Vec2 dir = direction.LengthSquared > 0.0001f ? direction.Normalized : Player.Forward;
            Vec2 origin = Player.Position + dir * 0.48f;
            Projectile p = Projectiles.Spawn(kind, ProjectileOwner.Player, origin, Player.EyeZ - 0.12f, dir, speed, damage, range, type, radius);
            if (p == null) return null;
            p.ExplosiveRadius = explosiveRadius;
            p.Piercing = piercing;
            p.Homing = homing;
            p.HomingTargetId = homingTargetId;
            p.RemoteDetonable = remote;
            return p;
        }

        /// <summary>
        /// Finds the lock on target using the specified range
        /// </summary>
        /// <param name="range">The range</param>
        /// <returns>The best</returns>
        private Enemy FindLockOnTarget(float range)
        {
            Enemy best = null;
            float bestDot = 0.35f;
            for (int i = 0; i < Enemies.Enemies.Count; i++)
            {
                Enemy e = Enemies.Enemies[i];
                if (!e.IsAlive) continue;
                Vec2 delta = e.Position - Player.Position;
                float dist = delta.Length;
                if (dist > range || dist < 0.01f) continue;
                float dot = Vec2.Dot(delta / dist, Player.Forward);
                if (dot > bestDot && NavigationSystem.HasLineOfSight(Map, Player.Position, e.Position, range))
                {
                    bestDot = dot;
                    best = e;
                }
            }

            return best;
        }

        /// <summary>
        /// Tries the fire meat hook using the specified chain mod
        /// </summary>
        /// <param name="chainMod">The chain mod</param>
        /// <returns>The bool</returns>
        public bool TryFireMeatHook(bool chainMod)
        {
            if (MeatHookActive || Player == null || Map == null) return false;
            float range = chainMod ? 18f : 14f;
            Enemy bestEnemy = null;
            float bestEnemyDot = 0.83f;
            for (int i = 0; i < Enemies.Enemies.Count; i++)
            {
                Enemy e = Enemies.Enemies[i];
                if (!e.IsAlive) continue;
                Vec2 delta = e.Position - Player.Position;
                float dist = delta.Length;
                if (dist > range + e.Radius || dist < 0.3f) continue;
                float dot = Vec2.Dot(delta / dist, Player.Forward);
                if (dot < bestEnemyDot) continue;
                if (!NavigationSystem.HasLineOfSight(Map, Player.Position, e.Position, range + 1f)) continue;
                bestEnemyDot = dot;
                bestEnemy = e;
            }

            WorldFeature bestFeature = null;
            float bestFeatureDot = 0.78f;
            for (int i = 0; i < Map.Features.Count; i++)
            {
                WorldFeature f = Map.Features[i];
                if (!f.Active || (f.Kind != WorldFeatureKind.GrapplePoint && f.Kind != WorldFeatureKind.SwingBar)) continue;
                Vec2 delta = f.Position - Player.Position;
                float dist = delta.Length;
                if (dist > range || dist < 0.4f) continue;
                float dot = Vec2.Dot(delta / dist, Player.Forward);
                if (dot < bestFeatureDot) continue;
                if (!NavigationSystem.HasLineOfSight(Map, Player.Position, f.Position, range)) continue;
                bestFeatureDot = dot;
                bestFeature = f;
            }

            if (bestEnemy != null)
            {
                MeatHookEnemy = bestEnemy;
                MeatHookFeature = null;
                MeatHookActive = true;
                MeatHookTimer = chainMod ? 1.05f : 0.85f;
                DamageSystem.DamageEnemy(this, bestEnemy, new DamageInfo
                {
                    Amount = chainMod ? 24f : 16f, Type = DamageType.Bullet, Origin = Player.Position, Direction = Player.Forward, FromPlayer = true
                });
                if (!bestEnemy.IsAlive) { MeatHookEnemy = null; MeatHookActive = false; }
                QueueSound("dash");
                return true;
            }

            if (bestFeature != null)
            {
                MeatHookEnemy = null;
                MeatHookFeature = bestFeature;
                MeatHookActive = true;
                MeatHookTimer = 0.85f;
                QueueSound("dash");
                return true;
            }

            return false;
        }

        /// <summary>
        /// Updates the meat hook using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateMeatHook(float dt)
        {
            if (!MeatHookActive) return;
            MeatHookTimer -= dt;
            Vec2 target;
            if (MeatHookEnemy != null)
            {
                if (!MeatHookEnemy.IsAlive) { EndMeatHook(); return; }
                target = MeatHookEnemy.Position;
            }
            else if (MeatHookFeature != null)
            {
                target = MeatHookFeature.Position;
            }
            else
            {
                EndMeatHook();
                return;
            }

            Vec2 delta = target - Player.Position;
            float distance = delta.Length;
            if (MeatHookTimer <= 0f || distance <= 1.15f)
            {
                if (MeatHookFeature != null)
                {
                    Player.VelocityZ = Math.Max(Player.VelocityZ, 3.2f);
                    Player.OnGround = false;
                    Effects.Explosion(Player.Position, Player.Z + 0.4f, 0.8f, new Color32(255, 190, 90));
                }

                EndMeatHook();
                return;
            }

            Vec2 dir = delta / distance;
            Vec2 next = Player.Position + dir * (11.5f * dt);
            if (Map.IsPositionFree(next, Player.Radius * 0.88f)) Player.Position = next;
            else { EndMeatHook(); return; }
            Player.VelocityZ = Math.Max(Player.VelocityZ, 0.35f);
            Player.OnGround = false;
        }

        /// <summary>
        /// Ends the meat hook
        /// </summary>
        private void EndMeatHook()
        {
            MeatHookActive = false;
            MeatHookEnemy = null;
            MeatHookFeature = null;
            MeatHookTimer = 0f;
        }

        /// <summary>
        /// Handles the projectile impact using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="hitWall">The hit wall</param>
        /// <param name="enemy">The enemy</param>
        /// <param name="point">The point</param>
        public void HandleProjectileImpact(Projectile p, bool hitWall, Enemy enemy, Vec2 point)
        {
            if (p == null || !p.Active) return;
            bool fromPlayer = p.Owner == ProjectileOwner.Player;
            bool hitPlayer = false;
            if (!fromPlayer && enemy == null && Player != null && !Player.IsDead)
            {
                float dist = Vec2.Distance(p.Position, Player.Position);
                hitPlayer = dist <= Player.Radius + p.Radius + 0.28f && p.Z >= Player.Z - 0.3f && p.Z <= Player.Z + GameConfig.PlayerHeight + 0.3f;
            }

            if (p.ExplosiveRadius > 0f)
            {
                if (fromPlayer || enemy != null || hitWall || hitPlayer)
                {
                    Color32 color = p.Kind == ProjectileKind.EnemyFire ? new Color32(255, 120, 48) :
                        p.Kind == ProjectileKind.MicroMissile ? new Color32(255, 196, 90) :
                        p.Kind == ProjectileKind.AbyssalCannon ? new Color32(178, 92, 255) : new Color32(255, 154, 62);
                    HandleExplosion(p.Position, p.Z, p.ExplosiveRadius, p.Damage, p.DamageType, fromPlayer, color);
                }

                Projectiles.Deactivate(p);
                return;
            }

            if (fromPlayer && enemy != null)
            {
                bool weak = EnemyWeakPoints.IsWeakPointHit(enemy, p.Position, p.Z, p.Direction);
                DamageResult result = DamageSystem.DamageEnemy(this, enemy, new DamageInfo
                {
                    Amount = p.Damage, Type = p.DamageType, Origin = p.Position, Direction = p.Direction, IsWeakPoint = weak, FromPlayer = true
                });
                if (result.Applied > 0f) Statistics.RecordProjectileHit();
                Effects.Screen.TriggerHitMarker(result.Killed);
                if (!p.Piercing || result.Killed) Projectiles.Deactivate(p);
                return;
            }

            if (!fromPlayer && hitPlayer)
            {
                DamageSystem.DamagePlayer(this, p.Damage, p.DamageType, p.Position);
                Effects.ImpactSpark(p.Position, p.Z, new Color32(255, 120, 70));
                Projectiles.Deactivate(p);
                return;
            }

            if (hitWall)
            {
                Effects.ImpactSpark(point, p.Z, p.Kind == ProjectileKind.EnemyFire ? new Color32(255, 140, 70) : new Color32(160, 210, 255));
                QueueSound("impact");
            }

            Projectiles.Deactivate(p);
        }

        /// <summary>
        /// Handles the explosion using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="radius">The radius</param>
        /// <param name="damage">The damage</param>
        /// <param name="type">The type</param>
        /// <param name="fromPlayer">The from player</param>
        /// <param name="color">The color</param>
        public void HandleExplosion(Vec2 position, float z, float radius, float damage, DamageType type, bool fromPlayer, Color32 color)
        {
            DamageSystem.Explode(this, position, z, radius, damage, fromPlayer, type);
            Effects.Explosion(position, z, radius, color);
            float dist = Vec2.Distance(Player.Position, position);
            if (fromPlayer) Player.AddShake(GameConfig.Clamp(0.35f + radius * 0.08f - dist * 0.015f, 0.12f, 0.85f));
            QueueSound("explosion");
        }

        /// <summary>
        /// Tries the interact
        /// </summary>
        /// <returns>The bool</returns>
        public bool TryInteract()
        {
            if (Screen != GameScreen.Playing || Player.IsDead || Level == null) return false;
            if (Glory.TryStart(this)) return true;
            WorldMap map = Level.Map;
            WorldFeature bestSecret = null;
            float bestDist = GameConfig.InteractRange;
            for (int i = 0; i < map.Features.Count; i++)
            {
                WorldFeature f = map.Features[i];
                if (f.Kind != WorldFeatureKind.Secret || f.Collected) continue;
                float d = Vec2.Distance(Player.Position, f.Position);
                if (d <= bestDist) { bestDist = d; bestSecret = f; }
            }

            if (bestSecret != null)
            {
                bestSecret.Collected = true;
                Statistics.RecordSecret();
                Resources.AddAmmo(28f);
                Resources.AddFuel(22f);
                Resources.AddArmor(18f);
                ShowNotification("SECRET FOUND  //  " + bestSecret.Label + "  +RESOURCES", NotificationSeverity.Positive, 2.8f);
                QueueSound("pickup");
                Effects.Screen.TriggerPickupFlash(0.85f);
                Effects.ArmorSpark(bestSecret.Position, 0.7f);
                return true;
            }

            if (Level.ExitPortal != null && Level.ExitPortal.Active &&
                Vec2.Distance(Player.Position, Level.ExitPortal.Position) <= GameConfig.InteractRange)
            {
                CompleteLevel();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Updates the pickups
        /// </summary>
        private void UpdatePickups()
        {
            if (Level == null || Player.IsDead) return;
            WorldMap map = Level.Map;
            for (int i = 0; i < map.Pickups.Count; i++)
            {
                PickupEntity p = map.Pickups[i];
                if (!p.Active) continue;
                if (Vec2.Distance(Player.Position, p.Position) > GameConfig.PickupRange) continue;
                if (Resources.ApplyPickup(p.Kind, p.Amount))
                {
                    p.Active = false;
                    Statistics.RecordPickup();
                    QueueSound("pickup");
                    Effects.Screen.TriggerPickupFlash();
                    Effects.ArmorSpark(p.Position, 0.5f);
                }
            }
        }

        /// <summary>
        /// Updates the features using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateFeatures(float dt)
        {
            if (Level == null || Player.IsDead) return;
            WorldMap map = Level.Map;
            for (int i = 0; i < map.Features.Count; i++)
            {
                WorldFeature f = map.Features[i];
                if (f.Timer > 0f) f.Timer = Math.Max(0f, f.Timer - dt);
                if (f.Kind == WorldFeatureKind.JumpPad && f.Active && f.Timer <= 0f && Player.OnGround &&
                    Player.Z < 0.36f && Vec2.Distance(Player.Position, f.Position) <= f.Radius)
                {
                    f.Timer = 1.1f;
                    Player.VelocityZ = 6.2f;
                    Player.OnGround = false;
                    Player.JumpsUsed = 1;
                    QueueSound("jump");
                    Effects.Screen.TriggerPickupFlash(0.25f);
                    Effects.ArmorSpark(f.Position, 0.3f);
                }
            }

            if (Level.ExitPortal != null && Level.ExitPortal.Active)
            {
                float d = Vec2.Distance(Player.Position, Level.ExitPortal.Position);
                if (d < Level.ExitPortal.Radius + 0.25f) CompleteLevel();
            }
        }

        /// <summary>
        /// Ons the enemy killed using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="info">The info</param>
        public void OnEnemyKilled(Enemy enemy, DamageInfo info)
        {
            if (enemy == null) return;
            DamageType type = info != null ? info.Type : DamageType.Bullet;
            Statistics.RecordKill(enemy, type);
            Effects.Screen.TriggerHitMarker(true);
            Player.AddShake(enemy.IsBoss ? 0.7f : 0.12f);
            QueueSound(enemy.IsBoss ? "boss_roar" : "enemy_death");
            CombatDirector.ReleaseAttackToken(enemy);
            if (MeatHookEnemy == enemy) EndMeatHook();
            if (enemy.WasBurning || enemy.BurnTimer > 0f)
            {
                Resources.AddArmor(4f);
                Effects.ArmorSpark(enemy.Position, enemy.Z + enemy.Height * 0.45f);
            }

            Effects.BloodSplash(enemy.Position, enemy.Z + enemy.Height * 0.55f,
                enemy.IsBoss ? new Color32(255, 72, 42) : new Color32(170, 24, 28));
            if (enemy.IsBoss)
            {
                Effects.Explosion(enemy.Position, enemy.Z + enemy.Height * 0.45f, 5.5f, new Color32(255, 120, 50));
                Effects.Explosion(enemy.Position + new Vec2(0.6f, 0.2f), enemy.Z + enemy.Height * 0.3f, 3.2f,
                    new Color32(255, 86, 38));
                QueueSound("explosion");
                Effects.Screen.TriggerGloryFlash();
                Statistics.RecordEvent("BOSS_DEFEATED");
            }
            else if (Level != null && Map != null && Statistics.Kills % 2 == 0)
            {
                PickupKind kind = (Statistics.Kills / 2) % 3 == 0 ? PickupKind.Health : (Statistics.Kills / 2) % 3 == 1 ? PickupKind.Ammo : PickupKind.Armor;
                Map.AddPickup(kind, enemy.Position.X, enemy.Position.Y, kind == PickupKind.Ammo ? 24f : 18f);
                Level.TotalPickups++;
            }
        }

        /// <summary>
        /// Ons the arena cleared using the specified arena
        /// </summary>
        /// <param name="arena">The arena</param>
        public void OnArenaCleared(ArenaDefinition arena)
        {
            Resources.AddAmmo(20f);
            Resources.AddFuel(14f);
            Resources.AddGrenades(1);
            Statistics.RecordEvent("ARENA_CLEARED");
            SaveCheckpoint(false);
        }

        /// <summary>
        /// Ons the player died
        /// </summary>
        public void OnPlayerDied()
        {
            Statistics.RecordDeath();
            _deathTimer = 0f;
            Flamethrower.SetHeld(false);
            EndMeatHook();
            PrimaryFireHeld = false;
            AltFireHeld = false;
            QueueSound("game_over");
            ShowNotification("PROTOCOL FAILURE  //  YOU DIED", NotificationSeverity.Danger, 4f);
        }
    }
}
