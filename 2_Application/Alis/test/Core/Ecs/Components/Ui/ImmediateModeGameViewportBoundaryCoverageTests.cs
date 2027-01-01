using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Test.Core.Ecs.Components.Ui
{
    /// <summary>
    ///     Covers viewport resolution boundary values of <see cref="ImmediateModeGame" />.
    /// </summary>
    public partial class ImmediateModeGameViewportBoundaryCoverageTests
    {
        private sealed partial class ZeroDesignGame : ImmediateModeGame
        {
            protected override float DesignWidth => 0f;

            protected override float DesignHeight => -10f;

            public UiViewport Resolve() => ResolveViewport();

            protected override void OnGameStart()
            {
            }

            protected override void UpdateGame(float deltaTime)
            {
            }

            protected override void DrawGame(UiBatch ui, UiViewport viewport)
            {
            }
        }

        /// <summary>
        ///     Verifies non-positive design dimensions fall back to viewport defaults.
        /// </summary>
        [Fact]
        public void ShouldFallBackToDefaultViewportForNonPositiveDesignDimensions()
        {
            ZeroDesignGame game = new ZeroDesignGame();

            UiViewport viewport = game.Resolve();

            Assert.Equal(1280, viewport.ViewportWidth);
            Assert.Equal(720, viewport.ViewportHeight);
            Assert.Equal(1280f, viewport.LogicalWidth, 4);
            Assert.Equal(720f, viewport.LogicalHeight, 4);
            Assert.Equal(1f, viewport.Scale, 4);
        }
    }
}
