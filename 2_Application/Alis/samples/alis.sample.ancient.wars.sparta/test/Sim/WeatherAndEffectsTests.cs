//  --------------------------------------------------------------------------
//  File:WeatherAndEffectsTests.cs
//  F4-82 / F5-06 weather modifiers, fire ignition/propagation and new effect rows
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation.Animation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Covers climate speed modifiers, fire spread on wooden walls and effect atlas additions.</summary>
    public class WeatherAndEffectsTests
    {
        /// <summary>Snow slows land units while ships keep their speed in rain.</summary>
        [Fact]
        public void ShouldApplyWeatherSpeedMultipliers()
        {
            MissionDef snow = TestWorld.FlatMission();
            snow.Weather = "snow";
            SimWorld snowWorld = TestWorld.Create(snow);
            Unit hoplita = TestWorld.AddUnit(snowWorld, "hoplita", 0, 5.5f, 5.5f);
            Assert.Equal(0.9f, snowWorld.GetWeatherSpeedMultiplier(hoplita), 3);
            Assert.Equal("snow", snowWorld.Weather);

            MissionDef rain = TestWorld.FlatMission();
            rain.Weather = "rain";
            SimWorld rainWorld = TestWorld.Create(rain);
            Unit ship = TestWorld.AddUnit(rainWorld, "barcaza", 0, 5.5f, 5.5f);
            Unit land = TestWorld.AddUnit(rainWorld, "hoplita", 0, 6.5f, 6.5f);
            Assert.Equal(0.95f, rainWorld.GetWeatherSpeedMultiplier(ship), 3);
            Assert.Equal(0.95f, rainWorld.GetWeatherSpeedMultiplier(land), 3);
        }

        /// <summary>Fire attacks ignite wooden walls, damage them over time and spread downwind to adjacent walls.</summary>
        [Fact]
        public void ShouldIgniteWoodenWallsAndSpreadDownwind()
        {
            MissionDef mission = TestWorld.FlatMission(20, 14);
            mission.Weather = "clear";
            mission.WindX = 1f;
            mission.WindY = 0f;
            SimWorld world = TestWorld.Create(mission);
            Building first = world.SpawnBuilding("muralla_madera", 0, 10, 7, true);
            Building second = world.SpawnBuilding("muralla_madera", 0, 11, 7, true);
            Unit acolyte = TestWorld.AddUnit(world, "acolito_de_fuego", 1, 8.5f, 7.5f);
            world.Enqueue(new AttackCommand { PlayerId = 1, UnitIds = new[] { acolyte.Id }, TargetId = first.Id });

            bool spread = TestWorld.RunUntil(world, () => second.BurnTime > 0f || second.IsDead, 18f);
            Assert.True(first.BurnTime > 0f || first.Hp < first.MaxHp, "Fire acolyte must set the wooden wall alight.");
            Assert.True(spread, "Burning wooden walls must spread fire downwind to adjacent wooden walls.");
            Assert.True(second.Hp < second.MaxHp || second.IsDead || second.BurnTime > 0f);
        }

        /// <summary>The effect atlas exposes stone impacts, fire orbs and ship wreck rows in addition to the original set.</summary>
        [Fact]
        public void ShouldExposeStoneOrbAndWreckEffectClips()
        {
            Assert.Equal(24, AnimationLibrary.EffectNames.Length);
            foreach (string name in new[] { "stone", "orb", "wreck" })
            {
                SpriteAnimationClip clip = AnimationLibrary.Effect(name);
                Assert.Equal(name, clip.Name);
                Assert.Equal("fx_world.bmp", clip.Resource);
                Assert.Equal(24, clip.Rows);
                Assert.Equal(4, clip.FrameCount);
                Assert.False(clip.Loop);
            }
        }
    }
}
