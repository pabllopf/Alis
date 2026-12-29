# Engine Script Editor

The engine includes an integrated C# script editor so a complete project can be opened, edited
and saved from inside the editor without switching to an external IDE or text editor.

## Access

- Open the **Script Editor** tool window from the left tool strip.
- Use **Tools → Open Script Editor**, **Window → Script Editor**, **File → New Script**,
  **File → Save Script** or **File → Save All Scripts**.
- Double-click any `.cs` file in the **Assets** window to open it in the editor.
- Use the **Scripts** section in the **Project** window to browse and open project scripts or
  create a new script.

## Script layout

- New scripts are created in `Assets/Scripts/` with a sanitized `.cs` file name and a compilable
  `SceneScriptBehaviour` template.
- Every `.cs` file inside the active project can be listed and opened from the project script
  panel. Files under `bin`, `obj`, `.git` and `node_modules` are skipped.
- The Debug-only embedded sample project includes `Assets/Scripts/PlayerController.cs`.
  Release builds do not expose the sample project or sample scene.
- Desktop projects read and write files directly in the project folder. Browser hosts persist the
  same project-relative script paths in `localStorage` through the Engine2D storage bridge.

## Editing features

- Full C# source editing in a custom immediate-mode code surface with line numbers, current-line
  highlighting, selection highlight and horizontal/vertical scrolling. Settings → **Code Editor**
  toggles line numbers, and hiding them reclaims the gutter width for code and selection.
- Syntax highlighting for C# keywords, type names, method calls, strings, character literals,
  numbers, comments, preprocessor directives and punctuation. Settings → **Code Editor** can turn
  highlighting off, and Settings → **Colors** customizes every syntax token color through the
  shared `EditorTheme` palette.
- Normal text editing: click and drag selection, double-click word selection, Shift selection,
  copy/cut/paste, select all, undo/redo with a 256-step history and dirty-state tracking.
- C#-oriented input: auto-indent after `{`, smart newline between braces, four-space Tab and
  Shift+Tab indentation for selections, auto-closing `{}`/`()`/`[]`/`""`/`''` pairs, paired
  Backspace deletion and closing-character skip. Auto-closing pairs can be disabled in Settings →
  **Code Editor** for plain character insertion.
- Keyboard shortcuts: `Ctrl/Cmd+S` save, `Ctrl/Cmd+F` find, `Ctrl/Cmd+Z` undo, `Ctrl/Cmd+Shift+Z`
  or `Ctrl/Cmd+Y` redo, `Ctrl/Cmd+A` select all, `Ctrl/Cmd+C/X/V` clipboard, word movement with
  `Ctrl/Cmd+Left/Right`, Home/End, Page Up/Down and `Esc` to leave the surface.
- Find bar with next/previous navigation, match-case option and match count.
- Multiple open script tabs with modified markers and an unsaved-changes confirmation dialog when
  closing a dirty document.
- Script list filter, new-script dialog, save, save all, reload, undo/redo and status bar with
  line, column, indentation, encoding, language and file state.

## Architecture

- `Editor/CodeEditorDocument.cs`: document text model, line index, cursor/selection, editing
  operations, indentation, find/count and undo/redo history.
- `Editor/CSharpSyntaxHighlighter.cs`: tokenizes C# source into colored token ranges.
- `Editor/CodeEditorView.cs`: renders the editor surface and processes mouse and keyboard input.
- `Editor/ScriptStorage.cs`: project script discovery, safe path validation, file/localStorage
  read/write/create/delete and the default C# behaviour template.
- `Windows/ScriptEditorWindow.cs`: tool window layout, tabs, dialogs, find bar, status bar and
  integration with the editor toolbar, project window and asset browser.

The feature is covered by unit and native ImGui rendering tests in
`test/Editor/ScriptEditorTests.cs`.
