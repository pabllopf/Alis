// --------------------------------------------------------------------------
//  File:WaveCatalog.cs
//  Alis: Tower Defense - Last Bastion - progressive wave definitions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.TowerDefense
{
    /// <summary>One group of identical enemies spawned sequentially within a wave.</summary>
    public sealed class WaveEnemyGroup
    {
        /// <summary>Gets or sets enemy archetype.</summary>
        public EnemyKind Kind { get; set; }

        /// <summary>Gets or sets number of enemies.</summary>
        public int Count { get; set; }

        /// <summary>Gets or sets spawn point index (0 west gate, 1 north pass).</summary>
        public int SpawnPoint { get; set; }

        /// <summary>Gets or sets seconds between individual spawns in this group.</summary>
        public float Interval { get; set; } = 0.8f;
    }

    /// <summary>Complete definition of one wave.</summary>
    public sealed class WaveDef
    {
        /// <summary>Gets or sets one-based wave number.</summary>
        public int Number { get; set; }

        /// <summary>Gets or sets display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets preparation seconds available before this wave auto-starts.</summary>
        public float PreparationSeconds { get; set; } = 8f;

        /// <summary>Gets or sets health multiplier applied to spawned enemies.</summary>
        public float HealthMultiplier { get; set; } = 1f;

        /// <summary>Gets or sets speed multiplier applied to spawned enemies.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>Gets or sets reward multiplier for kills in this wave.</summary>
        public float RewardMultiplier { get; set; } = 1f;

        /// <summary>Gets or sets wave-clear gold bonus.</summary>
        public int CompletionBonus { get; set; }

        /// <summary>Gets or sets groups spawned in order.</summary>
        public List<WaveEnemyGroup> Groups { get; set; } = new List<WaveEnemyGroup>();

        /// <summary>Gets total enemy count in the wave.</summary>
        public int TotalEnemies
        {
            get
            {
                int total = 0;
                for (int i = 0; i < Groups.Count; i++)
                {
                    total += Math.Max(0, Groups[i].Count);
                }

                return total;
            }
        }

        /// <summary>Gets whether this wave contains a boss.</summary>
        public bool HasBoss
        {
            get
            {
                for (int i = 0; i < Groups.Count; i++)
                {
                    if (Groups[i].Kind == EnemyKind.Boss)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }

    /// <summary>Catalog of ten progressive waves mixing all seven enemy archetypes.</summary>
    public static class WaveCatalog
    {
        /// <summary>
        /// The interval
        /// </summary>
        private static readonly WaveDef[] Waves =
        {
            new WaveDef
            {
                Number = 1, Name = "GOBLIN SCOUTS", PreparationSeconds = 10f, HealthMultiplier = 1f,
                SpeedMultiplier = 1f, RewardMultiplier = 1f, CompletionBonus = 30,
                Groups = new List<WaveEnemyGroup>
                {
                    new WaveEnemyGroup { Kind = EnemyKind.Goblin, Count = 6, SpawnPoint = 0, Interval = 1.0f }
                }
            },
            new WaveDef
            {
                Number = 2, Name = "RUNNERS IN THE REEDS", PreparationSeconds = 9f, HealthMultiplier = 1.1f,
                SpeedMultiplier = 1.0f, RewardMultiplier = 1.0f, CompletionBonus = 35,
                Groups = new List<WaveEnemyGroup>
                {
                    new WaveEnemyGroup { Kind = EnemyKind.Goblin, Count = 8, SpawnPoint = 0, Interval = 0.85f },
                    new WaveEnemyGroup { Kind = EnemyKind.Runner, Count = 3, SpawnPoint = 1, Interval = 0.7f }
                }
            },
            new WaveDef
            {
                Number = 3, Name = "ORC WARBAND", PreparationSeconds = 9f, HealthMultiplier = 1.2f,
                SpeedMultiplier = 1.02f, RewardMultiplier = 1.05f, CompletionBonus = 40,
                Groups = new List<WaveEnemyGroup>
                {
                    new WaveEnemyGroup { Kind = EnemyKind.Goblin, Count = 8, SpawnPoint = 0, Interval = 0.8f },
                    new WaveEnemyGroup { Kind = EnemyKind.Runner, Count = 4, SpawnPoint = 1, Interval = 0.6f },
                    new WaveEnemyGroup { Kind = EnemyKind.Orc, Count = 2, SpawnPoint = 0, Interval = 1.2f }
                }
            },
            new WaveDef
            {
                Number = 4, Name = "IRON COLUMN", PreparationSeconds = 9f, HealthMultiplier = 1.3f,
                SpeedMultiplier = 1.04f, RewardMultiplier = 1.08f, CompletionBonus = 45,
                Groups = new List<WaveEnemyGroup>
                {
                    new WaveEnemyGroup { Kind = EnemyKind.Goblin, Count = 10, SpawnPoint = 0, Interval = 0.75f },
                    new WaveEnemyGroup { Kind = EnemyKind.Runner, Count = 3, SpawnPoint = 1, Interval = 0.55f },
                    new WaveEnemyGroup { Kind = EnemyKind.Orc, Count = 3, SpawnPoint = 0, Interval = 1.1f },
                    new WaveEnemyGroup { Kind = EnemyKind.Tank, Count = 2, SpawnPoint = 1, Interval = 1.6f }
                }
            },
            new WaveDef
            {
                Number = 5, Name = "THE WARLORD'S HERALD", PreparationSeconds = 8f, HealthMultiplier = 1.4f,
                SpeedMultiplier = 1.06f, RewardMultiplier = 1.12f, CompletionBonus = 60,
                Groups = new List<WaveEnemyGroup>
                {
                    new WaveEnemyGroup { Kind = EnemyKind.Goblin, Count = 8, SpawnPoint = 0, Interval = 0.7f },
                    new WaveEnemyGroup { Kind = EnemyKind.FlyingBat, Count = 4, SpawnPoint = 1, Interval = 0.5f },
                    new WaveEnemyGroup { Kind = EnemyKind.Orc, Count = 3, SpawnPoint = 0, Interval = 1.0f },
                    new WaveEnemyGroup { Kind = EnemyKind.DarkMage, Count = 2, SpawnPoint = 1, Interval = 1.3f },
                    new WaveEnemyGroup { Kind = EnemyKind.Boss, Count = 1, SpawnPoint = 0, Interval = 2.0f }
                }
            },
            new WaveDef
            {
                Number = 6, Name = "NIGHT FLIGHT", PreparationSeconds = 8f, HealthMultiplier = 1.55f,
                SpeedMultiplier = 1.08f, RewardMultiplier = 1.15f, CompletionBonus = 65,
                Groups = new List<WaveEnemyGroup>
                {
                    new WaveEnemyGroup { Kind = EnemyKind.Goblin, Count = 10, SpawnPoint = 0, Interval = 0.65f },
                    new WaveEnemyGroup { Kind = EnemyKind.FlyingBat, Count = 6, SpawnPoint = 1, Interval = 0.45f },
                    new WaveEnemyGroup { Kind = EnemyKind.Orc, Count = 3, SpawnPoint = 0, Interval = 1.0f },
                    new WaveEnemyGroup { Kind = EnemyKind.DarkMage, Count = 2, SpawnPoint = 1, Interval = 1.2f }
                }
            },
            new WaveDef
            {
                Number = 7, Name = "STEEL STAMPEDE", PreparationSeconds = 8f, HealthMultiplier = 1.7f,
                SpeedMultiplier = 1.1f, RewardMultiplier = 1.18f, CompletionBonus = 70,
                Groups = new List<WaveEnemyGroup>
                {
                    new WaveEnemyGroup { Kind = EnemyKind.Runner, Count = 8, SpawnPoint = 1, Interval = 0.5f },
                    new WaveEnemyGroup { Kind = EnemyKind.Tank, Count = 3, SpawnPoint = 0, Interval = 1.5f },
                    new WaveEnemyGroup { Kind = EnemyKind.Orc, Count = 4, SpawnPoint = 0, Interval = 0.95f },
                    new WaveEnemyGroup { Kind = EnemyKind.FlyingBat, Count = 4, SpawnPoint = 1, Interval = 0.45f }
                }
            },
            new WaveDef
            {
                Number = 8, Name = "CURSE OF THE MARSH", PreparationSeconds = 8f, HealthMultiplier = 1.85f,
                SpeedMultiplier = 1.12f, RewardMultiplier = 1.2f, CompletionBonus = 80,
                Groups = new List<WaveEnemyGroup>
                {
                    new WaveEnemyGroup { Kind = EnemyKind.Goblin, Count = 8, SpawnPoint = 0, Interval = 0.6f },
                    new WaveEnemyGroup { Kind = EnemyKind.DarkMage, Count = 4, SpawnPoint = 1, Interval = 1.1f },
                    new WaveEnemyGroup { Kind = EnemyKind.Tank, Count = 4, SpawnPoint = 0, Interval = 1.4f },
                    new WaveEnemyGroup { Kind = EnemyKind.Orc, Count = 4, SpawnPoint = 0, Interval = 0.9f }
                }
            },
            new WaveDef
            {
                Number = 9, Name = "WARLORD'S VANGUARD", PreparationSeconds = 7f, HealthMultiplier = 2.05f,
                SpeedMultiplier = 1.15f, RewardMultiplier = 1.25f, CompletionBonus = 90,
                Groups = new List<WaveEnemyGroup>
                {
                    new WaveEnemyGroup { Kind = EnemyKind.Goblin, Count = 10, SpawnPoint = 0, Interval = 0.55f },
                    new WaveEnemyGroup { Kind = EnemyKind.Runner, Count = 6, SpawnPoint = 1, Interval = 0.45f },
                    new WaveEnemyGroup { Kind = EnemyKind.FlyingBat, Count = 6, SpawnPoint = 1, Interval = 0.4f },
                    new WaveEnemyGroup { Kind = EnemyKind.Orc, Count = 4, SpawnPoint = 0, Interval = 0.85f },
                    new WaveEnemyGroup { Kind = EnemyKind.DarkMage, Count = 3, SpawnPoint = 1, Interval = 1.0f },
                    new WaveEnemyGroup { Kind = EnemyKind.Boss, Count = 1, SpawnPoint = 0, Interval = 2.0f }
                }
            },
            new WaveDef
            {
                Number = 10, Name = "THE LAST SIEGE", PreparationSeconds = 7f, HealthMultiplier = 2.3f,
                SpeedMultiplier = 1.2f, RewardMultiplier = 1.35f, CompletionBonus = 120,
                Groups = new List<WaveEnemyGroup>
                {
                    new WaveEnemyGroup { Kind = EnemyKind.Goblin, Count = 10, SpawnPoint = 0, Interval = 0.5f },
                    new WaveEnemyGroup { Kind = EnemyKind.Runner, Count = 6, SpawnPoint = 1, Interval = 0.4f },
                    new WaveEnemyGroup { Kind = EnemyKind.FlyingBat, Count = 6, SpawnPoint = 1, Interval = 0.35f },
                    new WaveEnemyGroup { Kind = EnemyKind.Orc, Count = 5, SpawnPoint = 0, Interval = 0.8f },
                    new WaveEnemyGroup { Kind = EnemyKind.Tank, Count = 4, SpawnPoint = 0, Interval = 1.3f },
                    new WaveEnemyGroup { Kind = EnemyKind.DarkMage, Count = 4, SpawnPoint = 1, Interval = 1.0f },
                    new WaveEnemyGroup { Kind = EnemyKind.Boss, Count = 2, SpawnPoint = 0, Interval = 2.2f }
                }
            }
        };

        /// <summary>Gets all wave definitions.</summary>
        public static IReadOnlyList<WaveDef> All => Waves;

        /// <summary>Gets total wave count.</summary>
        public static int Count => Waves.Length;

        /// <summary>Gets a wave definition by zero-based index with clamping.</summary>
        /// <param name="index">Wave index.</param>
        /// <returns>Wave definition.</returns>
        public static WaveDef Get(int index)
        {
            int clamped = Math.Max(0, Math.Min(Waves.Length - 1, index));
            return Waves[clamped];
        }
    }
}
