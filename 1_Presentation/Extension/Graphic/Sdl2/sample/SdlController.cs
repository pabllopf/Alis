// --------------------------------------------------------------------------
//  File:SdlController.cs
//  Alis Graphics Extension Sample (SDL2)
// --------------------------------------------------------------------------

using System;
using System.Threading;
using Alis.Core.Aspect.Logging;
using Alis.Extension.Graphic.Sdl2.Enums;
using Alis.Extension.Graphic.Sdl2.Mapping;
using Alis.Extension.Graphic.Sdl2.Structs;

namespace Alis.Extension.Graphic.Sdl2.Sample
{
    /// <summary>
    ///     SDL2 sample that opens a native window and renders an orange triangle.
    /// </summary>
    public static class SdlController
    {
        /// <summary>
        /// The width
        /// </summary>
        private const int Width = 800;
        /// <summary>
        /// The height
        /// </summary>
        private const int Height = 600;

        /// <summary>Runs the SDL2 triangle sample until the window is closed or Escape is pressed.</summary>
        public static void Run()
        {
            if (Sdl.Init(InitSettings.InitVideo | InitSettings.InitEvents) != 0)
            {
                Logger.Exception($"There was an issue initializing SDL. {Sdl.GetError()}");
                return;
            }

            IntPtr window = IntPtr.Zero;
            IntPtr renderer = IntPtr.Zero;
            try
            {
                window = Sdl.CreateWindow("Alis SDL2 Triangle", (int) WindowPos.WindowPosCentered,
                    (int) WindowPos.WindowPosCentered, Width, Height,
                    WindowSettings.WindowShown | WindowSettings.WindowResizable);
                if (window == IntPtr.Zero)
                {
                    Logger.Exception($"Could not create the SDL window. {Sdl.GetError()}");
                    return;
                }

                renderer = Sdl.CreateRenderer(window, -1, Renderers.SdlRendererAccelerated);
                if (renderer == IntPtr.Zero)
                {
                    renderer = Sdl.CreateRenderer(window, -1, Renderers.SdlRendererSoftware);
                }

                if (renderer == IntPtr.Zero)
                {
                    Logger.Exception($"Could not create the SDL renderer. {Sdl.GetError()}");
                    return;
                }

                bool running = true;
                while (running)
                {
                    while (Sdl.PollEvent(out Event sdlEvent) != 0)
                    {
                        if (sdlEvent.type == EventType.Quit ||
                            (sdlEvent.type == EventType.Keydown && sdlEvent.key.KeySym.sym == KeyCodes.Escape))
                        {
                            running = false;
                        }
                    }

                    Sdl.SetRenderDrawColor(renderer, 18, 22, 31, 255);
                    Sdl.RenderClear(renderer);
                    DrawFilledTriangle(renderer, Width * 0.5f, 90f, Width * 0.5f - 190f, 500f, Width * 0.5f + 190f);
                    Sdl.RenderPresent(renderer);
                    Thread.Sleep(16);
                }
            }
            finally
            {
                if (renderer != IntPtr.Zero)
                {
                    Sdl.DestroyRenderer(renderer);
                }

                if (window != IntPtr.Zero)
                {
                    Sdl.DestroyWindow(window);
                }

                Sdl.Quit();
            }
        }

        /// <summary>
        /// Draws the filled triangle using the specified renderer
        /// </summary>
        /// <param name="renderer">The renderer</param>
        /// <param name="topX">The top</param>
        /// <param name="topY">The top</param>
        /// <param name="leftX">The left</param>
        /// <param name="bottomY">The bottom</param>
        /// <param name="rightX">The right</param>
        private static void DrawFilledTriangle(IntPtr renderer, float topX, float topY, float leftX, float bottomY,
            float rightX)
        {
            Sdl.SetRenderDrawColor(renderer, 245, 148, 64, 255);
            int startY = (int) MathF.Ceiling(topY);
            int endY = (int) MathF.Floor(bottomY);
            float height = MathF.Max(1f, bottomY - topY);
            for (int y = startY; y <= endY; y++)
            {
                float t = (y - topY) / height;
                float x1 = topX + (leftX - topX) * t;
                float x2 = topX + (rightX - topX) * t;
                Sdl.RenderDrawLineF(renderer, x1, y, x2, y);
            }
        }
    }
}
