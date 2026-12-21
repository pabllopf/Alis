//  --------------------------------------------------------------------------
//  File:MultiplayerTestSupport.cs
//  Alis Sample RTS - loopback helpers for real ALIS network multiplayer tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Multiplayer
{
    /// <summary>Shared loopback networking, pump and world-building helpers.</summary>
    internal static class MultiplayerTestSupport
    {
        public static int FreePort()
        {
            using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint) listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        public static Uri LoopbackUri(int port) => new Uri("ws://127.0.0.1:" + port + "/");

        public static void PumpAll(params NetworkMultiplayerSession[] sessions)
        {
            if (sessions == null)
            {
                return;
            }

            for (int i = 0; i < sessions.Length; i++)
            {
                sessions[i]?.Pump();
            }
        }

        public static bool PumpUntil(Func<bool> condition, int timeoutMs, params NetworkMultiplayerSession[] sessions)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < deadline)
            {
                PumpAll(sessions);
                if (condition())
                {
                    return true;
                }

                System.Threading.Thread.Sleep(4);
            }

            PumpAll(sessions);
            return condition();
        }

        public static async Task<bool> PumpUntilAsync(Func<bool> condition, int timeoutMs, params NetworkMultiplayerSession[] sessions)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < deadline)
            {
                PumpAll(sessions);
                if (condition())
                {
                    return true;
                }

                await Task.Delay(4);
            }

            PumpAll(sessions);
            return condition();
        }

        public static void AssertPumpUntil(Func<bool> condition, int timeoutMs, params NetworkMultiplayerSession[] sessions)
        {
            if (!PumpUntil(condition, timeoutMs, sessions))
            {
                throw new Xunit.Sdk.XunitException("Timed out waiting for network state. " + Describe(sessions));
            }
        }

        public static async Task AssertPumpUntilAsync(Func<bool> condition, int timeoutMs, params NetworkMultiplayerSession[] sessions)
        {
            if (!await PumpUntilAsync(condition, timeoutMs, sessions))
            {
                throw new Xunit.Sdk.XunitException("Timed out waiting for network state. " + Describe(sessions));
            }
        }

        public static NetworkMultiplayerSession HostRoom(string hostName, int port, string roomName, int mapIndex, int mapCapacity, out Uri uri)
        {
            uri = LoopbackUri(port);
            NetworkMultiplayerSession host = new NetworkMultiplayerSession(new LocalLobby(hostName));
            Assert.True(host.Host(uri, roomName, mapIndex, 0, mapCapacity, out string error), error);
            return host;
        }

        public static NetworkMultiplayerSession ProbeAndJoin(NetworkMultiplayerSession host, string guestName, Uri uri, out LobbySessionInfo found, out string status)
        {
            LocalLobby lobby = new LocalLobby(guestName);
            NetworkMultiplayerSession guest = new NetworkMultiplayerSession(lobby);
            string lastStatus = string.Empty;
            guest.StatusChanged += (key, arg) => lastStatus = string.IsNullOrEmpty(arg) ? key : key + ":" + arg;
            guest.Probe(uri, guestName);
            AssertPumpUntil(() => lobby.Sessions.Count == 1, 5000, host, guest);
            found = lobby.Sessions[0];
            Assert.True(guest.Join(uri, guestName, found.Id, -1));
            AssertPumpUntil(() => lobby.Mode == LobbyMode.Room && guest.IsConnected, 5000, host, guest);
            status = lastStatus;
            return guest;
        }

        public static List<SkirmishSeat> Seats(NetworkMatchConfig config)
        {
            List<SkirmishSeat> seats = new List<SkirmishSeat>();
            for (int i = 0; i < config.Players.Count; i++)
            {
                NetworkMatchPlayer player = config.Players[i];
                seats.Add(new SkirmishSeat
                {
                    OwnerId = player.OwnerId,
                    Name = player.Name,
                    FactionId = string.IsNullOrEmpty(player.FactionId) ? FrontEndCatalog.FactionIdForCampaign(player.FactionIndex) : player.FactionId,
                    Team = player.Team,
                    IsHuman = player.IsHuman,
                    IsAi = player.IsAi
                });
            }

            return seats;
        }

        public static SimWorld CreateMatchWorld(GameDatabase db, NetworkMatchConfig config, NetworkMatchPlayer local, out MissionDef mission)
        {
            int mapIndex = Math.Clamp(config.MapIndex, 0, FrontEndCatalog.Maps.Length - 1);
            mission = SkirmishBuilder.BuildMultiplayer(db, FrontEndCatalog.Maps[mapIndex].MissionId, config.Difficulty, Seats(config));
            SimWorld world = SimWorld.Create(db, mission, 424242UL);
            world.SetLocalPlayer(local.OwnerId);
            return world;
        }

        private static string Describe(NetworkMultiplayerSession[] sessions)
        {
            if (sessions == null)
            {
                return string.Empty;
            }

            List<string> parts = new List<string>();
            for (int i = 0; i < sessions.Length; i++)
            {
                NetworkMultiplayerSession session = sessions[i];
                if (session == null)
                {
                    parts.Add("null");
                }
                else
                {
                    parts.Add($"host={session.IsHost} mode={session.Lobby.Mode} players={session.Lobby.Players.Count} sessions={session.Lobby.Sessions.Count} chat={session.Lobby.Chat.Count} idle={session.IsOutboundIdle} lost={session.ConnectionLost}");
                }
            }

            return string.Join(" | ", parts);
        }
    }
}
