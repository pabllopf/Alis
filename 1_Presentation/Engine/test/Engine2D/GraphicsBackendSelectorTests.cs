using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for generic backend selector preference persistence and honest missing-backend fallback.</summary>
    public class GraphicsBackendSelectorTests
    {
        /// <summary>
        /// Tests that preferred backend round trips and restores empty preference
        /// </summary>
        [Fact]
        public void PreferredBackend_RoundTripsAndRestoresEmptyPreference()
        {
            string previous = GraphicsBackendSelector.GetPreferredBackendId();
            System.Collections.Generic.IReadOnlyList<IGraphicsBackend> registered =
                GraphicsBackendRegistry.GetBackends();
            try
            {
                GraphicsBackendSelector.SetPreferredBackendId("  custom-backend  ");
                Assert.Equal("custom-backend", GraphicsBackendSelector.GetPreferredBackendId());
                GraphicsBackendSelector.SetPreferredBackendId(string.Empty);
                Assert.Equal(string.Empty, GraphicsBackendSelector.GetPreferredBackendId());

                // Avoid creating a real native window in a unit test: with no registered modules the
                // selector must report the missing backend instead of falling back to an OS backend.
                GraphicsBackendRegistry.Clear();
                string message;
                IGraphicsSession session = GraphicsBackendSelector.CreatePreferredSession(64, 64, "test", out message);
                Assert.Null(session);
                Assert.False(string.IsNullOrWhiteSpace(message));
            }
            finally
            {
                GraphicsBackendSelector.SetPreferredBackendId(previous);
                GraphicsBackendRegistry.Clear();
                for (int i = 0; i < registered.Count; i++)
                {
                    GraphicsBackendRegistry.Register(registered[i]);
                }
            }
        }
    }
}
