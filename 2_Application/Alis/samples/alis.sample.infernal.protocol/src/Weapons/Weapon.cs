// --------------------------------------------------------------------------
//  File: Weapon.cs
//  Alis: INFERNAL PROTOCOL - weapon definitions, mods and foreground animation state
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The weapon definition class
    /// </summary>
    public sealed class WeaponDefinition
    {
        /// <summary>
        /// The id
        /// </summary>
        public WeaponId Id;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ShortName = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string SpriteSheet = string.Empty;
        /// <summary>
        /// The magazine size
        /// </summary>
        public int MagazineSize = 8;
        /// <summary>
        /// The reload time
        /// </summary>
        public float ReloadTime = 1.1f;
        /// <summary>
        /// The fire interval
        /// </summary>
        public float FireInterval = 0.25f;
        /// <summary>
        /// The damage
        /// </summary>
        public float Damage = 10f;
        /// <summary>
        /// The pellets
        /// </summary>
        public int Pellets = 1;
        /// <summary>
        /// The spread degrees
        /// </summary>
        public float SpreadDegrees;
        /// <summary>
        /// The is hitscan
        /// </summary>
        public bool IsHitscan = true;
        /// <summary>
        /// The plasma
        /// </summary>
        public ProjectileKind ProjectileKind = ProjectileKind.Plasma;
        /// <summary>
        /// The projectile speed
        /// </summary>
        public float ProjectileSpeed = 20f;
        /// <summary>
        /// The explosive radius
        /// </summary>
        public float ExplosiveRadius;
        /// <summary>
        /// The range
        /// </summary>
        public float Range = 28f;
        /// <summary>
        /// The recoil up
        /// </summary>
        public float RecoilUp = 0.02f;
        /// <summary>
        /// The recoil side
        /// </summary>
        public float RecoilSide = 0.005f;
        /// <summary>
        /// The shake
        /// </summary>
        public float Shake = 0.22f;
        /// <summary>
        /// The auto fire
        /// </summary>
        public bool AutoFire;
        /// <summary>
        /// The empty
        /// </summary>
        public string Mod0Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Mod1Name = string.Empty;
        /// <summary>
        /// The fire sound
        /// </summary>
        public string FireSound = "shotgun";
        /// <summary>
        /// The alt sound
        /// </summary>
        public string AltSound = "plasma";
        /// <summary>
        /// The mod damage
        /// </summary>
        public float Mod0Damage = 1f;
        /// <summary>
        /// The mod damage
        /// </summary>
        public float Mod1Damage = 1f;
    }

    /// <summary>
    /// The weapon runtime class
    /// </summary>
    public sealed class WeaponRuntime
    {
        /// <summary>
        /// The id
        /// </summary>
        public WeaponId Id;
        /// <summary>
        /// The idle
        /// </summary>
        public WeaponAnimState State = WeaponAnimState.Idle;
        /// <summary>
        /// The state time
        /// </summary>
        public float StateTime;
        /// <summary>
        /// The state duration
        /// </summary>
        public float StateDuration;
        /// <summary>
        /// The fire cooldown
        /// </summary>
        public float FireCooldown;
        /// <summary>
        /// The reload time
        /// </summary>
        public float ReloadTime;
        /// <summary>
        /// The magazine ammo
        /// </summary>
        public int MagazineAmmo;
        /// <summary>
        /// The shield timer
        /// </summary>
        public float ShieldTimer;
        /// <summary>
        /// The shield active
        /// </summary>
        public bool ShieldActive;
        /// <summary>
        /// The spin up
        /// </summary>
        public float SpinUp;
        /// <summary>
        /// The heat
        /// </summary>
        public float Heat;
        /// <summary>
        /// The last fire age
        /// </summary>
        public float LastFireAge = 99f;
        /// <summary>
        /// The shots fired
        /// </summary>
        public int ShotsFired;
        /// <summary>
        /// The reload finished this frame
        /// </summary>
        public bool ReloadFinishedThisFrame;
        /// <summary>
        /// The equip finished this frame
        /// </summary>
        public bool EquipFinishedThisFrame;

        /// <summary>
        /// Gets the value of the state progress
        /// </summary>
        public float StateProgress => StateDuration <= 0.0001f ? 1f : GameConfig.Clamp(StateTime / StateDuration, 0f, 1f);
        /// <summary>
        /// Gets the value of the frame index
        /// </summary>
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

    /// <summary>
    /// The weapon catalog class
    /// </summary>
    public static class WeaponCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly List<WeaponDefinition> Defs = Build();

        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<WeaponDefinition> All => Defs;
        /// <summary>
        /// Gets the value of the count
        /// </summary>
        public static int Count => Defs.Count;

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The weapon definition</returns>
        public static WeaponDefinition Get(WeaponId id)
        {
            return Defs[(int)id];
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The list</returns>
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

    /// <summary>
    /// The weapon manager class
    /// </summary>
    public sealed class WeaponManager
    {
        /// <summary>
        /// The weapon count
        /// </summary>
        private readonly WeaponRuntime[] _runtimes = new WeaponRuntime[GameConfig.WeaponCount];
        /// <summary>
        /// Gets or sets the value of the current
        /// </summary>
        public WeaponId Current { get; private set; } = WeaponId.CombatShotgun;
        /// <summary>
        /// Gets or sets the value of the previous
        /// </summary>
        public WeaponId Previous { get; private set; } = WeaponId.CombatShotgun;
        /// <summary>
        /// Gets or sets the value of the reload finished this frame
        /// </summary>
        public bool ReloadFinishedThisFrame { get; private set; }
        /// <summary>
        /// Gets or sets the value of the equip finished this frame
        /// </summary>
        public bool EquipFinishedThisFrame { get; private set; }
        /// <summary>
        /// Gets the value of the is switching
        /// </summary>
        public bool IsSwitching => CurrentRuntime.State == WeaponAnimState.Equipping || CurrentRuntime.State == WeaponAnimState.Unequipping;
        /// <summary>
        /// Gets the value of the is reloading
        /// </summary>
        public bool IsReloading => CurrentRuntime.State == WeaponAnimState.Reloading;
        /// <summary>
        /// Gets the value of the shield active
        /// </summary>
        public bool ShieldActive => CurrentRuntime.ShieldActive && CurrentRuntime.ShieldTimer > 0f;
        /// <summary>
        /// Gets the value of the shield timer
        /// </summary>
        public float ShieldTimer => CurrentRuntime.ShieldTimer;
        /// <summary>
        /// Gets the value of the current runtime
        /// </summary>
        public WeaponRuntime CurrentRuntime => _runtimes[(int)Current];
        /// <summary>
        /// Runtimes the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The weapon runtime</returns>
        public WeaponRuntime Runtime(WeaponId id) => _runtimes[(int)id];
        /// <summary>
        /// Gets the value of the definition
        /// </summary>
        public WeaponDefinition Definition => WeaponCatalog.Get(Current);
        /// <summary>
        /// Gets the value of the frame index
        /// </summary>
        public int FrameIndex => CurrentRuntime.FrameIndex;
        /// <summary>
        /// Gets the value of the anim state
        /// </summary>
        public WeaponAnimState AnimState => CurrentRuntime.State;

        /// <summary>
        /// Initializes a new instance of the <see cref="WeaponManager"/> class
        /// </summary>
        public WeaponManager()
        {
            for (int i = 0; i < GameConfig.WeaponCount; i++)
            {
                _runtimes[i] = new WeaponRuntime { Id = (WeaponId)i };
            }
            RefillAllMagazines();
        }

        /// <summary>
        /// Resets the resources
        /// </summary>
        /// <param name="resources">The resources</param>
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

        /// <summary>
        /// Restores the weapon using the specified resources
        /// </summary>
        /// <param name="resources">The resources</param>
        /// <param name="current">The current</param>
        /// <param name="previous">The previous</param>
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

        /// <summary>
        /// Refills the all magazines
        /// </summary>
        public void RefillAllMagazines()
        {
            for (int i = 0; i < GameConfig.WeaponCount; i++)
            {
                _runtimes[i].MagazineAmmo = WeaponCatalog.Get((WeaponId)i).MagazineSize;
            }
        }

        /// <summary>
        /// Sets the magazine using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="ammo">The ammo</param>
        public void SetMagazine(WeaponId id, int ammo)
        {
            WeaponRuntime r = _runtimes[(int)id];
            r.MagazineAmmo = GameConfig.ClampInt(ammo, 0, WeaponCatalog.Get(id).MagazineSize);
        }

        /// <summary>
        /// Switches the to using the specified resources
        /// </summary>
        /// <param name="resources">The resources</param>
        /// <param name="id">The id</param>
        /// <param name="instant">The instant</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Switches the previous using the specified resources
        /// </summary>
        /// <param name="resources">The resources</param>
        /// <returns>The bool</returns>
        public bool SwitchPrevious(PlayerResources resources)
        {
            if (Previous == Current) return false;
            return SwitchTo(resources, Previous);
        }

        /// <summary>
        /// Selects the slot using the specified resources
        /// </summary>
        /// <param name="resources">The resources</param>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        public bool SelectSlot(PlayerResources resources, int slot)
        {
            if (slot < 0 || slot >= GameConfig.WeaponCount) return false;
            return SwitchTo(resources, (WeaponId)slot);
        }

        /// <summary>
        /// Begins the reload using the specified resources
        /// </summary>
        /// <param name="resources">The resources</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Cancels the reload
        /// </summary>
        public void CancelReload()
        {
            if (CurrentRuntime.State == WeaponAnimState.Reloading)
            {
                CurrentRuntime.State = WeaponAnimState.Idle;
                CurrentRuntime.StateTime = 0f;
                CurrentRuntime.StateDuration = 0f;
            }
        }

        /// <summary>
        /// Begins the fire animation using the specified state
        /// </summary>
        /// <param name="state">The state</param>
        /// <param name="duration">The duration</param>
        public void BeginFireAnimation(WeaponAnimState state, float duration)
        {
            WeaponRuntime r = CurrentRuntime;
            r.State = state;
            r.StateTime = 0f;
            r.StateDuration = duration;
        }

        /// <summary>
        /// Sets the fire cooldown using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        public void SetFireCooldown(float seconds)
        {
            CurrentRuntime.FireCooldown = Math.Max(0f, seconds);
        }

        /// <summary>
        /// Consumes the magazine using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        /// <returns>The bool</returns>
        public bool ConsumeMagazine(int amount = 1)
        {
            WeaponRuntime r = CurrentRuntime;
            if (r.MagazineAmmo < amount) return false;
            r.MagazineAmmo -= amount;
            r.ShotsFired++;
            return true;
        }

        /// <summary>
        /// Sets the shield using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        public void SetShield(float seconds)
        {
            CurrentRuntime.ShieldActive = true;
            CurrentRuntime.ShieldTimer = Math.Max(0f, seconds);
        }

        /// <summary>
        /// Updates the dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="resources">The resources</param>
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

        /// <summary>
        /// Finishes the reload using the specified resources
        /// </summary>
        /// <param name="resources">The resources</param>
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
