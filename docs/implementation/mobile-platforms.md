# Mobile Platforms (Android and iOS)

ALIS ships with native Android and iOS application profiles so every sample under
`2_Application/Alis/samples` can be built and launched without adding a per-sample
platform head, and games exported through the engine can target mobile devices. Every
sample application `.csproj` also declares its own explicit Android/iOS metadata block
(`ApplicationTitle`, `ApplicationId`, version, supported OS versions, APK package format
and iOS interpreter/linking settings) so the mobile configuration is visible and
maintainable in each project while the shared `.config` files supply the common host,
target-framework selection and native build profile.

## Implementation plan and status

| Area | Implementation | Status |
| --- | --- | --- |
| Build matrix | Shared `.config/Config.props`, `Library.props` and `Config.targets` select `net10.0-android` / `net10.0-ios` for configuration (`Android` / `Ios`), platform (`arm64`, `x64`, `simulator_arm64`, `simulator_x64`) or RID (`android-*`, `ios-*`) selection. `AlisTargetOs=Android|Ios` is an explicit global override used by the exporter. `Directory.Build.props` stores NuGet assets and generated MSBuild props per configuration under `obj/<Configuration>/`, so a Debug restore cannot remove `net10.0-android` entries required by an Android build. | Done |
| Per-sample project metadata | Every sample `src/*.csproj` contains a `Mobile (Android and iOS)` property group with its display title, `com.alis.<assembly>` application id, version `1`/`1.0`, `SupportedOSPlatformVersion` `21.0` for Android and `13.0` for iOS, `AndroidPackageFormat` `apk`, and iOS `UseInterpreter`, `MtouchLink=None` and `ValidateXcodeVersion=false`. Each sample `src` also contains an `AndroidManifest.xml` template so the Android SDK and Rider's Xamarin.Android run configuration can resolve the manifest while SDK metadata and `[Activity]` attributes are merged into it at build time. | Done |
| Shared libraries | `Alis`, `Alis.Core*` and `Alis.Extension.*` retarget to the mobile TFM when the target OS is mobile; desktop/web builds remain unchanged. Desktop native libraries under `runtimes/` (for example `glfw.so`, `sdl2*.so` and `cimgui.so`) are excluded from Android default `AndroidNativeLibrary` globs on mobile builds so they are never packaged as invalid Android ABI libraries. Android builds use `AndroidUseDesignerAssembly=false` so generated `Resource.designer.cs` stays in the project compilation instead of creating per-project designer reference assemblies. | Done |
| Android host | `.config/mobile/android/AlisMainActivity.cs` launches `AlisAndroidActivity`, which hosts a `GLSurfaceView` (GLES3), forwards lifecycle, touch and hardware back/key events, and invokes the sample's `Program.Main` by reflection. Only sample projects become mobile app heads; desktop tools such as `Alis.App.Installer`, `Alis.App.Engine` and `Alis.Benchmark` stay desktop and are excluded from Android/iOS solution builds. Module samples under `3_Structuration`–`6_Ideation` receive the shared Alis host reference when a mobile platform is selected, and every executable sample under `sample/`/`samples/` has an `AndroidManifest.xml` template. Graphic extension libraries with an explicit `net8.0` desktop target retarget to `net10.0-android`/`net10.0-ios` for mobile configurations and clear desktop `RuntimeIdentifiers`. | Done |
| iOS host | `.config/mobile/ios/AlisMobileMain.cs` and `Info.plist` launch `AlisIosAppDelegate`, which hosts a `GLKViewController`/`GLKView` (EAGL OpenGL ES 3), forwards multi-touch and invokes `Program.Main` by reflection. | Done |
| Graphics | `AndroidNativePlatform` resolves GLES through `eglGetProcAddress` with `libGLESv3`/`libGLESv2` `dlsym` fallback; `IosNativePlatform` resolves GLES through `dlsym`/OpenGLES framework. `Gl.WebGLMode=true` selects GLSL ES 3.00 shaders. `ContextHandler.StepMobileFrame()` drives one engine frame per native draw callback. | Done |
| Touch controls | Shared `MobileNativePlatformBase` maps touches outside virtual controls to the mouse pointer/left button (menus stay clickable). Bottom-left D-pad emits `W/A/S/D` and arrow keys, bottom-right `A` emits `Spacebar`/`Enter`, `E` emits `E`/`F`, and top-left `II` emits `Escape`. The controls are drawn by `GraphicManager.RenderUiOverlay()`. | Done |
| Audio | `AndroidPlayer` uses `Android.Media.MediaPlayer`; `IosPlayer` uses `AVFoundation.AVAudioPlayer`. Both implement `IDisposable` and release their native player in `Stop`/`Dispose`. `Player.CheckOs()` selects them on the matching mobile target. | Done |
| Platform services | `PlatformLauncher.OpenUrl` uses Android `Intent`/`Uri` and iOS `UIApplication.OpenUrl`. Mobile builds avoid unsupported console APIs: console logging omits foreground colors, MCP stdio falls back to empty streams, and simple dialogs do not read `Console.ReadLine()`. | Done |
| Engine export | `EngineExportService` exposes `android-arm64`, `android-x64`, `ios-arm64`, `ios-simulator-arm64` and `ios-simulator-x64` targets. Android produces APKs, iOS device builds publish an app bundle, and simulator builds use `dotnet build` and package the `.app`. CLI and Export window list them automatically. | Done |
| Tests and docs | Host-side touch/input tests, export target/argument tests, mobile config/implementation contract tests and this document. | Done |
| Rider Android run configuration | Every executable sample `src/*.csproj` includes `AndroidManifest.xml` and becomes a `net10.0-android` app head under `Android` configurations, so Rider's Xamarin.Android integration creates a facet and run configuration for each sample on `Android|arm64`. Tests and desktop-only tools are loaded as empty desktop shells under mobile solution configurations (see `build-configurations.md`) so incompatible project references no longer produce `NU1201` load errors or trigger repeated restore/project-model reloads that leave the Rider Run button disabled. | Done |

## macOS arm64 prerequisites

The mobile profiles are verified on macOS arm64 with .NET SDK 10.0.203, the
`android` and `ios` workloads, Xcode with installed iOS simulator runtimes,
JDK 17 and Android SDK Platform 36. The Android SDK and JDK used by Alis live at
`~/Library/Android/sdk` and `~/Library/Android/jdk`; the standard Android
command-line tools are exposed through the shell environment:

```bash
export ANDROID_HOME="$HOME/Library/Android/sdk"
export ANDROID_SDK_ROOT="$HOME/Library/Android/sdk"
export JAVA_HOME="$HOME/Library/Android/jdk"
export PATH="$ANDROID_HOME/emulator:$ANDROID_HOME/platform-tools:$ANDROID_HOME/cmdline-tools/19.0/bin:$JAVA_HOME/bin:$PATH"
```

To recreate the Android toolchain on an Apple Silicon Mac (after installing the
Android command-line tools and JDK 17 into the standard locations):

```bash
dotnet workload install android ios
yes | sdkmanager --licenses
sdkmanager --install \
  "platform-tools" "platforms;android-36" "build-tools;36.0.0" \
  "cmdline-tools;19.0" "emulator" "system-images;android-36;google_apis;arm64-v8a"
echo no | avdmanager create avd -n Alis_Pixel_ARM64 \
  -k "system-images;android-36;google_apis;arm64-v8a" -d pixel_6 --force
```

The `cmdline-tools;19.0` package provides `sdkmanager` and `avdmanager`; the
emulator package plus the `arm64-v8a` system image provides `emulator` and the
`adb` device bridge through `platform-tools`. iOS simulator support needs only an
Xcode installation with iOS runtimes (`xcrun simctl list runtimes`); `Simulator.app`
is optional because the Alis launcher works through `xcrun simctl` headlessly.

## Building and running a sample

Android (requires the Android SDK and a JDK; the .NET Android workload can install
them with `InstallAndroidDependencies`):

```bash
dotnet build 2_Application/Alis/samples/alis.sample.egg/src/Alis.Sample.Egg.csproj \
  -c Android -p:Platform=arm64 \
  -p:AndroidSdkDirectory="$HOME/Library/Android/sdk" \
  -p:JavaSdkDirectory="$HOME/Library/Android/jdk"
```

The APK is written to
`2_Application/Alis/samples/alis.sample.egg/src/bin/Android/net10.0-android/android-arm64/com.alis.alis.sample.egg.apk`.
Use `-p:Platform=x64` for x64 emulators. The application id defaults to
`com.alis.<assembly-name-lowercase>` and can be overridden with `-p:ApplicationId=...`.

For `-c Android`, the Android SDK defaults to fast deployment: the APK omits the
managed assemblies until a deploy target pushes them to the device. Start the
arm64 emulator and deploy/launch the sample with `-t:Run`:

```bash
emulator -avd Alis_Pixel_ARM64 -no-snapshot -no-audio &
adb wait-for-device
dotnet build 2_Application/Alis/samples/alis.sample.egg/src/Alis.Sample.Egg.csproj \
  -c Android -p:Platform=arm64 -t:Run \
  -p:AndroidSdkDirectory="$HOME/Library/Android/sdk" \
  -p:JavaSdkDirectory="$HOME/Library/Android/jdk"
```

To produce a standalone APK that can be installed directly with `adb install`, add
`-p:EmbedAssembliesIntoApk=true` to the build command:

```bash
dotnet build 2_Application/Alis/samples/alis.sample.egg/src/Alis.Sample.Egg.csproj \
  -c Android -p:Platform=arm64 -p:EmbedAssembliesIntoApk=true \
  -p:AndroidSdkDirectory="$HOME/Library/Android/sdk" \
  -p:JavaSdkDirectory="$HOME/Library/Android/jdk"
adb install -r 2_Application/Alis/samples/alis.sample.egg/src/bin/Android/net10.0-android/android-arm64/com.alis.alis.sample.egg-Signed.apk
```

iOS Simulator (on Apple Silicon):

```bash
dotnet build 2_Application/Alis/samples/alis.sample.egg/src/Alis.Sample.Egg.csproj \
  -c Ios -p:Platform=simulator_arm64

dotnet run --project 2_Application/Alis/samples/alis.sample.egg/src/Alis.Sample.Egg.csproj \
  -c Ios -p:Platform=simulator_arm64
```

The shared iOS profile sets `ValidateXcodeVersion=false` so local builds also work when
the installed Xcode is newer than the .NET iOS workload expects. `UseInterpreter=true`
keeps dynamic GL entry-point delegates working on iOS while `MtouchLink=None` and
`PublishTrimmed=true` satisfy the iOS SDK rules without trimming engine reflection.

### iOS Simulator launch without `Simulator.app`

The .NET iOS SDK normally launches simulator apps through `mlaunch --launchsim`, which
fails with `MT1008` when `Simulator.app` is missing from the Xcode bundle (headless CI,
minimal Xcode or command-line-only installations). `.config/Config.targets` overrides
the simulator run command after `_ComputeMlaunchRunArguments` and points it to
`.config/mobile/ios/launch_ios_simulator.sh`. The script:

- Resolves the selected device (accepting `Device` values such as
  `:v2:udid=<UUID>`, a UUID or a device name), otherwise uses a booted simulator or
  picks and boots the first available iPhone/iPad.
- Opens `Simulator.app` only when it exists on disk; never fails when it is absent.
- Reads the bundle identifier from `Info.plist` (with `ApplicationId` as argument
  override), terminates any previous instance, installs the `.app` with
  `xcrun simctl install` and launches it with `xcrun simctl launch`.
- Uses absolute `.app` paths so `dotnet run --project ...` works from the repository
  root as well as from the project directory.

Manual launch remains available on a booted simulator if preferred:

```bash
xcrun simctl install booted 2_Application/Alis/samples/alis.sample.egg/src/bin/Ios/net10.0-ios/iossimulator-arm64/Alis.Sample.Egg.app
xcrun simctl launch booted com.alis.alis.sample.egg
```

Use `-p:Platform=simulator_x64` for Intel Macs and `-c Ios -p:Platform=arm64` for
device builds.

## Engine export

The export catalog includes these mobile targets:

- `android-arm64` / `android-x64`: `net10.0-android` publish jobs producing signed
  debug APKs in `<output>/<target>/publish`.
- `ios-arm64`: `net10.0-ios` publish job for physical devices. Publishing to a device
  requires a valid Apple code-signing certificate and provisioning profile in the
  active keychain.
- `ios-simulator-arm64` / `ios-simulator-x64`: simulator profiles built with
  `dotnet build` because the iOS SDK refuses to `dotnet publish` simulator RIDs; the
  resulting `.app` bundle is copied into `<output>/<target>/publish`.

Example CLI export of a game project:

```bash
Alis.App.Engine --export android-arm64,ios-simulator-arm64 \
  --project 2_Application/Alis/samples/alis.sample.egg/src/Alis.Sample.Egg.csproj \
  --output Builds
```

The exporter passes `-p:AlisTargetOs=Android|Ios` to every project in the graph so
target OS selection remains stable during MSBuild project-reference evaluation.
Android SDK/JDK directories are taken from `ANDROID_HOME`/`ANDROID_SDK_ROOT` and
`JAVA_HOME` when present, otherwise standard `~/Library/Android/{sdk,jdk}`
locations are used. Export logs record the exact command line and options; mobile
package paths (`.apk` / `.app`) are added to `EngineExportResult.Artifacts`.

## Verification

- All 31 sample projects under `2_Application/Alis/samples/*/src` include an
  `AndroidManifest.xml` template and compile and package for `Android|arm64`
  (signed APK) and `Ios|simulator_arm64` (`.app` bundle) with zero warnings and
  zero errors. The manifest template lets Rider/Xamarin.Android resolve the
  manifest when running a sample and is merged with the shared activity and
  per-project application metadata by the .NET Android SDK.
- All 31 iOS sample apps were installed and launched on the booted iPhone 17 Pro
  simulator (iOS 26.5) and verified still running after startup, including the new
  Pool Legends, Farming Simulator, Spherical, Project Z, Tetris, Pac-Man,
  Minesweeper, Grandmaster Chess, Mechanic Empire, Circuit Master and Breakout
  samples. Built app bundles expose the per-project display names and bundle ids
  from their csproj mobile blocks.
- Android packages were verified with `aapt2 dump badging`: each signed APK uses
  `com.alis.<assembly>`, `minSdkVersion 21`, target API 36, the per-sample label and
  `arm64-v8a` native code. On macOS arm64, the `Alis_Pixel_ARM64` Android 16
  (`arm64-v8a`) emulator launched the Empty sample through `dotnet build -t:Run` and
  the Flappy Bird sample from a standalone `EmbedAssembliesIntoApk=true` APK.
- `ResourceAccessorGenerator` generates `ResourceAnchor` for mobile app heads even
  though the Android/iOS SDKs compile them as Roslyn `DynamicallyLinkedLibrary`;
  `.config/Config.props` exposes `OutputType` and `AndroidApplication` to source
  generators so apps still receive the generated accessor while class libraries skip it.
- iOS Simulator builds launch through `.config/mobile/ios/launch_ios_simulator.sh` via
  `xcrun simctl install`/`launch` on the booted arm64 simulator even when `Simulator.app`
  is not present in the Xcode bundle.
- The Rogue localization fallback uses the generated
  `Alis.Core.Aspect.Memory.Generator.ResourceAnchor.LoadAsset()` accessor to read
  `Alis.Assets.assets.zip` from its own assembly. Sample initialization likewise uses
  `ResourceAnchor.ReadText` for embedded localization tables, so game code contains no direct
  manifest-resource reflection and compiles and runs on both Android and iOS targets.
- Android `EngineExportService` and CLI export paths were exercised end to end and
  produced signed APKs for both Debug and Release configurations.
- Normal desktop/web builds and tests remain unchanged; mobile code is guarded by
  `ANDROID`/`IOS` compilation constants or mobile target framework selection.
