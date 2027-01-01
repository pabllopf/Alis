using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Configuration.General;
using Alis.Core.Ecs.Systems.Configuration.Graphic;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Alis.Core.Graphic.OpenGL.Enums;
using Alis.Core.Graphic.Platforms;
using Alis.Core.Graphic.Platforms.Web;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>
    ///     Covers remaining WebAssembly, splash presentation and availability branches of
    ///     <see cref="GraphicManager" />.
    /// </summary>
    public sealed class GraphicManagerRemediationTests : IDisposable
    {
        /// <summary>
        ///     The fake clear color delegate reference.
        /// </summary>
        private static readonly ClearColor FakeClearColorDelegate = FakeClearColor;

        /// <summary>
        ///     The fake clear delegate reference.
        /// </summary>
        private static readonly Clear FakeClearDelegate = FakeClear;

        /// <summary>
        ///     The saved OpenGL resolver field value.
        /// </summary>
        private readonly object _savedGl;

        /// <summary>
        ///     The saved WebGL mode.
        /// </summary>
        private readonly bool _savedWebGlMode;

        /// <summary>
        ///     Initializes a new instance of the <see cref="GraphicManagerRemediationTests" /> class.
        /// </summary>
        public GraphicManagerRemediationTests()
        {
            _savedGl = typeof(Gl).GetField("_getProcAddress", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null);
            _savedWebGlMode = Gl.WebGLMode;
        }

        /// <summary>
        ///     Restores the OpenGL resolver and WebGL mode after the test.
        /// </summary>
        public void Dispose()
        {
            typeof(Gl).GetField("_getProcAddress", BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, _savedGl);
            Gl.WebGLMode = _savedWebGlMode;
        }

        /// <summary>
        ///     Verifies WebAssembly initialization records the restore serial and drawing handles both
        ///     unchanged and changed restore serials.
        /// </summary>
        [Fact]
        public void OnInitAndOnDraw_WithWebAssemblyPlatform_CoversContextBranches()
        {
            BrowserWebAssemblyPlatform platform = new BrowserWebAssemblyPlatform
            {
                ProcAddressResolver = FakeProcAddress,
                PollResult = true
            };
            Context context = CreateContext(true, 3f, false);
            TestGraphicManager manager = new TestGraphicManager(context, platform);
            SetField(manager, "_lastWebGLRestoreSerial", 5);

            manager.OnInit();

            Assert.Equal(WebAssemblyPlatform.WebGLContextRestoreSerial, GetField<int>(manager, "_lastWebGLRestoreSerial"));
            manager.glErrorProvider = () => 0;

            manager.OnDraw();
            Assert.True(context.IsRunning);

            SetField(manager, "_lastWebGLRestoreSerial", -1);
            manager.OnDraw();
            Assert.Equal(WebAssemblyPlatform.WebGLContextRestoreSerial, GetField<int>(manager, "_lastWebGLRestoreSerial"));
            Assert.True(context.IsRunning);
            Assert.Equal(2, platform.SwapBuffersCount);
        }

        /// <summary>
        ///     Verifies all availability combinations of the splash presentation property.
        /// </summary>
        [Fact]
        public void CanPresentSplash_EvaluatesPlatformContextAndPreviewBranches()
        {
            GraphicManager noPlatform = new GraphicManager(new Context(new Setting()));
            Assert.False(noPlatform.CanPresentSplash);

            GraphicManager active = new GraphicManager(CreateContext(true, 3f, false));
            SetField(active, "platform", new FakeNativePlatform());
            Assert.True(active.CanPresentSplash);

            GraphicManager preview = new GraphicManager(CreateContext(true, 3f, true));
            SetField(preview, "platform", new FakeNativePlatform());
            Assert.False(preview.CanPresentSplash);

            GraphicManager noContext = (GraphicManager) RuntimeHelpers.GetUninitializedObject(typeof(GraphicManager));
            SetField(noContext, "platform", new FakeNativePlatform());
            Assert.False(noContext.CanPresentSplash);
        }

        /// <summary>
        ///     Verifies presenting a splash without a native platform returns false.
        /// </summary>
        [Fact]
        public void PresentSplashFrame_WithoutPlatform_ReturnsFalse()
        {
            GraphicManager manager = new GraphicManager(new Context(new Setting()));

            bool result = manager.PresentSplashFrame(1f, 3f);

            Assert.False(result);
        }

        /// <summary>
        ///     Verifies a closed window exits the context and returns false during splash presentation.
        /// </summary>
        [Fact]
        public void PresentSplashFrame_WhenPollReturnsFalse_ExitsContextAndReturnsFalse()
        {
            FakeNativePlatform platform = new FakeNativePlatform
            {
                PollResult = false,
                ProcAddressResolver = FakeProcAddress
            };
            Context context = CreateContext(true, 3f, false);
            TestGraphicManager manager = new TestGraphicManager(context, platform);
            manager.OnInit();

            bool result = manager.PresentSplashFrame(1f, 3f);

            Assert.False(result);
            Assert.False(context.IsRunning);
        }

        /// <summary>
        ///     Verifies poll exceptions keep the window running and an empty splash batch still swaps.
        /// </summary>
        [Fact]
        public void PresentSplashFrame_WhenPollThrowsAndBannerDisabled_PresentsEmptyFrame()
        {
            FakeNativePlatform platform = new FakeNativePlatform
            {
                ThrowOnPoll = true,
                ProcAddressResolver = FakeProcAddress
            };
            Context context = CreateContext(false, 0f, false);
            TestGraphicManager manager = new TestGraphicManager(context, platform);
            manager.OnInit();

            bool result = manager.PresentSplashFrame(1f, 0f);

            Assert.True(result);
            Assert.True(context.IsRunning);
        }

        /// <summary>
        ///     Verifies OpenGL failures while presenting a queued splash return false.
        /// </summary>
        [Fact]
        public void PresentSplashFrame_WhenSplashRenderingFails_ReturnsFalse()
        {
            FakeNativePlatform platform = new FakeNativePlatform
            {
                PollResult = true,
                ProcAddressResolver = FakeProcAddress
            };
            Context context = CreateContext(true, 3f, false);
            TestGraphicManager manager = new TestGraphicManager(context, platform);
            manager.OnInit();

            bool result = manager.PresentSplashFrame(1f, 3f);

            Assert.False(result);
        }

        /// <summary>
        ///     Creates a context containing a loaded empty scene.
        /// </summary>
        /// <param name="showBanner">Whether the splash banner is enabled.</param>
        /// <param name="duration">Configured splash duration.</param>
        /// <param name="previewMode">Whether preview mode is enabled.</param>
        /// <returns>The prepared context.</returns>
        private static Context CreateContext(bool showBanner, float duration, bool previewMode)
        {
            Setting setting = new Setting
            {
                General = new GeneralSetting
                {
                    Name = null,
                    Icon = null,
                    ShowAlisBanner = showBanner,
                    AlisBannerDuration = duration
                },
                Graphic = new GraphicSetting { PreviewMode = previewMode, TargetFrames = 0.0 }
            };
            Context context = new Context(setting);
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene();
            context.SceneManager.AddScene(scene);
            context.SceneManager.CurrentWorld = scene;
            return context;
        }

        /// <summary>
        ///     Sets a private field on <see cref="GraphicManager" />.
        /// </summary>
        /// <param name="manager">Target manager.</param>
        /// <param name="name">Private field name.</param>
        /// <param name="value">Value to assign.</param>
        private static void SetField(GraphicManager manager, string name, object value)
        {
            FieldInfo field = typeof(GraphicManager).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!;
            field.SetValue(manager, value);
        }

        /// <summary>
        ///     Gets a private field from <see cref="GraphicManager" />.
        /// </summary>
        /// <typeparam name="T">Field type.</typeparam>
        /// <param name="manager">Target manager.</param>
        /// <param name="name">Private field name.</param>
        /// <returns>The field value.</returns>
        private static T GetField<T>(GraphicManager manager, string name)
        {
            FieldInfo field = typeof(GraphicManager).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!;
            return (T) field.GetValue(manager)!;
        }

        /// <summary>
        ///     Fake OpenGL clear color command.
        /// </summary>
        /// <param name="red">Red channel.</param>
        /// <param name="green">Green channel.</param>
        /// <param name="blue">Blue channel.</param>
        /// <param name="alpha">Alpha channel.</param>
        private static void FakeClearColor(float red, float green, float blue, float alpha)
        {
        }

        /// <summary>
        ///     Fake OpenGL clear command.
        /// </summary>
        /// <param name="mask">Clear buffer mask.</param>
        private static void FakeClear(ClearBufferMasks mask)
        {
        }

        /// <summary>
        ///     Resolves the fake OpenGL clear commands used by splash presentation.
        /// </summary>
        /// <param name="name">Requested OpenGL function name.</param>
        /// <returns>The function pointer when recognized, otherwise zero.</returns>
        private static IntPtr FakeProcAddress(string name)
        {
            switch (name)
            {
                case "glClearColor":
                    return Marshal.GetFunctionPointerForDelegate(FakeClearColorDelegate);
                case "glClear":
                    return Marshal.GetFunctionPointerForDelegate(FakeClearDelegate);
                default:
                    return IntPtr.Zero;
            }
        }

        /// <summary>
        ///     Graphic manager exposing the fake platform through the native platform factory.
        /// </summary>
        private sealed class TestGraphicManager : GraphicManager
        {
            /// <summary>
            ///     The platform returned by the factory.
            /// </summary>
            private readonly INativePlatform _platform;

            /// <summary>
            ///     Initializes a new instance of the <see cref="TestGraphicManager" /> class.
            /// </summary>
            /// <param name="context">Owning context.</param>
            /// <param name="platform">Fake native platform.</param>
            public TestGraphicManager(Context context, INativePlatform platform) : base(context) => _platform = platform;

            /// <summary>
            ///     Returns the configured fake platform.
            /// </summary>
            /// <returns>The fake native platform.</returns>
            protected override INativePlatform CreateNativePlatform() => _platform;
        }

        /// <summary>
        ///     Hand-written native platform double.
        /// </summary>
        private sealed class FakeNativePlatform : INativePlatform
        {
            /// <summary>
            ///     Gets or sets whether polling reports an open window.
            /// </summary>
            public bool PollResult { get; set; } = true;

            /// <summary>
            ///     Gets or sets whether polling throws an exception.
            /// </summary>
            public bool ThrowOnPoll { get; set; }

            /// <summary>
            ///     Gets or sets the OpenGL proc address resolver.
            /// </summary>
            public Func<string, IntPtr> ProcAddressResolver { get; set; }

            /// <summary>
            ///     Gets the number of swap-buffer calls.
            /// </summary>
            public int SwapBuffersCount { get; private set; }

            /// <summary>
            ///     Returns true.
            /// </summary>
            /// <param name="width">Window width.</param>
            /// <param name="height">Window height.</param>
            /// <param name="title">Window title.</param>
            /// <returns>True.</returns>
            public bool Initialize(int width, int height, string title) => true;

            /// <summary>
            ///     Returns true.
            /// </summary>
            /// <param name="width">Window width.</param>
            /// <param name="height">Window height.</param>
            /// <param name="title">Window title.</param>
            /// <param name="iconPath">Window icon path.</param>
            /// <returns>True.</returns>
            public bool Initialize(int width, int height, string title, string iconPath) => true;

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            public void ShowWindow()
            {
            }

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            public void HideWindow()
            {
            }

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            /// <param name="title">Window title.</param>
            public void SetTitle(string title)
            {
            }

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            /// <param name="width">Window width.</param>
            /// <param name="height">Window height.</param>
            public void SetSize(int width, int height)
            {
            }

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            public void MakeContextCurrent()
            {
            }

            /// <summary>
            ///     Counts the swap operation.
            /// </summary>
            public void SwapBuffers() => SwapBuffersCount++;

            /// <summary>
            ///     Returns true.
            /// </summary>
            /// <returns>True.</returns>
            public bool IsWindowVisible() => true;

            /// <summary>
            ///     Returns the configured poll result or throws when configured.
            /// </summary>
            /// <returns>The configured poll result.</returns>
            public bool PollEvents()
            {
                if (ThrowOnPoll)
                {
                    throw new InvalidOperationException("poll failure");
                }

                return PollResult;
            }

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            public void Cleanup()
            {
            }

            /// <summary>
            ///     Returns a fixed window width.
            /// </summary>
            /// <returns>The window width.</returns>
            public int GetWindowWidth() => 800;

            /// <summary>
            ///     Returns a fixed window height.
            /// </summary>
            /// <returns>The window height.</returns>
            public int GetWindowHeight() => 600;

            /// <summary>
            ///     Resolves an OpenGL proc address.
            /// </summary>
            /// <param name="procName">Requested function name.</param>
            /// <returns>The resolved pointer.</returns>
            public IntPtr GetProcAddress(string procName) =>
                ProcAddressResolver != null ? ProcAddressResolver(procName) : IntPtr.Zero;

            /// <summary>
            ///     Returns false without a key.
            /// </summary>
            /// <param name="key">Pressed key output.</param>
            /// <returns>False.</returns>
            public bool TryGetLastKeyPressed(out ConsoleKey key)
            {
                key = default;
                return false;
            }

            /// <summary>
            ///     Returns false for any key.
            /// </summary>
            /// <param name="consoleKey">Checked key.</param>
            /// <returns>False.</returns>
            public bool IsKeyDown(ConsoleKey consoleKey) => false;

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            /// <param name="iconPath">Icon path.</param>
            public void SetWindowIcon(string iconPath)
            {
            }

            /// <summary>
            ///     Returns zeroed mouse state.
            /// </summary>
            /// <param name="x">Mouse X position.</param>
            /// <param name="y">Mouse Y position.</param>
            /// <param name="buttons">Mouse button states.</param>
            public void GetMouseState(out int x, out int y, out bool[] buttons)
            {
                x = 0;
                y = 0;
                buttons = new bool[5];
            }

            /// <summary>
            ///     Returns zero wheel delta.
            /// </summary>
            /// <returns>Zero.</returns>
            public float GetMouseWheel() => 0f;

            /// <summary>
            ///     Returns false without input characters.
            /// </summary>
            /// <param name="chars">Input characters output.</param>
            /// <returns>False.</returns>
            public bool TryGetLastInputCharacters(out string chars)
            {
                chars = string.Empty;
                return false;
            }

            /// <summary>
            ///     Returns zero X position.
            /// </summary>
            /// <returns>Zero.</returns>
            public int GetWindowPositionX() => 0;

            /// <summary>
            ///     Returns zero Y position.
            /// </summary>
            /// <returns>Zero.</returns>
            public int GetWindowPositionY() => 0;

            /// <summary>
            ///     Returns fixed window metrics.
            /// </summary>
            /// <param name="winX">Window X position.</param>
            /// <param name="winY">Window Y position.</param>
            /// <param name="winW">Window width.</param>
            /// <param name="winH">Window height.</param>
            /// <param name="fbW">Framebuffer width.</param>
            /// <param name="fbH">Framebuffer height.</param>
            public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
            {
                winX = 0;
                winY = 0;
                winW = 800;
                winH = 600;
                fbW = 800;
                fbH = 600;
            }

            /// <summary>
            ///     Returns zero mouse view position.
            /// </summary>
            /// <param name="x">Mouse X position.</param>
            /// <param name="y">Mouse Y position.</param>
            public void GetMousePositionInView(out float x, out float y)
            {
                x = 0f;
                y = 0f;
            }
        }

        /// <summary>
        ///     WebAssembly platform subclass that re-implements the native platform contract without
        ///     invoking browser interop so managed graphic manager branches can run on desktop hosts.
        /// </summary>
        private sealed class BrowserWebAssemblyPlatform : WebAssemblyPlatform, INativePlatform
        {
            /// <summary>
            ///     Gets or sets whether polling reports an open window.
            /// </summary>
            public bool PollResult { get; set; } = true;

            /// <summary>
            ///     Gets or sets the OpenGL proc address resolver.
            /// </summary>
            public Func<string, IntPtr> ProcAddressResolver { get; set; }

            /// <summary>
            ///     Gets the number of swap-buffer calls.
            /// </summary>
            public int SwapBuffersCount { get; private set; }

            /// <summary>
            ///     Returns true.
            /// </summary>
            /// <param name="width">Window width.</param>
            /// <param name="height">Window height.</param>
            /// <param name="title">Window title.</param>
            /// <returns>True.</returns>
            public new bool Initialize(int width, int height, string title) => true;

            /// <summary>
            ///     Returns true.
            /// </summary>
            /// <param name="width">Window width.</param>
            /// <param name="height">Window height.</param>
            /// <param name="title">Window title.</param>
            /// <param name="iconPath">Window icon path.</param>
            /// <returns>True.</returns>
            public new bool Initialize(int width, int height, string title, string iconPath) => true;

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            public new void ShowWindow()
            {
            }

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            public new void HideWindow()
            {
            }

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            /// <param name="title">Window title.</param>
            public new void SetTitle(string title)
            {
            }

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            /// <param name="width">Window width.</param>
            /// <param name="height">Window height.</param>
            public new void SetSize(int width, int height)
            {
            }

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            public new void MakeContextCurrent()
            {
            }

            /// <summary>
            ///     Counts the swap operation.
            /// </summary>
            public new void SwapBuffers() => SwapBuffersCount++;

            /// <summary>
            ///     Returns true.
            /// </summary>
            /// <returns>True.</returns>
            public new bool IsWindowVisible() => true;

            /// <summary>
            ///     Returns the configured poll result.
            /// </summary>
            /// <returns>The configured poll result.</returns>
            public new bool PollEvents() => PollResult;

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            public new void Cleanup()
            {
            }

            /// <summary>
            ///     Returns a fixed window width.
            /// </summary>
            /// <returns>The window width.</returns>
            public new int GetWindowWidth() => 800;

            /// <summary>
            ///     Returns a fixed window height.
            /// </summary>
            /// <returns>The window height.</returns>
            public new int GetWindowHeight() => 600;

            /// <summary>
            ///     Resolves an OpenGL proc address.
            /// </summary>
            /// <param name="procName">Requested function name.</param>
            /// <returns>The resolved pointer.</returns>
            public new IntPtr GetProcAddress(string procName) =>
                ProcAddressResolver != null ? ProcAddressResolver(procName) : IntPtr.Zero;

            /// <summary>
            ///     Returns false without a key.
            /// </summary>
            /// <param name="key">Pressed key output.</param>
            /// <returns>False.</returns>
            public new bool TryGetLastKeyPressed(out ConsoleKey key)
            {
                key = default;
                return false;
            }

            /// <summary>
            ///     Returns false for any key.
            /// </summary>
            /// <param name="consoleKey">Checked key.</param>
            /// <returns>False.</returns>
            public new bool IsKeyDown(ConsoleKey consoleKey) => false;

            /// <summary>
            ///     Performs no operation.
            /// </summary>
            /// <param name="iconPath">Icon path.</param>
            public new void SetWindowIcon(string iconPath)
            {
            }

            /// <summary>
            ///     Returns zeroed mouse state.
            /// </summary>
            /// <param name="x">Mouse X position.</param>
            /// <param name="y">Mouse Y position.</param>
            /// <param name="buttons">Mouse button states.</param>
            public new void GetMouseState(out int x, out int y, out bool[] buttons)
            {
                x = 0;
                y = 0;
                buttons = new bool[5];
            }

            /// <summary>
            ///     Returns zero wheel delta.
            /// </summary>
            /// <returns>Zero.</returns>
            public new float GetMouseWheel() => 0f;

            /// <summary>
            ///     Returns false without input characters.
            /// </summary>
            /// <param name="chars">Input characters output.</param>
            /// <returns>False.</returns>
            public new bool TryGetLastInputCharacters(out string chars)
            {
                chars = string.Empty;
                return false;
            }

            /// <summary>
            ///     Returns zero X position.
            /// </summary>
            /// <returns>Zero.</returns>
            public new int GetWindowPositionX() => 0;

            /// <summary>
            ///     Returns zero Y position.
            /// </summary>
            /// <returns>Zero.</returns>
            public new int GetWindowPositionY() => 0;

            /// <summary>
            ///     Returns fixed window metrics.
            /// </summary>
            /// <param name="winX">Window X position.</param>
            /// <param name="winY">Window Y position.</param>
            /// <param name="winW">Window width.</param>
            /// <param name="winH">Window height.</param>
            /// <param name="fbW">Framebuffer width.</param>
            /// <param name="fbH">Framebuffer height.</param>
            public new void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
            {
                winX = 0;
                winY = 0;
                winW = 800;
                winH = 600;
                fbW = 800;
                fbH = 600;
            }

            /// <summary>
            ///     Returns zero mouse view position.
            /// </summary>
            /// <param name="x">Mouse X position.</param>
            /// <param name="y">Mouse Y position.</param>
            public new void GetMousePositionInView(out float x, out float y)
            {
                x = 0f;
                y = 0f;
            }
        }
    }
}
