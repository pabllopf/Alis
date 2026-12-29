# Alis Asset Packages

The editor can create and load portable Alis asset packages with the `.alispkg` extension.
Packages are ZIP archives containing a deterministic manifest, selected source assets and their
optional `.meta` metadata sidecars. They make it possible to share sprites, audio, data files,
scripts and scenes between Alis projects without copying folder trees manually.

## Menu and dialog access

- **Assets → Export Package...** opens the Export Package dialog.
- **Assets → Import Package...** opens the Import Package dialog.
- The **+** menu inside the Assets window exposes the same two actions.

Both menu actions focus the Assets window and render their modal dialog from
`TopMenuAction.RenderModals`. Package dialogs require the desktop editor and a project folder;
browser hosts report that desktop editor access is required.

### Export Package dialog

The export dialog lists every source asset under the project `Assets/` directory (sorted by
path, excluding `.meta` sidecars, temporary files, hidden files, `Assets/Generated/` derived
artifacts and `.alispkg` files).

- Preselection uses the selected asset when one is selected; otherwise every file in the
  current Assets folder, otherwise all assets.
- The asset list supports per-file checkboxes, **Select all**, **Select none** and **Select
  current folder**.
- Package details include name, version, author and description. Changing the name or version
  while the package file name is still automatic updates the suggested `.alispkg` file name.
- The output folder defaults to `<project>/Builds/Packages` and can be edited directly or chosen
  with the desktop folder picker. The package file name is editable.
- Clicking **Export Package** writes the archive atomically through a temporary file and reports
  the asset count and destination in the status bar and Notifications timeline.

### Import Package dialog

The import dialog accepts a package path (editable or chosen with the desktop file picker) and
inspects the package before import. The preview shows the package name, version, author, engine
version, creation timestamp, description, asset count, total size and the asset list.

A conflict policy controls what happens when a packaged path already exists in the project:

| Policy | Behavior |
|---|---|
| **Skip existing** (default) | Leave the existing project files untouched and skip that asset. |
| **Overwrite existing** | Replace the source file; preserve an existing project `.meta` sidecar so existing scene references keep their GUID. |
| **Keep both (rename)** | Import under a numbered name such as `Hero (1).png` or `Main (1).scene.json`. |

After a successful import the asset browser, preview cache and texture caches are refreshed, the
status bar reports imported/renamed/skipped counts and a Notifications entry is added.

## Package format

A `.alispkg` file is a standard ZIP archive:

```text
alis-package.json
payload/Assets/Sprites/Hero.png
payload/Assets/Sprites/Hero.png.meta
payload/Assets/Scripts/Player.cs
```

`alis-package.json` is deterministic JSON with this shape:

```json
{
  "Format": "alis.asset-package",
  "FormatVersion": 1,
  "Name": "Hero Pack",
  "Version": "1.2.3",
  "Author": "Author",
  "Description": "Reusable hero assets.",
  "CreatedUtc": "2026-01-02T03:04:05Z",
  "EditorVersion": "1.5.6",
  "Assets": [
    {
      "Path": "Assets/Sprites/Hero.png",
      "Size": 8,
      "Sha256": "…64 uppercase hex characters…",
      "HasMeta": true,
      "MetaSize": 512,
      "MetaSha256": "…64 uppercase hex characters…"
    }
  ]
}
```

All asset paths are project-relative and must stay under `Assets/`. Source and metadata files
are recorded with their uncompressed sizes and SHA-256 hashes; import verifies both before
writing or replacing any project file. Older or newer incompatible format versions are rejected
with a clear error.

## Service API

`Packages/AssetPackageService.cs` provides the AOT-safe implementation used by the dialogs and
available to tools/tests:

- `ListProjectAssets(projectRoot)` returns sorted source asset paths under `Assets/`.
- `Export(projectRoot, outputPath, options, out result, out error)` validates selected paths,
  computes hashes, creates the manifest and writes the archive atomically. The `.alispkg`
  extension is appended when missing.
- `TryInspect(packagePath, out manifest, out error)` reads the manifest and checks that every
  declared payload entry exists with the expected uncompressed length.
- `Import(projectRoot, packagePath, conflictPolicy, out result, out error)` verifies every
  entry checksum into staging, then commits files with rollback on failure.
- `SerializeManifest` / `TryDeserializeManifest` provide deterministic manifest encoding and
  validation.
- `SuggestPackageFileName(name, version)` builds a safe default file name.

## Safety and metadata rules

- Absolute paths, `..` segments, backslashes, drive/colon paths, control characters and
  duplicate paths are rejected for both export input and imported manifests/archives.
- Archive entries with unsafe paths or duplicate names are rejected; only manifest-declared
  entries are extracted.
- Package limits: 4096 assets, 256 MB per source/metadata file, 2 GB total uncompressed payload
  and 4 MB manifest.
- Every imported payload entry is streamed to a temporary staging directory while its SHA-256 is
  computed and compared against the manifest. Nothing is written to the project until all entries
  verify.
- Staged files are committed with backups of overwritten files; IO failures roll back created
  files and restore backups.
- When a package includes valid `AssetMetadata` sidecars and the asset keeps its original
  identity, its `AssetId` is preserved. When **Keep both** renames an asset or an imported GUID
  already exists in the project, the metadata is remapped to a new asset GUID, sub-asset GUIDs
  are regenerated, derived artifacts/import key are cleared so the normal asset pipeline can
  reimport it, and the new GUID is reserved to avoid duplicates inside the same import.
- Overwriting an existing `.meta` path deliberately keeps the project's existing sidecar to
  preserve scene references; the normal reimport path can refresh derived metadata.

The feature is covered by `test/Packages/AssetPackageTests.cs` for export/inspect/import
round-trips, conflict policies, metadata GUID preservation/remapping, corrupt/unsafe package
rejection, menu/dialog state, dialog execution and native ImGui rendering.
