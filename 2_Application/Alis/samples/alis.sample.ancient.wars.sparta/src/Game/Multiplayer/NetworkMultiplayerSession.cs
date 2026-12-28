//  --------------------------------------------------------------------------
//  File:NetworkMultiplayerSession.cs
//  Alis Sample RTS - host/guest rooms and lockstep turns over Alis.Extension.Network
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Alis.Extension.Network.Client;
using Alis.Extension.Network.Core;
using Alis.Extension.Network.Server;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer
{
    /// <summary>
    ///     Owns the ALIS network managers for one multiplayer room. The host runs a
    ///     <see cref="NetworkServerManager"/> and is authoritative for room membership, lobby state,
    ///     chat and lockstep tick batches; up to three guests join with <see cref="NetworkClientManager" />.
    /// </summary>
    public sealed class NetworkMultiplayerSession : IDisposable
    {
        /// <summary>
        /// The inbound origin enum
        /// </summary>
        private enum InboundOrigin
        {
            /// <summary>
            /// The server inbound origin
            /// </summary>
            Server,
            /// <summary>
            /// The client inbound origin
            /// </summary>
            Client,
            /// <summary>
            /// The probe inbound origin
            /// </summary>
            Probe,
            /// <summary>
            /// The peer left inbound origin
            /// </summary>
            PeerLeft,
            /// <summary>
            /// The control inbound origin
            /// </summary>
            Control
        }

        /// <summary>
        /// The inbound item class
        /// </summary>
        private sealed class InboundItem
        {
            /// <summary>
            /// The origin
            /// </summary>
            public InboundOrigin Origin;
            /// <summary>
            /// The source
            /// </summary>
            public object Source;
            /// <summary>
            /// The empty
            /// </summary>
            public string Channel = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string SenderId = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string Payload = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string Code = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string Arg = string.Empty;
        }

        /// <summary>
        /// The outbound item class
        /// </summary>
        private sealed class OutboundItem
        {
            /// <summary>
            /// The send
            /// </summary>
            public Func<CancellationToken, Task> Send;
        }

        /// <summary>
        /// The lobby
        /// </summary>
        private readonly LocalLobby _lobby;
        /// <summary>
        /// The inbound item
        /// </summary>
        private readonly ConcurrentQueue<InboundItem> _inbound = new ConcurrentQueue<InboundItem>();
        /// <summary>
        /// The outbound item
        /// </summary>
        private readonly ConcurrentQueue<OutboundItem> _outbound = new ConcurrentQueue<OutboundItem>();
        /// <summary>
        /// The semaphore slim
        /// </summary>
        private readonly SemaphoreSlim _outboundSignal = new SemaphoreSlim(0);
        /// <summary>
        /// The cancellation token source
        /// </summary>
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        /// <summary>
        /// The outbound task
        /// </summary>
        private readonly Task _outboundTask;
        /// <summary>
        /// The sim command
        /// </summary>
        private readonly List<SimCommand> _pendingCommands = new List<SimCommand>();
        /// <summary>
        /// The sim command
        /// </summary>
        private readonly Dictionary<int, Dictionary<string, List<SimCommand>>> _hostTurns = new Dictionary<int, Dictionary<string, List<SimCommand>>>();
        /// <summary>
        /// The network game turn
        /// </summary>
        private readonly SortedDictionary<int, NetworkGameTurn> _pendingClientTicks = new SortedDictionary<int, NetworkGameTurn>();
        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly HashSet<string> _leftPlayers = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>
        /// The network serializer
        /// </summary>
        private static readonly NetworkSerializer PayloadSerializer = new NetworkSerializer();

        /// <summary>
        /// The server
        /// </summary>
        private NetworkServerManager _server;
        /// <summary>
        /// The client
        /// </summary>
        private NetworkClientManager _client;
        /// <summary>
        /// The probe client
        /// </summary>
        private NetworkClientManager _probeClient;
        /// <summary>
        /// The probe cancellation
        /// </summary>
        private CancellationTokenSource _probeCancellation;
        /// <summary>
        /// The host uri
        /// </summary>
        private Uri _hostUri;
        /// <summary>
        /// The probe address
        /// </summary>
        private Uri _probeAddress;
        /// <summary>
        /// The empty
        /// </summary>
        private string _localPlayerId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _sessionId = string.Empty;
        /// <summary>
        /// The host
        /// </summary>
        private bool _host;
        /// <summary>
        /// The joined
        /// </summary>
        private bool _joined;
        /// <summary>
        /// The world attached
        /// </summary>
        private bool _worldAttached;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;
        /// <summary>
        /// The connection lost
        /// </summary>
        private bool _connectionLost;
        /// <summary>
        /// The pending match ready
        /// </summary>
        private bool _pendingMatchReady;
        /// <summary>
        /// The max human slots
        /// </summary>
        private int _roomCapacity = LocalLobby.MaxHumanSlots;
        /// <summary>
        /// The max human slots
        /// </summary>
        private int _mapCapacity = LocalLobby.MaxHumanSlots;
        /// <summary>
        /// The map index
        /// </summary>
        private int _mapIndex;
        /// <summary>
        /// The host tick
        /// </summary>
        private int _hostTick;
        /// <summary>
        /// The client world tick
        /// </summary>
        private int _clientWorldTick;
        /// <summary>
        /// The last turn sent tick
        /// </summary>
        private int _lastTurnSentTick = -1;
        /// <summary>
        /// The outbound active
        /// </summary>
        private int _outboundActive;
        /// <summary>
        /// The match config
        /// </summary>
        private NetworkMatchConfig _matchConfig;
        /// <summary>
        /// The pending match
        /// </summary>
        private NetworkMatchConfig _pendingMatch;

        /// <summary>Creates a network session that mutates the given lobby model.</summary>
        /// <param name="lobby">Lobby model shown by the multiplayer screens.</param>
        public NetworkMultiplayerSession(LocalLobby lobby)
        {
            _lobby = lobby ?? throw new ArgumentNullException(nameof(lobby));
            _outboundTask = Task.Run(ProcessOutboundAsync);
        }

        /// <summary>Lobby model owned by this session.</summary>
        public LocalLobby Lobby => _lobby;

        /// <summary>True when this peer hosts the room.</summary>
        public bool IsHost => _host;

        /// <summary>True when this peer owns a live host server or guest client.</summary>
        public bool IsConnected => !_disposed && (_host ? _server != null : _joined && _client != null);

        /// <summary>True while a battle is configured or running.</summary>
        public bool IsMatchActive => _matchConfig != null;

        /// <summary>True when the remote host or server connection failed unexpectedly.</summary>
        public bool ConnectionLost => _connectionLost;

        /// <summary>True when no queued outbound sends are waiting or executing.</summary>
        public bool IsOutboundIdle => _outbound.IsEmpty && Volatile.Read(ref _outboundActive) == 0;

        /// <summary>Stable local network player identifier assigned by the active manager.</summary>
        public string LocalPlayerId => _localPlayerId;

        /// <summary>Stable network session identifier.</summary>
        public string SessionId => _sessionId;

        /// <summary>Active match configuration after the host starts the battle.</summary>
        public NetworkMatchConfig MatchConfig => _matchConfig;

        /// <summary>Raised on the pump thread for locally relevant in-game chat messages.</summary>
        public event Action<NetworkChatMessage> MatchChatReceived;

        /// <summary>Raised on the pump thread with localization key and optional argument.</summary>
        public event Action<string, string> StatusChanged;

        // ------------------------------------------------------------------
        // Room lifecycle
        // ------------------------------------------------------------------

        /// <summary>Starts hosting a room on the given WebSocket address.</summary>
        /// <param name="listenUri">Listen address, for example ws://0.0.0.0:47624/.</param>
        /// <param name="roomName">Hosted room name.</param>
        /// <param name="mapIndex">Selected map index.</param>
        /// <param name="factionIndex">Host faction index (0-2).</param>
        /// <param name="mapCapacity">Map player capacity from the catalogue.</param>
        /// <param name="errorKey">Localization key when hosting fails.</param>
        public bool Host(Uri listenUri, string roomName, int mapIndex, int factionIndex, int mapCapacity, out string errorKey)
        {
            errorKey = string.Empty;
            if (_disposed)
            {
                errorKey = "mp.host_failed";
                return false;
            }

            if (OperatingSystem.IsBrowser())
            {
                errorKey = "mp.network_unavailable";
                return false;
            }

            if (listenUri == null)
            {
                errorKey = "mp.invalid_address";
                return false;
            }

            if (_server != null || _client != null)
            {
                errorKey = "mp.host_failed";
                return false;
            }

            NetworkServerManager server = new NetworkServerManager();
            try
            {
                _mapCapacity = mapCapacity;
                _roomCapacity = LocalLobby.RoomCapacity(mapCapacity);
                _mapIndex = Math.Max(0, mapIndex);
                server.InitializeAsync(new NetworkConfig { MaxPlayers = _roomCapacity }).GetAwaiter().GetResult();
                RegisterClientOrServerHandlers(server, InboundOrigin.Server);
                server.PlayerLeft += (sender, args) => EnqueueControl(InboundOrigin.PeerLeft, args?.Player?.PlayerId, string.Empty, string.Empty, server);
                server.Error += (sender, args) => EnqueueControl(InboundOrigin.Control, "mp.host_failed", args?.Exception?.Message ?? string.Empty, string.Empty, server);
                server.ListenAsync(listenUri).GetAwaiter().GetResult();
                NetworkSession networkSession = server.CreateSessionAsync(string.IsNullOrWhiteSpace(roomName) ? "Aegean Host" : roomName.Trim(), _roomCapacity).GetAwaiter().GetResult();
                _server = server;
                _host = true;
                _hostUri = listenUri;
                _sessionId = networkSession.SessionId;
                _localPlayerId = server.LocalPlayer.PlayerId;
                _lobby.ClearRoom();
                _lobby.ClearSessions();
                _lobby.CreateNetworkGame(networkSession.SessionName, _mapIndex, factionIndex, _localPlayerId);
                return true;
            }
            catch (Exception)
            {
                try
                {
                    server.Dispose();
                }
                catch (Exception)
                {
                }

                errorKey = "mp.host_failed";
                return false;
            }
        }

        /// <summary>Probes a server address and fills <see cref="LocalLobby.Sessions" /> with found rooms.</summary>
        public void Probe(Uri address, string localName)
        {
            if (_disposed)
            {
                return;
            }

            if (OperatingSystem.IsBrowser())
            {
                RaiseStatus("mp.network_unavailable", string.Empty);
                return;
            }

            CancelProbe();
            _lobby.ClearSessions();
            if (address == null)
            {
                RaiseStatus("mp.invalid_address", string.Empty);
                return;
            }

            NetworkClientManager probe = new NetworkClientManager();
            CancellationTokenSource cancellation = new CancellationTokenSource();
            _probeClient = probe;
            _probeCancellation = cancellation;
            _probeAddress = address;
            RegisterHandlers(probe, InboundOrigin.Probe, probe);
            probe.Error += (sender, args) => EnqueueControl(InboundOrigin.Control, "mp.unreachable", args?.Exception?.Message ?? string.Empty, string.Empty, probe);
            _ = Task.Run(async () =>
            {
                try
                {
                    await probe.InitializeAsync(new NetworkConfig(), cancellation.Token).ConfigureAwait(false);
                    await probe.ConnectAsync(address, string.IsNullOrWhiteSpace(localName) ? "Probe" : localName, cancellation.Token).ConfigureAwait(false);
                    await probe.BroadcastMessageAsync("lobby.query", new NetworkPayloadMessage()).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex)
                {
                    if (!cancellation.IsCancellationRequested)
                    {
                        EnqueueControl(InboundOrigin.Control, "mp.unreachable", ex.Message, string.Empty, probe);
                    }
                }
            });
        }

        /// <summary>Connects as a guest and requests a seat in a discovered room.</summary>
        public bool Join(Uri address, string localName, string sessionId, int factionIndex = -1)
        {
            if (_disposed || address == null || string.IsNullOrEmpty(sessionId))
            {
                RaiseStatus("mp.join_failed", string.Empty);
                return false;
            }

            if (OperatingSystem.IsBrowser())
            {
                RaiseStatus("mp.network_unavailable", string.Empty);
                return false;
            }

            CancelProbe();
            DisposeClient();
            _host = false;
            _joined = false;
            _connectionLost = false;
            _localPlayerId = string.Empty;
            _sessionId = sessionId;
            _lobby.ClearRoom();
            NetworkClientManager client = new NetworkClientManager();
            _client = client;
            RegisterHandlers(client, InboundOrigin.Client, client);
            client.Error += (sender, args) => EnqueueControl(InboundOrigin.Control, "mp.disconnected", args?.Exception?.Message ?? string.Empty, string.Empty, client);
            client.Disconnected += (sender, args) => EnqueueControl(InboundOrigin.Control, "mp.disconnected", string.Empty, string.Empty, client);
            _ = Task.Run(async () =>
            {
                try
                {
                    await client.InitializeAsync(new NetworkConfig()).ConfigureAwait(false);
                    await client.ConnectAsync(address, string.IsNullOrWhiteSpace(localName) ? "Player" : localName).ConfigureAwait(false);
                    string id = client.LocalPlayer?.PlayerId ?? string.Empty;
                    string payload = NetworkProtocol.EncodeJoinRequest(new LobbyJoinRequest
                    {
                        SessionId = sessionId,
                        PlayerName = string.IsNullOrWhiteSpace(localName) ? "Player" : localName,
                        FactionIndex = factionIndex
                    });
                    await client.BroadcastMessageAsync("lobby.join", new NetworkPayloadMessage(payload)).ConfigureAwait(false);
                    if (!string.IsNullOrEmpty(id))
                    {
                        _localPlayerId = id;
                    }
                }
                catch (Exception ex)
                {
                    if (!_disposed)
                    {
                        EnqueueControl(InboundOrigin.Control, "mp.join_failed", ex.Message, string.Empty, client);
                    }
                }
            });
            return true;
        }

        /// <summary>Sends a participant-local lobby action (faction/colour/team cycle or ready flag).</summary>
        public void SendLobbyAction(string kind, int delta, bool value)
        {
            if (_host || !_joined || _client == null || string.IsNullOrEmpty(_localPlayerId) || string.IsNullOrEmpty(kind))
            {
                return;
            }

            string payload = NetworkProtocol.EncodePlayerAction(new LobbyPlayerAction
            {
                PlayerId = _localPlayerId,
                Kind = kind,
                Delta = delta,
                Value = value
            });
            EnqueueClientSend(client => client.BroadcastMessageAsync("lobby.action", new NetworkPayloadMessage(payload)));
        }

        /// <summary>Sends a lobby chat line. Hosts append and relay immediately; guests wait for the host echo.</summary>
        public bool SendLobbyChat(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string clean = text.Trim();
            if (_host)
            {
                LobbyPlayer sender = FindLocalLobbyPlayer();
                string name = sender?.Name ?? _lobby.LocalName;
                _lobby.AppendChat(name, clean);
                LobbyChatMessage message = new LobbyChatMessage
                {
                    SenderId = _localPlayerId,
                    SenderName = name,
                    Text = clean,
                    IsSystem = false
                };
                BroadcastLobbyChatMessage(message);
                return true;
            }

            if (_joined && _client != null)
            {
                string payload = NetworkProtocol.EncodeLobbyChat(new LobbyChatMessage
                {
                    SenderId = _localPlayerId,
                    SenderName = _lobby.LocalName,
                    Text = clean
                });
                EnqueueClientSend(client => client.BroadcastMessageAsync("lobby.chat", new NetworkPayloadMessage(payload)));
                return true;
            }

            return false;
        }

        /// <summary>Broadcasts the authoritative room snapshot to all connected guests.</summary>
        public void BroadcastRoomState()
        {
            if (!_host || _server == null || string.IsNullOrEmpty(_sessionId))
            {
                return;
            }

            LobbyRoomState state = _lobby.CreateRoomState(_sessionId);
            state.Started = IsMatchActive;
            string payload = NetworkProtocol.EncodeRoomState(state);
            EnqueueServerSend(server => server.BroadcastToSessionAsync(_sessionId, "lobby.state", new NetworkPayloadMessage(payload)));
        }

        /// <summary>Builds and broadcasts the battle start snapshot. Returns the host's own match configuration.</summary>
        public NetworkMatchConfig BeginHostMatch(string difficulty)
        {
            if (!_host || _server == null || IsMatchActive || _lobby.Mode != LobbyMode.Room || _lobby.Players.Count == 0)
            {
                return null;
            }

            NetworkMatchConfig config = new NetworkMatchConfig
            {
                SessionId = _sessionId,
                GameName = _lobby.GameName,
                MapIndex = _lobby.SelectedMap,
                Difficulty = difficulty == "easy" || difficulty == "hard" ? difficulty : "normal"
            };
            for (int i = 0; i < _lobby.Players.Count; i++)
            {
                LobbyPlayer player = _lobby.Players[i];
                config.Players.Add(new NetworkMatchPlayer
                {
                    OwnerId = i,
                    PlayerId = player.IsAi ? string.Empty : player.Id,
                    Name = player.Name,
                    FactionIndex = player.FactionIndex,
                    FactionId = FrontEndCatalog.FactionIdForCampaign(player.FactionIndex),
                    ColourIndex = player.ColourIndex,
                    Team = player.Team,
                    IsHuman = player.IsHuman,
                    IsAi = player.IsAi,
                    IsHost = player.IsHost
                });
            }

            _matchConfig = config;
            _pendingMatch = null;
            _pendingMatchReady = false;
            _pendingCommands.Clear();
            _hostTurns.Clear();
            _pendingClientTicks.Clear();
            _leftPlayers.Clear();
            _hostTick = 0;
            _worldAttached = false;
            NetworkSession networkSession = _server.GetSession(_sessionId);
            if (networkSession != null)
            {
                networkSession.State = SessionState.InProgress;
            }

            string payload = NetworkProtocol.EncodeMatchConfig(config);
            EnqueueServerSend(server => server.BroadcastToSessionAsync(_sessionId, "game.match", new NetworkPayloadMessage(payload)));
            return config;
        }

        /// <summary>Takes the match configuration received by a guest, once.</summary>
        public bool TryTakePendingMatch(out NetworkMatchConfig config)
        {
            config = _pendingMatchReady ? _pendingMatch : null;
            _pendingMatchReady = false;
            _pendingMatch = null;
            return config != null;
        }

        // ------------------------------------------------------------------
        // Lockstep match runtime
        // ------------------------------------------------------------------

        /// <summary>Binds a freshly created deterministic world to the network lockstep loop.</summary>
        public void AttachMatchWorld(SimWorld world, int localOwnerId)
        {
            if (world == null || !IsMatchActive || _matchConfig == null)
            {
                return;
            }

            NetworkMatchPlayer local = _matchConfig.FindByOwnerId(localOwnerId);
            if (local == null || !local.IsHuman || !string.Equals(local.PlayerId, _localPlayerId, StringComparison.Ordinal))
            {
                return;
            }

            _worldAttached = true;
            _leftPlayers.Clear();
            _pendingCommands.Clear();
            _hostTurns.Clear();
            _pendingClientTicks.Clear();
            if (_host)
            {
                _hostTick = world.Tick;
            }
            else
            {
                _clientWorldTick = world.Tick;
                _lastTurnSentTick = -1;
                SendClientTurn(world.Tick);
            }
        }

        /// <summary>Queues a local simulation command for the next synchronized tick.</summary>
        public void QueueMatchCommand(SimCommand command)
        {
            if (command != null && IsMatchActive)
            {
                _pendingCommands.Add(command);
            }
        }

        /// <summary>Advances one tick on the host once every active human turn for that tick arrived.</summary>
        public bool TryAdvanceHost(SimWorld world)
        {
            if (!_host || !_worldAttached || world == null || world.Ended || !IsMatchActive || _matchConfig == null)
            {
                return false;
            }

            int tick = world.Tick;
            if (tick != _hostTick)
            {
                return false;
            }

            List<SimCommand> merged = new List<SimCommand>();
            bool hostHasTurn = false;
            for (int i = 0; i < _matchConfig.Players.Count; i++)
            {
                NetworkMatchPlayer player = _matchConfig.Players[i];
                if (!player.IsHuman || _leftPlayers.Contains(player.PlayerId))
                {
                    continue;
                }

                if (string.Equals(player.PlayerId, _localPlayerId, StringComparison.Ordinal))
                {
                    hostHasTurn = true;
                    for (int c = 0; c < _pendingCommands.Count; c++)
                    {
                        SimCommand command = _pendingCommands[c];
                        if (command != null)
                        {
                            command.PlayerId = player.OwnerId;
                            merged.Add(command);
                        }
                    }

                    continue;
                }

                if (!_hostTurns.TryGetValue(tick, out Dictionary<string, List<SimCommand>> turnByPlayer) ||
                    !turnByPlayer.TryGetValue(player.PlayerId, out List<SimCommand> commands))
                {
                    return false;
                }

                for (int c = 0; c < commands.Count; c++)
                {
                    SimCommand command = commands[c];
                    if (command != null)
                    {
                        command.PlayerId = player.OwnerId;
                        merged.Add(command);
                    }
                }
            }

            if (!hostHasTurn)
            {
                return false;
            }

            _pendingCommands.Clear();
            _hostTurns.Remove(tick);
            List<int> staleTicks = new List<int>();
            foreach (int storedTick in _hostTurns.Keys)
            {
                if (storedTick < tick)
                {
                    staleTicks.Add(storedTick);
                }
            }

            for (int i = 0; i < staleTicks.Count; i++)
            {
                _hostTurns.Remove(staleTicks[i]);
            }

            string payload = NetworkProtocol.EncodeTurn(tick, merged);
            EnqueueServerSend(server => server.BroadcastToSessionAsync(_sessionId, "game.tick", new NetworkPayloadMessage(payload)));
            ApplyCommands(world, merged, true);
            world.Step();
            _hostTick = world.Tick;
            return true;
        }

        /// <summary>Applies the next synchronized host tick on a guest world.</summary>
        public bool TryAdvanceClient(SimWorld world)
        {
            if (_host || !_worldAttached || world == null || world.Ended || !IsMatchActive || _matchConfig == null)
            {
                return false;
            }

            if (!_pendingClientTicks.TryGetValue(world.Tick, out NetworkGameTurn turn))
            {
                return false;
            }

            _pendingClientTicks.Remove(world.Tick);
            List<int> stale = new List<int>();
            foreach (int storedTick in _pendingClientTicks.Keys)
            {
                if (storedTick < world.Tick)
                {
                    stale.Add(storedTick);
                }
            }

            for (int i = 0; i < stale.Count; i++)
            {
                _pendingClientTicks.Remove(stale[i]);
            }

            ApplyCommands(world, turn.Commands, false);
            world.Step();
            _clientWorldTick = world.Tick;
            SendClientTurn(world.Tick);
            return true;
        }

        /// <summary>Sends an in-game chat line (local echo is handled by the caller).</summary>
        public void SendMatchChat(string text, bool alliesOnly)
        {
            if (string.IsNullOrWhiteSpace(text) || !IsMatchActive || _matchConfig == null)
            {
                return;
            }

            NetworkMatchPlayer local = _matchConfig.FindByPlayerId(_localPlayerId);
            if (local == null)
            {
                return;
            }

            string payload = NetworkProtocol.EncodeChat(new NetworkChatMessage
            {
                SenderId = _localPlayerId,
                SenderOwnerId = local.OwnerId,
                SenderName = local.Name,
                Text = text.Trim(),
                AlliesOnly = alliesOnly
            });
            if (_host)
            {
                EnqueueServerSend(server => server.BroadcastToSessionAsync(_sessionId, "game.chat", new NetworkPayloadMessage(payload)));
            }
            else if (_client != null)
            {
                EnqueueClientSend(client => client.BroadcastMessageAsync("game.chat", new NetworkPayloadMessage(payload)));
            }
        }

        // ------------------------------------------------------------------
        // Inbox pumping
        // ------------------------------------------------------------------

        /// <summary>Processes every queued network event on the caller (main) thread.</summary>
        public void Pump()
        {
            while (_inbound.TryDequeue(out InboundItem item))
            {
                if (item.Origin == InboundOrigin.Server)
                {
                    HandleServerMessage(item.Channel, item.SenderId, UnwrapPayload(item.Payload));
                }
                else if (item.Origin == InboundOrigin.Client)
                {
                    HandleClientMessage(item.Channel, item.SenderId, UnwrapPayload(item.Payload));
                }
                else if (item.Origin == InboundOrigin.Probe)
                {
                    HandleProbeMessage(item.Source, item.Channel, UnwrapPayload(item.Payload));
                }
                else if (item.Origin == InboundOrigin.PeerLeft)
                {
                    HandlePeerLeft(item.SenderId);
                }
                else
                {
                    HandleControl(item);
                }
            }
        }

        /// <summary>
        /// Unwraps the payload using the specified serialized message
        /// </summary>
        /// <param name="serializedMessage">The serialized message</param>
        /// <returns>The string</returns>
        private static string UnwrapPayload(string serializedMessage)
        {
            if (string.IsNullOrEmpty(serializedMessage))
            {
                return string.Empty;
            }

            try
            {
                NetworkPayloadMessage message = PayloadSerializer.Deserialize<NetworkPayloadMessage>(serializedMessage);
                return message?.Payload ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Handles the server message using the specified channel
        /// </summary>
        /// <param name="channel">The channel</param>
        /// <param name="senderId">The sender id</param>
        /// <param name="payload">The payload</param>
        private void HandleServerMessage(string channel, string senderId, string payload)
        {
            if (!_host || _disposed)
            {
                return;
            }

            switch (channel)
            {
                case "lobby.query":
                    HandleQuery(senderId);
                    break;
                case "lobby.join":
                    HandleJoinRequest(senderId, payload);
                    break;
                case "lobby.action":
                    HandlePlayerAction(senderId, payload);
                    break;
                case "lobby.chat":
                    HandleLobbyChatRequest(senderId, payload);
                    break;
                case "game.turn":
                    HandleGameTurn(senderId, payload);
                    break;
                case "game.chat":
                    HandleGameChatRequest(senderId, payload);
                    break;
            }
        }

        /// <summary>
        /// Handles the client message using the specified channel
        /// </summary>
        /// <param name="channel">The channel</param>
        /// <param name="senderId">The sender id</param>
        /// <param name="payload">The payload</param>
        private void HandleClientMessage(string channel, string senderId, string payload)
        {
            if (_host || _disposed)
            {
                return;
            }

            switch (channel)
            {
                case "lobby.state":
                    HandleRoomState(payload);
                    break;
                case "lobby.chat":
                    if (NetworkProtocol.TryDecodeLobbyChat(payload, out LobbyChatMessage chat))
                    {
                        if (chat.IsSystem)
                        {
                            _lobby.AppendSystemChat(chat.Text);
                        }
                        else
                        {
                            _lobby.AppendChat(chat.SenderName, chat.Text);
                        }
                    }

                    break;
                case "lobby.error":
                    if (NetworkProtocol.TryDecodeError(payload, out string code))
                    {
                        if (!_joined)
                        {
                            DisposeClient();
                                        }

                        RaiseStatus(code, string.Empty);
                    }

                    break;
                case "game.match":
                    if (NetworkProtocol.TryDecodeMatchConfig(payload, out NetworkMatchConfig config))
                    {
                        _matchConfig = config;
                        _pendingMatch = config;
                        _pendingMatchReady = true;
                        _pendingCommands.Clear();
                        _pendingClientTicks.Clear();
                        _leftPlayers.Clear();
                        _worldAttached = false;
                        _lastTurnSentTick = -1;
                    }

                    break;
                case "game.tick":
                    HandleGameTick(payload);
                    break;
                case "game.chat":
                    if (_matchConfig != null && NetworkProtocol.TryDecodeChat(payload, out NetworkChatMessage message))
                    {
                        NetworkMatchPlayer sender = _matchConfig.FindByPlayerId(message.SenderId);
                        if (sender != null)
                        {
                            message.SenderOwnerId = sender.OwnerId;
                            message.SenderName = sender.Name;
                            MatchChatReceived?.Invoke(message);
                        }
                    }

                    break;
            }
        }

        /// <summary>
        /// Handles the probe message using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <param name="channel">The channel</param>
        /// <param name="payload">The payload</param>
        private void HandleProbeMessage(object source, string channel, string payload)
        {
            if (_disposed || !ReferenceEquals(source, _probeClient))
            {
                return;
            }

            if (channel == "lobby.summary" && NetworkProtocol.TryDecodeSessionInfo(payload, out LobbySessionInfo info))
            {
                if (string.IsNullOrEmpty(info.Address) && _probeAddress != null)
                {
                    info.Address = NetworkProtocol.FormatAddress(_probeAddress);
                }

                _lobby.SetSessions(new[] { info });
                CancelProbe();
                RaiseStatus("mp.probe_done", string.Empty);
            }
            else if (channel == "lobby.error")
            {
                _lobby.ClearSessions();
                CancelProbe();
                RaiseStatus("mp.unreachable", string.Empty);
            }
        }

        /// <summary>
        /// Handles the control using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        private void HandleControl(InboundItem item)
        {
            if (_disposed)
            {
                return;
            }

            if (item.Origin == InboundOrigin.PeerLeft)
            {
                HandlePeerLeft(item.SenderId);
                return;
            }

            if (ReferenceEquals(item.Source, _probeClient))
            {
                _lobby.ClearSessions();
                CancelProbe();
                RaiseStatus(string.IsNullOrEmpty(item.Code) ? "mp.unreachable" : item.Code, string.Empty);
                return;
            }

            if (ReferenceEquals(item.Source, _client))
            {
                if (_joined || IsMatchActive)
                {
                    if (!_connectionLost)
                    {
                        _connectionLost = true;
                        RaiseStatus("mp.disconnected", string.Empty);
                    }
                }
                else
                {
                            DisposeClient();
                    RaiseStatus(string.IsNullOrEmpty(item.Code) ? "mp.join_failed" : item.Code, string.Empty);
                }

                return;
            }

            if (ReferenceEquals(item.Source, _server) && _host)
            {
                if (!_connectionLost)
                {
                    _connectionLost = true;
                    RaiseStatus("mp.disconnected", string.Empty);
                }
            }
        }

        /// <summary>
        /// Handles the query using the specified sender id
        /// </summary>
        /// <param name="senderId">The sender id</param>
        private void HandleQuery(string senderId)
        {
            if (_server == null)
            {
                return;
            }

            LobbyPlayer hostPlayer = null;
            int humans = 0;
            for (int i = 0; i < _lobby.Players.Count; i++)
            {
                if (_lobby.Players[i].IsHost)
                {
                    hostPlayer = _lobby.Players[i];
                }

                if (_lobby.Players[i].IsHuman)
                {
                    humans++;
                }
            }

            LobbySessionInfo info = new LobbySessionInfo
            {
                Id = _sessionId,
                Name = _lobby.GameName,
                MapIndex = _lobby.SelectedMap,
                Players = humans,
                MaxPlayers = _roomCapacity,
                Host = hostPlayer?.Name ?? _lobby.LocalName,
                Address = _hostUri != null ? NetworkProtocol.FormatAddress(_hostUri) : string.Empty,
                CanJoin = _lobby.Mode == LobbyMode.Room && !IsMatchActive && _lobby.Players.Count < _roomCapacity
            };
            string payload = NetworkProtocol.EncodeSessionInfo(info);
            EnqueueServerSend(server => server.SendMessageAsync(senderId, "lobby.summary", new NetworkPayloadMessage(payload)));
        }

        /// <summary>
        /// Handles the join request using the specified sender id
        /// </summary>
        /// <param name="senderId">The sender id</param>
        /// <param name="payload">The payload</param>
        private void HandleJoinRequest(string senderId, string payload)
        {
            if (_server == null || string.IsNullOrEmpty(senderId) || !NetworkProtocol.TryDecodeJoinRequest(payload, out LobbyJoinRequest request))
            {
                SendLobbyError(senderId, "mp.invalid_request");
                return;
            }

            if (IsMatchActive || _lobby.Mode != LobbyMode.Room)
            {
                SendLobbyError(senderId, "mp.room_started");
                return;
            }

            if (!string.Equals(request.SessionId, _sessionId, StringComparison.Ordinal))
            {
                SendLobbyError(senderId, "mp.room_closed");
                return;
            }

            if (_lobby.Players.Count >= _roomCapacity)
            {
                SendLobbyError(senderId, "mp.room_full");
                return;
            }

            if (_lobby.FindPlayerIndex(senderId) >= 0)
            {
                BroadcastRoomState();
                return;
            }

            string guestName = string.IsNullOrWhiteSpace(request.PlayerName) ? "Guest" : request.PlayerName.Trim();
            try
            {
                _server.JoinSessionAsync(_sessionId, senderId, guestName).GetAwaiter().GetResult();
            }
            catch (Exception)
            {
                SendLobbyError(senderId, "mp.room_full");
                return;
            }

            if (!_lobby.TryAddGuest(senderId, guestName, request.FactionIndex, _mapCapacity))
            {
                try
                {
                    _server.LeaveSessionAsync(_sessionId, senderId).GetAwaiter().GetResult();
                }
                catch (Exception)
                {
                }

                SendLobbyError(senderId, "mp.room_full");
                return;
            }

            LobbyPlayer guest = _lobby.Players[_lobby.FindPlayerIndex(senderId)];
            AppendAndBroadcastSystemChat(Loc.T("mp.system_joined", guest.Name));
            BroadcastRoomState();
        }

        /// <summary>
        /// Handles the player action using the specified sender id
        /// </summary>
        /// <param name="senderId">The sender id</param>
        /// <param name="payload">The payload</param>
        private void HandlePlayerAction(string senderId, string payload)
        {
            if (_server == null || string.IsNullOrEmpty(senderId) || !NetworkProtocol.TryDecodePlayerAction(payload, out LobbyPlayerAction action))
            {
                return;
            }

            if (!string.Equals(action.PlayerId, senderId, StringComparison.Ordinal))
            {
                return;
            }

            int index = _lobby.FindPlayerIndex(senderId);
            if (index < 0 || _lobby.Players[index].IsHost || _lobby.Players[index].IsAi)
            {
                return;
            }

            switch (action.Kind)
            {
                case "faction":
                    _lobby.CycleFaction(index, action.Delta);
                    break;
                case "colour":
                    _lobby.CycleColour(index, action.Delta);
                    break;
                case "team":
                    _lobby.CycleTeam(index, action.Delta);
                    break;
                case "ready":
                    _lobby.SetReady(index, action.Value);
                    break;
                default:
                    return;
            }

            BroadcastRoomState();
        }

        /// <summary>
        /// Handles the lobby chat request using the specified sender id
        /// </summary>
        /// <param name="senderId">The sender id</param>
        /// <param name="payload">The payload</param>
        private void HandleLobbyChatRequest(string senderId, string payload)
        {
            if (_server == null || !NetworkProtocol.TryDecodeLobbyChat(payload, out LobbyChatMessage incoming))
            {
                return;
            }

            int index = _lobby.FindPlayerIndex(senderId);
            if (index < 0 || _lobby.Players[index].IsAi || _lobby.Players[index].IsHost)
            {
                return;
            }

            string text = incoming.Text == null ? string.Empty : incoming.Text.Trim();
            if (text.Length == 0)
            {
                return;
            }

            LobbyPlayer sender = _lobby.Players[index];
            _lobby.AppendChat(sender.Name, text);
            BroadcastLobbyChatMessage(new LobbyChatMessage
            {
                SenderId = senderId,
                SenderName = sender.Name,
                Text = text,
                IsSystem = false
            });
        }

        /// <summary>
        /// Handles the game turn using the specified sender id
        /// </summary>
        /// <param name="senderId">The sender id</param>
        /// <param name="payload">The payload</param>
        private void HandleGameTurn(string senderId, string payload)
        {
            if (!IsMatchActive || _matchConfig == null || !NetworkProtocol.TryDecodeTurn(payload, out NetworkGameTurn turn))
            {
                return;
            }

            NetworkMatchPlayer sender = _matchConfig.FindByPlayerId(senderId);
            if (sender == null || !sender.IsHuman || string.Equals(senderId, _localPlayerId, StringComparison.Ordinal))
            {
                return;
            }

            if (turn.Tick < _hostTick)
            {
                return;
            }

            if (!_hostTurns.TryGetValue(turn.Tick, out Dictionary<string, List<SimCommand>> byPlayer))
            {
                byPlayer = new Dictionary<string, List<SimCommand>>(StringComparer.Ordinal);
                _hostTurns[turn.Tick] = byPlayer;
            }

            if (byPlayer.ContainsKey(senderId))
            {
                return;
            }

            List<SimCommand> sanitized = new List<SimCommand>();
            for (int i = 0; i < turn.Commands.Count && sanitized.Count < 256; i++)
            {
                SimCommand command = turn.Commands[i];
                if (command != null)
                {
                    command.PlayerId = sender.OwnerId;
                    sanitized.Add(command);
                }
            }

            byPlayer[senderId] = sanitized;
        }

        /// <summary>
        /// Handles the game tick using the specified payload
        /// </summary>
        /// <param name="payload">The payload</param>
        private void HandleGameTick(string payload)
        {
            if (!IsMatchActive || _matchConfig == null || !NetworkProtocol.TryDecodeTurn(payload, out NetworkGameTurn turn))
            {
                return;
            }

            if (turn.Tick < _clientWorldTick || _pendingClientTicks.ContainsKey(turn.Tick))
            {
                return;
            }

            if (_pendingClientTicks.Count >= 64)
            {
                return;
            }

            _pendingClientTicks[turn.Tick] = turn;
        }

        /// <summary>
        /// Handles the game chat request using the specified sender id
        /// </summary>
        /// <param name="senderId">The sender id</param>
        /// <param name="payload">The payload</param>
        private void HandleGameChatRequest(string senderId, string payload)
        {
            if (!IsMatchActive || _matchConfig == null || !NetworkProtocol.TryDecodeChat(payload, out NetworkChatMessage message))
            {
                return;
            }

            NetworkMatchPlayer sender = _matchConfig.FindByPlayerId(senderId);
            if (sender == null || !sender.IsHuman || string.Equals(senderId, _localPlayerId, StringComparison.Ordinal))
            {
                return;
            }

            message.SenderId = senderId;
            message.SenderOwnerId = sender.OwnerId;
            message.SenderName = sender.Name;
            message.Text = message.Text.Trim();
            if (message.Text.Length == 0)
            {
                return;
            }

            MatchChatReceived?.Invoke(message);
            string encoded = NetworkProtocol.EncodeChat(message);
            EnqueueServerSend(server => server.BroadcastToSessionAsync(_sessionId, "game.chat", new NetworkPayloadMessage(encoded), true, senderId));
        }

        /// <summary>
        /// Handles the room state using the specified payload
        /// </summary>
        /// <param name="payload">The payload</param>
        private void HandleRoomState(string payload)
        {
            if (!NetworkProtocol.TryDecodeRoomState(payload, out LobbyRoomState state))
            {
                return;
            }

            if (string.IsNullOrEmpty(_localPlayerId) && _client != null && _client.LocalPlayer != null)
            {
                _localPlayerId = _client.LocalPlayer.PlayerId;
            }

            _lobby.ApplyRoomState(state, _localPlayerId);
            _sessionId = state.SessionId;
            bool wasJoined = _joined;
            _joined = true;
            if (!wasJoined)
            {
                RaiseStatus("mp.joined", state.GameName);
            }
        }

        /// <summary>
        /// Handles the peer left using the specified player id
        /// </summary>
        /// <param name="playerId">The player id</param>
        private void HandlePeerLeft(string playerId)
        {
            if (!_host || _server == null || string.IsNullOrEmpty(playerId) || string.Equals(playerId, _localPlayerId, StringComparison.Ordinal))
            {
                return;
            }

            int index = _lobby.FindPlayerIndex(playerId);
            string displayName = string.Empty;
            if (index >= 0)
            {
                LobbyPlayer player = _lobby.Players[index];
                if (player.IsHost)
                {
                    return;
                }

                displayName = player.Name;
                _lobby.Players.RemoveAt(index);
            }

            if (IsMatchActive)
            {
                _leftPlayers.Add(playerId);
            }

            if (!string.IsNullOrEmpty(displayName))
            {
                AppendAndBroadcastSystemChat(Loc.T("mp.system_left", displayName));
                BroadcastRoomState();
            }
        }

        /// <summary>
        /// Sends the lobby error using the specified target player id
        /// </summary>
        /// <param name="targetPlayerId">The target player id</param>
        /// <param name="code">The code</param>
        private void SendLobbyError(string targetPlayerId, string code)
        {
            if (_server == null || string.IsNullOrEmpty(targetPlayerId))
            {
                return;
            }

            string payload = NetworkProtocol.EncodeError(code);
            EnqueueServerSend(server => server.SendMessageAsync(targetPlayerId, "lobby.error", new NetworkPayloadMessage(payload)));
        }

        /// <summary>
        /// Appends the and broadcast system chat using the specified body
        /// </summary>
        /// <param name="body">The body</param>
        private void AppendAndBroadcastSystemChat(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return;
            }

            _lobby.AppendSystemChat(body);
            BroadcastLobbyChatMessage(new LobbyChatMessage
            {
                Text = body.Trim(),
                IsSystem = true
            });
        }

        /// <summary>
        /// Broadcasts the lobby chat message using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        private void BroadcastLobbyChatMessage(LobbyChatMessage message)
        {
            if (!_host || _server == null)
            {
                return;
            }

            string payload = NetworkProtocol.EncodeLobbyChat(message);
            EnqueueServerSend(server => server.BroadcastToSessionAsync(_sessionId, "lobby.chat", new NetworkPayloadMessage(payload)));
        }

        /// <summary>
        /// Sends the client turn using the specified tick
        /// </summary>
        /// <param name="tick">The tick</param>
        private void SendClientTurn(int tick)
        {
            if (_client == null || !IsMatchActive || tick == _lastTurnSentTick)
            {
                return;
            }

            _lastTurnSentTick = tick;
            List<SimCommand> commands = new List<SimCommand>(_pendingCommands);
            _pendingCommands.Clear();
            string payload = NetworkProtocol.EncodeTurn(tick, commands);
            EnqueueClientSend(client => client.BroadcastMessageAsync("game.turn", new NetworkPayloadMessage(payload)));
        }

        /// <summary>
        /// Applies the commands using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="commands">The commands</param>
        /// <param name="hostAuthoritative">The host authoritative</param>
        private static void ApplyCommands(SimWorld world, List<SimCommand> commands, bool hostAuthoritative)
        {
            if (commands == null)
            {
                return;
            }

            for (int i = 0; i < commands.Count; i++)
            {
                SimCommand command = commands[i];
                if (command == null)
                {
                    continue;
                }

                if (!hostAuthoritative && (command.PlayerId < 0 || command.PlayerId >= world.Players.Count || world.Players[command.PlayerId] == null))
                {
                    continue;
                }

                world.Enqueue(command);
            }
        }

        /// <summary>
        /// Finds the local lobby player
        /// </summary>
        /// <returns>The lobby player</returns>
        private LobbyPlayer FindLocalLobbyPlayer()
        {
            int index = _lobby.LocalPlayerIndex;
            return index >= 0 && index < _lobby.Players.Count ? _lobby.Players[index] : null;
        }

        // ------------------------------------------------------------------
        // Network plumbing and disposal
        // ------------------------------------------------------------------

        /// <summary>
        /// Registers the client or server handlers using the specified manager
        /// </summary>
        /// <param name="manager">The manager</param>
        /// <param name="channels">The channels</param>
        /// <param name="origin">The origin</param>
        /// <param name="source">The source</param>
        /// <param name="inbox">The inbox</param>
        private static void RegisterClientOrServerHandlers(INetworkManager manager, string[] channels, InboundOrigin origin, object source, ConcurrentQueue<InboundItem> inbox)
        {
            for (int i = 0; i < channels.Length; i++)
            {
                string channel = channels[i];
                manager.RegisterMessageHandler(channel, (senderId, payload) =>
                {
                    inbox.Enqueue(new InboundItem
                    {
                        Origin = origin,
                        Source = source,
                        Channel = channel,
                        SenderId = senderId ?? string.Empty,
                        Payload = payload ?? string.Empty
                    });
                    return Task.CompletedTask;
                });
            }
        }

        /// <summary>
        /// Registers the client or server handlers using the specified manager
        /// </summary>
        /// <param name="manager">The manager</param>
        /// <param name="origin">The origin</param>
        private void RegisterClientOrServerHandlers(INetworkManager manager, InboundOrigin origin)
        {
            RegisterHandlers(manager, origin, manager);
        }

        /// <summary>
        /// Registers the handlers using the specified manager
        /// </summary>
        /// <param name="manager">The manager</param>
        /// <param name="origin">The origin</param>
        /// <param name="source">The source</param>
        private void RegisterHandlers(INetworkManager manager, InboundOrigin origin, object source)
        {
            if (origin == InboundOrigin.Server)
            {
                RegisterClientOrServerHandlers(manager, new[]
                {
                    "lobby.query", "lobby.join", "lobby.action", "lobby.chat", "game.turn", "game.chat"
                }, origin, source, _inbound);
            }
            else
            {
                RegisterClientOrServerHandlers(manager, new[]
                {
                    "lobby.summary", "lobby.state", "lobby.error", "lobby.chat", "game.match", "game.tick", "game.chat"
                }, origin, source, _inbound);
            }
        }

        /// <summary>
        /// Enqueues the server send using the specified send
        /// </summary>
        /// <param name="send">The send</param>
        private void EnqueueServerSend(Func<NetworkServerManager, Task> send)
        {
            NetworkServerManager server = _server;
            if (_disposed || server == null || send == null)
            {
                return;
            }

            EnqueueOutbound(ct => send(server));
        }

        /// <summary>
        /// Enqueues the client send using the specified send
        /// </summary>
        /// <param name="send">The send</param>
        private void EnqueueClientSend(Func<NetworkClientManager, Task> send)
        {
            NetworkClientManager client = _client;
            if (_disposed || client == null || send == null)
            {
                return;
            }

            EnqueueOutbound(ct => send(client));
        }

        /// <summary>
        /// Enqueues the outbound using the specified send
        /// </summary>
        /// <param name="send">The send</param>
        private void EnqueueOutbound(Func<CancellationToken, Task> send)
        {
            if (_disposed)
            {
                return;
            }

            _outbound.Enqueue(new OutboundItem { Send = send });
            try
            {
                _outboundSignal.Release();
            }
            catch (ObjectDisposedException)
            {
            }
        }

        /// <summary>
        /// Processes the outbound
        /// </summary>
        private async Task ProcessOutboundAsync()
        {
            try
            {
                while (!_lifetime.IsCancellationRequested)
                {
                    await _outboundSignal.WaitAsync(_lifetime.Token).ConfigureAwait(false);
                    while (!_lifetime.IsCancellationRequested && _outbound.TryDequeue(out OutboundItem item))
                    {
                        Interlocked.Increment(ref _outboundActive);
                        try
                        {
                            await item.Send(_lifetime.Token).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException)
                        {
                        }
                        catch (Exception ex)
                        {
                            if (!_disposed)
                            {
                                EnqueueControl(InboundOrigin.Control, "mp.disconnected", ex.Message, string.Empty, null);
                            }
                        }
                        finally
                        {
                            Interlocked.Decrement(ref _outboundActive);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Enqueues the control using the specified origin
        /// </summary>
        /// <param name="origin">The origin</param>
        /// <param name="senderOrCode">The sender or code</param>
        /// <param name="arg">The arg</param>
        /// <param name="payload">The payload</param>
        /// <param name="source">The source</param>
        private void EnqueueControl(InboundOrigin origin, string senderOrCode, string arg, string payload, object source)
        {
            if (_disposed)
            {
                return;
            }

            _inbound.Enqueue(new InboundItem
            {
                Origin = origin,
                Source = source,
                SenderId = senderOrCode ?? string.Empty,
                Code = senderOrCode ?? string.Empty,
                Arg = arg ?? string.Empty,
                Payload = payload ?? string.Empty
            });
        }

        /// <summary>
        /// Raises the status using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="arg">The arg</param>
        private void RaiseStatus(string key, string arg)
        {
            StatusChanged?.Invoke(key, arg ?? string.Empty);
        }

        /// <summary>
        /// Cancels the probe
        /// </summary>
        private void CancelProbe()
        {
            NetworkClientManager probe = _probeClient;
            CancellationTokenSource cancellation = _probeCancellation;
            _probeClient = null;
            _probeCancellation = null;
            _probeAddress = null;
            if (cancellation != null)
            {
                try
                {
                    cancellation.Cancel();
                }
                catch (ObjectDisposedException)
                {
                }
            }

            if (probe != null)
            {
                _ = Task.Run(() =>
                {
                    try
                    {
                        probe.Dispose();
                    }
                    catch (Exception)
                    {
                    }
                    finally
                    {
                        cancellation?.Dispose();
                    }
                });
            }
            else
            {
                cancellation?.Dispose();
            }
        }

        /// <summary>
        /// Disposes the client
        /// </summary>
        private void DisposeClient()
        {
            NetworkClientManager client = _client;
            _client = null;
            if (client != null)
            {
                try
                {
                    client.Dispose();
                }
                catch (Exception)
                {
                }
            }
        }

        /// <summary>Stops networking and releases every manager owned by the session.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            try
            {
                _lifetime.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }

            try
            {
                _outboundSignal.Release();
            }
            catch (Exception)
            {
            }

            CancelProbe();
            DisposeClient();
            NetworkServerManager server = _server;
            _server = null;
            if (server != null)
            {
                try
                {
                    server.Dispose();
                }
                catch (Exception)
                {
                }
            }

            try
            {
                _outboundTask.Wait(TimeSpan.FromSeconds(1));
            }
            catch (Exception)
            {
            }
        }
    }
}
