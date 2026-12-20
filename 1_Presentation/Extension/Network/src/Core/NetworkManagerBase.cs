// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:NetworkManagerBase.cs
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
using System.Threading;
using System.Threading.Tasks;
using Alis.Core.Aspect.Data.Json;

namespace Alis.Extension.Network.Core
{
    /// <summary>
    ///     Shared implementation for client and server network managers.
    /// </summary>
    public abstract class NetworkManagerBase : IDisposable
    {
        /// <summary>
        ///     The manager identifier.
        /// </summary>
        protected readonly string _id;

        /// <summary>
        ///     The synchronization object.
        /// </summary>
        protected readonly object _lockObject = new object();

        /// <summary>
        ///     The message handlers.
        /// </summary>
        protected readonly ConcurrentDictionary<string, Func<string, string, Task>> _messageHandlers;

        /// <summary>
        ///     The cancellation token source.
        /// </summary>
        protected CancellationTokenSource _cancellationTokenSource;

        /// <summary>
        ///     The configuration.
        /// </summary>
        protected NetworkConfig _config;

        /// <summary>
        ///     The current session.
        /// </summary>
        protected NetworkSession _currentSession;

        /// <summary>
        ///     Whether the manager is disposed.
        /// </summary>
        protected bool _isDisposed;

        /// <summary>
        ///     The local player.
        /// </summary>
        protected NetworkPlayer _localPlayer;

        /// <summary>
        ///     The serializer.
        /// </summary>
        protected INetworkSerializer _serializer;

        /// <summary>
        ///     The current state.
        /// </summary>
        protected NetworkManagerState _state = NetworkManagerState.Uninitialized;

        /// <summary>
        ///     Initializes a new instance of the <see cref="NetworkManagerBase" /> class.
        /// </summary>
        protected NetworkManagerBase()
        {
            _id = Guid.NewGuid().ToString();
            _messageHandlers = new ConcurrentDictionary<string, Func<string, string, Task>>();
        }

        /// <summary>
        ///     Gets the manager identifier.
        /// </summary>
        public string Id => _id;

        /// <summary>
        ///     Gets the current network state.
        /// </summary>
        public NetworkManagerState State => _state;

        /// <summary>
        ///     Gets the current session.
        /// </summary>
        public NetworkSession CurrentSession => _currentSession;

        /// <summary>
        ///     Gets the local player.
        /// </summary>
        public NetworkPlayer LocalPlayer => _localPlayer;

        /// <summary>
        ///     Gets the configuration.
        /// </summary>
        public NetworkConfig Config => _config;

        /// <summary>
        ///     Registers a message handler for a channel.
        /// </summary>
        public void RegisterMessageHandler(string channel, Func<string, string, Task> handler)
        {
            _messageHandlers.AddOrUpdate(channel, handler, (key, old) => handler);
        }

        /// <summary>
        ///     Unregisters a message handler for a channel.
        /// </summary>
        public void UnregisterMessageHandler(string channel)
        {
            _messageHandlers.TryRemove(channel, out _);
        }

        /// <summary>
        ///     Gets the connected players.
        /// </summary>
        public IReadOnlyList<NetworkPlayer> GetConnectedPlayers() => _currentSession?.Players ?? new List<NetworkPlayer>();

        /// <summary>
        ///     Gets a player by identifier.
        /// </summary>
        public NetworkPlayer GetPlayer(string playerId)
        {
            return _currentSession?.Players.Find(p => p.PlayerId == playerId);
        }

        /// <summary>
        ///     Disposes this manager.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        ///     Releases the managed resources used by the manager.
        /// </summary>
        /// <param name="disposing">Whether to release managed resources.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;

            if (!disposing)
            {
                return;
            }

            try
            {
                StopOnDispose();
            }
            finally
            {
                CleanupOnDispose();
            }
        }

        /// <summary>
        ///     Stops network activity while disposing.
        /// </summary>
        protected abstract void StopOnDispose();

        /// <summary>
        ///     Releases resources while disposing.
        /// </summary>
        protected abstract void CleanupOnDispose();
    }
}
