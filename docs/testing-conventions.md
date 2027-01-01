# Alis Testing Conventions

This document records the accepted test conventions for the Alis monorepo and the
quality rules used by the test-quality analysis.

## Test framework and target frameworks

- Unit tests use xUnit (`[Fact]`, `[Theory]`) with Moq for interaction tests.
- Test projects multi-target `net8.0;net10.0`. Run the default quality gate on
  `net10.0` (`dotnet test -f net10.0`); `net8.0` remains supported for
  compatibility. Test output paths include the target framework
  (`bin/<Configuration>/<RuntimeIdentifier>/lib/<TargetFramework>/`).
- To exercise legacy library compilation while keeping the xUnit host runnable,
  pass `-p:AlisTestLibraryTargetFramework=netstandard2.0`. The test host stays on
  `net10.0`, but the referenced source library is restored and compiled for
  `netstandard2.0` (including transitive framework libraries), and the test
  compilation defines `NETSTANDARD2_0` so existing conditional guards match the
  library build. Use it for realistic coverage of `#if NETSTANDARD2_0`,
  `#if !NET5_0_OR_GREATER` and fallback implementation branches:

```text
dotnet test <test-project> -f net10.0 -p:AlisTestLibraryTargetFramework=netstandard2.0 --collect:"XPlat Code Coverage"
```

  Legacy runs isolate assets, outputs and TRX results under
  `obj/<Configuration>-netstandard2.0/`,
  `bin/<Configuration>/<RuntimeIdentifier>/lib/<TargetFramework>/netstandard2.0/`
  and `.test/<TargetFramework>/netstandard2.0/`. Sample tests, Engine,
  Installer, Benchmark and the net8-only Direct3D/Metal/OpenGL/Vulkan backend
  extension tests remain on their modern target frameworks because their source
  projects do not ship a `netstandard2.0` target.
- Platform/native-dependent tests must use the existing conditional attributes
  (`Require*Fact`, `UnixOnly`, `WindowsOnly`, `MacOsOnly`, `RequiresDisplay`,
  `NativeImGuiFact`) so missing native libraries skip instead of failing.
- Integration/display tests are tagged with `[Integration]`, `[Requires*]` or
  `[RequiresDisplay]` and are reported separately from unit tests.
- Generated code and members marked `[ExcludeFromCodeCoverage]` are excluded from
  coverage targets.

## Naming

- Preferred pattern for new tests: `Should<Expected>When<Condition>`, for example
  `ShouldReturnZeroWhenQueueIsEmpty`.
- Legacy tests use the repository's original `Subject_Action_Condition` style
  (for example `Enqueue_WithValidItem_AddsNode`). This style remains accepted for
  existing tests; renaming legacy tests is not required. New tests should prefer
  the `Should...When...` pattern and describe the observable behavior.

## Test quality rules

- Prefer `[Theory]` with boundary `[InlineData]` rows (`0`, `-1`, `1`, min/max,
  empty/null where applicable) over many near-identical `[Fact]` tests.
- Keep one behavior per test; asserted outcomes are required for behavior tests.
  Tests whose purpose is to assert that a call does not throw may use
  `Record.Exception`/`Assert.Null`, but should still assert state or output where
  possible.
- Do not use `Thread.Sleep`, `Task.Delay`, `DateTime.Now`, `DateTime.UtcNow` or
  `DateTimeOffset.Now` in new tests. Inject fixed timestamps, use the existing
  mock time trackers, or synchronize with events/`TaskCompletionSource` and
  `SpinWait`/polling with a bounded timeout for legacy timing tests.
- Exception paths require `Assert.Throws`/`Assert.ThrowsAsync` (or an explicit
  `Record.Exception` assertion) for the documented exception type.
- Avoid over-mocking; mock only external boundaries and verify observable
  behavior.
- To refresh coverage locally:

```text
dotnet test <test-project> -f net10.0 --collect:"XPlat Code Coverage"
```

## Process-wide state isolation

- Tests must not leak process-wide configuration between assemblies or test
  classes. Save/restore or reset `GraphicsRenderConfiguration`,
  `AudioConfiguration`, `EngineRuntimeSettings` and `Loc` language state in a
  `finally` block whenever a test changes them.
- Engine UI tests create fresh native ImGui contexts through `NativeImGuiSession`;
  the session resets transient menu, modal, search and dialog state on create and
  dispose, and native-dependent tests skip when the loaded `cimgui` library does
  not match the wrapper contract.
- Preference and storage tests must redirect local application data to a
  temporary directory (for example with `Engine2DPlatform.SetBrowserOverride`)
  instead of reading or writing the real user profile.
- Unit tests must not create real native windows or initialize OS graphics
  sessions. Clear and restore `GraphicsBackendRegistry` registrations when
  testing backend selection.
- Startup hooks referenced through `DOTNET_STARTUP_HOOKS` must declare the
  `StartupHook` class in the global namespace; .NET resolves that exact
  assembly-level type name before the test host entry point.
