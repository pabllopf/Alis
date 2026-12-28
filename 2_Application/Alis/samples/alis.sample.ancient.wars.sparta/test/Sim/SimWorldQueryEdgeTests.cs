//  --------------------------------------------------------------------------
//  File:SimWorldQueryEdgeTests.cs
//  Alis Sample RTS - counters, fog queries, entity lookup, resources and loadouts
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests defensive branches and query helpers on <see cref="SimWorld" />.</summary>
    public class SimWorldQueryEdgeTests
    {
        /// <summary>
        /// Teams the mission
        /// </summary>
        /// <returns>The mission</returns>
        private static MissionDef TeamMission()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            mission.Players[0].Team = 1;
            mission.Players[1].Team = 1;
            mission.Players.Add(new PlayerDef
            {
                Id = 2, Name = new LocalizedText("Egyptians", "Egipcios", "Égyptiens"),
                Faction = "egyptians", Human = false, Team = 0, Gold = 500, Wood = 500, Food = 500
            });
            return mission;
        }

        /// <summary>Death/destruction counters ignore malformed keys and filter by owner and definition.</summary>
        [Fact]
        public void Counters_ShouldFilterAndIgnoreMalformedKeys()
        {
            SimWorld world = TestWorld.Create();
            world.UnitDeaths["0:hoplite"] = 2;
            world.UnitDeaths["1:immortal"] = 3;
            world.UnitDeaths["bad"] = 4;
            world.UnitDeaths["oops:hoplite"] = 5;
            world.UnitDeaths[":hoplite"] = 6;
            world.BuildingDestructions["0:acropolis"] = 1;
            world.BuildingDestructions["1:tachara"] = 4;
            world.BuildingDestructions["x:tachara"] = 7;

            Assert.Equal(2, world.CountUnitDeaths(0, "hoplite"));
            Assert.Equal(2, world.CountUnitDeaths(0, string.Empty));
            Assert.Equal(2, world.CountUnitDeaths(0, null));
            Assert.Equal(5, world.CountUnitDeaths(-1, string.Empty));
            Assert.Equal(3, world.CountUnitDeaths(1, "immortal"));
            Assert.Equal(0, world.CountUnitDeaths(2, string.Empty));
            Assert.Equal(1, world.CountBuildingDestructions(0, "acropolis"));
            Assert.Equal(4, world.CountBuildingDestructions(1, "tachara"));
            Assert.Equal(5, world.CountBuildingDestructions(-1, null));
            world.UnitDeaths.Clear();
            world.BuildingDestructions.Clear();
        }

        /// <summary>Fog queries combine allied visibility, remembered explored cells, footprint visibility and hidden units.</summary>
        [Fact]
        public void VisibilityQueries_ShouldCombineAlliesFootprintsAndUnitExceptions()
        {
            SimWorld world = TestWorld.Create(TeamMission());
            Unit own = TestWorld.AddUnit(world, "hoplite", 0, 5.5f, 5.5f);
            Unit ally = TestWorld.AddUnit(world, "hoplite", 1, 10.5f, 10.5f);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 2, 30.5f, 20.5f);
            Unit boarded = TestWorld.AddUnit(world, "hoplite", 2, 5.5f, 5.5f);
            Unit crew = TestWorld.AddUnit(world, "hoplite", 2, 5.5f, 5.5f);
            boarded.BoardedIn = own.Id;
            crew.CrewOf = own.Id;
            world.UpdateVisibility();

            Assert.False(world.IsUnitVisibleTo(null, 0));
            Assert.True(world.IsUnitVisibleTo(own, 0));
            Assert.True(world.IsUnitVisibleTo(ally, 0));
            Assert.False(world.IsUnitVisibleTo(enemy, 0));
            Assert.False(world.IsUnitVisibleTo(boarded, 0));
            Assert.False(world.IsUnitVisibleTo(crew, 0));
            world.VisibilityFor(0).Reveal(enemy.Pos, 1f);
            Assert.True(world.IsUnitVisibleTo(enemy, 0));
            Assert.False(world.IsUnitVisibleTo(enemy, 1) == false);
            Assert.True(world.VisibilityFor(0).IsVisible(5, 5));
            Assert.False(world.VisibilityFor(0).IsVisible(10, 10));
            Assert.True(world.IsCellVisibleTo(0, 10, 10));
            Assert.True(world.IsCellExploredTo(0, 10, 10));

            Building enemyBuilding = world.SpawnBuilding("tachara", 2, 18, 22, true);
            Assert.True(world.IsBuildingVisibleTo(null, 0));
            Assert.False(world.IsBuildingVisibleTo(enemyBuilding, 0));
            world.VisibilityFor(0).ClearVisible();
            Assert.False(world.IsBuildingVisibleTo(enemyBuilding, 0));
            world.VisibilityFor(0).Reveal(new Vector2(enemyBuilding.Col + 0.5f, enemyBuilding.Row + 0.5f), 0.4f);
            Assert.True(world.IsBuildingVisibleTo(enemyBuilding, 0));
            Assert.True(world.IsBuildingVisibleTo(enemyBuilding, 99));
            Assert.True(world.IsBuildingVisibleTo(enemyBuilding, -1));

            world.VisibilityFor(0).ClearVisible();
            world.VisibilityFor(0).Reveal(new Vector2(2.5f, 2.5f), 0.4f);
            world.VisibilityFor(0).ClearVisible();
            Assert.Equal(VisibilityState.Explored, world.GetVisibilityState(0, 2, 2));
            Assert.True(world.IsCellExploredTo(0, 2, 2));
            Assert.False(world.IsCellVisibleTo(0, 2, 2));
            Assert.Equal(VisibilityState.Explored, world.GetVisibilityState(1, 2, 2));
            Assert.Equal(VisibilityState.Visible, world.GetVisibilityState(-1, 10, 10));
            Assert.Equal(VisibilityState.Visible, world.GetVisibilityState(99, 10, 10));
            Assert.True(world.IsCellVisibleTo(-1, 0, 0));
            Assert.True(world.IsCellVisibleTo(99, 0, 0));
            Assert.True(world.IsCellExploredTo(-1, 0, 0));
            Assert.False(world.IsPositionVisibleTo(new Vector2(2.5f, 2.5f), 0));
            Assert.True(world.IsPositionVisibleTo(new Vector2(2.5f, 2.5f), -1));
        }

        /// <summary>Entity resolution handles units, buildings, nodes and corpses and rejects boarded or removed entities.</summary>
        [Fact]
        public void TryGetEntity_ShouldResolveAllEntityKindsAndRejectInactiveOnes()
        {
            MissionDef mission = TestWorld.FlatMission(20, 14);
            TestWorld.AddGoldNode(mission, 5, 5);
            SimWorld world = SimWorld.Create(TestWorld.Database(), mission);
            Unit unit = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            Building building = TestWorld.FindBuilding(world, 0, "acropolis");
            ResourceNode node = world.Nodes.Single();
            Corpse corpse = new Corpse { Id = world.NextId(), Pos = new Vector2(9.5f, 9.5f), VictimOwnerId = 0, Loadout = new Loadout("sword", null, null), TimeLeft = 5f };
            world.Corpses.Add(corpse);
            world.CorpsesById[corpse.Id] = corpse;
            Loadout loadout = new Loadout("short_spear", null, null);

            Assert.True(world.TryGetEntity(unit.Id, out Vector2 position, out float radius, out int owner, out bool isBuilding));
            Assert.Equal(unit.Pos, position);
            Assert.Equal(SimConstants.UnitRadius, radius, 3);
            Assert.Equal(0, owner);
            Assert.False(isBuilding);
            Assert.True(world.TryGetEntity(building.Id, out position, out radius, out owner, out isBuilding));
            Assert.Equal(building.Center, position);
            Assert.True(isBuilding);
            Assert.Equal(0, owner);
            Assert.True(world.TryGetEntity(node.Id, out position, out radius, out owner, out isBuilding));
            Assert.Equal(node.Center, position);
            Assert.Equal(-1, owner);
            Assert.False(isBuilding);
            Assert.True(world.TryGetEntity(corpse.Id, out position, out radius, out owner, out isBuilding));
            Assert.Equal(corpse.Pos, position);
            Assert.Equal(0, owner);
            Assert.False(world.TryGetEntity(99999, out _, out _, out _, out _));

            unit.BoardedIn = building.Id;
            Assert.False(world.TryGetEntity(unit.Id, out _, out _, out _, out _));
            unit.BoardedIn = -1;
            unit.CrewOf = building.Id;
            Assert.False(world.TryGetEntity(unit.Id, out _, out _, out _, out _));
            unit.CrewOf = -1;
            unit.IsDead = true;
            Assert.False(world.TryGetEntity(unit.Id, out _, out _, out _, out _));
            building.IsDead = true;
            Assert.False(world.TryGetEntity(building.Id, out _, out _, out _, out _));
            node.Depleted = true;
            Assert.False(world.TryGetEntity(node.Id, out _, out _, out _, out _));
            Assert.False(world.TryGetNode(node.Id, out _));
            corpse.Removed = true;
            Assert.False(world.TryGetEntity(corpse.Id, out _, out _, out _, out _));
            Assert.False(world.TryGetCorpse(corpse.Id, out _));
            Assert.True(world.TryGetCorpse(corpse.Id, out _) == false);
            Assert.Equal(loadout.GetHashCode(), new Loadout("short_spear", null, null).GetHashCode());
        }

        /// <summary>Resource operations respect storage caps, affordability, tracking flags and storage-cover rules.</summary>
        [Fact]
        public void ResourcesAndStorage_ShouldRespectCapsOwnershipAndCoverage()
        {
            BuildingDef all = new BuildingDef { StorageResource = "all", StorageBonus = 100 };
            BuildingDef gold = new BuildingDef { StorageResource = "gold", StorageBonus = 50 };
            BuildingDef wood = new BuildingDef { StorageResource = "wood", StorageBonus = 60 };
            BuildingDef food = new BuildingDef { StorageResource = "food", StorageBonus = 70 };
            BuildingDef goldWood = new BuildingDef { StorageResource = "goldWood", StorageBonus = 80 };
            BuildingDef unknown = new BuildingDef { StorageResource = "mana", StorageBonus = 90 };
            Assert.False(SimWorld.StorageCovers(null, ResourceKind.Gold));
            Assert.True(SimWorld.StorageCovers(all, ResourceKind.Gold));
            Assert.True(SimWorld.StorageCovers(gold, ResourceKind.Gold));
            Assert.False(SimWorld.StorageCovers(gold, ResourceKind.Wood));
            Assert.True(SimWorld.StorageCovers(wood, ResourceKind.Wood));
            Assert.True(SimWorld.StorageCovers(food, ResourceKind.Food));
            Assert.True(SimWorld.StorageCovers(goldWood, ResourceKind.Gold));
            Assert.True(SimWorld.StorageCovers(goldWood, ResourceKind.Wood));
            Assert.False(SimWorld.StorageCovers(goldWood, ResourceKind.Food));
            Assert.False(SimWorld.StorageCovers(unknown, ResourceKind.Gold));
            BuildingDef empty = new BuildingDef { StorageResource = null, StorageBonus = 10 };
            Assert.True(SimWorld.StorageCovers(empty, ResourceKind.Food));

            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            player.Gold = 0f;
            player.Wood = 0f;
            player.Food = 0f;
            float cap = world.GetStorageCap(player, ResourceKind.Gold);
            Assert.True(cap > 0f);
            Assert.Equal(cap, world.GetStorageCap(player, ResourceKind.Gold), 3);
            Assert.Equal(world.GetStorageCap(player), new[] { ResourceKind.Gold, ResourceKind.Wood, ResourceKind.Food }.Max(k => world.GetStorageCap(player, k)), 3);
            Assert.Equal(0f, world.AddResource(player, ResourceKind.Gold, -5f), 3);
            Assert.Equal(0f, world.AddResource(player, ResourceKind.Gold, 0f), 3);
            Assert.Equal(cap, world.AddResource(player, ResourceKind.Gold, cap + 50f, true), 3);
            Assert.Equal(cap, player.Gold, 3);
            Assert.Equal(cap, player.TotalGoldCollected, 3);
            Assert.Equal(0f, world.AddResource(player, ResourceKind.Gold, 5f, true), 3);
            world.GrantResource(player, ResourceKind.Wood, 25f, true);
            Assert.Equal(25f, player.Wood, 3);
            Assert.Equal(25f, player.TotalWoodCollected, 3);
            world.GrantResource(player, ResourceKind.Food, 15f, false);
            Assert.Equal(15f, player.Food, 3);
            Assert.Equal(0f, player.TotalFoodCollected, 3);
            Assert.Equal(player.Gold, world.GetResource(player, ResourceKind.Gold), 3);
            Assert.Equal(player.Wood, world.GetResource(player, ResourceKind.Wood), 3);
            Assert.Equal(player.Food, world.GetResource(player, ResourceKind.Food), 3);
            world.SetResource(player, ResourceKind.Gold, 12f);
            world.SetResource(player, ResourceKind.Wood, 13f);
            world.SetResource(player, ResourceKind.Food, 14f);
            Assert.Equal(12f, player.Gold, 3);
            Assert.Equal(13f, player.Wood, 3);
            Assert.Equal(14f, player.Food, 3);

            Assert.False(world.CanAfford(player, 100, 100, 100));
            Assert.True(world.CanAfford(player, 12, 13, 14));
            Assert.False(world.Spend(player, 100, 1, 1));
            Assert.True(world.Spend(player, 12, 13, 14));
            Assert.Equal(0f, player.Gold, 3);

            int popCap = world.GetPopCap(player);
            Assert.True(popCap >= 0);
            Building popBuilding = world.SpawnBuilding("farm", 0, 6, 6, true);
            popBuilding.Def.PopCapBonus = 3;
            Assert.Equal(popCap + 3, world.GetPopCap(player));
            Building incomplete = world.SpawnBuilding("barracks", 0, 8, 8, false);
            Assert.Equal(1, world.CountBuildings(0, "barracks"));
            Assert.Equal(0, world.CountBuildings(0, "barracks", false));
            incomplete.Complete = true;
            Assert.Equal(1, world.CountBuildings(0, "barracks", false));
            int acropolisCount = world.CountBuildings(0, "acropolis", true);
            incomplete.BaseDefId = "acropolis";
            Assert.Equal(acropolisCount + 1, world.CountBuildings(0, "acropolis", true));
        }

        /// <summary>Alliance, crafting, unlocking and revival queries reject invalid ids and avoid duplicate events.</summary>
        [Fact]
        public void AllianceAndCraftingQueries_ShouldHandleInvalidIdsAndDuplicates()
        {
            SimWorld world = TestWorld.Create(TeamMission());
            Assert.False(world.AreAllied(-1, 0));
            Assert.False(world.AreAllied(0, 99));
            Assert.True(world.AreAllied(0, 1));
            Assert.False(world.AreAllied(0, 2));
            Assert.True(world.AreAllied(0, 0));
            Assert.False(world.AreHostile(-1, 0));
            Assert.False(world.AreHostile(0, 1));
            Assert.True(world.AreHostile(0, 2));
            Assert.False(world.AreHostile(2, 2));

            PlayerState player = world.Player(0);
            Assert.False(world.CanCraftEquipment(player, null));
            Assert.False(world.CanCraftEquipment(player, "missing"));
            Assert.False(world.CanCraftEquipment(player, "long_spear"));
            Assert.False(world.CanCraftEquipment(player, "war_axe"));
            player.Techs.Add("axe_forge");
            Assert.True(world.CanCraftEquipment(player, "war_axe"));
            player.CraftedEquipment.Add("war_axe");
            Assert.False(world.CanCraftEquipment(player, "war_axe"));
            Assert.False(world.IsEquipmentAvailable(player, "war_axe"));

            world.DrainEvents();
            world.UnlockEquipment(player, "war_axe", "crafted");
            Assert.True(player.AvailableEquipment.Contains("war_axe"));
            Assert.True(player.CraftedEquipment.Contains("war_axe"));
            Assert.Single(world.DrainEvents());
            world.UnlockEquipment(player, "war_axe", "crafted");
            Assert.Empty(world.DrainEvents());
            world.UnlockEquipment(player, "dual_swords", "salvage");
            Assert.True(player.AvailableEquipment.Contains("dual_swords"));
            Assert.Single(world.DrainEvents());
            Assert.True(world.IsEquipmentAvailable(player, "dual_swords"));
            Assert.False(world.IsEquipmentAvailable(player, "not_an_item"));

            UnitDef hero = world.Db.Unit("leonidas");
            Assert.Equal(hero.Gold * 2, SimWorld.HeroReviveGold(hero));
            Assert.Equal(hero.Wood, SimWorld.HeroReviveWood(hero));
            Assert.Equal(hero.Food, SimWorld.HeroReviveFood(hero));
        }

        /// <summary>Default loadouts fall back when the player lacks default secondary/shield equipment.</summary>
        [Fact]
        public void DefaultLoadout_ShouldDropUnavailableEquipmentAndKeepNonEditableDefaults()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            player.AvailableEquipment.Remove("aspis");
            player.AvailableEquipment.Remove("short_spear");
            UnitDef hoplite = world.Db.Unit("hoplite");
            Loadout defensive = world.DefaultLoadout(hoplite, null, player);
            Assert.Equal("long_spear", defensive.Primary);
            Assert.Equal(string.Empty, defensive.Shield);
            Assert.Equal(hoplite.DefaultSecondaryWeapon, defensive.Secondary);

            UnitDef support = world.Db.Unit("flute_player");
            Loadout supportLoadout = world.DefaultLoadout(support, null, player);
            Assert.Equal(support.DefaultPrimaryWeapon, supportLoadout.Primary);
            Assert.Equal(support.DefaultSecondaryWeapon, supportLoadout.Secondary);
            Assert.Equal(support.DefaultShield, supportLoadout.Shield);

            BuildingDef ranged = world.Db.Buildings.FirstOrDefault(b => b.TrainingMode == "ranged" && b.Trains.Count > 0);
            if (ranged != null)
            {
                UnitDef rangedUnit = world.Db.Unit(ranged.Trains[0]);
                player.AvailableEquipment.Add("short_bow");
                Loadout loadout = world.DefaultLoadout(rangedUnit, ranged, player);
                Assert.NotEmpty(loadout.Primary);
                Assert.Equal(string.Empty, loadout.Shield);
                Assert.False(loadout.Secondary == loadout.Primary);
            }
        }
    }
}
