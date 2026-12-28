using Android.App;
using Android.Content.PM;
using Alis.Core.Ecs.Platforms.Android;

namespace Alis.Mobile.Host
{
    /// <summary>Launcher activity generated into every Alis Android game or sample.</summary>
    [Activity(MainLauncher = true, ScreenOrientation = ScreenOrientation.Landscape,
        ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.Keyboard |
                               ConfigChanges.KeyboardHidden)]
    public sealed class AlisMainActivity : AlisAndroidActivity
    {
    }
}
