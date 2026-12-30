#if ANDROID
using System;
using System.Reflection;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.Platforms.Android;
using Android.App;
using Android.Content;
using Android.Opengl;
using Android.OS;
using Android.Runtime;
using Android.Views;

namespace Alis.Core.Ecs.Platforms.Android
{
    /// <summary>Base Android activity that hosts a GLES3 view and runs the Alis game loop.</summary>
    public abstract class AlisAndroidActivity : Activity
    {
        /// <summary>The active game view.</summary>
        protected AlisAndroidGameView GameView { get; private set; }

        /// <inheritdoc />
        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            RequestWindowFeature(WindowFeatures.NoTitle);
            Window.SetFlags(WindowManagerFlags.Fullscreen, WindowManagerFlags.Fullscreen);
            Window.AddFlags(WindowManagerFlags.KeepScreenOn);
            GameView = new AlisAndroidGameView(this, RunGame);
            SetContentView(GameView);
        }

        private static int BuildVersionSafe() => (int) global::Android.OS.Build.VERSION.SdkInt;

        /// <inheritdoc />
        protected override void OnResume()
        {
            base.OnResume();
            GameView?.OnResume();
        }

        /// <inheritdoc />
        protected override void OnPause()
        {
            GameView?.OnPause();
            base.OnPause();
        }

        /// <inheritdoc />
        protected override void OnDestroy()
        {
            GameView?.DestroyGame();
            base.OnDestroy();
        }

        /// <inheritdoc />
        public override void OnBackPressed()
        {
            AndroidNativePlatform current = AndroidNativePlatform.Current;
            if (current != null)
            {
                current.HandleKeyDown(ConsoleKey.Escape);
                current.HandleKeyUp(ConsoleKey.Escape);
                return;
            }

            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                Finish();
                return;
            }

            base.OnBackPressed();
        }

        /// <summary>Starts the entry point of the compiled game/sample assembly.</summary>
        protected virtual void RunGame()
        {
            InvokeProgramMain(GetType().Assembly);
        }

        internal static void InvokeProgramMain(Assembly assembly)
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

    /// <summary>GLSurfaceView hosting the engine's OpenGL ES frame loop.</summary>
    public sealed class AlisAndroidGameView : GLSurfaceView, GLSurfaceView.IRenderer
    {
        private readonly Action _runGame;
        private bool _started;

        /// <summary>Creates the game view and GLES3 renderer.</summary>
        public AlisAndroidGameView(Context context, Action runGame) : base(context)
        {
            _runGame = runGame;
            SetEGLContextClientVersion(3);
            PreserveEGLContextOnPause = true;
            SetRenderer(this);
            RenderMode = Rendermode.Continuously;
            Focusable = true;
            FocusableInTouchMode = true;
            RequestFocus();
        }

        /// <inheritdoc />
        public void OnSurfaceCreated(Javax.Microedition.Khronos.Opengles.IGL10 gl, Javax.Microedition.Khronos.Egl.EGLConfig config)
        {
            Gl.WebGLMode = true;
            if (!_started)
            {
                _started = true;
                _runGame?.Invoke();
            }
        }

        /// <inheritdoc />
        public void OnSurfaceChanged(Javax.Microedition.Khronos.Opengles.IGL10 gl, int width, int height)
        {
            AndroidNativePlatform.Current?.UpdateSize(width, height);
        }

        /// <inheritdoc />
        public void OnDrawFrame(Javax.Microedition.Khronos.Opengles.IGL10 gl)
        {
            AndroidNativePlatform current = AndroidNativePlatform.Current;
            if (current != null)
            {
                Alis.Core.Ecs.Systems.Scope.ContextHandler.StepMobileFrame();
            }
        }

        /// <inheritdoc />
        public override bool OnTouchEvent(MotionEvent e)
        {
            AndroidNativePlatform current = AndroidNativePlatform.Current;
            if (current == null || e == null)
            {
                return true;
            }

            int action = (int) e.ActionMasked;
            int pointerIndex = e.ActionIndex;
            int pointerId = e.GetPointerId(pointerIndex);
            switch (action)
            {
                case (int) MotionEventActions.Down:
                case (int) MotionEventActions.PointerDown:
                    current.HandleTouch(pointerId, 0, e.GetX(pointerIndex), e.GetY(pointerIndex));
                    break;
                case (int) MotionEventActions.Move:
                    for (int i = 0; i < e.PointerCount; i++)
                    {
                        current.HandleTouch(e.GetPointerId(i), 1, e.GetX(i), e.GetY(i));
                    }

                    break;
                case (int) MotionEventActions.Up:
                case (int) MotionEventActions.PointerUp:
                    current.HandleTouch(pointerId, 2, e.GetX(pointerIndex), e.GetY(pointerIndex));
                    break;
                case (int) MotionEventActions.Cancel:
                    current.HandleTouch(pointerId, 3, e.GetX(pointerIndex), e.GetY(pointerIndex));
                    break;
            }

            return true;
        }

        /// <inheritdoc />
        public override bool DispatchKeyEvent(KeyEvent e)
        {
            AndroidNativePlatform current = AndroidNativePlatform.Current;
            if (current != null && e != null)
            {
                ConsoleKey? key = MapKey(e.KeyCode);
                if (key.HasValue)
                {
                    if (e.Action == KeyEventActions.Down)
                    {
                        current.HandleKeyDown(key.Value);
                    }
                    else if (e.Action == KeyEventActions.Up)
                    {
                        current.HandleKeyUp(key.Value);
                    }

                    return true;
                }
            }

            return base.DispatchKeyEvent(e);
        }

        /// <summary>Releases the native platform when the activity is destroyed.</summary>
        public void DestroyGame()
        {
            AndroidNativePlatform.Current?.Cleanup();
        }

        private static ConsoleKey? MapKey(Keycode code)
        {
            switch (code)
            {
                case Keycode.Back: return ConsoleKey.Escape;
                case Keycode.Enter: return ConsoleKey.Enter;
                case Keycode.DpadCenter: return ConsoleKey.Enter;
                case Keycode.Space: return ConsoleKey.Spacebar;
                case Keycode.DpadLeft: return ConsoleKey.LeftArrow;
                case Keycode.DpadRight: return ConsoleKey.RightArrow;
                case Keycode.DpadUp: return ConsoleKey.UpArrow;
                case Keycode.DpadDown: return ConsoleKey.DownArrow;
                default: return null;
            }
        }
    }
}
#endif
