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
        /// <summary>
        /// Frees the port
        /// </summary>
        /// <returns>The port</returns>
        public static int FreePort()
        {
            using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint) listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        /// <summary>
        /// Loopbacks the uri using the specified port
        /// </summary>
        /// <param name="port">The port</param>
        /// <returns>The uri</returns>
        public static Uri LoopbackUri(int port) => new Uri("ws://127.0.0.1:" + port + "/");

        /// <summary>
        /// Pumps the all using the specified sessions
        /// </summary>
        /// <param name="sessions">The sessions</param>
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

        /// <summary>
        /// Pumps the until using the specified condition
        /// </summary>
        /// <param name="condition">The condition</param>
        /// <param name="timeoutMs">The timeout ms</param>
        /// <param name="sessions">The sessions</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Pumps the until using the specified condition
        /// </summary>
        /// <param name="condition">The condition</param>
        /// <param name="timeoutMs">The timeout ms</param>
        /// <param name="sessions">The sessions</param>
        /// <returns>A task containing the bool</returns>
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

        /// <summary>
        /// Asserts the pump until using the specified condition
        /// </summary>
        /// <param name="condition">The condition</param>
        /// <param name="timeoutMs">The timeout ms</param>
        /// <param name="sessions">The sessions</param>
        /// <exception cref="Xunit.Sdk.XunitException"></exception>
        public static void AssertPumpUntil(Func<bool> condition, int timeoutMs, params NetworkMultiplayerSession[] sessions)
        {
            if (!PumpUntil(condition, timeoutMs, sessions))
            {
                throw new Xunit.Sdk.XunitException("Timed out waiting for network state. " + Describe(sessions));
            }
        }

        /// <summary>
        /// Asserts the pump until using the specified condition
        /// </summary>
        /// <param name="condition">The condition</param>
        /// <param name="timeoutMs">The timeout ms</param>
        /// <param name="sessions">The sessions</param>
        /// <exception cref="Xunit.Sdk.XunitException"></exception>
        public static async Task AssertPumpUntilAsync(Func<bool> condition, int timeoutMs, params NetworkMultiplayerSession[] sessions)
        {
            if (!await PumpUntilAsync(condition, timeoutMs, sessions))
            {
                throw new Xunit.Sdk.XunitException("Timed out waiting for network state. " + Describe(sessions));
            }
        }

        /// <summary>
        /// Hosts the room using the specified host name
        /// </summary>
        /// <param name="hostName">The host name</param>
        /// <param name="port">The port</param>
        /// <param name="roomName">The room name</param>
        /// <param name="mapIndex">The map index</param>
        /// <param name="mapCapacity">The map capacity</param>
        /// <param name="uri">The uri</param>
        /// <returns>The host</returns>
        public static NetworkMultiplayerSession HostRoom(string hostName, int port, string roomName, int mapIndex, int mapCapacity, out Uri uri)
        {
            uri = LoopbackUri(port);
            NetworkMultiplayerSession host = new NetworkMultiplayerSession(new LocalLobby(hostName));
            Assert.True(host.Host(uri, roomName, mapIndex, 0, mapCapacity, out string error), error);
            return host;
        }

        /// <summary>
        /// Probes the and join using the specified host
        /// </summary>
        /// <param name="host">The host</param>
        /// <param name="guestName">The guest name</param>
        /// <param name="uri">The uri</param>
        /// <param name="found">The found</param>
        /// <param name="status">The status</param>
        /// <returns>The guest</returns>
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

        /// <summary>
        /// Seatses the config
        /// </summary>
        /// <param name="config">The config</param>
        /// <returns>The seats</returns>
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

        /// <summary>
        /// Creates the match world using the specified db
        /// </summary>
        /// <param name="db">The db</param>
        /// <param name="config">The config</param>
        /// <param name="local">The local</param>
        /// <param name="mission">The mission</param>
        /// <returns>The world</returns>
        public static SimWorld CreateMatchWorld(GameDatabase db, NetworkMatchConfig config, NetworkMatchPlayer local, out MissionDef mission)
        {
            int mapIndex = Math.Clamp(config.MapIndex, 0, FrontEndCatalog.Maps.Length - 1);
            mission = SkirmishBuilder.BuildMultiplayer(db, FrontEndCatalog.Maps[mapIndex].MissionId, config.Difficulty, Seats(config));
            SimWorld world = SimWorld.Create(db, mission, 424242UL);
            world.SetLocalPlayer(local.OwnerId);
            return world;
        }

        /// <summary>
        /// Describes the sessions
        /// </summary>
        /// <param name="sessions">The sessions</param>
        /// <returns>The string</returns>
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
