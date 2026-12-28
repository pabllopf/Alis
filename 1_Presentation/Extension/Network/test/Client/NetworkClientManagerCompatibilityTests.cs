// --------------------------------------------------------------------------
//  File:NetworkClientManagerCompatibilityTests.cs
//  Alis Extension Network - client framing, escaping and concurrent send tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Alis.Extension.Network.Client;
using Alis.Extension.Network.Core;
using Moq;
using Xunit;

namespace Alis.Extension.Network.Test.Client
{
    /// <summary>Covers client receive fragmentation, JSON escaping and serialized sends.</summary>
    public class NetworkClientManagerCompatibilityTests
    {
        /// <summary>
        /// Sets the field using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        /// <summary>
        /// Creates the socket mock using the specified setup receive
        /// </summary>
        /// <param name="setupReceive">The setup receive</param>
        /// <returns>The socket</returns>
        private static Mock<WebSocket> CreateSocketMock(out Action<string> setupReceive)
        {
            Mock<WebSocket> socket = new Mock<WebSocket>();
            socket.Setup(s => s.State).Returns(System.Net.WebSockets.WebSocketState.Open);
            setupReceive = null;
            return socket;
        }

        /// <summary>Join handshake escaping handles null, control characters and quotes.</summary>
        [Fact]
        public void EscapeJson_ShouldEscapeSpecialCharacters()
        {
            MethodInfo method = typeof(NetworkClientManager).GetMethod("EscapeJson", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(method);
            Assert.Equal(string.Empty, method.Invoke(null, new object[] { null }));
            Assert.Equal(string.Empty, method.Invoke(null, new object[] { "" }));
            Assert.Equal("plain", method.Invoke(null, new object[] { "plain" }));
            Assert.Equal("a\\\"b\\\\c\\r\\n", method.Invoke(null, new object[] { "a\"b\\c\r\n" }));
        }

        /// <summary>A fragmented WebSocket text message is assembled before deserialization.</summary>
        [Fact]
        public async Task ReceiveMessages_ShouldAssembleFragmentedEnvelope()
        {
            NetworkSerializer serializer = new NetworkSerializer();
            string json = serializer.SerializeEnvelope(new NetworkMessageEnvelope
            {
                MessageId = "m1", MessageType = "chat", SenderId = "p1", Channel = "fragment", Payload = "complete"
            });
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            int split = bytes.Length / 2;
            Mock<WebSocket> socket = CreateSocketMock(out _);
            int call = 0;
            socket.Setup(s => s.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>()))
                .Returns((ArraySegment<byte> segment, CancellationToken token) =>
                {
                    call++;
                    if (call == 1)
                    {
                        Array.Copy(bytes, 0, segment.Array, segment.Offset, split);
                        return Task.FromResult(new System.Net.WebSockets.WebSocketReceiveResult(split, System.Net.WebSockets.WebSocketMessageType.Text, false));
                    }

                    if (call == 2)
                    {
                        int length = bytes.Length - split;
                        Array.Copy(bytes, split, segment.Array, segment.Offset, length);
                        return Task.FromResult(new System.Net.WebSockets.WebSocketReceiveResult(length, System.Net.WebSockets.WebSocketMessageType.Text, true));
                    }

                    return Task.FromResult(new System.Net.WebSockets.WebSocketReceiveResult(0, System.Net.WebSockets.WebSocketMessageType.Close, true));
                });
            socket.Setup(s => s.CloseAsync(It.IsAny<System.Net.WebSockets.WebSocketCloseStatus>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            using NetworkClientManager manager = new NetworkClientManager();
            await manager.InitializeAsync(new NetworkConfig());
            SetField(manager, "_serverSocket", socket.Object);
            SetField(manager, "_localPlayer", new NetworkPlayer { PlayerId = "local", PlayerName = "Local" });
            string received = null;
            bool eventFired = false;
            manager.RegisterMessageHandler("fragment", (sender, payload) =>
            {
                received = sender + ":" + payload;
                return Task.CompletedTask;
            });
            manager.ServerMessageReceived += (sender, args) => eventFired = true;

            MethodInfo method = typeof(NetworkClientManager).GetMethod("ReceiveMessagesAsync", BindingFlags.Instance | BindingFlags.NonPublic);
            Task receiveTask = (Task) method.Invoke(manager, new object[] { CancellationToken.None });
            await receiveTask.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal("p1:complete", received);
            Assert.True(eventFired);
        }

        /// <summary>A close frame arriving between fragments ends the receive loop safely.</summary>
        [Fact]
        public async Task ReceiveMessages_ShouldStopWhenCloseArrivesDuringFragmentation()
        {
            Mock<WebSocket> socket = CreateSocketMock(out _);
            int call = 0;
            socket.Setup(s => s.ReceiveAsync(It.IsAny<ArraySegment<byte>>(), It.IsAny<CancellationToken>()))
                .Returns((ArraySegment<byte> segment, CancellationToken token) =>
                {
                    call++;
                    if (call == 1)
                    {
                        segment.Array[segment.Offset] = (byte) '{';
                        return Task.FromResult(new System.Net.WebSockets.WebSocketReceiveResult(1, System.Net.WebSockets.WebSocketMessageType.Text, false));
                    }

                    return Task.FromResult(new System.Net.WebSockets.WebSocketReceiveResult(0, System.Net.WebSockets.WebSocketMessageType.Close, true));
                });
            socket.Setup(s => s.CloseAsync(It.IsAny<System.Net.WebSockets.WebSocketCloseStatus>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            using NetworkClientManager manager = new NetworkClientManager();
            await manager.InitializeAsync(new NetworkConfig());
            SetField(manager, "_serverSocket", socket.Object);
            MethodInfo method = typeof(NetworkClientManager).GetMethod("ReceiveMessagesAsync", BindingFlags.Instance | BindingFlags.NonPublic);
            Task receiveTask = (Task) method.Invoke(manager, new object[] { CancellationToken.None });
            await receiveTask.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(2, call);
        }

        /// <summary>Send revalidates the socket after taking the send lock.</summary>
        [Fact]
        public async Task SendMessageAsync_WhenConnectionChangesBeforeLock_ShouldThrow()
        {
            using NetworkClientManager manager = new NetworkClientManager();
            await manager.InitializeAsync(new NetworkConfig());
            Mock<WebSocket> socket = new Mock<WebSocket>();
            WebSocketState state = WebSocketState.Open;
            socket.Setup(s => s.State).Returns(() => state);
            SetField(manager, "_serverSocket", socket.Object);
            System.Threading.SemaphoreSlim sendLock = (System.Threading.SemaphoreSlim) typeof(NetworkClientManager)
                .GetField("_sendLock", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager);
            await sendLock.WaitAsync();
            try
            {
                Task send = manager.SendMessageAsync("target", "channel", new NetworkPayloadMessage("x"));
                state = WebSocketState.Closed;
                sendLock.Release();
                await Assert.ThrowsAsync<InvalidOperationException>(() => send);
            }
            finally
            {
                if (sendLock.CurrentCount == 0)
                {
                    sendLock.Release();
                }
            }

            await sendLock.WaitAsync();
            try
            {
                Task send = manager.SendMessageAsync("target", "channel", new NetworkPayloadMessage("x"));
                SetField(manager, "_serverSocket", null);
                sendLock.Release();
                await Assert.ThrowsAsync<InvalidOperationException>(() => send);
            }
            finally
            {
                if (sendLock.CurrentCount == 0)
                {
                    sendLock.Release();
                }
            }
        }

        /// <summary>Concurrent sends are serialized on the shared socket lock.</summary>
        [Fact]
        public async Task SendMessageAsync_ConcurrentCalls_ShouldSerializeSockets()
        {
            Mock<WebSocket> socket = new Mock<WebSocket>();
            socket.Setup(s => s.State).Returns(System.Net.WebSockets.WebSocketState.Open);
            socket.Setup(s => s.SendAsync(It.IsAny<ArraySegment<byte>>(), WebSocketMessageType.Text, true, It.IsAny<CancellationToken>()))
                .Returns(() => TestTiming.WaitAsync(5));
            using NetworkClientManager manager = new NetworkClientManager();
            await manager.InitializeAsync(new NetworkConfig());
            SetField(manager, "_serverSocket", socket.Object);
            SetField(manager, "_localPlayer", new NetworkPlayer { PlayerId = "p1", PlayerName = "Local" });
            Task first = manager.SendMessageAsync("target", "a", new NetworkPayloadMessage("1"));
            Task second = manager.BroadcastMessageAsync("b", new NetworkPayloadMessage("2"));
            await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5));
            socket.Verify(s => s.SendAsync(It.IsAny<ArraySegment<byte>>(), System.Net.WebSockets.WebSocketMessageType.Text, true, It.IsAny<CancellationToken>()), Times.Exactly(2));
        }
    }
}
