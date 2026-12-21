//  --------------------------------------------------------------------------
//  File:VeterancyTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests hero level 6 cap and ordinary warrior veterancy ranks (3 levels).</summary>
    public class VeterancyTests
    {
        /// <summary>Heroes reach level 6 and pending skill picks never exceed available skills.</summary>
        [Fact]
        public void ShouldReachLevelSixAndAvoidStuckSkillPicks()
        {
            SimWorld world = TestWorld.Create();
            Unit hero = TestWorld.AddUnit(world, "xerxes", 0, 8.5f, 8.5f);

            world.GrantHeroXp(hero, 2000f);

            Assert.Equal(6, hero.Level);
            Assert.Equal(5, hero.PendingSkillPicks);
            Assert.Equal(6, world.GetHeroSkillChoices(hero).Count);
            foreach (string skillId in new[] { "royal_fury", "immortal_guard", "persian_banner", "king_of_kings", "royal_ring" })
            {
                world.Enqueue(new ChooseHeroSkillCommand { PlayerId = 0, UnitId = hero.Id, SkillId = skillId });
                world.Step();
            }

            Assert.Equal(0, hero.PendingSkillPicks);
            Assert.Empty(world.GetHeroSkillChoices(hero));
            Assert.Equal(5, hero.LearnedHeroSkills.Count);
        }

        /// <summary>Ordinary warriors earn up to three veteran ranks with health and damage bonuses.</summary>
        [Fact]
        public void ShouldPromoteOrdinaryWarriorThroughThreeVeteranRanks()
        {
            SimWorld world = TestWorld.Create();
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            float hpBefore = hoplite.MaxHp;
            world.DrainEvents();

            world.GrantVeterancyXp(hoplite, 80f);
            Assert.Equal(2, hoplite.VeteranLevel);
            Assert.Equal(1.08f, world.GetUnitDamageMultiplier(hoplite), 3);
            Assert.True(hoplite.MaxHp > hpBefore);

            world.GrantVeterancyXp(hoplite, 140f);
            Assert.Equal(3, hoplite.VeteranLevel);
            Assert.Equal(1.16f, world.GetUnitDamageMultiplier(hoplite), 3);

            world.GrantVeterancyXp(hoplite, 5000f);
            Assert.Equal(3, hoplite.VeteranLevel);
            Assert.Equal(2, world.DrainEvents().Count(e => e is AlertEvent alert && alert.Key == "alert.veteran_promoted"));
        }
    }
}
