# Image and Video Preview Orientation

Preview windows, asset thumbnails and sprite previews draw textures with the standard ImGui UV
mapping (`(0,0)` at the top-left, `(1,1)` at the bottom-right). OpenGL/WebGL sample row zero of
an uploaded texture at `v=0`, so every decoded image and video frame must reach the texture
uploader in top-down row order.

## Image decoding

- PNG and JPEG decoders already produce top-down RGBA rows.
- BMP files with a positive height store rows bottom-up. `Image.LoadFromStream` now records the
  sign of the BMP height and vertically normalizes bottom-up files after decoding, so all BMP
  compression modes (RGB/indexed, bitfields, RLE8 and RLE4) return the same top-down layout as
  PNG/JPEG.
- BMP files with a negative height are already top-down and are not flipped again.
- RLE8 encoded runs now repeat the packet's palette index for the full run length (instead of
  consuming following stream bytes as palette indices), and end-of-bitmap/delta records are
  bounds-checked. Indexed RLE8 wall tiles and menu backgrounds therefore decode to their real
  palette colors before the top-down row normalization.
- This fixes image thumbnails, the **Preview** window, sprite-sheet previews and scene sprites
  that use BMP textures, while keeping PNG/JPEG previews upright on macOS/OpenGL and the web
  build.

## Video decoding

- Desktop video previews decode frames through FFmpeg raw RGB24 output, which is top-down.
- Browser video previews copy pixels from a 2D canvas (`getImageData`), also top-down.
- `AssetPreviewController` preserves the row order when preparing the RGBA preview texture, and
  `AssetPreviewView.DrawPreviewTexture` maps row zero to the top of the preview on macOS,
  Windows, Linux and WebGL.
- Regression coverage in `EditorUiWorkflowTests.PreviewTexture_UsesUprightUvs` verifies the
  preview UV mapping, and `CoreGraphicContentTests` verifies top-down BMP decoding for both
  positive (bottom-up file) and negative (top-down file) height headers.

## Runtime sprite and font orientation

- Alis runtime world sprites use the same top-down texture convention as previews: the quad
  mesh maps its top edge to `v=0` and its bottom edge to `v=1`, and `Sprite.SetSheetFrame`
  computes `UvOffsetY = row / rows` so sprite-sheet rows stay in visual top-to-bottom order.
  This fixes the vertically mirrored terrain, buildings, units and effects observed in games
  such as `alis.sample.ancient.wars.sparta` after `Image.LoadFromStream` began normalizing
  decoded BMP rows to top-down order.
- The legacy `Font` quad vertices also map the top edge to `v=0` and the bottom edge to `v=1`
  so `FontManager` text remains upright with top-down atlas textures.
- Immediate-mode `UiRenderer` continues to map `SourceY` to the top edge (`vTop = SourceY /
  height`), while Engine2D `SceneGlRenderer` and `SoftwareSceneRenderer` already draw with
  top-down coordinates. Regression coverage was updated in `SpriteUvAnimationTests` and the
  Sparta `AnimationTests` suite.
