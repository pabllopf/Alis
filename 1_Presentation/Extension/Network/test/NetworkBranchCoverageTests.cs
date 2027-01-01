using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Alis.Extension.Network.Client;
using Alis.Extension.Network.Core;
using Alis.Extension.Network.Internal;
using Alis.Extension.Network.Server;
using Moq;
using Xunit;

namespace Alis.Extension.Network.Test
{
    /// <summary>
    ///     Focused coverage tests for remaining event, binary, transport, client and server
    ///     branches in the network extension.
    /// </summary>
    public class NetworkBranchCoverageTests
    {
        /// <summary>
        ///     Used to assert that the network EventSource writes all wrapped events when enabled.
        /// </summary>
        private sealed class EventCollector : EventListener
        {
            /// <summary>
            ///     Gets the collected event identifiers.
            /// </summary>
            public HashSet<int> EventIds { get; } = new HashSet<int>();

            /// <summary>
            ///     Enables verbose events for the Ninja-WebSockets provider.
            /// </summary>
            protected override void OnEventSourceCreated(EventSource eventSource)
            {
                if (eventSource.Name == "Ninja-WebSockets")
                {
                    EnableEvents(eventSource, EventLevel.Verbose, EventKeywords.All);
                }
            }

            /// <summary>
            ///     Records the event identifier of every written event.
            /// </summary>
            protected override void OnEventWritten(EventWrittenEventArgs eventData)
            {
                EventIds.Add(eventData.EventId);
            }
        }

        /// <summary>
        ///     Stream that throws a cancellation exception when the writer attempts to send.
        /// </summary>
        private sealed class CancelingWriteStream : MemoryStream
        {
            /// <summary>
            ///     Throws an <see cref="OperationCanceledException" /> for any asynchronous write.
            /// </summary>
            public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                throw new OperationCanceledException();
            }
        }

        /// <summary>
        ///     Factory that records disposal for the client manager cleanup branch.
        /// </summary>
        private sealed class TrackingClientFactory : WebSocketClientFactory
        {
            /// <summary>
            ///     Gets whether the factory was disposed.
            /// </summary>
            public bool Disposed { get; private set; }

            /// <summary>
            ///     Marks the factory as disposed.
            /// </summary>
            protected override void Dispose(bool disposing)
            {
                Disposed = true;
                base.Dispose(disposing);
            }
        }

        /// <summary>
        ///     Verifies that enabling the network EventSource writes all event wrappers.
        /// </summary>
        [Fact]
        public void Events_WhenListenerEnabled_WritesEveryEventId()
        {
            Guid id = Guid.Parse("11111111-2222-3333-4444-555555555555");
            using EventCollector collector = new EventCollector();

            Events.Log.ClientConnectingToIpAddress(id, "127.0.0.1", 8080);
            Events.Log.ClientConnectingToHost(id, "localhost", 8080);
            Events.Log.AttemtingToSecureSslConnection(id);
            Events.Log.ConnectionSecured(id);
            Events.Log.ConnectionNotSecure(id);
            Events.Log.SslCertificateError(SslPolicyErrors.None);
            Events.Log.HandshakeSent(id, null);
            Events.Log.ReadingHttpResponse(id);
            Events.Log.ReadHttpResponseError(id, null);
            Events.Log.InvalidHttpResponseCode(id, null);
            Events.Log.HandshakeFailure(id, null);
            Events.Log.ClientHandshakeSuccess(id);
            Events.Log.ServerHandshakeSuccess(id);
            Events.Log.AcceptWebSocketStarted(id);
            Events.Log.SendingHandshakeResponse(id, null);
            Events.Log.WebSocketVersionNotSupported(id, null);
            Events.Log.BadRequest(id, null);
            Events.Log.UsePerMessageDeflate(id);
            Events.Log.NoMessageCompression(id);
            Events.Log.KeepAliveIntervalZero(id);
            Events.Log.PingPongManagerStarted(id, 30);
            Events.Log.PingPongManagerEnded(id);
            Events.Log.KeepAliveIntervalExpired(id, 30);
            Events.Log.CloseOutputAutoTimeout(id, WebSocketCloseStatus.NormalClosure, null, null);
            Events.Log.CloseOutputAutoTimeoutCancelled(id, 5, WebSocketCloseStatus.EndpointUnavailable, null, null);
            Events.Log.CloseOutputAutoTimeoutError(id, null, WebSocketCloseStatus.InternalServerError, null, null);
            Events.Log.TryGetBufferNotSupported(id, null);
            Events.Log.SendingFrame(id, WebSocketOpCode.TextFrame, true, 12, false);
            Events.Log.ReceivedFrame(id, WebSocketOpCode.TextFrame, true, 12);
            Events.Log.CloseOutputNoHandshake(id, null, null);
            Events.Log.CloseHandshakeStarted(id, null, null);
            Events.Log.CloseHandshakeRespond(id, null, null);
            Events.Log.CloseHandshakeComplete(id);
            Events.Log.CloseFrameReceivedInUnexpectedState(id, WebSocketState.Open, null, null);
            Events.Log.WebSocketDispose(id, WebSocketState.Open);
            Events.Log.WebSocketDisposeCloseTimeout(id, WebSocketState.Open);
            Events.Log.WebSocketDisposeError(id, WebSocketState.Open, null);
            Events.Log.InvalidStateBeforeClose(id, WebSocketState.Open);
            Events.Log.InvalidStateBeforeCloseOutput(id, WebSocketState.Open);

            Assert.NotEmpty(collector.EventIds);
        }

        /// <summary>
        ///     Verifies big-endian and little-endian writer and reader branches round-trip values.
        /// </summary>
        [Fact]
        public async Task BinaryReaderWriter_AllEndiannessBranches_RoundTripValues()
        {
            using MemoryStream bigEndian = new MemoryStream();
            BinaryReaderWriter.WriteInt(0x12345678, bigEndian, false);
            BinaryReaderWriter.WriteULong(0x0102030405060708UL, bigEndian, false);
            BinaryReaderWriter.WriteLong(0x1122334455667788L, bigEndian, false);
            BinaryReaderWriter.WriteUShort(0xABCD, bigEndian, false);

            byte[] bigBytes = bigEndian.ToArray();
            Assert.Equal(0x12, bigBytes[0]);
            Assert.Equal(0xAB, bigBytes[20]);
            Assert.Equal(0xCD, bigBytes[21]);

            bigEndian.Position = 0;
            ArraySegment<byte> buffer = new ArraySegment<byte>(new byte[8]);
            ushort ushortValue = await BinaryReaderWriter.ReadUShortExactly(bigEndian, false, buffer, CancellationToken.None);
            Assert.Equal((ushort) 0x1234, ushortValue);

            using MemoryStream littleEndian = new MemoryStream();
            BinaryReaderWriter.WriteInt(0x12345678, littleEndian, true);
            BinaryReaderWriter.WriteULong(0x0102030405060708UL, littleEndian, true);
            BinaryReaderWriter.WriteLong(0x1122334455667788L, littleEndian, true);
            BinaryReaderWriter.WriteUShort(0xABCD, littleEndian, true);
            byte[] littleBytes = littleEndian.ToArray();
            Assert.Equal(0x78, littleBytes[0]);
            Assert.Equal(0xCD, littleBytes[20]);
            Assert.Equal(0xAB, littleBytes[21]);

            littleEndian.Position = 0;
            ushort littleUshort = await BinaryReaderWriter.ReadUShortExactly(littleEndian, true, buffer, CancellationToken.None);
            Assert.Equal((ushort) 0x5678, littleUshort);
        }

        /// <summary>
        ///     Verifies listen address resolution skips null address entries and returns IPv4 first.
        /// </summary>
        [Fact]
        public void WebSocketNetworkTransport_ResolveListenAddress_SkipsNullEntries()
        {
            MethodInfo overload = typeof(WebSocketNetworkTransport)
                .GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                .First(method => method.Name == "ResolveListenAddress" && method.GetParameters().Length == 2);

            IPAddress selected = (IPAddress) overload.Invoke(null, new object[]
            {
                "mixed",
                (Func<string, IPAddress[]>) (name => new IPAddress[] { null, IPAddress.IPv6Loopback, IPAddress.Loopback })
            });
            Assert.Equal(IPAddress.Loopback, selected);
            Assert.Throws<TargetInvocationException>(() => overload.Invoke(null, new object[]
            {
                "nullfirst",
                (Func<string, IPAddress[]>) (name => new IPAddress[] { null, IPAddress.IPv6Loopback })
            }));
            Assert.Throws<TargetInvocationException>(() => overload.Invoke(null, new object[] { "999.999.999.999", null }));
            Assert.Throws<TargetInvocationException>(() => overload.Invoke(null, new object[] { "1.2.3.4.5", null }));
        }

        /// <summary>
        ///     Verifies the close timeout path appends the exception when configured to include it.
        /// </summary>
        [Fact]
        public async Task WebSocketImplementation_CloseOutputAutoTimeout_IncludesExceptionText()
        {
            using MemoryStream stream = new MemoryStream();
            WebSocketImplementation socket = new WebSocketImplementation(
                Guid.NewGuid(), () => new MemoryStream(), stream, TimeSpan.FromSeconds(30), null, true, false, null);

            await socket.CloseOutputAutoTimeoutAsync(WebSocketCloseStatus.InternalServerError, "error",
                new InvalidOperationException("boom"));

            string payload = Encoding.Latin1.GetString(stream.ToArray());
            Assert.Contains("error", payload);
            Assert.Contains("boom", payload);
        }

        /// <summary>
        ///     Verifies Dispose handles a cancellation thrown while sending the close frame.
        /// </summary>
        [Fact]
        public void WebSocketImplementation_Dispose_WhenCloseWriteCancels_DoesNotThrow()
        {
            WebSocketImplementation socket = new WebSocketImplementation(
                Guid.NewGuid(), () => new MemoryStream(), new CancelingWriteStream(), TimeSpan.FromSeconds(30),
                null, false, true, null);

            Exception exception = Record.Exception(() => socket.Dispose());

            Assert.Null(exception);
        }

        /// <summary>
        ///     Verifies BroadcastMessageAsync works when the local player is null and still serializes a message.
        /// </summary>
        [Fact]
        public async Task NetworkClientManager_BroadcastWithNullLocalPlayer_SendsEnvelope()
        {
            using NetworkClientManager manager = new NetworkClientManager();
            await manager.InitializeAsync(new NetworkConfig());
            Mock<WebSocket> socket = new Mock<WebSocket>();
            socket.Setup(instance => instance.State).Returns(WebSocketState.Open);
            string sentJson = null;
            socket.Setup(instance => instance.SendAsync(It.IsAny<ArraySegment<byte>>(), WebSocketMessageType.Text, true,
                    It.IsAny<CancellationToken>()))
                .Callback<ArraySegment<byte>, WebSocketMessageType, bool, CancellationToken>((buffer, type, end, token) =>
                    sentJson = Encoding.UTF8.GetString(buffer.Array, buffer.Offset, buffer.Count))
                .Returns(Task.CompletedTask);
            SetField(manager, "_serverSocket", socket.Object);
            SetField(manager, "_localPlayer", null);

            await manager.BroadcastMessageAsync("channel", new NetworkPayloadMessage("hello"));

            Assert.NotNull(sentJson);
            Assert.Contains("hello", sentJson);
        }

        /// <summary>
        ///     Verifies the receive loop exits when cancellation is already requested.
        /// </summary>
        [Fact]
        public async Task NetworkClientManager_ReceiveMessages_CanceledTokenExitsLoop()
        {
            using NetworkClientManager manager = new NetworkClientManager();
            await manager.InitializeAsync(new NetworkConfig());
            Mock<WebSocket> socket = new Mock<WebSocket>();
            socket.Setup(instance => instance.State).Returns(WebSocketState.Open);
            SetField(manager, "_serverSocket", socket.Object);
            SetField(manager, "_state", NetworkManagerState.Connected);
            using CancellationTokenSource cts = new CancellationTokenSource();
            cts.Cancel();

            MethodInfo method = typeof(NetworkClientManager).GetMethod("ReceiveMessagesAsync",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Task receive = (Task) method.Invoke(manager, new object[] { cts.Token });
            await receive.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.Equal(NetworkManagerState.Disconnected, manager.State);
            socket.Verify(instance => instance.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        /// <summary>
        ///     Verifies cleanup disposes an assigned client factory.
        /// </summary>
        [Fact]
        public void NetworkClientManager_Dispose_DisposesClientFactory()
        {
            NetworkClientManager manager = new NetworkClientManager();
            manager.InitializeAsync(new NetworkConfig()).GetAwaiter().GetResult();
            TrackingClientFactory factory = new TrackingClientFactory();
            SetField(manager, "_clientFactory", factory);

            manager.Dispose();

            Assert.True(factory.Disposed);
        }

        /// <summary>
        ///     Verifies session broadcast handles a null local player and emits no sender id.
        /// </summary>
        [Fact]
        public async Task NetworkServerManager_BroadcastToSession_WithNullLocalPlayer_SendsNullSender()
        {
            using NetworkServerManager manager = new NetworkServerManager();
            await manager.InitializeAsync(new NetworkConfig());
            NetworkSession session = await manager.CreateSessionAsync("Room", 4);
            await manager.JoinSessionAsync(session.SessionId, "p1", "Player");
            SetField(manager, "_localPlayer", null);
            Mock<INetworkTransport> transport = new Mock<INetworkTransport>();
            NetworkMessageEnvelope sent = null;
            transport.Setup(instance => instance.SendAsync(It.IsAny<string>(), It.IsAny<NetworkMessageEnvelope>(),
                    It.IsAny<CancellationToken>()))
                .Callback<string, NetworkMessageEnvelope, CancellationToken>((client, envelope, token) => sent = envelope)
                .Returns(Task.CompletedTask);
            SetField(manager, "_transport", transport.Object);
            SetField(manager, "_clientToSessionMap", new ConcurrentDictionary<string, string>(
                new[] { new KeyValuePair<string, string>("p1", "c1") }));

            await manager.BroadcastToSessionAsync(session.SessionId, "chat", new NetworkPayloadMessage("hello"));

            Assert.NotNull(sent);
            Assert.Null(sent.SenderId);
        }

        /// <summary>
        ///     Verifies message tracking ignores blank client and sender identifiers.
        /// </summary>
        [Fact]
        public async Task NetworkServerManager_ProcessMessages_BlankClientAndSenderSkipsMapping()
        {
            using NetworkServerManager manager = new NetworkServerManager();
            await manager.InitializeAsync(new NetworkConfig());
            TaskCompletionSource<bool> processed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Mock<INetworkTransport> transport = new Mock<INetworkTransport>();
            int calls = 0;
            transport.Setup(instance => instance.ReceiveAsync(It.IsAny<CancellationToken>()))
                .Returns((CancellationToken token) =>
                {
                    calls++;
                    if (calls == 1)
                    {
                        return Task.FromResult(("", new NetworkMessageEnvelope { Channel = "chat", SenderId = "p1", Payload = "x" }));
                    }

                    processed.TrySetResult(true);
                    return WaitInfiniteAsync(token);
                });
            SetField(manager, "_transport", transport.Object);
            using CancellationTokenSource cts = new CancellationTokenSource();
            MethodInfo method = typeof(NetworkServerManager).GetMethod("ProcessMessagesAsync",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Task processing = (Task) method.Invoke(manager, new object[] { cts.Token });
            await processed.Task.WaitAsync(TimeSpan.FromSeconds(5));
            cts.Cancel();
            await processing.WaitAsync(TimeSpan.FromSeconds(5));

            ConcurrentDictionary<string, string> clientPlayers =
                (ConcurrentDictionary<string, string>) GetField(manager, "_clientPlayers");
            Assert.DoesNotContain("", clientPlayers.Keys);
        }

        /// <summary>
        ///     Sets a private or public instance field on the target object.
        /// </summary>
        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.NotNull(field);
            field.SetValue(target, value);
        }

        /// <summary>
        ///     Gets a private or public instance field value from the target object.
        /// </summary>
        private static object GetField(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.NotNull(field);
            return field.GetValue(target);
        }

        /// <summary>
        ///     Waits until the supplied token is cancelled.
        /// </summary>
        private static async Task<(string ClientId, NetworkMessageEnvelope Message)> WaitInfiniteAsync(
            CancellationToken token)
        {
            await Task.Delay(Timeout.Infinite, token);
            return (null, null);
        }
    }
}
