using System;
using System.Collections.Generic;
using Alis.Core.Graphic.Backends;
using Moq;
using Xunit;

namespace Alis.Core.Graphic.Test.Backends
{
    /// <summary>
    ///     Covers preference resolution, priority ordering, fallback logging and cleanup behavior
    ///     of <see cref="GraphicsBackendSelector" /> using fake backend interfaces.
    /// </summary>
    public class GraphicsBackendSelectorCoverageTests
    {
        private static Mock<IGraphicsBackend> Backend(
            string id, int priority, bool available, Func<IGraphicsSession> createSession)
        {
            Mock<IGraphicsBackend> mock = new Mock<IGraphicsBackend>();
            mock.SetupGet(b => b.Id).Returns(id);
            mock.SetupGet(b => b.DisplayName).Returns("Display " + id);
            mock.SetupGet(b => b.Priority).Returns(priority);
            mock.SetupGet(b => b.IsAvailable).Returns(available);
            mock.SetupGet(b => b.StatusMessage).Returns("status-" + id);
            mock.Setup(b => b.CreateSession()).Returns(createSession);
            return mock;
        }

        private static Mock<IGraphicsSession> SuccessfulSession()
        {
            Mock<IGraphicsSession> session = new Mock<IGraphicsSession>();
            session.Setup(s => s.Initialize(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>())).Returns(true);
            return session;
        }

        private static void WithRegistry(string environmentValue, Action action)
        {
            string previousEnvironment = Environment.GetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable);
            IReadOnlyList<IGraphicsBackend> previous = GraphicsBackendRegistry.GetBackends();
            try
            {
                Environment.SetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable, environmentValue);
                GraphicsBackendRegistry.Clear();
                action();
            }
            finally
            {
                Environment.SetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable, previousEnvironment);
                GraphicsBackendRegistry.Clear();
                for (int i = 0; i < previous.Count; i++)
                {
                    GraphicsBackendRegistry.Register(previous[i]);
                }
            }
        }

        /// <summary>
        ///     Verifies the environment override is trimmed before being returned.
        /// </summary>
        [Fact]
        public void GetPreferredBackendId_WithEnvironmentOverride_ReturnsTrimmedValue()
        {
            string previous = Environment.GetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable);
            try
            {
                Environment.SetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable, "  env-backend  ");
                Assert.Equal("env-backend", GraphicsBackendSelector.GetPreferredBackendId());
            }
            finally
            {
                Environment.SetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable, previous);
            }
        }

        /// <summary>
        ///     Verifies an available preferred backend is selected once even when also registered.
        /// </summary>
        [Fact]
        public void CreatePreferredSession_WithPreferredBackend_UsesItAndSkipsDuplicateRegistration()
        {
            WithRegistry("custom", () =>
            {
                Mock<IGraphicsSession> session = SuccessfulSession();
                Mock<IGraphicsBackend> preferred = Backend("custom", 2, true, () => session.Object);
                Mock<IGraphicsBackend> higher = Backend("other", 10, true, () => null);
                GraphicsBackendRegistry.Register(preferred.Object);
                GraphicsBackendRegistry.Register(higher.Object);

                IGraphicsSession result = GraphicsBackendSelector.CreatePreferredSession(320, 200, "title", out string message);

                Assert.Same(session.Object, result);
                Assert.Contains("Selected Display custom (custom)", message);
                Assert.Contains("Active backend: Display custom (custom).", message);
                preferred.Verify(b => b.CreateSession(), Times.Once);
                higher.Verify(b => b.CreateSession(), Times.Never);
                session.Verify(s => s.Initialize(320, 200, "title"), Times.Once);
                session.Verify(s => s.Dispose(), Times.Never);
            });
        }

        /// <summary>
        ///     Verifies missing preferred backends fall back in priority order, skipping unavailable
        ///     backends and logging initialization failures and exceptions.
        /// </summary>
        [Fact]
        public void CreatePreferredSession_WithMissingPreference_FallsBackByPriorityAndLogsFailures()
        {
            WithRegistry("missing", () =>
            {
                Mock<IGraphicsSession> failingInitialize = new Mock<IGraphicsSession>();
                failingInitialize.Setup(s => s.Initialize(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>())).Returns(false);
                Mock<IGraphicsBackend> high = Backend("high", 100, true, () => failingInitialize.Object);
                Mock<IGraphicsBackend> throws = Backend("throws", 50, true, () => throw new InvalidOperationException("boom"));
                Mock<IGraphicsBackend> unavailable = Backend("unavailable", 200, false, () => null);
                Mock<IGraphicsSession> success = SuccessfulSession();
                Mock<IGraphicsBackend> low = Backend("low", 1, true, () => success.Object);

                GraphicsBackendRegistry.Register(high.Object);
                GraphicsBackendRegistry.Register(throws.Object);
                GraphicsBackendRegistry.Register(unavailable.Object);
                GraphicsBackendRegistry.Register(low.Object);

                IGraphicsSession result = GraphicsBackendSelector.CreatePreferredSession(800, 600, "window", out string message);

                Assert.Same(success.Object, result);
                Assert.Contains("Preferred backend 'missing' is not installed; using fallback.", message);
                Assert.Contains("Backend 'high' failed to initialize.", message);
                Assert.Contains("Backend 'throws' failed: boom.", message);
                Assert.Contains("Active backend: Display low (low).", message);
                failingInitialize.Verify(s => s.Dispose(), Times.Once);
                unavailable.Verify(b => b.CreateSession(), Times.Never);
                throws.Verify(b => b.CreateSession(), Times.Once);
            });
        }

        /// <summary>
        ///     Verifies all-failure fallback returns null, logs null sessions and ignores cleanup failures.
        /// </summary>
        [Fact]
        public void CreatePreferredSession_WhenEveryFallbackFails_ReturnsNullAndIgnoresCleanupErrors()
        {
            WithRegistry("ghost", () =>
            {
                Mock<IGraphicsSession> failing = new Mock<IGraphicsSession>();
                failing.Setup(s => s.Initialize(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>())).Returns(false);
                failing.Setup(s => s.Dispose()).Throws(new InvalidOperationException("dispose failed"));
                Mock<IGraphicsBackend> first = Backend("first", 10, true, () => failing.Object);
                Mock<IGraphicsBackend> second = Backend("second", 5, true, () => null);
                GraphicsBackendRegistry.Register(first.Object);
                GraphicsBackendRegistry.Register(second.Object);

                IGraphicsSession result = GraphicsBackendSelector.CreatePreferredSession(1, 1, "t", out string message);

                Assert.Null(result);
                Assert.Contains("Preferred backend 'ghost' is not installed; using fallback.", message);
                Assert.Contains("Backend 'first' failed to initialize.", message);
                Assert.Contains("Backend 'second' failed to initialize.", message);
                failing.Verify(s => s.Dispose(), Times.Once);
                second.Verify(b => b.CreateSession(), Times.Once);
            });
        }
    }
}
