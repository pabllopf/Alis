# Search Everywhere

The editor search action (toolbar magnifier, `Search` menu action and `Search...` shortcut)
opens a Rider-style Search Everywhere modal implemented in
`1_Presentation/Engine/src/Menus/SearchEverywherePopup.cs` and rendered through
`TopMenuAction.RenderModals`.

## Layout

- Top category tabs: **All**, **Classes**, **Files**, **Symbols**, **Actions** and **Text**.
- An **Include non-project items** checkbox extends the index with repository files when the
  active project is inside an Alis checkout; refresh and preview-pane toggle buttons sit at the
  right of the tab strip.
- A large focused search field spans the popup, with a live result count/spinner badge.
- A scrollable result list shows colored type icons, item names and relative paths or scene
  context; hover and selected states use the editor `SurfaceHover` and `Selection` tokens.
- The preview pane shows syntax-tinted file lines with line numbers around the match, scene
  object details, scene symbol metadata or menu action information.
- The footer shows the selected result path and an **Open In Right Split** action button.
  `Up`/`Down` navigate results, `Enter` opens the selection and `Esc` closes the popup.

## Search sources

- **Classes**: C# `class`, `struct`, `interface`, `enum` and `record` declarations in project
  and optionally repository `.cs` files.
- **Files**: project files and assets (with extension-aware vector icons), filtered by name/path.
- **Symbols**: scene objects, scene materials, sorting layers, animation clips and audio clips.
- **Actions**: every command from `EditorMenuCatalog` with group, shortcut and action id.
- **Text**: line-level case-insensitive text search in scripts, JSON, scenes, configs and other
  text files.
- **All**: combines the categories above, ranks exact/prefix matches first and caps the display at
  240 results.

Indexing and result lists are cached and rebuilt only when the project root, non-project scope,
query or category changes. Opening a result selects scene objects in the Scene window, opens `.cs`
files in the Script Editor, reveals assets in the Assets window or dispatches menu actions via
`TopMenuAction`.
