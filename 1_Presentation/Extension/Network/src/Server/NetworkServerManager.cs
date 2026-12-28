// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:NetworkServerManager.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Alis.Core.Aspect.Data.Json;
using Alis.Extension.Network.Core;

namespace Alis.Extension.Network.Server
{



    /// <summary>
    /// The network server manager class
    /// </summary>
    /// <seealso cref="INetworkServerManager"/>
    public sealed class NetworkServerManager : NetworkManagerBase, INetworkServerManager
    {



        /// <summary>
        /// The client to session map
        /// </summary>
        internal readonly ConcurrentDictionary<string, string> _clientToSessionMap;

        /// <summary>
        ///     Maps player identifiers to their session identifiers.
        /// </summary>
        internal readonly ConcurrentDictionary<string, string> _playerSessions;

        /// <summary>
        ///     Maps transport client identifiers to player identifiers.
        /// </summary>
        internal readonly ConcurrentDictionary<string, string> _clientPlayers;




        /// <summary>
        /// The id
        /// </summary>




        /// <summary>
        /// The lock object
        /// </summary>




        /// <summary>
        /// The message handlers
        /// </summary>




        /// <summary>
        /// The sessions
        /// </summary>
        internal readonly ConcurrentDictionary<string, NetworkSession> _sessions;




        /// <summary>
        /// The cancellation token source
        /// </summary>




        /// <summary>
        /// The config
        /// </summary>




        /// <summary>
        /// The current session
        /// </summary>




        /// <summary>
        /// The is disposed
        /// </summary>




        /// <summary>
        /// The listen uri
        /// </summary>
        private Uri _listenUri;




        /// <summary>
        /// The local player
        /// </summary>




        /// <summary>
        /// The serializer
        /// </summary>




        /// <summary>
        /// The uninitialized
        /// </summary>




        /// <summary>
        /// The transport
        /// </summary>
        private INetworkTransport _transport;




        /// <summary>
        /// Initializes a new instance of the <see cref="NetworkServerManager"/> class
        /// </summary>
        public NetworkServerManager()
        {
            _sessions = new ConcurrentDictionary<string, NetworkSession>();
            _clientToSessionMap = new ConcurrentDictionary<string, string>();
            _playerSessions = new ConcurrentDictionary<string, string>();
            _clientPlayers = new ConcurrentDictionary<string, string>();
        }




        /// <summary>
        /// Gets the value of the id
        /// </summary>




        /// <summary>
        /// Gets the value of the state
        /// </summary>




        /// <summary>
        /// Gets the value of the current session
        /// </summary>




        /// <summary>
        /// Gets the value of the local player
        /// </summary>




        /// <summary>
        /// Gets the value of the config
        /// </summary>




        /// <summary>
        /// Gets the value of the listen uri
        /// </summary>
        public Uri ListenUri => _listenUri;




        /// <summary>
        ///     Occurs when a player joins
        /// </summary>
        public event EventHandler<PlayerEventArgs> PlayerJoined;

        /// <summary>
        ///     Occurs when a player leaves
        /// </summary>
        public event EventHandler<PlayerEventArgs> PlayerLeft;

        /// <summary>
        ///     Occurs when connected
        /// </summary>
        public event EventHandler<EventArgs> Connected;

        /// <summary>
        ///     Occurs when disconnected
        /// </summary>
        public event EventHandler<EventArgs> Disconnected;

        /// <summary>
        ///     Occurs when an error is encountered
        /// </summary>
        public event EventHandler<NetworkErrorEventArgs> Error;

        /// <summary>
        ///     Occurs when a client connects
        /// </summary>
        public event EventHandler<ClientConnectionEventArgs> ClientConnected;

        /// <summary>
        ///     Occurs when a client disconnects
        /// </summary>
        public event EventHandler<ClientDisconnectionEventArgs> ClientDisconnected;




        /// <summary>
        /// Initializes the config
        /// </summary>
        /// <param name="config">The config</param>
        /// <param name="cancellationToken">The cancellation token</param>
        /// <exception cref="InvalidOperationException">Already initialized</exception>
        public async Task InitializeAsync(NetworkConfig config, CancellationToken cancellationToken = default(CancellationToken))
        {
            lock (_lockObject)
            {
                if (_state != NetworkManagerState.Uninitialized)
                {
                    throw new InvalidOperationException("Already initialized");
                }

                _state = NetworkManagerState.Idle;
                _config = config ?? new NetworkConfig();
                _serializer = new NetworkSerializer();

                _localPlayer = new NetworkPlayer
                {
                    PlayerId = Guid.NewGuid().ToString(),
                    PlayerName = "Server",
                    IsHost = true,
                    ConnectionState = PlayerConnectionState.Connected,
                    JoinedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                };
            }

            await Task.CompletedTask;
        }




        /// <summary>
        /// Starts the cancellation token
        /// </summary>
        /// <param name="cancellationToken">The cancellation token</param>
        /// <exception cref="InvalidOperationException">Cannot start in current state</exception>
        public async Task StartAsync(CancellationToken cancellationToken = default(CancellationToken))
        {
            lock (_lockObject)
            {
                if ((_state != NetworkManagerState.Idle) && (_state != NetworkManagerState.Disconnected))
                {
                    throw new InvalidOperationException("Cannot start in current state");
                }
            }

            await Task.CompletedTask;
        }




        /// <summary>
        /// Stops the cancellation token
        /// </summary>
        /// <param name="cancellationToken">The cancellation token</param>
        public async Task StopAsync(CancellationToken cancellationToken = default(CancellationToken))
        {
            await StopListeningAsync(cancellationToken);
        }




        /// <summary>
        /// Listens the address
        /// </summary>
        /// <param name="address">The address</param>
        /// <param name="cancellationToken">The cancellation token</param>
        /// <exception cref="InvalidOperationException">Cannot listen in current state</exception>
        public async Task ListenAsync(Uri address, CancellationToken cancellationToken = default(CancellationToken))
        {
            lock (_lockObject)
            {
                if ((_state != NetworkManagerState.Idle) && (_state != NetworkManagerState.Disconnected))
                {
                    throw new InvalidOperationException("Cannot listen in current state");
                }

                _state = NetworkManagerState.Connecting;
            }

            try
            {
                _listenUri = address;
                _transport = new WebSocketNetworkTransport(address);
                _cancellationTokenSource = new CancellationTokenSource();

                await _transport.StartAsync(cancellationToken);

                lock (_lockObject)
                {
                    _state = NetworkManagerState.Connected;
                }

                Connected?.Invoke(this, EventArgs.Empty);
                _ = ProcessMessagesAsync(_cancellationTokenSource.Token);
            }
            catch (Exception ex)
            {
                lock (_lockObject)
                {
                    _state = NetworkManagerState.Error;
                }

                Error?.Invoke(this, new NetworkErrorEventArgs("Failed to start listening", ex));
                throw;
            }
        }




        /// <summary>
        /// Stops the listening using the specified cancellation token
        /// </summary>
        /// <param name="cancellationToken">The cancellation token</param>
        public async Task StopListeningAsync(CancellationToken cancellationToken = default(CancellationToken))
        {
            lock (_lockObject)
            {
                if (_state == NetworkManagerState.Disconnected || _state == NetworkManagerState.Uninitialized)
                {
                    return;
                }

                _state = NetworkManagerState.Disconnecting;
            }

            try
            {
                if (_cancellationTokenSource != null)
                {
                    #if NET8_0_OR_GREATER
                    await _cancellationTokenSource.CancelAsync();
                    #else
                    _cancellationTokenSource.Cancel();
                    #endif
                }
                if (_transport != null)
                {
                    await _transport.StopAsync(cancellationToken);
                }

                lock (_lockObject)
                {
                    _state = NetworkManagerState.Disconnected;
                }

                Disconnected?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                Error?.Invoke(this, new NetworkErrorEventArgs("Error during stop listening", ex));
            }
        }




        /// <summary>
        /// Creates the session using the specified session name
        /// </summary>
        /// <param name="sessionName">The session name</param>
        /// <param name="maxPlayers">The max players</param>
        /// <param name="cancellationToken">The cancellation token</param>
        /// <returns>A task containing the network session</returns>
        public async Task<NetworkSession> CreateSessionAsync(string sessionName, int maxPlayers, CancellationToken cancellationToken = default(CancellationToken))
        {
            NetworkSession session = new NetworkSession
            {
                SessionId = Guid.NewGuid().ToString(),
                SessionName = sessionName,
                OwnerId = _localPlayer.PlayerId,
                MaxPlayers = maxPlayers,
                State = SessionState.Waiting,
                CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                PlayerCount = 1
            };

            session.Players.Add(_localPlayer);
            _sessions.TryAdd(session.SessionId, session);
            _playerSessions[_localPlayer.PlayerId] = session.SessionId;
            _currentSession = session;

            return await Task.FromResult(session);
        }




        /// <summary>
        /// Gets the session using the specified session id
        /// </summary>
        /// <param name="sessionId">The session id</param>
        /// <returns>The session</returns>
        public NetworkSession GetSession(string sessionId)
        {
            _sessions.TryGetValue(sessionId, out NetworkSession session);
            return session;
        }




        /// <summary>
        /// Gets the active sessions
        /// </summary>
        /// <returns>A read only list of network session</returns>
        public IReadOnlyList<NetworkSession> GetActiveSessions()
        {
            return _sessions.Values.Where(s => s.State != SessionState.Closed).ToList();
        }




        /// <summary>
        /// Closes the session using the specified session id
        /// </summary>
        /// <param name="sessionId">The session id</param>
        /// <param name="cancellationToken">The cancellation token</param>
        public async Task CloseSessionAsync(string sessionId, CancellationToken cancellationToken = default(CancellationToken))
        {
            if (_sessions.TryGetValue(sessionId, out NetworkSession session))
            {
                session.State = SessionState.Closed;
            }

            await Task.CompletedTask;
        }




        /// <summary>
        /// Kicks the player using the specified player id
        /// </summary>
        /// <param name="playerId">The player id</param>
        /// <param name="sessionId">The session id</param>
        /// <param name="reason">The reason</param>
        /// <param name="cancellationToken">The cancellation token</param>
        public async Task KickPlayerAsync(string playerId, string sessionId, string reason = null, CancellationToken cancellationToken = default(CancellationToken))
        {
            if (_sessions.TryGetValue(sessionId, out NetworkSession session))
            {
                NetworkPlayer player = session.Players.FirstOrDefault(p => p.PlayerId == playerId);
                if (player != null)
                {
                    session.Players.Remove(player);
                    session.PlayerCount = session.Players.Count;
                    _playerSessions.TryRemove(playerId, out _);
                    _clientToSessionMap.TryRemove(playerId, out _);
                    PlayerLeft?.Invoke(this, new PlayerEventArgs(player));
                }
            }

            await Task.CompletedTask;
        }

        /// <summary>
        ///     Adds a connected player to a waiting session.
        /// </summary>
        public async Task<NetworkPlayer> JoinSessionAsync(string sessionId, string playerId, string playerName, CancellationToken cancellationToken = default(CancellationToken))
        {
            if (string.IsNullOrEmpty(sessionId) || !_sessions.TryGetValue(sessionId, out NetworkSession session))
            {
                throw new KeyNotFoundException("Session not found: " + sessionId);
            }

            if (!string.IsNullOrEmpty(playerId))
            {
                NetworkPlayer existing = session.Players.FirstOrDefault(p => p.PlayerId == playerId);
                if (existing != null)
                {
                    _playerSessions[playerId] = sessionId;
                    return await Task.FromResult(existing);
                }
            }

            if (session.State != SessionState.Waiting)
            {
                throw new InvalidOperationException("Session is not accepting players");
            }

            if (session.Players.Count >= session.MaxPlayers)
            {
                throw new InvalidOperationException("Session is full");
            }

            NetworkPlayer player = new NetworkPlayer
            {
                PlayerId = string.IsNullOrEmpty(playerId) ? Guid.NewGuid().ToString() : playerId,
                PlayerName = playerName ?? string.Empty,
                ConnectionState = PlayerConnectionState.Connected,
                JoinedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
            session.Players.Add(player);
            session.PlayerCount = session.Players.Count;
            _playerSessions[player.PlayerId] = sessionId;
            PlayerJoined?.Invoke(this, new PlayerEventArgs(player));
            return await Task.FromResult(player);
        }

        /// <summary>
        ///     Removes a player from a session.
        /// </summary>
        public async Task<bool> LeaveSessionAsync(string sessionId, string playerId, CancellationToken cancellationToken = default(CancellationToken))
        {
            if (string.IsNullOrEmpty(sessionId) || string.IsNullOrEmpty(playerId) || !_sessions.TryGetValue(sessionId, out NetworkSession session))
            {
                return false;
            }

            NetworkPlayer player = session.Players.FirstOrDefault(p => p.PlayerId == playerId);
            if (player == null)
            {
                return false;
            }

            session.Players.Remove(player);
            session.PlayerCount = session.Players.Count;
            _playerSessions.TryRemove(playerId, out _);
            _clientToSessionMap.TryRemove(playerId, out _);
            PlayerLeft?.Invoke(this, new PlayerEventArgs(player));
            await Task.CompletedTask;
            return true;
        }

        /// <summary>
        ///     Gets the players currently registered in a session.
        /// </summary>
        public IReadOnlyList<NetworkPlayer> GetSessionPlayers(string sessionId)
        {
            if (!string.IsNullOrEmpty(sessionId) && _sessions.TryGetValue(sessionId, out NetworkSession session))
            {
                return session.Players.ToList();
            }

            return new List<NetworkPlayer>();
        }

        /// <summary>
        ///     Broadcasts a message to every connected player in a session.
        /// </summary>
        public async Task BroadcastToSessionAsync<T>(string sessionId, string channel, T message, bool reliable = true, string exceptPlayerId = null, CancellationToken cancellationToken = default(CancellationToken)) where T : IJsonSerializable
        {
            if (string.IsNullOrEmpty(sessionId) || !_sessions.TryGetValue(sessionId, out NetworkSession session) ||
                session.State == SessionState.Closed || _transport == null)
            {
                return;
            }

            string payload = _serializer.Serialize(message);
            List<Task> sends = new List<Task>();
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            foreach (NetworkPlayer player in session.Players)
            {
                if (player == null || player.PlayerId == exceptPlayerId || player.PlayerId == _localPlayer?.PlayerId)
                {
                    continue;
                }

                if (!_clientToSessionMap.TryGetValue(player.PlayerId, out string clientId) || string.IsNullOrEmpty(clientId))
                {
                    continue;
                }

                NetworkMessageEnvelope envelope = new NetworkMessageEnvelope
                {
                    MessageId = Guid.NewGuid().ToString(),
                    MessageType = typeof(T).Name,
                    SenderId = _localPlayer?.PlayerId,
                    TargetId = null,
                    Channel = channel,
                    Payload = payload,
                    ServerTimestamp = timestamp,
                    IsReliable = reliable,
                    SequenceNumber = (uint) (DateTime.UtcNow.Ticks % uint.MaxValue)
                };
                sends.Add(_transport.SendAsync(clientId, envelope, cancellationToken));
            }

            if (sends.Count > 0)
            {
                await Task.WhenAll(sends);
            }
        }




        /// <summary>
        /// Sends the message using the specified target player id
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <param name="targetPlayerId">The target player id</param>
        /// <param name="channel">The channel</param>
        /// <param name="message">The message</param>
        /// <param name="reliable">The reliable</param>
        public async Task SendMessageAsync<T>(string targetPlayerId, string channel, T message, bool reliable = true) where T : IJsonSerializable
        {
            string payload = _serializer.Serialize(message);
            NetworkMessageEnvelope envelope = new NetworkMessageEnvelope
            {
                MessageId = Guid.NewGuid().ToString(),
                MessageType = typeof(T).Name,
                SenderId = _localPlayer?.PlayerId,
                TargetId = targetPlayerId,
                Channel = channel,
                Payload = payload,
                ServerTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                IsReliable = reliable,
                SequenceNumber = (uint) (DateTime.UtcNow.Ticks % uint.MaxValue)
            };

            if (_clientToSessionMap.TryGetValue(targetPlayerId, out string clientId))
            {
                await _transport.SendAsync(clientId, envelope);
            }
        }




        /// <summary>
        /// Broadcasts the message using the specified channel
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <param name="channel">The channel</param>
        /// <param name="message">The message</param>
        /// <param name="reliable">The reliable</param>
        /// <param name="exceptPlayerId">The except player id</param>
        public async Task BroadcastMessageAsync<T>(string channel, T message, bool reliable = true, string exceptPlayerId = null) where T : IJsonSerializable
        {
            string payload = _serializer.Serialize(message);
            NetworkMessageEnvelope envelope = new NetworkMessageEnvelope
            {
                MessageId = Guid.NewGuid().ToString(),
                MessageType = typeof(T).Name,
                SenderId = _localPlayer?.PlayerId,
                TargetId = null,
                Channel = channel,
                Payload = payload,
                ServerTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                IsReliable = reliable,
                SequenceNumber = (uint) (DateTime.UtcNow.Ticks % uint.MaxValue)
            };


            await _transport.BroadcastAsync(envelope);
        }








        /// <summary>
        /// Registers the player in session using the specified player id
        /// </summary>
        /// <param name="playerId">The player id</param>
        /// <param name="playerName">The player name</param>
        public void RegisterPlayerInSession(string playerId, string playerName)
        {
            if (_currentSession != null)
            {
                NetworkPlayer player = new NetworkPlayer
                {
                    PlayerId = playerId,
                    PlayerName = playerName,
                    ConnectionState = PlayerConnectionState.Connected,
                    JoinedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                };

                if (!_currentSession.Players.Exists(p => p.PlayerId == playerId))
                {
                    _currentSession.Players.Add(player);
                    _currentSession.PlayerCount = _currentSession.Players.Count;
                    _playerSessions[playerId] = _currentSession.SessionId;
                }

                PlayerJoined?.Invoke(this, new PlayerEventArgs(player));
            }
        }




        /// <summary>
        /// Processes the messages using the specified cancellation token
        /// </summary>
        /// <param name="cancellationToken">The cancellation token</param>
        private async Task ProcessMessagesAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    (string clientId, NetworkMessageEnvelope message) = await _transport.ReceiveAsync(cancellationToken);
                    if (message.Channel == "system.disconnect")
                    {
                        await HandleDisconnectAsync(clientId, message, cancellationToken);
                        continue;
                    }

                    TrackClient(clientId, message.SenderId);
                    await DispatchMessageAsync(message);
                }
            }
            catch (Exception ex)
            {
                Error?.Invoke(this, new NetworkErrorEventArgs("Error processing messages", ex));
            }
        }

        /// <summary>
        /// Handles the disconnect using the specified client id
        /// </summary>
        /// <param name="clientId">The client id</param>
        /// <param name="message">The message</param>
        /// <param name="cancellationToken">The cancellation token</param>
        private async Task HandleDisconnectAsync(string clientId, NetworkMessageEnvelope message,
            CancellationToken cancellationToken)
        {
            _clientPlayers.TryRemove(clientId, out string disconnectedPlayerId);
            if (disconnectedPlayerId == null && message.SenderId != null)
            {
                disconnectedPlayerId = message.SenderId;
            }

            if (disconnectedPlayerId == null)
            {
                return;
            }

            _clientToSessionMap.TryRemove(disconnectedPlayerId, out _);
            if (_playerSessions.TryRemove(disconnectedPlayerId, out string sessionId))
            {
                await LeaveSessionAsync(sessionId, disconnectedPlayerId, cancellationToken);
            }

            if (_messageHandlers.TryGetValue(message.Channel, out Func<string, string, Task> disconnectHandler))
            {
                await disconnectHandler(disconnectedPlayerId, message.Payload ?? string.Empty);
            }
        }

        /// <summary>
        /// Tracks the client using the specified client id
        /// </summary>
        /// <param name="clientId">The client id</param>
        /// <param name="senderId">The sender id</param>
        private void TrackClient(string clientId, string senderId)
        {
            if (!string.IsNullOrEmpty(clientId) && !string.IsNullOrEmpty(senderId))
            {
                _clientPlayers[clientId] = senderId;
                _clientToSessionMap[senderId] = clientId;
            }
        }

        /// <summary>
        /// Dispatches the message using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        private async Task DispatchMessageAsync(NetworkMessageEnvelope message)
        {
            if (_messageHandlers.TryGetValue(message.Channel, out Func<string, string, Task> handler))
            {
                await handler(message.SenderId, message.Payload);
            }
        }
        /// <inheritdoc />
        protected override void StopOnDispose() => StopListeningAsync().Wait(TimeSpan.FromSeconds(5));

        /// <inheritdoc />
        protected override void CleanupOnDispose()
        {
            _cancellationTokenSource?.Dispose();
            _transport?.Dispose();
        }
    }
}