//  --------------------------------------------------------------------------
//  File:AiDirectorTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

using System.Collections.Generic;
namespace Alis.Sample.Ancient.Wars.Sparta.Test.Ai
{
    /// <summary>Runs the embedded mission headless to verify the scripted enemy AI end to end.</summary>
    public class AiDirectorTests
    {
        /// <summary>The AI trains reinforcements and launches its first wave towards the player HQ.</summary>
        [Fact]
        public void ShouldTrainUnitsAndLaunchWaveWhenRealMissionRuns()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            MissionDef mission = GameDatabase.LoadDefaultMission();
            SimWorld world = SimWorld.Create(database, mission, 20261220UL);
            world.DrainEvents();

            int initialEnemyArmy = 0;
            foreach (Unit unit in world.Units)
            {
                if (unit.OwnerId == 1 && unit.Def.IsMilitary) initialEnemyArmy++;
            }

            int trainedAfter30s = 0;
            bool waveEventSeen = false;
            bool enemyLeftCamp = false;
            bool waveAlertSeen = false;
            for (int tick = 1; tick <= 3000; tick++)
            {
                world.Step();
                foreach (SimEvent simEvent in world.DrainEvents())
                {
                    if (simEvent is WaveEvent wave && wave.Size >= 4) waveEventSeen = true;
                    if (simEvent is AlertEvent alert && alert.Key == "alert.wave_incoming") waveAlertSeen = true;
                }

                foreach (Unit unit in world.Units)
                {
                    if (unit.OwnerId == 1 && !unit.IsDead && unit.Pos.X < 30f) enemyLeftCamp = true;
                }

                if (tick == 900)
                {
                    foreach (Unit unit in world.Units)
                    {
                        if (unit.OwnerId == 1 && unit.Def.IsMilitary) trainedAfter30s++;
                    }
                }
            }

            Assert.True(initialEnemyArmy >= 6);
            Assert.True(trainedAfter30s > initialEnemyArmy, $"The AI must train reinforcements (before {initialEnemyArmy}, at 30 s {trainedAfter30s}).");
            Assert.True(world.Ai.WaveNumber >= 1, "The AI must launch at least one wave within 100 s.");
            Assert.True(waveEventSeen, "A WaveEvent with the wave size must be emitted.");
            Assert.True(waveAlertSeen, "The wave must be announced with an alert for the player.");
            Assert.True(enemyLeftCamp, "Wave units must leave the camp towards the Acropolis.");
        }
    }
}
