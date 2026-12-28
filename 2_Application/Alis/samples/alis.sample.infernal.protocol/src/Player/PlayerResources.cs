// --------------------------------------------------------------------------
//  File: PlayerResources.cs
//  Alis: INFERNAL PROTOCOL - health, armor, ammo, fuel, weapons, mods and pickups
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>Owns player resources, arsenal unlocks, mods and upgrade flags.</summary>
    public sealed class PlayerResources
    {
        private readonly bool[] _unlockedWeapons = new bool[GameConfig.WeaponCount];
        private readonly bool[,] _unlockedMods = new bool[GameConfig.WeaponCount, 2];
        private readonly int[] _activeMod = new int[GameConfig.WeaponCount];
        private readonly bool[] _skills = new bool[8];

        public float Health { get; private set; } = GameConfig.MaxHealth;
        public float MaxHealth { get; private set; } = GameConfig.MaxHealth;
        public float Armor { get; private set; }
        public float MaxArmor { get; private set; } = GameConfig.MaxArmor;
        public float Ammo { get; private set; } = 96f;
        public float MaxAmmo { get; private set; } = GameConfig.MaxAmmo;
        public float Fuel { get; private set; } = 60f;
        public float MaxFuel { get; private set; } = GameConfig.MaxFuel;
        public int Grenades { get; private set; } = 3;
        public int MaxGrenades { get; private set; } = 3;
        public bool IsDead => Health <= 0f;

        public void ResetForLevel(bool keepProgression)
        {
            Health = MaxHealth;
            Armor = 0f;
            Ammo = Math.Max(Ammo, 96f);
            Fuel = Math.Max(Fuel, 60f);
            Grenades = MaxGrenades;
            if (!keepProgression)
            {
                for (int i = 0; i < _unlockedWeapons.Length; i++) _unlockedWeapons[i] = false;
                for (int i = 0; i < GameConfig.WeaponCount; i++)
                {
                    _unlockedMods[i, 0] = false;
                    _unlockedMods[i, 1] = false;
                    _activeMod[i] = 0;
                }
                for (int i = 0; i < _skills.Length; i++) _skills[i] = false;
            }
        }

        public bool HasWeapon(WeaponId id) => _unlockedWeapons[(int)id];
        public void UnlockWeapon(WeaponId id) { _unlockedWeapons[(int)id] = true; }
        public bool IsModUnlocked(WeaponId id, int modIndex) => modIndex >= 0 && modIndex < 2 && _unlockedMods[(int)id, modIndex];
        public void UnlockMod(WeaponId id, int modIndex)
        {
            if (modIndex < 0 || modIndex > 1) return;
            _unlockedMods[(int)id, modIndex] = true;
            UnlockWeapon(id);
        }

        public int GetActiveMod(WeaponId id) => _activeMod[(int)id];
        public void SetActiveMod(WeaponId id, int modIndex)
        {
            if (modIndex < 0 || modIndex > 1) return;
            _activeMod[(int)id] = modIndex;
        }

        public void ToggleActiveMod(WeaponId id)
        {
            int current = _activeMod[(int)id];
            int other = 1 - current;
            if (IsModUnlocked(id, other)) _activeMod[(int)id] = other;
        }

        public bool HasSkill(int index) => index >= 0 && index < _skills.Length && _skills[index];
        public void UnlockSkill(int index) { if (index >= 0 && index < _skills.Length) _skills[index] = true; }
        public int UnlockedWeaponCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _unlockedWeapons.Length; i++) if (_unlockedWeapons[i]) count++;
                return count;
            }
        }

        public bool IsWeaponFull(WeaponId id) => false;

        public void SetHealth(float value) => Health = GameConfig.Clamp(value, 0f, MaxHealth);
        public void SetArmor(float value) => Armor = GameConfig.Clamp(value, 0f, MaxArmor);
        public void SetAmmo(float value) => Ammo = GameConfig.Clamp(value, 0f, MaxAmmo);
        public void SetFuel(float value) => Fuel = GameConfig.Clamp(value, 0f, MaxFuel);
        public void SetGrenades(int count) => Grenades = GameConfig.ClampInt(count, 0, MaxGrenades);
        public void SetMaxHealth(float value) => MaxHealth = GameConfig.Clamp(value, 25f, 400f);
        public void SetMaxArmor(float value) => MaxArmor = GameConfig.Clamp(value, 25f, 400f);
        public void SetMaxAmmo(float value) => MaxAmmo = GameConfig.Clamp(value, 40f, 999f);
        public void SetMaxFuel(float value) => MaxFuel = GameConfig.Clamp(value, 20f, 400f);

        public float Heal(float amount)
        {
            float before = Health;
            Health = GameConfig.Clamp(Health + Math.Max(0f, amount), 0f, MaxHealth);
            return Health - before;
        }

        public float AddArmor(float amount)
        {
            float before = Armor;
            Armor = GameConfig.Clamp(Armor + Math.Max(0f, amount), 0f, MaxArmor);
            return Armor - before;
        }

        public float AddAmmo(float amount)
        {
            float before = Ammo;
            Ammo = GameConfig.Clamp(Ammo + Math.Max(0f, amount), 0f, MaxAmmo);
            return Ammo - before;
        }

        public float AddFuel(float amount)
        {
            float before = Fuel;
            Fuel = GameConfig.Clamp(Fuel + Math.Max(0f, amount), 0f, MaxFuel);
            return Fuel - before;
        }

        public void AddGrenades(int count) => Grenades = GameConfig.ClampInt(Grenades + count, 0, MaxGrenades);

        public bool ConsumeAmmo(float amount)
        {
            if (Ammo + 0.001f < amount) return false;
            Ammo = Math.Max(0f, Ammo - amount);
            return true;
        }

        public bool ConsumeFuel(float amount)
        {
            if (Fuel + 0.001f < amount) return false;
            Fuel = Math.Max(0f, Fuel - amount);
            return true;
        }

        public bool ConsumeGrenade()
        {
            if (Grenades <= 0) return false;
            Grenades--;
            return true;
        }

        /// <summary>Applies damage to armor then health and returns actual health lost.</summary>
        public float ApplyDamage(float amount)
        {
            if (amount <= 0f || IsDead) return 0f;
            float absorbed = Math.Min(Armor, amount * GameConfig.ArmorAbsorb);
            Armor = Math.Max(0f, Armor - absorbed);
            float healthDamage = amount - absorbed;
            float before = Health;
            Health = Math.Max(0f, Health - healthDamage);
            return before - Health;
        }

        public bool ApplyPickup(PickupKind kind, float amount)
        {
            switch (kind)
            {
                case PickupKind.Health: return Heal(amount) > 0.01f;
                case PickupKind.Armor: return AddArmor(amount) > 0.01f;
                case PickupKind.Ammo: return AddAmmo(amount) > 0.01f;
                case PickupKind.Fuel: return AddFuel(amount) > 0.01f;
                default: return false;
            }
        }

        /// <summary>Restores full state for persistence.</summary>
        public void RestoreState(float health, float armor, float ammo, float fuel, int grenades,
            float maxHealth, float maxArmor, float maxAmmo, float maxFuel)
        {
            SetMaxHealth(maxHealth);
            SetMaxArmor(maxArmor);
            SetMaxAmmo(maxAmmo);
            SetMaxFuel(maxFuel);
            SetHealth(health);
            SetArmor(armor);
            SetAmmo(ammo);
            SetFuel(fuel);
            SetGrenades(grenades);
        }

        public void ExportUnlocks(out bool[] weapons, out bool[] mods, out int[] activeMods, out bool[] skills)
        {
            weapons = new bool[GameConfig.WeaponCount];
            mods = new bool[GameConfig.WeaponCount * 2];
            activeMods = new int[GameConfig.WeaponCount];
            skills = new bool[_skills.Length];
            for (int i = 0; i < GameConfig.WeaponCount; i++)
            {
                weapons[i] = _unlockedWeapons[i];
                mods[i * 2] = _unlockedMods[i, 0];
                mods[i * 2 + 1] = _unlockedMods[i, 1];
                activeMods[i] = _activeMod[i];
            }
            Array.Copy(_skills, skills, _skills.Length);
        }

        public void ImportUnlocks(bool[] weapons, bool[] mods, int[] activeMods, bool[] skills)
        {
            if (weapons != null) for (int i = 0; i < Math.Min(weapons.Length, _unlockedWeapons.Length); i++) _unlockedWeapons[i] = weapons[i];
            if (mods != null)
            {
                for (int i = 0; i < GameConfig.WeaponCount; i++)
                {
                    if (i * 2 < mods.Length) _unlockedMods[i, 0] = mods[i * 2];
                    if (i * 2 + 1 < mods.Length) _unlockedMods[i, 1] = mods[i * 2 + 1];
                }
            }
            if (activeMods != null) for (int i = 0; i < Math.Min(activeMods.Length, _activeMod.Length); i++) _activeMod[i] = activeMods[i] == 1 ? 1 : 0;
            if (skills != null) for (int i = 0; i < Math.Min(skills.Length, _skills.Length); i++) _skills[i] = skills[i];
        }

        public void UnlockAll()
        {
            for (int i = 0; i < GameConfig.WeaponCount; i++)
            {
                _unlockedWeapons[i] = true;
                _unlockedMods[i, 0] = true;
                _unlockedMods[i, 1] = true;
            }
        }
    }
}
