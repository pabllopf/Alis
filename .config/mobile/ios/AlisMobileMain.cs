using UIKit;
using Alis.Core.Ecs.Platforms.Ios;

namespace Alis.Mobile.Host
{
    /// <summary>Application delegate generated into every Alis iOS game or sample.</summary>
    public sealed class AlisAppDelegate : AlisIosAppDelegate
    {
    }

    /// <summary>Native iOS entry point for Alis games.</summary>
    public static class AlisMobileProgram
    {
        /// <summary>Starts the UIKit application loop.</summary>
        public static void Main(string[] args)
        {
            UIApplication.Main(args, null, typeof(AlisAppDelegate));
        }
    }
}
