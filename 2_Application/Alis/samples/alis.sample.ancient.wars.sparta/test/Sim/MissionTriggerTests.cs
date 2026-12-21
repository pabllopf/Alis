//  --------------------------------------------------------------------------
//  File:MissionTriggerTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests mission triggers, actions and the new objective kinds.</summary>
    public class MissionTriggerTests
    {
        /// <summary>Time triggers spawn units, send messages and grant rewards once.</summary>
        [Fact]
        public void ShouldSpawnMessageAndRewardWhenTimeTriggersFire()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            mission.Triggers.Add(new TriggerDef
            {
                Id = "spawn", Condition = "time", Time = 0.5f, Action = "spawnUnits",
                SpawnOwner = 1, SpawnX = 25.5f, SpawnY = 10.5f, Units = new System.Collections.Generic.List<string> { "immortal", "immortal" }
            });
            mission.Triggers.Add(new TriggerDef
            {
                Id = "message", Condition = "time", Time = 0.6f, Action = "message",
                Message = new LocalizedText("Reinforcements!", "¡Refuerzos!", "Renforts !")
            });
            mission.Triggers.Add(new TriggerDef
            {
                Id = "reward", Condition = "time", Time = 0.7f, Action = "reward", Owner = 0,
                Reward = new RewardDef { Gold = 77 }
            });
            GameDatabase database = TestWorld.Database();
            Assert.Empty(database.ValidateMission(mission));
            SimWorld world = TestWorld.Create(mission);
            float goldBefore = world.Player(0).Gold;

            TestWorld.Run(world, 1f);
            var events = world.DrainEvents();

            Assert.Equal(2, TestWorld.CountUnits(world, 1, "immortal"));
            Assert.Equal(goldBefore + 77f, world.Player(0).Gold, 2);
            Assert.Contains(events, e => e is AlertEvent alert && alert.Key == "trigger.message");
        }

        /// <summary>Area triggers reward entering units and kill triggers complete objectives.</summary>
        [Fact]
        public void ShouldFireAreaAndKillTriggersWhenConditionsAreMet()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            mission.Objectives.Add(new ObjectiveDef
            {
                Id = "bonus_kill", Primary = false, Kind = "KillHero", Owner = 1, Unit = "immortal",
                Text = new LocalizedText("Defeat the Immortal", "Derrota al Inmortal", "Vaincre l’Immortel")
            });
            mission.Triggers.Add(new TriggerDef
            {
                Id = "area", Condition = "areaEntered", Owner = 0, Col = 15, Row = 10, Radius = 2f,
                Action = "reward", Reward = new RewardDef { Gold = 33 }
            });
            mission.Triggers.Add(new TriggerDef
            {
                Id = "kill", Condition = "unitKilled", Owner = 1, DefId = "immortal", Count = 1,
                Action = "completeObjective", ObjectiveId = "bonus_kill"
            });
            SimWorld world = TestWorld.Create(mission);
            TestWorld.AddUnit(world, "hoplite", 0, 15.5f, 10.5f);
            float goldBefore = world.Player(0).Gold;
            world.Step();
            Assert.Equal(goldBefore + 33f, world.Player(0).Gold, 2);

            Unit killer = TestWorld.AddUnit(world, "hoplite", 0, 30.5f, 20.5f);
            Unit victim = TestWorld.AddUnit(world, "immortal", 1, 31.5f, 20.5f);
            victim.Hp = 5f;
            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { killer.Id }, TargetId = victim.Id });
            Assert.True(TestWorld.RunUntil(world, () => victim.IsDead, 15f));
            world.Step();

            ObjectiveRuntime bonus = world.Mission.Objectives.First(o => o.Def.Id == "bonus_kill");
            Assert.Equal(ObjectiveState.Completed, bonus.State);
        }

        /// <summary>SurviveTime, sequential CaptureArea and Escort complete in order; escort death fails.</summary>
        [Fact]
        public void ShouldEvaluateSurviveCaptureAndEscortObjectivesSequentially()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            mission.Objectives.Add(new ObjectiveDef
            {
                Id = "survive", Primary = false, Kind = "SurviveTime", Amount = 1f, Sequential = true,
                Text = new LocalizedText("Hold for 1 second", "Resiste 1 segundo", "Tenir 1 seconde")
            });
            mission.Objectives.Add(new ObjectiveDef
            {
                Id = "capture", Primary = false, Kind = "CaptureArea", Owner = 0, Col = 15, Row = 10, Radius = 2f, Amount = 1f,
                Sequential = true, Text = new LocalizedText("Hold the hill", "Toma la colina", "Tenir la colline")
            });
            mission.Objectives.Add(new ObjectiveDef
            {
                Id = "escort", Primary = false, Kind = "Escort", Owner = 0, Unit = "hoplite", Col = 25, Row = 10, Radius = 1.5f,
                Sequential = true, Text = new LocalizedText("Reach the gate", "Llega a la puerta", "Atteindre la porte")
            });
            Assert.Empty(TestWorld.Database().ValidateMission(mission));
            SimWorld world = TestWorld.Create(mission);
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 15.5f, 10.5f);

            TestWorld.Run(world, 0.8f);
            Assert.Equal(ObjectiveState.Pending, world.Mission.Objectives.First(o => o.Def.Id == "capture").State);
            TestWorld.Run(world, 1.5f);
            Assert.Equal(ObjectiveState.Completed, world.Mission.Objectives.First(o => o.Def.Id == "survive").State);
            Assert.Equal(ObjectiveState.Completed, world.Mission.Objectives.First(o => o.Def.Id == "capture").State);
            Assert.Equal(ObjectiveState.Pending, world.Mission.Objectives.First(o => o.Def.Id == "escort").State);

            hoplite.Pos = new System.Numerics.Vector2(25.5f, 10.5f);
            world.Step();
            Assert.Equal(ObjectiveState.Completed, world.Mission.Objectives.First(o => o.Def.Id == "escort").State);

            MissionDef failMission = TestWorld.FlatMission(40, 30);
            failMission.Objectives.Add(new ObjectiveDef
            {
                Id = "escort", Primary = false, Kind = "Escort", Owner = 0, Unit = "hoplite", Col = 30, Row = 10, Radius = 1.5f,
                Text = new LocalizedText("Reach the gate", "Llega a la puerta", "Atteindre la porte")
            });
            SimWorld failWorld = TestWorld.Create(failMission);
            Unit doomed = TestWorld.AddUnit(failWorld, "hoplite", 0, 10.5f, 10.5f);
            failWorld.ApplyStatus(doomed, StatusKind.Poison, 2f, 50000f, 1);
            failWorld.Step();
            Assert.True(failWorld.Ended);
            Assert.False(failWorld.Victory);
            Assert.Equal(ObjectiveState.Failed, failWorld.Mission.Objectives.First(o => o.Def.Id == "escort").State);
        }

        /// <summary>A trigger can add an objective and end the mission when another objective completes.</summary>
        [Fact]
        public void ShouldAddObjectiveAndEndMissionWhenObjectiveStateTriggerFires()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            mission.Objectives.Add(new ObjectiveDef
            {
                Id = "first", Primary = false, Kind = "SurviveTime", Amount = 0.5f,
                Text = new LocalizedText("Survive", "Sobrevive", "Survivre")
            });
            mission.Triggers.Add(new TriggerDef
            {
                Id = "add", Condition = "objectiveState", ObjectiveId = "first", State = "completed",
                Action = "addObjective", Objective = new ObjectiveDef
                {
                    Id = "added", Primary = false, Kind = "SurviveTime", Amount = 0.2f,
                    Text = new LocalizedText("Added objective", "Objetivo añadido", "Objectif ajouté")
                }
            });
            mission.Triggers.Add(new TriggerDef
            {
                Id = "win", Condition = "objectiveState", ObjectiveId = "added", State = "completed",
                Action = "endMission", Victory = true, ReasonKey = "alert.victory_reason"
            });
            Assert.Empty(TestWorld.Database().ValidateMission(mission));
            SimWorld world = TestWorld.Create(mission);

            TestWorld.Run(world, 1f);

            Assert.True(world.Ended);
            Assert.True(world.Victory);
            Assert.Contains(world.Mission.Objectives, o => o.Def.Id == "added" && o.State == ObjectiveState.Completed);
        }

        /// <summary>Validation reports unknown trigger conditions/actions, bad rewards and capture areas.</summary>
        [Fact]
        public void ShouldReportInvalidTriggersAndObjectivesWhenValidating()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            mission.Triggers.Add(new TriggerDef { Id = "bad", Condition = "nope", Action = "nope" });
            mission.Triggers.Add(new TriggerDef { Id = "spawn", Condition = "time", Time = -1f, Action = "spawnUnits", SpawnOwner = 1, SpawnX = 99f, SpawnY = 99f });
            mission.Triggers.Add(new TriggerDef { Id = "msg", Condition = "time", Action = "message", Message = new LocalizedText("", "", "") });
            mission.Objectives.Add(new ObjectiveDef
            {
                Id = "cap", Kind = "CaptureArea", Owner = 0, Col = -1, Row = 10, Radius = 0, Amount = 0,
                Text = new LocalizedText("Bad area", "Área mala", "Zone invalide")
            });

            var errors = TestWorld.Database().ValidateMission(mission);

            Assert.Contains(errors, e => e.Contains("unknown condition"));
            Assert.Contains(errors, e => e.Contains("unknown action"));
            Assert.Contains(errors, e => e.Contains("negative time"));
            Assert.Contains(errors, e => e.Contains("spawnUnits needs units"));
            Assert.Contains(errors, e => e.Contains("missing English text"));
            Assert.Contains(errors, e => e.Contains("capture area outside the map"));
            Assert.Contains(errors, e => e.Contains("capture radius must be positive"));
        }
    }
}
