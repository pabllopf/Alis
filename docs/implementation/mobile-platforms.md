# Mobile Platforms (Android and iOS)

ALIS ships with native Android and iOS application profiles so every sample under
`2_Application/Alis/samples` can be built and launched without adding a per-sample
platform head, and games exported through the engine can target mobile devices.

## Implementation plan and status

| Area | Implementation | Status |
| --- | --- | --- |
| Build matrix | Shared `.config/Config.props`, `Library.props` and `Config.targets` select `net10.0-android` / `net10.0-ios` for configuration (`Android` / `Ios`), platform (`arm64`, `x64`, `simulator_arm64`, `simulator_x64`) or RID (`android-*`, `ios-*`) selection. `AlisTargetOs=Android|Ios` is an explicit global override used by the exporter. | Done |
| Shared libraries | `Alis`, `Alis.Core*` and `Alis.Extension.*` retarget to the mobile TFM when the target OS is mobile; desktop/web builds remain unchanged. | Done |
| Android host | `.config/mobile/android/AlisMainActivity.cs` launches `AlisAndroidActivity`, which hosts a `GLSurfaceView` (GLES3), forwards lifecycle, touch and hardware back/key events, and invokes the sample's `Program.Main` by reflection. | Done |
| iOS host | `.config/mobile/ios/AlisMobileMain.cs` and `Info.plist` launch `AlisIosAppDelegate`, which hosts a `GLKViewController`/`GLKView` (EAGL OpenGL ES 3), forwards multi-touch and invokes `Program.Main` by reflection. | Done |
| Graphics | `AndroidNativePlatform` resolves GLES through `eglGetProcAddress` with `libGLESv3`/`libGLESv2` `dlsym` fallback; `IosNativePlatform` resolves GLES through `dlsym`/OpenGLES framework. `Gl.WebGLMode=true` selects GLSL ES 3.00 shaders. `ContextHandler.StepMobileFrame()` drives one engine frame per native draw callback. | Done |
| Touch controls | Shared `MobileNativePlatformBase` maps touches outside virtual controls to the mouse pointer/left button (menus stay clickable). Bottom-left D-pad emits `W/A/S/D` and arrow keys, bottom-right `A` emits `Spacebar`/`Enter`, `E` emits `E`/`F`, and top-left `II` emits `Escape`. The controls are drawn by `GraphicManager.RenderUiOverlay()`. | Done |
| Audio | `AndroidPlayer` uses `Android.Media.MediaPlayer`; `IosPlayer` uses `AVFoundation.AVAudioPlayer`. `Player.CheckOs()` selects them on the matching mobile target. | Done |
| Platform services | `PlatformLauncher.OpenUrl` uses Android `Intent`/`Uri` and iOS `UIApplication.OpenUrl`. | Done |
| Engine export | `EngineExportService` exposes `android-arm64`, `android-x64`, `ios-arm64`, `ios-simulator-arm64` and `ios-simulator-x64` targets. Android produces APKs, iOS device builds publish an app bundle, and simulator builds use `dotnet build` and package the `.app`. CLI and Export window list them automatically. | Done |
| Tests and docs | Host-side touch/input tests, export target/argument tests, mobile config/implementation contract tests and this document. | Done |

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

iOS Simulator (on Apple Silicon):

```bash
dotnet build 2_Application/Alis/samples/alis.sample.egg/src/Alis.Sample.Egg.csproj \
  -c Ios -p:Platform=simulator_arm64
```

Install and launch on a booted simulator:

```bash
xcrun simctl install booted 2_Application/Alis/samples/alis.sample.egg/src/bin/Ios/net10.0-ios/iossimulator-arm64/Alis.Sample.Egg.app
xcrun simctl launch booted com.alis.alis.sample.egg
```

Use `-p:Platform=simulator_x64` for Intel Macs and `-c Ios -p:Platform=arm64` for
device builds. The shared iOS profile sets `ValidateXcodeVersion=false` so local
builds also work when the installed Xcode is newer than the .NET iOS workload
expects. `UseInterpreter=true` keeps dynamic GL entry-point delegates working on
iOS while `MtouchLink=None` and `PublishTrimmed=true` satisfy the iOS SDK rules
without trimming engine reflection.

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

- All 20 sample projects under `2_Application/Alis/samples/*/src` compile and
  package for `Android|arm64` (APK) and `Ios|simulator_arm64` (`.app` bundle).
- All 20 iOS sample apps were installed and launched on an iPhone 17 Pro iOS 26.5
  simulator without crash. The Egg sample main menu rendered with GLES3 shaders
  and the virtual touch controls overlay, including the exported game bundle.
- Android `EngineExportService` and CLI export paths were exercised end to end and
  produced signed APKs for both Debug and Release configurations. No Android
  emulator was available on the verification machine, so Android runtime launch
  should be checked on a device/emulator when available.
- Normal desktop/web builds and tests remain unchanged; mobile code is guarded by
  `ANDROID`/`IOS` compilation constants or mobile target framework selection.
