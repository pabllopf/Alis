// --------------------------------------------------------------------------
//  File:SurvivalConfig.cs
//  Alis: WILDERNESS - The Last Survivor - layout, balance and capacity constants
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.Survival
{
    /// <summary>Central configuration for the Wilderness survival sandbox sample.</summary>
    public static class SurvivalConfig
    {
        /// <summary>Logical canvas width.</summary>
        public const float DesignWidth = 640f;

        /// <summary>Logical canvas height.</summary>
        public const float DesignHeight = 360f;

        /// <summary>Tile size in pixels.</summary>
        public const float TileSize = 16f;

        /// <summary>World size in tiles.</summary>
        public const int WorldTiles = 192;

        /// <summary>Chunk size in tiles.</summary>
        public const int ChunkTiles = 16;

        /// <summary>Chunk size in pixels.</summary>
        public const int ChunkPixels = 256;

        /// <summary>Number of chunk rings kept active around the player chunk.</summary>
        public const int ActiveChunkRadius = 2;

        /// <summary>Inventory slot count.</summary>
        public const int InventorySlots = 24;

        /// <summary>Chest storage slot count.</summary>
        public const int ChestSlots = 16;

        /// <summary>Hotbar slot count.</summary>
        public const int HotbarSlots = 8;

        /// <summary>Default world generation seed.</summary>
        public const int DefaultSeed = 20261228;

        /// <summary>Player collision radius.</summary>
        public const float PlayerRadius = 6f;

        /// <summary>Player walk speed in pixels/second.</summary>
        public const float WalkSpeed = 62f;

        /// <summary>Player run speed in pixels/second.</summary>
        public const float RunSpeed = 100f;

        /// <summary>Movement multiplier while wading in shallow water.</summary>
        public const float ShallowWaterSpeedFactor = 0.58f;

        /// <summary>Maximum player health.</summary>
        public const float MaxHealth = 100f;

        /// <summary>Maximum hunger.</summary>
        public const float MaxHunger = 100f;

        /// <summary>Maximum hydration.</summary>
        public const float MaxThirst = 100f;

        /// <summary>Maximum energy/stamina.</summary>
        public const float MaxEnergy = 100f;

        /// <summary>Neutral body temperature value.</summary>
        public const float NeutralTemperature = 50f;

        /// <summary>Hunger lost per second.</summary>
        public const float HungerDrainPerSecond = 0.22f;

        /// <summary>Thirst lost per second.</summary>
        public const float ThirstDrainPerSecond = 0.30f;

        /// <summary>Energy regenerated per second while not running.</summary>
        public const float EnergyRegenPerSecond = 3.5f;

        /// <summary>Energy drained per second while running.</summary>
        public const float RunEnergyDrainPerSecond = 9f;

        /// <summary>Energy cost of a dodge.</summary>
        public const float DodgeEnergyCost = 12f;

        /// <summary>Energy cost of an attack.</summary>
        public const float AttackEnergyCost = 2f;

        /// <summary>Dodge roll duration.</summary>
        public const float DodgeDuration = 0.32f;

        /// <summary>Dodge roll speed in pixels/second.</summary>
        public const float DodgeSpeed = 250f;

        /// <summary>Dodge invulnerability window start.</summary>
        public const float DodgeInvulnerableStart = 0.02f;

        /// <summary>Dodge invulnerability window end.</summary>
        public const float DodgeInvulnerableEnd = 0.27f;

        /// <summary>Interaction range in pixels.</summary>
        public const float InteractRange = 30f;

        /// <summary>Automatic drop pickup range in pixels.</summary>
        public const float PickupRange = 18f;

        /// <summary>Maximum live particle count.</summary>
        public const int ParticleCapacity = 1400;

        /// <summary>Maximum floating combat texts.</summary>
        public const int MaxFloatingTexts = 48;

        /// <summary>Maximum active night enemies.</summary>
        public const int MaxActiveEnemies = 14;

        /// <summary>Maximum active dropped items.</summary>
        public const int MaxDrops = 80;

        /// <summary>Day phase duration in seconds (demo-tuned; configurable on WorldClock).</summary>
        public const float DayDurationSeconds = 120f;

        /// <summary>Sunset duration in seconds.</summary>
        public const float SunsetDurationSeconds = 20f;

        /// <summary>Night duration in seconds.</summary>
        public const float NightDurationSeconds = 100f;

        /// <summary>Dawn duration in seconds.</summary>
        public const float DawnDurationSeconds = 15f;

        /// <summary>Seconds between automatic weather changes.</summary>
        public const float WeatherChangeMinSeconds = 55f;

        /// <summary>Maximum seconds between automatic weather changes.</summary>
        public const float WeatherChangeMaxSeconds = 120f;

        /// <summary>Chance of a night creature catching fire and dying at dawn per second.</summary>
        public const float SunBurnDamagePerSecond = 14f;

        /// <summary>Default save folder under the user's local application data.</summary>
        public const string SaveFolderName = "Alis";

        /// <summary>Default save file name.</summary>
        public const string SaveFileName = "wilderness-save.txt";

        /// <summary>Interval for optional autosaves when enabled.</summary>
        public const float AutoSaveIntervalSeconds = 180f;

        /// <summary>Constant used to convert degrees to radians.</summary>
        public const float DegToRad = 0.01745329f;
    }
}
