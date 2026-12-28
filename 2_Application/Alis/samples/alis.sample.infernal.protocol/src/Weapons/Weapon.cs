// --------------------------------------------------------------------------
//  File: Weapon.cs
//  Alis: INFERNAL PROTOCOL - weapon definitions, mods and foreground animation state
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    public sealed class WeaponDefinition
    {
        public WeaponId Id;
        public string Name = string.Empty;
        public string ShortName = string.Empty;
        public string SpriteSheet = string.Empty;
        public int MagazineSize = 8;
        public float ReloadTime = 1.1f;
        public float FireInterval = 0.25f;
        public float Damage = 10f;
        public int Pellets = 1;
        public float SpreadDegrees;
        public bool IsHitscan = true;
        public ProjectileKind ProjectileKind = ProjectileKind.Plasma;
        public float ProjectileSpeed = 20f;
        public float ExplosiveRadius;
        public float Range = 28f;
        public float RecoilUp = 0.02f;
        public float RecoilSide = 0.005f;
        public float Shake = 0.22f;
        public bool AutoFire;
        public string Mod0Name = string.Empty;
        public string Mod1Name = string.Empty;
        public string FireSound = "shotgun";
        public string AltSound = "plasma";
        public float Mod0Damage = 1f;
        public float Mod1Damage = 1f;
    }

    public sealed class WeaponRuntime
    {
        public WeaponId Id;
        public WeaponAnimState State = WeaponAnimState.Idle;
        public float StateTime;
        public float StateDuration;
        public float FireCooldown;
        public float ReloadTime;
        public int MagazineAmmo;
        public float ShieldTimer;
        public bool ShieldActive;
        public float SpinUp;
        public float Heat;
        public float LastFireAge = 99f;
        public int ShotsFired;
        public bool ReloadFinishedThisFrame;
        public bool EquipFinishedThisFrame;

        public float StateProgress => StateDuration <= 0.0001f ? 1f : GameConfig.Clamp(StateTime / StateDuration, 0f, 1f);
        public int FrameIndex
        {
            get
            {
                switch (State)
                {
                    case WeaponAnimState.Firing:
                    case WeaponAnimState.Recoil:
                        return 1;
                    case WeaponAnimState.Reloading:
                    case WeaponAnimState.AltFire:
                        return 2;
                    case WeaponAnimState.Equipping:
                    case WeaponAnimState.Unequipping:
                    case WeaponAnimState.Special:
                        return 3;
                    default:
                        return 0;
                }
            }
        }
    }

    public static class WeaponCatalog
    {
        private static readonly List<WeaponDefinition> Defs = Build();

        public static IReadOnlyList<WeaponDefinition> All => Defs;
        public static int Count => Defs.Count;

        public static WeaponDefinition Get(WeaponId id)
        {
            return Defs[(int)id];
        }

        private static List<WeaponDefinition> Build()
        {
            List<WeaponDefinition> list = new List<WeaponDefinition>();
            list.Add(new WeaponDefinition
            {
                Id = WeaponId.CombatShotgun, Name = "COMBAT SHOTGUN", ShortName = "SHOTGUN", SpriteSheet = "Weapons/combat_shotgun.bmp",
                MagazineSize = 8, ReloadTime = 1.05f, FireInterval = 0.62f, Damage = 13f, Pellets = 8, SpreadDegrees = 9f,
                IsHitscan = true, Range = 22f, RecoilUp = 0.032f, RecoilSide = 0.008f, Shake = 0.32f, Mod0Damage = 1f, Mod1Damage = 0.85f,
                Mod0Name = "EXPLOSIVE GRENADE", Mod1Name = "AUTO FIRE", FireSound = "shotgun", AltSound = "rocket"
            });
            list.Add(new WeaponDefinition
            {
                Id = WeaponId.HeavyAssaultRifle, Name = "HEAVY ASSAULT RIFLE", ShortName = "ASSAULT RIFLE", SpriteSheet = "Weapons/heavy_assault_rifle.bmp",
                MagazineSize = 36, ReloadTime = 1.2f, FireInterval = 0.095f, Damage = 8f, Pellets = 1, SpreadDegrees = 1.3f,
                IsHitscan = true, Range = 32f, RecoilUp = 0.009f, RecoilSide = 0.003f, Shake = 0.11f, AutoFire = true,
                Mod0Damage = 5f, Mod1Damage = 0.85f, Mod0Name = "PRECISION BOLT", Mod1Name = "MICRO MISSILES",
                FireSound = "rifle", AltSound = "ballista"
            });
            list.Add(new WeaponDefinition
            {
                Id = WeaponId.PlasmaRifle, Name = "PLASMA RIFLE", ShortName = "PLASMA", SpriteSheet = "Weapons/plasma_rifle.bmp",
                MagazineSize = 40, ReloadTime = 1.15f, FireInterval = 0.085f, Damage = 9f, Pellets = 1, SpreadDegrees = 0.5f,
                IsHitscan = false, ProjectileKind = ProjectileKind.Plasma, ProjectileSpeed = 27f, Range = 30f,
                RecoilUp = 0.006f, RecoilSide = 0.002f, Shake = 0.09f, AutoFire = true, Mod0Damage = 1.6f, Mod1Damage = 1f,
                Mod0Name = "HEAT BLAST", Mod1Name = "ENERGY SHIELD", FireSound = "plasma", AltSound = "plasma"
            });
            list.Add(new WeaponDefinition
            {
                Id = WeaponId.RocketLauncher, Name = "ROCKET LAUNCHER", ShortName = "ROCKET", SpriteSheet = "Weapons/rocket_launcher.bmp",
                MagazineSize = 5, ReloadTime = 1.45f, FireInterval = 0.85f, Damage = 65f, Pellets = 1, SpreadDegrees = 0.2f,
                IsHitscan = false, ProjectileKind = ProjectileKind.Rocket, ProjectileSpeed = 15f, ExplosiveRadius = 2.8f,
                Range = 34f, RecoilUp = 0.03f, RecoilSide = 0.005f, Shake = 0.38f, Mod0Damage = 1f, Mod1Damage = 1f,
                Mod0Name = "REMOTE DETONATION", Mod1Name = "LOCK-ON BURST", FireSound = "rocket", AltSound = "rocket"
            });
            list.Add(new WeaponDefinition
            {
                Id = WeaponId.SuperShotgun, Name = "SUPER SHOTGUN", ShortName = "SUPER SHOTGUN", SpriteSheet = "Weapons/super_shotgun.bmp",
                MagazineSize = 2, ReloadTime = 1.55f, FireInterval = 0.82f, Damage = 18f, Pellets = 12, SpreadDegrees = 7f,
                IsHitscan = true, Range = 17f, RecoilUp = 0.052f, RecoilSide = 0.012f, Shake = 0.55f, Mod0Damage = 1f, Mod1Damage = 1f,
                Mod0Name = "MEAT HOOK", Mod1Name = "CHAIN HOOK", FireSound = "super_shotgun", AltSound = "dash"
            });
            list.Add(new WeaponDefinition
            {
                Id = WeaponId.Ballista, Name = "BALLISTA", ShortName = "BALLISTA", SpriteSheet = "Weapons/ballista.bmp",
                MagazineSize = 6, ReloadTime = 1.35f, FireInterval = 1.05f, Damage = 95f, Pellets = 1, SpreadDegrees = 0f,
                IsHitscan = false, ProjectileKind = ProjectileKind.Ballista, ProjectileSpeed = 52f, Range = 42f,
                RecoilUp = 0.035f, RecoilSide = 0.004f, Shake = 0.42f, Mod0Damage = 2.2f, Mod1Damage = 1.35f,
                Mod0Name = "DESTROYER BLADE", Mod1Name = "HEAVY BOLT", FireSound = "ballista", AltSound = "ballista"
            });
            list.Add(new WeaponDefinition
            {
                Id = WeaponId.Chaingun, Name = "CHAINGUN", ShortName = "CHAINGUN", SpriteSheet = "Weapons/chaingun.bmp",
                MagazineSize = 80, ReloadTime = 1.65f, FireInterval = 0.055f, Damage = 6.5f, Pellets = 1, SpreadDegrees = 2.1f,
                IsHitscan = true, Range = 28f, RecoilUp = 0.007f, RecoilSide = 0.004f, Shake = 0.13f, AutoFire = true,
                Mod0Damage = 0.75f, Mod1Damage = 1.15f, Mod0Name = "GUN SHIELD", Mod1Name = "MOBILE TURRET",
                FireSound = "chaingun", AltSound = "chaingun"
            });
            list.Add(new WeaponDefinition
            {
                Id = WeaponId.AbyssalCannon, Name = "ABYSSAL CANNON", ShortName = "ABYSSAL", SpriteSheet = "Weapons/abyssal_cannon.bmp",
                MagazineSize = 2, ReloadTime = 2.2f, FireInterval = 1.4f, Damage = 240f, Pellets = 1, SpreadDegrees = 0f,
                IsHitscan = false, ProjectileKind = ProjectileKind.AbyssalCannon, ProjectileSpeed = 19f, ExplosiveRadius = 5.2f,
                Range = 40f, RecoilUp = 0.06f, RecoilSide = 0.015f, Shake = 0.85f, Mod0Damage = 1.1f, Mod1Damage = 1.35f,
                Mod0Name = "SINGULARITY BLAST", Mod1Name = "VOID OVERCHARGE", FireSound = "cannon", AltSound = "cannon"
            });
            return list;
        }
    }

    public sealed class WeaponManager
    {
        private readonly WeaponRuntime[] _runtimes = new WeaponRuntime[GameConfig.WeaponCount];
        public WeaponId Current { get; private set; } = WeaponId.CombatShotgun;
        public WeaponId Previous { get; private set; } = WeaponId.CombatShotgun;
        public bool ReloadFinishedThisFrame { get; private set; }
        public bool EquipFinishedThisFrame { get; private set; }
        public bool IsSwitching => CurrentRuntime.State == WeaponAnimState.Equipping || CurrentRuntime.State == WeaponAnimState.Unequipping;
        public bool IsReloading => CurrentRuntime.State == WeaponAnimState.Reloading;
        public bool ShieldActive => CurrentRuntime.ShieldActive && CurrentRuntime.ShieldTimer > 0f;
        public float ShieldTimer => CurrentRuntime.ShieldTimer;
        public WeaponRuntime CurrentRuntime => _runtimes[(int)Current];
        public WeaponRuntime Runtime(WeaponId id) => _runtimes[(int)id];
        public WeaponDefinition Definition => WeaponCatalog.Get(Current);
        public int FrameIndex => CurrentRuntime.FrameIndex;
        public WeaponAnimState AnimState => CurrentRuntime.State;

        public WeaponManager()
        {
            for (int i = 0; i < GameConfig.WeaponCount; i++)
            {
                _runtimes[i] = new WeaponRuntime { Id = (WeaponId)i };
            }
            RefillAllMagazines();
        }

        public void Reset(PlayerResources resources)
        {
            Current = WeaponId.CombatShotgun;
            Previous = WeaponId.CombatShotgun;
            for (int i = 0; i < GameConfig.WeaponCount; i++)
            {
                WeaponRuntime r = _runtimes[i];
                r.State = WeaponAnimState.Idle;
                r.StateTime = 0f;
                r.StateDuration = 0f;
                r.FireCooldown = 0f;
                r.ShieldTimer = 0f;
                r.ShieldActive = false;
                r.SpinUp = 0f;
                r.Heat = 0f;
                r.LastFireAge = 99f;
                r.ShotsFired = 0;
                r.ReloadTime = 0f;
            }
            RefillAllMagazines();
            if (resources != null && !resources.HasWeapon(Current))
            {
                for (int i = 0; i < GameConfig.WeaponCount; i++)
                {
                    if (resources.HasWeapon((WeaponId)i)) { Current = (WeaponId)i; break; }
                }
            }
        }

        public void RestoreWeapon(PlayerResources resources, WeaponId current, WeaponId previous)
        {
            if (resources == null || !resources.HasWeapon(current)) current = WeaponId.CombatShotgun;
            Current = current;
            Previous = resources != null && resources.HasWeapon(previous) ? previous : current;
            for (int i = 0; i < _runtimes.Length; i++)
            {
                _runtimes[i].State = WeaponAnimState.Idle;
                _runtimes[i].StateTime = 0f;
                _runtimes[i].StateDuration = 0f;
                _runtimes[i].FireCooldown = 0f;
                _runtimes[i].ShieldActive = false;
                _runtimes[i].ShieldTimer = 0f;
            }
        }

        public void RefillAllMagazines()
        {
            for (int i = 0; i < GameConfig.WeaponCount; i++)
            {
                _runtimes[i].MagazineAmmo = WeaponCatalog.Get((WeaponId)i).MagazineSize;
            }
        }

        public void SetMagazine(WeaponId id, int ammo)
        {
            WeaponRuntime r = _runtimes[(int)id];
            r.MagazineAmmo = GameConfig.ClampInt(ammo, 0, WeaponCatalog.Get(id).MagazineSize);
        }

        public bool SwitchTo(PlayerResources resources, WeaponId id, bool instant = false)
        {
            if (resources == null || !resources.HasWeapon(id)) return false;
            if (id == Current && !instant) return false;
            WeaponRuntime current = CurrentRuntime;
            if (!instant && current.State != WeaponAnimState.Idle && current.State != WeaponAnimState.Recoil && current.State != WeaponAnimState.Firing) return false;
            Previous = Current;
            Current = id;
            WeaponRuntime next = CurrentRuntime;
            if (instant)
            {
                next.State = WeaponAnimState.Idle;
                next.StateTime = 0f;
                next.StateDuration = 0f;
            }
            else
            {
                next.State = WeaponAnimState.Equipping;
                next.StateTime = 0f;
                next.StateDuration = 0.26f;
                next.ReloadTime = 0f;
            }
            return true;
        }

        public bool SwitchPrevious(PlayerResources resources)
        {
            if (Previous == Current) return false;
            return SwitchTo(resources, Previous);
        }

        public bool SelectSlot(PlayerResources resources, int slot)
        {
            if (slot < 0 || slot >= GameConfig.WeaponCount) return false;
            return SwitchTo(resources, (WeaponId)slot);
        }

        public bool BeginReload(PlayerResources resources)
        {
            WeaponRuntime runtime = CurrentRuntime;
            WeaponDefinition def = Definition;
            if (resources == null) return false;
            if (runtime.State == WeaponAnimState.Reloading || runtime.State == WeaponAnimState.Equipping ||
                runtime.State == WeaponAnimState.Unequipping) return false;
            if (runtime.MagazineAmmo >= def.MagazineSize || resources.Ammo <= 0f) return false;
            runtime.State = WeaponAnimState.Reloading;
            runtime.StateTime = 0f;
            runtime.StateDuration = def.ReloadTime;
            runtime.ReloadTime = def.ReloadTime;
            if (CurrentRuntime.ShieldActive) { CurrentRuntime.ShieldActive = false; CurrentRuntime.ShieldTimer = 0f; }
            return true;
        }

        public void CancelReload()
        {
            if (CurrentRuntime.State == WeaponAnimState.Reloading)
            {
                CurrentRuntime.State = WeaponAnimState.Idle;
                CurrentRuntime.StateTime = 0f;
                CurrentRuntime.StateDuration = 0f;
            }
        }

        public void BeginFireAnimation(WeaponAnimState state, float duration)
        {
            WeaponRuntime r = CurrentRuntime;
            r.State = state;
            r.StateTime = 0f;
            r.StateDuration = duration;
        }

        public void SetFireCooldown(float seconds)
        {
            CurrentRuntime.FireCooldown = Math.Max(0f, seconds);
        }

        public bool ConsumeMagazine(int amount = 1)
        {
            WeaponRuntime r = CurrentRuntime;
            if (r.MagazineAmmo < amount) return false;
            r.MagazineAmmo -= amount;
            r.ShotsFired++;
            return true;
        }

        public void SetShield(float seconds)
        {
            CurrentRuntime.ShieldActive = true;
            CurrentRuntime.ShieldTimer = Math.Max(0f, seconds);
        }

        public void Update(float dt, PlayerResources resources)
        {
            ReloadFinishedThisFrame = false;
            EquipFinishedThisFrame = false;
            if (dt <= 0f) return;
            for (int i = 0; i < _runtimes.Length; i++)
            {
                WeaponRuntime r = _runtimes[i];
                if (r.FireCooldown > 0f) r.FireCooldown = Math.Max(0f, r.FireCooldown - dt);
                r.LastFireAge += dt;
                if (r.ShieldTimer > 0f)
                {
                    r.ShieldTimer = Math.Max(0f, r.ShieldTimer - dt);
                    if (r.ShieldTimer <= 0f) r.ShieldActive = false;
                }
            }

            WeaponRuntime cur = CurrentRuntime;
            if (cur.State != WeaponAnimState.Idle)
            {
                cur.StateTime += dt;
                if (cur.State == WeaponAnimState.Reloading)
                {
                    if (cur.StateTime >= cur.StateDuration)
                    {
                        FinishReload(resources);
                    }
                }
                else if (cur.State == WeaponAnimState.Equipping)
                {
                    if (cur.StateTime >= cur.StateDuration)
                    {
                        cur.State = WeaponAnimState.Idle;
                        cur.StateTime = 0f;
                        cur.StateDuration = 0f;
                        EquipFinishedThisFrame = true;
                    }
                }
                else if (cur.State == WeaponAnimState.Unequipping)
                {
                    if (cur.StateTime >= cur.StateDuration)
                    {
                        cur.State = WeaponAnimState.Idle;
                        cur.StateTime = 0f;
                        cur.StateDuration = 0f;
                    }
                }
                else if (cur.State == WeaponAnimState.Firing || cur.State == WeaponAnimState.AltFire ||
                         cur.State == WeaponAnimState.Special)
                {
                    if (cur.StateTime >= cur.StateDuration)
                    {
                        cur.State = WeaponAnimState.Recoil;
                        cur.StateTime = 0f;
                        cur.StateDuration = Math.Min(0.16f, cur.StateDuration);
                    }
                }
                else if (cur.State == WeaponAnimState.Recoil)
                {
                    if (cur.StateTime >= cur.StateDuration)
                    {
                        cur.State = WeaponAnimState.Idle;
                        cur.StateTime = 0f;
                        cur.StateDuration = 0f;
                    }
                }
            }

            WeaponDefinition def = Definition;
            if (Current == WeaponId.Chaingun && cur.State == WeaponAnimState.Firing)
            {
                cur.SpinUp = Math.Min(1f, cur.SpinUp + dt * 4f);
            }
            else
            {
                cur.SpinUp = Math.Max(0f, cur.SpinUp - dt * 2.4f);
            }
            _ = def;
        }

        private void FinishReload(PlayerResources resources)
        {
            WeaponRuntime cur = CurrentRuntime;
            WeaponDefinition def = Definition;
            int needed = def.MagazineSize - cur.MagazineAmmo;
            int available = resources != null ? (int)Math.Floor(resources.Ammo + 0.0001f) : 0;
            int transfer = Math.Min(needed, available);
            if (transfer > 0 && resources != null)
            {
                resources.ConsumeAmmo(transfer);
                cur.MagazineAmmo += transfer;
            }
            cur.State = WeaponAnimState.Idle;
            cur.StateTime = 0f;
            cur.StateDuration = 0f;
            cur.ReloadTime = 0f;
            if (transfer > 0) ReloadFinishedThisFrame = true;
        }
    }
}
