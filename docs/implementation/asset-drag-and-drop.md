# Asset Drag and Drop into the Scene

Assets from the **Assets** browser can be dragged into the **Scene** viewport:

- Grid tiles (including their file name label) and list rows are drag sources; the browser tooltip and
  selected-file footer show the hint **Drag to the Scene to place**.
- Dropping uses the mouse world position and the editor snap setting, selects the new object, records an
  undo snapshot and is blocked while Play mode is active. Dropping the same payload multiple times creates
  independent objects.
- While an asset hovers over the viewport, the Scene shows a highlighted border, a snapped crosshair, a
  translucent preview (sprite texture or type placeholder) and a localized type/name/coordinate label. In
  Play mode the border turns into a warning with the existing Play-mode guard message.

## Asset placement rules

| Asset kind | Placed result |
| --- | --- |
| Images and sprites | Textured `Rectangle` object with `Renderer` component. Pixel dimensions set the size (capped at 512); sprite sheets slice into frames. |
| Audio (`.wav`, `.ogg`, `.mp3`, etc.) | Named object with an `AudioSource` component and a new `SceneAudioClip` referencing the asset. |
| Plain text (`.txt`, `.md`, `.log`, `.csv`) | `Text` object displaying up to 2048 characters read from the project or embedded asset, plus an `Asset Source` custom component. |
| Video, fonts, scripts, configs, shaders and other files | Named marker object with an `Asset Source` custom component containing `Path` and `Type` properties. |

Sprite sheet grid detection is shared by placement and previews (`EditorIcons.DetectSpriteSheetGrid`):
horizontal strips are inferred from the image aspect ratio, square named sheets use a 4x4 grid, and named
vertical strips use one column with multiple rows.

## Implementation

- `AssetDragDrop` encodes UTF-8 paths in the `ALIS_ASSET` ImGui payload and accepts it with
  `AcceptBeforeDelivery | AcceptNoDrawDefaultRect`, so the Scene can preview hover state and only place the
  object when `Delivery` is true.
- `EditorState.PlaceAsset` performs the type dispatch and placement with existing undo/selection behavior.
- `SceneWindow` renders the drop preview overlay and places the asset at the dropped position.
- `AssetsWindow` uses a full tile + label hit area so dragging starts from the name as well as the thumbnail.
- `EditorIcons.DescribeAssetType` supplies localized type labels shared by the browser tooltip and drop preview.

## Tests

- `AssetPlacementTests` covers horizontal and square sprite sheets, audio clips, text placement, generic
  asset metadata, fallbacks/play guards, sprite-grid detection, payload round-tripping and a native ImGui
  drag from the Assets grid (label area) into the Scene for both sprites and audio, including hover-preview
  non-placement.
- Localization mutation tests share an xUnit `Localization` collection to avoid global language races.
