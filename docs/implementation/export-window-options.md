# Export Window and Build Options

The **Export / Build** window supports choosing the export destination and configuring project
compilation options before queuing any target.

## Export directory

- The **Output directory** section has an editable path field, a **Browse...** native folder
  picker (through the optional File Dialog extension), **Reset default** to return to
  `<workspace>/Builds`, and **Open folder** to reveal the destination in the host file manager.
- A custom path is preserved across renders and is passed to `EngineExportRequest.OutputRoot`.
- Missing destinations are created by the export service; the window shows a hint when the
  selected folder does not exist yet.
- Each target still writes to `<outputRoot>/<targetId>/publish`, with the log at
  `<outputRoot>/<targetId>/export.log` and an optional zip archive in the root.
- Mobile targets are included in the catalog: `android-arm64`, `android-x64`,
  `ios-arm64`, `ios-simulator-arm64` and `ios-simulator-x64`. Android emits APKs;
  iOS device builds publish an app bundle, while simulator targets run a build
  and copy the `.app` bundle into the publish folder. See
  [mobile-platforms.md](mobile-platforms.md).

## Build options

- **Configuration**: `Release` (default) or `Debug`. Debug exports pass
  `-p:AllowDebugPublish=true` and are clearly marked as diagnostic-only builds that cannot be
  distributed.
- **NativeAOT**: `Auto (target default)`, `Enabled` or `Disabled`. Auto uses the host target
  default; WebAssembly and Debug builds always force AOT off, and framework-dependent
  (`Self-contained` off) builds also disable AOT.
- **Self-contained**: passes `--self-contained true|false`.
- **Single-file executable**: passes `-p:PublishSingleFile=true`.
- **Trim unused assemblies**: passes `-p:PublishTrimmed=true`.
- **Verbosity**: `quiet` (default), `minimal`, `normal`, `detailed` or `diagnostic`, mapped to
  `-v:<level>`.
- **Archive output (.zip)** and **Reset build options** are available beside the build flags.

All selected options are also recorded in the `[export] options:` line of the export log.
`ExportWindow.CreateExportRequest(targetId)` builds the exact request used by the queue and is
covered by unit tests.

## Browser builds

Publishing requires the desktop `dotnet` SDK. In browser builds the window shows an explanatory
warning, disables **Browse...**, **Export All** and per-target export buttons, and
`EngineExportService.ExportAsync` keeps its browser guard as a final safety net instead of
attempting a desktop process. The **Open folder** action is also disabled in the browser.

## CLI flags

The `--export` command supports the same switches:

```sh
Alis.App.Engine --export windows-x64 \
  --output /path/to/Builds \
  --configuration Release \
  --self-contained \
  --single-file \
  --trim \
  --verbosity normal \
  --no-archive
```

Use `--project`, `--project-root`, `--aot` / `--no-aot` and `--no-self-contained` as
before. Both `--configuration` and `--verbosity` are normalized to supported values.

## Tests

`test/Export/EngineExportTests.cs` covers option-to-MSBuild argument generation, invalid
normalization, the render path with all options enabled, request creation and reset behavior.
