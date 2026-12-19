# MacOpenGLContext.cs

- **File**: `4_Operation/Graphic/src/Platforms/Osx/Native/MacOpenGLContext.cs`
- **Coverage before**: 0.0% (file absent from OpenCover because of `ExcludeFromCodeCoverage`; existing
  `[MacOsOnly]` facts returned early because the startup hook was never enabled by the test host).
- **Coverage after**: 100% line coverage (36/36 sequence points), 0 branches in file.
- **Report**: `.test/macgl-verify/a1efe4bd-bdf0-4104-b3bf-b40952561c4f/coverage.opencover.xml`
- **Tests added**: `Bootstrap_InitializesContextOnMainThread` in
  `test/Platforms/Osx/Native/MacOpenGLContextExecutionTests.cs`. The six pre-existing macOS facts now
  assert real state because the bootstrap runs.
- **Changes**:
  - `test/macgl.startup.runsettings` sets `DOTNET_STARTUP_HOOKS=Alis.Core.Graphic.Test` and
    `ALIS_MACWINDOW_HOOK=1` so `StartupHook.Initialize()` runs on the process main thread (required by
    AppKit) before the testhost entry point.
  - `test/Alis.Core.Graphic.Test.csproj` picks that runsettings file up on macOS, so the mandatory
    `dotnet test --collect` command needs no extra arguments.
  - Removed `ExcludeFromCodeCoverage` from the production class; it hid all 36 sequence points from
    coverlet and made the 0.0% figure permanent regardless of tests.
- **Test result**: `dotnet test -f net8.0 -c Debug ./4_Operation/Graphic/test/Alis.Core.Graphic.Test.csproj --collect "XPlat Code Coverage;Format=opencover" --results-directory ./.test/macgl-verify`
  -> 1561 passed, 613 skipped, 0 failed.
- **Status**: COMPLETED
