using System;
using System.IO;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>Contract tests for the shared Android/iOS build profile, hosts, audio and documentation.</summary>
    public class MobilePlatformTests
    {
        /// <summary>
        /// Finds the root
        /// </summary>
        /// <returns>The directory</returns>
        private static string FindRoot()
        {
            string directory = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(directory) && !File.Exists(Path.Combine(directory, "alis.slnx")))
            {
                directory = Directory.GetParent(directory)?.FullName;
            }

            return directory;
        }

        /// <summary>
        /// Tests that solution configuration and RID selection resolve Android and iOS mobile profiles
        /// </summary>
        [Fact]
        public void BuildConfig_DefinesAndroidAndIosProfiles()
        {
            string root = FindRoot();
            Assert.False(string.IsNullOrEmpty(root));
            string props = File.ReadAllText(Path.Combine(root, ".config", "Config.props"));
            Assert.Contains("_AlisIsAndroid", props);
            Assert.Contains("_AlisIsIos", props);
            Assert.Contains("android-arm64", props);
            Assert.Contains("iossimulator-arm64", props);
            Assert.Contains("ANDROID", props);
            Assert.Contains("IOS", props);
            Assert.Contains("AlisTargetOs", props);
            Assert.Contains("<CompilerVisibleProperty Include=\"OutputType\" />", props);
            Assert.Contains("<CompilerVisibleProperty Include=\"AndroidApplication\" />", props);
            Assert.Contains("<_AlisIsSample>", props);
            Assert.Contains("Contains('/sample/')", props);
            Assert.Contains("EndsWith('/sample')", props);

            string solution = File.ReadAllText(Path.Combine(root, "alis.slnx"));
            Assert.Contains("<Build Solution=\"Android|*\" Project=\"false\" />", solution);

            string targets = File.ReadAllText(Path.Combine(root, ".config", "Config.targets"));
            Assert.Contains("net10.0-android", targets);
            Assert.Contains("net10.0-ios", targets);
            Assert.Contains("<UseInterpreter>true</UseInterpreter>", targets);
            Assert.Contains(".config/mobile/android/AlisMainActivity.cs", targets);
            Assert.Contains(".config/mobile/ios/AlisMobileMain.cs", targets);
            Assert.Contains(".config/mobile/ios/Info.plist", targets);
            Assert.Contains("Module samples outside Presentation/Application", targets);
            Assert.Contains("!$(AlisProjectDirNormalized.Contains('/1_Presentation/'))", targets);
            Assert.Contains("'$(_AlisIsSample)' == 'true'", targets);

            Assert.Contains("_AlisOverrideIosSimulatorRunArguments", targets);
            Assert.Contains("launch_ios_simulator.sh", targets);
            Assert.Contains("AfterTargets=\"_ComputeMlaunchRunArguments\"", targets);
            Assert.Contains("RuntimeIdentifier.StartsWith('iossimulator')", targets);

            string launcher = Path.Combine(root, ".config", "mobile", "ios", "launch_ios_simulator.sh");
            Assert.True(File.Exists(launcher));
            string launcherText = File.ReadAllText(launcher);
            Assert.Contains("xcrun simctl boot", launcherText);
            Assert.Contains("xcrun simctl install", launcherText);
            Assert.Contains("xcrun simctl launch", launcherText);
            Assert.Contains("CFBundleIdentifier", launcherText);
            Assert.DoesNotContain("mlaunch", launcherText);

            string directoryProps = File.ReadAllText(Path.Combine(root, "Directory.Build.props"));
            Assert.Contains("MSBuildProjectExtensionsPath", directoryProps);
            Assert.Contains("_AlisConfigurationForAssets", directoryProps);
            Assert.Contains("obj\\$(_AlisConfigurationForAssets)$(_AlisTestLibraryTargetFrameworkSuffix)\\", directoryProps);

            string library = File.ReadAllText(Path.Combine(root, ".config", "Library.props"));
            Assert.Contains("net10.0-ios", library);
            Assert.Contains("net10.0-android", library);
            Assert.Contains("<AndroidNativeLibrary Remove=\"$(ProjectDir)runtimes/**\"/>", library);
            Assert.Contains("<AndroidNativeLibrary Remove=\"runtimes/**\"/>", library);
            Assert.Contains("not Android ABI libraries", library);

            Assert.True(File.Exists(Path.Combine(root, ".config", "mobile", "android", "AlisMainActivity.cs")));
            Assert.True(File.Exists(Path.Combine(root, ".config", "mobile", "android", "Resources", "values", "strings.xml")));
            Assert.True(File.Exists(Path.Combine(root, ".config", "mobile", "ios", "AlisMobileMain.cs")));
            Assert.True(File.Exists(Path.Combine(root, ".config", "mobile", "ios", "Info.plist")));

            foreach (string relativeProject in new[]
                     {
                         "1_Presentation/Extension/Graphic/Direct3D/src/Alis.Extension.Graphic.Direct3D.csproj",
                         "1_Presentation/Extension/Graphic/Metal/src/Alis.Extension.Graphic.Metal.csproj",
                         "1_Presentation/Extension/Graphic/OpenGL/src/Alis.Extension.Graphic.OpenGL.csproj",
                         "1_Presentation/Extension/Graphic/Vulkan/src/Alis.Extension.Graphic.Vulkan.csproj"
                     })
            {
                string projectText = File.ReadAllText(Path.Combine(root, relativeProject));
                Assert.Contains("_AlisIsAndroid", projectText);
                Assert.Contains("_AlisIsIos", projectText);
                Assert.Contains("net8.0</TargetFrameworks>", projectText);
            }
        }

        /// <summary>
        /// Tests that every executable sample project has an Android manifest template for Android builds and IDE launch.
        /// </summary>
        [Fact]
        public void AllExecutableSamples_HaveAndroidManifestTemplate()
        {
            string root = FindRoot();
            int sampleCount = 0;
            foreach (string project in Directory.GetFiles(root, "*.csproj", SearchOption.AllDirectories))
            {
                string normalized = project.Replace('\\', '/');
                if (!normalized.Contains("/sample/") && !normalized.Contains("/samples/")) continue;
                if (normalized.Contains("/obj/") || normalized.Contains("/bin/") || normalized.Contains("/test/")) continue;
                if (!File.ReadAllText(project).Contains("<OutputType>Exe</OutputType>")) continue;
                sampleCount++;
                string manifest = Path.Combine(Path.GetDirectoryName(project) ?? string.Empty, "AndroidManifest.xml");
                Assert.True(File.Exists(manifest), "Missing AndroidManifest.xml: " + manifest);
                Assert.Contains("android.permission.INTERNET", File.ReadAllText(manifest));
            }

            Assert.True(sampleCount >= 60, "Expected all executable samples to be checked, found " + sampleCount);
        }

        /// <summary>
        /// Tests that every sample app project declares explicit Android and iOS mobile metadata in its csproj
        /// </summary>
        [Fact]
        public void SampleProjects_DeclareAndroidAndIosConfiguration()
        {
            string root = FindRoot();
            string samplesDirectory = Path.Combine(root, "2_Application", "Alis", "samples");
            string[] projects = Directory.GetFiles(samplesDirectory, "*.csproj", SearchOption.AllDirectories);
            int sampleCount = 0;
            foreach (string project in projects)
            {
                string normalized = project.Replace('\\', '/');
                if (!normalized.Contains("/src/") || normalized.Contains("/obj/") || normalized.Contains("/bin/")) continue;
                sampleCount++;
                string manifest = Path.Combine(Path.GetDirectoryName(project) ?? string.Empty, "AndroidManifest.xml");
                Assert.True(File.Exists(manifest), "Missing AndroidManifest.xml: " + manifest);
                string manifestText = File.ReadAllText(manifest);
                Assert.Contains("<manifest xmlns:android=", manifestText);
                Assert.Contains("android.permission.INTERNET", manifestText);
                string text = File.ReadAllText(project);
                Assert.Contains("Label=\"Mobile (Android and iOS)\"", text);
                Assert.Contains("<ApplicationTitle Condition=\"'$(_AlisIsAndroid)' == 'true' OR '$(_AlisIsIos)' == 'true'\">", text);
                Assert.Contains("<ApplicationId Condition=\"'$(_AlisIsAndroid)' == 'true' OR '$(_AlisIsIos)' == 'true'\">", text);
                Assert.Contains("<SupportedOSPlatformVersion Condition=\"'$(_AlisIsAndroid)' == 'true'\">21.0</SupportedOSPlatformVersion>", text);
                Assert.Contains("<SupportedOSPlatformVersion Condition=\"'$(_AlisIsIos)' == 'true'\">13.0</SupportedOSPlatformVersion>", text);
                Assert.Contains("<AndroidPackageFormat Condition=\"'$(_AlisIsAndroid)' == 'true'\">apk</AndroidPackageFormat>", text);
                Assert.Contains("<UseInterpreter Condition=\"'$(_AlisIsIos)' == 'true'\">true</UseInterpreter>", text);
                Assert.Contains("<MtouchLink Condition=\"'$(_AlisIsIos)' == 'true'\">None</MtouchLink>", text);
                Assert.Contains("<ValidateXcodeVersion Condition=\"'$(_AlisIsIos)' == 'true'\">false</ValidateXcodeVersion>", text);
            }

            Assert.True(sampleCount >= 31, "Expected at least 31 sample application projects, found " + sampleCount);
            string rogueLoc = File.ReadAllText(Path.Combine(samplesDirectory, "alis.sample.rogue", "src", "RogueLoc.cs"));
            Assert.Contains("Alis.Core.Aspect.Memory.Generator.ResourceAnchor.LoadAsset()", rogueLoc);
            Assert.DoesNotContain("typeof(RogueLoc).Assembly", rogueLoc);
        }

        /// <summary>
        /// Tests that native platform, app host and audio implementations exist for both mobile OSes
        /// </summary>
        [Fact]
        public void MobileImplementations_CoverPlatformHostAndAudio()
        {
            string root = FindRoot();
            foreach (string relative in new[]
                     {
                         Path.Combine("4_Operation", "Graphic", "src", "Platforms", "Mobile", "MobileNativePlatformBase.cs"),
                         Path.Combine("4_Operation", "Graphic", "src", "Platforms", "Android", "AndroidNativePlatform.cs"),
                         Path.Combine("4_Operation", "Graphic", "src", "Platforms", "Ios", "IosNativePlatform.cs"),
                         Path.Combine("2_Application", "Alis", "src", "Core", "Ecs", "Platforms", "Android", "AlisAndroidActivity.cs"),
                         Path.Combine("2_Application", "Alis", "src", "Core", "Ecs", "Platforms", "Ios", "AlisIosAppDelegate.cs"),
                         Path.Combine("4_Operation", "Audio", "src", "Players", "Mobile", "AndroidPlayer.cs"),
                         Path.Combine("4_Operation", "Audio", "src", "Players", "Mobile", "IosPlayer.cs"),
                         Path.Combine("docs", "implementation", "mobile-platforms.md")
                     })
            {
                Assert.True(File.Exists(Path.Combine(root, relative)), "Missing mobile file: " + relative);
            }

            string player = File.ReadAllText(Path.Combine(root, "4_Operation", "Audio", "src", "Player.cs"));
            Assert.Contains("#elif ANDROID", player);
            Assert.Contains("new AndroidPlayer()", player);
            Assert.Contains("#elif IOS", player);
            Assert.Contains("new IosPlayer()", player);

            string androidPlayer = File.ReadAllText(Path.Combine(root, "4_Operation", "Audio", "src", "Players", "Mobile", "AndroidPlayer.cs"));
            Assert.Contains("MediaPlayer", androidPlayer);
            string iosPlayer = File.ReadAllText(Path.Combine(root, "4_Operation", "Audio", "src", "Players", "Mobile", "IosPlayer.cs"));
            Assert.Contains("AVAudioPlayer", iosPlayer);
        }
    }
}
