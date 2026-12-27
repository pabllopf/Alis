// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis Graphics Extension Sample (Direct3D)
//  --------------------------------------------------------------------------

using System;

namespace Alis.Extension.Graphic.Direct3D.Sample
{
    /// <summary>
    ///     Sample entry point for the Direct3D graphics extension. Shows a native window
    ///     containing a triangle rendered through the module when available, with a native
    ///     OpenGL fallback for probe-only backend modules.
    /// </summary>
    public static class Program
    {
        /// <summary>Runs the Direct3D triangle sample.</summary>
        public static void Main(string[] args)
        {
            _ = args;
            TriangleSample.Run();
        }
    }
}
