// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:NetworkClientManager.cs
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
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Alis.Core.Aspect.Data.Json;
using Alis.Extension.Network.Core;

namespace Alis.Extension.Network.Client
{
    /// <summary>
    ///     Client-side network manager implementation
    /// </summary>
    public sealed class NetworkClientManager : NetworkManagerBase, INetworkClientManager
    {
        /// <summary>
        ///     The id
        /// </summary>

        /// <summary>
        ///     The lock object
        /// </summary>

        /// <summary>
        ///     The message handlers
        /// </summary>

        /// <summary>
        ///     The cancellation token source
        /// </summary>

        /// <summary>
        ///     The config
        /// </summary>

        /// <summary>
        ///     The current session
        /// </summary>

        /// <summary>
        ///     The is disposed
        /// </summary>

        /// <summary>
        ///     The local player
        /// </summary>

        /// <summary>
        ///     The serializer
        /// </summary>

        /// <summary>
        ///     The server socket
        /// </summary>
        private WebSocket _serverSocket;

        /// <summary>
        ///     The client factory owning the active TCP connection
        /// </summary>
        private WebSocketClientFactory _clientFactory;

        /// <summary>
        ///     Serializes concurrent sends on the single WebSocket connection
        /// </summary>
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);

        /// <summary>
        ///     The server uri
        /// </summary>
        private Uri _serverUri;

        /// <summary>
        ///     The uninitialized
        /// </summary>

        /// <summary>
        ///     Initializes client manager
        /// </summary>
        public NetworkClientManager()
        {
        }

        /// <summary>
        ///     Gets manager identifier
        /// </summary>

        /// <summary>
        ///     Gets current network state
        /// </summary>

        /// <summary>
        ///     Gets current session
        /// </summary>

        /// <summary>
        ///     Gets local player
        /// </summary>

        /// <summary>
        ///     Gets configuration
        /// </summary>

        /// <summary>
        ///     Gets server URI
        /// </summary>
        public Uri ServerUri => _serverUri;

        /// <summary>
        ///     Player joined event
        /// </summary>
        public event EventHandler<PlayerEventArgs> PlayerJoined;

        /// <summary>
        ///     Player left event
        /// </summary>
        public event EventHandler<PlayerEventArgs> PlayerLeft;

        /// <summary>
        ///     Connected event
        /// </summary>
        public event EventHandler<EventArgs> Connected;

        /// <summary>
        ///     Disconnected event
        /// </summary>
        public event EventHandler<EventArgs> Disconnected;

        /// <summary>
        ///     Error event
        /// </summary>
        public event EventHandler<NetworkErrorEventArgs> Error;

        /// <summary>
        ///     Server message received event
        /// </summary>
        public event EventHandler<ServerMessageEventArgs> ServerMessageReceived;

        /// <summary>
        ///     Initializes manager
        /// </summary>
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
            }

            await Task.CompletedTask;
        }

        /// <summary>
        ///     Starts manager
        /// </summary>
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
        ///     Stops manager
        /// </summary>
        public async Task StopAsync(CancellationToken cancellationToken = default(CancellationToken))
        {
            await DisconnectAsync(cancellationToken);
        }

        /// <summary>
        ///     Connects to server
        /// </summary>
        public async Task ConnectAsync(Uri serverUri, string playerName, CancellationToken cancellationToken = default(CancellationToken))
        {
            lock (_lockObject)
            {
                if ((_state != NetworkManagerState.Idle) && (_state != NetworkManagerState.Disconnected))
                {
                    throw new InvalidOperationException("Cannot connect in current state");
                }

                _state = NetworkManagerState.Connecting;
            }

            try
            {
                _serverUri = serverUri;

                _clientFactory = new WebSocketClientFactory();
                _serverSocket = await _clientFactory.ConnectAsync(serverUri, cancellationToken);

                _localPlayer = new NetworkPlayer
                {
                    PlayerId = Guid.NewGuid().ToString(),
                    PlayerName = playerName,
                    ConnectionState = PlayerConnectionState.Connected,
                    JoinedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                };

                _cancellationTokenSource = new CancellationTokenSource();
                _ = ReceiveMessagesAsync(_cancellationTokenSource.Token);

                lock (_lockObject)
                {
                    _state = NetworkManagerState.Connected;
                }

                string handshakePayload = "{\"action\":\"join\",\"playerId\":\"" + EscapeJson(_localPlayer.PlayerId) +
                                          "\",\"playerName\":\"" + EscapeJson(_localPlayer.PlayerName) + "\"}";
                NetworkMessageEnvelope handshakeEnvelope = new NetworkMessageEnvelope
                {
                    MessageId = Guid.NewGuid().ToString(),
                    MessageType = "system",
                    SenderId = _localPlayer.PlayerId,
                    Channel = "system.join",
                    Payload = handshakePayload,
                    ClientTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    IsReliable = true,
                    SequenceNumber = 0
                };
                await SendEnvelopeAsync(handshakeEnvelope, CancellationToken.None);

                Connected?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                lock (_lockObject)
                {
                    _state = NetworkManagerState.Error;
                }

                Error?.Invoke(this, new NetworkErrorEventArgs("Failed to connect to server", ex));
                throw;
            }
        }

        /// <summary>
        ///     Disconnects from server
        /// </summary>
        public async Task DisconnectAsync(CancellationToken cancellationToken = default(CancellationToken))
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

                if ((_serverSocket != null) && (_serverSocket.State == WebSocketState.Open))
                {
                    await _serverSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, cancellationToken);
                }

                _serverSocket?.Dispose();
                _serverSocket = null;
                _clientFactory?.Dispose();
                _clientFactory = null;
                _currentSession = null;
                _localPlayer = null;

                lock (_lockObject)
                {
                    _state = NetworkManagerState.Disconnected;
                }

                Disconnected?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                Error?.Invoke(this, new NetworkErrorEventArgs("Error during disconnect", ex));
            }
        }

        /// <summary>
        ///     Sends message to specific player
        /// </summary>
        public async Task SendMessageAsync<T>(string targetPlayerId, string channel, T message, bool reliable = true) where T : IJsonSerializable
        {
            EnsureConnected();

            string payload = _serializer.Serialize(message);
            NetworkMessageEnvelope envelope = new NetworkMessageEnvelope
            {
                MessageId = Guid.NewGuid().ToString(),
                MessageType = typeof(T).Name,
                SenderId = _localPlayer?.PlayerId,
                TargetId = targetPlayerId,
                Channel = channel,
                Payload = payload,
                ClientTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                IsReliable = reliable,
                SequenceNumber = (uint) (DateTime.UtcNow.Ticks % uint.MaxValue)
            };

            await SendEnvelopeAsync(envelope, CancellationToken.None);
        }

        /// <summary>
        ///     Broadcasts message
        /// </summary>
        public async Task BroadcastMessageAsync<T>(string channel, T message, bool reliable = true, string exceptPlayerId = null) where T : IJsonSerializable
        {
            EnsureConnected();

            string payload = _serializer.Serialize(message);
            NetworkMessageEnvelope envelope = new NetworkMessageEnvelope
            {
                MessageId = Guid.NewGuid().ToString(),
                MessageType = typeof(T).Name,
                SenderId = _localPlayer?.PlayerId,
                TargetId = null,
                Channel = channel,
                Payload = payload,
                ClientTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                IsReliable = reliable,
                SequenceNumber = (uint) (DateTime.UtcNow.Ticks % uint.MaxValue)
            };

            await SendEnvelopeAsync(envelope, CancellationToken.None);
        }

        /// <summary>
        ///     Sends a serialized envelope exclusively on the active socket.
        /// </summary>
        private async Task SendEnvelopeAsync(NetworkMessageEnvelope envelope, CancellationToken cancellationToken)
        {
            EnsureConnected();
            string json = _serializer.SerializeEnvelope(envelope);
            byte[] buffer = Encoding.UTF8.GetBytes(json);
            await _sendLock.WaitAsync(cancellationToken);
            try
            {
                WebSocket socket = _serverSocket;
                if (socket == null || socket.State != WebSocketState.Open)
                {
                    throw new InvalidOperationException("Not connected to server");
                }

                await socket.SendAsync(new ArraySegment<byte>(buffer), WebSocketMessageType.Text, true, cancellationToken);
            }
            finally
            {
                _sendLock.Release();
            }
        }

        /// <summary>
        ///     Throws when there is no open connection.
        /// </summary>
        private void EnsureConnected()
        {
            if (_serverSocket == null || _serverSocket.State != WebSocketState.Open)
            {
                throw new InvalidOperationException("Not connected to server");
            }
        }

        /// <summary>
        ///     Escapes a string for the JSON join handshake payload.
        /// </summary>
        private static string EscapeJson(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");
        }


        /// <summary>
        ///     Receives messages from server
        /// </summary>
        private async Task ReceiveMessagesAsync(CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[1024 * 64];

            try
            {
                while ((_serverSocket.State == WebSocketState.Open) && !cancellationToken.IsCancellationRequested)
                {
                    WebSocketReceiveResult result = await _serverSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        await _serverSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, cancellationToken);
                        break;
                    }

                    (result, buffer) = await AssembleMessageAsync(buffer, result, cancellationToken);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        break;
                    }

                    await DispatchMessageAsync(buffer, result.Count);
                }
            }
            catch (Exception ex)
            {
                Error?.Invoke(this, new NetworkErrorEventArgs("Error receiving messages", ex));
            }
            finally
            {
                await DisconnectAsync();
            }
        }

        /// <summary>
        /// Assembles the message using the specified buffer
        /// </summary>
        /// <param name="buffer">The buffer</param>
        /// <param name="result">The result</param>
        /// <param name="cancellationToken">The cancellation token</param>
        /// <returns>A task containing the web socket receive result result byte array buffer</returns>
        private async Task<(WebSocketReceiveResult Result, byte[] Buffer)> AssembleMessageAsync(byte[] buffer,
            WebSocketReceiveResult result, CancellationToken cancellationToken)
        {
            if (result.EndOfMessage)
            {
                return (result, buffer);
            }

            using MemoryStream assembled = new MemoryStream();
            await assembled.WriteAsync(buffer, 0, result.Count, cancellationToken);
            while (!result.EndOfMessage)
            {
                result = await _serverSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    break;
                }

                await assembled.WriteAsync(buffer, 0, result.Count, cancellationToken);
            }

            if (result.MessageType == WebSocketMessageType.Close)
            {
                return (result, buffer);
            }

            byte[] assembledBuffer = assembled.ToArray();
            return (new WebSocketReceiveResult(assembledBuffer.Length, result.MessageType, true), assembledBuffer);
        }

        /// <summary>
        /// Dispatches the message using the specified buffer
        /// </summary>
        /// <param name="buffer">The buffer</param>
        /// <param name="count">The count</param>
        private async Task DispatchMessageAsync(byte[] buffer, int count)
        {
            string json = Encoding.UTF8.GetString(buffer, 0, count);
            NetworkMessageEnvelope envelope = _serializer.DeserializeEnvelope(json);

            if (_messageHandlers.TryGetValue(envelope.Channel, out Func<string, string, Task> handler))
            {
                await handler(envelope.SenderId, envelope.Payload);
            }

            ServerMessageReceived?.Invoke(this, new ServerMessageEventArgs(envelope.Channel, envelope.Payload));
        }
        /// <inheritdoc />
        protected override void StopOnDispose() => DisconnectAsync().Wait(TimeSpan.FromSeconds(5));

        /// <inheritdoc />
        protected override void CleanupOnDispose()
        {
            _cancellationTokenSource?.Dispose();
            _serverSocket?.Dispose();
            _clientFactory?.Dispose();
            _sendLock.Dispose();
        }
    }
}