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
using System.Threading;
using Alis.Core.Ecs.Systems.Configuration;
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
        ///     The target frame duration
        /// </summary>
        private double targetFrameDuration;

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
            Setting setting = _context.Setting;
            TimeManager timeManager = _context.TimeManager;

            internalRuntime.OnInit();
            internalRuntime.OnAwake();
            internalRuntime.OnStart();

            targetFrameDuration = 1 / setting.Graphic.TargetFrames;
            currentTime = timeManager.Clock.Elapsed.TotalSeconds;
            accumulator = 0;
            lastTime = timeManager.Clock.Elapsed.TotalSeconds;

#if browserwasm
            if (OperatingSystem.IsBrowser())
            {
                StartWebLoop();
                return;
            }
#endif

            while (_context.IsRunning)
            {
                RunFrame(internalRuntime, timeManager);
            }

            internalRuntime.OnStop();
            internalRuntime.OnExit();
        }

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

                double frameEndTime = timeManager.Clock.Elapsed.TotalSeconds;
                double frameDuration = frameEndTime - frameStartTime;
#if !browserwasm
                if (frameDuration < targetFrameDuration)
                {
                    Thread.Sleep((int) ((targetFrameDuration - frameDuration) * timeManager.MillisecondsInSecond));
                }
#endif
        }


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
            Setting setting = _context.Setting;
            TimeManager timeManager = _context.TimeManager;

            _context.Setting.Graphic = _context.Setting.Graphic with {PreviewMode = true};

            internalRuntime.OnInit();
            internalRuntime.OnAwake();
            internalRuntime.OnStart();

            targetFrameDuration = 1 / setting.Graphic.TargetFrames;
            currentTime = timeManager.Clock.Elapsed.TotalSeconds;
            accumulator = 0;
            lastTime = timeManager.Clock.Elapsed.TotalSeconds;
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