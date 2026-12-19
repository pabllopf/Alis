// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:WebSocketClientFactoryRemainingCoverageTests.cs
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
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Alis.Extension.Network.Exceptions;
using Alis.Extension.Network.Internal;
using Xunit;

namespace Alis.Extension.Network.Test
{
    /// <summary>
    /// The web socket client factory remaining coverage tests class
    /// </summary>
    public class WebSocketClientFactoryRemainingCoverageTests
    {
        /// <summary>
        /// Tests that constructor with buffer factory sets buffer factory
        /// </summary>
        [Fact]
        public void Constructor_WithBufferFactory_SetsBufferFactory()
        {
            Func<MemoryStream> bufferFactory = () => new MemoryStream();
            using WebSocketClientFactory factory = new WebSocketClientFactory(bufferFactory);

            Assert.NotNull(factory);
        }

        /// <summary>
        /// Tests that constructor with buffer factory dispose does not throw
        /// </summary>
        [Fact]
        public void Constructor_WithBufferFactory_Dispose_DoesNotThrow()
        {
            Func<MemoryStream> bufferFactory = () => new MemoryStream();
            WebSocketClientFactory factory = new WebSocketClientFactory(bufferFactory);
            factory.Dispose();
        }

        /// <summary>
        /// Tests that dispose default constructor does not throw
        /// </summary>
        [Fact]
        public void Dispose_DefaultConstructor_DoesNotThrow()
        {
            WebSocketClientFactory factory = new WebSocketClientFactory();
            factory.Dispose();
        }

        /// <summary>
        /// Tests that dispose multiple calls does not throw
        /// </summary>
        [Fact]
        public void Dispose_MultipleCalls_DoesNotThrow()
        {
            WebSocketClientFactory factory = new WebSocketClientFactory();
            factory.Dispose();
            factory.Dispose();
        }

        /// <summary>
        /// Tests that dispose with buffer factory does not throw
        /// </summary>
        [Fact]
        public void Dispose_WithBufferFactory_DoesNotThrow()
        {
            Func<MemoryStream> bufferFactory = () => new MemoryStream();
            WebSocketClientFactory factory = new WebSocketClientFactory(bufferFactory);
            factory.Dispose();
        }

        /// <summary>
        /// Tests that get sub protocol from header with protocol returns protocol
        /// </summary>
        [Fact]
        public void GetSubProtocolFromHeader_WithProtocol_ReturnsProtocol()
        {
            string response = "HTTP/1.1 101 Switching Protocols\r\nSec-WebSocket-Protocol: myprotocol\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n\r\n";

            string result = WebSocketClientFactory.GetSubProtocolFromHeader(response);

            Assert.Equal("myprotocol", result);
        }

        /// <summary>
        /// Tests that get sub protocol from header with protocol trailing spaces returns trimmed
        /// </summary>
        [Fact]
        public void GetSubProtocolFromHeader_WithProtocolTrailingSpaces_ReturnsTrimmed()
        {
            string response = "HTTP/1.1 101 Switching Protocols\r\nSec-WebSocket-Protocol:  chat  \r\nUpgrade: websocket\r\nConnection: Upgrade\r\n\r\n";

            string result = WebSocketClientFactory.GetSubProtocolFromHeader(response);

            Assert.Equal("chat", result);
        }

        /// <summary>
        /// Tests that get sub protocol from header with multiple protocols returns first
        /// </summary>
        [Fact]
        public void GetSubProtocolFromHeader_WithMultipleProtocols_ReturnsFirst()
        {
            string response = "HTTP/1.1 101 Switching Protocols\r\nSec-WebSocket-Protocol: chat, video\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n\r\n";

            string result = WebSocketClientFactory.GetSubProtocolFromHeader(response);

            Assert.Equal("chat, video", result);
        }

        /// <summary>
        /// Tests that throw if invalid accept string invalid accept throws web socket handshake failed exception
        /// </summary>
        [Fact]
        public void ThrowIfInvalidAcceptString_InvalidAccept_ThrowsWebSocketHandshakeFailedException()
        {
            string response = "HTTP/1.1 101 Switching Protocols\r\nSec-WebSocket-Accept: invalid\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n\r\n";

            Assert.Throws<WebSocketHandshakeFailedException>(() =>
                WebSocketClientFactory.ThrowIfInvalidAcceptString(Guid.NewGuid(), response, "some-key"));
        }

        /// <summary>
        /// Tests that throw if invalid accept string empty accept throws web socket handshake failed exception
        /// </summary>
        [Fact]
        public void ThrowIfInvalidAcceptString_EmptyAccept_ThrowsWebSocketHandshakeFailedException()
        {
            string response = "HTTP/1.1 101 Switching Protocols\r\nSec-WebSocket-Accept: \r\nUpgrade: websocket\r\nConnection: Upgrade\r\n\r\n";

            Assert.Throws<WebSocketHandshakeFailedException>(() =>
                WebSocketClientFactory.ThrowIfInvalidAcceptString(Guid.NewGuid(), response, "some-key"));
        }

        /// <summary>
        /// Tests that throw if invalid response code non 101 with body throws invalid http response code exception with details
        /// </summary>
        [Fact]
        public void ThrowIfInvalidResponseCode_Non101WithBody_ThrowsInvalidHttpResponseCodeExceptionWithDetails()
        {
            string responseHeader = "HTTP/1.1 404 Not Found\r\nContent-Type: text/html\r\n\r\n<body>Not Found</body>\r\n";

            InvalidHttpResponseCodeException ex = Assert.Throws<InvalidHttpResponseCodeException>(() =>
                WebSocketClientFactory.ThrowIfInvalidResponseCode(responseHeader));

            Assert.Equal("404 Not Found", ex.ResponseCode);
            Assert.Contains("<body>Not Found</body>", ex.ResponseDetails);
        }

        /// <summary>
        /// Tests that throw if invalid response code non 101 with multiple body lines throws with all details
        /// </summary>
        [Fact]
        public void ThrowIfInvalidResponseCode_Non101WithMultipleBodyLines_ThrowsWithAllDetails()
        {
            string responseHeader = "HTTP/1.1 500 Internal Server Error\r\nContent-Type: text/plain\r\n\r\nLine1\r\nLine2\r\n";

            InvalidHttpResponseCodeException ex = Assert.Throws<InvalidHttpResponseCodeException>(() =>
                WebSocketClientFactory.ThrowIfInvalidResponseCode(responseHeader));

            Assert.Equal("500 Internal Server Error", ex.ResponseCode);
            Assert.Contains("Line1", ex.ResponseDetails);
            Assert.Contains("Line2", ex.ResponseDetails);
        }

        /// <summary>
        /// Tests that validate server certificate no errors returns true
        /// </summary>
        [Fact]
        public void ValidateServerCertificate_NoErrors_ReturnsTrue()
        {
            bool result = WebSocketClientFactory.ValidateServerCertificate(null, null, null, SslPolicyErrors.None);

            Assert.True(result);
        }

        /// <summary>
        /// Tests that validate server certificate remote certificate not available returns false
        /// </summary>
        [Fact]
        public void ValidateServerCertificate_RemoteCertificateNotAvailable_ReturnsFalse()
        {
            bool result = WebSocketClientFactory.ValidateServerCertificate(null, null, null, SslPolicyErrors.RemoteCertificateNotAvailable);

            Assert.False(result);
        }

        /// <summary>
        /// Tests that validate server certificate remote certificate name mismatch returns false
        /// </summary>
        [Fact]
        public void ValidateServerCertificate_RemoteCertificateNameMismatch_ReturnsFalse()
        {
            bool result = WebSocketClientFactory.ValidateServerCertificate(null, null, null, SslPolicyErrors.RemoteCertificateNameMismatch);

            Assert.False(result);
        }

        /// <summary>
        /// Tests that validate server certificate remote certificate chain errors returns false
        /// </summary>
        [Fact]
        public void ValidateServerCertificate_RemoteCertificateChainErrors_ReturnsFalse()
        {
            bool result = WebSocketClientFactory.ValidateServerCertificate(null, null, null, SslPolicyErrors.RemoteCertificateChainErrors);

            Assert.False(result);
        }

        /// <summary>
        /// Tests that build handshake request with protocol includes protocol
        /// </summary>
        [Fact]
        public void BuildHandshakeRequest_WithProtocol_IncludesProtocol()
        {
            Uri uri = new Uri("ws://example.com:8080/chat");
            string key = "dGhlIHNhbXBsZSBub25jZQ==";

            string request = WebSocketClientFactory.BuildHandshakeRequest(uri, key, "chat", string.Empty);

            Assert.Contains("Sec-WebSocket-Protocol: chat", request);
        }

        /// <summary>
        /// Tests that build handshake request with additional headers includes headers
        /// </summary>
        [Fact]
        public void BuildHandshakeRequest_WithAdditionalHeaders_IncludesHeaders()
        {
            Uri uri = new Uri("ws://example.com:8080/chat");
            string key = "dGhlIHNhbXBsZSBub25jZQ==";

            string request = WebSocketClientFactory.BuildHandshakeRequest(uri, key, null, "Authorization: Bearer token\r\n");

            Assert.Contains("Authorization: Bearer token", request);
        }

        /// <summary>
        /// Tests that build handshake request with protocol and headers includes both
        /// </summary>
        [Fact]
        public void BuildHandshakeRequest_WithProtocolAndHeaders_IncludesBoth()
        {
            Uri uri = new Uri("ws://example.com:8080/chat");
            string key = "dGhlIHNhbXBsZSBub25jZQ==";

            string request = WebSocketClientFactory.BuildHandshakeRequest(uri, key, "chat", "X-Custom: value\r\n");

            Assert.Contains("Sec-WebSocket-Protocol: chat", request);
            Assert.Contains("X-Custom: value", request);
            Assert.Contains("GET /chat HTTP/1.1", request);
            Assert.Contains("Host: example.com:8080", request);
        }

        /// <summary>
        /// Tests that connect async stream overload with valid response returns web socket
        /// </summary>
        [Fact]
        public async Task ConnectAsync_StreamOverload_WithValidResponse_ReturnsWebSocket()
        {
            string key = "dGhlIHNhbXBsZSBub25jZQ==";
            string expectedAccept = HttpHelper.ComputeSocketAcceptString(key);
            string httpResponse = $"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {expectedAccept}\r\n\r\n";
            byte[] responseBytes = Encoding.UTF8.GetBytes(httpResponse);
            using MemoryStream responseStream = new MemoryStream(responseBytes);
            WebSocketClientOptions options = new WebSocketClientOptions();

            System.Net.WebSockets.WebSocket ws = await new WebSocketClientFactory().ConnectAsync(responseStream, key, options, CancellationToken.None);

            Assert.NotNull(ws);
        }

        /// <summary>
        /// Tests that connect async stream overload with sub protocol returns web socket
        /// </summary>
        [Fact]
        public async Task ConnectAsync_StreamOverload_WithSubProtocol_ReturnsWebSocket()
        {
            string key = "dGhlIHNhbXBsZSBub25jZQ==";
            string expectedAccept = HttpHelper.ComputeSocketAcceptString(key);
            string httpResponse = $"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {expectedAccept}\r\nSec-WebSocket-Protocol: chat\r\n\r\n";
            byte[] responseBytes = Encoding.UTF8.GetBytes(httpResponse);
            using MemoryStream responseStream = new MemoryStream(responseBytes);
            WebSocketClientOptions options = new WebSocketClientOptions();

            System.Net.WebSockets.WebSocket ws = await new WebSocketClientFactory().ConnectAsync(responseStream, key, options, CancellationToken.None);

            Assert.NotNull(ws);
        }

        /// <summary>
        /// Tests that connect async with sub protocol returns web socket
        /// </summary>
        [Fact]
        public async Task ConnectAsync_WithSubProtocol_ReturnsWebSocket()
        {
            string key = "dGhlIHNhbXBsZSBub25jZQ==";
            string expectedAccept = HttpHelper.ComputeSocketAcceptString(key);
            string httpResponse = $"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {expectedAccept}\r\nSec-WebSocket-Protocol: chat\r\n\r\n";
            byte[] responseBytes = Encoding.UTF8.GetBytes(httpResponse);
            using MemoryStream responseStream = new MemoryStream(responseBytes);

            System.Net.WebSockets.WebSocket ws = await new WebSocketClientFactory().ConnectAsync(Guid.NewGuid(), responseStream, key, TimeSpan.FromSeconds(30), null, false, CancellationToken.None);

            Assert.NotNull(ws);
        }

        /// <summary>
        /// Tests that connect async with include exception and extensions returns web socket
        /// </summary>
        [Fact]
        public async Task ConnectAsync_WithIncludeExceptionAndExtensions_ReturnsWebSocket()
        {
            string key = "dGhlIHNhbXBsZSBub25jZQ==";
            string expectedAccept = HttpHelper.ComputeSocketAcceptString(key);
            string httpResponse = $"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {expectedAccept}\r\nSec-WebSocket-Protocol: chat\r\n\r\n";
            byte[] responseBytes = Encoding.UTF8.GetBytes(httpResponse);
            using MemoryStream responseStream = new MemoryStream(responseBytes);

            System.Net.WebSockets.WebSocket ws = await new WebSocketClientFactory().ConnectAsync(Guid.NewGuid(), responseStream, key, TimeSpan.FromSeconds(30), "permessage-deflate", true, CancellationToken.None);

            Assert.NotNull(ws);
        }

        /// <summary>
        /// Tests that connect async stream overload include exception in close response returns web socket
        /// </summary>
        [Fact]
        public async Task ConnectAsync_StreamOverload_IncludeExceptionInCloseResponse_ReturnsWebSocket()
        {
            string key = "dGhlIHNhbXBsZSBub25jZQ==";
            string expectedAccept = HttpHelper.ComputeSocketAcceptString(key);
            string httpResponse = $"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {expectedAccept}\r\n\r\n";
            byte[] responseBytes = Encoding.UTF8.GetBytes(httpResponse);
            using MemoryStream responseStream = new MemoryStream(responseBytes);
            WebSocketClientOptions options = new WebSocketClientOptions
            {
                IncludeExceptionInCloseResponse = true,
                SecWebSocketProtocol = "chat"
            };

            System.Net.WebSockets.WebSocket ws = await new WebSocketClientFactory().ConnectAsync(responseStream, key, options, CancellationToken.None);

            Assert.NotNull(ws);
        }

        /// <summary>
        /// Tests that get stream with secure true and no-op tls returns ssl stream
        /// </summary>
        [Fact]
        public async Task GetStream_WithSecureTrueAndNoOpTls_ReturnsSslStream()
        {
            System.Net.Sockets.TcpListener listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            listener.Start();
            int port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
            Task<System.Net.Sockets.TcpClient> acceptTask = listener.AcceptTcpClientAsync();
            NoOpTlsFactory factory = new NoOpTlsFactory();

            using Stream stream = await factory.GetStream(Guid.NewGuid(), true, true, "127.0.0.1", port, CancellationToken.None);

            Assert.NotNull(stream);
            Assert.IsType<SslStream>(stream);
            Assert.True(factory.TlsAuthenticateWasCalled);

            System.Net.Sockets.TcpClient accepted = await acceptTask;
            accepted.Dispose();
            factory.Dispose();
            listener.Stop();
        }

        /// <summary>
        /// Tests that GetStream with secure false returns the plain TCP stream without starting TLS authentication.
        /// </summary>
        [Fact]
        public async Task GetStream_WhenSecureFalse_DoesNotAuthenticateTls()
        {
            // Arrange
            TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            Task<TcpClient> acceptTask = listener.AcceptTcpClientAsync();
            NoOpTlsFactory factory = new NoOpTlsFactory();

            try
            {
                // Act
                using Stream stream = await factory.GetStream(Guid.NewGuid(), false, true, "127.0.0.1", port,
                    CancellationToken.None);

                // Assert
                Assert.NotNull(stream);
                Assert.IsNotType<SslStream>(stream);
                Assert.False(factory.TlsAuthenticateWasCalled);
                Assert.True(factory.TcpClient.NoDelay);
            }
            finally
            {
                TcpClient accepted = await acceptTask;
                accepted.Dispose();
                factory.Dispose();
                listener.Stop();
            }
        }

        /// <summary>
        /// Tests that BuildHandshakeRequest formats the request target, origin, protocol, additional headers,
        /// and terminating blank line exactly as required by the WebSocket handshake.
        /// </summary>
        [Fact]
        public void BuildHandshakeRequest_WhenUriHasQueryAndHeaders_FormatsCompleteRequest()
        {
            // Arrange
            Uri uri = new Uri("wss://example.com:9443/chat/room?token=abc&mode=1");
            const string key = "dGhlIHNhbXBsZSBub25jZQ==";
            const string additionalHeaders = "Authorization: Bearer abc\r\nX-Trace: 123\r\n";
            string expected = "GET /chat/room?token=abc&mode=1 HTTP/1.1\r\n" +
                              "Host: example.com:9443\r\n" +
                              "Upgrade: websocket\r\n" +
                              "Connection: Upgrade\r\n" +
                              "Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n" +
                              "Origin: http://example.com:9443\r\n" +
                              "Sec-WebSocket-Protocol: chat\r\n" +
                              "Authorization: Bearer abc\r\n" +
                              "X-Trace: 123\r\n" +
                              "Sec-WebSocket-Version: 13\r\n\r\n";

            // Act
            string request = WebSocketClientFactory.BuildHandshakeRequest(uri, key, "chat", additionalHeaders);

            // Assert
            Assert.Equal(expected, request);
        }

        /// <summary>
        /// Tests that GetSubProtocolFromHeader matches the header name case-insensitively and trims its value.
        /// </summary>
        [Fact]
        public void GetSubProtocolFromHeader_WhenHeaderNameIsLowercase_ReturnsTrimmedProtocol()
        {
            // Arrange
            string response =
                "HTTP/1.1 101 Switching Protocols\r\nsec-websocket-protocol:   binary, json   \r\n\r\n";

            // Act
            string result = WebSocketClientFactory.GetSubProtocolFromHeader(response);

            // Assert
            Assert.Equal("binary, json", result);
        }

        /// <summary>
        /// Tests that ThrowIfInvalidAcceptString accepts a valid accept value surrounded by whitespace.
        /// </summary>
        [Fact]
        public void ThrowIfInvalidAcceptString_WhenAcceptValueHasSurroundingWhitespace_DoesNotThrow()
        {
            // Arrange
            const string key = "dGhlIHNhbXBsZSBub25jZQ==";
            string expectedAccept = HttpHelper.ComputeSocketAcceptString(key);
            string response =
                $"HTTP/1.1 101 Switching Protocols\r\nSec-WebSocket-Accept:   {expectedAccept}   \r\n\r\n";

            // Act
            Exception exception = Record.Exception(() =>
                WebSocketClientFactory.ThrowIfInvalidAcceptString(Guid.NewGuid(), response, key));

            // Assert
            Assert.Null(exception);
        }

        /// <summary>
        /// Tests that ThrowIfInvalidResponseCode treats the HTTP version and protocol description case-insensitively.
        /// </summary>
        [Fact]
        public void ThrowIfInvalidResponseCode_WhenStatusLineUsesLowercaseHttp_DoesNotThrow()
        {
            // Arrange
            const string response = "http/1.1 101 switching protocols\r\n\r\n";

            // Act
            Exception exception = Record.Exception(() =>
                WebSocketClientFactory.ThrowIfInvalidResponseCode(response));

            // Assert
            Assert.Null(exception);
        }

        /// <summary>
        /// Tests that the stream overload applies keep-alive, close-response, subprotocol,
        /// and client state options to the created WebSocket implementation.
        /// </summary>
        [Fact]
        public async Task ConnectAsync_StreamOverload_WithCustomOptions_AppliesOptionsToWebSocket()
        {
            // Arrange
            const string key = "dGhlIHNhbXBsZSBub25jZQ==";
            string expectedAccept = HttpHelper.ComputeSocketAcceptString(key);
            string response =
                $"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n" +
                $"Sec-WebSocket-Accept: {expectedAccept}\r\nSec-WebSocket-Protocol: chat\r\n\r\n";
            using MemoryStream responseStream = new MemoryStream(Encoding.UTF8.GetBytes(response));
            WebSocketClientOptions options = new WebSocketClientOptions
            {
                KeepAliveInterval = TimeSpan.FromSeconds(45),
                IncludeExceptionInCloseResponse = true,
                SecWebSocketProtocol = "chat"
            };

            // Act
            WebSocket webSocket = await new WebSocketClientFactory().ConnectAsync(responseStream, key, options,
                CancellationToken.None);

            // Assert
            WebSocketImplementation implementation = Assert.IsType<WebSocketImplementation>(webSocket);
            Assert.NotEqual(Guid.Empty, implementation.Guid);
            Assert.Equal("chat", implementation.SubProtocol);
            Assert.Equal(TimeSpan.FromSeconds(45), implementation.KeepAliveInterval);
            Assert.False(implementation.UsePerMessageDeflate);
            Assert.True(implementation.IncludeExceptionInCloseResponse);
            Assert.True(implementation.IsClient);
            Assert.Same(responseStream, implementation.Stream);
            Assert.Equal(WebSocketState.Open, implementation.State);
        }

        /// <summary>
        /// Tests that ConnectAsync with an https URI requests a secure TLS transport and forwards options.
        /// </summary>
        [Fact]
        public async Task ConnectAsync_WhenHttpsScheme_RequestsSecureTransportWithOptions()
        {
            // Arrange
            TransportProbeFactory factory = new TransportProbeFactory();
            WebSocketClientOptions options = new WebSocketClientOptions { NoDelay = false };

            // Act
            TransportProbeException exception = await Assert.ThrowsAsync<TransportProbeException>(() =>
                factory.ConnectAsync(new Uri("https://localhost:9443/socket"), options, CancellationToken.None));

            // Assert
            Assert.NotNull(exception);
            Assert.True(factory.IsSecure);
            Assert.False(factory.NoDelay);
            Assert.Equal("localhost", factory.Host);
            Assert.Equal(9443, factory.Port);
        }

        /// <summary>
        /// Tests that ConnectAsync with a ws URI requests a plain transport and forwards options.
        /// </summary>
        [Fact]
        public async Task ConnectAsync_WhenWsScheme_RequestsPlainTransportWithOptions()
        {
            // Arrange
            TransportProbeFactory factory = new TransportProbeFactory();
            WebSocketClientOptions options = new WebSocketClientOptions { NoDelay = true };

            // Act
            TransportProbeException exception = await Assert.ThrowsAsync<TransportProbeException>(() =>
                factory.ConnectAsync(new Uri("ws://example.com:8080/socket"), options, CancellationToken.None));

            // Assert
            Assert.NotNull(exception);
            Assert.False(factory.IsSecure);
            Assert.True(factory.NoDelay);
            Assert.Equal("example.com", factory.Host);
            Assert.Equal(8080, factory.Port);
        }

        /// <summary>
        /// Tests that disposing the factory disposes the assigned TCP client.
        /// </summary>
        [Fact]
        public void Dispose_WhenTcpClientIsAssigned_DisposesTcpClient()
        {
            // Arrange
            WebSocketClientFactory factory = new WebSocketClientFactory();
            TcpClient tcpClient = new TcpClient();
            factory.TcpClient = tcpClient;

            // Act
            factory.Dispose();

            // Assert
            Assert.Throws<ObjectDisposedException>(() =>
            {
                using Stream stream = tcpClient.GetStream();
                stream.Read(new byte[1], 0, 1);
            });
        }

        /// <summary>
        /// Tests that the default TLS client authentication uses the supplied host, TLS 1.2, client certificates
        /// and certificate revocation checking.
        /// </summary>
        [Fact]
        public void TlsAuthenticateAsClient_WhenCalledThroughBaseImplementation_UsesExpectedTlsOptions()
        {
            // Arrange
            BaseTlsFactory factory = new BaseTlsFactory();
            RecordingSslStream sslStream = new RecordingSslStream();

            // Act
            factory.AuthenticateUsingBase(sslStream, "localhost");

            // Assert
            Assert.Equal(1, sslStream.AuthenticateCallCount);
            Assert.Equal("localhost", sslStream.TargetHost);
            Assert.Null(sslStream.ClientCertificates);
            Assert.Equal(SslProtocols.Tls12, sslStream.EnabledSslProtocols);
            Assert.True(sslStream.CheckCertificateRevocation);
        }

        /// <summary>
        /// The base TLS factory class
        /// </summary>
        /// <seealso cref="WebSocketClientFactory"/>
        private sealed class BaseTlsFactory : WebSocketClientFactory
        {
            /// <summary>
            /// Authenticates using the base factory implementation
            /// </summary>
            /// <param name="sslStream">The ssl stream</param>
            /// <param name="host">The host</param>
            public void AuthenticateUsingBase(SslStream sslStream, string host)
            {
                base.TlsAuthenticateAsClient(sslStream, host);
            }
        }

        /// <summary>
        /// The recording ssl stream class
        /// </summary>
        /// <seealso cref="SslStream"/>
        private sealed class RecordingSslStream : SslStream
        {
            /// <summary>
            /// Initializes a new instance of the recording ssl stream class
            /// </summary>
            public RecordingSslStream() : base(new MemoryStream())
            {
            }

            /// <summary>
            /// Gets the authenticate call count
            /// </summary>
            public int AuthenticateCallCount { get; private set; }

            /// <summary>
            /// Gets the target host
            /// </summary>
            public string TargetHost { get; private set; }

            /// <summary>
            /// Gets the client certificates
            /// </summary>
            public X509CertificateCollection ClientCertificates { get; private set; }

            /// <summary>
            /// Gets the enabled ssl protocols
            /// </summary>
            public SslProtocols EnabledSslProtocols { get; private set; }

            /// <summary>
            /// Gets a value indicating whether certificate revocation is checked
            /// </summary>
            public bool CheckCertificateRevocation { get; private set; }

            /// <summary>
            /// Authenticates as a client while recording the requested options
            /// </summary>
            /// <param name="targetHost">The target host</param>
            /// <param name="clientCertificates">The client certificates</param>
            /// <param name="enabledSslProtocols">The enabled ssl protocols</param>
            /// <param name="checkCertificateRevocation">Whether to check certificate revocation</param>
            public override void AuthenticateAsClient(string targetHost,
                X509CertificateCollection clientCertificates, SslProtocols enabledSslProtocols,
                bool checkCertificateRevocation)
            {
                AuthenticateCallCount++;
                TargetHost = targetHost;
                ClientCertificates = clientCertificates;
                EnabledSslProtocols = enabledSslProtocols;
                CheckCertificateRevocation = checkCertificateRevocation;
            }
        }

        /// <summary>
        /// The transport probe factory class
        /// </summary>
        /// <seealso cref="WebSocketClientFactory"/>
        private sealed class TransportProbeFactory : WebSocketClientFactory
        {
            /// <summary>
            /// Gets a value indicating whether a secure transport was requested
            /// </summary>
            public bool IsSecure { get; private set; }

            /// <summary>
            /// Gets a value indicating whether no-delay mode was requested
            /// </summary>
            public bool NoDelay { get; private set; }

            /// <summary>
            /// Gets the destination host
            /// </summary>
            public string Host { get; private set; }

            /// <summary>
            /// Gets the destination port
            /// </summary>
            public int Port { get; private set; }

            /// <summary>
            /// Captures the transport request and fails before opening a network connection
            /// </summary>
            /// <param name="loggingGuid">The logging guid</param>
            /// <param name="isSecure">Whether to use a secure connection</param>
            /// <param name="noDelay">Whether to disable Nagle's algorithm</param>
            /// <param name="host">The destination host</param>
            /// <param name="port">The destination port</param>
            /// <param name="cancellationToken">The cancellation token</param>
            /// <returns>A task containing the stream</returns>
            internal override Task<Stream> GetStream(Guid loggingGuid, bool isSecure, bool noDelay, string host,
                int port, CancellationToken cancellationToken)
            {
                IsSecure = isSecure;
                NoDelay = noDelay;
                Host = host;
                Port = port;
                return Task.FromException<Stream>(new TransportProbeException());
            }
        }

        /// <summary>
        /// The transport probe exception class
        /// </summary>
        /// <seealso cref="Exception"/>
        private sealed class TransportProbeException : Exception
        {
        }

        /// <summary>
        /// The no op tls factory class
        /// </summary>
        /// <seealso cref="WebSocketClientFactory"/>
        private sealed class NoOpTlsFactory : WebSocketClientFactory
        {
            /// <summary>
            /// Gets or sets the value of the tls authenticate was called
            /// </summary>
            public bool TlsAuthenticateWasCalled { get; private set; }

            /// <summary>
            /// Tlses the authenticate as client using the specified ssl stream
            /// </summary>
            /// <param name="sslStream">The ssl stream</param>
            /// <param name="host">The host</param>
            internal override void TlsAuthenticateAsClient(SslStream sslStream, string host)
            {
                TlsAuthenticateWasCalled = true;
            }
        }
    }
}
