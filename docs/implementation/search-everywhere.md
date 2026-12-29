# Search Everywhere

The editor search action (toolbar magnifier, `Search` menu action and `Search...` shortcut)
opens a Rider-style Search Everywhere modal implemented in
`1_Presentation/Engine/src/Menus/SearchEverywherePopup.cs` and rendered through
`TopMenuAction.RenderModals`.

## Layout

- Top category tabs: **All**, **Classes**, **Files**, **Symbols**, **Actions**, **Text**,
  **Assets** and **Scene**. **Assets** limits the list to files under the active project's
  `Assets/` folder; **Scene** limits it to scene objects and scene symbols.
- An **Include non-project items** checkbox extends the index with repository files when the
  active project is inside an Alis checkout; refresh and preview-pane toggle buttons sit at the
  right of the tab strip (wrapping to a second line when the window is narrow).
- A large focused search field spans the popup, with a live result count/spinner badge.
- Each result row is a rich two-line entry: semantic vector icon, title, secondary path or
  scene context, file size/line info and a colored kind badge (`Audio`, `Script`, `GameObject`,
  `Action`, `Class`, etc.). Hover and selected states use the editor `SurfaceHover` and
  `Selection` tokens with an accent marker.
- The preview pane shows a metadata header and syntax-tinted text/source lines around the match,
  scene object details with components, scene symbol metadata or menu action information. Image
  files render a thumbnail when a graphics device is available; audio/video files show media
  metadata and playback instructions instead of binary gibberish; other binary files show a
  clear unavailable preview card.
- The footer shows the selected result path and a contextual action button (`Open Script`,
  `Reveal in Assets`, `Play Audio`, `Play Video`, `Preview Image`, `Select in Scene`,
  `Run Action`, etc.) with the result's activation hint as tooltip.
  `Up`/`Down` navigate results, `Enter` or **double-click** activates the selection and `Esc`
  closes the popup.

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
query or category changes. Indexing skips `.meta` sidecars, temporary files, hidden system files,
build output and generated artifact folders.

## Activation and navigation

Double-clicking (or pressing `Enter` on) a result routes to the right editor surface and closes
the popup:

- **Assets and files under `Assets/`** call `AssetsWindow.RevealAsset`: navigate to the asset's
  folder, select it in the Assets window and close any stale preview. Generic assets focus the
  Assets window.
- **Scripts** (`.cs` file results, class declarations and script text matches) open or focus the
  script in the Script Editor, jumping the caret to the matched line when available. The script
  is also selected in the Assets window when it lives under `Assets/`.
- **Scene objects** select the live object, frame it in the Scene view, clear the Hierarchy
  filter/expand ancestors via `SolutionWindow.RevealObject`, and show/focus the Scene, Hierarchy
  and Inspector windows together.
- **Audio assets and audio-clip symbols whose resource exists in the project** reveal/select the
  file in the Assets window and start playback in the Audio Player window.
- **Video assets** reveal/select the file in the Assets window and open/play it in the Video
  Player window.
- **Images** reveal/select the file in Assets and open it in the Preview window (with a thumbnail
  in the search preview pane when available).
- **Scene symbols** without a project asset (materials, sorting layers, animation clips) focus the
  Scene window and report the selected symbol.
- **Menu actions** dispatch through `TopMenuAction.ExecuteMenuAction`.
- **Documentation markdown** results outside the project open in the Help documentation viewer;
  other non-project files report that they are outside the active project's Assets folder.
