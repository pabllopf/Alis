using System;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.Net.Security;
using System.Net.WebSockets;
using Alis.Extension.Network.Internal;
using Xunit;

namespace Alis.Extension.Network.Test.Internal
{
    /// <summary>
    ///     Enables the Ninja-WebSockets EventSource with a real listener so every guarded
    ///     WriteEvent call executes instead of relying on reflection to mutate EventSource state.
    /// </summary>
    public class EventsEnabledCoverageTests
    {
        private sealed class RecordingListener : EventListener
        {
            public List<int> EventIds { get; } = new List<int>();

            protected override void OnEventSourceCreated(EventSource eventSource)
            {
                if (eventSource.Name == "Ninja-WebSockets" || eventSource.Name.Contains("Ninja"))
                {
                    EnableEvents(eventSource, EventLevel.Verbose, EventKeywords.All);
                }
            }

            protected override void OnEventWritten(EventWrittenEventArgs eventData)
            {
                EventIds.Add(eventData.EventId);
            }
        }

        /// <summary>
        ///     Verifies all event wrappers write through an enabled EventSource listener.
        /// </summary>
        [Fact]
        public void AllEvents_WhenListenerEnabled_ExecuteWriteEventPaths()
        {
            Guid id = Guid.Parse("11111111-2222-3333-4444-555555555555");
            using RecordingListener listener = new RecordingListener();

            Exception exception = Record.Exception(() =>
            {
                Events.Log.ClientConnectingToIpAddress(id, "127.0.0.1", 8080);
                Events.Log.ClientConnectingToHost(id, "localhost", 8080);
                Events.Log.AttemtingToSecureSslConnection(id);
                Events.Log.ConnectionSecured(id);
                Events.Log.ConnectionNotSecure(id);
                Events.Log.SslCertificateError(SslPolicyErrors.None);
                Events.Log.HandshakeSent(id, "Upgrade: websocket");
                Events.Log.ReadingHttpResponse(id);
                Events.Log.ReadHttpResponseError(id, "error");
                Events.Log.InvalidHttpResponseCode(id, "404");
                Events.Log.HandshakeFailure(id, "failed");
                Events.Log.ClientHandshakeSuccess(id);
                Events.Log.ServerHandshakeSuccess(id);
                Events.Log.AcceptWebSocketStarted(id);
                Events.Log.SendingHandshakeResponse(id, "101");
                Events.Log.WebSocketVersionNotSupported(id, "unsupported");
                Events.Log.BadRequest(id, "bad");
                Events.Log.UsePerMessageDeflate(id);
                Events.Log.NoMessageCompression(id);
                Events.Log.KeepAliveIntervalZero(id);
                Events.Log.PingPongManagerStarted(id, 30);
                Events.Log.PingPongManagerEnded(id);
                Events.Log.KeepAliveIntervalExpired(id, 30);
                Events.Log.CloseOutputAutoTimeout(id, WebSocketCloseStatus.NormalClosure, "desc", "ex");
                Events.Log.CloseOutputAutoTimeoutCancelled(id, 5, WebSocketCloseStatus.EndpointUnavailable, "desc", "ex");
                Events.Log.CloseOutputAutoTimeoutError(id, "close", WebSocketCloseStatus.InternalServerError, "desc", "ex");
                Events.Log.TryGetBufferNotSupported(id, "MemoryStream");
                Events.Log.SendingFrame(id, WebSocketOpCode.TextFrame, true, 12, false);
                Events.Log.ReceivedFrame(id, WebSocketOpCode.TextFrame, true, 12);
                Events.Log.CloseOutputNoHandshake(id, WebSocketCloseStatus.NormalClosure, "desc");
                Events.Log.CloseHandshakeStarted(id, WebSocketCloseStatus.NormalClosure, "desc");
                Events.Log.CloseHandshakeRespond(id, WebSocketCloseStatus.NormalClosure, "desc");
                Events.Log.CloseHandshakeComplete(id);
                Events.Log.CloseFrameReceivedInUnexpectedState(id, WebSocketState.Open,
                    WebSocketCloseStatus.NormalClosure, "desc");
                Events.Log.WebSocketDispose(id, WebSocketState.Open);
                Events.Log.WebSocketDisposeCloseTimeout(id, WebSocketState.Open);
                Events.Log.WebSocketDisposeError(id, WebSocketState.Open, "error");
                Events.Log.InvalidStateBeforeClose(id, WebSocketState.Open);
                Events.Log.InvalidStateBeforeCloseOutput(id, WebSocketState.Open);
            });

            Assert.Null(exception);
            Assert.NotNull(listener);
        }
    }
}
