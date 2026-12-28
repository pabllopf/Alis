// --------------------------------------------------------------------------
//  File:SurvivalPlayer.cs
//  Alis: WILDERNESS - The Last Survivor - player stats, inventory and animation state
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.Survival
{
    /// <summary>
    ///     Player survivor state: position, vitals, inventory, armor, hotbar selection and
    ///     animation state machine timers. Gameplay logic (movement, gathering, combat) lives in
    ///     the game partials; this class keeps serializable data and pure status rules.
    /// </summary>
    public sealed class SurvivalPlayer
    {
        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets facing direction.</summary>
        public FacingDirection Facing { get; set; } = FacingDirection.Down;

        /// <summary>Gets or sets animation state.</summary>
        public PlayerAnimState AnimState { get; set; } = PlayerAnimState.Idle;

        /// <summary>Gets or sets animation clock seconds.</summary>
        public float AnimTime { get; set; }

        /// <summary>Gets or sets timer that locks movement for one-shot actions.</summary>
        public float ActionTimer { get; set; }

        /// <summary>Gets or sets attack cooldown seconds.</summary>
        public float AttackCooldown { get; set; }

        /// <summary>Gets or sets attack windup/recovery timer.</summary>
        public float AttackTimer { get; set; }

        /// <summary>Gets or sets whether the current attack already hit.</summary>
        public bool AttackHitDone { get; set; }

        /// <summary>Gets or sets dodge roll timer.</summary>
        public float DodgeTimer { get; set; }

        /// <summary>Gets or sets dodge direction X.</summary>
        public float DodgeDirX { get; set; }

        /// <summary>Gets or sets dodge direction Y.</summary>
        public float DodgeDirY { get; set; }

        /// <summary>Gets or sets invulnerability timer.</summary>
        public float InvulnerableTimer { get; set; }

        /// <summary>Gets or sets hurt stagger timer.</summary>
        public float HurtTimer { get; set; }

        /// <summary>Gets or sets footstep sound/dust timer.</summary>
        public float FootstepTimer { get; set; }

        /// <summary>Gets or sets sleep animation timer.</summary>
        public float SleepTimer { get; set; }

        /// <summary>Gets or sets whether the player is sleeping at a bed.</summary>
        public bool Sleeping { get; set; }

        /// <summary>Gets or sets whether the player is dead.</summary>
        public bool Dead { get; set; }

        /// <summary>Gets or sets health (0..100).</summary>
        public float Health { get; set; } = SurvivalConfig.MaxHealth;

        /// <summary>Gets or sets hunger (0..100).</summary>
        public float Hunger { get; set; } = SurvivalConfig.MaxHunger;

        /// <summary>Gets or sets hydration (0..100).</summary>
        public float Thirst { get; set; } = SurvivalConfig.MaxThirst;

        /// <summary>Gets or sets energy/stamina (0..100).</summary>
        public float Energy { get; set; } = SurvivalConfig.MaxEnergy;

        /// <summary>Gets or sets body temperature value.</summary>
        public float Temperature { get; set; } = SurvivalConfig.NeutralTemperature;

        /// <summary>Gets or sets poison remaining seconds.</summary>
        public float PoisonTimer { get; set; }

        /// <summary>Gets or sets selected hotbar slot (inventory slot 0..7).</summary>
        public int SelectedHotbar { get; set; }

        /// <summary>Gets the inventory.</summary>
        public SurvivalInventory Inventory { get; } = new SurvivalInventory(SurvivalConfig.InventorySlots);

        /// <summary>Gets the equipped armor slot.</summary>
        public InventorySlot ArmorSlot { get; } = new InventorySlot();

        /// <summary>Gets or sets whether a bed respawn point is set.</summary>
        public bool HasRespawnBed { get; set; }

        /// <summary>Gets or sets respawn bed X.</summary>
        public float RespawnX { get; set; }

        /// <summary>Gets or sets respawn bed Y.</summary>
        public float RespawnY { get; set; }

        /// <summary>Gets derived survival status.</summary>
        public PlayerStatus Status
        {
            get
            {
                if (Dead || Health <= 0f)
                {
                    return PlayerStatus.Dead;
                }

                if (PoisonTimer > 0f)
                {
                    return PlayerStatus.Poisoned;
                }

                if (Health < 30f)
                {
                    return PlayerStatus.Injured;
                }

                if (Energy <= 12f)
                {
                    return PlayerStatus.Exhausted;
                }

                if (Hunger < 30f)
                {
                    return PlayerStatus.Hungry;
                }

                if (Thirst < 30f)
                {
                    return PlayerStatus.Thirsty;
                }

                return PlayerStatus.Normal;
            }
        }

        /// <summary>Gets the currently selected hotbar slot object.</summary>
        /// <returns>Slot.</returns>
        public InventorySlot SelectedSlot => Inventory.GetSlot(SelectedHotbar);

        /// <summary>Gets currently selected item definition, or null.</summary>
        public ItemDef SelectedItemDef
        {
            get
            {
                InventorySlot slot = SelectedSlot;
                return slot == null || slot.IsEmpty ? null : slot.Def;
            }
        }

        /// <summary>Resets player position, vitals and starting kit for a new game.</summary>
        /// <param name="x">Spawn X.</param>
        /// <param name="y">Spawn Y.</param>
        public void ResetForNewGame(float x, float y)
        {
            X = x;
            Y = y;
            Facing = FacingDirection.Down;
            AnimState = PlayerAnimState.Idle;
            AnimTime = 0f;
            ActionTimer = 0f;
            AttackCooldown = 0f;
            AttackTimer = 0f;
            AttackHitDone = false;
            DodgeTimer = 0f;
            InvulnerableTimer = 0f;
            HurtTimer = 0f;
            FootstepTimer = 0f;
            SleepTimer = 0f;
            Sleeping = false;
            Dead = false;
            Health = SurvivalConfig.MaxHealth;
            Hunger = SurvivalConfig.MaxHunger;
            Thirst = SurvivalConfig.MaxThirst;
            Energy = SurvivalConfig.MaxEnergy;
            Temperature = SurvivalConfig.NeutralTemperature;
            PoisonTimer = 0f;
            SelectedHotbar = 0;
            HasRespawnBed = false;
            RespawnX = 0f;
            RespawnY = 0f;
            ArmorSlot.Clear();
            Inventory.Clear();
            Inventory.TryAdd(ItemIds.StoneAxe, 1);
            Inventory.TryAdd(ItemIds.StonePickaxe, 1);
            Inventory.TryAdd(ItemIds.Berry, 2);
        }

        /// <summary>Starts sleep animation.</summary>
        public void BeginSleep()
        {
            Sleeping = true;
            SleepTimer = 1.2f;
            AnimState = PlayerAnimState.Sleep;
        }

        /// <summary>Ends sleep state.</summary>
        public void EndSleep()
        {
            Sleeping = false;
            SleepTimer = 0f;
            if (!Dead && AnimState == PlayerAnimState.Sleep)
            {
                AnimState = PlayerAnimState.Idle;
            }
        }

        /// <summary>Counts occupied inventory slots.</summary>
        /// <returns>Used slots.</returns>
        public int UsedInventorySlots => Inventory.UsedSlots;

        /// <summary>Clamps and sets health.</summary>
        /// <param name="value">Health value.</param>
        public void SetHealth(float value)
        {
            Health = Math.Max(0f, Math.Min(SurvivalConfig.MaxHealth, value));
        }
    }
}
