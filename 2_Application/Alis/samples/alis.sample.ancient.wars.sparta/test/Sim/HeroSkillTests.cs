//  --------------------------------------------------------------------------
//  File:HeroSkillTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests hero level-up skill choices, effects, command aura and validation.</summary>
    public class HeroSkillTests
    {
        /// <summary>Leveling up grants a pending pick with the level's available skills; choosing applies it once.</summary>
        [Fact]
        public void ShouldGrantPendingSkillPickOnLevelUpAndApplyChosenSkill()
        {
            SimWorld world = TestWorld.Create();
            Unit hero = TestWorld.AddUnit(world, "leonidas", 0, 8.5f, 8.5f);
            Assert.Empty(world.GetHeroSkillChoices(hero));

            world.GrantHeroXp(hero, 100f);

            Assert.Equal(2, hero.Level);
            Assert.Equal(1, hero.PendingSkillPicks);
            Assert.Equal(3, world.GetHeroSkillChoices(hero).Count);
            Assert.All(world.GetHeroSkillChoices(hero), skill => Assert.Equal(2, skill.Level));
            float before = world.GetUnitDamageMultiplier(hero);

            world.Enqueue(new ChooseHeroSkillCommand { PlayerId = 0, UnitId = hero.Id, SkillId = "hoplite_fury" });
            world.Step();

            Assert.Equal(0, hero.PendingSkillPicks);
            Assert.Contains("hoplite_fury", hero.LearnedHeroSkills);
            Assert.Empty(world.GetHeroSkillChoices(hero));
            Assert.Equal(before * 1.15f, world.GetUnitDamageMultiplier(hero), 3);

            world.DrainEvents();
            world.Enqueue(new ChooseHeroSkillCommand { PlayerId = 0, UnitId = hero.Id, SkillId = "shield_of_sparta" });
            world.Step();
            Assert.DoesNotContain("shield_of_sparta", hero.LearnedHeroSkills);
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.skill_not_available");
        }

        /// <summary>Max health and command aura skills change hero health and nearby ally damage.</summary>
        [Fact]
        public void ShouldApplyHealthAndCommandAuraEffectsWhenChosen()
        {
            SimWorld world = TestWorld.Create();
            Unit hero = TestWorld.AddUnit(world, "leonidas", 0, 8.5f, 8.5f);
            Unit ally = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
            Unit farAlly = TestWorld.AddUnit(world, "hoplite", 0, 18.5f, 8.5f);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 1, 20.5f, 10.5f);
            world.GrantHeroXp(hero, 100f);
            float maxHpBefore = hero.MaxHp;
            float allyBefore = world.GetUnitDamageMultiplier(ally);
            float farBefore = world.GetUnitDamageMultiplier(farAlly);

            world.Enqueue(new ChooseHeroSkillCommand { PlayerId = 0, UnitId = hero.Id, SkillId = "shield_of_sparta" });
            world.Step();
            Assert.Equal(maxHpBefore * 1.15f, hero.MaxHp, 2);

            world.GrantHeroXp(hero, 150f);
            Assert.Equal(3, hero.Level);
            world.Enqueue(new ChooseHeroSkillCommand { PlayerId = 0, UnitId = hero.Id, SkillId = "voice_of_command" });
            world.Step();

            Assert.Equal(allyBefore * 1.10f, world.GetUnitDamageMultiplier(ally), 3);
            Assert.Equal(farBefore, world.GetUnitDamageMultiplier(farAlly), 3);
            Assert.Equal(allyBefore, world.GetUnitDamageMultiplier(enemy), 3);
        }

        /// <summary>Invalid hero skill definitions are reported by validation.</summary>
        [Fact]
        public void ShouldRejectInvalidHeroSkillDataWhenValidating()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            UnitDef hero = database.Unit("leonidas");
            Assert.Equal(6, hero.HeroSkills.Count);
            hero.HeroSkills.Add(new HeroSkillDef
            {
                Id = "hoplite_fury",
                Level = 1,
                Name = new LocalizedText("Duplicate", "Duplicada", "Dupliquée"),
                Description = new LocalizedText("x", "x", "x"),
                Effect = "unknown",
                EffectValue = 0f
            });

            var errors = database.Validate();

            Assert.Contains(errors, e => e.Contains("duplicate hero skill"));
            Assert.Contains(errors, e => e.Contains("level 2 or more"));
            Assert.Contains(errors, e => e.Contains("unknown effect"));
            Assert.Contains(errors, e => e.Contains("positive value"));
        }
    }
}
