// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis Graphics Extension Sample (Vulkan)
//  --------------------------------------------------------------------------

using System;

namespace Alis.Extension.Graphic.Vulkan.Sample
{
    /// <summary>
    ///     Sample entry point for the Vulkan graphics extension. Shows a native window
    ///     containing a triangle rendered through the module when available, with a native
    ///     OpenGL fallback for probe-only backend modules.
    /// </summary>
    public static class Program
    {
        /// <summary>Runs the Vulkan triangle sample.</summary>
        public static void Main(string[] args)
        {
            _ = args;
            TriangleSample.Run();
        }
    }
}
