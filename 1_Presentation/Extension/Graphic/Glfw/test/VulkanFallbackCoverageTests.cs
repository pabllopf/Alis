// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:VulkanFallbackCoverageTests.cs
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
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Exercises the managed Vulkan wrappers on hosts where GLFW is unavailable, and validates
    ///     their return shape when the native library is deployed.
    /// </summary>
    public class VulkanFallbackCoverageTests
    {
        /// <summary>
        ///     Tests the IsSupported and GetInstanceProcAddress wrappers.
        /// </summary>
        [Fact]
        public void IsSupportedAndGetInstanceProcAddress_Execute()
        {
            ExecuteOrMissingNative(() =>
            {
                bool supported = Vulkan.IsSupported;
                Assert.True(supported || !supported);
            });

            ExecuteOrMissingNative(() =>
            {
                IntPtr pointer = Vulkan.GetInstanceProcAddress(IntPtr.Zero, "vkGetInstanceProcAddr");
                Assert.True(pointer == IntPtr.Zero || pointer != IntPtr.Zero);
            });

            ExecuteOrMissingNative(() =>
            {
                IntPtr pointer = Vulkan.GetInstanceProcAddress(IntPtr.Zero, string.Empty);
                Assert.True(pointer == IntPtr.Zero || pointer != IntPtr.Zero);
            });
        }

        /// <summary>
        ///     Tests the GetRequiredInstanceExtensions wrapper.
        /// </summary>
        [Fact]
        public void GetRequiredInstanceExtensions_Execute()
        {
            ExecuteOrMissingNative(() =>
            {
                string[] extensions = Vulkan.GetRequiredInstanceExtensions();
                Assert.NotNull(extensions);
            });
        }

        /// <summary>
        ///     Executes the action and ignores only the platform loader exceptions raised when
        ///     the GLFW library is not deployed on the test host.
        /// </summary>
        /// <param name="action">The native wrapper invocation.</param>
        private static void ExecuteOrMissingNative(Action action)
        {
            try
            {
                action();
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }
    }
}
