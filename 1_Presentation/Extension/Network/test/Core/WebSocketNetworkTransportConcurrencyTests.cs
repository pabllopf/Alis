// --------------------------------------------------------------------------
//  File:WebSocketNetworkTransportConcurrencyTests.cs
//  Alis Extension Network - transport host resolution, send locking and accept errors
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Alis.Extension.Network.Core;
using Moq;
using Xunit;

namespace Alis.Extension.Network.Test.Core
{
    /// <summary>Covers internal transport revalidation branches and listen address resolution.</summary>
    public class WebSocketNetworkTransportConcurrencyTests
    {
        /// <summary>
        /// Sets the field using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(target, value);
        }

        /// <summary>
        /// Gets the field using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="name">The name</param>
        /// <returns>The object</returns>
        private static object GetField(object target, string name)
        {
            return target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(target);
        }

        /// <summary>Host names resolve to IPv4 listeners while malformed addresses throw FormatException.</summary>
        [Fact]
        public void ResolveListenAddress_ShouldHandleEmptyIpAndHostNames()
        {
            Assert.Equal(IPAddress.Loopback, Resolve(""));
            Assert.Equal(IPAddress.Loopback, Resolve(null));
            Assert.Equal(IPAddress.Parse("127.0.0.1"), Resolve("127.0.0.1"));
            IPAddress localhost = Resolve("localhost");
            Assert.NotNull(localhost);
            Assert.Throws<FormatException>(() => Resolve("999.999.999.999"));
            Assert.Throws<FormatException>(() => Resolve("invalid-host-name-that-cannot-parse.invalid"));
            MethodInfo overload = typeof(WebSocketNetworkTransport)
                .GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                .First(m => m.Name == "ResolveListenAddress" && m.GetParameters().Length == 2);
            Assert.Equal(IPAddress.IPv6Loopback, overload.Invoke(null, new object[] { "v6host", (Func<string, IPAddress[]>) (name => new[] { IPAddress.IPv6Loopback }) }));
            Assert.Equal(IPAddress.Loopback, overload.Invoke(null, new object[] { "v6first", (Func<string, IPAddress[]>) (name => new[] { IPAddress.IPv6Loopback, IPAddress.Loopback }) }));
            Assert.Throws<TargetInvocationException>(() => overload.Invoke(null, new object[] { "empty", (Func<string, IPAddress[]>) (name => new IPAddress[0]) }));
            Assert.Throws<TargetInvocationException>(() => overload.Invoke(null, new object[] { "null", (Func<string, IPAddress[]>) (name => null) }));
            Assert.Throws<TargetInvocationException>(() => overload.Invoke(null, new object[] { "nullresolver", null }));
            Assert.Throws<TargetInvocationException>(() => overload.Invoke(null, new object[] { "throw", (Func<string, IPAddress[]>) (name => throw new InvalidOperationException("dns")) }));
        }

        /// <summary>
        /// Resolves the host
        /// </summary>
        /// <param name="host">The host</param>
        /// <returns>The ip address</returns>
        private static IPAddress Resolve(string host)
        {
            MethodInfo method = typeof(WebSocketNetworkTransport)
                .GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                .First(m => m.Name == "ResolveListenAddress");
            try
            {
                return (IPAddress) method.Invoke(null, new object[] { host });
            }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                throw ex.InnerException;
            }
        }

        /// <summary>SendAsync revalidates missing and closed sockets after acquiring the send lock.</summary>
        [Fact]
        public async Task SendAsync_WhenSocketChangesBeforeLock_ShouldThrow()
        {
            using WebSocketNetworkTransport transport = new WebSocketNetworkTransport();
            Mock<WebSocket> socket = new Mock<WebSocket>();
            WebSocketState state = WebSocketState.Open;
            socket.Setup(s => s.State).Returns(() => state);
            socket.Setup(s => s.SendAsync(It.IsAny<ArraySegment<byte>>(), WebSocketMessageType.Text, true, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            socket.Setup(s => s.CloseAsync(It.IsAny<WebSocketCloseStatus>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            var sockets = (System.Collections.Concurrent.ConcurrentDictionary<string, WebSocket>) GetField(transport, "_clientSockets");
            sockets["c1"] = socket.Object;
            SemaphoreSlim sendLock = (SemaphoreSlim) GetField(transport, "_sendLock");
            NetworkMessageEnvelope envelope = new NetworkMessageEnvelope { Channel = "test", Payload = "x" };

            await sendLock.WaitAsync();
            try
            {
                Task send = transport.SendAsync("c1", envelope);
                sockets.TryRemove("c1", out _);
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

            sockets["c1"] = socket.Object;
            await sendLock.WaitAsync();
            try
            {
                Task send = transport.SendAsync("c1", envelope);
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
        }

        /// <summary>Accept loop stops cleanly when its listener is closed.</summary>
        [Fact]
        public async Task AcceptConnections_ShouldIgnoreListenerStopErrors()
        {
            using WebSocketNetworkTransport transport = new WebSocketNetworkTransport(new Uri("ws://127.0.0.1:1/"));
            TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            SetField(transport, "_tcpListener", listener);
            SetField(transport, "_state", NetworkTransportState.Connected);
            MethodInfo method = typeof(WebSocketNetworkTransport).GetMethod("AcceptConnectionsAsync", BindingFlags.Instance | BindingFlags.NonPublic);
            Task accept = (Task) method.Invoke(transport, new object[] { CancellationToken.None });
            listener.Stop();
            await accept.WaitAsync(TimeSpan.FromSeconds(5));
        }
    }
}
