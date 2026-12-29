# Assets Browser Search

The search field in the Assets window searches the **entire project Assets tree**, not only the
currently open folder.

## Behavior

- Typing in the search bar recursively scans all folders under `Assets/` (including embedded
  assets and browser-local projects) and lists matching files and folders in a dedicated results
  view.
- Matches are case-insensitive and support multiple whitespace-separated tokens: every token
  must appear in either the file/folder name or its relative path (for example
  `Nested DeepAsset` matches `Assets/Data/Nested/DeepAsset.txt`).
- Each result row shows the icon, asset/folder name, full `Assets/...` location and type/size
  metadata. Folder matches are listed first, then files, sorted by relative path.
- Clicking a **file** result clears the search, navigates to the file's containing folder and
  selects the file in place (opening its preview when applicable), with status
  `Located asset: <path>`.
- Clicking a **folder** result clears the search and navigates directly into that folder.
- Clearing the search field (or using its clear button) returns to normal current-folder
  browsing.
- Results are cached by project root, embedded/browser revision and query; cache invalidation
  happens on search edits, `RefreshAssets` (for example after package import) and asset folder
  creation.

The search covers up to 500 results and 32 directory levels to keep large projects responsive.
`.meta`, `.tmp` and `.DS_Store` files remain excluded through the normal Assets listing rules.

## Implementation and tests

The recursive search, result renderer and click navigation live in
`Windows/AssetsWindow.cs` (`CollectSearchItems`, `RenderSearchResults`, `ActivateSearchItem`).
`AssetsWindowSearchTests` verifies cross-directory search from any current folder, multi-token
queries, folder/file result clicks navigating to the correct location and selected file, and
native ImGui rendering of search results.
