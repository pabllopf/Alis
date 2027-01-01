using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Configuration.General;
using Alis.Core.Ecs.Systems.Configuration.Graphic;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Scope
{
    /// <summary>
    ///     Covers target frame cap clamping and cancelled startup splash handling in <see cref="ContextHandler" />.
    /// </summary>
    public class ContextHandlerTargetFramesAndSplashCancelCoverageTests
    {
        /// <summary>
        ///     Verifies frame durations are clamped when the target frame rate exceeds one thousand FPS.
        /// </summary>
        [Fact]
        public void ResolveTargetFrameDuration_AboveThousandFps_ClampsToThousandFps()
        {
            double exact = ContextHandler.ResolveTargetFrameDuration(1000.0);
            double clamped = ContextHandler.ResolveTargetFrameDuration(5000.0);

            Assert.Equal(0.001, exact, 12);
            Assert.Equal(0.001, clamped, 12);
        }

        /// <summary>
        ///     Verifies a splash frame that requests cancellation completes the splash phase and continues the run.
        /// </summary>
        [Fact]
        public void Run_WhenSplashFrameReturnsFalse_CompletesSplashAndRunsGameplayFrame()
        {
            Setting setting = new Setting
            {
                General = new GeneralSetting { ShowAlisBanner = true, AlisBannerDuration = 10f },
                Graphic = new GraphicSetting { TargetFrames = 0.0, PreviewMode = false }
            };
            Context context = new Context(setting);
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene();
            context.SceneManager.AddScene(scene);
            context.SceneManager.CurrentWorld = scene;
            CancellingSplashGraphicManager manager = new CancellingSplashGraphicManager(context);
            int index = context.InternalRuntime.runtimes.FindIndex(item => item is GraphicManager);
            context.InternalRuntime.runtimes[index] = manager;
            context.InternalRuntime._cachedItems[typeof(GraphicManager)] = manager;
            ContextHandler handler = new ContextHandler(context);

            handler.Run();

            Assert.Equal(1, manager.SplashFrameCount);
            Assert.Equal(1, manager.DrawCount);
            Assert.False(context.IsRunning);
        }

        /// <summary>
        ///     Graphic manager fake that cancels splash presentation on its first request.
        /// </summary>
        private sealed class CancellingSplashGraphicManager : GraphicManager
        {
            /// <summary>
            ///     Initializes a new instance of the <see cref="CancellingSplashGraphicManager" /> class.
            /// </summary>
            /// <param name="context">Owning context.</param>
            public CancellingSplashGraphicManager(Context context) : base(context)
            {
            }

            /// <summary>
            ///     Gets the number of splash frames requested.
            /// </summary>
            public int SplashFrameCount { get; private set; }

            /// <summary>
            ///     Gets the number of gameplay draw calls.
            /// </summary>
            public int DrawCount { get; private set; }

            /// <summary>
            ///     Allows splash presentation in the fake manager.
            /// </summary>
            internal override bool CanPresentSplash => true;

            /// <summary>
            ///     Skips native initialization.
            /// </summary>
            public override void OnInit()
            {
            }

            /// <summary>
            ///     Requests the splash to finish immediately.
            /// </summary>
            /// <param name="elapsedSeconds">Elapsed splash seconds.</param>
            /// <param name="durationSeconds">Configured splash duration.</param>
            /// <returns>Always false to cancel the splash phase.</returns>
            internal override bool PresentSplashFrame(float elapsedSeconds, float durationSeconds)
            {
                SplashFrameCount++;
                return false;
            }

            /// <summary>
            ///     Exits after the first gameplay frame.
            /// </summary>
            public override void OnDraw()
            {
                DrawCount++;
                Context.Exit();
            }
        }
    }
}
