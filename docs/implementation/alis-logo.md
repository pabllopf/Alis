# Alis app icon

The Alis app icon modernizes the original cream-and-dark circular badge while preserving its
core identity: the gamepad controller and the trophy.

## Design

- **Badge:** warm cream circular badge (`#FFF9EA` to `#EDD7A8` radial gradient) with a thick
  espresso rim (`#1D160F`) and a subtle inner gold-cream ring. The corners outside the circle
  remain transparent so the icon works on desktop, web and store listings.
- **Gamepad:** bold rounded controller silhouette in warm espresso with the original cream
  cutouts: four rounded top pills, a D-pad on the left, four diamond action buttons on the right
  and a clean **ALIS** wordmark in the centre.
- **Trophy:** large espresso trophy cup overlapping the controller lower centre, separated by a
  cream halo. It keeps the wide bowl silhouette of the original with rounded handles, stem,
  stepped base, rim line, curved highlight and a cream five-point star on the bowl.
- The palette stays faithful to the original (cream, espresso and subtle warm gold ring);
  shapes are crisp vector geometry readable down to 16 px.

## Files

All files are stored in `1_Presentation/Engine/src/Assets/Logo/` in matching pairs for the
engine (`Engine_app.*`) and Hub/macOS bundle (`logo.*`):

- `*.png` — 512×512 RGBA master with transparent corners (also used as the web favicon and macOS
  app resource).
- `*.ico` — multi-resolution Windows icon with 16, 32, 48, 64, 128 and 256 px PNG entries.
- `*.icns` — macOS iconset built from 16 px through 1024 px (@2x) representations.
- `*_256.bmp` — 256×256 32-bit BMP for Linux window icons.
