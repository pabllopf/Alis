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
        /// <summary>
        /// The weapon count
        /// </summary>
        private readonly bool[] _unlockedWeapons = new bool[GameConfig.WeaponCount];
        /// <summary>
        /// The weapon count
        /// </summary>
        private readonly bool[,] _unlockedMods = new bool[GameConfig.WeaponCount, 2];
        /// <summary>
        /// The weapon count
        /// </summary>
        private readonly int[] _activeMod = new int[GameConfig.WeaponCount];
        /// <summary>
        /// The skills
        /// </summary>
        private readonly bool[] _skills = new bool[8];

        /// <summary>
        /// Gets or sets the value of the health
        /// </summary>
        public float Health { get; private set; } = GameConfig.MaxHealth;
        /// <summary>
        /// Gets or sets the value of the max health
        /// </summary>
        public float MaxHealth { get; private set; } = GameConfig.MaxHealth;
        /// <summary>
        /// Gets or sets the value of the armor
        /// </summary>
        public float Armor { get; private set; }
        /// <summary>
        /// Gets or sets the value of the max armor
        /// </summary>
        public float MaxArmor { get; private set; } = GameConfig.MaxArmor;
        /// <summary>
        /// Gets or sets the value of the ammo
        /// </summary>
        public float Ammo { get; private set; } = 96f;
        /// <summary>
        /// Gets or sets the value of the max ammo
        /// </summary>
        public float MaxAmmo { get; private set; } = GameConfig.MaxAmmo;
        /// <summary>
        /// Gets or sets the value of the fuel
        /// </summary>
        public float Fuel { get; private set; } = 60f;
        /// <summary>
        /// Gets or sets the value of the max fuel
        /// </summary>
        public float MaxFuel { get; private set; } = GameConfig.MaxFuel;
        /// <summary>
        /// Gets or sets the value of the grenades
        /// </summary>
        public int Grenades { get; private set; } = 3;
        /// <summary>
        /// Gets or sets the value of the max grenades
        /// </summary>
        public int MaxGrenades { get; private set; } = 3;
        /// <summary>
        /// Gets the value of the is dead
        /// </summary>
        public bool IsDead => Health <= 0f;

        /// <summary>
        /// Resets the for level using the specified keep progression
        /// </summary>
        /// <param name="keepProgression">The keep progression</param>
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

        /// <summary>
        /// Hases the weapon using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        public bool HasWeapon(WeaponId id) => _unlockedWeapons[(int)id];
        /// <summary>
        /// Unlocks the weapon using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        public void UnlockWeapon(WeaponId id) { _unlockedWeapons[(int)id] = true; }
        /// <summary>
        /// Ises the mod unlocked using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="modIndex">The mod index</param>
        /// <returns>The bool</returns>
        public bool IsModUnlocked(WeaponId id, int modIndex) => modIndex >= 0 && modIndex < 2 && _unlockedMods[(int)id, modIndex];
        /// <summary>
        /// Unlocks the mod using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="modIndex">The mod index</param>
        public void UnlockMod(WeaponId id, int modIndex)
        {
            if (modIndex < 0 || modIndex > 1) return;
            _unlockedMods[(int)id, modIndex] = true;
            UnlockWeapon(id);
        }

        /// <summary>
        /// Gets the active mod using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The int</returns>
        public int GetActiveMod(WeaponId id) => _activeMod[(int)id];
        /// <summary>
        /// Sets the active mod using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="modIndex">The mod index</param>
        public void SetActiveMod(WeaponId id, int modIndex)
        {
            if (modIndex < 0 || modIndex > 1) return;
            _activeMod[(int)id] = modIndex;
        }

        /// <summary>
        /// Toggles the active mod using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        public void ToggleActiveMod(WeaponId id)
        {
            int current = _activeMod[(int)id];
            int other = 1 - current;
            if (IsModUnlocked(id, other)) _activeMod[(int)id] = other;
        }

        /// <summary>
        /// Hases the skill using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The bool</returns>
        public bool HasSkill(int index) => index >= 0 && index < _skills.Length && _skills[index];
        /// <summary>
        /// Unlocks the skill using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        public void UnlockSkill(int index) { if (index >= 0 && index < _skills.Length) _skills[index] = true; }
        /// <summary>
        /// Gets the value of the unlocked weapon count
        /// </summary>
        public int UnlockedWeaponCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _unlockedWeapons.Length; i++) if (_unlockedWeapons[i]) count++;
                return count;
            }
        }

        /// <summary>
        /// Ises the weapon full using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        public bool IsWeaponFull(WeaponId id) => false;

        /// <summary>
        /// Sets the health using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetHealth(float value) => Health = GameConfig.Clamp(value, 0f, MaxHealth);
        /// <summary>
        /// Sets the armor using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetArmor(float value) => Armor = GameConfig.Clamp(value, 0f, MaxArmor);
        /// <summary>
        /// Sets the ammo using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetAmmo(float value) => Ammo = GameConfig.Clamp(value, 0f, MaxAmmo);
        /// <summary>
        /// Sets the fuel using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetFuel(float value) => Fuel = GameConfig.Clamp(value, 0f, MaxFuel);
        /// <summary>
        /// Sets the grenades using the specified count
        /// </summary>
        /// <param name="count">The count</param>
        public void SetGrenades(int count) => Grenades = GameConfig.ClampInt(count, 0, MaxGrenades);
        /// <summary>
        /// Sets the max health using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetMaxHealth(float value) => MaxHealth = GameConfig.Clamp(value, 25f, 400f);
        /// <summary>
        /// Sets the max armor using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetMaxArmor(float value) => MaxArmor = GameConfig.Clamp(value, 25f, 400f);
        /// <summary>
        /// Sets the max ammo using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetMaxAmmo(float value) => MaxAmmo = GameConfig.Clamp(value, 40f, 999f);
        /// <summary>
        /// Sets the max fuel using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetMaxFuel(float value) => MaxFuel = GameConfig.Clamp(value, 20f, 400f);

        /// <summary>
        /// Heals the amount
        /// </summary>
        /// <param name="amount">The amount</param>
        /// <returns>The float</returns>
        public float Heal(float amount)
        {
            float before = Health;
            Health = GameConfig.Clamp(Health + Math.Max(0f, amount), 0f, MaxHealth);
            return Health - before;
        }

        /// <summary>
        /// Adds the armor using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        /// <returns>The float</returns>
        public float AddArmor(float amount)
        {
            float before = Armor;
            Armor = GameConfig.Clamp(Armor + Math.Max(0f, amount), 0f, MaxArmor);
            return Armor - before;
        }

        /// <summary>
        /// Adds the ammo using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        /// <returns>The float</returns>
        public float AddAmmo(float amount)
        {
            float before = Ammo;
            Ammo = GameConfig.Clamp(Ammo + Math.Max(0f, amount), 0f, MaxAmmo);
            return Ammo - before;
        }

        /// <summary>
        /// Adds the fuel using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        /// <returns>The float</returns>
        public float AddFuel(float amount)
        {
            float before = Fuel;
            Fuel = GameConfig.Clamp(Fuel + Math.Max(0f, amount), 0f, MaxFuel);
            return Fuel - before;
        }

        /// <summary>
        /// Adds the grenades using the specified count
        /// </summary>
        /// <param name="count">The count</param>
        public void AddGrenades(int count) => Grenades = GameConfig.ClampInt(Grenades + count, 0, MaxGrenades);

        /// <summary>
        /// Consumes the ammo using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        /// <returns>The bool</returns>
        public bool ConsumeAmmo(float amount)
        {
            if (Ammo + 0.001f < amount) return false;
            Ammo = Math.Max(0f, Ammo - amount);
            return true;
        }

        /// <summary>
        /// Consumes the fuel using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        /// <returns>The bool</returns>
        public bool ConsumeFuel(float amount)
        {
            if (Fuel + 0.001f < amount) return false;
            Fuel = Math.Max(0f, Fuel - amount);
            return true;
        }

        /// <summary>
        /// Consumes the grenade
        /// </summary>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Applies the pickup using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="amount">The amount</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Exports the unlocks using the specified weapons
        /// </summary>
        /// <param name="weapons">The weapons</param>
        /// <param name="mods">The mods</param>
        /// <param name="activeMods">The active mods</param>
        /// <param name="skills">The skills</param>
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

        /// <summary>
        /// Imports the unlocks using the specified weapons
        /// </summary>
        /// <param name="weapons">The weapons</param>
        /// <param name="mods">The mods</param>
        /// <param name="activeMods">The active mods</param>
        /// <param name="skills">The skills</param>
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

        /// <summary>
        /// Unlocks the all
        /// </summary>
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
