using System;
using System.Collections.Generic;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Platforms;
using Moq;
using Xunit;

namespace Alis.Core.Graphic.Test.Backends
{
    /// <summary>
    ///     Covers registration validation, duplicate replacement, lookup trimming, preference fallback
    ///     branches and active runtime state of <see cref="GraphicsBackendRegistry" />.
    /// </summary>
    public class GraphicsBackendsCoverageTests
    {
        private static Mock<IGraphicsBackend> Backend(
            string id, int priority, bool available, string status = "status")
        {
            Mock<IGraphicsBackend> mock = new Mock<IGraphicsBackend>();
            mock.SetupGet(b => b.Id).Returns(id);
            mock.SetupGet(b => b.DisplayName).Returns("Display " + id);
            mock.SetupGet(b => b.Priority).Returns(priority);
            mock.SetupGet(b => b.IsAvailable).Returns(available);
            mock.SetupGet(b => b.StatusMessage).Returns(status);
            return mock;
        }

        private static void WithRegistry(Action action)
        {
            IReadOnlyList<IGraphicsBackend> previous = GraphicsBackendRegistry.GetBackends();
            GraphicsBackendRegistry.Clear();
            try
            {
                action();
            }
            finally
            {
                GraphicsBackendRegistry.Clear();
                for (int i = 0; i < previous.Count; i++)
                {
                    GraphicsBackendRegistry.Register(previous[i]);
                }
            }
        }

        private static void PreserveRuntime(Action action)
        {
            IGraphicsBackend previousBackend = GraphicsRuntime.Backend;
            IGraphicsDevice previousDevice = GraphicsRuntime.Device;
            INativePlatform previousPlatform = GraphicsRuntime.Platform;
            try
            {
                action();
            }
            finally
            {
                GraphicsRuntime.SetActive(previousBackend, previousDevice, previousPlatform);
            }
        }

        /// <summary>
        ///     Verifies invalid registrations are ignored and duplicate ids replace existing entries.
        /// </summary>
        [Fact]
        public void Register_WithInvalidAndDuplicateBackends_UpdatesRegistryAndRaisesChanged()
        {
            WithRegistry(() =>
            {
                int changes = 0;
                Action handler = () => changes++;
                GraphicsBackendRegistry.Changed += handler;
                try
                {
                    GraphicsBackendRegistry.Register(null);
                    Mock<IGraphicsBackend> blank = Backend("   ", 1, true);
                    GraphicsBackendRegistry.Register(blank.Object);
                    Assert.Empty(GraphicsBackendRegistry.GetBackends());
                    Assert.Equal(0, changes);

                    Mock<IGraphicsBackend> original = Backend("alpha", 1, true);
                    Mock<IGraphicsBackend> replacement = Backend("ALPHA", 5, true);
                    GraphicsBackendRegistry.Register(original.Object);
                    Assert.Single(GraphicsBackendRegistry.GetBackends());
                    Assert.Equal(1, changes);

                    GraphicsBackendRegistry.Register(replacement.Object);
                    IReadOnlyList<IGraphicsBackend> backends = GraphicsBackendRegistry.GetBackends();
                    Assert.Single(backends);
                    Assert.Same(replacement.Object, backends[0]);
                    Assert.Same(replacement.Object, GraphicsBackendRegistry.Find(" alpha "));
                    Assert.Equal(2, changes);

                    GraphicsBackendRegistry.Clear();
                    Assert.Empty(GraphicsBackendRegistry.GetBackends());
                    Assert.Equal(3, changes);
                }
                finally
                {
                    GraphicsBackendRegistry.Changed -= handler;
                }
            });
        }

        /// <summary>
        ///     Verifies blank lookups return null without touching registrations.
        /// </summary>
        [Fact]
        public void Find_WithBlankOrMissingId_ReturnsNull()
        {
            WithRegistry(() =>
            {
                GraphicsBackendRegistry.Register(Backend("present", 1, true).Object);

                Assert.Null(GraphicsBackendRegistry.Find(null));
                Assert.Null(GraphicsBackendRegistry.Find(" "));
                Assert.Null(GraphicsBackendRegistry.Find("missing"));
            });
        }

        /// <summary>
        ///     Verifies unavailable preferred backends fall back and empty preferences select by priority.
        /// </summary>
        [Fact]
        public void Resolve_WithUnavailablePreferenceAndNoPreference_SelectsHighestPriorityAvailable()
        {
            WithRegistry(() =>
            {
                Mock<IGraphicsBackend> unavailable = Backend("off", 100, false, "driver missing");
                Mock<IGraphicsBackend> low = Backend("low", 5, true);
                Mock<IGraphicsBackend> high = Backend("high", 20, true);
                GraphicsBackendRegistry.Register(unavailable.Object);
                GraphicsBackendRegistry.Register(low.Object);
                GraphicsBackendRegistry.Register(high.Object);

                IGraphicsBackend selected = GraphicsBackendRegistry.Resolve(null, out string reason);
                Assert.Same(high.Object, selected);
                Assert.Equal("Using highest-priority available graphics backend.", reason);

                IGraphicsBackend fallback = GraphicsBackendRegistry.Resolve("  off ", out string fallbackReason);
                Assert.Same(high.Object, fallback);
                Assert.Contains("Preferred backend 'off' is unavailable (driver missing)", fallbackReason);
            });
        }

        /// <summary>
        ///     Verifies runtime active members are set by both overloads and cleared together.
        /// </summary>
        [Fact]
        public void GraphicsRuntime_SetActiveAndClear_ExposeAndResetActiveMembers()
        {
            PreserveRuntime(() =>
            {
                Mock<IGraphicsBackend> backend = Backend("runtime", 1, true);
                Mock<IGraphicsDevice> device = new Mock<IGraphicsDevice>();
                Mock<INativePlatform> platform = new Mock<INativePlatform>();

                GraphicsRuntime.SetActive(backend.Object, device.Object);
                Assert.Same(backend.Object, GraphicsRuntime.Backend);
                Assert.Same(device.Object, GraphicsRuntime.Device);
                Assert.Null(GraphicsRuntime.Platform);

                GraphicsRuntime.SetActive(backend.Object, device.Object, platform.Object);
                Assert.Same(backend.Object, GraphicsRuntime.Backend);
                Assert.Same(device.Object, GraphicsRuntime.Device);
                Assert.Same(platform.Object, GraphicsRuntime.Platform);

                GraphicsRuntime.Clear();
                Assert.Null(GraphicsRuntime.Backend);
                Assert.Null(GraphicsRuntime.Device);
                Assert.Null(GraphicsRuntime.Platform);
            });
        }
    }
}
