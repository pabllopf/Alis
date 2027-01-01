using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Test.Attributes;
using Xunit;

namespace Alis.Core.Graphic.Test.Backends
{
    /// <summary>
    ///     Covers runtime identifier detection, dynamic-code flags and host-specific branches of
    ///     <see cref="PlatformCapabilities" />.
    /// </summary>
    public class PlatformCapabilitiesRemainingCoverageTests
    {
        private static string ExpectedArchitecture() =>
            RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();

        /// <summary>
        ///     Verifies the browser flag overrides host detection and native detection returns a value.
        /// </summary>
        [Fact]
        public void GetRid_BrowserFlag_ReturnsBrowserWasm()
        {
            MethodInfo getRid = typeof(PlatformCapabilities).GetMethod("GetRid",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(getRid);

            Assert.Equal("browser-wasm", getRid.Invoke(null, new object[] { true }));
            string native = (string) getRid.Invoke(null, new object[] { false });
            Assert.False(string.IsNullOrWhiteSpace(native));
            Assert.EndsWith(ExpectedArchitecture(), native);
        }

        /// <summary>
        ///     Verifies headless detection matches the current host platform and runtime feature flags.
        /// </summary>
        [Fact]
        public void DetectHeadless_MatchesCurrentHostPlatformAndDynamicCode()
        {
            PlatformCapabilities headless = PlatformCapabilities.DetectHeadless();

            Assert.Equal(RuntimeFeature.IsDynamicCodeSupported, headless.DynamicCode);
            Assert.Equal(!RuntimeFeature.IsDynamicCodeSupported, headless.Aot);
            Assert.False(headless.Trimmed);
            Assert.Equal(RuntimeInformation.ProcessArchitecture.ToString(), headless.Architecture);
            Assert.Equal(IntPtr.Size, headless.PointerSize);

            string architecture = ExpectedArchitecture();
            if (OperatingSystem.IsBrowser())
            {
                Assert.Equal("browser-wasm", headless.Rid);
                Assert.False(headless.FileSystem);
                Assert.False(headless.ThreadingAvailable);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Assert.Equal("win-" + architecture, headless.Rid);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                Assert.Equal("osx-" + architecture, headless.Rid);
            }
            else if (OperatingSystem.IsAndroid())
            {
                Assert.Equal("android-" + architecture, headless.Rid);
            }
            else if (OperatingSystem.IsIOS())
            {
                Assert.Equal("ios-" + architecture, headless.Rid);
            }
            else
            {
                Assert.Equal("linux-" + architecture, headless.Rid);
            }
        }

        /// <summary>
        ///     Verifies Windows hosts report the Windows runtime identifier.
        /// </summary>
        [WindowsOnly]
        public void DetectHeadless_Windows_UsesWindowsRid()
        {
            PlatformCapabilities headless = PlatformCapabilities.DetectHeadless();
            Assert.Equal("win-" + ExpectedArchitecture(), headless.Rid);
        }

        /// <summary>
        ///     Verifies macOS hosts report the macOS runtime identifier.
        /// </summary>
        [MacOsOnly]
        public void DetectHeadless_MacOs_UsesMacOsRid()
        {
            PlatformCapabilities headless = PlatformCapabilities.DetectHeadless();
            Assert.Equal("osx-" + ExpectedArchitecture(), headless.Rid);
        }

        /// <summary>
        ///     Verifies Linux hosts report the Linux runtime identifier.
        /// </summary>
        [LinuxOnly]
        public void DetectHeadless_Linux_UsesLinuxRid()
        {
            PlatformCapabilities headless = PlatformCapabilities.DetectHeadless();
            Assert.Equal("linux-" + ExpectedArchitecture(), headless.Rid);
        }

        /// <summary>
        ///     Verifies browser hosts report the browser runtime identifier and restricted storage flags.
        /// </summary>
        [WebOnly]
        public void DetectHeadless_Browser_UsesBrowserRid()
        {
            PlatformCapabilities headless = PlatformCapabilities.DetectHeadless();
            Assert.Equal("browser-wasm", headless.Rid);
            Assert.False(headless.FileSystem);
            Assert.False(headless.ThreadingAvailable);
        }
    }
}
