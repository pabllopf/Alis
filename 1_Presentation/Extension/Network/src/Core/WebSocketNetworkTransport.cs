// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:WebSocketNetworkTransport.cs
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
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Alis.Extension.Network.Core
{
    /// <summary>
    ///     WebSocket-based network transport implementation
    /// </summary>
    public sealed class WebSocketNetworkTransport : INetworkTransport
    {
        /// <summary>
        ///     The client sockets
        /// </summary>
        internal readonly ConcurrentDictionary<string, WebSocket> _clientSockets;

        /// <summary>
        ///     The host
        /// </summary>
        internal readonly string _host;

        /// <summary>
        ///     The lock object
        /// </summary>
        internal readonly object _lockObject = new object();

        /// <summary>
        ///     The message queue
        /// </summary>
        internal readonly ConcurrentQueue<(string ClientId, NetworkMessageEnvelope Message)> _messageQueue;

        /// <summary>
        ///     The port
        /// </summary>
        internal readonly int _port;

        /// <summary>
        ///     The serializer
        /// </summary>
        internal readonly INetworkSerializer _serializer;

        /// <summary>
        ///     The is disposed
        /// </summary>
        private bool _isDisposed;

        /// <summary>
        ///     Serializes sends across all sockets of the transport
        /// </summary>
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);

        /// <summary>
        ///     The disconnected
        /// </summary>
        private NetworkTransportState _state = NetworkTransportState.Disconnected;

        /// <summary>
        ///     The tcp listener
        /// </summary>
        private TcpListener _tcpListener;

        /// <summary>
        ///     Initializes transport with Uri configuration
        /// </summary>
        public WebSocketNetworkTransport(Uri listenUri = null)
        {
            _serializer = new NetworkSerializer();
            _clientSockets = new ConcurrentDictionary<string, WebSocket>();
            _messageQueue = new ConcurrentQueue<(string, NetworkMessageEnvelope)>();

            if (listenUri != null)
            {
                _host = listenUri.Host;
                _port = listenUri.Port > 0 ? listenUri.Port : 8888;
            }
            else
            {
                _host = IPAddress.Loopback.ToString();
                _port = 8888;
            }
        }

        /// <summary>
        ///     Gets transport state
        /// </summary>
        public NetworkTransportState State => _state;

        /// <summary>
        ///     Sends message to specific client
        /// </summary>
        public async Task SendAsync(string clientId, NetworkMessageEnvelope message, CancellationToken cancellationToken = default(CancellationToken))
        {
            if (!_clientSockets.TryGetValue(clientId, out WebSocket socket))
            {
                throw new InvalidOperationException($"Client {clientId} not found");
            }

            if (socket.State != WebSocketState.Open)
            {
                throw new InvalidOperationException($"Client {clientId} connection not open");
            }

            string json = _serializer.SerializeEnvelope(message);
            byte[] buffer = Encoding.UTF8.GetBytes(json);

            await _sendLock.WaitAsync(cancellationToken);
            try
            {
                if (!_clientSockets.TryGetValue(clientId, out socket))
                {
                    throw new InvalidOperationException($"Client {clientId} not found");
                }

                if (socket.State != WebSocketState.Open)
                {
                    throw new InvalidOperationException($"Client {clientId} connection not open");
                }

                await socket.SendAsync(new ArraySegment<byte>(buffer), WebSocketMessageType.Text, true, cancellationToken);
            }
            finally
            {
                _sendLock.Release();
            }
        }

        /// <summary>
        ///     Broadcasts message to all clients
        /// </summary>
        public async Task BroadcastAsync(NetworkMessageEnvelope message, string exceptClientId = null, CancellationToken cancellationToken = default(CancellationToken))
        {
            string json = _serializer.SerializeEnvelope(message);
            byte[] buffer = Encoding.UTF8.GetBytes(json);

            await _sendLock.WaitAsync(cancellationToken);
            try
            {
                List<Task> tasks = new List<Task>();

                foreach (KeyValuePair<string, WebSocket> kvp in _clientSockets)
                {
                    if (kvp.Key == exceptClientId || kvp.Value.State != WebSocketState.Open)
                    {
                        continue;
                    }

                    tasks.Add(kvp.Value.SendAsync(new ArraySegment<byte>(buffer), WebSocketMessageType.Text, true, cancellationToken));
                }

                await Task.WhenAll(tasks);
            }
            finally
            {
                _sendLock.Release();
            }
        }

        /// <summary>
        ///     Receives next message from queue
        /// </summary>
        public async Task<(string ClientId, NetworkMessageEnvelope Message)> ReceiveAsync(CancellationToken cancellationToken = default(CancellationToken))
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (_messageQueue.TryDequeue(out (string ClientId, NetworkMessageEnvelope Message) message))
                {
                    return message;
                }

                await Task.Delay(10, cancellationToken);
            }

            throw new OperationCanceledException();
        }

        /// <summary>
        ///     Starts listening for connections
        /// </summary>
        public Task StartAsync(CancellationToken cancellationToken = default(CancellationToken))
        {
            lock (_lockObject)
            {
                if (_state != NetworkTransportState.Disconnected)
                {
                    throw new InvalidOperationException("Transport already started");
                }

                _state = NetworkTransportState.Connecting;
            }

            try
            {
                IPAddress ipAddress = ResolveListenAddress(_host);
                _tcpListener = new TcpListener(ipAddress, _port);
                _tcpListener.Start();
                _state = NetworkTransportState.Connected;

                _ = AcceptConnectionsAsync(cancellationToken);
                return Task.CompletedTask;
            }
            catch (Exception)
            {
                _state = NetworkTransportState.Disconnected;
                throw;
            }
        }

        /// <summary>
        ///     Resolves an IP literal or host name to a bindable address. IPv4 is preferred for listeners.
        /// </summary>
        internal static IPAddress ResolveListenAddress(string host) => ResolveListenAddress(host, Dns.GetHostAddresses);

        /// <summary>
        ///     Resolves a host using the supplied resolver (used by deterministic unit tests).
        /// </summary>
        internal static IPAddress ResolveListenAddress(string host, Func<string, IPAddress[]> resolver)
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                return IPAddress.Loopback;
            }

            if (IPAddress.TryParse(host, out IPAddress parsed))
            {
                return parsed;
            }

            if (IsNumericDotsOnly(host))
            {
                throw new FormatException("Invalid IP address: " + host);
            }

            IPAddress resolved = TryResolveHost(host, resolver);
            if (resolved != null)
            {
                return resolved;
            }

            throw new FormatException("Unable to resolve listen host: " + host);
        }

        /// <summary>
        /// Ises the numeric dots only using the specified host
        /// </summary>
        /// <param name="host">The host</param>
        /// <returns>The bool</returns>
        private static bool IsNumericDotsOnly(string host)
        {
            for (int i = 0; i < host.Length; i++)
            {
                if (host[i] != '.' && (host[i] < '0' || host[i] > '9'))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Tries the resolve host using the specified host
        /// </summary>
        /// <param name="host">The host</param>
        /// <param name="resolver">The resolver</param>
        /// <exception cref="FormatException"></exception>
        /// <returns>The ip address</returns>
        private static IPAddress TryResolveHost(string host, Func<string, IPAddress[]> resolver)
        {
            try
            {
                IPAddress[] addresses = (resolver ?? Dns.GetHostAddresses)(host);
                return SelectPreferredAddress(addresses);
            }
            catch (Exception ex) when (!(ex is FormatException))
            {
                throw new FormatException("Unable to resolve listen host: " + host, ex);
            }
        }

        /// <summary>
        /// Selects the preferred address using the specified addresses
        /// </summary>
        /// <param name="addresses">The addresses</param>
        /// <returns>The ip address</returns>
        private static IPAddress SelectPreferredAddress(IPAddress[] addresses)
        {
            if (addresses == null)
            {
                return null;
            }

            for (int i = 0; i < addresses.Length; i++)
            {
                if (addresses[i] != null && addresses[i].AddressFamily == AddressFamily.InterNetwork)
                {
                    return addresses[i];
                }
            }

            return addresses.Length > 0 ? addresses[0] : null;
        }
        /// <summary>
        ///     Stops listening
        /// </summary>
        public async Task StopAsync(CancellationToken cancellationToken = default(CancellationToken))
        {
            lock (_lockObject)
            {
                if (_state == NetworkTransportState.Disconnected || _state == NetworkTransportState.Disconnecting)
                {
                    return;
                }

                _state = NetworkTransportState.Disconnecting;
            }

            try
            {
                _tcpListener?.Stop();

                List<Task> tasks = new List<Task>();
                foreach (WebSocket socket in _clientSockets.Values)
                {
                    if (socket.State == WebSocketState.Open)
                    {
                        tasks.Add(socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, cancellationToken));
                    }
                }

                await Task.WhenAll(tasks);
                _clientSockets.Clear();
                _state = NetworkTransportState.Disconnected;
            }
            catch (Exception)
            {
                _state = NetworkTransportState.Disconnected;
                throw;
            }
        }

        /// <summary>
        ///     Disposes transport
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;

            try
            {
                StopAsync().Wait(TimeSpan.FromSeconds(5));
            }
            finally
            {
                _tcpListener?.Stop();

                foreach (WebSocket socket in _clientSockets.Values)
                {
                    socket?.Dispose();
                }

                _clientSockets.Clear();
                GC.SuppressFinalize(this);
                _sendLock.Dispose();
            }
        }

        /// <summary>
        ///     Accepts incoming connections
        /// </summary>
        private async Task AcceptConnectionsAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested && (_state == NetworkTransportState.Connected) && _tcpListener != null)
                {
                    TcpClient tcpClient = await _tcpListener.AcceptTcpClientAsync();
                    _ = HandleClientAsync(tcpClient, cancellationToken);
                }
            }
            catch (Exception ex) when (ex is ObjectDisposedException || ex is SocketException || ex is OperationCanceledException)
            {
            }
        }

        /// <summary>
        ///     Handles client connection
        /// </summary>
        private async Task HandleClientAsync(TcpClient tcpClient, CancellationToken cancellationToken)
        {
            string clientId = Guid.NewGuid().ToString();

            try
            {
                using (tcpClient)
                {
                    Stream stream = tcpClient.GetStream();
                    IWebSocketServerFactory factory = new WebSocketServerFactory();
                    WebSocketHttpContext context = await factory.ReadHttpHeaderFromStreamAsync(stream, cancellationToken);

                    if (!context.IsWebSocketRequest)
                    {
                        return;
                    }

                    WebSocket socket = await factory.AcceptWebSocketAsync(context, new WebSocketServerOptions(), cancellationToken);
                    _clientSockets.TryAdd(clientId, socket);

                    await ReceiveFromClientAsync(clientId, socket, cancellationToken);
                }
            }
            catch (Exception)
            {
                _clientSockets.TryRemove(clientId, out _);
            }
        }

        /// <summary>
        ///     Receives messages from client
        /// </summary>
        private async Task ReceiveFromClientAsync(string clientId, WebSocket socket, CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[1024 * 64];

            try
            {
                while ((socket.State == WebSocketState.Open) && !cancellationToken.IsCancellationRequested)
                {
                    WebSocketReceiveResult result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, cancellationToken);
                        break;
                    }

                    string json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    NetworkMessageEnvelope envelope = _serializer.DeserializeEnvelope(json);
                    _messageQueue.Enqueue((clientId, envelope));
                }
            }
            finally
            {
                _clientSockets.TryRemove(clientId, out _);
                socket?.Dispose();
                _messageQueue.Enqueue((clientId, new NetworkMessageEnvelope
                {
                    MessageId = Guid.NewGuid().ToString(),
                    MessageType = "system",
                    SenderId = clientId,
                    Channel = "system.disconnect",
                    Payload = string.Empty,
                    ServerTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                }));
            }
        }
    }
}