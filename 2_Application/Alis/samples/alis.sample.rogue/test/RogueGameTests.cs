// --------------------------------------------------------------------------
//  File:RogueGameTests.cs
//  Alis: Rogue sample - deterministic gameplay, systems and localization tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Xunit;

namespace Alis.Sample.Rogue.Test
{
    /// <summary>
    ///     Verifies Rogue dungeon generation, movement, combat, treasure, portals, enemies,
    ///     abilities, upgrades, equipment, inventory, localization and menus.
    /// </summary>
    public class RogueGameTests
    {
        /// <summary>Verifies starting a run creates a full dungeon floor and fresh hero state.</summary>
        [Fact]
        public void StartGame_ShouldPopulateFloor()
        {
            RogueGame game = new RogueGame();
            Assert.Equal(RogueScreen.Menu, game.Screen);
            Assert.Equal(1, game.HeroLevel);
            Assert.Equal(RogueGame.BaseMaxHealth, game.MaxHealth);
            Assert.Equal(2, game.Potions);
            game.StartGame();
            Assert.Equal(RogueScreen.Playing, game.Screen);
            Assert.Equal(1, game.Level);
            Assert.Equal(game.MaxHealth, game.Health);
            Assert.Equal(game.MaxEnergy, game.Energy);
            Assert.NotEmpty(game.Treasures);
            Assert.NotEmpty(game.Enemies);
            Assert.NotEmpty(game.Chests);
            Assert.False(game.ExitOpen);
            Assert.Equal(3, game.InventoryEntries.Count);
            Assert.Empty(game.Backpack);
            Assert.Empty(game.Upgrades);
        }

        /// <summary>Verifies walls block player movement.</summary>
        [Fact]
        public void Update_Movement_ShouldStayInsideWallBounds()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(RogueGame.BoardX + RogueGame.TileSize * 1.5f,
                RogueGame.BoardY + RogueGame.TileSize * 1.5f);
            for (int i = 0; i < 20; i++)
            {
                game.Update(0.05f, -1f, 0f);
            }

            Assert.True(game.PlayerX >= RogueGame.BoardX + RogueGame.TileSize);
            Assert.True(game.PlayerX > 0f);
        }

        /// <summary>Verifies movement updates facing direction and walking state.</summary>
        [Fact]
        public void Update_Movement_ShouldUpdateFacingDirection()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.Update(0.05f, -1f, 0f);
            Assert.Equal(RogueDirection.Left, game.FacingDirection);
            Assert.True(game.IsMoving);
            game.Update(0.05f, 0f, 1f);
            Assert.Equal(RogueDirection.Down, game.FacingDirection);
            game.Update(0.05f, 1f, 0f);
            Assert.Equal(RogueDirection.Right, game.FacingDirection);
            game.Update(0.05f, 0f, -1f);
            Assert.Equal(RogueDirection.Up, game.FacingDirection);
            game.Update(0.05f, 0f, 0f);
            Assert.False(game.IsMoving);
        }

        /// <summary>Verifies melee attacks damage and defeat enemies and award score/XP.</summary>
        [Fact]
        public void Attack_ShouldDamageAndDefeatEnemy()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 400f);
            game.AddEnemyForTest(640f, 400f, 0);
            RogueEnemy enemy = game.Enemies[0];
            int startingHealth = enemy.Health;
            Assert.True(game.Attack());
            Assert.True(enemy.Health < startingHealth);
            Assert.False(game.Attack());

            int safety = 0;
            while (enemy.Alive && safety++ < 20)
            {
                game.Update(0.5f, 0f, 0f);
                game.Attack();
            }

            Assert.False(enemy.Alive);
            Assert.True(game.Score >= 35);
            Assert.True(game.Kills >= 1);
            Assert.True(game.Experience > 0 || game.Screen == RogueScreen.LevelUp);
        }

        /// <summary>Verifies treasure collection opens the exit and advances floors.</summary>
        [Fact]
        public void Update_CollectTreasuresAndExit_ShouldAdvanceFloor()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            for (int i = 0; i < game.Treasures.Count; i++)
            {
                RogueTreasure treasure = game.Treasures[i];
                game.SetPlayerForTest(treasure.X, treasure.Y);
                game.Update(0.016f, 0f, 0f);
            }

            Assert.True(game.ExitOpen);
            Assert.Equal(game.TotalTreasures, game.CollectedTreasures);
            game.SetPlayerForTest(game.ExitX, game.ExitY);
            game.Update(0.016f, 0f, 0f);
            Assert.Equal(2, game.Level);
            Assert.Equal(RogueTheme.FloodedHalls, game.Theme);
            Assert.Equal(RogueScreen.Playing, game.Screen);
        }

        /// <summary>Verifies clearing the final floor after defeating the boss opens victory.</summary>
        [Fact]
        public void Update_ClearFinalFloor_ShouldWin()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.SetLevelForTest(RogueGame.FinalLevel);
            Assert.True(game.IsBossAlive);
            for (int i = 0; i < game.Treasures.Count; i++)
            {
                RogueTreasure treasure = game.Treasures[i];
                game.SetPlayerForTest(treasure.X, treasure.Y);
                game.Update(0.016f, 0f, 0f);
            }

            Assert.False(game.ExitOpen);
            game.ClearEnemiesForTest();
            game.Update(0.016f, 0f, 0f);
            Assert.True(game.ExitOpen);
            game.SetPlayerForTest(game.ExitX, game.ExitY);
            game.Update(0.016f, 0f, 0f);
            Assert.Equal(RogueScreen.Victory, game.Screen);
        }

        /// <summary>Verifies enemy contact drains health and ends the run.</summary>
        [Fact]
        public void Update_EnemyContact_ShouldDamageAndGameOver()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetHealthForTest(1);
            game.SetPlayerForTest(600f, 400f);
            game.AddEnemyForTest(600f, 400f, 0);
            game.Update(0.016f, 0f, 0f);
            Assert.Equal(RogueScreen.GameOver, game.Screen);
            Assert.Equal(0, game.Health);
            Assert.Equal("notify.game_over", game.NotificationKey);
        }

        /// <summary>Verifies pause, resume, inventory, help and menu transitions.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.Pause();
            Assert.Equal(RogueScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(RogueScreen.Playing, game.Screen);
            game.OpenInventory();
            Assert.Equal(RogueScreen.Inventory, game.Screen);
            game.CloseInventory();
            Assert.Equal(RogueScreen.Playing, game.Screen);
            game.Pause();
            game.OpenInventory();
            Assert.Equal(RogueScreen.Inventory, game.Screen);
            game.CloseInventory();
            Assert.Equal(RogueScreen.Paused, game.Screen);
            game.Resume();
            game.OpenHelp();
            Assert.Equal(RogueScreen.Help, game.Screen);
            game.CloseHelp();
            Assert.Equal(RogueScreen.Playing, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(RogueScreen.Menu, game.Screen);
        }

        /// <summary>Verifies localization tables have the same keys and placeholders in all languages.</summary>
        [Fact]
        public void Localization_ShouldProvideSameKeysAndPlaceholdersInAllThreeLanguages()
        {
            Language previous = RogueLoc.Current;
            try
            {
                RogueLoc.SetLanguage(Language.English);
                IReadOnlyDictionary<string, string> english = RogueLoc.Table(Language.English);
                IReadOnlyDictionary<string, string> spanish = RogueLoc.Table(Language.Spanish);
                IReadOnlyDictionary<string, string> french = RogueLoc.Table(Language.French);
                Assert.NotEmpty(english);
                Assert.Equal(english.Count, spanish.Count);
                Assert.Equal(english.Count, french.Count);
                Regex placeholders = new Regex(@"\{[0-9]+\}");
                foreach (KeyValuePair<string, string> pair in english)
                {
                    Assert.False(string.IsNullOrWhiteSpace(pair.Value));
                    Assert.True(spanish.ContainsKey(pair.Key), "Missing Spanish key: " + pair.Key);
                    Assert.True(french.ContainsKey(pair.Key), "Missing French key: " + pair.Key);
                    Assert.False(string.IsNullOrWhiteSpace(spanish[pair.Key]));
                    Assert.False(string.IsNullOrWhiteSpace(french[pair.Key]));
                    string expected = NormalizePlaceholders(placeholders, pair.Value);
                    Assert.Equal(expected, NormalizePlaceholders(placeholders, spanish[pair.Key]));
                    Assert.Equal(expected, NormalizePlaceholders(placeholders, french[pair.Key]));
                }

                Assert.True(RogueLoc.HasKey("menu.new_run"));
                Assert.True(RogueLoc.HasKey("hud.controls"));
                Assert.True(RogueLoc.HasKey("levelup.title"));
                Assert.True(RogueLoc.HasKey("inventory.hint"));
                Assert.True(RogueLoc.HasKey("floor.4.name"));
                Assert.True(RogueLoc.HasKey("enemy.boss.name"));
                Assert.True(RogueLoc.HasKey("ability.blink.desc"));
            }
            finally
            {
                RogueLoc.SetLanguage(previous);
            }
        }

        /// <summary>Verifies every data catalog key exists in all three languages.</summary>
        [Fact]
        public void Localization_ShouldCoverAllDataCatalogKeys()
        {
            Language previous = RogueLoc.Current;
            try
            {
                RogueLoc.SetLanguage(Language.English);
                for (int i = 0; i < RogueItemCatalog.Bases.Count; i++)
                {
                    RogueItemBase item = RogueItemCatalog.Bases[i];
                    Assert.True(RogueLoc.HasKey(item.NameKey), "Missing item key: " + item.NameKey);
                }

                foreach (EquipmentRarity rarity in Enum.GetValues(typeof(EquipmentRarity)))
                {
                    Assert.True(RogueLoc.HasKey(RogueItemCatalog.RarityKey(rarity)));
                }

                foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
                {
                    Assert.True(RogueLoc.HasKey(RogueItemCatalog.SlotKey(slot)));
                }

                for (int i = 0; i < RogueUpgradeCatalog.All.Count; i++)
                {
                    RogueUpgradeDef upgrade = RogueUpgradeCatalog.All[i];
                    Assert.True(RogueLoc.HasKey(upgrade.NameKey), "Missing upgrade name: " + upgrade.NameKey);
                    Assert.True(RogueLoc.HasKey(upgrade.DescKey), "Missing upgrade desc: " + upgrade.DescKey);
                }

                for (int i = 0; i < RogueAbilityCatalog.All.Length; i++)
                {
                    RogueAbilityDef ability = RogueAbilityCatalog.All[i];
                    Assert.True(RogueLoc.HasKey(ability.NameKey), "Missing ability name: " + ability.NameKey);
                    Assert.True(RogueLoc.HasKey(ability.DescKey), "Missing ability desc: " + ability.DescKey);
                }

                foreach (RogueEnemyKind kind in Enum.GetValues(typeof(RogueEnemyKind)))
                {
                    Assert.True(RogueLoc.HasKey(RogueEnemyCatalog.NameKey(kind)));
                }

                for (int floor = 1; floor <= RogueGame.FinalLevel; floor++)
                {
                    Assert.True(RogueLoc.HasKey("floor." + floor + ".name"));
                }
            }
            finally
            {
                RogueLoc.SetLanguage(previous);
            }
        }

        /// <summary>Verifies language cycling, fallback and localized text resolution.</summary>
        [Fact]
        public void Localization_ShouldCycleAndResolveTexts()
        {
            Language previous = RogueLoc.Current;
            try
            {
                RogueLoc.SetLanguage(Language.English);
                Assert.Equal("New Run", RogueLoc.T("menu.new_run"));
                Assert.Equal("Nueva partida", RogueLoc.TForLanguage(Language.Spanish, "menu.new_run"));
                Assert.Equal("Nouvelle partie", RogueLoc.TForLanguage(Language.French, "menu.new_run"));
                Assert.Equal(Language.Spanish, RogueLoc.Toggle());
                Assert.Equal("Nueva partida", RogueLoc.T("menu.new_run"));
                Assert.Equal(Language.French, RogueLoc.Toggle());
                Assert.Equal("Nouvelle partie", RogueLoc.T("menu.new_run"));
                Assert.Equal(Language.English, RogueLoc.Toggle());
                RogueLoc.SetLanguage("fr-FR");
                Assert.Equal(Language.French, RogueLoc.Current);
                RogueLoc.SetLanguage("de");
                Assert.Equal(Language.English, RogueLoc.Current);
                Assert.Equal("!missing.key", RogueLoc.T("missing.key"));
                Assert.Equal("HP 5/10", RogueLoc.T("hud.health", 5, 10));
            }
            finally
            {
                RogueLoc.SetLanguage(previous);
            }
        }

        /// <summary>Verifies menus rebuild localized labels while preserving selections.</summary>
        [Fact]
        public void Menus_ShouldLocalizeWhenLanguageChanges()
        {
            Language previous = RogueLoc.Current;
            try
            {
                RogueGame game = new RogueGame();
                game.SetLanguage(Language.English);
                game.MainMenu.Select(2);
                Assert.Equal("New Run", game.MainMenu.Items[0]);
                Assert.Equal("How to Play", game.MainMenu.Items[2]);
                game.SetLanguage(Language.Spanish);
                Assert.Equal("Nueva partida", game.MainMenu.Items[0]);
                Assert.Equal("Cómo jugar", game.MainMenu.Items[2]);
                Assert.Equal(2, game.MainMenu.SelectedIndex);
                game.SetLanguage(Language.French);
                Assert.Equal("Nouvelle partie", game.MainMenu.Items[0]);
                Assert.Equal("Comment jouer", game.MainMenu.Items[2]);
            }
            finally
            {
                RogueLoc.SetLanguage(previous);
            }
        }

        /// <summary>Verifies level-up offers three distinct upgrades and applies the selected one.</summary>
        [Fact]
        public void LevelUp_ShouldOfferThreeDistinctUpgradeChoicesAndApplySelection()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            int threshold = game.NextLevelXp;
            game.GrantExperienceForTest(threshold);
            Assert.Equal(RogueScreen.LevelUp, game.Screen);
            Assert.Equal(2, game.HeroLevel);
            Assert.Equal(3, game.PendingUpgradeChoices.Count);
            HashSet<string> ids = new HashSet<string>();
            for (int i = 0; i < game.PendingUpgradeChoices.Count; i++)
            {
                Assert.True(ids.Add(game.PendingUpgradeChoices[i].Id));
            }

            Assert.Equal(0, game.LevelUpSelection);
            game.MoveLevelUpSelection(1);
            Assert.Equal(1, game.LevelUpSelection);
            game.MoveLevelUpSelection(-1);
            Assert.Equal(0, game.LevelUpSelection);
            string expectedId = game.PendingUpgradeChoices[0].Id;
            Assert.True(game.ChooseUpgrade(0));
            Assert.Equal(RogueScreen.Playing, game.Screen);
            Assert.Empty(game.PendingUpgradeChoices);
            Assert.Single(game.Upgrades);
            Assert.Equal(expectedId, game.Upgrades[0].Id);
            Assert.Equal(1, game.GetUpgradeStacks(expectedId));
            Assert.False(game.ChooseUpgrade(0));
        }

        /// <summary>Verifies several queued level-ups each grant an upgrade choice.</summary>
        [Fact]
        public void MultipleLevelUps_ShouldResolveAllChoices()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.GrantExperienceForTest(300);
            int levels = game.HeroLevel;
            Assert.True(levels > 2);
            Assert.Equal(RogueScreen.LevelUp, game.Screen);
            int choices = 0;
            while (game.Screen == RogueScreen.LevelUp)
            {
                Assert.NotEmpty(game.PendingUpgradeChoices);
                Assert.True(game.ChooseUpgrade(0));
                choices++;
                Assert.True(choices < 20);
            }

            Assert.Equal(RogueScreen.Playing, game.Screen);
            Assert.Equal(levels - 1, game.Upgrades.Count);
        }

        /// <summary>Verifies specific upgrades modify stats, potions and derived values.</summary>
        [Fact]
        public void Upgrades_ShouldModifyStatsAndAbilities()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            int maxHealth = game.MaxHealth;
            int attack = game.AttackPower;
            int defense = game.Defense;
            int energy = game.MaxEnergy;
            int crit = game.CritChance;
            int speed = (int) game.MoveSpeed;
            float baseCooldown = game.GetAbilityCooldown(RogueAbilityKind.Whirlwind);
            int potions = game.Potions;

            game.ApplyUpgradeForTest(GetUpgrade("vital_heart"));
            Assert.Equal(maxHealth + 4, game.MaxHealth);
            game.ApplyUpgradeForTest(GetUpgrade("honed_edge"));
            Assert.Equal(attack + 2, game.AttackPower);
            game.ApplyUpgradeForTest(GetUpgrade("iron_skin"));
            Assert.Equal(defense + 1, game.Defense);
            game.ApplyUpgradeForTest(GetUpgrade("deep_reservoir"));
            Assert.Equal(energy + 25, game.MaxEnergy);
            game.ApplyUpgradeForTest(GetUpgrade("eagle_eye"));
            Assert.Equal(crit + 8, game.CritChance);
            game.ApplyUpgradeForTest(GetUpgrade("swift_boots"));
            Assert.True(game.MoveSpeed > speed);
            game.ApplyUpgradeForTest(GetUpgrade("alchemist"));
            Assert.Equal(potions + 1, game.Potions);
            game.ApplyUpgradeForTest(GetUpgrade("battle_focus"));
            Assert.True(game.GetAbilityCooldown(RogueAbilityKind.Whirlwind) < baseCooldown);
            game.ApplyUpgradeForTest(GetUpgrade("arcane_fury"));
            Assert.Equal(25, game.AbilityPowerPercent);
            game.ApplyUpgradeForTest(GetUpgrade("wide_arc"));
            Assert.Equal(25, game.AreaPercent);
            game.ApplyUpgradeForTest(GetUpgrade("gilded_luck"));
            Assert.Equal(25, game.GoldBonusPercent);
        }

        /// <summary>Verifies equipping, swapping and unequipping updates stats and inventory rows.</summary>
        [Fact]
        public void Equipment_ShouldEquipSwapAndUnequipWithStats()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            int baseAttack = game.AttackPower;
            RogueItem sword = RogueItemCatalog.FromBase(FindBase("iron_sword"), EquipmentRarity.Common);
            Assert.True(game.PickUpItem(sword, false));
            Assert.Equal(4, game.InventoryEntries.Count);
            Assert.True(game.ActivateInventoryEntry(3));
            Assert.Equal(sword, game.EquippedWeapon);
            Assert.Equal(baseAttack + sword.Attack, game.AttackPower);
            Assert.Empty(game.Backpack);
            Assert.Equal(3, game.InventoryEntries.Count);
            Assert.True(game.ActivateInventoryEntry(0));
            Assert.Null(game.EquippedWeapon);
            Assert.Single(game.Backpack);
            Assert.Equal(baseAttack, game.AttackPower);

            RogueItem leather = RogueItemCatalog.FromBase(FindBase("leather_vest"), EquipmentRarity.Common);
            RogueItem chain = RogueItemCatalog.FromBase(FindBase("chain_mail"), EquipmentRarity.Common);
            Assert.True(game.PickUpItem(leather, false));
            Assert.True(game.PickUpItem(chain, false));
            int baseDefense = game.Defense;
            int baseMaxHealth = game.MaxHealth;
            int leatherRow = FindInventoryRow(game, leather);
            Assert.True(game.ActivateInventoryEntry(leatherRow));
            Assert.Equal(leather, game.EquippedArmor);
            Assert.Equal(baseDefense + leather.Defense, game.Defense);
            Assert.Equal(baseMaxHealth + leather.Health, game.MaxHealth);
            int chainRow = FindInventoryRow(game, chain);
            Assert.True(game.ActivateInventoryEntry(chainRow));
            Assert.Equal(chain, game.EquippedArmor);
            Assert.Equal(baseDefense + chain.Defense, game.Defense);
            Assert.Equal(baseMaxHealth + chain.Health, game.MaxHealth);
            Assert.Contains(game.Backpack, item => ReferenceEquals(item, leather));
            Assert.True(game.Unequip(EquipmentSlot.Armor));
            Assert.Null(game.EquippedArmor);
            Assert.Contains(game.Backpack, item => ReferenceEquals(item, chain));
            Assert.Equal(baseDefense, game.Defense);
        }

        /// <summary>Verifies a full backpack salvages extra equipment into gold.</summary>
        [Fact]
        public void Equipment_WhenBackpackFull_ShouldSalvageIntoGold()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            RogueItemBase dagger = FindBase("rusty_dagger");
            for (int i = 0; i < RogueGame.BackpackCapacity; i++)
            {
                Assert.True(game.PickUpItem(RogueItemCatalog.FromBase(dagger, EquipmentRarity.Common), false));
            }

            Assert.Equal(RogueGame.BackpackCapacity, game.Backpack.Count);
            int goldBefore = game.Gold;
            RogueItem extra = RogueItemCatalog.FromBase(dagger, EquipmentRarity.Rare);
            Assert.False(game.PickUpItem(extra, false));
            Assert.True(game.Gold > goldBefore);
            Assert.Equal("notify.backpack_full", game.NotificationKey);
        }

        /// <summary>Verifies generated items are localized, deterministic and scale with rarity.</summary>
        [Fact]
        public void EquipmentCatalog_ShouldGenerateLocalizedDeterministicItems()
        {
            Language previous = RogueLoc.Current;
            try
            {
                RogueLoc.SetLanguage(Language.English);
                RogueRandom first = new RogueRandom(4242u);
                RogueRandom second = new RogueRandom(4242u);
                for (int floor = 1; floor <= RogueGame.FinalLevel; floor++)
                {
                    RogueItem a = RogueItemCatalog.Create(floor, ref first);
                    RogueItem b = RogueItemCatalog.Create(floor, ref second);
                    Assert.Equal(a.BaseId, b.BaseId);
                    Assert.Equal(a.Rarity, b.Rarity);
                    Assert.Equal(a.Attack, b.Attack);
                    Assert.False(string.IsNullOrWhiteSpace(a.DisplayName));
                    Assert.DoesNotContain("!", a.DisplayName);
                    Assert.DoesNotContain("!", a.StatsText);
                    Assert.True(a.Value > 0);
                }

                RogueItemBase baseItem = FindBase("iron_sword");
                RogueItem common = RogueItemCatalog.FromBase(baseItem, EquipmentRarity.Common);
                RogueItem legendary = RogueItemCatalog.FromBase(baseItem, EquipmentRarity.Legendary);
                Assert.Equal(common.Attack * 3, legendary.Attack);
                Assert.True(legendary.Value > common.Value);
            }
            finally
            {
                RogueLoc.SetLanguage(previous);
            }
        }

        /// <summary>Verifies Whirlwind damages nearby enemies, spends energy and starts a cooldown.</summary>
        [Fact]
        public void Whirlwind_ShouldDamageNearbyEnemiesAndStartCooldown()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 400f);
            game.AddEnemyForTest(640f, 400f, 0);
            game.AddEnemyForTest(560f, 400f, 0);
            int healthA = game.Enemies[0].Health;
            int healthB = game.Enemies[1].Health;
            int energy = game.Energy;
            Assert.True(game.UseWhirlwind());
            Assert.True(game.Enemies[0].Health < healthA);
            Assert.True(game.Enemies[1].Health < healthB);
            Assert.Equal(energy - game.GetAbilityCost(RogueAbilityKind.Whirlwind), game.Energy);
            Assert.True(game.GetAbilityCooldownRemaining(RogueAbilityKind.Whirlwind) > 0f);
            Assert.False(game.UseWhirlwind());
        }

        /// <summary>Verifies Shadow Bolt fires a projectile that damages the first enemy hit.</summary>
        [Fact]
        public void ShadowBolt_ShouldFireProjectileAndDamageEnemy()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(game.PlayerX, game.PlayerY);
            game.AddEnemyForTest(game.PlayerX + 60f, game.PlayerY, 0);
            int health = game.Enemies[0].Health;
            int energy = game.Energy;
            Assert.True(game.UseShadowBolt());
            Assert.NotEmpty(game.Projectiles);
            Assert.Equal(energy - game.GetAbilityCost(RogueAbilityKind.ShadowBolt), game.Energy);
            for (int i = 0; i < 12 && game.Enemies[0].Alive; i++)
            {
                game.Update(0.05f, 0f, 0f);
            }

            Assert.True(game.Enemies[0].Health < health);
        }

        /// <summary>Verifies Blink dashes forward and grants brief invulnerability.</summary>
        [Fact]
        public void Blink_ShouldMoveAndGrantInvulnerability()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            float startX = game.PlayerX;
            int energy = game.Energy;
            Assert.True(game.UseBlink());
            Assert.True(game.PlayerX > startX + 10f);
            Assert.True(game.Invulnerable > 0f);
            Assert.Equal(energy - game.GetAbilityCost(RogueAbilityKind.Blink), game.Energy);
            game.SetHealthForTest(1);
            game.AddEnemyForTest(game.PlayerX, game.PlayerY, 0);
            game.Update(0.016f, 0f, 0f);
            Assert.Equal(1, game.Health);
            Assert.Equal(RogueScreen.Playing, game.Screen);
        }

        /// <summary>Verifies energy regenerates smoothly over multiple frames.</summary>
        [Fact]
        public void Energy_ShouldRegenerateOverTime()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetEnergyForTest(0);
            for (int i = 0; i < 60; i++)
            {
                game.Update(0.05f, 0f, 0f);
            }

            Assert.True(game.Energy > 0);
            Assert.True(game.Energy <= game.MaxEnergy);
        }

        /// <summary>Verifies abilities reject when energy is insufficient.</summary>
        [Fact]
        public void Abilities_WithoutEnergy_ShouldRejectWithNotification()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.SetEnergyForTest(0);
            Assert.False(game.UseWhirlwind());
            Assert.Equal("notify.no_energy", game.NotificationKey);
            Assert.Equal(0f, game.GetAbilityCooldownRemaining(RogueAbilityKind.Whirlwind));
            Assert.Empty(game.Projectiles);
        }

        /// <summary>Verifies supply chests open on interaction and grant equipment and gold.</summary>
        [Fact]
        public void Interact_ShouldOpenNearbyChestAndGrantLoot()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            Assert.NotEmpty(game.Chests);
            RogueChest chest = game.Chests[0];
            game.SetPlayerForTest(chest.X, chest.Y);
            int goldBefore = game.Gold;
            Assert.True(game.Interact());
            Assert.True(chest.Opened);
            Assert.NotEmpty(game.Backpack);
            Assert.True(game.Gold > goldBefore);
            Assert.Equal("notify.chest_opened", game.NotificationKey);
            Assert.False(game.Interact());
        }

        /// <summary>Verifies potion healing, limits and notifications.</summary>
        [Fact]
        public void Potion_ShouldHealAndRespectLimits()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.SetHealthForTest(1);
            int potions = game.Potions;
            Assert.True(game.UsePotion());
            Assert.True(game.Health > 1);
            Assert.Equal(potions - 1, game.Potions);
            game.SetHealthForTest(game.MaxHealth);
            Assert.False(game.UsePotion());
            Assert.Equal("notify.potion_full", game.NotificationKey);
            game.SetHealthForTest(1);
            while (game.Potions > 0)
            {
                game.SetHealthForTest(1);
                Assert.True(game.UsePotion());
            }

            game.SetHealthForTest(1);
            Assert.False(game.UsePotion());
            Assert.Equal("notify.potion_none", game.NotificationKey);
        }

        /// <summary>Verifies each floor has the expected theme and only the final floor has a boss.</summary>
        [Fact]
        public void Floors_ShouldHaveThemesAndOnlyFinalFloorBoss()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            for (int floor = 1; floor <= RogueGame.FinalLevel; floor++)
            {
                game.SetLevelForTest(floor);
                Assert.Equal(floor, game.Level);
                Assert.Equal("floor." + floor + ".name", game.FloorNameKey);
                Assert.Equal(floor == RogueGame.FinalLevel, game.IsBossAlive);
                Assert.NotEmpty(game.Treasures);
                Assert.NotEmpty(game.Enemies);
                Assert.NotEmpty(game.Chests);
            }

            Assert.Equal(RogueTheme.ThroneOfAsh, game.Theme);
            game.SetLevelForTest(1);
            Assert.Equal(RogueTheme.Cellar, game.Theme);
            game.SetLevelForTest(2);
            Assert.Equal(RogueTheme.FloodedHalls, game.Theme);
            game.SetLevelForTest(3);
            Assert.Equal(RogueTheme.EmberCatacombs, game.Theme);
        }

        /// <summary>Verifies enemy defeats spawn collectible drops.</summary>
        [Fact]
        public void EnemyDefeat_ShouldDropCollectibleLoot()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 400f);
            game.AddEnemyForTest(640f, 400f, 0);
            RogueEnemy enemy = game.Enemies[0];
            int safety = 0;
            while (enemy.Alive && safety++ < 20)
            {
                game.Update(0.5f, 0f, 0f);
                game.Attack();
                if (game.Screen == RogueScreen.LevelUp)
                {
                    break;
                }
            }

            Assert.False(enemy.Alive);
            Assert.NotEmpty(game.Drops);
            RogueDrop goldDrop = null;
            for (int i = 0; i < game.Drops.Count; i++)
            {
                if (game.Drops[i].Kind == RogueDropKind.Gold)
                {
                    goldDrop = game.Drops[i];
                    break;
                }
            }

            Assert.NotNull(goldDrop);
            int goldBefore = game.Gold;
            game.SetPlayerForTest(goldDrop.X, goldDrop.Y);
            game.Update(0.016f, 0f, 0f);
            Assert.True(goldDrop.Collected);
            Assert.True(game.Gold > goldBefore);
        }

        /// <summary>
        /// Normalizes the placeholders using the specified regex
        /// </summary>
        /// <param name="regex">The regex</param>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string NormalizePlaceholders(Regex regex, string value)
        {
            MatchCollection matches = regex.Matches(value ?? string.Empty);
            List<string> found = new List<string>();
            for (int i = 0; i < matches.Count; i++)
            {
                found.Add(matches[i].Value);
            }

            found.Sort(StringComparer.Ordinal);
            return string.Join(",", found);
        }

        /// <summary>
        /// Gets the upgrade using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <exception cref="InvalidOperationException"></exception>
        /// <returns>The rogue upgrade def</returns>
        private static RogueUpgradeDef GetUpgrade(string id)
        {
            for (int i = 0; i < RogueUpgradeCatalog.All.Count; i++)
            {
                if (RogueUpgradeCatalog.All[i].Id == id)
                {
                    return RogueUpgradeCatalog.All[i];
                }
            }

            throw new InvalidOperationException("Missing upgrade: " + id);
        }

        /// <summary>
        /// Finds the base using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <exception cref="InvalidOperationException"></exception>
        /// <returns>The rogue item base</returns>
        private static RogueItemBase FindBase(string id)
        {
            for (int i = 0; i < RogueItemCatalog.Bases.Count; i++)
            {
                if (RogueItemCatalog.Bases[i].Id == id)
                {
                    return RogueItemCatalog.Bases[i];
                }
            }

            throw new InvalidOperationException("Missing base item: " + id);
        }

        /// <summary>
        /// Finds the inventory row using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="item">The item</param>
        /// <exception cref="InvalidOperationException">Item is not present in the inventory rows.</exception>
        /// <returns>The int</returns>
        private static int FindInventoryRow(RogueGame game, RogueItem item)
        {
            for (int i = 0; i < game.InventoryEntries.Count; i++)
            {
                if (ReferenceEquals(game.InventoryEntries[i].Item, item))
                {
                    return i;
                }
            }

            throw new InvalidOperationException("Item is not present in the inventory rows.");
        }
    }
}
