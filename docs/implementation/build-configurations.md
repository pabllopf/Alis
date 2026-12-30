# Build Configurations and Platforms

All projects in the repository share one configuration matrix so selecting a
configuration and platform in Visual Studio/Rider or from `dotnet` changes the
compiled target framework, runtime identifier and output folder.

## Shared configuration files

- `.config/Config.props` is imported at the top of every `.csproj` (and every
  template in `.config/default/`). It normalizes `Configuration` and `Platform`,
  declares the full configuration/platform lists, resolves the target OS/RID
  and applies the browser profile before project conditions are evaluated.
- `.config/Config.targets` is imported at the end of every project body. It
  collapses multi-target executable projects to one runnable framework when a
  platform is selected (defaulting to `net10.0` when available), adds the shared
  Alis browser host to samples that do not ship their own `web/` folder, and
  configures browser launch metadata.
- `.config/Library.props` keeps the existing packaging, analyzer and project
  reference defaults for the source libraries (`Alis`, `Alis.Core*` and
  `Alis.Extension.*`).
- `.config/web/` contains the shared static browser host (`index.html`,
  `main.js`, `runtimeconfig.template.json` and the Emscripten native bridge)
  used by samples without a custom web host.

## Solution configurations and platforms

Solution configurations: `Android`, `Browser`, `Debug`, `Ios`, `Linux`, `Osx`,
`Release` and `Win`.

Solution platforms: `Any CPU`, `x64`, `x86`, `arm`, `arm64`,
`simulator_arm64`, `simulator_x64` and `wasm`.

The configuration/platform pair resolves as follows:

| Selection | Result |
| --- | --- |
| `wasm` platform (for example `Debug|wasm` or `Release|wasm`) | `browser-wasm` web build |
| `Browser` configuration | `browser-wasm` web build |
| `Osx`, `Win`, `Linux`, `Android`, `Ios` configuration | matching target OS + RID for the selected platform |
| `Debug` / `Release` + architecture platform | host OS + matching RID (`osx-x64`, `osx-arm64`, `win-x64`, `linux-x64`, ...) |
| `Debug` / `Release` + `Any CPU` | normal framework-dependent host build with the existing TFM matrix |

When a platform is selected, runnable projects target one framework so
`dotnet run` and IDE launch do not require `-f`. An explicit `-f` /
`TargetFramework` still wins. Shared libraries remain multi-targeted
(`net8.0;net10.0` for platform-selected Release builds) so both modern
consumers can reference them. When the target OS is `Android` or `Ios`, shared
libraries target `net10.0-android` or `net10.0-ios` respectively, and
sample executables become native mobile app heads through the shared entry files in
`.config/mobile/`; desktop tools (`Alis.App.Installer`, `Alis.App.Engine` and
`Alis.Benchmark`) are excluded from Android/iOS solution builds and keep their
desktop target. The `AlisTargetOs=Android|Ios` global property can be passed
explicitly by tooling (the engine exporter uses it) to keep mobile OS selection
stable across project-reference evaluation.

## Quick web run

For example, to build and launch the Sparta sample in the browser:

```bash
dotnet run --project 2_Application/Alis/samples/alis.sample.ancient.wars.sparta/src/Alis.Sample.Ancient.Wars.Sparta.csproj \
  -c Debug -p:Platform=wasm
```

The project uses the .NET `WasmAppHost`, which serves the generated bundle over
HTTP and prints the local URL. Executable projects include a
`Properties/launchSettings.json` profile setting `ASPNETCORE_URLS` to
`http://127.0.0.1:0`, so this also works without a trusted HTTPS developer
certificate. In an IDE, select `Debug` and `wasm` for the sample and press Run.

Samples with their own `web/` folder (Sparta and Engine) keep their custom host;
all other samples automatically use the shared `.config/web/` host and deploy
their `Assets/` folder next to the bundle.

## Tests and solution builds

Unit-test projects run on the host SDK rather than inside WebAssembly. In
`alis.slnx` and `alis.sln` they map to `Any CPU` and are excluded from solution
builds for non-`Any CPU` platforms; they can still be built and run individually
with the normal `dotnet test` workflow. Under `Android` and `Ios` solution
configurations, test projects and desktop host tools (`Alis.App.Installer`,
`Alis.App.Engine`, `Alis.Benchmark`) follow the mobile project configuration so
their restore assets stay per mobile configuration, while `Config.props` marks
them as desktop-only and `Directory.Build.targets` loads them as empty desktop
shells (no project references or compile items) for mobile configurations. This
prevents desktop tests/tools from referencing mobile-targeting projects, which
would otherwise produce Rider project-load errors (`NU1201`) and repeated
restore/project-model reloads that delay the Android run button. They continue
to load with their normal desktop target frameworks, references and sources in
`Debug`, `Release` and other desktop configurations.

## Mobile targets

Android and iOS builds are selected with the `Android` and `Ios` configurations
plus `arm64`, `x64`, `simulator_arm64` or `simulator_x64` platforms, or with an
`android-*` / `ios-*` runtime identifier. Each sample application `.csproj` also
contains its own `Mobile (Android and iOS)` property group declaring the display
title, `com.alis.<assembly>` application id, version, `SupportedOSPlatformVersion`
(Android `21.0`, iOS `13.0`), `AndroidPackageFormat=apk`, and iOS `UseInterpreter`,
`MtouchLink=None` and `ValidateXcodeVersion=false`; the shared profile in
`.config/Config.props` and `.config/Config.targets` supplies the target framework,
native host and signing-independent simulator defaults. See
[mobile-platforms.md](mobile-platforms.md) for host architecture, touch controls,
APK/app bundle output, signing notes and export targets.
