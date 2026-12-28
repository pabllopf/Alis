#if IOS
using System;
using System.Reflection;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.Platforms.Ios;
using CoreGraphics;
using Foundation;
using GLKit;
using OpenGLES;
using UIKit;

namespace Alis.Core.Ecs.Platforms.Ios
{
    /// <summary>UIKit application delegate hosting the Alis game in a GLKView.</summary>
    [Register("AlisIosAppDelegate")]
    public class AlisIosAppDelegate : UIApplicationDelegate
    {
        /// <summary>The application window.</summary>
        public UIWindow Window { get; private set; }

        /// <inheritdoc />
        public override bool FinishedLaunching(UIApplication application, NSDictionary launchOptions)
        {
            Window = new UIWindow(UIScreen.MainScreen.Bounds);
            Window.RootViewController = new AlisIosGameViewController(RunGame);
            Window.MakeKeyAndVisible();
            return true;
        }

        /// <summary>Starts the entry point of the compiled game/sample assembly.</summary>
        protected virtual void RunGame()
        {
            InvokeProgramMain(GetType().Assembly);
        }

        private static void InvokeProgramMain(Assembly assembly)
        {
            if (assembly == null)
            {
                return;
            }

            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                types = exception.Types;
            }

            for (int i = 0; i < types.Length; i++)
            {
                Type type = types[i];
                if (type == null || IsHostType(type))
                {
                    continue;
                }

                MethodInfo main = type.GetMethod("Main", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new[] { typeof(string[]) }, null);
                if (main == null)
                {
                    main = type.GetMethod("Main", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                        null, Type.EmptyTypes, null);
                }

                if (main == null)
                {
                    continue;
                }

                object[] arguments = main.GetParameters().Length == 0 ? null : new object[] { Array.Empty<string>() };
                main.Invoke(null, arguments);
                return;
            }
        }

        private static bool IsHostType(Type type)
        {
            string ns = type.Namespace ?? string.Empty;
            return ns == "Alis.Mobile.Host" ||
                   ns.StartsWith("Alis.Core.Ecs.Platforms", StringComparison.Ordinal) ||
                   ns.StartsWith("Alis.Core.Graphic.Platforms", StringComparison.Ordinal);
        }
    }

    /// <summary>GLKViewController that owns the GLKView-based game surface.</summary>
    [Register("AlisIosGameViewController")]
    public sealed class AlisIosGameViewController : GLKViewController
    {
        private readonly AlisIosGameView _gameView;

        /// <summary>Creates the controller and GLES3 game view.</summary>
        public AlisIosGameViewController(Action runGame)
        {
            _gameView = new AlisIosGameView(UIScreen.MainScreen.Bounds, runGame);
            _gameView.DrawInRect += (_, _) => _gameView.RenderFrame();
            View = _gameView;
            PreferredFramesPerSecond = 60;
            Paused = false;
        }

        /// <inheritdoc />
        [Export("update")]
        public override void Update()
        {
            _gameView.SetNeedsDisplay();
        }
    }

    /// <summary>GLKView that drives the engine one frame per draw callback.</summary>
    [Register("AlisIosGameView")]
    public sealed class AlisIosGameView : GLKView
    {
        private readonly Action _runGame;
        private bool _started;

        /// <summary>Creates the game view and GLES3 context.</summary>
        public AlisIosGameView(CGRect frame, Action runGame) : base(frame)
        {
            _runGame = runGame;
            EAGLContext gameContext = new EAGLContext(EAGLRenderingAPI.OpenGLES3);
            Context = gameContext;
            IosNativePlatform.SetCurrentContext(gameContext);
            DrawableColorFormat = GLKViewDrawableColorFormat.RGBA8888;
            DrawableDepthFormat = GLKViewDrawableDepthFormat.Format24;
            DrawableStencilFormat = GLKViewDrawableStencilFormat.Format8;
            MultipleTouchEnabled = true;
            UserInteractionEnabled = true;
            Opaque = true;
        }

        /// <summary>Runs one engine frame from the GLKView draw callback.</summary>
        public void RenderFrame()
        {
            if (!_started)
            {
                _started = true;
                Gl.WebGLMode = true;
                EAGLContext.SetCurrentContext(Context);
                IosNativePlatform.SetCurrentContext(Context);
                _runGame?.Invoke();
                int width = (int) Math.Max(1, Bounds.Width * ContentScaleFactor);
                int height = (int) Math.Max(1, Bounds.Height * ContentScaleFactor);
                IosNativePlatform.Current?.UpdateSize(width, height);
            }

            if (IosNativePlatform.Current != null)
            {
                EAGLContext.SetCurrentContext(Context);
                ContextHandler.StepMobileFrame();
            }
        }

        /// <inheritdoc />
        public override void TouchesBegan(NSSet touches, UIEvent evt)
        {
            base.TouchesBegan(touches, evt);
            ForwardTouches(touches, 0);
        }

        /// <inheritdoc />
        public override void TouchesMoved(NSSet touches, UIEvent evt)
        {
            base.TouchesMoved(touches, evt);
            ForwardTouches(touches, 1);
        }

        /// <inheritdoc />
        public override void TouchesEnded(NSSet touches, UIEvent evt)
        {
            base.TouchesEnded(touches, evt);
            ForwardTouches(touches, 2);
        }

        /// <inheritdoc />
        public override void TouchesCancelled(NSSet touches, UIEvent evt)
        {
            base.TouchesCancelled(touches, evt);
            ForwardTouches(touches, 3);
        }

        private void ForwardTouches(NSSet touches, int action)
        {
            IosNativePlatform current = IosNativePlatform.Current;
            if (current == null || touches == null)
            {
                return;
            }

            foreach (UITouch touch in touches)
            {
                CGPoint point = touch.LocationInView(this);
                int id = touch.GetHashCode() & 0x7fffffff;
                current.HandleTouch(id, action, (float)(point.X * ContentScaleFactor), (float)(point.Y * ContentScaleFactor));
            }
        }
    }
}
#endif
