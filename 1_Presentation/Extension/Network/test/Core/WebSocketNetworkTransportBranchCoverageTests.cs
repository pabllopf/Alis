using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Alis.Extension.Network.Core;
using Xunit;

namespace Alis.Extension.Network.Test.Core
{
    /// <summary>
    ///     Branch-focused behavioral tests for <see cref="WebSocketNetworkTransport" />.
    /// </summary>
    public class WebSocketNetworkTransportBranchCoverageTests
    {
        /// <summary>
        /// The port lock
        /// </summary>
        private static readonly object PortLock = new object();
        /// <summary>
        /// The next port
        /// </summary>
        private static int _nextPort = 31003;

        /// <summary>
        ///     When the transport is stopped while a client receive loop is waiting, the loop observes
        ///     the socket is no longer open after processing the next frame and closes the connection.
        /// </summary>
        [Fact]
        public async Task ReceiveFromClientAsync_WhenSocketIsClosedWhileReceiving_ProcessesFrameAndExitsLoop()
        {
            int port = GetNextPort();
            using WebSocketNetworkTransport transport = new WebSocketNetworkTransport(new Uri($"ws://127.0.0.1:{port}"));
            await transport.StartAsync();

            (TcpClient client, NetworkStream stream) = await ConnectAndHandshakeAsync("127.0.0.1", port);
            try
            {
                NetworkSerializer serializer = new NetworkSerializer();

                NetworkMessageEnvelope beforeStop = new NetworkMessageEnvelope { MessageId = "before-stop" };
                byte[] beforeStopFrame = BuildTextFrame(serializer.SerializeEnvelope(beforeStop));
                await stream.WriteAsync(beforeStopFrame, 0, beforeStopFrame.Length);

                using (CancellationTokenSource receiveCts = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
                {
                    (string clientId, NetworkMessageEnvelope received) = await transport.ReceiveAsync(receiveCts.Token);
                    Assert.False(string.IsNullOrEmpty(clientId));
                    Assert.Equal("before-stop", received.MessageId);
                }

                // Let the receive loop begin waiting for the next client frame before stopping the transport.
                await TestTiming.WaitAsync(200);

                await transport.StopAsync();
                Assert.Equal(NetworkTransportState.Disconnected, transport.State);

                NetworkMessageEnvelope afterStop = new NetworkMessageEnvelope { MessageId = "after-stop" };
                byte[] afterStopFrame = BuildTextFrame(serializer.SerializeEnvelope(afterStop));
                await stream.WriteAsync(afterStopFrame, 0, afterStopFrame.Length);

                using (CancellationTokenSource receiveCts = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
                {
                    (string clientId, NetworkMessageEnvelope received) = await transport.ReceiveAsync(receiveCts.Token);
                    Assert.False(string.IsNullOrEmpty(clientId));
                    Assert.Equal("after-stop", received.MessageId);
                }

                // The receive loop must have left the loop and disposed the socket, causing client EOF.
                using CancellationTokenSource eofCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                byte[] drainBuffer = new byte[4096];
                int bytesRead;
                do
                {
                    bytesRead = await stream.ReadAsync(drainBuffer.AsMemory(), eofCts.Token);
                }
                while (bytesRead > 0);

                Assert.Equal(0, bytesRead);
            }
            finally
            {
                client.Close();
            }
        }

        /// <summary>
        ///     When StopAsync observes the Connecting state before the listener has been created, it
        ///     completes safely and the failed startup still leaves the transport disconnected.
        /// </summary>
        [Fact]
        public void StopAsync_WhenStartupIsConnectingBeforeListenerExists_LeavesTransportDisconnected()
        {
            bool stoppedWhileStartupWasConnecting = false;

            for (int attempt = 0; attempt < 5 && !stoppedWhileStartupWasConnecting; attempt++)
            {
                string invalidHost = new string('9', 63);
                using WebSocketNetworkTransport transport = new WebSocketNetworkTransport(new Uri($"ws://{invalidHost}:1234"));

                int stopThreadStarted = 0;
                int stopThreadGo = 0;
                int startCompleted = 0;
                int stopCompletedBeforeStart = 0;
                Exception stopException = null;

                Thread stopThread = new Thread(() =>
                {
                    Volatile.Write(ref stopThreadStarted, 1);
                    while (Volatile.Read(ref stopThreadGo) == 0)
                    {
                        Thread.SpinWait(1);
                    }

                    long deadline = Environment.TickCount64 + 200;
                    while (transport.State != NetworkTransportState.Connecting &&
                           Environment.TickCount64 < deadline)
                    {
                        Thread.SpinWait(1);
                    }

                    if (transport.State != NetworkTransportState.Connecting)
                    {
                        return;
                    }

                    try
                    {
                        transport.StopAsync().GetAwaiter().GetResult();
                        if (Volatile.Read(ref startCompleted) == 0)
                        {
                            Volatile.Write(ref stopCompletedBeforeStart, 1);
                        }
                    }
                    catch (Exception ex)
                    {
                        stopException = ex;
                    }
                })
                {
                    IsBackground = true,
                    Priority = ThreadPriority.Highest
                };

                stopThread.Start();
                Assert.True(SpinWait.SpinUntil(() => Volatile.Read(ref stopThreadStarted) == 1, TimeSpan.FromSeconds(5)));
                Volatile.Write(ref stopThreadGo, 1);

                Exception startException = Record.Exception(() => transport.StartAsync().GetAwaiter().GetResult());
                Volatile.Write(ref startCompleted, 1);

                Assert.True(stopThread.Join(TimeSpan.FromSeconds(5)));
                Assert.Null(stopException);
                Assert.IsType<FormatException>(startException);
                Assert.Equal(NetworkTransportState.Disconnected, transport.State);

                if (Volatile.Read(ref stopCompletedBeforeStart) == 1)
                {
                    stoppedWhileStartupWasConnecting = true;
                }
            }

            Assert.True(stoppedWhileStartupWasConnecting);
        }

        /// <summary>
        /// Gets the next port
        /// </summary>
        /// <returns>The int</returns>
        private static int GetNextPort()
        {
            lock (PortLock)
            {
                int port = _nextPort;
                _nextPort += 131;
                return port;
            }
        }

        /// <summary>
        /// Connects the and handshake using the specified host
        /// </summary>
        /// <param name="host">The host</param>
        /// <param name="port">The port</param>
        /// <returns>A task containing the tcp client client network stream stream</returns>
        private static async Task<(TcpClient Client, NetworkStream Stream)> ConnectAndHandshakeAsync(string host, int port)
        {
            TcpClient tcpClient = new TcpClient();
            await tcpClient.ConnectAsync(host, port);
            NetworkStream stream = tcpClient.GetStream();

            string key = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
            string request = $"GET / HTTP/1.1\r\n" +
                             $"Host: {host}:{port}\r\n" +
                             "Upgrade: websocket\r\n" +
                             "Connection: Upgrade\r\n" +
                             $"Sec-WebSocket-Key: {key}\r\n" +
                             "Sec-WebSocket-Version: 13\r\n\r\n";
            byte[] requestBytes = Encoding.UTF8.GetBytes(request);
            await stream.WriteAsync(requestBytes, 0, requestBytes.Length);

            byte[] responseBuffer = new byte[4096];
            int bytesRead = await stream.ReadAsync(responseBuffer, 0, responseBuffer.Length);
            string response = Encoding.UTF8.GetString(responseBuffer, 0, bytesRead);

            Assert.Contains("101 Switching Protocols", response);
            return (tcpClient, stream);
        }

        /// <summary>
        /// Builds the text frame using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The byte array</returns>
        private static byte[] BuildTextFrame(string text)
        {
            byte[] payload = Encoding.UTF8.GetBytes(text);
            int payloadLength = payload.Length;

            using MemoryStream stream = new MemoryStream();
            stream.WriteByte(0x81);

            byte[] maskKey = { 0x11, 0x22, 0x33, 0x44 };
            if (payloadLength < 126)
            {
                stream.WriteByte((byte)(payloadLength | 0x80));
            }
            else
            {
                stream.WriteByte((byte)(126 | 0x80));
                stream.WriteByte((byte)(payloadLength >> 8));
                stream.WriteByte((byte)(payloadLength & 0xFF));
            }

            stream.Write(maskKey, 0, maskKey.Length);

            for (int i = 0; i < payloadLength; i++)
            {
                stream.WriteByte((byte)(payload[i] ^ maskKey[i % maskKey.Length]));
            }

            return stream.ToArray();
        }
    }
}
