// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ContextHandler.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Diagnostics;
using System.Threading;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Configuration.General;
using Alis.Core.Ecs.Systems.Execution;
using Alis.Core.Ecs.Systems.Manager;
using Alis.Core.Ecs.Systems.Manager.Time;
#if browserwasm
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.Platforms.Web;
#endif

namespace Alis.Core.Ecs.Systems.Scope
{
    /// <summary>
    ///     The context handler class
    /// </summary>
    /// <seealso cref="IContextHandler{Context}" />
    public class ContextHandler : IContextHandler<Context>
    {
        /// <summary>
        ///     The context
        /// </summary>
        internal readonly Context _context;

        /// <summary>
        ///     The accumulator
        /// </summary>
        internal float accumulator;

        /// <summary>
        ///     The current time
        /// </summary>
        private double currentTime;

        /// <summary>
        ///     The last delta time
        /// </summary>
        internal float lastDeltaTime;

        /// <summary>
        ///     The last time
        /// </summary>
        private double lastTime;

        /// <summary>
        ///     The smooth delta time count
        /// </summary>
        internal int smoothDeltaTimeCount;

        /// <summary>
        ///     The smooth delta time sum
        /// </summary>
        internal float smoothDeltaTimeSum;

        /// <summary>
        ///     Indicates whether the game runtime has completed OnInit, OnAwake and OnStart.
        /// </summary>
        private bool _runtimeInitialized;

        /// <summary>
        ///     Indicates whether the startup splash is currently being presented.
        /// </summary>
        private bool _startupSplashActive;

        /// <summary>
        ///     Indicates whether the startup splash phase has finished or was skipped.
        /// </summary>
        private bool _startupSplashCompleted;

        /// <summary>
        ///     High-resolution timestamp captured when the startup splash began.
        /// </summary>
        private long _startupSplashStartTimestamp;

#if ANDROID || IOS
        /// <summary>Handler stepped by the native mobile GL view callback.</summary>
        private static ContextHandler _mobileHandler;

        /// <summary>True once the mobile loop has run its shutdown callbacks.</summary>
        private bool _mobileStopped;
#endif

        /// <summary>
        ///     The total time
        /// </summary>
        private double totalTime;

#if browserwasm
        /// <summary>Pinned handle passed as user data to the Emscripten frame callback.</summary>
        private GCHandle _webLoopHandle;

        /// <summary>True once the browser frame loop has been started.</summary>
        private bool _webLoopStarted;

        /// <summary>True once OnStop/OnExit have been invoked for the browser loop.</summary>
        private bool _webLoopStopped;

        /// <summary>Timestamp of the last executed browser frame, used to honour the FPS limit.</summary>
        private long _lastWebFrameTimestamp;

        /// <summary>True once at least one browser frame has been executed.</summary>
        private bool _webFrameHasRun;
#endif

        /// <summary>
        ///     Initializes a new instance of the <see cref="ContextHandler" /> class
        /// </summary>
        /// <param name="context">The context</param>
        public ContextHandler(Context context) => _context = context;

        /// <summary>
        ///     Gets the value of the context
        /// </summary>
        public Context Context => _context;

        /// <summary>
        ///     Runs this instance
        /// </summary>
        public void Run()
        {
            InternalRuntime<AManager> internalRuntime = _context.InternalRuntime;
            TimeManager timeManager = _context.TimeManager;

            _runtimeInitialized = false;
            _startupSplashActive = false;
            _startupSplashCompleted = false;
            _context.GraphicManager.OnInit();

#if browserwasm
            if (OperatingSystem.IsBrowser())
            {
                StartWebLoop();
                return;
            }
#endif

#if ANDROID || IOS
            if (OperatingSystem.IsAndroid() || OperatingSystem.IsIOS())
            {
                _mobileHandler = this;
                _mobileStopped = false;
                return;
            }
#endif

            while (_context.IsRunning)
            {
                RunFrame(internalRuntime, timeManager);
            }

            if (_runtimeInitialized)
            {
                internalRuntime.OnStop();
                internalRuntime.OnExit();
            }
        }

        /// <summary>
        ///     Initializes the runtime managers and resets frame timing after the startup splash.
        /// </summary>
        /// <param name="internalRuntime">The internal runtime.</param>
        /// <param name="timeManager">The time manager.</param>
        private void InitializeRuntime(InternalRuntime<AManager> internalRuntime, TimeManager timeManager)
        {
            internalRuntime.OnInit();
            internalRuntime.OnAwake();
            internalRuntime.OnStart();

            currentTime = timeManager.Clock.Elapsed.TotalSeconds;
            accumulator = 0;
            lastTime = timeManager.Clock.Elapsed.TotalSeconds;
            _runtimeInitialized = true;
        }

        /// <summary>
        ///     Advances the startup splash phase before the game is initialized.
        /// </summary>
        /// <returns>
        ///     True when the splash phase has completed and the game runtime can initialize; false
        ///     while another splash frame must be presented or the window closed.
        /// </returns>
        private bool AdvanceStartupSplash()
        {
            if (_startupSplashCompleted)
            {
                return true;
            }

            GeneralSetting general = _context.Setting.General;
            if (!general.ShowAlisBanner || general.AlisBannerDuration <= 0f ||
                _context.Setting.Graphic.PreviewMode || !_context.GraphicManager.CanPresentSplash)
            {
                _startupSplashCompleted = true;
                return true;
            }

            if (!_startupSplashActive)
            {
                _startupSplashActive = true;
                _startupSplashStartTimestamp = Stopwatch.GetTimestamp();
            }

            double elapsedSeconds = (Stopwatch.GetTimestamp() - _startupSplashStartTimestamp) /
                                    (double) Stopwatch.Frequency;
            if (elapsedSeconds >= general.AlisBannerDuration)
            {
                _startupSplashActive = false;
                _startupSplashCompleted = true;
                return true;
            }

            if (_context.GraphicManager.PresentSplashFrame((float) elapsedSeconds, general.AlisBannerDuration))
            {
                return false;
            }

            _startupSplashActive = false;
            _startupSplashCompleted = true;
            return _context.IsRunning;
        }

#if ANDROID || IOS
        /// <summary>
        ///     Advances the active mobile game by one frame from the GL view callback.
        /// </summary>
        public static void StepMobileFrame()
        {
            ContextHandler handler = _mobileHandler;
            if (handler == null)
            {
                return;
            }

            if (!handler._mobileStopped)
            {
                if (handler._context.IsRunning)
                {
                    handler.RunFrame(handler._context.InternalRuntime, handler._context.TimeManager);
                }

                if (!handler._context.IsRunning)
                {
                    handler._mobileStopped = true;
                    handler._context.InternalRuntime.OnStop();
                    handler._context.InternalRuntime.OnExit();
                }
            }
        }

        /// <summary>
        ///     Registers the active mobile context handler regardless of the target framework constants.
        /// </summary>
        public static void EnsureMobileHandler(ContextHandler handler)
        {
            _mobileHandler = handler;
        }
#endif

#if browserwasm
        /// <summary>
        ///     Starts an Emscripten requestAnimationFrame main loop for browser builds so the
        ///     managed entry point can return control to the browser event loop.
        /// </summary>
        private unsafe void StartWebLoop()
        {
            if (_webLoopStarted)
            {
                return;
            }

            _webLoopStarted = true;
            _webLoopStopped = false;
            _webLoopHandle = GCHandle.Alloc(this);
            IntPtr state = GCHandle.ToIntPtr(_webLoopHandle);
            IntPtr callback = (IntPtr) (delegate* unmanaged[Cdecl]<IntPtr, void>) &RunWebFrameCallback;
            Emscripten.SetMainLoopArg(callback, state, 0, 0);
        }

        /// <summary>
        ///     Emscripten main loop callback. Runs one frame and cancels the loop after exit.
        /// </summary>
        /// <param name="state">GCHandle pointer to the owning context handler.</param>
        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static void RunWebFrameCallback(IntPtr state)
        {
            if (state == IntPtr.Zero)
            {
                return;
            }

            GCHandle handle = GCHandle.FromIntPtr(state);
            if (!handle.IsAllocated || !(handle.Target is ContextHandler handler))
            {
                return;
            }

            handler.RunWebFrame();
        }

        /// <summary>
        ///     Runs one frame inside the browser animation callback and stops cleanly on exit.
        /// </summary>
        private void RunWebFrame()
        {
            if (_webLoopStopped)
            {
                return;
            }

            if (_context.IsRunning)
            {
                double desiredFrameDuration = ResolveTargetFrameDuration(_context.Setting.Graphic.TargetFrames);
                long now = Stopwatch.GetTimestamp();
                if (_webFrameHasRun && desiredFrameDuration > 0.0 &&
                    (now - _lastWebFrameTimestamp) < (long) (desiredFrameDuration * Stopwatch.Frequency * 0.85))
                {
                    return;
                }

                _lastWebFrameTimestamp = now;
                _webFrameHasRun = true;
                RunFrame(_context.InternalRuntime, _context.TimeManager);
            }

            if (!_context.IsRunning || !_webLoopStarted)
            {
                StopWebLoop();
            }
        }

        /// <summary>Cancels the browser loop and runs the shutdown callbacks exactly once.</summary>
        private void StopWebLoop()
        {
            if (_webLoopStopped)
            {
                return;
            }

            _webLoopStopped = true;
            _webLoopStarted = false;
            Emscripten.CancelMainLoop();
            _context.InternalRuntime.OnStop();
            _context.InternalRuntime.OnExit();
            if (_webLoopHandle.IsAllocated)
            {
                _webLoopHandle.Free();
            }
        }
#endif

        /// <summary>
        ///     Runs a single frame of the context loop.
        /// </summary>
        /// <param name="internalRuntime">The internal runtime.</param>
        /// <param name="timeManager">The time manager.</param>
        private void RunFrame(InternalRuntime<AManager> internalRuntime, TimeManager timeManager)
        {
                long frameStartTimestamp = Stopwatch.GetTimestamp();
                if (!_runtimeInitialized)
                {
                    if (!AdvanceStartupSplash())
                    {
#if !browserwasm && !ANDROID && !IOS
                        WaitForFrameDeadline(frameStartTimestamp,
                            ResolveTargetFrameDuration(_context.Setting.Graphic.TargetFrames));
#endif
                        return;
                    }

                    InitializeRuntime(internalRuntime, timeManager);
                }

                double frameStartTime = timeManager.Clock.Elapsed.TotalSeconds;
                double newTime = frameStartTime;

                timeManager.DeltaTime = (float) (newTime - currentTime);
                timeManager.UnscaledDeltaTime = (float) (newTime - currentTime);
                timeManager.UnscaledTime += timeManager.UnscaledDeltaTime;
                timeManager.UnscaledTimeAsDouble += timeManager.UnscaledDeltaTime;
                timeManager.Time = timeManager.UnscaledTime * timeManager.TimeScale;
                timeManager.TimeAsDouble = timeManager.UnscaledTimeAsDouble * timeManager.TimeScale;
                timeManager.MaximumDeltaTime = Math.Max(timeManager.MaximumDeltaTime, timeManager.DeltaTime);
                currentTime = newTime;
                accumulator += timeManager.DeltaTime;
                timeManager.FrameCount++;
                timeManager.TotalFrames++;

                if (newTime - lastTime >= timeManager.OneSecond)
                {
                    totalTime += newTime - lastTime;
                    timeManager.AverageFrames = (int) (timeManager.TotalFrames / totalTime);
                    timeManager.FrameCount = 0;
                    lastTime = newTime;
                }

                internalRuntime.OnDispatchEvents();
                internalRuntime.OnProcessPendingChanges();

                internalRuntime.OnPhysicUpdate();
                internalRuntime.OnBeforeUpdate();
                internalRuntime.OnUpdate();
                internalRuntime.OnAfterUpdate();

                while (accumulator >= timeManager.Setting.FixedTimeStep)
                {
                    timeManager.InFixedTimeStep = true;
                    timeManager.FixedTime += timeManager.Setting.FixedTimeStep;
                    timeManager.FixedTimeAsDouble += timeManager.Setting.FixedTimeStep;
                    timeManager.FixedDeltaTime = timeManager.Setting.FixedTimeStep;
                    timeManager.FixedUnscaledDeltaTime = timeManager.Setting.FixedTimeStep / timeManager.TimeScale;
                    timeManager.FixedUnscaledTime += timeManager.FixedUnscaledDeltaTime;
                    timeManager.FixedUnscaledTimeAsDouble += timeManager.FixedUnscaledDeltaTime;
                    internalRuntime.OnBeforeFixedUpdate();
                    internalRuntime.OnFixedUpdate();
                    internalRuntime.OnAfterFixedUpdate();
                    accumulator %= timeManager.Setting.FixedTimeStep;
                    timeManager.InFixedTimeStep = false;
                }

                internalRuntime.OnCalculate();

                internalRuntime.OnBeforeDraw();
                internalRuntime.OnDraw();
                internalRuntime.OnAfterDraw();
                internalRuntime.OnGui();
                internalRuntime.OnRenderPresent();


                smoothDeltaTimeSum += timeManager.DeltaTime - lastDeltaTime;
                smoothDeltaTimeCount++;
                timeManager.SmoothDeltaTime = smoothDeltaTimeSum / smoothDeltaTimeCount;
                lastDeltaTime = timeManager.DeltaTime;

#if !browserwasm && !ANDROID && !IOS
                double desiredFrameDuration = ResolveTargetFrameDuration(_context.Setting.Graphic.TargetFrames);
                WaitForFrameDeadline(frameStartTimestamp, desiredFrameDuration);
#endif
        }

        /// <summary>
        ///     Converts a target frame rate into the duration of one frame. Non-positive, NaN or
        ///     infinite values disable the limiter; very high values are clamped so the wait loop
        ///     cannot spin forever.
        /// </summary>
        /// <param name="targetFrames">Target frames per second.</param>
        /// <returns>Frame duration in seconds, or zero when uncapped.</returns>
        public static double ResolveTargetFrameDuration(double targetFrames)
        {
            if (double.IsNaN(targetFrames) || double.IsInfinity(targetFrames) || targetFrames <= 0.0)
            {
                return 0.0;
            }

            if (targetFrames > 1000.0)
            {
                targetFrames = 1000.0;
            }

            return 1.0 / targetFrames;
        }

#if !browserwasm && !ANDROID && !IOS
        /// <summary>
        ///     Holds the current frame until its target deadline using a short OS sleep followed by
        ///     a fine spin. This avoids the coarse millisecond truncation of a single Thread.Sleep,
        ///     which otherwise undershoots 60 Hz and cannot pace 120 Hz accurately.
        /// </summary>
        /// <param name="frameStartTimestamp">Stopwatch timestamp captured at the start of the frame.</param>
        /// <param name="targetFrameDuration">Desired frame duration in seconds, or zero to disable pacing.</param>
        public static void WaitForFrameDeadline(long frameStartTimestamp, double targetFrameDuration)
        {
            if (targetFrameDuration <= 0.0)
            {
                return;
            }

            long deadline = frameStartTimestamp + (long) (targetFrameDuration * Stopwatch.Frequency);
            while (true)
            {
                long remaining = deadline - Stopwatch.GetTimestamp();
                if (remaining <= 0)
                {
                    return;
                }

                double remainingMs = remaining * 1000.0 / Stopwatch.Frequency;
                if (remainingMs > 2.0)
                {
                    int sleepMs = (int) (remainingMs - 1.0);
                    if (sleepMs > 0)
                    {
                        Thread.Sleep(sleepMs);
                    }
                }
                else
                {
                    Thread.SpinWait(64);
                }
            }
        }
#endif


        /// <summary>
        ///     Exits this instance
        /// </summary>
        public void Exit() => _context.IsRunning = false;

        /// <summary>
        ///     Saves this instance
        /// </summary>
        public void Save()
        {
            _context.Setting.OnSave();
            _context.InternalRuntime.OnSave();
        }

        /// <summary>
        ///     Loads this instance
        /// </summary>
        public void Load()
        {
            _context.Setting.OnLoad();
            _context.InternalRuntime.OnLoad();
        }

        /// <summary>
        ///     Loads the and run
        /// </summary>
        public void LoadAndRun()
        {
            _context.Setting.OnLoad();
            _context.InternalRuntime.OnLoad();
            Run();
        }

        /// <summary>
        ///     Inits the preview
        /// </summary>
        public void InitPreview()
        {
            InternalRuntime<AManager> internalRuntime = _context.InternalRuntime;
            TimeManager timeManager = _context.TimeManager;

            _context.Setting.Graphic = _context.Setting.Graphic with {PreviewMode = true};
            _startupSplashActive = false;
            _startupSplashCompleted = true;

            InitializeRuntime(internalRuntime, timeManager);
        }

        /// <summary>
        ///     Previews this instance
        /// </summary>
        public void Preview()
        {
            InternalRuntime<AManager> internalRuntime = _context.InternalRuntime;
            TimeManager timeManager = _context.TimeManager;

            RunFrame(internalRuntime, timeManager);
        }

        /// <summary>
        ///     Saves the path
        /// </summary>
        /// <param name="path">The path</param>
        public void Save(string path)
        {
            _context.Setting.OnSave();
            _context.InternalRuntime.OnSave(path);
        }
    }
}