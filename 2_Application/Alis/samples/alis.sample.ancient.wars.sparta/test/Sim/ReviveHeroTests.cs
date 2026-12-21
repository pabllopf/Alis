//  --------------------------------------------------------------------------
//  File:ReviveHeroTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Ai;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests hero death tracking, revival cost/respawn and defeat-on-hero-death missions.</summary>
    public class ReviveHeroTests
    {
        /// <summary>A fallen hero can be revived at the main building for gold and food; alive heroes reject revival.</summary>
        [Fact]
        public void ShouldReviveFallenHeroAtMainBuildingForCost()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState player = world.Player(0);
            player.Gold = 500;
            player.Wood = 500;
            player.Food = 500;
            Unit hero = TestWorld.AddUnit(world, "leonidas", 0, 20.5f, 10.5f);
            Unit killer = TestWorld.AddUnit(world, "immortal", 1, 21.5f, 10.5f);
            killer.AttackTimer = 0f;
            hero.Hp = 5f;

            Assert.True(TestWorld.RunUntil(world, () => player.FallenHeroes.Contains("leonidas"), 15f),
                "The enemy must kill the weakened hero.");

            world.Enqueue(new ReviveHeroCommand { PlayerId = 0, UnitDefId = "leonidas" });
            world.Step();

            Assert.DoesNotContain("leonidas", player.FallenHeroes);
            Unit revived = TestWorld.FindUnit(world, 0, "leonidas");
            Assert.NotNull(revived);
            Assert.Equal(340f, player.Gold, 3);
            Assert.Equal(400f, player.Food, 1);
            Assert.Equal(500f, player.Wood, 3);
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.hero_revived");

            world.Enqueue(new ReviveHeroCommand { PlayerId = 0, UnitDefId = "leonidas" });
            world.Step();
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.hero_not_fallen");
        }

        /// <summary>Revival is rejected without enough resources or without a completed main building.</summary>
        [Fact]
        public void ShouldRejectRevivalWhenResourcesOrMainBuildingAreMissing()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState player = world.Player(0);
            Unit hero = TestWorld.AddUnit(world, "leonidas", 0, 20.5f, 10.5f);
            TestWorld.AddUnit(world, "immortal", 1, 21.5f, 10.5f);
            hero.Hp = 5f;
            Assert.True(TestWorld.RunUntil(world, () => player.FallenHeroes.Contains("leonidas"), 15f));

            player.Gold = 10;
            player.Food = 10;
            world.Enqueue(new ReviveHeroCommand { PlayerId = 0, UnitDefId = "leonidas" });
            world.Step();
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.not_enough_resources_revive");
            Assert.Contains("leonidas", player.FallenHeroes);

            foreach (Building building in world.Buildings)
            {
                if (building.OwnerId == 0) building.IsDead = true;
            }

            player.Gold = 500;
            player.Food = 500;
            world.Enqueue(new ReviveHeroCommand { PlayerId = 0, UnitDefId = "leonidas" });
            world.Step();
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.hero_revive_needs_hq");
        }

        /// <summary>A mission flagged to defeat on hero death ends in defeat when the human hero falls.</summary>
        [Fact]
        public void ShouldEndMissionInDefeatWhenHeroDiesAndFlagIsSet()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            mission.DefeatOnHeroDeath = true;
            mission.InitialUnits.Add(new StartUnitDef { Def = "leonidas", Owner = 0, X = 20.5f, Y = 10.5f });
            SimWorld world = TestWorld.Create(mission);
            Unit hero = TestWorld.FindUnit(world, 0, "leonidas");
            hero.Hp = 5f;
            TestWorld.AddUnit(world, "immortal", 1, 21.5f, 10.5f);

            Assert.True(TestWorld.RunUntil(world, () => world.Ended, 15f), "Losing the hero must end the mission.");

            Assert.False(world.Victory);
            Assert.Equal("end.hero_fallen_reason", world.Mission.EndReasonKey);
        }

        /// <summary>The AI director queues revival for a fallen hero once its main building and resources allow it.</summary>
        [Fact]
        public void ShouldReviveFallenHeroThroughAiDirector()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState ai = world.Player(1);
            ai.Gold = 1000;
            ai.Wood = 1000;
            ai.Food = 1000;
            ai.FallenHeroes.Add("xerxes");
            var director = new AiDirector(world, new AiConfig
            {
                Owner = 1,
                WaveFirstSeconds = 999f,
                WaveIntervalSeconds = 999f
            });

            director.Tick(4.1f);
            world.Step();

            Assert.DoesNotContain("xerxes", ai.FallenHeroes);
            Assert.NotNull(TestWorld.FindUnit(world, 1, "xerxes"));
        }

        /// <summary>The AI director rallies nearby allied troops with a hero ability when enemies approach.</summary>
        [Fact]
        public void ShouldUseHeroAbilityWhenAiHeroHasNearbyTroopsAndEnemies()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            Unit hero = TestWorld.AddUnit(world, "xerxes", 1, 20.5f, 10.5f);
            Unit allyOne = TestWorld.AddUnit(world, "immortal", 1, 21.5f, 10.5f);
            Unit allyTwo = TestWorld.AddUnit(world, "immortal", 1, 22.5f, 10.5f);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 0, 23.5f, 10.5f);
            world.GrantHeroXp(hero, 2000f);
            Assert.Equal(5, hero.PendingSkillPicks);
            hero.Stance = Stance.Passive;
            allyOne.Stance = Stance.Passive;
            allyTwo.Stance = Stance.Passive;
            enemy.Stance = Stance.Passive;
            var director = new AiDirector(world, new AiConfig
            {
                Owner = 1,
                WaveFirstSeconds = 999f,
                WaveIntervalSeconds = 999f
            });

            director.Tick(1.6f);
            world.Step();

            Assert.Equal(0, hero.PendingSkillPicks);
            Assert.Equal(5, hero.LearnedHeroSkills.Count);
            Assert.True(hero.AbilityCooldownLeft > 0f, "The AI hero must activate its ability.");
            Assert.True(allyOne.AbilityBuffUntil > world.Time);
            Assert.True(allyTwo.AbilityBuffUntil > world.Time);
        }
    }
}
