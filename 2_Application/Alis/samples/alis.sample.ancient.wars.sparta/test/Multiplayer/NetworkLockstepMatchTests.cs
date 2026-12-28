//  --------------------------------------------------------------------------
//  File:NetworkLockstepMatchTests.cs
//  Alis Sample RTS - real loopback four-player deterministic lockstep tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Multiplayer
{
    /// <summary>Runs four real peers with deterministic worlds to verify lockstep sync, chat and leaves.</summary>
    [Collection("NetworkTests")]
    public class NetworkLockstepMatchTests
    {
        /// <summary>Host and three guests execute commands in lockstep, chat and continue after a leave.</summary>
        [Fact]
        public async Task ShouldKeepFourWorldsInSyncAndContinueAfterGuestLeaves()
        {
            int port = MultiplayerTestSupport.FreePort();
            Uri uri = MultiplayerTestSupport.LoopbackUri(port);
            List<NetworkMultiplayerSession> all = new List<NetworkMultiplayerSession>();
            try
            {
                NetworkMultiplayerSession host = MultiplayerTestSupport.HostRoom("Host", port, "Lockstep", 0, 8, out uri);
                all.Add(host);
                for (int i = 1; i <= 3; i++)
                {
                    all.Add(MultiplayerTestSupport.ProbeAndJoin(host, "Guest " + i, uri, out _, out _));
                }

                NetworkMultiplayerSession[] room = all.ToArray();
                NetworkMatchConfig config = host.BeginHostMatch("normal");
                Assert.NotNull(config);
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => room.Skip(1).All(s => s.MatchConfig != null), 5000, room);
                foreach (NetworkMultiplayerSession guest in room.Skip(1))
                {
                    Assert.True(guest.TryTakePendingMatch(out NetworkMatchConfig received));
                    Assert.Equal(4, received.Players.Count);
                }

                GameDatabase db = TestWorld.Database();
                List<SimWorld> worlds = new List<SimWorld>();
                List<NetworkMatchPlayer> locals = new List<NetworkMatchPlayer>();
                for (int i = 0; i < room.Length; i++)
                {
                    NetworkMatchPlayer local = config.FindByPlayerId(room[i].LocalPlayerId);
                    Assert.NotNull(local);
                    SimWorld world = MultiplayerTestSupport.CreateMatchWorld(db, config, local, out _);
                    worlds.Add(world);
                    locals.Add(local);
                }

                Assert.False(host.TryAdvanceHost(worlds[0]));
                Assert.False(room[1].TryAdvanceHost(worlds[1]));

                // Queue host command before the first tick, then attach guests.
                int[] commandUnits = new int[4];
                Vector2[] startPositions = new Vector2[4];
                Vector2[] destinations = new Vector2[4];
                for (int owner = 0; owner < 4; owner++)
                {
                    Unit unit = worlds[0].Units.First(u => u.OwnerId == owner && !u.IsDead && !u.Def.IsStationary);
                    commandUnits[owner] = unit.Id;
                    startPositions[owner] = unit.Pos;
                    destinations[owner] = new Vector2(unit.Pos.X + 0.75f, unit.Pos.Y + 0.25f);
                }

                for (int i = 0; i < room.Length; i++)
                {
                    room[i].AttachMatchWorld(worlds[i], locals[i].OwnerId);
                }

                host.QueueMatchCommand(new MoveCommand
                {
                    PlayerId = 0,
                    UnitIds = new[] { commandUnits[0] },
                    Destination = destinations[0],
                    AttackMove = true,
                    Formation = Formation.Line
                });
                for (int owner = 1; owner < 4; owner++)
                {
                    room[owner].QueueMatchCommand(new MoveCommand
                    {
                        PlayerId = owner,
                        UnitIds = new[] { commandUnits[owner] },
                        Destination = destinations[owner],
                        AttackMove = false,
                        Formation = Formation.Column
                    });
                }

                List<NetworkChatMessage> hostEvents = new List<NetworkChatMessage>();
                List<NetworkChatMessage> guest1Events = new List<NetworkChatMessage>();
                List<NetworkChatMessage> guest2Events = new List<NetworkChatMessage>();
                List<NetworkChatMessage> guest3Events = new List<NetworkChatMessage>();
                host.MatchChatReceived += message => hostEvents.Add(message);
                room[1].MatchChatReceived += message => guest1Events.Add(message);
                room[2].MatchChatReceived += message => guest2Events.Add(message);
                room[3].MatchChatReceived += message => guest3Events.Add(message);

                await RunLockstepAsync(room, worlds, 40);

                Assert.Equal(40, worlds[0].Tick);
                string expectedHash = SimHash.ComputeHex(worlds[0]);
                for (int i = 1; i < worlds.Count; i++)
                {
                    Assert.Equal(40, worlds[i].Tick);
                    Assert.Equal(expectedHash, SimHash.ComputeHex(worlds[i]));
                }

                for (int owner = 0; owner < 4; owner++)
                {
                    Unit unit = worlds[0].UnitsById[commandUnits[owner]];
                    Assert.True(Vector2.DistanceSquared(unit.Pos, startPositions[owner]) > 0.01f, "owner " + owner + " command should move its unit");
                    Assert.Equal(owner, worlds[0].UnitsById[commandUnits[owner]].OwnerId);
                }

                // In-game chat relays to other peers without echoing to the sender.
                host.SendMatchChat("  Hello allies  ", false);
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => guest1Events.Count == 1 && guest2Events.Count == 1 && guest3Events.Count == 1, 5000, room);
                Assert.Empty(hostEvents);
                Assert.Equal("Hello allies", guest1Events[0].Text);
                Assert.Equal("Host", guest1Events[0].SenderName);
                Assert.Equal(0, guest1Events[0].SenderOwnerId);
                Assert.False(guest1Events[0].AlliesOnly);

                room[1].SendMatchChat("Secret", true);
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => hostEvents.Count == 1 && guest2Events.Count == 2 && guest3Events.Count == 2, 5000, room);
                Assert.Single(guest1Events);
                Assert.Equal("Secret", hostEvents[0].Text);
                Assert.Equal("Guest 1", hostEvents[0].SenderName);
                Assert.Equal(1, hostEvents[0].SenderOwnerId);
                Assert.True(hostEvents[0].AlliesOnly);
                room[1].SendMatchChat("   ", false);
                host.SendMatchChat("", false);

                // A guest leaving frees its seat and the remaining peers keep ticking without it.
                room[3].Dispose();
                MultiplayerTestSupport.AssertPumpUntil(() => host.Lobby.Players.Count == 3, 5000, room);
                NetworkMultiplayerSession[] remaining = { room[0], room[1], room[2] };
                List<SimWorld> remainingWorlds = new List<SimWorld> { worlds[0], worlds[1], worlds[2] };
                await RunLockstepAsync(remaining, remainingWorlds, 50);
                Assert.Equal(50, worlds[0].Tick);
                Assert.Equal(50, worlds[1].Tick);
                Assert.Equal(50, worlds[2].Tick);
                string continuedHash = SimHash.ComputeHex(worlds[0]);
                Assert.Equal(continuedHash, SimHash.ComputeHex(worlds[1]));
                Assert.Equal(continuedHash, SimHash.ComputeHex(worlds[2]));
            }
            finally
            {
                for (int i = all.Count - 1; i >= 0; i--)
                {
                    all[i]?.Dispose();
                }
            }
        }

        /// <summary>
        /// Runs the lockstep using the specified sessions
        /// </summary>
        /// <param name="sessions">The sessions</param>
        /// <param name="worlds">The worlds</param>
        /// <param name="targetTick">The target tick</param>
        private static async Task RunLockstepAsync(NetworkMultiplayerSession[] sessions, List<SimWorld> worlds, int targetTick)
        {
            int guard = 0;
            while ((worlds[0].Tick < targetTick || worlds.Any(world => world.Tick < targetTick)) && guard++ < 16000)
            {
                MultiplayerTestSupport.PumpAll(sessions);
                if (worlds[0].Tick < targetTick)
                {
                    sessions[0].TryAdvanceHost(worlds[0]);
                }

                MultiplayerTestSupport.PumpAll(sessions);
                for (int i = 1; i < sessions.Length && i < worlds.Count; i++)
                {
                    sessions[i].TryAdvanceClient(worlds[i]);
                }

                MultiplayerTestSupport.PumpAll(sessions);
                await Task.Delay(2);
            }

            Assert.True(worlds.All(world => world.Tick >= targetTick), "lockstep timed out at tick " + string.Join(",", worlds.Select(world => world.Tick)));
        }
    }
}
