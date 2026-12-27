# Minimal Installer

`1_Presentation/Installer` is a small, dependency-free console installer published beside the Alis app and
invoked by the Hub. It deliberately has no UI, assets, JSON API client, release catalog, or package update
framework.

## CLI

```text
Alis.App.Installer -versionToInstall <version|latest> [-installDir <directory>] [-from <zip|dmg|directory>]
```

- `-versionToInstall` is required unless `-h` / `--help` is shown. `latest` resolves to the latest GitHub release.
- `-installDir` defaults to `Editor` beside the installer.
- `-from` skips downloading and installs a local `.zip`, `.dmg` or directory (used for offline installs and tests).

## Download and install

- Release assets are addressed deterministically instead of querying the GitHub releases API:
  `https://github.com/pabllopf/Alis/releases/<latest/download|download/v<version>>/Alis_<rid>.<ext>`.
  The runtime identifier is `<win|linux|osx>-<x64|x86|arm64|arm>`; macOS uses `.dmg` and Windows/Linux use `.zip`.
  This matches the asset names produced by `Alis.App.Engine.csproj` and the publish workflow.
- Downloads are streamed to a temporary file with a 10-minute timeout and deleted after installation.
- Packages are extracted into a sibling staging directory and swapped into `Editor/v<version>` atomically.
  `.zip` uses `ZipFile`, `.dmg` is mounted read-only with `hdiutil` on macOS, and directories are copied recursively.
- Release publish is blocked in `Debug` through the existing `ALIS001` MSBuild guard.

## Maintenance

- Single source file (`src/Installer.cs`) with the process entry point included; no `Program.cs` wrapper.
- No `System.Text.Json`, API schema, asset-matching rules, or environment-specific release-list handling.
- `InstallerTests` covers argument parsing, version validation, deterministic URL construction, folder/zip
  installation, unsupported packages and an end-to-end local install.
