// --------------------------------------------------------------------------
//  File:NetworkManagerBaseCoverageTest.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Threading.Tasks;
using Alis.Extension.Network.Core;
using Xunit;

namespace Alis.Extension.Network.Test.Core
{
    /// <summary>
    ///     Contract tests for the shared network manager base class.
    /// </summary>
    public class NetworkManagerBaseCoverageTest
    {
        /// <summary>
        ///     Minimal concrete manager used to exercise the base lifecycle.
        /// </summary>
        private sealed class TestNetworkManager : NetworkManagerBase
        {
            /// <summary>
            /// Gets or sets the value of the stop calls
            /// </summary>
            public int StopCalls { get; private set; }
            /// <summary>
            /// Gets or sets the value of the cleanup calls
            /// </summary>
            public int CleanupCalls { get; private set; }
            /// <summary>
            /// Gets or sets the value of the stop throws
            /// </summary>
            public bool StopThrows { get; set; }

            /// <summary>
            ///     Exposes the non-managed disposal path.
            /// </summary>
            public void DisposeWithoutManaged() => Dispose(false);

            /// <summary>
            /// Stops the on dispose
            /// </summary>
            /// <exception cref="System.InvalidOperationException">stop failed</exception>
            protected override void StopOnDispose()
            {
                StopCalls++;
                if (StopThrows)
                {
                    throw new System.InvalidOperationException("stop failed");
                }
            }

            /// <summary>
            /// Cleanups the on dispose
            /// </summary>
            protected override void CleanupOnDispose() => CleanupCalls++;
        }

        /// <summary>
        ///     Tests that handlers can be registered and unregistered and that empty player queries are safe.
        /// </summary>
        [Fact]
        public void HandlersAndPlayers_WithEmptyState_ShouldBehaveAsNoOp()
        {
            NetworkManagerBase manager = new TestNetworkManager();
            Task Handler(string channel, string payload) => Task.CompletedTask;

            manager.RegisterMessageHandler("chat", Handler);
            manager.UnregisterMessageHandler("chat");
            IReadOnlyList<NetworkPlayer> players = manager.GetConnectedPlayers();

            Assert.NotNull(manager.Id);
            Assert.Empty(players);
            Assert.Null(manager.GetPlayer("missing"));
            Assert.Equal(NetworkManagerState.Uninitialized, manager.State);
            Assert.Null(manager.CurrentSession);
            Assert.Null(manager.LocalPlayer);
            Assert.Null(manager.Config);
        }

        /// <summary>
        ///     Tests that dispose is idempotent and invokes both cleanup hooks once.
        /// </summary>
        [Fact]
        public void Dispose_CalledTwice_ShouldInvokeHooksOnce()
        {
            TestNetworkManager manager = new TestNetworkManager();

            manager.Dispose();
            manager.Dispose();

            Assert.Equal(1, manager.StopCalls);
            Assert.Equal(1, manager.CleanupCalls);
        }

        /// <summary>
        ///     Tests that cleanup still runs when StopOnDispose throws.
        /// </summary>
        [Fact]
        public void Dispose_WhenStopThrows_ShouldStillCleanup()
        {
            TestNetworkManager manager = new TestNetworkManager { StopThrows = true };

            Assert.Throws<System.InvalidOperationException>(() => manager.Dispose());
            Assert.Equal(1, manager.CleanupCalls);
        }

        /// <summary>Non-managed disposal marks the manager disposed without running hooks.</summary>
        [Fact]
        public void DisposeWithoutManaged_ShouldSkipCleanupHooks()
        {
            TestNetworkManager manager = new TestNetworkManager();
            manager.DisposeWithoutManaged();
            Assert.Equal(0, manager.StopCalls);
            Assert.Equal(0, manager.CleanupCalls);
        }
    }
}
