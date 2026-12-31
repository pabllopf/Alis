using System;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Fluent.Components;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Test.Core.Ecs.Components.Ui
{
    /// <summary>
    ///     Covers the helper methods, default virtual hooks and delta-time clamping of
    ///     <see cref="ImmediateModeGame" />.
    /// </summary>
    public partial class ImmediateModeGameRemainingCoverageTests
    {
        private sealed partial class ProbeGame : ImmediateModeGame
        {
            public int DrawCount { get; private set; }
            public int UpdateCount { get; private set; }
            public int ExitCount { get; private set; }
            public float LastDelta { get; private set; }
            public UiViewport LastDrawViewport { get; private set; }

            protected override float DesignWidth => 800f;
            protected override float DesignHeight => 600f;

            public UiViewport Resolve() => ResolveViewport();
            public AudioSource CreateSource(string fileName, bool loop, float volume) => CreateAudioSource(fileName, loop, volume);
            public void PlayFromTest(string fileName, float volume = 100f) => PlaySound(fileName, volume);
            public Image LoadImageFromTest(string fileName) => TryLoadImage(fileName);

            protected override void OnGameStart()
            {
            }

            protected override void UpdateGame(float deltaTime)
            {
                UpdateCount++;
                LastDelta = deltaTime;
            }

            protected override void DrawGame(UiBatch ui, UiViewport viewport)
            {
                DrawCount++;
                LastDrawViewport = viewport;
            }

            protected override void OnGameExit() => ExitCount++;
        }

        private sealed partial class BareGame : ImmediateModeGame
        {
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
        ///     Verifies audio source creation and safe sound effect failure handling.
        /// </summary>
        [Fact]
        public void AudioHelpers_CreateConfiguredSourceAndIgnoreFailures()
        {
            Context context = new Context();
            ProbeGame game = new ProbeGame { Context = context };

            AudioSource source = game.CreateSource("clip.wav", true, 42f);
            Assert.Same(context, source.Context);
            Assert.Equal("clip.wav", source.NameFile);
            Assert.Equal(42f, source.Volume, 4);
            Assert.True(source.IsLooping);
            Assert.False(source.IsMute);
            Assert.False(source.PlayOnAwake);

            Assert.Null(Record.Exception(() => game.PlayFromTest("clip.wav")));
            Assert.Null(Record.Exception(() => game.PlayFromTest("   ")));
            Assert.Null(Record.Exception(() => game.PlayFromTest("missing-clip.wav")));

            game.Context = null;
            Assert.Null(Record.Exception(() => game.PlayFromTest("clip.wav")));
        }

        /// <summary>
        ///     Verifies image helper returns null for invalid names and missing resources.
        /// </summary>
        [Fact]
        public void TryLoadImage_WithInvalidOrMissingResource_ReturnsNull()
        {
            ProbeGame game = new ProbeGame();

            Assert.Null(game.LoadImageFromTest(null));
            Assert.Null(game.LoadImageFromTest(string.Empty));
            Assert.Null(game.LoadImageFromTest("   "));
            Assert.Null(game.LoadImageFromTest("alis-missing-image-" + Guid.NewGuid().ToString("N") + ".png"));
        }

        /// <summary>
        ///     Verifies viewport resolution uses design overrides when no graphic manager is available.
        /// </summary>
        [Fact]
        public void ResolveViewport_WithoutContext_UsesOverriddenDesignDimensions()
        {
            ProbeGame game = new ProbeGame();

            UiViewport viewport = game.Resolve();

            Assert.Equal(800, viewport.ViewportWidth);
            Assert.Equal(600, viewport.ViewportHeight);
            Assert.Equal(800f, viewport.LogicalWidth, 4);
            Assert.Equal(600f, viewport.LogicalHeight, 4);
            Assert.Equal(1f, viewport.Scale, 4);
            Assert.Equal(0f, viewport.OffsetX, 4);
            Assert.Equal(0f, viewport.OffsetY, 4);
        }

        /// <summary>
        ///     Verifies update without context clamps negative deltas to zero and skips drawing.
        /// </summary>
        [Fact]
        public void Update_WithoutContext_ClampsNegativeDeltaAndSkipsDrawing()
        {
            ProbeGame game = new ProbeGame();
            IOnUpdate update = game;

            update.OnUpdate(default(GameObject));

            Assert.Equal(1, game.UpdateCount);
            Assert.Equal(0f, game.LastDelta, 4);
            Assert.Equal(0, game.DrawCount);

            Context context = new Context();
            context.TimeManager.DeltaTime = -2f;
            game.Context = context;
            update.OnUpdate(default(GameObject));

            Assert.Equal(0f, game.LastDelta, 4);
            Assert.Equal(2, game.UpdateCount);
            Assert.Equal(1, game.DrawCount);

            context.TimeManager.DeltaTime = 0.05f;
            update.OnUpdate(default(GameObject));

            Assert.Equal(0.05f, game.LastDelta, 4);
            Assert.Equal(3, game.UpdateCount);
            Assert.Equal(2, game.DrawCount);
        }

        /// <summary>
        ///     Verifies base key and exit hooks are safe no-ops and exit dispatch reaches the override.
        /// </summary>
        [Fact]
        public void BaseHooks_AreSafeNoOps_AndExitDispatchesToOverride()
        {
            KeyEventInfo info = new KeyEventInfo(ConsoleKey.A, DateTime.UtcNow, TimeSpan.Zero);
            BareGame bare = new BareGame();
            Assert.Null(Record.Exception(() => ((IOnPressKey) bare).OnPressKey(info)));
            Assert.Null(Record.Exception(() => ((IOnHoldKey) bare).OnHoldKey(info)));
            Assert.Null(Record.Exception(() => ((IOnReleaseKey) bare).OnReleaseKey(info)));
            Assert.Null(Record.Exception(() => ((IOnExit) bare).OnExit(default(GameObject))));

            ProbeGame probe = new ProbeGame();
            ((IOnExit) probe).OnExit(default(GameObject));
            Assert.Equal(1, probe.ExitCount);
        }
    }
}
