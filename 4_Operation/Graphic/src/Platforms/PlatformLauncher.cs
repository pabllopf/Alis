// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:PlatformLauncher.cs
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

namespace Alis.Core.Graphic.Platforms
{
    /// <summary>
    ///     Opens external resources on desktop hosts and in browser builds.
    /// </summary>
    public static class PlatformLauncher
    {
        /// <summary>
        ///     Opens the supplied URL using the host platform integration.
        /// </summary>
        /// <param name="url">The URL to open.</param>
        public static void OpenUrl(string url)
        {
#if browserwasm
            if (OperatingSystem.IsBrowser())
            {
                Alis.Core.Graphic.Platforms.Web.EmscriptenWeb.OpenUrl(url);
                return;
            }
#endif
#if ANDROID
            try
            {
                global::Android.Content.Intent intent = new global::Android.Content.Intent(global::Android.Content.Intent.ActionView);
                intent.SetData(global::Android.Net.Uri.Parse(url));
                global::Android.App.Application.Context.StartActivity(intent);
                return;
            }
            catch
            {
                return;
            }
#endif
#if IOS
            try
            {
                UIKit.UIApplication.SharedApplication.OpenUrl(new Foundation.NSUrl(url));
                return;
            }
            catch
            {
                return;
            }
#endif
            Process.Start(new ProcessStartInfo(url) {UseShellExecute = true});
        }
    }
}
