// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EventsNullArgumentCoverageTests.cs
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
using System.Diagnostics.Tracing;
using System.Net.WebSockets;
using Alis.Extension.Network.Internal;
using Xunit;

namespace Alis.Extension.Network.Test.Internal
{
    /// <summary>
    ///     Covers the null string normalization branches of the websocket event wrappers.
    /// </summary>
    public class EventsNullArgumentCoverageTests
    {
        /// <summary>
        ///     Verifies event wrappers accept null optional strings and still write events.
        /// </summary>
        [Fact]
        public void AllStringEvents_WithNullArguments_WriteEventsWithoutThrowing()
        {
            Guid id = Guid.Parse("22222222-3333-4444-5555-666666666666");
            using CountingListener listener = new CountingListener();
            listener.EnableAll();

            Exception exception = Record.Exception(() =>
            {
                Events.Log.HandshakeSent(id, null);
                Events.Log.ReadHttpResponseError(id, null);
                Events.Log.InvalidHttpResponseCode(id, null);
                Events.Log.HandshakeFailure(id, null);
                Events.Log.SendingHandshakeResponse(id, null);
                Events.Log.WebSocketVersionNotSupported(id, null);
                Events.Log.BadRequest(id, null);
                Events.Log.CloseOutputAutoTimeout(id, WebSocketCloseStatus.NormalClosure, null, null);
                Events.Log.CloseOutputAutoTimeoutCancelled(id, 5, WebSocketCloseStatus.EndpointUnavailable, null, null);
                Events.Log.CloseOutputAutoTimeoutError(id, null, WebSocketCloseStatus.InternalServerError, null, null);
                Events.Log.TryGetBufferNotSupported(id, null);
                Events.Log.CloseOutputNoHandshake(id, null, null);
                Events.Log.CloseHandshakeStarted(id, null, null);
                Events.Log.CloseHandshakeRespond(id, null, null);
                Events.Log.CloseFrameReceivedInUnexpectedState(id, WebSocketState.Open, null, null);
                Events.Log.WebSocketDisposeError(id, WebSocketState.Open, null);
            });

            Assert.Null(exception);
            Assert.True(listener.EventCount > 0);
        }

        /// <summary>
        ///     Event listener counting written events.
        /// </summary>
        private sealed class CountingListener : EventListener
        {
            /// <summary>
            ///     Gets the number of written events.
            /// </summary>
            public int EventCount { get; private set; }

            /// <summary>
            ///     Enables all events on the websocket event source.
            /// </summary>
            public void EnableAll() => EnableEvents(Events.Log, EventLevel.Verbose, EventKeywords.All);

            /// <summary>
            ///     Counts each written event.
            /// </summary>
            /// <param name="eventData">The written event.</param>
            protected override void OnEventWritten(EventWrittenEventArgs eventData) => EventCount++;
        }
    }
}
