# Alis app icon

The Alis app icon follows the rounded-square vector style used by modern game engines:

- Rounded-square tile (transparent outside the corners) with a vivid blue diagonal gradient
  (`#3B8BFF` to `#0A2B92`), a soft top-left highlight, subtle bottom-right facet shading and a
  thin light inner rim.
- Centered bold white geometric **A** monogram built from rounded strokes, with the right leg in
  a cool ice-blue facet colour and a soft dark-blue drop shadow for depth.
- Small four-point sparkle accent in the upper-right corner; it fades at small sizes while the
  A silhouette stays readable down to 16 px.

## Files

All files are stored in `1_Presentation/Engine/src/Assets/Logo/` in matching pairs for the
engine (`Engine_app.*`) and Hub/macOS bundle (`logo.*`):

- `*.png` — 512×512 RGBA master with transparent rounded corners (also used as the web favicon
  and macOS app resource).
- `*.ico` — multi-resolution Windows icon with 16, 32, 48, 64, 128 and 256 px PNG entries.
- `*.icns` — macOS iconset built from 16 px through 1024 px (@2x) representations.
- `*_256.bmp` — 256×256 32-bit BMP for Linux window icons.
