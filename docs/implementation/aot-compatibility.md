# NativeAOT and trimming compatibility

Date: 28/12/2026.

## Goal

`Alis.App.Engine` and the libraries compiled into its NativeAOT publish graph must avoid
runtime reflection metadata, dynamic code generation and trimming hazards while preserving
compatibility from `netstandard2.0` through `net10.0` and the supported desktop/browser hosts.

## Changes

- **Engine build enforcement**: `Alis.App.Engine.csproj` now always enables
  `RunAnalyzersDuringBuild`, `EnableAotAnalyzer` and `EnableTrimAnalyzer`, so the Alis
  `ALIS001`–`ALIS010` analyzers and the .NET AOT/trim analyzers run during normal Engine builds.
- **Analyzer precision**: `AotReflectionAnalyzer` no longer uses the broad identifier/member-access
  text heuristics that flagged ordinary `GetType()` calls. It still reports metadata-bearing
  reflection APIs (including `Type.Name`, `Type.FullName` and `MemberInfo` members) while allowing
  metadata-free runtime type flags such as `IsEnum`, `IsValueType`, `IsArray` and `IsInterface`.
  The analyzer now skips generated source (for example System.Text.Json metadata emitters), allows
  `JsonSerializer` overloads receiving `JsonTypeInfo`/`JsonSerializerContext` metadata, and matches
  `System.Text.Json.JsonSerializer` exactly so `JsonSerializerOptions` calls are not misreported.
- **Source-generated JSON persistence**: Farming Simulator, Pool Legends, Spherical and Project Z
  use `JsonSerializerContext` metadata (`FarmJsonContext`, `PoolJsonContext`,
  `SphericalJsonContext`, `ProjectZJsonContext`) for every serialize/deserialize call. Project Z
  adds `Core/ProjectZJsonContext.cs` covering saves and settings; no persistence path uses
  reflection-based `JsonSerializer` overloads.
- **AOT-safe sample localization and asset access**: `ResourceAccessorGenerator` now emits
  `ResourceAnchor.ReadText` alongside `LoadAsset`; `SampleLocalization` accepts a
  `Func<string, string>` reader and all sample directors pass `ResourceAnchor.ReadText`, removing
  `Type.Assembly` from game code. Rogue localization uses the generated `LoadAsset` archive
  accessor. The assembly-based overload remains for tests/compatibility. Generated accessibility
  output is marked generated and skipped by the ALIS analyzer. Mobile SDKs compile app assemblies
  as Roslyn `DynamicallyLinkedLibrary`, so the generator also reads compiler-visible
  `OutputType` and `AndroidApplication` MSBuild properties and accepts mobile app projects while
  keeping class-library generation disabled.
- **Core sample without metadata lookups**: `Alis.Core.Sample` formats exception names through a
  pattern-matching `ExceptionNames` helper instead of `GetType().Name`, uses the generated
  `CoreModuleManifest.AssemblyName` instead of `Assembly.GetName()`, and checks the interface flag
  through the analyzer-safe `Type.IsInterface`/`Type.IsAbstract` properties. Spherical renamed the
  `dynamic` boolean parameters in `PhysicsWorld` to `isDynamic`, removing the false-positive
  `ALIS006` keyword report.
- **AI extension URI and disposal cleanup**: OpenCode-provider settings, chat endpoints, MCP
  transport/resource metadata and the HTTP MCP server expose `System.Uri` values (while JSON
  wire format remains string-based), MCP resource identifiers preserve original URI text, and the
  synchronous HTTP send helper uses `HttpClient.Send` on modern TFMs to clear CA2025 disposal
  diagnostics.
- **Exception diagnostics without reflection**: Engine diagnostics, scripting errors and browser
  frame errors use `EngineExceptionNames` instead of `Exception.GetType().Name`. Log formatters use
  the equivalent `ExceptionTypeNames` helper, preserving common BCL exception names without runtime
  metadata lookup.
- **Generic enum APIs**: Engine runtime code uses the generic `Enum.GetValues<T>`,
  `Enum.GetNames<T>`, `Enum.Parse<T>` and `Enum.IsDefined<T>` overloads. Shared libraries use a
  guarded generic `IsDefined` helper with a legacy fallback for pre-.NET 5 targets.
- **Unsafe native pointer reads**: UI vector/range readers copy unmanaged bytes and decode values
  with `Unsafe.ReadUnaligned<T>` inside `NativePointerReader`; this avoids both the
  `Marshal.PtrToStructure(IntPtr, Type)` AOT warning and the generic trimming annotation warning.
  Null-terminated UTF-8 strings are decoded portably so `netstandard2.0`/`net461` builds compile
  without `Marshal.PtrToStringUTF8`.
- **Platform guards**:
  - `WebAssemblyPlatformIntegration` stores factory delegates (`Func<INativePlatform>`) instead of
    `Type` instances, keeps the built-in WebAssembly platform AOT-safe, adds an explicit factory
    registration overload and guards the legacy `Type` overload with `RuntimeFeature.IsDynamicCodeSupported`.
  - The Windows WASAPI session-volume COM path is skipped when dynamic code is unsupported and
    suppresses the justified `IL2072` warning at that guarded call site.
  - `RequiresDynamicCode`/`RequiresUnreferencedCode` annotations are compile-conditioned for
    `netstandard2.0` compatibility, and `RuntimeFeature` access is wrapped in `NET5_0_OR_GREATER`
    guards where shared libraries multi-target older frameworks.
- **Embedded localization resources**: `EngineLocalization` keeps using embedded manifest JSON
  catalogs, with a locally scoped `ALIS001` suppression explaining that embedded manifest resources
  are preserved by NativeAOT/trimming and are not runtime type discovery.

## Verification

The following checks were run successfully on `osx-arm64` with the .NET 10 SDK:

```bash
# Engine Release build with Alis + AOT + trim analyzers active
dotnet build 1_Presentation/Engine/src/Alis.App.Engine.csproj -c Release -v minimal --nologo

# Full solution Debug build
dotnet build alis.slnx -c Debug -v minimal --nologo

# NativeAOT desktop publish with per-warning trim diagnostics
dotnet publish 1_Presentation/Engine/src/Alis.App.Engine.csproj \
  -c Release -r osx-arm64 --self-contained true \
  -p:TrimmerSingleWarn=false -v minimal --nologo

# WebAssembly publish
dotnet publish 1_Presentation/Engine/src/Alis.App.Engine.csproj \
  -c Release -r browser-wasm --self-contained true -v minimal --nologo

# Legacy/multi-TFM compatibility checks
dotnet build 1_Presentation/Extension/Graphic/Ui/src/Alis.Extension.Graphic.Ui.csproj \
  -c Release -f netstandard2.0 -v minimal --nologo
dotnet build 4_Operation/Graphic/src/Alis.Core.Graphic.csproj \
  -c Release -f netstandard2.0 -v minimal --nologo
dotnet build 4_Operation/Audio/src/Alis.Core.Audio.csproj \
  -c Release -f netstandard2.0 -v minimal --nologo
```

Results:

- Engine Release build: **0 warnings / 0 errors** including `ALIS`, `IL` and `SYSLIB` diagnostics.
- Full `alis.slnx` Debug build: **0 warnings / 0 errors**.
- NativeAOT `osx-arm64` publish produced the native Mach-O executable with **0 `IL`/`ALIS` trim
  warnings** when `TrimmerSingleWarn=false`. Running `./Alis.App.Engine info` reported
  `rid: osx-arm64`, `aot: True`, `build: Release` and `publishable: true`.
- WebAssembly `browser-wasm` publish produced the app bundle successfully.
- `Alis.Extension.Graphic.Ui`, `Alis.Core.Graphic` and `Alis.Core.Audio` Release builds succeeded for
  `netstandard2.0`, `net10.0` and `net461` (they also build for `net8.0`).

## Solution-wide analyzer pass

The complete solution was verified with the ALIS reflection/serialization analyzers and
`.NET` quality analyzers explicitly enabled:

```bash
dotnet restore alis.slnx
dotnet build alis.slnx -c Debug -v:q --nologo
dotnet build alis.slnx -c Debug -p:RunAnalyzersDuringBuild=true -p:RunAnalyzers=true -v:q --nologo
```

Results:

- Full `alis.slnx` Debug build: **0 warnings / 0 errors**.
- Full solution with `RunAnalyzersDuringBuild=true`: **0 `ALIS`, `CA`, `SYSLIB` or `IL`
  diagnostics** across all sample, library, engine and test projects.
- Every sample application source project also passed an individual `net10.0` analyzer
  build, confirming that none of the sample directors, save systems, Spherical physics or
  Rogue localization contain reflection, `dynamic` or reflection-serializer diagnostics.
- All 23 `SampleLocalization` directors compile through `ResourceAnchor.ReadText`, and
  `Alis.Sample.Rogue` builds for `Ios|simulator_arm64` with the generated
  `ResourceAnchor.LoadAsset()` fallback. Representative `Asteroid` iOS and `Pool Legends`
  Android `arm64` mobile builds remain clean after the changes.
- `Alis.Sample.ProjectZ.Test` (51), `Alis.Sample.Spherical.Test` (23),
  `Alis.Sample.PoolLegends.Test` (51) and `Alis.Sample.FarmingSimulator.Test` (28) pass on
  both `net8.0` and `net10.0`; `Alis.Sample.Rogue.Test` (30) passes on `net8.0`;
  `Alis.Extension.Ai.Agent.Test` (27) passes on `net8.0`; Engine Agent tests (28) and
  `MobilePlatformTests` (3/3) pass on `net8.0`; `Alis.Core.Sample` reports 41/41 checks
  passed on `net10.0`.

## Test evidence

- `Alis.App.Engine.Test` (`net8.0`): **2385 passed / 0 failed**.
- `Alis.Extension.Graphic.Ui.Test` pointer/vector focused run: **98 passed / 0 failed**.
- `Alis.Core.Graphic.Test` WebAssembly integration focused run: **48 passed / 0 failed**.
- `Alis.Core.Audio.Test` Windows player focused run: **121 passed / 0 failed**.
- `Alis.Core.Aspect.Logging.Test` formatter focused run: **32 passed / 2 skipped / 0 failed**.
