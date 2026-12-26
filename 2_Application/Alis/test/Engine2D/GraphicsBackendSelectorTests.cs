using Alis.Core.Graphic.Backends;
using Xunit;

namespace Alis.Test.Engine2D
{
    /// <summary>Tests for generic backend selector preference persistence and honest missing-backend fallback.</summary>
    public class GraphicsBackendSelectorTests
    {
        [Fact]
        public void PreferredBackend_RoundTripsAndRestoresEmptyPreference()
        {
            string previous = GraphicsBackendSelector.GetPreferredBackendId();
            try
            {
                GraphicsBackendSelector.SetPreferredBackendId("  custom-backend  ");
                Assert.Equal("custom-backend", GraphicsBackendSelector.GetPreferredBackendId());
                GraphicsBackendSelector.SetPreferredBackendId(string.Empty);
                Assert.Equal(string.Empty, GraphicsBackendSelector.GetPreferredBackendId());
                string message;
                IGraphicsSession session = GraphicsBackendSelector.CreatePreferredSession(64, 64, "test", out message);
                Assert.Null(session);
                Assert.False(string.IsNullOrWhiteSpace(message));
            }
            finally
            {
                GraphicsBackendSelector.SetPreferredBackendId(previous);
            }
        }
    }
}
