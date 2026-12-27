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
