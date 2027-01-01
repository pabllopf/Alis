using System.Reflection;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Configuration.General;
using Alis.Core.Ecs.Systems.Configuration.Graphic;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Scope
{
    /// <summary>
    ///     Covers remaining startup splash branches of <see cref="ContextHandler" />.
    /// </summary>
    public class ContextHandlerRemediationTests
    {
        /// <summary>
        ///     Verifies the splash phase completes when the configured duration elapses.
        /// </summary>
        [Fact]
        public void Run_WithShortSplashDuration_CompletesSplashByDuration()
        {
            Setting setting = new Setting
            {
                General = new GeneralSetting { ShowAlisBanner = true, AlisBannerDuration = 0.0001f },
                Graphic = new GraphicSetting { TargetFrames = 0.0, PreviewMode = false }
            };
            Context context = new Context(setting);
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene();
            context.SceneManager.AddScene(scene);
            context.SceneManager.CurrentWorld = scene;
            ExpiringSplashGraphicManager manager = new ExpiringSplashGraphicManager(context);
            int index = context.InternalRuntime.runtimes.FindIndex(item => item is GraphicManager);
            context.InternalRuntime.runtimes[index] = manager;
            context.InternalRuntime._cachedItems[typeof(GraphicManager)] = manager;
            ContextHandler handler = new ContextHandler(context);

            handler.Run();

            Assert.True(manager.SplashFrameCount > 0);
            Assert.False(context.IsRunning);
        }

        /// <summary>
        ///     Verifies the advance splash helper returns immediately once the splash already completed.
        /// </summary>
        [Fact]
        public void AdvanceStartupSplash_WhenCompleted_ReturnsTrue()
        {
            Context context = new Context(new Setting());
            ContextHandler handler = new ContextHandler(context);
            FieldInfo completedField = typeof(ContextHandler).GetField("_startupSplashCompleted",
                BindingFlags.NonPublic | BindingFlags.Instance)!;
            MethodInfo advanceMethod = typeof(ContextHandler).GetMethod("AdvanceStartupSplash",
                BindingFlags.NonPublic | BindingFlags.Instance)!;
            completedField.SetValue(handler, true);

            object result = advanceMethod.Invoke(handler, null)!;

            Assert.Equal(true, result);
        }

        /// <summary>
        ///     Graphic manager fake that keeps presenting splash frames until the duration expires and
        ///     exits as soon as gameplay drawing starts.
        /// </summary>
        private sealed class ExpiringSplashGraphicManager : GraphicManager
        {
            /// <summary>
            ///     Initializes a new instance of the <see cref="ExpiringSplashGraphicManager" /> class.
            /// </summary>
            /// <param name="context">Owning context.</param>
            public ExpiringSplashGraphicManager(Context context) : base(context)
            {
            }

            /// <summary>
            ///     Gets the number of splash frames presented.
            /// </summary>
            public int SplashFrameCount { get; private set; }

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
            ///     Keeps requesting splash frames until the context handler's duration expires.
            /// </summary>
            /// <param name="elapsedSeconds">Elapsed splash seconds.</param>
            /// <param name="durationSeconds">Configured splash duration.</param>
            /// <returns>Always true so the splash completes only by elapsed time.</returns>
            internal override bool PresentSplashFrame(float elapsedSeconds, float durationSeconds)
            {
                SplashFrameCount++;
                return true;
            }

            /// <summary>
            ///     Exits after the first gameplay frame.
            /// </summary>
            public override void OnDraw()
            {
                Context.Exit();
            }
        }
    }
}
